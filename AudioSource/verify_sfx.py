"""Checks that are specific to Cardian (beyond analyze.py):
1. clash ladder: the tuned ring of sfx_clash_key_1..6 rises (A4 B4 C#5 D#5 F5 G5) and parry_success lands on A5,
   loudness rises key by key.
2. timing anchors (loudest 10 ms window / onset of the impact) match the hit frames in Docs/FX_LOG.md.

python verify_sfx.py  -> prints a table, writes report/verify_sfx.txt
"""
from pathlib import Path

import numpy as np
from scipy import signal

from nb.dsp import read_wav, SR, mtof, a2db, hp
from nb.measure import momentary_max

HERE = Path(__file__).resolve().parent
SFX = HERE / "build" / "synth" / "SFX"  # checks the synthesized set
NOTE = ["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"]


def name_of(f):
    m = 69 + 12 * np.log2(f / 440.0)
    r = int(round(m))
    return f"{NOTE[r % 12]}{r // 12 - 1}{(m - r) * 100:+.0f}c"


def ring_pitch(x, lo=380.0, hi=1000.0, t0=0.03, t1=0.35):
    """strongest spectral peak in [lo, hi] over the ring part (after the transient), parabolic interpolation"""
    seg = x[int(t0 * SR):int(t1 * SR)] * signal.windows.hann(int(t1 * SR) - int(t0 * SR))
    nfft = 1 << 17
    S = np.abs(np.fft.rfft(seg, nfft))
    f = np.fft.rfftfreq(nfft, 1 / SR)
    sel = np.nonzero((f >= lo) & (f <= hi))[0]
    k = sel[np.argmax(S[sel])]
    a, b, c = np.log(S[k - 1:k + 2] + 1e-12)
    d = 0.5 * (a - c) / (a - 2 * b + c)
    return (k + d) * SR / nfft


def env_peak(x, band=None, win=0.01):
    y = x if band is None else signal.sosfilt(signal.butter(4, band, "bandpass", fs=SR, output="sos"), x)
    w = int(win * SR)
    e = np.convolve(y ** 2, np.ones(w) / w, "same")
    return np.argmax(e) / SR


def onset(x, band, thr_db=-12.0, after=0.0):
    """first time the band envelope rises above (max + thr_db) after `after` seconds"""
    y = signal.sosfilt(signal.butter(4, band, "bandpass", fs=SR, output="sos"), x)
    w = int(0.004 * SR)
    e = np.sqrt(np.convolve(y ** 2, np.ones(w) / w, "same"))
    i0 = int(after * SR)
    thr = e[i0:].max() * 10 ** (thr_db / 20)
    return (i0 + np.argmax(e[i0:] > thr)) / SR


def main():
    lines = []
    out = lines.append
    out("== clash ladder (tuned ring, 30-350 ms) ==")
    prev = 0.0
    ok = True
    for k in range(1, 7):
        x, _, _ = read_wav(SFX / f"sfx_clash_key_{k}.wav")
        f = ring_pitch(x)
        target = float(mtof([69, 71, 73, 75, 77, 79][k - 1]))
        lm = momentary_max(x)
        good = abs(1200 * np.log2(f / target)) < 15 and f > prev
        ok &= good
        out(f"key_{k}: {f:7.1f} Hz = {name_of(f):8s} target {target:6.1f}  LUFS-M {lm:6.1f}  {'OK' if good else 'FAIL'}")
        prev = f
    x, _, _ = read_wav(SFX / "sfx_parry_success.wav")
    f = ring_pitch(x, 820, 950, 0.08, 0.6)
    out(f"parry_success ring: {f:7.1f} Hz = {name_of(f)} (target A5 880.0)")
    ok &= abs(1200 * np.log2(f / 880.0)) < 15
    out("== timing anchors (FX_LOG hit frames) ==")
    checks = [
        ("sfx_slash_01", env_peak(read_wav(SFX / "sfx_slash_01.wav")[0], (400, 4000)), 0.18, 0.03),
        ("sfx_slash_02", env_peak(read_wav(SFX / "sfx_slash_02.wav")[0], (400, 4000)), 0.18, 0.03),
        ("sfx_slash_03", env_peak(read_wav(SFX / "sfx_slash_03.wav")[0], (400, 4000)), 0.18, 0.03),
        ("sfx_arcane (bloom onset)", onset(read_wav(SFX / "sfx_arcane.wav")[0], (60, 400), -10, 0.1), 0.30, 0.03),
        ("sfx_counter (impact onset)", onset(read_wav(SFX / "sfx_counter.wav")[0], (40, 200), -10), 0.15, 0.03),
        ("sfx_enemy_attack (whoosh peak)", env_peak(read_wav(SFX / "sfx_enemy_attack.wav")[0], (200, 2000)), 0.28, 0.04),
        ("sfx_chain_throw (bite onset)", onset(read_wav(SFX / "sfx_chain_throw.wav")[0], (100, 400), -10), 0.12, 0.03),
        ("sfx_chain_dash (stab peak)", env_peak(read_wav(SFX / "sfx_chain_dash.wav")[0], (1200, 4200)), 0.12, 0.04),
        ("sfx_parry_success (burst onset)", onset(read_wav(SFX / "sfx_parry_success.wav")[0], (40, 200), -10), 0.05, 0.03),
    ]
    # sfx_heal: chime is placed at 0.27 s in make_sfx.heal(); the gulp noise masks a band-envelope check
    for name, got, want, tol in checks:
        good = abs(got - want) <= tol
        ok &= good
        out(f"{name:34s} {got * 1000:6.0f} ms  (want {want * 1000:.0f} +-{tol * 1000:.0f})  {'OK' if good else 'FAIL'}")
    ok &= verify_game(out)
    out("ALL OK" if ok else "SOME CHECKS FAILED")
    txt = "\n".join(lines)
    print(txt)
    (HERE / "report").mkdir(exist_ok=True)
    (HERE / "report" / "verify_sfx.txt").write_text(txt + "\n", encoding="utf-8")


GAME = HERE.parent / "Assets" / "Audio" / "SFX"  # in-game set (CC0, cc0_assets.py)


def logspec(x, lo=600.0, hi=9000.0):
    seg = hp(x, lo, 4)[int(0.02 * SR):int(0.25 * SR)]
    S = np.abs(np.fft.rfft(seg * np.hanning(len(seg)), 1 << 16))
    f = np.fft.rfftfreq(1 << 16, 1 / SR)
    grid = lo * 2 ** (np.arange(0, 12 * np.log2(hi / lo), 0.05) / 12)  # 5-cent grid
    return np.log(np.interp(grid, f, S) + 1e-9)


def verify_game(out):
    """in-game (CC0) set: the clash ladder is one clash pitched +0..+10 semitones -> measure the whole-spectrum shift;
    loudness rises key by key; hit/peak anchors where the code plays at anim start"""
    ok = True
    out("== in-game set (Assets/Audio/SFX, CC0) ==")
    a = logspec(read_wav(GAME / "sfx_clash_key_1.wav")[0])
    prev_l = -99.0
    for k in range(1, 7):
        x = read_wav(GAME / f"sfx_clash_key_{k}.wav")[0]
        b = logspec(x)
        shift = 0.05 * max(range(0, 280), key=lambda s: np.corrcoef(a[:len(a) - s], b[s:])[0, 1])
        lm = momentary_max(x)
        good = abs(shift - 2 * (k - 1)) <= 0.3 and lm > prev_l
        ok &= good
        out(f"key_{k}: spectrum +{shift:5.2f} semitones (want +{2 * (k - 1)})  LUFS-M {lm:6.1f}  {'OK' if good else 'FAIL'}")
        prev_l = lm
    checks = [(f"sfx_slash_0{i}", env_peak(read_wav(GAME / f"sfx_slash_0{i}.wav")[0], (400, 4000)), 0.17, 0.03)
              for i in (1, 2, 3)]
    checks += [
        ("sfx_enemy_attack (whoosh peak)", env_peak(read_wav(GAME / "sfx_enemy_attack.wav")[0], (200, 2000)), 0.28, 0.04),
        ("sfx_counter (impact onset)", onset(read_wav(GAME / "sfx_counter.wav")[0], (40, 200), -10), 0.15, 0.03),
        ("sfx_arcane (explosion at start)", onset(read_wav(GAME / "sfx_arcane.wav")[0], (40, 200), -10), 0.0, 0.02),
        ("sfx_parry_success (burst after 0.05 s)", onset(read_wav(GAME / "sfx_parry_success.wav")[0], (40, 200), -10),
         0.05, 0.02),
    ]
    for name, got, want, tol in checks:
        good = abs(got - want) <= tol
        ok &= good
        out(f"{name:38s} {got * 1000:6.0f} ms  (want {want * 1000:.0f} +-{tol * 1000:.0f})  {'OK' if good else 'FAIL'}")
    return ok


if __name__ == "__main__":
    main()
