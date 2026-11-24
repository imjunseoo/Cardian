"""Top-down (Pokemon-style 3/4) field test tiles — Assets/Art/Field/top_*.aseprite (main 2026-11-24, user:
"포켓몬식 탑다운도 시험판으로 만들어봐"). 16x16 ground tiles + a 16x8 cliff face, 1 frame, layer `tile`.
Drawn here (no credits). Every pattern is periodic on 16 px (stamps wrap with modulo, the cobble
Voronoi uses torus distance), so tiles join without seams; calm, low contrast (user: repeating
patterns tire the eyes) + variants the game mixes per cell.
Run: python ArtSource/src/field/top_tiles.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from px import *

N = 16


def fill(k, w=N, h=N):
    return np.full((h, w), K[k], np.int16)


def stamp(img, pts, x0, y0):
    h, w = img.shape
    for dx, dy, k in pts:
        img[(y0 + dy) % h, (x0 + dx) % w] = K[k]


# ------------------------------------------------------------------ grass (same build as the iso grass)
TUFT = [(0, 0, "w"), (2, 0, "w"), (0, 1, "q"), (1, 1, "w"), (2, 1, "q")]
SHADE = [(0, 0, "q"), (1, 0, "q")]
SPECK = [(0, 0, "w")]
GRASS = {
    "a": [(TUFT, 3, 4), (SHADE, 10, 2), (SHADE, 12, 11), (SPECK, 7, 12)],
    "b": [(TUFT, 10, 9), (SHADE, 3, 6), (SHADE, 8, 14), (SPECK, 13, 3)],
    "c": [(TUFT, 6, 13), (SHADE, 12, 5), (SHADE, 2, 10), (SPECK, 4, 2)],
}
FLOWERS = [(4, 4, "8", "9"), (11, 7, "7", "h"), (6, 12, "8", "9")]


def grass(v="a"):
    img = fill("r")
    for pts, x, y in GRASS[v]:
        stamp(img, pts, x, y)
    return img


def grass_flower():
    img = grass("a")
    for x, y, petal, mid in FLOWERS:
        stamp(img, [(0, -1, petal), (-1, 0, petal), (1, 0, petal), (0, 0, mid), (0, 1, "p")], x, y)
    return img


# ------------------------------------------------------------------ path (flat, sparse pebbles)
# a Voronoi cobble version was tried: at 16 px it turned into noise and its repeat was loud -> a flat
# pale lavender path with a few pebbles, like the grass (calm, variants move the pebbles).
PEBBLE = [(0, 0, "7"), (1, 0, "7"), (0, 1, "5"), (1, 1, "5")]
SMALL = [(0, 0, "7"), (0, 1, "5")]
DOT = [(0, 0, "5")]
PATH = {
    "a": [(PEBBLE, 4, 3), (PEBBLE, 11, 10), (SMALL, 12, 2), (SMALL, 3, 12), (DOT, 8, 7), (DOT, 14, 14)],
    "b": [(PEBBLE, 10, 4), (PEBBLE, 2, 9), (SMALL, 7, 13), (SMALL, 14, 9), (DOT, 6, 2), (DOT, 12, 15)],
}


def path(v="a"):
    img = fill("6")
    for pts, x, y in PATH[v]:
        stamp(img, pts, x, y)
    return img


# ------------------------------------------------------------------ ruin stone top (staggered slabs)
def stone_top():
    img = fill("6")
    for y in range(N):
        for x in range(N):
            joint_x = 0 if y < 8 else 8
            if y in (0, 8) or x == joint_x:
                img[y, x] = K["4"]
            elif y in (1, 9) or x == (joint_x + 1) % N:
                img[y, x] = K["7"]                    # lit edge under / right of a joint
            elif y in (7, 15):
                img[y, x] = K["5"]
    stamp(img, [(0, 0, "5"), (1, 1, "5"), (2, 1, "5"), (3, 2, "5")], 3, 3)        # hairline crack
    stamp(img, [(0, 0, "q"), (1, 0, "p"), (0, 1, "p")], 12, 13)                    # moss in a joint corner
    stamp(img, [(0, 0, "q")], 6, 11)
    return img


def wall():
    """16x8 cliff face under a raised stone cell; stacks every 8 px. Two staggered half-courses."""
    img = fill("4", N, 8)
    for y in range(8):
        for x in range(N):
            jx = 4 if y < 4 else 12
            if y in (3, 7) or x == jx:
                img[y, x] = K["3"]                    # mortar
            elif y in (0, 4) or x == (jx + 1) % N:
                img[y, x] = K["5"]                    # lit top / left edge of each block
    stamp(img, [(0, 0, "p"), (0, 1, "q")], 9, 0)                                  # a moss drip
    return img


# ------------------------------------------------------------------ bridge (spans left-right)
def bridge():
    """boards across the walking direction (vertical boards side by side), rails top and bottom."""
    img = fill("j")
    for y in range(N):
        for x in range(N):
            if y in (0, 15):
                img[y, x] = K["i"]
            elif y in (1, 14):
                img[y, x] = K["g"] if y == 1 else K["v"]
            elif x % 4 == 3:
                img[y, x] = K["i"]                    # gap between boards
            elif x % 4 == 0:
                img[y, x] = K["g"]                    # lit board edge
    for x in (1, 5, 9, 13):                           # nails under the rails
        img[2, x] = K["h"]; img[13, x] = K["h"]
    return img


# ------------------------------------------------------------------ water (2 frames, periodic)
RIPPLES = [((1, 2), 4), ((9, 6), 3), ((4, 11), 4), ((12, 14), 3)]
SPARKS = [(7, 1), (14, 9), (2, 7)]


def water(frame=0):
    img = fill("A")
    sh = 2 * frame
    for (rx, ry), ln in RIPPLES:
        for i in range(ln):
            img[ry, (rx + sh + i) % N] = K["B"]
        for i in range(1, ln - 1):
            img[(ry + 1) % N, (rx + sh + i) % N] = K["c"]
    for x, y in SPARKS[frame:frame + 2]:
        img[y, (x + 3 * frame) % N] = K["C"]
    return img


def tiles():
    return {
        "top_grass": grass("a"), "top_grass_b": grass("b"), "top_grass_c": grass("c"),
        "top_grass_flower": grass_flower(),
        "top_path": path("a"), "top_path_b": path("b"),
        "top_stone": stone_top(), "top_bridge": bridge(),
        "top_water": water(0), "top_water_2": water(1),
        "top_wall": wall(),
    }


def main(build=True):
    for n, img in tiles().items():
        h, w = img.shape
        a = Asset(f"Assets/Art/Field/{n}.aseprite", w, h, ["tile"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    print("tiles:", list(tiles()))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
