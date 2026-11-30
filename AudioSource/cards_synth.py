"""새 카드(2026-11-30, Docs/CARD_TREES.md) 효과음용 합성 재료 -> build/synth/cards/*.wav (mono, 44.1 kHz).

받아 둔 CC0 녹음에 없는 결: 칼끝에 모이는 마력의 '웅'(낮게 → 높게), 연막 '쉬익', 불발 '픽', 모여드는 별빛,
사슬 회전 바람, 유리 같은 반짝임, 눈에 안 보이는 일섬의 공기 가르기, 도는 표창의 휘파람.
cc0_assets.py가 L("synth", "cards/<이름>.wav")로 CC0 녹음과 겹쳐 쓴다.

python cards_synth.py
"""
import zlib
from pathlib import Path

import numpy as np

from nb.dsp import SR, N, T, TAU, rng, lp, hp, bp, white, colored_noise, env_points, env_exp, modes, write_wav, fade
from ch3_synth import norm

OUT = Path(__file__).resolve().parent / "build" / "synth" / "cards"


def mana_hum(dur=0.6, f0=95.0, f1=520.0, seed=1):
    """the orb at the blade tip: a low hum that rises and brightens, pulsing faster as it fills"""
    n = N(dur)
    tt = T(n)
    x = tt / dur
    f = f0 * (f1 / f0) ** (x ** 1.6)
    ph = TAU * np.cumsum(f) / SR
    tone = np.sin(ph) + 0.5 * np.sin(2 * ph + 0.3) + 0.25 * np.sin(3 * ph + 1.1) + 0.12 * np.sin(5 * ph)
    tone += 0.35 * np.sin(1.005 * ph + 2.0)  # slow beating
    puls = 0.75 + 0.25 * np.sin(TAU * np.cumsum(6 + 22 * x ** 2) / SR)
    air = bp(colored_noise(n, -1.0, seed), 1500, 6000, 2) * x ** 2 * 0.35
    env = env_points(n, [(0, 0), (0.08, 0.35), (dur * 0.8, 0.8), (dur, 1.0)])
    return norm(fade((tone * puls * 0.5 + air) * env, 0.0, 0.01))


def hiss(dur=1.1, seed=2):
    """smoke pouring out: fast bright hiss that settles into a softer one"""
    n = N(dur)
    a = bp(white(n, seed), 2500, 9000, 2) * env_exp(n, 0.12, attack=0.01)
    b = bp(colored_noise(n, -1.0, seed + 1), 900, 4500, 2) * env_exp(n, 0.45, attack=0.03)
    return norm(fade(0.6 * a + 0.8 * b, 0.0, 0.25))


def fizzle(dur=0.4, seed=3):
    """the orb goes out: a falling 'pew' + sputtering crackle"""
    r = rng(seed)
    n = N(dur)
    tt = T(n)
    f = 620 * (150 / 620) ** (tt / dur)
    tone = np.sin(TAU * np.cumsum(f) / SR) * env_exp(n, 0.08, attack=0.002)
    cr = np.zeros(n)
    t = 0.01
    while t < dur * 0.8:
        m = N(0.006)
        cr[N(t):N(t) + m] += bp(white(m, int(t * 1e5)), 2000, 7000, 2) * np.hanning(m) * r.uniform(0.3, 1.0) * (1 - t / dur)
        t += r.exponential(1 / 45.0)
    return norm(0.8 * tone + 0.6 * cr)


def star_gather(dur=0.56, seed=4):
    """starlight gathering from above: tiny bell pings, denser and higher toward the end, over a rising swell"""
    r = rng(seed)
    n = N(dur + 0.25)
    y = np.zeros(n)
    t = 0.0
    while t < dur:
        x = t / dur
        m = N(0.2)
        f = float(np.exp(r.uniform(np.log(1800 + 2500 * x), np.log(3500 + 4000 * x))))
        p = modes(m, [f, f * 2.01, f * 2.76], [1.0, 0.25, 0.1], [0.08, 0.04, 0.02], seed=int(t * 1e4))
        y[N(t):N(t) + m] += p * (0.3 + 0.7 * x) * r.uniform(0.4, 1.0)
        t += r.exponential(1 / (14 + 70 * x ** 1.5))
    tt = T(n)
    f = 700 * (1400 / 700) ** np.clip(tt / dur, 0, 1)
    sw = (np.sin(TAU * np.cumsum(f) / SR) + 0.5 * np.sin(TAU * np.cumsum(1.5 * f) / SR)) * \
        env_points(n, [(0, 0), (dur, 1.0), (dur + 0.05, 0), (dur + 0.25, 0)]) ** 2
    return norm(y + 0.2 * sw)


def whirl_air(dur=0.32, rot=14.0, seed=5):
    """something swung in circles: a whoosh that pulses once per turn"""
    n = N(dur)
    tt = T(n)
    am = 0.35 + 0.65 * (0.5 + 0.5 * np.sin(TAU * rot * tt - np.pi / 2)) ** 2
    nz = bp(colored_noise(n, -1.0, seed), 400, 3500, 2)
    return norm(fade(nz * am * env_points(n, [(0, 0), (0.05, 1), (dur - 0.08, 0.8), (dur, 0)]), 0.0, 0.02))


def glass_sparkle(dur=1.0, seed=6):
    """a shower of glassy high rings (mana blast)"""
    r = rng(seed)
    n = N(dur)
    y = np.zeros(n)
    for k in range(18):
        t0 = r.uniform(0, 0.25) * (k / 18) ** 0.5
        f = float(np.exp(r.uniform(np.log(2500), np.log(7500))))
        m = n - N(t0)
        y[N(t0):] += modes(m, [f, f * 1.47, f * 2.09], [1.0, 0.4, 0.2], [0.25, 0.12, 0.06], seed=600 + k) * r.uniform(0.3, 1.0)
    return norm(hp(y, 1800, 2))


def slice_air(dur=0.12, seed=7):
    """an unseen cut: a razor-thin air tear, bright band sweeping down"""
    n = N(dur)
    nz = white(n, seed)
    hi = bp(nz, 4000, 11000, 2) * env_exp(n, 0.012, attack=0.0008)
    mid = bp(nz, 1200, 4000, 2) * env_exp(n, 0.035, attack=0.002)
    return norm(fade(0.9 * hi + 0.6 * mid, 0.0, 0.02))


def spin_whistle(dur=0.22, f0=3200.0, f1=2300.0, rot=34.0, seed=8):
    """a thrown star spinning past: narrow band whistle with a spin flutter, falling pitch (moving away)"""
    n = N(dur)
    tt = T(n)
    nz = white(n, seed)
    f = f0 * (f1 / f0) ** (tt / dur)
    # time-varying narrow band: sum of a few fixed bands crossfaded along the glide
    bands = np.linspace(f0, f1, 5)
    y = np.zeros(n)
    for k, fc in enumerate(bands):
        w = np.clip(1 - np.abs(f - fc) / (abs(f0 - f1) / 4 + 1e-9), 0, 1)
        y += bp(nz, fc * 0.9, fc * 1.1, 2) * w
    am = 0.4 + 0.6 * (0.5 + 0.5 * np.sin(TAU * rot * tt)) ** 2
    return norm(fade(y * am * env_points(n, [(0, 0), (0.03, 1), (dur, 0)]), 0.0, 0.02))


MAKE = {
    "mana_hum": lambda: mana_hum(),
    "hiss": lambda: hiss(),
    "fizzle": lambda: fizzle(),
    "star_gather": lambda: star_gather(),
    "whirl_air": lambda: whirl_air(),
    "glass_sparkle": lambda: glass_sparkle(),
    "slice_air": lambda: slice_air(),
    "spin_a": lambda: spin_whistle(seed=8),
    "spin_b": lambda: spin_whistle(0.2, 3600.0, 2600.0, 38.0, seed=9),
    "spin_c": lambda: spin_whistle(0.24, 2900.0, 2100.0, 30.0, seed=10),
}


def build():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, fn in MAKE.items():
        y = fn()
        write_wav(OUT / f"{name}.wav", y, seed=zlib.crc32(name.encode()) & 0xFFFF)
        print(f"{name:14s} {len(y) / SR:5.2f}s")


if __name__ == "__main__":
    build()
