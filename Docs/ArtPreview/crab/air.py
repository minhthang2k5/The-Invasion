"""3 đòn của cua đánh lên người đang bơi. Chạy: python air.py <ảnh cua> <thư mục ra>"""
import glob, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import walk, attack
from walk import LEGS, turn
from attack import key, crab, charge_glow, pulse_warn, star, dust, layer, pincer_forward
from parts import split, PIVOT

W, H, OX, OY = 450, 340, 165, 160
GROUND = OY + 150
for m in (walk, attack): m.W, m.H, m.OX, m.OY = W, H, OX, OY
attack.GROUND = GROUND
FRAMES, MS = 52, 45
ART = 'D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/Characters/PlayerBasicSuit/'
K = .31
DIVER = []
for f in sorted(glob.glob(ART + 'player_basic_swim_*.png')):
    im = Image.open(f).convert('RGBA')
    DIVER.append(im.resize((int(im.width*K), int(im.height*K)), Image.LANCZOS))
AIM = (100, 108)                                   # vị trí người chơi

def diver(t, hit_at, pos=AIM):
    """Người chơi đang bơi; trúng đòn thì chớp đỏ và bị hất."""
    im = DIVER[(t//2) % len(DIVER)].copy()
    q = (t - hit_at)/12 if hit_at <= t < hit_at + 12 else None
    x, y = pos[0], pos[1] + 4*math.sin(t/FRAMES*math.tau*2)
    if q is not None:
        k = math.sin(math.pi*min(1, q*1.6))
        x -= 20*k; y -= 14*k
        if (t - hit_at) % 6 < 3:
            a = np.array(im); m = a[..., 3] > 0
            a[m, :3] = (a[m, :3]*.35 + np.array((255, 70, 60))*.65).astype(np.uint8)
            im = Image.fromarray(a, 'RGBA')
    l = Image.new('RGBA', (W, H))
    l.paste(im, (int(x - 259*K), int(y - 243*K)), im)
    return l

def merge(*ls):
    out = Image.new('RGBA', (W, H))
    for l in ls: out.alpha_composite(l)
    return out

def bez(p0, p1, p2, u):
    return tuple((1-u)**2*a + 2*(1-u)*u*b + u*u*c for a, b, c in zip(p0, p1, p2))

def spike(d, x, y, ang, r):
    c, s = math.cos(ang), math.sin(ang)
    pts = [(x + c*r, y + s*r), (x - s*r*.3, y + c*r*.3), (x - c*r*.8, y - s*r*.8), (x + s*r*.3, y - c*r*.3)]
    d.polygon(pts, fill=(226, 62, 40, 255), outline=(50, 14, 18, 255))
    d.line([x - c*r*.5, y - s*r*.5, x + c*r*.85, y + s*r*.85], fill=(255, 188, 110, 255), width=2)

def spines(parts, t):
    """1. Rùng mai, phóng loạt gai san hô vòng cung lên trên."""
    fire = 20
    by = key(t, [(0,4),(12,10),(19,13),(21,-3,'out'),(28,6),(46,4)])
    bx = 1.6*math.sin(t*2.4) if 9 <= t < fire else 0
    body = (bx, by)
    big = (key(t,[(0,7),(14,-16),(30,-16),(46,7)]), 1.04, key(t,[(0,4),(14,18),(30,14),(46,4)]), -3, key(t,[(0,-7),(14,2),(30,2),(46,-7)]))
    im = charge_glow(crab(parts, body, big, (key(t,[(0,-16),(14,-44),(30,-44),(46,-16)]), 1.04)), pulse_warn(t, 3, fire))
    fx, d = layer(); hit = 40
    for j in range(6):
        start = fire + j*1.3; u = (t - start)/17
        src = (OX + 100 + j*13, OY + 58 + abs(j - 2)*4)
        end = (AIM[0] - 40 + j*28, AIM[1] + 4 + abs(j - 1)*6)
        ctrl = ((src[0] + end[0])/2 + 20, AIM[1] - 90 + j*8)
        if 0 <= u <= 1.12 and not (j == 1 and u >= 1):
            p = bez(src, ctrl, end, u); n = bez(src, ctrl, end, u + .04)
            a = math.atan2(n[1] - p[1], n[0] - p[0])
            for g in range(1, 4):
                if u - g*.06 > 0:
                    x, y = bez(src, ctrl, end, u - g*.06); d.ellipse([x-2, y-2, x+2, y+2], fill=(255, 170, 90, 180 - g*45))
            spike(d, p[0], p[1], a, 19)
    hit = int(fire + 1.3 + 17)
    if hit <= t < hit + 8: star(d, AIM[0] - 8, AIM[1] + 8, 10 + 22*(t - hit)/8, int(255*(1 - (t - hit)/8)), (255, 170, 100), 4)
    return attack.stage(im, back=diver(t, hit), front=fx)

def bubbles(parts, t):
    """2. Chĩa càng lên, phun bọt độc nổi đuổi theo người chơi."""
    by = key(t, [(0,4),(14,9),(20,3,'out'),(38,4)])
    bx = key(t, [(0,0),(14,-4),(17,4,'out'),(20,-2),(23,4,'out'),(26,-2),(29,4,'out'),(36,0)])
    ang = key(t, [(0,7),(14,34),(32,34),(46,7)])
    jaw = key(t, [(0,4),(12,30),(32,28),(36,0),(46,4)])
    ex, ey = -3, key(t, [(0,-7),(14,-14),(32,-14),(46,-7)])
    flip = 6 <= t < 40
    big = (ang, 1.08, jaw, ex, ey)
    body = (bx, by)
    im = charge_glow(crab(parts, body, big, (key(t,[(0,-16),(14,-30),(40,-16)]), 1.04), flip=flip), pulse_warn(t, 3, 17), (110, 255, 90))
    mouth = attack.tip_pos(body, (ang, 1.08, 0, ex, ey), (44, 40))
    fx, d = layer(); hit = None
    shots = [(17, (-6, 4), 44), (23, (40, -26), 99), (29, (-30, -40), 99)]
    for j, (start, off, burst) in enumerate(shots):
        u = (t - start)/(27 if j == 0 else 22)
        if u < 0: continue
        end = (AIM[0] + off[0] + 8, AIM[1] + off[1] + 6)
        ctrl = (mouth[0] - 60 + j*30, mouth[1] - 50)
        if j == 0: burst = start + 26
        if t < burst and u <= 1.0:
            x, y = bez(mouth, ctrl, end, u); x += 4*math.sin(t*.9 + j)
            r = 8 + 9*min(1, u*2)
            d.ellipse([x-r, y-r, x+r, y+r], fill=(130, 240, 90, 110), outline=(225, 255, 170, 255), width=2)
            d.ellipse([x-r*.55, y-r*.6, x-r*.15, y-r*.2], fill=(255, 255, 255, 220))
            d.ellipse([x-r*.2, y, x+r*.4, y+r*.55], fill=(70, 190, 60, 170))
        else:
            tb = burst if j == 0 else start + 22
            q = (t - tb)/11
            if 0 <= q < 1:
                x, y = bez(mouth, ctrl, end, 1.0)
                r = 14 + 26*q; al = int(220*(1 - q))
                d.ellipse([x-r, y-r, x+r, y+r], outline=(210, 255, 150, al), width=3)
                rnd = random.Random(j)
                for i in range(12):
                    a = rnd.random()*math.tau; l = r*rnd.random()*1.2; s = 2 + 5*rnd.random()*(1 - q)
                    px, py = x + math.cos(a)*l, y + math.sin(a)*l
                    d.ellipse([px-s, py-s, px+s, py+s], fill=(140, 230, 80, al))
    if 17 <= t < 33:
        q = ((t - 17) % 6)/6
        star(d, mouth[0], mouth[1], 8 + 8*q, int(230*(1 - q)), (190, 255, 130), 7, t//6)
    return attack.stage(im, back=diver(t, 43), front=fx)

def leap(parts, t):
    """3. Nhún sâu rồi bật lên kẹp, rơi xuống nện đất."""
    top = 24
    shift = key(t, [(0,0),(15,8),(24,-70,'out'),(28,-74),(36,-52,'in'),(50,0)])
    lift = key(t, [(0,0),(15,0),(24,112,'out'),(27,114),(35,0,'in'),(50,0)])
    crouch = key(t, [(0,4),(12,16),(15,17),(18,-4,'out'),(34,0),(36,15,'out'),(44,4)])
    ang = key(t, [(0,7),(12,-6),(20,30),(23,32),(26,-4,'in'),(32,-2),(44,7)])
    jaw = key(t, [(0,4),(14,8),(21,36),(24,36),(26,0,'in'),(36,0),(46,4)])
    flip = 8 <= t < 34
    big = (ang, 1.1 if flip else 1.04, jaw, key(t,[(0,-3),(20,-14),(32,-12),(44,-3)]), key(t,[(0,-7),(20,-14),(32,-8),(44,-7)]))
    tuck = key(t, [(0,0),(15,0),(19,1),(32,1),(35,0)])
    feet = {n: ((14 if n in ('leg_a','leg_b','leg_c') else -14)*tuck, -12*tuck if tuck else 0) for n in LEGS}
    im = charge_glow(crab(parts, (0, crouch), big, (key(t,[(0,-16),(20,-40),(34,-20),(46,-16)]), 1.04), feet, flip), pulse_warn(t, 3, 16))
    up = Image.new('RGBA', (W, H)); up.paste(im, (0, -int(round(lift))))
    fx, d = layer(); back, b = layer()
    if 15 <= t < 24: dust(b, OX + 135, GROUND, (t - 15)/9, 22, 70, 4)
    if 18 <= t < 26:
        for j in range(8):
            x = OX + 70 + j*22 + shift; y = GROUND - lift + 6
            b.line([x, y, x + 6, y + 18 + (j % 3)*12], fill=(190, 232, 250, 150), width=2)
    hit = 26
    if hit <= t < hit + 8: star(d, AIM[0] + 12, AIM[1] + 4, 14 + 30*(t - hit)/8, int(255*(1 - (t - hit)/8)), seed=3)
    land = 35
    if land <= t < land + 10:
        dust(d, OX + 60 - 52, GROUND, (t - land)/10, 16, 55, 8); dust(d, OX + 190 - 52, GROUND, (t - land)/10, 16, 55, 12)
    k = max(0, 1 - (t - land)/6) if t >= land else 0
    shake = (int(round(random.Random(t).uniform(-4, 4)*k)), int(round(random.Random(t+9).uniform(-4, 4)*k)))
    bg = attack.stage(up, shift, merge(diver(t, hit), back), fx, shake)
    return bg

ATTACKS = [('1. Phóng gai từ mai', spines), ('2. Phun bọt độc', bubbles), ('3. Bật nhảy bổ lên kẹp', leap)]

if __name__ == '__main__':
    parts = split(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 22)
    cw, ch = W*3//2, H*3//2
    cols = [[fn(parts, t).resize((cw, ch), Image.NEAREST) for t in range(FRAMES)] for _, fn in ATTACKS]
    frames = []
    for t in range(FRAMES):
        sheet = Image.new('RGB', (cw*3 + 16, ch + 40), (12, 24, 36)); d = ImageDraw.Draw(sheet)
        for c, (name, _) in enumerate(ATTACKS):
            x = c*(cw + 8)
            sheet.paste(cols[c][t], (x, 40)); d.text((x + 10, 6), name, fill='white', font=font)
        frames.append(sheet)
    mix = Image.new('RGB', (frames[0].width, frames[0].height*3))
    for r, t in enumerate((12, 27, 40)): mix.paste(frames[t], (0, r*frames[0].height))
    pal = mix.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save(os.path.join(out, 'crab_air_attacks.gif'), save_all=True, append_images=q[1:],
              duration=[MS]*(FRAMES - 1) + [500], loop=0)
    picks = [10, 20, 26, 32, 39, 45]
    s = Image.new('RGB', (frames[0].width, frames[0].height*len(picks)))
    for r, t in enumerate(picks): s.paste(frames[t], (0, r*frames[0].height))
    s.resize((s.width//2, s.height//2)).save(os.path.join(out, 'air_strip.png'))
