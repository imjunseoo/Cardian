"""Remaining FX: chain, arcane, buff, guard, heal, dust, death, card_place, slot_fire.
Run: python ArtSource/fx/fx_rest.py [name ...]   (--look = only inspection strips)"""
import math
import random
import sys

import numpy as np

import fxkit as fx
from fxkit import K, T, blank, blit, P, disc, ring, circle, ray, twinkle, Asset, grid
from fx_core import finish, seg, diamond, rrect


# ============================================================== fx_chain 16x8  link(1) tip(1)
def chain():
    # link: seamless horizontal tile (pitch 16 = canvas width). Face-on ring + edge-on bar that passes
    # behind the ring's left wall, shows in the hole, and crosses in front of its right wall.
    link = grid("""
        .11111..........
        1effff1.........
        1e1111e111111111
        1f1e..eeeeeeeeee
        1d1d..dd11111ddd
        1c1111cccccccccc
        1cdddc1111111111
        .11111..........
    """)
    # tip: the chain dagger, pointing right; ring on the left takes the chain
    tip = grid("""
        ....11..........
        .11.1h1.........
        1dd11h111111....
        1d.1hgfffffff11.
        1c.1hgeeeeeedd11
        1cc11g1111111...
        .11.1g1.........
        ....11..........
    """)
    a = Asset("Assets/Art/FX/fx_chain.aseprite", 16, 8, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("link", [link], 100)
    a.tag("tip", [tip], 100)
    # look: three tiled links + tip
    row = blank(64, 8)
    for i in range(3):
        blit(row, link, i * 16, 0)
    blit(row, tip, 48, 0)
    finish(a, [("link", [link]), ("tip", [tip]), ("tiled", [row])])


# ============================================================== fx_arcane 32x32  play 6x50
RUNES = [
    grid("""
        1.
        11
        1.
        1.
    """),
    grid("""
        .1.
        1.1
        .1.
        .1.
    """),
    grid("""
        11
        .1
        11
        1.
    """),
    grid("""
        1.1
        .1.
        1.1
    """),
]


def rune(f, x, y, i, key):
    g = RUNES[i % len(RUNES)]
    h, w = g.shape
    for yy in range(h):
        for xx in range(w):
            if g[yy, xx] >= 0:
                P(f, x + xx, y + yy, key)


def arcane():
    W = H = 32
    cx, cy = 15, 15
    fr = []
    # F1: core burst + cross flare
    f = blank(W, H)
    disc(f, cx, cy, 5.2, "B")
    disc(f, cx, cy, 4, "C")
    disc(f, cx, cy, 2.5, "W")
    for d, L in ((0, 14), (180, 13), (90, 12), (-90, 13)):
        seg(f, cx, cy, d, 5, L, "WCB")
    for d in (45, 135, -45, -135):
        seg(f, cx, cy, d, 5, 9, "CB")
    fr.append(f)
    # F2: ring r=8, runes spark out of it
    f = blank(W, H)
    ring(f, cx, cy, 9, 7, "B")
    ring(f, cx, cy, 8, 7, "C")
    circle(f, cx, cy, 9, "W", arc=(190, 260))
    disc(f, cx, cy, 2.5, "C")
    P(f, cx, cy, "W")
    for i, (x, y) in enumerate(((cx + 9, cy - 9), (cx - 12, cy - 6), (cx + 10, cy + 6), (cx - 8, cy + 8))):
        rune(f, x, y, i, "C")
    fr.append(f)
    # F3: ring r=11 thin, swirl of runes rising
    f = blank(W, H)
    ring(f, cx, cy, 11.5, 10.5, "B")
    circle(f, cx, cy, 11, "C", arc=(180, 300))
    twinkle(f, cx, cy, 1, "C", "B")
    for i, (x, y) in enumerate(((cx + 10, cy - 12), (cx - 13, cy - 9), (cx + 12, cy + 3), (cx - 10, cy + 5))):
        rune(f, x, y, i, "C" if i % 2 == 0 else "B")
    fr.append(f)
    # F4: ring dashes, runes higher
    f = blank(W, H)
    for a0 in range(0, 360, 40):
        circle(f, cx, cy, 13, "A", arc=(a0, a0 + 20))
    for i, (x, y) in enumerate(((cx + 11, cy - 14), (cx - 14, cy - 12), (cx + 13, cy), (cx - 12, cy + 2))):
        rune(f, x, y, i, "B")
    twinkle(f, cx + 3, cy - 3, 1, "W", "C")
    fr.append(f)
    # F5: runes fade upward, twinkles
    f = blank(W, H)
    for i, (x, y) in enumerate(((cx + 11, cy - 15), (cx - 14, cy - 14))):
        rune(f, x, y, i, "A")
    twinkle(f, cx + 12, cy - 3, 1, "C", "B")
    twinkle(f, cx - 11, cy - 1, 0, "C")
    P(f, cx + 1, cy + 9, "B")
    fr.append(f)
    # F6: last motes
    f = blank(W, H)
    for x, y, k in ((cx + 12, cy - 15, "A"), (cx - 13, cy - 15, "A"), (cx + 13, cy - 5, "B"), (cx - 12, cy - 3, "A")):
        P(f, x, y, k)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_arcane.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 50)
    finish(a, [("play", fr)])


# ============================================================== fx_buff 32x32  play 6x60
def buff():
    W = H = 32
    cx, cy = 16, 16  # canvas centre = H(+7,+16); the blade is the column x=16
    fr = []

    def orbit(f, ccy, rx, ry, front, back, phase, runes_on=True):
        # ellipse orbit around a vertical blade: back half drawn first (dim), front half bright
        for t in range(0, 360, 4):
            x = cx + rx * math.cos(math.radians(t))
            y = ccy + ry * math.sin(math.radians(t))
            P(f, round(x), round(y), back if t > 180 else None)
        for t in range(0, 181, 4):
            x = cx + rx * math.cos(math.radians(t))
            y = ccy + ry * math.sin(math.radians(t))
            P(f, round(x), round(y), front)
        if runes_on:
            for k, t in enumerate((phase, phase + 180)):
                x = cx + rx * math.cos(math.radians(t))
                y = ccy + ry * math.sin(math.radians(t))
                rune(f, round(x) - 1, round(y) - 2, k + 1, "W" if 0 <= (t % 360) <= 180 else "C")

    # blade fitted to the heroine's buff pose (dot session): vertical, tip at canvas y 11, hilt y 19
    TIP, HILT = 11, 19
    # F1: glow appears on the blade
    f = blank(W, H)
    fx.line(f, cx, TIP + 2, cx, HILT, "C")
    fx.line(f, cx, TIP + 3, cx, HILT - 2, "W")
    twinkle(f, cx, 16, 1, "W", "C")
    fr.append(f)
    # F2: rune orbit spins up around the hand
    f = blank(W, H)
    orbit(f, HILT, 7, 2, "C", "A", 20)
    fx.line(f, cx, TIP + 1, cx, HILT, "B")
    fr.append(f)
    # F3: orbit climbs the blade
    f = blank(W, H)
    orbit(f, 16, 8, 2.5, "C", "A", 110)
    fx.line(f, cx, TIP, cx, HILT, "B")
    fx.line(f, cx, 14, cx, 17, "C")
    fr.append(f)
    # F4: orbit near the tip, tighter, sparks
    f = blank(W, H)
    orbit(f, TIP + 2, 6, 2, "C", "A", 200)
    fx.line(f, cx, TIP, cx, HILT, "C")
    for x, y in ((cx - 9, HILT + 1), (cx + 8, HILT + 3)):
        twinkle(f, x, y, 0, "C")
    fr.append(f)
    # F5: runes sink into the blade -> shine runs up it, big star at the tip
    f = blank(W, H)
    fx.line(f, cx, TIP, cx, HILT, "C")
    fx.line(f, cx, TIP, cx, TIP + 4, "W")
    twinkle(f, cx, TIP - 1, 2, "W", "C", "B")
    for x, y in ((cx - 6, TIP + 3), (cx + 6, TIP + 6)):
        twinkle(f, x, y, 1, "C", "B")
    fr.append(f)
    # F6: afterglow
    f = blank(W, H)
    twinkle(f, cx, TIP - 2, 1, "C", "B")
    for x, y, k in ((cx - 7, TIP + 1, "B"), (cx + 7, TIP + 3, "A"), (cx, HILT - 1, "A")):
        P(f, x, y, k)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_buff.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 60)
    finish(a, [("play", fr)])


# ============================================================== fx_guard 24x32  play 5x50
def guard():
    W, H = 24, 32
    # curved barrier plane in front of the hero, bulging toward the enemy (right)
    o = (6, 16, 15, 15, 0)
    fr = []
    # F1: a thin line of light where the barrier forms
    f = fx.moon(W, H, o, (5, 16, 14.8, 15.2, 0), [("W", 1.0)], arc=(-55, 55))
    fr.append(f)
    # F2: barrier unfolds
    f = fx.moon(W, H, o, (2, 16, 14, 15.5, 0), [("W", 0.25), ("C", 0.40), ("B", 0.35)], arc=(-75, 75))
    fr.append(f)
    # F3: full barrier with plate seams
    f = fx.moon(W, H, o, (1, 16, 14, 15.6, 0), [("W", 0.2), ("C", 0.35), ("B", 0.3), ("A", 0.15)], arc=(-80, 80))
    for y in (8, 15, 22):
        for x in range(W):
            if f[y, x] >= 0:
                f[y, x] = K["A"] if f[y, x] != K["W"] else K["C"]
    fr.append(f)
    # F4: plates split apart and drift forward
    f = blank(W, H)
    thin = fx.moon(W, H, o, (3, 16, 14.3, 15.4, 0), [("C", 0.45), ("B", 0.55)], arc=(-80, 80))
    for (y0, y1, dx) in ((0, 8, 1), (9, 15, 2), (16, 22, 2), (23, 32, 1)):
        sub = blank(W, H)
        sub[y0:y1] = thin[y0:y1]
        if dx == 2:
            sub[sub == K["C"]] = K["B"]
            sub[(sub == K["B"]) & (np.roll(sub, -1, axis=1) < 0)] = K["A"]
        blit(f, fx.shift(sub, dx, 0), 0, 0)
    fr.append(f)
    # F5: fragments
    f = blank(W, H)
    for x, y, k in ((20, 7, "B"), (21, 13, "A"), (22, 19, "B"), (20, 25, "A"), (17, 4, "A"), (18, 28, "A")):
        P(f, x, y, k)
        if k == "B":
            P(f, x, y + 1, "A")
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_guard.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 50)
    finish(a, [("play", fr)])


# ============================================================== fx_heal 24x32  play 8x60
def drop_shadow(img, key="p"):
    """1px shadow down-right in a dark teal: keeps a light shape readable on light ground haze
    and on the heroine's dark coat alike."""
    h, w = img.shape
    out = fx.blank(w + 1, h + 1)
    sh = fx.blank(w + 1, h + 1)
    blit(sh, img, 1, 1)
    sh[sh >= 0] = K[key]
    blit(out, sh, 0, 0)
    blit(out, img, 0, 0)
    return out


PLUS_S = drop_shadow(grid("""
    .w.
    wxw
    .w.
"""))
PLUS_L = drop_shadow(grid("""
    ..w..
    ..x..
    wxWxw
    ..x..
    ..w..
"""))


def heal():
    W, H = 24, 32
    fr = []
    # particles: (x, spawn_frame, start_y, speed px/frame, kind)
    parts = [(5, 0, 26, 3, "s"), (17, 0, 24, 3, "l"), (11, 1, 27, 4, "l"), (2, 2, 22, 3, "d"),
             (20, 2, 27, 3, "s"), (8, 3, 25, 4, "l"), (14, 3, 28, 3, "d"), (18, 4, 26, 4, "s"),
             (4, 4, 28, 3, "l"), (12, 5, 27, 3, "l")]
    for fi in range(8):
        f = blank(W, H)
        # glowing ellipse at the feet (first frames)
        if fi <= 3:
            rx = 5 + fi * 2
            ry = 1.5 + fi * 0.5
            for t in range(0, 360, 2):
                x = 11.5 + rx * math.cos(math.radians(t))
                y = 28.5 + ry * math.sin(math.radians(t))
                front = 0 < t < 180
                P(f, round(x), round(y), ("x" if front else "w") if fi < 2 else ("w" if front else "r"))
        for (x, sf, y0, sp, kind) in parts:
            age = fi - sf
            if age < 0:
                continue
            y = y0 - age * sp
            if y < -2:
                continue
            fading = y < 8 or age >= 5
            if kind == "l" and not fading:
                blit(f, PLUS_L, x - 2, y - 2)
            elif kind in ("l", "s") and not (fading and age >= 6):
                g = PLUS_S if not fading else fx.px.recolor(PLUS_S, {"x": "w", "w": "r"})
                blit(f, g, x - 1, y - 1)
            else:
                P(f, x, y, "r" if fading else "w")
                P(f, x + 1, y + 1, "p")
        fr.append(f)
    a = Asset("Assets/Art/FX/fx_heal.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 60)
    finish(a, [("play", fr)])


# ============================================================== fx_dust 16x8  play 5x60
def dust():
    # puffs kicked back (left) by a runner moving right; lit from the top-left
    frames = [
        """
        ................
        ................
        ................
        ................
        ................
        ..........677...
        .........66577..
        ........5455654.
        """,
        """
        ................
        ................
        ................
        ........77......
        ......776677....
        .....6765567....
        ....65544556....
        ...4543..34.....
        """,
        """
        ................
        ................
        ....77..........
        ..776677.677....
        .676556766567...
        .65544556545....
        ..43334.344.....
        ................
        """,
        """
        ................
        ..77............
        .6..6....6......
        6.5..5.66.6.....
        .5.4..5..5......
        ..4....4........
        ................
        ................
        """,
        """
        ..6.............
        ................
        5...4...........
        ........5.......
        ...4............
        ................
        ................
        ................
        """,
    ]
    fr = [grid(t) for t in frames]
    a = Asset("Assets/Art/FX/fx_dust.aseprite", 16, 8, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 60)
    finish(a, [("play", fr)])


# ============================================================== fx_death 32x32  play 8x60
GEAR = grid("""
    .h.
    hgh
    .h.
""")


def death():
    W = H = 32
    cx, cy = 16, 17  # enemy body centre at E(0,+12)
    rng = random.Random(7)
    fr = []
    # F1: body-sized flash covering the goblin
    f = blank(W, H)
    for y in range(H):
        for x in range(W):
            d = ((x - cx) / 7.5) ** 2 + ((y - cy) / 10.5) ** 2
            if d <= 1:
                f[y, x] = K["x"] if d > 0.55 else K["W"]
            elif d <= 1.25:
                f[y, x] = K["z"]
    fr.append(f)
    # particles for the dissolve
    motes = []  # rise: moss/mint motes
    for i in range(14):
        motes.append(dict(x=cx + rng.uniform(-7, 7), y=cy + rng.uniform(-9, 9), vx=rng.uniform(-0.6, 0.6),
                          vy=rng.uniform(-2.6, -1.4), k=rng.choice("zzyw")))
    gears = [dict(x=cx - 4, y=cy + 2, vx=-1.6, vy=-2.5), dict(x=cx + 5, y=cy - 2, vx=1.4, vy=-3.0)]
    puffs = [(cx - 5, cy + 6), (cx + 4, cy + 8), (cx, cy - 4), (cx + 6, cy - 6), (cx - 6, cy - 3)]
    for fi in range(1, 8):
        f = blank(W, H)
        # smoke puffs: grow then thin out (lavender, lit top-left)
        if fi <= 5:
            for j, (px_, py_) in enumerate(puffs):
                ox = (px_ - cx) * 0.25 * fi
                yy = py_ - fi * 1.0
                xx = px_ + ox
                if fi <= 3:
                    r = 1.4 + fi * 0.7
                    disc(f, xx, yy, r, "5")
                    disc(f, xx - 0.7, yy - 0.7, r - 0.9, "6")
                elif fi == 4:
                    disc(f, xx, yy, 2.2, "4")
                    disc(f, xx - 0.5, yy - 0.5, 1.2, "5")
                else:
                    P(f, round(xx), round(yy), "4")
                    P(f, round(xx) + 1, round(yy) - 1, "4")
        # remaining body chunk on frame 2 (breaking apart)
        if fi == 1:
            shell = blank(W, H)
            for y in range(H):
                for x in range(W):
                    d = ((x - cx) / 6.5) ** 2 + ((y - cy) / 9.5) ** 2
                    if d <= 1:
                        shell[y, x] = K["z"] if d > 0.6 else K["x"]
            for (x0, y0, x1, y1) in ((cx, cy - 10, cx - 2, cy - 2), (cx - 2, cy - 2, cx + 3, cy + 4),
                                     (cx + 3, cy + 4, cx + 1, cy + 10), (cx - 2, cy - 2, cx - 7, cy + 1),
                                     (cx + 3, cy + 4, cx + 7, cy + 2)):
                fx.line(shell, x0, y0, x1, y1, ".")
            blit(f, shell, 0, 0)
        for m in motes:
            x = m["x"] + m["vx"] * fi
            y = m["y"] + m["vy"] * fi
            if fi >= 6 and (int(m["x"] * 7) % 2 == 0):
                continue
            k = m["k"] if fi < 5 else ("y" if m["k"] in "zy" else "r")
            P(f, round(x), round(y), k)
            if fi <= 3:
                P(f, round(x), round(y) + 1, "y" if k != "w" else "r")  # short trail
        for g in gears:
            if fi > 6:
                continue
            x = g["x"] + g["vx"] * fi
            y = g["y"] + g["vy"] * fi + 0.55 * fi * fi
            blit(f, GEAR, round(x) - 1, round(y) - 1)
        fr.append(f)
    a = Asset("Assets/Art/FX/fx_death.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", fr, 60)
    finish(a, [("play", fr)])


def brackets_ui(f, x0, y0, x1, y1, key, L):
    for (x, y, sx, sy) in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
        for i in range(L):
            P(f, x + sx * i, y, key)
            P(f, x, y + sy * i, key)


# ============================================================== UI fx_card_place 84x108  play 5x40
def card_place():
    W, H = 84, 108
    # card 72x96 sits centred: x 6..77, y 6..101
    fr = []
    f = blank(W, H)
    rrect(f, 5, 5, 78, 102, "W", r=3)
    rrect(f, 4, 4, 79, 103, "C", r=4)
    for x, y in ((5, 5), (78, 5), (5, 102), (78, 102)):
        twinkle(f, x, y, 2, "W", "C", "B")
    fr.append(f)
    f = blank(W, H)
    rrect(f, 3, 3, 80, 104, "C", r=4)
    rrect(f, 2, 2, 81, 105, "B", r=5)
    for x, y in ((3, 3), (80, 3), (3, 104), (80, 104)):
        twinkle(f, x, y, 1, "W", "C")
    fr.append(f)
    f = blank(W, H)
    rrect(f, 1, 1, 82, 106, "B", r=5)
    for y in range(1, 107):  # break the long sides into dashes
        if (y // 6) % 2:
            for x in (1, 82):
                f[y, x] = T
    for x in range(1, 83):
        if (x // 6) % 2:
            for y in (1, 106):
                f[y, x] = T
    fr.append(f)
    f = blank(W, H)
    brackets_ui(f, 0, 0, 83, 107, "A", 6)
    fr.append(f)
    f = blank(W, H)
    brackets_ui(f, 0, 0, 83, 107, "A", 2)
    fr.append(f)
    a = Asset("Assets/Art/FX/fx_card_place.aseprite", W, H, ["fx"], preview_bg=fx.BG_UI)
    a.tag("play", fr, 40)
    finish(a, [("play", fr)])


# ============================================================== UI fx_slot_fire 84x108  play 6x50
def slot_fire():
    W, H = 84, 108
    rng = random.Random(5)
    sparks = [dict(x=rng.randrange(10, 74), y=rng.randrange(70, 100), v=rng.uniform(9, 15), s=rng.randrange(0, 2))
              for _ in range(12)]
    fr = []
    for fi in range(6):
        f = blank(W, H)
        if fi == 0:
            rrect(f, 0, 0, 83, 107, "W", r=4)
            rrect(f, 1, 1, 82, 106, "W", r=3)
            rrect(f, 2, 2, 81, 105, "n", r=3)
            rrect(f, 3, 3, 80, 104, "h", r=3)
        elif fi == 1:
            rrect(f, 0, 0, 83, 107, "n", r=4)
            rrect(f, 1, 1, 82, 106, "h", r=3)
        elif fi == 2:
            rrect(f, 0, 0, 83, 107, "h", r=4)
        elif fi == 3:
            rrect(f, 0, 0, 83, 107, "g", r=4)
            for y in range(0, 108):
                if (y // 5) % 2:
                    f[y, 0] = T
                    f[y, 83] = T
            for x in range(0, 84):
                if (x // 5) % 2:
                    f[0, x] = T
                    f[107, x] = T
        # corner sparkles on the first frames
        if fi in (0, 1):
            for x, y in ((4, 4), (79, 4), (4, 103), (79, 103)):
                twinkle(f, x, y, 2 - fi, "W", "n", "h")
        # light sweep travelling up the card
        sweep = {0: 96, 1: 68, 2: 40, 3: 14}
        if fi in sweep:
            y = sweep[fi]
            inset = 6 + fi * 6
            fx.line(f, inset, y, 83 - inset, y, "W" if fi < 2 else "n")
            fx.line(f, inset + 4, y + 1, 79 - inset, y + 1, "n" if fi < 2 else "h")
            if fi < 2:
                fx.line(f, inset + 10, y + 2, 73 - inset, y + 2, "h")
        # rising sparks over the card
        if fi >= 1:
            for s in sparks:
                if s["s"] > fi:
                    continue
                age = fi - s["s"]
                y = s["y"] - age * s["v"]
                if y < 6:
                    continue
                head = "W" if age <= 1 else ("n" if age <= 3 else "h")
                tail = "n" if age <= 1 else ("h" if age <= 3 else "g")
                L = 3 if age <= 2 else 2
                P(f, s["x"], round(y), head)
                for i in range(1, L + 1):
                    P(f, s["x"], round(y) + i, tail)
        fr.append(f)
    a = Asset("Assets/Art/FX/fx_slot_fire.aseprite", W, H, ["fx"], preview_bg=fx.BG_UI)
    a.tag("play", fr, 50)
    finish(a, [("play", fr)])


ALL = dict(chain=chain, arcane=arcane, buff=buff, guard=guard, heal=heal, dust=dust, death=death,
           card_place=card_place, slot_fire=slot_fire)

if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if not a.startswith("--")] or list(ALL)
    for n in names:
        ALL[n]()
        print("ok", n)
