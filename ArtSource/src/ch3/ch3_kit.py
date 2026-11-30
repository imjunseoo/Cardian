"""Shared helpers for the chapter 3 hand-drawn set (main 2026-11-28: field props, murals, cards, yard_bg).
Everything is drawn in Python (no PixelLab, no Admurin) into ArtSource/ch3/ for review; nothing goes to Assets.

Colours: the Cardian 40 keys (px.K) plus the scrabling (Apollo) colours the outdoor field has used since 11-27,
registered here under two-letter keys so outdoor props can sit next to the repainted logs, rocks and ruins:
  Gy0..Gy9 grey · Bl0..Bl5 blue · Gr0..Gr5 green · Br0..Br5 brown · Or0..Or5 orange · Rd0..Rd5 red · Pu0..Pu5 purple
(verify.py accepts both for Field/ files). Indoor pieces (ruin rooms) use the Cardian 40 only, like their walls."""
import os, sys, math

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "ch2"))
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools"))
from rig import *            # noqa  (ch2_kit -> px *, numpy as np, dilate, capsule, ellipse, poly, shift, h2, paint)
import px

PREV3 = os.path.join(px.PREVIEWS, "ch3")
OUT3 = "ArtSource/ch3"
os.makedirs(PREV3, exist_ok=True)

_AP = {"grey": "Gy", "blue": "Bl", "green": "Gr", "brown": "Br", "orange": "Or", "red": "Rd", "purple": "Pu"}
_IDX = {c: i for i, c in enumerate(px.RGB)}


def _register(key, c):
    if c not in _IDX:
        _IDX[c] = len(px.RGB)
        px.RGB.append(c)
    px.K[key] = _IDX[c]


for _ln in open(os.path.join(px.ART_SRC, "palette", "scrabling_apollo.gpl"), encoding="utf-8"):
    _p = _ln.split()
    if len(_p) >= 4 and all(v.isdigit() for v in _p[:3]):
        _n = _p[3]
        _register(_AP[_n.rstrip("0123456789")] + _n[-1], tuple(int(v) for v in _p[:3]))


def key_of(i):
    """index -> key (Cardian single char or Apollo two-letter)"""
    for k, v in px.K.items():
        if v == i:
            return k
    return "?"


def as_index(rgba):
    """RGBA array -> index image (unknown colours are appended to px.RGB so they survive export as they are)"""
    out = np.full(rgba.shape[:2], T, np.int16)
    for y, x in zip(*np.nonzero(rgba[..., 3] > 127)):
        c = tuple(int(v) for v in rgba[y, x, :3])
        if c not in _IDX:
            _IDX[c] = len(px.RGB)
            px.RGB.append(c)
        out[y, x] = _IDX[c]
    return out


def load_ase(path, frame=0):
    """first (or given) frame of an .aseprite file, all visible layers flattened -> index image"""
    import verify
    meta, sheet = verify.inspect(path if os.path.isabs(path) else os.path.join(ROOT, path))
    f = meta["frames"][frame]["frame"]
    return as_index(np.ascontiguousarray(sheet[f["y"]:f["y"] + f["h"], f["x"]:f["x"] + f["w"]]))


def grid(w, h):
    ys, xs = np.mgrid[0:h, 0:w]
    return xs + 0.5, ys + 0.5


def ramp4(*keys):
    """paint() ramp as a list (works with the two-letter keys): outline, shadow, base, light"""
    return list(keys)


def tube(img, pts, radii, ramp, light=(-0.55, -0.75, 0.45), cut=None, grain=None, seed=0, outline=None, bands=None):
    """a round body along a polyline (pts, one radius per point), shaded as a cylinder lit from the top left.
    ramp = keys dark -> light (any length); grain = (key, list of normal offsets in -1..1) for bark furrows.
    cut(mask) -> mask lets the caller hide parts (in the ground). Returns the mask drawn."""
    H, W = img.shape
    X, Y = grid(W, H)
    P = np.array(pts, float)
    R = np.array(radii, float)
    if len(R) != len(P):                                          # (r_start, r_end) -> one per point
        R = np.linspace(R[0], R[-1], len(P))
    best = np.full((H, W), 1e9)
    nx = np.zeros((H, W)); ny = np.zeros((H, W)); rr = np.ones((H, W)); tt = np.zeros((H, W))
    seglen = np.hypot(*(P[1:] - P[:-1]).T)
    acc = np.concatenate([[0], np.cumsum(seglen)])
    for i in range(len(P) - 1):
        a, b = P[i], P[i + 1]
        d = b - a
        L2 = max(d @ d, 1e-9)
        t = np.clip(((X - a[0]) * d[0] + (Y - a[1]) * d[1]) / L2, 0, 1)
        cx, cy = a[0] + t * d[0], a[1] + t * d[1]
        dist = np.hypot(X - cx, Y - cy)
        r = R[i] + (R[i + 1] - R[i]) * t
        m = dist / r < best
        best = np.where(m, dist / r, best)
        nx = np.where(m, (X - cx) / np.maximum(dist, 1e-6), nx)
        ny = np.where(m, (Y - cy) / np.maximum(dist, 1e-6), ny)
        tt = np.where(m, acc[i] + t * seglen[i], tt)
        # side of the curve (sign of the cross product) for the furrows
        rr = np.where(m, np.sign(d[0] * (Y - cy) - d[1] * (X - cx)) * dist / r, rr)
    mask = best <= 1.0
    if cut is not None:
        mask = cut(mask)
    s = np.clip(best, 0, 1)
    if bands:
        # pixel-art cylinder: lit band along the top-left edge, body, dark band along the bottom-right edge
        L2 = np.array(light[:2], float); L2 /= np.linalg.norm(L2)
        val = (nx * L2[0] + ny * L2[1]) * s
        idx = np.zeros_like(val, int)
        for i, th in enumerate(bands):
            idx[val > th] = i + 1
        idx = np.minimum(idx, len(ramp) - 1)
    else:
        nz = np.sqrt(np.maximum(0, 1 - s * s))
        L = np.array(light, float); L /= np.linalg.norm(L)
        lam = (nx * s) * L[0] + (ny * s) * L[1] + nz * L[2]
        lv = np.clip((lam + 0.25) / 1.15, 0, 0.999)
        idx = (lv * len(ramp)).astype(int)
    for i, k in enumerate(ramp):
        img[mask & (idx == i)] = K[k]
    if grain:
        gk, offs = grain
        for o in offs:
            band = mask & (np.abs(rr - o) < 0.11)
            dash = ((tt.astype(int) + seed + int(o * 7)) % 7) < 5
            img[band & dash & (idx <= len(ramp) - 2)] = K[gk]
    if outline:
        rim = dilate(mask, 1, diag=False) & ~mask & (img < 0)
        img[rim] = K[outline]
    return mask


def ol(img, key="1", diag=False):
    """outline only into empty pixels"""
    m = img >= 0
    rim = dilate(m, 1, diag=diag) & ~m
    img[rim] = K[key]
    return img


def put_pts(img, pts, key):
    for x, y in pts:
        put(img, int(x), int(y), key)


def stand_check(img, name):
    """Stand() puts the bottom centre of the *visible* picture 3px below the cell centre. Report where that is."""
    x0, y0, x1, y1 = bbox(img)
    return f"{name}: {img.shape[1]}x{img.shape[0]}, visible x {x0}-{x1} (centre {(x0 + x1 + 1) / 2:.1f}), bottom row {y1}"


def save_prop(name, img, layer="prop"):
    a = Asset(f"{OUT3}/{name}.aseprite", img.shape[1], img.shape[0], [layer])
    a.add({layer: img})
    export(a, "ch3", previews=False)
    return a


def zoom(img, s=4, bg=(118, 112, 108)):
    return scaled(img, s, bg=bg)


def h(x, y, s=0):
    v = (int(x) * 73856093) ^ (int(y) * 19349663) ^ (int(s) * 83492791)
    return ((v >> 5) ^ (v >> 13)) & 0xFFFF
