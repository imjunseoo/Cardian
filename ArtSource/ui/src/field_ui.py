"""field_ui.py - field-scene UI sprites (UI_SPEC 11): new icons, dialogue box, name plate, paper, etc.
Imported by build_ui.py (icons() adds the icon layers; FIELD builders are registered in ALL)."""
from __future__ import annotations

import numpy as np

from uilib import K, T, bevel, blank, blit, disc, line, mirror_half, outline, parse, put, rect, ring, rivet


# ------------------------------------------------------------------ icons 16x16
def icon_coin():
    """은화: silver coin, light top-left, leaf mark."""
    img = blank(16, 16)
    disc(img, 8, 8.5, 6.6, "d")
    disc(img, 7.6, 8.0, 5.6, "e")
    disc(img, 7.2, 7.4, 3.2, "f")
    disc(img, 8, 8.5, 6.6, "c", 5.8)          # rim
    # three-leaf guild mark (겹친 잎 세 장) in d
    for (x, y) in ((8, 6), (7, 7), (9, 7), (8, 8), (6, 9), (10, 9), (8, 10)):
        put(img, x, y, "d")
    put(img, 5, 5, "W")
    return outline(img, "0")


def icon_blank():
    """빈 패: a blank card, pale, with a faint glint."""
    img = blank(16, 16)
    rect(img, 4, 2, 9, 13, "6")
    rect(img, 5, 3, 7, 11, "7")
    rect(img, 4, 2, 9, 13, "0", fill=False)
    put(img, 4, 2, "."); put(img, 12, 2, "."); put(img, 4, 14, "."); put(img, 12, 14, ".")
    rect(img, 5, 13, 7, 1, "5")              # bottom shade
    rect(img, 11, 3, 1, 10, "6")             # right shade
    put(img, 6, 4, "W"); put(img, 7, 4, "W"); put(img, 6, 5, "W")
    for (x, y) in ((13, 1), (14, 2), (13, 3), (12, 2)):
        put(img, x, y, "C")
    put(img, 13, 2, "W")
    return img


def icon_quest():
    """의뢰: a pinned notice with a red '!'."""
    img = blank(16, 16)
    rect(img, 3, 2, 10, 12, "s")
    rect(img, 3, 13, 10, 1, "t")
    rect(img, 12, 2, 1, 12, "t")
    rect(img, 3, 2, 10, 12, "v", fill=False)
    put(img, 3, 2, "."); put(img, 12, 2, ".")
    # pin
    put(img, 7, 1, "h"); put(img, 8, 1, "h"); put(img, 7, 2, "g"); put(img, 8, 2, "g")
    # '!' in red
    rect(img, 7, 4, 2, 5, "l")
    rect(img, 7, 4, 1, 5, "m")
    rect(img, 7, 10, 2, 2, "l")
    return outline(img, "0")


def icon_talk():
    """말 걸기: speech bubble with three dots."""
    img = parse("""
        ................
        ................
        ...7777777777...
        ..777777777777..
        ..777777777777..
        ..77477477477...
        ..777777777777..
        ..677777777776..
        ...6666666666...
        .....666........
        ....66..........
        ...6............
        ................
        ................
        ................
        ................
    """)
    return outline(img, "0")


def icon_look():
    """조사: magnifier."""
    img = blank(16, 16)
    disc(img, 6.5, 6.5, 4.6, "h")
    disc(img, 6.5, 6.5, 3.4, "C")
    disc(img, 5.6, 5.6, 1.4, "W")
    for i in range(4):
        rect(img, 9 + i, 9 + i, 2, 2, "i")
    put(img, 9, 9, "g")
    return outline(img, "0")


def icon_next():
    """대화 다음 표시: small down chevron (brass)."""
    img = parse("""
        ................
        ................
        ................
        ................
        ................
        ....nnnnnnnn....
        .....hhhhhh.....
        ......hhhh......
        .......gg.......
        ................
        ................
        ................
        ................
        ................
        ................
        ................
    """)
    return outline(img, "0")


def icon_pointer():
    """선택 커서: right-pointing triangle (cyan)."""
    img = parse("""
        ................
        ................
        ................
        ................
        .....C..........
        .....CC.........
        .....BBB........
        .....BBBB.......
        .....BBB........
        .....AA.........
        .....A..........
        ................
        ................
        ................
        ................
        ................
    """)
    return outline(img, "0")


NEW_ICONS = {"coin": icon_coin, "blank": icon_blank, "quest": icon_quest, "talk": icon_talk,
             "look": icon_look, "next": icon_next, "pointer": icon_pointer}


# ------------------------------------------------------------------ dialogue box + name plate
def dialog_panel():
    """24x24 9-slice 6: brass frame (n h g) 3px band, dark navy centre 1."""
    import region_panels as RP
    return RP.region_panel(ramp="brass", center="1", band=3)


def nameplate(kind):
    """24x18 9-slice 4: tab-shaped name plate. kind npc = brass body, riet = blue body."""
    hi, body, sh = {"npc": ("n", "g", "i"), "riet": ("C", "A", "a")}[kind]
    img = blank(24, 18)
    bevel(img, 0, 0, 24, 18, "0", hi, body, sh, ch=1)
    return img



# ------------------------------------------------------------------ quest paper + stamp
def paper():
    """24x24 9-slice 6: parchment sheet (s), shaded edge (t), mauve outline (v), brass tacks in the corners."""
    img = blank(24, 24)
    rect(img, 0, 0, 24, 24, "s")
    rect(img, 0, 0, 24, 24, "v", fill=False)
    for (x, y) in ((0, 0), (23, 0), (0, 23), (23, 23)):
        put(img, x, y, ".")
    rect(img, 1, 22, 22, 1, "t")      # bottom shade
    rect(img, 22, 1, 1, 22, "t")      # right shade
    rect(img, 1, 1, 21, 1, "7")       # top light
    for (x, y) in ((2, 2), (20, 2), (2, 20), (20, 20)):
        put(img, x, y, "h"); put(img, x + 1, y, "g"); put(img, x, y + 1, "g"); put(img, x + 1, y + 1, "i")
    return img


def stamp():
    """40x40 red double-ring stamp (centre transparent: the word is TMP text)."""
    img = blank(40, 40)
    disc(img, 20, 20, 19, "l", 16.6)
    disc(img, 20, 20, 15, "l", 13.8)
    # a few worn-out pixels so it reads as ink
    for (x, y) in ((6, 12), (33, 27), (20, 2), (3, 22), (28, 36), (12, 35)):
        put(img, x, y, ".")
    return img



# ------------------------------------------------------------------ title logo + slider knob
LOGO_FONT = {  # 6x8 bitmaps, drawn x4 with bevel shading
    "C": [".####.", "##..##", "##....", "##....", "##....", "##....", "##..##", ".####."],
    "A": [".####.", "##..##", "##..##", "##..##", "######", "##..##", "##..##", "##..##"],
    "R": ["#####.", "##..##", "##..##", "#####.", "##.##.", "##..##", "##..##", "##..##"],
    "D": ["#####.", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", "#####."],
    "I": ["######", "..##..", "..##..", "..##..", "..##..", "..##..", "..##..", "######"],
    "N": ["##..##", "###.##", "######", "##.###", "##..##", "##..##", "##..##", "##..##"],
}


def logo(word="CARDIAN"):
    """Temporary title logo: chunky brass letters (6x8 cells x4), bevel light top-left, dark outline + drop,
    a brass rule with a card-shaped diamond under it. Canvas 320x64."""
    W, H = 320, 64
    img = blank(W, H)
    cw, gap = 24, 4
    total = len(word) * cw + (len(word) - 1) * gap
    x0 = (W - total) // 2
    letters = blank(W, H)
    for i, ch in enumerate(word):
        for r, row in enumerate(LOGO_FONT[ch]):
            for c, v in enumerate(row):
                if v == "#":
                    rect(letters, x0 + i * (cw + gap) + 4 * c, 4 + 4 * r, 4, 4, "h")
    m = letters >= 0
    # bevel: top/left edge pixels light, bottom/right dark, lower half a bit darker
    yy, xx = np.mgrid[0:H, 0:W]
    up = np.zeros_like(m); up[1:, :] = m[:-1, :]
    lf = np.zeros_like(m); lf[:, 1:] = m[:, :-1]
    dn = np.zeros_like(m); dn[:-1, :] = m[1:, :]
    rt = np.zeros_like(m); rt[:, :-1] = m[:, 1:]
    letters[m & (yy > 20)] = K["g"]
    letters[m & ~up] = K["n"]
    letters[m & ~lf & (yy <= 20)] = K["n"]
    letters[m & ~dn] = K["i"]
    letters[m & ~rt & (yy > 20)] = K["i"]
    blit(img, letters, 0, 0)
    img = outline(img, "0", diag=True)
    # drop shadow 2px
    sm = img >= 0
    sh = np.zeros_like(sm); sh[2:, 2:] = sm[:-2, :-2]
    img[sh & ~sm] = K["1"]
    # rule + diamond card
    ry = 44
    rect(img, x0, ry, total, 1, "h")
    rect(img, x0, ry + 1, total, 1, "g")
    cx = W // 2
    for k in range(6):
        rect(img, cx - k, ry - 5 + k, 2 * k + 1, 1, "B" if k < 3 else "A")
        rect(img, cx - k, ry + 6 - k, 2 * k + 1, 1, "A")
    put(img, cx, ry - 4, "C")
    return outline(img, "0")


def slider_knob():
    """12x16 brass knob for the volume sliders (track/fill = ui_timer_bar)."""
    img = blank(12, 16)
    bevel(img, 0, 0, 12, 16, "0", "n", "h", "g", ch=1)
    rect(img, 4, 4, 1, 8, "g"); rect(img, 7, 4, 1, 8, "g")
    rect(img, 5, 4, 1, 8, "n")
    return img



# ------------------------------------------------------------------ multi-enemy battle (UI_SPEC 12-1)
def hp_mini(kind):
    """16x5 mini HP bar over each enemy head. frame: outline 0 + track 1 (9-slice 1).
    fill / fill_lag: 3 rows inside (x1..14, y1..3) -> imports trimmed to 14x3."""
    img = blank(16, 5)
    if kind == "frame":
        rect(img, 0, 0, 16, 5, "0")
        rect(img, 1, 1, 14, 3, "1")
        for (x, y) in ((0, 0), (15, 0), (0, 4), (15, 4)):
            put(img, x, y, ".")
    else:
        rows = {"fill": "mlk", "fill_lag": "W77"}[kind]
        for i, k in enumerate(rows):
            rect(img, 1, 1 + i, 14, 1, k)
    return img


def target_arrow(kind):
    """12x10 down arrow above the targeted (cyan) / hovered (lavender) enemy."""
    a, b, c = {"target": ("C", "B", "A"), "hover": ("7", "6", "5")}[kind]
    img = parse(f"""
        ..{a}{a}{a}{a}{a}{a}..
        ..{b}{b}{b}{b}{b}{b}..
        {a}{b}{b}{b}{b}{b}{b}{b}{b}{c}
        .{b}{b}{b}{b}{b}{b}{b}{c}.
        ..{b}{b}{b}{b}{b}{c}..
        ...{b}{b}{b}{c}...
        ....{b}{c}....
        ..........
    """, pad=10)
    out = blank(12, 10)
    blit(out, img, 1, 1)
    return outline(out, "0")


def enemy_mark(kind):
    """12x12 enemy identity mark (shape + colour, not a number: slots already use 1/2/3).
    m1 diamond brass, m2 circle mint, m3 triangle rose."""
    img = blank(12, 12)
    if kind == "m1":
        for r in range(5):
            rect(img, 5 - r, 1 + r, 2 + 2 * r, 1, "h")
            rect(img, 5 - r, 10 - r, 2 + 2 * r, 1, "g")
        put(img, 5, 2, "n"); put(img, 4, 3, "n"); put(img, 5, 3, "n")
    elif kind == "m2":
        disc(img, 6, 6, 4.6, "q")
        disc(img, 5.6, 5.6, 3.6, "w")
        put(img, 4, 4, "x"); put(img, 5, 4, "x"); put(img, 4, 5, "x")
    else:
        # v2.9.2 (review #16): 10 wide x 10 tall like m1/m2 (was 8 wide with 3 dark rows -> read small and dull)
        for r in range(10):
            w = 2 + 2 * (r // 2)
            rect(img, 6 - w // 2, 1 + r, w, 1, "9" if r < 8 else "v")
        put(img, 5, 2, "8"); put(img, 5, 3, "8"); put(img, 4, 4, "8"); put(img, 4, 5, "8"); put(img, 3, 6, "8")
    return outline(img, "0")



# ------------------------------------------------------------------ tutorial focus ring (UI_SPEC 12-2)
def focus_ring():
    """24x24 9-slice 6, centre transparent: 2px cyan ring (B, inner C) + brighter corner brackets."""
    img = blank(24, 24)
    ring(img, 0, 0, 24, 24, "0")
    ring(img, 1, 1, 22, 22, "B")
    ring(img, 2, 2, 20, 20, "A")
    ring(img, 3, 3, 18, 18, "0")
    for (cx, cy, sx, sy) in ((1, 1, 1, 1), (22, 1, -1, 1), (1, 22, 1, -1), (22, 22, -1, -1)):
        for k in range(5):
            put(img, cx + sx * k, cy, "C")
            put(img, cx, cy + sy * k, "C")
    for (x, y) in ((0, 0), (23, 0), (0, 23), (23, 23)):
        put(img, x, y, ".")
    img[4:20, 4:20] = T
    return img



# ------------------------------------------------------------------ home decorating (UI_SPEC 12-3)
def cell(state):
    """24x24 9-slice 4 item cell: recessed slot; hover = light rim, select = cyan rim, empty = dim."""
    rim_hi, rim_sh, face = {"normal": ("1", "b", "a"), "hover": ("1", "d", "b"),
                            "select": ("B", "B", "a"), "empty": ("0", "2", "1"),
                            "fixed": ("h", "g", "a")}[state]   # fixed = 16-3 고정 장신구(놋쇠 테)
    img = blank(24, 24)
    rect(img, 0, 0, 24, 24, face)
    rect(img, 0, 0, 24, 24, "0", fill=False)
    rect(img, 1, 1, 22, 1, rim_hi); rect(img, 1, 1, 1, 22, rim_hi)
    rect(img, 1, 22, 22, 1, rim_sh); rect(img, 22, 1, 1, 22, rim_sh)
    if state == "select":
        ring(img, 1, 1, 22, 22, "B")
        for (x, y) in ((1, 1), (22, 1), (1, 22), (22, 22)):
            put(img, x, y, "C")
    for (x, y) in ((0, 0), (23, 0), (0, 23), (23, 23)):
        put(img, x, y, ".")
    return img


def iso_cursor(kind):
    """32x16 iso tile outline in the FIELD WORLD grid (drawn at field zoom): ok mint, bad red, pick cyan."""
    hi, lo = {"ok": ("x", "w"), "bad": ("m", "l"), "pick": ("C", "B")}[kind]
    img = blank(32, 16)
    for i in range(16):
        # top-left edge, top-right, bottom-left, bottom-right of a 32x16 diamond
        put(img, 15 - i, i // 2, hi); put(img, 16 + i, i // 2, hi)
        put(img, 15 - i, 15 - i // 2, lo); put(img, 16 + i, 15 - i // 2, lo)
    return img



def icon_side():
    """곁가지 의뢰: a small rolled scroll (brass ends, parchment body) — quieter than the red '!' notice."""
    img = blank(16, 16)
    rect(img, 4, 4, 8, 9, "s")
    rect(img, 4, 12, 8, 1, "t")
    rect(img, 11, 4, 1, 9, "t")
    rect(img, 3, 3, 10, 2, "h"); rect(img, 3, 4, 10, 1, "g")
    rect(img, 3, 12, 10, 2, "g"); rect(img, 3, 13, 10, 1, "i")
    for y in (6, 8, 10):
        rect(img, 6, y, 4, 1, "t")
    return outline(img, "0")


NEW_ICONS["side"] = icon_side



def icon_page(direction):
    """쪽 넘김 화살표 16x16: light chevron (f/W) with dark outline, drawn on ui_button 24x20 at (+4,+2)."""
    img = parse("""
        ................
        ................
        ................
        ................
        ......W.........
        ......fW........
        ......ffW.......
        ......fffe......
        ......ffe.......
        ......fe........
        ......e.........
        ................
        ................
        ................
        ................
        ................
    """)
    img = outline(img, "0")
    if direction == "l":
        img = img[:, ::-1].copy()
        img[img == K["W"]] = K["W"]
    return img


NEW_ICONS["page_l"] = lambda: icon_page("l")
NEW_ICONS["page_r"] = lambda: icon_page("r")



# ------------------------------------------------------------------ story items 32x32 (UI_SPEC 13-1)
def item_blank_card():
    """빈 패: an upright blank card, cold silver with an empty engraving slot and a frost glint."""
    img = blank(32, 32)
    rect(img, 8, 3, 16, 26, "e")
    rect(img, 9, 3, 14, 26, "W"); rect(img, 8, 4, 16, 24, "W")      # rounded corners
    rect(img, 22, 4, 2, 24, "f"); rect(img, 9, 27, 14, 2, "f"); rect(img, 22, 27, 1, 1, "e")
    rect(img, 11, 6, 10, 20, "d")                                    # empty slot (groove)
    rect(img, 12, 7, 8, 18, "f")
    rect(img, 12, 7, 8, 1, "e"); rect(img, 12, 7, 1, 18, "e")        # inner shadow top-left
    put(img, 9, 5, "7"); put(img, 10, 4, "7"); put(img, 9, 6, "7")
    img = outline(img, "4")
    for (x, y, k) in ((26, 2, "C"), (25, 3, "C"), (27, 3, "C"), (26, 4, "C"), (26, 3, "W"), (5, 26, "C"), (6, 27, "B")):
        put(img, x, y, k)
    return img


def item_dowin_bullet():
    """부싯돌 각인탄: upright brass cartridge with a dark flint head and a cyan engraved spark."""
    img = blank(32, 32)
    rect(img, 12, 14, 8, 13, "h")            # casing
    rect(img, 12, 14, 2, 13, "n"); rect(img, 18, 14, 2, 13, "g")
    rect(img, 11, 26, 10, 2, "g"); rect(img, 11, 26, 10, 1, "h")     # rim
    rect(img, 12, 14, 8, 1, "g")             # crimp line
    rect(img, 12, 9, 8, 5, "3")              # flint head
    rect(img, 13, 6, 6, 3, "3"); rect(img, 14, 4, 4, 2, "3"); rect(img, 15, 3, 2, 1, "3")
    rect(img, 13, 6, 1, 3, "4"); rect(img, 12, 9, 1, 5, "4"); rect(img, 14, 4, 1, 2, "4")
    rect(img, 18, 9, 2, 5, "2"); rect(img, 17, 6, 2, 3, "2")
    put(img, 16, 6, "B"); put(img, 15, 8, "B"); put(img, 16, 10, "B"); put(img, 15, 11, "C")   # engraved zigzag
    rect(img, 12, 22, 8, 1, "g")             # case band
    return outline(img, "0")


def item_torben_box():
    """연장 상자: wooden box with iron corners, top handle and a faded name plate."""
    img = blank(32, 32)
    rect(img, 4, 12, 24, 14, "j")
    rect(img, 4, 12, 24, 3, "i")             # lid band
    rect(img, 4, 12, 24, 1, "t")             # lid light
    rect(img, 4, 25, 24, 1, "i")
    for x in (4, 26):
        rect(img, x, 12, 2, 14, "d")
    rect(img, 12, 7, 8, 2, "c"); rect(img, 12, 7, 1, 5, "c"); rect(img, 19, 7, 1, 5, "c")   # handle
    rect(img, 12, 18, 8, 4, "s"); rect(img, 13, 19, 5, 1, "u"); rect(img, 13, 20, 3, 1, "t")  # name plate, faded
    rect(img, 15, 15, 2, 2, "h")             # latch
    rect(img, 6, 23, 20, 2, "i")             # bottom shade
    return outline(img, "0")


def item_dew_mushroom():
    """이슬갓: pink-lavender cap with pale dots, cream stem, a dew drop at the cap rim."""
    img = blank(32, 32)
    disc(img, 15.5, 14, 10.5, "9")
    img[14:, :] = T
    disc(img, 14.5, 12, 8, "8")
    img[14:, :] = T
    rect(img, 6, 13, 20, 2, "v")             # cap underside
    rect(img, 12, 15, 7, 11, "7"); rect(img, 17, 15, 2, 11, "6")    # stem
    rect(img, 11, 25, 9, 2, "q")             # moss foot
    for (x, y) in ((10, 8), (16, 6), (20, 10), (13, 11)):
        put(img, x, y, "7"); put(img, x + 1, y, "7")
    img = outline(img, "0")
    for (x, y, k) in ((26, 15, "C"), (26, 16, "B"), (25, 16, "C"), (26, 17, "A")):
        put(img, x, y, k)
    return img


ITEMS = {"blank_card": item_blank_card, "dowin_bullet": item_dowin_bullet,
         "torben_box": item_torben_box, "dew_mushroom": item_dew_mushroom}



# ------------------------------------------------------------------ 13-4 quest board / journal
def board():
    """24x24 9-slice 6 cork board: dark wood frame (2/3, light 4) + brass corner bolts, cork centre (i)
    with speckles (j, v) laid out to tile seamlessly as a 12x12 centre (Image.Type Tiled)."""
    img = blank(24, 24)
    rect(img, 0, 0, 24, 24, "0")
    rect(img, 1, 1, 22, 22, "3")
    rect(img, 1, 1, 22, 1, "4"); rect(img, 1, 1, 1, 22, "4")          # light top/left
    rect(img, 1, 22, 22, 1, "2"); rect(img, 22, 1, 1, 22, "2")        # shade bottom/right
    rect(img, 4, 4, 16, 16, "0")                                      # inner lip
    rect(img, 5, 5, 14, 14, "i")
    rect(img, 6, 6, 12, 12, "i")
    for (x, y, k) in ((6, 6, "j"), (9, 8, "v"), (13, 7, "j"), (16, 10, "v"), (7, 12, "v"),
                      (11, 13, "j"), (15, 15, "j"), (8, 16, "j"), (12, 10, "v"), (17, 17, "v")):
        put(img, x, y, k)
    rect(img, 5, 5, 14, 1, "v")                                       # cork shadow under the lip
    rect(img, 5, 5, 1, 14, "v")
    for (x, y) in ((2, 2), (20, 2), (2, 20), (20, 20)):
        put(img, x, y, "h"); put(img, x + 1, y, "g"); put(img, x, y + 1, "g"); put(img, x + 1, y + 1, "i")
    return img


def icon_pin():
    """추적 표시: a red push-pin, head top-right, needle to bottom-left."""
    img = blank(16, 16)
    disc(img, 10.0, 5.0, 3.6, "l")
    put(img, 9, 3, "m"); put(img, 8, 4, "m"); put(img, 9, 4, "8")
    rect(img, 11, 6, 2, 2, "k"); put(img, 12, 5, "k")
    for i in range(5):                                                # needle
        put(img, 7 - i, 8 + i, "d")
    put(img, 2, 13, "e")
    return outline(img, "0")


NEW_ICONS["pin"] = icon_pin



# ------------------------------------------------------------------ 14 field guide / hint (UI_SPEC 14)
def _arrow_down():
    """16x16 cyan down arrow: stem 4 wide, head 10 wide, dark outline; light left edge (C), shade right (A)."""
    img = blank(16, 16)
    rect(img, 6, 2, 4, 6, "B")
    for i in range(6):                                   # head rows 8..13, width 12 -> 2
        w = 12 - 2 * i
        rect(img, 8 - w // 2, 8 + i, w, 1, "B")
    rect(img, 6, 2, 1, 6, "C")
    for i in range(6):
        w = 12 - 2 * i
        put(img, 8 - w // 2, 8 + i, "C")
        put(img, 8 + w // 2 - 1, 8 + i, "A")
    rect(img, 9, 2, 1, 6, "A")
    return outline(img, "0")


def _arrow_ne():
    """16x16 diagonal arrow pointing up-right (45 deg, pixel-stepped)."""
    img = blank(16, 16)
    for i in range(7):                                   # stem from (3,12) to (9,6), 3px thick
        for t in range(3):
            put(img, 3 + i + t, 12 - i, "B")
    for r in range(7):                                   # head: right triangle in top-right corner
        rect(img, 13 - 7 + r, 2 + r, 7 - r, 1, "B")
    for i in range(7):
        put(img, 3 + i, 12 - i, "C")
    for r in range(7):
        put(img, 6 + r, 2 + r, "C")
    rect(img, 12, 2, 1, 7, "A")
    return outline(img, "0")


def guide_tags():
    """tag -> image. target = down arrow over the goal; edge_* = off-screen pointers (8 directions)."""
    d = _arrow_down()
    ne = _arrow_ne()
    s_ = d
    n_ = np.flipud(d).copy()
    e_ = np.rot90(d, 1).copy()           # down -> right
    w_ = np.fliplr(e_).copy()
    nw = np.fliplr(ne).copy()
    se = np.flipud(ne).copy()
    sw = np.fliplr(se).copy()
    return {"target": d, "edge_n": n_, "edge_ne": ne, "edge_e": e_, "edge_se": se,
            "edge_s": s_, "edge_sw": sw, "edge_w": w_, "edge_nw": nw}


def icon_hint():
    """상호작용 표시: small white 4-point sparkle (7x7 inside 16x16), ice tips, dark outline."""
    img = blank(16, 16)
    cx, cy = 8, 8
    for k in range(-3, 4):
        put(img, cx + k, cy, "f"); put(img, cx, cy + k, "f")
    rect(img, cx - 1, cy - 1, 3, 3, "W")
    for (x, y) in ((cx - 3, cy), (cx + 3, cy), (cx, cy - 3), (cx, cy + 3)):
        put(img, x, y, "C")
    return outline(img, "0")


NEW_ICONS["hint"] = icon_hint


def guide_dot(on=True):
    """FIELD WORLD sprite 8x5 (field px): 6x3 flat diamond with a dark outline so it reads on grass, dirt,
    water and the pale plaza alike. on = bright head of the moving wave, off = the rest."""
    img = blank(8, 5)
    top, mid, bot = ("C", "B", "A") if on else ("B", "A", "c")
    rect(img, 3, 1, 2, 1, top)
    rect(img, 1, 2, 6, 1, mid)
    rect(img, 3, 3, 2, 1, bot)
    return outline(img, "0")



# ------------------------------------------------------------------ 15 chapter 2 additions
def icon_noparry():
    """경합 안 됨: the parry icon greyed (outline kept, light parts 5, dark parts 3) + red slash with dark edges."""
    import build_ui as B
    img = B.icon_parry().copy()
    light = [K[k] for k in "Wfenh7"]
    for y in range(16):
        for x in range(16):
            v = img[y, x]
            if v < 0 or v == K["0"]:
                continue
            img[y, x] = K["5"] if v in light else K["3"]
    for i in range(13):                                # red slash, 2px, edged in 0
        x, y = 14 - i, 1 + i
        put(img, x, y, "l"); put(img, x - 1, y, "m" if i < 6 else "l")
        put(img, x + 1, y, "0"); put(img, x - 2, y, "0")
    return img


NEW_ICONS["noparry"] = icon_noparry


def item_blank_card_big():
    """큰 빈 패: a larger blank card than 빈 패 (22x28), colder, faint cyan glow at the empty slot, chipped corner."""
    img = blank(32, 32)
    rect(img, 5, 2, 22, 28, "e")
    rect(img, 6, 2, 20, 28, "W"); rect(img, 5, 3, 22, 26, "W")
    rect(img, 24, 3, 2, 26, "f"); rect(img, 6, 28, 19, 2, "f")
    rect(img, 8, 5, 16, 22, "d")                       # empty slot
    rect(img, 9, 6, 14, 20, "C")
    rect(img, 10, 7, 12, 18, "f")
    rect(img, 9, 6, 14, 1, "B"); rect(img, 9, 6, 1, 20, "B")
    put(img, 6, 4, "7"); put(img, 7, 3, "7")
    put(img, 26, 2, -1) if False else None
    img[2, 25] = T; img[2, 26] = T; img[3, 26] = T      # chipped corner
    img = outline(img, "4")
    for (x, y, k) in ((28, 1, "C"), (29, 2, "W"), (28, 3, "C"), (2, 27, "C"), (3, 28, "B")):
        put(img, x, y, k)
    return img


ITEMS["blank_card_big"] = item_blank_card_big



def icon_gear():
    """톱니 감기: a rusty brass gear (8 teeth) with a dark hub hole, light top-left."""
    img = blank(16, 16)
    cx, cy = 7.5, 7.5
    yy, xx = np.mgrid[0:16, 0:16]
    r = np.hypot(xx - cx, yy - cy)
    ang = np.arctan2(yy - cy, xx - cx)
    teeth = (np.cos(ang * 6) > 0.35)
    body = (r <= 4.8) | ((r <= 7.4) & teeth)
    img[body] = K["g"]
    img[body & (xx + yy < 14)] = K["h"]
    img[body & (xx + yy > 17)] = K["i"]
    img[(r <= 2.2)] = K["2"]
    img[(r <= 1.2)] = K["0"]
    put(img, 5, 4, "n"); put(img, 4, 5, "n")
    return outline(img, "0")


NEW_ICONS["gear"] = icon_gear



# ------------------------------------------------------------------ 16 equipment (UI_SPEC 16-3) — ui_equip 32x32, layer = eq id without "eq_"
def eq_sword_start():
    """손에 익은 한손검: plain one-handed sword on the diagonal (tip top-right), brass guard, wrapped navy grip."""
    img = blank(32, 32)
    for i in range(17):                                  # blade (11,20) -> (27,4), 3 px band
        x, y = 11 + i, 20 - i
        put(img, x, y, "e"); put(img, x + 1, y, "f"); put(img, x, y + 1, "d")
    put(img, 28, 3, "W"); put(img, 27, 4, "W"); put(img, 28, 4, "f")
    for i in range(1, 15, 3):                            # worn spots along the edge
        put(img, 11 + i + 1, 20 - i, "7")
    for t in range(-3, 4):                               # guard across the blade base
        put(img, 10 + t, 21 + t, "h"); put(img, 11 + t, 21 + t, "g")
    for i in range(4):                                   # grip, wrapped
        x, y = 8 - i, 23 + i
        put(img, x, y, "c" if i % 2 == 0 else "a"); put(img, x + 1, y, "b")
    rect(img, 3, 27, 2, 2, "h"); put(img, 3, 27, "n"); put(img, 4, 28, "g")   # pommel
    return outline(img, "0")


def eq_coat_start():
    """줄인 남색 코트: navy long coat, high collar, front opening, brass buttons; right sleeve shorter (crooked)."""
    img = blank(32, 32)
    rect(img, 7, 6, 18, 4, "b")                          # shoulders
    rect(img, 9, 9, 14, 12, "b")                         # body
    rect(img, 8, 20, 16, 5, "b"); rect(img, 7, 24, 18, 5, "b")      # flared skirt
    rect(img, 4, 8, 4, 16, "a"); rect(img, 4, 8, 1, 16, "b")         # left sleeve (long)
    rect(img, 24, 8, 4, 13, "a"); rect(img, 27, 8, 1, 13, "2")       # right sleeve (shorter)
    rect(img, 4, 23, 4, 1, "c"); rect(img, 24, 20, 4, 1, "c")        # cuffs (crooked)
    rect(img, 11, 3, 10, 4, "c"); rect(img, 12, 3, 8, 1, "d")        # high collar
    for i in range(5):                                   # V opening
        rect(img, 15 - i // 2, 6 + i, 2 + (i // 2) * 2, 1, "1")
    rect(img, 16, 11, 1, 18, "a")                        # front line
    rect(img, 9, 9, 2, 19, "c")                          # light side
    rect(img, 21, 9, 2, 19, "a")                         # shade side
    put(img, 14, 14, "h"); put(img, 14, 18, "h"); put(img, 14, 22, "g")   # buttons
    rect(img, 7, 28, 18, 1, "a")
    return outline(img, "0")


def eq_acc_gear():
    """톱니 부적 (예시): a small brass gear on a leather cord loop."""
    img = blank(32, 32)
    cx, cy = 15.5, 19.5
    yy, xx = np.mgrid[0:32, 0:32]
    r = np.hypot(xx - cx, yy - cy)
    ang = np.arctan2(yy - cy, xx - cx)
    body = (r <= 6.6) | ((r <= 9.6) & (np.cos(ang * 8) > 0.3))
    img[body] = K["g"]
    img[body & (xx + yy < 33)] = K["h"]
    img[body & (xx + yy > 42)] = K["i"]
    img[r <= 3.0] = K["2"]
    img[r <= 1.8] = T
    for (x, y) in ((12, 14), (11, 15), (13, 13)):
        put(img, x, y, "n")
    line(img, 14, 9, 11, 3, "v"); line(img, 17, 9, 20, 3, "v"); line(img, 12, 2, 19, 2, "u")
    return outline(img, "0")


def eq_pin_crescent():
    """초승달 룬 핀 (고정): a brass crescent (as in the portrait) with a cyan rune glint, pin shaft behind."""
    img = blank(32, 32)
    line(img, 5, 26, 26, 5, "d")                         # pin shaft behind, seen in the opening
    line(img, 6, 26, 27, 5, "4")
    yy, xx = np.mgrid[0:32, 0:32]
    outer = np.hypot(xx - 14.5, yy - 15.5) <= 10.5
    inner = np.hypot(xx - 19.5, yy - 15.5) <= 8.6
    moon = outer & ~inner
    img[moon] = K["h"]
    img[moon & (yy > 19)] = K["g"]
    img[moon & (xx < 8) & (yy < 15)] = K["n"]
    img = outline(img, "0")
    for (x, y, k) in ((7, 18, "B"), (8, 21, "C"), (10, 24, "B"), (7, 11, "W"),
                      (26, 3, "C"), (25, 4, "B"), (27, 4, "B"), (26, 5, "C")):
        put(img, x, y, k)
    return img


def eq_slot(kind):
    """empty-slot silhouette: the shape filled 2 with a 3 edge (reads as an engraved hollow on ui_cell/empty)."""
    if kind == "acc":
        img = blank(32, 32)
        disc(img, 15.5, 18.5, 8.5, "1", r_in=5.5)
        rect(img, 14, 6, 4, 5, "1")
        disc(img, 15.5, 8.5, 2.6, "1")
        img = outline(img, "0")
    else:
        img = {"weapon": eq_sword_start, "coat": eq_coat_start}[kind]()
    out = blank(32, 32)
    for y in range(32):
        for x in range(32):
            v = img[y, x]
            if v < 0:
                continue
            out[y, x] = K["3"] if v == K["0"] else K["2"]
    return out


EQUIP = {"sword_start": eq_sword_start, "coat_start": eq_coat_start, "acc_gear": eq_acc_gear,
         "pin_crescent": eq_pin_crescent,
         "slot_weapon": lambda: eq_slot("weapon"), "slot_coat": lambda: eq_slot("coat"),
         "slot_acc": lambda: eq_slot("acc")}


def icon_lock():
    """고정 장비 표시: a small brass padlock with a silver shackle."""
    img = parse("""
        ................
        ................
        .....dddddd.....
        ....dd....dd....
        ....d......d....
        ....d......d....
        ...hhhhhhhhhh...
        ...hnnnnnnnng...
        ...hnhhh00hhg...
        ...hnhhh00hhg...
        ...hhhhh00hhg...
        ...hhhhhhhhhg...
        ...gggggggggg...
        ................
        ................
        ................
    """)
    return outline(img, "0")


def icon_coat():
    """받는 피해: a small navy coat front (collar + opening)."""
    img = parse("""
        ................
        ................
        .....cc..cc.....
        ...bbbc11cbbb...
        ..bbbbbc1cbbbb..
        ..abbbbbabbbba..
        ..aa.bbbabbb.a..
        ..aa.bbbabbb.a..
        ..aa.bbbabbb.a..
        ..cc.bbbabbb.c..
        .....bbbabbb....
        ....bbbbabbbb...
        ....aaaaaaaaa...
        ................
        ................
        ................
    """)
    return outline(img, "0")


def icon_time():
    """경합 시간: a brass hourglass, warm sand running down."""
    img = parse("""
        ................
        ...hhhhhhhhhh...
        ...gggggggggg...
        ....feeeeeed....
        .....fnnnnd.....
        ......fnnd......
        .......nd.......
        .......nd.......
        ......fend......
        .....fe.n.d.....
        ....fe.nnn.d....
        ....nnnnnnnn....
        ...hhhhhhhhhh...
        ...gggggggggg...
        ................
        ................
    """)
    return outline(img, "0")


def icon_bag():
    """전투 가방 버튼: a leather satchel with a flap and a brass buckle."""
    img = parse("""
        ................
        ................
        ......iiii......
        .....i....i.....
        ...jjjjjjjjjj...
        ...tjjjjjjjjji..
        ...tjjjjjjjjji..
        ...iiiiihhiiii..
        ...jjjjjhgjjji..
        ...tjjjjjjjjji..
        ...tjjjjjjjjji..
        ...jjjjjjjjjji..
        ...iiiiiiiiiii..
        ................
        ................
        ................
    """)
    return outline(img, "0")


for _k, _f in (("lock", icon_lock), ("coat", icon_coat), ("time", icon_time), ("bag", icon_bag)):
    NEW_ICONS[_k] = _f


# consumables (UI_SPEC 16-2, layer = 대본 id without "use_") — examples until the item list is fixed
def item_salve():
    """약초 연고 (예시): a small round tin, lid half open, green salve inside."""
    img = blank(32, 32)
    rect(img, 7, 17, 18, 9, "d"); rect(img, 7, 17, 18, 2, "e"); rect(img, 7, 24, 18, 2, "c")   # tin body
    rect(img, 7, 17, 2, 9, "e"); rect(img, 23, 17, 2, 9, "c")
    rect(img, 8, 14, 16, 3, "q"); rect(img, 9, 13, 14, 1, "r"); rect(img, 11, 14, 4, 1, "w")    # salve top
    rect(img, 9, 5, 16, 3, "d"); rect(img, 9, 5, 16, 1, "f"); rect(img, 10, 8, 14, 1, "c")      # lid, tilted open
    rect(img, 12, 6, 6, 1, "w")
    rect(img, 13, 20, 6, 3, "s"); rect(img, 14, 21, 4, 1, "q")                                   # label leaf
    return outline(img, "0")


def item_vine_stone():
    """덩굴 감은 돌 (예시): a fist-sized grey stone wound with the slinger's red ivy."""
    img = blank(32, 32)
    disc(img, 15.5, 17.5, 9.5, "4")
    img[17 + 7:, :] = T
    disc(img, 15.5, 18.5, 8.5, "4")
    img[26:, :] = T
    disc(img, 13.5, 15.5, 5.5, "5")
    put(img, 11, 12, "6"); put(img, 12, 12, "6"); put(img, 11, 13, "6")
    rect(img, 8, 24, 16, 2, "3")
    for i in range(16):                                   # red vine spiral
        x, y = 7 + i, 12 + (i * 9) // 15
        put(img, x, y, "k"); put(img, x, y - 1, "l" if i % 4 else "z")
    put(img, 9, 20, "l"); put(img, 10, 21, "k"); put(img, 21, 13, "y"); put(img, 22, 12, "z")
    return outline(img, "0")


ITEMS["salve"] = item_salve
ITEMS["vine_stone"] = item_vine_stone


# ------------------------------------------------------------------ v2.9 (ITEM_STATS_DRAFT 11-26): the rest of the list
def poly(img, pts, key):
    """fill a polygon (pixel centres inside, even-odd)."""
    H, W = img.shape
    yy, xx = np.mgrid[0:H, 0:W]
    px_, py_ = xx + 0.5, yy + 0.5
    inside = np.zeros((H, W), bool)
    n = len(pts)
    for i in range(n):
        (x1, y1), (x2, y2) = pts[i], pts[(i + 1) % n]
        if y1 == y2:
            continue
        cross = ((y1 > py_) != (y2 > py_)) & (px_ < (x2 - x1) * (py_ - y1) / (y2 - y1) + x1)
        inside ^= cross
    img[inside] = K[key]
    return inside


def item_dried_mushroom():
    """말린 버섯 (구룩표): three wrinkled dried caps strung on a twine, loop at the top."""
    img = blank(32, 32)
    line(img, 5, 4, 27, 26, "v")
    disc(img, 4.5, 4.5, 2.6, "u", r_in=1.2)
    for (cx, cy) in ((10, 9), (17, 16), (24, 23)):
        rect(img, cx - 1, cy + 2, 3, 3, "t"); put(img, cx + 1, cy + 3, "u"); put(img, cx + 1, cy + 4, "u")   # stub stem
        cap = blank(32, 32)
        disc(cap, cx + 0.5, cy + 2.5, 5.6, "j")
        cap[cy + 2:, :] = T                                                       # flat underside
        img[cap >= 0] = cap[cap >= 0]
        rect(img, cx - 4, cy + 1, 9, 1, "i")                                       # gill rim
        put(img, cx - 2, cy - 1, "t"); put(img, cx - 1, cy - 2, "t"); put(img, cx - 3, cy, "t")   # light
        put(img, cx + 1, cy - 1, "i"); put(img, cx + 2, cy, "i"); put(img, cx, cy, "i")          # wrinkles
    return outline(img, "0")


def item_dew_soup():
    """이슬갓 수프: a pale bowl of pink mushroom soup, a floating cap slice, steam."""
    img = blank(32, 32)
    yy, xx = np.mgrid[0:32, 0:32]
    bowl = (np.hypot((xx + 0.5 - 16) / 12.0, (yy + 0.5 - 15) / 11.0) <= 1) & (yy >= 15)
    img[bowl] = K["d"]
    img[bowl & (xx < 10)] = K["e"]
    img[bowl & (xx > 21)] = K["c"]
    img[19][bowl[19]] = K["c"]                                                   # glaze band
    rect(img, 11, 26, 10, 2, "c"); rect(img, 11, 26, 10, 1, "d")                # foot
    rim = np.hypot((xx + 0.5 - 16) / 12.6, (yy + 0.5 - 15) / 3.8) <= 1
    img[rim] = K["e"]
    soup = np.hypot((xx + 0.5 - 16) / 10.8, (yy + 0.5 - 15) / 2.6) <= 1
    img[soup] = K["9"]
    img[soup & (yy <= 14)] = K["8"]
    rect(img, 12, 14, 3, 1, "7"); put(img, 13, 15, "6")                         # cap slices
    put(img, 19, 15, "7"); put(img, 20, 15, "6")
    img = outline(img, "0")
    for x0 in (10, 16, 22):                                                      # steam (no outline)
        for i, dx in enumerate((0, 1, 1, 0, -1, -1, 0)):
            put(img, x0 + dx, 9 - i, "6" if i % 3 else "5")
    return img


def item_lunchbox():
    """미나의 도시락: a box wrapped in teal dotted cloth, knot ears on top."""
    img = blank(32, 32)
    rect(img, 4, 14, 24, 13, "q")
    rect(img, 4, 14, 24, 2, "r"); rect(img, 4, 25, 24, 2, "p"); rect(img, 25, 14, 3, 13, "p")
    line(img, 14, 15, 5, 25, "p"); line(img, 18, 15, 26, 25, "o")               # folds to the corners
    for y in range(17, 25, 3):
        for x in range(6 + (y % 2) * 2, 25, 5):
            if img[y, x] == K["q"]:
                put(img, x, y, "x")
    disc(img, 11.5, 10.0, 3.6, "q"); disc(img, 20.5, 10.0, 3.6, "q")            # knot ears
    put(img, 10, 8, "r"); put(img, 11, 7, "r"); put(img, 19, 8, "r"); put(img, 20, 7, "r")
    put(img, 13, 12, "p"); put(img, 22, 12, "p")
    rect(img, 14, 11, 4, 5, "r"); rect(img, 14, 14, 4, 2, "q"); put(img, 17, 12, "q")   # knot
    return outline(img, "0")


def item_whetstone():
    """숫돌: a grey stone block in 3/4 view, wet sheen on top, a cyan glint."""
    img = blank(32, 32)
    poly(img, [(3, 15), (19, 9), (29, 14), (13, 20)], "5")                     # top
    poly(img, [(3, 15), (13, 20), (13, 26), (3, 21)], "3")                     # left face
    poly(img, [(13, 20), (29, 14), (29, 20), (13, 26)], "4")                   # front face
    line(img, 8, 15, 19, 11, "6"); line(img, 10, 16, 15, 14, "e")              # wet streak
    line(img, 13, 20, 28, 14, "6")                                             # top front edge light
    put(img, 20, 19, "3"); put(img, 24, 18, "3"); put(img, 17, 22, "3")          # pits
    img = outline(img, "0")
    for (x, y, k) in ((25, 5, "W"), (24, 5, "C"), (26, 5, "C"), (25, 4, "C"), (25, 6, "C"), (25, 3, "B"), (25, 7, "B")):
        put(img, x, y, k)
    return img


def item_tinder():
    """각인 부싯깃: an upright bundle of fibre tied with a brass band (blue rune), a spark above."""
    img = blank(32, 32)
    for x in range(11, 21):
        rect(img, x, 10, 1, 17, "tuj"[(x * 2) % 3])
    for (x, y) in ((11, 9), (13, 8), (14, 9), (16, 7), (17, 9), (19, 8), (20, 9), (12, 9), (18, 8)):
        put(img, x, y, "t" if x % 2 else "u")                                  # frayed top
    rect(img, 19, 10, 2, 17, "i")
    rect(img, 10, 17, 12, 5, "h"); rect(img, 10, 21, 12, 1, "g"); rect(img, 10, 17, 12, 1, "n")   # brass band
    for (x, y) in ((13, 19), (14, 18), (15, 19), (16, 20), (17, 19), (18, 18)):
        put(img, x, y, "A")
    rect(img, 11, 26, 10, 1, "i")
    img = outline(img, "0")
    for (x, y, k) in ((22, 4, "W"), (21, 4, "n"), (23, 4, "n"), (22, 3, "n"), (22, 5, "n"), (22, 2, "h"), (20, 4, "h"),
                      (24, 4, "h"), (22, 6, "h"), (25, 7, "n"), (19, 2, "n")):
        put(img, x, y, k)
    return img


ITEMS.update({"dried_mushroom": item_dried_mushroom, "dew_soup": item_dew_soup, "lunchbox": item_lunchbox,
              "whetstone": item_whetstone, "tinder": item_tinder})


def _sword(blade=("e", "f", "d"), guard=("h", "g"), grip=("c", "a", "b"), pommel=("h", "n", "g"), teeth=None, rust=()):
    img = blank(32, 32)
    for i in range(17):
        x, y = 11 + i, 20 - i
        put(img, x, y, blade[0]); put(img, x + 1, y, blade[1]); put(img, x, y + 1, blade[2])
    put(img, 28, 3, "W" if not teeth else blade[1]); put(img, 27, 4, blade[1]); put(img, 28, 4, blade[1])
    if teeth:
        for i in range(1, 15, 2):                        # saw teeth stick out of the lower-left edge
            put(img, 9 + i, 21 - i, teeth)
    for (x, y) in rust:
        put(img, x, y, "j")
    for t in range(-3, 4):
        put(img, 10 + t, 21 + t, guard[0]); put(img, 11 + t, 21 + t, guard[1])
    for i in range(4):
        x, y = 8 - i, 23 + i
        put(img, x, y, grip[0] if i % 2 == 0 else grip[1]); put(img, x + 1, y, grip[2])
    rect(img, 3, 27, 2, 2, pommel[0]); put(img, 3, 27, pommel[1]); put(img, 4, 28, pommel[2])
    return outline(img, "0")


def eq_sword_rust():
    """톱날 한손검: dark iron blade reforged from the rust tooth's bar, saw teeth on one edge, rust spots."""
    return _sword(blade=("d", "e", "4"), guard=("j", "i"), grip=("v", "i", "u"), pommel=("4", "d", "3"),
                  teeth="d", rust=((15, 16), (19, 12), (23, 8), (16, 14)))


def _coat(body, shade, light, collar, collar_top, opening, cuff, button, short_right=True, edge="2"):
    img = blank(32, 32)
    rect(img, 7, 6, 18, 4, body)
    rect(img, 9, 9, 14, 12, body)
    rect(img, 8, 20, 16, 5, body); rect(img, 7, 24, 18, 5, body)
    rect(img, 4, 8, 4, 16, shade); rect(img, 4, 8, 1, 16, body)
    rl = 13 if short_right else 16
    rect(img, 24, 8, 4, rl, shade); rect(img, 27, 8, 1, rl, edge)
    rect(img, 4, 23, 4, 1, cuff); rect(img, 24, 8 + rl - 1, 4, 1, cuff)
    rect(img, 11, 3, 10, 4, collar); rect(img, 12, 3, 8, 1, collar_top)
    for i in range(5):
        rect(img, 15 - i // 2, 6 + i, 2 + (i // 2) * 2, 1, opening)
    rect(img, 16, 11, 1, 18, shade)
    rect(img, 9, 9, 2, 19, light)
    rect(img, 21, 9, 2, 19, shade)
    put(img, 14, 14, button); put(img, 14, 18, button); put(img, 14, 22, button)
    rect(img, 7, 28, 18, 1, shade)
    return img


def eq_coat_wool():
    """양털 안감 코트: brown leather coat, fleece collar, cuffs, lining and hem."""
    img = _coat("j", "i", "t", "7", "6", "6", "7", "h")
    for (x, y) in ((11, 2), (13, 2), (16, 2), (19, 2)):
        put(img, x, y, "7")                                                    # fluffy collar edge
    rect(img, 7, 28, 18, 1, "6")
    for x in (8, 12, 17, 22):
        put(img, x, 29, "6")                                                   # fleece hem
    rect(img, 16, 11, 1, 17, "6")                                              # lining along the front
    rect(img, 4, 22, 4, 2, "7"); rect(img, 24, 19, 4, 2, "7")                  # fleece cuffs
    return outline(img, "0")


def eq_coat_ordin():
    """오르딘의 코트: the mentor's full-length coat — near black, brass trim, both sleeves long, crooked cuff stitches."""
    img = _coat("2", "1", "3", "3", "4", "0", "h", "h", short_right=False, edge="1")
    rect(img, 7, 28, 18, 1, "g"); rect(img, 16, 11, 1, 17, "g")               # brass trim
    for (x, y) in ((4, 22), (6, 21), (25, 22), (27, 21), (26, 23)):
        put(img, x, y, "n")                                                    # crooked stitches
    return outline(img, "0")


def eq_acc_wrist():
    """가죽 손목띠: a leather wristband seen from above-front, brass buckle and studs."""
    img = blank(32, 32)
    yy, xx = np.mgrid[0:32, 0:32]
    outer = np.hypot((xx + 0.5 - 16) / 12.5, (yy + 0.5 - 17) / 8.5) <= 1
    hole = np.hypot((xx + 0.5 - 16) / 9.5, (yy + 0.5 - 14.5) / 4.6) <= 1
    band = outer & ~hole
    img[band] = K["j"]
    img[band & (yy <= 13)] = K["i"]                                            # far side (inside, darker)
    img[band & (yy >= 23)] = K["i"]
    img[band & (yy == 19) & ((xx < 9) | (xx > 22))] = K["t"]
    for x in range(8, 25, 3):
        if band[21, x]:
            put(img, x, 21, "u")                                               # stitches
    rect(img, 13, 19, 6, 6, "h"); rect(img, 14, 20, 4, 4, "j"); rect(img, 13, 24, 6, 1, "g")   # buckle
    rect(img, 15, 20, 1, 4, "n")
    put(img, 6, 18, "h"); put(img, 25, 18, "h")
    return outline(img, "0")


def eq_acc_chain_ring():
    """물레 사슬 고리: a silver ring, two chain links and a tiny wooden spinning-wheel charm."""
    img = blank(32, 32)
    disc(img, 11.5, 10.5, 6.6, "d", r_in=3.6)
    disc(img, 10.5, 9.5, 6.0, "e", r_in=4.6)
    for (cx, cy) in ((17.5, 16.5), (20.5, 19.5)):
        disc(img, cx, cy, 2.4, "d", r_in=1.0)
    put(img, 17, 15, "f")
    disc(img, 23.5, 24.5, 6.0, "j", r_in=4.4)                                 # wheel rim
    line(img, 20, 24, 27, 24, "i"); line(img, 23, 21, 23, 28, "i"); put(img, 21, 22, "i"); put(img, 25, 26, "i")
    put(img, 23, 24, "h"); put(img, 22, 20, "t")
    img = outline(img, "0")
    put(img, 8, 6, "f")
    return img


def eq_acc_stamp():
    """출근 도장 부적: a little wooden stamp with a red face, hung on a cord, brass plate on the front."""
    img = blank(32, 32)
    disc(img, 16, 3.5, 2.4, "v", r_in=1.0)                                     # cord loop
    disc(img, 16, 8.5, 3.6, "j"); put(img, 14, 6, "t"); put(img, 15, 6, "t")    # knob
    rect(img, 14, 11, 4, 4, "i"); rect(img, 14, 11, 1, 4, "j")                  # neck
    rect(img, 8, 15, 16, 8, "j"); rect(img, 8, 15, 16, 1, "t"); rect(img, 21, 15, 3, 8, "i")   # block
    rect(img, 13, 18, 6, 2, "h"); rect(img, 13, 19, 6, 1, "g")                  # brass plate
    rect(img, 8, 23, 16, 3, "l"); rect(img, 8, 25, 16, 1, "k")                  # red face
    return outline(img, "0")


def eq_dagger_chain():
    """사슬 단검 (고정): short silver dagger, navy grip, chain coiled from the pommel."""
    img = blank(32, 32)
    for i in range(11):
        x, y = 15 + i, 16 - i
        put(img, x, y, "e"); put(img, x + 1, y, "f"); put(img, x, y + 1, "d")
    put(img, 26, 5, "W"); put(img, 27, 5, "f")
    for t in range(-2, 3):
        put(img, 14 + t, 17 + t, "d"); put(img, 15 + t, 17 + t, "c")
    for i in range(3):
        put(img, 12 - i, 19 + i, "c" if i % 2 == 0 else "a"); put(img, 13 - i, 19 + i, "b")
    disc(img, 8.5, 23.5, 1.8, "d", r_in=0.6)                                    # pommel ring
    for k, (cx, cy) in enumerate(((6.5, 26.5), (5.5, 29.5), (9.5, 29.5), (13.5, 29.0), (16.5, 27.0))):
        disc(img, cx, cy, 1.7, "d" if k % 2 == 0 else "4", r_in=0.5)            # chain
    return outline(img, "0")


EQUIP.update({"sword_rust": eq_sword_rust, "coat_wool": eq_coat_wool, "coat_ordin": eq_coat_ordin,
              "acc_wrist": eq_acc_wrist, "acc_chain_ring": eq_acc_chain_ring, "acc_stamp": eq_acc_stamp,
              "dagger_chain": eq_dagger_chain})


# ------------------------------------------------------------------ forge equipment (2026-11-30, Torben's forge)
# Drawn by the dot first-gen session in ArtSource/src/equip_new/equip_forge.py, user-approved 11-30 ("이대로 넣어").
# Moved here unchanged (only `ui._sword` / `ui._coat` -> `_sword` / `_coat`); do not redraw.
def eq_sword_rune():
    """룬 새긴 검: the plain one-handed sword's shape, a cool steel blade with three blue rune stones set along its
    spine, an engraved line between them, a cyan stone in the pommel (the mana weapon)."""
    img = _sword(blade=("e", "f", "d"), guard=("d", "c"), grip=("b", "a", "c"), pommel=("B", "C", "A"))
    for i in range(3, 15, 1):                               # the engraved channel down the blade
        if i % 4 != 1:
            put(img, 11 + i, 20 - i, "c")
    for (x, y) in ((14, 17), (18, 13), (22, 9)):            # rune stones (2 px: light over deep)
        put(img, x, y, "C"); put(img, x + 1, y, "B"); put(img, x, y + 1, "B"); put(img, x + 1, y + 1, "A")
    put(img, 28, 3, "C")                                    # the point takes the light
    for (x, y, k) in ((25, 2, "B"), (30, 5, "B"), (12, 13, "A"), (21, 16, "A")):   # a little glow off it
        if img[y, x] < 0:
            put(img, x, y, k)
    return img


def eq_sword_iron():
    """무쇠 덧날 검: a THICK one-handed sword of grey iron; a second, paler plate (the melted rusty helmet) is
    riveted over the lower half of the blade and stands a pixel proud of it, the point is blunt and heavy,
    plain iron guard, leather grip."""
    img = blank(32, 32)

    def band(i, keys, k0=-1):
        x, y = 10 + i, 21 - i
        for j, key in enumerate(keys):                      # across the blade: upper-left (lit) -> lower-right (shade)
            k = k0 + j
            put(img, x + k, y + k, key); put(img, x + k + 1, y + k, key)
    for i in range(16):                                     # the blade: (10,21) -> (25,6), about 4 px wide
        band(i, ("e", "d", "4"))
    for (x, y, k) in ((26, 4, "e"), (27, 4, "e"), (27, 5, "d"), (28, 5, "d"), (28, 6, "4"), (27, 6, "4")):   # blunt point
        put(img, x, y, k)
    for i in range(1, 9):                                   # the added plate, one step wider and paler
        band(i, ("f", "e", "e", "c"), k0=-2)
    band(9, ("3", "3", "3", "3"), k0=-2)                    # its forged-on end: a dark seam
    for i in (2, 5, 8):                                     # rivets
        put(img, 10 + i, 21 - i, "h")
    for (x, y) in ((22, 10), (24, 9), (21, 12)):            # old rust that came through
        put(img, x, y, "j")
    for t in range(-4, 5):                                  # heavy iron guard
        put(img, 8 + t, 22 + t, "4"); put(img, 9 + t, 22 + t, "3")
    put(img, 4, 18, "d"); put(img, 5, 18, "d")
    for i in range(4):                                      # leather grip
        x, y = 6 - i, 25 + i
        put(img, x, y, "u" if i % 2 == 0 else "i"); put(img, x + 1, y, "v")
    rect(img, 1, 28, 3, 3, "4"); put(img, 1, 28, "d"); put(img, 3, 30, "3")      # iron pommel
    return outline(img, "0")


def eq_coat_mana():
    """푸른 실 코트: the coat shape of the others in soft blue, the lining quilted with pale feather thread (the
    stitching shows along the front, hem and cuffs), white pearl buttons."""
    img = _coat("c", "b", "d", "e", "f", "A", "C", "W", short_right=True, edge="a")
    for y in range(11, 28, 2):                              # quilting down the front edge
        put(img, 17, y, "B"); put(img, 15, y + 1, "A")
    for x in range(8, 24, 2):                               # and along the hem
        put(img, x, 27, "B")
    rect(img, 7, 28, 18, 1, "A")
    for (x, y) in ((11, 15), (20, 13), (12, 23), (19, 21)):   # feather thread glints, few
        put(img, x, y, "e")
    for (x, y) in ((14, 14), (14, 18), (14, 22)):           # pearls: white with a grey underside
        put(img, x, y, "W"); put(img, x, y + 1, "e")
    put(img, 12, 2, "W"); put(img, 19, 2, "W")              # pale collar tips
    return outline(img, "0")


def eq_acc_eye_ring():
    """눈돌 반지: a silver ring seen from the front with one long brass bezel on top; in it two moss-green eye
    stones, almond shaped, set point to point so they look at each other (a dark slit in each, on its inner side)."""
    img = blank(32, 32)
    disc(img, 15.5, 20.0, 8.6, "d", r_in=5.6)               # band
    disc(img, 14.7, 19.2, 8.0, "e", r_in=6.4)               # lit inner-left edge
    yy, xx = np.mgrid[0:32, 0:32]
    band = (img == K["d"]) | (img == K["e"])
    img[band & (yy > 26)] = K["c"]                          # underside in shade
    rect(img, 8, 7, 16, 7, "g"); rect(img, 9, 6, 14, 1, "h"); rect(img, 8, 7, 16, 1, "h"); rect(img, 9, 14, 14, 1, "i")   # bezel
    put(img, 8, 7, "g"); put(img, 23, 13, "i"); put(img, 8, 13, "i")
    for cx, look in ((12.0, 1), (20.0, -1)):                # two almond stones, points towards the middle
        for y, w in ((8, 2), (9, 4), (10, 5), (11, 4), (12, 2)):
            x0 = int(round(cx - w / 2.0 + (0.5 * look if w < 5 else 0)))
            for x in range(x0, x0 + w):
                put(img, x, y, "z" if y < 10 else "y")
        put(img, int(cx + look * 1.0), 9, "0"); put(img, int(cx + look * 1.0), 10, "0"); put(img, int(cx + look * 1.0), 11, "1")
        put(img, int(cx - look * 1.0), 9, "x")              # glint on the outer side
    put(img, 15, 10, "n"); put(img, 16, 10, "n")            # the bead between them
    put(img, 9, 17, "f"); put(img, 8, 19, "f")              # shine on the band
    return outline(img, "0")


def eq_acc_ruby():
    """홍옥 목걸이: a fine gold chain hanging in a loop, one cut ruby in a gold claw at the bottom."""
    img = blank(32, 32)
    for k in range(0, 181, 9):                              # the chain: a hanging loop of links
        a = np.radians(k)
        x, y = 15.5 - 10.5 * np.cos(a), 4.0 + 13.0 * np.sin(a)
        put(img, int(round(x)), int(round(y)), "h" if (k // 9) % 2 == 0 else "g")
    put(img, 5, 3, "h"); put(img, 26, 3, "h"); put(img, 5, 2, "g"); put(img, 26, 2, "g")
    rect(img, 14, 17, 4, 2, "h"); put(img, 14, 18, "g"); put(img, 17, 18, "g"); put(img, 15, 16, "n")   # the claw
    gem = [(16, 19, 2), (15, 20, 4), (14, 21, 6), (13, 22, 8), (13, 23, 8), (14, 24, 6), (15, 25, 4), (16, 26, 2)]
    for x0, y, w in gem:                                    # the stone: a long cut drop
        for x in range(x0 - 1, x0 - 1 + w):
            put(img, x, y, "l")
    for (x, y) in ((13, 21), (12, 22), (12, 23), (13, 22), (14, 20)):           # lit upper-left facet
        put(img, x, y, "m")
    for (x, y) in ((18, 23), (19, 23), (18, 24), (17, 25), (16, 26), (19, 22), (15, 26)):   # deep lower-right facet
        put(img, x, y, "k")
    put(img, 13, 21, "n"); put(img, 14, 22, "W")            # the spark in it
    return outline(img, "0")


EQUIP.update({"sword_rune": eq_sword_rune, "sword_iron": eq_sword_iron, "coat_mana": eq_coat_mana,
              "acc_eye_ring": eq_acc_eye_ring, "acc_ruby": eq_acc_ruby})


def icon_whet():
    """상태 칸: 숫돌 대기(다음 싸움 첫 공격 +) — a small whetstone with a cyan glint."""
    img = blank(16, 16)
    poly(img, [(1, 8), (9, 5), (14, 7), (6, 10)], "5")
    poly(img, [(1, 8), (6, 10), (6, 13), (1, 11)], "3")
    poly(img, [(6, 10), (14, 7), (14, 10), (6, 13)], "4")
    line(img, 4, 8, 9, 6, "6")
    img = outline(img, "0")
    for (x, y, k) in ((12, 2, "W"), (11, 2, "C"), (13, 2, "C"), (12, 1, "C"), (12, 3, "C")):
        put(img, x, y, k)
    return img


NEW_ICONS["whet"] = icon_whet


# ------------------------------------------------------------------ 귀환석 (2026-12-07, 메인 요청: 소지품 창 ui_items/return_stone · return_stone_cracked)
_RUNE = [(3, 0), (2, 1), (4, 1), (1, 2), (5, 2), (2, 3), (4, 3), (3, 4), (2, 5), (4, 5), (1, 6), (5, 6)]   # othala: diamond + crossed legs


def _ellipse(img, cx, cy, rx, ry, key):
    H, W = img.shape
    yy, xx = np.mgrid[0:H, 0:W]
    m = ((xx + 0.5 - cx) / rx) ** 2 + ((yy + 0.5 - cy) / ry) ** 2 <= 1.0
    img[m] = K[key]
    return m


def _stone_base():
    """palm-sized flat river stone, 3/4 from above: slate blue, rim band below, light from the top left."""
    img = blank(32, 32)
    _ellipse(img, 16.0, 18.5, 12.5, 9.0, "a")            # rim / underside
    _ellipse(img, 16.0, 17.0, 12.5, 8.5, "b")            # side band
    top = _ellipse(img, 16.0, 15.5, 12.0, 7.5, "c")      # flat top face
    _ellipse(img, 14.0, 13.5, 8.5, 4.5, "c")
    # top-left light crescent
    H, W = img.shape
    yy, xx = np.mgrid[0:H, 0:W]
    d_out = ((xx + 0.5 - 16.0) / 12.0) ** 2 + ((yy + 0.5 - 15.5) / 7.5) ** 2
    d_in = ((xx + 0.5 - 17.5) / 11.0) ** 2 + ((yy + 0.5 - 16.8) / 6.8) ** 2
    img[(d_out <= 1.0) & (d_in > 1.0) & (xx < 20) & (yy < 16)] = K["d"]
    for (x, y) in ((8, 11), (9, 10), (10, 10)):
        put(img, x, y, "e")
    # front of the band catches a little light, a pit or two
    put(img, 9, 22, "c"); put(img, 10, 23, "c"); put(img, 22, 22, "a"); put(img, 25, 19, "a")
    return img


def _rune(img, ox, oy, groove, glow, hot):
    for (x, y) in _RUNE:
        put(img, ox + x, oy + y, glow)
    put(img, ox + 3, oy + 0, hot); put(img, ox + 3, oy + 4, hot)
    # carved groove shadow just below-right of each stroke where the stone shows
    for (x, y) in _RUNE:
        if img[oy + y + 1, ox + x + 1] == K["c"]:
            put(img, ox + x + 1, oy + y + 1, groove)


def item_return_stone():
    """귀환석: a palm-sized flat slate stone with the homeward rune (othala) cut into its face, glowing cyan."""
    img = _stone_base()
    _rune(img, 13, 12, "b", "B", "C")
    img = outline(img, "0")
    for (x, y, k) in ((16, 9, "A"), (12, 15, "A"), (20, 15, "A")):     # faint glow off the rune
        if img[y, x] == K["c"]:
            put(img, x, y, k)
    return img


def item_return_stone_cracked():
    """금 간 귀환석: the same stone, rune gone dull, split by a white crack (with a branch) and a chipped rim."""
    img = _stone_base()
    _rune(img, 13, 12, "b", "A", "A")
    crack = [(25, 10), (24, 11), (23, 12), (23, 13), (22, 14), (21, 15), (20, 15), (19, 16), (18, 17), (17, 17),
             (16, 18), (15, 19), (14, 19), (13, 20), (12, 21), (11, 22), (10, 23)]
    branch = [(19, 16), (19, 17), (20, 18), (20, 19), (21, 20)]
    small = [(14, 19), (13, 18), (12, 18), (11, 17)]
    for (x, y) in crack + branch + small:
        put(img, x, y, "f")
        if img[y + 1, x] not in (K["f"], T) and (x, y + 1) not in crack + branch + small:
            put(img, x, y + 1, "a")                       # shadow under the split
    put(img, 24, 11, "W"); put(img, 21, 15, "W"); put(img, 16, 18, "W")
    for (x, y) in ((27, 11), (28, 12), (27, 12), (28, 13)):   # a chip out of the rim
        img[y, x] = T
    img = outline(img, "0")
    return img


ITEMS.update({"return_stone": item_return_stone, "return_stone_cracked": item_return_stone_cracked})


# ------------------------------------------------------------------ 탑 귀환 결산 도장 (2026-12-07, UI_SPEC 17-1)
def seal(kind):
    """56x56 big seal for the tower return record (centre transparent: the word is TMP text, like ui_stamp).
    return = blue double ring (스스로 귀환) · down = red double ring with a chipped edge (쓰러짐) ·
    clear = gold double ring inside a ring of rays (정복). Worn pixels so it reads as ink."""
    img = blank(56, 56)
    c = 28.0
    if kind == "clear":                                         # gold foil rosette: 16-point edge, inner ring, rust outline
        H, W = img.shape
        yy, xx = np.mgrid[0:H, 0:W]
        dx, dy = xx + 0.5 - c, yy + 0.5 - c
        d = np.sqrt(dx ** 2 + dy ** 2)
        ang = np.arctan2(dy, dx)
        t = np.abs(((np.degrees(ang) % 22.5) / 22.5) * 2 - 1)   # 1 at a point, 0 between
        edge = 23.2 + 3.6 * t
        body = d <= edge
        img[body] = K["h"]
        img[body & (d > edge - 1.3)] = K["g"]                   # rim shade
        img[body & (d > 18.0) & (d <= 19.2)] = K["g"]           # inner ring
        lit = body & (d <= 17.0) & (d > 15.4) & (dx < -2) & (dy < -2)
        img[lit] = K["n"]                                       # light on the inner rim, top left
        img[body & (d > 20.5) & (d <= 22.0) & (dx < -4) & (dy < -4)] = K["n"]
        img = outline(img, "i")
        wear = ((14, 9), (47, 40), (27, 2), (6, 33))
    else:
        ink = "A" if kind == "return" else "l"
        disc(img, c, c, 27.5, ink, 25.0)
        disc(img, c, c, 22.6, ink, 21.4)
        for a in range(0, 360, 90):
            r = np.radians(a + 45)
            put(img, int(c + 24.2 * np.cos(r)), int(c + 24.2 * np.sin(r)), ink)
        wear = ((7, 14), (47, 38), (28, 0), (1, 30), (40, 53), (15, 50), (50, 12))
        if kind == "down":                                      # a chip out of the lower right, darker ink pooling
            for (x, y) in ((44, 46), (45, 45), (46, 44), (45, 46), (46, 45), (47, 43)):
                img[y, x] = T
            for (x, y) in ((8, 20), (9, 19), (30, 54), (31, 54), (54, 26)):
                if img[y, x] == K["l"]:
                    put(img, x, y, "k")
    for (x, y) in wear:
        if kind != "clear" or img[y, x] == K["h"]:
            img[y, x] = T if kind != "clear" else K["n"]
    return img


SEALS = ("return", "down", "clear")
