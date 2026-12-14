"""Phác thảo Khu 1 bằng đá mẫu 3 (hang tự nhiên, không ô vuông). Chạy: python zone.py"""
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import terrain as T
import sys
sys.path.append(__file__.replace('zone.py', ''))
import bg as B
import detail as D
import ship3d as S3

U = 56                                    # pixel mỗi unit
GW, GH = 76, 27
W, H = GW*U, GH*U
T.U, T.W, T.H = U, W, H
ART = T.ART
FLOOR_A = 15.0                            # sàn phẳng của khu an toàn

# Khoang nước: elip (cx, cy, rx, ry) và hành lang (các điểm, bán kính)
ELLIPSES = [(8.5, 10.5, 8.2, 6.6),                                      # 1 khoang trạm
            (25, 10, 9.5, 7.2), (33, 9, 10, 6.5), (40, 11.5, 8, 7.0),   # 2 khoảng rộng tập WASD
            (41, 22.6, 7.6, 3.6),                                       # 3 hốc rương phía dưới
            (59.5, 11, 6.8, 6.2)]                                       # 5 khoang oxi
TUNNELS = [([(14, 11), (19, 10)], 3.6),
           ([(38, 15), (36.5, 19), (38, 22)], 2.3),                     # đường xuống
           ([(45.5, 11), (55, 11)], 1.55),                              # 4 khe dash
           ([(64, 11), (70, 13), (77, 12.5)], 2.6)]                     # lối ra
ISLANDS = [(26.5, 9.2, 1.9, 1.3), (33.8, 13.6, 2.4, 1.5), (22.5, 16.0, 1.6, 1.4)]   # mỏm đá để bơi vòng

def water_mask():
    im = Image.new('L', (W, H), 0); d = ImageDraw.Draw(im)
    for cx, cy, rx, ry in ELLIPSES: d.ellipse([(cx-rx)*U, (cy-ry)*U, (cx+rx)*U, (cy+ry)*U], fill=255)
    for pts, r in TUNNELS:
        for (ax, ay), (bx, by) in zip(pts, pts[1:]):
            n = int(math.hypot(bx-ax, by-ay)*6) + 2
            for k in range(n + 1):
                x, y = ax + (bx-ax)*k/n, ay + (by-ay)*k/n
                d.ellipse([(x-r)*U, (y-r)*U, (x+r)*U, (y+r)*U], fill=255)
    for cx, cy, rx, ry in ISLANDS: d.ellipse([(cx-rx)*U, (cy-ry)*U, (cx+rx)*U, (cy+ry)*U], fill=0)
    return np.asarray(im, np.float32)/255

def build_rock(shade=True):
    Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
    big = lambda s: (T.fbm(W, H, 2.4*U, s, 4) - .5)
    dx = big(5)*1.9*U + (T.fbm(W, H, .55*U, 6, 3) - .5)*.7*U
    dy = big(7)*1.9*U + (T.fbm(W, H, .55*U, 8, 3) - .5)*.7*U
    calm = ((X > 44.5*U) & (X < 56*U) & (np.abs(Y - 11*U) < 3*U))       # khe dash giữ đúng bề rộng
    dx = np.where(calm, dx*.3, dx); dy = np.where(calm, dy*.3, dy)
    base = water_mask()
    ix = np.clip(X + dx, 0, W - 1).astype(int); iy = np.clip(Y + dy, 0, H - 1).astype(int)
    water = base[iy, ix] > .5
    # khu an toàn: sàn phẳng, đúng cao độ
    st = (X > 2.2*U) & (X < 15*U)
    water = np.where(st & (Y >= FLOOR_A*U), False, water)
    water = np.where(st & (Y < FLOOR_A*U) & (Y > 8*U), True, water)
    # chỗ nối sang Khu 2: ống thẳng đúng bằng đầu vào của Khu 2
    wx_ = X/U
    mid_ = 12.5 + .45*np.sin(wx_*.9) + .2*np.sin(wx_*2.7)
    half_ = 2.5 + .45*np.sin(wx_*1.7 + 1.3) + .2*np.sin(wx_*4.3)
    water = np.where(X > 73*U, np.abs(Y/U - mid_) < half_, water).astype(bool)
    mask = ~water
    flat = st & (np.abs(Y - FLOOR_A*U) < .6*U)
    if not shade: return None, mask
    wx = (T.fbm(W, H, .7*U, 25) - .5)*.45*U; wy = (T.fbm(W, H, .7*U, 35) - .5)*.45*U
    return T.shade_rock(mask, flat, 3, 37, X, Y, X + wx, Y + wy), mask

def floor_under(mask, x0, x1):
    """Cao độ đáy thật (bỏ qua mỏm đá lơ lửng) trong đoạn x0..x1: lấy mức khá sâu để chân không hở."""
    levels, thick = [], int(3.2*U)
    for x in np.linspace(x0, x1, 48):
        col = mask[:, int(min(W - 1, max(0, x*U)))]
        y = int(11*U)
        while y < H - thick and not col[y:y + thick].all(): y += 4
        levels.append(y/U)
    return float(np.percentile(levels, 70))

def faded(sprite, fog, k, blur, alpha):
    """Lùi ra lớp sau: pha màu nước, nhoè nhẹ, trong bớt."""
    a = np.array(sprite).astype(np.float32)
    h = np.linspace(.85, 1.15, a.shape[0])[:, None, None]
    a[..., :3] += (np.array(fog, np.float32) - a[..., :3])*np.clip(k*h, 0, .95)
    a[..., 3] *= alpha
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA').filter(ImageFilter.GaussianBlur(blur))

def back_water(mask):
    im = B.water((92, 176, 204), (33, 108, 150), (8, 40, 66), 14, .48, 4).resize((W, H), Image.LANCZOS)
    def stand(sprite, cx, sink):
        """Đứng trên đáy: chân vùi xuống dưới mặt đá, đá vẽ đè lên sau."""
        half = sprite.width/U*.3
        base = floor_under(mask, cx - half, cx + half) + sink
        x, y = int(cx*U - sprite.width/2), int(base*U - sprite.height)
        im.alpha_composite(sprite, (max(x, 0), max(y, 0)), (max(-x, 0), max(-y, 0)))
    far, near = (48, 128, 166), (42, 118, 156)
    for i, (x, hei, rad) in enumerate(((3.5, 34, 2.6), (19, 26, 2.4), (31.0, 30, 2.6), (55, 24, 2.6), (68.5, 36, 2.6), (73.5, 20, 2.4))):
        stand(faded(D.ruin(hei, rad, 300 + i, U*.17, arch=i % 3 == 0), far, .7, 1.6, .85), x, .9)
    # (seed, cột gãy, yaw, pitch, cỡ, x, lún)
    for seed, broken, yaw, pitch, size, x, sink in ((3, 2, 24, -5, .086, 8.8, .25), (17, 1, 20, 8, .082, 25.0, .9), (29, 0, -22, -10, .072, 62.0, .5)):
        ship = S3.galleon(seed, broken_mast=broken).render(yaw, -6, pitch, U*size*2)
        ship = ship.resize((ship.width//2, ship.height//2), Image.LANCZOS)
        stand(faded(ship, near, .56, 1.3, .9), x, sink)
    d = ImageDraw.Draw(im); r = random.Random(12)
    for _ in range(420):                       # bụi nước
        x, y, sz = r.random()*W, r.random()*H, r.choice((1, 1.5, 2))
        d.ellipse([x - sz, y - sz, x + sz, y + sz], fill=(150, 215, 232, 255))
    return im

K = U/135
def surfaces(mask):
    top = np.zeros_like(mask); bot = np.zeros_like(mask)
    top[1:] = mask[1:] & ~mask[:-1]; bot[:-1] = mask[:-1] & ~mask[1:]
    return np.argwhere(top), np.argwhere(bot)

def plants(mask):
    r = random.Random(5); top, bot = surfaces(mask)
    back = Image.new('RGBA', (W, H)); front = Image.new('RGBA', (W, H))
    b, f = ImageDraw.Draw(back), ImageDraw.Draw(front)
    greens = [(58, 128, 66), (96, 150, 62), (42, 106, 82), (128, 154, 70)]
    def ok(x, y): return not (x < 16*U and y > 8*U) and not (44*U < x < 57*U and 7*U < y < 15*U)
    def pick(arr):
        while True:
            y, x = arr[r.randrange(len(arr))]
            if ok(x, y): return int(x), int(y)
    def blade(d, x, y, h, col, down=False):
        ph, amp, s = r.uniform(0, 6), r.uniform(8, 24)*K, (1 if down else -1)
        pts = [(x + math.sin(k/3.2 + ph)*amp*k/10, y + s*h*k/10) for k in range(11)]
        for k in range(10): d.line(pts[k:k+2], fill=col, width=max(2, int(13*K*(1 - k/11))))
    def vine(d, x, y, h, col):
        ph = r.uniform(0, 6); pts = [(x + 10*K*math.sin(k*.6 + ph), y + h*k/10) for k in range(11)]
        d.line(pts, fill=col, width=max(2, int(5*K)))
        for k in range(1, 10):
            px, py = pts[k]; side = 1 if k % 2 else -1; s = r.uniform(16, 30)*K*(1 - k/16)
            d.polygon([(px, py), (px + side*s, py + s*.15), (px + side*s*1.35, py + s*.95), (px + side*s*.25, py + s*.6)], fill=col)
    for _ in range(330):
        x, y = pick(top); blade(b if r.random() < .7 else f, x, y + 8, U*r.uniform(.3, 1.5)*r.random()**.4, r.choice(greens))
    for _ in range(190):
        x, y = pick(bot); vine(b if r.random() < .6 else f, x, y - 8, U*r.uniform(.25, 1.3)*r.random()**.6, r.choice(greens[:3]))
    old = T.U; T.U = U
    for _ in range(12):
        x, y = pick(top); T.coral(b, x, y + 8, r.uniform(.5, 1.0)*U, r.choice(((196, 98, 92), (206, 120, 74), (150, 92, 150))), r)
    for _ in range(170):
        x, y = pick(top); s = r.uniform(5, 14)
        T.pebble(f, x, y + r.uniform(3, 20), s, T.mix(T.PAL[3]['mid'], T.PAL[3]['light'], r.random()), r)
    for _ in range(9):
        x, y = pick(top); T.star(f, x, y + r.uniform(10, 24), r.uniform(.2, .34)*U, r.choice(((232, 112, 72), (214, 84, 110), (236, 172, 70))))
    return back, front

def put(im, sprite, cx, bottom):
    x, y = int(cx*U - sprite.width/2), int(bottom*U - sprite.height)
    im.alpha_composite(sprite, (max(x, 0), max(y, 0)), (max(-x, 0), max(-y, 0)))

def art(path, ppu, scale=1.0):
    s = Image.open(ART + path).convert('RGBA'); k = U/ppu*scale
    return s.resize((max(1, int(s.width*k)), max(1, int(s.height*k))), Image.LANCZOS)

def rock_floor(mask, x, ytop):
    col = mask[int(ytop*U):, int(x*U)]
    return ytop + np.argmax(col)/U

def build():
    rock, mask = build_rock()
    back, front = plants(mask)
    im = back_water(mask); im.alpha_composite(back); im.alpha_composite(rock)
    st = art('Environment/Station/station_body.png', 183.33, .95); sh = art('Environment/Station/station_shield.png', 183.33, .95)
    sh = sh.crop((0, 0, sh.width, sh.height - int(.55*U)))
    put(im, st, 8.5, FLOOR_A + .05); put(im, sh, 8.5, FLOOR_A)
    put(im, art('Interactables/chest_closed.png', 128, 1.15), 43.5, rock_floor(mask, 43.5, 22) + .15)
    put(im, art('Environment/OxygenClam/oxy_clam_ready_00.png', 150, 1.0), 60, rock_floor(mask, 60, 11) + .15)
    fx = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(fx); r = random.Random(9)
    for _ in range(190):                      # dòng nước bọt khí đẩy ngược ở khe dash
        u = r.random(); x = (43 + u*11.5)*U; spread = 1 + max(0, (46 - x/U)/2.5)
        y = (11 + r.uniform(-1.05, 1.05)*spread)*U; s = r.choice((2, 3, 4, 6, 8)); a = int(235*min(1, (x/U - 43)/2.5))
        d.line([x + s, y, x + s + r.uniform(16, 50), y], fill=(190, 235, 255, a//3), width=3)
        d.ellipse([x - s, y - s, x + s, y + s], outline=(214, 246, 255, a), fill=(130, 215, 250, a//4), width=2)
    im.alpha_composite(fx); im.alpha_composite(front)
    diver = art('Characters/PlayerBasicSuit/player_basic_swim_00.png', 180)
    im.alpha_composite(diver, (int(14.2*U), int(9.3*U)))
    return im

MAIN = [(16.5, 11), (21, 9), (26, 12.6), (31, 9.5), (37, 10), (39.5, 13.5), (44, 11), (47, 11), (54.5, 11), (60, 12), (65, 11.3), (70, 13), (74, 12.6)]
SIDE = [(39.5, 13.5), (37.5, 16.5), (36.8, 19.5), (39, 22), (43, 22.6)]
MARKS = [(1, 8.5, 6.2), (2, 29, 5.4), (3, 47, 22), (4, 50, 8), (5, 60, 7.4), (6, 72.5, 9.8)]
LEGEND = ['1  Trạm A: khu an toàn, chỉ đây mới có sàn phẳng. Gợi ý "WASD"',
          '2  Khoảng rộng: bơi tự do, lượn quanh các mỏm đá để quen WASD',
          '3  Hốc rương: lặn xuống theo đường vàng, mở rương (E) rồi bơi lên',
          '4  Khe dash: nước đẩy ngược, bấm Space mới qua',
          '5  Khoang trai oxi: nạp oxi sau khi qua khe',
          '6  Lối ra sang Khu 2']

def dashed(d, pts, col):
    carry = 0
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        L = math.hypot(bx-ax, by-ay)*U; n = max(1, int(L//30))
        for k in range(n):
            u0, u1 = k/n, (k + .6)/n
            d.line([((ax+(bx-ax)*u0)*U, (ay+(by-ay)*u0)*U), ((ax+(bx-ax)*u1)*U, (ay+(by-ay)*u1)*U)], fill=col, width=7)
        a = math.atan2(by-ay, bx-ax); mx, my = (ax+bx)/2*U, (ay+by)/2*U
        d.polygon([(mx + 18*math.cos(a + t), my + 18*math.sin(a + t)) for t in (0, 2.5, -2.5)], fill=col)

if __name__ == '__main__':
    m = build(); m.convert('RGB').save('zone_clean.png')
    d = ImageDraw.Draw(m)
    dashed(d, MAIN, (140, 255, 150, 255)); dashed(d, SIDE, (255, 222, 80, 255))
    big = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 52)
    for n, x, y in MARKS:
        d.ellipse([x*U-38, y*U-38, x*U+38, y*U+38], fill=(255, 214, 70, 255), outline=(30, 24, 10, 255), width=5)
        d.text((x*U, y*U - 3), str(n), fill=(30, 24, 10), font=big, anchor='mm')
    sheet = Image.new('RGB', (W, H + 250), (10, 18, 28)); sheet.paste(m, (0, 0)); s = ImageDraw.Draw(sheet)
    body = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 52)
    for i, t in enumerate(LEGEND):
        s.text((40 + (i//3)*W//2, H + 24 + (i % 3)*72), t, fill=(235, 242, 250), font=body)
    sheet.resize((sheet.width//2, sheet.height//2), Image.LANCZOS).save('zone_draft.png')
