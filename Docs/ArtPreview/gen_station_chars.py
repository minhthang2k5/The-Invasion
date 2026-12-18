"""Nhân vật bên trong trạm (UI-BASE-01): dùng ĐÚNG mô hình giáp của gen_suit.py, đứng thẳng, chân vịt đổi thành giày.
- Người chơi: đi bộ 8 frame, đứng 4 frame, cho 3 hướng: nghiêng (trái/phải lật), trực diện (đi xuống S), sau lưng (đi lên W)  -> Art/Characters/PlayerWalk
- 4 nhân viên trạm (kỹ sư, thợ máy, bác sĩ nam, bác sĩ nữ), cùng nét vẽ/viền/đổ bóng với giáp -> Art/Characters/StationNpc
- Icon giáp/súng cho máy nâng cấp (vẽ lại từ chính bộ giáp)                              -> Art/UI/Station
Chạy:  python Docs/ArtPreview/gen_station_chars.py        (cần Pillow, numpy)"""
import math, os, sys
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_suit as gs

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
ART = os.path.join(ROOT, 'Assets', '_Project', 'Art')
OUT_PLAYER = os.path.join(ART, 'Characters', 'PlayerWalk')
OUT_NPC = os.path.join(ART, 'Characters', 'StationNpc')
OUT_UI = os.path.join(ART, 'UI', 'Station')

TILT = -88                    # gần thẳng đứng, hơi chúi về trước
GROUND = 1040                 # y (đơn vị mô hình) của đế giày khi đứng trên sàn


# ---------------------------------------------------------------- giày thay chân vịt
def boot_leg(hip, thigh, knee_a, foot, back):
    white, steel = (gs.WHITE_B, gs.STEEL_B) if back else (gs.WHITE, gs.STEEL)
    knee = gs.pt(hip, thigh, 200)
    ankle = gs.pt(knee, knee_a, 188)
    toe = gs.pt(ankle, foot, 150)
    F = gs.local(ankle, toe)
    gs.shape([F(-.3, -30), F(.3, -46), F(.95, -10), F(1.05, 40), F(-.35, 44)], steel, shade=18)       # đế
    gs.shape([F(-.2, -24), F(.3, -38), F(.85, -6), F(.8, 14), F(-.15, 14)], white, line=6, shade=12)  # mũi giày
    gs.glow_line([F(-.05, 0), F(.6, -6)], 10)
    gs.shape(gs.tube(hip, knee, 48, 36), gs.DARK)
    A = gs.local(hip, knee)
    gs.shape([A(0, -44), A(.34, -70), A(.86, -48), A(.94, -6), A(.86, 40), A(.4, 56), A(.06, 46)], white, shade=32)
    gs.flat([A(.1, 16), A(.82, 10), A(.78, 34), A(.4, 46), A(.12, 38)], steel[0])
    gs.stroke([A(.2, -26), A(.5, -42), A(.76, -28)], steel[1], 8)
    gs.shape(gs.tube(knee, ankle, 34, 28), gs.DARK)
    C = gs.local(knee, ankle)
    gs.shape([C(.04, -34), C(.46, -60), C(1.04, -78), C(.94, -22), C(1.14, -2), C(1.0, 52), C(.46, 50), C(.06, 34)], white, shade=34)
    gs.flat([C(.3, 10), C(.92, 6), C(.94, 40), C(.48, 40)], steel[0])
    gs.glow_line([C(.2, -12), C(.5, -24), C(.72, -34)], 12)
    B = gs.local(knee, hip)
    gs.shape([B(-.2, -8), B(-.06, -46), B(.2, -40), B(.3, -4), B(.18, 34), B(-.1, 32)], white, shade=20)
    gs.shape([B(-.12, -30), B(-.4, -54), B(.04, -48)], steel, line=7, shade=10)

gs.leg = boot_leg


# ---------------------------------------------------------------- bảng màu
BASE = {k: getattr(gs, k) for k in ('WHITE', 'WHITE_B', 'STEEL', 'STEEL_B', 'DARK', 'VISOR', 'CORE', 'BLUE', 'BLUE_L')}

def tri(c, k=0.6, l=1.14):
    return (c, tuple(int(v*k) for v in c), tuple(min(255, int(v*l + 14)) for v in c))

def back(c):
    return tuple(tuple(int(v*0.66) for v in x) for x in c)

def palette(plate, steel, glow, glow_l, visor=None, dark=None):
    return dict(WHITE=plate, WHITE_B=back(plate), STEEL=steel, STEEL_B=back(steel),
                DARK=dark or BASE['DARK'], VISOR=visor or BASE['VISOR'],
                CORE=tri(glow, .55, 1.0)[:2] + (glow_l,), BLUE=glow, BLUE_L=glow_l)

PALETTES = {
    'player': BASE,
}
# Màu giáp phụ chỉ dùng cho icon giáp ở máy nâng cấp.
ICON_PALETTES = {
    'engineer': palette(tri((240, 156, 62), .62, 1.08), tri((84, 92, 110)), (255, 196, 40), (255, 244, 190),
                        visor=((52, 40, 30), (28, 20, 14), (120, 92, 60))),
    'scientist': palette(((236, 242, 246), (150, 170, 180), (255, 255, 255)), tri((96, 136, 146)), (40, 226, 196), (200, 255, 244),
                         visor=((24, 62, 66), (12, 34, 38), (60, 130, 130))),
    'guard': palette(tri((70, 88, 130), .6, 1.3), tri((44, 52, 74), .6, 1.5), (255, 70, 66), (255, 210, 200),
                     visor=((60, 20, 26), (34, 10, 14), (130, 50, 60))),
}

def use(pal):
    for k, v in pal.items():
        setattr(gs, k, v)
    gs.halo.__defaults__ = (pal['BLUE'],)


# ---------------------------------------------------------------- tư thế
def hips(pose):
    with gs.At(gs.PIVOT, pose['tilt'], (0, pose.get('bob', 0)*13)):
        return gs.T((728, 510)), gs.T((755, 462))

def sole(hip, leg):
    thigh, knee_a, foot = leg
    ankle = gs.pt(gs.pt(hip, thigh, 200), knee_a, 188)
    return ankle[1] + 44*math.cos(math.radians(foot))

def grounded(pose):
    """Đặt bob sao cho chân thấp nhất chạm GROUND."""
    pose['bob'] = 0
    hf, hb = hips(pose)
    low = max(sole(hf, pose['leg_f']), sole(hb, pose['leg_b']))
    pose['bob'] = (GROUND - low)/13
    return pose

def leg_at(p):
    thigh = 90 - 27*math.sin(p)
    swing = max(0.0, math.cos(p))                 # chân đang đưa ra trước thì gập gối
    return (thigh, thigh + 6 + 46*swing, -6 - 14*swing)

def walk_pose(i, n=8):
    p = math.tau*i/n
    s = math.sin(p)
    return grounded(dict(tilt=TILT - 2, head_ang=-TILT + 2 + 2*math.sin(2*p),
                         leg_f=leg_at(p), leg_b=leg_at(p + math.pi),
                         arm_f=(96 + 24*s, 76 + 28*s), arm_b=(92 - 24*s, 70 - 28*s)))

def stand_pose(i, n=4):
    s = math.sin(math.tau*i/n)
    return grounded(dict(tilt=TILT, head_ang=-TILT - 1.5*s, head=0.3*s,
                         leg_f=(84, 92, -3), leg_b=(97, 95, -3),
                         arm_f=(86 + 3*s, 66 + 4*s), arm_b=(100 - 3*s, 80 - 4*s)))

# ---------------------------------------------------------------- nhân viên trạm (người thường, cùng nét vẽ với giáp)
SKIN_A = ((242, 200, 166), (206, 152, 120), (255, 226, 200))
SKIN_B = ((204, 148, 110), (160, 104, 76), (230, 180, 144))
COAT = ((238, 244, 250), (168, 184, 206), (255, 255, 255))

PEOPLE = {
    'engineer': dict(skin=SKIN_A, suit=tri((236, 126, 38), .64, 1.1), shoe=tri((66, 56, 52), .6, 1.6), hand=tri((92, 98, 112), .6, 1.4),
                     hair=tri((84, 54, 36), .6, 1.4), hair_style='short', hat='hardhat', belt=True, stripe=(252, 238, 190)),
    'mechanic': dict(skin=SKIN_B, suit=tri((52, 104, 172), .6, 1.25), shoe=tri((50, 46, 50), .6, 1.7), hand=tri((70, 74, 86), .6, 1.5),
                     hair=tri((44, 30, 30), .6, 1.6), hair_style='ponytail', goggles=True, belt=True, stripe=(150, 222, 255)),
    'doctor': dict(skin=SKIN_A, coat=COAT, shirt=tri((60, 176, 176), .62, 1.15), pants=tri((44, 120, 132), .62, 1.25),
                   shoe=tri((226, 232, 242), .72, 1.05), hair=tri((70, 58, 54), .6, 1.4), hair_style='short', glasses=True, stetho=True),
    'medic': dict(skin=SKIN_B, coat=COAT, shirt=tri((178, 96, 170), .62, 1.15), pants=tri((112, 66, 140), .62, 1.3),
                  shoe=tri((226, 232, 242), .72, 1.05), hair=tri((34, 26, 30), .6, 1.9), hair_style='bun', tablet=True),
}

HIP = (852, 640)
SHOULDER = (852, 300)
HK, HC = 1.42, (870, 104)          # đầu to hơn (kiểu chibi nhẹ, hợp với mũ giáp to của nhân vật chính)

def hp(pts):
    return [(HC[0] + (x - 870)*HK, HC[1] + (y - 30)*HK) for x, y in pts]

def dk(c, k=.72):
    return tuple(tuple(int(v*k) for v in x) for x in c)

def h_leg(hip, thigh, knee_a, foot, c, back):
    pants = c.get('pants') or c['suit']
    shoe = c['shoe']
    if back:
        pants, shoe = dk(pants), dk(shoe)
    knee = gs.pt(hip, thigh, 190)
    ankle = gs.pt(knee, knee_a, 175)
    toe = gs.pt(ankle, foot, 130)
    gs.shape(gs.tube(hip, knee, 64, 56), pants, shade=20)
    gs.shape(gs.tube(knee, ankle, 56, 48), pants, shade=20)
    K = gs.local(knee, ankle)
    if c.get('stripe') and not back:
        gs.flat([K(.5, -50), K(.64, -50), K(.64, 50), K(.5, 50)], c['stripe'])
    gs.flat([K(.88, -50), K(1.0, -48), K(1.0, 48), K(.88, 50)], pants[1])                     # gấu quần
    F = gs.local(ankle, toe)
    gs.shape([F(-.55, -30), F(.2, -42), F(.8, -22), F(1.1, 14), F(1.04, 40), F(-.6, 40)], shoe, shade=12)
    gs.flat([F(-.58, 28), F(1.06, 28), F(1.02, 38), F(-.58, 38)], shoe[1])
    gs.stroke([F(.15, -36), F(.55, -24)], shoe[2], 6)

def h_arm(sh, upper, fore, c, back):
    sleeve = c.get('coat') or c['suit']
    hand = c.get('hand') or c['skin']
    if back:
        sleeve, hand = dk(sleeve), dk(hand)
    elbow = gs.pt(sh, upper, 165)
    wrist = gs.pt(elbow, fore, 140)
    gs.shape(gs.tube(sh, elbow, 58, 50), sleeve, shade=18)
    gs.shape(gs.tube(elbow, wrist, 50, 44), sleeve, shade=18)
    C = gs.local(elbow, wrist)
    gs.flat([C(.84, -44), C(.98, -44), C(.98, 44), C(.84, 44)], sleeve[1])                     # cổ tay áo
    H = gs.local(wrist, gs.pt(wrist, fore, 80))
    gs.shape([H(-.1, -40), H(.7, -38), H(1.12, -6), H(.95, 36), H(.05, 40)], hand, line=8, shade=10)
    gs.shape([H(.05, -38), H(.35, -60), H(.6, -50), H(.45, -30)], hand, line=7, shade=4)        # ngón cái
    gs.stroke([H(.6, -2), H(.98, 0)], hand[1], 6)
    return gs.pt(wrist, fore, 50)

def h_torso(c, sway):
    body = [(762, 290), (820, 254), (910, 254), (962, 300), (982, 430), (974, 560), (958, 660), (752, 664), (734, 560), (736, 380)]
    if c.get('coat'):
        coat, shirt = c['coat'], c['shirt']
        gs.shape([(744, 590), (970, 590), (990 + sway, 900), (730 - sway*.3, 900)], coat, shade=24)      # vạt áo blouse
        gs.stroke([(946, 620), (966 + sway*.8, 892)], coat[1], 7)
        gs.shape(body, coat, shade=34)
        gs.flat([(880, 262), (948, 290), (948, 470), (908, 370)], shirt[0])                               # áo trong
        gs.flat([(884, 262), (948, 290), (946, 300), (888, 274)], shirt[2])
        gs.shape([(874, 254), (900, 256), (914, 380), (896, 444), (876, 340)], coat, line=7, shade=6)       # ve áo
        gs.shape([(880, 620), (950, 616), (954, 694), (884, 698)], coat, line=7, shade=6)                 # túi áo
        gs.stroke([(898, 618), (900, 580)], (40, 120, 220), 7)
        gs.stroke([(918, 618), (920, 574)], (220, 70, 70), 7)
        gs.shape([(790, 350), (842, 346), (846, 412), (794, 416)], ((250, 252, 255), (200, 210, 225), (255, 255, 255)), line=6, shade=4)
        gs.flat([(796, 356), (838, 354), (838, 372), (796, 374)], (60, 140, 230))
        gs.flat([(802, 384), (832, 382), (832, 388), (802, 390)], (120, 130, 150))
        if c.get('stetho'):
            gs.stroke([(836, 256), (884, 316), (926, 384), (940, 452)], (58, 64, 80), 11)
            gs.stroke([(872, 252), (912, 300)], (58, 64, 80), 11)
            gs.shape(gs.circle((942, 470), 22), gs.STEEL, line=7, shade=6)
            gs.flat(gs.circle((938, 464), 7), (220, 232, 246))
    else:
        suit = c['suit']
        gs.shape(body, suit, shade=34)
        gs.shape([(818, 254), (912, 254), (900, 296), (862, 306), (826, 292)], dk(suit, .86), line=7, shade=4)   # cổ áo
        gs.stroke([(932, 306), (948, 580)], suit[1], 6)                                                          # khóa kéo
        gs.flat([(735, 440), (982, 436), (982, 472), (734, 476)], c['stripe'])                                    # dải phản quang
        gs.shape([(872, 336), (930, 334), (932, 384), (874, 388)], dk(suit, .8), line=6, shade=3)                 # bảng tên
        gs.flat([(880, 348), (922, 346), (922, 356), (880, 358)], c['stripe'])
        gs.stroke([(940, 308), (956, 340)], suit[2], 6)
    if c.get('belt'):
        gs.shape([(736, 586), (978, 578), (976, 628), (738, 638)], tri((84, 62, 44), .62, 1.4), line=8, shade=6)
        gs.shape([(934, 582), (972, 580), (972, 626), (934, 628)], gs.STEEL, line=6, shade=4)
        gs.shape([(744, 618), (822, 612), (830, 720), (756, 728)], tri((118, 86, 58), .62, 1.3), line=8, shade=12)  # túi đồ nghề
        gs.stroke([(756, 650), (826, 646)], tri((118, 86, 58))[1], 6)
        gs.shape(gs.tube((852, 630), (868, 776), 11, 11), gs.STEEL, line=6, shade=4)                                # cờ lê
        gs.shape([(850, 776), (888, 774), (890, 806), (876, 796), (862, 808), (848, 800)], gs.STEEL, line=6, shade=4)

def h_head(c):
    skin, hair = c['skin'], c['hair']
    gs.shape(gs.tube((852, 200), (852, 290), 44, 48), skin, shade=12)                                         # cổ
    style = c['hair_style']
    if style == 'ponytail':
        gs.shape(gs.tube(hp([(786, -10)])[0], hp([(724, 120)])[0], 40, 20), hair, shade=14)
        gs.shape(gs.circle(hp([(784, 0)])[0], 22), tri((236, 80, 90)), line=7, shade=4)
    if style == 'bun':
        gs.shape(gs.circle(hp([(790, -62)])[0], 60), hair, shade=16)
        gs.stroke(hp([(770, -40), (810, -50)]), hair[2], 7)
    gs.shape(hp([(800, -40), (850, -78), (915, -72), (948, -32), (956, 6), (980, 36), (984, 50), (958, 58), (962, 70),
                 (952, 80), (956, 96), (930, 118), (890, 128), (846, 116), (806, 92), (786, 40)]), skin, shade=18)
    gs.halo(hp([(912, 64), (920, 64)]), 34, 70, (255, 130, 120))                                              # má hồng
    eye = hp([(928, 22)])[0]
    gs.flat([(eye[0] + math.cos(a/16*math.tau)*11, eye[1] + math.sin(a/16*math.tau)*17) for a in range(16)], (36, 28, 40))
    gs.flat(gs.circle((eye[0] - 3, eye[1] - 7), 4.5), (255, 255, 255))
    gs.stroke(hp([(906, -4), (944, -6)]), hair[1], 11)                                                        # lông mày
    gs.stroke(hp([(938, 88), (952, 85)]), (176, 92, 92), 7)                                                   # miệng
    gs.shape(gs.circle(hp([(852, 34)])[0], 32), skin, line=7, shade=6)                                         # tai
    gs.stroke(hp([(846, 22), (852, 44)]), skin[1], 7)
    gs.shape(hp([(950, -30), (930, -72), (870, -94), (806, -76), (774, -20), (778, 50), (804, 92), (826, 78), (822, 30),
                 (846, 0), (884, -24), (928, -20)]), hair, shade=18)                                         # tóc
    gs.stroke(hp([(820, -70), (880, -80)]), hair[2], 8)
    if c.get('glasses'):
        gs.stroke(hp([(908, 8), (948, 6), (950, 38), (910, 40), (908, 8)]), (40, 44, 60), 7)
        gs.stroke(hp([(908, 18), (866, 22)]), (40, 44, 60), 7)
        gs.halo(hp([(918, 16), (940, 30)]), 20, 70, (190, 230, 255))
    if c.get('hat') == 'hardhat':
        gs.shape(hp([(786, -22), (796, -86), (856, -122), (930, -110), (964, -64), (1004, -48), (1006, -30), (782, -18)]),
                 tri((250, 204, 44), .7, 1.08), shade=20)
        gs.stroke(hp([(812, -84), (948, -76)]), (200, 150, 20), 9)
        gs.shape(hp([(958, -74), (988, -72), (990, -48), (960, -48)]), gs.STEEL, line=7, shade=4)
        gs.halo(hp([(994, -60), (1000, -60)]), 60, 170, (180, 240, 255))
    if c.get('goggles'):
        gs.stroke(hp([(788, -30), (944, -40)]), (40, 40, 48), 20)
        gs.shape(hp([(912, -62), (958, -64), (962, -22), (914, -20)]), tri((90, 210, 255), .55, 1.2), line=7, shade=6)
        gs.stroke(hp([(920, -52), (934, -56)]), (255, 255, 255), 6)

def person(c, legs_f, legs_b, arm_f, arm_b, sway=0, breath=0):
    """Vẽ một nhân viên trạm (quay phải); legs = (đùi, cẳng, bàn chân) theo góc gen_suit."""
    def sole(leg):
        k = gs.pt(HIP, leg[0], 190)
        a = gs.pt(k, leg[1], 175)
        return a[1] + 40
    bob = GROUND - max(sole(legs_f), sole(legs_b))
    gs.img = gs.blank()
    with gs.At(d=(0, bob)):
        h_arm(SHOULDER, *arm_b, c, True)
        h_leg(HIP, *legs_b, c, True)
        h_leg(HIP, *legs_f, c, False)
        with gs.At(d=(0, breath)):
            h_torso(c, sway)
            h_head(c)
            hand = h_arm(SHOULDER, *arm_f, c, False)
            if c.get('tablet'):
                x, y = hand
                gs.shape([(x - 10, y - 70), (x + 48, y - 64), (x + 40, y + 30), (x - 18, y + 24)], gs.DARK, line=6, shade=4)
                gs.flat([(x - 2, y - 58), (x + 38, y - 54), (x + 32, y + 18), (x - 8, y + 14)], (90, 210, 255))
    return gs.done()

def person_walk(c, i, n=8):
    p = math.tau*i/n
    s = math.sin(p)
    def leg(q):
        sw = max(0.0, math.cos(q))
        th = 90 - 24*math.sin(q)
        return (th, th + 4 + 42*sw, -12*sw)
    return person(c, leg(p), leg(p + math.pi), (92 + 22*s, 74 + 22*s), (92 - 22*s, 74 - 22*s), sway=-14*s, breath=0)

def person_idle(c, i, n=4):
    s = math.sin(math.tau*i/n)
    return person(c, (85, 90, 0), (96, 96, 0), (90 + 2*s, 76 + 3*s), (96 - 2*s, 84 - 3*s), sway=2*s, breath=4*s)



# ---------------------------------------------------------------- người chơi nhìn trực diện / sau lưng (đi xuống S / lên W)
CX = 850

class Shrink:
    """Thu nhỏ mọi điểm vẽ quanh tâm c (dùng cho đầu: giữ nguyên chỗ nối cổ)."""
    def __init__(self, c, k): self.c, self.k = c, k
    def __enter__(self):
        self.orig = gs.T
        orig, (cx, cy), k = self.orig, self.c, self.k
        gs.T = lambda p: orig((cx + (p[0] - cx)*k, cy + (p[1] - cy)*k))
    def __exit__(self, *a):
        gs.T = self.orig

def mx(pts):
    return [(2*CX - x, y) for x, y in pts]

def both(fn, pts, *a, **k):
    fn(pts, *a, **k)
    fn(mx(pts), *a, **k)

def fv_leg(hx, lift, fwd, back_view, side):
    """Chân nhìn thẳng: lift 0..1 = nhấc chân (đùi co ngắn lại), fwd = bàn chân lệch lên/xuống theo bước."""
    hip = (hx, 650)
    knee = (hx + side*6, 650 + 190*(1 - .3*lift) + fwd*.4)
    ankle = (hx + side*4, knee[1] + 180*(1 - .12*lift) + fwd*.6)
    white = gs.WHITE_B if back_view else gs.WHITE
    gs.shape(gs.tube(hip, knee, 54, 44), gs.DARK)
    gs.shape([(hip[0] - 60, hip[1] + 4), (hip[0] + 58, hip[1] + 4), (hip[0] + 60, hip[1] + 60), (knee[0] + 48, knee[1] - 30),
              (knee[0] - 46, knee[1] - 24), (hip[0] - 62, hip[1] + 64)], white, shade=26)
    gs.flat([(hip[0] - 10*side, hip[1] + 30), (hip[0] + 30*side, hip[1] + 30), (knee[0] + 30*side, knee[1] - 40), (knee[0] + 4*side, knee[1] - 40)][::side], gs.STEEL[0])
    gs.shape(gs.tube(knee, ankle, 42, 36), gs.DARK)
    gs.shape(gs.circle(knee, 34), gs.STEEL, line=8, shade=8)
    gs.shape([(knee[0] - 46, knee[1] + 20), (knee[0] + 46, knee[1] + 20), (ankle[0] + 42, ankle[1] - 30), (ankle[0] - 40, ankle[1] - 24)], white, shade=26)
    if not back_view:
        c = (knee[0] + (ankle[0] - knee[0])*.4, knee[1] + (ankle[1] - knee[1])*.4)                              # tấm sáng lục giác (tham khảo mẫu)
        hexa = [(c[0] + math.cos(a/6*math.tau + math.pi/6)*24, c[1] + math.sin(a/6*math.tau + math.pi/6)*30) for a in range(6)]
        gs.halo([(c[0], c[1] - 4), (c[0], c[1] + 4)], 60, 150)
        gs.shape(hexa, gs.DARK, line=6, shade=0)
        gs.shape([(c[0] + (x - c[0])*.66, c[1] + (y - c[1])*.66) for x, y in hexa], gs.CORE, line=3, shade=6)
    else:
        gs.flat([(knee[0] - 20, knee[1] + 50), (knee[0] + 20, knee[1] + 50), (ankle[0] + 14, ankle[1] - 50), (ankle[0] - 14, ankle[1] - 50)], gs.STEEL[0])
    ax, ay = ankle
    gs.shape([(ax - 50, ay - 18), (ax + 50, ay - 18), (ax + 56, ay + 30), (ax + 52, ay + 46), (ax - 52, ay + 46), (ax - 56, ay + 30)], gs.STEEL, shade=10)
    if not back_view:
        gs.shape([(ax - 38, ay - 6), (ax + 38, ay - 6), (ax + 42, ay + 24), (ax - 42, ay + 24)], gs.WHITE, line=6, shade=8)
        gs.glow_line([(ax - 18, ay + 10), (ax + 18, ay + 10)], 9)
    return ay + 46

def fv_arm(side, swing, back_view):
    sh = (CX + side*162, 392)
    elbow = (CX + side*186, 560 - swing*.3)
    hand = (CX + side*180, 700 - swing)
    gs.shape(gs.tube(sh, elbow, 44, 36), gs.DARK)
    U = gs.local(sh, elbow)
    gs.shape([U(.15, -42), U(.8, -36), U(.85, 34), U(.2, 44)], gs.WHITE, shade=22)
    gs.shape(gs.tube(elbow, hand, 36, 30), gs.DARK)
    A = gs.local(elbow, hand)
    gs.shape([A(-.05, -44), A(.85, -36), A(.9, 36), A(-.02, 44)], gs.WHITE_B if back_view else gs.WHITE, shade=28)
    if not back_view:
        gs.glow_line([A(.2, 18*side), A(.75, 16*side)], 11)
    gs.shape([(hand[0] - 34, hand[1] - 10), (hand[0] + 34, hand[1] - 10), (hand[0] + 36, hand[1] + 40), (hand[0] - 36, hand[1] + 40)], gs.STEEL, line=7, shade=10)

def fv_pauldron(side):
    pts = [(690, 340), (746, 316), (800, 344), (796, 412), (744, 440), (690, 420), (672, 380)]
    pts = pts if side < 0 else mx(pts)
    gs.shape(pts, gs.WHITE, line=9, shade=24)
    trim = [(684, 404), (744, 428), (796, 404), (794, 424), (744, 446), (684, 424)]
    gs.shape(trim if side < 0 else mx(trim), gs.STEEL, line=6, shade=6)
    gl = [(688, 372), (740, 340), (786, 352)]
    gs.glow_line(gl if side < 0 else mx(gl), 9)

def fv_fins():
    """Hai vây ba lô: như lúc nhìn nghiêng, vây chĩa xuống dọc lưng (không vểnh lên quá vai).
    Nhìn trước gần như khuất sau thân, chỉ ló mũi vây hai bên hông; nhìn sau thấy rõ trên lưng."""
    for side in (-1, 1):
        pts = [(818, 352), (744, 430), (690, 560), (712, 566), (770, 470), (826, 404)]
        pts = pts if side < 0 else mx(pts)
        gs.shape(pts, gs.STEEL_B, shade=14)
        gl = [(806, 384), (750, 456), (708, 548)]
        gs.glow_line(gl if side < 0 else mx(gl), 9)

def fv_crest():
    """Vây mũ cá mập nhìn thẳng (thấy cạnh mỏng của vây): cao tới đúng đỉnh vây lúc nhìn nghiêng.
    Vẽ ngoài Shrink của mũ (để không bị thu ngắn), gốc vây khuất sau mũ."""
    gs.shape([(814, 170), (886, 170), (894, 40), (880, -50), (856, -128), (834, -50), (808, 40)], gs.WHITE, shade=16)
    gs.flat([(858, -96), (872, -46), (886, 40), (880, 164), (858, 164)], gs.STEEL[0])
    gs.glow_line([(848, -84), (844, -10), (846, 120)], 10)

def fv_helmet(back_view):
    gs.shape([(728, 176), (750, 98), (800, 64), (900, 64), (950, 98), (972, 176), (966, 262), (930, 314), (770, 314), (734, 262)],
             gs.WHITE, line=10, shade=34)
    both(gs.shape, [(718, 186), (748, 170), (764, 232), (746, 270), (716, 252)], gs.STEEL, shade=10)            # tai nghe
    both(gs.glow_line, [(734, 196), (738, 244)], 10)
    if back_view:
        gs.flat([(800, 110), (900, 110), (912, 290), (788, 290)], gs.STEEL[0])
        gs.glow_line([(850, 126), (850, 280)], 12)
        both(gs.stroke, [(760, 230), (800, 290)], gs.STEEL[1], 8)
        return
    # kính chữ V (tham khảo mẫu): hai mắt sáng xếch, sống mũi tối ở giữa
    gs.shape([(748, 164), (850, 196), (952, 164), (958, 214), (910, 254), (850, 266), (790, 254), (742, 214)], gs.VISOR, line=8, shade=16)
    both(gs.halo, [(782, 210), (830, 226)], 40, 170)
    both(gs.stroke, [(780, 206), (832, 224)], gs.BLUE, 16)
    both(gs.stroke, [(788, 208), (826, 221)], gs.BLUE_L, 6)
    both(gs.stroke, [(770, 128), (796, 160)], gs.STEEL[1], 6)                                                     # nếp mặt mũ
    gs.shape([(790, 258), (910, 258), (898, 302), (802, 302)], gs.STEEL, line=7, shade=8)
    for k in range(4):
        gs.stroke([(818 + k*22, 270), (818 + k*22, 292)], gs.DARK[1], 8)

def fv_backpack():
    """Ba lô nhìn sau lưng (cùng bộ với lúc nhìn nghiêng): hai vây dài chĩa xuống tới ngang gối, vỏ trắng, hai bình khí,
    hai ống đẩy phát sáng ở đáy. Vẽ sau tay/vai vì ba lô là phần gần camera nhất."""
    for side in (-1, 1):
        # vây dài như lúc nhìn nghiêng: gốc ở hông ba lô, mũi chĩa xuống tới ngang đầu gối, hơi xoè ra ngoài
        pts = [(806, 400), (748, 440), (706, 560), (672, 720), (650, 850), (676, 846), (716, 720), (762, 560), (812, 470)]
        pts = pts if side < 0 else mx(pts)
        gs.shape(pts, gs.STEEL_B, shade=14)
        gs.shape([(p[0] + (12 if side < 0 else -12), p[1] + 8) for p in (pts[1:4] + [(pts[4][0], pts[4][1] - 30), (pts[6][0] - 6*side, pts[6][1]), pts[7]])],
                 gs.STEEL, line=0, shade=8)
        gl = [(792, 430), (740, 520), (706, 660), (676, 806)]
        gs.glow_line(gl if side < 0 else mx(gl), 9)
    gs.shape([(774, 350), (926, 350), (952, 398), (946, 566), (914, 598), (786, 598), (754, 566), (748, 398)], gs.WHITE, shade=34)
    gs.shape([(790, 372), (910, 372), (926, 410), (922, 540), (778, 540), (774, 410)], gs.STEEL, line=7, shade=12)
    for x in (790, 880):
        gs.shape([(x, 384), (x + 30, 384), (x + 34, 530), (x - 4, 530)], gs.DARK, line=7, shade=10)        # bình khí
        gs.glow_line([(x + 15, 400), (x + 15, 514)], 10)
    gs.shape([(828, 388), (872, 388), (874, 488), (826, 488)], gs.DARK, line=7, shade=4)                    # màn hình 3 vạch (tham khảo mẫu)
    for k in range(3):
        gs.halo([(836, 412 + k*28), (864, 412 + k*28)], 26, 140)
        gs.stroke([(836, 412 + k*28), (864, 412 + k*28)], gs.BLUE, 10)
        gs.stroke([(840, 412 + k*28), (860, 412 + k*28)], gs.BLUE_L, 4)
    gs.glow_line([(800, 556), (900, 556)], 10)
    for x in (806, 894):
        gs.shape(gs.circle((x, 600), 24), gs.DARK, shade=6)                                              # ống đẩy
        gs.halo([(x, 606), (x, 612)], 46, 150)
        gs.shape(gs.circle((x, 600), 12), gs.CORE, line=5, shade=2)


def fv_torso(back_view):
    gs.shape([(752, 330), (948, 330), (970, 470), (944, 648), (756, 648), (730, 470)], gs.DARK)
    if back_view:
        gs.shape([(764, 336), (936, 336), (954, 470), (930, 600), (770, 600), (746, 470)], gs.WHITE_B, shade=26)
    else:
        gs.shape([(766, 336), (934, 336), (958, 420), (922, 506), (778, 506), (742, 420)], gs.WHITE, shade=36)
        both(gs.glow_line, [(780, 366), (826, 380)], 11)
        both(gs.stroke, [(792, 352), (836, 410)], gs.WHITE[1], 6)                                                 # mép tấm ngực
        gs.shape([(CX - 16, 340), (CX + 16, 340), (CX + 12, 404), (CX - 12, 404)], gs.DARK, line=6, shade=0)
        gs.glow_line([(CX, 350), (CX, 396)], 12)
        hexa = [(CX + math.cos(a/6*math.tau)*40, 444 + math.sin(a/6*math.tau)*36) for a in range(6)]
        gs.halo([(CX - 4, 444), (CX + 4, 444)], 110, 200)
        gs.shape(hexa, gs.DARK, line=7, shade=0)
        gs.shape([(CX + (x - CX)*.72, 444 + (y - 444)*.72) for x, y in hexa], gs.CORE, line=4, shade=8)
        for k, w in enumerate((84, 76, 66)):
            gs.shape([(CX - w, 520 + k*34), (CX + w, 520 + k*34), (CX + w - 6, 546 + k*34), (CX - w + 6, 546 + k*34)], gs.STEEL, line=6, shade=6)
    gs.shape([(736, 616), (964, 616), (968, 660), (732, 660)], gs.STEEL, line=7, shade=6)
    if not back_view:
        gs.shape([(826, 614), (874, 614), (874, 658), (826, 658)], gs.DARK, line=6, shade=0)
        gs.glow_line([(838, 636), (862, 636)], 10)

# Khớp kích thước với dáng nghiêng: các mốc dọc đo trên khung đứng nghiêng (đổi sang đơn vị mô hình):
# đỉnh vây mũ ~ -15, đỉnh mũ 60, cằm mũ 318, hông 595, đế giày 1040. Bề ngang thu lại để vai ~ bằng
# chiều sâu thân + vai giáp nhìn nghiêng. Biến đổi làm trên tọa độ (sau dời/nhún), nên nét viền vẫn dày như cũ.
FRONT_SX = 0.74
FRONT_Y = [(-96, -15), (64, 60), (314, 318), (650, 595), (1040, 1040)]

def _remap_y(y):
    pts = FRONT_Y
    for (a0, b0), (a1, b1) in zip(pts, pts[1:]):
        if y <= a1 or (a1, b1) == pts[-1]:
            return b0 + (y - a0)*(b1 - b0)/(a1 - a0)
    return y

class FrontFit:
    def __enter__(self):
        self.orig = gs.T
        orig = self.orig
        def T(p):
            x, y = orig(p)
            return (CX + (x - CX)*FRONT_SX, _remap_y(y))
        gs.T = T
    def __exit__(self, *a):
        gs.T = self.orig

def player_front(i, n, walking, back_view):
    with FrontFit():
        return _player_front(i, n, walking, back_view)

def _player_front(i, n, walking, back_view):
    p = math.tau*i/n
    s = math.sin(p)
    if walking:
        lift_l, lift_r = max(0.0, s), max(0.0, -s)
        fwd_l, fwd_r = (40*math.cos(p), -40*math.cos(p)) if not back_view else (-40*math.cos(p), 40*math.cos(p))
        swing = 36*s
        bob = -10*abs(math.sin(p))
    else:
        lift_l = lift_r = 0
        fwd_l = fwd_r = 0
        swing = 0
        bob = 3*s
    gs.img = gs.blank()
    # chân đặt chân xuống đất: dời cả người cho đế giày thấp nhất chạm GROUND (đo trước, vẽ sau)
    def sole(lift, fwd):
        knee = 650 + 190*(1 - .3*lift) + fwd*.4
        return knee + 180*(1 - .12*lift) + fwd*.6 + 46
    shift = GROUND - max(sole(lift_l, fwd_l), sole(lift_r, fwd_r))
    with gs.At(d=(0, shift)):
        if not back_view:
            fv_fins()
        # chân xa camera vẽ trước
        legs = [(-1, lift_l, fwd_l), (1, lift_r, fwd_r)]
        legs.sort(key=lambda l: l[2] if not back_view else -l[2])
        for side, lift, fwd in legs:
            fv_leg(CX + side*88, lift, fwd, back_view, side)
        with gs.At(d=(0, bob)):
            fv_torso(back_view)
            fv_arm(-1, swing, back_view)
            fv_arm(1, -swing, back_view)
            fv_pauldron(-1)
            fv_pauldron(1)
            if back_view:
                fv_backpack()
            fv_crest()
            with Shrink((CX, 318), 0.8):
                fv_helmet(back_view)
    return gs.done()



# ---------------------------------------------------------------- nhân viên trạm nhìn trực diện / sau lưng
def hf_leg(hx, lift, fwd, c, side):
    pants = c.get('pants') or c['suit']
    hip = (hx, 660)
    knee = (hx + side*4, 660 + 180*(1 - .3*lift) + fwd*.4)
    ankle = (hx + side*2, knee[1] + 170*(1 - .12*lift) + fwd*.6)
    gs.shape(gs.tube(hip, knee, 50, 45), pants, shade=20)
    gs.shape(gs.tube(knee, ankle, 45, 39), pants, shade=20)
    if c.get('stripe'):
        gs.flat([(knee[0] - 42, knee[1] + 70), (knee[0] + 42, knee[1] + 70), (knee[0] + 40, knee[1] + 90), (knee[0] - 40, knee[1] + 90)], c['stripe'])
    ax, ay = ankle
    gs.shape([(ax - 44, ay - 14), (ax + 44, ay - 14), (ax + 50, ay + 26), (ax + 44, ay + 40), (ax - 44, ay + 40), (ax - 50, ay + 26)], c['shoe'], shade=10)
    gs.flat([(ax - 46, ay + 30), (ax + 46, ay + 30), (ax + 44, ay + 40), (ax - 44, ay + 40)], c['shoe'][1])

def hf_arm(side, swing, c):
    sleeve = c.get('coat') or c['suit']
    hand = c.get('hand') or c['skin']
    sh = (CX + side*120, 330)
    elbow = (CX + side*146, 500 - swing*.3)
    wrist = (CX + side*144, 630 - swing)
    gs.shape(gs.tube(sh, elbow, 52, 46), sleeve, shade=18)
    gs.shape(gs.tube(elbow, wrist, 46, 40), sleeve, shade=18)
    gs.flat([(wrist[0] - 40, wrist[1] - 18), (wrist[0] + 40, wrist[1] - 18), (wrist[0] + 40, wrist[1]), (wrist[0] - 40, wrist[1])], sleeve[1])
    gs.shape([(wrist[0] - 32, wrist[1]), (wrist[0] + 32, wrist[1]), (wrist[0] + 30, wrist[1] + 56), (wrist[0], wrist[1] + 66), (wrist[0] - 30, wrist[1] + 56)],
             hand, line=8, shade=8)

def hf_torso(c, back_view, sway):
    body = [(744, 300), (800, 272), (900, 272), (956, 300), (972, 440), (962, 560), (950, 670), (750, 670), (738, 560), (728, 440)]
    if c.get('coat'):
        coat, shirt = c['coat'], c['shirt']
        if back_view:
            gs.shape([(740, 600), (960, 600), (980 + sway, 900), (720 - sway, 900)], coat, shade=22)
            gs.stroke([(850, 640), (850, 896)], coat[1], 6)
            gs.shape(body, coat, shade=30)
            gs.stroke([(850, 300), (850, 640)], coat[1], 5)
            gs.stroke([(770, 600), (930, 600)], coat[1], 6)
        else:
            gs.shape([(740, 600), (846, 600), (838, 900), (720 - sway, 900)], coat, shade=22)                   # hai vạt áo mở
            gs.shape([(854, 600), (960, 600), (980 + sway, 900), (862, 900)], coat, shade=22)
            gs.shape(body, coat, shade=30)
            gs.flat([(812, 276), (888, 276), (872, 520), (850, 560), (828, 520)], shirt[0])
            gs.flat([(818, 276), (882, 276), (876, 300), (824, 300)], shirt[2])
            both(gs.shape, [(800, 274), (824, 280), (846, 560), (822, 470), (790, 330)], coat, line=7, shade=6)  # ve áo
            gs.shape([(890, 360), (936, 356), (938, 410), (892, 414)], ((250, 252, 255), (200, 210, 225), (255, 255, 255)), line=6, shade=4)
            gs.flat([(896, 366), (932, 364), (932, 380), (896, 382)], (60, 140, 230))
            gs.shape([(760, 560), (816, 556), (818, 620), (762, 624)], coat, line=6, shade=4)                   # túi
            gs.stroke([(778, 556), (778, 520)], (40, 120, 220), 7)
            gs.stroke([(796, 556), (798, 516)], (220, 70, 70), 7)
            if c.get('stetho'):
                gs.stroke([(800, 282), (796, 360), (810, 430)], (58, 64, 80), 11)
                gs.stroke([(900, 282), (904, 360), (890, 430)], (58, 64, 80), 11)
                gs.shape(gs.circle((812, 446), 20), gs.STEEL, line=7, shade=6)
    else:
        suit = c['suit']
        gs.shape(body, suit, shade=30)
        gs.flat([(730, 430), (970, 430), (971, 462), (729, 462)], c['stripe'])
        if back_view:
            gs.flat([(760, 330), (940, 330), (944, 352), (756, 352)], c['stripe'])
            gs.stroke([(850, 300), (850, 600)], suit[1], 5)
        else:
            gs.shape([(800, 272), (900, 272), (884, 320), (850, 334), (816, 320)], dk(suit, .86), line=7, shade=4)   # cổ áo
            gs.stroke([(850, 334), (850, 600)], suit[1], 6)
            gs.shape([(880, 350), (934, 348), (936, 398), (882, 400)], dk(suit, .8), line=6, shade=3)
            gs.flat([(888, 362), (928, 360), (928, 370), (888, 372)], c['stripe'])
    if c.get('belt'):
        gs.shape([(736, 590), (964, 590), (962, 636), (738, 636)], tri((84, 62, 44), .62, 1.4), line=8, shade=6)
        if back_view:
            gs.shape([(800, 600), (900, 600), (906, 700), (794, 704)], tri((118, 86, 58), .62, 1.3), line=8, shade=12)   # túi đồ nghề sau lưng
        else:
            gs.shape([(826, 592), (874, 592), (874, 634), (826, 634)], gs.STEEL, line=6, shade=4)
            gs.shape([(744, 620), (800, 616), (806, 700), (750, 706)], tri((118, 86, 58), .62, 1.3), line=8, shade=12)
            gs.shape(gs.tube((920, 630), (928, 760), 11, 11), gs.STEEL, line=6, shade=4)

def hf_head(c, back_view):
    skin, hair = c['skin'], c['hair']
    gs.shape(gs.tube((850, 230), (850, 300), 50, 54), skin, shade=10)                                    # cổ
    style = c['hair_style']
    if style == 'bun':
        gs.shape(gs.circle((850, -6), 66), hair, shade=16)
    for side in (-1, 1):                                                                                  # tai
        gs.shape(gs.circle((CX + side*116, 160), 30), skin, line=7, shade=6)
    face = [(CX + math.cos(a/32*math.tau)*120, 146 + math.sin(a/32*math.tau)*(134 if math.sin(a/32*math.tau) > 0 else 124)) for a in range(32)]
    gs.shape(face, skin, shade=18)
    if back_view:
        gs.shape([(CX + math.cos(a/32*math.tau)*124, 142 + math.sin(a/32*math.tau)*(136 if math.sin(a/32*math.tau) > 0 else 130)) for a in range(32)
                  if math.sin(a/32*math.tau) < .62 or abs(math.cos(a/32*math.tau)) > .5], hair, shade=20)
        gs.stroke([(800, 60), (840, 40)], hair[2], 8)
        if style == 'ponytail':
            gs.shape(gs.tube((850, 150), (856, 330), 46, 26), hair, shade=14)
            gs.stroke([(842, 190), (848, 300)], hair[2], 7)
            gs.shape(gs.circle((850, 148), 24), tri((236, 80, 90)), line=7, shade=4)
    else:
        for side in (-1, 1):
            e = (CX + side*44, 168)
            gs.flat([(e[0] + math.cos(a/16*math.tau)*13, e[1] + math.sin(a/16*math.tau)*19) for a in range(16)], (36, 28, 40))
            gs.flat(gs.circle((e[0] - 4, e[1] - 8), 5), (255, 255, 255))
            gs.stroke([(e[0] - 22, 128), (e[0] + 20, 126)], hair[1], 10)
            gs.halo([(e[0] + side*14, 214), (e[0] + side*18, 214)], 34, 70, (255, 130, 120))
        gs.stroke([(846, 186), (840, 212), (852, 216)], skin[1], 6)                                       # mũi
        gs.stroke([(828, 240), (850, 248), (872, 240)], (176, 92, 92), 7)                                 # miệng cười
        fringe = [(730, 150), (736, 70), (790, 22), (870, 16), (940, 46), (972, 120), (968, 150), (946, 104), (900, 84), (850, 96), (800, 84), (756, 110)]
        gs.shape(fringe, hair, shade=18)
        gs.stroke([(790, 50), (850, 36)], hair[2], 8)
        if c.get('glasses'):
            for side in (-1, 1):
                e = (CX + side*44, 168)
                gs.stroke([(e[0] - 30, e[1] - 22), (e[0] + 30, e[1] - 22), (e[0] + 30, e[1] + 22), (e[0] - 30, e[1] + 22), (e[0] - 30, e[1] - 22)], (40, 44, 60), 7)
                gs.halo([(e[0] - 10, e[1] - 6), (e[0] + 10, e[1] + 6)], 20, 60, (190, 230, 255))
            gs.stroke([(836, 160), (864, 160)], (40, 44, 60), 7)
    if c.get('hat') == 'hardhat':
        gs.shape([(714, 96), (724, 40), (776, -10), (850, -28), (924, -10), (976, 40), (986, 96)], tri((250, 204, 44), .7, 1.08), shade=20)
        gs.shape([(700, 86), (1000, 86), (1004, 108), (696, 108)], tri((250, 204, 44), .7, 1.08), line=8, shade=6)
        gs.stroke([(850, -24), (850, 84)], (200, 150, 20), 9)
        if not back_view:
            gs.shape([(822, 30), (878, 30), (878, 70), (822, 70)], gs.STEEL, line=7, shade=4)
            gs.halo([(846, 50), (854, 50)], 70, 180, (180, 240, 255))
    if c.get('goggles'):
        gs.stroke([(728, 96), (972, 96)], (40, 40, 48), 22)
        if not back_view:
            for side in (-1, 1):
                gs.shape(gs.circle((CX + side*44, 92), 30), tri((90, 210, 255), .55, 1.2), line=7, shade=6)
                gs.stroke([(CX + side*44 - 12, 80), (CX + side*44, 76)], (255, 255, 255), 6)

# Khớp với dáng nghiêng (đầu to kiểu chibi nhẹ): đầu phóng lên cho bằng đầu nhìn nghiêng, thân/tay/chân thu hẹp lại.
# Mốc: đỉnh đầu -57 -> -138, vai 318 giữ nguyên, đế giày 1040 giữ nguyên.
HUMAN_Y = [(-57, -138), (318, 318), (1040, 1040)]

class HumanFit:
    def __enter__(self):
        self.orig = gs.T
        orig = self.orig
        def T(p):
            x, y = orig(p)
            t = min(1.0, max(0.0, (y - 250)/80))          # 0 = vùng đầu, 1 = vùng thân
            sx = 1.14*(1 - t) + 0.8*t
            (a0, b0), (a1, b1), (a2, b2) = HUMAN_Y
            ny = b0 + (y - a0)*(b1 - b0)/(a1 - a0) if y < a1 else b1 + (y - a1)*(b2 - b1)/(a2 - a1)
            return (CX + (x - CX)*sx, ny)
        gs.T = T
    def __exit__(self, *a):
        gs.T = self.orig

def person_front(c, i, n, walking, back_view):
    with HumanFit():
        return _person_front(c, i, n, walking, back_view)

def _person_front(c, i, n, walking, back_view):
    p = math.tau*i/n
    s = math.sin(p)
    lift_l, lift_r = (max(0.0, s), max(0.0, -s)) if walking else (0, 0)
    k = 36*math.cos(p) if walking else 0
    fwd_l, fwd_r = (k, -k) if not back_view else (-k, k)
    swing = 30*s if walking else 0
    def sole(lift, fwd):
        knee = 660 + 180*(1 - .3*lift) + fwd*.4
        return knee + 170*(1 - .12*lift) + fwd*.6 + 40
    shift = GROUND - max(sole(lift_l, fwd_l), sole(lift_r, fwd_r))
    gs.img = gs.blank()
    with gs.At(d=(0, shift)):
        legs = sorted([(-1, lift_l, fwd_l), (1, lift_r, fwd_r)], key=lambda l: l[2] if not back_view else -l[2])
        for side, lift, fwd in legs:
            hf_leg(CX + side*66, lift, fwd, c, side)
        with gs.At(d=(0, -8*abs(s) if walking else 3*s)):
            hf_arm(-1, swing, c)
            hf_arm(1, -swing, c)
            hf_torso(c, back_view, 10*s if walking else 0)
            with Shrink((CX, 290), 0.95):
                hf_head(c, back_view)
            if c.get('tablet') and not back_view:
                x, y = CX + 144, 640 - (-swing)
                gs.shape([(x - 40, y - 60), (x + 40, y - 60), (x + 40, y + 50), (x - 40, y + 50)], gs.DARK, line=7, shade=4)
                gs.flat([(x - 30, y - 50), (x + 30, y - 50), (x + 30, y + 40), (x - 30, y + 40)], (90, 210, 255))
    return gs.done()



def render(pose):
    gs.img = gs.blank()
    gs.frame(gs.diver(pose, jet=0))
    return gs.done()

def save(im, folder, name):
    os.makedirs(folder, exist_ok=True)
    im.save(os.path.join(folder, name + '.png'))
    return im


# ---------------------------------------------------------------- icon máy nâng cấp
def icon_from(im, glow, size=256, fill=0.96):
    box = im.getbbox()
    crop = im.crop(box)
    s = (size*fill)/max(crop.size)
    crop = crop.resize((max(1, int(crop.width*s)), max(1, int(crop.height*s))), Image.LANCZOS)
    out = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    # quầng sáng nền
    from PIL import ImageDraw, ImageFilter
    halo = Image.new('L', (size, size), 0)
    ImageDraw.Draw(halo).ellipse([size*.2, size*.2, size*.8, size*.8], fill=80)
    layer = Image.new('RGBA', (size, size), glow + (0,))
    layer.putalpha(halo.filter(ImageFilter.GaussianBlur(size*.1)))
    out.alpha_composite(layer)
    out.alpha_composite(crop, ((size - crop.width)//2, (size - crop.height)//2))
    return out

ARMOR_ICONS = {'armor_basic': 'player', 'armor_oxygen': 'scientist', 'armor_dash': 'engineer'}

def armor_icons():
    import gear_details                      # chi tiết riêng từng giáp (bình khí / động cơ đẩy...)
    for name, pal in ARMOR_ICONS.items():
        pp = PALETTES.get(pal) or ICON_PALETTES[pal]
        use(pp)
        with gear_details.Gear(name):
            _armor_icon(name, pp)
    _gun_icon()


def _armor_icon(name, pp):
    # nhìn ngang (giống nhân vật trong game), cắt nửa thân trên cho to, rõ
    im = render(stand_pose(0))
    l, t, r, b = im.getbbox()
    im = im.crop((l, t, r, t + int((b - t)*0.72)))   # tới ngang đùi: đủ mũ, vây, tay, bình khí
    save(icon_from(im, pp['BLUE']), OUT_UI, name)


def _gun_icon():
    use(BASE)
    # icon chung của dòng súng (khi chưa có bậc): súng cá mập trắng bậc 1 – đúng súng đang dùng trong game
    import shark_tiers
    save(shark_tiers.icon(1), OUT_UI, 'gun_beams')


def main():
    sheets = {}
    use(BASE)
    frames = []
    for i in range(8):
        frames.append(save(render(walk_pose(i)), OUT_PLAYER, f'player_walk_{i:02d}'))
    for i in range(4):
        frames.append(save(render(stand_pose(i)), OUT_PLAYER, f'player_stand_{i:02d}'))
    sheets['player'] = frames
    for view, back_view in (('down', False), ('up', True)):
        frames = []
        for i in range(8):
            frames.append(save(player_front(i, 8, True, back_view), OUT_PLAYER, f'player_walk_{view}_{i:02d}'))
        for i in range(4):
            frames.append(save(player_front(i, 4, False, back_view), OUT_PLAYER, f'player_stand_{view}_{i:02d}'))
        sheets[f'player_{view}'] = frames
    for kind, c in PEOPLE.items():
        if os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ref', 'npc', f'{kind}_side.png')):
            print(kind, 'dung sprite sheet ref/npc (import_npc_sheets.py), bo qua')
            continue
        frames = []
        for i in range(8):
            frames.append(save(person_walk(c, i), OUT_NPC, f'npc_{kind}_walk_{i:02d}'))
        for i in range(4):
            frames.append(save(person_idle(c, i), OUT_NPC, f'npc_{kind}_idle_{i:02d}'))
        sheets[kind] = frames
        for view, back_view in (('down', False), ('up', True)):
            frames = [save(person_front(c, i, 8, True, back_view), OUT_NPC, f'npc_{kind}_walk_{view}_{i:02d}') for i in range(8)]
            frames += [save(person_front(c, i, 4, False, back_view), OUT_NPC, f'npc_{kind}_idle_{view}_{i:02d}') for i in range(4)]
            sheets[f'{kind}_{view}'] = frames
        print(kind, 'xong', frames[8].getbbox())
    armor_icons()
    W = 12*300
    sheet = Image.new('RGBA', (W, len(sheets)*480 + 300), (40, 54, 78, 255))
    for r, frames in enumerate(sheets.values()):
        for i, f in enumerate(frames):
            sheet.alpha_composite(f, (i*300 - 140, r*480))
    for k, name in enumerate(('armor_basic', 'armor_oxygen', 'armor_dash', 'gun_beams')):
        ic = Image.open(os.path.join(OUT_UI, name + '.png'))
        sheet.alpha_composite(ic, (20 + k*280, len(sheets)*480 + 20))
    sheet = sheet.resize((W//2, sheet.height//2), Image.LANCZOS)
    sheet.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'station_chars_preview.png'))


if __name__ == '__main__':
    main()
