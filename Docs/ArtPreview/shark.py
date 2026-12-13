import math, random, colorsys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont
import fish2 as f

W, H, S = 820, 340, f.S
f.W, f.H, f.SIZE = W, H, (W*S, H*S)
N = 12                                                   # số frame, lặp khít

def rgb(h, s=1.0, v=1.0): return tuple(int(c*255) for c in colorsys.hsv_to_rgb(h % 1, s, v))

def hue_image(shift, sat=.85, val=1.0):
    """Dải cầu vồng chạy theo chiều ngang."""
    x = np.linspace(0, 1, W*S)
    cols = np.array([rgb(v*1.1 - shift, sat, val) for v in x], np.uint8)
    return Image.fromarray(np.repeat(cols[None], H*S, 0), 'RGB').convert('RGBA')

# hình cá mập, mũi quay sang phải, mũi ở x=780
BODY = [(780,170),(735,142),(660,122),(580,116),(505,125),(430,142),(360,160),(300,166),(300,180),(360,190),(440,212),(540,226),(640,224),(700,212),(668,192),(712,180),(755,178)]
JAW  = [(668,192),(700,212),(748,208),(728,232),(668,236),(622,218)]
DORSAL = [(590,120),(548,70),(498,36),(512,86),(500,127)]
PECT = [(575,214),(520,270),(455,300),(480,248),(505,214)]
TAIL = [(318,172),(258,128),(206,66),(214,126),(250,170),(230,214),(196,262),(262,224),(318,180)]
FIN2 = [(408,146),(378,120),(366,150)]
PARTS = (DORSAL, TAIL, FIN2, PECT)

def silhouette():
    m = Image.new('L', f.SIZE, 0)
    for p in (*PARTS, BODY, JAW):
        m = ImageChops.lighter(m, f.mask_of(f.smooth(p, 8)))
    return m

def solid(img, pts, color, w=3, edge=(12, 16, 36)):
    q = f.smooth(pts, 8); m = f.mask_of(q)
    l = Image.new('RGBA', f.SIZE, edge + (0,)); l.putalpha(m.filter(ImageFilter.MaxFilter(w*S*2 + 1)))
    img.alpha_composite(l)
    f.paste(img, Image.new('RGBA', f.SIZE, color + (255,)), m)
    return m

def teeth(img, a, b, n, h, down, col=(255, 255, 255)):
    d = ImageDraw.Draw(img)
    for i in range(n):
        t0, t1 = i/n, (i + .9)/n
        p0 = (a[0] + (b[0]-a[0])*t0, a[1] + (b[1]-a[1])*t0)
        p1 = (a[0] + (b[0]-a[0])*t1, a[1] + (b[1]-a[1])*t1)
        k = h*(1 if i % 2 == 0 else .7)
        tip = ((p0[0]+p1[0])/2 - 3, (p0[1]+p1[1])/2 + (k if down else -k))
        d.polygon(f.sc([p0, tip, p1]), fill=col + (255,), outline=(20, 20, 50, 255), width=S)

def mouth_and_eye(img, eye_col, cavity=(20, 6, 40)):
    d = ImageDraw.Draw(img)
    d.polygon(f.sc(f.smooth([(668,192),(712,178),(778,171),(760,190),(726,206),(690,206)], 8)), fill=cavity + (255,))
    teeth(img, (690,185), (774,173), 7, 17, True)
    teeth(img, (682,200), (744,205), 5, 15, False)
    halo = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    ImageDraw.Draw(halo).ellipse(f.sc([(678,132),(722,166)]), fill=eye_col + (200,))
    img.alpha_composite(halo.filter(ImageFilter.GaussianBlur(9*S)))
    d = ImageDraw.Draw(img)
    d.polygon(f.sc([(684,150),(712,141),(718,150),(698,157)]), fill=(255, 255, 255, 255), outline=(12, 16, 36, 255), width=2*S)
    d.polygon(f.sc([(668,140),(722,132),(720,139),(676,150)]), fill=(12, 16, 36, 255))   # chân mày dữ

def gills(img, col):
    d = ImageDraw.Draw(img)
    for x in (610, 588, 566):
        d.line(f.sc(f.curve((x, 150), 105, 52, -34)), fill=col, width=4*S, joint='curve')

def wave(img, ph, amp=20):
    """Uốn đuôi: càng xa mũi dao động càng nhiều."""
    a = np.array(img)
    x = np.arange(W*S)/S
    t = np.clip((620 - x)/420, 0, 1)
    shift = (amp*t**1.5*np.sin(ph + (620 - x)/95)*S).astype(int)
    rows = (np.arange(H*S)[:, None] - shift[None, :]).clip(0, H*S - 1)
    return Image.fromarray(a[rows, np.arange(W*S)[None, :]], 'RGBA')

def glow_of(mask, color_img, radius, alpha):
    l = color_img.copy()
    l.putalpha(mask.filter(ImageFilter.MaxFilter(5*S)).filter(ImageFilter.GaussianBlur(radius*S)).point(lambda v: int(v*alpha/255)))
    return l

def outline_of(img, mask, color_img, w):
    edge = ImageChops.subtract(mask.filter(ImageFilter.MaxFilter(w*S*2 + 1)), mask)
    f.paste(img, color_img, edge)

def shark_rainbow(k):                     # 1: linh hồn cá mập cầu vồng, lửa phía sau
    ph, sh = math.tau*k/N, k/N
    m = silhouette()
    body = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    body.alpha_composite(glow_of(m, hue_image(sh), 16, 235))
    f.paste(body, hue_image(sh, .82, .95), m)
    f.shade(body, m, (30, 0, 90), 0, -46, 170, 12)
    f.shade(body, m, (255, 255, 255), 0, 18, 235, 5)
    outline_of(body, m, hue_image(sh + .15, .25, 1), 3)
    gills(body, (255, 255, 255, 210))
    mouth_and_eye(body, (255, 255, 255))
    body = wave(body, ph)
    out = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    rnd = random.Random(2)                              # lưỡi lửa cầu vồng kéo dài
    flame = Image.new('RGBA', f.SIZE, (0, 0, 0, 0)); d = ImageDraw.Draw(flame)
    for i in range(22):
        y = 176 + (i - 10.5)*9 + rnd.uniform(-6, 6)
        x0 = rnd.uniform(330, 600); L = rnd.uniform(160, 320)*(.75 + .25*math.sin(ph*2 + i*1.7))
        w = rnd.uniform(10, 22)
        hue = i/22 - sh
        d.polygon(f.sc([(x0, y - w/2), (x0 - L*.55, y + 9*math.sin(ph + i) - w*.3), (x0 - L, y + 16*math.sin(ph + i*.8)),
                        (x0 - L*.55, y + 9*math.sin(ph + i) + w*.35), (x0, y + w/2)]), fill=rgb(hue, .9, 1) + (190,))
    out.alpha_composite(flame.filter(ImageFilter.GaussianBlur(10*S)))
    out.alpha_composite(flame.filter(ImageFilter.GaussianBlur(2*S)))
    out.alpha_composite(body)
    d = ImageDraw.Draw(out)
    for i in range(34):                                  # tia lấp lánh
        t = (i*.137 + sh) % 1
        x, y = 640 - 620*t, 176 + math.sin(i*2.3)*120*(.3 + t) + 10*math.sin(ph + i)
        r = (7 - 5*t)*(1 if i % 3 else 1.6)
        d.polygon(f.sc([(x - r*2, y), (x, y - r*.6), (x + r*2, y), (x, y + r*.6)]), fill=rgb(i*.09 - sh, .35, 1) + (int(255*(1 - t)),))
    return out

def shark_water(k):                       # 2: cá mập bằng nước, bọt trắng và xoáy bong bóng
    ph = math.tau*k/N
    m = silhouette()
    body = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    glowc = Image.new('RGBA', f.SIZE, (60, 180, 255, 255))
    body.alpha_composite(glow_of(m, glowc, 14, 190))
    water = f.gradient([(30, (180, 244, 255)), (140, (56, 176, 250)), (240, (14, 84, 196)), (310, (10, 50, 150))])
    water.putalpha(232)
    f.paste(body, water, m)
    for i in range(9):                                   # vân nước chảy dọc thân
        y = 80 + i*24
        pts = [(x, y + 7*math.sin(x/46 + ph + i*1.3)) for x in range(200, 790, 14)]
        line = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
        ImageDraw.Draw(line).line(f.sc(pts), fill=(215, 250, 255, 110 if i % 2 else 180), width=(3 if i % 2 else 5)*S, joint='curve')
        f.paste(body, line.filter(ImageFilter.GaussianBlur(S)), m)
    f.shade(body, m, (240, 255, 255), 0, 16, 255, 3)
    outline_of(body, m, Image.new('RGBA', f.SIZE, (215, 250, 255, 255)), 3)
    gills(body, (220, 250, 255, 230))
    mouth_and_eye(body, (140, 230, 255), (6, 30, 90))
    foam = ImageDraw.Draw(body)
    rnd = random.Random(5)
    for crest in (DORSAL, TAIL, BODY[:6]):
        for p in f.smooth(crest, 5)[::3]:
            r = rnd.uniform(3, 8)*(1 + .3*math.sin(ph + p[0]))
            x, y = p[0] - rnd.uniform(0, 14), p[1] + rnd.uniform(-6, 4)
            foam.ellipse(f.sc([(x - r, y - r), (x + r, y + r)]), fill=(240, 254, 255, rnd.randint(150, 235)))
    body = wave(body, ph, 24)
    out = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    trail = Image.new('RGBA', f.SIZE, (0, 0, 0, 0)); d = ImageDraw.Draw(trail)
    for ph0, col in ((0, (150, 232, 255)), (math.pi, (40, 140, 240))):
        pts = [(470 - 4.6*j, 180 + (20 + 1.5*j)*math.sin(j*.17 - ph + ph0)) for j in range(100)]
        for j in range(len(pts) - 1):
            d.line(f.sc(pts[j:j+2]), fill=col + (int(220*(1 - j/100)),), width=max(1, int(20*(1 - j/100)*S)))
    out.alpha_composite(trail.filter(ImageFilter.GaussianBlur(3*S)))
    out.alpha_composite(body)
    d = ImageDraw.Draw(out)
    for i in range(46):
        t = (i*.0917 + k/N) % 1
        x, y = 520 - 500*t, 180 + (30 + 110*t)*math.sin(i*2.7 + ph)
        r = 3 + (i % 5)*2.2*(1 - t*.5); al = int(240*(1 - t))
        d.ellipse(f.sc([(x - r, y - r), (x + r, y + r)]), outline=(200, 244, 255, al), width=2*S, fill=(90, 200, 250, al//4))
    return out

def shark_mecha(k):                       # 3: cá mập cơ giáp cùng kiểu bộ giáp, phản lực cầu vồng
    ph, sh = math.tau*k/N, k/N
    body = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    WHITE, SHADE, DARK = (232, 240, 252), (138, 154, 186), (52, 62, 90)
    for p in (DORSAL, FIN2):
        solid(body, p, SHADE)
    solid(body, TAIL, WHITE); solid(body, [(300,172),(250,150),(218,100),(238,160),(262,172),(240,196),(222,236),(262,204)], DARK, 2)
    m = solid(body, BODY, WHITE); f.shade(body, m, (86, 104, 150), 0, -42, 255, 1)
    solid(body, [(780,170),(735,142),(660,122),(620,120),(650,150),(700,158),(748,166)], DARK, 2)   # giáp mũi
    solid(body, JAW, SHADE)
    solid(body, [(440,212),(540,226),(640,224),(668,206),(560,204),(470,196),(390,188),(360,190)], DARK, 2)
    solid(body, DORSAL, WHITE); solid(body, [(575,110),(540,72),(510,52),(524,92),(520,116)], DARK, 2)
    solid(body, PECT, WHITE); solid(body, [(545,226),(505,266),(478,282),(494,246),(508,224)], SHADE, 2)
    d = ImageDraw.Draw(body)
    for seg in ([(520,126),(548,170),(530,222)], [(420,146),(446,180),(430,209)], [(345,163),(362,178),(350,189)]):
        d.line(f.sc(seg), fill=(12, 16, 36, 255), width=4*S)
    for x, y in ((540,134),(548,214),(440,152),(446,200),(650,128)):
        d.ellipse(f.sc([(x-5,y-5),(x+5,y+5)]), fill=(160, 176, 206, 255), outline=(12, 16, 36, 255), width=2*S)
    for x in (610, 590, 570):
        d.line(f.sc([(x, 148), (x - 12, 196)]), fill=(12, 16, 36, 255), width=7*S)
    lights = Image.new('RGBA', f.SIZE, (0, 0, 0, 0)); ld = ImageDraw.Draw(lights)
    for seg in ([(372,172),(440,166),(520,160),(560,170)], [(540,82),(520,56),(504,44)], [(266,142),(226,90),(212,74)], [(560,232),(500,276),(468,294)]):
        ld.line(f.sc(seg), fill=(255, 255, 255, 255), width=8*S, joint='curve')
    mask = lights.getchannel('A')
    body.alpha_composite(glow_of(mask, hue_image(sh), 7, 255))
    f.paste(body, hue_image(sh, .55, 1), mask)
    mouth_and_eye(body, rgb(sh, .7, 1), (24, 10, 30))
    body = wave(body, ph, 12)
    out = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    jet = Image.new('RGBA', f.SIZE, (0, 0, 0, 0)); d = ImageDraw.Draw(jet)
    for j, (y, L, w) in enumerate(((150, 230, 30), (178, 320, 46), (208, 210, 30))):
        for i, (scale, width, sat) in enumerate(((1, 1, .9), (.66, .6, .6), (.36, .3, .15))):
            ln = L*scale*(.86 + .14*math.sin(ph*3 + j*2 + i))
            x0 = 330
            d.polygon(f.sc([(x0, y - w*width/2), (x0 - ln, y + 4*math.sin(ph*2 + j)), (x0, y + w*width/2)]), fill=rgb(sh + j*.13 + i*.2, sat, 1) + (235,))
    out.alpha_composite(jet.filter(ImageFilter.GaussianBlur(9*S)))
    out.alpha_composite(jet.filter(ImageFilter.GaussianBlur(S)))
    out.alpha_composite(body)
    return out

rows = (('1. Linh hồn cầu vồng', 'Cá mập bằng năng lượng, kéo lửa cầu vồng, cùng kiểu ô kỹ năng', shark_rainbow),
        ('2. Cá mập nước', 'Nước cuộn thành hình cá mập, bọt trắng và xoáy bong bóng', shark_water),
        ('3. Cá mập cơ giáp', 'Robot cá mập cùng kiểu bộ giáp, đèn và phản lực cầu vồng', shark_mecha))
F = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/' + ('segoeuib.ttf' if b else 'segoeui.ttf'), s)
player = Image.open('D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/Characters/PlayerBasicSuit/player_basic_swim_00.png')
frames = [[fn(k).resize((W, H), Image.LANCZOS) for k in range(N)] for _, _, fn in rows]
out = []
for k in range(N):
    board = Image.new('RGBA', (1240, 1170), (6, 20, 36, 255))
    for i, (title, note, _) in enumerate(rows):
        y = 10 + i*386
        d = ImageDraw.Draw(board)
        d.rectangle([10, y, 1230, y + 376], fill=(10, 32, 54, 255), outline=(50, 100, 140, 255), width=2)
        d.text((30, y + 12), title, font=F(32), fill=(255, 255, 255))
        d.text((30, y + 54), note, font=F(20, False), fill=(170, 200, 225))
        board.alpha_composite(player.resize((346, 288), Image.LANCZOS), (10, y + 90))
        board.alpha_composite(frames[i][k], (400, y + 50))
    out.append(board.convert('RGB'))
out[2].save('shark_options.png')
small = [im.resize((930, 878), Image.LANCZOS) for im in out]
small[0].save('shark_options.gif', save_all=True, append_images=small[1:], duration=80, loop=0)
