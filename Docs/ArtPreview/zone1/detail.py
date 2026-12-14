"""Nền Khu 1 mẫu 1 bản chi tiết: tàu và phế tích dựng 3D. Chạy: python detail.py <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import bg
from bg import W, H, S, LIFT, canvas, wrap, shade, kelp, coral, rock, water, down, mix, vnoise, glow_dots
from ship3d import Scene, galleon, wood, stain, grain

def stone(seed, flutes=10):
    w, h = 512, 256
    a = np.zeros((h, w, 4), np.float32); a[..., :3] = (110, 126, 122); a[..., 3] = 255
    a[..., :3] += grain(w, h, seed, 60)[..., None]
    a[..., :3] *= (.82 + .18*np.abs(np.sin(np.arange(h)/h*math.pi*flutes)))[:, None, None]   # rãnh cột chạy dọc thân
    stain(a, seed + 1, (50, 104, 78), 30, .5, .75); stain(a, seed + 2, (40, 52, 56), 12, .62, .7)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(im); r = random.Random(seed)
    for x in range(60, w, 110):
        d.line([x, 0, x + r.randint(-6, 6), h], fill=(34, 44, 46, 255), width=3)             # mạch ghép khối
    for _ in range(9):
        x, y = r.random()*w, r.random()*h; pts = [(x, y)]
        for _ in range(7):
            x += r.uniform(-14, 26); y += r.uniform(-16, 16); pts.append((x, y))
        d.line(pts, fill=(26, 34, 36, 255), width=2)                                         # vết nứt
    return np.array(im, np.float32)

def ruin(height, radius, seed, scale, arch=False):
    """Cột đá đổ nát: đế, thân có rãnh, đầu cột; đỉnh gãy lởm chởm."""
    r = random.Random(seed); sc = Scene(); tex = stone(seed)
    def block(y0, y1, rad): sc.tube([(0, y0, 0), (0, y1, 0)], (rad, rad), tex, 16)
    block(0, 2.2, radius*1.65); block(2.2, 3.6, radius*1.35)
    broken = r.random() < .55
    sc.tube([(0, 3.6 + (height - 3.6)*k/6, 0) for k in range(7)], [radius*(1.08 - .2*k/6) for k in range(7)], tex, 18)
    if broken:
        for k in range(11):
            a = math.tau*k/11; p = (math.cos(a)*radius*.62, height - .5, math.sin(a)*radius*.62)
            sc.tube([p, (p[0]*.9, height + r.uniform(1, 6), p[2]*.9)], (radius*.34, .08), tex, 5, .9)
    else:
        block(height, height + 1.3, radius*1.25); block(height + 1.3, height + 3.0, radius*1.7)
        if arch:                                   # nửa vòm còn sót
            pts = [(radius + 9*(1 - math.cos(t)), height + 3 + 9*math.sin(t), 0) for t in np.linspace(0, 1.45, 9)]
            for p, q in zip(pts, pts[1:]): sc.tube([p, q], (1.5, 1.45), tex, 6, r.uniform(.85, 1.15))
    for _ in range(4):                             # khối đá rơi quanh chân
        x = r.choice((-1, 1))*r.uniform(radius*1.8, radius*4); s = r.uniform(.8, 1.9)
        sc.tube([(x - s, s*.6, r.uniform(-1, 3)), (x + s, s*.6 + r.uniform(-.5, .8), r.uniform(-1, 3))], (s*.8, s*.75), tex, 6)
    sc.line((0, 0, 0), (0, .1, 0), .1)
    return sc.render(yaw=r.uniform(10, 40), roll=-6, pitch=r.uniform(-3, 3), scale=scale)

def barrel(seed, scale):
    sc = Scene(); r = random.Random(seed)
    tex = wood(512, 256, 14, (110, 80, 52), seed, False)
    for x in (60, 150, 350, 440): tex[:, x:x+16, :3] = (58, 52, 50)
    ys = np.linspace(-3, 3, 9); rad = [2.1 + .7*math.sin(math.pi*(y + 3)/6) for y in ys]
    sc.tube([(0, y, 0) for y in ys], rad, tex, 14)
    sc.tube([(0, 2.9, 0), (0, 3.15, 0)], (1.9, .05), tex, 14, .8)
    sc.line((0, 0, 0), (0, .1, 0), .1)
    return sc.render(yaw=20, roll=-14, pitch=r.uniform(20, 75), scale=scale)

def haze(im, fog, k, blur=0.0, dim=1.0):
    a = np.array(im).astype(np.float32)
    h = np.linspace(.75, 1.2, a.shape[0])[:, None, None]
    a[..., :3] = a[..., :3]*dim + (np.array(fog, np.float32) - a[..., :3]*dim)*np.clip(k*h, 0, .95)
    out = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')
    return out.filter(ImageFilter.GaussianBlur(blur)) if blur else out

def fish_school(layer, x, y, n, size, col, seed):
    r = random.Random(seed); d = ImageDraw.Draw(layer)
    for _ in range(n):
        fx, fy, s = (x + r.gauss(0, 70))*S, (y - LIFT + r.gauss(0, 30))*S, size*S*r.uniform(.7, 1.2)
        d.ellipse([fx - s, fy - s*.38, fx + s, fy + s*.38], fill=col)
        d.polygon([(fx + s*.8, fy), (fx + s*1.6, fy - s*.5), (fx + s*1.6, fy + s*.5)], fill=col)

def motes(layer, n, seed, top, bottom):
    r = random.Random(seed); d = ImageDraw.Draw(layer)
    for _ in range(n):
        x, y, s = r.random()*W*S, r.uniform(top, bottom)*S, r.choice((1.2, 1.6, 2.2, 3))*S*.6
        if r.random() < .08:                       # bong bóng
            s *= 4; d.ellipse([x - s, y - s, x + s, y + s], outline=(200, 240, 255, 120), width=S)
            d.ellipse([x - s*.5, y - s*.6, x - s*.1, y - s*.2], fill=(255, 255, 255, 140))
        else: d.ellipse([x - s, y - s, x + s, y + s], fill=(200, 235, 240, r.randint(50, 130)))

def reef(layer, x, y, seed):
    """Cụm sinh vật đáy: hải quỳ, ống bọt biển, sao biển, vỏ sò, sỏi."""
    r = random.Random(seed); d = ImageDraw.Draw(layer)
    for dx in (-W, 0, W):
        r = random.Random(seed); X, Y = (x + dx)*S, y*S
        for _ in range(r.randint(8, 16)):
            px, py, s = X + r.uniform(-90, 90)*S, Y + r.uniform(6, 60)*S, r.uniform(2.5, 8)*S
            c = r.randint(54, 100); d.ellipse([px - s, py - s*.6, px + s, py + s*.6], fill=(c - 20, c, c + 4, 255), outline=(16, 34, 42, 255))
        for i in range(r.randint(2, 4)):           # ống bọt biển
            px = X + r.uniform(-40, 40)*S; h = r.uniform(18, 46)*S; w = r.uniform(5, 9)*S
            col = r.choice(((128, 66, 112), (158, 92, 58), (78, 96, 140)))
            d.polygon([(px - w*.6, Y + 8*S), (px - w, Y - h), (px + w, Y - h), (px + w*.6, Y + 8*S)], fill=col)
            d.line([px - w*.5, Y - h + 4*S, px - w*.3, Y], fill=mix(col, (230, 210, 200), .4), width=2*S)
            d.ellipse([px - w, Y - h - w*.35, px + w, Y - h + w*.35], fill=mix(col, (0, 0, 0), .55), outline=mix(col, (240, 220, 200), .45), width=S)
        ax = X + r.uniform(40, 90)*S
        for k in range(17):                        # hải quỳ
            a = -math.pi*(k + .5)/17; ln = r.uniform(16, 30)*S
            pts = [(ax + math.cos(a)*ln*t + 3*S*math.sin(t*6 + k), Y + 4*S + math.sin(a)*ln*t) for t in (0, .35, .7, 1)]
            d.line(pts, fill=(186, 84, 108, 255), width=3*S); d.ellipse([pts[-1][0] - 2.5*S, pts[-1][1] - 2.5*S, pts[-1][0] + 2.5*S, pts[-1][1] + 2.5*S], fill=(236, 150, 150, 255))
        sx, sy, s = X - r.uniform(50, 90)*S, Y + r.uniform(12, 30)*S, r.uniform(11, 16)*S
        star = [(sx + math.cos(math.tau*k/10 + .3)*(s if k % 2 == 0 else s*.42), sy + math.sin(math.tau*k/10 + .3)*(s if k % 2 == 0 else s*.42)*.7) for k in range(10)]
        d.polygon(star, fill=(196, 104, 62, 255), outline=(96, 44, 34, 255))

def vines(layer, seed, n=150):
    r = random.Random(seed); d = ImageDraw.Draw(layer)
    for i in range(n):
        x, y, ln = r.random()*W, r.uniform(150, 205), r.uniform(30, 150)*r.random()**.5
        col = mix((12, 44, 44), (56, 116, 78), r.random()) + (255,)
        ph = r.random()*6
        for dx in (-W, 0, W):
            pts = [((x + dx + 6*math.sin(k*.7 + ph))*S, (y + ln*k/10)*S) for k in range(11)]
            d.line(pts, fill=col, width=2*S)
            for k in range(1, 10):
                px, py = pts[k]; side = 1 if k % 2 else -1; s = r.uniform(6, 11)*S*(1 - k/20)
                d.polygon([(px, py), (px + side*s, py + s*.25), (px + side*s*1.25, py + s), (px + side*s*.2, py + s*.55)], fill=col)

STATIC_FISH = True

def build():
    fog = (44, 118, 154)
    far = water((92, 176, 204), (33, 108, 150), (8, 40, 66), 11, .48, 4)
    l = canvas(); r = random.Random(1)
    for i in range(9):
        im = ruin(r.uniform(16, 44), r.uniform(2.4, 3.6), 300 + i, 13, arch=i % 3 == 0)
        wrap(l, im, i*W/9 + r.uniform(-40, 40), 935 - im.height/(2*S))
    a = galleon(17, broken_mast=1).render(20, -5, 9, 7.2); wrap(l, a, 360, 915 - a.height/(2*S))
    b = galleon(29, sails=False, broken_mast=0).render(-22, -6, -12, 5.6); wrap(l, b, 1690, 900 - b.height/(2*S))
    if STATIC_FISH: fish_school(l, 760, 420, 60, 5, (18, 66, 92, 255), 3); fish_school(l, 1500, 330, 40, 4, (18, 66, 92, 255), 4)
    far.alpha_composite(down(haze(l, fog, .56, 2.0)))
    mid = canvas()
    for i, (x, h, rad, arch) in enumerate(((150, 40, 3.8, True), (330, 24, 3.2, False), (1900, 34, 3.6, False))):
        im = ruin(h, rad, 40 + i, 14, arch)
        wrap(mid, haze(im, fog, .2), x, 915 - im.height/(2*S))
    s = galleon(3).render(24, -7, -6, 13.6)
    wrap(mid, haze(s, fog, .09, dim=1.08), 1050, 920 - s.height/(2*S))
    for i, (x, y, sc) in enumerate(((560, 880, 10), (640, 905, 8), (1560, 890, 11), (1650, 915, 8))):
        wrap(mid, haze(barrel(i, sc), fog, .14), x, y)
    motes(mid, 260, 7, 120, 860)
    near = canvas()
    bg.seabed(near, (9, 30, 44), (70, 156, 170), 100, (34, 120, 92))
    life = canvas()
    for i, x in enumerate((90, 520, 905, 1330, 1770)): reef(life, x, 822 + (i*13) % 22, 60 + i)
    near.alpha_composite(shade(haze(life, (10, 46, 66), .3, dim=.82), (110, 180, 190), 14, 91))
    bg.ceiling(near, (6, 22, 34), (62, 138, 156), 200, (30, 100, 80))
    vines(near, 210)
    if STATIC_FISH: fish_school(near, 1280, 280, 7, 9, (6, 26, 40, 255), 9)
    return far, down(mid), down(near)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    layers = build()
    for l, n in zip(layers, ('far', 'mid', 'near')): l.save(os.path.join(out, f'd_bg_{n}.png'))
    view = bg.in_game(layers)
    view.convert('RGB').save(os.path.join(out, 'd_view.png'))
    full = Image.new('RGBA', (W, H)); [full.alpha_composite(x) for x in layers]
    full.convert('RGB').crop((0, 150, W, 874)).save(os.path.join(out, 'd_full.png'))
