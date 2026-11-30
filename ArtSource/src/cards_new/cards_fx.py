"""First-pass effects for the seven key cards (main 2026-11-30). Drawn in Python, no PixelLab, in the grain of the
existing FX (flat colours, no outline, no semi-transparency, Cardian palette, pivot = canvas centre, layer `fx`).
Review copies only: ArtSource/cards_new/fx/<name>.aseprite (+ sheets / gifs in ArtSource/previews/cards_new/).
  fx_flash_line 160x16 play 6      fx_flash_mark 48x48 play 5      fx_crush_quake 96x32 play 7
  fx_mana_orb 24x24 grow 4 + loop 4      fx_mana_blast 80x80 play 8
  fx_star_gather 48x48 loop 4      fx_star_wave 64x96 play 7      fx_chain_whirl 64x64 loop 4
  fx_shuriken 8x8 loop 4      fx_smoke_cloud 96x64 burst 5 + loop 4 + fade 4
Run: python ArtSource/src/cards_new/cards_fx.py [--no-build]"""
import os, sys, math, random
HERE = os.path.dirname(os.path.abspath(__file__))
for d in ("../ch2", "../../tools"):
    sys.path.insert(0, os.path.join(HERE, d))
from ch2_kit import *

OUT = "ArtSource/cards_new/fx"
BGW = (35, 86, 90)


def P(img, x, y, key):
    if key != ".":
        put(img, int(round(x)), int(round(y)), key)


def disc(img, c, r, key, ry=None):
    ys, xs = np.mgrid[0:img.shape[0], 0:img.shape[1]]
    ry = r if ry is None else ry
    img[((xs + 0.5 - c[0]) / max(r, 0.01)) ** 2 + ((ys + 0.5 - c[1]) / max(ry, 0.01)) ** 2 <= 1.0] = K[key]


def ringm(img, c, r0, r1, key, dash=None, ry_scale=1.0):
    ys, xs = np.mgrid[0:img.shape[0], 0:img.shape[1]]
    dx, dy = xs + 0.5 - c[0], (ys + 0.5 - c[1]) / ry_scale
    d = np.hypot(dx, dy)
    m = (d > r0) & (d <= r1)
    if dash:
        th = np.degrees(np.arctan2(dy, dx)) % 360
        m &= ((th // dash[0]) % dash[1]) == 0
    img[m] = K[key]


def ray(img, c, deg, r0, r1, keys):
    n = max(1, int(round(r1 - r0)))
    a = math.radians(deg)
    for i in range(n + 1):
        r = r0 + (r1 - r0) * i / n
        P(img, c[0] + r * math.cos(a), c[1] + r * math.sin(a), keys[min(len(keys) - 1, i * len(keys) // (n + 1))])


def twinkle(img, x, y, size=1, core="W", arm="C"):
    P(img, x, y, core)
    for d in range(1, size + 1):
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            P(img, x + dx * d, y + dy * d, core if d < size else arm)


def crescent(img, c, rx, ry, a0, a1, thick, keys, rot=0.0, power=0.7):
    h, w = img.shape
    r_ = math.radians(rot)
    span = ((a1 - a0) % 360) or 360
    for y in range(h):
        for x in range(w):
            dx, dy = x + 0.5 - c[0], y + 0.5 - c[1]
            u = dx * math.cos(r_) + dy * math.sin(r_)
            v = -dx * math.sin(r_) + dy * math.cos(r_)
            t = ((math.degrees(math.atan2(v / ry, u / rx)) - a0) % 360) / span
            if t > 1:
                continue
            rho = math.hypot(u / rx, v / ry)
            wd = thick * (math.sin(math.pi * t) ** power) / ((rx + ry) / 2.0)
            if wd > 0 and 1 - wd <= rho <= 1:
                P(img, x, y, keys[min(len(keys) - 1, int((1 - rho) / wd * len(keys)))])


def puff(img, c, r, keys="3456"):
    """a small dust puff: base + a lit top (no dark ball shading)"""
    if r < 0.8:
        P(img, c[0], c[1], keys[1])
        return
    disc(img, c, r, keys[1], r * 0.8)
    disc(img, (c[0] - r * 0.2, c[1] - r * 0.3), r * 0.6, keys[2], r * 0.45)


# ------------------------------------------------------------------ 일섬
def flash_line():
    W, H = 160, 16
    fr = []
    for k in range(6):
        f = blank(W, H)
        for x in range(W):
            t = abs(x - 80) / 80.0
            if k == 0:
                if x < 100 and x % 2 == 0:
                    P(f, x, 8, "C")
            elif k == 1:
                P(f, x, 8, "W")
                if t < 0.5:
                    P(f, x, 7, "C")
            elif k == 2:
                P(f, x, 8, "W"); P(f, x, 7, "W" if t < 0.8 else "C")
                if t < 0.9:
                    P(f, x, 6, "C"); P(f, x, 9, "C")
                if t < 0.6 and x % 2:
                    P(f, x, 5, "B"); P(f, x + 1, 10, "B")
            elif k == 3:
                P(f, x, 8, "W" if t < 0.7 else "C")
                if t < 0.6:
                    P(f, x, 7, "C")
                if t < 0.4 and x % 3 == 0:
                    P(f, x, 9, "B")
            elif k == 4:
                if x % 3:
                    P(f, x, 8, "C" if t < 0.5 else "B")
                if t < 0.3 and x % 4 == 0:
                    P(f, x, 7, "B")
            else:
                if x % 5 == 0 and t < 0.8:
                    P(f, x, 8, "A")
        if k in (2, 3):
            for x, d in ((30, -3), (58, 4), (92, -4), (121, 3), (140, -2)):
                P(f, x + k * 3, 8 + d, "C" if k == 2 else "B")
        fr.append(f)
    return "fx_flash_line", W, H, [("play", fr, 40)]


def flash_mark():
    W = H = 48
    c = (24.0, 24.0)
    rnd = random.Random(2)
    bits = [(rnd.uniform(0, 360), rnd.uniform(6, 16), rnd.choice("WCCB")) for _ in range(12)]
    fr = []

    def cut(f, a_deg, L, keys, gap=0.0, wide=0):
        a = math.radians(a_deg)
        for i in range(-L, L + 1):
            if abs(i) < gap:
                continue
            t = abs(i) / L
            x, y = c[0] + i * math.cos(a), c[1] + i * math.sin(a)
            P(f, x, y, keys[0] if t < 0.7 else keys[-1])
            for d in range(1, wide + 1):
                if t < 0.75 - d * 0.2:
                    P(f, x - d * math.sin(a), y + d * math.cos(a), keys[min(len(keys) - 1, d)])
                    P(f, x + d * math.sin(a), y - d * math.cos(a), keys[min(len(keys) - 1, d)])
    for k in range(5):
        f = blank(W, H)
        if k == 0:
            cut(f, 45, 16, "WC")
        elif k == 1:
            cut(f, 45, 20, "WCB", wide=2); cut(f, 135, 20, "WCB", wide=2)
            disc(f, c, 4.5, "C"); disc(f, c, 2.8, "W")
        elif k == 2:
            cut(f, 45, 21, "CB", gap=4, wide=1); cut(f, 135, 21, "CB", gap=4, wide=1)
            disc(f, c, 2.0, "C")
        elif k == 3:
            cut(f, 45, 21, "BA", gap=9); cut(f, 135, 21, "BA", gap=9)
        if k >= 1:
            t = (k - 1) / 3.0
            for ang, sp, col in bits[: (0, 12, 12, 8, 4)[k]]:
                r = sp * (0.5 + 1.2 * t)
                P(f, c[0] + r * math.cos(math.radians(ang)), c[1] + r * math.sin(math.radians(ang)) + 4 * t * t,
                  col if k < 3 else ("B" if col != "B" else "A"))
        fr.append(f)
    return "fx_flash_mark", W, H, [("play", fr, 50)]


# ------------------------------------------------------------------ 내려찍기
def crush_quake():
    W, H = 96, 32
    c = (48.0, 23.0)
    rnd = random.Random(6)
    cracks = []
    for sgn in (-1, 1):
        for j in range(3):
            pts = [(c[0], c[1] + 1)]
            ang = rnd.uniform(-0.25, 0.35) + j * 0.12
            for s in range(1, 8):
                x = pts[-1][0] + sgn * rnd.uniform(3, 6)
                y = pts[-1][1] + ang * 3 + rnd.uniform(-1.2, 1.2)
                pts.append((x, min(H - 2, max(c[1] - 1, y))))
            cracks.append(pts)
    rocks = [(rnd.uniform(-34, 34), rnd.uniform(6, 14), rnd.choice("345")) for _ in range(11)]
    fr = []
    for k in range(7):
        f = blank(W, H)
        grow = (0.25, 0.6, 1.0, 1.0, 1.0, 1.0, 1.0)[k]
        ckey = ("1", "1", "1", "1", "2", "2", "3")[k]
        if k < 6:
            for pts in cracks:
                n = max(2, int(len(pts) * grow))
                for a, b in zip(pts[:n], pts[1:n]):
                    for x, y in pts_line(a[0], a[1], b[0], b[1]):
                        P(f, x, y, ckey)
                        if k < 3:
                            P(f, x, y - 1, "n" if k == 0 else ("h" if k == 1 else "4"))
        if k == 0:
            disc(f, (c[0], c[1] - 1), 6, "n", 4); disc(f, (c[0], c[1] - 1), 3.6, "W", 2.6)
            for d_ in (200, 235, 270, 305, 340):
                ray(f, (c[0], c[1] - 1), d_, 5, 11, "nh")
        rx = (8, 16, 24, 31, 37, 41, 44)[k]                           # the dust ring rolling outwards
        size = (3.0, 3.6, 3.4, 3.0, 2.4, 1.8, 1.0)[k]
        for i in range(14):
            a = i / 14.0 * 2 * math.pi + 0.2
            x, y = c[0] + rx * math.cos(a), c[1] + 1 + rx * 0.16 * math.sin(a) - (2 if k < 4 else 1)
            if k >= 5 and i % 2:
                continue
            puff(f, (x, y), size * (0.7 + 0.3 * math.sin(i * 2.1)), "3456" if k < 4 else "2345")
        t = k / 6.0
        for dx, v, col in rocks[: (6, 11, 11, 9, 7, 4, 0)[k]]:        # chunks thrown up, falling back
            x = c[0] + dx * (0.3 + 0.9 * t)
            y = c[1] - v * 4 * t * (1 - t) * 1.6 - 1
            P(f, x, y, col); P(f, x + 1, y, col) if k < 4 else None
        fr.append(f)
    return "fx_crush_quake", W, H, [("play", fr, 50)]


# ------------------------------------------------------------------ 마력 폭발
def mana_orb():
    W = H = 24
    c = (12.0, 12.0)

    def orb(f, r, k=0):
        if r >= 4:
            for a in range(0, 360, 45):
                P(f, c[0] + (r + 2.2) * math.cos(math.radians(a + k * 22.5)), c[1] + (r + 2.2) * math.sin(math.radians(a + k * 22.5)), "A")
        disc(f, c, r, "B")
        disc(f, c, r * 0.72, "C")
        disc(f, (c[0] - r * 0.15, c[1] - r * 0.15), r * 0.42, "W")
    grow, loop = [], []
    for k, r in enumerate((1.2, 2.6, 4.0, 5.6)):
        f = blank(W, H)
        orb(f, r)
        for a in (30, 150, 270):                                     # light drawn in
            ray(f, c, a + k * 20, r + 5 - k, r + 2, "AB")
        grow.append(f)
    for k in range(4):
        f = blank(W, H)
        orb(f, 5.6 + (0.5 if k % 2 else 0.0), k)
        for j in range(2):                                           # two motes going round
            a = math.radians(k * 90 + j * 180 + 20)
            twinkle(f, c[0] + 9 * math.cos(a), c[1] + 9 * math.sin(a) * 0.8, 1 if (k + j) % 2 else 0, "W", "C")
        loop.append(f)
    return "fx_mana_orb", W, H, [("grow", grow, 60), ("loop", loop, 80)]


def mana_blast():
    W = H = 80
    c = (40.0, 40.0)
    rnd = random.Random(4)
    shards = [(rnd.uniform(0, 360), rnd.uniform(14, 30), rnd.choice("CCBBA")) for _ in range(26)]
    fr = []
    for k in range(8):
        f = blank(W, H)
        if k == 0:
            disc(f, c, 13, "B"); disc(f, c, 10, "C"); disc(f, c, 6.5, "W")
            for d_ in range(0, 360, 45):
                ray(f, c, d_ + 10, 10, 18, "CB")
        elif k == 1:
            disc(f, c, 27, "A"); ringm(f, c, 25, 27, "B", dash=(15, 2))
            disc(f, c, 22, "B"); disc(f, c, 17, "C"); disc(f, c, 11, "W")
            for d_ in range(0, 360, 30):
                ray(f, c, d_ + 5, 20, 34 if (d_ // 30) % 2 else 29, "CBA")
        elif k == 2:
            ringm(f, c, 27, 34, "B"); ringm(f, c, 29, 32, "C"); ringm(f, c, 34, 36, "A", dash=(12, 2))
            disc(f, c, 13, "B"); disc(f, c, 9, "C"); disc(f, c, 5, "W")
            for d_ in range(0, 360, 60):
                ray(f, c, d_ + 20, 14, 26, "CB")
        elif k == 3:
            ringm(f, c, 33, 37, "B"); ringm(f, c, 34.5, 36, "C", dash=(10, 3)); ringm(f, c, 37, 38.5, "A", dash=(8, 2))
            disc(f, c, 7, "B"); disc(f, c, 4, "C")
        elif k == 4:
            ringm(f, c, 36, 38.5, "B", dash=(10, 2)); ringm(f, c, 38.5, 39.5, "A", dash=(6, 2))
            disc(f, c, 3, "B")
        elif k == 5:
            ringm(f, c, 37.5, 39.5, "A", dash=(9, 3))
        if k >= 1:
            t = (k - 1) / 6.0
            for ang, sp, col in shards[: (0, 26, 26, 22, 18, 12, 7, 3)[k]]:
                r = sp * (0.55 + 0.75 * t)
                x, y = c[0] + r * math.cos(math.radians(ang)), c[1] + r * math.sin(math.radians(ang))
                col = col if k < 4 else ("B" if col == "C" else "A")
                P(f, x, y, col)
                if k < 4 and col == "C":
                    P(f, x - math.cos(math.radians(ang)), y - math.sin(math.radians(ang)), "B")
        fr.append(f)
    return "fx_mana_blast", W, H, [("play", fr, 50)]


# ------------------------------------------------------------------ 별 가르기
def star_gather():
    W = H = 48
    end = (24.0, 40.0)
    starts = [(3, 2, "W"), (12, 0, "h"), (22, 1, "C"), (33, 0, "W"), (44, 3, "h"), (0, 18, "C"), (47, 16, "W")]
    fr = []
    for k in range(4):
        f = blank(W, H)
        for si, (sx, sy, col) in enumerate(starts):
            for j in range(3):                                        # three motes per stream, a third apart
                t = ((j / 3.0) + (k / 12.0) + si * 0.07) % 1.0
                e = t * t * 0.5 + t * 0.5                             # they speed up as they fall in
                x, y = sx + (end[0] - sx) * e, sy + (end[1] - sy) * e
                size = 0 if t < 0.35 else (1 if t < 0.8 else 0)
                twinkle(f, x, y, size, col if t < 0.85 else "W", "C" if col != "h" else "h")
                if 0.35 < t < 0.8:                                    # a short tail behind it
                    P(f, x - (end[0] - sx) * 0.05, y - (end[1] - sy) * 0.05, "B" if col != "h" else "g")
        disc(f, end, 3.2 + (0.6 if k % 2 else 0), "C"); disc(f, end, 1.8, "W")
        for a in (0, 90, 180, 270):
            ray(f, end, a + k * 22, 4, 6, "C")
        fr.append(f)
    return "fx_star_gather", W, H, [("loop", fr, 80)]


def star_wave():
    W, H = 64, 96
    c = (14.0, 48.0)
    stars = [(44, 10), (54, 26), (58, 48), (52, 70), (40, 86), (30, 6), (60, 60)]
    fr = []
    spans = ((278, 318), (278, 20), (278, 82), (282, 84), (300, 84), None, None)
    keys = ("WCB", "WWChB", "WWCChBBA", "WCChBA", "CBA", None, None)
    for k in range(7):
        f = blank(W, H)
        if spans[k]:
            a0, a1 = spans[k]
            crescent(f, (c[0] + (2 if k >= 3 else 0), c[1]), 44, 46, a0, a1, (5, 9, 13, 9, 5)[k], keys[k])
        if k == 5:
            for a in range(300, 445, 9):
                P(f, c[0] + 2 + 44 * math.cos(math.radians(a)), c[1] + 46 * math.sin(math.radians(a)), "B" if a % 2 else "A")
        for i, (x, y) in enumerate(stars):
            if (y < 30 and 0 <= k <= 3) or (30 <= y < 62 and 1 <= k <= 4) or (y >= 62 and 2 <= k <= 5):
                twinkle(f, x, y, 2 if (k + i) % 2 else 1, "W", "h")
            elif k == 6 and i % 2:
                P(f, x, y, "h")
        fr.append(f)
    return "fx_star_wave", W, H, [("play", fr, 50)]


# ------------------------------------------------------------------ 사슬 난무 · 표창 · 연막
def chain_whirl():
    W = H = 64
    c = (32.0, 36.0)
    fr = []
    for k in range(4):
        f = blank(W, H)
        for ri, (rx, ry, rot, ph) in enumerate(((27.0, 8.5, -8.0, 0.0), (22.0, 13.0, 14.0, 1.6))):
            r_ = math.radians(rot)
            n = int(2 * math.pi * rx)
            for half in (0, 1):                                       # the far half first (darker), then the near half
                for i in range(n):
                    a = i / n * 2 * math.pi
                    near = math.sin(a) > 0
                    if near != bool(half):
                        continue
                    u, v = rx * math.cos(a), ry * math.sin(a)
                    x, y = c[0] + u * math.cos(r_) - v * math.sin(r_), c[1] + u * math.sin(r_) + v * math.cos(r_)
                    link = (i + k * (2 if ri == 0 else -2)) % 8
                    if link == 7:
                        continue                                      # the gap between two links
                    key = ("f", "e", "f", "e", "d", "e", "f")[link] if near else ("d", "c", "d", "c", "b", "c", "d")[link]
                    P(f, x, y, key)
                    if near and link in (0, 2):
                        P(f, x, y + 1, "d")
            a = math.radians(k * 90 + ri * 140 + ph * 30)             # a glint running round
            u, v = rx * math.cos(a), ry * math.sin(a)
            twinkle(f, c[0] + u * math.cos(r_) - v * math.sin(r_), c[1] + u * math.sin(r_) + v * math.cos(r_), 1, "W", "n")
        fr.append(f)
    return "fx_chain_whirl", W, H, [("loop", fr, 70)]


def shuriken():
    rows = (["...W....", "...f....", "...e....", "Wfece...", "...ecefW", "....e...", "....f...", "....W..."],
            [".....W..", "W...f...", ".f.e....", "..ece...", "...ece..", "....e.f.", "...f...W", "..W....."],
            ["W......W", ".f....f.", "..e..e..", "...cc...", "...cc...", "..e..e..", ".f....f.", "W......W"],
            ["..W.....", "...f...W", "....e.f.", "...ece..", "..ece...", ".f.e....", "W...f...", ".....W.."])
    fr = [parse("\n".join(r)) for r in rows]
    return "fx_shuriken", 8, 8, [("loop", fr, 50)]


def smoke_cloud():
    W, H = 96, 64
    base = (48.0, 44.0)
    rnd = random.Random(9)
    blobs = [(rnd.uniform(-36, 36), rnd.uniform(-26, 10), rnd.uniform(6, 12), rnd.uniform(0, 6.28)) for _ in range(16)]
    blobs.sort(key=lambda b: b[1])                                    # the high ones behind

    def cloud(f, grow, wob=0, thin=0.0):
        """one soft mass, not separate balls: every blob's base first, then the shade, then the lit tops"""
        k = "3456" if thin < 0.5 else "2345"
        live = []
        for i, (dx, dy, r, ph) in enumerate(blobs):
            if thin > 0.6 and i % 2:
                continue
            x = base[0] + dx * grow + math.cos(ph + wob * 1.57) * 1.2
            y = base[1] + dy * grow + math.sin(ph + wob * 1.57) * 1.0 - thin * 6
            live.append((x, y, r * (0.35 + 0.65 * grow) * (1 - thin)))
        for x, y, rr in live:
            disc(f, (x, y), rr, k[1])
        mass = f == K[k[1]]
        for x, y, rr in live:                                         # shade low on the right, only inside the mass
            g = blank(W, H)
            disc(g, (x + rr * 0.35, y + rr * 0.45), rr * 0.6, k[0])
            f[(g >= 0) & mass] = K[k[0]]
        for i, (x, y, rr) in enumerate(live):                         # lit tops
            g = blank(W, H)
            disc(g, (x - rr * 0.25, y - rr * 0.4), rr * 0.62, k[2])
            f[(g >= 0) & (f >= 0)] = K[k[2]]
            if rr > 6 and i % 2 == 0:
                disc(f, (x - rr * 0.35, y - rr * 0.5), rr * 0.22, k[3])
    burst, loop, fade = [], [], []
    for k in range(5):
        f = blank(W, H)
        cloud(f, (0.15, 0.4, 0.65, 0.85, 1.0)[k])
        if k == 0:
            disc(f, (base[0], base[1] - 2), 4, "n"); disc(f, (base[0], base[1] - 2), 2.2, "W")
        if k == 1:
            for d_ in (200, 250, 290, 340):
                ray(f, base, d_, 8, 13, "nh")
        burst.append(f)
    for k in range(4):
        f = blank(W, H)
        cloud(f, 1.0, wob=k)
        loop.append(f)
    for k in range(4):
        f = blank(W, H)
        cloud(f, 1.0 + 0.05 * (k + 1), wob=k, thin=(0.25, 0.5, 0.72, 0.9)[k])
        if k >= 1:                                                    # holes open in it
            ys, xs = np.mgrid[0:H, 0:W]
            f[(f >= 0) & (((xs + ys) % (4 - min(k, 2))) == 0)] = T
        fade.append(f)
    return "fx_smoke_cloud", W, H, [("burst", burst, 60), ("loop", loop, 110), ("fade", fade, 80)]


ALL = (flash_line, flash_mark, crush_quake, mana_orb, mana_blast, star_gather, star_wave, chain_whirl, shuriken, smoke_cloud)


def main(build=True):
    from ch2_sheets import board
    out, rows, labels = [], [], []
    for fn in ALL:
        name, w, h, tags = fn()
        a = Asset(f"{OUT}/{name}.aseprite", w, h, ["fx"], preview_bg=BGW)
        for tn, fr, ms in tags:
            a.tag(tn, fr, ms)
            sc = 1 if w > 100 else (6 if w <= 8 else (3 if w <= 24 else 2))
            rows.append([to_rgba(f).resize((w * sc, h * sc), Image.NEAREST) for f in fr])
            labels.append([f"{name} {tn} {len(fr)}x{ms}ms ({w}x{h})"] + [""] * (len(fr) - 1))
        export(a, "cards_new", build=build, s=3 if max(w, h) > 64 else 4)
        out.append((name, w, h, [(tn, len(fr), ms) for tn, fr, ms in tags]))
        print(name, f"{w}x{h}", [(tn, len(fr), ms) for tn, fr, ms in tags])
    for part, sl in (("a", slice(0, 6)), ("b", slice(6, None))):
        board(rows[sl], os.path.join(px.PREVIEWS, "cards_new", f"fx_overview_{part}.png"), s=1, bg=BGW, labels=labels[sl])
    return out


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
