"""Chapter 2 dialogue portraits (request B) — first pass, no PixelLab.
  Assets/Art/Portraits/portrait_mirel.aseprite / portrait_guruk.aseprite
  112x112, transparent, bust, face looks RIGHT, layer `portrait`, tag neutral = 2 frames (3000 / 120 ms blink).
- Mirel: made on Moa's portrait (the same way the dot session made Helda / Mina): the drawing of the face and the
  round glasses stay; hair -> red-brown, the bun becomes a long plait over her shoulder with a cyan ribbon, eyes ->
  green, vest -> plum work apron with leather rack straps, the guild brooch is gone, an ink smudge on the cheek, and
  the wooden engraving rack shows behind her shoulders. She will look related to Moa (a face of her own = PixelLab).
- Guruk: drawn from scratch with rig.py shapes (a goblin pedlar: big ears, eyes WITH light, a cap with a gear pin,
  the pack with mushrooms and a gear behind his shoulder).
Run: python ArtSource/src/ch2/ch2_portraits.py [--no-build]"""
from rig import *
from outline_fix import unify_outline
from ch2_sheets import load
from pl_import import to_index

W = H = 112


# ------------------------------------------------------------------ Mirel (on Moa)
EYES = ((48, 52, 64, 63), (68, 52, 82, 63))          # x0, y0, x1, y1 boxes round the two eyes


def mirel_frame(src):
    f = src.copy()
    out = f.copy()
    ys, xs = np.mgrid[0:H, 0:W]
    in_eye = np.zeros_like(f, bool)
    for x0, y0, x1, y1 in EYES:
        in_eye |= (xs >= x0) & (xs < x1) & (ys >= y0) & (ys < y1)
    brooch = (xs >= 50) & (xs < 86) & (ys >= 88) & (ys < 110)
    hair_zone = ~in_eye & ~brooch & (ys < 104)
    for a, b in (("i", "j"), ("j", "m"), ("2", "i"), ("v", "i")):                 # brown -> red-brown
        out[(f == K[a]) & hair_zone & (ys < 86)] = K[b]
    for a, b in (("i", "p"), ("j", "q")):                                         # eyes: brown -> green
        out[(f == K[a]) & in_eye] = K[b]
    for a, b in (("o", "3"), ("p", "4")):                                         # teal vest -> plum apron
        out[(f == K[a]) & (ys >= 84)] = K[b]
    for k in "ghnij2":                                                            # brooch off
        out[(f == K[k]) & brooch] = K["4"]
    # rack straps over both shoulders (only on the clothes)
    cloth = np.isin(out, [K[k] for k in "efdW234"]) & (ys >= 82)
    for p0, p1 in (((43, 84), (26, 112)), ((82, 88), (94, 112))):
        m = capsule(W, H, p0, p1, 3.2) & cloth
        paint(out, m, "1ijg", lit=1, dark=1)
    put(out, 36, 96, "h"); put(out, 37, 96, "h"); put(out, 88, 100, "h"); put(out, 89, 100, "h")       # buckles
    # the plait: from where the bun was, forward over the shoulder
    pts = [(30, 58), (25, 68), (24, 80), (27, 92), (31, 103)]
    for i, (cx, cy) in enumerate(pts):
        m = ellipse(W, H, (cx, cy), 7.0 - 0.5 * i, 7.2, rot=20 if i % 2 else -20)
        paint(out, m, "1ijm", lit=2, dark=2)
        for k in range(-3, 4):                                                     # the crossing strand
            put(out, int(cx + k), int(cy + (k if i % 2 else -k) * 0.6), "i")
    paint(out, ellipse(W, H, (32, 108), 4.2, 3.0), "1ABC", lit=1, dark=1)         # ribbon
    paint(out, poly(W, H, [(30, 109), (26, 112), (34, 112)]), "1ijm", lit=0, dark=0)
    # ink smudge on the cheek + a freckle
    for x, y, k in ((70, 68, "4"), (71, 68, "3"), (71, 69, "4"), (72, 67, "4"), (52, 66, "t"), (55, 67, "t")):
        if get(out, x, y) in "st":
            put(out, x, y, k)
    # the engraving rack behind her (drawn only where nothing is yet)
    lay = blank(W, H)
    for x0 in (7, 97):
        paint(lay, poly(W, H, [(x0, 30), (x0 + 7, 30), (x0 + 7, 112), (x0, 112)]), "1igh", lit=1, dark=2)
    paint(lay, poly(W, H, [(7, 30), (104, 30), (104, 37), (7, 37)]), "1igh", lit=1, dark=2)
    paint(lay, poly(W, H, [(7, 62), (104, 62), (104, 67), (7, 67)]), "1igh", lit=1, dark=1)
    paint(lay, poly(W, H, [(93, 40), (101, 40), (101, 52), (93, 52)]), "1356", lit=1, dark=1)   # a plate hung on it
    for x, y in ((95, 43), (97, 44), (99, 43), (96, 47), (98, 47), (97, 49)):
        put(lay, x, y, "B")
    under(out, lay, 0, 0)
    return out


def mirel():
    _, _, tags, fr = load("Portraits/portrait_moa.aseprite")
    return [mirel_frame(to_index(f)) for f in tags["neutral"][:2]]


# ------------------------------------------------------------------ Guruk (from scratch)
SK = "opqr"; SKF = "0opq"


def guruk_frame(blink=False):
    img = blank(W, H)
    # pack behind the left shoulder
    paint(img, ellipse(W, H, (22, 90), 22, 26), "1345", lit=3, dark=4, speck=("3", 0.06), anchor=(22, 90), seed=2)
    paint(img, capsule(W, H, (6, 62), (40, 60), 6.5), "1ijg", lit=2, dark=2)                    # bedroll
    for k in range(4):
        x = 10 + k * 9
        for y in range(56, 67):
            if get(img, x, y) in "jg":
                put(img, x, y, "i")
    for cx, cy, r, col in ((12, 50, 6, "v98" + "7"), (25, 46, 7, "1klm"), (36, 51, 5, "v98" + "7")):   # dried mushrooms
        paint(img, capsule(W, H, (cx, cy + 2), (cx, cy + 9), 1.8), "3567", lit=1, dark=0)
        cap_ = ellipse(W, H, (cx, cy), r, r * 0.62)
        cap_[int(cy + 2):] = False
        paint(img, cap_, col, lit=1, dark=1)
        put(img, cx - 2, cy - 2, "W"); put(img, cx + 2, cy - 1, "W")
    g = gear(W, H, (14, 84), 6.0, 9.0, 8, phase=0.2)
    paint(img, g, "1igh", lit=1, dark=2)
    paint(img, ellipse(W, H, (14, 84), 2.6, 2.6), "1123", lit=0, dark=0)
    # body: cream shirt, brown vest, strap
    paint(img, poly(W, H, [(30, 112), (34, 90), (46, 82), (74, 82), (90, 88), (98, 112)]), "1def", lit=2, dark=3)
    paint(img, poly(W, H, [(28, 112), (33, 89), (46, 82), (52, 84), (48, 112)]), "1ijg", lit=2, dark=2)
    paint(img, poly(W, H, [(100, 112), (91, 88), (76, 82), (70, 85), (78, 112)]), "1ijg", lit=1, dark=3)
    paint(img, capsule(W, H, (40, 84), (72, 112), 3.0), "1v" + "ug", lit=1, dark=1)             # pack strap
    put(img, 55, 97, "h"); put(img, 56, 97, "h"); put(img, 55, 98, "g")
    for y in (92, 100, 108):                                                                    # shirt buttons
        put(img, 63, y, "d"); put(img, 64, y, "d")
    paint(img, poly(W, H, [(50, 84), (60, 92), (70, 85), (66, 80), (54, 80)]), "0opq", lit=0, dark=2)   # neck
    # far ear, head, near ear
    paint(img, poly(W, H, [(80, 40), (109, 27), (100, 43), (104, 46), (84, 56)]), SKF, lit=2, dark=2)
    paint(img, poly(W, H, [(86, 44), (102, 34), (96, 45), (88, 51)]), "oopp", lit=0, dark=0, edge=False)
    skull = ellipse(W, H, (58, 47), 27, 22) | ellipse(W, H, (62, 62), 17, 15) | ellipse(W, H, (60, 54), 24, 17)
    paint(img, skull, SK, lit=3, dark=4)
    ear = poly(W, H, [(37, 38), (5, 22), (13, 38), (10, 42), (34, 58)])
    paint(img, ear, SK, lit=2, dark=2)
    paint(img, poly(W, H, [(32, 42), (13, 31), (19, 41), (31, 52)]), "oopp", lit=0, dark=0, edge=False)
    put(img, 9, 27, "h"); put(img, 10, 28, "h"); put(img, 9, 28, "g")                           # ear ring
    # cap with a gear pin
    capm = (ellipse(W, H, (56, 30), 29, 15) & ~ellipse(W, H, (60, 50), 30, 17))
    paint(img, capm, "1ijg", lit=3, dark=2, speck=("i", 0.05), anchor=(56, 30), seed=4)
    paint(img, capsule(W, H, (34, 37), (86, 35), 2.4), "1v" + "ug", lit=1, dark=1)              # cap band
    paint(img, gear(W, H, (44, 26), 3.4, 5.6, 8, phase=0.1), "1ghn", lit=1, dark=1)
    put(img, 44, 26, "1"); put(img, 43, 26, "1")
    for y in range(38, 42):                                                                     # shadow under the cap
        for x in range(34, 86):
            if get(img, x, y) in "qr":
                put(img, x, y, "p")
    # brows
    for (x0, y0, x1, y1) in ((45, 44, 59, 42), (70, 42, 82, 44)):
        paint(img, capsule(W, H, (x0, y0), (x1, y1), 1.4), "oopp", lit=0, dark=0, edge=False)
    # eyes (with light)
    for cx, cy, rx in ((52, 52, 6.4), (76, 52, 5.2)):
        if blink:
            paint(img, ellipse(W, H, (cx, cy), rx, 6.0), "ppqq", lit=0, dark=0, edge=False)
            for k in range(int(-rx), int(rx) + 1):
                put(img, cx + k, int(cy + 2 + (abs(k) / rx) ** 2 * -2.5), "0")
            continue
        paint(img, ellipse(W, H, (cx, cy), rx, 6.0), "0eWW", lit=0, dark=0)
        paint(img, ellipse(W, H, (cx + 1.2, cy + 0.6), rx - 1.8, 4.6), "aABB", lit=0, dark=1)
        paint(img, ellipse(W, H, (cx + 1.2, cy + 0.8), 1.9, 2.3), "0000", lit=0, dark=0)
        for dx, dy in ((-2, -2), (-1, -2), (-2, -1), (-1, -1)):
            put(img, cx + dx, cy + dy, "W")
        put(img, cx + 3, cy + 3, "C"); put(img, cx + 2, cy + 3, "C")
        for k in range(int(-rx), int(rx) + 1):                                                  # heavy upper lid
            y = int(cy - 6.0 * math.sqrt(max(0.0, 1 - (k / rx) ** 2)) + 0.5)
            put(img, cx + k, y, "0"); put(img, cx + k, y + 1, "0") if abs(k) < rx - 1 else None
    # nose, grin, tooth, cheek
    paint(img, ellipse(W, H, (67, 62), 4.0, 3.0), "pqrw"[0:1] + "qrw", lit=1, dark=1, edge=False)
    put(img, 65, 64, "o"); put(img, 66, 64, "o"); put(img, 70, 64, "o")
    mouth = ellipse(W, H, (65, 66), 14, 8) & ~ellipse(W, H, (65, 61.5), 17, 7.5)
    paint(img, mouth, "0v" + "kk", lit=0, dark=0)
    paint(img, poly(W, H, [(54, 69), (57, 70), (55.5, 73.5)]), "3" + "7WW", lit=0, dark=0, edge=False)   # tusk
    paint(img, poly(W, H, [(73, 70), (76, 69), (75, 73)]), "3" + "7WW", lit=0, dark=0, edge=False)
    for x, y in ((40, 60), (42, 62), (39, 63), (82, 60), (80, 62)):                                 # freckles
        put(img, x, y, "p")
    for k in range(5):
        put(img, 44 + k, 66 - (1 if k in (0, 4) else 0), "r")                                       # cheek shine
    return fill_slits(unify_outline(img))


def main(build=True):
    out = {}
    for nm, frames in (("mirel", mirel()), ("guruk", [guruk_frame(False), guruk_frame(True)])):
        a = Asset(f"Assets/Art/Portraits/portrait_{nm}.aseprite", W, H, ["portrait"], preview_bg=(74, 58, 94))
        a.tag("neutral", frames, [3000, 120])
        export(a, "ch2", build=build, s=2)
        out[nm] = frames
    return out


if __name__ == "__main__":
    out = main("--no-build" not in sys.argv)
    print(sheet([("p", out["mirel"] + out["guruk"])], os.path.join(PREV, "_dbg_portrait.png"), s=3, bg=(74, 58, 94), label=False))
