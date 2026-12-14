"""3 mẫu nền đá dưới biển tự sinh (không dùng tile). Chạy: python terrain.py <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

import os
ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/_Project/Art/')
U = 135                                   # pixel mỗi unit khi vẽ (thu về 90)
W, H = int(20*U), 8*U                     # một đoạn 20 x 8 unit
FLAT_END = 8.4*U                          # tới đây là khu an toàn (đáy phẳng)

def noise(w, h, cell, seed):
    r = np.random.default_rng(seed)
    g = (r.random((int(h/cell) + 3, int(w/cell) + 3))*255).astype(np.uint8)
    im = Image.fromarray(g).resize((int(g.shape[1]*cell), int(g.shape[0]*cell)), Image.BICUBIC)
    return np.asarray(im, np.float32)[:h, :w]/255
def fbm(w, h, cell, seed, octaves=4):
    t, a, s = 0, 1.0, 0
    for i in range(octaves):
        t = t + a*noise(w, h, max(2, cell/2**i), seed + i); s += a; a *= .55
    return t/s

def voronoi(X, Y, cell, seed):
    """F1, F2, id ô gần nhất."""
    r = np.random.default_rng(seed)
    n = 512; jx, jy, col = r.random((n, n)), r.random((n, n)), r.random((n, n))
    gx, gy = np.floor(X/cell).astype(int), np.floor(Y/cell).astype(int)
    f1 = np.full(X.shape, 1e9, np.float32); f2 = f1.copy(); ident = np.zeros(X.shape, np.float32)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            cx, cy = gx + dx, gy + dy
            px = (cx + jx[cy % n, cx % n])*cell; py = (cy + jy[cy % n, cx % n])*cell
            d = np.hypot(X - px, Y - py).astype(np.float32)
            near = d < f1
            f2 = np.where(near, f1, np.minimum(f2, d)); ident = np.where(near, col[cy % n, cx % n], ident); f1 = np.where(near, d, f1)
    return f1/cell, f2/cell, ident

def blur(a, r): return np.asarray(Image.fromarray(np.clip(a*255, 0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), np.float32)/255

def outline(style, seed):
    """Đường đáy và đường trần (pixel). Khu an toàn đáy phẳng, còn lại lồi lõm."""
    r = random.Random(seed); x = np.arange(W, dtype=np.float32)
    def wave(cell, s): return noise(W, 2, cell, s)[0] - .5
    rough = {1: (1.0, .55, .16), 2: (1.5, .5, .42), 3: (1.1, .25, .07)}[style]
    floor = 6.6*U + wave(3.2*U, seed)*U*1.5*rough[0] + wave(1.1*U, seed+1)*U*1.1*rough[1] + wave(.3*U, seed+2)*U*rough[2]
    ceil = 1.15*U + wave(3.0*U, seed+3)*U*1.4*rough[0] + wave(1.0*U, seed+4)*U*.9*rough[1] + wave(.28*U, seed+5)*U*rough[2]
    k = np.clip((x - FLAT_END)/(1.4*U), 0, 1); k = k*k*(3 - 2*k)
    floor = 6.55*U*(1 - k) + floor*k
    bumps = []
    for _ in range(16):                     # tảng đá nhô lên
        bx = r.uniform(FLAT_END + U, W); bumps.append((bx, r.uniform(.35, 1.3)*U, r.uniform(.25, .95)*U, True))
    for _ in range(12): bumps.append((r.uniform(0, W), r.uniform(.3, 1.0)*U, r.uniform(.2, .75)*U, False))
    for bx, wid, hei, up in bumps:
        d = np.abs(x - bx)/wid; m = d < 1
        if style == 2: shape = np.where(m, np.clip(1 - d, 0, 1)**1.15, 0)*(1 + .35*wave(.22*U, int(bx)))     # đỉnh nhọn
        else: shape = np.where(m, np.sqrt(np.clip(1 - d*d, 0, 1)), 0)                        # tròn
        if up: floor = floor - shape*hei*.85
        else: ceil = ceil + shape*hei*(1.25 if style == 2 else .85)
    return floor, np.minimum(ceil, floor - 3.6*U)

PAL = {
    1: dict(dark=(46, 34, 66), mid=(106, 84, 112), light=(176, 146, 150), crust=((190, 82, 110), (214, 128, 74), (128, 96, 168)), top=(206, 178, 150), rim=(255, 214, 196), cell=1.0),
    2: dict(dark=(8, 16, 30), mid=(36, 58, 80), light=(92, 126, 148), crust=((28, 74, 84), (52, 60, 96), (22, 46, 66)), top=(96, 128, 140), rim=(150, 228, 255), cell=1.15),
    3: dict(dark=(20, 38, 36), mid=(70, 92, 80), light=(146, 160, 128), crust=((62, 110, 62), (96, 122, 66), (50, 90, 80)), top=(198, 184, 130), rim=(208, 240, 180), cell=.85),
}

def terrain(style, seed):
    P = PAL[style]; floor, ceil = outline(style, seed)
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    wx = (fbm(W, H, .7*U, seed+20) - .5)*.45*U; wy = (fbm(W, H, .7*U, seed+30) - .5)*.45*U
    Xw, Yw = X + wx, Y + wy
    edge = (fbm(W, H, .22*U, seed+40, 3) - .5)*(.2 if style != 2 else .3)*U
    flat = (X < FLAT_END) & (Y > 5.5*U)
    mask = ((Y + np.where(flat, 0, edge) > floor[None, :]) | (Y + edge < ceil[None, :]))

    return shade_rock(mask, flat, style, seed, X, Y, Xw, Yw), mask, floor, ceil

def shade_rock(mask, flat, style, seed, X, Y, Xw, Yw):
    P = PAL[style]
    f1, f2, ident = voronoi(Xw, Yw*1.25, P['cell']*U, seed + 1)       # tảng lớn
    g1, g2, ident2 = voronoi(Xw*1.02, Yw, P['cell']*U*.32, seed + 2)  # mảnh nhỏ
    detail = fbm(W, H, .16*U, seed + 3, 3)
    if style == 2:                          # khối góc cạnh: mỗi ô là một mặt phẳng nghiêng
        height = np.clip((f2 - f1)*3.2, 0, 1)*.6 + (ident - .5)*(Xw/U % 1)*.1 + np.clip((g2 - g1)*2.5, 0, 1)*.14 + detail*.16
    else:                                   # tảng tròn, khe sâu
        height = np.sqrt(np.clip((f2 - f1)*1.7, 0, 1))*.62 + np.sqrt(np.clip((g2 - g1)*1.8, 0, 1))*.18 + detail*.22
    gy, gx = np.gradient(blur(np.clip(height, 0, 1), 2)*.11*U)
    nz = 1/np.sqrt(gx*gx + gy*gy + 1); nx, ny = -gx*nz, -gy*nz
    light = np.clip(nx*-.45 + ny*-.72 + nz*.53, 0, 1)

    base = np.array(P['dark'], np.float32) + (np.array(P['mid'], np.float32) - np.array(P['dark'], np.float32))*np.clip(fbm(W, H, 1.3*U, seed+4)*1.6 - .25, 0, 1)[..., None]
    col = base*(.42 + 1.15*light[..., None]) + (np.array(P['light'], np.float32) - base)*np.clip(light - .62, 0, 1)[..., None]*1.6
    for i, c in enumerate(P['crust']):      # mảng rêu, san hô vôi bám đá
        m = np.clip((fbm(W, H, .65*U, seed + 50 + i*7) - (.6 if style != 2 else .68))*9, 0, 1)*np.clip(height*1.4, 0, 1)
        col += (np.array(c, np.float32)*(.55 + .75*light[..., None]) - col)*(m*.82)[..., None]
    pores = noise(W, H, .05*U, seed + 60); col *= (1 - np.clip((pores - .74)*3, 0, 1)*(.38 if style == 1 else .2))[..., None]
    col *= (1 + (noise(W, H, .03*U, seed + 61) - .5)*.22)[..., None]
    col *= (.55 + .45*np.clip((height)*2.4, 0, 1))[..., None]            # tối trong khe

    water_above = np.zeros((H, W), np.float32); water_below = np.zeros((H, W), np.float32)
    d = np.full(W, 1e6, np.float32)
    for y in range(H):
        d = np.where(mask[y], d + 1, 0); water_above[y] = d
    d = np.full(W, 1e6, np.float32)
    for y in range(H - 1, -1, -1):
        d = np.where(mask[y], d + 1, 0); water_below[y] = d
    cap = (.13 if style != 3 else .26)*U*(.5 + fbm(W, H, .4*U, seed + 70))
    top = np.clip(1 - water_above/cap, 0, 1)**.6
    if style == 3:                          # cát gợn sóng
        sand = np.array(P['top'], np.float32)*(1 + .14*np.sin((X + water_above*2.2)/(.065*U))*np.clip(water_above/(.05*U), 0, 1))[..., None]
        sand *= (1 + (noise(W, H, .025*U, seed+71) - .5)*.35)[..., None]
    else: sand = np.array(P['top'], np.float32)*(.6 + .8*light[..., None])
    col += (sand - col)*(top*(.92 if style == 3 else .6))[..., None]
    deep = blur(mask.astype(np.float32), .55*U)
    col *= (1 - np.clip((deep - .62)*2.1, 0, .72))[..., None]            # sâu vào trong thì tối dần
    col = col + (np.array(P['dark'], np.float32)*.6 - col)*np.clip((deep - .9)*6, 0, .7)[..., None]
    rim = np.clip(1 - water_above/(.045*U), 0, 1)
    col += (np.array(P['rim'], np.float32) - col)*(rim*.75)[..., None]
    under = np.clip(1 - water_below/(.16*U), 0, 1); col *= (1 - under*.5)[..., None]
    if flat.any():                          # khu an toàn: nền đá lát phẳng của trạm
        plate = (flat & mask & (water_above < .2*U))
        pc = np.array((128, 150, 168), np.float32)*(1 + (noise(W, H, .03*U, seed+80) - .5)*.2)[..., None]
        pc *= np.where(water_above < .035*U, 1.45, 1.0)[..., None]
        pc *= np.where((X % (1.1*U) < .03*U) | (np.abs(water_above - .11*U) < .012*U), .5, 1.0)[..., None]
        col = np.where(plate[..., None], pc, col)
    rgba = np.dstack([np.clip(col, 0, 255), blur(mask.astype(np.float32), 1.1)*255]).astype(np.uint8)
    return Image.fromarray(rgba, 'RGBA')

# ---------------------------------------------------------------- sinh vật bám đá
def mix(a, b, k): return tuple(int(x + (y - x)*k) for x, y in zip(a, b))

def branch(d, x, y, ang, ln, wd, depth, col, tip, r):
    qx, qy = x + math.cos(ang)*ln, y + math.sin(ang)*ln
    d.line([x, y, qx, qy], fill=mix(col, (0, 0, 0), .35), width=max(2, int(wd + 4)))
    d.line([x - wd*.12, y, qx - wd*.12, qy], fill=col, width=max(2, int(wd)))
    d.ellipse([qx - wd*.5, qy - wd*.5, qx + wd*.5, qy + wd*.5], fill=col if depth else tip)
    if depth:
        for k in (-1, 1): branch(d, qx, qy, ang + k*r.uniform(.3, .75), ln*r.uniform(.66, .82), wd*.7, depth - 1, col, tip, r)

def coral(d, x, y, s, col, r):
    for _ in range(3): branch(d, x + r.uniform(-.2, .2)*s, y, -math.pi/2 + r.uniform(-.55, .55), s*.36, s*.1, 3, col, mix(col, (255, 245, 230), .55), r)

def fan(d, x, y, s, col, r):
    for i in range(23):
        a = -math.pi*(.12 + .76*i/22); ln = s*r.uniform(.8, 1)
        d.line([x, y, x + math.cos(a)*ln, y + math.sin(a)*ln], fill=col, width=4)
    for k in (.45, .65, .85): d.arc([x - s*k, y - s*k, x + s*k, y + s*k], 202, 338, fill=mix(col, (0, 0, 0), .2), width=4)

def tubes(d, x, y, s, col, r):
    for i in range(r.randint(3, 5)):
        px = x + r.uniform(-.45, .45)*s; h = s*r.uniform(.4, 1); w = s*r.uniform(.09, .15)
        for k in range(10):
            f = k/9; c = mix(mix(col, (0, 0, 0), .45), col, math.sin(math.pi*min(1, f*.9 + .05)))
            d.line([px - w + 2*w*f, y + 6, px - w*1.15 + 2.3*w*f, y - h], fill=c, width=int(w*.34) + 2)
        d.ellipse([px - w*1.2, y - h - w*.5, px + w*1.2, y - h + w*.5], fill=mix(col, (0, 0, 0), .6), outline=mix(col, (255, 235, 220), .5), width=4)

def anemone(d, x, y, s, col, r):
    for i in range(30):
        a = -math.pi*r.uniform(.05, .95); ln = s*r.uniform(.6, 1)
        pts = [(x + math.cos(a)*ln*t + math.sin(t*5 + i)*s*.06, y + math.sin(a)*ln*t) for t in (0, .25, .5, .75, 1)]
        d.line(pts, fill=mix(col, (0, 0, 0), .15*r.random()), width=7); px, py = pts[-1]
        d.ellipse([px - 6, py - 6, px + 6, py + 6], fill=mix(col, (255, 255, 255), .55))

def blade(d, x, y, h, col, r, down=False):
    ph, amp = r.uniform(0, 6), r.uniform(8, 26); s = 1 if down else -1
    pts = [(x + math.sin(k/3.2 + ph)*amp*k/10, y + s*h*k/10) for k in range(11)]
    for k in range(10): d.line(pts[k:k+2], fill=col, width=max(3, int(13*(1 - k/11))))
    d.line(pts[:8], fill=mix(col, (220, 255, 190), .25), width=3)

def vine(d, x, y, h, col, r):
    ph = r.uniform(0, 6)
    pts = [(x + 10*math.sin(k*.6 + ph), y + h*k/12) for k in range(13)]
    d.line(pts, fill=col, width=5)
    for k in range(1, 12):
        px, py = pts[k]; side = 1 if k % 2 else -1; s = r.uniform(14, 28)*(1 - k/18)
        d.polygon([(px, py), (px + side*s, py + s*.15), (px + side*s*1.35, py + s*.95), (px + side*s*.25, py + s*.6)], fill=col)

def pebble(d, x, y, s, col, r):
    d.ellipse([x - s, y - s*.62, x + s, y + s*.62], fill=mix(col, (0, 0, 0), .45))
    d.ellipse([x - s*.88, y - s*.6, x + s*.8, y + s*.34], fill=col)
    d.ellipse([x - s*.55, y - s*.45, x + s*.1, y - s*.05], fill=mix(col, (255, 255, 255), .3))

def star(d, x, y, s, col):
    pts = [(x + math.cos(math.tau*k/10 + .2)*(s if k % 2 == 0 else s*.45), y + math.sin(math.tau*k/10 + .2)*(s if k % 2 == 0 else s*.45)*.65) for k in range(10)]
    d.polygon(pts, fill=col, outline=mix(col, (0, 0, 0), .5))
    for p in pts[::2]: d.line([x, y, (x + p[0])/2, (y + p[1])/2], fill=mix(col, (255, 230, 190), .5), width=4)

def crystal(glow, d, x, y, s, col, r):
    for i in range(r.randint(3, 5)):
        a = -math.pi/2 + r.uniform(-.75, .75); ln = s*r.uniform(.45, 1); w = ln*.17
        ex, ey = x + math.cos(a)*ln, y + math.sin(a)*ln; nx, ny = -math.sin(a)*w, math.cos(a)*w
        pts = [(x - nx, y - ny), (x + math.cos(a)*ln*.78 - nx, y + math.sin(a)*ln*.78 - ny), (ex, ey), (x + math.cos(a)*ln*.78 + nx, y + math.sin(a)*ln*.78 + ny), (x + nx, y + ny)]
        d.polygon(pts, fill=col + (255,)); d.polygon([pts[0], pts[1], pts[2], (x, y)], fill=mix(col, (255, 255, 255), .5) + (255,))
    ImageDraw.Draw(glow).ellipse([x - s, y - s*1.2, x + s, y + s*.5], fill=col + (80,))

def flora(style, seed, floor, ceil):
    r = random.Random(seed + 900)
    back = Image.new('RGBA', (W, H)); front = Image.new('RGBA', (W, H)); glow = Image.new('RGBA', (W, H))
    b, f = ImageDraw.Draw(back), ImageDraw.Draw(front)
    fy = lambda x: float(floor[int(min(W - 1, max(0, x)))]); cy = lambda x: float(ceil[int(min(W - 1, max(0, x)))])
    wild = lambda: r.uniform(FLAT_END + .7*U, W)
    if style == 1:
        cols = [(222, 86, 118), (240, 142, 66), (150, 104, 198), (232, 196, 90), (84, 176, 168)]
        for _ in range(26): x = wild(); coral(b, x, fy(x) + 20, r.uniform(.6, 1.5)*U, r.choice(cols), r)
        for _ in range(12): x = wild(); fan(b, x, fy(x) + 14, r.uniform(.5, 1.1)*U, r.choice(cols), r)
        for _ in range(12): x = wild(); tubes(f, x, fy(x) + 16, r.uniform(.5, .95)*U, r.choice(cols), r)
        for _ in range(10): x = wild(); anemone(f, x, fy(x) + 12, r.uniform(.28, .48)*U, r.choice(cols), r)
        for _ in range(14): x = r.uniform(0, W); anemone(b, x, cy(x) - 16, r.uniform(.2, .36)*U, r.choice(cols), r)
        for _ in range(40): x = r.uniform(0, W); vine(b, x, cy(x) - 14, r.uniform(.2, .8)*U, (60, 112, 92), r)
    elif style == 2:
        for _ in range(9): x = wild(); crystal(glow, f, x, fy(x) + 22, r.uniform(.45, 1.0)*U, r.choice(((64, 214, 230), (120, 150, 255))), r)
        for _ in range(7): x = r.uniform(0, W); crystal(glow, b, x, cy(x) - 6, r.uniform(.3, .6)*U, (90, 180, 245), r)
        for _ in range(60): x = wild(); blade(b, x, fy(x) + 20, r.uniform(.4, 1.9)*U, (22, 70, 76), r)
        for _ in range(46): x = r.uniform(0, W); vine(b, x, cy(x) - 14, r.uniform(.3, 1.6)*U, (20, 62, 70), r)
    else:
        greens = [(58, 128, 66), (96, 150, 62), (42, 106, 82), (128, 154, 70)]
        for _ in range(230): x = wild(); blade(b if r.random() < .7 else f, x + r.uniform(-20, 20), fy(x) + 24, r.uniform(.25, 1.6)*U*r.random()**.5, r.choice(greens), r)
        for _ in range(150): x = r.uniform(0, W); vine(b if r.random() < .6 else f, x, cy(x) - 16, r.uniform(.15, 1.3)*U*r.random()**.7, r.choice(greens[:3]), r)
        for _ in range(6): x = wild(); coral(b, x, fy(x) + 20, r.uniform(.5, .9)*U, (196, 98, 92), r)
    for _ in range(150 if style == 3 else 70):
        x = wild(); pebble(f, x, fy(x) + r.uniform(8, 60), r.uniform(6, 26 if style == 3 else 18), mix(PAL[style]['mid'], PAL[style]['light'], r.random()), r)
    for _ in range(6 if style != 2 else 2): x = wild(); star(f, x, fy(x) + r.uniform(22, 60), r.uniform(.14, .24)*U, r.choice(((232, 112, 72), (214, 84, 110), (236, 172, 70))))
    soft = glow.filter(ImageFilter.GaussianBlur(.35*U))
    return back, front, soft

def water():
    base = Image.new('RGBA', (W, H), (30, 90, 130, 255))
    for name, k in (('bg_far', 1.0), ('bg_mid', .95)):     # nền tàu đắm đã chốt
        im = Image.open(ART + f'Environment/Backgrounds/{name}.png').convert('RGBA')
        s = U/86*k; im = im.resize((int(im.width*s), int(im.height*s)), Image.LANCZOS)
        for x in range(-int(5.2*U), W, im.width): base.alpha_composite(im, (x, (H - im.height)//2) if x >= 0 else (0, (H - im.height)//2), (0, 0) if x >= 0 else (-x, 0))
    return base

def scene(style, seed):
    rock, mask, floor, ceil = terrain(style, seed)
    back, front, glow = flora(style, seed, floor, ceil)
    im = water()
    im.alpha_composite(back); im.alpha_composite(rock)
    st = Image.open(ART + 'Environment/Station/station_body.png').convert('RGBA')
    sh = Image.open(ART + 'Environment/Station/station_shield.png').convert('RGBA')
    k = U/183.33*.82
    st = st.resize((int(st.width*k), int(st.height*k)), Image.LANCZOS); sh = sh.resize((int(sh.width*k), int(sh.height*k)), Image.LANCZOS)
    cx, base = int(4.0*U), int(6.55*U)
    sh = sh.crop((0, 0, sh.width, sh.height - int(.45*U)))       # khiên dừng ở mặt sàn
    im.alpha_composite(st, (cx - st.width//2, base - st.height + 4))
    im.alpha_composite(sh, (cx - sh.width//2, base - sh.height), (0, 0)) if cx - sh.width//2 >= 0 else im.alpha_composite(sh, (0, base - sh.height), (sh.width//2 - cx, 0))
    im.alpha_composite(front); im.alpha_composite(glow)
    diver = Image.open(ART + 'Characters/PlayerBasicSuit/player_basic_swim_00.png').convert('RGBA')
    diver = diver.resize((int(diver.width*U/180), int(diver.height*U/180)), Image.LANCZOS)
    im.alpha_composite(diver, (int(10.2*U), int(2.5*U)))
    return im.convert('RGB').resize((W*2//3, H*2//3), Image.LANCZOS)

STYLES = [('1. Rạn san hô nhiều màu', 1, 11), ('2. Vách đá đen sắc cạnh, tinh thể phát sáng', 2, 23), ('3. Đá tảng phủ rong, đáy cát', 3, 37)]

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 32)
    w, h = W*2//3, H*2//3
    sheet = Image.new('RGB', (w, (h + 52)*3), (8, 16, 26)); d = ImageDraw.Draw(sheet)
    for i, (name, style, seed) in enumerate(STYLES):
        im = scene(style, seed); im.save(os.path.join(out, f'terrain_{style}.png'))
        sheet.paste(im, (0, i*(h + 52) + 52)); d.text((14, i*(h + 52) + 6), name, fill='white', font=font)
    sheet.save(os.path.join(out, 'terrain_options.png'))
