"""Ảnh rương của Khu 1 (đắm tàu) và Khu 2 (đền thờ), mỗi rương đóng / mở.
Chạy: python gen_chests.py [thư mục xuất]"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

W, H, S = 1024, 896, 2
rng = np.random.default_rng(5)


def blank():
    return Image.new("RGBA", (W, H), (0, 0, 0, 0))


def mask_of(draw):
    m = Image.new("L", (W * S, H * S), 0)
    draw(ImageDraw.Draw(m))
    return m.resize((W, H), Image.LANCZOS)


def P(pts):
    return [(x * S, y * S) for x, y in pts]


def poly(pts):
    return mask_of(lambda d: d.polygon(P(pts), fill=255))


def ell(cx, cy, rx, ry):
    return mask_of(lambda d: d.ellipse(((cx - rx) * S, (cy - ry) * S, (cx + rx) * S, (cy + ry) * S), fill=255))


def box(x0, y0, x1, y1, r=8):
    return mask_of(lambda d: d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), radius=r * S, fill=255))


def line(pts, w):
    def draw(d):
        d.line(P(pts), fill=255, width=int(w * S), joint="curve")
        for x, y in (pts[0], pts[-1]):
            d.ellipse(((x - w / 2) * S, (y - w / 2) * S, (x + w / 2) * S, (y + w / 2) * S), fill=255)
    return mask_of(draw)


def noise(scale, stretch=1):
    gw, gh = W // (scale * stretch) + 3, H // scale + 3
    im = Image.fromarray((rng.random((gh, gw)) * 255).astype(np.uint8))
    return np.asarray(im.resize((W, H), Image.BICUBIC), np.float32) / 255


def part(img, mask, color, bevel=10, grain=0.12, scale=6, stretch=1, outline=4, light=1.0, patch=None):
    """To khoi mot manh: vat canh sang tren-trai, toi duoi-phai, them san va vien dam."""
    m = np.asarray(mask, np.float32) / 255
    if outline:
        edge = mask.filter(ImageFilter.MaxFilter(outline * 2 + 1))
        o = Image.new("RGBA", (W, H), (10, 16, 22, 255))
        o.putalpha(edge)
        img.alpha_composite(o)
    hm = np.asarray(mask.filter(ImageFilter.GaussianBlur(bevel)), np.float32) / 255 * m
    gy, gx = np.gradient(hm)
    shade = (gx + gy) * bevel * 1.5
    yy = np.arange(H, dtype=np.float32)[:, None]
    box_ = mask.getbbox() or (0, 0, W, H)
    fall = 1.12 - 0.3 * np.clip((yy - box_[1]) / max(1, box_[3] - box_[1]), 0, 1)
    k = np.clip(1 + shade * 0.75 * light, 0.35, 1.75) * fall * (1 + (noise(scale, stretch) - 0.5) * 2 * grain)
    rgb = np.array(color, np.float32)[None, None, :] * np.ones((H, W, 1), np.float32)
    if patch:
        col, amount, size = patch
        n = noise(size) * 0.7 + noise(max(2, size // 3)) * 0.3
        a = np.clip((n - (1 - amount)) * 6, 0, 1)[..., None]
        rgb = rgb * (1 - a) + np.array(col, np.float32) * a
    rgb = np.clip(rgb * k[..., None], 0, 255)
    layer = Image.fromarray(rgb.astype(np.uint8), "RGB").convert("RGBA")
    layer.putalpha(mask)
    img.alpha_composite(layer)


def flat(img, mask, color, alpha=1.0, blur=0):
    if blur:
        mask = mask.filter(ImageFilter.GaussianBlur(blur))
    layer = Image.new("RGBA", (W, H), color + (0,))
    layer.putalpha(mask.point(lambda v: int(v * alpha)))
    img.alpha_composite(layer)


def rivet(img, x, y, r, color):
    part(img, ell(x, y, r, r), color, bevel=3, grain=0.08, outline=2, light=2.2)


# ---------------------------------------------------------------- sinh vat bien
def barnacles(img, cx, cy, n, spread, seed, size=(9, 22)):
    r = random.Random(seed)
    for _ in range(n):
        x, y, s = cx + r.gauss(0, spread), cy + r.gauss(0, spread * 0.45), r.uniform(*size)
        part(img, poly([(x - s, y + s * 0.5), (x - s * 0.55, y - s * 0.5), (x + s * 0.5, y - s * 0.6), (x + s, y + s * 0.45), (x, y + s * 0.75)]),
             (176, 186, 168), bevel=4, grain=0.2, scale=3, outline=2, light=1.6)
        flat(img, ell(x, y - s * 0.3, s * 0.34, s * 0.22), (30, 42, 40))


def starfish(img, x, y, r, color, turn=0.0):
    pts = []
    for k in range(10):
        a = turn - math.pi / 2 + k * math.pi / 5
        d = r if k % 2 == 0 else r * 0.42
        pts.append((x + d * math.cos(a), y + d * math.sin(a) * 0.82))
    part(img, poly(pts).filter(ImageFilter.GaussianBlur(2)).point(lambda v: 255 if v > 110 else 0), color, bevel=8, grain=0.2, scale=3, outline=3)
    for k in range(5):
        a = turn - math.pi / 2 + k * 2 * math.pi / 5
        for t in (0.15, 0.4, 0.62):
            flat(img, ell(x + r * t * math.cos(a), y + r * t * math.sin(a) * 0.82, 4, 4), (255, 214, 170), 0.85)


def weed(img, x, y, length, seed, color=(58, 140, 92), way=-1, width=16):
    r = random.Random(seed)
    phase = r.uniform(0, 6)
    pts = [(x + math.sin(k / 2.2 + phase) * 18 * (k / 14), y + way * length * k / 14) for k in range(15)]
    part(img, line(pts, width * 0.55), color, bevel=3, grain=0.15, outline=2)
    for k in range(2, 14, 2):
        px, py = pts[k]
        side = 1 if k % 4 == 0 else -1
        leaf = poly([(px, py), (px + side * width * 1.1, py + way * 4 - 14), (px + side * width * 2.2, py + way * 16),
                     (px + side * width, py + 8)])
        part(img, leaf, color, bevel=4, grain=0.15, outline=2)


def moss(img, within, y0, y1, amount=0.45, color=(84, 138, 78)):
    yy = np.arange(H, dtype=np.float32)[:, None]
    n = noise(14) * 0.6 + noise(4) * 0.4
    a = np.clip((n - (1 - amount)) * 7, 0, 1) * np.clip(1 - (yy - y0) / (y1 - y0), 0, 1) * (np.asarray(within, np.float32) / 255)
    m = Image.fromarray((a * 255).astype(np.uint8), "L")
    part(img, m, color, bevel=3, grain=0.35, scale=2, outline=0)


def coral(img, x, y, size, color, seed, lean=0.0):
    r = random.Random(seed)

    def branch(px, py, ang, length, width, depth):
        qx, qy = px + math.cos(ang) * length, py + math.sin(ang) * length
        part(img, line([(px, py), (qx, qy)], width), color, bevel=4, grain=0.18, scale=3, outline=3)
        if depth:
            for side in (-1, 1):
                branch(qx, qy, ang + side * r.uniform(0.3, 0.7), length * r.uniform(0.68, 0.82), width * 0.74, depth - 1)
        else:
            flat(img, ell(qx, qy, width * 0.4, width * 0.4), tuple(min(255, c + 70) for c in color))

    branch(x, y, -math.pi / 2 + lean, size, size * 0.3, 3)


def sand(img, seed, color=(122, 120, 96)):
    r = random.Random(seed)
    pts = [(x, 800 + 14 * math.sin(x / 70 + seed) - 34 * math.exp(-((x - 512) / 330) ** 2) + r.uniform(-4, 4)) for x in range(80, 945, 24)]
    part(img, poly(pts + [(944, 850), (512, 872), (80, 850)]), color, bevel=14, grain=0.3, scale=3, outline=3)
    for _ in range(46):
        x, s = r.uniform(100, 924), r.uniform(4, 13)
        part(img, ell(x, r.uniform(800, 848), s * 1.5, s), r.choice(((96, 98, 92), (140, 134, 112), (78, 88, 90))), bevel=3, outline=2)


def glow(img, x, y, rx, ry, color, strength):
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    a = np.exp(-(((xx - x) / rx) ** 2 + ((yy - y) / ry) ** 2) * 2.0) * strength
    layer = Image.new("RGBA", (W, H), color + (0,))
    layer.putalpha(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "L"))
    img.alpha_composite(layer)


def sparkle(img, x, y, s):
    flat(img, poly([(x, y - s), (x + s * 0.18, y - s * 0.18), (x + s, y), (x + s * 0.18, y + s * 0.18), (x, y + s),
                    (x - s * 0.18, y + s * 0.18), (x - s, y), (x - s * 0.18, y - s * 0.18)]), (255, 255, 240))


# ================================================================ 1: RUONG DAM TAU
WOOD, IRON, GOLD = (122, 82, 52), (96, 92, 90), (222, 176, 72)


def wreck(opened):
    img = blank()
    if opened:
        # nap bat ra sau
        lid = poly([(214, 470), (196, 330), (214, 258), (290, 214), (734, 214), (810, 258), (828, 330), (810, 470)])
        part(img, lid, (96, 62, 40), bevel=16, grain=0.3, scale=4, stretch=9)
        inner = poly([(246, 458), (232, 342), (252, 288), (308, 256), (716, 256), (772, 288), (792, 342), (778, 458)])
        part(img, inner, (58, 36, 26), bevel=8, grain=0.3, scale=4, stretch=9, outline=5, light=-1.2)
        for x in (330, 694):
            part(img, box(x - 20, 218, x + 20, 462, 6), IRON, bevel=6, grain=0.2, patch=((150, 82, 46), 0.45, 24))
        part(img, box(198, 456, 826, 512, 10), (30, 18, 14), bevel=4, outline=4)
        glow(img, 512, 440, 330, 190, (255, 214, 110), 150)
        r = random.Random(9)
        for i in range(230):  # dong xu
            x = 512 + r.uniform(-286, 286)
            top = 488 - 92 * math.cos((x - 512) / 300 * 1.45)
            y = r.uniform(top, 500)
            part(img, ell(x, y, r.uniform(17, 24), r.uniform(9, 13)), r.choice((GOLD, (240, 198, 90), (196, 148, 56))), bevel=3, grain=0.1, outline=2, light=2.0)
        for x, y, col in ((402, 440, (226, 70, 92)), (606, 428, (70, 200, 224))):
            part(img, poly([(x - 28, y), (x - 14, y - 26), (x + 14, y - 26), (x + 28, y), (x, y + 30)]), col, bevel=6, outline=3, light=2.4)
        for k in range(9):  # chuoi ngoc
            part(img, ell(448 + k * 17, 398 + 34 * math.sin(k / 8 * math.pi) + (k - 4) * 2, 10, 10), (236, 232, 226), bevel=4, outline=2, light=2.2)
    body_y = 492
    body = poly([(206, body_y), (818, body_y), (802, 790), (222, 790)])
    for k in range(4):
        y0, y1 = body_y + k * 74.5, body_y + (k + 1) * 74.5
        x0, x1 = 206 + 16 * k / 4, 818 - 16 * k / 4
        part(img, poly([(x0, y0), (x1, y0), (x1 - 4, y1), (x0 + 4, y1)]), (WOOD[0] - k * 7, WOOD[1] - k * 5, WOOD[2] - k * 3), bevel=7, grain=0.34, scale=4, stretch=10)
    if not opened:
        lid = poly([(196, 492), (200, 392), (236, 316), (320, 268), (512, 248), (704, 268), (788, 316), (824, 392), (828, 492)])
        part(img, lid, WOOD, bevel=26, grain=0.34, scale=4, stretch=10)
        for y in (318, 376, 436):
            flat(img, ImageChops.multiply(line([(196, y + 14), (340, y - 4), (512, y - 12), (684, y - 4), (828, y + 14)], 6), lid), (40, 24, 16), 0.9)
    # dai sat
    for x in (292, 732):
        part(img, box(x - 26, body_y, x + 26, 790, 6), IRON, bevel=7, grain=0.25, patch=((156, 84, 46), 0.45, 22))
        if not opened:
            part(img, poly([(x - 26, 492), (x - 26, 320), (x - 8, 280), (x + 24, 270), (x + 26, 300), (x + 26, 492)]), IRON, bevel=7, grain=0.25, patch=((156, 84, 46), 0.45, 22))
            for y in (322, 392, 452):
                rivet(img, x, y, 9, (178, 160, 130))
        for y in (540, 612, 684, 750):
            rivet(img, x, y, 9, (178, 160, 130))
    part(img, box(190, body_y - 18, 834, body_y + 22, 10), IRON, bevel=7, grain=0.25, patch=((156, 84, 46), 0.4, 26))
    part(img, box(204, 766, 820, 798, 8), IRON, bevel=7, grain=0.25, patch=((156, 84, 46), 0.55, 22))
    for x in range(232, 820, 70):
        rivet(img, x, body_y + 2, 8, (188, 170, 136))
    for x, sx in ((206, 1), (818, -1)):  # bit goc
        part(img, poly([(x, 500), (x + 62 * sx, 500), (x + 22 * sx, 530), (x + 8 * sx, 582)]), GOLD, bevel=5, patch=((96, 150, 128), 0.35, 16))
    if not opened:  # o khoa
        part(img, poly([(462, 470), (562, 470), (566, 560), (512, 600), (458, 560)]), (196, 154, 70), bevel=10, patch=((104, 150, 128), 0.4, 18))
        part(img, ell(512, 522, 17, 17), (20, 16, 14), bevel=3, outline=3)
        part(img, poly([(503, 528), (521, 528), (528, 568), (496, 568)]), (20, 16, 14), bevel=2, outline=0)
    top = ImageChops.lighter(body, poly([(196, 492), (236, 316), (512, 248), (788, 316), (828, 492)])) if not opened else body
    moss(img, top, 250 if not opened else 490, 470 if not opened else 620, 0.42)
    sand(img, 2)
    barnacles(img, 258, 742, 16, 34, 1)
    barnacles(img, 778, 690, 11, 24, 2)
    if not opened:
        barnacles(img, 672, 300, 9, 24, 3, (8, 17))
    weed(img, 166, 812, 330, 1, way=-1, width=18)
    weed(img, 866, 820, 260, 2, (70, 156, 100), way=-1)
    weed(img, 126, 826, 190, 3, (96, 150, 70), way=-1, width=13)
    weed(img, 250, 492 if opened else 330, 190, 4, (64, 126, 80), way=1, width=12)
    starfish(img, 664, 806, 62, (232, 110, 66), 0.3)
    if opened:
        for x, y, s in ((330, 330, 20), (690, 372, 15), (566, 300, 12), (470, 468, 16)):
            sparkle(img, x, y, s)
    return img


# ================================================================ 2: RUONG DEN THO
BRONZE, STONE, VERD = (168, 118, 62), (104, 122, 118), (74, 168, 142)


def meander(img, x0, x1, y, h, color):
    x = x0
    while x + h * 1.6 <= x1:
        pts = [(x, y + h), (x, y), (x + h * 1.2, y), (x + h * 1.2, y + h * 0.7), (x + h * 0.45, y + h * 0.7), (x + h * 0.45, y + h * 0.35),
               (x + h * 0.8, y + h * 0.35)]
        flat(img, line(pts, 5), color)
        flat(img, line([(x, y + h), (x + h * 1.6, y + h)], 5), color)
        x += h * 1.6


def temple(opened):
    img = blank()
    if opened:
        glow(img, 512, 370, 210, 360, (110, 245, 230), 150)
        lid = poly([(226, 400), (240, 222), (330, 150), (512, 110), (694, 150), (784, 222), (798, 400)])
        part(img, lid, BRONZE, bevel=18, grain=0.2, patch=(VERD, 0.45, 40))
        inner = poly([(262, 386), (272, 240), (346, 182), (512, 148), (678, 182), (752, 240), (762, 386)])
        part(img, inner, (44, 70, 74), bevel=8, grain=0.25, outline=5, light=-1.2)
        for k in range(7):  # tia vo so trong nap
            a = math.radians(200 + k * 23.3)
            flat(img, line([(512, 372), (512 + 200 * math.cos(a), 372 + 200 * math.sin(a))], 8), (120, 190, 180), 0.6)
        part(img, box(212, 392, 812, 470, 12), (16, 40, 44), bevel=4)
        glow(img, 512, 420, 320, 120, (120, 250, 236), 235)
        r = random.Random(4)
        for i in range(60):
            x = 512 + r.uniform(-270, 270)
            part(img, ell(x, r.uniform(428, 462), r.uniform(12, 20), r.uniform(8, 13)), r.choice((GOLD, (240, 206, 110))), bevel=3, outline=2, light=2)
        for x, h, col in ((420, 96, (120, 240, 255)), (512, 150, (170, 255, 230)), (600, 80, (150, 200, 255)), (468, 66, (190, 255, 250))):
            part(img, poly([(x - 24, 450), (x - 18, 450 - h * 0.7), (x, 450 - h), (x + 20, 450 - h * 0.68), (x + 24, 450)]), col, bevel=7, grain=0.1, outline=3, light=2.4)
    for x in (232, 750):  # chan de
        part(img, poly([(x - 14, 752), (x + 56, 752), (x + 66, 806), (x - 28, 806)]), BRONZE, bevel=8, patch=(VERD, 0.5, 20))
    body = poly([(196, 458), (828, 458), (806, 764), (218, 764)])
    part(img, body, STONE, bevel=20, grain=0.26, scale=4, patch=((76, 104, 96), 0.4, 34))
    part(img, poly([(252, 540), (772, 540), (758, 708), (266, 708)]), (84, 104, 102), bevel=9, grain=0.25, outline=3, light=-1.0)
    for x0, x1 in ((270, 424), (602, 756)):
        meander(img, x0, x1, 600, 44, (168, 196, 176))
    part(img, box(182, 438, 842, 500, 10), BRONZE, bevel=10, grain=0.2, patch=(VERD, 0.4, 30))
    part(img, box(204, 730, 820, 772, 8), BRONZE, bevel=8, grain=0.2, patch=(VERD, 0.5, 26))
    for x in range(232, 820, 58):
        rivet(img, x, 468, 10, (214, 172, 96))
    for x in (222, 798):
        part(img, box(x - 24, 500, x + 24, 730, 6), BRONZE, bevel=9, patch=(VERD, 0.5, 24))
        for y in (536, 614, 694):
            rivet(img, x, y, 10, (214, 172, 96))
    if not opened:
        lid = poly([(190, 446), (214, 356), (300, 292), (512, 256), (724, 292), (810, 356), (834, 446)])
        part(img, lid, BRONZE, bevel=28, grain=0.2, patch=(VERD, 0.45, 44))
        for k in range(-3, 4):  # gan vo so
            top = (512 + k * 74, 280 + abs(k) * 20)
            part(img, line([(512 + k * 96, 440), ((512 + k * 96 + top[0]) / 2 + k * 6, 360), top], 16), (188, 140, 76), bevel=4, outline=2, patch=(VERD, 0.35, 20))
    # huy hieu dinh ba
    cy = 505 if not opened else 560
    part(img, ell(512, cy, 92, 92), (196, 150, 74), bevel=14, patch=(VERD, 0.3, 26))
    part(img, ell(512, cy, 66, 66), (60, 92, 90), bevel=7, outline=3, light=-1.0)
    for pts in ([(512, cy + 52), (512, cy - 52)], [(478, cy - 40), (478, cy - 8), (512, cy + 6), (546, cy - 8), (546, cy - 40)]):
        part(img, line(pts, 12), (232, 196, 110), bevel=3, outline=2)
    for x, y in ((478, cy - 40), (512, cy - 52), (546, cy - 40)):
        part(img, poly([(x - 12, y + 4), (x, y - 22), (x + 12, y + 4)]), (232, 196, 110), bevel=3, outline=2)
    glow(img, 512, cy + 16, 60, 60, (110, 255, 236), 190)
    part(img, ell(512, cy + 16, 17, 21), (120, 250, 232), bevel=6, outline=3, light=2.4)
    sand(img, 5, (108, 118, 100))
    coral(img, 172, 806, 112, (210, 82, 86), 2, -0.12)
    coral(img, 868, 812, 92, (226, 132, 70), 5, 0.14)
    coral(img, 786, 456 if not opened else 500, 48, (170, 90, 170), 7, 0.4)
    moss(img, body, 458, 600, 0.36)
    barnacles(img, 292, 752, 9, 24, 6)
    barnacles(img, 700, 748, 7, 20, 8)
    weed(img, 222, 446 if not opened else 500, 170, 6, (60, 132, 96), way=1, width=12)
    starfish(img, 330, 812, 46, (236, 160, 70), -0.4)
    if opened:
        for x, y, s in ((372, 318, 18), (648, 268, 22), (560, 190, 13), (330, 408, 12)):
            sparkle(img, x, y, s)
    return img


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../../Assets/_Project/Art/Interactables/Chests")
    os.makedirs(out, exist_ok=True)
    for name, make in (("wreck", wreck), ("temple", temple)):
        for state, opened in (("closed", False), ("open", True)):
            globals()["rng"] = np.random.default_rng(5)  # hai trạng thái cùng một lớp sần
            random.seed(5)
            make(opened).resize((W // 2, H // 2), Image.LANCZOS).save(os.path.join(out, "chest_%s_%s.png" % (name, state)))
    print("ok")
