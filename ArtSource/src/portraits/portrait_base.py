"""Portrait base: PixelLab Pro 224x224 (user pick F, 3/4 anime style) (drawn in ~2x2 blocks) -> 2x2 majority downscale -> true
112x112 at 1 px detail; flat lavender background flood-filled to transparent."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
import numpy as np
from collections import Counter, deque
from px import *
from heroine_base import load_idx

# v3 "F" (user pick 2026-11-24: 3/4 view, more anime style); first version was portrait/p224.png
SRC = os.path.join(ROOT, "ArtSource", "pixellab", "portrait", "v3", "p224_f.png")


def downscale2(a):
    best, bo = -1, (0, 0)
    for ox in (0, 1):
        for oy in (0, 1):
            b = a[oy:oy + 222, ox:ox + 222] if (ox or oy) else a[:224, :224]
            h, w = (b.shape[0] // 2) * 2, (b.shape[1] // 2) * 2
            q = b[:h, :w].reshape(h // 2, 2, w // 2, 2)
            s = ((q[:, 0, :, 0] == q[:, 0, :, 1]) & (q[:, 0, :, 0] == q[:, 1, :, 0])).mean()
            if s > best:
                best, bo = s, (ox, oy)
    ox, oy = bo
    out = blank(112, 112)
    pad = np.full((226, 226), T, np.int16); pad[:224, :224] = a
    for y in range(112):
        for x in range(112):
            blk = pad[oy + 2 * y: oy + 2 * y + 2, ox + 2 * x: ox + 2 * x + 2].ravel().tolist()
            c = Counter(blk).most_common()
            top = [v for v, n in c if n == c[0][1]]
            out[y, x] = blk[0] if blk[0] in top else top[0]
    return out


def clear_bg(img):
    """flood-fill the background colour(s) touching the border to transparent"""
    H, W = img.shape
    bgk = Counter([img[0, x] for x in range(W)] + [img[y, 0] for y in range(H)]).most_common(1)[0][0]
    out = img.copy()
    seen = np.zeros(img.shape, bool)
    q = deque([(y, x) for y in range(H) for x in (0, W - 1)] + [(y, x) for x in range(W) for y in (0, H - 1)])
    while q:
        y, x = q.popleft()
        if not (0 <= y < H and 0 <= x < W) or seen[y, x] or img[y, x] != bgk:
            continue
        seen[y, x] = True
        out[y, x] = T
        q.extend([(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)])
    return out


def base():
    return clear_bg(downscale2(load_idx(SRC)))


if __name__ == "__main__":
    b = base()
    to_rgba(b).save(os.path.join(ROOT, "ArtSource", "pixellab", "portrait", "base112.png"))
    print("opaque", (b >= 0).sum())
    t = to_text(b).split("\n")
    print("    " + "".join(str(i % 10) for i in range(40, 100)))
    for y in range(20, 70):
        print(f"{y:3d} {t[y][40:100]}")
