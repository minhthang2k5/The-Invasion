"""Ba bức tượng bỏ hoang: đầu vua đổ, nữ thần đội bình, thần biển cầm đinh ba."""
import math
import numpy as np
from sdf import *

def curls(p, spots, r, k=.05):
    d = np.full(len(p), 9.0, np.float32)
    for c, s in spots:
        near = sphere(p, c, r*s + .02)
        swirl = np.sin(np.arctan2(p[:, 1] - c[1], p[:, 0] - c[0])*2 + length(p - V(*c))*22)*.025
        d = smin(d, near + swirl, k)
    return d

def face(p, s=1.0):
    """Khuôn mặt nhìn về +z, tâm đầu ở gốc, cỡ đầu cao ~ 5*s."""
    q = p/s; ax = q.copy(); ax[:, 0] = np.abs(ax[:, 0])
    head = ellip(q, (0, .15, -.1), (1.85, 2.35, 1.95))
    head = smin(head, ellip(q, (0, -1.0, .35), (1.35, 1.25, 1.35)), .5)           # hàm
    head = smin(head, ellip(ax, (.95, -.25, 1.15), (.62, .5, .5)), .45)           # gò má
    head = smin(head, cone(ax, (.05, .82, 1.78), (1.25, .72, 1.42), .3, .2), .3)   # cung mày
    head = cut(head, ellip(ax, (.72, .36, 1.92), (.56, .4, .42)), .16)            # hốc mắt
    lid = ellip(ax, (.72, .3, 1.54), (.47, .3, .33))
    lid = cut(lid, cone(ax, (.34, .2, 1.88), (1.13, .27, 1.78), .035, .035), .02)   # mí khép
    head = smin(head, lid, .07)
    nose = cone(q, (0, .78, 1.83), (0, -.35, 2.42), .17, .3)
    nose = smin(nose, sphere(ax, (.26, -.42, 2.12), .2), .16)
    head = smin(head, nose, .17)
    head = cut(head, sphere(ax, (.19, -.6, 2.2), .1), .04)                         # lỗ mũi
    up = cone(ax, (0, -.93, 1.93), (.62, -1.02, 1.66), .13, .06)
    low = cone(ax, (0, -1.2, 1.9), (.52, -1.1, 1.68), .16, .06)
    head = smin(head, smin(up, low, .03), .09)
    head = cut(head, cone(ax, (0, -1.065, 2.06), (.66, -1.05, 1.74), .035, .03), .03)
    ear = torus(ax, (1.87, .0, -.15), .38, .14, axis=0, sq=(1.35, 1))
    head = smin(head, smin(ear, ellip(ax, (1.8, 0, -.15), (.16, .45, .3)), .1), .12)
    return head*s

def king(p):
    """Đầu vua khổng lồ nghiêng, vỡ một góc."""
    p = rot(p, (0, 0, 0), 2, 13)
    head = face(p)
    ax = p.copy(); ax[:, 0] = np.abs(ax[:, 0])
    head = smin(head, cone(ax, (.1, -.78, 2.02), (1.35, -1.55, 1.35), .25, .08), .1)   # ria
    spots = []
    for row, (y, z, w, n) in enumerate(((-1.75, 1.45, 1.25, 7), (-2.15, 1.35, 1.35, 7), (-2.6, 1.15, 1.15, 6), (-3.0, .9, .85, 4), (-3.35, .65, .45, 3))):
        for i in range(n):
            x = -w + 2*w*i/(n - 1) + (.12 if row % 2 else -.05)
            spots.append(((x, y - .1*abs(x), z - .25*x*x), 1.0 + .2*((i + row) % 2)))
    head = smin(head, curls(p, spots, .29), .08)
    head = smin(head, cone(p, (0, -1.6, .6), (0, -3.0, .5), 1.2, .55), .25)
    hair = []
    for y in (1.0, .4, -.2, -.8, -1.35):
        for z in (-.1, -.7, -1.3):
            hair.append(((1.82 - .08*abs(y), y, z), 1.0)); hair.append(((-1.82 + .08*abs(y), y, z), 1.0))
    head = smin(head, curls(p, hair, .36), .06)
    band = cut(cone(p, (0, 1.45, -.12), (0, 2.15, -.12), 1.92, 1.9), cone(p, (0, 1.0, -.12), (0, 3.2, -.12), 1.66, 1.66), .03)
    crown = union(band, torus(p, (0, 1.5, -.12), 1.93, .11), torus(p, (0, 2.12, -.12), 1.9, .09))
    for i in range(11):
        a = math.radians(-150 + i*30) 
        x, z = math.sin(a)*1.8, math.cos(a)*1.8 - .12
        tall = .25 if i in (7, 8) else .95 + .25*(i % 2)
        crown = union(crown, cone(p, (x, 2.1, z), (x*1.04, 2.1 + tall, z*1.04), .24, .05), sphere(p, (x*1.04, 2.1 + tall, z*1.04), .1 if tall > .5 else 0.0),
                      ellip(p, (x*1.04, 1.8, z*1.04 + .02), (.17, .22, .17)))
    d = smin(head, crown, .04)
    chip = sphere(p, (2.15, 2.35, .7), 1.25) + (fbm(p, .5, 40) - .5)*.55
    d = cut(d, chip, .02)
    d = cut(d, cone(p, (1.5, 1.4, 1.75), (.85, -.1, 2.1), .07, .015), .02)            # vết nứt lớn
    return d

def pedestal(p, y, w):
    d = union(box(p, (0, y - .2, 0), (w, .2, w*.8), .05), box(p, (0, y - 1.0, 0), (w*.82, .65, w*.62), .04),
              box(p, (0, y - 1.85, 0), (w*1.08, .25, w*.86), .05), box(p, (0, y - .48, 0), (w*.9, .09, w*.7), .03))
    d = cut(d, box(p, (0, y - 1.0, w*.64), (w*.56, .42, .09), .02), .02)
    for i in range(5):
        x = (i - 2)*w*.2
        d = smin(d, torus(p, (x, y - 1.0, w*.55), .14, .045, axis=2), .03)
    return d + (noise(p, .3, 41) - .5)*.05

def goddess(p):
    """Nữ thần đội bình, một tay gãy."""
    ang = np.arctan2(p[:, 0], p[:, 2])
    t = np.clip((1.9 - p[:, 1])/5.4, 0, 1)
    folds = (np.sin(ang*17 + p[:, 1]*.8)*.075 + np.sin(ang*7 - p[:, 1]*2.1)*.04)*(.25 + t)
    skirt = cone(p*V(1, 1, 1.2), (0, 1.3, 0), (0, -3.35, 0), .78, 1.32) + folds
    skirt = np.maximum(skirt, -3.5 - p[:, 1])
    torso = cone(p*V(1, 1, 1.3), (0, 1.55, 0), (0, 2.95, .05), .62, .76) + np.sin(p[:, 0]*15 + p[:, 1]*9)*.03
    d = smin(skirt, torso, .25)
    d = union(d, torus(p, (0, 1.65, 0), .66, .085, sq=(1, .8)), torus(p, (0, 1.45, 0), .7, .06, sq=(1, .82)))
    d = smin(d, cone(p, (-.8, 3.0, 0), (.8, 3.0, 0), .33, .33), .3)                  # vai
    for k in range(4):                                                              # nếp áo vắt chéo
        d = smin(d, cone(p, (.6 - k*.12, 3.15 - k*.1, .3 + k*.07), (-.45 + k*.03, 2.15 - k*.22, .56), .055, .03), .09)
    d = smin(d, cone(p, (0, 3.1, 0), (-.12, 3.7, .12), .26, .22), .12)               # cổ
    hp = rot(p, (-.14, 4.15, .15), 2, -12); hp = rot(hp, (-.14, 4.15, .15), 0, 16)
    q = (hp - V(-.14, 4.15, .15))
    head = face(q, .27)
    hair = union(ellip(q, (0, .18, -.12), (.6, .62, .62)), sphere(q, (0, .15, -.68), .3))
    hair = cut(hair, ellip(q, (0, -.12, .45), (.46, .62, .5)), .08) + np.sin(np.arctan2(q[:, 0], q[:, 1])*26)*.018
    d = smin(d, union(head, hair, torus(q, (0, .34, -.02), .52, .045)), .05)
    # tay trái giơ lên đỡ bình trên vai
    d = smin(d, cone(p, (.8, 3.0, 0), (1.45, 2.55, .15), .26, .2), .14)
    d = smin(d, cone(p, (1.45, 2.55, .15), (1.55, 3.55, .25), .2, .13), .06)
    d = smin(d, ellip(p, (1.52, 3.7, .25), (.17, .2, .14)), .06)
    u = rot(p, (1.05, 4.15, .05), 2, 16); c = (1.05, 4.15, .05)
    urn = union(ellip(u, c, (.66, .8, .66)), cone(u, (1.05, 4.75, .05), (1.05, 5.25, .05), .26, .3),
                torus(u, (1.05, 5.27, .05), .31, .075), torus(u, (1.05, 4.25, .05), .665, .035), torus(u, (1.05, 3.95, .05), .63, .03),
                torus(u, (.48, 4.75, .05), .27, .06, axis=2), torus(u, (1.62, 4.75, .05), .27, .06, axis=2), cone(u, (1.05, 3.35, .05), (1.05, 3.5, .05), .4, .3))
    urn = cut(urn, sphere(u, (1.45, 4.5, .75), .34) + (fbm(u, .25, 43) - .5)*.3, .02)
    d = union(d, urn)
    # tay phải gãy ngang khuỷu
    arm = cone(p, (-.8, 3.0, 0), (-1.3, 2.05, .2), .27, .19)
    arm = np.maximum(arm, (2.2 - p[:, 1]) + (noise(p, .12, 44) - .5)*.25)
    d = smin(d, arm, .12)
    d = union(d, ellip(p, (-.4, -3.45, .95), (.25, .14, .4)), ellip(p, (.45, -3.45, .9), (.25, .14, .4)))
    return union(d, pedestal(p, -3.45, 1.75))

def seagod(p):
    """Thần biển râu xoăn cầm đinh ba."""
    ax = p.copy(); ax[:, 0] = np.abs(ax[:, 0])
    ang = np.arctan2(p[:, 0], p[:, 2])
    folds = np.sin(ang*15 + p[:, 1]*1.3)*.08 + np.sin(ang*6 - p[:, 1]*2.4)*.045
    skirt = cone(p*V(1, 1, 1.15), (0, .55, 0), (0, -2.0, 0), .86, 1.02) + folds
    skirt = np.maximum(np.maximum(skirt, -2.3 - p[:, 1]), p[:, 1] - .9)
    legs = union(cone(p, (-.45, -1.5, .15), (-.55, -3.4, .25), .36, .22), cone(p, (.45, -1.5, 0), (.62, -3.4, -.05), .36, .22),
                 ellip(p, (-.55, -3.42, .5), (.27, .16, .45)), ellip(p, (.62, -3.42, .25), (.27, .16, .45)))
    d = smin(skirt, legs, .08)
    d = union(d, torus(p, (0, .75, 0), .82, .12, sq=(1, .78)), torus(p, (0, .55, 0), .87, .07, sq=(1, .8)))
    chest = smin(cone(p*V(1, 1, 1.35), (0, .8, 0), (0, 2.1, .02), .72, .98), ellip(ax, (.5, 2.35, .35), (.62, .5, .42)), .2)
    chest = cut(chest, cone(p, (0, 2.6, .82), (0, .9, .72), .035, .03), .06)
    for y in (1.65, 1.3, .98):
        chest = cut(chest, cone(ax, (0, y, .72), (.5, y + .06, .62), .03, .02), .05)
    chest = smin(chest, cone(p, (-1.05, 2.55, 0), (1.05, 2.55, 0), .42, .42), .28)
    d = smin(d, chest, .12)
    d = smin(d, cone(p, (-.95, 2.6, .34), (.75, .85, .72), .11, .11), .09)              # đai vắt chéo
    d = smin(d, cone(p, (0, 2.6, 0), (0, 3.25, .1), .42, .34), .14)
    q = p - V(0, 3.72, .18)
    head = face(q, .29)
    spots = [((x*.155 + (.06 if r % 2 else 0), -.55 - r*.2 - abs(x)*.025, .42 - r*.04 - x*x*.012), 1.0)
             for r in range(4) for x in range(-3 + r//2, 4 - r//2)]
    beard = smin(curls(q, spots, .125, .03), cone(q, (0, -.5, .2), (0, -1.15, .18), .42, .18), .1)
    hs = [((s*(.5 + .04*k), .28 - k*.24, -.1 - .08*(k % 2)), 1.0) for s in (-1, 1) for k in range(5)]
    hs += [((x*.2, .66, .22 - x*x*.03), .9) for x in range(-2, 3)]
    mane = smin(curls(q, hs, .17, .03), ellip(q, (0, .2, -.22), (.58, .62, .55)), .12)
    crown = torus(q, (0, .58, -.05), .5, .075)
    for i in range(7):
        a = math.radians(-90 + i*30); x, z = math.sin(a)*.5, math.cos(a)*.5 - .05
        crown = union(crown, cone(q, (x, .6, z), (x*1.15, .98 + .12*(i % 2), z*1.1), .085, .02))
    d = smin(d, union(head, beard, mane, crown), .05)
    # tay cầm đinh ba
    d = smin(d, cone(p, (1.15, 2.55, 0), (1.85, 1.55, .3), .4, .27), .16)
    d = smin(d, cone(p, (1.85, 1.55, .3), (2.2, 1.9, .9), .27, .18), .06)
    d = smin(d, sphere(p, (2.22, 1.93, .98), .25), .05)
    pole = cone(p, (2.3, -3.4, 1.05), (2.18, 4.2, .95), .11, .11)
    head3 = union(pole, sphere(p, (2.18, 4.2, .95), .2), cone(p, (1.45, 4.35, .95), (2.9, 4.35, .95), .12, .12),
                  cone(p, (2.18, 4.2, .95), (2.17, 5.75, .95), .11, .03), cone(p, (1.45, 4.35, .95), (1.38, 5.35, .95), .12, .03),
                  cone(p, (2.9, 4.35, .95), (2.99, 4.95, .95), .12, .09),                  # ngạnh phải đã gãy
                  torus(p, (2.3, -1.2, 1.04), .13, .05), torus(p, (2.2, 3.4, .96), .13, .05))
    for tipx, tipy in ((2.17, 5.75), (1.38, 5.35)):
        head3 = union(head3, cone(p, (tipx - .24, tipy - .42, .95), (tipx, tipy, .95), .05, .02), cone(p, (tipx + .24, tipy - .42, .95), (tipx, tipy, .95), .05, .02))
    d = union(d, head3)
    arm = cone(p, (-1.15, 2.55, 0), (-1.95, 1.45, .25), .4, .27)
    arm = np.maximum(arm, (1.65 - p[:, 1]) + (noise(p, .14, 45) - .5)*.35)
    d = smin(d, arm, .16)
    return union(d, pedestal(p, -3.5, 2.0))

STATUES = {
    'vua':  dict(scene=king, center=(0, -.1), size=(6.6, 7.6), yaw=24, pitch=4, stone=(134, 142, 128), seed=3),
    'nu':   dict(scene=goddess, center=(0, .1), size=(5.0, 11.4), yaw=20, pitch=3, stone=(146, 150, 140), seed=8),
    'than': dict(scene=seagod, center=(.3, .15), size=(6.8, 11.8), yaw=-18, pitch=3, stone=(122, 136, 134), seed=15),
}
