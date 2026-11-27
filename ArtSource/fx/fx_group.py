"""fx_group.py - group battle (enemies 1~3) and field FX (main request, 2026-11-25).

fx_death_quick  32x32  play 5x50            one enemy of a group falls (fx_death compressed, same PixelLab render)
fx_target       48x16  play / play_s / play_l  9x40   cyan lock-on ring at the new target's feet (normal / small / big)
fx_field_dust   16x8   step 4x80 / stop 5x60  field (iso 32px tiles) footstep puff and stop puff, no direction

Run: python ArtSource/fx/fx_group.py [death_quick|target|field_dust ...]
"""
import math
import sys

import numpy as np

import fxkit as fx
from fxkit import blank, P, Asset
from fx_core import finish


# ============================================================== fx_death_quick 32x32 play 5x50
def death_quick():
    import plab
    src = plab.frames("death")
    fr = [plab.fit(src[i - 1], 32, 32) for i in (1, 3, 5, 7, 8)]
    plab.build("fx_death_quick", 32, 32, [("play", fr, 50)])
    return fr


# ============================================================== fx_target 48x16 9x40 (3 sizes)
def ell_quadrant(rx, ry):
    """integer offsets (dx, dy >= 0) of a 1px ellipse outline, rx/ry = half size in pixels."""
    pts = set()
    for i in range(0, 181):
        t = math.radians(i / 2)
        pts.add((int(round((rx - 0.6) * math.cos(t))), int(round((ry - 0.6) * math.sin(t)))))
    return pts


def ellipse(f, rx, ry, back, front, dash=None, phase=0):
    """centred on the canvas pivot (24, 8) symmetric; upper (back) arc and lower (front) arc colours."""
    q = sorted(ell_quadrant(rx, ry))
    for j, (dx, dy) in enumerate(q):
        if dash and (j + phase) % dash[0] >= dash[1]:
            continue
        for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            x = 24 + dx if sx > 0 else 23 - dx
            y = 8 + dy if sy > 0 else 7 - dy
            P(f, x, y, front if sy > 0 else back)


def chevrons(f, rx, gap, key):
    """small inward arrows at both ends of the ring (lock-on)."""
    for side in (1, -1):
        x0 = (24 + rx + gap) if side > 0 else (23 - rx - gap)   # arrow tip, pointing inward
        for x, y in ((x0, 7), (x0, 8), (x0 + side, 6), (x0 + side, 9)):
            P(f, x, y, key)


def target_tag(rx, ry):
    fr = []
    steps = [  # (scale, back, front, dash, chevron gap)
        (1.5, "A", "B", (3, 2), 3),
        (1.25, "B", "C", (4, 3), 2),
        (1.0, "C", "W", None, 1),
        (1.0, "B", "C", None, None),
        (1.0, "B", "C", None, None),
        (1.0, "A", "B", None, None),
        (1.0, "A", "B", (4, 3), None),
        (1.0, "A", "A", (3, 1), None),
        (1.0, None, "A", (5, 1), None),
    ]
    for k, (s, back, front, dash, gap) in enumerate(steps):
        f = blank(48, 16)
        r1, r2 = max(3, round(rx * s)), max(2, round(ry * s))
        r1 = min(r1, 23)
        r2 = min(r2, 7)
        ellipse(f, r1, r2, back, front, dash, phase=k)
        if gap is not None and 24 + r1 + gap + 1 < 48:
            chevrons(f, r1, gap, "C" if k < 2 else "W")
        fr.append(f)
    return fr


TARGET_SIZES = {"play": (17, 4), "play_s": (14, 3), "play_l": (21, 5)}   # half width / half height in px


def target():
    a = Asset("Assets/Art/FX/fx_target.aseprite", 48, 16, ["fx"], preview_bg=fx.BG_WORLD)
    rows = []
    for tag, (rx, ry) in TARGET_SIZES.items():
        fr = target_tag(rx, ry)
        a.tag(tag, fr, 40)
        rows.append((tag, fr))
    finish(a, rows)


# ============================================================== fx_field_dust 16x8 (field px)
def puff(f, cx, cy, r, keys):
    """flattened (2:1) dust blob: keys = (shadow, mid, light)."""
    sh, mid, li = keys
    for y in range(8):
        for x in range(16):
            dx, dy = (x + 0.5 - cx) / r, (y + 0.5 - cy) / (r * 0.6)
            d = dx * dx + dy * dy
            if d <= 1.0:
                k = li if (dy < -0.2 and dx < 0.3) else (mid if d < 0.7 else sh)
                P(f, x, y, k)


def field_dust():
    W, H = 16, 8
    step = []
    for k, blobs in enumerate([
        [(6.5, 5.5, 2.6), (9.5, 5.5, 2.6)],
        [(5.0, 5.0, 3.0), (11.0, 5.0, 3.0), (8.0, 4.5, 2.2)],
        [(3.8, 4.5, 2.6), (12.2, 4.5, 2.6)],
        [(3.0, 4.0, 1.8), (13.0, 4.0, 1.8)],
    ]):
        f = blank(W, H)
        for cx, cy, r in blobs:
            puff(f, cx, cy, r, ("4", "6", "7") if k < 2 else ("4", "5", "6"))
        step.append(f)
    stop = []
    for k, (spread, r, ky) in enumerate([(2.5, 3.2, 0), (4.0, 3.4, 0), (5.0, 3.0, 1), (5.8, 2.4, 1), (6.4, 1.8, 2)]):
        f = blank(W, H)
        keys = [("4", "6", "7"), ("4", "5", "6"), ("3", "4", "5")][ky]
        for cx in (8 - spread, 8 + spread):
            puff(f, cx, 5.0 - k * 0.3, r, keys)
        if k < 2:
            puff(f, 8, 5.0, 2.6 + k * 0.5, keys)
        stop.append(f)
    a = Asset("Assets/Art/FX/fx_field_dust.aseprite", W, H, ["fx"], preview_bg=(90, 170, 148))
    a.tag("step", step, 80)
    a.tag("stop", stop, 60)
    finish(a, [("step", step), ("stop", stop)])


ALL = dict(death_quick=death_quick, target=target, field_dust=field_dust)

if __name__ == "__main__":
    for n in [a for a in sys.argv[1:] if not a.startswith("--")] or list(ALL):
        ALL[n]()
        print("ok", n)
