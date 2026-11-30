"""cards_fx_fix.py - hand fixes of two new-card FX (main request 11-30, user "둘 다 맡겨").

Rewrites IN PLACE (same canvas, tag names, frame counts, ms, single layer `fx`, pivot = canvas centre):
  Assets/Art/FX/fx_smoke_cloud.aseprite  96x64  burst 5x60 / loop 4x110 / fade 4x80   floor (48,44) = ground
  Assets/Art/FX/fx_chain_whirl.aseprite  64x64  loop 4x70                              ring centre (32,36) = Riet's waist
The first pass (art-gen session, ArtSource/src/cards_new/cards_fx.py) is backed up once to ArtSource/fx/backup/pre_fix_1130/.

smoke: one value-noise density field over a few soft billows of mixed size (no visible balls). Three bands per pixel:
  solid (4 5 6 7, lit tops / dark undersides from the density slope) -> checker dither -> loose dots.
  The bands rise with height, so the top is thin and breaks up; the base hugs the floor. loop = the noise drifting on a
  small circle (4 frames, seamless); burst = the billows growing out of the pop point; fade = thinning + rising.
  The game draws it at 60% alpha in front of Riet, so she shows through (preview does the same).
chain: links along the two old ellipses, alternating face link (oval ring, hole) / edge link (2 px bar), ~4 px thick,
  1 px dark outline (near half 0, far half 1), silver f e d near / d c b far. Links slide 1/4 period per frame -> seamless.
  Two glints (W + n) run round as before.

Previews (ArtSource/previews/cards_new/): fx_fix_check.png (before/after frames + battle crops), fx_fix_smoke.gif,
fx_fix_chain.gif (battle crop x3, real time).
Run: python ArtSource/fx/cards_fx_fix.py [--no-build]
"""
import json
import math
import os
import shutil
import subprocess
import sys

import numpy as np
from PIL import Image

import fxkit as fx

ROOT = fx.px.ROOT
FXDIR = "Assets/Art/FX"
BACKUP = os.path.join(ROOT, "ArtSource", "fx", "backup", "pre_fix_1130")
TMPD = os.path.join(ROOT, "ArtSource", "fx", "tmp", "_fix1130")
PREV = os.path.join(ROOT, "ArtSource", "previews", "cards_new")
fx.px.TMP = os.path.join(ROOT, "ArtSource", "fx", "tmp")      # keep build scratch inside ArtSource/fx
NAMES = ("fx_smoke_cloud", "fx_chain_whirl")


def K(key):
    return fx.K[key]


# ------------------------------------------------------------------ noise
_G = np.random.default_rng(11).random((64, 64))


def vnoise(w, h, cell, ox, oy, salt):
    ys, xs = np.mgrid[0:h, 0:w].astype(float)
    u = (xs + ox) / cell + salt * 13.1
    v = (ys + oy) / cell + salt * 5.7
    x0, y0 = np.floor(u).astype(int), np.floor(v).astype(int)
    tx, ty = u - x0, v - y0
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    g = lambda a, b: _G[a % 64, b % 64]
    top = g(y0, x0) * (1 - tx) + g(y0, x0 + 1) * tx
    bot = g(y0 + 1, x0) * (1 - tx) + g(y0 + 1, x0 + 1) * tx
    return top * (1 - ty) + bot * ty


def fbm(w, h, ox, oy):
    return (0.45 * vnoise(w, h, 12, ox, oy, 0) + 0.35 * vnoise(w, h, 5.5, ox * 1.4, oy * 1.4, 1)
            + 0.20 * vnoise(w, h, 2.8, ox * 1.9, oy * 1.9, 2))


def hash01(xs, ys, salt):
    v = np.sin(xs * 12.9898 + ys * 78.233 + salt * 37.719) * 43758.5453
    return v - np.floor(v)


# ------------------------------------------------------------------ smoke
SW, SH, GY = 96, 64, 44              # canvas, floor row (pivot rule: (48,44) = ground)
POP = (48.0, 40.0)                   # where the bomb pops
# (cx, cy, rx, ry): a few broad soft billows - the noise makes the lumps, strays and holes, not these
BILLOWS = [(46, 24, 22, 18), (25, 30, 16, 13), (70, 29, 17, 13), (48, 41, 46, 6), (36, 13, 10, 8), (58, 15, 9, 7)]


def density(g=1.0, phase=0.0, thin=0.0, rise=0.0, R=2.4):
    ys, xs = np.mgrid[0:SH, 0:SW].astype(float) + 0.5
    E = np.full((SH, SW), -9.0)
    s = 0.35 + 0.65 * g
    for cx, cy, rx, ry in BILLOWS:
        cx = POP[0] + (cx - POP[0]) * g
        cy = POP[1] + (cy - POP[1]) * g - rise
        E = np.maximum(E, 1 - ((xs - cx) / (rx * s)) ** 2 - ((ys - cy) / (ry * s)) ** 2)
    E -= np.clip(ys - (GY + 0.5), 0, None) * 0.45            # below the floor line only a thin rolling front
    th = 2 * math.pi * phase
    n = fbm(SW, SH, R * math.cos(th), R * math.sin(th) + rise * 0.6)
    hgt = np.clip((GY - ys) / 38.0, 0, 1)
    puff = vnoise(SW, SH, 6.0, R * 1.6 * math.cos(th), R * 1.6 * math.sin(th) + rise, 3)   # small puffs for the shading
    return E * 0.6 + 1.05 * (n - 0.5) - 0.20 * hgt ** 1.4 - thin, hgt, puff


def tidy(f, mask):
    """3x3 majority inside the solid mask: no lone colour pixels inside the smoke."""
    out = f.copy()
    h, w = f.shape
    for y in range(h):
        for x in range(w):
            if not mask[y, x]:
                continue
            nb = f[max(0, y - 1):y + 2, max(0, x - 1):x + 2]
            nb = nb[nb >= 0]
            vals, cnt = np.unique(nb, return_counts=True)
            own = cnt[vals == f[y, x]][0]
            if own <= 2 and cnt.max() >= 5:
                out[y, x] = vals[cnt.argmax()]
    return out


def box3(D):
    P = np.pad(D, 1, mode="edge")
    return sum(P[1 + dy:1 + dy + D.shape[0], 1 + dx:1 + dx + D.shape[1]] for dy in (-1, 0, 1) for dx in (-1, 0, 1)) / 9


def shifted(D, dy, dx):
    """D seen from (y-dy, x-dx), i.e. the value dy/dx px up-left (negative = down-right); outside = -1."""
    out = np.full(D.shape, -1.0)
    h, w = D.shape
    ys, ye = max(0, dy), h + min(0, dy)
    xs, xe = max(0, dx), w + min(0, dx)
    out[ys:ye, xs:xe] = D[ys - dy:ye - dy, xs - dx:xe - dx]
    return out


def paint_smoke(D, hgt, puff, salt, dith_boost=0.0, bright=False):
    """ramp 2 3 4 5 6 (+7 only in the pop): base 4, puff tops and the lit upper-left rim 5, the rim's crest 6,
    undersides 3, floor contact 2-3. Darker than the first pass's 5-6 so it still reads at 60% on a bright forest."""
    ys, xs = np.mgrid[0:SH, 0:SW].astype(float)
    t_solid = 0.10 + 0.24 * hgt ** 1.5 + dith_boost
    t_dith = 0.03 + 0.10 * hgt + dith_boost * 0.5
    t_dot = -0.05
    solid = D > t_solid
    dith = (D > t_dith) & ~solid & (((xs + ys) % 2) == 0) & (hgt > 0.3)     # thin veil only up top
    dots = (D > t_dot) & (D <= t_dith) & (hash01(xs, ys, salt) < 0.10 + 0.25 * (D - t_dot) / 0.15)
    Sf = solid.astype(float)
    above1, above2 = shifted(Sf, 1, 0) < 0.5, shifted(Sf, 2, 0) < 0.5            # open sky 1 / 2 px above
    below1 = shifted(Sf, -1, 0) < 0.5
    hi = hgt > 0.36 + 0.3 * (puff - 0.5)                                     # upper body light (5), lower body dark (4)
    col = np.where(hi, K("5"), K("4")).astype(np.int16)
    col[hi & (puff > 0.76)] = K("6")                                          # a few lit puffs up top
    col[above2] = np.where(hi[above2], K("6"), K("5"))                        # lit top rim, 2 px
    crest = above1 & (shifted(Sf, 1, 1) < 0.5)                                # its crest, lit from the upper left
    col[crest] = np.where(hi[crest], K("7"), K("6"))
    col[below1 | ((ys >= GY - 1) & (puff < 0.6))] = K("3")                    # undersides + floor contact
    col[(ys >= GY) & below1] = K("2")
    if bright:
        col[D > 0.45] = K("7")
        col[(D > 0.2) & (D <= 0.45)] = K("6")
    f = fx.blank(SW, SH)
    f[solid] = col[solid]
    f = tidy(f, solid)
    f[dith] = np.where(hgt[dith] > 0.5, K("6"), K("5"))
    f[dots] = np.where(hgt[dots] > 0.5, K("6"), K("5"))
    return f


def smoke_frames():
    burst = []
    for k, g in enumerate((0.22, 0.45, 0.68, 0.87, 1.0)):
        D, hgt, pf = density(g=g, phase=(0.75 if k == 4 else 0.0) + 0.06 * k, thin=-0.10 * (1 - g))
        f = paint_smoke(D, hgt, pf, salt=k, bright=k < 2)
        if k == 0:                                                 # the pop
            fx.disc(f, POP[0], POP[1] - 1, 4.2, "n")
            fx.disc(f, POP[0], POP[1] - 1, 2.4, "W")
        if k == 1:
            for d_ in (200, 245, 295, 340):
                fx.ray(f, POP[0], POP[1], d_, 9, 14, "nh")
        burst.append(f)
    loop = []
    for k in range(4):
        D, hgt, pf = density(phase=k / 4)
        loop.append(paint_smoke(D, hgt, pf, salt=10 + k))
    fade = []
    for k in range(4):
        D, hgt, pf = density(g=1.04 + 0.05 * k, phase=k / 4, thin=(0.10, 0.20, 0.32, 0.46)[k], rise=(2, 4, 7, 10)[k])
        fade.append(paint_smoke(D, hgt, pf, salt=20 + k, dith_boost=0.04 * k))
    return [("burst", burst, 60), ("loop", loop, 110), ("fade", fade, 80)]


# ------------------------------------------------------------------ chain
CW = CH = 64
CC = (32.0, 36.0)
RINGS = [(27.0, 8.5, -8.0, +1), (22.0, 13.0, 14.0, -1)]          # rx, ry, tilt, spin direction (as the first pass)
GLINT = [(0.0, 0), (1.6, 1)]


def ring_path(rx, ry, rot, n=1200):
    a = np.linspace(0, 2 * np.pi, n, endpoint=False)
    u, v = rx * np.cos(a), ry * np.sin(a)
    r = math.radians(rot)
    X = CC[0] + u * math.cos(r) - v * math.sin(r)
    Y = CC[1] + u * math.sin(r) + v * math.cos(r)
    dX, dY = np.roll(X, -1) - X, np.roll(Y, -1) - Y
    seg = np.hypot(dX, dY)
    s = np.concatenate([[0.0], np.cumsum(seg)[:-1]])
    return a, X, Y, s, seg.sum(), dX / seg, dY / seg


def chain_half(k, rx, ry, rot, dirn, near):
    """(mask, colour) of one half of one ring for frame k."""
    a, X, Y, s, total, tx, ty = ring_path(rx, ry, rot)
    P = total / round(total / 8.0)                                 # link pair period (face + edge), ~8 px
    sel = (np.sin(a) > 0) == near
    X, Y, s, tx, ty = X[sel], Y[sel], s[sel], tx[sel], ty[sel]
    ys, xs = np.mgrid[0:CH, 0:CW].astype(float) + 0.5
    dx, dy = xs[..., None] - X, ys[..., None] - Y
    j = (dx * dx + dy * dy).argmin(-1)
    ddx, ddy = np.take_along_axis(dx, j[..., None], -1)[..., 0], np.take_along_axis(dy, j[..., None], -1)[..., 0]
    tang = ddx * tx[j] + ddy * ty[j]
    dn = -ddx * ty[j] + ddy * tx[j]
    t = (s[j] - dirn * k * P / 4) % P
    face = t < P / 2
    u = np.where(face, t - P / 4, t - 3 * P / 4)
    ring = face & ((u / 2.4) ** 2 + (dn / 2.0) ** 2 <= 1.0) & ((u / 1.05) ** 2 + (dn / 0.75) ** 2 > 1.0)
    bar = ~face & (np.abs(u) <= 1.8) & (np.abs(dn) <= 1.0)
    m = (ring | bar) & (np.abs(tang) < 0.8)
    upper = ddy < 0
    if near:
        col = np.where(ring, np.where(upper, K("f"), K("e")), np.where(upper, K("e"), K("d")))
    else:
        col = np.where(ring, np.where(upper, K("d"), K("c")), np.where(upper, K("c"), K("b")))
    return m, col


def dilate4(m):
    o = m.copy()
    o[1:] |= m[:-1]
    o[:-1] |= m[1:]
    o[:, 1:] |= m[:, :-1]
    o[:, :-1] |= m[:, 1:]
    return o


def chain_frames():
    fr = []
    for k in range(4):
        f = fx.blank(CW, CH)
        for near, ink in ((False, "1"), (True, "0")):              # the far halves first, then the near halves on top
            for rx, ry, rot, dirn in RINGS:
                m, col = chain_half(k, rx, ry, rot, dirn, near)
                f[dilate4(m) & ~m] = K(ink)
                f[m] = col[m]
        for ri, (rx, ry, rot, dirn) in enumerate(RINGS):           # a glint running round each ring (as the first pass)
            ph = GLINT[ri][0]
            a = math.radians(k * 90 + ri * 140 + ph * 30)
            u, v = rx * math.cos(a), ry * math.sin(a)
            r = math.radians(rot)
            x, y = CC[0] + u * math.cos(r) - v * math.sin(r), CC[1] + u * math.sin(r) + v * math.cos(r)
            fx.twinkle(f, int(round(x)), int(round(y)), 1, "W", "n")
        fr.append(f)
    return [("loop", fr, 70)]


# ------------------------------------------------------------------ build
def backup():
    os.makedirs(BACKUP, exist_ok=True)
    for n in NAMES:
        dst = os.path.join(BACKUP, n + ".aseprite")
        if not os.path.exists(dst):
            shutil.copy2(os.path.join(ROOT, FXDIR, n + ".aseprite"), dst)


def build(name, w, h, tags):
    a = fx.Asset(f"{FXDIR}/{name}.aseprite", w, h, ["fx"], preview_bg=fx.BG_WORLD)
    for tn, frs, ms in tags:
        a.tag(tn, frs, ms)
    fx.px.export(a, "fx", previews=False)


def ase_tags(path):
    """aseprite file -> {tag: [(RGBA, ms), ...]}"""
    os.makedirs(TMPD, exist_ok=True)
    key = os.path.basename(os.path.dirname(path)) + "_" + os.path.splitext(os.path.basename(path))[0]
    js, png = os.path.join(TMPD, key + ".json"), os.path.join(TMPD, key + ".png")
    subprocess.run([fx.px.ASEPRITE, "-b", "--list-tags", path, "--data", js, "--format", "json-array",
                    "--sheet", png, "--sheet-type", "horizontal"], check=True, capture_output=True)
    d = json.load(open(js, encoding="utf-8"))
    sh = Image.open(png).convert("RGBA")
    frames = [(sh.crop((f["frame"]["x"], f["frame"]["y"], f["frame"]["x"] + f["frame"]["w"],
                        f["frame"]["y"] + f["frame"]["h"])), f["duration"]) for f in d["frames"]]
    return {t["name"]: frames[t["from"]:t["to"] + 1] for t in d["meta"]["frameTags"]}


# ------------------------------------------------------------------ previews
def veil(im, a=0.6):
    im = im.copy()
    al = np.array(im.getchannel("A"), float) * a
    im.putalpha(Image.fromarray(al.astype(np.uint8)))
    return im


def hero(tag, i, fallback):
    import scene_fx as S
    t = S.load("Characters/heroine")
    if tag in t:
        return t[tag][min(i, len(t[tag]) - 1)][0]
    return t[fallback[0]][min(fallback[1], len(t[fallback[0]]) - 1)][0]


CROP = (20, 36, 180, 140)            # world crop for the battle previews


def world(fx_img, kind, hero_img):
    import scene_fx as S
    w = S.background()
    S.place_char(w, hero_img, 72)
    if fx_img is not None:
        if kind == "smoke":
            S.place_fx(w, veil(fx_img), 72 + 24, S.GROUND + 12)     # H(24,12), tint a 0.6
        else:
            S.place_fx(w, fx_img, 72, S.GROUND + 20)                # H(0,20)
    return w.crop(CROP)


def up(im, s):
    return im.resize((im.width * s, im.height * s), Image.NEAREST)


def previews(new):
    import scene_fx as S
    os.makedirs(PREV, exist_ok=True)
    old = {n: ase_tags(os.path.join(BACKUP, n + ".aseprite")) for n in NAMES}
    nw = {n: ase_tags(os.path.join(ROOT, FXDIR, n + ".aseprite")) for n in NAMES}
    stance = hero("stance", 0, ("idle", 0))
    rows = []
    for n in NAMES:
        for tn in nw[n]:
            for who, src in (("before", old), ("after", nw)):
                frs = [im for im, _ in src[n][tn]]
                row = Image.new("RGBA", (sum(f.width * 2 + 4 for f in frs) + 4, frs[0].height * 2 + 22),
                                fx.BG_WORLD + (255,))
                x = 4
                for im in frs:
                    row.alpha_composite(up(im, 2), (x, 20))
                    x += im.width * 2 + 4
                S.label(row, f"{n} {tn} {len(frs)}x{src[n][tn][0][1]}ms - {who}")
                rows.append(row)
    # battle crops: smoke loop frame 1 + chain loop frame 1, before / after, x2
    scenes = []
    for who, src in (("before", old), ("after", nw)):
        a = up(world(src["fx_smoke_cloud"]["loop"][0][0], "smoke", stance), 2)
        b = up(world(src["fx_chain_whirl"]["loop"][0][0], "chain", hero("chain_frenzy", 0, ("chain_thrust", 1))), 2)
        S.label(a, f"smoke loop, 60% alpha - {who}")
        S.label(b, f"chain whirl - {who}")
        scenes.append((a, b))
    sw = scenes[0][0].width
    W = max(max(r.width for r in rows), sw * 2 + 8)
    H = sum(r.height + 4 for r in rows) + 2 * (scenes[0][0].height + 4)
    sheet = Image.new("RGBA", (W, H), (28, 26, 46, 255))
    y = 0
    for r in rows:
        sheet.alpha_composite(r, (0, y))
        y += r.height + 4
    for a, b in scenes:
        sheet.alpha_composite(a, (0, y))
        sheet.alpha_composite(b, (sw + 8, y))
        y += a.height + 4
    sheet.convert("RGB").save(os.path.join(PREV, "fx_fix_check.png"))

    # gifs (x3, real time)
    def gif(path, seq):
        ims = [up(im, 3).convert("RGB") for im, _ in seq]
        ims[0].save(path, save_all=True, append_images=ims[1:], duration=[ms for _, ms in seq], loop=0)
    T = nw["fx_smoke_cloud"]
    seq = [(world(None, "smoke", stance), 400)]
    seq += [(world(im, "smoke", stance), ms) for im, ms in T["burst"]]
    seq += [(world(im, "smoke", stance), ms) for _ in range(4) for im, ms in T["loop"]]
    seq += [(world(im, "smoke", stance), ms) for im, ms in T["fade"]]
    gif(os.path.join(PREV, "fx_fix_smoke.gif"), seq)
    C = nw["fx_chain_whirl"]["loop"]
    seq = [(world(im, "chain", hero("chain_frenzy", (i + j * 4) % 4, ("chain_thrust", 1))), ms)
           for j in range(4) for i, (im, ms) in enumerate(C)]
    gif(os.path.join(PREV, "fx_fix_chain.gif"), seq)


if __name__ == "__main__":
    backup()
    new = {"fx_smoke_cloud": (SW, SH, smoke_frames()), "fx_chain_whirl": (CW, CH, chain_frames())}
    if "--no-build" not in sys.argv:
        for n, (w, h, tags) in new.items():
            build(n, w, h, tags)
            print(n, f"{w}x{h}", [(tn, len(fr), ms) for tn, fr, ms in tags])
    previews(new)
    print("previews ->", PREV)
