"""Unify the OUTER outline of a sprite frame to one colour (user 2026-11-24: "도트 외곽선 색상이
좀 안맞는거같은데, 그것도 맞춰"). AI frames mixed ink 0, deep navy 1, coat a and lavender 4 on the
silhouette edge (and the mix changed frame to frame), while the goblin was mostly 0.
Rule: a rim pixel (opaque, 4-neighbour transparent or canvas edge) becomes `key` when it is dark
(luma < DARK) or darker than the average of its opaque 4-neighbours by > STEP. Light rim pixels that
are lighter than the inside (hair shine, blade glint) and the inside lines are left alone."""
import os, sys
import numpy as np

sys.path.insert(0, os.path.dirname(__file__))
from px import RGB, K, T

LUMA = np.array([0.299 * r + 0.587 * g + 0.114 * b for r, g, b in RGB])
DARK = 80
STEP = 15


def unify_outline(img, key="0"):
    out = img.copy()
    H, W = img.shape
    m = img >= 0
    for y in range(H):
        for x in range(W):
            if not m[y, x]:
                continue
            nbs = [(y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)]
            rim = any(not (0 <= ny < H and 0 <= nx < W) or not m[ny, nx] for ny, nx in nbs)
            if not rim:
                continue
            l = LUMA[img[y, x]]
            inner = [LUMA[img[ny, nx]] for ny, nx in nbs if 0 <= ny < H and 0 <= nx < W and m[ny, nx]]
            if l < DARK or (inner and l < np.mean(inner) - STEP):
                out[y, x] = K[key]
    return out
