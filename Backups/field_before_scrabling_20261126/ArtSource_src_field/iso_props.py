"""Isometric field test props — Assets/Art/Field/iso_tree / iso_tree_red / iso_pillar / iso_chest
(1 frame, layer `prop`, bottom centre of the canvas = root / foot; the game puts that on the cell).
Source: PixelLab create_1_direction_object, Cardian palette, style = crops of the battle background.
Pillar: 48 px batch (16 candidates); it stood on a little grass diamond that is cut away (plate-coloured
pixels under the foot, then everything under the contact row). Trees: 64 px batch (tall, no plate).
Stray bits dropped, canvas trimmed to the art (even width -> root on the centre line).
The chest: see chest() (separate 24 px batch).
Run: python ArtSource/src/field/iso_props.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
import numpy as np
from PIL import Image
from px import *
from pl_import import to_index
from heroine import clean_blobs

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "field", "props")

# name -> (candidate, first row of the ground plate, contact row (last kept), plate keys, keep x range)
PICK = {
    "iso_pillar": (9, 37, 44, "opqrw", (16, 32)),
}
# trees: the 48 px batch drew short wide trees (40x37, read as a hedge on the map border) -> second
# batch at 64 px asking for tall narrow trees, which also came WITHOUT a ground plate
TALL = os.path.join(ROOT, "ArtSource", "pixellab", "field", "tall")
TREES = {"iso_tree": 5, "iso_tree_red": 9}


def strip_base(img, plate_top, contact, keys, keep_x):
    out = img.copy()
    out[contact + 1:] = T
    ks = [K[k] for k in keys]
    band = out[plate_top:contact + 1]
    band[np.isin(band, ks)] = T
    x0, x1 = keep_x  # under the plate top only the trunk / foot columns survive
    out[plate_top:contact + 1, :x0] = T
    out[plate_top:contact + 1, x1:] = T
    return clean_blobs(out, gap=1)


def trim(img, pad_x=1):
    ys, xs = np.where(img >= 0)
    x0, x1 = xs.min() - pad_x, xs.max() + 1 + pad_x
    w = x1 - x0
    if w % 2:  # even width keeps the root exactly on the centre line
        x1 += 1
    return img[ys.min():ys.max() + 1, x0:x1].copy()


CHEST = 1  # pick from the 64 small candidates (ArtSource/pixellab/field/chest/cNN.png, 24 px canvas)


def chest():
    """the 48 px batch drew ~26 px chests and a 2x downscale turned to mush; a hand-drawn 16 px box read
    as a crate -> one more PixelLab call at 24 px (64 candidates, ~18 px chests), no ground plate."""
    img = to_index(Image.open(os.path.join(ROOT, "ArtSource", "pixellab", "field", "chest", f"c{CHEST:02d}.png")))
    return trim(clean_blobs(img, gap=1), 0)


def props():
    out = {}
    for name, (ci, top, contact, keys, keep) in PICK.items():
        img = to_index(Image.open(os.path.join(SRC, f"p{ci:02d}.png")))
        out[name] = trim(strip_base(img, top, contact, keys, keep))
    for name, ti in TREES.items():
        img = to_index(Image.open(os.path.join(TALL, f"t{ti:02d}.png")))
        out[name] = trim(clean_blobs(img, gap=1))
    out["iso_chest"] = chest()
    return out


def main(build=True):
    for n, img in props().items():
        h, w = img.shape
        a = Asset(f"Assets/Art/Field/{n}.aseprite", w, h, ["prop"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
        print(n, f"{w}x{h}")


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
