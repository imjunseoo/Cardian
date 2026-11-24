"""plab.py - bring PixelLab vfx_workbench exports into the Cardian FX pipeline.

fetch(image_id, key)            download <key>.png/.json from the export's no-auth folder into pixellab/raw/<key>/
frames(key)                     -> list of palette-index frames (exact palette check; alpha must be 0/255)
build(name, w, h, tags, ...)    -> Assets/Art/FX/<name>.aseprite + previews, tags = [(tag, [frame arrays], ms)]
fit(frame, w, h, dx=0, dy=0)    paste a frame onto a w x h canvas (crop/pad, offset)
"""
import json
import os
import subprocess

import numpy as np
from PIL import Image

import fxkit as fx

RAW = os.path.join(fx.FX_DIR, "pixellab", "raw")
BASE = "https://api.pixellab.ai/mcp/pixel-tools/{id}/{file}"
PAL = {c: i for i, c in enumerate(fx.RGB)}


def fetch(image_id, key, stem=None):
    d = os.path.join(RAW, key)
    os.makedirs(d, exist_ok=True)
    stem = stem or key
    for ext in ("png", "json"):
        out = os.path.join(d, f"{key}.{ext}")
        url = BASE.format(id=image_id, file=f"{stem}.{ext}")
        subprocess.run(["curl", "-sS", "-f", "-o", out, url], check=True)
    return d


def frames(key):
    d = os.path.join(RAW, key)
    meta = json.load(open(os.path.join(d, f"{key}.json"), encoding="utf-8"))
    sheet = np.array(Image.open(os.path.join(d, f"{key}.png")).convert("RGBA"))
    out = []
    off = set()
    for f in meta["frames"]:
        r = f["frame"]
        sub = sheet[r["y"]:r["y"] + r["h"], r["x"]:r["x"] + r["w"]]
        idx = np.full(sub.shape[:2], -1, np.int16)
        a = sub[..., 3]
        if np.any((a > 0) & (a < 255)):
            raise ValueError(f"{key}: semi-transparent pixels")
        ys, xs = np.where(a > 0)
        for y, x in zip(ys, xs):
            c = tuple(int(v) for v in sub[y, x, :3])
            if c in PAL:
                idx[y, x] = PAL[c]
            else:
                off.add(c)
                idx[y, x] = nearest(c)
        out.append(idx)
    if off:
        print(f"  [{key}] {len(off)} off-palette colours snapped: {sorted(off)[:6]}")
    return out


def nearest(c):
    best, bi = 1e9, 0
    for i, p in enumerate(fx.RGB):
        d = (c[0] - p[0]) ** 2 + (c[1] - p[1]) ** 2 + (c[2] - p[2]) ** 2
        if d < best:
            best, bi = d, i
    return bi


def fit(frame, w, h, dx=0, dy=0):
    out = fx.blank(w, h)
    fh, fw = frame.shape
    fx.blit(out, frame, (w - fw) // 2 + dx, (h - fh) // 2 + dy)
    return out


def build(name, w, h, tags, ui=False, look=None):
    a = fx.Asset(f"Assets/Art/FX/{name}.aseprite", w, h, ["fx"], preview_bg=fx.BG_UI if ui else fx.BG_WORLD)
    for tag, frs, ms in tags:
        assert all(f.shape == (h, w) for f in frs), (name, tag, [f.shape for f in frs])
        a.tag(tag, frs, ms)
    if look:
        from look import look as lk
        lk(name, [(t, f) for t, f, _ in tags], out_dir=look)
    fx.export(a, "")
    return a
