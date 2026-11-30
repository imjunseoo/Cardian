"""Chapter 3 card pictures (main 2026-11-28), same frame as Assets/Art/Cards/card_*.aseprite (64x48, layer `art`).
  card_chain_hook   사슬 걸기 (damage 3, the hit enemy's attack -3): from card_chain_thrust - the same dash, but the
                    chain now runs taut to the right and is wrapped twice round a goblin's wrist, the hook bitten in,
                    the cleaver yanked over towards her (two swing strokes behind it)
  card_deft_parry   흘려받기 (parry + clash key -1): from card_parry - the same guard, but no hard burst: the enemy's
                    blade slides off along hers and away down, one thin cyan stream of light following it, small sparks
Drawn over the existing cards in Python (no PixelLab). Review copies in ArtSource/ch3/, not in Assets.
The frame's type tag covers x 0-21, y 38-47 (cards.TAG_ZONE): nothing important there.
Run: python ArtSource/src/ch3/ch3_cards.py [--no-build]"""
from ch3_kit import *


def chain_line(img, p0, p1, keys=("f", "e", "d", "e"), under="c"):
    """a taut chain: links along a line (light, mid, dark, mid ...), a darker pixel under every other link"""
    x0, y0 = p0; x1, y1 = p1
    n = int(max(abs(x1 - x0), abs(y1 - y0)))
    for i in range(n + 1):
        t = i / max(n, 1)
        x, y = int(round(x0 + (x1 - x0) * t)), int(round(y0 + (y1 - y0) * t))
        put(img, x, y, keys[i % len(keys)])
        if i % 2 and under:
            put(img, x, y + 1, under)


def card_chain_hook():
    img = load_ase("Assets/Art/Cards/card_chain_thrust.aseprite")
    H, W = img.shape
    # clear the old flying chain and hook (everything right of the hand, and the slack under it)
    for y in range(H):
        for x in range(W):
            if x >= 42 or (x >= 40 and y >= 33 and img[y, x] in (K["d"], K["e"], K["f"], K["4"])):
                img[y, x] = K["0"]
    # the goblin's arm comes in from the right edge; its rusty cleaver is yanked down-left by the chain
    X, Y = grid(W, H)
    arm = capsule(W, H, (67, 30), (56, 24), 3.6, 3.0)
    paint(img, arm, ramp4("1", "o", "p", "q"), lit=1, dark=1)
    fist = ellipse(W, H, (55, 23), 3.2, 2.8)
    paint(img, fist, ramp4("1", "p", "q", "r"), lit=1, dark=1)
    # where the cleaver was (upright, a faint ghost) and where it is now (pulled over towards her)
    handle = capsule(W, H, (54, 21), (51, 17), 0.9, 0.9)
    img[handle] = K["v"]
    blade = poly(W, H, [(52, 17), (43, 7), (47, 3), (55, 14)])
    paint(img, blade, ramp4("1", "d", "e", "f"), lit=1, dark=1)
    for x, y in ((47, 4), (49, 6), (51, 8), (53, 11)):             # rusty, notched back edge
        put(img, x, y, "j" if (x + y) % 2 else "i")
    put(img, 48, 9, "i"); put(img, 50, 12, "i")
    # yank: curved motion strokes from the old place to the new
    for r, key, t0 in ((15.0, "c", -1.25), (17.5, "b", -1.15)):     # the swing it was pulled through
        for t in np.linspace(t0, -0.45, 12):
            x, y = int(round(52 + r * math.cos(t))), int(round(22 + r * math.sin(t)))
            if 0 <= x < W and 0 <= y < H and img[y, x] == K["0"]:
                put(img, x, y, key)
    # the chain: taut from her hand to the wrist, two turns round it, the hook bitten into the cuff
    chain_line(img, (41, 32), (53, 26))
    for cx, cy in ((57.0, 25.0), (59.5, 26.5)):
        for a in np.linspace(0, 2 * math.pi, 16, endpoint=False):
            x, y = int(round(cx + 2.6 * math.cos(a))), int(round(cy + 3.2 * math.sin(a)))
            if math.sin(a) > -0.2 or (h(x, y, 3) % 2):
                put(img, x, y, "f" if math.sin(a) < 0.3 else "d")
    hook = parse("""
    .We.
    W.ef
    ...e
    ..d.
    """)
    blit(img, hook, 59, 19)
    for x, y in ((63, 20), (62, 18), (60, 18)):                      # a bite of sparks where it caught
        put(img, x, y, "n")
    for x, y in ((45, 27), (47, 32), (50, 26)):                      # tension either side of the taut chain
        put(img, x, y, "c")
    return img


def card_deft_parry():
    img = load_ase("Assets/Art/Cards/card_parry.aseprite")
    H, W = img.shape
    # take away the hard cyan burst (and its teal flecks) on the right half: the night behind it shows again
    burst = np.isin(img, [K[k] for k in "BCopqr"]) & (grid(W, H)[0] > 30)
    burst = dilate(burst, 1, diag=False) & ~np.isin(img, [K[k] for k in "0124"])   # its anti-aliased edge too
    hole = burst.copy()
    while hole.any():                                               # fill from the night round it
        nxt = hole.copy()
        for y, x in zip(*np.where(hole)):
            vals = [img[yy, xx] for yy, xx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1))
                    if 0 <= yy < H and 0 <= xx < W and not hole[yy, xx]]
            if vals:
                img[y, x] = max(set(vals), key=vals.count)
                nxt[y, x] = False
        if (nxt == hole).all():
            break
        hole = nxt
    # the enemy's grey stone blade comes in from the right, meets her blade and slides off down along it
    X, Y = grid(W, H)
    eb = poly(W, H, [(64, 3), (58, 2), (37, 22), (40, 25)])
    paint(img, eb, ramp4("1", "4", "5", "6"), lit=1, dark=1)
    tip = poly(W, H, [(37, 22), (40, 25), (34, 29)])
    paint(img, tip, ramp4("1", "4", "5", "6"), lit=0, dark=1)
    # the stream: one thin curve of light leaving the contact, sweeping down and away (where the blow went)
    pts = []
    for t in np.linspace(0, 1, 40):
        a = math.radians(205 + 120 * t)
        pts.append((44 + 16 * math.cos(a) * (1 - 0.15 * t), 34 + 13 * math.sin(a) * (1 + 0.1 * t)))
    for i, (x, y) in enumerate(pts):
        if 0.15 < i / 40:
            put(img, int(round(x)), int(round(y)), "B")
    for i, (x, y) in enumerate(pts[6:26]):
        put(img, int(round(x)), int(round(y)) - 1, "C" if i % 3 else "W")
    # small sparks along her blade where it slid, light, not a burst
    for x, y, k in ((33, 21, "W"), (35, 23, "C"), (31, 18, "C"), (38, 27, "B"), (36, 19, "B"), (40, 22, "C")):
        put(img, x, y, k)
    return img


CARDS = {"card_chain_hook": card_chain_hook, "card_deft_parry": card_deft_parry}


def build(build=True):
    out = {n: fn() for n, fn in CARDS.items()}
    if build:
        for n, im in out.items():
            a = Asset(f"{OUT3}/{n}.aseprite", 64, 48, ["art"])
            a.add({"art": im})
            export(a, "ch3", previews=False)
    return out


if __name__ == "__main__":
    build("--no-build" not in sys.argv)
    print("ok - review sheets: python ArtSource/src/ch3/ch3_preview.py")
