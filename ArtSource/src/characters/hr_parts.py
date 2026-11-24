"""Heroine parts + rig helpers. Canvas 64x48, feet bottom-centre (x=32, y=47), facing RIGHT.
Parts carry their own (selective) outlines; limbs/sword are drawn procedurally per frame with
the same colours so every frame wears the identical outfit."""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from px import *
from pose import disc

W, H = 64, 48

# ---------------------------------------------------------------- head (12x11)
# silver-blue bob, near eye visible (blue), bangs sweep over the far eye, brass crescent pin.
HEAD = parse("""
...bbbbbb...
.bbfffeeebb.
bffWWffeeedb
bhfeeeeeeedb
bfgedesssdeb
bedee11ssdsv
bddessAssdsv
bdddstssssv.
bddbtssusv..
.bdbvtssv...
..b..vvv....
""")

# ---------------------------------------------------------------- torso (9x8)
# navy coat (open), light inner clothes, diagonal strap, waist belt with brass buckle.
TORSO = parse("""
.1b...b1.
1cbu77bb1
1cb773ba1
1cb736ba1
1cb376ba1
1b2766aa1
123h33321
122g22221
""")

# ---------------------------------------------------------------- coat skirt (13x7)
SKIRT = parse("""
..1bb7766a1..
.1cbb7665ba1.
.1cba7665ba1.
1cbba6655baa1
1cbaa4444baa1
1cba1....1ba1
1111......111
""")


# ---------------------------------------------------------------- limb drawing
def _seg_pixels(x0, y0, x1, y1):
    pts = []
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        pts.append((x0, y0))
        if x0 == x1 and y0 == y1:
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy; x0 += sx
        if e2 <= dx:
            err += dx; y0 += sy
    return pts


def stroke(img, pts, key, width=2):
    """thick polyline: each centre pixel + (width-1) pixels to the right/down depending on slope."""
    for (a, b) in zip(pts, pts[1:]):
        for (x, y) in _seg_pixels(*a, *b):
            for k in range(width):
                if abs(b[0] - a[0]) <= abs(b[1] - a[1]):  # mostly vertical -> widen in x
                    put(img, x + k, y, key)
                else:
                    put(img, x, y + k, key)
    return img


def outlined(fill_layer, key="0"):
    return outline(fill_layer, key)
