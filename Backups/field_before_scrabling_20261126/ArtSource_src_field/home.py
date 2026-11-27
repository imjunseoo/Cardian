"""Riet's home, inside (main 2026-11-25, Docs/CH1_PLAN.md 5-5; user: "주인공의 집도 ... 안에 들어가서, 커스터마이징
가능한 집으로"). Drawn here in Python (no PixelLab — main: extra credits need the user's OK).

Floors  iso_floor_wood / _dark / _stone / _mat: 32x32 iso blocks like iso_grass (top diamond 16 + side 16),
        layer `tile`. The side (seen on the room's front edges) = the floor board edge + a stone foundation.
Walls   iso_wall_<plaster|wood|stone>_<l|r>[_win]: 32x48, layer `wall`. One piece = one back edge of one cell,
        40 px high, standing ON the floor's back edge row. Canvas column x / row y = the cell's tile column x /
        row y-40, i.e. put the wall's top-left 40 px above the floor tile's top-left (same x). The cell's TOP
        CORNER (the tile's (16, 0) point) is the wall canvas point (16, 40).
        _l = the gx=0 side (tile columns 0-15, top corner -> left corner), faces +gx -> the shaded side.
        _r = the gy=0 side (tile columns 16-31, top corner -> right corner), faces +gy -> the lit side.
Furniture home_*: layer `prop`. Canvas bottom centre = the FRONT (lowest) CORNER of the footprint (the bottom
        corner of its front cell), like the buildings — NOT the 1-cell prop foot (cell centre + 3 px): flat
        rugs and the bed have to cover their cells exactly. _b = the same piece turned a quarter (gx <-> gy),
        drawn again (not mirrored), so the light still comes from the top left.
Run: python ArtSource/src/field/home.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
from iso_tiles import block_mask
from village import iso_uv, _h

# the shaded side of anything (faces +gx): one step down its ramp
SHADE = {"7": "6", "6": "5", "5": "4", "4": "3", "3": "2", "2": "1", "1": "0",
         "W": "f", "f": "e", "e": "d", "d": "c", "c": "b", "b": "a", "a": "1",
         "h": "g", "g": "j", "j": "i", "i": "2", "n": "h", "m": "l", "l": "k", "k": "i",
         "s": "t", "t": "u", "u": "v", "v": "2", "x": "w", "w": "r", "r": "q", "q": "p", "p": "o", "o": "1",
         "z": "y", "y": "p", "C": "B", "B": "A", "A": "b", "8": "9", "9": "4"}


def shade(k, n=1):
    for _ in range(n):
        k = SHADE.get(k, k)
    return k


# ------------------------------------------------------------------ floors
def _side_key(mat, left, d, x):
    """block side pixel: d = 1..16 rows under the top edge. 2 rows of floor edge, then a stone foundation."""
    edge = {"wood": "j", "dark": "i", "stone": "5"}[mat]
    if d <= 2:
        k = edge if d == 1 else shade(edge)
    else:
        row = (d - 3) // 5                     # foundation courses 5 px high
        joint = (d - 3) % 5 == 4 or (x + 4 * (row % 2)) % 8 == 0
        k = "2" if joint else ("4" if _h(x // 8, row, 3) % 3 == 0 else "3")
        if d == 16:
            k = "1"
    return k if left else shade(k)


def floor(mat="wood", mat_rug=False):
    """calm tops (every cell repeats the same tile, so nothing may stand out on a 32 px lattice):
    boards = one tone, a soft joint between boards, short dark board ends, a few grain pixels;
    stone = one slab tone, soft joints, a few lighter specks."""
    top, side = block_mask(16)
    img = blank(32, 32)
    base, joint, end, grain = {"wood": ("g", "j", "i", "j"), "dark": ("i", "2", "1", "v"),
                               "stone": ("5", "4", "3", "6")}[mat]
    for y in range(32):
        for x in range(32):
            if top[y, x]:
                u, v = iso_uv(x, y)
                if mat == "stone":            # 2x2 slabs per cell, running bond on odd rows
                    su, sv = u * 2, v * 2
                    iv = int(np.floor(sv))
                    su += 0.5 * (iv % 2)
                    iu = int(np.floor(su))
                    du, dv = su - iu, sv - iv
                    k = joint if (du < 0.09 or dv < 0.09) else (grain if _h(x, y, 9) % 19 == 0 else base)
                else:                         # 4 boards per cell along gx, ends staggered
                    bv = v * 4
                    ib = int(np.floor(bv + 1e-6))
                    ends = (0.0, 0.5, 0.25, 0.75)[ib % 4]
                    fu = (u - ends) % 1.0
                    if bv - ib < 0.25 - 1e-6:
                        k = joint
                    elif fu * 32 < 1 - 1e-6:
                        k = end
                    elif _h(int(fu * 16), ib, 8) % 11 == 0 and 0.5 < bv - ib < 0.8:
                        k = grain
                    else:
                        k = base
                img[y, x] = K[k]
            elif side[y, x]:
                edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
                img[y, x] = K[_side_key(mat, side[y, x] == 1, y - edge, x)]
    if mat_rug:                               # door mat: a woven red mat in the middle of the cell
        for y in range(16):
            for x in range(32):
                if not top[y, x]:
                    continue
                u, v = iso_uv(x, y)
                if 0.16 <= u <= 0.84 and 0.2 <= v <= 0.8:
                    edge_d = min(u - 0.16, 0.84 - u, v - 0.2, 0.8 - v)
                    if edge_d < 0.07:
                        k = "k"
                    elif int(u * 16) % 3 == 0:
                        k = "n" if 0.4 <= v <= 0.6 else "m"
                    else:
                        k = "l"
                    img[y, x] = K[k]
    return img


def floors():
    return {"iso_floor_wood": floor("wood"), "iso_floor_dark": floor("dark"), "iso_floor_stone": floor("stone"),
            "iso_floor_mat": floor("wood", mat_rug=True)}


# ------------------------------------------------------------------ walls
WALL_H = 40


def wall_key(mat, t, h, win):
    """lit colour of wall-local point t (0..15 along the wall), h (0..39 up from the floor edge)"""
    if win:   # window: frame t 3..11, h 15..31 (1 px), cross bars at t 7 / h 23, sill under it
        if 2 <= t <= 12 and h == 14:
            return "h"
        if 2 <= t <= 12 and h == 13:
            return "g"
        if 3 <= t <= 11 and 15 <= h <= 31:
            if t in (3, 7, 11) or h in (15, 23, 31):
                return "i"
            # glass: soft sky, a light streak from the top left
            s = (t - 3) + (31 - h)
            if s in (8, 9):
                return "f"
            if (t, h) in ((4, 30), (8, 22)):
                return "W"
            return "e" if h > 23 else "d"
    if h >= WALL_H - 4:                            # top beam
        return "j" if h == WALL_H - 1 else "i"
    if mat == "plaster":
        if h <= 1:
            return "i" if h == 0 else "j"          # skirting
        if h <= 11:                                # wainscot boards
            return "i" if t % 4 == 0 else ("g" if h < 11 else "h")
        if h == 12:
            return "i"
        if h == 13:
            return "j"                             # rail
        if h == WALL_H - 5:
            return "6"                             # shadow under the beam
        return "6" if _h(t, h, 21) % 17 == 0 else "7"
    if mat == "wood":
        if h <= 1:
            return "i"
        row = (h - 2) // 5
        if (h - 2) % 5 == 4:
            return "i"                             # board joint
        if (t + 7 * row) % 16 == 0:
            return "i"                             # board end
        if (h - 2) % 5 == 3:
            return "g"                             # lit upper edge of each board
        return "j"
    if mat == "stone":
        if h <= 1:
            return "3"
        row = (h - 2) // 6
        if (h - 2) % 6 == 5:
            return "3"
        if (t + 4 * (row % 2)) % 8 == 0:
            return "3"
        tone = _h((t + 4 * (row % 2)) // 8, row, 41) % 4
        if (h - 2) % 6 == 4:
            return "6"                             # lit top of each stone
        return "4" if tone == 0 else "5"
    raise ValueError(mat)


def wall(mat, side, win=False):
    img = blank(32, WALL_H + 8)
    cols = range(0, 16) if side == "l" else range(16, 32)
    for x in cols:
        b = WALL_H + ((15 - x) // 2 if side == "l" else (x - 16) // 2)
        t = 15 - x if side == "l" else x - 16
        for h in range(WALL_H):
            k = wall_key(mat, t, h, win)
            img[b - h, x] = K[shade(k) if side == "l" else k]
    return img


def walls():
    out = {}
    for mat in ("plaster", "wood", "stone"):
        for s in ("l", "r"):
            out[f"iso_wall_{mat}_{s}"] = wall(mat, s)
            out[f"iso_wall_{mat}_{s}_win"] = wall(mat, s, True)
    return out


# ------------------------------------------------------------------ furniture
class Iso:
    """Boxes in footprint-local units: a along gx, b along gy, 16 units = 1 cell; z in px up.
    rot=True = the _b piece: local a / b swapped (gx <-> gy). Faces are lit in WORLD terms: the +gy face (L)
    as drawn, the +gx face (R) one step darker (SHADE), so a turned piece keeps the top-left light.
    Colour spec per box: a key, or dict(top=, front=, side=) of keys / fn(p, q) -> key|None where
    top -> (a, b), front (the local +b face) -> (a, z), side (the local +a face) -> (b, z)."""

    def __init__(self, W, D, rot=False, zmax=64):
        self.rot = rot
        wa, wb = (D, W) if rot else (W, D)
        self.wa, self.wb = wa * 16, wb * 16
        self.pad = 3
        self.OX = self.wb + self.pad
        self.OY = zmax + self.pad
        self.img = blank(self.wa + self.wb + 2 * self.pad, zmax + (self.wa + self.wb) // 2 + 2 * self.pad)

    def world(self, a, b):
        return (b, a) if self.rot else (a, b)

    def scr(self, a, b, z):
        """local point -> canvas (x, y) (float)"""
        A, B = self.world(a, b)
        return self.OX + (A - B), self.OY + (A + B) / 2.0 - z

    @staticmethod
    def _spec(spec, face):
        if isinstance(spec, str):
            return spec
        return spec.get(face, spec.get("all"))

    def box(self, a0, a1, b0, b1, z0, z1, spec):
        A0, B0 = self.world(a0, b0)
        A1, B1 = self.world(a1, b1)
        A0, A1 = min(A0, A1), max(A0, A1)
        B0, B1 = min(B0, B1), max(B0, B1)
        H, Wd = self.img.shape
        e = 1e-6

        def paint(face_world, fn_of):
            for py in range(H):
                for px_ in range(Wd):
                    X, Y = px_ + 0.5 - self.OX, py + 0.5 - self.OY
                    r = fn_of(X, Y)
                    if r is None:
                        continue
                    face_local, p, q = r
                    sp = self._spec(spec, face_local)
                    if sp is None:
                        continue
                    k = sp(p, q) if callable(sp) else sp
                    if k is None:
                        continue
                    if face_world == "R":
                        k = shade(k)
                    self.img[py, px_] = K[k]

        def right(X, Y):   # world a = A1
            B = A1 - X
            z = (A1 + B) / 2.0 - Y
            if B0 - e <= B < B1 - e and z0 - e <= z < z1 - e:
                return ("front", (B, z)) if self.rot else ("side", (B, z))
            return None

        def left(X, Y):    # world b = B1
            A = X + B1
            z = (A + B1) / 2.0 - Y
            if A0 - e <= A < A1 - e and z0 - e <= z < z1 - e:
                return ("side", (A, z)) if self.rot else ("front", (A, z))
            return None

        def top(X, Y):     # z = z1
            Y2 = Y + z1
            A, B = Y2 + X / 2.0, Y2 - X / 2.0
            if A0 - e <= A < A1 - e and B0 - e <= B < B1 - e:
                la, lb = (B, A) if self.rot else (A, B)
                return ("top", (la, lb))
            return None

        for face_world, f in (("R", right), ("L", left), ("T", top)):
            paint(face_world, lambda X, Y, f=f: (lambda r: None if r is None else (r[0], *r[1]))(f(X, Y)))
        return self

    def stamp(self, art, a, b, z, dx=0, dy=0):
        """blit an ASCII sprite so its bottom centre sits on the local point (a, b, z)"""
        x, y = self.scr(a, b, z)
        h, w = art.shape
        blit(self.img, art, int(round(x - w / 2.0)) + dx, int(round(y)) - h + dy)
        return self

    def finish(self, key="1"):
        img = outline(self.img, key)
        fx = self.OX + self.wa - self.wb
        fy = self.OY + (self.wa + self.wb) // 2 - 1
        return img, fx, fy


def anchor_frames(frames, fx, fy):
    """village.anchor_bottom for several frames with one common box"""
    union = np.zeros_like(frames[0], bool)
    for f in frames:
        union |= f >= 0
    ys, xs = np.where(union)
    assert ys.max() <= fy, ("art below the anchor row", ys.max(), fy)
    half = max(fx - xs.min(), xs.max() + 1 - fx)
    return [f[ys.min():fy + 1, fx - half:fx + half].copy() if fx - half >= 0 else None for f in frames]


def done(iso, key="1"):
    img, fx, fy = iso.finish(key)
    pad = 40
    big = np.full((img.shape[0], img.shape[1] + 2 * pad), T, np.int16)
    big[:, pad:pad + img.shape[1]] = img
    return anchor_frames([big], fx + pad, fy)[0]


# wood colour sets: light (tables, chairs, desk, shelf) / dark (bed frame, trunk)
LW = {"top": "g", "front": "j", "side": "j"}
DW = {"top": "j", "front": "i", "side": "i"}


def rim(spec, edge_key, a1=None, b1=None):
    """top colour with a lit 1-unit rim along the front edges (local a = a1 / b = b1)"""
    base = spec["top"] if isinstance(spec, dict) else spec

    def f(a, b):
        if (b1 is not None and b >= b1 - 1) or (a1 is not None and a >= a1 - 1):
            return edge_key
        return base
    d = dict(spec) if isinstance(spec, dict) else {"all": spec}
    d["top"] = f
    return d


def legs(iso, a0, a1, b0, b1, z1, w=2, spec=None, back=True, front=True):
    spec = spec or DW
    if back:
        iso.box(a0, a0 + w, b0, b0 + w, 0, z1, spec).box(a1 - w, a1, b0, b0 + w, 0, z1, spec)
    if front:
        iso.box(a0, a0 + w, b1 - w, b1, 0, z1, spec).box(a1 - w, a1, b1 - w, b1, 0, z1, spec)


def bed(rot=False):
    """1 x 2 (gx x gy): headboard at the back (gy = 0 end), quilt over the front two thirds"""
    s = Iso(1, 2, rot)
    s.box(1, 15, 0.5, 3, 0, 21, rim(DW, "j", b1=3))                 # headboard
    s.box(1, 3, 0.5, 3, 21, 23, "j").box(13, 15, 0.5, 3, 21, 23, "j")   # its post caps
    legs(s, 1.5, 14.5, 3, 30, 6, front=False)
    s.box(1.5, 14.5, 3, 29, 3, 7, DW)                                 # frame
    s.box(2, 14, 3, 28.5, 7, 10, {"top": "7", "front": "6", "side": "6"})   # mattress / sheet
    s.box(3, 13, 4, 9, 10, 13, {"top": "W", "front": "7", "side": "7"})     # pillow

    def quilt_top(a, b):
        if b < 13:
            return "7"                                                 # sheet folded over the quilt
        if b < 14:
            return "6"
        ia, ib = int((a - 1.5) // 4), int((b - 14) // 4)
        if (a - 1.5) % 4 < 0.6 or (b - 14) % 4 < 0.6:
            return "h"                                                 # stitching
        return "c" if (ia + ib) % 2 == 0 else "b"

    def quilt_side(p, z):
        return "h" if z < 7 else "c"
    s.box(1.5, 14.5, 11, 29, 6, 11, {"top": quilt_top, "front": quilt_side, "side": quilt_side})
    s.box(1, 15, 28.5, 31, 0, 13, rim(DW, "j", b1=31))               # footboard
    return done(s)


def table():
    s = Iso(1, 1)
    legs(s, 2.5, 13.5, 2.5, 13.5, 11, spec=LW)
    s.box(3.5, 12.5, 3.5, 12.5, 8, 11, LW)                             # apron
    s.box(1.5, 14.5, 1.5, 14.5, 11, 13, rim(LW, "h", a1=14.5, b1=14.5))   # top
    s.box(9, 11.5, 5, 7.5, 13, 17, {"top": "c", "front": "e", "side": "e"})   # mug
    s.box(9.5, 11, 5.5, 7, 16, 17, "j")                                 # tea in it
    return done(s)


def chair(rot=False, back_near=False):
    """faces +gy (_b: +gx); the back is on the far side.
    back_near (main 2026-11-25: a chair on the table's +gx side sat with its back to the table) ->
    _c faces -gy, _d faces -gx: the back is on the near side, toward the viewer."""
    s = Iso(1, 1, rot)
    if not back_near:
        s.box(4, 5.5, 4, 5.5, 0, 22, LW).box(10.5, 12, 4, 5.5, 0, 22, LW)   # back posts (= back legs)
        s.box(5.5, 10.5, 4.3, 5.3, 17, 21, LW).box(5.5, 10.5, 4.3, 5.3, 12, 14, LW)   # back rails
        s.box(4, 5.5, 10.5, 12, 0, 7, LW).box(10.5, 12, 10.5, 12, 0, 7, LW)  # front legs
        s.box(3.5, 12.5, 5, 12.5, 7, 9, rim(LW, "h", b1=12.5))              # seat
        return done(s)
    s.box(4, 5.5, 4, 5.5, 0, 7, LW).box(10.5, 12, 4, 5.5, 0, 7, LW)      # front legs (far side now)
    s.box(3.5, 12.5, 3.5, 11, 7, 9, rim(LW, "h", b1=11))                # seat
    s.box(4, 5.5, 10.5, 12, 0, 22, LW).box(10.5, 12, 10.5, 12, 0, 22, LW)   # back posts (near side)
    s.box(5.5, 10.5, 10.7, 11.7, 17, 21, LW).box(5.5, 10.5, 10.7, 11.7, 12, 14, LW)   # back rails
    return done(s)


def trunk(rot=False, back=False):
    """front (lock) faces +gy (_b: +gx). back=True (_c / _d, main 2026-11-25: four turns) = the lock faces
    away (-gy / -gx): the side we see is the plain back with two hinges on the lid"""
    s = Iso(1, 1, rot)
    band = lambda a, b: "h" if (4 <= a < 5.5 or 10.5 <= a < 12) else None

    def body_front(a, z):
        if 4 <= a < 5.5 or 10.5 <= a < 12:
            return "g"
        if not back and 7.5 <= a < 8.5 and 5 <= z < 8:
            return "g"                                            # hasp
        return "i" if z > 7.5 else "j"

    def body_side(b, z):
        return "i" if z > 7.5 else "j"
    s.box(2, 14, 3, 13, 0, 8, {"top": "j", "front": body_front, "side": body_side})

    def lid_top(a, b):
        return "h" if (4 <= a < 5.5 or 10.5 <= a < 12) else ("g" if b >= 12.5 else "j")

    def lid_front(a, z):
        if back:
            if (6 <= a < 7.5 or 8.5 <= a < 10) and z < 9.5:
                return "c"                                               # hinges
        elif 7 <= a < 9 and z < 11:
            return "h"                                                   # lock plate
        return "g" if (4 <= a < 5.5 or 10.5 <= a < 12) else "i"
    s.box(1.5, 14.5, 2.5, 13.5, 8, 12, {"top": lid_top, "front": lid_front, "side": "i"})
    return done(s)


BOOKS = "lcqhkbmz"


def shelf(rot=False):
    """book / bottle shelf, back against the far wall (gy = 0 side; _b: gx = 0 side), open front +gy"""
    s = Iso(1, 1, rot)
    s.box(1, 15, 0, 1.5, 0, 34, {"all": "i", "front": "i"})            # back board
    s.box(1, 2.5, 0, 7, 0, 34, DW)                                      # left side board
    for z in (0, 11, 22):
        s.box(2.5, 13.5, 1.5, 7, z, z + 2, rim(DW, "j", b1=7))          # shelves
    # row 1: books
    x = 3
    for i, (w, hgt) in enumerate(((1.5, 8), (1.5, 7), (2, 8), (1.5, 6), (1.5, 8))):
        k = BOOKS[i]
        s.box(x, x + w, 2, 6, 2, 2 + hgt, {"top": "7", "front": k, "side": k})
        x += w + 0.25
    s.box(x + 0.5, x + 4, 2, 6, 2, 4, {"top": "l", "front": "k", "side": "k"})   # a book lying flat
    # row 2: a book leaning + two bottles
    for i, (w, hgt) in enumerate(((1.5, 7), (1.5, 8))):
        s.box(3 + i * 1.75, 4.5 + i * 1.75, 2, 6, 13, 13 + hgt, {"top": "7", "front": BOOKS[5 + i], "side": BOOKS[5 + i]})
    s.box(8, 10, 3, 5, 13, 19, {"top": "B", "front": "A", "side": "A"}).box(8.5, 9.5, 3.5, 4.5, 19, 21, "g")
    s.box(11, 13, 3, 5, 13, 18, {"top": "w", "front": "q", "side": "q"}).box(11.5, 12.5, 3.5, 4.5, 18, 20, "g")
    # row 3: jar + small box
    s.box(4, 7, 2.5, 5.5, 24, 28, {"top": "7", "front": "e", "side": "e"}).box(4, 7, 2.5, 5.5, 28, 29, "j")
    s.box(9, 13, 2.5, 6, 24, 27, {"top": "h", "front": "g", "side": "g"})
    s.box(1, 15, 0, 7, 33, 35, rim(DW, "j", b1=7))                      # top board
    s.box(13.5, 15, 0, 7, 0, 33, DW)                                    # right side board
    return done(s)


def shelf_back(rot=False):
    """the shelf turned round (_c faces -gy, _d faces -gx): its plank back toward the viewer, contents hidden"""
    s = Iso(1, 1, rot)

    def back_face(a, z):
        if 16 <= z < 17.5:
            return "i"                                                   # cross batten
        return "i" if (a - 1) % 3.5 < 0.7 else "j"                       # vertical boards
    s.box(1, 15, 0, 7, 0, 33, {"top": "j", "front": back_face, "side": "i"})
    s.box(1, 15, 0, 7, 33, 35, rim(DW, "j", b1=7))
    return done(s)


def desk(rot=False):
    """2 x 1 writing desk against the far wall (gy = 0 side; _b: 1 x 2 against gx = 0), drawers on the right"""
    s = Iso(2, 1, rot)
    s.box(2, 4, 1.5, 3.5, 0, 13, LW).box(2, 4, 10, 12, 0, 13, LW)       # left legs

    def ped_front(a, z):
        if z < 1 or abs(z - 6.5) < 0.5 or z >= 12:
            return "i"
        if 25 <= a < 27 and (2.5 <= z < 4 or 8.5 <= z < 10):
            return "h"                                                   # knobs
        return "j"
    s.box(21, 30, 1.5, 12, 0, 13, {"top": "g", "front": ped_front, "side": "j"})   # drawer pedestal
    s.box(1, 31, 1, 13, 13, 15, rim(LW, "h", b1=13))                     # top
    s.box(5, 13, 4, 10, 15, 15.6, {"top": lambda a, b: "6" if int(a) == 9 else "7", "front": "6", "side": "6"})  # open book
    s.box(16, 18, 3, 5, 15, 18, {"top": "1", "front": "b", "side": "b"})          # ink pot
    s.stamp(parse("""
        W.
        W.
        .W
        .e"""), 17.5, 4, 18)                                             # quill
    s.box(25, 27, 3, 5, 15, 21, {"top": "f", "front": "f", "side": "e"})          # candle
    s.stamp(parse("""
        .h.
        hnh
        .n."""), 26, 4, 21)
    return done(s)


def stove_frames():
    """cast-iron stove, fire door on the +gy face, pipe up; 4 frames of fire (tag burn 4 x 120)"""
    FIRE = [
        ["..m.n.", ".mnhnm", "mnhWhn", "lmnhnm", "klmmlk"],
        [".n..m.", "mnhnm.", "nhWhnm", "mnhnml", "kllmlk"],
        ["...nm.", ".mnhnm", "mnhWnm", "lmnhml", "klmlkk"],
        [".m.n..", "nmhnm.", "mhWhnm", "lnhnml", "kkmllk"],
    ]
    frames = []
    for fr in FIRE:
        s = Iso(1, 1)
        for a, b in ((3, 3), (11.5, 3), (3, 11.5), (11.5, 11.5)):
            s.box(a, a + 1.5, b, b + 1.5, 0, 2, "2")                     # feet

        art = [row.ljust(6, ".") for row in fr]

        def front(a, z, art=art):
            if 5 <= a < 11 and 4 <= z < 10:
                if a < 5.6 or a >= 10.4 or z < 4.6 or z >= 9.4:
                    return "g"                                           # brass door ring
                c = art[min(4, int(9.4 - z))][min(5, int(a - 5.6))]
                return "0" if c == "." else c                            # fire window
            if 12.5 <= z < 13.5:
                return "g"
            return "3"
        s.box(3, 13, 3, 13, 2, 15, {"top": "4", "front": front, "side": lambda b, z: "g" if 12.5 <= z < 13.5 else "3"})
        s.box(2.5, 13.5, 2.5, 13.5, 15, 17, rim({"top": "3", "front": "2", "side": "2"}, "4", a1=13.5, b1=13.5))
        s.box(6.5, 9.5, 4.5, 7.5, 17, 46, {"all": lambda p, z: "g" if 30 <= z < 32 else "3", "top": "1"})  # pipe
        frames.append(s.finish())
    fx, fy = frames[0][1], frames[0][2]
    return anchor_frames([f[0] for f in frames], fx, fy)


PLANT = """
.......w.......
......wrq......
..r...rqq..w...
.wrq..rqp.wrq..
.rqqp.qqp.rqp..
..qqqpqppqqp...
.rr.qqpqpqp.rw.
wrqq.pqpqp.rqqp
.qqqp.qpp.qqpp.
..pqqp.p.pqp...
....pppqppp....
.....ppppp.....
"""


def plant():
    s = Iso(1, 1)
    s.box(5, 11, 5, 11, 0, 7, {"top": "i", "front": "j", "side": "j"})      # pot
    s.box(4.5, 11.5, 4.5, 11.5, 7, 9, {"top": "i", "front": "m", "side": "m"})   # rim
    s.box(5.5, 10.5, 5.5, 10.5, 9, 9.5, "i")
    s.stamp(parse(PLANT), 8, 8, 8, dy=1)
    return done(s)


LAMP = """
...hhhh...
..hnnnnh..
..nnnnnh..
.hnnnnnhg.
.nnnnnnhg.
hhhhhhggg.
...nWWn...
"""


def lamp():
    s = Iso(1, 1)
    s.box(5.5, 10.5, 5.5, 10.5, 0, 2, {"top": "h", "front": "g", "side": "g"})   # foot
    s.box(7.5, 8.5, 7.5, 8.5, 2, 25, {"all": "h", "front": "g"})                # pole
    s.stamp(parse(LAMP), 8, 8, 24, dy=5)
    return done(s)


def rug():
    s = Iso(2, 2)

    def top(a, b):
        d = min(a - 3, 29 - a, b - 3, 29 - b)
        if d < 1.2:
            return "k"
        if d < 2.4:
            return "h"
        c = abs(a - 16) + abs(b - 16)                 # centre lozenge
        if c < 3:
            return "n"
        if c < 4.2:
            return "h"
        if c < 7.5:
            return "m"
        if c < 8.7:
            return "h"
        if d < 3.6:
            return "l"
        if (int(a) + int(b)) % 6 == 0 and d > 4.5 and c > 10:
            return "m"                                 # scattered diamonds
        return "l"
    s.box(3, 29, 3, 29, 0, 1, {"top": top, "front": "k", "side": "k"})
    return done(s, "i")


def rug_small():
    s = Iso(1, 1)

    def top(a, b):
        r = ((a - 8) ** 2 + (b - 8) ** 2) ** 0.5
        if r > 7.2:
            return None
        return "pqrq"[int(r / 1.7) % 4] if r > 1 else "w"
    s.box(1, 15, 1, 15, 0, 1, {"top": top, "front": lambda p, z: None, "side": lambda p, z: None})
    return done(s, "o")


def furniture():
    out = {"home_bed": bed(), "home_bed_b": bed(True), "home_table": table(),
           "home_chair": chair(), "home_chair_b": chair(True), "home_chair_c": chair(False, True),
           "home_chair_d": chair(True, True), "home_trunk": trunk(), "home_trunk_b": trunk(True),
           "home_trunk_c": trunk(False, True), "home_trunk_d": trunk(True, True),
           "home_shelf_c": shelf_back(False), "home_shelf_d": shelf_back(True),
           "home_shelf": shelf(), "home_shelf_b": shelf(True), "home_desk": desk(), "home_desk_b": desk(True),
           "home_plant": plant(), "home_lamp": lamp(), "home_rug": rug(), "home_rug_small": rug_small()}
    out["home_stove"] = stove_frames()
    return out


# footprint (gx, gy) of each piece
FOOT = {"home_bed": (1, 2), "home_bed_b": (2, 1), "home_desk": (2, 1), "home_desk_b": (1, 2), "home_rug": (2, 2)}


# ------------------------------------------------------------------ preview
def room_preview(art, out, plan, s=3, hero=None, floor_name="iso_floor_wood"):
    """plan: dict(w, h, wall_l [names per gy], wall_r [names per gx], items [(name, gx0, gy0, W, D)], door (gx, gy))"""
    draws = []
    W, D = plan["w"], plan["h"]
    cells = [(gx, gy) for gy in range(D) for gx in range(W)] + [plan["door"]]
    for gx, gy in cells:
        cx, cy = (gx - gy) * 16, (gx + gy) * 8
        name = "iso_floor_mat" if (gx, gy) == plan["door"] else plan.get("floor", floor_name)
        draws.append((-2, gx + gy, art[name], cx - 16, cy - 8))
    for gy, n in enumerate(plan["wall_l"]):
        cx, cy = (0 - gy) * 16, (0 + gy) * 8
        draws.append((-1, gy, art[n], cx - 16, cy - 8 - WALL_H))
    for gx, n in enumerate(plan["wall_r"]):
        cx, cy = (gx - 0) * 16, (gx + 0) * 8
        draws.append((-1, gx, art[n], cx - 16, cy - 8 - WALL_H))
    for name, gx0, gy0, w, d in plan["items"]:
        im = art[name] if not isinstance(art[name], list) else art[name][0]
        fx, fy = gx0 + w - 1, gy0 + d - 1
        cx, cy = (fx - fy) * 16, (fx + fy) * 8
        flat = name.startswith("home_rug")
        draws.append((-1.5 if flat else 0, fx + fy, im, cx - im.shape[1] // 2, cy + 8 - im.shape[0]))
    if hero is not None:
        img, gx, gy = hero
        cx, cy = (gx - gy) * 16, (gx + gy) * 8
        draws.append((0, gx + gy + 0.1, img, cx - img.shape[1] // 2, cy + 1 - img.shape[0]))
    xs = [d[3] for d in draws] + [d[3] + d[2].shape[1] for d in draws]
    ys = [d[4] for d in draws] + [d[4] + d[2].shape[0] for d in draws]
    ox, oy = -min(xs) + 6, -min(ys) + 6
    can = Image.new("RGBA", (max(xs) - min(xs) + 12, max(ys) - min(ys) + 12), (14, 12, 22, 255))
    for layer, depth, im, x, y in sorted(draws, key=lambda d: (d[0], d[1])):
        can.alpha_composite(to_rgba(im), (x + ox, y + oy))
    can.resize((can.width * s, can.height * s), Image.NEAREST).save(out)
    return out


def main(build=True):
    import field_chars
    for n, img in floors().items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, 32, ["tile"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    for n, img in walls().items():
        a = Asset(f"Assets/Art/Field/{n}.aseprite", 32, WALL_H + 8, ["wall"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    fur = furniture()
    for n, img in fur.items():
        frames = img if isinstance(img, list) else [img]
        h, w = frames[0].shape
        a = Asset(f"Assets/Art/Field/{n}.aseprite", w, h, ["prop"])
        if len(frames) > 1:
            a.tag("burn", frames, 120)
        else:
            a.add(frames[0], 100)
        export(a, "field", build=build, previews=len(frames) > 1)
        print(n, f"{w}x{h}", FOOT.get(n, (1, 1)))
    art = {**floors(), **walls(), **fur}
    hero = field_chars.heroine()[0][1][0]
    wl = ["iso_wall_plaster_l", "iso_wall_plaster_l_win", "iso_wall_plaster_l", "iso_wall_plaster_l",
          "iso_wall_plaster_l_win", "iso_wall_plaster_l", "iso_wall_plaster_l"]
    wr = ["iso_wall_plaster_r", "iso_wall_plaster_r", "iso_wall_plaster_r_win", "iso_wall_plaster_r",
          "iso_wall_plaster_r", "iso_wall_plaster_r_win", "iso_wall_plaster_r", "iso_wall_plaster_r"]
    start = [("home_bed", 1, 0, 1, 2), ("home_trunk", 3, 0, 1, 1), ("home_table", 4, 3, 1, 1),
             ("home_chair_b", 3, 3, 1, 1)]
    four = [("home_table", 4, 3, 1, 1), ("home_chair_b", 3, 3, 1, 1), ("home_chair", 4, 2, 1, 1),
            ("home_chair_d", 5, 3, 1, 1), ("home_chair_c", 4, 4, 1, 1)]
    print(room_preview(art, os.path.join(PREVIEWS, "field", "home_chairs4.png"),
                       dict(w=8, h=7, wall_l=wl, wall_r=wr, items=four, door=(8, 3)), s=3))
    print(room_preview(art, os.path.join(PREVIEWS, "field", "home_start.png"),
                       dict(w=8, h=7, wall_l=wl, wall_r=wr, items=start, door=(8, 3)), s=3, hero=(hero, 2, 2)))
    more = [("home_bed", 1, 0, 1, 2), ("home_shelf", 3, 0, 1, 1), ("home_desk", 4, 0, 2, 1),
            ("home_stove", 7, 0, 1, 1), ("home_chair", 5, 1, 1, 1), ("home_trunk_b", 0, 3, 1, 1),
            ("home_shelf_b", 0, 4, 1, 1), ("home_plant", 0, 6, 1, 1), ("home_rug", 3, 3, 2, 2),
            ("home_table", 6, 4, 1, 1), ("home_chair_b", 5, 4, 1, 1), ("home_lamp", 0, 0, 1, 1),
            ("home_rug_small", 6, 2, 1, 1), ("home_bed_b", 1, 6, 2, 1), ("home_desk_b", 7, 5, 1, 2),
            ("home_trunk", 3, 6, 1, 1), ("home_chair", 4, 6, 1, 1)]
    for mat, fl in (("plaster", "iso_floor_wood"), ("wood", "iso_floor_dark"), ("stone", "iso_floor_stone")):
        print(room_preview(art, os.path.join(PREVIEWS, "field", f"home_{mat}.png"),
                           dict(w=8, h=7, wall_l=[n.replace("plaster", mat) for n in wl],
                                wall_r=[n.replace("plaster", mat) for n in wr], items=more, door=(8, 3),
                                floor=fl), s=3, hero=(hero, 5, 3)))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
