"""Chapter 1 field music (original compositions) -> build/masters/{bgm_village, bgm_forest_field}.wav
(cc0_assets.py puts them into Assets/Audio/BGM as seamless OGG loops, next to the CC0 battle theme).

python make_field_bgm.py [village|forest]

bgm_village      "모른힐의 아침" - F major waltz (3/4), 105 BPM (1 beat = 25200 samples), 40 bars = 68.57 s.
                 Warm, unhurried morning on the way to work: lute, flute, pizzicato-ish guitar chops, glockenspiel,
                 a soft guild-clock tick in the bridge (the fusionpunk wink), no heavy drums.
                 I(0-3) lute + glock | A(4-11) flute theme over oom-pah-pah | A'(12-19) + soft strings
                 | B(20-27) D minor bridge: fiddle, harp, bells, clock tick | A2(28-35) flute + fiddle, shaker | T(36-39)
bgm_forest_field "안개 숲" - E Dorian, 84 BPM (31500 samples/beat), 32 bars = 91.43 s. Calm and a little mysterious,
                 clearly not the battle theme: harp arpeggios, slow strings pad, celesta bells, a distant ocarina with
                 echo, a soft heartbeat frame drum, far-away clock ticks in the last section.
                 A(0-7) harp + pad | B(8-15) + bells theme | C(16-23) + ocarina, heartbeat | D(24-31) thin out -> loop
Both are mastered a little under the battle theme (-19 vs -18 LUFS) so entering a fight lifts the energy.
"""
import sys

import numpy as np

from nb.dsp import rng, mtof, lp, hp, chorus, loop_lfo_freq
from nb.music import Arr, guitar, ocarina, tri_bass, mallet, fm_bell, shaker, pad_voice, strum
from nb.fantasy import fiddle, horn, frame_drum, clock
from make_bgm import place_melody, render_loop, BUS_FX

TARGET = -19.0

# =============================================================================================== village
V_SECT = [("I", ["F", "Bb", "F", "C"]),
          ("A", ["F", "C", "Dm", "Bb", "F", "C", "Bb", "C"]),
          ("A'", ["F", "C", "Dm", "Bb", "F", "Gm", "C", "F"]),
          ("B", ["Dm", "Am", "Bb", "F", "Gm", "Dm", "Bb", "C7"]),
          ("A2", ["F", "C", "Dm", "Bb", "F", "Gm", "C", "F"]),
          ("T", ["Bb", "F", "Gm", "C"])]
V_CHOP = {"F": [60, 65, 69], "C": [60, 64, 67], "Dm": [62, 65, 69], "Bb": [62, 65, 70], "Gm": [62, 67, 70],
          "Am": [60, 64, 69], "C7": [58, 64, 67]}
V_ARP = {"F": [41, 48, 53, 57, 60, 65], "C": [36, 43, 52, 55, 60, 64], "Dm": [38, 45, 50, 53, 57, 62],
         "Bb": [34, 41, 50, 53, 58, 62], "Gm": [43, 50, 55, 58, 62, 67], "Am": [45, 52, 57, 60, 64, 69],
         "C7": [36, 43, 52, 55, 58, 64]}
V_ROOT = {"F": 41, "C": 36, "Dm": 38, "Bb": 34, "Gm": 43, "Am": 45, "C7": 36}
V_PAD = {"F": [57, 60, 65], "C": [55, 60, 64], "Dm": [57, 62, 65], "Bb": [58, 62, 65], "Gm": [58, 62, 67],
         "Am": [57, 60, 64], "C7": [58, 60, 64]}

MEL_VA = [  # flute, (beat, dur, midi) in 3/4
    [(0, 1, 72), (1, 0.5, 69), (1.5, 0.5, 72), (2, 1, 77)],
    [(0, 2, 76), (2, 1, 72)],
    [(0, 1, 74), (1, 0.5, 72), (1.5, 0.5, 74), (2, 1, 77)],
    [(0, 2, 74), (2, 1, 70)],
    [(0, 1, 69), (1, 1, 72), (2, 1, 77)],
    [(0, 1.5, 79), (1.5, 0.5, 77), (2, 1, 76)],
    [(0, 1, 74), (1, 1, 77), (2, 1, 74)],
    [(0, 2, 76), (2, 1, 79)],
]
MEL_VA2 = MEL_VA[:4] + [
    [(0, 1, 81), (1, 1, 84), (2, 1, 81)],
    [(0, 1.5, 79), (1.5, 0.5, 81), (2, 1, 82)],
    [(0, 2, 79), (2, 1, 76)],
    [(0, 3, 77)],
]
MEL_VB = [  # bridge, fiddle
    [(0, 2, 69), (2, 1, 74)],
    [(0, 2, 72), (2, 1, 76)],
    [(0, 1.5, 74), (1.5, 0.5, 72), (2, 1, 70)],
    [(0, 3, 69)],
    [(0, 2, 70), (2, 1, 74)],
    [(0, 2, 77), (2, 1, 76)],
    [(0, 1, 74), (1, 1, 77), (2, 1, 70)],
    [(0, 2, 72), (2, 1, 76)],
]
MEL_VT = [[(0, 3, 74)], [(0, 3, 72)], [(0, 2, 70), (2, 1, 72)], [(0, 3, 79)]]
GLOCK_I = [[(0, 1, 77), (1, 1, 81), (2, 1, 84)], [(0, 1, 77), (1, 1, 82), (2, 1, 86)],
           [(0, 1, 77), (1, 1, 81), (2, 1, 84)], [(0, 1, 76), (1, 1, 79), (2, 1, 84)]]


def bgm_village():
    A = Arr(105, 40, beats_per_bar=3, seed=51)
    r = rng(52)
    prog, sect = [], []
    for name, chords in V_SECT:
        prog += chords
        sect += [name] * len(chords)
    first = {name: sum(len(c) for _, c in V_SECT[:i]) for i, (name, _) in enumerate(V_SECT)}
    hall = {"hall": 0.25}
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 3
        # ---- lute broken chords (intro, bridge) / waltz oom-pah-pah (A sections)
        if sc in ("I", "B"):
            v = V_ARP[ch]
            for k, idx in enumerate([0, 2, 3, 4, 5, 3]):
                A.add("lute", guitar(float(mtof(v[idx])), A.sec(1.4), 0.55 * (1.0 if k == 0 else 0.75) * (1 + 0.05 * r.normal()),
                                     seed=bar * 8 + k, t60=2.0, bright=0.4), b0 + 0.5 * k, 1.0, -0.3 + 0.1 * idx,
                      jitter_ms=5, send=hall)
        else:
            A.add("bass", tri_bass(float(mtof(V_ROOT[ch])), A.sec(0.9), 0.75, sub=0.45, pluck=0.6), b0, 1.0, 0.0, jitter_ms=3)
            if bar % 2 == 1 and sc != "T":
                A.add("bass", tri_bass(float(mtof(V_ROOT[ch] + 7)), A.sec(0.45), 0.45, sub=0.3, pluck=0.7), b0 + 2.5, 1.0,
                      0.0, jitter_ms=3)
            fr = [float(mtof(m)) for m in V_CHOP[ch]]
            for bb in (1, 2):
                A.add("chop", strum(fr, A.sec(0.35), 0.5 if bb == 1 else 0.42, seed=bar * 4 + bb, spread=0.008, t60=0.5,
                                    bright=0.45), b0 + bb, 1.0, 0.2, jitter_ms=4, send={"hall": 0.15})
        # ---- soft strings pad from A'
        if sc in ("A'", "B", "A2", "T"):
            lvl = {"A'": 0.06, "B": 0.08, "A2": 0.07, "T": 0.08}[sc]
            A.add("pad", pad_voice([float(mtof(m)) for m in V_PAD[ch]], A.sec(3.0), cutoff=1400, attack=0.4, release=0.9,
                                   seed=bar, level=lvl), b0, 1.0, send={"hall": 0.35})
        # ---- bridge: bass long notes, guild-clock tick-tock on every beat
        if sc == "B":
            A.add("bass", tri_bass(float(mtof(V_ROOT[ch])), A.sec(2.8), 0.6, sub=0.6), b0, 1.0, 0.0)
            for q in range(3):
                A.add("clock", clock(2000 if q % 2 == 0 else 1600, 0.5, seed=bar * 4 + q, tau=0.012), b0 + q, 1.0,
                      0.45 if q % 2 == 0 else -0.45, send={"hall": 0.3})
        # ---- A2: light shaker on 8ths, frame drum on 1
        if sc == "A2":
            for k in range(6):
                A.add("perc", shaker(0.35 if k % 2 else 0.2, seed=bar * 8 + k), b0 + 0.5 * k, 1.0, 0.35, jitter_ms=4)
            A.add("perc", frame_drum(0.35, seed=bar, f=174.61), b0, 1.0, 0.0, send={"room": 0.2})
    # ---- melodies
    place_melody(A, "glock", GLOCK_I, first["I"], lambda f, d, v: mallet(f, d, v * 0.8, 0.6), {"hall": 0.35}, 1.0, 0.25)
    place_melody(A, "flute", MEL_VA, first["A"], ocarina, {"hall": 0.3, "echo": 0.12}, 1.0, 0.05)
    place_melody(A, "flute", MEL_VA2, first["A'"], ocarina, {"hall": 0.3, "echo": 0.12}, 1.0, 0.05)
    place_melody(A, "glock", [[(b, d, m + 12) for (b, d, m) in bar_] if i % 2 == 0 else [] for i, bar_ in enumerate(MEL_VA2)],
                 first["A'"], lambda f, d, v: mallet(f, d, v * 0.45, 0.5), {"hall": 0.35}, 1.0, 0.3)
    place_melody(A, "fiddle", MEL_VB, first["B"], fiddle, {"hall": 0.3}, 1.0, -0.1, legato_glide=True, vib_cents=12)
    place_melody(A, "glock", [[(0, 3, MEL_VB[i][0][2] + 12)] if i % 2 == 0 else [] for i in range(8)], first["B"],
                 lambda f, d, v: fm_bell(f, d, v * 0.5, 3.5, 1.0, 1.2), {"hall": 0.45}, 1.0, 0.3)
    place_melody(A, "flute", MEL_VA2, first["A2"], ocarina, {"hall": 0.3, "echo": 0.12}, 1.0, 0.05)
    place_melody(A, "fiddle", MEL_VA2, first["A2"], fiddle, {"hall": 0.3}, 0.55, -0.2, legato_glide=True, octave=-12,
                 vib_cents=10)
    place_melody(A, "flute", MEL_VT, first["T"], ocarina, {"hall": 0.3, "echo": 0.15}, 1.0, 0.05)
    place_melody(A, "horn", [[(0, 3, 65)], [(0, 3, 65)], [(0, 3, 62)], [(0, 3, 64)]], first["T"],
                 lambda f, d, v: horn(f, d, v * 0.7), {"hall": 0.35}, 1.0, -0.25)
    levels = {"flute": -21.0, "fiddle": -22.5, "lute": -23.0, "chop": -24.0, "bass": -24.5, "pad": -28.0,
              "glock": -25.5, "perc": -30.0, "clock": -32.0, "horn": -27.0}
    return render_loop(A, "bgm_village", levels, target=TARGET)


# =============================================================================================== forest field
F_SECT = [("A", ["Em9", "Cmaj7", "G6", "D/F#", "Em9", "Am7", "Cmaj7", "B7sus"]),
          ("B", ["Em9", "Cmaj7", "G6", "D/F#", "Em9", "Am7", "Cmaj7", "B7"]),
          ("C", ["Cmaj7", "D", "Bm7", "Em9", "Cmaj7", "D", "B7sus", "B7"]),
          ("D", ["Em9", "Cmaj7", "Em9", "Cmaj7", "Am7", "D", "B7sus", "B7"])]
F_HARP = {"Em9": [40, 47, 54, 55, 59, 66], "Cmaj7": [36, 43, 52, 55, 59, 64], "G6": [43, 50, 52, 55, 59, 64],
          "D/F#": [42, 50, 54, 57, 62, 66], "Am7": [45, 52, 55, 60, 64, 67], "B7sus": [47, 54, 59, 64, 66, 69],
          "B7": [47, 54, 59, 63, 66, 69], "D": [38, 45, 54, 57, 62, 66], "Bm7": [47, 54, 57, 62, 66, 69]}
F_PAD = {"Em9": [55, 59, 62, 66], "Cmaj7": [55, 59, 64, 67], "G6": [55, 59, 62, 64], "D/F#": [54, 57, 62, 66],
         "Am7": [55, 60, 64, 67], "B7sus": [54, 59, 64, 66], "B7": [54, 59, 63, 66], "D": [54, 57, 62, 66],
         "Bm7": [54, 57, 62, 66]}
F_ROOT = {"Em9": 40, "Cmaj7": 36, "G6": 43, "D/F#": 42, "Am7": 45, "B7sus": 47, "B7": 47, "D": 38, "Bm7": 47}
MEL_FB = [  # bells (beat, dur, midi) in 4/4
    [(0, 2, 83), (2, 2, 78)], [(0, 3, 79), (3, 1, 76)], [(0, 2, 74), (2, 2, 76)], [(0, 4, 78)],
    [(0, 2, 79), (2, 1, 81), (3, 1, 83)], [(0, 3, 84), (3, 1, 83)], [(0, 2, 79), (2, 2, 76)], [(0, 4, 75)],
]
MEL_FC = [  # ocarina
    [(0, 1.5, 76), (1.5, 0.5, 78), (2, 2, 79)], [(0, 1, 81), (1, 1, 79), (2, 2, 76)],
    [(0, 1.5, 74), (1.5, 0.5, 76), (2, 2, 71)], [(0, 4, 71)],
    [(0, 1.5, 76), (1.5, 0.5, 79), (2, 2, 83)], [(0, 2, 81), (2, 2, 78)],
    [(0, 2, 83), (2, 1, 81), (3, 1, 79)], [(0, 4, 78)],
]
MEL_FD = [[(0, 4, 83)], [], [(0, 4, 79)], [], [(0, 2, 88), (2, 2, 86)], [], [(0, 4, 83)], []]


def bgm_forest_field():
    A = Arr(84, 32, seed=61)
    r = rng(62)
    prog, sect = [], []
    for name, chords in F_SECT:
        prog += chords
        sect += [name] * len(chords)
    first = {name: sum(len(c) for _, c in F_SECT[:i]) for i, (name, _) in enumerate(F_SECT)}
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        # ---- harp: slow 8th arpeggio up/down, long ring (thinner in D)
        v = F_HARP[ch]
        pat = [0, 2, 3, 4, 5, 4, 3, 2] if sc != "D" else [0, 3, 5, 3]
        step = 0.5 if sc != "D" else 1.0
        for k, idx in enumerate(pat):
            A.add("harp", guitar(float(mtof(v[idx])), A.sec(2.5), 0.5 * (1.0 if k == 0 else 0.7) * (1 + 0.05 * r.normal()),
                                 seed=300 + bar * 8 + k, t60=3.2, bright=0.45), b0 + step * k, 1.0, -0.4 + 0.14 * idx,
                  jitter_ms=6, send={"hall": 0.45})
        # ---- pad (always), swelling more in C
        lvl = {"A": 0.08, "B": 0.08, "C": 0.1, "D": 0.09}[sc]
        A.add("pad", pad_voice([float(mtof(m)) for m in F_PAD[ch]], A.sec(4.0), cutoff=1100, attack=1.0, release=1.6,
                               seed=bar, level=lvl), b0, 1.0, send={"hall": 0.5})
        # ---- bass: long soft root from B
        if sc in ("B", "C", "D"):
            A.add("bass", tri_bass(float(mtof(F_ROOT[ch])), A.sec(3.6), 0.6, sub=0.8), b0, 1.0, 0.0)
        # ---- C: soft heartbeat (frame drum tuned E3) on 1 and 2.5
        if sc == "C":
            for bb, vv in ((0, 0.35), (0.5, 0.22)):
                A.add("perc", frame_drum(vv, seed=bar * 2 + int(bb * 2), decay=0.09), b0 + bb, 1.0, 0.0,
                      send={"hall": 0.2})
        # ---- D: far-away clock ticks (fusionpunk), half time
        if sc == "D":
            for q in (0, 2):
                A.add("clock", clock(1500 if q == 0 else 1250, 0.4, seed=bar * 2 + q, tau=0.015), b0 + q, 1.0,
                      0.6 if q == 0 else -0.6, send={"hall": 0.7})
    bell = lambda f, d, v: fm_bell(f, d, v * 0.6, 3.5, 0.9, 1.6)  # noqa: E731
    place_melody(A, "bells", MEL_FB, first["B"], bell, {"hall": 0.5, "echo": 0.3}, 1.0, 0.25)
    place_melody(A, "bells", MEL_FB, first["B"], lambda f, d, v: mallet(f, d, v * 0.5, 0.9), {"hall": 0.45}, 0.8, -0.2)
    place_melody(A, "flute", MEL_FC, first["C"], ocarina, {"hall": 0.45, "echo": 0.35}, 1.0, 0.1)
    place_melody(A, "bells", MEL_FD, first["D"], bell, {"hall": 0.55, "echo": 0.35}, 1.0, 0.3)
    levels = {"harp": -22.0, "pad": -25.0, "bells": -24.0, "flute": -21.5, "bass": -26.0, "perc": -30.0, "clock": -34.0}
    return render_loop(A, "bgm_forest_field", levels, target=TARGET)


BUS_FX.setdefault("chop", lambda A: (lambda x: hp(x, 140, 2)))
BUS_FX.setdefault("glock", lambda A: (lambda x: hp(x, 300, 2)))
BUS_FX.setdefault("perc", lambda A: (lambda x: lp(x, 6000, 2)))

if __name__ == "__main__":
    which = sys.argv[1:] or ["village", "forest"]
    if "village" in which:
        bgm_village()
    if "forest" in which:
        bgm_forest_field()
