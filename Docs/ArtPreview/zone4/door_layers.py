"""Cửa đại sảnh boss tách lớp để làm hiệu ứng mở cửa (door_v2.make là bản gộp một ảnh).
python door_layers.py <thư mục xuất>   ->   boss_door.png (khung + hốc tối), boss_door_leaf_l.png, boss_door_leaf_r.png, boss_door_medal.png
Mọi lớp trừ huy hiệu có cùng khung 480x700 và cùng gốc với door_v2.make(), nên đặt chồng lên nhau tại một điểm là khớp.
Cánh cửa tách đôi ở x = 240: cánh trái bản lề tại x = 104, cánh phải bản lề tại x = 376 (cho scale X thu về bản lề).
Huy hiệu (vòng bánh lái teal + đinh ba) là ảnh 96x96, tâm huy hiệu ở (240, 522) trong khung cửa."""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter
import door_v2 as D

K, W, H, CX = D.K, D.W, D.H, D.CX
P, pts, c = D.P, D.pts, D.c
MEDAL_Y = 404 + 118           # ys + 118: tâm huy hiệu (toạ độ ảnh, y xuống)
MEDAL_R = 48


def make_layers():
    size = (W * K, H * K)
    im = Image.new('RGBA', size, (0, 0, 0, 0)); d = ImageDraw.Draw(im)       # nền: đá, vòm, hốc tối, cột
    base = 646; ys = 404
    # ---- phần nền: giữ nguyên từ door_v2.make, bỏ hai cánh và huy hiệu
    d.rectangle([P(2), P(base + 26), P(W - 2), P(H)], fill=c(D.STONE_D)); d.rectangle([P(2), P(base + 26), P(W - 2), P(base + 32)], fill=c(D.STONE_L))
    d.rectangle([P(16), P(base + 4), P(W - 16), P(base + 26)], fill=c(D.STONE)); d.rectangle([P(16), P(base + 4), P(W - 16), P(base + 9)], fill=c(D.STONE_L))
    for x in range(36, W - 20, 52): d.line([(P(x), P(base + 10)), (P(x), P(base + 26))], fill=c(D.STONE_D), width=K)
    d.polygon(pts(D.arch(204, ys, base + 6)), fill=c(D.STONE_D))
    d.polygon(pts(D.arch(200, ys, base + 6)), fill=c(D.STONE))
    for i in range(0, 20):
        t = i / 19; ang = math.pi - (math.pi / 3) * t
        for side in (0, 1):
            if side == 0: ox, a0 = CX + 200, ang
            else: ox, a0 = CX - 200, math.pi - ang
            r0, r1 = 400 - 52, 400
            x0, y0 = ox + r0 * math.cos(a0), ys - r0 * math.sin(a0); x1, y1 = ox + r1 * math.cos(a0), ys - r1 * math.sin(a0)
            d.line([(P(x0), P(y0)), (P(x1), P(y1))], fill=c(D.STONE_D), width=K)
    for a, col in [(190, D.STONE_M), (172, D.STONE), (160, D.STONE_D)]:
        d.polygon(pts(D.arch(a, ys + 2, base + 6)), fill=c(col))
    ring = D.arc_pts(181, ys + 1, n=36)
    for i, (x, y) in enumerate(ring):
        if i % 2 == 0 and y < ys + 4:
            d.ellipse([P(x - 2.6), P(y - 2.6), P(x + 2.6), P(y + 2.6)], fill=c(D.TEAL_D)); d.ellipse([P(x - 1.6), P(y - 1.6), P(x + 1.6), P(y + 1.6)], fill=c(D.TEAL))
    for a, col in ((200, D.STONE_L), (190, D.STONE_X), (172, D.STONE_L)):
        d.line(pts(D.arc_pts(a, ys, n=50)), fill=c(col), width=K * 2)
    d.polygon(pts(D.arch(150, ys + 3, base + 6)), fill=c((10, 14, 18)))              # hốc tối (lộ ra khi cánh cửa mở)

    # ---- hai cánh cửa: ảnh riêng (gỗ + ván + panel + đai đồng + bóng mép + ánh teal dưới chân)
    DW = 136
    leaf = D.arch(DW, ys + 4, base + 6)
    lv = Image.new('RGBA', size, (0, 0, 0, 0)); lvd = ImageDraw.Draw(lv)
    lvd.polygon(pts(leaf), fill=c(D.WOOD))
    mask = Image.new('L', size, 0); ImageDraw.Draw(mask).polygon(pts(leaf), fill=255)
    L = Image.new('RGBA', size, (0, 0, 0, 0)); ld = ImageDraw.Draw(L)
    for x in range(CX - DW, CX + DW + 1, 17):
        ld.line([(P(x), P(60)), (P(x), P(base + 6))], fill=c(D.WOOD_D, 170), width=K)
        ld.line([(P(x + 1.4), P(60)), (P(x + 1.4), P(base + 6))], fill=c(D.WOOD_L, 90), width=K)
    for sg in (-1, 1):
        x0 = CX + sg * 6; x1 = CX + sg * (DW - 10)
        xa, xb = min(x0, x1), max(x0, x1)
        for (ya, yb) in ((ys - 40, ys + 62), (ys + 84, ys + 148), (ys + 170, base - 6)):
            ld.rectangle([P(xa), P(ya), P(xb), P(yb)], outline=c(D.WOOD_D), width=P(3.4))
            ld.rectangle([P(xa + 3), P(ya + 3), P(xb - 3), P(yb - 3)], outline=c(D.WOOD_L, 200), width=K)
            ld.rectangle([P(xa + 8), P(ya + 8), P(xb - 8), P(yb - 8)], outline=c(D.BRASS_D, 160), width=K)
            for (px, py) in ((xa + 8, ya + 8), (xb - 8, ya + 8), (xa + 8, yb - 8), (xb - 8, yb - 8)):
                ld.ellipse([P(px - 3), P(py - 3), P(px + 3), P(py + 3)], fill=c(D.BRASS)); ld.ellipse([P(px - 1.6), P(py - 2), P(px), P(py - .4)], fill=c(D.BRASS_L))
    for y in (ys - 64, ys + 72, ys + 160):
        for sg in (-1, 1):
            xa, xb = sorted((CX + sg * 4, CX + sg * DW))
            ld.rectangle([P(xa), P(y - 7), P(xb), P(y + 7)], fill=c(D.BRASS_D)); ld.rectangle([P(xa), P(y - 7), P(xb), P(y - 2)], fill=c(D.BRASS)); ld.line([(P(xa), P(y - 6)), (P(xb), P(y - 6))], fill=c(D.BRASS_L), width=K)
            ex = CX + sg * (DW - 18)
            for k, rr in enumerate((11, 7)):
                ld.arc([P(ex - rr), P(y - rr), P(ex + rr), P(y + rr)], 0, 360, fill=c(D.BRASS_D if k else D.BRASS), width=P(3))
            ld.ellipse([P(ex - 3), P(y - 3), P(ex + 3), P(y + 3)], fill=c(D.BRASS_L))
    ld.rectangle([P(CX - 5), P(60), P(CX + 5), P(base + 6)], fill=c(D.BRASS_D)); ld.rectangle([P(CX - 5), P(60), P(CX - 2), P(base + 6)], fill=c(D.BRASS))
    for y in range(ys - 36, base, 26): ld.ellipse([P(CX - 4), P(y - 4), P(CX + 4), P(y + 4)], fill=c(D.BRASS_L))
    for i in range(18):
        a = int(140 * (1 - i / 18) ** 2)
        ld.line([(P(CX - DW + i), P(60)), (P(CX - DW + i), P(base + 6))], fill=c((0, 0, 0), a), width=K); ld.line([(P(CX + DW - i), P(60)), (P(CX + DW - i), P(base + 6))], fill=c((0, 0, 0), a), width=K)
    lv.paste(L, (0, 0), Image.composite(L.getchannel('A'), Image.new('L', size, 0), mask))
    glow = Image.new('RGBA', size, (0, 0, 0, 0)); g = ImageDraw.Draw(glow)
    g.rectangle([P(CX - DW), P(base - 4), P(CX + DW), P(base + 6)], fill=c(D.TEAL, 150)); g.rectangle([P(CX - 3), P(80), P(CX + 3), P(base)], fill=c(D.TEAL, 40))
    glow = glow.filter(ImageFilter.GaussianBlur(K * 4)); lv.alpha_composite(glow)

    # ---- keystone + vương miện + cột (vẫn thuộc nền)
    d = ImageDraw.Draw(im)
    ky = ys - 2 * 200 * math.sin(math.pi / 3) + 14
    d.polygon(pts([(CX - 30, ky + 62), (CX - 24, ky + 6), (CX, ky - 12), (CX + 24, ky + 6), (CX + 30, ky + 62)]), fill=c(D.STONE_D))
    d.polygon(pts([(CX - 26, ky + 60), (CX - 20, ky + 8), (CX, ky - 7), (CX + 20, ky + 8), (CX + 26, ky + 60)]), fill=c(D.STONE_M))
    d.polygon(pts([(CX - 26, ky + 60), (CX - 20, ky + 8), (CX, ky - 7), (CX - 2, ky + 62)]), fill=c(D.STONE_L))
    D.crown(d, CX, ky + 46, 0.9); D.shell(d, CX, ky + 20, 12, D.STONE_X, D.STONE_D)
    for sg in (-1, 1):
        cx0 = CX + sg * 222; x0, x1 = cx0 - 17, cx0 + 17
        d.rectangle([P(x0 - 4), P(base - 2), P(x1 + 4), P(base + 8)], fill=c(D.STONE_D)); d.rectangle([P(x0 - 2), P(base - 2), P(x1 + 2), P(base + 4)], fill=c(D.STONE_L))
        d.rectangle([P(x0), P(ys - 6), P(x1), P(base)], fill=c(D.STONE_D)); d.rectangle([P(x0 + 2), P(ys - 6), P(x1 - 2), P(base)], fill=c(D.STONE_M))
        d.rectangle([P(x0 + 2), P(ys - 6), P(x0 + 8), P(base)], fill=c(D.STONE_L))
        for f in (cx0 - 6, cx0, cx0 + 6): d.line([(P(f), P(ys + 6)), (P(f), P(base - 4))], fill=c(D.STONE_D), width=K)
        for y in range(ys + 18, base - 10, 44):
            d.rectangle([P(x0 - 1), P(y), P(x1 + 1), P(y + 6)], fill=c(D.BRASS_D)); d.rectangle([P(x0 - 1), P(y), P(x1 + 1), P(y + 3)], fill=c(D.BRASS))
        d.rectangle([P(x0 - 6), P(ys - 16), P(x1 + 6), P(ys - 6)], fill=c(D.STONE_D)); d.rectangle([P(x0 - 5), P(ys - 16), P(x1 + 5), P(ys - 11)], fill=c(D.STONE_L))
        D.shell(d, cx0, ys - 16, 22, D.STONE_M, D.STONE_D)
        d.polygon(pts([(x0 - 6, ys - 16), (x1 + 6, ys - 16), (x1, ys - 34), (x0, ys - 34)]), fill=c(D.STONE_M))
        d.line([(P(x0 - 6), P(ys - 16)), (P(x0), P(ys - 34))], fill=c(D.STONE_L), width=K)
        d.ellipse([P(cx0 - 5), P(ys - 56), P(cx0 + 5), P(ys - 36)], fill=c(D.TEAL_D)); d.ellipse([P(cx0 - 3), P(ys - 53), P(cx0 + 3), P(ys - 42)], fill=c(D.TEAL))
    a = im.getchannel('A'); edge = a.filter(ImageFilter.MaxFilter(K * 2 + 1)).point(lambda v: 255 if v > 40 else 0)
    out = Image.new('RGBA', size, (8, 16, 20, 255)); out.putalpha(edge); out.alpha_composite(im)
    base_img = out.resize((W, H), Image.LANCZOS)

    # ---- hai cánh: tách đôi tại x = CX (ảnh nửa kia để trong suốt)
    leaves = lv.resize((W, H), Image.LANCZOS)
    left = leaves.copy(); right = leaves.copy()
    ImageDraw.Draw(left).rectangle([CX, 0, W, H], fill=(0, 0, 0, 0))
    ImageDraw.Draw(right).rectangle([0, 0, CX - 1, H], fill=(0, 0, 0, 0))

    # ---- huy hiệu: vòng bánh lái teal + đinh ba, ảnh 96x96 (vẽ ở gấp K lần)
    md = Image.new('RGBA', size, (0, 0, 0, 0)); m = ImageDraw.Draw(md); my = MEDAL_Y
    m.ellipse([P(CX - 46), P(my - 46), P(CX + 46), P(my + 46)], fill=c(D.BRASS_D)); m.ellipse([P(CX - 43), P(my - 43), P(CX + 43), P(my + 43)], fill=c(D.BRASS))
    m.ellipse([P(CX - 37), P(my - 37), P(CX + 37), P(my + 37)], fill=c((16, 36, 40))); m.ellipse([P(CX - 34), P(my - 34), P(CX + 34), P(my + 34)], outline=c(D.TEAL), width=P(2.6))
    for k in range(10):
        ang = k * math.pi / 5; m.line([(P(CX + 12 * math.cos(ang)), P(my + 12 * math.sin(ang))), (P(CX + 33 * math.cos(ang)), P(my + 33 * math.sin(ang)))], fill=c(D.TEAL_D), width=P(2))
    D.trident(m, CX, my + 2, 1.1, D.TEAL, D.TEAL_D)
    for k in range(8):
        ang = k * math.pi / 4 + math.pi / 8
        m.ellipse([P(CX + 40 * math.cos(ang) - 2.4), P(my + 40 * math.sin(ang) - 2.4), P(CX + 40 * math.cos(ang) + 2.4), P(my + 40 * math.sin(ang) + 2.4)], fill=c(D.BRASS_L))
    box = (P(CX - MEDAL_R), P(my - MEDAL_R), P(CX + MEDAL_R), P(my + MEDAL_R))
    medal = md.crop(box).resize((MEDAL_R * 2, MEDAL_R * 2), Image.LANCZOS)
    return base_img, left, right, medal


def compose(base_img, left, right, medal):
    """Bản gộp một ảnh (để so với door_v2.make)."""
    im = base_img.copy(); im.alpha_composite(left); im.alpha_composite(right)
    im.alpha_composite(medal, (CX - MEDAL_R, MEDAL_Y - MEDAL_R))
    return im


if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    b, l, r, m = make_layers()
    b.save(os.path.join(out, 'boss_door.png')); l.save(os.path.join(out, 'boss_door_leaf_l.png'))
    r.save(os.path.join(out, 'boss_door_leaf_r.png')); m.save(os.path.join(out, 'boss_door_medal.png'))
    compose(b, l, r, m).save(os.path.join(out, 'boss_door_composite_preview.png'))
    print('xong', b.size, m.size)
