"""Portrait candidates for Riet (story bible 4.1, 2026-11-24). The game file is NOT touched here.
User: "스토리에서 확정된 주인공의 묘사와 함께 Portrait도 수정이 필요할거같은데".
Direction (main): 19-ish veteran mercenary, almost expressionless (calm, not cold) -> less blush,
calmer eye; master's old navy coat cut down -> worn collar tip + a stitched patch, a bit bigger collar;
keep: blue-silver bob, right eye under the bangs, crescent rune pin where it is, strap, light shirt,
palette, 112x112, 3/4 anime style.
  A = the chosen F, hand-edited (blush off, upper lid 1 px heavier, frayed collar tip, stitched patch)
  B, C = PixelLab Pro 224 with F as the reference image -> 2x2 majority -> 112 (same pipeline as F)
Writes ArtSource/previews/portraits/portrait_riet_candidates.png (current F | A | B | C).
Run: python ArtSource/src/portraits/portrait_riet_cands.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
from PIL import Image, ImageDraw
from px import *
from heroine_base import load_idx
from portrait_base import base, downscale2, clear_bg

V4 = os.path.join(ROOT, "ArtSource", "pixellab", "portrait", "v4")


def cand_a():
    b = base().copy()
    for y in range(51, 59):                 # cheek: the warm band under the eye -> plain skin
        for x in range(76, 82):
            if b[y, x] == K["t"]:
                b[y, x] = K["s"]
    for x, y in ((28, 66), (29, 66), (28, 67)):   # frayed tip of the high collar
        b[y, x] = T
    put(b, 31, 66, "0"); put(b, 29, 67, "0")
    for y in range(97, 102):                # sewn-on patch on the shoulder: lighter navy, dark seam,
        for x in range(15, 21):             # two thread stitches on the top seam
            edge = y in (97, 101) or x in (15, 20)
            b[y, x] = K["1"] if edge else K["c"]
    put(b, 16, 97, "d"); put(b, 19, 97, "d")
    return b


def cand_ai(name):
    return clear_bg(downscale2(load_idx(os.path.join(V4, name + ".png"))))


# ------------------------------------------------------------------ restrained expressions
# main 2026-11-24, user: "표정도 캐릭터 컨셉에 맞게 다시 다듬어야할듯? 좀 감정이 많아보이는데".
# Riet barely shows feeling, so every expression is the neutral face plus the SMALLEST change that
# still reads at 112 px: lids (rows of the visible eye), the inner brow, 1 px of mouth.


class Face:
    def __init__(self, eye, brow, mouth, lid0, lash="01"):
        self.eye = eye        # (x0, x1, y_search, y_bottom) of the visible eye
        self.brow = brow      # (x0, x1, y0, y1) box of the visible eyebrow
        self.mouth = mouth    # (x0, x1, y) mouth line
        self.lid0 = lid0      # rows the upper lid comes down for the calm neutral eye
        self.lash = [K[k] for k in lash]


FACES = {
    "A": Face((75, 88, 40, 50), (79, 86, 34, 36), (68, 71, 64), 2),
    "B": Face((75, 88, 40, 49), (80, 86, 36, 38), (68, 70, 67), 1),
    "C": Face((74, 88, 42, 49), (79, 86, 36, 38), (66, 71, 64), 0),
}


def lid(img, f, n):
    """bring the upper lid down n rows: per column the lash run moves down n, skin fills above it."""
    if n <= 0:
        return img.copy()
    out = img.copy()
    x0, x1, ys, yb = f.eye
    for x in range(x0, x1 + 1):
        col = img[ys:yb + 1, x]
        idx = [i for i, v in enumerate(col) if v in f.lash]
        if not idx:
            continue
        r = idx[0]
        run = 1
        while r + run < len(col) and col[r + run] in f.lash:
            run += 1
        for i in range(n):
            if ys + r + i <= yb:
                out[ys + r + i, x] = K["s"]
        for i in range(run):
            if ys + r + n + i <= yb - 1:
                out[ys + r + n + i, x] = col[r + i]
    return out


def closed(img, f):
    """blink: the eye becomes skin with one lash line a little under its middle (curving up at the ends)."""
    out = img.copy()
    x0, x1, ys, yb = f.eye
    tops = {}
    for x in range(x0, x1 + 1):
        col = img[ys:yb + 1, x]
        idx = [i for i, v in enumerate(col) if v in f.lash]
        if idx:
            tops[x] = ys + idx[0]
    if not tops:
        return out
    top = min(tops.values())
    mid = top + (yb - top) * 7 // 10
    xs = sorted(tops)
    for x in xs:
        for y in range(tops[x], yb + 1):
            out[y, x] = K["s"]
        out[mid + (1 if x >= xs[-1] - 1 else 0), x] = f.lash[0]   # level lid line, outer tip 1 px down
        out[mid - 1, x] = K["t"]                                  # soft lid crease shade above it
    return out


def squeeze(img, f):
    """hurt: the lower lid pushes up 1 row (bottom eye row -> skin crease)."""
    out = img.copy()
    x0, x1, ys, yb = f.eye
    eyek = [K[k] for k in "bBCAWec"]
    for x in range(x0, x1 + 1):
        for y in range(yb, ys, -1):
            if img[y, x] in eyek or img[y, x] in f.lash:
                out[y, x] = K["t"]
                if out[y - 1, x] in eyek:
                    out[y - 1, x] = f.lash[-1]
                break
    return out


def brow_furrow(img, f):
    """inner half of the brow (toward the nose = left in the image) drops 1 px."""
    out = img.copy()
    x0, x1, y0, y1 = f.brow
    xm = (x0 + x1) // 2
    browk = [K[k] for k in "abc23"]
    for x in range(x0, xm + 1):
        for y in range(y1, y0 - 1, -1):
            if img[y, x] in browk:
                out[y + 1, x] = img[y, x]
                if y == y0 or img[y - 1, x] not in browk:
                    out[y, x] = K["s"] if img[y - 1, x] in (K["s"], K["t"]) else img[y, x]
    return out


def mouth(img, f, kind):
    out = img.copy()
    x0, x1, y = f.mouth
    if kind == "set":            # clenched: line a touch darker and 1 px wider, outer corner down 1
        for x in range(x0, x1 + 1):
            out[y, x] = K["u"]
        out[y, x1 + 1] = K["u"]
        out[y + 1, x1 + 1] = K["t"]
    elif kind == "lift":         # the faintest smile: both corners up 1 px
        for x in (x0, x1):
            out[y, x] = K["s"]
            out[y - 1, x] = K["t"]
    return out


def faint_blush(img, f):
    x0, x1, ys, yb = f.eye
    out = img.copy()
    for x in range(x0 + 3, x0 + 6):   # two-three warm pixels on the cheek under the eye
        if out[yb + 4, x] == K["s"]:
            out[yb + 4, x] = K["t"]
    return out


def expressions(img, key):
    f = FACES[key]
    n = lid(img, f, f.lid0)
    return {
        "neutral": n,
        "blink": closed(img, f),
        "focus": lid(img, f, f.lid0 + 2),
        "hurt": mouth(brow_furrow(squeeze(lid(img, f, f.lid0 + 2), f), f), f, "set"),
        "smile": mouth(n, f, "lift"),   # no blush after all: 2-3 warm px read as a scar at 112
    }


def sheet(rows, out, s=2, bg=(60, 56, 80)):
    """rows: [(label, [(col_label, img), ...])]"""
    W = 112 * s
    ncol = max(len(r[1]) for r in rows)
    im = Image.new("RGBA", (ncol * (W + 10) + 110, len(rows) * (W + 26) + 6), (20, 18, 34, 255))
    d = ImageDraw.Draw(im)
    for r, (label, cells) in enumerate(rows):
        y = 6 + r * (W + 26)
        d.text((6, y + W // 2), label, fill=(230, 230, 240))
        for c, (cl, img) in enumerate(cells):
            x = 104 + c * (W + 10)
            cell = Image.new("RGBA", (112, 112), bg + (255,))
            cell.alpha_composite(to_rgba(img))
            im.paste(cell.resize((W, W), Image.NEAREST), (x, y + 18))
            d.text((x, y + 4), cl, fill=(200, 200, 215))
    im.save(out)
    return out


def main():
    cands = {"A": cand_a(), "B": cand_ai("p224_b"), "C": cand_ai("p224_c")}
    names = {"A": "A: F edited", "B": "B: AI calm", "C": "C: AI mature"}
    rows = [("now: F", [("neutral", base())])]
    for k, img in cands.items():
        e = expressions(img, k)
        rows.append((names[k], [(t, e[t]) for t in ("neutral", "blink", "focus", "hurt", "smile")]))
    out = os.path.join(ROOT, "ArtSource", "previews", "portraits", "portrait_riet_candidates.png")
    print(sheet(rows, out))


if __name__ == "__main__":
    main()
