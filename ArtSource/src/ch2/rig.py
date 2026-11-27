"""Screen-space puppet drawing for the chapter 2 first-pass sprites (no PixelLab): every part is a mask
(capsule / ellipse / polygon / gear) painted with a 4-tone ramp lit from the top left, in painter's order.
Because shading is done in screen space, a limb keeps the same light whatever its angle (no rotated pixels)."""
from ch2_kit import *
from PIL import ImageDraw


def _grid(w, h):
    ys, xs = np.mgrid[0:h, 0:w]
    return xs + 0.5, ys + 0.5


def capsule(w, h, p0, p1, r0, r1=None):
    r1 = r0 if r1 is None else r1
    X, Y = _grid(w, h)
    ax, ay = p0; bx, by = p1
    dx, dy = bx - ax, by - ay
    L2 = dx * dx + dy * dy or 1e-6
    t = np.clip(((X - ax) * dx + (Y - ay) * dy) / L2, 0, 1)
    d = np.hypot(X - (ax + t * dx), Y - (ay + t * dy))
    return d <= r0 + (r1 - r0) * t


def ellipse(w, h, c, rx, ry, rot=0.0):
    X, Y = _grid(w, h)
    a = math.radians(rot)
    u = (X - c[0]) * math.cos(a) + (Y - c[1]) * math.sin(a)
    v = -(X - c[0]) * math.sin(a) + (Y - c[1]) * math.cos(a)
    return (u / rx) ** 2 + (v / ry) ** 2 <= 1.0


def poly(w, h, pts):
    im = Image.new("1", (w * 4, h * 4), 0)
    ImageDraw.Draw(im).polygon([(x * 4, y * 4) for x, y in pts], fill=1)
    a = np.array(im, dtype=np.uint8).reshape(h, 4, w, 4).sum((1, 3))
    return a >= 8


def gear(w, h, c, r_in, r_out, n, phase=0.0, frac=0.5):
    """toothed wheel: disc r_in + n teeth out to r_out; phase in tooth periods (1.0 = one tooth further)"""
    X, Y = _grid(w, h)
    dx, dy = X - c[0], Y - c[1]
    r = np.hypot(dx, dy)
    th = (np.arctan2(dy, dx) / (2 * math.pi) * n - phase) % 1.0
    return (r <= r_in) | ((r <= r_out) & (th < frac))


def shift(m, dx, dy):
    out = np.zeros_like(m)
    H, W = m.shape
    ys0, ys1 = max(0, dy), min(H, H + dy)
    xs0, xs1 = max(0, dx), min(W, W + dx)
    out[ys0:ys1, xs0:xs1] = m[ys0 - dy:ys1 - dy, xs0 - dx:xs1 - dx]
    return out


def h2(x, y, seed=0):
    """small deterministic hash 0..1"""
    n = (int(x) * 73856093) ^ (int(y) * 19349663) ^ (seed * 83492791)
    n = (n ^ (n >> 13)) * 1274126177 & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0


def paint(img, mask, ramp, lit=1, dark=1, edge=True, speck=None, anchor=(0, 0), seed=0):
    """ramp = 4 keys: outline, shadow, base, light. lit / dark = band widths (px) on the top-left /
    bottom-right inside edge. speck=(key, density): texture dots anchored to `anchor` (stable when the part moves)."""
    if not mask.any():
        return img
    o, s, b, l = ramp
    img[mask] = K[b]
    if dark:
        img[mask & ~shift(mask, -dark, -dark)] = K[s]
    if lit:
        img[mask & ~shift(mask, lit, lit) & shift(mask, -1, -1)] = K[l]
    if speck:
        key, dens = speck
        ax, ay = int(round(anchor[0])), int(round(anchor[1]))
        inner = mask & ~dilate(~mask, 1, diag=False)
        for y, x in zip(*np.where(inner)):
            if h2(x - ax, y - ay, seed) < dens:
                img[y, x] = K[key]
    if edge:
        rim = mask & dilate(~mask, 1, diag=False)
        img[rim] = K[o]
    return img


def ik(a, c, l1, l2, bend=1):
    """two-bone IK: joint between a and c (lengths l1, l2), bend = +1 / -1 picks the side. -> joint point"""
    ax, ay = a; cx, cy = c
    dx, dy = cx - ax, cy - ay
    d = math.hypot(dx, dy) or 1e-6
    d2 = min(d, l1 + l2 - 0.01)
    k = (l1 * l1 - l2 * l2 + d2 * d2) / (2 * d2)
    hh = math.sqrt(max(0.0, l1 * l1 - k * k))
    ux, uy = dx / d, dy / d
    return ax + ux * k - uy * hh * bend, ay + uy * k + ux * hh * bend


def lerp_pose(a, b, t):
    out = {}
    for k in a:
        va, vb = a[k], b.get(k, a[k])
        if isinstance(va, (tuple, list)) and isinstance(vb, (tuple, list)):
            out[k] = tuple(x + (y - x) * t for x, y in zip(va, vb))
        elif isinstance(va, (int, float)) and not isinstance(va, bool):
            out[k] = va + (vb - va) * t
        else:
            out[k] = va if t < 0.5 else vb
    return out


def with_(p, **kw):
    q = dict(p); q.update(kw); return q
