"""Xuất frame cá mập kỹ năng. Chạy (cùng thư mục với shark.py, fish2.py): python shark_frames.py <thư mục ra>"""
import os, sys
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'shark.py'), encoding='utf-8').read()
exec(src[:src.index('rows = ((')])
os.makedirs(sys.argv[1], exist_ok=True)
for k in range(N):
    shark_rainbow(k).resize((W, H), Image.LANCZOS).save(os.path.join(sys.argv[1], f'skill_shark_{k:02d}.png'))
