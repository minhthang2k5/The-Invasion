"""Ảnh cho menu chính "biển sâu" (UI-MENU-01). Chạy: python gen_menu_ocean.py [thư mục xuất]
Toạ độ theo khung 1920x1080, gốc ở góc trên trái. Cần font Windows (Constantia) để vẽ chữ thành ảnh."""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

W, H, CX, S = 1920, 1080, 960, 4
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../../Assets/_Project/Art/UI/MenuOcean")
ITEMS = [("continue", "Tiếp tục"), ("newgame", "Chơi mới"), ("settings", "Cài đặt"),
         ("controls", "Điều khiển"), ("credits", "Danh đề"), ("quit", "Thoát")]
FONT = "C:/Windows/Fonts/constan.ttf"
YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)


def font(size):
    return ImageFont.truetype(FONT, size)


def L(a):
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "L")


def solid(mask, color, alpha=1.0):
    im = Image.new("RGBA", mask.size, color + (0,))
    im.putalpha(mask.point(lambda v: min(255, int(v * alpha))))
    return im


def paint(img, mask, color, alpha=1.0, blur=0):
    if blur:
        mask = mask.filter(ImageFilter.GaussianBlur(blur))
    img.alpha_composite(solid(mask, color, alpha))


def save(img, name):
    img.save(os.path.join(OUT, name + ".png"))


def noise(seed, scale, w=W, h=H, tile_x=False):
    rng = np.random.default_rng(seed)
    gw, gh = (w // scale if tile_x else w // scale + 2), h // scale + 2
    grid = rng.random((gh, gw))
    if tile_x:
        grid = np.concatenate([grid[:, -3:], grid, grid[:, :3]], axis=1)
        cell = w / gw
        big = Image.fromarray((grid * 255).astype(np.uint8)).resize((int(round((gw + 6) * cell)), h), Image.BICUBIC)
        x0 = int(round(3 * cell))
        return np.asarray(big.crop((x0, 0, x0 + w, h)), np.float32) / 255
    return np.asarray(Image.fromarray((grid * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC), np.float32) / 255


# ---------------------------------------------------------------- nền
def background():
    stops = [(0, (70, 165, 195)), (0.25, (22, 100, 145)), (0.6, (6, 45, 84)), (1, (1, 9, 24))]
    ys = np.linspace(0, 1, 512)
    col = np.stack([np.interp(ys, [s[0] for s in stops], [s[1][i] for s in stops]) for i in range(3)], axis=1)
    save(Image.fromarray(np.repeat(col[:, None, :], 8, axis=1).astype(np.uint8), "RGB").convert("RGBA"), "bg")
    n = noise(63, 240) * 0.65 + noise(64, 90) * 0.35
    save(solid(L(np.clip((n - 0.38) * 2.2, 0, 1) * 55), (80, 160, 195)).resize((960, 540), Image.LANCZOS), "haze")


def rays(seed, name):
    r = random.Random(seed)
    layer = Image.new("L", (W, H), 0)
    for _ in range(9):
        x, width = CX + r.uniform(-820, 820), r.uniform(25, 90)
        lean = (x - CX) * r.uniform(0.15, 0.4)
        one = Image.new("L", (W, H), 0)
        ImageDraw.Draw(one).polygon([(x - width / 2, -20), (x + width / 2, -20), (x + lean + width, H * 0.86), (x + lean - width, H * 0.86)],
                                    fill=int(r.uniform(0.4, 1) * 135))
        layer = ImageChops.add(layer, one)
    fade = np.linspace(1, 0, H)[:, None] ** 1.2
    layer = L(np.asarray(layer.filter(ImageFilter.GaussianBlur(22)), np.float32) * fade)
    save(solid(layer, (190, 240, 245)).resize((960, 540), Image.LANCZOS), name)


def caustic(seed, name):
    """Vân nước: lặp được theo chiều ngang, mờ dần xuống dưới."""
    a, b = noise(seed, 64, 1024, 256, True), noise(seed + 1, 42, 1024, 256, True)
    net = np.clip(1 - np.abs(a - b) * 7, 0, 1) ** 2.2
    fade = np.clip(1 - np.arange(256)[:, None] / 250, 0, 1)
    save(solid(L(net * fade * 110), (190, 245, 245)), name)


def vignette():
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = np.sqrt(((XX - CX) / (W * 0.56)) ** 2 + ((YY - H * 0.47) / (H * 0.70)) ** 2)
    paint(img, L(np.clip((d - 0.45) / 0.65, 0, 1) ** 1.3 * 255 * 0.8), (0, 0, 0))
    for y, rx, ry, col in ((300, 700, 260, (2, 16, 34)), (780, 300, 260, (1, 10, 24))):  # tối nhẹ sau chữ
        paint(img, L(np.exp(-(((XX - CX) / rx) ** 2 + ((YY - y) / ry) ** 2) * 2.2) * 150), col)
    save(img.resize((960, 540), Image.LANCZOS), "vignette")


# ---------------------------------------------------------------- hoa văn, tên game
class Pen:
    def __init__(self):
        self.im = Image.new("L", (W * S, H * S), 0)
        self.d = ImageDraw.Draw(self.im)

    def stroke(self, pts, w0, w1=None):
        w1 = w0 if w1 is None else w1
        for i in range(len(pts) - 1):
            (x0, y0), (x1, y1) = pts[i], pts[i + 1]
            n = max(1, int(math.hypot(x1 - x0, y1 - y0) * S / 2))
            for k in range(n + 1):
                t = (i + k / n) / (len(pts) - 1)
                r = (w0 + (w1 - w0) * t) * S / 2
                x, y = (x0 + (x1 - x0) * k / n) * S, (y0 + (y1 - y0) * k / n) * S
                self.d.ellipse((x - r, y - r, x + r, y + r), fill=255)

    def bezier(self, p0, p1, p2, p3, w0, w1=None):
        pts = []
        for i in range(25):
            t = i / 24
            u = 1 - t
            pts.append(tuple(u**3 * p0[k] + 3 * u * u * t * p1[k] + 3 * u * t * t * p2[k] + t**3 * p3[k] for k in (0, 1)))
        self.stroke(pts, w0, w1)

    def curl(self, x, y, r, start, turns, w, direction=1):
        pts = []
        for i in range(60):
            t = i / 59
            a = math.radians(start) + direction * t * turns * 2 * math.pi
            rr = r * (1 - 0.72 * t)
            pts.append((x + math.cos(a) * rr, y + math.sin(a) * rr))
        self.stroke(pts, w, w * 0.45)

    def dot(self, x, y, r):
        self.d.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), fill=255)

    def poly(self, pts):
        self.d.polygon([(x * S, y * S) for x, y in pts], fill=255)

    def mask(self):
        return self.im.resize((W, H), Image.LANCZOS)


def lay(img, mask, color, glow_color, radius, strength):
    paint(img, mask.filter(ImageFilter.GaussianBlur(radius)), glow_color, strength)
    paint(img, mask, color)


def top_orn(p):
    y = 172
    p.bezier((CX, y), (CX - 90, y - 34), (CX - 190, y + 30), (CX - 300, y), 7, 4)
    p.curl(CX - 300, y - 17, 17, 90, 1.3, 5, 1)
    p.curl(CX - 72, y - 30, 16, 110, 1.4, 4, 1)
    p.curl(CX - 190, y + 24, 14, 270, 1.3, 4, -1)
    for k, s in enumerate((9, 6, 4)):
        p.dot(CX - 342 - k * 24, y - 6, s / 2)
    p.dot(CX, y - 16, 9)


def bottom_orn(p):
    y = 420
    p.bezier((CX - 40, y + 6), (CX - 170, y + 66), (CX - 300, y - 40), (CX - 470, y + 4), 9, 4)
    p.curl(CX - 470, y - 22, 26, 90, 1.5, 6, 1)
    p.curl(CX - 320, y - 8, 22, 120, 1.4, 5, 1)
    p.curl(CX - 118, y + 50, 26, 270, 1.6, 6, -1)
    p.bezier((CX - 4, y + 82), (CX - 30, y + 46), (CX - 80, y + 26), (CX - 150, y + 24), 8, 2)
    p.curl(CX - 36, y + 8, 24, 60, 1.6, 6, 1)
    p.curl(CX - 250, y + 6, 14, 300, 1.2, 4, -1)
    p.dot(CX, y + 26, 16)
    p.dot(CX, y + 100, 7)


def title():
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    for orn in (top_orn, bottom_orn):  # vẽ nửa trái rồi lật
        pen = Pen()
        orn(pen)
        m = pen.mask()
        lay(img, ImageChops.lighter(m, m.transpose(Image.FLIP_LEFT_RIGHT)), (225, 250, 255), (90, 200, 235), 11, 1.6)
    mask = Image.new("L", (W, H), 0)
    d, f = ImageDraw.Draw(mask), font(172)
    widths = [d.textlength(c, font=f) for c in "THE INVASION"]
    x = CX - (sum(widths) + 6 * 11) / 2
    for c, w in zip("THE INVASION", widths):
        d.text((x, 368), c, font=f, fill=255, anchor="ls")
        x += w + 6
    paint(img, mask.filter(ImageFilter.GaussianBlur(14)), (0, 0, 0), 1.4)
    paint(img, mask.filter(ImageFilter.GaussianBlur(30)), (80, 185, 230), 1.5)
    lay(img, mask, (240, 252, 255), (80, 185, 230), 8, 1.3)
    save(img.crop((240, 80, 1680, 560)), "title")                       # tâm (960, 320)
    save(solid(mask.filter(ImageFilter.GaussianBlur(22)), (90, 200, 245), 1.3).crop((240, 80, 1680, 560)), "title_halo")


# ---------------------------------------------------------------- chữ menu (chữ đầu to, còn lại hoa nhỏ)
def labels():
    for key, text in ITEMS:
        mask = Image.new("L", (440, 90), 0)
        d = ImageDraw.Draw(mask)
        chars = [(c.upper(), font(46 if i == 0 else 36)) for i, c in enumerate(text)]
        widths = [d.textlength(c, font=f) for c, f in chars]
        x = 220 - (sum(widths) + 1.5 * (len(chars) - 1)) / 2
        for (c, f), w in zip(chars, widths):
            d.text((x, 60), c, font=f, fill=255, anchor="ls")           # đường chân chữ cách tâm ảnh 15 px
            x += w + 1.5
        img = Image.new("RGBA", mask.size, (0, 0, 0, 0))
        paint(img, mask.filter(ImageFilter.GaussianBlur(5)), (0, 0, 0), 2.0)
        paint(img, mask, (255, 255, 255))
        save(img, "label_" + key)
        save(solid(mask.filter(ImageFilter.GaussianBlur(10)), (80, 190, 235), 1.7), "glow_" + key)
        print(key, "width", round(sum(widths) + 1.5 * (len(chars) - 1)))


def marker():
    pen = Pen()
    x, y = 60, 40
    pen.bezier((x + 26, y), (x + 10, y - 16), (x - 8, y - 12), (x - 16, y), 4)
    pen.bezier((x + 26, y), (x + 10, y + 16), (x - 8, y + 12), (x - 16, y), 4)
    pen.poly([(x - 14, y), (x - 32, y - 13), (x - 27, y), (x - 32, y + 13)])
    pen.dot(x + 14, y - 2, 3)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    lay(img, pen.mask(), (245, 253, 255), (80, 190, 235), 8, 1.6)
    save(img.crop((0, 0, 120, 80)), "marker")                            # tâm trùng điểm (x, y)


def footer():
    pen = Pen()
    x, y = 40, 30
    pen.stroke([(x, y - 16), (x - 10, y + 2)], 3)
    pen.stroke([(x, y - 16), (x + 10, y + 2)], 3)
    pen.curl(x, y + 2, 10, 0, 0.5, 3)
    pen.curl(x + 46, y, 14, 0, 1.6, 3)
    for k in range(5):
        a = -math.pi / 2 + k * 2 * math.pi / 5
        pen.stroke([(x + 92, y), (x + 92 + 16 * math.cos(a), y + 16 * math.sin(a))], 7, 2)
    pen.poly([(x + 138, y - 17), (x + 148, y), (x + 138, y + 17), (x + 128, y)])
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    lay(img, pen.mask(), (185, 225, 238), (185, 225, 238), 6, 0.8)
    save(img.crop((0, 0, 210, 60)), "footer_icons")


# ---------------------------------------------------------------- cá mập, đàn cá, bong bóng
def smooth(pts, n=14):
    out = []
    for i in range(len(pts)):
        p0, p1, p2, p3 = (pts[(i + k - 1) % len(pts)] for k in range(4))
        for j in range(n):
            t = j / n
            out.append(tuple(0.5 * (2 * p1[k] + (p2[k] - p0[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t * t
                                    + (3 * p1[k] - p0[k] - 3 * p2[k] + p3[k]) * t ** 3) for k in (0, 1)))
    return out


def shark():
    """Bóng đen cá mập quay đầu sang trái."""
    m = Image.new("L", (W * 2, H * 2), 0)
    d = ImageDraw.Draw(m)

    def shape(pts, n=14):
        d.polygon([(x * 2, y * 2) for x, y in smooth(pts, n)], fill=255)

    shape([(120, 590), (230, 535), (420, 480), (660, 452), (940, 448), (1200, 490), (1430, 560), (1590, 598), (1650, 616),
           (1590, 640), (1420, 664), (1200, 718), (950, 762), (700, 760), (520, 730), (430, 712), (330, 700), (262, 668),
           (360, 652), (430, 640), (300, 622), (190, 612)])
    shape([(780, 466), (900, 350), (1035, 258), (1066, 254), (1042, 330), (1052, 420), (1105, 476), (940, 462)], 8)
    shape([(750, 720), (850, 838), (995, 948), (1022, 946), (978, 860), (958, 755), (870, 736)], 8)
    shape([(1560, 604), (1665, 515), (1800, 362), (1842, 352), (1808, 470), (1738, 590), (1718, 622), (1766, 695),
           (1808, 800), (1780, 798), (1682, 704), (1590, 648)], 8)
    shape([(1255, 508), (1318, 452), (1374, 446), (1362, 490), (1374, 532)], 8)
    shape([(1270, 700), (1330, 750), (1390, 752), (1370, 706), (1375, 672)], 8)
    for k in range(7):  # răng
        x, y = 232 + k * 29, 608 + k * 4.8
        d.polygon([(x * 2, y * 2), ((x + 17) * 2, (y + 3) * 2), ((x + 8) * 2, (y + 22 - k) * 2)], fill=255)
        y = 672 - k * 3.6
        d.polygon([((x + 30) * 2, y * 2), ((x + 47) * 2, (y - 3) * 2), ((x + 37) * 2, (y - 22) * 2)], fill=255)
    mask = m.resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(2))
    gill = Image.new("L", (W, H), 0)
    g = ImageDraw.Draw(gill)
    for k in range(5):
        x = 640 + k * 36
        g.arc((x - 60, 540, x + 22, 690), -48, 48, fill=255, width=6)
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    paint(img, mask, (1, 7, 16), 0.94)
    rim = ImageChops.subtract(mask, ImageChops.offset(mask.filter(ImageFilter.GaussianBlur(4)), 0, 11))
    paint(img, rim, (120, 205, 232), 0.5)
    paint(img, gill, (70, 140, 175), 0.32, 1.5)
    crop = img.crop((100, 240, 1860, 970))
    crop = crop.resize((1140, int(730 * 1140 / 1760)), Image.LANCZOS)
    save(crop, "shark")
    print("shark", crop.size)


def school(name, cx, cy, n, rx, ry, size, way, color, alpha, seed):
    r = random.Random(seed)
    fish = [(r.gauss(0, rx), r.gauss(0, ry), size * r.uniform(0.6, 1.25)) for _ in range(n)]
    half_w = int(max(abs(x) + s for x, _, s in fish)) + 8
    half_h = int(max(abs(y) + s for _, y, s in fish)) + 8
    m = Image.new("L", (half_w * 4, half_h * 4), 0)
    d = ImageDraw.Draw(m)
    for x, y, s in fish:
        x, y, s = (x + half_w) * 2, (y + half_h) * 2, s * 2
        d.polygon([(x + way * s, y), (x + way * s * 0.35, y - s * 0.34), (x - way * s * 0.45, y - s * 0.1),
                   (x - way * s, y - s * 0.42), (x - way * s * 0.82, y), (x - way * s, y + s * 0.42),
                   (x - way * s * 0.45, y + s * 0.1), (x + way * s * 0.35, y + s * 0.34)], fill=255)
    m = m.resize((half_w * 2, half_h * 2), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1))
    save(solid(m, color, alpha), name)
    print(name, m.size)


def bubble():
    im = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((6, 6, 122, 122), outline=(185, 235, 245, 230), width=9, fill=(185, 235, 245, 34))
    d.ellipse((34, 30, 54, 50), fill=(255, 255, 255, 220))
    save(im.resize((64, 64), Image.LANCZOS), "bubble")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    background()
    rays(23, "rays_a")
    rays(57, "rays_b")
    caustic(61, "caustic_a")
    caustic(71, "caustic_b")
    vignette()
    title()
    labels()
    marker()
    footer()
    shark()
    school("school_a", 1650, 420, 80, 110, 55, 12, -1, (3, 34, 62), 0.85, 8)
    school("school_b", 280, 880, 40, 95, 38, 15, 1, (2, 20, 40), 0.9, 9)
    school("school_c", 900, 190, 34, 110, 30, 8, 1, (10, 70, 105), 0.7, 10)
    bubble()
