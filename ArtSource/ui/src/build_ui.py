"""build_ui.py - builds every Assets/Art/UI/*.aseprite from code (UI grid).

Run:  python ArtSource/ui/src/build_ui.py [name ...]
Spec: Docs/UI_SPEC.md (sizes, tags, 9-slice borders, colours).
"""
from __future__ import annotations

import sys

import numpy as np

from uilib import (K, T, asset, bevel, blank, blit, brackets, dashed_rect, disc, export, line,
                   mirror_half, outline, parse, put, rect, ring, rivet)

OUT = "Assets/Art/UI/"


def sl9(name, w, h, l, t, r, b):
    return dict(name=name, rect=(0, 0, w, h), center=(l, t, w - l - r, h - t - b))


# ------------------------------------------------------------------ panels
def panel_dark():
    img = blank(24, 24)
    rect(img, 0, 0, 24, 24, "1")
    bevel(img, 0, 0, 24, 24, "0", "c", "b", "a", ch=1)
    ring(img, 2, 2, 20, 20, "b")
    ring(img, 3, 3, 18, 18, "0")
    rect(img, 4, 4, 16, 16, "1")
    for (x, y) in ((1, 1), (21, 1), (1, 21), (21, 21)):
        rivet(img, x, y)
    a = asset(OUT + "ui_panel_dark.aseprite", 24, 24)
    a.add(img)
    export(a, [sl9("panel", 24, 24, 6, 6, 6, 6)])


def panel():
    img = blank(24, 24)
    rect(img, 0, 0, 24, 24, "a")
    bevel(img, 0, 0, 24, 24, "0", "1", "a", "b", ch=1)
    a = asset(OUT + "ui_panel.aseprite", 24, 24)
    a.add(img)
    export(a, [sl9("panel", 24, 24, 6, 6, 6, 6)])


def frame():
    img = blank(24, 24)
    bevel(img, 0, 0, 24, 24, "0", "c", "b", "a", ch=1)
    ring(img, 2, 2, 20, 20, "b")
    ring(img, 3, 3, 18, 18, "0")
    img[4:20, 4:20] = T
    for (x, y) in ((1, 1), (21, 1), (1, 21), (21, 21)):
        rivet(img, x, y)
    a = asset(OUT + "ui_frame.aseprite", 24, 24)
    a.add(img)
    export(a, [sl9("frame", 24, 24, 4, 4, 4, 4)])


# ------------------------------------------------------------------ buttons
def button_img(state):
    img = blank(48, 20)
    pal = {"normal": ("d", "c", "b", "a", "0"), "hover": ("e", "d", "c", "b", "0"),
           "pressed": ("c", "b", "a", "a", "0"), "disabled": ("4", "3", "2", "2", "0")}[state]
    hi, face, sh, depth, o = pal
    if state == "pressed":
        top, d = 2, 0
    else:
        top, d = 0, 2
    h = 20 - top
    bevel(img, 0, top, 48, h, o, hi, face, sh, ch=1)
    # depth band at the bottom (rows above the bottom outline)
    for i in range(d):
        rect(img, 1, 20 - 2 - i, 46, 1, depth)
    if d:
        rect(img, 1, 20 - 2 - d, 46, 1, sh)
    return img


def button():
    a = asset(OUT + "ui_button.aseprite", 48, 20)
    for s in ("normal", "hover", "pressed", "disabled"):
        a.tag(s, [button_img(s)], 100)
    export(a, [sl9("button", 48, 20, 4, 4, 4, 6)])


def start_img(state):
    img = blank(96, 40)
    pal = {"normal": ("n", "h", "g", "i", "0"), "hover": ("n", "h", "g", "i", "B"),
           "pressed": ("h", "h", "g", "i", "0"), "disabled": ("4", "3", "2", "1", "0")}[state]
    hi, face, sh, depth, o = pal
    top = 2 if state == "pressed" else 0
    dep = 1 if state == "pressed" else 3
    bevel(img, 0, top, 96, 40 - top, o, hi, face, sh, ch=2, inner=1)
    # second highlight row
    rect(img, 2, top + 2, 92, 1, hi if state != "pressed" else face)
    # depth
    for i in range(dep):
        rect(img, 2, 40 - 2 - i, 92, 1, depth)
    rect(img, 1, 40 - 2 - dep, 94, 1, sh)
    # end plates with rivets (fusion-punk)
    plate = sh
    for x0 in (4, 84):
        rect(img, x0, top + 4, 8, 40 - top - 4 - dep - 3, plate)
        rect(img, x0, top + 4, 8, 1, depth)
        for yy in (top + 7, 40 - dep - 8):
            put(img, x0 + 3, yy, hi)
            put(img, x0 + 4, yy, hi)
            put(img, x0 + 3, yy + 1, hi)
            put(img, x0 + 4, yy + 1, depth)
        # chevron pointing inward
        cx = x0 + 3
        mid = top + (40 - top - dep) // 2
        for k in range(3):
            if x0 < 48:
                put(img, cx - 1 + k, mid - 2 + k, hi)
                put(img, cx - 1 + k, mid + 2 - k, hi)
            else:
                put(img, cx + 2 - k, mid - 2 + k, hi)
                put(img, cx + 2 - k, mid + 2 - k, hi)
    if state == "hover":  # cyan glint on the top highlight
        rect(img, 14, top + 1, 6, 1, "C")
    return img


def button_start():
    a = asset(OUT + "ui_button_start.aseprite", 96, 40)
    for s in ("normal", "hover", "pressed", "disabled"):
        a.tag(s, [start_img(s)], 100)
    export(a)


# ------------------------------------------------------------------ cards
TYPES = {  # light, mid, dark, plate
    "attack": ("m", "l", "k", "k"),
    "buff": ("n", "h", "g", "i"),
    "defense": ("r", "q", "p", "o"),
}


def card_frame_img(kind):
    lt, md, dk, pl = TYPES[kind]
    img = blank(72, 96)
    # band
    rect(img, 0, 0, 72, 96, md)
    rect(img, 1, 1, 70, 1, lt)
    rect(img, 1, 1, 1, 94, lt)
    rect(img, 1, 94, 70, 1, dk)
    rect(img, 70, 1, 1, 94, dk)
    rect(img, 0, 0, 72, 96, "0", fill=False)
    for (x, y) in ((0, 0), (71, 0), (0, 95), (71, 95)):
        put(img, x, y, ".")
    # name plate 3..14
    rect(img, 3, 3, 66, 12, pl)
    rect(img, 3, 3, 66, 1, md)            # plate top light edge
    put(img, 3, 3, pl)
    put(img, 68, 3, pl)
    # art window border + transparent window
    rect(img, 3, 15, 66, 50, "0", fill=False)
    img[16:64, 4:68] = T
    # parchment 65..92
    rect(img, 3, 65, 66, 28, "s")
    rect(img, 3, 65, 1, 28, "t")
    rect(img, 68, 65, 1, 28, "t")
    rect(img, 3, 92, 66, 1, "t")
    rect(img, 4, 65, 64, 1, "7")         # top paper highlight
    # type tag plate (4,54,22,10) overlapping the art corner
    rect(img, 4, 54, 22, 10, pl)
    rect(img, 4, 54, 22, 1, "0")
    rect(img, 25, 54, 1, 10, "0")
    rect(img, 5, 55, 20, 1, md)
    # corner rivets on the band
    for (x, y) in ((1, 1), (69, 1), (1, 93), (69, 93)):
        if kind == "buff":
            rivet(img, x, y, "g", "i")
        else:
            rivet(img, x, y, "h", "g")
    # small gem at bottom centre of band
    put(img, 35, 94, lt)
    put(img, 36, 94, lt)
    put(img, 35, 95, "0")
    put(img, 36, 95, "0")
    return img


def card_frames():
    for kind in TYPES:
        a = asset(OUT + f"card_frame_{kind}.aseprite", 72, 96)
        a.add(card_frame_img(kind))
        export(a)


def card_back():
    img = blank(72, 96)
    rect(img, 0, 0, 72, 96, "a")
    # lattice
    for y in range(96):
        for x in range(72):
            if (x + y) % 8 == 0 or (x - y) % 8 == 0:
                img[y, x] = K["b"]
    # band
    ring(img, 1, 1, 70, 94, "c")
    ring(img, 2, 2, 68, 92, "b")
    rect(img, 1, 94, 70, 1, "1")
    rect(img, 70, 1, 1, 94, "1")
    ring(img, 3, 3, 66, 90, "h")
    rect(img, 3, 92, 66, 1, "g")
    rect(img, 68, 3, 1, 90, "g")
    ring(img, 4, 4, 64, 88, "1")
    rect(img, 0, 0, 72, 96, "0", fill=False)
    for (x, y) in ((0, 0), (71, 0), (0, 95), (71, 95)):
        put(img, x, y, ".")
    # emblem: brass ring + crescent + rune gem
    cx, cy = 36, 48
    disc(img, cx, cy, 13, "0")
    disc(img, cx, cy, 12, "g")
    disc(img, cx, cy, 11, "h", 9.6)
    disc(img, cx, cy, 9.6, "1")
    # crescent (silver) : big disc minus offset disc
    cres = blank(72, 96)
    disc(cres, cx - 1, cy, 7.5, "e")
    hole = blank(72, 96)
    disc(hole, cx + 2.5, cy - 1.5, 6.5, "e")
    cres[hole >= 0] = T
    m = (cres >= 0)
    img[m] = K["e"]
    # light rim on the outer-left of crescent
    edge = m & ~np.roll(m, 1, axis=1)
    img[edge] = K["f"]
    # rune gem
    put(img, cx + 3, cy, "B")
    put(img, cx + 4, cy, "B")
    put(img, cx + 3, cy - 1, "C")
    put(img, cx + 4, cy + 1, "A")
    put(img, cx + 3, cy + 1, "B")
    put(img, cx + 4, cy - 1, "B")
    # ring ticks (gear teeth)
    for ang in range(0, 360, 45):
        r = np.deg2rad(ang)
        tx, ty = int(round(cx - 0.5 + 12.5 * np.cos(r))), int(round(cy - 0.5 + 12.5 * np.sin(r)))
        put(img, tx, ty, "h")
    for (x, y) in ((1, 1), (69, 1), (1, 93), (69, 93)):
        rivet(img, x, y)
    a = asset(OUT + "card_back.aseprite", 72, 96)
    a.add(img)
    export(a)


# ------------------------------------------------------------------ slot
def slot_img(state):
    img = blank(84, 108)
    band = {"empty": ("b", "a", "1"), "ready": ("b", "a", "1"), "hover": ("C", "B", "A"),
            "filled": ("n", "h", "g"), "target": ("m", "l", "k")}[state]
    hi, md, sh = band
    rect(img, 0, 0, 84, 108, md)
    rect(img, 1, 1, 82, 1, hi)
    rect(img, 1, 1, 1, 106, hi)
    rect(img, 1, 106, 82, 1, sh)
    rect(img, 82, 1, 1, 106, sh)
    rect(img, 0, 0, 84, 108, "0", fill=False)
    for (x, y) in ((0, 0), (83, 0), (0, 107), (83, 107)):
        put(img, x, y, ".")
    ring(img, 3, 3, 78, 102, "0")
    # recess
    rect(img, 4, 4, 76, 100, "1")
    rect(img, 4, 4, 76, 1, "0")
    rect(img, 4, 4, 1, 100, "0")
    rect(img, 4, 103, 76, 1, "2")
    rect(img, 79, 4, 1, 100, "2")
    if state in ("empty", "ready", "target"):
        dash = {"empty": "3", "ready": "A", "target": "k"}[state]
        brk = {"empty": "4", "ready": "B", "target": "l"}[state]
        dashed_rect(img, 7, 7, 70, 94, dash, 2, 3)
        brackets(img, 7, 7, 70, 94, brk, 6)
    if state == "hover":
        ring(img, 4, 4, 76, 100, "B")
        ring(img, 5, 5, 74, 98, "A")
        brackets(img, 7, 7, 70, 94, "C", 7)
    if state == "target":
        ring(img, 4, 4, 76, 100, "l")
    # rivets
    rv = {"filled": ("W", "n"), "hover": ("W", "C"), "target": ("n", "m")}.get(state, ("h", "g"))
    for (x, y) in ((1, 1), (81, 1), (1, 105), (81, 105)):
        rivet(img, x, y, *rv)
    return img


def slot():
    a = asset(OUT + "ui_slot.aseprite", 84, 108)
    for s in ("empty", "ready", "hover", "filled", "target"):
        a.tag(s, [slot_img(s)], 100)
    export(a)


# ------------------------------------------------------------------ card highlight
def card_hl():
    a = asset(OUT + "ui_card_hl.aseprite", 80, 104)
    # card sits at (4,4)-(75,99)
    img = blank(80, 104)
    ring(img, 3, 3, 74, 98, "6")
    for (x, y) in ((3, 3), (76, 3), (3, 100), (76, 100)):
        put(img, x, y, ".")
    a.tag("hover", [img], 100)

    def thick(key, brk):
        im = blank(80, 104)
        ring(im, 2, 2, 76, 100, key, 2)
        for (x, y) in ((2, 2), (77, 2), (2, 101), (77, 101)):
            put(im, x, y, ".")
        brackets(im, 0, 0, 80, 104, brk, 8)
        brackets(im, 1, 1, 78, 102, brk, 2)
        return im

    sel = thick("B", "C")
    for (x, y) in ((0, 0), (79, 0), (0, 103), (79, 103)):
        put(sel, x, y, "W")
    a.tag("select", [sel], 100)
    a.tag("invalid", [thick("l", "m")], 100)
    export(a)


# ------------------------------------------------------------------ bars
def bar_frame(ring_hi, ring_sh):
    img = blank(16, 10)
    rect(img, 0, 0, 16, 10, "0")
    rect(img, 1, 1, 14, 1, ring_hi)
    rect(img, 1, 1, 1, 8, ring_hi)
    rect(img, 1, 8, 14, 1, ring_sh)
    rect(img, 14, 1, 1, 8, ring_sh)
    rect(img, 2, 2, 12, 6, "1")
    rect(img, 2, 2, 12, 1, "0")
    for (x, y) in ((0, 0), (15, 0), (0, 9), (15, 9)):
        put(img, x, y, ".")
    return img


def bar_fill(rows):
    img = blank(16, 10)
    for i, k in enumerate(rows):
        rect(img, 2, 2 + i, 12, 1, k)
    return img


def hp_bar():
    a = asset(OUT + "ui_hp_bar.aseprite", 16, 10)
    a.tag("frame", [bar_frame("h", "g")], 100)
    a.tag("fill", [bar_fill("xwrrqq")], 100)
    a.tag("fill_enemy", [bar_fill("nmllkk")], 100)
    a.tag("fill_lag", [bar_fill("W77766")], 100)
    export(a, [sl9("bar", 16, 10, 2, 2, 2, 2)])


def timer_bar():
    a = asset(OUT + "ui_timer_bar.aseprite", 16, 10)
    a.tag("frame", [bar_frame("c", "a")], 100)
    a.tag("fill", [bar_fill("CBBBAA")], 100)
    a.tag("fill_warn", [bar_fill("nhhhgg")], 100)
    a.tag("fill_danger", [bar_fill("mllkkk")], 100)
    export(a, [sl9("bar", 16, 10, 2, 2, 2, 2)])


# ------------------------------------------------------------------ keys
LETTERS = {  # 5x7, scaled x2 -> 10x14
    "w": ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#"],
    "a": [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    "s": [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
    "d": ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."],
}


def key_img(letter, state):
    img = blank(40, 40)
    if state == "done":
        top, dep = 5, 1
        o, body, bot, face, hi, ink = "0", "A", "a", "C", "W", "a"
    elif state == "fail":
        top, dep = 2, 4
        o, body, bot, face, hi, ink = "0", "l", "k", "m", "n", "k"
    else:
        top, dep = 2, 4
        o, body, bot, face, hi, ink = "0", "d", "c", "e", "f", "1"
    h = 38 - top  # cap spans rows top..37
    bevel(img, 2, top, 36, h, o, body, body, body, ch=2, inner=1)
    rect(img, 3, top + 1, 34, h - 2, body)
    # front (bottom) face
    rect(img, 3, 37 - 1 - dep, 34, dep, bot)
    rect(img, 35, top + 1, 2, h - 2, bot)  # right side darker
    # top face
    fx, fy, fw, fh = 5, top + 2, 30, h - 4 - dep
    rect(img, fx, fy, fw, fh, face)
    rect(img, fx, fy, fw, 1, hi)
    rect(img, fx, fy, 1, fh, hi)
    put(img, fx, fy + fh - 1, face)
    # letter (5x7 x2) centred on top face
    lx = fx + (fw - 10) // 2
    ly = fy + (fh - 14) // 2
    for r, row in enumerate(LETTERS[letter]):
        for c, ch in enumerate(row):
            if ch == "#":
                rect(img, lx + 2 * c, ly + 2 * r, 2, 2, ink)
    if state == "fail":  # crack
        pts = [(31, fy), (29, fy + 4), (30, fy + 7), (27, fy + 11), (28, fy + 14)]
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            line(img, x0, y0, x1, y1, "k")
    if state == "done":  # small check sparkle top-right
        put(img, 33, fy + 1, "W")
    return img


def focus_img():
    img = blank(40, 40)
    ring(img, 0, 0, 40, 40, "B", 2)
    for (x, y) in ((0, 0), (39, 0), (0, 39), (39, 39)):
        put(img, x, y, ".")
    brackets(img, 0, 0, 40, 40, "C", 6)
    for (x, y) in ((0, 0), (39, 0), (0, 39), (39, 39)):
        put(img, x, y, ".")
    return img


def keys():
    a = asset(OUT + "ui_key.aseprite", 40, 40)
    for st in ("", "_done", "_fail"):
        for L in "wasd":
            a.tag(L + st, [key_img(L, st.strip("_") or "normal")], 100)
    a.tag("focus", [focus_img()], 100)
    export(a)


# ------------------------------------------------------------------ popup digits
DIGITS = {  # 5x7 (or narrower) bitmaps, drawn x2 -> 2px strokes
    "0": [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."],
    "1": [".#.", "##.", ".#.", ".#.", ".#.", ".#.", "###"],
    "2": [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
    "3": ["####.", "....#", "....#", ".###.", "....#", "....#", "####."],
    "4": ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."],
    "5": ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
    "6": [".###.", "#....", "#....", "####.", "#...#", "#...#", ".###."],
    "7": ["#####", "....#", "...#.", "..#..", "..#..", "..#..", "..#.."],
    "8": [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
    "9": [".###.", "#...#", "#...#", ".####", "....#", "....#", ".###."],
    "+": [".....", "..#..", "..#..", "#####", "..#..", "..#..", "....."],
    "-": [".....", ".....", ".....", "#####", ".....", ".....", "....."],
    "!": ["#", "#", "#", "#", "#", ".", "#"],
}
GLYPHS = "0123456789+-!"
DIGIT_COLORS = {  # tag: (light upper half, darker lower half)
    "white": ("W", "e"), "big": ("n", "h"), "hurt": ("m", "l"),
    "heal": ("x", "w"), "block": ("f", "d"), "counter": ("C", "B"),
}
DIGIT_W, DIGIT_H = 12, 17  # canvas: 1px outline around a 10x14 glyph + 1px drop row


def digit_img(ch, light, low):
    rows = DIGITS[ch]
    g = blank(DIGIT_W, DIGIT_H)
    for r, row in enumerate(rows):
        for c, v in enumerate(row):
            if v == "#":
                rect(g, 1 + 2 * c, 1 + 2 * r, 2, 2, light if r < 4 else low)
    g = outline(g, "0", diag=True)
    # drop shadow row under the outline (0,+1)
    m = g >= 0
    sh = np.zeros_like(m)
    sh[1:, :] = m[:-1, :]
    g[sh & ~m] = K["0"]
    return g


def digits():
    a = asset(OUT + "ui_digits.aseprite", DIGIT_W, DIGIT_H)
    for tag, (lt, lo) in DIGIT_COLORS.items():
        a.tag(tag, [digit_img(ch, lt, lo) for ch in GLYPHS], 100)
    export(a)


# ------------------------------------------------------------------ portrait backdrop
BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0


PORTRAIT_BG = {  # name: (top band, bottom band = silhouettes, corner vignette)
    "lavender": ("6", "5", "4"),   # v1.5 (ok for the old portrait; v3 hair is too close)
    "dusk": ("4", "3", "2"),       # dusk violet: light hair pops, navy coat still reads
    "forest": ("q", "p", "o"),     # forest teal: complements the blue hair
    "rose": ("9", "v", "k"),       # rose: warm against cool hair
}


def portrait_bg_img(scheme="lavender"):
    """112x112 backdrop: two calm bands with a short dithered fog line, distant tree/pillar silhouettes,
    soft darker bottom corners. Behind portraits with transparent bg (Riet, NPCs)."""
    top, bot, vig = PORTRAIT_BG[scheme]
    W = H = 112
    img = blank(W, H)
    yy, xx = np.mgrid[0:H, 0:W]
    # two calm bands: 6 above, 5 below, with a short 8-row dithered fog line (rows 58..65)
    t = np.clip((yy - 57) / 9.0, 0, 1)
    img[:, :] = K[top]
    img[t > BAYER4[yy % 4, xx % 4]] = K[bot]
    # distant tree crowns + ruin pillars rising out of the fog, solid 5 (no dither noise behind the hair)
    sil = blank(W, H)
    for (x0, w, top_) in ((5, 6, 34), (15, 3, 46), (93, 7, 30), (104, 4, 44)):
        rect(sil, x0, top_, w, H - top_, bot)
    disc(sil, 8, 30, 10, bot)
    disc(sil, 100, 26, 11, bot)
    disc(sil, 109, 40, 6, bot)
    img[sil >= 0] = K[bot]
    # small soft vignette (4) in the bottom corners only
    d = np.minimum(np.hypot(xx - 0, yy - 111), np.hypot(xx - 111, yy - 111))
    v = np.clip((22 - d) / 22.0, 0, 1)
    img[v > BAYER4[yy % 4, xx % 4]] = K[vig]
    return img


def portrait_bg():
    # v1.7: "dusk" — portrait v3's blue-silver hair was lost on lavender (see previews/ui/portrait_bg_compare.png)
    a = asset(OUT + "ui_portrait_bg.aseprite", 112, 112)
    a.add(portrait_bg_img("dusk"))
    export(a)


# ------------------------------------------------------------------ icons (16x16 layers)
def icon_hp(heal=False):
    img = mirror_half("""
        ........
        ........
        ...kkk..
        ..klllk.
        .klllllk
        .kllllll
        .kllllll
        ..klllll
        ...kllll
        ....klll
        .....kll
        ......kl
        .......k
        ........
        ........
        ........
    """)
    if heal:
        img[img == K["k"]] = K["p"]
        img[img == K["l"]] = K["r"]
        put(img, 3, 3, "w"); put(img, 4, 3, "w"); put(img, 2, 4, "w"); put(img, 3, 4, "x")
        # white cross
        for (x, y) in ((7, 5), (8, 5), (7, 6), (8, 6), (5, 7), (6, 7), (7, 7), (8, 7), (9, 7), (10, 7),
                       (5, 8), (6, 8), (7, 8), (8, 8), (9, 8), (10, 8), (7, 9), (8, 9), (7, 10), (8, 10)):
            put(img, x, y, "W")
    else:
        put(img, 3, 3, "m"); put(img, 4, 3, "m"); put(img, 2, 4, "m"); put(img, 3, 4, "n")
        put(img, 2, 5, "m")
        for (x, y) in ((12, 6), (12, 7), (11, 8), (10, 9), (9, 10)):
            put(img, x, y, "k")
    return img


def icon_block():
    img = mirror_half("""
        ........
        .0000000
        .0hhhhhh
        .0hddddd
        .0hdeeee
        .0hdeeec
        .0hdeeec
        .0hdeeec
        ..0hdeec
        ..0hdeec
        ...0hdec
        ...0hhde
        ....0hhd
        .....0hh
        ......00
        ........
    """)
    # shade right half
    for y in range(16):
        for x in range(8, 16):
            if img[y, x] == K["e"]:
                img[y, x] = K["d"]
            elif img[y, x] == K["d"]:
                img[y, x] = K["c"]
            elif img[y, x] == K["h"]:
                img[y, x] = K["g"]
    put(img, 4, 4, "f"); put(img, 5, 4, "f"); put(img, 4, 5, "f")
    return img


def sword_shape(img, flip=False, blade="f", edge="e", dark="d"):
    s = blank(16, 16)
    for i in range(9):  # blade from (13,2) down-left to (5,10)
        put(s, 13 - i, 2 + i, blade)
        put(s, 12 - i, 2 + i, edge)
        put(s, 13 - i, 3 + i, dark)
    put(s, 14, 1, "W")
    # guard (perpendicular)
    for k in range(-3, 4):
        put(s, 4 + k, 10 + k, "h")
    put(s, 1, 7, "g"); put(s, 7, 13, "g")
    # grip + pommel
    put(s, 3, 12, "i"); put(s, 2, 13, "i")
    put(s, 1, 14, "h")
    s = outline(s, "0")
    if flip:
        s = s[:, ::-1].copy()
    blit(img, s, 0, 0)
    return img


def icon_sword():
    return sword_shape(blank(16, 16))


def icon_parry():
    img = blank(16, 16)
    sword_shape(img, flip=True)
    sword_shape(img, flip=False)
    # spark at the cross
    for (x, y, k) in ((8, 5, "n"), (7, 5, "n"), (8, 4, "W"), (7, 4, "W"), (9, 6, "n"), (6, 6, "n"),
                      (8, 3, "n"), (7, 3, "n")):
        put(img, x, y, k)
    return img


def icon_magic():
    img = mirror_half("""
        .......A
        .......B
        .......B
        ......AB
        ......BC
        .....ABC
        ..AABBCC
        AABBCCCW
        ..AABBCC
        .....ABC
        ......BC
        ......AB
        .......B
        .......B
        .......A
        ........
    """)
    return img


def icon_rune():
    img = blank(16, 16)
    disc(img, 8, 8, 7.5, "1")
    disc(img, 8, 8, 7.5, "A", 6.3)
    disc(img, 8, 8, 6.3, "a")
    # rune glyph (vertical stave + two branches)
    for y in range(4, 13):
        put(img, 8, y, "B")
    for k in range(3):
        put(img, 9 + k, 5 + k, "C")
        put(img, 7 - k, 8 + k, "B")
    put(img, 8, 4, "C")
    put(img, 5, 5, "A"); put(img, 4, 6, "A")
    return outline(img, "0")


def icon_hone():
    img = blank(16, 16)
    # whetstone block
    rect(img, 2, 9, 12, 5, "4")
    rect(img, 2, 9, 12, 1, "6")
    rect(img, 2, 9, 1, 5, "5")
    rect(img, 2, 13, 12, 1, "3")
    # blade sliding on it
    for i in range(10):
        put(img, 3 + i, 7 - i // 3, "f")
        put(img, 3 + i, 8 - i // 3, "d")
    img = outline(img, "0")
    for (x, y, k) in ((12, 2, "W"), (13, 3, "n"), (11, 3, "n"), (12, 4, "n"), (12, 1, "n"), (14, 5, "h")):
        put(img, x, y, k)
    return img


def icon_deck():
    img = blank(16, 16)
    for (x, y) in ((5, 1), (4, 2), (3, 3)):
        r = blank(16, 16)
        rect(r, x, y, 9, 12, "b")
        rect(r, x, y, 9, 12, "0", fill=False)
        rect(r, x + 1, y + 1, 7, 1, "c")
        blit(img, r, 0, 0)
    rect(img, 5, 6, 5, 5, "a")
    put(img, 7, 7, "h"); put(img, 6, 8, "h"); put(img, 8, 8, "h"); put(img, 7, 9, "h")
    put(img, 7, 8, "B")
    return img


def icon_discard():
    img = blank(16, 16)
    a = blank(16, 16)
    rect(a, 2, 4, 8, 11, "5")
    rect(a, 2, 4, 8, 11, "0", fill=False)
    rect(a, 3, 5, 6, 1, "6")
    blit(img, a, 0, 0)
    b = blank(16, 16)
    # tilted card (parallelogram)
    for r in range(10):
        off = r // 3
        rect(b, 7 + 2 - off, 2 + r, 7, 1, "6")
    b = outline(b, "0")
    blit(img, b, 0, 0)
    put(img, 9, 4, "7"); put(img, 10, 4, "7")
    return img


def icon_turn():
    img = mirror_half("""
        ........
        .0000000
        .0hhhhhh
        .0gggggg
        ..0eeeee
        ...0nnnn
        ....0nnn
        .....0nn
        .....0en
        ....0eee
        ...0eeen
        ..0eennn
        .0gggggg
        .0hhhhhh
        .0000000
        ........
    """)
    return img


def icons():
    import field_ui as FU
    a = asset(OUT + "ui_icons.aseprite", 16, 16,
              layers=["hp", "heart", "block", "sword", "magic", "rune", "hone", "parry", "deck", "discard", "turn"]
              + list(FU.NEW_ICONS))
    cels = {"hp": icon_hp(), "heart": icon_hp(heal=True), "block": icon_block(), "sword": icon_sword(),
            "magic": icon_magic(), "rune": icon_rune(), "hone": icon_hone(), "parry": icon_parry(),
            "deck": icon_deck(), "discard": icon_discard(), "turn": icon_turn()}
    cels.update({k: f() for k, f in FU.NEW_ICONS.items()})
    a.add(cels)
    from uilib import px
    px.export(a, "ui", build=True, previews=False)
    # preview: one cell per layer
    frames = [cels[n] for n in a.layers]
    im = px.strip(frames, 6, labels=a.layers)
    import os
    os.makedirs(px.PREVIEWS, exist_ok=True)
    im.save(os.path.join(px.PREVIEWS, "ui", "ui_icons.png"))



# ------------------------------------------------------------------ region panels (user chose 2안 머리띠)
def region_panels():
    import region_panels as RP
    spec = RP.VARIANTS["2_header"]
    names = {"A": "ui_panel_inventory", "B": "ui_panel_portrait", "C": "ui_panel_deck", "E": "ui_panel_slots"}
    for r, name in names.items():
        pk = spec[r][0]
        img = RP.region_panel(**pk)
        h, w = img.shape
        a = asset(OUT + name + ".aseprite", w, h)
        a.add(img)
        l, t, rr, b = RP.HEADER_BORDER if pk.get("header") else (6, 6, 6, 6)
        export(a, [sl9("panel", w, h, l, t, rr, b)])



# ------------------------------------------------------------------ field UI (UI_SPEC 11)
def dialog():
    import field_ui as FU
    a = asset(OUT + "ui_dialog.aseprite", 24, 24)
    a.add(FU.dialog_panel())
    export(a, [sl9("panel", 24, 24, 6, 6, 6, 6)])
    n = asset(OUT + "ui_nameplate.aseprite", 24, 18)
    for kind in ("npc", "riet"):
        n.tag(kind, [FU.nameplate(kind)], 100)
    export(n, [sl9("plate", 24, 18, 4, 4, 4, 4)])


def quest_paper():
    import field_ui as FU
    a = asset(OUT + "ui_paper.aseprite", 24, 24)
    a.add(FU.paper())
    export(a, [sl9("panel", 24, 24, 6, 6, 6, 6)])
    b = asset(OUT + "ui_stamp.aseprite", 40, 40)
    b.add(FU.stamp())
    export(b)


def title_parts():
    import field_ui as FU
    a = asset(OUT + "ui_logo.aseprite", 320, 64)
    a.add(FU.logo())
    export(a)
    b = asset(OUT + "ui_knob.aseprite", 12, 16)
    b.add(FU.slider_knob())
    export(b)


def multi_enemy():
    import field_ui as FU
    a = asset(OUT + "ui_hp_mini.aseprite", 16, 5)
    for k in ("frame", "fill", "fill_lag"):
        a.tag(k, [FU.hp_mini(k)], 100)
    export(a, [sl9("bar", 16, 5, 1, 1, 1, 1)])
    b = asset(OUT + "ui_target.aseprite", 12, 10)
    for k in ("target", "hover"):
        b.tag(k, [FU.target_arrow(k)], 100)
    export(b)
    c = asset(OUT + "ui_enemy_mark.aseprite", 12, 12)
    for k in ("m1", "m2", "m3"):
        c.tag(k, [FU.enemy_mark(k)], 100)
    export(c)


def tutorial_parts():
    import field_ui as FU
    a = asset(OUT + "ui_focus.aseprite", 24, 24)
    a.add(FU.focus_ring())
    export(a, [sl9("ring", 24, 24, 6, 6, 6, 6)])


def home_parts():
    import field_ui as FU
    a = asset(OUT + "ui_cell.aseprite", 24, 24)
    for k in ("normal", "hover", "select", "empty", "fixed"):
        a.tag(k, [FU.cell(k)], 100)
    export(a, [sl9("cell", 24, 24, 4, 4, 4, 4)])
    b = asset(OUT + "ui_iso_cursor.aseprite", 32, 16)
    for k in ("ok", "bad", "pick"):
        b.tag(k, [FU.iso_cursor(k)], 100)
    export(b)


def items():
    import field_ui as FU
    a = asset(OUT + "ui_items.aseprite", 32, 32, layers=list(FU.ITEMS))
    a.add({k: f() for k, f in FU.ITEMS.items()})
    from uilib import px
    px.export(a, "ui", build=True, previews=False)


def equip():
    """ui_equip 32x32 (UI_SPEC 16-3): layer = equipment id without "eq_", plus slot_* empty silhouettes."""
    import field_ui as FU
    a = asset(OUT + "ui_equip.aseprite", 32, 32, layers=list(FU.EQUIP))
    a.add({k: f() for k, f in FU.EQUIP.items()})
    from uilib import px
    px.export(a, "ui", build=True, previews=False)


def board_parts():
    import field_ui as FU
    a = asset(OUT + "ui_board.aseprite", 24, 24)
    a.add(FU.board())
    export(a, [sl9("panel", 24, 24, 6, 6, 6, 6)])


def boss_bar():
    """ui_boss_bar 16x16 (UI_SPEC 13-5): same build as ui_hp_bar but 12 inner rows (big bar 16 tall)."""
    def frame():
        img = blank(16, 16)
        rect(img, 0, 0, 16, 16, "0")
        rect(img, 1, 1, 14, 1, "h"); rect(img, 1, 1, 1, 14, "h")
        rect(img, 1, 14, 14, 1, "g"); rect(img, 14, 1, 1, 14, "g")
        rect(img, 2, 2, 12, 12, "1")
        rect(img, 2, 2, 12, 1, "0")
        for (x, y) in ((0, 0), (15, 0), (0, 15), (15, 15)):
            put(img, x, y, ".")
        return img

    def fill(rows):
        img = blank(16, 16)
        for i, k in enumerate(rows):
            rect(img, 2, 2 + i, 12, 1, k)
        return img
    a = asset(OUT + "ui_boss_bar.aseprite", 16, 16)
    a.tag("frame", [frame()], 100)
    a.tag("fill", [fill("nmmlllllllkk")], 100)
    a.tag("fill_lag", [fill("W77777777666")], 100)
    export(a, [sl9("bar", 16, 16, 2, 2, 2, 2)])


def guide_parts():
    import field_ui as FU
    a = asset(OUT + "ui_guide.aseprite", 16, 16)
    for tag, img in FU.guide_tags().items():
        a.tag(tag, [img], 100)
    export(a)
    b = asset(OUT + "ui_guide_dot.aseprite", 8, 5)
    b.tag("on", [FU.guide_dot(True)], 100)
    b.tag("off", [FU.guide_dot(False)], 100)
    export(b)



def seal_parts():
    """ui_seal 56x56 (UI_SPEC 17-1, tower return record): tags return / down / clear."""
    import field_ui as FU
    a = asset(OUT + "ui_seal.aseprite", 56, 56)
    for k in FU.SEALS:
        a.tag(k, [FU.seal(k)], 100)
    export(a)


ALL = {
    "panel_dark": panel_dark, "panel": panel, "frame": frame, "button": button,
    "button_start": button_start, "card_frames": card_frames, "card_back": card_back,
    "slot": slot, "card_hl": card_hl, "hp_bar": hp_bar, "timer_bar": timer_bar, "keys": keys,
    "icons": icons, "digits": digits, "portrait_bg": portrait_bg, "region_panels": region_panels,
    "dialog": dialog, "quest_paper": quest_paper, "title_parts": title_parts, "multi_enemy": multi_enemy, "tutorial_parts": tutorial_parts, "home_parts": home_parts, "items": items, "equip": equip, "board": board_parts, "boss_bar": boss_bar, "guide": guide_parts, "seal": seal_parts,
}

if __name__ == "__main__":
    names = sys.argv[1:] or list(ALL)
    for n in names:
        ALL[n]()
        print("built", n)
