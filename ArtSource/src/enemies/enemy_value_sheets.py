"""Review sheets for the enemy value pass (enemy_value.py) -> ArtSource/previews/enemy_value/
  value_after_idle.png     every file's first idle frame: before / before grey / after / after grey (x4) + spread
  value_after_moves.png    moving tags, before row over after row, colour and grey (x3)
  value_after_<file>__<tag>.gif   a few moving tags, before | after side by side (x4)
  value_after_numbers.txt  the spread table (main's pa_value.py measure: idle / stance frames, pixels >= 2 in)"""
import os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
import px
from px import to_rgba

OUT = os.path.join(px.PREVIEWS, "enemy_value")
os.makedirs(OUT, exist_ok=True)


def lstar_rgb(rgb):
    c = rgb / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    y = c[..., 0] * 0.2126 + c[..., 1] * 0.7152 + c[..., 2] * 0.0722
    return np.where(y > 0.008856, 116 * np.cbrt(y) - 16, 903.3 * y)


def spread(tags):
    """pa_value.py: frames of the idle* / stance* tags (else all), pixels at chessboard depth >= 2, L* p90 - p10, mean"""
    fs = [f for n, fr, _ in tags if n.startswith(("idle", "stance")) for f in fr] or [f for _, fr, _ in tags for f in fr]
    Ls = []
    for f in fs:
        a = np.array(to_rgba(f)).astype(float)
        m = a[..., 3] == 255
        if m.sum() < 20:
            continue
        dep = nd.distance_transform_cdt(m, metric="chessboard")
        Ls.append(lstar_rgb(a[..., :3])[dep >= 2])
    L = np.concatenate(Ls)
    return float(np.percentile(L, 90) - np.percentile(L, 10)), float(L.mean())


def grey(img):
    a = np.array(to_rgba(img)).astype(float)
    v = np.clip(lstar_rgb(a[..., :3]) * 2.55, 0, 255).astype(np.uint8)
    out = np.zeros(img.shape + (4,), np.uint8)
    out[..., 0] = out[..., 1] = out[..., 2] = v
    out[..., 3] = np.where(img >= 0, 255, 0)
    return Image.fromarray(out)


def up(im, s):
    return im.resize((im.width * s, im.height * s), Image.NEAREST)


BG = (150, 146, 162)


def idle_sheet(raw, done, path, s=4):
    font = px.font(12)
    names = list(done)
    cw = 64 * s
    rows = []
    for n in names:
        b, a = raw[n][0][1][0], done[n][0][1][0]
        rows.append((n, b, a, spread(raw[n]), spread(done[n])))
    rh = max(r[1].shape[0] for r in rows) * s + 22
    can = Image.new("RGBA", (4 * (cw + 8) + 250, len(rows) * rh + 24), BG + (255,))
    d = ImageDraw.Draw(can)
    for j, lab in enumerate(("before", "before (grey)", "after", "after (grey)")):
        d.text((8 + j * (cw + 8), 4), lab, fill=(20, 20, 30, 255), font=font)
    for i, (n, b, a, sb, sa) in enumerate(rows):
        y = 22 + i * rh
        for j, im in enumerate((to_rgba(b), grey(b), to_rgba(a), grey(a))):
            can.alpha_composite(up(im, s), (8 + j * (cw + 8), y + (rh - 22 - b.shape[0] * s)))
        tx = 8 + 4 * (cw + 8)
        d.text((tx, y + 10), n, fill=(20, 20, 30, 255), font=font)
        d.text((tx, y + 28), f"spread {sb[0]:.0f} -> {sa[0]:.0f}", fill=(60, 20, 20, 255), font=font)
        d.text((tx, y + 44), f"mean L* {sb[1]:.0f} -> {sa[1]:.0f}", fill=(40, 40, 60, 255), font=font)
    can.save(path)
    return rows


def moves_sheet(raw, done, picks, path, s=3):
    font = px.font(12)
    blocks = []
    for n, t in picks:
        b = dict((k, f) for k, f, _ in raw[n])[t]
        a = dict((k, f) for k, f, _ in done[n])[t]
        blocks.append((f"{n}  {t}", b, a))
    fw, fh = blocks[0][1][0].shape[1], blocks[0][1][0].shape[0]
    maxn = max(len(b[1]) for b in blocks)
    W_ = 2 * maxn * (64 * s + 4) + 30
    H_ = sum(2 * (bl[1][0].shape[0] * s + 4) + 22 for bl in blocks) + 10
    can = Image.new("RGBA", (W_, H_), BG + (255,))
    d = ImageDraw.Draw(can)
    y = 6
    for lab, b, a in blocks:
        d.text((8, y), lab + "   (top: before, bottom: after; left colour, right grey)", fill=(20, 20, 30, 255), font=font)
        y += 18
        h_ = b[0].shape[0] * s
        for r, fr in enumerate((b, a)):
            for i, f in enumerate(fr):
                can.alpha_composite(up(to_rgba(f), s), (8 + i * (f.shape[1] * s + 4), y + r * (h_ + 4)))
                can.alpha_composite(up(grey(f), s), (8 + (maxn + i) * (f.shape[1] * s + 4) + 14, y + r * (h_ + 4)))
        y += 2 * (h_ + 4) + 4
    can.crop((0, 0, W_, y + 4)).save(path)


def gif(raw, done, n, t, path, s=4):
    b = dict((k, (f, ms)) for k, f, ms in raw[n])[t]
    a = dict((k, (f, ms)) for k, f, ms in done[n])[t]
    frames, durs = [], []
    ms = b[1] if isinstance(b[1], list) else [b[1]] * len(b[0])
    for fb, fa, d_ in zip(b[0], a[0], ms):
        c = Image.new("RGBA", (fb.shape[1] * 2 + 4, fb.shape[0]), BG + (255,))
        c.alpha_composite(to_rgba(fb), (0, 0)); c.alpha_composite(to_rgba(fa), (fb.shape[1] + 4, 0))
        frames.append(up(c, s).convert("RGB")); durs.append(d_)
    pal = [f.quantize(colors=96, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for f in frames]
    pal[0].save(path, save_all=True, append_images=pal[1:], duration=durs, loop=0, disposal=1)


PICKS = [("moss_goblin", "attack"), ("moss_goblin", "walk_in"), ("moss_goblin", "death"), ("moss_goblin_big", "attack"),
         ("moss_goblin_small", "stagger"), ("stander", "hurt"), ("vine_slinger", "attack"), ("gear_rat", "attack"), ("rust_fang", "attack_big")]
PICKS_FIELD = [("moss_goblin_field", "walk_in"), ("moss_goblin_big_field", "walk_in"), ("vine_slinger_field", "walk_in"),
               ("stander_field", "walk_in"), ("moss_goblin_top", "walk_in"), ("gear_rat_field", "walk_in"),
               ("moss_goblin_field", "idle"), ("gear_rat_field", "idle_s")]
GIFS = [("moss_goblin", "attack"), ("moss_goblin", "idle"), ("moss_goblin_big", "walk_in"), ("vine_slinger", "attack"),
        ("gear_rat", "attack"), ("moss_goblin_field", "walk_in"), ("rust_fang", "attack_big")]


def sheets(raw, done):
    rows = idle_sheet(raw, done, os.path.join(OUT, "value_after_idle.png"))
    moves_sheet(raw, done, [p for p in PICKS if p[0] in done], os.path.join(OUT, "value_after_moves.png"))
    moves_sheet(raw, done, [p for p in PICKS_FIELD if p[0] in done], os.path.join(OUT, "value_after_moves_field.png"), s=4)
    for n, t in GIFS:
        if n in done:
            gif(raw, done, n, t, os.path.join(OUT, f"value_after_{n}__{t}.gif"))
    with open(os.path.join(OUT, "value_after_numbers.txt"), "w", encoding="utf-8") as fh:
        fh.write("sprite                     spread before -> after   mean L* before -> after\n")
        for n, b, a, sb, sa in rows:
            fh.write(f"{n:26s} {sb[0]:6.0f} -> {sa[0]:<6.0f}        {sb[1]:5.0f} -> {sa[1]:.0f}\n")
    for n, b, a, sb, sa in rows:
        print(f"{n:26s} spread {sb[0]:.0f} -> {sa[0]:.0f}   mean {sb[1]:.0f} -> {sa[1]:.0f}")
