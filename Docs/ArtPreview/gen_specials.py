"""Icon 6 vật phẩm đặc biệt gắn vào ô trang bị của súng / giáp (MEC-08). Cùng kiểu gen_items.py: viền đậm, tô chuyển màu, quầng sáng.
Chạy: python Docs/ArtPreview/gen_specials.py   (cần Pillow, numpy) -> Assets/_Project/Art/Items/special_*.png (128x128)"""
import math, os
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

K = 4
N = 128 * K
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Art', 'Items')
O = (22, 20, 34)
YY, XX = np.mgrid[0:N, 0:N].astype(np.float32) / K

def sc(p): return [(x * K, y * K) for x, y in p]
def mask(): return Image.new('L', (N, N), 0)
def poly(p):
    m = mask(); ImageDraw.Draw(m).polygon(sc(p), fill=255); return m
def ell(x0, y0, x1, y1):
    m = mask(); ImageDraw.Draw(m).ellipse([v * K for v in (x0, y0, x1, y1)], fill=255); return m
def stroke(p, w):
    m = mask(); d = ImageDraw.Draw(m); d.line(sc(p), fill=255, width=int(w * K), joint='curve')
    for x, y in (p[0], p[-1]): d.ellipse([(x - w / 2) * K, (y - w / 2) * K, (x + w / 2) * K, (y + w / 2) * K], fill=255)
    return m
def grow(m, r): return m.filter(ImageFilter.MaxFilter(int(r * K) * 2 + 1))
def lin(c0, c1, p0, p1):
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    t = np.clip(((XX - p0[0]) * dx + (YY - p0[1]) * dy) / (dx * dx + dy * dy), 0, 1)[..., None]
    a = np.array(c0, np.float32) * (1 - t) + np.array(c1, np.float32) * t
    return Image.fromarray(a.astype(np.uint8), 'RGB')

class Icon:
    def __init__(s, glow):
        s.im = Image.new('RGBA', (N, N), glow + (0,))
        s.im.putalpha(ell(20, 20, 108, 108).filter(ImageFilter.GaussianBlur(13 * K)).point(lambda v: int(v * .5)))
    def put(s, m, fill, a=1.0):
        if a < 1: m = m.point(lambda v: int(v * a))
        lay = fill.convert('RGBA') if isinstance(fill, Image.Image) else Image.new('RGBA', (N, N), fill + (255,))
        lay.putalpha(m); s.im = Image.alpha_composite(s.im, lay)
    def part(s, m, c0, c1, p0=(40, 20), p1=(88, 110), w=3):
        s.put(grow(m, w), O); s.put(m, lin(c0, c1, p0, p1))
    def shine(s, m, p, w=3, a=.8, c=(255, 255, 255)): s.put(ImageChops.multiply(stroke(p, w), m), c, a)
    def spark(s, x, y, r):
        s.put(poly([(x, y - r), (x + r * .25, y - r * .25), (x + r, y), (x + r * .25, y + r * .25), (x, y + r), (x - r * .25, y + r * .25), (x - r, y), (x - r * .25, y - r * .25)]), (255, 255, 255))
    def save(s, name):
        s.im.resize((128, 128), Image.LANCZOS).save(os.path.join(OUT, name + '.png'))

def fang():
    i = Icon((255, 80, 60))
    m = poly([(38, 34), (74, 26), (96, 44), (98, 70), (86, 94), (62, 114), (68, 88), (62, 66), (46, 50)])
    i.part(m, (255, 252, 240), (200, 176, 140))
    i.put(ImageChops.multiply(m, poly([(84, 30), (104, 44), (100, 74), (62, 116), (82, 84), (86, 58)])), (150, 110, 84), .4)
    i.shine(m, [(56, 42), (72, 60), (76, 80)], 4)
    cap = poly([(26, 28), (72, 12), (100, 36), (94, 50), (70, 34), (36, 46)])
    i.part(cap, (92, 100, 122), (44, 48, 66), (40, 14), (90, 48))
    i.shine(cap, [(36, 32), (70, 20)], 3, .5)
    for x, y in ((44, 33), (68, 25), (88, 38)): i.put(ell(x - 4, y - 4, x + 4, y + 4), O); i.put(ell(x - 2.6, y - 2.6, x + 2.6, y + 2.6), (255, 110, 70))
    i.save('special_fang')

def coil():
    i = Icon((255, 215, 70))
    i.part(poly([(46, 14), (82, 14), (82, 114), (46, 114)]), (84, 92, 114), (40, 44, 62), (46, 14), (82, 114))
    core = poly([(56, 28), (72, 28), (72, 100), (56, 100)]); i.put(core, lin((255, 250, 190), (255, 200, 50), (64, 28), (64, 100)))
    for y in (32, 48, 64, 80):
        m = stroke([(32, y + 10), (64, y + 6), (96, y)], 8); i.part(m, (255, 208, 110), (186, 98, 40), (32, y), (96, y + 10), 2.5)
        i.shine(m, [(42, y + 6), (70, y + 3)], 2, .8)
    for y in (12, 104): i.part(poly([(38, y), (90, y), (90, y + 12), (38, y + 12)]), (150, 160, 184), (76, 82, 104), (64, y), (64, y + 12))
    for p in ([(24, 60), (14, 66), (24, 72), (12, 80)], [(104, 36), (114, 42), (105, 49), (117, 57)]):
        i.put(stroke(p, 6), O); i.put(stroke(p, 3), (255, 240, 120))
    i.save('special_coil')

def prism():
    i = Icon((255, 110, 170))
    for p in ([(40, 116), (34, 92), (22, 80)], [(40, 100), (52, 88)], [(88, 116), (94, 92), (106, 80)], [(88, 100), (76, 88)], [(36, 114), (92, 114)]):
        i.put(stroke(p, 14), O)
    for p in ([(40, 116), (34, 92), (22, 80)], [(40, 100), (52, 88)], [(88, 116), (94, 92), (106, 80)], [(88, 100), (76, 88)], [(36, 114), (92, 114)]):
        i.put(stroke(p, 8), lin((255, 140, 130), (214, 60, 90), (64, 78), (64, 118)))
    m = poly([(64, 10), (92, 36), (84, 82), (64, 98), (44, 82), (36, 36)])
    i.part(m, (210, 250, 255), (120, 110, 235))
    for p, c, a in (([(64, 10), (92, 36), (64, 44)], (255, 170, 210), .75), ([(64, 44), (92, 36), (84, 82), (64, 98)], (150, 90, 220), .5), ([(36, 36), (64, 44), (64, 98), (44, 82)], (130, 230, 255), .45)): i.put(poly(p), c, a)
    for p in ([(36, 36), (64, 44), (92, 36)], [(64, 44), (64, 98)]): i.put(stroke(p, 1.6), (255, 255, 255), .7)
    i.shine(m, [(46, 40), (50, 76)], 4, .7); i.spark(76, 28, 9)
    i.save('special_prism')

def scale():
    i = Icon((255, 150, 60))
    m = poly([(64, 12), (104, 26), (102, 66), (88, 94), (64, 116), (40, 94), (26, 66), (24, 26)])
    i.part(m, (90, 98, 120), (44, 48, 66))
    for cx, cy in ((44, 34), (64, 30), (84, 34), (54, 54), (74, 54), (44, 72), (64, 76), (84, 72), (64, 96)):
        q = ImageChops.multiply(poly([(cx - 12, cy - 12), (cx, cy - 16), (cx + 12, cy - 12), (cx + 10, cy + 5), (cx, cy + 13), (cx - 10, cy + 5)]), grow(m, 0))
        i.put(ImageChops.multiply(grow(q, 1.6), m), O); i.put(q, lin((255, 178, 88), (206, 78, 32), (cx - 8, cy - 14), (cx + 8, cy + 12)))
        i.put(ImageChops.multiply(stroke([(cx - 6, cy - 8), (cx - 5, cy + 1)], 2.4), q), (255, 236, 190), .85)
    i.save('special_scale')

def gill():
    i = Icon((70, 190, 255))
    for x in (26, 86):
        t = poly([(x, 30), (x + 16, 30), (x + 16, 104), (x, 104)]); i.part(t, (150, 164, 190), (66, 76, 100), (x, 30), (x + 16, 30))
        i.shine(t, [(x + 5, 36), (x + 5, 96)], 3, .6)
        i.part(poly([(x + 3, 18), (x + 13, 18), (x + 13, 30), (x + 3, 30)]), (255, 190, 80), (190, 112, 30), (x, 18), (x + 14, 30), 2.5)
    m = ell(34, 26, 94, 108); i.part(m, (74, 196, 240), (22, 74, 150))
    for k in range(5):
        y = 40 + k * 13; w = (14, 20, 23, 21, 15)[k]
        p = [(64 - w, y + 5), (64, y - 2), (64 + w, y + 5)]
        i.put(stroke(p, 8), (14, 40, 84)); i.put(stroke(p, 4), (160, 250, 255))
    i.shine(m, [(44, 50), (42, 72)], 4, .6)
    for x, y, r in ((104, 14, 5), (114, 26, 3.4), (18, 12, 3.6)): i.put(ell(x - r - 2, y - r - 2, x + r + 2, y + r + 2), O); i.put(ell(x - r, y - r, x + r, y + r), (180, 240, 255))
    i.save('special_gill')

def fin():
    i = Icon((90, 255, 140))
    for p in ([(20, 98), (4, 104)], [(24, 110), (10, 120)], [(18, 86), (6, 88)]): i.put(stroke(p, 7), (90, 255, 150), .8); i.put(stroke(p, 3), (230, 255, 230))
    m = poly([(30, 92), (40, 56), (66, 24), (110, 10), (98, 34), (100, 50), (88, 62), (88, 78), (72, 90)])
    i.part(m, (130, 250, 170), (20, 120, 92))
    for p in ([(44, 84), (62, 48), (104, 15)], [(56, 86), (74, 60), (96, 44)], [(66, 88), (80, 76)]): i.put(stroke(p, 2.4), (12, 70, 60), .75)
    i.shine(m, [(44, 62), (66, 32), (88, 20)], 3.5, .7)
    b = poly([(18, 82), (74, 92), (82, 104), (72, 116), (26, 112)]); i.part(b, (150, 160, 184), (64, 70, 92), (40, 84), (50, 114))
    i.put(stroke([(34, 97), (62, 102)], 7), O); i.put(stroke([(34, 97), (62, 102)], 3.6), (120, 255, 170))
    i.save('special_fin')

if __name__ == '__main__':
    for f in (fang, coil, prism, scale, gill, fin): f()
