"""Shaped tower loot (main 2026-12-07, user: "유실물이 전부 정사각형 모양이라 돌리는 기능의 의미가 없어. 다양한 블록
모양의 유실물을 추가해야 할 것 같아."). Hand-drawn in Python (no PixelLab, no pack art), Cardian palette, in the
grain of ui_loot: a chunky shaded object with an ink outline, light from the top left.
One bag cell = 32 px. Each picture's canvas = the shape's bounding box (cells x 32); every cell that is NOT part of
the shape is fully transparent, and the object fills its cells (the game turns the sprite by 90 degrees).
  loot_spear 1x3   X / X / X          a broken spear
  loot_bone 2x2    XX / X.            a beast's jawbone
  loot_sickle 2x3  XX / X. / X.       a rusty sickle
  loot_pickaxe 3x3 XXX / .X. / .X.    a pickaxe
  loot_chain 3x2   .XX / XX.          a heap of iron chain
  loot_antler 3x2  X.X / XXX          a pair of antlers
  loot_bow 2x3     XX / X. / XX       an old bow, its string snapped
Out: Assets/Art/UI/loot_shapes/<id>.aseprite — one file per piece (canvas = its box, layer `icon`, 1 frame), because
ui_loot.aseprite is a 32x32 file split by layers. Look sheet: ArtSource/previews/items/loot_shapes.png.
Run: python ArtSource/src/items/loot_shapes.py [--no-build]"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
for d in ("../ch2", "../../tools"):
    sys.path.insert(0, os.path.join(HERE, d))
from ch2_kit import *
from rig import capsule, ellipse, poly, paint, shift
from PIL import ImageDraw

C = 32
SHAPES = {"loot_spear": ["X", "X", "X"], "loot_bone": ["XX", "X."], "loot_sickle": ["XX", "X.", "X."],
          "loot_pickaxe": ["XXX", ".X.", ".X."], "loot_chain": [".XX", "XX."], "loot_antler": ["X.X", "XXX"],
          "loot_bow": ["XX", "X.", "XX"]}
STEEL = "0def"; IRON = "04de"; WOOD = "0ijg"; BRASS = "0igh"; BONE = "0567"; HORN = "0igh"


def cells(rows):
    return [(x, y) for y, r in enumerate(rows) for x, ch in enumerate(r) if ch == "X"]


def mask_of(rows):
    m = np.zeros((len(rows) * C, len(rows[0]) * C), bool)
    for x, y in cells(rows):
        m[y * C:(y + 1) * C, x * C:(x + 1) * C] = True
    return m


def new(name):
    rows = SHAPES[name]
    return blank(len(rows[0]) * C, len(rows) * C)


def P(img, x, y, key):
    put(img, int(round(x)), int(round(y)), key)


def bar(img, pts, radii, ramp, lit=1, dark=1):
    """a tapering bent rod through pts (one radius per point), painted as one shape"""
    h, w = img.shape
    m = np.zeros((h, w), bool)
    for (a, b), (r0, r1) in zip(zip(pts, pts[1:]), zip(radii, radii[1:])):
        m |= capsule(w, h, a, b, r0, r1)
    paint(img, m, ramp, lit=lit, dark=dark)
    return m


def arc_pts(c, rx, ry, a0, a1, n=14):
    return [(c[0] + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), c[1] + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


def rust(img, pts, keys="ji"):
    for i, (x, y) in enumerate(pts):
        if get(img, x, y) not in ".0":
            put(img, x, y, keys[i % len(keys)])


# ------------------------------------------------------------------ the seven
def spear():
    img = new("loot_spear"); h, w = img.shape
    bar(img, [(16, 34), (16, 82)], [3.8, 3.8], WOOD)                              # shaft
    for y in (46, 47, 62, 63):                                                     # worn grip bands
        for x in range(12, 21):
            if get(img, x, y) not in ".0":
                put(img, x, y, "v" if y % 2 else "u")
    paint(img, poly(w, h, [(12.5, 80), (19.5, 80), (20, 86), (17.5, 84), (16.5, 91), (15, 85), (12.5, 89)]), WOOD, lit=1, dark=0)   # snapped end
    P(img, 16, 88, "h"); P(img, 14, 85, "h")
    paint(img, poly(w, h, [(16, 2), (24.5, 22), (19.5, 31), (12.5, 31), (7.5, 22)]), STEEL, lit=2, dark=2)                # head
    for y in range(6, 29):                                                         # the ridge down its middle
        P(img, 16, y, "W" if y < 18 else "e"); P(img, 17, y, "d")
    rust(img, [(11, 21), (20, 17), (13, 26), (21, 24), (19, 12)])
    paint(img, poly(w, h, [(11, 31), (21, 31), (20.5, 39), (11.5, 39)]), BRASS, lit=1, dark=1)                            # socket
    paint(img, poly(w, h, [(19, 36), (27, 40), (25, 58), (22, 52), (20, 60), (18.5, 44)]), "0klm", lit=1, dark=1)       # torn pennant
    P(img, 23, 46, "k"); P(img, 21, 50, "k")
    return img


def bone():
    """a jawbone: the tooth row along the top two cells, the ramus going down the left cell"""
    img = new("loot_bone"); h, w = img.shape
    m = poly(w, h, [(4, 12), (10, 9), (50, 12), (60, 16), (61, 22), (54, 27), (30, 26), (26, 30), (25, 46), (28, 55),
                    (24, 61), (17, 58), (12, 61), (5, 56), (8, 46), (6, 30), (3, 20)])
    paint(img, m, BONE, lit=2, dark=2)
    paint(img, ellipse(w, h, (9.5, 56.5), 4.6, 3.8), BONE, lit=1, dark=1)          # the joint knobs
    paint(img, ellipse(w, h, (21.5, 57.5), 4.4, 3.6), BONE, lit=1, dark=1)
    for i, x in enumerate(range(12, 56, 6)):                                       # teeth
        ht = (9, 8, 7, 7, 6, 6, 5, 9)[i]
        paint(img, poly(w, h, [(x, 13), (x + 5.4, 13), (x + 4.4, 13 - ht), (x + 1.0, 13 - ht)]), "0" + "67W", lit=1, dark=0)
    for x, y in ((20, 20), (34, 19), (46, 21), (14, 36), (16, 48)):                # pits and cracks
        P(img, x, y, "4"); P(img, x + 1, y + 1, "4")
    for i in range(7):
        P(img, 30 + i, 22 - (i % 2), "4")
    paint(img, ellipse(w, h, (15, 26), 3.4, 2.6), "0234", lit=0, dark=0)           # the nerve hole
    return img


def sickle():
    img = new("loot_sickle"); h, w = img.shape
    bar(img, [(15, 40), (16, 90)], [4.2, 4.8], WOOD)                               # handle
    for y in range(58, 82, 4):                                                     # leather wrap
        for x in range(9, 23):
            if get(img, x, y) not in ".0":
                put(img, x, y, "v"); put(img, x, y + 1, "u") if get(img, x, y + 1) not in ".0" else None
    paint(img, ellipse(w, h, (16, 91), 5.6, 3.2), WOOD, lit=1, dark=1)             # butt
    pts = arc_pts((35, 37), 23, 27, 178, 346, 18)                                  # the blade: a hook over the top
    radii = [6.4 - 5.6 * (i / 18.0) ** 1.8 for i in range(19)]
    m = bar(img, pts, radii, IRON, lit=1, dark=2)
    inner = m & ~shift(m, 0, -2) & ~np.isin(img, [K["0"]])                         # the ground edge on the inside of the hook
    img[inner & (np.mgrid[0:h, 0:w][0] > 8)] = K["f"]
    rust(img, [(13, 30), (18, 16), (27, 10), (38, 9), (48, 12), (55, 19), (22, 12), (44, 10), (12, 24)])
    paint(img, poly(w, h, [(9, 37), (22, 37), (22, 45), (9, 45)]), BRASS, lit=1, dark=1)   # ferrule
    P(img, 15, 39, "n")
    return img


def pickaxe():
    img = new("loot_pickaxe"); h, w = img.shape
    bar(img, [(48, 18), (48, 90)], [4.6, 5.0], WOOD)                               # handle down the middle column
    for y in (40, 41, 70, 71):
        for x in range(42, 55):
            if get(img, x, y) not in ".0":
                put(img, x, y, "i")
    paint(img, ellipse(w, h, (48, 91), 6.2, 3.4), WOOD, lit=1, dark=1)
    pts = arc_pts((48, 30), 45, 21, 187, 353, 20)                                  # the head: a long double pick
    radii = [0.8 + 5.2 * math.sin(math.pi * i / 20.0) ** 0.6 for i in range(21)]
    bar(img, pts, radii, IRON, lit=2, dark=2)
    paint(img, poly(w, h, [(40, 5), (56, 5), (57, 22), (39, 22)]), IRON, lit=2, dark=2)      # the eye
    paint(img, poly(w, h, [(44, 8), (52, 8), (52, 14), (44, 14)]), WOOD, lit=1, dark=0)      # handle end + wedge
    P(img, 48, 10, "h"); P(img, 48, 11, "h")
    rust(img, [(10, 22), (20, 15), (30, 12), (66, 12), (78, 16), (88, 23), (42, 18), (55, 17), (25, 17), (72, 19)])
    return img


def chain():
    img = new("loot_chain"); h, w = img.shape
    path = [(88, 12), (76, 18), (62, 12), (50, 19), (44, 30), (52, 40), (40, 48), (27, 42), (16, 50), (8, 44)]
    for i, (x, y) in enumerate(path):                                              # links, alternately flat and edge-on
        if i % 2 == 0:
            m = ellipse(w, h, (x, y), 8.6, 6.2, rot=(-20 if i % 4 else 20)) & ~ellipse(w, h, (x, y), 4.6, 2.4, rot=(-20 if i % 4 else 20))
        else:
            m = ellipse(w, h, (x, y), 7.4, 3.2, rot=(35 if i % 4 == 1 else -35))
        paint(img, m, IRON, lit=1, dark=1)
    for cx, cy in ((70, 8), (58, 22), (36, 38), (22, 52), (82, 22), (72, 26), (46, 8), (56, 50), (30, 56), (86, 26), (44, 56)):   # more of the heap behind
        m = (ellipse(w, h, (cx, cy), 6.4, 4.6) & ~ellipse(w, h, (cx, cy), 3.2, 1.8)) & (img < 0)
        paint(img, m, "0" + "34d", lit=1, dark=1)
    paint(img, ellipse(w, h, (10, 52), 5.6, 5.6) & ~ellipse(w, h, (10, 52), 2.6, 2.6), BRASS, lit=1, dark=1)   # end ring
    rust(img, [(84, 14), (64, 10), (48, 22), (50, 42), (30, 44), (14, 48), (74, 20), (42, 50)])
    return img


def antler():
    img = new("loot_antler"); h, w = img.shape
    for sgn in (-1, 1):
        X = lambda x: 48 + sgn * x
        bar(img, [(X(8), 52), (X(20), 44), (X(30), 30), (X(32), 14), (X(27), 4)], [5.0, 4.6, 3.8, 2.8, 1.2], HORN, lit=1, dark=2)   # beam
        bar(img, [(X(22), 42), (X(34), 44), (X(44), 38)], [3.2, 2.6, 1.0], HORN)       # brow tine
        bar(img, [(X(30), 30), (X(40), 26), (X(45), 16)], [3.0, 2.2, 0.9], HORN)       # second tine
        bar(img, [(X(31), 18), (X(22), 12), (X(19), 4)], [2.6, 2.0, 0.9], HORN)        # inner tine
        for x, y in ((X(27), 5), (X(44), 37), (X(45), 17), (X(19), 5)):                # pale worn tips
            P(img, x, y, "7"); P(img, x, y + 1, "n")
    paint(img, ellipse(w, h, (48, 53), 13.5, 8.0), BONE, lit=2, dark=2)                # the skull plate that joins them
    for x in (42, 48, 54):
        P(img, x, 56, "4"); P(img, x, 57, "4")
    P(img, 45, 50, "W"); P(img, 46, 50, "W")
    for sgn in (-1, 1):                                                                # burrs where they leave the skull
        paint(img, ellipse(w, h, (48 + sgn * 11, 49), 4.2, 3.2), "02ij", lit=1, dark=1)
    return img


def bow():
    img = new("loot_bow"); h, w = img.shape
    pts = arc_pts((62, 48), 48, 43, 113, 247, 22)                                  # the stave: a C open to the right
    radii = [1.8 + 3.8 * math.sin(math.pi * i / 22.0) ** 0.5 for i in range(23)]
    bar(img, pts, radii, WOOD, lit=1, dark=1)
    for y in range(40, 57):                                                        # grip wrap
        for x in range(6, 26):
            if get(img, x, y) not in ".0":
                put(img, x, y, "v" if y % 3 else "u")
    for (tx, ty) in (pts[0], pts[-1]):                                             # horn nocks
        paint(img, ellipse(w, h, (tx, ty), 3.2, 3.2), BONE, lit=1, dark=0)
    x0, y0 = pts[-1]                                                               # (arc_pts runs bottom -> top)
    for i in range(17):                                                            # the snapped string hangs from the top nock
        P(img, x0 - 1 + math.sin(i * 0.5) * 1.2, y0 + 2 + i, "7" if i % 3 else "5")
    x1, y1 = pts[0]
    for i in range(9):                                                             # and a curl of it at the bottom one
        a = i * 0.8
        P(img, x1 - 6 + 3.5 * math.cos(a), y1 - 6 - 3.0 * math.sin(a) + i * 0.3, "7" if i % 2 else "5")
    rust(img, [(14, 30), (12, 66), (22, 18), (22, 78)], "ii")
    for x, y in ((30, 12), (30, 84), (17, 36), (17, 60)):                          # sinew bindings
        for d in range(-2, 3):
            if get(img, x + d, y + d) not in ".0":
                put(img, x + d, y + d, "t")
    return img


PIECES = {"loot_spear": spear, "loot_bone": bone, "loot_sickle": sickle, "loot_pickaxe": pickaxe, "loot_chain": chain,
          "loot_antler": antler, "loot_bow": bow}
KOR = {"loot_spear": "broken spear 1x3", "loot_bone": "beast bone 2x2", "loot_sickle": "rusty sickle 2x3",
       "loot_pickaxe": "pickaxe 3x3", "loot_chain": "chain heap 3x2", "loot_antler": "antlers 3x2", "loot_bow": "old bow 2x3"}


def make(name):
    img = fill_slits(unify_outline_(PIECES[name]()))
    m = mask_of(SHAPES[name])
    spill = int(((img >= 0) & ~m).sum())
    img[~m] = T
    filled = {c: float((img[c[1] * C:(c[1] + 1) * C, c[0] * C:(c[0] + 1) * C] >= 0).mean()) for c in cells(SHAPES[name])}
    return img, spill, filled


def unify_outline_(img):
    from outline_fix import unify_outline
    return unify_outline(img)


def sheet(imgs, path, s=3):
    """the pieces lying on a bag grid, then the same pieces turned a quarter"""
    gw, gh = 14, 6
    cell_a, cell_b, line_c = (46, 37, 64), (52, 43, 72), (28, 26, 46)
    out = Image.new("RGBA", (gw * C * s + 16, 2 * (gh * C * s + 30) + 8), (28, 26, 46, 255))
    d = ImageDraw.Draw(out)
    f = font(11)
    lay = {"loot_spear": (0, 0), "loot_bone": (1, 0), "loot_sickle": (3, 0), "loot_pickaxe": (5, 0), "loot_chain": (8, 0),
           "loot_antler": (11, 0), "loot_bow": (1, 3), "loot_chain2": (8, 3)}
    for part in range(2):
        oy = 8 + part * (gh * C * s + 30)
        for gy in range(gh):
            for gx in range(gw):
                x, y = 8 + gx * C * s, oy + gy * C * s
                d.rectangle([x, y, x + C * s - 1, y + C * s - 1], fill=(cell_a if (gx + gy) % 2 else cell_b) + (255,), outline=line_c + (255,))
        pos = {"loot_spear": (0, 0), "loot_bone": (1, 0), "loot_sickle": (3, 0), "loot_pickaxe": (5, 0), "loot_chain": (8, 0),
               "loot_antler": (11, 0), "loot_bow": (1, 3)} if part == 0 else \
              {"loot_spear": (0, 0), "loot_bone": (3, 0), "loot_sickle": (5, 0), "loot_pickaxe": (8, 0), "loot_chain": (11, 0),
               "loot_antler": (0, 2), "loot_bow": (5, 3)}
        for name, (gx, gy) in pos.items():
            im = to_rgba(imgs[name])
            if part == 1:
                im = im.rotate(-90, expand=True)                                   # a quarter turn clockwise
            big = im.resize((im.width * s, im.height * s), Image.NEAREST)
            out.alpha_composite(big, (8 + gx * C * s, oy + gy * C * s))
        d.text((10, oy + gh * C * s + 4), "on the bag grid (1 cell = 32 px)" if part == 0 else "the same seven, turned a quarter (as the game does)",
               fill=(230, 226, 240, 255), font=f)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return path


def main(build=True):
    imgs = {}
    for name in PIECES:
        img, spill, filled = make(name)
        imgs[name] = img
        print(f"{name:13s} {img.shape[1]}x{img.shape[0]}  clipped px {spill}  fill per cell " + " ".join(f"{v:.2f}" for v in filled.values()))
        if build:
            a = Asset(f"Assets/Art/UI/loot_shapes/{name}.aseprite", img.shape[1], img.shape[0], ["icon"], preview_bg=(46, 37, 64))
            a.add({"icon": img})
            export(a, "items", previews=False)
    print(sheet(imgs, os.path.join(px.PREVIEWS, "items", "loot_shapes.png")))
    return imgs


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
