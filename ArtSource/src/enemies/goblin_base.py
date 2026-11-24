"""Moss goblin base = PixelLab Pro candidate goblin/cand1/c02 (32x32, Cardian palette), facing LEFT,
placed on the 64x48 canvas with the feet bottom-centre. Writes ArtSource/pixellab/goblin/base_c02.png"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
import numpy as np
from PIL import Image
from px import *
from heroine_base import load_idx

PL = os.path.join(ROOT, "ArtSource", "pixellab", "goblin")


def base32():
    return load_idx(os.path.join(PL, "cand1", "c02.png"))


def base64x48(img32=None):
    img32 = base32() if img32 is None else img32
    c = blank(64, 48)
    ys, xs = np.where(img32 >= 0)
    by = ys.max()
    feet = xs[ys >= by - 1]
    cx = (feet.min() + feet.max()) / 2
    blit(c, img32, int(round(32 - cx)), 47 - by)
    return c


if __name__ == "__main__":
    b = base64x48()
    to_rgba(b).save(os.path.join(PL, "base_c02.png"))
    ys, xs = np.where(b >= 0)
    print("bbox", xs.min(), ys.min(), xs.max(), ys.max(), "height", ys.max() - ys.min() + 1)
    t = to_text(b).split("\n")
    for y in range(15, 48):
        print(f"{y:2d} {t[y][10:54]}")
