"""Riet portrait v3 from the user's sample (2026-11-24): "저 도트아트를 가렸던 머리를 올린 포트레이트로 지정하고,
나머지 눈 가린버전의 다양한 표정들을 ... 저 샘플을 가지고 재창조".
Source: ArtSource/pixellab/portrait/user_ref/riet_v6.png (image-model "pixel style" picture, 1122x1402)
 -> Chunckxel (NexusBreaker Aseprite extension, headless, fake-pixel mode, cell 8.5 px) -> 113x155 grid
    ArtSource/previews/portraits/chunckxel/lua_riet_v6_cell8_5_c1.png
 -> here: backdrop pockets (exact backdrop colour enclosed by hair loops) -> transparent; every colour ->
    nearest Cardian palette colour among the portrait keys (pinks / reds / greens excluded so the neck
    shadow stays skin); crop x0..111, y0..111 (head to collar, the UI frame is 112x112).
  base_reveal = both eyes visible (bangs lifted)  -> tag `reveal`
  base_cover  = bangs down over her right eye (PixelLab inpaint of that box on base_reveal, palette
                re-mapped, only the box kept)        -> neutral / blink / focus / hurt / smile
Run: python ArtSource/src/portraits/portrait_riet_v6.py   (writes the 112 bases into pixellab/portrait/v6)"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
from pl_import import to_index

CHUNK = os.path.join(ROOT, "ArtSource", "previews", "portraits", "chunckxel", "lua_riet_v6_cell8_5_c1.png")
SRC = os.path.join(ROOT, "ArtSource", "pixellab", "portrait", "user_ref", "riet_v6.png")
V6 = os.path.join(ROOT, "ArtSource", "pixellab", "portrait", "v6")
PORTRAIT_KEYS = "0123456" + "abc" + "defW" + "vuts" + "gh" + "ij" + "n" + "ABC"
CROP = (0, 0, 112, 112)


def backdrop_rgb():
    a = np.array(Image.open(SRC).convert("RGB")).astype(int)
    return np.median(np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]]), axis=0)


def to_palette(rgba, keys=PORTRAIT_KEYS):
    return to_index(Image.fromarray(rgba, "RGBA"), keys)


def pockets(c):
    """backdrop seen through hair loops = backdrop-coloured blobs of >= 6 px in the hair (above y 70).
    Small 1-3 px blobs of that colour are real dark pixels (pupils, coat folds) and stay."""
    from collections import deque
    m = (c[..., 3] > 0) & (np.abs(c[..., :3].astype(int) - backdrop_rgb()).sum(2) < 20)
    seen = np.zeros_like(m)
    out = np.zeros_like(m)
    for y, x in zip(*np.where(m)):
        if seen[y, x]:
            continue
        q, pts = deque([(y, x)]), []
        seen[y, x] = True
        while q:
            cy, cx = q.popleft()
            pts.append((cy, cx))
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                ny, nx = cy + dy, cx + dx
                if 0 <= ny < m.shape[0] and 0 <= nx < m.shape[1] and m[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True
                    q.append((ny, nx))
        if len(pts) >= 6 and min(p[0] for p in pts) < 70:
            for py, px_ in pts:
                out[py, px_] = True
    return out


def base_reveal():
    c = np.array(Image.open(CHUNK).convert("RGBA"))
    c[pockets(c)] = 0
    idx = to_palette(c)
    x0, y0, x1, y1 = CROP
    return idx[y0:y1, x0:x1].copy()


COVER = "cover_b"            # 2 inpaints tried; a left a white block on the cheek, b reads clean
COVER_BOX = (46, 46, 75, 69)  # x0, y0, x1, y1 of the inpainted box


def base_cover():
    out = base_reveal()
    r = to_index(Image.open(os.path.join(V6, COVER + ".png")), PORTRAIT_KEYS)
    x0, y0, x1, y1 = COVER_BOX
    out[y0:y1, x0:x1] = r[y0:y1, x0:x1]
    return out


# ---------------------------------------------------------------- restrained expressions (visible eye)
# visible (left) eye of the covered face: x 79..89, rows 55..64; brow rows 50-51; mouth row 80 x72..76
import portrait_riet_cands as pc
FACE = pc.Face((79, 89, 55, 64), (80, 88, 50, 51), (72, 76, 80), 0, "1")
# blink drawn by hand: the generic closing line ran past the face outline onto the side hair
BLINK_X, BLINK_Y = 80, 55     # x 80..89, rows 55..64; '.' keeps the face outline (x 89 from row 59 down)
BLINK = [
    ". . . . . . t t t s",
    "t t s s s s s s s s",
    "s s s s s s s s s s",
    "s s s s s s s s s s",
    "s s t t t t t t s .",
    "s s s s s s s s s .",
    "s 1 1 1 1 1 1 1 s .",
    "s s t t t t t 1 s .",
    "s s s s s s s s s .",
    "s s s s s s s s s .",
]


def patch(img, x0, y0, grid):
    out = img.copy()
    for j, row in enumerate(grid):
        for i, ch in enumerate(row.split()):
            if ch != ".":
                put(out, x0 + i, y0 + j, ch)
    return out


def faces():
    c = base_cover()
    f = FACE
    return {
        "neutral": c,
        "blink": patch(c, BLINK_X, BLINK_Y, BLINK),
        "focus": pc.lid(c, f, 2),
        "hurt": pc.mouth(pc.brow_furrow(pc.squeeze(pc.lid(c, f, 2), f), f), f, "set"),
        "smile": pc.mouth(c, f, "lift"),
        "reveal": base_reveal(),
    }


def main():
    os.makedirs(V6, exist_ok=True)
    b = base_reveal()
    to_rgba(b).save(os.path.join(V6, "base_reveal112.png"))
    to_rgba(base_cover()).save(os.path.join(V6, "base_cover112.png"))
    print("base_reveal112", b.shape, "colours", len(np.unique(b[b >= 0])))


if __name__ == "__main__":
    main()
