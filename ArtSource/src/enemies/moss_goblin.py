"""Moss goblin — Assets/Art/Enemies/moss_goblin.aseprite (64x48, feet bottom-centre, facing LEFT).
Look = PixelLab Pro candidate goblin/cand1/c02. Motion = PixelLab animate_with_skeleton_v3 from
goblin_poses.py, imported without redraw; breathing loops / clash tremble are pixel shifts.
Run: python ArtSource/src/enemies/moss_goblin.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from px import *
from pl_import import load_dir
from heroine import shift_upper, clean_blobs, breathe
from goblin_base import base64x48

ANIM = os.path.join(ROOT, "ArtSource", "pixellab", "goblin", "anim")
BASE = base64x48()
ALLOWED = used_keys(BASE)
CUT = 39  # waist row: rows above breathe


def job(name):
    return [clean_blobs(f) for f in load_dir(os.path.join(ANIM, name), ALLOWED)]


ORDER = ["idle", "walk_in", "ready", "stance", "attack", "clash", "clash_push", "stagger", "hurt", "death"]


def build_tags():
    lw = job("lower_walk_v1")
    at = job("attack_v1")
    cs = job("clash_set_v1")
    de = job("death_v1")
    TG = {}
    TG["idle"] = (breathe(lw[3], CUT, [0, 0, 1, 1, 1, 0]), 130)
    TG["walk_in"] = (lw[4:10], 100)
    TG["ready"] = ([lw[2], lw[1], lw[0], BASE.copy()], 90)
    TG["stance"] = (breathe(BASE, CUT, [0, 0, 1, 1]), 150)
    at[3] = at[3].copy(); at[3][21:29, 8:21] = T  # AI swing-trail hook above the blade (trails are FX)
    TG["attack"] = (at[0:8], 70)  # impact = 5th
    k = cs[0]
    TG["clash"] = ([k, shift_upper(k, 41, -1, 0), shift_upper(k, 41, -1, 1), shift_upper(k, 41, 0, 1)], 80)
    TG["clash_push"] = ([cs[1], cs[2], k.copy()], 50)  # pushed back, recovers, back to clash 1
    TG["stagger"] = (cs[3:7], 80)
    TG["hurt"] = (cs[7:11], 70)
    TG["death"] = (de[0:7] + [de[6].copy()], 90)  # AI frame 8 broke apart -> hold frame 7
    from outline_fix import unify_outline  # one outer outline colour (ink 0), same as the heroine
    return [(n, [unify_outline(f) for f in TG[n][0]], TG[n][1]) for n in ORDER if n in TG]


def main(build=True):
    a = Asset("Assets/Art/Enemies/moss_goblin.aseprite", 64, 48, ["body"], preview_bg=(214, 204, 228))
    from enemy_value import apply as value_pass          # value pass (2026-11-30): head / body lighter, legs darker
    for name, frames, ms in value_pass("moss_goblin", build_tags()):
        a.tag(name, frames, ms)
    export(a, "enemies", build=build)
    print("tags:", [t[0] for t in a.tags], "frames:", len(a.frames))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
