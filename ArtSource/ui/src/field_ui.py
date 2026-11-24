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
