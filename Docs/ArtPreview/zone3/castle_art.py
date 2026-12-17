"""Lâu đài người cá (hậu cảnh Khu 3), vẽ bằng code. Chạy: python castle_art.py <thư mục ra> [K]
K = pixel mỗi đơn vị vẽ (mặc định 4). Xuất castle.png (nền trong suốt, không có đèn) và castle.json (mốc, đèn nhấp nháy)."""
import os, sys, json
OUT = sys.argv[1]
CK = float(sys.argv[2]) if len(sys.argv) > 2 else 4.0
os.environ['CW'] = str(int(1280 * CK)); os.environ['CH'] = str(int(720 * CK))
import numpy as np, math, os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H = int(os.environ.get('CW', 1280)), int(os.environ.get('CH', 720))
_tc = {}


def tex(seed):
    if seed in _tc:
        return _tc[seed]
    r = np.random.default_rng(seed)
    t = np.zeros((H, W), 'f4')
    tot = 0
    for s, w in ((96, 1.0), (32, .8), (10, .6), (3, .45)):
        a = r.random((H // s + 3, W // s + 3)).astype('f4')
        t += w * np.asarray(Image.fromarray(a).resize((W, H), Image.BICUBIC))
        tot += w
    t = t / tot
    t = (t - t.min()) / (t.max() - t.min())
    _tc[seed] = t
    return t


def newmask():
    return Image.new('L', (W, H), 0)


class C:
    def __init__(self, top, bot):
        t = np.linspace(0, 1, H)[:, None, None]
        top, bot = np.array(top, 'f4'), np.array(bot, 'f4')
        self.a = (top * (1 - t) + bot * t) * np.ones((1, W, 1), 'f4')

    def fill(self, mask, col, amp=.35, seed=1, edge=.3, col2=None, blur=.8):
        if blur:
            mask = mask.filter(ImageFilter.GaussianBlur(blur))
        bb = mask.getbbox()
        if bb is None:
            return
        x0, y0, x1, y1 = max(bb[0] - 10, 0), max(bb[1] - 10, 0), min(bb[2] + 10, W), min(bb[3] + 10, H)
        m = np.asarray(mask, 'f4')[y0:y1, x0:x1] / 255.
        t = tex(seed)[y0:y1, x0:x1][..., None]
        col = np.array(col, 'f4')
        if col2 is not None:
            c = col + (np.array(col2, 'f4') - col) * t
        else:
            c = col * (1 + amp * (t - .5) * 2)
        if edge:
            hi = np.clip(m - np.roll(m, (4, 4), (0, 1)), 0, 1)
            lo = np.clip(m - np.roll(m, (-5, -5), (0, 1)), 0, 1)
            k = lambda z: np.asarray(Image.fromarray((z * 255).astype('u1')).filter(ImageFilter.GaussianBlur(1.6)), 'f4')[..., None] / 255.
            c = c * (1 + edge * 1.6 * k(hi) - edge * 1.4 * k(lo))
        m3 = m[..., None]
        self.a[y0:y1, x0:x1] = self.a[y0:y1, x0:x1] * (1 - m3) + c * m3

    def modulate(self, modimg, region, strength):
        """modimg: L image, 128 neutral. region: L mask."""
        bb = region.getbbox()
        if bb is None:
            return
        x0, y0, x1, y1 = bb
        m = np.asarray(region, 'f4')[y0:y1, x0:x1] / 255.
        f = (np.asarray(modimg, 'f4')[y0:y1, x0:x1] - 128) / 128.
        self.a[y0:y1, x0:x1] *= (1 + strength * f * m)[..., None]

    def dark(self, lines, region, s=.5, blur=.9):
        l = np.asarray(lines.filter(ImageFilter.GaussianBlur(blur)), 'f4') / 255.
        r = region if isinstance(region, np.ndarray) else np.asarray(region, 'f4') / 255.
        self.a *= (1 - s * l * r)[..., None]

    def tint(self, mask, col, s):
        m = (np.asarray(mask.filter(ImageFilter.GaussianBlur(6)), 'f4') / 255.)[..., None] * s
        self.a = self.a * (1 - m) + np.array(col, 'f4') * m

    def fog(self, col, f):
        self.a = self.a * (1 - f) + np.array(col, 'f4') * f

    def glow(self, x, y, r, col, k=1.0):
        R = int(r * 2.2)
        x0, y0, x1, y1 = max(int(x - R), 0), max(int(y - R), 0), min(int(x + R), W), min(int(y + R), H)
        if x1 <= x0 or y1 <= y0:
            return
        yy, xx = np.mgrid[y0:y1, x0:x1]
        d2 = ((xx - x) ** 2 + (yy - y) ** 2) / (r * r)
        g = np.exp(-d2 * 2.2)[..., None] * k
        self.a[y0:y1, x0:x1] += np.array(col, 'f4') * g

    def add(self, mask, col, k=1.0, blur=0):
        if blur:
            mask = mask.filter(ImageFilter.GaussianBlur(blur))
        m = (np.asarray(mask, 'f4') / 255.)[..., None] * k
        self.a += np.array(col, 'f4') * m

    def rays(self, items, col, k, seed=3, blur=16):
        m = newmask()
        d = ImageDraw.Draw(m)
        for (x0, w0, x1, w1) in items:
            d.polygon([(x0 - w0 / 2, 0), (x0 + w0 / 2, 0), (x1 + w1 / 2, H * .95), (x1 - w1 / 2, H * .95)], fill=255)
        m = m.filter(ImageFilter.GaussianBlur(blur))
        mm = np.asarray(m, 'f4') / 255.
        t = tex(seed)
        mm = mm * (.55 + .8 * t) * np.linspace(1, .15, H)[:, None]
        self.a += np.array(col, 'f4') * (mm * k)[..., None]

    def bubbles(self, n, seed, col=(200, 235, 245)):
        r = np.random.default_rng(seed)
        m = newmask()
        d = ImageDraw.Draw(m)
        for _ in range(n):
            x, y, s = r.random() * W, r.random() * H, r.choice([2, 3, 3, 4, 6, 8])
            d.ellipse([x - s, y - s, x + s, y + s], outline=150, width=1)
            d.ellipse([x - s * .5, y - s * .6, x - s * .1, y - s * .2], fill=200)
        self.add(m, col, .5, .5)

    def vig(self, k):
        yy, xx = np.mgrid[0:H, 0:W]
        v = ((xx - W / 2) / (W / 2)) ** 2 * .7 + ((yy - H / 2) / (H / 2)) ** 2 * .6
        self.a *= (1 - k * np.clip(v, 0, 1.2))[..., None]

    def save(self, p, label=None):
        im = Image.fromarray(np.clip(self.a, 0, 255).astype('u1'))
        if label:
            d = ImageDraw.Draw(im)
            f = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 26)
            d.text((25, 18), label, font=f, fill=(255, 255, 255), stroke_width=3, stroke_fill=(0, 20, 30))
        im.save(p)


def poly(pts):
    m = newmask()
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return m


def rect(x0, y0, x1, y1):
    m = newmask()
    ImageDraw.Draw(m).rectangle([x0, y0, x1, y1], fill=255)
    return m


def arch_pts(cx, base, w, spring, apex, kind='gothic', n=40):
    h = spring - apex
    L, R = [], []
    for i in range(n + 1):
        s = i / n
        if kind == 'gothic':
            y = spring - h * s ** .65
        else:
            y = spring - h * math.sqrt(max(0, 1 - (1 - s) ** 2))
        L.append((cx - w / 2 * (1 - s), y))
        R.append((cx + w / 2 * (1 - s), y))
    return [(cx - w / 2, base)] + L + R[::-1] + [(cx + w / 2, base)]


def union(*ms):
    a = np.zeros((H, W), 'f4')
    for m in ms:
        a = np.maximum(a, np.asarray(m, 'f4'))
    return Image.fromarray(a.astype('u1'))


def sub(a, b):
    return Image.fromarray(np.clip(np.asarray(a, 'i2') - np.asarray(b, 'i2'), 0, 255).astype('u1'))


def blocks(c, region, x0, y0, x1, y1, bw, bh, seed, s=.5):
    r = np.random.default_rng(seed)
    l = newmask()
    d = ImageDraw.Draw(l)
    row = 0
    y = y0
    while y < y1:
        d.line([(x0, y), (x1, y)], fill=255, width=2)
        off = (bw / 2 if row % 2 else 0)
        x = x0 - off
        while x < x1:
            x += bw * (.8 + .4 * r.random())
            d.line([(x, y), (x, y + bh)], fill=255, width=2)
        y += bh
        row += 1
    c.dark(l, region if isinstance(region, np.ndarray) else np.asarray(region, 'f4') / 255., s)


def ground(x0, x1, y, amp, seed, bot=H + 5):
    r = np.random.default_rng(seed)
    ph = r.random(4) * 6
    pts = [(x0, bot)]
    for x in range(int(x0), int(x1) + 1, 8):
        yy = y + amp * (math.sin(x / 60 + ph[0]) * .6 + math.sin(x / 23 + ph[1]) * .3 + math.sin(x / 9 + ph[2]) * .15)
        pts.append((x, yy))
    pts.append((x1, bot))
    return poly(pts)


def seaweed(x, y, L, seed, n=4, wd=5):
    r = np.random.default_rng(seed)
    m = newmask()
    d = ImageDraw.Draw(m)
    for _ in range(n):
        ln = L * (.6 + .5 * r.random())
        ph = r.random() * 6
        xo = x + r.normal(0, 14)
        pts = []
        for i in range(21):
            t = i / 20
            pts.append((xo + 16 * math.sin(t * 4 + ph) * t + (r.random() - .5), y - ln * t))
        for i in range(20):
            w = max(1, int(wd * (1 - i / 20)))
            d.line([pts[i], pts[i + 1]], fill=255, width=w)
    return m


def coral(x, y, L, seed, ang=-90, w=9, depth=0, m=None, d=None):
    top = m is None
    if top:
        m = newmask()
        d = ImageDraw.Draw(m)
    r = np.random.default_rng(seed + depth * 13 + int(x))
    x2 = x + L * math.cos(math.radians(ang))
    y2 = y + L * math.sin(math.radians(ang))
    d.line([(x, y), (x2, y2)], fill=255, width=max(2, int(w)))
    if depth < 4 and L > 9:
        for da in (-28, 22):
            coral(x2, y2, L * (.68 + .1 * r.random()), seed, ang + da + r.normal(0, 8), w * .65, depth + 1, m, d)
    return m if top else None


def statue(x, y, s):
    m = newmask()
    d = ImageDraw.Draw(m)
    P = lambda pts: [(x + px * s, y + py * s) for px, py in pts]
    d.ellipse(P([(-13, -178), (13, -150)]), fill=255)
    d.polygon(P([(-22, -148), (22, -148), (18, -95), (-18, -95)]), fill=255)
    d.polygon(P([(-18, -140), (-40, -110), (-34, -105), (-14, -125)]), fill=255)
    d.polygon(P([(18, -140), (44, -126), (42, -118), (14, -125)]), fill=255)
    tail = [(-17, -96), (17, -96), (14, -60), (6, -35), (16, -12), (34, -4), (30, 4), (0, 0), (-12, -10), (-14, -40), (-12, -65)]
    d.polygon(P(tail), fill=255)
    d.line(P([(44, -220), (44, 0)]), fill=255, width=max(2, int(4 * s)))
    d.polygon(P([(36, -225), (52, -225), (50, -205), (46, -208), (44, -214), (42, -208), (38, -205)]), fill=255)
    return m


def banner(x, y, w, h):
    return poly([(x - w / 2, y), (x + w / 2, y), (x + w / 2, y + h), (x, y + h - w * .3), (x - w / 2, y + h)])

import os


C.glow = lambda *a, **k: None   # ánh sáng thêm bằng sprite trong Unity
K = CK
rng = np.random.default_rng(11)
FL = 650
CX = 640

STONE = (52, 78, 82)
STONE2 = (82, 110, 108)
TRIM = (104, 130, 126)
DARK = (8, 20, 24)
GLOW = (90, 232, 208)
ROOF = (28, 66, 64)
ROOF2 = (60, 104, 92)
MOSS = (44, 108, 60)
PEARL = (205, 255, 240)


def R(x0, y0, x1, y1): return rect(x0 * K, y0 * K, x1 * K, y1 * K)
def PL(pts): return poly([(x * K, y * K) for x, y in pts])
def AP(cx, base, w, spring, apex, kind='gothic'): return PL(arch_pts(cx, base, w, spring, apex, kind))
def cone(cx, w, yb, yt, flare=1.25, n=24):
    L, R_ = [], []
    for i in range(n + 1):
        t = i / n
        hw = (w / 2) * (1 - t) ** flare
        y = yb - (yb - yt) * t
        e = 5 if i == 0 else 0
        L.append((cx - hw - e, y)); R_.append((cx + hw + e, y))
    return PL(L + R_[::-1])


c = C((16, 58, 74), (3, 12, 18))
DYN = []


def dg(x, y, r, col, k, kind):
    c.glow(x * K, y * K, r * K, col, k * .45)
    DYN.append((x * K, y * K, r * K, col, k * .55, kind, float(rng.random() * 6.283)))

ML = lambda: newmask()


# ---------------------------------------------------------------- helpers
def masonry(region, x0, y0, x1, y1, bw, bh, seed, moss_top=True, strength=.5, cracks=3):
    """Individually shaded stone blocks, mortar, cracks, stains, moss."""
    r = np.random.default_rng(seed)
    mod = Image.new('L', (W, H), 128)
    md = ImageDraw.Draw(mod)
    mort = ML(); mdr = ImageDraw.Draw(mort)
    y = y0; row = 0
    while y < y1:
        off = bw * .5 if row % 2 else 0
        x = x0 - off
        while x < x1:
            w = bw * (.75 + .5 * r.random())
            v = int(128 + r.normal(0, 26))
            md.rectangle([(x) * K, y * K, (x + w) * K, (y + bh) * K], fill=max(40, min(220, v)))
            mdr.line([(x * K, y * K), ((x + w) * K, y * K)], fill=255, width=2)
            mdr.line([((x + w) * K, y * K), ((x + w) * K, (y + bh) * K)], fill=255, width=2)
            if r.random() < .05:   # missing / dark block
                md.rectangle([(x + 2) * K, (y + 2) * K, (x + w - 2) * K, (y + bh - 2) * K], fill=30)
            x += w
        y += bh; row += 1
    c.modulate(mod, region, strength)
    c.dark(mort, region, .55)
    # cracks
    cr = ML(); d = ImageDraw.Draw(cr)
    for _ in range(cracks):
        x = r.uniform(x0 + 10, x1 - 10); y = r.uniform(y0 + 10, (y0 + y1) / 2)
        pts = [(x * K, y * K)]
        for _ in range(7):
            x += r.normal(0, 4); y += r.uniform(4, 12)
            pts.append((x * K, y * K))
        d.line(pts, fill=255, width=2)
    c.dark(cr, region, .7)
    # moss band under the top edge and patches
    if moss_top:
        mm = ML(); d = ImageDraw.Draw(mm)
        x = x0
        while x < x1:
            h = r.uniform(6, 34)
            d.rectangle([x * K, y0 * K, (x + r.uniform(8, 20)) * K, (y0 + h) * K], fill=255)
            x += r.uniform(10, 26)
        mm = mm.filter(ImageFilter.GaussianBlur(5))
        reg = np.minimum(np.asarray(region, 'f4'), np.asarray(mm, 'f4')).astype('u1')
        c.tint(Image.fromarray(reg), MOSS, .55)
    # water stains
    st = ML(); d = ImageDraw.Draw(st)
    for _ in range(int((x1 - x0) / 22)):
        x = r.uniform(x0, x1); y = r.uniform(y0, (y0 + y1) * .6)
        d.line([(x * K, y * K), ((x + r.normal(0, 1)) * K, (y + r.uniform(30, 90)) * K)], fill=120, width=int(3 * K))
    st = st.filter(ImageFilter.GaussianBlur(3))
    c.dark(st, region, .35, 1)


def stone_fill(mask, seed, base=STONE, base2=STONE2):
    c.fill(mask, base, seed=seed, edge=.45, col2=base2)


def window(x, y, w, h, lit=True, k=.8):
    frame = AP(x, y + h / 2 + 3, w + 10, y - h / 6, y - h / 2 - 5)
    c.fill(frame, TRIM, edge=.5, blur=.5, amp=.2)
    m = AP(x, y + h / 2, w, y - h / 6, y - h / 2)
    c.fill(m, DARK, edge=0, blur=.4)
    if lit:
        inner = AP(x, y + h / 2 - 1, w - 5, y - h / 6, y - h / 2 + 3)
        c.fill(inner, GLOW, edge=0, blur=.5, col2=(40, 160, 150))
        mu = ML(); d = ImageDraw.Draw(mu)
        d.line([(x * K, (y - h / 2) * K), (x * K, (y + h / 2) * K)], fill=255, width=2)
        d.line([((x - w / 2) * K, (y + h * .1) * K), ((x + w / 2) * K, (y + h * .1) * K)], fill=255, width=2)
        c.fill(mu, DARK, edge=0, blur=.4)
        dg(x, y, max(w, h) * .95, GLOW, k * .45, 'flick')
    c.fill(R(x - w / 2 - 6, y + h / 2, x + w / 2 + 6, y + h / 2 + 4), TRIM, edge=.5, blur=.4)


def shingles(x, w, yb, yt, seed, flare=1.25):
    m = cone(x, w, yb, yt, flare)
    c.fill(m, ROOF, seed=seed, edge=.5, col2=ROOF2)
    r = np.random.default_rng(seed)
    mod = Image.new('L', (W, H), 128); md = ImageDraw.Draw(mod)
    ln = ML(); d = ImageDraw.Draw(ln)
    y = yt; row = 0
    sw = 13
    while y < yb + 8:
        hw = w / 2 + 8
        off = sw / 2 if row % 2 else 0
        xx = x - hw - off
        while xx < x + hw:
            v = int(128 + r.normal(0, 24))
            md.rectangle([xx * K, y * K, (xx + sw) * K, (y + 10) * K], fill=max(50, min(210, v)))
            d.arc([xx * K, (y - 4) * K, (xx + sw) * K, (y + 10) * K], 20, 160, fill=255, width=2)
            xx += sw
        y += 9; row += 1
    c.modulate(mod, m, .6)
    c.dark(ln, m, .55)
    # ridge ribs
    rb = ML(); d = ImageDraw.Draw(rb)
    for k in range(-3, 4):
        d.line([(x * K, yt * K), ((x + k * (w / 6.5)) * K, yb * K)], fill=255, width=3)
    c.dark(rb, m, .35)
    # moss on the lower rim, missing tiles
    mm = ML(); d = ImageDraw.Draw(mm)
    d.rectangle([(x - w) * K, (yb - 16) * K, (x + w) * K, (yb + 6) * K], fill=255)
    mm = mm.filter(ImageFilter.GaussianBlur(5 * K))
    reg = np.minimum(np.asarray(m, 'f4'), np.asarray(mm, 'f4')).astype('u1')
    c.tint(Image.fromarray(reg), MOSS, .5)
    return m


def finial(x, yt, tall=34):
    c.fill(R(x - 1.3, yt - tall, x + 1.3, yt + 4), TRIM, edge=0, blur=.4)
    e = ML(); ImageDraw.Draw(e).ellipse([(x - 4) * K, (yt - tall * .55 - 4) * K, (x + 4) * K, (yt - tall * .55 + 4) * K], fill=255)
    c.fill(e, TRIM, edge=.4, blur=.4)
    c.fill(PL([(x - 5, yt - tall), (x + 5, yt - tall), (x, yt - tall - 16)]), TRIM, edge=0, blur=.4)
    dg(x, yt - tall - 4, 30, PEARL, .8, 'pulse')
    c.glow(x * K, (yt - tall - 4) * K, 6 * K, (255, 255, 255), .7)


def corbels(x0, x1, y):
    m = ML(); d = ImageDraw.Draw(m)
    xx = x0
    while xx < x1:
        d.polygon([(xx * K, y * K), ((xx + 8) * K, y * K), ((xx + 4) * K, (y + 10) * K)], fill=255)
        xx += 10
    c.fill(m, TRIM, edge=.4, blur=.4)


def battlements(x0, x1, y, h=14, w=12, gap=9):
    m = ML(); d = ImageDraw.Draw(m)
    xx = x0
    while xx + w <= x1:
        d.rectangle([xx * K, (y - h) * K, (xx + w) * K, y * K], fill=255)
        xx += w + gap
    stone_fill(m, 5)
    c.dark(m, m, 0)


def tower(x, w, ytop, yb, rh, seed, wins=3, roofed=True, broken=False, lean=0):
    body = R(x - w / 2, ytop, x + w / 2, yb)
    stone_fill(body, seed)
    masonry(body, x - w / 2, ytop, x + w / 2, yb, max(20, w * .5), 22, seed)
    # corner quoins
    for sx in (x - w / 2, x + w / 2 - 6):
        q = ML(); d = ImageDraw.Draw(q)
        yy = ytop
        while yy < yb:
            d.rectangle([sx * K, yy * K, (sx + 6) * K, (yy + 12) * K], fill=255)
            yy += 24
        c.fill(q, STONE2, edge=.4, blur=.3, amp=.2)
    c.fill(R(x - w / 2 - 6, ytop - 8, x + w / 2 + 6, ytop + 3), TRIM, edge=.5, amp=.2)
    corbels(x - w / 2 - 6, x + w / 2 + 4, ytop + 3)
    n = max(1, wins)
    for k in range(n):
        wy = ytop + 42 + k * ((yb - ytop - 110) / max(1, n))
        if wy < yb - 70:
            window(x, wy, min(22, w * .36), 38, lit=(rng.random() > .18))
    # arrow slit
    c.fill(R(x - 1.5, yb - 120, x + 1.5, yb - 96), DARK, edge=0, blur=.4)
    if broken:
        r = np.random.default_rng(int(x))
        pts = [(x - w / 2 - 2, ytop - 6)]
        for i in range(9):
            pts.append((x - w / 2 + w * i / 8, ytop - 8 - r.random() * 34))
        pts.append((x + w / 2 + 2, ytop - 6))
        m = PL(pts)
        stone_fill(m, seed)
        c.fill(PL([(x - 6, ytop - 30), (x + 8, ytop - 30), (x + 4, ytop - 4), (x - 5, ytop - 4)]), DARK, edge=0, blur=.6)
        return
    if roofed:
        shingles(x, w + 14, ytop - 8, ytop - 8 - rh, seed + 3)
        finial(x, ytop - 8 - rh)
        # dormer
        if rh > 100:
            dy = ytop - 8 - rh * .38
            c.fill(PL([(x - 11, dy + 18), (x + 11, dy + 18), (x + 11, dy), (x, dy - 14), (x - 11, dy)]), STONE2, seed=3, edge=.5)
            window(x, dy + 6, 11, 20)


def gargoyle(x, y, sgn):
    m = ML(); d = ImageDraw.Draw(m)
    pts = [(0, 0), (14 * sgn, -4), (20 * sgn, -12), (24 * sgn, -8), (20 * sgn, 0), (14 * sgn, 6), (0, 10)]
    d.polygon([((x + px) * K, (y + py) * K) for px, py in pts], fill=255)
    d.polygon([((x + 4 * sgn) * K, (y - 4) * K), ((x + 10 * sgn) * K, (y - 20) * K), ((x + 18 * sgn) * K, (y - 8) * K)], fill=255)
    c.fill(m, (66, 92, 92), edge=.5, blur=.4)
    dg(x + 22 * sgn, y - 8, 5, GLOW, .7, 'flick')


# ---------------------------------------------------------------- background
for x in range(-80, 1360, 170):
    h = 220 + (x * 37 % 180)
    c.fill(cone(x, 64, FL, FL - h, 1.2), (28, 64, 74), seed=2, edge=0)
    c.fill(R(x - 18, FL - h * .6, x + 18, FL), (28, 64, 74), seed=2, edge=0)
c.fog((12, 44, 58), .6)
# distant cliffs framing the scene
for sgn, x in ((-1, 0), (1, 1280)):
    pts = [(x, 0), (x + sgn * 150, 0), (x + sgn * 190, 160), (x + sgn * 120, 330), (x + sgn * 160, 480), (x + sgn * 80, FL), (x, FL)]
    c.fill(PL(pts), (18, 34, 38), seed=30, edge=.5, amp=.6)
c.fog((10, 36, 48), .25)
c.glow(CX * K, 300 * K, 460 * K, (40, 150, 150), .35)

A = c.a.copy()
# outer curtain wall + far towers
cw = R(-30, 500, 1310, FL)
stone_fill(cw, 41, (44, 68, 72), (66, 92, 92))
masonry(cw, -30, 500, 1310, FL, 54, 24, 42, cracks=8)
battlements(-30, 1310, 500, 16, 14, 10)
for xx in (80, 170, 1110, 1200):
    tower(xx, 62, 420, FL, 96, 50 + xx % 7, 2)
c.fog((10, 38, 50), .2)
# ---------------------------------------------------------------- wings
for sgn in (-1, 1):
    a, b = sorted((CX + sgn * 130, CX + sgn * 420))
    body = R(a, 470, b, FL)
    stone_fill(body, 3)
    masonry(body, a, 470, b, FL, 54, 24, 5 + sgn, cracks=5)
    c.fill(R(a - 5, 462, b + 5, 474), TRIM, edge=.5, amp=.2)
    corbels(a - 5, b + 5, 474)
    battlements(a - 4, b + 4, 462)
    # buttresses
    for xx in np.linspace(a + 20, b - 20, 4):
        c.fill(PL([(xx - 7, FL), (xx - 7, 500), (xx, 484), (xx + 7, 500), (xx + 7, FL)]), STONE2, seed=6, edge=.5)
    for xx in np.linspace(a + 42, b - 42, 3):
        window(xx, 540, 20, 40, lit=(rng.random() > .2))
        window(xx, 610, 20, 34, lit=(rng.random() > .3), k=.5)
    # flying buttress to tower
    fbm = ML(); d = ImageDraw.Draw(fbm)
    xt = CX + sgn * 170
    xa = CX + sgn * 250
    d.arc([min(xt, xa) * K, 360 * K, max(xt, xa) * K, 500 * K], 180, 360, fill=255, width=int(9 * K))
    c.fill(fbm, STONE2, seed=7, edge=.5)

# ---------------------------------------------------------------- towers
for sgn in (-1, 1):
    tower(CX + sgn * 400, 56, 440, FL, 90, 20, 2)
    tower(CX + sgn * 290, 74, 360, FL, 118, 22, 3, broken=(sgn == 1))
for sgn in (-1, 1):
    tower(CX + sgn * 170, 88, 300, FL, 140, 24, 4)

# ---------------------------------------------------------------- keep
lower = R(CX - 108, 360, CX + 108, FL)
stone_fill(lower, 7)
masonry(lower, CX - 108, 360, CX + 108, FL, 60, 24, 8, cracks=6)
upper = R(CX - 60, 180, CX + 60, 362)
stone_fill(upper, 9)
masonry(upper, CX - 60, 180, CX + 60, 362, 52, 22, 9, cracks=4)
c.fill(R(CX - 116, 352, CX + 116, 368), TRIM, edge=.5, amp=.2)
corbels(CX - 116, CX + 116, 368)
c.fill(R(CX - 68, 172, CX + 68, 188), TRIM, edge=.5, amp=.2)
corbels(CX - 68, CX + 68, 188)
for sgn in (-1, 1):
    tower(CX + sgn * 104, 46, 380, FL, 78, 30, 2)
# balcony under the great window
bal = R(CX - 44, 306, CX + 44, 312)
c.fill(bal, TRIM, edge=.5, amp=.2)
corbels(CX - 44, CX + 44, 312)
rl = ML(); d = ImageDraw.Draw(rl)
for xx in range(int(CX - 42), int(CX + 44), 8):
    d.line([(xx * K, 294 * K), (xx * K, 306 * K)], fill=255, width=2)
d.line([((CX - 44) * K, 294 * K), ((CX + 44) * K, 294 * K)], fill=255, width=3)
c.fill(rl, TRIM, edge=0, blur=.4)
# great rose window with tracery + clock marks
cy = 255
ring = ML(); ImageDraw.Draw(ring).ellipse([(CX - 44) * K, (cy - 44) * K, (CX + 44) * K, (cy + 44) * K], fill=255)
c.fill(ring, TRIM, edge=.55, amp=.2)
rg = ML(); ImageDraw.Draw(rg).ellipse([(CX - 36) * K, (cy - 36) * K, (CX + 36) * K, (cy + 36) * K], fill=255)
c.fill(rg, GLOW, edge=0, col2=(40, 160, 150))
tr = ML(); d = ImageDraw.Draw(tr)
for k in range(12):
    a = k * math.pi / 6
    d.line([(CX * K, cy * K), ((CX + 36 * math.cos(a)) * K, (cy + 36 * math.sin(a)) * K)], fill=255, width=3)
    d.arc([(CX + 24 * math.cos(a) - 8) * K, (cy + 24 * math.sin(a) - 8) * K, (CX + 24 * math.cos(a) + 8) * K, (cy + 24 * math.sin(a) + 8) * K], 0, 360, fill=255, width=2)
d.ellipse([(CX - 36) * K, (cy - 36) * K, (CX + 36) * K, (cy + 36) * K], outline=255, width=4)
d.ellipse([(CX - 8) * K, (cy - 8) * K, (CX + 8) * K, (cy + 8) * K], fill=255)
c.fill(tr, DARK, edge=0, blur=.4)
dg(CX, cy, 140, GLOW, .55, 'pulse')
for sgn in (-1, 1):
    window(CX + sgn * 34, 335, 20, 40)
# bell lantern + spire
c.fill(R(CX - 38, 128, CX + 38, 184), STONE, seed=11, edge=.45, col2=STONE2)
masonry(R(CX - 38, 128, CX + 38, 184), CX - 38, 128, CX + 38, 184, 30, 20, 12, cracks=1)
window(CX, 156, 24, 42)
for sgn in (-1, 1):
    shingles(CX + sgn * 58, 34, 186, 136, 40 + sgn)
    finial(CX + sgn * 58, 136, 22)
shingles(CX, 88, 132, 14, 12, 1.5)
c.fill(R(CX - 1.5, -22, CX + 1.5, 16), TRIM, edge=0, blur=.4)
dg(CX, -2, 46, PEARL, .9, 'pulse')
for sgn in (-1, 1):
    gargoyle(CX + sgn * 62, 350, sgn)
    gargoyle(CX + sgn * 126, 450, sgn)

# ---------------------------------------------------------------- gate
gx = CX
outer = AP(gx, FL, 124, FL - 86, FL - 176)
c.fill(outer, TRIM, seed=13, edge=.55, amp=.2)
vs = ML(); d = ImageDraw.Draw(vs)
for k in range(-6, 7):   # voussoirs
    a = math.radians(270 + k * 11)
    d.line([((gx + 50 * math.cos(a)) * K, (FL - 90 + 50 * math.sin(a) * 1.5) * K), ((gx + 62 * math.cos(a)) * K, (FL - 90 + 62 * math.sin(a) * 1.5) * K)], fill=255, width=2)
c.dark(vs, outer, .5)
gate = AP(gx, FL, 92, FL - 80, FL - 148)
c.fill(gate, (8, 36, 40), edge=0, col2=(18, 78, 76))                 # cổng đóng: bên trong tối, chỉ le lói ánh sáng
dg(gx, FL - 70, 150, GLOW, .3, 'pulse')
gm = np.asarray(gate)
OPEN = os.environ.get('GATE_OPEN') == '1'      # GATE_OPEN=1: cổng mở (không vẽ song sắt vào lâu đài), song sắt xuất riêng thành gate_bars.png để game kéo lên
if not OPEN:
    doors = ML(); d = ImageDraw.Draw(doors)                                  # hai cánh cửa: khe giữa và đai sắt ngang
    d.line([(gx * K, (FL - 150) * K), (gx * K, FL * K)], fill=255, width=int(2 * K))
    for yy in (FL - 118, FL - 78, FL - 38):
        d.line([((gx - 46) * K, yy * K), ((gx + 46) * K, yy * K)], fill=255, width=int(1.6 * K))
    c.fill(Image.fromarray(np.minimum(np.asarray(doors), gm)), (20, 30, 32), edge=0, blur=.4)
    lit = ML(); ImageDraw.Draw(lit).line([(gx * K, (FL - 140) * K), (gx * K, (FL - 4) * K)], fill=255, width=int(1.2 * K))
    c.add(Image.fromarray(np.minimum(np.asarray(lit), gm)), (90, 230, 210), .9, 2)           # khe sáng giữa hai cánh
bars = ML(); d = ImageDraw.Draw(bars)                                    # song sắt hạ kín tới sàn, cắt gọn trong vòm
for xx in range(int(gx - 40), int(gx + 44), 9):
    d.line([(xx * K, (FL - 150) * K), (xx * K, (FL - 2) * K)], fill=255, width=int(2.2 * K))
    d.polygon([(xx * K, (FL - 2) * K), ((xx - 3.5) * K, (FL - 14) * K), ((xx + 3.5) * K, (FL - 14) * K)], fill=255)
for yy in (FL - 104, FL - 62, FL - 22):
    d.line([((gx - 46) * K, yy * K), ((gx + 46) * K, yy * K)], fill=255, width=int(2 * K))
bars_a = np.minimum(np.asarray(bars), gm)
if not OPEN:
    c.fill(Image.fromarray(bars_a), (12, 20, 22), edge=0, blur=.4)
else:
    ys, xs = np.nonzero(np.asarray(gm) > 8); GB = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    ba = bars_a[GB[1]:GB[3], GB[0]:GB[2]].astype(np.float32)
    ov = np.zeros(ba.shape + (4,), np.uint8); ov[..., :3] = (14, 22, 26)
    edge = np.clip(ba - np.roll(ba, 3, axis=1), 0, 255)                     # viền sáng mảnh ở mép trái từng song sắt: sắt đen có ánh kim
    ov[..., :3] = np.clip(ov[..., :3] + (edge[..., None] / 255.0 * np.array([60, 84, 88])), 0, 255).astype(np.uint8)
    ov[..., 3] = np.clip(ba*1.0, 0, 255).astype(np.uint8)
    Image.fromarray(ov, 'RGBA').save(os.path.join(OUT, 'gate_bars.png'))
    mk = np.zeros(ba.shape + (4,), np.uint8); mk[..., :3] = 255; mk[..., 3] = np.asarray(gm)[GB[1]:GB[3], GB[0]:GB[2]]
    Image.fromarray(mk, 'RGBA').save(os.path.join(OUT, 'gate_mask.png'))
c.fill(R(gx - 3, FL - 190, gx + 3, FL - 176), (130, 240, 220), edge=0)   # trident glyph
c.add(R(gx - 3, FL - 190, gx + 3, FL - 176), (80, 220, 200), .7, 6)
# steps with side walls
for i in range(5):
    w = 120 + i * 24
    c.fill(R(gx - w, FL - 8 + i * 11, gx + w, FL + 3 + i * 11), STONE2, seed=14 + i, edge=.5, amp=.2)
for sgn in (-1, 1):
    c.fill(PL([(gx + sgn * 124, FL - 10), (gx + sgn * 150, FL - 10), (gx + sgn * 236, FL + 50), (gx + sgn * 150, FL + 50)]), STONE, seed=17, edge=.5)
    # statues + lantern posts
    xs = gx + sgn * 170
    xl = gx + sgn * 118
    c.fill(R(xl - 2, FL - 96, xl + 2, FL - 6), (34, 48, 52), edge=.2)
    c.fill(PL([(xl - 10, FL - 96), (xl + 10, FL - 96), (xl + 7, FL - 76), (xl - 7, FL - 76)]), (40, 56, 60), edge=.3)
    dg(xl, FL - 86, 80, GLOW, .9, 'flick')
    c.glow(xl * K, (FL - 86) * K, 12 * K, (230, 255, 250), .9)

# hanging chains with lanterns on the facade
for xx in (CX - 215, CX + 215, CX - 350, CX + 350):
    ch = ML(); d = ImageDraw.Draw(ch)
    for y in range(470, 540, 8):
        d.ellipse([(xx - 3) * K, y * K, (xx + 3) * K, (y + 9) * K], outline=255, width=2)
    c.fill(ch, (90, 110, 108), edge=0, blur=.4)
    c.fill(PL([(xx - 8, 540), (xx + 8, 540), (xx + 5, 556), (xx - 5, 556)]), (40, 56, 60), edge=.3)
    dg(xx, 548, 60, GLOW, .7, 'flick')
    c.glow(xx * K, 548 * K, 9 * K, (230, 255, 250), .8)


# ---------------------------------------------------------------- xuất
diff = np.abs(c.a - A).sum(2)
mask = (diff > 30).astype('u1') * 255
m = Image.fromarray(mask).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.5))
rgba = Image.fromarray(np.clip(c.a, 0, 255).astype('u1')).convert('RGBA')
rgba.putalpha(m)
bb = rgba.getbbox()
rgba.crop(bb).save(os.path.join(OUT, 'castle.png'))
w, h = bb[2] - bb[0], bb[3] - bb[1]
ppu = CK * 1280 / 90.0 * 1.0   # dùng cùng tỉ lệ với bản xem thử: tường thành ngoài rộng khoảng 90 đơn vị
meta = dict(k=CK, size=[w, h], gate=[(CX * CK - bb[0]) / w, 1 - (FL * CK - bb[1]) / h],
            glows=[dict(x=round(x - bb[0]), y=round(y - bb[1]), r=round(r), k=round(k, 3), kind=kind, ph=round(ph, 3)) for (x, y, r, col, k, kind, ph) in DYN if bb[0] <= x <= bb[2] and bb[1] <= y <= bb[3]])
json.dump(meta, open(os.path.join(OUT, 'castle.json'), 'w'))
if os.environ.get('GATE_OPEN') == '1': meta['bars'] = [int(GB[0] - bb[0]), int(GB[1] - bb[1]), int(GB[2] - GB[0]), int(GB[3] - GB[1])]; json.dump(meta, open(os.path.join(OUT, 'castle.json'), 'w'))
print('castle', w, h, len(meta['glows']))
