"""Finishing pass for the generated field NPCs (ArtSource/src/ch2/ch2_npcs.py, 2026-11-26): their flat colour
masses look pasted-on next to the PixelLab NPCs (Moa, Riet), so every colour mass gets volume with the light
from the top left: its first pixel against the left / top edge goes one step lighter on its ramp, its last
pixel against the right / bottom edge one step darker. Only masses at least 3 px across in that direction are
touched (thin arms, eyes, buttons stay as drawn). Applied to the still, BEFORE breathe(), so the idle stays
"one still + a 1 px lift".
Use: from polish_npc import polish; still = polish(still)"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from px import *

INK = {K["0"], K["1"]}
SKIP = set("0 1 W 7 B C A".split())     # outlines, whites, glints and the cyan lights keep their exact colour


def _solid(img, x, y):
    h, w = img.shape
    return 0 <= x < w and 0 <= y < h and img[y, x] >= 0 and img[y, x] not in INK


def polish(img):
    out = img.copy()
    h, w = img.shape
    for y in range(h):
        for x in range(w):
            v = img[y, x]
            if v < 0 or v in INK or KEYS[v] in SKIP:
                continue
            k = KEYS[v]
            same = lambda dx, dy: _solid(img, x + dx, y + dy) and img[y + dy, x + dx] == v
            edge = lambda dx, dy: not _solid(img, x + dx, y + dy) or img[y + dy, x + dx] != v
            # light: left / top edge of a mass that continues 2 px to the right / below
            if (edge(-1, 0) and same(1, 0) and same(2, 0)) or (edge(0, -1) and same(0, 1) and same(0, 2)):
                out[y, x] = K[lighter(k)]
            # shade: right / bottom edge of a mass that continues 2 px to the left / above
            elif (edge(1, 0) and same(-1, 0) and same(-2, 0)) or (edge(0, 1) and same(0, -1) and same(0, -2)):
                out[y, x] = K[darker(k)]
    return out
