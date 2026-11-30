"""Tower loot + artifact icons (main 2026-11-30, GDD_TOWER phase 2). Source: Cainos "Pixel Art Icon Pack - RPG"
(ArtSource/third_party/cainos_icons_rpg, free for commercial use, modifying OK, no credit needed, NO redistribution).
Each 32x32 icon is repainted into the Cardian 40-colour palette:
  1. drop the pack's 1px white sticker rim,
  2. optional hue turn (red leaf from the feather, navy thread from the spool, amber bead from the pearl),
  3. every colour -> nearest palette colour in OKLab (dark-ink pixels pinned to 0/1),
  4. the outer ring becomes our ink outline 0.
Out: Assets/Art/UI/ui_loot.aseprite and ui_relics.aseprite, ONE LAYER PER ICON (layer = id without loot_/art_), like
ui_items. The game looks for sprites `ui_loot/<layer>` and `ui_relics/<layer>` (AsepriteImportDefaults splits layers).
Run: python ArtSource/src/items/loot_icons.py [--no-build]"""
import sys, os, colorsys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *

SRC = os.path.join(ART_SRC, "third_party", "cainos_icons_rpg", "src")

# layer -> (pack file, hue turn in degrees or None, saturation scale)
LOOT = {
    "copper_coin": ("Misc/Copper Coin", None, 1.0),
    "slime_gel": ("Monster Part/Slime Gel", None, 1.0),
    "feather": ("Monster Part/Feather", None, 1.0),
    "rusty_gear": ("Misc/Gear", 25, 0.9, "steel"),
    "silver_coin": ("Misc/Silver Coin", None, 1.0, "steel"),
    "iron_key": ("Misc/Iron Key", None, 1.0, "steel"),
    "monster_eye": ("Monster Part/Monster Eye", None, 1.0),
    "rune_stone": ("Misc/Rune Stone", None, 1.0),
    "pearl": ("Ore & Gem/Pearl", None, 1.0, "fog"),
    "cut_ruby": ("Ore & Gem/Cut Ruby", None, 1.0),
    "knife": ("Weapon & Tool/Knife", None, 1.0, "steel"),
    "scroll": ("Misc/Scroll", None, 1.0),
    "wine": ("Food/Wine", None, 1.0),
    "candle": ("Misc/Candle", None, 1.0),
    "silver_ingot": ("Ore & Gem/Silver Ingot", None, 1.0, "steel"),
    "gold_ingot": ("Ore & Gem/Golden Ingot", None, 1.0),
    "skull": ("Monster Part/Skull", None, 1.0, "fog"),
    "old_book": ("Misc/Book 3", None, 1.0),
    "iron_helmet": ("Equipment/Iron Helmet", None, 1.0, "steel"),
    "monster_egg": ("Monster Part/Monster Egg", None, 1.0),
    "chest": ("Misc/Chest", None, 1.0, "fog@0.025"),
}

RELICS = {
    "whetstone": ("Ore & Gem/Silver Ingot", None, 0.6, "steel"),
    "moss_charm": ("Ore & Gem/Emerald", None, 1.0),
    "bark_guard": ("Material/Wooden Plank", None, 1.0, "fog@0.025"),
    "old_buckle": ("Equipment/Belt", None, 1.0),
    "chain_ring": ("Material/Rope", None, 0.25, "steel"),
    "sand_glass": ("Ore & Gem/Silver Nugget", None, 1.0, "fog@0.025"),
    "red_leaf": ("Monster Part/Feather", -40, 4.0),
    "root_bead": ("Ore & Gem/Pearl", -10, 3.0),
    "stone_skin": ("Equipment/Bag", None, 0.5),
    "quiet_bell": ("Misc/Lantern", None, 1.0, "steel"),
    "blank_shard": ("Ore & Gem/Diamond", None, 1.0, "steel"),
    "ordin_thread": ("Material/String", 200, 2.2),
    # 11-30 추가: 치명타 · 방어도(높은 등급)
    "arrowhead": ("Weapon & Tool/Arrow", None, 1.0, "steel"),
    "obsidian": ("Ore & Gem/Obsidian", None, 1.0),
    "gold_edge": ("Weapon & Tool/Golden Sword", None, 1.0),
    "root_ward": ("Weapon & Tool/Iron Shield", None, 1.0, "steel"),
    "moss_shell": ("Weapon & Tool/Wooden Shield", None, 1.0, "fog@0.025"),
    "ordin_seal": ("Weapon & Tool/Sapphire Staff", None, 1.0, "steel"),
}


# ---------------------------------------------------------------- colour
def _srgb_to_lin(c):
    c = c / 255.0
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def oklab(rgb):
    r, g, b = [_srgb_to_lin(np.asarray(rgb, dtype=float)[..., i]) for i in range(3)]
    l = 0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b
    m = 0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b
    s = 0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b
    l, m, s = np.cbrt(l), np.cbrt(m), np.cbrt(s)
    return np.stack([0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                     1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                     0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s], -1)


PAL = oklab(np.array(RGB, dtype=float))
PL = PAL[:, 0]

# colour families (dark -> light); a pixel picks the family by OKLab hue / chroma, then the key by lightness
RAMP = {
    "red": "0klmn", "red_m": "0vuts",
    "brown": "0ijghn", "brown_m": "0vigh",
    "gold": "0ighn", "gold_m": "024ghn7",
    "lime": "0oyzx", "green": "0opqrwx",
    "cyan": "0aABC", "cyan_m": "0opqrwx",
    "blue": "0abAC", "blue_m": "0abcdef",
    "purple": "012345", "pink": "0v98",
    "fog": "01234567", "steel": "01abcdef",
}


def family(L, C, h, neutral):
    neutral, _, th = neutral.partition("@")          # "fog@0.03" = own neutral threshold
    if C < (float(th) if th else 0.085 if neutral == "steel" else 0.05):
        return neutral
    m = C < 0.07
    if h >= 345 or h < 40:
        return "red_m" if m else "red"
    if h < 75:
        return "brown_m" if m else "brown"
    if h < 115:
        return "gold_m" if m else "gold"
    if h < 140:
        return "lime"
    if h < 175:
        return "green"
    if h < 235:
        return "cyan_m" if m else "cyan"
    if h < 290:
        return "blue_m" if m else "blue"
    if h < 330:
        return "purple"
    return "pink"


def nearest(rgb, neutral="fog"):
    lab = oklab(np.array(rgb, dtype=float))
    L, a, b = float(lab[0]), float(lab[1]), float(lab[2])
    C = (a * a + b * b) ** 0.5
    h = (np.degrees(np.arctan2(b, a)) + 360) % 360
    keys = RAMP[family(L, C, h, neutral)]
    best = min(keys, key=lambda k: abs(PL[K[k]] - L))
    return K[best]


def turn(rgb, hue, sat):
    r, g, b = [v / 255.0 for v in rgb]
    h, l, s = colorsys.rgb_to_hls(r, g, b)
    if hue is not None:
        h = (h + hue / 360.0) % 1.0
    s = min(1.0, s * sat)
    r, g, b = colorsys.hls_to_rgb(h, l, s)
    return (r * 255, g * 255, b * 255)


def load(rel, hue=None, sat=1.0, neutral="fog"):
    im = np.array(Image.open(os.path.join(SRC, rel + ".png")).convert("RGBA"))
    h, w = im.shape[:2]
    alpha = im[..., 3] > 0
    white = (im[..., 0] >= 245) & (im[..., 1] >= 245) & (im[..., 2] >= 245) & alpha

    def edge_mask(a):
        e = np.zeros_like(a)
        p = np.pad(~a, 1, constant_values=True)
        for dy, dx in ((0, 1), (2, 1), (1, 0), (1, 2)):
            e |= p[dy:dy + h, dx:dx + w]
        return a & e

    for _ in range(2):                     # the rim is 1px; a second pass eats white corners
        rim = white & edge_mask(alpha)
        alpha = alpha & ~rim
        white = white & ~rim
    out = blank(w, h)
    cache = {}
    for y in range(h):
        for x in range(w):
            if not alpha[y, x]:
                continue
            c = tuple(int(v) for v in im[y, x, :3])
            key = (c, hue, sat)
            if key not in cache:
                cc = turn(c, hue, sat) if (hue is not None or sat != 1.0) else c
                cache[key] = nearest(cc, neutral)
            out[y, x] = cache[key]
    ring = edge_mask(out >= 0)
    out[ring] = K["0"]
    return out


def build_set(table, out_rel, cat, build):
    imgs = {n: load(*v) for n, v in table.items()}
    a = Asset(out=out_rel, w=32, h=32, layers=list(imgs))
    a.add(imgs, 100)
    if build:
        export(a, cat, build=True, previews=False)
    return imgs


def sheet(imgs_by_set, out, s=3):
    names = [(k, n, img) for k, d in imgs_by_set.items() for n, img in d.items()]
    cols = 11
    cw, ch = 32 * s * 2 + 14, 32 * s + 18
    rows = (len(names) + cols - 1) // cols
    canvas = Image.new("RGBA", (cols * cw, rows * ch), (52, 48, 62, 255))
    from PIL import ImageDraw
    dr = ImageDraw.Draw(canvas)
    f = font(10)
    tables = {"loot": LOOT, "relics": RELICS}
    for i, (k, n, img) in enumerate(names):
        x, y = (i % cols) * cw + 4, (i // cols) * ch + 2
        src = Image.open(os.path.join(SRC, tables[k][n][0] + ".png")).convert("RGBA").resize((32 * s, 32 * s), Image.NEAREST)
        canvas.alpha_composite(src, (x, y))
        canvas.alpha_composite(to_rgba(img).resize((32 * s, 32 * s), Image.NEAREST), (x + 32 * s + 4, y))
        dr.text((x, y + 32 * s + 2), ("R " if k == "relics" else "") + n, fill=(235, 235, 235, 255), font=f)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    canvas.save(out)
    print("preview:", out)


def main(build=True):
    loot = build_set(LOOT, "Assets/Art/UI/ui_loot.aseprite", "items", build)
    rel = build_set(RELICS, "Assets/Art/UI/ui_relics.aseprite", "items", build)
    sheet({"loot": loot, "relics": rel}, os.path.join(PREVIEWS, "items", "loot_relics.png"))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
