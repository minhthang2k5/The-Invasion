"""Ngoại hình theo trang bị (MEC-08): mỗi bộ giáp một bộ frame riêng (bơi + đi bộ trong trạm), súng tia mỗi bậc một hình.
Cùng mô hình giáp gen_suit.py, chỉ đổi bảng màu (giống icon giáp ở máy nâng cấp, gen_station_chars.ICON_PALETTES).
Giáp cơ bản dùng luôn frame gốc (PlayerBasicSuit, PlayerWalk) nên không xuất lại.

Chạy:  python Docs/ArtPreview/gen_gear_looks.py            (cần Pillow; ~5-8 phút)
Ra:    Assets/_Project/Art/Characters/PlayerArmor/<id giáp>/<id giáp>_<tên frame>.png
       Assets/_Project/Art/Weapons/weapon_gun_t2.png, weapon_gun_t3.png (súng cá mập bậc 2/3, cùng khung với weapon_gun_shark -> cùng pivot)
       Assets/_Project/Art/UI/Station/gun_icon_t1..t3.png (icon máy nâng cấp theo bậc)
       Assets/_Project/Art/Combat/bullet_t2/t3, impact_t2/t3.png (đạn màu theo bậc)
       Assets/_Project/Art/Weapons/muzzle_flash_t2/t3.png (chớp đầu nòng màu theo bậc)
       Assets/_Project/Art/UI/hud_helmet_<id giáp>.png (mũ ở đồng hồ máu HUD)
       Chỉ súng:  python Docs/ArtPreview/gen_gear_looks.py guns   ·   chỉ mũ HUD:  ... hud
Sau đó trong Unity chạy menu Invasion/B/8. Ngoại hình giáp & súng."""
import os, sys
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_suit as gs
FIN_LEG = gs.leg                       # chân vịt khi bơi (gen_station_chars đổi gs.leg thành giày khi import)
import gen_station_chars as sc
import gear_details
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
    with gear_details.Gear(armor_id):          # chi tiết riêng của giáp (bình khí / động cơ đẩy...), không chỉ đổi màu
        return _armor_frames(armor_id, pal)


def _armor_frames(armor_id, pal):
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
# Súng cơ bản trong game là súng cá mập trắng (weapon_gun_shark.png, GunBasic.sprite) -> bậc 2/3 vẽ chồng lên chính hình đó
# (shark_tiers.py), cùng khung nên cùng pivot tay cầm và đầu nòng.
import shark_tiers


def guns():
    out = [shark_tiers.tier_image(1)]
    for tier in (2, 3):
        out.append(save(shark_tiers.tier_image(tier), OUT_WEAPON, f'weapon_gun_t{tier}'))
    return out


OUT_COMBAT = os.path.join(ART, 'Combat')
OUT_UI = sc.OUT_UI
BULLET_HUE = {2: 163, 3: 273}            # độ màu của đạn/tia theo bậc: 2 xanh ngọc, 3 tím (khớp đèn trên súng)


def recolor(im, hue):
    """Đổi sắc (giữ độ sáng, độ bão hòa, alpha) – đạn/tia nổ gốc màu xanh dương -> màu của bậc súng."""
    im = im.convert('RGBA')
    a = im.getchannel('A')
    h, s_, v = im.convert('RGB').convert('HSV').split()
    h = h.point(lambda _: int(hue / 360 * 255))
    out = Image.merge('HSV', (h, s_, v)).convert('RGB').convert('RGBA')
    out.putalpha(a)
    return out


def gun_icon(tier):
    """Icon máy nâng cấp cho từng bậc: súng cá mập bậc đó + số tia = số tia bậc đó, cùng màu đèn."""
    return save(shark_tiers.icon(tier), OUT_UI, f'gun_icon_t{tier}')


def tier_extras():
    """Icon súng 3 bậc + đạn/tia nổ màu theo bậc (bullet_t2/t3, impact_t2/t3 – cùng khung với bản gốc)."""
    out = [gun_icon(t) for t in (1, 2, 3)]
    for tier, hue in BULLET_HUE.items():
        for kind in ('bullet', 'impact'):
            src = Image.open(os.path.join(OUT_COMBAT, f'{kind}_basic.png'))
            out.append(save(recolor(src, hue), OUT_COMBAT, f'{kind}_t{tier}'))
        # chớp lửa đầu nòng: cùng khung với muzzle_flash -> cùng pivot
        src = Image.open(os.path.join(OUT_WEAPON, 'muzzle_flash.png'))
        out.append(save(recolor(src, hue), OUT_WEAPON, f'muzzle_flash_t{tier}'))
    return out


OUT_HUD = os.path.join(ART, 'UI')


def hud_helmets():
    """Mũ ở đồng hồ máu HUD (góc trái) cho từng giáp – cùng cách vẽ hud_helmet.png của gen_hud.py, đổi bảng màu."""
    out = []
    for armor_id, pal in ARMORS.items():
        use(pal)
        gs.img = gs.blank()
        with gear_details.Gear(armor_id):
            gs.head()
        h = gs.img.crop(gs.img.getbbox())
        out.append(save(h.resize((180, round(180*h.height/h.width)), Image.LANCZOS), OUT_HUD, f'hud_helmet_{armor_id}'))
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
        gun_imgs = guns() + tier_extras()
        print('guns', flush=True)
    else:
        gun_imgs = []
    if not only or 'hud' in only:
        gun_imgs += hud_helmets()
    use(sc.BASE)
    gs.leg = FIN_LEG
    rows.append([gs.idle(0)])
    for armor_id, pal in ARMORS.items():
        if only and armor_id not in only:
            continue
        rows.append(armor_frames(armor_id, pal))
    if not only:                       # chạy một phần thì không ghi đè ảnh xem trước đầy đủ
        preview(rows, gun_imgs)

    print('Xong: Art/Characters/PlayerArmor, Art/Weapons/weapon_gun_t2/t3')


if __name__ == '__main__':
    main()
