"""check_build.py - measure where FX actually land in a build screenshot (1920x1080).

The game screen (UI 240,0,720,420 x2 = screen 480,0,1440,840) is sampled back to the 240x140 world grid,
then sprite frames (heroine / moss_goblin) and FX frames are template-matched pixel-exactly.
Reports each character's feet x and each FX's centre, and the FX centre relative to the feet
(H(+dx,+dy) / E(+dx,+dy), the Docs/FX_LOG.md notation; ground y = 24).

Run: python ArtSource/fx/check_build.py <shot.png> <hero tags,...> <goblin tags,...> <fx[:tag],...>
"""
import sys

import numpy as np
from PIL import Image

import scene_fx

GROUND = 24


def world(path):
    im = np.array(Image.open(path).convert("RGB")).astype(int)
    return im[3 + 6 * np.arange(140)][:, 480 + 3 + 6 * np.arange(240)]


def _score(w, rgba, ox, oy):
    h, ww = rgba.shape[:2]
    x0, y0 = max(0, ox), max(0, oy)
    x1, y1 = min(240, ox + ww), min(140, oy + h)
    if x1 <= x0 or y1 <= y0:
        return 0, 0
    sub = w[y0:y1, x0:x1]
    t = rgba[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    m = t[..., 3] > 0
    hit = (np.abs(sub - t[..., :3].astype(int)).sum(-1) <= 6) & m
    return int(hit.sum()), int((rgba[..., 3] > 0).sum())


def find_sprite(w, who, tags, y_float=8):
    """best (score, total, feet_x, lift, tag, frame) for a 64x48 sprite with feet at canvas (32,47)."""
    best = None
    T = scene_fx.load(who)
    for tag in tags:
        for fi, (im, _) in enumerate(T.get(tag, [])):
            a = np.array(im)
            for lift in range(0, y_float + 1):
                oy = 140 - GROUND - 48 - lift
                for ox in range(-32, 240 - 32):
                    sc, tot = _score(w, a, ox, oy)
                    if best is None or sc > best[0]:
                        best = (sc, tot, ox + 32, lift, tag, fi + 1)
    return best


def find_fx(w, name, tag=None, region=None):
    """best (score, total, cx, cy(world, up), tag, frame) over all frames of the FX."""
    T = scene_fx.load("FX/" + name)
    best = None
    for tg, frs in T.items():
        if tag and tg != tag:
            continue
        for fi, (im, _) in enumerate(frs):
            a = np.array(im)
            h, ww = a.shape[:2]
            tot = int((a[..., 3] > 0).sum())
            if tot == 0:
                continue
            xs = range(-ww // 2, 240 - ww // 2) if not region else range(region[0] - ww // 2, region[1] - ww // 2)
            for oy in range(-h // 2, 140 - h // 2):
                for ox in xs:
                    sc, _ = _score(w, a, ox, oy)
                    frac = sc / tot
                    key = (frac >= 0.6, sc)
                    if best is None or key > best[0]:
                        best = (key, sc, tot, ox + ww / 2, 140 - (oy + h / 2), tg, fi + 1)
    _, sc, tot, cx, cy, tg, fi = best
    return sc, tot, cx, cy, tg, fi


def main(path, hero_tags, gob_tags, fx_list):
    w = world(path)
    out = {}
    if hero_tags:
        out["H"] = find_sprite(w, "Characters/heroine", hero_tags)
    if gob_tags:
        out["E"] = find_sprite(w, "Enemies/moss_goblin", gob_tags)
    for k, v in out.items():
        print(f"  {k}: feet x={v[2]} lift={v[3]} ({v[4]} {v[5]}f, {v[0]}/{v[1]} px)")
    for spec in fx_list:
        name, _, tag = spec.partition(":")
        sc, tot, cx, cy, tg, fi = find_fx(w, name, tag or None)
        rel = []
        for k, v in out.items():
            rel.append(f"{k}({cx - v[2]:+.0f},{cy - GROUND:+.0f})")
        print(f"  {name} {tg} {fi}f: {sc}/{tot} px ({sc / tot:.0%}) centre ({cx:.0f},{cy:.0f}) -> {' '.join(rel)}")


if __name__ == "__main__":
    p, ht, gt, fl = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
    main(p, [t for t in ht.split(",") if t], [t for t in gt.split(",") if t], [f for f in fl.split(",") if f])
