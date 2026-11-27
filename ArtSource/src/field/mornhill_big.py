"""A bigger Morunhill — LAYOUT PROPOSAL for the main session (user 2026-11-25: "맵이 지금 너무 작은데, 훨씬 더 크게,
배치되는 오브젝트도 많이 추가하고싶음"). NOT game data: the game's maps come from main's Tools/build_maps.py
(Assets/Resources/Maps/mornhill.txt + mornhill_objects.json). This file uses the same terrain letters
(row = gy, column = gx) so main can copy the grid, and lists every placed art piece with its cell.
Writes:
  ArtSource/previews/field/mornhill_big_layout.txt  — the grid + the object list (name gx gy [w d])
  ArtSource/previews/field/mornhill_big.png          — rendered with the real art (2x)
Terrain letters: . grass  , flowers  d dirt road  p plaza paving  ~ water  B bridge (wooden, main's)
  b stone bridge (iso_bridge_stone, along gx)  W building footprint (blocked; the building art covers it)
  T tree (iso_tree)  R red tree (iso_tree_red)
Objects: buildings = back cell (gx0, gy0) + footprint w x d (front corner of the footprint at the art's
bottom centre, see ART_LOG); everything else = one cell (bottom centre 3 px under the cell centre).
Run: python ArtSource/src/field/mornhill_big.py"""
import sys, os, random
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from PIL import Image
from px import *

W_, H_ = 48, 36
rnd = random.Random(7)
G = [["." for _ in range(W_)] for _ in range(H_)]
OBJ = []        # (art, gx, gy)
BLD = []        # (art, gx0, gy0, w, d)
PEOPLE = []     # (npc name, gx, gy)


def setc(x, y, c):
    if 0 <= x < W_ and 0 <= y < H_:
        G[y][x] = c


def rect(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            setc(x, y, c)


def road_h(y, x0, x1, c="d"):
    for x in range(min(x0, x1), max(x0, x1) + 1):
        if G[y][x] in ".,":
            G[y][x] = c


def road_v(x, y0, y1, c="d"):
    for y in range(min(y0, y1), max(y0, y1) + 1):
        if G[y][x] in ".,":
            G[y][x] = c


def free(x, y):
    return 0 <= x < W_ and 0 <= y < H_ and G[y][x] in ".,p" and all(
        not (o[1] == x and o[2] == y) for o in OBJ)


def building(art, x0, y0, w, d):
    BLD.append((art, x0, y0, w, d))
    rect(x0, y0, x0 + w - 1, y0 + d - 1, "W")


def put_obj(art, x, y):
    if free(x, y):
        OBJ.append((art, x, y))


# ------------------------------------------------------------------ terrain
for y in range(H_):
    for x in range(W_):
        if rnd.random() < 0.06:
            G[y][x] = ","
# the stream: enters from the north at gx 40, turns west under the mill (gy 14-15), then south at gx 31-32
for y in range(0, 14):
    rect(40, y, 41, y, "~")
rect(31, 14, 41, 15, "~")
for y in range(16, H_):
    wob = 1 if (y // 6) % 2 else 0
    rect(31 + wob, y, 32 + wob, y, "~")

# plaza (north centre) + guild behind it
rect(18, 6, 28, 13, "p")
building("iso_guild", 20, 3, 3, 2)
rect(19, 5, 24, 5, "p")
# main road: plaza -> east over the stream (stone bridge) -> north to the forest gate
road_h(9, 29, 39)
rect(40, 9, 41, 9, "b")
road_h(9, 42, 44)
road_v(44, 1, 9)
setc(44, 0, "d")
# west road to the inn and the houses, south road to the farms
road_h(10, 3, 17)
road_v(24, 14, 34)
road_h(22, 6, 23)
road_v(6, 10, 30)
road_h(28, 25, 30)
rect(31, 28, 33, 28, "B")          # wooden footbridge (main's B) to the east bank farms
road_h(28, 34, 42)
road_v(36, 16, 28)                 # mill lane
road_h(16, 33, 36)
# ------------------------------------------------------------------ buildings
building("iso_inn", 8, 7, 2, 2)
building("iso_mill", 36, 11, 2, 2)
building("iso_house_a", 2, 12, 2, 2)
building("iso_house_b", 9, 13, 2, 2)
building("iso_house_c", 2, 18, 2, 2)
building("iso_house_d", 12, 19, 2, 2)
building("iso_house_a", 18, 18, 2, 2)
building("iso_house_c", 26, 18, 2, 2)
building("iso_house_b", 8, 24, 2, 2)
building("iso_house_d", 2, 26, 2, 2)
building("iso_house_c", 20, 26, 2, 2)
building("iso_house_a", 38, 22, 2, 2)
building("iso_house_d", 43, 25, 2, 2)
BLD.append(("iso_gate", 43, 0, 3, 1))      # the middle cell (44, 0) is the way out to the forest

# ------------------------------------------------------------------ plaza + village props
put_obj("iso_well", 23, 9)
put_obj("iso_questboard", 24, 4)
for xy in [(18, 6), (28, 6), (18, 13), (28, 13), (29, 9), (17, 10)]:
    put_obj("iso_lamp", *xy)
for x in (20, 22, 26):
    put_obj("iso_stall", x, 14)
put_obj("iso_barrels", 27, 15)
put_obj("iso_crate", 19, 15)
put_obj("iso_bench", 21, 12)
put_obj("iso_bench", 26, 12)
put_obj("iso_signpost", 30, 8)
put_obj("iso_signpost", 45, 3)
put_obj("iso_signpost", 7, 9)
put_obj("iso_crate", 10, 6)
put_obj("iso_barrels", 7, 6)
put_obj("iso_cart", 39, 13)
put_obj("iso_barrels", 38, 14) if free(38, 14) else None
put_obj("iso_crate", 35, 10)
# fences along the north edge either side of the gate, and around the farm plots
for x in range(36, 43):
    put_obj("iso_fence", x, 1)
for x in (41, 42, 46):
    put_obj("iso_fence", x, 1)
for x in range(26, 31):
    put_obj("iso_fence", x, 31)
for y in range(29, 31):
    put_obj("iso_fence_b", 25, y)
for x in range(37, 46):
    put_obj("iso_fence", x, 31)
# farms: haystacks, carts
for xy in [(27, 30), (29, 29), (28, 32), (39, 29), (41, 30), (43, 29), (14, 31), (16, 33)]:
    put_obj("iso_haystack", *xy)
put_obj("iso_cart", 30, 32)
put_obj("iso_cart", 15, 29)
put_obj("iso_crate", 4, 23)
put_obj("iso_barrels", 13, 17)
put_obj("iso_bench", 5, 16)
for xy in [(4, 15), (13, 22), (21, 21), (27, 21), (11, 27), (23, 29), (40, 25), (46, 27)]:
    put_obj("iso_lamp", *xy) if rnd.random() < 0.5 else put_obj("iso_crate", *xy)

# ------------------------------------------------------------------ trees and nature
# keep the gate and its posts clear of the border forest (reserved, back to grass after the tree pass)
GATE_CLEAR = [(x, y) for x in range(41, 48) for y in (0, 1, 2) if G[y][x] in ".,"]
for x, y in GATE_CLEAR:
    G[y][x] = "x"
for x in range(W_):
    for y in range(H_):
        edge = x == 0 or y == 0 or x == W_ - 1 or y == H_ - 1
        band = x <= 1 or y <= 1 or x >= W_ - 2 or y >= H_ - 2
        if G[y][x] not in ".,":
            continue
        if edge or (band and rnd.random() < 0.6):
            G[y][x] = "R" if rnd.random() < 0.08 else "T"
for x, y in GATE_CLEAR:
    G[y][x] = "."
NATURE = ["iso_bush"] * 6 + ["iso_young_tree"] * 4 + ["iso_fir"] * 3 + ["iso_rock"] * 2 + \
         ["iso_fern"] * 3 + ["iso_stump", "iso_mushrooms", "iso_log", "iso_deadtree"]
for _ in range(95):
    x, y = rnd.randrange(2, W_ - 2), rnd.randrange(2, H_ - 2)
    # keep the plaza / road edges and doorways open: skip cells next to roads or buildings
    near = any(G[yy][xx] in "dpWb~B" for yy in range(max(0, y - 1), min(H_, y + 2))
               for xx in range(max(0, x - 1), min(W_, x + 2)))
    if not near:
        put_obj(rnd.choice(NATURE), x, y)
# a little ruin and a campfire spot on the east bank
put_obj("iso_ruin_arch", 44, 18)
put_obj("iso_campfire", 42, 19)
put_obj("iso_log", 43, 20)

# ------------------------------------------------------------------ people (field sprites)
PEOPLE += [("moa", 24, 6), ("dowin", 26, 8), ("torben", 35, 13), ("mina", 10, 9), ("villager_a", 21, 15)]
START = (23, 11)


# ------------------------------------------------------------------ outputs
def layout_text():
    lines = ["; mornhill BIG proposal (dot session) — row = gy, column = gx. Letters: see mornhill_big.py",
             f"; size {W_} x {H_}. Copy into Tools/build_maps.py (main) if adopted."]
    lines += ["".join(r) for r in G]
    lines += ["", "; buildings: art gx0 gy0 w d   (gx0, gy0 = back cell; footprint cells are W in the grid)"]
    lines += [f"{a} {x} {y} {w} {d}" for a, x, y, w, d in BLD]
    lines += ["", "; objects (1 cell): art gx gy"]
    lines += [f"{a} {x} {y}" for a, x, y in OBJ]
    lines += ["", "; npcs: name gx gy (art npc_<name>)"]
    lines += [f"{n} {x} {y}" for n, x, y in PEOPLE]
    lines += ["", f"; start {START[0]} {START[1]}"]
    return "\n".join(lines) + "\n"


def render(s=2):
    import iso_tiles, village, forest, field_chars, npc_field
    from iso_preview import variant_index
    import numpy as np
    art = {}
    art.update(iso_tiles.tiles())
    art.update(village.tiles()); art.update(village.buildings()); art.update(village.props())
    art.update(forest.tiles()); art.update(forest.props())
    art["iso_campfire"] = forest.campfire_frames()[0]
    from iso_props import props as old_props
    art.update(old_props())
    hero = field_chars.heroine()[0][1][0]
    draws = []
    flat = {".": "iso_grass", ",": "iso_grass_flower", "d": "iso_dirt", "p": "iso_plaza", "W": "iso_plaza",
            "T": "iso_grass", "R": "iso_grass", "~": "iso_water", "B": "iso_bridge", "b": "iso_bridge_stone"}
    for gy in range(H_):
        for gx in range(W_):
            c = G[gy][gx]
            base = flat[c]
            if c == "W":   # under a building: paving next to the plaza, grass elsewhere
                base = "iso_plaza" if any(G[yy][xx] == "p" for yy in range(max(0, gy - 1), min(H_, gy + 2))
                                          for xx in range(max(0, gx - 1), min(W_, gx + 2))) else "iso_grass"
            vs = [v for v in (base, base + "_b", base + "_c") if v in art]
            sx, sy = (gx - gy) * 16, (gx + gy) * 8
            lift = -3 if c == "~" else 0
            draws.append((-1, gx + gy, art[vs[variant_index(gx, gy, len(vs))]], sx - 16, sy - 8 - lift))
            if c in "TR":
                im = art["iso_tree" if c == "T" else "iso_tree_red"]
                draws.append((0, gx + gy, im, sx - im.shape[1] // 2, sy + 4 - im.shape[0]))
    for a, x0, y0, w, d in BLD:
        im = art[a]
        X, Y = (x0 + w - y0 - d) * 16, (x0 + w + y0 + d - 1) * 8
        draws.append((0, x0 + w + y0 + d - 2, im, X - im.shape[1] // 2, Y - im.shape[0]))
    for a, x, y in OBJ:
        im = art[a]
        sx, sy = (x - y) * 16, (x + y) * 8
        draws.append((0, x + y, im, sx - im.shape[1] // 2, sy + 4 - im.shape[0]))
    for n, x, y in PEOPLE:
        im = npc_field.tags(n)[0][1][0]
        sx, sy = (x - y) * 16, (x + y) * 8
        draws.append((0, x + y + 0.5, im, sx - im.shape[1] // 2, sy + 1 - im.shape[0]))
    sx, sy = (START[0] - START[1]) * 16, (START[0] + START[1]) * 8
    draws.append((0, sum(START) + 0.5, hero, sx - 16, sy + 1 - 32))
    xs = [d[3] for d in draws] + [d[3] + d[2].shape[1] for d in draws]
    ys = [d[4] for d in draws] + [d[4] + d[2].shape[0] for d in draws]
    ox, oy = -min(xs) + 6, -min(ys) + 6
    can = Image.new("RGBA", (max(xs) - min(xs) + 12, max(ys) - min(ys) + 12), (35, 44, 78, 255))
    for layer, depth, im, x, y in sorted(draws, key=lambda d: (d[0], d[1])):
        can.alpha_composite(to_rgba(im), (x + ox, y + oy))
    return can.resize((can.width * s, can.height * s), Image.NEAREST)


def main():
    os.makedirs(os.path.join(PREVIEWS, "field"), exist_ok=True)
    p = os.path.join(PREVIEWS, "field", "mornhill_big_layout.txt")
    open(p, "w", encoding="utf-8").write(layout_text())
    img = render(2)
    q = os.path.join(PREVIEWS, "field", "mornhill_big.png")
    img.save(q)
    print(p); print(q, img.size, "buildings", len(BLD), "objects", len(OBJ), "people", len(PEOPLE))


if __name__ == "__main__":
    main()
