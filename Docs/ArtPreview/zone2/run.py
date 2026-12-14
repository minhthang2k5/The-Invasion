import sys, time
import sdf
from statues import STATUES
scale = float(sys.argv[1])
for name in sys.argv[2:]:
    s = STATUES[name]; t = time.time()
    w, h = s['size']
    im = sdf.render(s['scene'], int(w*scale), int(h*scale), scale, center=s['center'], yaw=s['yaw'], pitch=s['pitch'], stone=s['stone'], seed=s['seed'])
    im.save(f'{name}.png'); print(name, im.size, round(time.time() - t), 's', im.getbbox())
