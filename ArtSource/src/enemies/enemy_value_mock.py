"""Enemy value (light/dark) pass — MOCK ONLY (main 2026-11-30, user: "시안 맡겨"). Nothing in Assets/Art is written.
Main's check (pixel-artist skill): our enemies' inner L* 10-90% spread is 45-60 (goblins), 44 (gear_rat), 26
(gear_rat_field) against 59-88 for Riet and the NPCs; in greyscale a goblin's skin, cloth and legs are one lump.
Target: touching materials differ by >= 12 L*, inner spread ~60+, the silhouette stays dark on the pastel backdrops,
light from the top left, the Cardian 40 only (no new colours).

How (same rule for every frame, so it can be run over whole files once the user picks it):
  goblins - the teal skin ramp o p q r w is shifted by REGION: head (face, ears) one step lighter, torso half a step,
            legs one step darker; the moss cloth (y z) gets a lit top edge (z) and a teal shadow edge (p) so it no
            longer sits at the face's value; goggles, brass, rust and the outline stay.
  gear_rat_field - the flat dark purple body (2 3 4) gets a lit back (5 / 4), a mid flank (3) and a dark belly (2);
            the snout and the feet lift (u / 8), the brass gear stays.
Writes ArtSource/previews/enemy_value/: value_mock_compare.png (before / after, colour + greyscale, x4, numbers),
value_mock_on_bg.png (the same on forest_bg and on the field grass / cellar stone).
Run: python ArtSource/src/enemies/enemy_value_mock.py  (the applied pass = enemy_value.py)"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "ch3"))
from ch3_kit import *
import verify
from PIL import ImageDraw
from scipy import ndimage as nd

OUT = os.path.join(px.PREVIEWS, "enemy_value")
os.makedirs(OUT, exist_ok=True)
TEAL = ["o", "p", "q", "r", "w"]


def tagframe(path, tag, i=0):
    meta, sheet = verify.inspect(os.path.join(ROOT, path))
    t = {x["name"]: x["from"] for x in meta["meta"]["frameTags"]}
    f = meta["frames"][t[tag] + i]["frame"]
    return as_index(np.ascontiguousarray(sheet[f["y"]:f["y"] + f["h"], f["x"]:f["x"] + f["w"]]))


def lstar_rgb(rgb):
    c = rgb / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    y = c[..., 0] * 0.2126 + c[..., 1] * 0.7152 + c[..., 2] * 0.0722
    return np.where(y > 0.008856, 116 * np.cbrt(y) - 16, 903.3 * y)


def lstar(img):
    a = np.array(to_rgba(img)).astype(float)
    return lstar_rgb(a[..., :3])


def spread(img):
    """main's measure (pa_value.py): pixels at least 2 in from the edge, L* 90th - 10th percentile, and mean"""
    m = img >= 0
    dep = nd.distance_transform_cdt(m, metric="chessboard")
    L = lstar(img)[dep >= 2]
    return float(np.percentile(L, 90) - np.percentile(L, 10)), float(L.mean())


def shift_keys(img, mask, ramp, step):
    out = img.copy()
    for i, k in enumerate(ramp):
        j = min(max(i + step, 0), len(ramp) - 1)
        out[mask & (img == K[k])] = K[ramp[j]]
    return out


def region_means(img, regions):
    L = lstar(img)
    return {n: float(L[m & (img >= 0) & (img != K["0"])].mean()) if (m & (img > 0)).any() else None for n, m in regions.items()}


# ------------------------------------------------------------------ goblins
def goblin_regions(img, head_rows, cloth_rows, torso_rows, leg_from):
    """row bands (absolute rows) -> masks. cloth = the moss (y z) in cloth_rows; skin masks only teal pixels."""
    H, W = img.shape
    Y = np.mgrid[0:H, 0:W][0]
    teal = np.isin(img, [K[k] for k in TEAL])
    moss = np.isin(img, [K["y"], K["z"]])
    band = lambda r: (Y >= r[0]) & (Y <= r[1])
    return {"head": teal & band(head_rows), "cloth": moss & band(cloth_rows), "torso": teal & band(torso_rows),
            "legs": teal & (Y >= leg_from)}


def goblin_fix(img, R):
    H, W = img.shape
    head = R["head"]
    def lit_half(m):
        ys, xs = np.where(m)
        if not len(xs):
            return m
        cx, cy = xs.mean(), ys.mean()
        return m & (np.add.outer((np.arange(H) - cy) * 1.0, (np.arange(W) - cx) * 0.8) < 0)
    # head: one step lighter, and one more on its lit (top-left) half -> the face reads and is lit from the top left
    out = shift_keys(img, head, TEAL, +1)
    out = shift_keys(out, lit_half(head) & (img != K["o"]), TEAL, +1)  # dark details (mouth, sockets) stay dark
    # torso (bare skin): the same, so the chest is lit top-left and falls into shade towards the legs
    tor = R["torso"] & ~head
    out = shift_keys(out, tor, TEAL, +1)
    out = shift_keys(out, lit_half(tor) & (img != K["o"]), TEAL, +1)
    out = shift_keys(out, R["legs"], TEAL, -1)
    # the weapon: lit edge on its top-left (rust j -> brass light h), shade on its bottom-right (j -> i)
    wp = R.get("weapon")
    if wp is not None:
        m = wp & np.isin(img, [K["i"], K["j"], K["g"]])
        for y, x in zip(*np.where(m)):
            if img[y, x - 1] == K["0"] or img[y - 1, x] == K["0"]:
                out[y, x] = K["h"] if img[y, x] != K["i"] else K["j"]
            elif img[y, x + 1] == K["0"] or img[y + 1, x] == K["0"]:
                out[y, x] = K["i"] if img[y, x] != K["i"] else K["v"]
    # the moss cloth: lit top edge (z), upper part moss (y), lower part in teal shade (p, last row o)
    cl = R["cloth"]
    for x in range(W):
        ys_ = np.where(cl[:, x])[0]
        if len(ys_) >= 2:
            n = len(ys_)
            for i, y in enumerate(ys_):
                t = i / (n - 1)
                out[y, x] = K["z"] if (i == 0 and x < W * 0.62) else K["y"] if t < 0.34 else K["p"] if i < n - 1 else K["o"]
    return out


def battle_goblin():
    img = tagframe("Assets/Art/Enemies/moss_goblin.aseprite", "idle")
    x0, y0, x1, y1 = bbox(img)
    R = goblin_regions(img, (y0 + 5, y0 + 11), (y0 + 12, y0 + 15), (y0 + 16, y0 + 18), y0 + 19)
    H, W = img.shape
    YY, XX = np.mgrid[0:H, 0:W]
    R["weapon"] = (YY < y0 + 5) & (XX > x0 + 12)
    return img, goblin_fix(img, R), R


def field_goblin():
    img = tagframe("Assets/Art/Enemies/moss_goblin_field.aseprite", "idle_s")
    x0, y0, x1, y1 = bbox(img)
    R = goblin_regions(img, (y0 + 3, y0 + 10), (y0 + 11, y0 + 15), (y0 + 11, y0 + 17), y0 + 18)
    H, W = img.shape
    YY, XX = np.mgrid[0:H, 0:W]
    R["weapon"] = (XX < x0 + 8) & (YY > y0 + 2)
    return img, goblin_fix(img, R), R


# ------------------------------------------------------------------ gear rat (field)
RAT_BANDS = {"lit": [(0.2, "6"), (0.38, "5"), (0.58, "4"), (0.84, "3"), (9, "2")],     # spread ~60, back as light as the cellar floor
             "dark": [(0.25, "5"), (0.5, "4"), (0.75, "3"), (0.9, "2"), (9, "1")]}   # spread ~51, stays darker than the floor


def gear_rat_field(variant="lit"):
    img = tagframe("Assets/Art/Enemies/gear_rat_field.aseprite", "idle")
    H, W = img.shape
    out = img.copy()
    body = np.isin(img, [K["2"], K["3"], K["4"]])
    # per column: the body's top rows lit (back), the middle the flank, the bottom rows the belly in shade
    for x in range(W):
        ys = np.where(body[:, x])[0]
        if len(ys) < 3:
            continue
        top, bot = ys[0], ys[-1]
        n = bot - top + 1
        for y in ys:
            t = (y - top) / max(n - 1, 1)
            out[y, x] = K[next(k for th, k in RAT_BANDS[variant] if t < th)]
    # keep the fur stripes (the old 4s) as a slightly lighter mark, keep the old 2 lines inside as the dark seams
    out[(img == K["4"]) & body & (out == K["3"])] = K["4"]
    out[(img == K["2"]) & body & np.isin(out, [K["4"], K["5"], K["6"]])] = K["3"]
    # snout and toes lift (skin), pink feet stay pink but brighter
    x0, y0, x1, y1 = bbox(img)
    out[(img == K["9"]) & (np.mgrid[0:H, 0:W][0] >= y1 - 2)] = K["8"]          # feet
    for y, x in zip(*np.where(body)):                                          # the snout (front 4 columns)
        if x <= x0 + 4 and out[y, x] in (K["5"], K["4"]):
            out[y, x] = K["u"] if out[y, x] == K["5"] else K["v"]
    regions = {"back": body & np.isin(out, [K["5"], K["6"]]), "flank": body & np.isin(out, [K["3"], K["4"]]),
               "belly": body & np.isin(out, [K["2"], K["1"]])}
    return img, out, regions


# ------------------------------------------------------------------ sheets
def grey(img):
    L = lstar(img)
    a = np.zeros(img.shape + (4,), np.uint8)
    v = np.clip(L * 2.55, 0, 255).astype(np.uint8)
    a[..., 0] = a[..., 1] = a[..., 2] = v
    a[..., 3] = np.where(img >= 0, 255, 0)
    return Image.fromarray(a)


def up(im, s):
    return im.resize((im.width * s, im.height * s), Image.NEAREST)


def compare_sheet(items, path, s=4):
    font = px.font(12)
    cells = []
    for name, before, after, note in items:
        x0, y0, x1, y1 = bbox(before)
        x0b, y0b, x1b, y1b = bbox(after)
        x0, y0, x1, y1 = min(x0, x0b) - 2, min(y0, y0b) - 2, max(x1, x1b) + 3, max(y1, y1b) + 3
        crop = lambda im: im[max(0, y0):y1, max(0, x0):x1]
        cells.append((name, crop(before), crop(after), spread(before), spread(after), note))
    cw = max(c[1].shape[1] for c in cells) * s
    chh = max(max(c[1].shape[0] for c in cells) * s, 16 * max(len(c[5]) for c in cells) + 50)
    W_ = 4 * (cw + 10) + 260
    can = Image.new("RGBA", (W_, len(cells) * (chh + 46) + 30), (96, 96, 104, 255))
    d = ImageDraw.Draw(can)
    for j, lab in enumerate(("before", "before (grey)", "after", "after (grey)")):
        d.text((10 + j * (cw + 10), 6), lab, fill=(240, 240, 240, 255), font=font)
    for i, (name, b, a, sb, sa, note) in enumerate(cells):
        y = 26 + i * (chh + 46)
        for j, im in enumerate((up(to_rgba(b), s), up(grey(b), s), up(to_rgba(a), s), up(grey(a), s))):
            can.alpha_composite(im, (10 + j * (cw + 10), y))
        tx = 10 + 4 * (cw + 10)
        d.text((tx, y), name, fill=(255, 255, 255, 255), font=font)
        d.text((tx, y + 18), f"inner L* 10-90%: {sb[0]:.0f} -> {sa[0]:.0f}", fill=(230, 230, 200, 255), font=font)
        d.text((tx, y + 34), f"inner mean L*: {sb[1]:.0f} -> {sa[1]:.0f}", fill=(230, 230, 200, 255), font=font)
        for k, ln in enumerate(note):
            d.text((tx, y + 56 + k * 16), ln, fill=(210, 220, 235, 255), font=font)
    can.save(path)
    return path


def on_backdrops(gb, gf, rat, rat2, path):
    """battle: forest_bg with the goblin before / after at the enemy spot; field: grass (goblin) and the cellar's stone
    floor (rat), before / after side by side. x3"""
    font = px.font(13)
    fb = load_ase("Assets/Art/Environment/forest_bg.aseprite")
    battle = []
    for im in (gb[0], gb[1]):
        c = fb.copy()
        blit(c, im, 168 - 32, 116 - 48)
        battle.append(up(to_rgba(c[56:124, 120:220]), 5))             # the enemy's spot, x5
    grass, stone = load_ase("Assets/Art/Field/iso_grass.aseprite"), load_ase("Assets/Art/Field/iso_floor_stone.aseprite")
    def patch(tile, sprites):
        Wp, Hp = 4 * 32 + 16, 4 * 16 + 48
        c = blank(Wp, Hp)
        for gy in range(4):
            for gx in range(4):
                sx, sy = Wp // 2 + (gx - gy) * 16, 24 + (gx + gy) * 8
                blit(c, tile, sx - 16, sy - 8)
        for (gx, gy, sp) in sprites:
            sx, sy = Wp // 2 + (gx - gy) * 16, 24 + (gx + gy) * 8
            bx0, by0, bx1, by1 = bbox(sp)
            cut = sp[by0:by1 + 1, bx0:bx1 + 1]
            blit(c, cut, sx - cut.shape[1] // 2, sy + 3 - cut.shape[0] + 1)
        return up(to_rgba(c), 3)
    fields = [patch(grass, [(1, 2, gf[0]), (2, 1, rat[0])]), patch(grass, [(1, 2, gf[1]), (2, 1, rat[1])]),
              patch(stone, [(1, 2, gf[0]), (2, 1, rat[0])]), patch(stone, [(1, 2, gf[1]), (2, 1, rat[1]), (3, 2, rat2[1])])]
    Wc = battle[0].width * 2 + 30
    Hc = battle[0].height + fields[0].height + 80
    can = Image.new("RGBA", (max(Wc, 4 * (fields[0].width + 10) + 20), Hc), (40, 40, 48, 255))
    d = ImageDraw.Draw(can)
    for i, (lab, im) in enumerate((("battle (forest_bg, enemy spot x5): before", battle[0]), ("battle: after", battle[1]))):
        x = 10 + i * (im.width + 10)
        d.text((x, 6), lab, fill=(240, 240, 240, 255), font=font)
        can.alpha_composite(im, (x, 26))
    y = 26 + battle[0].height + 18
    for i, (lab, im) in enumerate((("field grass: before", fields[0]), ("grass: after", fields[1]),
                                   ("cellar stone: before", fields[2]), ("stone: after (rat A back, B front)", fields[3]))):
        x = 10 + i * (im.width + 10)
        d.text((x, y), lab, fill=(240, 240, 240, 255), font=font)
        can.alpha_composite(im, (x, y + 20))
    can.save(path)
    return path


def main():
    gb, gf, rat, rat2 = battle_goblin(), field_goblin(), gear_rat_field("lit"), gear_rat_field("dark")
    def notes(before, after, R, pairs):
        mb, ma = region_means(before, R), region_means(after, R)
        out = ["region L* (before -> after):"]
        out += [f"  {n}: {mb[n]:.0f} -> {ma[n]:.0f}" for n in R if mb.get(n) is not None]
        out += ["touching pairs |dL*| after:"]
        out += [f"  {a}/{b}: {abs(ma[a] - ma[b]):.0f}" for a, b in pairs if ma.get(a) is not None and ma.get(b) is not None]
        return out
    items = [("moss_goblin  idle 1", gb[0], gb[1], notes(gb[0], gb[1], gb[2], [("head", "cloth"), ("cloth", "torso"), ("torso", "legs")])),
             ("moss_goblin_field  idle_s 1", gf[0], gf[1], notes(gf[0], gf[1], gf[2], [("head", "cloth"), ("head", "torso"), ("torso", "legs")])),
             ("gear_rat_field  idle 1  (A: lit back)", rat[0], rat[1], notes(rat[0], rat[1], rat[2], [("back", "flank"), ("flank", "belly")])),
             ("gear_rat_field  idle 1  (B: darker)", rat2[0], rat2[1], notes(rat2[0], rat2[1], rat2[2], [("back", "flank"), ("flank", "belly")]))]
    p1 = compare_sheet(items, os.path.join(OUT, "value_mock_compare.png"))
    p2 = on_backdrops(gb, gf, rat, rat2, os.path.join(OUT, "value_mock_on_bg.png"))
    for n, b, a, _ in items:
        print(f"{n:28s} spread {spread(b)[0]:.0f} -> {spread(a)[0]:.0f}   mean {spread(b)[1]:.0f} -> {spread(a)[1]:.0f}")
    print(p1); print(p2)


if __name__ == "__main__":
    main()
