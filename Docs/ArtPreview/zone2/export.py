"""Xuất hình + dữ liệu Khu 2 cho Zone2Builder. Chạy: python export.py <thư mục Art/Levels/Zone2>"""
import json, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import layout as L
from layout import T
import bg as B

OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
U = 72
OX, OY = L.ORIGIN
data = {'ox': OX, 'oy': OY, 'width': L.GW, 'height': L.GH, 'chunks': [], 'walls': [], 'decor': [], 'vents': [],
        'fish': [], 'jelly': [], 'clams': [], 'glows': [], 'falling': [], 'pieces': [], 'points': {}}

def uni(x, y):                              # toạ độ unit (y xuống) -> Unity
    return dict(x=round(float(OX + x), 3), y=round(float(OY + L.GH - y), 3))
def save(im, name): im.save(os.path.join(OUT, name + '.png'))
def decor(kind, sprite, x, y, order, ppu, pivot, flip=False):
    data['decor'].append(dict(kind=kind, sprite=sprite, order=order, ppu=ppu, px=pivot[0], py=pivot[1], flip=flip, **uni(x, y)))

def tint(rgb, y_units):
    """Hang sâu ngả tím."""
    a = (np.clip((y_units - 16)/8, 0, 1)*(80/255))[:, None, None]
    return rgb*(1 - a) + np.array((24, 10, 60), np.float32)*a

# ---------------------------------------------------------------- đá (hai cửa sổ, chồng mép hoà vào nhau)
M = L.mask(U)
def window(name, x0, y0, x1, y1, fade_left=0, fade_top=0, order=0):
    px0, py0, px1, py1 = x0*U, y0*U, x1*U, y1*U
    W, H = px1 - px0, py1 - py0
    T.U, T.W, T.H = U, W, H
    Y, X = np.mgrid[py0:py1, px0:px1].astype(np.float32)
    wx = (T.fbm(W, H, .7*U, 25) - .5)*.45*U; wy = (T.fbm(W, H, .7*U, 35) - .5)*.45*U
    m = M[py0:py1, px0:px1]
    im = np.array(T.shade_rock(m, np.zeros_like(m), 3, 37, X, Y, X + wx, Y + wy)).astype(np.float32)
    del X, Y, wx, wy
    im[..., :3] = tint(im[..., :3], (np.arange(H) + py0)/U)
    if fade_left or fade_top:               # chỉ hoà mép ở chỗ đã có mảnh kia bên dưới
        w = np.minimum(np.clip(np.arange(W)/(max(fade_left, .01)*U), 0, 1)[None, :], np.clip(np.arange(H)/(max(fade_top, .01)*U), 0, 1)[:, None])
        under = ((np.arange(W) + px0)[None, :] < 66*U) & ((np.arange(H) + py0)[:, None] < 36*U)
        im[..., 3] *= np.where(under, w, 1.0)
    im = Image.fromarray(np.clip(im, 0, 255).astype(np.uint8), 'RGBA')
    nx, ny = math.ceil(W/1800), math.ceil(H/1800)
    for j in range(ny):
        for i in range(nx):
            box = (i*W//nx, j*H//ny, (i+1)*W//nx, (j+1)*H//ny)
            n = f'{name}_{i}_{j}'; save(im.crop(box), n)
            data['chunks'].append(dict(sprite=n, ppu=U, order=order, **uni(x0 + box[0]/U, y0 + box[1]/U)))

window('rock_a', 0, 0, 66, 36)
window('rock_b', 52, 17, 98, 55, fade_left=5, fade_top=4, order=1)
deep = (6, 9, 18)                           # ruột đá đặc: chỉ cần màu tối
save(Image.new('RGB', (16, 16), tuple(int(v) for v in tint(np.full((1, 1, 3), deep, np.float32), np.array([40.0]))[0, 0])), 'solid')
data['solids'] = [dict(w=53, h=20, **uni(0, 35)), dict(w=33, h=18, **uni(65.5, -0.0))]

water = np.array(B.water((92, 176, 204), (30, 100, 142), (6, 26, 48), 16, .46, 4).resize((L.GW*16, L.GH*16), Image.LANCZOS).convert('RGB')).astype(np.float32)
water = tint(water, np.arange(L.GH*16)/16).clip(0, 255).astype(np.uint8)
FADE = 8                                    # phần lấn sang Khu 1 rồi nhạt dần để hai màu nước không gãy
ext = np.concatenate([np.repeat(water[:, :1], FADE*16, axis=1), water], axis=1)
alpha = np.clip(np.arange(ext.shape[1])/(FADE*16), 0, 1)[None, :].repeat(ext.shape[0], 0)
save(Image.fromarray(np.dstack([ext, (alpha*255).astype(np.uint8)]).astype(np.uint8), 'RGBA'), 'water')
data['waterLead'] = FADE

# ---------------------------------------------------------------- va chạm: gộp Khu 1 + Khu 2 thành một
import zone as Z1
Z1.U = 40; Z1.W, Z1.H = Z1.GW*40, Z1.GH*40; T.U, T.W, T.H = 40, Z1.W, Z1.H
_, m1 = Z1.build_rock(shade=False)
STEP = .1
wx0, wy0, wx1, wy1 = 0.0, OY, OX + L.GW, float(Z1.GH)
nx, ny = int((wx1 - wx0)/STEP), int((wy1 - wy0)/STEP)
world = np.ones((ny, nx), bool)             # hàng 0 ở dưới cùng (Unity), True = đá
for j in range(ny):
    uy = wy0 + (j + .5)*STEP
    for (zm, zu, zx, zy, zh, zw) in ((m1, 40, 0.0, 0.0, Z1.GH, Z1.GW), (M, U, OX, OY, L.GH, L.GW)):
        yd = zh - (uy - zy)
        if not 0 <= yd < zh: continue
        i0, i1 = int(round((zx - wx0)/STEP)), min(nx, int(round((zx + zw - wx0)/STEP)))
        cols = (((np.arange(i0, i1) + .5)*STEP + wx0 - zx)*zu).astype(int).clip(0, zm.shape[1] - 1)
        world[j, i0:i1] = zm[min(zm.shape[0] - 1, int(yd*zu)), cols]

def contours(solid):
    g = np.pad(~solid, 1, constant_values=False)            # True = nước
    table = {1: [(3, 0)], 2: [(0, 1)], 3: [(3, 1)], 4: [(1, 2)], 5: [(3, 0), (1, 2)], 6: [(0, 2)], 7: [(3, 2)],
             8: [(2, 3)], 9: [(2, 0)], 10: [(0, 1), (2, 3)], 11: [(2, 1)], 12: [(1, 3)], 13: [(1, 0)], 14: [(0, 3)]}
    mid = {0: (.5, 0), 1: (1, .5), 2: (.5, 1), 3: (0, .5)}
    link = {}
    code = g[:-1, :-1]*1 + g[:-1, 1:]*2 + g[1:, 1:]*4 + g[1:, :-1]*8
    for y, x in np.argwhere((code > 0) & (code < 15)):
        for a, b in table[int(code[y, x])]:
            p = (int((x + mid[a][0])*2), int((y + mid[a][1])*2)); q = (int((x + mid[b][0])*2), int((y + mid[b][1])*2))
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
        loops.append([((px/2 - .5)*STEP + wx0, (py/2 - .5)*STEP + wy0) for px, py in loop])
    return loops

def simplify(pts, eps):
    if len(pts) < 3: return pts
    a, b = np.array(pts[0]), np.array(pts[-1]); p = np.array(pts)
    ab = b - a; n = np.hypot(*ab)
    d = np.abs(ab[0]*(p[:, 1] - a[1]) - ab[1]*(p[:, 0] - a[0]))/n if n > 0 else np.hypot(*(p - a).T)
    i = int(np.argmax(d))
    if d[i] <= eps: return [pts[0], pts[-1]]
    return simplify(pts[:i+1], eps)[:-1] + simplify(pts[i:], eps)

sys.setrecursionlimit(30000)
for loop in contours(world):
    if len(loop) < 8: continue
    h = len(loop)//2
    s = simplify(loop[:h+1], .06)[:-1] + simplify(loop[h:] + loop[:1], .06)[:-1]
    if len(s) >= 4: data['walls'].append(dict(points=[dict(x=round(float(x), 3), y=round(float(y), 3)) for x, y in s]))
data['world'] = dict(x0=wx0, y0=wy0, x1=wx1, y1=wy1)
T.U, T.W, T.H = U, L.GW*U, L.GH*U

# ---------------------------------------------------------------- tượng lớp sau
def faded(im, fog, k, blur):
    a = np.array(im).astype(np.float32)
    g = np.linspace(.75, 1.25, a.shape[0])[:, None, None]
    a[..., :3] += (np.array(fog, np.float32) - a[..., :3])*np.clip(k*g, 0, .95)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA').filter(ImageFilter.GaussianBlur(blur))

statues = [('nu', 6, 10, 4.2, .6, (52, 128, 166), .66, 2.2, False, 0), ('than', 24, 10, 4.6, .6, (52, 128, 166), .74, 2.2, True, 0),
           ('nu', 48, 10, 4.2, .6, (52, 128, 166), .72, 2.2, False, 0), ('than', 70, 26, 4.0, .6, (24, 58, 92), .76, 2.2, False, 0),
           ('nu', 92, 25, 3.6, .6, (24, 58, 92), .72, 2.2, True, 0), ('nu', 32, 10, 6.4, .7, (44, 114, 152), .36, .8, False, -5),
           ('vua', 42, 10, 5.4, 1.2, (44, 112, 150), .32, .7, False, 0), ('than', 53, 10, 6.6, .6, (44, 112, 150), .36, .8, False, 0),
           ('vua', 84, 26, 4.6, 1.1, (30, 70, 108), .48, 1.0, True, 0), ('than', 65, 26, 5.4, .7, (30, 70, 108), .5, 1.1, True, 0)]
for i, (name, x, ref, h, sink, fog, k, blur, flip, tilt) in enumerate(statues):
    s = Image.open(os.path.join(HERE, name + '.png')); s = s.crop(s.getbbox()); f = h*U/s.height
    s = s.resize((int(s.width*f), int(s.height*f)), Image.LANCZOS)
    if flip: s = s.transpose(Image.FLIP_LEFT_RIGHT)
    if tilt: s = s.rotate(tilt, expand=True, resample=Image.BICUBIC)
    w = s.width/U*.3
    bottom = np.percentile([L.floor_at(M, U, x + w*(j/6 - 1), ref) for j in range(13)], 65) + sink
    save(faded(s, fog, k, blur), f'statue_{i}')
    decor('still', f'statue_{i}', x, bottom, -60 if k > .55 else -55, U, (.5, 0))

# ---------------------------------------------------------------- rong, dây leo, san hô (dùng ảnh Khu 1 + bản tím của hang sâu)
Z1ART = os.path.join(HERE, '../../../Assets/_Project/Art/Levels/Zone1/')
deep_names = []
for n in ['blade_0', 'blade_1', 'blade_2', 'blade_3', 'vine_0', 'vine_1', 'vine_2', 'coral_2', 'coral_1']:
    im = np.array(Image.open(Z1ART + n + '.png').convert('RGBA')).astype(np.float32)
    lum = im[..., :3].mean(-1, keepdims=True)
    im[..., :3] = lum*np.array((.8, .75, 1.35), np.float32)
    save(Image.fromarray(np.clip(im, 0, 255).astype(np.uint8), 'RGBA'), 'deep_' + n); deep_names.append('deep_' + n)
top = np.zeros_like(M); bot = np.zeros_like(M)
top[1:] = M[1:] & ~M[:-1]; bot[:-1] = M[:-1] & ~M[1:]
r = random.Random(9)
def spots(edge, n):
    pts = np.argwhere(edge); out = []
    while len(out) < n:
        y, x = pts[r.randrange(len(pts))]
        x, y = x/U, y/U
        if 66 < x < 92 and y > 31: continue         # hầm tối và hang thạch anh không có rong
        if 16.5 < x < 20.5 and y < 17: continue     # chỗ tảng đá chắn
        out.append((x, y))
    return out
for x, y in spots(top, 190):
    n = r.choice(('deep_blade_0', 'deep_blade_1', 'deep_blade_2', 'deep_blade_3')) if y > 19 else f'blade_{r.randrange(8)}'
    decor('sway', n, x, y + .12, 15 if r.random() < .2 else -5, 80, (.5, 0), r.random() < .5)
for x, y in spots(bot, 150):
    n = r.choice(('deep_vine_0', 'deep_vine_1', 'deep_vine_2')) if y > 19 else f'vine_{r.randrange(6)}'
    decor('sway', n, x, y - .12, 15 if r.random() < .25 else -5, 80, (.5, 1), r.random() < .5)
for x, y in spots(top, 18):
    n = r.choice(('deep_coral_2', 'deep_coral_1')) if y > 19 else f'coral_{r.randrange(3)}'
    decor('sway', n, x, y + .12, -5, 80, (.5, 0), r.random() < .5)
for x, y in spots(top, 16): data['vents'].append(uni(x, y))

# ---------------------------------------------------------------- hang thạch anh: cụm phát sáng, đá rơi, bóng tối
import fine as Q
import quartz as Qz
T.U, T.W, T.H = U, L.GW*U, L.GH*U
def paste(im, s, cx, cy):
    x, y = int(cx - s.width/2), int(cy - s.height/2)
    im.alpha_composite(s, (max(x, 0), max(y, 0)), (max(-x, 0), max(-y, 0)))
r = random.Random(77); tones = ((120, 220, 255), (188, 140, 255), (130, 255, 220), (255, 150, 220))
def halo(sprite, col):
    big = Image.new('L', (sprite.width + 40, sprite.height + 40)); big.paste(sprite.getchannel('A'), (20, 20))
    a = big.filter(ImageFilter.GaussianBlur(9)).point(lambda v: min(255, int(v*1.8)))
    g = Image.new('RGBA', big.size, col + (0,)); g.putalpha(a); return g
count = 0
def cluster(x, y, nx_, ny_):
    global count
    tone = tones[count % len(tones)]; im = Image.new('RGBA', (150, 150))
    base = math.degrees(math.atan2(nx_, ny_))
    for k, (ang, ln, wd) in enumerate(((-34, 26, 10), (30, 30, 11), (0, 46, 15))):
        p = Q.quartz_point(int(ln*r.uniform(.85, 1.15)), wd, tone, count*7 + k).rotate(base + ang, expand=True, resample=Image.BICUBIC)
        a = math.radians(base + ang)
        paste(im, p, 75 + math.sin(a)*ln*.45, 75 + math.cos(a)*ln*.45)
    save(im, f'glow_{count}'); save(halo(im, tone), f'halo_{count}')
    data['glows'].append(dict(sprite=f'glow_{count}', halo=f'halo_{count}', radius=round(r.uniform(1.7, 2.3), 2),
                              r=tone[0]/255, g=tone[1]/255, b=tone[2]/255, **uni(x, y)))
    count += 1
side, carry = 1, 1.4
for (ax, ay), (bx_, by) in zip(L.DEEP, L.DEEP[1:]):
    seg = math.hypot(bx_ - ax, by - ay); ux, uy = (bx_ - ax)/seg, (by - ay)/seg
    while carry < seg:
        cx, cy = ax + ux*carry, ay + uy*carry; px, py = -uy*side, ux*side; d = 0.0
        while d < 4 and not M[int((cy + py*d)*U), int((cx + px*d)*U)]: d += .05
        if cy > 31 and d < 4: cluster(cx + px*(d + .05), cy + py*(d + .05), -px, -py)
        side = -side; carry += 1.7
    carry -= seg
for x in (79.5, 84.5, 89): cluster(x, L.floor_at(M, U, x, 48) + .1, 0, -1)

fall_x = (80.0, 81.8, 83.6, 85.4)
for i, x in enumerate(fall_x):
    top_y = L.ceil_at(M, U, x, 47.5)
    save(Q.POINTS[i], f'quartz_{i}'); save(Q.ROOTS[i], f'qroot_{i}')
    tone = Q.TONES[i]
    data['falling'].append(dict(point=f'quartz_{i}', root=f'qroot_{i}', floor=round(float(OY + L.GH - L.floor_at(M, U, x, 47)), 3),
                                delay=(0, 34, 17, 51)[i]*.05, r=tone[0]/255, g=tone[1]/255, b=tone[2]/255, **uni(x, top_y)))
for k, tone in enumerate(((190, 230, 255), (210, 190, 255), (180, 240, 250), (240, 250, 255))):
    s = Image.new('RGBA', (48, 48)); d = ImageDraw.Draw(s)
    pts = [(24, 4 + k*2), (36 - k*2, 28), (26, 44), (12 + k, 30)]
    d.polygon(pts, fill=tone + (255,), outline=(255, 255, 255, 255))
    d.polygon([pts[0], pts[3], (24, 26)], fill=(255, 255, 255, 255)); d.polygon([pts[0], pts[1], (24, 26)], fill=tuple(int(v*.62) for v in tone) + (255,))
    save(s, f'shard_{k}')
for i, (x, tone) in enumerate(((78.5, (178, 140, 255)), (81.5, (140, 208, 255)), (85.5, (255, 160, 220)), (88.8, (140, 208, 255)))):
    im = Image.new('RGBA', (130, 70))
    for k in range(5):
        p = Q.quartz_point(18 + (k % 3)*9, 9 + k % 3*3, tone, i*11 + k).rotate(180 + (k - 2)*17, expand=True, resample=Image.BICUBIC)
        paste(im, p, 65 + (k - 2)*17, 70 - p.height/2)
    save(im, f'floorgem_{i}'); decor('still', f'floorgem_{i}', x, L.floor_at(M, U, x, 48) + .15, 3, 60, (.5, 0))

# bóng tối: độ đậm theo vùng (hầm hẹp và hang thạch anh), game khoét sáng quanh đèn
dx0, dy0, dx1, dy1 = 60, 28, 98, 55
yy, xx = np.mgrid[0:(dy1 - dy0)*8, 0:(dx1 - dx0)*8].astype(np.float32)
a = np.clip((yy/8 + dy0 - 29.5)/3.5, 0, 1)*np.clip((xx/8 + dx0 - 65)/3, 0, 1)*.9
save(Image.fromarray(np.dstack([np.full(a.shape, 255), np.full(a.shape, 255), np.full(a.shape, 255), a*255]).astype(np.uint8), 'RGBA'), 'darkness')
data['darkness'] = dict(w=dx1 - dx0, h=dy1 - dy0, **uni(dx0, dy0))

# ---------------------------------------------------------------- tảng đá nứt xanh
import rock1 as R
import boulder as K
T.U, T.W, T.H = 80, K.W, K.H
rock, bmask, glow, _, _ = R.style()
box = Image.fromarray((bmask*255).astype(np.uint8)).getbbox()
T.U, T.W, T.H = U, L.GW*U, L.GH*U
y0, y1 = L.ceil_at(M, U, 18.5, 10), 10.0
while y1 < L.GH and not M[int(y1*U), int(18.5*U)]: y1 += .05
height = y1 - y0 + 1.1
ppu = (box[3] - box[1])/height
for i in range(20):
    f = rock.copy(); f.alpha_composite(glow(int(i*22.4/20*2)))
    save(f.crop(box), f'boulder_{i:02}')
whole = rock.copy(); whole.alpha_composite(glow(3))
T.U, T.W, T.H = 80, K.W, K.H
cx, cy = (box[0] + box[2])/2, (box[1] + box[3])/2
for i, (piece, (px, py)) in enumerate(K.voronoi_pieces(whole, bmask, 4, 24)):
    save(piece, f'piece_{i:02}')
    data['pieces'].append(dict(sprite=f'piece_{i:02}', x=round(float(px - cx)/ppu, 3), y=round(float(cy - py)/ppu, 3)))
T.U, T.W, T.H = U, L.GW*U, L.GH*U
data['boulder'] = dict(ppu=round(float(ppu), 2), w=round(float((box[2] - box[0])/ppu), 2), h=round(float(height), 2), **uni(18.5, (y0 + y1)/2))

# ---------------------------------------------------------------- vị trí
data['fish'] = [uni(x, y) for x, y in ((30, 8), (36, 13), (43, 6), (49, 12.5), (54, 8))]
data['jelly'] = [uni(x, y) for x, y in ((67, 23.5), (73, 27.5), (83, 23), (87, 27))]
for x, ref in ((5.5, 10), (40, 10), (62, 22), (70.5, 26)):
    data['clams'].append(uni(x, L.floor_at(M, U, x, ref) + .05))
data['points'] = dict(
    tutor=uni(11.5, 9), checkpoint=uni(2, 10), arrival=uni(3.5, 10), chest=uni(87.3, L.floor_at(M, U, 87.3, 48) + .1),
    hintAttack=uni(5, 10), hintRock=uni(14, 10), hintDark=uni(73, 29), hintChest=uni(79, 47), exit=uni(95, 24))
json.dump(data, open(os.path.join(OUT, 'zone2.json'), 'w'), separators=(',', ':'))
print('walls', len(data['walls']), sum(len(w['points']) for w in data['walls']), 'decor', len(data['decor']), 'glows', len(data['glows']), 'pieces', len(data['pieces']), 'boulder', data['boulder'])
