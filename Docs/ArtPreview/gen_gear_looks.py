"""Ngoại hình theo trang bị (MEC-08): mỗi bộ giáp một bộ frame riêng (bơi + đi bộ trong trạm), súng tia mỗi bậc một hình.
Cùng mô hình giáp gen_suit.py, chỉ đổi bảng màu (giống icon giáp ở máy nâng cấp, gen_station_chars.ICON_PALETTES).
Giáp cơ bản dùng luôn frame gốc (PlayerBasicSuit, PlayerWalk) nên không xuất lại.

Chạy:  python Docs/ArtPreview/gen_gear_looks.py            (cần Pillow; ~5-8 phút)
Ra:    Assets/_Project/Art/Characters/PlayerArmor/<id giáp>/<id giáp>_<tên frame>.png
       Assets/_Project/Art/Weapons/weapon_gun_t2.png, weapon_gun_t3.png (cùng khung cắt với weapon_gun_basic -> cùng pivot)
Sau đó trong Unity chạy menu Invasion/B/8. Ngoại hình giáp & súng."""
import os, sys
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_suit as gs
FIN_LEG = gs.leg                       # chân vịt khi bơi (gen_station_chars đổi gs.leg thành giày khi import)
import gen_station_chars as sc
BOOT_LEG = gs.leg

ART = sc.ART
OUT_ARMOR = os.path.join(ART, 'Characters', 'PlayerArmor')
OUT_WEAPON = os.path.join(ART, 'Weapons')
PREVIEW = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gear_looks_preview.png')

# id giáp trong EquipmentConfig -> bảng màu (khớp icon giáp)
ARMORS = {'armor_oxygen': sc.ICON_PALETTES['scientist'], 'armor_dash': sc.ICON_PALETTES['engineer']}
SWIM = [a for a in gs.ANIMS]           # (tên, số frame, fps, hàm); frame tê liệt là hiệu ứng X-quang, dùng chung


def use(pal):
    sc.use(pal)
    gs.shape.__defaults__ = (pal['WHITE'],) + gs.shape.__defaults__[1:]


def save(im, folder, name):
    os.makedirs(folder, exist_ok=True)
    im.save(os.path.join(folder, name + '.png'))
    return im


def armor_frames(armor_id, pal):
    out = os.path.join(OUT_ARMOR, armor_id)
    use(pal)
    shown = []
    gs.leg = FIN_LEG
    for name, n, _, fn in SWIM:
        for i in range(n):
            f = fn(i)
            if isinstance(f, tuple):
                save(f[0], out, f'{armor_id}_{name}_{i:02d}')
                save(f[1], out, f'{armor_id}_{name}_arm_{i:02d}')
                f = f[0]
            else:
                save(f, out, f'{armor_id}_{name}_{i:02d}')
            if i == 0:
                shown.append(f)
        print(armor_id, name, flush=True)
    gs.leg = BOOT_LEG
    for i in range(8):
        f = save(sc.render(sc.walk_pose(i)), out, f'{armor_id}_walk_{i:02d}')
        if i == 0:
            shown.append(f)
    for i in range(4):
        save(sc.render(sc.stand_pose(i)), out, f'{armor_id}_stand_{i:02d}')
    for view, back_view in (('down', False), ('up', True)):
        for i in range(8):
            f = save(sc.player_front(i, 8, True, back_view), out, f'{armor_id}_walk_{view}_{i:02d}')
            if i == 0:
                shown.append(f)
        for i in range(4):
            save(sc.player_front(i, 4, False, back_view), out, f'{armor_id}_stand_{view}_{i:02d}')
    print(armor_id, 'walk', flush=True)
    use(sc.BASE)
    gs.leg = FIN_LEG
    return shown


# ---------------------------------------------------------------- súng theo bậc
GUN_GLOW = {2: ((60, 240, 190), (210, 255, 240)), 3: ((190, 110, 255), (240, 222, 255))}


def rifle_tier(t):
    """Bậc 2: thêm 1 nòng phụ dưới nòng chính, đèn xanh ngọc. Bậc 3: 2 nòng phụ + khối tụ năng lượng, đèn tím."""
    def draw():
        glow, glow_l = GUN_GLOW[t]
        gs.BLUE, gs.BLUE_L = glow, glow_l
        gs.halo.__defaults__ = (glow,)
        for k in range(t - 1):
            y, x0, x1 = 598 + k*32, 1240 + k*30, 1486 - k*12
            gs.shape([(x0, y), (x1, y), (x1 + 14, y + 14), (x1, y + 28), (x0, y + 28)], gs.STEEL, shade=12)
            gs.shape([(x1 - 40, y - 2), (x1 + 2, y - 2), (x1 + 14, y + 14), (x1 + 2, y + 30), (x1 - 40, y + 30)], gs.DARK, shade=8)
            gs.glow_line([(x0 + 30, y + 14), (x1 - 52, y + 14)], 8)
            gs.shape([(x0 + 60, y - 6), (x0 + 92, y - 6), (x0 + 92, y + 34), (x0 + 60, y + 34)], gs.DARK, line=7, shade=6)
        gs.rifle()
        if t >= 3:
            gs.shape([(1252, 510), (1340, 510), (1356, 532), (1246, 532)], gs.DARK, line=7, shade=8)
            gs.glow_line([(1266, 521), (1334, 521)], 9)
    return draw


def guns():
    basic, _ = gs.weapon_image(gs.rifle, gs.GRIP)
    gs.img = gs.blank(); gs.rifle(); full = gs.done()
    l, t, r, b = full.getbbox()
    box = (l - 3, t - 3, r + 3, b + 3)                       # đúng khung cắt của weapon_image -> cùng pivot
    out = [basic]
    for tier in (2, 3):
        gs.img = gs.blank()
        rifle_tier(tier)()
        full = gs.done()
        fb = full.getbbox()
        if fb[0] < box[0] or fb[1] < box[1] or fb[2] > box[2] or fb[3] > box[3]:
            print(f'CANH BAO: sung bac {tier} tran khung cat {fb} > {box}')
        out.append(save(full.crop(box), OUT_WEAPON, f'weapon_gun_t{tier}'))
    use(sc.BASE)
    return out


def preview(rows, gun_imgs):
    W, H = gs.FW // 2, gs.FH // 2
    cols = max(len(r) for r in rows)
    sheet = Image.new('RGBA', (W*cols, H*len(rows) + 120), (20, 46, 74, 255))
    for j, row in enumerate(rows):
        for i, f in enumerate(row):
            sheet.alpha_composite(f.resize((W, H), Image.LANCZOS), (i*W, j*H))
    x = 10
    for g in gun_imgs:
        sheet.alpha_composite(g, (x, H*len(rows) + (120 - g.height)//2))
        x += g.width + 30
    sheet.save(PREVIEW)


def main():
    only = sys.argv[1:]
    rows = []
    if not only or 'guns' in only:
        gun_imgs = guns()
        print('guns', flush=True)
    else:
        gun_imgs = []
    use(sc.BASE)
    gs.leg = FIN_LEG
    rows.append([gs.idle(0)])
    for armor_id, pal in ARMORS.items():
        if only and armor_id not in only:
            continue
        rows.append(armor_frames(armor_id, pal))
    preview(rows, gun_imgs)

    print('Xong: Art/Characters/PlayerArmor, Art/Weapons/weapon_gun_t2/t3')


if __name__ == '__main__':
    main()
