"""Cổng đại sảnh boss: vòm nhọn nhiều lớp, cột đá có đầu cột vỏ sò, cánh cửa gỗ bọc đồng, huy hiệu vương miện + đinh ba. 480x700 px."""
import math, sys
from PIL import Image, ImageDraw, ImageFilter

K = 2
W, H = 480, 700; CX = W // 2
def P(v): return int(round(v * K))
def pts(l): return [(P(x), P(y)) for x, y in l]

STONE_D = (26, 44, 48); STONE = (54, 82, 86); STONE_M = (76, 108, 110); STONE_L = (112, 148, 146); STONE_X = (150, 186, 180)
WOOD_D = (18, 20, 26); WOOD = (34, 36, 44); WOOD_L = (52, 54, 64)
BRASS_D = (112, 98, 56); BRASS = (206, 186, 112); BRASS_L = (250, 236, 170)
TEAL = (120, 240, 225); TEAL_D = (36, 130, 128)
def c(col, a=255): return tuple(col) + (a,)

def arch(a, ys, base, cx=CX, n=40):
    """vòm nhọn đều: hai cung bán kính 2a tâm đặt ở chân vòm đối diện"""
    R = 2 * a; out = [(cx - a, base), (cx - a, ys)]
    for i in range(1, n + 1):          # cung trái: tâm (cx + a, ys), từ 180° tới đỉnh
        ang = math.pi - (math.pi / 3) * i / n
        out.append((cx + a + R * math.cos(ang), ys - R * math.sin(ang)))
    for i in range(1, n + 1):          # cung phải: tâm (cx - a, ys)
        ang = (math.pi / 3) - (math.pi / 3) * i / n
        out.append((cx - a + R * math.cos(ang), ys - R * math.sin(ang)))
    out += [(cx + a, ys), (cx + a, base)]
    return out

def arc_pts(a, ys, cx=CX, n=60):
    return arch(a, ys, ys, cx, n)[1:-1]

def trident(d, x, y, s, col, dark):
    d.line([(P(x), P(y - 8 * s)), (P(x), P(y + 26 * s))], fill=c(dark), width=P(4.4 * s)); d.line([(P(x), P(y - 8 * s)), (P(x), P(y + 26 * s))], fill=c(col), width=P(2.6 * s))
    for dx in (-9, 9):
        d.line([(P(x + dx * s), P(y - 10 * s)), (P(x + dx * s), P(y + 4 * s))], fill=c(col), width=P(2.4 * s))
        d.polygon(pts([(x + dx * s - 3 * s, y - 8 * s), (x + dx * s, y - 17 * s), (x + dx * s + 3 * s, y - 8 * s)]), fill=c(col))
    d.arc([P(x - 9 * s), P(y - 6 * s), P(x + 9 * s), P(y + 8 * s)], 0, 180, fill=c(col), width=P(2.4 * s))
    d.polygon(pts([(x - 4 * s, y - 8 * s), (x, y - 22 * s), (x + 4 * s, y - 8 * s)]), fill=c(col))

def crown(d, x, y, s):
    base = [(x - 20 * s, y), (x - 24 * s, y - 16 * s), (x - 12 * s, y - 8 * s), (x - 6 * s, y - 22 * s), (x, y - 10 * s), (x + 6 * s, y - 22 * s), (x + 12 * s, y - 8 * s), (x + 24 * s, y - 16 * s), (x + 20 * s, y)]
    d.polygon(pts(base), fill=c(BRASS_D)); d.polygon(pts([(a * 1, b - 1) for a, b in base]), fill=c(BRASS))
    d.rectangle([P(x - 20 * s), P(y - 1), P(x + 20 * s), P(y + 5 * s)], fill=c(BRASS_D)); d.rectangle([P(x - 20 * s), P(y - 1), P(x + 20 * s), P(y + 2.5 * s)], fill=c(BRASS))
    for dx in (-24, -6, 6, 24): d.ellipse([P(x + (dx - 2.4) * s), P(y - 22 * s - 2), P(x + (dx + 2.4) * s), P(y - 17 * s)], fill=c(TEAL))
    d.ellipse([P(x - 2.6 * s), P(y - 3 * s), P(x + 2.6 * s), P(y + 2 * s)], fill=c(TEAL))

def shell(d, x, y, r, col, dark):
    """hình vỏ sò quạt, tâm (x, y) mở lên trên"""
    d.pieslice([P(x - r), P(y - r), P(x + r), P(y + r)], 180, 360, fill=c(dark))
    d.pieslice([P(x - r + 1.4), P(y - r + 1.4), P(x + r - 1.4), P(y + r - 1.4)], 180, 360, fill=c(col))
    for k in range(1, 7):
        a = math.pi + math.pi * k / 7; d.line([(P(x), P(y)), (P(x + (r - 1.6) * math.cos(a)), P(y + (r - 1.6) * math.sin(a)))], fill=c(dark), width=K)

def make():
    im = Image.new('RGBA', (W * K, H * K), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    base = 646; ys = 404
    # bệ bậc thang
    d.rectangle([P(2), P(base + 26), P(W - 2), P(H)], fill=c(STONE_D)); d.rectangle([P(2), P(base + 26), P(W - 2), P(base + 32)], fill=c(STONE_L))
    d.rectangle([P(16), P(base + 4), P(W - 16), P(base + 26)], fill=c(STONE)); d.rectangle([P(16), P(base + 4), P(W - 16), P(base + 9)], fill=c(STONE_L))
    for x in range(36, W - 20, 52): d.line([(P(x), P(base + 10)), (P(x), P(base + 26))], fill=c(STONE_D), width=K)
    # ---- vòm ngoài (đá)
    outer = arch(204, ys, base + 6)
    d.polygon(pts(outer), fill=c(STONE_D))
    d.polygon(pts(arch(200, ys, base + 6)), fill=c(STONE))
    # gạch đá xây quanh vòm: khối vòm xoay theo cung
    cxl, cxr = CX + 204, CX - 204
    for i in range(0, 20):
        t = i / 19; ang = math.pi - (math.pi / 3) * t
        for side in (0, 1):
            if side == 0: ox, a0 = CX + 200, ang
            else: ox, a0 = CX - 200, math.pi - ang
            r0, r1 = 400 - 52, 400
            x0, y0 = ox + r0 * math.cos(a0), ys - r0 * math.sin(a0); x1, y1 = ox + r1 * math.cos(a0), ys - r1 * math.sin(a0)
            d.line([(P(x0), P(y0)), (P(x1), P(y1))], fill=c(STONE_D), width=K)
    # các lớp vòm lùi vào
    layers = [(190, STONE_M), (172, STONE), (160, STONE_D)]
    for a, col in layers:
        d.polygon(pts(arch(a, ys + 2, base + 6)), fill=c(col))
    # dải hạt ngọc teal chạy theo vòm giữa
    ring = arc_pts(181, ys + 1, n=36)
    for i, (x, y) in enumerate(ring):
        if i % 2 == 0 and y < ys + 4:
            d.ellipse([P(x - 2.6), P(y - 2.6), P(x + 2.6), P(y + 2.6)], fill=c(TEAL_D)); d.ellipse([P(x - 1.6), P(y - 1.6), P(x + 1.6), P(y + 1.6)], fill=c(TEAL))
    # mép sáng phía trên các lớp vòm
    for a, col in ((200, STONE_L), (190, STONE_X), (172, STONE_L)):
        d.line(pts(arc_pts(a, ys, n=50)), fill=c(col), width=K * 2)
    # ---- ô cửa (hốc tối) và ánh sáng rò ra
    d.polygon(pts(arch(150, ys + 3, base + 6)), fill=c((10, 14, 18)))
    # ---- hai cánh cửa
    DW = 136
    leaf = arch(DW, ys + 4, base + 6)
    d.polygon(pts(leaf), fill=c(WOOD))
    mask = Image.new('L', im.size, 0); ImageDraw.Draw(mask).polygon(pts(leaf), fill=255)
    L = Image.new('RGBA', im.size, (0, 0, 0, 0)); ld = ImageDraw.Draw(L)
    # ván gỗ đứng
    for x in range(CX - DW, CX + DW + 1, 17):
        ld.line([(P(x), P(60)), (P(x), P(base + 6))], fill=c(WOOD_D, 170), width=K)
        ld.line([(P(x + 1.4), P(60)), (P(x + 1.4), P(base + 6))], fill=c(WOOD_L, 90), width=K)
    # đóng khung ô trên mỗi cánh: các panel chạm nổi
    for sg in (-1, 1):
        x0 = CX + sg * 6; x1 = CX + sg * (DW - 10)
        xa, xb = min(x0, x1), max(x0, x1)
        for (ya, yb) in ((ys - 40, ys + 62), (ys + 84, ys + 148), (ys + 170, base - 6)):
            ld.rectangle([P(xa), P(ya), P(xb), P(yb)], outline=c(WOOD_D), width=P(3.4))
            ld.rectangle([P(xa + 3), P(ya + 3), P(xb - 3), P(yb - 3)], outline=c(WOOD_L, 200), width=K)
            ld.rectangle([P(xa + 8), P(ya + 8), P(xb - 8), P(yb - 8)], outline=c(BRASS_D, 160), width=K)
            for (px, py) in ((xa + 8, ya + 8), (xb - 8, ya + 8), (xa + 8, yb - 8), (xb - 8, yb - 8)):   # đinh góc
                ld.ellipse([P(px - 3), P(py - 3), P(px + 3), P(py + 3)], fill=c(BRASS)); ld.ellipse([P(px - 1.6), P(py - 2), P(px), P(py - .4)], fill=c(BRASS_L))
    # đai đồng ngang có hoa văn xoắn ở đầu
    for y in (ys - 64, ys + 72, ys + 160):
        for sg in (-1, 1):
            xa, xb = sorted((CX + sg * 4, CX + sg * (DW)))
            ld.rectangle([P(xa), P(y - 7), P(xb), P(y + 7)], fill=c(BRASS_D)); ld.rectangle([P(xa), P(y - 7), P(xb), P(y - 2)], fill=c(BRASS)); ld.line([(P(xa), P(y - 6)), (P(xb), P(y - 6))], fill=c(BRASS_L), width=K)
            ex = CX + sg * (DW - 18)       # xoắn lá ở đầu bản lề
            for k, rr in enumerate((11, 7)):
                ld.arc([P(ex - rr), P(y - rr), P(ex + rr), P(y + rr)], 0, 360, fill=c(BRASS_D if k else BRASS), width=P(3))
            ld.ellipse([P(ex - 3), P(y - 3), P(ex + 3), P(y + 3)], fill=c(BRASS_L))
    # hạt trang trí dọc đường giữa
    ld.rectangle([P(CX - 5), P(60), P(CX + 5), P(base + 6)], fill=c(BRASS_D)); ld.rectangle([P(CX - 5), P(60), P(CX - 2), P(base + 6)], fill=c(BRASS))
    for y in range(ys - 36, base, 26): ld.ellipse([P(CX - 4), P(y - 4), P(CX + 4), P(y + 4)], fill=c(BRASS_L))
    # bóng tối dọc hai mép cánh
    for i in range(18):
        a = int(140 * (1 - i / 18) ** 2)
        ld.line([(P(CX - DW + i), P(60)), (P(CX - DW + i), P(base + 6))], fill=c((0, 0, 0), a), width=K); ld.line([(P(CX + DW - i), P(60)), (P(CX + DW - i), P(base + 6))], fill=c((0, 0, 0), a), width=K)
    im.paste(L, (0, 0), Image.composite(L.getchannel('A'), Image.new('L', im.size, 0), mask))
    d = ImageDraw.Draw(im)
    # ---- huy hiệu giữa cánh: vòng bánh lái teal + đinh ba
    my = ys + 118
    d.ellipse([P(CX - 46), P(my - 46), P(CX + 46), P(my + 46)], fill=c(BRASS_D)); d.ellipse([P(CX - 43), P(my - 43), P(CX + 43), P(my + 43)], fill=c(BRASS))
    d.ellipse([P(CX - 37), P(my - 37), P(CX + 37), P(my + 37)], fill=c((16, 36, 40))); d.ellipse([P(CX - 34), P(my - 34), P(CX + 34), P(my + 34)], outline=c(TEAL), width=P(2.6))
    for k in range(10):
        a = k * math.pi / 5; d.line([(P(CX + 12 * math.cos(a)), P(my + 12 * math.sin(a))), (P(CX + 33 * math.cos(a)), P(my + 33 * math.sin(a)))], fill=c(TEAL_D), width=P(2))
    trident(d, CX, my + 2, 1.1, TEAL, TEAL_D)
    for k in range(8):     # hạt quanh
        a = k * math.pi / 4 + math.pi / 8; d.ellipse([P(CX + 40 * math.cos(a) - 2.4), P(my + 40 * math.sin(a) - 2.4), P(CX + 40 * math.cos(a) + 2.4), P(my + 40 * math.sin(a) + 2.4)], fill=c(BRASS_L))
    # ---- đá đỉnh vòm + vương miện
    ky = ys - 2 * 200 * math.sin(math.pi / 3) + 14   # quanh đỉnh vòm ngoài
    d.polygon(pts([(CX - 30, ky + 62), (CX - 24, ky + 6), (CX, ky - 12), (CX + 24, ky + 6), (CX + 30, ky + 62)]), fill=c(STONE_D))
    d.polygon(pts([(CX - 26, ky + 60), (CX - 20, ky + 8), (CX, ky - 7), (CX + 20, ky + 8), (CX + 26, ky + 60)]), fill=c(STONE_M))
    d.polygon(pts([(CX - 26, ky + 60), (CX - 20, ky + 8), (CX, ky - 7), (CX - 2, ky + 62)]), fill=c(STONE_L))
    crown(d, CX, ky + 46, 0.9); shell(d, CX, ky + 20, 12, STONE_X, STONE_D)
    # ---- cột hai bên
    for sg in (-1, 1):
        cx0 = CX + sg * 222; x0, x1 = cx0 - 17, cx0 + 17
        d.rectangle([P(x0 - 4), P(base - 2), P(x1 + 4), P(base + 8)], fill=c(STONE_D)); d.rectangle([P(x0 - 2), P(base - 2), P(x1 + 2), P(base + 4)], fill=c(STONE_L))        # chân cột
        d.rectangle([P(x0), P(ys - 6), P(x1), P(base)], fill=c(STONE_D)); d.rectangle([P(x0 + 2), P(ys - 6), P(x1 - 2), P(base)], fill=c(STONE_M))
        d.rectangle([P(x0 + 2), P(ys - 6), P(x0 + 8), P(base)], fill=c(STONE_L))
        for f in (cx0 - 6, cx0, cx0 + 6): d.line([(P(f), P(ys + 6)), (P(f), P(base - 4))], fill=c(STONE_D), width=K)     # rãnh cột
        for y in range(ys + 18, base - 10, 44):   # vòng đồng
            d.rectangle([P(x0 - 1), P(y), P(x1 + 1), P(y + 6)], fill=c(BRASS_D)); d.rectangle([P(x0 - 1), P(y), P(x1 + 1), P(y + 3)], fill=c(BRASS))
        # đầu cột: vỏ sò + đĩa
        d.rectangle([P(x0 - 6), P(ys - 16), P(x1 + 6), P(ys - 6)], fill=c(STONE_D)); d.rectangle([P(x0 - 5), P(ys - 16), P(x1 + 5), P(ys - 11)], fill=c(STONE_L))
        shell(d, cx0, ys - 16, 22, STONE_M, STONE_D)
        d.polygon(pts([(x0 - 6, ys - 16), (x1 + 6, ys - 16), (x1, ys - 34), (x0, ys - 34)]), fill=c(STONE_M))
        d.line([(P(x0 - 6), P(ys - 16)), (P(x0), P(ys - 34))], fill=c(STONE_L), width=K)
        d.ellipse([P(cx0 - 5), P(ys - 56), P(cx0 + 5), P(ys - 36)], fill=c(TEAL_D)); d.ellipse([P(cx0 - 3), P(ys - 53), P(cx0 + 3), P(ys - 42)], fill=c(TEAL))   # ngọc teal trên cột
    # ---- ánh sáng teal rò dưới cửa và quanh khe giữa
    glow = Image.new('RGBA', im.size, (0, 0, 0, 0)); g = ImageDraw.Draw(glow)
    g.rectangle([P(CX - DW), P(base - 4), P(CX + DW), P(base + 6)], fill=c(TEAL, 150)); g.rectangle([P(CX - 3), P(80), P(CX + 3), P(base)], fill=c(TEAL, 40))
    glow = glow.filter(ImageFilter.GaussianBlur(K * 4)); im.alpha_composite(glow)
    # viền tối ngoài
    a = im.getchannel('A'); edge = a.filter(ImageFilter.MaxFilter(K * 2 + 1)).point(lambda v: 255 if v > 40 else 0)
    out = Image.new('RGBA', im.size, (8, 16, 20, 255)); out.putalpha(edge); out.alpha_composite(im)
    return out.resize((W, H), Image.LANCZOS)

if __name__ == '__main__':
    make().save(sys.argv[1])
