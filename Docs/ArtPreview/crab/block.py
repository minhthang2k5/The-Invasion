"""3 kiểu cua khom càng đỡ đạn rồi bị đẩy lùi. Chạy: python block.py <ảnh cua> <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import walk, attack, air
from walk import LEGS, leg, limb, sample, grid, step, smooth
from attack import key, star, dust, layer
from parts import split

W, H, OX, OY = 450, 300, 135, 120
GROUND = OY + 150
for m in (walk, attack, air): m.W, m.H, m.OX, m.OY = W, H, OX, OY
attack.GROUND = air.GROUND = GROUND
FRAMES, MS = 56, 45
SHRINK = .8                                   # cua nhỏ lại so với người chơi
K = .31/SHRINK
air.K = K
ART = 'D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/'
air.DIVER = [im.resize((int(im.width*K/.31), int(im.height*K/.31)), Image.LANCZOS) for im in air.DIVER]
BULLET = Image.open(ART + 'Combat/bullet_basic.png').convert('RGBA')
BULLET = BULLET.crop(BULLET.getbbox()); BULLET = BULLET.resize((34, max(7, round(34*BULLET.height/BULLET.width))), Image.LANCZOS)
GUN = (118, 158)                              # đầu nòng
HITS = (10, 16, 22)                           # khung mỗi viên đạn chạm càng

def pose(parts, body, big, small, feet):
    """big = (góc, lệch x, lệch y, há hàm); small = (góc, lệch x, lệch y)."""
    ls = {n: leg(parts[n], n, body, feet[n]) for n in LEGS}
    X, Y = grid()
    ls['body'] = sample(parts['body'], X - body[0], Y - body[1])
    ls['claw_small'] = limb(parts['claw_small'], 'claw_small', body, small[0], 1.04, 0, (small[1], small[2]))
    ls['claw_big'] = limb(parts['claw_big'], 'claw_big', body, big[0], 1.1, big[3], (big[1], big[2]))
    im = Image.new('RGBA', (W, H))
    for n in ['leg_d','body','leg_a','leg_b','leg_c','leg_e','leg_f','claw_small','claw_big']:
        im.alpha_composite(Image.fromarray(ls[n], 'RGBA'))
    return im

GUARD = dict(big=(7, -3, -7, 4), small=(-16, 0, 0), crouch=4)

STYLES = {
 1: dict(name='1. Khum càng che mặt', big=(-30, 18, 12, 0), small=(-44, -22, -8), crouch=14, kick=(14, 14, 18), spark=(255, 220, 130)),
 2: dict(name='2. Cụp người thu vào giáp', big=(-42, 30, 24, 0), small=(-60, -30, 6), crouch=27, kick=(9, 9, 11), spark=(200, 240, 255)),
 3: dict(name='3. Gạt đạn bằng càng', big=(-20, 12, 6, 0), small=(-38, -20, -10), crouch=12, kick=(16, 16, 22), spark=(255, 190, 90)),
}

def push(t, kick):
    """Mỗi viên đạn đẩy thêm một đoạn, trượt nhanh rồi hãm."""
    x = 0.0
    for h, k in zip(HITS, kick):
        u = (t - h)/6
        if u > 0: x += k*(1 - (1 - min(1, u))**3)
    return x

def recoil(t):
    return max((math.exp(-(t - h)/2.0) for h in HITS if t >= h), default=0.0)

def block(parts, k, t):
    st = STYLES[k]
    g = key(t, [(0,0),(4,0),(9,1,'out'),(32,1),(40,0),(56,0)])           # mức khom càng
    mix = lambda a, b: a + (b - a)*g
    total = push(99, st['kick'])
    back = key(t, [(36,0),(54,1),(56,1)])                                 # hết đạn thì bò tới lại
    shift = push(t, st['kick'])*(1 - back)
    r = recoil(t)
    swat = 0
    if k == 3:                                                            # càng hất ra đúng lúc đạn chạm
        swat = max((math.sin(math.pi*min(1, (t - h + 1)/5)) for h in HITS if 0 <= t - h + 1 < 5), default=0)
    big = (mix(GUARD['big'][0], st['big'][0]) + 62*swat, mix(GUARD['big'][1], st['big'][1]) - 24*swat,
           mix(GUARD['big'][2], st['big'][2]) - 26*swat, mix(GUARD['big'][3], 0))
    small = tuple(mix(a, b) for a, b in zip(GUARD['small'], st['small']))
    body = (3*r, mix(GUARD['crouch'], st['crouch']) + 3*r)
    feet = {}
    for n in LEGS:
        if 37 <= t < 54:                                                  # bò trở lại
            dx, dy, _ = step((t - 37)/8.5 + walk.GAIT[n], .6, 12, 8)
        else:
            spread = (-9 if n in ('leg_a','leg_b','leg_c') else 9)*g*(1.6 if k == 2 else 1)
            dx, dy = spread - 7*r, 0                                      # chân bấu đất, kéo lê
        feet[n] = (dx, dy)
    im = pose(parts, body, big, small, feet)
    if r > .45 and k != 2:                                                # giáp loé trắng khi đỡ
        a = np.array(im).astype(np.float32); m = a[..., 3] > 0
        a[m, :3] += (255 - a[m, :3])*(r - .45)*.28
        im = Image.fromarray(a.astype(np.uint8), 'RGBA')

    fx, d = layer(); under, b = layer()
    for i, (h, kick) in enumerate(zip(HITS, st['kick'])):
        at = (OX + 36 + push(h, st['kick']) - 0 + (10 if k == 2 else 0), OY + (108, 96, 116)[i] + (14 if k == 2 else 0))
        u = (t - (h - 7))/7
        if 0 <= u < 1:                                                    # đạn đang bay tới
            x, y = GUN[0] + (at[0] - GUN[0])*u, GUN[1] + (at[1] - GUN[1])*u
            bl = BULLET.rotate(-math.degrees(math.atan2(at[1] - GUN[1], at[0] - GUN[0])), expand=True)
            fx.alpha_composite(bl, (int(x - bl.width/2), int(y - bl.height/2)))
        if h - 7 <= t < h - 5: star(d, GUN[0], GUN[1], 9, 230, (150, 230, 255), 6, i)
        q = (t - h)/9
        if 0 <= q < 1:                                                    # tia lửa + đạn nảy ra
            star(d, at[0], at[1], 9 + 20*q, int(255*(1 - q)), st['spark'], 9, i + 3)
            rnd = random.Random(i*7 + k)
            for _ in range(5 if k == 3 else 3):
                a = math.radians(rnd.uniform(195, 260) if k == 3 else rnd.uniform(140, 230))
                v = rnd.uniform(45, 85)
                px, py = at[0] + math.cos(a)*v*q, at[1] + math.sin(a)*v*q + 34*q*q
                d.line([px, py, px - math.cos(a)*9*(1 - q), py - math.sin(a)*9*(1 - q)], fill=st['spark'] + (int(255*(1 - q)),), width=2)
            if k == 2:
                rr = 34 + 26*q
                d.arc([at[0] - 14, at[1] - rr, at[0] - 14 + rr*1.4, at[1] + rr], 115, 245, fill=(210, 240, 255, int(235*(1 - q))), width=4)
        if 0 <= t - h < 9:
            dust(b, OX + 215 + shift, GROUND, (t - h)/9, 9, 34, 30 + i)
            dust(b, OX + 75 + shift, GROUND, (t - h)/9, 7, 26, 40 + i)
    if shift > 2 and t < 36:                                              # vệt chân cày trên đất
        for x0 in (OX + 45, OX + 85, OX + 188, OX + 220):
            b.line([x0, GROUND + 4, x0 + shift, GROUND + 4], fill=(30, 30, 34, 170), width=3)
    shake = (0, 0)
    if any(t == h or t == h + 1 for h in HITS): shake = (random.Random(t).choice((-2, 2)), 0)
    return attack.stage(im, shift, air.merge(air.diver(t, 999, (70, 152)), under), fx, shake)

if __name__ == '__main__':
    parts = split(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 22)
    cw, ch = W*3//2, H*3//2
    cols = [[block(parts, k, t).resize((cw, ch), Image.NEAREST) for t in range(FRAMES)] for k in STYLES]
    frames = []
    for t in range(FRAMES):
        sheet = Image.new('RGB', (cw*3 + 16, ch + 40), (12, 24, 36)); d = ImageDraw.Draw(sheet)
        for c, k in enumerate(STYLES):
            x = c*(cw + 8)
            sheet.paste(cols[c][t], (x, 40)); d.text((x + 10, 6), STYLES[k]['name'], fill='white', font=font)
        frames.append(sheet)
    mix = Image.new('RGB', (frames[0].width, frames[0].height*3))
    for r, t in enumerate((10, 17, 30)): mix.paste(frames[t], (0, r*frames[0].height))
    pal = mix.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save(os.path.join(out, 'crab_block_options.gif'), save_all=True, append_images=q[1:], duration=MS, loop=0)
    picks = [0, 10, 17, 23, 30, 45]
    s = Image.new('RGB', (frames[0].width, frames[0].height*len(picks)))
    for r, t in enumerate(picks): s.paste(frames[t], (0, r*frames[0].height))
    s.resize((s.width//2, s.height//2)).save(os.path.join(out, 'block_strip.png'))
