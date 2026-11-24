"""Render the isometric field prototype map (IsoField.cs Rows) with a sprite set, the same way the
game places them: block tiles centred 8 px under the diamond centre, raised cells stacked every 16 px
(an 8 px top layer uses iso_stone_half), water 3 px lower, standing things with their bottom centre
3 px under the cell centre, sorting flat < raised/objects by (gx+gy).
`placeholder()` ports IsoArt (the code-drawn temp art) so old and new can sit side by side.
python ArtSource/tools/iso_preview.py  -> ArtSource/previews/field/iso_compare.png"""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import numpy as np
from PIL import Image, ImageDraw
from px import ROOT, RGB, K, to_rgba

ROWS = [
    "TTTTTTTTTTTTTTTTTTT ",
    "T..,....~~...P....R ",
    "T.S.....~~........, ",
    "T...==..~~..,..P... ",
    "T...=====BB=====... ",
    "T,..==..~~.....=... ",
    "T...==..~~..C..=.,. ",
    "T.P.==.~~~.....=... ",
    "T...==.~~...G..=... ",
    "T...==.~~......=... ",
    "T...==.~~...#####.. ",
    "T,..==.~~../#%2##.. ",
    "T...==.~~...##22#C. ",
    "T...==.~~...#####.. ",
    "T..G==..~~......... ",
    "                    ",
]
HEIGHT = {".": 0, ",": 0, "=": 0, "B": 0, "S": 0, "G": 0, "/": 1, "#": 2, "%": 3, "2": 4}


def col(k):
    return tuple(RGB[K[k]]) + (255,)


# ------------------------------------------------------------------ placeholder port (IsoArt)
def _i32(v):
    v &= 0xFFFFFFFF
    return v - (1 << 32) if v & 0x80000000 else v


def _hash(x, y, seed):
    h = _i32(x * 374761393 + y * 668265263 + seed * 1274126177)
    h = _i32((h ^ (h >> 13)) * 1274126177)
    return (h ^ (h >> 16)) & 0x7FFFFFFF


class Pix:
    def __init__(s, w, h):
        s.w, s.h = w, h
        s.a = np.zeros((h, w, 4), np.uint8)

    def set(s, x, y, c):
        if 0 <= x < s.w and 0 <= y < s.h:
            s.a[y, x] = c

    def rect(s, x, y, w, h, c):
        for j in range(h):
            for i in range(w):
                s.set(x + i, y + j, c)

    def disc(s, cx, cy, r, c):
        for y in range(int(cy - r - 1), int(cy + r + 1) + 1):
            for x in range(int(cx - r - 1), int(cx + r + 1) + 1):
                if (x + .5 - cx) ** 2 + (y + .5 - cy) ** 2 <= r * r:
                    s.set(x, y, c)

    def outline(s, c):
        f = s.a[..., 3] > 0
        add = []
        for y in range(s.h):
            for x in range(s.w):
                if not f[y, x] and any(0 <= x + dx < s.w and 0 <= y + dy < s.h and f[y + dy, x + dx]
                                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    add.append((x, y))
        for x, y in add:
            s.set(x, y, c)

    def img(s):
        return Image.fromarray(s.a, "RGBA")


def ph_block(top, sa, sb, lipL, sideL, lipR, sideR, seed, brick=False, planks=False, sideH=16):
    p = Pix(32, 32)
    for x in range(32):
        edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
        for k in range(1, sideH + 1):
            left = x < 16
            c = (lipL if left else lipR) if k <= 3 else (sideL if left else sideR)
            if brick and k in (8, 16):
                c = sideR if left else "2"
            if k == sideH and not brick:
                c = sideR if left else "2"
            p.set(x, edge + k, col(c))
    for y in range(16):
        half = 2 * (y + 1) if y < 8 else 2 * (16 - y)
        for x in range(16 - half, 16 + half):
            h = _hash(x, y, seed) % 23
            c = sa if h == 0 else sb if h in (1, 2) else top
            if planks and (x + 2 * y) % 8 == 0:
                c = sb
            p.set(x, y, col(c))
    return p.img()


def ph_tree(dark, mid, light, hi):
    p = Pix(34, 50)
    p.rect(15, 34, 4, 14, col("i")); p.rect(17, 34, 2, 14, col("v"))
    p.disc(17, 21, 13, col(dark)); p.disc(11, 25, 8, col(dark)); p.disc(23, 25, 8, col(dark))
    p.disc(16, 18, 10.5, col(mid)); p.disc(10, 23, 5.5, col(mid)); p.disc(23, 23, 5, col(mid))
    p.disc(14, 14, 6.5, col(light)); p.disc(12, 12, 3, col(hi))
    p.outline(col("1"))
    return p.img()


def ph_pillar():
    p = Pix(16, 34)
    p.rect(4, 6, 8, 26, col("6")); p.rect(4, 6, 2, 26, col("f")); p.rect(10, 6, 2, 26, col("4"))
    p.rect(2, 3, 12, 4, col("6")); p.rect(2, 3, 12, 1, col("f")); p.rect(11, 1, 3, 2, col("5"))
    p.rect(2, 29, 12, 3, col("5")); p.rect(3, 27, 3, 2, col("y")); p.rect(8, 30, 4, 1, col("z"))
    p.rect(6, 14, 1, 5, col("4"))
    p.outline(col("1"))
    return p.img()


def ph_chest():
    p = Pix(18, 16)
    p.rect(2, 6, 14, 8, col("g")); p.rect(2, 2, 14, 5, col("h")); p.rect(2, 2, 14, 1, col("n"))
    p.rect(2, 7, 14, 1, col("i")); p.rect(12, 6, 4, 8, col("j")); p.rect(8, 6, 2, 3, col("n"))
    p.outline(col("1"))
    return p.img()


def placeholder():
    return {
        "iso_grass": ph_block("r", "w", "q", "q", "v", "p", "3", 1),
        "iso_grass_flower": ph_block("r", "8", "w", "q", "v", "p", "3", 2),
        "iso_path": ph_block("5", "6", "4", "4", "3", "3", "2", 3),
        "iso_stone": ph_block("6", "f", "5", "5", "4", "4", "3", 4, brick=True),
        "iso_stone_half": ph_block("6", "f", "5", "5", "4", "4", "3", 4, brick=True, sideH=8),
        "iso_bridge": ph_block("g", "h", "i", "i", "v", "v", "3", 5, planks=True),
        "iso_water": ph_block("A", "B", "c", "c", "b", "b", "a", 6),
        "iso_tree": ph_tree("p", "q", "r", "w"),
        "iso_tree_red": ph_tree("k", "l", "m", "n"),
        "iso_pillar": ph_pillar(),
        "iso_chest": ph_chest(),
    }


def shadow():
    a = np.zeros((7, 16, 4), np.uint8)
    for y in range(7):
        for x in range(16):
            if ((x + .5 - 8) / 8) ** 2 + ((y + .5 - 3.5) / 3.5) ** 2 <= 1:
                a[y, x] = (14, 12, 22, 90)
    return Image.fromarray(a, "RGBA")


# ------------------------------------------------------------------ render
def variant_index(gx, gy, n):
    """the per-cell variant pick suggested to the game code: stable hash of the cell, no visible lattice."""
    if n <= 1:
        return 0
    h = (gx * 73856093) ^ (gy * 19349663)
    return (h >> 3) % n


def render(art, hero=None, foe=None, crop=None):
    """art: name -> RGBA PIL image. hero/foe: RGBA PIL (bottom centre = feet)."""
    H_, W_ = len(ROWS), len(ROWS[0])
    draws = []  # (order, seq, img, x, y)

    def screen(gx, gy):
        return (gx - gy) * 16, (gx + gy) * 8

    seq = 0
    for gy in range(H_):
        for gx in range(W_):
            c = ROWS[gy][gx]
            if c == " ":
                continue
            hh = HEIGHT.get(c, 0)
            raised = hh > 0
            top = ("iso_water" if c == "~" else "iso_bridge" if c == "B" else "iso_path" if c == "=" else
                   "iso_stone" if raised else "iso_grass_flower" if c == "," else "iso_grass")
            vs = [v for v in (top, top + "_b", top + "_c") if v in art]   # variants mixed per cell
            top = vs[variant_index(gx, gy, len(vs))]
            sx, sy = screen(gx, gy)
            lift = hh * 8 - (3 if c == "~" else 0)
            order = (gx + gy) * 10 + 5 if raised else -5000 + (gx + gy) * 2
            l = lift
            while True:
                name = "iso_stone_half" if raised and l == 8 else top
                draws.append((order if l == lift else order - 1, seq, art[name], sx - 16, sy - l - 8)); seq += 1
                if not raised or l - 16 <= 0:
                    break
                l -= 16
            obj = {"T": "iso_tree", "R": "iso_tree_red", "P": "iso_pillar", "C": "iso_chest"}.get(c)
            fx, fy = sx, sy + 3
            if obj:
                im = art[obj]
                draws.append(((gx + gy) * 10 + 6, seq, im, fx - im.width // 2, fy - im.height)); seq += 1
            if c == "S" and hero is not None:
                draws.append(((gx + gy) * 10 + 5, seq, shadow(), sx - 8, sy - 3)); seq += 1
                draws.append(((gx + gy) * 10 + 6, seq, hero, sx - hero.width // 2, sy + 1 - hero.height)); seq += 1
            if c == "G" and foe is not None:
                draws.append(((gx + gy) * 10 + 5, seq, shadow(), sx - 8, sy - 3)); seq += 1
                draws.append(((gx + gy) * 10 + 6, seq, foe, sx - foe.width // 2, sy + 1 - foe.height)); seq += 1
    xs = [d[3] for d in draws] + [d[3] + d[2].width for d in draws]
    ys = [d[4] for d in draws] + [d[4] + d[2].height for d in draws]
    ox, oy = -min(xs) + 4, -min(ys) + 4
    can = Image.new("RGBA", (max(xs) - min(xs) + 8, max(ys) - min(ys) + 8), (35, 44, 78, 255))
    for _, _, im, x, y in sorted(draws, key=lambda d: (d[0], d[1])):
        can.alpha_composite(im, (x + ox, y + oy))
    return can


def load_aseprite_png(path):
    return Image.open(path).convert("RGBA")


def compare(new_art, hero=None, foe=None, out=None, s=3, old_hero=None, old_foe=None):
    old = render(placeholder(), old_hero, old_foe)
    new = render({**placeholder(), **new_art}, hero, foe)
    w, h = old.width + new.width + 24, max(old.height, new.height) + 30
    can = Image.new("RGBA", (w, h), (20, 18, 34, 255))
    can.alpha_composite(old, (8, 26)); can.alpha_composite(new, (old.width + 16, 26))
    can = can.resize((w * s, h * s), Image.NEAREST)
    d = ImageDraw.Draw(can)
    d.text((8 * s, 6 * s), "placeholder (code-drawn)", fill=(230, 230, 240))
    d.text(((old.width + 16) * s, 6 * s), "new art (Assets/Art/Field)", fill=(230, 230, 240))
    out = out or os.path.join(ROOT, "ArtSource", "previews", "field", "iso_compare.png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    can.save(out)
    return out
