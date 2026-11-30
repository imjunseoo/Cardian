"""Enemy value (light / dark) pass — applied (main 2026-11-30, user: "B안으로 전부 적용" after the mock of the same day,
enemy_value_mock.py). Main's check (pixel-artist skill): the enemies' inner L* 10-90% spread was 44-60 (gear_rat_field 26)
against 59-88 for Riet and the NPCs; in greyscale a goblin's skin, cloth and legs were one lump. Rule: touching materials
>= 12 L* apart, spread ~60, still darker than the pastel backdrops, light from the top left, the Cardian 40 only.

Every builder still makes its frames exactly as before; this pass runs on the finished frames right before export
(hooked into each builder's main(): moss_goblin.py, goblin_variants.py, ch2/vine_slinger.py, field/field_chars.py,
field/top_field.py, ch2/gear_rat.py). rust_fang is a Python puppet, so its pass is in its own part ramps (rust_fang.py).

  goblins, battle (moss_goblin, _small, _big, stander, vine_slinger): every teal skin pixel is given to the nearest bone
      of the pose the frame was made from (goblin_poses.py, scaled for _small / _big): head +1 step and +1 more on its
      top-left half; torso and arms the same; legs -1. The waist cloth (moss / rust / ivy) gets a lit top edge and a
      shadow towards its bottom. The goggles, eyes, brass, weapons and the outline are untouched.
  goblins, field / top (32x32, always upright): the same by bands — head = from the top of the skin down a fixed
      share of the sprite's height, legs = a fixed share up from the feet.
  gear_rat (+ field): the fur is shaded per column (lit back 5 -> 4 -> 3 -> 2 -> 1 belly, option B), snout lifted
      (u / v), pink toes lighter (8).
  Breathing / still tags (idle, stance, clash, field idles): when every frame is rows of frame 1 moved by 0-2 px, only
      frame 1 is shaded and the others copy its shaded rows with the same moves -> "one picture + 1 px" holds exactly.
Run: python ArtSource/src/enemies/enemy_value.py            -> rebuild the 13 goblin / rat files + previews/enemy_value/
     python ArtSource/src/enemies/enemy_value.py --no-build -> sheets only"""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
for d in ("../../tools", ".", "../characters", "../field", "../ch2"):
    p = os.path.abspath(os.path.join(HERE, d))
    if p not in sys.path:
        sys.path.insert(0, p)
import numpy as np
from px import *            # noqa
import px

TEAL = ["o", "p", "q", "r", "w", "x"]
CLOTH = {  # cloth colours (as they are in that sprite) and its shading: top edge, upper part, lower part, last row
    "moss": (("y", "z"), ("z", "y", "p", "o")),
    "rust": (("i", "j"), ("j", "i", "2", "2")),
    "ivy": (("k", "l"), ("l", "k", "2", "2")),
}
SPRITES = {
    "moss_goblin": dict(kind="battle", k=(1.0, 1.0), cloth="moss"),
    "moss_goblin_small": dict(kind="battle", k=(0.78, 0.84), cloth="moss"),
    "moss_goblin_big": dict(kind="battle", k=(1.30, 1.16), cloth="rust"),
    "stander": dict(kind="battle", k=(1.0, 1.0), cloth=None),          # its moss is a coat over every top edge
    "vine_slinger": dict(kind="battle", k=(1.0, 1.0), cloth="ivy"),
    "moss_goblin_field": dict(kind="field", cloth="moss"),
    "moss_goblin_small_field": dict(kind="field", cloth="moss"),
    "moss_goblin_big_field": dict(kind="field", cloth="rust"),
    "stander_field": dict(kind="field", cloth=None),
    "vine_slinger_field": dict(kind="field", cloth="ivy"),
    "moss_goblin_top": dict(kind="field", cloth="moss"),
    "gear_rat": dict(kind="rat", snout=True),
    "gear_rat_field": dict(kind="rat", snout=True),
}


def shift(img, mask, ramp, step, exclude=None):
    out = img.copy()
    for i, k in enumerate(ramp):
        sel = mask & (img == K[k])
        if exclude is not None:
            sel &= ~exclude
        out[sel] = K[ramp[min(max(i + step, 0), len(ramp) - 1)]]
    return out


def lit_half(m):
    """the top-left half of a region (split through its centroid, across the light)"""
    ys, xs = np.where(m)
    if not len(xs):
        return m
    H, W = m.shape
    cy, cx = ys.mean(), xs.mean()
    return m & (np.add.outer((np.arange(H) - cy) * 1.0, (np.arange(W) - cx) * 0.8) < 0)


# ------------------------------------------------------------------ "one picture + moves" (breathing, clash tremble)
MOVES = [(dx, dy) for dy in (0, 1, -1, 2, -2) for dx in (0, -1, 1)]


def _moved(row, dx):
    W = row.shape[0]
    out = np.full(W, T, row.dtype)
    if dx >= 0:
        out[dx:] = row[:W - dx]
    else:
        out[:dx] = row[-dx:]
    return out


def row_moves(f0, fi):
    """for each row of fi: (dx, dy) with fi[y] == f0[y + dy] moved by dx; None if some row has no such match"""
    H = f0.shape[0]
    out = []
    for y in range(H):
        found = None
        for dx, dy in MOVES:
            if 0 <= y + dy < H and np.array_equal(_moved(f0[y + dy], dx), fi[y]):
                found = (dx, dy)
                break
        if found is None:
            return None
        out.append(found)
    return out


def upper_move(f0, fi, tol=0.04):
    """battle breathing / clash tremble = heroine.shift_upper(f0, cut, dx, dy) (+ the outline redrawn after):
    -> (cut, dx, dy) whose result matches fi best, if it differs in at most tol of fi's pixels; else None"""
    from heroine import shift_upper
    n = max(int((fi >= 0).sum()), 1)
    best = None
    for cut in range(f0.shape[0] - 1, -1, -1):
        for dx, dy in MOVES:
            if (dx, dy) == (0, 0):
                continue
            bad = int((shift_upper(f0, cut, dx, dy) != fi).sum())
            if best is None or bad < best[0]:
                best = (bad, (cut, dx, dy))
    return best[1] if best and best[0] <= tol * n else None


def seam_lift(f0, fi):
    """field_chars.breathe(): every row above a seam lifted exactly 1 px (verify.py _is_lift) -> the seam, or None.
    Checked before row_moves, which could pick the wrong one of two identical rows."""
    h = f0.shape[0]
    for seam in range(1, h):
        if np.array_equal(fi[seam:], f0[seam:]) and np.array_equal(fi[:seam], f0[1:seam + 1]):
            return seam
    return None


def carry(done0, moves):
    out = blank(done0.shape[1], done0.shape[0])
    for y, (dx, dy) in enumerate(moves):
        out[y] = _moved(done0[y + dy], dx)
    return out


# ------------------------------------------------------------------ battle goblins: pose bones
_POSES = None


def mg_poses():
    """moss_goblin.build_tags() frame -> the goblin_poses.py pose it was made from"""
    global _POSES
    if _POSES is None:
        import goblin_poses as G
        LW = G.lower() + G.walk_in()
        AT, CS, DE = G.attack(), G.clash_set(), G.death()
        B = G.Pose(G.BASE)
        _POSES = {"idle": [LW[3]] * 6, "walk_in": LW[4:10], "ready": [LW[2], LW[1], LW[0], B], "stance": [B] * 4,
                  "attack": AT[0:8], "clash": [CS[0]] * 4, "clash_push": [CS[1], CS[2], CS[0]], "stagger": CS[3:7],
                  "hurt": CS[7:11], "death": DE[0:7] + [DE[6]]}
    return _POSES


BONES = {"head": [("chin", "head"), ("head", "head_top")],
         "torso": [("hips", "chest"), ("chest", "neck")],
         "arm": [("right_shoulder", "right_elbow"), ("right_elbow", "right_wrist"),
                 ("left_shoulder", "left_elbow"), ("left_elbow", "left_wrist")],
         "leg": [("right_hip", "right_knee"), ("right_knee", "right_ankle"),
                 ("left_hip", "left_knee"), ("left_knee", "left_ankle")]}
RAD = {"head": 5.0, "torso": 5.0, "arm": 1.8, "leg": 2.0}


def bone_regions(shape, J, k):
    """-> group -> mask of the pixels nearest to that group's bones (distance minus the bone's radius); joints are
    scaled about the feet (32, 48) like goblin_variants.variant()"""
    H, W = shape
    ys, xs = np.mgrid[0:H, 0:W]
    X, Y = xs + 0.5, ys + 0.5
    kx, ky = k
    J = dict(J)
    (nx, ny), (hx, hy) = J["neck"], J["head"]
    J["chin"] = (nx + (hx - nx) * 0.45, ny + (hy - ny) * 0.45)         # the head bone starts above the neck
    P = {n: (32 + (x - 32) * kx, 48 - (48 - y) * ky) for n, (x, y) in J.items()}
    best, lab = np.full((H, W), 1e9), np.full((H, W), -1)
    groups = list(BONES)
    for gi, g in enumerate(groups):
        r = RAD[g] * (kx + ky) / 2
        for a, b in BONES[g]:
            (ax, ay), (bx, by) = P[a], P[b]
            dx, dy = bx - ax, by - ay
            L2 = max(dx * dx + dy * dy, 1e-6)
            t = np.clip(((X - ax) * dx + (Y - ay) * dy) / L2, 0, 1)
            d = np.hypot(X - (ax + t * dx), Y - (ay + t * dy)) - r
            m = d < best
            best[m] = d[m]
            lab[m] = gi
    return {g: lab == gi for gi, g in enumerate(groups)}


def shade_goblin(img, R, cloth):
    """R = head / torso / arm / leg masks; only the teal skin moves, then the waist cloth is shaded"""
    teal = np.isin(img, [K[k] for k in TEAL])
    head, upper, legs = R["head"] & teal, (R["torso"] | R["arm"]) & teal, R["leg"] & teal
    dark = img == K["o"]                                       # mouths, sockets, creases stay dark
    out = shift(img, head, TEAL[:5], +1)
    out = shift(out, lit_half(head), TEAL[:5], +1, exclude=dark)
    out = shift(out, upper, TEAL[:5], +1)
    out = shift(out, lit_half(upper), TEAL[:5], +1, exclude=dark)
    out = shift(out, legs, TEAL, -1)
    if cloth:
        keys, (top, upp, low, last) = CLOTH[cloth]
        cl = np.isin(img, [K[k] for k in keys]) & R["torso"]
        xs_all = np.where(cl.any(0))[0]
        if len(xs_all):
            x0, x1 = xs_all.min(), xs_all.max()
            for x in range(x0, x1 + 1):
                ys = np.where(cl[:, x])[0]
                if len(ys) < 2:
                    continue
                n = len(ys)
                for i, y in enumerate(ys):
                    t = i / (n - 1)
                    if i == 0:
                        kk = top if x < x0 + (x1 - x0) * 0.62 else upp
                    elif t < 0.34:
                        kk = upp
                    elif i < n - 1:
                        kk = low
                    else:
                        kk = last
                    out[y, x] = K[kk]
    return out


# ------------------------------------------------------------------ field / top goblins: bands
def band_regions(img, head_h, leg_h):
    H, W = img.shape
    teal = np.isin(img, [K[k] for k in TEAL])
    rows = np.where(teal.any(1))[0]
    yy = np.mgrid[0:H, 0:W][0]
    feet = np.where((img >= 0).any(1))[0].max()
    top = rows.min() if len(rows) else 0
    head = yy <= top + head_h
    legs = (yy >= feet - leg_h) & ~head
    torso = ~head & ~legs
    return {"head": head, "torso": torso, "arm": np.zeros_like(head), "leg": legs}


def field_sizes(f0):
    teal = np.isin(f0, [K[k] for k in TEAL])
    rows = np.where(teal.any(1))[0]
    feet = np.where((f0 >= 0).any(1))[0].max()
    hgt = feet - rows.min() + 1
    return int(round(hgt * 0.36)), int(round(hgt * 0.30))


# ------------------------------------------------------------------ gear rat
RAT_BANDS = [(0.25, "5"), (0.5, "4"), (0.75, "3"), (0.9, "2"), (9, "1")]   # option B (user 2026-11-30)


def shade_rat(img, snout=True):
    H, W = img.shape
    out = img.copy()
    fur = np.isin(img, [K["2"], K["3"], K["4"]])
    for x in range(W):
        ys = np.where(fur[:, x])[0]
        if len(ys) < 3:
            continue
        top, bot = ys[0], ys[-1]
        n = bot - top + 1
        for y in ys:
            t = (y - top) / max(n - 1, 1)
            out[y, x] = K[next(k for th, k in RAT_BANDS if t < th)]
    out[(img == K["4"]) & fur & (out == K["3"])] = K["4"]                      # the fur's own light marks stay a step up
    out[(img == K["2"]) & fur & np.isin(out, [K["4"], K["5"]])] = K["3"]       # its seams stay a step down
    if (img >= 0).any():
        x0, y0, x1, y1 = bbox(img)
        out[(img == K["9"]) & (np.mgrid[0:H, 0:W][0] >= y1 - 2)] = K["8"]       # toes
        if snout:
            for y, x in zip(*np.where(fur)):
                if x <= x0 + 4 and out[y, x] in (K["5"], K["4"]):
                    out[y, x] = K["u"] if out[y, x] == K["5"] else K["v"]
    return out


# ------------------------------------------------------------------ apply to a whole file's tags
def apply(name, tags):
    cfg = SPRITES[name]
    kind = cfg["kind"]
    sizes = field_sizes(tags[0][1][0]) if kind == "field" else None   # from the first tag's first frame (idle)
    out = []
    for tname, frames, ms in tags:
        def one(f, i):
            if kind == "battle":
                ps = mg_poses()[tname]
                return shade_goblin(f, bone_regions(f.shape, dict(ps[min(i, len(ps) - 1)]), cfg["k"]), cfg["cloth"])
            if kind == "field":
                return shade_goblin(f, band_regions(f, *sizes), cfg["cloth"])
            return shade_rat(f, snout=cfg.get("snout", True) and tname not in ("idle_s", "idle_n"))

        f0 = frames[0]
        new = [None] * len(frames)
        d0 = one(f0, 0)
        new[0] = d0
        for i, f in enumerate(frames[1:], 1):
            if np.array_equal(f, f0):
                new[i] = d0.copy()
                continue
            up_ = upper_move(f0, f) if kind == "battle" else None
            if up_ is not None:                                    # carry frame 1's shading; where the outline was
                from heroine import shift_upper                    # redrawn after the move, shade that pixel itself
                same = shift_upper(f0, *up_) == f
                new[i] = np.where(same, shift_upper(d0, *up_), one(f, i))
                continue
            seam = seam_lift(f0, f)
            if seam is not None:
                lifted = d0.copy()
                lifted[:seam] = d0[1:seam + 1]
                new[i] = lifted
                continue
            mv = row_moves(f0, f)
            new[i] = carry(d0, mv) if mv is not None else None
        if any(n is None for n in new[1:]):                        # not "one picture + moves": shade each frame
            new = [d0] + [n if n is not None else one(f, i) for i, (n, f) in enumerate(zip(new[1:], frames[1:]), 1)]
        out.append((tname, new, ms))
    return out


# ------------------------------------------------------------------ all files (each builder reproduces its old file exactly)
def raw_tags():
    import moss_goblin, goblin_variants as GV, vine_slinger as VS, gear_rat as GR, top_field as TF
    bt, ft = moss_goblin.build_tags(), GV.field_tags()
    out = {"moss_goblin": bt, "moss_goblin_field": ft,
           "stander": [(n, GV.stander_battle(n, f), ms) for n, f, ms in bt],
           "stander_field": [(n, GV.stander_field(n, f), ms) for n, f, ms in ft],
           "vine_slinger": VS.build_tags(), "vine_slinger_field": VS.field_tags(),
           "gear_rat": GR.build_tags(), "gear_rat_field": GR.field_tags(), "moss_goblin_top": TF.goblin()}
    for suf, v in (("small", GV.SMALL), ("big", GV.BIG)):
        out[f"moss_goblin_{suf}"] = [(n, GV.battle_variant(n, f, v), ms) for n, f, ms in bt]
        out[f"moss_goblin_{suf}_field"] = [(n, GV.field_variant(n, f, v), ms) for n, f, ms in ft]
    return out


CATEGORY = {"vine_slinger": "ch2", "vine_slinger_field": "ch2", "gear_rat": "ch2", "gear_rat_field": "ch2"}   # preview folders as before


def export_file(name, tags, build=True):
    w, h = tags[0][1][0].shape[1], tags[0][1][0].shape[0]
    a = Asset(f"Assets/Art/Enemies/{name}.aseprite", w, h, ["body"], preview_bg=(214, 204, 228))
    for n, frames, ms in tags:
        a.tag(n, frames, ms)
    export(a, CATEGORY.get(name, "enemies" if w == 64 else "field"), build=build)
    return a


def file_tags(path):
    """an .aseprite file -> [(tag, index frames, [ms, ...])] (for the 'before' of rust_fang)"""
    import verify
    meta, sheet = verify.inspect(path)
    lut = {c: i for i, c in enumerate(px.RGB)}
    fr = []
    for f in meta["frames"]:
        q = f["frame"]
        a = sheet[q["y"]:q["y"] + q["h"], q["x"]:q["x"] + q["w"]]
        img = np.full(a.shape[:2], T, np.int16)
        for y, x in zip(*np.nonzero(a[..., 3] > 0)):
            img[y, x] = lut[tuple(int(v) for v in a[y, x, :3])]
        fr.append((img, f["duration"]))
    return [(t["name"], [fr[i][0] for i in range(t["from"], t["to"] + 1)], [fr[i][1] for i in range(t["from"], t["to"] + 1)])
            for t in meta["meta"]["frameTags"]]


if __name__ == "__main__":
    build = "--no-build" not in sys.argv
    raw = raw_tags()
    done = {n: apply(n, t) for n, t in raw.items()}
    import rust_fang
    before = os.path.join(px.ROOT, "Backups", "enemy_value_before_20261130", "rust_fang.aseprite")
    if os.path.exists(before):
        raw["rust_fang"] = file_tags(before)
        done["rust_fang"] = rust_fang.build_tags()                 # its pass is in its own ramps
    if build:
        for n, t in done.items():
            if n == "rust_fang":
                rust_fang.main(True)
            else:
                export_file(n, t)
            print("built", n)
    import enemy_value_sheets as S
    S.sheets(raw, done)
