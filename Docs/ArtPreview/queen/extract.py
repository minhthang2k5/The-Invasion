"""Tách Nữ vương khỏi tờ ảnh (phase 1 bên phải, phase 2 bên trái) bằng khử nền: nền teal tối gần đồng nhất."""
import sys
import numpy as np
from PIL import Image, ImageFilter
src = Image.open('src/queen_sheet.webp').convert('RGB'); a = np.array(src).astype(np.float32)
H, W = a.shape[:2]
# nền: mặt phẳng màu khớp từ viền
ys, xs = np.mgrid[0:H, 0:W]
edge = np.zeros((H, W), bool); edge[:6] = edge[-6:] = True; edge[:, :6] = edge[:, -6:] = True
A = np.stack([xs[edge], ys[edge], np.ones(edge.sum())], 1)
bg = np.zeros_like(a)
for ch in range(3):
    coef, *_ = np.linalg.lstsq(A, a[..., ch][edge], rcond=None); bg[..., ch] = coef[0] * xs + coef[1] * ys + coef[2]
dist = np.sqrt(((a - bg) ** 2).sum(-1))
alpha = np.clip((dist - 7) / 20, 0, 1)
# nền lẫn trong cơ thể (vùng tối) -> chỉ giữ thành phần liên thông lớn + lấp lỗ nhỏ
m = Image.fromarray(((alpha > .35) * 255).astype(np.uint8), 'L')
closed = m.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.MinFilter(13))       # chỉ lấp khe hẹp (< ~12 px)
density = np.array(m.filter(ImageFilter.BoxBlur(14))).astype(np.float32) / 255      # chỉ lấp lỗ nằm sâu trong thân
holes = (np.array(closed) > 0) & (np.array(m) == 0) & (density > .62)
alpha[holes & (alpha < .9)] = 1.0
# bỏ chữ, khung vương miện, đường kẻ giữa
def panel(name, x0, x1, y0, y1, drop=()):
    al = alpha.copy()
    for (dx0, dx1, dy0, dy1) in drop: al[dy0:dy1, dx0:dx1] = 0
    sub_a = al[y0:y1, x0:x1]; sub = a[y0:y1, x0:x1]; sbg = bg[y0:y1, x0:x1]
    af = np.clip(sub_a, 1e-3, 1)[..., None]
    col = np.clip((sub - sbg * (1 - af)) / af, 0, 255)       # gỡ nhiễm nền
    out = np.dstack([col, sub_a * 255]).astype(np.uint8)
    im = Image.fromarray(out, 'RGBA'); bb = im.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox()
    im = im.crop(bb); im.save(name); print(name, im.size, bb)
panel('src/queen_p1.png', 690, 1536, 0, 960, drop=[(1262, 1536, 0, 268)])
panel('src/queen_p2.png', 0, 688, 0, 960)
