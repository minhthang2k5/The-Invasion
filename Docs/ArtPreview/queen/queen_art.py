"""Nữ vương người cá (boss) vẽ lại nét hơn từ ảnh tham chiếu trong GDD (mục 17.4). Toạ độ làm việc "R" = ảnh tham chiếu phóng 5x (1305x870).
phase1(): không đeo vương miện. Ảnh trả về nhìn sang trái (quay mặt về phía người chơi bên trái)."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

K = 2                       # siêu mẫu
RS = 0.56                   # R -> px ảnh cuối
W, H = 800, 500
OX, OY = 110, 56            # dịch toạ độ R để đầu đinh ba nằm trong ảnh             # ảnh cuối
rng = np.random.default_rng(5)
def S(v): return v * RS * K
def pt(p): return (S(p[0] + OX), S(p[1] + OY))
def c(col, a=255): return tuple(int(max(0, min(255, v))) for v in col) + (a,)
def lerp(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(len(a)))

SKIN = (156, 190, 206); SKIN_L = (214, 238, 244); SKIN_D = (88, 120, 148); SKIN_X = (52, 76, 108)
HAIR = (206, 212, 240); HAIR_L = (244, 246, 255); HAIR_D = (122, 132, 190)
CORAL = (176, 36, 44); CORAL_L = (236, 84, 80); CORAL_D = (96, 18, 34)
IVORY = (226, 214, 188); IVORY_D = (130, 116, 104); IVORY_L = (255, 248, 228)
TAIL_D = (10, 44, 64); TAIL = (16, 96, 112); TAIL_L = (44, 170, 150); TAIL_X = (110, 230, 160)
GREEN = (120, 255, 90); GREEN_D = (40, 150, 60)

def canvas(): return Image.new('RGBA', (W * K, H * K), (0, 0, 0, 0))

def catmull(points, n=14):
    p = [points[0]] + list(points) + [points[-1]]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = p[i - 1], p[i], p[i + 1], p[i + 2]
        for k in range(n):
            t = k / n
            out.append(tuple(.5 * ((2 * p1[j]) + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t * t + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t ** 3) for j in (0, 1)))
    out.append(points[-1]); return out

def stroke(d, path, w0, w1, col, steps_per=1):
    """nét thon dần w0 -> w1 (đơn vị R)"""
    # lấy mẫu dày để nét liền (không thành chuỗi chấm)
    dense = [path[0]]; seg = []
    for a, b in zip(path, path[1:]):
        L = math.hypot(b[0] - a[0], b[1] - a[1]); k = max(1, int(L / max(.8, min(w0, w1) * .18)))
        for j in range(1, k + 1): dense.append((a[0] + (b[0] - a[0]) * j / k, a[1] + (b[1] - a[1]) * j / k))
    n = len(dense)
    for i, (x, y) in enumerate(dense):
        r = S((w0 + (w1 - w0) * i / max(1, n - 1)) / 2)
        sx, sy = pt((x, y)); d.ellipse([sx - r, sy - r, sx + r, sy + r], fill=col)

def poly(d, pts_, fill, outline=None):
    d.polygon([pt(p) for p in pts_], fill=fill, outline=outline)

def grad_fill(im, mask, top, bot, y0, y1, noise=0):
    a = np.zeros((H * K, W * K, 3), np.float32)
    ys = np.clip((np.arange(H * K) - S(y0)) / (S(y1) - S(y0)), 0, 1)[:, None, None]
    a[:] = np.array(top, np.float32) * (1 - ys) + np.array(bot, np.float32) * ys
    layer = Image.fromarray(a.astype(np.uint8), 'RGB').convert('RGBA'); layer.putalpha(mask)
    im.alpha_composite(layer)

def mask_of(fn):
    m = Image.new('L', (W * K, H * K), 0); fn(ImageDraw.Draw(m)); return m

def thorn(d, base, ang, length, wd, col=IVORY, dark=IVORY_D):
    bx, by = base; ex, ey = bx + length * math.cos(ang), by + length * math.sin(ang)
    nx, ny = -math.sin(ang), math.cos(ang)
    poly(d, [(bx + nx * wd, by + ny * wd), (ex, ey), (bx - nx * wd, by - ny * wd)], c(dark))
    poly(d, [(bx + nx * wd * .2, by + ny * wd * .2), (ex, ey), (bx - nx * wd, by - ny * wd)], c(col))

def coral_tuft(d, base, ang, length, n=7, spread=1.0):
    for k in range(n):
        a = ang + (k - (n - 1) / 2) * .26 * spread + rng.uniform(-.08, .08); L = length * rng.uniform(.6, 1.0)
        bx, by = base; mid = (bx + L * .5 * math.cos(a) + rng.uniform(-6, 6), by + L * .5 * math.sin(a) + rng.uniform(-6, 6)); end = (bx + L * math.cos(a), by + L * math.sin(a))
        path = catmull([base, mid, end], 6)
        stroke(d, path, 12, 3, c(CORAL_D)); stroke(d, path, 8, 2, c(CORAL))
        d.line([pt(p) for p in path[:-2]], fill=c(CORAL_L), width=max(1, int(S(1.8))))
        for ph in (.5, .75):   # nhánh con
            i = int(len(path) * ph); px, py = path[i]; b2 = a + (.6 if k % 2 else -.6)
            sub = [(px, py), (px + L * .22 * math.cos(b2), py + L * .22 * math.sin(b2))]
            stroke(d, sub, 6, 2, c(CORAL))

def glow(im, p, r, col, amp=.8):
    Y, X = np.mgrid[0:H * K, 0:W * K].astype(np.float32); sx, sy = pt(p)
    dd = np.clip(1 - np.hypot(X - sx, Y - sy) / S(r), 0, 1) ** 2 * amp
    g = np.zeros((H * K, W * K, 4), np.float32); g[..., :3] = col; g[..., 3] = dd * 255
    im.alpha_composite(Image.fromarray(g.astype(np.uint8), 'RGBA'))

# ------------------------------------------------------------------ các bộ phận
TAIL_PATH = [(470, 430), (520, 520), (610, 616), (750, 700), (920, 744), (1070, 726), (1160, 650), (1196, 556)]
def tail_width(i, n): t = i / (n - 1); return 168 * (1 - t) ** .8 * (1 + .25 * math.sin(t * 3.0)) + 30

def draw_tail(im):
    path = catmull(TAIL_PATH, 16); n = len(path)
    # pháp tuyến
    up, dn = [], []
    for i, (x, y) in enumerate(path):
        x2, y2 = path[min(n - 1, i + 1)]; x1, y1 = path[max(0, i - 1)]
        ang = math.atan2(y2 - y1, x2 - x1); nx, ny = -math.sin(ang), math.cos(ang); w = tail_width(i, n) / 2
        up.append((x - nx * w * 1.0, y - ny * w * 1.0)); dn.append((x + nx * w * 1.15, y + ny * w * 1.15))
    body = up + dn[::-1]
    m = mask_of(lambda d: d.polygon([pt(p) for p in body], fill=255))
    grad_fill(im, m, TAIL_D, TAIL_L, 430, 760)
    d = ImageDraw.Draw(im)
    # vảy: các cung xếp so le, cắt trong thân
    sc = canvas(); sd = ImageDraw.Draw(sc)
    for i in range(0, n, 3):
        x, y = path[i]; w = tail_width(i, n)
        x2, y2 = path[min(n - 1, i + 1)]; x1, y1 = path[max(0, i - 1)]; ang = math.atan2(y2 - y1, x2 - x1); nx, ny = -math.sin(ang), math.cos(ang)
        for k in range(-4, 5):
            off = k * w / 8 + (w / 16 if (i // 3) % 2 else 0); cx_, cy_ = x + nx * off, y + ny * off; r = max(10, w / 6)
            sd.arc([S(cx_ - r), S(cy_ - r), S(cx_ + r), S(cy_ + r)], math.degrees(ang) - 70, math.degrees(ang) + 70, fill=c(TAIL_X, 120), width=max(1, int(S(1.8))))
    sc.putalpha(ImageChops.multiply(sc.getchannel('A'), m)); im.alpha_composite(sc)
    # bóng/viền
    edge = m.filter(ImageFilter.MaxFilter(K * 2 + 1)); out = Image.new('RGBA', im.size, c((6, 24, 36))); out.putalpha(ImageChops.subtract(edge, m)); im.alpha_composite(out)
    d = ImageDraw.Draw(im)
    # mạch phát sáng xanh lục chạy dọc thân
    for off in (-.15, .1, .3):
        vein = []
        for i in range(2, n - 6):
            x, y = path[i]; x2, y2 = path[i + 1]; x1, y1 = path[i - 1]; ang = math.atan2(y2 - y1, x2 - x1); nx, ny = -math.sin(ang), math.cos(ang)
            vein.append((x + nx * tail_width(i, n) * off + 6 * math.sin(i * .5), y + ny * tail_width(i, n) * off))
        d.line([pt(p) for p in vein], fill=c(GREEN_D, 200), width=max(1, int(S(2.6))))
        d.line([pt(p) for p in vein], fill=c(GREEN, 150), width=max(1, int(S(1.2))))
    # sống xương dọc mép trên + gai ngà + chùm san hô
    for i in range(4, n - 8):
        x, y = up[i]; x2, y2 = path[min(n - 1, i + 1)]; x1, y1 = path[max(0, i - 1)]; ang = math.atan2(y2 - y1, x2 - x1)
        if i % 3 == 0:
            L = 46 * (1 - i / n) ** .5 + 18; thorn(d, (x, y), ang - math.pi / 2 - .35, L, 9 * (1 - i / n) + 3)
        if i % 9 == 4: coral_tuft(d, (x, y), ang - math.pi / 2 - .15, 54 * (1 - i / n * .6), 5)
    stroke(d, [up[i] for i in range(3, n - 7)], 9, 4, c(IVORY_D)); stroke(d, [(x, y - 1.5) for x, y in [up[i] for i in range(3, n - 7)]], 6, 2.6, c(IVORY))
    return path, up, dn

def draw_flukes(im):
    """đuôi: hai thuỳ hình lưỡi liềm toả ra từ cuống đuôi, hướng theo đường đuôi; có gân và viền xanh lục"""
    d = ImageDraw.Draw(im)
    E = (1196, 556); ang = math.radians(-78)           # hướng toả lên trên, hơi nghiêng trái
    ca, sa = math.cos(ang), math.sin(ang)
    def tr(u, v): return (E[0] + u * ca - v * sa, E[1] + u * sa + v * ca)   # u dọc hướng đuôi, v ngang
    lobes = [
        [(0, 0), (60, -30), (150, -90), (240, -120), (300, -110), (250, -60), (230, -10), (160, 20), (70, 14)],     # thuỳ trái (v âm)
        [(0, 0), (60, 30), (150, 96), (230, 126), (290, 116), (250, 60), (236, 8), (160, -18), (70, -10)],           # thuỳ phải
    ]
    for lb in lobes:
        pts_ = catmull([tr(u, v) for u, v in lb] + [tr(*lb[0])], 8)
        m = mask_of(lambda dd: dd.polygon([pt(p) for p in pts_], fill=255))
        grad_fill(im, m, (30, 190, 150), (28, 64, 128), 380, 580)
        d = ImageDraw.Draw(im)
        for k in range(16):
            t = k / 15; tip = pts_[int(len(pts_) * (.12 + .6 * t)) % len(pts_)]
            d.line([pt(E), pt(tip)], fill=c(TAIL_X, 120), width=max(1, int(S(1.4))))
        d.line([pt(p) for p in pts_], fill=c(GREEN, 230), width=max(1, int(S(2.6))))
        edge = m.filter(ImageFilter.MaxFilter(K * 2 + 1)); out = Image.new('RGBA', im.size, c((6, 24, 36))); out.putalpha(ImageChops.subtract(edge, m)); im.alpha_composite(out)
    d = ImageDraw.Draw(im)
    for t in np.linspace(.1, .9, 7):
        x, y = tr(300 * t, -110 * math.sin(t * 2) - 20); thorn(d, (x, y), ang - 1.2, 24, 4)

def draw_hip(im, path):
    d = ImageDraw.Draw(im)
    # giáp xương-san hô ở hông: lưới gai ngà + chùm đỏ
    for k in range(9):
        a = math.pi * (.15 + .09 * k); base = (470 + 22 * math.cos(a) * 3, 420 + 22 * math.sin(a) * 3)
        thorn(d, (500 + (k - 4) * 15, 440 + k * 6), math.pi / 2 + (k - 4) * .12, 80 - abs(k - 4) * 6, 8)
    coral_tuft(d, (520, 428), -math.pi / 2 - .2, 100, 9, 1.3)
    coral_tuft(d, (470, 440), math.pi * 1.1, 70, 5)
    for p in ((540, 440), (500, 470)): d.ellipse([S(p[0] - 9), S(p[1] - 9), S(p[0] + 9), S(p[1] + 9)], fill=c(IVORY_L), outline=c(IVORY_D))

def draw_trident(im, glow_on=True):
    d = ImageDraw.Draw(im)
    p0, p1 = (60, 170), (520, 540)
    # cán
    d.line([pt(p0), pt(p1)], fill=c((18, 20, 24)), width=int(S(15))); d.line([pt(p0), pt(p1)], fill=c((70, 60, 50)), width=int(S(10))); d.line([pt((p0[0] + 3, p0[1] - 2)), pt((p1[0] + 3, p1[1] - 2))], fill=c((150, 130, 100)), width=max(1, int(S(3))))
    L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]); ux, uy = (p1[0] - p0[0]) / L, (p1[1] - p0[1]) / L
    for i in range(1, 18):   # dây leo + gai dọc cán
        x, y = p0[0] + ux * L * i / 18, p0[1] + uy * L * i / 18
        thorn(d, (x, y), math.atan2(uy, ux) - math.pi / 2 + (.5 if i % 2 else -.5) + .3, 24, 4, IVORY, IVORY_D)
    # đầu đinh ba: ba mũi
    ang = math.atan2(-uy, -ux)   # hướng ra ngoài đầu
    tip = p0
    # mũi giữa lục sáng
    mid_end = (tip[0] + math.cos(ang) * 130, tip[1] + math.sin(ang) * 130)
    nx, ny = -math.sin(ang), math.cos(ang)
    poly(d, [(tip[0] + nx * 12, tip[1] + ny * 12), mid_end, (tip[0] - nx * 12, tip[1] - ny * 12), (tip[0] - ux * 30, tip[1] - uy * 30)], c(GREEN_D))
    poly(d, [(tip[0] + nx * 6, tip[1] + ny * 6), mid_end, (tip[0] - nx * 8, tip[1] - ny * 8), (tip[0] - ux * 20, tip[1] - uy * 20)], c(GREEN))
    # hai mũi bên cong, màu ngà có ngạnh
    for sg in (-1, 1):
        base = (tip[0] - ux * 28 + sg * nx * 22, tip[1] - uy * 28 + sg * ny * 22)
        pts_ = catmull([base, (base[0] + sg * nx * 42 + math.cos(ang) * 30, base[1] + sg * ny * 42 + math.sin(ang) * 30), (base[0] + sg * nx * 56 + math.cos(ang) * 120, base[1] + sg * ny * 56 + math.sin(ang) * 120)], 10)
        stroke(d, pts_, 16, 3, c(IVORY_D)); stroke(d, pts_, 11, 1.6, c(IVORY))
        ex, ey = pts_[-1]; thorn(d, (pts_[len(pts_) // 2]), ang + sg * 1.2, 26, 4)
    if glow_on: glow(im, (tip[0] + math.cos(ang) * 45, tip[1] + math.sin(ang) * 45), 120, GREEN, .8)
    d = ImageDraw.Draw(im)
    # hạt xanh lục dọc cán (như ảnh)
    for i in (4, 8, 12, 15):
        x, y = p0[0] + ux * L * i / 18, p0[1] + uy * L * i / 18; glow(im, (x, y), 22, GREEN, .5); d = ImageDraw.Draw(im)
        d.ellipse([S(x - 5), S(y - 5), S(x + 5), S(y + 5)], fill=c(GREEN))

def draw_torso(im):
    d = ImageDraw.Draw(im)
    # thân: eo thon từ vai (440,250) xuống hông (480,440)
    torso = [(386, 250), (448, 230), (512, 258), (534, 320), (520, 392), (494, 446), (428, 446), (410, 384), (390, 320)]
    m = mask_of(lambda dd: dd.polygon([pt(p) for p in catmull(torso + [torso[0]], 6)], fill=255))
    grad_fill(im, m, SKIN_L, SKIN_D, 240, 440)
    # bóng sườn / cơ
    d = ImageDraw.Draw(im)
    for yy in (330, 360, 390): d.arc([S(420), S(yy - 14), S(500), S(yy + 14)], 20, 160, fill=c(SKIN_D, 160), width=max(1, int(S(2))))
    # ngực: giáp ngà + ngọc
    poly(d, [(404, 296), (452, 280), (492, 300), (484, 326), (440, 338), (410, 322)], c(IVORY_D)); poly(d, [(410, 296), (450, 284), (486, 302), (480, 320), (440, 330), (414, 316)], c(IVORY))
    d.ellipse([S(436), S(298), S(462), S(324)], fill=c((120, 200, 190))); d.ellipse([S(441), S(303), S(457), S(319)], fill=c((220, 255, 245)))
    glow(im, (449, 311), 40, (150, 255, 235), .6); d = ImageDraw.Draw(im)
    # vai san hô
    for (b, a, L, n) in (((408, 252), math.pi * 1.1, 80, 7), ((462, 236), -math.pi / 2 - .5, 80, 7), ((492, 262), -.4, 64, 5)):
        coral_tuft(d, b, a, L, n)
    for k in range(6): thorn(d, (404 + k * 15, 244 - abs(k - 2.5) * 2), -math.pi / 2 - (k - 2.5) * .22, 40, 5)
    # vệt xanh lục dưới da
    d.line([pt((470, 280)), pt((480, 330)), pt((470, 380))], fill=c(GREEN_D, 150), width=max(1, int(S(2))))
    return m

def draw_arms(im):
    d = ImageDraw.Draw(im)
    # cánh tay sau: vươn ra phải, bàn tay mở
    back = catmull([(482, 266), (560, 290), (650, 316), (722, 340), (760, 352)], 10)
    stroke(d, back, 44, 18, c(SKIN_X)); stroke(d, back, 38, 14, c(SKIN_D)); stroke(d, [(x, y - 4) for x, y in back], 22, 7, c(SKIN))
    hx, hy = 760, 352
    for k in range(5):
        a = -.55 + k * .3; fp = catmull([(hx, hy), (hx + 16 * math.cos(a), hy + 16 * math.sin(a)), (hx + 42 * math.cos(a), hy + 42 * math.sin(a) + 4)], 6)
        stroke(d, fp, 9, 3, c(SKIN)); thorn(d, fp[-1], a, 14, 2.4)
    # vòng ngà ở cổ tay + gai
    for t in (.5, .78): x, y = back[int(len(back) * t)]; thorn(d, (x, y - 8), -math.pi / 2, 22, 5); thorn(d, (x, y + 8), math.pi / 2, 14, 4)
    # cánh tay trước: cầm đinh ba
    front = catmull([(420, 276), (390, 330), (366, 386), (348, 418)], 10)
    stroke(d, front, 40, 18, c(SKIN_X)); stroke(d, front, 34, 14, c(SKIN_D)); stroke(d, [(x - 3, y) for x, y in front], 18, 7, c(SKIN))
    coral_tuft(d, (396, 316), math.pi * .9, 44, 4)
    hx, hy = 344, 420
    for k in range(4): fp = catmull([(hx, hy), (hx - 10 + k * 7, hy + 10), (hx - 6 + k * 9, hy + 22)], 5); stroke(d, fp, 8, 3, c(SKIN_D))

def draw_head(im, crown=False):
    d = ImageDraw.Draw(im)
    # cổ
    poly(d, [(420, 214), (456, 206), (470, 250), (430, 262)], c(SKIN_D)); poly(d, [(420, 214), (448, 208), (458, 246), (430, 252)], c(SKIN))
    # đầu nghiêng nhìn sang trái
    face = [(436, 126), (452, 110), (476, 112), (494, 132), (496, 166), (480, 200), (462, 214), (440, 206), (428, 190), (420, 176), (410, 174), (414, 160), (404, 152), (414, 142), (426, 138)]
    m = mask_of(lambda dd: dd.polygon([pt(p) for p in catmull(face + [face[0]], 5)], fill=255))
    grad_fill(im, m, SKIN_L, SKIN, 108, 214)
    d = ImageDraw.Draw(im)
    # mắt xanh lục sáng, lông mày nhọn, môi
    d.polygon([pt((424, 152)), pt((440, 146)), pt((446, 154)), pt((432, 158))], fill=c((10, 20, 24)))
    d.polygon([pt((428, 153)), pt((440, 149)), pt((443, 154)), pt((433, 157))], fill=c(GREEN)); d.ellipse([S(432), S(150), S(438), S(156)], fill=c((230, 255, 220)))
    glow(im, (434, 153), 26, GREEN, .7); d = ImageDraw.Draw(im)
    d.line([pt((418, 143)), pt((436, 138)), pt((450, 142))], fill=c(SKIN_X), width=max(1, int(S(2.4))))
    d.line([pt((414, 183)), pt((424, 186)), pt((434, 182))], fill=c((120, 60, 90)), width=max(1, int(S(2.6))))
    d.line([pt((408, 162)), pt((414, 170))], fill=c(SKIN_D), width=max(1, int(S(1.8))))       # sống mũi
    # vệt xanh lục trên má
    d.line([pt((446, 164)), pt((456, 180)), pt((452, 196))], fill=c(GREEN_D, 170), width=max(1, int(S(1.8))))
    # vây tai nhọn + hoa tai ngọc lục
    poly(d, [(484, 138), (520, 112), (494, 158)], c(SKIN_D)); poly(d, [(486, 140), (514, 120), (494, 156)], c(SKIN))
    d.ellipse([S(487), S(158), S(497), S(170)], fill=c(GREEN_D)); d.ellipse([S(489), S(160), S(495), S(167)], fill=c(GREEN)); glow(im, (492, 164), 22, GREEN, .7)
    return m

def draw_hair(im, crown=False):
    """tóc bạc dài bay về phía sau (bên phải), nhiều lọn sóng"""
    d = ImageDraw.Draw(im)
    roots = [(470, 114), (486, 124), (498, 140), (492, 162), (474, 118), (458, 112)]
    for i in range(9):    # dải tóc dày (khối)
        r = roots[i % len(roots)]; t = i / 8
        path = catmull([r, (r[0] + 100, r[1] + 10 + t * 40), (r[0] + 230, r[1] + 20 + t * 150 + 30 * math.sin(i * 1.7)), (r[0] + 360, r[1] + 70 + t * 230 + 40 * math.sin(i)), (r[0] + 440, r[1] + 120 + t * 260)], 10)
        stroke(d, path, 38, 2, c(lerp(HAIR_D, HAIR, .5), 120))
    strands = 52
    for i in range(strands):
        t = i / (strands - 1)
        r = roots[i % len(roots)]
        length = rng.uniform(330, 470) * (0.65 + .5 * abs(math.sin(t * 6)))
        yoff = (t - .45) * 340
        pts_ = [r]
        for k in range(1, 7):
            u = k / 6
            x = r[0] + 50 + u * length * math.cos(.14 + .18 * math.sin(t * 5)) + 30 * math.sin(u * 5 + t * 9)
            y = r[1] + 10 + yoff * u ** 1.1 + 34 * math.sin(u * 6 + t * 7) + 60 * u ** 2
            pts_.append((x, y))
        path = catmull(pts_, 8)
        tone = lerp(HAIR_D, HAIR_L, rng.random() ** .7)
        stroke(d, path, 9 + rng.uniform(0, 6), 1.2, c(tone, int(150 + rng.random() * 90)))
    # lọn sáng
    for i in range(10):
        r = roots[i % len(roots)]; path = catmull([r, (r[0] + 90, r[1] + 10 + i * 6), (r[0] + 210, r[1] + 20 + i * 18 + 24 * math.sin(i)), (r[0] + 330, r[1] + 70 + i * 22)], 8)
        d.line([pt(p) for p in path], fill=c(HAIR_L, 190), width=max(1, int(S(2.2))))

def draw_crown(im):
    d = ImageDraw.Draw(im)
    base = [(430, 130), (448, 108), (470, 106), (490, 122)]
    for k in range(9):
        t = k / 8; x = 430 + 60 * t; y = 130 - 22 * math.sin(t * math.pi)
        coral_tuft(d, (x, y), -math.pi / 2 + (t - .5) * .8 - .2, 90 * (.7 + .5 * math.sin(t * math.pi)), 3, .8)
        thorn(d, (x, y), -math.pi / 2 + (t - .5) * 1.0, 70 * (.7 + .5 * math.sin(t * math.pi)), 6)

def build(crown=False):
    im = canvas()
    # thứ tự: tóc sau -> đuôi -> thân/tay -> đinh ba -> đầu -> tóc trước
    draw_hair(im)
    path, up, dn = draw_tail(im)
    draw_flukes(im)
    draw_hip(im, path)
    draw_torso(im)
    draw_arms(im)
    draw_trident(im)
    draw_head(im)
    if crown: draw_crown(im)
    # viền ngoài mảnh cho dễ đọc trên nền
    a = im.getchannel('A'); edge = a.filter(ImageFilter.MaxFilter(K + 1)); out = Image.new('RGBA', im.size, c((6, 14, 22), 230)); out.putalpha(ImageChops.subtract(edge, a).point(lambda v: min(255, v * 2)))
    out.alpha_composite(im)
    return out.resize((W, H), Image.LANCZOS)

if __name__ == '__main__':
    import sys
    build().save(sys.argv[1])
