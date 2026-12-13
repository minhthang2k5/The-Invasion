"""Xuất sprite súng cá mập trắng. Chạy (cùng thư mục với greatwhite.py, fish2.py): python gun_export.py <file png ra>"""
import json, os, sys
from PIL import Image
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'greatwhite.py'), encoding='utf-8').read()
exec(src[:src.index('# ---------- render ----------')])
K, OX, OY = .2475, 824, 436
full = natural().resize((W, H), Image.LANCZOS).resize((round(W*K), round(H*K)), Image.LANCZOS)
l, t, r, b = full.getbbox()
l, t, r, b = max(0, l - 2), max(0, t - 2), min(full.width, r + 2), min(full.height, b + 2)
full.crop((l, t, r, b)).save(sys.argv[1])
gx, gy = (1062 - OX)*K, (620 - OY)*K                    # chỗ tay trước cầm súng
print(json.dumps(dict(w=r - l, h=b - t, pivot_x=(gx - l)/(r - l), pivot_y=1 - (gy - t)/(b - t),
                      muzzle_x=(1515 - 1062)*K/180, muzzle_y=-(584 - 620)*K/180)))
