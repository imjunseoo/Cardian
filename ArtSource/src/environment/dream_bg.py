"""Dream backdrop — Assets/Art/Environment/dream_bg.aseprite (320x180, 1 frame), drawn here (no PixelLab).
For ch1_dream_1..8 (Docs/STORY/04_ch1_script.md 8-1): the script wants a BLACK screen with white lines and only
the red leaf red, and nothing explained in chapter 1. So the picture stays dark and quiet behind the text:
  sky  — ink black, a slightly lighter middle (ordered dither), so white text reads anywhere
  fog  — a faint pale band low in the frame ("white fog")
  tree — the red tree on the left third, dim red, roots spread; a tiny pale bundle between the roots (a hint)
  coat — far right, a navy coat hem barely lit, the upper body lost in the dark
  snow — a few cold white specks ("하얀 것이 ... 차갑다")
  leaf — the one bright red leaf, falling, near the middle
Layers are kept apart so the game can show them one line at a time (Individual Layers import); merged they
are the whole picture. The middle band (y 60-120, x 120-230) is left empty for the text.
Run: python ArtSource/src/environment/dream_bg.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from px import *

W_, H_ = 320, 180
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0


def dith(x, y, t):
    """True where an ordered dither of strength t (0..1) puts the lighter colour"""
    return BAYER[y % 4, x % 4] < t


def sky():
    img = blank(W_, H_)
    for y in range(H_):
        for x in range(W_):
            d = ((x - 160) / 170.0) ** 2 + ((y - 95) / 110.0) ** 2   # 0 middle .. ~1 corners
            t = max(0.0, 0.55 - d) * 1.1
            img[y, x] = K["1"] if dith(x, y, t) else K["0"]
    return img


def fog():
    """3 tiers so the edge fades in: sparse '1' first, then '2', then a few '3' at the heart"""
    img = blank(W_, H_)
    for y in range(96, 162):
        c = max(0.0, 1.0 - abs(y - 128) / 32.0) ** 1.5
        for x in range(W_):
            edge = min(1.0, min(x, W_ - 1 - x) / 90.0)
            t = c * edge
            if dith(x + 1, y + 2, (t - 0.55) * 1.6):
                img[y, x] = K["3"]
            elif dith(x + 2, y + 1, (t - 0.2) * 1.5):
                img[y, x] = K["2"]
            elif dith(x, y, t * 1.4):
                img[y, x] = K["1"]
    return img


def tree():
    img = blank(W_, H_)
    bx, by = 86, 132                            # trunk foot
    # trunk: 7 px at the foot -> 3 px at the crown, leaning a little right
    for y in range(by - 58, by + 1):
        k = (by - y) / 58.0
        w = int(round(7 - 4 * k))
        cx = bx + int(round(3 * k * k))
        for x in range(cx - w // 2, cx - w // 2 + w):
            img[y, x] = K["2"] if x > cx - w // 2 else K["3"]
    # roots spreading on the ground
    for sx, dx, ln in ((bx - 3, -1, 16), (bx + 3, 1, 18), (bx - 1, -1, 9), (bx + 2, 1, 10)):
        for i in range(ln):
            x = sx + dx * i
            y = by - (1 if i < ln // 3 else 0) + (i // 7)
            put(img, x, y, "2")
            if i < ln - 4:
                put(img, x, y - 1, "2")
    # branches
    for (x0, y0, x1, y1) in ((bx + 1, by - 40, bx - 18, by - 62), (bx + 2, by - 46, bx + 22, by - 66),
                             (bx + 2, by - 54, bx + 4, by - 76)):
        line(img, x0, y0, x1, y1, "2")
        line(img, x0 + 1, y0, x1 + 1, y1, "2")
    # crown: clusters of leaves, dim red with a darker lower right, a few lit leaves top left
    rng = np.random.default_rng(7)
    blobs = [(bx - 16, by - 70, 15), (bx + 4, by - 80, 17), (bx + 22, by - 70, 14), (bx - 2, by - 64, 13),
             (bx - 28, by - 60, 9), (bx + 32, by - 58, 9)]
    for y in range(H_):
        for x in range(W_):
            inside = None
            for cx, cy, r in blobs:
                d = ((x - cx) ** 2 + ((y - cy) * 1.25) ** 2) ** 0.5
                if d < r - 1 or (d < r + 1 and dith(x, y, 0.5)):
                    inside = (cx, cy, r, d)
                    break
            if inside is None:
                continue
            cx, cy, r, d = inside
            lit = ((cx - x) + (cy - y)) / (r * 1.4)          # +1 top left .. -1 bottom right
            if lit > 0.45 and dith(x, y, 0.6):
                k = "l"
            elif lit < -0.6 and d > r - 4:
                k = "i" if dith(x, y, 0.5) else "k"
            else:
                k = "k"
            img[y, x] = K[k]
    for _ in range(26):                               # a few lit leaves
        x, y = int(rng.integers(bx - 36, bx + 40)), int(rng.integers(by - 96, by - 52))
        if img[y, x] == K["k"] and img[y - 1, x] >= 0:
            img[y, x] = K["l"]
    # leaves on the ground around the roots
    for _ in range(18):
        x, y = int(rng.integers(bx - 30, bx + 34)), int(rng.integers(by - 1, by + 5))
        if img[y, x] < 0:
            img[y, x] = K["k"]
    # the bundle between the roots: pale cloth, a silver tuft (no face — nothing explained)
    bundle = parse("""
        ..dee..
        .deffe.
        defffed
        .dddd..""")
    blit(img, bundle, bx + 6, by - 4)
    return img


def coat():
    """far right: a tall figure walking, the coat hem lit faintly, the rest sinking into the dark"""
    img = blank(W_, H_)
    fx, fy = 262, 130                           # between the feet
    for y in range(fy - 52, fy + 1):
        k = (fy - y) / 52.0                      # 0 feet .. 1 shoulders
        half = int(round(4 + 7 * (1 - k) ** 1.5)) if y < fy - 6 else 0
        if y >= fy - 6:                          # boots
            for x in (fx - 4, fx - 3, fx + 2, fx + 3):
                img[y, x] = K["1"]
            continue
        show = 1.0 if k < 0.3 else 1.0 - (k - 0.3) * 2.2     # upper body fades out
        for x in range(fx - half, fx + half + 1):
            if show <= 0 or not dith(x, y, show):
                continue
            edge = x == fx - half
            img[y, x] = K["c"] if edge and k < 0.35 else (K["b"] if x < fx else K["a"])
    # the hem: a lit lower edge, swinging a little behind (walking right)
    hw = int(round(4 + 7 * (6 / 52.0) ** 0))
    for x in range(fx - 11, fx + 12):
        if img[fy - 7, x] >= 0:
            img[fy - 7, x] = K["c"] if x < fx + 4 else K["b"]
    for i in range(5):
        put(img, fx - 12 - i // 2, fy - 8 - i, "c" if i < 2 else "b")
    return img


def snow():
    img = blank(W_, H_)
    rng = np.random.default_rng(19)
    n = 0
    while n < 34:
        x, y = int(rng.integers(4, W_ - 4)), int(rng.integers(4, H_ - 30))
        if 112 <= x <= 236 and 56 <= y <= 124:
            continue                              # keep the text band clear
        img[y, x] = K["e" if rng.random() < 0.6 else "d"]
        n += 1
    for x, y in ((40, 30), (212, 24), (288, 70)):  # three bigger flakes
        for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
            put(img, x + dx, y + dy, "d")
        put(img, x, y, "f")
    return img


def leaf():
    img = blank(W_, H_)
    lf = parse("""
        ..m.
        .mll
        mlkk
        .lk.""")
    blit(img, lf, 150, 40)
    return img


LAYERS = ["sky", "fog", "tree", "coat", "snow", "leaf"]


def main(build=True):
    a = Asset("Assets/Art/Environment/dream_bg.aseprite", W_, H_, LAYERS, preview_bg=(0, 0, 0))
    a.add({"sky": sky(), "fog": fog(), "tree": tree(), "coat": coat(), "snow": snow(), "leaf": leaf()}, 100)
    export(a, "environment", build=build, s=3)
    print("dream_bg", W_, "x", H_, LAYERS)


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
