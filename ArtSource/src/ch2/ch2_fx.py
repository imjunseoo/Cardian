"""First-pass battle effects asked for by the FX session (2026-11-26, Docs/FX_LOG.md 1-18b / 1-18c). No PixelLab.
The FX session takes them over (timing, polish, verify_fx); nothing in ArtSource/fx is touched by this script.
  Assets/Art/FX/fx_deflect.aseprite     32x32  play 5x40           Riet bats a thrown stone away (up and to the right)
  Assets/Art/FX/fx_boss_wind.aseprite   32x32  start 6x60, loop 4x80   Rust Fang winds its jaw gear (centre = jaw)
  Assets/Art/FX/fx_boss_chomp.aseprite  48x48  play 6x40           the bite lands (boss on the right -> Riet on the left)
  Assets/Art/FX/fx_boss_jam.aseprite    32x32  play 6x60, loop 4x120   the gear jams, then smokes for a turn
World grid, layer `fx`, pivot = canvas centre, no outline, no semi-transparency, Cardian palette only.
Run: python ArtSource/src/ch2/ch2_fx.py [--no-build]"""
from ch2_kit import *
import random

BGW = (35, 86, 90)


def P(img, x, y, key):
    put(img, int(round(x)), int(round(y)), key)


def disc(img, cx, cy, r, key):
    ys, xs = np.mgrid[0:img.shape[0], 0:img.shape[1]]
    img[(xs - cx) ** 2 + (ys - cy) ** 2 <= r * r + r * 0.6] = K[key]


def ray(img, x0, y0, deg, r0, r1, keys):
    n = max(1, int(round(r1 - r0)))
    a = math.radians(deg)
    for i in range(n + 1):
        r = r0 + (r1 - r0) * i / n
        P(img, x0 + r * math.cos(a), y0 + r * math.sin(a), keys[min(len(keys) - 1, i * len(keys) // (n + 1))])


def arc(img, c, r, a0, a1, keys, thick=1):
    """arc of a circle from angle a0 to a1 (deg, 0 = right, 90 = down); keys = colours along it"""
    n = int(abs(a1 - a0) * r / 40) + 2
    for i in range(n + 1):
        t = i / n
        a = math.radians(a0 + (a1 - a0) * t)
        k = keys[min(len(keys) - 1, int(t * len(keys)))]
        if k == ".":
            continue
        for d in range(thick):
            P(img, c[0] + (r - d) * math.cos(a), c[1] + (r - d) * math.sin(a), k)


def gear_ring(img, c, r, phase, body, tooth, tip=None, n=8, width=2.0, tooth_h=2.6, frac=0.45, gaps=0.0):
    """a toothed ring (an outline of a gear, the sprite shows through the middle)"""
    ys, xs = np.mgrid[0:img.shape[0], 0:img.shape[1]]
    dx, dy = xs + 0.5 - c[0], ys + 0.5 - c[1]
    d = np.hypot(dx, dy)
    th = (np.arctan2(dy, dx) / (2 * math.pi) * n - phase) % 1.0
    ringm = (d <= r) & (d > r - width)
    if gaps:
        ringm &= th > gaps
    img[ringm] = K[body]
    tm = (d > r) & (d <= r + tooth_h) & (th < frac)
    img[tm] = K[tooth]
    if tip:
        img[tm & (d > r + tooth_h - 1.2)] = K[tip]


# ------------------------------------------------------------------ fx_deflect
def deflect():
    W = H = 32
    c = (16.0, 16.0)
    sw = (24.0, 26.0)                       # centre of the blade's sweep circle; it passes through c
    rnd = random.Random(7)
    sparks = [(rnd.uniform(-80, 15), rnd.uniform(5, 9), rnd.choice("nnhW")) for _ in range(9)]     # up / right
    chips = [(rnd.uniform(-60, 30), rnd.uniform(4, 7), rnd.choice("345")) for _ in range(6)]
    fr = []
    for k in range(5):
        f = blank(W, H)
        if k == 0:
            arc(f, sw, 12.8, 176, 286, "BBffWWWWWffBB", thick=2)
            arc(f, sw, 13.8, 200, 266, "BCCCB")
            disc(f, c[0], c[1], 4.2, "C")
            disc(f, c[0], c[1], 2.6, "W")
            for d_, r1 in ((-45, 10), (135, 7), (45, 6), (225, 6)):
                ray(f, c[0], c[1], d_, 4, r1, "CB")
        else:
            t = k / 4.0
            if k == 1:
                arc(f, sw, 12.8, 190, 280, "ABBCffCBA")
                disc(f, c[0], c[1], 2.2, "n")
                disc(f, c[0], c[1], 1.0, "W")
            elif k == 2:
                arc(f, sw, 12.8, 215, 262, "A.B.A")
            for ang, sp, col in sparks[: (9, 9, 7, 5, 3)[k]]:
                r = sp * (0.5 + 1.5 * t)
                x = c[0] + r * math.cos(math.radians(ang))
                y = c[1] + r * math.sin(math.radians(ang)) + 3 * t * t
                col = col if k < 3 else ("h" if col in "nW" else "g")
                P(f, x, y, col)
                if k == 1:
                    P(f, x - math.cos(math.radians(ang)), y - math.sin(math.radians(ang)), "h")
            for ang, sp, col in chips[: (6, 6, 5, 4, 2)[k]]:
                r = sp * (0.4 + 1.3 * t)
                x = c[0] + r * math.cos(math.radians(ang))
                y = c[1] + r * math.sin(math.radians(ang)) + 7 * t * t
                P(f, x, y, col)
                if k <= 2:
                    P(f, x + 1, y, col)
        fr.append(f)
    a = Asset("Assets/Art/FX/fx_deflect.aseprite", W, H, ["fx"], preview_bg=BGW)
    a.tag("play", fr, 40)
    return a


# ------------------------------------------------------------------ fx_boss_wind
def boss_wind():
    W = H = 32
    c = (16.0, 16.0)
    start = []
    phases = (0.0, 0.15, 0.42, 0.85, 1.45, 2.2)
    look = (("i", "i", None), ("i", "j", None), ("j", "j", "g"), ("j", "g", "h"), ("j", "g", "h"), ("g", "h", "n"))
    for k in range(6):
        f = blank(W, H)
        body, tooth, tip = look[k]
        gear_ring(f, c, 10.5, phases[k], body, tooth, tip, gaps=(0.5, 0.35, 0.2, 0.0, 0.0, 0.0)[k])
        if k >= 2:                                         # a click spark on one tooth, further round each frame
            a_ = math.radians(-60 + k * 55)
            x, y = c[0] + 14 * math.cos(a_), c[1] + 14 * math.sin(a_)
            P(f, x, y, "W")
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                P(f, x + dx, y + dy, "n")
        if k >= 4:                                         # speed streaks
            for d_ in (20, 140, 260):
                arc(f, c, 14.5, d_ + k * 30, d_ + k * 30 + 26, "hg")
        start.append(f)
    loop = []
    for k in range(4):
        f = blank(W, H)
        gear_ring(f, c, 10.5, k * 0.25, "j", "g", "h")
        for d_ in (0, 120, 240):
            arc(f, c, 14.5, d_ + k * 90, d_ + k * 90 + 30, "hg.")
        if k in (0, 2):
            a_ = math.radians(40 if k == 0 else 200)
            x, y = c[0] + 13.5 * math.cos(a_), c[1] + 13.5 * math.sin(a_)
            P(f, x, y, "W"); P(f, x + 1, y, "n"); P(f, x, y - 1, "n")
        loop.append(f)
    a = Asset("Assets/Art/FX/fx_boss_wind.aseprite", W, H, ["fx"], preview_bg=BGW)
    a.tag("start", start, 60)
    a.tag("loop", loop, 80)
    return a


# ------------------------------------------------------------------ fx_boss_chomp
def teeth_row(img, cy, x0, x1, up, gap, body, edge, tip, bow=3.0, n=5, th_max=6.0):
    """a bowed row of gear teeth: a thin back band + separate triangular teeth pointing at the bite line.
    up=False = the upper jaw (teeth point down), up=True = the lower jaw (teeth point up)."""
    w = (x1 - x0) / n
    sgn = 1 if not up else -1
    for x in range(int(x0), int(x1)):
        t = (x - x0) / (x1 - x0)
        yb = cy - sgn * gap - sgn * bow * ((2 * t - 1) ** 2) - sgn * th_max       # the ends curl away from the bite
        u = ((x - x0) % w) / w
        th = th_max * (1 - abs(2 * u - 1) * 1.25)                                # gaps between the teeth
        P(img, x, yb, body); P(img, x, yb - sgn, body)
        n_px = int(round(th))
        for d in range(1, n_px + 1):
            P(img, x, yb + sgn * d, tip if d == n_px and th > th_max - 1.2 else (edge if u < 0.5 else body))


def boss_chomp():
    W = H = 48
    c = (24.0, 24.0)
    rnd = random.Random(11)
    chips = [(rnd.uniform(120, 240), rnd.uniform(6, 13), rnd.choice("ijjg")) for _ in range(10)]    # fly LEFT
    sparks = [(rnd.uniform(140, 220), rnd.uniform(7, 14), rnd.choice("nnW")) for _ in range(7)]
    fr = []
    for k in range(6):
        f = blank(W, H)
        if k == 0:
            teeth_row(f, c[1], 9, 41, False, 4, "j", "g", "h")
            teeth_row(f, c[1], 12, 44, True, 4, "j", "g", "h")
            disc(f, 20, c[1], 6.0, "n")
            disc(f, 20, c[1], 3.8, "W")
            for d_ in (180, 150, 210, 120, 240):
                ray(f, 20, c[1], d_, 6, 12 if d_ == 180 else 9, "nh")
        elif k == 1:
            teeth_row(f, c[1], 9, 41, False, -2, "j", "g", "h")
            teeth_row(f, c[1], 12, 44, True, -2, "j", "g", "h")
            disc(f, 19, c[1], 2.6, "n")
        elif k == 2:
            teeth_row(f, c[1], 9, 41, False, -1, "i", "j", "g")
            teeth_row(f, c[1], 12, 44, True, -1, "i", "j", "g")
        elif k == 3:
            for x in range(11, 42, 3):                         # the rows break up
                P(f, x, c[1] - 5 - (x % 2), "i"); P(f, x + 1, c[1] + 5 + (x % 2), "i")
        if k >= 1:
            t = (k - 1) / 4.0
            for ang, sp, col in chips[: (0, 10, 10, 8, 6, 3)[k]]:
                r = sp * (0.5 + 1.4 * t)
                x = 20 + r * math.cos(math.radians(ang))
                y = c[1] + r * math.sin(math.radians(ang)) + 8 * t * t
                P(f, x, y, col)
                if k <= 2:
                    P(f, x + 1, y, col)
            for ang, sp, col in sparks[: (0, 7, 6, 4, 2, 0)[k]]:
                r = sp * (0.6 + 1.5 * t)
                x = 20 + r * math.cos(math.radians(ang))
                y = c[1] + r * math.sin(math.radians(ang))
                P(f, x, y, col if k < 3 else "h")
                if k == 1:
                    P(f, x + 1, y, "h")
        fr.append(f)
    a = Asset("Assets/Art/FX/fx_boss_chomp.aseprite", W, H, ["fx"], preview_bg=BGW)
    a.tag("play", fr, 40)
    return a


# ------------------------------------------------------------------ fx_boss_jam
def smoke(img, x, y, r, keys="345"):
    disc(img, x, y, r, keys[1])
    disc(img, x - r * 0.3, y - r * 0.3, r * 0.55, keys[2])
    P(img, x + r * 0.7, y + r * 0.6, keys[0])


def boss_jam():
    W = H = 32
    c = (16.0, 16.0)
    play = []
    rnd = random.Random(5)
    burst = [(rnd.uniform(0, 360), rnd.uniform(11, 15)) for _ in range(9)]
    for k in range(6):
        f = blank(W, H)
        if k <= 1:                                             # grinding: the ring judders, sparks all round
            gear_ring(f, (c[0] + (1 if k else 0), c[1]), 10.5, 0.2 + 0.12 * k, "j", "g", "h")
            for ang, r in burst[: 9 if k == 0 else 6]:
                ray(f, c[0], c[1], ang + k * 14, r - 2, r + (1 if k == 0 else 0), "Wn" if k == 0 else "nh")
        elif k == 2:                                           # clack: stopped dead
            gear_ring(f, c, 10.5, 0.45, "i", "j", None)
            x, y = c[0] + 9, c[1] - 9
            P(f, x, y, "W")
            for d_ in range(1, 4):
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    P(f, x + dx * d_, y + dy * d_, "W" if d_ == 1 else "n")
        else:                                                  # a puff of smoke rises
            t = k - 3
            gear_ring(f, c, 10.5, 0.45, "i", "i", None, gaps=0.3 + 0.2 * t)
            smoke(f, c[0] + 2 + t, c[1] - 8 - 3 * t, 4.0 - 0.9 * t)
            if t < 2:
                smoke(f, c[0] - 4 - t, c[1] - 5 - 4 * t, 2.6 - 0.7 * t)
        play.append(f)
    loop = []
    for k in range(4):                                         # jammed for a turn: a thin thread of smoke, a spark now and then
        f = blank(W, H)
        for i in range(9):
            y = c[1] - 4 - i - k * 0.0
            x = c[0] + 2 + math.sin((i + k * 1.6) * 0.9) * 1.6
            if (i + k) % 4 != 3:
                P(f, x, y, "5" if i < 4 else ("4" if i < 7 else "3"))
        P(f, c[0] + 3 + (k % 2), c[1] - 14 - (k % 2), "3")
        if k == 1:
            P(f, c[0] - 6, c[1] + 3, "W"); P(f, c[0] - 7, c[1] + 4, "n"); P(f, c[0] - 5, c[1] + 2, "n")
        if k == 2:
            P(f, c[0] - 8, c[1] + 6, "h")
        loop.append(f)
    a = Asset("Assets/Art/FX/fx_boss_jam.aseprite", W, H, ["fx"], preview_bg=BGW)
    a.tag("play", play, 60)
    a.tag("loop", loop, 120)
    return a


def main(build=True):
    out = []
    for fn in (deflect, boss_wind, boss_chomp, boss_jam):
        a = fn()
        p = os.path.join(ROOT, a.out)
        if build and os.path.exists(p) and "--force" not in sys.argv and not os.path.exists(os.path.join(px.TMP, a.name, "build.lua")):
            raise SystemExit(f"{a.out} already exists and was not made by this script")
        export(a, "ch2", build=build, s=4)
        out.append(a)
    return out


if __name__ == "__main__":
    out = main("--no-build" not in sys.argv)
    rows = []
    for a in out:
        for name, f0, f1 in a.tags:
            fr = [np.pad(a.flat(i), ((0, 48 - a.h), (0, 48 - a.w)), constant_values=-1) for i in range(f0, f1 + 1)]
            rows.append((a.name + " " + name, fr))
    print(sheet(rows, os.path.join(PREV, "_dbg_fx.png"), s=4, bg=BGW, label=False))
