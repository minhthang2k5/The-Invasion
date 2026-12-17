"""Cắt sprite sheet nhân viên trạm do nhóm cung cấp (Docs/ArtPreview/ref/npc/) thành frame cho StationNpc.
  <kind>_side.png : hàng 1 = 4 frame đứng, hàng 2-3 = 8 frame đi (nhìn nghiêng, quay phải)
  <kind>_front.png: hàng 1-2 = 8 frame đi xuống (trực diện), hàng 3-4 = 8 frame đi lên (sau lưng)
Ra Assets/_Project/Art/Characters/StationNpc/npc_<kind>_{idle,walk,walk_down,idle_down,walk_up,idle_up}_XX.png,
khung 576x480 như cũ: đế giày ở y=384, đầu ở giữa khung, cao bằng NPC cũ (PPU 180 nên không phải chạy lại menu B/7).
  <kind>_stand.png: trái = đứng yên trực diện, phải = đứng yên sau lưng (thiếu file thì dùng frame đi có hai chân khép nhất).
Đứng yên trực diện / sau lưng có nhịp thở nhẹ (thân giãn theo chiều cao 4 frame, chân đứng yên).
Chạy:  python Docs/ArtPreview/import_npc_sheets.py      (cần Pillow + numpy)"""
import os
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'ref', 'npc')
OUT = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Art', 'Characters', 'StationNpc')
FW, FH, FEET, CX = 576, 480, 384, 288
HEIGHT = {'medic': 256, 'doctor': 252, 'mechanic': 250, 'engineer': 260}    # chiều cao đứng (px): ngang người chơi (278 px kể cả vây mũ)
NOISE = 20                                                                   # alpha nhỏ hơn: nhiễu nền, xoá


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


def cells(path):
    """Cắt sheet theo khoảng trống giữa các hình -> lưới [hàng][cột] ảnh RGBA đã xoá nhiễu, cắt sát."""
    a = np.array(Image.open(path).convert('RGBA'))
    a[a[..., 3] < NOISE] = 0
    m = a[..., 3] > 100
    rows, cols = runs(m.any(1)), runs(m.any(0))
    mid = lambda r: [0] + [(r[i][1] + r[i + 1][0]) // 2 for i in range(len(r) - 1)] + [None]
    ry, cx = mid(rows), mid(cols)
    grid = []
    for i in range(len(rows)):
        line = []
        for j in range(len(cols)):
            im = Image.fromarray(a[ry[i]:ry[i + 1], cx[j]:cx[j + 1]].copy(), 'RGBA')
            line.append(im.crop(im.getbbox()))
        grid.append(line)
    return grid


def area(im):
    """Số điểm ảnh có hình – đo cỡ người tổng thể (ổn định hơn đo riêng đầu khi tóc/tay che)."""
    return float((np.array(im)[..., 3] > 100).sum())


def head_x(im):
    """Tâm ngang của phần đầu (1/4 trên) – mốc canh khung ổn định hơn tâm cả người khi bước."""
    a = np.array(im)[..., 3] > 100
    top = a[:max(1, a.shape[0] // 4)]
    xs = np.nonzero(top.any(0))[0]
    return (xs[0] + xs[-1]) / 2 if len(xs) else im.width / 2


def place(im, scale):
    im = im.resize((max(1, round(im.width * scale)), max(1, round(im.height * scale))), Image.LANCZOS)
    out = Image.new('RGBA', (FW, FH), (0, 0, 0, 0))
    out.alpha_composite(im, (round(CX - head_x(im)), FEET - im.height))
    return out


BREATH = (0.0, 0.006, 0.012, 0.006)                                          # nhịp thở: tỉ lệ cao thêm, 4 frame


def breathing(im, height):
    """4 frame đứng: cao thêm rất ít theo nhịp thở, neo ở chân."""
    return [place(im, height * (1 + b) / im.height) for b in BREATH]


def legs_closed(frames):
    """Frame đi có bề ngang nửa dưới hẹp nhất (hai chân gần khép) – dùng làm tư thế đứng."""
    def width(im):
        a = np.array(im)[..., 3] > 100
        xs = np.nonzero(a[a.shape[0] * 2 // 3:].any(0))[0]
        return xs[-1] - xs[0] if len(xs) else 0
    return min(frames, key=width)


def save(im, name):
    im.save(os.path.join(OUT, name + '.png'))


def main():
    os.makedirs(OUT, exist_ok=True)
    sheet = Image.new('RGBA', (FW // 2 * 8, FH // 2 * 6 * len(HEIGHT)), (20, 46, 74, 255))
    for k, kind in enumerate(HEIGHT):
        side = cells(os.path.join(SRC, f'{kind}_side.png'))
        front = cells(os.path.join(SRC, f'{kind}_front.png'))
        idle, walk = side[0][:4], side[1][:4] + side[2][:4]
        down, up = front[0][:4] + front[1][:4], front[2][:4] + front[3][:4]
        s_side = HEIGHT[kind] / idle[0].height
        s_front = HEIGHT[kind] / float(np.median([f.height for f in down + up]))
        stand_path = os.path.join(SRC, f'{kind}_stand.png')
        if os.path.exists(stand_path):
            front_stand, back_stand = cells(stand_path)[0][:2]
            stand_down, stand_up = breathing(front_stand, HEIGHT[kind]), breathing(back_stand, HEIGHT[kind])
            # đi trực diện / sau lưng: cùng cỡ người với lúc đứng (sheet đi vẽ người đậm hơn nên không canh theo chiều cao)
            med = lambda fs: float(np.median([area(f) for f in fs]))
            s_down = (HEIGHT[kind] / front_stand.height) * (area(front_stand) / med(down)) ** .5
            s_up = (HEIGHT[kind] / back_stand.height) * (area(back_stand) / med(up)) ** .5
        else:
            s_down = s_up = s_front
            stand_down = [place(legs_closed(down), s_front)] * 4
            stand_up = [place(legs_closed(up), s_front)] * 4
        sets = {
            'idle': [place(f, s_side) for f in idle],
            'walk': [place(f, s_side) for f in walk],
            'walk_down': [place(f, s_down) for f in down],
            'idle_down': stand_down,
            'walk_up': [place(f, s_up) for f in up],
            'idle_up': stand_up,
        }
        for r, (name, frames) in enumerate(sets.items()):
            for i, f in enumerate(frames):
                save(f, f'npc_{kind}_{name}_{i:02d}')
                sheet.alpha_composite(f.resize((FW // 2, FH // 2), Image.LANCZOS), (i * FW // 2, (k * 6 + r) * FH // 2))
        print(kind, 'xong', flush=True)
    sheet.save(os.path.join(HERE, 'station_npc_preview.png'))


if __name__ == '__main__':
    main()
