"""Riet field sprite — the west-side directions drawn on their own (main 2026-11-25, user: "따로 그리고"), plus the
setting check (hairpin = HER RIGHT side of the head, sword = HER RIGHT hand; hidden when that side faces away).
Checked on the PixelLab rotations of her character (ArtSource/pixellab/field/heroine/rot/, 36x36):
  south / east / north-east / north / south-west  OK
  south-east   WRONG: sword in the far (left) hand on the right of the picture  -> fixed still below
  west         WRONG: sword gripped by the near (left) hand                     -> hilt hidden behind the coat,
                                                                                   blade comes out from behind it
  north-west   WRONG: a mirror of north-east (pin and sword on her left)        -> pin moved to the right edge of
                                                                                   the head, sword into the right hand
The fixed stills are the start frames of the walks (PixelLab v3, one direction each) and, with
field_chars.breathe(), the idles.
Run: python ArtSource/src/field/heroine_dirs.py   (writes the fixed stills to ArtSource/pixellab/field/heroine/fixed/)"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from PIL import Image
from px import *
from pl_import import to_index

ROT = os.path.join(ROOT, "ArtSource", "pixellab", "field", "heroine", "rot")
FIXED = os.path.join(ROOT, "ArtSource", "pixellab", "field", "heroine", "fixed")


def rot(d):
    return to_index(Image.open(os.path.join(ROT, d + ".png")))


def apply(img, pts):
    out = img.copy()
    for x, y, k in pts:
        out[y, x] = T if k == "." else K[k]
    return out


# the sword of the south view (down-left from her right hand), as (dx, dy, key) from its guard's left pixel
SWORD_DOWN_LEFT = [(0, 0, "1"), (1, 0, "1"), (2, 1, "1"),
                   (0, 2, "0"), (1, 2, "e"), (-1, 3, "1"), (0, 3, "e"), (1, 3, "0"),
                   (-2, 4, "0"), (-1, 4, "e"), (0, 4, "0"), (-3, 5, "1"), (-2, 5, "e"), (-1, 5, "0"),
                   (-4, 6, "1"), (-3, 6, "e"), (-2, 6, "0"), (-5, 7, "1"), (-4, 7, "e"), (-3, 7, "1"),
                   (-5, 8, "1"), (-4, 8, "0")]
# the sword of the north view (down-right from her right hand), from its first blade pixel
SWORD_DOWN_RIGHT = [(0, 0, "e"), (1, 0, "1"), (0, 1, "1"), (1, 1, "e"), (2, 1, "1"),
                    (1, 2, "0"), (2, 2, "e"), (3, 2, "0"), (2, 3, "0"), (3, 3, "e"), (4, 3, "0"),
                    (3, 4, "0"), (4, 4, "e"), (5, 4, "0"), (4, 5, "1"), (5, 5, "1")]


def at(shape, x0, y0):
    return [(x0 + dx, y0 + dy, k) for dx, dy, k in shape]


def south_east():
    img = rot("south-east")
    # far hand lets go: the blade, guard and far fist outline on the right of the picture go
    gone = [(24, 21), (25, 21), (24, 22), (23, 23), (24, 23), (25, 23)]
    gone += [(x, y) for y in range(24, 31) for x in range(23, 34)]
    img = apply(img, [(x, y, ".") for x, y in gone] + [(23, 21, "0"), (22, 22, "s"), (23, 22, "0")])
    # the near (right) hand at x 11-13 holds it, pointing down-left like the south view
    return apply(img, at(SWORD_DOWN_LEFT, 9, 22))


def west():
    """v1 (blade kept in front, hilt hidden) still read as 'held in the near hand' and the v3 walk put the
    near hand back on the hilt -> v2: the front blade goes completely, the near hand hangs empty, and the
    blade shows BEHIND her (far = right hand), trailing down-right like the north-west / north views."""
    img = rot("west")
    blade = [(x, y) for y in range(21, 31) for x in range(0, 19)
             if img[y, x] >= 0 and KEYS[img[y, x]] in "efcd6"]
    img = apply(img, [(x, y, ".") for x, y in blade if x <= 14])
    # inside the coat: blade / hilt pixels become coat
    img = apply(img, [(x, y, "a") for x, y in blade if x > 14] +
                [(17, 22, "a"), (18, 22, "1"), (17, 23, "a"), (16, 24, "a")])
    # outline bits of the old blade left in the air (rows 25-30, x <= 14) go
    img = apply(img, [(x, y, ".") for y in range(25, 31) for x in range(0, 14)
                      if img[y, x] >= 0 and KEYS[img[y, x]] in "01"])
    img = apply(img, [(14, 25, "0"), (13, 26, "."), (12, 26, "."), (14, 26, "0"), (15, 26, "a"),
                      (14, 27, "0"), (15, 27, "0")])
    # blade from behind the coat's back edge (x 24), trailing down-right
    return apply(img, at(SWORD_DOWN_RIGHT, 25, 24))


def north_west():
    img = rot("north-west")
    # sword out of the near (left) hand
    gone = [(x, y) for y in range(24, 31) for x in range(0, 12)] + [(11, 25), (12, 25)]
    img = apply(img, [(x, y, ".") for x, y in gone])
    # pin off the left side of the head, onto the right edge (her right, seen from behind)
    img = apply(img, [(14, 8, "e"), (14, 9, "e"), (15, 9, "e"), (22, 8, "h"), (21, 9, "s"), (22, 9, "h")])
    # sword into the right hand (x 23, rows 21-22), down-right like the north view
    return apply(img, at(SWORD_DOWN_RIGHT, 24, 23))


def stills():
    return {"south-east": south_east(), "west": west(), "north-west": north_west(), "south-west": rot("south-west")}


def main():
    os.makedirs(FIXED, exist_ok=True)
    for d, img in stills().items():
        to_rgba(img).save(os.path.join(FIXED, d + ".png"))
    print("fixed stills ->", FIXED)


if __name__ == "__main__":
    main()
