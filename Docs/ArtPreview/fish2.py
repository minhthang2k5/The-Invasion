import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont

W, H, S = 1200, 720, 3
SIZE = (W*S, H*S)
OUT = (26, 6, 12)

def sc(p): return [(x*S, y*S) for x, y in p]
def blank(): return Image.new('RGBA', SIZE, (0, 0, 0, 0))

def smooth(p, n=12, closed=True):
    out = []
    m = len(p)
    for i in range(m if closed else m - 1):
        a, b, c, d = (p[(i + k) % m] if closed else p[min(max(i + k, 0), m - 1)] for k in (-1, 0, 1, 2))
        for k in range(n):
            t = k/n
            out.append(tuple(.5*(2*b[j] + (c[j]-a[j])*t + (2*a[j]-5*b[j]+4*c[j]-d[j])*t*t
                                 + (3*b[j]-a[j]-3*c[j]+d[j])*t**3) for j in (0, 1)))
    if not closed:
        out.append(p[-1])
    return out

def mask_of(p):
    m = Image.new('L', SIZE, 0)
    ImageDraw.Draw(m).polygon(sc(p), fill=255)
    return m

def gradient(stops, axis='y'):
    """Ảnh chuyển màu theo danh sách (vị trí px, màu)."""
    n = SIZE[1] if axis == 'y' else SIZE[0]
    pos = [s[0]*S for s in stops]
    cols = np.stack([np.interp(np.arange(n), pos, [s[1][c] for s in stops]) for c in range(3)], 1).astype(np.uint8)
    arr = np.repeat(cols[:, None, :], SIZE[0], 1) if axis == 'y' else np.repeat(cols[None, :, :], SIZE[1], 0)
    return Image.fromarray(arr, 'RGB').convert('RGBA')

def paste(img, layer, m):
    l = layer.copy()
    l.putalpha(ImageChops.multiply(l.getchannel('A'), m))
    img.alpha_composite(l)

def outline(img, m, w=3):
    edge = m.filter(ImageFilter.MaxFilter(w*S*2 + 1))
    l = Image.new('RGBA', SIZE, OUT + (0,))
    l.putalpha(edge)
    img.alpha_composite(l)

def shade(img, m, color, dx, dy, alpha=200, blur=6):
    """Bóng/sáng viền trong: phần mặt nạ không trùng bản dịch chuyển."""
    band = ImageChops.subtract(m, ImageChops.offset(m, dx*S, dy*S)).filter(ImageFilter.GaussianBlur(blur*S))
    band = ImageChops.multiply(band, m).point(lambda v: v*alpha//255)
    l = Image.new('RGBA', SIZE, color + (0,))
    l.putalpha(band)
    img.alpha_composite(l)

def taper(d, pts, w0, w1, color):
    n = len(pts) - 1
    for i in range(n):
        w = w0 + (w1 - w0)*i/n
        a, b = pts[i], pts[i+1]
        d.line(sc([a, b]), fill=color, width=max(1, round(w*S)))
        r = w/2
        d.ellipse(sc([(b[0]-r, b[1]-r), (b[0]+r, b[1]+r)]), fill=color)

def curve(p0, ang, length, bend, n=14):
    pts, (x, y) = [p0], p0
    for i in range(n):
        a = math.radians(ang + bend*(i + 1)/n)
        x, y = x + math.cos(a)*length/n, y + math.sin(a)*length/n
        pts.append((x, y))
    return pts

def spike(img, p0, ang, length, width, bend, cols, rnd=None, branches=0):
    """Gai cong thuôn nhọn, có viền, sống sáng; có thể mọc nhánh."""
    d = ImageDraw.Draw(img)
    pts = curve(p0, ang, length, bend)
    kids = []
    for b in range(branches):
        k = int(len(pts)*(.3 + .45*(b + rnd.random())/max(1, branches)))
        side = 1 if b % 2 else -1
        kids.append((pts[k], ang + bend*k/14 + side*rnd.uniform(28, 55), length*rnd.uniform(.28, .5), width*.5, bend*.6 - side*10))
    for p in kids:
        spike(img, *p, cols)
    taper(d, pts, width + 5, 3, OUT + (255,))
    taper(d, pts, width, 1, cols[0] + (255,))
    up = [(x - .18*width*(1 - i/len(pts)), y - .22*width*(1 - i/len(pts))) for i, (x, y) in enumerate(pts)]
    taper(d, up, width*.38, 1, cols[1] + (255,))

def ragged(p, rnd, amp=16, step=26):
    """Làm mép vây rách tơi."""
    out = []
    for i in range(len(p)):
        a, b = p[i], p[(i+1) % len(p)]
        dist = math.dist(a, b)
        n = max(1, int(dist/step))
        nx, ny = -(b[1]-a[1])/(dist or 1), (b[0]-a[0])/(dist or 1)
        for k in range(n):
            t = k/n
            j = rnd.uniform(-amp, amp) if k else 0
            out.append((a[0] + (b[0]-a[0])*t + nx*j, a[1] + (b[1]-a[1])*t + ny*j))
    return out

def fin(img, poly, root, tips, rnd, cols, holes=18, amp=14):
    """Màng vây chuyển màu từ gốc ra mép, có tia vây, lỗ thủng."""
    p = ragged(poly, rnd, amp)
    m = mask_of(p)
    for _ in range(holes):
        t = tips[rnd.randrange(len(tips))]
        k = rnd.uniform(.45, .85)
        x, y = root[0] + (t[0]-root[0])*k + rnd.uniform(-30, 30), root[1] + (t[1]-root[1])*k + rnd.uniform(-20, 20)
        rx, ry = rnd.uniform(3, 12), rnd.uniform(2, 7)
        ImageDraw.Draw(m).ellipse(sc([(x-rx, y-ry), (x+rx, y+ry)]), fill=0)
    outline(img, m)
    yy, xx = np.mgrid[0:SIZE[1], 0:SIZE[0]].astype(np.float32)
    far = max(math.dist(root, t) for t in tips)
    r = np.clip(np.hypot(xx - root[0]*S, yy - root[1]*S)/(far*S), 0, 1)
    arr = np.stack([np.interp(r, [0, .45, .8, 1], [c[i] for c in cols]) for i in range(3)], 2).astype(np.uint8)
    paste(img, Image.fromarray(arr, 'RGB').convert('RGBA'), m)
    rays = blank()
    d = ImageDraw.Draw(rays)
    for t in tips:
        dist = math.dist(root, t)
        ang = math.degrees(math.atan2(t[1]-root[1], t[0]-root[0]))
        for off, scale, w in ((0, 1.0, 9), (rnd.uniform(5, 11), .78, 4), (-rnd.uniform(5, 11), .7, 4)):
            bend = rnd.uniform(-16, 16)
            pts = curve(root, ang + off - bend/2, dist*scale, bend)
            taper(d, pts, w, 1, cols[0] + (235,))
            taper(d, [(x, y - w*.3) for x, y in pts], w*.35, 1, cols[3] + (200,))
    paste(img, rays, m)
    shade(img, m, OUT, 0, -14, 120)

def glow(img, pts, color=(130, 255, 60), w=5, alpha=220):
    l = blank()
    d = ImageDraw.Draw(l)
    d.line(sc(pts), fill=color + (alpha,), width=w*3*S, joint='curve')
    img.alpha_composite(l.filter(ImageFilter.GaussianBlur(w*1.6*S)))
    d = ImageDraw.Draw(img)
    d.line(sc(pts), fill=color + (255,), width=w*S, joint='curve')
    d.line(sc(pts), fill=(240, 255, 190, 255), width=max(1, w*S//3), joint='curve')

def vein(img, start, ang, length, rnd, w=4, clip=None):
    l = blank()
    def walk(p, a, n, w):
        pts = [p]
        for i in range(n):
            a += rnd.uniform(-34, 34)
            p = (p[0] + math.cos(math.radians(a))*22, p[1] + math.sin(math.radians(a))*22)
            pts.append(p)
            if w > 2 and rnd.random() < .28:
                walk(p, a + rnd.choice((-60, 60)), max(1, n - i - 2), w - 2)
        glow(l, pts, w=w, alpha=170)
    walk(start, ang, int(length/22), w)
    paste(img, l, clip) if clip else img.alpha_composite(l)

def body(img, pts, stops, rnd, scale_r=15):
    p = smooth(pts)
    m = mask_of(p)
    outline(img, m, 4)
    paste(img, gradient(stops), m)
    # nhiễu loang + vảy
    noise = Image.fromarray(np.random.default_rng(3).integers(0, 255, (H//6, W//6), dtype=np.uint8), 'L').resize(SIZE, Image.BICUBIC)
    dark = Image.new('RGBA', SIZE, (60, 4, 16, 0))
    dark.putalpha(noise.point(lambda v: max(0, v - 120)))
    paste(img, dark, m)
    scales = blank()
    d = ImageDraw.Draw(scales)
    xs, ys = [q[0] for q in p], [q[1] for q in p]
    row, y = 0, min(ys)
    while y < max(ys):
        x = min(xs) + (scale_r if row % 2 else 0)
        while x < max(xs):
            r = scale_r*rnd.uniform(.8, 1.15)
            box = sc([(x-r, y-r), (x+r, y+r)])
            d.arc(box, 100, 260, fill=(50, 0, 14, 190), width=3*S)
            d.arc(sc([(x-r+4, y-r+3), (x+r+4, y+r-3)]), 120, 240, fill=(255, 176, 92, 120), width=2*S)
            x += scale_r*1.7
        y += scale_r*1.05
        row += 1
    paste(img, scales, m)
    shade(img, m, (30, 0, 14), 0, -60, 235, 16)
    shade(img, m, (255, 190, 110), 0, 16, 210, 4)
    return m

def teeth(img, a, b, n, h, down, rnd, lean=14):
    d = ImageDraw.Draw(img)
    for i in range(n):
        t = (i + .5)/n
        x, y = a[0] + (b[0]-a[0])*t, a[1] + (b[1]-a[1])*t
        k = h*(rnd.uniform(.85, 1.25) if i % 3 == 0 else rnd.uniform(.4, .75))
        ang = (90 + lean) if down else (-90 - lean)
        pts = curve((x, y), ang, k, -lean*2 if down else lean*2, 8)
        taper(d, pts, k*.24 + 4, 2, OUT + (255,))
        taper(d, pts, k*.24, 1, (236, 224, 196, 255))
        taper(d, [(px - 1.5, py) for px, py in pts], k*.07, 1, (255, 255, 244, 255))

def eye(img, c, r):
    x, y = c
    halo = blank()
    ImageDraw.Draw(halo).ellipse(sc([(x-r*2, y-r*2), (x+r*2, y+r*2)]), fill=(150, 255, 60, 140))
    img.alpha_composite(halo.filter(ImageFilter.GaussianBlur(r*.7*S)))
    d = ImageDraw.Draw(img)
    for k, col in ((1.35, OUT), (1.0, (110, 190, 30)), (.72, (196, 245, 60)), (.42, (245, 255, 160))):
        d.ellipse(sc([(x-r*k, y-r*k*.82), (x+r*k, y+r*k*.82)]), fill=col + (255,))
    d.polygon(sc([(x-r*.1, y-r*.78), (x+r*.2, y), (x-r*.1, y+r*.78), (x-r*.36, y)]), fill=(12, 24, 4, 255))
    d.ellipse(sc([(x+r*.25, y-r*.5), (x+r*.5, y-r*.25)]), fill=(255, 255, 255, 255))

BONE = ((196, 164, 126), (246, 230, 196))
BONE_D = ((134, 92, 78), (196, 160, 130))
CORAL = ((172, 22, 30), (255, 110, 60))
HOT = ((214, 72, 22), (255, 184, 70))
FIN_RED = ((92, 6, 22), (188, 26, 30), (246, 98, 24), (255, 190, 60))
FIN_HOT = ((110, 8, 20), (224, 56, 22), (255, 142, 26), (255, 224, 90))
FIN_DARK = ((48, 2, 18), (116, 10, 34), (204, 34, 34), (250, 120, 46))

def mouth(img, rnd, hinge, snout, jaw_tip, teeth_n=10, th=44):
    """Khoang miệng há + hàm dưới + răng."""
    d = ImageDraw.Draw(img)
    cav = [hinge, ((hinge[0]+snout[0])/2, (hinge[1]+snout[1])/2 - 8), snout, (snout[0]-24, snout[1]+40),
           (jaw_tip[0], jaw_tip[1]-14), ((hinge[0]+jaw_tip[0])/2, (hinge[1]+jaw_tip[1])/2 - 12)]
    d.polygon(sc(smooth(cav)), fill=(44, 2, 14, 255))
    teeth(img, ((hinge[0]+snout[0])/2, (hinge[1]+snout[1])/2 - 2), (snout[0]-4, snout[1]+6), teeth_n, th, True, rnd)
    lower = [hinge, ((hinge[0]+jaw_tip[0])/2, (hinge[1]+jaw_tip[1])/2 - 4), jaw_tip, (jaw_tip[0]+8, jaw_tip[1]+22),
             ((hinge[0]+jaw_tip[0])/2 - 6, (hinge[1]+jaw_tip[1])/2 + 56), (hinge[0]-40, hinge[1]+44)]
    teeth(img, ((hinge[0]+jaw_tip[0])/2 - 10, (hinge[1]+jaw_tip[1])/2 - 6), (jaw_tip[0], jaw_tip[1]-4), teeth_n - 1, th*.95, False, rnd)
    body(img, lower, [(snout[1]-20, (206, 44, 34)), (jaw_tip[1]+30, (112, 14, 30))], rnd, 11)
    for i in range(5):                                            # gai dưới cằm
        t = .15 + i*.18
        x = hinge[0] + (jaw_tip[0]-hinge[0])*t
        y = hinge[1] + (jaw_tip[1]-hinge[1])*t + 46
        spike(img, (x, y), 112 + rnd.uniform(-14, 14), rnd.uniform(36, 70), 14, -26, BONE_D)

def thorn_crown(img, rnd, line, n, length, cols, ang=(-150, -118), width=18, branches=2):
    for i in range(n):
        t = i/(n - 1)
        k = t*(len(line) - 1)
        a, b = line[int(k)], line[min(int(k) + 1, len(line) - 1)]
        p = (a[0] + (b[0]-a[0])*(k % 1), a[1] + (b[1]-a[1])*(k % 1))
        spike(img, p, rnd.uniform(*ang), length*rnd.uniform(.65, 1.2)*(1 - .25*abs(t - .6)),
              width*rnd.uniform(.8, 1.15), rnd.uniform(-40, -12), cols, rnd, branches)

# ------------------------------------------------------------ 3 kiểu (đầu quay sang phải, lật lại sau)
def variant_coral(rnd):                   # 1: gai san hô, sát hình mẫu nhất
    img = blank()
    fin(img, [(360,345),(250,270),(70,150),(150,260),(120,330),(215,345),(200,365),(95,420),(165,440),(60,565),(250,450),(360,390)],
        (370,368), [(80,155),(140,250),(130,325),(110,420),(75,555),(210,465)], rnd, FIN_HOT, 34)
    fin(img, [(520,290),(400,110),(470,165),(500,60),(560,140),(640,50),(660,150),(760,90),(740,210),(850,180),(820,280)],
        (660,330), [(400,115),(500,65),(640,55),(755,95),(845,185)], rnd, FIN_RED, 22)
    fin(img, [(560,430),(480,520),(350,650),(500,590),(520,660),(600,560),(650,450)], (620,430), [(355,645),(515,655),(440,590),(595,560)], rnd, FIN_DARK, 12)
    m = body(img, [(340,350),(480,295),(640,262),(800,270),(920,310),(1040,362),(1100,385),(990,405),(880,430),(900,500),(780,520),(620,500),(470,430),(345,388)],
             [(260,(120,8,28)),(360,(206,36,30)),(440,(246,112,22)),(520,(255,188,48))], rnd)
    for x in range(520, 850, 52):                                 # sườn xương
        spike(img, (x, 318 + (x-700)**2/2600), 104 + rnd.uniform(-6, 6), 150 - abs(x-680)*.25, 15, 34, BONE_D)
    for s, a, L in (((380,368),2,360),((600,420),-14,300),((520,340),18,260),((760,460),-150,220)):
        vein(img, s, a, L, rnd, 5, m)
    mouth(img, rnd, (880,428), (1100,388), (1055,522), 11, 46)
    thorn_crown(img, rnd, [(560,286),(700,265),(820,278),(920,315),(1000,348)], 11, 135, CORAL)
    thorn_crown(img, rnd, [(640,300),(760,296),(880,322),(975,350)], 8, 92, BONE, (-156,-126), 13, 1)
    fin(img, [(700,430),(620,520),(500,600),(640,560),(660,615),(730,540),(800,455)], (760,430), [(505,598),(655,610),(590,560),(725,540)], rnd, FIN_HOT, 10)
    for i in range(7):
        spike(img, (770 + i*26, 380 - i*3), 158 + i*5, 110 - i*5, 15, 30, HOT if i % 2 else BONE, rnd, 1)
    P = lambda p: ImageDraw.Draw(img).polygon(sc(smooth(p)), fill=(150, 22, 30, 255), outline=OUT + (255,), width=3*S)
    P([(900,338),(960,312),(1045,362),(1103,386),(1040,392),(980,370),(930,368)])
    spike(img, (1045,368), -40, 70, 17, -30, BONE)
    eye(img, (952,362), 24)
    glow(img, [(900,400),(930,418),(960,405),(990,420)], w=4)
    return img

def variant_skeleton(rnd):                # 2: lộ lồng xương, ruột phát sáng, vây dài tơi
    img = blank()
    fin(img, [(380,350),(230,230),(40,90),(150,240),(40,270),(200,340),(30,380),(190,385),(70,500),(230,450),(60,640),(300,450),(390,385)],
        (390,368), [(45,95),(45,270),(35,380),(72,498),(65,632)], rnd, FIN_DARK, 46, 20)
    fin(img, [(480,300),(330,190),(420,200),(380,90),(520,180),(540,60),(640,190),(720,90),(750,220),(860,190),(820,290)],
        (650,320), [(335,192),(382,95),(540,66),(718,95),(855,192)], rnd, FIN_DARK, 36, 18)
    m = body(img, [(360,352),(500,310),(660,268),(820,275),(940,320),(1050,365),(1095,388),(990,405),(880,428),(890,490),(760,505),(620,465),(480,405),(362,388)],
             [(268,(78,6,24)),(360,(150,20,30)),(440,(214,62,22)),(510,(250,140,36))], rnd, 13)
    # khoang bụng rỗng phát sáng
    hollow = smooth([(520,355),(660,330),(800,345),(840,420),(770,468),(640,450),(545,405)])
    hm = mask_of(hollow)
    paste(img, Image.new('RGBA', SIZE, (26, 2, 12, 255)), hm)
    core = blank()
    ImageDraw.Draw(core).ellipse(sc([(640,360),(760,450)]), fill=(150, 255, 40, 230))
    paste(img, core.filter(ImageFilter.GaussianBlur(26*S)), hm)
    spine = curve((380,368), -14, 520, 22, 30)
    taper(ImageDraw.Draw(img), spine, 34, 26, OUT + (255,))
    taper(ImageDraw.Draw(img), spine, 26, 19, BONE[0] + (255,))
    for i in range(2, 30, 2):
        spike(img, spine[i], -100 - rnd.uniform(0, 30), 40 + 45*math.sin(i/30*math.pi), 14, -30, BONE)
    for i in range(8, 26, 3):
        x, y = spine[i]
        spike(img, (x, y+6), 62, 118, 19, 76, BONE)
    for s, a, L in (((390,370),-6,200),((820,450),-20,120),((470,400),24,180)):
        vein(img, s, a, L, rnd, 5, m)
    mouth(img, rnd, (875,425), (1095,390), (1040,540), 12, 56)
    thorn_crown(img, rnd, [(720,268),(830,278),(930,318),(1010,352)], 9, 150, BONE, (-160,-128), 17, 2)
    fin(img, [(700,450),(560,560),(420,690),(580,610),(590,690),(680,580),(790,470)], (750,440), [(425,685),(588,682),(520,610),(678,578)], rnd, FIN_RED, 16, 18)
    for p, a in (((905,322),-112),((950,338),-84),((995,356),-62)):
        spike(img, p, a, 82, 22, -44, BONE_D, rnd, 1)
    ImageDraw.Draw(img).polygon(sc(smooth([(885,345),(955,320),(1040,365),(1098,388),(1030,398),(965,375),(905,380)])), fill=(92, 10, 26, 255), outline=OUT + (255,), width=4*S)
    eye(img, (955,364), 27)
    glow(img, [(865,400),(905,385),(930,402)], w=4)
    return img

def variant_armor(rnd):                   # 3: đầu giáp tảng, hàm to, vương miện gai
    img = blank()
    fin(img, [(400,335),(320,255),(150,140),(215,260),(170,305),(280,355),(175,430),(235,445),(145,580),(320,470),(410,400)],
        (415,368), [(155,145),(178,305),(180,430),(150,575)], rnd, FIN_HOT, 26)
    fin(img, [(540,265),(450,110),(560,165),(590,40),(660,150),(760,45),(760,170),(880,110),(850,250)],
        (680,310), [(452,115),(590,46),(756,50),(876,115)], rnd, FIN_RED, 20)
    fin(img, [(560,480),(430,580),(330,680),(500,630),(550,685),(610,590),(680,500)], (640,480), [(335,675),(548,680),(470,620)], rnd, FIN_DARK, 10)
    m = body(img, [(390,340),(500,270),(660,232),(830,244),(960,300),(1090,362),(1120,395),(990,412),(890,436),(915,540),(790,575),(620,550),(490,470),(395,398)],
             [(232,(104,6,26)),(350,(196,30,30)),(470,(240,96,22)),(575,(255,180,46))], rnd, 19)
    for s, a, L in (((420,370),0,330),((560,470),-24,260),((640,300),30,220),((780,520),-120,180)):
        vein(img, s, a, L, rnd, 6, m)
    mouth(img, rnd, (885,434), (1120,398), (1090,566), 10, 62)
    def plate(p, col):
        q = smooth(p, 6)
        pm = mask_of(q)
        outline(img, pm, 4)
        paste(img, Image.new('RGBA', SIZE, col + (255,)), pm)
        shade(img, pm, (36, 2, 14), 0, -22, 220, 5)
        shade(img, pm, (255, 160, 100), 4, 9, 235, 2)
    thorn_crown(img, rnd, [(540,262),(680,232),(830,245),(940,295),(1040,348)], 12, 150, BONE, (-145,-108), 24, 1)
    plate([(700,250),(820,240),(850,330),(790,420),(720,380),(690,310)], (132, 16, 34))
    plate([(800,245),(940,292),(970,352),(900,372),(830,356),(815,300)], (176, 30, 32))
    plate([(910,290),(1040,340),(1125,392),(1040,404),(960,380),(920,350)], (206, 52, 34))
    plate([(770,400),(850,380),(900,440),(860,520),(800,500)], (150, 20, 34))
    for p, a, L in (((760,300),-170,120),((790,360),172,140),((830,430),160,130),((860,490),140,90)):
        spike(img, p, a, L, 22, 36, HOT, rnd, 1)
    spike(img, (1060,372), -34, 96, 26, -46, BONE)
    spike(img, (1000,348), -62, 110, 24, -40, BONE)
    fin(img, [(720,470),(610,560),(490,650),(650,600),(690,660),(750,570),(820,490)], (780,465), [(495,645),(688,655),(600,590)], rnd, FIN_HOT, 8)
    eye(img, (962,372), 22)
    d = ImageDraw.Draw(img)
    taper(d, curve((905,345), 6, 120, 34), 20, 6, OUT + (255,))
    glow(img, [(850,300),(880,330),(870,352),(900,372)], w=4)
    return img

def finish(img):
    img = img.transpose(Image.FLIP_LEFT_RIGHT)
    return img.resize((W, H), Image.LANCZOS)

if __name__ == '__main__':
    F = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/' + ('segoeuib.ttf' if b else 'segoeui.ttf'), s)
    rows = (('1. Gai san hô', 'Sát hình mẫu nhất: gai đỏ phân nhánh, sườn xương, vây lửa', variant_coral, 'fish_v1'),
            ('2. Xương rỗng', 'Lộ cột sống, bụng rỗng phát sáng, vây dài rách tơi', variant_skeleton, 'fish_v2'),
            ('3. Giáp tảng', 'Đầu bọc giáp, hàm to, vương miện gai xương', variant_armor, 'fish_v3'))
    board = Image.new('RGB', (1240, 2340), (6, 20, 36))
    for i, (title, note, fn, key) in enumerate(rows):
        fish = finish(fn(random.Random(17 + i*5)))
        fish.save(key + '.png')
        y = 10 + i*776
        d = ImageDraw.Draw(board)
        d.rectangle([10, y, 1230, y + 766], fill=(12, 36, 58), outline=(50, 100, 140), width=2)
        board.paste(fish, (20, y + 40), fish)
        d.text((34, y + 16), title, font=F(36), fill=(255, 255, 255))
        d.text((34, y + 66), note, font=F(22, False), fill=(170, 200, 225))
        print(key, flush=True)
    board.save('fish_detail.png')
