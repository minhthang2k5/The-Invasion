"""Hai máy trong trạm (UI-BASE-01 / MEC-08): máy súng (gun_bench) và máy giáp (armor_bench).
Ảnh gốc do nhóm tạo bằng Gemini (ref/gun_bench_src.jpg, ref/armor_bench_src.webp, nền hồng). Script xóa súng / giáp trong
buồng kính, tách nền, thu về rộng 640 px và vẽ lớp sáng *_holo khớp từng máy (UpgradeBench làm nhấp nháy).
Chạy: python Docs/ArtPreview/gen_upgrade_machines.py  (cần opencv-python, numpy)"""
import os
import cv2, numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REF = os.path.join(HERE, 'ref')
OUT = os.path.join(HERE, '..', '..', 'Assets', '_Project', 'Art', 'Environment', 'StationInterior')
WIDTH = 640

def load(name):
    return cv2.imdecode(np.fromfile(os.path.join(REF, name), np.uint8), cv2.IMREAD_COLOR)

def save(name, img):
    cv2.imencode('.png', img)[1].tofile(os.path.join(OUT, name + '.png'))
    print(name, img.shape)

def poly(shape, pts, off=(0, 0), k=1.0):
    m = np.zeros(shape[:2], np.uint8)
    cv2.fillPoly(m, [np.round(np.array(pts, float) * k + off).astype(np.int32)], 255)
    return m

def blend(img, new, m, soft=2.0):
    a = cv2.GaussianBlur(m, (0, 0), soft).astype(np.float32)[..., None] / 255
    a = np.maximum(a, (m > 0)[..., None] * 0.98)
    return img * (1 - a) + new * a

def smooth_fill(img, m):
    """Nội suy mượt (Laplace) từ mép vùng xóa vào trong, giải từ thô tới mịn."""
    def solve(im, mk):
        h, w = mk.shape
        if min(h, w) > 12:
            keep = (~mk).astype(np.float32)
            sz = ((w + 1) // 2, (h + 1) // 2)
            ws = cv2.resize(keep, sz, interpolation=cv2.INTER_AREA)
            s = cv2.resize(im * keep[..., None], sz, interpolation=cv2.INTER_AREA) / np.maximum(ws, 1e-4)[..., None]
            up = cv2.resize(solve(s, ws < 1e-3), (w, h), interpolation=cv2.INTER_LINEAR)
            im = np.where(mk[..., None], up, im)
        ker = np.array([[0, .25, 0], [.25, 0, .25], [0, .25, 0]], np.float32)
        for _ in range(60):
            im = np.where(mk[..., None], cv2.filter2D(im, -1, ker, borderType=cv2.BORDER_REPLICATE), im)
        return im
    return solve(img.astype(np.float32), m > 0)

def cutout(img):
    """Nền hồng -> trong suốt, khử viền hồng, chỉ giữ khối máy (bỏ dấu ở góc)."""
    f = img.astype(np.float32); b, g, r = f[..., 0], f[..., 1], f[..., 2]
    pink = np.clip((np.minimum(r, b) - g) / 255, 0, 1)
    a = np.clip((0.80 - pink) / 0.55, 0, 1)
    n, lab, st, _ = cv2.connectedComponentsWithStats((a > 0.3).astype(np.uint8))
    big = 1 + np.argmax(st[1:, 4])
    a *= cv2.dilate((lab == big).astype(np.uint8), np.ones((5, 5)))
    edge = cv2.dilate((a < 0.5).astype(np.uint8), np.ones((7, 7))) > 0   # chỉ khử hồng sát mép nền
    ex = np.maximum(np.minimum(r, b) - g - np.where(edge, 0, 14), 0)
    out = np.dstack([b - ex, g, r - ex, a * 255])
    ys, xs = np.where(a > 0.05)
    box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
    return np.clip(out, 0, 255).astype(np.uint8)[box[1]:box[3], box[0]:box[2]], box

def gun():
    img = load('gun_bench_src.jpg').astype(np.float32)
    P = lambda pts: poly(img.shape, pts, (240, 430), 1 / 3)
    m = P([(664, 366), (730, 372), (830, 420), (915, 458), (1130, 474), (1240, 500), (1345, 512), (1345, 545), (1330, 560),
           (1298, 650), (1240, 692), (1130, 690), (1040, 640), (985, 660), (935, 710), (940, 765), (880, 785), (830, 765),
           (715, 798), (678, 790), (690, 765), (800, 710), (800, 650), (745, 640), (735, 690), (700, 720), (650, 742),
           (598, 715), (580, 635), (470, 632), (400, 700), (352, 680), (372, 590), (318, 445), (345, 440), (470, 545),
           (490, 500), (540, 510), (640, 480), (750, 468), (735, 420)])
    m = cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
    m[P([(560, 250), (662, 250), (662, 400), (560, 400)]) > 0] = 0         # giữ tia hàn
    metal = P([(1240, 380), (1330, 380), (1330, 480), (1370, 490), (1370, 640), (1330, 650), (1325, 672), (1240, 672), (1240, 745),
               (1440, 745), (1440, 380)])
    m[(metal > 0) & (P([(1352, 380), (1440, 380), (1440, 745), (1352, 745)]) > 0)] = 0
    for q in ([(1283, 642), (1440, 642), (1440, 745), (1283, 745)], [(1243, 674), (1440, 674), (1440, 745), (1243, 745)],
              [(1240, 380), (1440, 380), (1440, 492), (1300, 492), (1300, 460), (1240, 460)], [(205, 380), (400, 380), (400, 438), (205, 438)],
              [(205, 696), (400, 696), (400, 745), (205, 745)]):
        m[P(q) > 0] = 0                                                   # giữ nguyên ngàm kẹp
    # chỉ lấy màu từ kính cam, không lấy từ càng kẹp / viền đen
    b, g, r = img[..., 0], img[..., 1], img[..., 2]
    glass = ((r > 125) & (r - b > 70) & (g < r * .72)).astype(np.uint8)
    glass = cv2.erode(glass, np.ones((3, 3)))
    unknown = m.copy(); unknown[glass == 0] = 255
    unknown[P([(195, 378), (440, 378), (440, 752), (195, 752)]) > 0] = 255
    unknown[P([(1225, 378), (1445, 378), (1445, 752), (1225, 752)]) > 0] = 255
    fill = smooth_fill(img, unknown)
    out = blend(img, fill, m, 1.2)
    # Càng kẹp trái bị đuôi che: lấy đối xứng từ càng phải (đã xóa mõm cá).
    cx = 240 + 824 / 3
    M = np.float32([[-1, 0, 2 * cx], [0, 1, 0]])
    flip = cv2.warpAffine(out, M, (img.shape[1], img.shape[0]), flags=cv2.INTER_CUBIC)
    clamp = P([(285, 440), (372, 440), (372, 694), (285, 694)])
    out = blend(out, flip, clamp, 1.0)
    return out

def armor():
    full = load('armor_bench_src.webp').astype(np.float32)
    X, Y = 620, 560
    img = full[Y:Y + 1140, X:X + 760].copy()
    H, W = img.shape[:2]
    m = poly(img.shape, [(250, 112), (330, 118), (395, 168), (432, 206), (465, 230), (514, 312), (514, 332), (478, 345), (536, 385),
        (541, 465), (532, 480), (534, 512), (572, 610), (575, 650), (570, 690), (545, 714), (505, 705), (505, 745), (504, 800),
        (500, 905), (546, 965), (546, 992), (480, 996), (398, 982), (398, 925), (405, 900), (412, 870), (390, 830), (398, 790),
        (412, 745), (398, 690), (392, 680), (385, 690), (370, 760), (367, 800), (367, 850), (342, 920), (342, 990), (325, 1009),
        (255, 1009), (241, 985), (256, 920), (262, 860), (256, 830), (273, 785), (283, 760), (283, 690), (270, 718), (215, 708),
        (200, 640), (186, 560), (186, 520), (213, 505), (216, 465), (206, 460), (206, 400), (220, 365), (262, 328), (300, 320),
        (296, 270), (308, 240), (308, 200), (278, 150)])
    m = cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (19, 19))) > 0
    m[:, :197] &= np.arange(H)[:, None] > 500                            # giữ tấm giáp vai ở tay robot
    # hai vòng quét: bỏ ra khi lấy mẫu, vẽ lại sau
    rings = [((382.5, 538), (276, 43)), ((381, 802.5), (275, 47))]
    ringm = np.zeros((H, W), np.uint8)
    for c, r in rings:
        cv2.ellipse(ringm, (int(c[0]), int(c[1])), (int(r[0]), int(r[1])), 0, 0, 360, 255, 28)
    ringm = ringm > 0
    laser = np.zeros((H, W), bool); laser[375:440, 525:640] = True
    hole = m | ringm | laser
    hole[660:858, 375:415] = True                                        # khe giữa hai chân: bỏ, để nền liền mạch
    work = img.copy()
    # vòng quét ngoài hai cột: xóa theo chiều dọc
    for x in list(range(90, 180)) + list(range(580, 676)):
        bad = np.where(ringm[:, x])[0]; good = np.where(~ringm[:, x])[0]
        for c in range(3): work[bad, x, c] = np.interp(bad, good, img[good, x, c])
    # cột tường hai bên (sọc dọc): nội suy theo chiều dọc
    for x in list(range(180, 216)) + list(range(549, 580)):
        rows = np.arange(270, 835); bad = hole[rows, x]
        good = rows[~bad]
        col = cv2.blur(work[:, x:x + 1], (1, 9))[:, 0]
        for c in range(3):
            work[rows[bad], x, c] = np.interp(rows[bad], good, col[good, c])
        hole[rows, x] = False
    # tường sau: vành thép cong, nên nắn cong thành thẳng rồi nội suy ngang
    u2 = ((np.arange(W) - 382) / 170.0) ** 2
    s = lambda y: 8 + (y - 230) * (-13 / 640.0)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    flat = cv2.remap(work, xx, (yy - s(yy) * u2).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    fh = cv2.remap(hole.astype(np.float32), xx, (yy - s(yy) * u2).astype(np.float32), cv2.INTER_LINEAR) > 0.01
    fh = cv2.dilate(fh.astype(np.uint8), np.ones((3, 3))) > 0
    w = (~fh).astype(np.float32)
    avg = cv2.blur(flat * w[..., None], (13, 1)) / np.maximum(cv2.blur(w, (13, 1)), 1e-4)[..., None]
    empty = [y for y in range(90, 965) if (~fh[y, 212:553]).sum() < 2]
    for y in range(90, 965):
        g = np.where(~fh[y, 212:553])[0] + 212
        if len(g) < 2: continue
        b = np.where(fh[y, 212:553])[0] + 212
        for c in range(3):
            flat[y, b, c] = np.interp(b, g, avg[y, g, c])
    if empty:
        ok = np.array([y for y in range(90, 965) if y not in empty])
        for x in range(212, 553):
            for c in range(3): flat[empty, x, c] = np.interp(empty, ok, flat[ok, x, c])
    # khoảng tường trơn giữa hai vành: làm mượt theo chiều dọc
    for a, b_, sg in ((100, 200, 6), (268, 836, 16)):
        seg = cv2.GaussianBlur(flat[a:b_], (0, 0), sigmaX=1.5, sigmaY=sg)
        w_ = np.clip(np.minimum(np.arange(b_ - a), np.arange(b_ - a)[::-1]) / 14.0, 0, 1)[:, None, None]
        flat[a:b_, 212:553] = (flat[a:b_] * (1 - w_) + seg * w_)[:, 212:553]
    y0 = yy + s(yy) * u2
    wall = cv2.remap(flat, xx, y0.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    sm = cv2.bilateralFilter(cv2.blur(wall, (1, 3)).astype(np.float32), 9, 14, 7)
    m2 = m | ringm; m2[:, 212:553] |= hole[:, 212:553] & ~laser[:, 212:553]
    m2 &= poly(img.shape, [(86, 170), (170, 70), (600, 70), (682, 170), (682, 1020), (86, 1020)]) > 0
    new = np.where(m2[..., None], sm, img)
    side = np.ones((H, W), bool); side[:, 180:580] = False
    new = np.where((m2 & side)[..., None], work, new)
    sel = np.zeros((H, W), bool); sel[:, 180:216] = True; sel[:, 549:580] = True
    new = np.where((m2 & sel)[..., None], work, new)
    # mặt bệ tròn dưới chân
    k = 4
    big = cv2.resize(new, (W * k, H * k), interpolation=cv2.INTER_CUBIC)
    med = lambda x0, x1, y0, y1: tuple(float(v) for v in np.median(img[y0:y1, x0:x1].reshape(-1, 3), 0))
    E = lambda c, r, col: cv2.ellipse(big, (int(c[0] * k), int(c[1] * k)), (int(r[0] * k), int(r[1] * k)), 0, 0, 360, col, -1, cv2.LINE_AA)
    E((382, 982), (224, 43.5), med(360, 395, 940, 942))
    E((382, 982), (219, 38), med(350, 395, 950, 954))
    E((381, 983), (174, 25), med(350, 395, 970, 990))
    ped = cv2.resize(big, (W, H), interpolation=cv2.INTER_AREA)
    pm = np.zeros((H, W), np.uint8); cv2.ellipse(pm, (382, 982), (225, 45), 0, 0, 360, 255, -1)
    new = np.where((pm > 0)[..., None], ped, new); m2 |= pm > 0
    # vẽ lại vòng quét ở đoạn bị giáp che
    for (c, r) in rings:
        for a0, a1, th, op in ((180, 360, 6, .72), (0, 180, 8, 1.0)):
            lay = np.zeros((H * k, W * k), np.uint8)
            cv2.ellipse(lay, (int(c[0] * k), int(c[1] * k)), (int(r[0] * k), int(r[1] * k)), 0, a0, a1, 255, th * k, cv2.LINE_AA)
            core = cv2.resize(lay, (W, H), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
            gl = cv2.GaussianBlur(core, (0, 0), 7) * .55 * op
            inner = cv2.GaussianBlur(cv2.erode(core, np.ones((3, 3))), (0, 0), 1)
            t = new + (np.float32([225, 205, 85]) - new) * gl[..., None]
            t = t + (np.float32([240, 230, 100]) - t) * (core * op)[..., None]
            if op == 1: t = t + (np.float32([255, 253, 165]) - t) * (inner * .8)[..., None]
            new = t
    keep = np.zeros((H, W), np.uint8)                                    # đầu tia laser + quầng sáng
    cv2.line(keep, (549, 414), (640, 345), 255, 20); keep = cv2.GaussianBlur(keep, (0, 0), 4).astype(np.float32)[..., None] / 255
    out = blend(img, new, m2.astype(np.uint8) * 255, 1.2)
    full[Y:Y + H, X:X + W] = out * (1 - keep) + img * keep
    return full

def shrink(img, h):
    """Thu nhỏ có nhân alpha để viền không bị ám màu nền."""
    f = img.astype(np.float32); a = f[..., 3:] / 255
    f = cv2.resize(np.dstack([f[..., :3] * a, a]), (WIDTH, h), interpolation=cv2.INTER_AREA)
    return np.clip(np.dstack([f[..., :3] / np.maximum(f[..., 3:], 1e-4), f[..., 3:] * 255]), 0, 255).astype(np.uint8)

def holo(box, h, shape, color, chamber, extra):
    """Lớp sáng cùng khung với ảnh máy: buồng kính sáng nhẹ + chi tiết sáng mạnh. Toạ độ theo ảnh gốc."""
    a = cv2.GaussianBlur(poly(shape, chamber).astype(np.float32), (0, 0), shape[1] / 100) * 0.22
    e = np.zeros(shape[:2], np.uint8); extra(e)
    e = e.astype(np.float32)
    a = np.maximum(a, np.maximum(e * 0.75, cv2.GaussianBlur(e, (0, 0), shape[1] / 130) * 0.9))
    a = cv2.resize(a[box[1]:box[3], box[0]:box[2]], (WIDTH, h), interpolation=cv2.INTER_AREA)
    img = np.empty((h, WIDTH, 4), np.uint8); img[..., :3] = color; img[..., 3] = np.clip(a, 0, 255)
    return img

def gun_lights(e):
    cv2.fillPoly(e, [np.int32([(489, 452), (536, 452), (536, 492), (512, 511), (489, 492)])], 255)   # đầu ép nung
    cv2.circle(e, (451, 549), 5, 255, -1)                                                            # tia hàn

def armor_lights(e):
    for cy, ry in ((1098, 43), (1362, 47)):
        cv2.ellipse(e, (1002, cy), (276, ry), 0, 0, 360, 255, 6, cv2.LINE_AA)                        # hai vòng quét
    cv2.ellipse(e, (1003, 626), (134, 11), 0, 0, 360, 255, -1, cv2.LINE_AA)                          # đèn trần

if __name__ == '__main__':
    for name, make, color, chamber, lights in (
            ('gun_bench', gun, (90, 180, 255), [(295, 541), (731, 541), (763, 572), (763, 694), (731, 726), (295, 726), (264, 694), (264, 572)], gun_lights),
            ('armor_bench', armor, (255, 240, 130), [(790, 625), (1220, 625), (1303, 725), (1303, 1590), (1200, 1625), (800, 1625), (703, 1590), (703, 725)], armor_lights)):
        full = np.clip(make(), 0, 255).astype(np.uint8)
        cut, box = cutout(full)
        h = round(cut.shape[0] * WIDTH / cut.shape[1])
        save(name, shrink(cut, h))
        save(name + '_holo', holo(box, h, full.shape, color, chamber, lights))
