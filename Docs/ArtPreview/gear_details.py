"""Chi tiết riêng của từng bộ giáp (MEC-08), vẽ chồng lên mô hình giáp cơ bản – không chỉ đổi màu:
  armor_oxygen: 2 bình khí phụ lớn trên lưng + ống dẫn khí lên mũ, van thở hai bên mũ, đồng hồ oxy trên ngực.
  armor_dash:   cụm động cơ đẩy đôi có loa phụt lớn (luồng phụt mạnh hơn), vây ổn định phụ trên mũ, vạch tốc độ.
Dùng:  with gear_details.Gear('armor_oxygen'): ...vẽ...   (vá tạm các hàm vẽ của gen_suit / gen_station_chars)
Áp cho mọi góc: bơi (gen_suit.diver), đi bộ nhìn ngang (render), nhìn trước/sau (player_front), icon, mũ HUD."""
import gen_suit as gs
import gen_station_chars as sc

CX = sc.CX


def capsule(a, b, r, col, shade=24, line=9):
    gs.shape(gs.tube(a, b, r, r), col, line=line, shade=shade)


def band(a, b, t, r, col=None):
    """Đai ngang thân bình tại tỉ lệ t trên đoạn a-b."""
    U = gs.local(a, b)
    gs.shape([U(t - .04, -r - 3), U(t + .04, -r - 3), U(t + .04, r + 3), U(t - .04, r + 3)], col or gs.STEEL, line=6, shade=6)


def hose(pts, w=16):
    gs.stroke(pts, gs.OUT, w + 12)
    gs.stroke(pts, gs.DARK[0], w)
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]
        m = ((a[0] + b[0])/2, (a[1] + b[1])/2)
        gs.stroke([(m[0] - 2, m[1] - 2), (m[0] + 2, m[1] + 2)], gs.STEEL[2], w*.7)


# ================================================================ nhìn ngang (bơi + đi bộ): mô hình gen_suit
def side_backpack_oxygen(orig):
    def backpack():
        orig()
        # bình sau (khuất một nửa) và bình trước nằm dọc lưng, đầu van hướng về phía đầu
        for (a, b, r, col) in (((742, 236), (958, 222), 30, gs.WHITE_B), ((770, 272), (1000, 262), 34, gs.WHITE)):
            capsule(a, b, r, col)
            gs.flat([gs.local(a, b)(.1, -r*.55), gs.local(a, b)(.9, -r*.55), gs.local(a, b)(.9, -r*.2), gs.local(a, b)(.1, -r*.2)],
                    col[2])
            band(a, b, .22, r)
            band(a, b, .7, r)
            gs.glow_line([gs.local(a, b)(.3, r*.25), gs.local(a, b)(.62, r*.25)], 9)
            gs.shape([(b[0] + r - 6, b[1] - 16), (b[0] + r + 22, b[1] - 18), (b[0] + r + 22, b[1] + 16), (b[0] + r - 6, b[1] + 14)],
                     gs.DARK, line=6, shade=6)                                                  # van
        hose([(1046, 262), (1078, 288), (1088, 340), (1082, 400)], 18)                         # ống dẫn khí vào cổ mũ
    return backpack


def side_backpack_dash(orig):
    def backpack():
        orig()
        for (y, r, col, steel) in ((214, 34, gs.WHITE_B, gs.STEEL_B), (262, 40, gs.WHITE, gs.STEEL)):
            a, b = (720, y), (950, y - 8)
            # loa phụt hình chuông ở đuôi (phía chân)
            gs.shape([(a[0] + 10, y - r + 4), (a[0] - 62, y - r - 14), (a[0] - 74, y + r + 12), (a[0] + 10, y + r - 2)], gs.DARK,
                     line=8, shade=10)
            gs.halo([(a[0] - 66, y - 4), (a[0] - 62, y + 2)], r*2.2, 190)
            gs.shape([(a[0] - 54, y - r - 2), (a[0] - 66, y - r - 6), (a[0] - 72, y + r + 4), (a[0] - 60, y + r)], gs.CORE, line=4, shade=4)
            capsule(a, b, r, steel, shade=18)
            U = gs.local(a, b)
            gs.shape([U(.18, -r - 4), U(.86, -r - 2), U(.98, -r*.2), U(.9, r*.5), U(.2, r*.5)], col, line=8, shade=26)   # vỏ động cơ
            for t in (.34, .5, .66):                                                             # vạch tốc độ (mũi tên về sau)
                gs.glow_line([U(t, -r*.55), U(t - .08, -r*.05), U(t, r*.35)], 8)
            gs.shape([U(.9, -r*.6), U(1.02, -r*.5), U(1.02, r*.5), U(.9, r*.6)], gs.DARK, line=6, shade=4)        # cửa hút
        # vây ổn định trên lưng
        gs.shape([(900, 196), (840, 120), (760, 96), (800, 150), (846, 208)], gs.STEEL, shade=14)
        gs.glow_line([(880, 190), (830, 132), (780, 108)], 8)
    return backpack


def side_jets_dash(orig):
    def jets(power):
        orig(power*1.25)
        for y in (214, 262):                                                                    # luồng phụt từ loa động cơ
            a = (650, y)
            end = (a[0] - 300*power, a[1] - 60*power)
            mid = ((a[0] + end[0])/2, (a[1] + end[1])/2)
            for w, al, color in ((96, 90, gs.BLUE), (54, 170, gs.BLUE), (26, 230, gs.BLUE_L)):
                gs.halo([a, mid], w, al, color)
                gs.halo([mid, end], max(12, w//3), al//2, color)
    return jets


def side_head_oxygen(orig):
    def head():
        orig()
        gs.shape(gs.circle((1128, 392), 40), gs.DARK, line=8, shade=6)                        # van thở bên mũ
        gs.shape(gs.circle((1128, 392), 26), gs.STEEL, line=6, shade=10)
        gs.halo([(1126, 390), (1130, 394)], 40, 170)
        gs.shape(gs.circle((1128, 392), 13), gs.CORE, line=4, shade=4)
    return head


def side_head_dash(orig):
    def head():
        # vây ổn định phụ song song vây mũ, vẽ trước để nằm sau mũ
        gs.shape([(1120, 300), (1056, 240), (960, 204), (1010, 252), (1050, 312)], gs.STEEL, shade=14)
        gs.glow_line([(1100, 292), (1040, 246), (990, 222)], 8)
        orig()
        for k in range(3):                                                                       # vạch tốc độ trên mũ
            gs.glow_line([(1150 - k*26, 316 + k*4), (1126 - k*26, 330 + k*4)], 7)
    return head


# ================================================================ nhìn trước / sau lưng: gen_station_chars.fv_*
def fv_fins_oxygen(orig):
    def fv_fins():
        orig()
        for side in (-1, 1):                                                                    # đầu hai bình ló sau vai
            x = CX + side*150
            capsule((x, 262), (x, 480), 34, gs.WHITE)
            band((x, 262), (x, 480), .25, 34)
            gs.shape([(x - 16, 206), (x + 16, 206), (x + 18, 232), (x - 18, 232)], gs.DARK, line=6, shade=4)
    return fv_fins


def fv_torso_oxygen(orig):
    def fv_torso(back_view):
        orig(back_view)
        if back_view:
            return
        c = (CX + 64, 404)                                                                      # đồng hồ oxy trên ngực
        gs.shape(gs.circle(c, 30), gs.DARK, line=7, shade=4)
        gs.shape(gs.circle(c, 20), gs.CORE, line=4, shade=8)
        gs.stroke([c, (c[0] + 12, c[1] - 12)], gs.DARK[1], 7)
        for side in (-1, 1):                                                                    # ống dẫn khí từ bình lên mũ
            hose([(CX + side*140, 300), (CX + side*112, 318), (CX + side*84, 312)], 16)
    return fv_torso


def fv_torso_dash(orig):
    def fv_torso(back_view):
        orig(back_view)
        if back_view:
            return
        for k in range(2):                                                                      # mũi tên tốc độ trên bụng
            y = 512 + k*40
            gs.glow_line([(CX - 60, y), (CX, y + 26), (CX + 60, y)], 9)
    return fv_torso


def fv_helmet_oxygen(orig):
    def fv_helmet(back_view):
        orig(back_view)
        for side in (-1, 1):                                                                    # van thở thay tai nghe
            c = (CX + side*126, 228)
            gs.shape(gs.circle(c, 30), gs.DARK, line=7, shade=4)
            gs.shape(gs.circle(c, 16), gs.CORE, line=4, shade=6)
    return fv_helmet


def fv_helmet_dash(orig):
    def fv_helmet(back_view):
        for side in (-1, 1):                                                                    # vây phụ hai bên mũ, vuốt ra sau
            pts = [(744, 200), (700, 150), (676, 70), (712, 110), (760, 172)]
            gs.shape(pts if side < 0 else sc.mx(pts), gs.STEEL, shade=12)
        orig(back_view)
    return fv_helmet


def fv_backpack_oxygen(orig):
    def fv_backpack():
        orig()
        for x in (CX - 56, CX + 56):                                                           # 2 bình khí phụ lớn
            capsule((x, 380), (x, 570), 40, gs.WHITE)
            gs.flat([(x - 26, 370), (x - 12, 370), (x - 12, 580), (x - 26, 580)], gs.WHITE[2])
            band((x, 380), (x, 570), .2, 40)
            band((x, 380), (x, 570), .75, 40)
            gs.glow_line([(x + 14, 440), (x + 14, 520)], 9)
            gs.shape([(x - 18, 318), (x + 18, 318), (x + 20, 344), (x - 20, 344)], gs.DARK, line=6, shade=4)
        for side in (-1, 1):
            hose([(CX + side*56, 318), (CX + side*70, 286), (CX + side*96, 262)], 16)
    return fv_backpack


def fv_backpack_dash(orig):
    def fv_backpack():
        orig()
        gs.shape([(CX - 14, 360), (CX + 14, 360), (CX + 10, 250), (CX, 210), (CX - 10, 250)], gs.STEEL, shade=10)   # vây ổn định
        for x in (CX - 64, CX + 64):                                                           # 2 động cơ đẩy lớn
            capsule((x, 380), (x, 560), 44, gs.STEEL, shade=16)
            gs.shape([(x - 40, 370), (x + 40, 370), (x + 42, 520), (x - 42, 520)], gs.WHITE, line=8, shade=26)
            for k in range(3):
                y = 410 + k*34
                gs.glow_line([(x - 22, y), (x, y + 16), (x + 22, y)], 8)
            # loa phụt hình chuông dưới đáy động cơ (vẽ sau thân để không bị che)
            gs.shape([(x - 34, 590), (x + 34, 590), (x + 54, 676), (x - 54, 676)], gs.DARK, line=8, shade=8)
            gs.halo([(x, 668), (x, 690)], 100, 210)
            gs.shape([(x - 42, 656), (x + 42, 656), (x + 48, 676), (x - 48, 676)], gs.CORE, line=4, shade=4)
    return fv_backpack


PATCHES = {
    'armor_oxygen': [(gs, 'backpack', side_backpack_oxygen), (gs, 'head', side_head_oxygen),
                     (sc, 'fv_fins', fv_fins_oxygen), (sc, 'fv_torso', fv_torso_oxygen),
                     (sc, 'fv_helmet', fv_helmet_oxygen), (sc, 'fv_backpack', fv_backpack_oxygen)],
    'armor_dash': [(gs, 'backpack', side_backpack_dash), (gs, 'jets', side_jets_dash), (gs, 'head', side_head_dash),
                   (sc, 'fv_torso', fv_torso_dash),
                   (sc, 'fv_helmet', fv_helmet_dash), (sc, 'fv_backpack', fv_backpack_dash)],
}


class Gear:
    """with Gear(id giáp): vá các hàm vẽ để thêm chi tiết của giáp đó; ra khỏi khối thì trả lại như cũ."""
    def __init__(self, armor_id):
        self.patches = PATCHES.get(armor_id, [])

    def __enter__(self):
        self.saved = []
        for mod, name, wrap in self.patches:
            orig = getattr(mod, name)
            self.saved.append((mod, name, orig))
            setattr(mod, name, wrap(orig))
        return self

    def __exit__(self, *a):
        for mod, name, orig in reversed(self.saved):
            setattr(mod, name, orig)
