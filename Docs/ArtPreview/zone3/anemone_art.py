"""Hải quỳ phát sáng (kiểu 2: xung sáng chạy dọc xúc tu) cho đường xuống Khu 3.
Chạy: python anemone_art.py <thư mục Art/Levels/Zone3>. Xuất anemone_<màu>_<khung>.png (RGBA, nền trong suốt) và anemone.json."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

TAU = 2 * math.pi


def lerp(a, b, k): return tuple(a[i] + (b[i] - a[i]) * k for i in range(3))
def smooth(a, b, x):
    k = max(0.0, min(1.0, (x - a) / (b - a))); return k * k * (3 - 2 * k)


def palette(s):
    """0 = xa lâu đài (tím hồng) .. 1 = sát lâu đài (lam ngọc, trắng)."""
    far = dict(base=(255, 205, 250), mid=(170, 110, 255), tip=(238, 205, 255), lip=(255, 170, 235))
    nr = dict(base=(255, 222, 244), mid=(24, 186, 255), tip=(190, 252, 255), lip=(255, 190, 225))
    return {k: lerp(far[k], nr[k], s) for k in far}


def spread_v3(t):
    if t < .40: return 1.0
    if t < .54: return 1.0 - .8 * smooth(.40, .54, t)
    if t < .66: return .2
    if t < .80: return .2 + 1.05 * smooth(.66, .80, t)
    return 1.25 - .25 * smooth(.80, 1.0, t)


def tone(light):
    return 255 * (1 - np.exp(-light / 215.0))


def anemone(S, t, variant, s, seed=1, ss=2, detail=1.0):
    W, H = int(2.3 * S), int(1.5 * S)
    rng = np.random.default_rng(seed)
    pal = palette(s)
    cx, by = W / 2, H - .035 * S
    colh = .2 * S
    cy = by - colh
    breath = 1 + .08 * math.sin(TAU * t)
    spread = spread_v3(t) if variant == 3 else breath
    glow_k = (.85 + .15 * math.sin(TAU * t)) if variant == 1 else (.55 + .5 * spread if variant == 3 else 1.0)

    # ---------------- cột thân (có đổ bóng, gân, mụn), ánh viền lam
    colimg = np.zeros((H, W, 4), 'f4')
    yy, xx = np.mgrid[0:H, 0:W].astype('f4')
    v = np.clip((by - yy) / colh, 0, 1)                         # 0 chân .. 1 đỉnh
    half = (.105 - .04 * v) * S * (1 + .05 * np.sin(v * 9))
    xn = (xx - cx) / np.maximum(half, 1)
    inside = (np.abs(xn) < 1) & (yy <= by) & (yy >= cy)
    flare = (((xx - cx) / (.15 * S)) ** 2 + ((yy - (by - .005 * S)) / (.032 * S)) ** 2) < 1
    shade = .5 + .5 * np.sqrt(np.clip(1 - xn * xn, 0, 1)) * (1 - .35 * xn)
    ribs = .85 + .15 * np.sin(v * 30 + np.sin(xn * 3))
    basecol = np.array((24, 24, 72), 'f4')
    c = basecol * (shade * ribs)[..., None] * 1.3
    rim = np.exp(-((1 - np.abs(xn)) * 7) ** 2 * .06) * np.clip(xn, 0, 1) ** 2
    c += rim[..., None] * np.array(pal['mid'], 'f4') * .35
    wr = np.random.default_rng(5)
    for _ in range(70):
        px_, py_ = cx + wr.uniform(-.09, .09) * S, wr.uniform(cy, by)
        rr = wr.uniform(.004, .009) * S
        m = ((xx - px_) ** 2 + (yy - py_) ** 2) < rr * rr
        c[m] += np.array((50, 60, 110), 'f4') * .6
    m_col = (inside | flare)
    colimg[..., :3] = np.clip(c, 0, 255); colimg[..., 3] = m_col * 255
    colimg = Image.fromarray(colimg.astype('u1'), 'RGBA').filter(ImageFilter.GaussianBlur(.6))

    # ---------------- xúc tu: 4 lớp chiều sâu, mỗi lớp mờ khác nhau
    lay_specs = [  # (số, dài, độ rộng, alpha, mờ, trọng số sáng)
        (int(86 * detail), .78, .0085, .36, S * .010, .55),
        (int(96 * detail), .70, .0125, .42, S * .004, .8),
        (int(76 * detail), .56, .0175, .5, S * .0015, 1.0),
        (int(44 * detail), .40, .023, .58, 0, 1.1)]
    light = np.zeros((H, W, 3), 'f4')
    for li, (n, Lf, wf, al, blur, wgt) in enumerate(lay_specs):
        layer = Image.new('RGBA', (W * ss, H * ss), (0, 0, 0, 0)); d = ImageDraw.Draw(layer, 'RGBA')
        for k in range(n):
            u0 = (k + rng.uniform(-.4, .4)) / max(1, n - 1)
            phi = ((u0 * 2 - 1) * (1.0 + .1 * li) * 1.28 + rng.normal(0, .05)) * spread
            L = Lf * S * rng.uniform(.8, 1.15) * (.82 + .18 * spread if variant == 3 else 1.0)
            k0 = rng.uniform(1.5, 3.1) * (1 if phi >= 0 else -1) * (1 if abs(phi) > .1 else rng.choice([-1, 1]))
            a1, a2 = rng.uniform(.6, 1.7), rng.uniform(.3, 1.0)
            f1, f2 = rng.uniform(.7, 1.6), rng.uniform(1.4, 3.0)
            p1, p2, ph = rng.random(), rng.random(), rng.random() * TAU
            hue = rng.uniform(0, 1)
            midc = lerp(pal['mid'], (60, 240, 228) if s > .5 else (220, 130, 255), hue * .5)
            wid = wf * S * rng.uniform(.8, 1.25)
            ox = rng.uniform(-.07, .07) * S * (1 - li * .15)
            N = 44; pts = []; x, y = cx + ox, cy; th = phi; du = 1.0 / N
            for i in range(N + 1):
                u = i / N
                kappa = k0 * u * .85 * min(1.0, spread) + a1 * math.sin(TAU * (f1 * u + p1)) * .8 + a2 * math.sin(TAU * (f2 * u + p2)) * .45
                sw = (.9 if variant == 1 else .5 if variant == 2 else .75) * math.sin(TAU * t - u * 3.4 + ph) * u * 1.15
                if variant == 3: sw *= (.4 + .8 * smooth(.66, .9, t) + (.5 * (1 - smooth(.40, .54, t)) if t < .54 else 0))
                th += (kappa + sw) * du * 1.6
                pts.append((x, y)); step = L * du
                x += math.sin(th) * step; y -= math.cos(th) * step
            for i in range(N):
                u = i / N
                wv = wid * (1 - .72 * u)
                if u < .2: c1 = lerp(pal['base'], midc, u / .2 * .6)
                elif u < .55: c1 = lerp(lerp(pal['base'], midc, .6), midc, (u - .2) / .35)
                else: c1 = lerp(midc, pal['tip'], (u - .55) / .45)
                br = 1.0
                if variant == 2:
                    pph = (t - (k / n) * 1.0 + li * .17) % 1.0
                    g = math.exp(-((u - pph) ** 2) / .01) + math.exp(-((u - pph + 1) ** 2) / .01)
                    c1 = tuple(min(255, v_ * (.62 + 1.1 * g)) for v_ in c1); br = .75 + .55 * g
                elif variant == 3 and .66 < t < .86:
                    c1 = tuple(min(255, v_ * (1 + .2 * math.sin(math.pi * (t - .66) / .2))) for v_ in c1)
                bead = .85 + .15 * math.sin(u * 70 + ph)
                a_ = int(255 * al * bead * (1 - .3 * u) * br)
                (x0, y0), (x1, y1) = pts[i], pts[i + 1]
                nx, ny = -(y1 - y0), (x1 - x0); l = math.hypot(nx, ny) or 1
                for ww, cc, aa in ((wv, c1, a_), (wv * .38, tuple(min(255, v_ * .62 + 95) for v_ in c1), int(a_ * .9))):
                    qx, qy = nx / l * ww * .5, ny / l * ww * .5
                    d.polygon([((x0 - qx) * ss, (y0 - qy) * ss), ((x0 + qx) * ss, (y0 + qy) * ss), ((x1 + qx) * ss, (y1 + qy) * ss), ((x1 - qx) * ss, (y1 - qy) * ss)],
                              fill=tuple(int(v_) for v_ in cc) + (max(0, min(255, aa)),))
            # đầu mút: hạt sáng nhỏ
            if li >= 1:
                tx, ty = pts[-1]; r = wid * .5
                d.ellipse([(tx - r) * ss, (ty - r) * ss, (tx + r) * ss, (ty + r) * ss], fill=tuple(int(v_) for v_ in pal['tip']) + (int(255 * al),))
        layer = layer.resize((W, H), Image.LANCZOS)
        if blur: layer = layer.filter(ImageFilter.GaussianBlur(blur))
        a_ = np.asarray(layer, 'f4')
        light += a_[..., :3] * (a_[..., 3:4] / 255.) * wgt * .72
        if li == 1:   # lớp giữa vẽ xong thì chen thân cột và miệng giữa các lớp (gần như không thấy, chỉ để có chiều sâu)
            pass

    # ---------------- môi miệng xếp nếp hồng trắng
    lips = Image.new('RGBA', (W * ss, H * ss), (0, 0, 0, 0)); d = ImageDraw.Draw(lips, 'RGBA')
    nl = 24
    for k in range(nl):
        a0 = TAU * k / nl
        for rr in (1.0, .72):
            x0 = cx + math.cos(a0) * .068 * S * rr; y0 = cy + math.sin(a0) * .012 * S * rr
            hgt = (.05 + .02 * math.sin(k * 2.7 + t * TAU)) * S * (spread ** .4)
            lx, ly = x0 + math.cos(a0) * .02 * S, y0 - hgt
            d.line([(x0 * ss, y0 * ss), (lx * ss, ly * ss)], fill=tuple(int(v_) for v_ in pal['lip']) + (210,), width=int(.016 * S * ss))
            d.line([(x0 * ss, y0 * ss), (lx * ss, ly * ss)], fill=(255, 235, 248, 150), width=max(1, int(.004 * S * ss)))
    lips = lips.resize((W, H), Image.LANCZOS)
    a_ = np.asarray(lips, 'f4'); light += a_[..., :3] * (a_[..., 3:4] / 255.) * 1.0
    mouth = np.exp(-((xx - cx) / (.045 * S)) ** 2 - ((yy - cy) / (.012 * S)) ** 2)
    light *= (1 - .85 * mouth)[..., None]
    # hạt phù du bay lên khi bung (kiểu 3) và hạt lơ lửng quanh
    motes = []
    for k in range(10 if variant != 3 else 22):
        if variant == 3:
            age = ((t - .68) % 1.0) / .5 - k * .01
            if not (0 <= age <= 1): continue
            ang = TAU * k / 22 + rng.random()
            R_ = (.1 + .6 * age) * S
            motes.append((cx + math.sin(ang) * R_ * .95, cy - .12 * S - abs(math.cos(ang * .6)) * R_ * .9 - age * .3 * S, (1 - age) * (.6 + .4 * math.sin(TAU * (k * .31 + t * 4)))))
        else:
            u = (t + k * .11) % 1.0
            motes.append((cx + math.sin(TAU * (k * .37 + u)) * .6 * S, cy - u * .9 * S - .1 * S, math.sin(math.pi * u) * .7))
    for (mx, my, al_) in motes:
        r = .018 * S
        x0, y0, x1, y1 = max(int(mx - 5 * r), 0), max(int(my - 5 * r), 0), min(int(mx + 5 * r), W), min(int(my + 5 * r), H)
        if x1 > x0 and y1 > y0:
            gy_, gx_ = np.mgrid[y0:y1, x0:x1]
            light[y0:y1, x0:x1] += np.exp(-(((gx_ - mx) ** 2 + (gy_ - my) ** 2) / (r * r)) * 2)[..., None] * np.array((190, 245, 255), 'f4') * al_ * 1.4

    # ---------------- bloom nhiều tầng + quầng miệng
    bl = Image.fromarray(np.clip(light, 0, 255).astype('u1'))
    for rad, k in ((S * .02, .3), (S * .07, .28), (S * .18, .22)):
        light += np.asarray(bl.filter(ImageFilter.GaussianBlur(rad)), 'f4') * k
    light += np.exp(-(np.hypot(xx - cx, yy - cy) / (.22 * S)) ** 2 * 2)[..., None] * np.array(pal['mid'], 'f4') * .3
    light *= glow_k
    return colimg, tone(light), (cx, by)




OUT = sys.argv[1]
FR, S_PX, PPU = 20, 162, 90
S_VAR = (0.0, .22, .45, .68)                       # tím hồng (đầu hang) -> lam ngọc (cuối đường xuống)
meta = dict(ppu=PPU, frames=FR, variants=len(S_VAR))
for v, sv in enumerate(S_VAR):
    for i in range(FR):
        col, light, (cx, by) = anemone(S_PX, i / FR, 2, sv, seed=3 + v, ss=2, detail=.8)
        c = np.asarray(col, 'f4'); a_col = c[..., 3] / 255.
        arr = c[..., :3] * a_col[..., None]
        arr = 255 - (255 - arr) * (255 - np.clip(light, 0, 255)) / 255.
        lum = arr.max(2) / 255.
        h_, w_ = lum.shape
        yy_, xx_ = np.mgrid[0:h_, 0:w_].astype('f4'); m_ = 46.0
        sm = lambda x: np.clip(x / m_, 0, 1) ** 2 * (3 - 2 * np.clip(x / m_, 0, 1))
        bot = np.clip((h_ - 1 - yy_) / 20.0, 0, 1); bot = bot * bot * (3 - 2 * bot)
        edge = sm(xx_) * sm(w_ - 1 - xx_) * sm(yy_) * bot                       # quầng sáng tắt dần ở mép, không lộ khung vuông
        alpha = np.clip(np.maximum(a_col, lum * 1.2 * edge), 0, 1)
        rgb = np.clip(arr / np.maximum(alpha[..., None], 1e-3), 0, 255)
        img = Image.fromarray(np.dstack([rgb, alpha * 255]).astype('u1'), 'RGBA')
        img.save(os.path.join(OUT, 'anemone_%d_%02d.png' % (v, i)))
        h, w = alpha.shape
        meta['size'] = [w, h]; meta['pivot'] = [round(cx / w, 4), round(1 - by / h, 4)]
json.dump(meta, open(os.path.join(OUT, 'anemone.json'), 'w'))
print('anemone', meta)
