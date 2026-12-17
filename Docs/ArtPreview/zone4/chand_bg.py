"""Đèn chùm nền (parallax) chi tiết, 360x470 px. Giữ nguyên vị trí 7 ngọc trai (cx+37k, 180+26(1-|k|/3.5)) để halo sáng khớp."""
import math
from PIL import Image, ImageDraw, ImageFilter

K = 2
def P(v): return int(round(v * K))
IRON_D = (22, 40, 44, 255); IRON = (52, 86, 90, 255); IRON_M = (84, 128, 128, 255); IRON_L = (140, 186, 182, 255); BRASS = (206, 190, 120, 255); BRASS_D = (120, 108, 64, 255)
CR_L = (226, 250, 250, 255); CR_M = (140, 214, 222, 255); CR_D = (76, 156, 176, 255); CR_X = (42, 100, 126, 255)

def poly(d, pts, fill): d.polygon([(P(x), P(y)) for x, y in pts], fill=fill)

def crystal(d, x, y, ln, wd):
    mid = y + ln * .4; bot = y + ln
    poly(d, [(x, y), (x - wd, mid), (x, mid + 1), ], CR_L); poly(d, [(x, y), (x, mid + 1), (x + wd, mid)], CR_M)
    poly(d, [(x - wd, mid), (x, mid + 1), (x, bot)], CR_M); poly(d, [(x, mid + 1), (x + wd, mid), (x, bot)], CR_X)
    poly(d, [(x - wd * .3, mid + .5), (x, mid + 1), (x, bot)], CR_D)
    d.line([(P(x - wd * .4), P(y + ln * .12)), (P(x - wd * .4), P(mid - 1))], fill=(255, 255, 255, 255), width=K)

def bez(p0, p1, p2, n=18):
    return [((1-t)**2*p0[0] + 2*(1-t)*t*p1[0] + t*t*p2[0], (1-t)**2*p0[1] + 2*(1-t)*t*p1[1] + t*t*p2[1]) for t in [i/n for i in range(n+1)]]

def scroll(d, pts, w=4):
    p = [(P(a), P(b)) for a, b in pts]
    d.line(p, fill=IRON_D, width=P(w + 2), joint='curve'); d.line(p, fill=IRON, width=P(w), joint='curve')
    d.line([(a - 1, b - 1) for a, b in p], fill=IRON_L, width=K, joint='curve')

def sphere(d, x, y, r, base=IRON, light=IRON_L):
    d.ellipse([P(x - r - 1), P(y - r - 1), P(x + r + 1), P(y + r + 1)], fill=IRON_D); d.ellipse([P(x - r), P(y - r), P(x + r), P(y + r)], fill=base)
    d.ellipse([P(x - r * .6), P(y - r * .7), P(x - r * .05), P(y - r * .1)], fill=light)

def make():
    w, h = 360, 470; cx = w // 2
    im = Image.new('RGBA', (w * K, h * K), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    # xích
    d.line([(P(cx), 0), (P(cx), P(176))], fill=IRON_D, width=P(6))
    for i, y in enumerate(range(4, 172, 19)):
        if i % 2: d.ellipse([P(cx - 3), P(y), P(cx + 3), P(y + 19)], outline=IRON_L, width=P(2.4)); d.line([(P(cx - 1), P(y + 2)), (P(cx - 1), P(y + 16))], fill=IRON_M, width=K)
        else: d.ellipse([P(cx - 7), P(y), P(cx + 7), P(y + 19)], outline=IRON_M, width=P(2.8)); d.ellipse([P(cx - 5.4), P(y + 1.6), P(cx + 5.4), P(y + 17.4)], outline=IRON_D, width=P(1))
    # mũ nối xích
    poly(d, [(cx - 12, 166), (cx + 12, 166), (cx + 20, 190), (cx - 20, 190)], IRON_D); poly(d, [(cx - 10, 168), (cx + 10, 168), (cx + 17, 188), (cx - 17, 188)], IRON)
    poly(d, [(cx - 10, 168), (cx - 4, 168), (cx - 9, 188), (cx - 17, 188)], IRON_L)
    d.rectangle([P(cx - 15), P(181), P(cx + 15), P(185)], fill=BRASS)
    # tay uốn từ cổ ra vành
    for k in (-3, -2, -1, 1, 2, 3):
        x = cx + k * 37; yy = 205 + 26 * (1 - abs(k) / 3.5)
        scroll(d, bez((cx + k * 3, 190), (cx + k * 26, 172 + abs(k) * 4), (x, yy + 14)), 4)
    # vành: dải trang trí
    box = [P(cx - 122), P(198), P(cx + 122), P(262)]
    d.ellipse(box, outline=IRON_D, width=P(13)); d.ellipse(box, outline=IRON, width=P(10))
    d.arc(box, 0, 180, fill=IRON_L, width=P(3)); d.arc([P(cx - 118), P(202), P(cx + 118), P(258)], 200, 340, fill=IRON_M, width=P(2))
    for a in range(0, 360, 20):   # đinh tán đồng
        x = cx + 122 * math.cos(math.radians(a)); y = 230 + 31 * math.sin(math.radians(a))
        if math.sin(math.radians(a)) > -.2: d.ellipse([P(x - 2.4), P(y - 2.4), P(x + 2.4), P(y + 2.4)], fill=BRASS); d.point((P(x - 1), P(y - 1)), fill=(255, 250, 210, 255))
    # chén nến + ngọc trai
    for k in range(-3, 4):
        x = cx + k * 37; yy = 205 + 26 * (1 - abs(k) / 3.5)
        d.line([(P(x), P(yy + 8)), (P(x), P(yy - 14))], fill=IRON_D, width=P(6)); d.line([(P(x), P(yy + 8)), (P(x), P(yy - 14))], fill=IRON_M, width=P(3.4))
        poly(d, [(x - 13, yy - 16), (x + 13, yy - 16), (x + 8, yy - 6), (x - 8, yy - 6)], BRASS_D); poly(d, [(x - 12, yy - 16), (x + 12, yy - 16), (x + 10, yy - 13), (x - 10, yy - 13)], BRASS)
        d.ellipse([P(x - 13), P(yy - 38), P(x + 13), P(yy - 12)], fill=IRON_D)                     # viền tối
        d.ellipse([P(x - 11), P(yy - 36), P(x + 11), P(yy - 14)], fill=(210, 252, 246, 255))
        d.ellipse([P(x - 6), P(yy - 32), P(x + 6), P(yy - 21)], fill=(244, 255, 252, 255))
        d.ellipse([P(x - 8.6), P(yy - 33.5), P(x - 3), P(yy - 28)], fill=(255, 255, 255, 255))
        d.arc([P(x - 11), P(yy - 36), P(x + 11), P(yy - 14)], 20, 160, fill=(120, 208, 200, 255), width=P(1.6))
    # giọt pha lê quanh mép vành + dây hạt
    n = 22; pts = []
    for i in range(n):
        a = math.pi * (i + .5) / n          # nửa trước (phía dưới) của vành
        x = cx + 122 * math.cos(a); y = 230 + 31 * math.sin(a)
        pts.append((x, y))
    for i, (x, y) in enumerate(pts):
        crystal(d, x, y + 4, 18 + 10 * math.sin(math.pi * (i + .5) / n) + (5 if i % 2 else 0), 4.2)
    for (xa, ya), (xb, yb) in zip(pts, pts[1:]):
        for t in (.33, .66):
            bx, by = xa + (xb - xa) * t, ya + (yb - ya) * t + 3
            d.ellipse([P(bx - 1.6), P(by - 1.6), P(bx + 1.6), P(by + 1.6)], fill=CR_M); d.point((P(bx - .6), P(by - .6)), fill=(255, 255, 255, 255))
    # cột giữa phía dưới: nón + cầu + giọt lớn
    poly(d, [(cx - 22, 262), (cx + 22, 262), (cx + 7, 318), (cx - 7, 318)], IRON_D); poly(d, [(cx - 19, 263), (cx + 19, 263), (cx + 5.5, 316), (cx - 5.5, 316)], IRON)
    poly(d, [(cx - 19, 263), (cx - 11, 263), (cx - 5, 316), (cx - 5.5, 316)], IRON_L)
    for yv in (276, 292, 306): d.line([(P(cx - 14 + (yv - 270) * .28), P(yv)), (P(cx + 14 - (yv - 270) * .28), P(yv))], fill=BRASS_D, width=K)
    sphere(d, cx, 330, 15, IRON_M, IRON_L); d.ellipse([P(cx - 15), P(328), P(cx + 15), P(332)], outline=BRASS, width=K)
    crystal(d, cx, 344, 78, 11)
    sphere(d, cx, 346, 3.6, BRASS, (255, 250, 210, 255))
    # viền tối ngoài toàn bộ để nổi trên nền sáng
    a = im.getchannel('A'); edge = a.filter(ImageFilter.MaxFilter(K * 2 + 1)).point(lambda v: 255 if v > 40 else 0)
    out = Image.new('RGBA', im.size, (10, 22, 26, 255)); out.putalpha(edge); out.alpha_composite(im)
    return out.resize((w, h), Image.LANCZOS)

if __name__ == '__main__':
    import sys
    make().save(sys.argv[1])
