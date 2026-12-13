import json, math, random, colorsys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

A = 'D:/HCMUS/Nam_4/Gaming/Project/TheInvasion/Assets/_Project/Art/'
P = A + 'Characters/PlayerBasicSuit/'
W, H, S = 900, 440, 2
FPS = 20
CH, FL = 12, 10                                  # 0,6 s tụ lực + đoạn phóng

def rgb(h, s=1.0, v=1.0): return tuple(int(c*255) for c in colorsys.hsv_to_rgb(h % 1, s, v))
def sc(p): return [(x*S, y*S) for x, y in p]
def layer(): return Image.new('RGBA', (W*S, H*S), (0, 0, 0, 0))
def add(img, l, blur=0, times=1):
    if blur: img.alpha_composite(l.filter(ImageFilter.GaussianBlur(blur*S)))
    for _ in range(times): img.alpha_composite(l)
def dot(d, x, y, r, col): d.ellipse(sc([(x-r, y-r), (x+r, y+r)]), fill=col)

# nhân vật cầm súng cá mập (ghép 3 lớp như trong game)
poses = json.load(open(P + 'hand_poses.json'))
pose = next(p for p in poses['frames'] if p['anim'] == 'shoot' and p['frame'] == 0)
gun = Image.open(A + 'Weapons/weapon_gun_shark.png').convert('RGBA')
player = Image.open(P + 'player_basic_shoot_00.png').convert('RGBA')
gx, gy = 288 + pose['x']*180, 240 - pose['y']*180
gl = Image.new('RGBA', player.size, (0, 0, 0, 0))
gl.paste(gun, (round(gx - .3309*gun.width), round(gy - (1 - .4086)*gun.height)))
player.alpha_composite(gl)
player.alpha_composite(Image.open(P + 'player_basic_shoot_arm_00.png').convert('RGBA'))
ORIGIN = (20, H//2 - 240)
MX, MY = ORIGIN[0] + gx + .623*180 + 16, ORIGIN[1] + gy - .05*180
shark = [Image.open(A + f'Weapons/SharkSkill/skill_shark_{i:02d}.png').convert('RGBA') for i in range(12)]

def orb(img, x, y, r, hue):
    l = layer(); d = ImageDraw.Draw(l)
    for k, al, sat in ((2.1, 70, 1), (1.45, 150, .9), (1.0, 235, .75)):
        dot(d, x, y, r*k, rgb(hue + k*.17, sat, 1) + (al,))
    add(img, l, blur=r*.25)
    l = layer(); d = ImageDraw.Draw(l); dot(d, x, y, r*.55, (255, 255, 255, 250)); add(img, l, blur=r*.12)

def charge_a(img, i):                            # 1: hút hạt cầu vồng thành quả cầu
    p = i/(CH - 1); rnd = random.Random(4)
    l = layer(); d = ImageDraw.Draw(l)
    for n in range(46):
        a0, off, spd = rnd.uniform(0, math.tau), rnd.random(), rnd.uniform(1.4, 2.2)
        t = (p*spd + off) % 1
        for k in range(6):                       # đuôi hạt
            tt = max(0, t - k*.035)
            r = 150*(1 - tt)**1.2 + 8; a = a0 + tt*2.6
            dot(d, MX + math.cos(a)*r, MY + math.sin(a)*r*.8, (4.2 - k*.55)*(.6 + p*.6), rgb(n/46 + p*.5, .9, 1) + (int(230*(1 - k/6)*min(1, p*3 + .2)),))
    add(img, l, blur=3)
    orb(img, MX, MY, 6 + 30*p + 3*math.sin(i*2.1), p*.9)

def charge_b(img, i):                            # 2: vòng lục giác thu vào, tia sét
    p = i/(CH - 1); rnd = random.Random(i*7 + 1)
    l = layer(); d = ImageDraw.Draw(l)
    for k in range(4):
        t = (p*2 + k/4) % 1
        r = 135*(1 - t) + 16
        pts = [(MX + r*.55*math.cos(math.radians(60*j + 90*p + k*30)), MY + r*math.sin(math.radians(60*j + 90*p + k*30))) for j in range(7)]
        d.line(sc(pts), fill=rgb(k/4 + p*.6, .85, 1) + (int(255*min(1, t*2.2)),), width=int((3 + 5*p)*S), joint='curve')
    add(img, l, blur=5)
    l = layer(); d = ImageDraw.Draw(l)
    for n in range(3 + int(6*p)):
        a = rnd.uniform(0, math.tau); R = rnd.uniform(50, 60 + 70*p)
        pts = [(MX, MY)]
        for j in range(1, 6):
            q = j/5
            pts.append((MX + math.cos(a)*R*q + rnd.uniform(-9, 9), MY + math.sin(a)*R*q + rnd.uniform(-9, 9)))
        d.line(sc(pts), fill=rgb(n/8 + p, .45, 1) + (245,), width=int(2.4*S))
    add(img, l, blur=4)
    orb(img, MX, MY, 8 + 22*p, p + .55)

def charge_c(img, i):                            # 3: bóng cá mập hiện dần quanh nòng
    p = i/(CH - 1)
    l = layer(); d = ImageDraw.Draw(l)
    for k in range(3):                           # nước xoáy
        pts = []
        for j in range(40):
            u = j/39; r = 140*(1 - u) + 10; a = k*math.tau/3 + u*4.2 + p*7
            pts.append((MX + math.cos(a)*r*.75, MY + math.sin(a)*r))
        d.line(sc(pts), fill=rgb(k/3 + p*.5, .6, 1) + (int(200*min(1, p*2.5)),), width=int((3 + 4*p)*S), joint='curve')
    add(img, l, blur=4)
    ghost = shark[(i//2) % 12]
    scale = .18 + .5*p
    g = ghost.resize((int(ghost.width*scale), int(ghost.height*scale)), Image.LANCZOS)
    g.putalpha(g.getchannel('A').point(lambda v: int(v*min(1, p*1.15)*(.65 if i % 2 else .95))))
    big = layer()
    big.paste(g.resize((g.width*S, g.height*S), Image.LANCZOS), (int((MX - g.width*.5 + 20*p)*S), int((MY - g.height*.5)*S)))
    add(img, big, blur=6)
    orb(img, MX, MY, 5 + 18*p, p*.8)

def release(img, i, hue0):                       # bung ra rồi cá mập lao đi
    if i < 4:
        p = i/3
        l = layer(); d = ImageDraw.Draw(l)
        r = 40 + 170*p
        d.ellipse(sc([(MX - r*.5, MY - r), (MX + r*.5, MY + r)]), outline=rgb(hue0 + p, .7, 1) + (int(255*(1 - p*.8)),), width=int((16 - 11*p)*S))
        for a in range(0, 360, 30):
            t = math.radians(a)
            d.line(sc([(MX + math.cos(t)*r*.4, MY + math.sin(t)*r*.4), (MX + math.cos(t)*r*1.05, MY + math.sin(t)*r*.8)]),
                   fill=rgb(a/360 + hue0, .5, 1) + (int(255*(1 - p)),), width=int((6 - 4*p)*S))
        add(img, l, blur=6)
        if i < 2: orb(img, MX, MY, 62 - 24*i, hue0)
    scale = min(1.0, .35 + i*.17)
    f = shark[i % 12]
    f = f.resize((int(f.width*scale*.95), int(f.height*scale*.95)), Image.LANCZOS)
    cx = MX + 40 + i*52                          # pivot giữa thân (550/820)
    l = layer()
    l.paste(f.resize((f.width*S, f.height*S), Image.LANCZOS), (int((cx - f.width*.67)*S), int((MY - f.height*.5)*S)))
    img.alpha_composite(l)

F = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30)
names = ('1. Hút năng lượng', '2. Vòng lục giác và tia sét', '3. Bóng cá mập hiện dần')
rows = []
for fn, hue in ((charge_a, .9), (charge_b, .55), (charge_c, .8)):
    frames = []
    for i in range(CH + FL):
        img = layer()
        ImageDraw.Draw(img).rectangle([0, 0, W*S, H*S], fill=(9, 28, 48, 255))
        base = layer()
        recoil = 0 if i < CH else max(0, 26 - (i - CH)*6)
        base.paste(player.resize((player.width*S, player.height*S), Image.LANCZOS), ((ORIGIN[0] - recoil)*S, ORIGIN[1]*S))
        img.alpha_composite(base)
        if i < CH: fn(img, i)
        else: release(img, i - CH, hue)
        frames.append(img.resize((W, H), Image.LANCZOS))
    rows.append(frames)

def board(i):
    b = Image.new('RGB', (W, H*3 + 8), (90, 140, 170))
    for r in range(3):
        f = rows[r][i].copy()
        d = ImageDraw.Draw(f)
        d.text((18, 14), names[r], font=F, fill=(255, 255, 255))
        d.text((18, 56), 'đang tụ lực' if i < CH else 'PHÓNG!', font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 22), fill=(255, 200, 90))
        b.paste(f.convert('RGB'), (0, r*(H + 4)))
    return b

out = [board(i).resize((720, 1062), Image.LANCZOS) for i in range(CH + FL)]
out[0].save('charge_options.gif', save_all=True, append_images=out[1:], duration=[50]*(CH + FL - 1) + [600], loop=0)
board(9).save('charge_still.png')
