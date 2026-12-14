"""3 mẫu nền Khu 1 có tàu đắm (3 lớp parallax 2048x1024, lặp ngang). Chạy: python bg.py <thư mục ra>"""
import glob, math, os, random, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

LIFT = 85                                      # khung camera chỉ thấy phần giữa (y 167..857)
W, H, S = 2048, 1024, 2                       # S: vẽ lớn gấp đôi rồi thu lại cho mịn
import os
ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/_Project/Art/')

def mix(a, b, k): return tuple(int(x + (y - x)*k) for x, y in zip(a, b))
def canvas(w=W*S, h=H*S): return Image.new('RGBA', (w, h))

def vnoise(w, h, cell, seed):
    """Nhiễu mềm, lặp ngang."""
    r = np.random.default_rng(seed)
    g = r.random((h//cell + 2, max(1, w//cell))).astype(np.float32)
    g = np.concatenate([g, g[:, :1]], 1)
    im = Image.fromarray((g*255).astype(np.uint8)).resize(((g.shape[1])*cell, g.shape[0]*cell), Image.BICUBIC)
    return np.array(im)[:h, :w].astype(np.float32)/255

def water(top, mid, bottom, shafts, strength, seed):
    y = np.linspace(0, 1, H)[:, None]
    t, m, b = (np.array(c, np.float32) for c in (top, mid, bottom))
    col = np.where((y < .5)[..., None], t + (m - t)*(y*2)[..., None], m + (b - m)*((y - .5)*2)[..., None])
    col = np.repeat(col, W, axis=1).astype(np.float32)
    x = np.arange(W)[None, :].repeat(H, 0).astype(np.float32)
    yy = np.arange(H, dtype=np.float32)[:, None]
    r = random.Random(seed)
    light = np.zeros((H, W), np.float32)
    for _ in range(shafts):                    # tia nắng xiên
        x0, wid, lean = r.random()*W, r.uniform(25, 80), r.uniform(.18, .34)
        d = (x - x0 - yy*lean + W/2) % W - W/2
        light += np.exp(-(d/(wid*(1 + yy/700)))**2)*np.clip(1 - yy/(H*r.uniform(.6, .95)), 0, 1)*r.uniform(.5, 1)
    col += light[..., None]*np.array((90, 170, 200), np.float32)*strength
    col += (vnoise(W, H, 128, seed + 3) - .5)[..., None]*14
    return Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), 'RGB').convert('RGBA')

def wrap(layer, im, x, y):
    """Dán theo tâm, lặp ngang liền mạch (tọa độ 1x)."""
    px, py = int(x*S - im.width/2), int((y - LIFT)*S - im.height/2)
    for dx in (-W*S, 0, W*S):
        if px + dx < W*S and px + dx + im.width > 0:
            tmp = canvas(); tmp.paste(im, (px + dx, py)); layer.alpha_composite(tmp)

def shade(obj, rim, grain=16, seed=1, fog=None, fk=0.0):
    """Viền sáng phía trên (nắng rọi), bóng phía dưới, vân rỉ sét; fog = pha màu nước cho vật ở xa."""
    a = obj.getchannel('A')
    up = ImageChops.subtract(a, ImageChops.offset(a, 0, 4*S))
    dn = ImageChops.subtract(a, ImageChops.offset(a, 0, -5*S))
    arr = np.array(obj).astype(np.float32)
    n = vnoise(obj.width, obj.height, 10*S, seed) - .5
    arr[..., :3] += n[..., None]*grain*2
    k = (np.array(up, np.float32)/255)[..., None]
    arr[..., :3] += (np.array(rim, np.float32) - arr[..., :3])*k*.75
    arr[..., :3] *= 1 - (np.array(dn, np.float32)/255)[..., None]*.45
    if fog:
        h = np.linspace(.6, 1.25, obj.height)[:, None, None]
        arr[..., :3] += (np.array(fog, np.float32) - arr[..., :3])*np.clip(fk*h, 0, .95)
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA')

def ship(length, pal, seed, holes=3, sails=True, broken=False, glow=None):
    """Thuyền buồm đắm, nằm ngang, mũi quay trái."""
    r = random.Random(seed); L = length*S
    cw, ch = int(L*1.35), int(L*1.05)
    im = canvas(cw, ch); d = ImageDraw.Draw(im)
    body, dark, line = pal
    x0, base = (cw - L)/2, ch*.66
    def deck(u): return base - L*.02 - L*.13*max(0, (u - .68)/.32)**.7 - L*.07*max(0, (.2 - u)/.2)
    def keel(u): return base + L*.17*math.sin(math.pi*min(1, max(0, u*.92 + .05)))**.75
    us = [i/60 for i in range(61)]
    hull = [(x0 + u*L, deck(u)) for u in us] + [(x0 + (1 - u)*L*.98 + L*.01, keel(1 - u)) for u in us]
    # cột buồm vẽ trước để thân tàu che gốc
    for i, (u, hh) in enumerate(((.24, .5), (.47, .62), (.72, .43))):
        mx, my = x0 + u*L, deck(u) + L*.03
        h = L*hh*(r.uniform(.45, .7) if (broken and i != 0) or i == 2 else 1); lean = r.uniform(-.05, .09)*h
        tx, ty = mx + lean, my - h; wm = L*.012
        d.polygon([(mx - wm, my), (tx - wm*.5, ty + r.uniform(0, 14)*S), (tx, ty - 12*S), (tx + wm*.5, ty + 6*S), (mx + wm, my)], fill=dark)
        for f, span in ((.45, .2), (.78, .14)):
            yx, yy = mx + lean*f, my - h*f; tilt = r.uniform(-.035, .035)*L
            d.line([yx - L*span/2, yy - tilt, yx + L*span/2, yy + tilt], fill=dark, width=int(L*.008))
            if sails and r.random() < .8:     # buồm rách
                n = 9; top = [(yx - L*span/2 + L*span*j/n, yy - tilt + 2*tilt*j/n) for j in range(n + 1)]
                low = [(p[0] + r.uniform(-8, 8)*S, p[1] + L*r.uniform(.03, .15)) for p in top]
                d.polygon(top + low[::-1], fill=mix(body, (150, 190, 190), .22) + (205,))
                for _ in range(4):
                    k = r.randrange(n); hx = top[k][0] + r.uniform(0, L*span/n); hy = top[k][1] + r.uniform(.02, .09)*L
                    rr = r.uniform(.006, .018)*L
                    d.polygon([(hx - rr, hy), (hx, hy - rr*1.8), (hx + rr, hy + rr*.4), (hx, hy + rr*1.5)], fill=(0, 0, 0, 0))
        for side in (-.16, .15):              # dây chằng chùng
            ex = x0 + min(.99, max(.02, u + side))*L; ey = deck(min(.99, max(.02, u + side)))
            pts = [(tx + (ex - tx)*k/14, ty + (ey - ty)*k/14 + math.sin(math.pi*k/14)*L*.02) for k in range(15)]
            d.line(pts, fill=dark + (200,), width=max(1, int(L*.0022)))
    d.line([x0 + L*.03, deck(.03), x0 - L*.13, deck(.03) - L*.08], fill=dark, width=int(L*.014))   # mũi tàu
    d.polygon(hull, fill=body)
    mask = Image.new('L', im.size); ImageDraw.Draw(mask).polygon(hull, fill=255)
    deco = canvas(cw, ch); e = ImageDraw.Draw(deco)
    for i in range(1, 11):                    # ván thân tàu
        pts = [(x0 + u*L, deck(u) + (keel(u) - deck(u))*i/11) for u in us]
        e.line(pts, fill=line + (235,), width=max(2, int(L*.0032)))
        for _ in range(9):
            u = r.random(); y = deck(u) + (keel(u) - deck(u))*i/11
            e.line([x0 + u*L, y, x0 + u*L, y + (keel(u) - deck(u))/11], fill=line + (200,), width=2*S)
    for u in (.3, .38, .46, .54, .62, .78, .86):          # cửa sổ tròn
        cx, cy, rr = x0 + u*L, deck(u) + (keel(u) - deck(u))*.34, L*.012
        e.ellipse([cx - rr*1.4, cy - rr*1.4, cx + rr*1.4, cy + rr*1.4], fill=mix(body, (170, 150, 100), .35))
        e.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], fill=glow if glow and r.random() < .5 else line)
    im.paste(deco, (0, 0), ImageChops.multiply(deco.getchannel('A'), mask))
    d = ImageDraw.Draw(im)
    for i in range(holes):                     # lỗ thủng lộ sườn gỗ
        u = r.uniform(.2, .8); cx = x0 + u*L; cy = deck(u) + (keel(u) - deck(u))*r.uniform(.45, .65); rr = L*r.uniform(.035, .06)
        pts = [(cx + math.cos(math.tau*j/14)*rr*r.uniform(.6, 1.35)*1.3, cy + math.sin(math.tau*j/14)*rr*r.uniform(.6, 1.2)) for j in range(14)]
        d.polygon(pts, fill=line)
        hm = Image.new('L', im.size); ImageDraw.Draw(hm).polygon(pts, fill=255)
        rib = canvas(cw, ch); g = ImageDraw.Draw(rib)
        for k in range(-3, 4):
            g.arc([cx + k*rr*.5 - rr*.6, cy - rr*2, cx + k*rr*.5 + rr*.6, cy + rr*2], 300, 80, fill=dark, width=max(3, int(L*.007)))
        im.paste(rib, (0, 0), ImageChops.multiply(rib.getchannel('A'), hm))
        d.line(pts + pts[:1], fill=mix(body, (190, 170, 120), .25), width=2*S)
    for i in range(34):                        # lan can gãy
        u = i/34 + .01; x = x0 + u*L
        if r.random() < .7: d.line([x, deck(u), x + r.uniform(-3, 3)*S, deck(u) - L*.028*r.uniform(.5, 1)], fill=dark, width=max(2, int(L*.004)))
    d.line([(x0 + u*L, deck(u) - L*.028) for u in us[:22]], fill=dark, width=max(2, int(L*.005)))
    d.line([(x0 + u*L, deck(u) - L*.028) for u in us[34:]], fill=dark, width=max(2, int(L*.005)))
    d.line([(x0 + u*L, deck(u)) for u in us], fill=mix(body, (200, 185, 140), .3), width=max(3, int(L*.008)))
    for _ in range(70):                        # rong rủ từ mạn
        u = r.random(); x, y = x0 + u*L, deck(u) + r.uniform(0, L*.02); ln = L*r.uniform(.015, .085)
        d.line([(x + 3*S*math.sin(k + u*30), y + ln*k/6) for k in range(7)], fill=mix(body, (40, 120, 80), .65) + (220,), width=max(2, int(r.uniform(1.5, 3.5)*S)))
    if broken:                                 # gãy đôi giữa thân
        jag = [(x0 + L*.57 + r.uniform(-.02, .02)*L, y) for y in range(0, ch + 40, int(L*.035))]
        gap = L*.055
        left = canvas(cw, ch); right = canvas(cw, ch)
        ml = Image.new('L', im.size); ImageDraw.Draw(ml).polygon([(0, 0)] + jag + [(0, ch)], fill=255)
        left.paste(im, (0, 0), ml); right.paste(im, (0, 0), ImageChops.invert(ml))
        im = canvas(int(cw + gap*2), ch)
        im.alpha_composite(left.rotate(3.5, center=(jag[0][0], base), resample=Image.BICUBIC), (0, 0))
        im.alpha_composite(right.rotate(-7, center=(jag[0][0], base), resample=Image.BICUBIC), (int(gap*1.6), int(L*.02)))
    return im

def column(h, w, col, seed):
    r = random.Random(seed); h, w = h*S, w*S
    im = canvas(int(w*2.2), int(h + 40*S)); d = ImageDraw.Draw(im); cx, b = im.width/2, im.height - 8*S
    top = b - h
    d.polygon([(cx - w/2, b), (cx - w*.42, top + r.uniform(0, 30)*S), (cx - w*.1, top + r.uniform(-10, 30)*S),
               (cx + w*.15, top + r.uniform(10, 60)*S), (cx + w*.42, top + r.uniform(0, 25)*S), (cx + w/2, b)], fill=col)
    for k in (-.22, 0, .22): d.line([cx + k*w, top + 50*S, cx + k*w*1.1, b - 20*S], fill=mix(col, (0, 0, 0), .3), width=3*S)
    for yy in (b - 14*S, b - h*.55): d.rectangle([cx - w*.72, yy, cx + w*.72, yy + 12*S], fill=col)
    return im

def rock(w, h, col, seed):
    r = random.Random(seed); w, h = w*S, h*S
    im = canvas(int(w), int(h)); d = ImageDraw.Draw(im)
    pts = [(0, h)] + [(w*j/12, h*(1 - math.sin(math.pi*(j + .5)/13)**.6*r.uniform(.55, 1))) for j in range(13)] + [(w, h)]
    d.polygon(pts, fill=col)
    for _ in range(10):
        x, y = r.uniform(.15, .85)*w, r.uniform(.45, .95)*h
        d.line([x, y, x + r.uniform(-.1, .1)*w, y + r.uniform(.05, .2)*h], fill=mix(col, (0, 0, 0), .35), width=3*S)
    return im

def kelp(layer, x, y, h, col, seed, leaves=True):
    r = random.Random(seed); d = ImageDraw.Draw(layer)
    for dx in (-W, 0, W):
        r = random.Random(seed)
        ph, amp = r.random()*6, r.uniform(10, 24)
        pts = [((x + dx + amp*math.sin(k/5 + ph)*(k/24))*S, (y - h*k/24)*S) for k in range(25)]
        for k in range(24): d.line(pts[k:k+2], fill=col, width=max(2, int((7 - 5*k/24)*S)))
        if leaves:
            for k in range(3, 24, 2):
                px, py = pts[k]; side = 1 if k % 4 == 1 else -1; ln = r.uniform(16, 34)*S*(1 - k/40)
                d.polygon([(px, py), (px + side*ln*.6, py - ln*.45), (px + side*ln, py - ln*1.05), (px + side*ln*.25, py - ln*.7)], fill=col)

def coral(layer, x, y, size, col, seed):
    r = random.Random(seed); d = ImageDraw.Draw(layer)
    def branch(px, py, a, ln, wd, depth):
        qx, qy = px + math.cos(a)*ln, py + math.sin(a)*ln
        for dx in (-W*S, 0, W*S): d.line([px + dx, py, qx + dx, qy], fill=col, width=max(2, int(wd)))
        if depth:
            for _ in range(2): branch(qx, qy, a + r.uniform(-.8, .8), ln*.75, wd*.65, depth - 1)
    for _ in range(3): branch(x*S, y*S, -math.pi/2 + r.uniform(-.7, .7), size*S*.45, size*S*.14, 3)

def pipe(w, col, seed, lamp=None):
    r = random.Random(seed); w = w*S
    im = canvas(int(w), 150*S); d = ImageDraw.Draw(im); y, t = 55*S, 46*S
    d.rectangle([0, y, w - 40*S, y + t], fill=col)
    d.rectangle([0, y + 8*S, w - 40*S, y + 15*S], fill=mix(col, (150, 220, 230), .3))
    for x in range(20*S, int(w - 60*S), 130*S):
        d.rectangle([x, y - 7*S, x + 18*S, y + t + 7*S], fill=mix(col, (0, 0, 0), .25))
        for k in range(3): d.ellipse([x + 6*S, y - 2*S + k*20*S, x + 12*S, y + 4*S + k*20*S], fill=mix(col, (200, 230, 230), .4))
    end = w - 40*S                              # đầu ống vỡ
    d.polygon([(end, y), (end + 30*S, y + 6*S), (end + 6*S, y + 18*S), (end + 36*S, y + 34*S), (end, y + t)], fill=col)
    if lamp:
        for x in range(85*S, int(w - 90*S), 260*S): d.ellipse([x, y + 17*S, x + 14*S, y + 31*S], fill=lamp)
    return im

def dome(rad, col, glass, seed):
    r = rad*S; im = canvas(int(r*2.4), int(r*2.6)); d = ImageDraw.Draw(im); cx, b = im.width/2, im.height - 20*S
    d.rectangle([cx - r*1.1, b - r*.35, cx + r*1.1, b], fill=col)
    d.pieslice([cx - r, b - r*.35 - r, cx + r, b - r*.35 + r], 180, 360, fill=glass)
    for a in range(180, 361, 30):
        d.line([cx, b - r*.35, cx + r*math.cos(math.radians(a)), b - r*.35 + r*math.sin(math.radians(a))], fill=col, width=5*S)
    d.arc([cx - r, b - r*1.35, cx + r, b + r*.65], 180, 360, fill=col, width=9*S)
    d.polygon([(cx + r*.2, b - r*1.3), (cx + r*.55, b - r*1.05), (cx + r*.35, b - r*.85), (cx + r*.6, b - r*.6), (cx + r*.15, b - r*.8)], fill=(0, 0, 0, 0))
    return im

def glow_dots(layer, pts, color, radius):
    g = canvas(); d = ImageDraw.Draw(g)
    for x, y in pts:
        for k, a in ((radius, 45), (radius*.5, 90), (radius*.16, 255)):
            d.ellipse([(x - k)*S, (y - LIFT - k)*S, (x + k)*S, (y - LIFT + k)*S], fill=color + (a,))
    layer.alpha_composite(g.filter(ImageFilter.GaussianBlur(4*S)))

def down(l): return l.resize((W, H), Image.LANCZOS)

def seabed(layer, col, rim, seed, weed):
    r = random.Random(seed)
    base = canvas(); d = ImageDraw.Draw(base)
    ys = [920 - LIFT + 34*math.sin(math.tau*3*x/W) + 18*math.sin(math.tau*7*x/W + 1) for x in range(0, W + 1, 16)]
    d.polygon([(x*16*S, y*S) for x, y in enumerate(ys)] + [(W*S, H*S), (0, H*S)], fill=col)
    for i in range(14):
        wrap(base, rock(r.uniform(90, 240), r.uniform(45, 110), col, seed + i), r.random()*W, r.uniform(915, 950))
    layer.alpha_composite(shade(base, rim, 9, seed))
    for i in range(24): kelp(layer, r.random()*W, r.uniform(930, 990) - LIFT, r.uniform(60, 190), mix(col, weed, r.random()*.7) + (255,), seed + 40 + i, r.random() < .7)
    for i in range(12): coral(layer, r.random()*W, r.uniform(925, 965) - LIFT, r.uniform(34, 70), mix(col, (120, 45, 70), r.uniform(.35, .75)) + (255,), seed + 80 + i)

def ceiling(layer, col, rim, seed, moss):
    r = random.Random(seed)
    base = canvas(); d = ImageDraw.Draw(base)
    ys = [190 + 28*math.sin(math.tau*4*x/W + 2) + 17*math.sin(math.tau*9*x/W) + r.uniform(-8, 8) for x in range(0, W, 16)]
    ys.append(ys[0])
    d.polygon([(x*16*S, y*S) for x, y in enumerate(ys)] + [(W*S, 0), (0, 0)], fill=col)
    for i in range(130):
        x = r.random()*W; y = ys[int(x//16)] - 6; ln = r.uniform(25, 150)*(r.random()**.6)
        for dx in (-W, 0, W):
            d.line([((x + dx + 5*math.sin(k*.9 + i))*S, (y + ln*k/8)*S) for k in range(9)], fill=mix(col, moss, r.uniform(.2, .8)), width=int(r.uniform(2, 6)*S))
    layer.alpha_composite(shade(base, rim, 8, seed))

# ---------------------------------------------------------------- 3 mẫu
def style1():
    """Nghĩa địa tàu: nước xanh sáng, nhiều xác tàu và cột đá mờ dần ra xa."""
    fog = (40, 112, 150)
    far = water((92, 176, 204), (33, 108, 150), (8, 40, 66), 11, .48, 4)
    l = canvas(); r = random.Random(1)
    for i in range(16):
        h = r.uniform(130, 420); wrap(l, column(h, r.uniform(34, 58), (30, 80, 110), i), i*W/16 + r.uniform(-30, 30), 900 - h/2)
    wrap(l, ship(430, ((34, 82, 110), (26, 66, 92), (20, 52, 76)), 3, 2), 420, 610)
    wrap(l, ship(330, ((34, 82, 110), (26, 66, 92), (20, 52, 76)), 8, 1, False).rotate(14, expand=True), 1560, 520)
    far.alpha_composite(down(shade(l, (90, 170, 200), 8, 5, fog, .42)).filter(ImageFilter.GaussianBlur(2.2)))
    mid = canvas()
    s = ship(760, ((38, 68, 82), (24, 48, 62), (13, 28, 40)), 11, 3).rotate(-9, expand=True, resample=Image.BICUBIC)
    wrap(mid, shade(s, (120, 190, 200), 13, 7, fog, .2), 1180, 650)
    for i, x in enumerate((170, 330, 1880)):
        wrap(mid, shade(column(330 - i*60, 62, (36, 70, 88), 30 + i), (110, 180, 195), 10, i, fog, .2), x, 790 + i*30)
    near = canvas(); seabed(near, (9, 30, 44), (60, 140, 160), 100, (30, 110, 85)); ceiling(near, (6, 22, 34), (50, 120, 140), 200, (30, 100, 80))
    return far, down(mid), down(near)

def style2():
    """Con tàu khổng lồ gãy đôi, tối và nặng nề."""
    fog = (22, 66, 92)
    far = water((58, 126, 156), (17, 62, 94), (3, 16, 30), 7, .65, 9)
    l = canvas(); r = random.Random(7)
    for i in range(20):
        wrap(l, rock(r.uniform(160, 380), r.uniform(120, 340), (16, 46, 68), 50 + i), i*W/20, r.uniform(800, 880))
    wrap(l, ship(380, ((18, 52, 74), (14, 40, 60), (9, 30, 48)), 21, 2).rotate(-18, expand=True), 1750, 560)
    far.alpha_composite(down(shade(l, (70, 140, 170), 8, 8, fog, .35)).filter(ImageFilter.GaussianBlur(2.5)))
    mid = canvas()
    s = ship(1180, ((52, 52, 58), (34, 34, 42), (15, 17, 24)), 5, 5, True, True, (255, 190, 90, 255))
    wrap(mid, shade(s, (150, 185, 180), 17, 9, fog, .2), 900, 620)
    near = canvas(); seabed(near, (7, 19, 29), (55, 110, 125), 300, (40, 100, 70)); ceiling(near, (4, 13, 22), (45, 95, 110), 400, (35, 85, 65))
    return far, down(mid), down(near)

def style3():
    """Tàu đắm đè lên ống dẫn và vòm kính trạm nghiên cứu (đúng tên Khu 1)."""
    fog = (24, 92, 112)
    far = water((74, 168, 176), (19, 86, 112), (5, 28, 46), 9, .75, 12)
    l = canvas(); r = random.Random(13)
    for i in range(9):
        h = r.uniform(180, 380); wrap(l, column(h, r.uniform(26, 40), (20, 66, 88), 60 + i), i*W/9 + 60, 900 - h/2)
    for i, x in enumerate((230, 1150)): wrap(l, dome(125 + i*30, (18, 58, 78), (60, 150, 165, 120), i), x, 750 - i*20)
    wrap(l, ship(520, ((24, 66, 86), (18, 52, 72), (12, 40, 58)), 33, 3).rotate(11, expand=True), 1600, 560)
    far.alpha_composite(down(shade(l, (90, 180, 190), 9, 15, fog, .33)).filter(ImageFilter.GaussianBlur(1.8)))
    mid = canvas()
    s = ship(700, ((64, 58, 52), (40, 38, 40), (18, 20, 25)), 41, 4, True, False, (120, 255, 220, 255)).rotate(8, expand=True, resample=Image.BICUBIC)
    wrap(mid, shade(s, (160, 205, 190), 18, 17, fog, .16), 640, 640)
    metal = (40, 76, 88)
    for x, y, w, a, k in ((1330, 450, 620, -6, 1), (1830, 720, 520, 12, 2), (220, 860, 460, -3, 3)):
        p = pipe(w, metal, k, (110, 255, 225, 255)).rotate(a, expand=True, resample=Image.BICUBIC)
        wrap(mid, shade(p, (150, 225, 225), 12, k, fog, .14), x, y)
    for x, y in ((1150, 720), (1520, 700)):              # trụ đỡ ống ngang
        p = pipe(520, mix(metal, (0, 0, 0), .2), int(x)).rotate(90, expand=True, resample=Image.BICUBIC)
        wrap(mid, shade(p, (120, 190, 190), 10, int(y), fog, .2), x, y)
    wrap(mid, shade(dome(150, metal, (110, 230, 225, 115), 1), (150, 225, 225), 8, 3, fog, .1), 1480, 790)
    glow_dots(mid, [(1480, 800), (1540, 830), (460, 700), (760, 690)], (110, 255, 220), 46)
    near = canvas(); seabed(near, (6, 26, 36), (60, 150, 150), 500, (25, 120, 90)); ceiling(near, (4, 18, 28), (50, 125, 135), 600, (25, 105, 80))
    return far, down(mid), down(near)

STYLES = [('1. Nghĩa địa tàu (xanh sáng)', style1), ('2. Tàu khổng lồ gãy đôi (tối)', style2), ('3. Tàu đắm + ống trạm nghiên cứu', style3)]

def in_game(layers, scroll=0):
    """Khung nhìn camera (19.2 x 10.8 unit, PPU 64) giữa ảnh, lớp gần trôi nhiều hơn."""
    vw, vh = 1229, 691
    out = Image.new('RGBA', (vw, vh))
    for l, k in zip(layers, (.05, .25, .5)):
        x = int(400 + scroll*k) % W
        strip = Image.new('RGBA', (W*2, H)); strip.paste(l, (0, 0)); strip.paste(l, (W, 0))
        out.alpha_composite(strip.crop((x, (H - vh)//2, x + vw, (H - vh)//2 + vh)))
    d = sorted(glob.glob(ART + 'Characters/PlayerBasicSuit/player_basic_swim_*.png'))[0]
    im = Image.open(d).convert('RGBA'); im = im.resize((int(im.width*64/180), int(im.height*64/180)), Image.LANCZOS)
    out.alpha_composite(im, (300, 300))
    return out

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30)
    sheet = Image.new('RGB', (1229, (691 + 46)*3), (8, 16, 26)); d = ImageDraw.Draw(sheet)
    for i, (name, fn) in enumerate(STYLES):
        layers = fn()
        for l, n in zip(layers, ('far', 'mid', 'near')): l.save(os.path.join(out, f's{i+1}_bg_{n}.png'))
        sheet.paste(in_game(layers), (0, i*737 + 46)); d.text((12, i*737 + 4), name, fill='white', font=font)
        # xem cả dải nền (lặp ngang)
        full = Image.new('RGBA', (W, H)); [full.alpha_composite(l) for l in layers]; full.save(os.path.join(out, f's{i+1}_full.png'))
    sheet.save(os.path.join(out, 'bg_options.png'))
