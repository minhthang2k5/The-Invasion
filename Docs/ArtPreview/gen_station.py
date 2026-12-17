"""Bên trong trạm (UI-BASE-01): phòng nhìn chéo từ trên: sàn, tường bao, bệ giữa phòng; tường/trần, khung cửa, cửa sổ, đèn, đồ đạc,
hòm đồ, máy nâng cấp, cửa ra, bong bóng thoại. Cùng phong cách vỏ trạm Art/Environment/Station/station_body.png:
tấm kim loại sáng viền xanh đen + đinh tán, ống đèn cyan, kính xanh có vệt phản chiếu, sọc cảnh báo.
Nhân vật đi bộ / NPC / icon giáp: gen_station_chars.py (dùng mô hình giáp gen_suit.py).
Chạy:  python Docs/ArtPreview/gen_station.py          (cần Pillow)
Ghi thẳng vào Assets/_Project/Art/Environment/StationInterior, kèm ảnh xem trước Docs/ArtPreview/station_preview.png."""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
ART = os.path.join(ROOT, 'Assets', '_Project', 'Art')
OUT_CHAR = os.path.join(ART, 'Characters')
OUT_ENV = os.path.join(ART, 'Environment', 'StationInterior')
OUT_UI = os.path.join(ART, 'UI', 'Station')

SS = 3
OUT = (14, 20, 36)

# Bộ màu (gốc, tối, sáng)
WHITE  = ((226, 233, 244), (132, 146, 176), (255, 255, 255))
WHITE_B= ((150, 162, 190), (92, 104, 134), (186, 200, 226))
STEEL  = ((90, 104, 134), (52, 60, 84), (148, 166, 198))
STEEL_B= ((62, 72, 100), (38, 44, 64), (98, 114, 146))
DARK   = ((40, 44, 60), (20, 22, 34), (84, 96, 124))
VISOR  = ((28, 48, 82), (14, 26, 50), (62, 100, 150))
BLUE, BLUE_L = (40, 160, 255), (205, 240, 255)
SKIN   = ((236, 190, 156), (190, 136, 106), (252, 216, 188))

def tri(c, k=0.68, l=1.25):
    return (c, tuple(int(v*k) for v in c), tuple(min(255, int(v*l + 12)) for v in c))

def back(c):
    return tuple(tuple(int(v*0.72) for v in x) for x in c)


class Pic:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new('RGBA', (w*SS, h*SS), (0, 0, 0, 0))

    def save(self, path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        out = self.img.resize((self.w, self.h), Image.LANCZOS)
        out.save(path)
        return out


cur = None

def S(pts):
    return [(x*SS, y*SS) for x, y in pts]

# Mọi phép vẽ chỉ làm trên vùng bao quanh hình (cộng lề) rồi dán vào ảnh: nhanh hơn nhiều so với lọc cả khung.
def box_of(pts, pad):
    xs = [x*SS for x, _ in pts]
    ys = [y*SS for _, y in pts]
    W, H = cur.img.size
    x0, y0 = max(0, int(min(xs) - pad)), max(0, int(min(ys) - pad))
    x1, y1 = min(W, int(max(xs) + pad) + 2), min(H, int(max(ys) + pad) + 2)
    return (x0, y0, x1, y1) if x1 > x0 and y1 > y0 else None

def local_mask(pts, box, value=255, line=0):
    m = Image.new('L', (box[2]-box[0], box[3]-box[1]), 0)
    p = [(x - box[0], y - box[1]) for x, y in S(pts)]
    d = ImageDraw.Draw(m)
    if line:
        d.line(p, fill=value, width=max(1, round(line*SS)), joint='curve')
    else:
        d.polygon(p, fill=value)
    return m

def paste(m, color, box):
    layer = Image.new('RGBA', m.size, color + (0,))
    layer.putalpha(m)
    cur.img.alpha_composite(layer, (box[0], box[1]))

def shape(pts, col, line=3, shade=7, light=3):
    """Đa giác viền tối, đổ bóng góc dưới trái, sáng mép trên (cel shading)."""
    pad = (line + shade + light*2)*SS + 6
    box = box_of(pts, pad)
    if box is None:
        return
    m = local_mask(pts, box)
    if line:
        paste(m.filter(ImageFilter.MaxFilter(line*SS*2 + 1)), OUT, box)
    paste(m, col[0], box)
    if shade:
        s = shade*SS
        dark = ImageChops.subtract(m, ImageChops.offset(m, round(s*.35), -s))
        paste(ImageChops.multiply(dark, m), col[1], box)
    if light:
        lt = ImageChops.subtract(m, ImageChops.offset(m, -light*SS//2, light*SS*2))
        paste(ImageChops.multiply(lt, m), col[2], box)

def flat(pts, color, alpha=255):
    box = box_of(pts, 2)
    if box:
        paste(local_mask(pts, box, alpha), color, box)

def stroke(pts, color, w, alpha=255):
    box = box_of(pts, w*SS + 4)
    if box is None:
        return
    layer = Image.new('RGBA', (box[2]-box[0], box[3]-box[1]), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    p = [(x - box[0], y - box[1]) for x, y in S(pts)]
    d.line(p, fill=color + (alpha,), width=max(1, round(w*SS)), joint='curve')
    r = w*SS/2
    for x, y in (p[0], p[-1]):
        d.ellipse([x-r, y-r, x+r, y+r], fill=color + (alpha,))
    cur.img.alpha_composite(layer, (box[0], box[1]))

def glow(pts, color, blur, alpha=200, line=0):
    box = box_of(pts, blur*SS*3 + line*SS + 4)
    if box is None:
        return
    m = local_mask(pts, box, alpha, line).filter(ImageFilter.GaussianBlur(blur*SS))
    paste(m, color, box)

def grad(pts, top, bottom, alpha=255):
    box = box_of(pts, 2)
    if box is None:
        return
    m = local_mask(pts, box)
    w, h = box[2]-box[0], box[3]-box[1]
    col = Image.new('RGBA', (1, h))
    for y in range(h):
        t = y / max(1, h - 1)
        col.putpixel((0, y), tuple(int(top[i] + (bottom[i]-top[i])*t) for i in range(3)) + (alpha,))
    g = col.resize((w, h))
    g.putalpha(ImageChops.multiply(g.getchannel('A'), m))
    cur.img.alpha_composite(g, (box[0], box[1]))

def circle(c, r, n=48):
    return [(c[0] + math.cos(a/n*math.tau)*r, c[1] + math.sin(a/n*math.tau)*r) for a in range(n)]

def ellipse(c, rx, ry, n=48):
    return [(c[0] + math.cos(a/n*math.tau)*rx, c[1] + math.sin(a/n*math.tau)*ry) for a in range(n)]

def rrect(x, y, w, h, r):
    r = min(r, w/2, h/2)
    pts = []
    for cx, cy, a0 in ((x+w-r, y+r, -90), (x+w-r, y+h-r, 0), (x+r, y+h-r, 90), (x+r, y+r, 180)):
        for k in range(7):
            a = math.radians(a0 + k*15)
            pts.append((cx + math.cos(a)*r, cy + math.sin(a)*r))
    return pts

def rect(x, y, w, h):
    return [(x, y), (x+w, y), (x+w, y+h), (x, y+h)]

def tube(a, b, r0, r1):
    ang = math.atan2(b[1]-a[1], b[0]-a[0])
    pts = []
    for c, r, base in ((b, r1, ang - math.pi/2), (a, r0, ang + math.pi/2)):
        pts += [(c[0]+r*math.cos(base + math.pi*k/12), c[1]+r*math.sin(base + math.pi*k/12)) for k in range(13)]
    return pts

def down(o, ang, d):
    """Điểm cách o một đoạn d theo góc ang (độ) tính từ phương thẳng đứng hướng xuống, dương = về phía trước (+x)."""
    a = math.radians(ang)
    return (o[0] + math.sin(a)*d, o[1] + math.cos(a)*d)

def bolt(c, r=3.2):
    shape(circle(c, r, 16), STEEL, line=1, shade=1, light=1)


# =============================================================== phong cách trạm (theo Art/Environment/Station/station_body.png)
# tấm kim loại sáng viền xanh đen dày + đinh tán, dải đèn cyan, kính xanh có vệt phản chiếu, sọc cảnh báo, vết xước nhẹ.
PANEL   = ((206, 216, 232), (146, 160, 188), (240, 246, 255))
PANEL_W = ((168, 186, 212), (124, 142, 172), (198, 214, 234))       # tường nền: dịu hơn để nhân vật trắng nổi lên
PANEL_D = ((128, 146, 176), (94, 110, 142), (160, 178, 206))
NAVY    = ((40, 54, 84), (24, 32, 54), (74, 94, 132))
RECESS  = ((70, 86, 118), (50, 62, 90), (96, 114, 148))
YELLOW  = tri((242, 192, 52))
RED     = tri((226, 82, 72))
CYAN    = (90, 214, 255)
CYAN_L  = (214, 248, 255)
WARM    = (226, 242, 255)          # ánh đèn trần lạnh, hơi trắng


def scratches(x, y, w, h, seed, n=4, color=(255, 255, 255), alpha=70):
    rnd = random.Random(seed)
    for _ in range(n):
        sx, sy = x + rnd.uniform(.1, .8)*w, y + rnd.uniform(.15, .85)*h
        L = rnd.uniform(.08, .22)*w
        stroke([(sx, sy), (sx + L, sy - L*rnd.uniform(.3, .7))], color, 1, alpha)

def panel(x, y, w, h, col=PANEL, r=8, line=3, seed=0, rivet=True):
    shape(rrect(x, y, w, h, r), col, line=line, shade=5, light=2)
    if rivet:
        for cx, cy in ((x+10, y+10), (x+w-10, y+10), (x+10, y+h-10), (x+w-10, y+h-10)):
            rivet_dot((cx, cy))
    if seed:
        scratches(x, y, w, h, seed)

def rivet_dot(c, r=3.4):
    flat(circle((c[0]+.6, c[1]+.8), r+1.6, 14), OUT)
    flat(circle(c, r, 14), (110, 126, 158))
    flat(circle((c[0]-.9, c[1]-.9), r*.45, 10), (230, 238, 250))

def glow_bar(x, y, w, h, color=CYAN, core=CYAN_L, blur=6, a=170):
    """Ống đèn cyan bo tròn như trên vỏ trạm."""
    r = min(w, h)/2
    glow(rrect(x, y, w, h, r), color, blur, a)
    shape(rrect(x, y, w, h, r), ((color[0]//2+60, color[1]//2+60, color[2]//2+70),)*3, line=2, shade=0, light=0)
    flat(rrect(x+2, y+2, w-4, h-4, r-2), color)
    if w > h:
        flat(rrect(x+r, y+h*.32, w-2*r, h*.3, h*.15), core)
    else:
        flat(rrect(x+w*.36, y+r, w*.28, h-2*r, w*.14), core)

def hazard(x, y, w, h, step=None):
    """Sọc vàng đen chéo 45 độ, cắt gọn trong hình chữ nhật (ngang hay dọc đều được)."""
    step = step or min(w, h)*1.2
    pts = rect(x, y, w, h)
    flat(pts, (30, 32, 40))
    box = box_of(pts, 2)
    m = local_mask(pts, box)
    sm = Image.new('L', m.size, 0)
    d = ImageDraw.Draw(sm)
    st, H = step*SS, m.size[1]
    k = -H
    while k < m.size[0] + H:
        d.polygon([(k, H), (k + st/2, H), (k + st/2 + H, 0), (k + H, 0)], fill=255)
        k += st
    paste(ImageChops.multiply(m, sm), YELLOW[0], box)
    stroke([(x, y), (x+w, y)], OUT, 2.4)
    stroke([(x, y+h), (x+w, y+h)], OUT, 2.4)
    if h > w:
        stroke([(x, y), (x, y+h)], OUT, 2.4)
        stroke([(x+w, y), (x+w, y+h)], OUT, 2.4)

def vent(x, y, w, h, n=None):
    shape(rrect(x, y, w, h, 5), NAVY, line=3, shade=0, light=0)
    n = n or max(2, int(h//9))
    for k in range(n):
        yy = y + 6 + k*(h-12)/max(1, n-1)
        stroke([(x+7, yy), (x+w-7, yy)], (20, 26, 42), 3.2)
        stroke([(x+7, yy+2), (x+w-7, yy+2)], (90, 108, 140), 1)

def reflect(x, y, w, h, a=80):
    """Hai vệt phản chiếu chéo trên kính."""
    flat([(x+w*.12, y+h*.55), (x+w*.42, y+h*.08), (x+w*.52, y+h*.08), (x+w*.22, y+h*.55)], (255, 255, 255), a)
    flat([(x+w*.28, y+h*.62), (x+w*.6, y+h*.12), (x+w*.64, y+h*.12), (x+w*.32, y+h*.62)], (255, 255, 255), a//2)

def screen(x, y, w, h, kind='graph', color=CYAN, seed=1):
    shape(rrect(x-6, y-6, w+12, h+12, 6), NAVY, line=3, shade=0, light=1)
    grad(rrect(x, y, w, h, 4), (34, 98, 150), (14, 44, 86))
    glow(rrect(x, y, w, h, 4), color, 6, 50)
    rnd = random.Random(seed)
    if kind == 'graph':
        pts = [(x + 8 + k*(w-16)/7, y + h*.75 - rnd.uniform(0, h*.5)) for k in range(8)]
        stroke(pts, color, 2.6)
    elif kind == 'lines':
        for k in range(int((h-10)//10)):
            stroke([(x+8, y+9+k*10), (x+8+rnd.uniform(.3, .85)*(w-16), y+9+k*10)], color, 2.4, 210)
    elif kind == 'bars':
        for k in range(6):
            bh = rnd.uniform(.25, .8)*(h-12)
            flat(rect(x+8+k*(w-16)/6, y+h-6-bh, (w-16)/6-4, bh), color, 210)
    reflect(x, y, w, h, 40)

def sea_view(pts, box, seed, deep=True):
    x, y, w, h = box
    grad(pts, (34, 112, 176) if deep else (130, 210, 250), (8, 32, 70) if deep else (50, 140, 220))
    rnd = random.Random(seed)
    for k in range(3):
        cx = x + w*(0.2 + 0.3*k) + rnd.uniform(-10, 10)
        glow([(cx-10, y-10), (cx+14, y-10), (cx+40, y+h), (cx-4, y+h)], (140, 220, 255), 6, 60)
    for k in range(4):
        fx, fy = x + rnd.uniform(0.15, 0.85)*w, y + rnd.uniform(0.35, 0.8)*h
        s = rnd.uniform(5, 9)
        flat([(fx-s*1.6, fy), (fx, fy-s*0.6), (fx+s, fy), (fx, fy+s*0.6)], (12, 50, 92))
        flat([(fx-s*1.6, fy), (fx-s*2.4, fy-s*0.6), (fx-s*2.4, fy+s*0.6)], (12, 50, 92))
    for k in range(9):
        bx, by = x + rnd.uniform(0.05, 0.95)*w, y + rnd.uniform(0.05, 0.95)*h
        stroke(circle((bx, by), rnd.uniform(1.5, 3.5), 12) + [circle((bx, by), 2, 12)[0]], (170, 225, 255), 1, 140)

def save(name, folder=None):
    return cur.save(os.path.join(folder or OUT_ENV, name + '.png'))


# =============================================================== tường / sàn / cột (PPU 128)
def wall_tile():
    """Tường nền 4 x 2 unit: 8 tấm, chỉ một khe thông gió và một tấm lõm để mảng tường đỡ lặp."""
    global cur
    cur = Pic(512, 256)
    flat(rect(0, 0, 512, 256), PANEL_W[1])                                     # khe giữa các tấm
    for i in range(8):
        x, y, w, h = 2 + (i % 4)*128, 2 + (i // 4)*128, 124, 124
        shape(rrect(x, y, w, h, 6), PANEL_W, line=2, shade=4, light=2)
        for cx, cy in ((x+10, y+10), (x+w-10, y+10), (x+10, y+h-10), (x+w-10, y+h-10)):
            rivet_dot((cx, cy), 2.8)
        scratches(x, y, w, h, 11 + i, 3, alpha=55)
    shape(rrect(152, 34, 80, 60, 6), PANEL_D, line=2, shade=2, light=1)        # tấm lõm
    vent(408, 170, 80, 56, 5)
    return save('wall_tile')

def wall_base():
    """Chân tường: dải thép tối + ống đèn cyan chạy dọc."""
    global cur
    cur = Pic(256, 64)
    shape(rect(-6, 4, 268, 58), PANEL_D, line=3, shade=4, light=2)
    shape(rect(-6, 4, 268, 14), PANEL, line=2, shade=0, light=2)
    glow_bar(-10, 30, 276, 12)
    for x in (64, 192):
        rivet_dot((x, 52), 3)
    return save('baseboard_tile')

def slab_tile():
    """Sàn / trần (2 x 1 unit): mặt sàn sáng có gân, thân thép, dải đèn mảnh ở mặt dưới."""
    global cur
    cur = Pic(256, 128)
    shape(rect(-6, 22, 268, 110), RECESS, line=3, shade=4, light=1)
    for x0 in (0, 128):
        shape(rrect(x0+6, 34, 116, 64, 5), PANEL_D, line=2, shade=3, light=1)
        vent(x0+28, 46, 72, 40, 4) if x0 == 128 else rivet_dot((x0+64, 66), 3)
        rivet_dot((x0+16, 44), 2.6); rivet_dot((x0+112, 44), 2.6)
    shape(rect(-6, 0, 268, 24), PANEL, line=3, shade=3, light=2)               # mặt sàn
    for x in range(6, 256, 14):
        stroke([(x, 8), (x+7, 14)], PANEL[1], 2.2)
    shape(rect(-6, 104, 268, 24), NAVY, line=2, shade=0, light=1)
    glow_bar(20, 110, 88, 9)
    glow_bar(148, 110, 88, 9)
    return save('floor_tile')

def ceiling_tile():
    """Trần trên cùng: dầm thép + ống dẫn."""
    global cur
    cur = Pic(256, 128)
    shape(rect(-6, -6, 268, 112), RECESS, line=3, shade=0, light=1)
    for y, r, col in ((26, 12, PANEL), (56, 9, PANEL_D)):
        shape(rect(-6, y - r, 268, r*2), col, line=2, shade=3, light=2)
    for x in (40, 168):
        shape(rrect(x, 8, 22, 64, 4), NAVY, line=2, shade=0, light=1)
    shape(rect(-6, 82, 268, 40), PANEL, line=3, shade=4, light=2)
    hazard(-6, 104, 268, 14, 26)
    return save('ceiling_tile')

def bulkhead_tile():
    """Cột vách hai bên (1 x 2 unit): tấm trắng dày, ống đèn cyan dọc như trụ của trạm."""
    global cur
    cur = Pic(128, 256)
    shape(rect(-6, -6, 140, 268), RECESS, line=0, shade=0, light=0)
    shape(rect(10, -6, 108, 268), PANEL, line=3, shade=8, light=2)
    shape(rect(44, -6, 40, 268), PANEL_D, line=2, shade=2, light=1)
    glow_bar(56, 20, 16, 216)
    for y in (16, 120, 236):
        rivet_dot((24, y)); rivet_dot((104, y))
    scratches(10, 0, 108, 256, 21, 4)
    return save('bulkhead_tile')

def door_arch():
    """Khung cửa thông giữa hai phòng (3 x 3.5 unit), lòng cửa trong suốt."""
    global cur
    cur = Pic(384, 448)
    for x in (0, 320):                                                         # hai trụ
        shape(rect(x+4, 56, 60, 396), PANEL, line=3, shade=7, light=2)
        hazard(x+12, 330, 44, 110, 24)
        glow_bar(x+26, 100, 16, 200)
        rivet_dot((x+16, 72)); rivet_dot((x+52, 72))
    shape([(4, 4), (380, 4), (380, 70), (340, 96), (44, 96), (4, 70)], PANEL, line=3, shade=7, light=2)   # dầm trên
    shape(rrect(120, 18, 144, 44, 8), NAVY, line=3, shade=0, light=1)
    for k in range(3):
        glow_bar(136 + k*40, 32, 32, 14)
    for x in (24, 360):
        rivet_dot((x, 24))
    scratches(4, 4, 376, 90, 31, 4)
    return save('door_arch')

def porthole():
    global cur
    cur = Pic(256, 256)
    c = (128, 128)
    shape(circle(c, 118), PANEL, line=4, shade=10, light=3)
    shape(circle(c, 96), NAVY, line=3, shade=0, light=0)
    sea_view(circle(c, 88), (40, 40, 176, 176), 3)
    reflect(50, 50, 156, 156, 90)
    for k in range(10):
        a = k/10*math.tau
        rivet_dot((c[0] + math.cos(a)*107, c[1] + math.sin(a)*107), 4)
    return save('porthole')

def panorama():
    global cur
    cur = Pic(768, 320)
    shape([(30, 4), (738, 4), (764, 40), (764, 280), (738, 316), (30, 316), (4, 280), (4, 40)], PANEL, line=4, shade=10, light=3)
    for i in range(3):
        x = 28 + i*240
        shape(rrect(x, 26, 232, 268, 10), NAVY, line=3, shade=0, light=0)
        pts = rrect(x+8, 34, 216, 252, 6)
        sea_view(pts, (x+8, 34, 216, 252), 10 + i)
        reflect(x+8, 34, 216, 252, 70)
    for x in (16, 264, 504, 752):
        for y in (22, 160, 298):
            rivet_dot((x, y), 4)
    glow_bar(260, 296, 248, 12)
    return save('panorama_window')

def lamp():
    global cur
    cur = Pic(192, 64)
    shape(rect(30, 0, 12, 18), NAVY, line=2, shade=0, light=1)
    shape(rect(150, 0, 12, 18), NAVY, line=2, shade=0, light=1)
    shape(rrect(8, 14, 176, 30, 10), PANEL, line=3, shade=4, light=2)
    glow(rrect(16, 38, 160, 14, 6), WARM, 6, 230)
    flat(rrect(18, 38, 156, 10, 5), (248, 252, 255))
    return save('lamp')

def light_cone():
    global cur
    cur = Pic(256, 512)
    m = Image.new('L', cur.img.size, 0)
    d = ImageDraw.Draw(m)
    for y in range(512*SS):
        t = y/(512*SS)
        half = (60 + 70*t)*SS
        a = int(90*(1 - t)**1.5)
        d.line([(128*SS - half, y), (128*SS + half, y)], fill=a)
    layer = Image.new('RGBA', cur.img.size, WARM + (0,))
    layer.putalpha(m.filter(ImageFilter.GaussianBlur(10*SS)))
    cur.img.alpha_composite(layer)
    return save('light_cone')

def soft_glow():
    global cur
    cur = Pic(256, 256)
    glow(circle((128, 128), 70), (255, 255, 255), 34, 255)
    return save('soft_glow')


# =============================================================== đồ đạc
def console():
    global cur
    cur = Pic(320, 224)
    screen(36, 18, 112, 70, 'lines', CYAN, 4)
    screen(172, 18, 112, 70, 'graph', (120, 255, 170), 5)
    for x in (86, 222):
        shape(rect(x, 94, 12, 18), NAVY, line=2, shade=0, light=0)
    shape([(14, 132), (306, 132), (292, 110), (28, 110)], PANEL, line=3, shade=2, light=2)       # mặt bàn nghiêng
    for k in range(10):
        flat(rrect(70 + k*18, 116, 13, 8, 2), (90, 110, 150) if k % 4 else (255, 196, 60))
    shape(rrect(14, 130, 292, 90, 8), PANEL, line=3, shade=8, light=2)
    hazard(26, 196, 160, 14, 22)
    vent(204, 146, 88, 60, 5)
    glow_bar(30, 146, 150, 10)
    for x, c in ((40, (120, 255, 160)), (60, (255, 196, 60)), (80, (255, 90, 80))):
        flat(circle((x, 176), 5, 14), c)
        glow(circle((x, 176), 5), c, 4, 140)
    return save('console')

def wall_monitor():
    global cur
    cur = Pic(192, 128)
    shape(rrect(2, 2, 188, 124, 10), PANEL, line=3, shade=4, light=2)
    screen(16, 16, 160, 96, 'graph', CYAN, 9)
    flat(circle((128, 46), 5, 14), (255, 110, 90))
    glow(circle((128, 46), 7), (255, 110, 90), 4, 150)
    return save('wall_monitor')

CHEST   = ((40, 62, 96), (26, 40, 66), (70, 98, 140))        # thân rương xanh đen: nổi trên tường sáng
BRASS   = ((226, 168, 64), (164, 108, 36), (255, 220, 130))

def locker(open_):
    """Rương đồ chung của trạm: thân xanh đen, đai đồng, khóa phát sáng cyan (cùng tinh thần rương ngoài biển)."""
    global cur
    cur = Pic(288, 256)
    shape(rrect(18, 240, 252, 14, 6), ((20, 26, 40),)*3, line=0, shade=0, light=0)                 # bóng đổ
    for x in (24, 236):
        shape(rrect(x, 226, 28, 22, 4), BRASS, line=3, shade=3, light=1)                        # chân
    shape(rrect(16, 128, 256, 104, 10), CHEST, line=4, shade=10, light=3)                        # thân
    for y in (150, 178, 206):
        stroke([(28, y), (260, y)], CHEST[1], 3)
    for x in (30, 230):                                                                        # đai dọc
        shape(rect(x, 124, 28, 112), BRASS, line=3, shade=4, light=2)
        for y in (140, 186, 222):
            flat(circle((x + 14, y), 4, 12), BRASS[2])
    shape(rect(12, 124, 264, 16), BRASS, line=3, shade=2, light=2)                              # đai ngang
    for x in (2, 270):                                                                         # tay cầm hai bên
        shape(rrect(x, 158, 16, 40, 6), BRASS, line=3, shade=2, light=1)
    lamp = (120, 255, 170) if open_ else CYAN
    hexa = [(144 + math.cos(a/6*math.tau + math.pi/6)*34, 176 + math.sin(a/6*math.tau + math.pi/6)*34) for a in range(6)]
    shape(hexa, BRASS, line=4, shade=4, light=2)
    glow(circle((144, 176), 18), lamp, 8, 220)
    shape(circle((144, 176), 18, 24), ((lamp[0]//2, lamp[1]//2, lamp[2]//2), (lamp[0]//3, lamp[1]//3, lamp[2]//3), lamp), line=3, shade=0, light=3)
    flat(circle((144, 176), 7, 16), (240, 255, 250))
    if open_:
        shape([(22, 124), (266, 124), (250, 26), (38, 26)], CHEST, line=4, shade=4, light=2)      # nắp mở dựng lên
        shape([(36, 118), (252, 118), (238, 40), (50, 40)], ((14, 22, 38),)*3, line=2, shade=0, light=0)
        glow([(50, 120), (238, 120), (210, 50), (78, 50)], CYAN, 16, 170)
        shape([(38, 26), (250, 26), (246, 12), (42, 12)], BRASS, line=3, shade=2, light=2)
        for k, (c, w) in enumerate((((200, 210, 226), 44), ((242, 196, 70), 40), ((120, 220, 255), 26), ((230, 80, 100), 26), ((120, 236, 140), 26))):
            x = 46 + k*44
            shape(rrect(x, 98 - (k % 2)*10, w, 24, 6), tri(c), line=3, shade=3, light=2)
        for k in range(6):
            flat(circle((70 + k*30, 60 + (k % 3)*14), 3, 10), (230, 255, 255))
    else:
        shape([(10, 130), (278, 130), (270, 70), (246, 52), (42, 52), (18, 70)], CHEST, line=4, shade=6, light=4)   # nắp vòm
        shape([(10, 130), (278, 130), (276, 116), (12, 116)], BRASS, line=3, shade=2, light=2)
        for x in (30, 230):
            shape([(x, 54), (x + 28, 54), (x + 28, 128), (x, 128)], BRASS, line=3, shade=3, light=2)
        glow_bar(80, 82, 128, 12)
        for x in (44, 244):
            flat(circle((x, 92), 4, 12), BRASS[2])
    return save('locker_open' if open_ else 'locker_closed')

def armor_holo(c, s, col, a=255):
    pts_head = [(c[0]-14*s, c[1]-64*s), (c[0]+8*s, c[1]-70*s), (c[0]+26*s, c[1]-52*s), (c[0]+12*s, c[1]-36*s), (c[0]-14*s, c[1]-38*s)]
    pts_fin = [(c[0]-8*s, c[1]-66*s), (c[0]-30*s, c[1]-92*s), (c[0]+4*s, c[1]-70*s)]
    pts_body = [(c[0]-22*s, c[1]-32*s), (c[0]+24*s, c[1]-30*s), (c[0]+18*s, c[1]+16*s), (c[0]-18*s, c[1]+16*s)]
    for pts in (pts_head, pts_fin, pts_body):
        glow(pts, col, 5, int(140*a/255))
        flat(pts, col, int(80*a/255))
        stroke(pts + [pts[0]], col, 2, a)
    for x in (-10, 10):
        stroke([(c[0] + x*s, c[1] + 16*s), (c[0] + x*1.2*s, c[1] + 52*s)], col, 7*s, int(200*a/255))
    for k in range(6):
        y = c[1] - 76*s + k*24*s
        stroke([(c[0] - 40*s, y), (c[0] + 40*s, y)], col, 1, 60)

MACH   = ((96, 112, 142), (62, 74, 104), (146, 164, 196))
MACH_D = ((58, 68, 94), (38, 46, 66), (90, 104, 136))
LASER  = (190, 110, 255)
GUN    = ((74, 80, 98), (50, 54, 68), (112, 120, 140))       # thép xám than (theo ảnh mẫu)
GUN_D  = ((52, 56, 70), (34, 37, 48), (80, 86, 104))
ORANGE = ((238, 166, 42), (186, 112, 24), (255, 208, 110))
CHROME = ((168, 178, 194), (112, 120, 138), (232, 238, 246))
SCREEN_G = (110, 240, 120)
CORE   = (300, 340, 360, 440)                                    # lõi phát sáng trong buồng: x0, x1(=x0+40), y0, y1

def _plate(x, y, w, h, col=GUN, r=6, rivets=True, seed=0):
    shape(rrect(x, y, w, h, r), col, line=4, shade=5, light=2)
    if rivets:
        for cx, cy in ((x + 9, y + 9), (x + w - 9, y + 9), (x + 9, y + h - 9), (x + w - 9, y + h - 9)):
            rivet_dot((cx, cy), 3)
    if seed:
        scratches(x, y, w, h, seed, 3, (200, 210, 230), 60)

def _slots(x, y, n, h, gap=12, w=5):
    for k in range(n):
        shape(rrect(x + k*gap, y, w, h, 2), ((24, 26, 34),)*3, line=0, shade=0, light=0)

def _hose(pts, w=10):
    """Ống mềm có gân như ảnh mẫu."""
    stroke(pts, OUT, w + 5)
    stroke(pts, (60, 64, 78), w)
    L = 0
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        d = math.hypot(bx - ax, by - ay)
        n = int(d // 7)
        nx, ny = -(by - ay)/max(d, 1), (bx - ax)/max(d, 1)
        for k in range(n):
            t = k/max(1, n)
            cx, cy = ax + (bx - ax)*t, ay + (by - ay)*t
            stroke([(cx - nx*w*.45, cy - ny*w*.45), (cx + nx*w*.45, cy + ny*w*.45)], (30, 32, 42), 1.6)

def _arm(side):
    """Cánh tay robot vàng cam gắn trên cột: khớp vai -> khuỷu cao -> cổ tay -> dụng cụ (trái: mỏ hàn laser, phải: kẹp)."""
    f = lambda x: 320 + (x - 320)*side
    sh, el, wr, tip = (f(112), 318), (f(168), 214), (f(246), 288), (f(280), 340)
    _hose([(f(84), 250), (f(120), 196), (f(168), 190), (f(214), 236), (f(240), 268)], 7)
    for a, b, r in ((sh, el, 17), (el, wr, 15)):
        shape(tube(a, b, r, r), ORANGE, line=4, shade=5, light=2)
        stroke([(a[0], a[1]), (b[0], b[1])], ORANGE[1], 2)
        mid = ((a[0] + b[0])/2, (a[1] + b[1])/2)
        shape(tube(((a[0]*3 + mid[0])/4, (a[1]*3 + mid[1])/4), ((b[0]*3 + mid[0])/4, (b[1]*3 + mid[1])/4), 7, 7), CHROME, line=2, shade=2, light=1)
    for j, r in ((sh, 22), (el, 19), (wr, 15)):
        shape(circle(j, r, 28), GUN, line=4, shade=3, light=2)
        shape(circle(j, r*.45, 16), CHROME, line=2, shade=1, light=1)
    if side > 0:                                                    # mỏ hàn laser (bên trái)
        shape(tube(wr, (f(266), 318), 12, 10), GUN_D, line=4, shade=3, light=1)
        shape(tube((f(264), 314), tip, 8, 3), CHROME, line=3, shade=2, light=1)
        flat(rect(f(256) - 6, 300, 12, 4), ORANGE[0])
    else:                                                           # kẹp hai ngón
        shape(tube(wr, (f(262), 312), 12, 11), GUN_D, line=4, shade=3, light=1)
        c = (f(266), 318)
        for k in (-1, 1):
            pts = [(c[0] + 10*k, c[1]), (c[0] + 22*k, c[1] + 14), (c[0] + 18*k, c[1] + 30), (c[0] + 10*k, c[1] + 34),
                   (c[0] + 12*k, c[1] + 22), (c[0] + 4*k, c[1] + 8)]
            shape(pts, CHROME, line=3, shade=2, light=1)
            shape(circle((c[0] + 14*k, c[1] + 33), 4, 10), ORANGE, line=2, shade=0, light=1)
    return tip

BENCH_SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ref', 'upgrade_bench_src.png')
BENCH_CROP = (22, 100, 1238, 1157)                                   # vùng có hình trong ảnh gốc 1254x1254
BENCH_W = 640

def bench(glow_only=False):
    """Máy nâng cấp: dùng ảnh do nhóm cung cấp (ref/upgrade_bench_src.png), cắt sát hình, thu về rộng 640 px.
    Lớp _holo vẽ khớp toạ độ ảnh đó: ánh sáng buồng kính, lõi năng lượng (không có tia hàn).
    Không có ảnh gốc thì vẽ bằng code (bench_drawn)."""
    global cur
    if not os.path.exists(BENCH_SRC):
        return bench_drawn(glow_only)
    x0, y0, x1, y1 = BENCH_CROP
    k = BENCH_W / (x1 - x0)
    H = round((y1 - y0) * k)
    m = lambda x, y: ((x - x0) * k, (y - y0) * k)                     # toạ độ ảnh gốc -> ảnh xuất
    if not glow_only:
        img = Image.open(BENCH_SRC).convert('RGBA').crop(BENCH_CROP).resize((BENCH_W, H), Image.LANCZOS)
        img.save(os.path.join(OUT_ENV, 'upgrade_bench.png'))
        return img
    cur = Pic(BENCH_W, H)
    gx0, gy0 = m(330, 600); gx1, gy1 = m(926, 886)
    glow(rrect(gx0, gy0, gx1 - gx0, gy1 - gy0, 14), CYAN, 18, 60)
    cx0, cy0 = m(588, 708); cx1, cy1 = m(652, 836)
    glow(rect(cx0, cy0, cx1 - cx0, cy1 - cy0), CYAN, 10, 170)
    for ry in (760, 800):
        c = m(620, ry)
        glow(ellipse(c, 34, 6), CYAN_L, 3, 200, line=3)
    for lx in (450, 795):
        a, b = m(lx - 45, 628), m(lx + 45, 628)
        glow(rect(a[0], a[1] - 3, b[0] - a[0], 6), CYAN, 6, 170)
    return save('upgrade_bench_holo')

def bench_drawn(glow_only=False):
    """Máy nâng cấp (theo ảnh mẫu): khung giàn thép xám than ốp góc vàng cam, khối ép + piston ở giữa,
    buồng kính ngang phát sáng cyan với lõi năng lượng và hai ngàm kẹp, hai cánh tay robot (laser + kẹp),
    hộp tản nhiệt bên trái, bàn điều khiển màn hình xanh bên phải, đế có sọc cảnh báo.
    Lớp _holo: ánh sáng buồng, lõi, tia hàn (nhấp nháy)."""
    global cur
    cur = Pic(640, 600)
    gx0, gy0, gx1, gy1 = 170, 290, 470, 448                                          # kính buồng
    if glow_only:
        glow(rrect(gx0 + 6, gy0 + 6, gx1 - gx0 - 12, gy1 - gy0 - 12, 18), CYAN, 20, 70)
        glow(rect(CORE[0] - 4, CORE[2], 48, CORE[3] - CORE[2]), CYAN, 12, 190)
        for k in range(3):
            y = CORE[2] + 24 + k*28
            glow(ellipse((320, y), 40, 8), CYAN_L, 3, 200, line=3)
        tip = (320 - 40, 340)
        end = (304, 372)
        glow([tip, end], LASER, 5, 230, line=8)
        stroke([tip, end], (240, 220, 255), 3)
        glow(circle(tip, 8), LASER, 7, 230)
        glow(circle(end, 10), (230, 200, 255), 8, 220)
        for x in (226, 414):
            glow(rect(x - 40, gy0 + 10, 80, 8), CYAN, 6, 160)
        return save('upgrade_bench_holo')
    shape(rrect(24, 566, 592, 24, 10), ((14, 18, 30),)*3, line=0, shade=0, light=0)    # bóng đổ
    # dây cáp phía sau giàn
    _hose([(110, 104), (128, 60), (180, 52), (214, 80), (232, 92)], 11)
    _hose([(530, 104), (512, 60), (460, 52), (426, 80), (408, 92)], 11)
    _hose([(42, 230), (24, 300), (36, 370)], 10)
    _hose([(598, 230), (616, 300), (604, 370)], 10)
    # cột hai bên
    for x in (62, 548):
        shape(rect(x, 140, 30, 380), CHROME, line=4, shade=6, light=3)
        for y in (180, 268):
            shape(rect(x - 4, y, 38, 14), ORANGE, line=3, shade=2, light=1)
    # giàn ngang + khối ép giữa
    shape([(40, 108), (600, 108), (600, 168), (40, 168)], GUN, line=4, shade=6, light=2)
    shape([(46, 150), (594, 150), (594, 164), (46, 164)], GUN_D, line=0, shade=0, light=0)
    _slots(118, 120, 5, 24); _slots(464, 120, 5, 24)
    for x in (96, 192, 444, 540):
        rivet_dot((x, 156), 3)
    for side in (-1, 1):                                                              # ốp góc vàng cam
        f = lambda x: 320 + (x - 320)*side
        pts = [(f(30), 92), (f(110), 92), (f(124), 106), (f(124), 132), (f(70), 132), (f(56), 146), (f(30), 146)]
        shape(pts, ORANGE, line=4, shade=4, light=2)
        scratches(min(f(30), f(124)), 96, 90, 40, 7 + side, 3, (255, 240, 200), 90)
        shape(rect(min(f(34), f(84)), 146, 50, 40, ), GUN, line=4, shade=3, light=2)
        rivet_dot((f(48), 170), 3)
    shape(rrect(254, 56, 132, 126, 10), GUN, line=4, shade=6, light=2)               # khối ép
    shape(rrect(272, 40, 96, 26, 6), GUN_D, line=4, shade=2, light=1)
    for x in (246, 366):
        shape(rect(x, 80, 28, 76), ORANGE, line=4, shade=3, light=2)
    glow_bar(288, 112, 64, 12)
    shape(rrect(278, 170, 84, 24, 4), GUN_D, line=4, shade=2, light=1)
    for x in (292, 348):
        rivet_dot((x, 182), 3)
    shape(rect(296, 192, 48, 52), CHROME, line=4, shade=8, light=4)                  # piston
    flat(rect(304, 196, 6, 44), (250, 252, 255), 160)
    glow(rect(292, 240, 56, 12), CYAN, 6, 160)
    shape(rrect(290, 240, 60, 14, 4), ((90, 214, 255), (40, 150, 200), (214, 248, 255)), line=3, shade=0, light=1)
    shape(rrect(282, 252, 76, 22, 4), GUN_D, line=4, shade=2, light=1)
    # hộp tản nhiệt trái + ống dẫn
    _plate(14, 326, 130, 130, GUN, seed=3)
    shape([(14, 336), (24, 326), (54, 326), (54, 340), (30, 340), (28, 456), (14, 456)], ORANGE, line=4, shade=3, light=2)
    shape(rrect(42, 346, 90, 94, 6), GUN_D, line=3, shade=0, light=1)
    for k in range(6):
        y = 356 + k*13
        shape(rrect(50, y, 74, 8, 2), ((36, 40, 52), (24, 26, 34), (88, 96, 116)), line=2, shade=0, light=2)
    # bàn điều khiển phải
    shape([(492, 330), (600, 330), (624, 360), (624, 470), (492, 470)], GUN, line=4, shade=6, light=2)
    shape(rrect(506, 342, 88, 64, 6), GUN_D, line=4, shade=0, light=1)
    grad(rrect(514, 350, 72, 48, 4), (24, 70, 40), (10, 36, 22))
    glow(rrect(514, 350, 72, 48, 4), SCREEN_G, 6, 50)
    stroke([(520, 378), (534, 368), (546, 374), (562, 358), (578, 364)], SCREEN_G, 2.4)
    for k, hh in enumerate((6, 10, 14, 20, 26)):
        flat(rect(530 + k*10, 394 - hh, 6, hh), SCREEN_G, 220)
    reflect(514, 350, 72, 48, 36)
    shape(circle((520, 432), 13, 24), GUN_D, line=4, shade=2, light=2)
    flat(circle((516, 428), 4, 10), (150, 160, 180))
    for k, c in enumerate(((90, 220, 110), (240, 170, 40), (230, 70, 60))):
        shape(rrect(542 + k*22, 424, 16, 14, 3), tri(c), line=3, shade=1, light=2)
    _slots(604, 384, 1, 40, w=6)
    shape([(560, 474), (612, 474), (612, 490), (574, 490), (574, 520), (560, 520)], ORANGE, line=4, shade=3, light=2)
    _slots(584, 494, 3, 4, gap=8, w=18)
    # đế
    shape([(28, 470), (612, 470), (612, 556), (28, 556)], GUN, line=4, shade=6, light=2)
    shape([(18, 540), (148, 540), (148, 572), (18, 572)], GUN_D, line=4, shade=2, light=1)
    shape([(492, 540), (622, 540), (622, 572), (492, 572)], GUN_D, line=4, shade=2, light=1)
    for x in (82, 556):
        glow_bar(x - 18, 528, 36, 8)
    shape(rect(176, 482, 288, 30), GUN_D, line=4, shade=2, light=1)
    shape(rrect(250, 488, 140, 14, 3), ((30, 32, 42),)*3, line=2, shade=0, light=0)
    shape(rect(150, 512, 340, 52), GUN, line=4, shade=4, light=2)
    hazard(204, 522, 232, 20, 18)
    for x in (166, 474):
        rivet_dot((x, 538), 3)
    for x in (52, 74):                                                                # ống dẫn từ hộp tản nhiệt xuống đế
        _pipe = [(x, 450), (x, 500 + (74 - x)), (150, 500 + (74 - x))]
        stroke(_pipe, OUT, 15); stroke(_pipe, CHROME[1], 11); stroke(_pipe, CHROME[0], 7)
        stroke([(x - 2, 456), (x - 2, 494)], CHROME[2], 2)
    shape(rect(112, 488, 14, 40), ORANGE, line=3, shade=1, light=1)
    # buồng kính
    _plate(150, 270, 340, 200, GUN, r=14, rivets=False, seed=5)
    for x, y in ((164, 280), (476, 280), (164, 460), (476, 460)):
        rivet_dot((x, y), 3)
    grad(rrect(gx0, gy0, gx1 - gx0, gy1 - gy0, 14), (60, 200, 220), (12, 96, 118))
    for x in (226, 414):                                                              # máy nhỏ mờ phía sau kính
        flat(rect(x - 26, 322, 52, 100), (20, 90, 110), 180)
        for k in range(3):
            flat(rect(x - 12 + k*10, 330, 6, 6), (180, 250, 255))
        _slots(x - 14, 352, 4, 18, gap=8, w=4)
        stroke([(x, 380), (x, 412), (x + 30, 412)], (110, 220, 230), 1.6, 150)
    for side in (-1, 1):                                                              # ngàm kẹp hai bên
        f = lambda x: 320 + (x - 320)*side
        shape(rect(min(f(170), f(206)), 368, 36, 16), CHROME, line=3, shade=2, light=2)
        pts = [(f(206), 344), (f(238), 344), (f(244), 354), (f(222), 356), (f(222), 396), (f(244), 398), (f(238), 408), (f(206), 408)]
        shape(pts, CHROME, line=3, shade=3, light=2)
        flat(rect(min(f(232), f(244)), 346, 12, 6), ORANGE[0])
        flat(rect(min(f(232), f(244)), 400, 12, 6), ORANGE[0])
        shape(rect(min(f(206), f(220)), 408, 14, 30), GUN_D, line=3, shade=1, light=1)
    x0, x1, y0, y1 = CORE                                                             # lõi năng lượng
    shape([(282, 448), (290, 430), (350, 430), (358, 448)], GUN, line=3, shade=2, light=1)
    _slots(306, 436, 4, 8, gap=8, w=4)
    shape(rrect(x0 - 4, y0 - 10, 48, 14, 3), GUN_D, line=3, shade=1, light=1)
    glow(rect(x0, y0, 40, y1 - y0 - 10), CYAN, 8, 200)
    shape(rect(x0 + 4, y0 + 4, 32, y1 - y0 - 18), ((120, 236, 255), (60, 180, 230), (230, 252, 255)), line=3, shade=3, light=3)
    for k in range(4):
        flat(rect(x0 + 10, y0 + 12 + k*15, 20, 6), CYAN_L)
    for y in (y0 - 4, y1 - 16):
        for x in (x0 - 4, x0 + 34):
            shape(rect(x, y, 10, 10), ORANGE, line=2, shade=1, light=1)
    for x in (gx0 + 40, gx1 - 120):                                                   # đèn trần buồng
        glow_bar(x, gy0 + 8, 80, 8)
    reflect(gx0, gy0, gx1 - gx0, gy1 - gy0, 50)
    stroke(rrect(gx0, gy0, gx1 - gx0, gy1 - gy0, 14) + [rrect(gx0, gy0, gx1 - gx0, gy1 - gy0, 14)[0]], OUT, 4)
    shape(rect(166, 452, 308, 22), GUN, line=4, shade=2, light=2)                      # gờ dưới kính
    for k in range(6):
        rivet_dot((186 + k*54, 463), 3)
    for side in (-1, 1):
        _arm(side)
    return save('upgrade_bench')

def hatch():
    """Cửa ra: cửa đôi xanh đen có ô kính, đèn ngang cyan, sọc cảnh báo hai bên (y như cửa trạm bên ngoài)."""
    global cur
    cur = Pic(288, 400)
    shape([(10, 60), (40, 30), (248, 30), (278, 60), (278, 396), (10, 396)], PANEL, line=4, shade=8, light=2)
    hazard(18, 230, 26, 160, 14)
    hazard(244, 230, 26, 160, 14)
    shape([(52, 78), (76, 58), (212, 58), (236, 78), (236, 396), (52, 396)], NAVY, line=4, shade=6, light=2)
    for x in (60, 148):                                                       # hai cánh
        shape(rrect(x, 70, 80, 320, 8), NAVY, line=3, shade=6, light=2)
        shape([(x+14, 100), (x+66, 100), (x+66, 140), (x+56, 150), (x+14, 150)], NAVY, line=3, shade=0, light=0)
        grad([(x+18, 104), (x+62, 104), (x+62, 138), (x+54, 146), (x+18, 146)], (130, 210, 250), (50, 130, 210))
        reflect(x+18, 104, 44, 42, 90)
        shape(rrect(x+12, 300, 56, 60, 8), RECESS, line=3, shade=3, light=1)
        for k in range(4):
            flat(circle((x+22+k*12, 226), 3, 10), (120, 150, 190))
    stroke([(64, 212), (120, 212), (136, 200), (226, 200)], CYAN, 5)
    glow([(64, 212), (120, 212), (136, 200), (226, 200)], CYAN, 5, 160, line=6)
    shape(rrect(104, 4, 80, 34, 8), NAVY, line=3, shade=0, light=1)           # biển "LỐI RA"
    glow(rrect(110, 10, 68, 22, 6), (110, 255, 150), 6, 200)
    flat([(122, 21), (144, 13), (144, 17), (166, 17), (166, 25), (144, 25), (144, 29)], (20, 70, 36))
    return save('exit_hatch')

def pipes():
    global cur
    cur = Pic(256, 64)
    for y, r, col in ((18, 12, PANEL), (46, 9, PANEL_D)):
        shape(rect(-6, y - r, 268, r*2), col, line=3, shade=3, light=2)
    stroke([(-6, 14), (262, 14)], (255, 255, 255), 2, 140)
    for x in (40, 168):
        shape(rrect(x, 0, 16, 64, 4), NAVY, line=2, shade=0, light=1)
    a = save('pipe_h')
    cur = Pic(64, 256)
    for x, r, col in ((20, 12, PANEL), (46, 9, PANEL_D)):
        shape(rect(x - r, -6, r*2, 268), col, line=3, shade=3, light=2)
    for y in (60, 188):
        shape(rrect(0, y, 64, 16, 4), NAVY, line=2, shade=0, light=1)
    save('pipe_v')
    return a

def crates():
    """Thùng hàng kim loại trắng có sọc cảnh báo và tem cyan."""
    global cur
    cur = Pic(224, 192)
    def box(x, y, w, h, col, seed):
        shape(rrect(x, y, w, h, 6), col, line=3, shade=6, light=2)
        shape(rrect(x+8, y+8, w-16, h-16, 4), PANEL_D if col is PANEL else col, line=2, shade=2, light=1)
        hazard(x+10, y+h-24, w-20, 12, 16)
        glow_bar(x+w*.3, y+16, w*.4, 9)
        rivet_dot((x+8, y+8), 2.4); rivet_dot((x+w-8, y+8), 2.4)
        scratches(x, y, w, h, seed, 3)
    box(8, 96, 108, 92, PANEL, 41)
    box(112, 112, 104, 76, PANEL_D, 42)
    box(30, 12, 84, 84, PANEL, 43)
    return save('crates')

def tank_rack():
    """Bình khí kiểu trụ bình bên ngoài trạm: thân trắng bạc, ô sáng cyan."""
    global cur
    cur = Pic(224, 256)
    shape(rrect(4, 232, 216, 20, 4), NAVY, line=3, shade=0, light=1)
    for k in range(4):
        x = 14 + k*52
        shape(rrect(x+12, 26, 20, 28, 4), PANEL_D, line=2, shade=2, light=1)
        flat(circle((x+22, 24), 5, 12), (255, 96, 84))
        shape(rrect(x, 44, 44, 192, 20), PANEL, line=3, shade=7, light=2)
        shape(rrect(x+8, 84, 28, 110, 12), NAVY, line=2, shade=0, light=0)
        glow_bar(x+14, 92, 16, 94)
        stroke([(x+4, 70), (x+40, 70)], PANEL[1], 3)
        stroke([(x+4, 210), (x+40, 210)], PANEL[1], 3)
    shape(rect(4, 126, 216, 10), PANEL_D, line=2, shade=0, light=1)
    return save('tank_rack')

def plant():
    global cur
    cur = Pic(128, 192)
    rnd = random.Random(7)
    for k in range(9):
        a = math.radians(-70 + k*17 + rnd.uniform(-6, 6))
        tip = (64 + math.sin(a)*70, 120 - math.cos(a)*100 + abs(math.sin(a))*30)
        shape([(60, 124), (tip[0] - 8, tip[1] + 10), tip, (tip[0] + 8, tip[1] + 6), (68, 124)],
              tri((70, 196, 150) if k % 2 else (46, 160, 128)), line=2, shade=3, light=2)
    shape([(28, 120), (100, 120), (92, 186), (36, 186)], PANEL, line=3, shade=5, light=2)       # chậu kim loại
    glow_bar(40, 146, 48, 8)
    shape(rect(24, 112, 80, 14), PANEL_D, line=3, shade=1, light=1)
    return save('plant')

def shelf():
    """Kệ mẫu vật: khung trắng, lọ màu như trong cửa kính của trạm."""
    global cur
    cur = Pic(256, 240)
    shape(rrect(6, 4, 244, 232, 8), PANEL, line=3, shade=6, light=2)
    grad(rrect(18, 14, 220, 212, 4), (140, 206, 240), (70, 150, 210))
    rnd = random.Random(5)
    for y in (80, 150, 222):
        x = 26
        while x < 214:
            w = rnd.choice((20, 24, 28))
            h = rnd.randint(30, 52)
            c = rnd.choice(((90, 220, 170), (255, 150, 200), (240, 200, 90), (150, 230, 120), (255, 255, 255)))
            shape(rrect(x, y - h, w, h, 6), ((224, 240, 250), (170, 200, 220), (255, 255, 255)), line=2, shade=0, light=1)
            flat(rrect(x + 3, y - h*0.6, w - 6, h*0.6 - 3, 4), c)
            shape(rect(x + 4, y - h - 6, w - 8, 8), NAVY, line=1, shade=0, light=0)
            x += w + rnd.randint(6, 12)
        shape(rect(12, y, 232, 10), PANEL_D, line=2, shade=0, light=1)
    reflect(18, 14, 220, 212, 50)
    return save('shelf')

def aquarium():
    global cur
    cur = Pic(256, 224)
    shape(rrect(8, 172, 240, 48, 8), PANEL, line=3, shade=6, light=2)
    hazard(24, 196, 100, 14, 18)
    glow_bar(150, 194, 80, 10)
    shape(rrect(14, 10, 228, 168, 10), PANEL_D, line=4, shade=2, light=2)
    pts = rrect(24, 20, 208, 148, 6)
    grad(pts, (40, 150, 150), (10, 56, 70))
    glow(circle((128, 96), 40), (120, 255, 170), 16, 150)
    flat(ellipse((128, 82), 30, 22), (160, 255, 200), 210)                      # sứa đột biến
    for k in range(5):
        x = 108 + k*10
        stroke([(x, 96), (x + 4, 118), (x - 2, 138), (x + 3, 154)], (160, 255, 200), 3, 200)
    for k in range(8):
        flat(circle((40 + k*24, 156 - (k % 3)*30), 3 + k % 3, 12), (210, 255, 240), 120)
    reflect(24, 20, 208, 148, 70)
    return save('aquarium')

def sofa():
    global cur
    cur = Pic(256, 128)
    c = tri((70, 120, 170), .66, 1.2)
    shape(rrect(10, 18, 236, 66, 16), c, line=3, shade=6, light=2)
    shape(rrect(4, 60, 248, 46, 12), c, line=3, shade=6, light=2)
    stroke([(128, 28), (128, 72)], c[1], 3)
    shape(rrect(2, 98, 252, 18, 6), PANEL, line=3, shade=2, light=2)
    for x in (18, 220):
        shape(rect(x, 112, 18, 14), NAVY, line=2, shade=0, light=0)
    return save('sofa')

def poster():
    global cur
    cur = Pic(208, 144)
    shape(rrect(2, 2, 204, 140, 8), PANEL, line=3, shade=3, light=2)
    screen(16, 16, 176, 112, 'none', CYAN, 2)
    pts = [(34, 104), (76, 82), (112, 94), (148, 56), (178, 38)]
    stroke(pts, (150, 220, 255), 3, 220)
    for i, p in enumerate(pts):
        col = (120, 255, 160) if i < 2 else (255, 110, 100) if i == len(pts) - 1 else (255, 220, 120)
        glow(circle(p, 7), col, 4, 150)
        flat(circle(p, 6, 16), col)
    for k in range(3):
        stroke([(26, 28 + k*8), (76 - k*10, 28 + k*8)], (220, 240, 255), 2, 200)
    return save('poster_map')

def bunk():
    """Giường tầng của khu nghỉ (2.5 x 2 unit)."""
    global cur
    cur = Pic(320, 256)
    for x in (6, 296):
        shape(rect(x, 6, 18, 246), PANEL, line=3, shade=4, light=2)
    for y in (30, 148):
        shape(rrect(20, y + 40, 280, 30, 6), PANEL_D, line=3, shade=3, light=2)
        shape(rrect(26, y + 14, 268, 30, 10), tri((94, 140, 190), .66, 1.2), line=3, shade=4, light=2)   # đệm
        shape(rrect(36, y + 2, 60, 26, 10), ((236, 242, 250), (180, 192, 214), (255, 255, 255)), line=3, shade=3, light=1)
    glow_bar(110, 112, 100, 8)
    return save('bunk')

def table():
    global cur
    cur = Pic(256, 128)
    shape(rrect(4, 14, 248, 20, 6), PANEL, line=3, shade=3, light=2)
    shape(rect(112, 34, 32, 76), PANEL_D, line=3, shade=3, light=1)
    shape(rrect(64, 106, 128, 18, 6), NAVY, line=3, shade=0, light=1)
    shape(rrect(30, -2 + 2, 30, 14, 4), tri((226, 82, 72)), line=2, shade=1, light=1)     # cốc
    shape(rrect(170, 0, 56, 16, 4), NAVY, line=2, shade=0, light=1)                         # máy tính bảng
    flat(rrect(174, 3, 48, 9, 3), CYAN)
    return save('table')

def server_rack():
    global cur
    cur = Pic(160, 288)
    shape(rrect(6, 6, 148, 278, 8), PANEL, line=4, shade=8, light=2)
    shape(rrect(20, 22, 120, 240, 4), NAVY, line=3, shade=0, light=0)
    rnd = random.Random(8)
    for k in range(9):
        y = 28 + k*26
        shape(rrect(26, y, 108, 20, 3), RECESS, line=2, shade=0, light=1)
        for j in range(4):
            c = rnd.choice(((120, 255, 160), CYAN, CYAN, (255, 196, 60)))
            flat(circle((36 + j*10, y + 10), 2.6, 10), c)
        stroke([(84, y + 10), (126, y + 10)], (30, 40, 62), 3)
    glow(rrect(20, 22, 120, 240, 4), CYAN, 8, 40)
    hazard(20, 266, 120, 12, 16)
    return save('server_rack')

def bubble():
    """Bong bóng thoại: nền xanh đen trong mờ, viền cyan (như HUD)."""
    global cur
    cur = Pic(96, 72)
    glow(rrect(6, 6, 84, 60, 20), CYAN, 4, 120)
    shape(rrect(4, 4, 88, 64, 22), ((60, 200, 250),)*3, line=0, shade=0, light=0)
    flat(rrect(7, 7, 82, 58, 19), (16, 26, 46), 240)
    a = save('speech_bubble')
    cur = Pic(40, 28)
    flat([(4, 0), (36, 0), (12, 26)], (60, 200, 250))
    flat([(9, 0), (31, 0), (13, 19)], (16, 26, 46), 240)
    save('speech_tail')
    return a


# =============================================================== phòng nhìn chéo từ trên (sàn, tường bao, bệ giữa phòng)
FLOOR   = ((104, 120, 152), (78, 92, 122), (132, 148, 178))     # sàn tối hơn tường để đồ đạc, nhân vật nổi lên

def floor_top():
    """Sàn nhìn từ trên (4 x 4 unit): 16 tấm thép có gân, một tấm lưới thông gió, một rãnh đèn cyan."""
    global cur
    cur = Pic(512, 512)
    flat(rect(0, 0, 512, 512), (58, 70, 98))                                   # khe giữa các tấm
    for i in range(16):
        x, y = 2 + (i % 4)*128, 2 + (i // 4)*128
        shape(rrect(x, y, 124, 124, 5), FLOOR, line=2, shade=3, light=2)
        for cx, cy in ((x+9, y+9), (x+115, y+9), (x+9, y+115), (x+115, y+115)):
            rivet_dot((cx, cy), 2.2)
        if i in (1, 6, 11, 12):                                                # gân chống trượt
            for k in range(4):
                stroke([(x+24, y+34 + k*18), (x+100, y+34 + k*18)], FLOOR[1], 3)
        scratches(x, y, 124, 124, 51 + i, 2, alpha=35)
    vent(276, 148, 104, 104, 8)
    glow_bar(30, 444, 196, 8)
    return save('floor_top')

def wall_side():
    """Mặt trên tường bên (1 x 2 unit), mép phải giáp sàn (tường phải: lật ngang)."""
    global cur
    cur = Pic(128, 256)
    shape(rect(-6, -6, 140, 268), NAVY, line=0, shade=0, light=0)
    shape(rect(8, -6, 100, 268), PANEL, line=3, shade=6, light=2)
    shape(rect(36, -6, 40, 268), PANEL_D, line=2, shade=2, light=1)
    for y in (24, 128, 232):
        rivet_dot((22, y)); rivet_dot((92, y))
    shape(rect(106, -6, 28, 268), RECESS, line=3, shade=0, light=1)
    glow_bar(112, 10, 12, 236)
    return save('wall_side')

def wall_bottom():
    """Mặt trên bức tường thấp phía trước (2 x 0.75 unit), mép trên giáp sàn."""
    global cur
    cur = Pic(256, 96)
    shape(rect(-6, 24, 268, 80), PANEL, line=3, shade=6, light=2)
    shape(rect(-6, 50, 268, 26), PANEL_D, line=2, shade=2, light=1)
    for x in (32, 160):
        rivet_dot((x, 86)); rivet_dot((x + 64, 86))
    hazard(-6, 6, 268, 18, 26)
    return save('wall_bottom')

def holo_pad():
    """Bệ tròn giữa phòng đặt máy nâng cấp (nhìn chéo: hình elip)."""
    global cur
    cur = Pic(512, 256)
    c = (256, 128)
    shape(ellipse(c, 244, 118), PANEL, line=4, shade=8, light=2)
    shape(ellipse(c, 214, 100), NAVY, line=3, shade=0, light=0)
    m_outer, m_inner = ellipse(c, 206, 95), ellipse(c, 186, 85)
    flat(m_outer, YELLOW[0])
    for k in range(24):                                                        # vòng sọc cảnh báo
        a0, a1 = k/24*math.tau, (k + .5)/24*math.tau
        flat([(c[0] + math.cos(a0)*210, c[1] + math.sin(a0)*98), (c[0] + math.cos(a1)*210, c[1] + math.sin(a1)*98),
              (c[0] + math.cos(a1)*182, c[1] + math.sin(a1)*83), (c[0] + math.cos(a0)*182, c[1] + math.sin(a0)*83)], (30, 32, 40))
    shape(m_inner, RECESS, line=3, shade=0, light=0)
    glow(ellipse(c, 150, 66), CYAN, 14, 150)
    for r in (150, 108, 64):
        stroke(ellipse(c, r, r*.45) + [ellipse(c, r, r*.45)[0]], CYAN, 3, 220)
    flat(ellipse(c, 40, 18), CYAN_L)
    for k in range(8):
        a = k/8*math.tau
        rivet_dot((c[0] + math.cos(a)*229, c[1] + math.sin(a)*109), 4)
    return save('holo_pad')


# =============================================================== xem trước
NAMES = ('wall_tile', 'floor_tile', 'ceiling_tile', 'baseboard_tile', 'bulkhead_tile', 'door_arch',
         'porthole', 'panorama_window', 'lamp', 'console', 'wall_monitor', 'locker_closed', 'locker_open', 'upgrade_bench',
         'upgrade_bench_holo', 'exit_hatch', 'pipe_h', 'crates', 'tank_rack', 'plant', 'shelf', 'aquarium', 'sofa', 'poster_map',
         'bunk', 'table', 'server_rack', 'speech_bubble', 'floor_top', 'wall_side', 'wall_bottom', 'holo_pad')

def preview():
    tiles = [Image.open(os.path.join(OUT_ENV, n + '.png')) for n in NAMES]
    W = 2000
    rows, x, y, h = [], 0, 0, 0
    for t in tiles:
        if x + t.width > W:
            x, y, h = 0, y + h + 10, 0
        rows.append((t, x, y))
        x += t.width + 10
        h = max(h, t.height)
    sheet = Image.new('RGBA', (W, y + h + 10), (30, 40, 56, 255))
    for t, x, y in rows:
        sheet.alpha_composite(t, (x, y))
    sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'station_preview.png'))


if __name__ == '__main__':
    for f in (wall_tile, wall_base, slab_tile, ceiling_tile, bulkhead_tile, door_arch, porthole,
              panorama, lamp, light_cone, soft_glow, console, wall_monitor, lambda: locker(False), lambda: locker(True), bench,
              lambda: bench(True), hatch, pipes, crates, tank_rack, plant, shelf, aquarium, sofa, poster, bunk, table,
              server_rack, bubble, floor_top, wall_side, wall_bottom, holo_pad):
        f()
    # Đồ đạc dùng ảnh do nhóm cung cấp (ref/props) thay cho bản vẽ bằng code.
    import import_station_props
    if os.path.exists(import_station_props.SRC):
        import_station_props.main()
    preview()
    print('Xong: Art/Environment/StationInterior')
