"""fxkit.py - FX helpers on top of the shared ArtSource/tools/px.py (palette, Asset, export).

The shared px.py is owned by the dot session; we only import it and redirect its
preview/tmp folders into ArtSource/fx so nothing is written outside our area.
"""
from __future__ import annotations

import math
import os
import sys

import numpy as np

FX_DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(FX_DIR, "..", "tools"))
import px  # noqa: E402
from px import K, KEYS, RGB, T, blank, blit, put, get, line, Asset, parse  # noqa: E402,F401

px.PREVIEWS = os.path.join(FX_DIR, "previews")
px.TMP = os.path.join(FX_DIR, "tmp")
PREVIEWS = px.PREVIEWS

# preview backgrounds (not palette: only for looking)
BG_WORLD = (35, 86, 90)    # forest teal (p)
BG_UI = (28, 26, 46)       # deep navy (1)


def export(a: Asset, category="", s=4):
    return px.export(a, category, s=s)


# ---------------------------------------------------------------- primitives
def P(img, x, y, key):
    """put that ignores '.' and clips."""
    if key is None:
        return
    put(img, int(x), int(y), key)


def disc(img, cx, cy, r, key, fuzz=0.6):
    h, w = img.shape
    ys, xs = np.mgrid[0:h, 0:w]
    m = (xs - cx) ** 2 + (ys - cy) ** 2 <= r * r + r * fuzz
    img[m] = K[key]
    return img


def ring(img, cx, cy, r_out, r_in, key, fuzz=0.6, arc=None):
    """filled annulus r_in < d <= r_out. arc=(deg0,deg1) limits to an angle range (0 = right, 90 = down)."""
    h, w = img.shape
    ys, xs = np.mgrid[0:h, 0:w]
    d2 = (xs - cx) ** 2 + (ys - cy) ** 2
    m = (d2 <= r_out * r_out + r_out * fuzz) & (d2 > r_in * r_in + r_in * fuzz)
    if arc is not None:
        a = np.degrees(np.arctan2(ys - cy, xs - cx)) % 360
        a0, a1 = arc[0] % 360, arc[1] % 360
        m &= ((a >= a0) & (a <= a1)) if a0 <= a1 else ((a >= a0) | (a <= a1))
    img[m] = K[key]
    return img


def circle(img, cx, cy, r, key, arc=None):
    """1px midpoint circle outline (integer centre)."""
    x, y, err = r, 0, 1 - r
    pts = set()
    while x >= y:
        for px_, py_ in ((x, y), (y, x), (-y, x), (-x, y), (-x, -y), (-y, -x), (y, -x), (x, -y)):
            pts.add((px_, py_))
        y += 1
        if err < 0:
            err += 2 * y + 1
        else:
            x -= 1
            err += 2 * (y - x) + 1
    for dx, dy in pts:
        if arc is not None:
            a = math.degrees(math.atan2(dy, dx)) % 360
            a0, a1 = arc[0] % 360, arc[1] % 360
            if not ((a0 <= a <= a1) if a0 <= a1 else (a >= a0 or a <= a1)):
                continue
        P(img, cx + dx, cy + dy, key)
    return img


def ray(img, x0, y0, deg, r0, r1, keys):
    """straight ray from radius r0 to r1 at angle deg (0 = right, 90 = down).
    keys: colours from inner to outer end (spread evenly)."""
    n = max(1, int(round(r1 - r0)))
    for i in range(n + 1):
        r = r0 + (r1 - r0) * i / n
        x = x0 + r * math.cos(math.radians(deg))
        y = y0 + r * math.sin(math.radians(deg))
        k = keys[min(len(keys) - 1, int(i / (n + 1) * len(keys)))]
        P(img, round(x), round(y), k)
    return img


def twinkle(img, x, y, size, core="W", arm="C", tip=None):
    """4-point sparkle: size 0 = dot, 1 = plus, 2 = plus with long arms."""
    P(img, x, y, core)
    if size >= 1:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            P(img, x + dx, y + dy, arm)
    if size >= 2:
        for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
            P(img, x + dx, y + dy, tip or arm)
    return img


def crescent(w, h, cx, cy, rx, ry, th0, th1, thick, bands, head_bias=0.65, taper=1.0, rot=0.0, head_pow=0.5,
             wrap=False):
    """Elliptic crescent (sword smear). Outer edge lies on ellipse (rx, ry) rotated by `rot` deg (clockwise
    on screen); thickness inward peaks near the head (th1). Angles in degrees in the ellipse frame,
    0 = right, +90 = down (screen). bands: colours from the outer edge inward, (key, fraction)."""
    img = blank(w, h)
    ys, xs = np.mgrid[0:h, 0:w]
    dx, dy = xs + 0.5 - cx, ys + 0.5 - cy
    r = math.radians(rot)
    ex = dx * math.cos(r) + dy * math.sin(r)
    ey = -dx * math.sin(r) + dy * math.cos(r)
    u, v = ex / rx, ey / ry
    rho = np.sqrt(u * u + v * v)
    th = np.degrees(np.arctan2(v, u))
    if wrap:
        th = np.where(th < 0, th + 360, th)
    s = (th - th0) / (th1 - th0)  # 0 at tail, 1 at head
    inside = (s >= 0) & (s <= 1)
    s = np.clip(s, 0, 1)
    # thickness profile: rises slowly from the tail, peaks at head_bias, drops fast at the head
    prof = np.where(s < head_bias, (s / head_bias) ** taper, np.clip((1 - s) / (1 - head_bias), 0, 1) ** head_pow)
    t = thick * prof
    depth = (1 - rho)  # 0 at outer edge
    m = inside & (depth >= 0) & (depth <= t) & (t > 0.02)
    rel = np.where(t > 0, depth / np.maximum(t, 1e-6), 1)
    acc = 0.0
    for key, frac in bands:
        sel = m & (rel >= acc) & (rel <= acc + frac + 1e-6)
        img[sel & (img < 0)] = K[key]
        acc += frac
    return img


def _ell(xs, ys, cx, cy, rx, ry, rot):
    dx, dy = xs + 0.5 - cx, ys + 0.5 - cy
    r = math.radians(rot)
    ex = dx * math.cos(r) + dy * math.sin(r)
    ey = -dx * math.sin(r) + dy * math.cos(r)
    return np.sqrt((ex / rx) ** 2 + (ey / ry) ** 2), np.degrees(np.arctan2(ey / ry, ex / rx))


def moon(w, h, outer, inner, bands, arc=None, cut_head=None):
    """Crescent = outer ellipse minus inner ellipse (each (cx, cy, rx, ry, rot)). Smooth inner contour,
    pointed tips where they meet. arc=(deg0, deg1) keeps only that angle range of the OUTER ellipse
    (deg0 < deg1, may exceed 180). bands: colours from the outer edge inward (key, fraction)."""
    img = blank(w, h)
    ys, xs = np.mgrid[0:h, 0:w]
    r1, a1 = _ell(xs, ys, *outer)
    r2, _ = _ell(xs, ys, *inner)
    m = (r1 <= 1.0) & (r2 > 1.0)
    if arc is not None:
        a = np.where(a1 < arc[0], a1 + 360, a1)
        m &= (a >= arc[0]) & (a <= arc[1])
    d_out = 1.0 - r1
    d_in = r2 - 1.0
    rel = d_out / np.maximum(d_out + d_in, 1e-6)
    acc = 0.0
    for key, frac in bands:
        sel = m & (rel >= acc - 1e-6) & (rel <= acc + frac + 1e-6) & (img < 0)
        img[sel] = K[key]
        acc += frac
    return img


def keep_largest_noise(img, min_neighbors=1):
    """remove isolated single pixels (no 4-neighbour) - used after procedural shapes."""
    out = img.copy()
    h, w = img.shape
    for y in range(h):
        for x in range(w):
            if img[y, x] < 0:
                continue
            n = 0
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                xx, yy = x + dx, y + dy
                if 0 <= xx < w and 0 <= yy < h and img[yy, xx] >= 0:
                    n += 1
            if n < min_neighbors:
                out[y, x] = T
    return out


def recolor_where(img, mask, key):
    img[mask & (img >= 0)] = K[key]
    return img


def shift(img, dx, dy):
    out = blank(img.shape[1], img.shape[0])
    blit(out, img, dx, dy)
    return out


def grid(text, w=None):
    return parse(text, pad=w)
