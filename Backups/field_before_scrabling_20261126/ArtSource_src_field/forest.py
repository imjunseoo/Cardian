"""Starting forest additions for chapter 1 — main 2026-11-24 (Docs/CH1_PLAN.md, priority 2).
Tiles (drawn here, 32x32 blocks like iso_tiles.py):
  iso_bridge_stone / iso_bridge_stone_b — stone bridge deck along gx / gy: slabs across the way, a raised
      curb on both long edges; the sides are the iso_stone block sides.
  iso_cliff — earth cliff block: the calm grass top, sides of layered rock (lit left face, dark right face),
      a few cracks and roots, so stacked raised ground reads as a cliff, not a soil block.
Props (PixelLab create_image_pixflux, 1 generation each, isometric, Cardian palette): iso_bush, iso_rock,
  iso_log, iso_campfire (the AI drew the unlit fire place; the flames are drawn here, tag `burn` 4 x 120 ms).
Run: python ArtSource/src/field/forest.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from px import *
import iso_tiles
from iso_tiles import block_mask
from village import iso_uv, _h, load, strip, anchor_bottom, PLATE


# ------------------------------------------------------------------ tiles
def seam(x, y, axis, n):
    """1 px continuous joint line: the slab index (n per cell along the bridge) changes from the
    neighbour that lies 'before' this pixel along the bridge axis"""
    def idx(px, py):
        u, v = iso_uv(px, py)
        return int(np.floor((u if axis == "x" else v) * n))
    i = idx(x, y)
    return idx(x - 1 if axis == "x" else x + 1, y) != i or idx(x, y - 1) != i


def bridge_stone(axis="x"):
    img = iso_tiles.stone("stone_a")          # stone sides
    tmask, _ = block_mask(16)
    for y in range(32):
        for x in range(32):
            if not tmask[y, x]:
                continue
            u, v = iso_uv(x, y)
            a, c = (u, v) if axis == "x" else (v, u)   # a = along the bridge, c = across
            if c < 0.17 or c > 0.83:                   # curbs
                edge = c < 0.06 or c > 0.94
                inner = 0.13 < c < 0.17 or 0.83 < c < 0.87
                k = "7" if edge and ((c < 0.5) == (axis == "x")) else "3" if inner else "6"
                if not edge and not inner and seam(x, y, axis, 2):
                    k = "5"                            # curb stone joints
            else:
                joint = seam(x, y, axis, 3)
                tone = _h(int(a * 3), 1, 7) % 4
                k = "4" if joint else ("6" if tone == 0 else "5")
            img[y, x] = K[k]
    return img


def cliff():
    img = iso_tiles.grass("grass_a", "a")
    tmask, side = block_mask(16)
    for y in range(32):
        for x in range(32):
            if not side[y, x]:
                continue
            edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
            d = y - edge
            if d <= 2 and img[y, x] >= 0 and KEYS[img[y, x]] in "pqrwyz":
                continue                                # keep the grass lip hanging over
            left = side[y, x] == 1
            band = (d + (1 if left else 0)) // 4        # rock layers parallel to the top edge
            lit = ["5", "4", "5", "4"] if left else ["3", "2", "3", "2"]
            k = lit[band % 4]
            if (d % 4) == 0:                            # layer seam
                k = "3" if left else "1"
            hh = _h(x, y, 3) % 23
            if hh == 0:
                k = "2"                                 # crack
            elif hh == 1 and left:
                k = "6"                                 # chip catching the light
            elif hh == 2 and d < 8:
                k = "v"                                 # root
            if d == 16:
                k = "2" if left else "1"
            img[y, x] = K[k]
    return img


def tiles():
    return {"iso_bridge_stone": bridge_stone("x"), "iso_bridge_stone_b": bridge_stone("y"), "iso_cliff": cliff()}


# ------------------------------------------------------------------ props
# name -> (source, first plate row, plate colours, last row kept, foot x, recolour)
# the AI greens came out lime (z / y): moved onto the forest's teal ramp so bushes / moss sit with the trees
TEAL = {"z": "r", "y": "q", "s": "w", "h": "w"}
PROPS = {
    "iso_bush": ("bush_9951", 23, "5", None, 16, TEAL),         # a lavender shadow disc under it -> cut
    "iso_rock": ("rock_9961", 99, "", None, 16, TEAL),
    "iso_log": ("log_9971", 12, "yzh", None, 24, {}),            # stood on a grass patch -> cut
    # second batch (user 2026-11-25: more objects for a much bigger map)
    "iso_fir": ("fir_9711", 52, "5u9v3", 56, 20, {}),           # a small soil square under the trunk -> cut
    "iso_deadtree": ("deadtree_9721", 99, "", None, 19, TEAL),  # root moss lime -> teal
    "iso_stump": ("stump_9731", 99, "", None, 16, TEAL),         # its moss ring stays (teal)
    "iso_mushrooms": ("mushrooms_9741", 99, "", None, 16, TEAL),
    "iso_fern": ("fern_9751", 23, "2v4u3", 28, 16, TEAL),      # soil diamond under it -> cut
    "iso_ruin_arch": ("ruinarch_9761", 99, "", None, 28, {**TEAL, "o": "p"}),   # ~2 cells along gy, rubble kept
    "iso_young_tree": ("youngtree_9771", 99, "", None, 16, {}),
}


def props():
    out = {}
    for n, (src, y0, keys, last, fx, rec) in PROPS.items():
        img = strip(load(src), y0, keys, last)
        out[n] = anchor_bottom(recolor(img, rec) if rec else img, fx)
    out["iso_flowerbush"] = flowerbush(out["iso_bush"])
    # third batch (main 2026-11-25 asked for more scatter kinds: big rock, broken cart, ruin pieces)
    from village import cut
    out["iso_rock_big"] = anchor_bottom(recolor(load("rockbig_9781"), TEAL), 24)
    # asked for a broken cart, the AI drew a lumber cart on a sand / grass patch -> kept as a log cart
    cart = strip(strip(load("cartbroken_9791"), 22, "hzygp"), 0, "zy")
    out["iso_cart_logs"] = anchor_bottom(cut(cart, [(8, 25), (24, 31), (42, 26)], 26), 24)
    out["iso_ruin_pillar"] = anchor_bottom(recolor(load("ruinpillar_9801"), TEAL), 16)   # plinth kept
    blocks = strip(load("ruinblocks_9811"), 20, "su8tyzo")
    out["iso_ruin_blocks"] = anchor_bottom(cut(blocks, [(6, 21), (18, 25), (33, 20)], 17), 20)
    return out


def flowerbush(bush):
    """the bush with little pink / white blossoms on its lit upper half (hand-placed, 0 generations)"""
    img = bush.copy()
    h, w = img.shape
    spots = [(7, 6, "8"), (13, 4, "7"), (18, 7, "8"), (10, 10, "7"), (16, 11, "8"), (21, 12, "7"),
             (6, 13, "8"), (12, 15, "8")]
    for x, y, petal in spots:
        if 0 < x < w - 1 and 0 < y < h - 1 and img[y, x] >= 0 and KEYS[img[y, x]] in "pqrw":
            for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
                if img[y + dy, x + dx] >= 0 and KEYS[img[y + dy, x + dx]] in "pqrw":
                    put(img, x + dx, y + dy, petal)
            put(img, x, y, "h" if petal == "7" else "9")
    return img


# ------------------------------------------------------------------ campfire (AI fire place + drawn flames)
FLAME = [(9, 0, 4.0), (11, -1, 4.0), (10, 1, 4.5), (12, 0, 4.0)]   # per frame: height, lean, half width
SPARKS = [[(13, 3)], [(18, 2)], [(15, 1)], [(17, 0)]]


def campfire_frames():
    src = load("campfire_9981")
    base = src.copy()
    hot = [K[k] for k in "mhnW"]
    for y in range(32):
        for x in range(32):
            if base[y, x] in hot:
                if y <= 11:
                    base[y, x] = T                       # the AI's own little flame goes
                else:
                    base[y, x] = K["j"] if base[y, x] == K["m"] else K["h"]   # embers stay as a glow
    frames = []
    cx, by = 16, 14                                      # flame base (centre of the log pile)
    for (H, lean, w0), sparks in zip(FLAME, SPARKS):
        f = base.copy()
        for r in range(H):
            t = r / H
            hw = w0 * (1 - t) ** 0.75
            mx = cx + lean * t * 1.5
            y = by - r
            for x in range(int(np.floor(mx - hw)), int(np.ceil(mx + hw)) + 1):
                dx = abs(x + 0.5 - mx - 0.5)
                if dx > hw:
                    continue
                k = "n" if dx < hw - 2 and t < 0.6 else "h" if dx < hw - 1 else "m"
                if t > 0.75:
                    k = "m" if dx < hw - 0.3 else "l"
                if y >= 12 and f[y, x] >= 0 and KEYS[f[y, x]] not in "hjk1":
                    continue                             # front logs / stones stay in front of the flame
                put(f, x, y, k)
        put(f, int(round(cx + lean)), by - H, "l")       # tip
        for sx, sy in sparks:
            put(f, sx, sy, "n")
        frames.append(f)
    # same crop for every frame, foot (x 16) on the bottom centre
    ys, xs = np.where(np.any(np.stack(frames) >= 0, axis=0))
    y0, y1 = ys.min(), ys.max() + 1
    half = max(16 - xs.min(), xs.max() + 1 - 16)
    return [f[y0:y1, 16 - half:16 + half].copy() for f in frames]


def main(build=True):
    for n, img in tiles().items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, 32, ["tile"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    for n, img in props().items():
        h, w = img.shape
        a = Asset(f"Assets/Art/Field/{n}.aseprite", w, h, ["prop"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
        print(n, f"{w}x{h}")
    fr = campfire_frames()
    h, w = fr[0].shape
    a = Asset("Assets/Art/Field/iso_campfire.aseprite", w, h, ["prop"])
    a.tag("burn", fr, [120] * len(fr))
    export(a, "field", build=build, previews=True)
    print("iso_campfire", f"{w}x{h}", "burn", len(fr))
    print("tiles:", list(tiles()))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
