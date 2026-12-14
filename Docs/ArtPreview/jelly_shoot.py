"""Sứa tím phóng điện. Chạy (cùng thư mục jelly_anim.py): python jelly_shoot.py <ảnh sứa> <thư mục ra>"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import jelly_anim as j

FW, FH = 460, 240
JX, JY = FW - 222, 4                       # góc trên trái khung sứa
TARGET = (64, 132)
N = 36                                     # 16 khung/giây
CHARGE, FIRE = range(8, 19), 19
CYAN, VIOLET, WHITE = (90, 220, 255), (176, 110, 255), (240, 252, 255)

def bolt(a, b, rnd, rough=.28, depth=5):
    pts = [a, b]
    off = math.dist(a, b)*rough
    for _ in range(depth):
        out = [pts[0]]
        for p, q in zip(pts, pts[1:]):
            dx, dy = q[0]-p[0], q[1]-p[1]; L = math.hypot(dx, dy) or 1
            k = rnd.uniform(-off, off)*.5
            out += [((p[0]+q[0])/2 - dy/L*k, (p[1]+q[1])/2 + dx/L*k), q]
        pts, off = out, off*.55
    return pts

def zap(img, a, b, rnd, w=2, col=CYAN, alpha=255, branches=0, rough=.28):
    pts = bolt(a, b, rnd, rough)
    paths = [(pts, w)]
    for _ in range(branches):
        i = rnd.randrange(4, len(pts) - 4)
        ang = math.atan2(b[1]-a[1], b[0]-a[0]) + rnd.choice((-1, 1))*rnd.uniform(.5, 1.1)
        L = rnd.uniform(16, 42)
        paths.append((bolt(pts[i], (pts[i][0] + math.cos(ang)*L, pts[i][1] + math.sin(ang)*L), rnd, .35, 3), 1))
    glow = Image.new('RGBA', img.size, (0, 0, 0, 0)); d = ImageDraw.Draw(glow)
    for p, pw in paths: d.line(p, fill=col + (alpha,), width=pw*4 + 2, joint='curve')
    img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(3)))
    d = ImageDraw.Draw(img)
    for p, pw in paths:
        d.line(p, fill=col + (alpha,), width=pw + 1, joint='curve')
        d.line(p, fill=WHITE + (alpha,), width=max(1, pw - 1), joint='curve')

def halo(img, c, r, col, alpha):
    l = Image.new('RGBA', img.size, (0, 0, 0, 0))
    ImageDraw.Draw(l).ellipse([c[0]-r, c[1]-r, c[0]+r, c[1]+r], fill=col + (alpha,))
    img.alpha_composite(l.filter(ImageFilter.GaussianBlur(r*.45)))

def orb(img, c, r, rnd, col=VIOLET):
    halo(img, c, r*2.2, col, 200); halo(img, c, r*1.25, CYAN, 255)
    d = ImageDraw.Draw(img)
    d.ellipse([c[0]-r*.8, c[1]-r*.8, c[0]+r*.8, c[1]+r*.8], fill=CYAN + (255,))
    d.ellipse([c[0]-r*.5, c[1]-r*.5, c[0]+r*.5, c[1]+r*.5], fill=WHITE + (255,))
    for k in range(5):
        a = rnd.uniform(0, math.tau); L = r*rnd.uniform(1.4, 2.4)
        zap(img, c, (c[0] + math.cos(a)*L, c[1] + math.sin(a)*L), rnd, 1, CYAN, 230, rough=.55)

def burst(img, c, t, rnd):                  # nổ điện khi trúng: t 0..1
    halo(img, c, 16 + 30*t, CYAN, int(230*(1 - t)))
    for k in range(9):
        a = k*math.tau/9 + rnd.uniform(-.3, .3); R = 14 + 40*t
        zap(img, (c[0] + math.cos(a)*R*.3, c[1] + math.sin(a)*R*.3), (c[0] + math.cos(a)*R, c[1] + math.sin(a)*R),
            rnd, 1, CYAN if k % 2 else VIOLET, int(255*(1 - t*.8)), rough=.5)

def jelly(src, i, charge, flash, recoil):
    ph = math.tau*(i % 16)/16; s = math.sin(ph)
    a = j.warp(src, squeeze=.07*s*(1 - charge) + .22*charge - .12*flash, lag_squeeze=.26*charge - .1*flash,
               wave=10*(1 - .7*charge), phase=ph, spread=.13*math.sin(ph - 1)*(1 - charge) + .18*flash,
               dy=6*math.sin(ph - .8)*(1 - charge) - 5*charge, dx=recoil, tilt=4*math.sin(ph - 2) - 8*charge + 14*flash)
    im = j.glow(a, min(1, .25 + .35*abs(s) + charge*.9))
    if flash > .5:                           # loá trắng lúc phóng
        white = Image.new('RGBA', im.size, (220, 245, 255, 255))
        m = Image.blend(im, white, .45); m.putalpha(im.getchannel('A')); im = m
    return j.aura(im, (110, 190, 255) if charge > .5 else (170, 110, 255), .35 + .55*charge, 9)

def frame(src, player, style, i):
    rnd = random.Random(i*31 + style*7)
    img = Image.new('RGBA', (FW, FH), (10, 32, 54, 255))
    c = ((i - CHARGE.start)/(len(CHARGE) - 1)) if i in CHARGE else 0.0
    flash = {FIRE: 1.0, FIRE+1: .7, FIRE+2: .3}.get(i, 0.0)
    if style == 2 and FIRE <= i <= FIRE + 6: flash = max(flash, .6)
    recoil = {FIRE: 9, FIRE+1: 7, FIRE+2: 5, FIRE+3: 3, FIRE+4: 1}.get(i, 0)
    hit = {1: 8, 2: 1, 3: 5}[style]          # số khung từ lúc phóng tới lúc trúng
    hurt = FIRE + hit <= i < FIRE + hit + 7
    shake = rnd.choice((-3, 3)) if hurt and i < FIRE + hit + 4 else 0
    p = player
    if hurt and i < FIRE + hit + 4:
        tintc = Image.blend(p, Image.new('RGBA', p.size, (150, 225, 255, 255)), .6 if i % 2 else .25); tintc.putalpha(p.getchannel('A')); p = tintc
    img.alpha_composite(p, (TARGET[0] - p.width//2 + shake, TARGET[1] - p.height//2))
    jim = jelly(src, i, c, flash, recoil)
    img.alpha_composite(jim, (JX, JY))
    mouth = (JX + j.OFF[0] + 66 + recoil, JY + j.OFF[1] + 58)      # dưới vòm chuông
    core = (mouth[0] - 46, mouth[1] + 16)

    if i in CHARGE:                          # báo trước: điện bò trên xúc tu, tụ về một điểm
        for k in range(2 + int(5*c)):
            a = (rnd.uniform(mouth[0]-50, mouth[0]+40), rnd.uniform(mouth[1]+10, mouth[1]+130))
            zap(img, a, core if style != 3 else mouth, rnd, 1, CYAN if k % 2 else VIOLET, int(120 + 130*c), rough=.4)
        if style == 1: orb(img, core, 3 + 13*c, rnd)
        if style == 2:                       # vạch ngắm mờ rồi rõ
            d = ImageDraw.Draw(img)
            for q in range(0, 20, 2):
                t0, t1 = q/20, (q + 1)/20
                pt = lambda t: (core[0] + (TARGET[0]-core[0])*t, core[1] + (TARGET[1]-core[1])*t)
                d.line([pt(t0), pt(t1)], fill=(255, 110, 130, int(60 + 180*c)), width=1)
            orb(img, core, 2 + 7*c, rnd, CYAN)
        if style == 3:                       # ba hạt điện quay quanh chuông
            for k in range(3):
                a = i*.7 + k*math.tau/3
                orb(img, (mouth[0] - 20 + math.cos(a)*46*(1 - c*.5), mouth[1] + math.sin(a)*24*(1 - c*.5)), 2 + 5*c, rnd)

    t = i - FIRE
    if style == 1:                           # cầu sét bay chậm, né được
        if 0 <= t < hit:
            q = t/hit
            pos = (core[0] + (TARGET[0]+20-core[0])*q, core[1] + (TARGET[1]-core[1])*q + 6*math.sin(t*1.9))
            for k in range(1, 4):
                qq = max(0, q - k*.07)
                halo(img, (core[0] + (TARGET[0]+20-core[0])*qq, core[1] + (TARGET[1]-core[1])*qq), 12 - 3*k, VIOLET, 150 - 35*k)
            orb(img, pos, 15, rnd)
        elif hit <= t < hit + 6: burst(img, (TARGET[0] + 16, TARGET[1]), (t - hit)/6, rnd)
    elif style == 2:                         # tia sét đánh thẳng tức thì
        if 0 <= t < 7:
            fade = 1 - max(0, t - 3)/4
            end = (TARGET[0] + 14, TARGET[1])
            zap(img, core, end, rnd, 4, VIOLET, int(255*fade), branches=5, rough=.2)
            zap(img, core, end, rnd, 2, CYAN, int(255*fade), branches=2, rough=.32)
            halo(img, core, 26*fade, WHITE, int(220*fade))
            if t >= hit: burst(img, end, min(1, (t - hit)/6), rnd)
    else:                                    # ba tia điện toả hình quạt
        for k, ang in enumerate((-24, 0, 24)):
            base = math.atan2(TARGET[1]-core[1], TARGET[0]-core[0]) + math.radians(ang)
            if 0 <= t < 10:
                d0 = t*(math.dist(core, TARGET) - 14)/hit
                head = (core[0] + math.cos(base)*d0, core[1] + math.sin(base)*d0)
                tail = (core[0] + math.cos(base)*max(0, d0 - 50), core[1] + math.sin(base)*max(0, d0 - 50))
                if k == 1 and t >= hit: continue
                zap(img, tail, head, rnd, 2, CYAN if k != 1 else VIOLET, 255, branches=1, rough=.45)
                halo(img, head, 9, WHITE, 230)
        if hit <= t < hit + 6: burst(img, (TARGET[0] + 16, TARGET[1]), (t - hit)/6, rnd)
    if hurt and i < FIRE + hit + 5:
        for k in range(5):
            x, y = TARGET[0] + rnd.uniform(-40, 40), TARGET[1] + rnd.uniform(-22, 22)
            zap(img, (x, y), (x + rnd.uniform(-26, 26), y + rnd.uniform(-22, 22)), rnd, 1, CYAN, 240, rough=.6)
    return img

TITLES = ('1. Cầu sét: bay chậm, né được', '2. Tia sét: đánh tức thì, có vạch báo', '3. Ba tia toả quạt')

if __name__ == '__main__':
    src = j.load(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    player = Image.open('D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/Characters/PlayerBasicSuit/player_basic_idle_00.png').convert('RGBA')
    player = player.resize((230, 192), Image.LANCZOS)
    F = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 22)
    rows = [[frame(src, player, s, i) for i in range(N)] for s in (1, 2, 3)]
    board = []
    for i in range(N):
        c = Image.new('RGB', (FW*2, (FH*2 + 6)*3 - 6), (90, 140, 170))
        for r in range(3):
            y = r*(FH*2 + 6)
            c.paste(rows[r][i].resize((FW*2, FH*2), Image.NEAREST).convert('RGB'), (0, y))
            ImageDraw.Draw(c).text((14, y + 10), TITLES[r], font=F, fill=(255, 255, 255))
        board.append(c)
    board[FIRE + 2].save(os.path.join(out, 'shoot_still.png'))
    board[CHARGE.stop - 2].save(os.path.join(out, 'shoot_charge.png'))
    small = [b.resize((b.width*3//4, b.height*3//4), Image.LANCZOS) for b in board]
    small[0].save(os.path.join(out, 'shoot_preview.gif'), save_all=True, append_images=small[1:], duration=[70]*(N-1) + [500], loop=0)
