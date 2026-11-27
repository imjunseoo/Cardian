"""Chapter 1 field music (original compositions) -> build/masters/{bgm_village, bgm_forest_field}.wav
(cc0_assets.py puts them into Assets/Audio/BGM as seamless OGG loops, next to the CC0 battle theme).

python make_field_bgm.py [village|forest|home|dream]   (home / dream: 2026-11-25, see bgm_home() / bgm_dream())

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
from nb.music import Arr, guitar, ocarina, tri_bass, mallet, fm_bell, shaker, pad_voice, strum, riser, snare
from nb.fantasy import fiddle, horn, frame_drum, clock, taiko, str_stac, anvil, cym_swell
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


# =============================================================================================== home (2026-11-25)
# "리에트의 집" - D major, 70 BPM (37800 samples/beat), 32 bars = 109.71 s, quiet and cosy (-20 LUFS).
# A(0-7) harp + pad + a soft wall-clock tick | B(8-15) music-box theme | C(16-23) ocarina + music box answers
# | D(24-31) music box an octave lower, thinner harp -> loop. No drums.
H_PROG_A = ["Dmaj7", "Bm7", "Gmaj7", "Asus", "Dmaj7", "F#m7", "Gmaj7", "A7"]
H_PROG_B = ["Gmaj7", "F#m7", "Em7", "Dmaj7", "Gmaj7", "F#m7", "Em7", "Asus"]
H_SECT = [("A", H_PROG_A), ("B", H_PROG_A), ("C", H_PROG_B), ("D", H_PROG_A)]
H_HARP = {"Dmaj7": [38, 45, 49, 54, 57, 61], "Bm7": [35, 42, 50, 54, 57, 62], "Gmaj7": [43, 50, 54, 57, 59, 66],
          "Asus": [45, 52, 57, 62, 64, 69], "A7": [45, 52, 55, 61, 64, 67], "F#m7": [42, 49, 52, 57, 61, 64],
          "Em7": [40, 47, 50, 55, 59, 62]}
H_PAD = {"Dmaj7": [57, 61, 62, 66], "Bm7": [57, 59, 62, 66], "Gmaj7": [55, 59, 62, 66], "Asus": [57, 62, 64, 69],
         "A7": [55, 61, 64, 67], "F#m7": [57, 61, 64, 66], "Em7": [55, 59, 62, 67]}
H_ROOT = {"Dmaj7": 38, "Bm7": 35, "Gmaj7": 43, "Asus": 45, "A7": 45, "F#m7": 42, "Em7": 40}
MEL_H1 = [  # music box over H_PROG_A
    [(0, 1.5, 81), (1.5, 0.5, 78), (2, 2, 76)], [(0, 2, 74), (2, 1, 78), (3, 1, 81)], [(0, 3, 79), (3, 1, 78)],
    [(0, 4, 76)], [(0, 1.5, 81), (1.5, 0.5, 83), (2, 2, 85)], [(0, 2, 81), (2, 2, 76)],
    [(0, 1, 78), (1, 1, 79), (2, 2, 83)], [(0, 3, 79), (3, 1, 76)],
]
MEL_H2 = [  # ocarina over H_PROG_B
    [(0, 2, 83), (2, 2, 81)], [(0, 3, 81), (3, 1, 78)], [(0, 2, 79), (2, 2, 76)], [(0, 4, 78)],
    [(0, 1.5, 83), (1.5, 0.5, 86), (2, 2, 83)], [(0, 2, 81), (2, 2, 85)], [(0, 2, 83), (2, 1, 81), (3, 1, 79)],
    [(0, 4, 81)],
]


def bgm_home():
    A = Arr(70, 32, seed=71)
    r = rng(72)
    prog, sect = [], []
    for name, chords in H_SECT:
        prog += chords
        sect += [name] * len(chords)
    first = {name: sum(len(c) for _, c in H_SECT[:i]) for i, (name, _) in enumerate(H_SECT)}
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        v = H_HARP[ch]
        pat = [0, 2, 3, 4, 5, 4, 3, 2] if sc != "D" else [0, 3, 4, 5]
        step = 0.5 if sc != "D" else 1.0
        for k, idx in enumerate(pat):
            A.add("harp", guitar(float(mtof(v[idx])), A.sec(2.2), 0.42 * (1.0 if k == 0 else 0.7) * (1 + 0.05 * r.normal()),
                                 seed=700 + bar * 8 + k, t60=2.6, bright=0.35), b0 + step * k, 1.0, -0.35 + 0.12 * idx,
                  jitter_ms=6, send={"hall": 0.35})
        A.add("pad", pad_voice([float(mtof(m)) for m in H_PAD[ch]], A.sec(4.0), cutoff=1000, attack=1.0, release=1.4,
                               seed=bar, level=0.07), b0, 1.0, send={"hall": 0.4})
        if sc != "A" or bar >= 4:
            A.add("bass", tri_bass(float(mtof(H_ROOT[ch])), A.sec(3.6), 0.5, sub=0.8), b0, 1.0, 0.0)
        for q in range(4):  # wall clock, very soft
            A.add("clock", clock(1700 if q % 2 == 0 else 1400, 0.35, seed=bar * 4 + q, tau=0.01), b0 + q, 1.0,
                  0.5 if q % 2 == 0 else 0.35, send={"hall": 0.25})
    box = lambda f, d, v: fm_bell(f, d, v * 0.55, 3.0, 0.8, 1.2)  # noqa: E731  music-box tine
    place_melody(A, "box", MEL_H1, first["B"], box, {"hall": 0.4, "echo": 0.2}, 1.0, 0.2)
    place_melody(A, "flute", MEL_H2, first["C"], ocarina, {"hall": 0.4, "echo": 0.15}, 1.0, 0.05)
    place_melody(A, "box", [[(b, d, m + 12) for (b, d, m) in bar_[:1]] for bar_ in MEL_H2], first["C"], box,
                 {"hall": 0.45}, 0.6, -0.2)
    place_melody(A, "box", MEL_H1, first["D"], lambda f, d, v: mallet(f, d, v * 0.6, 0.9), {"hall": 0.45, "echo": 0.2},
                 1.0, 0.25, octave=-12)
    levels = {"harp": -23.0, "pad": -27.0, "bass": -27.0, "box": -23.0, "flute": -22.5, "clock": -33.0}
    return render_loop(A, "bgm_home", levels, target=-20.0)


# =============================================================================================== dream (2026-11-25)
def bgm_dream(L_sec=48.0):
    """꿈 장면: a low, uneasy drone loop (48 s, no beat). A1 drone with a beating tritone (Eb2), a slowly
    breathing dissonant cluster (A3-Bb3-E4), breath-like noise swells every 6 s, reversed bells rising out of
    nothing (A4 / Eb5), a faint slow heartbeat. Everything periodic in 48 s -> seamless; -21 LUFS."""
    from nb.dsp import N, T, TAU, sine, saw, bp, colored_noise, wrap, mix_into, pan, make_ir, fade, write_wav
    from nb.music import tom
    from make_amb import periodic_lfo, circ, finalize, wetdry
    from make_bgm import OUT
    SR = 44100
    L = N(L_sec)
    t = np.arange(L) / SR
    q = 1.0 / L_sec

    def snap(f):  # integer number of cycles per loop
        return round(f / q) * q
    breath = 0.5 + 0.5 * np.sin(TAU * snap(1 / 6.0) * t - np.pi / 2)  # 8 breaths per loop
    slow = 0.5 + 0.5 * periodic_lfo(L, 81, kmax=4, slope=1.0)
    # drone: A1 + beating partner + tritone Eb2, filter opens with `slow`
    drone = sum(a * (np.sin(TAU * snap(f) * t) + 0.6 * np.sin(TAU * (snap(f) + 2 * q * (k + 1)) * t))
                for k, (f, a) in enumerate([(55.0, 1.0), (110.0, 0.45), (77.78, 0.35), (164.81, 0.12)]))
    drone = drone * (0.75 + 0.25 * slow)
    grit = circ(saw(snap(55.0), L) * 0.25, lambda z: bp(z, 120, 500, 2)) * (0.3 + 0.7 * slow)
    # cluster pad A3-Bb3-E4 (minor second + tritone), detuned, breathing
    clus = sum(np.sin(TAU * (snap(f) + d * q) * t + k) for k, f in enumerate([220.0, 233.08, 329.63]) for d in (0, 3))
    clus = clus / 6 * (0.15 + 0.85 * slow ** 2)
    st = np.stack([clus, np.roll(clus, N(0.37))])
    # breath noise
    nz = np.stack([colored_noise(L, -2.0, 90), colored_noise(L, -2.0, 91)])
    nz = circ(nz, lambda z: bp(z, 300, 1300, 2)) * breath ** 2 * 0.25
    bed = np.stack([drone + grit, drone + grit]) * 0.6 + st * 0.5 + nz
    # events (reversed bells, heartbeat) on an extended buffer, folded back -> seamless
    ev = np.zeros((2, L + N(6)))
    far = make_ir(rt60=3.5, predelay=0.04, stereo=True, seed=93, brightness=3500, hf_ratio=0.35)
    for k, st_s in enumerate([5.0, 17.0, 29.0, 41.0]):
        f = 440.0 if k % 2 == 0 else 622.25
        b = fm_bell(f, 3.0, 0.8, 3.5, 1.2, 1.6)[:N(2.2)][::-1]          # reversed: swells out of nothing
        b = fade(b, 0.05, 0.02)
        y = wetdry(pan(b, -0.5 if k % 2 == 0 else 0.5), far, 0.5, 0.9)
        mix_into(ev, y, N(st_s), 0.35)
    for k in range(30):  # heartbeat every 1.6 s (48 / 1.6 = 30)
        for dt, v in ((0.0, 0.5), (0.28, 0.35)):
            mix_into(ev, pan(tom(48.0, v, 0.25), 0.0), N(1.6 * k + dt + 0.3), 0.5)
    ev = wrap(ev, L)
    from nb.measure import integrated_lufs
    from nb.dsp import db2a
    ev *= db2a((integrated_lufs(bed) - 6) - integrated_lufs(ev))
    y = circ(bed + ev, lambda z: lp(hp(z, 28, 2), 5000, 2))
    y = finalize(y, -21.0)
    OUT.mkdir(parents=True, exist_ok=True)
    write_wav(OUT / "bgm_dream.wav", y, seed=9)
    print(f"bgm_dream: {L / SR:.3f}s ({L} samples)")
    return y


BUS_FX.setdefault("chop", lambda A: (lambda x: hp(x, 140, 2)))
BUS_FX.setdefault("glock", lambda A: (lambda x: hp(x, 300, 2)))
BUS_FX.setdefault("perc", lambda A: (lambda x: lp(x, 6000, 2)))
BUS_FX.setdefault("box", lambda A: (lambda x: hp(x, 300, 2)))


# =============================================================================================== title (2026-11-26)
# "Cardian" title theme - D minor, 80 BPM (33075 samples/beat), 24 bars = 72.0 s, noble and a little wistful.
# I(0-3) harp + low drone + clockwork ticks | A(4-11) horn theme, flute answers | B(12-19) strings swell,
# fiddle + flute an octave up, soft timpani | C(20-23) turnaround, ticks return -> loop to I (Dm)
T_SECT = [("I", ["Dm", "Dm", "Bb", "C"]),
          ("A", ["Dm", "Bb", "F", "C", "Dm", "Bb", "Gm", "A"]),
          ("B", ["F", "C", "Dm", "Bb", "Gm", "C", "F", "A"]),
          ("C", ["Dm", "Bb", "C", "A"])]
T_HARP = {"Dm": [38, 45, 50, 53, 57, 62], "Bb": [34, 41, 50, 53, 58, 62], "F": [41, 48, 53, 57, 60, 65],
          "C": [36, 43, 52, 55, 60, 64], "Gm": [43, 50, 55, 58, 62, 67], "A": [45, 52, 57, 61, 64, 69]}
T_PAD = {"Dm": [57, 62, 65, 69], "Bb": [58, 62, 65, 70], "F": [57, 60, 65, 69], "C": [55, 60, 64, 67],
         "Gm": [55, 58, 62, 67], "A": [57, 61, 64, 69]}
T_ROOT = {"Dm": 38, "Bb": 34, "F": 41, "C": 36, "Gm": 43, "A": 45}
MEL_TA = [
    [(0, 1.5, 69), (1.5, 0.5, 72), (2, 2, 74)], [(0, 1, 77), (1, 1, 74), (2, 2, 70)],
    [(0, 1.5, 72), (1.5, 0.5, 74), (2, 2, 77)], [(0, 3, 76), (3, 1, 72)],
    [(0, 1.5, 74), (1.5, 0.5, 77), (2, 2, 81)], [(0, 1, 82), (1, 1, 81), (2, 2, 77)],
    [(0, 1.5, 79), (1.5, 0.5, 77), (2, 2, 74)], [(0, 4, 73)],
]
MEL_TB = [
    [(0, 2, 81), (2, 1, 79), (3, 1, 77)], [(0, 3, 79), (3, 1, 76)], [(0, 2, 77), (2, 1, 74), (3, 1, 77)],
    [(0, 3, 82), (3, 1, 81)], [(0, 2, 79), (2, 2, 82)], [(0, 2, 84), (2, 2, 79)],
    [(0, 2, 81), (2, 1, 77), (3, 1, 81)], [(0, 2, 76), (2, 2, 73)],
]
MEL_TC = [[(0, 4, 74)], [(0, 4, 77)], [(0, 4, 79)], [(0, 2, 76), (2, 2, 73)]]


def bgm_title():
    A = Arr(80, 24, seed=81)
    r = rng(82)
    prog, sect = [], []
    for name, chords in T_SECT:
        prog += chords
        sect += [name] * len(chords)
    first = {name: sum(len(c) for _, c in T_SECT[:i]) for i, (name, _) in enumerate(T_SECT)}
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        v = T_HARP[ch]
        for k, idx in enumerate([0, 2, 3, 4, 5, 4, 3, 2]):
            A.add("harp", guitar(float(mtof(v[idx])), A.sec(2.0), 0.5 * (1.0 if k == 0 else 0.72) * (1 + 0.05 * r.normal()),
                                 seed=900 + bar * 8 + k, t60=2.4, bright=0.45), b0 + 0.5 * k, 1.0, -0.35 + 0.12 * idx,
                  jitter_ms=5, send={"hall": 0.4})
        lvl = {"I": 0.06, "A": 0.08, "B": 0.12, "C": 0.09}[sc]
        A.add("pad", pad_voice([float(mtof(m)) for m in T_PAD[ch]], A.sec(4.0), cutoff=1300 if sc != "B" else 1800,
                               attack=0.7, release=1.2, seed=bar, level=lvl), b0, 1.0, send={"hall": 0.45})
        A.add("bass", tri_bass(float(mtof(T_ROOT[ch])), A.sec(3.7), 0.6, sub=0.8), b0, 1.0, 0.0)
        if sc in ("I", "C"):  # clockwork: the game's 'daily commute' motif
            for q in range(4):
                A.add("clock", clock(1800 if q % 2 == 0 else 1450, 0.45, seed=bar * 4 + q, tau=0.012), b0 + q, 1.0,
                      0.5 if q % 2 == 0 else -0.5, send={"hall": 0.3})
        if sc == "B":
            A.add("drums", taiko(0.55, 73.42, 0.45, seed=bar), b0, 1.0, 0.0, send={"hall": 0.25})
            A.add("drums", taiko(0.35, 110.0, 0.3, seed=bar + 50), b0 + 2.5, 1.0, 0.0, send={"hall": 0.25})
            if bar == first["B"] + 7:
                for j in range(8):
                    A.add("drums", taiko(0.25 + 0.06 * j, 73.42, 0.25, seed=200 + j), b0 + 2 + 0.25 * j, 1.0, 0.0,
                          send={"hall": 0.25})
            for k, m in enumerate(T_PAD[ch][:3]):
                A.add("horn", horn(float(mtof(m)), A.sec(3.8), 0.45, seed=bar * 4 + k), b0, 1.0, -0.2 + 0.2 * k,
                      send={"hall": 0.4})
    place_melody(A, "horn", MEL_TA, first["A"], lambda f, d, v: horn(f, d, v * 0.95, bright=1.1),
                 {"hall": 0.4, "echo": 0.1}, 1.0, -0.1)
    place_melody(A, "flute", [[(b, d, m + 12) for (b, d, m) in bar_[-1:]] for bar_ in MEL_TA], first["A"], ocarina,
                 {"hall": 0.4, "echo": 0.2}, 0.6, 0.25)
    place_melody(A, "fiddle", MEL_TB, first["B"], fiddle, {"hall": 0.35}, 1.0, 0.15, legato_glide=True)
    place_melody(A, "flute", MEL_TB, first["B"], ocarina, {"hall": 0.4, "echo": 0.15}, 0.6, -0.15, octave=12)
    place_melody(A, "bells", MEL_TC, first["C"], lambda f, d, v: fm_bell(f * 2, d, v * 0.5, 3.5, 1.0, 1.4),
                 {"hall": 0.5, "echo": 0.3}, 1.0, 0.25)
    A.add("fx", cym_swell(A.sec(4.0), seed=3), A.pos(first["B"] - 1), 1.0, swing=False, send={"hall": 0.3})
    levels = {"harp": -23.0, "pad": -26.0, "bass": -25.0, "clock": -31.0, "drums": -25.0, "horn": -21.5,
              "flute": -23.0, "fiddle": -21.5, "bells": -25.0, "fx": -33.0}
    return render_loop(A, "bgm_title", levels, target=-18.0)


# =============================================================================================== ruin field (2026-11-26)
# 2장 옛 회랑: D minor with a Phrygian Eb, 90 BPM (29400 samples/beat), 32 bars = 85.33 s. Old stone and old machines:
# a ratchet/escapement pattern and a slow gear 'clunk' are part of the groove; detuned music-box bells (a mechanism
# slightly out of true); distant ocarina; low drone. A(0-7) | B(8-15) bells | C(16-23) ocarina + heartbeat | D thin.
R_PROG_A = ["Dm", "Eb", "Dm", "C", "Bb", "Eb", "Gm", "A"]
R_PROG_C = ["Gm", "Eb", "Dm", "Dm", "Gm", "Eb", "A", "A"]
R_SECT = [("A", R_PROG_A), ("B", R_PROG_A), ("C", R_PROG_C), ("D", ["Dm", "Eb", "Dm", "Dm", "Bb", "Eb", "Gm", "A"])]
R_HARP = {"Dm": [38, 45, 50, 53, 57, 62], "Eb": [39, 46, 51, 55, 58, 63], "C": [36, 43, 52, 55, 60, 64],
          "Bb": [34, 41, 50, 53, 58, 62], "Gm": [43, 50, 55, 58, 62, 67], "A": [45, 52, 57, 61, 64, 69]}
R_PAD = {"Dm": [50, 57, 62, 65], "Eb": [51, 58, 63, 67], "C": [48, 55, 60, 64], "Bb": [50, 58, 62, 65],
         "Gm": [50, 55, 58, 62], "A": [49, 57, 61, 64]}
R_ROOT = {"Dm": 38, "Eb": 39, "C": 36, "Bb": 34, "Gm": 43, "A": 45}
MEL_RB = [[(0, 2, 81), (2, 2, 77)], [(0, 3, 79), (3, 1, 75)], [(0, 2, 74), (2, 2, 77)], [(0, 4, 76)],
          [(0, 2, 77), (2, 2, 74)], [(0, 2, 79), (2, 2, 82)], [(0, 3, 79), (3, 1, 77)], [(0, 4, 76)]]
MEL_RC = [[(0, 1.5, 74), (1.5, 0.5, 75), (2, 2, 79)], [(0, 2, 77), (2, 2, 75)], [(0, 2, 74), (2, 2, 69)], [(0, 4, 74)],
          [(0, 1.5, 79), (1.5, 0.5, 81), (2, 2, 82)], [(0, 2, 79), (2, 2, 75)], [(0, 2, 76), (2, 2, 73)], [(0, 4, 76)]]


def bgm_ruin_field():
    A = Arr(90, 32, seed=91)
    r = rng(92)
    prog, sect = [], []
    for name, chords in R_SECT:
        prog += chords
        sect += [name] * len(chords)
    first = {name: sum(len(c) for _, c in R_SECT[:i]) for i, (name, _) in enumerate(R_SECT)}
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        v = R_HARP[ch]
        pat, step = ([0, 3, 4, 5, 4, 3, 2, 3], 0.5) if sc != "D" else ([0, 4, 5, 4], 1.0)
        for k, idx in enumerate(pat):
            A.add("harp", guitar(float(mtof(v[idx])), A.sec(2.2), 0.45 * (1.0 if k == 0 else 0.7) * (1 + 0.05 * r.normal()),
                                 seed=1100 + bar * 8 + k, t60=2.8, bright=0.4), b0 + step * k, 1.0, -0.4 + 0.14 * idx,
                  jitter_ms=6, send={"hall": 0.45})
        A.add("pad", pad_voice([float(mtof(m)) for m in R_PAD[ch]], A.sec(4.0), cutoff=900, attack=1.0, release=1.5,
                               seed=bar, level=0.09), b0, 1.0, send={"hall": 0.5})
        A.add("bass", tri_bass(float(mtof(R_ROOT[ch])), A.sec(3.7), 0.55, sub=0.9), b0, 1.0, 0.0)
        # machine groove: escapement ticks + ratchet, a slow gear clunk every 2 bars (tuned to D)
        for bb, f in ((0, 1900), (0.75, 1500), (1.5, 1700), (2, 1900), (2.75, 1500), (3.5, 1600)):
            if sc == "D" and bb not in (0, 2):
                continue
            A.add("clock", clock(f, 0.4 if bb in (0, 2) else 0.25, seed=bar * 8 + int(bb * 4), tau=0.01), b0 + bb, 1.0,
                  0.45 if bb in (0, 2) else -0.35, send={"hall": 0.35})
        if bar % 2 == 0:
            A.add("gear", anvil(146.83, 0.5, seed=bar), b0, 1.0, -0.2, send={"hall": 0.4})
        if sc == "C":
            for bb, vv in ((0, 0.35), (0.5, 0.22)):
                A.add("perc", frame_drum(vv, seed=bar * 2 + int(bb * 2), decay=0.09, f=146.83), b0 + bb, 1.0, 0.0,
                      send={"hall": 0.2})
    bell = lambda f, d, v: fm_bell(f, d, v * 0.55, 3.47, 1.0, 1.5)  # noqa: E731  slightly out-of-true ratio
    place_melody(A, "bells", MEL_RB, first["B"], bell, {"hall": 0.5, "echo": 0.3}, 1.0, 0.25)
    place_melody(A, "bells", MEL_RB, first["B"], lambda f, d, v: fm_bell(f * 1.006, d, v * 0.35, 3.5, 0.8, 1.2),
                 {"hall": 0.5}, 1.0, -0.25)
    place_melody(A, "flute", MEL_RC, first["C"], ocarina, {"hall": 0.5, "echo": 0.35}, 1.0, 0.1)
    place_melody(A, "bells", [bar_[:1] for bar_ in MEL_RB], first["D"], bell, {"hall": 0.55, "echo": 0.35}, 0.8, 0.3)
    levels = {"harp": -22.5, "pad": -25.0, "bass": -25.5, "clock": -29.0, "gear": -30.0, "bells": -23.5, "flute": -21.5,
              "perc": -30.0}
    return render_loop(A, "bgm_ruin_field", levels, target=-19.0)


# =============================================================================================== boss (2026-11-26)
# 2장 보스 "녹슨 이빨" (톱니턱 우두머리) - C minor, 140 BPM (18900 samples/beat), 32 bars = 54.86 s, intense.
# I(0-3) gallop strings + taiko | A(4-11) horn theme | B(12-19) fiddle lead + horn stabs | C(20-27) Phrygian Db
# breakdown with rusty gear/anvil clanks and timpani rolls, riser | D(28-31) theme head returns -> loop
B_SECT = [("I", ["Cm", "Cm", "Ab", "Bb"]),
          ("A", ["Cm", "Ab", "Eb", "Bb", "Cm", "Ab", "Fm", "G"]),
          ("B", ["Ab", "Bb", "Cm", "Cm", "Ab", "Bb", "G", "G"]),
          ("C", ["Cm", "Db", "Cm", "Db", "Fm", "Fm", "G", "G"]),
          ("D", ["Cm", "Ab", "Eb", "Bb"])]
B_ROOT = {"Cm": 36, "Ab": 32, "Eb": 39, "Bb": 34, "Fm": 41, "G": 43, "Db": 37}
B_HORN = {"Cm": [55, 60, 63], "Ab": [56, 60, 63], "Eb": [55, 58, 63], "Bb": [53, 58, 62], "Fm": [53, 56, 60],
          "G": [55, 59, 62], "Db": [53, 56, 61]}
MEL_BA = [
    [(0, 1, 67), (1, 1, 72), (2, 2, 75)], [(0, 1.5, 75), (1.5, 0.5, 74), (2, 2, 72)],
    [(0, 1, 70), (1, 1, 75), (2, 2, 79)], [(0, 3, 77), (3, 1, 74)],
    [(0, 1, 72), (1, 1, 75), (2, 2, 79)], [(0, 1.5, 80), (1.5, 0.5, 79), (2, 2, 75)],
    [(0, 2, 77), (2, 2, 80)], [(0, 2, 74), (2, 2, 71)],
]
MEL_BB = [
    [(0, 0.5, 84), (0.5, 0.5, 82), (1, 0.5, 80), (1.5, 0.5, 79), (2, 1, 80), (3, 1, 84)],
    [(0, 0.5, 86), (0.5, 0.5, 84), (1, 0.5, 82), (1.5, 0.5, 79), (2, 2, 82)],
    [(0, 1, 84), (1, 1, 87), (2, 2, 84)], [(0, 2, 79), (2, 1, 82), (3, 1, 84)],
    [(0, 0.5, 84), (0.5, 0.5, 82), (1, 0.5, 80), (1.5, 0.5, 79), (2, 2, 80)],
    [(0, 1, 82), (1, 1, 86), (2, 2, 86)], [(0, 2, 83), (2, 2, 86)], [(0, 4, 79)],
]


def bgm_boss():
    A = Arr(140, 32, seed=101)
    r = rng(102)
    prog, sect = [], []
    for name, chords in B_SECT:
        prog += chords
        sect += [name] * len(chords)
    first = {name: sum(len(c) for _, c in B_SECT[:i]) for i, (name, _) in enumerate(B_SECT)}
    room, hall = {"room": 0.2}, {"hall": 0.25}
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        root = B_ROOT[ch]
        # gallop strings (8th + two 16ths per beat) on root + fifth, an octave up
        for beat in range(4):
            for off, acc in ((0, 1.0), (0.5, 0.6), (0.75, 0.7)):
                for iv, pp in ((12, -0.3), (19, 0.3)):
                    A.add("strings", str_stac(float(mtof(root + iv)), A.sec(0.22), 0.8 * acc, seed=bar * 97 + beat * 7 + iv,
                                              bright=1.1), b0 + beat + off, 1.0, pp, jitter_ms=2, send={"hall": 0.12})
        # bass
        for bb, dd in ((0, 0.45), (0.5, 0.2), (1.5, 0.45), (2, 0.45), (2.5, 0.2), (3, 0.45), (3.5, 0.4)):
            A.add("bass", tri_bass(float(mtof(root)), A.sec(dd), 0.85, sub=0.7, pluck=0.4), b0 + bb, 1.0, 0.0, jitter_ms=2)
        # drums
        tk = [(0, 1.0), (0.75, 0.5), (1.5, 0.8), (2, 0.95), (2.75, 0.5), (3.5, 0.8)] if sc != "C" else [(0, 0.9), (2, 0.8)]
        tr = root + 12 if root < 36 else root  # taiko tuned to the bar's root (strong beats) and fifth (off beats)
        for bb, v in tk:
            A.add("drums", taiko(v, float(mtof(tr if bb in (0, 2) else tr + 7)), 0.3, seed=bar * 8 + int(bb * 4)), b0 + bb,
                  1.0, 0.0, jitter_ms=2, send=room)
        if sc != "C":
            for sb in (1, 3):
                A.add("drums", snare(0.6, seed=bar * 4 + sb, tone_hz=180, decay=0.1, lpf=6000), b0 + sb, 1.0, 0.1,
                      jitter_ms=2, send=room)
            for k in range(8):
                A.add("drums", shaker(0.35 if k % 2 else 0.22, seed=bar * 8 + k), b0 + 0.5 * k, 1.0, 0.4, jitter_ms=2)
        else:  # breakdown: rusty gear clanks + timpani roll at the end
            for bb in (1.0, 2.5, 3.0):
                A.add("gear", anvil(261.63 if bb != 3.0 else 277.18, 0.7, seed=bar * 3 + int(bb * 2)), b0 + bb, 1.0,
                      -0.3 if bb < 2 else 0.3, send=hall)
            if bar >= first["C"] + 6:
                for j in range(16):
                    A.add("drums", taiko(0.3 + 0.04 * j, float(mtof(tr)), 0.2, seed=400 + bar * 16 + j), b0 + 0.25 * j, 1.0,
                          0.0, send=room)
        # horn stabs in B/C/D, sustained chord in A under the theme
        if sc in ("B", "C", "D"):
            for k, m in enumerate(B_HORN[ch]):
                for bb in ((0, 1.5) if sc != "C" else (0,)):
                    A.add("horn", horn(float(mtof(m)), A.sec(0.6 if sc != "C" else 3.5), 0.75, seed=bar * 8 + k + int(bb * 2),
                                       bright=1.3), b0 + bb, 1.0, -0.2 + 0.2 * k, send=hall)
    place_melody(A, "lead", MEL_BA, first["A"], lambda f, d, v: horn(f, d, v, bright=1.4), {"hall": 0.3}, 1.0, -0.05)
    place_melody(A, "lead", MEL_BA, first["A"], fiddle, {"hall": 0.25}, 0.5, 0.2, legato_glide=True, octave=12)
    place_melody(A, "fiddle", MEL_BB, first["B"], fiddle, {"hall": 0.3}, 1.0, 0.15, legato_glide=True)
    place_melody(A, "lead", MEL_BA[:4], first["D"], lambda f, d, v: horn(f, d, v, bright=1.4), {"hall": 0.3}, 1.0, -0.05)
    place_melody(A, "fiddle", MEL_BA[:4], first["D"], fiddle, {"hall": 0.3}, 0.8, 0.2, legato_glide=True, octave=12)
    A.add("fx", np.stack([riser(A.sec(8.0), 250, 3000, seed=11)] * 2) * 0.7, A.pos(first["C"] + 6), 1.0, swing=False,
          send={"hall": 0.3})
    for tgt in (first["A"], first["B"], first["D"]):
        A.add("fx", cym_swell(A.sec(2.0), seed=tgt), A.pos(tgt) - 2, 1.0, swing=False, send={"hall": 0.3})
    levels = {"strings": -22.5, "bass": -22.5, "drums": -21.0, "gear": -27.0, "horn": -24.0, "lead": -20.5,
              "fiddle": -21.0, "fx": -31.0}
    return render_loop(A, "bgm_boss", levels, target=-17.0)


BUS_FX.setdefault("gear", lambda A: (lambda x: lp(x, 5000, 2)))
BUS_FX.setdefault("lead", lambda A: (lambda x: hp(x, 180, 2)))

if __name__ == "__main__":
    which = sys.argv[1:] or ["village", "forest", "home", "dream", "title", "ruin", "boss"]
    if "village" in which:
        bgm_village()
    if "forest" in which:
        bgm_forest_field()
    if "home" in which:
        bgm_home()
    if "dream" in which:
        bgm_dream()
    if "title" in which:
        bgm_title()
    if "ruin" in which:
        bgm_ruin_field()
    if "boss" in which:
        bgm_boss()
