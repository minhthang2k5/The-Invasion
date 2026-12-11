"""Giáp cơ bản (nét trơn, cel shading): sinh 8 animation.
Chạy: python gen_suit.py <thư mục frame> <thư mục xem trước>      (cần Pillow, numpy)"""
import json, math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

FW, FH = 576, 480            # kích thước frame (PPU 180 -> 3.2 x 2.67 unit)
SS = 3                       # siêu lấy mẫu
K = 0.2475 * SS              # pixel vẽ trên 1 đơn vị mô hình
PIVOT = (850, 480)           # tâm thân trong mô hình = tâm frame

OUT = (14, 20, 36)
WHITE  = ((226, 233, 244), (132, 146, 176), (255, 255, 255))
WHITE_B= ((142, 156, 184), (84, 96, 126), (182, 198, 224))
DARK   = ((40, 44, 60), (20, 22, 34), (84, 96, 124))
STEEL  = ((90, 104, 134), (52, 60, 84), (148, 166, 198))
STEEL_B= ((60, 70, 98), (36, 42, 62), (96, 112, 144))
VISOR  = ((28, 48, 82), (14, 26, 50), (62, 100, 150))
CORE   = ((40, 160, 255), (22, 96, 210), (170, 228, 255))
BLUE, BLUE_L = (40, 160, 255), (205, 240, 255)

img = None
xf = []                      # chồng phép biến đổi (tâm, góc, dời)

def blank():
    return Image.new('RGBA', (FW*SS, FH*SS), (0, 0, 0, 0))

def T(p):
    x, y = p
    for (cx, cy), ang, (dx, dy) in reversed(xf):
        a = math.radians(ang)
        x, y = (cx + (x-cx)*math.cos(a) - (y-cy)*math.sin(a) + dx,
                cy + (x-cx)*math.sin(a) + (y-cy)*math.cos(a) + dy)
    return (x, y)

def sc(pts):
    out = []
    for p in pts:
        x, y = T(p)
        out.append(((x - PIVOT[0])*K + FW*SS/2, (y - PIVOT[1])*K + FH*SS/2))
    return out

class At:
    """with At(tâm, góc, dời): vẽ trong hệ tọa độ đã xoay/dời."""
    def __init__(self, c=(0, 0), ang=0, d=(0, 0)): self.v = (c, ang, d)
    def __enter__(self): xf.append(self.v)
    def __exit__(self, *a): xf.pop()

def px(v):                   # độ dài mô hình -> pixel vẽ
    return max(1, round(v*K))

def shape(pts, col=WHITE, line=9, shade=26):
    m = Image.new('L', (FW*SS, FH*SS), 0)
    ImageDraw.Draw(m).polygon(sc(pts), fill=255)
    box = m.getbbox()
    if not box:
        return
    lw = px(line) if line else 0
    box = (box[0]-lw-2, box[1]-lw-2, box[2]+lw+2, box[3]+lw+2)
    m = m.crop(box)
    layer = Image.new('RGBA', m.size, (0, 0, 0, 0))
    if lw:
        layer.paste(OUT + (255,), (0, 0), m.filter(ImageFilter.MaxFilter(lw*2 + 1)))
    layer.paste(col[0] + (255,), (0, 0), m)
    if shade:
        s = px(shade)
        dark = ImageChops.subtract(m, ImageChops.offset(m, round(s*.35), -s))
        layer.paste(col[1] + (255,), (0, 0), ImageChops.multiply(dark, m))
        light = ImageChops.subtract(m, ImageChops.offset(m, -px(4), px(11)))
        layer.paste(col[2] + (255,), (0, 0), ImageChops.multiply(light, m))
    img.alpha_composite(layer, (max(0, box[0]), max(0, box[1])), (max(0, -box[0]), max(0, -box[1])))

def flat(pts, color):
    shape(pts, (color, color, color), line=0, shade=0)

def stroke(pts, color, w, alpha=255):
    layer = blank()
    d = ImageDraw.Draw(layer)
    p, wp = sc(pts), px(w)
    d.line(p, fill=color + (alpha,), width=wp, joint='curve')
    for x, y in (p[0], p[-1]):
        d.ellipse([x-wp/2, y-wp/2, x+wp/2, y+wp/2], fill=color + (alpha,))
    img.alpha_composite(layer)

def halo(pts, w, alpha, color=BLUE):
    m = Image.new('L', (FW*SS, FH*SS), 0)
    ImageDraw.Draw(m).line(sc(pts), fill=int(alpha), width=px(w), joint='curve')
    layer = Image.new('RGBA', m.size, color + (0,))
    layer.putalpha(m.filter(ImageFilter.GaussianBlur(px(w)*.5)))
    img.alpha_composite(layer)

def glow_line(pts, w=11):
    halo(pts, w*3.5, 110)
    stroke(pts, BLUE, w)
    stroke(pts, BLUE_L, w//3)

def circle(c, r):
    return [(c[0]+math.cos(a/40*math.tau)*r, c[1]+math.sin(a/40*math.tau)*r) for a in range(40)]

def tube(a, b, r0, r1):
    ang = math.atan2(b[1]-a[1], b[0]-a[0])
    pts = []
    for c, r, base in ((b, r1, ang - math.pi/2), (a, r0, ang + math.pi/2)):
        pts += [(c[0]+r*math.cos(base + math.pi*k/12), c[1]+r*math.sin(base + math.pi*k/12)) for k in range(13)]
    return pts

def local(a, b):
    dx, dy = b[0]-a[0], b[1]-a[1]
    L = math.hypot(dx, dy)
    nx, ny = -dy/L, dx/L
    return lambda t, w: (a[0]+dx*t+nx*w, a[1]+dy*t+ny*w)

def pt(o, ang, d):
    a = math.radians(ang)
    return (o[0] + math.cos(a)*d, o[1] + math.sin(a)*d)

# ---------------------------------------------------------------- bộ phận
def leg(hip, thigh, knee_a, fin, back):
    white, steel = (WHITE_B, STEEL_B) if back else (WHITE, STEEL)
    knee = pt(hip, thigh, 200)
    ankle = pt(knee, knee_a, 188)
    tip = pt(ankle, fin, 250)
    F = local(ankle, tip)
    shape([F(0,-34), F(.34,-58), F(1.12,-108), F(.86,-46), F(.6,-6), F(.82,18), F(1.16,66), F(.56,50), F(0,34)], steel, shade=20)
    shape([F(.1,-30), F(.4,-48), F(.98,-88), F(.72,-36), F(.4,-8), F(.1,-6)], white, line=6, shade=16)
    shape([F(.12,12), F(.5,12), F(1.0,52), F(.52,38), F(.12,28)], white, line=6, shade=12)
    glow_line([F(.06,2), F(.42,-12), F(.8,-56)], 11)
    shape(tube(hip, knee, 48, 36), DARK)
    A = local(hip, knee)
    shape([A(0,-44), A(.34,-70), A(.86,-48), A(.94,-6), A(.86,40), A(.4,56), A(.06,46)], white, shade=32)
    flat([A(.1,16), A(.82,10), A(.78,34), A(.4,46), A(.12,38)], steel[0])
    stroke([A(.2,-26), A(.5,-42), A(.76,-28)], steel[1], 8)
    shape(tube(knee, ankle, 34, 28), DARK)
    C = local(knee, ankle)
    shape([C(.04,-34), C(.46,-60), C(1.04,-78), C(.94,-22), C(1.14,-2), C(1.0,52), C(.46,50), C(.06,34)], white, shade=34)
    flat([C(.3,10), C(.92,6), C(.94,40), C(.48,40)], steel[0])
    shape([C(.8,-60), C(1.0,-72), C(.94,-24), C(.8,-20)], steel, line=6, shade=10)
    glow_line([C(.2,-12), C(.5,-24), C(.72,-34)], 12)
    B = local(knee, hip)
    shape([B(-.2,-8), B(-.06,-46), B(.2,-40), B(.3,-4), B(.18,34), B(-.1,32)], white, shade=20)
    shape([B(-.12,-30), B(-.4,-54), B(.04,-48)], steel, line=7, shade=10)

def joints(sh, upper, fore):
    e = pt(sh, upper, 168)
    return e, pt(e, fore, 128)

def arm(sh, upper, fore, back):
    white, steel = (WHITE_B, STEEL_B) if back else (WHITE, STEEL)
    elbow, hand = joints(sh, upper, fore)
    shape(tube(sh, elbow, 46, 32), DARK)
    U = local(sh, elbow)
    shape([U(.2,-40), U(.72,-34), U(.8,28), U(.24,42)], white, shade=22)
    shape(tube(elbow, hand, 31, 24), DARK)
    A = local(elbow, hand)
    shape([A(-.04,-44), A(.4,-52), A(.86,-34), A(.88,34), A(.36,50), A(0,34)], white, shade=30)
    flat([A(.12,10), A(.8,10), A(.8,28), A(.36,40), A(.1,30)], steel[0])
    glow_line([A(.18,-14), A(.46,-22), A(.72,-14)], 12)
    shape([A(-.04,-30), A(-.34,-52), A(.2,-46)], steel, line=7, shade=10)
    return hand

def fist(c, ang, back=False):
    x, y = c
    steel, white = (STEEL_B, WHITE_B) if back else (STEEL, WHITE)
    with At(c, ang):
        shape([(x-30,y-24),(x+14,y-30),(x+36,y-8),(x+32,y+28),(x-6,y+38),(x-30,y+18)], steel, line=7, shade=14)
        for i in range(3):
            shape(tube((x+4+i*3, y-12+i*17), (x+30+i, y-8+i*17), 11, 9), white, line=6, shade=6)

def jets(power):
    for a, tip in (((712, 335), (330, 255)), ((716, 398), (390, 370))):
        end = (a[0] + (tip[0]-a[0])*power, a[1] + (tip[1]-a[1])*power)
        mid = ((a[0]+end[0])/2, (a[1]+end[1])/2)
        for w, al, color in ((90, 90, (30, 110, 255)), (50, 170, BLUE), (24, 230, BLUE_L)):
            halo([a, mid], w, al, color)
            halo([mid, end], max(12, w//3), al//2, color)

def backpack():
    shape([(840,330),(660,190),(600,178),(690,262),(760,350)], STEEL_B, shade=16)
    shape([(900,320),(740,170),(690,158),(786,256),(824,336)], STEEL, shade=18)
    glow_line([(862,306),(756,194),(716,174)], 10)
    for cx, cy in ((728, 338), (732, 400)):
        shape([(cx-34,cy-30),(cx+20,cy-34),(cx+20,cy+34),(cx-34,cy+28)], DARK, shade=14)
        glow_line([(cx-34,cy-18),(cx-34,cy+16)], 17)
    shape([(736,306),(840,282),(960,296),(1010,362),(960,420),(760,432),(730,372)], WHITE, shade=38)
    flat([(752,380),(962,372),(950,412),(766,424)], STEEL[0])
    glow_line([(776,334),(884,322),(930,332)], 17)
    for i in range(4):
        stroke([(782+i*24,386),(772+i*24,412)], DARK[1], 11)

def torso(st):
    b = -st                                              # kéo giãn phần hông khi dash
    shape([(692+b,462),(800,428),(900,372),(1050,376),(1104,436),(1082,515),(988,584),(880,566),(780,526),(696+b,540)], DARK)
    for i, x in enumerate((782, 822, 862)):
        shape([(x,444-i*6),(x+30,436-i*8),(x+44,530+i*8),(x+10,524+i*7)], STEEL, line=7, shade=14)
    shape([(884,388),(1040,366),(1118,428),(1078,484),(962,496),(896,458)], WHITE, shade=38)
    shape([(906,508),(1068,494),(1034,556),(956,600),(896,552)], WHITE, shade=32)
    flat([(920,542),(1040,530),(1022,552),(956,588)], STEEL[0])
    halo([(990,505),(1010,505)], 96, 200)
    shape([(960,484),(1018,478),(1048,506),(1020,540),(962,540),(938,510)], DARK, line=7, shade=0)
    shape([(974,495),(1010,492),(1028,509),(1010,528),(976,527),(962,511)], CORE, line=4, shade=10)
    shape([(690+b,462),(752+b,444),(792+b,534),(764+b,566),(698+b,560)], WHITE, shade=26)
    shape([(712+b,486),(744+b,478),(764+b,530),(730+b,540)], STEEL, line=6, shade=10)

def head():
    shape(tube((1052,432), (1130,400), 48, 38), DARK)
    shape([(1208,292),(1140,222),(1032,162),(930,148),(1006,204),(1050,268),(1072,338),(1130,312)], WHITE, shade=24)
    flat([(1190,292),(1128,236),(1050,188),(1070,236),(1098,316),(1130,300)], STEEL[0])
    glow_line([(1178,268),(1100,200),(990,162)], 12)
    shape([(1076,342),(1124,292),(1206,280),(1274,312),(1318,358),(1364,408),(1290,426),(1262,466),
           (1190,478),(1116,452),(1084,408)], WHITE, line=10, shade=38)
    shape([(1170,338),(1262,342),(1328,382),(1364,408),(1290,424),(1236,436),(1166,396)], VISOR, line=7, shade=18)
    glow_line([(1208,364),(1262,386),(1334,396)], 19)
    stroke([(1262,386),(1318,394)], BLUE_L, 9)
    shape([(1128,302),(1216,292),(1288,336),(1340,390),(1256,362),(1178,346),(1134,342)], WHITE, line=8, shade=16)
    shape([(1158,420),(1240,446),(1334,414),(1290,428),(1262,466),(1190,478)], STEEL, line=7, shade=14)
    for i in range(3):
        stroke([(1206+i*24,450),(1196+i*24,466)], DARK[1], 10)
    shape([(1094,356),(1134,342),(1164,370),(1160,416),(1124,434),(1092,406)], STEEL, shade=18)
    glow_line([(1114,372),(1138,388),(1128,414)], 12)
    stroke([(1150,296),(1198,286)], BLUE, 9)

def pauldron():
    def Q(pts): return [(952 + (x-990)*.68, 414 + (y-420)*.68) for x, y in pts]
    shape(Q([(912,372),(820,318),(960,336)]), STEEL, shade=12)
    shape(Q([(884,432),(916,358),(1004,326),(1086,360),(1118,430),(1060,456),(960,448),(906,486)]), WHITE, line=9, shade=26)
    shape(Q([(906,470),(966,442),(1060,452),(1108,436),(1070,500),(986,490),(934,512)]), STEEL, shade=16)
    shape(Q([(932,372),(1004,342),(1072,372),(1090,402),(1010,382),(940,402)]), DARK, line=6, shade=8)
    glow_line(Q([(912,430),(962,420),(1044,432),(1090,420)]), 9)

def rifle():
    shape([(912,586),(982,562),(1006,622),(934,664),(906,640)], STEEL_B, shade=20)
    shape([(1150,610),(1210,606),(1196,684),(1150,688)], DARK, shade=16)
    glow_line([(1170,628),(1164,668)], 11)
    shape([(972,562),(1060,534),(1290,528),(1378,548),(1376,598),(1300,624),(1010,632)], STEEL, shade=28)
    shape([(1046,546),(1090,532),(1284,534),(1356,552),(1280,568),(1070,572)], WHITE, line=6, shade=14)
    shape([(1376,550),(1486,552),(1500,568),(1486,590),(1376,592)], DARK, shade=16)
    for x in (1400, 1428, 1456):
        stroke([(x,556),(x,586)], DARK[2], 10)
    shape([(1090,508),(1220,504),(1240,532),(1086,534)], DARK, shade=12)
    glow_line([(1224,514),(1232,526)], 12)
    glow_line([(1054,596),(1180,592),(1330,580)], 12)

def knife(hand, ang):
    P = lambda d, w: (pt(hand, ang, d)[0] + pt((0, 0), ang+90, w)[0], pt(hand, ang, d)[1] + pt((0, 0), ang+90, w)[1])
    shape([P(20,-24), P(130,-30), P(235,-4), P(150,26), P(20,22)], WHITE, shade=18)
    glow_line([P(40,-4), P(190,-8)], 11)
    shape([P(8,-40), P(30,-40), P(30,40), P(8,40)], DARK, line=7, shade=8)

# ---------------------------------------------------------------- ghép tư thế
def diver(pose, jet=0.55):
    """Vẽ nhân vật theo tư thế lên lớp mới, trả về lớp đó."""
    global img
    prev, img = img, blank()
    tilt, st = pose.get('tilt', 0), pose.get('stretch', 0)*14
    d = (0, pose.get('bob', 0)*13)
    body = At(PIVOT, tilt, d)
    with body:
        shf, shb = T((952, 430)), T((1030, 420))
        hipf, hipb = T((728 - st, 510)), T((755 - st, 462))
    (af0, af1), (ab0, ab1) = pose['arm_f'], pose['arm_b']
    recoil = pose.get('gun')
    # khi bắn: tay và súng đi theo thân
    if recoil is not None:
        af0, af1, ab0, ab1 = 101 + tilt, 9 + tilt, 40 + tilt, 14 + tilt
        r = pt((0, 0), tilt, -recoil*16)
        shf, shb = (shf[0]+r[0], shf[1]+r[1]), (shb[0]+r[0], shb[1]+r[1])
    hand_b = arm(shb, ab0, ab1, True)
    if recoil is None:
        fist(hand_b, ab1, True)
    leg(hipb, *pose['leg_b'], True)
    with body:
        if jet:
            jets(jet)
        backpack()
    leg(hipf, *pose['leg_f'], False)
    with body:
        torso(st)
        with At(d=(0, pose.get('head', 0)*11)):
            with At((1080, 415), pose.get('head_ang', 0)):    # xoay đầu quanh cổ
                head()
    body_layer = None
    if pose.get('split'):                        # từ đây trở đi là lớp đè lên vũ khí
        body_layer, img = img, blank()
    if recoil is not None:
        fist(hand_b, tilt, True)
    hand_f = arm(shf, af0, af1, False)
    fist(hand_f, tilt if recoil is not None else af1)
    with body:
        pauldron()
    out, img = img, prev
    return (body_layer, out) if body_layer is not None else out

def bubble(x, y, r, a=230):
    layer = blank()
    d = ImageDraw.Draw(layer)
    p = sc(circle((x, y), r))
    d.polygon(p, fill=(150, 220, 255, a//5))
    d.line(p + p[:1], fill=(190, 236, 255, a), width=px(7))
    q = sc(circle((x - r*.35, y - r*.35), r*.22))
    d.polygon(q, fill=(255, 255, 255, a))
    img.alpha_composite(layer)

def frame(body):
    global img
    img = blank()
    img.alpha_composite(body)

def done():
    return img.resize((FW, FH), Image.LANCZOS)

# ---------------------------------------------------------------- animation
def idle(i, n=6):
    ph = math.tau*i/n; s = math.sin(ph)
    frame(diver(dict(bob=2*s, tilt=-38 + 2*s, head_ang=38 - 2*s,
        leg_f=(112 + 14*s, 126 + 12*math.sin(ph-1), 112 + 18*math.sin(ph-2)),
        leg_b=(134 - 14*s, 152 - 12*math.sin(ph-1), 140 - 18*math.sin(ph-2)),
        arm_f=(78 + 14*s, 30 + 16*math.sin(ph-1)), arm_b=(60 - 14*s, 10 - 16*math.sin(ph-1))), jet=.25 + .06*s))
    for k in range(2):
        t = ((i + k*n/2) % n)/n
        bubble(1180 - 100*t + math.sin(t*8)*30, 140 - 330*t, 30 if k == 0 else 18, int(230*(1 - t*.6)))
    return done()

def swim(i, n=8):
    ph = math.tau*i/n; s = math.sin(ph)
    def kick(p):
        thigh = 172 + 17*math.sin(p)
        knee = thigh - 8 + 16*math.sin(p - 1.1)
        return (thigh, knee, knee + 20*math.sin(p - 2.0))
    frame(diver(dict(bob=1.2*math.sin(ph + .8), tilt=1.8*s, leg_f=kick(ph), leg_b=kick(ph + math.pi),
        arm_f=(100 + 22*s, 28 + 24*math.sin(ph - .9)), arm_b=(70 - 20*s, 8 - 18*math.sin(ph - .9))), jet=.55 + .08*math.sin(ph*2)))
    for k in range(3):
        t = ((i + k*n/3) % n)/n
        bubble(900 - 560*t, 190 - 170*t + math.sin(t*9)*22, 28 if k == 0 else 17, int(235*(1 - t*.7)))
    return done()

DASH = [
    (-9, -2, (150, 205, 195), (140, 195, 188), (95, 20),  (80, 10),  0.0),
    ( 3,  3, (180, 177, 175), (180, 179, 177), (35, -5),  (25, -8),  0.6),
    ( 2,  4, (178, 180, 183), (181, 179, 177), (158, 172),(165, 178),1.0),
    ( 0,  4, (176, 174, 171), (184, 187, 190), (160, 174),(167, 180),1.0),
    ( 0,  3, (179, 182, 186), (180, 177, 173), (156, 168),(163, 175),0.7),
    (-4,  0, (165, 187, 185), (191, 173, 175), (85, 30),  (70, 15),  0.3),
]

VORTEX_POWER = [0, .65, 1, 1, .75, .38]

def taper(pts, w0, color, a0, blur=0):
    """Dải sáng thuôn: dày và đậm ở đầu, mảnh và tan ở đuôi."""
    layer = blank()
    d = ImageDraw.Draw(layer)
    q = sc(pts)
    n = len(q) - 1
    for i in range(n):
        t = i/n
        w = max(1, px(w0*(1 - t)**.8))
        c = color + (int(a0*(1 - t)**.9),)
        d.line([q[i], q[i+1]], fill=c, width=w)
        d.ellipse([q[i+1][0]-w/2, q[i+1][1]-w/2, q[i+1][0]+w/2, q[i+1][1]+w/2], fill=c)
    if blur:
        layer = layer.filter(ImageFilter.GaussianBlur(px(blur)))
    img.alpha_composite(layer)

def vortex(i, tilt):
    """Hai dòng nước xoắn kèm bong bóng phụt ra từ ba lô."""
    p = VORTEX_POWER[i]
    if not p:
        return
    with At(PIVOT, tilt):
        x, y = T((690, 368))
    L = 900*p
    for ph0, col in ((0, (150, 225, 255)), (math.pi, (60, 165, 255))):
        pts = [(x - L*k/60, y - 170*k/60 + (40 + 220*k/60)*math.sin(k/60*10.5 - i*1.9 + ph0)) for k in range(61)]
        taper(pts, 100*p, col, 235, blur=11)
        taper(pts, 40*p, (230, 250, 255), 255)
    rnd = random.Random(11 + i)
    for _ in range(int(34*p)):
        t = rnd.random()
        a = t*10.5 - i*1.9 + rnd.choice((0, math.pi))
        bubble(x - L*t + rnd.uniform(-30, 30), y - 170*t + (40 + 220*t)*math.sin(a) + rnd.uniform(-35, 35),
               rnd.uniform(9, 30)*(1 - t*.5), int(245*(1 - t*.6)))

def dash(i):
    global img
    tilt, st, lf, lb, af, ab, power = DASH[i]
    body = diver(dict(tilt=tilt, stretch=st, leg_f=lf, leg_b=lb, arm_f=af, arm_b=ab),
                 jet=0 if VORTEX_POWER[i] else .4)
    img = blank()
    vortex(i, tilt)
    img.alpha_composite(body)
    return done()

AIM_LEGS = dict(leg_f=(160, 152, 162), leg_b=(190, 182, 196))

UNIT = 0.2475/180            # 1 đơn vị mô hình = bao nhiêu unit trong Unity
HANDS = []                   # vị trí cầm vũ khí theo từng frame
GRIP = (1062, 620)           # điểm tay trước cầm súng (tọa độ mô hình)

def small(layer):
    return layer.resize((FW, FH), Image.LANCZOS)

def hand_entry(anim, i, p, screen_deg, flash=0.0):
    HANDS.append(dict(anim=anim, frame=i, x=(p[0]-PIVOT[0])*UNIT, y=-(p[1]-PIVOT[1])*UNIT,
                      angle=-screen_deg, flash=flash))

def shoot(i):
    recoil, flash, tilt = [(0, 0, 0), (3, 1, -4), (2, .57, -3), (0, 0, -1)][i]
    body, arm_layer = diver(dict(tilt=tilt, arm_f=(0, 0), arm_b=(0, 0), gun=recoil, split=True, **AIM_LEGS), jet=.45)
    with At(PIVOT, tilt):
        with At(d=(-recoil*16, 0)):
            grip = T(GRIP)
    hand_entry('shoot', i, grip, tilt, flash)
    return small(body), small(arm_layer)

KNIFE = [
    ((-40, -80), -120, -5, None), ((-55, -105), -140, -9, None), ((-10, -35), -45, 2, (-115, -35, 1.0)),
    ((35, 10), 20, 7, (-80, 30, 0.9)), ((60, 45), 60, 5, (-20, 65, 0.45)), ((95, 30), 30, 1, None),
]

def slash(i):
    global img
    af, blade, tilt, arc = KNIFE[i]
    pose = dict(tilt=tilt, arm_f=af, arm_b=(70, 20), knife=blade, split=True, **AIM_LEGS)
    body, arm_layer = diver(pose, jet=.45)
    with At(PIVOT, tilt):
        sh = T((952, 430))
    hand_entry('knife', i, joints(sh, *af)[1], blade)
    img = arm_layer.copy()                       # vệt chém đi theo tay, không phụ thuộc loại dao
    if arc:
        a0, a1, k = arc
        c, r = (1000, 440), 480
        steps = [a0 + (a1-a0)*j/24 for j in range(25)]
        halo([pt(c, a, r) for a in steps], 90, 150*k)
        flat([pt(c, a, r + 36*math.sin(math.pi*j/24)) for j, a in enumerate(steps)] +
             [pt(c, a, r - 36*math.sin(math.pi*j/24)) for j, a in list(enumerate(steps))[::-1]],
             tuple(int(v*k + 60*(1-k)) for v in (225, 246, 255)))
    return small(body), small(img)

def weapon_image(draw, anchor):
    """Vẽ riêng một vũ khí, cắt sát viền; pivot (0..1, gốc dưới trái) đặt tại anchor."""
    global img
    img = blank()
    draw()
    full = done()
    ax = (anchor[0]-PIVOT[0])*K/SS + FW/2
    ay = (anchor[1]-PIVOT[1])*K/SS + FH/2
    l, t, r, b = full.getbbox()
    l, t, r, b = l-3, t-3, r+3, b+3
    return full.crop((l, t, r, b)), dict(x=(ax-l)/(r-l), y=1-(ay-t)/(b-t))

def flash_shape():
    x, y, k = 1505, 571, 70
    halo([(x, y), (x + k, y)], k*2.2, 230)
    flat([(x,y-12),(x+k*.6,y-k),(x+k*.8,y-14),(x+k*2.4,y),(x+k*.8,y+14),(x+k*.6,y+k),(x,y+12)], (130, 214, 255))
    flat(circle((x + k*.4, y), k*.35), (240, 252, 255))

def weapons():
    out = {'weapon_gun_basic': weapon_image(rifle, GRIP),
           'weapon_knife_basic': weapon_image(lambda: knife(GRIP, 0), GRIP),
           'muzzle_flash': weapon_image(flash_shape, (1505, 571))}
    muzzle = dict(x=(1500-GRIP[0])*UNIT, y=-(571-GRIP[1])*UNIT)
    return out, muzzle

def tint(layer, color, amount):
    mix = Image.blend(layer, Image.new('RGBA', layer.size, color + (255,)), amount)
    mix.putalpha(layer.getchannel('A'))
    return mix

def hurt(i):
    global img
    flash, col = [(.75, (255, 255, 255)), (.55, (255, 60, 60)), (.3, (255, 60, 60)), (0, (255, 60, 60))][i]
    tilt, k = [(-10, .6), (-20, 1.0), (-12, .6), (-4, .2)][i]
    body = diver(dict(tilt=tilt, head=-2*k,
        leg_f=(168 - 35*k, 165 - 10*k, 170 - 25*k), leg_b=(188 + 20*k, 190 + 25*k, 190 + 30*k),
        arm_f=(95 - 110*k, 30 - 90*k), arm_b=(70 + 70*k, 20 + 90*k)), jet=0)
    img = tint(body, col, flash) if flash else body
    return done()

def death(i, n=8):
    global img
    t = i/(n-1)
    L = lambda a, b: a + (b - a)*t
    body = diver(dict(tilt=L(-14, 24), head=L(-1, 3), bob=L(0, 7),
        leg_f=(L(165, 140), L(165, 118), L(172, 125)), leg_b=(L(192, 165), L(185, 150), L(196, 150)),
        arm_f=(L(20, 100), L(-30, 95)), arm_b=(L(110, 75), L(80, 85))), jet=0)
    off = 1.0 if i == 3 else max(0.0, min(1.0, (t - .25)/.6))      # đèn chớp một nhịp rồi tắt dần
    a = np.array(body).astype(np.float32)
    lit = (a[..., 2] - a[..., 0] > 90) & (a[..., 3] > 0)
    a[lit, :3] += (np.array([70, 76, 90], np.float32) - a[lit, :3])*off
    img = tint(Image.fromarray(a.astype(np.uint8), 'RGBA'), (10, 18, 40), .35*t)
    rnd = random.Random(7)
    for _ in range(10):
        x, y, sp = rnd.randint(650, 1150), rnd.randint(300, 480), rnd.uniform(150, 420)
        if i and rnd.random() > t*.6:
            bubble(x + math.sin(t*7 + x)*25, y - sp*t, rnd.choice([12, 18, 26]), int(230*(1 - t*.5)))
    return done()

def interact(i):
    k = [0, .55, 1, 1, 1, .4][i]
    L = lambda a, b: a + (b - a)*k
    pose = dict(tilt=-22, head_ang=22, leg_f=(125, 140, 128), leg_b=(150, 165, 155), arm_f=(L(90, 22), L(30, -8)), arm_b=(65, 15))
    frame(diver(pose, jet=.25))
    if k == 1:
        with At(PIVOT, -22):
            sh = T((952, 430))
        hand = joints(sh, 22, -8)[1]
        c, r = (hand[0] + 60, hand[1] - 8), [45, 80, 115][i - 2]
        halo([c, (c[0] + 4, c[1])], 70, 220)
        ring = circle(c, r)
        stroke(ring + ring[:1], (150, 225, 255), 10, 255 - (i-2)*70)
        flat(circle(c, 16), (235, 252, 255))
    return done()

ANIMS = [('idle', 6, 7, idle), ('swim', 8, 10, swim), ('dash', 6, 20, dash), ('shoot', 4, 16, shoot),
         ('knife', 6, 20, slash), ('hurt', 4, 14, hurt), ('death', 8, 8, death), ('interact', 6, 12, interact)]

if __name__ == '__main__':
    art, prev = sys.argv[1], sys.argv[2]
    only = sys.argv[3:]
    os.makedirs(art, exist_ok=True); os.makedirs(prev, exist_ok=True)
    weapon_dir = os.path.join(os.path.dirname(os.path.dirname(os.path.normpath(art))), 'Weapons')
    os.makedirs(weapon_dir, exist_ok=True)
    anims = {}
    for name, n, fps, fn in ANIMS:
        if only and name not in only:
            continue
        frames = [fn(i) for i in range(n)]
        if isinstance(frames[0], tuple):                 # thân + tay trước
            for i, (body, arm_layer) in enumerate(frames):
                body.save(os.path.join(art, f'player_basic_{name}_{i:02d}.png'))
                arm_layer.save(os.path.join(art, f'player_basic_{name}_arm_{i:02d}.png'))
        else:
            for i, f in enumerate(frames):
                f.save(os.path.join(art, f'player_basic_{name}_{i:02d}.png'))
        anims[name] = frames
        print(name, flush=True)
    wimg, muzzle = weapons()
    for key, (im, _) in wimg.items():
        im.save(os.path.join(weapon_dir, key + '.png'))
    if not only:
        data = dict(frames=HANDS, muzzle=muzzle, gunPivot=wimg['weapon_gun_basic'][1],
                    knifePivot=wimg['weapon_knife_basic'][1], flashPivot=wimg['muzzle_flash'][1])
        with open(os.path.join(art, 'hand_poses.json'), 'w') as f:
            json.dump(data, f, indent=1)

    # xem trước: ghép lại 3 lớp giống trong game
    def composed(name, i):
        f = anims[name][i]
        if not isinstance(f, tuple):
            return f
        h = next(e for e in HANDS if e['anim'] == name and e['frame'] == i)
        gx, gy = FW/2 + h['x']*180, FH/2 - h['y']*180
        key = 'weapon_gun_basic' if name == 'shoot' else 'weapon_knife_basic'
        def place(key, x, y, ang, scale=1.0):
            im, pv = wimg[key]
            layer = Image.new('RGBA', (FW, FH), (0, 0, 0, 0))
            px_, py_ = pv['x']*im.width, (1-pv['y'])*im.height
            layer.paste(im, (round(x-px_), round(y-py_)))
            return layer.rotate(ang, resample=Image.BICUBIC, center=(x, y))
        out = f[0].copy()
        out.alpha_composite(place(key, gx, gy, h['angle']))
        out.alpha_composite(f[1])
        if h['flash']:
            a = math.radians(h['angle'])
            mx, my = muzzle['x']*180, muzzle['y']*180
            out.alpha_composite(place('muzzle_flash', gx + mx*math.cos(a) - my*math.sin(a),
                                      gy - mx*math.sin(a) - my*math.cos(a), h['angle']))
        return out

    names = [a for a in ANIMS if a[0] in anims]
    con = Image.new('RGBA', (FW*8, FH*len(names)), (14, 44, 72, 255))
    for j, (name, n, _, _) in enumerate(names):
        for i in range(n):
            con.alpha_composite(composed(name, i), (i*FW, j*FH))
    con.resize((con.width//2, con.height//2), Image.LANCZOS).save(os.path.join(prev, 'contact.png'))
