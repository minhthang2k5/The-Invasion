"""Ảnh trang trí cho menu chính (B5): bong bóng, tia sáng mặt nước, viền tối, dải tối bên trái, đường kẻ.

Chạy:  python Docs/ArtPreview/gen_menu.py
Xuất:  Assets/_Project/Art/UI/Menu/*.png  (MenuBuilder import khi chạy menu Invasion/B/6)
"""
import os

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "UI", "Menu")


def save(name, rgba):
    os.makedirs(OUT, exist_ok=True)
    arr = np.clip(rgba * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(arr, "RGBA").save(os.path.join(OUT, name + ".png"))
    print("  ", name, arr.shape[1], "x", arr.shape[0])


def white(alpha):
    h, w = alpha.shape
    out = np.ones((h, w, 4), np.float32)
    out[..., 3] = np.clip(alpha, 0, 1)
    return out


def bubble(size=64):
    """Vòng bong bóng: viền sáng mảnh, lòng gần trong suốt, chấm phản quang góc trên trái."""
    ss = 4
    n = size * ss
    y, x = np.mgrid[0:n, 0:n] / ss
    c = size / 2 - 0.5
    r = np.hypot(x - c, y - c)
    R = size / 2 - 3
    rim = np.exp(-((r - R) / 1.4) ** 2)                        # viền
    inner = np.clip(1 - r / R, 0, 1) ** 2 * 0.12               # lòng hơi sáng
    rim_light = 0.55 + 0.45 * np.clip(((c - x) + (c - y)) / (2 * R), -1, 1)  # sáng hơn phía trên trái
    hl = np.exp(-(((x - (c - R * 0.42)) / (R * 0.16)) ** 2 + ((y - (c - R * 0.42)) / (R * 0.11)) ** 2))
    a = np.clip(rim * rim_light + inner + hl * 0.95, 0, 1) * (r < R + 3)
    a = a.reshape(size, ss, size, ss).mean(axis=(1, 3))
    rgba = white(a)
    rgba[..., 0] *= 0.85
    rgba[..., 1] *= 0.97
    save("menu_bubble", rgba)


def light_ray(w=128, h=512):
    """Tia sáng: hẹp ở trên, loe ra phía dưới, mờ dần hai mép và về cuối."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    t = y / (h - 1)
    half = (0.18 + 0.32 * t) * w                               # bề rộng nửa tia theo chiều cao
    d = np.abs(x - (w - 1) / 2) / half
    across = np.clip(1 - d, 0, 1) ** 1.6
    along = np.clip(1 - t, 0, 1) ** 1.3 * np.clip(t * 8, 0, 1)
    a = gaussian_filter(across * along, 2.0)
    save("menu_ray", white(a / a.max()))


def vignette(size=256):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    c = (size - 1) / 2
    r = np.hypot((x - c) / c, (y - c) / c) / np.sqrt(2)
    a = np.clip((r - 0.45) / 0.55, 0, 1) ** 1.8
    rgba = white(a)
    rgba[..., :3] = 0.0
    save("menu_vignette", rgba)


def shade_left(w=256, h=4):
    """Dải tối bên trái (sau chữ, nút) mờ dần sang phải để cảnh biển bên phải lộ ra."""
    t = np.linspace(0, 1, w, dtype=np.float32)
    a = np.clip(1 - t, 0, 1) ** 1.4
    rgba = white(np.tile(a, (h, 1)))
    rgba[..., :3] = 0.0
    save("menu_shade", rgba)


def divider(w=512, h=8):
    """Đường kẻ dưới tiêu đề: sáng ở trái, mờ dần về phải."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    along = np.clip(1 - x / (w - 1), 0, 1) ** 0.8 * np.clip(x / 24, 0, 1)
    across = np.exp(-((y - (h - 1) / 2) / 1.2) ** 2)
    save("menu_divider", white(along * across))


if __name__ == "__main__":
    print("gen_menu ->", OUT)
    bubble()
    light_ray()
    vignette()
    shade_left()
    divider()
