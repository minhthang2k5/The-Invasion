"""Sứa tím bắn ba tia sét toả quạt (hiệu ứng mịn, phát sáng cộng dồn).
Chạy (cùng thư mục jelly_anim.py, jelly_shoot.py): python jelly_bolts.py <ảnh sứa> <thư mục ra>"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import jelly_anim as j
import jelly_shoot as sh

K = 3                                        # hiệu ứng vẽ ở độ phân giải gấp 3
FW, FH = 460, 240
N, FIRE, HIT = 44, 20, 9                     # 20 khung/giây
CHARGE = range(6, FIRE)
TARGET = (66, 132)
ANGLES = (-25, 0, 25)
DEEP, VIOLET, CYAN, ICE, WHITE = (70, 30, 190), (170, 80, 255), (60, 200, 255), (170, 240, 255), (255, 255, 255)

class Fx:
    """Lớp ánh sáng: vẽ trên nền đen rồi cộng vào cảnh, kèm quầng nhiều tầng."""
    def __init__(self):
        self.im = Image.new('RGB', (FW*K, FH*K), (0, 0, 0)); self.d = ImageDraw.Draw(self.im)
    def line(self, pts, col, w, fade=1.0):
        c = tuple(int(v*fade) for v in col)
        self.d.line([(x*K, y*K) for x, y in pts], fill=c, width=max(1, int(w*K)), joint='curve')
    def dot(self, p, r, col, fade=1.0):
        c = tuple(int(v*fade) for v in col)
        self.d.ellipse([(p[0]-r)*K, (p[1]-r)*K, (p[0]+r)*K, (p[1]+r)*K], fill=c)
    def ring(self, p, r, col, w, a0=0, a1=360, fade=1.0, squash=1.0):
        c = tuple(int(v*fade) for v in col)
        self.d.arc([(p[0]-r)*K, (p[1]-r*squash)*K, (p[0]+r)*K, (p[1]+r*squash)*K], a0, a1, fill=c, width=max(1, int(w*K)))
    def apply(self, base):
        small = self.im.resize((FW, FH), Image.BILINEAR)
        wide = small.filter(ImageFilter.GaussianBlur(9)).resize((FW*K, FH*K), Image.BILINEAR)
        mid = self.im.filter(ImageFilter.GaussianBlur(3.2*K))
        near = self.im.filter(ImageFilter.GaussianBlur(1.1*K))
        out = base
        for l in (wide, mid, near, self.im):
            out = ImageChops.add(out, l)
        return out

def bolt(fx, a, b, rnd, width=1.6, col=CYAN, fade=1.0, forks=2, rough=.3, taper=True):
    """Tia sét: quầng màu, thân sáng, lõi trắng; dày ở gốc, mảnh dần; có nhánh."""
    pts = sh.bolt(a, b, rnd, rough)
    n = len(pts) - 1
    for i in range(n):
        w = width*(1 - .65*i/n) if taper else width
        fx.line(pts[i:i+2], col, w*2.3, fade*.85)
    for i in range(n):
        w = width*(1 - .65*i/n) if taper else width
        fx.line(pts[i:i+2], ICE, w*1.1, fade); fx.line(pts[i:i+2], WHITE, w*.55, fade)
    for _ in range(forks):
        i = rnd.randrange(3, max(4, n - 3))
        ang = math.atan2(b[1]-a[1], b[0]-a[0]) + rnd.choice((-1, 1))*rnd.uniform(.45, 1.2)
        L = math.dist(a, b)*rnd.uniform(.14, .34)
        q = (pts[i][0] + math.cos(ang)*L, pts[i][1] + math.sin(ang)*L)
        sub = sh.bolt(pts[i], q, rnd, .42, 4)
        fx.line(sub, col, width*.9, fade*.8); fx.line(sub, ICE, width*.38, fade)

def plasma(fx, c, r, t, rnd, fade=1.0):
    """Quả cầu plasma: lõi trắng, vỏ xanh, quầng tím, cung điện xoay."""
    fx.ring(c, r*1.3, DEEP, r*.5, fade=fade); fx.ring(c, r*1.02, VIOLET, r*.34, fade=fade)
    fx.ring(c, r*.74, CYAN, r*.3, fade=fade); fx.dot(c, r*.5, DEEP, fade*.7); fx.dot(c, r*.3, ICE, fade)
    for _ in range(3):                                   # tia lõi giật bên trong quả cầu
        a = rnd.uniform(0, math.tau)
        bolt(fx, (c[0] - math.cos(a)*r*.8, c[1] - math.sin(a)*r*.8), (c[0] + math.cos(a)*r*.8, c[1] + math.sin(a)*r*.8), rnd, .55, CYAN, fade, 0, .7, taper=False)
    for k in range(3):
        a0 = (t*47 + k*120) % 360
        fx.ring(c, r*(1.55 + .18*k), CYAN if k != 1 else VIOLET, .7, a0, a0 + 100, fade, squash=.55 + .2*k)
    for _ in range(4):
        a = rnd.uniform(0, math.tau); L = r*rnd.uniform(1.6, 2.7)
        bolt(fx, c, (c[0] + math.cos(a)*L, c[1] + math.sin(a)*L), rnd, .6, VIOLET, fade, 0, .6)

def impact(fx, c, t, rnd):                   # t 0..1
    f = 1 - t
    if t < .4: fx.dot(c, 20*(1 - t*2), WHITE, 1 - t*2); fx.dot(c, 30, CYAN, (.4 - t)*1.6)
    fx.ring(c, 10 + 52*t, ICE, 3.4*f + .4, fade=f, squash=.9)
    fx.ring(c, 4 + 34*t, VIOLET, 2.2*f + .3, fade=f)
    for k in range(8):
        a = k*math.tau/8 + rnd.uniform(-.25, .25); R = 16 + 46*t
        bolt(fx, (c[0] + math.cos(a)*R*.25, c[1] + math.sin(a)*R*.25), (c[0] + math.cos(a)*R, c[1] + math.sin(a)*R),
             rnd, 1.3*f + .3, CYAN if k % 2 else VIOLET, f**.5, 1, .42)
    for k in range(18):
        a = rnd.uniform(0, math.tau); v = rnd.uniform(20, 70)
        p = (c[0] + math.cos(a)*v*t, c[1] + math.sin(a)*v*t + 22*t*t)
        fx.line([p, (p[0] - math.cos(a)*6*f, p[1] - math.sin(a)*6*f)], ICE, 1.1*f + .3, f)

def frame(src, player, i):
    rnd = random.Random(i*37 + 11)
    c = ((i - CHARGE.start)/(len(CHARGE) - 1)) if i in CHARGE else 0.0
    flash = {FIRE: 1.0, FIRE+1: .7, FIRE+2: .35}.get(i, 0.0)
    recoil = {FIRE: 10, FIRE+1: 8, FIRE+2: 5, FIRE+3: 3, FIRE+4: 1}.get(i, 0)
    hurt = FIRE + HIT <= i < FIRE + HIT + 8
    base = Image.new('RGBA', (FW, FH), (10, 30, 52, 255))
    p = player
    if hurt and i < FIRE + HIT + 6:
        tintc = Image.blend(p, Image.new('RGBA', p.size, (150, 225, 255, 255)), .7 if i % 2 else .25); tintc.putalpha(p.getchannel('A')); p = tintc
    shake = rnd.choice((-3, 3)) if hurt and i < FIRE + HIT + 4 else 0
    base.alpha_composite(p, (TARGET[0] - p.width//2 + shake, TARGET[1] - p.height//2))
    base.alpha_composite(sh.jelly(src, i, c, flash, recoil), (sh.JX, sh.JY))
    base = base.convert('RGB').resize((FW*K, FH*K), Image.NEAREST)
    if c: base = Image.blend(base, Image.new('RGB', base.size, (2, 6, 18)), .35*c)   # nền tối đi khi tụ điện
    fx = Fx()

    mouth = (sh.JX + j.OFF[0] + 66 + recoil, sh.JY + j.OFF[1] + 58)
    core = (mouth[0] - 46, mouth[1] + 16)
    aim = math.atan2(TARGET[1]-core[1], TARGET[0]-core[0])
    muzzles = [(core[0] + math.cos(aim + math.radians(a))*4, core[1] + math.sin(aim + math.radians(a))*26*a/25) for a in ANGLES]

    if i in CHARGE:
        for k in range(3 + int(6*c)):        # điện bò trên xúc tu
            a = (rnd.uniform(mouth[0]-55, mouth[0]+45), rnd.uniform(mouth[1]+15, mouth[1]+135))
            b = (a[0] + rnd.uniform(-24, 24), a[1] - rnd.uniform(10, 45))
            bolt(fx, a, b, rnd, .8, CYAN if k % 2 else VIOLET, .5 + .5*c, 1, .45)
        for k, m in enumerate(muzzles):      # ba quả cầu quay vào vị trí bắn
            a = i*.55 + k*math.tau/3
            orbit = (mouth[0] - 14 + math.cos(a)*56, mouth[1] + 10 + math.sin(a)*40)
            e = min(1, max(0, (c - .35)/.55)); e = e*e*(3 - 2*e)
            pos = (orbit[0] + (m[0]-orbit[0])*e, orbit[1] + (m[1]-orbit[1])*e)
            plasma(fx, pos, 2 + 5.5*c, i + k*9, rnd, .5 + .5*c)
            bolt(fx, mouth, pos, rnd, .55 + .5*c, VIOLET, .35 + .5*c, 0, .35)
        if c > .7:
            for r_ in (38*(1 - c)*3 + 12,): fx.ring(core, r_, ICE, 1.2, fade=(c - .7)*3)

    t = i - FIRE
    if 0 <= t < 3:                           # chớp bung lúc phóng
        fx.dot(core, 22 - 6*t, WHITE, 1 - t*.3); fx.ring(core, 16 + 20*t, ICE, 3 - t*.8, fade=1 - t*.28)
        for k in range(10):
            a = rnd.uniform(0, math.tau); L = 24 + 14*t
            bolt(fx, core, (core[0] + math.cos(a)*L, core[1] + math.sin(a)*L), rnd, 1.1, VIOLET, 1 - t*.28, 0, .5)
    dist = math.dist(core, TARGET) - 12
    for k, ang in enumerate(ANGLES):
        d_ = aim + math.radians(ang)
        ux, uy = math.cos(d_), math.sin(d_)
        head_d = 14 + t*(dist - 14)/HIT if t >= 0 else -1
        if head_d < 0 or head_d > dist*1.5: continue
        stopped = k == 1 and t >= HIT
        head = (core[0] + ux*head_d, core[1] + uy*head_d)
        back = max(0, head_d - 92)
        tail = (core[0] + ux*back, core[1] + uy*back)
        life = 1.0 if t <= HIT + 1 else max(0, 1 - (t - HIT - 1)/4)
        if not stopped and life > 0:
            for s_, (w, col) in enumerate(((2.1, CYAN if k != 1 else VIOLET), (1.0, VIOLET if k != 1 else CYAN), (.6, ICE))):
                off = (s_ - 1)*5
                bolt(fx, (head[0] - uy*off*.2, head[1] + ux*off*.2), (tail[0] - uy*off, tail[1] + ux*off), rnd, w, col, life, 2 if s_ == 0 else 0, .34)
            plasma(fx, head, 7.5, t*2 + k*5, rnd, life)
            for _ in range(9):               # tàn điện rơi lại phía sau
                q = rnd.random(); side = rnd.uniform(-13, 13)
                p_ = (tail[0] + (head[0]-tail[0])*q - uy*side, tail[1] + (head[1]-tail[1])*q + ux*side)
                fx.dot(p_, rnd.uniform(.5, 1.4), ICE, q*life)
        if 0 <= t < 3:                       # vệt ion nối từ đầu nòng
            bolt(fx, core, head, rnd, .7, VIOLET, .7 - t*.2, 1, .22, taper=False)
    if HIT <= t < HIT + 9:
        impact(fx, (TARGET[0] + 16, TARGET[1]), (t - HIT)/9, rnd)
    if hurt and i < FIRE + HIT + 7:
        for _ in range(6):
            x, y = TARGET[0] + rnd.uniform(-44, 40), TARGET[1] + rnd.uniform(-26, 26)
            bolt(fx, (x, y), (x + rnd.uniform(-28, 28), y + rnd.uniform(-24, 24)), rnd, .8, CYAN, 1, 0, .6)
    out = fx.apply(base)
    if t == HIT: out = Image.blend(out, Image.new('RGB', out.size, (210, 240, 255)), .28)     # chớp màn hình khi trúng
    return out

if __name__ == '__main__':
    src = j.load(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    player = Image.open('D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/Characters/PlayerBasicSuit/player_basic_idle_00.png').convert('RGBA')
    player = player.resize((230, 192), Image.LANCZOS)
    frames = [frame(src, player, i) for i in range(N)]
    frames[FIRE - 3].save(os.path.join(out, 'bolts_charge.png'))
    frames[FIRE + 4].save(os.path.join(out, 'bolts_fly.png'))
    small = [f.resize((FW*2, FH*2), Image.LANCZOS) for f in frames]
    small[0].save(os.path.join(out, 'bolts_preview.gif'), save_all=True, append_images=small[1:], duration=[55]*(N-1) + [500], loop=0)
