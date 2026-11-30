"""scrabling "32x32 Pixel Isometric Tiles" (free, commercial + edit OK, no stand-alone redistribution, credit
"scrabling") swapped into the field ground and small props — a quality test asked by the user via main
(2026-11-26: "숲이랑 마을 전부 다시 칠해봐, 얼마나 퀄리티 차이가 나는지 궁금해서").
Source: ArtSource/third_party/scrabling_iso/src/isometric tileset/separated images/tile_NNN.png (index sheet:
ArtSource/third_party/scrabling_iso/compare.png). Backup of everything this replaces:
Backups/field_before_scrabling_20261126/ (copy back from there to undo).

Same file names, canvas sizes, layers and anchors as before, so no code or map changes:
  blocks  32x32, layer `tile`, top diamond rows 0..15, side 16 px (stone_half 8) = verify's exact block mask.
          scrabling blocks are HALF blocks (top diamond rows 8..23, side 8 px), so a 16 px side = the tile's own
          8 px side on top of a second scrabling side below (two scrabling blocks stacked).
  water   scrabling's water surface sits 4 px lower (rows 12..27) -> lifted onto our diamond; the 2 frames
          iso_water / iso_water_2 take scrabling's sparkle overlays (82..85) two at a time.
  props   layer `prop`, same canvas as before, the scrabling prop cropped and stood bottom-centre
          (Stand() in IsoField.cs puts the bottom centre on the foot, cell centre + 3).
Colours: every scrabling colour is mapped BY HAND onto the Cardian 40 (per material, tables below);
grass goes to the calm teal ramp of the village. Holes left by the shape differences are filled from the
nearest pixel of the same face.
NOTE: iso_tiles.py / village.py / forest.py / cliffs.py still build the OLD versions of these names — run
this script after them (or not at all to keep the old look).
Since 2026-11-27 the field uses scrabling's OWN colours (user: "원본 색 쪽"), see the raw mode section:
  --raw       the canonical set into Assets/Art/Field (borderless grass on our bank earth, cliff tops, stump_axe);
              run ArtSource/src/field/rawcolor_field.py first (it repaints the rest of the field).
  --raw-test  the untouched as-is test into ArtSource/third_party/scrabling_iso/raw_test/ (never Assets).
  (no flag)   the 11-26 40-colour version — no longer in use.
Run: python ArtSource/src/field/scrabling_swap.py [--no-build] [--preview] [--cliffs] [--raw | --raw-test]"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from collections import deque
import numpy as np
from PIL import Image
from px import *

SCR = os.path.join(ROOT, "ArtSource", "third_party", "scrabling_iso", "src", "isometric tileset", "separated images")
PREV = os.path.join(ROOT, "ArtSource", "previews", "field", "scrabling")


def src(i):
    return np.array(Image.open(os.path.join(SCR, f"tile_{i:03d}.png")).convert("RGBA"))


def hexof(p):
    return "#%02x%02x%02x" % tuple(int(v) for v in p[:3])


def keyed(rgba, cmap, where=""):
    """scrabling RGBA -> Cardian index image through a hand colour table (hex -> key). Unknown colour = error."""
    h, w = rgba.shape[:2]
    out = np.full((h, w), T, np.int16)
    for y in range(h):
        for x in range(w):
            if rgba[y, x, 3] == 0:
                continue
            hx = hexof(rgba[y, x])
            if hx not in cmap:
                raise KeyError(f"{where}: colour {hx} has no Cardian key")
            out[y, x] = K[cmap[hx]]
    return out


# ------------------------------------------------------------------ block geometry (= verify.iso_block_mask)
def edge_of(x):
    return 8 + x // 2 if x < 16 else 8 + (31 - x) // 2


def masks(side_h=16):
    top = np.zeros((32, 32), bool)
    for y in range(16):
        half = 2 * (y + 1) if y < 8 else 2 * (16 - y)
        top[y, 16 - half:16 + half] = True
    face = np.zeros((32, 32), np.int8)  # 1 left (lit), 2 right (dark)
    for x in range(32):
        e = edge_of(x)
        face[e + 1:e + side_h + 1, x] = 1 if x < 16 else 2
    face[top] = 0
    return top, face


def fill_holes(img, region):
    """every region pixel still transparent takes the nearest opaque pixel of the same region (BFS, row first)."""
    h, w = img.shape
    q = deque((y, x) for y in range(h) for x in range(w) if region[y, x] and img[y, x] >= 0)
    while q:
        y, x = q.popleft()
        for dy, dx in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            yy, xx = y + dy, x + dx
            if 0 <= yy < h and 0 <= xx < w and region[yy, xx] and img[yy, xx] < 0:
                img[yy, xx] = img[y, x]
                q.append((yy, xx))
    return img


def block(top, top_dy, upper, lower=None, side_h=16, up_dy=8, lo_dy=8):
    """top / upper / lower: keyed 32x32 scrabling images. Our top diamond row y = top[y + top_dy]; side rows
    v = 1..8 under each column's edge come from `upper`'s side, v = 9..16 from `lower`'s side v = 1..8."""
    tmask, face = masks(side_h)
    out = np.full((32, 32), T, np.int16)
    for y in range(16):
        for x in range(32):
            if tmask[y, x] and 0 <= y + top_dy < 32:
                out[y, x] = top[y + top_dy, x]
    for x in range(32):
        e = edge_of(x)
        for v in range(1, side_h + 1):
            y = e + v
            if not face[y, x]:
                continue
            if v <= 8:
                sy = e + v + up_dy
                if sy < 32:
                    out[y, x] = upper[sy, x]
            elif lower is not None:
                sy = e + (v - 8) + lo_dy
                if sy < 32:
                    out[y, x] = lower[sy, x]
    fill_holes(out, tmask)
    for f in (1, 2):
        fill_holes(out, face == f)
    return out


# ------------------------------------------------------------------ hand colour tables
# grass tops (scrabling lime) -> the village's calm teal
GRASS = {"#a8ca58": "r", "#75a743": "q", "#468232": "p", "#25562e": "o", "#19332d": "o", "#151d28": "1",
         "#172038": "1", "#202e37": "1", "#3c5e8b": "p",
         # its earth side (red-brown) -> our purple-brown earth
         "#241527": "1", "#341c27": "2", "#602c2c": "3", "#4d2b32": "3", "#10141f": "0"}
# dirt (scrabling brown) -> the village road's brass earth on top, purple-brown sides
DIRT_TOP = {"#ad7757": "g", "#7a4841": "j", "#4d2b32": "i", "#341c27": "i", "#241527": "v", "#10141f": "2"}
EARTH = {"#ad7757": "v", "#7a4841": "3", "#4d2b32": "3", "#341c27": "2", "#241527": "1", "#10141f": "0",
         "#602c2c": "v", "#884b2b": "v"}
# grey stone -> our lavender stone (body #819796 = 6, the old path / plaza body)
STONE = {"#a8b5b2": "7", "#819796": "6", "#577277": "5", "#394a50": "4", "#202e37": "3", "#172038": "2",
         "#151d28": "1"}
STONE_SIDE = {"#a8b5b2": "6", "#819796": "5", "#577277": "4", "#394a50": "3", "#202e37": "2", "#172038": "1",
              "#151d28": "1"}
# water: scrabling's pale blue -> our river blue (A body, B crest, C sparkle; sides navy)
WATER = {"#a4dddb": "B", "#73bed3": "A", "#4f8fba": "c", "#3c5e8b": "c", "#253a5e": "b", "#172038": "a",
         "#8fc2c5": "A", "#96d0d5": "B", "#9cd7d9": "B", "#293957": "b"}


def k(i, cmap):
    return keyed(src(i), cmap, f"tile_{i}")


def mixed(i, top_map, side_map):
    """one scrabling tile keyed with one table for its top diamond (rows 4..23) and another for its side."""
    s = src(i)
    a, b = keyed(s, top_map, f"tile_{i} top"), keyed(s, side_map, f"tile_{i} side")
    tm, fm = masks(8)
    out = b.copy()
    sh = np.zeros((32, 32), bool)
    sh[8:24] = tm[:16]
    sh[:8] = True                     # anything sticking up above the diamond belongs to the top
    out[sh] = a[sh]
    return out


def ring(top, width):
    """top-diamond pixels within `width` steps of its border (where neighbouring tiles meet)."""
    h, w = top.shape
    r = np.zeros_like(top)
    for y, x in zip(*np.nonzero(top)):
        for dy in range(-width, width + 1):
            for dx in range(-width, width + 1):
                if abs(dy) + abs(dx) > width:
                    continue
                yy, xx = y + dy, x + dx
                if not (0 <= yy < h and 0 <= xx < w) or not top[yy, xx]:
                    r[y, x] = True
    return r


def seamless(img, keep, width=2):
    """a scrabling block is drawn to stand alone: its top carries a dark rim / grass fringe on every edge, which
    tiled across a field draws the grid (first test: dark dashes at every tile corner). Rim pixels not in
    `keep` are cleared and refilled from the inside of the diamond."""
    tmask, _ = masks()
    out = img.copy()
    rm = ring(tmask, width)
    bad = rm & ~np.isin(out, [K[c] for c in keep])
    out[bad] = T
    return fill_holes(out, tmask)


def stamp(dst, art, x, y, region):
    """paste the opaque pixels of art at (x, y) but only inside region."""
    h, w = art.shape
    for yy in range(h):
        for xx in range(w):
            Y, X = y + yy, x + xx
            if art[yy, xx] >= 0 and 0 <= Y < dst.shape[0] and 0 <= X < dst.shape[1] and region[Y, X]:
                dst[Y, X] = art[yy, xx]
    return dst


def crop(img):
    ys, xs = np.nonzero(img >= 0)
    return img[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


# ------------------------------------------------------------------ ground tiles
def g(i):
    return keyed(src(i), GRASS, f"tile_{i}")


# scrabling's grass top is one flat lime with a fringe of blades along every edge; tiled, the fringe of the
# front edges draws ruled lines across the field (second test). The top is kept flat and a few of its blades
# (the fringe motif) are scattered inside instead; the fringe stays where it shows the block: over the side.
TUFTS = [["q.q", ".q."], [".q", "qq"], ["q..", ".qq"]]
TUFT_AT = {"iso_grass": [(8, 6, 0), (19, 9, 1), (24, 5, 2)], "iso_grass_b": [(12, 4, 1), (17, 11, 0)],
           "iso_grass_c": [(6, 8, 2)]}


def flat_top(img, key="r"):
    tm, _ = masks()
    out = img.copy()
    out[tm] = K[key]
    return out


def tufted(img, at):
    out = img.copy()
    for x, y, t in at:
        for dy, row in enumerate(TUFTS[t]):
            for dx, c in enumerate(row):
                if c != ".":
                    out[y + dy, x + dx] = K[c]
    return out


def grass_tiles():
    dirt_lo = mixed(3, EARTH, EARTH)                  # a plain scrabling dirt side under the grass side
    t = {n: tufted(flat_top(block(g(i), 8, g(i), dirt_lo)), TUFT_AT[n]) for n, i in
         (("iso_grass", 22), ("iso_grass_b", 23), ("iso_grass_c", 24))}
    # grass_flower: scrabling's ground petals (47) on the grass, reds -> our rose, yellows -> warm light
    tm, _ = masks()
    fl = keyed(src(47), FLOWERS, "tile_47")
    t["iso_grass_flower"] = stamp(flat_top(t["iso_grass_c"]), fl, 0, -12, tm)
    return t


def dirt_tiles():
    def d(i):
        return mixed(i, DIRT_TOP, EARTH)
    lo = d(3)
    # scrabling's ground is a patchwork (light blocks with darker patches, see compare.png): the patches stay,
    # only their dark outline along the tile border goes (it drew a grid)
    return {"iso_dirt": seamless(block(d(9), 8, d(9), lo), "gj", 2),
            "iso_dirt_b": seamless(block(d(5), 8, d(5), lo), "gj", 2)}


def stone_tiles():
    def s(i):
        return mixed(i, STONE, STONE_SIDE)
    path = block(s(61), 8, s(61), s(61))
    plaza = block(s(63), 8, s(63), s(63))
    t = {"iso_path": path, "iso_plaza": plaza,
         "iso_stone": block(s(61), 8, s(61), s(63)), "iso_stone_half": block(s(61), 8, s(61), None, side_h=8)}
    # _b variants (scrabling has one cobble and one slab block): moss in two joints of the cobble, a hairline
    # crack across the slab — the forest stones already carried teal moss
    pb = path.copy()
    for x, y, c in [(9, 9, "q"), (10, 9, "q"), (11, 10, "p"), (10, 10, "q"), (21, 5, "q"), (22, 5, "r"), (23, 6, "q"),
                    (17, 12, "q"), (16, 12, "p")]:
        if pb[y, x] in (K["4"], K["5"], K["3"]):
            pb[y, x] = K[c]
    t["iso_path_b"] = pb
    zb = plaza.copy()
    for x, y in [(12, 6), (13, 6), (14, 7), (15, 7), (16, 8), (17, 8), (18, 8), (19, 9)]:
        zb[y, x] = K["5"]
    for x, y in [(13, 7), (15, 8), (17, 9)]:
        zb[y, x] = K["7"]          # lit lower lip of the crack (light from the top left)
    t["iso_plaza_b"] = zb
    return t


def water_tiles():
    base = k(104, WATER)
    out = {}
    _, face = masks()
    for n, sparks in (("iso_water", (82, 84)), ("iso_water_2", (83, 85))):
        top = base.copy()
        for sp in sparks:
            top[src(sp)[..., 3] > 0] = K["C"]
        b = seamless(block(top, 12, base, None, up_dy=12), "AC")  # its 4 px side, the rest carried down
        for x in range(32):
            b[edge_of(x) + 16, x] = K["a"]               # bottom line of the side
        out[n] = b
    return out


def no_corner_seams(img, side_h=16):
    """a cliff is a wall of blocks side by side: the dark corner columns of every scrabling block (x 0-1, 14-17,
    30-31) drew a vertical seam every 16 px. Those columns take the face texture 2 px further in (same row v)."""
    out = img.copy()
    for x, src_x in ((0, 2), (1, 3), (14, 12), (15, 13), (16, 18), (17, 19), (30, 28), (31, 29)):
        for v in range(1, side_h + 1):
            out[edge_of(x) + v, x] = img[edge_of(src_x) + v, src_x]
    return out


def cliff_tiles():
    """cliff_top = the grass block (its own fringe hangs over the side) on a scrabling dirt side; faces = two
    scrabling dirt sides stacked (its earth is drawn as rows of lumps; the layered sides of 14..16 / 25 were
    tried first and read as wooden planks). The hidden top of a face is grass like before."""
    def e(i):
        return mixed(i, EARTH, EARTH)
    top = lambda i, lo: flat_top(block(g(i), 8, g(i), e(lo)))
    out = {"iso_cliff_top": tufted(top(22, 5), TUFT_AT["iso_grass"]),
           "iso_cliff_top_b": tufted(top(24, 10), TUFT_AT["iso_grass_b"])}
    for n, (a, b) in (("iso_cliff_face", (1, 5)), ("iso_cliff_face_b", (8, 2)), ("iso_cliff_face_c", (10, 6))):
        out[n] = flat_top(block(g(22), 8, e(a), e(b)))
    return {n: no_corner_seams(im) for n, im in out.items()}


def tiles(cliffs=False):
    """cliffs are NOT swapped (2026-11-26): scrabling has no cliff material, and its dirt sides stacked into a
    wall read as masonry (rows of lumps + a seam every block) — see previews/field/scrabling/
    ground_before_after.png, last row. --cliffs builds them anyway."""
    t = {}
    for f in (grass_tiles, dirt_tiles, stone_tiles, water_tiles) + ((cliff_tiles,) if cliffs else ()):
        t.update(f())
    return t


# ------------------------------------------------------------------ props
FOLIAGE = {"#151d28": "0", "#172038": "1", "#19332d": "o", "#25562e": "p", "#468232": "q", "#75a743": "r",
           "#a8ca58": "w", "#3c5e8b": "p",
           "#402751": "3", "#7a367b": "v", "#a23e8c": "9", "#c65197": "9", "#df84a5": "8"}
FLOWERS = {**FOLIAGE, "#241527": "1", "#602c2c": "v", "#752438": "k", "#a53030": "9", "#cf573c": "9",
           "#be772b": "g", "#da863e": "h", "#de9e41": "h", "#e8c170": "n", "#c65197": "9", "#884b2b": "i"}
WOOD = {"#241527": "1", "#341c27": "2", "#4d2b32": "i", "#7a4841": "v", "#ad7757": "g", "#c09473": "t",
        **{k_: v_ for k_, v_ in FOLIAGE.items() if k_ not in ("#151d28",)}}
ROCK = {"#a8b5b2": "6", "#819796": "5", "#577277": "4", "#394a50": "3", "#202e37": "2", "#172038": "1",
        "#151d28": "1"}

OLD_SIZE = {"iso_bush": (28, 25), "iso_fern": (30, 26), "iso_flowerbush": (28, 25), "iso_rock": (22, 20),
            "iso_rock_big": (36, 33), "iso_log": (32, 21), "iso_stump": (26, 25)}


def stand(img, w, h):
    """crop and stand bottom-centre on a w x h canvas (wider / taller only if it does not fit)."""
    c = crop(img)
    ch, cw = c.shape
    W, H = max(w, cw), max(h, ch)
    out = blank(W, H)
    blit(out, c, (W - cw) // 2, H - ch)
    return out


def props(kf=None):
    """kf(i, cmap) loads scrabling tile i; default = keyed onto the Cardian 40, raw mode passes as-is colours."""
    kf = kf or (lambda i, cmap: keyed(src(i), cmap, str(i)))
    p = {"iso_bush": kf(45, FOLIAGE), "iso_flowerbush": kf(44, FOLIAGE), "iso_fern": kf(43, FOLIAGE),
         "iso_log": kf(50, WOOD), "iso_stump": kf(52, WOOD), "iso_rock": kf(62, ROCK)}
    big = kf(65, ROCK)                               # the round boulder with the low stone pile at its right foot
    pile = crop(kf(67, ROCK))
    can = blank(40, 34)
    blit(can, pile, 16, 34 - pile.shape[0])
    blit(can, crop(big), 4, 34 - crop(big).shape[0])
    p["iso_rock_big"] = can
    return {n: stand(im, *OLD_SIZE[n]) for n, im in p.items()}


# ------------------------------------------------------------------ previews
def old(name):
    import verify
    p = os.path.join(ROOT, "Backups", "field_before_scrabling_20261126", "Assets_Art_Field", f"{name}.aseprite")
    meta, sheet = verify.inspect(p)
    fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
    rgba = sheet[:fh, :fw]
    lut = {tuple(c): i for i, c in enumerate(RGB)}
    out = np.full((fh, fw), T, np.int16)
    a = rgba[..., 3] > 0
    for y, x in zip(*np.nonzero(a)):
        out[y, x] = lut[tuple(int(v) for v in rgba[y, x, :3])]
    return out


def patch(names, art, n=7, pick=None):
    """n x n diamond of blocks like IsoField (vh hash picks the variant)."""
    W, H = n * 32 + 32, n * 16 + 40
    img = blank(W, H)
    for s in range(2 * n - 1):
        for gx in range(n):
            gy = s - gx
            if not 0 <= gy < n:
                continue
            vh = (((gx * 73856093) ^ (gy * 19349663)) >> 3) & 0x7fffffff
            nm = pick(gx, gy, vh) if pick else names[vh % len(names)]
            cx, cy = W // 2 + (gx - gy) * 16, 8 + (gx + gy) * 8
            blit(img, art[nm], cx - 16, cy)
    return img


def cliff_stack(art, top, faces, n=3):
    """a 3-wide wall of cliff: top block + n face blocks under it (16 px apart), like IsoField stacks them."""
    img = blank(32 * 3 + 32, 16 * n + 48 + 16)
    for gx in range(3):
        for l in range(n, -1, -1):
            nm = top if l == 0 else faces[(gx + l) % len(faces)]
            blit(img, art[nm], 16 + gx * 16, gx * 8 + l * 16)
    return img


def sheet_rows(rows, gap=6):
    W = max(r.shape[1] for r in rows)
    H = sum(r.shape[0] + gap for r in rows)
    out = blank(W, H)
    y = 0
    for r in rows:
        blit(out, r, 0, y)
        y += r.shape[0] + gap
    return out


def pair(a, b, gap=10):
    row = blank(a.shape[1] + b.shape[1] + gap, max(a.shape[0], b.shape[0]))
    blit(row, a, 0, 0)
    blit(row, b, a.shape[1] + gap, 0)
    return row


def preview(new, newp):
    os.makedirs(PREV, exist_ok=True)
    sets = [["iso_grass", "iso_grass_b", "iso_grass_c"], ["iso_dirt", "iso_dirt_b"], ["iso_path", "iso_path_b"],
            ["iso_plaza", "iso_plaza_b"], ["iso_stone"], ["iso_water", "iso_water_2"]]
    names = [n for s in sets for n in s] + ["iso_grass_flower", "iso_stone_half", "iso_cliff_top", "iso_cliff_top_b",
                                             "iso_cliff_face", "iso_cliff_face_b", "iso_cliff_face_c"]
    oldart = {n: old(n) for n in names}
    rows = [pair(patch(s, oldart, 5), patch(s, new, 5)) for s in sets]
    flower = lambda art: (lambda gx, gy, vh: "iso_grass_flower" if (gx * 3 + gy * 5) % 4 == 0 else
                          ("iso_grass", "iso_grass_b", "iso_grass_c")[vh % 3])
    rows.append(pair(patch(None, oldart, 5, flower(oldart)), patch(None, new, 5, flower(new))))
    faces = ["iso_cliff_face", "iso_cliff_face_b", "iso_cliff_face_c"]
    rows.append(pair(pair(cliff_stack(oldart, "iso_cliff_top", faces), cliff_stack(oldart, "iso_cliff_top_b", faces)),
                     pair(cliff_stack(new, "iso_cliff_top", faces), cliff_stack(new, "iso_cliff_top_b", faces)), 30))
    scaled(sheet_rows(rows), 3).save(os.path.join(PREV, "ground_before_after.png"))
    singles = blank(len(new) * 34, 32)
    for i, (n, im) in enumerate(new.items()):
        blit(singles, im, i * 34, 0)
    scaled(singles, 5).save(os.path.join(PREV, "ground_tiles.png"))
    # props: old row over new row, each on a grass tile
    order = list(OLD_SIZE)
    oldp = {n: old(n) for n in order}

    def prow(art, grass):
        img = blank(len(order) * 44, 44)
        for i, n in enumerate(order):
            cx = i * 44 + 22
            blit(img, grass, cx - 16, 20)
            im = art[n]
            blit(img, im, cx - im.shape[1] // 2, 28 + 3 + 1 - im.shape[0])
        return img
    scaled(sheet_rows([prow(oldp, oldart["iso_grass"]), prow(newp, new["iso_grass"])]), 4).save(
        os.path.join(PREV, "props_before_after.png"))


# ------------------------------------------------------------------ raw mode (2026-11-27, user via main)
# "에셋 폴더 그대로" test: scrabling's own colours (no 40-colour mapping) and its own grass fringe, no clean-up of
# its tile borders (no flat grass top / tufts, no seamless(), no water bottom line, no moss / crack _b edits:
# iso_path_b / iso_plaza_b = the same block as iso_path / iso_plaza, scrabling has one of each).
# Kept: the geometry (two scrabling half blocks stacked into our 16 px side, same canvases and anchors), the
# grass_flower petals (47) and the rock_big composite (65 + 67) — both are scrabling tiles put together.
# Output goes OUTSIDE Assets (main swaps it in for the in-game comparison); cliffs stay unswapped as before.
RAW_OUT = "ArtSource/third_party/scrabling_iso/raw_test"
_IDX = {c: i for i, c in enumerate(RGB)}   # rgb -> index; colours outside the Cardian 40 are appended to px.RGB


def as_index(rgba):
    """RGBA -> index image with the exact colours: unseen colours get new indices after the 40 (px.RGB grows in
    place, so to_rgba / export draw them as they are)."""
    out = np.full(rgba.shape[:2], T, np.int16)
    for y, x in zip(*np.nonzero(rgba[..., 3] > 0)):
        c = tuple(int(v) for v in rgba[y, x, :3])
        if c not in _IDX:
            _IDX[c] = len(RGB)
            RGB.append(c)
        out[y, x] = _IDX[c]
    return out


def raw(i, cmap=None):
    return as_index(src(i))


def ci(h):
    """index of a scrabling colour given as hex (appended like as_index)."""
    c = tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))
    if c not in _IDX:
        _IDX[c] = len(RGB)
        RGB.append(c)
    return _IDX[c]


# borderless grass (2026-11-27, user chose the raw colours; main: "원본 풀은 칸마다 테두리가 있어 넓게 깔면 격자
#무늬가 보이니, 테두리를 줄이거나 없앤 변형"): the top diamond is scrabling's flat lime only, its edge fringe
# (and the dark corner dots) go, a few blades of that fringe are scattered inside instead ('+' #75a743 blade,
# 'x' #468232 base). The fringe over the side stays (it is the grass lip at field edges and cliffs).
RAW_TUFTS = [["+.+", "x+."], [".+", "+x"], ["+..", ".++"], ["+.+.+", ".+x+."]]
RAW_TUFT_AT = {"iso_grass": [(8, 6, 0), (19, 9, 1), (24, 5, 2)], "iso_grass_b": [(12, 4, 3), (19, 11, 0)],
               "iso_grass_c": [(6, 8, 2)]}


def clean_grass(img, at):
    tm, _ = masks()
    out = img.copy()
    out[tm] = ci("#a8ca58")
    for x, y, t in at:
        for dy, row in enumerate(RAW_TUFTS[t]):
            for dx, c in enumerate(row):
                if c != ".":
                    out[y + dy, x + dx] = ci({"+": "#75a743", "x": "#468232"}[c])
    return out


# borderless dirt and paving (user 2026-11-30, "네 추천대로 고치자"): like the grass, the raw tops drew their own
# edge (dirt: dark clods along the front edges, paving: lit / dark lines along them) -> a cell grid on a wide road
# or square. The top is now the flat base colour only, with a few clods / pebbles / hairline cracks set inside
# (never on the edge), different per variant; the sides stay as they were.
TOP_MARKS = {  # art chars: d dark, m mid, l light (per material below)
    "iso_dirt": [(8, 6, ["l.", "dd"]), (19, 9, ["l", "m"]), (15, 3, ["l"]), (22, 5, [".l", "dm"])],
    "iso_dirt_b": [(6, 7, ["l.", "dm", ".d"]), (12, 10, ["ld"]), (18, 4, ["l.", "dd"]), (23, 8, ["l", "m"]),
                   (16, 7, ["m"])],
    "iso_plaza": [(9, 6, ["..d", ".d.", "l.."]), (20, 9, ["dd", ".l"]), (17, 3, ["l"])],
    "iso_plaza_b": [(12, 9, ["d..", ".dd", "..l"]), (20, 5, ["d", "l"]), (7, 7, ["l"]), (24, 8, ["d"])],
}
TOP_COLS = {"dirt": {"base": "#ad7757", "d": "#7a4841", "m": "#4d2b32", "l": "#c09473"},
            "plaza": {"base": "#819796", "d": "#577277", "m": "#394a50", "l": "#a8b5b2"}}


def clean_top(img, name):
    tm, _ = masks()
    cols = TOP_COLS["dirt" if "dirt" in name else "plaza"]
    out = img.copy()
    out[tm] = ci(cols["base"])
    for x, y, art in TOP_MARKS[name]:
        for dy, row in enumerate(art):
            for dx, c in enumerate(row):
                if c != "." and tm[y + dy, x + dx]:
                    out[y + dy, x + dx] = ci(cols[c])
    return out


def raw_tiles(clean=True):
    """clean = the canonical set (borderless grass on the bank side + iso_cliff_top/_b, see banks());
    clean=False = the untouched raw test of 11-27 (raw_test/)."""
    tm, _ = masks()
    t = {n: block(raw(i), 8, raw(i), raw(3)) for n, i in
         (("iso_grass", 22), ("iso_grass_b", 23), ("iso_grass_c", 24))}
    t["iso_grass_flower"] = stamp(t["iso_grass_c"].copy(), raw(47), 0, -12, tm)
    t["iso_dirt"] = block(raw(9), 8, raw(9), raw(3))
    t["iso_dirt_b"] = block(raw(5), 8, raw(5), raw(3))
    path, plaza = block(raw(61), 8, raw(61), raw(61)), block(raw(63), 8, raw(63), raw(63))
    t.update(iso_path=path, iso_path_b=path.copy(), iso_plaza=plaza, iso_plaza_b=plaza.copy(),
             iso_stone=block(raw(61), 8, raw(61), raw(63)),
             iso_stone_half=block(raw(61), 8, raw(61), None, side_h=8))
    base = raw(104)
    for n, sparks in (("iso_water", (82, 84)), ("iso_water_2", (83, 85))):
        top = base.copy()
        for sp in sparks:
            s = raw(sp)
            top[s >= 0] = s[s >= 0]
        t[n] = block(top, 12, base, None, up_dy=12)   # its 4 px side, the rest carried down (geometry only)
    if clean:
        t.update(banks())
        for n in TOP_MARKS:
            t[n] = clean_top(t[n], n)
    return t


def raw_cliffs(seams=False):
    """TRIED, not used (2026-11-27): banks of scrabling blocks — stacked, its dirt sides read as a brick wall
    with a light seam every block (seams=True does not hide it). Kept for the comparison only."""
    top = lambda i, lo, at: clean_grass(block(raw(i), 8, raw(i), raw(lo)), at)
    out = {"iso_cliff_top": top(22, 3, RAW_TUFT_AT["iso_grass"]),
           "iso_cliff_top_b": top(24, 3, RAW_TUFT_AT["iso_grass_b"])}
    for n, (a, b) in (("iso_cliff_face", (3, 5)), ("iso_cliff_face_b", (8, 3)), ("iso_cliff_face_c", (10, 6))):
        out[n] = clean_grass(block(raw(22), 8, raw(a), raw(b)), [])
    return {n: (no_corner_seams(im) if seams else im) for n, im in out.items()}


BACKUP_40 = "Backups/field_before_rawcolor_20261127/Assets_Art_Field"


def strata(name):
    """our old bank tile (earth in layers, grass lip on top) repainted with rawcolor_field's table."""
    import rawcolor_field as rc
    from px import KEYS as _K
    kind, table = rc.JOBS[name] if name in rc.JOBS else rc.JOBS["iso_cliff_face"]
    img = old_from(name, BACKUP_40)                        # Cardian-40 index image
    out = np.full(img.shape, T, np.int16)
    for y, x in zip(*np.nonzero(img >= 0)):
        k = _K[img[y, x]]
        out[y, x] = ci(table[k]) if k in table else ci(rc.nearest(RGB[img[y, x]]))
    return out


def old_from(name, folder):
    import verify
    meta, sheet = verify.inspect(os.path.join(ROOT, folder, f"{name}.aseprite"))
    fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
    lut = {tuple(c): i for i, c in enumerate(RGB[:40])}
    rgba = sheet[:fh, :fw]
    out = np.full((fh, fw), T, np.int16)
    for y, x in zip(*np.nonzero(rgba[..., 3] > 0)):
        out[y, x] = lut[tuple(int(v) for v in rgba[y, x, :3])]
    return out


def banks():
    """grass blocks and bank tops share one earth side (2026-11-27): the borderless scrabling grass top on the
    side of our old bank tiles (earth in layers under a grass lip) in scrabling colours. So a raised step
    (iso_cliff_top) and a sunken one (the grass blocks' own side shows) look alike, and a tall bank (faces under
    the top, repainted by rawcolor_field) keeps its layers instead of scrabling's block seams."""
    tm, _ = masks()
    side = {"iso_cliff_top": strata("iso_cliff_top"), "iso_cliff_top_b": strata("iso_cliff_top_b")}

    def on(side_img, top_img):
        out = side_img.copy()
        out[tm] = top_img[tm]
        return out
    g = {n: clean_grass(np.full((32, 32), T, np.int16), RAW_TUFT_AT[n]) for n in RAW_TUFT_AT}
    out = {"iso_grass": on(side["iso_cliff_top"], g["iso_grass"]),
           "iso_grass_b": on(side["iso_cliff_top_b"], g["iso_grass_b"]),
           "iso_grass_c": on(side["iso_cliff_top"], g["iso_grass_c"]),
           "iso_cliff_top": on(side["iso_cliff_top"], g["iso_grass"]),
           "iso_cliff_top_b": on(side["iso_cliff_top_b"], g["iso_grass_b"])}
    flat = clean_grass(np.full((32, 32), T, np.int16), [])
    out["iso_grass_flower"] = stamp(on(side["iso_cliff_top_b"], flat), raw(47), 0, -12, tm)
    return out


# the axe of ch2_props.AXE (2장 woodcutter's stump), driven into the scrabling stump since 11-27
AXE = ["..........0i0", ".........0jg0", "........0jg0.", ".......0jg0..", "......0jg0...", "..000.0g0....",
       ".0ffe0j0.....", "0feed10......", ".0ed10.......", "..010........"]


def stump_axe(stump):
    import rawcolor_field as rc
    table = rc.M(rc.INK, rc.WOOD, rc.SILVER)
    axe = np.array([[ci(table[c]) if c != "." else T for c in row] for row in AXE], np.int16)
    st = crop(stump)
    h, w = st.shape
    img = blank(w + 8, h + 7)
    blit(img, st, 4, 7)
    top = int(np.where((st >= 0).any(1))[0].min()) + 7          # the cut face
    blit(img, axe, (w + 8) // 2 - 4, top - 5 + 3)                # scrabling's cut face is a ring 3 px deep
    return img


def cur(name, folder="Assets/Art/Field"):
    """frame 0 of a built .aseprite as an index image (exact colours)."""
    import verify
    meta, sheet = verify.inspect(os.path.join(ROOT, folder, f"{name}.aseprite"))
    fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
    return as_index(sheet[:fh, :fw])


def raw_preview(rt, rp):
    """the mock (forest + village strip) side by side: left = the game now (Assets/Art/Field, 40 colours),
    right = the same with the raw test files in place."""
    from PIL import ImageDraw, ImageFont
    names = ["iso_grass", "iso_grass_b", "iso_grass_c", "iso_grass_flower", "iso_path", "iso_path_b", "iso_dirt",
             "iso_dirt_b", "iso_plaza", "iso_plaza_b", "iso_water"] + list(OLD_SIZE) + \
            ["iso_mushrooms", "iso_fir", "iso_young_tree", "iso_tree", "iso_well", "iso_lamp"]
    now = {n: cur(n) for n in names}
    a, b = mock(now, 2), mock({**now, **rt, **rp}, 2)
    top, gap = 34, 16
    can = Image.new("RGBA", (a.width + b.width + gap, a.height + top), (20, 20, 30, 255))
    can.paste(a, (0, top)); can.paste(b, (a.width + gap, top))
    try:
        f = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 18)
    except Exception:
        f = font(18)
    d = ImageDraw.Draw(can)
    d.text((8, 6), "지금 버전 (40색 맞춤, Assets/Art/Field)", fill=(230, 230, 230), font=f)
    d.text((a.width + gap + 8, 6), "원본 그대로 (raw_test)", fill=(230, 230, 230), font=f)
    os.makedirs(PREV, exist_ok=True)
    out = os.path.join(PREV, "mock_current_vs_raw.png")
    can.save(out)
    return out


def build_all(t, p, folder):
    for n, img in t.items():
        a = Asset(f"{folder}/{n}.aseprite", 32, 32, ["tile"])
        a.add(img, 100)
        export(a, "field", build=True, previews=False)
    for n, img in p.items():
        h, w = img.shape
        a = Asset(f"{folder}/{n}.aseprite", w, h, ["prop"])
        a.add(img, 100)
        export(a, "field", build=True, previews=False)


def main(build=True, prev=False, cliffs=False, raw_mode=False, raw_test=False):
    if raw_mode or raw_test:
        # --raw = the canonical field set since 2026-11-27 (into Assets/Art/Field; run rawcolor_field.py too);
        # --raw-test = the untouched as-is test of 11-27 (raw_test/, never Assets)
        t, p = raw_tiles(clean=not raw_test), props(raw)
        if not raw_test:
            p["iso_stump_axe"] = stump_axe(p["iso_stump"])
        if prev and raw_test:
            print("preview:", raw_preview(t, p))
        if build:
            build_all(t, p, RAW_OUT if raw_test else "Assets/Art/Field")
    else:
        t, p = tiles(cliffs), props()
        if prev:
            preview({**t, **cliff_tiles()}, p)
            mock_pair(t, p)
        if build:
            build_all(t, p, "Assets/Art/Field")
    print("tiles:", list(t))
    print("props:", {n: f"{im.shape[1]}x{im.shape[0]}" for n, im in p.items()})



# ------------------------------------------------------------------ mock (not game data): a strip of forest + village
MOCK = ["..,....,......~~...",
        ".......dddd...~~..,",
        "..====.dpppp..~~...",
        "..=....dpppp..~~...",
        "..=..,.dpppp.,~~...",
        "..=....dddd...~~...",
        "..======......~~.,.",
        ".,.....=..,...~~...",
        ".......=......~~...",
        "...,...=...,..~~..."]
MOCK_OBJ = [("iso_bush", 1, 1), ("iso_fern", 4, 0), ("iso_flowerbush", 5, 4), ("iso_rock", 1, 5), ("iso_rock_big", 10, 8),
            ("iso_log", 4, 8), ("iso_stump", 11, 6), ("iso_mushrooms", 2, 8), ("iso_fir", 0, 3), ("iso_young_tree", 9, 0),
            ("iso_tree", 12, 2), ("iso_bush", 12, 9), ("iso_fern", 9, 7), ("iso_flowerbush", 17, 3), ("iso_rock", 16, 7),
            ("iso_well", 9, 3), ("iso_lamp", 7, 6), ("iso_bush", 17, 8), ("iso_stump", 0, 9)]


def mock(art, s=3):
    flat = {".": ["iso_grass", "iso_grass_b", "iso_grass_c"], ",": ["iso_grass_flower"], "=": ["iso_path", "iso_path_b"],
            "d": ["iso_dirt", "iso_dirt_b"], "p": ["iso_plaza", "iso_plaza_b"], "~": ["iso_water"]}
    draws = []
    for gy, row in enumerate(MOCK):
        for gx, c in enumerate(row):
            vh = (((gx * 73856093) ^ (gy * 19349663)) >> 3) & 0x7fffffff
            vs = flat[c]
            nm = vs[(gx + gy) % len(vs)] if c == "p" else vs[vh % len(vs)]
            sx, sy = (gx - gy) * 16, (gx + gy) * 8
            draws.append((-1, gx + gy, art[nm], sx - 16, sy - 8 + (3 if c == "~" else 0)))
    for nm, gx, gy in MOCK_OBJ:
        im = art[nm]
        sx, sy = (gx - gy) * 16, (gx + gy) * 8
        draws.append((0, gx + gy, im, sx - im.shape[1] // 2, sy + 3 + 1 - im.shape[0]))
    xs = [d[3] for d in draws] + [d[3] + d[2].shape[1] for d in draws]
    ys = [d[4] for d in draws] + [d[4] + d[2].shape[0] for d in draws]
    ox, oy = -min(xs) + 4, -min(ys) + 4
    can = Image.new("RGBA", (max(xs) - min(xs) + 8, max(ys) - min(ys) + 8), (35, 44, 78, 255))
    for layer, depth, im, x, y in sorted(draws, key=lambda d: (d[0], d[1])):
        can.alpha_composite(to_rgba(im), (x + ox, y + oy))
    return can.resize((can.width * s, can.height * s), Image.NEAREST)


def mock_pair(new, newp):
    names = ["iso_grass", "iso_grass_b", "iso_grass_c", "iso_grass_flower", "iso_path", "iso_path_b", "iso_dirt",
             "iso_dirt_b", "iso_plaza", "iso_plaza_b", "iso_water"] + list(OLD_SIZE) + \
            ["iso_mushrooms", "iso_fir", "iso_young_tree", "iso_tree", "iso_well", "iso_lamp"]
    before = {n: old(n) for n in names}
    after = {**before, **new, **newp}
    a, b = mock(before, 2), mock(after, 2)
    can = Image.new("RGBA", (a.width, a.height * 2 + 12), (20, 20, 30, 255))
    can.paste(a, (0, 0)); can.paste(b, (0, a.height + 12))
    can.save(os.path.join(PREV, "mock_before_after.png"))


if __name__ == "__main__":
    main("--no-build" not in sys.argv, "--preview" in sys.argv, "--cliffs" in sys.argv, "--raw" in sys.argv,
         "--raw-test" in sys.argv)
