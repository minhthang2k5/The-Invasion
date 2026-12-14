"""Bố cục Khu 2 (toạ độ unit, y xuống) dùng chung cho bản phác và bản xuất."""
import math
import numpy as np
from PIL import Image, ImageDraw
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../zone1')); sys.dont_write_bytecode = True
import terrain as T

GW, GH = 98, 55
ORIGIN = (100.0, -30.5)                    # góc dưới trái của Khu 2 trong Base1: tách hẳn Khu 1, sang bằng chuyển cảnh
DEEP = [(74, 29), (73.5, 32), (75.6, 35.5), (72.2, 39), (71.8, 43), (74.5, 46.5), (78, 47.5)]
ELLIPSES = [(28, 10, 8.5, 6.2), (40, 9, 12, 7.6), (51, 10.5, 9, 6.6),              # khoang cá
            (66, 26, 9, 6), (78, 27, 10.5, 6.6), (88.5, 25, 7, 5.2),               # hang sứa
            (83, 48, 6.6, 3.9), (9, 10, 7.6, 5.6)]                                 # hang thạch anh, khoang tập
TUNNELS = [([(54, 12), (59, 17), (61, 23), (64, 25)], 2.7), (DEEP, 1.3), ([(91, 25), (100, 23.5)], 2.3),
           ([(-2, 10), (4, 10)], 2.3), ([(14, 10), (23, 10)], 1.9)]
ISLANDS = [(37.5, 11.5, 2.0, 1.4), (47, 6.6, 1.7, 1.1), (78.5, 25.2, 2.1, 1.5)]

def mask(U):
    """True = đá. Trả mảng cỡ (GH*U, GW*U)."""
    W, H = GW*U, GH*U
    T.U, T.W, T.H = U, W, H
    im = Image.new('L', (W, H), 0); d = ImageDraw.Draw(im)
    for cx, cy, rx, ry in ELLIPSES: d.ellipse([(cx-rx)*U, (cy-ry)*U, (cx+rx)*U, (cy+ry)*U], fill=255)
    for pts, r in TUNNELS:
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            n = int(math.hypot(bx-ax, by-ay)*6) + 2
            for k in range(n + 1):
                x, y = ax + (bx-ax)*k/n, ay + (by-ay)*k/n
                d.ellipse([(x-r)*U, (y-r)*U, (x+r)*U, (y+r)*U], fill=255)
    for cx, cy, rx, ry in ISLANDS: d.ellipse([(cx-rx)*U, (cy-ry)*U, (cx+rx)*U, (cy+ry)*U], fill=0)
    base = np.asarray(im) > 127
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    dx = (T.fbm(W, H, 2.4*U, 5, 4) - .5)*1.9*U + (T.fbm(W, H, .55*U, 6, 3) - .5)*.7*U
    dy = (T.fbm(W, H, 2.4*U, 7, 4) - .5)*1.9*U + (T.fbm(W, H, .55*U, 8, 3) - .5)*.7*U
    calm = (X > 66*U) & (Y > 31*U) & (X < 78*U)          # hầm hẹp giữ đúng bề rộng
    dx = np.where(calm, dx*.3, dx); dy = np.where(calm, dy*.3, dy)
    water = base[np.clip(Y + dy, 0, H - 1).astype(np.int32), np.clip(X + dx, 0, W - 1).astype(np.int32)]
    wx_ = ORIGIN[0] + X/U                              # nối Khu 1: cùng công thức với zone.py
    mid_ = 10.0 + .45*np.sin(wx_*.9) + .2*np.sin(wx_*2.7)
    half_ = 2.5 + .45*np.sin(wx_*1.7 + 1.3) + .2*np.sin(wx_*4.3)
    water = np.where(X < 3*U, (np.abs(Y/U - mid_) < half_) | (water & (X > 1.6*U)), water).astype(bool)
    return ~water

def floor_at(m, U, x, ref):
    """Đáy thật bên dưới độ cao ref (bỏ qua mỏm lơ lửng), tính bằng unit."""
    col = m[:, int(min(m.shape[1] - 1, max(0, x*U)))]; y = int(ref*U); thick = int(2*U)
    while y < len(col) - thick and not col[y:y + thick].all(): y += 2
    return y/U

def ceil_at(m, U, x, ref):
    """Trần ngay trên điểm ref."""
    col = m[:, int(x*U)]; y = int(ref*U)
    while y > 0 and not col[y]: y -= 1
    return (y + 1)/U
