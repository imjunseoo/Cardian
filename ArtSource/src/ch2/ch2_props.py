"""Chapter 2 terrain and props (request C) — first pass, drawn in Python (home.py's Iso boxes + rig.py), no PixelLab.
All in Assets/Art/Field/, 1 frame.
  tiles (32x32 iso block, layer `tile`):  iso_colonnade_floor / _b / _broken
  1-cell props (layer `prop`, canvas bottom centre = the foot, like iso_crate):
      iso_col_pillar, iso_col_pillar_broken, iso_rubble, iso_woodpile, iso_stump_axe, iso_stepping_stone,
      iso_trace_hat
  buildings (layer `prop`, canvas bottom centre = the FRONT corner of the footprint, like iso_house_a):
      iso_col_arch (2x1 along gx) / iso_col_arch_b (1x2 along gy), iso_woodcutter_hut (2x2, door on +gx) /
      iso_woodcutter_hut_b (door on +gy), iso_goblin_hut (2x2, opening towards +gx)
Run: python ArtSource/src/ch2/ch2_props.py [--no-build]"""
from rig import *
import home
from home import Iso, done, shade, _side_key
from iso_tiles import block_mask
from village import iso_uv, _h

ST = {"top": "6", "front": "5", "side": "5"}          # old colonnade stone (the +gx face is shaded by Iso)
ST_D = {"top": "5", "front": "4", "side": "4"}


# ------------------------------------------------------------------ colonnade floor tiles
MOSS = {"a": [(6, 8, "q"), (7, 8, "p"), (16, 1, "q"), (22, 11, "y"), (23, 11, "q"), (15, 14, "p")],
        "b": [(10, 5, "q"), (11, 5, "y"), (25, 8, "p"), (16, 15, "q"), (18, 3, "p"), (4, 8, "q")],
        "broken": [(8, 7, "q"), (9, 7, "y"), (14, 12, "q"), (20, 3, "p")]}


def col_floor(variant):
    top, side = block_mask(16)
    img = blank(32, 32)
    for y in range(32):
        for x in range(32):
            if top[y, x]:
                u, v = iso_uv(x, y)
                joint = u < 0.07 or v < 0.07
                if variant in ("a", "broken"):
                    joint |= abs(u - 0.5) < 0.04
                else:
                    joint |= abs(v - 0.5) < 0.04
                k = "4" if joint else ("6" if _h(x, y, 31) % 23 == 0 else ("4" if _h(x, y, 37) % 37 == 0 else "5"))
                if variant == "broken":
                    if u + v > 1.30 and u > 0.52:                      # a corner slab has fallen in
                        k = "2" if _h(x, y, 5) % 3 else "3"
                        if _h(x, y, 7) % 9 == 0:
                            k = "5"
                    elif abs((u - 0.15) - (v - 0.2) * 0.8 - 0.1) < 0.035 and 0.15 < v < 0.75:   # a long crack
                        k = "3"
                img[y, x] = K[k]
            elif side[y, x]:
                edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
                img[y, x] = K[_side_key("stone", side[y, x] == 1, y - edge, x)]
    for x, y, k in MOSS[variant]:
        if top[y, x]:
            img[y, x] = K[k]
    return img


# ------------------------------------------------------------------ helpers
def prop_done(iso, key="1"):
    """1-cell prop: crop to the art, bottom row = its lowest pixel, centred on the cell centre column"""
    img, fx, fy = iso.finish(key)
    ys, xs = np.where(img >= 0)
    half = max(fx - xs.min(), xs.max() + 1 - fx)
    return img[ys.min():ys.max() + 1, fx - half:fx + half].copy()


RUNE = ["B.B", ".B.", "B.B", "...", "BBB", ".B.", ".B.", "...", "B..", "BB.", "B..", "...", ".B.", "B.B", ".B."]


def flute(lo, runes=None, z0=0):
    def f(p, z):
        k = "4" if int((p - lo) * 1.0) % 2 == 1 else "5"
        if runes is not None:
            c = int(p - lo) - 2
            r = int(z0 + len(runes) * 1.0 - (z - 12))
            if 0 <= c < 3 and 0 <= r < len(runes) and runes[r][c] == "B":
                return "B"
        if _h(int(p * 3), int(z), 11) % 29 == 0:
            k = "6"
        return k
    return f


def moss_on(img, pts):
    for x, y, k in pts:
        if 0 <= y < img.shape[0] and 0 <= x < img.shape[1] and img[y, x] >= 0:
            img[y, x] = K[k]
    return img


def pillar():
    s = Iso(1, 1, zmax=56)
    s.box(2.5, 13.5, 2.5, 13.5, 0, 3, ST)
    s.box(3.5, 12.5, 3.5, 12.5, 3, 5, ST_D)
    s.box(4.5, 11.5, 4.5, 11.5, 5, 40, {"top": "6", "front": flute(4.5, RUNE), "side": flute(4.5)})
    s.box(3.5, 12.5, 3.5, 12.5, 40, 42, ST_D)
    s.box(2.5, 13.5, 2.5, 13.5, 42, 45, ST)
    img = prop_done(s)
    h, w = img.shape
    return moss_on(img, [(w // 2 - 9, h - 6, "q"), (w // 2 - 8, h - 6, "y"), (w // 2 - 8, h - 7, "q"), (w // 2 + 6, h - 4, "p"),
                         (w // 2 - 3, 3, "q"), (w // 2 - 2, 3, "y"), (w // 2 + 4, 5, "q")])


def pillar_broken():
    s = Iso(1, 1, zmax=40)
    s.box(2.5, 13.5, 2.5, 13.5, 0, 3, ST)
    s.box(3.5, 12.5, 3.5, 12.5, 3, 5, ST_D)
    s.box(4.5, 11.5, 4.5, 11.5, 5, 15, {"top": "6", "front": flute(4.5, RUNE[8:], -4), "side": flute(4.5)})
    s.box(4.5, 8, 4.5, 8, 15, 23, {"top": "6", "front": flute(4.5), "side": flute(4.5)})        # jagged stump
    s.box(8, 11.5, 4.5, 8, 15, 18, {"top": "5", "front": flute(4.5), "side": flute(4.5)})
    s.box(4.5, 8, 8, 11.5, 15, 20, {"top": "6", "front": flute(4.5), "side": flute(4.5)})
    s.box(11.5, 15, 10, 13.5, 0, 3, ST)                                                         # a fallen drum piece
    s.box(1, 4, 11.5, 14.5, 0, 2, ST_D)
    img = prop_done(s)
    h, w = img.shape
    return moss_on(img, [(w // 2 - 6, h - 12, "q"), (w // 2 - 5, h - 12, "y"), (w // 2 + 2, h - 20, "q"), (w // 2 - 9, h - 4, "p")])


def arch(rot=False):
    s = Iso(2, 1, rot, zmax=64)
    fl = {"top": "6", "front": flute(1.5), "side": flute(5)}
    for a0 in (1.5, 24.5):
        s.box(a0 - 1, a0 + 7, 4, 12, 0, 3, ST)
        s.box(a0, a0 + 6, 5, 11, 3, 36, fl)
        s.box(a0 - 1, a0 + 7, 4, 12, 36, 39, ST)
    for a0, a1, z0 in ((7.5, 10.5, 31), (21.5, 24.5, 31), (10.5, 13.5, 35), (18.5, 21.5, 35)):   # stepped arch stones
        s.box(a0, a1, 5, 11, z0, 39, ST_D)

    def lintel(p, z):
        if 12 <= p < 20 and 41 <= z < 45 and (int(p) + int(z)) % 2 == 0:
            return "B"
        return "4" if (int(p) % 8 == 0) else "5"
    s.box(0.5, 19, 4.5, 11.5, 39, 47, {"top": "6", "front": lintel, "side": "5"})
    s.box(19, 31.5, 4.5, 11.5, 39, 44, {"top": "5", "front": lintel, "side": "5"})               # the far end has crumbled
    s.box(3, 9, 5.5, 10.5, 47, 50, ST)
    img = done(s)
    h, w = img.shape
    return moss_on(img, [(w // 2 - 20, 6, "q"), (w // 2 - 19, 6, "y"), (w // 2 - 4, 12, "q"), (w // 2 + 10, 18, "y"),
                         (w // 2 + 11, 18, "q")] if not rot else [(w // 2 + 18, 6, "q"), (w // 2 + 17, 6, "y"), (w // 2 + 2, 12, "q")])


def rubble():
    s = Iso(1, 1, zmax=16)
    s.box(2, 9, 3, 9, 0, 5, ST)
    s.box(8, 14, 2, 7, 0, 3, ST_D)
    s.box(9, 14, 8, 13, 0, 6, {"top": "6", "front": flute(9, RUNE[4:7], -9), "side": "5"})
    s.box(3, 8, 10, 14, 0, 3, ST_D)
    s.box(5, 8, 5, 8, 5, 8, ST)
    img = prop_done(s)
    h, w = img.shape
    return moss_on(img, [(w // 2 - 8, h - 6, "q"), (w // 2 - 7, h - 6, "y"), (w // 2 + 3, h - 9, "q"), (w // 2, h - 2, "p")])


# ------------------------------------------------------------------ the woodcutter's hut
def logs(p, z):
    m = int(z) % 4
    return "g" if m == 3 else ("i" if m == 0 else "j")


def hut(rot=False):
    s = Iso(2, 2, rot, zmax=64)

    def front(a, z):                                  # the wall with the window
        if 12 <= a < 20 and 8 <= z < 16:
            if a < 13 or a >= 19 or z < 9 or z >= 15 or 15.5 <= a < 16.5:
                return "i"
            return "c" if (a < 15 and z > 12) else "2"
        if a < 5 or a >= 27:                          # log ends at the corners
            return "h" if int(z) % 4 in (1, 2) else "i"
        return logs(a, z)

    def side(b, z):                                   # the wall with the door
        if 11 <= b < 21 and z < 17:
            if b < 12 or b >= 20 or z >= 16:
                return "g"
            if 18 <= b < 19 and 7 <= z < 9:
                return "h"
            return "i" if int(b) % 3 == 0 else "j"
        if b < 5 or b >= 27:
            return "h" if int(z) % 4 in (1, 2) else "i"
        return logs(b, z)
    s.box(20, 25, 5, 10, 0, 44, {"top": "3", "front": "5", "side": "5"})                         # stone chimney
    s.box(19.5, 25.5, 4.5, 10.5, 44, 46, ST)
    s.box(3, 29, 3, 29, 0, 20, {"top": "2", "front": front, "side": side})

    def shingle(k):
        return "o" if k % 4 == 3 else ("q" if k % 4 == 1 else "p")
    for k in range(15):                                                                           # pitched roof, ridge along gx
        col = shingle(k)

        def gable(b, z, k=k):
            return "j" if int(b) % 3 else "i"
        s.box(1, 31, 1 + k, 31 - k, 20 + k, 21 + k, {"top": col, "front": col, "side": gable})
    s.box(0.5, 31.5, 15, 17, 35, 36, {"top": "r", "front": "q", "side": "g"})
    s.box(6, 12, 30, 32, 0, 6, {"top": "g", "front": logs, "side": "h"})                         # a chopping bench by the wall
    img = done(s)
    h, w = img.shape
    return moss_on(img, [(8, h - 30, "y"), (9, h - 30, "z"), (9, h - 31, "y"), (20, h - 38, "z"), (21, h - 38, "y")] if not rot else [])


def woodpile():
    s = Iso(1, 1, zmax=24)

    def ends(b, z):
        cb, cz = (b - 4) % 3, z % 3
        return "h" if (1 <= cb < 2 and 1 <= cz < 2) else ("g" if (cb + cz) % 2 < 1.2 else "i")

    def length(a, z):
        return "i" if int(z) % 3 == 0 else ("g" if _h(int(a), int(z), 3) % 11 == 0 else "j")

    def top(a, b):
        return "i" if int(b - 4) % 3 == 0 else ("h" if _h(int(a), int(b), 5) % 13 == 0 else "g")
    s.box(2, 14, 4, 13, 0, 9, {"top": top, "front": length, "side": ends})
    s.box(3, 13, 5.5, 11.5, 9, 12, {"top": top, "front": length, "side": ends})
    for a0 in (1, 14):                                                                              # stakes holding the stack
        s.box(a0, a0 + 1, 12.5, 13.5, 0, 12, {"top": "g", "front": "i", "side": "i"})
    return prop_done(s)


AXE = """
    ..........0i0
    .........0jg0
    ........0jg0.
    .......0jg0..
    ......0jg0...
    ..000.0g0....
    .0ffe0j0.....
    0feed10......
    .0ed10.......
    ..010........
"""


def stump_axe():
    """the existing iso_stump (same bark and moss as the forest's stumps) with an axe driven into its top"""
    from ch2_sheets import load
    from pl_import import to_index
    st = to_index(load("Field/iso_stump.aseprite")[3][0])
    axe = parse(AXE)
    h, w = st.shape
    img = blank(w + 8, h + 7)
    blit(img, st, 4, 7)
    top = int(np.where((st >= 0).any(1))[0].min()) + 7          # the cut face
    blit(img, axe, (w + 8) // 2 - 4, top - 5)
    return img


def stepping_stone():
    s = Iso(1, 1, zmax=8)

    def top(a, b):
        r = math.hypot((a - 8) / 5.6, (b - 8) / 5.0)
        if r > 1:
            return None
        if r > 0.86:
            return "5"
        return "7" if _h(int(a), int(b), 3) % 17 == 0 else "6"

    s.box(2, 14, 3, 13, 0, 2, {"top": lambda a, b: ("4" if top(a, b) else None), "front": lambda p, z: None,
                                 "side": lambda p, z: None})                                       # its thickness
    s.box(2, 14, 3, 13, 2, 4, {"top": top, "front": lambda p, z: None, "side": lambda p, z: None})
    img = prop_done(s, "2")
    h, w = img.shape
    return moss_on(img, [(w // 2 - 6, h // 2, "q"), (w // 2 - 5, h // 2, "y"), (w // 2 + 3, h // 2 - 2, "q")])


HAT = """
    ....00000....
    ..00hnnhg00..
    .0hhnnnhhgg0.
    0gkllllllkgg0
    0hhnnnnhhggg0
    .00ghhhhggi00
    ...0000000...
"""


def trace_hat():
    return parse(HAT)


# ------------------------------------------------------------------ goblin hut (2x2)
def goblin_hut():
    Wc, Hc = 64, 62
    img = blank(Wc, Hc)
    c = (32.0, 44.0)                     # centre of the 2x2 footprint; the front corner is 16 px lower (row 60)
    rx, ry = 22.0, 11.0
    apex = (32.0, 7.0)
    cone = poly(Wc, Hc, [apex, (c[0] - rx, c[1]), (c[0] + rx, c[1])]) | (ellipse(Wc, Hc, c, rx, ry) & (np.mgrid[0:Hc, 0:Wc][0] >= int(c[1])))
    X, Y = np.mgrid[0:Hc, 0:Wc][1] + 0.5, np.mgrid[0:Hc, 0:Wc][0] + 0.5
    ang = np.degrees(np.arctan2(X - apex[0], Y - apex[1]))          # 0 = straight down, - left, + right
    img[cone] = K["i"]
    img[cone & (ang < -8)] = K["j"]
    img[cone & (ang < -20)] = K["g"]
    img[cone & (ang > 14)] = K["2"]
    stick = cone & ((np.floor((ang + 60) / 5.0) % 2) == 0) & (((X.astype(int) * 3 + Y.astype(int)) % 5) != 0)
    for src, dst in (("g", "j"), ("j", "i"), ("i", "2"), ("2", "1")):
        img[stick & (img == K[src])] = K[dst] if False else img[stick & (img == K[src])]
    dark = {K["g"]: K["j"], K["j"]: K["i"], K["i"]: K["2"], K["2"]: K["1"]}
    snap = img.copy()
    for a_, b_ in dark.items():
        img[stick & (snap == a_)] = b_
    # hides lashed over the sticks
    for (hx, hy, hrx, hry, ramp) in ((22, 34, 7, 8, "2v" + "ut"), (37, 27, 6, 6, "2v" + "uu"), (27, 47, 8, 4, "2v" + "ut")):
        m = ellipse(Wc, Hc, (hx, hy), hrx, hry, rot=20) & cone
        paint(img, m, ramp, lit=1, dark=1)
        for k in range(3):
            put(img, hx - 3 + k * 3, hy - hry + 2, "7")           # stitches
    # the opening (towards +gx = screen right / down)
    door = ellipse(Wc, Hc, (42.5, 45.0), 5.5, 8.5) & (np.mgrid[0:Hc, 0:Wc][0] < 53)
    door &= cone
    paint(img, door, "0112", lit=0, dark=0)
    for y in range(37, 53):                                          # a hide flap pulled aside
        put(img, 36, y, "u") if door[y, 37] else None
    # gear charm over the opening, bone ties, moss
    g = gear(Wc, Hc, (42.5, 31.5), 2.0, 3.6, 7, phase=0.3)
    paint(img, g, "igh" + "n", lit=0, dark=1)
    put(img, 42, 31, "0")
    for sx, sy, ex, ey in ((30, 9, 26, 2), (33, 9, 36, 1), (32, 8, 31, 0)):   # stick ends crossing at the top
        for x, y in pts_line(sx, sy, ex, ey):
            put(img, x, y, "j"); put(img, x + 1, y, "i")
    for x, y, k in ((14, 46, "q"), (15, 46, "y"), (15, 47, "z"), (13, 47, "q"), (18, 50, "y"), (19, 50, "q"), (24, 22, "y"),
                    (25, 22, "z"), (47, 40, "q")):
        if cone[y, x]:
            put(img, x, y, k)
    for x, k in ((12, "5"), (13, "4"), (22, "5"), (23, "6"), (24, "4"), (50, "4"), (51, "5")):       # stones round the foot
        ys = np.where(cone[:, x])[0]
        put(img, x, int(ys.max()), k); put(img, x, int(ys.max()) - 1, k)
    return outline(img, "0")


# ------------------------------------------------------------------ build
TILES = {"iso_colonnade_floor": lambda: col_floor("a"), "iso_colonnade_floor_b": lambda: col_floor("b"),
         "iso_colonnade_floor_broken": lambda: col_floor("broken")}
PROPS = {"iso_col_pillar": pillar, "iso_col_pillar_broken": pillar_broken, "iso_col_arch": arch,
         "iso_col_arch_b": lambda: arch(True), "iso_rubble": rubble, "iso_woodcutter_hut": hut,
         "iso_woodcutter_hut_b": lambda: hut(True), "iso_woodpile": woodpile, "iso_stump_axe": stump_axe,
         "iso_stepping_stone": stepping_stone, "iso_trace_hat": trace_hat, "iso_goblin_hut": goblin_hut}


def main(build=True):
    out = {}
    for name, fn in list(TILES.items()) + list(PROPS.items()):
        img = fn()
        out[name] = img
        a = Asset(f"Assets/Art/Field/{name}.aseprite", img.shape[1], img.shape[0], ["tile" if name in TILES else "prop"],
                  preview_bg=(90, 170, 148))
        a.add(img)
        export(a, "ch2", build=build, s=3)
    return out


if __name__ == "__main__":
    out = main("--no-build" not in sys.argv)
    names = list(out)
    print({n: out[n].shape[::-1] for n in names})
    from ch2_sheets import board
    R = lambda n: to_rgba(out[n])
    print(board([[R(n) for n in names[:8]], [R(n) for n in names[8:]]], os.path.join(PREV, "_dbg_props.png"), s=3,
                bg=(90, 170, 148)))
