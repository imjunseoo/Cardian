"""Chunk-pixelate a painted "pixel-style" illustration into real pixel art WITHOUT changing its size
(user 2026-11-24: "chunkxel로 해상도 유지시켜서 픽셀화"). No such tool was found, so it is done here:
  0. the flat backdrop (corner colour, connected to the border) is found first -> one flat colour
     in the big image, transparent in the art grid
  1. every source pixel -> nearest palette colour (redmean distance); two palettes: the game's
     Cardian 40 and 40 colours taken from the picture itself (faithful to the original)
  2. the image is cut into N x N chunks; each chunk takes ONE colour = the weighted mode of its pixels
     (dark line colours count 3x so 1-2 px outlines survive instead of being voted away)
  3. lone pixels whose 4 neighbours all agree on another colour are merged (AI speckle)
  4. the small grid is scaled back up by N (nearest) and padded to the exact source size.
Writes the art-grid PNG (e.g. 112x140 for N=10) and the same-size chunky PNG.
python ArtSource/src/portraits/chunk_pixelate.py <src> <out_prefix> [N ...]"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import RGB, K, KEYS, T

PAL = np.array(RGB, float)
LUM = PAL @ np.array([0.299, 0.587, 0.114])


def set_palette(colors):
    global PAL, LUM
    PAL = np.array(colors, float)
    LUM = PAL @ np.array([0.299, 0.587, 0.114])


def adaptive_palette(im, n=40, accents=4):
    """faithful option: colours picked from the picture itself. Median cut keeps the big areas true
    (skin, hair) but drops small accents (the cyan eye, the gold pin); max-coverage keeps accents but
    greys the skin -> median cut (n - accents) + the max-coverage colours farthest from that set."""
    def pal(method, k):
        q = im.quantize(colors=k, method=method, dither=Image.Dither.NONE)
        p = q.getpalette()[:k * 3]
        return [tuple(p[i:i + 3]) for i in range(0, len(p), 3)]
    base = pal(Image.Quantize.MEDIANCUT, n - accents)
    cover = pal(Image.Quantize.MAXCOVERAGE, 48)
    B = np.array(base, float)
    far = sorted(cover, key=lambda c: -np.min(np.abs(B - np.array(c, float)).sum(1)))
    return base + far[:accents]


def background_mask(a, tol=22):
    """flat backdrop = pixels close to the corner colour AND connected to the border"""
    from collections import deque
    h, w, _ = a.shape
    ref = np.median(np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]]), axis=0)
    near = np.abs(a - ref).sum(2) < tol * 3
    m = np.zeros((h, w), bool)
    q = deque([(y, x) for y in (0, h - 1) for x in range(w)] + [(y, x) for x in (0, w - 1) for y in range(h)])
    while q:
        y, x = q.popleft()
        if 0 <= y < h and 0 <= x < w and near[y, x] and not m[y, x]:
            m[y, x] = True
            q.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
    return m


def to_palette(a):
    """a: HxWx3 float -> HxW palette index (redmean)"""
    h, w, _ = a.shape
    px = a.reshape(-1, 3)
    out = np.empty(len(px), np.int16)
    for i in range(0, len(px), 200000):
        p = px[i:i + 200000]
        rmean = (p[:, None, 0] + PAL[None, :, 0]) / 2
        d = ((2 + rmean / 256) * (p[:, None, 0] - PAL[None, :, 0]) ** 2 + 4 * (p[:, None, 1] - PAL[None, :, 1]) ** 2
             + (2 + (255 - rmean) / 256) * (p[:, None, 2] - PAL[None, :, 2]) ** 2)
        out[i:i + 200000] = d.argmin(1)
    return out.reshape(h, w)


def chunk(idx, n, bg=None):
    """-1 = background chunk (more than half of it is backdrop)"""
    h, w = idx.shape
    gh, gw = h // n, w // n
    weight = np.where(LUM < 70, 3.0, 1.0)
    out = np.empty((gh, gw), np.int16)
    for y in range(gh):
        for x in range(gw):
            if bg is not None and bg[y * n:(y + 1) * n, x * n:(x + 1) * n].mean() > 0.5:
                out[y, x] = -1
                continue
            blk = idx[y * n:(y + 1) * n, x * n:(x + 1) * n]
            if bg is not None:
                blk = blk[~bg[y * n:(y + 1) * n, x * n:(x + 1) * n]]
            blk = blk.ravel()
            cnt = np.bincount(blk, weights=weight[blk], minlength=len(PAL))
            out[y, x] = cnt.argmax()
    return out


def despeckle(g):
    out = g.copy()
    h, w = g.shape
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            nb = [g[y - 1, x], g[y + 1, x], g[y, x - 1], g[y, x + 1]]
            if g[y, x] >= 0 and all(v == nb[0] for v in nb) and g[y, x] != nb[0] and LUM[g[y, x]] > 70:
                out[y, x] = nb[0]          # keep dark single pixels (eye shine edges, line ends)
    return out


def render(g, n, size, bg_rgb=(44, 40, 60)):
    """small = RGBA art grid (background transparent); big = same size as the source, flat backdrop"""
    w, h = size
    rgba = np.zeros(g.shape + (4,), np.uint8)
    solid = g >= 0
    rgba[solid, :3] = PAL[g[solid]].astype(np.uint8)
    rgba[solid, 3] = 255
    small = Image.fromarray(rgba, "RGBA")
    big = small.resize((g.shape[1] * n, g.shape[0] * n), Image.NEAREST)
    can = Image.new("RGBA", (w, h), bg_rgb + (255,))
    can.alpha_composite(big, (0, 0))
    if big.width < w:   # leftover strip (size % n): repeat the last chunk column / row
        can.paste(can.crop((big.width - 1, 0, big.width, big.height)).resize((w - big.width, big.height)), (big.width, 0))
    if big.height < h:
        can.paste(can.crop((0, big.height - 1, w, big.height)).resize((w, h - big.height)), (0, big.height))
    return small, can.convert("RGB")


def main(src, prefix, sizes):
    im = Image.open(src).convert("RGB")
    a = np.array(im, float)
    bg = background_mask(a)
    bg_rgb = tuple(int(v) for v in np.median(a[bg], axis=0))
    for pal_name, colors in (("cardian", list(RGB)), ("orig40", adaptive_palette(im, 40))):
        set_palette(colors)
        idx = to_palette(a)
        for n in sizes:
            g = despeckle(chunk(idx, n, bg))
            small, big = render(g, n, im.size, bg_rgb)
            small.save(f"{prefix}_{pal_name}_n{n}_grid.png")
            big.save(f"{prefix}_{pal_name}_n{n}.png")
            print(pal_name, n, "grid", small.size, "->", big.size, "colours", len(np.unique(g[g >= 0])))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], [int(v) for v in sys.argv[3:]] or [10, 8])
