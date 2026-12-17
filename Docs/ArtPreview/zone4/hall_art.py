"""Các lớp nền trong lâu đài người cá (dùng bởi export.py). Chỉ định nghĩa hàm và ảnh lớp, không tự xuất file."""
import sys, os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

W, H = 1280, 720
FLOOR = 612
rng = np.random.default_rng(4)

def vgrad(w, h, top, bot):
    t = np.linspace(0, 1, h)[:, None, None]
    a = np.array(top, np.float32)*(1 - t) + np.array(bot, np.float32)*t
    return np.repeat(a, w, 1)

def glow(w, h, cx, cy, r, col, power=2.0, amp=1.0):
    Y, X = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.clip(1 - np.hypot(X - cx, Y - cy)/r, 0, 1)**power*amp
    out = np.zeros((h, w, 4), np.float32); out[..., :3] = col; out[..., 3] = np.clip(d, 0, 1)*255
    return Image.fromarray(out.astype(np.uint8), 'RGBA')

def tiled(img, off, h=H):
    out = Image.new('RGBA', (W, h), (0, 0, 0, 0)); pw = img.width
    x = -(int(off) % pw)
    while x < W:
        out.alpha_composite(img, (x, 0)); x += pw
    return out

def over(cv, layer):
    cv.paste(layer.convert('RGB'), (0, 0), layer.split()[3])
def add(cv, layer, k=1.0):
    a = layer.split()[3].point(lambda v: int(v*k))
    prem = ImageChops.multiply(layer.convert('RGB'), Image.merge('RGB', (a, a, a)))
    cv.paste(ImageChops.add(cv, prem), (0, 0))

def shade(c, k): return tuple(int(max(0, min(255, v*k))) for v in c)

# ---------------------------------------------------------------- tường sau (parallax .06): gạch + cửa sổ nhọn có hoa văn
def make_wall():
    P = 480
    a = vgrad(P, H, (6, 18, 28), (16, 44, 54))
    # gạch
    for row in range(0, FLOOR, 36):
        for col in range(-72, P + 72, 72):
            x = col + (36 if (row//36) % 2 else 0)
            tone = rng.uniform(.82, 1.12)
            a[row:row + 36, max(0, x):max(0, x + 72)] *= tone
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGB').convert('RGBA')
    d = ImageDraw.Draw(img)
    for row in range(0, FLOOR, 36):
        d.line([(0, row), (P, row)], fill=(4, 12, 18, 120), width=2)
        for col in range(-72, P + 72, 72):
            x = col + (36 if (row//36) % 2 else 0); d.line([(x, row), (x, row + 36)], fill=(4, 12, 18, 100), width=2)
    # cửa sổ nhọn
    cx, wd, top, bot = P//2, 100, 210, 580
    pts = [(cx - wd, bot), (cx - wd, top + 120)]
    for i in range(0, 21):
        t = i/20; ang = math.radians(180 - t*90)
        pts.append((cx - wd + (wd + 0)*(1 - math.cos(math.radians(t*60)))*0 + wd*(1 - math.cos(t*math.pi/3)) * 1.0, top + 120 - 150*math.sin(t*math.pi/2)*0 - 120*math.sin(t*math.pi/3)*1.15))
    pts = [(cx - wd, bot), (cx - wd, top + 110), (cx - wd*.7, top + 55), (cx - wd*.3, top + 14), (cx, top - 14), (cx + wd*.3, top + 14), (cx + wd*.7, top + 55), (cx + wd, top + 110), (cx + wd, bot)]
    m = Image.new('L', (P, H), 0); ImageDraw.Draw(m).polygon(pts, fill=255)
    gl = vgrad(P, H, (30, 140, 150), (120, 240, 225))
    Y, X = np.mgrid[0:H, 0:P].astype(np.float32)
    gl *= (.7 + .5*np.clip(1 - np.hypot((X - cx)/110, (Y - (top + 160))/220), 0, 1))[..., None]
    win = Image.fromarray(np.clip(gl, 0, 255).astype(np.uint8), 'RGB').convert('RGBA'); win.putalpha(m)
    img.alpha_composite(win)
    d = ImageDraw.Draw(img)
    for x in (cx - wd*.5, cx, cx + wd*.5): d.line([(x, top + 40 if abs(x - cx) < 1 else top + 110), (x, bot)], fill=(18, 36, 40, 255), width=6)
    for y in (top + 190, top + 300, top + 410): d.line([(cx - wd, y), (cx + wd, y)], fill=(18, 36, 40, 255), width=6)
    d.ellipse([cx - 34, top + 56, cx + 34, top + 124], outline=(18, 36, 40, 255), width=6)     # hoa hồng nhỏ
    for k in range(8):
        a_ = k*math.pi/4; d.line([(cx, top + 90), (cx + 34*math.cos(a_), top + 90 + 34*math.sin(a_))], fill=(18, 36, 40, 255), width=4)
    d.line(pts + [pts[0]], fill=(54, 84, 88, 255), width=14, joint='curve')           # khung đá
    d.line(pts + [pts[0]], fill=(86, 128, 128, 255), width=3, joint='curve')
    d.rectangle([cx - wd - 20, bot, cx + wd + 20, bot + 18], fill=(48, 74, 78, 255))  # bệ cửa
    return img, cx, top, bot

# ---------------------------------------------------------------- hàng cột xa + vòm (parallax .22)
def make_colonnade():
    P = 320
    img = Image.new('RGBA', (P, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    col = (22, 44, 50, 255)
    for k in range(2):
        x = 80 + k*0
    x = P//2
    d.rectangle([x - 28, 150, x + 28, FLOOR], fill=col)
    d.rectangle([x - 38, 140, x + 38, 166], fill=shade(col, 1.2)); d.rectangle([x - 36, FLOOR - 30, x + 36, FLOOR], fill=shade(col, 1.15))
    for fx in (-14, 0, 14): d.line([(x + fx, 170), (x + fx, FLOOR - 34)], fill=shade(col, .7), width=3)
    # vòm nhọn nối hai cột kề nhau
    for sg in (-1, 1):
        pts = [(x + sg*38, 142)]
        for i in range(1, 25):
            t = i/24; pts.append((x + sg*(38 + (P/2 - 38)*t), 142 - 78*math.sin(t*math.pi/2)**.8*(1 - t*.1)))
        d.line(pts, fill=shade(col, 1.15), width=14, joint='curve')
    # sương mù dưới chân, sáng dần
    haze = glow(P, H, P/2, FLOOR + 30, 300, (60, 150, 150), 1.6, .55)
    img.alpha_composite(haze)
    return img

# ---------------------------------------------------------------- đèn chùm san hô + ngọc trai (lắc)
def make_chandelier():
    import chand_bg
    return chand_bg.make()

def make_chandelier_old():
    w, h = 360, 470
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    cx = w//2; metal = (58, 92, 96, 255)
    d.line([(cx, 0), (cx, 190)], fill=(40, 62, 66, 255), width=6)
    for y in range(8, 180, 20): d.ellipse([cx - 5, y, cx + 5, y + 14], outline=(88, 128, 128, 255), width=3)
    d.ellipse([cx - 120, 200, cx + 120, 260], outline=metal, width=10)
    d.arc([cx - 120, 200, cx + 120, 260], 0, 180, fill=(110, 160, 156, 255), width=3)
    for k in range(-3, 4):    # tay uốn cong lên cổ
        x = cx + k*38; d.line([(cx, 190), (x, 214 + 18*math.sin(abs(k)))], fill=metal, width=5)
    d.polygon([(cx - 22, 262), (cx + 22, 262), (cx + 6, 320), (cx - 6, 320)], fill=metal)
    d.ellipse([cx - 14, 316, cx + 14, 346], fill=(100, 150, 146, 255))
    d.polygon([(cx - 10, 340), (cx + 10, 340), (cx, 400)], fill=metal)
    for k in range(-3, 4):    # ngọc trai phát sáng trên vành
        x = cx + k*37; y = 218 + 20*(1 - (abs(k)/3.4)**2)*0 + 12*(abs(k) == 0)
        yy = 205 + 26*(1 - abs(k)/3.5)
        d.line([(x, yy + 8), (x, yy - 22)], fill=metal, width=4)
        d.ellipse([x - 11, yy - 36, x + 11, yy - 14], fill=(215, 255, 248, 255))
    return img

def make_chandelier_glow():
    g = Image.new('RGBA', (360, 470), (0, 0, 0, 0))
    for k in range(-3, 4):
        x = 180 + k*37; yy = 205 + 26*(1 - abs(k)/3.5) - 25
        g.alpha_composite(glow(360, 470, x, yy, 90, (110, 240, 220), 2.0, .9))
    g.alpha_composite(glow(360, 470, 180, 230, 260, (90, 220, 210), 2.4, .4))
    return g

def make_banner():
    w, h = 150, 420
    img = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rectangle([4, 0, w - 4, 14], fill=(70, 98, 100, 255)); d.ellipse([0, 2, 18, 20], fill=(100, 140, 136, 255)); d.ellipse([w - 18, 2, w, 20], fill=(100, 140, 136, 255))
    cloth = [(14, 14), (w - 14, 14), (w - 14, h - 70), (w//2, h - 20), (14, h - 70)]
    d.polygon(cloth, fill=(66, 38, 108, 255))
    d.polygon([(22, 20), (w - 22, 20), (w - 22, h - 80), (w//2, h - 38), (22, h - 80)], outline=(70, 190, 180, 255))
    for i in range(0, h, 6):       # nếp vải
        d.line([(14, 14 + i*0), (14, 14)], fill=(0, 0, 0, 0))
    a = np.array(img).astype(np.float32)
    f = np.arange(w)[None, :]
    a[..., :3] *= (.78 + .22*np.sin(f/6.0))[..., None]
    img = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(img)
    cx = w//2; gold = (120, 235, 215, 255)       # huy hiệu đinh ba + vỏ sò
    d.line([(cx, 110), (cx, 300)], fill=gold, width=6)
    d.arc([cx - 32, 130, cx + 32, 214], 0, 180, fill=gold, width=6)
    for x in (cx - 32, cx + 32): d.polygon([(x - 5, 172), (x + 5, 172), (x, 126)], fill=gold)
    d.polygon([(cx - 6, 128), (cx + 6, 128), (cx, 92)], fill=gold)
    d.pieslice([cx - 30, 300, cx + 30, 350], 200, 340, fill=gold)
    return img

# ---------------------------------------------------------------- cột gần (parallax .8)
def make_pillars():
    P = 1280
    img = Image.new('RGBA', (P, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for (cx, wd, tone) in ((210, 64, 1.0), (880, 40, .8)):
        c = shade((12, 24, 30), tone) + (255,)
        d.rectangle([cx - wd, 0, cx + wd, FLOOR], fill=c)
        d.rectangle([cx - wd - 18, 0, cx + wd + 18, 56], fill=shade(c, 1.35)); d.rectangle([cx - wd - 10, 56, cx + wd + 10, 76], fill=shade(c, 1.15))
        d.rectangle([cx - wd - 18, FLOOR - 46, cx + wd + 18, FLOOR], fill=shade(c, 1.35)); d.rectangle([cx - wd - 10, FLOOR - 66, cx + wd + 10, FLOOR - 46], fill=shade(c, 1.15))
        for fx in np.linspace(-wd + 14, wd - 14, 5): d.line([(cx + fx, 80), (cx + fx, FLOOR - 70)], fill=shade(c, .6), width=4)
        d.line([(cx + wd - 3, 0), (cx + wd - 3, FLOOR)], fill=(50, 150, 150, 200), width=4)    # ánh sáng teal bên phải
        for k in range(6):                                                                     # rêu / rong tím rủ
            x = cx - wd + rng.uniform(8, 2*wd - 8); y0 = FLOOR - 70 - rng.uniform(0, 230)
            d.line([(x, y0), (x + rng.uniform(-8, 8), y0 + rng.uniform(40, 120))], fill=(54, 44, 96, 255), width=5)
    return img

def make_foreground():
    P = 2400
    img = Image.new('RGBA', (P, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for cx, wd in ((300, 62), (1500, 46)):
        d.rectangle([cx - wd, 0, cx + wd, H], fill=(3, 7, 10, 245))
    for k in range(22):       # rong tím rủ từ trần
        x = rng.uniform(0, P); L = rng.uniform(120, 340)
        pts = [(x + math.sin(i*.5 + k)*9, i*L/12) for i in range(13)]
        d.line(pts, fill=(34, 24, 66, 255), width=int(rng.uniform(6, 12)), joint='curve')
    return img.filter(ImageFilter.GaussianBlur(5))

def make_floor():
    P = 256
    img = Image.new('RGBA', (P, H - FLOOR), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    hh = H - FLOOR
    d.rectangle([0, 0, P, hh], fill=(40, 62, 66, 255))
    d.rectangle([0, 0, P, 16], fill=(96, 136, 134, 255)); d.line([(0, 16), (P, 16)], fill=(14, 28, 32, 255), width=3)
    d.line([(0, 0), (P, 0)], fill=(150, 200, 190, 255), width=2)
    for y, off in ((16, 0), (62, 64)):
        for x in range(-128, P + 128, 128): d.line([(x + off, y), (x + off, y + 46)], fill=(14, 28, 32, 255), width=3)
    d.line([(0, 62), (P, 62)], fill=(14, 28, 32, 255), width=3)
    a = np.array(img).astype(np.float32); a[..., :3] *= (1 - np.linspace(0, .55, hh))[:, None, None]
    out = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')
    return out

WALL, WCX, WTOP, WBOT = make_wall()
COLON = make_colonnade(); CHAND = make_chandelier(); CGLOW = make_chandelier_glow(); BANNER = make_banner()
PIL_ = make_pillars(); FORE = make_foreground(); FLR = make_floor()
VIG = np.zeros((H, W), np.float32)
Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
VIG = np.clip(1.15 - ((X - W/2)/(W*.62))**2 - ((Y - H/2)/(H*.78))**2, .35, 1)
# hạt bụi/bong bóng: (x, y, độ sâu, kích thước, pha)
MOTES = [(rng.uniform(0, 2560), rng.uniform(0, H), d_, rng.uniform(1.2, 3.2)*(1 + d_*.6), rng.uniform(0, 6.28)) for d_ in (.3, .5, .8, 1.25) for _ in range(34)]

def shafts(t, cam):
    """chùm sáng chéo từ cửa sổ xuống sàn (cùng parallax với tường)"""
    lay = Image.new('RGBA', (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    off = -(cam*.06 % 480)
    x = off + WCX - 480
    while x < W + 480:
        pul = .75 + .25*math.sin(t*1.3 + x*.01)
        for (x0, x1, dx) in ((-70, 40, 150), (10, 90, 210), (-90, -30, 80)):
            poly = [(x + x0, WTOP + 120), (x + x1, WTOP + 120), (x + x1 + dx + 120, FLOOR), (x + x0 + dx, FLOOR)]
            d.polygon(poly, fill=(120, 240, 225, int(30*pul)))
        x += 480
    lay = lay.filter(ImageFilter.GaussianBlur(14))
    return lay
