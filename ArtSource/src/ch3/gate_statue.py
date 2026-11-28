"""3장 보스 「문지기 석상」 enemy_gate_statue — 검수용 초안 (2026-11-28, 사용자 via 메인: "석상 다듬게 해서 나한테 보고").
게임에는 넣지 않음: ArtSource/ch3/gate_statue.aseprite + ArtSource/previews/ch3/gate_statue_*.png

Base: PixLeroy "Pixel Traps - Pixel Knight" (Trap_SwordsmannTrap_Ambient.png, 14 frames 128x128 in one row:
idle -> raise -> crescent slash -> return). Free for commercial use, no redistribution of the raw asset, credit
optional (ArtSource/third_party/pixleroy_knight/LICENSE_NOTE.txt). The raw sheet is only read here.

What changes (설정 07_ch3_script 11-4 · 14-1)
  - flipped to face LEFT (enemy), feet = bottom centre of a 112x80 canvas (x 56, last row 79), 1x scale
    (standing height 63 with the sword up = about twice Riet).
  - the source's 7 dark greys -> our stone ramp (1 outline, 2 dark, 4 mid, 5 lit, 6 top light), light from the
    top left after the flip; the red eye glow and the visor slit go (faceless: a faint worn groove only).
  - old stone: moss on the helmet, shoulders and the leg block, a few hanging strands; roots of the red tree
    (rust-brown bark) wound up the leg block from the floor; cracks for the trials.
  - tags: idle, wake, attack, clash, bounce, trial (+ trial_2, trial_3), burst (frames / ms in build_tags).
    11-28 검수: kneel -> burst (breaks apart, FX fx_statue_burst over it from BREAK_AT), roots brown and thick,
    clash leans in harder.
Run: python ArtSource/src/ch3/gate_statue.py [--no-build]"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *

SRC = os.path.join(ROOT, "ArtSource", "third_party", "pixleroy_knight", "src", "PixLeroy-PixelTraps-Pixel Knight",
                   "Trap_SwordsmannTrap_Ambient.png")
OUT = "ArtSource/ch3/gate_statue.aseprite"
PREV = os.path.join(ROOT, "ArtSource", "previews", "ch3")
W, H = 112, 80
# source coords -> canvas: the leg block is x 41..52, its last row 94 (feet). After the flip it sits at x 50..61.
FOOT_X, FOOT_Y = 46.5, 94
OX = int(round(FOOT_X - (W / 2 - 0.5)))     # source x of canvas column 0 BEFORE the flip (mirrored later)
OY = FOOT_Y - (H - 1)

# the source's colours: 0..6 dark -> light (6 only on the sword and the slash), red = the eye glow
GREYS = {"#0f1110": 0, "#1d2125": 1, "#2b3133": 2, "#313a3b": 3, "#363f41": 4, "#3e4b4a": 5, "#404a4c": 6}
TO_KEY = {0: "1", 1: "2", 2: "3", 3: "4", 4: "5", 5: "5", 6: "6"}
EYE = 9                                        # any red pixel


def load():
    a = np.array(Image.open(SRC).convert("RGBA"))
    frames = []
    for f in range(a.shape[1] // 128):
        fr = a[:, f * 128:(f + 1) * 128]
        g = np.full((128, 128), -1, np.int16)
        for y, x in zip(*np.nonzero(fr[..., 3] > 0)):
            h = "#%02x%02x%02x" % tuple(int(v) for v in fr[y, x, :3])
            g[y, x] = GREYS.get(h, EYE)
        frames.append(g)
    return frames


# ------------------------------------------------------------------ helmet (for the face fix and the overlays)
def helmet_at(g):
    """top-left of the helmet: frame 0's helmet rows 52..58, x 41..48 matched within +-6 px."""
    ref = load_ref()
    best, at = -1, (0, 0)
    for dy in range(-8, 8):
        for dx in range(-6, 7):
            win = g[52 + dy:59 + dy, 41 + dx:49 + dx]
            s = int((win == ref).sum())
            if s > best:
                best, at = s, (dx, dy)
    return at


_REF = []


def load_ref():
    if not _REF:
        _REF.append(load()[0][52:59, 41:49].copy())
    return _REF[0]


def faceless(g):
    """the visor slit (row 59 of frame 0's helmet, from x 46) becomes a faint groove; red glow -> helmet stone."""
    dx, dy = helmet_at(g)
    y, x = 59 + dy, 46 + dx
    run = []
    while x < 128 and g[y, x] in (0, EYE):
        run.append(x)
        x += 1
    for xx in run[:-1]:                         # the last one is the outline (or the sword's edge)
        g[y, xx] = 3                            # -> "4", one step under the lit helmet
    g[g == EYE] = 5
    return g


# ------------------------------------------------------------------ to our palette + light
def keyed(g):
    img = np.full(g.shape, T, np.int16)
    for v, k in TO_KEY.items():
        img[g == v] = K[k]
    # top light: lit body stone (source 5) under an outline / empty pixel -> "6"
    lit = (g == 5)
    up = np.zeros_like(lit)
    up[1:] = (g[:-1] <= 0)
    img[lit & up] = K["6"]
    return img


def to_canvas(img):
    """source-oriented 128x128 -> our canvas (crop around the feet, then mirror to face left)."""
    out = blank(W, H)
    for y in range(H):
        for x in range(W):
            sy, sx = y + OY, x + OX
            if 0 <= sy < 128 and 0 <= sx < 128:
                out[y, x] = img[sy, sx]
    return fliph(out)


def bow(g, n):
    """the head sinks n px between the shoulders (source coords: the helmet left of the sword column, x 41..48)."""
    if n <= 0:
        return g
    out = g.copy()
    dx, dy = helmet_at(g)
    y0, y1, x0, x1 = 52 + dy, 62 + dy, 41 + dx, 53 + dx
    for c in range(x0, x1):                     # stop before a sword held in front of the face (frame 0)
        if np.isin(g[y0:y1, c], (2, 4, 6)).any():
            x1 = c - 1
            break
    blk = g[y0:y1, x0:x1].copy()
    out[y0:y1, x0:x1][blk >= 0] = -1
    tgt = out[y0 + n:y1 + n, x0:x1]
    tgt[blk >= 0] = blk[blk >= 0]
    return out


# ------------------------------------------------------------------ canvas-space parts (x 0..111, y 0..79, faces left)
LEGS = (50, 66, 62, 80)                         # the leg block x0, y0, x1, y1 (it never moves while standing)
HELM0 = (54, 37)                                # frame 0's helmet reference point in the canvas


def helm_off(g):
    dx, dy = helmet_at(g)
    return -dx, dy                              # source x+ = canvas x- (mirrored)


def pauldron_at(img):
    """the back shoulder: first row (44..56) with a run of >= 4 top-light "6" at x >= 57 -> (x of the run, row)."""
    six = K["6"]
    for y in range(44, 57):
        run = 0
        for x in range(57, W):
            run = run + 1 if img[y, x] == six else 0
            if run == 4:
                return x - 3, y
    return None


def put_pts(img, pts, ox=0, oy=0, only_on=False):
    for x, y, k in pts:
        X, Y = x + ox, y + oy
        if 0 <= X < W and 0 <= Y < H and (not only_on or img[Y, X] >= 0):
            img[Y, X] = K[k]
    return img


# moss: dark o, moss y, light z (the colonnade's moss), teal p in the shade
HELM_MOSS = [(53, 37, "o"), (54, 37, "y"), (55, 37, "y"), (56, 37, "o"), (54, 36, "y"), (55, 36, "z"), (54, 38, "y"),
             (55, 38, "z"), (56, 38, "y")]                                          # frame-0 coords, + helm_off
PAUL_MOSS = [(0, -1, "o"), (1, -1, "y"), (2, -1, "y"), (3, -1, "o"), (0, 0, "y"), (1, 0, "z"), (2, 0, "z"), (3, 0, "y"),
             (4, 0, "y"), (1, 1, "y"), (2, 1, "y")]                                 # + pauldron_at
STRANDS = [[(3, 9, "y"), (3, 10, "o"), (3, 11, "o"), (5, 9, "o"), (5, 10, "o")],     # idle sway: tips move 1 px
           [(3, 9, "y"), (3, 10, "o"), (4, 11, "o"), (5, 9, "o"), (6, 10, "o")],
           [(3, 9, "y"), (3, 10, "o"), (2, 11, "o"), (5, 9, "o"), (4, 10, "o")]]
LEG_MOSS = [(51, 66, "o"), (52, 66, "y"), (53, 66, "y"), (54, 66, "o"), (51, 67, "y"), (52, 67, "z"), (53, 67, "z"),
            (54, 67, "y"), (55, 67, "y"), (51, 68, "y"), (52, 68, "y"), (51, 69, "p"),
            (59, 73, "o"), (60, 73, "p"), (59, 74, "p"), (60, 74, "o"), (60, 75, "p"), (51, 77, "p"), (51, 78, "o")]


def root_path(pts, top="l", body="k"):
    out = []
    for x, y in pts:
        out += [(x, y, body), (x, y - 1, top)]
    return out


# roots of the red tree, wound up the leg block (11-28 검수: "피 웅덩이처럼 읽힘" -> brown, thick, clearly a root):
# rust-brown bark (j light / i body / v shade, one step darker on the shade side x >= 57, a golden g fleck on knots),
# 4 px where they come out of the floor (a flared foot), 3 px up the block, 2 px at the tip; outlined in the air,
# a dark edge where they lie on the stone. A: out of the floor left of the block, up across the front and round the
# back at the right edge, with a rootlet back down to the floor. B: out of the floor right of the block, up its side.
_A = [(38, 79, 3), (39, 79, 4), (40, 79, 4), (41, 78, 4), (42, 78, 4), (43, 77, 4), (44, 77, 4), (45, 76, 4),
      (46, 76, 4), (47, 75, 4), (48, 75, 4), (49, 74, 4), (50, 74, 3), (51, 73, 3), (52, 73, 3), (53, 72, 3),
      (54, 72, 3), (55, 72, 3), (56, 71, 3), (57, 71, 3), (58, 71, 3), (59, 71, 3), (60, 72, 3), (61, 72, 2)]
_A2 = [(46, 79, 2), (47, 79, 2), (47, 78, 1)]                                    # rootlet
_B = [(74, 79, 3), (73, 79, 4), (72, 78, 4), (71, 78, 4), (70, 77, 4), (69, 77, 4), (68, 76, 3), (67, 76, 3),
      (66, 75, 3), (65, 75, 3), (64, 74, 3), (63, 73, 3), (62, 72, 2), (62, 71, 2)]
STONE_KEYS = {K[k] for k in "23456"}
_SHADE = {"g": "j", "j": "i", "i": "v", "v": "2"}


def _root(path, knots=5):
    out = {}
    for n, (x, y, t) in enumerate(path):
        cols = {4: ["v", "i", "i", "j"], 3: ["v", "i", "j"], 2: ["i", "j"], 1: ["i"]}[t]     # bottom -> top
        if t >= 3 and n % knots == 3:
            cols = cols[:-1] + ["g"]                                              # knot catching the light
        if t >= 3 and n % knots == 1:
            cols = ["v"] + ["v"] + cols[2:]                                       # bark furrow
        for j, c in enumerate(cols):
            out[(x, y - j)] = _SHADE[c] if x >= 57 else c
    return out


ROOT_PX = {**_root(_A), **_root(_A2), **_root(_B)}


def draw_roots(img):
    """the roots over whatever is there: their edge is an outline "1" in the air, a dark "2" on the stone."""
    for (x, y) in ROOT_PX:
        for ox, oy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            X, Y = x + ox, y + oy
            if (X, Y) in ROOT_PX or not (0 <= X < W and 0 <= Y < H):
                continue
            if img[Y, X] < 0:
                img[Y, X] = K["1"]
            elif img[Y, X] in STONE_KEYS and oy >= 0:
                img[Y, X] = K["2"]
    for (x, y), k in ROOT_PX.items():
        img[y, x] = K[k]
    return img


# cracks (one per trial): 1 on the leg block (fixed), 2 on the back shoulder, 3 down the helmet
CRACK1 = [(55, 67), (55, 68), (56, 69), (56, 70), (57, 71), (56, 72), (57, 73), (57, 74)]
CRACK2 = [(1, 1), (2, 2), (2, 3), (3, 4), (3, 5)]                                 # + pauldron_at
CRACK3 = [(56, 38), (57, 39), (57, 40), (56, 41), (56, 42), (57, 43)]              # frame-0 coords + helm_off


def crack_pts(pts, k, ox=0, oy=0):
    """a crack: dark line + its lit far wall one px right (light from the top left)."""
    out = [(x + ox, y + oy, k) for x, y in pts]
    if k == "1":
        on = {(x, y) for x, y in pts}
        out = [(x + 1 + ox, y + oy, "6") for x, y in pts if (x + 1, y) not in on] + out
    return out


def cracks(img, n, ho, pa, flash=0):
    """draw cracks 2..n on the upper body; the newest one (n == flash) shows as a white flash. (1 = leg block.)"""
    for i in range(2, n + 1):
        k = "7" if i == flash else "1"
        if i == 2 and pa:
            put_pts(img, crack_pts(CRACK2, k, pa[0], pa[1]), only_on=True)
        elif i == 3:
            put_pts(img, crack_pts(CRACK3, k, ho[0], ho[1]), only_on=True)
    return img


def split(img):
    x0, y0, x1, y1 = LEGS
    legs, upper = blank(W, H), img.copy()
    legs[y0:y1, x0:x1] = img[y0:y1, x0:x1]
    upper[y0:y1, x0:x1] = T
    return upper, legs


def lean(img, k):
    """the upper body rocks on the leg block: torso, helmet and sword move as one piece (k px; + = back, away from
    Riet), only the waist (rows 58..64) bends — a shear made stair steps in the outline."""
    if not k:
        return img
    out = blank(W, H)
    for y in range(H):
        dx = k if y < 58 else (int(round(k * (65 - y) / 7)) if y < 65 else 0)
        for x in range(W):
            if img[y, x] >= 0 and 0 <= x + dx < W:
                out[y, x + dx] = img[y, x]
    return out


def shift(img, dx, dy):
    out = blank(W, H)
    blit(out, img, dx, dy)
    return out


def dust(img, pts):
    return put_pts(img, pts)


# ------------------------------------------------------------------ one frame
def frame(src, f, bow_n=0, lean_k=0, dxy=(0, 0), n_cracks=0, flash=0, strands=0, extra=(), roots=True):
    g = bow(src[f], bow_n)
    ho = helm_off(g)
    img = to_canvas(keyed(faceless(g.copy())))
    upper, legs = split(img)
    pa = pauldron_at(upper)
    put_pts(upper, HELM_MOSS, ho[0], ho[1])
    if pa:
        put_pts(upper, PAUL_MOSS, pa[0], pa[1], only_on=True)
        put_pts(upper, STRANDS[strands], pa[0], pa[1])
    cracks(upper, n_cracks, ho, pa, flash)       # crack 1 is on the legs (drawn below)
    upper = shift(lean(upper, lean_k), *dxy)
    out = blank(W, H)
    blit(out, legs, 0, 0)
    put_pts(out, LEG_MOSS, only_on=True)
    if n_cracks >= 1:
        put_pts(out, crack_pts(CRACK1, "7" if flash == 1 else "1"), only_on=True)
    if roots:
        draw_roots(out)
    blit(out, upper, 0, 0)
    for pts in extra:
        dust(out, pts)
    return out


# dust / debris (canvas coords): stone powder 5 / 6 / 4
HIT = (44, 52)                                  # where a card hits the statue's front (chest / arms)


def burst(t, n=7, seed=3):
    """stone powder from HIT at time t (0..3): flies left / up, then falls."""
    import random
    r = random.Random(seed)
    pts = []
    for i in range(n):
        vx, vy = -r.uniform(1.5, 4.5), r.uniform(-3.0, 1.5)
        x, y = HIT[0] + vx * t * 1.6, HIT[1] + vy * t * 1.3 + 0.9 * t * t
        k = ("6", "5", "4")[min(2, (int(t) + i) % 3)] if t < 3 else "4"
        if t >= 3 and i % 2:
            continue
        pts.append((int(round(x)), int(round(y)), k))
    return pts


# ------------------------------------------------------------------ burst (replaces kneel, 11-28 검수)
# trial_3's cracks spread over the whole body -> light leaks out of them -> one big shake -> the body breaks into
# pieces that fly apart (the FX session lays fx_statue_burst — powder cloud, particles — over it from BREAK_AT)
# -> only the roots, a small rubble pile, the helmet on its side and the broken sword stuck in the floor remain.
GLOW_CORE, GLOW_EDGE = "W", "C"                 # the light inside (cyan-white like the colonnade runes)
NET_SEEDS = [(57, 40, 1), (54, 44, -1), (63, 50, 1), (50, 53, -1), (55, 56, 1), (59, 61, -1), (53, 67, 1),
             (59, 70, -1), (54, 74, 1), (38, 45, 1), (45, 50, -1), (61, 44, 1), (66, 54, -1), (51, 61, 1)]
CHUNK_SEEDS = [(56, 40), (60, 45), (62, 51), (66, 55), (50, 52), (54, 57), (46, 50), (57, 62), (53, 68), (58, 70),
               (54, 75), (59, 76), (40, 46), (32, 41)]
BREAK_AT = 7                                    # 1-based frame of `burst` where the body breaks


def crack_net(img, upto):
    """random walks from NET_SEEDS[:upto] over the stone, mostly downwards (deterministic)."""
    import random
    r = random.Random(11)
    nets = []
    for sx, sy, d in NET_SEEDS[:upto]:
        x, y, pts = sx, sy, []
        for _ in range(r.randint(5, 9)):
            if 0 <= x < W and 0 <= y < H and img[y, x] in STONE_KEYS:
                pts.append((x, y))
            x += d if r.random() < 0.55 else (0 if r.random() < 0.7 else -d)
            y += 1 if r.random() < 0.8 else 0
        nets.append(pts)
    return [p for n in nets for p in n]


def draw_net(img, pts, mode):
    """dark = a crack with its lit wall; leak = light in the crack; glow = brighter, spilling one px to each side."""
    if mode == "dark":
        return put_pts(img, crack_pts(pts, "1"), only_on=True)
    if mode == "leak":
        return put_pts(img, [(x + 1, y, "6") for x, y in pts] + [(x, y, GLOW_EDGE) for x, y in pts], only_on=True)
    return put_pts(img, [(x - 1, y, GLOW_EDGE) for x, y in pts] + [(x + 1, y, GLOW_EDGE) for x, y in pts] +
                   [(x, y, GLOW_CORE) for x, y in pts], only_on=True)


def chunks_of(img):
    """label every statue pixel with its nearest CHUNK_SEEDS point (Voronoi pieces)."""
    lab = np.full(img.shape, -1, np.int16)
    ys, xs = np.nonzero(img >= 0)
    S = np.array(CHUNK_SEEDS, np.float32)
    d = (xs[:, None] - S[None, :, 0]) ** 2 + (ys[:, None] - S[None, :, 1]) ** 2
    lab[ys, xs] = d.argmin(1)
    return lab


def body_centre(img):
    """centroid of the statue without the outstretched sword (x >= 46) — the point the FX burst centres on."""
    ys, xs = np.nonzero(img[:, 46:] >= 0)
    return float(xs.mean() + 46), float(ys.mean())


def broken(img, lab, t, centre, land=True, airborne_only=False):
    """pieces at time t: outward from the centre, a little up, then gravity; cut edges darkened; landing on the floor."""
    import random
    r = random.Random(5)
    out = blank(W, H)
    cx, cy = centre
    for i in range(len(CHUNK_SEEDS)):
        m = lab == i
        if not m.any():
            continue
        ys, xs = np.nonzero(m)
        px, py = xs.mean() - cx, ys.mean() - cy
        n = max(1.0, (px * px + py * py) ** 0.5)
        sp = 1.8 + r.random() * 1.8
        dx = px / n * sp * t * 1.7
        dy = py / n * sp * t * 1.1 - 0.8 * t + 0.95 * t * t
        if land and ys.max() + dy > H - 1:
            dy = H - 1 - ys.max()
        if airborne_only and ys.max() + dy >= H - 4:
            continue
        piece = np.where(m, img, T)
        edge = np.zeros_like(m)                 # cut edges (touching another piece) -> dark stone
        for oy, ox in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            nb = np.roll(np.roll(lab, oy, 0), ox, 1)
            edge |= m & (nb >= 0) & (nb != i)
        piece[edge & (piece >= 0)] = K["2"]
        blit(out, piece, int(round(dx)), int(round(dy)))
    return out


RUBBLE = ["..........1111............",
          ".........166641...........",
          "...111..16554441...111....",
          "..16641.15444421..16641...",
          ".1555441.1111111.1555441..",
          ".15444211166664111544421..",
          "1111111115555544211111111.",
          "16666411554444421166664411",
          "15554421544442221155544421",
          "11111111111111111111111111"]
RUBBLE_AT = (44, 70)


def remains(src):
    """last frame: roots, a small pile of stones where the leg block stood, the faceless helmet on its side,
    the sword with its grip snapped off stuck in the floor (frame 9's blade, tip buried)."""
    out = draw_roots(blank(W, H))
    for j, row in enumerate(RUBBLE):
        assert len(row) == 26, (j, len(row))
        for i, c in enumerate(row):
            if c != ".":
                out[RUBBLE_AT[1] + j, RUBBLE_AT[0] + i] = K[c]
    put_pts(out, [(55, 70, "o"), (56, 70, "y"), (57, 70, "y"), (55, 71, "y"), (47, 73, "y"), (48, 73, "o"),
                  (63, 73, "y"), (64, 73, "o"), (52, 76, "p")], only_on=True)
    idle = frame(src, 11, n_cracks=3, roots=False)
    helm = idle[36:47, 51:63].copy()
    helm = np.rot90(helm, -1)                    # on its side, the lit left side now on top
    blit(out, helm, 67, H - helm.shape[0])
    s9 = frame(src, 9, roots=False)
    blade = blank(W, H)
    blade[61:, 20:43] = s9[61:, 20:43]          # cut at the hands = the grip snapped off
    blit(out, blade, -2, 5)
    return out


def burst_tag(src):
    base = frame(src, 11, n_cracks=3, roots=False)          # trial_3's last pose
    centre = body_centre(base)
    lab = chunks_of(base)
    nets = [crack_net(base, 7), crack_net(base, len(NET_SEEDS))]

    def statue(net_mode, net, dx=0):
        img = base.copy()
        if net_mode:
            draw_net(img, net, net_mode)
        out = blank(W, H)
        blit(out, img, dx, 0)
        return draw_roots(out)

    glow_body = np.where(base >= 0, K[GLOW_EDGE], T)        # the light behind the opening cracks
    for x, y in nets[1]:
        glow_body[y, x] = K[GLOW_CORE]
    lit = base.copy()
    draw_net(lit, nets[1], "glow")

    def pieces(t, **kw):
        out = blank(W, H)
        if t < 1:
            blit(out, glow_body, 0, 0)
        blit(out, broken(lit if t < 1 else base, lab, t, centre, **kw), 0, 0)
        return draw_roots(out)

    last = remains(src)
    falling_ = blank(W, H)
    blit(falling_, last, 0, 0)
    blit(falling_, broken(base, lab, 4.2, centre, airborne_only=True), 0, 0)
    fr = [statue("dark", nets[0]), statue("dark", nets[1]), statue("leak", nets[1]),
          statue("glow", nets[1], 2), statue("glow", nets[1], -2), statue("glow", nets[1], 1),
          pieces(0.5), pieces(1.6), pieces(2.8), falling_, last]
    return fr, [120, 120, 100, 50, 50, 60, 60, 60, 70, 90, 1000], centre


def falling(xs, y0, t):
    return [(x, y0 + 3 * t + (x % 2), ("6", "5", "4")[min(2, int(t))]) for x in xs]


TAG_ORDER = ["idle", "wake", "attack", "clash", "bounce", "trial", "trial_2", "trial_3", "burst"]


def build_tags(src):
    T_ = {}
    T_["idle"] = ([frame(src, 11, strands=s) for s in (0, 1, 0, 2)], [240, 240, 240, 240])
    T_["wake"] = ([frame(src, 0, bow_n=3), frame(src, 0, bow_n=2),
                   frame(src, 0, bow_n=1, extra=[falling((58, 62, 65), 50, 0)]),
                   frame(src, 0, extra=[falling((58, 62, 65), 50, 1)]),
                   frame(src, 12, extra=[falling((58, 62, 65), 50, 2)]), frame(src, 11)],
                  [320, 140, 110, 110, 100, 160])
    seq = [11, 12, 0, 4, 5, 6, 7, 8, 9, 10, 11]
    T_["attack"] = ([frame(src, f) for f in seq], [100, 90, 90, 80, 140, 70, 70, 90, 140, 100, 110])
    # clash (11-28 검수: "idle과 거의 같음"): the whole upper body leans in 3..5 px and sinks 1 px into the push
    T_["clash"] = ([frame(src, 11, lean_k=k, dxy=(0, dy), strands=s)
                    for k, dy, s in ((-3, 0, 0), (-4, 1, 1), (-5, 1, 1), (-4, 0, 2))], [80] * 4)
    T_["bounce"] = ([frame(src, 11, dxy=(1, 0), extra=[burst(0.6)]), frame(src, 11, extra=[burst(1.4)]),
                     frame(src, 11, extra=[burst(2.3)]), frame(src, 11, extra=[burst(3.2)])], [50, 60, 70, 90])

    def trial(n):
        deb = lambda t: [falling((52, 55, 58), 64 if n == 1 else 50, t)]
        return ([frame(src, 11, lean_k=3, n_cracks=n, flash=n, extra=[burst(0.8, 9, n)]),
                 frame(src, 11, lean_k=6, n_cracks=n, strands=1, extra=[burst(1.8, 9, n)] + deb(0)),
                 frame(src, 11, lean_k=4, n_cracks=n, strands=1, extra=deb(1)),
                 frame(src, 11, lean_k=-2, n_cracks=n, strands=2, extra=deb(2)),
                 frame(src, 11, n_cracks=n)], [70, 110, 130, 110, 200])
    T_["trial"], T_["trial_2"], T_["trial_3"] = trial(1), trial(2), trial(3)
    fr, durs, centre = burst_tag(src)
    T_["burst"] = (fr, durs)
    T_["_centre"] = centre
    return T_


def main(build=True):
    src = load()
    tags = build_tags(src)
    os.makedirs(PREV, exist_ok=True)
    if build:
        a = Asset(OUT, W, H, ["body"])
        for n in TAG_ORDER:
            fr, durs = tags[n]
            a.tag(n, fr, durs)
        export(a, "ch3", build=True, previews=False)
    previews(tags)
    for n in TAG_ORDER:
        fr, durs = tags[n]
        print(f"{n:8s} {len(fr):2d} frames {sum(durs)} ms")


# ------------------------------------------------------------------ previews
def extent(img):
    ys, xs = np.nonzero(img >= 0)
    return (H - ys.min()), max(56 - xs.min(), xs.max() + 1 - 56)


def previews(tags):
    from PIL import ImageDraw, ImageFont
    try:
        f = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 14)
    except Exception:
        f = font(14)
    s = 3
    bg = (118, 112, 108)
    rows = []
    for n in TAG_ORDER:
        fr, durs = tags[n]
        strip_ = Image.new("RGBA", ((W + 2) * len(fr) * s + 120, (H + 2) * s + 6), bg + (255,))
        d = ImageDraw.Draw(strip_)
        d.text((6, 6), n, fill=(255, 255, 255), font=f)
        d.text((6, 26), f"{len(fr)}프레임", fill=(230, 230, 230), font=f)
        for i, im in enumerate(fr):
            x = 120 + i * (W + 2) * s
            strip_.paste(scaled(im, s), (x, 3), scaled(im, s))
            d.line([(x, 3 + H * s), (x + W * s, 3 + H * s)], fill=(80, 74, 70), width=1)
            d.text((x + 4, 6), f"{durs[i]}", fill=(40, 36, 34), font=f)
        rows.append(strip_)
        save_gif(fr, durs, os.path.join(PREV, f"gate_statue__{n}.gif"), s=3)
    Wt = max(r.width for r in rows)
    sheet = Image.new("RGBA", (Wt, sum(r.height + 4 for r in rows)), (60, 56, 54, 255))
    y = 0
    for r in rows:
        sheet.paste(r, (0, y))
        y += r.height + 4
    sheet.save(os.path.join(PREV, "gate_statue_tags.png"))
    size_compare(tags)


def size_compare(tags):
    """Riet (battle idle, 64x48, feet bottom centre) and the statue on one floor, 4x."""
    import verify
    from PIL import ImageDraw, ImageFont
    meta, sheet = verify.inspect(os.path.join(ROOT, "Assets", "Art", "Characters", "heroine.aseprite"))
    fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
    riet = Image.fromarray(np.ascontiguousarray(sheet[:fh, :fw]))
    s, gap = 4, 8
    shots = [("idle", 0), ("clash", 2), ("attack", 5), ("burst", 6), ("burst", 10)]
    Wc = 64 + gap + len(shots) * (W + gap)
    can = Image.new("RGBA", (Wc, H + 18), (118, 112, 108, 255))
    d = ImageDraw.Draw(can)
    d.line([(0, H + 1), (Wc, H + 1)], fill=(70, 64, 62))
    can.alpha_composite(riet, (0, H + 2 - fh))
    for i, (n, k) in enumerate(shots):
        im = tags[n][0][k]
        can.alpha_composite(to_rgba(im), (64 + gap + i * (W + gap), 2))
    big = can.resize((can.width * s, can.height * s), Image.NEAREST)
    d = ImageDraw.Draw(big)
    try:
        f = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 16)
    except Exception:
        f = font(16)
    hs = [extent(tags[n][0][k]) for n, k in shots]
    d.text((6, (H + 4) * s), "리에트 (64×48)", fill=(255, 255, 255), font=f)
    for i, ((n, k), (h, hw)) in enumerate(zip(shots, hs)):
        d.text(((64 + gap + i * (W + gap)) * s + 6, (H + 4) * s), f"{n} {k + 1}번째 · 키 {h} · 반폭 {hw}",
               fill=(255, 255, 255), font=f)
    big.save(os.path.join(PREV, "gate_statue_size.png"))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
