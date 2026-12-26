"""Đinh ba nước rơi của Nữ vương: cắt đoạn lặp của video nền xanh (Sorceress AutoSprite), tách nền, xếp spritesheet.
python pack_trident.py <video.mp4> <trident_sheet.png> [xem_thu.gif]
24 frame (frame 24..47 của video 24 fps, frame 48 khớp frame 24), lưới 8x3, mỗi ô 432x768 px. Ba nhánh hướng lên, game lật dọc."""
import sys
import cv2
import numpy as np
from PIL import Image
from pack_wave import key

FIRST, COUNT, COLS, CW, CH = 24, 24, 8, 432, 768


def soften(im):
    """Vệt nước hai bên chạm mép dưới ảnh: cho mờ dần để không bị cắt ngang (chừa cán đinh ba ở giữa)."""
    a = np.array(im).astype(np.float32); yy, xx = np.mgrid[0:CH, 0:CW]
    fade = np.clip((CH - 1 - yy) / (CH * 0.22), 0, 1); side = np.clip((np.abs(xx - CW / 2) - CW * 0.09) / (CW * 0.05), 0, 1)
    a[..., 3] *= 1 - side * (1 - fade)
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def main():
    cap = cv2.VideoCapture(sys.argv[1]); frames = []
    while True:
        ok, f = cap.read()
        if not ok: break
        frames.append(f)
    cells = [soften(key(f, (CW, CH))) for f in frames[FIRST:FIRST + COUNT]]
    sheet = Image.new('RGBA', (COLS * CW, -(-COUNT // COLS) * CH), (0, 0, 0, 0))
    for i, im in enumerate(cells): sheet.paste(im, ((i % COLS) * CW, (i // COLS) * CH))
    sheet.save(sys.argv[2]); print('sheet', sheet.size)
    if len(sys.argv) > 3:
        shots = []
        for im in cells:
            im = im.transpose(Image.FLIP_TOP_BOTTOM); b = Image.new('RGBA', im.size, (16, 40, 56, 255)); b.alpha_composite(im)
            shots.append(b.convert('RGB').resize((CW * 3 // 4, CH * 3 // 4), Image.LANCZOS))
        shots[0].save(sys.argv[3], save_all=True, append_images=shots[1:], duration=42, loop=0)


if __name__ == '__main__':
    main()
