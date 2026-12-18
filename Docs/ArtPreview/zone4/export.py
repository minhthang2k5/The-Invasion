"""Khu 4 (bên trong lâu đài): ảnh nền parallax + sprite bẫy. python export.py <Assets/_Project/Art/Levels/Zone4>
Nền: 90 px/unit. Bẫy: 89,5 px/unit (hành lang cao đúng 8 unit giữa trần và sàn)."""
import sys, os, math, json
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import hall_art as H

OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True)
PAD = 100          # thêm phía trên để lớp nền cao đủ tới trần (sàn nằm cách đáy ảnh 108 px)
def save(im, name): im.save(os.path.join(OUT, name + '.png'))
def pad_top(im, n=PAD):
    a = np.array(im); a = np.pad(a, ((n, 0), (0, 0), (0, 0)), mode='edge'); return Image.fromarray(a, im.mode)

# ---------------------------------------------------------------- lớp nền
def fold(canvas, period, n=3):
    """gập ảnh rộng n chu kỳ về một chu kỳ (để ánh sáng tràn qua mép vẫn lặp liền)"""
    out = np.zeros((canvas.shape[0], period) + canvas.shape[2:], np.float32)
    for k in range(n): out += canvas[:, k*period:(k + 1)*period]
    return out

def wall_tile():
    P = 480; base = np.array(H.WALL.convert('RGB')).astype(np.float32)
    # ánh cửa sổ + chùm sáng chéo (gập tuần hoàn)
    add3 = np.zeros((720, P*3, 3), np.float32)
    g = Image.new('RGBA', (P*3, 720), (0, 0, 0, 0))
    for k in range(3): g.alpha_composite(H.glow(P*3, 720, k*P + H.WCX, H.WTOP + 200, 330, (90, 230, 215), 2.2, .55))
    sh = Image.new('RGBA', (P*3, 720), (0, 0, 0, 0)); d = ImageDraw.Draw(sh)
    for k in range(3):
        x = k*P + H.WCX - P//2 + P//2 - P//2 + (P//2 - H.WCX)
        x = k*P
        for (x0, x1, dx) in ((-70, 40, 150), (10, 90, 210), (-90, -30, 80)):
            cx = k*P + H.WCX
            d.polygon([(cx + x0, H.WTOP + 120), (cx + x1, H.WTOP + 120), (cx + x1 + dx + 120, H.FLOOR), (cx + x0 + dx, H.FLOOR)], fill=(120, 240, 225, 30))
    sh = sh.filter(ImageFilter.GaussianBlur(14))
    for lay in (g, sh):
        a = np.array(lay).astype(np.float32); add3 += a[..., :3]*(a[..., 3:4]/255)
    base += fold(add3, P)
    return pad_top(Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), 'RGB'))

# ---------------------------------------------------------------- sprite bẫy (S=2 so với bản xem thử, 89,5 px/unit)
S = 2
BZ = (170, 124, 78); ST = (150, 176, 184)
def X(v): return v*S
def sh_(c, k): return tuple(int(max(0, min(255, v*k))) for v in c)

def spike(d, cx, base, sgn, h, w, kind):
    bz = BZ
    d.rounded_rectangle([X(cx - w*.66), X(base) - (7*S if sgn > 0 else 0), X(cx + w*.66), X(base) + (0 if sgn > 0 else 7*S)], radius=2*S, fill=sh_(bz, .8) + (255,))
    ytip = base + sgn*h
    d.polygon([(X(cx - w/2), X(base)), (X(cx), X(base)), (X(cx), X(ytip))], fill=sh_(ST, 1.12) + (255,))
    d.polygon([(X(cx), X(base)), (X(cx + w/2), X(base)), (X(cx), X(ytip))], fill=sh_(ST, .62) + (255,))
    d.line([(X(cx), X(base)), (X(cx), X(ytip))], fill=(230, 248, 246, 255), width=S//2 or 1)
    for f, ww in ((.22, .86), (.40, .66)):
        yy = base + sgn*h*f; half = w/2*(1 - f)*ww*1.15
        d.rectangle([X(cx - half), X(yy) - S//2, X(cx + half), X(yy) + S//2 + S], fill=sh_(bz, 1.05) + (255,))
    if kind == 'long':
        for sg2 in (-1, 1):
            by = base + sgn*h*.58; bx = cx + sg2*w*.18
            d.polygon([(X(bx), X(by)), (X(bx + sg2*w*.55), X(by + sgn*h*.07)), (X(bx + sg2*w*.06), X(by + sgn*h*.2))], fill=sh_(ST, .95 if sg2 < 0 else .6) + (255,))
    d.polygon([(X(cx - w*.07), X(ytip - sgn*h*.2)), (X(cx + w*.07), X(ytip - sgn*h*.2)), (X(cx), X(ytip))], fill=(190, 255, 248, 255))
    d.line([(X(cx - w*.18), X(base + sgn*h*.05)), (X(cx - w*.12), X(base + sgn*h*.2))], fill=(120, 54, 40, 200), width=S)

def jaw_sprite():
    """hàm trên (đinh chĩa xuống). Gốc (pivot) ở đường nền đinh; lật dọc ra hàm dưới."""
    W2 = 86; BODY = 44; SP = 66; M = 6
    w, h = (2*W2 + 24), (BODY + SP + 2*M)
    im = Image.new('RGBA', (w*S, h*S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    cx = w/2; base = M + BODY
    top = base - BODY
    d.rectangle([X(cx - W2), X(top), X(cx + W2), X(base)], fill=(60, 84, 88, 255))
    d.rectangle([X(cx - W2), X(top), X(cx + W2), X(top) + 5*S], fill=(120, 160, 160, 255))
    d.rectangle([X(cx - W2), X(base) - 8*S, X(cx + W2), X(base)], fill=(150, 110, 70, 255))
    d.line([(X(cx - W2), X(base) - 8*S), (X(cx + W2), X(base) - 8*S)], fill=(220, 180, 120, 255), width=S)
    for i in range(10):
        x = cx - W2 + 12 + i*(2*W2 - 24)/9; yy = base - 4
        d.ellipse([X(x - 2.2), X(yy - 2.2), X(x + 2.2), X(yy + 2.2)], fill=(226, 190, 130, 255))
    for i in range(8):
        x = cx - W2 + 14 + i*(2*W2 - 28)/7; cy = (top + base)/2
        d.arc([X(x - 9), X(cy - 7), X(x + 9), X(cy + 7)], 0, 180, fill=(30, 48, 52, 255), width=S)
    n = 9; pw = 2*W2/n
    for i in range(n):
        x = cx - W2 + pw*(i + .5); kd, hh, ww = (('long', 66, 17), ('short', 38, 16))[i % 2]
        spike(d, x, base, 1, hh, ww, kd)
    return im, (w*S, h*S, base*S)

def rod_sprite():
    w, h = 36*S, 40*S
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w, h], fill=(84, 110, 114, 255)); d.rectangle([0, 0, 10*S, h], fill=(150, 190, 190, 255))
    d.line([(0, 0), (w, 0)], fill=(40, 60, 64, 255), width=4*S); d.line([(0, 20*S), (w, 20*S)], fill=(40, 60, 64, 255), width=3*S)
    return im

def grate(lit):
    w, h = 100*S, 30*S
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([X(4), X(6), X(96), X(28)], fill=(30, 48, 52, 255)); d.rectangle([X(4), X(6), X(96), X(10)], fill=(140, 184, 180, 255))
    for i in range(7):
        x = 14 + i*12; d.rectangle([X(x), X(8), X(x + 6), X(24)], fill=(255, 170, 70, 255) if lit else (6, 12, 14, 255))
    for x in (8, 92): d.ellipse([X(x - 3), X(14), X(x + 3), X(20)], fill=(200, 224, 220, 255))
    d.polygon([(X(0), X(6)), (X(4), X(6)), (X(4), X(10))], fill=(10, 20, 24, 255))
    return im, (w, h)

def chandelier_lamp():
    """pha lê treo nhiều tầng, tâm (cx, cy); không có xích (xích là sprite riêng)"""
    w, h = 200, 150; cx, cy = w/2, 64
    im = Image.new('RGBA', (w*S, h*S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    cr = (210, 248, 250); ed = (255, 255, 255)
    for ty, rad, n in ((cy - 14, 36, 5), (cy + 2, 58, 7), (cy + 18, 80, 9)):
        d.ellipse([X(cx - rad), X(ty - 5), X(cx + rad), X(ty + 5)], outline=(150, 190, 190, 255), width=int(1.8*S))
        for i in range(n):
            x = cx - rad + (2*rad)*(i + .5)/n; ln = 20 + 10*(1 - abs(x - cx)/rad) + 6*((i % 2))
            d.polygon([(X(x), X(ty + 4)), (X(x + 5), X(ty + 4 + ln*.35)), (X(x), X(ty + 4 + ln)), (X(x - 5), X(ty + 4 + ln*.35))], fill=cr + (200,), outline=ed + (255,))
            d.line([(X(x), X(ty + 6)), (X(x), X(ty + ln))], fill=(255, 255, 255, 120), width=1)
        for i in range(n*2):
            x = cx - rad + (2*rad)*(i + .5)/(n*2); d.ellipse([X(x - 1.6), X(ty + 2), X(x + 1.6), X(ty + 5.2)], fill=(255, 255, 255, 255))
    d.polygon([(X(cx - 10), X(cy + 30)), (X(cx + 10), X(cy + 30)), (X(cx + 4), X(cy + 54)), (X(cx), X(cy + 70)), (X(cx - 4), X(cy + 54))], fill=cr + (210,), outline=ed + (255,))
    for k in (-2, -1, 1, 2): d.line([(X(cx), X(cy - 34)), (X(cx + k*14), X(cy - 16))], fill=(150, 190, 190, 255), width=2*S)
    d.ellipse([X(cx - 8), X(cy - 42), X(cx + 8), X(cy - 28)], fill=(150, 190, 190, 255))
    return im, (w*S, h*S, cy*S)

def chain_tile():
    im = Image.new('RGBA', (16*S, 22*S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([X(3), X(0), X(13), X(15)], outline=(150, 200, 196, 255), width=int(2.4*S))
    d.line([(X(8), X(11)), (X(8), X(22))], fill=(86, 124, 124, 255), width=int(4.2*S))
    return im

def shards():
    out = []
    rng = np.random.default_rng(4)
    for i in range(3):
        im = Image.new('RGBA', (40, 40), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
        pts = [(20 + 17*math.cos(a), 20 + 17*math.sin(a)) for a in (rng.uniform(0, 1.2) + i, rng.uniform(2.0, 3.2) + i, rng.uniform(4.0, 5.2) + i)]
        d.polygon(pts, fill=(225, 252, 255, 220), outline=(255, 255, 255, 255)); d.line([pts[0], pts[1]], fill=(255, 255, 255, 255), width=2)
        out.append(im)
    return out

def warn_ring():
    w, h = 220*S, 40*S
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([X(2), X(3), X(218), X(37)], fill=(255, 60, 50, 90)); d.ellipse([X(2), X(3), X(218), X(37)], outline=(255, 100, 80, 255), width=3*S)
    d.ellipse([X(36), X(10), X(184), X(30)], outline=(255, 150, 120, 170), width=2*S)
    return im

def halo():
    yy, xx = np.mgrid[0:256, 0:256].astype(np.float32); rr = np.hypot(xx - 128, yy - 128)/128
    a = np.zeros((256, 256, 4), np.uint8); a[..., :3] = (140, 245, 230); a[..., 3] = (np.clip(1 - rr, 0, 1)**2.2*255*.9).astype(np.uint8)
    return Image.fromarray(a, 'RGBA')

def boss_door():
    import door_v2
    return door_v2.make()

def boss_door_old():
    w, h = 300, 560
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    st = (58, 84, 88)
    d.polygon([(10, h), (10, 220), (40, 120), (w/2, 14), (w - 40, 120), (w - 10, 220), (w - 10, h)], fill=sh_(st, .8) + (255,))      # khung đá
    d.polygon([(34, h), (34, 230), (58, 140), (w/2, 40), (w - 58, 140), (w - 34, 230), (w - 34, h)], fill=(26, 40, 44, 255))
    # hai cánh cửa gỗ đen bọc sắt
    for sg in (0, 1):
        x0 = 40 + sg*((w - 80)/2); x1 = x0 + (w - 80)/2 - 2
        d.rectangle([x0, 236, x1, h], fill=(34, 36, 42, 255))
        for y in (280, 380, 480): d.rectangle([x0, y, x1, y + 14], fill=(80, 96, 100, 255))
        for y in (300, 400, 500):
            for x in (x0 + 12, x1 - 12): d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=(150, 190, 190, 255))
    d.polygon([(40, 236), (w/2 - 2, 236), (w/2 - 2, 60), (62, 150)], fill=(34, 36, 42, 255)); d.polygon([(w - 40, 236), (w/2 + 2, 236), (w/2 + 2, 60), (w - 62, 150)], fill=(34, 36, 42, 255))
    d.line([(w/2, 60), (w/2, h)], fill=(10, 14, 16, 255), width=5)
    # ổ khóa rune teal
    d.ellipse([w/2 - 30, 300, w/2 + 30, 360], fill=(20, 40, 44, 255), outline=(120, 240, 225, 255), width=5)
    for k in range(8):
        a = k*math.pi/4; d.line([(w/2 + 10*math.cos(a), 330 + 10*math.sin(a)), (w/2 + 25*math.cos(a), 330 + 25*math.sin(a))], fill=(120, 240, 225, 255), width=3)
    d.ellipse([w/2 - 7, 323, w/2 + 7, 337], fill=(180, 255, 245, 255))
    return im

def main():
    save(wall_tile(), 'hall_wall')
    save(pad_top(H.COLON), 'hall_colonnade'); save(pad_top(H.PIL_), 'hall_pillars'); save(pad_top(H.FORE), 'hall_foreground')
    save(H.FLR, 'hall_floor'); save(H.CHAND, 'hall_chandelier'); save(H.BANNER, 'hall_banner'); save(halo(), 'halo')
    jaw, (jw, jh, jb) = jaw_sprite(); save(jaw, 'jaw'); save(rod_sprite(), 'rod')
    g0, _ = grate(False); g1, _ = grate(True); save(g0, 'grate_off'); save(g1, 'grate_on')
    lamp, (lw, lh, lcy) = chandelier_lamp(); save(lamp, 'crystal_lamp'); save(chain_tile(), 'chain')
    for i, s in enumerate(shards()): save(s, f'shard_{i}')
    save(warn_ring(), 'warn_ring')
    import door_layers   # cửa đại sảnh boss tách lớp: nền, hai cánh, huy hiệu (CastleGate-style mở cửa bằng E)
    db, dl, dr, dm = door_layers.make_layers(); save(db, 'boss_door'); save(dl, 'boss_door_leaf_l'); save(dr, 'boss_door_leaf_r'); save(dm, 'boss_door_medal')
    meta = dict(layer_ppu=90, pad=PAD, wall=[480, 820], colonnade=[320, 820], pillars=[1280, 820], foreground=[2400, 820], floor=[256, 108],
                trap_ppu=89.5, jaw=dict(w=jw, h=jh, base=jb), lamp=dict(w=lw, h=lh, cy=lcy))
    json.dump(meta, open(os.path.join(OUT, 'zone4.json'), 'w'), indent=1); print('xong', meta)

if __name__ == '__main__':
    main()
