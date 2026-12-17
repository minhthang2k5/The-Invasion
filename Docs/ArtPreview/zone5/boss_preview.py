"""Ghép thử đại sảnh boss theo vị trí camera. python boss_preview.py <thư mục layer> <thư mục ra>"""
import sys, os
from PIL import Image
L = sys.argv[1]; OUT = sys.argv[2]; os.makedirs(OUT, exist_ok=True)
load = lambda n: Image.open(os.path.join(L, n + '.png')).convert('RGBA')
wall, back, pil, thr, flr, run, fg, carpet = (load(n) for n in ('boss_wall', 'boss_backdrop', 'boss_pillars', 'boss_throne', 'boss_floor', 'boss_runes', 'boss_foreground', 'boss_carpet'))
VW, VH, TOP = 1280, 720, 100; CENTER = 1800

def paste(cv, im, x, y): cv.alpha_composite(im, (int(round(x)), int(round(y)))) if 0 <= x and x + im.width <= cv.width else _clip(cv, im, x, y)
def _clip(cv, im, x, y):
    big = Image.new('RGBA', (cv.width + 2 * im.width, cv.height + 2 * im.height), (0, 0, 0, 0)); big.alpha_composite(im, (int(round(x)) + im.width, int(round(y)) + im.height))
    cv.alpha_composite(big.crop((im.width, im.height, im.width + cv.width, im.height + cv.height)))

def frame(cam):
    cv = Image.new('RGBA', (VW, VH), (6, 16, 22, 255))
    sx = lambda wx: VW / 2 + wx - cam
    wc = CENTER + (cam - CENTER) * .94; k0 = int((cam - wc) // 760) - 3
    for k in range(k0, k0 + 7): paste(cv, wall, sx(wc + k * 760) - wall.width / 2, -TOP)
    paste(cv, back, sx(CENTER) - back.width / 2, -TOP)
    pc = CENTER + (cam - CENTER) * .55
    k0 = int((cam - pc) // 640) - 3
    for k in range(k0, k0 + 8): paste(cv, pil, sx(pc + 320 + k * 640) - pil.width / 2, -TOP)
    paste(cv, thr, sx(CENTER) - thr.width / 2, -TOP)
    # sàn
    x = -((cam - 0) % flr.width)
    for i in range(-1, VW // flr.width + 2): paste(cv, flr, (i * flr.width - (cam % flr.width)), 612)
    paste(cv, run, sx(CENTER) - run.width / 2, 612 + 4)
    paste(cv, carpet, sx(CENTER) - carpet.width / 2, 640)
    fc = (cam - CENTER) * -.55   # tiền cảnh dịch ngược
    fx = 640 + (CENTER - cam) - (cam - CENTER) * .55
    k0 = int((cam - CENTER) // 1500) - 2
    for k in range(k0, k0 + 5): paste(cv, fg, sx(CENTER + (cam - CENTER) * -.55 + (k - .5) * 1500) + 0 - 0, -TOP)
    return cv.convert('RGB')

for name, cam in (('trai', 700), ('giua', 1800), ('phai', 2900)):
    frame(cam).save(os.path.join(OUT, f'boss_{name}.png'))
