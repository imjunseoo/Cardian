"""Story items for the inventory window (main 2026-11-25, UI_SPEC 13-1): one file `ui_items`, 32x32, ONE LAYER
PER ITEM (layer name = the script id without `item_`), Cardian palette, outline 0, centred. Drawn here (no
PixelLab). The look follows the UI mockup's placeholders (ArtSource/ui/mockups/field_items.png).
  blank_card    upright silver card, an empty recess in the middle, an ice sparkle
  dowin_bullet  brass case + black flint tip with a cyan engraving
  torben_box    wooden tool box, iron corners and handle, a faded name plate
  dew_mushroom  pink cap with white spots, a dew drop at the cap's edge
File: Assets/Art/Items/ui_items.aseprite (outside Assets/Art/UI, the UI session's folder). The code looks for
sprites `ui_items/<layer>`, so the importer has to split layers (like ui_icons): see ART_LOG.
Run: python ArtSource/src/items/items.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *

S = 32


def ring(img, key="0"):
    return outline(img, key)


def blank_card():
    img = blank(S, S)
    x0, y0, x1, y1 = 9, 4, 22, 27                      # card body (inclusive), outline added around it
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            k = "e"
            if x == x0 or y == y0:
                k = "f"                                  # lit top / left rim
            elif x == x1 or y == y1:
                k = "d"                                  # shaded right / bottom rim
            img[y, x] = K[k]
    # the empty recess: shadow on its top / left, light on its bottom / right
    rx0, ry0, rx1, ry1 = 12, 8, 19, 23
    for y in range(ry0, ry1 + 1):
        for x in range(rx0, rx1 + 1):
            if x == rx0 or y == ry0:
                k = "c"
            elif x == rx1 or y == ry1:
                k = "f"
            else:
                k = "d"
            img[y, x] = K[k]
    for x, y in ((13, 9), (14, 9), (13, 10)):            # cold glint inside the recess
        img[y, x] = K["e"]
    img = ring(img)
    # ice sparkle off the top right corner (on top of the outline)
    for x, y, k in ((24, 1, "C"), (24, 2, "B"), (24, 4, "B"), (24, 5, "C"), (22, 3, "C"), (23, 3, "B"),
                    (25, 3, "B"), (26, 3, "C"), (24, 3, "W")):
        img[y, x] = K[k]
    return img


def dowin_bullet():
    img = blank(S, S)
    cx = 16                                               # the bullet stands on x 12..19
    # flint tip: a pointed dome, rows 4..13
    tip = {4: (15, 16), 5: (14, 17), 6: (14, 17), 7: (13, 18), 8: (13, 18), 9: (12, 19), 10: (12, 19),
           11: (12, 19), 12: (12, 19), 13: (12, 19)}
    for y, (a, b) in tip.items():
        for x in range(a, b + 1):
            k = "2"
            if x <= a + 1 and y < 11:
                k = "3"                                  # light on the left of the flint
            if x == b:
                k = "1"
            img[y, x] = K[k]
    # cyan engraving: a small rune on the flint
    for x, y, k in ((15, 7, "B"), (16, 8, "B"), (15, 9, "B"), (16, 10, "A"), (17, 9, "A"), (14, 10, "A"),
                    (15, 11, "B")):
        img[y, x] = K[k]
    # brass case rows 14..26, a crimp ring at 14, the rim at 25..27
    for y in range(14, 28):
        a, b = (11, 20) if y >= 25 else (12, 19)
        for x in range(a, b + 1):
            k = "h"
            if x >= b - 1:
                k = "g"
            if x == a + 1 and y < 25:
                k = "n"                                  # bright line down the case
            if y in (14, 25):
                k = "g" if x < b else "i"                # crimp / rim grooves
            if y == 27:
                k = "g" if x < b else "i"
            img[y, x] = K[k]
    img[26, 15] = K["i"]; img[26, 16] = K["i"]          # primer
    return ring(img)


def torben_box():
    img = blank(S, S)
    # handle: an iron arch over the lid
    for x, y in ((12, 8), (13, 7), (14, 7), (15, 7), (16, 7), (17, 7), (18, 7), (19, 8), (12, 9), (19, 9),
                 (12, 10), (19, 10)):
        img[y, x] = K["c"]
    for x in range(13, 19):
        img[8, x] = K["d"] if x < 16 else K["c"]
    # lid top (rows 11..13) and front (rows 14..26), x 5..26
    for y in range(11, 27):
        for x in range(5, 27):
            if y <= 13:
                k = "h" if y == 11 else "g"
            else:
                k = "j"
                if (y - 14) % 4 == 3:
                    k = "i"                              # plank seams
                if x >= 25:
                    k = "i"                              # shaded right side
                if y == 16:
                    k = "i"                              # lid edge
            img[y, x] = K[k]
    # iron corner brackets
    for x, y in ((5, 11), (6, 11), (5, 12), (25, 11), (26, 11), (26, 12), (5, 25), (5, 26), (6, 26), (26, 25),
                 (26, 26), (25, 26), (5, 14), (6, 14), (5, 15), (25, 14), (26, 14), (26, 15)):
        img[y, x] = K["d"] if x < 16 else K["c"]
    # the name plate: pale, its letters faded (one name blurred out, as in the script)
    for y in range(19, 24):
        for x in range(11, 21):
            k = "7" if y in (19, 23) or x in (11, 20) else "6"
            img[y, x] = K[k]
    for x in (13, 14, 16):
        img[21, x] = K["4"]
    for x in (17, 18):
        img[21, x] = K["5"]                              # the faded part
    img[19, 11] = K["g"]; img[19, 20] = K["g"]; img[23, 11] = K["g"]; img[23, 20] = K["g"]   # nails
    # latch
    img[16, 15] = K["d"]; img[16, 16] = K["c"]; img[17, 15] = K["d"]; img[17, 16] = K["c"]
    return ring(img)


def dew_mushroom():
    img = blank(S, S)
    # stem
    for y in range(16, 27):
        for x in range(13, 19):
            k = "s" if x < 17 else "t"
            if x == 13:
                k = "7"
            img[y, x] = K[k]
    for x in range(12, 20):
        img[27, x] = K["t"] if x < 18 else "u" and K["u"]
    # cap: half ellipse, centre (16, 16), rx 11, ry 11, then a flat underside
    for y in range(5, 18):
        for x in range(4, 28):
            dx, dy = (x + 0.5 - 16) / 11.0, (y + 0.5 - 16.5) / 11.0
            if dx * dx + dy * dy <= 1.0 and y <= 16:
                lit = -dx - dy * 0.8
                k = "7" if lit > 1.05 else "8" if lit > -0.2 else "9"
                img[y, x] = K[k]
    for x in range(6, 26):                                # underside / gills
        if img[16, x] >= 0:
            img[16, x] = K["9"] if x % 2 else K["4"]
    # white spots
    for x, y in ((10, 9), (11, 9), (10, 10), (16, 7), (17, 7), (20, 10), (21, 10), (21, 11), (14, 12),
                 (24, 13), (8, 13)):
        img[y, x] = K["W"]
    img = ring(img)
    # the dew drop hanging from the cap's right edge
    for x, y, k in ((27, 17, "0"), (26, 18, "0"), (28, 18, "0"), (27, 18, "C"), (26, 19, "0"), (27, 19, "B"),
                    (28, 19, "0"), (27, 20, "0"), (27, 18, "W")):
        img[y, x] = K[k]
    # a tuft of moss at the foot
    for x, y, k in ((10, 27, "q"), (11, 26, "r"), (11, 27, "q"), (20, 27, "q"), (21, 26, "q"), (21, 27, "p")):
        if img[y, x] < 0 or KEYS[img[y, x]] == "0":
            img[y, x] = K[k]
    return img


ITEMS = {"blank_card": blank_card, "dowin_bullet": dowin_bullet, "torben_box": torben_box,
         "dew_mushroom": dew_mushroom}


def preview(out, s=6):
    """each item on the inventory cell colour (navy) at 6x, and at 2x (how it looks in the window)"""
    imgs = {n: f() for n, f in ITEMS.items()}
    cell = (35, 44, 78)
    W = len(imgs) * (S * s + 12) + 12
    sheet = Image.new("RGBA", (W, S * s + 24 + S * 2 + 12), (20, 18, 34, 255))
    for i, (n, img) in enumerate(imgs.items()):
        sheet.alpha_composite(scaled(img, s, cell), (12 + i * (S * s + 12), 12))
        sheet.alpha_composite(scaled(img, 2, cell), (12 + i * (S * s + 12), 24 + S * s))
    sheet.save(out)
    return out


def main(build=True):
    # CANCELLED (main 2026-11-25): the UI session drew Assets/Art/UI/ui_items.aseprite; a second `ui_items`
    # under Assets/Art would clash by name. Kept only as a reference drawing — do not export.
    raise SystemExit("cancelled: Assets/Art/UI/ui_items.aseprite (UI session) is the real file")
    layers = list(ITEMS)
    a = Asset("Assets/Art/Items/ui_items.aseprite", S, S, layers, preview_bg=(35, 44, 78))
    a.add({n: f() for n, f in ITEMS.items()}, 100)
    export(a, "items", build=build, previews=False)
    print(preview(os.path.join(PREVIEWS, "items", "ui_items.png")))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
