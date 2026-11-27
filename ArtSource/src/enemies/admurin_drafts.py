"""Admurin "Enemy Galore I" (+ the winter canines update) -> battle drafts on the Cardian 40 colours
(main 2026-11-26, the user brought the pack: "도트 세션에 넘기라고"). Free, commercial OK, no credit needed,
NO AI TRAINING -> never fed to PixelLab or any generator; this script only remaps / scales / overdraws by hand.
Source: ArtSource/third_party/admurin_enemy_galore_1/ (conditions: LICENSE_NOTE.md).

Canonical (user 2026-11-26): adm_gear_rat at x2, the other four at x1 -> Assets/Art/Enemies/adm_*.aseprite;
the unused scale -> ArtSource/drafts/admurin/ (outside Unity). Enemies face LEFT, feet bottom centre, GOBLIN tag set so the battle
code takes them as they are; attack impact = 5th frame like every other enemy):
  adm_gear_rat     Rat          -> 2장 톱니쥐 candidate: brass tail / snout / ears + a brass gear on its back
  adm_moss_slime   Slime_Spiked -> 2장 덩굴 골짜기 or field filler: teal slime
  adm_rust_golem   Golem (no armour, floating hands) -> 녹슨 이빨's helper: rust-iron stone
  adm_moss_wolf    Canine Gray  -> 4장 이끼 늑대: dark teal + moss along the back
  adm_frost_wolf   Canine White -> 9장 서리 늑대: navy / silver, cyan eye
Scale: x2 by Scale2x (diagonals stay clean, palette kept), then OUR 1 px ink outline (the pack has none).
Run: python ArtSource/src/enemies/admurin_drafts.py [--no-build]"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
from goblin_variants import scale2x, fill_slits

ADM = os.path.join(ROOT, "ArtSource", "third_party", "admurin_enemy_galore_1")
PREV = os.path.join(PREVIEWS, "enemies", "admurin")
GOBLIN = {"idle": 130, "walk_in": 100, "ready": 90, "stance": 150, "attack": 70, "clash": 80, "clash_push": 50,
          "stagger": 80, "hurt": 70, "death": 90}


def sheet(rel, cw, ch):
    im = np.array(Image.open(os.path.join(ADM, rel)).convert("RGBA"))
    out = []
    for r in range(im.shape[0] // ch):
        for q in range(im.shape[1] // cw):
            c = im[r * ch:(r + 1) * ch, q * cw:(q + 1) * cw]
            if (c[..., 3] > 0).any():
                out.append(c)
    return out


def keyed(rgba, cmap, where):
    h, w = rgba.shape[:2]
    out = np.full((h, w), T, np.int16)
    for y, x in zip(*np.nonzero(rgba[..., 3] > 0)):
        hx = "#%02x%02x%02x" % tuple(int(v) for v in rgba[y, x, :3])
        if hx not in cmap:
            raise KeyError(f"{where}: {hx} unmapped")
        out[y, x] = K[cmap[hx]]
    return out


# ------------------------------------------------------------------ hand colour tables (source -> Cardian key)
RAT = {"#9badb7": "4", "#83939c": "3", "#cbdbfc": "5", "#b46e4b": "g", "#d5835a": "h", "#ece6d2": "l"}
SLIME = {"#25636a": "o", "#2d6e62": "p", "#31956c": "q", "#62be73": "r", "#81cc7b": "w", "#c1e7ab": "x"}
GOLEM = {"#0b091b": "0", "#191530": "1", "#262942": "2", "#394367": "i", "#5a6988": "v", "#83939c": "j",
         "#8a9ab3": "j", "#9badb7": "g", "#c0cbdb": "g", "#cbdbfc": "h"}
_EYE = {"#3b3b21": "1", "#5e5d24": "i", "#adac2b": "g", "#fbf932": "h", "#fffd33": "h", "#eafcfa": "W"}
WOLF_MOSS = {"#1f1f1f": "0", "#2c2c2c": "1", "#4e4e4e": "o", "#636363": "p", "#7c7c7c": "p", "#999999": "q",
             "#9b9b9b": "q", **_EYE}
FROST = {"#eafcfa": "W", "#fffd33": "B", "#fbf932": "B", "#adac2b": "c", "#5e5d24": "b", "#3b3b21": "a"}


def _canine_white_map():
    """the white canine has its own greys; rank them dark -> light onto navy / silver."""
    cols = set()
    for f in ("Idle", "Run", "Attack", "Hit", "Death"):
        for c in sheet(f"winter_canines/Canines/Canine_White_{f}.png", 48, 32):
            cols |= {"#%02x%02x%02x" % tuple(int(v) for v in p[:3]) for p in c[c[..., 3] > 0]}
    cols -= set(FROST)
    ramp = ["0", "a", "b", "c", "d", "e", "f"]
    lum = lambda h: 0.299 * int(h[1:3], 16) + 0.587 * int(h[3:5], 16) + 0.114 * int(h[5:7], 16)
    srt = sorted(cols, key=lum)
    return {**FROST, **{h: ramp[min(len(ramp) - 1, i * len(ramp) // len(srt))] for i, h in enumerate(srt)}}


# ------------------------------------------------------------------ creatures: source anims + GOBLIN tag recipe
# recipe entries: "X3" = anim X frame 3, "X3>2" = same pushed 2 source px backwards (to the right)
CREATURES = {
    "adm_gear_rat": dict(cell=(64, 64), flip=True, cmap=RAT, anims={
        "I": "Rat/Rat_Idle.png", "R": "Rat/Rat_Run.png", "A": "Rat/Rat_Attack.png", "B": "Rat/Rat_Ability.png",
        "H": "Rat/Rat_Hit.png", "D": "Rat/Rat_Death.png"}, tags={
        "idle": "I0 I1 I2 I3 I2 I1", "walk_in": "R0 R1 R2 R3 R4 R5", "ready": "B0 B1 B2 B3",
        "stance": "B4 B5 B6 B7", "attack": "B8 B9 A1 A2 A3 A4 A6 A7", "clash": "A2 A3 A3 A2",
        "clash_push": "A3 A4 A4", "stagger": "H0 H1>1 H2>2 H3>2", "hurt": "H0 H1 H2 H3",
        "death": "D0 D1 D2 D3 D4 D4 D4 D4"}),
    "adm_moss_slime": dict(cell=(64, 64), flip=True, cmap=SLIME, anims={
        "I": "Slime/Slime_Spiked_Idle.png", "R": "Slime/Slime_Spiked_Run.png", "J": "Slime/Slime_Spiked_Jump.png",
        "B": "Slime/Slime_Spiked_Ability.png", "H": "Slime/Slime_Spiked_Hit.png", "D": "Slime/Slime_Spiked_Death.png"},
        tags={"idle": "I0 I1 I2 I3 I2 I1", "walk_in": "R0 R1 R2 R3 R0 R1", "ready": "I0 B0 B1 B1",
              "stance": "B1 B2 B1 B2", "attack": "J0 J2 J3 J5 J7 J7 J1 I0", "clash": "J1 I0 J1 I0",
              "clash_push": "J2 J1 I0", "stagger": "H0 H1>1 H2>2 H3>2", "hurt": "H0 H1 H2 H3",
              "death": "D0 D1 D2 D3 D4 D5 D5 D5"}),
    "adm_rust_golem": dict(cell=(64, 64), flip=True, cmap=GOLEM, anims={
        "I": "Golem/No Armor/Golem_IdleB.png", "R": "Golem/No Armor/Golem_Run.png",
        "A": "Golem/No Armor/Golem_AttackA.png", "B": "Golem/No Armor/Golem_AttackB.png",
        "H": "Golem/No Armor/Golem_HitB.png", "D": "Golem/No Armor/Golem_DeathB.png"}, tags={
        "idle": "I0 I1 I2 I3 I2 I1", "walk_in": "R0 R1 R2 R3 R0 R1", "ready": "I0 A1 A2 A2",
        "stance": "A1 A2 A1 A2", "attack": "B0 B0 B1 B1 B2 B3 B4 B5", "clash": "A3 A4 A3 A4",
        "clash_push": "A4 A5 A5", "stagger": "H0 H1>1 H2>2 H3>2", "hurt": "H0 H1 H2 H3",
        "death": "D0 D1 D2 D3 D4 D5 D6 D8"}),
    "adm_moss_wolf": dict(cell=(48, 32), flip=False, cmap=WOLF_MOSS, moss=True, anims={
        k: f"winter_canines/Canines/Canine_Gray_{v}.png" for k, v in
        (("I", "Idle"), ("R", "Run"), ("A", "Attack"), ("H", "Hit"), ("D", "Death"))}, tags={
        "idle": "I0 I1 I2 I3 I2 I1", "walk_in": "R0 R1 R2 R3 R4 R5", "ready": "I0 A6 A5 A4",
        "stance": "A4 A5 A6 A5", "attack": "A0 A0 A1 A1 A2 A3 A4 A6", "clash": "A1 A2 A2 A1",
        "clash_push": "A2 A3 A3", "stagger": "H0 H1>1 H2>2 H3>2", "hurt": "H0 H1 H2 H3",
        "death": "D0 D1 D2 D3 D4 D5 D6 D7"}),
    "adm_frost_wolf": dict(cell=(48, 32), flip=False, cmap=None, anims={
        k: f"winter_canines/Canines/Canine_White_{v}.png" for k, v in
        (("I", "Idle"), ("R", "Run"), ("A", "Attack"), ("H", "Hit"), ("D", "Death"))}, tags=None),
}
CREATURES["adm_frost_wolf"]["tags"] = CREATURES["adm_moss_wolf"]["tags"]


def gear(phase, k=2):
    """brass gear (9x9 at x2, 5x5 at x1), 8 / 4 teeth; phase 0/1 turns it half a tooth (frames alternate)."""
    if k == 1:
        g = parse_gear(["..h..", ".hgh.", "hg1gh", ".hgh.", "..g.."] if phase == 0 else
                       ["h...h", ".hgh.", ".g1g.", ".hgg.", "g...g"])
        return g
    g = blank(9, 9)
    c = 4
    for y in range(9):
        for x in range(9):
            dx, dy = x - c, y - c
            r = (dx * dx + dy * dy) ** 0.5
            ang = (np.degrees(np.arctan2(dy, dx)) + (22.5 if phase else 0)) % 45
            if r <= 2.6 or (r <= 4.3 and ang < 22.5):
                g[y, x] = K["h"] if dx + dy < 0 else K["g"]
    g[c, c] = K["1"]
    g[c - 1, c] = g[c, c - 1] = K["i"]
    g[c - 2, c - 1] = K["n"]
    return g


def parse_gear(rows):
    g = blank(len(rows[0]), len(rows))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != ".":
                g[y, x] = K[ch]
    return g


def add_gear(img, phase, k=2):
    body = np.isin(img, [K["3"], K["4"], K["5"]])
    if not body.any():
        return img
    ys, xs = np.nonzero(body)
    x0, x1 = xs.min(), xs.max()
    gx = int(x0 + 0.62 * (x1 - x0))                  # rear half (the rat faces left)
    col = np.nonzero(body[:, gx])[0]
    gy = col.min() if len(col) else ys.min()
    out = img.copy()
    gg = gear(phase, k)
    n = gg.shape[0]
    for yy in range(n):
        for xx in range(n):
            if gg[yy, xx] >= 0:
                Y, X = gy - (n // 2 + 1) + yy, gx - n // 2 + xx
                if 0 <= Y < out.shape[0] and 0 <= X < out.shape[1]:
                    out[Y, X] = gg[yy, xx]
    return out


def add_moss(img, k=2, key_body=("o", "p", "q")):
    """moss tufts along the back (first try was one unbroken line = a lizard crest): patches of 3k-ish px
    every 7k px behind the head, top pixel moss z, the one under it y."""
    body = np.isin(img, [K[k] for k in key_body])
    if not body.any():
        return img
    ys, xs = np.nonzero(body)
    x0, x1 = xs.min(), xs.max()
    out = img.copy()
    start = int(x0 + 0.35 * (x1 - x0))
    per, run = (7, 3) if k == 2 else (5, 2)
    for x in range(start, x1 - k):
        if (x - start) % per >= run:
            continue
        col = np.nonzero(body[:, x])[0]
        if len(col) < 3 * k:
            continue
        t = col.min()
        out[t, x] = K["z"]
        if k == 2 and t + 1 < out.shape[0] and body[t + 1, x]:
            out[t + 1, x] = K["y"]
    return out


def rat_parts(img):
    """the pack paints tail, inner ear and nose with the same two oranges; only the TAIL (a group at least 5 px
    long) turns brass, ear / nose go pink like the old gear_rat (first try: a brass ear
    melted into the gear)."""
    m = np.isin(img, [K["g"], K["h"]])
    seen = np.zeros_like(m)
    groups = []
    for y, x in zip(*np.nonzero(m)):
        if seen[y, x]:
            continue
        stack, g = [(y, x)], []
        seen[y, x] = True
        while stack:
            cy, cx = stack.pop()
            g.append((cy, cx))
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    yy, xx = cy + dy, cx + dx
                    if 0 <= yy < m.shape[0] and 0 <= xx < m.shape[1] and m[yy, xx] and not seen[yy, xx]:
                        seen[yy, xx] = True
                        stack.append((yy, xx))
        groups.append(g)
    out = img.copy()
    for g in groups:      # the tail is long and thin, the ear / nose are 1-3 px blobs (size or position
        ys = [y for y, _ in g]; xs = [x for _, x in g]                 # alone picked the ear in upright frames)
        if max(max(ys) - min(ys), max(xs) - min(xs)) + 1 < 5:
            for y, x in g:
                out[y, x] = K["9"] if img[y, x] == K["g"] else K["8"]
    return out


def parse(recipe):
    out = []
    for tok in recipe.split():
        dx = 0
        if ">" in tok:
            tok, d = tok.split(">")
            dx = int(d)
        out.append((tok[0], int(tok[1:]), dx))
    return out


def build(name, k=2):
    c = CREATURES[name]
    cw, ch = c["cell"]
    cmap = c["cmap"] or _canine_white_map()
    src = {k: [keyed(f[:, ::-1] if c["flip"] else f, cmap, f"{name}:{k}{i}") for i, f in enumerate(sheet(p, cw, ch))]
           for k, p in c["anims"].items()}
    if name == "adm_gear_rat":
        src = {a: [rat_parts(f) for f in fl] for a, fl in src.items()}
    seq = {t: parse(r) for t, r in c["tags"].items()}
    # anchor: ground = lowest opaque row of the idle frames, centre = idle frame 0 bbox centre
    i0 = src["I"][0]
    ys, xs = np.nonzero(i0 >= 0)
    gy = max(np.nonzero(f >= 0)[0].max() for f in src["I"])
    cx2 = xs.min() + xs.max() + 1                     # 2 * centre (pixel corners)
    # canvas: every used frame fits, symmetric about the centre, + 1 px outline
    ext, top = 0, 0
    for t, lst in seq.items():
        for a, i, dx in lst:
            f = src[a][i]
            fy, fx = np.nonzero(f >= 0)
            ext = max(ext, abs(2 * (fx.min() + dx) - cx2), abs(2 * (fx.max() + 1 + dx) - cx2))
            top = max(top, gy + 1 - fy.min())
    W = max(64, int(np.ceil((k * ext + 4) / 8.0)) * 8)
    H = max(48, int(np.ceil((k * top + 2) / 8.0)) * 8)
    tags = {}
    for t, lst in seq.items():
        frames = []
        for n, (a, i, dx) in enumerate(lst):
            big = scale2x(src[a][i]) if k == 2 else src[a][i].copy()
            if c.get("moss"):
                big = add_moss(big, k)
            if name == "adm_gear_rat":
                big = add_gear(big, n % 2, k)
            can = blank(W, H)
            X0 = W // 2 - (k * cx2) // 2 + k * dx
            Y0 = H - 1 - k - k * gy
            blit(can, big, X0, Y0)
            frames.append(fill_slits(outline(can, "0")))   # 1 px gaps (legs, tail, floating hands) = verify slits
        tags[t] = frames
    return tags, (W, H)


# user decision 2026-11-26 (via main): the rat at x2 (its size = the old gear_rat), the rest at x1 (= our pixel
# density; at x2 the wolves / golem were as big as the boss rust_fang). The canonical scale goes to Assets under
# the plain name; the other scale is kept OUT of Unity in ArtSource/drafts/admurin/<name>_x1 / _x2.
SCALE = {"adm_gear_rat": 2, "adm_moss_slime": 1, "adm_rust_golem": 1, "adm_moss_wolf": 1, "adm_frost_wolf": 1}
ALT_DIR = "ArtSource/drafts/admurin"


def save(name, tags, wh, build_file=True, out=None):
    W, H = wh
    a = Asset(out or f"Assets/Art/Enemies/{name}.aseprite", W, H, ["body"])
    for t, fr in tags.items():
        a.tag(t, fr, GOBLIN[t])
    export(a, "enemies", build=build_file, previews=False)


# ------------------------------------------------------------------ comparison sheet
def current(name, tag="idle", idx=0):
    import verify
    meta, sh = verify.inspect(os.path.join(ROOT, "Assets", "Art", "Enemies" if name != "heroine" else "Characters",
                                           f"{name}.aseprite"))
    fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
    tg = {t["name"]: t["from"] for t in meta["meta"]["frameTags"]}
    fr = meta["frames"][tg[tag] + idx]["frame"]
    return Image.fromarray(sh[fr["y"]:fr["y"] + fh, fr["x"]:fr["x"] + fw])


def native(name, k="I", i=0):
    c = CREATURES[name]
    cw, ch = c["cell"]
    f = sheet(c["anims"][k], cw, ch)[i]
    f = f[:, ::-1] if c["flip"] else f
    cmap = c["cmap"] or _canine_white_map()
    img = outline(keyed(f, cmap, name), "0")
    return to_rgba(img)


def compare(built, built1, s=3):
    """row 1: Riet + the current enemies (as the game draws them), rows 2-3: the drafts at x2 (idle, attack
    impact = 5th frame), rows 4-5: the same at x1 (= our pixel density). Line under each row = the feet."""
    from PIL import ImageDraw
    rows = [[("riet", current("heroine")), ("moss_goblin", current("moss_goblin")), ("gear_rat", current("gear_rat")),
             ("vine_slinger", current("vine_slinger")), ("rust_fang (boss)", current("rust_fang"))]]
    for lab, b in (("x2", built), ("x1", built1)):
        rows.append([(f"{n.replace('adm_', '')} {lab} idle", to_rgba(t["idle"][0])) for n, (t, _) in b.items()])
        rows.append([(f"{n.replace('adm_', '')} {lab} attack 5th", to_rgba(t["attack"][4])) for n, (t, _) in b.items()])
    cw = max(im.width for r in rows for _, im in r) + 12
    rh = [max(im.height for _, im in r) + 16 for r in rows]
    can = Image.new("RGBA", (cw * max(len(r) for r in rows), sum(rh)), (58, 54, 70, 255))
    d = ImageDraw.Draw(can)
    y = 0
    for r, h in zip(rows, rh):
        d.line([(0, y + h - 4), (can.width, y + h - 4)], fill=(90, 84, 104))   # ground line = feet
        for j, (lab, im) in enumerate(r):
            x = j * cw + (cw - im.width) // 2
            can.alpha_composite(im, (x, y + h - 4 - im.height))
        y += h
    big = can.resize((can.width * s, can.height * s), Image.NEAREST)
    d = ImageDraw.Draw(big)
    y = 0
    for r, h in zip(rows, rh):
        for j, (lab, _) in enumerate(r):
            d.text((j * cw * s + 4, y * s + 2), lab, fill=(255, 255, 255))
        y += h
    os.makedirs(PREV, exist_ok=True)
    p = os.path.join(PREV, "compare_current.png")
    big.save(p)
    return p


def strips(built, s=3):
    """one sheet per draft: every tag on a row (the impact frame of `attack` marked)."""
    from PIL import ImageDraw
    for n, (tags, (W, H)) in built.items():
        nmax = max(len(f) for f in tags.values())
        can = Image.new("RGBA", ((W + 4) * nmax * s + 90, (H + 4) * len(tags) * s), (58, 54, 70, 255))
        d = ImageDraw.Draw(can)
        for r, (t, fr) in enumerate(tags.items()):
            d.text((4, r * (H + 4) * s + 4), f"{t} {len(fr)}x{GOBLIN[t]}", fill=(255, 255, 255))
            for j, f in enumerate(fr):
                im = to_rgba(f).resize((W * s, H * s), Image.NEAREST)
                x, y = 90 + j * (W + 4) * s, r * (H + 4) * s
                if t == "attack" and j == 4:
                    d.rectangle([x - 2, y - 2, x + W * s + 1, y + H * s + 1], outline=(240, 112, 96))
                can.alpha_composite(im, (x, y))
        can.save(os.path.join(PREV, f"{n}_tags.png"))


def main(build_file=True):
    built, built1 = {}, {}
    for n in CREATURES:
        for k, store in ((2, built), (1, built1)):
            tags, wh = build(n, k)
            store[n] = (tags, wh)
            out = None if SCALE[n] == k else f"{ALT_DIR}/{n}_x{k}.aseprite"
            save(n, tags, wh, build_file, out)
            print(out or f"Assets/Art/Enemies/{n}.aseprite", f"x{k}", f"{wh[0]}x{wh[1]}")
    os.makedirs(PREV, exist_ok=True)
    strips(built)
    strips({n + "_x1": v for n, v in built1.items()}, s=4)
    print(compare(built, built1))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
