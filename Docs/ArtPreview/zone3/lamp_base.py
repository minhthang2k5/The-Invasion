import sys, math, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
S = 4; CW, CH = 48, 200
OUT = sys.argv[1]

def new(): return Image.new('RGBA', (CW * S, CH * S), (0, 0, 0, 0))
def P(pts): return [(x * S, y * S) for x, y in pts]
def shade(c, k): return tuple(int(max(0, min(255, v * k))) for v in c[:3]) + (255,)

def cyl(im, x0, x1, y0, y1, c, hi=1.45, lo=.55):
    """cột trụ có sáng/tối theo chiều ngang"""
    d = ImageDraw.Draw(im)
    n = int((x1 - x0) * S)
    for i in range(n):
        t = i / max(1, n - 1)
        k = lo + (hi - lo) * (1 - abs(t - .3) / .7) if t > .3 else lo + (hi - lo) * (t / .3) * .9 + (hi - lo) * .1
        k = max(lo, min(hi, k))
        d.rectangle([x0 * S + i, y0 * S, x0 * S + i, y1 * S], fill=shade(c, k))

def line(im, pts, c, w):
    d = ImageDraw.Draw(im); d.line(P(pts), fill=c, width=int(w * S), joint='curve')
    for (x, y) in pts[::max(1, len(pts) // 2)]:
        pass

def orb(im, cx, cy, r, tint=(215, 255, 248)):
    """viên sáng: lõi trắng, viền xanh ngọc"""
    a = np.array(im).astype(np.float32)
    Y, X = np.mgrid[0:a.shape[0], 0:a.shape[1]].astype(np.float32)
    rr = np.hypot(X - cx * S, Y - cy * S) / (r * S)
    m = np.clip((1 - rr) * 6, 0, 1)
    core = np.clip(1 - rr * .9, 0, 1) ** .7
    col = np.array([90, 200, 190], np.float32) + (np.array(tint, np.float32) - np.array([90, 200, 190], np.float32)) * core[..., None]
    for k in range(3): a[..., k] = a[..., k] * (1 - m) + col[..., k] * m
    a[..., 3] = np.maximum(a[..., 3], m * 255)
    im.paste(Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA'))

def spiral(cx, cy, r0, turns, a0, sgn=1, n=40):
    pts = []
    for i in range(n):
        t = i / (n - 1); a = a0 + sgn * t * turns * 6.283; r = r0 * (1 - t * .85)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts

BR = (52, 74, 76)        # đồng xanh rỉ
BR_L = (120, 168, 158)

# ------------------------------------------------------------- 1. đèn lồng sắt rèn cổ
def opt1():
    im = new(); d = ImageDraw.Draw(im)
    # bệ bậc thang
    for (x0, x1, y0, y1, k) in ((11, 37, 189, 199, .8), (14, 34, 181, 189, 1), (17, 31, 174, 181, 1.15)):
        d.rectangle([x0 * S, y0 * S, x1 * S, y1 * S], fill=shade(BR, k)); d.line([(x0 * S, y0 * S), (x1 * S, y0 * S)], fill=shade(BR_L, .8), width=S)
    # thân trụ + vòng đai
    cyl(im, 21, 27, 66, 175, BR)
    for y in (84, 112, 140, 166):
        cyl(im, 19, 29, y, y + 4, BR, 1.6, .6)
        d.line([(19 * S, y * S), (29 * S, y * S)], fill=shade(BR_L, .9), width=S // 2)
    for y in range(90, 160, 10):    # rãnh dọc
        pass
    # cổ đỡ + tay uốn cuộn
    cyl(im, 17, 31, 60, 68, BR, 1.6, .6)
    for sgn in (-1, 1):
        pts = [(24 + sgn * 1, 80), (24 + sgn * 8, 76), (24 + sgn * 13, 68), (24 + sgn * 13, 60)]
        line(im, pts, BR, 2.2)
        line(im, spiral(24 + sgn * 15.5, 60, 3.2, 1.4, 3.14 if sgn > 0 else 0, -sgn), BR, 1.6)
        pts2 = [(24 + sgn * 1, 100), (24 + sgn * 6, 97), (24 + sgn * 9, 90)]
        line(im, pts2, BR, 1.6); line(im, spiral(24 + sgn * 10.8, 88, 2.2, 1.2, 3.14 if sgn > 0 else 0, -sgn), BR, 1.3)
    # đèn lồng lục giác: đáy chén
    d.polygon(P([(15, 56), (33, 56), (29, 63), (19, 63)]), fill=shade(BR, 1.1))
    d.rectangle([14 * S, 54 * S, 34 * S, 57 * S], fill=shade(BR, 1.5))
    # kính phát sáng
    glass = P([(15, 26), (33, 26), (34, 54), (14, 54)])
    d.polygon(glass, fill=(40, 120, 120, 255))
    orb(im, 24, 40, 12.5)
    d = ImageDraw.Draw(im)
    # khung sắt
    for x in (14, 19, 24, 29, 34):
        d.line(P([(x * (1 if x == 24 else 1), 26), (x, 54)]), fill=shade(BR, 1.1 if x != 24 else .9), width=S)
    d.line(P([(15, 40), (33, 40)]), fill=shade(BR, 1), width=S)
    # mũ đèn
    d.polygon(P([(11, 26), (37, 26), (32, 14), (16, 14)]), fill=shade(BR, 1.05))
    d.polygon(P([(11, 26), (37, 26), (36, 23), (12, 23)]), fill=shade(BR, 1.55))
    d.polygon(P([(16, 14), (32, 14), (28, 8), (20, 8)]), fill=shade(BR, .85))
    d.ellipse(P([(21.5, 3), (26.5, 8.5)]), fill=shade(BR_L, 1))
    d.line(P([(24, 0), (24, 4)]), fill=shade(BR, 1), width=S)
    # dây leo/rêu chân đèn
    for (x, y, r) in ((20, 177, 2.2), (28, 183, 1.8), (16, 190, 2.4), (33, 192, 2)):
        d.ellipse(P([(x - r, y - r * .6), (x + r, y + r * .6)]), fill=(70, 110, 70, 255))
    return im

# ------------------------------------------------------------- 2. san hô + vỏ sò ngậm ngọc trai
def opt2():
    im = new(); d = ImageDraw.Draw(im)
    CO = (112, 92, 150); CO_L = (176, 150, 205)
    # bệ đá có sò nhỏ
    d.polygon(P([(6, 199), (10, 188), (18, 183), (30, 183), (38, 188), (43, 199)]), fill=(58, 72, 74, 255))
    d.polygon(P([(10, 188), (18, 183), (30, 183), (38, 188), (34, 190), (14, 190)]), fill=(92, 112, 108, 255))
    # thân san hô uốn lượn
    pts = []
    for i in range(0, 41):
        t = i / 40; y = 186 - t * 118
        pts.append((24 + 2.6 * math.sin(t * 7.5) * (1 - t * .3), y))
    for w, c in ((4.4, shade(CO, .55)), (3.2, shade(CO, .95)), (1.2, shade(CO_L, 1))):
        d.line(P(pts), fill=c, width=int(w * S), joint='curve')
    # nhánh phụ
    for (i, sg, L) in ((6, -1, 14), (14, 1, 15), (22, -1, 12), (29, 1, 10), (34, -1, 8)):
        x, y = pts[i]
        br = [(x, y), (x + sg * L * .5, y - L * .35), (x + sg * L * .8, y - L * .9), (x + sg * L * .85, y - L * 1.3)]
        d.line(P(br), fill=shade(CO, .9), width=int(2.2 * S), joint='curve')
        for (bx, by) in (br[-1], br[-2]):
            d.ellipse(P([(bx - 1.5, by - 1.5), (bx + 1.5, by + 1.5)]), fill=shade(CO_L, 1))
    # polyp nhỏ sáng dọc thân
    for i in range(4, 40, 4):
        x, y = pts[i]; d.ellipse(P([(x - .9, y - .9), (x + .9, y + .9)]), fill=(200, 250, 240, 255))
    # vỏ sò mở ngậm ngọc trai
    cx, cy = 24, 66
    d.polygon(P([(cx - 8, cy + 2), (cx + 8, cy + 2), (cx + 4, cy + 8), (cx - 4, cy + 8)]), fill=shade(CO, .8))
    for sg in (-1, 1):   # hai nửa vỏ quạt, nghiêng ra ngoài
        ang0 = -90 + sg * 12
        for k in range(-5, 6):
            a = math.radians(ang0 + sg * 8 + k * 11 * sg)
            x2 = cx + sg * 3 + 15 * math.cos(a + (0 if sg > 0 else 0)); y2 = cy - 15 * abs(math.sin(a)) + 4
            d.polygon(P([(cx + sg * 2, cy + 3), (x2, y2), (x2 + sg * 1.5, y2 + 3)]), fill=shade(CO, .75 + .08 * ((k + 5) % 3)))
    d.arc(P([(cx - 17, cy - 21), (cx + 17, cy + 13)]), 200, 340, fill=shade(CO_L, 1), width=S)
    orb(im, 24, 59, 9.5, (235, 255, 250))
    return im

# ------------------------------------------------------------- 3. cột đá + đinh ba giữ quả cầu thủy tinh
def opt3():
    im = new(); d = ImageDraw.Draw(im)
    ST = (72, 92, 94); BZ = (120, 96, 60)
    # cột đá thon, có đai chạm
    d.polygon(P([(10, 199), (38, 199), (36, 190), (12, 190)]), fill=shade(ST, .8))
    d.polygon(P([(13, 190), (35, 190), (31, 182), (17, 182)]), fill=shade(ST, 1.05))
    cyl(im, 19, 29, 76, 182, ST, 1.4, .6)
    for y in (96, 128, 160):
        d.rectangle([17 * S, y * S, 31 * S, (y + 4) * S], fill=shade(ST, 1.1))
        d.line([(17 * S, y * S), (31 * S, y * S)], fill=shade(ST, 1.6), width=S // 2)
        for x in range(19, 30, 3):  # hoa văn sóng khắc
            d.arc(P([(x, y + 6), (x + 3, y + 10)]), 0, 180, fill=shade(ST, .55), width=S // 2)
    # đầu cột + đế đinh ba
    d.rectangle([16 * S, 70 * S, 32 * S, 77 * S], fill=shade(ST, 1.15))
    d.rectangle([16 * S, 70 * S, 32 * S, 72 * S], fill=shade(ST, 1.6))
    cyl(im, 22.5, 25.5, 62, 71, BZ, 1.6, .6)
    d.ellipse(P([(20.5, 60), (27.5, 66)]), fill=shade(BZ, 1.2))
    # đinh ba: ngạnh giữa + hai ngạnh cong ôm quả cầu
    d2 = ImageDraw.Draw(im)
    for sg in (-1, 1):
        arc = []
        for i in range(0, 21):
            t = i / 20; a = math.radians(95 + sg * -t * 150)
            arc.append((24 + sg * 0 + 13 * math.cos(math.radians(90 - sg * (90 - t * 100))) * 1.0 if False else 24 + sg * (3 + 11 * math.sin(t * 1.5)), 62 - t * 48 + 4 * math.sin(t * 3.14)))
        line(im, arc, shade(BZ, 1), 2.2)
        tip = arc[-1]
        d2.polygon(P([(tip[0] - 1.8, tip[1] + 1), (tip[0] + 1.8, tip[1] + 1), (tip[0] + sg * .4, tip[1] - 6)]), fill=shade(BZ, 1.4))
        d2.polygon(P([(arc[11][0], arc[11][1]), (arc[11][0] + sg * 4, arc[11][1] + 1), (arc[11][0] + sg * 1, arc[11][1] - 4)]), fill=shade(BZ, 1.2))
    line(im, [(24, 62), (24, 49)], shade(BZ, .9), 2.6); line(im, [(24, 27), (24, 8)], shade(BZ, .9), 2.6)
    d2.polygon(P([(21.6, 12), (26.4, 12), (24, 0)]), fill=shade(BZ, 1.45))
    for y in (24, 52):
        d2.rectangle([22 * S, y * S, 26 * S, (y + 2) * S], fill=shade(BZ, 1.3))
    # quả cầu thủy tinh lưới
    orb(im, 24, 38, 10)
    d3 = ImageDraw.Draw(im)
    for c in (.35, .72):
        d3.ellipse(P([(24 - 10 * c, 28), (24 + 10 * c, 48)]), outline=(50, 84, 84, 200), width=max(1, S // 2))
    for yy_ in (33, 38, 43):
        w_ = math.sqrt(max(0, 1 - ((yy_ - 38) / 10) ** 2)) * 10
        d3.line(P([(24 - w_, yy_), (24 + w_, yy_)]), fill=(50, 84, 84, 170), width=max(1, S // 2))
    d3.ellipse(P([(14, 28), (34, 48)]), outline=(60, 100, 98, 255), width=S)
    return im

OPTS = [('1', 'Đèn lồng sắt rèn cổ', opt1), ('2', 'San hô ngậm ngọc trai', opt2), ('3', 'Cột đá & đinh ba', opt3)]
try: F = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 22); F2 = ImageFont.truetype('C:/Windows/Fonts/arial.ttf', 16)
except Exception: F = F2 = ImageFont.load_default()

PW, PH = 340, 700
sheet = Image.new('RGB', (PW * 3 + 40, PH + 20), (10, 18, 28))
for i, (k, name, fn) in enumerate(OPTS):
    lamp = fn()
    lamp.save(f'{OUT}/lamp_{k}.png')
    bg = Image.new('RGBA', (PW, PH), (0, 0, 0, 255))
    px = np.zeros((PH, PW, 3), np.float32)
    ys = np.linspace(0, 1, PH)[:, None]
    px[..., 0] = 8 + 6 * ys; px[..., 1] = 30 + 20 * ys; px[..., 2] = 40 + 24 * ys
    bg = Image.fromarray(px.astype(np.uint8), 'RGB').convert('RGBA')
    # sàn lát
    d = ImageDraw.Draw(bg)
    fl = PH - 90
    d.rectangle([0, fl, PW, PH], fill=(70, 98, 100, 255)); d.rectangle([0, fl, PW, fl + 14], fill=(118, 152, 148, 255)); d.rectangle([0, fl + 16, PW, PH], fill=(46, 66, 68, 255))
    # quầng sáng (halo) quanh bóng
    sc = 2.0                                           # 180 px / unit: gấp đôi 90
    L = lamp.resize((int(CW * sc * 3), int(CH * sc * 3)), Image.LANCZOS)   # 4x → ppu 180/60=3 => 144x600
    L = lamp.resize((int(CW * 3), int(CH * 3)), Image.LANCZOS)
    ox, oy = PW // 2 - L.width // 2, fl + 10 - L.height
    gx, gy = PW // 2, oy + int({'1': 40, '2': 59, '3': 38}[k] * 3)
    yy, xx = np.mgrid[0:PH, 0:PW].astype(np.float32)
    rr = np.hypot(xx - gx, yy - gy) / 230
    h = np.zeros((PH, PW, 4), np.float32); h[..., :3] = (120, 245, 225); h[..., 3] = np.clip(1 - rr, 0, 1) ** 2.2 * 255 * .85
    bg.alpha_composite(Image.fromarray(h.astype(np.uint8), 'RGBA'))
    bg.alpha_composite(L, (ox, oy))
    d = ImageDraw.Draw(bg)
    d.text((14, 12), f'Mẫu {k}: {name}', fill=(235, 250, 245), font=F)
    sheet.paste(bg.convert('RGB'), (10 + i * (PW + 10), 10))
sheet.save(f'{OUT}/lamp_options.png')
# cận cảnh phần đầu đèn (4x)
crop = Image.new('RGB', (3 * 330, 330), (10, 18, 28))
for i, (k, name, fn) in enumerate(OPTS):
    l = Image.open(f'{OUT}/lamp_{k}.png')
    box = (0, 0, CW * S, 80 * S) if k != '2' else (0, 24 * S, CW * S, 104 * S)
    c = l.crop(box); bgc = Image.new('RGBA', c.size, (12, 40, 46, 255)); bgc.alpha_composite(c)
    bgc = bgc.resize((int(c.width * 330 / c.height), 330)) if False else bgc.resize((int(330 * c.width / c.height), 330), Image.LANCZOS)
    crop.paste(bgc.convert('RGB'), (i * 330 + (330 - bgc.width) // 2, 0))
crop.save(f'{OUT}/lamp_closeup.png')
print('ok')
