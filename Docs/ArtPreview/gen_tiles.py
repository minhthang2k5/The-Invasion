"""Tileset môi trường Căn cứ 1 (GDD 1.7, 6.6, 8.2, 8.5) – nét trơn cel shading, tông xanh biển sâu.

Chạy:  python gen_tiles.py [thư mục gốc dự án]   (cần Pillow, numpy, scipy)

Sinh ra (1 tile = 128 px = 1 unit, PPU 128):
  Art/Environment/Tiles/Rock|Station|Wreck/<vl>_<mask>.png   47 ô "blob" cho Rule Tile (+ biến thể ô đặc <vl>_255_v<k>)
  Art/Environment/Tiles/Hazard/spikes_up|down|left|right.png gai biển (viền đỏ báo nguy hiểm)
  Art/Environment/Tiles/Pipe/pipe_*.png                      ống dẫn đổ nát (Khu 1)
  Art/Environment/Decor/*.png                                san hô, rong, đá nhỏ, tinh thể đột biến (pivot đáy)
  Art/Environment/Backgrounds/bg_far|bg_mid|bg_near.png      nền parallax lặp ngang (PPU 64)
  Docs/ArtPreview/tiles_preview.png                          ảnh ghép thử một đoạn hang

mask = 8 bit hàng xóm cùng loại: N=1 NE=2 E=4 SE=8 S=16 SW=32 W=64 NW=128 (N = phía trên).
Góc chéo chỉ tính khi cả hai cạnh kề đều có ô (chuẩn blob 47 ô). Editor/TilesetBuilder.cs đọc tên file để dựng Rule Tile.
"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import distance_transform_edt, gaussian_filter

T = 128          # px mỗi tile ở bản xuất
SS = 2           # vẽ to gấp đôi rồi thu nhỏ để mịn cạnh
TS = T * SS

ROOT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
ART = os.path.join(ROOT, "Assets", "_Project", "Art", "Environment")
TILES = os.path.join(ART, "Tiles")
PREVIEW = os.path.join(ROOT, "Docs", "ArtPreview", "tiles_preview.png")

BITS = {"N": 1, "NE": 2, "E": 4, "SE": 8, "S": 16, "SW": 32, "W": 64, "NW": 128}
OFFS = {"N": (0, -1), "NE": (1, -1), "E": (1, 0), "SE": (1, 1), "S": (0, 1), "SW": (-1, 1), "W": (-1, 0), "NW": (-1, -1)}


def reduce_mask(m):
    for d, a, b in (("NE", "N", "E"), ("SE", "S", "E"), ("SW", "S", "W"), ("NW", "N", "W")):
        if not (m & BITS[a] and m & BITS[b]):
            m &= ~BITS[d]
    return m


BLOB_MASKS = sorted({reduce_mask(m) for m in range(256)})
assert len(BLOB_MASKS) == 47


def c(rgb):
    return np.array(rgb, dtype=np.float32)


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ hoa văn lặp theo tile (chu kỳ = 1 tile)

def voronoi(n, seed):
    """Trả (id ô, khoảng cách tới đường biên) – lặp liền mạch theo chu kỳ TS."""
    rng = np.random.default_rng(seed)
    pts = rng.random((n, 2)) * TS
    yy, xx = np.mgrid[0:TS, 0:TS].astype(np.float32)
    d = np.full((n, TS, TS), 1e9, dtype=np.float32)
    for i, (px, py) in enumerate(pts):
        for ox in (-TS, 0, TS):
            for oy in (-TS, 0, TS):
                d[i] = np.minimum(d[i], np.hypot(xx - px - ox, yy - py - oy))
    order = np.sort(d, axis=0)
    return np.argmin(d, axis=0), order[1] - order[0]


def wrap_noise(cells, seed):
    """Value noise lặp liền mạch, 0..1."""
    rng = np.random.default_rng(seed)
    g = rng.random((cells, cells)).astype(np.float32)
    x = np.arange(TS, dtype=np.float32) / TS * cells
    i0 = np.floor(x).astype(int) % cells
    i1 = (i0 + 1) % cells
    f = x - np.floor(x)
    f = f * f * (3 - 2 * f)
    a = g[np.ix_(i0, i0)] * (1 - f)[None, :] + g[np.ix_(i0, i1)] * f[None, :]
    b = g[np.ix_(i1, i0)] * (1 - f)[None, :] + g[np.ix_(i1, i1)] * f[None, :]
    return a * (1 - f)[:, None] + b * f[:, None]


class Material:
    """Một bộ vật liệu: màu viền/rìa sáng/rìa tối + hoa văn bên trong."""

    def __init__(self, name, outline, light, light2, shadow, interior, deep=0.22, round_=0.09):
        self.name, self.outline, self.light, self.light2, self.shadow = name, c(outline), c(light), c(light2), c(shadow)
        self.interior = interior  # mảng TS×TS×3, lặp theo tile
        self.deep = deep
        self.round = round_       # độ bo góc (sigma, đơn vị tile); phải < 0.25 để ô chỉ phụ thuộc 8 ô kề


def rock_interior():
    ids, edge = voronoi(7, 11)
    tones = [c(t) for t in ((74, 82, 104), (64, 72, 94), (84, 92, 116), (58, 66, 88), (70, 80, 106), (78, 86, 110), (62, 70, 92))]
    col = np.zeros((TS, TS, 3), np.float32)
    for i, t in enumerate(tones):
        col[ids == i] = t
    n = wrap_noise(8, 3)
    col *= (0.92 + 0.12 * (n > 0.55))[..., None]                # mảng sáng tối kiểu cel (2 bậc)
    crack = edge < 3.2 * SS
    col[crack] = c((36, 40, 58))
    col[(edge >= 3.2 * SS) & (edge < 5.5 * SS)] *= 1.12          # mép sáng cạnh vết nứt
    speck = wrap_noise(32, 9) > 0.86
    col[speck] *= 0.85
    return col


def station_interior():
    yy, xx = np.mgrid[0:TS, 0:TS]
    col = np.zeros((TS, TS, 3), np.float32) + c((60, 76, 100))
    half = TS // 2
    px, py = xx % half, yy % half
    col[(px < 3 * SS) | (py < 3 * SS)] = c((30, 38, 54))                     # khe giữa các tấm
    col[((px >= 3 * SS) & (px < 6 * SS)) | ((py >= 3 * SS) & (py < 6 * SS))] = c((86, 104, 132))  # mép tấm sáng
    col[(yy // half + xx // half) % 2 == 1] *= 0.93
    for cx in (12 * SS, half - 9 * SS):                                        # đinh tán
        for cy in (12 * SS, half - 9 * SS):
            r = np.hypot(px - cx, py - cy)
            col[r < 3.2 * SS] = c((120, 140, 166))
            col[(r < 3.2 * SS) & (px - cx + py - cy > 1.5 * SS)] = c((40, 50, 68))
    glow = np.abs(yy - TS * 0.75) < 2.5 * SS                                  # dải đèn xanh lam chạy ngang
    col[np.abs(yy - TS * 0.75) < 5 * SS] = c((34, 60, 84))
    col[glow] = c((70, 220, 255))
    return col


def wreck_interior():
    yy, xx = np.mgrid[0:TS, 0:TS]
    col = np.zeros((TS, TS, 3), np.float32) + c((100, 68, 58))
    plank = TS // 4
    py = yy % plank
    shade = np.array([1.0, 0.9, 1.06, 0.95], np.float32)[(yy // plank) % 4]
    col *= shade[..., None]
    col[py < 2.5 * SS] = c((52, 34, 32))
    col[(py >= 2.5 * SS) & (py < 5 * SS)] = c((134, 92, 72))
    for rx in (int(TS * 0.12), int(TS * 0.62)):                               # hàng đinh tán
        for k in range(4):
            r = np.hypot(xx - rx, py - plank * 0.55)
            col[(r < 2.8 * SS) & ((yy // plank) == k)] = c((150, 108, 84))
    rust = wrap_noise(6, 21)
    rust2 = wrap_noise(16, 22)
    m = (rust * 0.7 + rust2 * 0.3) > 0.62
    col[m] = col[m] * 0.55 + c((168, 88, 44)) * 0.45                          # mảng gỉ cam
    barn = wrap_noise(24, 23) > 0.84                                           # hà bám
    col[barn] = c((176, 170, 150))
    return col


def mats():
    return [
        Material("rock", (22, 24, 38), (72, 150, 140), (122, 200, 176), (40, 44, 64), rock_interior(), round_=0.13),
        Material("station", (16, 22, 34), (150, 180, 210), (200, 226, 246), (34, 44, 62), station_interior(), deep=0.12, round_=0.05),
        Material("wreck", (30, 20, 22), (160, 112, 84), (204, 156, 116), (64, 42, 38), wreck_interior(), deep=0.18, round_=0.07),
    ]


# ------------------------------------------------------------------ vẽ một ô blob

def render(mat, mask):
    cells = np.zeros((5, 5), bool)
    cells[2, 2] = True
    for d, (dx, dy) in OFFS.items():
        if mask & BITS[d]:
            cells[2 + dy, 2 + dx] = True
    M = np.kron(cells, np.ones((TS, TS), np.float32))
    B = gaussian_filter(M, sigma=mat.round * TS)                       # bo góc lồi và góc lõm
    alpha = np.clip((B - 0.5) / 0.04 + 0.5, 0, 1)
    inside = B > 0.5
    dn = np.minimum(distance_transform_edt(inside) / TS, 0.5)     # khoảng cách vào trong (đơn vị tile), kẹp 0.5 để liền mạch

    bevel = 0.17
    h = smooth(0, bevel, gaussian_filter(dn, 0.02 * TS))
    gy, gx = np.gradient(h)
    ln = np.hypot(gx, gy) + 1e-6
    face = (-gx * 0.28 + gy * 1.0) / ln / math.hypot(0.28, 1.0)   # >0: mặt hướng lên (ánh sáng từ mặt nước)

    s = slice(2 * TS, 3 * TS)
    dn, face, alpha, ln = dn[s, s], face[s, s], alpha[s, s], ln[s, s]

    col = mat.interior.copy()
    col *= (1 - mat.deep * smooth(0.18, 0.5, dn))[..., None]      # khối đặc tối dần vào trong

    rim = (dn < bevel) & (ln > 1e-4)
    col[rim & (face > 0.3)] = mat.light
    col[rim & (face > 0.3) & (dn < 0.075)] = mat.light2
    col[rim & (face < -0.35)] = mat.shadow
    side = rim & (face >= -0.35) & (face <= 0.3)
    col[side] = col[side] * 0.82
    col[dn < 0.035] = mat.outline

    img = np.dstack([np.clip(col, 0, 255), alpha * 255]).astype(np.uint8)
    return Image.fromarray(img, "RGBA").resize((T, T), Image.LANCZOS)


def variants(mat, base):
    """Biến thể cho ô đặc: chi tiết chỉ nằm giữa ô để không lệch ở mép."""
    out = []
    for k, kind in enumerate({"rock": ("crystal", "fossil", "pebbles"),
                              "station": ("vent", "screen", "pipes"),
                              "wreck": ("porthole", "hole", "barnacles")}[mat.name]):
        im = base.copy().resize((TS, TS), Image.LANCZOS)
        d = ImageDraw.Draw(im)
        cx, cy = TS * 0.5, TS * 0.5
        o = tuple(int(v) for v in mat.outline)
        if kind == "crystal":                     # tinh thể đột biến xanh lục (GDD 6.6)
            for dx, hgt, w in ((-26, 70, 18), (4, 96, 22), (32, 60, 16)):
                x = cx + dx * SS / 2
                pts = [(x - w, cy + 40), (x - w * .6, cy + 40 - hgt * .8), (x, cy + 40 - hgt), (x + w * .6, cy + 40 - hgt * .8), (x + w, cy + 40)]
                d.polygon(pts, fill=(80, 230, 140), outline=o, width=5)
                d.polygon([(x, cy + 40 - hgt), (x + w * .6, cy + 40 - hgt * .8), (x + w * .3, cy + 30)], fill=(190, 255, 210))
        elif kind == "fossil":
            pts = [(cx + math.cos(t * .35) * (6 + t * 1.6), cy + math.sin(t * .35) * (6 + t * 1.6)) for t in range(36)]
            d.line(pts, fill=(130, 140, 160), width=9)
            d.line(pts, fill=(44, 48, 68), width=3)
        elif kind == "pebbles":
            for dx, dy, r in ((-40, 20, 18), (-6, 34, 13), (30, 18, 22), (8, -24, 11)):
                d.ellipse((cx + dx - r, cy + dy - r * .8, cx + dx + r, cy + dy + r * .8), fill=(96, 106, 132), outline=o, width=4)
                d.arc((cx + dx - r * .6, cy + dy - r * .6, cx + dx + r * .4, cy + dy + r * .2), 200, 290, fill=(150, 160, 186), width=4)
        elif kind == "vent":
            d.rounded_rectangle((cx - 60, cy - 40, cx + 60, cy + 30), 10, fill=(30, 38, 54), outline=o, width=5)
            for i in range(5):
                y = cy - 28 + i * 13
                d.line((cx - 48, y, cx + 48, y), fill=(92, 112, 140), width=5)
        elif kind == "screen":
            d.rounded_rectangle((cx - 58, cy - 46, cx + 58, cy + 26), 8, fill=(14, 40, 58), outline=o, width=5)
            for i in range(4):
                d.line((cx - 44, cy - 30 + i * 14, cx - 44 + random.Random(i).randint(30, 90), cy - 30 + i * 14), fill=(70, 220, 255), width=5)
        elif kind == "pipes":
            for dy in (-30, 4):
                d.rounded_rectangle((cx - 80, cy + dy - 11, cx + 80, cy + dy + 11), 10, fill=(96, 112, 136), outline=o, width=4)
                d.line((cx - 70, cy + dy - 4, cx + 70, cy + dy - 4), fill=(160, 182, 206), width=4)
        elif kind == "porthole":
            d.ellipse((cx - 44, cy - 44, cx + 44, cy + 44), fill=(150, 108, 84), outline=o, width=6)
            d.ellipse((cx - 30, cy - 30, cx + 30, cy + 30), fill=(16, 40, 60), outline=o, width=5)
            d.arc((cx - 22, cy - 22, cx + 14, cy + 14), 200, 280, fill=(110, 200, 230), width=6)
        elif kind == "hole":
            pts = [(cx - 46, cy - 20), (cx - 18, cy - 44), (cx + 20, cy - 36), (cx + 48, cy - 6), (cx + 26, cy + 38), (cx - 10, cy + 30), (cx - 40, cy + 26)]
            d.polygon(pts, fill=(14, 12, 18), outline=(168, 88, 44), width=7)
        elif kind == "barnacles":
            for dx, dy, r in ((-36, -10, 13), (-14, 14, 10), (14, -18, 15), (36, 16, 11), (0, 40, 9)):
                d.ellipse((cx + dx - r, cy + dy - r, cx + dx + r, cy + dy + r), fill=(186, 180, 160), outline=o, width=4)
                d.ellipse((cx + dx - r * .4, cy + dy - r * .4, cx + dx + r * .4, cy + dy + r * .4), fill=(60, 50, 46))
        out.append(im.resize((T, T), Image.LANCZOS))
    return out


# ------------------------------------------------------------------ gai, ống, trang trí

def canvas(w, h):
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def finish(im):
    return im.resize((im.width // SS, im.height // SS), Image.LANCZOS)


def spikes():
    im = canvas(T, T)
    glow = canvas(T, T)
    gd = ImageDraw.Draw(glow)
    gd.ellipse((10 * SS, 70 * SS, 118 * SS, 150 * SS), fill=(255, 40, 60, 120))
    im.alpha_composite(glow.filter(ImageFilter.GaussianBlur(14 * SS)))
    d = ImageDraw.Draw(im)
    o = (40, 14, 22)
    for x0, hgt in ((4, 92), (44, 118), (84, 98)):
        x0 *= SS
        base_y, tip = T * SS - 18 * SS, T * SS - 18 * SS - hgt * SS
        pts = [(x0, base_y), (x0 + 20 * SS, tip), (x0 + 40 * SS, base_y)]
        d.polygon(pts, fill=(226, 206, 196), outline=o, width=5 * SS)
        d.polygon([(x0 + 6 * SS, base_y), (x0 + 20 * SS, base_y - hgt * SS * .45), (x0 + 34 * SS, base_y)], fill=(200, 44, 66))  # chân đỏ báo nguy hiểm
        d.line([(x0 + 20 * SS, tip + 8 * SS), (x0 + 26 * SS, base_y - 10 * SS)], fill=(255, 240, 232), width=3 * SS)
    d.rounded_rectangle((0, T * SS - 24 * SS, T * SS, T * SS + 10 * SS), 8 * SS, fill=(64, 72, 94), outline=(22, 24, 38), width=5 * SS)
    up = finish(im)
    return {"up": up, "right": up.rotate(-90), "down": up.rotate(180), "left": up.rotate(90)}


PIPE = ((96, 112, 120), (150, 168, 172), (40, 50, 58), (22, 26, 34))


def pipes():
    out = {}
    body, hi, lo, o = PIPE
    r = 34 * SS

    def straight():
        im = canvas(T, T)
        d = ImageDraw.Draw(im)
        m = T * SS // 2
        d.rectangle((0, m - r, T * SS, m + r), fill=body)
        d.rectangle((0, m - r + 8 * SS, T * SS, m - r + 18 * SS), fill=hi)
        d.rectangle((0, m + r - 16 * SS, T * SS, m + r - 6 * SS), fill=lo)
        d.line((0, m - r, T * SS, m - r), fill=o, width=5 * SS)
        d.line((0, m + r, T * SS, m + r), fill=o, width=5 * SS)
        for x in (18 * SS, 110 * SS):                                  # vòng nối
            d.rectangle((x - 7 * SS, m - r - 5 * SS, x + 7 * SS, m + r + 5 * SS), fill=(120, 132, 140), outline=o, width=4 * SS)
        rust = canvas(T, T)
        ImageDraw.Draw(rust).ellipse((50 * SS, m - 10 * SS, 84 * SS, m + 26 * SS), fill=(168, 88, 44, 150))
        im.alpha_composite(rust.filter(ImageFilter.GaussianBlur(4 * SS)))
        return im

    h = straight()
    out["pipe_h"] = finish(h)
    out["pipe_v"] = finish(h.rotate(90))

    m = T * SS // 2
    el = canvas(T, T)                                                  # khuỷu: nối trái (W) → dưới (S), tâm cung ở góc dưới trái
    d = ImageDraw.Draw(el)
    cx, cy = 0, T * SS
    def ring(rad, col):
        d.pieslice((cx - rad, cy - rad, cx + rad, cy + rad), 270, 360, fill=col)
    ring(m + r + 3 * SS, o)
    ring(m + r - 2 * SS, body)
    ring(m + r - 10 * SS, hi)
    ring(m + r - 20 * SS, body)
    ring(m - r + 18 * SS, lo)
    ring(m - r + 8 * SS, body)
    ring(m - r + 2 * SS, o)
    a = np.array(el)                                                   # khoét lòng trong (pieslice không vẽ được màu trong suốt)
    yy, xx = np.mgrid[0:T * SS, 0:T * SS]
    dist = np.hypot(xx - cx, yy - cy)
    a[dist < m - r - 3 * SS] = 0
    el = Image.fromarray(a, "RGBA")
    out["pipe_elbow_ws"] = finish(el)                 # nối trái (W) với dưới (S)
    out["pipe_elbow_ne"] = finish(el.rotate(180))
    out["pipe_elbow_nw"] = finish(el.rotate(-90))
    out["pipe_elbow_se"] = finish(el.rotate(90))

    br = np.array(h)                                                   # đầu ống gãy, hở bên phải
    xx = np.mgrid[0:T * SS, 0:T * SS][1]
    yy = np.mgrid[0:T * SS, 0:T * SS][0]
    jag = 70 * SS + 12 * SS * np.sin(yy / (7 * SS)) + 8 * SS * np.sin(yy / (3 * SS))
    br[xx > jag] = 0
    edge = (xx > jag - 6 * SS) & (xx <= jag) & (br[..., 3] > 0)
    br[edge] = (*PIPE[3], 255)
    b = Image.fromarray(br, "RGBA")
    out["pipe_broken_e"] = finish(b)
    out["pipe_broken_w"] = finish(b.transpose(Image.FLIP_LEFT_RIGHT))
    out["pipe_broken_n"] = finish(b.rotate(90))
    out["pipe_broken_s"] = finish(b.rotate(-90))
    return out


def tube(d, a, b, w0, w1, fill, o):
    ang = math.atan2(b[1] - a[1], b[0] - a[0]) + math.pi / 2
    pts = [(a[0] + math.cos(ang) * w0, a[1] + math.sin(ang) * w0), (b[0] + math.cos(ang) * w1, b[1] + math.sin(ang) * w1),
           (b[0] - math.cos(ang) * w1, b[1] - math.sin(ang) * w1), (a[0] - math.cos(ang) * w0, a[1] - math.sin(ang) * w0)]
    d.polygon(pts, fill=fill, outline=o, width=4 * SS)
    d.ellipse((b[0] - w1, b[1] - w1, b[0] + w1, b[1] + w1), fill=fill, outline=o, width=4 * SS)


def decor():
    out = {}
    O = (30, 16, 30)
    rng = random.Random(5)

    im = canvas(128, 192)                                              # san hô nhánh (đỏ hồng)
    d = ImageDraw.Draw(im)
    def branch(x, y, ang, ln, w, depth):
        x2, y2 = x + math.cos(ang) * ln, y - math.sin(ang) * ln
        tube(d, (x, y), (x2, y2), w, w * .7, (200, 62, 84), O)
        if depth:
            branch(x2, y2, ang + .45 + rng.uniform(-.1, .1), ln * .72, w * .72, depth - 1)
            branch(x2, y2, ang - .45 + rng.uniform(-.1, .1), ln * .72, w * .72, depth - 1)
        else:
            d.ellipse((x2 - w * .5, y2 - w * .5, x2 + w * .5, y2 + w * .5), fill=(255, 140, 150))
    branch(64 * SS, 188 * SS, math.pi / 2, 58 * SS, 13 * SS, 3)
    out["coral_branch"] = finish(im)

    im = canvas(192, 160)                                              # quạt biển (tím)
    d = ImageDraw.Draw(im)
    fan = [(96 * SS, 156 * SS)] + [(96 * SS + math.cos(t) * 90 * SS, 150 * SS - math.sin(t) * 140 * SS) for t in np.linspace(.12, math.pi - .12, 24)]
    d.polygon(fan, fill=(130, 84, 176), outline=O, width=5 * SS)
    for t in np.linspace(.25, math.pi - .25, 9):
        d.line((96 * SS, 154 * SS, 96 * SS + math.cos(t) * 82 * SS, 150 * SS - math.sin(t) * 128 * SS), fill=(190, 150, 230), width=3 * SS)
    for k in (.35, .6, .85):
        d.arc((96 * SS - 90 * SS * k, 150 * SS - 140 * SS * k, 96 * SS + 90 * SS * k, 150 * SS + 140 * SS * k), 190, 350, fill=(92, 56, 132), width=3 * SS)
    out["coral_fan"] = finish(im)

    for name, ph, col in (("seaweed_a", 0.0, (46, 150, 120)), ("seaweed_b", 1.7, (60, 130, 90))):
        im = canvas(96, 256)
        d = ImageDraw.Draw(im)
        for off, hgt in ((-14, 240), (12, 200)):
            pts = []
            for i in range(25):
                t = i / 24
                x = 48 * SS + off * SS + math.sin(t * 6 + ph) * 12 * SS * t
                y = 254 * SS - t * hgt * SS
                pts.append((x, y))
            for i in range(len(pts) - 1):
                w = (10 - 7 * i / 24) * SS
                tube(d, pts[i], pts[i + 1], w, w * .9, col, (14, 40, 36))
            for i in range(len(pts) - 1):
                d.line((pts[i], pts[i + 1]), fill=tuple(min(255, v + 60) for v in col), width=2 * SS)
        out[name] = finish(im)

    im = canvas(128, 96)                                               # đá nhỏ
    d = ImageDraw.Draw(im)
    d.polygon([(8 * SS, 94 * SS), (20 * SS, 40 * SS), (60 * SS, 14 * SS), (104 * SS, 30 * SS), (122 * SS, 94 * SS)], fill=(74, 82, 104), outline=(22, 24, 38), width=5 * SS)
    d.polygon([(26 * SS, 44 * SS), (60 * SS, 20 * SS), (100 * SS, 34 * SS), (64 * SS, 34 * SS)], fill=(122, 200, 176))
    d.line((60 * SS, 40 * SS, 72 * SS, 92 * SS), fill=(40, 44, 64), width=4 * SS)
    out["rock_small"] = finish(im)

    im = canvas(96, 128)                                               # cụm tinh thể đột biến
    glow = canvas(96, 128)
    ImageDraw.Draw(glow).ellipse((6 * SS, 40 * SS, 90 * SS, 130 * SS), fill=(80, 255, 140, 110))
    im.alpha_composite(glow.filter(ImageFilter.GaussianBlur(12 * SS)))
    d = ImageDraw.Draw(im)
    for x, hgt, w, lean in ((30, 80, 12, -10), (50, 118, 15, 2), (70, 70, 11, 12)):
        b = 124 * SS
        pts = [(x * SS - w * SS, b), (x * SS + lean * SS - w * SS * .5, b - hgt * SS * .85), (x * SS + lean * SS, b - hgt * SS), (x * SS + lean * SS + w * SS * .5, b - hgt * SS * .85), (x * SS + w * SS, b)]
        d.polygon(pts, fill=(70, 220, 130), outline=(14, 50, 36), width=4 * SS)
        d.polygon([pts[2], pts[3], (x * SS + w * SS * .3, b - 8 * SS)], fill=(190, 255, 210))
    out["crystal_green"] = finish(im)

    im = canvas(128, 64)                                               # cụm sò + vỏ ốc (sàn)
    d = ImageDraw.Draw(im)
    for cx, w, col in ((34, 26, (214, 170, 150)), (78, 20, (190, 140, 170)), (104, 14, (220, 196, 170))):
        x0, x1, y1 = (cx - w) * SS, (cx + w) * SS, 62 * SS
        d.pieslice((x0, y1 - w * 2 * SS * .8, x1, y1 + w * 2 * SS * .8), 180, 360, fill=col, outline=O, width=4 * SS)
        for k in range(-2, 3):
            d.line((cx * SS, y1 - 2 * SS, cx * SS + k * w * .42 * SS, y1 - w * 1.45 * SS), fill=tuple(v - 50 for v in col), width=2 * SS)
    out["shells"] = finish(im)

    im = canvas(96, 88)                                                # sao biển bám trên đá (sàn)
    d = ImageDraw.Draw(im)
    cx, cy = 48 * SS, 50 * SS
    pts = []
    for i in range(10):
        r = (38 if i % 2 == 0 else 16) * SS
        a = -math.pi / 2 + .25 + i * math.pi / 5
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r * .92))
    d.polygon(pts, fill=(232, 118, 58), outline=O, width=5 * SS)
    for i in range(0, 10, 2):                                          # gân sáng giữa mỗi cánh
        a = -math.pi / 2 + .25 + i * math.pi / 5
        d.line((cx, cy, cx + math.cos(a) * 28 * SS, cy + math.sin(a) * 28 * SS * .92), fill=(255, 176, 110), width=5 * SS)
    d.ellipse((cx - 7 * SS, cy - 7 * SS, cx + 7 * SS, cy + 7 * SS), fill=(255, 196, 130), outline=(180, 80, 40), width=2 * SS)
    out["starfish"] = finish(im)

    im = canvas(128, 112)                                              # hải quỳ (sàn, phát sáng nhẹ)
    glow = canvas(128, 112)
    ImageDraw.Draw(glow).ellipse((14 * SS, 10 * SS, 114 * SS, 100 * SS), fill=(255, 120, 200, 70))
    im.alpha_composite(glow.filter(ImageFilter.GaussianBlur(10 * SS)))
    d = ImageDraw.Draw(im)
    base = (64 * SS, 104 * SS)
    for i in range(9):
        a = math.pi * (.16 + .68 * i / 8)
        ln = (52 + 14 * math.sin(i * 2.3)) * SS
        tip = (base[0] + math.cos(a) * ln, base[1] - 22 * SS - math.sin(a) * ln)
        mid = (base[0] + math.cos(a) * ln * .5 + math.sin(i) * 6 * SS, base[1] - 22 * SS - math.sin(a) * ln * .55)
        tube(d, (base[0], base[1] - 20 * SS), mid, 7 * SS, 6 * SS, (236, 110, 170), O)
        tube(d, mid, tip, 6 * SS, 4 * SS, (236, 110, 170), O)
        d.ellipse((tip[0] - 5 * SS, tip[1] - 5 * SS, tip[0] + 5 * SS, tip[1] + 5 * SS), fill=(255, 220, 240))
    d.rounded_rectangle((40 * SS, 82 * SS, 88 * SS, 112 * SS), 10 * SS, fill=(150, 60, 110), outline=O, width=4 * SS)
    out["anemone"] = finish(im)

    im = canvas(96, 384)                                               # tảo bẹ cao 3 ô (sàn, lớp trước/sau)
    d = ImageDraw.Draw(im)
    pts = [(48 * SS + math.sin(t * 5) * 14 * SS * t, 382 * SS - t * 370 * SS) for t in np.linspace(0, 1, 40)]
    for i in range(len(pts) - 1):
        tube(d, pts[i], pts[i + 1], 6 * SS, 6 * SS, (52, 120, 84), (14, 40, 30))
    for i in range(3, 39, 4):                                         # lá
        x, y = pts[i]
        side = 1 if i % 8 == 3 else -1
        leaf = [(x, y), (x + side * 30 * SS, y - 18 * SS), (x + side * 40 * SS, y - 4 * SS), (x + side * 8 * SS, y + 10 * SS)]
        d.polygon(leaf, fill=(74, 150, 96), outline=(14, 40, 30), width=3 * SS)
        d.line((x, y + 2 * SS, x + side * 32 * SS, y - 8 * SS), fill=(120, 190, 130), width=2 * SS)
    out["kelp_tall"] = finish(im)

    # --- treo trên trần: tên bắt đầu bằng "hang_" → TilesetBuilder đặt pivot ở đỉnh ảnh
    im = canvas(96, 176)                                               # thạch nhũ
    d = ImageDraw.Draw(im)
    for x, ln, w in ((30, 150, 22), (60, 96, 16), (78, 60, 11)):
        pts = [((x - w) * SS, 0), ((x + w) * SS, 0), ((x + w * .35) * SS, ln * .55 * SS), (x * SS, ln * SS), ((x - w * .4) * SS, ln * .6 * SS)]
        d.polygon(pts, fill=(70, 78, 100), outline=(22, 24, 38), width=5 * SS)
        d.line(((x - w * .45) * SS, 6 * SS, (x - w * .15) * SS, ln * .55 * SS), fill=(118, 128, 152), width=4 * SS)
    out["hang_stalactite"] = finish(im)

    im = canvas(128, 224)                                              # rêu/rong rủ từ trần
    d = ImageDraw.Draw(im)
    for x0, ln, ph in ((22, 200, 0.0), (46, 140, 1.3), (70, 216, 2.1), (94, 120, .6), (110, 170, 2.8)):
        pts = [((x0 + math.sin(t * 7 + ph) * 7 * t) * SS, t * ln * SS) for t in np.linspace(0, 1, 18)]
        for i in range(len(pts) - 1):
            w = (6 - 4 * i / 17) * SS
            tube(d, pts[i], pts[i + 1], w, w * .9, (64, 156, 124), (12, 34, 32))
        for i in range(len(pts) - 1):
            d.line((pts[i], pts[i + 1]), fill=(120, 210, 170), width=2 * SS)
    d.rounded_rectangle((0, -20 * SS, 128 * SS, 16 * SS), 14 * SS, fill=(34, 96, 80), outline=(12, 34, 32), width=4 * SS)
    out["hang_moss"] = finish(im)
    return out


# ------------------------------------------------------------------ nền parallax (lặp ngang liền mạch)

def periodic(x, w, seed, terms):
    rng = random.Random(seed)
    v = np.zeros_like(x, dtype=np.float32)
    for k in range(1, terms + 1):
        v += rng.uniform(.3, 1) / k * np.sin(2 * math.pi * k * x / w + rng.uniform(0, math.tau))
    return v


def backgrounds():
    W, H = 2048, 1024
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    out = {}

    top, bot = c((18, 66, 104)), c((4, 14, 30))                       # lớp xa: nước sâu + luồng sáng
    t = (yy / H)[..., None]
    col = top * (1 - t) + bot * t
    rays = np.zeros((H, W), np.float32)
    for k, (x0, wdt, slope) in enumerate(((180, 70, .25), (520, 40, .22), (900, 110, .28), (1300, 55, .2), (1700, 90, .26))):
        xc = (xx - x0 - yy * slope) % W
        xc = np.minimum(xc, W - xc)
        rays += np.exp(-(xc / wdt) ** 2) * (1 - yy / H) ** 1.6 * (.5 + .1 * k % 3)
    col += rays[..., None] * c((60, 130, 160)) * .35
    out["bg_far"] = Image.fromarray(np.dstack([np.clip(col, 0, 255), np.full((H, W), 255, np.float32)]).astype(np.uint8), "RGBA")

    def ridge(seed, base, amp, color, haze, top_side=False):
        x = np.arange(W, dtype=np.float32)
        hline = base + amp * periodic(x, W, seed, 9)
        y = yy if not top_side else H - 1 - yy
        m = (y > H - hline[None, :]).astype(np.float32)
        m = gaussian_filter(m, 1.2)
        shade = (1 - .25 * np.clip((y - (H - hline[None, :])) / 220, 0, 1))[..., None]
        rgb = color * shade
        edge = (np.abs(y - (H - hline[None, :])) < 3) * 0.35
        rgb = rgb + edge[..., None] * haze
        return m, rgb

    m1, r1 = ridge(31, 300, 90, c((22, 50, 76)), c((40, 90, 120)))   # lớp giữa: vách đá xa, tương phản thấp
    m2, r2 = ridge(32, 210, 70, c((20, 46, 70)), c((40, 90, 120)), top_side=True)
    a = np.maximum(m1, m2)
    rgb = np.where((m1 >= m2)[..., None], r1, r2)
    out["bg_mid"] = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), a * 235]).astype(np.uint8), "RGBA")

    m1, r1 = ridge(41, 190, 70, c((10, 26, 42)), c((30, 70, 96)))     # lớp gần: bóng đá tối + rong
    m2, r2 = ridge(42, 140, 60, c((8, 22, 36)), c((30, 70, 96)), top_side=True)
    a = np.maximum(m1, m2)
    rgb = np.where((m1 >= m2)[..., None], r1, r2)
    near = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8), "RGBA")
    d = ImageDraw.Draw(near)
    rng = random.Random(7)
    x = np.arange(W, dtype=np.float32)
    ground = 190 + 70 * periodic(x, W, 41, 9)
    for _ in range(14):
        x0 = rng.randrange(0, W)
        y0 = H - ground[x0] + 10
        hgt = rng.randrange(120, 260)
        pts = [(x0 + math.sin(i / 3 + x0) * 10 * i / 12, y0 - hgt * i / 12) for i in range(13)]
        for dx in (-W, 0, W):
            d.line([(p[0] + dx, p[1]) for p in pts], fill=(14, 38, 44, 255), width=9, joint="curve")
    out["bg_near"] = near
    return out


# ------------------------------------------------------------------ xuất file + ảnh xem thử

def save(im, *parts):
    path = os.path.join(*parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)


def neighbor_mask(grid, x, y):
    h, w = len(grid), len(grid[0])
    m = 0
    for d, (dx, dy) in OFFS.items():
        nx, ny = x + dx, y + dy
        if not (0 <= nx < w and 0 <= ny < h) or grid[ny][nx] == grid[y][x]:   # ngoài biên coi như cùng loại (giống Rule Tile khi vẽ kín)
            m |= BITS[d]
    return reduce_mask(m)


def preview(tiles, var, spk, pipe, dec, bg):
    lay = [
        "RRRRRRRRRRRRRRRRRRRRRRRRRRRR",
        "RRRRRRRRRRRRRRRRRRRRRRRRRRRR",
        "RRRR.....RRRRRRR.......RRRRR",
        "RRR........RRRR.........RRRR",
        "RR...........RR...........RR",
        "SSS.......................WW",
        "SSS......R...............WWW",
        "SSS.....RRR.......R......WWW",
        "SSS....RRRRR....RRRR....WWWW",
        "RRRRRRRRRRRRR..RRRRRRRRRRRRR",
        "RRRRRRRRRRRRRRRRRRRRRRRRRRRR",
    ]
    grid = [list(r) for r in lay]
    h, w = len(grid), len(grid[0])
    P = 64                                                              # thu nhỏ còn 64 px/ô cho ảnh xem
    img = bg["bg_far"].resize((w * P, int(w * P / 2))).crop((0, 0, w * P, h * P))
    for k in ("bg_mid", "bg_near"):
        layer = bg[k].resize((w * P, int(w * P / 2)))
        img.alpha_composite(layer.crop((0, layer.height - h * P, w * P, layer.height)))
    names = {"R": "rock", "S": "station", "W": "wreck"}
    rng = random.Random(1)
    img.alpha_composite(pipe["pipe_h"].resize((P, P)), (5 * P, 2 * P))
    img.alpha_composite(pipe["pipe_broken_e"].resize((P, P)), (6 * P, 2 * P))
    for y in range(h):
        for x in range(w):
            ch = grid[y][x]
            if ch == ".":
                continue
            mat = names[ch]
            m = neighbor_mask(grid, x, y)
            tile = rng.choice([tiles[mat][255]] * 8 + var[mat]) if m == 255 else tiles[mat][m]   # trọng số giống Rule Tile
            img.alpha_composite(tile.resize((P, P), Image.LANCZOS), (x * P, y * P))
    def put(im, cx, by):
        s = im.resize((im.width * P // T, im.height * P // T), Image.LANCZOS)
        img.alpha_composite(s, (int(cx * P - s.width / 2), int(by * P - s.height)))
    put(dec["coral_branch"], 4.5, 9)
    put(dec["seaweed_a"], 15.5, 9)
    put(dec["crystal_green"], 21.5, 8)
    put(dec["coral_fan"], 11.5, 7)
    put(dec["rock_small"], 6.5, 8)
    put(dec["seaweed_b"], 18.5, 8)
    put(dec["shells"], 9.5, 7)
    put(dec["starfish"], 23.5, 9)
    put(dec["anemone"], 17.5, 8)
    def hang(im, cx, ty):
        s = im.resize((im.width * P // T, im.height * P // T), Image.LANCZOS)
        img.alpha_composite(s, (int(cx * P - s.width / 2), int(ty * P)))
    hang(dec["hang_stalactite"], 6.5, 3)
    hang(dec["hang_moss"], 18.5, 4)
    img.alpha_composite(spk["up"].resize((P, P)), (13 * P, 8 * P))
    img.alpha_composite(spk["up"].resize((P, P)), (14 * P, 8 * P))
    img.alpha_composite(spk["down"].resize((P, P)), (12 * P, 2 * P))
    img.alpha_composite(spk["down"].resize((P, P)), (13 * P, 2 * P))
    save(img, PREVIEW)


def main():
    sys.stdout.reconfigure(encoding="utf-8")   # console Windows mặc định cp1252
    tiles, var = {}, {}
    for mat in mats():
        folder = mat.name.capitalize()
        tiles[mat.name] = {}
        for m in BLOB_MASKS:
            im = render(mat, m)
            tiles[mat.name][m] = im
            save(im, TILES, folder, f"{mat.name}_{m:03d}.png")
        var[mat.name] = variants(mat, tiles[mat.name][255])
        for k, im in enumerate(var[mat.name]):
            save(im, TILES, folder, f"{mat.name}_255_v{k + 1}.png")
        print(f"{mat.name}: {len(BLOB_MASKS)} ô + {len(var[mat.name])} biến thể")
    spk = spikes()
    for k, im in spk.items():
        save(im, TILES, "Hazard", f"spikes_{k}.png")
    pipe = pipes()
    for k, im in pipe.items():
        save(im, TILES, "Pipe", f"{k}.png")
    dec = decor()
    for k, im in dec.items():
        save(im, ART, "Decor", f"{k}.png")
    bg = backgrounds()
    for k, im in bg.items():
        save(im, ART, "Backgrounds", f"{k}.png")
    preview(tiles, var, spk, pipe, dec, bg)
    print("Xong:", os.path.abspath(TILES), "| xem thử:", os.path.abspath(PREVIEW))


if __name__ == "__main__":
    main()
