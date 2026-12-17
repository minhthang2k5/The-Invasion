"""Đại sảnh boss (Vua người cá): ngai xương giữa sảnh, đầu lâu khắp nơi. Layer PNG 820 px cao (sàn ở y=712), 90 px/unit.
Hàm make_* trả về ảnh RGBA; boss_preview.py ghép thử theo vị trí camera."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

H = 820; FLOOR = 712; PPU = 90
K = 2
rng = np.random.default_rng(21)
def P(v): return int(round(v * K))
def pts(l): return [(P(x), P(y)) for x, y in l]
def c(col, a=255): return tuple(int(v) for v in col) + (a,)

BONE = (190, 198, 184); BONE_M = (136, 150, 142); BONE_D = (74, 90, 90); BONE_X = (226, 232, 218)
IRON = (28, 36, 42); IRON_M = (52, 66, 72); IRON_L = (96, 118, 120)
STONE_D = (14, 28, 34); STONE = (30, 52, 58); STONE_M = (52, 80, 84); STONE_L = (92, 126, 126)
PURPLE_D = (30, 12, 48); PURPLE = (66, 28, 98); PURPLE_L = (112, 56, 150)
GOLD_D = (112, 98, 56); GOLD = (206, 186, 112); GOLD_L = (250, 236, 170)
TEAL = (120, 240, 225); TEAL_D = (34, 128, 128)

def canvas(w, h=H): return Image.new('RGBA', (w * K, h * K), (0, 0, 0, 0))
def down(im, w, h=H): return im.resize((w, h), Image.LANCZOS)
def glowdisc(size, cx, cy, r, col, power=2.0, amp=1.0):
    Y, X = np.mgrid[0:size[1], 0:size[0]].astype(np.float32)
    d = np.clip(1 - np.hypot(X - cx * K, Y - cy * K) / (r * K), 0, 1) ** power * amp
    out = np.zeros((size[1], size[0], 4), np.float32); out[..., :3] = col; out[..., 3] = np.clip(d, 0, 1) * 255
    return Image.fromarray(out.astype(np.uint8), 'RGBA')
def outline(im, col=(6, 14, 18), px=2):
    a = im.getchannel('A'); e = a.filter(ImageFilter.MaxFilter(K * px * 2 + 1)).point(lambda v: 255 if v > 40 else 0)
    o = Image.new('RGBA', im.size, c(col)); o.putalpha(e); o.alpha_composite(im); return o

# ------------------------------------------------------------------ đầu lâu
def skull(d, x, y, r, tone=1.0, eyes=None, tilt=0.0, jaw=True):
    """đầu lâu tâm (x, y) bán kính sọ r. eyes = màu phát sáng hốc mắt (None = tối)."""
    def t(col): return tuple(min(255, int(v * tone)) for v in col)
    # sọ
    d.ellipse([P(x - r), P(y - r * 1.02), P(x + r), P(y + r * .86)], fill=c(t(BONE_D)))
    d.ellipse([P(x - r + 1.2), P(y - r * 1.02 + 1.2), P(x + r - 1.2), P(y + r * .86 - 1.2)], fill=c(t(BONE)))
    d.ellipse([P(x - r * .78), P(y - r * .92), P(x - r * .1), P(y - r * .1)], fill=c(t(BONE_X)))
    d.polygon(pts([(x - r * .62, y + r * .55), (x + r * .62, y + r * .55), (x + r * .5, y + r * .98), (x - r * .5, y + r * .98)]), fill=c(t(BONE_M)))   # gò má/hàm trên
    # hốc mắt
    for sg in (-1, 1):
        ex, ey = x + sg * r * .42, y + r * .12
        d.ellipse([P(ex - r * .3), P(ey - r * .27), P(ex + r * .3), P(ey + r * .3)], fill=c((10, 14, 18)))
        if eyes: d.ellipse([P(ex - r * .16), P(ey - r * .14), P(ex + r * .16), P(ey + r * .18)], fill=c(eyes))
    # mũi
    d.polygon(pts([(x, y + r * .34), (x - r * .12, y + r * .62), (x + r * .12, y + r * .62)]), fill=c((10, 14, 18)))
    if jaw:
        yj = y + r * .72
        d.rectangle([P(x - r * .5), P(yj), P(x + r * .5), P(yj + r * .34)], fill=c(t(BONE_M)))
        for i in range(-3, 4):
            d.rectangle([P(x + i * r * .13 - r * .055), P(yj + 1), P(x + i * r * .13 + r * .055), P(yj + r * .3)], fill=c(t(BONE_X)))
        d.line([(P(x - r * .5), P(yj + r * .16)), (P(x + r * .5), P(yj + r * .16))], fill=c((10, 14, 18)), width=max(1, K // 2))

def bone(d, x0, y0, x1, y1, w=5, tone=1.0):
    col = tuple(int(v * tone) for v in BONE)
    d.line([(P(x0), P(y0)), (P(x1), P(y1))], fill=c(BONE_D), width=P(w + 1.6)); d.line([(P(x0), P(y0)), (P(x1), P(y1))], fill=c(col), width=P(w))
    for (x, y) in ((x0, y0), (x1, y1)):
        for dx in (-w * .55, w * .55): d.ellipse([P(x + dx - w * .6), P(y - w * .6), P(x + dx + w * .6), P(y + w * .6)], fill=c(col), outline=c(BONE_D))

def flame(layer, x, y, s=1.0):
    g = glowdisc(layer.size, x, y - 10 * s, 36 * s, TEAL, 2.0, .65); layer.alpha_composite(g)
    d = ImageDraw.Draw(layer)
    for sc, col in ((1.0, TEAL_D), (.78, TEAL), (.5, (230, 255, 250))):
        d.polygon(pts([(x, y - 34 * s * sc), (x + 9 * s * sc, y - 12 * s * sc), (x + 6 * s * sc, y), (x - 6 * s * sc, y), (x - 9 * s * sc, y - 12 * s * sc)]), fill=c(col))

def brazier(layer, x, base, s=1.0, lit=True):
    d = ImageDraw.Draw(layer)
    d.polygon(pts([(x - 18 * s, base), (x + 18 * s, base), (x + 11 * s, base - 70 * s), (x - 11 * s, base - 70 * s)]), fill=c(IRON)); d.polygon(pts([(x - 18 * s, base), (x - 8 * s, base), (x - 5 * s, base - 70 * s), (x - 11 * s, base - 70 * s)]), fill=c(IRON_M))
    for yy in (base - 14 * s, base - 46 * s): d.rectangle([P(x - 17 * s), P(yy), P(x + 17 * s), P(yy + 5 * s)], fill=c(GOLD_D))
    d.polygon(pts([(x - 32 * s, base - 96 * s), (x + 32 * s, base - 96 * s), (x + 16 * s, base - 66 * s), (x - 16 * s, base - 66 * s)]), fill=c(IRON)); d.polygon(pts([(x - 32 * s, base - 96 * s), (x + 32 * s, base - 96 * s), (x + 30 * s, base - 90 * s), (x - 30 * s, base - 90 * s)]), fill=c(GOLD))
    skull(d, x, base - 52 * s, 12 * s, .85)
    if lit: flame(layer, x, base - 96 * s, 1.35 * s)

# ------------------------------------------------------------------ TƯỜNG SAU (unique, parallax ~.9)
WALL_W = 760
def make_wall():
    w = WALL_W; cx = w // 2
    Y, X = np.mgrid[0:H * K, 0:w * K].astype(np.float32)
    a = np.zeros((H * K, w * K, 3), np.float32)
    t = np.clip(Y / (H * K), 0, 1)[..., None]
    a[:] = np.array((8, 18, 26), np.float32) * (1 - t) + np.array((18, 44, 52), np.float32) * t
    im = Image.fromarray(a.astype(np.uint8), 'RGB').convert('RGBA'); d = ImageDraw.Draw(im)
    # gạch lớn
    for row in range(0, FLOOR, 44):
        d.line([(0, P(row)), (P(w), P(row))], fill=c((4, 10, 14), 130), width=K * 2)
        for col in range(-90, w + 90, 90):
            x = col + (45 if (row // 44) % 2 else 0); d.line([(P(x), P(row)), (P(x), P(row + 44))], fill=c((4, 10, 14), 110), width=K * 2)
    # ---- cửa sổ nhọn cao hai bên (cách tâm ±520, ±900, ±1200)
    def window(x, top=150, bot=600, wd=70):
        pts_ = [(x - wd, bot), (x - wd, top + 120), (x - wd * .7, top + 50), (x - wd * .3, top + 10), (x, top - 14), (x + wd * .3, top + 10), (x + wd * .7, top + 50), (x + wd, top + 120), (x + wd, bot)]
        m = Image.new('L', im.size, 0); ImageDraw.Draw(m).polygon(pts(pts_), fill=255)
        g = np.zeros((H * K, w * K, 3), np.float32)
        tt = np.clip((Y - top * K) / ((bot - top) * K), 0, 1)[..., None]
        g[:] = np.array((22, 90, 110), np.float32) * (1 - tt) + np.array((110, 235, 225), np.float32) * tt
        gl = Image.fromarray(g.astype(np.uint8), 'RGB').convert('RGBA'); gl.putalpha(m); im.alpha_composite(gl)
        dd = ImageDraw.Draw(im)
        for xx in (x - wd * .5, x, x + wd * .5): dd.line([(P(xx), P(top + 30)), (P(xx), P(bot))], fill=c((14, 28, 32)), width=P(5))
        for yy in (top + 190, top + 300): dd.line([(P(x - wd), P(yy)), (P(x + wd), P(yy))], fill=c((14, 28, 32)), width=P(5))
        dd.line(pts(pts_ + [pts_[0]]), fill=c(STONE_M), width=P(12), joint='curve'); dd.line(pts(pts_ + [pts_[0]]), fill=c(STONE_L), width=P(2.4), joint='curve')
        im.alpha_composite(glowdisc(im.size, x, bot - 40, 190, (90, 230, 220), 2.0, .35))
        # đầu lâu đỉnh cửa sổ
        d3 = ImageDraw.Draw(im); skull(d3, x, top - 34, 18, .8)
    window(cx)
    # dải đầu lâu diềm trần
    for x in range(20, w, 40):
        skull(d, x, 22, 19, .6 + .1 * ((x // 60) % 2))
    d.rectangle([0, 0, P(w), P(5)], fill=c(STONE_D))
    d.rectangle([0, P(46), P(w), P(54)], fill=c(STONE_M)); d.rectangle([0, P(46), P(w), P(48)], fill=c(STONE_L))
    return outline_less(down(im, w), w)


# ------------------------------------------------------------------ PHÔNG SAU NGAI (cố định trong thế giới: vòng rune + đầu lâu khổng lồ)
BACK_W = 1500
def make_backdrop():
    w = BACK_W; cx = w // 2
    im = canvas(w); d = ImageDraw.Draw(im)
    # quầng sáng sau ngai
    im.alpha_composite(glowdisc(im.size, cx, 330, 680, (60, 190, 190), 2.2, .55))
    im.alpha_composite(glowdisc(im.size, cx, 300, 300, (130, 255, 240), 2.0, .55))
    d = ImageDraw.Draw(im)
    # ---- vòng rune khổng lồ sau ngai
    R = 330; rc = (cx, 300)
    for rr, wd, col in ((R, 16, STONE), (R - 18, 5, TEAL_D), (R - 56, 3, TEAL), (R - 110, 3, TEAL_D)):
        d.ellipse([P(rc[0] - rr), P(rc[1] - rr), P(rc[0] + rr), P(rc[1] + rr)], outline=c(col), width=P(wd))
    for k in range(48):
        ang = k * math.tau / 48; L = 22 if k % 4 == 0 else 11
        d.line([(P(rc[0] + (R - 40) * math.cos(ang)), P(rc[1] + (R - 40) * math.sin(ang))), (P(rc[0] + (R - 40 - L) * math.cos(ang)), P(rc[1] + (R - 40 - L) * math.sin(ang)))], fill=c(TEAL), width=P(2.4))
    for k in range(12):   # rune giữa hai vòng
        ang = (k + .5) * math.tau / 12; rx, ry = rc[0] + (R - 83) * math.cos(ang), rc[1] + (R - 83) * math.sin(ang)
        d.polygon(pts([(rx, ry - 9), (rx + 7, ry + 5), (rx - 7, ry + 5)]), outline=c(TEAL), width=P(1.6))
        d.line([(P(rx), P(ry - 3)), (P(rx), P(ry + 5))], fill=c(TEAL), width=P(1.4))
    # đầu lâu khổng lồ chạm vào tường (phía trên đỉnh ngai)
    sk = Image.new('RGBA', im.size, (0, 0, 0, 0)); sd = ImageDraw.Draw(sk)
    skull(sd, cx, 100, 120, .55, eyes=TEAL)
    # sừng/xương cong hai bên
    for sg in (-1, 1):
        pl = [(cx + sg * 105, 70 + 40 * math.sin(i / 14 * 1.6)) for i in range(15)]
        pl = [(cx + sg * (105 + 22 * i + 4 * i * i / 14), 64 - 4 * i + 3 * i * i / 3.4) for i in range(15)]
        sd.line([(P(x), P(y)) for x, y in pl], fill=c(BONE_D), width=P(14), joint='curve'); sd.line([(P(x), P(y)) for x, y in pl], fill=c(BONE_M), width=P(9), joint='curve')
    im.alpha_composite(sk)
    im.alpha_composite(glowdisc(im.size, cx - 50, 116, 40, TEAL, 2, .9)); im.alpha_composite(glowdisc(im.size, cx + 50, 116, 40, TEAL, 2, .9))
    d = ImageDraw.Draw(im)
    return down(im, w)

def outline_less(im, w): return im

# ------------------------------------------------------------------ CỘT XƯƠNG (parallax ~.55, lặp chu kỳ 640)
def make_pillars():
    P_ = 640; cx = P_ // 2
    im = canvas(P_); d = ImageDraw.Draw(im)
    # vòm xương nối hai cột (sườn)
    for sg in (-1, 1):
        for k in range(5):
            ox = cx + sg * 62; pl = []
            for i in range(21):
                t = i / 20; pl.append((ox + sg * 258 * t, 120 - 28 * k - 70 * math.sin(t * math.pi * .5) ** .9 + 18 * k * t))
            d.line([(P(x), P(y)) for x, y in pl], fill=c(BONE_D), width=P(9)); d.line([(P(x), P(y)) for x, y in pl], fill=c(BONE_M), width=P(5))
    # thân cột: ống đá bọc đầu lâu xếp chồng
    x0, x1 = cx - 52, cx + 52
    d.rectangle([P(x0), P(96), P(x1), P(FLOOR)], fill=c(STONE_D)); d.rectangle([P(x0 + 4), P(96), P(x1 - 4), P(FLOOR)], fill=c(STONE))
    d.rectangle([P(x0 + 4), P(96), P(x0 + 18), P(FLOOR)], fill=c(STONE_M))
    for r_, y in enumerate(range(128, FLOOR - 70, 44)):
        for j, sx in enumerate((-30, 0, 30) if r_ % 2 == 0 else (-15, 15)):
            skull(d, cx + sx, y, 15, .65 + .15 * ((r_ + j) % 3) / 2, eyes=TEAL if (r_ * 3 + j) % 7 == 0 else None)
    # đầu cột: đĩa + xương chéo
    d.rectangle([P(x0 - 12), P(70), P(x1 + 12), P(98)], fill=c(STONE_D)); d.rectangle([P(x0 - 10), P(70), P(x1 + 10), P(80)], fill=c(STONE_L))
    for k in (-1, 1): bone(d, cx + k * 54, 70, cx - k * 6, 18, 6)
    # chân cột
    d.rectangle([P(x0 - 14), P(FLOOR - 46), P(x1 + 14), P(FLOOR)], fill=c(STONE_D)); d.rectangle([P(x0 - 10), P(FLOOR - 46), P(x1 + 10), P(FLOOR - 38)], fill=c(STONE_L))
    for sx in (-34, 0, 34): skull(d, cx + sx, FLOOR - 20, 12, .6)
    # đèn đuốc treo vào cột (lửa teal)
    for sg in (-1, 1):
        x = cx + sg * 78; d.line([(P(cx + sg * 52), P(300)), (P(x), P(300))], fill=c(IRON_M), width=P(5)); d.ellipse([P(x - 14), P(298), P(x + 14), P(326)], fill=c(IRON)); flame(im, x, 300, 1.0)
    out = outline(im, (4, 10, 14), 1)
    # sương dưới chân
    out.alpha_composite(glowdisc(out.size, cx, FLOOR, 300, (60, 160, 160), 1.6, .4))
    return down(out, P_)

# ------------------------------------------------------------------ NGAI (cố định giữa sảnh, 1100 px rộng)
THR_W = 1600
def make_throne():
    w = THR_W; cx = w // 2
    im = canvas(w); d = ImageDraw.Draw(im)
    # nền carpet + bục
    steps = [(740, 26), (640, 26), (540, 26), (440, 26)]
    y = FLOOR
    for (sw, sh) in steps:
        d.rectangle([P(cx - sw / 2), P(y - sh), P(cx + sw / 2), P(y)], fill=c(STONE_D)); d.rectangle([P(cx - sw / 2 + 3), P(y - sh + 3), P(cx + sw / 2 - 3), P(y)], fill=c(STONE))
        d.rectangle([P(cx - sw / 2), P(y - sh), P(cx + sw / 2), P(y - sh + 5)], fill=c(STONE_L)); d.rectangle([P(cx - sw / 2), P(y - sh + 5), P(cx + sw / 2), P(y - sh + 7)], fill=c(TEAL_D))
        n = int(sw / 40)
        for i in range(n):
            sx = cx - sw / 2 + 20 + i * (sw - 40) / max(1, n - 1); skull(d, sx, y - sh * .45, 8, .65)
        y -= sh
    top = y
    # thảm tím chạy từ bục ra hai phía (dọc sàn) vẽ ở lớp sàn; ở đây thảm lên bậc
    cw = 150; yy = FLOOR
    for (sw, sh) in steps:
        d.rectangle([P(cx - cw / 2 - 4), P(yy - sh), P(cx + cw / 2 + 4), P(yy)], fill=c(GOLD_D)); d.rectangle([P(cx - cw / 2), P(yy - sh), P(cx + cw / 2), P(yy)], fill=c(PURPLE)); d.rectangle([P(cx - cw / 2), P(yy - sh), P(cx - cw / 2 + 14), P(yy)], fill=c(PURPLE_L))
        yy -= sh
    # ---- NGAI
    ty = top
    # xương sườn khổng lồ cong ra hai bên (cánh ngai)
    for sg in (-1, 1):
        for k in range(6):
            start = (cx + sg * (86 + k * 0), ty - 150 - k * 36)
            pl = []
            for i in range(25):
                t = i / 24; ang = t * math.pi * .95
                pl.append((start[0] + sg * (60 + 56 * k + 18 * k) * math.sin(ang) * .55 + sg * 20 * t, start[1] - 44 * math.cos(ang) * (1 - .0) + 40 * t * (1.1 + .12 * k)))
            pl = [(start[0] + sg * (30 + 22 * i + 8 * k * i / 24 + k * 6 * math.sin(i / 24 * math.pi)), start[1] - 60 * math.sin(i / 24 * math.pi * .9) + 7 * i * (1 + .15 * k)) for i in range(25)]
            d.line(pts(pl), fill=c(BONE_D), width=P(13 - k), joint='curve'); d.line(pts(pl), fill=c(BONE_M), width=P(9 - k * .8), joint='curve'); d.line([(P(x - 2), P(y - 2)) for x, y in pl], fill=c(BONE), width=P(3), joint='curve')
    # lưng ngai: vòm nhọn cao
    bw = 135; btop = ty - 470; bb = ty - 70
    def arch_back(w_, topy, shift=0):
        return [(cx - w_, bb)] + [(cx - w_ + w_ * (1 - math.cos(i / 20 * math.pi / 3)) * 1.0 * 1, bb - (bb - topy) * math.sin(i / 20 * math.pi / 2) ** 1.0) for i in range(0)] + [(cx - w_, bb - 190), (cx - w_ * .86, bb - 290), (cx - w_ * .48, bb - 365), (cx, topy), (cx + w_ * .48, bb - 365), (cx + w_ * .86, bb - 290), (cx + w_, bb - 190), (cx + w_, bb)]
    d.polygon(pts(arch_back(bw + 14, btop - 14)), fill=c((10, 12, 16))); d.polygon(pts(arch_back(bw, btop)), fill=c(IRON)); d.polygon(pts(arch_back(bw - 22, btop + 34)), fill=c(PURPLE_D))
    d.polygon(pts(arch_back(bw - 36, btop + 52)), fill=c((22, 8, 36)))
    # xương sống + sườn trên lưng
    d.line([(P(cx), P(btop + 70)), (P(cx), P(bb))], fill=c(BONE_D), width=P(12)); d.line([(P(cx), P(btop + 70)), (P(cx), P(bb))], fill=c(BONE_M), width=P(7))
    for i, yy in enumerate(range(int(btop + 120), int(bb - 20), 26)):
        for sg in (-1, 1):
            ex = cx + sg * (86 - abs(yy - (btop + 250)) * .18); d.arc([P(min(cx, ex) - (0 if sg < 0 else 0)), P(yy - 18), P(max(cx, ex)), P(yy + 18)], 0 if sg > 0 else 180, 180 if sg > 0 else 360, fill=c(BONE_M), width=P(5))
        d.ellipse([P(cx - 6), P(yy - 6), P(cx + 6), P(yy + 6)], fill=c(BONE))
    # viền vàng + ngọc teal dọc mép lưng
    edge = arch_back(bw - 8, btop + 14)
    d.line(pts(edge[1:-1]), fill=c(GOLD_D), width=P(5), joint='curve'); d.line(pts(edge[1:-1]), fill=c(GOLD), width=P(2.4), joint='curve')
    for i, (x, y) in enumerate(edge[1:-1]):
        d.ellipse([P(x - 4), P(y - 4), P(x + 4), P(y + 4)], fill=c(TEAL_D)); d.ellipse([P(x - 2.4), P(y - 2.4), P(x + 2.4), P(y + 2.4)], fill=c(TEAL))
    # gai nhọn quanh mép trên
    for i, (x, y) in enumerate(edge[2:-2]):
        ang = math.atan2(y - (bb - 150), x - cx)
        d.polygon(pts([(x - 5 * math.sin(ang), y + 5 * math.cos(ang)), (x + 5 * math.sin(ang), y - 5 * math.cos(ang)), (x + 30 * math.cos(ang), y + 30 * math.sin(ang))]), fill=c(BONE_D))
        d.polygon(pts([(x - 3 * math.sin(ang), y + 3 * math.cos(ang)), (x + 1 * math.sin(ang), y - 1 * math.cos(ang)), (x + 26 * math.cos(ang), y + 26 * math.sin(ang))]), fill=c(BONE_M))
    # vương miện đỉnh lưng: ba đinh ba + đầu lâu
    cy0 = btop - 6
    for dx, h_ in ((-70, 70), (-35, 100), (0, 140), (35, 100), (70, 70)):
        d.polygon(pts([(cx + dx - 11, cy0 + 24), (cx + dx, cy0 - h_), (cx + dx + 11, cy0 + 24)]), fill=c(IRON)); d.polygon(pts([(cx + dx - 11, cy0 + 24), (cx + dx, cy0 - h_), (cx + dx - 2, cy0 + 24)]), fill=c(IRON_L))
        d.ellipse([P(cx + dx - 5), P(cy0 - h_ - 5), P(cx + dx + 5), P(cy0 - h_ + 5)], fill=c(TEAL))
    d.rectangle([P(cx - 90), P(cy0 + 14), P(cx + 90), P(cy0 + 38)], fill=c(GOLD_D)); d.rectangle([P(cx - 90), P(cy0 + 14), P(cx + 90), P(cy0 + 24)], fill=c(GOLD))
    skull(d, cx, btop + 90, 50, 1.0, eyes=TEAL)
    # ghế: khối ghế + nệm
    d.rectangle([P(cx - 124), P(ty - 82), P(cx + 124), P(ty)], fill=c(IRON)); d.rectangle([P(cx - 124), P(ty - 82), P(cx + 124), P(ty - 74)], fill=c(GOLD))
    d.rectangle([P(cx - 100), P(ty - 108), P(cx + 100), P(ty - 74)], fill=c(PURPLE)); d.rectangle([P(cx - 100), P(ty - 108), P(cx + 100), P(ty - 98)], fill=c(PURPLE_L))
    for i in range(5): d.line([(P(cx - 90 + i * 45), P(ty - 106)), (P(cx - 90 + i * 45), P(ty - 76))], fill=c(PURPLE_D), width=P(2))
    for sx in (-70, -23, 23, 70): skull(d, cx + sx, ty - 36, 17, .85)
    # tay vịn: trụ xương + đầu lâu
    for sg in (-1, 1):
        ax = cx + sg * 138
        d.rectangle([P(ax - 14), P(ty - 130), P(ax + 14), P(ty)], fill=c(IRON)); d.rectangle([P(ax - 14), P(ty - 130), P(ax - 6), P(ty)], fill=c(IRON_L))
        d.rectangle([P(ax - 22), P(ty - 142), P(ax + 22), P(ty - 126)], fill=c(GOLD_D)); d.rectangle([P(ax - 22), P(ty - 142), P(ax + 22), P(ty - 134)], fill=c(GOLD))
        skull(d, ax, ty - 170, 25, 1.0, eyes=TEAL)
        d.arc([P(ax - 34), P(ty - 130), P(ax + 34), P(ty - 70)], 180 if sg < 0 else 270, 270 if sg < 0 else 360, fill=c(BONE_M), width=P(6))
    # ánh sáng ngọc ở lưng
    im.alpha_composite(glowdisc(im.size, cx, btop + 90, 120, TEAL, 2, .35))
    d = ImageDraw.Draw(im)
    # đống đầu lâu hai bên bục
    for sg in (-1, 1):
        for row in range(7):
            n = 9 - row
            for i in range(n):
                px = cx + sg * (400 + (i - (n - 1) / 2) * 34 + 130 + 0); py = FLOOR - 16 - row * 25
                skull(d, px - sg * 20, py, 15, .55 + .25 * rng.random(), eyes=TEAL if rng.random() < .08 else None, jaw=True)
        for k in range(5):
            bone(d, cx + sg * (360 + k * 34), FLOOR - 4, cx + sg * (560 + k * 40), FLOOR - 40 - k * 6, 6)
    # đuốc đầu lâu bên bục
    brazier(im, cx - 470, FLOOR, 1.5); brazier(im, cx + 470, FLOOR, 1.5)
    brazier(im, cx - 640, FLOOR, 1.2); brazier(im, cx + 640, FLOOR, 1.2)
    full = down(outline(im, (4, 10, 14), 2), w)
    sc = .8      # thu nhỏ quanh chân ngai để vương miện nằm gọn dưới trần
    small = full.resize((int(w * sc), int(H * sc)), Image.LANCZOS)
    out = Image.new('RGBA', (w, H), (0, 0, 0, 0)); out.alpha_composite(small, (int(cx - cx * sc), int(FLOOR - FLOOR * sc)))
    return out

# ------------------------------------------------------------------ SÀN (gạch lặp 256x108) + vòng rune lớn (sprite riêng)
def make_floor_tile():
    w, h = 256, 108
    a = np.zeros((h, w, 3), np.float32); a[:] = (22, 40, 46)
    im = Image.fromarray(a.astype(np.uint8), 'RGB').convert('RGBA'); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w, 8], fill=c((70, 106, 108))); d.rectangle([0, 8, w, 11], fill=c((10, 20, 24)))
    for row, y in enumerate((11, 56)):
        for x in range(-64 * (row % 2) * 0, w, 128):
            xx = x + (64 if row % 2 else 0)
            d.rectangle([xx, y, xx + 127, y + 44], outline=c((10, 22, 26)), width=2)
            tone = int(rng.uniform(-6, 8)); d.rectangle([xx + 2, y + 2, xx + 125, y + 42], fill=c((28 + tone, 50 + tone, 56 + tone)))
            d.line([(xx + 2, y + 3), (xx + 125, y + 3)], fill=c((52, 84, 88)), width=1)
    return im

def make_rune_floor():
    """vòng rune sáng trên sàn (nhìn nghiêng, elip), rộng 900 px"""
    w, h = 900, 120
    im = canvas(w, h); d = ImageDraw.Draw(im)
    cx, cy = w / 2, 60
    for rx, ry, wd, col in ((440, 54, 6, TEAL_D), (410, 49, 2.4, TEAL), (330, 40, 2, TEAL_D), (210, 26, 2, TEAL_D)):
        d.ellipse([P(cx - rx), P(cy - ry), P(cx + rx), P(cy + ry)], outline=c(col), width=P(wd))
    for k in range(36):
        a = k * math.tau / 36; d.line([(P(cx + 410 * math.cos(a)), P(cy + 49 * math.sin(a))), (P(cx + 440 * math.cos(a)), P(cy + 54 * math.sin(a)))], fill=c(TEAL), width=P(2.2))
    for k in range(10):
        a = k * math.tau / 10 + .2; x, y = cx + 370 * math.cos(a), cy + 45 * math.sin(a)
        d.polygon(pts([(x, y - 6), (x + 6, y + 3), (x - 6, y + 3)]), outline=c(TEAL), width=P(1.6))
    im = im.filter(ImageFilter.GaussianBlur(.6))
    gl = im.filter(ImageFilter.GaussianBlur(K * 5)); out = Image.new('RGBA', im.size, (0, 0, 0, 0)); out.alpha_composite(gl); out.alpha_composite(im)
    return down(out, w, h)

def make_carpet():
    """thảm tím dài trải trên sàn, nhìn thẳng ngang (chỉ là dải sát đường sàn), 1000x20"""
    w, h = 1000, 26
    im = Image.new('RGBA', (w, h), c(PURPLE)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w, 3], fill=c(PURPLE_L)); d.rectangle([0, h - 5, w, h], fill=c(GOLD_D)); d.rectangle([0, h - 5, w, h - 3], fill=c(GOLD))
    for x in range(10, w, 34): d.polygon([(x, 8), (x + 8, 13), (x, 18), (x - 8, 13)], outline=c(GOLD), width=1)
    return im

# ------------------------------------------------------------------ TIỀN CẢNH (parallax -.55, lặp 1500)
def make_foreground():
    w = 1500; im = canvas(w); d = ImageDraw.Draw(im)
    # xích treo đầu lâu / đèn lồng từ trần
    for x, ln, s in ((150, 270, 1.0), (520, 190, .8), (980, 330, 1.1), (1300, 220, .9)):
        d.line([(P(x), 0), (P(x), P(ln))], fill=c(IRON_M), width=P(5))
        for y in range(8, int(ln), 22): d.ellipse([P(x - 5), P(y), P(x + 5), P(y + 16)], outline=c(IRON_L), width=P(2.4))
        skull(d, x, ln + 34 * s, 28 * s, .8, eyes=TEAL)
        d.polygon(pts([(x - 10, ln + 2), (x + 10, ln + 2), (x + 6, ln + 18), (x - 6, ln + 18)]), fill=c(GOLD_D))
        im.alpha_composite(glowdisc(im.size, x, ln + 34 * s, 70 * s, TEAL, 2, .4)); d = ImageDraw.Draw(im)
    # xương sườn vòm từ trần
    for x0 in (0, 750):
        for k in range(7):
            pl = [(x0 + 375 - 340 * math.cos(i / 20 * math.pi * .5), 0 + 38 + k * 12 + 42 * math.sin(i / 20 * math.pi) * (1 + k * .1)) for i in range(21)]
        for sg in (-1, 1):
            for k in range(7):
                pl = [(x0 + 375 + sg * (360 * (1 - math.cos(i / 20 * math.pi / 2))), 20 + k * 9 + 60 * math.sin(i / 20 * math.pi / 2)) for i in range(21)]
                d.line(pts(pl), fill=c(BONE_D), width=P(10 - k * .8)); d.line(pts(pl), fill=c(BONE_M), width=P(6 - k * .5))
    # đống xương / đầu lâu ở góc dưới (tối, gần camera)
    for x in (80, 1180):
        for row in range(4):
            n = 6 - row
            for i in range(n):
                px = x + (i - (n - 1) / 2) * 38 + rng.uniform(-6, 6); py = FLOOR + 80 - row * 30
                skull(d, px, py, 20, .38 + .1 * rng.random(), jaw=True)
    out = Image.new('RGBA', im.size, (0, 0, 0, 0)); out.alpha_composite(outline(im, (2, 6, 8), 2))
    return down(out, w)

if __name__ == '__main__':
    import sys, os
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for name, fn in (('boss_wall', make_wall), ('boss_backdrop', make_backdrop), ('boss_pillars', make_pillars), ('boss_throne', make_throne), ('boss_floor', make_floor_tile), ('boss_runes', make_rune_floor), ('boss_foreground', make_foreground)):
        fn().save(os.path.join(out, name + '.png')); print(name)
