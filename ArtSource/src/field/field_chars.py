"""Field (isometric test) characters, 32x32, feet = bottom centre:
- Assets/Art/Characters/heroine_field.aseprite  idle_se 4x150, walk_se 6x100, idle_ne 4x150, walk_ne 6x100
  (se = facing screen down-right, ne = up-right / 3/4 back; the game mirrors them for sw / nw)
- Assets/Art/Enemies/moss_goblin_field.aseprite  idle 4x150, walk_in 6x100 (facing screen down-left)
Source: PixelLab create_character (pro, 36 px, low top-down, Cardian palette, the battle sprite as
concept art) -> idle = template breathing-idle; heroine walk = v3 custom ("sword stays lowered in the
right hand": the template walk dropped the sword on half the frames); goblin walk = template walking.
Frames are not redrawn: each clip is placed so its feet centre sits on x 15.5 and its lowest foot on
row 31 (one offset per clip, so the walk bob and sway stay as drawn).
Run: python ArtSource/src/field/field_chars.py [--no-build]"""
import sys, os, glob
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
from pl_import import to_index

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "field")
FEET_ROWS = 4  # rows from the lowest opaque row used to find the feet centre


def clip(folder):
    return [to_index(Image.open(p)) for p in sorted(glob.glob(os.path.join(SRC, folder, "f*.png")))]


def place(frames, size=32):
    """one offset for the whole clip: lowest foot -> row size-1, feet centre -> x (size-1)/2."""
    bottom = max(np.where((f >= 0).any(1))[0].max() for f in frames)
    xs = []
    for f in frames:
        rows = f[bottom - FEET_ROWS + 1:bottom + 1]
        cols = np.where((rows >= 0).any(0))[0]
        if len(cols):
            xs.append((cols.min() + cols.max()) / 2)
    cx = float(np.median(xs))
    dx = int(round((size - 1) / 2 - cx))
    dy = (size - 1) - bottom
    out = []
    for f in frames:
        c = blank(size, size)
        blit(c, f, dx, dy)
        lost = (f >= 0).sum() - (c >= 0).sum()
        assert lost == 0, f"{lost} px fell off the {size}x{size} canvas"
        out.append(c)
    return out


def heroine():
    return [("idle_se", place(clip("heroine/idle_se")), 150), ("walk_se", place(clip("heroine/walk2_se")), 100),
            ("idle_ne", place(clip("heroine/idle_ne")), 150), ("walk_ne", place(clip("heroine/walk2_ne")), 100)]


def goblin():
    return [("idle", place(clip("goblin/idle_sw")), 150), ("walk_in", place(clip("goblin/walk_sw")), 100)]


def main(build=True):
    for out, tags in (("Assets/Art/Characters/heroine_field.aseprite", heroine()),
                      ("Assets/Art/Enemies/moss_goblin_field.aseprite", goblin())):
        a = Asset(out, 32, 32, ["body"], preview_bg=(214, 204, 228))
        for name, frames, ms in tags:
            a.tag(name, frames, ms)
        export(a, "field", build=build)
        print(out, [t[0] for t in a.tags], len(a.frames), "frames")


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
