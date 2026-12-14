"""3 kiểu thạch anh rơi trong hang rương (Khu 2). Chạy: python quartz.py"""
import glob, math, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import os
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../')
sys.path.insert(0, P + 'Docs/ArtPreview/zone1'); sys.dont_write_bytecode = True
import terrain as T
import bg as B
ART = P + 'Assets/_Project/Art/'

U = 80
W, H = 9*U, 8*U
FRAMES, MS = 84, 50
FLOOR, CEIL = 6.75*U, 1.55*U

def cave():
    T.U, T.W, T.H = U, W, H
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    n = (T.fbm(W, H, .7*U, 41, 4) - .5)*.55*U
    top = Y + n < CEIL + np.abs(X - 5.2*U)/U*.07*U
    shaft = (np.abs(X + n*.5 - 1.7*U) < 1.05*U) & (Y < 3*U)          # lối xuống từ phía trên
    bot = Y + n*.7 > FLOOR
    side = (X + n < .55*U) | (X + n > 8.5*U)
    mask = ((top | side) & ~shaft) | bot
    wx = (T.fbm(W, H, .7*U, 43) - .5)*.45*U; wy = (T.fbm(W, H, .7*U, 44) - .5)*.45*U
    rock = T.shade_rock(mask, np.zeros_like(mask), 3, 47, X, Y, X + wx, Y + wy)
    base = B.water((34, 82, 122), (16, 46, 84), (6, 18, 44), 5, .3, 6).resize((W, H), Image.LANCZOS)
    glow = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(glow)
    d.ellipse([5.4*U, 4.6*U, 8.6*U, 7.4*U], fill=(255, 210, 120, 70))
    base.alpha_composite(glow.filter(ImageFilter.GaussianBlur(40)))
    base.alpha_composite(rock)
    ceil_y = [next((y for y in range(int(.3*U), H) if not mask[y, x]), int(CEIL)) for x in range(W)]
    floor_y = [next((y for y in range(int(4*U), H) if mask[y, x]), int(FLOOR)) for x in range(W)]
    return base, ceil_y, floor_y

# ------------------------------------------------------------ tinh thể
def mix(a, b, k): return tuple(int(x + (y - x)*k) for x, y in zip(a, b))

def crystal(length, width, col, seed):
    """Lăng trụ thạch anh chúc đầu nhọn xuống; gốc ở mép trên."""
    s = 4; w, h = int(width*s), int(length*s); r = random.Random(seed)
    im = Image.new('RGBA', (w + 8*s, h + 8*s)); d = ImageDraw.Draw(im); o = 4*s
    a, b, c = (o, o), (o + w, o), (o + w/2 + r.uniform(-.08, .08)*w, o + h)
    ls, rs = (o + w*.05, o + h*.72), (o + w*.95, o + h*.68)
    m = o + w*.42
    d.polygon([a, (m, o), (m, o + h*.74), ls], fill=mix(col, (255, 255, 255), .6) + (235,))
    d.polygon([(m, o), (o + w*.74, o), (o + w*.74, o + h*.7), (m, o + h*.74)], fill=col + (225,))
    d.polygon([(o + w*.74, o), b, rs, (o + w*.74, o + h*.7)], fill=mix(col, (20, 30, 90), .4) + (235,))
    d.polygon([ls, (m, o + h*.74), c], fill=mix(col, (255, 255, 255), .3) + (240,))
    d.polygon([(m, o + h*.74), (o + w*.74, o + h*.7), c], fill=mix(col, (30, 40, 100), .2) + (240,))
    d.polygon([(o + w*.74, o + h*.7), rs, c], fill=mix(col, (16, 22, 70), .5) + (240,))
    d.line([a, b, rs, c, ls, a], fill=mix(col, (255, 255, 255), .75) + (255,), width=s)
    d.line([(m, o + h*.06), (m, o + h*.6)], fill=(255, 255, 255, 210), width=s)
    return im.resize((im.width//s, im.height//s), Image.LANCZOS)

def paste(im, s, cx, cy):
    x, y = int(cx - s.width/2), int(cy - s.height/2)
    if x < im.width and y < im.height and x + s.width > 0 and y + s.height > 0:
        im.alpha_composite(s, (max(x, 0), max(y, 0)), (max(-x, 0), max(-y, 0)))

def hang(im, s, x, top, scale=1.0, jitter=0, angle=0):
    if scale <= .03: return
    if scale < 1: s = s.resize((max(2, int(s.width*scale)), max(2, int(s.height*scale))), Image.LANCZOS)
    if angle: s = s.rotate(angle, expand=True, resample=Image.BICUBIC)
    paste(im, s, x + jitter, top + s.height/2)

def sparkle(d, x, y, r, al):
    d.line([x - r, y, x + r, y], fill=(255, 255, 255, al), width=2); d.line([x, y - r, x, y + r], fill=(255, 255, 255, al), width=2)

def shatter(fx, x, y, age, col, seed, n, spread, size):
    """Vỡ vụn khi chạm đáy: mảnh văng ra, bụi và tia sáng. age tính theo khung."""
    if not 0 <= age < 16: return
    d = ImageDraw.Draw(fx); r = random.Random(seed); u = age/16
    for i in range(n):
        a = r.uniform(math.pi*1.05, math.pi*1.95); sp = r.uniform(.3, 1)*spread
        px = x + math.cos(a)*sp*u*1.5; py = y + math.sin(a)*sp*u + spread*1.1*u*u; py = min(py, y + 4)
        s = r.uniform(.45, 1)*size; rot = r.uniform(0, math.tau) + u*r.uniform(-8, 8)
        pts = [(px + math.cos(rot + k*2.1)*s*(1.6 if k == 0 else .7), py + math.sin(rot + k*2.1)*s*(1.6 if k == 0 else .7)) for k in range(3)]
        d.polygon(pts, fill=mix(col, (255, 255, 255), r.uniform(.2, .7)) + (int(255*(1 - u*u)),))
    if age < 5:
        q = age/5
        for i in range(9):
            a = math.tau*i/9; l = spread*(.3 + .7*q)
            d.line([x + math.cos(a)*l*.4, y + math.sin(a)*l*.2, x + math.cos(a)*l, y + math.sin(a)*l*.5], fill=(255, 255, 255, int(220*(1 - q))), width=2)
    for i in range(7):
        s = 5 + 14*u*r.random(); px = x + r.uniform(-1, 1)*spread*u; py = y - 8*u - r.random()*10
        d.ellipse([px - s, py - s*.6, px + s, py + s*.6], fill=mix(col, (210, 220, 235), .7) + (int(90*(1 - u)),))

# mỗi viên: đứng yên -> rung (báo trước) -> rơi nhanh dần -> vỡ -> mọc lại
WARN, ACC, REGROW = 13, 2.6, 24

def drop(im, fx, t, start, x, top, floor, sprite, col, seed, shards=14, spread=70, size=8):
    """start: khung bắt đầu rung trong vòng lặp FRAMES."""
    age = (t - start) % FRAMES
    h = sprite.height; fall = max(1.0, floor - top - h); n = int(math.ceil(math.sqrt(2*fall/ACC)))
    d = ImageDraw.Draw(fx)
    if age < WARN:
        j = (random.Random(t*7 + seed).choice((-3, -2, 2, 3))); hang(im, sprite, x, top, jitter=j)
        r = random.Random(seed + t//2)
        for i in range(5):                                        # bụi rụng báo trước
            u = (age/WARN + i*.21) % 1.0; px = x + r.uniform(-16, 16); py = top + 8 + u*90
            d.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(220, 235, 255, int(220*(1 - u))))
        for k in (1, 2):                                          # vạch chỉ chỗ sẽ rơi
            d.ellipse([x - 20*k*.6, floor - 4*k*.6, x + 20*k*.6, floor + 4*k*.6], outline=mix(col, (255, 255, 255), .4) + (int(150*age/WARN),), width=2)
    elif age < WARN + n:
        k = age - WARN; y = min(floor - h, top + .5*ACC*k*k)
        for g in (2, 1):
            gk = max(0, k - g); gy = min(floor - h, top + .5*ACC*gk*gk)
            ghost = sprite.copy(); ghost.putalpha(ghost.getchannel('A').point(lambda v: v*(3 - g)//8)); paste(im, ghost, x, gy + h/2)
        paste(im, sprite, x, y + h/2)
        d.line([x, y - 46, x, y - 6], fill=(230, 244, 255, 130), width=2)
    else:
        a2 = age - WARN - n
        shatter(fx, x, floor - 4, a2, col, seed, shards, spread, size)
        hang(im, sprite, x, top, scale=min(1.0, max(0.0, (a2 - 8)/REGROW)))
    if age > WARN + n + 40 or age < 0:
        if (t + seed) % 23 < 5: sparkle(d, x - 4, top + h*.35, 7, 220)

WHITE, VIOLET, ROSE = (150, 214, 255), (180, 128, 255), (255, 150, 214)

def style_rain(im, fx, t, ceil_y, floor_y):
    """1. Từng viên rơi lần lượt, kiểu mưa nhỏ giọt."""
    xs = (3.15, 3.95, 4.7, 5.5, 6.3, 7.15, 7.9)
    order = (0, 42, 18, 60, 9, 51, 30)
    for i, x in enumerate(xs):
        x = x*U; top = ceil_y[int(x)] - 10
        drop(im, fx, t, order[i], x, top, floor_y[int(x)], SMALL[i % len(SMALL)], WHITE, 10 + i)

def style_cluster(im, fx, t, ceil_y, floor_y):
    """2. Cả chùm lớn gãy rụng, vỡ tung rộng."""
    for i, (x, start) in enumerate(((3.6, 0), (5.45, 28), (7.3, 56))):
        x = x*U; top = ceil_y[int(x)] - 12
        for dx, sp in ((-24, SIDE_L), (24, SIDE_R)):          # hai viên con bám theo
            drop(im, fx, t, start + 2, x + dx, top, floor_y[int(x + dx)], sp, VIOLET, 40 + i*3 + dx, 10, 60, 7)
        drop(im, fx, t, start, x, top, floor_y[int(x)], BIG, VIOLET, 60 + i, 30, 120, 12)

def style_sweep(im, fx, t, ceil_y, floor_y):
    """3. Trận mưa mảnh vụn quét ngang, chừa một khe an toàn."""
    xs = [3.0 + i*.42 for i in range(13)]
    for wave, (start, gap) in enumerate(((0, 8), (FRAMES//2, 3))):
        for i, x in enumerate(xs):
            if abs(i - gap) <= 1: continue
            x = x*U; top = ceil_y[int(x)] - 6
            drop(im, fx, t, start + i, x, top, floor_y[int(x)], TINY[(i + wave) % len(TINY)], ROSE, 100 + wave*20 + i, 7, 42, 6)

SMALL = [crystal(l, w, WHITE, i) for i, (l, w) in enumerate(((66, 22), (52, 18), (76, 24), (58, 20)))]
BIG = crystal(104, 42, VIOLET, 7); SIDE_L = crystal(62, 20, VIOLET, 8).rotate(-14, expand=True); SIDE_R = crystal(54, 18, VIOLET, 9).rotate(14, expand=True)
TINY = [crystal(l, w, ROSE, i + 20) for i, (l, w) in enumerate(((34, 12), (28, 10), (40, 13)))]

DIVER = [Image.open(f).convert('RGBA') for f in sorted(glob.glob(ART + 'Characters/PlayerBasicSuit/player_basic_swim_*.png'))]
DIVER = [d.resize((int(d.width*U/180*.9), int(d.height*U/180*.9)), Image.LANCZOS) for d in DIVER]
CHEST = Image.open(ART + 'Levels/Zone1/chest_closed.png').convert('RGBA')

def gems(base, floor_y):
    """Cụm thạch anh mọc ở đáy và vụn rơi vãi quanh rương."""
    r = random.Random(33)
    for x, col in ((1.2, VIOLET), (2.3, WHITE), (6.3, ROSE), (8.0, WHITE)):
        for k in range(4):
            s = crystal(r.uniform(20, 46), r.uniform(9, 16), col, int(x*10) + k).rotate(180 + r.uniform(-34, 34), expand=True, resample=Image.BICUBIC)
            paste(base, s, x*U + (k - 1.5)*13, floor_y[int(x*U)] - s.height/2 + 10)
    d = ImageDraw.Draw(base)
    for _ in range(60):
        x = r.uniform(2.8, 8.2)*U; y = floor_y[int(x)] + r.uniform(-3, 8); s = r.uniform(2, 5)
        d.polygon([(x - s, y), (x, y - s*1.3), (x + s, y)], fill=mix(r.choice((WHITE, VIOLET, ROSE)), (255, 255, 255), .3) + (210,))

NAMES = ['1. Rơi lần lượt từng viên', '2. Cả chùm gãy, vỡ tung', '3. Mưa mảnh quét ngang, chừa khe']

if __name__ == '__main__':
    base, ceil_y, floor_y = cave()
    gems(base, floor_y)
    chest = CHEST.resize((int(CHEST.width*1.1), int(CHEST.height*1.1)), Image.LANCZOS)
    paste(base, chest, 7.0*U, floor_y[int(7.0*U)] - chest.height/2 + 14)
    title = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30)
    cw, ch = W, H
    frames = []
    for t in range(FRAMES):
        sheet = Image.new('RGB', (cw*3 + 16, ch + 46), (10, 20, 32)); d = ImageDraw.Draw(sheet)
        for i, (name, fn) in enumerate(zip(NAMES, (style_rain, style_cluster, style_sweep))):
            im = base.copy(); fx = Image.new('RGBA', (W, H))
            fn(im, fx, t, ceil_y, floor_y)
            u = t/FRAMES                                            # người chơi chờ ở cửa rồi bơi vào
            x = 1.7*U + max(0.0, min(1.0, (u - .25)/.6))*1.9*U
            y = 2.3*U + max(0.0, min(1.0, u/.25))*2.3*U + 5*math.sin(t*.3)
            paste(im, DIVER[(t//2) % len(DIVER)], x, y)
            im.alpha_composite(fx)
            x0 = i*(cw + 8); sheet.paste(im.convert('RGB'), (x0, 46)); d.text((x0 + 12, 6), name, fill='white', font=title)
        frames.append(sheet.resize((sheet.width*3//4, sheet.height*3//4), Image.LANCZOS))
    picks = (6, 18, 34, 62)
    mixed = Image.new('RGB', (frames[0].width, frames[0].height*len(picks)))
    for i, t in enumerate(picks): mixed.paste(frames[t], (0, i*frames[0].height))
    pal = mixed.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save('quartz_options.gif', save_all=True, append_images=q[1:], duration=MS, loop=0)
    mixed.resize((mixed.width*2//3, mixed.height*2//3)).save('strip.png')
