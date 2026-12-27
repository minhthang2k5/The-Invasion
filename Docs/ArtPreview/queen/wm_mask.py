"""Build the LUDO watermark mask (identical in every 722x704 cell)."""
import numpy as np, cv2, sys
from PIL import Image
SRC = sys.argv[1]; OUT = sys.argv[2]
im = np.array(Image.open(SRC).convert('RGBA')).astype(np.int16)
H, W = im.shape[:2]; cw, ch = W//6, H//6
cells = np.stack([im[r*ch:(r+1)*ch, c*cw:(c+1)*cw] for r in range(6) for c in range(6)])  # 36,h,w,4
A = cells[..., 3]
R, G, B = cells[..., 0], cells[..., 1], cells[..., 2]
# text pixel: opaque and purple (B high, G low, R mid) -- stricter than the wash
txt = (A > 128) & (B > 215) & (G < 95) & (R < 150) & (R > 80) & (B - G > 140)
frac = txt.mean(0)                      # fraction of frames in which pixel looks like text
mask = (frac > 0.5).astype(np.uint8)
print('text coverage', mask.mean())
# close small holes, then grow to eat antialiased edges
k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5))
mask = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, k)
mask = cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (7, 7)))
print('after dilate', mask.mean())
cv2.imwrite(OUT, mask * 255)
