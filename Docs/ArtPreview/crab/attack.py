"""3 đòn tấn công của cua cam (dựng trên walk.py). Chạy: python attack.py <ảnh> <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import walk
from walk import LEGS, TIP, leg, limb, turn, sample, grid, step, smooth
from parts import split, PIVOT

W, H, OX, OY = 450, 250, 165, 70
walk.W, walk.H, walk.OX, walk.OY = W, H, OX, OY
GROUND = OY + 150
FRAMES, MS = 48, 40

def key(t, pts):
    """Nội suy theo mốc [(khung, giá trị[, kiểu])], kiểu: 'in' tăng tốc, 'out' hãm, mặc định mượt."""
    if t <= pts[0][0]: return pts[0][1]
    for a, b in zip(pts, pts[1:]):
        if t <= b[0]:
            u = (t - a[0])/(b[0] - a[0]); e = b[2] if len(b) > 2 else ''
            u = u*u*u if e == 'in' else 1 - (1 - u)**3 if e == 'out' else u*u*(3 - 2*u)
            return a[1] + (b[1] - a[1])*u
    return pts[-1][1]

def pincer_forward(part, jaw):
    """Lật càng lớn cho hai hàm chĩa thẳng về phía trước (trái), há jaw độ."""
    h, w = part.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    upper = (xx > 62) & (yy < 53 - (xx - 65)*.38)
    low, up = part.copy(), part.copy()
    low[upper] = 0; up[~upper] = 0
    im = Image.fromarray(low, 'RGBA')
    im.alpha_composite(Image.fromarray(up, 'RGBA').rotate(jaw, Image.NEAREST, center=(62, 52)))
    a = np.array(im); out = np.zeros_like(a)
    out[:, :137] = a[:, :137][:, ::-1]                      # x -> 136 - x
    return out

def crab(parts, body, big, small, feet=None, flip=False):
    """big = (góc, phóng, há hàm, lệch x, lệch y); small = (góc, phóng)."""
    ang, sc, jaw, ex, ey = big
    layers = {}
    for n in LEGS:
        tip = feet[n] if feet else (0, 0)
        layers[n] = leg(parts[n], n, body, tip)
    X, Y = grid()
    layers['body'] = sample(parts['body'], X - body[0], Y - body[1])
    layers['claw_small'] = limb(parts['claw_small'], 'claw_small', body, small[0], small[1])
    if flip: layers['claw_big'] = turn(pincer_forward(parts['claw_big'], jaw), PIVOT['claw_big'], ang, sc, (body, (ex, ey)), 30)
    else: layers['claw_big'] = limb(parts['claw_big'], 'claw_big', body, ang, sc, jaw, (ex, ey))
    im = Image.new('RGBA', (W, H))
    for n in ['leg_d','body','leg_a','leg_b','leg_c','leg_e','leg_f','claw_small','claw_big']:
        im.alpha_composite(Image.fromarray(layers[n], 'RGBA'))
    return im

def tip_pos(body, big, pt=(108, 34)):
    """Vị trí đầu càng lớn trong khung."""
    ang, sc, jaw, ex, ey = big
    px, py = PIVOT['claw_big']; a = math.radians(ang)
    dx, dy = (pt[0] - px)*sc, (pt[1] - py)*sc
    return (OX + px + body[0] + ex + dx*math.cos(a) - dy*math.sin(a),
            OY + py + body[1] + ey + dx*math.sin(a) + dy*math.cos(a))

def charge_glow(im, k, col=(255, 90, 40)):
    """Báo hiệu trước đòn: gân xanh sáng lên, viền cam đỏ quanh người."""
    if k <= 0: return im
    a = np.array(im).astype(np.float32)
    g = (a[..., 1] > 105) & (a[..., 1] > a[..., 0]*.98) & (a[..., 1] > a[..., 2]*1.05) & (a[..., 3] > 0)
    a[g, :3] += (np.array((230, 255, 140), np.float32) - a[g, :3])*k
    body = a[..., 3] > 0
    a[body, :3] += (np.array(col, np.float32) - a[body, :3])*.18*k
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')
    halo = Image.new('RGBA', im.size, col + (0,))
    halo.putalpha(im.getchannel('A').filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(5)).point(lambda v: int(v*.85*k)))
    halo.alpha_composite(im)
    return halo

def pulse_warn(t, start, end):
    return 0 if not start <= t < end else (.45 + .55*math.sin((t - start)/(end - start)*math.pi*2.5)**2)

def star(d, x, y, r, al, col=(255, 240, 190), n=9, seed=1):
    rnd = random.Random(seed)
    for j in range(n):
        a = math.tau*j/n + rnd.random()*.4
        l = r*(.7 + rnd.random()*.6)
        d.line([x + math.cos(a)*l*.35, y + math.sin(a)*l*.35, x + math.cos(a)*l, y + math.sin(a)*l], fill=col + (al,), width=2)
    d.ellipse([x - r*.25, y - r*.25, x + r*.25, y + r*.25], fill=(255, 255, 255, al))

def dust(d, x, y, q, n, spread, seed):
    rnd = random.Random(seed)
    for j in range(n):
        s = rnd.choice((-1, 1)); v = rnd.random()
        cx, cy = x + s*spread*q*(.25 + v), y - 22*q*rnd.random()
        r = 1.5 + 5*q*rnd.random()
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(178, 170, 150, int(200*(1 - q))))

def layer(): 
    l = Image.new('RGBA', (W, H)); return l, ImageDraw.Draw(l)

def stage(sprite, shift=0, back=None, front=None, shake=(0, 0)):
    bg = Image.new('RGBA', (W, H), (22, 52, 74, 255)); d = ImageDraw.Draw(bg)
    d.rectangle([0, GROUND, W, H], fill=(58, 62, 66, 255)); d.line([0, GROUND, W, GROUND], fill=(120, 116, 104, 255), width=2)
    for j in range(14):
        x, y, r = (j*61) % W, GROUND + 8 + (j*17) % 18, 2 + j % 3
        d.ellipse([x - r, y - r*.6, x + r, y + r*.6], fill=(92, 92, 90, 255))
    sh, e = layer(); e.ellipse([OX + 34 + shift, GROUND + 2, OX + 235 + shift, GROUND + 15], fill=(0, 0, 0, 80))
    bg.alpha_composite(sh)
    if back: bg.alpha_composite(back)
    moved = Image.new('RGBA', (W, H)); moved.paste(sprite, (int(round(shift)), 0))
    bg.alpha_composite(moved)
    if front: bg.alpha_composite(front)
    if shake != (0, 0):
        out = Image.new('RGBA', (W, H), (22, 52, 74, 255)); out.paste(bg, shake); return out
    return bg

GUARD_BIG = (7, 1.04, 0, -3, -7); GUARD_SMALL = (-16, 1.04)

def snap_attack(parts, t):
    """1. Lùi lấy đà, chồm tới kẹp một phát."""
    bx = key(t, [(0,0),(16,16),(20,-30,'in'),(24,-34),(30,-32),(44,0)])
    by = key(t, [(0,4),(16,7),(20,2),(24,5),(44,4)])
    ang = key(t, [(0,7),(5,10),(6,8),(16,22),(20,-18,'in'),(24,-22),(30,-18),(36,8),(37,10),(44,7)])
    jaw = key(t, [(0,4),(14,34),(19,36),(21,0,'in'),(30,0),(44,4)])
    ex = key(t, [(0,-3),(16,4),(20,-26,'in'),(30,-24),(36,-4),(44,-3)])
    ey = key(t, [(0,-7),(16,-10),(20,8,'in'),(30,6),(44,-7)])
    big = (ang, 1.04 + .08*smooth((t-12)/8)*(1-smooth((t-30)/10)), jaw, ex, ey)
    body = (bx, by)
    im = charge_glow(crab(parts, body, big, (key(t,[(0,-16),(16,-30),(21,8,'in'),(44,-16)]), 1.04),
                          {n: (0, 0) for n in LEGS}, 6 <= t < 37), pulse_warn(t, 3, 19))
    fx, d = layer()
    hit = 21
    if hit <= t < hit + 9:
        q = (t - hit)/9; x, y = tip_pos(body, (ang, 1.12, 0, ex, ey), (26, 42))
        star(d, x - 6, y, 12 + 30*q, int(255*(1 - q)), seed=3)
        d.arc([x - 34 - 20*q, y - 40, x + 30 - 20*q, y + 40], 120, 240, fill=(200, 240, 255, int(220*(1 - q))), width=3)
    shake = (random.Random(t).choice((-3, 3)), 0) if hit <= t < hit + 3 else (0, 0)
    return stage(im, front=fx, shake=shake)

def slam_attack(parts, t):
    """2. Giơ càng quá đầu rồi nện xuống, sóng đất chạy tới trước."""
    by = key(t, [(0,4),(8,2),(18,-6),(22,12,'in'),(30,11),(44,4)])
    bx = key(t, [(0,0),(18,10),(22,-12,'in'),(30,-12),(44,0)])
    ang = key(t, [(0,7),(18,34),(19,35),(22,-78,'in'),(30,-76),(44,7)])
    ex = key(t, [(0,-3),(18,6),(22,-12,'in'),(30,-12),(44,-3)])
    ey = key(t, [(0,-7),(18,-20),(22,14,'in'),(30,14),(44,-7)])
    jaw = key(t, [(0,4),(10,16),(20,0),(30,0),(44,4)])
    big = (ang, 1.04 + .1*smooth((t-8)/10)*(1-smooth((t-32)/10)), jaw, ex, ey)
    body = (bx, by)
    im = charge_glow(crab(parts, body, big, (key(t,[(0,-16),(18,-34),(22,14,'in'),(44,-16)]), 1.04)), pulse_warn(t, 3, 20))
    fx, d = layer(); back, b = layer()
    hit = 22
    x0 = min(W, max(0, tip_pos((-12, 12), (-78, 1.14, 0, -12, 14), (92, 30))[0]))
    if t >= hit:
        q = (t - hit)/16
        front_x = x0 - 150*min(1, q*1.25)
        al = int(255*(1 - smooth((t - 32)/12)))
        rnd = random.Random(5); px, py = x0 + 10, GROUND + 3
        while px > front_x:                                   # vết nứt
            nx, ny = px - 9, GROUND + 3 + rnd.randint(-2, 7)
            b.line([px, py, nx, ny], fill=(255, 150, 40, al), width=3)
            b.line([px, py, nx, ny], fill=(215, 255, 130, al), width=1)
            px, py = nx, ny
        for j in range(8):                                    # gai đá trồi lên lần lượt
            sx = x0 - 6 - j*17; u = (t - hit - j*1.6)/9
            if 0 <= u <= 1 and sx > 4:
                h = (44 + (j % 3)*12)*math.sin(math.pi*min(1, u*1.1))**.7
                d.polygon([(sx - 10, GROUND + 3), (sx - 3, GROUND - h), (sx + 3, GROUND - h*.55), (sx + 11, GROUND + 3)],
                          fill=(176, 92, 52, 255), outline=(36, 22, 24, 255))
                d.polygon([(sx - 8, GROUND + 3), (sx - 3, GROUND - h + 3), (sx - 1, GROUND + 3)], fill=(245, 158, 72, 255))
                d.line([sx - 3, GROUND - h, sx + 1, GROUND - h*.3], fill=(255, 232, 170, 255), width=1)
        if t < hit + 14: dust(d, x0, GROUND, (t - hit)/14, 26, 62, 9)
        if t < hit + 8: star(d, x0, GROUND - 4, 18 + 34*(t - hit)/8, int(255*(1 - (t - hit)/8)), (255, 190, 90), 11)
    k = max(0, 1 - (t - hit)/7) if t >= hit else 0
    shake = (int(round(random.Random(t).uniform(-5, 5)*k)), int(round(random.Random(t+99).uniform(-4, 4)*k)))
    return stage(im, back=back, front=fx, shake=shake)

def ram_attack(parts, t):
    """3. Thu càng chắn trước mặt rồi lao thẳng tới húc."""
    shift = key(t, [(0,0),(14,22),(28,-96,'in'),(31,-88,'out'),(46,0)])
    crouch = key(t, [(0,4),(14,13),(17,9),(28,9),(32,4),(48,4)])
    ang = key(t, [(0,7),(13,-34),(28,-36),(31,-18,'out'),(44,7)])
    ex = key(t, [(0,-3),(13,10),(28,4),(44,-3)])
    ey = key(t, [(0,-7),(13,8),(28,8),(44,-7)])
    jaw = key(t, [(0,4),(13,0),(28,0),(31,22),(36,0),(48,4)])
    big = (ang, 1.04, jaw, ex, ey)
    body = (key(t, [(0,0),(14,6),(20,-8),(28,-8),(34,4),(46,0)]), crouch)
    feet = {}
    for n in LEGS:
        if 16 <= t < 29 or 33 <= t < 46:
            dx, dy, _ = step((t/6.0 if t < 30 else -t/11.0) + walk.GAIT[n], .5, 22, 11)
        elif 6 <= t < 14:                                     # cào đất lấy đà
            dx, dy = (8*math.sin(t*1.6), -4*abs(math.sin(t*1.6))) if n in ('leg_a','leg_b') else (0, 0)
        else: dx, dy = 0, 0
        feet[n] = (dx, dy)
    im = charge_glow(crab(parts, body, big, (key(t,[(0,-16),(13,-58),(28,-55),(44,-16)]), 1.04), feet), pulse_warn(t, 2, 17))
    fx, d = layer(); back, b = layer()
    if 6 <= t < 16: dust(b, OX + 60 + shift, GROUND, ((t - 6) % 5)/5, 8, 26, t//5)
    if 17 <= t < 30:
        for s in range(6):                                    # bụi kéo phía sau
            u = (t - 17 - s*1.5)/9
            if 0 <= u < 1: dust(b, OX + 190 + key(17 + s*1.5, [(14,22),(28,-96,'in')]), GROUND, u, 10, 26, 20 + s)
        for j in range(9):
            y = OY + 40 + j*13; x = OX + 215 + shift + (j*29 % 40)
            b.line([x, y, x + 34 + (j % 3)*14, y], fill=(190, 232, 250, 150), width=2)
    if 28 <= t < 37:
        q = (t - 28)/9; x, y = OX + 36 - 96, OY + 100
        star(d, x, y, 16 + 34*q, int(255*(1 - q)), seed=7, n=11)
    shake = (random.Random(t).choice((-4, 4)), 0) if 28 <= t < 31 else (0, 0)
    return stage(im, shift, back, fx, shake)

ATTACKS = [('1. Chồm tới kẹp càng', snap_attack), ('2. Nện càng, gai đất trồi', slam_attack), ('3. Thu càng lao húc', ram_attack)]

if __name__ == '__main__':
    parts = split(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 22)
    cols = [[fn(parts, t).resize((W*3//2, H*3//2), Image.NEAREST) for t in range(FRAMES)] for _, fn in ATTACKS]
    frames = []
    for t in range(FRAMES):
        sheet = Image.new('RGB', (W*3//2*3 + 16, H*3//2 + 40), (12, 24, 36)); d = ImageDraw.Draw(sheet)
        for c, (name, _) in enumerate(ATTACKS):
            x = c*(W*3//2 + 8)
            sheet.paste(cols[c][t], (x, 40)); d.text((x + 10, 6), name, fill='white', font=font)
        frames.append(sheet)
    mix = Image.new('RGB', (frames[0].width, frames[0].height*3))
    for r, t in enumerate((12, 23, 31)): mix.paste(frames[t], (0, r*frames[0].height))
    pal = mix.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save(os.path.join(out, 'crab_attack_options.gif'), save_all=True, append_images=q[1:],
              duration=[MS]*(FRAMES - 1) + [500], loop=0)
    picks = [8, 16, 21, 24, 29, 34]
    s = Image.new('RGB', (frames[0].width, frames[0].height*len(picks)))
    for r, t in enumerate(picks): s.paste(frames[t], (0, r*frames[0].height))
    s.resize((s.width//2, s.height//2)).save(os.path.join(out, 'attack_strip.png'))
