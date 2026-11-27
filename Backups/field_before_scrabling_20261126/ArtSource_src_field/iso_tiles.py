"""Isometric field test tiles — Assets/Art/Field/iso_*.aseprite (32x32, 1 frame, layer `tile`).
Geometry = IsoField.cs IsoArt.Block: rows 0..15 = top diamond (row y half-width 2(y+1) for y<8,
2(16-y) after; rows 0 and 15 are 4 px wide), then per column x the side face rows edge+1..edge+H,
edge = 8 + x//2 (x<16) or 8 + (31-x)//2, H = 16 (half block: 8). Left face lit, right face dark.
Source: PixelLab create_isometric_tile (block, 32px) -> recoloured onto the Cardian palette by
LUMINANCE RANK into our ramps (keeps the AI texture and shading, forces our hues), clipped to the
exact block mask, holes filled. Water is drawn here (2 frames), its ripples are periodic on the
iso lattice so neighbouring tiles join without a seam.
Run: python ArtSource/src/field/iso_tiles.py [--no-build]"""
import sys, os, colorsys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "field", "tiles")


def block_mask(side_h=16):
    top = np.zeros((32, 32), bool)
    side = np.zeros((32, 32), int)  # 0 none, 1 left face, 2 right face
    for y in range(16):
        half = 2 * (y + 1) if y < 8 else 2 * (16 - y)
        top[y, 16 - half:16 + half] = True
    for x in range(32):
        edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
        for k in range(1, side_h + 1):
            side[edge + k, x] = 1 if x < 16 else 2
    side[top] = 0
    return top, side


def lum(rgb):
    return 0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]


def rank_map(vals, ramp, fracs):
    """assign ramp keys by luminance rank: the darkest fracs[0] of the pixels -> ramp[0], ..."""
    out = np.empty(len(vals), np.int16)
    order = np.argsort(vals, kind="stable")
    cum = np.cumsum(fracs) / np.sum(fracs)
    start = 0
    for k, c in zip(ramp, cum):
        end = int(round(c * len(vals)))
        out[order[start:end]] = K[k]
        start = end
    out[order[start:]] = K[ramp[-1]]
    return out


def classify_hsv(rgb):
    r, g, b = [rgb[..., i] / 255.0 for i in range(3)]
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    hue = np.zeros_like(mx)
    d = np.maximum(mx - mn, 1e-6)
    hue = np.where(mx == r, ((g - b) / d) % 6, hue)
    hue = np.where(mx == g, (b - r) / d + 2, hue)
    hue = np.where(mx == b, (r - g) / d + 4, hue)
    return hue * 60, sat, mx


def remap(name, classes, side_h=16, region_classes=False):
    """classes: list of (selector, ramp, fracs). selector(hue, sat, val, L, region) -> bool mask.
    region: 0 top, 1 left side, 2 right side."""
    im = np.array(Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")).astype(float)
    top, side = block_mask(side_h)
    region = np.where(top, 0, np.where(side > 0, side, -1))
    inside = region >= 0
    opaque = (im[..., 3] >= 128) & inside
    rgb = im[..., :3]
    hue, sat, val = classify_hsv(rgb)
    L = lum(rgb)
    out = np.full((32, 32), T, np.int16)
    done = ~opaque
    for sel, ramp, fracs in classes:
        m = sel(hue, sat, val, L, region) & ~done
        if m.sum():
            out[m] = rank_map(L[m], ramp, fracs)
        done |= m
    return fill_holes(out, inside, region)


def fill_holes(img, inside, region):
    out = img.copy()
    for _ in range(40):
        holes = inside & (out < 0)
        if not holes.any():
            break
        ys, xs = np.where(holes)
        for y, x in zip(ys, xs):
            vals = [out[ny, nx] for ny, nx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1))
                    if 0 <= ny < 32 and 0 <= nx < 32 and out[ny, nx] >= 0 and region[ny, nx] == region[y, x]]
            if vals:
                out[y, x] = max(set(vals), key=vals.count)
    out[~inside] = T
    return out


def is_green(h, s, v, L, r):
    return (h > 55) & (h < 175) & (s > 0.18)


def is_flower(h, s, v, L, r):
    pink = ((h > 290) | (h < 30)) & (s > 0.15) & (L > 120) & (r == 0)
    white = (s < 0.18) & (L > 185) & (r == 0)
    return pink | white


def top(h, s, v, L, r):
    return r == 0


def anyp(h, s, v, L, r):
    return np.ones_like(L, bool)


SOIL = (["1", "2", "3", "v"], [0.18, 0.37, 0.33, 0.12])
# calm, light teal (tried 3 ramps x 3 AI grasses: the busier ones showed the tile repeat as stripes)
GRASS = (["q", "r", "w"], [0.25, 0.60, 0.15])


def grass_ai(name):
    return remap(name, [(is_green, *GRASS), (anyp, *SOIL)])


# user 2026-11-24: "맵 타일에 반복되는 패턴이 너무많아서 눈이 아플수도" -> the AI grass top (dense dots,
# identical every 32 px) is replaced by a CALM top: one flat light teal + a few small tufts and soft
# shade marks kept >= 2 px inside the diamond (so tiles still join without seams). Variants b / c move
# them around; the game can mix the variants per cell (hash of gx, gy) so no 32 px lattice shows.
# The soil side and the grass lip hanging over it stay from the AI block.
TUFT = [(0, 0, "w"), (2, 0, "w"), (0, 1, "q"), (1, 1, "w"), (2, 1, "q")]     # little V of blades
SHADE = [(0, 0, "q"), (1, 0, "q")]
SPECK = [(0, 0, "w")]
GRASS_VARIANTS = {  # variant -> [(stamp, x, y), ...] in tile coords (top face rows 0..15)
    "a": [(TUFT, 8, 6), (TUFT, 20, 9), (SHADE, 14, 4), (SHADE, 24, 6), (SHADE, 11, 11), (SPECK, 17, 7)],
    "b": [(TUFT, 13, 3), (TUFT, 6, 8), (SHADE, 21, 7), (SHADE, 16, 11), (SPECK, 25, 8), (SPECK, 10, 5)],
    "c": [(TUFT, 18, 5), (SHADE, 7, 7), (SHADE, 13, 9), (SHADE, 23, 9), (SPECK, 15, 3), (SPECK, 20, 11)],
}


def inside_top(x, y, margin=2):
    half = 2 * (y + 1) if y < 8 else 2 * (16 - y)
    return 16 - half + margin <= x < 16 + half - margin and margin // 2 <= y < 16 - margin // 2


def grass(name, variant="a"):
    img = grass_ai(name)
    tmask, _ = block_mask(16)
    img[tmask] = K["r"]
    for stamp, x0, y0 in GRASS_VARIANTS[variant]:
        for dx, dy, k in stamp:
            if inside_top(x0 + dx, y0 + dy):
                put(img, x0 + dx, y0 + dy, k)
    return img


# wildflowers laid on the SAME grass so `.` and `,` cells join without a seam: (x, y, petal, centre)
FLOWERS = [(9, 6, "8", "9"), (15, 3, "7", "h"), (21, 8, "8", "9"), (12, 10, "7", "h"),
           (24, 5, "8", "9"), (6, 8, "7", "h"), (18, 12, "8", "9")]


def grass_flower(name):
    img = grass(name)
    for x, y, petal, mid in FLOWERS:   # tiny 4-petal flower + a dark leaf under it
        for dx, dy in ((0, -1), (-1, 0), (1, 0)):
            put(img, x + dx, y + dy, petal)
        put(img, x, y, mid)
        put(img, x, y + 1, "p")
    return img


def path(name):
    # low contrast (user: repeating pattern tires the eyes): gaps 4 instead of 3, few highlights
    return remap(name, [(top, ["4", "5", "6", "7"], [0.04, 0.24, 0.64, 0.08]), (anyp, *SOIL)])


def stone(name, side_h=16):
    return remap(name, [(is_green, ["p", "q", "r"], [0.3, 0.45, 0.25]),
                        (anyp, ["3", "4", "5", "6", "7"], [0.10, 0.20, 0.32, 0.32, 0.06])], side_h)  # softer joints


def bridge(name):
    return remap(name, [(anyp, ["1", "i", "j", "g", "h"], [0.12, 0.28, 0.30, 0.22, 0.08])])


# ------------------------------------------------------------------ water (drawn)
# ripple cell on the iso lattice: periods (32, 0) and (16, 8) in screen px -> cell 32 x 8
RIPPLES = [((2, 1), 4), ((19, 3), 3), ((10, 5), 5), ((27, 6), 3)]
SPARKS = [(6, 2), (23, 6), (14, 0)]


def lattice(x, y):
    k = y // 8
    return (x - 16 * k) % 32, y - 8 * k


def water(frame=0):
    tmask, side = block_mask(16)
    out = np.full((32, 32), T, np.int16)
    sh = 2 * frame  # frame 2: ripples drift 2 px right, sparkles move
    for y in range(32):
        for x in range(32):
            if tmask[y, x]:
                cx, cy = lattice(x - sh, y)
                k = "A"
                for (rx, ry), ln in RIPPLES:
                    if cy == ry and 0 <= (cx - rx) % 32 < ln:
                        k = "B"
                    if cy == (ry + 1) % 8 and 1 <= (cx - rx) % 32 < ln - 1:
                        k = "c" if k == "A" else k   # soft trough under each crest
                sx, sy = lattice(x + 3 * frame, y)
                if (sx, sy) in SPARKS[frame:frame + 2]:
                    k = "C"
                out[y, x] = K[k]
            elif side[y, x]:
                edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
                d = y - edge
                left = side[y, x] == 1
                k = ("B" if d == 1 else "A" if d <= 3 else "c") if left else ("A" if d == 1 else "c" if d <= 3 else "b")
                if d == 16:
                    k = "b" if left else "a"
                out[y, x] = K[k]
    return out


def half(img16):
    """stone_half: same top, side cut to 8 px, last side row darkened (shadow line)."""
    tmask, side8 = block_mask(8)
    _, side16 = block_mask(16)
    out = img16.copy()
    out[(side16 > 0) & (side8 == 0)] = T
    dark = {K["7"]: K["5"], K["6"]: K["4"], K["5"]: K["3"], K["4"]: K["3"], K["3"]: K["1"]}
    for x in range(32):
        edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
        y = edge + 8
        out[y, x] = dark.get(int(out[y, x]), out[y, x])
    return out


PICK = {  # output name -> (maker, source png)
    "iso_grass": (grass, "grass_a"),
    "iso_grass_b": (lambda n: grass(n, "b"), "grass_a"),
    "iso_grass_c": (lambda n: grass(n, "c"), "grass_a"),
    "iso_grass_flower": (grass_flower, "grass_a"),
    "iso_path": (path, "path_a"),
    "iso_path_b": (path, "path_c"),   # path_b (seed 11) laid its stones in a regular grid -> not used
    "iso_stone": (stone, "stone_a"),
    "iso_bridge": (bridge, "bridge_a"),
}


def tiles():
    t = {n: f(src) for n, (f, src) in PICK.items()}
    t["iso_stone_half"] = half(t["iso_stone"])
    t["iso_water"] = water(0)
    t["iso_water_2"] = water(1)
    return t


def main(build=True):
    for n, img in tiles().items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, 32, ["tile"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    print("tiles:", list(tiles()))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
