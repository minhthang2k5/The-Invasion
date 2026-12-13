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


# ---------- ô kỹ năng đặc biệt (lục giác cầu vồng) ----------
import colorsys, random
HEX_R = 66

def hexagon(cx, cy, r):
    return [(cx + r*math.cos(math.radians(60*i - 90)), cy + r*math.sin(math.radians(60*i - 90))) for i in range(6)]

def rgb(h, s=1.0, v=1.0):
    return tuple(int(c*255) for c in colorsys.hsv_to_rgb(h % 1, s, v))

def skill_hex(kind):                          # khung 140x140 đơn vị UI, vẽ gấp 2
    img = Image.new('RGBA', (280*S, 280*S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    pts = [(x*S*2, y*S*2) for x, y in hexagon(70, 70, HEX_R)]
    if kind == 'bg':
        d.polygon(pts, fill=(20, 30, 52, 255))
    elif kind == 'border':
        d.line(pts + pts[:2], fill=WHITE, width=9*S, joint='curve')
    else:                                     # dải cầu vồng theo chiều dọc
        grad = Image.new('RGBA', img.size)
        g_ = ImageDraw.Draw(grad)
        for y in range(img.height):
            h = .82 - .82*y/img.height*1.0
            g_.line([(0, y), (img.width, y)], fill=rgb(h, .78, .95) + (245,))
        m = Image.new('L', img.size, 0); ImageDraw.Draw(m).polygon(pts, fill=255)
        img.paste(grad, (0, 0), m)
    return img

def skill_star():
    img, d = canvas(72)
    pts = [((36 + (34 if i % 2 == 0 else 13)*math.cos(math.radians(i*45 - 90)))*S,
            (36 + (34 if i % 2 == 0 else 13)*math.sin(math.radians(i*45 - 90)))*S) for i in range(8)]
    d.polygon(pts, fill=WHITE)
    d.line(pts + pts[:2], fill=OUT, width=3*S, joint='curve')
    return img

def skill_key():
    img, d = canvas(64)
    d.rounded_rectangle([4*S, 6*S, 60*S, 58*S], radius=9*S, fill=OUT, outline=WHITE, width=4*S)
    return img

FLAME_W, FLAME_H, FLAME_CY, FLAMES = 220, 244, 140, 16    # đơn vị UI; tâm lục giác ở (110, FLAME_CY)

def flame_frame(k):
    """Lưỡi lửa mọc từ viền lục giác, bốc lên; màu chạy vòng cầu vồng, lặp khít sau FLAMES frame."""
    z = 2*S
    size = (FLAME_W*z, FLAME_H*z)
    phase = k/FLAMES
    rnd = random.Random(21)
    pts = hexagon(FLAME_W/2, FLAME_CY, HEX_R - 3)
    anchors = []
    for i in range(6):
        a, b = pts[i], pts[(i + 1) % 6]
        for j in range(7):
            t = (j + .5)/7
            anchors.append((a[0] + (b[0]-a[0])*t, a[1] + (b[1]-a[1])*t))
    outer = Image.new('RGBA', size, (0, 0, 0, 0)); inner = Image.new('RGBA', size, (0, 0, 0, 0))
    do, di = ImageDraw.Draw(outer), ImageDraw.Draw(inner)
    for n, (x, y) in enumerate(anchors):
        ox, oy = x - FLAME_W/2, y - FLAME_CY
        L = math.hypot(ox, oy); ox, oy = ox/L, oy/L
        dx, dy = ox, oy - .95                       # lửa bốc lên
        L = math.hypot(dx, dy) or 1; dx, dy = dx/L, dy/L
        off, speed = rnd.random(), rnd.choice((1, 2))
        pulse = .62 + .38*math.sin(math.tau*(phase*speed + off))
        length = (20 + 22*max(0, -oy) + 8*rnd.random())*pulse + 6
        sway = 7*math.sin(math.tau*(phase*speed + off*3))
        hue = n/len(anchors) - phase
        def tongue(draw, w, ln, col):
            nx, ny = -dy, dx
            base_l, base_r = (x + nx*w, y + ny*w), (x - nx*w, y - ny*w)
            mid = (x + dx*ln*.55 + nx*sway*.6, y + dy*ln*.55 + ny*sway*.6)
            tip = (x + dx*ln + nx*sway, y + dy*ln + ny*sway - 3)
            poly_ = [base_l, (mid[0] + nx*w*.55, mid[1] + ny*w*.55), tip, (mid[0] - nx*w*.55, mid[1] - ny*w*.55), base_r]
            draw.polygon([(px*z, py*z) for px, py in poly_], fill=col)
        tongue(do, 9, length, rgb(hue, .95, 1) + (225,))
        tongue(di, 4.5, length*.66, rgb(hue + .04, .35, 1) + (240,))
    out = Image.new('RGBA', size, (0, 0, 0, 0))
    out.alpha_composite(outer.filter(ImageFilter.GaussianBlur(7*z)))
    out.alpha_composite(outer.filter(ImageFilter.GaussianBlur(1.2*z)))
    out.alpha_composite(inner.filter(ImageFilter.GaussianBlur(.8*z)))
    return out.resize((FLAME_W*2, FLAME_H*2), Image.LANCZOS)

GUN_FRAME = [(26, 2), (328, 2), (328, 102), (2, 102), (2, 26)]      # khung súng 330x104

def gun_frame(border):
    img = Image.new('RGBA', (330*2*S, 104*2*S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    pts = [(x*2*S, y*2*S) for x, y in GUN_FRAME]
    if border:
        d.line(pts + pts[:2], fill=WHITE, width=6*S, joint='curve')
    else:
        d.polygon(pts, fill=BG)
    return img

def skill_assets(out):
    for name, im in (('hud_skill_bg', skill_hex('bg')), ('hud_skill_fill', skill_hex('fill')),
                     ('hud_skill_border', skill_hex('border')), ('hud_skill_star', skill_star()),
                     ('hud_skill_key', skill_key()), ('hud_gun_fill', gun_frame(False)), ('hud_gun_border', gun_frame(True))):
        im.resize((im.width//S, im.height//S), Image.LANCZOS).save(os.path.join(out, name + '.png'))
    for k in range(FLAMES):
        flame_frame(k).save(os.path.join(out, f'hud_skill_flame_{k:02d}.png'))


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
    skill_assets(out)
