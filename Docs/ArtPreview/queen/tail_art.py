"""Đuôi cá liền một dải (vẽ trong không gian dải: u dọc đuôi, v ngang), theo mẹo vẽ đuôi người cá:
chuyển màu da->đuôi, gradient theo chiều sâu, vảy xếp đúng chiều (hàng gần hông đè lên hàng gần vây), vây có gân toả ra.
Màu và trang trí lấy từ ảnh gốc: vảy lục-ngọc-xanh, sống xương ngà có gai dọc mép lưng, san hô đỏ, vây lục-lam trong suốt có gân."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SS = 2
def c(col, a=255): return tuple(int(max(0, min(255, v))) for v in col) + (a,)
def lerp(a, b, t): t = max(0.0, min(1.0, t)); return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
TEAL_L = (70, 200, 160); TEAL = (28, 150, 140); GREEN = (70, 190, 120); BLUE_D = (18, 60, 118); VIOLET = (84, 72, 160); DEEP = (8, 34, 62)
IVORY = (232, 220, 194); IVORY_D = (132, 116, 104); IVORY_L = (255, 250, 232); CORAL = (178, 36, 46); CORAL_L = (238, 88, 84); CORAL_D = (98, 18, 34)

V_HALF = 215
def body_hw(u, u0):
    s = np.clip(u / u0, 0, 1)
    return 66 * (1 - s) ** .95 * (1 + .34 * np.sin(s * math.pi * .9)) + 16

def build(L=760, seed=3):
    rng = np.random.default_rng(seed)
    Lw, Hh = int(L * SS), int(2 * V_HALF * SS); u0 = L * .70
    img = Image.new('RGBA', (Lw, Hh), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    X = lambda u: u * SS; Y = lambda v: (v + V_HALF) * SS
    # ---------------------------------------------------------------- vây (vẽ trước, nằm sau thân)
    root = (u0 - 48, 0.0); n_rib = 9
    tips = []
    for k in range(n_rib):
        sg = -1 + 2 * k / (n_rib - 1); a_ = abs(sg)
        tips.append((root[0] + 168 + 52 * a_ ** 1.3, 172 * np.sign(sg) * a_ ** .9))             # vây lưỡi liềm: hai thuỳ ngoài dài hơn giữa
    poly = [(root[0], -22)]
    for i, tp in enumerate(tips):
        if i > 0:
            pm = tips[i - 1]
            for t in np.linspace(0, 1, 9)[1:-1]:                                                       # mép hậu khuyết cong vào giữa hai gân
                x = pm[0] + (tp[0] - pm[0]) * t - 9 * math.sin(math.pi * t) * (1 if abs(t - .5) < 9 else 1) + 0; y = pm[1] + (tp[1] - pm[1]) * t
                poly.append((x, y))
        poly.append(tp)
    poly.append((root[0], 22))
    # tô gradient cho vây: theo bán kính từ gốc vây
    fm = Image.new('L', (Lw, Hh), 0); ImageDraw.Draw(fm).polygon([(X(a), Y(b)) for a, b in poly], fill=255)
    fm = fm.filter(ImageFilter.GaussianBlur(SS * .8)).point(lambda v: 255 if v > 128 else 0)
    Yg, Xg = np.mgrid[0:Hh, 0:Lw].astype(np.float32); uu = Xg / SS; vv = Yg / SS - V_HALF
    rad = np.hypot(uu - root[0], vv) / 260.0; ang = np.arctan2(vv, uu - root[0])
    cA = np.array(TEAL_L, np.float32); cB = np.array((40, 120, 190), np.float32); cC = np.array(VIOLET, np.float32); cG = np.array(GREEN, np.float32)
    t1 = np.clip(rad * 1.1, 0, 1)[..., None]; fin_col = cG * (1 - t1) + cB * t1
    t2 = np.clip((rad - .75) * 3, 0, 1)[..., None]; fin_col = fin_col * (1 - t2 * .55) + cC * (t2 * .55)
    rib_mod = (.5 + .5 * np.cos(ang * (n_rib - 1) * 1.55))[..., None]                    # xen kẽ gân sáng-tối
    fin_col = fin_col * (.78 + .30 * rib_mod)
    glow = np.clip(1 - np.abs(np.sin(ang * (n_rib - 1) * .78)) * 1.4, 0, 1)[..., None] * 38; fin_col = fin_col + glow * np.array([.4, 1, .8], np.float32)
    fin_rgba = np.dstack([np.clip(fin_col, 0, 255), np.asarray(fm).astype(np.float32) * (0.88 - .16 * np.clip(rad - .5, 0, 1))])
    img.alpha_composite(Image.fromarray(fin_rgba.astype(np.uint8), 'RGBA'))
    d = ImageDraw.Draw(img)
    for k, tp in enumerate(tips):                                                    # gân vây
        pts = [(X(root[0]), Y(0))] + [(X(root[0] + (tp[0] - root[0]) * t + 7 * math.sin(math.pi * t)), Y(tp[1] * t ** 1.1)) for t in np.linspace(.08, 1, 14)]
        d.line(pts, fill=c((28, 96, 120), 200), width=int(2.2 * SS)); d.line(pts, fill=c((170, 245, 215), 150), width=int(1.0 * SS))
        if k % 2 == 0: d.line(pts[8:], fill=c(IVORY, 190), width=int(1.4 * SS))
    for i in range(len(tips) - 1):                                                   # gân phụ giữa các gân chính
        a, b = tips[i], tips[i + 1]; m = ((a[0] + b[0]) / 2 - 20, (a[1] + b[1]) / 2)
        pts = [(X(root[0] + 40 + (m[0] - root[0] - 40) * t), Y(m[1] * t ** 1.1)) for t in np.linspace(.2, 1, 10)]
        d.line(pts, fill=c((150, 235, 205), 90), width=int(1.0 * SS))
    # mép hậu cong sáng
    d.line([(X(a), Y(b)) for a, b in poly[1:-1]], fill=c((190, 250, 220), 190), width=int(2.0 * SS), joint='curve')
    # ---------------------------------------------------------------- thân: nền gradient rồi vảy
    hw = lambda u: body_hw(u, u0)
    bm = Image.new('L', (Lw, Hh), 0); bd = ImageDraw.Draw(bm)
    us = np.linspace(0, u0 - 14, 220)
    bd.polygon([(X(u), Y(-hw(u))) for u in us] + [(X(u), Y(hw(u))) for u in us[::-1]], fill=255)
    bm = bm.filter(ImageFilter.GaussianBlur(SS * .6)).point(lambda v: 255 if v > 128 else 0)
    hwu = hw(uu); tv = np.clip(vv / np.maximum(hwu, 1), -1.2, 1.2); tu = np.clip(uu / u0, 0, 1)
    belly = np.exp(-((tv - .35) ** 2) / .28)[..., None]               # vùng sáng bên bụng
    base = np.array(DEEP, np.float32) * 0 + np.array(TEAL, np.float32)
    col = (np.array(TEAL_L, np.float32) * np.clip(1 - np.abs(tv) ** 1.6, 0, 1)[..., None] + np.array(BLUE_D, np.float32) * np.clip(np.abs(tv) ** 1.6, 0, 1)[..., None])
    col = col * (1 - tu[..., None] * .5) + np.array(VIOLET, np.float32) * (tu[..., None] * .5)              # chuyển sang tím-lam về phía vây
    col = col + belly * np.array([26, 40, 30], np.float32)
    body_rgba = np.dstack([np.clip(col, 0, 255), np.asarray(bm).astype(np.float32)])
    img.alpha_composite(Image.fromarray(body_rgba.astype(np.uint8), 'RGBA'))
    # vảy: vẽ từ phía vây về phía hông để hàng gần hông đè lên (xếp vảy đúng)
    sc = Image.new('RGBA', (Lw, Hh), (0, 0, 0, 0)); sd = ImageDraw.Draw(sc)
    rows = []; u = u0 + 20
    while u > 6:
        w_here = hw(u); sw = max(9.0, min(24.0, w_here * .30)); rows.append((u, sw)); u -= sw * .52
    for ri, (u, sw) in enumerate(rows):
        h_ = hw(u); n = max(2, int(2 * h_ / sw)); sh_ = sw * 1.10
        off = (sw / 2) if ri % 2 else 0
        for j in range(-n // 2 - 1, n // 2 + 2):
            v = j * sw + off - (n % 2) * 0
            if abs(v) > h_ - sw * .15: continue
            t_v = v / h_; t_u = u / u0
            cc = lerp(TEAL_L, BLUE_D, abs(t_v) ** 1.5); cc = lerp(cc, VIOLET, t_u * .55)
            cc = tuple(x + rng.normal(0, 7) + (12 if -.1 < t_v < .6 else 0) * (1 - t_u) for x in cc)
            box = [X(u - sh_ * .5), Y(v - sw * .5), X(u + sh_ * .5), Y(v + sw * .5)]
            sd.ellipse(box, fill=c(cc, 255))
            edge = c(lerp(cc, DEEP, .55), 230); sd.arc(box, -80, 80, fill=edge, width=int(1.7 * SS))            # viền tối phía đuôi
            hl = [X(u - sh_ * .30), Y(v - sw * .30), X(u + sh_ * .10), Y(v + sw * .06)]
            sd.arc(hl, 200, 330, fill=c(lerp(cc, (255, 255, 235), .65), 200), width=int(1.3 * SS))             # ánh sáng cạnh trên
            if rng.random() < .09: sd.ellipse([X(u - 1.2), Y(v - 1.2), X(u + 1.2), Y(v + 1.2)], fill=c((255, 255, 240), 230))   # lấp lánh
    sc.putalpha(Image.fromarray((np.minimum(np.asarray(sc.getchannel('A')), np.asarray(bm))).astype(np.uint8)))
    img.alpha_composite(sc)
    # bóng mép ngoài (độ sâu) + viền tối
    edge = bm.filter(ImageFilter.GaussianBlur(SS * 9)); ea = np.asarray(edge).astype(np.float32) / 255
    shade = Image.fromarray(((1 - np.clip(ea * 1.6, 0, 1)) * np.asarray(bm) * .55).astype(np.uint8), 'L')
    endfade = (np.clip((u0 - 8 - uu) / 40.0, 0, 1)).astype(np.float32)          # không viền/ bóng ở đầu thân nối vây
    shade = Image.fromarray((np.asarray(shade).astype(np.float32) * endfade).astype(np.uint8), 'L')
    dark = Image.new('RGBA', (Lw, Hh), c(DEEP)); dark.putalpha(shade); img.alpha_composite(dark)
    d = ImageDraw.Draw(img)
    ol = bm.filter(ImageFilter.MaxFilter(SS * 2 + 1)); out = Image.new('RGBA', (Lw, Hh), c((6, 24, 36))); out.putalpha(Image.fromarray((np.clip(np.asarray(ol).astype(int) - np.asarray(bm).astype(int), 0, 255) * (uu < u0 - 18)).astype(np.uint8)))
    img.alpha_composite(out)
    d = ImageDraw.Draw(img)
    # ---------------------------------------------------------------- sống xương + gai ngà dọc mép lưng (v âm) + san hô đỏ
    def spine_pt(u): return (u, -hw(u) - 3)
    pts = [(X(u), Y(spine_pt(u)[1])) for u in np.linspace(14, u0 + 10, 90)]
    d.line(pts, fill=c(IVORY_D), width=int(9 * SS), joint='curve'); d.line(pts, fill=c(IVORY), width=int(5.5 * SS), joint='curve'); d.line([(a, b - SS) for a, b in pts], fill=c(IVORY_L, 200), width=int(1.6 * SS), joint='curve')
    k = 0
    for u in np.arange(26, u0, 22):
        t = u / u0; ln = 52 * (1 - t) ** .8 + 12; ang = -math.pi / 2 + .55 + .25 * t          # gai chĩa ra ngoài và nghiêng về phía đuôi
        bx, by = spine_pt(u); ex, ey = bx + ln * math.cos(ang) * -1 * -1, by + ln * math.sin(ang)
        ex = bx + ln * math.cos(ang); ey = by + ln * math.sin(ang)
        nx, ny = -math.sin(ang), math.cos(ang); w_ = 5.2 * (1 - t * .5)
        d.polygon([(X(bx + nx * w_), Y(by + ny * w_)), (X(ex), Y(ey)), (X(bx - nx * w_), Y(by - ny * w_))], fill=c(IVORY_D))
        d.polygon([(X(bx + nx * w_ * .2), Y(by + ny * w_ * .2)), (X(ex), Y(ey)), (X(bx - nx * w_), Y(by - ny * w_))], fill=c(IVORY))
        if k % 4 == 1:                                                                         # chùm san hô đỏ
            for q in range(5):
                a2 = ang - .5 + q * .28 + rng.normal(0, .06); L2 = ln * rng.uniform(.8, 1.3); ex2, ey2 = bx + L2 * math.cos(a2), by + L2 * math.sin(a2)
                pts2 = [(X(bx), Y(by)), (X((bx + ex2) / 2 + rng.normal(0, 3)), Y((by + ey2) / 2)), (X(ex2), Y(ey2))]
                d.line(pts2, fill=c(CORAL_D), width=int(5 * SS)); d.line(pts2, fill=c(CORAL), width=int(3.2 * SS)); d.line(pts2[:2], fill=c(CORAL_L), width=int(1.2 * SS))
        k += 1
    # vòng xương ngang ở phần hông (như ảnh gốc): vài cung ngà từ sống lưng chạy vào giữa
    for r_ in range(5):
        u = 40 + r_ * 40; arc_pts = []
        for t in np.linspace(0, 1, 18):
            vv_ = -hw(u + t * 30) + (hw(u) * 1.4) * t ** .8; arc_pts.append((X(u + t * 42 + 8 * math.sin(t * 3)), Y(vv_)))
        d.line(arc_pts, fill=c(IVORY_D, 235), width=int(5.5 * SS)); d.line(arc_pts, fill=c(IVORY, 235), width=int(3.4 * SS))
    return img

if __name__ == '__main__':
    import sys
    build().save(sys.argv[1])
