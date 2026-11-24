"""v2 FX built from PixelLab vfx_workbench renders (pixellab/raw/<key>/, recipes in pixellab/RECIPES.md).
Frames are picked from longer renders so frame 1 lands on the impact (as Docs/FX_LOG.md times it);
canvas, tags, frame counts and ms stay exactly as ASSET_SPEC section 4.
(clash_spark / guard were tried as v2 and kept at v1: see TRIED.)
Run: python ArtSource/fx/fx_v2.py [name ...]"""
import json
import os
import subprocess
import sys

import numpy as np
from PIL import Image

import fxkit as fx
import plab

LOOK = os.environ.get("FX_LOOK")


def pick(key, idx1):
    """1-based frame numbers from a raw render."""
    fr = plab.frames(key)
    return [fr[i - 1] for i in idx1]


def v1_frames(name):
    """{tag: [index frames]} read back from ArtSource/fx/v1_backup/<name>.aseprite."""
    d = os.path.join(fx.px.TMP, "_v1")
    os.makedirs(d, exist_ok=True)
    js, png = os.path.join(d, name + ".json"), os.path.join(d, name + ".png")
    subprocess.run([fx.px.ASEPRITE, "-b", "--list-tags", os.path.join(fx.FX_DIR, "v1_backup", name + ".aseprite"),
                    "--data", js, "--format", "json-array", "--sheet", png, "--sheet-type", "horizontal"],
                   check=True, capture_output=True)
    meta = json.load(open(js, encoding="utf-8"))
    sheet = np.array(Image.open(png).convert("RGBA"))
    frames = []
    for f in meta["frames"]:
        r = f["frame"]
        sub = sheet[r["y"]:r["y"] + r["h"], r["x"]:r["x"] + r["w"]]
        idx = np.full(sub.shape[:2], -1, np.int16)
        ys, xs = np.where(sub[..., 3] > 0)
        for y, x in zip(ys, xs):
            idx[y, x] = plab.PAL[tuple(int(v) for v in sub[y, x, :3])]
        frames.append(idx)
    return {t["name"]: frames[t["from"]:t["to"] + 1] for t in meta["meta"]["frameTags"]}


def slash():
    plab.build("fx_slash", 48, 32, [("play", pick("slash", [4, 5, 6, 7, 8]), 40)], look=LOOK)


def parry_flash():
    plab.build("fx_parry_flash", 48, 48, [("play", pick("parry_flash", [1, 2, 3, 4, 5, 7]), 40)], look=LOOK)


def counter():
    plab.build("fx_counter", 64, 32, [("play", pick("counter", [2, 3, 4, 5, 6, 7]), 40)], look=LOOK)


def enemy_hit():
    plab.build("fx_enemy_hit", 32, 32, [("play", pick("enemy_hit", [2, 3, 4, 5, 6]), 40)], look=LOOK)


def clash_spark():
    v1 = v1_frames("fx_clash_spark")
    tags = []
    for tag, key in (("play", "clash_lv1"), ("play_2", "clash_lv2"), ("play_3", "clash_lv3")):
        glint = v1[tag][0]
        sparks = pick(key, [2, 3, 4])
        f2 = sparks[0].copy()
        fx.P(f2, 11, 11, "n")  # a last ember where the blades met
        tags.append((tag, [glint, f2, sparks[1], sparks[2]], 40))
    plab.build("fx_clash_spark", 24, 24, tags, look=LOOK)


def arcane():
    plab.build("fx_arcane", 32, 32, [("play", pick("arcane", [1, 2, 3, 4, 6, 7]), 50)], look=LOOK)


def guard():
    plab.build("fx_guard", 24, 32, [("play", pick("guard", [1, 2, 3, 5, 6]), 50)], look=LOOK)


def death():
    plab.build("fx_death", 32, 32, [("play", pick("death", [1, 2, 3, 4, 5, 6, 7, 8]), 60)], look=LOOK)


# in use (v2): slash, parry_flash, counter, enemy_hit, arcane, death.
# tried and kept v1 (see FX_LOG 7): clash_spark (v1 escalates more clearly), guard (hex lattice hid the heroine).
ALL = dict(slash=slash, parry_flash=parry_flash, counter=counter, enemy_hit=enemy_hit, arcane=arcane, death=death)
TRIED = dict(clash_spark=clash_spark, guard=guard)

if __name__ == "__main__":
    for n in [a for a in sys.argv[1:] if not a.startswith("--")] or list(ALL):
        ALL[n]()
        print("ok", n)
