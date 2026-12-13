"""Icon vật phẩm, rương và khung ô túi đồ (B2 – MEC-02, UI-BASE-01). Nét trơn cel shading như gen_tiles.py.

Chạy:  python gen_items.py [thư mục gốc dự án]   (cần Pillow, numpy)

Sinh ra:
  Art/Items/<id>.png                 icon 128x128 (kim loại bạc/vàng/kim cương, đá 4 màu, răng cá mập, nhật ký)
  Art/Interactables/chest_closed.png rương đóng / mở (192x160, PPU 128, pivot đáy)
  Art/Interactables/chest_open.png
  Art/UI/Inventory/*.png             khung panel, ô thường, ô đang chọn (9-slice)
  Docs/ArtPreview/items_preview.png  ảnh ghép xem thử
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter

SS = 4
ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
ART = os.path.join(ROOT, "Assets", "_Project", "Art")
PREVIEW = os.path.join(ROOT, "Docs", "ArtPreview", "items_preview.png")
O = (22, 20, 34)  # màu viền chung


def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def finish(im):
    return im.resize((im.width // SS, im.height // SS), Image.LANCZOS)


def S(*v):
    return [x * SS for x in v]


def shade(col, k):
    return tuple(max(0, min(255, int(c * k))) for c in col[:3])


# ------------------------------------------------------------------ công cụ vẽ icon (tô chuyển màu theo mặt nạ)
# Mọi tọa độ icon theo khung 128x128; vẽ to gấp SS lần rồi thu nhỏ.

N = 128 * SS
_YY, _XX = np.mgrid[0:N, 0:N].astype(np.float32) / SS
LIGHT = np.array([-0.55, -0.83])  # ánh sáng từ trên-trái


def poly_mask(pts):
    m = Image.new("L", (N, N), 0)
    ImageDraw.Draw(m).polygon([(x * SS, y * SS) for x, y in pts], fill=255)
    return m


def ellipse_mask(box):
    m = Image.new("L", (N, N), 0)
    ImageDraw.Draw(m).ellipse(S(*box), fill=255)
    return m


def union(*masks):
    out = np.zeros((N, N), np.uint8)
    for m in masks:
        out = np.maximum(out, np.array(m))
    return Image.fromarray(out, "L")


def lin(c0, c1, p0, p1):
    """Ảnh RGBA chuyển màu tuyến tính từ điểm p0 (màu c0) tới p1 (màu c1)."""
    d = np.array(p1, np.float32) - np.array(p0, np.float32)
    t = ((_XX - p0[0]) * d[0] + (_YY - p0[1]) * d[1]) / float(d @ d)
    t = np.clip(t, 0, 1)[..., None]
    rgb = np.array(c0, np.float32) * (1 - t) + np.array(c1, np.float32) * t
    return Image.fromarray(np.dstack([rgb, np.full((N, N), 255, np.float32)]).astype(np.uint8), "RGBA")


def paint(im, mask, fill, alpha=1.0):
    layer = fill if isinstance(fill, Image.Image) else Image.new("RGBA", (N, N), tuple(fill[:3]) + (255,))
    if alpha < 1:
        mask = mask.point(lambda v: int(v * alpha))
    im.alpha_composite(Image.composite(layer, Image.new("RGBA", (N, N), (0, 0, 0, 0)), mask))


def grow(mask, px):
    size = int(px * SS) * 2 + 1
    return mask.filter(ImageFilter.MaxFilter(size))


def base_and_outline(im, mask, px=4.5, color=O, shadow=True):
    """Bóng đổ mềm phía dưới + viền tối bao quanh toàn bộ hình."""
    if shadow:
        sh = Image.new("L", (N, N), 0)
        sh.paste(mask, (0, int(5 * SS)))
        paint(im, sh.filter(ImageFilter.GaussianBlur(5 * SS)), (0, 0, 0), .45)
    paint(im, grow(mask, px), color)


def facet_shade(base, normal):
    k = 0.72 + 0.5 * float(np.dot(normal, LIGHT))
    return shade(base, k)


def sparkle(im, x, y, r, color=(255, 255, 255)):
    g = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    d = ImageDraw.Draw(g)
    d.ellipse(S(x - r * .9, y - r * .9, x + r * .9, y + r * .9), fill=color + (110,))
    g = g.filter(ImageFilter.GaussianBlur(r * SS * .6))
    im.alpha_composite(g)
    d = ImageDraw.Draw(im)
    w = r * .22
    d.polygon(S(x, y - r, x + w, y - w, x + r, y, x + w, y + w, x, y + r, x - w, y + w, x - r, y, x - w, y - w), fill=color + (255,))


def glow(im, box, color, blur):
    g = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(g).ellipse(S(*box), fill=color)
    im.alpha_composite(g.filter(ImageFilter.GaussianBlur(blur * SS)))


# ------------------------------------------------------------------ vân sáng (giống ánh nước / ánh kim) – nhiễu dạng gân

def veins(seed, blur=10.0, sharp=6.0, octave2=0.5):
    rng = np.random.default_rng(seed)
    a = gaussian_filter(rng.standard_normal((N, N)), blur * SS)
    b = gaussian_filter(rng.standard_normal((N, N)), blur * SS * .45)
    n = a / (np.abs(a).max() + 1e-6) + octave2 * b / (np.abs(b).max() + 1e-6)
    n = n / (np.abs(n).max() + 1e-6)
    return np.clip(1 - np.abs(n) * 3.2, 0, 1) ** sharp         # 0..1, đường gân mảnh


def textured(c0, c1, p0, p1, vein, vein_col, vein_amt=0.9):
    g = np.array(lin(c0, c1, p0, p1)).astype(np.float32)
    v = vein[..., None] * vein_amt
    g[..., :3] = g[..., :3] * (1 - v) + np.array(vein_col, np.float32) * v
    return Image.fromarray(np.clip(g, 0, 255).astype(np.uint8), "RGBA")


# ------------------------------------------------------------------ thỏi kim loại: lăng trụ hình thang nhìn 3/4

def ingot(light, mid, dark, seed):
    im = canvas(128, 128)
    top = [(34, 50), (86, 22), (106, 34), (54, 62)]
    cx = sum(p[0] for p in top) / 4
    cy = sum(p[1] for p in top) / 4
    bot = [(cx + (x - cx) * 1.28, cy + (y - cy) * 1.28 + 26) for x, y in top]
    front = [top[3], top[2], bot[2], bot[3]]      # mặt dài hướng về người xem
    end = [top[0], top[3], bot[3], bot[0]]        # đầu trái
    base_and_outline(im, union(poly_mask(top), poly_mask(front), poly_mask(end)))
    vein = veins(seed, blur=14, sharp=9) * .8
    paint(im, poly_mask(front), textured(mid, dark, top[3], bot[3], vein, shade(light, .95), .55))
    paint(im, poly_mask(end), textured(shade(mid, .8), shade(dark, .8), top[0], bot[0], vein, shade(mid, 1.1), .35))
    paint(im, poly_mask(top), textured(light, mid, top[0], top[2], vein, (255, 255, 255), .6))
    d = ImageDraw.Draw(im)
    d.line([(x * SS, y * SS) for x, y in (top[0], top[3], top[2])], fill=shade(light, 1.1), width=2 * SS)   # cạnh vát sáng
    d.line(S(*top[3], *bot[3]), fill=shade(dark, .8), width=2 * SS)
    d.line(S(top[0][0] + 10, top[0][1] - 3, top[1][0] - 14, top[1][1] + 4), fill=(255, 255, 255), width=3 * SS)
    sparkle(im, 74, 32, 8)
    return im


# ------------------------------------------------------------------ kim cương trong suốt, giác cắt tròn

def diamond():
    im = canvas(128, 128)
    glow(im, (10, 12, 118, 116), (200, 240, 255, 90), 12)
    gy, ty, tip = 50, 26, (64, 114)
    L, R = 8, 120
    tl, tr = 38, 90
    outline_pts = [(tl, ty), (tr, ty), (R, gy), tip, (L, gy)]
    base_and_outline(im, poly_mask(outline_pts))
    whites = [(250, 252, 255), (214, 226, 238), (170, 186, 204), (236, 242, 250), (196, 210, 226)]
    fire = [(255, 210, 230), (210, 240, 255), (230, 255, 220), (255, 240, 200)]
    vein = veins(11, blur=5, sharp=4)
    # vương miện: dải giữa mép mặt bàn (y = ty) và đai (y = gy), chia 6 tứ giác, mỗi tứ giác 2 tam giác
    tops = [tl + (tr - tl) * k / 6 for k in range(7)]
    gird = [L + (R - L) * k / 6 for k in range(7)]
    for k in range(6):
        t0, t1, g0, g1 = (tops[k], ty), (tops[k + 1], ty), (gird[k], gy), (gird[k + 1], gy)
        ca = whites[k % len(whites)]
        cb = whites[(k + 2) % len(whites)]
        paint(im, poly_mask([t0, t1, g0]), lin(ca, shade(ca, .85), t0, g0))
        paint(im, poly_mask([t1, g1, g0]), lin(shade(cb, .95), shade(cb, .75), t1, g1))
    # đáy: 8 mặt xen kẽ sáng tối, vài mặt ánh cầu vồng
    px = [L, 22, 36, 50, 64, 78, 92, 106, R]
    for i in range(len(px) - 1):
        f = [(px[i], gy), (px[i + 1], gy), tip]
        c0 = whites[(i * 2 + 1) % len(whites)]
        paint(im, poly_mask(f), lin(c0, shade(c0, .62), (64, gy), tip))
        if i in (1, 4, 6):
            paint(im, poly_mask(f), lin(fire[i % 4], (255, 255, 255), (px[i], gy), tip), .35)
    d = ImageDraw.Draw(im)
    edge = (120, 140, 168)
    for x in px[1:-1]:
        d.line(S(x, gy, *tip), fill=edge, width=int(1.3 * SS))
    for k in range(7):
        d.line(S(tops[k], ty, gird[k], gy), fill=edge, width=int(1.3 * SS))
    for k in range(6):
        d.line(S(tops[k + 1], ty, gird[k], gy), fill=edge, width=int(1.3 * SS))
    d.line(S(L, gy, R, gy), fill=(90, 110, 140), width=2 * SS)
    sparkle(im, 96, 24, 11)
    sparkle(im, 44, 74, 6)
    sparkle(im, 78, 40, 5)
    return im


# ------------------------------------------------------------------ tinh thể đột biến: lục giác thuôn, hai đầu nhọn

def crystal(base, glow_col, seed):
    im = canvas(128, 128)
    g = Image.new("RGBA", im.size, (0, 0, 0, 0))                     # quầng sáng bầu dục
    ImageDraw.Draw(g).ellipse(S(18, 6, 110, 124), fill=glow_col + (150,))
    im.alpha_composite(g.filter(ImageFilter.GaussianBlur(10 * SS)))
    top, bottom = (68, 8), (58, 122)
    lt, rt = (40, 36), (92, 32)        # vai trên
    lb, rb = (36, 96), (88, 94)        # vai dưới
    ridge_t, ridge_b = (60, 30), (56, 102)   # gờ giữa mặt trước
    outer = [top, rt, rb, bottom, lb, lt]
    base_and_outline(im, poly_mask(outer))
    vein = veins(seed, blur=10, sharp=8) * .7
    light_col, mid_col, dark_col = shade(base, 1.5), base, shade(base, .5)
    faces = [
        ([lt, ridge_t, ridge_b, lb], shade(base, 1.25), shade(base, .95)),     # mặt trái (hứng sáng)
        ([ridge_t, rt, rb, ridge_b], shade(base, .85), shade(base, .55)),      # mặt phải (tối)
        ([top, ridge_t, lt], shade(base, 1.55), shade(base, 1.2)),            # chóp trên trái
        ([top, rt, ridge_t], shade(base, 1.1), shade(base, .85)),             # chóp trên phải
        ([lb, ridge_b, bottom], shade(base, .9), shade(base, .6)),            # chóp dưới trái
        ([ridge_b, rb, bottom], shade(base, .6), shade(base, .38)),           # chóp dưới phải
    ]
    for pts, c0, c1 in faces:
        paint(im, poly_mask(pts), textured(c0, c1, pts[0], pts[-1], vein, (255, 255, 255), .5))
    d = ImageDraw.Draw(im)
    for a, b in ((top, ridge_t), (ridge_t, ridge_b), (ridge_b, bottom), (lt, ridge_t), (rt, ridge_t), (lb, ridge_b), (rb, ridge_b)):
        d.line(S(*a, *b), fill=shade(base, 1.7), width=int(1.6 * SS))
    paint(im, poly_mask([(44, 42), (54, 36), (52, 88), (42, 92)]), (255, 255, 255), .22)   # dải sáng mềm mặt trái
    sparkle(im, 74, 24, 9)
    return im


GEMS = {
    "gem_blue": ((50, 120, 235), (60, 140, 255)),
    "gem_green": ((40, 175, 85), (70, 230, 110)),
    "gem_red": ((210, 40, 55), (255, 70, 80)),
    "gem_yellow": ((235, 180, 30), (255, 215, 60)),
}


def ring_pts(cx, cy, rx, ry, n, rot=0.0):
    return [(cx + math.cos(rot + k * math.tau / n) * rx, cy + math.sin(rot + k * math.tau / n) * ry) for k in range(n)]


# ------------------------------------------------------------------ vật phẩm boss: răng cá mập đột biến

def shark_tooth():
    im = canvas(128, 128)
    glow(im, (14, 10, 114, 122), (255, 90, 70, 120), 14)
    left, right = [], []
    for i in range(13):                                      # hai mép răng cưa, hơi cong
        t = i / 12
        bend = math.sin(t * math.pi) * 6
        lx = 30 + 34 * t + bend + (2.6 if i % 2 else 0)
        rx = 98 - 28 * t + bend - (2.6 if i % 2 else 0)
        y = 42 + 70 * t
        left.append((lx, y))
        right.append((rx, y))
    tooth = left + [(64 + 6, 114)] + right[::-1]
    root = [(30, 32), (98, 32), (100, 44), (28, 44)]
    base_and_outline(im, union(poly_mask(tooth), poly_mask(root), ellipse_mask((30, 24, 98, 46))))
    paint(im, poly_mask(tooth), lin((255, 250, 236), (206, 186, 150), (50, 44), (76, 112)))
    paint(im, poly_mask([(64, 44)] + right[:-1] + [(70, 112)]), (150, 120, 90), .28)          # nửa phải tối hơn
    paint(im, union(ellipse_mask((30, 24, 98, 46)), poly_mask(root)), lin((196, 70, 84), (110, 28, 44), (64, 24), (64, 46)))
    d = ImageDraw.Draw(im)
    for x0 in (44, 58, 72, 84):                                                                # gân trên chân răng
        d.line(S(x0, 29, x0 + 3, 40), fill=(240, 120, 130), width=2 * SS)
    d.line(S(28, 45, 100, 45), fill=O, width=3 * SS)
    d.line(S(46, 52, 62, 100), fill=(255, 255, 255), width=4 * SS)
    d.line(S(70, 60, 86, 52), fill=(120, 220, 120), width=2 * SS)                              # vết nứt đột biến
    d.line(S(70, 60, 74, 74), fill=(120, 220, 120), width=2 * SS)
    sparkle(im, 50, 58, 7)
    return im


# ------------------------------------------------------------------ nhật ký nghiên cứu: sổ bìa da, khóa đồng

def journal():
    im = canvas(128, 128)
    cover = (24, 16, 100, 110)
    pages = [(100, 22), (108, 26), (108, 112), (100, 108)]
    base_and_outline(im, union(poly_mask([(24, 16), (100, 16), (100, 110), (24, 110)]), poly_mask(pages), poly_mask([(30, 110), (108, 112), (100, 116), (28, 116)])))
    paint(im, poly_mask(pages + []), lin((250, 244, 224), (196, 184, 156), (100, 22), (108, 112)))
    paint(im, poly_mask([(30, 110), (100, 108), (108, 112), (100, 116), (30, 116)]), (226, 214, 186))
    d = ImageDraw.Draw(im)
    for y in range(32, 106, 6):
        d.line(S(101, y, 107, y + 2), fill=(170, 156, 128), width=SS)
    paint(im, poly_mask([(24, 16), (100, 16), (100, 110), (24, 110)]), lin((70, 128, 158), (30, 62, 92), (30, 16), (96, 110)))
    paint(im, poly_mask([(24, 16), (38, 16), (38, 110), (24, 110)]), lin((44, 88, 116), (22, 46, 70), (24, 16), (24, 110)))  # gáy
    d = ImageDraw.Draw(im)
    for y in (28, 50, 76, 98):
        d.line(S(25, y, 37, y), fill=(18, 36, 54), width=3 * SS)
        d.line(S(25, y + 3, 37, y + 3), fill=(90, 150, 180), width=SS)
    for x in range(44, 96, 6):                                                                # đường chỉ khâu
        d.line(S(x, 22, x + 3, 22), fill=(150, 196, 214), width=int(1.5 * SS))
        d.line(S(x, 104, x + 3, 104), fill=(150, 196, 214), width=int(1.5 * SS))
    for y in range(26, 102, 6):
        d.line(S(94, y, 94, y + 3), fill=(150, 196, 214), width=int(1.5 * SS))
    for cx, cy, rot in ((100, 16, 0), (100, 110, 1)):                                         # góc kim loại
        tri = [(cx, cy), (cx - 12, cy), (cx, cy + 12)] if rot == 0 else [(cx, cy), (cx - 12, cy), (cx, cy - 12)]
        paint(im, grow(poly_mask(tri), 1.5), O)
        paint(im, poly_mask(tri), lin((255, 228, 150), (190, 132, 50), tri[1], tri[0]))
    # biểu tượng đột biến phát sáng (lục giác + chuỗi xoắn)
    glow(im, (44, 40, 92, 88), (90, 255, 150, 150), 7)
    hexa = ring_pts(68, 64, 18, 18, 6, math.pi / 6)
    paint(im, grow(poly_mask(hexa), 2), O)
    paint(im, poly_mask(hexa), lin((150, 255, 190), (40, 170, 100), (60, 48), (76, 80)))
    d = ImageDraw.Draw(im)
    for t in np.linspace(0, 1, 9):
        y = 52 + t * 24
        dx = math.sin(t * math.pi * 2) * 7
        d.line(S(68 - dx, y, 68 + dx, y), fill=(20, 80, 50), width=2 * SS)
    # dây khóa ngang + khóa đồng
    paint(im, poly_mask([(84, 56), (110, 56), (110, 72), (84, 72)]), lin((120, 70, 40), (70, 36, 20), (84, 56), (84, 72)))
    d = ImageDraw.Draw(im)
    d.rectangle(S(84, 56, 110, 72), outline=O, width=2 * SS)
    paint(im, grow(poly_mask([(100, 52), (114, 52), (114, 76), (100, 76)]), 1.5), O)
    paint(im, poly_mask([(100, 52), (114, 52), (114, 76), (100, 76)]), lin((255, 230, 150), (176, 120, 40), (100, 52), (114, 76)))
    d = ImageDraw.Draw(im)
    d.ellipse(S(104, 60, 110, 68), fill=(60, 40, 20))
    d.line(S(30, 20, 30, 60), fill=(120, 180, 210), width=2 * SS)
    return im


# ------------------------------------------------------------------ rương: hộp thép xanh, nắp vòm, đai vàng, khóa sáng cyan

def chest(opened):
    W, H = 192, 160
    im = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    steel_l, steel, steel_d = (96, 124, 160), (62, 84, 118), (36, 48, 72)
    gold_l, gold, gold_d = (255, 214, 120), (222, 160, 52), (130, 84, 26)
    rim_l, rim = (196, 206, 216), (128, 140, 154)

    def rr(box, r, fill, w=5):
        d.rounded_rectangle(S(*box), r * SS, fill=fill, outline=O, width=w * SS)

    def vgrad(box, c0, c1, r):
        x0, y0, x1, y1 = box
        m = Image.new("L", im.size, 0)
        ImageDraw.Draw(m).rounded_rectangle(S(*box), r * SS, fill=255)
        t = np.clip((np.arange(H * SS) / SS - y0) / max(1, y1 - y0), 0, 1)[:, None, None]
        rgb = np.array(c0, np.float32) * (1 - t) + np.array(c1, np.float32) * t
        layer = Image.fromarray(np.dstack([np.broadcast_to(rgb, (H * SS, W * SS, 3)), np.full((H * SS, W * SS), 255)]).astype(np.uint8), "RGBA")
        im.alpha_composite(Image.composite(layer, Image.new("RGBA", im.size, (0, 0, 0, 0)), m))

    body = (16, 84, 176, 154)
    # bóng đổ
    sh = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse(S(14, 140, 178, 160), fill=(0, 0, 0, 120))
    im.alpha_composite(sh.filter(ImageFilter.GaussianBlur(5 * SS)))
    d = ImageDraw.Draw(im)

    if opened:
        rr((22, 14, 170, 66), 14, steel_d)                                    # nắp lật ngửa phía sau
        vgrad((26, 18, 166, 62), steel_d, steel, 12)
        d = ImageDraw.Draw(im)
        for x in (40, 152):
            rr((x - 10, 14, x + 10, 66), 5, gold_d, 4)
        rr((20, 60, 172, 96), 10, (14, 20, 32))                              # lòng rương
        beams = Image.new("RGBA", im.size, (0, 0, 0, 0))
        bd = ImageDraw.Draw(beams)
        for x0, x1, a in ((46, 76, 120), (84, 110, 170), (116, 146, 120)):
            bd.polygon(S(x0, 86, x1, 86, x1 + 12, 0, x0 - 12, 0), fill=(140, 240, 255, a))
        im.alpha_composite(beams.filter(ImageFilter.GaussianBlur(5 * SS)))
        glow(im, (40, 58, 152, 104), (150, 245, 255, 220), 8)
        d = ImageDraw.Draw(im)
    else:
        rr((14, 30, 178, 92), 24, steel_d)                                   # nắp vòm
        vgrad((18, 34, 174, 88), steel_l, steel_d, 20)
        d = ImageDraw.Draw(im)
        d.line(S(36, 42, 156, 42), fill=(150, 176, 206), width=3 * SS)       # ánh sáng mép nắp
        for x in (40, 152):                                                   # đai vàng trên nắp
            rr((x - 11, 30, x + 11, 92), 6, gold, 4)
            vgrad((x - 8, 33, x + 8, 89), gold_l, gold_d, 4)
            d = ImageDraw.Draw(im)

    rr(body, 10, steel_d)                                                     # thân
    vgrad((20, 88, 172, 150), steel, steel_d, 8)
    d = ImageDraw.Draw(im)
    for y in (104, 124):                                                      # rãnh tấm thép
        d.line(S(56, y, 136, y), fill=steel_d, width=2 * SS)
        d.line(S(56, y + 2, 136, y + 2), fill=steel_l, width=SS)
    for x in (40, 152):                                                       # đai vàng thân
        rr((x - 11, 84, x + 11, 154), 6, gold, 4)
        vgrad((x - 8, 88, x + 8, 150), gold_l, gold_d, 4)
        d = ImageDraw.Draw(im)
    rr((10, 80, 182, 96), 6, rim, 4)                                          # viền bạc giữa nắp và thân
    d.line(S(16, 84, 176, 84), fill=rim_l, width=2 * SS)
    lock = (120, 240, 255)
    rr((72, 78, 120, 112), 9, rim, 4)                                         # tấm khóa
    vgrad((76, 82, 116, 108), rim_l, rim, 6)
    d = ImageDraw.Draw(im)
    glow(im, (70, 82, 122, 108), lock + (170,), 5)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(S(80, 90, 112, 99), 4 * SS, fill=lock if not opened else (210, 255, 255), outline=(20, 60, 80), width=2 * SS)
    return im


# ------------------------------------------------------------------ khung UI (9-slice, viền 24 px)

def ui_panel():
    im = canvas(96, 96)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(S(2, 2, 94, 94), 18 * SS, fill=(14, 26, 44, 240), outline=(90, 200, 230), width=3 * SS)
    d.rounded_rectangle(S(8, 8, 88, 88), 13 * SS, outline=(40, 80, 110), width=2 * SS)
    return im


def ui_slot(selected):
    im = canvas(64, 64)
    d = ImageDraw.Draw(im)
    if selected:
        glow(im, (0, 0, 64, 64), (120, 230, 255, 120), 4)
        d = ImageDraw.Draw(im)
    fill = (36, 62, 88, 255) if selected else (22, 38, 58, 235)
    line = (150, 240, 255) if selected else (58, 96, 124)
    d.rounded_rectangle(S(3, 3, 61, 61), 10 * SS, fill=fill, outline=line, width=(3 if selected else 2) * SS)
    return im


# ------------------------------------------------------------------ thông báo & phụ kiện ô (ảnh trắng, tô màu trong Unity)

def ui_glow():
    im = canvas(64, 64)
    glow(im, (10, 10, 54, 54), (255, 255, 255, 200), 7)
    return im


def ui_round(w, h, r, fill, outline=None, width=0):
    im = canvas(w, h)
    ImageDraw.Draw(im).rounded_rectangle(S(1, 1, w - 1, h - 1), r * SS, fill=fill, outline=outline, width=width * SS)
    return im


def ui_key():
    im = canvas(64, 64)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(S(3, 6, 61, 61), 12 * SS, fill=(150, 170, 190, 255))                   # cạnh dưới phím
    d.rounded_rectangle(S(3, 3, 61, 55), 12 * SS, fill=(244, 248, 252, 255), outline=(120, 140, 160, 255), width=2 * SS)
    return im


def ui_circle():
    im = canvas(64, 64)
    ImageDraw.Draw(im).ellipse(S(2, 2, 62, 62), fill=(255, 255, 255, 255))
    return im


# ------------------------------------------------------------------ xuất file

ITEMS = {
    "metal_silver": lambda: ingot((246, 250, 255), (160, 172, 190), (72, 82, 100), 3),
    "metal_gold": lambda: ingot((255, 236, 150), (226, 162, 44), (120, 70, 14), 4),
    "metal_diamond": diamond,
    **{k: (lambda v=v, i=i: crystal(v[0], v[1], 20 + i)) for i, (k, v) in enumerate(GEMS.items())},
    "boss_shark_tooth": shark_tooth,
    "journal_b1_01": journal,
}


def save(im, *parts):
    path = os.path.join(*parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)
    return im


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    icons = {k: save(finish(f()), ART, "Items", f"{k}.png") for k, f in ITEMS.items()}
    chests = [save(finish(chest(o)), ART, "Interactables", f"chest_{'open' if o else 'closed'}.png") for o in (False, True)]
    ui = [save(finish(ui_panel()), ART, "UI", "Inventory", "inv_panel.png"),
          save(finish(ui_slot(False)), ART, "UI", "Inventory", "inv_slot.png"),
          save(finish(ui_slot(True)), ART, "UI", "Inventory", "inv_slot_selected.png")]
    save(finish(ui_glow()), ART, "UI", "Inventory", "inv_glow.png")
    save(finish(ui_round(48, 32, 10, (8, 16, 28, 220))), ART, "UI", "Inventory", "inv_badge.png")
    save(finish(ui_round(96, 64, 22, (10, 20, 34, 235))), ART, "UI", "Notice", "notice_bg.png")
    save(finish(ui_round(96, 64, 22, None, (255, 255, 255, 255), 3)), ART, "UI", "Notice", "notice_border.png")
    save(finish(ui_key()), ART, "UI", "Notice", "notice_key.png")
    save(finish(ui_circle()), ART, "UI", "Notice", "notice_circle.png")

    prev = Image.new("RGBA", (128 * 9 + 20, 128 + 180), (12, 30, 50, 255))
    for i, im in enumerate(icons.values()):
        prev.alpha_composite(ui[1].resize((128, 128)), (10 + i * 128, 10))
        prev.alpha_composite(im.resize((104, 104), Image.LANCZOS), (22 + i * 128, 22))
    prev.alpha_composite(chests[0], (20, 140))
    prev.alpha_composite(chests[1], (240, 140))
    prev.alpha_composite(ui[0].resize((160, 140)), (480, 150))
    prev.alpha_composite(ui[2].resize((96, 96)), (680, 170))
    save(prev, PREVIEW)
    print("Xong:", len(icons), "icon, 2 rương, 3 khung UI | xem thử:", os.path.abspath(PREVIEW))


if __name__ == "__main__":
    main()
