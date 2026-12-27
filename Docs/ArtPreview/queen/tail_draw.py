"""Đuôi Nữ vương: MỘT dải liền (thân + vây) vẽ trong tail_art.py, uốn theo đường xương sống cong về phía sau;
sóng chạy dọc từ hông ra vây nên đuôi quẫy mượt, không có mối nối."""
import math, os
import numpy as np
from PIL import Image
from hair_draw import catmull, resample, fill_tri
import tail_art

SPINE = [(318, 405), (322, 470), (336, 550), (366, 628), (418, 695), (492, 742), (585, 770), (685, 778), (785, 766), (880, 738)]

class Tail:
    NS, NV = 56, 10
    def __init__(self, length=None):
        path, L = resample(catmull(SPINE), 1.0); self.L = L
        img = tail_art.build(L=int(L)); self.tex = np.asarray(img).astype(np.float32) / 255
        self.tex[..., :3] *= self.tex[..., 3:4]
        self.n = len(path); tang = np.gradient(path, axis=0); self.root = path[0]
        idx = np.linspace(0, self.n - 1, self.NS + 1).astype(int); self.ang0 = np.arctan2(tang[idx, 1], tang[idx, 0])
        self.vhalf = tail_art.V_HALF

    def render(self, size, S, ph, root_xf, head_rot=0.0, back=.5, A=.2, K=1.6, **kw):
        W, H = size; dst = np.zeros((H, W, 4), np.float32); w = 2 * math.pi * ph
        ns, nv = self.NS, self.NV; ds = self.L / ns; x, y = root_xf(self.root); C = [(x, y)]; angs = []
        for k in range(1, ns + 1):
            s = k / ns
            wave = A * (.2 + .8 * s) * math.sin(w - K * 2.2 * s) + .45 * A * s * s * math.sin(2 * w - K * 4.0 * s)
            a = self.ang0[k - 1] + head_rot * (1 - s) + wave; angs.append(a)
            x += math.cos(a) * ds; y += math.sin(a) * ds; C.append((x, y))
        C = np.array(C); a_all = np.array([angs[0]] + angs); nrm = np.stack([-np.sin(a_all), np.cos(a_all)], 1)
        vs = np.linspace(-self.vhalf, self.vhalf, nv + 1)
        V = C[:, None, :] + nrm[:, None, :] * vs[None, :, None]
        Vc = ((S[:2, :2] @ V.reshape(-1, 2).T).T + S[:2, 2]).reshape(ns + 1, nv + 1, 2)
        tw, th = self.tex.shape[1], self.tex.shape[0]
        tu = np.linspace(0, tw - 1, ns + 1); tv = np.linspace(0, th - 1, nv + 1)
        for k in range(ns):
            for j in range(nv):
                p00, p10, p01, p11 = Vc[k, j], Vc[k + 1, j], Vc[k, j + 1], Vc[k + 1, j + 1]
                t00, t10, t01, t11 = (tu[k], tv[j]), (tu[k + 1], tv[j]), (tu[k], tv[j + 1]), (tu[k + 1], tv[j + 1])
                fill_tri(dst, np.array([p00, p10, p01]), np.array([t00, t10, t01]), self.tex); fill_tri(dst, np.array([p10, p11, p01]), np.array([t10, t11, t01]), self.tex)
        out = np.zeros((H, W, 4), np.float32); a_ = np.clip(dst[..., 3:4], 1e-6, 1)
        out[..., :3] = np.where(dst[..., 3:4] > 1e-4, dst[..., :3] / a_, 0); out[..., 3] = np.clip(dst[..., 3], 0, 1)
        return Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8), 'RGBA')
