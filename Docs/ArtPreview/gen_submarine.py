"""Tàu ngầm di chuyển nhanh + bãi đáp (UI-TRAVEL-01).
Hình gốc: Docs/ArtPreview/submarine/*.svg (Gemini thiết kế, có chỉnh). Script này xuất PNG bằng Chrome và tổng hợp tiếng động cơ.
Sau đó chạy menu Unity: Invasion/Màn chơi/Dựng tàu ngầm + bãi đáp vào Base1."""
import subprocess
import tempfile
import wave
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / 'Docs/ArtPreview/submarine'
OUT = ROOT / 'Assets/_Project/Art/Environment/Submarine'
SOUND = ROOT / 'Assets/_Project/Audio/SFX/submarine_engine.wav'
CHROME = r'C:\Program Files\Google\Chrome\Application\chrome.exe'


def render():
    OUT.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
        for name, width in (('submarine', 1600), ('submarine_glow', 1600), ('dock', 1800)):
            subprocess.run([CHROME, '--headless=new', '--disable-gpu', f'--user-data-dir={profile}', '--hide-scrollbars',
                            '--default-background-color=00000000', f'--window-size={width},900',
                            f'--screenshot={OUT / (name + ".png")}', (SRC / f'{name}.svg').as_uri()],
                           check=True, timeout=60, stderr=subprocess.DEVNULL)


def smooth(x, n):
    return np.convolve(x, np.ones(n) / n, 'same')


def engine(rate=44100, seconds=4.2):
    """Khởi động ì ầm, tăng dần rồi phóng xa, lẫn tiếng bọt nước."""
    t = np.arange(int(rate * seconds)) / rate
    rng = np.random.default_rng(5)
    freq = 42 + 60 * np.clip((t - .5) / 2.4, 0, 1) ** 1.6
    phase = 2 * np.pi * np.cumsum(freq) / rate
    hum = sum(np.sin(phase * k) / k ** 1.2 for k in (1, 2, 3, 5)) * (.8 + .2 * np.sin(2 * np.pi * 11 * t))
    noise = rng.normal(size=t.size)
    wash = smooth(noise, 40) * 4 - smooth(noise, 400) * 4
    wash *= np.clip((t - .8) / 1.6, 0, 1)
    bubbles = np.zeros_like(t)
    for start in rng.uniform(.1, 3.2, 70):
        n = int(rate * rng.uniform(.03, .09))
        i = int(start * rate)
        u = np.arange(n) / rate
        bubbles[i:i + n] += np.sin(2 * np.pi * (rng.uniform(350, 900) * u + 2500 * u ** 2)) * np.hanning(n) * rng.uniform(.1, .35)
    out = hum * .45 + wash * .5 + bubbles
    out *= np.clip(t / .25, 0, 1) * np.clip((seconds - t) / 1.4, 0, 1)
    out = np.tanh(out / np.abs(out).max() * 1.4) * .75
    SOUND.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(SOUND), 'wb') as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(rate)
        f.writeframes((out * 32767).astype('<i2').tobytes())


render()
engine()
