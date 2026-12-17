"""Tượng Vua người cá và Hoàng hậu người cá (Khu 3). Dùng bộ dựng SDF của Khu 2.
python statues_mer.py <thư mục ra> [scale]   (scale = pixel / unit mô hình, mặc định 30 để xem thử; 80 để xuất chính thức)"""
import os, sys, math
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../zone2'))
from sdf import *
from statues import face, curls, pedestal


def chain(p, pts, k=.12):
    """Chuỗi con nhộng nối mượt: pts = [(x, y, z, r), ...]"""
    d = None
    for (x0, y0, z0, r0), (x1, y1, z1, r1) in zip(pts[:-1], pts[1:]):
        s = cone(p, (x0, y0, z0), (x1, y1, z1), r0, r1)
        d = s if d is None else smin(d, s, k)
    return d


def scales(p, amp=.03, cell=.27):
    """Vảy cá: lưới hình thoi lồi"""
    a = p[:, 0] + p[:, 2]*.7; b = p[:, 1]
    u = ((a + b)/cell) % 1 - .5; v = ((a - b)/cell) % 1 - .5
    return -np.clip(1 - (u*u + v*v)*7.5, 0, 1)*amp


def fin(p, base, ang, s, w=.38, ribs=15):
    q = rot(p, base, 2, ang)
    lobe = ellip(q, (base[0], base[1] + .78*s, base[2]), (w*s, .82*s, .07))
    th = np.arctan2(q[:, 0] - base[0], q[:, 1] - base[1])
    return lobe + np.sin(th*ribs)*.014*np.clip(length(q - V(*base))/s, 0, 1)


def tailfin(p, base, s=1.0):
    d = fin(p, base, 0, s*.9, .3)
    for a in (-30, 30): d = smin(d, fin(p, base, a, s, .34), .08)
    for a in (-52, 52): d = smin(d, fin(p, base, a, s*.62, .26), .06)
    return d


def earfin(ax, q, s=1.0):
    d = ellip(ax, (.74, .16, -.1), (.27*s, .3*s, .035))
    for (x, y, r) in ((.97, .44, -.12), (1.02, .17, -.12), (.97, -.1, -.1)):
        d = smin(d, cone(ax, (.56, .1, -.04), (x, y, -.1), .045, .012), .03)
    return d


def mound(p, side):
    """gò đá san hô dưới đuôi, nối đuôi với bệ"""
    d = ellip(p, (side*.1, -3.5, 0), (2.5, .62, 1.35))
    d = smin(d, ellip(p, (side*-1.2, -3.35, .5), (.9, .55, .7)), .2)
    for (x, z, h, r) in ((side*1.6, .5, .55, .32), (side*-.3, .9, .4, .26), (side*2.0, -.4, .45, .28)):   # sò, san hô nhỏ
        d = smin(d, cone(p, (x, -3.4, z), (x + side*.1, -3.4 + h, z), r, r*.45), .12)
    th = np.arctan2(p[:, 2] - .9, p[:, 0] - side*-.3)
    d = d + np.sin(th*11)*.012*np.clip(1 - np.abs(p[:, 1] + 3.4), 0, 1)
    return d + (noise(p, .35, 51) - .5)*.18


def merman_tail(p, pts, mirror, fin_at, fin_s):
    d = chain(p, pts, .14)
    d = d + scales(p)*np.clip((p[:, 1] + 1.2)*0 + 1, 0, 1)
    d = smin(d, tailfin(p, fin_at, fin_s), .06)
    return d


# ---------------------------------------------------------------- VUA
def vua(p):
    ax = p.copy(); ax[:, 0] = np.abs(ax[:, 0])
    ang = np.arctan2(p[:, 0], p[:, 2])
    # đuôi cá cuộn về phía -x
    pts = [(0, .55, 0, .80), (0, -.5, .05, .72), (-.05, -1.5, .1, .54), (-.3, -2.4, .1, .4), (-.85, -3.2, 0, .31),
           (-1.55, -2.8, -.1, .23), (-1.92, -2.1, -.05, .18), (-1.9, -1.55, 0, .14)]
    tail = chain(p, pts, .14); tail = tail + scales(p)
    tail = smin(tail, tailfin(p, (-1.9, -1.5, 0), 1.2), .06)
    d = tail
    # vây hông
    d = smin(d, ellip(ax, (.95, -.15, -.12), (.13, .55, .38)), .1)
    # thân trên
    chest = smin(cone(p*V(1, 1, 1.35), (0, .4, 0), (0, 2.1, .02), .74, .98), ellip(ax, (.5, 2.35, .35), (.62, .5, .42)), .2)
    chest = cut(chest, cone(p, (0, 2.6, .82), (0, .9, .72), .035, .03), .06)
    for y in (1.65, 1.3, .98):
        chest = cut(chest, cone(ax, (0, y, .72), (.5, y + .06, .62), .03, .02), .05)
    chest = smin(chest, cone(p, (-1.05, 2.55, 0), (1.05, 2.55, 0), .42, .42), .28)
    d = smin(d, chest, .12)
    d = union(d, torus(p, (0, .7, 0), .86, .12, sq=(1, .8)))                     # đai lưng
    d = smin(d, ellip(p, (0, .66, .86), (.24, .3, .12)), .05)                    # khóa vỏ sò
    for i in range(9):
        a = -70 + i*17.5; x, z = math.sin(math.radians(a))*.88, math.cos(math.radians(a))*.88
        d = smin(d, sphere(p, (x, .7, z), .085), .03)                            # hạt ngọc trên đai
    # áo choàng vai + dây chuyền
    d = smin(d, cone(p, (-1.0, 2.7, -.1), (-1.0, 1.0, -.55), .3, .17), .2)
    d = smin(d, cone(p, (1.0, 2.7, -.1), (1.0, 1.0, -.55), .3, .17), .2)
    d = union(d, torus(p, (0, 2.75, .1), .55, .05, sq=(1, 1)))
    d = smin(d, cone(p, (0, 2.6, 0), (0, 3.25, .1), .42, .34), .14)
    # đầu
    q = p - V(0, 3.72, .18)
    head = face(q, .29)
    qa = q.copy(); qa[:, 0] = np.abs(qa[:, 0])
    spots = [((x*.155 + (.06 if r % 2 else 0), -.55 - r*.2 - abs(x)*.025, .42 - r*.04 - x*x*.012), 1.0)
             for r in range(5) for x in range(-3 + r//2, 4 - r//2)]
    beard = smin(curls(q, spots, .125, .03), cone(q, (0, -.5, .2), (0, -1.35, .18), .42, .14), .1)
    hs = [((s*(.5 + .04*k), .28 - k*.24, -.1 - .08*(k % 2)), 1.0) for s in (-1, 1) for k in range(6)]
    hs += [((x*.2, .66, .22 - x*x*.03), .9) for x in range(-2, 3)]
    mane = smin(curls(q, hs, .17, .03), ellip(q, (0, .2, -.22), (.58, .62, .55)), .12)
    crown = torus(q, (0, .58, -.05), .52, .08)
    crown = union(crown, torus(q, (0, .7, -.05), .5, .05))
    for i in range(9):
        a = math.radians(-100 + i*25); x, z = math.sin(a)*.5, math.cos(a)*.5 - .05
        tall = .62 if i == 4 else (.42 if i in (3, 5) else .27)
        crown = union(crown, cone(q, (x, .62, z), (x*1.12, .62 + tall, z*1.12), .085, .015), sphere(q, (x*1.12, .62 + tall + .03, z*1.12), .045))
    crown = union(crown, sphere(q, (0, .64, .5), .09))
    d = smin(d, union(head, beard, mane, crown, earfin(qa, qa, 1.0)*1), .05)
    d = smin(d, union(head*0 + 9, earfin(qa, qa)), .05)
    # tay phải cầm đinh ba
    d = smin(d, cone(p, (1.15, 2.55, 0), (1.85, 1.55, .3), .4, .27), .16)
    d = smin(d, cone(p, (1.85, 1.55, .3), (2.2, 1.9, .9), .27, .18), .06)
    d = smin(d, sphere(p, (2.22, 1.93, .98), .25), .05)
    d = union(d, torus(p, (1.5, 2.1, .1), .3, .05, axis=0))                      # vòng tay
    pole = cone(p, (2.3, -3.4, 1.05), (2.18, 4.2, .95), .11, .11)
    tri = union(pole, sphere(p, (2.18, 4.2, .95), .2), cone(p, (1.45, 4.35, .95), (2.9, 4.35, .95), .12, .12),
                cone(p, (2.18, 4.2, .95), (2.17, 5.85, .95), .11, .03), cone(p, (1.45, 4.35, .95), (1.4, 5.5, .95), .12, .03),
                cone(p, (2.9, 4.35, .95), (2.95, 5.5, .95), .12, .03), torus(p, (2.2, 3.4, .96), .13, .05), torus(p, (2.3, -1.2, 1.04), .13, .05))
    for tx, ty in ((2.17, 5.85), (1.4, 5.5), (2.95, 5.5)):
        tri = union(tri, cone(p, (tx - .22, ty - .45, .95), (tx, ty, .95), .05, .02), cone(p, (tx + .22, ty - .45, .95), (tx, ty, .95), .05, .02))
    d = union(d, tri)
    # tay trái đặt lên bụng
    d = smin(d, cone(p, (-1.15, 2.55, 0), (-1.75, 1.5, .25), .4, .27), .16)
    d = smin(d, cone(p, (-1.75, 1.5, .25), (-.95, 1.05, .8), .27, .2), .08)
    d = smin(d, ellip(p, (-.8, 1.0, .88), (.24, .17, .2)), .05)
    d = union(d, torus(p, (-1.5, 1.95, .25), .33, .05, axis=0))
    return union(smin(d, mound(p, -1), .22), pedestal(p, -3.5, 2.6))


# ---------------------------------------------------------------- HOANG HAU
def hau(p):
    ax = p.copy(); ax[:, 0] = np.abs(ax[:, 0])
    pts = [(0, .45, 0, .62), (0, -.5, .05, .6), (.05, -1.5, .1, .46), (.3, -2.4, .1, .34), (.85, -3.25, 0, .27),
           (1.55, -2.85, -.1, .2), (1.95, -2.15, -.05, .15), (1.95, -1.6, 0, .12)]
    d = chain(p, pts, .14); d = d + scales(p, .026, .23)
    d = smin(d, tailfin(p, (1.95, -1.55, 0), 1.35), .06)
    d = smin(d, ellip(ax, (.72, -.1, -.1), (.11, .5, .32)), .1)
    # thân trên thon
    ang = np.arctan2(p[:, 0], p[:, 2])
    torso = cone(p*V(1, 1, 1.2), (0, .4, 0), (0, 1.5, .02), .6, .5) + np.sin(p[:, 0]*15 + p[:, 1]*9)*.0
    torso = smin(torso, cone(p*V(1, 1, 1.25), (0, 1.5, 0), (0, 2.35, .02), .5, .72), .2)
    d = smin(d, torso, .2)
    d = smin(d, cone(p, (-.8, 2.5, 0), (.8, 2.5, 0), .3, .3), .26)
    # áo vỏ sò (hai mảnh) có gân quạt
    for sg in (-1, 1):
        c = (sg*.3, 1.85, .46)
        sh = ellip(p, c, (.42, .38, .2))
        th = np.arctan2(p[:, 0] - c[0], p[:, 1] - (c[1] - .35))
        sh = sh + np.sin(th*13)*.02
        d = smin(d, sh, .04)
        d = union(d, torus(p, (c[0], c[1] - .02, c[2] - .02), .42, .03, axis=2, sq=(1, .9)))
    d = union(d, torus(p, (0, .5, 0), .62, .07, sq=(1, .8)))
    # chuỗi ngọc trai quanh cổ
    for i in range(13):
        a = math.radians(-78 + i*13); x, z = math.sin(a)*.44, math.cos(a)*.44 + .05
        d = smin(d, sphere(p, (x, 2.62 - .22*math.cos(a*1.3)*1 + .22, z + .02), .075), .03)
    d = smin(d, sphere(p, (0, 2.38, .52), .13), .04)
    d = smin(d, cone(p, (0, 2.45, 0), (0, 3.2, .08), .27, .22), .12)
    # đầu
    q = p - V(0, 3.62, .18)
    qa = q.copy(); qa[:, 0] = np.abs(qa[:, 0])
    head = face(q, .27)
    back = ellip(q, (0, .15, -.3), (.62, .7, .62))
    back = cut(back, ellip(q, (0, -.1, .5), (.46, .62, .5)), .08)
    hair = back + np.sin(np.arctan2(q[:, 0], q[:, 1])*22)*.012
    # tóc dài xoăn sóng rủ qua vai (-x) và lưng
    wav = []
    for k in range(17):
        wav.append(((-.6 + .1*math.sin(k*.95), .1 - k*.21, .02 - .01*k), 1.0)); wav.append(((-.45 + .11*math.sin(k*.95 + 1.5), .05 - k*.21, .22 - .01*k), .9))
    for k in range(11):
        wav.append(((.62 - .06*math.sin(k*1.2), .05 - k*.22, .0), .9))
    hlocks = curls(q, wav, .15, .05)
    top = [((x*.17, .62 - abs(x)*.04, .2 - x*x*.03), .9) for x in range(-3, 4)]
    hlocks = smin(hlocks, curls(q, top, .15, .03), .06)
    hair = smin(hair, hlocks, .05)
    # tiara + vây tai
    tiara = torus(q, (0, .5, -.02), .48, .05)
    for i in range(7):
        a = math.radians(-60 + i*20); x, z = math.sin(a)*.48, math.cos(a)*.48 - .02
        tall = .55 if i == 3 else (.38 if i in (2, 4) else .24)
        tiara = union(tiara, cone(q, (x, .52, z), (x*1.05, .52 + tall, z*1.05), .06, .012), sphere(q, (x*1.05, .52 + tall + .03, z*1.05), .05))
    tiara = union(tiara, sphere(q, (0, .6, .5), .1))
    d = smin(d, union(head, hair, tiara), .05)
    d = smin(d, earfin(qa, qa, .9), .05)
    # tay phải giơ cao nâng ngọc trai
    d = smin(d, cone(p, (.85, 2.45, 0), (1.5, 1.75, .2), .3, .22), .12)
    d = smin(d, cone(p, (1.5, 1.75, .2), (1.58, 2.8, .35), .22, .15), .06)
    d = smin(d, ellip(p, (1.58, 2.95, .36), (.2, .17, .16)), .05)
    d = union(d, torus(p, (1.55, 2.2, .25), .24, .045, axis=1))
    conch = smin(ellip(p, (1.62, 3.1, .35), (.5, .13, .42)), cone(p, (1.2, 3.15, .35), (2.1, 3.2, .35), .3, .08), .1)
    conch = conch + np.sin(np.arctan2(p[:, 2] - .35, p[:, 0] - 1.62)*12)*.012
    d = smin(d, conch, .05)
    d = union(d, sphere(p, (1.62, 3.55, .35), .36))
    d = union(d, torus(p, (1.62, 3.55, .35), .5, .035, axis=2))
    # tay trái đặt lên ngực
    d = smin(d, cone(p, (-.85, 2.45, 0), (-1.4, 1.6, .25), .3, .22), .12)
    d = smin(d, cone(p, (-1.4, 1.6, .25), (-.55, 1.75, .65), .22, .17), .08)
    d = smin(d, ellip(p, (-.42, 1.78, .72), (.2, .14, .16)), .05)
    return union(smin(d, mound(p, 1), .22), pedestal(p, -3.5, 2.6))


STATUES = {
    'vua': dict(scene=vua, center=(.4, .1), size=(7.0, 11.8), yaw=-14, pitch=3, stone=(134, 142, 134), seed=21),
    'hau': dict(scene=hau, center=(.4, -.3), size=(7.0, 11.2), yaw=14, pitch=3, stone=(150, 152, 146), seed=27),
}

def export(im, c, sc, dest, name, k=.16, down=.75):
    """cắt quanh bệ (tâm bệ = giữa ảnh), phủ sương nước, ghi z3_<name>.png"""
    from PIL import ImageFilter
    bb = im.getbbox(); cx = im.width/2 - c['center'][0]*sc
    half = max(cx - bb[0], bb[2] - cx)
    im = im.crop((int(cx - half), bb[1], int(cx + half) + 1, bb[3]))
    im = im.resize((int(im.width*down), int(im.height*down)), Image.LANCZOS)
    a = np.array(im).astype(np.float32)
    g = np.linspace(.75, 1.25, a.shape[0])[:, None, None]
    a[..., :3] += (np.array((30, 80, 104), np.float32) - a[..., :3])*np.clip(k*g, 0, .95)
    out = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA').filter(ImageFilter.GaussianBlur(.5))
    out.save(os.path.join(dest, 'z3_' + name + '.png')); print('xuat', name, out.size)


if __name__ == '__main__':
    import time
    from PIL import Image
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    sc = float(sys.argv[2]) if len(sys.argv) > 2 else 30
    dest = sys.argv[3] if len(sys.argv) > 3 and os.path.isdir(sys.argv[3]) else None     # thư mục Art/Levels/Zone3 để xuất chính thức
    only = [a for a in sys.argv[3:] if a in STATUES] or list(STATUES)
    for name in only:
        c = STATUES[name]; t0 = time.time()
        W, H = int(c['size'][0]*sc), int(c['size'][1]*sc)
        im = render(c['scene'], W, H, sc, c['center'], c['yaw'], c['pitch'], c['stone'], c['seed'])
        im.save(os.path.join(out, name + '.png')); print(name, im.size, round(time.time() - t0), 's', flush=True)
        if dest: export(im, c, sc, dest, {'vua': 'vuamer', 'hau': 'hau'}[name])
