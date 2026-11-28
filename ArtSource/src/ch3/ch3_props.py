"""Chapter 3 field props, hand-drawn in Python (main 2026-11-28). Review copies in ArtSource/ch3/, not in Assets.
  iso_root        a thick red-tree root heaving out of the ground (bark = the gate statue's roots: v i j g)
  iso_root_rune   the same root, a strip of bark gone: smooth stone under it with one leaf of the guild's three,
                  cut in rune light (A B C)
  iso_branch_red  a fallen branch of the red tree, a few red leaves at its tip
  iso_stone_door  the round stone door under the middle root: three overlapping leaves, a thin long slot in the
                  middle with the big blank card in it, a ring of old letters round it
  iso_rune_stone  a rune stone set in the ruin's west wall, awake (blue)
  iso_altar       the empty altar: a huge card-shaped hollow on top, the stone round it bleached white
1-cell rule (ART_LOG): the bottom centre of the visible picture = the foot, Stand() puts it 3px below the cell centre.
Outdoor pieces sit in the repainted (scrabling) field, so their stone, soil and grass use those colours
(the same keys as iso_ruin_arch / iso_log / iso_tree_red); bark, rune light and the card use the Cardian 40.
Indoor pieces (rune stone, altar) use the Cardian 40 only, like the ruin walls and floors.
Run: python ArtSource/src/ch3/ch3_props.py [--no-build]"""
from ch3_kit import *

BARK = ["v", "i", "i", "j", "j"]          # dark -> light, like the gate statue's roots
BARK_OL = "Rd0"                           # the field's wood outline (iso_log)
SOIL = ramp4("Rd0", "Br0", "Br1", "Br2")
GRASS = ("Gr1", "Gr2", "Gr3")


def tuft(img, x, y, seed=0, tall=3):
    """a small grass tuft whose base is (x, y)"""
    for i, dx in enumerate((-2, -1, 0, 1, 2)):
        hgt = [1, 2, tall, 2, 1][i] - (h(x + dx, y, seed) % 2)
        for j in range(max(1, hgt)):
            put(img, x + dx, y - j, GRASS[min(2, j)] if (dx + j) % 2 == 0 else GRASS[max(0, min(2, j) - 1)])


def mound(img, cx, cy, rx, ry, hole=None, seed=0):
    """a lip of heaved soil (an ellipse, lit top left), optional dark hole behind it = (cx, cy, rx, ry)"""
    H, W = img.shape
    if hole:
        m = ellipse(W, H, hole[:2], hole[2], hole[3])
        img[m] = K["Or0"]
    m = ellipse(W, H, (cx, cy), rx, ry)
    paint(img, m, SOIL, lit=1, dark=1)
    for y, x in zip(*np.where(m & ~dilate(~m, 1, diag=False))):
        if h(x, y, seed) % 9 == 0:
            img[y, x] = K["Br3"]
    return m


def knot(img, x, y):
    put(img, x, y, "g"); put(img, x + 1, y, "v"); put(img, x, y + 1, "v")


# ------------------------------------------------------------------ iso_root
def root():
    W, H = 32, 25
    img = blank(W, H)
    # the hole it heaves out of (behind), then the root, then the soil lips in front of both ends
    mound(img, 26, 20, 4.6, 2.4, seed=2)
    pts = [(4.5, 23), (6.5, 16), (10, 10.5), (15, 8), (20, 8.5), (24, 12), (26.5, 18)]
    rad = [4.4, 4.2, 4.0, 3.8, 3.4, 3.1, 2.9]
    tube(img, pts, rad, BARK, grain=("v", [-0.25, 0.3]), seed=3)
    # a rootlet off the crest, down into the ground in front
    tube(img, [(18, 10), (19.5, 14), (19, 19.5)], [1.7, 1.5, 1.3], BARK, seed=5)
    knot(img, 13, 9); knot(img, 22, 12)
    ol(img, BARK_OL)
    mound(img, 5, 22, 6.0, 2.6, seed=1)
    mound(img, 19.5, 20.5, 3.0, 1.5, seed=4)
    mound(img, 27, 20.5, 4.2, 2.0, seed=6)
    tuft(img, 1, 22, 1); tuft(img, 11, 22, 2, 2); tuft(img, 30, 20, 3)
    return img


# ------------------------------------------------------------------ preview
def sheet(items, path, s=4):
    from PIL import ImageDraw
    pad = 10
    Wc = sum(im.shape[1] * s + pad for _, im in items) + pad
    Hc = max(im.shape[0] * s for _, im in items) + 26
    can = Image.new("RGBA", (Wc, Hc), (118, 112, 108, 255))
    d = ImageDraw.Draw(can)
    x = pad
    for n, im in items:
        can.alpha_composite(scaled(im, s), (x, 20 + Hc - 26 - im.shape[0] * s))
        d.text((x, 4), f"{n} {im.shape[1]}x{im.shape[0]}", fill=(255, 255, 255, 255))
        x += im.shape[1] * s + pad
    can.save(path)
    return path


PIECES = {"iso_root": root}

if __name__ == "__main__":
    build = "--no-build" not in sys.argv
    only = [a for a in sys.argv[1:] if not a.startswith("--")]
    out = {}
    for n, fn in PIECES.items():
        if only and n not in only:
            continue
        out[n] = fn()
        print(stand_check(out[n], n))
        if build:
            save_prop(n, out[n])
    ref = [("iso_log", load_ase("Assets/Art/Field/iso_log.aseprite")), ("iso_tree_red", load_ase("Assets/Art/Field/iso_tree_red.aseprite"))]
    print(sheet(list(out.items()) + ref, os.path.join(PREV3, "_dbg_props.png")))
