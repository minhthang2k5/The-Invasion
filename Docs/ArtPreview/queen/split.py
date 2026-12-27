"""Tách Nữ vương (src/queen_p1.png) thành các bộ phận rời có chồng lấn để làm hoạt ảnh xương.
python split.py <thư mục ra>   ->  parts/*.png + rig.json (vị trí, khớp, cha, thứ tự vẽ)"""
import sys, os, json, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from anim2 import catmull, MAIN

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'src', 'queen_p1.png')
im = Image.open(SRC).convert('RGBA'); W, H = im.size
rgba = np.asarray(im).astype(np.float32)
alpha = rgba[..., 3] / 255
opaque = alpha > .02
YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)

def poly_mask(points):
    m = Image.new('L', (W, H), 0); ImageDraw.Draw(m).polygon(points, fill=255); return np.asarray(m) > 0

# ---------------------------------------------------------------- vùng thân trên (toạ độ ảnh gốc 834x937)
HEAD = [(200, 120), (215, 90), (250, 66), (300, 58), (338, 80), (348, 120), (338, 165), (322, 205), (300, 220), (268, 222), (252, 196), (212, 170)]
TORSO = [(165, 215), (185, 190), (240, 215), (300, 218), (345, 202), (398, 168), (408, 240), (385, 300), (352, 332), (392, 446), (190, 446), (182, 380), (196, 300), (162, 262)]
ARM_L = [(160, 232), (218, 236), (214, 292), (206, 330), (162, 362), (108, 376), (98, 336), (130, 320), (160, 300), (148, 266)]
ARM_RU = [(348, 222), (412, 222), (452, 270), (474, 312), (432, 338), (396, 300), (358, 268)]
ARM_RF = [(428, 298), (486, 298), (566, 336), (574, 404), (520, 414), (458, 374), (422, 338)]
HAIR_POLY = [(318, 70), (420, 46), (520, 56), (580, 100), (580, 335), (520, 338), (430, 302), (380, 252), (340, 205), (326, 150)]
POLE_A, POLE_B = np.array([75., 230.]), np.array([265., 660.])

m_head = poly_mask(HEAD); m_torso = poly_mask(TORSO); m_arml = poly_mask(ARM_L); m_arm_ru = poly_mask(ARM_RU); m_arm_rf = poly_mask(ARM_RF); m_hair_poly = poly_mask(HAIR_POLY)
d_ = POLE_B - POLE_A; t = np.clip(((XX - POLE_A[0]) * d_[0] + (YY - POLE_A[1]) * d_[1]) / (d_ @ d_), 0, 1)
pole_d = np.hypot(XX - (POLE_A[0] + t * d_[0]), YY - (POLE_A[1] + t * d_[1]))
r, g, b = rgba[..., 0], rgba[..., 1], rgba[..., 2]
vine = (g > r + 12) & (g > 90) & (XX < 215) & (YY < 600) & (YY > 200)
trident_zone = ((pole_d < 21) & (YY > 200) & (YY < 700) & ((.3 * r + .59 * g + .11 * b < 125) | (YY < 520))) | ((XX < 192) & (YY < 262)) | vine

# ---------------------------------------------------------------- đuôi: chỉ số dọc xương sống
LEFT = catmull([(470, 835), (390, 850), (300, 840), (210, 800), (130, 745), (60, 690)], 8)
def nearest(chain):
    best = np.full((H, W), 1e9, np.float32); idx = np.zeros((H, W), np.int32)
    for i, (px, py) in enumerate(chain):
        d = (XX - px) ** 2 + (YY - py) ** 2; m = d < best; best[m] = d[m]; idx[m] = i
    return idx, np.sqrt(best)
idxM, distM = nearest(MAIN); idxL, distL = nearest(LEFT)
ctrl_of = idxM / 8.0              # chỉ số điểm điều khiển (0..11)
TAIL_SEG = [(0, 2), (2, 4), (4, 6), (6, 11.01)]
is_fan = (distL + 12 < distM) & (XX < 520)
# tóc: dẫn hướng
HAIRG = catmull([(332, 135), (410, 150), (480, 195), (535, 255), (585, 320)], 8)
idxH, distH = nearest(HAIRG); hctrl = idxH / 8.0
HAIR_SEG = [(0, 1), (1, 2), (2, 3), (3, 4.01)]

# ---------------------------------------------------------------- phân vùng theo ưu tiên
label = np.full((H, W), -1, np.int32); names = []
def claim(name, mask):
    names.append(name); k = len(names) - 1
    sel = mask & opaque & (label < 0); label[sel] = k; return k
claim('head', m_head); claim('arm_l', m_arml); claim('arm_r_fore', m_arm_rf); claim('arm_r_upper', m_arm_ru); claim('torso', m_torso)
claim('trident', trident_zone)
upper = (YY < 448) & ~((XX > 578) & (YY > 290))      # đỉnh vây cuộn bên phải thuộc đuôi, không thuộc tóc
mx_ = np.maximum(np.maximum(r, g), b); mn_ = np.minimum(np.minimum(r, g), b); sat_ = (mx_ - mn_) / np.maximum(mx_, 1); lum_ = .3 * r + .59 * g + .11 * b
hairlike = (b >= r) & (b >= g - 4) & (r < g + 28)                                  # tóc bạc-tím: xanh dương trội, không đỏ/ngà/lục
hair_mask = (m_hair_poly | (upper & (XX > 330) & (YY < 340))) & upper & hairlike
claim('hair_dropped', hair_mask)      # tóc cũ bị bỏ: tóc mới vẽ lại bằng nét (hair_draw.py)
tails = []
for i, (lo, hi) in enumerate(TAIL_SEG): tails.append(claim(f'tail_{i + 1}', (~upper) & (~is_fan) & (ctrl_of >= lo) & (ctrl_of < hi)))
fan = claim('fan', (~upper) & is_fan)
# phần còn lại: bọt nước/giọt nhỏ -> gán cho bộ phận gần nhất theo vùng
rest = opaque & (label < 0)
claim('leftover_up', rest & upper & (XX >= 330))     # tóc: gộp vào hair_4
claim('leftover_lo', rest & upper & (XX < 330))      # thân trên
for nm, tgt in (('leftover_up', 'torso'), ('leftover_lo', 'torso')):
    label[label == names.index(nm)] = names.index(tgt)
rest = opaque & (label < 0)
claim('leftover_tail', rest)
label[label == names.index('leftover_tail')] = names.index('tail_4')

# ---------------------------------------------------------------- lấp phần bị che (inpaint bằng màu lan từ các pixel của chính bộ phận)
def box_blur(a, r):
    """làm mờ hộp tách trục bằng tổng tích luỹ (float32)"""
    k = 2 * r + 1
    for ax in (0, 1):
        p = np.pad(a, [(r, r) if i == ax else (0, 0) for i in range(a.ndim)], mode='edge')
        c = np.cumsum(p, axis=ax, dtype=np.float64)
        z = np.zeros_like(np.take(c, [0], axis=ax)); c = np.concatenate([z, c], axis=ax)
        a = ((np.take(c, range(k, c.shape[ax]), axis=ax) - np.take(c, range(0, c.shape[ax] - k), axis=ax)) / k).astype(np.float32)
    return a

def diffuse_fill(color, valid, target, iters=36):
    """lan màu từ pixel hợp lệ ra vùng target (làm mờ có trọng số)"""
    col = color.copy() * valid[..., None]; w = valid.astype(np.float32); filled = valid.copy()
    for _ in range(iters):
        cb = box_blur(col, 1); wb = box_blur(w, 1)
        new = target & ~filled & (wb > .05)
        col[new] = cb[new] / wb[new][..., None]; w[new] = 1; filled |= new
        if not (target & ~filled).any(): break
    sm = box_blur(col, 4); ext = filled & ~valid; col = np.where(ext[..., None], sm, col)     # làm mịn phần vừa lấp
    return col, filled

def dilate(mask, n):
    out = Image.fromarray((mask * 255).astype(np.uint8)); out = out.filter(ImageFilter.MaxFilter(2 * n + 1)); return np.asarray(out) > 0

ORDER = {'hair_1': 3, 'hair_2': 2, 'hair_3': 1, 'hair_4': 0, 'fan': 99, 'tail_4': 100, 'tail_3': 101, 'tail_2': 102, 'tail_1': 103,
         'trident': 200, 'torso': 210, 'arm_r_upper': 220, 'arm_r_fore': 221, 'arm_l': 230, 'head': 240}
def extract_layer(k, extend_px=0, real_extra=None, ramp=None, real_always=None, bright=0):
    own = (label == k)
    ext_mask = own.copy()
    layer = np.zeros((H, W, 4), np.float32)
    layer[own] = rgba[own]
    if ramp is not None: layer[own, 3] *= ramp[own]                 # đầu khớp mờ dần để chuyển tiếp mượt
    if real_always is not None:
        ra = real_always & opaque & ~own; layer[ra] = rgba[ra]; ext_mask |= ra     # pixel thật của bộ phận con chồng dưới khớp
    if extend_px:
        front = np.zeros(len(names), bool)
        for i, n in enumerate(names):
            if n in ORDER and ORDER[n] > ORDER[names[k]]: front[i] = True
        hole = dilate(own, extend_px) & (label >= 0) & front[np.maximum(label, 0)]     # chỉ vùng bị bộ phận ĐỨNG TRƯỚC che
        if real_extra is not None:
            real = hole & real_extra & opaque; layer[real] = rgba[real]; ext_mask |= real; hole &= ~real
        col, filled = diffuse_fill(rgba[..., :3], ext_mask & (alpha > .9) & (lum_ > bright), hole)      # bright: bỏ pixel tối khi lấp (tránh vệt đen)
        add = hole & filled
        layer[add, :3] = col[add]; layer[add, 3] = 255; ext_mask |= add
    return layer, ext_mask


def smooth01(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def dpiv(p): return np.hypot(XX - p[0], YY - p[1])
def zone_ramp_chain(ctrl, hi, m, mask): return np.where(mask & (ctrl >= hi - m) & (ctrl < hi), smooth01((hi - ctrl) / m), 1.0).astype(np.float32)
def root_ramp(pv, r): return smooth01(dpiv(pv) / r).astype(np.float32)
def owned(n): return label == names.index(n)

# ---------------------------------------------------------------- nguồn texture đuôi cho dải lưới (tail_draw.py): bỏ cán đinh ba (lấp bằng màu lân cận)
def tail_sources():
    lab_tail = [names.index(n) for n in ('tail_1', 'tail_2', 'tail_3', 'tail_4', 'fan')]
    is_tail = np.isin(label, lab_tail)
    band = (label == names.index('torso')) & (YY >= 396) & (YY < 448)
    pole_zone = (label == names.index('trident')) & (YY >= 432) & (pole_d < 30)
    valid = (is_tail | band) & (alpha > .9)
    target = pole_zone
    col, filled = diffuse_fill(rgba[..., :3], valid, target, iters=70)
    src = np.zeros((H, W, 4), np.float32); mem = is_tail | band
    src[mem] = rgba[mem]
    add_ = target & filled & ~mem; src[add_, :3] = col[add_]; src[add_, 3] = 255
    have = (mem | add_)
    m_fan = have & (~upper) & is_fan & (YY >= 440); m1 = have & ~m_fan & (ctrl_of < 4.65); m2 = have & ~m_fan & (ctrl_of >= 3.9)
    ramp1 = np.clip((4.65 - ctrl_of) / .65, 0, 1)
    outs = {}
    allsrc = src.copy(); allsrc[~have] = 0
    Image.fromarray(allsrc.astype(np.uint8), 'RGBA').save(os.path.join(os.path.dirname(SRC), 'tail_all.png'))
    for nm, m, rp in (('tail_r1', m1, ramp1), ('tail_r2', m2, np.ones_like(ramp1)), ('tail_fan', m_fan, np.ones_like(ramp1))):
        o = src.copy(); o[~m] = 0; o[..., 3] *= rp
        Image.fromarray(o.astype(np.uint8), 'RGBA').save(os.path.join(os.path.dirname(SRC), nm + '.png')); outs[nm] = o
tail_sources()
# bộ phận: (tên, pivot, cha, extend_px)
UPPER_EXT = {'head': 18, 'arm_l': 12, 'arm_r_fore': 12, 'arm_r_upper': 12, 'torso': 22, 'trident': 14}
os.makedirs(sys.argv[1] if len(sys.argv) > 1 else 'parts', exist_ok=True)
OUT = sys.argv[1] if len(sys.argv) > 1 else 'parts'
rig = {'size': [W, H], 'parts': {}}

def save(name, layer, order, pivot, parent):
    if name.startswith('tail_') or name == 'fan': return      # đuôi dùng dải lưới (tail_draw.py), không còn bộ phận cứng
    a = layer[..., 3] > 1
    ys, xs = np.where(a)
    if len(xs) == 0: return
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    Image.fromarray(layer[y0:y1, x0:x1].astype(np.uint8), 'RGBA').save(os.path.join(OUT, name + '.png'))
    rig['parts'][name] = dict(x=int(x0), y=int(y0), w=int(x1 - x0), h=int(y1 - y0), order=order, pivot=pivot, parent=parent)

order = 0
def kidx(n): return names.index(n)
ctrl = lambda i: [float(MAIN[int(i * 8)][0]), float(MAIN[int(i * 8)][1])]
# ---- đuôi từ ngọn về hông (vẽ sau cùng bộ phận gần hông)
extra_lo = {}
for i in reversed(range(4)):
    lo = TAIL_SEG[i][0]; k = kidx(f'tail_{i + 1}')
    margin = ((~upper) & (~is_fan) & (ctrl_of >= lo - 1.0) & (ctrl_of < lo)) if i > 0 else None
    ramp = zone_ramp_chain(ctrl_of, TAIL_SEG[i][1], .5, (~upper) & (~is_fan)) if i < 3 else None
    always = (owned('torso') & (YY >= 408) & (YY < 448)) if i == 0 else None         # dải thắt lưng chồng dưới thân trên
    layer, _ = extract_layer(k, 12 if i else 0, margin, ramp, always)
    save(f'tail_{i + 1}', layer, ORDER[f'tail_{i + 1}'], ctrl(lo), f'tail_{i}' if i else 'torso')
layer, _ = extract_layer(kidx('fan'), 14, (~upper) & is_fan | ((~upper) & (distL < 40)))
save('fan', layer, ORDER['fan'], [470., 835.], 'tail_2')
# ---- thân trên
ROOTS = {'arm_r_upper': ([372., 238.], 34), 'arm_r_fore': ([440., 305.], 28), 'arm_l': ([190., 245.], 34), 'head': ([285., 205.], 30)}
for nm, pv, par, o in (('trident', [130., 350.], 'arm_l', 200), ('torso', [330., 440.], None, 210), ('arm_r_upper', [372., 238.], 'torso', 220),
                       ('arm_r_fore', [440., 305.], 'arm_r_upper', 221), ('arm_l', [190., 245.], 'torso', 230), ('head', [285., 205.], 'torso', 240)):
    ramp = None; always = None
    if nm in ROOTS: ramp = root_ramp(*ROOTS[nm])
    if nm == 'head': ramp = ramp * np.where(hairlike & (XX > 318), smooth01((350 - XX) / 34), 1.0).astype(np.float32)   # mép tóc trên đầu mờ dần vào tóc mới
    if nm == 'torso':
        ramp = np.where(YY >= 416, smooth01((448 - YY) / 32), 1.0).astype(np.float32)
        always = np.zeros((H, W), bool)
        for child in ('arm_r_upper', 'arm_l', 'head'): always |= owned(child) & (dpiv(ROOTS[child][0]) < ROOTS[child][1])
    if nm == 'arm_r_upper': always = owned('arm_r_fore') & (dpiv(ROOTS['arm_r_fore'][0]) < ROOTS['arm_r_fore'][1])
    layer, _ = extract_layer(kidx(nm), UPPER_EXT[nm], None, ramp, always)
    save(nm, layer, o, pv, par)
json.dump(rig, open(os.path.join(OUT, 'rig.json'), 'w'), indent=1)
print(len(rig['parts']), 'parts:', ', '.join(rig['parts']))
