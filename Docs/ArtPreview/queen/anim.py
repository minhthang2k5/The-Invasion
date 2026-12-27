"""Hoạt ảnh Nữ vương từ ảnh đã tách (src/queen_p1.png): biến dạng lưới theo vùng (tóc, đuôi, đinh ba, thân).
python anim.py <thư mục ra> [scale]   -> 3 kiểu chuyển động: A lơ lửng, B bơi uốn sóng, C rập rờn đe doạ (mỗi kiểu 1 gif + khung PNG)"""
import sys, os, math
import numpy as np
from PIL import Image

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'src', 'queen_p1.png')
def load(scale=1.0):
    im = Image.open(SRC).convert('RGBA')
    if scale != 1.0: im = im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32) / 255
    a[..., :3] *= a[..., 3:4]           # premultiplied
    return a

def smooth(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)

class Rig:
    """toạ độ khoá theo ảnh gốc 834x937, nhân với scale"""
    def __init__(self, h, w, scale, pad=0):
        self.h, self.w, self.s = h, w, scale
        self.pad = pad
        Y, X = np.mgrid[0:h, 0:w].astype(np.float32); self.X, self.Y = (X - pad) / scale, (Y - pad) / scale   # về toạ độ gốc
        self.hip = np.array([330., 440.])
        # trọng số
        px, py = self.X, self.Y
        # đinh ba: đoạn cán P0 -> P1 và đầu
        P0, P1 = np.array([55., 120.]), np.array([345., 705.])
        d = P1 - P0; t = np.clip(((px - P0[0]) * d[0] + (py - P0[1]) * d[1]) / (d @ d), 0, 1)
        dist = np.hypot(px - (P0[0] + t * d[0]), py - (P0[1] + t * d[1]))
        self.w_tri = smooth(1 - (dist - 22) / 40) * (py < 720) * smooth((420 - px) / 60)
        # tóc
        self.w_hair = smooth((px - 270) / 260) * smooth((330 - py) / 90) * (px > 270)
        # đuôi
        r = np.hypot(px - self.hip[0], py - self.hip[1]); self.r = r
        self.w_tail = smooth((r - 120) / 480) * smooth((py - 420) / 120)
        self.perp = np.stack([-(py - self.hip[1]), px - self.hip[0]], -1) / np.maximum(r[..., None], 1)
        # tay phải (bàn tay mở)
        self.w_hand = smooth(1 - np.hypot(px - 510, py - 360) / 110) * smooth((px - 420) / 60)
        self.mask_head = smooth(1 - np.hypot(px - 80, py - 150) / 120)

def remap(src, mx, my):
    h, w = src.shape[:2]
    mx = np.clip(mx, 0, w - 1.001); my = np.clip(my, 0, h - 1.001)
    x0 = mx.astype(np.int32); y0 = my.astype(np.int32); fx = (mx - x0)[..., None]; fy = (my - y0)[..., None]
    return (src[y0, x0] * (1 - fx) * (1 - fy) + src[y0, x0 + 1] * fx * (1 - fy) + src[y0 + 1, x0] * (1 - fx) * fy + src[y0 + 1, x0 + 1] * fx * fy)

STYLES = {
    # tên: (bob, nghiêng(độ), tóc, đuôi, đinh ba(độ), sóng đuôi lan, thở, nhịp lắc, rung tay, phát sáng)
    'A_lo_lung':   dict(bob=7,  tilt=1.0, hair=12, tail=16, tri=1.4, wave=90, breathe=.006, hand=5,  glow=.0),
    'B_boi_uon':   dict(bob=10, tilt=3.2, hair=22, tail=34, tri=2.6, wave=70, breathe=.0,   hand=9,  glow=.0),
    'C_dap_doa':   dict(bob=5,  tilt=.6,  hair=16, tail=20, tri=.8,  wave=110, breathe=.014, hand=12, glow=.5, flick=True),
}

def frame(src, rig, st, ph):
    """ph in [0,1): pha vòng lặp"""
    w2 = 2 * math.pi * ph; s = rig.s
    X, Y = rig.X, rig.Y
    dx = np.zeros_like(X); dy = np.zeros_like(Y)
    # thân: bob + nghiêng quanh hông + thở
    ang = math.radians(st['tilt']) * math.sin(w2 + .4)
    rx, ry = X - rig.hip[0], Y - rig.hip[1]
    dx += (math.cos(ang) - 1) * rx - math.sin(ang) * ry; dy += math.sin(ang) * rx + (math.cos(ang) - 1) * ry
    dy += st['bob'] * math.sin(w2)
    dx += st['breathe'] * rx * math.sin(w2 + 1.0); dy += st['breathe'] * ry * math.sin(w2 + 1.0)
    # đuôi: sóng lan ra ngoài từ hông
    amp = st['tail'] * rig.w_tail
    if st.get('flick'):      # cú quất đuôi: nhanh lên rồi chậm về
        env = max(0.0, math.sin(w2 - .5)) ** 3 * 1.7 + .35
    else: env = 1.0
    wave = np.sin(w2 * (2 if st['wave'] < 90 else 1) - rig.r / st['wave'])
    dx += amp * env * wave * rig.perp[..., 0]; dy += amp * env * wave * rig.perp[..., 1]
    # tóc
    hh = st['hair'] * rig.w_hair
    dx += hh * np.sin(w2 - X / 70) * .9; dy += hh * np.sin(w2 * 1.0 + X / 55 + 1.2) * 1.3 - hh * .6
    # bàn tay phải
    dy += st['hand'] * rig.w_hand * np.sin(w2 + 2.0); dx += st['hand'] * rig.w_hand * .5 * np.sin(w2 + .6)
    # đinh ba: xoay quanh bàn tay trái (130, 350), thay chuyển động đuôi ở vùng cán
    a2 = math.radians(st['tri']) * math.sin(w2 + 1.6)
    tx, ty = X - 130, Y - 350
    tdx = (math.cos(a2) - 1) * tx - math.sin(a2) * ty + 0; tdy = math.sin(a2) * tx + (math.cos(a2) - 1) * ty
    # đinh ba theo thân (bob/nghiêng) thay vì sóng đuôi
    base_dx = (math.cos(ang) - 1) * rx - math.sin(ang) * ry; base_dy = math.sin(ang) * rx + (math.cos(ang) - 1) * ry + st['bob'] * math.sin(w2)
    w = rig.w_tri
    dx = dx * (1 - w) + (base_dx + tdx) * w; dy = dy * (1 - w) + (base_dy + tdy) * w
    out = remap(src, (X - dx) * s + rig.pad, (Y - dy) * s + rig.pad)
    if st['glow'] > 0:       # nhịp sáng đinh ba / mắt
        pulse = (math.sin(w2 * 2) * .5 + .5) * st['glow']
        g = rig.mask_head[..., None] * pulse
        out[..., 1:2] = np.minimum(out[..., 1:2] * (1 + g * .8) + g * .12 * out[..., 3:4], out[..., 3:4])
    return out

def to_rgba(a):
    al = np.clip(a[..., 3:4], 0, 1); rgb = np.where(al > 1e-4, a[..., :3] / np.maximum(al, 1e-4), 0)
    return Image.fromarray((np.dstack([np.clip(rgb, 0, 1), al]) * 255).astype(np.uint8), 'RGBA')

def render_style(name, scale, frames=16, margin=40):
    src = load(scale); h, w = src.shape[:2]
    pad = int(margin * scale)
    srcp = np.pad(src, ((pad, pad), (pad, pad), (0, 0)))
    rig = Rig(h + 2 * pad, w + 2 * pad, scale, pad)
    return [to_rgba(frame(srcp, rig, STYLES[name], i / frames)) for i in range(frames)]

if __name__ == '__main__':
    out = sys.argv[1]; scale = float(sys.argv[2]) if len(sys.argv) > 2 else .5
    os.makedirs(out, exist_ok=True)
    for name in STYLES:
        fr = render_style(name, scale)
        bg = (0, 47, 65)
        gif = []
        for f in fr:
            b = Image.new('RGBA', f.size, bg + (255,)); b.alpha_composite(f); gif.append(b.convert('P', palette=Image.ADAPTIVE, colors=200))
        gif[0].save(os.path.join(out, f'queen_{name}.gif'), save_all=True, append_images=gif[1:], duration=80, loop=0, disposal=1)
        fr[0].save(os.path.join(out, f'queen_{name}_f0.png')); print(name, len(fr), fr[0].size)
