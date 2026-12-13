"""Xem trước 3 kiểu tê liệt 1 giây trên nhân vật. Chạy (cùng thư mục jelly_bolts.py...): python stun.py <thư mục ra>"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps
import jelly_bolts as jb

W, H, K = 240, 200, 3
jb.FW, jb.FH = W, H
FPS, STUN, TAIL = 20, 20, 8                    # tê 1 s rồi 0,4 s cử động lại
C = (W//2 - 2, H//2 + 8)                       # tâm nhân vật
P = 'D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/Characters/PlayerBasicSuit/'

def sprite(name):
    return Image.open(P + name).convert('RGBA').resize((230, 192), Image.LANCZOS)

still = sprite('player_basic_idle_00.png')
moving = [sprite(f'player_basic_idle_{i:02d}.png') for i in range(6)]

def tinted(im, color, k):
    out = Image.blend(im, Image.new('RGBA', im.size, color + (255,)), k); out.putalpha(im.getchannel('A')); return out

def outline_points(im):
    """Điểm trên viền thân để tia điện bám theo."""
    a = im.getchannel('A').point(lambda v: 255 if v > 128 else 0)
    edge = ImageOps.invert(a.filter(ImageFilter.MinFilter(3)))
    pts = []
    px, pa = edge.load(), a.load()
    for y in range(0, im.height, 3):
        for x in range(0, im.width, 3):
            if pa[x, y] and px[x, y]: pts.append((x + C[0] - im.width//2, y + C[1] - im.height//2))
    return pts

EDGE = outline_points(still)

def scene(body, dx=0, dy=0, dim=0.0):
    base = Image.new('RGBA', (W, H), (12, 36, 60, 255))
    base.alpha_composite(body, (C[0] - body.width//2 + dx, C[1] - body.height//2 + dy))
    base = base.convert('RGB').resize((W*K, H*K), Image.LANCZOS)
    if dim: base = Image.blend(base, Image.new('RGB', base.size, (2, 6, 20)), dim)
    return base

def star(fx, c, r, a, col):
    pts = [(c[0] + (r if i % 2 == 0 else r*.4)*math.cos(a + i*math.pi/4), c[1] + (r if i % 2 == 0 else r*.4)*math.sin(a + i*math.pi/4)) for i in range(9)]
    fx.line(pts, col, 1.4)
    fx.dot(c, r*.28, jb.WHITE)

def arcs(fx, rnd, n, w, col, span=34):
    for _ in range(n):
        a = rnd.choice(EDGE)
        near = [p for p in EDGE if 10 < math.dist(a, p) < span]
        if near: jb.bolt(fx, a, rnd.choice(near), rnd, w, col, 1.0, 1, .55, taper=False)

def style_wrap(i):                             # 1: điện quấn quanh thân, giật run
    rnd = random.Random(i*17 + 1)
    dx, dy = rnd.choice((-3, -2, 2, 3)), rnd.choice((-2, 0, 2))
    flash = i % 4 == 0
    body = tinted(still, (170, 235, 255), .65 if flash else .22 + .12*(i % 2))
    base = scene(body, dx, dy, .18)
    fx = jb.Fx()
    arcs(fx, rnd, 9, 1.2, jb.CYAN); arcs(fx, rnd, 4, .9, jb.VIOLET, 60)
    if flash: fx.dot(C, 30, (40, 70, 140))
    for _ in range(14):
        p = rnd.choice(EDGE); a = rnd.uniform(0, math.tau); r = rnd.uniform(5, 16)
        fx.line([p, (p[0] + math.cos(a)*r, p[1] + math.sin(a)*r)], jb.ICE, .8)
    return fx.apply(base)

def style_cage(i):                             # 2: vòng điện khoá người, sao choáng trên đầu
    rnd = random.Random(i*23 + 5)
    body = tinted(still, (150, 130, 255), .2 + .1*(i % 2))
    base = scene(body, rnd.choice((-1, 1)), 0, .12)
    fx = jb.Fx()
    head = (C[0] + 22, C[1] - 58)
    for k, (cy, rx, ry, col) in enumerate(((-30, 46, 11, jb.CYAN), (4, 58, 15, jb.VIOLET), (38, 40, 10, jb.CYAN))):
        y = C[1] + cy + 4*math.sin(i*.6 + k*2)
        ph = i*.45*(1 if k % 2 == 0 else -1) + k
        pts = []
        for j in range(33):
            a = j/32*math.tau
            jit = rnd.uniform(-2.6, 2.6)
            pts.append((C[0] - 6 + math.cos(a)*(rx + jit), y + math.sin(a)*(ry + jit*.6)))
        fx.line(pts, col, 2.6, .8); fx.line(pts, jb.ICE, 1.0)
        for s in range(3):                     # hạt chạy trên vòng
            a = ph + s*math.tau/3
            fx.dot((C[0] - 6 + math.cos(a)*rx, y + math.sin(a)*ry), 2.6, jb.WHITE)
    for s in range(3):
        a = i*.4 + s*math.tau/3
        star(fx, (head[0] + math.cos(a)*24, head[1] + math.sin(a)*8), 6.5, i*.3 + s, (255, 230, 90))
    arcs(fx, rnd, 3, .8, jb.VIOLET)
    return fx.apply(base)

def style_xray(i):                             # 3: giật trắng âm bản kiểu X-quang
    rnd = random.Random(i*31 + 9)
    phase = i % 3
    if phase == 0:
        inv = ImageOps.invert(still.convert('RGB')).convert('RGBA'); inv.putalpha(still.getchannel('A'))
        body = tinted(inv, (10, 16, 46), .35)
        back = (188, 232, 255)
    else:
        body = tinted(still, (255, 255, 255) if phase == 1 else (90, 190, 255), .55 if phase == 1 else .4)
        back = None
    dx = rnd.choice((-4, -3, 3, 4))
    base = scene(body, dx, rnd.choice((-1, 1)), .25)
    if back:
        halo = Image.new('L', base.size, 0)
        ImageDraw.Draw(halo).ellipse([(C[0] - 62)*K, (C[1] - 66)*K, (C[0] + 62)*K, (C[1] + 66)*K], fill=170)
        halo = halo.filter(ImageFilter.GaussianBlur(20*K))
        base = Image.composite(Image.new('RGB', base.size, back), base, halo)
        base.paste(body.resize((body.width*K, body.height*K), Image.LANCZOS), ((C[0] - body.width//2 + dx)*K, (C[1] - body.height//2)*K),
                   body.resize((body.width*K, body.height*K), Image.LANCZOS))
    fx = jb.Fx()
    for _ in range(5):                         # tia phóng ra ngoài
        a = rnd.uniform(0, math.tau)
        p = (C[0] + math.cos(a)*24, C[1] + math.sin(a)*30)
        jb.bolt(fx, p, (C[0] + math.cos(a)*rnd.uniform(70, 96), C[1] + math.sin(a)*rnd.uniform(66, 88)), rnd, 1.7, jb.CYAN, 1.0, 1, .4)
    arcs(fx, rnd, 5, .9, jb.VIOLET)
    return fx.apply(base)

def recover(i):                                # hết tê: cử động lại, còn vài tia tắt dần
    rnd = random.Random(i + 77)
    base = scene(moving[i % 6])
    fx = jb.Fx()
    if i < 4: arcs(fx, rnd, 3 - i//2, .8, jb.CYAN)
    return fx.apply(base)

TITLES = ('1. Điện quấn thân', '2. Lồng điện và sao choáng', '3. Giật kiểu X-quang')

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    F = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 26)
    board = []
    for i in range(STUN + TAIL):
        c = Image.new('RGB', (W*K*3 + 16, H*K + 48), (90, 140, 170))
        for s, fn in enumerate((style_wrap, style_cage, style_xray)):
            f = fn(i) if i < STUN else recover(i - STUN)
            x = s*(W*K + 8)
            c.paste(f, (x, 48))
            d = ImageDraw.Draw(c)
            d.text((x + 14, 6), TITLES[s], font=F, fill=(255, 255, 255))
            d.text((x + 14, 62), f'TÊ LIỆT {max(0, (STUN - i)/FPS):.1f}s' if i < STUN else 'cử động lại',
                   font=F, fill=(255, 220, 90) if i < STUN else (150, 255, 170))
        board.append(c.resize((c.width//2, c.height//2), Image.LANCZOS))
    board[3].save(os.path.join(out, 'stun_still.png'))
    board[0].save(os.path.join(out, 'stun_preview.gif'), save_all=True, append_images=board[1:], duration=50, loop=0)
