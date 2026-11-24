"""Heroine base look = PixelLab Pro candidate cand2/c06 (32x32, Cardian palette), user pick
2026-11-24 ("c06 남색"): coat recoloured to the navy ramp (2->a, 3->b) + a light face touch-up
(user: "얼굴만 살짝 손보면"): near eye under the bangs, far eye blue, pink smudges on the
hair/forehead cleaned, brass crescent pin. Placed on the 64x48 canvas, feet bottom-centre.
Writes ArtSource/pixellab/heroine/base_c06.png (64x48) + previews/tmp/heroine_face_fix.png."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *

PL = os.path.join(ROOT, "ArtSource", "pixellab", "heroine")
PAL = np.array(RGB)
NAVY = {"2": "a", "3": "b"}


def load_idx(path):
    a = np.array(Image.open(path).convert("RGBA")).astype(int)
    out = np.full(a.shape[:2], T, np.int16)
    m = a[..., 3] >= 128
    d = ((a[m][:, None, :3] - PAL[None]) ** 2).sum(-1)
    out[m] = d.argmin(1)
    return out


def patch(img, pts):
    for x, y, k in pts:
        put(img, x, y, k)
    return img


FACE_FIX = [
    # crescent pin (brass) on the lit side, stray pink under it -> hair
    (13, 6, "h"), (12, 7, "h"), (13, 7, "e"), (12, 8, "g"), (13, 8, "h"),
    # bangs: pink smudges on the fringe -> hair; strand comes down over the near eye
    (17, 8, "d"), (18, 8, "s"), (16, 9, "e"), (15, 10, "d"), (16, 10, "e"),
    (14, 11, "d"), (15, 11, "d"), (11, 10, "e"), (13, 12, "e"), (14, 12, "d"), (12, 13, "d"), (14, 13, "e"),
    # far eye: dark lash line over a blue iris
    (17, 9, "s"), (18, 9, "1"), (19, 9, "1"), (17, 10, "s"), (18, 10, "A"), (19, 10, "1"),
    # cheek / chin clean, tiny mouth
    (16, 11, "s"), (19, 11, "s"), (18, 12, "u"),
]


USE_FACE_FIX = False  # user 2026-11-24: "그냥 원본쓰자" -> c06 as generated (navy coat only)


def base32():
    img = recolor(load_idx(os.path.join(PL, "cand2", "c06.png")), NAVY)
    return patch(img, FACE_FIX) if USE_FACE_FIX else img


def longer_sword(c, extra=4):
    """user 2026-11-24: "검이 좀더 길어도 좋을거같은데" -> redraw the blade above the guard as a
    45-degree line, `extra` px longer: silver core e (f near the tip), lit edge b, dark edge 1."""
    for y in range(20, 33):
        for x in range(39, 64):
            if y <= 32 and x >= 39 + (32 - y) * 0:  # clear old blade (only sword lives here)
                if (y, x) not in ((32, 39), (32, 40)) and y < 33:
                    put(c, x, y, ".")
    n = 7 + extra
    for t in range(n):
        x, y = 41 + t, 32 - t
        put(c, x - 1, y, "b"); put(c, x + 1, y, "1")
        put(c, x, y, "f" if t >= n - 3 else "e")
    put(c, 41 + n, 32 - n, "4")      # point
    put(c, 41 + n - 1, 32 - n, "b")
    put(c, 39, 32, "b"); put(c, 40, 32, "b")
    return c


def base64x48(img32=None, sword=False):
    img32 = base32() if img32 is None else img32
    c = blank(64, 48)
    ys, xs = np.where(img32 >= 0)
    # feet: bottom row -> y=47; horizontal: centre of the two boots -> x=32
    by = ys.max()
    feet = xs[ys >= by - 2]
    cx = (feet.min() + feet.max()) / 2
    blit(c, img32, int(round(32 - cx)), 47 - by)
    return longer_sword(c) if sword else c


if __name__ == "__main__":
    b = base64x48()
    to_rgba(b).save(os.path.join(PL, "base_c06.png"))
    before = recolor(load_idx(os.path.join(PL, "cand2", "c06.png")), NAVY)
    after = base32()
    bg = (214, 204, 228)
    ims = [scaled(before[2:16, 8:24], 16, bg), scaled(after[2:16, 8:24], 16, bg),
           scaled(base64x48(before), 4, bg), scaled(b, 4, bg)]
    W_ = sum(i.width for i in ims) + 20 * len(ims)
    im = Image.new("RGBA", (W_, max(i.height for i in ims)), bg + (255,))
    x = 0
    for i in ims:
        im.alpha_composite(i, (x, 0)); x += i.width + 20
    out = os.path.join(PREVIEWS, "tmp", "heroine_face_fix.png")
    im.save(out); print(out)
