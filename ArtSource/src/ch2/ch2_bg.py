"""Chapter 2 battle backdrops (request E) — first pass, drawn in Python, no PixelLab.
  Assets/Art/Environment/colonnade_bg.aseprite  the old colonnade (boss fight): a row of broken arches, carved pillars
  Assets/Art/Environment/cellar_bg.aseprite     the inn cellar: stone wall, barrels, shelves, a lantern
240x140, 1 frame, layers (bottom -> top) sky / far / mid / ground / front like forest_bg. The feet line is row 116
from the top (= y 24 from the bottom). The middle (x 40-200, rows 60-116) is kept low in contrast and free of
detail so the characters read; `front` only touches the edges and is drawn over the characters.
Run: python ArtSource/src/ch2/ch2_bg.py [--no-build]"""
from rig import *
from village import _h

W, H = 240, 140
FEET = 116
YY, XX = np.mgrid[0:H, 0:W]


def bands(stops):
    """opaque vertical gradient: stops = [(row, key), ...]; 4 dithered rows lead into the next band"""
    img = blank(W, H)
    for i, (y0, k) in enumerate(stops):
        y1 = stops[i + 1][0] if i + 1 < len(stops) else H
        img[y0:y1] = K[k]
        if i + 1 < len(stops):
            k2 = K[stops[i + 1][1]]
            x = XX[0]
            for d in range(4):
                y = y1 - 4 + d
                sel = (x % 4 == 0, (x + y) % 2 == 0, ((x + y) % 2 == 0) | (x % 4 == 1), x % 4 != 2)[d]
                img[y, sel] = k2
    return img


def rect(x0, y0, x1, y1):
    return (XX >= x0) & (XX < x1) & (YY >= y0) & (YY < y1)


def arch_mask(x0, x1, top, base, pw, thick, broken=None):
    """two pillars + a round arch between them. broken = 'l' / 'r': that half of the arch and pillar top is gone"""
    R = (x1 - x0) / 2.0
    c = ((x0 + x1) / 2.0, top + R)
    ring = ellipse(W, H, c, R, R) & ~ellipse(W, H, c, R - thick, R - thick) & (YY < c[1])
    m = ring | rect(x0, int(c[1]), x0 + pw, base) | rect(x1 - pw, int(c[1]), x1, base)
    if broken == "r":
        m &= ~((XX > c[0] + R * 0.15) & (YY < c[1] + 10 + ((XX * 7) % 5)))
    if broken == "l":
        m &= ~((XX < c[0] - R * 0.15) & (YY < c[1] + 10 + ((XX * 5) % 6)))
    return m


def speck(img, mask, key, dens, seed):
    for y, x in zip(*np.where(mask)):
        if _h(int(x), int(y), seed) % 1000 < dens * 1000:
            img[y, x] = K[key]


def runes(img, x, y0, n, key="B", dim="A"):
    for i in range(n):
        y = y0 + i * 5
        pat = _h(x, i, 3) % 4
        for dx, dy in (((0, 0), (1, 1), (2, 0), (1, 2)), ((0, 0), (1, 0), (2, 0), (1, 1), (1, 2)), ((0, 0), (0, 1), (0, 2), (1, 1)),
                       ((1, 0), (0, 1), (2, 1), (1, 2)))[pat]:
            put(img, x + dx, y + dy, key if (i + dx) % 3 else dim)


def vines(img, x0, x1, depth, seed):
    for x in range(x0, x1):
        n = int(depth * (0.35 + 0.65 * (_h(x // 3, 0, seed) % 100) / 100.0))
        for y in range(n):
            k = "o" if (x + y) % 3 == 0 else ("p" if _h(x, y, seed + 1) % 3 else "q")
            if y > n - 3 and _h(x, y, seed + 2) % 2:
                continue
            put(img, x, y, k)
        if _h(x, 1, seed) % 5 == 0:                                    # a long hanging strand
            for y in range(n, n + 6 + _h(x, 2, seed) % 14):
                put(img, x, y, "p" if y % 4 else "q")


# ------------------------------------------------------------------ the old colonnade
def colonnade():
    sky = bands([(0, "5"), (22, "6"), (58, "7")])
    for (cx, cy, rx) in ((60, 14, 30), (170, 30, 42), (110, 46, 26)):          # thin cloud streaks
        m = ellipse(W, H, (cx, cy), rx, 2.2)
        sky[m & (sky == K["5"])] = K["6"]
        sky[m & (sky == K["6"])] = K["7"]
    far = blank(W, H)
    for cx, r in ((20, 20), (52, 15), (96, 12), (150, 14), (196, 18), (228, 16)):  # misty tree line
        far[ellipse(W, H, (cx, 100 - r * 0.2), r, r * 0.9) & (YY < 108)] = K["8"]      # pink mist trees
    far[rect(0, 100, W, 112)] = K["8"]
    for i, x0 in enumerate(range(-6, W, 36)):                                   # the far arcade, pale
        m = arch_mask(x0, x0 + 30, 62, 110, 5, 4, broken=("r" if i % 3 == 1 else ("l" if i == 5 else None)))
        far[m] = K["6"]
        far[m & ~shift(m, 1, 0) & ~shift(m, 0, 1)] = K["7"]
        far[m & ~shift(m, -1, 0)] = K["5"] if i % 2 else K["6"]
    mid = blank(W, H)
    low = rect(0, 104, W, 113) & ((YY >= 108) | ((XX // 14) % 3 != 1))          # a low broken wall across the back
    paint(mid, low, "4566", lit=1, dark=0)
    for x in range(40, 200, 9):
        put(mid, x + _h(x, 0, 5) % 4, 110, "5")

    def big_arch(x0, x1, top, broken, ramp="2345"):
        m = arch_mask(x0, x1, top, 114, 14, 9, broken)
        paint(mid, m, ramp, lit=2, dark=3)
        speck(mid, m & ~dilate(~m, 2), ramp[1], 0.04, x0)
        for px0 in (x0, x1 - 14):                                               # capitals, bases, flutes
            col = rect(px0, 0, px0 + 14, 114) & m
            if not col.any():
                continue
            ytop = int(np.where(col.any(1))[0].min())
            for y in range(ytop + 12, 112):
                for fx in (px0 + 4, px0 + 8):
                    if 0 <= fx < W and m[y, fx]:
                        mid[y, fx] = K[ramp[1]]
            paint(mid, rect(px0 - 2, 108, px0 + 16, 114), ramp, lit=1, dark=1)
        return m
    big_arch(-6, 38, 14, None)
    big_arch(202, 246, 20, "l")
    stump = rect(46, 84, 58, 114) & ~((YY < 90) & ((XX * 3 + YY) % 7 < 3))      # broken pillars either side of the middle
    paint(mid, stump, "3456", lit=2, dark=2)
    stump2 = rect(184, 92, 195, 114) & ~((YY < 97) & ((XX * 5 + YY) % 6 < 3))
    paint(mid, stump2, "3456", lit=2, dark=2)
    runes(mid, 27, 44, 11); runes(mid, 207, 60, 8); runes(mid, 50, 94, 3, "A", "A")
    for x0, x1, d, sd in ((0, 16, 26, 3), (222, 240, 20, 7)):                    # ivy on the big pillars
        for x in range(x0, x1):
            for y in range(70 + _h(x, 0, sd) % 14, 112):
                if mid[y, x] >= 0 and _h(x, y, sd) % 3 == 0:
                    mid[y, x] = K["p" if _h(x, y, sd + 1) % 2 else "q"]
    ground = blank(W, H)
    ground[rect(0, 112, W, 128)] = K["5"]
    ground[112] = K["6"]; ground[113] = K["6"]
    for y in (118, 123):                                                         # course lines of the paving
        ground[y, :] = K["4"]
    for i in range(-4, 30):                                                      # joints, fanning out towards the viewer
        xt = 120 + (i - 12.5) * 12
        for y in range(114, 128):
            x = int(xt + (xt - 120) * (y - 114) * 0.018 + (6 if ((y - 113) // 5) % 2 else 0))
            if 0 <= x < W and y not in (118, 123):
                ground[y, x] = K["4"]
    speck(ground, rect(0, 114, W, 128), "6", 0.02, 9)
    for x in range(60, 180, 7):                                                  # a worn inlay line, dim
        put(ground, x, 121, "A") if _h(x, 0, 2) % 3 else None
    ground[rect(0, 128, W, 137)] = K["4"]
    ground[128] = K["3"]
    for y in range(129, 137):
        for x in range(W):
            if (y - 129) % 4 == 3 or (x + 9 * ((y - 129) // 4)) % 18 == 0:
                ground[y, x] = K["3"]
    ground[rect(0, 137, W, 140)] = K["2"]
    for x, y in ((14, 114), (15, 114), (88, 119), (89, 119), (150, 124), (203, 115), (204, 115), (230, 119), (36, 124), (37, 124)):
        ground[y, x] = K["q" if (x + y) % 2 else "y"]
    front = blank(W, H)
    vines(front, 0, 46, 18, 11)
    vines(front, 198, 240, 16, 23)
    for (cx, cy, rx, ry) in ((8, 139, 20, 13), (232, 140, 18, 11)):              # dark rubble in the bottom corners
        m = ellipse(W, H, (cx, cy), rx, ry)
        paint(front, m, "1234"[:2] + "23", lit=1, dark=0)
    return {"sky": sky, "far": far, "mid": mid, "ground": ground, "front": front}


# ------------------------------------------------------------------ the inn cellar
def barrel(img, cx, base, r=11, h=26, ramp="2ijg"):
    m = ellipse(W, H, (cx, base - h / 2.0), r, h / 2.0 + 2) & rect(cx - r, base - h, cx + r + 1, base)
    paint(img, m, ramp, lit=2, dark=3)
    for x in range(cx - r + 3, cx + r, 4):                                       # staves
        for y in range(base - h + 1, base - 1):
            if m[y, x]:
                img[y, x] = K[ramp[1]]
    for y in (base - h + 5, base - 6):                                           # iron hoops
        for x in range(cx - r, cx + r + 1):
            if m[y, x]:
                img[y, x] = K["3"]; img[y + 1, x] = K["2"]
    put(img, cx, base - h // 2, "h"); put(img, cx + 1, base - h // 2, "g")       # bung


def cellar():
    sky = bands([(0, "1"), (40, "2"), (96, "2")])
    far = blank(W, H)
    wall = rect(0, 0, W, 114)
    far[wall] = K["3"]
    for y in range(0, 114):                                                      # big cellar stones, running bond
        row = y // 12
        for x in range(W):
            if y % 12 == 11 or (x + 14 * (row % 2)) % 28 == 0:
                far[y, x] = K["2"]
            elif y % 12 == 0 and _h(x // 28, row, 5) % 3 == 0:
                far[y, x] = K["4"]
    glow = ellipse(W, H, (124, 62), 104, 66)                                     # lantern light over the fighting area
    far[glow & (far == K["3"])] = K["4"]
    far[glow & (far == K["2"]) & ((XX + YY) % 2 == 0)] = K["3"]
    inner = ellipse(W, H, (140, 40), 46, 28)
    far[inner & (far == K["4"]) & ((XX + YY) % 2 == 0)] = K["5"]
    # (dot session finishing 2026-11-26) the wall right behind the fighters one more step up: the gear rats
    # (dark purple) and Riet's navy coat sank into the dark wall
    fight = ellipse(W, H, (124, 100), 116, 26)
    src = far.copy()
    for a, b in (("4", "5"), ("3", "4"), ("2", "3")):
        far[fight & (src == K[a])] = K[b]
    mid = blank(W, H)
    paint(mid, rect(0, 44, 44, 48), "2ijg", lit=1, dark=1)                       # shelf, left
    paint(mid, rect(2, 48, 5, 114), "2ijg", lit=1, dark=0)
    for x, k in ((6, "l"), (13, "q"), (20, "h"), (27, "9"), (34, "c")):          # jars and bottles on it
        paint(mid, rect(x, 34 + (x % 3), x + 5, 44), "1" + {"l": "klm", "q": "pqr", "h": "igh", "9": "v98", "c": "abc"}[k], lit=1, dark=1)
    barrel(mid, 20, 114, 13, 30)
    barrel(mid, 44, 114, 10, 22, "2v" + "ug")
    barrel(mid, 222, 114, 13, 30)
    barrel(mid, 198, 114, 10, 24)
    barrel(mid, 211, 86, 10, 22, "2v" + "ug")
    paint(mid, rect(176, 92, 190, 114), "2ijg", lit=1, dark=2)                   # a crate
    for y in (99, 106):
        mid[y, 177:189] = K["i"]
    # lantern on a chain, top centre-left (outside the fighters' heads)
    for y in range(0, 20):
        put(mid, 150, y, "3" if y % 2 else "2")
    paint(mid, rect(146, 20, 155, 31), "1ghn", lit=1, dark=1)
    paint(mid, rect(148, 22, 153, 29), "hnnW", lit=0, dark=0, edge=False)
    paint(mid, rect(145, 18, 156, 20), "1123", lit=0, dark=0); paint(mid, rect(145, 31, 156, 33), "1123", lit=0, dark=0)
    ground = blank(W, H)
    ground[rect(0, 112, W, 140)] = K["3"]
    ground[112] = K["4"]; ground[113] = K["4"]
    for y in range(114, 140):
        band = (y - 114) // 6
        for x in range(W):
            xt = x - 120
            if (y - 114) % 6 == 5 or int(xt / (1 + (y - 114) * 0.012) + 300 + 11 * (band % 2)) % 22 == 0:
                ground[y, x] = K["2"]
            elif _h(x, y, 4) % 41 == 0:
                ground[y, x] = K["4"]
    lit_floor = ellipse(W, H, (130, 118), 70, 9) & (ground == K["3"]) & ((XX + YY) % 2 == 0)
    ground[lit_floor] = K["4"]
    pool = ellipse(W, H, (124, 116), 100, 7)                                     # (finishing) light pool under the feet
    src = ground.copy()
    for a, b in (("4", "5"), ("3", "4")):
        ground[pool & (src == K[a])] = K[b]
    ground[rect(0, 137, W, 140)] = K["1"]
    front = blank(W, H)
    paint(front, rect(0, 0, W, 7), "1" + "2ij"[0:1] + "ij", lit=1, dark=2)       # ceiling beam
    for x in range(0, W, 40):
        paint(front, rect(x + 16, 0, x + 23, 10), "12ij"[0] + "2i" + "j", lit=1, dark=1)
    for (x0, sgn) in ((0, 1), (W - 1, -1)):                                      # cobwebs in the top corners
        for k in range(1, 16):
            put(front, x0 + sgn * k, 7 + k // 2, "5") if k % 2 else None
            put(front, x0 + sgn * (k // 2), 7 + k, "5") if k % 2 else None
            put(front, x0 + sgn * k, 7 + k, "4") if k < 11 else None
    for (cx, rx, ry) in ((0, 22, 12), (W, 16, 9)):                               # sacks in the bottom corners
        paint(front, ellipse(W, H, (cx, 139), rx, ry), "12" + "v2", lit=1, dark=0)
    return {"sky": sky, "far": far, "mid": mid, "ground": ground, "front": front}


def flat(layers):
    img = blank(W, H)
    for n in ("sky", "far", "mid", "ground", "front"):
        blit(img, layers[n], 0, 0)
    return img


def main(build=True):
    out = {}
    for name, fn in (("colonnade_bg", colonnade), ("cellar_bg", cellar)):
        layers = fn()
        assert (layers["sky"] >= 0).all(), "sky must be opaque"
        a = Asset(f"Assets/Art/Environment/{name}.aseprite", W, H, ["sky", "far", "mid", "ground", "front"])
        a.add(layers)
        export(a, "ch2", build=build, s=3)
        out[name] = layers
    return out


if __name__ == "__main__":
    out = main("--no-build" not in sys.argv)
    for n, l in out.items():
        scaled(flat(l), 3).save(os.path.join(PREV, f"_dbg_{n}.png"))
    print("ok")
