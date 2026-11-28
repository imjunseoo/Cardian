"""3장 효과음용 합성 재료 -> build/synth/ch3/*.wav (mono, 44.1 kHz).

받아 둔 CC0 녹음에 없는 결(돌이 갈리는 소리, 금이 번지는 '빠직', 잿빛 먼지, 붉은 잎 바스락, 돌문이 숨 쉬듯 떨림,
각인의 푸른 울림)을 만든다. cc0_assets.py가 L("synth", "<이름>.wav")로 CC0 녹음과 겹쳐 쓴다.

python ch3_synth.py
"""
import zlib
from pathlib import Path

import numpy as np

from nb.dsp import SR, N, T, TAU, rng, lp, hp, bp, white, colored_noise, env_points, env_exp, modes, write_wav, fade

OUT = Path(__file__).resolve().parent / "build" / "synth" / "ch3"


def norm(x, pk=0.7):
    return x / (np.max(np.abs(x)) + 1e-12) * pk


def stick_slip(n, rate, seed, jitter=0.5, rate_end=None):
    """random grain envelope: rough surfaces catching and slipping (rate may glide to rate_end)"""
    r = rng(seed)
    e = np.zeros(n)
    t = 0
    while t < n:
        rt = rate if rate_end is None else rate + (rate_end - rate) * t / n
        a = r.uniform(0.2, 1.0)
        m = max(8, int(SR / rt * r.uniform(0.5, 1.5)))
        g = np.exp(-np.arange(m) / (m * 0.35)) * a
        e[t:t + m] += g[:n - t]
        t += max(1, int(SR / rt * r.uniform(1 - jitter, 1 + jitter)))
    return e


def grind(dur, seed=1, rate=35.0, lo=180.0, hi=1600.0, rumble=0.8, pts=None, rate_end=None):
    """stone on stone: band noise gated by stick-slip grains + fine grit + low rumble"""
    n = N(dur)
    body = bp(colored_noise(n, -2.0, seed), lo, hi, 2) * (0.35 + stick_slip(n, rate, seed + 1, rate_end=rate_end))
    grit = bp(white(n, seed + 2), 1500, 5000, 2) * stick_slip(n, rate * 2.3, seed + 3) ** 2 * 0.25
    rum = lp(colored_noise(n, -4.0, seed + 4), 110, 4) * rumble
    env = env_points(n, pts or [(0, 0), (0.15, 1), (dur - 0.25, 0.9), (dur, 0)])
    return norm((body + grit + rum) * env)


def tick(seed, f_lo=1200.0, f_hi=4500.0, tau=0.006):
    """one stone crack 'tick': 3 random stiff modes + a short noise spit"""
    r = rng(seed)
    n = N(0.05)
    fs = np.exp(r.uniform(np.log(f_lo), np.log(f_hi), 3))
    y = modes(n, fs, [1.0, 0.6, 0.4], [tau, tau * 0.7, tau * 0.5], seed=seed)
    y += 0.5 * bp(white(n, seed + 7), 2000, 7000, 2) * env_exp(n, 0.002)
    return y


def crackle(dur=0.5, seed=10, r0=8.0, r1=90.0, groan=0.6):
    """cracks spreading over a body: ticks accelerate r0 -> r1 per s and get louder, under a rising low groan"""
    r = rng(seed)
    n = N(dur + 0.06)
    y = np.zeros(n)
    t, k = 0.0, 0
    while t < dur:
        x = t / dur
        g = (0.25 + 0.75 * x ** 1.2) * r.uniform(0.5, 1.0)
        tk = tick(seed * 1000 + k, 900 + 600 * x, 3500 + 2500 * x, tau=0.004 + 0.006 * r.uniform())
        y[N(t):N(t) + len(tk)] += g * tk[:n - N(t)]
        t += (1.0 / (r0 + (r1 - r0) * x ** 1.5)) * r.uniform(0.6, 1.4)
        k += 1
    tt = T(n)
    f = 62 - 14 * tt / dur
    ph = TAU * np.cumsum(f) / SR
    low = (np.sin(ph) + 0.4 * np.sin(2.01 * ph)) * env_points(n, [(0, 0), (dur * 0.9, 1), (dur + 0.06, 0)])
    low += lp(colored_noise(n, -3.0, seed + 5), 300, 2) * env_points(n, [(0, 0), (dur, 0.8), (dur + 0.06, 0)])
    return norm(y + groan * 0.25 * low)


def dust(dur=2.2, seed=20):
    """a cloud of ash dust bursting out and settling: bright part dies fast, dull part lingers"""
    n = N(dur)
    a = bp(white(n, seed), 1800, 7000, 2) * env_exp(n, 0.12, attack=0.004)
    b = bp(colored_noise(n, -2.0, seed + 1), 200, 1800, 2) * env_exp(n, 0.45, attack=0.01)
    c = lp(colored_noise(n, -3.0, seed + 2), 400, 2) * env_exp(n, 0.9, attack=0.03)
    return norm(fade(0.5 * a + 0.8 * b + 0.6 * c, 0.0, 0.3))


def leaves(dur=1.5, seed=30, density=140.0, pts=None):
    """dry leaves rustling: many tiny crinkles (5-30 ms band noise), density follows the envelope"""
    r = rng(seed)
    n = N(dur)
    env = env_points(n, pts or [(0, 0), (0.1, 1), (dur * 0.5, 0.6), (dur, 0)])
    y = np.zeros(n + N(0.04))
    t = 0.0
    while t < dur:
        e = env[min(n - 1, N(t))]
        m = N(r.uniform(0.005, 0.03))
        lo = float(np.exp(r.uniform(np.log(1200), np.log(3500))))
        g = bp(white(m, int(t * 1e5) + seed), lo, lo * 2.2, 2) * np.hanning(m) * r.uniform(0.3, 1.0) * e
        y[N(t):N(t) + m] += g
        t += r.exponential(1.0 / (10 + density * e))
    return norm(y[:n])


def tremble(dur=0.9, seed=40, f=42.0, shudder=9.0):
    """a round stone door 'breathes': one low swell with a shudder (tremolo)"""
    n = N(dur)
    tt = T(n)
    sw = np.sin(np.pi * np.clip(tt / dur, 0, 1)) ** 1.5
    tr = 0.6 + 0.4 * np.sin(TAU * shudder * tt)
    y = (np.sin(TAU * f * tt) + 0.5 * np.sin(TAU * 2 * f * tt + 1.0)) * 0.6
    y += lp(colored_noise(n, -4.0, seed), 180, 4)
    return norm(y * sw * tr)


def glow(dur=1.4, seed=50, base=523.25):
    """rune glow: a soft rising chord (C5 G5 C6 E6 slightly detuned) + tiny sparkle grains, swells and fades"""
    r = rng(seed)
    n = N(dur)
    tt = T(n)
    env = env_points(n, [(0, 0), (dur * 0.45, 1), (dur, 0)]) ** 1.3
    y = np.zeros(n)
    for k, (q, a) in enumerate([(1.0, 1.0), (1.5, 0.6), (2.0, 0.5), (2.52, 0.25)]):
        for d in (-0.003, 0.003):
            y += a * np.sin(TAU * base * q * (1 + d) * tt * (1 + 0.02 * tt / dur) + k)
    y *= env
    sp = np.zeros(n + N(0.05))
    t = 0.05
    while t < dur * 0.9:
        m = N(0.04)
        f = float(np.exp(r.uniform(np.log(2600), np.log(6000))))
        sp[N(t):N(t) + m] += np.sin(TAU * f * T(m)) * env_exp(m, 0.008) * r.uniform(0.3, 1.0) * env[N(t)]
        t += r.exponential(1 / 22.0)
    return norm(y * 0.25 + 0.5 * sp[:n])


MAKE = {
    "grind_wake": lambda: grind(1.5, seed=1, rate=28.0, pts=[(0, 0), (0.2, 0.7), (0.9, 1.0), (1.3, 0.6), (1.5, 0)]),
    "grind_roll": lambda: grind(2.6, seed=2, rate=14.0, lo=90.0, hi=1100.0, rumble=1.2, rate_end=9.0,
                                pts=[(0, 0), (0.4, 1.0), (2.0, 0.8), (2.6, 0)]),
    "crack_spread": lambda: crackle(0.5, seed=10),
    "crack_small": lambda: crackle(0.18, seed=11, r0=30.0, r1=60.0, groan=0.0),
    "dust_burst": lambda: dust(2.2, seed=20),
    "dust_small": lambda: dust(0.9, seed=21),
    "leaves_burst": lambda: leaves(1.6, seed=30, density=160.0, pts=[(0, 0), (0.05, 1), (0.5, 0.5), (1.6, 0)]),
    "leaves_soft": lambda: leaves(1.0, seed=31, density=60.0),
    "door_breath": lambda: tremble(0.9, seed=40),
    "rune_glow": lambda: glow(1.4, seed=50),
}


def build():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, fn in MAKE.items():
        y = fn()
        write_wav(OUT / f"{name}.wav", y, seed=zlib.crc32(name.encode()) & 0xFFFF)
        print(f"{name:14s} {len(y) / SR:5.2f}s")


if __name__ == "__main__":
    build()
