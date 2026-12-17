"""Đồ đạc trong trạm (UI-BASE-01) lấy từ tấm ảnh do nhóm cung cấp: Docs/ArtPreview/ref/props/station_props_src.png (lưới 4x4).
Cắt từng món, xoá nhiễu nền, thu về cùng diện tích với asset cũ cùng tên (bố cục phòng giữ nguyên), ghi đè vào
Assets/_Project/Art/Environment/StationInterior/. Rương mở (locker_open) dựng từ rương đóng: nắp bật lên, lòng rương phát sáng.
gen_station.py gọi script này ở cuối nên chạy lại gen_station.py không ghi đè mất.
Chạy:  python Docs/ArtPreview/import_station_props.py      (cần Pillow + numpy)"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'ref', 'props', 'station_props_src.png')
OUT = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Art', 'Environment', 'StationInterior')
NOISE = 20

# (hàng, cột) trong ảnh gốc -> tên asset
GRID = {
    (0, 0): 'console', (0, 1): 'wall_monitor', (0, 2): 'wall_lights', (0, 3): 'console_desk',
    (1, 0): 'locker_closed', (1, 1): 'crates', (1, 2): 'tank_rack', (1, 3): 'shelf',
    (2, 0): 'plant', (2, 1): 'aquarium', (2, 2): 'bunk', (2, 3): 'sofa',
    (3, 0): 'table', (3, 1): 'server_rack', (3, 2): 'holo_pad', (3, 3): 'lamp',
}
# món mới (không có asset cũ để so diện tích): kích thước khung tối đa (px, PPU 160)
NEW_SIZE = {'wall_lights': (112, 150), 'console_desk': (300, 190)}


def runs(v, min_len=15):
    out, s = [], None
    for i, x in enumerate(list(v) + [False]):
        if x and s is None:
            s = i
        elif not x and s is not None:
            if i - s > min_len:
                out.append((s, i))
            s = None
    return out


def cut():
    a = np.array(Image.open(SRC).convert('RGBA'))
    a[a[..., 3] < NOISE] = 0
    m = a[..., 3] > 100
    rows = runs(m.any(1))
    ry = [0] + [(rows[i][1] + rows[i + 1][0]) // 2 for i in range(len(rows) - 1)] + [a.shape[0]]
    items = {}
    for r in range(len(rows)):
        band = a[ry[r]:ry[r + 1]]
        cols = runs((band[..., 3] > 100).any(0))
        cx = [0] + [(cols[i][1] + cols[i + 1][0]) // 2 for i in range(len(cols) - 1)] + [a.shape[1]]
        for c in range(len(cols)):
            im = Image.fromarray(band[:, cx[c]:cx[c + 1]].copy(), 'RGBA')
            items[(r, c)] = im.crop(im.getbbox())
    return items


def fit(im, name):
    """Cùng diện tích hình với asset cũ (giữ tỉ lệ của hình mới); món mới thì vừa khung NEW_SIZE."""
    if name in NEW_SIZE:
        w, h = NEW_SIZE[name]
        k = min(w / im.width, h / im.height)
    else:
        old = Image.open(os.path.join(OUT, name + '.png'))
        l, t, r, b = old.getbbox()
        k = ((r - l) * (b - t) / (im.width * im.height)) ** .5
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)


def open_chest(closed):
    """Rương mở: thân từ đai giữa trở xuống giữ nguyên (kể cả khoá), nắp lật ngửa ra sau thấy mặt trong tối
    có hai đai đồng, miệng rương tối với ánh cyan trong lòng."""
    w, h = closed.size
    cut = int(h * .30)
    body = closed.crop((0, cut, w, h))
    lid_h = int(h * .30)
    H = lid_h + body.height - 4
    out = Image.new('RGBA', (w, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(out)
    OUTL, NAVY, NAVY_D, BRASS, BRASS_D = (10, 14, 26), (44, 62, 96), (28, 40, 66), (232, 166, 50), (170, 110, 30)
    x0, x1 = w * .07, w * .93
    d.rounded_rectangle([x0, 2, x1, lid_h + 10], 10, fill=NAVY, outline=OUTL, width=5)          # mặt trong nắp
    d.rounded_rectangle([x0 + 14, 14, x1 - 14, lid_h + 2], 6, fill=NAVY_D)
    for bx in (.25, .75):                                                                      # đai đồng nhìn từ trong
        cx = w * bx
        d.rectangle([cx - 13, 4, cx + 13, lid_h + 8], fill=BRASS, outline=OUTL, width=4)
        d.rectangle([cx - 7, 8, cx - 3, lid_h + 4], fill=(255, 214, 120))
    top = lid_h
    d.rounded_rectangle([w * .05, top - 6, w * .95, top + 26], 8, fill=(8, 12, 24), outline=OUTL, width=5)   # miệng rương
    glow = Image.new('L', (w, H), 0)
    ImageDraw.Draw(glow).ellipse([w * .18, top - 26, w * .82, top + 22], fill=190)
    glow = glow.filter(ImageFilter.GaussianBlur(12))
    g = Image.new('RGBA', (w, H), (110, 225, 255, 0))
    g.putalpha(glow)
    out.alpha_composite(g)
    out.alpha_composite(body, (0, H - body.height))
    return out


def main():
    items = cut()
    shown = []
    for key, name in GRID.items():
        im = fit(items[key], name)
        im.save(os.path.join(OUT, name + '.png'))
        shown.append(im)
        if name == 'locker_closed':
            op = open_chest(im)
            op.save(os.path.join(OUT, 'locker_open.png'))
            shown.append(op)
    W = sum(i.width for i in shown) + 10 * len(shown)
    sheet = Image.new('RGBA', (W, max(i.height for i in shown)), (40, 54, 78, 255))
    x = 0
    for i in shown:
        sheet.alpha_composite(i, (x, sheet.height - i.height))
        x += i.width + 10
    sheet.save(os.path.join(HERE, 'station_props_preview.png'))
    print('Xong: do dac tram tu ref/props')


if __name__ == '__main__':
    main()
