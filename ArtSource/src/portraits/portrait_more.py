"""More dialog portraits WITHOUT PixelLab (main 2026-11-25: the month's credits are nearly gone): made by
editing the two PixelLab NPC portraits (portrait_npc.py bases, 112x112, bust, face turned right):
  portrait_helda  <- Moa:   white hair, glasses off, a sword scar over the near eye, age lines, navy coat
  portrait_mina   <- Moa:   ginger hair, glasses off, a smile and rosy cheeks, red bodice
  portrait_torben <- Dowin: (his father) a blond beard round the laughing mouth, crow's feet, a flour apron
  portrait_boro   <- Dowin: grey hair under a red cap, a big grey beard over the mouth, worry lines
Looks: Docs/STORY/00_bible.md 4.3 (+ 04_ch1_script: Helda one-armed, white hair, a scar on the face).
Tag neutral = 2 frames (open 3000 / blink 120) like the other portraits.
They share the base faces, so they read as relatives of Moa / Dowin — PixelLab versions can replace them later.
Run: python ArtSource/src/portraits/portrait_more.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
import numpy as np
from PIL import Image
from px import *
import portrait_npc as pn


def keys_in(img, keys):
    return np.isin(img, [K[k] for k in keys])


def inpaint(img, holes, iters=30):
    """fill the hole pixels with the most common opaque, non-hole 8-neighbour (repeated inward)"""
    out = img.copy()
    todo = holes.copy()
    h, w = img.shape
    for _ in range(iters):
        if not todo.any():
            break
        new = out.copy()
        done = []
        for y, x in zip(*np.where(todo)):
            vals = [out[yy, xx] for yy in range(y - 1, y + 2) for xx in range(x - 1, x + 2)
                    if 0 <= yy < h and 0 <= xx < w and not todo[yy, xx] and out[yy, xx] >= 0
                    and (yy, xx) != (y, x)]
            if len(vals) >= 2:
                new[y, x] = max(set(vals), key=vals.count)
                done.append((y, x))
        out = new
        for y, x in done:
            todo[y, x] = False
    return out


def remove_glasses(img):
    """Moa's brass glasses (g / h / n) over the eyes, the bridge and the temple arm"""
    m = np.zeros(img.shape, bool)
    m[49:62, 44:85] = True
    m[62:67, 44:80] = True
    holes = m & keys_in(img, "ghn")
    return inpaint(img, holes)


def hair_mask_moa(img):
    """everything of the head that is not the face: above row 49, left of the face, right of the face"""
    h, w = img.shape
    m = np.zeros((h, w), bool)
    m[:50, :] = True
    m[50:82, :46] = True
    m[44:82, 79:] = True
    face = np.zeros((h, w), bool)                     # forehead skin between the bangs stays face
    face[44:50, 63:79] = True
    return m & ~face & keys_in(img, "ij2v1tu") & (np.arange(h)[:, None] < 84)


def recolor_mask(img, mask, mapping):
    out = img.copy()
    for a, b in mapping.items():
        out[mask & (img == K[a])] = K[b]
    return out


def put_skin(img, pts, key, skin="st"):
    """draw only over skin pixels (scars / lines never cover eyes or hair)"""
    out = img.copy()
    for x, y in pts:
        if out[y, x] >= 0 and KEYS[out[y, x]] in skin:
            out[y, x] = K[key]
    return out


def line_pts(x0, y0, x1, y1):
    tmp = blank(112, 112)
    line(tmp, x0, y0, x1, y1, "0")
    ys, xs = np.where(tmp >= 0)
    return list(zip(xs, ys))


# ------------------------------------------------------------------ Moa -> Helda / Mina
def helda():
    img = pn.base("moa_p0")
    for x, y, k in pn.PATCH["moa"]:
        put(img, x, y, k)
    img = remove_glasses(img)
    hm = hair_mask_moa(img)
    img = recolor_mask(img, hm, {"i": "e", "j": "f", "v": "d", "2": "d", "1": "c", "u": "d", "t": "e"})
    img = recolor(img, {"i": "d", "j": "e"})                  # brows / lashes left in the face: pale
    # Moa's warm hair glints (g / n) left in the white hair on the right side
    warm = np.zeros(img.shape, bool)
    warm[15:52, 66:96] = True
    img = recolor_mask(img, warm, {"g": "d", "n": "e", "h": "e"})
    # SHORT hair (story session 2026-11-25: "짧은 백발"): Moa's bun at the back and the long lock in front of
    # the ear are cut — the hair ends at the nape (a line from row 60 to 66) and under the ear (row 65)
    for x in range(18, 47):
        r = int(60 + (x - 18) * 6 / 28)
        for y in range(r, 79):
            if img[y, x] >= 0 and KEYS[img[y, x]] not in "stu":
                img[y, x] = T
        if img[r - 1, x] >= 0:
            img[r - 1, x] = K["0"]
    for y in range(66, 87):
        x = 62
        while x < 100 and img[y, x] >= 0 and KEYS[img[y, x]] in "stu8W":
            x += 1
        if x < 100 and img[y, x] >= 0:
            img[y, x] = K["0"]
            img[y, x + 1:100] = T
    for x in range(74, 84):
        if img[65, x] >= 0 and KEYS[img[65, x]] not in "stu":
            img[65, x] = K["0"]
    # the sword scar: from the forehead past the near eye's inner corner to the cheekbone (only over skin)
    img = put_skin(img, line_pts(70, 40, 56, 64), "u")
    img = put_skin(img, line_pts(71, 40, 57, 64), "t")
    # age: crow's feet, under-eye lines, the fold beside the mouth, a line on the forehead
    lines = [(46, 55), (45, 57), (46, 59), (75, 63), (76, 63), (55, 62), (56, 62), (57, 62), (72, 62), (73, 62),
             (60, 66), (60, 67), (59, 68), (59, 69), (70, 66), (70, 67), (71, 68), (66, 48), (67, 48), (68, 48),
             (69, 48), (70, 48)]
    img = put_skin(img, lines, "u")
    img = recolor(img, {"o": "a", "p": "b"})                  # the master's navy coat
    # her left sleeve is folded up and pinned (one-armed): a brass pin on the far shoulder of the coat
    # (the far upper arm shows as the white shirt sleeve at x 81-87): a fold across it and a brass pin
    for x in range(80, 88):
        if img[102, x] >= 0 and KEYS[img[102, x]] in "efW":
            img[102, x] = K["d"]
    for x, y, k in ((82, 99, "h"), (83, 99, "n"), (82, 100, "g"), (83, 100, "h"), (84, 100, "g"), (83, 101, "g")):
        if img[y, x] >= 0:
            img[y, x] = K[k]
    from heroine import clean_blobs
    return clean_blobs(img, gap=1)


def mina():
    img = pn.base("moa_p0")
    for x, y, k in pn.PATCH["moa"]:
        put(img, x, y, k)
    img = remove_glasses(img)
    hm = hair_mask_moa(img)
    img = recolor_mask(img, hm, {"i": "j", "j": "h", "v": "i", "2": "i", "u": "i", "t": "j"})
    img = recolor(img, {"j": "j"})
    # smile: the mouth corners lifted, rosy cheeks
    img = put_skin(img, [(60, 72), (69, 72), (60, 71)], "u")
    img = put_skin(img, [(52, 65), (53, 65), (54, 65), (53, 66), (74, 65), (75, 65), (76, 65)], "8")
    img = recolor(img, {"o": "k", "p": "l"})                  # red bodice
    return img


# ------------------------------------------------------------------ Dowin -> Torben / Boro
def beard(img, region, base, light, dark, mouth=None, below=None, cover_all=False):
    """region: polygon (list of (x, y)) of the beard; drawn over skin (n t s u v) inside it; `below`
    = rows of the beard hanging under the chin (polygon too, drawn over anything opaque); mouth: a box
    left open (x0, y0, x1, y1)."""
    from PIL import ImageDraw
    msk = Image.new("L", (112, 112), 0)
    ImageDraw.Draw(msk).polygon(region, fill=1)
    m = np.array(msk, bool) & (keys_in(img, "ntsuvi") if not cover_all else (img >= 0) & ~keys_in(img, "0"))
    if below:
        mb = Image.new("L", (112, 112), 0)
        ImageDraw.Draw(mb).polygon(below, fill=1)
        m |= np.array(mb, bool) & (img >= 0)
    if mouth:
        x0, y0, x1, y1 = mouth
        m[y0:y1 + 1, x0:x1 + 1] &= ~keys_in(img[y0:y1 + 1, x0:x1 + 1], "W97mlkju0")
    out = img.copy()
    from village_hash import hh
    for y, x in zip(*np.where(m)):
        r = hh(x, y // 2, 17) % 10                             # 2 px long strands, scattered
        k = dark if r < 2 else light if r < 4 else base
        out[y, x] = K[k]
    # outline the beard where it meets the outside / the skin below it
    h, w = img.shape
    for y, x in zip(*np.where(m)):
        for dy, dx in ((1, 0), (0, -1), (0, 1)):
            yy, xx = y + dy, x + dx
            if 0 <= yy < h and 0 <= xx < w and not m[yy, xx]:
                if out[yy, xx] < 0:
                    out[y, x] = K["0"]
                elif KEYS[out[yy, xx]] in "ntsu":
                    out[y, x] = K[dark]
    return out


TORBEN_BEARD = [(47, 60), (52, 62), (56, 65), (58, 66), (76, 66), (78, 62), (79, 66), (78, 74), (72, 79),
                (66, 82), (60, 80), (55, 76), (50, 70)]
TORBEN_BELOW = [(56, 78), (62, 81), (68, 82), (73, 79), (70, 85), (64, 87), (58, 84)]


def torben():
    img = pn.base("dowin_p0")
    img = beard(img, TORBEN_BEARD, "g", "h", "i", mouth=(58, 68, 75, 74), below=TORBEN_BELOW)
    img = put_skin(img, [(51, 53), (50, 55), (51, 57), (79, 52), (80, 54), (79, 56), (56, 60), (57, 60),
                         (71, 60), (72, 60)], "u", skin="nts")
    # the vest -> a miller's apron with flour on it
    out = img.copy()
    low = np.zeros(img.shape, bool)
    low[84:, :] = True
    out = recolor_mask(out, low, {"i": "j", "v": "i"})
    rng = np.random.default_rng(5)
    for _ in range(40):
        x, y = int(rng.integers(0, 112)), int(rng.integers(86, 112))
        if out[y, x] == K["j"]:
            out[y, x] = K["7"]
    return out


BORO_BEARD = [(47, 58), (52, 61), (56, 64), (60, 65), (74, 65), (78, 61), (79, 66), (78, 75), (72, 81),
              (66, 85), (59, 83), (54, 77), (49, 69)]
BORO_BELOW = [(55, 78), (62, 83), (70, 84), (76, 79), (73, 87), (67, 95), (60, 89)]


def dowin_hair(img):
    """Dowin's hair: brass h / g, its light n strands and its i / j shadows — not the freckles (g on the
    cheeks), not the skin (n t), not the eye lines"""
    hg = keys_in(img, "hg")
    h, w = img.shape
    nb = np.zeros((h, w), int)
    for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        nb += np.roll(np.roll(hg, dy, 0), dx, 1)
    freckles = np.zeros((h, w), bool)
    freckles[56:68, 50:79] = True
    eyes = np.zeros((h, w), bool)
    eyes[49:58, 50:62] = True
    eyes[49:58, 70:80] = True
    rows = (np.arange(h)[:, None] < 72) & np.ones((1, w), bool)
    m = hg & ~freckles
    m |= keys_in(img, "n") & (nb >= 2) & ~freckles
    m |= keys_in(img, "ij") & (nb >= 1) & ~eyes
    return m & rows


def boro():
    img = pn.base("dowin_p0")
    img = recolor_mask(img, dowin_hair(img), {"h": "6", "g": "5", "n": "7", "i": "4", "j": "4"})
    # a red cap: a dome over the head (the spiky hair above it is cut) + a brim
    out = img.copy()
    h, w = img.shape
    cap = np.zeros((h, w), bool)
    for y in range(0, 33):
        for x in range(w):
            if ((x - 63) / 27.0) ** 2 + ((y - 31) / 17.0) ** 2 <= 1.0 or (30 <= y <= 32 and 33 <= x <= 92):
                cap[y, x] = True
    out[(np.arange(h)[:, None] < 30) & ~cap] = T
    for y, x in zip(*np.where(cap)):
        k = "k" if y >= 30 else ("m" if (y < 20 and x < 66) else ("k" if x > 78 else "l"))
        out[y, x] = K[k]
    for y, x in zip(*np.where(cap)):
        for dy, dx in ((-1, 0), (0, -1), (0, 1), (1, 0)):
            yy, xx = y + dy, x + dx
            if 0 <= yy < h and 0 <= xx < w and out[yy, xx] < 0:
                out[y, x] = K["0"]
                break
    img = out
    img = beard(img, BORO_BEARD, "5", "6", "4", below=BORO_BELOW, cover_all=True)
    img = put_skin(img, [(x, 70) for x in range(61, 73)] + [(60, 71), (73, 71)], "4", skin="56")   # mouth line
    eyes = np.zeros(img.shape, bool)
    eyes[49:59, 50:82] = True
    img = recolor_mask(img, eyes, {"A": "c", "q": "b", "C": "d"})            # older, greyer eyes
    # worry: lines between the brows, crow's feet, tired lines under the eyes
    img = put_skin(img, [(64, 46), (64, 47), (66, 46), (66, 47), (51, 52), (50, 54), (80, 52), (81, 54),
                         (52, 59), (53, 59), (54, 59), (73, 59), (74, 59), (75, 59)], "u", skin="nts")
    low = np.zeros(img.shape, bool)
    low[84:, :] = True
    img = recolor_mask(img, low, {"s": "r", "t": "q", "u": "p", "n": "r"})   # teal shirt (his field look)
    return img


MAKERS = {"helda": (helda, "moa"), "mina": (mina, "moa"), "torben": (torben, "dowin"), "boro": (boro, "dowin")}


def frames(name):
    f, src = MAKERS[name]
    b = f()
    _, skin, keep, eyes = pn.NPC[src]
    return [("neutral", [b, pn.blink(b, skin, keep, eyes)], [3000, 120])]


def preview(out, names=None):
    names = names or list(MAKERS)
    bgp = os.path.join(ROOT, "ArtSource", "ui", "previews", "ui", "ui_portrait_bg.png")
    bg = Image.open(bgp).convert("RGBA") if os.path.exists(bgp) else Image.new("RGBA", (112, 112), (74, 58, 94, 255))
    bg = bg.resize((112, 112), Image.NEAREST) if bg.size != (112, 112) else bg
    s = 3
    sheet = Image.new("RGBA", (len(names) * (112 * s + 8) + 8, 2 * (112 * s + 8) + 8), (20, 18, 34, 255))
    for i, n in enumerate(names):
        for j, img in enumerate(frames(n)[0][1]):
            c = bg.copy()
            c.alpha_composite(to_rgba(img))
            sheet.alpha_composite(c.resize((112 * s, 112 * s), Image.NEAREST), (8 + i * (112 * s + 8), 8 + j * (112 * s + 8)))
    sheet.save(out)
    return out


def main(build=True):
    for n in MAKERS:
        a = Asset(f"Assets/Art/Portraits/portrait_{n}.aseprite", 112, 112, ["portrait"], preview_bg=(74, 58, 94))
        for tag, fr, durs in frames(n):
            a.tag(tag, fr, durs)
        export(a, "portraits", build=build, s=3)
        print(n, [t[0] for t in a.tags])
    print(preview(os.path.join(PREVIEWS, "portraits", "npc_portraits_more.png")))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
