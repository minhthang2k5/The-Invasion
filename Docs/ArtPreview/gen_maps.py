"""Vẽ bản đồ từng khu (UI-MAP-01) từ tường va chạm thật của Base1.
1. Unity: menu Invasion/Màn chơi/Bản đồ 1. Xuất tường  -> Docs/ArtPreview/map/walls.json
2. python Docs/ArtPreview/gen_maps.py                    -> Art/UI/Map/*.png và Docs/ArtPreview/map/zones.json
3. Unity: menu Invasion/Màn chơi/Bản đồ 2. Dựng màn bản đồ
Cần numpy, pillow, opencv-python. Làm lại khi địa hình đổi.
Thêm --xem <file.png> để xuất ảnh tô màu các mảng cho dễ kiểm tra."""
import json
import sys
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

# Vùng đen mở theo từng mảng. cuts = các đường cắt (x1, y1, x2, y2) đặt ngang chỗ hẹp; mỗi mảng có id (dùng trong bản lưu,
# đừng đổi) và một điểm nước nằm trong nó. Đá thuộc về mảng gần nhất.
SECTIONS = {
    'b1_khu1': dict(cuts=[(16, 0, 16, 27), (33, 8.6, 41, 8.6), (50.5, 0, 50.5, 27), (66, 0, 66, 27)],
                    seeds=dict(tram=(10, 16), hang_lon=(24, 14), hang_ruong=(42, 5), hang_phai=(60, 16), loi_ra=(72, 14))),
    'b1_khu2': dict(cuts=[(118.5, 0, 118.5, 24.5), (140, 0, 140, 24.5), (154, 5, 166, 5), (182, -14, 182, 5),
                          (168, -9.5, 182, -9.5), (177.5, -30, 177.5, -15)],
                    seeds=dict(cua_vao=(108, 15), sanh_trai=(128, 14), sanh_phai=(150, 16), ho_sau=(168, -2), loi_ra=(190, 0),
                               duong_ham=(173, -13), hang_thach_anh=(184, -23))),
    'b1_khu3': dict(cuts=[(200, -66, 224, -66), (205, -86.7, 230, -86.7), (200, -141, 200, -82), (152, -141, 152, -82),
                          (86, -112, 256, -112)],
                    seeds=dict(cua_vao=(202, -49), khe_nui=(205, -76), vuc_tren=(222, -95), vuc_day=(222, -130),
                               giua_tren=(175, -98), giua_day=(175, -128), lau_dai_tren=(120, -98), lau_dai_day=(120, -128))),
    'b1_khu4': dict(cuts=[(334, -150, 334, -136), (358, -150, 358, -136), (388, -150, 388, -136)],
                    seeds=dict(tien_sanh=(310, -142), hanh_lang_1=(345, -142), hanh_lang_2=(370, -142), truoc_cua=(405, -142))),
    'b1_dai_sanh': dict(cuts=[], seeds=dict(dai_sanh=(475, -142))),
}
SECTION_SCALE = 4  # ảnh mảng nhỏ hơn ảnh bản đồ bấy nhiêu lần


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


def section_map(id_, mask, area):
    """Mỗi điểm ảnh = số thứ tự mảng (từ 0)."""
    h, w = mask.shape
    x0, y0, aw, ah = area
    to_px = lambda x, y: (int((x - x0) / aw * w), int((1 - (y - y0) / ah) * h))
    info = SECTIONS[id_]
    water = (mask > .5).astype('uint8')
    for x1, y1, x2, y2 in info['cuts']:
        cv2.line(water, to_px(x1, y1), to_px(x2, y2), 0, 3)
    _, label = cv2.connectedComponents(water, connectivity=4)
    seeded = np.full((h, w), -1, int)
    used = {}
    for i, (name, seed) in enumerate(info['seeds'].items()):
        px, py = to_px(*seed)
        key = label[py, px]
        assert key, f'{id_}/{name}: điểm {seed} không nằm trong nước'
        assert key not in used, f'{id_}: {name} và {used[key]} chưa bị cắt rời'
        used[key] = name
        seeded[label == key] = i
    lost = (water > 0) & (seeded < 0)
    if lost.sum() > (w / aw) ** 2 * 6:
        n, _, stats, centre = cv2.connectedComponentsWithStats(lost.astype('uint8'), connectivity=4)
        for i in range(1, n):
            if stats[i, 4] > (w / aw) ** 2:
                print(f'  {id_}: vùng nước chưa có tên gần x={centre[i][0] / w * aw + x0:.1f} y={(1 - centre[i][1] / h) * ah + y0:.1f}')
    _, near = cv2.distanceTransformWithLabels((seeded < 0).astype('uint8'), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    owner = np.zeros(near.max() + 1, int)
    owner[near[seeded >= 0]] = seeded[seeded >= 0]
    return owner[near]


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


def preview(picture, parts, names):
    colours = np.array([(255, 90, 90), (255, 200, 60), (90, 220, 110), (80, 170, 255), (200, 110, 255), (255, 140, 40), (70, 230, 220), (255, 120, 200)])
    im = Image.fromarray((np.array(picture) * .6 + colours[parts] * .4).astype('uint8'))
    d = ImageDraw.Draw(im)
    for i, name in enumerate(names):
        ys, xs = np.nonzero(parts == i)
        d.text((xs.mean(), ys.mean()), name, fill=(255, 255, 255), anchor='mm', font_size=26)
    return im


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
    zones, previews = [], []
    for id_, title, subtitle, area, tall, inside, left in ZONES:
        s = min(MAX_W / area[2], MAX_H / (area[3] * tall))
        w, h = round(area[2] * s), round(area[3] * s * tall)
        mask = water_mask(solids, area, w, h, inside, left)
        picture = draw(mask)
        picture.save(OUT / f'map_{id_}.png')
        parts = section_map(id_, mask, area)
        small = parts[SECTION_SCALE // 2::SECTION_SCALE, SECTION_SCALE // 2::SECTION_SCALE].astype('uint8')
        Image.fromarray(small).convert('RGB').save(OUT / f'sections_{id_}.png')
        previews.append(preview(picture, parts, list(SECTIONS[id_]['seeds'])))
        zones.append(dict(id=id_, title=title, subtitle=subtitle, x=area[0], y=area[1], width=area[2], height=area[3], heightScale=tall,
                          sections=list(SECTIONS[id_]['seeds'])))
        print(id_, w, h)
    if '--xem' in sys.argv:
        sheet = Image.new('RGB', (MAX_W, sum(p.height + 20 for p in previews)))
        y = 0
        for p in previews:
            sheet.paste(p, (0, y))
            y += p.height + 20
        sheet.save(sys.argv[sys.argv.index('--xem') + 1])
    (DATA / 'zones.json').write_text(json.dumps({'zones': zones}, ensure_ascii=False, indent=1), 'utf8')
    icon('icon_station', 80, station)
    icon('icon_oxygen', 80, oxygen)
    icon('icon_player_ring', 80, ring)
    icon('icon_player_arrow', 80, arrow)
    frame = Image.new('RGBA', (32, 32))
    ImageDraw.Draw(frame).rounded_rectangle((0, 0, 31, 31), 6, outline=(70, 160, 190), width=3)
    frame.save(OUT / 'frame.png')


main()
