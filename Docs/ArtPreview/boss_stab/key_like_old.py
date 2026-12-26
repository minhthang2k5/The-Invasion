"""Tách nền xanh cho clip mới của Nữ vương mà ra đúng màu các clip cũ (Corridor Key đổi tông xanh lục -> xanh dương).
Học bảng màu 3D (RGB nền xanh -> RGBA đã tách) từ clip đâm cũ, vốn có cả video gốc lẫn spritesheet đã tách.
python key_like_old.py <video_cu.mp4> <sheet_cu.png> <video_moi.mp4> <sheet_moi.png> [frame,frame,...]"""
import sys
import cv2
import numpy as np

N, CELL, COLS = 40, 512, 8


def load(path):
    cap = cv2.VideoCapture(path); out = []
    while True:
        ok, f = cap.read()
        if not ok: return out
        out.append(f)


def pairs(video, sheet):
    """Sheet lấy mẫu 15 fps, video 24 fps: ô i khớp đúng frame 1.6 i khi i chia hết cho 5."""
    for i in range(0, 46, 5):
        cell = sheet[(i // COLS) * CELL:(i // COLS + 1) * CELL, (i % COLS) * CELL:(i % COLS + 1) * CELL]
        yield cv2.resize(video[i * 8 // 5], (CELL, CELL), interpolation=cv2.INTER_AREA), cell


def blur(v, s):
    r = min(max(1, int(3 * s)), (N - 1) // 2); k = np.exp(-np.arange(-r, r + 1) ** 2 / (2 * s * s)); k /= k.sum()
    for ax in range(3): v = np.apply_along_axis(lambda m: np.convolve(m, k, 'same'), ax, v)
    return v


def learn(data):
    acc = np.zeros((N, N, N, 5))                       # premultiplied BGR, alpha, số mẫu
    for src, dst in data:
        q = np.minimum(src.reshape(-1, 3).astype(int) * N // 256, N - 1); a = dst[..., 3:].reshape(-1, 1) / 255.
        val = np.hstack([dst[..., :3].reshape(-1, 3) * a, a, np.ones_like(a)])
        idx = q[:, 0] * N * N + q[:, 1] * N + q[:, 2]
        for c in range(5): acc[..., c] += np.bincount(idx, val[:, c], N ** 3).reshape(N, N, N)
    out = np.zeros((N, N, N, 4)); left = np.ones((N, N, N))
    for s, conf in ((0.6, 30), (1.5, 8), (4, 1), (10, 1e-3)):      # ô thiếu mẫu lấy từ vùng lân cận rộng dần
        b = np.stack([blur(acc[..., c], s) for c in range(5)], -1); w = left * (b[..., 4] / (b[..., 4] + conf))
        out += w[..., None] * b[..., :4] / np.maximum(b[..., 4:], 1e-9); left -= w
    return (out / np.maximum(1 - left, 1e-6)[..., None]).astype(np.float32)


def apply(lut, img):
    """Nội suy ba chiều; trả ảnh premultiplied BGR + alpha (0..1)."""
    p = np.clip(img.reshape(-1, 3).astype(np.float32) / 256 * N - 0.5, 0, N - 1.001); i = p.astype(int); f = p - i
    r = np.zeros((len(p), 4), np.float32)
    for d in range(8):
        o = np.array([d >> 2 & 1, d >> 1 & 1, d & 1]); w = np.prod(np.where(o, f, 1 - f), 1); j = i + o
        r += w[:, None] * lut[j[:, 0], j[:, 1], j[:, 2]]
    return r.reshape(img.shape[:2] + (4,))


def finish(pm):
    """Thu về ô 512, bỏ nhiễu nền, trả BGRA thường."""
    if pm.shape[0] != CELL: pm = cv2.resize(pm, (CELL, CELL), interpolation=cv2.INTER_AREA)
    a = pm[..., 3:]; rgb = pm[..., :3] / np.maximum(a, 0.02); a = np.clip((a - 0.06) / 0.88, 0, 1)
    return np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8)


def main():
    old, sheet = load(sys.argv[1]), cv2.imread(sys.argv[2], -1)
    lut = learn(list(pairs(old, sheet)))
    new = load(sys.argv[3]); ids = [int(x) for x in sys.argv[5].split(',')] if len(sys.argv) > 5 else range(len(new))
    ids = list(ids); out = np.zeros((-(-len(ids) // COLS) * CELL, COLS * CELL, 4), np.uint8)
    for k, i in enumerate(ids):
        out[(k // COLS) * CELL:(k // COLS + 1) * CELL, (k % COLS) * CELL:(k % COLS + 1) * CELL] = finish(apply(lut, new[i]))
    cv2.imwrite(sys.argv[4], out); print('sheet', out.shape, 'frames', len(ids))


if __name__ == '__main__':
    main()
