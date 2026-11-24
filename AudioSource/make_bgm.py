"""Compose + render bgm_forest_battle -> build/masters/bgm_forest_battle.wav (then encode_ogg.py -> Assets/Audio/BGM).

126 BPM (1 beat = 21000 samples exactly), A minor (Dorian colour in the bridge), 40 bars = 76.19 s seamless loop.
Fantasy band (flute, fiddle, horns, lute/harp, string section, taiko + frame drum) with a little fusionpunk:
clockwork ticks instead of hi-hats, an anvil ping, ratchet runs into the sections.

Form  I(0-3) intro groove | A(4-11) flute theme | B(12-19) fiddle + horns, full | C(20-27) bridge: bells, harp,
      clockwork, half time | A2(28-35) theme flute+fiddle octaves + horn counter-line | T(36-39) turnaround F G E E
      -> loops to I (Am).
Seamless: tails past the loop end are folded onto the start (wrap); the master chain runs on [loop, loop]
and the 2nd copy is kept (nb.music.finalize_loop).
"""
import sys
from pathlib import Path

import numpy as np

from nb.dsp import SR, N, rng, mtof, lp, hp, chorus, make_ir, colored_noise, loop_lfo_freq, pan, write_wav, mix_into
from nb.music import Arr, guitar, ocarina, tri_bass, mallet, fm_bell, snare, shaker, riser, finalize_loop, pad_voice
from nb.fantasy import fiddle, horn, str_stac, taiko, frame_drum, clock, anvil, cym_swell

OUT = Path(__file__).resolve().parent / "build" / "masters"

HALL = make_ir(rt60=2.2, predelay=0.025, stereo=True, seed=3, brightness=5200, hf_ratio=0.4)
ROOM = make_ir(rt60=0.8, predelay=0.008, stereo=True, seed=4, brightness=5500)

# ------------------------------------------------------------------ harmony
LUTE = {  # 6-note voicings, low -> high
    "Am": [45, 52, 57, 60, 64, 69], "F": [41, 48, 53, 57, 60, 65], "C": [48, 52, 55, 60, 64, 67],
    "G": [43, 50, 55, 59, 62, 67], "E": [40, 47, 52, 56, 59, 64], "Dm": [50, 57, 62, 65, 69, 74],
    "Am7": [45, 52, 55, 60, 64, 67], "D": [50, 57, 62, 66, 69, 74], "Fmaj7": [41, 48, 52, 57, 60, 64],
}
PAD = {
    "Am": [57, 60, 64, 69], "F": [57, 60, 65, 69], "C": [55, 60, 64, 67], "G": [55, 59, 62, 67],
    "E": [56, 59, 64, 68], "Dm": [57, 62, 65, 69], "Am7": [55, 60, 64, 69], "D": [57, 62, 66, 69],
    "Fmaj7": [53, 57, 60, 64],
}
ROOT = {"Am": 45, "F": 41, "C": 36, "G": 43, "E": 40, "Dm": 38, "Am7": 45, "D": 38, "Fmaj7": 41}
HORN_B = {"Dm": [57, 62, 65], "Am": [57, 60, 64], "F": [57, 60, 65], "C": [55, 60, 64], "E": [56, 59, 64],
          "G": [55, 59, 62]}

SECTIONS = [("I", ["Am", "Am", "F", "G"]),
            ("A", ["Am", "F", "C", "G", "Am", "F", "G", "E"]),
            ("B", ["Dm", "Am", "F", "C", "Dm", "Am", "F", "E"]),
            ("C", ["Am7", "D", "Fmaj7", "G", "Am7", "D", "Fmaj7", "E"]),
            ("A2", ["Am", "F", "C", "G", "Am", "F", "G", "E"]),
            ("T", ["F", "G", "E", "E"])]

# ------------------------------------------------------------------ melodies: per bar list of (beat, dur, midi)
MEL_A = [
    [(0, 1.5, 76), (1.5, 0.5, 74), (2, 0.5, 72), (2.5, 0.5, 74), (3, 1, 76)],
    [(0, 1, 77), (1, 0.5, 76), (1.5, 0.5, 74), (2, 2, 72)],
    [(0, 1.5, 79), (1.5, 0.5, 77), (2, 0.5, 76), (2.5, 0.5, 74), (3, 1, 72)],
    [(0, 1.5, 74), (1.5, 0.5, 71), (2, 2, 67)],
    [(0, 1, 69), (1, 0.5, 72), (1.5, 0.5, 76), (2, 1.5, 81), (3.5, 0.5, 79)],
    [(0, 1, 77), (1, 0.5, 76), (1.5, 0.5, 77), (2, 1, 79), (3, 1, 81)],
    [(0, 1.5, 79), (1.5, 0.5, 77), (2, 1, 74), (3, 1, 71)],
    [(0, 1.5, 76), (1.5, 0.5, 74), (2, 1, 71), (3, 1, 68)],
]
MEL_B = [
    [(0, 0.75, 81), (0.75, 0.25, 79), (1, 0.5, 77), (1.5, 0.5, 74), (2, 1.5, 77), (3.5, 0.5, 76)],
    [(0, 1.5, 76), (1.5, 0.5, 72), (2, 0.5, 74), (2.5, 0.5, 76), (3, 1, 81)],
    [(0, 0.75, 84), (0.75, 0.25, 83), (1, 0.5, 81), (1.5, 0.5, 77), (2, 1.5, 81), (3.5, 0.5, 79)],
    [(0, 1.5, 79), (1.5, 0.5, 76), (2, 1, 72), (3, 0.5, 74), (3.5, 0.5, 76)],
    [(0, 0.75, 77), (0.75, 0.25, 76), (1, 0.5, 74), (1.5, 0.5, 77), (2, 1, 81), (3, 1, 86)],
    [(0, 1.5, 84), (1.5, 0.5, 83), (2, 1, 81), (3, 1, 76)],
    [(0, 1, 77), (1, 0.5, 81), (1.5, 0.5, 84), (2, 1.5, 81), (3.5, 0.5, 79)],
    [(0, 2, 80), (2, 1.5, 83)],
]
MEL_C = [  # bridge bells (A Dorian)
    [(0, 1, 76), (1, 1, 79), (2, 2, 81)],
    [(0, 1.5, 78), (1.5, 0.5, 76), (2, 2, 74)],
    [(0, 1, 72), (1, 1, 76), (2, 1, 79), (3, 1, 81)],
    [(0, 3, 79), (3, 1, 74)],
    [(0, 1, 76), (1, 1, 79), (2, 1.5, 83), (3.5, 0.5, 81)],
    [(0, 2, 78), (2, 1, 81), (3, 1, 78)],
    [(0, 2, 77), (2, 2, 76)],
    [(0, 2, 74), (2, 2, 80)],
]
MEL_A2 = MEL_A[:6] + [
    [(0, 1, 79), (1, 0.5, 81), (1.5, 0.5, 79), (2, 1, 77), (3, 1, 74)],
    [(0, 2, 76), (2, 1, 80), (3, 1, 83)],
]
MEL_T = [[(0, 2, 81), (2, 2, 77)], [(0, 2, 79), (2, 2, 74)], [(0, 4, 76)], [(0, 2, 80), (2, 2, 83)]]
HORN_A2 = [[(0, 4, 64)], [(0, 4, 65)], [(0, 2, 64), (2, 2, 67)], [(0, 4, 62)], [(0, 4, 64)], [(0, 4, 69)],
           [(0, 2, 67), (2, 2, 71)], [(0, 4, 68)]]


def place_melody(A, bus, bars, start_bar, inst, send, gain=1.0, p=0.0, legato_glide=False, octave=0, **kw):
    prev = None
    for bi, notes in enumerate(bars):
        for (b, d, m) in notes:
            if m is None:
                prev = None
                continue
            m = m + octave
            f = float(mtof(m))
            extra = dict(kw)
            if legato_glide and prev is not None and abs(prev - m) <= 4:
                extra["glide_from"] = float(mtof(prev))
            vel = 0.74 + 0.1 * (b == 0) + 0.04 * A.r.normal()
            A.add(bus, inst(f, A.sec(d) * 0.97, vel, **extra), A.pos(start_bar + bi, b), gain, p, jitter_ms=4,
                  send=send)
            prev = m


def bgm_forest_battle():
    A = Arr(126, 40, seed=11)
    r = rng(12)
    prog, sect = [], []
    for name, chords in SECTIONS:
        prog += chords
        sect += [name] * len(chords)
    first = {name: sum(len(c) for _, c in SECTIONS[:i]) for i, (name, _) in enumerate(SECTIONS)}
    hall, room = {"hall": 0.22}, {"room": 0.18}
    lute_pat = [0, 2, 3, 4, 5, 4, 3, 2]
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        last_of_sec = bar + 1 == len(prog) or sect[bar + 1] != sc
        # ---------------- lute ostinato (8ths)
        if sc in ("I", "A", "A2", "T"):
            lv = {"I": 0.7, "A": 0.62, "A2": 0.6, "T": 0.66}[sc]
            v = LUTE[ch]
            for k in range(8):
                vel = lv * (1.0 if k in (0, 3, 6) else 0.72) * (1 + 0.06 * r.normal())
                m = v[lute_pat[k]]
                A.add("lute", guitar(float(mtof(m)), A.sec(0.9), vel, seed=bar * 16 + k, t60=1.2, bright=0.45),
                      b0 + 0.5 * k, 1.0, -0.3 + 0.08 * (lute_pat[k] - 2.5), jitter_ms=4, send=hall)
        # ---------------- bridge harp (8ths up/down, softer, longer ring)
        if sc == "C":
            v = LUTE[ch]
            for k, idx in enumerate([0, 1, 2, 3, 4, 5, 4, 2]):
                A.add("harp", guitar(float(mtof(v[idx] + 12 * (idx < 2))), A.sec(1.6), 0.55 * (1 + 0.05 * r.normal()),
                                     seed=500 + bar * 16 + k, t60=2.4, bright=0.5),
                      b0 + 0.5 * k, 1.0, -0.4 + 0.12 * idx, jitter_ms=5, send={"hall": 0.35})
        # ---------------- string pad
        lvl = {"I": 0.06, "A": 0.07, "B": 0.09, "C": 0.11, "A2": 0.08, "T": 0.1}[sc]
        A.add("pad", pad_voice([float(mtof(m)) for m in PAD[ch]], A.sec(4.0), cutoff=1500, attack=0.35, release=1.0,
                               seed=bar, level=lvl), b0, 1.0, send={"hall": 0.35})
        # ---------------- staccato strings: gallop 3+3+2 on root+octave/fifth
        if sc in ("B", "A2", "T") or (sc == "I" and bar >= 2):
            root = ROOT[ch] + 12 if ROOT[ch] < 43 else ROOT[ch]
            for k in range(8):
                acc = 1.0 if k in (0, 3, 6) else 0.6
                for iv, pp in ((0, -0.3), (7, 0.3)):
                    A.add("strings", str_stac(float(mtof(root + iv)), A.sec(0.42), 0.75 * acc, seed=bar * 64 + k * 2 + iv),
                          b0 + 0.5 * k, 1.0, pp, jitter_ms=3, send={"hall": 0.15})
        # ---------------- bass (3+3+2)
        root = ROOT[ch]
        if sc == "C":
            bpat = [(0, 1.9, 0), (2, 1.4, 7 if ch != "E" else 0), (3.5, 0.4, 12)]
        elif sc == "I" and bar < 2:
            bpat = [(0, 1.4, 0), (1.5, 1.4, 0), (3, 0.9, 0)]
        else:
            bpat = [(0, 1.4, 0), (1.5, 1.4, 0), (3, 0.45, 0), (3.5, 0.45, 12)]
        for (bb, dd, iv) in bpat:
            A.add("bass", tri_bass(float(mtof(root + iv)), A.sec(dd), 0.8 + 0.1 * (bb == 0), sub=0.6, pluck=0.3),
                  b0 + bb, 1.0, 0.0, jitter_ms=2)
        # ---------------- drums
        full = sc in ("B", "A2")
        if sc == "C":
            A.add("drums", taiko(0.55, 82.41, 0.4, seed=bar), b0, 1.0, 0, send=room)
            A.add("drums", frame_drum(0.55, seed=bar), b0 + 2, 1.0, 0.1, send={"room": 0.3})
            for k in range(8):
                A.add("drums", shaker(0.4 if k % 2 else 0.25, seed=bar * 8 + k), b0 + 0.5 * k, 1.0, 0.35, jitter_ms=4)
        else:
            tk = [(0, 0.95), (1.5, 0.75), (3, 0.8)] if sc != "I" or bar >= 2 else [(0, 0.8), (1.5, 0.55)]
            if full:
                tk += [(0.75, 0.35), (3.5, 0.5)]
            for bb, v in tk:
                A.add("drums", taiko(v, 82.41 if bb in (0, 3) else 110.0, 0.32, seed=bar * 8 + int(bb * 4)), b0 + bb, 1.0,
                      0.0 if bb in (0, 3) else -0.15, jitter_ms=2, send=room)
            if sc != "I":
                for sb in (1, 3):
                    A.add("drums", frame_drum(0.7 if full else 0.55, seed=bar * 4 + sb), b0 + sb, 1.0, 0.1,
                          jitter_ms=3, send=room)
                if full:
                    A.add("drums", frame_drum(0.25, seed=900 + bar, decay=0.04), b0 + 2.75, 1.0, 0.15, jitter_ms=3)
            if full or sc == "T":
                for k in range(16):
                    A.add("drums", shaker(0.35 if k % 2 else 0.2, seed=bar * 16 + k), b0 + 0.25 * k, 1.0, 0.4,
                          jitter_ms=3)
        # fills / rolls at section ends
        if last_of_sec and sc in ("I", "A", "B", "A2", "T"):
            roll = [3.0, 3.25, 3.5, 3.75] if sc != "T" else [2.0, 2.25, 2.5, 2.75, 3.0, 3.25, 3.5, 3.625, 3.75, 3.875]
            for j, bb in enumerate(roll):
                A.add("drums", taiko(0.45 + 0.45 * j / len(roll), 110.0 if j % 2 == 0 else 82.41, 0.25, seed=700 + bar * 16 + j), b0 + bb,
                      1.0, 0.2 * (-1) ** j, send=room)
        # ---------------- clockwork ticks (hi-hat role)
        if sc in ("A", "B", "A2", "T", "I"):
            dens = 16 if sc in ("B", "A2") else 8
            step = 4.0 / dens
            for k in range(dens):
                beat = k * step
                off = (beat % 1.0) == 0.5
                v = (0.55 if off else 0.35) if dens == 8 else (0.5 if (k % 4) == 2 else 0.28)
                A.add("clock", clock(2500 if off else 2150, v * (1 + 0.1 * r.normal()), seed=bar * 32 + k), b0 + beat,
                      1.0, 0.45 if off else 0.2, jitter_ms=2, send={"room": 0.15})
        else:  # bridge: tick-tock escapement on quarters + ratchet run at the end of every 4 bars
            for q in range(4):
                A.add("clock", clock(2000 if q % 2 == 0 else 1600, 0.6, seed=bar * 8 + q, tau=0.012), b0 + q, 1.0,
                      0.5 if q % 2 == 0 else -0.5, send={"hall": 0.3})
            if bar % 4 == 3:
                for j in range(8):
                    A.add("clock", clock(1800 + 90 * j, 0.35 + 0.05 * j, seed=990 + bar * 8 + j), b0 + 2 + 0.25 * j,
                          1.0, -0.3 + 0.08 * j, send={"hall": 0.3})
        # anvil ping (forge accent)
        if full and bar % 2 == 1:
            A.add("anvil", anvil(880.0 if ch != "E" else 830.6, 0.6, seed=bar), b0 + 3.5, 1.0, -0.4,
                  send={"hall": 0.25})
        # ---------------- horns
        if sc == "B":
            for k, m in enumerate(HORN_B[ch]):
                A.add("horn", horn(float(mtof(m)), A.sec(3.8), 0.7, seed=bar * 4 + k), b0, 1.0, -0.15 + 0.15 * k,
                      send={"hall": 0.35})
        if sc == "T":
            for k, m in enumerate(HORN_B[ch]):
                A.add("horn", horn(float(mtof(m)), A.sec(3.8), 0.6 + 0.08 * (bar - first["T"]), seed=bar * 4 + k,
                                   bright=1.2), b0, 1.0, -0.15 + 0.15 * k, send={"hall": 0.35})
    # ---------------- leads
    lead_send = {"hall": 0.3, "echo": 0.15}
    place_melody(A, "flute", MEL_A, first["A"], ocarina, lead_send, 1.0, 0.05)
    place_melody(A, "fiddle", MEL_B, first["B"], fiddle, {"hall": 0.3}, 1.0, 0.15, legato_glide=True)
    place_melody(A, "bells", MEL_C, first["C"], lambda f, d, v: mallet(f, d, v, 0.8), {"hall": 0.4, "echo": 0.3},
                 1.0, 0.25)
    place_melody(A, "bells", MEL_C, first["C"], lambda f, d, v: fm_bell(f * 2, d, v * 0.25, 3.5, 1.0, 1.0),
                 {"hall": 0.5}, 1.0, -0.25)
    place_melody(A, "flute", MEL_A2, first["A2"], ocarina, lead_send, 1.0, 0.05)
    place_melody(A, "fiddle", MEL_A2, first["A2"], fiddle, {"hall": 0.3}, 0.75, 0.2, legato_glide=True, octave=-12)
    place_melody(A, "horn", HORN_A2, first["A2"], horn, {"hall": 0.35}, 0.9, -0.25)
    place_melody(A, "flute", MEL_T, first["T"], ocarina, lead_send, 1.0, 0.05)
    place_melody(A, "fiddle", MEL_T, first["T"], fiddle, {"hall": 0.3}, 0.7, 0.2, legato_glide=True, octave=-12)
    # ---------------- transitions: cymbal swells + risers into B, A2 and the loop restart
    for target in (first["B"], first["A2"], 40):
        A.add("fx", cym_swell(A.sec(4.0), seed=target), A.pos(target - 1), 1.0, swing=False, send={"hall": 0.3})
    A.add("fx", np.stack([riser(A.sec(8.0), 250, 2600, seed=7)] * 2) * 0.7, A.pos(38), 1.0, swing=False,
          send={"hall": 0.3})
    # ---------------- texture: soft forest air under everything (circular noise -> loops perfectly)
    air = lp(hp(colored_noise(A.L, -3.0, 77), 250, 1), 4000, 2) * 0.003
    A.add("air", np.stack([air, np.roll(air, 12345)]), 0, swing=False)
    levels = {"flute": -21, "fiddle": -21.5, "bells": -24, "lute": -23.5, "harp": -25.5, "pad": -27.5,
              "strings": -24.5, "bass": -23, "drums": -22, "clock": -30, "anvil": -31, "horn": -24.5, "fx": -32,
              "air": -50}
    return render_loop(A, "bgm_forest_battle", levels, target=-18.0)


def echo_fx(A, beats=0.75, repeats=4, fb=0.5):
    def fn(e):
        d = N(A.sec(beats))
        out = np.zeros((2, e.shape[-1] + d * repeats))
        mono = e.mean(axis=0)
        for k in range(1, repeats + 1):
            mix_into(out, pan(lp(mono, 2600 - 250 * k, 1), -0.5 if k % 2 else 0.5), d * k, fb ** (k - 1))
        return out
    return fn


BUS_FX = {
    "drums": lambda A: (lambda x: lp(x, 6500, 2)),
    "lute": lambda A: (lambda x: chorus(hp(x, 110, 2), rate=loop_lfo_freq(0.5, A.L), depth_ms=1.2, base_ms=8, mix=0.25)),
    "harp": lambda A: (lambda x: hp(x, 120, 2)),
    "pad": lambda A: (lambda x: hp(x, 160, 2)),
    "strings": lambda A: (lambda x: hp(x, 90, 2)),
    "bass": lambda A: (lambda x: lp(x, 1200, 2)),
    "flute": lambda A: (lambda x: hp(x, 250, 2)),
    "fiddle": lambda A: (lambda x: hp(x, 180, 2)),
    "bells": lambda A: (lambda x: hp(x, 250, 2)),
    "horn": lambda A: (lambda x: hp(x, 120, 2)),
    "clock": lambda A: (lambda x: lp(hp(x, 800, 2), 6000, 2)),
}


def render_loop(A, name, levels, target=-18.0):
    fx = {k: v(A) for k, v in BUS_FX.items()}
    effects = {"hall": (HALL, 0.55), "room": (ROOM, 0.45), "echo": (echo_fx(A), 0.4, {"hall": 0.25})}
    pre = A.mixdown(fx, effects, levels)
    y = finalize_loop(pre, A.L, target_lufs=target, lpf=12000.0, hshelf=-1.5, drive=1.15, wow_ms=0.18,
                      flutter_ms=0.01)
    OUT.mkdir(parents=True, exist_ok=True)
    write_wav(OUT / f"{name}.wav", y, seed=7)
    print(f"{name}: {A.L / SR:.3f}s ({A.L} samples) {A.bars} bars @ {A.bpm} BPM")
    return y


if __name__ == "__main__":
    bgm_forest_battle()
