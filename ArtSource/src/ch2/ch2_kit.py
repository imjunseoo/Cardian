"""Shared helpers for the chapter 2 first-pass art (ArtSource/src/ch2/, the "dot first-pass" session,
2026-11-26, request ArtSource/requests/ch2_new_art.md). Everything is drawn in Python on the fixed Cardian
palette (no PixelLab). Hand-over / polish = the dot session."""
import os, sys, math

HERE = os.path.dirname(os.path.abspath(__file__))
for d in ("../../tools", "../enemies", "../characters", "../field", "../portraits", "../environment"):
    sys.path.insert(0, os.path.join(HERE, d))
import numpy as np
from PIL import Image
from px import *            # noqa
import px

PREV = os.path.join(px.PREVIEWS, "ch2")
BG = (214, 204, 228)
INK = ("0", "1")


def ink_mask(img):
    return np.isin(img, [K[k] for k in INK])


def components(mask, conn8=True):
    """connected components of a bool mask -> list of bool masks (largest first)"""
    H, W = mask.shape
    seen = np.zeros_like(mask)
    out = []
    offs = [(-1, 0), (1, 0), (0, -1), (0, 1)]
    if conn8:
        offs += [(-1, -1), (1, -1), (-1, 1), (1, 1)]
    for y, x in zip(*np.where(mask)):
        if seen[y, x]:
            continue
        comp = np.zeros_like(mask)
        st = [(y, x)]
        seen[y, x] = True
        while st:
            cy, cx = st.pop()
            comp[cy, cx] = True
            for dy, dx in offs:
                ny, nx = cy + dy, cx + dx
                if 0 <= ny < H and 0 <= nx < W and mask[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True
                    st.append((ny, nx))
        out.append(comp)
    out.sort(key=lambda c: -int(c.sum()))
    return out


def dilate(m, n=1, diag=True):
    out = m.copy()
    for _ in range(n):
        p = np.pad(out, 1)
        g = p[1:-1, 1:-1] | p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
        if diag:
            g |= p[:-2, :-2] | p[:-2, 2:] | p[2:, :-2] | p[2:, 2:]
        out = g
    return out


def close_outline(img, key="0"):
    """transparent pixels touching a non-ink colour get the ink outline"""
    out = img.copy()
    inner = (img >= 0) & ~ink_mask(img)
    near = dilate(inner, 1, diag=False)
    out[(img < 0) & near] = K[key]
    return out


def drop_specks(img, max_size=3):
    """remove detached opaque blobs of <= max_size pixels"""
    out = img.copy()
    comps = components(img >= 0)
    for c in comps[1:]:
        if c.sum() <= max_size:
            out[c] = T
    return out


def pts_line(x0, y0, x1, y1):
    x0, y0, x1, y1 = (int(round(v)) for v in (x0, y0, x1, y1))
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    pts = []
    while True:
        pts.append((x0, y0))
        if (x0, y0) == (x1, y1):
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy; x0 += sx
        if e2 <= dx:
            err += dx; y0 += sy
    return pts


def sheet(rows, path, s=4, bg=BG, label=True, pad=2):
    """rows: [(label, [frames...])] -> one png"""
    imgs = [strip(fr, s, bg, pad=pad, labels=[f"{n} {i + 1}" for i in range(len(fr))] if label else None)
            for n, fr in rows]
    W = max(im.width for im in imgs)
    H = sum(im.height for im in imgs)
    out = Image.new("RGBA", (W, H), bg + (255,))
    y = 0
    for im in imgs:
        out.alpha_composite(im, (0, y))
        y += im.height
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return path


def crop_sheet(rows, path, box, s=5, bg=BG, cols=None):
    """compact look-sheet: every frame cropped to box=(x0,y0,x1,y1), tags as rows, no labels"""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    n = cols or max(len(fr) for _, fr in rows)
    out = Image.new("RGBA", (n * (w * s + 2) + 2, len(rows) * (h * s + 2) + 2), bg + (255,))
    for r, (_, fr) in enumerate(rows):
        for c, f in enumerate(fr):
            out.alpha_composite(scaled(f[y0:y1, x0:x1], s), (2 + c * (w * s + 2), 2 + r * (h * s + 2)))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return path


def fill_slits(img, min_run=3, key="0"):
    """verify rule: no 1 px see-through slit (transparent, opaque on both sides) >= 3 long. Close them with ink."""
    out = img.copy()
    a = img >= 0
    lr = np.zeros_like(a); lr[:, 1:-1] = ~a[:, 1:-1] & a[:, :-2] & a[:, 2:]
    ud = np.zeros_like(a); ud[1:-1, :] = ~a[1:-1, :] & a[:-2, :] & a[2:, :]
    h, w = a.shape
    for x in range(w):
        run = 0
        for y in range(h + 1):
            if y < h and lr[y, x]:
                run += 1
            else:
                if run >= min_run:
                    out[y - run:y, x] = K[key]
                run = 0
    for y in range(h):
        run = 0
        for x in range(w + 1):
            if x < w and ud[y, x]:
                run += 1
            else:
                if run >= min_run:
                    out[y, x - run:x] = K[key]
                run = 0
    return out
