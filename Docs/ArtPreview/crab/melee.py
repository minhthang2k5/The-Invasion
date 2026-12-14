"""3 đòn cận chiến của cua. Chạy: python melee.py <ảnh cua> <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import walk, attack, air
from walk import LEGS, leg, limb, turn, sample, grid
from attack import key, charge_glow, pulse_warn, star, dust, layer, pincer_forward
from parts import split, PIVOT

W, H, OX, OY = 450, 300, 160, 120
GROUND = OY + 150
for m in (walk, attack, air): m.W, m.H, m.OX, m.OY = W, H, OX, OY
attack.GROUND = air.GROUND = GROUND
FRAMES, MS = 48, 45

def crab(parts, body, big, small=(-16, 1.04, 0, 0), flip=False, small_front=False):
    """big = (góc, phóng, há hàm, lệch x, lệch y); small = (góc, phóng, lệch x, lệch y)."""
    ang, sc, jaw, ex, ey = big
    sa, ss, sx, sy = small
    ls = {n: leg(parts[n], n, body, (0, 0)) for n in LEGS}
    X, Y = grid()
    ls['body'] = sample(parts['body'], X - body[0], Y - body[1])
    ls['claw_small'] = limb(parts['claw_small'], 'claw_small', body, sa, ss, 0, (sx, sy))
    if flip: ls['claw_big'] = turn(pincer_forward(parts['claw_big'], jaw), PIVOT['claw_big'], ang, sc, (body, (ex, ey)), 30)
    else: ls['claw_big'] = limb(parts['claw_big'], 'claw_big', body, ang, sc, jaw, (ex, ey))
    order = ['leg_d','body','leg_a','leg_b','leg_c','leg_e','leg_f','claw_small','claw_big']
    im = Image.new('RGBA', (W, H))
    for n in order: im.alpha_composite(Image.fromarray(ls[n], 'RGBA'))
    return im

def sweep(d, pts, width, col, alpha):
    """Vệt chém hình lưỡi liềm theo quỹ đạo đầu càng."""
    n = len(pts)
    for i in range(1, n):
        k = i/(n - 1)
        d.line([pts[i-1], pts[i]], fill=col + (int(alpha*k),), width=max(1, int(width*k)))
        d.line([pts[i-1], pts[i]], fill=(255, 255, 255, int(alpha*k*.8)), width=max(1, int(width*k*.3)))

def hitfx(d, t, hit, pos, r=14, col=(255, 240, 190), seed=3):
    if hit <= t < hit + 8:
        q = (t - hit)/8
        star(d, pos[0], pos[1], r + 30*q, int(255*(1 - q)), col, 10, seed)

def shake_at(t, hit, amp=4, n=5):
    k = max(0, 1 - (t - hit)/n) if t >= hit else 0
    return (int(round(random.Random(t).uniform(-amp, amp)*k)), int(round(random.Random(t + 7).uniform(-amp, amp)*k)))

def uppercut(parts, t):
    """1. Hạ càng sát đất rồi móc ngược lên thành một vòng cung."""
    def pose(f):
        return (key(f, [(0,7),(15,-36),(17,-38),(23,52,'in'),(30,46),(44,7)]),
                1.04 + .14*walk.smooth((f - 8)/10)*(1 - walk.smooth((f - 30)/10)),
                key(f, [(0,4),(14,30),(21,34),(24,0,'in'),(34,0),(44,4)]),
                key(f, [(0,-3),(15,-12),(23,-14),(44,-3)]),
                key(f, [(0,-7),(15,20),(17,21),(23,-22,'in'),(30,-18),(44,-7)]))
    big = pose(t)
    body = (key(t, [(0,0),(15,8),(23,-32,'in'),(30,-28),(44,0)]), key(t, [(0,4),(15,14),(23,-2,'out'),(30,2),(44,4)]))
    im = charge_glow(crab(parts, body, big, (key(t,[(0,-16),(15,-30),(23,0),(44,-16)]), 1.04, 0, 0), 6 <= t < 36), pulse_warn(t, 3, 18))
    fx, d = layer(); back, b = layer()
    hit, pos = 22, (118, 138)
    if 19 <= t < 28:
        pts = []
        for j in range(15):
            f = 17 + (min(t, 23) - 17)*j/14
            g = pose(f); bx = key(f, [(0,0),(15,8),(23,-32,'in')])
            pts.append(attack.tip_pos((bx, 4), g, (28, 36)))
        sweep(d, pts, 16, (255, 170, 70), int(240*(1 - max(0, t - 23)/5)))
        if t < 24: dust(b, OX - 5, GROUND, (t - 19)/6, 14, 38, 5)
    hitfx(d, t, hit, pos)
    return attack.stage(im, back=air.merge(air.diver(t, hit, pos), back), front=fx, shake=shake_at(t, hit))

def pincers(parts, t):
    """2. Dang hai càng thật rộng rồi khép gọng kìm ngay trên đầu."""
    a = key(t, [(0,7),(16,-24),(19,-27),(23,8,'in'),(30,8),(44,7)])
    big = (a, 1.04 + .16*walk.smooth((t - 6)/10)*(1 - walk.smooth((t - 30)/10)),
           key(t, [(0,4),(16,30),(21,30),(23,0,'in'),(32,0),(44,4)]),
           key(t, [(0,-3),(16,-18),(23,-6,'in'),(30,-6),(44,-3)]),
           key(t, [(0,-7),(16,-6),(23,-26,'in'),(30,-24),(44,-7)]))
    small = (key(t, [(0,-16),(16,18),(19,21),(23,-36,'in'),(30,-34),(44,-16)]),
             1.04 + .26*walk.smooth((t - 6)/10)*(1 - walk.smooth((t - 30)/10)),
             key(t, [(0,0),(16,2),(23,-6,'in'),(30,-6),(44,0)]),
             key(t, [(0,0),(16,-4),(23,-26,'in'),(30,-24),(44,0)]))
    body = (0, key(t, [(0,4),(16,16),(19,17),(23,-6,'out'),(30,-2),(44,4)]))
    im = charge_glow(crab(parts, body, big, small), pulse_warn(t, 3, 19))
    fx, d = layer()
    hit, pos = 23, (280, 120)
    if 20 <= t < 28:
        al = int(230*(1 - max(0, t - 23)/5)); k = min(1, (t - 19)/4)
        for x0, x1, x2 in ((160, 185, 262), (400, 378, 308)):
            pts = [air.bez((x0, 190), (x1, 80), (x2, 118), k*j/12) for j in range(13)]
            sweep(d, pts, 12, (255, 150, 80), al)
    hitfx(d, t, hit, (pos[0] + 6, pos[1] - 4), 18, seed=8)
    if hit <= t < hit + 7:
        q = (t - hit)/7; r = 22 + 46*q
        d.ellipse([pos[0]-r, pos[1]-r*.8, pos[0]+r, pos[1]+r*.8], outline=(215, 245, 255, int(200*(1 - q))), width=3)
    return attack.stage(im, back=air.diver(t, hit, pos), front=fx, shake=shake_at(t, hit, 5))

def rear_up(parts, t):
    """3. Chồm đứng trên chân sau, kẹp liền hai nhát."""
    lean = key(t, [(0,0),(13,26),(17,28),(32,24),(36,-4,'in'),(39,0),(48,0)])     # độ ngửa thân
    big = (key(t, [(0,7),(13,6),(17,8),(20,-26,'in'),(23,6),(26,8),(29,-32,'in'),(33,-20),(36,-24),(44,7)]),
           1.14 if 8 <= t < 36 else 1.04,
           key(t, [(0,4),(14,34),(19,36),(20,0,'in'),(24,34),(28,36),(29,0,'in'),(34,0),(44,4)]),
           key(t, [(0,-3),(13,2),(17,4),(20,-22,'in'),(23,0),(26,2),(29,-24,'in'),(34,-20),(44,-3)]),
           key(t, [(0,-7),(17,-8),(20,4,'in'),(23,-10),(29,8,'in'),(34,8),(44,-7)]))
    body = (key(t, [(0,0),(17,6),(20,-10,'in'),(23,-2),(29,-18,'in'),(36,-10),(46,0)]), 4)
    im = crab(parts, body, big, (key(t,[(0,-16),(13,-40),(36,-30),(46,-16)]), 1.04, 0, 0), 6 <= t < 38)
    im = charge_glow(im, pulse_warn(t, 3, 16))
    if lean: im = im.rotate(-lean, Image.NEAREST, center=(OX + 190, GROUND - 4))   # nhấc nửa trước lên
    fx, d = layer(); back, b = layer()
    pos = (122, 114)
    for hit, at, sd in ((20, (132, 118), 3), (29, (112, 126), 12)):
        hitfx(d, t, hit, at, 12, seed=sd)
        if hit <= t < hit + 4:
            q = (t - hit)/4
            d.arc([at[0] - 34, at[1] - 36, at[0] + 30, at[1] + 36], 110, 250, fill=(215, 245, 255, int(230*(1 - q))), width=4)
    if 6 <= t < 17: dust(b, OX + 185, GROUND, ((t - 6) % 6)/6, 8, 30, t//6)
    if 36 <= t < 46: dust(d, OX + 45, GROUND, (t - 36)/10, 20, 62, 21)
    shake = shake_at(t, 36, 5) if t >= 36 else (shake_at(t, 29, 3, 3) if t >= 29 else shake_at(t, 20, 3, 3))
    return attack.stage(im, back=air.merge(air.diver(t, 20, pos), back), front=fx, shake=shake)

ATTACKS = [('1. Móc ngược lên', uppercut), ('2. Hai càng khép gọng kìm', pincers), ('3. Chồm đứng kẹp 2 nhát', rear_up)]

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
    for r, t in enumerate((12, 23, 30)): mix.paste(frames[t], (0, r*frames[0].height))
    pal = mix.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save(os.path.join(out, 'crab_melee_options.gif'), save_all=True, append_images=q[1:],
              duration=[MS]*(FRAMES - 1) + [500], loop=0)
    picks = [0, 15, 20, 23, 29, 36]
    s = Image.new('RGB', (frames[0].width, frames[0].height*len(picks)))
    for r, t in enumerate(picks): s.paste(frames[t], (0, r*frames[0].height))
    s.resize((s.width//2, s.height//2)).save(os.path.join(out, 'melee_strip.png'))
