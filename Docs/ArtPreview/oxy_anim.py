"""Điểm oxy: trai ngậm bóng khí. Chạy (cần gen_suit.py cùng thư mục): python oxy_anim.py <thư mục frame> <thư mục xem>"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFont
import gen_suit as g

CX, CY = g.PIVOT[0], g.PIVOT[1] + 30        # tâm vòng = tâm sprite
HW, HH = 130, 156                            # nửa khung cắt (px)
ROCK   = ((74, 82, 104), (40, 44, 64), (122, 134, 160))
ROCK_D = ((52, 58, 78), (28, 30, 46), (90, 100, 124))
CORAL  = ((200, 62, 84), (128, 30, 54), (255, 124, 128))
SHELL  = ((150, 110, 190), (92, 60, 128), (210, 176, 240))
SHELL_D= ((112, 80, 148), (68, 44, 100), (162, 130, 200))
LIP    = ((240, 170, 200), (180, 100, 150), (255, 214, 230))
CY_, CYL, AMBER = (70, 220, 255), (220, 252, 255), (255, 190, 80)

def P(x, y): return (CX + x, CY + y)
def poly(pts, col, **kw): g.shape([P(*p) for p in pts], col, **kw)
def line(pts, col, w, a=255): g.stroke([P(*p) for p in pts], col, w, a)
def halo(c, r, al=180, col=CY_): g.halo([P(c[0]-4, c[1]), P(c[0]+4, c[1])], r, al, col)

def bubble(c, r, a=240, big=False, sx=1.0, sy=1.0):
    pts = [P(c[0] + math.cos(t/40*math.tau)*r*sx, c[1] + math.sin(t/40*math.tau)*r*sy) for t in range(40)]
    layer = g.blank(); d = ImageDraw.Draw(layer); p = g.sc(pts)
    d.polygon(p, fill=(90, 215, 255, a//(3 if big else 4)))
    d.line(p + p[:1], fill=(190, 240, 255, a), width=g.px(12 if big else 9))
    g.img.alpha_composite(layer)
    line([(c[0] + r*.66*sx*math.cos(math.radians(t)), c[1] + r*.66*sy*math.sin(math.radians(t))) for t in range(195, 256, 10)],
         (255, 255, 255), r*.13 + 5, a)
    line([(c[0] + r*.4, c[1] + r*.45), (c[0] + r*.52, c[1] + r*.3)], (255, 255, 255), r*.09 + 4, a*3//4)

def base():                                  # tảng đá nổi và san hô
    for x, h, lean in ((-285, 190, -40), (295, 160, 30)):
        a, tip = P(x, 370), P(x + lean, 370 - h)
        g.shape(g.tube(a, tip, 24, 12), CORAL, line=8, shade=16)
        mid = P(x + lean*.5, 370 - h*.5)
        for dx, dy in ((-62, -.78), (58, -.66)):
            g.shape(g.tube(mid, P(x + lean*.5 + dx, 370 + h*dy), 16, 9), CORAL, line=8, shade=10)
    poly([(-350, 330), (-200, 290), (0, 310), (210, 285), (355, 335), (260, 420), (90, 470), (20, 520), (-90, 455), (-250, 420)], ROCK, shade=42)
    poly([(-220, 370), (-60, 390), (110, 365), (200, 390), (60, 450), (10, 495), (-80, 430)], ROCK_D, shade=22)

def fan(cy, rx, ry, up, col, teeth=9):
    """Một nửa vỏ sò. up=1 dựng lên, -1 úp xuống; ry âm cho nửa trên gập xuống."""
    pts = [(-rx, cy)]
    for i in range(teeth*2 + 1):
        t = math.pi*(1 - i/(teeth*2)); k = 1.0 if i % 2 else .9
        pts.append((math.cos(t)*rx*k, cy - up*math.sin(t)*ry*k))
    pts.append((rx, cy))
    poly(pts, col, shade=36)
    for i in range(1, teeth):
        t = math.pi*i/teeth
        line([(math.cos(t)*rx*.16, cy - up*math.sin(t)*ry*.16), (math.cos(t)*rx*.84, cy - up*math.sin(t)*ry*.84)], col[1], 16)

def clam(open_):
    """open_ 0 = khép, 1 = mở hết; mọi giá trị ở giữa đều liền mạch."""
    base()
    hinge = 215 - 25*open_
    fan(hinge, 315 + 5*max(0, 1 - open_), 170, -1, SHELL)
    fan(hinge, 315 - 15*min(open_, 1), 135 + 305*open_, 1, SHELL_D)
    gap = 4 + 31*min(open_, 1)                       # khe hồng hé rộng dần
    poly([(-300, hinge - 2), (-120, hinge + gap), (120, hinge + gap), (300, hinge - 2), (120, hinge - gap*.6), (-120, hinge - gap*.6)],
         LIP, line=7, shade=min(14, gap*.5))
    if open_ < .03:
        line([(-305, hinge), (-150, hinge + 9), (0, hinge + 1), (150, hinge + 11), (305, hinge)], AMBER, 14)

def small(b, x, y, r, a=235):
    if a > 8 and r > 3: bubble((x, y), r, a)

def body_ready(i, n=8):
    ph = math.tau*i/n; s = math.sin(ph)
    halo((0, 40), 250 + 20*s, 185 + 25*s)
    clam(1)
    bubble((0, 20 + 12*s), 170, big=True, sx=1 + .035*math.sin(2*ph), sy=1 - .035*math.sin(2*ph))
    halo((0, 20 + 12*s), 55 + 10*s, 220, CYL)
    for k, (x0, r) in enumerate(((-135, 27), (95, 19), (35, 23), (150, 14))):
        t = (i/n + k*.27) % 1
        small(None, x0 + math.sin(t*9 + k)*18, -140 - 260*t, r, int(245*(1 - t)))

def body_use(i):                             # bóng khí vỡ, bọt ùa lên, vỏ khép dần
    open_ = [1, 1, .8, .5, .2, 0][i]
    if i < 3: halo((0, 20), 320 - 40*i, 230 - 50*i, CYL)
    clam(open_)
    if i == 0: bubble((0, 0), 195, big=True, sx=1.08, sy=.93)
    else:
        ring_r = 120 + 75*i
        for a in range(0, 360, 30):
            t = math.radians(a + i*9)
            if i < 4:
                line([(math.cos(t)*ring_r*.72, 20 + math.sin(t)*ring_r*.62), (math.cos(t)*ring_r*.95, 20 + math.sin(t)*ring_r*.82)], CYL, 18 - 3*i, 255 - 55*i)
    rnd = random.Random(8)
    for _ in range(22):
        x, y0, v, r = rnd.uniform(-160, 160), rnd.uniform(-20, 120), rnd.uniform(40, 95), rnd.uniform(14, 40)
        if i: small(None, x*(1 + i*.12), y0 - v*i, r*(1 - i*.09), 250 - 34*i)

GROW = 48

def body_grow(i, n=GROW):                    # đang hồi: vỏ hé dần theo thời gian
    p = i/(n - 1)
    clam(.9*p)
    if p < .9:                               # quầng cam nhạt dần khi sắp mở
        halo((0, 218), 90, 120*(1 - p), AMBER)
    rnd = random.Random(3)
    for k in range(3):                       # bọt nhỏ rỉ ra, nhiều hơn khi khe rộng
        t = (i*.11 + k*.34) % 1
        x = rnd.uniform(-90, 90)
        if p > k*.22:
            small(None, x + math.sin(t*8 + k)*14, 150 - 230*t, 8 + 8*p, int(190*(1 - t)))

def body_open(i):                            # hồi xong: bật mở hẳn, bóng khí phồng lên
    open_ = [.94, 1.0, 1.06, 1.04, .99, 1][i]
    bub = [.2, .5, .8, 1.02, 1.12, 1][i]
    halo((0, 40), 140 + 25*i, 80 + 22*i)
    clam(open_)
    bubble((0, 20), 170*bub, big=True)
    halo((0, 20), 55*bub, 220, CYL)
    if i >= 2:
        for a in range(0, 360, 45):
            t = math.radians(a); r = 200 + (i - 2)*42
            line([(math.cos(t)*r*.85, 20 + math.sin(t)*r*.8), (math.cos(t)*r, 20 + math.sin(t)*r*.95)], CYL, 14, 255 - (i - 2)*65)

def arc(r, a0, a1, col, w, al=255):
    n = max(2, int(abs(a1 - a0)/6))
    line([(r*math.cos(math.radians(a0 + (a1-a0)*i/n)), r*math.sin(math.radians(a0 + (a1-a0)*i/n))) for i in range(n+1)], col, w, al)

def ring_ready(i, n=4):
    g.halo([P(365*math.cos(t/40*math.tau), 365*math.sin(t/40*math.tau)) for t in range(41)], 36, 90 + 25*math.sin(math.tau*i/n))
    for k in range(8): arc(365, k*45 + 6 + i*45/n, k*45 + 39 + i*45/n, CY_, 17)

def render(fn, *a):
    g.img = g.blank(); fn(*a)
    f = g.done()
    cx = g.FW/2 + (CX - g.PIVOT[0])*g.K/g.SS
    cy = g.FH/2 + (CY - g.PIVOT[1])*g.K/g.SS
    return f.crop((round(cx - HW), round(cy - HH), round(cx + HW), round(cy + HH)))

SETS = dict(ready=(body_ready, 8), use=(body_use, 6), grow=(body_grow, GROW), open=(body_open, 6),
            ring=(ring_ready, 4))

if __name__ == '__main__':
    art, prev = sys.argv[1], sys.argv[2]
    os.makedirs(art, exist_ok=True); os.makedirs(prev, exist_ok=True)
    A = {}
    for name, (fn, n) in SETS.items():
        A[name] = [render(fn, i) for i in range(n)]
        for i, f in enumerate(A[name]): f.save(os.path.join(art, f'oxy_clam_{name}_{i:02d}.png'))
    con = Image.new('RGBA', (HW*2*8, HH*2*4), (14, 44, 72, 255))
    rows = (A['ready'], A['use'], [A['grow'][round(k*47/7)] for k in range(8)], A['open'])
    for j, frames in enumerate(rows):
        for i, f in enumerate(frames):
            if j in (0, 3): con.alpha_composite(A['ring'][i % 4], (i*HW*2, j*HH*2))
            con.alpha_composite(f, (i*HW*2, j*HH*2))
    con.resize((HW*2*8*2//3, HH*2*4*2//3), Image.LANCZOS).save(os.path.join(prev, 'oxy_contact.png'))
    # GIF: một vòng đời sẵn sàng -> nạp -> đang hồi -> hồi xong (thời gian hồi rút ngắn)
    out = []
    def add(body, ring, label, col):
        c = Image.new('RGBA', (HW*2, HH*2), (14, 44, 72, 255))
        if ring: c.alpha_composite(ring)
        c.alpha_composite(body)
        c = c.resize((HW*4, HH*4), Image.LANCZOS)
        ImageDraw.Draw(c).text((HW*2, 24), label, font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30), fill=col, anchor='mm')
        out.append(c.convert('RGB'))
    for i in range(16): add(A['ready'][i % 8], A['ring'][i % 4], 'Sẵn sàng', CY_)
    for i in range(6): add(A['use'][i], None, 'Bấm E: nạp oxy', (255, 255, 255))
    for i in range(48): add(A['grow'][i], None, 'Đang hồi', AMBER)
    for i in range(6): add(A['open'][i], A['ring'][i % 4], 'Hồi xong', CY_)
    out[0].save(os.path.join(prev, 'oxy_preview.gif'), save_all=True, append_images=out[1:], duration=100, loop=0)
