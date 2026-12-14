"""Bầy cá con bơi qua bơi lại trên nền Khu 1. Chạy: python fish.py <thư mục ra>"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw
import bg, detail

FRAMES, MS = 140, 80                     # một vòng 11 giây, lặp khít
TAIL = 8

def fish_sprite(kind, frame):
    """Cá quay sang phải, 96x56 (vẽ to rồi thu nhỏ cho mịn)."""
    back, belly, fin, stripe = {
        'silver': ((70, 122, 160), (214, 238, 244), (150, 205, 226), (46, 86, 128)),
        'gold':   ((206, 116, 34), (255, 226, 128), (242, 160, 54), (250, 250, 236)),
        'blue':   ((28, 78, 168), (108, 196, 244), (248, 208, 70), (16, 30, 66)),
        'far':    ((4, 12, 20), (4, 12, 20), (4, 12, 20), (4, 12, 20)),     # bóng đen, chỉ làm nền
    }[kind]
    W, H = 384, 224
    wag = math.sin(math.tau*frame/TAIL)
    im = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(im)
    tx, ty = 96, 112 + wag*10
    d.polygon([(tx + 26, ty), (26, ty - 58 + wag*30), (58, ty + wag*12), (26, ty + 58 + wag*30)], fill=fin + (235,))
    d.polygon([(150, 66), (232, 26 + wag*6), (262, 66)], fill=fin + (235,))
    d.polygon([(178, 158), (214, 192 - wag*6), (246, 156)], fill=fin + (235,))
    body = Image.new('L', (W, H)); e = ImageDraw.Draw(body)
    pts = []
    for i in range(41):                     # lưng rồi bụng, thân hơi uốn theo đuôi
        u = i/40; x = tx + u*262; h = 56*math.sin(math.pi*min(1, u*.86 + .1))**.8
        pts.append((x, 112 + wag*10*(1 - u)**2, max(9, h)))
    e.polygon([(x, y - h) for x, y, h in pts] + [(x, y + h) for x, y, h in pts[::-1]], fill=255)
    yy = np.clip((np.arange(H) - 62)/100, 0, 1)[:, None, None]
    grad = np.array(back, np.float32) + (np.array(belly, np.float32) - np.array(back, np.float32))*yy
    grad = np.repeat(grad, W, axis=1)
    skin = Image.fromarray(grad.astype(np.uint8), 'RGB').convert('RGBA'); s = ImageDraw.Draw(skin)
    if kind == 'gold':
        for x in (170, 236): s.line([x + 14, 46, x - 6, 180], fill=stripe + (255,), width=20)
    elif kind != 'far':
        s.line([(tx + 20, 112 + wag*8), (tx + 130, 104), (330, 108)], fill=stripe + (255,), width=10)
    if kind != 'far':
        for row in range(4):                # vảy
            for col in range(8):
                x, y = 138 + col*24 + (row % 2)*12, 76 + row*22
                s.arc([x, y, x + 22, y + 24], 100, 260, fill=(255, 255, 255, 60), width=3)
        s.arc([266, 66, 318, 160], 100, 250, fill=(30, 40, 60, 170), width=6)
        s.ellipse([306, 84, 340, 118], fill=(250, 250, 250, 255)); s.ellipse([316, 92, 336, 112], fill=(8, 12, 20, 255))
        s.ellipse([323, 95, 329, 101], fill=(255, 255, 255, 255))
    skin.putalpha(body); im.alpha_composite(skin)
    if kind != 'far':
        d.polygon([(232, 124), (190, 158 + wag*10), (246, 146)], fill=fin + (210,))
    return im

SPRITES = {}
def sprite(kind, frame, length, face):
    """face: -1..1, âm là quay trái; gần 0 là đang quay đầu (thấy hẹp)."""
    w = max(3, int(length*abs(face))); h = int(length*224/384); frame %= TAIL
    key = (kind, frame, w, h, face < 0)
    if key not in SPRITES:
        base = SPRITES.setdefault((kind, frame), fish_sprite(kind, frame))
        im = base.resize((w, h), Image.LANCZOS)
        SPRITES[key] = im.transpose(Image.FLIP_LEFT_RIGHT) if face < 0 else im
    return SPRITES[key]

# Chỉ cá nhỏ ở xa (sau con tàu). Một bầy bơi hết sang phải, rồi bầy khác bơi ngược sang trái.
VIEW = 1229
# tên: (hướng, khung bắt đầu, số con, độ cao, tản ngang, tản dọc, dài cá, độ đậm)
SCHOOLS = {
    'qua_phai':  (1,   0, 42, 215, 110, 34, 17, .55),
    'qua_trai':  (-1, 70, 36, 285, 100, 30, 15, .48),
}
CROSS = 82                                # số khung để cả bầy đi hết màn hình

def draw_school(layer, name, t):
    way, start, n, cy, sx, sy, length, alpha = SCHOOLS[name]
    age = (t - start) % FRAMES
    if age >= CROSS: return
    r = random.Random(name)
    margin = sx*2.6 + 40                   # vào và ra hẳn ngoài khung, không hiện/biến giữa chừng
    head = -margin + (VIEW + margin*2)*age/CROSS
    for i in range(n):
        ox = max(-sx*2.4, min(sx*2.4, r.gauss(0, sx))); oy = r.gauss(0, sy*.75)
        size = length*r.uniform(.75, 1.2); beat = r.randrange(TAIL); wob = r.uniform(0, math.tau)
        x = head + ox + 8*math.sin(t*.16 + wob)
        if way < 0: x = VIEW - x
        y = cy + oy + 7*math.sin(t*.21 + wob) + 14*math.sin(age/CROSS*math.tau + ox/90)
        im = sprite('far', t + beat, size, way)
        im = im.copy(); im.putalpha(im.getchannel('A').point(lambda p: int(p*alpha)))
        px, py = int(x - im.width/2), int(y - im.height/2)
        if -im.width < px < VIEW:            # cá trượt dần qua mép, không hiện đột ngột
            layer.alpha_composite(im, (max(px, 0), py), (max(-px, 0), 0))

def window(layer, factor):
    x = int(400) % bg.W
    strip = Image.new('RGBA', (bg.W*2, bg.H)); strip.paste(layer, (0, 0)); strip.paste(layer, (bg.W, 0))
    return strip.crop((x, (bg.H - 691)//2, x + 1229, (bg.H - 691)//2 + 691))

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    detail.STATIC_FISH = False
    far, mid, near = (window(l, 0) for l in detail.build())
    diver = Image.open(sorted(__import__('glob').glob(bg.ART + 'Characters/PlayerBasicSuit/player_basic_swim_*.png'))[0]).convert('RGBA')
    diver = diver.resize((int(diver.width*64/180), int(diver.height*64/180)), Image.LANCZOS)
    frames = []
    for t in range(FRAMES):
        im = far.copy()
        for n in SCHOOLS: draw_school(im, n, t)
        im.alpha_composite(mid)
        im.alpha_composite(near); im.alpha_composite(diver, (300, 300 + int(4*math.sin(math.tau*3*t/FRAMES))))
        frames.append(im.convert('RGB').resize((983, 553), Image.LANCZOS))
    mix = Image.new('RGB', (983, 553*4))
    for i, t in enumerate((20, 55, 90, 125)): mix.paste(frames[t], (0, i*553))
    pal = mix.quantize(255)
    q = [f.quantize(palette=pal, dither=Image.NONE) for f in frames]
    q[0].save(os.path.join(out, 'fish_bg.gif'), save_all=True, append_images=q[1:], duration=MS, loop=0)
    mix.resize((mix.width//2, mix.height//2)).save(os.path.join(out, 'fish_strip.png'))
