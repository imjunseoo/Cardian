"""Core-sequence FX: slash, hit_spark, clash_spark, parry_flash, counter, enemy_hit, key_hit, key_miss.
Run: python ArtSource/fx/fx_core.py [name ...]   (no args = all; --look = only write inspection strips)"""
import math
import os
import random
import sys

import numpy as np

import fxkit as fx
from fxkit import K, T, blank, blit, P, disc, ring, circle, ray, twinkle, crescent, Asset

LOOK_DIR = os.environ.get("FX_LOOK")


def finish(a: Asset, rows):
    if "--look" in sys.argv or LOOK_DIR:
        from look import look
        look(a.name, rows, out_dir=LOOK_DIR)
    if "--look" not in sys.argv:
        fx.export(a, "")


def seg(img, x0, y0, deg, r0, r1, keys):
    return ray(img, x0, y0, deg, r0, r1, keys)


# ============================================================== fx_hit_spark 16x16  play 4x40
def diamond(f, cx, cy, r, key):
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if abs(dx) + abs(dy) <= r:
                P(f, cx + dx, cy + dy, key)


def hit_spark():
    W, H, c = 16, 16, (7, 7)
    cx, cy = c
    fr = []
    # F1 - impact flash: white diamond core, 4 spikes (right spike longest: hit comes from the left)
    f = blank(W, H)
    diamond(f, cx, cy, 3, "n")
    diamond(f, cx, cy, 2, "W")
    seg(f, cx, cy, 0, 3, 8, "WWnh")
    seg(f, cx, cy, 180, 3, 6, "Wnh")
    seg(f, cx, cy, -90, 3, 6, "Wnh")
    seg(f, cx, cy, 90, 3, 6, "Wnh")
    fr.append(f)
    # F2 - star: 8 rays, hollow warm centre
    f = blank(W, H)
    P(f, cx, cy, "n")
    for d, r1, keys in ((0, 8, "WWnh"), (180, 6, "Wnh"), (-90, 7, "Wnh"), (90, 6, "Wnh")):
        seg(f, cx, cy, d, 2, r1, keys)
    for d, r1 in ((-45, 6), (45, 5), (-135, 4), (135, 4)):
        seg(f, cx, cy, d, 3, r1, "nh")
    fr.append(f)
    # F3 - rays detach and fly out
    f = blank(W, H)
    for d, r0, r1, keys in ((0, 5, 8, "nhm"), (180, 4, 6, "hm"), (-90, 4, 7, "nhm"), (90, 4, 6, "hm"),
                            (-45, 5, 6, "hm"), (45, 4, 5, "hm"), (-135, 4, 5, "m"), (135, 4, 5, "m")):
        seg(f, cx, cy, d, r0, r1, keys)
    fr.append(f)
    # F4 - embers
    f = blank(W, H)
    for x, y, k in ((15, 7, "m"), (7, 0, "m"), (12, 2, "l"), (11, 12, "l"), (1, 7, "l"), (7, 14, "k"), (3, 3, "k")):
        P(f, x, y, k)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_hit_spark.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 40)
    finish(a, [("play", fr)])


# ============================================================== fx_slash 48x32  play 5x40
SLASH_OUT = (14, 13, 30, 14.5, 18)


def slash():
    W, H = 48, 32
    # hero feet at canvas (8,31); shoulder ~ (12,12). Tilted crescent: top-back -> lower-front.
    o = SLASH_OUT
    specs = [
        # inner ellipse, arc (tail, head), bands outer->inner
        ((7, 11, 27, 13.5, 18), (-128, 62), [("W", 0.25), ("f", 0.30), ("e", 0.27), ("d", 0.18)]),
        ((9, 12, 28, 13.8, 18), (-100, 64), [("W", 0.15), ("f", 0.37), ("e", 0.30), ("d", 0.18)]),
        ((11, 12.5, 29, 14.1, 18), (-68, 66), [("f", 0.34), ("e", 0.38), ("d", 0.28)]),
        ((12.6, 12.8, 29.6, 14.4, 18), (-30, 66), [("e", 0.5), ("d", 0.5)]),
    ]
    fr = [fx.moon(W, H, o, inner, bands, arc=arc) for inner, arc, bands in specs]
    # F4: break into dashes
    f = fr[3]
    ys, xs = np.where(f >= 0)
    for x, y in zip(xs, ys):
        ang = math.degrees(math.atan2(y + 0.5 - o[1], x + 0.5 - o[0]))
        if int((ang + 200) / 10) % 3 == 2:
            f[y, x] = T
    # F5: specks where the head was
    f = blank(W, H)
    fr.append(f)
    for x, y, k in ((42, 21, "e"), (38, 26, "d"), (45, 17, "d"), (33, 29, "c")):
        P(f, x, y, k)
    for x, y, k in ((46, 13, "e"), (44, 22, "d")):
        P(fr[2], x, y, k)
    for x, y, k in ((47, 16, "d"), (41, 26, "d")):
        P(fr[3], x, y, k)
    a = Asset("Assets/Art/FX/fx_slash.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 40)
    finish(a, [("play", fr)])


# ============================================================== fx_clash_spark 24x24  play/play_2/play_3 4x40
def clash_spark():
    W, H = 24, 24
    cx, cy = 11, 11

    def level(lv, seed):
        rng = random.Random(seed)
        R = {1: 6, 2: 8, 3: 11}[lv]
        n = {1: 5, 2: 7, 3: 10}[lv]
        angs = [-80 + (360 / n) * i + rng.uniform(-12, 12) for i in range(n)]
        frames = []
        # F1: blades crossing -> white X glint with a diamond core
        f = blank(W, H)
        rc = {1: 1, 2: 2, 3: 3}[lv]
        diamond(f, cx, cy, rc + 1, "n")
        diamond(f, cx, cy, rc, "W")
        xl = {1: 4, 2: 6, 3: 9}[lv]
        for d in (-45, 135, 45, -135):
            seg(f, cx, cy, d, rc, xl if d in (-45, 135) else xl - 1, "WWnh")
        ol = {1: 2, 2: 3, 3: 5}[lv]
        for d in (0, 180, 90, -90):
            seg(f, cx, cy, d, rc + 2, rc + 1 + ol, "nh")
        frames.append(f)
        # F2..F4: streaks fly out, shorten, cool and fall
        for fi in (1, 2, 3):
            f = blank(W, H)
            if fi == 1:
                P(f, cx, cy, "n")
            for j, d in enumerate(angs):
                scale = 1.0 if j % 2 == 0 else 0.8
                r_end = R * scale * (0.62 + 0.19 * fi)
                ln = {1: {1: 2, 2: 1, 3: 0}, 2: {1: 3, 2: 2, 3: 0}, 3: {1: 4, 2: 2, 3: 1}}[lv][fi]
                g = 0.5 * fi * fi
                pts = []
                for s in range(ln + 1):
                    r = r_end - s
                    x = cx + r * math.cos(math.radians(d))
                    y = cy + r * math.sin(math.radians(d)) + g * r / R
                    pts.append((round(x), round(y)))
                head, tail = {1: ("W", "n"), 2: ("n", "h"), 3: ("h", "g")}[fi]
                for s, (x, y) in enumerate(pts):
                    P(f, x, y, head if s == 0 else tail)
            frames.append(f)
        return frames

    l1, l2, l3 = level(1, 11), level(2, 22), level(3, 33)
    a = Asset("Assets/Art/FX/fx_clash_spark.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", l1, 40)
    a.tag("play_2", l2, 40)
    a.tag("play_3", l3, 40)
    finish(a, [("play", l1), ("play_2", l2), ("play_3", l3)])


# ============================================================== fx_parry_flash 48x48  play 6x40
def parry_flash():
    W, H = 48, 48
    cx, cy = 23, 23
    fr = []
    # F1: white burst + long cross spikes
    f = blank(W, H)
    disc(f, cx, cy, 7, "C")
    disc(f, cx, cy, 5.5, "W")
    for d, L in ((0, 22), (180, 22), (90, 21), (-90, 21)):
        seg(f, cx, cy, d, 6, L, "WWWCCB")
        for side in (-1, 1):
            nx, ny = round(math.cos(math.radians(d + 90))) * side, round(math.sin(math.radians(d + 90))) * side
            seg(f, cx + nx, cy + ny, d, 6, L * 0.55, "WC")
    for d in (45, 135, -45, -135):
        seg(f, cx, cy, d, 6, 12, "WCB")
    fr.append(f)
    # F2: ring r=12, core shrinking, thin spikes
    f = blank(W, H)
    ring(f, cx, cy, 12, 10, "C")
    circle(f, cx, cy, 12, "W")
    disc(f, cx, cy, 4, "C")
    disc(f, cx, cy, 2.5, "W")
    for d, L in ((0, 23), (180, 23), (90, 22), (-90, 22)):
        seg(f, cx, cy, d, 5, L, "WWCCB")
    for d in (45, 135, -45, -135):
        seg(f, cx, cy, d, 13, 17, "CB")
    fr.append(f)
    # F3: ring r=16 thin, lit from the upper-left; spikes only outside the ring
    f = blank(W, H)
    ring(f, cx, cy, 16, 15, "C")
    circle(f, cx, cy, 16, "W", arc=(190, 260))
    twinkle(f, cx, cy, 1, "W", "C")
    for d in (0, 180, 90, -90):
        seg(f, cx, cy, d, 18, 23, "CB")
    for d in (45, 135, -45, -135):
        seg(f, cx, cy, d, 18, 20, "B")
    fr.append(f)
    # F4: ring r=19 in dashes, twinkles
    f = blank(W, H)
    for a0 in range(5, 360, 30):
        circle(f, cx, cy, 19, "B", arc=(a0, a0 + 16))
    for x, y, s in ((cx + 9, cy - 10, 1), (cx - 11, cy + 7, 1), (cx + 4, cy + 12, 0), (cx - 6, cy - 12, 0)):
        twinkle(f, x, y, s, "W", "C")
    fr.append(f)
    # F5: far dashes, small twinkles
    f = blank(W, H)
    for a0 in range(15, 360, 45):
        circle(f, cx, cy, 21, "A", arc=(a0, a0 + 10))
    for x, y, s in ((cx + 12, cy - 12, 1), (cx - 13, cy + 9, 0), (cx + 6, cy + 15, 1), (cx - 8, cy - 15, 0)):
        twinkle(f, x, y, s, "C", "B")
    fr.append(f)
    # F6: last dots
    f = blank(W, H)
    for x, y, k in ((cx + 14, cy - 14, "B"), (cx - 15, cy + 11, "A"), (cx + 7, cy + 18, "A"), (cx - 9, cy - 18, "B"), (cx + 20, cy + 4, "A")):
        P(f, x, y, k)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_parry_flash.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 40)
    finish(a, [("play", fr)])


# ============================================================== fx_counter 64x32  play 6x40
def counter():
    W, H = 64, 32
    # hero feet at canvas (10,31). Wide rising horizontal smear: lower part of a flat ellipse,
    # tail at the back-left, head at the front-right; cyan-white (counter = hero's power).
    o = (30, 6, 33, 16, -8)
    specs = [
        ((27, 1, 33, 15, -8), (8, 178), [("W", 0.22), ("C", 0.30), ("B", 0.30), ("A", 0.18)]),
        ((28, 2, 33, 15, -8), (8, 160), [("W", 0.14), ("C", 0.36), ("B", 0.32), ("A", 0.18)]),
        ((29, 3.2, 33, 15.3, -8), (8, 135), [("C", 0.36), ("B", 0.40), ("A", 0.24)]),
        ((29.6, 4.2, 33, 15.6, -8), (8, 105), [("B", 0.55), ("A", 0.45)]),
        ((30, 5.0, 33, 15.85, -8), (8, 75), [("B", 0.5), ("A", 0.5)]),
    ]
    fr = [fx.moon(W, H, o, inner, bands, arc=arc) for inner, arc, bands in specs]
    # speed lines behind (F1-F2) and sparks off the head
    for y, x0, x1, k in ((14, 2, 9, "C"), (19, 0, 5, "B"), (10, 6, 10, "B")):
        fx.line(fr[0], x0, y, x1, y, k)
    for y, x0, x1, k in ((15, 0, 5, "B"), (11, 3, 6, "A")):
        fx.line(fr[1], x0, y, x1, y, k)
    for x, y, k in ((62, 9, "W"), (63, 13, "C"), (60, 5, "C")):
        P(fr[0], x, y, k)
    for x, y, k in ((63, 8, "C"), (61, 3, "B"), (63, 15, "B")):
        P(fr[1], x, y, k)
    for x, y, k in ((63, 5, "B"), (62, 12, "A")):
        P(fr[2], x, y, k)
    # F6: specks where the head was
    f = blank(W, H)
    for x, y, k in ((58, 8, "B"), (61, 4, "A"), (52, 15, "A"), (63, 10, "A")):
        P(f, x, y, k)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_counter.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 40)
    finish(a, [("play", fr)])


# ============================================================== fx_enemy_hit 32x32  play 5x40
def enemy_hit():
    W, H = 32, 32
    cx, cy = 16, 15
    fr = []

    def cut(f, x0, y0, n, core, edge, t0=0.0, t1=1.0, wide=0.3, gap=None):
        """45-degree cut going down-left from (x0, y0), n px long. 3px wide in the middle."""
        for i in range(n + 1):
            t = i / n
            if t < t0 or t > t1 or (gap and gap[0] <= t <= gap[1]):
                continue
            x, y = x0 - i, y0 + i
            P(f, x, y, core)
            if wide <= t <= 1 - wide * 0.6 and edge:
                P(f, x - 1, y, edge)
                P(f, x + 1, y, edge)

    def burst(f, r_core, r_ring, ring_key, rays, ray_keys):
        diamond(f, cx, cy, r_ring, ring_key)
        if r_core >= 0:
            diamond(f, cx, cy, r_core, "W")
        for d, r0, r1 in rays:
            seg(f, cx, cy, d, r0, r1, ray_keys)

    # F1: a long rusty-blade cut (enemy swings from the right) + red-white flash on the body
    f = blank(W, H)
    cut(f, 28, 3, 24, "W", "m")
    cut(f, 24, 4, 16, "m", None, t0=0.15)
    for d, r0, r1 in ((180, 4, 11), (150, 4, 9), (210, 4, 9), (120, 4, 7), (240, 4, 7)):
        seg(f, cx, cy, d, r0, r1, "mlk")
    diamond(f, cx, cy, 3, "m")
    diamond(f, cx, cy, 2, "W")
    fr.append(f)
    # F2: cut turns red, flash shrinks to a small hollow diamond, rays fly left, rust flecks
    f = blank(W, H)
    cut(f, 28, 3, 24, "m", "l")
    cut(f, 24, 4, 16, "l", None, t0=0.15)
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            if abs(dx) + abs(dy) == 2:
                P(f, cx + dx, cy + dy, "n")
            elif abs(dx) + abs(dy) < 2:
                f[cy + dy, cx + dx] = T
    for d, r0, r1 in ((180, 7, 13), (150, 7, 11), (210, 7, 11), (120, 7, 9), (240, 7, 9)):
        seg(f, cx, cy, d, r0, r1, "lk")
    for x, y, k in ((5, 9, "j"), (3, 14, "i"), (6, 21, "j")):
        P(f, x, y, k)
    fr.append(f)
    # F3: cut thins with a gap, rays become far dashes, flecks fall
    f = blank(W, H)
    cut(f, 28, 3, 24, "l", None, gap=(0.40, 0.56))
    cut(f, 24, 4, 16, "k", None, t0=0.35)
    for d, r0, r1 in ((180, 11, 14), (150, 10, 12), (210, 10, 12)):
        seg(f, cx, cy, d, r0, r1, "k")
    for x, y, k in ((2, 10, "j"), (1, 16, "i"), (4, 24, "j"), (9, 28, "i")):
        P(f, x, y, k)
    fr.append(f)
    # F4: fragments
    f = blank(W, H)
    cut(f, 28, 3, 24, "k", None, t0=0.0, t1=0.28)
    cut(f, 28, 3, 24, "k", None, t0=0.75, t1=0.92)
    for x, y, k in ((1, 11, "i"), (0, 18, "i"), (3, 27, "i"), (8, 30, "i"), (5, 6, "k")):
        P(f, x, y, k)
    fr.append(f)
    # F5: last specks
    f = blank(W, H)
    for x, y, k in ((27, 4, "k"), (8, 25, "k"), (0, 22, "i"), (4, 31, "i")):
        P(f, x, y, k)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_enemy_hit.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 40)
    finish(a, [("play", fr)])


# ============================================================== UI: fx_key_hit 40x40 play 5x40
def rrect(f, x0, y0, x1, y1, key, r=4):
    """rounded-rect outline (inclusive coords)."""
    for x in range(x0 + r, x1 - r + 1):
        P(f, x, y0, key)
        P(f, x, y1, key)
    for y in range(y0 + r, y1 - r + 1):
        P(f, x0, y, key)
        P(f, x1, y, key)
    for (ccx, ccy, a0) in ((x0 + r, y0 + r, 180), (x1 - r, y0 + r, 270), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90)):
        circle(f, ccx, ccy, r, key, arc=(a0, a0 + 90))


def key_hit():
    W = H = 40
    cx = cy = 19.5
    fr = []

    def cring(f, r_out, r_in, key, arc=None):
        ring(f, cx, cy, r_out, r_in, key, arc=arc)

    # F1: key rim flashes white, shockwave starts
    f = blank(W, H)
    rrect(f, 1, 1, 38, 38, "W", r=4)
    rrect(f, 2, 2, 37, 37, "C", r=3)
    cring(f, 12, 10, "C")
    cring(f, 12, 11, "W", arc=(180, 270))
    fr.append(f)
    # F2: shockwave wide, rim cyan, 4 sparkles pop at the corners
    f = blank(W, H)
    rrect(f, 1, 1, 38, 38, "C", r=4)
    cring(f, 16.5, 15, "C")
    cring(f, 16.5, 15.8, "W", arc=(170, 280))
    for x, y in ((5, 5), (34, 5), (5, 34), (34, 34)):
        twinkle(f, x, y, 2, "W", "C", "B")
    fr.append(f)
    # F3: ring thin at the key edge, broken; sparkles shrink
    f = blank(W, H)
    for a0 in range(0, 360, 45):
        cring(f, 19, 18, "B", arc=(a0 + 5, a0 + 35))
    for x, y in ((4, 4), (35, 4), (4, 35), (35, 35)):
        twinkle(f, x, y, 1, "W", "C")
    fr.append(f)
    # F4: dashes and dots
    f = blank(W, H)
    for a0 in range(0, 360, 90):
        cring(f, 19.5, 18.5, "A", arc=(a0 + 30, a0 + 50))
    for x, y in ((3, 3), (36, 3), (3, 36), (36, 36)):
        P(f, x, y, "C")
    fr.append(f)
    # F5: corner dots
    f = blank(W, H)
    for x, y in ((2, 2), (37, 2), (2, 37), (37, 37)):
        P(f, x, y, "B")
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_key_hit.aseprite", W, H, ["fx"], preview_bg=fx.BG_UI)
    a.tag("play", fr, 40)
    finish(a, [("play", fr)])


# ============================================================== UI: fx_key_miss 40x40 play 4x60
def key_miss():
    W = H = 40
    fr = []

    def arm(f, cx, cy, sx, sy, r0, r1, core, edge):
        """one arm of the X from radius r0 to r1 in direction (sx, sy) (diagonal)."""
        for i in range(r0, r1 + 1):
            x, y = cx + sx * i, cy + sy * i
            P(f, x, y, core)
            if edge:
                P(f, x + 1, y, edge)
                P(f, x - 1, y, edge)

    C = (19, 19)
    dirs = ((1, 1), (-1, 1), (1, -1), (-1, -1))
    # F1: rim turns red + bold X with a white core
    f = blank(W, H)
    rrect(f, 1, 1, 38, 38, "l", r=4)
    rrect(f, 2, 2, 37, 37, "k", r=3)
    for sx, sy in dirs:
        arm(f, *C, sx, sy, 0, 11, "W", "m")
    for sx, sy in dirs:  # outer 1px red edge
        for i in range(0, 11):
            P(f, C[0] + sx * i + 2, C[1] + sy * i, "l") if f[C[1] + sy * i, C[0] + sx * i + 2] < 0 else None
            P(f, C[0] + sx * i - 2, C[1] + sy * i, "l") if f[C[1] + sy * i, C[0] + sx * i - 2] < 0 else None
    fr.append(f)
    # F2: X red, rim dark
    f = blank(W, H)
    rrect(f, 1, 1, 38, 38, "k", r=4)
    for sx, sy in dirs:
        arm(f, *C, sx, sy, 0, 12, "m", "l")
    fr.append(f)
    # F3: X splits: the four arms slide outward and sag
    f = blank(W, H)
    for sx, sy in dirs:
        arm(f, C[0] + sx * 2, C[1] + sy * 2 + 2, sx, sy, 2, 11, "l", "k")
    fr.append(f)
    # F4: shards
    f = blank(W, H)
    for sx, sy in dirs:
        arm(f, C[0] + sx * 4, C[1] + sy * 4 + 5, sx, sy, 6, 10, "k", None)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_key_miss.aseprite", W, H, ["fx"], preview_bg=fx.BG_UI)
    a.tag("play", fr, 60)
    finish(a, [("play", fr)])


line = fx.line

ALL = dict(hit_spark=hit_spark, slash=slash, clash_spark=clash_spark, parry_flash=parry_flash,
           counter=counter, enemy_hit=enemy_hit, key_hit=key_hit, key_miss=key_miss)

if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if not a.startswith("--")] or list(ALL)
    for n in names:
        ALL[n]()
        print("ok", n)
