"""Bố cục Khu 3 (toạ độ unit, y xuống): hang uốn lượn từ Khu 2, bậc đá ven vách, đại lộ tượng, lâu đài.
Dùng chung cho bản xuất (export.py). Toạ độ gốc (0,0) = góc trên trái của Khu 3."""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../zone1')); sys.dont_write_bytecode = True
import terrain as T

GW, GH = 170, 112
ORIGIN = (86.0, -152.5)                    # góc dưới trái của Khu 3 trong Base1 (nằm hẳn dưới Khu 2)
TOP_Y = ORIGIN[1] + GH                     # y Unity của mép trên (-40,5)
ROOM_A_X0 = 109.6                          # mép trái khung máy quay của hang: người chơi chạm mép màn hình thì chuyển về Khu 2


def uni(x, y):
    return dict(x=round(float(ORIGIN[0] + x), 3), y=round(float(ORIGIN[1] + GH - y), 3))


def catmull(pts, n=12):
    out = []
    for i in range(len(pts) - 1):
        p0 = pts[max(i - 1, 0)]; p1 = pts[i]; p2 = pts[i + 1]; p3 = pts[min(i + 2, len(pts) - 1)]
        for j in range(n):
            t = j / n
            out.append(tuple(.5 * ((2 * p1[k]) + (-p0[k] + p2[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t * t
                                   + (-p0[k] + 3 * p1[k] - 3 * p2[k] + p3[k]) * t ** 3) for k in (0, 1)))
    out.append(pts[-1])
    return out


# ---- hang xuống (toạ độ của bản xem thử: x thế giới - 86, y = 9,5 - y thế giới)
O = lambda x, y: (x - 86.0, 9.5 - y)
CAVE_CL = catmull([O(192, 1.0), O(198.2, 0.8), O(204, -.8), O(210, -5), O(215.5, -12), O(212.5, -19), O(206.5, -23.5),
                   O(209, -29.5), O(216, -33.5), O(222, -37.5), O(226, -41)], 14)


def cave_walls():
    rng = np.random.default_rng(9)
    left, right = [], []
    for i, (x, y) in enumerate(CAVE_CL):
        a = CAVE_CL[max(i - 1, 0)]; b = CAVE_CL[min(i + 1, len(CAVE_CL) - 1)]
        tx, ty = b[0] - a[0], b[1] - a[1]; l = math.hypot(tx, ty) or 1
        nx, ny = -ty / l, tx / l
        w = 4.3 + 1.0 * math.sin(i * .12) + .8 * math.sin(i * .31 + 1) + rng.normal(0, .15)
        left.append((x + nx * w, y + ny * w)); right.append((x - nx * w, y - ny * w))
    return left, right


LEFT, RIGHT = cave_walls()
# gờ đá nhô vào từ vách (chỉ số trên đường tâm, phía)
LEDGES = [(30, 'R'), (56, 'L'), (82, 'R'), (108, 'L'), (134, 'R')]


def ledge_poly(idx, side):
    wall = RIGHT[idx] if side == 'R' else LEFT[idx]
    wx, wy = wall
    d = -1 if wx > CAVE_CL[idx][0] else 1
    ln = 3.2
    pts = [(wx - d * 1.6, wy + .4), (wx + d * ln * .35, wy + .1), (wx + d * ln, wy + .25), (wx + d * (ln + .8), wy - .5),
           (wx + d * ln * .8, wy - 1.7), (wx + d * ln * .45, wy - 2.2), (wx + d * .5, wy - 2.8), (wx - d * 1.6, wy - 2.8)]
    return pts


# ---- bể nước phía dưới (lâu đài) và vách phải
CLIFF = [O(242, -38), O(240.5, -44), O(244, -52), O(238.5, -58), O(242, -66), O(237, -74), O(241, -82), O(244, -90)]
SHELVES = [(O(0, -46.5)[1], 241.5 - 86, 10), (O(0, -58.5)[1], 238.5 - 86, 11), (O(0, -70.5)[1], 238 - 86, 10), (O(0, -81.5)[1], 241 - 86, 9)]  # (y, x phải, dài)
SLAB = [O(88, -34), O(92, -34), O(120, -36.5), O(150, -34.5), O(182, -36), O(197.5, -34), O(210, -38), O(226, -36.5), O(240, -38.5)]

# đại lộ: (x trái, x phải, y) theo thế giới bản xem thử; None = bậc thang
AVENUE = [(224, 252, -90), (214, 224, None), (196, 214, -88), (186, 196, None), (170, 186, -86), (162, 170, None), (88, 162, -84)]


def floor_profile():
    """Đường đáy (x, y) từ trái sang phải, đã gồm các bậc."""
    seq, prev = [], -90
    for (xa, xb, y) in AVENUE:
        if y is None:
            nxt = [l for l in AVENUE if l[1] == xa][0][2]
            for k in range(8):
                xs = xb - (xb - xa) * k / 8
                ys = prev + (nxt - prev) * (k + 1) / 8
                seq += [(xs, ys), (xs - (xb - xa) / 8, ys)]
            prev = nxt
        else:
            seq += [(xb, y), (xa, y)]
            prev = y
    return [O(x, y) for x, y in sorted(seq, key=lambda p: p[0])]


FLOOR = floor_profile()
LANDINGS = [(O(xa, 0)[0], O(xb, 0)[0], O(0, y)[1]) for (xa, xb, y) in AVENUE if y is not None]   # (x0, x1, y xuống)


def basin_polygon():
    top = [(p[0], p[1]) for p in SLAB]
    top = [(2, 43.5)] + top[1:] + [O(254, -37)]
    cliff = [(x, y) for x, y in CLIFF]
    right_edge = [(cliff[-1][0], cliff[-1][1])]
    floor = [(x, y) for x, y in FLOOR if x <= cliff[-1][0]]
    return top + cliff + floor[::-1] + [(2, floor[0][1]), (2, 43.5)]


def mask(U):
    """True = đá. Mảng cỡ (GH*U, GW*U)."""
    W, H = GW * U, GH * U
    T.U, T.W, T.H = U, W, H
    im = Image.new('L', (W, H), 255)
    d = ImageDraw.Draw(im)
    P = lambda pts: [(x * U, y * U) for x, y in pts]
    d.polygon(P(basin_polygon()), fill=0)
    d.polygon(P(LEFT + RIGHT[::-1]), fill=0)
    d.ellipse(P([(109.5, 5.4), (118, 12)]), fill=0)            # khoang đón người từ Khu 2
    d.rectangle(P([(100, 6.5), (113, 10.7)]), fill=0)          # hầm thông ra ngoài mép màn hình (phần x < ROOM_A_X0 không bao giờ hiện)
    for idx, side in LEDGES: d.polygon(P(ledge_poly(idx, side)), fill=255)
    for (y, xr, ln) in SHELVES:
        d.polygon(P([(xr + 1.5, y + .5), (xr - ln * .2, y + .3), (xr - ln * .6, y + .5), (xr - ln, y), (xr - ln * 1.05, y - 1), (xr - ln * .7, y - 2.2),
                     (xr - ln * .3, y - 2.8), (xr + 1.5, y - 3.4)]), fill=255)
    for k in range(3):                                            # nhũ đá ở miệng hang
        x = 128 + k * 1.7; d.polygon(P([(x - .5, 45), (x + .5, 45), (x + (k % 2 - .5) * .4, 45 + 1.8 + (k % 3) * .7)]), fill=255)
    base = np.asarray(im) > 127
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    dx = (T.fbm(W, H, 2.4 * U, 5, 4) - .5) * 1.5 * U + (T.fbm(W, H, .55 * U, 6, 3) - .5) * .6 * U
    dy = (T.fbm(W, H, 2.4 * U, 7, 4) - .5) * 1.5 * U + (T.fbm(W, H, .55 * U, 8, 3) - .5) * .6 * U
    calm = Y > 88 * U                                             # đáy đại lộ giữ phẳng
    dx = np.where(calm, 0, dx); dy = np.where(calm, 0, dy)
    water = ~base[np.clip(Y + dy, 0, H - 1).astype(np.int32), np.clip(X + dx, 0, W - 1).astype(np.int32)]
    return ~water


def floor_at(m, U, x, ref):
    col = m[:, int(min(m.shape[1] - 1, max(0, x * U)))]; y = int(ref * U); thick = int(1.5 * U)
    while y < len(col) - thick and not col[y:y + thick].all(): y += 2
    return y / U
