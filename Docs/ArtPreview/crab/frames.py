"""Xuất frame cua cam dùng trong game (bò 3, kẹp 2, đỡ đạn 2). Ảnh gốc: GDD.docx word/media/image1.gif.
Chạy: python frames.py <image1.gif> <thư mục ra>"""
import math, os, random, sys
from PIL import Image, ImageDraw
import walk, attack, air, melee
from walk import LEGS, step, smooth
from attack import key, charge_glow, pulse_warn
from parts import split

W, H, OX, OY = 400, 280, 80, 90                 # pivot trong game = (OX+128, OY+112), mặt đất = OY+160
for m in (walk, attack, air, melee): m.W, m.H, m.OX, m.OY = W, H, OX, OY

GUARD_BIG, GUARD_SMALL = (7, 1.04, 4, -3, -7), (-16, 1.04, 0, 0)

def mix(a, b, g): return a + (b - a)*g

def still(parts, crouch=4, big=GUARD_BIG, small=GUARD_SMALL, feet=None):
    old = walk.leg
    if feet: melee.leg = lambda src, n, body, _tip: old(src, n, body, feet[n])
    im = melee.crab(parts, (0, crouch), big, small)
    melee.leg = old
    return im

def idle(parts, i):
    w = math.tau*i/8
    return still(parts, 4 + 2*math.sin(w), (7 + 2*math.sin(w), 1.04, 4 + 3*max(0, math.sin(w)), -3, -7),
                 (-16 + 3*math.sin(w + 1), 1.04, 0, 0))

def walking(parts, i):                          # một chu kỳ bước của kiểu 3
    return walk.render(parts, 3, i)[0]

def guard(parts, g, r=0.0):
    """Kiểu 2: cụp người thu vào giáp. g = mức thu, r = độ giật khi trúng đạn."""
    big = (mix(7, -42, g), 1.1, mix(4, 0, g), mix(-3, 30, g), mix(-7, 24, g))
    small = (mix(-16, -60, g), 1.04, mix(0, -30, g), mix(0, 6, g))
    feet = {n: ((-14 if n in ('leg_a','leg_b','leg_c') else 14)*g - 7*r, 0) for n in LEGS}
    old = melee.leg
    melee.leg = lambda src, n, body, _tip: old(src, n, body, feet[n])
    im = melee.crab(parts, (3*r, mix(4, 27, g) + 3*r), big, small)
    melee.leg = old
    return im

def pincers(parts, t):
    """Đòn 2: dang hai càng rồi khép gọng kìm ngay trên mai."""
    a = key(t, [(0,7),(16,-24),(19,-27),(23,8,'in'),(30,8),(44,7)])
    big = (a, 1.04 + .16*smooth((t - 6)/10)*(1 - smooth((t - 30)/10)),
           key(t, [(0,4),(16,30),(21,30),(23,0,'in'),(32,0),(44,4)]),
           key(t, [(0,-3),(16,-18),(23,-6,'in'),(30,-6),(44,-3)]),
           key(t, [(0,-7),(16,-6),(23,-26,'in'),(30,-24),(44,-7)]))
    small = (key(t, [(0,-16),(16,18),(19,21),(23,-36,'in'),(30,-34),(44,-16)]),
             1.04 + .26*smooth((t - 6)/10)*(1 - smooth((t - 30)/10)),
             key(t, [(0,0),(16,2),(23,-6,'in'),(30,-6),(44,0)]),
             key(t, [(0,0),(16,-4),(23,-26,'in'),(30,-24),(44,0)]))
    body = (0, key(t, [(0,4),(16,16),(19,17),(23,-6,'out'),(30,-2),(44,4)]))
    im = charge_glow(melee.crab(parts, body, big, small), pulse_warn(t, 3, 19))
    fx = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(fx)
    dx, dy = OX - 160, OY - 120                  # tọa độ vệt chém lấy từ bản xem trước
    if 20 <= t < 28:
        al = int(230*(1 - max(0, t - 23)/5)); k = min(1, (t - 19)/4)
        for x0, x1, x2 in ((160, 185, 262), (400, 378, 308)):
            pts = [air.bez((x0 + dx, 190 + dy), (x1 + dx, 80 + dy), (x2 + dx, 118 + dy), k*j/12) for j in range(13)]
            melee.sweep(d, pts, 12, (255, 150, 80), al)
    cx, cy = 286 + dx, 116 + dy
    melee.hitfx(d, t, 23, (cx, cy), 18, seed=8)
    im.alpha_composite(fx)
    return im

def hurt(parts, i):
    k = (1.0, .75, .4, .1)[i]
    return still(parts, 4 + 9*k, (7 + 16*k, 1.04, 4 + 22*k, -3 + 8*k, -7), (-16 + 14*k, 1.04, 0, 0))

def death(parts, i):
    u = i/9; e = u*u*(3 - 2*u)
    feet = {n: ((-26 if n in ('leg_a','leg_b','leg_c') else 26)*e, 0) for n in LEGS}
    old = melee.leg
    melee.leg = lambda src, n, body, _tip: old(src, n, body, feet[n])
    im = melee.crab(parts, (0, mix(4, 34, e)), (mix(7, -52, e), 1.04, mix(4, 26, e), mix(-3, 8, e), mix(-7, 26, e)),
                    (mix(-16, 40, e), 1.04, 0, mix(0, 14, e)))
    melee.leg = old
    grey = im.convert('LA').convert('RGBA')
    im = Image.blend(im, Image.merge('RGBA', (*grey.split()[:3], im.getchannel('A'))), .75*e)
    im = Image.blend(Image.new('RGBA', im.size), im, 1.0 - .25*e*e) if i > 6 else im
    d = ImageDraw.Draw(im); rnd = random.Random(3)
    for j in range(14):                           # bọt khí thoát ra
        x = OX + 60 + rnd.random()*150; y = OY + 120 - u*(40 + rnd.random()*90); r = 1.5 + rnd.random()*3.5
        if u > j/20: d.ellipse([x - r, y - r, x + r, y + r], outline=(200, 236, 252, int(220*(1 - u*.6))))
    return im

def shield(i):
    """Loé khiên khi đạn trúng giáp."""
    im = Image.new('RGBA', (80, 80)); d = ImageDraw.Draw(im); q = i/6
    r = 14 + 24*q; al = int(255*(1 - q))
    d.polygon([(40 + r*math.cos(math.tau*j/6), 40 + r*math.sin(math.tau*j/6)) for j in range(6)],
              outline=(210, 240, 255, al), fill=(150, 215, 255, al//5), width=3)
    attack.star(d, 40, 40, 10 + 18*q, al, (200, 240, 255), 8, 5)
    return im

if __name__ == '__main__':
    parts = split(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    sets = {
        'idle': [idle(parts, i) for i in range(8)],
        'walk': [walking(parts, i) for i in range(12)],
        'attack': [pincers(parts, t) for t in range(46)],
        'guard': [guard(parts, g) for g in (.35, .75)],
        'block': [guard(parts, 1, r) for r in (1.0, .6, .3, 0.0)],
        'unguard': [guard(parts, g) for g in (.65, .3, 0.0)],
        'hurt': [hurt(parts, i) for i in range(4)],
        'death': [death(parts, i) for i in range(10)],
        'shield': [shield(i) for i in range(6)],
    }
    for name, frames in sets.items():
        for i, im in enumerate(frames): im.save(os.path.join(out, f'crab_{name}_{i:02}.png'))
    # bảng xem nhanh
    keys = [('idle', 0), ('walk', 3), ('attack', 17), ('attack', 24), ('guard', 0), ('block', 0), ('block', 3), ('hurt', 0), ('death', 5), ('death', 9)]
    sheet = Image.new('RGBA', (W*5, H*2), (22, 52, 74, 255)); d = ImageDraw.Draw(sheet)
    for k, (n, i) in enumerate(keys):
        x, y = (k % 5)*W, (k//5)*H
        d.line([x, y + OY + 160, x + W, y + OY + 160], fill=(150, 140, 120, 255))
        sheet.alpha_composite(sets[n][i], (x, y)); d.text((x + 6, y + 6), f'{n} {i}', fill='white')
    sheet.save(os.path.join(out, '..', 'sheet.png'))
