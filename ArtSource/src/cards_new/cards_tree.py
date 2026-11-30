"""New card pictures for the three card trees (main 2026-11-30, Docs/CARD_TREES.md) — hand-drawn in Python, no
PixelLab (user: "pixellab을 앞으로 아마 못 쓸 것 같은데, 비슷한 스타일로 한번 그려 보라고 해").
Same frame as Assets/Art/Cards/card_*.aseprite: 64x48, layer `art`, Cardian palette, an opaque night backdrop.
How: Riet herself is taken from her finished battle frames (heroine.aseprite — so the figure is hers, shaded and
outlined like the sprite) and enlarged 1.4x the way the big goblin was (Scale2x + resample); the backdrop and the
skill's light / chains are drawn here. The frame's type tag covers x 0-21, y 38-47: nothing important there.
DRAFTS FIRST (one per tree): card_flash_cut 일섬, card_mana_burst 마력 폭발, card_chain_frenzy 사슬 난무.
Review copies only -> ArtSource/cards_new/*.aseprite + ArtSource/previews/cards_new/ (nothing in Assets).
Run: python ArtSource/src/cards_new/cards_tree.py [--no-build]"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
for d in ("../ch2", "../ch3", "../enemies", "../../tools"):
    sys.path.insert(0, os.path.join(HERE, d))
from ch2_kit import *
from rig import capsule, ellipse, poly, paint, shift
from ch2_sheets import load, board
from pl_import import to_index
import goblin_variants as gv

W, H = 64, 48
OUT = "ArtSource/cards_new"
_T = {}


def riet(tag, i, k=1.4):
    """battle frame `tag` i (1-based), enlarged k times about her feet -> (image 64x48-ish crop, feet x, feet y)"""
    if not _T:
        _T.update(load("Characters/heroine.aseprite")[2])
    f = to_index(_T[tag][i - 1])
    if k != 1.0:
        big = blank(128, 96)
        blit(big, f, 32, 48)                                  # feet at (64, 95)
        g = gv.resample(big, k, k, 64, 96)
        g = gv.fill_slits(gv.close_outline(g))
        f, fx, fy = g, 64, 95
    else:
        fx, fy = 32, 47
    ys, xs = np.where(f >= 0)
    return f[ys.min():ys.max() + 1, xs.min():xs.max() + 1], fx - xs.min(), fy - ys.min()


def place(img, fig, at, behind=False):
    f, fx, fy = fig
    (under if behind else blit)(img, f, int(at[0] - fx), int(at[1] - fy))


def night(vx=32, vy=24, rx=30, ry=20, inner=None):
    """the cards' backdrop: ink, with a soft lighter pool behind the action"""
    img = blank(W, H)
    img[:] = K["0"]
    img[ellipse(W, H, (vx, vy), rx, ry)] = K["1"]
    if inner:
        img[ellipse(W, H, (vx, vy), inner[0], inner[1])] = K["2"]
    return img


def P(img, x, y, key):
    put(img, int(round(x)), int(round(y)), key)


def disc(img, c, r, key, only=None):
    m = ellipse(W, H, c, r, r)
    if only is not None:
        m &= np.isin(img, [K[k] for k in only])
    img[m] = K[key]


def ray(img, c, deg, r0, r1, keys):
    n = max(1, int(round(r1 - r0)))
    a = math.radians(deg)
    for i in range(n + 1):
        r = r0 + (r1 - r0) * i / n
        P(img, c[0] + r * math.cos(a), c[1] + r * math.sin(a), keys[min(len(keys) - 1, i * len(keys) // (n + 1))])


def silhouette(fig, key):
    f, fx, fy = fig
    g = f.copy()
    g[f >= 0] = K[key]
    return g, fx, fy


# ------------------------------------------------------------------ 일섬 (warrior, top cut)
def card_flash_cut():
    """she has already passed: one hair-thin line of light lies across the dark where she cut, an afterimage of her
    still stands at the far end of it"""
    img = night(30, 24, 31, 17)
    y_at = lambda x: 27.5 - (x - 0) * 0.085                   # the line climbs a little to the right
    for x in range(W):                                        # the dark above the line has slipped: a paler band
        y = y_at(x)
        for d in range(1, 6):
            if img[int(y) - d, x] == K["1"] and (d < 3 or (x + d) % 2 == 0):
                img[int(y) - d, x] = K["2"] if d < 3 else K["a"]
    ghost = silhouette(riet("slash", 2), "a")                 # where she stood (winding up)
    before = img.copy()
    place(img, ghost, (9, 44))
    gm = (img == K["a"]) & (before != K["a"])
    yy, xx = np.mgrid[0:H, 0:W]
    img[gm & ((xx + yy) % 2 == 0)] = before[gm & ((xx + yy) % 2 == 0)]   # see-through: every other pixel
    img[gm & ~shift(gm, 1, 0)] = K["b"]                       # a thin rim of light on its leading edge
    for x in range(W):                                        # the flash
        y = y_at(x)
        t = abs(x - 30) / 34.0
        P(img, x, y, "W")
        if t < 0.75:
            P(img, x, y - 1, "C" if t < 0.45 or x % 2 else "B")
            P(img, x, y + 1, "C" if t < 0.3 or x % 2 == 0 else "B")
        if t < 0.35:
            P(img, x, y - 2, "B" if x % 2 else "A")
            P(img, x, y + 2, "A") if x % 3 == 0 else None
    for x, d, k in ((6, -4, "C"), (15, 5, "B"), (22, -6, "W"), (27, 4, "C"), (34, -5, "B"), (39, 6, "A"), (12, -8, "A"),
                    (30, -9, "C"), (44, -4, "W")):
        P(img, x, y_at(x) + d, k)                             # light flying off the line
    for x0, y0, k in ((20, 34, "b"), (26, 37, "a"), (33, 35, "b")):          # what was cut, falling in two
        P(img, x0, y0, k); P(img, x0 + 1, y0, k); P(img, x0 + 1, y0 + 1, k); P(img, x0 + 3, y0 + 2, k)
    for x in range(18, 62):                                   # the ground under her, a streak of dust behind
        if (x * 7) % 5 < 3:
            P(img, x, 44, "2")
    for x, y in ((28, 42), (25, 41), (22, 43), (30, 40)):
        P(img, x, y, "3")
    place(img, riet("slash", 5), (41, 44))                    # the finished cut: low, the blade down and forward
    return img


# ------------------------------------------------------------------ 마력 폭발 (arcane)
def card_mana_burst():
    """the mana she gathered at the point of the blade goes off: a round burst, rays, shards"""
    c = (46.0, 21.0)
    img = night(c[0], c[1], 26, 21)
    disc(img, c, 17.5, "a")
    for y in range(H):                                        # ragged rim of the glow
        for x in range(W):
            d = math.hypot(x + 0.5 - c[0], y + 0.5 - c[1])
            if 14.5 < d < 17.5 and (x + y) % 2 and img[y, x] == K["a"]:
                img[y, x] = K["1"]
    disc(img, c, 13.0, "b")
    for deg in range(0, 360, 30):                             # rays: long and short in turn
        long_ = (deg // 30) % 2 == 0
        ray(img, c, deg + 8, 7, 19 if long_ else 13, "CBBA" if long_ else "BA")
        if long_:
            ray(img, (c[0], c[1] + 1), deg + 8, 7, 14, "C")
    disc(img, c, 9.0, "A")
    disc(img, c, 7.0, "B")
    disc(img, c, 4.8, "C")
    disc(img, c, 2.6, "W")
    for deg in (38, 128, 218, 308):                           # the four-point glint of the core
        ray(img, c, deg, 2, 8, "WWC")
    rnd = __import__("random").Random(3)
    for _ in range(26):                                       # shards of mana thrown outwards
        a = rnd.uniform(0, 2 * math.pi); r = rnd.uniform(15, 27)
        x, y = c[0] + r * math.cos(a), c[1] + r * math.sin(a) * 0.85
        k = rnd.choice("CBBAA")
        if 0 <= x < W and 0 <= y < H and not (x < 22 and y > 37):
            P(img, x, y, k)
            if k == "C":
                P(img, x + math.cos(a), y + math.sin(a), "B")
    for x, y, r_, a0 in ((c[0], c[1], 21.5, 150), (c[0], c[1], 21.5, 330)):      # two pieces of a shock ring
        for t in range(0, 46, 3):
            a = math.radians(a0 + t)
            P(img, x + r_ * math.cos(a), y + r_ * math.sin(a) * 0.9, "A")
    place(img, riet("arcane_slash", 4), (17, 44))             # arm and blade straight out into the burst
    for x in range(27, 41):                                   # the blade inside the light: a white edge
        if img[26, x] in (K["e"], K["f"], K["d"]):
            img[26, x] = K["W"]
    return img


# ------------------------------------------------------------------ 사슬 난무 (chain / tools)
def chain(img, pts, keys=("f", "e", "d", "e"), shadow="c", tip=True):
    """a chain along a quadratic / cubic bezier given as control points"""
    n = 90
    last = None
    out = []
    for i in range(n + 1):
        t = i / n
        q = list(pts)
        while len(q) > 1:
            q = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(q, q[1:])]
        p = (int(round(q[0][0])), int(round(q[0][1])))
        if p != last:
            out.append(p); last = p
    for i, (x, y) in enumerate(out):
        gap = i % 4 == 3                                      # the dark gap between two links
        put(img, x, y, "c" if gap and shadow else keys[i % len(keys)])
        if shadow and get(img, x, y + 1) in "012ab":
            put(img, x, y + 1, "b" if gap else shadow)
    if tip and len(out) > 3:                                  # the hooked blade on the end
        (x, y), (px_, py_) = out[-1], out[-4]
        dx, dy = (1 if x >= px_ else -1), (1 if y >= py_ else -1)
        for k, (ax, ay) in zip("WWfe", ((0, 0), (dx, dy), (2 * dx, dy), (dx, 2 * dy))):
            put(img, x + ax, y + ay, k)
    return out


def card_chain_frenzy():
    """the chain is everywhere at once: four lashes of it round her, sparks where they bite"""
    img = night(34, 23, 30, 21)
    hand = (29, 24)
    for pts, key in ((((hand), (44, 2), (64, 12), (56, 30)), "b"), ((hand, (40, 46), (62, 44), (60, 22)), "a")):
        for i in range(60):                                   # the sweep each lash went through, faint
            t = i / 59.0
            q = list(pts)
            while len(q) > 1:
                q = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(q, q[1:])]
            for d in (2, 3):
                if img[int(max(0, min(H - 1, q[0][1] + d))), int(max(0, min(W - 1, q[0][0])))] == K["1"] and i % 2:
                    P(img, q[0][0], q[0][1] + d, key)
    chain(img, (hand, (30, 2), (8, 0), (3, 16)), keys=("e", "d", "c", "d"), shadow=None)      # the lash behind her
    place(img, riet("chain_thrust", 2), (20, 44))
    chain(img, (hand, (42, 0), (66, 8), (56, 27)))            # over the top and down
    chain(img, (hand, (44, 20), (50, 34), (62, 14)))          # straight out, flicking up
    chain(img, (hand, (36, 48), (60, 48), (60, 33)))          # low, round and up
    for x, y in ((56, 27), (62, 14), (60, 33)):               # where they bite
        for d in range(-3, 4):
            P(img, x + d, y, "W" if abs(d) < 2 else "n"); P(img, x, y + d, "W" if abs(d) < 2 else "n")
        for dx, dy, k in ((3, -3, "n"), (-3, -3, "h"), (3, 3, "h"), (-3, 3, "n"), (5, -1, "h"), (-1, 5, "h")):
            P(img, x + dx, y + dy, k)
    for x, y, k in ((48, 10, "c"), (51, 39, "c"), (41, 31, "d"), (37, 8, "c"), (46, 44, "c"), (53, 21, "d")):
        P(img, x, y, k)                                       # loose links / grit in the air
    return img


CARDS = {"card_flash_cut": card_flash_cut, "card_mana_burst": card_mana_burst, "card_chain_frenzy": card_chain_frenzy}
NAMES = {"card_flash_cut": "flash_cut (NEW)", "card_mana_burst": "mana_burst (NEW)", "card_chain_frenzy": "chain_frenzy (NEW)"}


def main(build=True):
    out = {n: fn() for n, fn in CARDS.items()}
    for n, im in out.items():
        assert im.shape == (H, W) and (im >= 0).all(), n
        if build:
            a = Asset(f"{OUT}/{n}.aseprite", W, H, ["art"])
            a.add({"art": im})
            export(a, "cards_new", previews=False)
    old = [load(f"Cards/card_{n}.aseprite")[3][0] for n in ("slash", "arcane_slash", "chain_thrust")]
    p = os.path.join(px.PREVIEWS, "cards_new", "drafts_3_vs_old.png")
    board([[to_rgba(out[n]) for n in CARDS], old], p, s=5, bg=(40, 36, 52),
          labels=[[NAMES[n] for n in CARDS], ["slash (old, PixelLab)", "arcane_slash (old)", "chain_thrust (old)"]])
    return p


if __name__ == "__main__":
    print(main("--no-build" not in sys.argv))
