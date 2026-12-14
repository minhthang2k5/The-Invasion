"""3 kiểu bò trên đáy của cua cam (ảnh concept GDD image1.gif). Chạy: python walk.py <ảnh> <thư mục ra>"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from parts import split, PIVOT

W, H = 300, 214
OX, OY = 20, 34                     # vị trí ảnh gốc trong khung
N = 24
LEGS = ['leg_a','leg_b','leg_c','leg_d','leg_e','leg_f']
TIP = {'leg_a':(11,157),'leg_b':(48,159),'leg_c':(94,167),'leg_d':(144,155),'leg_e':(189,156),'leg_f':(220,166)}

def smooth(t):
    t = np.clip(t, 0, 1); return t*t*(3 - 2*t)

def grid():
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    return xx - OX, yy - OY

def sample(src, x, y):
    h, w = src.shape[:2]
    ix, iy = np.floor(x + .5).astype(int), np.floor(y + .5).astype(int)
    ok = (ix >= 0) & (ix < w) & (iy >= 0) & (iy < h)
    out = np.zeros((H, W, 4), np.uint8); out[ok] = src[iy[ok], ix[ok]]
    return out

def leg(src, name, body, tip):
    """Gốc chân đi theo thân, đầu chân theo quỹ đạo bước."""
    px, py = PIVOT[name]; tx, ty = TIP[name]
    ux, uy = tx - px, ty - py; L2 = ux*ux + uy*uy
    X, Y = grid(); x, y = X - body[0], Y - body[1]
    for _ in range(4):
        t = smooth(((x - px)*ux + (y - py)*uy)/L2*1.1)
        x = X - (body[0]*(1 - t) + tip[0]*t)
        y = Y - (body[1]*(1 - t) + tip[1]*t)
    return sample(src, x, y)

def turn(src, hinge, ang, scale, offset, soft=0):
    """Xoay cứng quanh khớp; soft > 0: phần sát khớp đi ít theo offset để không hở khỏi thân."""
    px, py = hinge; body, extra = offset
    X, Y = grid()
    a = math.radians(-ang)
    ox, oy = body[0] + extra[0], body[1] + extra[1]
    for _ in range(4):
        rx, ry = X - ox - px, Y - oy - py
        x = px + (rx*math.cos(a) - ry*math.sin(a))/scale
        y = py + (rx*math.sin(a) + ry*math.cos(a))/scale
        if not soft: break
        w = smooth(np.hypot(x - px, y - py)/soft)
        ox, oy = body[0] + extra[0]*w, body[1] + extra[1]*w
    return sample(src, x, y)

def limb(src, name, body, ang, scale=1.0, jaw=0.0, extra=(0, 0)):
    """Càng xoay quanh khớp; jaw > 0 mở hàm trên (tách riêng, xoay cứng nên không bị nhoè)."""
    if not jaw:
        return turn(src, PIVOT[name], ang, scale, (body, extra), soft=30 if extra != (0, 0) else 0)
    h, w = src.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    upper = (xx > 62) & (yy < 53 - (xx - 65)*.38)
    low, up = src.copy(), src.copy()
    low[upper] = 0; up[~upper] = 0
    out = Image.fromarray(turn(low, PIVOT[name], ang, scale, (body, extra), 30), 'RGBA')
    # hàm trên: xoay quanh bản lề rồi đặt theo cùng phép biến đổi của cả càng
    im = Image.fromarray(up, 'RGBA').rotate(jaw, Image.NEAREST, center=(62, 52))
    out.alpha_composite(Image.fromarray(turn(np.array(im), PIVOT[name], ang, scale, (body, extra), 30), 'RGBA'))
    return np.array(out)

def step(phase, duty, stride, lift):
    """Chân chống đất trượt ra sau (sang phải) đều; chân vung nhấc lên đưa tới trước."""
    p = phase % 1.0
    if p < duty:
        return (-stride/2 + stride*p/duty, 0.0, True)
    q = (p - duty)/(1 - duty)
    return (stride/2 - stride*(q*q*(3 - 2*q)), -lift*math.sin(math.pi*q), False)

# chân trái / phải xen kẽ
GAIT = {'leg_a':0.0,'leg_b':0.5,'leg_c':0.0,'leg_d':0.5,'leg_e':0.0,'leg_f':0.5}

STYLES = {
 1: dict(name='1. Bò nhanh, lách cách', cycles=2, duty=.55, stride=16, lift=11, ms=45),
 2: dict(name='2. Lê bước nặng, rung đất', cycles=1, duty=.70, stride=20, lift=17, ms=75),
 3: dict(name='3. Thủ thế, giơ càng kẹp', cycles=2, duty=.60, stride=12, lift=8, ms=55),
}

def pose(k, i):
    st = STYLES[k]; u = i/N; ph = u*st['cycles']; w = math.tau*ph
    if k == 1:
        body = (math.sin(w)*1.2, -abs(math.sin(w))*3 + 1)
        big = (-3 + 4*math.sin(w + .6), 1.0, 0.0); small = (4*math.sin(w + 2.4), 1.0)
    elif k == 2:
        h = (ph*2) % 1.0                                  # mỗi nửa chu kỳ một lần nện chân
        body = (math.sin(w)*2.5, 4.5*math.exp(-h*6) - 3.0*math.sin(math.pi*h))
        big = (3 + 6*math.sin(w - 1.2), 1.0, 0.0); small = (-5*math.sin(w - 1.6), 1.0)
    else:
        body = (math.sin(w)*.8, 5 - abs(math.sin(w))*2)   # hạ thấp người
        snap = (u*2) % 1.0                                # mở từ từ, kẹp "cạch" nhanh
        jaw = 24*math.sin(math.pi/2*min(1, snap/.6)) if snap < .6 else 24*max(0, 1 - (snap - .6)/.1)
        big = (7 + 2*math.sin(w), 1.04, jaw); small = (-16 + 3*math.sin(w + 1), 1.04)
    return st, ph, body, big, small

def render(parts, k, i):
    st, ph, body, big, small = pose(k, i)
    big_extra = (-3, -7) if k == 3 else (0, 0)
    layers, lands = {}, []
    for n in LEGS:
        dx, dy, down = step(ph + GAIT[n], st['duty'], st['stride'], st['lift'])
        layers[n] = leg(parts[n], n, body, (dx, dy))
        since = ((ph + GAIT[n]) % 1.0)
        if down and since < .22: lands.append((OX + TIP[n][0] + dx, OY + TIP[n][1], since/.22))
    X, Y = grid()
    layers['body'] = sample(parts['body'], X - body[0], Y - body[1])
    layers['claw_small'] = limb(parts['claw_small'], 'claw_small', body, small[0], small[1])
    layers['claw_big'] = limb(parts['claw_big'], 'claw_big', body, big[0], big[1], big[2], big_extra)
    im = Image.new('RGBA', (W, H))
    for n in ['leg_d','body','leg_a','leg_b','leg_c','leg_e','leg_f','claw_small','claw_big']:
        im.alpha_composite(Image.fromarray(layers[n], 'RGBA'))
    return im, lands

def scene(parts, k, i):
    st = STYLES[k]
    crab, lands = render(parts, k, i)
    bg = Image.new('RGBA', (W, H), (22, 52, 74, 255)); d = ImageDraw.Draw(bg, 'RGBA')
    ground = OY + 150
    d.rectangle([0, ground, W, H], fill=(58, 62, 66, 255)); d.line([0, ground, W, ground], fill=(120, 116, 104, 255), width=2)
    travel = st['stride']/st['duty']*st['cycles']                # quãng đường đúng bằng chân chống đất
    off = travel*i/N
    for j in range(-1, int(W/travel) + 2):                        # sỏi trôi để thấy cua đang bò
        x = j*travel + off
        for fx, fy, r in ((.1, 8, 3), (.45, 19, 2), (.7, 11, 4), (.9, 24, 2)):
            px = x + fx*travel
            d.ellipse([px - r, ground + fy - r*.6, px + r, ground + fy + r*.6], fill=(92, 92, 90, 255))
    sh = Image.new('RGBA', (W, H)); ImageDraw.Draw(sh).ellipse([OX + 34, ground + 2, OX + 235, ground + 15], fill=(0, 0, 0, 80))
    bg.alpha_composite(sh)
    bg.alpha_composite(crab)
    if k == 2:
        fx = Image.new('RGBA', (W, H)); e = ImageDraw.Draw(fx)
        for x, y, q in lands:
            for sgn, sc, up in ((-1, 1.0, .5), (1, .9, .7), (-1, .45, 1.6), (1, .55, 1.2), (-1, .7, 1.0), (1, .3, 2.0)):
                cx, cy, r = x + sgn*(3 + 15*q*sc), y - 1 - 8*q*up, 1.2 + 3.5*q*sc
                e.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(178, 170, 150, int(210*(1 - q))))
        bg.alpha_composite(fx)
    return bg

if __name__ == '__main__':
    parts = split(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 22)
    # mỗi kiểu chạy đúng tốc độ riêng, ghép chung theo mốc 20 ms
    cache = {k: [scene(parts, k, i).resize((W*2, H*2), Image.NEAREST) for i in range(N)] for k in STYLES}
    total = math.lcm(*[N*STYLES[k]['ms'] for k in STYLES])
    total = min(total, 3600)
    frames = []
    for t in range(0, total, 40):
        sheet = Image.new('RGB', (W*2*3 + 16, H*2 + 40), (12, 24, 36)); d = ImageDraw.Draw(sheet)
        for c, k in enumerate(STYLES):
            x = c*(W*2 + 8)
            sheet.paste(cache[k][int(t/STYLES[k]['ms']) % N], (x, 40))
            d.text((x + 10, 6), STYLES[k]['name'], fill='white', font=font)
        frames.append(sheet)
    pal = frames[0].quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save(os.path.join(out, 'crab_walk_options.gif'), save_all=True, append_images=q[1:], duration=40, loop=0)
    strip = Image.new('RGB', (W*2*4, H*2*3), (12, 24, 36))
    for r, k in enumerate(STYLES):
        for c in range(4):
            strip.paste(cache[k][c*3], (c*W*2, r*H*2))
    strip.resize((strip.width//2, strip.height//2)).save(os.path.join(out, 'strip.png'))
