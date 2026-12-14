"""Tách ảnh cua trong GDD thành thân, 2 càng, 6 chân (mỗi điểm ảnh thuộc đúng 1 phần)."""
import sys
import numpy as np
from PIL import Image, ImageDraw

# Đa giác theo tọa độ ảnh gốc 261x174
POLY = {
 'claw_big':  [(15,0),(130,0),(130,30),(118,40),(105,62),(92,74),(84,80),(78,92),(68,99),(45,101),(28,98),(15,85)],
 'claw_small':[(186,15),(261,15),(261,135),(232,145),(220,135),(208,124),(200,112),(196,100),(205,90),(188,62)],
 'leg_a': [(36,98),(48,100),(50,115),(40,125),(30,140),(18,162),(6,162),(8,140),(18,118),(26,105)],
 'leg_b': [(60,100),(80,97),(80,108),(70,122),(58,134),(53,145),(52,164),(40,164),(40,130),(46,118),(55,105)],
 'leg_c': [(80,108),(98,104),(108,120),(104,142),(98,150),(100,170),(84,170),(78,130),(78,118)],
 'leg_d': [(136,133),(154,133),(156,148),(148,160),(138,160),(138,146)],
 'leg_e': [(160,126),(178,120),(186,130),(198,142),(196,160),(184,160),(180,146),(168,138),(160,133)],
 'leg_f': [(180,104),(202,98),(214,112),(212,126),(218,138),(226,150),(226,170),(214,170),(200,148),(186,134),(176,128),(178,112)],
}
# khớp xoay của từng phần (nối vào thân)
PIVOT = {'claw_big':(80,94),'claw_small':(202,112),'leg_a':(44,102),'leg_b':(72,102),
         'leg_c':(92,110),'leg_d':(146,134),'leg_e':(166,126),'leg_f':(188,110)}
ORDER = ['leg_d','leg_a','leg_b','leg_c','leg_e','leg_f','claw_small','claw_big']

def split(path):
    src = np.array(Image.open(path).convert('RGBA'))
    h, w = src.shape[:2]
    owner = np.zeros((h, w), np.int32)
    for i, n in enumerate(ORDER, 1):
        m = Image.new('L', (w, h), 0); ImageDraw.Draw(m).polygon(POLY[n], fill=1)
        owner[(np.array(m) == 1) & (owner == 0)] = i
    body = (owner == 0) & (src[..., 3] > 0)
    seen = np.zeros_like(body); comps = []
    for y, x in zip(*np.nonzero(body)):
        if seen[y, x]: continue
        st, c = [(y, x)], []; seen[y, x] = True
        while st:
            cy, cx = st.pop(); c.append((cy, cx))
            for ny in range(max(0, cy-1), min(h, cy+2)):
                for nx in range(max(0, cx-1), min(w, cx+2)):
                    if body[ny, nx] and not seen[ny, nx]: seen[ny, nx] = True; st.append((ny, nx))
        comps.append(c)
    comps.sort(key=len, reverse=True)
    py, px = np.nonzero((owner > 0) & (src[..., 3] > 0))
    for c in comps[1:]:
        cy, cx = c[0]; k = np.argmin((py-cy)**2 + (px-cx)**2)
        for q in c: owner[q] = owner[py[k], px[k]]
    parts = {}
    for i, n in enumerate(['body'] + ORDER):
        p = src.copy(); p[owner != i] = 0; parts[n] = p
    return parts

if __name__ == '__main__':
    parts = split(sys.argv[1])
    W = Image.new('RGBA', (261*3*3, 174*4*3), (40,60,80,255)); d = ImageDraw.Draw(W)
    for k, (n, p) in enumerate(parts.items()):
        im = Image.fromarray(p).resize((783, 522), Image.NEAREST)
        x, y = (k%3)*783, (k//3)*522
        W.alpha_composite(im, (x, y)); d.text((x+6, y+6), n, fill='white')
    W.resize((W.width*2//3, W.height*2//3)).save('parts.png')
