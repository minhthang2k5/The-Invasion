"""Sinh ảnh HUD kiểu vòng quanh mũ. Chạy: python gen_hud.py <thư mục Art>"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter
import gen_suit as g

S = 4                       # siêu lấy mẫu
OUT, SHADE = (10, 16, 30, 255), (132, 146, 176, 255)
WHITE, BG = (255, 255, 255, 255), (20, 30, 52, 235)

def canvas(w):
    img = Image.new('RGBA', (w*S, w*S), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)

def box(c, r):
    return [(c-r)*S, (c-r)*S, (c+r)*S, (c+r)*S]

def disc():                                  # nền tròn
    img, d = canvas(336)
    d.ellipse(box(168, 168), fill=BG, outline=OUT, width=8*S)
    return img

def ring(size, r, w):                        # vành trắng đủ 360°, Unity tô màu và cắt cung
    img, d = canvas(size)
    d.arc(box(size/2, r), 0, 360, fill=WHITE, width=w*S)
    return img

def ticks():                                 # 10 vạch chia máu trên cung 270°
    img, d = canvas(304)
    for k in range(11):
        a = math.radians(135 + 27*k)
        d.line([((152 + 118*math.cos(a))*S, (152 + 118*math.sin(a))*S),
                ((152 + 153*math.cos(a))*S, (152 + 153*math.sin(a))*S)], fill=(20, 30, 52, 255), width=6*S)
    return img

def glow():                                  # quầng cảnh báo, Unity tô đỏ
    img, d = canvas(420)
    d.ellipse(box(210, 174), outline=WHITE, width=22*S)
    return img.filter(ImageFilter.GaussianBlur(14*S))

def dash_bg():
    img, d = canvas(72)
    d.ellipse(box(36, 34), fill=(26, 34, 56, 255), outline=OUT, width=3*S)
    return img

def arrows():
    img, d = canvas(72)
    for dx in (-13, 8):
        d.polygon([((36+dx+a)*S, (36+b)*S) for a, b in
                   ((-4, -17), (13, 0), (-4, 17), (-4, 8), (4, 0), (-4, -8))], fill=WHITE)
    return img

def warning():
    img, d = canvas(64)
    d.polygon([(32*S, 4*S), (62*S, 58*S), (2*S, 58*S)], fill=(255, 78, 92, 255))
    d.line([(32*S, 22*S), (32*S, 40*S)], fill=OUT, width=7*S)
    d.ellipse([28*S, 45*S, 36*S, 53*S], fill=OUT)
    return img

CHAMFER = [(30, 4), (372, 4), (372, 102), (4, 102), (4, 30)]     # khung vũ khí 376x106

def weapon_frame(border):
    img = Image.new('RGBA', (376*S, 106*S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    pts = [(x*S, y*S) for x, y in CHAMFER]
    if border:
        d.line(pts + [pts[0], pts[1]], fill=WHITE, width=3*S, joint='curve')
    else:
        d.polygon(pts, fill=BG)
    return img

def bullet():                                # một viên đạn đứng, Unity tô màu
    img = Image.new('RGBA', (16*S, 44*S), (0, 0, 0, 0))
    ImageDraw.Draw(img).polygon([(8*S, 0), (16*S, 14*S), (16*S, 44*S), (0, 44*S), (0, 14*S)], fill=WHITE)
    return img

def helmet():
    g.img = g.blank()
    g.head()
    return g.img.crop(g.img.getbbox()).resize

if __name__ == '__main__':
    out = os.path.join(sys.argv[1], 'UI')
    os.makedirs(out, exist_ok=True)
    for name, fn in (('hud_disc', disc), ('hud_ring_health', lambda: ring(304, 152, 32)),
                     ('hud_ring_oxygen', lambda: ring(220, 110, 16)), ('hud_ticks', ticks), ('hud_glow', glow),
                     ('hud_dash_bg', dash_bg), ('hud_dash_ring', lambda: ring(72, 34, 6)),
                     ('hud_dash_arrows', arrows), ('hud_warning', warning), ('hud_weapon_fill', lambda: weapon_frame(False)),
                     ('hud_weapon_border', lambda: weapon_frame(True)), ('hud_bullet', bullet)):
        im = fn()
        im.resize((im.width//S, im.height//S), Image.LANCZOS).save(os.path.join(out, name + '.png'))
    g.img = g.blank()
    g.head()
    h = g.img.crop(g.img.getbbox())
    h.resize((180, round(180*h.height/h.width)), Image.LANCZOS).save(os.path.join(out, 'hud_helmet.png'))
