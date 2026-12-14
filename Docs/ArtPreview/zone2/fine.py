"""Kiểu 1 (rơi từng viên) với thạch anh chi tiết. Chạy: python fine.py"""
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import quartz as Q
from quartz import U, W, H, FRAMES, mix, paste

def quartz_point(length, width, tone, seed):
    """Một mũi thạch anh chúc xuống: nhiều mặt, khía ngang, vết rạn trong, tạp chất, ánh cầu vồng."""
    s = 6; w, h = width*s, length*s; r = random.Random(seed); o = 5*s
    cw, ch = int(w + 10*s), int(h + 10*s)
    X = lambda f: o + w*(f + .5); Y = lambda f: o + h*f
    tip = (X(r.uniform(-.05, .08)), Y(1.0))
    xs = (-.5, -.27, .06, .33, .5); sh = (.74, .69, .77, .70, .73)            # vai mỗi cạnh
    faces = (.72, .18, -.04, .42)                                              # >0 sáng, <0 tối
    outline = [(X(-.5), Y(0)), (X(.5), Y(0)), (X(.5), Y(sh[4])), tip, (X(-.5), Y(sh[0]))]
    mask = Image.new('L', (cw, ch), 0); ImageDraw.Draw(mask).polygon(outline, fill=255)
    body = Image.new('RGBA', (cw, ch)); d = ImageDraw.Draw(body)
    def shade(k): return mix(tone, (255, 255, 255), k) if k >= 0 else mix(tone, (26, 30, 92), -k*3)
    for i in range(4):
        a, b = xs[i], xs[i + 1]
        d.polygon([(X(a), Y(0)), (X(b), Y(0)), (X(b), Y(sh[i + 1])), (X(a), Y(sh[i]))], fill=shade(faces[i]) + (255,))
        d.polygon([(X(a), Y(sh[i])), (X(b), Y(sh[i + 1])), tip], fill=shade(faces[(i + 1) % 4]*.8 + .1) + (255,))
    # trong dần về phía mũi, gốc đục như đá
    g = np.array(body).astype(np.float32); v = np.clip((np.arange(ch) - o)/h, 0, 1)[:, None, None]
    g[..., :3] += (np.array((236, 250, 255), np.float32) - g[..., :3])*np.clip((v - .5)*.9, 0, .45)
    g[..., :3] += (np.array((120, 112, 150), np.float32) - g[..., :3])*np.clip((.22 - v)*3.2, 0, .7)
    body = Image.fromarray(np.clip(g, 0, 255).astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(body)
    fine = Image.new('RGBA', (cw, ch)); e = ImageDraw.Draw(fine)
    y = Y(.06)
    while y < Y(.7):                                                          # khía ngang đặc trưng
        i = r.randrange(4); a, b = xs[i], xs[i + 1]
        e.line([(X(a) + 3, y), (X(b) - 3, y + r.uniform(-2, 2)*s)], fill=(255, 255, 255, r.randint(60, 130)), width=s//2)
        y += r.uniform(2.2, 5.5)*s
    for _ in range(6):                                                        # vết rạn bên trong
        x, y = X(r.uniform(-.35, .35)), Y(r.uniform(.2, .8)); pts = [(x, y)]
        for _ in range(3): x += r.uniform(-.2, .2)*w; y += r.uniform(.02, .09)*h; pts.append((x, y))
        e.line(pts, fill=(255, 255, 255, 120), width=s//2)
        e.polygon(pts[:3], fill=(255, 255, 255, 46))
    for _ in range(22):
        x, y, q = X(r.uniform(-.42, .42)), Y(r.uniform(.05, .85)), r.uniform(.3, 1.1)*s
        e.ellipse([x - q, y - q, x + q, y + q], fill=r.choice(((255, 255, 255, 170), (60, 70, 150, 120))))
    for col, f in (((255, 140, 190, 90), .28), ((160, 255, 210, 80), .34), ((255, 236, 150, 80), .40)):   # ánh cầu vồng
        e.polygon([(X(.08), Y(f)), (X(.32), Y(f - .09)), (X(.32), Y(f - .05)), (X(.08), Y(f + .04))], fill=col)
    body.alpha_composite(fine); d = ImageDraw.Draw(body)
    for i in range(1, 4):
        d.line([(X(xs[i]), Y(0)), (X(xs[i]), Y(sh[i])), tip], fill=(238, 250, 255, 210), width=s//2 + 1)
    for i in range(4): d.line([(X(xs[i]), Y(sh[i])), (X(xs[i + 1]), Y(sh[i + 1]))], fill=(255, 255, 255, 190), width=s//2)
    d.line([(X(-.39), Y(.08)), (X(-.39), Y(.6))], fill=(255, 255, 255, 235), width=s + 2)    # vệt bóng
    d.line([(X(-.39), Y(.64)), (X(-.39), Y(.68))], fill=(255, 255, 255, 235), width=s + 2)
    d.line(outline + outline[:1], fill=mix(tone, (20, 24, 80), .55) + (255,), width=s + 2, joint='curve')
    d.line([(X(-.46), Y(.02)), (X(-.46), Y(sh[0] - .01)), tip], fill=(255, 255, 255, 170), width=s//2)
    out = Image.new('RGBA', (cw, ch)); out.paste(body, (0, 0), mask)
    return out.resize((cw//s, ch//s), Image.LANCZOS)

def root(seed, tone, big):
    """Ổ đá và mấy mũi con dính lại trên trần, không rơi."""
    r = random.Random(seed); im = Image.new('RGBA', (110, 84))
    for dx, ang, ln, wd in ((-27, -28, .42, 9), (26, 30, .5, 11), (-14, -12, .55, 10), (15, 14, .36, 8)):
        p = quartz_point(int(big*ln*r.uniform(.85, 1.15)), wd, mix(tone, (190, 140, 255), r.random()*.5), seed + dx)
        p = p.rotate(ang, expand=True, resample=Image.BICUBIC)
        paste(im, p, 55 + dx, 14 + p.height/2 - 6)
    d = ImageDraw.Draw(im)
    for _ in range(26):                       # ổ đá sần: nhiều cục chồng nhau, sáng viền trên
        x, y = r.gauss(55, 15), r.uniform(6, 16); q = r.uniform(4, 9)*(1 - abs(x - 55)/80)
        c = r.randint(-12, 14)
        d.ellipse([x - q*1.2, y - q, x + q*1.2, y + q], fill=(48 + c, 68 + c, 60 + c, 255), outline=(18, 28, 26, 255))
        d.arc([x - q, y - q*.8, x + q, y + q*.6], 200, 330, fill=(116 + c, 140 + c, 108 + c, 255), width=2)
    for _ in range(14):
        x, y, q = r.uniform(34, 78), r.uniform(12, 20), r.uniform(1.5, 3.5)
        d.polygon([(x - q, y), (x, y - q), (x + q, y), (x, y + q*1.8)], fill=mix(tone, (255, 255, 255), r.random()*.6) + (255,))
    return im

def halo(col, w, h):
    im = Image.new('RGBA', (w + 40, h + 40)); ImageDraw.Draw(im).ellipse([20, 20, 20 + w, 20 + h], fill=col + (70,))
    return im.filter(ImageFilter.GaussianBlur(12))

def shatter(fx, x, y, age, col, seed):
    if not 0 <= age < 20: return
    r = random.Random(seed); u = age/20; d = ImageDraw.Draw(fx)
    for i in range(18):                                          # mảnh vỡ có mặt sáng mặt tối
        a = r.uniform(math.pi*1.04, math.pi*1.96); sp = r.uniform(.25, 1)*86
        px = x + math.cos(a)*sp*u*1.6; py = min(y + 5, y + math.sin(a)*sp*u*1.2 + 96*u*u)
        s = r.uniform(3.5, 10); rot = r.uniform(0, math.tau) + u*r.uniform(-9, 9)
        P = lambda k, m: (px + math.cos(rot + k)*s*m, py + math.sin(rot + k)*s*m)
        al = int(255*(1 - u*u))
        d.polygon([P(0, 1.7), P(2.2, .7), P(3.6, .9), P(5.0, .6)], fill=mix(col, (255, 255, 255), .3) + (al,), outline=(240, 250, 255, al))
        d.polygon([P(0, 1.7), P(2.2, .7), P(0, 0)], fill=(255, 255, 255, al))
        d.polygon([P(0, 1.7), P(5.0, .6), P(0, 0)], fill=mix(col, (30, 40, 110), .4) + (al,))
    if age < 6:
        q = age/6
        d.ellipse([x - 14 - 50*q, y - 4 - 14*q, x + 14 + 50*q, y + 4 + 14*q], outline=(225, 245, 255, int(230*(1 - q))), width=3)
        for i in range(11):
            a = math.pi + math.pi*(i + .5)/11; l = 26 + 40*q
            d.line([x + math.cos(a)*l*.4, y + math.sin(a)*l*.4, x + math.cos(a)*l, y + math.sin(a)*l], fill=(255, 255, 255, int(240*(1 - q))), width=2)
    for i in range(10):
        s = 4 + 16*u*r.random(); px = x + r.uniform(-60, 60)*u; py = y - 10*u - r.random()*12
        d.ellipse([px - s, py - s*.55, px + s, py + s*.55], fill=(196, 214, 236, int(80*(1 - u))))
    for i in range(6):
        if (age + i) % 4 < 2: Q.sparkle(d, x + r.uniform(-55, 55)*u, y - r.uniform(0, 46)*(1 - u*.5), 5, int(230*(1 - u)))

WARN, ACC, REGROW = 14, 2.6, 26
XS = (3.0, 3.75, 4.5, 5.25, 5.95)                  # hốc rương ở x = 7,6: không viên nào rơi gần đó
ORDER = (0, 34, 17, 51, 68)
TONES = ((138, 206, 255), (170, 160, 255), (132, 226, 244), (160, 184, 255), (190, 150, 255))
LEN = ((92, 33), (78, 28), (104, 36), (82, 30), (88, 32))
POINTS = [quartz_point(l, w, c, 5 + i) for i, ((l, w), c) in enumerate(zip(LEN, TONES))]
ROOTS = [root(30 + i, c, LEN[i][0]) for i, c in enumerate(TONES)]

def falling(im, fx, t, i, ceil_y, floor_y):
    x = XS[i]*U; top = ceil_y[int(x)] - 6; sprite, col = POINTS[i], TONES[i]
    age = (t - ORDER[i]) % FRAMES; h = sprite.height; floor = floor_y[int(x)]
    n = int(math.ceil(math.sqrt(2*max(1.0, floor - top - h)/ACC)))
    paste(im, ROOTS[i], x, top + ROOTS[i].height/2 - 12)
    glow = halo(col, sprite.width, sprite.height); d = ImageDraw.Draw(fx)
    if age < WARN:                                                  # rung, nứt gốc, rụng vụn
        k = age/WARN; j = random.Random(t*7 + i).choice((-3, -2, 2, 3))
        paste(im, glow, x + j, top + h/2); paste(im, sprite, x + j, top + h/2)
        r = random.Random(i + t//2)
        d.line([(x - 15, top + 9), (x - 5, top + 14), (x + 2, top + 8), (x + 13, top + 13)], fill=(255, 255, 255, int(255*k)), width=2)
        for m in range(7):
            u = (k + m*.15) % 1.0; px = x + r.uniform(-20, 20); py = top + 10 + u*110; q = 2 + 1.5*r.random()
            d.polygon([(px - q, py), (px, py - q*1.6), (px + q, py), (px, py + q)], fill=(224, 240, 255, int(235*(1 - u))))
        d.ellipse([x - 8 - 14*k, floor - 3 - 3*k, x + 8 + 14*k, floor + 3 + 3*k], outline=mix(col, (255, 255, 255), .4) + (int(170*k),), width=2)
    elif age < WARN + n:
        k = age - WARN; y = min(floor - h, top + .5*ACC*k*k)
        for g in (2, 1):
            gy = min(floor - h, top + .5*ACC*max(0, k - g)**2)
            ghost = sprite.copy(); ghost.putalpha(ghost.getchannel('A').point(lambda v: v*(3 - g)//8)); paste(im, ghost, x, gy + h/2)
        paste(im, glow, x, y + h/2); paste(im, sprite, x, y + h/2)
        for dx in (-9, 0, 9): d.line([x + dx, y - 40 + abs(dx), x + dx, y - 6], fill=(220, 240, 255, 110), width=2)
    else:
        a2 = age - WARN - n
        shatter(fx, x, floor - 4, a2, col, 70 + i)
        g = min(1.0, max(0.0, (a2 - 8)/REGROW))
        if g > .03:
            s = sprite.resize((max(2, int(sprite.width*g)), max(2, int(h*g))), Image.LANCZOS)
            paste(im, s, x, top + s.height/2)
    if (t + i*11) % 29 < 6 and age > WARN + n + 34:
        Q.sparkle(ImageDraw.Draw(fx), x - 5, top + h*.32, 4 + (t + i*11) % 29, 235)

def decor(base, floor_y, ceil_y):
    r = random.Random(12)
    for x, tone in ((1.15, (178, 140, 255)), (2.2, (140, 208, 255)), (6.55, (255, 160, 220)), (8.15, (140, 208, 255))):
        for k in range(5):
            p = quartz_point(int(r.uniform(22, 50)), int(r.uniform(9, 17)), tone, int(x*10) + k)
            p = p.rotate(180 + (k - 2)*17 + r.uniform(-7, 7), expand=True, resample=Image.BICUBIC)
            paste(base, p, x*U + (k - 2)*12, floor_y[int(x*U)] - p.height/2 + 12)

def scene(base, ceil_y, floor_y, t):
    im = base.copy(); fx = Image.new('RGBA', (W, H))
    for i in range(len(XS)): falling(im, fx, t, i, ceil_y, floor_y)
    u = t/FRAMES
    x = 1.7*U + max(0.0, min(1.0, (u - .25)/.6))*1.9*U
    y = 2.3*U + max(0.0, min(1.0, u/.25))*2.3*U + 5*math.sin(t*.3)
    paste(im, Q.DIVER[(t//2) % len(Q.DIVER)], x, y)
    im.alpha_composite(fx)
    return im.convert('RGB')

if __name__ == '__main__':
    base, ceil_y, floor_y = Q.cave()
    decor(base, floor_y, ceil_y)
    chest = Q.CHEST.resize((int(Q.CHEST.width*1.1), int(Q.CHEST.height*1.1)), Image.LANCZOS)
    paste(base, chest, 7.55*U, floor_y[int(7.55*U)] - chest.height/2 + 14)
    frames = [scene(base, ceil_y, floor_y, t).resize((W*3//2, H*3//2), Image.LANCZOS) for t in range(FRAMES)]
    picks = (8, 22, 40, 70)
    mixed = Image.new('RGB', (frames[0].width*2, frames[0].height*2))
    for i, t in enumerate(picks): mixed.paste(frames[t], ((i % 2)*frames[0].width, (i//2)*frames[0].height))
    pal = mixed.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save('quartz_fine.gif', save_all=True, append_images=q[1:], duration=Q.MS, loop=0)
    mixed.resize((mixed.width*2//3, mixed.height*2//3)).save('fine_strip.png')
    frames[8].save('fine_still.png')
