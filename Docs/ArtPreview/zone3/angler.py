"""Bóng cá lồng đèn (hậu cảnh Khu 3): chuỗi khung bơi lặp đúng một nhịp quẫy đuôi.
Chạy: python angler.py <thư mục Art/Levels/Zone3>. Xuất angler_00..15.png (bóng đen, alpha) và angler.json (vị trí bóng đèn từng khung)."""
import json, os, sys
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SC = 1.25
LW, LH, OFF = 1500, 1100, 150
NBEAT = 1
CEN = (480 * SC, 330 * SC)


def catmull(pts, n=10, closed=True):
    out = []
    m = len(pts)
    rng_ = range(m) if closed else range(m - 1)
    for i in rng_:
        p0 = pts[(i - 1) % m] if closed or i > 0 else pts[i]
        p1 = pts[i]
        p2 = pts[(i + 1) % m]
        p3 = pts[(i + 2) % m] if closed or i + 2 < m else pts[(i + 1) % m]
        for j in range(n):
            t = j / n
            t2, t3 = t * t, t * t * t
            out.append((.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3),
                        .5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3)))
    return out


def rot(pts, pv, ang):
    ca, sa = math.cos(ang), math.sin(ang)
    return [(pv[0] + (x - pv[0]) * ca - (y - pv[1]) * sa, pv[1] + (x - pv[0]) * sa + (y - pv[1]) * ca) for x, y in pts]


def fan(pv, a0, a1, R, n, ripple=0.0, notch=.1, base=14):
    """Smooth ray-fin: rounded outer edge with soft scallops (photo coords, angles in degrees, y down)."""
    am = (a0 + a1) / 2
    perp = (-math.sin(math.radians(am)), math.cos(math.radians(am)))
    pts = [(pv[0] - perp[0] * base, pv[1] - perp[1] * base)]
    M = 6 * n
    for k in range(M + 1):
        u = k / M
        a = math.radians(a0 + (a1 - a0) * u)
        rr = R * (1 - .12 * (2 * u - 1) ** 2 - .5 * (2 * u - 1) ** 8) * (1 - notch * (1 - abs(math.cos(math.pi * n * u))) ** 1.0) * (1 + ripple * math.sin(k * .5))
        pts.append((pv[0] + rr * math.cos(a), pv[1] + rr * math.sin(a)))
    pts.append((pv[0] + perp[0] * base, pv[1] + perp[1] * base))
    return catmull(pts, 3, True)


# ---- body outline in photo coordinates (960x673 reference), head to the right
BODY = [(300, 304), (360, 288), (425, 262), (500, 232), (590, 212), (670, 204), (735, 214), (782, 240), (815, 278), (850, 306), (876, 326),
        (860, 340), (800, 348), (770, 352), (790, 376), (850, 386), (900, 388), (922, 408), (900, 446), (846, 488), (770, 545), (680, 585),
        (590, 590), (505, 565), (440, 515), (405, 462), (385, 430), (340, 424), (300, 416)]
BODY_D = catmull(BODY, 8, True)
JAW_TIP = [(770, 352), (790, 376), (850, 386), (900, 388), (922, 408), (900, 446), (846, 492), (780, 504)]
CORNER = (770, 352)
MOUTH_WEDGE = [(790, 352), (868, 346), (975, 352), (975, 430), (800, 430)]
UTEETH = [[(x, 338), (x + 8, 340), (x + 3, 372)] for x in range(796, 862, 12)]
LTEETH = [[(x, 376 + (x - 800) * .11), (x + 10, 376 + (x - 800) * .11), (x + 4, 340 + (x - 800) * .11)] for x in range(800, 912, 13)]
SPINES = [[(596, 214), (606, 168), (624, 214)], [(566, 224), (572, 192), (592, 228)], [(505, 236), (508, 206), (528, 240)]]


def bez(p0, c_, p1, t_):
    return ((1 - t_) ** 2 * p0[0] + 2 * (1 - t_) * t_ * c_[0] + t_ * t_ * p1[0], (1 - t_) ** 2 * p0[1] + 2 * (1 - t_) * t_ * c_[1] + t_ * t_ * p1[1])


def angler_mask(t):
    wph = 2 * math.pi * NBEAT * t
    AMP = 62.0

    def warp(p):
        x, y = p
        xn = min(1.0, max(0.0, (905 - x) / 860))
        dy = AMP * xn ** 2.1 * math.sin(wph - 4.4 * xn) + 7 * math.sin(wph - .4)
        return ((x * 1.0) * SC + OFF, (y + dy) * SC + OFF)

    def poly_(d, pts, fill=255):
        d.polygon([warp(p) for p in pts], fill=fill)

    m = Image.new('L', (LW, LH), 0)
    d = ImageDraw.Draw(m)
    poly_(d, BODY_D)
    # tail fan: ray fin, flutters behind the stroke, edge ripples
    tail = fan((330, 360), 128, 232, 262, 13, .03 * math.sin(wph * 2), .06, 22)
    tail = rot(tail, (330, 360), .30 * math.sin(wph - 1.9))
    poly_(d, tail)
    # small dorsal and anal fins by the tail stalk
    dors = rot(fan((345, 296), 200, 290, 88, 7, .03 * math.sin(wph * 2 + 1), .08), (345, 296), .22 * math.sin(wph - 1.2))
    poly_(d, dors)
    anal = rot(fan((345, 420), 70, 160, 80, 7, .03 * math.sin(wph * 2 + 2), .08), (345, 420), .22 * math.sin(wph - 1.6))
    poly_(d, anal)
    # pectoral fan flaps
    pect = rot(fan((470, 410), 140, 250, 138, 11, .04 * math.sin(wph * 2 + .6), .08), (470, 410), .38 * math.sin(wph * 2 + .4))
    poly_(d, pect)
    for sp in SPINES:
        poly_(d, catmull(sp, 6, True))
    # open mouth: carve, then redraw the lower jaw rotated about the mouth corner
    poly_(d, MOUTH_WEDGE, 0)
    jaw = .09 + .08 * math.sin(wph * .8 + 2.0)
    poly_(d, rot(catmull(JAW_TIP + [(780, 500)], 6, True), CORNER, jaw))
    for tt in LTEETH:
        poly_(d, rot(tt, CORNER, jaw))
    for tt in UTEETH:
        poly_(d, tt)
    # lure stalk follows the body with lag; bulb swings like a pendulum
    p0 = warp((722, 214))
    sh = p0[1] - 214 * SC - OFF
    c1 = (790 * SC + OFF + 26 * math.sin(wph - 1.3), 120 * SC + OFF + sh + 18 * math.sin(wph - 1.8))
    pe = (858 * SC + OFF + 40 * math.sin(wph - 2.1), 70 * SC + OFF + sh + 24 * math.sin(wph - 2.5))
    pts = [bez(p0, c1, pe, i / 34) for i in range(35)]
    for i in range(34):
        d.line([pts[i], pts[i + 1]], fill=255, width=max(3, int(15 * (1 - i / 34)) + 3))
    ang = .5 * math.sin(wph - 2.8)
    E = (pe[0] + 18 * math.sin(ang), pe[1] + 6 * math.cos(ang) - 6)
    d.ellipse([E[0] - 16, E[1] - 20, E[0] + 16, E[1] + 20], fill=255)
    m = m.filter(ImageFilter.GaussianBlur(2.2))
    return np.asarray(m, 'f4') / 255., E


OUT = sys.argv[1]
FRAMES, SCALE, PPU = 16, .5, 25
masks, lures = [], []
for i in range(FRAMES):
    a, E = angler_mask(i / FRAMES)
    masks.append(a); lures.append(E)
union = None
for a in masks:
    bb = Image.fromarray((a * 255).astype(np.uint8)).point(lambda v: 255 if v > 8 else 0).getbbox()
    union = bb if union is None else (min(union[0], bb[0]), min(union[1], bb[1]), max(union[2], bb[2]), max(union[3], bb[3]))
x0, y0, x1, y1 = union[0] - 6, union[1] - 6, union[2] + 6, union[3] + 6
w, h = int((x1 - x0) * SCALE), int((y1 - y0) * SCALE)
meta = dict(ppu=PPU, size=[w, h], lure=[])
for i, (a, E) in enumerate(zip(masks, lures)):
    al = Image.fromarray((a * 255).astype(np.uint8)).crop((x0, y0, x1, y1)).resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.0))
    im = Image.new('RGBA', (w, h), (1, 6, 9, 0)); im.putalpha(al)
    im.save(os.path.join(OUT, 'angler_%02d.png' % i))
    ex, ey = (E[0] - x0) * SCALE, (E[1] - y0) * SCALE
    meta['lure'].append(dict(x=round((ex - w / 2) / PPU, 3), y=round((h / 2 - ey) / PPU, 3)))     # {x,y}: JsonUtility đọc được Vector2
json.dump(meta, open(os.path.join(OUT, 'angler.json'), 'w'))
print('angler', w, h, 'unit', round(w / PPU, 1), 'x', round(h / PPU, 1))
