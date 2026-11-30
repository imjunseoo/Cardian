"""Heroine — Assets/Art/Characters/heroine.aseprite (64x48, feet bottom-centre, facing right).
Look = PixelLab c06 (navy). Motion = PixelLab animate_with_skeleton_v3 from our keyframes
(heroine_poses*.py), imported without redraw (pl_import), plus hand work:
- breathing loops (idle, stance) and the clash tremble are pixel shifts of one key frame,
  so loops never flicker;
- blades hidden by the AI in wind-up frames are drawn back in.
Run: python ArtSource/src/characters/heroine.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from px import *
from pl_import import load_dir
from heroine_base import base64x48

ANIM = os.path.join(ROOT, "ArtSource", "pixellab", "heroine", "anim")
BASE = base64x48()
ALLOWED = used_keys(BASE) + "h"  # keep the gold pin available


def job(name):
    return load_dir(os.path.join(ANIM, name), ALLOWED)


# ------------------------------------------------------------------ hand tools
def shift_upper(img, cut_y, dx=0, dy=0, x0=0, x1=64):
    """move every opaque pixel with y <= cut_y (and x0 <= x < x1) by (dx, dy); lower rows stay."""
    out = img.copy()
    sel = np.zeros_like(img, bool)
    sel[: cut_y + 1, x0:x1] = img[: cut_y + 1, x0:x1] >= 0
    ys, xs = np.where(sel)
    vals = img[ys, xs]
    out[ys, xs] = T
    ny, nx = ys + dy, xs + dx
    ok = (ny >= 0) & (ny < img.shape[0]) & (nx >= 0) & (nx < img.shape[1])
    out[ny[ok], nx[ok]] = vals[ok]
    return out


def shift_region(img, x0, y0, x1, y1, dx, dy):
    """sway: paste the box's opaque pixels again shifted by (dx,dy) WITHOUT clearing the source,
    so the part stretches by 1px instead of tearing a gap at the box edge (stance bug 2026-11-24:
    a cut at x=29 opened a 1px see-through line between coat tail and back leg)."""
    out = img.copy()
    sub = img[y0:y1, x0:x1].copy()
    blit(out, sub, x0 + dx, y0 + dy)
    return out


def blade(img, p0, p1, behind=True, tip="4"):
    """draw a 1px silver blade core (e, f near the tip) with a dark rim (1); behind = only into
    transparent pixels (sword behind the body)."""
    lay = blank(*img.shape[::-1])
    pts = []
    x0, y0 = map(int, map(round, p0))
    x1, y1 = map(int, map(round, p1))
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        pts.append((x0, y0))
        if (x0, y0) == (x1, y1):
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy; x0 += sx
        if e2 <= dx:
            err += dx; y0 += sy
    for i, (x, y) in enumerate(pts):
        put(lay, x, y, "f" if i >= len(pts) - 2 else "e")
    lay = outline(lay, "1")
    put(lay, *pts[-1], tip)
    if behind:
        return under(img.copy(), lay, 0, 0)
    return blit(img.copy(), lay, 0, 0)


def blade2(img, p0, p1, behind=False):
    """AI-style 2px blade: light core (e, f near the point) + dark shadow side (1) to the
    right (steep blade) or below (flat blade); point pixel 4."""
    out = img.copy()
    x0, y0 = map(int, map(round, p0))
    x1, y1 = map(int, map(round, p1))
    steep = abs(y1 - y0) >= abs(x1 - x0)
    pts = []
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err = dx + dy
    while True:
        pts.append((x0, y0))
        if (x0, y0) == (x1, y1):
            break
        e2 = 2 * err
        if e2 >= dy:
            err += dy; x0 += sx
        if e2 <= dx:
            err += dx; y0 += sy

    def setp(x, y, k):
        if 0 <= x < out.shape[1] and 0 <= y < out.shape[0] and (not behind or out[y, x] < 0):
            out[y, x] = K[k]
    for i, (x, y) in enumerate(pts[:-1]):
        setp(x + 1, y, "1") if steep else setp(x, y + 1, "1")
        setp(x, y, "f" if i >= len(pts) - 3 else "e")
    setp(*pts[-1], "4")
    return out


# ------------------------------------------------------------------ tags
def stance():
    # 4 x 150 loop: breathe = upper body 1px down on 3-4, coat tail sways back 1px
    a = BASE
    b = shift_region(a, 0, 38, 30, 48, -1, 0)
    c = shift_upper(a, 37, 0, 1)
    d = shift_region(c, 0, 38, 30, 48, -1, 0)
    return [a, b, c, d], 150


def breathe(key, cut_y, offs):
    return [shift_upper(key, cut_y, 0, o) if o else key.copy() for o in offs]


def recolor_box(img, x0, y0, x1, y1, mapping):
    out = img.copy()
    sub = out[y0:y1, x0:x1]
    out[y0:y1, x0:x1] = recolor(sub, mapping)
    return out


def core_tags():
    lo = job("lower_v1")
    pc = job("parry_clash_v1")
    ch = job("counter_hurt_v1")
    sl = job("slash_v1")
    idle_key = lo[3]
    tags = []
    # idle 6 x 120 loop: relaxed key, breathing (upper body 1px down on 3-5)
    tags.append(("idle", breathe(idle_key, 37, [0, 0, 1, 1, 1, 0]), 120))
    # ready 4 x 90: relaxed -> stance (raise the sword, coat flares out)
    tags.append(("ready", [lo[2], lo[1], lo[0], BASE.copy()], 90))
    st, ms = stance()
    tags.append(("stance", st, ms))
    # slash 8 x 60, impact = 4th. blades the AI hid in the wind-up are drawn back in
    s = [f.copy() for f in sl]
    s[0] = blade2(s[0], (37, 28), (38, 19))  # raised beside the head; s[1]: hidden behind it
    tags.append(("slash", s, 60))
    # parry 4 x 50 -> clash. v2 (FX session 2026-11-24): catch the goblin's LOW smash front-low
    # (frame 2 blade tip ~ (+14,+12) from the feet), dip, then drive up into the clash
    tags.append(("parry", [clean_blobs(f) for f in job("parry_low_v1")], 50))
    # clash 4 x 80 loop: one key, upper body strains in a 1px circle
    k = pc[4]
    tags.append(("clash", [k, shift_upper(k, 41, 1, 0), shift_upper(k, 41, 1, 1), shift_upper(k, 41, 0, 1)], 80))
    # clash_push 3 x 50: push, come back, clash key
    tags.append(("clash_push", [pc[5], pc[6], k.copy()], 50))
    # counter 8 x 50, impact = 4th
    c = [f.copy() for f in ch[0:8]]
    c[0] = recolor_box(c[0], 26, 39, 34, 40, {"3": "d", "4": "e"})
    c[4] = blade2(c[4], (43, 36), (46, 27))
    c[5] = blade2(c[5], (41, 37), (46, 30))
    tags.append(("counter", c, 50))
    # hurt 4 x 70
    tags.append(("hurt", ch[8:12], 70))
    return tags


def clean_blobs(img, gap=2):
    """drop opaque blobs (8-connected) that sit more than `gap` px away from the main body —
    AI stray bits (a floating chain, a detached blade chip)."""
    from collections import deque
    H_, W_ = img.shape
    lab = np.zeros(img.shape, int)
    comps = []
    for y in range(H_):
        for x in range(W_):
            if img[y, x] >= 0 and not lab[y, x]:
                q = deque([(y, x)]); lab[y, x] = len(comps) + 1; pts = []
                while q:
                    cy, cx = q.popleft(); pts.append((cy, cx))
                    for dy in (-1, 0, 1):
                        for dx in (-1, 0, 1):
                            ny, nx = cy + dy, cx + dx
                            if 0 <= ny < H_ and 0 <= nx < W_ and img[ny, nx] >= 0 and not lab[ny, nx]:
                                lab[ny, nx] = len(comps) + 1; q.append((ny, nx))
                comps.append(pts)
    if len(comps) <= 1:
        return img.copy()
    main = max(range(len(comps)), key=lambda i: len(comps[i]))
    m = lab == main + 1
    grow = m.copy()
    for _ in range(gap):
        g = grow.copy()
        g[1:] |= grow[:-1]; g[:-1] |= grow[1:]; g[:, 1:] |= grow[:, :-1]; g[:, :-1] |= grow[:, 1:]
        grow = g
    out = img.copy()
    for i, pts in enumerate(comps):
        if i != main and not any(grow[y, x] for y, x in pts):
            for y, x in pts:
                out[y, x] = T
    return out


def more_tags():
    lo = job("lower_v1")
    wk = [clean_blobs(f) for f in job("walk_in_v1")]
    ct = [clean_blobs(f) for f in job("chain_thrust_v1")]
    bg = [clean_blobs(f) for f in job("buff_guard_v1")]
    pv = [clean_blobs(f) for f in job("potion_victory_v1")]
    de = [clean_blobs(f) for f in job("death_v1")]
    tags = []
    # walk_in 8 x 90 loop (movement by code)
    tags.append(("walk_in", wk, 90))
    # chain_thrust 8 x 60, impact = 5th (the chain itself is FX: fx_chain)
    ct[3] = ct[3].copy(); ct[3][23:31, 45:] = T  # AI drew a floating chain; the chain is FX
    tags.append(("chain_thrust", ct, 60))
    # chain_pull 3 x 80 loop (main session 2026-11-24, user: the chain flies out first, catches the
    # enemy, then she is pulled along it): flying pose between chain_thrust 2 (throw) and 5 (thrust).
    # Back hand stretched forward on the chain at ~(+14..15, +17..18) from the feet, feet 3 px up.
    tags.append(("chain_pull", [clean_blobs(f) for f in job("chain_pull_v1")], 80))
    # arcane v2 (main 2026-11-24, user: strong cards get their own motion): arcane_charge + arcane_slash
    tags += arcane_tags()
    # buff 6 x 80, guard 4 x 80 (hold the last frame)
    tags.append(("buff", bg[0:6], 80))
    tags.append(("guard", bg[6:10], 80))
    # potion 6 x 90 (brown vial to the mouth on 2-4)
    tags.append(("potion", pv[0:6], 90))
    # death 8 x 100, hold the last (AI frame 8 lost the body -> frame 7 held)
    tags.append(("death", de[0:7] + [de[6].copy()], 100))
    # victory 6 x 120: flick, snap, blade upright (held), lower -> ends on the idle pose
    tags.append(("victory", [pv[6], pv[7], pv[8], shift_upper(pv[8], 37, 0, 1), lo[2], lo[3]], 120))
    return tags


def clear_box(img, x0, y0, x1, y1):
    out = img.copy()
    out[y0:y1, x0:x1] = T
    return out


# release frame of arcane_slash: tip of the redrawn blade (canvas) -> from the feet (+25, +12)
ARCANE_RELEASE_TIP = (57, 35)


def level_blade(img, x0, x1, y):
    """level blade pointing right, hilt x0 .. point x1 on row y: light core (e, f near the point)
    over a silver1 shade row, ink outline above and below — 2 px blade like the AI ones."""
    out = img.copy()
    for x in range(x0, x1 - 1):
        put(out, x, y - 1, "1")
        put(out, x, y, "f" if x >= x1 - 3 else "e")
        put(out, x, y + 1, "d")
        put(out, x, y + 2, "1")
    put(out, x1 - 1, y, "f"); put(out, x1 - 1, y + 1, "1"); put(out, x1 - 1, y - 1, "1")
    put(out, x1, y, "1")
    return out


def arcane_tags():
    """arcane_charge 4 x 90 loop + arcane_slash 9 x 60, release (crescent wave) = 4th.
    In place: low crouch with the sword pulled back behind the waist -> step deep, big horizontal
    sweep -> arm fully forward (release) -> hold 2 -> recover. Hand work on the AI frames:
    - charge / drag: the AI hid the blade behind the body -> drawn back in (behind the coat);
    - release: the AI added a lavender swing trail behind her back (FX draws the arc) -> cleared,
      the stubby forward blade redrawn full length; the 2 hold frames are the release frame
      (hold 2 sinks 1 px), so the pose cannot jitter;
    - recover: lavender trail tips on the coat cleared."""
    av = [clean_blobs(f) for f in job("arcane_v2")]
    # charge loop = AI 2,3,4,3 (ping-pong; AI 1 sat 1 px higher with another coat -> popped in the loop)
    charge = [blade2(av[i], (28, 37), (20, 34), behind=True) for i in (1, 2, 3, 2)]
    s1 = av[4]                                        # blade already drawn across the coat
    s2 = blade2(av[5], (26, 37), (18, 36))            # blade trailing behind at the hip
    s3 = av[6]                                        # whip-round: blade turned edge-on (unseen)
    r = clear_box(av[7], 0, 30, 26, 38)               # swing trail behind the back
    put(r, 25, 34, "0")                               # outline the back hand
    for x in (30, 31, 32):
        put(r, x, 38, "a")                            # AI 1px slit between torso and coat tail
    r = clear_box(r, 48, 30, 64, 38)                  # stubby AI blade
    put(r, 47, 36, "0")                               # AI blade chip under the hand
    put(r, 48, 35, "t"); put(r, 48, 34, "0"); put(r, 48, 36, "0")   # sword hand
    r = level_blade(r, 49, ARCANE_RELEASE_TIP[0], ARCANE_RELEASE_TIP[1])
    hold2 = shift_upper(r, 41, 0, 1)
    s7 = av[10].copy()
    box = s7[36:40, 0:24]
    box[box == K["4"]] = T                            # trail tips on the coat
    slash = [s1, s2, s3, r, r.copy(), hold2, s7, av[11], av[12]]
    return [("arcane_charge", charge, 90), ("arcane_slash", slash, 60)]


ORDER = ["idle", "walk_in", "ready", "stance", "slash", "chain_thrust", "chain_pull", "arcane_charge", "arcane_slash", "buff", "guard",
         "potion", "parry", "deflect", "deflect_2", "clash", "clash_push", "counter", "hurt", "death", "victory",
         # card core motions (초기 제작 세션 → incoming, user-approved 2026-11-30; main's battle code uses these names/frames)
         "flash_cut", "crush", "mana_burst", "star_cleave", "chain_frenzy", "throw"]

# New tags drawn by the "도트 초기 제작" session (2026-11-26 split of work) come in as frames, never as edits of
# the .aseprite (this script rebuilds the whole file): ArtSource/incoming/heroine/<tag>/f1.png, f2.png, ...
# (64x48, Cardian palette, feet = bottom centre (32, 47), facing right) + ms.txt (one number: ms per frame)
# or ms_frames.txt (one ms per frame, wins).
# First: `deflect` (FX session 2026-11-26: parrying a thrown stone, 5 x 60), `deflect_2` (two stones in a row,
# 7 x 60, hit frames 3 and 5). A tag that is not in ORDER is ignored — add new names to ORDER.
INCOMING = os.path.join(ROOT, "ArtSource", "incoming", "heroine")


def incoming_tags():
    import glob
    from PIL import Image
    from pl_import import to_index
    out = []
    if not os.path.isdir(INCOMING):
        return out
    for d in sorted(os.listdir(INCOMING)):
        files = sorted(glob.glob(os.path.join(INCOMING, d, "f*.png")), key=lambda p: int(os.path.basename(p)[1:-4]))
        if not files:
            continue
        frames = [to_index(Image.open(p)) for p in files]
        assert all(f.shape == (48, 64) for f in frames), (d, [f.shape for f in frames])
        msf = os.path.join(INCOMING, d, "ms.txt")
        ms = int(open(msf).read().strip()) if os.path.exists(msf) else 60
        mff = os.path.join(INCOMING, d, "ms_frames.txt")          # optional: one ms per frame (wins over ms.txt)
        if os.path.exists(mff):
            ms = [int(v) for v in open(mff).read().split()]
            assert len(ms) == len(frames), (d, len(ms), len(frames))
        out.append((d, frames, ms))
    return out


def build_tags(outline=True):
    from outline_fix import unify_outline
    d = {n: (f, ms) for n, f, ms in core_tags() + more_tags() + incoming_tags()}
    out = [(n, d[n][0], d[n][1]) for n in ORDER if n in d]
    if outline:  # one outer outline colour (ink 0) on every frame, same as the goblin and UI frames
        out = [(n, [unify_outline(f) for f in fr], ms) for n, fr, ms in out]
    return out


def main(build=True):
    a = Asset("Assets/Art/Characters/heroine.aseprite", 64, 48, ["body"],
              preview_bg=(214, 204, 228))
    for name, frames, ms in build_tags():
        a.tag(name, frames, ms)
    export(a, "characters", build=build)
    print("tags:", [t[0] for t in a.tags], "frames:", len(a.frames))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
