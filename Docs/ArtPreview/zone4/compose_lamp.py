"""Đèn chùm pha lê dùng chung cho nền (có xích) và bẫy. python compose_lamp.py <Zone4 dir>"""
import sys, math
from PIL import Image
import chand_bg

OUT = sys.argv[1]; Y0 = 114          # lamp đặt cách đỉnh ảnh nền Y0 px
lamp = Image.open(__file__.replace('compose_lamp.py', 'crystal_lamp_src.png')).convert('RGBA')
lamp.save(OUT + '/crystal_lamp.png')
chain = chand_bg.make().crop((140, 0, 220, 156))
bg = Image.new('RGBA', (400, 440), (0, 0, 0, 0))
bg.alpha_composite(lamp, (0, Y0)); bg.alpha_composite(chain, (160, 0))
bg.save(OUT + '/hall_chandelier.png')
# vị trí nến (tâm, px từ đỉnh ảnh, lệch x so với tâm) để dựng halo
cy = 64; tiers = [(cy - 8, 34, 5.5, 5), (cy + 8, 56, 8, 7)]
for ty, rad, ry, n in tiers:
    for k in range(n + 1):
        fx = -rad + 2 * rad * k / n; fy = ty - ry * math.sqrt(max(0, 1 - (fx / rad) ** 2))
        print(f'{fx * 2:.1f},{Y0 + 2 * (fy - 4.5):.1f}')
