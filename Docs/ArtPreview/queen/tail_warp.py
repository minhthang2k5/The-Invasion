"""Đuôi giữ nguyên nét vẽ gốc (một lớp liền, đã bỏ cán đinh ba) và uốn bằng trường biến dạng theo xương sống: hông đứng yên, càng xuống càng uốn,
có độ nghiêng tĩnh 'về sau' + sóng quẫy. Một lớp ảnh duy nhất nên liền mạch với thân và không có mối cắt."""
import math, os
import numpy as np
from PIL import Image
from anim import remap, smooth
from anim2 import Rig2, deform_chain, MAIN, LEFT

HERE = os.path.dirname(os.path.abspath(__file__))

class TailWarp:
    def __init__(self, scale, canvas_hw, pad):
        src = Image.open(os.path.join(HERE, 'src', 'tail_all.png')).convert('RGBA')
        src = src.resize((int(src.width * scale), int(src.height * scale)), Image.LANCZOS)
        a = np.asarray(src).astype(np.float32) / 255; a[..., :3] *= a[..., 3:4]
        H, W = canvas_hw; self.src = np.zeros((H, W, 4), np.float32); self.src[pad:pad + a.shape[0], pad:pad + a.shape[1]] = a
        self.rig = Rig2(H, W, scale, pad)

    def frame(self, ph, A=.15, K=2.0, back=.35, cycles=1, flick=False):
        rig = self.rig; X, Y, s = rig.X, rig.Y, rig.s; w2 = 2 * math.pi * ph
        def thetas(n, extra=0.0):
            u = np.linspace(0, 1, n)
            carrier = np.sin(w2 * cycles - K * u * 2.4 + extra)
            if flick: carrier = carrier * (.5 + .75 * max(0.0, math.sin(w2 - .6)) ** 2) + .2 * np.sin(w2 * 2 - u * 3)
            return -back * (u ** 1.15) + A * (.08 + .92 * u) * carrier * (1 - .35 * u)        # nghiêng tĩnh về sau + sóng quẫy
        thM = thetas(len(MAIN)); Pm = deform_chain(MAIN, thM)
        j = int(np.argmin(np.hypot(*(MAIN - np.array([470, 835])).T)))
        thL = thetas(len(LEFT), 1.2) * 1.15 + thM[j]; Pl = deform_chain(LEFT, thL) + (Pm[j] - LEFT[0])
        Pd = np.concatenate([Pm, Pl]); th = np.concatenate([thM, thL])
        def disp(i):
            rest = rig.P[i]; qx, qy = X - rest[..., 0], Y - rest[..., 1]; c, sn = np.cos(th[i]), np.sin(th[i])
            return Pd[i][..., 0] + c * qx - sn * qy - X, Pd[i][..., 1] + sn * qx + c * qy - Y
        mx, my = disp(rig.idxM); lx, ly = disp(rig.idxL)
        dx = (mx * (1 - rig.wL) + lx * rig.wL) * rig.w_tail; dy = (my * (1 - rig.wL) + ly * rig.wL) * rig.w_tail
        out = remap(self.src, (X - dx) * s + rig.pad, (Y - dy) * s + rig.pad)
        al = np.clip(out[..., 3:4], 1e-6, 1); rgb = np.where(out[..., 3:4] > 1e-4, out[..., :3] / al, 0)
        return Image.fromarray((np.clip(np.dstack([rgb, np.clip(out[..., 3], 0, 1)]), 0, 1) * 255).astype(np.uint8), 'RGBA')
