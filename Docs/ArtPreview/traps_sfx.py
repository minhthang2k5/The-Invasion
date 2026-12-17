"""Âm thanh 3 bẫy Khu 4: hàm kẹp, lỗ phun hơi, đèn chùm rơi (mỗi bẫy 3 kiểu). python traps_sfx.py <thư mục ra>"""
import sys, os
import numpy as np
import merman_sfx as M
from merman_sfx import SR, t, env, phase, band, noise, moving_band, bubbles, ring, verb, fade, save
rng = M.rng

def shards_tinkle(n, start, count, span, f0=2500, f1=9000, amp=.3):
    out = np.zeros(n)
    for _ in range(count):
        d = rng.uniform(.08, .22); y = t(d); f = rng.uniform(f0, f1)
        s = (np.sin(2*np.pi*f*y) + .5*np.sin(2*np.pi*f*2.76*y))*np.exp(-y/(d*.35))*amp*rng.uniform(.3, 1)
        k = int(SR*(start + rng.uniform(0, span))); m = min(len(s), n - k)
        if m > 0: out[k:k + m] += s[:m]
    return out

# ================================================================ HAM KEP (sap lai)
def jaw1():   # clang kim loai nang + thud tram + ken ket
    d = .9; x = t(d); n = len(x)
    whoosh = moving_band(n, 300, 1400, .8)*env(x, .05, .12)*(x < .2)*.5
    k = .18; xs = x - k; hit = (x >= k)
    clang = ring(np.clip(xs, 0, None), ((310, 1), (587, .8), (1180, .6), (2350, .35), (3900, .2)), .18)*hit*1.0
    thud = np.sin(phase(130*np.exp(-np.clip(xs, 0, None)/.05) + 38))*env(xs, .002, .14)*hit*1.4
    crunch = band(noise(n), 800, 7000)*env(xs, .001, .03)*hit*.8
    grind = band(noise(n), 200, 1200)*env(xs - .06, .05, .25)*(x >= k + .06)*.25
    return fade(verb(np.tanh((whoosh + clang + thud + crunch + grind)*1.3), .05, .3), 15)

def jaw2():   # xich keo gap roi sap + vang
    d = 1.0; x = t(d); n = len(x)
    rattle = np.zeros(n)
    for i in range(14):
        k = int(SR*(.03*i + rng.uniform(0, .01))); y = t(.05); link = ring(y, ((1900 + rng.uniform(-200, 200), 1), (3300, .4)), .012)*(.3 + .5*i/14)
        m = min(len(link), n - k); rattle[k:k + m] += link[:m]
    k = .46; xs = np.clip(x - k, 0, None); hit = (x >= k)
    boom = np.sin(phase(95*np.exp(-xs/.09) + 34))*env(xs, .003, .22)*hit*1.5
    bang = (band(noise(n), 400, 5000)*env(xs, .001, .05) + ring(xs, ((220, 1), (445, .7), (880, .4)), .25))*hit*.9
    bub = bubbles(n, 16, 400, 1600, int(SR*.9), .15)*hit
    return fade(verb(np.tanh((rattle + boom + bang + bub)*1.3), .06, .3), 15)

def jaw3():   # rang nhon dam vao nhau: chop sac + rung kim loai
    d = .8; x = t(d); n = len(x)
    swoosh = moving_band(n, 500, 4200, .9)*env(x, .04, .06)*(x < .16)*.6
    k = .16; xs = np.clip(x - k, 0, None); hit = (x >= k)
    chop = band(noise(n), 1200, 9000)*env(xs, .0008, .02)*hit*1.1
    teeth = sum(ring(np.clip(x - k - .008*i, 0, None), ((2800 + 330*i, 1), (5200 + 400*i, .4)), .05)*(x >= k + .008*i)*.25 for i in range(7))
    boom = np.sin(phase(160*np.exp(-xs/.04) + 50))*env(xs, .002, .1)*hit*1.2
    return fade(verb(np.tanh((swoosh + chop + teeth + boom)*1.3), .045, .28), 12)

# ================================================================ LO PHUN HOI (1.2 s)
def steam1():   # xi dai: swell + tat dan
    d = 1.4; x = t(d); n = len(x)
    e = np.clip(x/.12, 0, 1)*np.clip((d - x)/.4, 0, 1)
    hiss = band(noise(n), 2200, 11000)*e*.9
    body = band(noise(n), 350, 2500)*e*.5
    return fade(np.tanh((hiss + body + bubbles(n, 25, 500, 1800, int(SR*1.2), .12))*1.3), 25)

def steam2():   # phut ap luc roi gam keo dai
    d = 1.4; x = t(d); n = len(x)
    burst = np.sin(phase(75*np.exp(-x/.07) + 42))*env(x, .004, .1)*1.1 + band(noise(n), 300, 6000)*env(x, .006, .06)*.8
    roar = band(noise(n), 700, 7000)*np.clip(x/.05, 0, 1)*np.clip((d - x)/.35, 0, 1)*(.55 + .25*np.sin(2*np.pi*7*x))
    return fade(verb(np.tanh((burst + roar)*1.3), .04, .22), 25)

def steam3():   # ro rit + soi
    d = 1.4; x = t(d); n = len(x)
    e = np.clip(x/.1, 0, 1)*np.clip((d - x)/.35, 0, 1)
    f = 2600 + 600*np.sin(2*np.pi*3.2*x) + 500*x
    whistle = (np.sin(phase(f)) + .4*np.sin(phase(f*2.01)))*e*.22
    hiss = band(noise(n), 3000, 11000)*e*.6
    boil = bubbles(n, 60, 300, 1500, int(SR*1.25), .2)*e
    return fade(np.tanh((whistle + hiss + boil + band(noise(n), 250, 1500)*e*.35)*1.3), 25)

# ================================================================ DEN CHUM (cho tieng rung -> roi -> vo ~1.6 s)
def chand1():   # chuong pha le leng keng bao truoc -> vut -> vo choang
    d = 1.6; x = t(d); n = len(x)
    warn = sum(ring(np.clip(x - .1*i, 0, None), ((3150 + 200*i, 1), (5200 + 100*i, .5)), .25)*(x >= .1*i)*.18 for i in range(6))
    k = .75; xs = np.clip(x - k, 0, None); hit = (x >= k)
    fall = moving_band(n, 400, 2500, .8)*np.clip((x - .45)/.3, 0, 1)*(x < k)*.35
    smash = band(noise(n), 1500, 11000)*env(xs, .001, .06)*hit*1.1 + np.sin(phase(110*np.exp(-xs/.05) + 45))*env(xs, .002, .12)*hit
    tink = shards_tinkle(n, k, 40, .55)
    return fade(verb(np.tanh((warn + fall + smash + tink)*1.2), .05, .25), 20)

def chand2():   # xich dut -> roi nang -> vo tram
    d = 1.6; x = t(d); n = len(x)
    snap = (band(noise(n), 1500, 8000)*env(x, .0008, .03) + ring(x, ((2100, 1), (3400, .5)), .06))*.6
    k = .47; xs = np.clip(x - k, 0, None); hit = (x >= k)
    fall = moving_band(n, 250, 1600, .8)*np.clip((x - .04)/.4, 0, 1)*(x < k)*.5
    crash = (band(noise(n), 600, 9000)*env(xs, .001, .09) + np.sin(phase(70*np.exp(-xs/.1) + 36))*env(xs, .003, .2)*1.4)*hit
    tink = shards_tinkle(n, k, 30, .6, 1800, 7000, .25)
    return fade(verb(np.tanh((snap + fall + crash + tink)*1.2), .06, .3), 20)

def chand3():   # vo lanh canh: nhieu manh pha le roi lach tach
    d = 1.5; x = t(d); n = len(x)
    k = .55; xs = np.clip(x - k, 0, None); hit = (x >= k)
    sweep = moving_band(n, 1500, 7000, .7)*np.clip((x - .25)/.3, 0, 1)*(x < k)*.3
    bang = band(noise(n), 2500, 12000)*env(xs, .0006, .04)*hit*1.0 + np.sin(phase(150*np.exp(-xs/.04) + 55))*env(xs, .002, .1)*hit*.8
    tink = shards_tinkle(n, k, 90, .85, 2800, 11000, .3)
    return fade(verb(np.tanh((sweep + bang + tink)*1.2), .04, .22), 20)

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    if len(sys.argv) > 2:      # xuất bản đã chọn vào game
        for name, fn in (('trap_jaw_slam', jaw3), ('trap_steam_vent', steam1), ('trap_chandelier_fall', chand2)): save(os.path.join(out, name + '.wav'), fn())
        sys.exit(0)
    for name, fn in (('ham_1_clang_nang', jaw1), ('ham_2_xich_sap', jaw2), ('ham_3_rang_chop', jaw3),
                     ('hoi_1_xi_dai', steam1), ('hoi_2_phut_ap_luc', steam2), ('hoi_3_ro_rit_soi', steam3),
                     ('den_1_chuong_vo', chand1), ('den_2_xich_dut', chand2), ('den_3_vo_lanh_canh', chand3)):
        s = fn(); save(os.path.join(out, name + '.wav'), s); print(name, round(len(s)/SR, 2), 's')
