"""Frame tê liệt (kiểu X-quang, màu khớp tia sứa). Chạy (cùng thư mục stun.py, jelly_*.py): python stun_frames.py <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import stun as s
import jelly_bolts as jb

def duotone(im, stops):
    """Tô lại thân theo độ sáng: tối -> sáng đi qua các màu cho trước."""
    a = np.array(im.convert('RGBA')).astype(np.float32)
    lum = (a[..., :3] @ np.array((.3, .59, .11), np.float32))/255
    pos = [p for p, _ in stops]
    for c in range(3):
        a[..., c] = np.interp(lum, pos, [col[c] for _, col in stops])
    return Image.fromarray(a.astype(np.uint8), 'RGBA')

BODIES = (   # X-quang (âm bản), loé băng, tím điện
    [(0, (235, 250, 255)), (.3, (90, 215, 255)), (.6, (120, 60, 220)), (1, (16, 10, 52))],
    [(0, (24, 20, 80)), (.35, (60, 190, 255)), (.7, (185, 240, 255)), (1, (255, 255, 255))],
    [(0, (14, 8, 46)), (.4, (110, 50, 205)), (.75, (175, 100, 255)), (1, (215, 240, 255))],
)

def overlay(i, n=10):
    rnd = random.Random(i*31 + 9)
    jb.FW, jb.FH = s.W, s.H
    C = s.C
    fx = jb.Fx()
    # quầng điện nền đứng yên (không chớp), tím ngoài xanh trong
    for k in range(4):                       # tia phóng ra, cùng cách vẽ với tia của sứa
        a = i*.9 + k*math.tau/4 + rnd.uniform(-.4, .4)
        p = (C[0] + math.cos(a)*22, C[1] + math.sin(a)*28)
        q = (C[0] + math.cos(a)*rnd.uniform(72, 94), C[1] + math.sin(a)*rnd.uniform(64, 84))
        jb.bolt(fx, p, q, rnd, 1.5, jb.CYAN if k % 2 == 0 else jb.VIOLET, 1.0, 2, .36)
        jb.bolt(fx, p, (q[0] + rnd.uniform(-9, 9), q[1] + rnd.uniform(-9, 9)), rnd, .8, jb.VIOLET if k % 2 == 0 else jb.CYAN, .8, 0, .46)
    s.arcs(fx, rnd, 3, .7, jb.CYAN); s.arcs(fx, rnd, 2, .7, jb.VIOLET, 60)
    for k in range(2):                       # quả plasma nhỏ bám trên giáp
        jb.plasma(fx, rnd.choice(s.EDGE), 3.2, i*2 + k*5, rnd)
    for _ in range(12):
        fx.dot((C[0] + rnd.uniform(-70, 70), C[1] + rnd.uniform(-66, 66)), rnd.uniform(.5, 1.4), jb.ICE, rnd.uniform(.4, 1))
    a = np.array(fx.apply(Image.new('RGB', (s.W*s.K, s.H*s.K), (0, 0, 0)))).astype(np.float32)
    al = np.clip((a.max(axis=2) - 6)*255/249, 0, 255)
    col = np.clip(a*255/np.maximum(a.max(axis=2, keepdims=True), 1), 0, 255)
    bolts = Image.fromarray(np.dstack([col, al]).astype(np.uint8), 'RGBA')
    halo = Image.new('L', bolts.size, 0)     # quầng tím mờ, trong suốt, không chớp
    K = s.K
    ImageDraw.Draw(halo).ellipse([(C[0] - 52)*K, (C[1] - 56)*K, (C[0] + 52)*K, (C[1] + 56)*K], fill=62)
    out = Image.new('RGBA', bolts.size, (125, 90, 255, 0))
    out.putalpha(halo.filter(ImageFilter.GaussianBlur(17*K)))
    out.alpha_composite(bolts)
    return out

def body_frame(k):
    full = Image.open(s.P + 'player_basic_idle_00.png').convert('RGBA')
    return duotone(full, BODIES[k])

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for k in range(3): body_frame(k).save(os.path.join(out, f'player_basic_stun_{k:02d}.png'))
    for i in range(10): overlay(i).save(os.path.join(out, f'stun_fx_{i:02d}.png'))
    prev = []
    for step in range(20):
        bg = Image.new('RGBA', (s.W*s.K, s.H*s.K), (12, 36, 60, 255))
        body = body_frame((step*8//20) % 3).resize((230*s.K, 192*s.K), Image.LANCZOS)
        bg.alpha_composite(body, ((s.C[0] - 115)*s.K, (s.C[1] - 96)*s.K))
        bg.alpha_composite(overlay(step % 10))
        prev.append(bg.convert('RGB').resize((480, 400), Image.LANCZOS))
    prev[0].save(os.path.join(out, '..', 'stun3_preview.gif'), save_all=True, append_images=prev[1:], duration=50, loop=0)
    strip = Image.new('RGB', (1440, 400))
    for j, f in enumerate((prev[0], prev[3], prev[6])): strip.paste(f, (j*480, 0))
    strip.save(os.path.join(out, '..', 'stun3_still.png'))
