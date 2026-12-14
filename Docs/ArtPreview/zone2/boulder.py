"""3 kiểu đá chặn lối, chỉ kỹ năng cá mập mới phá được. Chạy: python boulder.py"""
import glob, math, random, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
import os
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../')
sys.path.insert(0, P + 'Docs/ArtPreview/zone1'); sys.dont_write_bytecode = True
import terrain as T
import bg as B
ART = P + 'Assets/_Project/Art/'

U = 80
W, H = 12*U, 7*U
FRAMES, MS = 92, 50
SHOOT, CHARGE, FIRE, HIT = 10, 24, 42, 49
BX, BY = 7.2*U, 3.6*U                      # tâm tảng đá
BW, BH = 2.7*U, 4.3*U

def terrain(mask, seed, pal=None, cell=None):
    T.U, T.W, T.H = U, W, H
    old = T.PAL[3]
    if pal: T.PAL[3] = dict(old, **pal)
    if cell: T.PAL[3] = dict(T.PAL[3], cell=cell)
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    wx = (T.fbm(W, H, .7*U, seed) - .5)*.4*U; wy = (T.fbm(W, H, .7*U, seed + 1) - .5)*.4*U
    im = T.shade_rock(mask, np.zeros_like(mask), 3, seed + 3, X, Y, X + wx, Y + wy)
    T.PAL[3] = old
    return im

def corridor():
    T.U, T.W, T.H = U, W, H
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    n = (T.fbm(W, H, .8*U, 61, 4) - .5)*.9*U
    wall = np.abs(X - BX)/U
    top = 1.75*U - np.clip(wall/2.4 - .3, 0, 1)*.9*U; bot = 5.5*U + np.clip(wall/2.4 - .3, 0, 1)*.8*U
    rock = terrain((Y + n < top) | (Y + n > bot), 63)
    base = B.water((86, 170, 200), (34, 108, 150), (8, 40, 66), 9, .45, 4).resize((W, H), Image.LANCZOS)
    r = random.Random(3); d = ImageDraw.Draw(base)
    for _ in range(120):
        x, y, s = r.random()*W, r.random()*H, r.choice((1, 1.5, 2))
        d.ellipse([x - s, y - s, x + s, y + s], fill=(170, 225, 240, 255))
    base.alpha_composite(rock)
    return base

def boulder_mask(seed, rough):
    T.U, T.W, T.H = U, W, H
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    ang = np.arctan2((Y - BY)/BH, (X - BX)/BW)
    r = np.hypot((X - BX)/(BW/2), (Y - BY)/(BH/2))
    edge = (T.fbm(W, H, .55*U, seed, 4) - .5)*rough
    return r + edge < 1.02

# vết nứt toả ra từ giữa (chỗ cá mập sẽ đập vào)
def cracks(seed, n=9, reach=1.0):
    r = random.Random(seed); out = []
    for i in range(n):
        a = math.tau*i/n + r.uniform(-.25, .25); x, y = BX + r.uniform(-8, 8), BY + r.uniform(-8, 8); pts = [(x, y)]
        for _ in range(7):
            a2 = a + r.uniform(-.7, .7); x += math.cos(a2)*r.uniform(10, 24); y += math.sin(a2)*r.uniform(14, 34)*reach; pts.append((x, y))
        out.append(pts)
    return out

def clip(layer, mask):
    layer.putalpha(ImageChops.multiply(layer.getchannel('A'), Image.fromarray((mask*255).astype(np.uint8)))); return layer

def shark_mark(d, cx, cy, s, col, w):
    """Dấu khắc hình cá mập (mũi quay phải): gợi ý phải dùng kỹ năng cá mập."""
    pts = [(1.18, .02), (.82, -.16), (.34, -.27), (.06, -.82), (-.1, -.8), (-.16, -.26), (-.66, -.11), (-1.12, -.62), (-.98, -.04),
           (-1.1, .42), (-.64, .09), (-.24, .22), (-.3, .66), (-.14, .66), (.22, .25), (.7, .2)]
    xy = [(cx + x*s, cy + y*s) for x, y in pts]
    d.polygon(xy, fill=col)
    d.line(xy + xy[:1], fill=col, width=max(1, w//2), joint='curve')
    hole = (12, 22, 34, col[3] if len(col) > 3 else 255)
    d.ellipse([cx + .72*s - 4, cy - .06*s - 4, cx + .72*s + 4, cy - .06*s + 4], fill=hole)
    for k in range(3):
        x = cx + (.3 - k*.11)*s
        d.line([x, cy - .08*s, x - .05*s, cy + .14*s], fill=hole, width=3)

def voronoi_pieces(img, mask, seed, n=22):
    r = np.random.default_rng(seed)
    ys, xs = np.nonzero(mask); pick = r.choice(len(xs), n, replace=False)
    sx, sy = xs[pick], ys[pick]
    Y, X = np.mgrid[0:H, 0:W]
    T.U, T.W, T.H = U, W, H
    jx = (T.fbm(W, H, .25*U, seed, 2) - .5)*.35*U; jy = (T.fbm(W, H, .25*U, seed + 5, 2) - .5)*.35*U
    d = np.stack([(X + jx - x)**2 + (Y + jy - y)**2 for x, y in zip(sx, sy)])
    ident = np.argmin(d, 0)
    arr = np.array(img); out = []
    for i in range(n):
        m = (ident == i) & (arr[..., 3] > 30)
        if m.sum() < 60: continue
        a = arr.copy(); a[~m] = 0
        piece = Image.fromarray(a, 'RGBA'); box = piece.getbbox()
        out.append((piece.crop(box), ((box[0] + box[2])/2, (box[1] + box[3])/2)))
    return out

# ------------------------------------------------------------ 3 kiểu
def style_crack():
    mask = boulder_mask(11, .3)
    im = terrain(mask, 12, dict(dark=(20, 26, 40), mid=(72, 86, 106), light=(150, 170, 188), top=(150, 160, 170), rim=(200, 224, 240)), .7)
    lines = cracks(5)
    def glow(t):
        l = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(l)
        k = .65 + .35*math.sin(t*.3)
        for pts in lines:
            d.line(pts, fill=(60, 220, 255, int(235*k)), width=6); d.line(pts, fill=(225, 252, 255, int(255*k)), width=2)
        shark_mark(d, BX, BY, 62, (200, 250, 255, int(255*k)), 6)
        clip(l, mask)
        g = l.filter(ImageFilter.GaussianBlur(9)); g.alpha_composite(l); return g
    return im, mask, glow, voronoi_pieces(im, mask, 4), (120, 220, 255)

def style_crystal():
    mask = boulder_mask(21, .26)
    im = terrain(mask, 22, dict(dark=(34, 20, 56), mid=(100, 74, 128), light=(182, 150, 200), top=(170, 150, 186), rim=(236, 210, 255)), .55)
    r = random.Random(9); d = ImageDraw.Draw(im)
    spikes = []
    for cx, cy, s, a0 in ((BX - 52, BY + 122, 100, -1.9), (BX + 60, BY + 128, 84, -1.2), (BX - 70, BY - 118, 72, 2.2), (BX + 66, BY - 112, 92, 1.0), (BX - 96, BY + 10, 54, 3.1), (BX + 98, BY + 26, 60, .1)):
        for i in range(4):
            a = a0 + r.uniform(-.55, .55); ln = s*r.uniform(.5, 1); w = ln*.17
            ex, ey = cx + math.cos(a)*ln, cy + math.sin(a)*ln; nx, ny = -math.sin(a)*w, math.cos(a)*w
            mx, my = cx + math.cos(a)*ln*.75, cy + math.sin(a)*ln*.75
            d.polygon([(cx - nx, cy - ny), (mx - nx, my - ny), (ex, ey), (mx + nx, my + ny), (cx + nx, cy + ny)], fill=(150, 92, 232, 255), outline=(62, 32, 110, 255))
            d.polygon([(cx - nx, cy - ny), (mx - nx, my - ny), (ex, ey), (cx, cy)], fill=(206, 170, 255, 255))
            spikes.append((ex, ey))
    mask = np.asarray(im.getchannel('A')) > 120
    def glow(t):
        l = Image.new('RGBA', (W, H)); e = ImageDraw.Draw(l)
        k = .65 + .35*math.sin(t*.26)
        e.ellipse([BX - 72, BY - 72, BX + 72, BY + 72], outline=(230, 180, 255, int(255*k)), width=5)
        e.ellipse([BX - 84, BY - 84, BX + 84, BY + 84], outline=(190, 130, 255, int(170*k)), width=2)
        for i in range(12):
            a = math.tau*i/12 + t*.02
            e.line([BX + math.cos(a)*73, BY + math.sin(a)*73, BX + math.cos(a)*83, BY + math.sin(a)*83], fill=(240, 205, 255, int(230*k)), width=4)
        shark_mark(e, BX, BY, 56, (245, 225, 255, int(255*k)), 6)
        g = l.filter(ImageFilter.GaussianBlur(10)); g.alpha_composite(l)
        x, y = spikes[(t//5) % len(spikes)]; q = (t % 5)/5; ee = ImageDraw.Draw(g)
        s = 12*math.sin(math.pi*q)
        ee.line([x - s, y, x + s, y], fill=(255, 255, 255, 230), width=2); ee.line([x, y - s, x, y + s], fill=(255, 255, 255, 230), width=2)
        return g
    return im, mask, glow, voronoi_pieces(im, mask, 14, 26), (205, 150, 255)

def style_ruin():
    """Khối đền đổ xếp chồng, khắc hình cá mập."""
    T.U, T.W, T.H = U, W, H
    stone = terrain(np.ones((H, W), bool), 33, dict(dark=(52, 56, 50), mid=(132, 134, 112), light=(196, 194, 162), top=(180, 176, 140), rim=(230, 232, 196), crust=((76, 120, 76), (150, 120, 76), (90, 110, 96))), 2.2)
    stone = Image.fromarray(np.dstack([np.array(B.water((150, 152, 126), (122, 126, 104), (96, 100, 84), 0, 0, 3).resize((W, H)))[..., :3], np.full((H, W), 255)]).astype(np.uint8), 'RGBA')
    n = (T.fbm(W, H, 14, 71, 4) - .5)*90 + (T.noise(W, H, 5, 72) - .5)*40 + (T.fbm(W, H, 90, 73, 3) - .5)*70
    arr = np.array(stone).astype(np.float32); arr[..., :3] += n[..., None]
    moss = np.clip((T.fbm(W, H, 60, 74, 3) - .55)*6, 0, 1)[..., None]
    arr[..., :3] += (np.array((66, 118, 70), np.float32) - arr[..., :3])*moss*.75
    stone = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA')
    r = random.Random(17)
    im = Image.new('RGBA', (W, H)); pieces = []
    rows = ((1.95, 2.6), (2.6, 3.35), (3.35, 4.15), (4.15, 4.9), (4.9, 5.65))
    for i, (y0, y1) in enumerate(rows):
        cuts = [BX - BW*.55 + r.uniform(-14, 8)]
        while cuts[-1] < BX + BW*.45: cuts.append(cuts[-1] + r.uniform(.8, 1.5)*U)
        for x0, x1 in zip(cuts, cuts[1:]):
            a = r.uniform(-3.5, 3.5)
            m = Image.new('L', (W, H), 0); d = ImageDraw.Draw(m)
            quad = [(x0 + 3, y0*U + r.uniform(0, 8)), (x1 - 3, y0*U + r.uniform(0, 8)), (x1 - 3 + r.uniform(-5, 5), y1*U - 2), (x0 + 3 + r.uniform(-5, 5), y1*U - 2)]
            cx, cy = (x0 + x1)/2, (y0 + y1)/2*U; ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
            quad = [(cx + (x - cx)*ca - (y - cy)*sa, cy + (x - cx)*sa + (y - cy)*ca) for x, y in quad]
            d.polygon(quad, fill=255)
            block = Image.new('RGBA', (W, H)); block.paste(stone, (0, 0), m)
            up = ImageChops.subtract(m, ImageChops.offset(m, 0, 6)); dn = ImageChops.subtract(m, ImageChops.offset(m, 0, -9))
            lt = ImageChops.subtract(m, ImageChops.offset(m, 6, 0))
            for edge, col in ((up, (226, 226, 190)), (lt, (200, 204, 172)), (dn, (40, 42, 38))):
                block.paste(Image.new('RGBA', (W, H), col + (255,)), (0, 0), edge)
            e = ImageDraw.Draw(block)
            e.line(quad + quad[:1], fill=(30, 32, 30, 255), width=3)
            im.alpha_composite(block)
            box = m.getbbox(); pieces.append((block.crop(box), ((box[0] + box[2])/2, (box[1] + box[3])/2)))
    mask = np.asarray(im.getchannel('A')) > 120
    d = ImageDraw.Draw(im)
    d.ellipse([BX - 80, BY - 76, BX + 80, BY + 76], fill=(104, 108, 90, 255), outline=(40, 42, 36, 255), width=7)
    d.ellipse([BX - 68, BY - 64, BX + 68, BY + 64], outline=(196, 196, 158, 255), width=3)
    shark_mark(d, BX + 2, BY + 3, 52, (38, 40, 34, 255), 9)
    def glow(t):
        l = Image.new('RGBA', (W, H)); e = ImageDraw.Draw(l)
        k = .5 + .5*math.sin(t*.22)
        shark_mark(e, BX, BY, 52, (255, 214, 110, int(100 + 155*k)), 6)
        g = l.filter(ImageFilter.GaussianBlur(8)); g.alpha_composite(l); return g
    pieces.append((im.crop((int(BX - 80), int(BY - 76), int(BX + 80), int(BY + 76))), (BX, BY)))
    return im, mask, glow, pieces, (255, 214, 120)

# ------------------------------------------------------------ diễn hoạt
DIVER = [Image.open(f).convert('RGBA') for f in sorted(glob.glob(ART + 'Characters/PlayerBasicSuit/player_basic_swim_*.png'))]
DIVER = [d.resize((int(d.width*U/180), int(d.height*U/180)), Image.LANCZOS) for d in DIVER]
SHARK = [Image.open(f).convert('RGBA') for f in sorted(glob.glob(ART + 'Weapons/SharkSkill/skill_shark_*.png'))]
BUL = Image.open(ART + 'Combat/bullet_basic.png').convert('RGBA'); BUL = BUL.crop(BUL.getbbox()); BUL = BUL.resize((48, max(8, int(48*BUL.height/BUL.width))), Image.LANCZOS)

def paste(im, s, cx, cy):
    x, y = int(cx - s.width/2), int(cy - s.height/2)
    if x < im.width and y < im.height and x + s.width > 0 and y + s.height > 0:
        im.alpha_composite(s, (max(x, 0), max(y, 0)), (max(-x, 0), max(-y, 0)))

def burst(d, x, y, r, al, col, seed, n=12):
    q = random.Random(seed)
    for i in range(n):
        a = math.tau*i/n + q.random()*.4; l = r*(.6 + q.random()*.7)
        d.line([x + math.cos(a)*l*.3, y + math.sin(a)*l*.3, x + math.cos(a)*l, y + math.sin(a)*l], fill=col + (al,), width=3)
    d.ellipse([x - r*.28, y - r*.28, x + r*.28, y + r*.28], fill=(255, 255, 255, al))

def frame(base, style, t):
    rock, mask, glow, pieces, tint = style
    im = base.copy()
    if t < HIT:
        jolt = (random.Random(t).choice((-2, 2)), 0) if SHOOT + 6 <= t < SHOOT + 9 else (0, 0)
        layer = Image.new('RGBA', (W, H)); layer.paste(rock, jolt, rock); im.alpha_composite(layer)
        im.alpha_composite(glow(t))
    else:
        age = (t - HIT)/20
        if age < 2.0:
            r = random.Random(8)
            for i, (piece, (cx, cy)) in enumerate(pieces):
                vx = (cx - BX)*1.8 + r.uniform(90, 300); vy = (cy - BY)*2.3 + r.uniform(-90, 90); spin = r.uniform(-240, 240)
                u = age*(1 - age*.2) if age < 1.6 else 1.6*(1 - 1.6*.2) + (age - 1.6)*.3
                x, y = cx + vx*u, cy + vy*u + 130*age*age
                p = piece.rotate(spin*u, expand=True, resample=Image.BILINEAR)
                fade = max(0.0, min(1.0, (1.9 - age)/.7))
                if fade < 1: p.putalpha(p.getchannel('A').point(lambda v: int(v*fade)))
                paste(im, p, x, y)
        if age < 1.4:                                   # bụi đá và bọt khí
            fx = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(fx); r = random.Random(4)
            for i in range(60):
                a = r.uniform(0, math.tau); sp = r.uniform(30, 190); s = 8 + 30*age*r.random()
                x, y = BX + math.cos(a)*sp*age + 60*age, BY + math.sin(a)*sp*age*1.2 - 20*age
                d.ellipse([x - s, y - s, x + s, y + s], fill=(160, 170, 176, int(120*max(0, 1 - age/1.4))))
            fx = fx.filter(ImageFilter.GaussianBlur(7)); d = ImageDraw.Draw(fx)
            for i in range(60):
                a = r.uniform(0, math.tau); sp = r.uniform(50, 260); s = r.uniform(2, 7)
                x, y = BX + math.cos(a)*sp*age, BY + math.sin(a)*sp*age - 70*age*age
                d.ellipse([x - s, y - s, x + s, y + s], outline=(220, 245, 255, int(220*max(0, 1 - age/1.4))), width=2)
            im.alpha_composite(fx)
    fx = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(fx)
    # người chơi
    u = max(0.0, min(1.0, (t - 66)/24)); px = 2.4*U + u*u*(3 - 2*u)*8.0*U; py = 3.7*U + 5*math.sin(t*.25)
    if CHARGE <= t < FIRE:                              # tụ lực
        k = (t - CHARGE)/(FIRE - CHARGE); r = random.Random(t)
        for i in range(26):
            a = r.random()*math.tau; far = 40 + 80*r.random()*(1 - k*.5)
            d.line([px + 40 + math.cos(a)*far, py + math.sin(a)*far, px + 40 + math.cos(a)*far*.55, py + math.sin(a)*far*.55],
                   fill=tuple(random.Random(i).choice(((255, 90, 90), (255, 200, 70), (90, 240, 140), (90, 190, 255), (200, 130, 255)))) + (int(120 + 135*k),), width=3)
        d.ellipse([px + 46 - 26*k, py - 26*k, px + 46 + 26*k, py + 26*k], fill=(200, 240, 255, int(190*k)))
    paste(fx, DIVER[(t//2) % len(DIVER)], px, py)
    if SHOOT <= t < SHOOT + 6:                          # một viên đạn thường
        q = (t - SHOOT)/6; paste(fx, BUL, px + 70 + (BX - BW*.48 - px - 70)*q, py + 4)
    if SHOOT + 6 <= t < SHOOT + 13:
        q = (t - SHOOT - 6)/7; x = BX - BW*.46
        burst(d, x, py + 4, 14 + 16*q, int(255*(1 - q)), (255, 230, 150), 3, 8)
        d.line([x - 40*q, py + 4 - 34*q, x - 40*q - 14, py + 4 - 34*q - 9], fill=(255, 220, 140, int(255*(1 - q))), width=3)
    if FIRE <= t < HIT + 5:                             # cá mập lao tới
        q = (t - FIRE)/(HIT - FIRE); x = px + 60 + (BX - px - 40)*min(1.0, q*q*.4 + q*.6) + max(0, t - HIT)*26
        s = SHARK[(t//2) % len(SHARK)]; k = 2.6*U/s.width
        s = s.resize((int(s.width*k), int(s.height*k)), Image.LANCZOS)
        if t > HIT: s.putalpha(s.getchannel('A').point(lambda v: int(v*max(0, 1 - (t - HIT)/5))))
        paste(fx, s, x - 30, py)
    if HIT <= t < HIT + 9:
        q = (t - HIT)/9
        burst(d, BX - 40, BY, 60 + 160*q, int(255*(1 - q)), tint, 9, 18)
        d.ellipse([BX - 40 - 180*q, BY - 180*q, BX - 40 + 180*q, BY + 180*q], outline=tint + (int(230*(1 - q)),), width=6)
    im.alpha_composite(fx)
    if t == HIT or t == HIT + 1: im = Image.blend(im, Image.new('RGBA', im.size, (255, 255, 255, 255)), .35 if t == HIT else .15)
    k = max(0.0, 1 - (t - HIT)/10) if t >= HIT else 0
    if k > 0:
        out = Image.new('RGBA', im.size, (8, 30, 48, 255)); out.paste(im, (int(random.Random(t).uniform(-10, 10)*k), int(random.Random(t + 3).uniform(-8, 8)*k))); return out
    return im

NAMES = ['1. Đá nứt phát sáng', '2. Đá phong ấn pha lê tím', '3. Vách đền đổ khắc cá mập']

if __name__ == '__main__':
    base = corridor()
    styles = [style_crack(), style_crystal(), style_ruin()]
    title = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30); small = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 24)
    cw, ch = W*2//3, H*2//3
    frames = []
    for t in range(FRAMES):
        sheet = Image.new('RGB', (cw*3 + 16, ch + 46), (10, 20, 32)); d = ImageDraw.Draw(sheet)
        label = 'Đá chặn lối' if t < SHOOT else 'Bắn súng: không ăn thua' if t < CHARGE else 'Q: tụ kỹ năng' if t < FIRE else 'Cá mập phá đá!' if t < 66 else 'Đường đã mở'
        for i, st in enumerate(styles):
            x = i*(cw + 8)
            sheet.paste(frame(base, st, t).convert('RGB').resize((cw, ch), Image.LANCZOS), (x, 46))
            d.text((x + 12, 6), NAMES[i], fill='white', font=title); d.text((x + 12, 54), label, fill=(255, 224, 130), font=small)
        frames.append(sheet)
    mix = Image.new('RGB', (frames[0].width, frames[0].height*5))
    picks = (2, 40, 46, 56, 80)
    for i, t in enumerate(picks): mix.paste(frames[t], (0, i*frames[0].height))
    pal = mix.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save('boulder_options.gif', save_all=True, append_images=q[1:], duration=MS, loop=0)
    mix.resize((mix.width//2, mix.height//2)).save('strip.png')
