"""ch3_burst.py - fx_statue_burst: the gate statue bursts into stone powder (ch3 boss finale, main request 11-28).

REVIEW ONLY -> ArtSource/ch3/fx/fx_statue_burst.aseprite (not Assets). Layers from PVFX Foundry (nerijs, CC0), each recoloured
on its own ramp and stacked back -> front:
  ash mark     round flat ash patch on the floor, fades in under the cloud  2 4 d e   -> stays: tag `mark` (hold it)
  smoke-bomb   big ASH cloud on the floor that spreads and settles           1 2 4 d e (grey, unlike the white fade of fx_death)
  death-poof   the "pop" on the body: flash -> puff -> breaks apart          2 4 d e 7
               its tiny late bits (<= 5 px) become rising gold motes         h n W  (= the reward card's glint)
  red leaves   6 leaves (falling-leaves shapes) blown out, tumbling, sinking i k l m (= fx_red_leaves)
  rock-shatter chips only (blobs <= 16 px), spraying out from mid-body       statue stone 1 2 4 5
  shockwave    flat ring on the floor, frames 1-3                            4 d e 7
Frame 1 = white flash (7 W) over the whole body. Story (11-28): the powder is ASH GREY, a few red leaves fly, a round ash
mark stays where the statue stood (continues into the field's "where the statue was").
Canvas 80x72, centre = E(0,+28) (floor = canvas row 64). Statue (ArtSource/ch3/gate_statue.aseprite): 112x80, feet (56,79),
standing height 48 -> the canvas covers the whole body + 16 px of cloud above it.

Previews (ArtSource/previews/ch3/): statue_burst_check.png (frames over the statue, x3, and in the battle screen with Riet),
statue_burst.gif (battle screen x3, real time). If gate_statue has a `burst` tag the preview plays it with its break frame
(biggest drop in body pixels) on FX frame 1; until then it shows `idle` and hides the statue on FX frame 2.

Run: python ArtSource/fx/ch3_burst.py
"""
import json
import os
import subprocess

import numpy as np
from PIL import Image, ImageDraw

import fxkit as fx
import third_party_fx as T
from ch3_fx import small_bits, idx_img, font

W, H = 80, 72
FLOOR = 64                       # canvas row of the floor line
CX, BODY_Y = 40, 40              # body centre in the canvas (floor - 24)
NAME = "fx_statue_burst"
STATUE_ASE = os.path.join(fx.px.ROOT, "ArtSource", "ch3", "gate_statue.aseprite")
PREV = os.path.join(fx.px.ROOT, "ArtSource", "previews", "ch3")

# output frame -> source frame per layer (None = layer off), and ms. Frame 1 = white flash: the death-poof puff
# (source 3) painted 7/W + the small-explosion white burst on the floor + the first ring.
TIMELINE = [
    # poof  cloud  chips  ring   ms
    ("F",  None,  None,  0,     40),
    (3,    3,     3,     1,     40),
    (4,    4,     4,     2,     50),
    (5,    5,     5,     None,  50),
    (6,    6,     6,     None,  60),
    (7,    8,     7,     None,  60),
    (8,    10,    8,     None,  70),
    (9,    12,    9,     None,  70),
    (10,   14,    10,    None,  80),
    (11,   16,    12,    None,  80),
    (12,   18,    None,  None,  90),
    (None, 19,    None,  None,  100),
]
GOLD_FROM = 5          # output frame index (0-based) from which the tiny poof bits are gold motes
ASH_CLOUD, ASH_POOF, ASH_RING = "124de", "24de7", "4de7"     # ash: purple-grey 2 4 + blue-grey d e read as grey together
MARK_REVEAL = {7: 0.25, 8: 0.45, 9: 0.65, 10: 0.85, 11: 1.0}     # output frame -> share of the ash mark shown
LEAF_V = [(-0.13, -0.10), (0.13, -0.08), (-0.07, -0.16), (0.08, -0.15), (0.15, 0.0), (-0.15, -0.02)]   # px/ms


def comps(idx, lo, hi):
    """8-connected blobs of opaque pixels with lo <= area <= hi, each cropped to its bbox."""
    a = idx >= 0
    h, w = a.shape
    seen = np.zeros_like(a)
    out = []
    for y in range(h):
        for x in range(w):
            if a[y, x] and not seen[y, x]:
                st, cp = [(y, x)], []
                seen[y, x] = True
                while st:
                    cy, cx = st.pop()
                    cp.append((cy, cx))
                    for dy in (-1, 0, 1):
                        for dx in (-1, 0, 1):
                            ny, nx = cy + dy, cx + dx
                            if 0 <= ny < h and 0 <= nx < w and a[ny, nx] and not seen[ny, nx]:
                                seen[ny, nx] = True
                                st.append((ny, nx))
                if lo <= len(cp) <= hi:
                    ys, xs = zip(*cp)
                    sub = np.full((max(ys) - min(ys) + 1, max(xs) - min(xs) + 1), -1, np.int16)
                    for cy, cx in cp:
                        sub[cy - min(ys), cx - min(xs)] = idx[cy, cx]
                    out.append(sub)
    return out


def leaf_shapes():
    from ch3_fx import LEAF
    col = T.recolor(T.nerijs("ambient/falling-leaves"), LEAF)
    seen, shapes = set(), []
    for f in col[::8]:
        for c in comps(f, 5, 14):
            key = c.tobytes() + bytes(c.shape)
            if key not in seen:
                seen.add(key)
                shapes.append(c)
    return shapes[:12]


def leaf_frame(shapes, t, k):
    """the 6 blown leaves t ms after the pop, k = output frame index (picks the tumbling shape)."""
    import math
    f = fx.blank(W, H)
    tau = 220.0
    for li, (vx, vy) in enumerate(LEAF_V):
        e = tau * (1 - math.exp(-t / tau))
        x = CX + vx * e + 1.5 * math.sin(t / 70.0 + li)
        y = min(FLOOR - 2, BODY_Y - 4 + vy * e + 0.00008 * t * t)
        sh = shapes[(li * 3 + k) % len(shapes)]
        fx.px.blit(f, sh, int(round(x - sh.shape[1] / 2)), int(round(y - sh.shape[0] / 2)))
    return f


def ash_mark(share=1.0):
    """flat round ash patch on the floor (side view of a circle): rim 4/2, inside d with e flecks, a few loose d specks."""
    rng = np.random.default_rng(7)
    f = fx.blank(W, H)
    rx, ry = 22.0, 3.6
    for y in range(FLOOR - 5, min(H, FLOOR + 6)):
        for x in range(W):
            u, v = rng.random(), rng.random()
            r = ((x - CX) / rx) ** 2 + ((y - FLOOR) / ry) ** 2
            key = None
            if r <= 0.55:
                key = "e" if v < 0.15 else ("d" if v < 0.75 else None)
            elif r <= 1.0:
                key = "4" if v < 0.8 else "2"
            elif r <= 1.5 and v < 0.18:
                key = "d"
            if key and u < share:
                f[y, x] = fx.KEYS.index(key)
    return f


def layer(eid, ramp, src_pt, dst_pt, filt=None):
    frames = T.nerijs(eid)
    if filt:
        frames = [filt(f) for f in frames]
    col = T.recolor(frames, ramp)
    return [T.place(c, W, H, src_pt, dst_pt) for c in col]


def poof_layers():
    """death-poof split into its body (dust ramp) and its tiny bits; late tiny bits -> gold motes."""
    src = T.nerijs("impacts/death-poof")
    bits = [small_bits(f, 5) for f in src]
    body = [np.where((b[..., 3:4] >= 128), 0, f).astype(np.uint8) for f, b in zip(src, bits)]
    piv, dst = (24, 28), (CX, BODY_Y)
    body_c = [T.place(c, W, H, piv, dst) for c in T.recolor(body, ASH_POOF)]   # ash grey puff
    bits_w = [T.place(c, W, H, piv, dst) for c in T.recolor(bits, "de7")]       # early sparkle = pale ash
    bits_g = [T.place(c, W, H, piv, dst) for c in T.recolor(bits, "hnW")]      # late motes = gold
    return body_c, bits_w, bits_g


def make():
    cloud = layer("smoke/smoke-bomb", ASH_CLOUD, (32, 50), (CX, FLOOR + 1))
    chips = layer("impacts/rock-shatter", "1245", (30, 44), (CX, BODY_Y + 8), filt=lambda f: small_bits(f, 16))
    ring = layer("impacts/shockwave-ring", ASH_RING, (60, 30), (CX, FLOOR))
    shapes = leaf_shapes()
    body, bits_w, bits_g = poof_layers()
    flash_puff = [T.place(c, W, H, (24, 28), (CX, BODY_Y)) for c in T.recolor(T.nerijs("impacts/death-poof"), "7W")]
    flash_floor = layer("explosions/small-explosion", "7W", (32, 57), (CX, FLOOR))
    out, durs, t = [], [], 0
    for i, (p, c, k, r, ms) in enumerate(TIMELINE):
        f = fx.blank(W, H)
        mark = [ash_mark(MARK_REVEAL[i])] if i in MARK_REVEAL else [None]
        leaves = [leaf_frame(shapes, t - TIMELINE[0][4], i)] if i >= 1 else [None]
        if p == "F":
            stack = ((ring, r), (flash_floor, 1), (flash_puff, 2), (bits_w, 1))
        else:
            stack = ((mark, 0), (cloud, c), (body, p), (bits_g if i >= GOLD_FROM else bits_w, p), (leaves, 0),
                     (chips, k), (ring, r))
        for lay, j in stack:
            if j is None or lay[j] is None:
                continue
            m = lay[j] >= 0
            f[m] = lay[j][m]
        out.append(f)
        durs.append(ms)
        t += ms
    return out, durs, ash_mark(1.0)


def build():
    frs, durs, mark = make()
    a = fx.Asset(f"ArtSource/ch3/fx/{NAME}.aseprite", W, H, ["fx"], preview_bg=fx.BG_WORLD)
    a.tag("play", frs, durs)
    a.tag("mark", [mark], 1000)          # the ash mark that stays: hold this frame after `play`
    fx.px.export(a, "ch3", previews=False)
    return frs, durs, mark


# ------------------------------------------------------------------ previews
def statue_tags():
    tmp = os.path.join(fx.FX_DIR, "tmp", "_third_party")
    os.makedirs(tmp, exist_ok=True)
    js, png = os.path.join(tmp, "gate_statue.json"), os.path.join(tmp, "gate_statue.png")
    subprocess.run([fx.px.ASEPRITE, "-b", "--list-tags", STATUE_ASE, "--data", js, "--format", "json-array",
                    "--sheet", png, "--sheet-type", "horizontal"], check=True, capture_output=True)
    d = json.load(open(js, encoding="utf-8"))
    sh = Image.open(png).convert("RGBA")
    fr = [(sh.crop((f["frame"]["x"], f["frame"]["y"], f["frame"]["x"] + f["frame"]["w"], f["frame"]["y"] + f["frame"]["h"])),
           f["duration"]) for f in d["frames"]]
    return {t["name"]: fr[t["from"]:t["to"] + 1] for t in d["meta"]["frameTags"]}


BREAK = 8      # gate_statue `burst` frame (1-based) the flash lands on: the glowing body first splits (main 11-28)


def statue_track(tags, n_fx, fx_ms):
    """statue per FX frame, by real time. Returns (pre [(img, ms)], during [img per FX frame], note).
    The statue keeps its own frame times after the break (8 60 / 9 70 / 10 90 / 11 hold), so its flying pieces sit
    inside the powder cloud."""
    if "burst" in tags:
        b = tags["burst"]
        brk = BREAK - 1
        pre = [(im, ms) for im, ms in b[:brk]]
        starts, t = [], 0
        for im, ms in b[brk:]:
            starts.append(t)
            t += ms
        during, t = [], 0
        for ms in fx_ms:
            k = max(i for i, s0 in enumerate(starts) if s0 <= t)
            during.append(b[brk + k][0])
            t += ms
        lead = sum(ms for _, ms in pre)
        return pre, during, f"statue `burst` frame {BREAK} (tag start +{lead}ms) = FX frame 1"
    idle = tags["idle"][0][0]
    return [(idle, 160)] * 3, [idle] + [None] * (n_fx - 1), "no `burst` tag yet: statue = `idle`, hidden from FX frame 2"


def scene(statue_img, fx_img, bg):
    import scene_fx as S
    w = bg.copy()
    S.place_char(w, S.hf("stance", 0), 72)
    if statue_img is not None:
        S.place_char(w, statue_img, 168)
    if fx_img is not None:
        S.place_fx(w, fx_img, 168, S.GROUND + 28)
    return w


def previews(frs, durs, mark):
    import scene_fx as S
    tags = statue_tags()
    pre, during, note = statue_track(tags, len(frs), durs)
    try:
        bg = S.load("Environment/colonnade_bg")
        bg = list(bg.values())[0][0][0].convert("RGBA")
    except Exception:
        bg = S.background()
    fxi = [idx_img(f) for f in frs]
    mark_img = idx_img(mark)
    # GIF: 3 statue frames, the burst, then the ash mark held 900 ms
    gif, gd = [], []
    gif.append(scene(tags["idle"][0][0], None, bg)); gd.append(400)
    for im, ms in pre:
        gif.append(scene(im, None, bg)); gd.append(ms)
    for i, (f, ms) in enumerate(zip(fxi, durs)):
        gif.append(scene(during[i], f, bg)); gd.append(ms)
    gif.append(scene(during[-1], mark_img, bg)); gd.append(900)
    up = [S.up(g, 3).convert("RGB") for g in gif]
    pal = [u.quantize(colors=128, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for u in up]
    gp = os.path.join(PREV, "statue_burst.gif")
    pal[0].save(gp, save_all=True, append_images=pal[1:], duration=gd, loop=0, disposal=1, optimize=False)
    # check sheet: row 1 FX alone (x3), row 2 over the statue (x3), row 3 battle screen crops (x2)
    s = 3
    cells1, cells2 = [], []
    fxi = fxi + [mark_img]
    during = list(during) + [during[-1]]
    labels = [f"{i + 1}  {ms}ms" for i, ms in enumerate(durs)] + ["mark (유지)"]
    for i, f in enumerate(fxi):
        c = Image.new("RGBA", (W, H), fx.BG_WORLD + (255,))
        c.alpha_composite(f)
        cells1.append(c.resize((W * s, H * s), Image.NEAREST))
        st = Image.new("RGBA", (112, 88), fx.BG_WORLD + (255,))
        img = during[i]
        if img is not None:
            st.alpha_composite(img, (0, 0))
        st.alpha_composite(f, (56 - W // 2, 79 - FLOOR))
        cells2.append(st.crop((16, 0, 96, 88)).resize((80 * s, 88 * s), Image.NEAREST))
    picks = [0, 1, 3, 5, 8, 12]
    cells3 = [S.up(scene(during[i], fxi[i], bg).crop((40, 30, 220, 140)), 2) for i in picks]
    f_t, f_s = font(18), font(13)
    per = 6
    Wd = 20 + per * (cells2[0].width + 6)
    rows1 = (len(cells1) + per - 1) // per
    Hd = 60 + rows1 * (cells1[0].height + 22) + rows1 * (cells2[0].height + 22) + 2 * (cells3[0].height + 10) + 40
    out = Image.new("RGB", (max(Wd, 3 * (cells3[0].width + 8) + 20), Hd), (14, 12, 22))
    d = ImageDraw.Draw(out)
    d.text((10, 8), f"{NAME}  {W}x{H}  play {len(frs)}프레임 {sum(durs)}ms  중심 E(0,+28)  ·  ms {durs}", font=f_t, fill=(168, 248, 255))
    d.text((10, 32), "섬광·고리 → 잿빛 가루 구름 + 붉은 잎 + 조각 → 가라앉음 → 금빛 알갱이 위로 → 둥근 잿빛 자국(mark)  |  " + note,
           font=f_s, fill=(200, 188, 224))
    y = 56
    for r in range(rows1):
        x = 10
        for i in range(r * per, min(len(cells1), (r + 1) * per)):
            out.paste(cells1[i].convert("RGB"), (x, y + 16))
            d.text((x + 2, y), labels[i], font=f_s, fill=(224, 178, 92))
            x += cells2[0].width + 6
        y += cells1[0].height + 22
        x = 10
        for i in range(r * per, min(len(cells2), (r + 1) * per)):
            out.paste(cells2[i].convert("RGB"), (x, y + 4))
            x += cells2[0].width + 6
        y += cells2[0].height + 22
    d.text((10, y), "전투 화면(240×140 일부 ×2): 리에트 72 · 석상 168, 프레임 1 2 4 6 9 · mark", font=f_s, fill=(224, 178, 92))
    y += 18
    for k, c in enumerate(cells3):
        out.paste(c.convert("RGB"), (10 + (k % 3) * (c.width + 8), y + (k // 3) * (c.height + 8)))
    cp = os.path.join(PREV, "statue_burst_check.png")
    out.save(cp)
    return cp, gp, note


if __name__ == "__main__":
    frs, durs, mark = build()
    print("built", NAME, len(frs), "frames", sum(durs), "ms + mark")
    print(*previews(frs, durs, mark), sep="\n")
