"""Tóc Nữ vương dùng lại chính nét vẽ trong ảnh gốc: mỗi búi là một dải lưới (ribbon) lấy texture từ vùng tóc gốc dọc theo đường chảy,
rồi uốn theo sóng riêng từng búi khi hoạt ảnh. Chân tóc bám đầu, các dải chồng mép mờ nên không có đường cắt."""
import math
import numpy as np
from PIL import Image

# đường chảy của từng búi trong ảnh gốc 834x937: (điểm điều khiển, bề rộng)
STREAMS = [
    ([(322, 108), (335, 85), (355, 66), (380, 55), (405, 62), (426, 82), (432, 108)], 50),
    ([(322, 120), (360, 108), (400, 112), (440, 125), (478, 120), (505, 100), (530, 88), (555, 98)], 56),
    ([(322, 135), (365, 132), (410, 145), (455, 155), (500, 145), (540, 140), (568, 150), (578, 172)], 62),
    ([(322, 150), (370, 160), (420, 178), (470, 185), (520, 178), (560, 185)], 62),
    ([(330, 168), (380, 190), (430, 207), (480, 215), (530, 222), (575, 243)], 64),
    ([(345, 190), (395, 218), (445, 238), (495, 250), (540, 262), (570, 290), (560, 315)], 62),
    ([(380, 215), (430, 240), (470, 258), (505, 275), (535, 300), (540, 330)], 52),
]

def catmull(points, n=12):
    p = [points[0]] + list(points) + [points[-1]]; out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = (np.array(q, float) for q in (p[i - 1], p[i], p[i + 1], p[i + 2]))
        for k in range(n):
            t = k / n; out.append(.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(np.array(points[-1], float)); return np.array(out)

def resample(path, step):
    seg = np.hypot(*np.diff(path, axis=0).T); s = np.concatenate([[0], np.cumsum(seg)]); n = max(2, int(s[-1] / step))
    t = np.linspace(0, s[-1], n)
    return np.stack([np.interp(t, s, path[:, 0]), np.interp(t, s, path[:, 1])], 1), s[-1]

def bilinear(tex, x, y):
    h, w = tex.shape[:2]; x = np.clip(x, 0, w - 1.001); y = np.clip(y, 0, h - 1.001)
    x0 = x.astype(int); y0 = y.astype(int); fx = (x - x0)[..., None]; fy = (y - y0)[..., None]
    return tex[y0, x0] * (1 - fx) * (1 - fy) + tex[y0, x0 + 1] * fx * (1 - fy) + tex[y0 + 1, x0] * (1 - fx) * fy + tex[y0 + 1, x0 + 1] * fx * fy

def fill_tri(dst, P, UV, tex):
    """tô tam giác với texture (premult) lên dst (premult), phủ 'over'"""
    x0 = int(max(0, math.floor(min(P[:, 0])))); x1 = int(min(dst.shape[1] - 1, math.ceil(max(P[:, 0]))))
    y0 = int(max(0, math.floor(min(P[:, 1])))); y1 = int(min(dst.shape[0] - 1, math.ceil(max(P[:, 1]))))
    if x1 < x0 or y1 < y0: return
    X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
    (ax, ay), (bx, by), (cx, cy) = P
    den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    if abs(den) < 1e-9: return
    w0 = ((by - cy) * (X - cx) + (cx - bx) * (Y - cy)) / den; w1 = ((cy - ay) * (X - cx) + (ax - cx) * (Y - cy)) / den; w2 = 1 - w0 - w1
    eps = -0.02; m = (w0 >= eps) & (w1 >= eps) & (w2 >= eps)
    if not m.any(): return
    u = w0 * UV[0, 0] + w1 * UV[1, 0] + w2 * UV[2, 0]; v = w0 * UV[0, 1] + w1 * UV[1, 1] + w2 * UV[2, 1]
    col = bilinear(tex, u[m], v[m]); sub = dst[y0:y1 + 1, x0:x1 + 1]
    sub[m] = col + sub[m] * (1 - col[..., 3:4])

class Hair:
    NS, NV = 34, 6
    def __init__(self, rgba):
        """rgba: ảnh gốc float 0..1 thẳng (H,W,4)"""
        pre = rgba.copy(); pre[..., :3] *= pre[..., 3:4]; self.rib = []
        for ctrl, width in STREAMS:
            path, length = resample(catmull(ctrl), 1.0); n = len(path)
            tang = np.gradient(path, axis=0); nrm = np.stack([-tang[:, 1], tang[:, 0]], 1); nrm /= np.maximum(np.linalg.norm(nrm, axis=1, keepdims=True), 1e-6)
            nv = int(width); v = np.linspace(-width / 2, width / 2, nv)
            X = path[:, 0:1] + nrm[:, 0:1] * v[None]; Y = path[:, 1:2] + nrm[:, 1:2] * v[None]
            strip = bilinear(pre, X, Y)                                   # (n, nv, 4) premult
            edge = np.clip(1 - np.abs(v) / (width / 2), 0, 1); feather = np.clip(edge / .35, 0, 1) ** 1.2        # mép dải mờ
            head = np.clip(np.arange(n) / 20.0, 0, 1)[:, None] ** 1.0 * 0 + 1            # (giữ nguyên gốc)
            strip *= feather[None, :, None]
            # góc nghỉ của đường chảy tại các điểm lưới
            idx = np.linspace(0, n - 1, self.NS + 1).astype(int); ang0 = np.arctan2(tang[idx, 1], tang[idx, 0])
            self.rib.append(dict(root=path[0], length=length, width=float(width), strip=strip.astype(np.float32), ang0=ang0, n=n, nv=nv, seed=len(self.rib)))

    def render(self, size, S, ph, A=.3, droop=.1, root_xf=None, head_rot=0.0):
        W, H = size; dst = np.zeros((H, W, 4), np.float32); w = 2 * math.pi * ph
        root_xf = root_xf or (lambda p: (p[0], p[1]))
        for r in self.rib:
            ns, nv = self.NS, self.NV; L = r['length']; ds = L / ns; k0 = r['seed']
            x, y = root_xf(r['root']); C = [(x, y)]; angs = []
            for k in range(1, ns + 1):
                s = k / ns
                d_ang = A * s ** 1.1 * math.sin(w - 3.0 * s + k0 * .55) + .6 * A * s ** 1.7 * math.sin(2 * w - 5.2 * s + k0 * 1.3) + droop * s
                a = r['ang0'][k - 1] + head_rot + d_ang; angs.append(a)
                x += math.cos(a) * ds; y += math.sin(a) * ds; C.append((x, y))
            C = np.array(C); a_all = np.array([angs[0]] + angs); nrm = np.stack([-np.sin(a_all), np.cos(a_all)], 1)
            vs = np.linspace(-r['width'] / 2, r['width'] / 2, nv + 1)
            V = C[:, None, :] + nrm[:, None, :] * vs[None, :, None]                        # (ns+1, nv+1, 2) toạ độ ảnh gốc
            Vc = (S[:2, :2] @ V.reshape(-1, 2).T).T + S[:2, 2]; Vc = Vc.reshape(ns + 1, nv + 1, 2)
            tex = r['strip']; tu = np.linspace(0, r['n'] - 1, ns + 1); tv = np.linspace(0, r['nv'] - 1, nv + 1)
            # texture strip: trục 0 = dọc búi (y của mảng), trục 1 = ngang -> UV (x=ngang, y=dọc)
            for k in range(ns):
                for j in range(nv):
                    p00, p10, p01, p11 = Vc[k, j], Vc[k + 1, j], Vc[k, j + 1], Vc[k + 1, j + 1]
                    t00, t10, t01, t11 = (tv[j], tu[k]), (tv[j], tu[k + 1]), (tv[j + 1], tu[k]), (tv[j + 1], tu[k + 1])
                    fill_tri(dst, np.array([p00, p10, p01]), np.array([t00, t10, t01]), tex)
                    fill_tri(dst, np.array([p10, p11, p01]), np.array([t10, t11, t01]), tex)
        out = np.zeros((H, W, 4), np.float32); a = np.clip(dst[..., 3:4], 1e-6, 1)
        out[..., :3] = np.where(dst[..., 3:4] > 1e-4, dst[..., :3] / a, 0); out[..., 3] = np.clip(dst[..., 3], 0, 1)
        return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), 'RGBA')
