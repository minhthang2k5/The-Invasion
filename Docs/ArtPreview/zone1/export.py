"""Xuất toàn bộ hình + dữ liệu Khu 1 cho Zone1Builder. Chạy: python export.py <thư mục Art/Levels/Zone1>
Cùng bố cục với bản phác (zone.py), vẽ ở 80 px mỗi unit."""
import json, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import terrain as T
import zone as Z
import bg as B
import detail as D
import ship3d as S3
import fish as F

U = 80
W, H = Z.GW*U, Z.GH*U
T.U, T.W, T.H = U, W, H
Z.U, Z.W, Z.H = U, W, H
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
data = {'width': Z.GW, 'height': Z.GH, 'ppu': U, 'chunks': [], 'walls': [], 'decor': [], 'vents': [], 'points': {}}
up = lambda y: Z.GH - y                          # trục y của ảnh (xuống) -> Unity (lên)

def save(im, name): im.save(os.path.join(OUT, name + '.png'))

def decor(kind, sprite, x, y, order, flip=False, alpha=1.0):
    data['decor'].append(dict(kind=kind, sprite=sprite, x=round(x, 3), y=round(up(y), 3), order=order, flip=flip, alpha=alpha))

# ---------------------------------------------------------------- đá và va chạm
rock, mask = Z.build_rock()

# sỏi và sao biển dính liền vào đá
r = random.Random(5); top, bot = Z.surfaces(mask)
def ok(x, y): return not (x < 16*U and y > 8*U) and not (44*U < x < 57*U and 7*U < y < 15*U)
def pick(arr):
    while True:
        y, x = arr[r.randrange(len(arr))]
        if ok(x, y): return int(x), int(y)
rd = ImageDraw.Draw(rock); K = U/135
for _ in range(190):
    x, y = pick(top); T.pebble(rd, x, y + r.uniform(4, 28), r.uniform(7, 20)*U/80, T.mix(T.PAL[3]['mid'], T.PAL[3]['light'], r.random()), r)
for _ in range(9):
    x, y = pick(top); T.star(rd, x, y + r.uniform(14, 34), r.uniform(.2, .34)*U, r.choice(((232, 112, 72), (214, 84, 110), (236, 172, 70))))
cw, ch = 1216, 1080
for row in range(H//ch):
    for col in range(W//cw):
        name = f'rock_{col}_{row}'
        save(rock.crop((col*cw, row*ch, (col+1)*cw, (row+1)*ch)), name)
        data['chunks'].append(dict(sprite=name, x=col*cw/U, y=up(row*ch/U)))

def contours(m, step):
    """Marching squares: các vòng khép kín bao quanh vùng nước (đơn vị pixel)."""
    g = np.pad(~m[step//2::step, step//2::step], 1, constant_values=False)      # True = nước
    table = {1: [(3, 0)], 2: [(0, 1)], 3: [(3, 1)], 4: [(1, 2)], 5: [(3, 0), (1, 2)], 6: [(0, 2)], 7: [(3, 2)],
             8: [(2, 3)], 9: [(2, 0)], 10: [(0, 1), (2, 3)], 11: [(2, 1)], 12: [(1, 3)], 13: [(1, 0)], 14: [(0, 3)]}
    mid = {0: (.5, 0), 1: (1, .5), 2: (.5, 1), 3: (0, .5)}
    link = {}
    code = (g[:-1, :-1]*1 + g[:-1, 1:]*2 + g[1:, 1:]*4 + g[1:, :-1]*8)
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
        loops.append([((px/2 - 1)*step + step/2, (py/2 - 1)*step + step/2) for px, py in loop])
    return loops

def simplify(pts, eps):
    if len(pts) < 3: return pts
    a, b = np.array(pts[0]), np.array(pts[-1]); p = np.array(pts)
    ab = b - a; L = np.hypot(*ab)
    d = np.abs(ab[0]*(p[:, 1] - a[1]) - ab[1]*(p[:, 0] - a[0]))/L if L > 0 else np.hypot(*(p - a).T)
    i = int(np.argmax(d))
    if d[i] <= eps: return [pts[0], pts[-1]]
    return simplify(pts[:i+1], eps)[:-1] + simplify(pts[i:], eps)

sys.setrecursionlimit(20000)
for loop in contours(mask, 8):
    if len(loop) < 8: continue
    half = len(loop)//2
    s = simplify(loop[:half+1], .06*U)[:-1] + simplify(loop[half:] + loop[:1], .06*U)[:-1]
    if len(s) >= 4: data['walls'].append(dict(points=[dict(x=round(x/U, 3), y=round(up(y/U), 3)) for x, y in s]))

# ---------------------------------------------------------------- nước, tàu và cột ở lớp sau
water = B.water((92, 176, 204), (33, 108, 150), (8, 40, 66), 14, .48, 4).resize((Z.GW*20, Z.GH*20), Image.LANCZOS)
d = ImageDraw.Draw(water)
save(water, 'water')
far, near = (48, 128, 166), (42, 118, 156)
def stand(sprite, name, cx, sink, order):
    half = sprite.width/U*.3
    base = Z.floor_under(mask, cx - half, cx + half) + sink
    save(sprite, name); decor('still', name, cx, base, order)
for i, (x, hei, rad) in enumerate(((3.5, 34, 2.6), (19, 26, 2.4), (31.0, 30, 2.6), (55, 24, 2.6), (68.5, 36, 2.6), (73.5, 20, 2.4))):
    stand(Z.faded(D.ruin(hei, rad, 300 + i, U*.17, arch=i % 3 == 0), far, .7, 2.2, .85), f'column_{i}', x, .9, -60)
for i, (seed, broken, yaw, pitch, size, x, sink) in enumerate(((3, 2, 24, -5, .086, 8.8, .25), (17, 1, 20, 8, .082, 25.0, .9), (29, 0, -22, -10, .072, 62.0, .5))):
    ship = S3.galleon(seed, broken_mast=broken).render(yaw, -6, pitch, U*size*2)
    ship = ship.resize((ship.width//2, ship.height//2), Image.LANCZOS)
    stand(Z.faded(ship, near, .56, 2.0, .9), f'ship_{i}', x, sink, -55)

# ---------------------------------------------------------------- rong, dây leo, san hô (đung đưa được)
greens = [(58, 128, 66), (96, 150, 62), (42, 106, 82), (128, 154, 70)]
def blade_cluster(seed, col):
    q = random.Random(seed); im = Image.new('RGBA', (110, 190)); g = ImageDraw.Draw(im)
    for i in range(q.randint(3, 5)):
        x, h = 55 + q.uniform(-24, 24), q.uniform(70, 180)
        ph, amp = q.uniform(0, 6), q.uniform(6, 16)
        pts = [(x + math.sin(k/3.2 + ph)*amp*k/10, 188 - h*k/10) for k in range(11)]
        for k in range(10): g.line(pts[k:k+2], fill=T.mix(col, (0, 0, 0), .18*(i % 2)), width=max(2, int(9*(1 - k/11))))
        g.line(pts[:8], fill=T.mix(col, (220, 255, 190), .25), width=2)
    return im
def vine_sprite(seed, col):
    q = random.Random(seed); h = q.uniform(60, 190); im = Image.new('RGBA', (80, int(h) + 30)); g = ImageDraw.Draw(im)
    ph = q.uniform(0, 6); pts = [(40 + 7*math.sin(k*.6 + ph), h*k/10) for k in range(11)]
    g.line(pts, fill=col, width=3)
    for k in range(1, 10):
        px, py = pts[k]; side = 1 if k % 2 else -1; s = q.uniform(11, 20)*(1 - k/18)
        g.polygon([(px, py), (px + side*s, py + s*.15), (px + side*s*1.35, py + s*.95), (px + side*s*.25, py + s*.6)], fill=col)
    return im
def coral_sprite(seed, col):
    q = random.Random(seed); im = Image.new('RGBA', (150, 130)); g = ImageDraw.Draw(im)
    T.coral(g, 75, 126, 100, col, q)
    return im
for i in range(8): save(blade_cluster(40 + i, greens[i % 4]), f'blade_{i}')
for i in range(6): save(vine_sprite(60 + i, greens[i % 3]), f'vine_{i}')
for i, c in enumerate(((196, 98, 92), (206, 120, 74), (150, 92, 150))): save(coral_sprite(80 + i, c), f'coral_{i}')
for _ in range(150):
    x, y = pick(top); decor('sway', f'blade_{r.randrange(8)}', x/U, (y + 8)/U, 15 if r.random() < .25 else -5, r.random() < .5)
for _ in range(130):
    x, y = pick(bot); decor('sway', f'vine_{r.randrange(6)}', x/U, (y - 8)/U, 15 if r.random() < .3 else -5, r.random() < .5)
for _ in range(12):
    x, y = pick(top); decor('sway', f'coral_{r.randrange(3)}', x/U, (y + 8)/U, -5, r.random() < .5)
for _ in range(16):                              # khe phun bọt khí dưới đáy
    x, y = pick(top); data['vents'].append(dict(x=round(x/U, 3), y=round(up(y/U), 3)))

# ---------------------------------------------------------------- hiệu ứng
bub = Image.new('RGBA', (64, 64)); g = ImageDraw.Draw(bub)
g.ellipse([4, 4, 59, 59], fill=(130, 215, 250, 60), outline=(218, 246, 255, 235), width=5)
g.ellipse([17, 14, 28, 24], fill=(255, 255, 255, 230))
save(bub, 'bubble')
dot = Image.new('RGBA', (16, 16)); ImageDraw.Draw(dot).ellipse([3, 3, 12, 12], fill=(205, 240, 248, 255))
save(dot.filter(ImageFilter.GaussianBlur(1)), 'mote')
yy, xx = np.mgrid[0:512, 0:128].astype(np.float32)
a = np.exp(-((xx - 64)/(16 + yy/22))**2)*np.clip(1 - yy/512, 0, 1)**1.3*np.clip(yy/40, 0, 1)*150
save(Image.fromarray(np.dstack([np.full(a.shape, 170), np.full(a.shape, 235), np.full(a.shape, 255), a]).astype(np.uint8), 'RGBA'), 'ray')
for i in range(F.TAIL): save(F.fish_sprite('far', i).resize((48, 28), Image.LANCZOS), f'fish_{i}')

def chest(opened):
    """Rương gỗ đai đồng bám hà."""
    s = 4; im = Image.new('RGBA', (128*s, 128*s)); g = ImageDraw.Draw(im)
    wood, dark, gold = (112, 76, 48), (60, 40, 28), (214, 170, 72)
    def box(x0, y0, x1, y1, fill, rad=4): g.rounded_rectangle([x0*s, y0*s, x1*s, y1*s], radius=rad*s, fill=fill, outline=(26, 18, 14), width=2*s)
    if opened:
        box(14, 28, 114, 58, dark, 14); box(20, 34, 108, 54, (86, 58, 40))
        g.ellipse([22*s, 48*s, 106*s, 76*s], fill=(255, 226, 120))
        q = random.Random(3)
        for _ in range(34):
            x, y = q.uniform(28, 100), q.uniform(56, 68)
            g.ellipse([(x-5)*s, (y-3)*s, (x+5)*s, (y+3)*s], fill=gold, outline=(140, 100, 30), width=s)
    else:
        g.pieslice([14*s, 30*s, 114*s, 90*s], 180, 360, fill=wood, outline=(26, 18, 14), width=2*s)
    box(14, 60, 114, 112, wood)
    for y in (72, 85, 98): g.line([16*s, y*s, 112*s, y*s], fill=dark, width=s*2)
    for x in (28, 92):
        box(x, 60, x + 10, 112, gold, 2)
        if not opened: g.arc([x*s, 30*s, (x+10)*s, 90*s], 180, 360, fill=gold, width=8*s)
    box(14, 58, 114, 66, gold, 3)
    if not opened: box(55, 60, 73, 80, gold); g.ellipse([61*s, 66*s, 67*s, 72*s], fill=(40, 26, 16))
    q = random.Random(8)
    for _ in range(26):
        x, y, z = q.uniform(18, 110), q.uniform(100, 110), q.uniform(1.5, 4)
        g.ellipse([(x-z)*s, (y-z)*s, (x+z)*s, (y+z)*s], fill=(120, 136, 112), outline=(60, 70, 58), width=s)
    return im.resize((128, 128), Image.LANCZOS)
save(chest(False), 'chest_closed'); save(chest(True), 'chest_open')

def point(x, y_down): return dict(x=round(x, 3), y=round(up(y_down), 3))
data['points'] = dict(
    station=point(8.5, Z.FLOOR_A), spawn=point(13.6, Z.FLOOR_A - 3.2),
    chest=point(43.5, Z.rock_floor(mask, 43.5, 22) + .1), oxygen=point(60, Z.rock_floor(mask, 60, 11) + .05),
    current=point(50, 11), hintMove=point(17, 11), hintChest=point(39, 17), hintDash=point(45.5, 11),
    hintOxygen=point(56.5, 12), exit=point(72, 12.6))
json.dump(data, open(os.path.join(OUT, 'zone1.json'), 'w'), separators=(',', ':'))
print('walls', len(data['walls']), 'points', sum(len(w['points']) for w in data['walls']), 'decor', len(data['decor']))
