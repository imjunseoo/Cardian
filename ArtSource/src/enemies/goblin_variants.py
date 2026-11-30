"""Small / big moss goblin (main 2026-11-25, CH1_PLAN 5-2: sightings 2 and 3 fight 1-3 goblins).
Same canvases and tags as the moss goblin, made from ITS finished frames (no PixelLab):
  Enemies/moss_goblin_small(_field).aseprite  — a thin, short one: 0.78 wide x 0.84 high, lighter green
  Enemies/moss_goblin_big(_field).aseprite    — broad shoulders: 1.30 wide x 1.16 high, darker green, rust hair
Scaling = RotSprite style: Scale2x three times (8x, keeps diagonals clean), then nearest sampling around the
feet (bottom centre stays the feet), then outline gaps closed and stray pixels dropped.
Run: python ArtSource/src/enemies/goblin_variants.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "field"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from px import *
from heroine import clean_blobs

OUTLINE = ("0", "1")


def scale2x(img):
    h, w = img.shape
    p = np.pad(img, 1, constant_values=-2)       # -2 = outside (never equal to a real pixel)
    P = p[1:-1, 1:-1]
    A, D = p[:-2, 1:-1], p[2:, 1:-1]             # up, down
    C, B = p[1:-1, :-2], p[1:-1, 2:]             # left, right
    out = np.empty((h * 2, w * 2), img.dtype)
    out[0::2, 0::2] = np.where((C == A) & (C != D) & (A != B), A, P)
    out[0::2, 1::2] = np.where((A == B) & (A != C) & (B != D), B, P)
    out[1::2, 0::2] = np.where((D == C) & (D != B) & (C != A), C, P)
    out[1::2, 1::2] = np.where((B == D) & (B != A) & (D != C), D, P)
    out[out == -2] = T
    return out


def resample(img, kx, ky, ax, ay, knee=None):
    """scale about the point (ax, ay) (a pixel-corner point, e.g. the feet bottom centre).
    knee: horizontal distance (source px) after which the width scale goes back to 1 (the body gets broad,
    an outstretched club does not reach out of the canvas)"""
    big = scale2x(scale2x(scale2x(img)))
    h, w = img.shape
    out = blank(w, h)

    def src_dx(d):
        if knee is None or abs(d) <= knee * kx:
            return d / kx
        return np.sign(d) * (knee + abs(d) - knee * kx)
    for oy in range(h):
        sy = ay + (oy + 0.5 - ay) / ky
        if not 0 <= sy < h:
            continue
        for ox in range(w):
            sx = ax + src_dx(ox + 0.5 - ax)
            if 0 <= sx < w:
                out[oy, ox] = big[int(sy * 8), int(sx * 8)]
    return out


def close_outline(img):
    """transparent pixels touching a non-outline colour get the outline (the sampling may skip a thin line)"""
    out = img.copy()
    inner = (img >= 0) & ~np.isin(img, [K[k] for k in OUTLINE])
    h, w = img.shape
    for y in range(h):
        for x in range(w):
            if img[y, x] >= 0:
                continue
            for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                yy, xx = y + dy, x + dx
                if 0 <= yy < h and 0 <= xx < w and inner[yy, xx]:
                    out[y, x] = K["0"]
                    break
    return out


SMALL = dict(kx=0.78, ky=0.84, colours={"p": "q", "q": "r", "r": "w", "w": "x"})
BIG = dict(kx=1.30, ky=1.16, knee=12, colours={"r": "q", "w": "r", "x": "w", "y": "i", "z": "j"})


def fill_slits(img, min_run=2):
    """the resampling can open 1 px see-through slits (verify rule): close vertical / horizontal runs of
    >= min_run transparent pixels that have opaque pixels on both sides, with the outline ink"""
    out = img.copy()
    a = img >= 0
    lr = np.zeros_like(a); lr[:, 1:-1] = ~a[:, 1:-1] & a[:, :-2] & a[:, 2:]
    ud = np.zeros_like(a); ud[1:-1, :] = ~a[1:-1, :] & a[:-2, :] & a[2:, :]
    h, w = a.shape
    for x in range(w):
        run = 0
        for y in range(h + 1):
            if y < h and lr[y, x]:
                run += 1
            else:
                if run >= min_run:
                    out[y - run:y, x] = K["0"]
                run = 0
    for y in range(h):
        run = 0
        for x in range(w + 1):
            if x < w and ud[y, x]:
                run += 1
            else:
                if run >= min_run:
                    out[y, x - run:x] = K["0"]
                run = 0
    return out


def variant(frames, v, ax, ay):
    out = []
    for f in frames:
        g = resample(f, v["kx"], v["ky"], ax, ay, v.get("knee"))
        g = recolor(g, v["colours"])
        out.append(fill_slits(clean_blobs(close_outline(g), gap=1)))
    return out


def battle_tags():
    import moss_goblin
    return moss_goblin.build_tags()


def field_tags():
    import field_chars
    return field_chars.goblin()


# breathing tags are NOT resampled frame by frame (a 1 px lift scaled by 0.84 / 1.16 came out as an uneven
# 0-2 px redraw = flicker, main 2026-11-25): the first frame is resampled, then lifted again exactly like the
# original (battle: shift_upper on the waist row, same offsets; field: field_chars.breathe)
BATTLE_BREATH = {"idle": [0, 0, 1, 1, 1, 0], "stance": [0, 0, 1, 1]}
CUT = 39   # moss_goblin.CUT, the waist row


def battle_variant(name, frames, v):
    if name in BATTLE_BREATH:
        from heroine import breathe as b_breathe
        base = variant(frames[:1], v, 32, 48)[0]
        cut = int(round(48 - (48 - CUT) * v["ky"]))
        return b_breathe(base, cut, BATTLE_BREATH[name])
    return variant(frames, v, 32, 48)


def field_variant(name, frames, v):
    if name.startswith("idle"):
        from field_chars import breathe as f_breathe
        return f_breathe(variant(frames[:1], v, 16, 32)[0])
    return variant(frames, v, 16, 32)


# ---------------------------------------------------------------- the stander (Baku)
# chapter 2 side quest (06_ch2_script 5 / 13-1 `enemy_stander`): a moss goblin that has stood by the well for
# months — same figure and tags, duller skin, moss grown over every upward-facing edge of the head, shoulders
# and arms (follows the silhouette, so it does not flicker between frames). On the field it does not breathe:
# all idle frames are the same still (the script: it stands, and wakes only when hit).
STANDER_COLOURS = {"q": "p", "r": "q", "w": "r", "x": "w", "B": "A", "C": "B", "h": "g", "j": "i"}


def mossify(img, upper_frac=0.62):
    out = recolor(img, STANDER_COLOURS)
    ys = np.where((img >= 0).any(1))[0]
    if not len(ys):
        return out
    top, bottom = ys.min(), ys.max()
    limit = top + int((bottom - top) * upper_frac)
    h, w = img.shape
    ink = (K["0"], K["1"])
    for y in range(top, limit + 1):
        for x in range(w):
            v = out[y, x]
            if v < 0 or v in ink:
                continue
            above = out[y - 1, x] if y > 0 else T
            if above < 0 or above in ink:             # an upward-facing edge: 2 rows of moss
                out[y, x] = K["z"]
                for dy, k in ((1, "z"), (2, "y")):
                    yy = y + dy
                    if yy < h and img[yy, x] >= 0 and img[yy, x] not in ink:
                        out[yy, x] = K[k]
    return out


def stander_battle(name, frames):
    return [mossify(f) for f in frames]


def stander_field(name, frames):
    if name.startswith("idle"):
        still = mossify(frames[0])
        return [still.copy() for _ in frames]
    return [mossify(f) for f in frames]


def main(build=True):
    from enemy_value import apply as value_pass          # value pass (2026-11-30): head / body lighter, legs darker
    a = Asset("Assets/Art/Enemies/stander.aseprite", 64, 48, ["body"], preview_bg=(214, 204, 228))
    for name, frames, ms in value_pass("stander", [(n, stander_battle(n, f), ms) for n, f, ms in battle_tags()]):
        a.tag(name, frames, ms)
    export(a, "enemies", build=build)
    print(a.name, [t[0] for t in a.tags], len(a.frames), "frames")
    a = Asset("Assets/Art/Enemies/stander_field.aseprite", 32, 32, ["body"], preview_bg=(214, 204, 228))
    for name, frames, ms in value_pass("stander_field", [(n, stander_field(n, f), ms) for n, f, ms in field_tags()]):
        a.tag(name, frames, ms)
    export(a, "field", build=build)
    print(a.name, [t[0] for t in a.tags], len(a.frames), "frames")
    for suffix, v in (("small", SMALL), ("big", BIG)):
        a = Asset(f"Assets/Art/Enemies/moss_goblin_{suffix}.aseprite", 64, 48, ["body"], preview_bg=(214, 204, 228))
        for name, frames, ms in value_pass(f"moss_goblin_{suffix}", [(n, battle_variant(n, f, v), ms) for n, f, ms in battle_tags()]):
            a.tag(name, frames, ms)
        export(a, "enemies", build=build)
        print(a.name, [t[0] for t in a.tags], len(a.frames), "frames")
        a = Asset(f"Assets/Art/Enemies/moss_goblin_{suffix}_field.aseprite", 32, 32, ["body"],
                  preview_bg=(214, 204, 228))
        for name, frames, ms in value_pass(f"moss_goblin_{suffix}_field", [(n, field_variant(n, f, v), ms) for n, f, ms in field_tags()]):
            a.tag(name, frames, ms)
        export(a, "field", build=build)
        print(a.name, [t[0] for t in a.tags], len(a.frames), "frames")


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
