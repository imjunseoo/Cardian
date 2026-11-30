"""The mural room's paintings (main 2026-11-28, story 07 11-3): four murals and the carriers in the lower corner,
drawn flat in Python, then bent onto the ruin's stone walls. Review copies in ArtSource/ch3/, not in Assets.

They are OVERLAYS laid over the room's wall tiles (iso_wall_stone_l / _r stay as they are):
  iso_mural_1  west wall (gx 0), centred on gy 2 -> covers wall tiles gy 1-3   people cut things into a stone leaf
  iso_mural_2  west wall, centred on gy 6 -> gy 5-7                            the stone leaf map, torn, the tear left bare
  iso_mural_3  north wall (gy 0), centred on gx 2 -> gx 1-3                     the white swallows the city; three leaves raised
  iso_mural_4  north wall, centred on gx 6 -> gx 5-7                            the three leaves set down; pale faces, one navy coat
  iso_mural_carriers  west wall, gy 8 only (1 tile), the lower corner            small eared carriers with packs, carrying leaves
Placing (all of them, the same as PlaceWall does for the centre tile): canvas centre (pivot Center) at
ToScreen(gx, gy) + (0, 24), sorted just above the wall tiles. Murals: 64x64; carriers: 32x48 (= one wall tile).
The panels cover a window if the wall tile under them has one -> the mural room should have no windows.
Colours: the Cardian 40 only (like the walls). Paint faded except the navy coat in mural 4 (story: its colour
alone did not fade).
Run: python ArtSource/src/ch3/ch3_murals.py [--no-build]"""
from ch3_kit import *

# wall face geometry measured from iso_wall_stone_l / _r (32x48): first face row per column, face height
L_TOP = lambda x: 9 - x // 2          # x 0..15
R_TOP = lambda x: 5 + (x - 16) // 2   # x 16..31
L_FACE, R_FACE = 39, 36
SIDE = {  # plaster, stain, frame line, frame light, figure ink
    "l": dict(base="5", stain="4", line="3", hi="6", ink="2"),
    "r": dict(base="6", stain="5", line="4", hi="7", ink="3"),
}
FW, FH = 48, 36            # flat size (u along the wall, v down from the face top)
PANEL = (1, 4, 46, 30)     # u0, v0, u1, v1 of the painted panel (frame included)


def bend(flat, side, tiles=3):
    """flat (FH x FW) -> overlay. Left: 64x64, u 0..47 = front tile .. back tile. Right: 64x64, u 0..47 =
    back tile .. front tile (always left to right on screen). tiles=1: one 32x48 tile."""
    if tiles == 1:
        out = blank(32, 48)
        for u in range(16):
            x = u if side == "l" else 16 + u
            top = L_TOP(x) if side == "l" else R_TOP(x)
            for v in range(min(flat.shape[0], L_FACE if side == "l" else R_FACE)):
                if flat[v, u] >= 0:
                    out[top + v, x] = flat[v, u]
        return out
    out = blank(64, 64)
    for u in range(FW):
        if side == "l":
            k, x = u // 16, u % 16
            X, top = u, L_TOP(x) + (16, 8, 0)[k]
            face = L_FACE
        else:
            k, x = u // 16, 16 + u % 16
            X, top = u + 16, R_TOP(x) + (0, 8, 16)[k]
            face = R_FACE
        for v in range(min(FH, face)):
            if flat[v, u] >= 0:
                out[top + v, X] = flat[v, u]
    return out


# ------------------------------------------------------------------ flat painting helpers
def panel(side, seed=0, box=PANEL):
    """plaster panel with a carved frame and the band of old letters under it"""
    c = SIDE[side]
    f = blank(FW, FH)
    u0, v0, u1, v1 = box
    f[v0:v1 + 1, u0:u1 + 1] = K[c["line"]]
    f[v0 + 1:v1, u0 + 1:u1] = K[c["hi"]]
    f[v0 + 2:v1, u0 + 2:u1] = K[c["base"]]
    for v in range(v0 + 2, v1):                                    # stains, flaking
        for u in range(u0 + 2, u1):
            r = h(u, v, seed) % 100
            if r < 7 or (r < 12 and (v + u) % 5 == 0):
                f[v, u] = K[c["stain"]]
    # the band: a strip of old letters under the panel
    bv = v1 + 2
    f[bv - 1:bv + 3, u0:u1 + 1] = K[c["line"]]
    f[bv:bv + 2, u0 + 1:u1] = K[c["base"]]
    for u in range(u0 + 2, u1 - 1):
        r = h(u, 7, seed + 1) % 6
        if r < 3:
            f[bv + (r == 2), u] = K[c["ink"]]
        if r == 0 and u + 1 < u1:
            f[bv, u + 1] = K[c["ink"]]
    return f


def stamp(f, art, u, v, pal):
    """ASCII art onto the flat; pal maps art chars -> keys ('.' = skip)"""
    rows = [r.strip() for r in art.strip("\n").split("\n") if r.strip()]
    for yy, row in enumerate(rows):
        for xx, ch in enumerate(row):
            if ch != "." and ch in pal:
                if 0 <= v + yy < f.shape[0] and 0 <= u + xx < f.shape[1]:
                    f[v + yy, u + xx] = K[pal[ch]]


PERSON = """
.H.
.H.
BBB
BBB
.B.
B.B
B.B
"""
PERSON_UP = """
B.B
BHB
.H.
BBB
.B.
B.B
B.B
"""
PERSON_HAMMER = """
...hh
.H.B.
.HB..
BBB..
BBB..
.B...
B.B..
B.B..
"""
PERSON_COAT = """
.H.
.H.
BBB
BBB
BBB
BBB
B.B
"""
GOBLIN = """
H.H..
HHH..
.BBP.
.BBP.
.B.B.
"""


def lens(f, cx, cy, rx, ry, outline, fill, rot=0.0, rib=None):
    """a stone leaf: pointed at both ends (two circles' lens), lying along rot degrees; rib = midrib key"""
    H_, W_ = f.shape
    X, Y = grid(W_, H_)
    a = math.radians(rot)
    t = (X - cx) * math.cos(a) + (Y - cy) * math.sin(a)
    s = -(X - cx) * math.sin(a) + (Y - cy) * math.cos(a)
    R = (rx * rx + ry * ry) / (2 * ry)
    d = R - ry
    m = (np.hypot(t, s - d) <= R) & (np.hypot(t, s + d) <= R)
    f[m] = K[fill]
    if rib:
        f[m & (np.abs(s) < 0.5) & (np.abs(t) < rx - 1.5)] = K[rib]
    f[m & dilate(~m, 1, diag=False)] = K[outline]
    return m


# ------------------------------------------------------------------ the four murals
ICONS = {
    "sword": ("""
..e..
..e..
..e..
.ggg.
..i..
""", None),
    "wheel": ("""
.ggg.
g.g.g
ggigg
g.g.g
.ggg.
""", None),
    "bird": ("""
q...q
.q.q.
..q..
""", None),
    "tree": ("""
.qq.
qppq
.qq.
.i..
""", None),
    "star": ("""
..h..
.hhh.
hhnhh
.hhh.
..h..
""", None),
}


def mural_1(side="l"):
    """people cut things into a stone leaf: sword, wheel, bird, tree, star - and the cut things come alive"""
    c = SIDE[side]
    f = panel(side, 11)
    lens(f, 24, 22.5, 11.5, 4.6, c["line"], "d", rib="c")         # the stone leaf, lying, being cut
    for u in range(17, 31, 3):
        f[21, u] = K["e"]; f[23, u + 1] = K["e"]
    pal = {"H": "t", "B": "i", "h": "e"}
    stamp(f, PERSON_HAMMER, 5, 18, pal)
    stamp(f, PERSON, 10, 19, {"H": "t", "B": "j"})
    stamp(f, PERSON_UP, 37, 19, {"H": "t", "B": "i"})
    for (name, (u, v)) in zip(("sword", "wheel", "bird", "tree", "star"), ((9, 9), (16, 7), (24, 9), (30, 7), (37, 9))):
        art = ICONS[name][0]
        stamp(f, art, u, v, {k: k for k in "egiqphn"})
    for u, v in ((14, 13), (22, 14), (28, 13), (35, 14)):           # little lines: they rise, alive
        f[v, u] = K["h"]; f[v - 1, u + 1] = K["h"]
    return f


def mural_2(side="l"):
    """a great stone leaf with mountains, a river, a city; its edge torn, and the tear left unpainted"""
    c = SIDE[side]
    f = panel(side, 23)
    H_, W_ = f.shape
    leaf_m = lens(f, 24, 17, 21.0, 10.5, c["line"], "e")
    X, Y = grid(W_, H_)
    # mountains (back, left), a river winding to the front, a city on its bank
    for (mx, my, mw) in ((12, 14, 6), (18, 12, 7), (25, 15, 5)):
        tri = (Y >= my) & (Y <= my + mw) & (np.abs(X - mx) <= (Y - my) * 1.0) & leaf_m
        f[tri] = K["4"]
        f[tri & (X < mx)] = K["5"]
        f[(Y >= my) & (Y <= my + 1) & (np.abs(X - mx) <= 1) & leaf_m] = K["W"]
    for i, u in enumerate(range(8, 38)):
        v = int(round(20 + 2.2 * math.sin(u / 3.2)))
        for vv in (v, v + 1):
            if leaf_m[vv, u]:
                f[vv, u] = K["q"] if vv == v else K["p"]
    city = """
    .k..k.k..
    kjk.jjjk.
    jjj.jijj.
    ijijjjiji
    """
    stamp(f, city, 15, 20, {"k": "k", "j": "j", "i": "i"})
    # the tear: a jagged rip into the right edge; inside it bare plaster, unpainted (lighter, no stains)
    rip = poly(W_, H_, [(44, 10), (37, 12), (39, 15), (33, 17), (38, 19), (35, 22), (44, 24)])
    gap = rip & leaf_m
    f[gap] = K[c["hi"]]
    edge = dilate(gap, 1, diag=False) & leaf_m & ~gap
    f[edge] = K[c["line"]]
    return f


def mural_3(side="r"):
    """the white swallows the city; people are wiped out face first; a few raise three great stone leaves"""
    c = SIDE[side]
    f = panel(side, 31)
    H_, W_ = f.shape
    X, Y = grid(W_, H_)
    # the city (left), then the white coming over it from the left: a wave front with fingers reaching in
    city = """
    ......3.......3...
    ..3..333..3..333..
    .333.333.333.333.3
    .333.333.333.33333
    333333333333333333
    3333.333333.333333
    333333333333333333
    """
    stamp(f, city, 3, 15, {"3": c["ink"]})
    for v, u in ((16, 9), (17, 10), (18, 9), (19, 11), (20, 8)):
        f[v, u] = K["h"] if (u + v) % 2 else K["n"]                  # a few lit windows still
    front = 7.5 + 2.0 * np.sin(Y / 1.7) + (29 - Y) * 0.12
    white = (X - 3 < front) & (Y >= 6) & (Y <= 29) & (X >= 3)
    for v, u0, ln in ((9, 9, 6), (13, 10, 4), (21, 9, 5), (25, 10, 7)):       # fingers
        white[v, u0:u0 + ln] = True
    white &= (X <= 44)
    f[white] = K["W"]
    f[white & ~shift(white, -1, 0)] = K["7"]
    # people wiped face first: white heads, fading bodies
    for u, k in ((22, "4"), (26, "4")):
        stamp(f, PERSON, u, 19, {"H": "W", "B": k})
    # three raising the three leaves
    for i, u in enumerate((29, 34, 39)):
        stamp(f, PERSON_UP, u, 19, {"H": "t", "B": "i"})
        lens(f, u + 1.5, 15.5 - (i % 2), 3.6, 1.8, c["line"], "d")
    return f


def mural_4(side="r"):
    """the three leaves set down apart: under the red tree, a bell tower on a lake, white walls.
    beside each, people with pale faces - one wears a long coat, the only colour that never faded (navy)"""
    c = SIDE[side]
    f = panel(side, 41)
    H_, W_ = f.shape
    X, Y = grid(W_, H_)
    for u in (16, 31):                                             # dividers
        f[6:29, u] = K[c["line"]]
    # 1 - the red tree, a leaf at its roots, the coat beside it
    can = ellipse(W_, H_, (8.5, 11.5), 5.0, 3.4)
    f[can] = K["l"]
    f[can & ~shift(can, 1, 1)] = K["k"]
    f[can & ~shift(can, -1, -1)] = K["m"]
    f[14:22, 8] = K["i"]; f[21, 7] = K["i"]; f[21, 9] = K["i"]
    lens(f, 8.5, 23.5, 3.0, 1.4, c["line"], "d")
    stamp(f, PERSON_COAT, 12, 20, {"H": "7", "B": "a"})
    f[22:26, 13] = K["b"]                                          # the coat's lit fold
    # 2 - the bell tower standing in a lake
    f[8:22, 21:25] = K["4"]; f[8:22, 21] = K["5"]
    for v, half in ((5, 0), (6, 1), (7, 2)):
        f[v, 23 - half:23 + half + 1] = K["3"]
    f[10, 22:24] = K["h"]
    for v in (22, 24, 26):
        for u in range(18, 30):
            if (u + v) % 4 != 0:
                f[v, u] = K["q"] if v != 24 else K["p"]
    lens(f, 23, 19.5, 2.6, 1.2, c["line"], "d")
    stamp(f, PERSON, 27, 17, {"H": "7", "B": "4"})
    # 3 - white walls with crenels, a leaf before them
    wall = """
    W.W.W.W.W.W
    WWWWWWWWWWW
    W77W77W77WW
    WWWWWWWWWWW
    W7WWWW7WWWW
    WWWWWWWWWWW
    """
    stamp(f, wall, 33, 10, {"W": "W", "7": "7"})
    f[16, 33:44] = K["7"]
    lens(f, 38, 21.5, 3.0, 1.4, c["line"], "d")
    stamp(f, PERSON, 41, 19, {"H": "7", "B": "4"})
    return f


def carriers():
    """the lower corner of the west wall, gy 8: one tile. small figures with packs, pointed ears, carrying leaves"""
    c = SIDE["l"]
    f = blank(16, L_FACE)
    box = (0, 24, 15, 34)
    u0, v0, u1, v1 = box
    f[v0:v1 + 1, u0:u1 + 1] = K[c["line"]]
    f[v0 + 1:v1, u0 + 1:u1] = K[c["base"]]
    for v in range(v0 + 1, v1):
        for u in range(u0 + 1, u1):
            if h(u, v, 5) % 100 < 8:
                f[v, u] = K[c["stain"]]
    for i, u in enumerate((1, 6, 11)):
        stamp(f, GOBLIN, u, 28, {"H": "q", "B": "p", "P": "g"})
        lens(f, u + 1.5, 26.5, 1.8, 1.0, c["line"], "d")
    f[v1 - 1, u0 + 1:u1] = K[c["stain"]]
    return f


MURALS = {"iso_mural_1": (mural_1, "l"), "iso_mural_2": (mural_2, "l"), "iso_mural_3": (mural_3, "r"), "iso_mural_4": (mural_4, "r")}


def build_all(build=True):
    out = {}
    for n, (fn, side) in MURALS.items():
        out[n] = (fn(side), bend(fn(side), side))
    cf = carriers()
    out["iso_mural_carriers"] = (cf, bend(cf, "l", tiles=1))
    if build:
        for n, (_, ov) in out.items():
            a = Asset(f"{OUT3}/{n}.aseprite", ov.shape[1], ov.shape[0], ["mural"])
            a.add({"mural": ov})
            export(a, "ch3", previews=False)
    return out


if __name__ == "__main__":
    build_all("--no-build" not in sys.argv)
    print("ok - review sheets: python ArtSource/src/ch3/ch3_preview.py")
