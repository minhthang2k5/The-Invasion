"""Khe phun bọt biển biết thở + hơi nóng (lối xuống rương Khu 1). Chạy: python vent_art.py <thư mục Art/Levels/Zone1>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw
import terrain as T

S = 3                                  # vẽ to gấp 3 rồi thu lại
BW, BH = 240*S, 240*S                  # khung; chân ống ở (70, 120), miệng quay sang phải
ANCHOR = (70, 120)
FRAMES = 70

def mix(a, b, k): return tuple(int(x + (y - x)*k) for x, y in zip(a, b))
def canvas(): return Image.new('RGBA', (BW, BH))

def rocky(mask, pal, seed, cell=.34):
    """Khối đá/sinh vật sần sùi theo mặt nạ, tô bằng bộ sinh đá của màn."""
    nu = 130
    T.U, T.W, T.H = nu, BW, BH
    old = T.PAL[3]; T.PAL[3] = dict(old, **pal, cell=cell)
    Y, X = np.mgrid[0:BH, 0:BW].astype(np.float32)
    wx = (T.fbm(BW, BH, .4*nu, seed) - .5)*.2*nu; wy = (T.fbm(BW, BH, .4*nu, seed + 1) - .5)*.2*nu
    im = T.shade_rock(mask, np.zeros_like(mask), 3, seed + 7, X, Y, X + wx, Y + wy)
    T.PAL[3] = old
    return im

def blend_wall(im):
    """Chân ống chìm vào vách."""
    a = np.array(im).astype(np.float32); x = np.arange(BW)[None, :]/S
    a[..., :3] *= (.35 + .65*np.clip((x - 22)/45, 0, 1))[..., None]
    a[..., 3] *= np.clip((x - 14)/26, 0, 1)
    return Image.fromarray(a.astype(np.uint8), 'RGBA')

def tube_mask(tubes, lumps, seed):
    m = Image.new('L', (BW, BH), 0); d = ImageDraw.Draw(m); r = random.Random(seed)
    for (ax, ay), (bx, by), w0, w1, rough in tubes:
        for k in range(30):
            u = k/29; x = (ax + (bx - ax)*u)*S; y = (ay + (by - ay)*u)*S
            rad = (w0 + (w1 - w0)*u)*S*r.uniform(1 - rough, 1 + rough)
            d.ellipse([x - rad, y - rad, x + rad, y + rad], fill=255)
    for x, y, s in lumps: d.ellipse([(x - s)*S, (y - s)*S, (x + s)*S, (y + s)*S], fill=255)
    return np.asarray(m, np.float32) > 127

def ell(d, x, y, rx, ry, **kw): d.ellipse([(x - rx)*S, (y - ry)*S, (x + rx)*S, (y + ry)*S], **kw)

def sponge_base():
    r = random.Random(14)
    tubes = [((48, 122), (142, 120), 34, 29, .06), ((64, 104), (106, 62), 18, 13, .08), ((66, 142), (112, 178), 19, 14, .08), ((54, 98), (70, 62), 12, 9, .1)]
    mask = tube_mask(tubes, [(r.uniform(40, 80), r.uniform(92, 150), r.uniform(10, 18)) for _ in range(10)], 15)
    im = rocky(mask, dict(dark=(52, 18, 58), mid=(138, 60, 128), light=(230, 140, 160), crust=((226, 110, 72), (176, 70, 150), (240, 164, 90)), top=(236, 160, 170), rim=(255, 214, 196)), 80, .16)
    d = ImageDraw.Draw(im)
    for _ in range(150):                 # lỗ xốp
        x, y = r.uniform(34, 140), r.uniform(58, 182)
        if mask[int(y*S), int(x*S)]:
            s = r.uniform(1.2, 3.6)
            ell(d, x, y, s, s*.9, fill=(46, 14, 52, 255), outline=(236, 150, 164, 255), width=S)
    def mouth(x, y, rx, ry):
        ell(d, x, y, rx + 5, ry + 5, fill=(240, 150, 130, 255), outline=(96, 34, 70, 255), width=2*S)
        ell(d, x + 1, y, rx, ry, fill=(150, 52, 96, 255))
        ell(d, x + 2, y, rx*.7, ry*.78, fill=(34, 8, 34, 255))
        for k in range(16):
            a = math.tau*k/16; ell(d, x + math.cos(a)*(rx + 3), y + math.sin(a)*(ry + 3), 2.6, 2.6, fill=(255, 190, 160, 255))
    mouth(144, 120, 13, 27); mouth(107, 61, 9, 12); mouth(113, 179, 9, 13); mouth(70, 61, 7, 8)
    return blend_wall(im), mask
SPONGE, _ = sponge_base()

def design_sponge(t, warn, fire):
    # Hít phồng lên khi sắp phun, ép dẹp một cái lúc phun ra, rồi thở nhè nhẹ.
    breathe = math.sin(t/FRAMES*math.tau*3)*.015
    sy = 1 + breathe + .2*warn - (.1*fire)
    sx = 1 + breathe*.5 + .06*warn + .06*fire
    im = SPONGE.copy()
    d = ImageDraw.Draw(im); r = random.Random(18)
    for i in range(26):                  # tua mềm quanh miệng
        a = -math.pi/2 + math.pi*i/25
        bx, by = 144 + math.cos(a)*13, 120 + math.sin(a)*31
        wave = math.sin(t*.45 + i*.8)*3 + fire*10
        ln = 11 + r.uniform(0, 7)
        pts = [(bx*S, by*S), ((bx + ln*.55)*S, (by + math.sin(a)*4 + wave*.4)*S), ((bx + ln + fire*7)*S, (by + math.sin(a)*8 + wave)*S)]
        d.line(pts, fill=(255, 160, 130, 255), width=int(2.6*S)); ell(d, pts[-1][0]/S, pts[-1][1]/S, 2.4, 2.4, fill=(255, 224, 190, 255))
    w, h = int(BW*sx), int(BH*sy)
    big = im.resize((w, h), Image.BILINEAR)
    out = canvas()
    px, py = int(ANCHOR[0]*S*(1 - sx)), int(ANCHOR[1]*S*(1 - sy))
    out.paste(big, (px, py), big)
    tip = (ANCHOR[0] + (150 - ANCHOR[0])*sx, ANCHOR[1])
    return out, tip, [(108, ANCHOR[1] - 62*sy, -1.0), (115, ANCHOR[1] + 62*sy, .9)]

def puffs():
    out = []
    for i in range(10):
        s = 128
        yy, xx = np.mgrid[0:s, 0:s].astype(np.float32)
        rad = np.hypot(xx - s/2, yy - s/2)/(s/2)
        n = T.fbm(s, s, 30, 200 + i*5, 4)
        a = np.clip((1 - rad)*1.6 + (n - .55)*1.7, 0, 1)*np.clip((1 - rad)*3, 0, 1)
        shade = np.clip(186 + (n - .5)*120 + (s/2 - yy)*.7, 150, 250)
        rgb = np.dstack([shade, shade + 4, shade + 8])
        out.append(Image.fromarray(np.dstack([np.clip(rgb, 0, 255), a*255]).astype(np.uint8), 'RGBA'))
    return out
if __name__ == '__main__':
    dest = sys.argv[1]
    size = round(240*80/56)             # 56 px mỗi unit trong bản vẽ -> 80 px mỗi unit trong game
    def save(t, warn, fire, name):
        design_sponge(t, warn, fire)[0].resize((size, size), Image.LANCZOS).save(os.path.join(dest, name + '.png'))
    for k in range(14): save(k, 0.0, 0.0, f'vent_idle_{k:02}')       # tua quẫy một vòng
    for k in range(10): save(k, (k + 1)/10, 0.0, f'vent_warn_{k:02}')   # hít phồng lên
    for k in range(14): save(k, 0.0, 1.0, f'vent_fire_{k:02}')       # ép xẹp, tua bị thổi
    for i, p in enumerate(puffs()): p.save(os.path.join(dest, f'steam_{i}.png'))
