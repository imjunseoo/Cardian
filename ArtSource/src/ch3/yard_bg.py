"""The gate statue's battle backdrop: 맞댐의 마당 (main 2026-11-28, story 07 11-4) — built on colonnade_bg's code
(ArtSource/src/ch2/ch2_bg.py): an open-roofed stone yard under the red tree, red leaves over the paving, walled
round by the tree's roots. Review copy ArtSource/ch3/yard_bg.aseprite, not in Assets.
240x140, 1 frame, layers (bottom -> top) sky / far / mid / ground / front like colonnade_bg; the feet line is row 116.
The middle (x 40-200, rows 60-116) stays low in contrast for the fighters; `front` only touches the edges.
Cardian 40 only (battle art).
Run: python ArtSource/src/ch3/yard_bg.py [--no-build]"""
from ch3_kit import *
import ch2_bg as CB
from ch2_bg import bands, rect, arch_mask, speck, runes

W, H = 240, 140
FEET = 116
YY, XX = np.mgrid[0:H, 0:W]
BARK_FAR = ["2", "v", "i", "i"]            # roots in the back, dimmer
BARK_MID = ["v", "i", "i", "j"]            # the statue's roots
LEAVES = ["k", "l", "l", "m"]


def root(img, ctrl, r0, r1, ramp, seed=0, outline="1", grain="v"):
    from ch3_props import path_pts
    pts = path_pts(ctrl, n=80)
    m = tube(img, pts, (r0, r1), ramp, bands=[-0.55, 0.0, 0.5], grain=(grain, [0.22, -0.3]), seed=seed)
    if outline:
        img[m & dilate(~m, 1, diag=False)] = K[outline]
    return m


def leaf_specks(img, mask, dens, seed, keys=LEAVES):
    """fallen red leaves: 2-3 px marks (a lit and a dark pixel), denser where dens is higher"""
    for y, x in zip(*np.where(mask)):
        if h(x, y, seed) % 1000 < dens * 1000:
            k = keys[h(x, y, seed + 1) % len(keys)]
            img[y, x] = K[k]
            if x + 1 < W and mask[y, x + 1]:
                img[y, x + 1] = K["k" if k != "k" else "i"]
            if h(x, y, seed + 2) % 3 == 0 and y + 1 < H and mask[y + 1, x]:
                img[y + 1, x] = K["i"]


def yard():
    # sky: the open roof far above, light falling in
    sky = bands([(0, "7"), (16, "6"), (40, "5")])
    for (cx, cy, rx) in ((84, 8, 26), (160, 12, 30)):
        m = ellipse(W, H, (cx, cy), rx, 1.8)
        sky[m & (sky == K["6"])] = K["7"]
    # far: the yard's back wall of big blocks, its rim broken against the sky; roots pour down it; the small door
    far = blank(W, H)
    rim = 22 + (np.sin(XX[0] / 9.0) * 3 + (np.array([h(x // 6, 0, 3) % 5 for x in range(W)]))).astype(int)
    wall = YY >= rim[None, :]
    wall &= YY < 112
    far[wall] = K["4"]
    for y in range(24, 112):
        course = (y - 24) // 9
        if (y - 24) % 9 == 0:
            far[y, wall[y]] = K["3"]
        for x in range(W):
            if wall[y, x] and (x + course * 13) % 26 == 0:
                far[y, x] = K["3"]
            elif wall[y, x] and (y - 24) % 9 == 1 and (x + course * 13) % 26 != 1:
                far[y, x] = K["5"] if h(x, y, 2) % 3 else K["4"]
    speck(far, wall, "3", 0.03, 5)
    far[wall & ~shift(wall, 0, 1)] = K["5"]                           # the lit broken rim
    # light falling in through the open roof: two slanting shafts over the wall (one step lighter, dithered edges)
    for x0, wd in ((62, 18), (152, 12)):
        d = (XX - x0) - (YY - 22) * 0.55
        shaft = (d >= 0) & (d < wd) & wall
        edge = shaft & ((d < 2) | (d >= wd - 2)) & ((XX + YY) % 2 == 0)
        core = shaft & ~((d < 2) | (d >= wd - 2))
        before = far.copy()
        for a, b in (("3", "4"), ("4", "5"), ("5", "6")):
            far[(before == K[a]) & (core | edge)] = K[b]
    # rune stones set in the wall, dim blue (the stair's stones, asleep here)
    for x, y in ((40, 60), (88, 48), (176, 52), (210, 70)):
        far[y - 2:y + 3, x - 2:x + 3] = K["b"]
        far[y - 2, x - 2:x + 3] = K["c"]; far[y - 2:y + 3, x - 2] = K["c"]
        far[y + 2, x - 2:x + 3] = K["2"]; far[y - 2:y + 3, x + 2] = K["2"]
        far[y, x - 1:x + 2] = K["A"]; far[y - 1:y + 2, x] = K["A"]
    # the red tree's crown over the open roof: a ragged fringe of red leaves along the top, clumps hanging down
    for x in range(W):
        depth = 3 + 3 * math.sin(x / 7.0) + 2 * math.sin(x / 2.3) + (h(x, 0, 8) % 3)
        if 96 <= x <= 140:
            depth -= 4                                                # the open sky shows most in the middle
        for y in range(0, max(0, int(depth))):
            r = h(x, y, 9) % 6
            far[y, x] = K["k" if r < 2 else "l" if r < 4 else "m" if r == 4 else "i"]
    for cx, cy, rx, ry in ((36, 6, 9, 5), (78, 4, 7, 4), (162, 5, 8, 4), (206, 7, 10, 5)):
        m = ellipse(W, H, (cx, cy), rx, ry)
        for y, x in zip(*np.where(m)):
            r = h(x, y, 10) % 7
            far[y, x] = K["k" if r < 3 else "l" if r < 5 else "m" if r == 5 else "i"]
        far[m & ~shift(m, 0, -1)] = K["k"]
    # the small door at the back (to the empty altar), dark, a dim rune band over it
    door = (np.hypot(XX - 120, YY - 92) <= 9) & (YY < 92) | rect(111, 92, 130, 112)
    far[dilate(door, 2) & wall] = K["5"]
    far[dilate(door, 1) & wall] = K["3"]
    far[door] = K["1"]
    runes(far, 113, 76, 1, "A", "A"); runes(far, 125, 76, 1, "A", "A")
    # roots pouring down the back wall from the rim, branching
    for (x0, seed, sway) in ((30, 1, 6), (70, 2, -5), (150, 3, 5), (196, 4, -7), (104, 5, 3)):
        top = int(rim[x0]) - 4
        ctrl = [(x0, top), (x0 + sway, top + 22), (x0 - sway * 0.6, top + 48), (x0 + sway * 0.4, 110)]
        root(far, ctrl, 5.0 if x0 != 104 else 3.0, 2.2, BARK_FAR, seed=seed, outline="1")
        if seed % 2:
            root(far, [(x0 + sway, top + 24), (x0 + sway * 2.6, top + 40), (x0 + sway * 3.2, 104)], 2.4, 1.2, BARK_FAR, seed=seed + 9, outline="1")
    # mid: the roots that wall the yard in - two great ones climb from the ground at each side and bend in over it;
    # the colonnade's broken pillars stand wrapped in them
    mid = blank(W, H)
    low = rect(0, 104, W, 113) & ((YY >= 108) | ((XX // 14) % 3 != 1))   # a low broken kerb along the back
    paint(mid, low, "4566", lit=1, dark=0)
    for ctrl, r0, r1, seed in (
            ([(-6, 118), (8, 90), (20, 52), (30, 18), (52, -6)], 13, 7, 11),          # left wall root
            ([(30, 116), (22, 96), (24, 70), (40, 40), (70, 14), (100, -4)], 6, 3.5, 12),
            ([(246, 118), (232, 88), (222, 54), (210, 22), (188, -6)], 13, 7, 13),     # right wall root
            ([(212, 116), (220, 96), (216, 68), (200, 40), (172, 16), (140, -4)], 6, 3.5, 14),
            ([(44, 114), (40, 104), (44, 96)], 3.0, 1.6, 15),                           # rootlets out of the paving
            ([(196, 114), (200, 104), (196, 98)], 3.0, 1.6, 16)):
        root(mid, ctrl, r0, r1, BARK_MID, seed=seed)
    for x0, x1, seed in ((0, 40, 3), (200, 240, 7)):                  # moss on the big roots
        for x in range(x0, x1):
            for y in range(0, 112):
                if mid[y, x] == K["j"] and h(x, y, seed) % 5 == 0:
                    mid[y, x] = K["y"]
    # ground: the paving of colonnade_bg, under a carpet of red leaves (thinner in the middle where they fight)
    ground = blank(W, H)
    ground[rect(0, 112, W, 128)] = K["5"]
    ground[112] = K["6"]; ground[113] = K["6"]
    for y in (118, 123):
        ground[y, :] = K["4"]
    for i in range(-4, 30):
        xt = 120 + (i - 12.5) * 12
        for y in range(114, 128):
            x = int(xt + (xt - 120) * (y - 114) * 0.018 + (6 if ((y - 113) // 5) % 2 else 0))
            if 0 <= x < W and y not in (118, 123):
                ground[y, x] = K["4"]
    ground[rect(0, 128, W, 137)] = K["4"]
    ground[128] = K["3"]
    for y in range(129, 137):
        for x in range(W):
            if (y - 129) % 4 == 3 or (x + 9 * ((y - 129) // 4)) % 18 == 0:
                ground[y, x] = K["3"]
    ground[rect(0, 137, W, 140)] = K["2"]
    pave = rect(0, 112, W, 140)
    for band, dens in (((XX < 50) | (XX > 190), 0.15), (((XX >= 50) & (XX < 80)) | ((XX > 160) & (XX <= 190)), 0.08),
                       ((XX >= 80) & (XX <= 160), 0.035)):
        leaf_specks(ground, pave & band, dens, 21)
    # front: the great roots' feet in the bottom corners, hanging rootlets at the top, a few leaves in the air
    front = blank(W, H)
    root(front, [(-10, 150), (6, 128), (26, 124), (44, 140)], 9, 6, BARK_MID, seed=31)
    root(front, [(250, 150), (234, 128), (214, 126), (198, 142)], 9, 6, BARK_MID, seed=32)
    for x0, n, seed in ((6, 26, 41), (16, 18, 42), (226, 22, 43), (214, 14, 44)):
        root(front, [(x0, -4), (x0 + 2, n * 0.5), (x0 - 1, n)], 1.8, 0.9, BARK_MID, seed=seed)
    for x, y, a in ((70, 46, 20), (176, 36, -30), (132, 20, 60), (30, 70, -10), (214, 64, 40)):
        from ch3_props import leaf
        leaf(front, x, y, a)
        front[(front >= 0) & np.isin(front, [K[k] for k in ("Rd2", "Rd3", "Rd4", "Rd5")])] = front[(front >= 0) & np.isin(front, [K[k] for k in ("Rd2", "Rd3", "Rd4", "Rd5")])]
    # battle art is Cardian 40: the field-leaf colours -> red leaf keys
    for a, b in (("Rd2", "k"), ("Rd3", "l"), ("Rd4", "l"), ("Rd5", "m")):
        front[front == K[a]] = K[b]
    leaf_specks(front, rect(0, 120, 50, 140) & (front < 0), 0.12, 51)
    leaf_specks(front, rect(190, 120, 240, 140) & (front < 0), 0.12, 52)
    return {"sky": sky, "far": far, "mid": mid, "ground": ground, "front": front}


def flat(layers):
    img = blank(W, H)
    for n in ("sky", "far", "mid", "ground", "front"):
        blit(img, layers[n], 0, 0)
    return img


def main(build=True):
    layers = yard()
    assert (layers["sky"] >= 0).all(), "sky must be opaque"
    a = Asset(f"{OUT3}/yard_bg.aseprite", W, H, ["sky", "far", "mid", "ground", "front"])
    a.add(layers)
    if build:
        export(a, "ch3", previews=False)
    return layers


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
    print("ok - review sheets: python ArtSource/src/ch3/ch3_preview.py")
