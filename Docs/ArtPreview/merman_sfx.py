"""Âm thanh người cá: 3 kiểu chém/đâm giáo, 3 kiểu lao vào. python merman_sfx.py <thư mục ra>"""
import sys, os, wave
import numpy as np
SR = 44100
rng = np.random.default_rng(11)

def t(d): return np.arange(int(SR*d))/SR
def env(x, a, d): return np.minimum(x/a, 1)*np.exp(-x/d)
def phase(f): return 2*np.pi*np.cumsum(f)/SR
def band(sig, lo, hi, order=4):
    S = np.fft.rfft(sig); f = np.fft.rfftfreq(len(sig), 1/SR)
    S *= 1/(1 + (lo/np.maximum(f, 1))**order)/(1 + (f/hi)**order)
    return np.fft.irfft(S, len(sig))
def noise(n): return rng.standard_normal(n)
def moving_band(n, f0, f1, width=.5):
    """nhiễu có dải tần trượt từ f0 tới f1: tiếng vút (whoosh)"""
    x = np.linspace(0, 1, n); f = f0*(f1/f0)**x
    out = np.zeros(n); blocks = 24; edges = np.linspace(0, n, blocks + 1).astype(int)
    src = noise(n)
    for i in range(blocks):
        a, b = edges[i], edges[i + 1]; c = f[(a + b)//2]
        seg = band(src, c*(1 - width/2), c*(1 + width/2), 2)
        w = np.zeros(n); w[max(0, a - 400):min(n, b + 400)] = 1
        w = np.convolve(w, np.hanning(801)/np.hanning(801).sum(), 'same')
        out += seg*w
    return out/np.abs(out).max()
def bubbles(n, count, f0=500, f1=1800, span=None, amp=.3):
    out = np.zeros(n)
    for _ in range(count):
        d = rng.uniform(.02, .05); y = t(d); f = rng.uniform(f0, f1)
        blip = np.sin(phase(f*(1 + 3*y/d)))*np.sin(np.pi*y/d)**2*amp*rng.uniform(.5, 1)
        k = int(rng.uniform(0, 1)*(span or n - len(y)))
        k = min(k, n - len(y)); out[k:k + len(y)] += blip
    return out
def ring(x, fs, decay, amp=1):
    return sum(np.sin(2*np.pi*f*x)*np.exp(-x/decay)*a for f, a in fs)*amp
def verb(s, delay=.045, gain=.3, n=3):
    out = np.concatenate([s, np.zeros(int(SR*.15))])
    for i in range(1, n + 1):
        k = int(SR*delay*i); e = band(s, 100, 2400)*gain**i; m = min(len(e), len(out) - k); out[k:k + m] += e[:m]
    return out
def fade(s, ms=8):
    k = int(SR*ms/1000); s = s.copy(); s[:k] *= np.linspace(0, 1, k); s[-k:] *= np.linspace(1, 0, k); return s

# ---------------------------------------------------------------- CHEM / DAM GIAO
def stab1():       # chỉ có tiếng vút (whoosh) trong nước: không kim loại, không vang
    d = .42; x = t(d); n = len(x)
    wh = moving_band(n, 600, 3600, .8)*np.sin(np.pi*np.clip(x/.3, 0, 1)*.5)*env(x, .02, .1)
    body = band(noise(n), 150, 900)*env(x, .03, .09)*.35          # thân nước trầm, nghe "vụt"
    sub = np.sin(phase(140 - 80*x/d))*env(x, .01, .07)*.25
    s = band(wh + body + sub, 80, 4800)
    return fade(s, 12)

def stab2():       # đâm thẳng: phụp trầm trong nước + bong bóng + mũi giáo tinh
    d = .4; x = t(d); n = len(x)
    thrust = band(noise(n), 90, 1100)*env(x, .008, .07)*1.1
    thump = np.sin(phase(240*np.exp(-x/.04) + 60))*env(x, .003, .06)*1.2
    tip = ring(x - .03, ((3100, 1), (4650, .5)), .05)*(x > .03)*.3
    sweep = moving_band(n, 300, 1800, .8)*env(x, .015, .06)*.5
    return verb(np.tanh((thrust + thump + tip + sweep + bubbles(n, 7, 600, 1600, int(SR*.2), .22))*1.3), .05, .32)

def stab3():       # nhát chém nặng: vung rít + va đập vang + nước tung
    d = .55; x = t(d); n = len(x)
    wind = moving_band(n, 1800, 380, .8)*np.sin(np.pi*np.clip(x/.2, 0, 1)*.5)*np.exp(-np.clip(x - .14, 0, None)/.05)
    hit = band(noise(n), 250, 6500)*env(x - .14, .001, .05)*(x > .14)*1.2
    clang = ring(x - .14, ((620, 1), (1347, .7), (2105, .5), (3380, .3)), .13)*(x > .14)*.55
    boom = np.sin(phase(130*np.exp(-np.clip(x - .14, 0, None)/.05) + 45))*env(x - .14, .002, .1)*(x > .14)*1.0
    splash = band(noise(n), 800, 5000)*env(x - .16, .02, .09)*(x > .16)*.35
    return verb(np.tanh((wind*.8 + hit + clang + boom + splash)*1.5), .06, .3)

# ---------------------------------------------------------------- LAO VAO (ngắm .83s rồi lao .45s)
def charge1():     # dòng nước dồn: vút tăng dần rồi bùng lên
    d = 1.5; x = t(d); n = len(x)
    rise = moving_band(n, 200, 3800, .8)*np.clip(x/.83, 0, 1)**2.2*(x < .83)
    burst = moving_band(n, 4200, 700, .9)*env(x - .83, .01, .22)*(x >= .83)*1.2
    drone = np.sin(phase(90 + 260*np.clip(x/.83, 0, 1)**2*(x < .83) + 120*(x >= .83)))*np.clip(x/.83, 0, 1)*(x < .83)*.35
    thump = np.sin(phase(170*np.exp(-np.clip(x - .83, 0, None)/.05) + 55))*env(x - .83, .002, .09)*(x >= .83)*1.1
    return fade(verb(np.tanh((rise*.9 + burst + drone + thump)*1.3), .06, .25), 20)

def charge2():     # sóng sonar tăng vút + tiếng phụt lao
    d = 1.45; x = t(d); n = len(x)
    f = 220*(1 + 5*np.clip(x/.83, 0, 1)**2)*(x < .83) + 1100*(x >= .83)*np.exp(-np.clip(x - .83, 0, None)/.2)
    wub = np.sin(phase(f) + 3*np.sin(2*np.pi*(8 + 14*np.clip(x/.83, 0, 1))*x))*np.clip(x/.83, 0, 1)**1.5*(x < .83)*.5
    ping = np.sin(phase(1500*np.exp(-np.clip(x - .83, 0, None)/.3)))*env(x - .83, .001, .12)*(x >= .83)*.4
    jet = band(noise(n), 300, 3000)*env(x - .83, .004, .16)*(x >= .83)*1.1
    rush = moving_band(n, 500, 2600, .6)*np.clip(x/.83, 0, 1)**2*(x < .83)*.5
    kick = np.sin(phase(150*np.exp(-np.clip(x - .83, 0, None)/.04) + 50))*env(x - .83, .002, .08)*(x >= .83)*1.0
    return fade(verb(np.tanh((wub + ping + jet + rush + kick)*1.3), .05, .3), 20)

def charge3():     # gầm sủi bọt: gầm trầm tăng + bong bóng dày rồi xé nước
    d = 1.5; x = t(d); n = len(x)
    g = np.clip(x/.83, 0, 1)
    growl = np.sin(phase(55 + 70*g**1.5) + 2.2*np.sin(phase(18 + 22*g)))*g*(x < .83)*.8
    growl += band(noise(n), 60, 600)*g**1.5*(x < .83)*.7
    bub = bubbles(n, 38, 400, 2400, int(SR*.83), .22)
    tear = moving_band(n, 5000, 600, .9)*env(x - .83, .006, .2)*(x >= .83)*1.2
    boom = np.sin(phase(120*np.exp(-np.clip(x - .83, 0, None)/.06) + 40))*env(x - .83, .002, .12)*(x >= .83)*1.2
    snap = band(noise(n), 1500, 9000)*env(x - .83, .0008, .02)*(x >= .83)*.7
    return fade(verb(np.tanh((growl + bub + tear + boom + snap)*1.4), .055, .28), 20)

def save(path, s):
    s = s/np.abs(s).max()*.85
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((s*32767).astype('<i2').tobytes())

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    if len(sys.argv) > 2:      # xuất bản chốt vào game: merman_stab.wav, merman_charge.wav
        for name, fn in (('merman_stab', stab1), ('merman_charge', charge1)): save(os.path.join(out, name + '.wav'), fn())
        sys.exit(0)
    for name, fn in (('cham_1_vut_kim_loai', stab1), ('cham_2_dam_thang', stab2), ('cham_3_nang_va_cham', stab3),
                     ('lao_1_dong_nuoc', charge1), ('lao_2_song_am', charge2), ('lao_3_gam_bong_bong', charge3)):
        s = fn(); save(os.path.join(out, name + '.wav'), s); print(name, round(len(s)/SR, 2), 's')
