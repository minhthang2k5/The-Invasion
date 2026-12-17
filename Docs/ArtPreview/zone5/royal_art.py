"""Đại sảnh boss phiên bản hoàng gia (không đầu lâu): ngai vỏ sò khổng lồ, rose window kính màu, cột san hô dát vàng, màn tím.
Cùng tên layer và kích thước với boss_art.py."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import boss_art as B
from boss_art import (H, FLOOR, K, P, pts, c, canvas, down, glowdisc, outline, rng, GOLD, GOLD_D, GOLD_L, PURPLE, PURPLE_D, PURPLE_L, TEAL, TEAL_D, IRON, IRON_M, IRON_L, flame)

MAR_D = (12, 30, 40); MAR = (34, 64, 78); MAR_M = (60, 100, 112); MAR_L = (120, 170, 176); MAR_X = (176, 214, 214)
INDIGO = (28, 30, 86); INDIGO_L = (60, 70, 150); PEARL = (236, 244, 244); PEARL_D = (150, 176, 184)

def pearl(d, x, y, r):
    d.ellipse([P(x - r - .8), P(y - r - .8), P(x + r + .8), P(y + r + .8)], fill=c(PEARL_D)); d.ellipse([P(x - r), P(y - r), P(x + r), P(y + r)], fill=c(PEARL))
    d.ellipse([P(x - r * .6), P(y - r * .7), P(x - r * .05), P(y - r * .15)], fill=c((255, 255, 255)))

def trident(d, x, y, s, col=GOLD, dark=GOLD_D, gem=True):
    d.line([(P(x), P(y - 8 * s)), (P(x), P(y + 40 * s))], fill=c(dark), width=P(5 * s)); d.line([(P(x), P(y - 8 * s)), (P(x), P(y + 40 * s))], fill=c(col), width=P(3 * s))
    for dx in (-11, 11):
        d.line([(P(x + dx * s), P(y - 10 * s)), (P(x + dx * s), P(y + 6 * s))], fill=c(col), width=P(2.8 * s))
        d.polygon(pts([(x + dx * s - 4 * s, y - 9 * s), (x + dx * s, y - 22 * s), (x + dx * s + 4 * s, y - 9 * s)]), fill=c(col))
    d.arc([P(x - 11 * s), P(y - 8 * s), P(x + 11 * s), P(y + 8 * s)], 0, 180, fill=c(col), width=P(2.8 * s))
    d.polygon(pts([(x - 5 * s, y - 9 * s), (x, y - 30 * s), (x + 5 * s, y - 9 * s)]), fill=c(col))
    if gem: d.ellipse([P(x - 3 * s), P(y - 3 * s), P(x + 3 * s), P(y + 3 * s)], fill=c(TEAL))

# ------------------------------------------------------------------ TƯỜNG (lặp 760): panel đá cẩm thạch + cửa sổ nhọn
def make_wall():
    w = 760; cx = w // 2
    Y, X = np.mgrid[0:H * K, 0:w * K].astype(np.float32)
    t = np.clip(Y / (H * K), 0, 1)[..., None]
    a = np.array((10, 24, 36), np.float32) * (1 - t) + np.array((22, 54, 68), np.float32) * t
    im = Image.fromarray(a.astype(np.uint8), 'RGB').convert('RGBA'); d = ImageDraw.Draw(im)
    # panel lớn viền vàng mảnh
    for x0 in (0, 380):
        d.rectangle([P(x0 + 16), P(110), P(x0 + 364), P(FLOOR - 70)], outline=c(MAR_D), width=P(4)); d.rectangle([P(x0 + 22), P(116), P(x0 + 358), P(FLOOR - 76)], outline=c(GOLD_D, 150), width=P(1.6))
    # cửa sổ nhọn cao ở giữa
    top, bot, wd = 120, 590, 88
    pts_ = [(cx - wd, bot), (cx - wd, top + 140), (cx - wd * .72, top + 66), (cx - wd * .32, top + 16), (cx, top - 14), (cx + wd * .32, top + 16), (cx + wd * .72, top + 66), (cx + wd, top + 140), (cx + wd, bot)]
    m = Image.new('L', im.size, 0); ImageDraw.Draw(m).polygon(pts(pts_), fill=255)
    g = np.zeros((H * K, w * K, 3), np.float32); tt = np.clip((Y - top * K) / ((bot - top) * K), 0, 1)[..., None]
    g[:] = np.array((26, 96, 128), np.float32) * (1 - tt) + np.array((120, 238, 228), np.float32) * tt
    gl = Image.fromarray(g.astype(np.uint8), 'RGB').convert('RGBA'); gl.putalpha(m); im.alpha_composite(gl); d = ImageDraw.Draw(im)
    for xx in (cx - wd * .5, cx, cx + wd * .5): d.line([(P(xx), P(top + 20)), (P(xx), P(bot))], fill=c((12, 24, 30)), width=P(5))
    for yy in (top + 170, top + 290, top + 400): d.line([(P(cx - wd), P(yy)), (P(cx + wd), P(yy))], fill=c((12, 24, 30)), width=P(5))
    d.ellipse([P(cx - 30), P(top + 60), P(cx + 30), P(top + 120)], outline=c((12, 24, 30)), width=P(5))
    for k in range(8): ang = k * math.pi / 4; d.line([(P(cx), P(top + 90)), (P(cx + 30 * math.cos(ang)), P(top + 90 + 30 * math.sin(ang)))], fill=c((12, 24, 30)), width=P(3))
    d.line(pts(pts_ + [pts_[0]]), fill=c(MAR_M), width=P(14), joint='curve'); d.line(pts(pts_ + [pts_[0]]), fill=c(GOLD), width=P(2.6), joint='curve')
    d.rectangle([P(cx - wd - 22), P(bot), P(cx + wd + 22), P(bot + 16)], fill=c(MAR_M)); d.rectangle([P(cx - wd - 22), P(bot), P(cx + wd + 22), P(bot + 4)], fill=c(MAR_L))
    im.alpha_composite(glowdisc(im.size, cx, bot - 60, 220, (90, 230, 220), 2.0, .35)); d = ImageDraw.Draw(im)
    # chân tường: dado chạm sóng
    d.rectangle([0, P(FLOOR - 56), P(w), P(FLOOR)], fill=c(MAR_D)); d.rectangle([0, P(FLOOR - 56), P(w), P(FLOOR - 50)], fill=c(MAR_M)); d.rectangle([0, P(FLOOR - 52), P(w), P(FLOOR - 50)], fill=c(GOLD_D))
    for x in range(0, w, 38):
        d.arc([P(x), P(FLOOR - 44), P(x + 38), P(FLOOR - 12)], 180, 360, fill=c(MAR_L), width=P(2.4)); d.arc([P(x + 8), P(FLOOR - 38), P(x + 30), P(FLOOR - 18)], 180, 360, fill=c(MAR_M), width=P(2))
    # diềm trần: đường vàng + ngọc trai
    d.rectangle([0, 0, P(w), P(44)], fill=c(MAR_D)); d.rectangle([0, P(38), P(w), P(48)], fill=c(MAR_M)); d.rectangle([0, P(44), P(w), P(47)], fill=c(GOLD))
    for x in range(19, w, 38): pearl(d, x, 22, 6)
    return down(im, w)

# ------------------------------------------------------------------ PHÔNG SAU NGAI: rose window kính màu + tia sáng
BACK_W = 1500
def make_backdrop():
    w = BACK_W; cx = w // 2; rc = (cx, 292); R = 290
    im = canvas(w); d = ImageDraw.Draw(im)
    im.alpha_composite(glowdisc(im.size, cx, 300, 700, (50, 170, 190), 2.2, .5)); d = ImageDraw.Draw(im)
    # vòm đá lớn bao quanh
    def arch(wh, top, bot=FLOOR):
        return [(cx - wh, bot), (cx - wh, top + 250), (cx - wh * .86, top + 130), (cx - wh * .5, top + 40), (cx, top - 6), (cx + wh * .5, top + 40), (cx + wh * .86, top + 130), (cx + wh, top + 250), (cx + wh, bot)]
    d.polygon(pts(arch(420, -20)), fill=c(MAR_D)); d.polygon(pts(arch(404, -10)), fill=c(MAR)); d.polygon(pts(arch(372, 10)), fill=c((18, 40, 52)))
    d.line(pts(arch(404, -10)[1:-1]), fill=c(MAR_L), width=P(3)); d.line(pts(arch(372, 10)[1:-1]), fill=c(GOLD_D), width=P(3))
    for i, (x, y) in enumerate(arch(388, 0)[1:-1]):
        if i % 2 == 0: pearl(d, x, y, 4.6)
    # rose window: 24 cánh kính màu
    cols = [(24, 120, 150), (90, 40, 150), (30, 170, 170), (60, 50, 130)]
    for ring_r0, ring_r1, n, off in ((120, R - 22, 24, 0), (54, 120, 12, .5)):
        for k in range(n):
            a0 = (k + off) * math.tau / n; a1 = (k + 1 + off) * math.tau / n
            col = cols[(k + (2 if ring_r0 < 100 else 0)) % 4]
            poly = [(rc[0] + ring_r0 * math.cos(a0), rc[1] + ring_r0 * math.sin(a0)), (rc[0] + ring_r1 * math.cos(a0), rc[1] + ring_r1 * math.sin(a0)), (rc[0] + ring_r1 * math.cos((a0 + a1) / 2) * 1.0, rc[1] + ring_r1 * math.sin((a0 + a1) / 2)),
                    (rc[0] + ring_r1 * math.cos(a1), rc[1] + ring_r1 * math.sin(a1)), (rc[0] + ring_r0 * math.cos(a1), rc[1] + ring_r0 * math.sin(a1))]
            d.polygon(pts(poly), fill=c(col), outline=c((10, 16, 24)))
            mx = (poly[0][0] + poly[3][0]) / 2; my = (poly[0][1] + poly[3][1]) / 2
            lx = rc[0] + (ring_r0 + ring_r1) / 2 * math.cos((a0 + a1) / 2); ly = rc[1] + (ring_r0 + ring_r1) / 2 * math.sin((a0 + a1) / 2)
            d.ellipse([P(lx - 5), P(ly - 5), P(lx + 5), P(ly + 5)], fill=c(tuple(min(255, v + 90) for v in col)))
    for rr, wd, col in ((R, 14, MAR_M), (R - 20, 4, GOLD), (R + 8, 3, MAR_L), (120, 5, GOLD_D), (54, 5, GOLD_D)):
        d.ellipse([P(rc[0] - rr), P(rc[1] - rr), P(rc[0] + rr), P(rc[1] + rr)], outline=c(col), width=P(wd))
    for k in range(24): ang = k * math.tau / 24; pearl(d, rc[0] + (R + 2) * math.cos(ang), rc[1] + (R + 2) * math.sin(ang), 4.4)
    d.ellipse([P(rc[0] - 54), P(rc[1] - 54), P(rc[0] + 54), P(rc[1] + 54)], fill=c((16, 36, 46)))
    # trung tâm: đinh ba vàng
    im.alpha_composite(glowdisc(im.size, rc[0], rc[1], 60, (150, 255, 240), 2, .8)); d = ImageDraw.Draw(im)
    trident(d, rc[0], rc[1] - 8, 1.5)
    # tia sáng đổ xuống
    rays = Image.new('RGBA', im.size, (0, 0, 0, 0)); rd = ImageDraw.Draw(rays)
    for k, ox in enumerate((-300, -150, 0, 150, 300)):
        rd.polygon(pts([(rc[0] + ox * .4, rc[1] + R * .6), (rc[0] + ox * .4 + 34, rc[1] + R * .6), (rc[0] + ox * 1.9 + 100, FLOOR), (rc[0] + ox * 1.9 - 100, FLOOR)]), fill=c((140, 240, 235), 36))
    rays = rays.filter(ImageFilter.GaussianBlur(K * 6)); im.alpha_composite(rays)
    return down(im, w)

# ------------------------------------------------------------------ CỘT SAN HÔ DÁT VÀNG (chu kỳ 640)
def make_pillars():
    P_ = 640; cx = P_ // 2
    im = canvas(P_); d = ImageDraw.Draw(im)
    # sườn vòm nối hai cột + dải vàng
    for sg in (-1, 1):
        for k in range(3):
            ox = cx + sg * 50; pl = [(ox + sg * 270 * i / 20, 118 - 24 * k - 74 * math.sin(i / 20 * math.pi * .5) ** .9 + 12 * k * i / 20) for i in range(21)]
            d.line(pts(pl), fill=c(MAR_D), width=P(12 - k * 2)); d.line(pts(pl), fill=c(MAR_M if k else GOLD_D), width=P(8 - k * 2)); 
            if k == 0: d.line(pts(pl), fill=c(GOLD), width=P(3))
    # thân cột
    x0, x1 = cx - 40, cx + 40
    d.rectangle([P(x0), P(96), P(x1), P(FLOOR - 40)], fill=c(MAR_D)); d.rectangle([P(x0 + 3), P(96), P(x1 - 3), P(FLOOR - 40)], fill=c(MAR)); d.rectangle([P(x0 + 3), P(96), P(x0 + 16), P(FLOOR - 40)], fill=c(MAR_M)); d.rectangle([P(x1 - 12), P(96), P(x1 - 3), P(FLOOR - 40)], fill=c(MAR_D))
    for f in (-24, -8, 8, 24): d.line([(P(cx + f), P(116)), (P(cx + f), P(FLOOR - 56))], fill=c(MAR_D, 190), width=P(2))
    # dây san hô vàng xoắn quanh cột
    for ph in (0, math.pi):
        pl = [(cx + 34 * math.sin(y / 38 + ph), y) for y in range(118, FLOOR - 56, 4)]
        d.line(pts(pl), fill=c(GOLD_D), width=P(7)); d.line(pts(pl), fill=c(GOLD), width=P(4)); d.line([(P(x - 1), P(y)) for x, y in pl], fill=c(GOLD_L), width=P(1.2))
        for i in range(0, len(pl), 12): pearl(d, pl[i][0], pl[i][1], 3.6)
    # đầu cột: sóng cuộn + đĩa vàng
    d.rectangle([P(x0 - 16), P(74), P(x1 + 16), P(100)], fill=c(MAR_D)); d.rectangle([P(x0 - 14), P(74), P(x1 + 14), P(84)], fill=c(MAR_L)); d.rectangle([P(x0 - 16), P(96), P(x1 + 16), P(101)], fill=c(GOLD))
    for sg in (-1, 1):
        d.arc([P(cx + sg * 40 - 18), P(48), P(cx + sg * 40 + 18), P(84)], 90 if sg > 0 else 270, 450 if sg > 0 else 630, fill=c(GOLD), width=P(5))
    pearl(d, cx, 58, 9)
    # chân cột
    d.polygon(pts([(x0 - 22, FLOOR), (x1 + 22, FLOOR), (x1 + 12, FLOOR - 44), (x0 - 12, FLOOR - 44)]), fill=c(MAR_D)); d.rectangle([P(x0 - 10), P(FLOOR - 44), P(x1 + 10), P(FLOOR - 36)], fill=c(MAR_L))
    d.rectangle([P(x0 - 20), P(FLOOR - 12), P(x1 + 20), P(FLOOR)], fill=c(MAR)); d.rectangle([P(x0 - 20), P(FLOOR - 12), P(x1 + 20), P(FLOOR - 9)], fill=c(GOLD))
    # băng rôn tím treo cạnh cột
    for sg in (-1, 1):
        bx = cx + sg * 190; d.rectangle([P(bx - 36), P(112), P(bx + 36), P(120)], fill=c(GOLD_D)); d.rectangle([P(bx - 36), P(112), P(bx + 36), P(115)], fill=c(GOLD))
        poly = [(bx - 32, 120), (bx + 32, 120), (bx + 32, 380), (bx, 410), (bx - 32, 380)]
        d.polygon(pts(poly), fill=c(PURPLE_D)); d.polygon(pts([(bx - 28, 122), (bx + 28, 122), (bx + 28, 376), (bx, 402), (bx - 28, 376)]), fill=c(PURPLE))
        d.polygon(pts([(bx - 28, 122), (bx - 14, 122), (bx - 14, 388), (bx - 28, 376)]), fill=c(PURPLE_L))
        d.line(pts([(bx - 28, 124), (bx + 28, 124)]), fill=c(GOLD), width=P(2)); d.line(pts([(bx - 28, 376), (bx, 402), (bx + 28, 376)]), fill=c(GOLD), width=P(2.4))
        trident(d, bx, 230, 1.2)
        for tx in (bx - 24, bx, bx + 24): d.ellipse([P(tx - 3), P(405 - 6 * (tx == bx) - 3 * (tx != bx)), P(tx + 3), P(412 - 6 * (tx == bx) - 3 * (tx != bx))], fill=c(GOLD))
    # đèn tường treo lửa teal
    out = outline(im, (4, 10, 14), 1)
    for sg in (-1, 1):
        x = cx + sg * 78; d2 = ImageDraw.Draw(out); d2.line([(P(cx + sg * 40), P(300)), (P(x), P(300))], fill=c(GOLD_D), width=P(5)); d2.polygon(pts([(x - 14, 298), (x + 14, 298), (x + 8, 322), (x - 8, 322)]), fill=c(GOLD)); flame(out, x, 298, 1.0)
    out.alpha_composite(glowdisc(out.size, cx, FLOOR, 300, (60, 160, 170), 1.6, .35))
    return down(out, P_)

# ------------------------------------------------------------------ NGAI VỎ SÒ
THR_W = 1600
def make_throne():
    w = THR_W; cx = w // 2
    im = canvas(w); d = ImageDraw.Draw(im)
    # bục nhiều bậc: mặt bậc có đường vàng + gờ sóng
    steps = [(900, 24), (780, 24), (660, 24), (540, 28)]
    y = FLOOR
    for (sw, sh) in steps:
        d.rectangle([P(cx - sw / 2), P(y - sh), P(cx + sw / 2), P(y)], fill=c(MAR_D)); d.rectangle([P(cx - sw / 2 + 3), P(y - sh + 3), P(cx + sw / 2 - 3), P(y)], fill=c(MAR))
        d.rectangle([P(cx - sw / 2), P(y - sh), P(cx + sw / 2), P(y - sh + 5)], fill=c(MAR_L)); d.rectangle([P(cx - sw / 2), P(y - sh + 5), P(cx + sw / 2), P(y - sh + 7)], fill=c(GOLD))
        for x in range(int(cx - sw / 2 + 16), int(cx + sw / 2 - 10), 30):
            d.arc([P(x), P(y - sh + 10), P(x + 30), P(y - 2)], 180, 360, fill=c(MAR_M), width=P(2))
        y -= sh
    ty = y
    cw = 170; yy = FLOOR
    for (sw, sh) in steps:
        d.rectangle([P(cx - cw / 2 - 4), P(yy - sh), P(cx + cw / 2 + 4), P(yy)], fill=c(GOLD_D)); d.rectangle([P(cx - cw / 2), P(yy - sh), P(cx + cw / 2), P(yy)], fill=c(PURPLE)); d.rectangle([P(cx - cw / 2), P(yy - sh), P(cx - cw / 2 + 16), P(yy)], fill=c(PURPLE_L)); d.rectangle([P(cx + cw / 2 - 6), P(yy - sh), P(cx + cw / 2), P(yy)], fill=c(PURPLE_D))
        yy -= sh
    # ---- hai cột ngọn mác hai bên ngai
    for sg in (-1, 1):
        sx = cx + sg * 250
        d.polygon(pts([(sx - 22, ty), (sx + 22, ty), (sx + 12, ty - 330), (sx, ty - 410), (sx - 12, ty - 330)]), fill=c(MAR_D)); d.polygon(pts([(sx - 17, ty), (sx + 17, ty), (sx + 8, ty - 326), (sx, ty - 398), (sx - 8, ty - 326)]), fill=c(MAR_M))
        d.polygon(pts([(sx - 17, ty), (sx - 5, ty), (sx - 2, ty - 330), (sx, ty - 398), (sx - 8, ty - 326)]), fill=c(MAR_L))
        for k in range(5): d.rectangle([P(sx - 20 + k), P(ty - 70 - k * 62), P(sx + 20 - k), P(ty - 62 - k * 62)], fill=c(GOLD_D)); d.rectangle([P(sx - 20 + k), P(ty - 70 - k * 62), P(sx + 20 - k), P(ty - 66 - k * 62)], fill=c(GOLD))
        trident(d, sx, ty - 430, 1.5)
    # ---- lưng ngai: vỏ sò quạt (nửa trên)
    fc = (cx, ty - 140); Rf = 235
    for lay, (rad, ca, cb) in enumerate(((Rf, INDIGO, PURPLE_D), (Rf - 58, PURPLE, INDIGO), (Rf - 120, INDIGO_L, PURPLE))):
        n = 15 - lay * 2
        for k in range(n):
            a0 = math.pi + math.pi * k / n; a1 = math.pi + math.pi * (k + 1) / n
            poly = [fc] + [(fc[0] + rad * math.cos(a0 + (a1 - a0) * i / 8), fc[1] + rad * math.sin(a0 + (a1 - a0) * i / 8) * 1.18) for i in range(9)]
            d.polygon(pts(poly), fill=c(ca if k % 2 == 0 else cb), outline=c((8, 10, 30)))
            mid = (a0 + a1) / 2; d.line([(P(fc[0] + (rad - 54 if lay == 0 else 0) * math.cos(mid)), P(fc[1] + (rad - 54 if lay == 0 else 0) * math.sin(mid) * 1.18)), (P(fc[0] + (rad - 8) * math.cos(mid)), P(fc[1] + (rad - 8) * math.sin(mid) * 1.18))], fill=c(GOLD_D), width=P(2.4))
    # đai vàng bao rìa vỏ sò + ngọc trai đầu mỗi sườn
    rim = [(fc[0] + (Rf + 4) * math.cos(math.pi + math.pi * i / 60), fc[1] + (Rf + 4) * math.sin(math.pi + math.pi * i / 60) * 1.18) for i in range(61)]
    d.line(pts(rim), fill=c(GOLD_D), width=P(12), joint='curve'); d.line(pts(rim), fill=c(GOLD), width=P(7), joint='curve'); d.line([(P(x), P(y - 2)) for x, y in rim], fill=c(GOLD_L), width=P(2), joint='curve')
    for k in range(16):
        a = math.pi + math.pi * k / 15; pearl(d, fc[0] + (Rf + 6) * math.cos(a), fc[1] + (Rf + 6) * math.sin(a) * 1.18, 6.4)
    # bản lề vỏ sò (đáy): bệ vàng
    d.polygon(pts([(cx - 130, ty - 70), (cx + 130, ty - 70), (cx + 96, ty - 150), (cx - 96, ty - 150)]), fill=c(MAR_D)); d.polygon(pts([(cx - 120, ty - 72), (cx + 120, ty - 72), (cx + 90, ty - 146), (cx - 90, ty - 146)]), fill=c((22, 18, 60)))
    # vương miện: đinh ba trên đỉnh
    topy = fc[1] - Rf * 1.18
    d.rectangle([P(cx - 60), P(topy - 6), P(cx + 60), P(topy + 10)], fill=c(GOLD_D)); d.rectangle([P(cx - 60), P(topy - 6), P(cx + 60), P(topy + 2)], fill=c(GOLD))
    for dx, h_ in ((-44, 34), (-22, 48), (0, 66), (22, 48), (44, 34)):
        d.polygon(pts([(cx + dx - 9, topy - 4), (cx + dx, topy - h_), (cx + dx + 9, topy - 4)]), fill=c(GOLD)); d.polygon(pts([(cx + dx - 9, topy - 4), (cx + dx, topy - h_), (cx + dx - 2, topy - 4)]), fill=c(GOLD_L))
        pearl(d, cx + dx, topy - h_ - 4, 4.4)
    im.alpha_composite(glowdisc(im.size, cx, ty - 220, 260, (140, 120, 255), 2, .22)); d = ImageDraw.Draw(im)
    # ghế
    d.rectangle([P(cx - 120), P(ty - 74), P(cx + 120), P(ty)], fill=c(MAR_D)); d.rectangle([P(cx - 116), P(ty - 70), P(cx + 116), P(ty)], fill=c(MAR)); d.rectangle([P(cx - 120), P(ty - 74), P(cx + 120), P(ty - 66)], fill=c(GOLD))
    for x in range(int(cx - 100), int(cx + 100), 40): d.arc([P(x), P(ty - 60), P(x + 40), P(ty - 8)], 180, 360, fill=c(MAR_L), width=P(2.4))
    d.rectangle([P(cx - 104), P(ty - 112), P(cx + 104), P(ty - 70)], fill=c(PURPLE_D)); d.rectangle([P(cx - 100), P(ty - 108), P(cx + 100), P(ty - 74)], fill=c(PURPLE)); d.rectangle([P(cx - 100), P(ty - 108), P(cx + 100), P(ty - 98)], fill=c(PURPLE_L))
    for i in range(1, 5): d.line([(P(cx - 100 + i * 40), P(ty - 106)), (P(cx - 100 + i * 40), P(ty - 76))], fill=c(PURPLE_D), width=P(2)); pearl(d, cx - 100 + i * 40, ty - 90, 3.4)
    d.rectangle([P(cx - 104), P(ty - 114), P(cx + 104), P(ty - 108)], fill=c(GOLD))
    # tay vịn: sóng cuộn vàng + ngọc trai lớn
    for sg in (-1, 1):
        ax = cx + sg * 134
        d.rectangle([P(ax - 13), P(ty - 134), P(ax + 13), P(ty - 4)], fill=c(MAR_D)); d.rectangle([P(ax - 10), P(ty - 134), P(ax + 10), P(ty - 4)], fill=c(MAR_M)); d.rectangle([P(ax - 10), P(ty - 134), P(ax - 4), P(ty - 4)], fill=c(MAR_L))
        d.arc([P(ax - 28 + (sg > 0) * 6), P(ty - 168), P(ax + 28 + (sg > 0) * 6), P(ty - 110)], 0 if sg > 0 else 180, 270 if sg > 0 else 450, fill=c(GOLD_D), width=P(9)); d.arc([P(ax - 28 + (sg > 0) * 6), P(ty - 168), P(ax + 28 + (sg > 0) * 6), P(ty - 110)], 0 if sg > 0 else 180, 270 if sg > 0 else 450, fill=c(GOLD), width=P(5))
        d.rectangle([P(ax - 20), P(ty - 142), P(ax + 20), P(ty - 130)], fill=c(GOLD_D)); d.rectangle([P(ax - 20), P(ty - 142), P(ax + 20), P(ty - 136)], fill=c(GOLD))
        im.alpha_composite(glowdisc(im.size, ax, ty - 168, 40, TEAL, 2, .55)); d = ImageDraw.Draw(im); pearl(d, ax, ty - 160, 15)
    # ---- châu báu hai bên bục: đống vàng + rương + ngọc trai + đèn đứng
    def coins(px, base, wd, hh):
        for _ in range(int(wd * hh / 40)):
            x = px + rng.uniform(-1, 1) * wd * (1 - rng.uniform(0, 1) ** .6 * .0); frac = 1 - abs(x - px) / wd; y = base - rng.uniform(0, 1) * hh * frac ** 1.3
            r = rng.uniform(5, 8); col = (GOLD, GOLD_D, GOLD_L)[rng.integers(0, 3)]
            d.ellipse([P(x - r), P(y - r * .55), P(x + r), P(y + r * .55)], fill=c(col), outline=c(GOLD_D)); d.line([(P(x - r * .5), P(y - r * .2)), (P(x + r * .1), P(y - r * .3))], fill=c((255, 250, 210)), width=1)
        for _ in range(int(wd * hh / 700)):
            x = px + rng.uniform(-.7, .7) * wd; frac = 1 - abs(x - px) / wd; pearl(d, x, base - rng.uniform(.1, 1) * hh * frac ** 1.3 - 3, rng.uniform(4, 6))
    for sg in (-1, 1):
        px = cx + sg * 540
        coins(px, FLOOR - 4, 150, 90)
        # rương
        chx = px + sg * 150; d.rectangle([P(chx - 46), P(FLOOR - 60), P(chx + 46), P(FLOOR - 4)], fill=c((42, 22, 40))); d.rectangle([P(chx - 46), P(FLOOR - 60), P(chx + 46), P(FLOOR - 50)], fill=c(GOLD_D))
        d.pieslice([P(chx - 46), P(FLOOR - 92), P(chx + 46), P(FLOOR - 28)], 180, 360, fill=c((58, 32, 60))); d.arc([P(chx - 46), P(FLOOR - 92), P(chx + 46), P(FLOOR - 28)], 180, 360, fill=c(GOLD), width=P(3.4))
        for xx in (chx - 28, chx, chx + 28): d.line([(P(xx), P(FLOOR - 76)), (P(xx), P(FLOOR - 4))], fill=c(GOLD), width=P(3))
        d.rectangle([P(chx - 7), P(FLOOR - 58), P(chx + 7), P(FLOOR - 40)], fill=c(GOLD_L)); pearl(d, chx - sg * 20, FLOOR - 70, 9)
        # đèn đứng vàng
        lx = cx + sg * 380; d.polygon(pts([(lx - 18, FLOOR), (lx + 18, FLOOR), (lx + 5, FLOOR - 30), (lx - 5, FLOOR - 30)]), fill=c(GOLD_D)); d.rectangle([P(lx - 4), P(FLOOR - 190), P(lx + 4), P(FLOOR - 30)], fill=c(GOLD)); d.rectangle([P(lx - 4), P(FLOOR - 190), P(lx - 1), P(FLOOR - 30)], fill=c(GOLD_L))
        for yv in (FLOOR - 70, FLOOR - 120): d.ellipse([P(lx - 8), P(yv - 6), P(lx + 8), P(yv + 6)], fill=c(GOLD)); 
        d.polygon(pts([(lx - 34, FLOOR - 218), (lx + 34, FLOOR - 218), (lx + 18, FLOOR - 188), (lx - 18, FLOOR - 188)]), fill=c(GOLD_D)); d.rectangle([P(lx - 34), P(FLOOR - 220), P(lx + 34), P(FLOOR - 214)], fill=c(GOLD))
        flame(im, lx, FLOOR - 218, 1.5); d = ImageDraw.Draw(im)
    return down(outline(im, (4, 10, 14), 2), w)

def make_floor_tile():
    w, h = 256, 108
    a = np.zeros((h, w, 3), np.float32); a[:] = (16, 34, 44)
    im = Image.fromarray(a.astype(np.uint8), 'RGB').convert('RGBA'); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w, 9], fill=c((84, 126, 132))); d.rectangle([0, 9, w, 12], fill=c((8, 18, 22))); d.line([(0, 1), (w, 1)], fill=c(GOLD), width=2)
    for row, y in enumerate((12, 58)):
        for x in range(0, w, 128):
            xx = x + (64 if row % 2 else 0)
            tone = int(rng.uniform(-5, 8)); d.rectangle([xx, y, xx + 127, y + 45], fill=c((20 + tone, 44 + tone, 56 + tone)), outline=c((8, 18, 22)), width=2)
            d.line([(xx + 2, y + 3), (xx + 125, y + 3)], fill=c((60, 100, 110)), width=1)
            d.line([(xx + 20, y + 10), (xx + 54, y + 40)], fill=c((70, 112, 120), 70), width=1)       # vệt phản chiếu bóng loáng
    return im

def make_rune_floor():
    """ngôi sao la bàn vương giả (nhìn nghiêng) dưới ngai"""
    w, h = 1000, 120
    im = canvas(w, h); d = ImageDraw.Draw(im); cx, cy = w / 2, 60
    for rx, ry, wd, col in ((480, 56, 6, GOLD_D), (470, 54, 2.6, GOLD), (420, 48, 2, TEAL_D), (300, 34, 2.4, GOLD_D), (180, 21, 2, TEAL_D)):
        d.ellipse([P(cx - rx), P(cy - ry), P(cx + rx), P(cy + ry)], outline=c(col), width=P(wd))
    for k in range(8):   # cánh la bàn
        a = k * math.pi / 4; L = 470 if k % 2 == 0 else 330
        d.polygon(pts([(cx + 34 * math.cos(a + .35), cy + 4 * math.sin(a + .35)), (cx + L * math.cos(a), cy + L * .114 * math.sin(a)), (cx + 34 * math.cos(a - .35), cy + 4 * math.sin(a - .35))]), outline=c(GOLD), width=P(2))
    for k in range(48): a = k * math.tau / 48; d.line([(P(cx + 420 * math.cos(a)), P(cy + 48 * math.sin(a))), (P(cx + 440 * math.cos(a)), P(cy + 50.4 * math.sin(a)))], fill=c(TEAL), width=P(1.8))
    gl = im.filter(ImageFilter.GaussianBlur(K * 5)); out = Image.new('RGBA', im.size, (0, 0, 0, 0)); out.alpha_composite(gl); out.alpha_composite(im)
    return down(out, w, h)

def make_carpet():
    w, h = 1000, 26
    im = Image.new('RGBA', (w, h), c(PURPLE)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w, 3], fill=c(PURPLE_L)); d.rectangle([0, h - 6, w, h], fill=c(GOLD_D)); d.rectangle([0, h - 6, w, h - 4], fill=c(GOLD)); d.rectangle([0, 3, w, 5], fill=c(GOLD))
    for x in range(12, w, 40):
        d.ellipse([x - 5, 9, x + 5, 19], outline=c(GOLD), width=1); d.ellipse([x - 1, 13, x + 1, 15], fill=c(GOLD_L))
    return im

# ------------------------------------------------------------------ TIỀN CẢNH (lặp 1500): màn lụa, chuỗi ngọc trai, đèn chùm pha lê
def make_foreground():
    w = 1500; im = canvas(w); d = ImageDraw.Draw(im)
    # diềm màn tím rủ trên trần (lượn sóng) + tua vàng
    for x0 in range(0, w, 250):
        sw = [(x0 + 250 * i / 24, 0) for i in range(25)]
        poly = [(x0, 0)] + [(x0 + 250 * i / 24, 52 + 36 * math.sin(i / 24 * math.pi)) for i in range(25)] + [(x0 + 250, 0)]
        d.polygon(pts(poly), fill=c(PURPLE_D)); d.polygon(pts([(a, b - 6 if b > 0 else 0) for a, b in poly]), fill=c(PURPLE))
        for k in range(1, 6): d.line(pts([(x0 + 50 * k, 0), (x0 + 50 * k + 6, 56 + 30 * math.sin(k / 5 * math.pi))]), fill=c(PURPLE_L, 160), width=P(2.4))
        d.line(pts([(a, b) for a, b in poly[1:-1]]), fill=c(GOLD), width=P(3.6))
        for i in range(0, 25, 4): pearl(d, x0 + 250 * i / 24, 52 + 36 * math.sin(i / 24 * math.pi) + 8, 4.4)
    # đèn chùm pha lê lớn (dùng lại ảnh đèn đã chốt)
    lamp = Image.open('../zone4/crystal_lamp_src.png').convert('RGBA')
    for lx, sc in ((380, 1.1), (1120, 1.3)):
        lw, lh = int(lamp.width * sc / 2 * K), int(lamp.height * sc / 2 * K)
        l2 = lamp.resize((lw, lh), Image.LANCZOS); top = 0
        d.line([(P(lx), 0), (P(lx), P(70))], fill=c(GOLD_D), width=P(5))
        im.alpha_composite(l2, (P(lx) - lw // 2, P(60))); d = ImageDraw.Draw(im)
        im.alpha_composite(glowdisc(im.size, lx, 60 + lh / K * .5, 150 * sc, (120, 240, 235), 2.0, .28)); d = ImageDraw.Draw(im)
    # chuỗi ngọc trai rủ
    for x, ln in ((90, 240), (760, 200), (1440, 260)):
        d.line([(P(x), 0), (P(x), P(ln))], fill=c(GOLD_D), width=P(2))
        for y in range(40, ln, 22): pearl(d, x, y, 6.5)
        d.polygon(pts([(x - 8, ln), (x + 8, ln), (x, ln + 20)]), fill=c(GOLD))
    out = outline(im, (2, 6, 8), 1)
    return down(out, w)

if __name__ == '__main__':
    import sys, os
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for name, fn in (('boss_wall', make_wall), ('boss_backdrop', make_backdrop), ('boss_pillars', make_pillars), ('boss_throne', make_throne), ('boss_floor', make_floor_tile), ('boss_runes', make_rune_floor), ('boss_carpet', make_carpet), ('boss_foreground', make_foreground)):
        fn().save(os.path.join(out, name + '.png')); print(name)
