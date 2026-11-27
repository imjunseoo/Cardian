"""NPC portraits redrawn by GPT (user 2026-11-27: "이미지생성은 GPT에게 맡길테니까 ... CHUNCKXEL로 너가 변환").
Source: Docs/portrait_brief/gpt_out/<id>.png (1254x1254 "pixel style" pictures, flat backdrop #2B2640-ish,
brief and prompts in Docs/portrait_brief/README.md)
 1. square crop: from just above the head down; S = crop side
 2. Chunckxel (NexusBreaker Aseprite extension, headless, fake-pixel mode, manual cell S/112) -> 112x112 grid
    (ArtSource/previews/portraits/chunckxel/gpt/lua_<id>_c1.png)
 3. backdrop (colour of the border, flood-filled from the edges) + backdrop pockets >= 6 px -> transparent;
    every colour -> nearest Cardian palette colour (all keys)
 4. Assets/Art/Portraits/portrait_<id>.aseprite, tag `neutral` (2 identical frames: a 1-frame tag gives no clip; blink not drawn yet)
Run: python ArtSource/src/portraits/portrait_gpt.py [id ...] [--no-build]"""
import sys, os, subprocess
from collections import deque
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
from pl_import import to_index

SRC = os.path.join(ROOT, "Docs", "portrait_brief", "gpt_out")
OUT = os.path.join(ROOT, "ArtSource", "previews", "portraits", "chunckxel", "gpt")
EXT = r"C:\Users\imjun\NexusBreaker\ArtSource\tools\chunckxel"
RUN = os.path.join(EXT, "tests", "run_c.lua")
IDS = ["helda", "moa", "dowin", "torben", "mina", "boro", "guruk", "mirel", "woodcutter", "shepherd", "baku"]
N = 112
# per id: (top margin px above the head, fraction of the remaining height kept)
FRAME = {}
KEEP = 0.80
SHIFT_X = {}   # per id: move the crop right (+) / left (-) in source px   # crop side = 74 % of (image bottom - above the head): head to upper chest, like the old portraits
ID = ""


def backdrop(a):
    return np.median(np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]]), axis=0)


def crop_box(a):
    """square crop: top just above the head, side = KEEP x (image bottom - top), centred on the HEAD
    (content of the top band), not on the whole figure (backpacks, braids, staffs pulled it off the face)"""
    bg = backdrop(a)
    m = np.abs(a.astype(int) - bg).sum(2) > 40
    ys, xs = np.where(m)
    H, W = a.shape[:2]
    top_m, keep = FRAME.get(ID, (24, KEEP))
    top = max(0, int(ys.min()) - top_m)
    S = int(round(min(W, (H - top) * keep)))
    band = m[top:top + int(S * 0.45)]
    bx = np.where(band.any(0))[0]
    cx = (int(bx.min()) + int(bx.max())) // 2 + SHIFT_X.get(ID, 0)
    left = min(max(0, cx - S // 2), W - S)
    return left, top, S


def chunk(id_):
    global ID
    ID = id_
    os.makedirs(OUT, exist_ok=True)
    a = np.array(Image.open(os.path.join(SRC, id_ + ".png")).convert("RGB"))
    left, top, S = crop_box(a)
    pre = os.path.join(OUT, f"crop_{id_}.png")
    Image.fromarray(a[top:top + S, left:left + S]).convert("RGBA").save(pre)
    cell = S / N
    r = subprocess.run([ASEPRITE, "-b", "--script-param", f"in={pre}", "--script-param", "mode=fake",
                        "--script-param", "cands=1", "--script-param", f"cell_x={cell:.4f}",
                        "--script-param", f"cell_y={cell:.4f}", "--script-param", f"out={OUT}",
                        "--script-param", f"tag={id_}", "--script-param", f"ext={EXT}", "--script", RUN],
                       capture_output=True, text=True)
    out = os.path.join(OUT, f"lua_{id_}_c1.png")
    if r.returncode != 0 or not os.path.exists(out):
        raise RuntimeError(r.stdout + r.stderr)
    return out, backdrop(a), (left, top, S, cell)


def clear_backdrop(c, bg):
    """backdrop-coloured pixels connected to the border, plus enclosed backdrop pockets of >= 6 px -> transparent"""
    h, w = c.shape[:2]
    m = (c[..., 3] > 0) & (np.abs(c[..., :3].astype(int) - bg).sum(2) < 36)
    out = np.zeros_like(m)
    seen = np.zeros_like(m)
    for y in range(h):
        for x in range(w):
            if not m[y, x] or seen[y, x]:
                continue
            q, pts, edge = deque([(y, x)]), [], False
            seen[y, x] = True
            while q:
                cy, cx = q.popleft()
                pts.append((cy, cx))
                edge |= cy in (0, h - 1) or cx in (0, w - 1)
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    ny, nx = cy + dy, cx + dx
                    if 0 <= ny < h and 0 <= nx < w and m[ny, nx] and not seen[ny, nx]:
                        seen[ny, nx] = True
                        q.append((ny, nx))
            if edge or len(pts) >= 6:
                for py, px_ in pts:
                    out[py, px_] = True
    c = c.copy()
    c[out] = 0
    return c


def portrait(id_):
    path, bg, info = chunk(id_)
    c = np.array(Image.open(path).convert("RGBA"))
    c = clear_backdrop(c, bg)
    idx = to_index(Image.fromarray(c, "RGBA"))
    # Chunckxel trims its result to the content box: put it back where that box sits in the crop
    a = np.array(Image.open(os.path.join(OUT, f"crop_{id_}.png")).convert("RGB")).astype(int)
    m = np.abs(a - bg).sum(2) > 40
    ys, xs = np.where(m)
    cell = info[3]
    ox, oy = int(round(xs.min() / cell)), int(round(ys.min() / cell))
    idx = idx[:N - oy, :N - ox]
    h, w = idx.shape
    out = np.full((N, N), T, np.int16)
    out[oy:oy + h, ox:ox + w] = idx
    return out, info, (h, w)


def main(ids, build=True):
    for id_ in ids:
        img, info, shape = portrait(id_)
        a = Asset(f"Assets/Art/Portraits/portrait_{id_}.aseprite", N, N, ["portrait"], preview_bg=(74, 58, 94))
        a.tag("neutral", [img, img], [3000, 120])   # 2 frames like the others (a 1-frame tag makes no clip); blink not drawn yet
        export(a, "portraits", build=build, s=3)
        print(id_, "crop", info, "grid", shape, "colours", len(np.unique(img[img >= 0])))


if __name__ == "__main__":
    args = [x for x in sys.argv[1:] if not x.startswith("--")]
    main(args or IDS, "--no-build" not in sys.argv)
