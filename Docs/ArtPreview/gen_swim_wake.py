"""Hiệu ứng nước động quanh nhân vật khi bơi (MEC-01): dải nước, gợn sóng, bọt khí.
Xuất ra Assets/_Project/Art/VFX/SwimWake/. Hình trắng, vẽ theo chiều bơi sang phải; màu nằm trong SwimWakeConfig.
Chạy: python gen_swim_wake.py [ảnh_xem_trước.png]  (xem trước = mô phỏng cùng số mặc định của SwimWakeConfig)
"""
import math, os, random, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "..", "..", "Assets", "_Project", "Art")
OUT = os.path.join(ART, "VFX", "SwimWake")


def save(name, alpha):
    a = (np.clip(alpha, 0, 1) * 255).astype(np.uint8)
    img = np.full(a.shape + (4,), 255, np.uint8)
    img[..., 3] = a
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, name))


def grid(w, h):
    y, x = np.mgrid[0:h, 0:w]
    return (x + .5) / w, (y + .5) / h


def strand():
    """Dải nước: mặt cắt mềm, đuôi (trái, u=0) tan dài, đầu (phải) tan ngắn. Kéo giãn theo cả dải (LineRenderer Stretch)."""
    w, h = 256, 64
    x, y = grid(w, h)
    save("wake_strand.png", strand_alpha(x, (y - .5) * 2))


def strand_alpha(u, v):
    ends = np.sin(np.clip(u, 0, 1) ** .8 * math.pi) ** 1.5
    return (.62 * np.exp(-(v / .26) ** 2) + .38 * np.exp(-(v / .45) ** 2)) * ends * (np.abs(v) < 1)


def ripple():
    """Gợn sóng hình lưỡi liềm ")" nhoè mềm, mờ về hai đầu."""
    n = 192
    x, y = grid(n, n)
    px, py = (x - .5) * 2, (y - .5) * 2
    r, ang = np.hypot(px * 1.25, py), np.arctan2(py, px)
    side = np.clip(np.cos(ang * .75), 0, 1) ** 2.5
    d = r + .05 * np.sin(ang * 2.1 + .8) - .74
    save("wake_ripple.png", np.where(d > 0, np.exp(-(d / .07) ** 2), np.exp(-(d / .2) ** 2)) * .8 * side)


def bubble():
    n = 64
    x, y = grid(n, n)
    px, py = (x - .5) * 2, (y - .5) * 2
    r = np.hypot(px, py)
    ring = np.exp(-((r - .74) / .11) ** 2)
    fill = .16 * (r < .74)
    spot = np.exp(-(np.hypot(px + .28, py + .3) / .16) ** 2)
    save("wake_bubble.png", ring * .85 + fill + spot)


def flow(x, y, t):
    """Dòng nước xoáy nhẹ, trơn (cùng công thức PlayerSwimWake.Flow)."""
    return (math.sin(y * 2.3 + t * 1.3) + .5 * math.sin(y * 4.1 - x * 1.7 + t * .9),
            math.sin(x * 2.1 - t * 1.1) + .5 * math.sin(x * 3.7 + y * 1.9 + t * 1.6))


def preview(path):
    """Mô phỏng 3 cảnh: bơi ngang, bơi lượn cong, dash. Cùng số mặc định của SwimWakeConfig."""
    S = 110
    tint = np.array([200, 240, 255.])
    spr = {k: Image.open(os.path.join(OUT, f"wake_{k}.png")) for k in ("ripple", "bubble")}
    body0 = Image.open(os.path.join(ART, "Characters", "PlayerBasicSuit", "player_basic_swim_00.png")).convert("RGBA")
    body0 = body0.resize((int(body0.width * S / 180), int(body0.height * S / 180)), Image.LANCZOS)
    W, H = 9 * S, int(3.4 * S)
    sheet = Image.new("RGB", (W, H * 3))
    dt = 1 / 60
    for row in range(3):
        random.seed(7)
        x, y, now = -3.0, 0.0, 0.0
        strands, parts, acc, side = [], [], dict(strand=0, ripple=0, bubble=0), 1
        while x < 7.2:
            v = 16.0 if row == 2 and x > 4.3 else 6.0
            h = .75 * math.cos(x * 1.0) if row == 1 else 0
            fx, fy = math.cos(h), math.sin(h)
            x += v * fx * dt; y += v * fy * dt; now += dt
            boost = 1.6 if v > 6 else 1
            for k, gap in (("strand", .55), ("ripple", .7), ("bubble", .9)):
                acc[k] += v * dt
                if acc[k] < gap: continue
                acc[k] -= gap
                q = random.choice((-1, 1))
                if k == "strand":
                    side = -side
                    strands.append(dict(pts=[], side=side * random.uniform(.12, .46), along=random.uniform(-.6, .3), len=random.uniform(1.1, 2.4), run=0, age=0,
                                        ph=random.uniform(0, 6.28), wave=random.uniform(1.1, 1.9), amp=random.uniform(.03, .08), w=random.uniform(.09, .2), a=.42 * boost * random.uniform(.55, 1), on=True))
                elif k == "ripple":
                    o = q * random.uniform(0, .22)
                    parts.append([k, x - .35 * fx - fy * o, y - .35 * fy + fx * o, v * .18 * fx, v * .18 * fy, 0, .6, random.uniform(.38, .8), 1.7, .2 * boost, math.degrees(h) + random.uniform(-25, 25), 0])
                else:
                    o = q * random.uniform(0, .35)
                    parts.append([k, x - .75 * fx - fy * o, y - .75 * fy + fx * o, v * .18 * fx, v * .18 * fy, 0, 1.1, random.uniform(.06, .14), 1.1, .65, 0, .5])
            for s in strands:
                if s["on"]:
                    s["run"] += v * dt
                    o = s["side"] + s["amp"] * math.sin(s["run"] / s["wave"] * 6.283 + s["ph"])
                    s["pts"].append([x + fx * s["along"] - fy * o, y + fy * s["along"] + fx * o, 0])
                    s["on"] = s["run"] < s["len"]
                else: s["age"] += dt
                for p in s["pts"]:
                    p[2] += dt
                    ux, uy = flow(p[0], p[1], now)
                    g = .16 * min(1, p[2] / .3)
                    p[0] += ux * g * dt; p[1] += uy * g * dt
            strands = [s for s in strands if s["age"] < .75]
            for p in parts:
                p[5] += dt; d = math.exp(-2 * p[5])
                p[1] += p[3] * d * dt; p[2] += (p[4] * d + p[11]) * dt
            parts = [p for p in parts if p[5] < p[6]]
        oy = H / 2 + (y * S if row == 1 else 0)
        alpha = np.zeros((H, W))
        gy, gx = np.mgrid[0:H, 0:W]
        for s in strands:
            pts = s["pts"]
            if len(pts) < 3: continue
            t = s["age"] / .75
            f = s["a"] * min(1, s["run"] / .5) * (1 - t) ** 1.5
            wide = s["w"] * (1 + .8 * t) * S / 2
            P = np.array([(p[0] * S, oy - p[1] * S) for p in pts])
            seg = np.hypot(*(P[1:] - P[:-1]).T); L = np.concatenate([[0], np.cumsum(seg)]); tot = max(L[-1], 1e-3)
            best = np.full((H, W), 1e9); U = np.zeros((H, W))
            x0, x1 = int(max(0, P[:, 0].min() - wide)), int(min(W, P[:, 0].max() + wide))
            if x1 <= x0: continue
            sx, sy = gx[:, x0:x1], gy[:, x0:x1]
            for i in range(len(seg)):
                if seg[i] < 1e-6: continue
                d = P[i + 1] - P[i]
                k = np.clip(((sx - P[i, 0]) * d[0] + (sy - P[i, 1]) * d[1]) / seg[i] ** 2, 0, 1)
                q = np.hypot(sx - P[i, 0] - k * d[0], sy - P[i, 1] - k * d[1])
                m = q < best[:, x0:x1]
                best[:, x0:x1][m] = q[m]; U[:, x0:x1][m] = ((L[i] + k * seg[i]) / tot)[m]
            a = strand_alpha(U, best / wide) * f
            alpha = 1 - (1 - alpha) * (1 - np.clip(a, 0, 1))
        bg = np.zeros((H, W, 3)) + (22, 70, 104)
        bg += (tint - bg) * alpha[..., None]
        img = Image.fromarray(bg.astype(np.uint8)).convert("RGBA")
        for k, px, py, _, _, age, life, size, grow, a, rot, _ in parts:
            t = age / life
            iw = max(2, int(size * (1 + (grow - 1) * t) * S))
            im = spr[k].resize((iw, iw), Image.LANCZOS).rotate(rot, Image.BICUBIC, expand=True)
            f = min(1, a) * min(1, t / .1) * (1 - t) ** 1.2
            c = Image.new("RGBA", im.size, (200, 240, 255, 255)); c.putalpha(im.getchannel("A").point(lambda q: int(q * f)))
            layer = Image.new("RGBA", img.size)
            layer.paste(c, (int(px * S - im.width / 2), int(oy - py * S - im.height / 2)))
            img = Image.alpha_composite(img, layer)
        body = body0.rotate(math.degrees(h), Image.BICUBIC, expand=True)
        layer = Image.new("RGBA", img.size)
        layer.paste(body, (int(x * S - body.width / 2), int(oy - y * S - body.height / 2)))
        sheet.paste(Image.alpha_composite(img, layer).convert("RGB"), (0, H * row))
    sheet.save(path)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    strand(); ripple(); bubble()
    if len(sys.argv) > 1: preview(sys.argv[1])
