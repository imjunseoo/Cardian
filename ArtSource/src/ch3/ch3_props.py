"""Chapter 3 field props, hand-drawn in Python (main 2026-11-28). Review copies in ArtSource/ch3/, not in Assets.
  iso_root        a thick red-tree root heaving out of the ground (bark = the gate statue's roots: v i j g)
  iso_root_rune   the same root, a strip of bark gone: smooth stone under it with one leaf of the guild's three,
                  cut in rune light (A B C)
  iso_branch_red  a fallen branch of the red tree, a few red leaves at its tip
  iso_stone_door  the round stone door under the middle root: three overlapping leaves, a thin long slot in the
                  middle with the big blank card in it, a ring of old letters round it
  iso_rune_stone  a rune stone set in the ruin's west wall, awake (blue)
  iso_altar       the empty altar: a huge card-shaped hollow on top, the stone round it bleached white
1-cell rule (ART_LOG): the bottom centre of the visible picture = the foot, Stand() puts it 3px below the cell centre.
Outdoor pieces sit in the repainted (scrabling) field, so their stone, soil and grass use those colours
(the same keys as iso_ruin_arch / iso_log / iso_tree_red); bark, rune light and the card use the Cardian 40.
Indoor pieces (rune stone, altar) use the Cardian 40 only, like the ruin walls and floors.
Run: python ArtSource/src/ch3/ch3_props.py [--no-build]"""
from ch3_kit import *

BARK = ["v", "v", "i", "i", "j"]
BARK4 = ["v", "i", "i", "j"]           # banded: underside, body, body, lit edge          # dark -> light, like the gate statue's roots
BARK_OL = "Rd0"                           # the field's wood outline (iso_log)
SOIL = ramp4("Rd0", "Br0", "Br1", "Br2")
GRASS = ("Gr1", "Gr2", "Gr3")


def tuft(img, x, y, seed=0, tall=3):
    """a small grass tuft whose base is (x, y)"""
    for i, dx in enumerate((-2, -1, 0, 1, 2)):
        hgt = [1, 2, tall, 2, 1][i] - (h(x + dx, y, seed) % 2)
        for j in range(max(1, hgt)):
            put(img, x + dx, y - j, GRASS[min(2, j)] if (dx + j) % 2 == 0 else GRASS[max(0, min(2, j) - 1)])


def mound(img, cx, cy, rx, ry, hole=None, seed=0, grassy=True):
    """a lip of heaved soil (an ellipse, lit top left), optional dark hole behind it = (cx, cy, rx, ry).
    grassy: the field's grass grows over its top (so it sinks into the grass tiles round it)"""
    H, W = img.shape
    if hole:
        m = ellipse(W, H, hole[:2], hole[2], hole[3])
        img[m] = K["Or0"]
    X, Y = grid(W, H)
    wob = np.array([[(h(x, 0, seed) % 3) * 0.35 for x in range(W)]] * H)
    m = ellipse(W, H, (cx, cy), rx, ry) & (Y >= cy - ry + wob)
    paint(img, m, SOIL, lit=1, dark=1)
    for y, x in zip(*np.where(m & ~dilate(~m, 1, diag=False))):
        if h(x, y, seed) % 9 == 0:
            img[y, x] = K["Br3"]
    if grassy:
        top = m & ~shift(m, 0, 1)                                  # the first row of each column
        for y, x in zip(*np.where(top)):
            img[y, x] = K["Gr2"]
            if y + 1 < H and m[y + 1, x] and h(x, y, seed + 3) % 3:
                img[y + 1, x] = K["Gr1"]
            if h(x, y, seed + 5) % 4 == 0 and y - 1 >= 0 and img[y - 1, x] < 0:
                img[y - 1, x] = K["Gr3"]
    return m


def knot(img, x, y):
    put(img, x, y, "g"); put(img, x + 1, y, "v"); put(img, x, y + 1, "v")


# ------------------------------------------------------------------ iso_root
ROOT_BANDS = [-0.62, 0.0, 0.5]          # v | i | i | j  (dark underside, body, lit top-left edge)


def path_pts(ctrl, n=40):
    """Catmull-Rom through the control points -> dense polyline"""
    P = np.array(ctrl, float)
    P = np.vstack([P[0], P, P[-1]])
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[i - 1], P[i], P[i + 1], P[i + 2]
        for t in np.linspace(0, 1, max(2, n // (len(P) - 3)), endpoint=False):
            t2, t3 = t * t, t * t * t
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3))
    out.append(P[-2])
    return [tuple(p) for p in out]


def root_body(img, ctrl, r0, r1, seed=0, ramp=BARK4, cut=None):
    pts = path_pts(ctrl)
    rad = list(np.linspace(r0, r1, len(pts)))
    return tube(img, pts, rad, ramp, bands=ROOT_BANDS, grain=("Or1", [0.25]), seed=seed, cut=cut)


def bark_cracks(img, mask, seed, n=5):
    """short dark cross-cracks on the body, a few brass flecks on the lit edge"""
    ys, xs = np.where(mask)
    for x, y in zip(xs, ys):
        r = h(x, y, seed) % 97
        if r < n and img[y, x] == K["i"] and mask[min(y + 1, img.shape[0] - 1), x]:
            put(img, x, y, "Or1"); put(img, x, y + 1, "Or1")
        elif r > 90 and img[y, x] == K["j"]:
            put(img, x, y, "g")


def root():
    W, H = 32, 24
    img = blank(W, H)
    # the gap under the hump: dark ground shadow first
    img[ellipse(W, H, (16, 18.2), 6.5, 2.0)] = K["Or0"]
    m = root_body(img, [(31, 10.5), (26, 11.5), (21, 8.0), (15, 7.0), (10, 10.5), (4, 18)], 3.6, 4.1, seed=3)
    bark_cracks(img, m, 7)
    knot(img, 23, 9); knot(img, 8, 13)
    ol(img, BARK_OL)
    # soil heaved up where it sinks (both ends)
    mound(img, 3.5, 21.5, 5.0, 2.4, seed=1)
    mound(img, 28.5, 14.5, 4.0, 2.0, seed=6)
    tuft(img, 8, 22, 1); tuft(img, 24, 15, 2, 2); tuft(img, 13, 20, 4, 2); tuft(img, 21, 19, 5, 2)
    return img


# ------------------------------------------------------------------ iso_root_rune
LEAF_GLYPH = """
...B...
..B.B..
.B.C.B.
B..C..B
B..C..B
.B.C.B.
..BCB..
...B...
...A...
"""


def glyph(img, art, x, y, halo="A", on=None):
    """a rune drawn in light; halo = dim light on the surface round it (only where `on` is True)"""
    g = parse(art)
    gh, gw = g.shape
    lit = np.zeros(img.shape, bool)
    for yy in range(gh):
        for xx in range(gw):
            if g[yy, xx] >= 0 and 0 <= y + yy < img.shape[0] and 0 <= x + xx < img.shape[1]:
                lit[y + yy, x + xx] = True
    if halo:
        ring = dilate(lit, 1, diag=False) & ~lit
        if on is not None:
            ring &= on
        img[ring] = K[halo]
    blit(img, g, x, y)
    return lit


def root_rune():
    W, H = 34, 30
    img = blank(W, H)
    img[ellipse(W, H, (17, 24.2), 6.5, 2.0)] = K["Or0"]
    m = root_body(img, [(33, 16), (28, 15), (23, 9.5), (16, 7.5), (10, 11.5), (5, 18), (2, 24)], 4.4, 5.8, seed=9)
    bark_cracks(img, m, 11)
    # bark gone from a patch on the front of the hump: smooth stone under it, one leaf cut in rune light
    Wd, Hd = img.shape[1], img.shape[0]
    cx, cy = 14.0, 12.5
    patch = ellipse(Wd, Hd, (cx, cy), 7.4, 6.4, rot=-25) & m
    rim = dilate(patch, 1, diag=True) & ~patch & m
    img[rim] = K["v"]                                             # torn bark edge (dark), lit on its lower lip
    for y, x in zip(*np.where(rim)):
        if y > cy + 2:
            img[y, x] = K["j"]
    paint(img, patch, ramp4("Gy4", "Gy6", "Gy7", "Gy8"), lit=1, dark=1, edge=False)
    glyph(img, LEAF_GLYPH, int(cx) - 3, int(cy) - 5, halo=None)
    for x, y in ((int(cx), int(cy) - 6), (int(cx) - 4, int(cy) - 1), (int(cx) + 4, int(cy) - 1), (int(cx), int(cy) + 5)):
        if patch[y, x] and img[y, x] != K["B"]:
            img[y, x] = K["A"]
    knot(img, 25, 11); knot(img, 6, 17)
    ol(img, BARK_OL)
    mound(img, 3.5, 26.5, 5.5, 2.6, seed=3)
    mound(img, 30, 18.5, 4.4, 2.2, seed=8)
    tuft(img, 10, 27, 1); tuft(img, 25, 22, 2, 2); tuft(img, 31, 21, 3, 2); tuft(img, 21, 26, 6, 2)
    return img


# ------------------------------------------------------------------ iso_branch_red
LEAF = ["Rd2", "Rd3", "Rd4", "Rd5"]        # the red tree's own leaves (iso_tree_red)


def leaf(img, x, y, ang, rx=2.4, ry=1.3):
    """a small red leaf: a pointed ellipse at (x, y) turned by ang degrees, lit on its top-left side"""
    H, W = img.shape
    m = ellipse(W, H, (x, y), rx, ry, rot=ang)
    m &= ~ellipse(W, H, (x + math.cos(math.radians(ang)) * (rx + 0.9), y + math.sin(math.radians(ang)) * (rx + 0.9)), 1.2, 1.2)
    paint(img, m, ramp4("Rd2", "Rd2", "Rd3", "Rd4"), lit=1, dark=1, edge=False)
    ys, xs = np.where(m)
    if len(xs):
        i = np.argmin(xs + ys)
        img[ys[i], xs[i]] = K["Rd5"]


def branch_red():
    W, H = 30, 17
    img = blank(W, H)
    BR = ["Br0", "Or0", "Br1", "Br1", "Or2"]                      # the red tree's trunk (iso_tree_red)
    # the bough lies along the ground from the back right to the front left, a twig forks off
    m = tube(img, path_pts([(27, 4.5), (20, 7.5), (12, 10.5), (4, 13.5)]), (1.3, 2.1),
             ["Br0", "Br1", "Br1", "Or2"], bands=[-0.55, 0.0, 0.45])
    tube(img, path_pts([(17, 8.5), (14, 5.5), (10, 4.0)]), (1.0, 0.7), ["Br0", "Br1", "Or2"], bands=[-0.3, 0.4])
    tube(img, path_pts([(9, 11.6), (8, 15)]), (0.9, 0.9), ["Br0", "Br1", "Or2"], bands=[-0.3, 0.4])
    ol(img, "Rd0")
    # leaves at the tips (red tree), a couple fallen beside
    for x, y, a in ((25.5, 2.5, -20), (28.5, 4.0, 40), (23.0, 5.5, 160), (26.5, 7.5, 80), (21.0, 2.5, -120),
                    (9.0, 2.5, -30), (11.5, 3.0, 60), (7.0, 4.5, 150), (2.5, 13.0, 100), (5.5, 15.5, 10)):
        leaf(img, x, y, a)
    ol(img, "Rd0")
    tuft(img, 15, 15, 1, 2); tuft(img, 27, 9, 2, 2)
    return img


# ------------------------------------------------------------------ iso_stone_door
STONE = ["Gy2", "Gy4", "Gy5", "Gy6", "Gy7", "Gy8"]   # iso_ruin_arch's stone
MOSS = ["Gr1", "Gr2", "Gr3", "Gr4"]


def shear_r(flat, dx=0, dy=0, W=None, H=None, k=2):
    """flat (u, v) picture -> a wall facing +gy (down-left on screen): y = v + u // k (k = 2 like iso_wall_*_r;
    the door uses k = 4: turned only partly, so its round face and the carving stay readable)"""
    fh, fw = flat.shape
    W = W or fw + dx
    H = H or fh + fw // k + dy
    out = blank(W, H)
    for v in range(fh):
        for u in range(fw):
            if flat[v, u] >= 0:
                x, y = u + dx, v + u // k + dy
                if 0 <= x < W and 0 <= y < H:
                    out[y, x] = flat[v, u]
    return out


def leaf_mask(W, H, base, length, width, ang):
    """a pointed leaf (lens of two circles) growing from base, ang degrees from straight up (+ = to the right)"""
    X, Y = grid(W, H)
    a = math.radians(ang)
    # leaf-local coords: t along the leaf from the base (0..length), s across
    t = (X - base[0]) * math.sin(a) - (Y - base[1]) * math.cos(a)
    sx = (X - base[0]) * math.cos(a) + (Y - base[1]) * math.sin(a)
    half = length / 2.0
    R = (half * half + (width / 2.0) ** 2) / width             # circle radius giving that width
    d = R - width / 2.0
    tc = t - half
    return (np.hypot(tc, sx - d) <= R) & (np.hypot(tc, sx + d) <= R) & (t >= 0) & (t <= length)


def erode(m):
    return ~dilate(~m, 1, diag=False)


def door_flat():
    U, V = 36, 42
    X, Y = grid(U, V)
    img = blank(U, V)
    c = (18.0, 20.5)
    SX = 0.9                                                      # the plane recedes: narrower across than up
    r = np.hypot((X - c[0]) / SX, Y - c[1])
    ang = (np.degrees(np.arctan2(Y - c[1], X - c[0])) + 360) % 360
    ring = (r <= 19.0) & (r > 13.4)
    disc = r <= 13.4
    # the door: smooth stone, set back -> shadow under the frame on its top-left, lit lip bottom-right
    img[disc] = K["Gy6"]
    img[disc & (r > 12.3) & ((ang > 150) & (ang < 330))] = K["Gy4"]
    img[disc & (r > 12.4) & ((ang < 110) | (ang > 345))] = K["Gy7"]
    for y, x in zip(*np.where(disc & (r < 11))):
        if h(x, y, 5) % 23 == 0:
            img[y, x] = K["Gy5"]
    # ring of old letters round the leaves (carved dashes)
    for k in range(26):
        a = math.radians(k * 360 / 26 + 8)
        for t in ((0, 0), (1, 0)) if k % 3 else ((0, 0),):
            x = int(round(c[0] + 11.4 * SX * math.cos(a))) + t[0]
            y = int(round(c[1] + 11.4 * math.sin(a)))
            if disc[y, x]:
                img[y, x] = K["Gy4"]
                if y + 1 < V and disc[y + 1, x]:
                    img[y + 1, x] = K["Gy8"] if k % 2 else K["Gy7"]
    # three overlapping leaves, cut and faintly lit (rune light); the middle one in front, the slot down its midrib
    cx, cy = int(c[0]), int(c[1])
    base = (cx + 0.5, cy + 7.5)
    lines = np.zeros((V, U), bool)
    mid = leaf_mask(U, V, base, 15.5, 8.4, 0)
    for la in (-58, 58):
        side = leaf_mask(U, V, base, 12.5, 6.8, la)
        lines |= side & ~erode(side) & ~mid
    lines |= mid & ~erode(mid)
    lines &= disc
    for y, x in zip(*np.where(lines)):
        img[y, x] = K["A"]
        if y + 1 < V and not lines[y + 1, x] and disc[y + 1, x]:
            img[y + 1, x] = K["Gy8"]
    for y in range(cy + 8, cy + 10):                               # the stem
        img[y, cx] = K["A"]
    cx, cy = int(c[0]), int(c[1])
    for y in range(cy - 4, cy + 6):
        img[y, cx] = K["h"] if y == cy - 4 else K["7"]
        img[y, cx - 1] = K["Gy2"]
        img[y, cx + 1] = K["6"]
    img[cy - 5, cx - 1:cx + 2] = K["Gy2"]
    img[cy + 6, cx - 1:cx + 2] = K["Gy8"]
    # the frame: voussoir stones, seams every ~30 degrees, moss on the upper ones
    img[ring] = K["Gy5"]
    for y, x in zip(*np.where(ring)):
        a = ang[y, x]
        rr = r[y, x]
        seam = (a + 7) % 30 < 2.2
        if seam:
            img[y, x] = K["Gy2"]
        elif rr > 17.8 and 160 < a < 320 or rr < 14.4 and (a < 140 or a > 330):
            img[y, x] = K["Gy7"]                                   # lit outer top-left, lit inner bottom-right
        elif rr > 17.8 or rr < 14.4:
            img[y, x] = K["Gy4"]
        elif h(x, y, 2) % 11 == 0:
            img[y, x] = K["Gy6"]
    img[(r > 19.0) & (r <= 20.1)] = K["Gy2"]
    img[(r > 13.4) & (r <= 13.9) & ((ang > 160) & (ang < 320))] = K["Gy2"]
    for y, x in zip(*np.where(ring & (Y < 12))):                  # moss on top of the frame
        if h(x, y, 4) % 3 and r[y, x] > 16:
            img[y, x] = K[MOSS[1 + h(x, y, 6) % 3]]
    return img, c


def stone_door():
    flat, c = door_flat()
    W, H = 52, 66
    img = blank(W, H)
    door = shear_r(flat, dx=8, dy=9, W=W, H=H, k=4)
    # the middle root: up out of the ground behind on the right, over the door, down into the ground in front, left
    back = blank(W, H)
    root_body(back, [(41, 40), (44, 27), (39, 13), (30, 6), (19, 5.5), (11, 10)], 4.4, 5.8, seed=13)
    bark_cracks(back, back >= 0, 17)
    ol(back, BARK_OL)
    blit(img, back, 0, 0)
    blit(img, door, 0, 0)
    front = blank(W, H)                                            # the root's front end comes down over the frame
    m = root_body(front, [(12, 9), (7, 18), (5, 30), (5, 42), (7, 52), (9, 58)], 5.6, 6.0, seed=21)
    bark_cracks(front, m, 23)
    knot(front, 6, 30); knot(front, 41, 20)
    ol(front, BARK_OL)
    blit(img, front, 0, 0)
    # ground: heaved soil and grass along the bottom of the frame, red leaves
    mound(img, 9, 59, 8, 3.2, seed=4)
    mound(img, 27, 57.5, 11, 3.6, seed=5)
    mound(img, 44, 55, 7, 3.0, seed=6)
    for x, y in ((3, 61), (15, 61), (22, 60), (33, 60), (40, 58), (48, 56)):
        tuft(img, x, y, x, 3)
    for x, y, a in ((20.5, 58.5, 20), (36, 56.5, -40), (14, 4, 30), (30, 3, -60), (45, 52, 80)):
        leaf(img, x, y, a)
    return img


# ------------------------------------------------------------------ indoor: iso box helper
def iso_box(img, fx, fy, a, hgt, keys, ol_key="1", b=None):
    """a box standing on the diamond centred (fx, fy), half-width a (half-height a/2) - or a by b (gx / gy half
    lengths in px) - hgt px tall. keys = (top, left face (+gy, lit), right face (+gx, shade)). Returns the face masks."""
    H, W = img.shape
    b = a if b is None else b
    P = lambda gx, gy: (fx + gx - gy, fy + (gx + gy) / 2.0)        # gx, gy = screen-x px along the axes, from the centre
    c0, c1, c2, c3 = P(-a / 2, -b / 2), P(a / 2, -b / 2), P(a / 2, b / 2), P(-a / 2, b / 2)   # back, right, front, left
    up = lambda p: (p[0], p[1] - hgt)
    top = poly(W, H, [up(c0), up(c1), up(c2), up(c3)])
    left = poly(W, H, [c3, c2, up(c2), up(c3)]) & ~top
    right = poly(W, H, [c2, c1, up(c1), up(c2)]) & ~top & ~left
    img[left] = K[keys[1]]; img[right] = K[keys[2]]; img[top] = K[keys[0]]
    if ol_key:
        allm = top | left | right
        img[allm & dilate(~allm, 1, diag=False)] = K[ol_key]
    return top, left, right


def chip(img, x, y, keys=("1", "4", "5")):
    put(img, x, y, keys[1]); put(img, x + 1, y, keys[2]); put(img, x, y + 1, keys[0]); put(img, x + 1, y + 1, keys[0])


# ------------------------------------------------------------------ iso_rune_stone
RUNES = ["""
.B.
BCB
.B.
B.B
""", """
BBB
.C.
B.B
.B.
""", """
B..
BCB
..B
.BB
""", """
.B.
B.B
BCB
.B.
"""]


def rune_stone():
    W, H = 32, 44
    img = blank(W, H)
    cx, cy = 16, 40                                               # cell centre; Stand puts the bottom row at cy + 3
    P = lambda gxf, gyf: (cx + 16 * gxf - 16 * gyf, cy - 8 + 8 * gxf + 8 * gyf)
    HS = 31
    g0, g1, d = 0.15, 0.85, 0.36
    bt, bl, fl, ft = P(0, g0), P(0, g1), P(d, g1), P(d, g0)        # back-top, back-left, front-left, front-top
    up = lambda p, k=HS: (p[0], p[1] - k)
    top = poly(W, H, [up(bt, HS - 1), up(ft), up(fl), up(bl, HS - 1)])
    face = poly(W, H, [ft, fl, up(fl), up(ft)]) & ~top             # broad face, east (+gx): in shade, the runes
    side = poly(W, H, [fl, bl, up(bl), up(fl)]) & ~top & ~face     # narrow face, south (+gy): lit
    img[side] = K["d"]; img[face] = K["c"]; img[top] = K["e"]
    # worn edges, a crack, mottling
    for y, x in zip(*np.where(face)):
        if h(x, y, 3) % 13 == 0:
            img[y, x] = K["b"]
    for y, x in zip(*np.where(side)):
        if h(x, y, 4) % 11 == 0:
            img[y, x] = K["e"]
    # runes down the broad face, awake: light B, cores C, a dim A glow round them on the stone
    fx0, fy0 = ft
    lit = np.zeros((H, W), bool)
    for i, art in enumerate(RUNES):
        g = parse(art)
        gh, gw = g.shape
        for yy in range(gh):
            for xx in range(gw):
                if g[yy, xx] >= 0:
                    u = 3 + xx                                     # along the face, from its front-top corner leftwards
                    x = int(round(fx0 - u - 0.5))
                    y = int(round(fy0 - HS + 4 + i * 6.5 + yy + u / 2.0))
                    if face[y, x]:
                        img[y, x] = g[yy, xx]
                        lit[y, x] = True
    halo = dilate(lit, 1, diag=False) & ~lit & face
    img[halo] = K["A"]
    allm = top | face | side
    img[allm & dilate(~allm, 1, diag=False)] = K["1"]
    # the wall-side edges stay unlined where the slab goes into the wall (back-top corner line)
    # light it throws: a few cyan flecks on the floor in front (east), a fallen chip
    for x, y, k in ((10, 41, "A"), (13, 40, "A"), (16, 42, "B"), (19, 41, "A"), (22, 40, "A"), (25, 42, "A")):
        put(img, x, y, k)
    chip(img, 27, 41, ("1", "c", "d")); chip(img, 6, 42, ("1", "c", "d"))
    put(img, 20, 43, "1"); put(img, 21, 43, "1")
    return img


# ------------------------------------------------------------------ iso_altar
def altar():
    W, H = 56, 44
    img = blank(W, H)
    cx, cy = 28, 40                                                # cell centre of (3, 1); bottom row = cy + 3
    # plinth, body, top slab (lavender like the walls), the top bleached white towards the hollow
    iso_box(img, cx, cy - 8, 22, 3, ("4", "4", "3"))
    iso_box(img, cx, cy - 11, 19, 3, ("5", "4", "3"))
    _, bl, br = iso_box(img, cx, cy - 14, 15, 9, ("5", "4", "3"))
    top, left, right = iso_box(img, cx, cy - 23, 22, 5, ("6", "5", "4"))
    # the hollow: a card shape lying on the top (long side along gy), set deep
    T = cy - 28                                                    # centre of the top face
    P = lambda gx, gy: (cx + gx - gy, T + (gx + gy) / 2.0)
    hw, hl = 5.0, 8.5
    hol = poly(W, H, [P(-hw, -hl), P(hw, -hl), P(hw, hl), P(-hw, hl)])
    rim = dilate(hol, 2, diag=True) & ~hol & top
    rim1 = dilate(hol, 1, diag=False) & ~hol & top
    # bleaching: white round the hollow, fading out over the top
    X, Y = grid(W, H)
    dist = np.hypot((X - cx) / 2.0, (Y - T))
    for y, x in zip(*np.where(top)):
        if img[y, x] == K["1"]:
            continue
        dd = dist[y, x] + (h(x, y, 7) % 5) * 0.35
        img[y, x] = K["W"] if dd < 6.5 else K["7"] if dd < 9.0 else K["6"]
    img[rim1] = K["W"]
    img[hol] = K["2"]
    inner_l = hol & ~shift(hol, 1, 0)                              # the hollow's far walls lit, near walls dark
    img[hol & ~shift(hol, 0, 2)] = K["3"]
    img[hol & shift(hol, -2, -1) & ~shift(hol, 2, 1)] = K["1"]
    img[hol & ~shift(hol, 0, -1)] = K["1"]
    # dust running down from the white top: streaks of 7 / 6 on the faces, a little pile at the foot
    for x0 in (cx - 19, cx - 13, cx - 6, cx + 4, cx + 11, cx + 17):
        for y in range(cy - 22, cy - 22 + 3 + h(x0, 1, 3) % 5):
            if img[y, x0] in (K["4"], K["3"]):
                img[y, x0] = K["6"] if (y + x0) % 3 else K["5"]
    for x, y in ((cx - 13, cy + 1), (cx - 12, cy + 1), (cx - 4, cy + 2), (cx + 9, cy + 1), (cx + 10, cy + 1), (cx + 16, cy - 1)):
        put(img, x, y, "6")
    # three leaves carved small on the lit front face (left face)
    em = parse("""
    ..2..
    .2.2.
    2.2.2
    2.2.2
    .222.
    ..2..
    """)
    for yy in range(em.shape[0]):
        for xx in range(em.shape[1]):
            if em[yy, xx] >= 0:
                x, y = cx - 10 + xx, cy - 18 + yy + (xx + 1) // 2
                if bl[y, x]:
                    img[y, x] = K["2"]
                    if bl[y + 1, x] and em[min(yy + 1, em.shape[0] - 1), xx] < 0:
                        img[y + 1, x] = K["5"]
    return img


# ------------------------------------------------------------------ preview
def sheet(items, path, s=4):
    from PIL import ImageDraw
    pad = 10
    Wc = sum(im.shape[1] * s + pad for _, im in items) + pad
    Hc = max(im.shape[0] * s for _, im in items) + 26
    can = Image.new("RGBA", (Wc, Hc), (118, 112, 108, 255))
    d = ImageDraw.Draw(can)
    x = pad
    for n, im in items:
        can.alpha_composite(scaled(im, s), (x, 20 + Hc - 26 - im.shape[0] * s))
        d.text((x, 4), f"{n} {im.shape[1]}x{im.shape[0]}", fill=(255, 255, 255, 255))
        x += im.shape[1] * s + pad
    can.save(path)
    return path


PIECES = {"iso_root": root, "iso_root_rune": root_rune, "iso_branch_red": branch_red, "iso_stone_door": stone_door, "iso_rune_stone": rune_stone, "iso_altar": altar}

if __name__ == "__main__":
    build = "--no-build" not in sys.argv
    only = [a for a in sys.argv[1:] if not a.startswith("--")]
    out = {}
    for n, fn in PIECES.items():
        if only and n not in only:
            continue
        out[n] = fn()
        print(stand_check(out[n], n))
        if build:
            save_prop(n, out[n])
    print("review sheets: python ArtSource/src/ch3/ch3_preview.py")
