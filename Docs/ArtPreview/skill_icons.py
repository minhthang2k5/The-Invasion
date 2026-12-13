"""Biểu tượng kỹ năng, mỗi súng một ảnh. Chạy: python skill_icons.py <thư mục ra>"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter

S, N = 8, 128
INK, WHITE, SHADE, RED = (10, 16, 32, 255), (255, 255, 255, 255), (186, 204, 232, 255), (216, 44, 66, 255)

def sc(p): return [(x*S, y*S) for x, y in p]

def shark():                                  # cá mập trắng lao chéo lên, há miệng
    body = Image.new('RGBA', (N*S, N*S), (0, 0, 0, 0)); d = ImageDraw.Draw(body)
    # vẽ nằm ngang (mũi sang phải) rồi nghiêng
    tail = [(30,62),(16,46),(4,24),(20,34),(36,56),(38,70),(22,84),(8,100),(14,80),(20,68)]
    dorsal = [(52,50),(58,24),(70,12),(68,32),(80,48)]
    fin = [(70,78),(60,100),(46,110),(54,92),(54,76)]
    top = [(28,62),(46,52),(66,46),(88,46),(108,52),(124,61)]
    jaw = [(96,70),(118,68),(108,84),(92,88),(78,82),(58,80),(40,70),(30,68)]
    for p in (tail, dorsal, fin): d.polygon(sc(p), fill=WHITE)
    d.polygon(sc(top + jaw), fill=WHITE)
    d.polygon(sc([(30,66),(58,72),(86,72),(96,70),(118,68),(108,84),(92,88),(78,82),(58,80),(40,70)]), fill=SHADE)
    d.polygon(sc([(88,64),(124,61),(114,74),(98,76)]), fill=RED)                                 # miệng
    for i in range(5):
        x = 93 + i*6
        d.polygon(sc([(x,63.6 - i*.4),(x+5,63.2 - i*.4),(x+2.5,71 - i*.3)]), fill=WHITE, outline=INK, width=S//2)
    for x in (99, 105):
        d.polygon(sc([(x,75),(x+5,74),(x+2.5,68)]), fill=WHITE, outline=INK, width=S//2)
    d.ellipse(sc([(97,52),(104,59)]), fill=INK)                                                  # mắt
    d.line(sc([(93,49),(107,53)]), fill=INK, width=3*S)                                          # chân mày
    for x in (70, 76, 82):
        d.line(sc([(x+2,56),(x-2,70)]), fill=INK, width=int(2.4*S))                              # khe mang
    body = body.rotate(18, resample=Image.BICUBIC, center=(64*S, 62*S))
    m = body.getchannel('A')
    out = Image.new('RGBA', body.size, (0, 0, 0, 0))
    ink = Image.new('RGBA', body.size, INK); ink.putalpha(m.filter(ImageFilter.MaxFilter(6*S + 1)))
    out.alpha_composite(ink); out.alpha_composite(body)
    return out.resize((N, N), Image.LANCZOS)

ICONS = {'skill_icon_shark': lambda: jaws()}     # thêm súng mới: thêm một hàm và một dòng ở đây

# ---------- thêm hai mẫu ----------
def finish(body, angle=0):
    if angle: body = body.rotate(angle, resample=Image.BICUBIC, center=(64*S, 64*S))
    m = body.getchannel('A')
    out = Image.new('RGBA', body.size, (0, 0, 0, 0))
    ink = Image.new('RGBA', body.size, INK); ink.putalpha(m.filter(ImageFilter.MaxFilter(6*S + 1)))
    out.alpha_composite(ink); out.alpha_composite(body)
    return out.resize((N, N), Image.LANCZOS)

def jaws():                                   # đầu cá mập há miệng nhìn thẳng, lao vào người xem
    body = Image.new('RGBA', (N*S, N*S), (0, 0, 0, 0)); d = ImageDraw.Draw(body)
    d.polygon(sc([(64,6),(74,28),(92,36),(106,56),(124,82),(100,78),(96,100),(82,116),(64,122),
                  (46,116),(32,100),(28,78),(4,82),(22,56),(36,36),(54,28)]), fill=WHITE)
    d.polygon(sc([(64,6),(74,28),(92,36),(104,54),(64,46),(24,54),(36,36),(54,28)]), fill=(128,148,184,255))
    mouth = [(34,66),(48,58),(64,55),(80,58),(94,66),(88,92),(76,106),(64,110),(52,106),(40,92)]
    d.polygon(sc(mouth), fill=(128,18,42,255), outline=INK, width=2*S)
    d.ellipse(sc([(50,76),(78,100)]), fill=(56,6,22,255))
    def teeth(pts, h):
        for a, b in zip(pts, pts[1:]):
            mx, my = (a[0]+b[0])/2, (a[1]+b[1])/2
            d.polygon(sc([a, b, (mx + (64-mx)*.12, my + h)]), fill=WHITE, outline=INK, width=S//2)
    teeth([(34,66),(41,62),(48,58),(56,56.5),(64,55),(72,56.5),(80,58),(87,62),(94,66)], 11)
    teeth([(40,92),(46,99),(52,106),(58,108),(64,110),(70,108),(76,106),(82,99),(88,92)], -10)
    for x in (34, 94):
        d.ellipse(sc([(x-5,46),(x+5,55)]), fill=INK)
        d.ellipse(sc([(x-1,48),(x+2,51)]), fill=(255,80,80,255))
    d.line(sc([(24,40),(42,48)]), fill=INK, width=4*S); d.line(sc([(104,40),(86,48)]), fill=INK, width=4*S)
    return finish(body)

def fin():                                    # vây cá mập xé sóng
    body = Image.new('RGBA', (N*S, N*S), (0, 0, 0, 0)); d = ImageDraw.Draw(body)
    def bez(a, b, c, n=24):
        return [((1-t)**2*a[0] + 2*(1-t)*t*b[0] + t*t*c[0], (1-t)**2*a[1] + 2*(1-t)*t*b[1] + t*t*c[1]) for t in (i/n for i in range(n+1))]
    blade = bez((24,84), (34,28), (92,10)) + bez((92,10), (72,40), (88,82))[1:]
    d.polygon(sc(blade), fill=WHITE)
    d.polygon(sc(bez((92,10), (72,40), (88,82)) + bez((66,83), (58,42), (92,10))[1:]), fill=SHADE)
    for y, col, w in ((90, WHITE, 8), (112, (150,226,255,255), 7)):
        pts = []
        for x0 in range(6, 120, 30):
            pts += bez((x0, y), (x0+8, y-15), (x0+16, y)) + bez((x0+16, y), (x0+23, y+10), (x0+30, y))
        d.line(sc(pts), fill=col, width=w*S, joint='curve')
    for x, y, r in ((14,66,5),(104,62,6),(112,76,3.5)):
        d.ellipse(sc([(x-r,y-r),(x+r,y+r)]), fill=WHITE)
    return finish(body)

SAMPLES = (('A. Cá mập lao tới', shark), ('B. Hàm cá mập', jaws), ('C. Vây xé sóng', fin))

if __name__ == '__main__':
    os.makedirs(sys.argv[1], exist_ok=True)
    for name, fn in ICONS.items():
        fn().save(os.path.join(sys.argv[1], name + '.png'))
