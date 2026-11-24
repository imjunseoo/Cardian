"""Cardian instruments: fantasy orchestra-ish voices + a little clockwork (fusionpunk). Mono out unless noted."""
import numpy as np

from .dsp import (SR, N, T, TAU, rng, lp, hp, bp, peq, sine, saw, white, env_exp, env_adsr, env_points, modes, svf,
                  sat, resonator, colored_noise)


def fiddle(freq, dur, vel=0.7, seed=0, glide_from=None, glide=0.06, vib_cents=16, vib_rate=5.6, release=0.12):
    """bowed fiddle: 2 saws through a violin-ish body (formant resonators), delayed vibrato, bow noise"""
    n = N(dur + release + 0.05)
    t = T(n)
    r = rng(seed)
    f = np.full(n, float(freq))
    if glide_from:
        f = freq + (glide_from - freq) * np.exp(-t / (glide / 3))
    vd = np.clip((t - 0.12) / 0.25, 0, 1)
    f = f * 2 ** (vib_cents * vd * np.sin(TAU * vib_rate * t + r.uniform(0, TAU)) / 1200)
    x = saw(f, n, r.uniform()) + 0.5 * saw(f * 1.0025, n, r.uniform())
    y = sum(g * resonator(x, fr, q) for fr, q, g in [(290, 2.5, 0.9), (540, 3.5, 1.0), (1150, 3.5, 0.75),
                                                       (2500, 3.0, 0.3)])
    y = y + 0.12 * resonator(bp(white(n, seed), 1200, 3800), 2200, 2.0)
    e = env_adsr(n, 0.05, 0.25, 0.82, release, dur)
    return lp(y * e, 4200, 2) * vel * 0.22


def horn(freq, dur, vel=0.7, seed=0, bright=1.0):
    """soft brass: 3 detuned saws, envelope-tracking low-pass, delayed vibrato"""
    n = N(dur + 0.3)
    t = T(n)
    r = rng(seed)
    vib = 1 + 0.003 * np.clip((t - 0.2) / 0.3, 0, 1) * np.sin(TAU * 5.0 * t)
    x = sum(saw(freq * vib * (1 + d), n, r.uniform()) for d in (-0.003, 0.0, 0.0031)) / 3
    e = env_adsr(n, 0.06, 0.3, 0.8, 0.25, dur)
    y = svf(x, (300 + 1300 * bright * e * vel) * (freq / 330.0) ** 0.3, 0.7, "lp") * e
    return y * vel * 0.32


def str_stac(freq, dur, vel=0.7, seed=0, bright=1.0):
    """staccato string section note (3 detuned saws, short bow)"""
    n = N(dur + 0.12)
    r = rng(seed)
    x = sum(saw(freq * (1 + d), n, r.uniform()) for d in (-0.004, 0.0, 0.0045)) / 3
    e = env_points(n, [(0, 0), (0.008, 1), (min(dur, 0.09), 0.55), (dur, 0.38), (dur + 0.1, 0)])
    y = lp(x, 700 + 1400 * bright * vel, 2)
    y = peq(y, 450, 3.0, 1.2)
    return y * e * vel * 0.3


def taiko(vel=0.9, f=72.0, decay=0.35, seed=0):
    n = N(decay * 4)
    t = T(n)
    fr = f + 0.5 * f * np.exp(-t / 0.03)
    body = sine(fr, n) * env_exp(n, decay, 0.002)
    skin = bp(white(n, seed), 150, 1200) * env_exp(n, 0.025, 0.001)
    slap = bp(white(n, seed + 1), 800, 3000) * env_exp(n, 0.004, 0.0004)
    return lp(sat(body + 0.35 * skin + 0.1 * slap, 1.4), 3500, 2) * vel * 0.8


def frame_drum(vel=0.7, seed=0, decay=0.07, f=164.81):
    """tuned to E3 by default (A minor)"""
    n = N(0.35)
    t = T(n)
    tone = sine(f + 0.3 * f * np.exp(-t / 0.01), n) * env_exp(n, decay * 1.2, 0.001)
    nz = bp(white(n, seed), 400, 4500) * env_exp(n, decay, 0.0008)
    return lp(0.6 * tone + 0.7 * nz, 5000, 2) * vel * 0.5


def clock(f=2400.0, vel=0.5, seed=0, tau=0.006):
    """clockwork tick (brass escapement)"""
    n = N(0.06)
    x = modes(n, [f, f * 1.83, f * 2.7], [1, 0.5, 0.2], [tau, tau * 0.6, tau * 0.4], seed=seed, attack=0.0002)
    t = T(n)
    x = x + 0.3 * sine(f * 0.2 + f * 0.1 * np.exp(-t / 0.002), n) * env_exp(n, 0.005, 0.0004)
    return lp(x, 6000, 2) * vel * 0.3


def anvil(f=880.0, vel=0.6, seed=0):
    """small anvil / forge ping (clockwork-forge accent)"""
    n = N(1.2)
    x = modes(n, [f, f * 2.76, f * 4.1, f * 5.4], [1, 0.4, 0.15, 0.06], [0.5, 0.2, 0.1, 0.05], seed=seed,
              attack=0.0004, detune=0.002)
    x = x + 0.4 * bp(white(n, seed), 1000, 4000) * env_exp(n, 0.002)
    return lp(x, 5000, 2) * vel * 0.2


def cym_swell(dur, seed=0):
    """reverse-cymbal-like noise swell (stereo)"""
    n = N(dur)
    out = []
    for c in range(2):
        x = lp(hp(colored_noise(n, -1.5, seed + c), 2500, 2), 7000, 2)
        out.append(x * env_points(n, [(0, 0), (dur * 0.92, 1), (dur, 0)]) ** 2)
    return np.stack(out) * 0.06
