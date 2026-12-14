"""Dựng thuyền buồm galleon đắm bằng mô hình 3D nhỏ (z-buffer + chiếu sáng) rồi chụp thành sprite."""
import math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from bg import vnoise

LIGHT = np.array((-.35, .85, .45)); LIGHT = LIGHT/np.linalg.norm(LIGHT)

class Scene:
    def __init__(self): self.tris, self.lines = [], []
    def grid(self, P, UV, tex, two=True, tint=1.0):
        du = np.gradient(P, axis=0); dv = np.gradient(P, axis=1)
        N = np.cross(du, dv); N /= np.linalg.norm(N, axis=2, keepdims=True) + 1e-9
        nu, nv = P.shape[:2]
        for i in range(nu - 1):
            for j in range(nv - 1):
                q = ((i, j), (i+1, j), (i+1, j+1), (i, j+1))
                for a, b, c in ((0, 1, 2), (0, 2, 3)):
                    idx = (q[a], q[b], q[c])
                    self.tris.append((np.array([P[k] for k in idx]), np.array([UV[k] for k in idx]),
                                      np.array([N[k] for k in idx]), tex, tint))
    def tube(self, pts, radii, tex, sides=9, tint=1.0):
        pts = np.array(pts, float); radii = np.broadcast_to(radii, len(pts))
        P = np.zeros((len(pts), sides + 1, 3)); UV = np.zeros((len(pts), sides + 1, 2))
        length = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))])
        for i, p in enumerate(pts):
            d = pts[min(i+1, len(pts)-1)] - pts[max(i-1, 0)]; d = d/(np.linalg.norm(d) + 1e-9)
            a = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (1, 0, 0)); a /= np.linalg.norm(a); b = np.cross(d, a)
            for k in range(sides + 1):
                t = math.tau*k/sides
                P[i, k] = p + radii[i]*(math.cos(t)*a + math.sin(t)*b); UV[i, k] = (length[i]/40 % 1, k/sides)
        self.grid(P, UV, tex, tint=tint)
    def line(self, a, b, width=1.0, color=(30, 34, 34), sag=0.0):
        pts = [np.array(a, float) + (np.array(b, float) - np.array(a, float))*k/12 - np.array((0, sag*math.sin(math.pi*k/12), 0)) for k in range(13)]
        for p, q in zip(pts, pts[1:]): self.lines.append((p, q, width, color))

    def render(self, yaw, roll, pitch, scale, pad=20):
        cy, sy, cr, sr, cp, sp = [f(math.radians(a)) for a in (yaw, roll, pitch) for f in (math.cos, math.sin)]
        Ry = np.array(((cy, 0, sy), (0, 1, 0), (-sy, 0, cy)))
        Rx = np.array(((1, 0, 0), (0, cr, -sr), (0, sr, cr)))
        Rz = np.array(((cp, -sp, 0), (sp, cp, 0), (0, 0, 1)))
        R = Rz @ Rx @ Ry
        V = np.array([t[0] for t in self.tris]) @ R.T
        allp = np.concatenate([V.reshape(-1, 3), np.array([l[0] for l in self.lines]) @ R.T, np.array([l[1] for l in self.lines]) @ R.T])
        lo, hi = allp.min(0), allp.max(0)
        W = int((hi[0] - lo[0])*scale) + pad*2; H = int((hi[1] - lo[1])*scale) + pad*2
        def scr(p): return np.stack([(p[..., 0] - lo[0])*scale + pad, (hi[1] - p[..., 1])*scale + pad], -1)
        col = np.zeros((H, W, 4), np.float32); zb = np.full((H, W), -1e9, np.float32)
        S = scr(V)
        for n, (_, uv, normal, tex, tint) in enumerate(self.tris):
            s = S[n]; z = V[n][:, 2]
            x0, y0 = np.floor(s.min(0)).astype(int); x1, y1 = np.ceil(s.max(0)).astype(int) + 1
            x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W), min(y1, H)
            d = (s[1,1]-s[2,1])*(s[0,0]-s[2,0]) + (s[2,0]-s[1,0])*(s[0,1]-s[2,1])
            if x1 <= x0 or y1 <= y0 or abs(d) < 1e-6: continue
            X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
            a = ((s[1,1]-s[2,1])*(X-s[2,0]) + (s[2,0]-s[1,0])*(Y-s[2,1]))/d
            b = ((s[2,1]-s[0,1])*(X-s[2,0]) + (s[0,0]-s[2,0])*(Y-s[2,1]))/d
            c = 1 - a - b
            m = (a >= -.002) & (b >= -.002) & (c >= -.002)
            if not m.any(): continue
            a, b, c = a[m], b[m], c[m]; px = X[m].astype(int); py = Y[m].astype(int)
            zz = a*z[0] + b*z[1] + c*z[2]
            th, tw = tex.shape[:2]
            tu = np.clip(((a*uv[0,0] + b*uv[1,0] + c*uv[2,0])*(tw-1)).astype(int), 0, tw-1)
            tv = np.clip(((a*uv[0,1] + b*uv[1,1] + c*uv[2,1])*(th-1)).astype(int), 0, th-1)
            t = tex[tv, tu]
            ok = (zz > zb[py, px]) & (t[:, 3] > 127)
            if not ok.any(): continue
            px, py, zz, t = px[ok], py[ok], zz[ok], t[ok]
            nn = (a[ok, None]*normal[0] + b[ok, None]*normal[1] + c[ok, None]*normal[2]) @ R.T
            nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9
            nn[nn[:, 2] < 0] *= -1
            light = .34 + .82*np.clip(nn @ LIGHT, 0, 1)
            col[py, px, :3] = t[:, :3]*(light*tint)[:, None]; col[py, px, 3] = 255; zb[py, px] = zz
        for p, q, width, color in self.lines:
            pr, qr = R @ p, R @ q; a, b = scr(pr), scr(qr)
            n = int(np.hypot(*(b - a))) + 1
            for k in range(n + 1):
                u = k/n; x, y = a + (b - a)*u; z = pr[2] + (qr[2] - pr[2])*u
                r = width*scale*.11
                for ix in range(int(x - r), int(x + r) + 1):
                    for iy in range(int(y - r), int(y + r) + 1):
                        if 0 <= ix < W and 0 <= iy < H and z > zb[iy, ix] - .6:
                            col[iy, ix] = (*color, 255); zb[iy, ix] = max(zb[iy, ix], z)
        return Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), 'RGBA')

# ---------------------------------------------------------------- vân liệu
def grain(w, h, seed, amp):
    a = vnoise(w, h, 6, seed); b = vnoise(w, h, 40, seed + 1)
    g = np.array(Image.fromarray((np.random.default_rng(seed).random((h, max(1, w//14)))*255).astype(np.uint8)).resize((w, h), Image.BILINEAR), np.float32)/255
    return ((a - .5)*.6 + (b - .5) + (g - .5)*.8)*amp

def stain(arr, seed, color, cell, thr, k):
    m = np.clip((vnoise(arr.shape[1], arr.shape[0], cell, seed) - thr)*5, 0, 1)[..., None]*k
    arr[..., :3] += (np.array(color, np.float32) - arr[..., :3])*m

def wood(w, h, planks, base, seed, joints=True):
    r = random.Random(seed)
    im = Image.new('RGB', (w, h), base); d = ImageDraw.Draw(im); ph = h/planks
    for i in range(planks):
        x = -r.randint(0, 200)
        while x < w:
            L = r.randint(180, 420) if joints else w + 200
            k = r.uniform(.72, 1.22); warm = r.uniform(-8, 10)
            c = (int(base[0]*k + warm), int(base[1]*k), int(base[2]*k - warm*.5))
            d.rectangle([x, i*ph, x + L, (i + 1)*ph], fill=c)
            d.line([x, i*ph, x, (i+1)*ph], fill=(16, 14, 14), width=3)
            for nx in (x + 8, x + L - 10):
                for f in (.28, .72): d.ellipse([nx - 2, (i+f)*ph - 2, nx + 2, (i+f)*ph + 2], fill=(28, 22, 20))
            x += L
        d.line([0, i*ph, w, i*ph], fill=(14, 13, 14), width=3)
        d.line([0, i*ph + 3, w, i*ph + 3], fill=(int(base[0]*1.4), int(base[1]*1.4), int(base[2]*1.35)), width=1)
    a = np.array(im, np.float32) + grain(w, h, seed + 5, 46)[..., None]
    return np.dstack([np.clip(a, 0, 255), np.full((h, w), 255, np.float32)]).astype(np.float32)

def hull_texture(seed, ports, holes, broken_at=None):
    w, h = 2048, 512; r = random.Random(seed)
    a = wood(w, h, 20, (104, 78, 56), seed)          # v=0 là sống đáy, v=1 là mép boong
    stain(a, seed + 1, (46, 92, 72), 48, .5, .7)      # rêu
    stain(a, seed + 2, (132, 72, 36), 24, .66, .65)   # rỉ
    a[:int(h*.42), :, :3] *= np.linspace(.55, 1, int(h*.42))[:, None, None]
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(im)
    for v, t in ((.50, 17), (.66, 14), (.82, 12), (.975, 16)):     # đai gỗ dày (wale)
        y = v*h; d.rectangle([0, y - t/2, w, y + t/2], fill=(48, 36, 30, 255))
        d.line([0, y + t/2, w, y + t/2], fill=(150, 122, 86, 255), width=3)
        for x in range(10, w, 46): d.ellipse([x, y - 3, x + 6, y + 3], fill=(22, 18, 16, 255))
    for x in range(30, w, 23):                        # dải sơn vàng bạc màu
        if r.random() < .7: d.polygon([(x, h*.90), (x + 11, h*.875), (x + 22, h*.90), (x + 11, h*.93)], fill=(150, 122, 62, 255))
    for u in ports:                                   # ô pháo, nắp bật lên
        x, y = u*w, h*.74; s = 26
        d.rectangle([x - s - 6, y - s - 6, x + s + 6, y + s + 6], fill=(132, 104, 72, 255))
        d.rectangle([x - s, y - s, x + s, y + s], fill=(9, 8, 10, 255))
        if r.random() < .6:
            d.polygon([(x - s - 4, y + s + 4), (x + s + 4, y + s + 4), (x + s + 12, y + s + 30), (x - s - 12, y + s + 30)], fill=(78, 56, 42, 255), outline=(20, 16, 14, 255))
        for k in range(60): d.point((x + r.uniform(-9, 9), y - s - r.uniform(0, 80)), fill=(120, 66, 34, 255))
    for _ in range(1400):                             # hà bám đáy
        x, y = r.random()*w, h*r.random()**2*.45; s = r.uniform(1.5, 6)
        c = r.randint(105, 165)
        d.ellipse([x - s, y - s, x + s, y + s], fill=(c, c + 4, c - 14, 255), outline=(58, 62, 56, 255))
    for u, v, rx, ry in holes:                        # lỗ thủng: ván gãy tua tủa
        cx, cy = u*w, v*h
        pts = []
        for j in range(30):
            t = math.tau*j/30; k = r.uniform(.55, 1.3) if j % 2 else r.uniform(.8, 1.05)
            pts.append((cx + math.cos(t)*rx*w*k, cy + math.sin(t)*ry*h*k))
        d.line(pts + pts[:1], fill=(176, 140, 96, 255), width=9)
        d.polygon(pts, fill=(0, 0, 0, 0))
    if broken_at:
        x = broken_at*w
        pts = [(x + r.uniform(-60, 60), y) for y in range(-20, h + 40, 26)]
        d.polygon(pts + [(p[0] + r.uniform(40, 80), p[1]) for p in pts[::-1]], fill=(0, 0, 0, 0))
    return np.array(im, np.float32)

def stern_texture(seed, rows=2):
    w, h = 768, 512; r = random.Random(seed)
    a = wood(w, h, 14, (96, 72, 54), seed, False)
    stain(a, seed + 1, (46, 92, 72), 40, .55, .6)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(im)
    for row in range(rows):
        y = h*(.16 + row*.36)
        d.rectangle([20, y - 26, w - 20, y - 8], fill=(140, 112, 64, 255))
        for i in range(6):
            x = 40 + i*118
            d.rectangle([x, y + 40, x + 88, y + 130], fill=(148, 118, 70, 255)); d.pieslice([x, y, x + 88, y + 86], 180, 360, fill=(148, 118, 70, 255))
            glass = (14, 22, 30, 255) if r.random() < .6 else (58, 108, 112, 255)
            d.rectangle([x + 9, y + 42, x + 79, y + 122], fill=glass); d.pieslice([x + 9, y + 9, x + 79, y + 78], 180, 360, fill=glass)
            for k in (32, 56): d.line([x + k, y + 12, x + k, y + 122], fill=(120, 96, 60, 255), width=4)
            for k in (62, 92): d.line([x + 9, y + k, x + 79, y + k], fill=(120, 96, 60, 255), width=4)
        d.rectangle([20, y + 138, w - 20, y + 154], fill=(140, 112, 64, 255))
        for x in range(30, w - 30, 30): d.ellipse([x, y + 156, x + 18, y + 176], fill=(132, 104, 60, 255), outline=(50, 38, 26, 255))
    return np.array(im, np.float32)

def sail_texture(seed, torn):
    w, h = 512, 512; r = random.Random(seed)
    a = np.zeros((h, w, 4), np.float32); a[..., :3] = (168, 166, 140); a[..., 3] = 255
    a[..., :3] += grain(w, h, seed, 40)[..., None]
    a[..., :3] *= (1 - .16*np.abs(np.sin(np.arange(w)/19.0 + vnoise(w, h, 64, seed)*5)))[..., None]   # nếp vải
    stain(a, seed + 1, (84, 112, 88), 56, .52, .7)
    stain(a, seed + 2, (108, 80, 52), 30, .66, .5)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(im)
    for x in range(0, w, 46): d.line([x, 0, x, h], fill=(94, 92, 78, 255), width=2)        # đường may khổ vải
    for y in (h*.2, h*.4):                                                               # dải thu buồm
        d.line([0, y, w, y], fill=(104, 96, 74, 255), width=8)
        for x in range(12, w, 34): d.line([x, y, x + r.randint(-4, 4), y + 30], fill=(60, 52, 40, 255), width=3)
    for _ in range(4):
        x, y = r.uniform(30, w - 110), r.uniform(30, h - 130); s = r.uniform(40, 80)
        d.rectangle([x, y, x + s, y + s*.8], fill=(146, 132, 104, 255), outline=(70, 60, 46, 255), width=3)
    for _ in range(int(14*torn)):                                                        # thủng
        x, y = r.random()*w, h*r.uniform(.12, 1); s = r.uniform(12, 56)
        d.polygon([(x + math.cos(math.tau*j/11)*s*r.uniform(.3, 1.3), y + math.sin(math.tau*j/11)*s*r.uniform(.5, 1.8)) for j in range(11)], fill=(0, 0, 0, 0))
    edge = [(x, h*r.uniform(1 - .38*torn, 1)) for x in range(0, w + 28, 28)]                # gấu buồm rách
    d.polygon(edge + [(w, h), (0, h)], fill=(0, 0, 0, 0))
    return np.array(im, np.float32)

# ---------------------------------------------------------------- con tàu
def galleon(seed=1, holes=True, sails=True, broken_mast=2, detail=True):
    r = random.Random(seed); sc = Scene()
    wd = wood(512, 128, 3, (92, 68, 48), seed + 20, False); stain(wd, seed + 21, (48, 88, 68), 30, .55, .6)
    mast = wood(512, 256, 9, (108, 82, 56), seed + 22, False)
    for x in range(30, 512, 90): mast[:, x:x+9, :3] = (44, 42, 42)     # đai sắt quanh cột
    iron = wood(128, 64, 1, (64, 58, 56), seed + 23, False); stain(iron, seed + 24, (130, 72, 38), 14, .5, .8)

    L, B = 100.0, 24.0
    X = lambda u: -50 + L*u
    def half(u):
        s = math.sin(math.pi*min(1, .08 + u*.72))**.75 if u < .62 else (1 - .4*((u - .62)/.38)**2)
        return B/2*max(.06, s*min(1, .18 + u*4.5))
    def sheer(u): return 14 + 6.5*max(0, (u - .6)/.4)**1.6 + 3.5*max(0, (.28 - u)/.28)**1.6
    def keel(u): return 9*max(0, (.16 - u)/.16)**2 + 3*max(0, (u - .86)/.14)**2
    def surf(u, v, side, inset=1.0):
        z = half(u)*math.sin(v*math.pi/2)**.55*(1 - .13*max(0, (v - .72)/.28))
        return np.array((X(u), keel(u) + (sheer(u) - keel(u))*v**1.25, side*z*inset))
    nu, nv = 90, 22
    ports = [.22 + .072*i for i in range(9)]
    holemap = [(.37, .40, .062, .21), (.66, .49, .045, .17), (.53, .24, .028, .09)] if holes else []
    for side in (1, -1):
        tex = hull_texture(seed + (0 if side > 0 else 50), ports, holemap if side > 0 else [])
        P = np.array([[surf(i/nu, j/nv, side) for j in range(nv + 1)] for i in range(nu + 1)])
        UV = np.array([[(i/nu, j/nv) for j in range(nv + 1)] for i in range(nu + 1)])
        sc.grid(P, UV, tex, tint=1.0 if side > 0 else .5)
    # sườn gỗ lộ ra trong lỗ thủng
    for u0, v0, rx, ry in holemap:            # chỉ dựng sườn sau lỗ thủng để không lộ ra ngoài vỏ
        for du in (-.55, 0, .55):
            sc.tube([surf(u0 + du*rx, v0 + ry*k, 1, .86) for k in np.linspace(-1.1, 1.1, 6)], .7, wd, 6, .8)
    # boong
    deck = wood(1024, 256, 12, (110, 86, 62), seed + 30)
    P = np.array([[(X(u), sheer(u) - 2.2, half(u)*.86*k) for k in np.linspace(-1, 1, 6)] for u in np.linspace(0, 1, 30)])
    sc.grid(P, np.array([[(i/29, j/5) for j in range(6)] for i in range(30)]), deck)
    # đuôi phẳng có cửa sổ
    st = stern_texture(seed + 31)
    P = np.array([[surf(1.0, v, 1)*(1, 1, k) for v in np.linspace(.12, 1, 10)] for k in np.linspace(-1, 1, 9)])
    P = P.astype(float); P[:, :, 0] += (P[:, :, 1] - 6)*.18
    sc.grid(P, np.array([[(i/8, 1 - j/9) for j in range(10)] for i in range(9)]), st)
    # lầu lái và lầu mũi
    def castle(u0, u1, base, high, tex):
        for side in (1, -1):
            P = np.array([[(X(u), sheer(u) + base + high*k, side*half(u)*.9*(1 - .1*k)) for k in np.linspace(0, 1, 4)] for u in np.linspace(u0, u1, 10)])
            sc.grid(P, np.array([[(i/9, 1 - j/3) for j in range(4)] for i in range(10)]), tex)
        P = np.array([[(X(u), sheer(u) + base + high, half(u)*.81*k) for k in np.linspace(-1, 1, 4)] for u in np.linspace(u0, u1, 10)])
        sc.grid(P, np.array([[(i/9, j/3) for j in range(4)] for i in range(10)]), deck)
        for u in (u0, u1):
            P = np.array([[(X(u), sheer(u) + base + high*k, half(u)*.86*s) for k in np.linspace(0, 1, 3)] for s in np.linspace(-1, 1, 5)])
            sc.grid(P, np.array([[(i/4, 1 - j/2) for j in range(3)] for i in range(5)]), tex)
    castle(.74, 1.02, -.4, 6.4, stern_texture(seed + 32, 1))
    castle(.88, 1.04, 5.6, 4.6, stern_texture(seed + 33, 1))
    castle(.04, .19, -.6, 4.0, wood(512, 256, 8, (98, 74, 54), seed + 34))
    # lan can
    def rail(u0, u1, lift, high, gaps):
        for side in (1, -1):
            us = np.linspace(u0, u1, max(3, int((u1 - u0)*48)))
            top = []
            for u in us:
                base = np.array((X(u), sheer(u) + lift, side*half(u)*.9))
                if r.random() > gaps:
                    sc.tube([base, base + (0, high*.5, 0), base + (0, high, 0)], (.3, .52, .26), wd, 6, 1.15)
                    top.append(base + (0, high, 0))
                elif len(top) > 1: sc.tube(top, .42, wd, 6, 1.2); top = []
                else: top = []
            if len(top) > 1: sc.tube(top, .42, wd, 6, 1.2)
    rail(.2, .73, 0, 3.0, .16); rail(.75, 1.0, 6.0, 2.4, .08); rail(.9, 1.03, 10.2, 2.2, .05); rail(.04, .19, 3.4, 2.2, .2)
    for side in (1, -1):
        sc.tube([surf(i/nu, 1.0, side) for i in range(0, nu + 1, 3)], .7, wd, 8, 1.2)
    # sống mũi, mũi nhọn, tượng mũi tàu, bánh lái
    sc.tube([surf(0, j/8, 1)*(1, 1, 0) + (-.4, 0, 0) for j in range(9)] + [(X(0) - 4, sheer(0) + 2.5, 0), (X(0) - 7, sheer(0) + 1.5, 0), (X(0) - 7.4, sheer(0) - 1.2, 0)], 1.1, wd)
    gold = wood(128, 64, 2, (150, 118, 62), seed + 25, False); stain(gold, seed + 26, (60, 100, 76), 14, .5, .8)
    hx, hy = X(0) - 3.2, sheer(0) - .8        # tượng mũi tàu: thân người vươn về trước, tay ép sau
    sc.tube([(hx + 1.6, hy - 3.4, .8), (hx, hy - 1.4, .8), (hx - 1.6, hy + .8, .8), (hx - 2.4, hy + 2.4, .8)], (.35, .8, 1.0, .55), gold, 8)
    sc.tube([(hx - 2.7, hy + 2.9, .8), (hx - 3.0, hy + 3.5, .8), (hx - 3.2, hy + 4.0, .8)], (.35, .8, .2), gold, 10, 1.15)
    sc.tube([(hx - 1.6, hy + 1.2, 1.4), (hx + .2, hy + .2, 1.6), (hx + 1.6, hy - 1.2, 1.4)], (.4, .3, .15), gold, 6)
    P = np.array([[(X(1) + .3 + 3.6*k + (y - 3)*.18, y, .6) for k in (0, .5, 1)] for y in np.linspace(1.5, 13, 8)])
    sc.grid(P, np.array([[(i/7, j/2) for j in range(3)] for i in range(8)]), wd)
    # cọc buồm mũi
    bs0, bs1 = np.array((X(.07), sheer(.07) + 1, 0)), np.array((X(0) - 24, sheer(0) + 15, 0))
    sc.tube([bs0, (bs0 + bs1)/2, bs1], (1.3, 1.0, .55), mast)
    # cột buồm
    tops = []
    masts = ((.2, 46, 2.0), (.47, 58, 2.4), (.73, 40, 1.8))
    for i, (u, h, rad) in enumerate(masts):
        broken = i == broken_mast
        h2 = h*.56 if broken else h
        foot = np.array((X(u), sheer(u) - 3, 0.0)); tip = foot + np.array((h2*.07, h2, 0))
        at = lambda f: foot + (tip - foot)*f
        sc.tube([at(k/6) for k in range(7)], [rad*(1 - .45*k/6) for k in range(7)], mast, 10)
        if broken:
            for k in range(4):
                sc.tube([tip + (r.uniform(-.8, .8), -1, r.uniform(-.8, .8)), tip + (r.uniform(-1.2, 1.2), r.uniform(2, 5), r.uniform(-1, 1))], (.55, .05), wd, 5, 1.2)
        nest = at(.66 if not broken else .8)
        sc.tube([nest + (0, -.3, 0), nest + (0, .5, 0)], (3.4, 3.8), wd, 14, .85)
        sc.tube([nest + (0, .5, 0), nest + (0, 2.2, 0)], (3.8, 3.9), wd, 14, 1.05)
        for k, (f, span, drop) in enumerate(((.62, 30, 17), (.9, 21, 11))):
            if broken and k == 1: continue
            c = at(f) + np.array((-1.2, 0, 1.6)); ang = math.radians(38 + r.uniform(-7, 7)); tilt = r.uniform(-.1, .1)
            along = np.array((math.cos(ang), tilt, math.sin(ang)))
            a, b = c - along*span/2, c + along*span/2
            sc.tube([a, c, b], (.45, .85, .45), wd, 8)
            sc.line(a, at(min(1, f + .12)), .7); sc.line(b, at(min(1, f + .12)), .7)
            if sails:
                tex = sail_texture(seed*7 + i*3 + k, r.uniform(.6, 1.0))
                normal = np.cross(along, (0, 1, 0)); normal /= np.linalg.norm(normal)
                if normal[2] < 0: normal = -normal
                P = np.array([[a + (b - a)*(s*(1 - .06*q) + .03*q) - np.array((0, drop*q, 0)) + normal*(math.sin(math.pi*s)*math.sin(math.pi*min(1, q*.75))*4.5) + np.array((0, math.sin(math.pi*s)*1.6*q, 0))
                               for q in np.linspace(0, 1, 14)] for s in np.linspace(0, 1, 18)])
                sc.grid(P, np.array([[(i2/17, j2/13) for j2 in range(14)] for i2 in range(18)]), tex, tint=.9)
        tops.append(at(.97))
        # dây chằng cột có thang dây
        for side in (1, -1):
            head_pt = at(.66 if not broken else .8)
            anchors = [np.array((X(u) + off, sheer(u) + (6.2 if u > .74 else .2), side*half(min(1, u + off/100))*.93)) for off in (-1, 3.5, 8, 12.5)]
            for p in anchors: sc.line(p, head_pt, .9)
            for k in range(1, 14):
                f = k/15
                rung = [p + (head_pt - p)*f for p in anchors]
                for p, q in zip(rung, rung[1:]):
                    if r.random() > .1: sc.line(p, q, .5, (44, 44, 40), r.uniform(0, .5))
    # dây giằng giữa các cột
    for a, b in ((bs1, tops[0]), (bs1 + (8, -4, 0), tops[0]), (tops[0], tops[1]), (tops[1], tops[2]), (tops[2], (X(1), sheer(1) + 12, 0))):
        sc.line(a, b, .8, sag=1.2)
    for _ in range(9):                      # dây đứt lòng thòng
        t = tops[r.randrange(3)]; p = t + np.array((r.uniform(-9, 9), r.uniform(-20, -4), r.uniform(-3, 5)))
        sc.line(p, p + (r.uniform(-2, 2), -r.uniform(6, 16), 0), .5, (44, 56, 40))
    # đại bác thò khỏi ô pháo
    for u in ports[1::2]:
        p = surf(u, .74**(1/1.0), 1)
        sc.tube([p + (0, 0, -1), p + (-.6, -.2, 4)], (1.05, .85), iron, 10)
        sc.tube([p + (-.6, -.2, 3.8), p + (-.65, -.22, 4.4)], (1.15, 1.15), iron, 10, 1.3)
    # mỏ neo và xích ở mũi
    q = surf(.13, .9, 1) + (0, 0, 2)
    for k in range(9): sc.tube([q + (k*.12, -k*.9, 0), q + (k*.12 + .12, -k*.9 - .7, 0)], .42, iron, 6, .9)
    end = q + (1.1, -8.5, 0)
    sc.tube([end, end + (0, -7, 0)], .75, iron, 8)
    sc.tube([end + (-2.6, -1, 0), end + (2.6, -1, 0)], .5, wd, 8)
    sc.tube([end + (-4.2, -4.6, 0), end + (-2.6, -6.6, 0), end + (0, -7.4, 0), end + (2.6, -6.6, 0), end + (4.2, -4.6, 0)], (.35, .7, .85, .7, .35), iron, 8)
    # ván gãy bung ra
    for u, v, rx, ry in holemap:
        for k in range(6):
            t = math.tau*r.random()
            p = surf(u + math.cos(t)*rx, min(1, max(.05, v + math.sin(t)*ry)), 1)
            sc.tube([p, p + (r.uniform(-2.5, 2.5), r.uniform(-3, 2), r.uniform(1, 3))], (.55, .15), wd, 5, 1.2)
    return sc
