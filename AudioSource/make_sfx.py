"""Cardian SFX -> Assets/Audio/SFX/*.wav (44.1 kHz / 16-bit / mono, TP <= -1 dBTP). Docs/ASSET_SPEC.md section 6.

python make_sfx.py [name_filter]

Sound palette
- sword : thin-blade inharmonic modes (1 : 2.756 : 5.404) + air whoosh. Energy kept in 0.5-5 kHz, 9 kHz LPF.
- magic : clear harmonic glass/bell resonance (A major family, matches the BGM key A minor -> A major).
- chain : many small metal link clinks (1.3-2.6 kHz) + heavier link body.
- fusionpunk accent: clockwork ratchet ticks (brass/wood body) on cards, commit, enemy wind-up, jingles.
Timing anchors follow Docs/FX_LOG.md (hit frames): slash 0.18 s, arcane 0.30 s, counter 0.15 s,
enemy_attack 0.28 s, potion drink 0.27 s, chain throw 0-0.12 s then dash 0.12-0.24 s.
"""
import json
import sys
import zlib
from pathlib import Path

import numpy as np

from nb.dsp import (SR, N, T, TAU, rng, mtof, hp, lp, bp, env_exp, env_points, env_adsr, modes, white, sine, saw,
                    fm, svf, sat, room, resonator, mix_into, colored_noise, write_wav, pulse)
from nb.sfxkit import add, place, glass_ping, metal_bar, metal_plate, thump, finish
from nb.music import guitar, ocarina, tri_bass, tom, fm_bell as mbell

ROOT = Path(__file__).resolve().parent.parent
OUT = Path(__file__).resolve().parent / "build" / "synth" / "SFX"  # synth set (in-game files come from cc0_assets.py)


# ============================================================ building blocks
def nrm(x):
    return x / (np.max(np.abs(x)) + 1e-12)


def swoosh(dur, f_lo, f_hi, peak, seed, q=1.6, f_end=None, rise_pow=2.0, fall_tau=None, slope=-1.0):
    """air whoosh: noise -> time-varying band-pass. centre glides f_lo -> f_hi (at `peak`) -> f_end."""
    n = N(dur)
    t = T(n)
    f_end = f_end or f_lo
    fall_tau = fall_tau or max(0.01, (dur - peak) / 4)
    up = f_lo + (f_hi - f_lo) * np.clip(t / peak, 0, 1) ** 1.5
    down = f_end + (f_hi - f_end) * np.exp(-np.maximum(t - peak, 0) / (1.5 * fall_tau))
    fc = np.where(t < peak, up, down)
    x = svf(colored_noise(n, slope, seed), fc, q, "bp")
    e = np.where(t < peak, np.clip(t / peak, 0, 1) ** rise_pow, np.exp(-np.maximum(t - peak, 0) / fall_tau))
    return x * e


def blade(f, tau, n=None, seed=0, bright=1.0, detune=0.0025, attack=0.0006):
    """thin steel blade ring (free bar modes), slight detune -> shimmer"""
    n = n or N(tau * 6)
    return modes(n, [f, f * 2.756, f * 5.404], [1.0, 0.32 * bright, 0.08 * bright], [tau, tau * 0.5, tau * 0.25],
                 seed, attack=attack, detune=detune)


def tone(f, tau, n=None, seed=0, amps=(1.0, 0.45, 0.2, 0.08), attack=0.0012, detune=0.002):
    """clear pitched ring (harmonic partials) for musical metal / magic"""
    n = n or N(tau * 6)
    ratios = [1.0, 2.0, 3.0, 4.02][:len(amps)]
    taus = [tau, tau * 0.6, tau * 0.35, tau * 0.2][:len(amps)]
    return modes(n, [f * r for r in ratios], list(amps), taus, seed, attack=attack, detune=detune)


def link(f, seed, tau=0.012):
    """one chain link clink"""
    n = N(0.06)
    x = modes(n, [f, f * 1.53, f * 2.41], [1, 0.45, 0.15], [tau, tau * 0.6, tau * 0.35], seed=seed, attack=0.0003)
    return x + 0.2 * bp(white(n, seed + 7), 1500, 4500) * env_exp(n, 0.0012, 0.0002)


def chain_rattle(dur, rate0, rate1, seed, fmin=1300, fmax=2500, decay=None, heavy=0.15):
    """link grains, density rate0 -> rate1 per second; occasional heavier link body"""
    r = rng(seed)
    out = np.zeros(N(dur + 0.08))
    t, k = 0.0, 0
    while t < dur:
        u = t / dur
        rate = rate0 + (rate1 - rate0) * u
        g = r.uniform(0.35, 1.0) * (1.0 if decay is None else np.exp(-t / decay))
        mix_into(out, link(r.uniform(fmin, fmax), seed * 131 + k, r.uniform(0.007, 0.016)), N(t), g)
        if r.random() < heavy:
            fb = r.uniform(650, 1000)
            mix_into(out, modes(N(0.06), [fb, fb * 1.6], [1, 0.4], [0.02, 0.01], seed=seed * 171 + k), N(t), 0.6 * g)
        t += r.exponential(1.0 / rate)
        k += 1
    return out


def tick(f, seed, tau=0.01, body=0.4, grit=0.2):
    """clockwork ratchet tick: small brass modes + wooden body + click"""
    n = N(0.07)
    x = modes(n, [f, f * 1.87, f * 2.9], [1, 0.45, 0.15], [tau, tau * 0.6, tau * 0.3], seed=seed, attack=0.0003)
    x = x + body * thump(f * 0.25, f * 0.15, 0.003, 0.008, n, attack=0.0004)
    return x + grit * bp(white(n, seed + 3), 1200, 4500) * env_exp(n, 0.0008, 0.0002)


def paper(dur, f0, f1, seed, q=1.0):
    """card / paper friction: white noise through a band-pass gliding f0 -> f1"""
    n = N(dur)
    t = T(n)
    return lp(svf(white(n, seed), f0 + (f1 - f0) * np.clip(t / dur, 0, 1), q, "bp"), 4200, 4)


def clash_hit(seed, lo=1500, hi=5500, tau=0.0025, dur=0.05):
    n = N(dur)
    return bp(white(n, seed), lo, hi, 2) * env_exp(n, tau, 0.0002)


def scrape(dur, freqs, seed, q=28.0, rate=2500.0):
    """metal-on-metal slide: stick-slip excitation through blade resonances"""
    n = N(dur)
    r = rng(seed)
    w = hp(white(n, seed), 700, 2)
    imp = lp((r.random(n) < rate / SR).astype(float) * r.uniform(0.5, 1.0, n), 5000, 1)
    exc = nrm(w) + 2.0 * nrm(imp)
    return sum(resonator(exc, f, q) * (0.75 ** k) for k, f in enumerate(freqs))


def horn(f, dur, vel=0.8, seed=0, bright=1.0):
    """soft fantasy horn: 3 detuned saws through an envelope-tracking low-pass"""
    n = N(dur + 0.3)
    t = T(n)
    r = rng(seed)
    vib = 1 + 0.004 * np.clip((t - 0.15) / 0.25, 0, 1) * np.sin(TAU * 5.2 * t)
    x = sum(saw(f * vib * (1 + d), n, r.uniform()) for d in (-0.003, 0.0, 0.0031)) / 3
    e = env_adsr(n, 0.04, 0.25, 0.8, 0.25, dur)
    y = svf(x, (350 + 1500 * bright * e) * (f / 440) ** 0.3, 0.75, "lp") * e
    return y * vel * 0.3


# ============================================================ cards / UI
def card_pick():
    n = N(0.2)
    fl = nrm(paper(0.2, 1400, 3200, 11, q=1.3)) * env_points(n, [(0, 0), (0.006, 1), (0.03, 0.45), (0.09, 0)])
    tk = nrm(modes(n, [2350, 3800], [1, 0.3], [0.007, 0.004], seed=12, attack=0.0004))
    body = nrm(thump(420, 260, 0.004, 0.012, n))
    return lp(0.8 * fl + 0.22 * tk + 0.3 * body, 6000, 2)


def card_place():
    sl = nrm(paper(0.07, 3200, 1600, 21, q=1.4)) * env_points(N(0.07), [(0, 0), (0.02, 0.6), (0.05, 1), (0.07, 0)])
    n = N(0.4)
    slap = nrm(bp(white(n, 22), 500, 2800) * env_exp(n, 0.006, 0.0004))
    th = nrm(thump(230, 120, 0.006, 0.03, n))
    latch = nrm(modes(N(0.15), [1750, 2950, 4200], [1, 0.4, 0.12], [0.028, 0.012, 0.006], seed=23))
    latch2 = nrm(modes(N(0.1), [1620, 2800], [1, 0.3], [0.015, 0.007], seed=24))
    glint = nrm(glass_ping(1318.5, 0.14, seed=25, partials=(1, 2.0, 3.0), amps=(1, 0.12, 0.03), attack=0.004))
    x = place(0.5, [(0, sl, 0.35), (0.045, slap, 0.5), (0.045, th, 0.9), (0.05, latch, 0.3), (0.085, latch2, 0.13),
                    (0.06, glint, 0.1)])
    return room(lp(x, 6000, 2), rt=0.25, wet=0.08, seed=26)


def card_return():
    n = N(0.12)
    sw = nrm(paper(0.12, 1300, 2800, 31, q=1.2)) * env_points(n, [(0, 0), (0.03, 1), (0.08, 0.5), (0.12, 0)])
    tap = nrm(thump(300, 190, 0.004, 0.015, N(0.1)))
    clk = nrm(modes(N(0.08), [1250, 2100], [1, 0.3], [0.012, 0.006], seed=32))
    x = place(0.3, [(0, sw, 0.7), (0.1, tap, 0.45), (0.1, clk, 0.15)])
    return room(lp(x, 5500, 2), rt=0.2, wet=0.06, seed=26)


def draw():
    n = N(0.16)
    t = T(n)
    x = nrm(paper(0.16, 1000, 3200, 41, q=1.2)) * (0.75 + 0.25 * np.sin(TAU * 55 * t))
    x *= env_points(n, [(0, 0), (0.05, 1), (0.1, 0.5), (0.16, 0)])
    snap = nrm(bp(white(N(0.04), 42), 1500, 4000) * env_exp(N(0.04), 0.002, 0.0003))
    return lp(place(0.22, [(0, x, 0.8), (0.11, snap, 0.22)]), 6500, 2)


def ui_hover():
    n = N(0.07)
    x = sine(1480.0, n) * env_exp(n, 0.012, 0.002) + 0.35 * sine(740.0, n) * env_exp(n, 0.016, 0.002)
    x = x + 0.15 * modes(n, [2600, 4100], [1, 0.3], [0.004, 0.002], seed=51)
    return lp(x, 4500, 2)


def ui_click():
    n = N(0.14)
    t = T(n)
    tock = sine(950 + 450 * np.exp(-t / 0.004), n) * env_exp(n, 0.012, 0.0006)
    body = modes(n, [330, 790], [1, 0.4], [0.016, 0.008], seed=61)
    tk = modes(n, [2450, 3900], [1, 0.3], [0.006, 0.003], seed=62)
    rel = np.zeros(n)
    mix_into(rel, modes(N(0.05), [2100, 3300], [1, 0.3], [0.004, 0.002], seed=63), N(0.04), 1.0)
    return lp(0.7 * nrm(tock) + 0.45 * nrm(body) + 0.16 * nrm(tk) + 0.08 * nrm(rel), 5000, 2)


def commit():
    """battle start: clockwork wind-up (4 ticks) -> clunk + war drum + blade drawn 'shiiing'"""
    items = []
    for k, (t0, f) in enumerate(zip((0.0, 0.065, 0.115, 0.155), (1500, 1600, 1720, 1850))):
        items.append((t0, nrm(tick(f, 70 + k, tau=0.012, body=0.5)), 0.3 + 0.05 * k))
    n = N(1.5)
    clunk = nrm(thump(150, 55, 0.02, 0.09, n, attack=0.0015))
    plate = nrm(metal_plate(240, 0.16, n, seed=75))
    drum = nrm(tom(68.0, 1.0, 0.45))
    air = nrm(swoosh(0.45, 1200, 3400, 0.2, 76, q=2.2, f_end=2400, fall_tau=0.06))
    shing = scrape(0.32, [1660, 2490, 3320], 77, q=30) * env_points(N(0.32), [(0, 0), (0.22, 1), (0.32, 0)])
    ring = nrm(blade(1660, 0.45, seed=78, bright=0.7))
    items += [(0.2, clunk, 1.0), (0.2, plate, 0.16), (0.2, drum, 0.75), (0.1, air, 0.18), (0.1, nrm(shing), 0.14),
              (0.32, ring, 0.17)]
    x = place(1.5, items)
    return room(lp(x, 7000, 2), rt=0.6, wet=0.14, seed=27)


# ============================================================ player card effects
def slash(i):
    """sword swing. play at anim start; whoosh peak / edge ring at ~0.17 s (hit frame 4 = 180 ms)"""
    pk = [0.17, 0.165, 0.175][i]
    f_hi = [1800, 2050, 1650][i]
    air = nrm(swoosh(0.5, 500, f_hi, pk, 100 + i, q=1.4, f_end=700, rise_pow=2.2, fall_tau=0.05))
    low = nrm(swoosh(0.5, 180, 520, pk, 110 + i, q=0.9, f_end=200, rise_pow=2.0, fall_tau=0.06))
    edge = nrm(blade([1580, 1720, 1490][i], 0.09, seed=120 + i, bright=0.6))
    m = N(0.06)
    sizzle = nrm(bp(white(m, 130 + i), 2500, 4500) * env_points(m, [(0, 0), (0.015, 1), (0.06, 0)]))
    x = place(0.55, [(0, air, 0.85), (0, low, 0.5), (pk - 0.012, edge, 0.17), (pk - 0.02, sizzle, 0.06)])
    return room(lp(x, 5200, 4), rt=0.3, wet=0.08, seed=28)


def chain_throw():
    """dagger thrown, chain unspools (0-0.12 s), tip bites at 0.12 s, links settle"""
    n = N(0.7)
    air = nrm(swoosh(0.25, 900, 2600, 0.07, 201, q=2.0, f_end=1500, rise_pow=1.5, fall_tau=0.04))
    rattle = nrm(chain_rattle(0.13, 110, 70, 202))
    settle = nrm(chain_rattle(0.25, 45, 10, 203, decay=0.1, heavy=0.25))
    bite = nrm(thump(320, 160, 0.004, 0.02, N(0.15)) + 0.5 * metal_bar(950, 0.05, N(0.15), seed=204)
               + 0.3 * bp(white(N(0.15), 205), 800, 3000) * env_exp(N(0.15), 0.004))
    x = place(0.7, [(0, air, 0.55), (0.01, rattle, 0.45), (0.12, bite, 0.6), (0.13, settle, 0.3)])
    return room(lp(x, 6500, 2), rt=0.3, wet=0.09, seed=29)


def chain_dash():
    """chain reels in and drags the heroine (play at 120 ms, i.e. frame 3); thrust lands at +0.12 s"""
    n = N(0.6)
    reel = nrm(chain_rattle(0.12, 60, 160, 211, fmin=1500, fmax=2600, heavy=0.3))
    air = nrm(swoosh(0.3, 350, 1500, 0.11, 212, q=1.2, f_end=500, rise_pow=1.6, fall_tau=0.04))
    low = nrm(swoosh(0.3, 120, 350, 0.11, 213, q=0.8, f_end=140, fall_tau=0.05))
    taut = nrm(modes(N(0.15), [780, 1240, 2010], [1, 0.6, 0.3], [0.03, 0.02, 0.01], seed=214))
    stab = nrm(bp(white(N(0.05), 215), 1200, 4200) * env_exp(N(0.05), 0.006, 0.0004))
    x = place(0.6, [(0, taut, 0.35), (0, reel, 0.5), (0, air, 0.7), (0, low, 0.5), (0.115, stab, 0.18)])
    return room(lp(x, 6500, 2), rt=0.3, wet=0.08, seed=29)


A_MAJ = [440.0, 554.37, 659.26, 880.0, 987.77, 1108.73, 1318.51]


def arcane():
    """magic blade: rising charge 0-0.3 s, crystal bloom on the hit frame (0.30 s)"""
    n = N(1.8)
    t = T(n)
    riser = svf(colored_noise(n, -1.0, 801), 700 + 2300 * np.clip(t / 0.3, 0, 1) ** 1.5, 4.0, "bp")
    riser = nrm(riser) * env_points(n, [(0, 0), (0.26, 1), (0.31, 0)]) ** 1.5
    charge = np.zeros(n)
    for k, (t0, f) in enumerate([(0.0, 659.26), (0.09, 987.77), (0.18, 1318.51)]):
        mix_into(charge, glass_ping(f, 0.25, seed=810 + k, partials=(1, 2, 3), amps=(1, 0.15, 0.04), attack=0.01),
                 N(t0), 0.5 + 0.2 * k)
    bloom = np.zeros(n)
    for k, f in enumerate([440.0, 659.26, 987.77, 1108.73]):
        mix_into(bloom, glass_ping(f, 0.75, seed=820 + k, partials=(1, 2, 3), amps=(1, 0.2, 0.05), attack=0.003,
                                   detune=0.003), N(0.3), 0.9 ** k)
    bloom *= 1 + 0.15 * np.sin(TAU * 7.0 * t)  # shimmer
    vwoom = np.zeros(n)
    mix_into(vwoom, thump(330, 110, 0.08, 0.25, N(1.2), attack=0.004), N(0.3))
    air = nrm(swoosh(0.6, 600, 2400, 0.29, 830, q=1.5, f_end=800, rise_pow=2.5, fall_tau=0.05))
    edge = nrm(blade(1760, 0.25, seed=831, bright=0.5))
    x = (0.18 * riser + 0.35 * nrm(charge) + 0.7 * nrm(bloom) + 0.6 * nrm(vwoom))
    x = x + place(1.8, [(0, air, 0.45), (0.29, edge, 0.14)])
    return room(lp(x, 7000, 2), rt=1.2, wet=0.22, seed=30, brightness=5500)


def buff():
    """hone / rune: whetstone blade scrape 'schiing' + rune ignites (rising E5-A5-C#6 glass) + warm hum"""
    n = N(1.3)
    t = T(n)
    hone = scrape(0.22, [1900, 2650, 3400], 901, q=26) * env_points(N(0.22), [(0, 0), (0.05, 0.6), (0.17, 1),
                                                                             (0.22, 0)])
    sweep = svf(white(N(0.22), 902), 1800 + 1200 * np.clip(T(N(0.22)) / 0.2, 0, 1), 8.0, "bp")
    sweep = nrm(sweep) * env_points(N(0.22), [(0, 0), (0.15, 1), (0.22, 0)])
    rune = np.zeros(n)
    for k, (t0, f) in enumerate([(0.14, 659.26), (0.21, 880.0), (0.28, 1108.73)]):
        mix_into(rune, glass_ping(f, 0.45, seed=910 + k, partials=(1, 2, 3), amps=(1, 0.15, 0.04), attack=0.005,
                                  detune=0.002), N(t0), 0.85 ** k)
    hum = fm(n, 220.0, 2.0, 0.6) * env_points(n, [(0, 0), (0.12, 0), (0.3, 1), (0.6, 0.6), (1.2, 0)])
    x = place(1.3, [(0, nrm(hone), 0.35), (0, sweep, 0.12)]) + 0.6 * nrm(rune) + 0.18 * hum
    return room(lp(x, 6500, 2), rt=0.9, wet=0.2, seed=31, brightness=5500)


def guard():
    """barrier: shield lock clicks + whump + magic barrier hum (FM, beating) + soft ping"""
    n = N(1.0)
    t = T(n)
    clicks = place(0.2, [(0.0, nrm(tick(1300, 951, tau=0.012, body=0.6)), 0.5),
                         (0.045, nrm(tick(1150, 952, tau=0.012, body=0.6)), 0.4)])
    whump = nrm(thump(130, 60, 0.02, 0.09, n, attack=0.002) + 0.4 * lp(white(n, 953), 600, 2) * env_exp(n, 0.03))
    idx = 1.2 * np.exp(-t / 0.15) + 0.3
    barrier = fm(n, 196.0, 1.5, idx) + 0.8 * fm(n, 197.4, 1.5, idx)
    barrier = nrm(barrier) * env_points(n, [(0, 0), (0.03, 0), (0.06, 1), (0.25, 0.55), (0.9, 0)])
    ping = nrm(glass_ping(987.77, 0.3, seed=954, partials=(1, 2, 3), amps=(1, 0.15, 0.04), attack=0.006))
    plate = nrm(metal_plate(300, 0.1, seed=955))
    x = place(1.0, [(0, clicks, 0.5), (0.03, whump, 0.9), (0, barrier, 0.35), (0.05, ping, 0.18),
                    (0.03, plate, 0.12)])
    return room(lp(x, 6000, 2), rt=0.7, wet=0.16, seed=32)


def heal():
    """potion: cork pop (0) -> two gulps -> healing chime from the drink frame (0.27 s)"""
    n = N(1.8)
    t = T(n)
    m = N(0.06)
    pop = sine(1100 * np.exp(-T(m) / 0.02) + 420, m) * env_exp(m, 0.012, 0.0008)
    pop = nrm(pop + 0.3 * bp(white(m, 961), 800, 3000) * env_exp(m, 0.003))

    def gulp(seed):
        g = N(0.09)
        tt = T(g)
        f = 160 + 260 * np.clip(tt / 0.045, 0, 1)
        y = sine(f, g) * env_points(g, [(0, 0), (0.01, 1), (0.045, 0.6), (0.09, 0)])
        return nrm(y + 0.25 * bp(white(g, seed), 200, 900) * env_exp(g, 0.02))
    chime = np.zeros(n)
    for k, f in enumerate([440.0, 554.37, 659.26, 880.0]):
        mix_into(chime, glass_ping(f, 0.6, seed=970 + k, partials=(1, 2, 3), amps=(1, 0.12, 0.03), attack=0.008),
                 N(0.27 + 0.07 * k), 0.9 ** k)
    pad = sum(sine(f, n) for f in (220.0, 329.63, 440.0)) * env_points(n, [(0, 0), (0.27, 0), (0.6, 1), (1.7, 0)])
    x = place(1.8, [(0, pop, 0.45), (0.1, gulp(962), 0.4), (0.19, gulp(963), 0.35)]) + 0.6 * nrm(chime) + 0.12 * nrm(pad)
    return room(lp(x, 6000, 2), rt=0.8, wet=0.18, seed=33, brightness=5500)


# ============================================================ hits
def hit_enemy(i):
    """blade bites the moss goblin: thump + thwack + slice + rusty gear clank + damp moss body"""
    fs = [1.0, 0.92, 1.08][i]
    n = N(0.7)
    th = nrm(thump(190 * fs, 70 * fs, 0.014, 0.05, n, attack=0.001))
    thwack = nrm(bp(white(n, 200 + i), 280, 1800) * env_exp(n, 0.016, 0.0006))
    slc = nrm(bp(white(n, 210 + i), 1800, 5000) * env_exp(n, 0.005, 0.0003))
    rust = nrm(metal_bar([560, 610, 520][i], 0.07, n, seed=220 + i, amps=(1, 0.4, 0.12, 0.03)))
    moss = nrm(lp(white(n, 230 + i), 900, 2) * env_exp(n, 0.04, 0.004))
    x = 1.0 * th + 0.55 * thwack + 0.2 * slc + 0.17 * rust + 0.3 * moss
    return room(lp(x, 6500, 2), rt=0.3, wet=0.1, seed=34)


def hit_player(i):
    """heroine is cut by the rusty clockwork blade: darker thud + cloth + rusty scrape + loose gear rattle"""
    fs = [1.0, 0.9][i]
    n = N(0.8)
    t = T(n)
    th = nrm(thump(150 * fs, 52 * fs, 0.02, 0.075, n, attack=0.0012))
    cloth = nrm(bp(white(n, 300 + i), 160, 900) * env_exp(n, 0.03, 0.002))
    scr = svf(white(n, 310 + i), 1300 * fs - 600 * fs * np.clip(t / 0.08, 0, 1), 6.0, "bp") * env_exp(n, 0.035, 0.001)
    clank = nrm(metal_plate(330 * fs, 0.08, n, seed=320 + i))
    rattle = nrm(chain_rattle(0.08, 60, 30, 330 + i, fmin=700, fmax=1200, heavy=0.0))
    x = 1.0 * th + 0.6 * cloth + 0.16 * nrm(scr) + 0.14 * clank
    x = sat(x * 1.5, 1.4)
    x = x + place(0.8, [(0.02, rattle, 0.1)])
    return room(lp(x, 5500, 2), rt=0.35, wet=0.1, seed=35)


def enemy_attack():
    """goblin winds its rusty clockwork blade (3 ticks) and swings; whoosh peak at the hit frame 0.28 s"""
    n = N(0.7)
    t = T(n)
    items = [(t0, nrm(tick(f, 400 + k, tau=0.008, body=0.7, grit=0.5)), 0.35)
             for k, (t0, f) in enumerate([(0.0, 1050), (0.055, 980), (0.11, 1120)])]
    air = nrm(swoosh(0.6, 300, 1300, 0.27, 401, q=1.2, f_end=400, rise_pow=2.5, fall_tau=0.06))
    low = nrm(swoosh(0.6, 110, 360, 0.27, 402, q=0.8, f_end=140, rise_pow=2.0, fall_tau=0.07))
    gear = np.zeros(n)
    f_tr = 45 + 40 * np.clip((t - 0.1) / 0.2, 0, 1)
    ph = np.cumsum(f_tr) / SR
    imp = (np.diff(np.floor(ph), prepend=0) > 0).astype(float)
    gear = resonator(imp, 280, 8) + 0.6 * resonator(imp, 690, 10)
    gear = nrm(gear) * env_points(n, [(0, 0), (0.1, 0), (0.15, 1), (0.28, 0.6), (0.33, 0)])
    items += [(0, air, 0.9), (0, low, 0.55), (0, gear, 0.12)]
    x = place(0.7, items)
    return room(lp(x, 6000, 2), rt=0.3, wet=0.08, seed=36)


# ============================================================ parry / clash
def parry():
    """blades meet: crisp clash + two detuned blade rings + body + low thump + short grind"""
    n = N(1.2)
    tr = nrm(clash_hit(501, 1300, 6000, 0.003, 1.2))
    r1 = nrm(blade(1840, 0.32, n, seed=502, bright=0.8))
    r2 = nrm(blade(2290, 0.22, n, seed=503, bright=0.6))
    body = nrm(metal_bar(640, 0.14, n, seed=504))
    th = nrm(thump(170, 65, 0.012, 0.06, n))
    g = N(0.14)
    grind = nrm(scrape(0.14, [2100, 3150, 1250], 505)) * env_points(g, [(0, 0), (0.01, 1), (0.14, 0)])
    x = 0.42 * tr + 0.26 * r1 + 0.17 * r2 + 0.3 * body + 0.9 * th + place(1.2, [(0.005, grind, 0.16)])
    return room(lp(x, 7000, 2), rt=0.55, wet=0.14, seed=37)


# whole-tone ladder A4 B4 C#5 D#5 F5 G5 -> sfx_parry_success completes the octave on A (major chord)
LADDER = [69, 71, 73, 75, 77, 79]


def clash_key(k):
    """k-th key in the clash (1..6): blade clang tuned to LADDER[k-1]; tension grows with k
    (more grind, deeper thump, faster shimmer, added 5th / low octave)"""
    u = (k - 1) / 5.0
    f = float(mtof(LADDER[k - 1]))
    n = N(0.6)
    t = T(n)
    ring = tone(f, 0.26, n, seed=600 + k, amps=(1.0, 0.5, 0.22, 0.08), attack=0.0012, detune=0.002 + 0.004 * u)
    trem = 1 + (0.06 + 0.2 * u) * np.sin(TAU * (14 + 14 * u) * t)  # tension shimmer
    ring = ring * trem
    if k >= 4:
        ring = ring + (0.15 + 0.25 * (u - 0.6)) * tone(f * 1.5, 0.2, n, seed=610 + k, amps=(1.0, 0.3))
    if k == 6:
        ring = ring + 0.35 * tone(f * 0.5, 0.3, n, seed=620, amps=(1.0, 0.4, 0.15))
    sheen = blade(2 * f, 0.07 + 0.02 * u, n, seed=630 + k, bright=0.6)
    tr = clash_hit(640 + k, 1500, 5500, 0.0025, 0.6)
    gd = N(0.05 + 0.07 * u)
    grind = nrm(scrape(0.05 + 0.07 * u, [3 * f, 4.4 * f, 2.2 * f], 650 + k)) * env_points(
        gd, [(0, 0), (0.005, 1), (0.05 + 0.07 * u, 0)])
    th = thump(140 + 60 * u, 60, 0.01, 0.035 + 0.02 * u, n)
    x = (0.55 * nrm(ring) + 0.18 * nrm(sheen) + (0.3 + 0.12 * u) * nrm(tr) + (0.4 + 0.45 * u) * nrm(th)
         + place(0.6, [(0.003, grind, 0.06 + 0.12 * u)]))
    return room(lp(x, 7000, 2), rt=0.35 + 0.15 * u, wet=0.1 + 0.04 * u, seed=38)


def clash_fail():
    """parry breaks: blade slides off (downward screech, soft) + dissonant falling ring + stagger thud"""
    n = N(1.0)
    t = T(n)
    tr = nrm(clash_hit(701, 1200, 5000, 0.003, 1.0))
    fc = 2600 * (700 / 2600) ** np.clip(t / 0.3, 0, 1)
    slide = svf(white(n, 702), fc, 7.0, "bp")
    slide = nrm(slide * (0.6 + 0.4 * rng(703).random(n) ** 2)) * env_points(n, [(0, 0), (0.01, 1), (0.25, 0.6),
                                                                              (0.36, 0)])
    bend = 2 ** (-2.5 * np.clip((t - 0.03) / 0.45, 0, 1) / 12)
    ring = (sine(622.25 * bend, n) + 0.8 * sine(659.26 * bend, n) + 0.3 * sine(2 * 622.25 * bend, n))
    ring = nrm(ring) * env_exp(n, 0.28, 0.002)
    th = nrm(thump(120, 45, 0.02, 0.07, n))
    deflate = lp(saw(98 * np.exp(-t / 0.5) + 55, n), 500, 2) * env_points(n, [(0, 0), (0.05, 1), (0.45, 0)])
    x = 0.35 * tr + 0.25 * slide + 0.3 * ring + place(1.0, [(0.06, th, 0.7)]) + 0.08 * nrm(deflate)
    return room(lp(x, 6000, 2), rt=0.5, wet=0.12, seed=39)


def parry_success():
    """the clash bursts: short suck-in, big clang at +0.05 s, A major bloom (= next rung of the ladder) + sub"""
    n = N(2.2)
    t = T(n)
    pre = nrm(swoosh(0.07, 3000, 900, 0.06, 801, q=1.5, f_end=900, rise_pow=1.0, fall_tau=0.005))
    d = 0.05
    tr = nrm(clash_hit(802, 1200, 6500, 0.004, 0.08))
    clang = nrm(add(tone(880.0, 0.5, seed=803, amps=(1.0, 0.5, 0.25, 0.1), detune=0.003),
                    0.5 * blade(1760.0, 0.3, seed=804, bright=0.6)))
    boom = nrm(thump(160, 42, 0.025, 0.14, N(1.2), attack=0.002) + 0.6 * sine(55.0, N(1.2)) * env_exp(N(1.2), 0.3, 0.004))
    boom = sat(boom * 1.4, 1.6)
    wave = nrm(swoosh(0.5, 300, 2800, 0.04, 805, q=1.3, f_end=600, rise_pow=1.0, fall_tau=0.08))
    bloom = np.zeros(n)
    for k, f in enumerate([440.0, 554.37, 659.26, 880.0, 1318.51]):
        mix_into(bloom, glass_ping(f, 0.8, seed=810 + k, partials=(1, 2, 3), amps=(1, 0.18, 0.05), attack=0.004,
                                   detune=0.002), N(d + 0.015 * k), 0.85 ** k)
    sparkle = np.zeros(n)
    for k, (t0, f) in enumerate([(0.12, 1108.73), (0.17, 1318.51), (0.22, 1661.22), (0.28, 1760.0)]):
        mix_into(sparkle, glass_ping(f, 0.3, seed=820 + k, partials=(1, 2.0), amps=(1, 0.1), attack=0.004), N(t0),
                 0.8 ** k)
    x = place(2.2, [(0, pre, 0.2), (d, tr, 0.5), (d, clang, 0.42), (d, boom, 1.0), (d, wave, 0.3)])
    x = x + 0.5 * nrm(bloom) + 0.14 * nrm(sparkle)
    return room(lp(x, 7000, 2), rt=1.1, wet=0.2, seed=40, brightness=5500)


def counter():
    """counter-slash: big swing, impact on the hit frame (0.15 s), air release"""
    pk = 0.15
    n = N(1.1)
    air = nrm(swoosh(0.7, 350, 2600, pk, 901, q=1.3, f_end=600, rise_pow=2.0, fall_tau=0.07))
    low = nrm(swoosh(0.7, 120, 450, pk, 902, q=0.8, f_end=150, rise_pow=2.0, fall_tau=0.09))
    m = N(0.9)
    th = nrm(sat(thump(160, 48, 0.025, 0.11, m, attack=0.0015) + 0.7 * sine(50.0, m) * env_exp(m, 0.2, 0.004), 1.5))
    slc = nrm(bp(white(m, 903), 1600, 5000) * env_exp(m, 0.007, 0.0004))
    thwack = nrm(bp(white(m, 904), 250, 1800) * env_exp(m, 0.02, 0.0006))
    edge = nrm(blade(1650, 0.22, m, seed=905, bright=0.6))
    rust = nrm(metal_plate(420, 0.12, m, seed=906))
    x = place(1.1, [(0, air, 0.8), (0, low, 0.6), (pk, th, 1.0), (pk, slc, 0.24), (pk, thwack, 0.5),
                    (pk - 0.005, edge, 0.16), (pk, rust, 0.14)])
    return room(lp(x, 7000, 2), rt=0.6, wet=0.14, seed=41)


# ============================================================ jingles (A minor world -> A major victory)
def victory():
    """~2.8 s: harp run + timpani roll -> horn call E5 E5 A5 over A major, bells, clockwork 'lock' click"""
    n = N(3.2)
    items = []
    for k, m in enumerate([57, 61, 64, 69, 73, 76]):  # A3 C#4 E4 A4 C#5 E5
        items.append((0.045 * k, guitar(float(mtof(m)), 1.6, 0.75, seed=1000 + k, bright=0.55, t60=2.5), 0.9))
    for k in range(8):
        items.append((0.055 * k, tom(55.0, 1.0, 0.25), 0.25 + 0.06 * k))
    items.append((0.46, tom(55.0, 1.0, 0.6), 1.0))
    for t0, d, m in [(0.23, 0.1, 76), (0.345, 0.1, 76), (0.46, 1.5, 81)]:
        items.append((t0, horn(float(mtof(m)), d, 0.8, seed=int(t0 * 100), bright=1.1), 1.0))
    for m in (64, 69, 73):  # horn chord under the A5
        items.append((0.46, horn(float(mtof(m)), 1.4, 0.55, seed=m), 0.8))
    for k, m in enumerate([81, 85, 88]):
        items.append((0.46 + 0.04 * k, mbell(float(mtof(m)), 1.8, 0.6, 2.0, 0.9, 1.4), 0.6))
    items.append((0.46, tri_bass(110.0, 1.6, 0.9, sub=0.8), 0.9))
    items.append((2.05, nrm(tick(1700, 1050, tau=0.015, body=0.5)), 0.12))
    items.append((2.11, nrm(tick(1350, 1051, tau=0.02, body=0.6)), 0.1))
    x = place(3.2, items)
    return room(lp(x, 6500, 2), rt=1.4, wet=0.22, seed=42, brightness=5500)


def defeat():
    """~3.4 s: low bell toll, ocarina falls E5 D5 C5 B4 -> A4, harp A minor arpeggio down,
    and a clockwork running out of spring (ticks slow down and drop)"""
    n = N(4.0)
    items = [(0.0, mbell(110.0, 3.0, 0.9, 3.5, 1.0, 2.0), 0.7), (0.0, mbell(164.81, 2.5, 0.5, 3.5, 0.8, 1.6), 0.35)]
    for t0, d, m in [(0.15, 0.42, 76), (0.6, 0.42, 74), (1.05, 0.45, 72), (1.52, 0.4, 71), (1.95, 1.3, 69)]:
        items.append((t0, ocarina(float(mtof(m)), d, 0.8, seed=int(t0 * 100)), 1.0))
    for k, m in enumerate([64, 60, 57, 52]):
        items.append((1.95 + 0.09 * k, guitar(float(mtof(m)), 1.6, 0.65, seed=1100 + k, bright=0.3, t60=2.0), 0.8))
    pad = sum(sine(float(mtof(m)), n) for m in (45, 52, 57)) * env_points(n, [(0, 0), (0.4, 1), (2.8, 0.8), (3.9, 0)])
    items.append((0.0, pad, 0.08))
    t0, gap, f = 0.35, 0.11, 1500.0
    k = 0
    while t0 < 2.6:
        items.append((t0, nrm(tick(f, 1200 + k, tau=0.012, body=0.5)), 0.12 * (1 - 0.6 * t0 / 2.6)))
        t0 += gap
        gap *= 1.17
        f *= 0.965
        k += 1
    x = place(4.0, items)
    return room(lp(x, 5500, 2), rt=1.6, wet=0.24, seed=43, brightness=5000)


# ============================================================ registry (priority order)
# name: (render fn, target momentary-max LUFS (dual mono), description)
SFX = {}
SFX["sfx_card_pick"] = (card_pick, -27.0, "카드 집기: 종이 들림(밴드패스 스윕) + 아주 작은 톡")
SFX["sfx_card_place"] = (card_place, -23.0, "카드 꽂기: 종이 미끄러짐 → 탁 + 태엽 걸쇠 '찰칵' + 희미한 글린트(E6)")
SFX["sfx_card_return"] = (card_return, -26.0, "카드 되돌리기: 위로 빠지는 종이 스윽 + 낮은 톡")
SFX["sfx_draw"] = (draw, -26.0, "카드 뽑기: 빠른 종이 플릭(펄럭) + 끝 스냅. 여러 장이면 60~80ms 간격, pitch ±5%")
SFX["sfx_ui_hover"] = (ui_hover, -33.0, "UI 호버: 아주 작은 블립 + 톱니 틱")
SFX["sfx_ui_click"] = (ui_click, -26.0, "UI 클릭: 부드러운 톡 + 작은 기계 틱(누름·뗌)")
SFX["sfx_commit"] = (commit, -17.0, "전투 개시: 태엽 감기 4틱 → 쿵(전고) + 검 뽑는 '스링'")
for i in range(3):
    SFX[f"sfx_slash_{i + 1:02d}"] = (lambda i=i: slash(i), -21.0,
                                     "베기: 칼바람(밴드패스 스윕) + 칼날 울림. 애니 시작에 재생 → 최고점 0.17초(타격 프레임)")
SFX["sfx_chain_throw"] = (chain_throw, -21.0, "사슬 던지기: 단검 바람 + 풀려나가는 사슬 링크(0~0.12초) + 꽂힘 '턱' + 링크 잦아듦")
SFX["sfx_chain_dash"] = (chain_dash, -20.0, "사슬 대시: 감기는 사슬(가속) + 몸이 끌려가는 바람, 0.12초에 찌르기. 120ms(3프레임)에 재생")
SFX["sfx_arcane"] = (arcane, -18.0, "마력 베기: 0.3초 상승 차지(E5·B5·E6) → 타격 프레임에 맑은 결정 공진(A add9) + 낮은 '부웅'")
SFX["sfx_buff"] = (buff, -21.0, "강화(날 세우기·룬): 숫돌 '스칭' + 룬 점화 상승 3음(E5·A5·C#6) + 따뜻한 FM 웅")
SFX["sfx_guard"] = (guard, -20.0, "막기: 방패 잠금 2틱 + 쿵 + 마법 방벽 웅(FM 맥놀이) + 작은 핑")
SFX["sfx_heal"] = (heal, -21.0, "응급약: 코르크 '퐁' → 꿀꺽 2번 → 0.27초부터 회복 차임(A장조 상승) + 따뜻한 패드")
for i in range(3):
    SFX[f"sfx_hit_enemy_{i + 1:02d}"] = (lambda i=i: hit_enemy(i), -20.0,
                                         "적 타격: 둔탁한 쿵 + 퍽 + 베임 + 녹슨 부품 땡 + 이끼 낀 몸통")
for i in range(2):
    SFX[f"sfx_hit_player_{i + 1:02d}"] = (lambda i=i: hit_player(i), -19.0,
                                          "주인공 피격: 더 어둡고 무거운 쿵 + 옷감 + 녹슨 칼날 긁힘 + 부품 달그락")
SFX["sfx_enemy_attack"] = (enemy_attack, -21.0, "고블린 공격: 녹슨 태엽 칼 감기 3틱 + 무거운 칼바람, 최고점 0.27초(타격 프레임 280ms)")
SFX["sfx_parry"] = (parry, -16.0, "패링: 칼날 맞부딪힘 '캉' + 두 칼날 울림(맥놀이) + 몸통 + 낮은 쿵 + 짧은 갈림")
for k in range(1, 7):
    SFX[f"sfx_clash_key_{k}"] = (lambda k=k: clash_key(k), -21.0 + 0.6 * (k - 1),
                                 f"경합 {k}번째 키: 칼 맞댐 '캉' + {['A4', 'B4', 'C#5', 'D#5', 'F5', 'G5'][k - 1]} 음 울림. "
                                 "번호↑ = 음높이(온음씩)·떨림·갈림·저음·크기↑")
SFX["sfx_clash_fail"] = (clash_fail, -19.0, "경합 실패: 칼이 미끄러지는 하강 마찰음 + 불협 하강 울림(D#5+E5) + 휘청 쿵")
SFX["sfx_parry_success"] = (parry_success, -15.0, "경합 성공: 숨 들이켬 → 0.05초에 큰 '캉!' + A장조 결정 개화(사다리의 다음 칸 A5) + 서브 붐")
SFX["sfx_counter"] = (counter, -15.0, "반격: 큰 칼바람 + 0.15초(타격 프레임) 묵직한 베기 타격 + 녹슨 땡")
SFX["sfx_victory"] = (victory, -16.0, "승리 징글: 하프 상승 + 팀파니 롤 → 호른 E5·E5·A5(A장조) + 벨 + 태엽 '찰칵'")
SFX["sfx_defeat"] = (defeat, -18.0, "패배 징글: 낮은 종 + 오카리나 하강 E5→A4(A단조) + 하프 + 태엽이 풀려 느려지는 틱")



# ============================================================ chapter 1 field (2026-11-24)
def talk_blip():
    """dialogue letter blip: a tiny soft 'pip' (25 % pulse + sine, 45 ms). Code: one per 2-3 letters,
    pitch +-6 % random, and a different base pitch per speaker if wanted"""
    n = N(0.06)
    t = T(n)
    f = 660.0 * (1 + 0.04 * np.exp(-t / 0.01))
    x = 0.55 * pulse(f, n, 0.25) + 0.45 * sine(f, n)
    return lp(x, 3200, 2) * env_points(n, [(0, 0), (0.003, 1), (0.03, 0.5), (0.045, 0), (0.06, 0)])


SFX["sfx_talk_blip"] = (talk_blip, -30.0, "대사 글자음: 아주 짧은 부드러운 '삑'(45 ms). 2~3글자마다 1번, pitch ±6% 랜덤")


def chapter_end():
    """chapter end card (2026-11-26): ~3.8 s. Harp rises through D major add9, bells and a warm pad settle,
    then the clock motif ticks twice ("tomorrow, back to work")."""
    n = N(4.3)
    items = []
    for k, m in enumerate([50, 57, 62, 64, 66, 69, 74, 76]):  # D3 A3 D4 E4 F#4 A4 D5 E5
        items.append((0.06 * k, guitar(float(mtof(m)), 2.6, 0.6, seed=1300 + k, bright=0.45, t60=3.0), 0.8))
    for k, m in enumerate([74, 78, 81, 86]):  # D5 F#5 A5 D6
        items.append((0.5 + 0.05 * k, mbell(float(mtof(m)), 2.5, 0.55, 3.5, 0.9, 1.8), 0.5))
    pad = sum(sine(float(mtof(m)), n) for m in (50, 57, 62, 66)) * env_points(n, [(0, 0), (0.5, 1), (2.8, 0.7), (4.2, 0)])
    items += [(0.0, pad, 0.1), (0.5, tri_bass(73.42, 2.8, 0.7, sub=0.8), 0.6),
              (3.0, nrm(tick(1700, 1400, tau=0.015, body=0.5)), 0.12), (3.35, nrm(tick(1400, 1401, tau=0.02, body=0.6)), 0.1)]
    x = place(4.3, items)
    return room(lp(x, 6500, 2), rt=1.6, wet=0.24, seed=44, brightness=5500)


SFX["sfx_chapter_end"] = (chapter_end, -18.0, "장 끝 카드: 하프가 D장조로 올라가고 벨·패드가 가라앉은 뒤 시계 '똑, 딱' 두 번(내일도 출근)")

MAXDUR = {"sfx_victory": 3.0, "sfx_defeat": 3.6, "sfx_chapter_end": 4.0}


def main(filt=None):
    OUT.mkdir(parents=True, exist_ok=True)
    meta = {}
    for name, (fn, target, desc) in SFX.items():
        if filt and filt not in name:
            continue
        x = finish(fn(), target, max_dur=MAXDUR.get(name))
        write_wav(OUT / f"{name}.wav", x, seed=zlib.crc32(name.encode()) & 0xFFFF)
        meta[name] = {"target_lufs_m": target, "desc": desc, "dur": round(len(x) / SR, 3),
                      "order": list(SFX).index(name)}
        print(f"{name:24s} {len(x) / SR:6.3f}s")
    mp = Path(__file__).parent / "build" / "sfx_meta.json"
    mp.parent.mkdir(exist_ok=True)
    old = json.loads(mp.read_text(encoding="utf-8")) if (mp.exists() and filt) else {}
    old.update(meta)
    mp.write_text(json.dumps(old, ensure_ascii=False, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else None)
