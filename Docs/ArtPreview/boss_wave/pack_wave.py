"""Lưỡi liềm nước của Nữ vương: cắt đoạn lặp của video nền xanh (Sorceress AutoSprite), tách nền, xếp spritesheet.
python pack_wave.py <video.mp4> <wave_sheet.png> [xem_thu.gif]
25 frame (frame 1..25 của video 24 fps, frame 26 khớp frame 1), lưới 5x5, mỗi ô 384 px."""
import sys
import cv2
import numpy as np
from PIL import Image

FIRST, COUNT, COLS, CELL = 1, 25, 5, 384


def key(frame, size=(CELL, CELL)):
    """Tách nền xanh lá: alpha theo độ trội của kênh G, trả màu gốc của phần bán trong suốt."""
    f = frame[..., ::-1].astype(np.float32)                       # RGB
    bg = np.median(f[:40, :40].reshape(-1, 3), axis=0)
    excess = f[..., 1] - np.maximum(f[..., 0], f[..., 2])
    a = np.clip(1 - excess / (bg[1] - max(bg[0], bg[2])), 0, 1)
    a = np.clip((a - 0.08) / 0.84, 0, 1)                          # bỏ nhiễu nén ở nền, giữ mép mềm
    rgb = (f - (1 - a[..., None]) * bg) / np.maximum(a, 0.05)[..., None]
    rgb[..., 1] = np.minimum(rgb[..., 1], np.maximum(rgb[..., 0], rgb[..., 2]))   # khử ám xanh lá
    out = np.dstack([np.clip(rgb, 0, 255), a * 255])
    pre = out.copy(); pre[..., :3] *= a[..., None]                # thu nhỏ ở dạng nhân alpha để viền không bẩn
    pre = cv2.resize(pre, size, interpolation=cv2.INTER_AREA)
    al = pre[..., 3:] / 255
    pre[..., :3] = np.where(al > 0.01, pre[..., :3] / np.maximum(al, 0.01), 0)
    return Image.fromarray(np.clip(pre, 0, 255).astype(np.uint8), 'RGBA')


def main():
    cap = cv2.VideoCapture(sys.argv[1]); frames = []
    while True:
        ok, f = cap.read()
        if not ok: break
        frames.append(f)
    cells = [key(f) for f in frames[FIRST:FIRST + COUNT]]
    sheet = Image.new('RGBA', (COLS * CELL, -(-COUNT // COLS) * CELL), (0, 0, 0, 0))
    for i, im in enumerate(cells): sheet.paste(im, ((i % COLS) * CELL, (i // COLS) * CELL))
    sheet.save(sys.argv[2]); print('sheet', sheet.size)
    if len(sys.argv) > 3:
        shots = []
        for im in cells:
            b = Image.new('RGBA', im.size, (16, 40, 56, 255)); b.alpha_composite(im); shots.append(b.convert('RGB'))
        shots[0].save(sys.argv[3], save_all=True, append_images=shots[1:], duration=42, loop=0)


if __name__ == '__main__':
    main()
