"""Frame tụ lực kỹ năng (kiểu hút năng lượng) và chớp bung. Chạy (cùng thư mục charge.py): python charge_frames.py <thư mục ra>"""
import os, sys
here = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(here, 'charge.py'), encoding='utf-8').read()
head = src[:src.index('# nhân vật cầm súng')]
effects = src[src.index('def orb('):src.index('def charge_b(')]
exec(head.replace('W, H, S = 900, 440, 2', 'W, H, S = 360, 360, 3'))
exec(effects)
MX, MY = W/2, H/2                                # nòng súng nằm giữa ảnh

def burst(i, n=4):
    img = layer(); p = i/(n - 1)
    l = layer(); d = ImageDraw.Draw(l)
    r = 34 + 130*p
    d.ellipse(sc([(MX - r*.5, MY - r), (MX + r*.5, MY + r)]), outline=rgb(.9 + p, .7, 1) + (int(255*(1 - p*.8)),), width=int((16 - 11*p)*S))
    for a in range(0, 360, 30):
        t = math.radians(a)
        d.line(sc([(MX + math.cos(t)*r*.4, MY + math.sin(t)*r*.4), (MX + math.cos(t)*r*1.05, MY + math.sin(t)*r*.8)]),
               fill=rgb(a/360 + .9, .5, 1) + (int(255*(1 - p)),), width=max(1, int((6 - 4*p)*S)))
    add(img, l, blur=6)
    if i < 2: orb(img, MX, MY, 56 - 22*i, .9)
    return img

os.makedirs(sys.argv[1], exist_ok=True)
for i in range(CH):
    img = layer(); charge_a(img, i)
    img.resize((W, H), Image.LANCZOS).save(os.path.join(sys.argv[1], f'skill_charge_{i:02d}.png'))
for i in range(4):
    burst(i).resize((W, H), Image.LANCZOS).save(os.path.join(sys.argv[1], f'skill_burst_{i:02d}.png'))
