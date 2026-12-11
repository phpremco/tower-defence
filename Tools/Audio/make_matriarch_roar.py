"""Round C2-F9: builds the Cinder Matriarch's roar. Her own boss screech (the ant) pitched down, the boss howl under it, a
synthesized burning throat that is higher and more hissing than the Gravemaw's, steam hiss, lava pops and a short sub.
python make_matriarch_roar.py <Approved folder> <out folder>; writes matriarch_roar_01.wav and _02.wav (mono 44.1 kHz 16-bit).
Built on rB9/sfx/make_roar.py (the Gravemaw's, ruling 197)."""
import sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, resample

RATE = 44100
APPROVED = sys.argv[1]
OUT = sys.argv[2]


def load(path):
    rate, data = wavfile.read(path)
    data = data.astype(np.float64)
    if data.ndim > 1:
        data = data.mean(axis=1)
    data /= max(1.0, np.abs(data).max())
    if rate != RATE:
        data = resample(data, int(len(data) * RATE / rate))
    return data


def pitch(data, factor):
    return resample(data, int(len(data) / factor))


def band(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo, hi], btype="band", fs=RATE, output="sos"), x)


def low(x, hi, order=4):
    return sosfilt(butter(order, hi, btype="low", fs=RATE, output="sos"), x)


def high(x, lo, order=2):
    return sosfilt(butter(order, lo, btype="high", fs=RATE, output="sos"), x)


def place(track, clip, at, gain):
    start = int(at * RATE)
    end = min(len(track), start + len(clip))
    track[start:end] += clip[: end - start] * gain


def envelope(n, attack, release, length):
    t = np.arange(n) / RATE
    return np.clip(t / attack, 0, 1) * np.clip((length - t) / release, 0, 1)


def throat(seconds, f_start, f_peak, f_end, seed):
    """A burning throat: a rasping saw that rises into the shriek and breaks, with a fast flutter (an insect's)."""
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    peak_at = seconds * 0.3
    f = np.where(t < peak_at, f_start + (f_peak - f_start) * (t / peak_at),
                 f_peak + (f_end - f_peak) * ((t - peak_at) / (seconds - peak_at)))
    f *= 1 + 0.05 * np.sin(2 * np.pi * 7.5 * t) + 0.02 * rng.standard_normal(n).cumsum() / np.sqrt(n)
    phase = 2 * np.pi * np.cumsum(f) / RATE
    saw = 2 * ((phase / (2 * np.pi)) % 1.0) - 1
    flutter = 0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 38 * t + 0.8 * np.sin(2 * np.pi * 4.3 * t)))
    flutter = low(flutter, 260, 2)
    source = saw * flutter + 0.5 * rng.standard_normal(n) * flutter
    voice = band(source, 380, 760) + band(source, 1100, 1700) * 0.9 + band(source, 2600, 3800) * 0.45
    return voice * envelope(n, 0.12, 0.8, seconds)


def hiss(seconds, seed):
    """Steam off molten plates: bright noise that swells with the roar."""
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    return band(rng.standard_normal(n), 2500, 9000) * envelope(n, 0.3, 1.0, seconds)


def pops(seconds, seed):
    """Lava crackle: sparse sharp pops with a short low thump each."""
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    track = np.zeros(n)
    for at in np.sort(rng.random(int(seconds * 14))) * seconds:
        i = int(at * RATE)
        m = min(n - i, int(0.04 * RATE))
        k = np.arange(m) / RATE
        track[i:i + m] += (rng.standard_normal(m) * np.exp(-k * 160) + np.sin(2 * np.pi * 90 * k) * np.exp(-k * 60)) * rng.uniform(0.3, 1.0)
    return band(track, 60, 7000)


def sub(seconds, seed):
    rng = np.random.default_rng(seed)
    n = int(seconds * RATE)
    t = np.arange(n) / RATE
    body = np.sin(2 * np.pi * np.cumsum(55 - 15 * t / seconds) / RATE)
    return (body + low(rng.standard_normal(n), 110) * 2.5) * envelope(n, 0.15, 1.0, seconds)


def master(x):
    x = low(high(x, 35), 8000, 2)
    x = x / np.abs(x).max()
    x = np.tanh(x * 2.4) / np.tanh(2.4)
    level = np.sqrt(low(x * x, 12, 2).clip(1e-9))
    x = x / (level ** 0.3)
    fade = np.ones(len(x))
    fade[-int(0.05 * RATE):] = np.linspace(1, 0, int(0.05 * RATE))
    x *= fade
    x = low(x, 9000, 2)
    return x / np.abs(x).max() * 0.89


def build(variant):
    seconds = 2.8 if variant == 1 else 2.4
    track = np.zeros(int((seconds + 0.4) * RATE))
    screech = load(f"{APPROVED}/Ant/ant_screech_boss_0{variant}.wav")
    howl = load(f"{APPROVED}/Special/boss_howl_0{3 - variant}.wav")
    place(track, pitch(screech, 0.7 if variant == 1 else 0.78), 0.05, 1.0)
    place(track, low(pitch(howl, 0.62), 1400), 0.1, 0.45)
    place(track, throat(seconds, 90, 150 if variant == 1 else 170, 70, variant), 0.04, 0.8)
    place(track, hiss(seconds, variant + 10), 0.15, 0.35)
    place(track, pops(seconds + 0.3, variant + 20), 0.0, 0.5)
    place(track, sub(seconds * 0.8, variant + 30), 0.0, 0.6)
    out = master(track)
    path = f"{OUT}/matriarch_roar_0{variant}.wav"
    wavfile.write(path, RATE, (out * 32767).astype(np.int16))
    print(path, round(len(out) / RATE, 2), "s")


for v in (1, 2):
    build(v)
