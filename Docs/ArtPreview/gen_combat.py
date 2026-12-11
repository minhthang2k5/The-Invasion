"""Đạn, hiệu ứng trúng, bia tập (cùng nét với giáp). Chạy: python gen_combat.py <thư mục Art>"""
import math, os, sys
from PIL import Image
import gen_suit as g

cx, cy = g.PIVOT

def render(draw):
    """Vẽ quanh tâm khung rồi cắt đối xứng, pivot giữa ảnh."""
    g.img = g.blank()
    draw()
    full = g.done()
    l, t, r, b = full.getbbox()
    hw = max(g.FW/2 - l, r - g.FW/2) + 3
    hh = max(g.FH/2 - t, b - g.FH/2) + 3
    return full.crop((int(g.FW/2 - hw), int(g.FH/2 - hh), int(g.FW/2 + hw), int(g.FH/2 + hh)))

def bullet():                                   # tia plasma bay sang phải
    g.halo([(cx-150, cy), (cx+120, cy)], 120, 200, (30, 120, 255))
    for k, col in ((1.0, (40, 160, 255)), (.62, (160, 230, 255)), (.3, (255, 255, 255))):
        g.flat([(cx-250*k, cy), (cx+20, cy-48*k), (cx+110*k+30, cy-30*k), (cx+150*k+30, cy),
                (cx+110*k+30, cy+30*k), (cx+20, cy+48*k)], col)

def impact():
    g.halo([(cx-40, cy), (cx+40, cy)], 300, 210)
    star = []
    for i in range(16):
        r = (330 if i % 4 == 0 else 230) if i % 2 == 0 else 90
        star.append((cx + r*math.cos(i*math.tau/16), cy + r*math.sin(i*math.tau/16)))
    g.flat(star, (110, 205, 255))
    g.flat([(cx + (x-cx)*.55, cy + (y-cy)*.55) for x, y in star], (240, 252, 255))

def dummy():                                    # phao tập bắn
    g.shape([(cx-40, cy+330), (cx+40, cy+330), (cx+22, cy+520), (cx-22, cy+520)], g.DARK)
    g.shape(g.circle((cx, cy+540), 70), g.STEEL)
    g.shape([(cx-300, cy-300), (cx-390, cy-420), (cx-200, cy-380)], g.STEEL, shade=14)
    g.shape([(cx+300, cy-300), (cx+390, cy-420), (cx+200, cy-380)], g.STEEL, shade=14)
    g.shape(g.circle((cx, cy-30), 420), g.STEEL, line=14, shade=60)
    orange = ((236, 120, 44), (168, 76, 30), (255, 182, 100))
    for r, col in ((330, g.WHITE), (250, orange), (170, g.WHITE), (90, orange)):
        g.shape(g.circle((cx, cy-30), r), col, line=8, shade=24)
    for a in range(6):
        t = a*math.tau/6 + .5
        g.shape(g.circle((cx + 375*math.cos(t), cy-30 + 375*math.sin(t)), 24), g.WHITE, line=6, shade=8)

if __name__ == '__main__':
    out = os.path.join(sys.argv[1], 'Combat')
    os.makedirs(out, exist_ok=True)
    for name, fn in (('bullet_basic', bullet), ('impact_basic', impact), ('training_dummy', dummy)):
        render(fn).save(os.path.join(out, name + '.png'))
