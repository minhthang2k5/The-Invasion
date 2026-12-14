"""Tảng đá nứt xanh (không biểu tượng). Chạy: python rock1.py"""
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import boulder as K
from boulder import BX, BY, BW, BH, W, H

def veins(mask, seed=7):
    """Mạng vết nứt phủ kín tảng đá: nan toả ra tận mép, nhánh chẻ và đường nối ngang. Trả (điểm, độ rộng)."""
    r = random.Random(seed); out = []; cx, cy = BX - 4, BY + 4
    def edge(a):
        d = 0
        while True:
            x, y = cx + math.cos(a)*d, cy + math.sin(a)*d
            if not (0 <= x < W and 0 <= y < H) or not mask[int(y), int(x)]: return d
            d += 3
    def jag(p, q, rough, depth=3):
        if depth == 0: return [p, q]
        dx, dy = q[0] - p[0], q[1] - p[1]; k = r.uniform(-rough, rough)
        m = ((p[0] + q[0])/2 - dy*k, (p[1] + q[1])/2 + dx*k)
        return jag(p, m, rough, depth - 1)[:-1] + jag(m, q, rough, depth - 1)
    spokes, n = [], 9
    for i in range(n):
        a = math.tau*i/n - math.pi/2 + r.uniform(-.14, .14); d = edge(a)
        pts = jag((cx, cy), (cx + math.cos(a)*d*1.04, cy + math.sin(a)*d*1.04), .2)
        spokes.append(pts); out.append((pts, r.uniform(8.5, 11)))
        for at, turn in ((3, 1), (5, -1)):                    # nhánh chẻ ra tận mép
            x, y = pts[at]; b = a + turn*r.uniform(.45, .8); ln = d*r.uniform(.4, .62)
            out.append((jag((x, y), (x + math.cos(b)*ln, y + math.sin(b)*ln), .22, 2), r.uniform(4.5, 6)))
    for i in range(n):                                        # đường nối giữa hai nan cạnh nhau
        p, q = spokes[i], spokes[(i + 1) % n]
        out.append((jag(p[4], q[5 if i % 2 else 3], .18, 2), r.uniform(3.6, 4.6)))
        if i % 2 == 0: out.append((jag(p[6], q[6], .2, 2), r.uniform(3, 3.8)))
    return out

def style():
    rock, mask, _, _, tint = K.style_crack()
    cracks = veins(mask)
    # rãnh tối khắc vào đá để vết nứt có chiều sâu
    groove = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(groove)
    for pts, w in cracks:
        d.line(pts, fill=(6, 12, 20, 235), width=int(w + 4), joint='curve')
        d.line([(x + 2, y + 3) for x, y in pts], fill=(176, 208, 216, 120), width=2, joint='curve')
    rock = rock.copy(); rock.alpha_composite(K.clip(groove, mask))
    def glow(t):
        l = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(l)
        charged = max(0.0, min(1.0, (t - K.CHARGE)/(K.FIRE - K.CHARGE))) if t >= K.CHARGE else 0.0
        beat = .7 + .3*math.sin(t*.28)
        for i, (pts, w) in enumerate(cracks):
            for j, (a, b) in enumerate(zip(pts, pts[1:])):
                # ánh sáng chạy từ tâm ra ngọn; tụ kỹ năng thì đá rực lên theo
                wave = .5 + .5*math.sin(t*.45 - j*.8 - i*.3)
                k = min(1.0, beat*(.55 + .45*wave) + .45*charged)
                width = max(2, int(w*(1 - .6*j/len(pts))*(.66 + .22*charged)))
                d.line([a, b], fill=(30, 208, 255, int(255*k)), width=width)
                if width > 2: d.line([a, b], fill=(214, 252, 255, int(255*k*wave + 60*charged)), width=max(1, width//3))
        cx, cy = BX - 8, BY + 6; s = 1 + .12*math.sin(t*.28) + .7*charged     # chỗ nứt toác ở giữa
        d.polygon([(cx + x*s, cy + y*s) for x, y in ((-4, -17), (6, -6), (15, -2), (5, 5), (8, 18), (-3, 8), (-15, 9), (-7, -2))], fill=(205, 250, 255, 245))
        K.clip(l, mask)
        halo = l.filter(ImageFilter.GaussianBlur(15)); halo.putalpha(halo.getchannel('A').point(lambda v: min(255, v*3)))
        K.clip(halo, mask); soft = l.filter(ImageFilter.GaussianBlur(4))
        out = Image.new('RGBA', (W, H)); out.alpha_composite(halo); out.alpha_composite(soft); out.alpha_composite(l)
        e = ImageDraw.Draw(out); r = random.Random(19)
        for i in range(16):                  # đốm sáng rỉ ra từ kẽ nứt
            u = (r.random() + t*.018*(1 + r.random())) % 1.0
            x = BX + r.uniform(-BW*.42, BW*.42) + math.sin(t*.2 + i)*4; y = BY + r.uniform(-BH*.3, BH*.4) - u*60
            s = 1.5 + 2*r.random(); e.ellipse([x - s, y - s, x + s, y + s], fill=(170, 244, 255, int(220*math.sin(math.pi*u))))
        return out
    return rock, mask, glow, K.voronoi_pieces(rock, mask, 4, 24), tint

if __name__ == '__main__':
    base = K.corridor(); st = style()
    font = ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', 30)
    frames = []
    for t in range(K.FRAMES):
        im = K.frame(base, st, t).convert('RGB')
        label = 'Đá chặn lối' if t < K.SHOOT else 'Bắn súng: không ăn thua' if t < K.CHARGE else 'Q: tụ kỹ năng' if t < K.FIRE else 'Cá mập phá đá!' if t < 66 else 'Đường đã mở'
        ImageDraw.Draw(im).text((16, 12), label, fill=(255, 224, 130), font=font)
        frames.append(im)
    picks = (3, 38, 52, 86)
    mix = Image.new('RGB', (W*4, H))
    for i, t in enumerate(picks): mix.paste(frames[t], (i*W, 0))
    pal = mix.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save('rock1.gif', save_all=True, append_images=q[1:], duration=K.MS, loop=0)
    frames[3].save('rock1_still.png')
