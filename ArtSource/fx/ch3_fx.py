"""ch3_fx.py - chapter 3 「붉은 나무 아래」 FX adapted from PVFX Foundry (nerijs, CC0) - REVIEW ONLY (main request 11-28).

Writes ArtSource/ch3/fx/<name>.aseprite (not Assets: nothing is imported until the user picks) and the overview
ArtSource/previews/ch3/ch3_fx_adapted.png (frames + battle ones next to Riet and the gate statue at real size).
Colours: source colours ranked by luminance onto a ramp of our 40-colour palette (third_party_fx.recolor), alpha 0/255.
Frame times follow FX_LOG: hits 40, big hits 50, dust 60, magic 60, field / ambient loops 80-100.

Run: python ArtSource/fx/ch3_fx.py [build] [sheet]
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

import fxkit as fx
import third_party_fx as T

OUT = os.path.join(fx.px.ROOT, "ArtSource", "ch3", "fx")
SHEET = os.path.join(fx.px.ROOT, "ArtSource", "previews", "ch3", "ch3_fx_adapted.png")
STATUE = os.path.join(fx.px.ROOT, "ArtSource", "third_party", "pixleroy_knight", "src",
                      "PixLeroy-PixelTraps-Pixel Knight", "Trap_SwordsmannTrap_Ambient.png")

LEAF = "iklm"        # dream_bg red leaf: rust1, crimson, red, coral
BLUE = "bABCW"       # engraving-stone blue (same cyan as the colonnade glyphs)
DUST = "34567"       # our fx_dust
STONE = "bcde"       # blue-grey stone chips
GOLD = "ghnW"        # brass -> warm light -> white
FOG = "de7f"         # silver -> fog white


def every(n, step, start=0):
    return list(range(start, n, step))


SHATTER = [2, 3, 4, 5, 6, 8, 10, 12, 14]


# name: dict(w, h, tags=[(tag, eid, picks, ms, ramp)], anchor, kind, note, static=False, mirror=False)
#   kind "field" | "battle" | "ui"; static=True drops pixels that never change (keeps only the light)
FX = {
    # ------------------------------------------------------------------ field
    "fx_red_leaves": dict(w=128, h=128, tags=[("loop", "ambient/falling-leaves", every(96, 1), 80, LEAF)],
                          kind="field", note="falling-leaves, all 96 frames (seamless loop), 80ms; leaves = dream leaf red"),
    "fx_dust_motes": dict(w=72, h=88, tags=[("loop", "ambient/dust-motes", every(32, 1), 80, "567")],
                          kind="field", note="dust-motes, all 32 frames loop, trimmed 96x96 -> 72x88; pale lavender motes"),
    "fx_stone_glow": dict(w=32, h=40, tags=[("loop", "ambient/crystal-glow", every(24, 1), 80, BLUE)],
                          kind="field", static=True, particles=4,
                          note="crystal-glow: crystal body AND its shimmer bands removed, only the rising twinkles kept (24 frames loop)"),
    "fx_fog_bank": dict(w=160, h=32, tags=[("loop", "ambient/fog-bank", every(120, 1), 100, FOG)],
                        kind="field", note="fog-bank, all 120 frames loop @100 (12 s), 160x56 -> 160x32; white fog"),
    "fx_root_rune": dict(w=48, h=48, tags=[("play", "arcane/rune-trap", list(range(10)) + [14, 15, 16, 17, 18], 60, BLUE)],
                         kind="field", note="rune-trap 15 of 19 @60 (big letter-like glyphs 11-14 left out), 64x48 -> 48x48"),
    "fx_door_circle": dict(w=96, h=64, tags=[("play", "arcane/magic-circle", every(20, 1), 80, BLUE)],
                           kind="field", note="magic-circle 20 frames @80, purple -> engraving blue; door opens / altar"),
    # ------------------------------------------------------------------ battle
    "fx_rock_shatter": dict(w=64, h=40, tags=[("play", "impacts/rock-shatter", SHATTER, 50, STONE),
                                              ("gold", "impacts/rock-shatter", SHATTER, 50, GOLD)],
                            kind="battle", anchor="bottom", note="rock-shatter 9 of 18 @50 from the break (whole-rock frames 1-2 left out): play = attack bounces off stone, gold = test passed; bottom = floor, put at the statue's front foot"),
    "fx_statue_slam": dict(w=96, h=48, tags=[("play", "impacts/ground-slam", [0, 1, 2, 3, 4, 6, 8, 10, 12, 14], 50, DUST)],
                           kind="battle", anchor="bottom",
                           note="ground-slam 10 of 19 @50, 128x64 -> 96x48 (outer dust trimmed); our dust colours"),
    "fx_statue_clash": dict(w=48, h=32, tags=[("play", "impacts/metal-clang", [0, 1, 2, 3, 4, 5, 7, 9], 40, None)],
                            kind="battle", note="metal-clang 8 of 13 @40, 48x32; fx_clash_spark colours"),
    "fx_deft_parry": dict(w=64, h=48, tags=[("play", "impacts/parry", [0, 2, 3, 4, 5, 6, 8, 10], 40, "ABCW")],
                          kind="battle", note="parry 8 of 13 @40 (full-white burst frame 2 left out = lighter, 'slides off'), 96x80 -> 64x48; heroine cyan"),
    "fx_kneel_dust": dict(w=80, h=24, tags=[("play", "smoke/landing-dust", [0, 1, 2, 3, 5, 7, 9, 11], 60, DUST)],
                          kind="battle", anchor="bottom", note="landing-dust 8 of 12 @60, 88x46 -> 80x24; fx_dust colours"),
    "fx_card_glint": dict(w=48, h=48, tags=[("loop", "ui/treasure-glint", every(16, 1), 80, GOLD)],
                          kind="ui", note="treasure-glint 16 frames loop @80; big blank card / card reward"),
}


def strip_static(frames, keep=0.9):
    """drop pixels whose colour is the same in >= keep of the frames (the crystal body), keep what flickers."""
    st = np.stack(frames)                                     # n, h, w, 4
    n = len(frames)
    out = [f.copy() for f in frames]
    h, w = st.shape[1:3]
    for y in range(h):
        for x in range(w):
            col = [tuple(int(v) for v in st[i, y, x]) for i in range(n) if st[i, y, x, 3] >= 128]
            if not col:
                continue
            top = max(set(col), key=col.count)
            if col.count(top) >= keep * n:
                for f in out:
                    f[y, x] = 0
    return out


def small_bits(f, max_area):
    """keep only 8-connected opaque blobs of <= max_area pixels (twinkles), drop bigger shapes."""
    a = f[..., 3] >= 128
    h, w = a.shape
    seen = np.zeros_like(a)
    out = f.copy()
    for y in range(h):
        for x in range(w):
            if a[y, x] and not seen[y, x]:
                stack, comp = [(y, x)], []
                seen[y, x] = True
                while stack:
                    cy, cx = stack.pop()
                    comp.append((cy, cx))
                    for dy in (-1, 0, 1):
                        for dx in (-1, 0, 1):
                            ny, nx = cy + dy, cx + dx
                            if 0 <= ny < h and 0 <= nx < w and a[ny, nx] and not seen[ny, nx]:
                                seen[ny, nx] = True
                                stack.append((ny, nx))
                if len(comp) > max_area:
                    for cy, cx in comp:
                        out[cy, cx] = 0
    return out


def make(name):
    r = FX[name]
    out = []
    for tag, eid, picks, ms, ramp in r["tags"]:
        src = T.nerijs(eid)
        if r.get("static"):
            src = strip_static(src)
        if r.get("particles"):
            src = [small_bits(f, r["particles"]) for f in src]
        if r.get("mirror"):
            src = [f[:, ::-1] for f in src]
        if ramp is None:
            ramp = T.used_ramp("fx_clash_spark")
        col = T.recolor(src, ramp)
        used = [col[p] for p in picks]
        x0, y0, x1, y1 = T.bbox(used)
        if r.get("anchor") == "bottom":
            sa, da = ((x0 + x1) // 2, y1), (r["w"] // 2, r["h"])
        else:
            sa, da = ((x0 + x1) // 2, (y0 + y1) // 2), (r["w"] // 2, r["h"] // 2)
        lost = sum(T.lost(c, r["w"], r["h"], sa, da) for c in used)
        tot = sum(int((c >= 0).sum()) for c in used)
        frs = [T.place(c, r["w"], r["h"], sa, da) for c in used]
        out.append((tag, frs, ms, ramp, lost, tot))
    return out


def build(name):
    r = FX[name]
    a = fx.Asset(f"ArtSource/ch3/fx/{name}.aseprite", r["w"], r["h"], ["fx"], preview_bg=fx.BG_WORLD)
    res = make(name)
    for tag, frs, ms, _, _, _ in res:
        a.tag(tag, frs, ms)
    fx.px.export(a, "ch3", previews=False)
    return res


# ------------------------------------------------------------------ overview sheet
def font(sz):
    for f in ("malgun.ttf", "C:/Windows/Fonts/malgun.ttf"):
        try:
            return ImageFont.truetype(f, sz)
        except OSError:
            pass
    return ImageFont.load_default()


def statue(i):
    """PixLeroy knight frame i, flipped to face left; returns (img, body-centre x, feet y) in that image."""
    sh = Image.open(STATUE).convert("RGBA")
    im = sh.crop((i * 128, 0, i * 128 + 128, 128)).transpose(Image.FLIP_LEFT_RIGHT)
    return im, 127 - 46, 95


def place_statue(world, i, x):
    im, cx, fy = statue(i)
    world.alpha_composite(im, (x - cx, 140 - S.GROUND - fy))


def idx_img(idx):
    h, w = idx.shape
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = im.load()
    for y in range(h):
        for x in range(w):
            if idx[y, x] >= 0:
                px[x, y] = fx.RGB[idx[y, x]] + (255,)
    return im


HX, SX = 72, 150          # Riet / statue feet in the battle shots
BATTLE_AT = {             # world point of the FX canvas centre (y up from the bottom), statue frame, statue x
    "fx_rock_shatter": (lambda w, h: (SX - 12, S.GROUND + h / 2 - 1), 0, SX),  # chips fall at the statue's front foot
    "fx_statue_slam": (lambda w, h: (SX - 50, S.GROUND + h / 2 - 1), 8, SX),   # under the sword tip
    "fx_statue_clash": (lambda w, h: (HX + 16, S.GROUND + 18), 5, HX + 40),    # blades meet (statue stepped in)
    "fx_deft_parry": (lambda w, h: (HX + 14, S.GROUND + 14), 7, HX + 40),
    "fx_kneel_dust": (lambda w, h: (SX, S.GROUND + h / 2 - 1), 12, SX),
    "fx_card_glint": (lambda w, h: (HX + 40, S.GROUND + 40), 0, SX),
}


def sheet():
    global S
    import scene_fx as S
    f_t, f_s = font(18), font(13)
    rows = []
    for name, r in FX.items():
        res = make(name)
        for tag, frs, ms, ramp, lost, tot in res:
            s = 3 if r["w"] <= 64 else 2
            ims = []
            n = len(frs)
            show = range(n) if n <= 12 else [round(i * (n - 1) / 11) for i in range(12)]
            for i in show:
                bg = Image.new("RGBA", (r["w"], r["h"]), (28, 26, 46, 255) if r["kind"] != "battle" else fx.BG_WORLD + (255,))
                bg.alpha_composite(idx_img(frs[i]))
                ims.append((i + 1, bg.resize((r["w"] * s, r["h"] * s), Image.NEAREST)))
            if r["kind"] == "field":
                hero = S.load("Characters/heroine_field")["idle_se"][0][0]
                tile = Image.new("RGBA", hero.size, (28, 26, 46, 255))
                tile.alpha_composite(hero)
                ims.insert(0, ("리에트(필드) 같은 배율", tile.resize((hero.width * s, hero.height * s), Image.NEAREST)))
            ramp_s = ramp if isinstance(ramp, str) else "".join(fx.KEYS[k] for k in ramp)
            head = f"{name}  {tag}  {r['w']}x{r['h']}  {n} x {ms}ms  ramp {ramp_s}" + \
                   (f"  (cropped {100 * lost / max(1, tot):.1f}% px)" if lost else "")
            scene = None
            if name in BATTLE_AT and tag in ("play", "loop"):
                at, si, sx = BATTLE_AT[name]
                tiles = []
                for i in ([1, 3, 5] if n > 5 else [0, 2, 4]):
                    w = S.background()
                    place_statue(w, si, sx)
                    S.place_char(w, S.hf("stance", 0), HX)
                    ax, ay = at(r["w"], r["h"])
                    S.place_fx(w, idx_img(frs[min(i, n - 1)]), ax, ay)
                    tiles.append(S.up(w.crop((24, 40, 216, 140)), 2))
                scene = tiles
            rows.append((head, r["note"], ims, scene))
    W = 1500
    H = 40
    for head, note, ims, scene in rows:
        H += 48 + max(i.height for _, i in ims) + 10
        if scene:
            H += scene[0].height + 24
    out = Image.new("RGB", (W, H), (14, 12, 22))
    d = ImageDraw.Draw(out)
    d.text((10, 8), "3장 이펙트 다듬은 것 (PVFX Foundry CC0 → 우리 40색, 검수용 · Assets 밖 ArtSource/ch3/fx/)", font=f_t, fill=(240, 226, 238))
    y = 40
    for head, note, ims, scene in rows:
        d.text((10, y), head, font=f_t, fill=(168, 248, 255))
        d.text((10, y + 24), note, font=f_s, fill=(200, 188, 224))
        y += 48
        x = 10
        for k, im in ims:
            if x + im.width > W - 10:
                break
            out.paste(im.convert("RGB"), (x, y))
            d.text((x + 2, y + 1), str(k), font=f_s, fill=(110, 90, 128))
            x += im.width + 6
        y += max(i.height for _, i in ims) + 10
        if scene:
            d.text((10, y), "크기 비교(240×140 전투 화면 일부 ×2, 리에트 · 문지기 석상 PixLeroy 원본 색):", font=f_s, fill=(224, 178, 92))
            y += 18
            x = 10
            for im in scene:
                out.paste(im.convert("RGB"), (x, y))
                x += im.width + 8
            y += scene[0].height + 6
    os.makedirs(os.path.dirname(SHEET), exist_ok=True)
    out.save(SHEET)
    return SHEET


if __name__ == "__main__":
    args = sys.argv[1:] or ["build", "sheet"]
    if "build" in args:
        for nm in FX:
            res = build(nm)
            print("built", nm, [(t, len(f), ms, f"lost {l}/{tt}") for t, f, ms, _, l, tt in res])
    if "sheet" in args:
        print(sheet())
