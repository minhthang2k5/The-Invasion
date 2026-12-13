"""Xuất frame sứa, điện tụ, tia điện, vụ nổ cho Unity.
Chạy (cùng thư mục jelly_anim.py, jelly_shoot.py, jelly_bolts.py): python jelly_frames.py <ảnh sứa> <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image
import jelly_anim as j
import jelly_bolts as jb

K = jb.K

def to_alpha(rgb):
    """Ánh sáng trên nền đen -> sprite trong suốt."""
    a = np.array(rgb).astype(np.float32)
    al = np.clip((a.max(axis=2) - 6)*255/249, 0, 255)      # bỏ quầng quá mờ để không lộ viền ảnh
    col = np.clip(a*255/np.maximum(a.max(axis=2, keepdims=True), 1), 0, 255)    # giữ đúng màu gốc
    return Image.fromarray(np.dstack([col, al]).astype(np.uint8), 'RGBA')

def light(w, h, draw):
    jb.FW, jb.FH = w, h
    fx = jb.Fx(); draw(fx)
    return to_alpha(fx.apply(Image.new('RGB', (w*K, h*K), (0, 0, 0))))

def body(src, i, n, kind):
    p = i/max(1, n - 1)
    if kind == 'idle':
        return j.ghost(src, i)
    ph = math.tau*i/16
    if kind == 'charge':                      # co lại dần, gân sáng rực
        a = j.warp(src, squeeze=.24*p, lag_squeeze=.28*p, wave=9*(1 - .7*p), phase=i*.7, dy=-5*p, tilt=-7*p)
        return j.aura(j.glow(a, .3 + .7*p), (110, 190, 255), .35 + .55*p, 9)
    if kind == 'fire':                        # bung ra, giật lùi, loé sáng rồi về
        f = [1, .8, .5, .3, .15, 0][i]
        a = j.warp(src, squeeze=-.13*f, lag_squeeze=-.1*f, wave=10, phase=ph*2, spread=.2*f, tilt=13*f, dx=8*f)
        im = j.glow(a, f)
        if i < 2:
            white = Image.blend(im, Image.new('RGBA', im.size, (220, 245, 255, 255)), .5 - .2*i)
            white.putalpha(im.getchannel('A')); im = white
        return j.aura(im, (150, 210, 255), .3 + .6*f, 9)
    if kind == 'hurt':
        f = [1, .7, .4, .1][i]
        im = j.aura(j.glow(j.warp(src, squeeze=.15*f, wave=12, phase=i*2.0, dx=7*f, tilt=-9*f), .2), (170, 110, 255), .3, 8)
        col = (255, 255, 255) if i == 0 else (255, 90, 110)
        out = Image.blend(im, Image.new('RGBA', im.size, col + (255,)), [.8, .5, .3, 0][i]); out.putalpha(im.getchannel('A'))
        return out
    # chết: xẹp, mất màu, chìm và tan
    a = j.warp(src, squeeze=.3*p, lag_squeeze=.3*p, wave=12*(1 - p), phase=i*.6, stretch=-.18*p, tilt=28*p, dy=20*p)
    gray = (a[..., :3] @ np.array((.3, .55, .15), np.float32))[..., None]
    a[..., :3] += (gray*np.array((.7, .75, .95), np.float32) - a[..., :3])*min(1, p*1.3)
    a[..., 3] *= 1 - max(0, p - .55)/.45*.9
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGBA')

def charge_fx(i, n=16):                       # điện bò trên xúc tu, ba quả cầu quay rồi chụm vào dưới chuông
    c = i/(n - 1); rnd = random.Random(i*41 + 3)
    mouth = (j.OFF[0] + 66, j.OFF[1] + 58)
    def draw(fx):
        for k in range(3 + int(6*c)):
            a = (rnd.uniform(mouth[0] - 55, mouth[0] + 45), rnd.uniform(mouth[1] + 15, mouth[1] + 135))
            jb.bolt(fx, a, (a[0] + rnd.uniform(-24, 24), a[1] - rnd.uniform(10, 45)), rnd, .8, jb.CYAN if k % 2 else jb.VIOLET, .5 + .5*c, 1, .45)
        e = min(1, max(0, (c - .45)/.55)); e = e*e*(3 - 2*e)
        for k in range(3):
            ang = i*.55 + k*math.tau/3
            r = 56*(1 - e) + 7*e
            pos = (mouth[0] + math.cos(ang)*r, mouth[1] + 8 + math.sin(ang)*r*.7)
            jb.plasma(fx, pos, 2 + 5*c, i + k*9, rnd, .5 + .5*c)
            jb.bolt(fx, mouth, pos, rnd, .55 + .5*c, jb.VIOLET, .35 + .5*c, 0, .35)
        if c > .7: fx.ring(mouth, 12 + 38*(1 - c)*3, jb.ICE, 1.2, fade=(c - .7)*3)
    return light(j.FW, j.FH, draw)

def bolt_frame(i):                            # tia bay sang phải, đầu ở (96, 36)
    rnd = random.Random(i*13 + 5)
    head = (96, 36)
    def draw(fx):
        for s, (w, col) in enumerate(((2.1, jb.CYAN), (1.0, jb.VIOLET), (.6, jb.ICE))):
            off = (s - 1)*5
            jb.bolt(fx, (head[0], head[1] + off*.2), (20, head[1] + off), rnd, w, col, 1.0, 2 if s == 0 else 0, .3)
        jb.plasma(fx, head, 7, i*3, rnd)
        for _ in range(9):
            q = rnd.random()
            fx.dot((20 + 66*q, head[1] + rnd.uniform(-12, 12)), rnd.uniform(.5, 1.3), jb.ICE, q)
    return light(128, 72, draw)

def hit_frame(i, n=6):
    rnd = random.Random(i*29 + 1)
    return light(150, 150, lambda fx: jb.impact(fx, (75, 75), i/n, rnd))

if __name__ == '__main__':
    src = j.load(sys.argv[1]); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
    for kind, n in (('idle', 16), ('charge', 8), ('fire', 6), ('hurt', 4), ('death', 8)):
        for i in range(n): body(src, i, n, kind).save(os.path.join(out, f'jelly_{kind}_{i:02d}.png'))
    for i in range(16): charge_fx(i).save(os.path.join(out, f'jelly_orbs_{i:02d}.png'))
    for i in range(6): bolt_frame(i).save(os.path.join(out, f'jelly_bolt_{i:02d}.png'))
    for i in range(6): hit_frame(i).save(os.path.join(out, f'jelly_hit_{i:02d}.png'))
    print('pivot', (j.OFF[0] + 70)/j.FW, 1 - (j.OFF[1] + 70)/j.FH)
