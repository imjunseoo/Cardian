"""fx_ch2.py - chapter 2 FX (main request, 2026-11-25; Docs/STORY/02_game_storyline.md A, ch.2).

fx_sling_stone  24x24  fly 4x50 loop / hit 5x40   vine-wrapped stone (flies right -> left) and its impact
fx_boss_bite    64x48  play 6x40 / intro 8x70     Rusty Fang: saw-bar swing (right -> left) / roar ring of saw teeth
fx_rune         32x32  play 7x60                  rune engraving: gold circle stamped into the blade (H(+7,+16))
fx_card_get     UI 160x192  appear 7x50 / loop 6x100   new-card reveal behind an 84x108 card

Run: python ArtSource/fx/fx_ch2.py [sling|boss|rune|card ...]
"""
import math
import random
import sys

import numpy as np

import fxkit as fx
from fxkit import K, blank, blit, P, disc, ring, circle, ray, twinkle, Asset, grid, moon
from fx_core import finish
from fx_rest import RUNES, rune


# ============================================================== fx_sling_stone 24x24
STONE = grid("""
    ..1111..
    .145541.
    14455431
    1yzz4431
    134yzz31
    1334yy31
    .133331.
    ..1111..
""")


def rot90(g, n):
    return np.rot90(g, -n).copy()


def sling():
    W = H = 24
    fly = []
    for k in range(4):
        f = blank(W, H)
        blit(f, rot90(STONE, k), 8, 8)
        # dust specks behind (the stone flies to the LEFT)
        for x, y, c in (((18, 11, "5"), (21, 12, "4")), ((17, 13, "5"), (20, 11, "4")),
                        ((18, 12, "6"), (22, 13, "4")), ((17, 10, "5"), (21, 12, "4")))[k]:
            P(f, x, y, c)
        fly.append(f)
    hit = []
    rnd = random.Random(4)
    chips = [(rnd.uniform(110, 250), rnd.uniform(4, 7), rnd.choice("345y")) for _ in range(9)]
    for k in range(5):
        f = blank(W, H)
        if k == 0:
            disc(f, 11.5, 11.5, 4.2, "n")
            disc(f, 11.5, 11.5, 2.6, "W")
            for d in (180, 150, 210, 0, 90, 270):
                ray(f, 11.5, 11.5, d, 4, 9 if d in (180, 150, 210) else 6, "nh")
            blit(f, STONE[2:6, 2:6], 13, 10)          # the stone still there, cracking
        else:
            t = k / 4
            if k <= 2:
                for d in (160, 200, 120, 240):
                    ray(f, 11.5, 11.5, d, 3 + 3 * k, 6 + 3 * k, "h" if k == 1 else "g")
            for ang, sp, c in chips:
                r = sp * (0.6 + 1.6 * t)
                x = 11.5 + r * math.cos(math.radians(ang))
                y = 11.5 + r * math.sin(math.radians(ang)) + 6 * t * t     # chips fall
                P(f, round(x), round(y), c)
                if k <= 2:
                    P(f, round(x) + 1, round(y), c)
            # dust puff where it struck
            if k <= 3:
                for sx in (-1, 1):
                    twinkle(f, round(11.5 + sx * (2.5 + 2 * k)), round(11.5 - k), 1 if k < 3 else 0, "6", "5")
        hit.append(f)
    a = Asset("Assets/Art/FX/fx_sling_stone.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("fly", fly, 50)
    # return 4x40 loop: deflected stone flying to the RIGHT (back at the thrower), spinning the other way,
    # with the parry's cyan streak behind it (left) = "reflected"
    ret = []
    for k in range(4):
        f = blank(W, H)
        L = (8, 7, 8, 6)[k]
        for y, l0 in ((11, 0), (12, 1)):
            for i in range(L - l0):
                x = 7 - i
                if x < 0:
                    break
                P(f, x, y, "C" if i < 2 else ("B" if i < 5 else "A"))
        for x, y in (((3, 9), (5, 14)), ((2, 14), (4, 9)), ((1, 10), (5, 13)), ((3, 14), (2, 9)))[k]:
            P(f, x, y, "B")
        blit(f, rot90(STONE, -k), 8, 8)
        ret.append(f)
    a.tag("hit", hit, 40)
    a.tag("return", ret, 40)
    finish(a, [("fly", fly), ("hit", hit), ("return", ret)])


# ============================================================== fx_boss_bite 64x48
def saw_arc(W, H, cx, cy, r_out, thick, a0, a1, teeth, bands, tooth_key):
    """crescent on a circle (left side), with triangle saw teeth on the outer edge."""
    f = blank(W, H)
    ys, xs = np.mgrid[0:H, 0:W]
    dx, dy = xs + 0.5 - cx, ys + 0.5 - cy
    r = np.sqrt(dx * dx + dy * dy)
    a = np.degrees(np.arctan2(dy, dx)) % 360
    s = (a - a0) / (a1 - a0)
    inside = (s >= 0) & (s <= 1)
    prof = np.sin(np.clip(s, 0, 1) * math.pi) ** 0.6          # thick in the middle, pointed ends
    t = thick * prof
    depth = r_out - r
    m = inside & (depth >= 0) & (depth <= t)
    rel = depth / np.maximum(t, 1e-6)
    acc = 0.0
    for key, frac in bands:
        sel = m & (rel >= acc - 1e-6) & (rel <= acc + frac + 1e-6) & (f < 0)
        f[sel] = K[key]
        acc += frac
    # teeth: slanted triangles on the outer edge every `teeth` degrees (saw)
    for ta in np.arange(a0 + teeth / 2, a1, teeth):
        sp = (ta - a0) / (a1 - a0)
        if sp < 0.12 or sp > 0.9:
            continue
        half = math.radians(teeth * 0.42)
        b1 = (cx + r_out * math.cos(math.radians(ta) - half), cy + r_out * math.sin(math.radians(ta) - half))
        b2 = (cx + r_out * math.cos(math.radians(ta) + half), cy + r_out * math.sin(math.radians(ta) + half))
        tip_a = math.radians(ta) - half * 0.8          # leaning back along the swing
        tp = (cx + (r_out + 5.0) * math.cos(tip_a), cy + (r_out + 5.0) * math.sin(tip_a))
        tri(f, b1, b2, tp, tooth_key, "W")
    return f


def tri(f, a, b, c, key, tip_key):
    xs = [p[0] for p in (a, b, c)]
    ys = [p[1] for p in (a, b, c)]

    def side(p, q, r):
        return (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0])
    for y in range(int(min(ys)) - 1, int(max(ys)) + 2):
        for x in range(int(min(xs)) - 1, int(max(xs)) + 2):
            pt = (x + 0.5, y + 0.5)
            d1, d2, d3 = side(a, b, pt), side(b, c, pt), side(c, a, pt)
            if (d1 >= 0 and d2 >= 0 and d3 >= 0) or (d1 <= 0 and d2 <= 0 and d3 <= 0):
                near_tip = (pt[0] - c[0]) ** 2 + (pt[1] - c[1]) ** 2 < 2.3
                if 0 <= x < f.shape[1] and 0 <= y < f.shape[0] and f[y, x] < 0:
                    P(f, x, y, tip_key if near_tip else key)
    return f


def boss():
    W, H = 64, 48
    play = []
    rnd = random.Random(11)
    sparks = [(rnd.uniform(150, 250), rnd.uniform(14, 24), rnd.choice("nhW")) for _ in range(10)]
    flakes = [(rnd.uniform(0, 64), rnd.uniform(6, 40), rnd.choice("ijg")) for _ in range(12)]
    for k in range(6):
        if k == 0:
            f = saw_arc(W, H, 40, 24, 22, 7, 110, 250, 18, [("W", 0.3), ("m", 0.3), ("l", 0.2), ("i", 0.2)], "n")
            disc(f, 19.5, 26.5, 3.2, "n")
            disc(f, 19.5, 26.5, 1.8, "W")
        elif k == 1:
            f = saw_arc(W, H, 40, 24, 22, 5, 118, 246, 18, [("n", 0.3), ("l", 0.4), ("i", 0.3)], "h")
        elif k == 2:
            f = saw_arc(W, H, 40, 24, 22, 3, 128, 240, 18, [("l", 0.5), ("i", 0.5)], "j")
        else:
            f = blank(W, H)
            if k == 3:
                ring(f, 40, 24, 22.5, 21.5, "i", arc=(140, 230))
        t = k / 5
        for ang, sp, c in sparks:            # sparks thrown to the left
            if k == 0:
                continue
            rr = sp * (0.4 + 0.8 * t)
            x = 20 + rr * math.cos(math.radians(ang)) * 0.8
            y = 26 + rr * math.sin(math.radians(ang)) * 0.6 + 10 * t * t
            if 0 <= x < W and 0 <= y < H:
                P(f, round(x), round(y), c if k < 4 else "g")
                if k < 3:
                    P(f, round(x) + 1, round(y), "h")
        if k >= 2:                            # rust flakes / broken teeth falling
            for x0, y0, c in flakes:
                y = y0 + 4 * (k - 2) + (k - 2) ** 2
                if y < H and 6 < x0 < 34:
                    P(f, round(x0), round(y), c)
        play.append(f)
    # intro: a ring of saw teeth spinning out (roar), rust flakes
    intro = []
    for k in range(8):
        f = blank(W, H)
        rr = (6, 10, 13, 15, 17, 18, 19, 20)[k]
        spin = k * 9
        key_ring, key_t = (("h", "n"), ("j", "h"), ("j", "h"), ("i", "j"), ("i", "j"), ("i", "g"), ("k", "i"), (None, "i"))[k]
        if key_ring:
            ring(f, 32, 24, rr + 0.5, rr - 0.5 if k < 3 else rr - 0.2, key_ring)
        for j in range(12):
            if k >= 5 and j % 2:
                continue
            a = math.radians(j * 30 + spin)
            for h in range(1, 4 if k < 5 else 3):
                for o in range(-(3 - h), 4 - h):
                    r2 = rr + h - 0.5
                    aa = a + o / r2
                    P(f, round(31.5 + r2 * math.cos(aa)), round(23.5 + r2 * math.sin(aa)) , key_t)
        if 1 <= k <= 4:                       # roar lines
            for j in range(8):
                ray(f, 31.5, 23.5, j * 45 + 22, rr + 5, rr + 8 + k, "nh" if k < 3 else "hg")
        if k == 0:
            disc(f, 31.5, 23.5, 4, "n")
            disc(f, 31.5, 23.5, 2.5, "W")
        intro.append(f)
    a = Asset("Assets/Art/FX/fx_boss_bite.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", play, 40)
    a.tag("intro", intro, 70)
    finish(a, [("play", play), ("intro", intro)])


# ============================================================== fx_rune 32x32 play 7x60
def rune_card():
    W = H = 32
    cx = cy = 15.5
    fr = []

    def glyph_ring(f, r, n, rot, key, ky=None):
        for j in range(n):
            a = math.radians(rot + j * 360 / n)
            x = cx + r * math.cos(a) - 1
            y = cy + r * math.sin(a) * (ky or 1) - 1.5
            rune(f, round(x), round(y), j, key)

    # 1 small circle sparks on the blade
    f = blank(W, H)
    circle(f, 16, 16, 4, "h")
    twinkle(f, 16, 16, 1, "W", "n")
    fr.append(f)
    # 2 circle grows, glyphs appear
    f = blank(W, H)
    circle(f, 16, 16, 9, "g")
    circle(f, 16, 16, 8, "h", arc=(200, 340))
    glyph_ring(f, 5, 4, 45, "h")
    P(f, 16, 16, "n")
    fr.append(f)
    # 3 full circle, bright glyphs, turning
    f = blank(W, H)
    circle(f, 16, 16, 11, "h")
    circle(f, 16, 16, 10, "n", arc=(190, 300))
    glyph_ring(f, 6.5, 5, 70, "n")
    twinkle(f, 16, 5, 1, "W", "n")
    fr.append(f)
    # 4 circle squashes onto the blade (stamp)
    f = blank(W, H)
    ys, xs = np.mgrid[0:H, 0:W]
    e = ((xs + 0.5 - 16) / 4.5) ** 2 + ((ys + 0.5 - 16) / 11.5) ** 2
    f[(e <= 1.0) & (e > 0.72)] = K["h"]
    f[(e <= 0.72) & (e > 0.55)] = K["n"]
    for y in range(7, 26, 3):
        P(f, 16, y, "W")
    fr.append(f)
    # 5 engraved: bright line along the blade with rune ticks left/right
    f = blank(W, H)
    for y in range(4, 28):
        P(f, 16, y, "W" if 8 <= y <= 24 else "n")
    for i, y in enumerate(range(6, 27, 4)):
        side = 1 if i % 2 else -1
        P(f, 16 + side, y, "n")
        P(f, 16 + 2 * side, y, "h")
        P(f, 16 + side, y + 1, "h")
    twinkle(f, 16, 4, 2, "W", "n", "h")
    fr.append(f)
    # 6 glow cools
    f = blank(W, H)
    for y in range(6, 26):
        P(f, 16, y, "h" if y % 3 else "n")
    for i, y in enumerate(range(7, 26, 4)):
        P(f, 16 + (1 if i % 2 else -1), y, "g")
    twinkle(f, 16, 5, 1, "n", "h")
    fr.append(f)
    # 7 motes rising
    f = blank(W, H)
    for x, y, k in ((14, 7, "h"), (18, 4, "n"), (15, 2, "g"), (19, 10, "g"), (16, 13, "h")):
        P(f, x, y, k)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_rune.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 60)
    finish(a, [("play", fr)])


# ============================================================== fx_card_get UI 160x192
def card():
    W, H = 160, 192
    cx, cy = 80.0, 96.0
    CARD = (38, 42, 122, 150)  # x0, y0, x1, y1: the 84x108 card covers this (drawn on top of the FX)
    ys, xs = np.mgrid[0:H, 0:W]
    px, py = xs + 0.5 - cx, ys + 0.5 - cy
    R = np.sqrt(px * px + (py * 0.85) ** 2)
    A = np.degrees(np.arctan2(py, px)) % 360
    OUT = ~((xs >= CARD[0]) & (xs < CARD[2]) & (ys >= CARD[1]) & (ys < CARD[3]))

    def wedges(f, n, rot, hw, r0, r1, bands):
        """n sunburst wedges (filled), half-width hw deg, radius r0..r1, bands = [(key, frac)] inner->outer."""
        d = (A - rot + 180 / n) % (360 / n) - 180 / n
        m = OUT & (np.abs(d) <= hw * (0.35 + 0.65 * np.clip((R - r0) / max(r1 - r0, 1), 0, 1))) & (R >= r0) & (R <= r1)
        rel = (R - r0) / max(r1 - r0, 1)
        acc = 0.0
        for key, frac in bands:
            sel = m & (rel >= acc) & (rel <= acc + frac) & (f < 0)
            f[sel] = K[key]
            acc += frac

    def frame_rect(f, pad, key, dash=None):
        x0, y0, x1, y1 = CARD[0] - pad, CARD[1] - pad, CARD[2] - 1 + pad, CARD[3] - 1 + pad
        pts = [(x, y0) for x in range(x0, x1 + 1)] + [(x1, y) for y in range(y0, y1 + 1)] +               [(x, y1) for x in range(x1, x0 - 1, -1)] + [(x0, y) for y in range(y1, y0 - 1, -1)]
        for i, (x, y) in enumerate(pts):
            if dash and i % dash[0] >= dash[1]:
                continue
            P(f, x, y, key)

    corners = [(CARD[0] - 4, CARD[1] - 4), (CARD[2] + 3, CARD[1] - 4), (CARD[2] + 3, CARD[3] + 3), (CARD[0] - 4, CARD[3] + 3)]
    rnd = random.Random(8)
    motes = [(rnd.uniform(0, 360), rnd.uniform(70, 84), rnd.choice("nhW")) for _ in range(14)]
    appear = []
    for k in range(7):
        f = blank(W, H)
        if k == 0:
            frame_rect(f, 1, "W")
            frame_rect(f, 2, "W")
            frame_rect(f, 3, "n")
            for x, y in corners:
                twinkle(f, x, y, 2, "W", "n", "h")
        else:
            L = (0, 74, 90, 96, 92, 84, 76)[k]
            hw = (0, 4, 6, 6, 5, 4, 3)[k]
            bands = ([("W", 0.25), ("n", 0.45), ("h", 0.3)], [("n", 0.35), ("h", 0.4), ("g", 0.25)],
                     [("h", 0.5), ("g", 0.5)], [("h", 0.3), ("g", 0.7)], [("g", 1.0)], [("g", 1.0)])[k - 1]
            wedges(f, 8, 22.5 + 2 * k, hw, 50, L, bands)
            if k <= 3:
                frame_rect(f, 2 + 3 * k, ("n", "h", "g")[k - 1], None if k == 1 else (3, 2))
            for ang, r, c in motes:
                rr = r * (0.75 + 0.07 * k)
                x = round(cx + rr * math.cos(math.radians(ang + 3 * k)))
                y = round(cy + rr * 1.1 * math.sin(math.radians(ang + 3 * k)) - 2 * k)
                if 0 <= x < W and 0 <= y < H and OUT[y, x]:
                    if k < 4:
                        twinkle(f, x, y, 1, c, "h")
                    elif (x + y + k) % 2 == 0:
                        P(f, x, y, "h" if k < 6 else "g")
        appear.append(f)
    loop = []
    for k in range(6):                      # 8 wedges turn 7.5 deg a frame: 6 frames = 45 deg = seamless
        f = blank(W, H)
        wedges(f, 8, 22.5 + 12 + 7.5 * k, 3, 56, 84, [("h", 0.25), ("g", 0.75)])
        x, y = corners[k % 4]
        twinkle(f, x, y, 2, "W", "n", "h")
        x, y = corners[(k + 2) % 4]
        twinkle(f, x, y, 0, "n")
        loop.append(f)
    a = Asset("Assets/Art/FX/fx_card_get.aseprite", W, H, ["fx"], preview_bg=fx.BG_UI)
    a.tag("appear", appear, 50)
    a.tag("loop", loop, 100)
    finish(a, [("appear", appear), ("loop", loop)])


ALL = dict(sling=sling, boss=boss, rune=rune_card, card=card)

if __name__ == "__main__":
    for n in [a for a in sys.argv[1:] if not a.startswith("--")] or list(ALL):
        ALL[n]()
        print("ok", n)
