"""Ảnh cho hiệu ứng hết oxy (cảnh báo bộ giáp + bình khí cạn). Chạy: python gen_oxy_warning.py [thư mục xuất]
Kích thước theo khung 1920x1080. Cần font Windows (Segoe UI Black) để vẽ chữ thành ảnh."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "../../../Assets/_Project/Art/UI/OxygenWarning")
K, S = 1.5, 4                 # đơn vị thiết kế (khung 1280x720) -> 1920x1080; vẽ to S lần cho mịn
BW, BH = 440, 120             # ô huy hiệu + chữ (đơn vị thiết kế)
RED, DARK, WHITE = (255, 62, 74), (24, 4, 12), (255, 244, 240)
FONT = "C:/Windows/Fonts/seguibl.ttf"


def save(im, name):
    im.save(os.path.join(OUT, name + ".png"))


def solid(mask, color):
    im = Image.new("RGBA", mask.size, color + (0,))
    im.putalpha(mask)
    return im


def L8(a):
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "L")


def smooth(a, b, x):
    u = np.clip((x - a) / (b - a), 0, 1)
    return u * u * (3 - 2 * u)


# ---------------------------------------------------------------- phủ màn hình
def screen():
    w, h = 960, 540
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dist = np.sqrt(((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)

    def noise(seed, scale):
        rng = np.random.default_rng(seed)
        g = (rng.random((h // scale + 3, w // scale + 3)) * 255).astype(np.uint8)
        return np.asarray(Image.fromarray(g).resize((w, h), Image.BICUBIC), np.float32) / 255

    fog = noise(11, 52) * .6 + noise(12, 16) * .4
    save(solid(L8(smooth(.88, 1.38, dist) * np.clip((fog - .28) * 2.2, 0, 1) * 255), (215, 235, 245)), "fog")
    save(solid(L8(smooth(.95, 1.4, dist) * 128), (10, 0, 6)), "dark")
    save(solid(L8(smooth(.78, 1.35, dist) * 87), (255, 30, 40)), "red")


class Pen:
    """Vẽ trong toạ độ thiết kế."""

    def __init__(self, w, h):
        self.size = (w, h)
        self.im = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def E(self, cx, cy, rx, ry=None, **kw):
        ry = rx if ry is None else ry
        if "width" in kw:
            kw["width"] = int(kw["width"] * S)
        self.d.ellipse(((cx - rx) * S, (cy - ry) * S, (cx + rx) * S, (cy + ry) * S), **kw)

    def R(self, x0, y0, x1, y1, r, **kw):
        if "width" in kw:
            kw["width"] = int(kw["width"] * S)
        self.d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), radius=r * S, **kw)

    def L(self, pts, fill, w):
        self.d.line([(x * S, y * S) for x, y in pts], fill=fill, width=int(w * S), joint="curve")
        for x, y in (pts[0], pts[-1]):
            self.E(x, y, w / 2, fill=fill)

    def out(self):
        return self.im.resize((int(self.size[0] * K), int(self.size[1] * K)), Image.LANCZOS)


def frame_parts():
    p = Pen(64, 64)                                   # viền mảnh, cắt 9 mảnh
    p.R(1, 1, 63, 63, 26, outline=(255, 62, 74, 255), width=3)
    save(p.out(), "frame")
    p = Pen(100, 100)                                 # góc trên-trái, góc khác lật lại
    p.L([(8, 92), (8, 8), (92, 8)], (255, 62, 74, 255), 8)
    save(p.out(), "corner")
    p = Pen(24, 54)                                   # mũi tên bên trái, bên phải lật lại
    p.L([(5, 5), (19, 27), (5, 49)], (255, 80, 80, 255), 6)
    save(p.out(), "chevron")
    p = Pen(130, 64)                                  # một nhịp tim, lặp ngang
    pts = []
    for x in range(0, 131, 2):
        u = x / 130
        pts.append((x, 42 - 26 * math.exp(-((u - .5) / .03) ** 2) + 12 * math.exp(-((u - .57) / .025) ** 2)))
    p.L(pts, (255, 90, 90, 235), 3)
    save(p.out(), "heartbeat")


# ---------------------------------------------------------------- bình khí cạn
def tank():
    p = Pen(BW, BH)
    x = 46
    p.R(x - 10, 14, x + 10, 28, 3, fill=(170, 182, 196), outline=DARK, width=3)
    p.L([(x - 17, 18), (x + 17, 18)], DARK, 8)
    p.L([(x - 15, 18), (x + 15, 18)], (208, 218, 228), 3)
    p.R(x - 25, 27, x + 25, 108, 20, fill=(96, 116, 136), outline=DARK, width=4)
    p.R(x - 25, 27, x + 25, 108, 20, outline=(225, 238, 248), width=1.5)
    p.R(x - 14, 42, x + 14, 96, 6, fill=(14, 20, 28), outline=DARK, width=2)
    p.R(x - 10, 84, x + 10, 92, 2, fill=(110, 24, 32))
    for k in range(3):
        p.R(x - 10, 46 + k * 12, x + 10, 54 + k * 12, 2, outline=(80, 94, 108), width=1.5)
    body = p.out()
    save(body, "tank")
    b = Pen(BW, BH)
    b.R(x - 10, 84, x + 10, 92, 2, fill=RED)
    save(b.out(), "tank_bar")

    g = Pen(BW, BH)                                   # đồng hồ áp suất
    g.E(76, 78, 22, fill=WHITE, outline=DARK, width=4)
    g.d.pieslice(((76 - 16) * S, (78 - 16) * S, (76 + 16) * S, (78 + 16) * S), 135, 195, fill=RED)
    g.E(76, 78, 9, fill=WHITE)
    gauge = g.out()
    save(gauge, "gauge")
    n = Pen(40, 40)                                   # kim chỉ sang phải, xoay quanh tâm
    n.L([(20, 20), (35, 20)], DARK, 3.5)
    n.E(20, 20, 4, fill=DARK)
    save(n.out(), "needle")

    both = Image.alpha_composite(body, gauge)
    halo = both.getchannel("A").filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(10))
    save(solid(halo, RED), "icon_glow")


# ---------------------------------------------------------------- chữ HẾT OXY
def words():
    size = (int(BW * K), int(BH * K))
    f = ImageFont.truetype(FONT, int(54 * K))
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).text((122 * K, 56 * K), "HẾT OXY", font=f, fill=255, anchor="lm")
    thick = m.filter(ImageFilter.MaxFilter(13))
    save(solid(thick.filter(ImageFilter.GaussianBlur(13)), (255, 30, 50)), "text_glow")
    out = solid(thick, DARK)
    ys = np.linspace(0, 1, size[1])
    top, bottom = np.array((255, 252, 248.)), np.array((255, 70, 70.))
    u = np.clip((ys - .38) / .32, 0, 1)[:, None]
    grad = Image.fromarray(np.repeat((top * (1 - u) + bottom * u)[:, None, :], size[0], 1).astype(np.uint8), "RGB").convert("RGBA")
    grad.putalpha(m)
    out.alpha_composite(grad)
    save(out, "text")
    save(solid(m, (255, 255, 255)), "text_mask")      # nhuộm màu khi giật hình
    width = 122 + f.getlength("HẾT OXY") / K
    offset = ((1280 - width) // 2 - 6 + BW / 2 - 640) * K
    print("badge x offset from centre:", offset)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    screen()
    frame_parts()
    tank()
    words()
