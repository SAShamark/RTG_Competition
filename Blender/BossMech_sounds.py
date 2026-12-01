import os, sys, wave
import numpy as np
from scipy import signal

# usage: python BossMech_sounds.py <dir with source WAVs> <project SFX dir> <output dir>
# sources are the CC0 recordings listed in SoundSources/SOURCES.txt, converted with:
#   ffmpeg -i x.mp3 -ac 1 -ar 44100 -c:a pcm_s16le x.wav
SR = 44100
SOURCES, PROJECT_SFX, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
RNG = np.random.default_rng(7)
CACHE = {}


def load(name, folder=None):
    key = (name, folder)
    if key in CACHE:
        return CACHE[key]
    with wave.open(os.path.join(folder or SOURCES, name + '.wav'), 'rb') as w:
        channels, width, rate, frames = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
        raw = w.readframes(frames)
    dtype = {1: np.uint8, 2: np.int16, 4: np.int32}[width]
    x = np.frombuffer(raw, dtype=dtype).astype(np.float64)
    x = (x - 128) / 128 if width == 1 else x / float(2 ** (8 * width - 1))
    if channels > 1:
        x = x.reshape(-1, channels).mean(axis=1)
    if rate != SR:
        x = signal.resample_poly(x, SR, rate)
    CACHE[key] = x
    return x


def norm(x):
    peak = np.max(np.abs(x))
    return x / peak if peak > 0 else x


def game(name):
    return norm(load(name, PROJECT_SFX))


def part(name, start=0.0, length=None, fade=0.04):
    x = load(name)
    i = int(start * SR)
    x = (x[i:] if length is None else x[i:i + int(length * SR)]).copy()
    n = min(int(fade * SR), len(x) // 2)
    if n > 0:
        head = min(n, 128)
        x[:head] *= np.linspace(0, 1, head)
        x[-n:] *= np.linspace(1, 0, n)
    return norm(x)


def hit(name, length=None, pre=0.004, ratio=0.3, fade=0.04):
    level = np.abs(load(name))
    onset = int(np.argmax(level > ratio * level.max()))
    return part(name, max(0.0, onset / SR - pre), length, fade)


def pitch(x, ratio):
    return signal.resample(x, max(8, int(len(x) / ratio)))


# a moving source: the playback rate slides, so pitch falls as the rocket flies away and rises as it comes in
def glide(x, start, end):
    position = np.cumsum(np.linspace(start, end, len(x)))
    position = position[position < len(x) - 1]
    return np.interp(position, np.arange(len(x)), x)


# early reflections off the street facades: a few darker, quieter repeats before the diffuse tail
def slap(x, delays=(0.11, 0.19, 0.31), gains=(0.34, 0.22, 0.13), cutoff=2500):
    out = np.zeros(len(x) + int(SR * max(delays)))
    out[:len(x)] += x
    dark = filt(x, 'low', cutoff)
    for delay, gain in zip(delays, gains):
        i = int(delay * SR)
        out[i:i + len(x)] += dark * gain
    return out


def decay(x, seconds):
    return x * np.exp(-np.arange(len(x)) / SR / seconds)


def swell(x, attack, release):
    t = np.arange(len(x)) / SR
    return x * np.clip(t / attack, 0, 1) * np.clip((t[-1] - t) / release, 0, 1)


def filt(x, kind, cutoff, order=2):
    sos = signal.butter(order, np.asarray(cutoff) / (SR / 2), btype=kind, output='sos')
    return signal.sosfilt(sos, x)


def mix(duration, layers):
    buf = np.zeros(int(SR * duration))
    for x, at, gain in layers:
        i = int(at * SR)
        n = min(len(x), len(buf) - i)
        if n > 0:
            buf[i:i + n] += x[:n] * gain
    return buf


def hall(x, wet=0.2, seconds=1.6, predelay=0.025):
    n = int(SR * seconds)
    t = np.arange(n) / SR
    tail = RNG.standard_normal(n) * np.exp(-t / (seconds / 5.5))
    tail = filt(filt(tail, 'low', 3800), 'high', 90)
    tail /= np.sqrt(np.sum(tail ** 2))
    late = signal.fftconvolve(x, tail)[:len(x) + n]
    out = np.zeros(len(x) + n + int(predelay * SR))
    out[:len(x)] += x
    out[int(predelay * SR):int(predelay * SR) + len(late)] += late * wet
    return out


def weight(x, amount=0.5, cutoff=110):
    return x + filt(x, 'low', cutoff, 4) * amount


def finish(x, peak=0.93, drive=1.3, fade=0.06):
    x = np.tanh(x / np.max(np.abs(x)) * drive)
    loud = np.where(np.abs(x) > 0.003 * np.max(np.abs(x)))[0]
    x = x[:min(len(x), loud[-1] + int(0.05 * SR))]
    x = x / np.max(np.abs(x)) * peak
    n = min(int(SR * fade), len(x) // 2)
    x[-n:] *= np.linspace(1, 0, n)
    return x


def save(name, x):
    os.makedirs(OUT, exist_ok=True)
    data = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print(f'{name}: {len(x) / SR:.2f}s rms={np.sqrt(np.mean(x ** 2)):.3f}')


TR = 'fs_transformers'


def step(core, core_pitch, slam, thud, hiss):
    return finish(hall(weight(mix(1.9, [
        (pitch(part(core), core_pitch), 0.0, 1.0),
        (slam, 0.0, 0.8),
        (thud, 0.0, 0.5),
        (pitch(part('fs_metal_collision'), 0.9), 0.01, 0.3),
        (hiss, 0.16, 0.12),
    ]), 0.6), 0.14, 1.3), drive=1.5)


def hero_stomp():
    return finish(hall(weight(mix(5.0, [
        (part(TR, 135.58, 3.4), 0.0, 1.0),
        (part('fs_impact_052'), 0.0, 0.9),
        (pitch(part('fs_mech_step_1'), 0.6), 0.0, 1.0),
        (part('fs_explosion_exp', 0.55), 0.0, 0.6),
        (pitch(part('fs_metal_collision'), 0.7), 0.0, 0.5),
        (part('fs_impact_110'), 0.0, 0.5),
        (part('fs_scrap_metal', 0.0, 1.3), 0.06, 0.35),
        (part('fs_scrap_metal', 10.82, 3.0), 0.25, 0.25),
    ]), 0.8, 90), 0.32, 2.6), drive=1.7, fade=0.4)


def engine_loop():
    length, fade = 4.0, 0.9
    raw = filt(weight(part(TR, 14.5, length + fade, 0.0), 0.5), 'low', 1600)
    n, f = int(length * SR), int(fade * SR)
    k = np.linspace(0, np.pi / 2, f)
    loop = raw[:n].copy()
    loop[:f] = raw[:f] * np.sin(k) + raw[n:n + f] * np.cos(k)
    loop = np.tanh(loop / np.max(np.abs(loop)) * 1.2)
    return loop / np.max(np.abs(loop)) * 0.8


def shot_fire():
    return finish(hall(mix(2.4, [
        (pitch(hit('fs_can_tank', 2.0, fade=0.6), 0.9), 0.0, 1.0),
        (hit('fs_can_elboss', 1.6, fade=0.5), 0.0, 0.55),
        (filt(hit('fs_can_kneeling', 1.4, fade=0.5), 'high', 200), 0.0, 0.9),
        (hit('fs_fw_short', 1.0, fade=0.3), 0.02, 0.75),
        (pitch(hit('fs_fw_basic1', 1.8, fade=0.8), 0.9), 0.03, 0.3),
        (part(TR, 120.90, 0.84), 0.0, 0.3),
    ]), 0.12, 1.3), drive=1.9, fade=0.25)


def shot_water():
    return finish(hall(weight(mix(2.0, [
        (part('fs_liquid_gun', 0.1), 0.0, 1.0),
        (filt(part('fs_explosion_exp', 0.6, 1.0), 'low', 400), 0.0, 0.5),
        (game('Gun_Shot_Water'), 0.0, 0.5),
        (pitch(part('fs_heavy_impacts', 6.34, 0.38), 0.7), 0.0, 0.5),
    ]), 0.4), 0.14, 1.2), drive=1.4)


def mode_switch():
    return finish(hall(mix(2.4, [
        (part(TR, 57.86, 1.48), 0.0, 1.0),
        (part('fs_servo_short'), 0.05, 0.35),
        (part(TR, 150.48, 0.94), 1.05, 0.7),
    ]), 0.14, 1.2))


def cockpit_open():
    return finish(hall(mix(4.4, [
        (part('fs_hydraulic_door', 0.0, 4.2, 0.3), 0.0, 0.45),
        (part(TR, 111.44, 2.08), 0.1, 0.9),
        (pitch(part('fs_heavy_impacts', 0.28, 0.4), 0.7), 0.62, 0.5),
        (part(TR, 126.20, 2.26), 1.7, 0.8),
        (part('fs_hydraulics', 0.30, 3.6, 0.2), 0.2, 0.22),
        (part('fs_metal_collision'), 3.6, 0.55),
    ]), 0.16, 1.4))


def cockpit_close():
    return finish(hall(mix(4.5, [
        (part(TR, 130.62, 3.52), 0.0, 0.9),
        (part('fs_hydraulics', 6.94, 2.2, 0.2), 0.4, 0.28),
        (part(TR, 123.28, 1.58), 2.0, 0.8),
        (pitch(part('fs_metal_collision'), 0.8), 2.08, 1.0),
        (part('fs_hydraulics', 4.6, 1.7, 0.2), 2.8, 0.3),
        (pitch(part('fs_mech_step_2'), 0.9), 3.6, 0.5),
    ]), 0.16, 1.4))


def smash(crash, crash_at, extra, glass=None):
    layers = [
        (crash, 0.0, 1.0),
        (extra, crash_at, 0.7),
        (part('fs_metal_crash_2'), 0.03, 0.5),
        (pitch(part('fs_heavy_impacts', 9.6, 0.56), 0.7), 0.0, 0.7),
    ]
    if glass:
        layers.append((game(glass), 0.05, 0.6))
    return finish(hall(weight(mix(3.6, layers), 0.4), 0.16, 1.3), drive=1.5)


def roar():
    return finish(hall(weight(mix(4.2, [
        (swell(part(TR, 143.50, 3.4, 0.5), 0.05, 0.9), 0.0, 1.0),
        (part(TR, 106.40, 2.72), 0.0, 0.7),
        (part('fs_impact_110'), 0.0, 0.4),
    ]), 0.5), 0.22, 2.0), drive=1.6, fade=0.3)


def meteor_impact():
    return finish(hall(mix(6.0, [
        (pitch(hit('fs_exp_tommccann', 5.5, fade=1.5), 0.85), 0.0, 1.0),
        (pitch(hit('fs_exp_flashtrauma', 2.6, fade=0.5), 0.8), 0.0, 0.7),
        (filt(hit('fs_exp_cineboom', 3.5, fade=1.0), 'low', 120, 4), 0.0, 0.9),
        (filt(hit('fs_exp_unfa_grenade', 0.4, fade=0.2), 'high', 300), 0.0, 0.35),
        (pitch(hit('fs_fw_basic2', 3.0, fade=1.0), 0.8), 0.04, 0.35),
        (filt(part('fs_th_close', 0.85, 4.5, 1.5), 'low', 1500), 0.05, 0.3),
        (hit('fs_deb_bricks', 3.5, fade=0.8), 0.35, 0.28),
        (filt(part('fs_deb_gravel', 2.3, 3.5, 1.0), 'low', 6000), 0.7, 0.1),
    ]), 0.16, 2.4), drive=2.0, fade=0.5)


# a real launch: ignition pop, then a tearing, crackling roar whose pitch and brightness fall as the rocket leaves
def missile_launch(hiss_from, roar_from, tone):
    body = mix(2.4, [
        (part('fs_la_jacco', hiss_from, 2.3, 0.3), 0.0, 0.7),
        (filt(part('fs_la_nhm', roar_from, 2.3, 0.3), 'low', 3500), 0.0, 0.65),
        (hit('fs_rk_firework2', 1.4, ratio=0.15, fade=0.3), 0.0, 0.5),
        (decay(part('fs_rk_exhaust_close', 0.4, 1.6, 0.3), 0.45), 0.0, 0.4),
    ])
    return finish(hall(mix(2.5, [
        (pitch(hit('fs_la_cas', 0.6, fade=0.3), tone), 0.0, 0.85),
        (decay(glide(body, 1.08 * tone, 0.8 * tone), 0.75), 0.01, 1.0),
    ]), 0.1, 1.0), drive=1.6, fade=0.3)


# the last moment of an incoming rocket: the roar swells and its pitch climbs until the blast cuts it off
def missile_incoming(scream_from, tone):
    body = mix(0.8, [
        (part('fs_rk_scream', scream_from, 0.8, 0.02), 0.0, 0.8),
        (part('fs_la_jacco', 0.3, 0.8, 0.02), 0.0, 0.6),
        (filt(part('fs_la_nhm', 1.0, 0.8, 0.02), 'low', 3000), 0.0, 0.5),
    ])
    body = glide(body, 0.86 * tone, 1.22 * tone)
    rise = (np.arange(len(body)) / len(body)) ** 2.2
    x = body * rise
    x = x / np.max(np.abs(x)) * 0.9
    n = int(0.03 * SR)
    x[-n:] *= np.linspace(1, 0, n)
    return x


# crack of the shock front, body boom, slap-back off the buildings, then rumble and falling debris
def rocket_blast(body, body_pitch, punch, punch_pitch, sub, crack, debris):
    return finish(hall(slap(mix(3.0, [
        (pitch(hit(body, 2.4, fade=0.7), body_pitch), 0.0, 1.0),
        (pitch(hit(punch, 1.4, fade=0.4), punch_pitch), 0.0, 0.7),
        (filt(hit(sub, 1.4, fade=0.6), 'low', 110, 4), 0.0, 0.5),
        (filt(hit(crack, 0.35, fade=0.15), 'high', 400), 0.0, 0.5),
        (debris, 0.3, 0.22),
    ])), 0.14, 1.5), drive=1.9, fade=0.3)


HISS_A = part('fs_hydraulics', 4.60, 1.2, 0.2)
HISS_B = part('fs_hydraulics', 0.30, 1.0, 0.2)
save('Boss_Step_0', step('fs_mech_step_1', 0.85, part(TR, 116.80, 1.32), pitch(part('fs_heavy_impacts', 9.6, 0.56), 0.6), HISS_A))
save('Boss_Step_1', step('fs_mech_step_2', 0.85, part(TR, 118.30, 0.96), pitch(part('fs_heavy_impacts', 0.28, 0.4), 0.55), HISS_B))
save('Boss_Step_2', step('fs_mech_step_1', 0.75, part(TR, 119.50, 1.12), pitch(part('fs_heavy_impacts', 6.34, 0.38), 0.6), HISS_A))
save('Boss_Hero_Stomp', hero_stomp())
save('Boss_Engine_Loop', engine_loop())
save('Boss_Shot_Fire', shot_fire())
save('Boss_Shot_Water', shot_water())
save('Boss_Mode_Switch', mode_switch())
save('Boss_Cockpit_Open', cockpit_open())
save('Boss_Cockpit_Close', cockpit_close())
save('Boss_Smash_0', smash(part('fs_scrap_metal', 10.82, 3.0), 0.1, part('fs_crashing_metal', 0.08, 3.2)))
save('Boss_Smash_1', smash(part('fs_scrap_metal', 4.58, 1.68), 0.15, part('fs_scrap_metal', 7.98, 1.64), 'Glass_Shatter_2'))
save('Boss_Smash_2', smash(part('fs_scrap_metal', 0.0, 1.3), 0.1, part('fs_scrap_metal', 15.24, 1.28)))
save('Boss_Horn', roar())
save('Boss_Meteor_Impact', meteor_impact())
save('Boss_Missile_Launch', missile_launch(0.0, 0.3, 1.0))
save('Boss_Missile_Launch_1', missile_launch(0.5, 0.7, 0.93))
save('Boss_Missile_Incoming_0', missile_incoming(1.7, 1.0))
save('Boss_Missile_Incoming_1', missile_incoming(2.6, 1.08))
save('Boss_Rocket_Blast_0', rocket_blast('fs_exp_derp_big1', 0.9, 'fs_exp_miso_punchy', 1.0, 'fs_boom_zagames', 'fs_exp_unfa_grenade', hit('fs_deb_bricks', 2.0, fade=0.6)))
save('Boss_Rocket_Blast_1', rocket_blast('fs_exp_derp_big2', 0.85, 'fs_exp_qubodup', 0.9, 'fs_exp_mitchelk', 'fs_fw_short', part('fs_deb_bricks', 1.2, 2.0, 0.6)))
save('Boss_Rocket_Blast_2', rocket_blast('fs_exp_flashtrauma', 1.0, 'fs_exp_miso_punchy', 0.8, 'fs_exp_cineboom', 'fs_exp_unfa_grenade', filt(part('fs_deb_gravel', 2.3, 2.0, 0.6), 'low', 6000)))
