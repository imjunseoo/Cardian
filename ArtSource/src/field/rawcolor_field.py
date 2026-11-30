"""Field environment in the scrabling colours (2026-11-27, user via main: after the in-game comparison of the
40-colour swap and the raw scrabling tiles, "원본 색 쪽").

What it does
  Repaints our own field art from the Cardian 40 into the colours of scrabling "32x32 Pixel Isometric Tiles"
  (= the Apollo palette, ArtSource/palette/scrabling_apollo.gpl) with hand tables per material (below).
  Source = the Cardian-40 files in Backups/field_before_rawcolor_20261127/Assets_Art_Field/, output =
  Assets/Art/Field/ (same names), so it can be re-run. Aseprite opens each file and repaints its cels in place:
  layers, frames, durations, tags and slices stay as they were; the sprite palette becomes scrabling_apollo.gpl.
  The scrabling ground tiles, the grass blocks + iso_cliff_top/_b (borderless grass on BANK earth), the 7 small
  props and iso_stump_axe are built by scrabling_swap.py --raw — order: this script, then that one
  (it reads BANK and the backup).

Which files (JOBS below)
  nature   trees, mushrooms, haystack, woodpile, rubble, stepping stone, campfire, ruins, colonnade, cliff faces,
           back-edge lines, waterfalls, bridges: every colour is mapped (a colour no table covers falls back to
           the nearest scrabling colour and is printed).
  made     man-made props (fence, crate, lamp, cart, stall, well ...): only their plants (and the well's water)
           are mapped; wood / brass / cloth stay Cardian like the buildings next to them.
  kept     buildings, interior (home_*, iso_floor_*, iso_wall_*), the top-down trial set (top_*), trace_hat.
Run: python ArtSource/src/field/rawcolor_field.py [--no-build] [--only name,name] [--preview | --preview-only]"""
import os, sys, json, subprocess
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from px import ROOT, RGB, KEYS, ASEPRITE, TMP

SRC_DIR = os.path.join(ROOT, "Backups", "field_before_rawcolor_20261127", "Assets_Art_Field")
OUT_DIR = os.path.join(ROOT, "Assets", "Art", "Field")
GPL = os.path.join(ROOT, "ArtSource", "palette", "scrabling_apollo.gpl")


def _apollo():
    out = {}
    for ln in open(GPL, encoding="utf-8"):
        p = ln.split()
        if len(p) >= 5 and all(v.isdigit() for v in p[:3]):
            out[p[3]] = p[4]
    return out


AP = _apollo()                                   # "grey3" -> "#202e37"
GREY = [AP[f"grey{i}"] for i in range(10)]
BLUE = [AP[f"blue{i}"] for i in range(6)]
GREEN = [AP[f"green{i}"] for i in range(6)]
BROWN = [AP[f"brown{i}"] for i in range(6)]
ORANGE = [AP[f"orange{i}"] for i in range(6)]
RED = [AP[f"red{i}"] for i in range(6)]
PURPLE = [AP[f"purple{i}"] for i in range(6)]

# ------------------------------------------------------------------ hand tables: Cardian key -> scrabling colour
INK = {"0": GREY[1], "1": GREY[2]}
# leaves / grass / moss: teal -> scrabling greens, one step for one step (the inverse of the 40-colour swap)
FOLIAGE = {"o": GREEN[0], "p": GREEN[1], "q": GREEN[2], "r": GREEN[3], "w": GREEN[4], "x": GREEN[5],
           "y": GREEN[2], "z": GREEN[3]}
# bark / roots / dry wood: purple-brown + skin tones -> scrabling's purple-browns
BARK = {"2": ORANGE[0], "3": BROWN[0], "v": BROWN[1], "u": BROWN[2], "t": BROWN[3], "s": BROWN[4]}
# cut wood, brass, rust -> scrabling's oranges
WOOD = {"i": ORANGE[1], "j": ORANGE[2], "g": ORANGE[3], "h": ORANGE[4], "n": ORANGE[5]}
# earth of the cliffs -> scrabling's dirt side (the earth under its grass blocks)
EARTH = {"0": GREY[1], "1": RED[0], "2": ORANGE[0], "3": BROWN[0], "4": ORANGE[1], "5": ORANGE[2], "v": BROWN[1],
         "i": ORANGE[1]}
# lavender stone -> scrabling's grey-green stone, same lightness (the path / plaza / rocks are this grey)
STONE = {"0": GREY[1], "1": GREY[2], "2": GREY[3], "3": GREY[4], "4": GREY[5], "5": GREY[6], "6": GREY[7],
         "7": GREY[8], "v": BROWN[0], "u": BROWN[1]}
# dead wood: weathered grey
DEADWOOD = {"1": GREY[2], "2": GREY[3], "3": GREY[4], "4": GREY[5], "v": BROWN[1]}
WATER = {"a": BLUE[0], "b": BLUE[1], "c": BLUE[2], "A": BLUE[3], "B": BLUE[4], "C": BLUE[5],
         "7": GREY[8], "f": GREY[8], "W": GREY[9]}
SILVER = {"d": GREY[6], "e": GREY[8], "f": GREY[9], "W": GREY[9]}
# autumn leaves (tree_red) and flowers
FIRE = {"h": ORANGE[4], "n": ORANGE[5], "m": RED[5], "l": RED[3], "k": RED[2], "9": PURPLE[5], "8": BROWN[4]}
REDLEAF = {"k": RED[2], "l": RED[3], "m": RED[4], "n": ORANGE[5], "u": RED[4], "t": RED[5]}
FLOWER = {"9": PURPLE[4], "8": PURPLE[5]}
HAY = {"2": ORANGE[0], "i": ORANGE[1], "j": ORANGE[2], "g": ORANGE[3], "h": ORANGE[4], "n": ORANGE[5],
       "s": BROWN[4], "u": BROWN[2], "W": GREY[9]}
NAVY = {"a": BLUE[0], "b": BLUE[1], "c": BLUE[2]}
KEEP_RUNES = {"A": None, "B": None, "C": None}    # the cyan runes of the old colonnade stay (story glow)


def M(*tables):
    out = {}
    for t in tables:
        out.update(t)
    return out


BANK = M(EARTH, FOLIAGE)                           # cliffs: earth in layers under a grass lip

# building roofs / walls (2026-11-30): teal roof ramp o p q r w -> slate blue / moss green / red, lavender stone 3-7 -> grey
ROOF_SLATE = {"o": BLUE[0], "p": BLUE[1], "q": BLUE[2], "r": BLUE[3], "w": BLUE[4]}
ROOF_MOSS = {"o": GREEN[0], "p": GREEN[1], "q": GREEN[2], "r": GREEN[3], "w": GREEN[4]}
ROOF_RED = {"o": RED[1], "p": RED[2], "q": RED[3], "r": RED[4], "w": RED[5]}
WALL_STONE = {"3": GREY[4], "4": GREY[5], "5": GREY[6], "6": GREY[7], "7": GREY[8]}
CHIMNEY = {"4": GREY[5], "5": GREY[6], "6": GREY[7]}

NATURE, MADE = "nature", "made"
JOBS = {
    # trees
    "iso_tree": (NATURE, M(INK, BARK, WOOD, FOLIAGE, NAVY)),
    "iso_tree_red": (NATURE, M(INK, BARK, WOOD, REDLEAF, FOLIAGE, NAVY)),
    "iso_fir": (NATURE, M(INK, BARK, FOLIAGE)),
    "iso_young_tree": (NATURE, M(INK, BARK, FOLIAGE, FLOWER, NAVY, {"4": BROWN[0], "5": BROWN[1]})),
    "iso_deadtree": (NATURE, M(INK, DEADWOOD, FOLIAGE, NAVY)),
    # small nature props (bush, fern, flowerbush, rock, rock_big, log, stump come from scrabling_swap --raw)
    "iso_mushrooms": (NATURE, M(INK, STONE, FOLIAGE, {"g": ORANGE[3], "t": BROWN[4], "W": GREY[9], "v": BROWN[1],
                                                       "u": BROWN[2]})),
    "iso_haystack": (NATURE, M(INK, HAY, FOLIAGE)),
    "iso_woodpile": (NATURE, M(INK, WOOD, {"1": RED[0], "2": ORANGE[0]})),
    # (iso_stump_axe = the scrabling stump + the axe: scrabling_swap.py --raw)
    "iso_rubble": (NATURE, M(INK, STONE, FOLIAGE, KEEP_RUNES)),
    "iso_stepping_stone": (NATURE, M(INK, STONE, FOLIAGE)),
    "iso_campfire": (NATURE, M(INK, STONE, BARK, FIRE, {"i": ORANGE[1], "j": ORANGE[2]})),
    # ruins and the old colonnade (stone + moss; the cyan runes A/B/C stay)
    **{n: (NATURE, M(INK, STONE, FOLIAGE, SILVER, {"t": BROWN[3], "i": ORANGE[1], "g": ORANGE[3], "a": BLUE[0],
                                                    "c": BLUE[2], "b": BLUE[1], "9": PURPLE[4]}, KEEP_RUNES))
       for n in ("iso_pillar", "iso_ruin_arch", "iso_ruin_blocks", "iso_ruin_pillar", "iso_col_arch",
                 "iso_col_arch_b", "iso_col_pillar", "iso_col_pillar_broken", "iso_colonnade_floor",
                 "iso_colonnade_floor_b", "iso_colonnade_floor_broken")},
    # cliffs, back edges, water, bridges
    # (iso_cliff_top / _b and the grass blocks are put together by scrabling_swap.py --raw from BANK, see banks())
    **{n: (NATURE, BANK) for n in ("iso_cliff", "iso_cliff_face", "iso_cliff_face_b", "iso_cliff_face_c")},
    "iso_edge_back_l": (NATURE, FOLIAGE), "iso_edge_back_r": (NATURE, FOLIAGE),
    "iso_edge_back_stone_l": (NATURE, STONE), "iso_edge_back_stone_r": (NATURE, STONE),
    "iso_waterfall": (NATURE, WATER), "iso_waterfall_b": (NATURE, WATER),
    "iso_bridge": (NATURE, M(WOOD, {"1": RED[0]})),
    "iso_bridge_stone": (NATURE, M(INK, STONE, FOLIAGE)), "iso_bridge_stone_b": (NATURE, M(INK, STONE, FOLIAGE)),
    # man-made: plants (and the well's water) only
    **{n: (MADE, FOLIAGE) for n in ("iso_barrels", "iso_bench", "iso_cart", "iso_cart_logs", "iso_chest",
                                    "iso_crate", "iso_fence", "iso_fence_b", "iso_gate", "iso_gate_b", "iso_lamp",
                                    "iso_questboard", "iso_signpost", "iso_stall", "iso_well_dry")},
    "iso_well": (MADE, M(FOLIAGE, {"a": BLUE[0], "b": BLUE[1], "c": BLUE[2], "B": BLUE[4]})),
    # buildings (user 2026-11-30 "맞춰야지"): the last teal roofs and lavender stone walls in the field take the
    # field's colours; timber, plaster, doors, windows, brass keep the Cardian 40 like the other buildings
    "iso_house_b": (MADE, M(ROOF_RED, WALL_STONE)),
    "iso_house_c": (MADE, WALL_STONE), "iso_house_c_b": (MADE, WALL_STONE),
    "iso_mill": (MADE, M(WALL_STONE, NAVY)), "iso_mill_b": (MADE, M(WALL_STONE, NAVY)),
    "iso_woodcutter_hut": (MADE, M(ROOF_MOSS, CHIMNEY)), "iso_woodcutter_hut_b": (MADE, M(ROOF_MOSS, CHIMNEY)),
    "iso_guild": (MADE, M(ROOF_SLATE, {"a": BLUE[0]})),
}


# ------------------------------------------------------------------ colour maps
def hx(rgb):
    return "#%02x%02x%02x" % tuple(rgb)


def rgb_of(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def nearest(rgb):
    """nearest scrabling colour (redmean distance) — only for colours no table covers."""
    r1, g1, b1 = rgb

    def d(h):
        r2, g2, b2 = rgb_of(h)
        rm = (r1 + r2) / 2
        return (2 + rm / 256) * (r1 - r2) ** 2 + 4 * (g1 - g2) ** 2 + (2 + (255 - rm) / 256) * (b1 - b2) ** 2
    return min(AP.values(), key=d)


def colour_map(name, used):
    """used: set of Cardian keys in the file -> {"#cardian": "#apollo"}, plus the keys that fell back."""
    kind, table = JOBS[name]
    out, fell = {}, []
    for k in used:
        c = hx(RGB[KEYS.index(k)])
        if k in table:
            if table[k] is not None:          # None = keep this colour
                out[c] = table[k]
        elif kind == NATURE:
            out[c] = nearest(RGB[KEYS.index(k)])
            fell.append(f"{k}->{out[c]}")
    return out, fell


def used_keys(path):
    import verify
    meta, sheet = verify.inspect(path)
    lut = {tuple(c): KEYS[i] for i, c in enumerate(RGB)}
    a = sheet[sheet[..., 3] > 0]
    keys, other = set(), set()
    for p in {tuple(int(v) for v in q[:3]) for q in a}:
        (keys.add(lut[p]) if p in lut else other.add(hx(p)))
    return keys, other


LUA = r"""
local jobs = dofile(%s)
local pc = app.pixelColor
for _, job in ipairs(jobs) do
  local spr = app.open(job.src)
  for _, cel in ipairs(spr.cels) do
    local img = cel.image:clone()
    for it in img:pixels() do
      local v = it()
      local a = pc.rgbaA(v)
      if a > 0 then
        local key = string.format("%%02x%%02x%%02x", pc.rgbaR(v), pc.rgbaG(v), pc.rgbaB(v))
        local to = job.map[key]
        if to then it(pc.rgba(to[1], to[2], to[3], a)) end
      end
    end
    cel.image = img
  end
  if job.pal then spr:setPalette(Palette{ fromFile = %s }) end
  spr:saveAs(job.dst)
  spr:close()
end
"""


def repaint(jobs):
    """jobs: [(src, dst, {"#from": "#to"}, set_palette)] -> one Aseprite batch run (palette = scrabling_apollo.gpl
    for nature files; man-made props keep the Cardian palette since most of their colours stay)."""
    tmp = os.path.join(TMP, "_rawcolor")
    os.makedirs(tmp, exist_ok=True)
    rows = []
    for s, d, m, pal in jobs:
        mp = ", ".join(f'["{a[1:]}"] = {{{", ".join(str(v) for v in rgb_of(b))}}}' for a, b in m.items())
        rows.append(f'{{ src = {json.dumps(s.replace(os.sep, "/"))}, dst = {json.dumps(d.replace(os.sep, "/"))}, '
                    f'map = {{ {mp} }}, pal = {"true" if pal else "false"} }}')
    data = os.path.join(tmp, "jobs.lua")
    with open(data, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("return {\n" + ",\n".join(rows) + "\n}\n")
    lua = os.path.join(tmp, "repaint.lua")
    with open(lua, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(LUA % (json.dumps(data.replace(os.sep, "/")), json.dumps(GPL.replace(os.sep, "/"))))
    r = subprocess.run([ASEPRITE, "-b", "--script", lua], capture_output=True, text=True)
    if r.returncode != 0:
        raise RuntimeError(f"aseprite failed: {r.stdout}\n{r.stderr}")


def main(build=True, only=None):
    jobs, report = [], {}
    for n in JOBS:
        if only and n not in only:
            continue
        src = os.path.join(SRC_DIR, f"{n}.aseprite")
        keys, other = used_keys(src)
        m, fell = colour_map(n, keys)
        report[n] = (JOBS[n][0], len(m), fell, sorted(other))
        if m:                                  # a man-made prop with no plant colours is not touched at all
            jobs.append((src, os.path.join(OUT_DIR, f"{n}.aseprite"), m, JOBS[n][0] == NATURE))
    if build:
        repaint(jobs)
    for n, (kind, nm, fell, other) in report.items():
        print(f"{n:28s} {kind:6s} {nm:2d} colours", ("fallback " + " ".join(fell)) if fell else "",
              ("NOT CARDIAN " + " ".join(other)) if other else "")


# ------------------------------------------------------------------ preview (not game data): a village and a forest
# '.' grass  ',' flowers  '=' path  'd' dirt  'p' plaza  '~' water  'B' wood bridge  'S' stone bridge
# 'k' bank one step up (hh 2: iso_cliff_top)  'K' two steps up (hh 4: cliff_top over a face)
VILLAGE = ["kkkkkkkkkkkkk~~kkkk",
           "kkkkkkkkkkkkk~~kkkk",
           "...,...d.....~~....",
           ".......d.....~~..,.",
           "ddddddddddddd~~dddd",
           "...d.........~~....",
           ".pppppp..,...~~....",
           ".pppppp......~~....",
           ".pppppp...d..~~..,.",
           ".pppppp...dddBBdddd",
           "..........d..~~....",
           "..,.......d..~~....",
           "..........d..~~....",
           ".....,....d..~~...."]
VILLAGE_OBJ = [("iso_fir", 1, 0), ("iso_tree", 4, 1), ("iso_young_tree", 7, 0), ("iso_tree", 10, 1), ("iso_bush", 12, 1),
               ("iso_tree", 16, 0), ("iso_fir", 18, 1), ("iso_house_a", 3, 3), ("iso_house_b", 11, 3),
               ("iso_fence", 15, 2), ("iso_fence", 16, 2), ("iso_fence_b", 17, 2), ("iso_haystack", 16, 3),
               ("iso_lamp", 2, 5), ("iso_lamp", 8, 5), ("iso_signpost", 9, 5), ("iso_well", 3, 8),
               ("iso_stall", 1, 7), ("iso_stall", 5, 9), ("iso_barrels", 6, 6), ("iso_crate", 0, 9),
               ("iso_bench", 7, 8), ("iso_flowerbush", 8, 10), ("iso_bush", 0, 11), ("iso_tree", 2, 12),
               ("iso_rock", 5, 12), ("iso_young_tree", 8, 13), ("iso_cart", 12, 7), ("iso_flowerbush", 16, 6),
               ("iso_tree_red", 17, 7), ("iso_bush", 15, 11), ("iso_tree", 18, 12), ("iso_stump", 12, 12),
               ("iso_questboard", 11, 6), ("iso_house_d", 18, 5)]
FOREST = ["KKKKKKKkkkkkkk...",
          "KKKKKKKkkkkkkk...",
          "kkkkkkkkk........",
          "kkkkkkkk.........",
          ".........====....",
          "...,.....=.......",
          "....SS...=...~~~.",
          "~~~~SS~~~=..~~~~~",
          "......====...~~~.",
          "......=..........",
          "..====,....,.....",
          "..=..............",
          "..=......,.......",
          "..=..............",
          "..=.............."]
FOREST_OBJ = [("iso_fir", 0, 0), ("iso_tree", 2, 1), ("iso_fir", 4, 0), ("iso_deadtree", 6, 1), ("iso_tree", 8, 0),
              ("iso_fir", 10, 1), ("iso_tree_red", 12, 0), ("iso_young_tree", 1, 3), ("iso_mushrooms", 3, 2),
              ("iso_tree", 5, 3), ("iso_fern", 7, 2), ("iso_ruin_pillar", 11, 2), ("iso_pillar", 13, 3),
              ("iso_ruin_blocks", 15, 4), ("iso_tree", 16, 1), ("iso_bush", 2, 5), ("iso_rock_big", 6, 4),
              ("iso_fern", 1, 6), ("iso_log", 8, 6), ("iso_stump_axe", 11, 5), ("iso_woodpile", 12, 6),
              ("iso_stump", 10, 7), ("iso_campfire", 14, 9), ("iso_flowerbush", 11, 9), ("iso_rubble", 8, 9),
              ("iso_ruin_arch", 4, 9), ("iso_fir", 0, 9), ("iso_tree", 1, 12), ("iso_mushrooms", 4, 12),
              ("iso_bush", 6, 13), ("iso_young_tree", 8, 12), ("iso_rock", 10, 11), ("iso_deadtree", 13, 12),
              ("iso_fir", 15, 13), ("iso_tree", 16, 10), ("iso_fern", 12, 14), ("iso_stepping_stone", 15, 8),
              ("iso_log", 5, 14)]


def _frame0(folder, name, cache):
    import verify
    import numpy as np
    from PIL import Image
    key = (folder, name)
    if key not in cache:
        meta, sheet = verify.inspect(os.path.join(folder, f"{name}.aseprite"))
        fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
        cache[key] = Image.fromarray(np.ascontiguousarray(sheet[:fh, :fw]))
    return cache[key]


def scene(rows, objs, folder, cache):
    """IsoField's placement: block 32x32, top-left = cell centre - (16, 8) - lift; water 3 px lower; props stand
    bottom-centre on cell centre + 3; banks: hh 2 = cliff_top lifted 16, hh 4 = cliff_top at 32 over a face at 16;
    back edges (iso_edge_back_l / _r) where the cell behind is a step lower."""
    from PIL import Image
    H, W = len(rows), len(rows[0])

    def hh(x, y):
        if not (0 <= x < W and 0 <= y < H):
            return 0
        return {"k": 2, "K": 4}.get(rows[y][x], 0)
    art = lambda n: _frame0(folder, n, cache)
    flat = {".": ["iso_grass", "iso_grass_b", "iso_grass_c"], ",": ["iso_grass_flower"], "=": ["iso_path", "iso_path_b"],
            "d": ["iso_dirt", "iso_dirt_b"], "p": ["iso_plaza", "iso_plaza_b"], "~": ["iso_water"],
            "B": ["iso_bridge"], "S": ["iso_bridge_stone"]}
    tops, faces = ["iso_cliff_top", "iso_cliff_top_b"], ["iso_cliff_face", "iso_cliff_face_b", "iso_cliff_face_c"]
    draws = []
    for gy, row in enumerate(rows):
        for gx, c in enumerate(row):
            vh = (((gx * 73856093) ^ (gy * 19349663)) >> 3) & 0x7fffffff
            sx, sy = (gx - gy) * 16, (gx + gy) * 8
            d = gx + gy
            if c in "kK":
                lift = hh(gx, gy) * 8
                if lift == 32:
                    draws.append((1, d, 0, art(faces[vh % 3]), sx - 16, sy - 8 - 16))
                draws.append((1, d, 1, art(tops[vh % 2]), sx - 16, sy - 8 - lift))
                for nx, ny, n in ((gx - 1, gy, "iso_edge_back_l"), (gx, gy - 1, "iso_edge_back_r")):
                    if hh(gx, gy) - hh(nx, ny) >= 2:
                        draws.append((1, d, 2, art(n), sx - 16, sy - 8 - lift - 4))
                continue
            names = flat[c]
            nm = names[(gx + gy) % len(names)] if c == "p" else names[vh % len(names)]
            draws.append((0, d, 0, art(nm), sx - 16, sy - 8 + (3 if c == "~" else 0)))
    for nm, gx, gy in objs:
        im = art(nm)
        sx, sy = (gx - gy) * 16, (gx + gy) * 8
        draws.append((1, gx + gy, 3, im, sx - im.width // 2, sy + 3 + 1 - im.height - hh(gx, gy) * 8))
    xs = [d[4] for d in draws] + [d[4] + d[3].width for d in draws]
    ys = [d[5] for d in draws] + [d[5] + d[3].height for d in draws]
    ox, oy = -min(xs) + 4, -min(ys) + 4
    can = Image.new("RGBA", (max(xs) - min(xs) + 8, max(ys) - min(ys) + 8), (35, 44, 78, 255))
    for layer, depth, sub, im, x, y in sorted(draws, key=lambda d: (d[0], d[1], d[2])):
        can.alpha_composite(im, (x + ox, y + oy))
    return can


def preview(s=2):
    """before (the Cardian-40 backup) | after (Assets/Art/Field), village over forest."""
    from PIL import Image, ImageDraw, ImageFont
    cache = {}
    cells = [[scene(r, o, f, cache) for f in (SRC_DIR, OUT_DIR)] for r, o in ((VILLAGE, VILLAGE_OBJ), (FOREST, FOREST_OBJ))]
    cw = max(c.width for row in cells for c in row)
    top, gap = 16, 8
    hs = [max(c.height for c in row) + top for row in cells]
    can = Image.new("RGBA", ((cw * 2 + gap) * s, sum(hs) * s), (20, 20, 30, 255))
    try:
        f = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 18)
    except Exception:
        f = ImageFont.load_default()
    d = ImageDraw.Draw(can)
    y = 0
    for ri, row in enumerate(cells):
        for k, im in enumerate(row):
            x = k * (cw + gap) * s
            d.text((x + 8, y + 2), ("마을", "숲")[ri] + " · " + ("전 (40색)", "후 (scrabling 원본 색)")[k],
                   fill=(230, 230, 230), font=f)
            can.paste(im.resize((im.width * s, im.height * s), Image.NEAREST), (x, y + top * s))
        y += hs[ri] * s
    out = os.path.join(ROOT, "ArtSource", "previews", "field", "scrabling", "rawcolor_village_forest.png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    can.save(out)
    return out


if __name__ == "__main__":
    only = None
    if "--only" in sys.argv:
        only = set(sys.argv[sys.argv.index("--only") + 1].split(","))
    if "--preview-only" not in sys.argv:
        main("--no-build" not in sys.argv, only)
    if "--preview" in sys.argv or "--preview-only" in sys.argv:
        print("preview:", preview())
