"""Nặn tượng bằng trường khoảng cách (SDF) và kết xuất: bóng đổ, hốc tối, rêu, vết nứt, hà bám."""
import math
import numpy as np
from PIL import Image

F = np.float32
def V(*a): return np.array(a, F)
def length(p): return np.sqrt((p*p).sum(-1))

def sphere(p, c, r): return length(p - V(*c)) - r
def ellip(p, c, r):
    q = p - V(*c); r = V(*r)
    k0 = length(q/r); k1 = length(q/(r*r))
    return k0*(k0 - 1)/np.maximum(k1, 1e-6)
def cone(p, a, b, ra, rb):
    """Con nhộng thuôn hai đầu."""
    a, b = V(*a), V(*b); ab = b - a
    t = np.clip(((p - a) @ ab)/float(ab @ ab), 0, 1)
    return length(p - a - ab*t[:, None]) - (ra + (rb - ra)*t)
def box(p, c, half, r=.05):
    q = np.abs(p - V(*c)) - V(*half) + r
    return length(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
def torus(p, c, R, r, axis=1, sq=(1, 1)):
    q = p - V(*c); i, j = [k for k in range(3) if k != axis]
    d = np.sqrt((q[:, i]/sq[0])**2 + (q[:, j]/sq[1])**2) - R
    return np.sqrt(d*d + q[:, axis]**2) - r
def smin(a, b, k):
    h = np.clip(.5 + .5*(b - a)/k, 0, 1)
    return b + (a - b)*h - k*h*(1 - h)
def union(*d): return np.minimum.reduce(d)
def blend(k, first, *rest):
    for d in rest: first = smin(first, d, k)
    return first
def cut(a, b, k=.04): return -smin(-a, b, k)        # a trừ b
def rot(p, c, axis, deg):
    """Quay điểm quanh tâm c (để quay vật theo chiều ngược lại)."""
    a = math.radians(deg); co, si = math.cos(a), math.sin(a); i, j = [(1, 2), (2, 0), (0, 1)][axis]
    q = (p - V(*c)).copy(); x, y = q[:, i].copy(), q[:, j].copy()
    q[:, i] = co*x + si*y; q[:, j] = -si*x + co*y
    return q + V(*c)

# ---------------------------------------------------------------- nhiễu 3D
_R = np.random.default_rng(7).random(1 << 16).astype(F)
def noise(p, cell, seed=0):
    q = p/cell + seed*17.3; i = np.floor(q).astype(np.int64); f = q - i; f = f*f*(3 - 2*f)
    def h(dx, dy, dz): return _R[((i[:, 0] + dx)*73856093 ^ (i[:, 1] + dy)*19349663 ^ (i[:, 2] + dz)*83492791) & 0xFFFF]
    x, y, z = f[:, 0], f[:, 1], f[:, 2]
    a = h(0,0,0)*(1-x) + h(1,0,0)*x; b = h(0,1,0)*(1-x) + h(1,1,0)*x
    c = h(0,0,1)*(1-x) + h(1,0,1)*x; d = h(0,1,1)*(1-x) + h(1,1,1)*x
    return (a*(1-y) + b*y)*(1-z) + (c*(1-y) + d*y)*z
def fbm(p, cell, seed=0, n=3):
    t, a, s = 0, 1.0, 0
    for k in range(n):
        t = t + a*noise(p, cell/2**k, seed + k); s += a; a *= .5
    return t/s

# ---------------------------------------------------------------- kết xuất
LIGHT = V(-.55, .62, .56); LIGHT /= length(LIGHT)

def render(scene, width, height, scale, center=(0, 0), yaw=0.0, pitch=0.0, stone=(128, 138, 128), seed=1, depth=8.0):
    """Chiếu thẳng góc. scene(p) trả khoảng cách; trả ảnh RGBA."""
    W, H = width, height
    X, Y = np.meshgrid((np.arange(W) + .5 - W/2)/scale + center[0], -(np.arange(H) + .5 - H/2)/scale + center[1])
    ro = np.stack([X.ravel(), Y.ravel(), np.full(W*H, depth)], -1).astype(F)
    rd = np.tile(V(0, 0, -1), (W*H, 1))
    def turn(v, pivot=(0, center[1], 0)):
        return rot(rot(v, pivot, 0, pitch), pivot, 1, yaw)
    ro = turn(ro); rd = turn(rd, (0, 0, 0))
    t = np.zeros(W*H, F); hit = np.zeros(W*H, bool); live = np.arange(W*H); edge = np.full(W*H, 9.0, F)
    for _ in range(150):
        p = ro[live] + rd[live]*t[live, None]
        d = scene(p)
        edge[live] = np.minimum(edge[live], d)
        found = d < .006
        hit[live[found]] = True
        t[live] += np.maximum(d*.82, .004)
        live = live[~found & (t[live] < depth*2)]
        if live.size == 0: break
    idx = np.nonzero(hit)[0]
    p = ro[idx] + rd[idx]*t[idx, None]
    e = .012
    n = np.stack([scene(p + V(*o)*e) - scene(p - V(*o)*e) for o in ((1,0,0), (0,1,0), (0,0,1))], -1)
    n /= length(n)[:, None] + 1e-9
    # sần sùi mặt đá
    g = np.stack([noise(p + V(.04, 0, 0), .11, seed) - noise(p - V(.04, 0, 0), .11, seed),
                  noise(p + V(0, .04, 0), .11, seed) - noise(p - V(0, .04, 0), .11, seed),
                  noise(p + V(0, 0, .04), .11, seed) - noise(p - V(0, 0, .04), .11, seed)], -1)
    bumped = n + g*.5; bumped /= length(bumped)[:, None]
    ao = np.ones(len(p), F)
    for k, h in enumerate((.06, .16, .34, .6)):
        ao -= np.clip(h - scene(p + n*h), 0, None)/h*(.3/(k + 1) + .06)
    ao = np.clip(ao, .12, 1)
    L = turn(LIGHT[None], (0, 0, 0))[0]
    shadow = np.ones(len(p), F); s = np.full(len(p), .06, F); alive = np.arange(len(p))
    for _ in range(36):
        d = scene(p[alive] + n[alive]*.02 + L*s[alive, None])
        shadow[alive] = np.minimum(shadow[alive], np.clip(9*d/s[alive], 0, 1))
        s[alive] += np.clip(d, .05, .4)
        alive = alive[(d > .002) & (s[alive] < 6)]
        if alive.size == 0: break
    V_ = -rd[idx]
    diff = np.clip((bumped*L).sum(-1), 0, 1)*(.25 + .75*shadow)
    rim = (1 - np.clip((n*V_).sum(-1), 0, 1))**3
    sky = .5 + .5*n[:, 1]

    base = np.tile(V(*stone), (len(p), 1))
    base *= (.72 + .56*fbm(p, 1.3, seed + 2))[:, None]
    base *= (.9 + .2*noise(p, .06, seed + 3))[:, None]
    grime = np.clip((fbm(p*V(1, .28, 1), .55, seed + 4) - .5)*4, 0, 1)        # vệt chảy dọc
    base += (V(52, 62, 58) - base)*(grime*.7)[:, None]
    patch = np.clip((fbm(p, .8, seed + 5) - .55)*5, 0, 1)                      # mảng rêu loang
    base += (V(60, 108, 82) - base)*(patch*.75)[:, None]
    moss = np.clip((n[:, 1] - .28)*2.6, 0, 1)*np.clip((fbm(p, .45, seed + 6) - .32)*3.5, 0, 1)
    mcol = V(72, 128, 54) + (V(150, 168, 66) - V(72, 128, 54))*noise(p, .12, seed + 7)[:, None]
    base += (mcol - base)*(moss*.95)[:, None]
    crack = np.clip(1 - np.abs(fbm(p, 1.05, seed + 8, 4) - .5)/.008, 0, 1)*np.clip((noise(p, 1.7, seed + 9) - .42)*4, 0, 1)
    base *= (1 - crack*.72)[:, None]
    pit = np.clip((noise(p, .075, seed + 10) - .76)*7, 0, 1)
    base *= (1 - pit*.38)[:, None]
    barn = np.clip((noise(p, .13, seed + 11) - .78)*14, 0, 1)*np.clip((noise(p, .9, seed + 12) - .55)*6, 0, 1)
    base += (V(206, 204, 182) - base)*barn[:, None]

    col = base*(V(.20, .30, .38)*ao[:, None]*(.6 + .8*sky[:, None]) + V(1.02, 1.0, .9)*(diff*ao**.5)[:, None]*1.15)
    col += V(96, 190, 230)*(rim*ao*(.3 + .5*sky))[:, None]*.55

    rgba = np.zeros((W*H, 4), F)
    rgba[idx, :3] = col; rgba[idx, 3] = 255
    soft = (~hit) & (edge < 1.0/scale*1.4)                                       # khử răng cưa mép
    img = np.clip(rgba.reshape(H, W, 4), 0, 255).astype(np.uint8)
    out = Image.fromarray(img, 'RGBA')
    return out
