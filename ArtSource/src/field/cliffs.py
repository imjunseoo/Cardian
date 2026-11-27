"""Village edge cliffs + the waterfall (main 2026-11-25: "모른힐 뒤쪽 절벽은 절벽 타일 한 장을 쌓아 줄무늬 벽처럼
보여요" — the stacked iso_cliff repeats its 4 px rock seams and its dark bottom row every block).
Drawn here (no PixelLab), 32x32 iso blocks like every ground tile (top diamond 16 + side 16), layer `tile`:
  iso_cliff_top            grass top + a grass lip hanging over + roots + earth face  -> the TOP block of a cliff
  iso_cliff_face _b _c     earth face only (the hidden top = grass)                    -> every block UNDER the top
The earth face is one pattern, periodic every 16 px down and every 16 px along a face, so blocks stacked under
each other and cells side by side continue it without a seam (strata wobble, no dark rows at block edges);
_b / _c only move the stones / cracks so a long wall does not repeat one picture.
  iso_waterfall  (+_b)     the stream pouring over the map's front edge: 32x56, layer `water`, tag `fall` 4x100.
    Canvas top-left = the water tile's top-left (same place, water is drawn 3 px low): the top 32 rows overlay
    that tile, the sheet runs down its +gy side face (left face; _b = the +gx / right face) and 24 px further,
    ending in spray. Draw it just above the water tile.
  iso_edge_back_l / _r (+ _stone_l / _r)  back-edge overlays for raised tops: 32x20, layer `edge`, see edge_back().
Run: python ArtSource/src/field/cliffs.py [--no-build]"""
import sys, os, math
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
import iso_tiles
from iso_tiles import block_mask
from village import _h
from home import shade

PERIOD = 16


def wob(x, side):
    """strata wobble, periodic over one face (16 columns) so neighbouring cells join"""
    t = (x % 16) / 16.0
    return int(round(1.2 * math.sin(2 * math.pi * t + (0.6 if side == 1 else 2.1))))


# stones / cracks per variant: (face, column, depth, kind)   face 1 = left (+gy), 2 = right (+gx)
STONES = {
    "a": [(1, 4, 6, "stone"), (1, 11, 13, "pebble"), (2, 21, 4, "pebble"), (2, 26, 11, "stone"), (1, 8, 2, "crack")],
    "b": [(1, 9, 9, "stone"), (1, 2, 14, "pebble"), (2, 18, 8, "stone"), (2, 28, 2, "pebble"), (2, 23, 13, "crack")],
    "c": [(1, 6, 12, "pebble"), (1, 12, 4, "pebble"), (2, 24, 6, "stone"), (1, 3, 3, "crack"), (2, 19, 12, "pebble")],
}


def earth(x, d, side):
    """lit colour of the earth face at column x, depth d (1..16 under the block's top edge)"""
    dd = (d - 1 + wob(x, side)) % PERIOD                # 0..15, periodic
    band = 0 if dd < 5 else 1 if dd < 11 else 2         # 5 + 6 + 5 = 16
    k = ("3", "v", "3")[band]
    edge_row = dd in (4, 10, 15)
    if edge_row and _h(x // 3, dd, 7) % 3 != 0:         # a dashed darker seam, not a ruled line
        k = "2"
    r = _h(x, d, 11) % 29
    if r == 0:
        k = "4"                                          # a light grain of sand
    elif r == 1:
        k = "2"
    return k


def face(variant, top):
    tmask, side = block_mask(16)
    if top:
        img = iso_tiles.grass("grass_a", {"a": "a", "b": "b", "c": "c"}[variant])
    else:
        img = iso_tiles.grass("grass_a", "a")
    for y in range(32):
        for x in range(32):
            if not side[y, x]:
                continue
            s = side[y, x]
            edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
            d = y - edge
            k = earth(x, d, s)
            if top:
                lip = 2 + (1 if _h(x, 1, 5) % 3 == 0 else 0) + (1 if _h(x, 2, 5) % 5 == 0 else 0)
                if d <= lip:                              # grass hanging over the edge, ragged
                    k = "q" if d < lip else "p"
                elif d <= 7 and _h(x, 3, 13 + ord(variant)) % 13 == 0:   # a few roots hanging out
                    k = "i"
            img[y, x] = K[k if s == 1 else shade(k)]
    # stones / cracks
    for s, x0, d0, kind in STONES[variant]:
        if top and d0 <= 4:
            continue
        pts = []
        if kind == "stone":
            pts = [(0, 0, "5"), (1, 0, "4"), (2, 0, "4"), (0, 1, "4"), (1, 1, "4"), (2, 1, "3"), (1, 2, "2"),
                   (2, 2, "2"), (0, 2, "3")]
        elif kind == "pebble":
            pts = [(0, 0, "5"), (1, 0, "4"), (0, 1, "4"), (1, 1, "2")]
        elif kind == "crack":
            pts = [(0, 0, "1"), (0, 1, "2"), (1, 2, "1"), (1, 3, "2")]
        for dx, dy, k in pts:
            x = x0 + dx
            if not (0 <= x < 32) or (s == 1) != (x < 16):
                continue
            edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
            d = d0 + dy + (x - x0) // 2 * (1 if s == 1 else -1)   # follow the face's slope
            if 1 <= d <= 16:
                img[edge + d, x] = K[k if s == 1 else shade(k)]
    return img


def cliff_tiles():
    out = {"iso_cliff_top": face("a", True), "iso_cliff_top_b": face("b", True)}
    out["iso_cliff_face"] = face("a", False)
    out["iso_cliff_face_b"] = face("b", False)
    out["iso_cliff_face_c"] = face("c", False)
    return out


# ------------------------------------------------------------------ waterfall
EXTRA = 24
WF_H = 32 + EXTRA


def waterfall(frame, side=1):
    """side 1: falls down the left (+gy) face; 2: the right (+gx) face"""
    tmask, sides = block_mask(16)
    img = blank(32, WF_H)
    cols = range(0, 16) if side == 1 else range(16, 32)
    for x in cols:
        edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
        t = x if side == 1 else 31 - x                    # 0 = the outer corner, 15 = the front corner
        off = _h(t, 0, 21) % 16                           # each column's own rhythm
        for d in range(0, 16 + EXTRA + 1):
            y = edge + d
            if y >= WF_H:
                break
            fall = d + EXTRA // 3 - 0                      # depth below the lip
            ph = (d - frame * 4 + off) % 16
            if d <= 1:
                k = "C" if (t + frame) % 3 else "W"        # foam curling over the edge
            elif ph < 2:
                k = "B"                                    # bright streak heads
            elif ph < 5:
                k = "A"
            elif ph < 12:
                k = "A" if (t + d // 4) % 3 else "b"
            else:
                k = "c"
            if t in (0, 15) and d > 1:
                k = "c" if k != "B" else "A"               # the sheet's edges a little darker
            if d > 16 + EXTRA - 12:                        # spray at the bottom: lighter, thinning out
                fade = (d - (16 + EXTRA - 12)) / 12.0
                hv = _h(t, d + frame * 3, 31) % 100 / 100.0
                if hv < fade * 0.9:
                    continue
                k = "f" if hv < 0.55 else ("C" if hv < 0.8 else "7")
            img[y, x] = K[k if side == 1 else shade(k)] if k not in "WfC7" else K[k]
    # foam on the water top near the edge (the last row of the diamond above the lip)
    for x in cols:
        edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
        y = edge - 1
        if tmask[y, x] and (x + frame) % 2 == 0:
            img[y, x] = K["C"]
    return img


# ------------------------------------------------------------------ back-edge overlays
# UI session 2026-11-25 (UI_SPEC 14-3): on a raised top, the back edges (the sides with no visible face) get a
# drawn rim instead of the code's line. Canvas 32x20 = the tile's 32 columns, 4 rows more on top:
# canvas row r = tile row r - 4, i.e. put its top-left 4 px ABOVE the high cell's top tile's top-left (same x).
# _l = the back-left edge (top corner -> left corner, the gx-1 side), _r = back-right (top -> right, gy-1).
EDGE_UP = 4
EDGE_H = 16 + EDGE_UP
# blades poking over the edge: (column along the _l edge, height) — 3 per edge, uneven
BLADES = {"grass": [(3, 2), (8, 3), (12, 2)], "stone": []}


def edge_row(x):
    """topmost top-diamond row of tile column x (0..31)"""
    return (15 - x) // 2 if x < 16 else (x - 16) // 2


def edge_back(side, mat="grass"):
    """mat grass: light rim w on the edge row, blades q / p over the edge, the low side's 1 px line p
    (= a 0 at a = 0.5 over the grass). mat stone (iso_stone tops): rim 7, line 2, no blades."""
    rim, line_k, blade, tip = {"grass": ("w", "p", "q", "p"), "stone": ("7", "2", None, None)}[mat]
    img = blank(32, EDGE_H)
    cols = range(0, 16) if side == "l" else range(16, 32)
    for x in cols:
        e = edge_row(x) + EDGE_UP
        img[e, x] = K[rim]
        img[e - 1, x] = K[line_k]
    for t, hgt in BLADES[mat]:
        x = t if side == "l" else 31 - t
        e = edge_row(x) + EDGE_UP
        for k in range(1, hgt + 1):
            img[e - k, x] = K[tip if k == hgt else blade]
        nx = x + (1 if side == "l" else -1)              # a second blade leaning beside it
        if 0 <= nx < 32:
            ne = edge_row(nx) + EDGE_UP
            img[ne - 1, nx] = K[blade]
    return img


def edge_tiles():
    return {"iso_edge_back_l": edge_back("l"), "iso_edge_back_r": edge_back("r"),
            "iso_edge_back_stone_l": edge_back("l", "stone"), "iso_edge_back_stone_r": edge_back("r", "stone")}


def preview_edges(art, out, s=4):
    """a raised grass plateau (c, 1 block) and a stone platform (#) on low grass, back-edge overlays where the
    back neighbour is lower"""
    plan = ["........",
            ".cccc...",
            ".cccc.##",
            ".ccc..##",
            "........"]
    H = {"c": 2, "#": 2, ".": 0}
    hh = lambda x, y: H[plan[y][x]] if 0 <= y < len(plan) and 0 <= x < len(plan[0]) else 0
    draws = []
    for gy, row in enumerate(plan):
        for gx, ch in enumerate(row):
            cx, cy = (gx - gy) * 16, (gx + gy) * 8
            h = H[ch]
            if h == 0:
                draws.append((gx + gy, 0, art["iso_grass"], cx - 16, cy - 8))
                continue
            name = "iso_cliff_top" if ch == "c" else "iso_stone"
            draws.append((gx + gy, 1, art[name], cx - 16, cy - 8 - h * 8))
            suf = "" if ch == "c" else "_stone"
            if hh(gx - 1, gy) < h:
                draws.append((gx + gy, 2, art["iso_edge_back" + suf + "_l"], cx - 16, cy - 8 - h * 8 - EDGE_UP))
            if hh(gx, gy - 1) < h:
                draws.append((gx + gy, 2, art["iso_edge_back" + suf + "_r"], cx - 16, cy - 8 - h * 8 - EDGE_UP))
    xs = [d[3] for d in draws] + [d[3] + d[2].shape[1] for d in draws]
    ys = [d[4] for d in draws] + [d[4] + d[2].shape[0] for d in draws]
    ox, oy = -min(xs) + 6, -min(ys) + 6
    can = Image.new("RGBA", (max(xs) - min(xs) + 12, max(ys) - min(ys) + 12), (14, 12, 22, 255))
    for depth, o, im, x, y in sorted(draws, key=lambda d: (d[0], d[1])):
        can.alpha_composite(to_rgba(im), (x + ox, y + oy))
    can.resize((can.width * s, can.height * s), Image.NEAREST).save(out)
    return out


def preview(art, out, s=3):
    """mock edge: a terrace (k = 2 blocks, c = 1 block) behind grass, a stream falling off the front"""
    plan = ["kkkkkk~~kk",
            "cccccc~~cc",
            "......~~..",
            "......~~..",
            ".......~~.",
            ".......~~."]
    H = {"k": 4, "c": 2, ".": 0, "~": 0}
    draws = []
    for gy, row in enumerate(plan):
        for gx, ch in enumerate(row):
            cx, cy = (gx - gy) * 16, (gx + gy) * 8
            h = H[ch]
            if ch == "~":
                im = art["iso_water"]
                draws.append((gx + gy, 0, im, cx - 16, cy - 8 + 3))
                if gy == len(plan) - 1:
                    draws.append((gx + gy, 1, art["iso_waterfall"][0], cx - 16, cy - 8 + 3))
                continue
            if h == 0:
                draws.append((gx + gy, 0, art["iso_grass"], cx - 16, cy - 8))
                continue
            lift = h * 8
            l = lift
            first = True
            vh = _h(gx, gy, 2)
            while True:
                name = ("iso_cliff_top", "iso_cliff_top_b")[vh % 2] if first else \
                    ("iso_cliff_face", "iso_cliff_face_b", "iso_cliff_face_c")[vh % 3]
                draws.append((gx + gy, 1 if first else 0.5, art[name], cx - 16, cy - 8 - l))
                first = False
                if l - 16 <= 0:
                    break
                l -= 16
    xs = [d[3] for d in draws] + [d[3] + d[2].shape[1] for d in draws]
    ys = [d[4] for d in draws] + [d[4] + d[2].shape[0] for d in draws]
    ox, oy = -min(xs) + 6, -min(ys) + 6
    can = Image.new("RGBA", (max(xs) - min(xs) + 12, max(ys) - min(ys) + 12), (14, 12, 22, 255))
    for depth, o, im, x, y in sorted(draws, key=lambda d: (d[0], d[1])):
        can.alpha_composite(to_rgba(im), (x + ox, y + oy))
    can.resize((can.width * s, can.height * s), Image.NEAREST).save(out)
    return out


def main(build=True):
    tiles = cliff_tiles()
    for n, img in tiles.items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, 32, ["tile"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    wf = {"iso_waterfall": [waterfall(f, 1) for f in range(4)], "iso_waterfall_b": [waterfall(f, 2) for f in range(4)]}
    for n, frames in wf.items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, WF_H, ["water"], preview_bg=(14, 12, 22))
        a.tag("fall", frames, 100)
        export(a, "field", build=build)
    edges = edge_tiles()
    for n, img in edges.items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, EDGE_H, ["edge"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    art = dict(iso_tiles.tiles())
    art.update(tiles)
    art.update(wf)
    art.update(edges)
    print(preview(art, os.path.join(PREVIEWS, "field", "cliff_edge_mock.png")))
    print(preview_edges(art, os.path.join(PREVIEWS, "field", "edge_back_mock.png")))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
