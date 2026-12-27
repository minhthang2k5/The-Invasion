"""Ghép các bộ phận (parts/rig.json) thành Nữ vương và làm hoạt ảnh xương: mỗi bộ phận xoay quanh khớp, kế thừa góc từ cha.
python rig_anim.py <thư mục parts> <thư mục ra> [scale]"""
import sys, os, json, math
import numpy as np
from PIL import Image

def mat(a=0.0, tx=0.0, ty=0.0, px=0.0, py=0.0):
    """xoay a (rad) quanh (px,py) rồi tịnh tiến (tx,ty)"""
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, -s, px - c * px + s * py + tx], [s, c, py - s * px - c * py + ty], [0, 0, 1]])

class Queen:
    def __init__(self, parts_dir, scale=1.0, margin=170):
        self.rig = json.load(open(os.path.join(parts_dir, 'rig.json'))); self.scale = scale; self.margin = margin
        W, H = self.rig['size']; self.W, self.H = int(W * scale) + 2 * margin + 420, int(H * scale) + 2 * margin + 120
        self.img = {n: Image.open(os.path.join(parts_dir, n + '.png')).convert('RGBA') for n in self.rig['parts']}
        self.order = sorted(self.rig['parts'], key=lambda n: self.rig['parts'][n]['order'])

    def render(self, ang, shift=None, hair=None, tail=None):
        """ang: {tên bộ phận: góc xoay (rad) quanh khớp của nó}; shift: {tên: (dx,dy)} dịch gốc"""
        shift = shift or {}; world = {}
        def world_of(n):
            if n in world: return world[n]
            p = self.rig['parts'][n]; par = p['parent']
            base = world_of(par) if par in self.rig['parts'] else np.eye(3)
            sh = shift.get(n, (0, 0))
            world[n] = base @ mat(ang.get(n, 0.0), sh[0], sh[1], p['pivot'][0], p['pivot'][1]); return world[n]
        canvas = Image.new('RGBA', (self.W, self.H), (0, 0, 0, 0)); s, m = self.scale, self.margin
        S = np.array([[s, 0, m], [0, s, m], [0, 0, 1]])
        if hair is not None and 'head' in self.rig['parts']:       # tóc vẽ riêng, bám theo chuyển động đầu, nằm sau mọi bộ phận
            Mh = world_of('head'); xf = lambda p: tuple((Mh @ np.array([p[0], p[1], 1.0]))[:2])
            canvas.alpha_composite(hair['obj'].render((self.W, self.H), S, hair['ph'], hair['A'], hair['droop'], xf, math.atan2(Mh[1, 0], Mh[0, 0])))
        if tail is not None and 'torso' in self.rig['parts']:
            Mt = world_of('torso'); xf = lambda p: tuple((Mt @ np.array([p[0], p[1], 1.0]))[:2])
            canvas.alpha_composite(tail['obj'].frame(tail['ph'], tail['A'], tail['K'], tail['back'], 1, tail.get('flick', False)))
        for n in self.order:
            p = self.rig['parts'][n]; M = S @ world_of(n) @ np.array([[1, 0, p['x']], [0, 1, p['y']], [0, 0, 1]])
            inv = np.linalg.inv(M)
            layer = self.img[n].transform((self.W, self.H), Image.AFFINE, tuple(inv[:2].flatten()), Image.BICUBIC)
            canvas.alpha_composite(layer)
        return canvas

def pose(style, ph, st):
    w = 2 * math.pi * ph; R = math.radians
    sw = lambda extra=0, k=1: math.sin(w * k + extra)
    a = {}
    # đuôi: sóng lan từ hông ra ngọn, mỗi đoạn xoay thêm so với cha
    amp = st['tail']; lag = st['lag']
    for i in range(1, 5):
        a[f'tail_{i}'] = R(amp * (.4 + .4 * i / 4)) * sw(-lag * i * 1.2) * (1.35 if st.get('flick') and i >= 3 and sw(-lag * i * 1.2) > 0 else 1.0)
    a['fan'] = R(amp * .7) * sw(-lag * 3.2 + 1.0)
    # tóc: 4 đoạn lắc lệch pha
    for i in range(1, 5): a[f'hair_{i}'] = R(st['hair'] * .27) * sw(-1.1 * i + .4, st.get('hk', 1))
    # thân/ tay / đầu / đinh ba
    a['torso'] = R(st['body']) * sw(math.pi - .6)
    a['head'] = R(st['head']) * sw(math.pi + .4 - 1.1)
    a['arm_r_upper'] = R(st['arm'] * .6) * sw(1.0); a['arm_r_fore'] = R(st['arm']) * sw(1.9)
    a['arm_l'] = R(st['arm'] * .3) * sw(.2); a['trident'] = R(st['tri']) * sw(1.4)
    shift = {'torso': (st['sway'] * sw(math.pi - .6 + .3), st['bob'] * sw(.5, 2))}
    return a, shift, dict(ph=ph, A=st['hairA'], droop=st['droop']), dict(ph=ph, A=st['tailA'], K=st['tailK'], back=st['back'], flick=st.get('flick', False))

STY = {
    'A_lac_nhe':     dict(tailA=.10, tailK=1.5, back=.30, hairA=.26, droop=.12, tail=8, lag=.5, hair=13, body=1.4, head=2.2, arm=7, tri=2.4, sway=6, bob=3, flick=False),
    'B_quay_manh':   dict(tailA=.17, tailK=1.7, back=.34, hairA=.40, droop=.20, tail=12, lag=.6, hair=19, body=2.2, head=3.0, arm=11, tri=3.4, sway=11, bob=5, flick=False),
    'C_quat_de_doa': dict(tailA=.15, tailK=1.2, back=.32, hairA=.34, droop=.16, tail=11, lag=.5, hair=16, body=1.8, head=2.6, arm=10, tri=2.0, sway=9, bob=4, flick=True),
}

if __name__ == '__main__':
    parts_dir, out = sys.argv[1], sys.argv[2]; scale = float(sys.argv[3]) if len(sys.argv) > 3 else .6
    os.makedirs(out, exist_ok=True); q = Queen(parts_dir, scale)
    from hair_draw import Hair
    _src = np.asarray(Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'src', 'queen_p1.png')).convert('RGBA')).astype(np.float32) / 255
    from tail_warp import TailWarp
    TAIL = TailWarp(scale, (q.H, q.W), q.margin); HAIR = Hair(_src); rest = q.render({}, None, dict(obj=HAIR, ph=0.0, A=.2, droop=.1), dict(obj=TAIL, ph=0.0, A=.1, K=1.5, back=.55)); bg = Image.new('RGBA', rest.size, (0, 47, 65, 255)); bg.alpha_composite(rest); bg.convert('RGB').save(os.path.join(out, 'rest.png'))
    for name, st in STY.items():
        fr = []; raw = []
        for i in range(24):
            a_, sh_, hp_, tp_ = pose(name, i / 24, st); hp_['obj'] = HAIR; tp_['obj'] = TAIL; f = q.render(a_, sh_, hp_, tp_); raw.append(f); b = Image.new('RGBA', f.size, (0, 47, 65, 255)); b.alpha_composite(f); fr.append(b)
        bb = None
        for f in raw:
            b = f.getchannel('A').point(lambda v: 255 if v > 90 else 0).getbbox()
            bb = b if bb is None else (min(bb[0], b[0]), min(bb[1], b[1]), max(bb[2], b[2]), max(bb[3], b[3]))
        bb = (max(0, bb[0] - 12), max(0, bb[1] - 12), bb[2] + 12, bb[3] + 12); fr = [f.crop(bb) for f in fr]
        gif = [f.convert('P', palette=Image.ADAPTIVE, colors=220) for f in fr]
        gif[0].save(os.path.join(out, f'rig_{name}.gif'), save_all=True, append_images=gif[1:], duration=60, loop=0, disposal=1)
        sheet = Image.new('RGB', (fr[0].width * 4, fr[0].height))
        for k, i in enumerate((0, 6, 12, 18)): sheet.paste(fr[i].convert('RGB'), (k * fr[0].width, 0))
        sheet.save(os.path.join(out, f'rig_{name}_sheet.png')); print(name)
