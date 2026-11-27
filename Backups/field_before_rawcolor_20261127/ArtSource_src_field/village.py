"""Morunhill (chapter 1 village) isometric set — main 2026-11-24 (user: "1장 작업에 들어가자"), plan Docs/CH1_PLAN.md.
Same rules as the iso test set (iso_tiles.py / iso_props.py): block tiles 32x32 (top diamond 16 + side 16),
standing things = bottom centre is the foot, Cardian palette, folder Assets/Art/Field/.

Tiles (drawn here, calm like the grass): iso_dirt / iso_dirt_b (packed earth road), iso_plaza / iso_plaza_b
(village paving: square slabs laid on the iso grid, 2x2 per cell, joints line up across cells).
Buildings / props: PixelLab create_image_pixflux (1 generation each, isometric, Cardian palette forced via
a swatch image) -> ArtSource/pixellab/village/<name>.png. They came standing on a little ground plate
(grass / paving); the plate is cut away below the wall base lines (cut()), then trimmed.
Buildings are exported with the FRONT (lowest) CORNER of their footprint at the bottom centre of the canvas.
Run: python ArtSource/src/field/village.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
import numpy as np
from PIL import Image
from px import *
from pl_import import to_index
from heroine import clean_blobs
from iso_tiles import block_mask, grass_ai, SOIL

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "village")


# ------------------------------------------------------------------ tiles
def _h(x, y, s=0):
    v = (x * 73856093) ^ (y * 19349663) ^ (s * 83492791)
    return ((v >> 5) ^ (v >> 13)) & 0xFFFF


def tile_base():
    """the grass block (AI soil side + lip) with the top cleared -> shared side for the new ground tiles"""
    img = grass_ai("grass_a")
    tmask, _ = block_mask(16)
    return img, tmask


def iso_uv(x, y):
    """tile-local screen px -> grid coords inside the cell (0..1, 0..1) measured from the top corner"""
    fx, fy = (x + 0.5 - 16) / 16.0, (y + 0.5) / 8.0
    return (fy + fx) / 2.0, (fy - fx) / 2.0


# packed earth: one warm mid tone, a few darker ruts / pebbles, very low contrast (like the calm grass)
DIRT_MARKS = {
    "a": [("i", 9, 6), ("i", 10, 6), ("h", 20, 8), ("j", 14, 10), ("j", 15, 10), ("i", 23, 6), ("h", 12, 4),
          ("j", 18, 4), ("i", 7, 8)],
    "b": [("i", 13, 3), ("j", 21, 6), ("j", 22, 6), ("h", 9, 8), ("i", 17, 9), ("i", 18, 9), ("j", 11, 11),
          ("h", 24, 9), ("i", 26, 7)],
}


def dirt(variant="a"):
    img, tmask = tile_base()
    img[tmask] = K["g"]
    # side: the top soil row under the lip reads as earth, not grass -> recolour the green lip
    for y in range(32):
        for x in range(32):
            if not tmask[y, x] and img[y, x] >= 0 and KEYS[img[y, x]] in "pqrwyz":
                img[y, x] = K["j"] if KEYS[img[y, x]] in "rwz" else K["i"]
    for k, x, y in DIRT_MARKS[variant]:
        if tmask[y, x]:
            put(img, x, y, k)
    return img


def plaza(variant="a"):
    """light paving slabs, 2x2 per cell along the iso axes; a 1 px joint on the upper-left edge of each slab
    (so neighbouring cells continue the joint grid), slab tones vary a little per slab."""
    img, tmask = tile_base()
    side_stone = {"1": "3", "2": "3", "3": "4", "v": "4"}
    for y in range(32):
        for x in range(32):
            if tmask[y, x]:
                u, v = iso_uv(x, y)
                su, sv = u * 2, v * 2
                iu, iv = int(np.floor(su)), int(np.floor(sv))
                if variant == "b":       # running bond: every other slab row shifted half a slab
                    su += 0.5 * (iv % 2); iu = int(np.floor(su))
                du, dv = su - iu, sv - iv
                joint = du < 0.09 or dv < 0.09
                tone = _h(iu + 7, iv + 3, 5 if variant == "b" else 1) % 7
                k = "5" if joint else ("7" if tone == 0 else "e" if tone == 1 else "6")
                if not joint and (du > 0.86 or dv > 0.86):
                    k = "6" if k == "7" else k   # soft lower edge, no extra line
                img[y, x] = K[k]
            elif img[y, x] >= 0:
                kk = KEYS[img[y, x]]
                if kk in "pqrwyz":       # grass lip -> paving lip
                    img[y, x] = K["5"]
                elif kk in side_stone:   # soil side -> stone foundation
                    img[y, x] = K[side_stone[kk]]
    return img


# ------------------------------------------------------------------ AI props with a ground plate
def load(name):
    return to_index(Image.open(os.path.join(SRC, name + ".png")))


def cut(img, base, outside_y, boxes=(), keep_boxes=()):
    """base: polyline [(x, y), ...] along the bottom of the walls / posts; pixels BELOW it go.
    Columns left / right of the polyline keep only rows above outside_y (roof eaves).
    boxes: (x0, y0, x1, y1) areas cleared (things standing on the plate that are not part of the prop).
    keep_boxes: areas kept whatever the rules say."""
    out = img.copy()
    h, w = out.shape
    xs = [p[0] for p in base]
    keep = np.zeros_like(out, bool)
    for kb in keep_boxes:   # (x0, y0, x1, y1) or (x0, y0, x1, y1, plate colours that still go)
        x0, y0, x1, y1 = kb[:4]
        sub = out[y0:y1, x0:x1]
        ok = (sub >= 0) & ~np.isin(sub, [K[k] for k in kb[4]]) if len(kb) > 4 else np.ones_like(sub, bool)
        keep[y0:y1, x0:x1] |= ok
    for x in range(w):
        if x < xs[0] or x > xs[-1]:
            lim = outside_y
        else:
            for (ax, ay), (bx, by) in zip(base, base[1:]):
                if ax <= x <= bx:
                    lim = ay + (by - ay) * (x - ax) / max(1, bx - ax)
                    break
        for y in range(h):
            if y > lim + 0.01 and not keep[y, x]:
                out[y, x] = T
    for b in boxes:   # (x0, y0, x1, y1) clears all, (x0, y0, x1, y1, keys) clears only those colours
        x0, y0, x1, y1 = b[:4]
        sub = out[y0:y1, x0:x1]
        m = ~keep[y0:y1, x0:x1]
        if len(b) > 4:
            m &= np.isin(sub, [K[k] for k in b[4]])
        sub[m] = T
    return clean_blobs(out, gap=1)


PLATE = "yzopqrwx"   # grass plate colours (greens, dark teal outline)


def strip(img, y0, keys, last=None):
    """props on a small grass plate: from row y0 down, drop the plate colours; rows after `last` all go"""
    out = img.copy()
    sub = out[y0:]
    sub[np.isin(sub, [K[k] for k in keys])] = T
    if last is not None:
        out[last + 1:] = T
    return clean_blobs(out, gap=1)


def trim(img, pad=0):
    ys, xs = np.where(img >= 0)
    return img[ys.min():ys.max() + 1, xs.min() - pad:xs.max() + 1 + pad].copy()


def anchor_bottom(img, fx, fy=None):
    """trim and pad so that column fx is the bottom centre; fy = the row that becomes the bottom row
    (buildings: the footprint's front corner, padded with empty rows if the art ends higher)"""
    ys, xs = np.where(img >= 0)
    y0, y1 = ys.min(), (ys.max() + 1 if fy is None else fy + 1)
    assert ys.max() < y1, ("art below the anchor row", ys.max(), fy)
    half = max(fx - xs.min(), xs.max() + 1 - fx)
    out = np.full((y1 - y0, 2 * half), T, np.int16)
    sx0 = fx - half
    for y in range(y0, ys.max() + 1):
        for x in range(xs.min(), xs.max() + 1):
            if img[y, x] >= 0:
                out[y - y0, x - sx0] = img[y, x]
    return out


# name -> (source, base polyline, outside_y, boxes, keep_boxes, front corner (x, row), footprint W (gx) x D (gy))
# guild: door + crest on the right wall (faces +gx), windows on the left wall (faces +gy).
# gate: 3 x 1 along gx; the MIDDLE cell is the way through, the posts stand on the side cells.
BUILD = {
    "iso_guild": ("guild_9121", [(26, 96), (74, 120), (110, 102)], 62, [(10, 74, 27, 112)], [], (74, 120), (3, 2)),
    "iso_house_a": ("house_a_9201", [(14, 64), (44, 79), (78, 62)], 46, [], [], (44, 79), (2, 2)),
    "iso_house_b": ("house_b_9301", [(17, 60), (46, 75), (78, 59)], 40, [], [], (46, 75), (2, 2)),
    # second batch (user 2026-11-25: "맵 ... 훨씬 더 크게, 배치되는 오브젝트도 많이")
    "iso_mill": ("mill_9131", [(34, 75), (68, 92), (102, 75)], 50, [(66, 60, 110, 96, "yz")],
                 [(26, 54, 68, 93, "opqrwyzx")], (68, 92), (2, 2)),      # water wheel kept down to the ground line (its foot is in the stream)
    "iso_inn": ("inn_9141", [(24, 86), (64, 107), (104, 86)], 68, [],
                [(17, 84, 46, 99, "ghvu"), (69, 82, 83, 104, "gvu")], (64, 107), (2, 2)),   # bench + lantern kept
    "iso_house_c": ("house_c_9251", [(0, 999), (95, 999)], 999, [], [], (46, 83), (2, 2)),   # no plate
    "iso_house_d": ("house_d_9261", [(0, 999), (95, 999)], 999, [], [], (49, 85), (2, 2)),   # no plate
    "iso_gate": ("gate_9401", [(12, 43), (20, 46), (47, 62), (56, 58)], 40, [(20, 38, 38, 60, "hnyzqrw"), (34, 40, 42, 52, "hn"), (33, 40, 37, 49), (33, 49, 37, 57, "giy"), (38, 55, 39, 57, "y"), (26, 49, 27, 50), (22, 47, 24, 48)], [], (48, 67), (3, 1)),
}

# 1-cell props: name -> (source, first plate row, plate colours, last row kept, foot x)
PROPS = {
    "iso_questboard": ("questboard_9501", 31, PLATE + "hn", 43, 24),
    "iso_well": ("well_9601", 30, PLATE + "t8u9", 43, 24),
    "iso_signpost": ("signpost_9701", 36, PLATE, 44, 16),
    "iso_crate": ("crate_9801", 99, "", None, 18),
    "iso_lamp": ("lamp_9901", 99, "", None, 12),
    "iso_stall": ("stall_9511", 32, "49htsuv3", 37, 24),    # a striped rug under it -> cut
    "iso_haystack": ("haystack_9521", 18, PLATE, None, 17),
    "iso_cart": ("cart_9531", 20, "56", None, 30),
    "iso_barrels": ("barrels_9541", 99, "", None, 20),
    "iso_bench": ("bench_9551", 99, "", None, 16),
}


def props():
    out = {}
    for name, (src, y0, keys, last, fx) in PROPS.items():
        out[name] = anchor_bottom(strip(load(src), y0, keys, last), fx)
    out["iso_fence"] = fence(1)
    out["iso_fence_b"] = fence(-1)
    out["iso_well_dry"] = well_dry(out["iso_well"])
    return out


def well_dry(well):
    """the empty goblin village's dry well (06_ch2_script 2: `goblin_village` 마른 우물): the village well with
    its water gone — a dark shaft, a few dead leaves at the bottom (same canvas / foot as iso_well)"""
    out = well.copy()
    for y in range(24, 31):
        for x in range(10, 26):
            if out[y, x] >= 0 and KEYS[out[y, x]] in "Bbcpq":
                out[y, x] = K["1"] if y > 26 or x > 13 else K["2"]
    for x, y in ((14, 28), (15, 28), (19, 29), (17, 27)):
        out[y, x] = K["i"]                                  # dead leaves
    out[28, 20] = K["j"]
    return out


def fence(d):
    """one cell of a wooden rail fence through the cell centre, along gx (d=1, screen down-right) or gy
    (d=-1, down-left). Canvas bottom centre = the foot point the game uses (cell centre, 3 px lower), so the
    rails meet the next cell's rails. Posts at the far end and the middle (the near end = the next cell's
    far post). Lit from the top-left: post left column / rail top row light."""
    w, h = 20, 22
    img = blank(w, h)
    cx, cy = 10, h - 4   # cell-centre ground point in the canvas

    def g(t):
        return cx + d * 16 * t, cy + 8 * t

    for hr in (3, 7):     # two rails, 2 px thick, clean 2:1 steps (2 px across per 1 px down)
        for k in range(0, 17):
            x = cx - d * 8 + d * k
            y = cy - 4 + k // 2 - hr
            put(img, x, y - 1, "g")
            put(img, x, y, "i")
    for t in (-0.5, 0.0):
        bx, by = g(t)
        bx, by = int(round(bx)), int(round(by))
        for y in range(by - 10, by + 1):
            put(img, bx - 1, y, "g")
            put(img, bx, y, "i")
        put(img, bx - 1, by - 10, "h")
        put(img, bx, by - 10, "g")
    return outline(img, "1")


def buildings():
    out = {}
    for name, (src, base, oy, boxes, keeps, (fx, fy), fp) in BUILD.items():
        out[name] = anchor_bottom(cut(load(src), base, oy, boxes, keeps), fx, fy)
    out["iso_gate_b"] = fliph(out["iso_gate"])   # the same gate along gy (mirrored, so lit from the right)
    # mirrored buildings (main 2026-11-25 lays out doors / the water wheel on the +gx side): the AI drew
    # house_c / house_d with the door on the LEFT wall (+gy) and the mill's wheel on the left wall (+gy).
    # _b = left-right mirror: door / wheel on the right wall (+gx). Same 2x2 footprint and anchor; the light
    # then comes from the top-right on these three.
    for n in ("iso_mill", "iso_house_c", "iso_house_d"):
        out[n + "_b"] = fliph(out[n])
    return out


def footprint(name):
    if name.endswith("_b") and name[:-2] in BUILD and name != "iso_gate_b":
        return BUILD[name[:-2]][-1]
    if name == "iso_gate_b":
        w, d = BUILD["iso_gate"][-1]
        return d, w
    return BUILD[name][-1] if name in BUILD else None


def tiles():
    return {"iso_dirt": dirt("a"), "iso_dirt_b": dirt("b"), "iso_plaza": plaza("a"), "iso_plaza_b": plaza("b")}


# ------------------------------------------------------------------ preview (a mock Morunhill, not game data)
MOCK = [
    "..............,...",
    "..,...........d...",
    "......pppppp..d...",
    "......pppppp..d.,.",
    "...ddddppppppddd..",
    "...d..pppppp......",
    "...d..pppppp...,..",
    ".,.d....dd........",
    "...d....dd........",
    "........dd....,...",
]
MOCK_BUILD = [("iso_guild", 7, 0), ("iso_house_a", 1, 1), ("iso_house_b", 15, 6), ("iso_house_a", 2, 7)]
MOCK_PROPS = [("iso_gate", 14, 0), ("iso_well", 9, 4), ("iso_questboard", 6, 2), ("iso_lamp", 12, 5),
              ("iso_lamp", 6, 6), ("iso_signpost", 13, 3), ("iso_crate", 4, 2), ("iso_crate", 16, 9),
              ("iso_fence", 1, 4), ("iso_fence", 2, 4), ("iso_fence_b", 0, 5), ("iso_fence_b", 0, 6),
              ("iso_fence", 15, 1), ("iso_fence", 16, 1)]


def preview(art, out, hero=None, s=3, people=()):
    """art: name -> index img. Ground first, then buildings / props / hero by the depth of their front cell."""
    from iso_preview import variant_index
    draws = []
    flat = {".": "iso_grass", ",": "iso_grass_flower", "d": "iso_dirt", "p": "iso_plaza"}
    for gy, row in enumerate(MOCK):
        for gx, c in enumerate(row):
            base = flat[c]
            vs = [v for v in (base, base + "_b", base + "_c") if v in art]
            sx, sy = (gx - gy) * 16, (gx + gy) * 8
            draws.append((-1, gx + gy, art[vs[variant_index(gx, gy, len(vs))]], sx - 16, sy - 8))
    for name, gx0, gy0 in MOCK_BUILD + MOCK_PROPS:
        im = art[name]
        fp = footprint(name)
        if fp:   # front corner of the footprint (gx0, gy0 = its back cell)
            w, d = fp
            X, Y = (gx0 + w - gy0 - d) * 16, (gx0 + w + gy0 + d - 1) * 8
            depth = gx0 + w + gy0 + d - 2
        else:    # 1-cell prop: bottom centre 3 px under the cell centre (IsoField.Stand)
            X, Y = (gx0 - gy0) * 16, (gx0 + gy0) * 8 + 3 + 1
            depth = gx0 + gy0
        draws.append((0, depth, im, X - im.shape[1] // 2, Y - im.shape[0]))
    for img, gx, gy in people:   # NPC field sprites: feet = bottom centre, 1 px under the cell centre
        sx, sy = (gx - gy) * 16, (gx + gy) * 8
        draws.append((0, gx + gy + 0.5, img, sx - img.shape[1] // 2, sy + 1 - img.shape[0]))
    if hero is not None:
        gx, gy = 10, 6
        sx, sy = (gx - gy) * 16, (gx + gy) * 8
        draws.append((0, gx + gy + 1, hero, sx - hero.shape[1] // 2, sy + 1 - hero.shape[0]))
    xs = [d[3] for d in draws] + [d[3] + d[2].shape[1] for d in draws]
    ys = [d[4] for d in draws] + [d[4] + d[2].shape[0] for d in draws]
    ox, oy = -min(xs) + 4, -min(ys) + 4
    can = Image.new("RGBA", (max(xs) - min(xs) + 8, max(ys) - min(ys) + 8), (35, 44, 78, 255))
    for layer, depth, im, x, y in sorted(draws, key=lambda d: (d[0], d[1])):
        can.alpha_composite(to_rgba(im), (x + ox, y + oy))
    can = can.resize((can.width * s, can.height * s), Image.NEAREST)
    can.save(out)
    return out


def preview_art():
    import iso_tiles
    art = dict(iso_tiles.tiles())
    art.update(tiles())
    art.update(buildings())
    art.update(props())
    return art


def main(build=True):
    for n, img in tiles().items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, 32, ["tile"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    for n, img in {**buildings(), **props()}.items():
        h, w = img.shape
        a = Asset(f"Assets/Art/Field/{n}.aseprite", w, h, ["prop"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
        print(n, f"{w}x{h}")
    import field_chars, npc_field
    hero = field_chars.heroine()[0][1][0]
    people = [(npc_field.tags("moa")[0][1][0], 9, 2), (npc_field.tags("dowin")[0][1][0], 11, 2),
              (npc_field.tags("villager_a")[0][1][0], 4, 5)]
    print(preview(preview_art(), os.path.join(PREVIEWS, "field", "village_mock.png"), hero, s=3, people=people))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
