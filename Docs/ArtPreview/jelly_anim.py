"""Chuyển động sứa tím từ concept trong GDD (word/media/image9.gif). Chạy: python jelly_anim.py <ảnh> <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FW, FH = 236, 232
OFF = ((FW - 116)//2, (FH - 175)//2)
CX, HEM = 72.0, 48.0                         # trục chuông và mép chuông (tọa độ hình gốc)
N = 16

def load(p): return np.array(Image.open(p).convert('RGBA')).astype(np.float32)

def smooth01(a, b, v):
    t = np.clip((v - a)/(b - a), 0, 1); return t*t*(3 - 2*t)

def warp(src, *, squeeze=0.0, lag_squeeze=0.0, wave=0.0, phase=0.0, trail=0.0, tilt=0.0, dx=0.0, dy=0.0, stretch=0.0, spread=0.0):
    h, w = src.shape[:2]
    yy, xx = np.mgrid[0:FH, 0:FW].astype(np.float32)
    x, y = xx - OFF[0] + .5 - dx, yy - OFF[1] + .5 - dy
    a = math.radians(-tilt); rx, ry = x - CX, y - 60
    x, y = CX + rx*math.cos(a) - ry*math.sin(a), 60 + rx*math.sin(a) + ry*math.cos(a)
    bell = 1 - smooth01(HEM - 8, HEM + 14, y)            # 1 = vòm chuông
    t = np.clip((y - HEM)/120, 0, None)                  # 0 ở mép chuông, ~1 ở ngọn xúc tu
    # chuông co: hẹp ngang, cao lên; xúc tu khép theo trễ một nhịp
    kx = (1 - squeeze*bell) * (1 - lag_squeeze*(1 - bell)*np.clip(1 - t*.4, 0, 1)) * (1 + spread*t)
    ky = (1 + squeeze*.55)*bell + (1 + stretch)*(1 - bell)
    y = HEM + (y - HEM)/ky
    x = CX + (x - CX)/kx
    x = x - wave*t**1.25*np.sin(phase - y/17) - wave*.45*t*np.sin(phase*1 - y/9 + x/23) - trail*t**1.6
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    ok = (ix >= 0) & (ix < w) & (iy >= 0) & (iy < h)
    out = np.zeros((FH, FW, 4), np.float32)
    out[ok] = src[iy[ok], ix[ok]]
    return out

def glow(a, k):
    """Đốm và gân xanh lục sáng lên, kèm quầng."""
    g = (a[..., 1] > 105) & (a[..., 1] > a[..., 0]*.98) & (a[..., 1] > a[..., 2]*1.05) & (a[..., 3] > 0)
    a = a.copy()
    a[g, :3] += (np.array((220, 255, 130), np.float32) - a[g, :3])*k
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')
    halo = Image.new('RGBA', im.size, (150, 255, 90, 0))
    halo.putalpha(Image.fromarray((g*255*min(1, k*1.2)).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)))
    out = halo; out.alpha_composite(im)
    return out

def aura(im, col, alpha, r=6):
    l = Image.new('RGBA', im.size, col + (0,))
    l.putalpha(im.getchannel('A').filter(ImageFilter.GaussianBlur(r)).point(lambda v: int(v*alpha)))
    l.alpha_composite(im)
    return l

def bubble(d, x, y, r, al):
    d.ellipse([x-r, y-r, x+r, y+r], outline=(176, 236, 252, al), fill=(120, 214, 240, al//5))

def pulse(src, i):                            # 1: bơm đẩy - co mạnh, vọt lên rồi buông trôi xuống
    p = i/N; ph = math.tau*p
    s = math.sin(math.pi*min(1, p/.35))**2 if p < .35 else -.35*math.sin(math.pi*(p - .35)/.65)
    lag = math.sin(math.pi*min(1, max(0, p - .12)/.45))**2
    rise = -16*(1 - math.cos(math.pi*min(1, p/.45)))/2 + 16*(max(0, p - .45)/.55)
    a = warp(src, squeeze=.24*s, lag_squeeze=.28*lag, wave=4.5, phase=ph, dy=rise + 4, stretch=.12*lag - .04*max(0, -s))
    im = aura(glow(a, .25 + .65*max(0, s)), (120, 130, 255), .35 + .35*max(0, s))
    l = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(l); rnd = random.Random(3)
    for k in range(9):
        t = (p - .12 - rnd.random()*.15) % 1
        bubble(d, OFF[0] + CX + rnd.uniform(-20, 20), OFF[1] + 100 + 110*t + rise, rnd.choice((1.5, 2, 3)), int(220*(1 - t)))
    l.alpha_composite(im)
    return l

def glide(src, i):                            # 2: lượn ngang - nghiêng người, xúc tu quét về sau
    p = i/N; ph = math.tau*p
    s = math.sin(ph)
    a = warp(src, squeeze=.11*max(0, s), lag_squeeze=.12*max(0, math.sin(ph - .9)), wave=8, phase=ph*1,
             trail=-34 - 9*math.sin(ph - 1.2), tilt=20 + 4*math.sin(ph - .4), dy=4*math.sin(ph - 1.4), dx=10)
    im = aura(glow(a, .35 + .3*max(0, s)), (130, 120, 255), .32)
    l = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(l); rnd = random.Random(8)
    for k in range(7):
        t = (p + rnd.random()) % 1
        y = rnd.uniform(40, 200)
        x = 90 - 90*t
        d.line([(x, y), (x + 16*(1 - t), y)], fill=(170, 220, 255, int(150*(1 - t))), width=1)
    l.alpha_composite(im)
    return l

def ghost(src, i):                            # 3: lơ lửng ma mị - đung đưa chậm, xoè rộng, phát sáng
    p = i/N; ph = math.tau*p
    s = math.sin(ph)
    a = warp(src, squeeze=.09*s, lag_squeeze=-.06*math.sin(ph - 1.3), wave=11, phase=ph, spread=.16*math.sin(ph - 1.0),
             dy=7*math.sin(ph - .8), tilt=4*math.sin(ph - 2))
    k = .5 + .5*math.sin(ph*2)
    base = glow(a, .2 + .7*k)
    im = Image.new('RGBA', base.size, (0, 0, 0, 0))
    echo = glow(warp(src, squeeze=.09*math.sin(ph - .9), wave=11, phase=ph - .9, dy=7*math.sin(ph - 1.7), spread=.2), 0)
    echo.putalpha(echo.getchannel('A').point(lambda v: int(v*.25)))
    im.alpha_composite(echo)
    im.alpha_composite(aura(base, (170, 110, 255), .3 + .4*k, 9))
    d = ImageDraw.Draw(im); rnd = random.Random(5)
    for m in range(18):
        t = (p + rnd.random()) % 1
        x = rnd.uniform(30, 170) + 6*math.sin(ph + m); y = 215 - 190*t
        al = int(255*math.sin(math.pi*t))
        col = (190, 255, 130, al) if m % 2 else (200, 170, 255, al)
        d.ellipse([x - 1, y - 1, x + 1, y + 1], fill=col)
    return im

STYLES = (('pulse', '1. Bơm đẩy', pulse, 12), ('glide', '2. Lượn ngang', glide, 12), ('ghost', '3. Lơ lửng ma mị', ghost, 9))

if __name__ == '__main__':
    src = load(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    frames = {k: [fn(src, i) for i in range(N)] for k, _, fn, _ in STYLES}
    for k, fr in frames.items():
        for i, f in enumerate(fr): f.save(os.path.join(out, f'jelly_{k}_{i:02d}.png'))
    F = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 24)
    K, DT = 3, 50                                # phóng 3 lần, 20 khung/giây
    total = 4000//DT
    board = []
    for step in range(total):
        c = Image.new('RGB', (FW*K*3 + 16, FH*K + 46), (90, 140, 170))
        for j, (k, title, _, fps) in enumerate(STYLES):
            bg = Image.new('RGBA', (FW, FH), (10, 32, 54, 255))
            # số vòng nguyên trong 4 giây để GIF lặp khít
            loops = round(4*fps/N)
            bg.alpha_composite(frames[k][int(step*loops*N/total) % N])
            c.paste(bg.resize((FW*K, FH*K), Image.NEAREST).convert('RGB'), (j*(FW*K + 8), 46))
            ImageDraw.Draw(c).text((j*(FW*K + 8) + 14, 8), title, font=F, fill=(255, 255, 255))
        board.append(c)
    board = [b.resize((b.width*2//3, b.height*2//3), Image.LANCZOS) for b in board]
    board[0].save(os.path.join(out, 'jelly_preview.gif'), save_all=True, append_images=board[1:], duration=DT, loop=0)
    board[8].save(os.path.join(out, 'jelly_still.png'))
