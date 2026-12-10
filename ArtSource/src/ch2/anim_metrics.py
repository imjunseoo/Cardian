"""Animation smoothness measures for first-pass sprites (2026-12-09, from the INARI study note
C:/Users/imjun/InariStudy/analysis/05_도트_화풍_애니_학습노트_Cardian적용.md — numbers and principles only; no INARI
art is read or used here). Same definitions as InariStudy/tools/compare_cardian_anim.py, on index images
(-1 = transparent) as used by px.py.
    changed(a, b)         changed pixels / union of the two silhouettes   (0 = same picture, 1 = all different)
    rigid_residual(a, b)  what is left of `changed` after the best whole-body shift of +-2 px
    whole_shift_share     1 - residual / changed: how much of the change is "the whole body moved as one lump"
Targets for a new character (note, section 4 / 8):
    a seam that must match (tag A's last frame -> tag B's frame k) = 0 (pixel copy) or <= B's mean step
    loops: every step <= 0.2 (aim 0.15), whole_shift_share <= 0.20, seam <= mean step, unique pictures >= 2/3 of frames
    colours per frame <= 20
Use: report(tags, links) with tags = {name: ([index frames], ms or [ms])} and links = [("slash", "stance", 0), ...]
(from tag, to tag, 0-based frame of the target the end must match)."""
import numpy as np


def changed(a, b):
    ma, mb = a >= 0, b >= 0
    u = ma | mb
    d = (ma != mb) | (ma & mb & (a != b))
    return float(d.sum()) / max(1, int(u.sum()))


def rigid_residual(a, b, r=2):
    best = 9.0
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            sh = np.roll(np.roll(a, dy, 0), dx, 1)
            best = min(best, changed(sh, b))
    return best


def tag_stats(frames, loop=False):
    n = len(frames)
    pairs = [(frames[i], frames[i + 1]) for i in range(n - 1)] + ([(frames[-1], frames[0])] if loop and n > 1 else [])
    steps = [changed(a, b) for a, b in pairs]
    resid = [rigid_residual(a, b) for a, b in pairs]
    tot = sum(steps)
    uniq = len({f.tobytes() for f in frames})
    cols = max(len(np.unique(f[f >= 0])) for f in frames)
    return {"frames": n, "unique": uniq, "step_max": max(steps) if steps else 0.0,
            "step_mean": float(np.mean(steps)) if steps else 0.0,
            "whole_shift_share": (1 - sum(resid) / tot) if tot > 0 else 0.0,
            "seam": changed(frames[-1], frames[0]) if n > 1 else 0.0, "colours_max": int(cols)}


def report(tags, links=(), loops=()):
    """prints one line per tag and per link; returns the list of things over target"""
    bad = []
    st = {}
    for name, (frames, _ms) in tags.items():
        s = tag_stats(frames, loop=name in loops)
        st[name] = s
        flags = []
        if name in loops:
            if s["step_max"] > 0.2: flags.append(f"step {s['step_max']:.2f} > 0.2")
            if s["whole_shift_share"] > 0.2: flags.append(f"whole-body shift {s['whole_shift_share']:.0%} > 20%")
            if s["unique"] * 3 < s["frames"] * 2: flags.append(f"only {s['unique']} unique of {s['frames']}")
            if s["seam"] > s["step_mean"] + 1e-9: flags.append(f"loop seam {s['seam']:.2f} > mean step {s['step_mean']:.2f}")
        if s["colours_max"] > 20: flags.append(f"{s['colours_max']} colours")
        print(f"{name:14s} {s['frames']}f uniq {s['unique']} step mean {s['step_mean']:.2f} max {s['step_max']:.2f} "
              f"whole {s['whole_shift_share']:.0%} seam {s['seam']:.2f} col {s['colours_max']}" + ("   !! " + "; ".join(flags) if flags else ""))
        bad += [(name, f) for f in flags]
    for a, b, k in links:
        v = changed(tags[a][0][-1], tags[b][0][k])
        lim = st[b]["step_mean"]
        ok = v <= lim + 1e-9
        print(f"  link {a} -> {b}[{k + 1}]: {v:.2f} (target <= {lim:.2f})" + ("" if ok else "   !! seam"))
        if not ok:
            bad.append((f"{a}->{b}", f"seam {v:.2f}"))
    return bad
