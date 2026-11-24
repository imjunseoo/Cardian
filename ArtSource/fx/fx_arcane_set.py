"""fx_arcane_set.py - the dedicated arcane_slash set (main session request, 2026-11-24).

fx_arcane_charge  32x32  play 6x60  cyan motes spiral into one point (canvas centre = the sword)
fx_arcane_wave    32x32  fly  3x50 loop  crescent blade wave flying right, tail behind (pivot centre,
                  leading edge = centre +10px)
fx_arcane_big     48x48  play 7x50  bonus "arcane burst +4" second blast (PixelLab render, pixellab/raw/arcane_big)

Run: python ArtSource/fx/fx_arcane_set.py [charge|wave|big ...]
"""
import math
import random
import sys

import numpy as np

import fxkit as fx
from fxkit import K, blank, P, disc, ring, circle, twinkle, Asset, moon
from fx_core import finish

C2 = 15.5  # canvas centre of a 32 canvas lies between pixels 15 and 16


def core2(f, key):
    """2x2 core exactly on the pivot."""
    for x in (15, 16):
        for y in (15, 16):
            P(f, x, y, key)


def arms(f, L, keys):
    """4 straight arms from the 2x2 core, length L, colours inner->outer."""
    for i in range(1, L + 1):
        k = keys[min(len(keys) - 1, (i - 1) * len(keys) // L)]
        for x in (15, 16):
            P(f, x, 15 - i, k)
            P(f, x, 16 + i, k)
        for y in (15, 16):
            P(f, 15 - i, y, k)
            P(f, 16 + i, y, k)


def streak(f, r_head, r_tail, deg, keys):
    """a mote moving inward: head at r_head, tail outward to r_tail along a slight spiral."""
    n = max(1, int(round(r_tail - r_head)))
    for i in range(n + 1):
        r = r_head + (r_tail - r_head) * i / n
        a = math.radians(deg - 4 * (r - r_head) / max(r_head, 2))  # tail lags a little behind the swirl
        x = C2 + r * math.cos(a)
        y = C2 + r * math.sin(a)
        k = keys[min(len(keys) - 1, i * len(keys) // (n + 1))]
        xi, yi = int(round(x)), int(round(y))
        if 0 <= xi < f.shape[1] and 0 <= yi < f.shape[0] and (f[yi, xi] < 0 or i == 0):
            P(f, xi, yi, k)


# ============================================================== fx_arcane_charge 32x32 play 6x60
def charge():
    W = H = 32
    # three waves of 4 motes; each wave turns +45deg from the last so nothing lines up.
    # head radius per frame (None = not there yet / absorbed); every mote spins +12deg a frame.
    waves = [
        (45, [13.5, 10.5, 7.5, 4.5, None, None]),
        (0, [None, 14.0, 11.0, 8.0, 5.0, None]),
        (22, [None, None, None, 14.0, 10.5, 6.5]),
        (67, [None, None, None, None, 13.5, 9.5]),
    ]
    fr = []
    for k in range(6):
        f = blank(W, H)
        # imploding dashed ring (reads as "pulled in"), gone once the core is bright
        rr = (14, 11, 8, None, None, None)[k]
        if rr:
            for a0 in range(10 + k * 15, 370 + k * 15, 90):
                circle(f, 16, 16, int(rr), "A" if k < 2 else "B", arc=(a0, a0 + 40))
        for base, rs in waves:
            r = rs[k]
            if r is None:
                continue
            prev = rs[k - 1] if k and rs[k - 1] else r + 3
            L = max(2.0, min(4.5, prev - r + 1))
            for j in range(4):
                deg = base + 90 * j + 12 * k
                streak(f, r, r + L, deg, "CBA" if r > 9 else "WCB")
        # core grows
        if k == 0:
            core2(f, "B")
        elif k == 1:
            core2(f, "C")
            arms(f, 1, "B")
        elif k == 2:
            disc(f, C2, C2, 1.6, "B")
            core2(f, "W")
            arms(f, 3, "CB")
        elif k == 3:
            disc(f, C2, C2, 2.3, "B")
            disc(f, C2, C2, 1.5, "C")
            core2(f, "W")
            arms(f, 4, "CBA")
        elif k == 4:
            disc(f, C2, C2, 2.8, "B")
            disc(f, C2, C2, 2.0, "C")
            core2(f, "W")
            arms(f, 6, "WCBA")
        else:  # full charge: ready to release
            disc(f, C2, C2, 3.2, "B")
            disc(f, C2, C2, 2.4, "C")
            disc(f, C2, C2, 1.5, "W")
            arms(f, 9, "WWCCBA")
            for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):  # short diagonal glints
                for i in (4, 5):
                    P(f, round(C2 + dx * i), round(C2 + dy * i), "C" if i == 4 else "B")
        fr.append(f)
    # release 2x40: the charged core pops at the tip as the wave leaves (rightward bias)
    rel = []
    f = blank(W, H)
    disc(f, C2, C2, 4.2, "B")
    disc(f, C2, C2, 3.0, "C")
    disc(f, C2, C2, 1.8, "W")
    for y in (15, 16):
        for i in range(4, 15):
            P(f, 16 + i, y, "W" if i < 8 else ("C" if i < 12 else "B"))
        for i in range(4, 8):
            P(f, 15 - i, y, "C" if i < 6 else "B")
    for x in (15, 16):
        for i in range(4, 9):
            P(f, x, 15 - i, "C" if i < 7 else "B")
            P(f, x, 16 + i, "C" if i < 7 else "B")
    for dx, dy in ((1, -1), (1, 1)):
        for i in (4, 5, 6):
            P(f, round(C2 + dx * i), round(C2 + dy * i), "C" if i < 6 else "B")
    rel.append(f)
    f = blank(W, H)
    for a0 in range(-60, 300, 60):
        circle(f, 16, 16, 7, "B", arc=(a0, a0 + 32))
    core2(f, "C")
    for x, y, k in ((26, 15, "C"), (29, 16, "B"), (24, 10, "B"), (24, 21, "B"), (22, 13, "C"), (22, 18, "C")):
        P(f, x, y, k)
    rel.append(f)
    a = Asset("Assets/Art/FX/fx_arcane_charge.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 60)
    a.tag("release", rel, 40)
    finish(a, [("play", fr), ("release", rel)])
    return fr


# ============================================================== fx_arcane_wave 32x32 fly 3x50 loop
def wave():
    W = H = 32
    fr = []
    for k in range(3):
        f = blank(W, H)
        # tail first (the crescent is drawn over it)
        rows = [(-8, 6, 2), (-5, 11, 0), (-2, 15, 1), (1, 17, 2), (4, 12, 1), (7, 7, 0)]
        for dy, L, ph in rows:
            y = 16 + dy
            L2 = L - ((k + ph) % 3) * 2           # lengths breathe frame to frame
            x1 = 19 - abs(dy) // 2                # starts under the crescent's inner edge
            for i in range(L2):
                x = x1 - i
                if (i + 2 * k + ph) % 6 == 4 and i > 2:   # gaps travelling back = speed lines
                    continue
                P(f, x, y, "C" if i < 2 and abs(dy) < 3 else ("B" if i < L2 * 0.5 else "A"))
        # trailing motes
        for (x, y, kk) in (((4, 11, "C"), (7, 21, "B"), (2, 17, "B")),
                           ((6, 9, "B"), (3, 14, "C"), (5, 22, "C")),
                           ((3, 10, "B"), (6, 18, "C"), (1, 13, "B")))[k]:
            P(f, x, y, kk)
        # the crescent: outer ellipse minus an inner one shifted back; leading edge white
        sh = (0, 1, 0)[k]
        cres = moon(W, H, outer=(14.5, 16, 11, 12, 0), inner=(10 - sh, 16, 11, 13.5, 0),
                    bands=[("W", 0.34), ("C", 0.33), ("B", 0.33)])
        fx.blit(f, cres, 0, 0)
        # tips sparkle alternately
        if k == 0:
            P(f, 18, 4, "C")
        elif k == 1:
            P(f, 18, 27, "C")
        fr.append(f)
    a = Asset("Assets/Art/FX/fx_arcane_wave.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("fly", fr, 50)
    finish(a, [("fly", fr)])
    return fr


# ============================================================== fx_arcane_big 48x48 play 7x50
BIG_PICK = [1, 2, 3, 4, 5, 7, 9]


def big():
    import plab
    fr = [plab.fit(f, 48, 48) for f in [plab.frames("arcane_big")[i - 1] for i in BIG_PICK]]
    plab.build("fx_arcane_big", 48, 48, [("play", fr, 50)])
    return fr


ALL = dict(charge=charge, wave=wave, big=big)

if __name__ == "__main__":
    for n in [a for a in sys.argv[1:] if not a.startswith("--")] or list(ALL):
        ALL[n]()
        print("ok", n)
