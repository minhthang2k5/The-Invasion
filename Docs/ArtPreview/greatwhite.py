import json, math, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
import numpy as np
import fish2 as f

W, H, S = 720, 320, f.S
f.W, f.H, f.SIZE = W, H, (W*S, H*S)
EDGE = (10, 14, 24)

def fill_poly(img, pts, stops, w=3, sm=True, shade=True):
    p = f.smooth(pts, 10) if sm else pts
    m = f.mask_of(p)
    l = Image.new('RGBA', f.SIZE, EDGE + (0,)); l.putalpha(m.filter(ImageFilter.MaxFilter(w*S*2 + 1)))
    img.alpha_composite(l)
    f.paste(img, f.gradient(stops), m)
    if shade:
        f.shade(img, m, (8, 14, 30), 0, -16, 170, 5)
        f.shade(img, m, (255, 255, 255), 0, 8, 130, 2)
    return m

def speckle(img, m, col, n, seed, rmax=2.0, al=110):
    rnd = random.Random(seed); l = Image.new('RGBA', f.SIZE, (0, 0, 0, 0)); d = ImageDraw.Draw(l)
    box = m.getbbox()
    for _ in range(n):
        x, y = rnd.uniform(box[0], box[2])/S, rnd.uniform(box[1], box[3])/S
        r = rnd.uniform(.5, rmax)
        d.ellipse(f.sc([(x-r, y-r), (x+r, y+r)]), fill=col + (rnd.randint(40, al),))
    f.paste(img, l, m)

def stroke(img, pts, col, w):
    ImageDraw.Draw(img).line(f.sc(pts), fill=col, width=max(1, int(w*S)), joint='curve')

def rivet(img, x, y, r=4):
    d = ImageDraw.Draw(img)
    d.ellipse(f.sc([(x-r, y-r), (x+r, y+r)]), fill=(150, 162, 186, 255), outline=EDGE + (255,), width=S)
    d.ellipse(f.sc([(x-r*.45, y-r*.55), (x, y-r*.1)]), fill=(240, 246, 255, 255))

def light(img, pts, w=4, col=(60, 180, 255)):
    f.glow(img, pts, col, int(w), 200) if False else None
    g = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
    ImageDraw.Draw(g).line(f.sc(pts), fill=col + (230,), width=int(w*3*S), joint='curve')
    img.alpha_composite(g.filter(ImageFilter.GaussianBlur(w*1.6*S)))
    stroke(img, pts, col + (255,), w); stroke(img, pts, (230, 250, 255, 255), w/3)

def tooth(img, a, b, tip):
    d = ImageDraw.Draw(img)
    d.polygon(f.sc([a, b, tip]), fill=(248, 246, 236, 255), outline=(40, 14, 22, 255), width=S)
    mid = ((a[0]+b[0])/2, (a[1]+b[1])/2)
    d.line(f.sc([mid, (mid[0] + (tip[0]-mid[0])*.8, mid[1] + (tip[1]-mid[1])*.8)]), fill=(196, 190, 176, 255), width=S)

def row_teeth(img, line, n, h, down, lean=4):
    """Răng tam giác to nhỏ xen kẽ dọc đường cong hàm."""
    pts = f.smooth(line, 30, closed=False)
    L = [0]
    for i in range(1, len(pts)): L.append(L[-1] + math.dist(pts[i-1], pts[i]))
    def at(s):
        i = min(range(len(L)), key=lambda k: abs(L[k] - s)); return pts[i]
    step = L[-1]/n
    for i in range(n):
        a, b = at(i*step), at((i + .92)*step)
        k = h*(1 if i % 3 else .72)*(.7 + .5*math.sin(math.pi*(i + .5)/n))
        tip = ((a[0]+b[0])/2 - lean, (a[1]+b[1])/2 + (k if down else -k))
        tooth(img, a, b, tip)

def eye(img, x, y, r, glow_col=None):
    d = ImageDraw.Draw(img)
    if glow_col:
        h = Image.new('RGBA', f.SIZE, (0, 0, 0, 0))
        ImageDraw.Draw(h).ellipse(f.sc([(x-r*2.4, y-r*2.4), (x+r*2.4, y+r*2.4)]), fill=glow_col + (170,))
        img.alpha_composite(h.filter(ImageFilter.GaussianBlur(r*.8*S)))
    d.ellipse(f.sc([(x-r*1.45, y-r*1.25), (x+r*1.45, y+r*1.25)]), fill=(58, 70, 92, 255), outline=EDGE + (255,), width=S*2)
    d.ellipse(f.sc([(x-r, y-r), (x+r, y+r)]), fill=((glow_col or (12, 12, 20)) + (255,)))
    d.ellipse(f.sc([(x-r*.55, y-r*.55), (x+r*.55, y+r*.55)]), fill=(4, 4, 10, 255))
    d.ellipse(f.sc([(x+r*.1, y-r*.6), (x+r*.55, y-r*.15)]), fill=(255, 255, 255, 255))
    stroke(img, [(x-r*2.2, y-r*1.5), (x, y-r*1.75), (x+r*2, y-r*.9)], EDGE + (255,), 4.5)

GREY = [(30, (132, 150, 176)), (100, (92, 108, 134)), (150, (66, 80, 104)), (220, (46, 56, 78))]
FIN = [(20, (150, 166, 190)), (90, (88, 102, 128)), (200, (58, 68, 92)), (300, (36, 44, 64))]
BELLY = [(100, (255, 255, 255)), (160, (230, 238, 248)), (230, (156, 172, 198))]
METAL = [(130, (96, 108, 136)), (190, (50, 58, 80)), (290, (24, 28, 44))]

def gun_parts(img):
    """Báng tay, cò và hộp đạn: phần máy móc dưới bụng cá."""
    fill_poly(img, [(196,176),(276,170),(262,238),(236,248),(204,232)], METAL, sm=False)        # tay cầm sau
    for y in (192, 206, 220):
        stroke(img, [(214, y), (252, y - 4)], (140, 154, 182, 255), 4)
    stroke(img, [(276,182),(296,196),(284,214),(262,214)], EDGE + (255,), 6)                    # vòng cò
    stroke(img, [(280,184),(276,200)], (210, 220, 240, 255), 5)
    fill_poly(img, [(338,176),(398,172),(424,268),(388,286),(352,262)], METAL, sm=False)        # hộp đạn
    light(img, [(370,196),(394,262)], 5)
    for k in range(3): rivet(img, 350 + k*8, 188 + k*26, 3)
    fill_poly(img, [(420,168),(496,162),(488,200),(430,206)], METAL, sm=False)                   # ốp tay trước
    for x in (436, 452, 468): stroke(img, [(x, 176), (x - 4, 198)], (20, 24, 38, 255), 5)

def tail_stock(img, stops=FIN):
    m = fill_poly(img, [(128,132),(92,110),(52,70),(20,40),(48,96),(62,132),(50,176),(16,236),(62,210),(104,170),(132,160)], stops, sm=False)
    for a, b in (((112,132),(40,62)), ((112,142),(46,110)), ((114,150),(38,210))):
        stroke(img, [a, b], (20, 28, 46, 200), 2.5)
    speckle(img, m, (16, 24, 40), 70, 4)
    fill_poly(img, [(112,126),(180,110),(186,176),(118,166)], METAL, sm=False)                   # khớp nối
    for x in (132, 150, 168):
        stroke(img, [(x, 120), (x + 3, 168)], (14, 18, 30, 255), 6)

def fins(img):
    m = fill_poly(img, [(330,96),(318,56),(292,20),(266,8),(316,20),(372,52),(424,92)], FIN)     # vây lưng
    for k in range(5): stroke(img, [(344 + k*14, 88), (288 + k*12, 22 + k*9)], (38, 48, 70, 190), 2)
    speckle(img, m, (16, 24, 40), 60, 9)
    fill_poly(img, [(150,112),(140,92),(172,108)], FIN)                                          # vây lưng phụ

def pectoral(img):
    m = fill_poly(img, [(386,178),(356,224),(300,270),(262,286),(320,284),(400,252),(466,184)], FIN)
    for k in range(5): stroke(img, [(456 - k*16, 188 + k*2), (290 + k*24, 280 - k*7)], (36, 46, 68, 170), 2)
    speckle(img, m, (14, 20, 36), 90, 12)

def shark_body(img, open_jaw=1.0):
    d = ImageDraw.Draw(img)
    top = [(172,110),(260,92),(356,82),(452,84),(540,96),(620,112),(682,126),(712,136)]
    bottom = [(690,142),(610,150),(548,152),(520,178),(440,196),(330,190),(236,178),(176,164)]
    m = fill_poly(img, top + bottom, GREY)
    speckle(img, m, (18, 26, 44), 420, 1)
    speckle(img, m, (200, 214, 236), 160, 2, 1.6, 90)
    # bụng trắng, đường phân chia răng cưa đặc trưng của cá mập trắng
    rnd = random.Random(7)
    edge = [(176,150)]
    for i in range(1, 24):
        x = 176 + i*16
        edge.append((x, 146 - 22*min(1, i/18) + rnd.uniform(-7, 7) + 8*math.sin(i*1.9)))
    belly = edge + [(575,142),(520,178),(440,196),(330,190),(236,178),(176,164)]
    bm = ImageChops.multiply(f.mask_of(belly), m)
    f.paste(img, f.gradient(BELLY), bm)
    f.shade(img, m, (30, 44, 76), 0, -18, 150, 6)
    speckle(img, bm, (120, 136, 164), 120, 5, 1.6, 120)
    for i in range(5):                                                                          # 5 khe mang
        x = 444 - i*19
        stroke(img, f.curve((x + 6, 108 + i*2), 102, 62 - i*3, -30), (16, 22, 38, 255), 4.5)
        stroke(img, f.curve((x + 11, 110 + i*2), 102, 58 - i*3, -30), (196, 210, 234, 170), 1.6)
    for seg in ([(226,110),(262,126),(258,142)], [(486,104),(512,118)], [(492,98),(522,114)], [(498,94),(526,106)]):
        stroke(img, seg, (206, 220, 240, 210), 1.8)                                             # sẹo
    stroke(img, f.smooth([(180,134),(300,118),(420,108),(540,112)], 10, closed=False), (170, 188, 216, 140), 1.6)

def head(img, gape=1.0):
    """Miệng há: lợi đỏ, hai hàng răng, hàm dưới trắng."""
    d = ImageDraw.Draw(img)
    drop = 30*gape
    cav = [(522,146),(590,142),(696,137),(680,160 + drop*.6),(640,178 + drop),(580,182 + drop*.6),(528,170)]
    fill_poly(img, cav, [(130, (132, 24, 46)), (175, (72, 8, 30)), (230, (34, 2, 18))], shade=False)
    d.ellipse(f.sc([(548,150),(600,172)]), fill=(28, 0, 14, 255))
    light(img, [(596,160 + drop*.3),(690,152 + drop*.2)], 5)                                    # nòng trong họng
    stroke(img, [(526,146),(580,142),(640,141),(696,137)], (190, 60, 76, 255), 7)                # lợi trên
    row_teeth(img, [(540,156),(600,154),(660,150),(686,142)], 7, 15, True, 2)
    row_teeth(img, [(532,146),(590,143),(650,142),(694,138)], 9, 26, True, 5)
    low = [(516,160),(560,176 + drop*.6),(620,176 + drop),(668,162 + drop),(656,188 + drop),(596,206 + drop),(530,196 + drop*.4),(496,172)]
    m = fill_poly(img, low, BELLY)
    speckle(img, m, (110, 128, 158), 70, 8)
    gum = [(526,160),(566,175 + drop*.6),(620,175 + drop),(664,162 + drop)]
    stroke(img, f.smooth(gum, 10, closed=False), (190, 60, 76, 255), 6)
    row_teeth(img, [(548,170 + drop*.6),(600,172 + drop*.9),(646,166 + drop*.9)], 6, 12, False, 0)
    row_teeth(img, gum, 9, 19, False, -2)
    eye(img, 590, 116, 9)
    for x, y in ((662,126),(674,129),(668,134),(652,130),(684,133),(656,122)):                  # lỗ cảm giác ở mõm
        d.ellipse(f.sc([(x-1.6, y-1.6), (x+1.6, y+1.6)]), fill=(20, 28, 46, 255))
    stroke(img, [(668,122),(680,126)], EDGE + (255,), 3)                                         # lỗ mũi

def blank(): return Image.new('RGBA', f.SIZE, (0, 0, 0, 0))

def natural():                       # 1: cá mập trắng như ngoài đời
    img = blank(); tail_stock(img); fins(img); gun_parts(img); shark_body(img); head(img, 1.0); pectoral(img)
    return img

def armored():                       # 2: bọc giáp cơ khí cùng kiểu bộ giáp
    img = blank(); tail_stock(img, [(20,(236,242,252)),(120,(168,182,208)),(280,(90,104,134))]); fins(img); gun_parts(img); shark_body(img); head(img, .8)
    PLATE = [(20,(255,255,255)),(100,(212,222,240)),(200,(128,144,176))]
    fill_poly(img, [(196,104),(300,86),(392,80),(470,86),(452,112),(330,108),(214,126)], PLATE, sm=False)     # giáp lưng
    fill_poly(img, [(504,90),(600,106),(676,124),(650,132),(590,100),(560,118),(512,112)], PLATE, sm=False)   # giáp mõm
    fill_poly(img, [(214,140),(330,128),(352,150),(330,172),(232,168)], PLATE, sm=False)                       # giáp hông
    fill_poly(img, [(318,54),(296,26),(336,36),(380,72),(350,76)], PLATE, sm=False)
    light(img, [(222,112),(312,96),(440,92)], 5); light(img, [(232,152),(318,146),(336,158)], 4)
    light(img, [(300,32),(352,66)], 4); light(img, [(620,108),(664,124)], 3)
    for x, y in ((214,120),(300,94),(388,88),(456,90),(228,160),(316,166),(344,148),(524,100),(560,108)):
        rivet(img, x, y)
    fill_poly(img, [(248,62),(392,58),(404,76),(250,82)], METAL, sm=False)                                    # ống ngắm
    fill_poly(img, [(392,54),(416,56),(420,78),(398,80)], METAL, sm=False)
    light(img, [(416,60),(419,74)], 5)
    return img

def predator():                      # 3: hàm khổng lồ đang đớp, đầy sẹo
    img = blank(); tail_stock(img); fins(img); gun_parts(img); shark_body(img, 1.6); head(img, 2.1); pectoral(img)
    for seg in ([(540,92),(574,128),(566,134)], [(560,90),(596,124)], [(390,104),(424,150),(416,164)], [(250,112),(296,150)]):
        stroke(img, seg, (178, 40, 56, 255), 3.6); stroke(img, seg, (246, 208, 214, 230), 1.3)
    eye(img, 590, 116, 9, (255, 60, 50))
    return img

# ---------- render ----------
ART = 'D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/Characters/PlayerBasicSuit/'
K, PX, PY = .2475, 850, 480          # giống gen_suit
OX, OY = 824, 436                    # gốc khung vẽ súng trong tọa độ mô hình

def held(gun):
    data = json.load(open(ART + 'hand_poses.json'))
    h = next(p for p in data['frames'] if p['anim'] == 'shoot' and p['frame'] == 0)
    small = gun.resize((round(W*K), round(H*K)), Image.LANCZOS)
    gx, gy = (1062 - OX)*K, (620 - OY)*K
    tx, ty = 576/2 + h['x']*180, 480/2 - h['y']*180
    out = Image.open(ART + 'player_basic_shoot_00.png').convert('RGBA')
    layer = Image.new('RGBA', out.size, (0, 0, 0, 0)); layer.paste(small, (round(tx - gx), round(ty - gy)))
    out.alpha_composite(layer)
    out.alpha_composite(Image.open(ART + 'player_basic_shoot_arm_00.png').convert('RGBA'))
    return out

rows = (('1. Cá mập trắng nguyên bản', 'Lưng xám, bụng trắng răng cưa, 5 khe mang, hai hàng răng, nòng trong họng', natural),
        ('2. Cá mập trắng bọc giáp', 'Thêm giáp trắng, đinh tán, đèn xanh và ống ngắm cùng kiểu bộ giáp', armored),
        ('3. Cá mập trắng săn mồi', 'Hàm há hết cỡ, mắt đỏ, đầy sẹo, hung dữ nhất', predator))
F = lambda s, b=True: ImageFont.truetype('C:/Windows/Fonts/' + ('segoeuib.ttf' if b else 'segoeui.ttf'), s)
board = Image.new('RGBA', (1420, 1290), (6, 20, 36, 255))
for i, (title, note, fn) in enumerate(rows):
    y = 10 + i*426
    d = ImageDraw.Draw(board)
    d.rectangle([10, y, 1410, y + 416], fill=(20, 62, 94, 255), outline=(50, 100, 140, 255), width=2)
    d.text((34, y + 14), title, font=F(32), fill=(255, 255, 255))
    d.text((34, y + 56), note, font=F(19, False), fill=(175, 205, 230))
    gun = fn().resize((W, H), Image.LANCZOS)
    gun.save(f'gw_{i + 1}.png')
    board.alpha_composite(gun.resize((828, 368), Image.LANCZOS), (30, y + 80))
    d = ImageDraw.Draw(board)
    d.text((900, y + 56), 'Nhân vật cầm thử', font=F(19, False), fill=(142, 170, 200))
    ph = held(gun).crop((60, 100, 500, 400))
    board.alpha_composite(ph.resize((506, 345), Image.LANCZOS), (895, y + 76))
board.convert('RGB').save('greatwhite.png')
