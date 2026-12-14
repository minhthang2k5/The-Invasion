"""3 kiểu tiếng súng. Chạy: python gen_sfx.py <thư mục ra>"""
import sys, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(5)

def t(d): return np.arange(int(SR*d))/SR
def env(x, attack, decay): return np.minimum(x/attack, 1)*np.exp(-x/decay)
def sweep(x, f0, f1, k): return np.sin(2*np.pi*np.cumsum(f1 + (f0-f1)*np.exp(-x/k))/SR)

def band(sig, lo, hi):
    """Lọc dải bằng FFT."""
    S = np.fft.rfft(sig); f = np.fft.rfftfreq(len(sig), 1/SR)
    S *= 1/(1 + (lo/np.maximum(f, 1))**4)/(1 + (f/hi)**4)
    return np.fft.irfft(S, len(sig))

def noise(x, lo, hi):
    n = band(rng.standard_normal(len(x)), lo, hi)
    return n/np.abs(n).max()

def echo(sig, delay, gain, n=3, tail=.12):
    out = np.concatenate([sig, np.zeros(int(SR*tail))])
    for i in range(1, n+1):
        k = int(SR*delay*i)
        e = band(sig, 80, 2500)*gain**i
        m = min(len(e), len(out)-k)
        out[k:k+m] += e[:m]
    return out

def plasma():                         # "píu" năng lượng, sáng và gọn
    x = t(.2)
    a = sweep(x, 2100, 260, .045)
    b = np.sign(sweep(x, 1400, 180, .05))*.25
    s = (a + b)*env(x, .002, .055) + noise(x, 2500, 9000)*env(x, .001, .012)*.5
    return echo(s, .045, .28)

def underwater():                     # "bụp" trầm, nghẹt như bắn dưới nước, kèm bong bóng
    x = t(.3)
    s = sweep(x, 380, 70, .035)*env(x, .003, .07)*1.2 + noise(x, 120, 900)*env(x, .002, .06)*.7
    for start, f in ((.035, 520), (.07, 700), (.1, 610), (.14, 850)):
        y = t(.05); k = int(SR*start)
        blip = np.sin(2*np.pi*(f*y + f*6*y*y))*np.sin(np.pi*y/.05)**2*.28
        s[k:k+len(y)] += blip
    return echo(band(s, 40, 2200), .06, .35)

def heavy():                          # súng xung nặng: nổ đanh + đập trầm + ngân kim loại
    x = t(.24)
    crack = noise(x, 900, 7000)*env(x, .0005, .016)*1.1
    thump = sweep(x, 190, 48, .03)*env(x, .002, .075)*1.3
    ring = sum(np.sin(2*np.pi*f*x) for f in (742, 1187, 1913))/3*env(x, .002, .05)*.35
    zap = sweep(x, 900, 140, .02)*env(x, .001, .03)*.5
    return echo(np.tanh((crack + thump + ring + zap)*1.6), .05, .25)

def save(path, shot):
    shot = shot/np.abs(shot).max()*.8
    step = int(SR*.25)                                   # đúng hồi chiêu của GunBasic
    demo = np.zeros(int(SR*.9) + step*4 + len(shot))
    demo[:len(shot)] += shot
    for i in range(4):
        k = int(SR*.9) + step*i
        demo[k:k+len(shot)] += shot
    demo = np.clip(demo, -1, 1)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((demo*32767).astype('<i2').tobytes())
    print(path, round(len(shot)/SR, 3), 's mỗi phát')

for name, fn in (('gun_A_plasma', plasma), ('gun_B_underwater', underwater), ('gun_C_heavy', heavy)):
    save(f'{sys.argv[1]}/{name}.wav', fn())


# ---------- dash ----------
def bubbles(out, count, start, span, f_lo, f_hi, gain):
    for _ in range(count):
        d = rng.uniform(.02, .06); y = t(d)
        k = int(SR*(start + rng.random()*span)); f = rng.uniform(f_lo, f_hi)
        b = np.sin(2*np.pi*(f*y + f*5*y*y))*np.sin(np.pi*y/d)**2*gain*rng.uniform(.4, 1)
        m = min(len(b), len(out)-k)
        if m > 0: out[k:k+m] += b[:m]

def swell(x, peak, d):
    """Đường bao phồng nhanh rồi tắt chậm."""
    return np.where(x < peak, (x/peak)**2, np.exp(-(x-peak)/d))

def moving_noise(x, f0, f1, k, width=1.6):
    """Nhiễu có dải lọc trượt từ f0 sang f1: tiếng 'vút'."""
    bands = np.geomspace(150, 6000, 14)
    center = f1 + (f0-f1)*np.exp(-x/k)
    out = sum(noise(x, c/1.25, c*1.25)*np.exp(-(np.log2(center/c)*width)**2) for c in bands)
    return out/np.abs(out).max()

def rush():                           # A: rẽ nước "ùùút"
    x = t(.45)
    s = moving_noise(x, 2400, 280, .12)*swell(x, .06, .1)
    s += sweep(x, 160, 60, .1)*swell(x, .03, .09)*.6
    bubbles(s, 14, .05, .3, 500, 1400, .18)
    return band(s, 60, 3800)

def thruster():                       # B: động cơ phụt + chùm bong bóng (hợp hiệu ứng xoáy nước)
    x = t(.55)
    hum = np.tanh(3*(sweep(x, 70, 170, .08) + .5*sweep(x, 140, 340, .08)))*.45
    s = (hum*(1 + .35*np.sin(2*np.pi*34*x)) + noise(x, 200, 1600)*.8)*swell(x, .05, .13)
    s += sweep(x, 260, 55, .03)*env(x, .003, .06)*.9
    bubbles(s, 46, .04, .42, 350, 1100, .26)
    return echo(band(s, 40, 2600), .07, .25)

def sonic():                          # C: nén năng lượng rồi bật "chíu-vùm"
    x = t(.5)
    charge = sweep(x, 1500, 250, .05)*0 + np.sin(2*np.pi*(250*x + 5200*x*x))*np.clip(x/.07, 0, 1)*(x < .07)*.5
    y = np.clip(x - .07, 0, None)
    boom = (sweep(y, 230, 45, .06)*env(y, .004, .12)*1.3)*(x >= .07)
    zoom = moving_noise(x, 5200, 500, .14, 2.2)*env(y, .01, .11)*(x >= .07)*.7
    tone = sweep(y, 1800, 320, .07)*env(y, .003, .08)*(x >= .07)*.35
    return echo(np.tanh((charge + boom + zoom + tone)*1.3), .065, .3)

def save_dash(path, shot):
    shot = shot/np.abs(shot).max()*.8
    fade = int(SR*.02); shot[-fade:] *= np.linspace(1, 0, fade)
    gap = int(SR*1.0)                                    # hồi chiêu dash 1 giây
    demo = np.zeros(gap + len(shot))
    demo[:len(shot)] += shot; demo[gap:] += shot
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(demo, -1, 1)*32767).astype('<i2').tobytes())
    print(path, round(len(shot)/SR, 3), 's')

for name, fn in (('dash_1_re_nuoc', rush), ('dash_2_dong_co', thruster), ('dash_3_song_am', sonic)):
    save_dash(f'{sys.argv[1]}/{name}.wav', fn())


# ---------- dao ----------
def slice_water():                    # 1: lưỡi dao rẽ nước, "xoẹt" mềm
    x = t(.28)
    s = moving_noise(x, 700, 3200, .07, 2.0)*swell(x, .09, .045)
    s += sweep(x, 190, 90, .08)*swell(x, .09, .05)*.45
    bubbles(s, 9, .08, .14, 600, 1500, .16)
    return band(s, 90, 4200)

def blade_ring():                     # 2: "xoẹt" sắc kèm ngân kim loại
    x = t(.32)
    s = moving_noise(x, 1200, 6500, .05, 2.4)*swell(x, .07, .03)
    y = np.clip(x - .06, 0, None)
    ring = sum(np.sin(2*np.pi*f*y)*g for f, g in ((2350, 1), (3610, .7), (5230, .4)))
    s += ring*env(y, .002, .07)*(x >= .06)*.18
    return echo(band(s, 250, 9000), .045, .22)

def plasma_blade():                   # 3: lưỡi năng lượng "vừm"
    x = t(.3)
    bend = 1 + .9*np.exp(-((x - .1)/.05)**2)          # cao độ vồng lên lúc vung qua
    phase = 2*np.pi*np.cumsum(120*bend)/SR
    hum = np.tanh(2.5*(np.sin(phase) + .6*np.sin(2.01*phase) + .35*np.sin(3.02*phase)))
    s = hum*swell(x, .1, .06)*.7 + moving_noise(x, 900, 3000, .08)*swell(x, .1, .04)*.5
    return echo(band(s, 60, 3500), .05, .2)

def save_knife(path, shot):
    shot = shot/np.abs(shot).max()*.8
    fade = int(SR*.015); shot[-fade:] *= np.linspace(1, 0, fade)
    step = int(SR*.4)                                   # hồi chiêu dao 0,4 giây
    demo = np.zeros(int(SR*.9) + step*2 + len(shot))
    demo[:len(shot)] += shot
    for i in range(3):
        k = int(SR*.9) + step*i
        demo[k:k+len(shot)] += shot
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(demo, -1, 1)*32767).astype('<i2').tobytes())
    print(path, round(len(shot)/SR, 3), 's')

for name, fn in (('dao_1_re_nuoc', slice_water), ('dao_2_kim_loai', blade_ring), ('dao_3_nang_luong', plasma_blade)):
    save_knife(f'{sys.argv[1]}/{name}.wav', fn())


# ---------- trúng đòn ----------
def hurt_thud():                      # 1: "bịch" vào giáp dưới nước, bọt khí bật ra
    x = t(.32)
    s = sweep(x, 260, 55, .04)*env(x, .002, .08)*1.3 + noise(x, 150, 1100)*env(x, .001, .04)*.8
    bubbles(s, 16, .04, .2, 350, 1200, .22)
    return echo(band(np.tanh(s*1.4), 40, 2400), .05, .25)

def hurt_armor():                     # 2: giáp kim loại bị đập "keng-rầm"
    x = t(.35)
    ring = sum(np.sin(2*np.pi*f*x)*g for f, g in ((313, 1), (527, .8), (871, .6), (1433, .35)))
    s = ring*env(x, .001, .07)*.35 + noise(x, 500, 5000)*env(x, .0005, .025)*.9
    s += sweep(x, 140, 45, .03)*env(x, .002, .09)
    return echo(band(np.tanh(s*1.5), 50, 6000), .045, .28)

def hurt_alarm():                     # 3: va chạm kèm tiếng báo hỏng của bộ giáp
    x = t(.45)
    s = sweep(x, 200, 60, .03)*env(x, .002, .06)*1.2 + noise(x, 200, 3000)*env(x, .001, .03)*.7
    for start, f in ((.08, 880), (.19, 660)):
        y = t(.09); k = int(SR*start)
        beep = np.tanh(3*np.sin(2*np.pi*f*y))*np.sin(np.pi*y/.09)**.5*.32
        s[k:k+len(y)] += beep
    return echo(band(s, 50, 4500), .05, .2)

def save_hurt(path, shot):
    shot = shot/np.abs(shot).max()*.8
    fade = int(SR*.015); shot[-fade:] *= np.linspace(1, 0, fade)
    gap = int(SR*.9)
    demo = np.zeros(gap + len(shot))
    demo[:len(shot)] += shot; demo[gap:] += shot
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(demo, -1, 1)*32767).astype('<i2').tobytes())
    print(path, round(len(shot)/SR, 3), 's')

for name, fn in (('dau_1_bich', hurt_thud), ('dau_2_giap', hurt_armor), ('dau_3_bao_dong', hurt_alarm)):
    save_hurt(f'{sys.argv[1]}/{name}.wav', fn())


def hurt_short():                     # 4: giáp chập điện, rè rè giật cục
    x = t(.38)
    gate = np.repeat(rng.random(len(x)//700 + 1) > .35, 700)[:len(x)]
    buzz = np.sign(sweep(x, 620, 130, .1))*.5 + noise(x, 1500, 7000)*.6
    s = buzz*gate*env(x, .001, .11) + sweep(x, 210, 55, .03)*env(x, .002, .07)*1.2
    return echo(band(s, 60, 6000), .045, .2)

def hurt_crack():                     # 5: nứt giáp, khí xì ra
    x = t(.5)
    s = noise(x, 1800, 9000)*env(x, .0003, .008)*1.2 + sweep(x, 230, 60, .03)*env(x, .002, .07)
    for start, g in ((.018, .7), (.041, .5), (.075, .35)):      # các vết nứt lan
        y = np.clip(x - start, 0, None)
        s += noise(x, 2500, 8000)*env(y, .0003, .006)*(x >= start)*g
    y = np.clip(x - .08, 0, None)
    s += noise(x, 2200, 7000)*env(y, .03, .13)*(x >= .08)*.3    # khí xì
    bubbles(s, 14, .12, .3, 700, 1700, .14)
    return band(s, 70, 9000)

def hurt_bite():                      # 6: bị cắn/quật, "phập" nặng và gằn
    x = t(.34)
    crunch = np.zeros(len(x))
    for start in (0, .022, .047, .066):
        y = np.clip(x - start, 0, None)
        crunch += noise(x, 300, 2600)*env(y, .001, .012)*(x >= start)
    growl = np.tanh(4*sweep(x, 130, 65, .08))*(1 + .7*np.sin(2*np.pi*38*x))*env(x, .004, .09)*.55
    s = crunch*.9 + growl + sweep(x, 180, 42, .025)*env(x, .002, .08)
    bubbles(s, 7, .1, .18, 250, 700, .2)
    return echo(band(np.tanh(s*1.3), 45, 3200), .055, .22)

for name, fn in (('dau_4_chap_dien', hurt_short), ('dau_5_nut_giap', hurt_crack), ('dau_6_bi_can', hurt_bite)):
    save_hurt(f'{sys.argv[1]}/{name}.wav', fn())


# ---------- nạp đạn (dài đúng 1,5 s = reloadTime) ----------
def put(out, at, sig):
    k = int(SR*at); m = min(len(sig), len(out)-k)
    out[k:k+m] += sig[:m]

def click(lo, hi, decay, body=0.0, d=.09):
    y = t(d)
    s = noise(y, lo, hi)*env(y, .0004, decay)
    if body: s += sweep(y, body*2, body, .01)*env(y, .001, .025)*.8
    return s

def reload_mag():                     # 1: tháo băng, lắp băng, lên đạn
    out = np.zeros(int(SR*1.5))
    put(out, .04, click(900, 5000, .012, 160))             # nhả chốt
    y = t(.18); put(out, .11, noise(y, 600, 2600)*np.sin(np.pi*y/.18)**2*.3)   # băng trượt ra
    put(out, .62, click(500, 3500, .02, 110))              # băng mới vào
    put(out, .71, click(1200, 6000, .008, 220)*.7)
    put(out, 1.14, click(1500, 7000, .012)*.8)             # lên đạn
    put(out, 1.27, click(700, 5000, .022, 140))
    bubbles(out, 10, .2, .5, 600, 1500, .09)
    return band(out, 80, 7000)

def reload_charge():                  # 2: nạp lõi năng lượng, rít tăng dần rồi "ting"
    out = np.zeros(int(SR*1.5))
    put(out, .02, click(800, 4000, .015, 150))
    y = t(1.12)
    rise = 180 + 760*(y/1.12)**1.7
    ph = 2*np.pi*np.cumsum(rise)/SR
    whine = (np.sin(ph) + .4*np.sin(2.01*ph))*np.clip(y/.15, 0, 1)*np.clip((1.12-y)/.05, 0, 1)
    put(out, .14, whine*(.6 + .4*np.sin(2*np.pi*np.cumsum(6 + 14*y)/SR))*.32)
    z = t(.22)
    put(out, 1.27, (np.sin(2*np.pi*1320*z) + .6*np.sin(2*np.pi*1980*z))*env(z, .002, .06)*.55)
    put(out, 1.27, click(2000, 8000, .008)*.5)
    return band(out, 70, 8000)

def reload_water():                   # 3: xả nước, lắp bình khí nén, chốt "cạch"
    out = np.zeros(int(SR*1.5))
    put(out, .03, click(400, 2500, .02, 120))
    y = t(.42); put(out, .1, noise(y, 1500, 6000)*env(y, .02, .12)*.45)          # xì khí
    bubbles(out, 42, .12, .6, 350, 1300, .2)
    put(out, .8, click(250, 2000, .03, 90))                # bình mới vào
    y = t(.25); put(out, .9, noise(y, 2000, 7000)*np.clip(y/.2, 0, 1)**2*np.clip((.25-y)/.02, 0, 1)*.3)
    put(out, 1.2, click(900, 4500, .012, 180))
    put(out, 1.31, click(600, 3500, .025, 100))
    return band(out, 60, 6000)

for name, fn in (('nap_1_bang_dan', reload_mag), ('nap_2_nang_luong', reload_charge), ('nap_3_binh_khi', reload_water)):
    s = fn()
    s = s/np.abs(s).max()*.8
    fade = int(SR*.02); s[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(f'{sys.argv[1]}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((s*32767).astype('<i2').tobytes())
    print(name, round(len(s)/SR, 2), 's')


def beep(f, d, gain=.4):
    y = t(d)
    return np.tanh(2*np.sin(2*np.pi*f*y))*np.sin(np.pi*y/d)**.4*gain

def reload_digital():                 # 4: máy đếm đạn điện tử, bíp dồn rồi chốt
    out = np.zeros(int(SR*1.5))
    put(out, .03, click(900, 5000, .012, 170))
    at, gap, f = .16, .15, 620.0
    while at < 1.12:                                  # bíp nhanh dần, cao dần
        put(out, at, beep(f, .035, .3))
        put(out, at, click(3000, 9000, .003)*.2)
        at += gap; gap *= .86; f *= 1.07
    put(out, 1.2, beep(1175, .08, .5)); put(out, 1.3, beep(1760, .14, .55))
    return band(out, 100, 8000)

def reload_magnet():                  # 5: cuộn từ quay lên, từng viên nạp "tạch tạch"
    out = np.zeros(int(SR*1.5))
    y = t(1.2)
    ph = 2*np.pi*np.cumsum(55 + 190*(y/1.2)**2)/SR
    motor = np.tanh(3*np.sin(ph))*(.55 + .45*np.sin(3*ph/4))
    put(out, .06, motor*np.clip(y/.2, 0, 1)*np.clip((1.2-y)/.08, 0, 1)*.3)
    for i in range(12):
        put(out, .22 + i*.078, click(1400, 6500, .006, 200 + i*14)*.45)
    put(out, 1.3, click(500, 4000, .03, 110))
    bubbles(out, 12, .2, .9, 500, 1400, .09)
    return band(out, 60, 6500)

def reload_heavy():                   # 6: khoá nòng nặng, kéo - đóng "cà-chạch"
    out = np.zeros(int(SR*1.5))
    def slam(at, gain, pitch):
        y = t(.22)
        metal = sum(np.sin(2*np.pi*f*pitch*y) for f in (410, 930, 1610))/3*env(y, .001, .04)
        put(out, at, (noise(y, 300, 4500)*env(y, .0005, .022) + metal*.6 + sweep(y, 150, 55, .02)*env(y, .001, .05))*gain)
    slam(.04, .7, 1.1)
    y = t(.3); put(out, .2, noise(y, 400, 1800)*np.sin(np.pi*y/.3)*.22)      # kéo khoá
    slam(.52, .85, .85)
    y = t(.18); put(out, .92, noise(y, 800, 3200)*np.clip(y/.15, 0, 1)*np.clip((.18-y)/.02, 0, 1)*.25)
    slam(1.12, 1.0, 1.0)
    return echo(band(out, 50, 6000), .05, .2, tail=0)

for name, fn in (('nap_4_dien_tu', reload_digital), ('nap_5_cuon_tu', reload_magnet), ('nap_6_khoa_nong', reload_heavy)):
    s = fn()
    s = s/np.abs(s).max()*.8
    fade = int(SR*.02); s[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(f'{sys.argv[1]}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((s*32767).astype('<i2').tobytes())
    print(name, round(len(s)/SR, 2), 's')


# ---------- đạn trúng mục tiêu (ngắn để bắn liên tục không dính) ----------
def hit_flesh():                      # 1: "phụp" vào thịt, bọt bật ra
    x = t(.18)
    s = sweep(x, 420, 90, .02)*env(x, .001, .04)*1.2 + noise(x, 300, 2200)*env(x, .0005, .018)*.8
    bubbles(s, 6, .025, .09, 600, 1500, .2)
    return band(np.tanh(s*1.3), 60, 3500)

def hit_spark():                      # 2: tia năng lượng nổ "xẹt"
    x = t(.2)
    s = noise(x, 2000, 9000)*env(x, .0003, .03)*(1 + .8*np.sign(np.sin(2*np.pi*95*x)))*.5
    s += sweep(x, 2600, 500, .02)*env(x, .001, .035)*.7 + sweep(x, 220, 80, .02)*env(x, .001, .04)*.6
    return echo(band(s, 100, 9000), .03, .25, n=2, tail=.05)

def hit_tick():                       # 3: "cốc" đanh, ting nhẹ báo trúng
    x = t(.16)
    s = noise(x, 900, 5000)*env(x, .0003, .008) + sweep(x, 700, 200, .012)*env(x, .001, .025)*.9
    ting = (np.sin(2*np.pi*1760*x) + .5*np.sin(2*np.pi*2640*x))*env(x, .001, .045)*.35
    return band(s + ting, 150, 8000)

def save_hit(path, shot):
    shot = shot/np.abs(shot).max()*.8
    fade = int(SR*.01); shot[-fade:] *= np.linspace(1, 0, fade)
    step = int(SR*.25)                                  # đúng nhịp bắn
    demo = np.zeros(int(SR*.8) + step*3 + len(shot))
    demo[:len(shot)] += shot
    for i in range(4):
        k = int(SR*.8) + step*i
        demo[k:k+len(shot)] += shot
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(demo, -1, 1)*32767).astype('<i2').tobytes())
    print(path, round(len(shot)/SR, 3), 's')

for name, fn in (('trung_1_phup', hit_flesh), ('trung_2_xet', hit_spark), ('trung_3_coc', hit_tick)):
    save_hit(f'{sys.argv[1]}/{name}.wav', fn())


# ---------- cá đỏ cắn trúng ----------
def bite_crunch():                    # 1: "rộp" hai hàm sập, giáp kêu rắc
    x = t(.3)
    s = np.zeros(len(x))
    for start, g in ((0, 1.0), (.028, .7), (.055, .85)):
        y = np.clip(x - start, 0, None)
        s += noise(x, 500, 4200)*env(y, .0004, .011)*(x >= start)*g
    s += sweep(x, 210, 60, .02)*env(x, .001, .06)
    return echo(band(np.tanh(s*1.6), 60, 5500), .04, .2)

def bite_snap():                      # 2: "phập" đanh, răng nghiến kim loại
    x = t(.3)
    s = noise(x, 1200, 7000)*env(x, .0003, .012)*1.2 + sweep(x, 320, 80, .015)*env(x, .001, .04)
    grind = (np.sin(2*np.pi*1150*x) + .7*np.sin(2*np.pi*1730*x))*(1 + np.sign(np.sin(2*np.pi*60*x)))/2
    y = np.clip(x - .03, 0, None)
    s += grind*env(y, .004, .06)*(x >= .03)*.22
    return echo(band(s, 100, 8000), .035, .22)

def bite_growl():                     # 3: gầm ngắn rồi ngoạm
    x = t(.4)
    growl = np.tanh(5*sweep(x, 170, 85, .08))*(1 + .8*np.sin(2*np.pi*31*x))*np.sin(np.pi*np.clip(x/.14, 0, 1))*.6
    y = np.clip(x - .11, 0, None)
    chomp_ = (noise(x, 250, 2800)*env(y, .0005, .02) + sweep(y, 190, 48, .02)*env(y, .001, .07))*(x >= .11)*1.2
    out = band(growl + chomp_, 50, 3200)
    bubbles(out, 10, .14, .18, 350, 900, .18)
    return echo(out, .05, .2)

def save_bite(path, shot):
    shot = shot/np.abs(shot).max()*.8
    fade = int(SR*.015); shot[-fade:] *= np.linspace(1, 0, fade)
    gap = int(SR*.9)
    demo = np.zeros(gap + len(shot))
    demo[:len(shot)] += shot; demo[gap:] += shot
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(demo, -1, 1)*32767).astype('<i2').tobytes())
    print(path, round(len(shot)/SR, 3), 's')

for name, fn in (('can_1_rop', bite_crunch), ('can_2_phap', bite_snap), ('can_3_gam', bite_growl)):
    save_bite(f'{sys.argv[1]}/{name}.wav', fn())


def snarl(x, f0, f1, rough, depth=1.0):
    """Tiếng gầm: răng cưa trượt cao độ, rung mạnh, qua méo và các dải cộng hưởng cổ họng."""
    f = f1 + (f0 - f1)*np.exp(-x/.12) + 12*np.sin(2*np.pi*11*x) + 9*band(rng.standard_normal(len(x)), 5, 40)*8
    ph = np.cumsum(f)/SR
    saw = 2*(ph % 1) - 1
    am = 1 + depth*np.sin(2*np.pi*np.cumsum(rough + 8*np.sin(2*np.pi*3*x))/SR)
    src = np.tanh(3.5*(saw + .5*noise(x, 80, 1500))*am)
    return band(src, 250, 750)*1.3 + band(src, 900, 1600)*.8 + band(src, 45, 220)

def chomps(x, times, lo, hi, gain=1.0):
    s = np.zeros(len(x))
    for start, g in times:
        y = np.clip(x - start, 0, None); on = x >= start
        s += (noise(x, lo, hi)*env(y, .0004, .016) + sweep(y, 180, 40, .018)*env(y, .001, .07)*1.2)*on*g*gain
    return s

def bite_beast():                     # 4: gầm trầm như thú rồi ngoạm mạnh
    x = t(.6)
    s = snarl(x, 190, 68, 34)*np.clip(x/.04, 0, 1)*np.exp(-np.clip(x - .22, 0, None)/.1)*.9
    s += chomps(x, ((.13, 1.0), (.17, .8)), 200, 3500, 1.4)
    return echo(band(np.tanh(s*1.7), 40, 4500), .055, .28)

def bite_shriek():                    # 5: rít chói lao tới rồi "phập"
    x = t(.55)
    f = 520 + 900*np.sin(np.pi*np.clip(x/.2, 0, 1)) + 70*np.sin(2*np.pi*43*x)
    ph = 2*np.pi*np.cumsum(f)/SR
    scream = np.tanh(4*(np.sin(ph) + .7*np.sin(1.49*ph) + .6*noise(x, 1500, 5000)))
    s = band(scream, 500, 5500)*np.clip(x/.025, 0, 1)*np.exp(-np.clip(x - .17, 0, None)/.05)*.55
    s += snarl(x, 160, 70, 46)*np.clip((x - .1)/.05, 0, 1)*np.exp(-np.clip(x - .28, 0, None)/.08)*.55
    s += chomps(x, ((.18, 1.0), (.215, .7)), 600, 6000, 1.4)
    return echo(band(np.tanh(s*1.5), 45, 7000), .06, .3)

def bite_maul():                      # 6: ngoạm lắc liên hồi, xương răng nghiến
    x = t(.65)
    s = chomps(x, ((0, 1.0), (.09, .75), (.17, .9), (.27, .6)), 250, 3000, 1.3)
    shake = .5 + .5*np.abs(np.sin(2*np.pi*11*x))
    s += snarl(x, 130, 75, 26, 1.0)*shake*np.clip(x/.02, 0, 1)*np.exp(-np.clip(x - .3, 0, None)/.09)*.75
    for _ in range(26):                                      # tiếng nghiến lạo xạo
        y = t(.012); k = int(SR*rng.uniform(.01, .34))
        s[k:k+len(y)] += noise(y, 1500, 6000)*env(y, .0003, .003)*rng.uniform(.2, .55)
    return echo(band(np.tanh(s*1.7), 40, 5000), .05, .24)

for name, fn in (('can_4_thu_du', bite_beast), ('can_5_rit', bite_shriek), ('can_6_nghien', bite_maul)):
    save_bite(f'{sys.argv[1]}/{name}.wav', fn())


# ---------- kỹ năng: cá mập lao đi ----------
def shark_roar():                     # 1: gầm vang trầm, nước cuộn, ngoạm ở cuối
    x = t(1.1)
    s = snarl(x, 150, 55, 28)*np.clip(x/.12, 0, 1)*np.exp(-np.clip(x - .55, 0, None)/.17)*1.1
    s += moving_noise(x, 250, 2200, .3)*swell(x, .28, .25)*.55
    s += sweep(x, 90, 45, .3)*swell(x, .15, .3)*.7
    s += chomps(x, ((.72, 1.0), (.75, .6)), 200, 3000, 1.0)
    bubbles(s, 30, .15, .75, 300, 900, .16)
    return echo(band(np.tanh(s*1.6), 35, 3800), .09, .35, tail=.2)

def shark_charge():                   # 2: tụ lực cầu vồng rồi "vút" phóng ra kèm tiếng gầm
    x = t(1.1)
    ch = np.sin(2*np.pi*(220*x + 2100*x*x))*np.clip(x/.05, 0, 1)*(x < .25)*(x/.25)
    for f_ in (523, 659, 784, 1047):                               # hợp âm lấp lánh
        ch += np.sin(2*np.pi*f_*x)*env(x, .15, .12)*.1
    y = np.clip(x - .25, 0, None); on = x >= .25
    boom = sweep(y, 200, 40, .08)*env(y, .004, .2)*1.2*on
    zoom = moving_noise(x, 5000, 350, .35, 2.0)*env(y, .03, .22)*on*.7
    roar = snarl(x, 210, 75, 40)*np.clip(y/.06, 0, 1)*np.exp(-np.clip(x - .65, 0, None)/.13)*on*.75
    return echo(band(np.tanh((ch*.6 + boom + zoom + roar)*1.4), 40, 7000), .08, .32, tail=.2)

def shark_frenzy():                   # 3: rít hung dữ, đớp liên hồi khi lao đi
    x = t(1.0)
    s = snarl(x, 260, 90, 52, 1.0)*np.clip(x/.04, 0, 1)*np.exp(-np.clip(x - .5, 0, None)/.16)
    f_ = 420 + 500*np.sin(np.pi*np.clip(x/.35, 0, 1))
    s += np.tanh(4*np.sin(2*np.pi*np.cumsum(f_)/SR))*band(noise(x, 900, 4000), 700, 4500)*env(x, .02, .18)*.8
    s += moving_noise(x, 3500, 500, .25)*swell(x, .1, .25)*.5
    s += chomps(x, ((.2, .8), (.42, .9), (.62, 1.0), (.66, .6)), 400, 5000, 1.0)
    bubbles(s, 18, .2, .65, 500, 1300, .12)
    return echo(band(np.tanh(s*1.7), 45, 6000), .07, .3, tail=.18)

for name, fn in (('camap_1_gam', shark_roar), ('camap_2_phong', shark_charge), ('camap_3_cuong', shark_frenzy)):
    s = fn()
    s = s/np.abs(s).max()*.85
    fade = int(SR*.08); s[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(f'{sys.argv[1]}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((s*32767).astype('<i2').tobytes())
    print(name, round(len(s)/SR, 2), 's')


# ---------- tiếng gầm kiểu con vật thật (nguồn rung thanh quản + cộng hưởng cổ họng di chuyển) ----------
def voice(x, f0, rough=.18, breath=.35):
    """Chuỗi xung không đều (khàn) + hơi thở; f0 là mảng cao độ theo thời gian."""
    jitter = band(rng.standard_normal(len(x)), 8, 45); jitter /= np.abs(jitter).max()
    ph = np.cumsum(f0*(1 + rough*jitter))/SR
    pulse = np.exp(-((ph % 1)/.16)) - .16                       # xung thanh quản
    sub = np.exp(-(((ph*.5) % 1)/.1)) - .1                      # hạ âm một quãng tám: tiếng rền
    am = 1 + .55*np.sin(2*np.pi*np.cumsum(23 + 9*jitter)/SR)
    return (pulse + .7*sub)*am + breath*noise(x, 200, 3500)*(.6 + pulse)

def throat(sig, tracks, hop=256, size=2048):
    """Lọc qua các formant thay đổi theo thời gian. tracks: [(mảng Hz, độ rộng, độ lớn)]."""
    win = np.hanning(size); out = np.zeros(len(sig) + size); norm = np.zeros_like(out)
    padded = np.concatenate([sig, np.zeros(size)]); freq = np.fft.rfftfreq(size, 1/SR)
    for i in range(0, len(sig), hop):
        seg = padded[i:i+size]*win
        g = .03 + sum(a/(1 + ((freq - f[min(i + size//2, len(f) - 1)])/bw)**2) for f, bw, a in tracks)
        out[i:i+size] += np.fft.irfft(np.fft.rfft(seg)*g, size)*win
        norm[i:i+size] += win**2
    return (out/np.maximum(norm, 1e-6))[:len(sig)]

def curve_(x, pts): return np.interp(x, [p[0] for p in pts], [p[1] for p in pts])

def roar(d, pitch, f1, f2, envelope, rough=.18, breath=.35, drive=2.2):
    x = t(d)
    src = voice(x, curve_(x, pitch), rough, breath)
    s = throat(src, [(curve_(x, f1), 110, 1.0), (curve_(x, f2), 180, .65), (np.full(len(x), 2500.0), 350, .2)])
    s = np.tanh(drive*s/np.abs(s).max()*1.6)*curve_(x, envelope)
    return x, s + sweep(x, 70, 38, .5)*curve_(x, envelope)*.35

def real_1():                         # gầm dài, to dần rồi tắt: cá mập khổng lồ
    x, s = roar(1.6, [(0,55),(.25,95),(.8,78),(1.6,42)], [(0,260),(.35,640),(1.0,520),(1.6,250)],
                [(0,700),(.35,1150),(1.0,950),(1.6,600)], [(0,0),(.22,1),(.9,.85),(1.6,0)], rough=.22)
    return echo(band(s, 35, 4200), .11, .38, tail=.35)

def real_2():                         # hai tiếng gầm cụt "HỰ - GRAAA"
    x, s = roar(1.35, [(0,70),(.18,120),(.3,70),(.42,90),(.6,150),(1.35,60)], [(0,300),(.15,600),(.3,300),(.6,800),(1.35,350)],
                [(0,800),(.15,1100),(.3,700),(.6,1500),(1.35,800)], [(0,0),(.04,.8),(.2,.55),(.3,.05),(.4,.2),(.5,1),(.95,.7),(1.35,0)], rough=.26, breath=.45, drive=2.8)
    s += chomps(x, ((1.0, .8),), 200, 2500)
    return echo(band(s, 40, 5000), .08, .3, tail=.3)

def real_3():                         # gầm nghe dưới nước: trầm, nghẹt, bọt trào
    x, s = roar(1.5, [(0,45),(.3,72),(1.0,60),(1.5,35)], [(0,200),(.4,430),(1.0,380),(1.5,180)],
                [(0,500),(.4,780),(1.0,700),(1.5,420)], [(0,0),(.2,1),(.95,.9),(1.5,0)], rough=.25, breath=.3, drive=2.4)
    s += moving_noise(x, 150, 900, .4)*swell(x, .4, .35)*.3
    bubbles(s, 55, .1, 1.2, 200, 750, .22)
    return echo(band(s, 30, 1600), .12, .42, tail=.35)

for name, fn in (('camap_4_khong_lo', real_1), ('camap_5_gam_cut', real_2), ('camap_6_duoi_nuoc', real_3)):
    s = fn()
    s = s/np.abs(s).max()*.9
    fade = int(SR*.12); s[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(f'{sys.argv[1]}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((s*32767).astype('<i2').tobytes())
    print(name, round(len(s)/SR, 2), 's')


def shark_charge_long(T=.6):          # tiếng số 2 với đoạn tụ lực dài 0,6 s cho khớp animation
    x = t(T + .95)
    on_c = x < T
    k = (1270 - 220)/(2*T)
    ch = np.sin(2*np.pi*(220*x + k*x*x))*np.clip(x/.05, 0, 1)*on_c*(x/T)**.8
    ch += .35*np.sin(2*np.pi*(110*x + k*.5*x*x))*on_c*(x/T)*(.6 + .4*np.sin(2*np.pi*np.cumsum(8 + 30*np.clip(x/T, 0, 1))/SR))
    ch += moving_noise(x, 400, 4000, .9)*on_c*(x/T)**2*.3
    for i, f_ in enumerate((523, 659, 784, 1047)):                  # hợp âm lấp lánh vào dần
        y0 = np.clip(x - i*T/5, 0, None)
        ch += np.sin(2*np.pi*f_*x)*np.minimum(y0/.05, 1)*on_c*.09
    y = np.clip(x - T, 0, None); on = x >= T
    boom = sweep(y, 200, 40, .08)*env(y, .004, .2)*1.2*on
    zoom = moving_noise(x, 5000, 350, .8, 2.0)*env(y, .03, .22)*on*.7
    roar_ = snarl(x, 210, 75, 40)*np.clip(y/.06, 0, 1)*np.exp(-np.clip(x - T - .4, 0, None)/.13)*on*.75
    return echo(band(np.tanh((ch*.6 + boom + zoom + roar_)*1.4), 40, 7000), .08, .32, tail=.2)

s = shark_charge_long()
s = s/np.abs(s).max()*.85
fade = int(SR*.08); s[-fade:] *= np.linspace(1, 0, fade)
with wave.open(f'{sys.argv[1]}/camap_2_tuluc.wav', 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((s*32767).astype('<i2').tobytes())
print('camap_2_tuluc', round(len(s)/SR, 2), 's')


# ---------- sứa phóng điện: 0,8 s tụ (khớp windupTime) rồi bắn ----------
CHG = .8

def crackle(x, rate, lo=1500, hi=9000):
    """Lách tách: các xung điện ngẫu nhiên, mật độ theo mảng rate (xung mỗi giây)."""
    hits = (rng.random(len(x)) < rate/SR).astype(float)*rng.uniform(.4, 1, len(x))
    y = t(.006); k = noise(y, lo, hi)*env(y, .0002, .0015)
    return np.convolve(hits, k)[:len(x)]

def buzz(x, f0):
    """Tiếng rè của hồ quang: xung vuông méo, cao độ theo mảng f0."""
    ph = np.cumsum(f0)/SR
    s = np.sign(np.sin(2*np.pi*ph))*.6 + np.sin(2*np.pi*ph*2.01)*.4
    return s*(.65 + .35*np.sign(np.sin(2*np.pi*np.cumsum(60 + 25*np.sin(2*np.pi*7*x))/SR)))

def jelly_arc():                      # 1: lách tách dồn dập rồi "XẸT" đanh
    x = t(CHG + .65); c = np.clip(x/CHG, 0, 1); on = x < CHG; y = np.clip(x - CHG, 0, None); f_ = x >= CHG
    s = crackle(x, 20 + 260*c**2)*on*(.3 + .9*c) + buzz(x, 70 + 150*c**2)*c**2*on*.22
    s += noise(x, 1500, 11000)*env(y, .0004, .09)*f_*1.3 + buzz(x, 900*np.exp(-y/.07) + 90)*env(y, .001, .12)*f_*.6
    s += sweep(y, 160, 45, .05)*env(y, .002, .14)*f_*1.0 + crackle(x, 220*np.exp(-y/.16))*f_*.8
    return echo(band(np.tanh(s*1.3), 60, 10000), .055, .25, tail=.15)

def jelly_wet():                      # 2: điện dưới nước: ù rền, bọt sủi, nổ "bùm-zzz"
    x = t(CHG + .7); c = np.clip(x/CHG, 0, 1); on = x < CHG; y = np.clip(x - CHG, 0, None); f_ = x >= CHG
    hum = np.tanh(3*(np.sin(2*np.pi*np.cumsum(55 + 85*c**1.5)/SR) + .6*np.sin(2*np.pi*np.cumsum(111 + 170*c**1.5)/SR)))
    s = hum*c**1.3*on*.55 + crackle(x, 10 + 90*c, 600, 3500)*on*.7
    s += sweep(y, 240, 40, .06)*env(y, .003, .2)*f_*1.3 + buzz(x, 140 + 260*np.exp(-y/.12))*env(y, .002, .2)*f_*.45
    s += crackle(x, 150*np.exp(-y/.2), 500, 4000)*f_
    bubbles(s, 34, .15, 1.1, 250, 950, .17)
    return echo(band(np.tanh(s*1.4), 40, 3600), .09, .36, tail=.2)

def jelly_scifi():                    # 3: rít nạp năng lượng, "píu" ba tia liền nhau
    x = t(CHG + .65); c = np.clip(x/CHG, 0, 1); on = x < CHG
    whine = np.sin(2*np.pi*np.cumsum(260 + 1500*c**2)/SR)*(.6 + .4*np.sin(2*np.pi*np.cumsum(10 + 45*c)/SR))
    s = whine*c*on*.42 + crackle(x, 90*c**2)*on*.6
    for i, at in enumerate((CHG, CHG + .055, CHG + .11)):           # ba tia
        y = np.clip(x - at, 0, None); g_ = x >= at
        s += sweep(y, 3200 - i*350, 280, .035)*env(y, .001, .075)*g_*.6 + noise(x, 2000, 9000)*env(y, .0004, .03)*g_*.55
    y = np.clip(x - CHG, 0, None); f_ = x >= CHG
    s += buzz(x, 190 + 0*x)*env(y, .01, .16)*f_*.3 + sweep(y, 150, 55, .04)*env(y, .002, .09)*f_*.8
    return echo(band(s, 80, 9500), .065, .3, tail=.18)

for name, fn in (('sua_1_ho_quang', jelly_arc), ('sua_2_duoi_nuoc', jelly_wet), ('sua_3_nang_luong', jelly_scifi)):
    s = fn()
    s = s/np.abs(s).max()*.82
    fade = int(SR*.06); s[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(f'{sys.argv[1]}/{name}.wav', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((s*32767).astype('<i2').tobytes())
    print(name, round(len(s)/SR, 2), 's')


# ---------- cua cam ----------
# Đòn kẹp: rít dang càng trong CRAB_WIND giây (bằng windupTime) rồi hai càng sập. Đỡ đạn: một tiếng ngắn.
CRAB_WIND = .55

def ticks(out, start, end, count, lo, hi, gain):
    """Khớp giáp lách cách, dồn dần về cuối."""
    for i in range(count):
        at = start + (end - start)*(i/count)**.6
        put(out, at, click(lo, hi, .006, body=0, d=.03)*gain*(.45 + .55*i/count))

def ring(x, freqs, decay):
    return sum(np.sin(2*np.pi*f*x)*np.exp(-x/(decay/(1 + i*.5))) for i, f in enumerate(freqs))/len(freqs)

def crab_stone_attack():              # 1: khớp đá kẽo kẹt rồi "CỐP" nặng
    out = np.zeros(int(SR*1.0))
    ticks(out, .02, CRAB_WIND - .03, 16, 500, 2600, .55)
    x = t(CRAB_WIND)
    put(out, 0, noise(x, 90, 420)*(x/CRAB_WIND)**2*.45)
    y = t(.4)
    hit = noise(y, 600, 5000)*env(y, .0005, .022)*1.1 + sweep(y, 230, 55, .03)*env(y, .002, .1)*1.3
    put(out, CRAB_WIND, np.tanh(hit*1.8))
    put(out, CRAB_WIND + .045, click(900, 3500, .02, body=180, d=.12)*.6)
    return echo(band(out, 40, 6000), .07, .28)

def crab_stone_block():
    x = t(.22)
    s = noise(x, 400, 2200)*env(x, .0005, .018) + sweep(x, 420, 150, .012)*env(x, .001, .045)*1.1
    return echo(np.tanh(s*1.5), .04, .2)

def crab_metal_attack():              # 2: càng nghiến kim loại rồi "KENG-RẬP"
    out = np.zeros(int(SR*1.1))
    x = t(CRAB_WIND)
    rasp = noise(x, 1500, 6000)*(.5 + .5*np.sign(np.sin(2*np.pi*np.cumsum(28 + 60*x/CRAB_WIND)/SR)))
    put(out, 0, (rasp*.35 + np.sin(2*np.pi*np.cumsum(180 + 520*(x/CRAB_WIND)**2)/SR)*.25)*(x/CRAB_WIND))
    y = t(.45)
    hit = noise(y, 1200, 9000)*env(y, .0005, .015) + sweep(y, 170, 60, .025)*env(y, .002, .08)*1.2 \
        + ring(y, (610, 1370, 2210, 3490), .16)*1.3
    put(out, CRAB_WIND, np.tanh(hit*1.7))
    return echo(out, .06, .3)

def crab_metal_block():
    x = t(.3)
    s = noise(x, 2500, 10000)*env(x, .0003, .006)*.9 + ring(x, (1480, 2350, 3920), .07)*1.2 \
        + sweep(x, 3600, 1700, .05)*env(x, .002, .06)*.25          # viên đạn văng ra
    return echo(s, .045, .25)

def crab_beast_attack():              # 3: rít sùi bọt, gằn rồi ngoạm
    out = np.zeros(int(SR*1.1))
    x = t(CRAB_WIND)
    put(out, 0, noise(x, 2500, 8000)*(x/CRAB_WIND)**1.5*(.6 + .4*np.sin(2*np.pi*34*x))*.45)
    put(out, .08, snarl(t(CRAB_WIND - .08), 75, 150, 1.0)*np.linspace(.15, .8, len(t(CRAB_WIND - .08))))
    bubbles(out, 14, .05, CRAB_WIND - .1, 350, 900, .3)
    y = t(.4)
    hit = noise(y, 300, 4000)*env(y, .001, .03) + sweep(y, 160, 45, .035)*env(y, .002, .11)*1.4
    put(out, CRAB_WIND, np.tanh(hit*2.2))
    put(out, CRAB_WIND + .06, click(700, 3000, .018, body=140, d=.1)*.7)
    return echo(band(out, 40, 7000), .08, .3)

def crab_beast_block():
    x = t(.26)
    s = sweep(x, 260, 80, .02)*env(x, .002, .06)*1.3 + noise(x, 150, 1200)*env(x, .001, .035)*.8 \
        + np.sin(2*np.pi*(1900*x + 1400*x*x))*env(x, .003, .05)*.22
    bubbles(s, 3, .04, .1, 500, 900, .25)
    return echo(np.tanh(s*1.4), .05, .25)

def save_crab(path, attack, block):
    attack = attack/np.abs(attack).max()*.85
    block = block/np.abs(block).max()*.7
    demo = np.zeros(int(SR*3.4))
    put(demo, .1, attack)
    for i in range(3):                               # ba viên đạn liên tiếp, đúng nhịp súng
        put(demo, 1.7 + .25*i, block)
    put(demo, 2.65, block)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(demo, -1, 1)*32767).astype('<i2').tobytes())
    print(path)
    return attack, block

def save_clip(path, sig):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(sig, -1, 1)*32767).astype('<i2').tobytes())
    print(path)

for name, attack, block in (('cua_1_da', crab_stone_attack, crab_stone_block),
                            ('cua_2_kim_loai', crab_metal_attack, crab_metal_block),
                            ('cua_3_quai_thu', crab_beast_attack, crab_beast_block)):
    clips = save_crab(f'{sys.argv[1]}/{name}.wav', attack(), block())
    if name == 'cua_1_da':                                # nhóm chọn bộ 1
        save_clip(f'{sys.argv[1]}/crab_orange_attack.wav', clips[0])
        save_clip(f'{sys.argv[1]}/crab_orange_block.wav', clips[1])


# ---------- điểm hồi oxy (trai ngậm bóng khí) ----------
# Mỗi bộ: tiếng nạp (bóng vỡ, hít khí) và tiếng báo trai đã mở lại.
def blip(f, d, rise=5.0, gain=1.0):
    y = t(d)
    return np.sin(2*np.pi*(f*y + f*rise*y*y))*np.sin(np.pi*y/d)**2*gain

def bell(f, d, decay, gain=1.0):
    y = t(d)
    return sum(a*np.sin(2*np.pi*f*r*y)*np.exp(-y/(decay/r)) for r, a in ((1, 1.0), (2.76, .45), (5.4, .2)))*np.minimum(y/.003, 1)*gain

def oxy_bubble_use():                 # 1: "bóc" bóng vỡ rồi bọt ùa vào "ùng ục"
    out = np.zeros(int(SR*1.0))
    y = t(.09)
    put(out, 0, sweep(y, 900, 240, .012)*env(y, .0008, .022)*1.3 + noise(y, 800, 5000)*env(y, .0005, .008)*.6)
    bubbles(out, 34, .05, .55, 320, 1100, .55)
    x = t(.8)
    put(out, .05, noise(x, 200, 1400)*np.sin(np.pi*x/.8)**2*.22)
    for i, f in enumerate((420, 560, 750)):
        put(out, .5 + .09*i, blip(f, .09, 4, .5))
    return echo(band(out, 60, 5000), .06, .25)

def oxy_bubble_ready():
    out = np.zeros(int(SR*.6))
    put(out, 0, blip(520, .1, 5, .8)); put(out, .11, blip(780, .16, 6, 1.0))
    bubbles(out, 6, .1, .25, 700, 1300, .3)
    return echo(out, .07, .3)

def oxy_breath_use():                 # 2: hít sâu qua bình khí, có tiếng nạp đầy dần
    out = np.zeros(int(SR*1.15))
    y = t(.07); put(out, 0, click(500, 4000, .012, body=240, d=.07))
    x = t(.85)
    shape = np.minimum(x/.45, 1)**1.4*np.clip((.85 - x)/.25, 0, 1)
    put(out, .05, moving_noise(x, 600, 3600, .35)*shape*.9)
    put(out, .05, (np.sin(2*np.pi*np.cumsum(260 + 320*(x/.85))/SR) + .4*np.sin(2*np.pi*np.cumsum(520 + 640*(x/.85))/SR))*shape*.18)
    bubbles(out, 10, .65, .3, 500, 1000, .35)
    put(out, .9, click(900, 5000, .01, body=330, d=.08)*.8)
    return echo(out, .05, .18)

def oxy_breath_ready():
    out = np.zeros(int(SR*.7))
    ticks(out, 0, .14, 5, 500, 2400, .45)               # vỏ trai hé kẽo kẹt
    put(out, .15, bell(1320, .45, .12, .7))
    bubbles(out, 5, .15, .2, 600, 1100, .3)
    return echo(out, .06, .25)

def oxy_crystal_use():                # 3: chuỗi chuông pha lê đi lên, lấp lánh kiểu "hồi phục"
    out = np.zeros(int(SR*1.2))
    for i, f in enumerate((523, 659, 784, 1047, 1319)):
        put(out, .02 + .085*i, bell(f, .6, .16, .55 + .1*i))
    x = t(.9)
    put(out, .05, noise(x, 4000, 11000)*np.sin(np.pi*x/.9)**2*(.6 + .4*np.sin(2*np.pi*13*x))*.14)
    put(out, 0, np.sin(2*np.pi*np.cumsum(130 + 180*(x/.9))/SR)*np.sin(np.pi*x/.9)*.3)
    bubbles(out, 9, .1, .5, 600, 1400, .2)
    return echo(out, .09, .35)

def oxy_crystal_ready():
    out = np.zeros(int(SR*.8))
    put(out, 0, bell(1047, .5, .16, .6)); put(out, .12, bell(1568, .6, .2, .8))
    return echo(out, .09, .35)

def save_oxy(path, use, ready):
    use = use/np.abs(use).max()*.8
    ready = ready/np.abs(ready).max()*.6
    demo = np.zeros(int(SR*3.0))
    put(demo, .1, use)
    put(demo, 2.0, ready)
    save_clip(path, demo)
    return use, ready

for name, use, ready in (('oxy_1_bong_bong', oxy_bubble_use, oxy_bubble_ready),
                         ('oxy_2_hit_khi', oxy_breath_use, oxy_breath_ready),
                         ('oxy_3_pha_le', oxy_crystal_use, oxy_crystal_ready)):
    clips = save_oxy(f'{sys.argv[1]}/{name}.wav', use(), ready())
    if name == 'oxy_1_bong_bong':                         # nhóm chọn bộ 1
        save_clip(f'{sys.argv[1]}/oxygen_use.wav', clips[0])
        save_clip(f'{sys.argv[1]}/oxygen_ready.wav', clips[1])


# ---------- tảng đá nứt vỡ (Khu 2) ----------
def rubble(out, start, span, count, lo, hi, gain):
    """Đá vụn lăn lộp cộp, thưa và nhỏ dần."""
    for _ in range(count):
        u = rng.random()**1.6
        at = start + span*u
        put(out, at, click(lo*rng.uniform(.6, 1.4), hi*rng.uniform(.7, 1.3), rng.uniform(.008, .03), body=rng.uniform(70, 260), d=.1)*gain*(1 - .75*u))

def rock_boom():                      # 1: "ẦM" nặng rồi đá đổ lộp cộp
    out = np.zeros(int(SR*1.9))
    x = t(.9)
    hit = noise(x, 80, 2500)*env(x, .001, .12)*1.1 + sweep(x, 160, 34, .09)*env(x, .002, .3)*1.6 + noise(x, 900, 6000)*env(x, .0005, .03)
    put(out, 0, np.tanh(hit*1.8))
    rubble(out, .08, 1.3, 46, 250, 2600, .8)
    bubbles(out, 30, .1, 1.1, 250, 900, .3)
    return echo(band(out, 30, 7000), .09, .3, tail=.3)

def rock_crystal():                   # 2: vết nứt xanh bung ra: "choang" pha lê rồi đá sập
    out = np.zeros(int(SR*1.9))
    x = t(1.1)
    for f, g in ((1180, 1.0), (1760, .8), (2640, .6), (3520, .45), (4700, .3)):
        put(out, 0, np.sin(2*np.pi*f*(1 + .004*np.sin(2*np.pi*7*x))*x)*env(x, .002, .34)*g*.28)
    y = t(.5)
    put(out, 0, noise(y, 3500, 11000)*env(y, .0005, .07)*.9 + sweep(y, 150, 40, .05)*env(y, .002, .18)*1.3)
    for i in range(26):                # mảnh pha lê rơi leng keng
        at = .06 + 1.1*rng.random()**1.5; z = t(.12); f = rng.uniform(2200, 6200)
        put(out, at, np.sin(2*np.pi*f*z)*env(z, .0005, .025)*rng.uniform(.1, .3))
    rubble(out, .12, 1.0, 26, 300, 2400, .55)
    bubbles(out, 22, .15, 1.0, 300, 1000, .25)
    return echo(out, .11, .34, tail=.35)

def rock_quake():                     # 3: rắc... rắc... rồi cả khối đổ sụp, rung đất
    out = np.zeros(int(SR*2.3))
    for at, g in ((0, .6), (.13, .8), (.22, 1.0)):
        y = t(.12)
        put(out, at, (noise(y, 700, 5000)*env(y, .0004, .018) + sweep(y, 320, 90, .012)*env(y, .001, .03))*g)
    x = t(1.7)
    shape = np.minimum(x/.06, 1)*np.exp(-x/.55)
    low = noise(x, 35, 260)*shape*(.75 + .25*np.sin(2*np.pi*11*x))*1.5 + sweep(x, 90, 30, .25)*shape
    put(out, .32, np.tanh((low + noise(x, 250, 1800)*np.exp(-x/.22)*.7)*1.7))
    rubble(out, .4, 1.5, 60, 180, 1800, .7)
    bubbles(out, 34, .45, 1.3, 200, 800, .28)
    return echo(band(out, 28, 6000), .12, .32, tail=.4)

for name, fn in (('da_1_am_nang', rock_boom), ('da_2_pha_le', rock_crystal), ('da_3_dia_chan', rock_quake)):
    s = fn()
    s = s/np.abs(s).max()*.85
    save_clip(f'{sys.argv[1]}/{name}.wav', np.concatenate([np.zeros(int(SR*.1)), s, np.zeros(int(SR*.4))]))
    if name == 'da_3_dia_chan':                           # nhóm chọn tiếng 3
        save_clip(f'{sys.argv[1]}/rock_break.wav', s)


# ---------- thạch anh rơi rồi vỡ (hang rương Khu 2) ----------
# Mỗi tiếng gồm hai phần khớp bẫy trong game: 'fall' lúc rời trần, 'smash' lúc chạm đáy (sau chừng 0,7 giây).
QUARTZ_FALL = .7

def ping(f, d, decay, gain=1.0):
    y = t(d)
    return np.sin(2*np.pi*f*y)*env(y, .0005, decay)*gain

def tinkle(out, start, span, count, lo, hi, gain):
    """Mảnh vụn nảy leng keng."""
    for _ in range(count):
        u = rng.random()**1.5
        put(out, start + span*u, ping(rng.uniform(lo, hi), .14, rng.uniform(.012, .045), gain*(1 - .7*u)*rng.uniform(.4, 1)))

def glass_fall():                     # 1: "tách" nứt gốc rồi rít gió nhẹ
    out = np.zeros(int(SR*QUARTZ_FALL))
    y = t(.08); put(out, 0, noise(y, 2500, 10000)*env(y, .0003, .008)*.8 + np.sin(2*np.pi*3100*y)*env(y, .0005, .02)*.5)
    x = t(QUARTZ_FALL)
    put(out, 0, moving_noise(x, 900, 3800, .5)*(x/QUARTZ_FALL)**2*.3)
    return out

def glass_smash():                    # "choảng" thuỷ tinh trong, vụn rơi
    out = np.zeros(int(SR*.9))
    y = t(.3)
    put(out, 0, noise(y, 3000, 12000)*env(y, .0004, .05) + noise(y, 900, 3000)*env(y, .0004, .02)*.7)
    for f in (2450, 3380, 4720, 6100): put(out, 0, ping(f*rng.uniform(.98, 1.02), .3, .06, .35))
    tinkle(out, .04, .6, 34, 2600, 8000, .4)
    return echo(out, .05, .2)

def chime_fall():                     # 2: tiếng chuông pha lê rung, hạ giọng dần khi rơi
    x = t(QUARTZ_FALL)
    f = 2300 - 900*(x/QUARTZ_FALL)**1.5
    tone = np.sin(2*np.pi*np.cumsum(f)/SR) + .4*np.sin(2*np.pi*np.cumsum(f*1.5)/SR)
    return tone*np.minimum(x/.02, 1)*(.35 + .25*np.sin(2*np.pi*18*x))*(1 - .4*x/QUARTZ_FALL)*.6

def chime_smash():                    # vỡ thành hợp âm chuông
    out = np.zeros(int(SR*1.2))
    y = t(.2); put(out, 0, noise(y, 4000, 12000)*env(y, .0004, .03)*.6)
    for i, f in enumerate((1568, 1976, 2349, 3136, 3951)):
        put(out, .012*i, bell(f, .9, .22, .4))
    tinkle(out, .08, .7, 20, 3000, 7000, .22)
    return echo(out, .1, .35, tail=.25)

def gem_fall():                       # 3: "rắc" gãy đá rồi vù một cái
    out = np.zeros(int(SR*QUARTZ_FALL))
    y = t(.1); put(out, 0, noise(y, 600, 4500)*env(y, .0004, .015) + sweep(y, 420, 120, .012)*env(y, .001, .03)*.8)
    put(out, .05, noise(y, 800, 5000)*env(y, .0004, .01)*.5)
    x = t(QUARTZ_FALL - .2)
    put(out, .2, noise(x, 200, 1200)*(x/(QUARTZ_FALL - .2))**3*.45)
    return out

def gem_smash():                      # "chát" đanh, nặng, mảnh đá quý văng
    out = np.zeros(int(SR*.9))
    y = t(.25)
    put(out, 0, np.tanh((noise(y, 1200, 7000)*env(y, .0003, .025) + sweep(y, 260, 80, .015)*env(y, .001, .06)*1.3)*2.0))
    put(out, .005, ping(1850, .25, .05, .35)); put(out, .005, ping(2790, .25, .035, .25))
    rubble(out, .05, .45, 14, 900, 5000, .5)
    tinkle(out, .05, .5, 12, 2000, 5000, .2)
    return echo(out, .06, .22)

for name, fall, smash in (('thach_anh_1_thuy_tinh', glass_fall, glass_smash), ('thach_anh_2_chuong', chime_fall, chime_smash), ('thach_anh_3_da_quy', gem_fall, gem_smash)):
    a, b = fall(), smash()
    a = a/np.abs(a).max()*.45; b = b/np.abs(b).max()*.85
    demo = np.zeros(int(SR*4.0))
    for start in (.1, 2.0):                                    # nghe hai lần
        put(demo, start, a); put(demo, start + QUARTZ_FALL, b)
    save_clip(f'{sys.argv[1]}/{name}.wav', demo)
    if name == 'thach_anh_1_thuy_tinh':                   # nhóm chọn tiếng 1
        save_clip(f'{sys.argv[1]}/quartz_fall.wav', a)
        save_clip(f'{sys.argv[1]}/quartz_smash.wav', b)

# ---- mở rương (chung cho mọi rương) ----
def creak(d, f0, f1, gain):
    """Bản lề/gỗ kẽo kẹt: chuỗi xung giật cục qua cộng hưởng."""
    x = t(d); f = f0 + (f1 - f0)*x/d + 14*np.sin(2*np.pi*7*x)
    pulses = (np.sin(2*np.pi*np.cumsum(f)/SR) > .93).astype(float)*(.6 + .4*rng.random(len(x)))
    s = band(pulses, 280, 1900) + band(pulses, 2000, 3600)*.35
    return s/np.abs(s).max()*np.sin(np.pi*x/d)**.6*gain

CHEST_LID = .55      # nắp bật lúc này (khớp Chest.lidDelay)
CHEST_FLIGHT = .45   # đồ bay từ rương tới chỗ nằm (khớp ItemPickup.launchTime)

def chest_open():                     # chốt "cạch", gỗ kẽo kẹt, nắp bật "bộp"
    out = np.zeros(int(SR*.95))
    put(out, 0, click(700, 4200, .016, 150)*.9)
    put(out, .07, click(1500, 6500, .01, 320)*.6)
    put(out, .11, creak(CHEST_LID - .11, 38, 105, .8))
    y = t(.3); put(out, CHEST_LID, noise(y, 60, 900)*env(y, .001, .07)*.9 + sweep(y, 140, 55, .05)*env(y, .002, .1)*1.1)
    bubbles(out, 8, CHEST_LID, .25, 350, 900, .25)
    return echo(out, .07, .18, tail=.15)

def chest_loot():                     # đồ văng ra: "phụt" bọt khí, tiền vàng leng keng, chạm chỗ nằm "keng"
    out = np.zeros(int(SR*1.3))
    x = t(.3); put(out, 0, noise(x, 300, 2600)*np.minimum(x/.015, 1)*np.exp(-x/.07)*.7 + sweep(x, 220, 520, .1)*env(x, .004, .07)*.5)
    def coin(at, gain):
        z = t(.16); f = rng.uniform(2600, 6400)
        put(out, at, (np.sin(2*np.pi*f*z) + .5*np.sin(2*np.pi*f*1.47*z))*env(z, .0005, .035)*gain)
    for i in range(22):
        coin(.01 + .7*rng.random()**2.2, rng.uniform(.08, .22))
    for i in range(5):
        coin(CHEST_FLIGHT + .03*i + .01*rng.random(), .3 - .035*i)
    bubbles(out, 14, 0, .5, 400, 1400, .28)
    return echo(out, .08, .2, tail=.25)

for name, fn in (('chest_open', chest_open), ('chest_loot', chest_loot)):
    s = fn(); s = s/np.abs(s).max()*.85
    save_clip(f'{sys.argv[1]}/{name}.wav', s)
