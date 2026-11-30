"""Vine slinger goblin (chapter 2, request A1) — first pass.
  Assets/Art/Enemies/vine_slinger.aseprite        64x48, feet bottom centre, faces LEFT, the moss goblin's 10 tags
  Assets/Art/Enemies/vine_slinger_field.aseprite  32x32, idle / walk_in / idle_s / idle_e / idle_n
Same tribe and build as the moss goblin, so the BODY is the moss goblin's finished frames with the club taken
out of the hand (holes closed, outline redrawn); new parts drawn here: a vine sling (cord + leather cradle),
a stone bag on the belt, and dull eyes (no cyan light: "눈에 알아보는 빛이 없다").
attack = a THROW: 1-3 whirl the sling overhead, 4 whip forward, 5 = release (impact frame, the cradle is
open and empty: the stone itself is FX), 6-7 follow through, 8 = stance.
Run: python ArtSource/src/ch2/vine_slinger.py [--no-build] [--debug]"""
from ch2_kit import *
import moss_goblin
from moss_goblin import job, BASE, CUT, ORDER
from heroine import shift_upper, breathe
from outline_fix import unify_outline

RUST = [K["i"], K["j"]]
BRASS = [K["g"], K["h"]]
DULL = {"A": "3", "B": "4", "C": "5",
        "y": "k", "z": "l"}                      # + the moss tufts become red ivy (tells it from the moss goblin)          # goggle lens / eye light -> dead lavender grey


INKISH = [K[k] for k in "012v"]


def erode(m, n=1, diag=False):
    return ~dilate(~m, n, diag)


def strip_club(f, rust_min=8):
    """-> (body without the club, hand point (x, y) or None)"""
    rust = np.isin(f, RUST)
    comps = [c for c in components(rust) if c.sum() >= rust_min]
    if not comps:
        return f.copy(), None
    core = comps[0].copy()
    for c in comps[1:]:
        if (c & dilate(core, 3)).any():
            core |= c
    opaque = f >= 0
    inkish = np.isin(f, INKISH)
    thin = opaque & ~dilate(erode(opaque, 2), 2)
    brass = np.isin(f, BRASS)
    hilt = brass & dilate(core, 2)
    near = dilate(core, 2)
    gone = core | hilt | (thin & near) | (rust & near)
    body_col = opaque & ~inkish & ~gone
    for _ in range(6):                                  # ink left hanging on removed pixels only
        keep = opaque & ~gone
        hang = inkish & keep & dilate(gone, 1, diag=False) & ~dilate(body_col, 1, diag=False)
        if not hang.any():
            break
        gone |= hang
    out = f.copy()
    out[gone] = T
    H, W = f.shape
    left = out >= 0
    for y, x in zip(*np.where(gone)):
        def hit(dy, dx, n=4):
            for k in range(1, n + 1):
                yy, xx = y + dy * k, x + dx * k
                if 0 <= yy < H and 0 <= xx < W and body_col[yy, xx]:
                    return True
            return False
        l, r, u, d = hit(0, -1), hit(0, 1), hit(-1, 0), hit(1, 0)
        if (l and r and (u or d)) or (u and d and (l or r)):
            for rad in range(1, 7):
                ys, xs = np.mgrid[max(0, y - rad):min(H, y + rad + 1), max(0, x - rad):min(W, x + rad + 1)]
                cand = body_col[ys, xs]
                if cand.any():
                    dd = np.where(cand, (ys - y) ** 2 + (xs - x) ** 2, 9999)
                    i = np.unravel_index(dd.argmin(), dd.shape)
                    out[y, x] = f[ys[i], xs[i]]
                    break
    comps2 = components(out >= 0)                       # anything no longer attached to the body goes
    for c in comps2[1:]:
        out[c] = T
    out = close_outline(out)
    by, bx = np.where(body_col)
    if hilt.sum() >= 2:
        hy, hx = np.where(hilt)
        hand = (float(hx.mean()), float(hy.mean()))
    else:
        cy, cx = np.where(core)
        d = (cy - by.mean()) ** 2 + (cx - bx.mean()) ** 2
        i = d.argmin()
        hand = (float(cx[i]), float(cy[i]))
    return out, hand


def dull(f):
    return recolor(f, DULL)


# ------------------------------------------------------------------ the sling
def sling(img, hand, ang, length=9, loaded=True, bend=0.0, behind=False):
    """vine cord from the hand, `ang` degrees (0 = right, 90 = down, screen coords), slightly bent,
    with the leather cradle at the end. loaded = a bulging cradle; else an open flap (stone gone)."""
    lay = blank(img.shape[1], img.shape[0])
    hx, hy = hand
    a = math.radians(ang)
    ex, ey = hx + math.cos(a) * length, hy + math.sin(a) * length
    # quadratic bend: control point pushed sideways
    mx, my = (hx + ex) / 2 - math.sin(a) * bend, (hy + ey) / 2 + math.cos(a) * bend
    pts = []
    n = int(length * 3)
    for i in range(n + 1):
        t = i / n
        x = (1 - t) ** 2 * hx + 2 * (1 - t) * t * mx + t * t * ex
        y = (1 - t) ** 2 * hy + 2 * (1 - t) * t * my + t * t * ey
        p = (int(round(x)), int(round(y)))
        if not pts or pts[-1] != p:
            pts.append(p)
    for i, (x, y) in enumerate(pts):
        put(lay, x, y, "l" if i % 4 == 2 else "z")      # vine cord with a red ivy leaf every 4th pixel
    x, y = pts[-1]
    if loaded:      # leather cradle holding a stone (the FLYING stone is FX; this one just sits in the sling)
        pat = [".00.", "0650", "0j40", ".00."]
        for dy, row in enumerate(pat):
            for dx, ch in enumerate(row):
                if ch != ".":
                    put(lay, x - 1 + dx, y - 1 + dy, ch)
    else:           # open, empty cradle: two loose leather ends
        sx = 1 if math.cos(a) >= 0 else -1
        put(lay, x, y, "j"); put(lay, x + sx, y - 1, "i"); put(lay, x + sx, y + 1, "i")
    out = img.copy()
    (under if behind else blit)(out, lay, 0, 0)
    return out


def bag(img, at):
    """stone bag on the belt: 4x4 grey sack"""
    x, y = (int(round(v)) for v in at)
    out = img.copy()
    pat = [".00.", "0540", "0430", ".00."]
    for dy, row in enumerate(pat):
        for dx, ch in enumerate(row):
            if ch != ".":
                put(out, x + dx, y + dy, ch)
    return out


def belt_point(f):
    """the belt buckle: lowest brass / tan pixel of the stripped body below the head"""
    m = np.isin(f, BRASS + [K["t"]])
    ys, xs = np.where(m)
    if not len(ys):
        return None
    top = np.where((f >= 0).any(1))[0].min()
    sel = ys > top + 12
    if not sel.any():
        return None
    y = ys[sel].max()
    return float(xs[sel][ys[sel] == y].mean()), float(y)


def raw_frames():
    lw, at, cs, de = job("lower_walk_v1"), job("attack_v1"), job("clash_set_v1"), job("death_v1")
    at[3] = at[3].copy(); at[3][21:29, 8:21] = T
    return lw, at, cs, de


_CACHE = {}


def body(f):
    """stripped + dull-eyed body, hand start point (on the arm end), belt point"""
    key = f.tobytes()
    if key not in _CACHE:
        g, hand = strip_club(f)
        g = dull(g)
        if hand is not None:
            col = (g >= 0) & ~np.isin(g, INKISH)
            ys, xs = np.where(col)
            i = ((ys - hand[1]) ** 2 + (xs - hand[0]) ** 2).argmin()
            hx, hy = float(xs[i]), float(ys[i])
            d = math.hypot(hand[0] - hx, hand[1] - hy) or 1.0
            hand = (hx + (hand[0] - hx) / d, hy + (hand[1] - hy) / d)
        _CACHE[key] = (g, hand, belt_point(g))
    g, hand, bp = _CACHE[key]
    return g.copy(), hand, bp


def fist(img, at):
    x, y = (int(round(v)) for v in at)
    out = img.copy()
    for dx in (-1, 0, 1, 2):
        for dy in (-1, 0, 1, 2):
            if (dx in (-1, 2)) and (dy in (-1, 2)):
                continue
            edge = dx in (-1, 2) or dy in (-1, 2)
            if edge:
                if get(out, x + dx, y + dy) == ".":
                    put(out, x + dx, y + dy, "0")
            else:
                put(out, x + dx, y + dy, "q" if (dx, dy) != (1, 1) else "p")
    return out


def pose(f, ang, length=8, loaded=True, bend=0.0, behind=False, with_bag=True, hand=None, ground=False):
    g, h, bp = body(f)
    h = hand or h
    if with_bag and bp is not None:
        g = bag(g, (bp[0] + 2, bp[1] - 2))
    if h is None:
        return g
    if ground:
        h = (h[0], min(h[1], 45))
    g = sling(g, h, ang, length, loaded, bend, behind)
    if not ground:
        g = fist(g, (h[0] - 0.5, h[1] - 0.5))
    return g


def build_tags():
    lw, at, cs, de = raw_frames()
    TG = {}
    TG["idle"] = (breathe(pose(lw[3], 90, 9), CUT, [0, 0, 1, 1, 1, 0]), 130)
    TG["walk_in"] = ([pose(f, a, 8, bend=b) for f, a, b in zip(lw[4:10], (84, 90, 97, 90, 84, 90),
                                                                (1, 0, -1, 0, 1, 0))], 100)
    st = pose(BASE, 90, 8)
    TG["ready"] = ([pose(lw[2], 100, 8), pose(lw[1], 125, 8, bend=1), pose(lw[0], 150, 7, bend=1), st.copy()], 90)
    TG["stance"] = (breathe(st, CUT, [0, 0, 1, 1]), 150)
    # attack = throw. 1-3 whirl (the sling turns round the hand), 4 whip, 5 RELEASE, 6-7 follow through, 8 stance
    up = cs[0]                                       # arm raised in front (the clash body) = the whirl pose
    TG["attack"] = ([pose(shift_upper(up, 41, 1, 0), 300, 10, bend=-2), pose(up, 185, 10, bend=-2),
                     pose(shift_upper(up, 41, 0, 1), 70, 10, bend=-2),
                     pose(at[3], 325, 10, bend=-2), pose(at[4], 188, 10, loaded=False, bend=1),
                     pose(at[5], 140, 9, loaded=False, bend=1.5), pose(at[6], 100, 8, loaded=False),
                     st.copy()], 70)
    k = pose(cs[0], 90, 8)
    TG["clash"] = ([k, shift_upper(k, 41, -1, 0), shift_upper(k, 41, -1, 1), shift_upper(k, 41, 0, 1)], 80)
    TG["clash_push"] = ([pose(cs[1], 70, 8, bend=-1), pose(cs[2], 100, 8, bend=1), k.copy()], 50)
    TG["stagger"] = ([pose(cs[3], 330, 8, bend=-1), pose(cs[4], 140, 8, bend=1), pose(cs[5], 110, 8),
                      pose(cs[6], 90, 7)], 80)
    TG["hurt"] = ([pose(cs[7], 150, 8, bend=-1), pose(cs[8], 125, 8), pose(cs[9], 100, 8), pose(cs[10], 90, 7)], 70)
    d = [pose(de[0], 70, 8, bend=1), pose(de[1], 130, 8), pose(de[2], 165, 8, ground=True)]
    d += [pose(f, 180, 8, ground=True) for f in de[3:7]]
    TG["death"] = (d + [d[-1].copy()], 90)
    return [(n, [fill_slits(unify_outline(f)) for f in TG[n][0]], TG[n][1]) for n in ORDER]


def field_pose(f, ang=90, length=5, bend=0.0):
    g, h, _ = body(f)
    if h is None:
        return g
    g = sling(g, h, ang, length, True, bend)
    return g


def field_tags():
    import field_chars
    out = []
    for name, frames, ms in field_chars.goblin():
        if name.startswith("idle"):
            fr = field_chars.breathe(field_pose(frames[0]))
        else:
            fr = [field_pose(f, a, 5, b) for f, a, b in zip(frames, (84, 90, 97, 90, 84, 90), (1, 0, -1, 0, 1, 0))]
        out.append((name, [fill_slits(unify_outline(f)) for f in fr], ms))
    return out


def main(build=True):
    from enemy_value import apply as value_pass          # value pass (2026-11-30): head / body lighter, legs darker
    a = Asset("Assets/Art/Enemies/vine_slinger.aseprite", 64, 48, ["body"], preview_bg=BG)
    for name, frames, ms in value_pass("vine_slinger", build_tags()):
        a.tag(name, frames, ms)
    export(a, "ch2", build=build)
    print(a.name, [t[0] for t in a.tags], len(a.frames), "frames")
    b = Asset("Assets/Art/Enemies/vine_slinger_field.aseprite", 32, 32, ["body"], preview_bg=BG)
    for name, frames, ms in value_pass("vine_slinger_field", field_tags()):
        b.tag(name, frames, ms)
    export(b, "ch2", build=build)
    print(b.name, [t[0] for t in b.tags], len(b.frames), "frames")
    return a, b


if __name__ == "__main__" and "--debug" not in sys.argv:
    main("--no-build" not in sys.argv)

if __name__ == "__main__" and "--debug" in sys.argv:
    lw, at, cs, de = raw_frames()
    rows = []
    for name, fr in (("lw", lw[:6]), ("lw2", lw[6:10]+[BASE]), ("at", at[:6]), ("at2", at[6:8]+cs[:4]), ("cs", cs[4:10]), ("de", cs[10:11]+de[:5])):
        outs = []
        for f in fr:
            g, hand = strip_club(f)
            g = dull(g)
            if hand:
                put(g, int(round(hand[0])), int(round(hand[1])), "l")
            bp = belt_point(g)
            if bp:
                put(g, int(round(bp[0])), int(round(bp[1])), "W")
            outs.append(g)
        rows.append((name, outs))
    print(crop_sheet(rows, os.path.join(PREV, "_dbg_slinger_strip.png"), (0, 14, 64, 48), s=4, cols=6))
