"""amb_forest -> build/masters/amb_forest.wav (then encode_ogg.py -> Assets/Audio/BGM/amb_forest.ogg), stereo, seamless.

Starting forest near the beginner village (Docs/GDD.md 3): leaf wind with gusts, a distant brook, sparse birds
(warbler trills, slow whistles, a soft dove-like two-note call), one wood creak, and - the fusionpunk wink -
a far-off village clock tower (gear clunk + two bell strokes) once per loop.

Loop safety (same as GameDevKit make_amb): circular FFT noise, LFOs with an integer number of cycles per loop,
filters run on [loop, loop] keeping the 2nd copy, one-off events placed on a longer buffer and folded back (wrap).
"""
import sys
from pathlib import Path

import numpy as np

from nb.dsp import (SR, N, T, TAU, rng, db2a, a2db, lp, hp, bp, svf, colored_noise, wrap, circular_process, mix_into,
                    pan, make_ir, conv, modes, resonator, env_points, env_exp, white, sine, write_wav, limiter,
                    true_peak)
from nb.measure import integrated_lufs

OUT = Path(__file__).resolve().parent / "build" / "masters"


def periodic_lfo(L, seed, kmax=10, slope=1.0, kmin=1):
    """smooth random function with period L samples, normalised to [-1, 1]"""
    r = rng(seed)
    t = np.arange(L) / L
    x = np.zeros(L)
    for k in range(kmin, kmax + 1):
        x += r.normal() / k ** slope * np.sin(TAU * k * t + r.uniform(0, TAU))
    return x / (np.max(np.abs(x)) + 1e-12)


def wetdry(y, ir, dry, wet):
    w = conv(y, ir) * wet
    return np.pad(y, ((0, 0), (0, w.shape[-1] - y.shape[-1]))) * dry + w


def circ(x, fn):
    return circular_process(x, fn, reps=2)


def finalize(y, target, ceiling=-1.5):
    y = y * db2a(target - integrated_lufs(y))
    if a2db(true_peak(y)) > ceiling:
        y = circular_process(y, lambda z: limiter(z, ceiling - 0.3), reps=2)
    return y - y.mean(axis=-1, keepdims=True)


# ------------------------------------------------------------------ birds
def chirp(f0, f1, dur, seed, fm_rate=0.0, fm_depth=0.0, shape=1.0):
    n = N(dur + 0.01)
    t = T(n)
    u = np.clip(t / dur, 0, 1) ** shape
    f = f0 + (f1 - f0) * u
    if fm_rate:
        f = f * (1 + fm_depth * np.sin(TAU * fm_rate * t))
    x = sine(f, n) + 0.12 * sine(2 * f, n)
    return x * env_points(n, [(0, 0), (dur * 0.15, 1), (dur * 0.7, 0.8), (dur, 0), (dur + 0.01, 0)])


def warbler(seed):
    """quick trill phrase: 6-12 short up/down chirps 2.4-4.2 kHz"""
    r = rng(seed)
    out = np.zeros(N(1.6))
    t = 0.0
    base = r.uniform(2600, 3300)
    cnt = int(r.integers(6, 12))
    for k in range(cnt):
        d = r.uniform(0.035, 0.07)
        up = r.random() < 0.6
        f0 = base * r.uniform(0.85, 1.1)
        f1 = f0 * (r.uniform(1.15, 1.35) if up else r.uniform(0.75, 0.9))
        mix_into(out, chirp(f0, f1, d, seed * 31 + k), N(t), r.uniform(0.5, 1.0) * (1 - 0.4 * k / cnt))
        t += d + r.uniform(0.015, 0.05)
        base *= r.uniform(0.97, 1.03)
    return out


def whistle(seed):
    """slow thrush-like slur, 2 notes"""
    r = rng(seed)
    out = np.zeros(N(1.4))
    f = r.uniform(1700, 2200)
    mix_into(out, chirp(f, f * r.uniform(1.2, 1.35), r.uniform(0.25, 0.35), seed, 5.5, 0.01, 0.6), 0, 1.0)
    f2 = f * r.uniform(1.05, 1.25)
    mix_into(out, chirp(f2 * 1.1, f2 * 0.92, r.uniform(0.2, 0.3), seed + 1, 6.0, 0.012), N(0.45), 0.8)
    return out


def dove(seed):
    """soft 'hoo-hoo' two-note call (low, breathy), far away"""
    out = np.zeros(N(1.6))
    for k, (t0, f, d) in enumerate([(0.0, 620.0, 0.32), (0.45, 520.0, 0.5)]):
        n = N(d + 0.05)
        tt = T(n)
        fv = f * (1 + 0.015 * np.sin(TAU * 18 * tt))
        x = sine(fv, n) + 0.08 * sine(2 * fv, n)
        x = x * env_points(n, [(0, 0), (0.06, 1), (d * 0.7, 0.8), (d, 0), (d + 0.05, 0)])
        x = x + 0.05 * bp(white(n, seed + k), 400, 1200) * env_points(n, [(0, 0), (0.05, 1), (d, 0)])
        mix_into(out, x, N(t0), 1.0)
    return out


# ------------------------------------------------------------------ other events
def creak(seed, f0, dur):
    rr = rng(seed)
    m = N(dur + 0.3)
    imp = np.zeros(m)
    tt = 0.02
    while tt < dur:
        imp[N(tt)] = rr.uniform(0.5, 1.0)
        rate = 14 + 20 * np.sin(np.pi * tt / dur)
        tt += (1 / rate) * rr.uniform(0.7, 1.35)
    y = sum(gn * resonator(imp, f0 * k, 16) for k, gn in [(1, 1.0), (2.11, 0.5), (3.3, 0.25)])
    return lp(y * env_points(m, [(0, 0), (0.1, 1), (dur * 0.8, 0.8), (dur, 0), (dur + 0.3, 0)]), 2000, 2)


def clock_tower(seed):
    """far-off village clock: a heavy gear clunk, a short whirr, then two bell strokes (A3, E3)"""
    n = N(9.0)
    out = np.zeros(n)
    clunk = modes(N(0.6), [140, 310, 520], [1, 0.5, 0.25], [0.12, 0.08, 0.05], seed=seed)
    mix_into(out, clunk, 0, 0.8)
    t = T(N(0.9))
    whirr_rate = 22 + 10 * np.sin(np.pi * t / 0.9)
    ph = np.cumsum(whirr_rate) / SR
    imp = (np.diff(np.floor(ph), prepend=0) > 0).astype(float)
    whirr = resonator(imp, 900, 12) + 0.6 * resonator(imp, 1500, 14)
    mix_into(out, whirr * env_points(len(t), [(0, 0), (0.15, 1), (0.75, 0.7), (0.9, 0)]), N(0.25), 0.25)

    def bell(f, s):
        m = N(5.5)
        ratios = [0.5, 1.0, 1.19, 1.5, 2.0, 2.52, 3.0]  # hum, prime, minor third, fifth, nominal ...
        amps = [0.6, 1.0, 0.5, 0.35, 0.45, 0.2, 0.12]
        taus = [3.0, 2.0, 1.4, 1.0, 0.9, 0.5, 0.35]
        return modes(m, [f * q for q in ratios], amps, taus, seed=s, attack=0.002, detune=0.0015)
    mix_into(out, bell(220.0, seed + 1), N(1.3), 1.0)
    mix_into(out, bell(164.81, seed + 2), N(3.3), 0.9)
    return lp(out, 2500, 2)


def brook(L, seed):
    """distant brook: dense tiny bubble chirps + band noise, circular (period L), stereo"""
    r = rng(seed)
    n_ext = L + N(1.0)
    out = np.zeros((2, n_ext))
    t = 0.0
    k = 0
    while t < L / SR:
        f0 = float(np.exp(r.uniform(np.log(350), np.log(1400))))
        d = r.uniform(0.008, 0.03)
        m = N(d + 0.01)
        tt = T(m)
        b = sine(f0 * (1 + 0.8 * tt / d), m) * env_exp(m, d / 3, 0.001)
        mix_into(out, pan(b, r.uniform(-0.8, -0.1)), N(t), r.uniform(0.2, 1.0))
        t += r.exponential(1 / 55.0)
        k += 1
    out = wrap(out, L)
    nz = np.stack([colored_noise(L, -2.0, seed + 1), colored_noise(L, -2.0, seed + 2)])
    nz = circ(nz, lambda z: bp(z, 300, 1800, 2))
    nz = nz * np.array([[0.9], [0.45]])
    return circ(out, lambda z: lp(z, 2500, 2)) * 0.6 + 0.25 * nz


# ------------------------------------------------------------------ forest
def amb_forest(L_sec=60.0):
    L = N(L_sec)
    n_ext = L + N(10)
    gust = periodic_lfo(L, 1, kmax=12, slope=0.9)
    flutter = periodic_lfo(L, 2, kmax=60, slope=0.6, kmin=12)
    g = np.clip(0.5 + 0.35 * gust, 0.12, 1.0) ** 1.4

    def nst(seed, slope):
        a, b, c = (colored_noise(L, slope, seed + i) for i in range(3))
        return np.stack([0.75 * a + 0.45 * b, 0.75 * a + 0.45 * c])
    low = circ(nst(10, -4.0), lambda z: lp(hp(z, 40, 2), 260, 4)) * (0.6 + 0.4 * g)
    leaves = circ(nst(20, -2.0), lambda z: bp(z, 700, 3800, 2)) * g ** 1.5 * (0.75 + 0.25 * flutter)
    hiss = circ(nst(30, -1.5), lambda z: bp(z, 2500, 5500, 2)) * g ** 2.0 * 0.5
    bed = 0.5 * low + 0.55 * leaves + 0.08 * hiss

    ev = np.zeros((2, n_ext))
    near_ir = make_ir(rt60=1.2, predelay=0.02, stereo=True, seed=81, brightness=5000, hf_ratio=0.4)
    far_ir = make_ir(rt60=3.0, predelay=0.05, stereo=True, seed=82, brightness=3000, hf_ratio=0.3)
    r = rng(90)
    # birds: (time, maker, gain, pan, far?)
    birds = []
    for k, st in enumerate([2.1, 7.8, 14.6, 21.3, 26.9, 33.5, 40.2, 46.8, 53.9, 58.7]):
        birds.append((st, warbler(100 + k), r.uniform(0.35, 0.6), r.uniform(-0.8, 0.8), k % 3 == 0))
    for k, st in enumerate([5.2, 18.4, 31.0, 44.1, 55.2]):
        birds.append((st, whistle(200 + k), r.uniform(0.4, 0.6), r.uniform(-0.7, 0.7), k % 2 == 1))
    for k, st in enumerate([10.5, 12.3, 37.6, 39.4]):
        birds.append((st, dove(300 + k // 2), 0.5, 0.6 if k < 2 else -0.55, True))
    for st, x, gn, p, far in birds:
        x = hp(lp(x, 5200, 2), 300, 2)
        y = pan(x, p)
        y = wetdry(y, far_ir, 0.5, 0.9) if far else wetdry(y, near_ir, 1.0, 0.35)
        mix_into(ev, y, N(st), gn * (0.45 if far else 1.0))
    # wood creaks
    for st, f0, d, p in [(16.9, 240, 1.4, -0.5), (49.5, 310, 1.0, 0.6)]:
        y = pan(creak(400 + int(st), f0, d), p)
        mix_into(ev, wetdry(y, far_ir, 1.0, 0.8), N(st), 0.22)
    # village clock tower, far away (once per loop)
    ct = pan(clock_tower(500), 0.35)
    mix_into(ev, wetdry(ct, far_ir, 0.25, 1.0), N(28.0), 0.5)
    ev = wrap(ev, L)

    bk = brook(L, 600)
    lv_bed = integrated_lufs(bed)
    ev *= db2a((lv_bed - 4) - integrated_lufs(ev))
    bk *= db2a((lv_bed - 9) - integrated_lufs(bk))
    y = bed + ev + bk
    y = circ(y, lambda z: lp(hp(z, 30, 2), 7000, 2))
    return finalize(y, -24.0)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    y = amb_forest()
    write_wav(OUT / "amb_forest.wav", y, seed=3)
    print("amb_forest", y.shape[-1] / SR)
