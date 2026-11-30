"""The other 19 card pictures of the three trees (user approved the 3 drafts' look 2026-11-30: a small full figure
+ a big effect). Same way as cards_tree.py (Riet = her battle frames enlarged 1.4x, the rest drawn here).
Colour by tree: warrior = steel white + warm sparks, arcane = cyan / blue, chain & tools = steel chain + gold sparks.
Run through cards_all.py."""
from cards_tree import *


# ------------------------------------------------------------------ shared bits
def crescent(img, c, rx, ry, a0, a1, thick, keys, rot=0.0, only=None, power=0.7):
    """a sword smear: the outer edge lies on the ellipse (rx, ry) turned by rot deg, between angles a0..a1 (deg,
    0 = right, 90 = down); it is `thick` px wide in the middle and tapers to both ends. keys = outer -> inner."""
    r_ = math.radians(rot)
    span = ((a1 - a0) % 360) or 360
    for y in range(H):
        for x in range(W):
            dx, dy = x + 0.5 - c[0], y + 0.5 - c[1]
            u = dx * math.cos(r_) + dy * math.sin(r_)
            v = -dx * math.sin(r_) + dy * math.cos(r_)
            th = math.degrees(math.atan2(v / ry, u / rx)) % 360
            t = ((th - a0) % 360) / span
            if t > 1:
                continue
            rho = math.hypot(u / rx, v / ry)
            w = thick * (math.sin(math.pi * t) ** power) / ((rx + ry) / 2.0)
            if w > 0 and 1 - w <= rho <= 1:
                if only is not None and get(img, x, y) not in only:
                    continue
                k = keys[min(len(keys) - 1, int((1 - rho) / w * len(keys)))]
                if k != ".":
                    put(img, x, y, k)


def twinkle(img, x, y, size=1, core="W", arm="C"):
    P(img, x, y, core)
    for d in range(1, size + 1):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            P(img, x + dx * d, y + dy * d, core if d < size else arm)


def puff(img, c, r, keys="345"):
    disc(img, c, r, keys[1])
    disc(img, (c[0] - r * 0.3, c[1] - r * 0.35), r * 0.6, keys[2])
    for a in (20, 70, 120):
        P(img, c[0] + r * math.cos(math.radians(a)), c[1] + r * math.sin(math.radians(a)), keys[0])


def ground(img, x0, x1, y=44, key="2"):
    for x in range(x0, x1):
        if (x * 7) % 5 < 3:
            P(img, x, y, key)


def aura(img, c, rx, ry, keys, seed=1, n=22):
    """streaks of light rising round her (only drawn on the dark)"""
    rnd = __import__("random").Random(seed)
    dark = [K["0"], K["1"], K["2"], K["a"]]
    for _ in range(n):
        a = rnd.uniform(0, 2 * math.pi)
        x = c[0] + rx * math.cos(a) * rnd.uniform(0.7, 1.1)
        y = c[1] + ry * math.sin(a) * rnd.uniform(0.5, 1.0)
        L = rnd.randint(2, 6)
        for i in range(L):
            yy, xx = int(round(y - i)), int(round(x))
            if 0 <= yy < H and 0 <= xx < W and img[yy, xx] in dark:
                put(img, xx, yy, keys[min(len(keys) - 1, i * len(keys) // L)])


def bolt(img, p0, p1, key="C", jag=2.0, seed=1, core=None):
    rnd = __import__("random").Random(seed)
    n = 5
    pts = [p0] + [(p0[0] + (p1[0] - p0[0]) * i / n + rnd.uniform(-jag, jag),
                   p0[1] + (p1[1] - p0[1]) * i / n + rnd.uniform(-jag, jag)) for i in range(1, n)] + [p1]
    for a, b in zip(pts, pts[1:]):
        for x, y in pts_line(a[0], a[1], b[0], b[1]):
            put(img, x, y, core if (core and (x + y) % 3 == 0) else key)


def dark_shape(img, c, rx, ry, key="2", rim="3"):
    """an enemy only hinted at: a dark lump with one lit edge"""
    m = ellipse(W, H, c, rx, ry)
    img[m] = K[key]
    img[m & ~shift(m, 1, 1)] = K[rim]
    return m


def stamp(img, rows, x, y):
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != ".":
                put(img, x + i, y + j, ch)


# ------------------------------------------------------------------ warrior tree
def card_horizontal_slash():
    img = night(34, 26, 30, 17)
    crescent(img, (30, 30), 31, 9, 215, 20, 6.5, "WWffe", rot=-4)             # one wide flat sweep round her front
    ground(img, 6, 62)
    place(img, riet("arcane_slash", 4), (22, 44))
    for x, y, k in ((58, 20, "W"), (61, 26, "n"), (55, 17, "n"), (62, 34, "W")):
        P(img, x, y, k)
    return img


def card_power_up():
    img = night(30, 26, 22, 21, inner=(13, 16))
    for r, k in ((19, "k"), (15, "i")):                                         # a ring of heat on the ground
        for a in range(0, 360, 6):
            if (a // 6) % 3:
                P(img, 30 + r * math.cos(math.radians(a)), 43 + r * 0.22 * math.sin(math.radians(a)), k)
    aura(img, (30, 30), 17, 15, "lmn", seed=4, n=30)
    aura(img, (30, 30), 12, 12, "mnW", seed=9, n=12)
    place(img, riet("buff", 2), (30, 44))
    for x, y in ((42, 10), (17, 14), (46, 24), (13, 28)):
        twinkle(img, x, y, 1, "W", "n")
    return img


def card_deep_slash():
    img = night(36, 24, 30, 20)
    crescent(img, (22, 14), 36, 30, 10, 95, 11.0, "WWffeedc", rot=8)           # one heavy cut, wide in the middle
    crescent(img, (22, 14), 29, 23, 25, 85, 2.0, "21", rot=8)                  # the groove it leaves
    place(img, riet("slash", 4), (22, 44))
    for x, y, k in ((50, 40, "n"), (54, 36, "n"), (47, 43, "h"), (57, 41, "W"), (52, 45, "h"), (60, 38, "n")):
        P(img, x, y, k)
    ground(img, 30, 62)
    return img


def card_flurry():
    img = night(36, 24, 30, 20)
    crescent(img, (30, 26), 26, 20, 290, 40, 4.5, "Wffe", rot=-20)             # three cuts laid over each other
    crescent(img, (32, 24), 27, 16, 320, 80, 4.5, "WWfe", rot=18)
    crescent(img, (30, 28), 28, 12, 300, 55, 3.5, "Wfed", rot=-2)
    place(img, riet("counter", 4), (20, 44))
    for x, y in ((56, 12), (60, 26), (54, 38), (48, 8)):
        twinkle(img, x, y, 1, "W", "f")
    for x, y, k in ((62, 18, "n"), (58, 32, "n"), (51, 43, "h")):
        P(img, x, y, k)
    return img


def card_brace():
    img = night(30, 26, 28, 19)
    for i, y in enumerate((16, 21, 26, 31, 36)):                                # the blow comes in from the right and stops
        L = (16, 22, 26, 20, 14)[i]
        for x in range(63 - L, 64):
            P(img, x, y, "2" if (x + i) % 4 == 0 else ("4" if x > 58 else "3"))
    place(img, riet("guard", 4), (24, 44))
    twinkle(img, 46, 27, 3, "W", "n")                                            # where it meets her blade
    for d in (-70, -35, 0, 35, 70):
        ray(img, (46, 27), d, 4, 9, "nh")
    for x in range(2, 14):                                                       # heels dug in: grooves and dust behind
        if x % 2:
            P(img, x, 45, "3")
    puff(img, (6, 42), 3.0, "234"); puff(img, (11, 44), 2.0, "234")
    ground(img, 22, 60)
    return img


def card_crush():
    img = night(34, 22, 26, 22)
    for x in (22, 27, 33, 38):                                                   # falling: streaks above her
        for y in range(0, 9 + (x % 3) * 2):
            P(img, x, y, "2" if y % 3 else "3")
    crescent(img, (44, 24), 12, 24, 255, 70, 5.0, "WWffe", rot=6)               # the blade's path straight down
    place(img, riet("slash", 3), (28, 33))                                       # in the air, blade overhead
    twinkle(img, 53, 43, 2, "W", "n")                                            # where it lands
    for d in (200, 230, 310, 340):
        ray(img, (53, 44), d, 3, 9, "nhi")
    for x in range(38, 64):
        P(img, x, 45, "3" if x % 3 else "4")
    for x, y in ((46, 43), (59, 42), (49, 40), (57, 39), (62, 41)):
        P(img, x, y, "4")
    return img


def card_resolve():
    img = night(32, 28, 22, 18, inner=(12, 12))
    for r in (10, 15):
        for a in range(180, 361, 5):
            P(img, 32 + r * 1.5 * math.cos(math.radians(a)), 44 + r * 0.25 * math.sin(math.radians(a)), "i" if r == 15 else "k")
    place(img, riet("death", 3), (30, 44))                                       # on one knee, the blade set in the ground
    aura(img, (30, 32), 16, 12, "kln", seed=6, n=14)
    for x, y in ((20, 12), (42, 16), (31, 7), (47, 26), (15, 22)):               # embers going up, slowly
        P(img, x, y, "n"); P(img, x, y + 1, "l")
    ground(img, 10, 54)
    return img


# ------------------------------------------------------------------ arcane tree
def card_imbue():
    img = night(34, 24, 22, 20, inner=(10, 16))
    for a in range(0, 360, 12):                                                  # a rune ring behind the blade
        if (a // 12) % 4 != 3:
            P(img, 39 + 12 * math.cos(math.radians(a)), 18 + 11 * math.sin(math.radians(a)), "A")
    aura(img, (39, 18), 9, 12, "ABC", seed=2, n=16)
    place(img, riet("buff", 3), (30, 44))
    steel = [K["e"], K["f"], K["d"]]
    for y in range(0, 30):                                                       # the blade takes the light: steel -> ice
        for x in range(36, 50):
            if img[y, x] in steel:
                img[y, x] = K["C"] if (x + y) % 2 else K["W"]
    for i, (x, y) in enumerate(((45, 5), (49, 11), (34, 6), (51, 20), (30, 12), (41, 1))):
        twinkle(img, x, y, 1 if i % 2 else 0, "W", "B")
    return img


def card_arcane_pierce():
    img = night(36, 26, 30, 16)
    place(img, riet("chain_thrust", 5), (22, 44))
    ys, xs = np.where(np.isin(img, [K["e"], K["f"]]) & (np.mgrid[0:H, 0:W][1] > 34))
    by = int(np.median(ys)) if len(ys) else 27                                   # the blade's row
    for x in range(40, 64):                                                      # a lance of light straight ahead of it
        P(img, x, by, "W")
        P(img, x, by - 1, "C"); P(img, x, by + 1, "C")
        P(img, x, by - 2, "B" if x % 2 else "A"); P(img, x, by + 2, "B" if x % 2 == 0 else "A")
    for cx in (44, 52, 60):                                                      # rings it punches through
        for a in range(0, 360, 20):
            P(img, cx + 2.2 * math.cos(math.radians(a)), by + (9 - (cx - 44) * 0.2) * math.sin(math.radians(a)), "B" if a % 40 else "C")
    for x, y, k in ((40, by - 9, "C"), (47, by + 9, "B"), (55, by - 10, "A"), (61, by + 7, "C")):
        P(img, x, y, k)
    ground(img, 4, 40)
    return img


def card_overcharge():
    img = night(30, 26, 24, 20, inner=(14, 14))
    disc(img, (30, 30), 16, "a", only="12")
    for i, (p0, p1) in enumerate((((30, 28), (8, 8)), ((32, 24), (56, 6)), ((36, 34), (62, 30)), ((24, 34), (2, 30)),
                                  ((30, 20), (34, 0)), ((38, 38), (58, 46)))):
        bolt(img, p0, p1, "B", 2.5, seed=i + 3)
    place(img, riet("arcane_charge", 2), (30, 44))
    for i, (p0, p1) in enumerate((((34, 28), (46, 14)), ((26, 30), (14, 20)), ((38, 36), (50, 40)))):
        bolt(img, p0, p1, "C", 1.5, seed=i + 11, core="W")
    for x, y in ((12, 14), (50, 12), (58, 36), (6, 36)):
        twinkle(img, x, y, 1, "W", "C")
    return img


def card_mana_veil():
    img = night(32, 26, 28, 20)
    place(img, riet("guard", 3), (22, 44))
    for y in range(3, 46):                                                       # a curtain of light hanging in front of her
        bend = 6.0 * math.sin((y - 3) / 43.0 * math.pi)
        for i, k in enumerate("CBBAA"):
            x = 42 + bend + i * 2 + math.sin(y * 0.7 + i) * 1.2
            if (y + i) % (2 if i < 2 else 3):
                P(img, x, y, k)
        P(img, 41 + bend, y, "W" if y % 4 else "C")
    for x, y in ((56, 12), (59, 26), (55, 38)):                                  # what it turns aside
        for d in range(5):
            P(img, x + d, y - d * 0.3, "3" if d % 2 else "4")
        twinkle(img, x - 2, y + 1, 1, "W", "C")
    ground(img, 6, 40)
    return img


def card_twin_wave():
    img = night(36, 24, 30, 20)
    crescent(img, (30, 16), 26, 14, 300, 60, 6.0, "WCCBA", rot=-12)             # two waves leave the blade
    crescent(img, (32, 34), 26, 12, 300, 60, 5.0, "WCBBA", rot=10)
    place(img, riet("arcane_slash", 5), (18, 44))
    for x, y, k in ((60, 8, "C"), (62, 40, "B"), (56, 24, "A"), (48, 4, "B"), (52, 44, "A")):
        P(img, x, y, k)
    return img


def card_star_cleave():
    img = night(36, 22, 30, 22, inner=(18, 12))
    rnd = __import__("random").Random(8)
    for _ in range(46):                                                          # a sky of stars
        x, y = rnd.randint(0, 63), rnd.randint(0, 32)
        if img[y, x] in (K["0"], K["1"], K["2"]):
            P(img, x, y, rnd.choice("5667WhC"))
    crescent(img, (22, 24), 38, 26, 285, 75, 10.0, "WWCChBBA")                  # the cut that splits them
    for x, y in ((50, 6), (58, 16), (60, 30), (46, 2), (56, 40)):
        twinkle(img, x, y, 2, "W", "h")
    place(img, riet("slash", 5), (20, 44))
    return img


# ------------------------------------------------------------------ chain / tools tree
STAR = ["..W..", ".fef.", "WeceW", ".fef.", "..W.."]
STAR2 = ["W...W", ".f.f.", "..c..", ".f.f.", "W...W"]
CALT = [".W.", "fec", "c.c"]
CALT2 = ["W.f", ".e.", "c.c"]


def card_shuriken():
    img = night(36, 24, 30, 18)
    place(img, riet("chain_thrust", 2), (18, 44))
    for i, (x, y) in enumerate(((42, 12), (54, 23), (46, 34))):                 # three, fanned out
        for d in range(3, 14 - i * 2):
            P(img, x - d, y + d * (0.25, 0.0, -0.2)[i], "3" if d % 2 else "c")
        stamp(img, STAR if i != 1 else STAR2, x - 2, y - 2)
    twinkle(img, 61, 23, 1, "W", "n")
    return img


def card_smoke_bomb():
    img = night(32, 26, 28, 20)
    for c, r in (((12, 34), 8), ((52, 36), 9), ((34, 12), 7), ((55, 16), 6)):
        puff(img, c, r, "234")
    place(img, riet("chain_thrust", 1), (30, 44))
    for c, r in (((18, 41), 7), ((42, 42), 8), ((30, 47), 6), ((48, 30), 5), ((9, 24), 5)):    # she is half gone in it
        puff(img, c, r, "345")
    for c, r in (((25, 44), 3.5), ((37, 45), 3.0)):
        puff(img, c, r, "456")
    stamp(img, [".00.", "0320", "0220", ".00."], 45, 5)                          # the bomb's shell
    for x, y in ((50, 4), (51, 2), (49, 2)):
        P(img, x, y, "n")
    return img


def card_chain_bind():
    img = night(34, 24, 30, 20)
    dark_shape(img, (52, 28), 6, 14)                                             # something big, held fast
    place(img, riet("chain_pull", 2), (18, 44))
    chain(img, ((32, 27), (38, 25), (44, 26)), tip=False)                        # taut from her hand
    for i, cy in enumerate((18, 24, 30, 36)):                                    # four turns round it
        for a in range(-10, 191, 9):
            P(img, 52 + 7.2 * math.cos(math.radians(a)), cy + 2.2 * math.sin(math.radians(a)) + (a / 190.0) * 2,
              ("f", "e", "d", "c")[(a // 9 + i) % 4])
    for x, y in ((45, 24), (60, 20), (61, 33)):
        P(img, x, y, "n")
    ground(img, 30, 62)
    return img


def card_caltrops():
    img = night(36, 28, 30, 18)
    for x in range(4, 64):
        P(img, x, 44, "2" if x % 3 else "3")
    place(img, riet("slash", 6), (16, 44))
    for i, (x, y) in enumerate(((36, 40), (43, 43), (49, 39), (55, 42), (60, 38), (40, 36), (52, 45))):   # on the ground
        stamp(img, CALT if i % 2 else CALT2, x, y - 2)
    for x, y in ((36, 24), (45, 20), (53, 26)):                                  # more still in the air
        stamp(img, CALT, x, y)
        for d in range(2, 6):
            P(img, x - d, y - d * 0.5 + 1, "3")
    twinkle(img, 50, 37, 1, "W", "n")
    return img


def card_chain_skewer():
    img = night(36, 24, 30, 18)
    m1 = dark_shape(img, (42, 26), 5, 10)
    m2 = dark_shape(img, (55, 25), 5, 11)
    place(img, riet("chain_thrust", 4), (18, 44))
    for x in range(30, 64):                                                      # the chain goes straight through both
        P(img, x, 26, ("f", "e", "d", "c")[x % 4])
        if not (m1[27, x] or m2[27, x]):
            P(img, x, 27, "c" if x % 2 else "b")
    stamp(img, ["Wf.", "WWf", "Wf."], 61, 25)
    for x in (37, 47, 50, 60):                                                   # in and out of each
        twinkle(img, x, 26, 1, "W", "n")
    for x, y in ((48, 19), (61, 19), (49, 33), (38, 20)):
        P(img, x, y, "n")
    ground(img, 4, 30)
    return img


def card_weight_hook():
    img = night(36, 22, 30, 21)
    for a in range(200, 345, 4):                                                 # the swing the weight went through
        P(img, 34 + 24 * math.cos(math.radians(a)), 30 + 22 * math.sin(math.radians(a)), "a" if a % 8 else "b")
    place(img, riet("chain_pull", 3), (18, 44))
    chain(img, ((32, 26), (36, 4), (54, 2), (56, 13)), tip=False)
    wm = ellipse(W, H, (56.5, 20.5), 6.0, 6.0)                                   # the iron weight
    paint(img, wm, "0234", lit=2, dark=2)
    P(img, 54, 17, "6"); P(img, 55, 17, "5"); P(img, 54, 18, "5")
    for d in range(1, 6):
        P(img, 56 - d * 1.5, 26 + d * 2.0, "3" if d % 2 else "2")
    return img
