"""Hoạt ảnh Nữ vương bản 2: đuôi uốn theo xương sống (quẫy trái-phải, sóng lan dọc đuôi), tóc đung đưa theo từng lọn,
tay/đinh ba xoay quanh khớp. Không còn lắc cả bức ảnh.
python anim2.py <thư mục ra> [scale]"""
import sys, os, math
import numpy as np
from PIL import Image
from anim import load, remap, to_rgba, smooth

def catmull(points, n=10):
    p = [points[0]] + list(points) + [points[-1]]; out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = (np.array(q, float) for q in (p[i - 1], p[i], p[i + 1], p[i + 2]))
        for k in range(n):
            t = k / n; out.append(.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(np.array(points[-1], float)); return np.array(out)

# xương sống đuôi trong ảnh gốc 834x937 (từ hông xuống đáy rồi cuộn lên mép phải) và nhánh vây trái
MAIN = catmull([(332, 440), (350, 540), (392, 650), (448, 750), (520, 820), (610, 850), (700, 820), (765, 740), (800, 630), (805, 500), (780, 380), (745, 330)], 8)
LEFT = catmull([(470, 835), (390, 850), (300, 840), (210, 800), (130, 745), (60, 690)], 8)

class Rig2:
    def __init__(self, h, w, scale, pad):
        self.h, self.w, self.s, self.pad = h, w, scale, pad
        Y, X = np.mgrid[0:h, 0:w].astype(np.float32); self.X, self.Y = (X - pad) / scale, (Y - pad) / scale
        P = np.concatenate([MAIN, LEFT]); owner = np.concatenate([np.zeros(len(MAIN), int), np.ones(len(LEFT), int)])
        self.P, self.owner = P, owner
        # chỉ số điểm sống gần nhất + khoảng cách (tính một lần)
        def nearest(lo, hi):
            best = np.full((h, w), 1e9, np.float32); idx = np.zeros((h, w), np.int32)
            for i in range(lo, hi):
                px, py = P[i]; d = (self.X - px) ** 2 + (self.Y - py) ** 2; m = d < best; best[m] = d[m]; idx[m] = i
            return idx, np.sqrt(best)
        self.idxM, self.distM = nearest(0, len(MAIN)); self.idxL, self.distL = nearest(len(MAIN), len(P))
        self.dist = np.minimum(self.distM, self.distL)
        self.wL = smooth((self.distM - self.distL) / 90 + .5)      # trộn mượt giữa thân chính và nhánh vây trái
        py_ = self.Y
        near = smooth(1 - (self.dist - 150) / 120)
        self.w_tail = near * smooth((py_ - 400) / 150)
        # đinh ba (cán + đầu) bám thân, không bị đuôi kéo
        P0, P1 = np.array([55., 120.]), np.array([345., 705.]); d_ = P1 - P0
        t = np.clip(((self.X - P0[0]) * d_[0] + (self.Y - P0[1]) * d_[1]) / (d_ @ d_), 0, 1)
        dd = np.hypot(self.X - (P0[0] + t * d_[0]), self.Y - (P0[1] + t * d_[1]))
        self.w_tri = smooth(1 - (dd - 22) / 40) * (self.Y < 720) * smooth((420 - self.X) / 60)
        vines = smooth((210 - self.X) / 60) * smooth((650 - self.Y) / 70)       # dây leo xanh quanh đinh ba đi theo đinh ba
        self.w_tri = np.maximum(self.w_tri, vines)
        # tóc
        self.root = np.array([300., 140.]); hr = np.hypot(self.X - self.root[0], (self.Y - self.root[1]) * .8)
        self.hs = np.clip((hr - 30) / 300, 0, 1)
        self.w_hair = smooth((self.X - 262) / 90) * smooth((335 - self.Y) / 80) * (self.X > 262)
        # tay phải: xoay quanh khuỷu
        self.w_arm = smooth((self.X - 425) / 50) * smooth(1 - np.hypot(self.X - 520, self.Y - 345) / 150)
        self.head_glow = smooth(1 - np.hypot(self.X - 75, self.Y - 140) / 130)

def deform_chain(chain, theta):
    """chain: (n,2) điểm nghỉ; theta: (n,) góc xoay tuyệt đối mỗi đoạn. Trả về điểm sau uốn (độ dài đoạn giữ nguyên)"""
    out = np.zeros_like(chain); out[0] = chain[0]
    for i in range(len(chain) - 1):
        v = chain[i + 1] - chain[i]; c, s = math.cos(theta[i]), math.sin(theta[i])
        out[i + 1] = out[i] + np.array([c * v[0] - s * v[1], s * v[0] + c * v[1]])
    return out

STY = {
    'A_lac_nhe':      dict(tail=22, k_tail=1.1, tail_cycles=1, hair=60, hair_cycles=1, arm=7, tri=2.4, counter=7, flick=False, glow=.25),
    'B_quay_manh':    dict(tail=38, k_tail=1.4, tail_cycles=1, hair=85, hair_cycles=1, arm=11, tri=3.6, counter=12, flick=False, glow=.2),
    'C_quat_de_doa':  dict(tail=34, k_tail=0.9, tail_cycles=1, hair=75, hair_cycles=1, arm=12, tri=1.8, counter=9, flick=True, glow=.6),
}

def frame(src, rig, st, ph):
    w2 = 2 * math.pi * ph; X, Y, s = rig.X, rig.Y, rig.s
    # ---- đuôi: góc xoay mỗi đoạn dọc xương sống
    def thetas(n, extra=0.0):
        u = np.linspace(0, 1, n)
        env = (u ** 1.2)
        carrier = np.sin(w2 * st['tail_cycles'] - st['k_tail'] * u * 2.4 + extra)
        if st['flick']: carrier = carrier * (.5 + .75 * max(0.0, math.sin(w2 - .6)) ** 2) + .2 * np.sin(w2 * 2 - u * 3)
        return np.radians(st['tail']) * (.08 + .92 * env) * carrier * (1 - .35 * u)
    thM = thetas(len(MAIN)); Pm = deform_chain(MAIN, thM)
    j = 0   # nhánh vây trái bắt đầu tại điểm cuối ~ đáy thân: dùng đoạn của MAIN gần (470,835)
    j = int(np.argmin(np.hypot(*(MAIN - np.array([470, 835])).T)))
    thL = thetas(len(LEFT), 1.2) * 1.3 + thM[j]
    Pl = deform_chain(LEFT, thL) + (Pm[j] - LEFT[0])
    Pd = np.concatenate([Pm, Pl]); th = np.concatenate([thM, thL])
    def tail_disp(i):
        rest = rig.P[i]; qx, qy = X - rest[..., 0], Y - rest[..., 1]; c, sn = np.cos(th[i]), np.sin(th[i])
        return Pd[i][..., 0] + c * qx - sn * qy - X, Pd[i][..., 1] + sn * qx + c * qy - Y
    mx_, my_ = tail_disp(rig.idxM); lx_, ly_ = tail_disp(rig.idxL)
    dx = (mx_ * (1 - rig.wL) + lx_ * rig.wL) * rig.w_tail; dy = (my_ * (1 - rig.wL) + ly_ * rig.wL) * rig.w_tail
    # ---- thân đối trọng với đuôi + thở
    side = st['counter'] * math.sin(w2 * st['tail_cycles'] + math.pi - .6)
    bx = side * smooth((Y - 120) / 200) * (1 - smooth((Y - 470) / 80)) * .8; by = 2.5 * math.sin(w2 * st['tail_cycles'] * 2 + .5)
    dx = dx + bx * (1 - rig.w_tail); dy = dy + by * (1 - rig.w_tail)
    # ---- tóc: sóng lan từ chân tóc ra ngọn, mỗi lọn lệch pha theo vị trí
    hs = rig.hs; hp = 2.6 * hs * st['hair_cycles']
    local = X * .017 + Y * .031
    hdy = st['hair'] * hs ** 1.3 * (np.sin(w2 * st['hair_cycles'] - hp * 2.4 + local) * .75 + .35 * np.sin(w2 * 2 * st['hair_cycles'] - hp * 3.6 + local * 1.7))
    hdx = st['hair'] * .55 * hs ** 1.3 * (np.cos(w2 * st['hair_cycles'] - hp * 2.4 + local + .6) * .7 + .3)
    # tóc bay ngược chiều đuôi để thật hơn
    dx = dx * (1 - rig.w_hair) + (dx + hdx) * rig.w_hair; dy = dy * (1 - rig.w_hair) + (dy + hdy) * rig.w_hair
    # ---- tay phải: xoay quanh khuỷu (430, 300), bàn tay dang ra khép lại
    a = math.radians(st['arm']) * math.sin(w2 * 1.0 + 1.3)
    ex, ey = X - 430, Y - 300
    adx = (math.cos(a) - 1) * ex - math.sin(a) * ey; ady = math.sin(a) * ex + (math.cos(a) - 1) * ey
    dx = dx + adx * rig.w_arm; dy = dy + ady * rig.w_arm
    # ---- đinh ba xoay quanh bàn tay trái (130, 350), đi theo thân
    a2 = math.radians(st['tri']) * math.sin(w2 + 1.6); tx, ty = X - 130, Y - 350
    tdx = (math.cos(a2) - 1) * tx - math.sin(a2) * ty + bx * .6; tdy = math.sin(a2) * tx + (math.cos(a2) - 1) * ty + by
    w = rig.w_tri; dx = dx * (1 - w) + tdx * w; dy = dy * (1 - w) + tdy * w
    out = remap(src, (X - dx) * s + rig.pad, (Y - dy) * s + rig.pad)
    if st['glow'] > 0:
        pulse = (math.sin(w2 * 2 + .4) * .5 + .5) * st['glow']; g = rig.head_glow[..., None] * pulse
        out[..., 1:2] = np.minimum(out[..., 1:2] * (1 + g * .9) + g * .14 * out[..., 3:4], out[..., 3:4])
    return out

def render(name, scale, frames=24, margin=60):
    src = load(scale); h, w = src.shape[:2]; pad = int(margin * scale)
    srcp = np.pad(src, ((pad, pad), (pad, pad), (0, 0))); rig = Rig2(h + 2 * pad, w + 2 * pad, scale, pad)
    return [to_rgba(frame(srcp, rig, STY[name], i / frames)) for i in range(frames)]

if __name__ == '__main__':
    out = sys.argv[1]; scale = float(sys.argv[2]) if len(sys.argv) > 2 else .5
    os.makedirs(out, exist_ok=True)
    for name in STY:
        fr = render(name, scale); gif = []
        for f in fr:
            b = Image.new('RGBA', f.size, (0, 47, 65, 255)); b.alpha_composite(f); gif.append(b.convert('P', palette=Image.ADAPTIVE, colors=220))
        gif[0].save(os.path.join(out, f'queen2_{name}.gif'), save_all=True, append_images=gif[1:], duration=60, loop=0, disposal=1)
        # tấm khung kiểm tra
        sheet = Image.new('RGB', (fr[0].width * 4, fr[0].height), (0, 47, 65))
        for k, i in enumerate((0, 6, 12, 18)):
            b = Image.new('RGBA', fr[0].size, (0, 47, 65, 255)); b.alpha_composite(fr[i]); sheet.paste(b.convert('RGB'), (k * fr[0].width, 0))
        sheet.save(os.path.join(out, f'queen2_{name}_sheet.png')); print(name, len(fr))
