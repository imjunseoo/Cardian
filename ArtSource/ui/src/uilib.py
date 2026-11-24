"""uilib.py - shared helpers for Cardian UI sprites (UI grid, 1px = 1 UI px).

Uses the dot session's ArtSource/tools/px.py (palette cardian.gpl) read-only,
but redirects temp files and previews into ArtSource/ui/ (our folder).
"""
from __future__ import annotations

import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "ArtSource", "tools"))
import px  # noqa: E402

UI_DIR = os.path.join(ROOT, "ArtSource", "ui")
px.PREVIEWS = os.path.join(UI_DIR, "previews")
px.TMP = os.path.join(UI_DIR, "tmp")

K, T = px.K, px.T
blank, blit, rect, line, put, parse, outline = px.blank, px.blit, px.rect, px.line, px.put, px.parse, px.outline


def bevel(img, x, y, w, h, o, hi, mid, sh, ch=1, inner=1):
    """Chamfered box: outline `o`, `inner`-px highlight top/left, shade bottom/right, fill `mid`.
    ch = chamfer (corner pixels of the outline left transparent)."""
    rect(img, x, y, w, h, mid)
    for i in range(inner):
        rect(img, x + 1 + i, y + 1 + i, w - 2 - 2 * i, 1, hi)
        rect(img, x + 1 + i, y + 1 + i, 1, h - 2 - 2 * i, hi)
        rect(img, x + 1 + i, y + h - 2 - i, w - 2 - 2 * i, 1, sh)
        rect(img, x + w - 2 - i, y + 1 + i, 1, h - 2 - 2 * i, sh)
    rect(img, x, y, w, h, o, fill=False)
    for c in range(ch):
        for (cx, cy) in ((x, y), (x + w - 1, y), (x, y + h - 1), (x + w - 1, y + h - 1)):
            sx = 1 if cx == x else -1
            sy = 1 if cy == y else -1
            for k in range(c + 1):
                put(img, cx + sx * k, cy + sy * (c - k), ".")
        # re-close the outline diagonally
        if ch >= 1:
            pass
    if ch >= 2:  # diagonal outline pixels for 2px chamfer
        for (cx, cy, sx, sy) in ((x, y, 1, 1), (x + w - 1, y, -1, 1), (x, y + h - 1, 1, -1), (x + w - 1, y + h - 1, -1, -1)):
            put(img, cx + sx * 1, cy + sy * 1, o)
    return img


def ring(img, x, y, w, h, key, t=1):
    for i in range(t):
        rect(img, x + i, y + i, w - 2 * i, h - 2 * i, key, fill=False)
    return img


def rivet(img, x, y, hi="h", sh="g"):
    put(img, x, y, hi)
    put(img, x + 1, y, hi)
    put(img, x, y + 1, hi)
    put(img, x + 1, y + 1, sh)


def disc(img, cx, cy, r, key, r_in=-1.0):
    """Filled disc (or annulus with r_in) centred on (cx, cy) (float ok)."""
    H, W = img.shape
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.sqrt((xx + 0.5 - cx) ** 2 + (yy + 0.5 - cy) ** 2)
    m = (d <= r) & (d > r_in)
    img[m] = K[key]
    return img


def mirror_half(text: str) -> np.ndarray:
    """Left-half ASCII (w/2 cols) -> symmetric full image."""
    left = parse(text)
    return np.concatenate([left, left[:, ::-1]], axis=1)


def dashed_rect(img, x, y, w, h, key, on=2, off=2):
    per = on + off
    for i in range(w):
        if i % per < on:
            put(img, x + i, y, key)
            put(img, x + w - 1 - i, y + h - 1, key)
    for j in range(h):
        if j % per < on:
            put(img, x, y + j, key)
            put(img, x + w - 1, y + h - 1 - j, key)
    return img


def brackets(img, x, y, w, h, key, n=5):
    """L-shaped corner brackets inside rect."""
    for (cx, cy, sx, sy) in ((x, y, 1, 1), (x + w - 1, y, -1, 1), (x, y + h - 1, 1, -1), (x + w - 1, y + h - 1, -1, -1)):
        for k in range(n):
            put(img, cx + sx * k, cy, key)
            put(img, cx, cy + sy * k, key)
    return img


def asset(out, w, h, layers=("main",)):
    return px.Asset(out=out, w=w, h=h, layers=list(layers))


def export(a, slices=None):
    if slices:
        a.slices = slices
    return px.export(a, "ui", build=True, previews=True, s=4)
