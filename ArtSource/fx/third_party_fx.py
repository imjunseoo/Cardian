"""third_party_fx.py - swap selected Cardian FX for recoloured free-pack effects (main request, 2026-11-26).

Sources: ArtSource/third_party/fx_dl/ (licences + credits: LICENSES.md there). Every pick keeps the current
file name, canvas, frame count, tags and frame times, so no code changes. Colours: each source colour is ranked by
luminance and mapped onto a ramp of our 40-colour palette (by default the colours the current FX already uses), alpha
is cut to 0/255.

Run:
  python ArtSource/fx/third_party_fx.py compare [name ...]   -> previews/third_party/compare_<name>.png (no writes)
  python ArtSource/fx/third_party_fx.py build   [name ...]   -> backs up Assets/Art/FX/<name>.aseprite to
                                                                 ArtSource/fx/backup/pre_third_party/, then rebuilds it
"""
import json
import os
import shutil
import sys

import numpy as np
from PIL import Image, ImageDraw

import fxkit as fx
import plab

TP = os.path.join(fx.px.ROOT, "ArtSource", "third_party", "fx_dl")
BACKUP = os.path.join(fx.FX_DIR, "backup", "pre_third_party")
CMP = os.path.join(fx.PREVIEWS, "third_party")
LUM = [0.299 * r + 0.587 * g + 0.114 * b for r, g, b in fx.RGB]


# ------------------------------------------------------------------ source loaders (RGBA uint8 arrays)
def strip(rel, fw, fh):
    im = np.array(Image.open(os.path.join(TP, rel)).convert("RGBA"))
    cols = im.shape[1] // fw
    n = cols * (im.shape[0] // fh)
    return [im[(i // cols) * fh:(i // cols + 1) * fh, (i % cols) * fw:(i % cols + 1) * fw] for i in range(n)]


def nerijs(eid, tier="strict", variant=None):
    d = os.path.join(TP, "nerijs_pvfx_foundry", "effects", *eid.split("/"))
    if variant:
        d = os.path.join(d, "variants", variant)
    d = os.path.join(d, tier, "grid")
    m = json.load(open(os.path.join(d, "manifest.json"), encoding="utf-8"))
    sh = np.array(Image.open(os.path.join(d, "sprite-sheet.png")).convert("RGBA"))
    return [sh[f["sheet"]["y"]:f["sheet"]["y"] + f["sheet"]["height"], f["sheet"]["x"]:f["sheet"]["x"] + f["sheet"]["width"]]
            for f in m["frames"]]


def cs(group, name):
    base = os.path.join("cs5475_free_pixel_effects", "free-pixel-effects", group, name)
    j = json.load(open(os.path.join(TP, base + ".json"), encoding="utf-8"))
    return strip(base + ".png", j["frame_width"], j["frame_height"])


def half(fr):
    """2x downscale for blobby sources: each 2x2 block -> its most common opaque colour if >= 2 of 4 are opaque."""
    h, w = fr.shape[0] // 2, fr.shape[1] // 2
    out = np.zeros((h, w, 4), np.uint8)
    for y in range(h):
        for x in range(w):
            blk = fr[2 * y:2 * y + 2, 2 * x:2 * x + 2].reshape(4, 4)
            op = [tuple(c) for c in blk if c[3] >= 128]
            if len(op) >= 2:
                out[y, x] = max(set(op), key=op.count)
    return out


# ------------------------------------------------------------------ recolour + placement
_old = {}


def old_fx(name):
    """the ORIGINAL FX ({tag: [(RGBA, ms)]}): the backup once a build has replaced it, else Assets/Art/FX."""
    import subprocess
    if name in _old:
        return _old[name]
    bk = os.path.join(BACKUP, name + ".aseprite")
    path = bk if os.path.exists(bk) else os.path.join(fx.px.ROOT, "Assets", "Art", "FX", name + ".aseprite")
    tmp = os.path.join(fx.FX_DIR, "tmp", "_third_party")
    os.makedirs(tmp, exist_ok=True)
    js, png = os.path.join(tmp, name + ".json"), os.path.join(tmp, name + ".png")
    subprocess.run([fx.px.ASEPRITE, "-b", "--list-tags", path, "--data", js, "--format", "json-array",
                    "--sheet", png, "--sheet-type", "horizontal"], check=True, capture_output=True)
    d = json.load(open(js, encoding="utf-8"))
    sheet = Image.open(png).convert("RGBA")
    frames = [(sheet.crop((f["frame"]["x"], f["frame"]["y"], f["frame"]["x"] + f["frame"]["w"],
                           f["frame"]["y"] + f["frame"]["h"])), f["duration"]) for f in d["frames"]]
    _old[name] = {t["name"]: frames[t["from"]:t["to"] + 1] for t in d["meta"]["frameTags"]}
    return _old[name]


def used_ramp(name):
    """palette indices the original FX uses, dark -> light (the default target ramp)."""
    idx = set()
    for tag, frs in old_fx(name).items():
        for im, _ in frs:
            a = np.array(im.convert("RGBA"))
            for c in {tuple(int(v) for v in p[:3]) for p in a.reshape(-1, 4) if p[3] >= 128}:
                idx.add(plab.nearest(c))
    return sorted(idx, key=lambda i: LUM[i])


def recolor(frames, ramp):
    """rank every distinct source colour by luminance and spread the ranks over `ramp` (palette keys or indices)."""
    ramp = [fx.KEYS.index(k) if isinstance(k, str) else k for k in ramp]
    cols = set()
    for f in frames:
        cols |= {tuple(int(v) for v in p[:3]) for p in f.reshape(-1, 4) if p[3] >= 128}
    cols = sorted(cols, key=lambda c: 0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2])
    lum = [0.299 * c[0] + 0.587 * c[1] + 0.114 * c[2] for c in cols]
    lo, hi = lum[0], lum[-1]
    m = {}
    for i, c in enumerate(cols):
        if len(cols) <= len(ramp):          # few colours: keep them distinct, spread over the ramp by rank
            t = i / max(1, len(cols) - 1)
        else:                               # many colours: by luminance
            t = (lum[i] - lo) / max(1e-6, hi - lo)
        m[c] = ramp[round(t * (len(ramp) - 1))]
    out = []
    for f in frames:
        idx = np.full(f.shape[:2], -1, np.int16)
        ys, xs = np.where(f[..., 3] >= 128)
        for y, x in zip(ys, xs):
            idx[y, x] = m[tuple(int(v) for v in f[y, x, :3])]
        out.append(idx)
    return out


def place(idx, w, h, src, dst):
    """paste so that source point `src` lands on canvas point `dst` (crop what falls outside)."""
    out = fx.blank(w, h)
    ox, oy = dst[0] - src[0], dst[1] - src[1]
    ys, xs = np.where(idx >= 0)
    for y, x in zip(ys, xs):
        X, Y = x + ox, y + oy
        if 0 <= X < w and 0 <= Y < h:
            out[Y, X] = idx[y, x]
    return out


def lost(idx, w, h, src, dst):
    ox, oy = dst[0] - src[0], dst[1] - src[1]
    ys, xs = np.where(idx >= 0)
    return int(np.sum((xs + ox < 0) | (xs + ox >= w) | (ys + oy < 0) | (ys + oy >= h)))


# ------------------------------------------------------------------ recipes
# key "fx_name" or "fx_name@variant" (variants are compare-only alternatives; build uses the key given).
# tags: [(tag, loader, picks, ms)] - picks are source frame indices, or ("keep", i) = frame i of the current FX tag.
# anchor: "center" (union bbox of the picked source frames centred on the canvas), "bottom" (bbox bottom-centre on the
# canvas bottom-centre) or ((sx, sy), (dx, dy)).
def R(w, h, tags, anchor="center", ramp=None, note="", nudge=(0, 0), accent=None, keep_from=None):
    """accent: palette keys copied over each new frame from the current FX frame at the same position
    (keep_from: [current frame index per output position] when the counts differ)."""
    return dict(w=w, h=h, tags=tags, anchor=anchor, ramp=ramp, note=note, nudge=nudge, accent=accent, keep_from=keep_from)


DRY = "dryrain_ppvfx_general_1/"
PIM1 = "pimen_smoke_n_dust_01/Smoke Effect 01/"
PIM3 = "pimen_smoke_n_dust_03/"
dry = lambda f: (lambda: strip(DRY + f, 32, 32))
LAV = "23456"           # shadow purple -> lavender pale (our death poof)
RECIPES = {
    "fx_dust": R(16, 8, [("play", dry("dust_mid.png"), [1, 2, 3, 4, 5], 60)], "bottom", note="dryrain dust_mid"),
    "fx_dust@big": R(16, 8, [("play", dry("dust_big.png"), [1, 2, 3, 4, 5], 60)], "bottom", note="dryrain dust_big"),
    "fx_dust@pimen3": R(16, 8, [("play", lambda: strip(PIM1 + "Smoke VFX3.png", 16, 16), [1, 3, 5, 8, 11], 60)], "bottom",
                        note="pimen Smoke VFX3"),
    "fx_dust@pimen5": R(16, 8, [("play", lambda: [half(f) for f in strip(PIM3 + "SmokeNDust P03 VFX 5.png", 32, 32)],
                                 [0, 1, 3, 5, 6], 60)], "bottom", note="pimen P03 VFX5 (1/2)"),
    "fx_field_dust": R(16, 8, [("step", dry("dust_small.png"), [1, 2, 3, 4], 80),
                               ("stop", dry("dust_mid.png"), [1, 2, 3, 4, 5], 60)], "bottom",
                       note="dryrain dust_small (step) / dust_mid (stop)"),
    "fx_death": R(32, 32, [("play", dry("smoke_big.png"), [("keep", 0), ("keep", 1), 0, 1, 2, 3, 4, 5], 60)],
                  ramp="3456", accent="ygzh", note="dryrain smoke_big + our flash f1-2 + our moss/brass bits"),
    "fx_death@pimen": R(32, 32, [("play", lambda: [half(f) for f in strip(PIM1 + "Smoke VFX 2.png", 64, 64)],
                                  [("keep", 0), ("keep", 1), 1, 2, 3, 5, 7, 9], 60)],
                        ramp=LAV, note="pimen Smoke VFX 2 (1/2) (+ our flash f1-2)"),
    "fx_death_quick": R(32, 32, [("play", dry("smoke_big.png"), [("keep", 0), 0, 2, 4, 5], 50)],
                        ramp="3456", accent="ygzh", note="dryrain smoke_big (= fx_death 1,3,5,7,8) + our flash + bits"),
    "fx_death_quick@pimen": R(32, 32, [("play", lambda: [half(f) for f in strip(PIM1 + "Smoke VFX 2.png", 64, 64)],
                                        [("keep", 0), 1, 3, 5, 8], 50)],
                              ramp=LAV, note="pimen Smoke VFX 2 (1/2) (+ our flash f1)"),
    "fx_hit_spark": R(16, 16, [("play", lambda: cs("hit-sparks", "hit-spark-16"), [0, 1, 2, 4], 40)], note="cs5475 hit-spark-16"),
    "fx_buff": R(32, 32, [("play", lambda: nerijs("ui/buff-arrow"), [1, 3, 5, 7, 9, 11], 60)], note="nerijs ui/buff-arrow"),
    "fx_slash": R(48, 32, [("play", lambda: nerijs("melee/dagger-slash"), [1, 2, 3, 4, 5], 40)], note="nerijs melee/dagger-slash"),
    "fx_arcane": R(32, 32, [("play", lambda: cs("magic", "magic-arcane-32"), [0, 2, 4, 6, 8, 10], 50)], note="cs5475 magic-arcane-32"),
    "fx_parry_flash": R(48, 48, [("play", lambda: nerijs("impacts/magic-hit"), [1, 2, 3, 4, 6, 8], 40)], note="nerijs impacts/magic-hit"),
    "fx_enemy_hit": R(32, 32, [("play", lambda: nerijs("impacts/punch-hit"), [1, 2, 3, 4, 6], 40)], note="nerijs impacts/punch-hit"),
}


# picked after the side-by-side check (2026-11-26); everything else above stays a compare-only try.
CHOSEN = ["fx_death", "fx_death_quick", "fx_buff"]


def base(key):
    return key.split("@")[0]


def bbox(frames):
    bb = None
    for f in frames:
        ys, xs = np.where(f >= 0)
        if len(xs):
            b = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
            bb = b if bb is None else (min(bb[0], b[0]), min(bb[1], b[1]), max(bb[2], b[2]), max(bb[3], b[3]))
    return bb


def source_frames(key):
    """[(tag, [idx frames], ms)] for a recipe, recoloured and placed; also the ramp used."""
    r = RECIPES[key]
    name = base(key)
    ramp = r["ramp"] or used_ramp(name)
    old = old_fx(name)
    out = []
    for tag, load, pick, ms in r["tags"]:
        src = load()
        col = recolor(src, ramp)
        used = [col[p] for p in pick if not isinstance(p, tuple)]
        if r["anchor"] in ("center", "bottom"):
            x0, y0, x1, y1 = bbox(used)
            sa = ((x0 + x1) // 2, (y0 + y1) // 2 if r["anchor"] == "center" else y1)
            da = (r["w"] // 2, r["h"] // 2 if r["anchor"] == "center" else r["h"])
        else:
            sa, da = r["anchor"]
        da = (da[0] + r["nudge"][0], da[1] + r["nudge"][1])
        frs = []
        for p in pick:
            if isinstance(p, tuple):
                im = np.array(old[tag][p[1]][0].convert("RGBA"))
                frs.append(np.array([[plab.nearest(tuple(int(v) for v in px[:3])) if px[3] >= 128 else -1 for px in row]
                                     for row in im], np.int16))
            else:
                n = lost(col[p], r["w"], r["h"], sa, da)
                if n:
                    print(f"  {key} {tag} src#{p}: {n} px cropped")
                f = place(col[p], r["w"], r["h"], sa, da)
                if r["accent"]:
                    k = len(frs) if r["keep_from"] is None else r["keep_from"][len(frs)]
                    oi = np.array(old[tag][min(k, len(old[tag]) - 1)][0].convert("RGBA"))
                    acc = {fx.KEYS.index(c) for c in r["accent"]}
                    for y, x in zip(*np.where(oi[..., 3] >= 128)):
                        q = plab.nearest(tuple(int(v) for v in oi[y, x, :3]))
                        if q in acc:
                            f[y, x] = q
                frs.append(f)
        out.append((tag, frs, ms))
    return out, ramp


# ------------------------------------------------------------------ compare sheet
def to_img(idx, s, bg):
    h, w = idx.shape
    im = Image.new("RGBA", (w, h), bg + (255,))
    px = im.load()
    for y in range(h):
        for x in range(w):
            if idx[y, x] >= 0:
                px[x, y] = fx.RGB[idx[y, x]] + (255,)
    return im.resize((w * s, h * s), Image.NEAREST)


def compare(key, s=4):
    import scene_fx as S
    new, ramp = source_frames(key)
    name = base(key)
    old = old_fx(name)
    bg = fx.BG_WORLD
    rows = []
    for tag, frs, ms in new:
        o = [S.up(Image.alpha_composite(Image.new("RGBA", im.size, bg + (255,)), im.convert("RGBA")), s) for im, _ in old[tag]]
        n = [to_img(f, s, bg) for f in frs]
        rows.append((f"{name} {tag}  BEFORE ({len(o)} x {old[tag][0][1]}ms)", o))
        rows.append((f"{key} {tag}  AFTER  ({len(n)} x {ms}ms)  {RECIPES[key]['note']}", n))
    W = max(sum(i.width + 6 for i in r[1]) for r in rows) + 12
    H = sum(r[1][0].height + 20 for r in rows)
    sheet = Image.new("RGB", (max(W, 420), H), (28, 26, 46))
    d = ImageDraw.Draw(sheet)
    y = 0
    for lab, ims in rows:
        d.text((4, y + 2), lab, fill=(230, 226, 238))
        y += 16
        x = 6
        for im in ims:
            sheet.paste(im.convert("RGB"), (x, y))
            x += im.width + 6
        y += ims[0].height + 4
    os.makedirs(CMP, exist_ok=True)
    p = os.path.join(CMP, f"compare_{key.replace('@', '_')}.png")
    sheet.save(p)
    return p, ramp if isinstance(ramp, str) else "".join(fx.KEYS[i] for i in ramp)


def build(key):
    new, _ = source_frames(key)
    r = RECIPES[key]
    name = base(key)
    src = os.path.join(fx.px.ROOT, "Assets", "Art", "FX", name + ".aseprite")
    os.makedirs(BACKUP, exist_ok=True)
    bk = os.path.join(BACKUP, name + ".aseprite")
    if not os.path.exists(bk):          # first build only: never overwrite the true original
        shutil.copy2(src, bk)
    plab.build(name, r["w"], r["h"], new)


def summary():
    """previews/third_party/before_after.png: the swapped FX first, then the tries that were not taken."""
    for k in RECIPES:
        compare(k)
    secs = [("SWAPPED (Assets/Art/FX rebuilt, originals in ArtSource/fx/backup/pre_third_party/)", CHOSEN),
            ("TRIED, NOT TAKEN (current FX kept)", [k for k in RECIPES if k not in CHOSEN])]
    blocks = []
    for title, keys in secs:
        blocks.append(("T", title))
        for k in keys:
            blocks.append(("I", Image.open(os.path.join(CMP, f"compare_{k.replace('@', '_')}.png"))))
    W = max(b[1].width for b in blocks if b[0] == "I")
    H = sum(28 if b[0] == "T" else b[1].height + 8 for b in blocks)
    out = Image.new("RGB", (W, H), (14, 12, 22))
    d = ImageDraw.Draw(out)
    y = 0
    for kind, b in blocks:
        if kind == "T":
            d.rectangle([0, y, W, y + 24], fill=(74, 58, 94))
            d.text((6, y + 6), b, fill=(255, 255, 255))
            y += 28
        else:
            out.paste(b, (0, y))
            y += b.height + 8
    p = os.path.join(CMP, "before_after.png")
    out.save(p)
    return p


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "compare"
    names = sys.argv[2:] or (CHOSEN if mode == "build" else list(RECIPES))
    for nm in names:
        if mode == "compare":
            print(nm, *compare(nm))
        elif mode == "summary":
            print(summary())
            break
        elif mode == "build":
            build(nm)
            print("built", nm)
