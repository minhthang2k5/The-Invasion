"""Vẽ bản đồ từng khu (UI-MAP-01) từ tường va chạm thật của Base1.
1. Unity: menu Invasion/Màn chơi/Bản đồ 1. Xuất tường  -> Docs/ArtPreview/map/walls.json
2. python Docs/ArtPreview/gen_maps.py                    -> Art/UI/Map/*.png và Docs/ArtPreview/map/zones.json
3. Unity: menu Invasion/Màn chơi/Bản đồ 2. Dựng màn bản đồ
Cần numpy, pillow, opencv-python. Làm lại khi địa hình đổi."""
import json
from pathlib import Path
import cv2
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / 'Docs/ArtPreview/map'
OUT = ROOT / 'Assets/_Project/Art/UI/Map'
MAX_W, MAX_H = 1720, 790  # khớp MapScreen.maxSize

# id, tên, phụ đề (giống ZoneTransition), vùng x y w h, kéo cao, một điểm chắc chắn là nước, mép trái của phần nước
ZONES = [
    ('b1_khu1', 'KHU 1', 'Ống dẫn đổ nát', (0, 0, 76, 27), 1, (13.6, 15.2), None),
    ('b1_khu2', 'KHU 2', 'Khoang sinh vật biến dị', (100, -30.5, 98, 55), 1, (103.5, 14.5), None),
    ('b1_khu3', 'KHU 3', 'Hào sâu dưới lâu đài', (86, -152.5, 170, 112), 1, (200, -49.1), None),
    ('b1_khu4', 'KHU 4', 'Bên trong lâu đài người cá', (296, -147, 125, 10), 2, (306.5, -143.5), None),
    ('b1_dai_sanh', 'ĐẠI SẢNH', 'Ngai của Vua người cá', (459, -147, 42, 10), 1, (464.5, -143.5), 460),
]
SS = 2


def water_mask(solids, area, w, h, inside, left):
    """1 = bơi được. Mỗi khối va chạm tô theo luật chẵn lẻ; chỉ giữ vùng nước nối với điểm inside."""
    x0, y0, aw, ah = area
    to_px = lambda p: ((p[0] - x0) / aw * w * SS, (1 - (p[1] - y0) / ah) * h * SS)
    rock = np.zeros((h * SS, w * SS), bool)
    for paths in solids:
        block = np.zeros_like(rock)
        for path in paths:
            xs, ys = zip(*path)
            if max(xs) < x0 - 1 or min(xs) > x0 + aw + 1 or max(ys) < y0 - 1 or min(ys) > y0 + ah + 1:
                continue
            im = Image.new('1', (w * SS, h * SS))
            ImageDraw.Draw(im).polygon([to_px(p) for p in path], fill=1)
            block ^= np.array(im)
        rock |= block
    _, label = cv2.connectedComponents((~rock).astype('uint8'), connectivity=4)
    cx, cy = to_px(inside)
    key = label[int(cy), int(cx)]
    assert key, f'{inside} nằm trong đá'
    water = label == key
    if left is not None:
        water[:, :int(to_px((left, y0))[0])] = False
    # bỏ các viên đá vụn quá nhỏ
    n, label, stats, _ = cv2.connectedComponentsWithStats((~water).astype('uint8'), connectivity=4)
    for i in range(1, n):
        if stats[i, cv2.CC_STAT_AREA] < 0.6 * (w * SS / aw) ** 2:
            water[label == i] = True
    return np.array(Image.fromarray((water * 255).astype('uint8')).resize((w, h), Image.LANCZOS)) / 255.


def draw(mask):
    h, w = mask.shape
    y = np.linspace(0, 1, h)[:, None, None]
    water = np.broadcast_to(np.array([34, 120, 160]) * (1 - y) + np.array([10, 48, 84]) * y, (h, w, 3))
    noise = np.random.default_rng(3).random((h // 14 + 2, w // 14 + 2))
    noise = cv2.resize(noise, None, fx=14, fy=14, interpolation=cv2.INTER_CUBIC)[:h, :w, None]
    rock = np.array([20, 32, 44]) + noise * 12
    open_ = mask > .5
    dist = lambda m: cv2.distanceTransform(m.astype('uint8'), cv2.DIST_L2, 5)
    inner, outer = dist(open_), dist(~open_)
    a = mask[..., None]
    out = rock * (1 - a) + water * (np.clip(inner / 16, 0, 1)[..., None] * .3 + .7) * a
    out += (np.exp(-outer / 9) * ~open_)[..., None] * np.array([18, 52, 64])
    edge = np.clip(1.9 - np.abs(np.where(open_, inner, -outer)), 0, 1)[..., None]
    out = out * (1 - edge) + np.array([140, 232, 245]) * edge
    return Image.fromarray(np.clip(out, 0, 255).astype('uint8'))


def icon(name, size, paint):
    k = 4  # vẽ to rồi thu nhỏ cho mịn
    im = Image.new('RGBA', (size * k, size * k))
    d = ImageDraw.Draw(im)
    c = size * k / 2
    u = size * k / 40
    paint(d, lambda *v: tuple(c + t * u for t in v), u)
    im.resize((size, size), Image.LANCZOS).save(OUT / f'{name}.png')


def disc(d, p, u, colour):
    d.ellipse(p(-17, -17, 17, 17), fill=(6, 16, 28, 235), outline=colour, width=round(2.6 * u))


def station(d, p, u):
    g, dark = (120, 240, 170), (6, 16, 28)
    disc(d, p, u, g)
    d.polygon(p(-10, 0, 0, -10, 10, 0), fill=g)
    d.rectangle(p(-7, 0, 7, 8), fill=g)
    d.rectangle(p(-2, 2, 2, 8), fill=dark)


def oxygen(d, p, u):
    b = (70, 200, 255)
    disc(d, p, u, b)
    d.ellipse(p(-9, -4, 3, 8), outline=b, width=round(2.6 * u))
    d.ellipse(p(2, -9, 9, -2), outline=b, width=round(2 * u))


def ring(d, p, u):
    d.ellipse(p(-18, -18, 18, 18), fill=(6, 16, 28, 110), outline=(255, 255, 255, 230), width=round(1.8 * u))


def arrow(d, p, u):
    d.polygon(p(0, -15, 12, 13, 0, 6, -12, 13), fill=(255, 255, 255))
    d.polygon(p(0, -11, 8.6, 9.4, 0, 4, -8.6, 9.4), fill=(255, 70, 70))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    solids = [[[(p['x'], p['y']) for p in path['points']] for path in s['paths']]
              for s in json.loads((DATA / 'walls.json').read_text('utf8'))['solids']]
    zones = []
    for id_, title, subtitle, area, tall, inside, left in ZONES:
        s = min(MAX_W / area[2], MAX_H / (area[3] * tall))
        w, h = round(area[2] * s), round(area[3] * s * tall)
        draw(water_mask(solids, area, w, h, inside, left)).save(OUT / f'map_{id_}.png')
        zones.append(dict(id=id_, title=title, subtitle=subtitle, x=area[0], y=area[1], width=area[2], height=area[3], heightScale=tall))
        print(id_, w, h)
    (DATA / 'zones.json').write_text(json.dumps({'zones': zones}, ensure_ascii=False, indent=1), 'utf8')
    icon('icon_station', 80, station)
    icon('icon_oxygen', 80, oxygen)
    icon('icon_player_ring', 80, ring)
    icon('icon_player_arrow', 80, arrow)
    frame = Image.new('RGBA', (32, 32))
    ImageDraw.Draw(frame).rounded_rectangle((0, 0, 31, 31), 6, outline=(70, 160, 190), width=3)
    frame.save(OUT / 'frame.png')


main()
