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
