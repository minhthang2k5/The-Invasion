"""Animation cá đỏ từ concept trong GDD (uốn hình gốc). Ảnh gốc: word/media/image4.gif trong Docs/GDD.docx. Chạy: python fish_anim.py <ảnh gốc> <thư mục frame> <thư mục xem>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

FW, FH = 320, 288
OFF = (FW - 261)//2, (FH - 174)//2          # đặt hình gốc giữa khung
HINGE = np.array((54.0, 103.0))             # khớp hàm (tọa độ hình gốc)
CENTER = np.array((130.0, 92.0))

def load(path):
    a = np.array(Image.open(path).convert('RGBA')).astype(np.float32)
    w = Image.new('L', (261, 174), 0)       # vùng hàm dưới, mép mềm để không rách hình
    ImageDraw.Draw(w).polygon([(4, 108), (34, 107), (50, 101), (68, 108), (70, 122), (56, 138), (24, 146), (6, 126)], fill=255)
    jaw = np.array(w.filter(ImageFilter.GaussianBlur(3))).astype(np.float32)/255
    return a, jaw

def warp(src, jaw_w, *, phase=0.0, amp=0.0, jaw=0.0, dx=0.0, dy=0.0, rot=0.0, sx=1.0, sy=1.0, fins=0.0, curl=0.0, flap=0.0, tailflap=0.0):
    yy, xx = np.mgrid[0:FH, 0:FW].astype(np.float32)
    x, y = xx - OFF[0] + .5, yy - OFF[1] + .5
    # 1. đảo phép dời, xoay, co giãn
    x, y = x - dx - CENTER[0], y - dy - CENTER[1]
    a = math.radians(-rot)
    x, y = x*math.cos(a) - y*math.sin(a), x*math.sin(a) + y*math.cos(a)
    x, y = x/sx + CENTER[0], y/sy + CENTER[1]
    # 2. uốn thân: càng về đuôi biên độ càng lớn
    t = np.clip((x - 95)/165, 0, None)
    y = y - amp*t**1.4*np.sin(phase - (x - 95)/42) - curl*t**2
    y = y - fins*np.clip((y - 112)/55, 0, 1)*np.clip((200 - x)/100, 0, 1)*np.sin(phase + 1.3 - x/38)
    # 2b. vẫy vây: vây lưng và vây bụng vươn lên / cụp xuống quanh gốc vây, thuỳ đuôi xoè / khép
    if flap:
        wx = np.clip((x - 40)/30, 0, 1)*np.clip((215 - x)/30, 0, 1)
        y = np.where(y < 80, 80 + (y - 80)/(1 + flap*wx), y)
        y = np.where(y > 112, 112 + (y - 112)/(1 - flap*wx*.9), y)
    if tailflap:
        wt = np.clip((x - 190)/30, 0, 1)
        y = 96 + (y - 96)/(1 + tailflap*wt)
    # 3. xoay hàm dưới quanh khớp (góc dương = khép lại)
    if jaw:
        sxp, syp = x, y
        for _ in range(3):
            ix = np.clip(sxp.astype(int), 0, 260); iy = np.clip(syp.astype(int), 0, 173)
            th = math.radians(-jaw)*jaw_w[iy, ix]
            rx, ry = x - HINGE[0], y - HINGE[1]
            sxp = HINGE[0] + rx*np.cos(th) - ry*np.sin(th)
            syp = HINGE[1] + rx*np.sin(th) + ry*np.cos(th)
        x, y = sxp, syp
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    ok = (ix >= 0) & (ix < 261) & (iy >= 0) & (iy < 174)
    out = np.zeros((FH, FW, 4), np.float32)
    out[ok] = src[iy[ok], ix[ok]]
    return out

def tint(a, color, k):
    a = a.copy(); m = a[..., 3] > 0
    a[m, :3] += (np.array(color, np.float32) - a[m, :3])*k
    return a

def glow_boost(a, k):
    a = a.copy()
    g = (a[..., 1] > 110) & (a[..., 1] > a[..., 0]*.85) & (a[..., 2] < 120) & (a[..., 3] > 0)
    a[g, :3] += (np.array((225, 255, 120), np.float32) - a[g, :3])*k
    return a

def rim(a, color, alpha):
    """Viền sáng quanh thân (báo hiệu đòn)."""
    m = Image.fromarray((a[..., 3] > 0).astype(np.uint8)*255)
    m = m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9))   # bịt các lỗ chấm trong hình gốc
    edge = np.array(m.filter(ImageFilter.MaxFilter(5))).astype(bool) & ~np.array(m).astype(bool)
    a = a.copy(); a[edge] = (*color, alpha)
    return a

def img(a): return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')

def bubble(im, x, y, r, al=220):
    l = Image.new('RGBA', im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(l)
    d.ellipse([x-r, y-r, x+r, y+r], outline=(176, 236, 252, al), fill=(120, 214, 240, al//5))
    d.point((x - r//2, y - r//2), fill=(255, 255, 255, al)); im.alpha_composite(l)

def build(path):
    src, jw = load(path)
    W = lambda **k: warp(src, jw, **k)
    A = {}
    A['swim'] = [img(W(phase=(p := math.tau*i/8), amp=11, fins=5, dy=2*math.sin(p), jaw=3 + 4*math.sin(p),
                      flap=.2*math.sin(p + .6), tailflap=.16*math.sin(p - 1.4))) for i in range(8)]
    A['alert'] = [img(glow_boost(W(phase=i*.7, amp=5, jaw=j, rot=r, dx=d, fins=3), g)) for i, (j, r, d, g) in enumerate(
        ((4, 2, 1, .3), (-8, 6, 4, .8), (-13, 7, 5, 1.0), (-9, 5, 4, .6)))]
    wind = []
    for i, (d, sx, j, curl, red) in enumerate(((5, .97, 8, 6, .08), (11, .93, 14, 12, .0), (15, .90, 17, 16, .18),
                                               (17, .89, 8, 18, .05), (17, .89, -10, 18, .24), (18, .88, -17, 19, .05))):
        a = glow_boost(W(phase=i*1.9, amp=6, jaw=j, dx=d, sx=sx, sy=1/sx**.5, curl=curl, fins=3), .7)
        a = tint(a, (255, 40, 30), red)
        if i % 2 == 0: a = rim(a, (255, 90, 60), 255)        # nhấp nháy viền đỏ: sắp lao
        wind.append(img(a))
    A['windup'] = wind
    bite = []
    for i, (d, sx, j, streak) in enumerate(((2, 1.06, -16, .4), (-14, 1.13, -20, 1.0), (-22, 1.12, -16, 1.0),
                                            (-24, 1.02, 24, .7), (-18, 1.0, 20, .3), (-8, 1.0, 8, 0))):
        body = img(W(phase=i*2.2, amp=5, jaw=j, dx=d, sx=sx, sy=1/sx**.5, fins=2))
        f = Image.new('RGBA', (FW, FH), (0, 0, 0, 0))
        if streak:
            g = body.copy(); g.putalpha(g.getchannel('A').point(lambda v: int(v*.28*streak)))
            f.alpha_composite(g, (14, 0))
            dr = ImageDraw.Draw(f); rnd = random.Random(i)
            for y in (OFF[1]+25, OFF[1]+57, OFF[1]+115, OFF[1]+151):
                x0 = 236 + rnd.randint(-10, 20); L = int(60*streak)
                dr.line([(x0, y), (min(FW - 1, x0 + L), y)], fill=(190, 236, 255, int(190*streak)), width=1)
        f.alpha_composite(body)
        if i == 3:                                           # chớp khi hàm sập
            dr = ImageDraw.Draw(f); c = (OFF[0] + 4, OFF[1] + 108)
            for ang in range(0, 360, 45):
                r = 16 if ang % 90 == 0 else 9
                e = (c[0] + r*math.cos(math.radians(ang)), c[1] + r*math.sin(math.radians(ang)))
                dr.line([c, e], fill=(255, 244, 200, 255), width=2)
        bite.append(f)
    A['bite'] = bite
    A['hurt'] = [img(tint(W(phase=i, amp=4, jaw=j, dx=d, rot=r, sx=sx), col, k)) for i, (d, r, sx, j, col, k) in enumerate(
        ((7, -5, .95, -8, (255, 255, 255), .85), (12, -9, .93, -12, (255, 60, 50), .55),
         (8, -5, .97, -6, (255, 60, 50), .25), (3, -2, 1.0, 0, (255, 255, 255), 0)))]
    death = []
    for i in range(8):
        t = i/7
        a = W(phase=i*.9*(1 - t), amp=10*(1 - t), jaw=-14*min(1, t*2), rot=165*min(1, t*1.25)**1.4, dy=16*t, dx=6*(1 - t))
        gray = (a[..., :3] @ np.array((.3, .55, .15), np.float32))[..., None]
        a[..., :3] += (gray*np.array((.75, .8, .95), np.float32) - a[..., :3])*min(1, t*1.1)
        a[..., 3] *= 1 - max(0, t - .7)/.3*.75
        f = img(a); rnd = random.Random(9)
        for _ in range(12):
            x, y, sp, r = rnd.randint(70, 250), rnd.randint(110, 185), rnd.uniform(30, 90), rnd.choice((2, 3, 3, 4))
            if i and rnd.random() < .85: bubble(f, x + int(4*math.sin(t*7 + x)), int(y - sp*t), r, int(230*(1 - t*.5)))
        death.append(f)
    A['death'] = death
    # game quy ước sprite quay sang phải (flipX khi quay trái)
    return {k: [f.transpose(Image.FLIP_LEFT_RIGHT) for f in v] for k, v in A.items()}

def chomp(i, n=5, size=128):
    """Hai cung răng sập vào nhau tại chỗ cắn, kèm chớp và giọt đỏ."""
    k = 4
    im = Image.new('RGBA', (size*k, size*k), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    c = size*k/2
    gap = [34, 16, 2, 4, 6][i]*k
    fade = [1, 1, 1, .7, .35][i]
    al = int(255*fade)
    for side in (-1, 1):                                    # -1 hàm trên, 1 hàm dưới
        base = c + side*(gap + 22*k)
        arc = [(c + (j - 4)*9*k, base - side*abs(j - 4)**2*1.1*k) for j in range(9)]
        d.line(arc, fill=(90, 10, 20, al), width=9*k, joint='curve')
        d.line(arc, fill=(206, 44, 36, al), width=5*k, joint='curve')
        for j in range(8):
            x0, y0 = arc[j]; x1, y1 = arc[j + 1]
            L = (19 if j in (1, 6) else 12)*k
            d.polygon([(x0, y0), (x1, y1), ((x0 + x1)/2, (y0 + y1)/2 - side*L)], fill=(255, 244, 214, al), outline=(60, 8, 16, al))
    if i >= 2:
        r = (14 + (i - 2)*12)*k
        for a in range(0, 360, 36):
            t = math.radians(a + i*7)
            d.line([(c + math.cos(t)*r*.55, c + math.sin(t)*r*.55), (c + math.cos(t)*r, c + math.sin(t)*r)],
                   fill=(255, 235, 190, al), width=int(2.5*k))
        rnd = random.Random(5)
        for _ in range(12):
            t, dist, rr = rnd.uniform(0, math.tau), rnd.uniform(.7, 1.3)*r, rnd.uniform(1.5, 3.5)*k
            x, y = c + math.cos(t)*dist, c + math.sin(t)*dist
            d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=(230, 36, 40, al))
    return im.resize((size, size), Image.LANCZOS)

FPS = dict(swim=10, alert=10, windup=10, bite=16, hurt=14, death=8)
NOTE = dict(swim='Bơi', alert='Phát hiện', windup='Báo hiệu', bite='Lao cắn', hurt='Trúng đòn', death='Chết')

if __name__ == '__main__':
    src, art, prev = sys.argv[1:4]
    os.makedirs(art, exist_ok=True); os.makedirs(prev, exist_ok=True)
    A = build(src)
    for i in range(5): chomp(i).save(os.path.join(art, f'bite_fx_{i:02d}.png'))
    for name, frames in A.items():
        for i, f in enumerate(frames): f.save(os.path.join(art, f'fish_red_{name}_{i:02d}.png'))
        s = Image.new('RGBA', (FW*len(frames), FH), (0, 0, 0, 0))
        for i, f in enumerate(frames): s.paste(f, (i*FW, 0))
        s.save(os.path.join(prev, f'fish_red_{name}_sheet.png'))
    con = Image.new('RGBA', (FW*8, FH*6), (14, 44, 72, 255))
    for j, frames in enumerate(A.values()):
        for i, f in enumerate(frames): con.alpha_composite(f, (i*FW, j*FH))
    con.resize((FW*6, FH*9//2), Image.LANCZOS).save(os.path.join(prev, 'fish_contact.png'))
    from PIL import ImageFont
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30)
    out = []
    for step in range(80):
        c = Image.new('RGBA', (FW*3*2, FH*2*2), (14, 44, 72, 255))
        for j, (name, frames) in enumerate(A.items()):
            n, fps = len(frames), FPS[name]
            idx = int(step/20*fps)
            idx = idx % n if name in ('swim', 'windup') else min(idx % (n + max(3, fps//2)), n - 1)
            x, y = (j % 3)*FW*2, (j//3)*FH*2
            c.alpha_composite(frames[idx].resize((FW*2, FH*2), Image.NEAREST), (x, y))
            ImageDraw.Draw(c).text((x + 12, y + 8), NOTE[name], font=font, fill=(255, 255, 255, 255))
        out.append(c.convert('RGB'))
    out[0].save(os.path.join(prev, 'fish_preview.gif'), save_all=True, append_images=out[1:], duration=50, loop=0)
