"""Remove the LUDO watermark from one 722x704 frame (or a whole 6x6 sheet).
usage: wm_remove.py sheet.png mask.png out_dir [frame_index|all]"""
import numpy as np, cv2, sys, os, time
from PIL import Image

def extend_colors(rgb, valid, iters=40):
    """grow colours of valid pixels outward so the inpainter sees plausible neighbours"""
    out = rgb.astype(np.float32).copy(); v = valid.copy()
    k = np.ones((3, 3), np.uint8)
    for _ in range(iters):
        nv = cv2.dilate(v.astype(np.uint8), k).astype(bool)
        new = nv & ~v
        if not new.any(): break
        w = cv2.blur(v.astype(np.float32), (3, 3))
        s = cv2.blur(out * v[..., None], (3, 3))
        fill = s / np.maximum(w, 1e-4)[..., None]
        out[new] = fill[new]; v = nv
    return out

def clean_frame(fr, M):
    """fr: HxWx4 uint8, M: HxW bool watermark mask -> HxWx4 uint8 clean RGBA"""
    A = fr[..., 3]
    char = (A > 128) & ~M                       # certain character pixels
    # --- shape under the text ---
    af = char.astype(np.float32)
    known = (~M).astype(np.uint8) * 255
    # Telea on alpha (8 bit) restricted to the mask
    a8 = (char * 255).astype(np.uint8)
    shape = cv2.inpaint(a8, (M * 255).astype(np.uint8), 9, cv2.INPAINT_NS)
    shape = (shape > 127)
    shape = cv2.morphologyEx(shape.astype(np.uint8), cv2.MORPH_OPEN, np.ones((3, 3), np.uint8)).astype(bool)
    shape |= char
    # --- colour under the text ---
    rgb = fr[..., :3]
    ext = extend_colors(rgb, char, 45)
    near = cv2.dilate(shape.astype(np.uint8), np.ones((9, 9), np.uint8)).astype(bool)
    todo = M & near                             # pixels that really need new colour
    valid = (~todo).astype(np.uint8) * 255
    src = np.clip(ext, 0, 255).astype(np.uint8)
    # only the character's neighbourhood: crop for speed
    ys, xs = np.where(todo)
    y0, y1 = max(ys.min() - 24, 0), min(ys.max() + 25, src.shape[0])
    x0, x1 = max(xs.min() - 24, 0), min(xs.max() + 25, src.shape[1])
    dst = np.zeros_like(src[y0:y1, x0:x1])
    cv2.xphoto.inpaint(src[y0:y1, x0:x1], valid[y0:y1, x0:x1], dst, cv2.xphoto.INPAINT_FSR_FAST)
    res = src.copy(); res[y0:y1, x0:x1] = dst
    out = np.zeros(fr.shape, np.uint8)
    out[..., :3] = np.where(char[..., None], rgb, res)
    out[..., 3] = (shape * 255).astype(np.uint8)
    out[~shape, :3] = 0
    return out

if __name__ == '__main__':
    sheet, maskp, outd = sys.argv[1:4]
    which = sys.argv[4] if len(sys.argv) > 4 else '0'
    im = np.array(Image.open(sheet).convert('RGBA')); H, W = im.shape[:2]; cw, ch = W // 6, H // 6
    M = np.array(Image.open(maskp)) > 0
    os.makedirs(outd, exist_ok=True)
    idx = range(36) if which == 'all' else [int(which)]
    for i in idx:
        r, c = divmod(i, 6); t = time.time()
        fr = im[r*ch:(r+1)*ch, c*cw:(c+1)*cw]
        Image.fromarray(clean_frame(fr, M)).save(f'{outd}/f{i:02d}.png')
        print(i, round(time.time() - t, 1), 's', flush=True)
