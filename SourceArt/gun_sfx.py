import sys
import numpy as np
import scipy.io.wavfile as wav
from scipy import signal

SR = 44100
SOURCES = sys.argv[1]
PROJECT = sys.argv[2]
OUT = sys.argv[2]


def read(path):
    rate, data = wav.read(path)
    x = data.astype(np.float64) / 32768.0
    if x.ndim > 1:
        x = x.mean(axis=1)
    return x


def src(name, start=0.0, length=None):
    x = read(f"{SOURCES}/{name}.wav")[int(start * SR):]
    return x[:int(length * SR)] if length else x


def game(name):
    return read(f"{PROJECT}/{name}.wav")


def norm(x):
    return x / max(1e-9, np.max(np.abs(x)))


def fade(x, fade_in=0.003, fade_out=0.05):
    x = x.copy()
    a, b = int(fade_in * SR), int(fade_out * SR)
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


def clip(name, start=0.0, length=None, fade_out=0.08):
    return fade(norm(src(name, start, length)), 0.002, fade_out)


def pitch(x, factor):
    return signal.resample(x, int(len(x) / factor))


def low(x, cutoff):
    return signal.sosfilt(signal.butter(4, cutoff, "lowpass", fs=SR, output="sos"), x)


def high(x, cutoff):
    return signal.sosfilt(signal.butter(4, cutoff, "highpass", fs=SR, output="sos"), x)


def mix(*layers):
    out = np.zeros(max(int(offset * SR) + len(x) for x, _, offset in layers))
    for x, gain, offset in layers:
        start = int(offset * SR)
        out[start:start + len(x)] += x * gain
    return out


def drive(x, amount):
    return np.tanh(norm(x) * amount) / np.tanh(amount)


def save(name, x, amount=1.8, peak=0.95):
    x = fade(drive(x, amount), 0.001, 0.04) * peak
    wav.write(f"{OUT}/{name}.wav", SR, (x * 32767).astype(np.int16))


def loop(x, cross=0.12):
    n = int(cross * SR)
    body = x[n:].copy()
    ramp = np.linspace(0, 1, n)
    body[-n:] = body[-n:] * (1 - ramp) + x[:n] * ramp
    return body


boom_tail = clip("cannon_fire_0", 0.0, 1.6, 0.6)
sub = clip("deathboom", 0.45, 1.8, 0.8)

save("Gun_Shot_Fire", mix((clip("cannon_01", 0.05, 0.75, 0.3), 1.0, 0), (clip("bang_03", 0.04, 0.6, 0.25), 0.8, 0), (clip("fw_06", 0.0, 0.7, 0.3), 0.45, 0.02), (low(boom_tail, 220)[:int(0.7 * SR)] * np.linspace(1, 0, int(0.7 * SR)), 0.7, 0)), 2.2)
save("Gun_Shot_Water", mix((clip("cannon_04", 0.12, 0.6, 0.25), 0.9, 0), (clip("splash_04", 0.15, 0.7, 0.3), 0.9, 0.01), (clip("splash_08", 0.08, 0.5, 0.25), 0.5, 0.03), (low(boom_tail, 200)[:int(0.5 * SR)] * np.linspace(1, 0, int(0.5 * SR)), 0.5, 0)), 2.0)
save("Gun_Shot_Ice", mix((clip("bang_07", 0.01, 0.6, 0.25), 0.9, 0), (clip("shot_02", 0.01, 0.3, 0.12), 0.6, 0), (clip("ice", 0.12, 0.6, 0.3), 0.55, 0.02), (low(boom_tail, 200)[:int(0.5 * SR)] * np.linspace(1, 0, int(0.5 * SR)), 0.5, 0)), 2.0)
save("Gun_Shot_Electric", mix((clip("cannon_05", 0.02, 0.6, 0.25), 0.85, 0), (clip("shot_01", 0.0, 0.4, 0.15), 0.6, 0), (clip("groundhit", 0.0, 0.28, 0.1), 0.7, 0), (clip("spark", 0.08, 0.25, 0.1), 0.5, 0.05), (low(boom_tail, 200)[:int(0.5 * SR)] * np.linspace(1, 0, int(0.5 * SR)), 0.5, 0)), 2.0)

save("Gun_Fire_Blast", mix((clip("explosion", 0.0, 0.98, 0.4), 1.0, 0), (boom_tail, 0.9, 0), (sub, 0.8, 0), (clip("bang_09", 0.02, 0.9, 0.4), 0.5, 0.01), (clip("cannon_02", 0.0, 1.6, 0.8), 0.4, 0.03)), 2.6)

save("Gun_Water_Splash", mix((clip("splash_04", 0.15, 0.85, 0.35), 1.0, 0), (clip("splash_02", 0.02, 0.7, 0.3), 0.8, 0), (clip("splash_11", 0.04, 1.0, 0.5), 0.6, 0.03), (clip("splash_07", 0.02, 1.1, 0.6), 0.4, 0.08), (low(boom_tail, 160)[:int(0.5 * SR)] * np.linspace(1, 0, int(0.5 * SR)), 0.45, 0)), 1.9)

shatter = fade(norm(game("Glass_Shatter_0"))[:int(1.0 * SR)], 0.001, 0.5)
save("Gun_Ice_Impact", mix((clip("freeze", 0.75, 1.3, 0.6), 1.0, 0), (clip("ice", 0.12, 1.0, 0.5), 0.6, 0), (shatter, 0.5, 0.01), (clip("coldsnap", 0.0, 0.6, 0.3), 0.3, 0.02), (low(boom_tail, 160)[:int(0.4 * SR)] * np.linspace(1, 0, int(0.4 * SR)), 0.4, 0)), 1.9)

save("Gun_Electric_Zap", mix((clip("hit", 0.0, 1.1, 0.6), 1.0, 0), (clip("groundhit", 0.0, 0.28, 0.1), 0.8, 0), (clip("spark", 0.08, 0.25, 0.1), 0.6, 0.06), (clip("continuousspark", 0.0, 0.22, 0.05), 0.5, 0.18), (clip("spark", 0.08, 0.25, 0.1), 0.4, 0.33)), 2.0)

save("Gun_Switch", mix((norm(game("Item_Switch")), 0.9, 0), (norm(game("Metal_Clunk_0")), 0.6, 0.02), (norm(game("Metal_Clunk_1")), 0.4, 0.1)), 1.5, 0.75)

hum = loop(norm(src("charge", 1.0, 2.2)), 0.2)
crackle = norm(src("crackleelectricityloop"))
bed = np.tile(crackle, int(np.ceil(len(hum) / len(crackle))))[:len(hum)]
spark = clip("spark", 0.08, 0.25, 0.1)
burst = clip("continuousspark", 0.0, 0.22, 0.05)
rng = np.random.default_rng(3)
pops = np.zeros(len(hum))
for at in rng.uniform(0.05, len(hum) / SR - 0.3, 9):
    piece = spark if rng.random() < 0.5 else burst
    start = int(at * SR)
    pops[start:start + len(piece)] += piece * rng.uniform(0.4, 1.0)
hum_mix = drive(hum * 0.8 + norm(high(bed, 1500)) * 0.35 + norm(pops) * 0.5, 1.6) * 0.85
wav.write(f"{OUT}/Electric_Hum_Loop.wav", SR, (hum_mix * 32767).astype(np.int16))
print("SFX_OK")
