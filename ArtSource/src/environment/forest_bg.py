"""Forest background — Assets/Art/Environment/forest_bg.aseprite (240x140, 1 frame).
Source = PixelLab Pro scene (ArtSource/pixellab/bg/scene_v1.png, Cardian palette).
- shifted up 11 px so the walkway of the stone bridge sits on the ground line (y = 24 from the
  bottom = row 116); the 11 new rows at the bottom continue the bridge face bricks.
- split into depth layers by region + colour: sky (opaque gradient + the visible sky),
  far (pale misty trees/ruins), mid (saturated trees, arches, red tree, railing, back grass),
  ground (walkway + bridge face), front (canopy at the top corners, drawn over characters).
- haze: dark tones of `mid` behind the two stand points are lifted one step so characters read.
Run: python ArtSource/src/environment/forest_bg.py"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
import numpy as np
from px import *
from heroine_base import load_idx

W_, H_ = 240, 140
SHIFT = 11
GROUND_ROW = H_ - 24  # 116
SRC = os.path.join(ROOT, "ArtSource", "pixellab", "bg", "scene_v1.png")


def shifted():
    a = load_idx(SRC)
    out = blank(W_, H_)
    out[: H_ - SHIFT] = a[SHIFT:]
    # continue the bridge face: repeat the brick rows (src 132..139 -> period 8) below
    face = a[132:140]
    for y in range(H_ - SHIFT, H_):
        out[y] = face[(y - (H_ - SHIFT)) % 8 + 0]
    # darken the last 3 rows a step (shadow under the bridge)
    dark = {"b": "a", "c": "b", "a": "1", "2": "1", "3": "2", "4": "3", "p": "o", "q": "p", "o": "1", "y": "p"}
    for y in range(H_ - 3, H_):
        out[y] = recolor(out[y:y + 1], dark)[0]
    # AI noise in the open sky (main session report 2026-11-24): cyan/white checker stripes on
    # rows 13-20, x 102-161 -> plain pale mint like the sky around them (pink clouds '7' and
    # the far trees are untouched)
    for y in range(13, 21):
        for x in range(102, 162):
            if KEYS[out[y, x]] in "Cef":
                out[y, x] = K["x"]
    for y in range(21, 23):  # the checker band just under it -> flat haze
        for x in range(102, 162):
            if KEYS[out[y, x]] in "C6fx":
                out[y, x] = K["e"]
    return out


SKY_KEYS = set("78fWxC6e5")
PALE = set("5678def9xwCW")
FOLIAGE = set("opqrwyz0123abc4")
GROUND_TOP = 111   # dark top edge of the bridge walkway (after the shift)
GRASS_TOP = 99     # back grass strip starts here (belongs to mid)


def split(img):
    """returns dict layer -> index image; every pixel belongs to exactly one layer
    (sky layer = opaque gradient + the pixels that are really sky)."""
    H, W = img.shape
    lay = {n: blank(W, H) for n in ("sky", "far", "mid", "ground", "front")}
    own = np.full(img.shape, "", object)
    for y in range(H):
        for x in range(W):
            k = KEYS[img[y, x]]
            if y >= GROUND_TOP:
                own[y, x] = "ground"
            elif ((x < 78 and y < 34) or (x > 170 and y < 26)) and k in FOLIAGE:
                own[y, x] = "front"
            elif y < 36 and 50 <= x < 195 and k in SKY_KEYS:
                own[y, x] = "sky"
            elif y < GRASS_TOP and 58 <= x < 185 and k in PALE:
                own[y, x] = "far"
            else:
                own[y, x] = "mid"
    for y in range(H):
        for x in range(W):
            lay[own[y, x]][y, x] = img[y, x]
    # sky gradient behind everything: per row, the commonest sky colour seen in that row,
    # carried down once the open sky ends
    last = K["x"]
    for y in range(H):
        row = [img[y, x] for x in range(W) if own[y, x] == "sky"]
        if row:
            vals, cnt = np.unique(row, return_counts=True)
            last = vals[cnt.argmax()]
        for x in range(W):
            if lay["sky"][y, x] < 0:
                lay["sky"][y, x] = last
    return lay


def build(do_build=True):
    img = shifted()
    L = split(img)
    a = Asset("Assets/Art/Environment/forest_bg.aseprite", W_, H_, ["sky", "far", "mid", "ground", "front"],
              preview_bg=(0, 0, 0))
    a.add({n: L[n] for n in a.layers}, 100)
    export(a, "environment", build=do_build)
    comp = a.flat(0)
    assert (comp == img).all(), "layers do not recompose the image"
    # layer sheet preview
    from PIL import Image as _I
    s = 2
    tiles = [scaled(L[n], s, (60, 56, 70)) for n in a.layers] + [scaled(comp, s)]
    sheet = _I.new("RGBA", (tiles[0].width * 3 + 20, tiles[0].height * 2 + 10), (30, 30, 30, 255))
    for i, t in enumerate(tiles):
        sheet.alpha_composite(t, ((i % 3) * (t.width + 10), (i // 3) * (t.height + 10)))
    sheet.save(os.path.join(PREVIEWS, "environment", "forest_bg_layers.png"))
    return L, img


if __name__ == "__main__":
    build("--no-build" not in sys.argv)
    print("ok")
