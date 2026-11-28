"""3장 「붉은 나무 아래」 배경음 4곡 + 앰비언스 2개 (원곡·합성) -> build/masters/*.wav
cc0_assets.py가 검수용 OGG 루프로 만든다(stage=True -> build/ch3/BGM, 사용자가 고르면 Assets/Audio/BGM).

python make_ch3.py [red|inner|statue|altar|amb_ruin|amb_tree]

bgm_red_tree   붉은 나무·뿌리 길 필드. A 에올리안(가끔 F·C·G로 따뜻하게), 3/4 84 BPM, 40마디 85.71 s. 핑거피킹 기타,
               오카리나 테마(쓸쓸함), 낮은 피들 대선율(따뜻함), C절에 떨어지는 붉은 잎 벨 3음 + 1장 꿈의 거꾸로 차오르는 종
               (A·E♭, 기시감) 한 번. 북 없음, A2절에만 아주 작은 심장 박동. -19 LUFS
bgm_ruin_inner 유적 안(뿌리 계단·벽화의 방). D 도리안, D 지속음 위 화음이 바뀜, 60 BPM 24마디 96.0 s. 낮은 드론, 물방울 같은
               하프, 푸른 각인 불빛 같은 높은 종(긴 메아리), B절에 먼 오카리나. 박자 없음에 가깝게 조용히. -20 LUFS
bgm_statue     문지기 석상전. E 프리지안/E단조, 98 BPM 32마디 78.37 s. 3+3+2 '돌의 행진' 타이코, 낮은 현악 8분 반복, 낮은 호른
               합창 테마, 큰 종 울림, 합창 패드, 피들 긴 음, 프리지안 F 브레이크다운. 녹슨 이빨(C단조 140 말발굽)과 다르게
               느리고 무겁게. -17 LUFS
bgm_altar      빈 제단·3장 끝. D장조 63 BPM 24마디 91.43 s. 하프·부드러운 피아노(FM), B절에 **리에트 집의 오르골 테마**
               (bgm_home MEL_H1)를 느리고 슬픈 화음(Bm7·Gmaj7·Em7·F#m7)으로, C절 독주 피들. 북 없음. -20 LUFS
amb_ruin       유적 안 60 s: 돌 틈 바람(낮은 바람 + 틈 휘파람), 두 군데 물방울(일정한 음높이, 긴 동굴 잔향), 가끔 돌 부스러기,
               아주 낮은 각인 웅웅거림. 새소리 없음. -24 LUFS
amb_red_tree   붉은 나무 60 s: 잎 바스락·부드러운 바람(돌풍 때 바스락이 짙어짐), 큰 나무 가지의 느린 삐걱 2번, 잎 하나가 떨어지는
               작은 바스락. 새소리·시냇물·시계 없음(쓸쓸하게). -24 LUFS
"""
import sys

import numpy as np

from nb.dsp import (SR, N, T, TAU, rng, mtof, lp, hp, bp, colored_noise, wrap, mix_into, pan, make_ir, modes,
                    env_points, env_exp, sine, white, write_wav, db2a, fade)
from nb.measure import integrated_lufs
from nb.music import Arr, guitar, ocarina, tri_bass, mallet, fm_bell, pad_voice, riser, tom, ep
from nb.fantasy import fiddle, horn, taiko, str_stac, frame_drum, cym_swell
from make_bgm import place_melody, render_loop, BUS_FX, OUT
from make_amb import periodic_lfo, circ, finalize, wetdry, creak

for _b, _fn in (("choir", lambda A: (lambda x: hp(lp(x, 3500, 2), 150, 2))),
                ("toll", lambda A: (lambda x: lp(x, 4500, 2))),
                ("ep", lambda A: (lambda x: hp(lp(x, 5000, 2), 120, 2))),
                ("perc", lambda A: (lambda x: lp(x, 6000, 2))),
                ("box", lambda A: (lambda x: hp(x, 300, 2))),
                ("lowstr", lambda A: (lambda x: lp(hp(x, 60, 2), 3000, 2)))):
    BUS_FX.setdefault(_b, _fn)


def sections(sect):
    prog, names = [], []
    for name, chords in sect:
        prog += chords
        names += [name] * len(chords)
    first = {}
    for i, (name, _) in enumerate(sect):
        first.setdefault(name, sum(len(c) for _, c in sect[:i]))
    return prog, names, first


def big_bell(f, seed, dur=5.0):
    """church-like bell (hum, prime, minor third, fifth, nominal ...), like make_amb.clock_tower"""
    ratios = [0.5, 1.0, 1.19, 1.5, 2.0, 2.52, 3.0]
    amps = [0.6, 1.0, 0.5, 0.35, 0.45, 0.2, 0.12]
    taus = [3.0, 2.0, 1.4, 1.0, 0.9, 0.5, 0.35]
    return lp(modes(N(dur), [f * q for q in ratios], amps, taus, seed=seed, attack=0.002, detune=0.0015), 3500, 2)


# =============================================================================================== red tree
RT_SECT = [("I", ["Am9", "Fmaj7", "Am9", "Fmaj7"]),
           ("A", ["Am9", "Fmaj7", "C", "G/B", "Am9", "Fmaj7", "Dm7", "E"]),
           ("B", ["F", "G", "Em7", "Am", "F", "G", "Esus", "E"]),
           ("A2", ["Am9", "Fmaj7", "C", "G/B", "Am9", "Fmaj7", "Dm7", "E"]),
           ("C", ["Am9", "Fmaj7", "Am9", "Fmaj7", "Dm7", "Fmaj7", "Esus", "E"]),
           ("T", ["Am9", "Fmaj7", "Dm7", "Esus"])]
RT_V = {"Am9": [45, 52, 57, 60, 64, 71], "Fmaj7": [41, 48, 53, 57, 60, 64], "C": [36, 43, 52, 55, 60, 64],
        "G/B": [35, 43, 50, 55, 59, 62], "Dm7": [38, 45, 50, 53, 57, 60], "E": [40, 47, 52, 56, 59, 64],
        "Esus": [40, 47, 52, 57, 59, 64], "F": [41, 48, 53, 57, 60, 65], "G": [43, 50, 55, 59, 62, 67],
        "Em7": [40, 47, 50, 55, 59, 62], "Am": [45, 52, 57, 60, 64, 69]}
MEL_RT_A = [[(0, 1, 76), (1, 1, 72), (2, 1, 71)], [(0, 2, 72), (2, 1, 69)], [(0, 1, 67), (1, 1, 72), (2, 1, 76)],
            [(0, 3, 74)], [(0, 1, 76), (1, 1, 81), (2, 1, 79)], [(0, 2, 77), (2, 1, 76)],
            [(0, 1, 74), (1, 1, 72), (2, 1, 69)], [(0, 2, 71), (2, 1, 68)]]
MEL_RT_B = [[(0, 2, 69), (2, 1, 72)], [(0, 2, 71), (2, 1, 74)], [(0, 1, 74), (1, 1, 71), (2, 1, 67)], [(0, 3, 69)],
            [(0, 1, 72), (1, 1, 76), (2, 1, 77)], [(0, 2, 79), (2, 1, 74)], [(0, 2, 76), (2, 1, 74)], [(0, 3, 68)]]
LEAF = [(0, 1, 88), (1, 1, 84), (2, 1, 81)]  # the falling red leaf: E6 C6 A5


def bgm_red_tree():
    A = Arr(84, 40, beats_per_bar=3, seed=301)
    r = rng(302)
    prog, sect, first = sections(RT_SECT)
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 3
        v = RT_V[ch]
        pat = [0, 2, 3, 4, 3, 2] if sc not in ("C", "T") else [0, 3, 4]
        step = 0.5 if sc not in ("C", "T") else 1.0
        for k, idx in enumerate(pat):
            A.add("harp", guitar(float(mtof(v[idx])), A.sec(2.0), 0.46 * (1.0 if k == 0 else 0.7) * (1 + 0.05 * r.normal()),
                                 seed=3000 + bar * 8 + k, t60=2.4, bright=0.32), b0 + step * k, 1.0, -0.3 + 0.1 * idx,
                  jitter_ms=7, send={"hall": 0.35})
        lvl = {"I": 0.05, "A": 0.07, "B": 0.09, "A2": 0.08, "C": 0.06, "T": 0.05}[sc]
        A.add("pad", pad_voice([float(mtof(m)) for m in v[2:]], A.sec(3.0), cutoff=1100, attack=0.9, release=1.3,
                               seed=bar, level=lvl), b0, 1.0, send={"hall": 0.45})
        if sc != "I":
            A.add("bass", tri_bass(float(mtof(v[0])), A.sec(2.8), 0.5, sub=0.8), b0, 1.0, 0.0)
        if sc == "A2":  # very soft heartbeat
            A.add("perc", tom(70.0, 0.35, 0.25), b0, 1.0, 0.0, send={"hall": 0.2})
            A.add("perc", tom(70.0, 0.22, 0.25), b0 + 0.5, 1.0, 0.0, send={"hall": 0.2})
    place_melody(A, "flute", MEL_RT_A, first["A"], ocarina, {"hall": 0.45, "echo": 0.25}, 1.0, 0.1)
    place_melody(A, "fiddle", MEL_RT_B, first["B"], fiddle, {"hall": 0.4}, 1.0, -0.1, legato_glide=True, octave=-12)
    place_melody(A, "flute", MEL_RT_A, first["A2"], ocarina, {"hall": 0.45, "echo": 0.25}, 0.9, 0.1)
    place_melody(A, "fiddle", [bar_[:1] for bar_ in MEL_RT_A], first["A2"], fiddle, {"hall": 0.4}, 0.7, -0.2,
                 legato_glide=True, octave=-12)
    leaf = lambda f, d, v: fm_bell(f, d, v * 0.5, 3.5, 1.0, 1.3)  # noqa: E731
    for k in range(0, 8, 2):
        place_melody(A, "bells", [LEAF], first["C"] + k, leaf, {"hall": 0.5, "echo": 0.35}, 1.0 - 0.1 * k / 2, 0.3 - 0.2 * k / 2)
    # deja vu: the dream's reversed bells (A5 / Eb6), once
    for f, p, bt in ((880.0, -0.4, 0.0), (1244.5, 0.4, 1.5)):
        b = fm_bell(f, 3.0, 0.7, 3.5, 1.2, 1.6)[:N(2.2)][::-1]
        A.add("bells", np.stack([fade(b, 0.05, 0.02)] * 2) * np.array([[1 - p], [1 + p]]) * 0.5,
              A.pos(first["C"] + 4, bt), 0.5, swing=False, send={"hall": 0.6})
    levels = {"harp": -22.5, "pad": -26.5, "bass": -26.0, "flute": -22.0, "fiddle": -22.5, "bells": -24.5, "perc": -31.0}
    return render_loop(A, "bgm_red_tree", levels, target=-19.0)


# =============================================================================================== ruin inner
RI_SECT = [("A", ["Dm9", "Dm9", "Em7/D", "Em7/D", "Bbmaj7/D", "Bbmaj7/D", "C/D", "C/D"]),
           ("B", ["Dm9", "Dm9", "Gm9/D", "Gm9/D", "Bbmaj7/D", "Bbmaj7/D", "A7sus/D", "A7/D"]),
           ("C", ["Dm9", "Dm9", "C/D", "C/D", "Bbmaj7/D", "Bbmaj7/D", "A7sus/D", "A7sus/D"])]
RI_PAD = {"Dm9": [53, 57, 60, 64], "Em7/D": [52, 55, 59, 62], "Bbmaj7/D": [53, 57, 58, 62], "C/D": [52, 55, 60, 64],
          "Gm9/D": [53, 55, 58, 62], "A7sus/D": [52, 55, 57, 62], "A7/D": [52, 55, 57, 61]}
RI_ARP = {"Dm9": [62, 64, 69, 72], "Em7/D": [62, 64, 67, 71], "Bbmaj7/D": [62, 65, 69, 70], "C/D": [62, 64, 67, 72],
          "Gm9/D": [62, 65, 67, 70], "A7sus/D": [62, 64, 67, 69], "A7/D": [61, 64, 67, 69]}
MEL_RI_B = [[(0, 2, 74), (2, 2, 76)], [(0, 3, 77), (3, 1, 76)], [(0, 2, 74), (2, 2, 70)], [(0, 4, 69)],
            [(0, 2, 74), (2, 2, 77)], [(0, 3, 81), (3, 1, 79)], [(0, 2, 76), (2, 2, 74)], [(0, 4, 73)]]
RUNE = [(0, 1, 81), (1.5, 1, 88), (3, 1, 86)]  # A5 E6 D6, blue sparks


def bgm_ruin_inner():
    A = Arr(60, 24, seed=311)
    r = rng(312)
    prog, sect, first = sections(RI_SECT)
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        A.add("pad", pad_voice([float(mtof(m)) for m in RI_PAD[ch]], A.sec(4.0), cutoff=800, attack=1.6, release=2.0,
                               seed=bar, level=0.08), b0, 1.0, send={"hall": 0.6})
        if bar % 2 == 0:  # D pedal: low drone, two bars long
            A.add("bass", tri_bass(float(mtof(38)), A.sec(7.8), 0.45, sub=1.0, lpf=600.0), b0, 1.0, 0.0)
            A.add("choir", pad_voice([float(mtof(50)), float(mtof(57))], A.sec(7.6), cutoff=500, attack=2.5, release=2.5,
                                     seed=400 + bar, level=0.1), b0, 1.0, send={"hall": 0.5})
            arp = RI_ARP[ch]
            for k, m in enumerate(arp):  # slow rising water-like harp
                A.add("harp", guitar(float(mtof(m)), A.sec(3.0), 0.38 * (1 + 0.05 * r.normal()), seed=3100 + bar * 4 + k,
                                     t60=3.2, bright=0.3), b0 + 0.75 * k, 1.0, -0.5 + 0.33 * k, jitter_ms=8,
                      send={"hall": 0.55, "echo": 0.2})
        if bar % 4 == 2:  # high rune bells
            place_melody(A, "bells", [RUNE], bar, lambda f, d, v: fm_bell(f, d, v * 0.45, 3.47, 0.9, 1.8),
                         {"hall": 0.6, "echo": 0.45}, 1.0, 0.35 if bar % 8 == 2 else -0.35)
        if sc == "C" and bar % 2 == 1:  # drip-like mallet
            A.add("box", mallet(float(mtof(86 if bar % 4 == 1 else 84)), 0.5, 0.45, 0.4), b0 + 2.5, 1.0, 0.4,
                  send={"hall": 0.6, "echo": 0.3})
    place_melody(A, "flute", MEL_RI_B, first["B"], ocarina, {"hall": 0.6, "echo": 0.4}, 1.0, -0.15)
    levels = {"pad": -25.5, "bass": -26.0, "choir": -27.5, "harp": -23.5, "bells": -25.0, "flute": -23.0, "box": -29.0}
    return render_loop(A, "bgm_ruin_inner", levels, target=-20.0)


# =============================================================================================== statue
ST_SECT = [("I", ["Em", "Em", "F", "Em"]),
           ("A", ["Em", "C", "Am", "B7", "Em", "C", "F", "B7"]),
           ("B", ["Am", "Em", "F", "C", "Am", "Em", "F", "B7"]),
           ("C", ["Em", "F", "Em", "F", "G", "F", "B7", "B7"]),
           ("D", ["Em", "C", "F", "B7"])]
ST_ROOT = {"Em": 40, "C": 36, "Am": 45, "B7": 35, "F": 41, "G": 43}
ST_CH = {"Em": [52, 55, 59, 64], "C": [52, 55, 60, 64], "Am": [52, 57, 60, 64], "B7": [51, 54, 57, 59],
         "F": [53, 57, 60, 65], "G": [50, 55, 59, 62]}
MEL_ST_A = [[(0, 3, 71), (3, 1, 67)], [(0, 2, 72), (2, 2, 67)], [(0, 2, 69), (2, 1, 72), (3, 1, 76)], [(0, 4, 75)],
            [(0, 3, 76), (3, 1, 71)], [(0, 2, 72), (2, 2, 76)], [(0, 2, 77), (2, 2, 72)], [(0, 2, 71), (2, 2, 75)]]
MEL_ST_B = [[(0, 2, 76), (2, 2, 81)], [(0, 3, 79), (3, 1, 78)], [(0, 2, 77), (2, 2, 81)], [(0, 4, 79)],
            [(0, 2, 84), (2, 2, 81)], [(0, 2, 83), (2, 2, 79)], [(0, 2, 81), (2, 1, 77), (3, 1, 72)], [(0, 2, 78), (2, 2, 75)]]


def bgm_statue():
    A = Arr(98, 32, seed=321)
    prog, sect, first = sections(ST_SECT)
    hall, room = {"hall": 0.3}, {"room": 0.25}
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        root = ST_ROOT[ch]
        tr = root + 12 if root < 40 else root
        # 3+3+2 stone march: taiko on 0, 1.5, 3 (+ a lighter one on 3.5 outside C)
        for bb, v in ((0, 1.0), (1.5, 0.8), (3, 0.9)) + (((3.5, 0.45),) if sc not in ("I", "C") else ()):
            A.add("drums", taiko(v, float(mtof(tr if bb in (0, 3) else tr + 7)), 0.42, seed=bar * 8 + int(bb * 2)), b0 + bb,
                  1.0, 0.0, jitter_ms=2, send=room)
        if sc in ("A", "B", "D"):  # stone clack on 2 and 4
            for bb in (1, 3):
                A.add("perc", frame_drum(0.5, seed=bar * 2 + bb, decay=0.05, f=float(mtof(root + 24))), b0 + bb, 1.0, 0.15,
                      send=room)
        # low string ostinato (8ths, root / root / fifth / octave), tremolo-16ths in the breakdown
        if sc != "I":
            pat = [0, 0, 7, 0, 12, 0, 7, 0] if sc != "C" else [0] * 16
            stp = 0.5 if sc != "C" else 0.25
            for k, iv in enumerate(pat):
                acc = 1.0 if k in ((0, 3, 6) if sc != "C" else (0, 8)) else 0.6
                A.add("lowstr", str_stac(float(mtof(root + 12 + iv)), A.sec(stp * 0.9), (0.75 if sc != "C" else 0.45) * acc,
                                         seed=bar * 31 + k, bright=0.9), b0 + stp * k, 1.0, -0.25 if k % 2 else 0.25,
                      jitter_ms=2, send={"hall": 0.15})
        A.add("bass", tri_bass(float(mtof(root)), A.sec(3.8), 0.75, sub=0.9), b0, 1.0, 0.0)
        A.add("choir", pad_voice([float(mtof(m)) for m in ST_CH[ch]], A.sec(4.0),
                                 cutoff={"I": 700, "A": 900, "B": 1300, "C": 800, "D": 1100}[sc], attack=0.8, release=1.2,
                                 seed=bar, level={"I": 0.08, "A": 0.07, "B": 0.1, "C": 0.09, "D": 0.09}[sc]), b0, 1.0,
              send={"hall": 0.45})
        if (sc in ("I", "C") and bar % 2 == 0) or (sc == "B" and bar % 2 == 0):  # solemn bell toll on the chord's root
            A.add("toll", np.stack([big_bell(float(mtof(root + 12)), 700 + bar)] * 2), b0, 0.8, swing=False,
                  send={"hall": 0.5})
        if sc in ("B", "D"):  # horn chords under the fiddle
            for k, m in enumerate(ST_CH[ch][:3]):
                A.add("horn", horn(float(mtof(m)), A.sec(3.6), 0.5, seed=bar * 4 + k, bright=0.9), b0, 1.0, -0.2 + 0.2 * k,
                      send=hall)
    place_melody(A, "lead", MEL_ST_A, first["A"], lambda f, d, v: horn(f, d, v, bright=1.0), {"hall": 0.35}, 1.0, -0.05,
                 octave=-12)
    place_melody(A, "lead", MEL_ST_A, first["A"], lambda f, d, v: horn(f, d, v * 0.7, bright=0.9), {"hall": 0.35}, 0.6, 0.15,
                 octave=-24)
    place_melody(A, "fiddle", MEL_ST_B, first["B"], fiddle, {"hall": 0.35}, 1.0, 0.15, legato_glide=True)
    place_melody(A, "lead", MEL_ST_A[:4], first["D"], lambda f, d, v: horn(f, d, v, bright=1.0), {"hall": 0.35}, 1.0, -0.05,
                 octave=-12)
    A.add("fx", np.stack([riser(A.sec(8.0), 200, 2500, seed=31)] * 2) * 0.7, A.pos(first["C"] + 6), 1.0, swing=False,
          send={"hall": 0.3})
    for tgt in (first["A"], first["B"], first["D"]):
        A.add("fx", cym_swell(A.sec(2.0), seed=tgt + 30), A.pos(tgt) - 2, 1.0, swing=False, send={"hall": 0.3})
    levels = {"drums": -21.0, "perc": -29.0, "lowstr": -23.0, "bass": -23.0, "choir": -25.0, "toll": -25.5, "horn": -25.0,
              "lead": -21.0, "fiddle": -21.5, "fx": -31.0}
    return render_loop(A, "bgm_statue", levels, target=-17.0)


BUS_FX.setdefault("lead", lambda A: (lambda x: hp(x, 120, 2)))


# =============================================================================================== altar
AL_SECT = [("A", ["Bm7", "Gmaj7", "D/F#", "Asus", "Bm7", "Gmaj7", "Em7", "A7"]),
           ("B", ["Bm7", "Gmaj7", "Em7", "Asus", "Bm7", "F#m7", "Em7", "A7"]),
           ("C", ["Gmaj7", "A", "F#m7", "Bm7", "Em7", "A/C#", "Dmaj7", "Asus"])]
AL_V = {"Bm7": [35, 42, 50, 54, 57, 62], "Gmaj7": [43, 50, 54, 57, 59, 66], "D/F#": [42, 50, 54, 57, 62, 66],
        "Asus": [45, 52, 57, 62, 64, 69], "Em7": [40, 47, 50, 55, 59, 62], "A7": [45, 52, 55, 61, 64, 67],
        "F#m7": [42, 49, 52, 57, 61, 64], "A": [45, 52, 57, 61, 64, 69], "A/C#": [49, 52, 57, 61, 64, 69],
        "Dmaj7": [38, 45, 49, 54, 57, 61]}
MEL_HOME = [  # bgm_home MEL_H1 (the music box of Riet's home), played slowly over sadder chords
    [(0, 1.5, 81), (1.5, 0.5, 78), (2, 2, 76)], [(0, 2, 74), (2, 1, 78), (3, 1, 81)], [(0, 3, 79), (3, 1, 78)],
    [(0, 4, 76)], [(0, 1.5, 81), (1.5, 0.5, 83), (2, 2, 85)], [(0, 2, 81), (2, 2, 76)],
    [(0, 1, 78), (1, 1, 79), (2, 2, 83)], [(0, 3, 79), (3, 1, 76)]]
MEL_AL_C = [[(0, 2, 74), (2, 1, 78), (3, 1, 79)], [(0, 3, 81), (3, 1, 76)], [(0, 2, 78), (2, 2, 76)], [(0, 4, 74)],
            [(0, 2, 79), (2, 1, 78), (3, 1, 76)], [(0, 2, 76), (2, 2, 73)], [(0, 3, 74), (3, 1, 78)], [(0, 4, 76)]]


def bgm_altar():
    A = Arr(63, 24, seed=331)
    r = rng(332)
    prog, sect, first = sections(AL_SECT)
    for bar, (ch, sc) in enumerate(zip(prog, sect)):
        b0 = bar * 4
        v = AL_V[ch]
        pat = [0, 2, 3, 4, 5, 4, 3, 2]
        for k, idx in enumerate(pat):
            A.add("harp", guitar(float(mtof(v[idx])), A.sec(2.4), 0.4 * (1.0 if k == 0 else 0.68) * (1 + 0.05 * r.normal()),
                                 seed=3300 + bar * 8 + k, t60=3.0, bright=0.3), b0 + 0.5 * k, 1.0, -0.35 + 0.12 * idx,
                  jitter_ms=7, send={"hall": 0.45})
        if sc in ("A", "C"):  # soft piano chord on 1 (and 3 in C)
            for bb in ((0,) if sc == "A" else (0, 2)):
                for k, m in enumerate(v[2:5]):
                    A.add("ep", ep(float(mtof(m)), A.sec(1.8), 0.4, release=0.6), b0 + bb + 0.02 * k, 1.0, -0.15 + 0.15 * k,
                          send={"hall": 0.5})
        lvl = {"A": 0.05, "B": 0.075, "C": 0.09}[sc]
        A.add("pad", pad_voice([float(mtof(m)) for m in v[2:]], A.sec(4.0), cutoff=1000 if sc != "C" else 1400, attack=1.2,
                               release=1.6, seed=bar, level=lvl), b0, 1.0, send={"hall": 0.55})
        if bar >= 2:
            A.add("bass", tri_bass(float(mtof(v[0])), A.sec(3.7), 0.45, sub=0.8), b0, 1.0, 0.0)
    box = lambda f, d, v: fm_bell(f, d, v * 0.55, 3.0, 0.8, 1.6)  # noqa: E731  music-box tine, longer ring
    place_melody(A, "box", MEL_HOME, first["B"], box, {"hall": 0.5, "echo": 0.25}, 1.0, 0.2)
    place_melody(A, "fiddle", MEL_AL_C, first["C"], fiddle, {"hall": 0.45}, 1.0, 0.1, legato_glide=True)
    place_melody(A, "box", [bar_[:1] for bar_ in MEL_HOME], first["C"], box, {"hall": 0.55, "echo": 0.3}, 0.5, -0.3,
                 octave=12)
    A.add("fx", cym_swell(A.sec(6.0), seed=41) * 0.7, A.pos(first["C"] + 6), 1.0, swing=False, send={"hall": 0.5})
    levels = {"harp": -23.0, "ep": -26.0, "pad": -26.0, "bass": -27.0, "box": -22.5, "fiddle": -22.0, "fx": -34.0}
    return render_loop(A, "bgm_altar", levels, target=-20.0)


# =============================================================================================== ambiences
def drip(f0, seed):
    """water drop 'plink': fast upward chirp + short ring"""
    n = N(0.12)
    t = T(n)
    f = f0 * (1 + 0.9 * (1 - np.exp(-t / 0.006)))
    y = np.sin(TAU * np.cumsum(f) / SR) * env_exp(n, 0.025, 0.0008)
    return y + 0.15 * bp(white(n, seed), 2000, 6000, 2) * env_exp(n, 0.002)


def amb_ruin(L_sec=60.0):
    L = N(L_sec)
    n_ext = L + N(10)
    gust = periodic_lfo(L, 61, kmax=10, slope=1.0)
    g = np.clip(0.5 + 0.4 * gust, 0.1, 1.0) ** 1.5

    def nst(seed, slope):
        a, b, c = (colored_noise(L, slope, seed + i) for i in range(3))
        return np.stack([0.75 * a + 0.45 * b, 0.75 * a + 0.45 * c])
    low = circ(nst(610, -4.0), lambda z: lp(hp(z, 35, 2), 220, 4)) * (0.6 + 0.4 * g)
    air = circ(nst(620, -2.0), lambda z: bp(z, 250, 1200, 2)) * g ** 1.8 * 0.5
    whistle = sum(circ(nst(630 + k, -1.0), lambda z, f=f: bp(bp(z, f * 0.96, f * 1.04, 2), f * 0.96, f * 1.04, 2)) * (g ** (2.5 + k)) * a
                  for k, (f, a) in enumerate([(620.0, 0.35), (930.0, 0.2)]))
    t = np.arange(L) / SR
    hum = (np.sin(TAU * 110.0 * t) + 0.5 * np.sin(TAU * (110.0 + 1 / L_sec * 3) * t)
           + 0.3 * np.sin(TAU * 165.0 * t)) * (0.5 + 0.5 * periodic_lfo(L, 640, kmax=4))
    bed = 0.55 * low + 0.6 * air + whistle + 0.03 * np.stack([hum, hum])

    ev = np.zeros((2, n_ext))
    cave = make_ir(rt60=3.4, predelay=0.03, stereo=True, seed=650, brightness=4500, hf_ratio=0.35)
    r = rng(660)
    for src, (f0, period, p, gn) in enumerate([(1180.0, 2.3, -0.45, 1.0), (1560.0, 3.7, 0.5, 0.7), (880.0, 5.9, 0.1, 0.5)]):
        tt = r.uniform(0.2, period)
        while tt < L_sec:
            x = drip(f0 * r.uniform(0.98, 1.02), src * 1000 + int(tt * 10))
            mix_into(ev, wetdry(pan(x, p), cave, 0.6, 1.0), N(tt), gn * r.uniform(0.6, 1.0))
            tt += period * r.uniform(0.85, 1.15)
    for st in (13.0, 41.5):  # a few pebbles settling far away
        for k in range(r.integers(3, 6)):
            m = N(0.05)
            x = modes(m, list(np.exp(r.uniform(np.log(1200), np.log(3500), 3))), [1, 0.6, 0.4], [0.008, 0.006, 0.004],
                      seed=int(st * 10) + k)
            mix_into(ev, wetdry(pan(x, r.uniform(-0.7, 0.7)), cave, 0.4, 1.0), N(st + 0.09 * k + r.uniform(0, 0.05)),
                     0.35 * r.uniform(0.4, 1.0))
    ev = wrap(ev, L)
    ev *= db2a((integrated_lufs(bed) - 3) - integrated_lufs(ev))
    y = circ(bed + ev, lambda z: lp(hp(z, 30, 2), 7000, 2))
    return finalize(y, -24.0)


def amb_red_tree(L_sec=60.0):
    L = N(L_sec)
    n_ext = L + N(10)
    gust = periodic_lfo(L, 71, kmax=12, slope=0.9)
    flutter = periodic_lfo(L, 72, kmax=60, slope=0.6, kmin=12)
    g = np.clip(0.45 + 0.35 * gust, 0.1, 1.0) ** 1.4

    def nst(seed, slope):
        a, b, c = (colored_noise(L, slope, seed + i) for i in range(3))
        return np.stack([0.75 * a + 0.45 * b, 0.75 * a + 0.45 * c])
    low = circ(nst(710, -4.0), lambda z: lp(hp(z, 40, 2), 240, 4)) * (0.6 + 0.4 * g)
    leaves = circ(nst(720, -2.0), lambda z: bp(z, 800, 3600, 2)) * g ** 1.6 * (0.75 + 0.25 * flutter)
    hiss = circ(nst(730, -1.5), lambda z: bp(z, 2500, 5500, 2)) * g ** 2.2 * 0.4
    bed = 0.5 * low + 0.5 * leaves + 0.07 * hiss

    ev = np.zeros((2, n_ext))
    near = make_ir(rt60=1.0, predelay=0.02, stereo=True, seed=750, brightness=5000, hf_ratio=0.4)
    far = make_ir(rt60=2.6, predelay=0.04, stereo=True, seed=751, brightness=3000, hf_ratio=0.3)
    r = rng(760)
    gm = 0.5 + 0.5 * gust  # rustle bursts when the gust is up
    tt = 0.0
    while tt < L_sec:
        m = N(r.uniform(0.005, 0.03))
        lo = float(np.exp(r.uniform(np.log(1200), np.log(3200))))
        x = bp(white(m, int(tt * 1e4) + 7), lo, lo * 2.2, 2) * np.hanning(m) * r.uniform(0.3, 1.0)
        mix_into(ev, pan(x, r.uniform(-0.8, 0.8)), N(tt), 0.5)
        tt += r.exponential(1.0 / (4 + 60 * gm[min(L - 1, N(tt))] ** 3))
    for st, f0, d, p in [(9.5, 150, 2.2, -0.4), (37.0, 120, 2.8, 0.45)]:  # the great tree's slow creaks
        y = pan(creak(770 + int(st), f0, d), p)
        mix_into(ev, wetdry(y, far, 1.0, 0.8), N(st), 0.3)
    for st in (5.0, 21.0, 33.5, 52.0):  # a single leaf landing nearby: a few tiny crinkles
        for k in range(5):
            m = N(r.uniform(0.006, 0.02))
            x = bp(white(m, int(st * 100) + k), 2200, 5000, 2) * np.hanning(m)
            mix_into(ev, wetdry(pan(x, 0.2), near, 1.0, 0.3), N(st + 0.035 * k + r.uniform(0, 0.02)), 0.5)
    ev = wrap(ev, L)
    ev *= db2a((integrated_lufs(bed) - 5) - integrated_lufs(ev))
    y = circ(bed + ev, lambda z: lp(hp(z, 30, 2), 7000, 2))
    return finalize(y, -24.0)


def write_amb(name, fn):
    OUT.mkdir(parents=True, exist_ok=True)
    y = fn()
    write_wav(OUT / f"{name}.wav", y, seed=5)
    print(f"{name}: {y.shape[-1] / SR:.3f}s")


if __name__ == "__main__":
    which = sys.argv[1:] or ["red", "inner", "statue", "altar", "amb_ruin", "amb_tree"]
    if "red" in which:
        bgm_red_tree()
    if "inner" in which:
        bgm_ruin_inner()
    if "statue" in which:
        bgm_statue()
    if "altar" in which:
        bgm_altar()
    if "amb_ruin" in which:
        write_amb("amb_ruin", amb_ruin)
    if "amb_tree" in which:
        write_amb("amb_red_tree", amb_red_tree)
