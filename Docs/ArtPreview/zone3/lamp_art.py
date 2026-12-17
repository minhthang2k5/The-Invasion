import sys, math, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
OUT = sys.argv[1]
src = open(__file__.replace('lamp_art.py', 'lamp_base.py'), encoding='utf8').read().split('OPTS = [')[0].replace('OUT = sys.argv[1]', '')
ns = {'sys': sys, '__file__': __file__}
exec(src, ns)
ns['S'] = 8
S = 8; CW, CH = 48, 200
P, shade, cyl, line, orb, spiral = (ns[k] for k in ('P', 'shade', 'cyl', 'line', 'orb', 'spiral'))
BR, BR_L = ns['BR'], ns['BR_L']
IRON = (44, 60, 64)

def leaf(d, x, y, ang, L, c):
    """lá cách điệu"""
    a = math.radians(ang); w = L * .38
    tip = (x + L * math.cos(a), y + L * math.sin(a))
    p1 = (x + L * .5 * math.cos(a) - w * math.sin(a), y + L * .5 * math.sin(a) + w * math.cos(a))
    p2 = (x + L * .5 * math.cos(a) + w * math.sin(a), y + L * .5 * math.sin(a) - w * math.cos(a))
    d.polygon(P([(x, y), p1, tip, p2]), fill=c)
    d.line(P([(x, y), tip]), fill=shade(c, .6), width=max(1, S // 4))

def rivet(d, x, y, r=.55):
    d.ellipse(P([(x - r, y - r), (x + r, y + r)]), fill=shade(BR, 1.7))
    d.ellipse(P([(x - r * .45, y - r * .6), (x + r * .1, y - r * .05)]), fill=shade(BR_L, 1.2))

def detail():
    im = ns['new'](); im = Image.new('RGBA', (CW * S, CH * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    # ----- bệ nhiều tầng có gờ và đinh tán
    d.rectangle(P([(8, 191), (40, 199.5)]), fill=shade(BR, .75))
    for x in range(8, 40, 6): d.line(P([(x, 191), (x, 199.5)]), fill=shade(BR, .45), width=S // 2)
    d.line(P([(8, 191), (40, 191)]), fill=shade(BR_L, .9), width=S // 2)
    d.polygon(P([(11, 191), (37, 191), (36, 189), (34, 187.5), (14, 187.5), (12, 189)]), fill=shade(BR, 1.1))
    d.rectangle(P([(13, 182), (35, 187.5)]), fill=shade(BR, 1.0))
    d.line(P([(13, 182), (35, 182)]), fill=shade(BR_L, 1.0), width=S // 2)
    for x in (15.5, 32.5): rivet(d, x, 185)
    d.rectangle(P([(15, 175.5), (33, 182)]), fill=shade(BR, 1.2))
    d.line(P([(15, 175.5), (33, 175.5)]), fill=shade(BR_L, 1.1), width=S // 2)
    for x in (18, 24, 30): d.arc(P([(x - 2.2, 177), (x + 2.2, 181)]), 180, 360, fill=shade(BR, .55), width=S // 2)   # chạm vòm
    d.polygon(P([(17.5, 175.5), (30.5, 175.5), (28, 171), (20, 171)]), fill=shade(BR, 1.3))
    # ----- thân trụ có rãnh, đai, đinh kim cương
    cyl(im, 21, 27, 64, 172, BR, 1.5, .55)
    for x in (22.2, 23.6, 25.0): d.line(P([(x, 70), (x, 168)]), fill=shade(BR, .5), width=S // 3)
    for y in (82, 110, 139, 165):
        cyl(im, 18.6, 29.4, y, y + 4.2, BR, 1.65, .6)
        for off in (0, 4.2): d.line(P([(18.6, y + off), (29.4, y + off)]), fill=shade(BR, .45), width=S // 3)
        d.line(P([(18.9, y + .9), (29.1, y + .9)]), fill=shade(BR_L, 1.0), width=S // 3)
        for x in (20.5, 27.5): rivet(d, x, y + 2.1, .4)
    for y in (96, 124.5, 152):
        d.polygon(P([(24, y - 3), (27, y), (24, y + 3), (21, y)]), fill=shade(BR, 1.7)); d.polygon(P([(24, y - 3), (24, y + 3), (21, y)]), fill=shade(BR_L, .9))
    # ----- cánh tay uốn cuộn + lá
    for sg in (-1, 1):
        # cánh lớn
        pts = [(24 + sg * 2, 86), (24 + sg * 8, 84), (24 + sg * 13.5, 77), (24 + sg * 14, 68), (24 + sg * 12, 62)]
        line(im, pts, IRON + (255,), 2.6); line(im, pts, shade(BR, 1.15), 1.9)
        line(im, spiral(24 + sg * 15.2, 62, 3.4, 1.3, 3.14 if sg > 0 else 0, -sg), shade(BR, 1.1), 1.5)
        leaf(d, 24 + sg * 12.8, 78, -90 + sg * 38, 6.5, shade(BR, 1.25))
        leaf(d, 24 + sg * 9.3, 83.5, 90 - sg * 38 - 180 * 0, 4.6, shade(BR, 1.0))
        # cánh nhỏ
        pts2 = [(24 + sg * 2, 118), (24 + sg * 6.5, 116), (24 + sg * 9, 110), (24 + sg * 9, 104)]
        line(im, pts2, shade(BR, 1.05), 1.8)
        line(im, spiral(24 + sg * 10.5, 103, 2.4, 1.2, 3.14 if sg > 0 else 0, -sg), shade(BR, 1.0), 1.3)
        leaf(d, 24 + sg * 8.6, 112, -90 + sg * 35, 4.2, shade(BR, 1.2))
    # ----- cổ đèn, đáy chén
    cyl(im, 17, 31, 60, 68, BR, 1.6, .6)
    for y in (61.2, 66.6): d.line(P([(17, y), (31, y)]), fill=shade(BR, .45), width=S // 3)
    d.polygon(P([(14, 55), (34, 55), (29.5, 61), (18.5, 61)]), fill=shade(BR, 1.15))
    d.polygon(P([(14, 55), (24, 55), (18.5, 61)]), fill=shade(BR_L, .75))
    d.rectangle(P([(13, 53), (35, 56)]), fill=shade(BR, 1.55)); d.line(P([(13, 53), (35, 53)]), fill=shade(BR_L, 1.1), width=S // 2)
    for x in (16, 24, 32): rivet(d, x, 54.5, .45)
    d.polygon(P([(22.5, 61), (25.5, 61), (24, 64.5)]), fill=shade(BR, 1.7))
    # ----- kính phát sáng + dây tóc
    d.polygon(P([(14.5, 27), (33.5, 27), (34.5, 53), (13.5, 53)]), fill=(36, 112, 112, 255))
    lay = Image.new('RGBA', im.size, (0, 0, 0, 0)); orb(lay, 24, 40, 11.5)
    mk = Image.new('L', im.size, 0); ImageDraw.Draw(mk).polygon(P([(14.9, 27.4), (33.1, 27.4), (34.0, 52.6), (14.0, 52.6)]), fill=255)
    la = np.array(lay); la[..., 3] = np.minimum(la[..., 3], np.array(mk)); im.alpha_composite(Image.fromarray(la, 'RGBA'))
    d = ImageDraw.Draw(im)
    fil = [(24 + 2.2 * math.sin(t * 11) * (1 - abs(t - .5)), 33 + 14 * t) for t in np.linspace(0, 1, 40)]
    d.line(P(fil), fill=(255, 255, 240, 255), width=S // 2)
    # khung: cột góc, đai ngang, đinh
    for x, w in ((14, 1.5), (19.3, .9), (24, .9), (28.7, .9), (34, 1.5)):
        d.line(P([(x, 26), (x, 54)]), fill=shade(BR, .95 if w < 1 else 1.2), width=int(w * S))
        if w > 1: d.line(P([(x - .25, 27), (x - .25, 53)]), fill=shade(BR_L, .9), width=S // 4)
    for y in (33, 47):
        d.line(P([(14, y), (34, y)]), fill=shade(BR, 1.0), width=int(.9 * S))
    for x in (14, 34):
        for y in (33, 47): rivet(d, x, y, .42)
    # ----- mái nhiều tầng
    d.polygon(P([(9.5, 27.5), (38.5, 27.5), (38, 24), (10, 24)]), fill=shade(BR, 1.5))
    d.line(P([(9.5, 24), (38.5, 24)]), fill=shade(BR_L, 1.2), width=S // 2)
    for x in np.arange(11, 38.5, 3.2):     # viền răng cưa dưới mái
        d.polygon(P([(x - 1.4, 27.5), (x + 1.4, 27.5), (x, 30)]), fill=shade(BR, 1.05))
    d.polygon(P([(12, 24), (36, 24), (30, 15), (18, 15)]), fill=shade(BR, 1.05))
    d.polygon(P([(12, 24), (24, 24), (24, 15), (18, 15)]), fill=shade(BR_L, .72))
    for x in (15.5, 19.8, 24, 28.2, 32.5): d.line(P([(x, 24), (24 + (x - 24) * .45, 15)]), fill=shade(BR, .5), width=S // 3)
    d.rectangle(P([(17, 13.3), (31, 15.5)]), fill=shade(BR, 1.6))
    d.rectangle(P([(19.5, 8.5), (28.5, 13.5)]), fill=shade(BR, .9))
    for x in (21.3, 23.1, 24.9, 26.7): d.line(P([(x, 9.4), (x, 12.6)]), fill=shade(BR, .4), width=S // 2)    # khe thoát khí
    d.polygon(P([(19, 8.8), (29, 8.8), (27, 6.8), (21, 6.8)]), fill=shade(BR, 1.35))
    d.ellipse(P([(21.6, 2.2), (26.4, 7)]), fill=shade(BR, 1.35)); d.ellipse(P([(22.2, 2.8), (24.2, 4.8)]), fill=shade(BR_L, 1.3))
    d.polygon(P([(23.3, 2.8), (24.7, 2.8), (24, -.5)]), fill=shade(BR, 1.5))
    # ----- vết rêu xanh, rỉ, hà biển, rong tím
    mos = (72, 118, 74, 255)
    for (x, y, rx, ry) in ((19, 176.5, 2.6, .9), (28, 183.5, 2, .8), (14.5, 190.2, 3, .9), (35, 192.6, 2.4, .8), (10.5, 197.5, 2.2, .7), (24.5, 188, 1.6, .6)):
        d.ellipse(P([(x - rx, y - ry), (x + rx, y + ry)]), fill=mos)
    for (x, y) in ((19.8, 70), (28, 90), (22.8, 130), (25.3, 156)):
        d.ellipse(P([(x - .8, y - .5), (x + .8, y + .5)]), fill=(128, 96, 66, 255))
    for x0 in (12, 22, 33):    # vệt rỉ chảy
        d.line(P([(x0, 192), (x0 + .4, 197)]), fill=(98, 80, 66, 200), width=S // 2)
    for x, y in ((11, 191), (36, 188), (13.5, 183), (33.5, 181)):
        for k in range(3):
            d.ellipse(P([(x + k * 1.2 - .55, y - .9 - (k % 2) * .5), (x + k * 1.2 + .55, y)]), fill=(150, 156, 144, 255))
    for x, h in ((8.5, 7), (10.2, 10), (38.5, 8), (40.2, 5)):    # rong tím mọc ở chân bệ
        pts = [(x + math.sin(t * 4) * 1.2, 199 - t * h) for t in np.linspace(0, 1, 14)]
        d.line(P(pts), fill=(124, 92, 168, 255), width=int(.9 * S), joint='curve')
    return im

big = detail()
lamp = big.resize((CW * 4, CH * 4), Image.LANCZOS); lamp.save(f'{OUT}/lamp_1d.png')
big.save(f'{OUT}/lamp_1d_big.png')

# ----- xem thử: toàn thân trên sàn + cận cảnh đầu + cận cảnh chân
try: F = ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf', 22)
except Exception: F = ImageFont.load_default()
PW, PH = 380, 700
px = np.zeros((PH, PW, 3), np.float32); ys = np.linspace(0, 1, PH)[:, None]
px[..., 0] = 8 + 6 * ys; px[..., 1] = 30 + 20 * ys; px[..., 2] = 40 + 24 * ys
bg = Image.fromarray(px.astype(np.uint8), 'RGB').convert('RGBA'); d = ImageDraw.Draw(bg)
fl = PH - 90
d.rectangle([0, fl, PW, PH], fill=(70, 98, 100, 255)); d.rectangle([0, fl, PW, fl + 14], fill=(118, 152, 148, 255)); d.rectangle([0, fl + 16, PW, PH], fill=(46, 66, 68, 255))
L = lamp.resize((CW * 3, CH * 3), Image.LANCZOS)
ox, oy = PW // 2 - L.width // 2, fl + 10 - L.height
gx, gy = PW // 2, oy + 40 * 3
yy, xx = np.mgrid[0:PH, 0:PW].astype(np.float32); rr = np.hypot(xx - gx, yy - gy) / 240
h = np.zeros((PH, PW, 4), np.float32); h[..., :3] = (120, 245, 225); h[..., 3] = np.clip(1 - rr, 0, 1) ** 2.2 * 255 * .85
bg.alpha_composite(Image.fromarray(h.astype(np.uint8), 'RGBA')); bg.alpha_composite(L, (ox, oy))
ImageDraw.Draw(bg).text((14, 12), 'Mẫu 1 chi tiết (toàn thân)', fill=(235, 250, 245), font=F)

def closeup(y0, y1, title):
    c = big.crop((0, y0 * S, CW * S, y1 * S)); b = Image.new('RGBA', c.size, (14, 44, 50, 255))
    # quầng sáng nền cho phần đầu
    b.alpha_composite(c)
    k = 700 / c.height; b = b.resize((int(c.width * k), 700), Image.LANCZOS)
    ImageDraw.Draw(b).text((14, 12), title, fill=(235, 250, 245), font=F)
    return b
cu1 = closeup(0, 72, 'Cận cảnh đầu đèn'); cu2 = closeup(70, 200, 'Thân + bệ') if False else closeup(120, 200, 'Cận cảnh chân đèn')
sheet = Image.new('RGB', (PW + cu1.width + cu2.width + 40, PH + 20), (10, 18, 28))
sheet.paste(bg.convert('RGB'), (10, 10)); sheet.paste(cu1.convert('RGB'), (PW + 20, 10)); sheet.paste(cu2.convert('RGB'), (PW + cu1.width + 30, 10))
sheet.save(f'{OUT}/lamp_1d_sheet.png'); print('ok', sheet.size)
