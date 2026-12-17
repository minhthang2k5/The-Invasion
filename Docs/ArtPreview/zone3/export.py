"""Xuất hình + dữ liệu Khu 3 cho Zone3Builder. Chạy: python export.py <thư mục Art/Levels/Zone3> [bỏ qua đá: --no-rock]
Cần có sẵn castle.png + castle.json (chạy castle_art.py trước)."""
import json, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import layout as L
import terrain as T
sys.path.insert(0, os.path.join(HERE, '../zone1'))
import bg as B

OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
DO_ROCK = '--no-rock' not in sys.argv
ZONE2_ART = os.path.join(HERE, '../../../Assets/_Project/Art/Levels/Zone2/')
Z2DOC = os.path.join(HERE, '../zone2/')
OX, OY = L.ORIGIN
uni = L.uni
UG, UR = 24, 48                             # độ phân giải hình học / độ phân giải ảnh đá
data = dict(ox=OX, oy=OY, width=L.GW, height=L.GH, chunks=[], walls=[], decor=[], vents=[], fish=[], jelly=[], clams=[], glows=[],
            statues=[], lamps=[], paves=[], castleGlows=[], points={})


def save(im, name): im.save(os.path.join(OUT, name + '.png'))


M = L.mask(UG)                              # True = đá
print('mask', M.shape, flush=True)

# ---------------------------------------------------------------- va chạm: lỗ nước trong khung đá
STEP = .1
nx, ny = int(L.GW / STEP), int(L.GH / STEP)
ix = ((np.arange(nx) + .5) * STEP * UG).astype(int).clip(0, M.shape[1] - 1)
iy = ((L.GH - (np.arange(ny) + .5) * STEP) * UG).astype(int).clip(0, M.shape[0] - 1)     # hàng 0 ở dưới cùng (Unity)
world = M[iy][:, ix]


def contours(solid):
    g = np.pad(~solid, 1, constant_values=False)
    table = {1: [(3, 0)], 2: [(0, 1)], 3: [(3, 1)], 4: [(1, 2)], 5: [(3, 0), (1, 2)], 6: [(0, 2)], 7: [(3, 2)],
             8: [(2, 3)], 9: [(2, 0)], 10: [(0, 1), (2, 3)], 11: [(2, 1)], 12: [(1, 3)], 13: [(1, 0)], 14: [(0, 3)]}
    mid = {0: (.5, 0), 1: (1, .5), 2: (.5, 1), 3: (0, .5)}
    link = {}
    code = g[:-1, :-1] * 1 + g[:-1, 1:] * 2 + g[1:, 1:] * 4 + g[1:, :-1] * 8
    for y, x in np.argwhere((code > 0) & (code < 15)):
        for a, b in table[int(code[y, x])]:
            p = (int((x + mid[a][0]) * 2), int((y + mid[a][1]) * 2)); q = (int((x + mid[b][0]) * 2), int((y + mid[b][1]) * 2))
            link.setdefault(p, []).append(q); link.setdefault(q, []).append(p)
    loops, seen = [], set()
    for start in link:
        if start in seen: continue
        loop, prev, cur = [], None, start
        while cur not in seen:
            seen.add(cur); loop.append(cur)
            nxt = [n for n in link[cur] if n != prev and n not in seen]
            if not nxt: break
            prev, cur = cur, nxt[0]
        loops.append([((px / 2 - .5) * STEP + OX, (py / 2 - .5) * STEP + OY) for px, py in loop])
    return loops


def simplify(pts, eps):
    if len(pts) < 3: return pts
    a, b = np.array(pts[0]), np.array(pts[-1]); p = np.array(pts)
    ab = b - a; n = np.hypot(*ab)
    d = np.abs(ab[0] * (p[:, 1] - a[1]) - ab[1] * (p[:, 0] - a[0])) / n if n > 0 else np.hypot(*(p - a).T)
    i = int(np.argmax(d))
    if d[i] <= eps: return [pts[0], pts[-1]]
    return simplify(pts[:i + 1], eps)[:-1] + simplify(pts[i:], eps)


sys.setrecursionlimit(30000)
for loop in contours(world):
    if len(loop) < 8: continue
    h = len(loop) // 2
    s = simplify(loop[:h + 1], .06)[:-1] + simplify(loop[h:] + loop[:1], .06)[:-1]
    if len(s) >= 4: data['walls'].append(dict(points=[dict(x=round(float(x), 3), y=round(float(y), 3)) for x, y in s]))
data['world'] = dict(x0=OX, y0=OY, x1=OX + L.GW, y1=OY + L.GH)
print('walls', len(data['walls']), sum(len(w['points']) for w in data['walls']), flush=True)

# ---------------------------------------------------------------- nước nền (tối dần xuống đáy hào)
w = np.array(B.water((46, 120, 150), (12, 58, 88), (2, 12, 26), 9, .28, 5).resize((L.GW * 16, L.GH * 16), Image.LANCZOS).convert('RGB')).astype(np.float32)
depth = (np.arange(L.GH * 16) / (L.GH * 16.0))[:, None, None]
w = (w * (1 - .62 * depth) + np.array((2, 8, 18), np.float32) * (.62 * depth)).clip(0, 255).astype(np.uint8)
save(Image.fromarray(w, 'RGB'), 'water')

# ---------------------------------------------------------------- lớp đá sâu (thân đá tối) ở độ phân giải thấp
U8 = 8
small = np.asarray(Image.fromarray((M * 255).astype(np.uint8)).resize((L.GW * U8, L.GH * U8), Image.BILINEAR), np.float32) / 255
deep = np.zeros((L.GH * U8, L.GW * U8, 4), np.uint8)
deep[..., :3] = (6, 9, 18)
deep[..., 3] = (np.clip((small - .45) * 2.2, 0, 1) * 255).astype(np.uint8)
save(Image.fromarray(deep, 'RGBA'), 'deep')
data['deep'] = dict(sprite='deep', ppu=U8, **uni(0, 0))

# ---------------------------------------------------------------- đá có kết cấu: chỉ phần gần nước, cửa sổ chồng mép
if DO_ROCK:
    water_small = (~M).astype(np.uint8) * 255
    ws = Image.fromarray(water_small).resize((L.GW * 4, L.GH * 4), Image.NEAREST)
    near = ws
    for _ in range(3): near = near.filter(ImageFilter.MaxFilter(23))               # nở ~ 8,5 unit
    near = np.asarray(near) > 127
    rockq = np.asarray(Image.fromarray((M * 255).astype(np.uint8)).resize((L.GW * 4, L.GH * 4), Image.NEAREST)) > 127
    band = near & rockq
    SZ, STR, FEATH = 26, 24, 2.4
    count = 0
    for wy0 in range(0, L.GH, STR):
        for wx0 in range(0, L.GW, STR):
            x0, y0 = wx0, wy0
            x1, y1 = min(L.GW, wx0 + SZ), min(L.GH, wy0 + SZ)
            if not band[y0 * 4:y1 * 4, x0 * 4:x1 * 4].any(): continue
            W, H = (x1 - x0) * UR, (y1 - y0) * UR
            T.U, T.W, T.H = UR, W, H
            crop = (M[y0 * UG:y1 * UG, x0 * UG:x1 * UG] * 255).astype(np.uint8)
            m = np.asarray(Image.fromarray(crop, 'L').resize((W, H), Image.BICUBIC).filter(ImageFilter.GaussianBlur(2.4))) > 127   # mép mượt, không bậc thang
            Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
            Xg, Yg = X + x0 * UR, Y + y0 * UR
            wx = (T.fbm(W, H, .7 * UR, 25) - .5) * .45 * UR; wy = (T.fbm(W, H, .7 * UR, 35) - .5) * .45 * UR
            im = np.array(T.shade_rock(m, np.zeros_like(m), 3, 41 + count, Xg, Yg, Xg + wx, Yg + wy)).astype(np.float32)      # cùng kiểu đá với Khu 2
            # gần lối vào giữ màu rêu như Khu 2, đi sâu dần chuyển sang đá đen của Khu 3
            dist = np.hypot(Xg / UR - L.ROOM_A_X0, Yg / UR - 8.6)
            tb = np.clip((dist - 8) / 26, 0, 1); tb = tb * tb * (3 - 2 * tb)
            lum = im[..., :3].mean(axis=2, keepdims=True)
            blk = np.array([10, 14, 24], np.float32) + lum * .22
            im[..., :3] += (blk - im[..., :3]) * (tb * .93)[..., None]
            del X, Y, Xg, Yg, wx, wy
            # chỉ giữ vùng gần nước; mép cửa sổ hoà vào cửa sổ bên cạnh
            bw = np.asarray(Image.fromarray(band[y0 * 4:y1 * 4, x0 * 4:x1 * 4].astype(np.uint8) * 255).resize((W, H), Image.BILINEAR).filter(ImageFilter.GaussianBlur(UR * .8)), np.float32) / 255
            fx = np.minimum(np.clip(np.arange(W) / (FEATH * UR), 0, 1) if x0 > 0 else np.ones(W), np.clip((W - np.arange(W)) / (FEATH * UR), 0, 1) if x1 < L.GW else np.ones(W))
            fy = np.minimum(np.clip(np.arange(H) / (FEATH * UR), 0, 1) if y0 > 0 else np.ones(H), np.clip((H - np.arange(H)) / (FEATH * UR), 0, 1) if y1 < L.GH else np.ones(H))
            im[..., 3] *= np.clip(bw * 1.4, 0, 1) * fx[None, :] * fy[:, None]
            name = f'rock_{wx0 // STR}_{wy0 // STR}'
            save(Image.fromarray(np.clip(im, 0, 255).astype(np.uint8), 'RGBA'), name)
            data['chunks'].append(dict(sprite=name, ppu=UR, order=0, **uni(x0, y0)))
            count += 1
            print('rock', name, flush=True)

if not DO_ROCK and os.path.exists(os.path.join(OUT, 'zone3.json')):
    data['chunks'] = json.load(open(os.path.join(OUT, 'zone3.json')))['chunks']     # giữ đá đã vẽ
# ---------------------------------------------------------------- lâu đài hậu cảnh (từ castle_art.py)
CASTLE_X, CASTLE_FLOOR = 42.0, 93.5
meta = json.load(open(os.path.join(OUT, 'castle.json')))
cw, ch_ = meta['size']; K_ = meta['k']
CASTLE_SCALE = .5                          # thu nhỏ lâu đài cho vừa tầm nhìn
cppu = K_ * 14.3 / CASTLE_SCALE
data['castle'] = dict(sprite='castle', ppu=round(cppu, 2), px=meta['gate'][0], py=meta['gate'][1], order=-30, **uni(CASTLE_X, CASTLE_FLOOR))
gate_px = (meta['gate'][0] * cw, (1 - meta['gate'][1]) * ch_)
if 'bars' in meta:        # song sắt cổng (gate_bars.png) đặt đúng chỗ trên lâu đài: độ lệch tâm so với gốc cổng, tính bằng unit
    bx, by, bw, bh = meta['bars']
    data['castle']['bars'] = dict(dx=round((bx + bw/2 - gate_px[0]) / cppu, 4), dy=round((gate_px[1] - (by + bh/2)) / cppu, 4), w=round(bw / cppu, 3), h=round(bh / cppu, 3))
# y đúng: y_unity = y_gốc_cổng + (gate_px_y - y_ảnh)/ppu
data['castleGlows'] = []
for g in meta['glows']:
    data['castleGlows'].append(dict(x=round(OX + CASTLE_X + (g['x'] - gate_px[0]) / cppu, 3),
                                    y=round(OY + L.GH - CASTLE_FLOOR + (gate_px[1] - g['y']) / cppu, 3),
                                    r=round(min(g['r'] / cppu, 1.9), 3), k=g['k'], kind=g['kind'], ph=g['ph']))

# ---------------------------------------------------------------- tượng, đèn, nền lát
def faded(im, fog, k, blur):
    a = np.array(im).astype(np.float32)
    g = np.linspace(.75, 1.25, a.shape[0])[:, None, None]
    a[..., :3] += (np.array(fog, np.float32) - a[..., :3]) * np.clip(k * g, 0, .95)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA').filter(ImageFilter.GaussianBlur(blur))


# tượng vua/hoàng hậu người cá do statues_mer.py xuất (z3_vuamer, z3_hau)
# (tên, x, ngang hay lật, cao unit)
for (n, x, flip, h) in (('vuamer', 147, False, 8.4), ('hau', 119, False, 7.65), ('vuamer', 92, False, 8.4), ('hau', 63, False, 7.65)):
    fy = L.floor_at(M, UG, x, 93)
    data['statues'].append(dict(sprite='z3_' + n, flip=flip, h=h, order=-20, **uni(x, fy + .12)))
for x in (144, 132.5, 114, 106, 88, 80, 68):
    data['lamps'].append(dict(**uni(x, L.floor_at(M, UG, x, 93) + .05)))
# đèn: vẽ bởi lamp_art.py (lamp.png 192x800, ppu 240)
yy, xx = np.mgrid[0:256, 0:256].astype(np.float32)
rr = np.hypot(xx - 128, yy - 128) / 128
halo = np.zeros((256, 256, 4), np.uint8); halo[..., :3] = (120, 245, 225)
halo[..., 3] = (np.clip(1 - rr, 0, 1) ** 2.2 * 255 * .85).astype(np.uint8)
save(Image.fromarray(halo, 'RGBA'), 'halo')

rp = random.Random(3)
for (x0, x1, y) in L.LANDINGS:
    pos = x0
    while pos < x1 - .2:
        seg = min(30.0, x1 - pos)
        wpx, hpx = int(seg * UR), int(.62 * UR)
        im = Image.new('RGBA', (wpx, hpx), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        d.rectangle([0, 0, wpx, hpx], fill=(70, 98, 100, 255))
        d.rectangle([0, 0, wpx, int(hpx * .22)], fill=(118, 152, 148, 255))
        d.line([(0, int(hpx * .22)), (wpx, int(hpx * .22))], fill=(40, 60, 62, 255), width=2)
        x = 0
        while x < wpx:
            wd = int(UR * rp.uniform(2.2, 3.4))
            d.line([(x, int(hpx * .22)), (x, hpx)], fill=(40, 60, 62, 255), width=2)
            sh = rp.randint(-10, 10)
            d.rectangle([x + 3, int(hpx * .3), min(wpx, x + wd - 3), int(hpx * .96)], fill=(78 + sh, 108 + sh, 108 + sh, 255))
            x += wd
        for xs in range(0, wpx, 22):
            d.arc([xs, int(hpx * .6), xs + 22, int(hpx * .6) + 14], 0, 180, fill=(150, 190, 184, 150), width=2)
        arr = np.array(im).astype(np.float32); n = (T.noise(wpx, hpx, 5, 9 + int(pos)) - .5)[..., None] * 24
        arr[..., :3] += n
        im = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA')
        name = f'pave_{len(data["paves"])}'; save(im, name)
        data['paves'].append(dict(sprite=name, ppu=UR, order=3, **uni(pos, y - .02)))
        pos += seg

# ---------------------------------------------------------------- rong, san hô, tinh thể
top = np.zeros_like(M); bot = np.zeros_like(M)
top[1:] = M[1:] & ~M[:-1]; bot[:-1] = M[:-1] & ~M[1:]
r = random.Random(9)
blocked = [(147, 3), (119, 3), (92, 3), (63, 3), (24, 3), (42, 7)] + [(x, 1.2) for x in (144, 132.5, 114, 106, 88, 80, 68)]


def spots(edge, n, area=None):
    pts = np.argwhere(edge); out = []
    tries = 0
    while len(out) < n and tries < n * 80:
        tries += 1
        y, x = pts[r.randrange(len(pts))]
        x, y = x / UG, y / UG
        if any(abs(x - bx) < bw for bx, bw in blocked): continue
        if area and not area(x, y): continue
        out.append((x, y))
    return out


def decor(kind, sprite, x, y, order, ppu, pivot, flip=False):
    data['decor'].append(dict(kind=kind, sprite=sprite, order=order, ppu=ppu, px=pivot[0], py=pivot[1], flip=flip, **uni(x, y)))


for x, y in spots(top, 150):
    n = r.choice(('deep_blade_0', 'deep_blade_1', 'deep_blade_2', 'deep_blade_3'))
    decor('sway', n, x, y + .12, 15 if r.random() < .2 else -5, 80, (.5, 0), r.random() < .5)
for x, y in spots(bot, 100):
    n = r.choice(('deep_vine_0', 'deep_vine_1', 'deep_vine_2'))
    decor('sway', n, x, y - .12, 15 if r.random() < .25 else -5, 80, (.5, 1), r.random() < .5)
for x, y in spots(top, 16):
    n = r.choice(('deep_coral_2', 'deep_coral_1'))
    decor('sway', n, x, y + .12, -5, 80, (.5, 0), r.random() < .5)
for x, y in spots(top, 14): data['vents'].append(uni(x, y))

# (thạch anh đã bỏ: sẽ thay bằng vật phát sáng dọc đường tới lâu đài)

# ---- hải quỳ phát sáng rải dọc hang và bậc đá của đường xuống (không đặt ở đại lộ)
an_meta = json.load(open(os.path.join(OUT, 'anemone.json'))) if os.path.exists(os.path.join(OUT, 'anemone.json')) else None
if an_meta:
    S_VAR = (0.0, .22, .45, .68)
    cave_cl = L.CAVE_CL

    def path_s(x, y):
        if y < 45:                                           # trong hang: 0 -> .5 theo đường tâm
            i = min(range(len(cave_cl)), key=lambda k: (cave_cl[k][0] - x) ** 2 + (cave_cl[k][1] - y) ** 2)
            return .5 * i / len(cave_cl)
        return .5 + .2 * min(1.0, (y - 46) / 47.0)           # bậc đá ven vách: .5 -> .7

    def in_route(x, y): return (y < 45 and x > 106) or (x > 146 and 46 < y < 93)
    cand = spots(top, 2500, area=in_route)
    taken, picked = [], []
    for (x, y) in cand:
        if y > 2 and M[int((y - 1.7) * UG), int(x * UG)]: continue
        if not (M[int((y + .35) * UG), int((x - .55) * UG)] and M[int((y + .35) * UG), int((x + .55) * UG)]
                and not M[int((y - .45) * UG), int((x - .55) * UG)] and not M[int((y - .45) * UG), int((x + .55) * UG)]): continue
        if any((x - a) ** 2 + (y - b) ** 2 < 8.5 ** 2 for a, b in taken): continue            # chỉ vài chỗ, cách xa nhau
        if (x - 113.8) ** 2 + (y - 8.6) ** 2 < 6 ** 2: continue
        taken.append((x, y)); picked.append((x, y))
        if len(picked) >= 10: break
    rv = random.Random(23)
    data['anemones'] = []
    for (x, y) in picked:
        sv = path_s(x, y)
        v = min(range(len(S_VAR)), key=lambda k: abs(S_VAR[k] - sv))
        data['anemones'].append(dict(variant=v, scale=round(rv.uniform(.8, 1.3), 2), flip=rv.random() < .5, phase=round(rv.random(), 3), **uni(x, y + .05)))
    # không để hải quỳ chồng lên cây khác: gỡ cây trong bán kính quanh mỗi cây hải quỳ
    before = len(data['decor'])
    data['decor'] = [d_ for d_ in data['decor'] if all((d_['x'] - a_['x']) ** 2 + (d_['y'] - a_['y']) ** 2 > 2.6 ** 2 for a_ in data['anemones'])]
    print('hai quy', len(data['anemones']), 'go cay', before - len(data['decor']))

# ---------------------------------------------------------------- vị trí
data['fish'] = [uni(x, y) for x, y in ((112, 70), (135, 58), (146, 86))]
data['jelly'] = [uni(x, y) for x, y in ((127, 60), (148, 62), (104, 56))]
for x in (110.2, 128.5, 146.5, 150.5):
    pass
clam_at = []
for idx in (56, 108):
    wx_, wy_ = (L.LEFT[idx] if L.LEDGES[1][1] == 'L' else L.RIGHT[idx])
    clam_at.append((wx_, wy_))
for (y, xr, ln) in L.SHELVES[1:4:2]:
    clam_at.append((xr - ln * .6, y + .25))
for x in (30, 70, 100, 128):
    clam_at.append((x, L.floor_at(M, UG, x, 93)))
def _rock(x, y):
    iy, ix = int(y * UG), int(x * UG)
    return not (0 <= iy < M.shape[0] and 0 <= ix < M.shape[1]) or bool(M[iy, ix])
def _clear(x, y, r=1.2):      # vùng nước thoáng quanh viên oxy (y-down)
    return not any(_rock(x + r * np.cos(a), y + r * np.sin(a)) for a in np.linspace(0, 6.283, 16, endpoint=False)) and not _rock(x, y)
def snap_clam(x, y):          # nhích viên oxy ra chỗ nước thoáng, đứng trên mặt đá gần nhất
    best = None
    for dy in np.arange(-6, 6.01, .25):
        for dx in np.arange(-6, 6.01, .25):
            cx, cy = x + dx, y + dy
            if not _clear(cx, cy - .8): continue
            # tìm mặt đá phía dưới trong 2.5 unit
            fy = next((cy + k * .1 for k in range(0, 26) if _rock(cx, cy + k * .1)), None)
            if fy is None: continue
            d = dx * dx + dy * dy
            if best is None or d < best[0]: best = (d, cx, fy - .1)
    return (best[1], best[2]) if best else (x, y)
clam_at = [snap_clam(x, y) for x, y in clam_at]
print('clams', [(round(a, 1), round(b, 1)) for a, b in clam_at])
data['clams'] = [uni(x, y) for x, y in clam_at]
shelf2 = L.SHELVES[1]
data['points'] = dict(
    arrival=uni(113.8, 8.6), entryCheckpoint=uni(113.8, 8.6), gateBack=uni(L.ROOM_A_X0, 8.6),
    shelfCheckpoint=uni(shelf2[1] - shelf2[2] * .5, shelf2[0] - 1.4),
    plazaCheckpoint=uni(54, L.floor_at(M, UG, 54, 93) - 1.4), chest=uni(92.5, L.floor_at(M, UG, 92.5, 93) + .1),
    hintCave=uni(118, 14), hintShelf=uni(143, 50), hintPlaza=uni(100, 90), hintDoor=uni(42, 90),
    door=uni(42, CASTLE_FLOOR - 1.0))
# hai người cá thương thủ canh hai bên cổng lâu đài (lơ lửng cách đáy ~2,4 unit, nước thoáng)
guards = []
for gx in (35.5, 48.5):
    gy = L.floor_at(M, UG, gx, 93) - 2.4
    while not _clear(gx, gy, 1.3) and gy > 60: gy -= .5
    guards.append((gx, gy))
data['mermen'] = [uni(x, y) for x, y in guards]
print('nguoi ca', [(round(a, 1), round(b, 1)) for a, b in guards])
data['rays'] = [dict(**uni(x, 44.6)) for x in (12, 32, 54, 76, 98, 120)]
# hai khung máy quay chồng nhau: hang (mép trái = chỗ chạm màn hình để về Khu 2) và bể nước phía dưới
ya, yb = 60.0, 30.0
data['rooms'] = [dict(x=round(OX + L.ROOM_A_X0, 3), y=round(OY + L.GH - ya, 3), w=round(L.GW - L.ROOM_A_X0, 3), h=ya),
                 dict(x=OX, y=OY, w=L.GW, h=round(L.GH - yb, 3))]
json.dump(data, open(os.path.join(OUT, 'zone3.json'), 'w'), separators=(',', ':'))
print('xong', len(data['chunks']), 'rock;', len(data['decor']), 'decor;', len(data['walls']), 'walls')
