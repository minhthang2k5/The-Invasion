"""Súng cá mập trắng theo bậc (MEC-08): vẽ chồng lên chính hình súng cơ bản weapon_gun_shark.png (của A),
cùng kích thước khung -> cùng pivot tay cầm và đầu nòng (miệng cá), PlayerGearLook đổi sprite là khớp.
  Bậc 2: thân ánh xanh ngọc, đường bên + mang phát sáng, mắt sáng, thêm 1 nòng phụ dưới hàm.
  Bậc 3: thân ánh tím, viền vây phát sáng, năng lượng tụ trong miệng, 2 nòng phụ.
Dùng từ gen_gear_looks.py (ảnh súng bậc 2/3, icon máy nâng cấp) và gen_station_chars.py (icon gun_beams)."""
import colorsys, math, os
from PIL import Image, ImageDraw, ImageFilter

ART = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', '_Project', 'Art')
SRC = os.path.join(ART, 'Weapons', 'weapon_gun_shark.png')
GLOW = {1: ((40, 160, 255), (205, 240, 255)), 2: ((60, 240, 190), (210, 255, 240)), 3: ((190, 110, 255), (240, 222, 255))}
Z = 4                                   # vẽ gấp 4 rồi thu nhỏ cho nét mượt
EDGE = (12, 16, 36)


def _tint(im, color, amount):
    """Nhuộm phần xám (vây, lưng, thân súng) sang màu bậc; giữ bụng trắng, răng, miệng đỏ."""
    px = im.load()
    h_t, s_t, _ = colorsys.rgb_to_hsv(*[c/255 for c in color])
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r/255, g/255, b/255)
            if s < .28 and .12 < v < .74:
                nr, ng, nb = colorsys.hsv_to_rgb(h_t, s + (s_t*.45 - s)*amount, v)
                px[x, y] = (int(nr*255), int(ng*255), int(nb*255), a)
    return im


def _glow_line(layer, pts, color, light, w):
    pts = [(x*Z, y*Z) for x, y in pts]
    halo = Image.new('L', layer.size, 0)
    ImageDraw.Draw(halo).line(pts, fill=150, width=int(w*Z*3), joint='curve')
    g = Image.new('RGBA', layer.size, color + (0,))
    g.putalpha(halo.filter(ImageFilter.GaussianBlur(w*Z*1.2)))
    layer.alpha_composite(g)
    d = ImageDraw.Draw(layer)
    d.line(pts, fill=color + (255,), width=int(w*Z), joint='curve')
    d.line(pts, fill=light + (255,), width=max(1, int(w*Z/3)), joint='curve')


def _barrel(layer, x0, x1, y, r, color, light):
    d = ImageDraw.Draw(layer)
    box = [x0*Z, (y - r)*Z, x1*Z, (y + r)*Z]
    d.rounded_rectangle(box, radius=r*Z, fill=(60, 66, 86, 255), outline=EDGE + (255,), width=Z)
    d.rectangle([(x0 + 3)*Z, (y - r + 1.2)*Z, (x1 - 6)*Z, (y - r + 2.2)*Z], fill=(150, 160, 186, 255))
    d.rectangle([(x0 + 6)*Z, (y - r - 2)*Z, (x0 + 9)*Z, (y + r + 2)*Z], fill=(40, 44, 60, 255), outline=EDGE + (255,), width=Z//2)
    _glow_line(layer, [(x1 - 2.5, y - .5), (x1 - 2.5, y + .5)], color, light, 2.4)


def tier_image(tier):
    base = Image.open(SRC).convert('RGBA')
    if tier <= 1:
        return base
    color, light = GLOW[tier]
    im = _tint(base.copy(), color, .7 if tier == 2 else .85)
    big = im.resize((im.width*Z, im.height*Z), Image.LANCZOS)
    under = Image.new('RGBA', big.size, (0, 0, 0, 0))        # nòng phụ nằm sau thân cá
    _barrel(under, 116, 150, 57, 3.6, color, light)
    if tier >= 3:
        _barrel(under, 108, 142, 65, 3.6, color, light)
    under.alpha_composite(big)
    big = under
    top = Image.new('RGBA', big.size, (0, 0, 0, 0))
    _glow_line(top, [(44, 27), (70, 25), (96, 24), (122, 26)], color, light, 1.6)   # đường bên
    for x in (93, 99, 104, 109):                                                       # mang
        _glow_line(top, [(x, 31), (x - 1.5, 41)], color, light, 1.3)
    _glow_line(top, [(145.5, 27), (146.5, 27)], color, light, 2.6)                     # mắt
    if tier >= 3:
        _glow_line(top, [(68, 4), (84, 10), (100, 17)], color, light, 1.3)             # viền vây lưng
        _glow_line(top, [(10, 11), (19, 19), (27, 25)], color, light, 1.2)               # viền đuôi
        _glow_line(top, [(150, 37), (166, 37)], color, light, 3.2)                     # năng lượng trong miệng
    big.alpha_composite(top)
    return big.resize(base.size, Image.LANCZOS)


def icon(tier, size=256, fill=0.96):
    """Icon máy nâng cấp: súng cá mập bậc đó (không vẽ tia), nghiêng chéo cho lấp ô."""
    color, light = GLOW[tier]
    gun = tier_image(tier)
    big = gun.resize((gun.width*Z, gun.height*Z), Image.LANCZOS)
    canvas = big.rotate(22, resample=Image.BICUBIC, expand=True)
    box = canvas.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()   # bỏ quầng mờ khi cắt -> súng to hơn
    crop = canvas.crop(box)
    s = (size*fill)/max(crop.size)
    crop = crop.resize((max(1, int(crop.width*s)), max(1, int(crop.height*s))), Image.LANCZOS)
    out = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    halo = Image.new('L', (size, size), 0)
    ImageDraw.Draw(halo).ellipse([size*.2, size*.2, size*.8, size*.8], fill=80)
    layer = Image.new('RGBA', (size, size), color + (0,))
    layer.putalpha(halo.filter(ImageFilter.GaussianBlur(size*.1)))
    out.alpha_composite(layer)
    out.alpha_composite(crop, ((size - crop.width)//2, (size - crop.height)//2))
    return out
