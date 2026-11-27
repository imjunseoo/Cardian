"""Chapter 1 NPC field sprites (main 2026-11-24, Docs/CH1_PLAN.md priority 3; looks from Docs/STORY/00_bible.md 4절):
Assets/Art/Characters/npc_moa.aseprite (guild receptionist, ~30, ledger + stamp),
npc_dowin.aseprite (apprentice gunner, 16, straw hair, oversized leather vest, flintlock),
npc_villager_a.aseprite (village farmer). 32x32, layer `body`, feet = bottom centre like heroine_field:
tags idle_se 4x150 (facing screen down-right) and idle_ne 4x150 (up-right, 3/4 back); the game mirrors for sw / nw.
+ idle_s (front) / idle_e (side, facing right) / idle_n (back) 4x150: the character's rotation + field_chars.breathe().
Source: PixelLab create_character v3 (32 px, low top-down — same view and figure height as Riet's field
sprite, 2 generations each) + template breathing-idle (1 per direction) -> ArtSource/pixellab/npc/<name>/.
Colours snapped to the Cardian palette (to_index), clips placed with field_chars.place (no redraw).
Run: python ArtSource/src/field/npc_field.py [--no-build]"""
import sys, os, glob
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
from PIL import Image
from px import *
from pl_import import to_index
from field_chars import place

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "npc")
NPCS = ["moa", "dowin", "villager_a", "torben", "mina", "stall", "helda"]


# v3 draws very dark clothes / hair; plain nearest-colour snapping turned Moa's olive vest and brown hair
# into near-black (her back view was one dark blob). These source colours get a chosen key instead:
# hair / skirt shadows up one step into the plum-brown ramp, the olive vest onto the dark teal ramp.
OVERRIDE = {
    "moa": {"381428": "v", "2b1223": "2", "462235": "v", "532c39": "v", "5f343d": "v", "693d3f": "v",
            "83564c": "u", "81473c": "u", "393223": "o", "24201c": "o", "55512c": "p", "4f4a29": "p",
            "443f25": "p"},
    # Dowin's leather vest came out almost black: its darks go up into the brown ramp
    "dowin": {"441b11": "i", "3c241d": "i", "2e1219": "v", "28100a": "2"},
}


def snap(im, override):
    import numpy as np
    a = np.array(im.convert("RGBA"))
    out = to_index(im)
    for hx, k in override.items():
        rgb = tuple(int(hx[i:i + 2], 16) for i in (0, 2, 4))
        m = (a[..., 3] >= 128) & (a[..., 0] == rgb[0]) & (a[..., 1] == rgb[1]) & (a[..., 2] == rgb[2])
        out[m] = K[k]
    return out


def clip(folder, override=None):
    from heroine import clean_blobs   # drop the odd detached pixel (Mina's back view had one)
    return [clean_blobs(snap(Image.open(p), override or {}), gap=2)
            for p in sorted(glob.glob(os.path.join(SRC, folder, "f*.png")))]


# NPCs made by recolouring another one (no PixelLab): name -> (source NPC, key map)
# stall = the plaza stall keeper (main 2026-11-25, CH1_PLAN 5-4): villager_a's figure with a red hat and a
# teal shirt (the beard / face / boots stay).
RECOLOUR = {"stall": ("villager_a", {"4": "q", "3": "p", "8": "w", "9": "r", "6": "r", "a": "i", "b": "j",
                                     "d": "g", "h": "m", "g": "l"})}


# Helda (main 2026-11-25: chapter 1 ending; bible 4.3 + ch1 script: past sixty, ONE-ARMED old swordsman,
# white hair, a scar) — made from Moa's figure (no PixelLab): hair -> white, the whole outfit -> the master's
# long navy coat, the ledger / stamp she carries gone, and her LEFT hand gone (the sleeve hangs empty).
# All five idles = Moa's rotation stills (+ these edits) + breathe(), like the fixed Riet idles.
HELDA_COLOURS = {"2": "d", "v": "e", "j": "f",           # hair (head rows only, see helda_still)
                 "o": "a", "p": "b", "f": "c", "d": "b", "W": "c", "k": "a", "3": "b", "e": "c"}
HELDA_VIEWS = {   # view -> (rows that are hair, pixels: (x, y, key) after placing on 32x32, '.' = clear)
    "south": (14, [(x, y, ".") for y in range(17, 24) for x in range(22, 26)] +
              [(20, 19, "b"), (21, 19, "b"), (20, 20, "0"), (21, 20, "0"), (22, 18, "0"), (22, 19, "0"),
               (12, 17, "b"), (13, 16, "a"), (14, 17, "b"), (11, 17, "0"), (11, 18, "a"), (12, 18, "a"),
               (13, 18, "a"), (13, 19, "a")]),
    "south-east": (14, [(x, y, ".") for y in range(17, 24) for x in range(21, 25)] +
                   [(20, 18, "b"), (20, 19, "a"), (21, 18, "0"), (21, 19, "0"), (21, 20, "0"),
                    (15, 17, "a"), (16, 17, "b"), (17, 17, "b"), (18, 17, "b"), (16, 19, "b")]),
    "north-east": (14, [(20, 14, "."), (21, 14, "."), (21, 15, "."), (22, 15, "."), (22, 16, "."), (20, 15, "0"),
                        (21, 16, "."), (20, 17, "c"), (22, 18, "c")]),
    "north": (14, [(x, y, ".") for y in range(16, 23) for x in range(5, 10)] +
              [(9, 16, "0"), (9, 17, "0"), (9, 18, "0"), (9, 19, "0"), (9, 20, "0")]),
    "east": (14, [(x, y, ".") for y in range(15, 19) for x in range(19, 23)] +
             [(18, 15, "0"), (18, 16, "0"), (18, 17, "0"), (18, 18, "0")]),
}


# story session 2026-11-25: SHORT white hair (Moa's bun goes) and the left sleeve folded up and pinned
HELDA_SHORT = {
    "south-east": [(x, y, ".") for y in range(10, 14) for x in range(6, 12)] + [(9, 14, "."), (10, 14, "."),
                                                                                  (19, 19, "b"), (20, 18, "h")],
    "east": [(x, y, ".") for y in range(10, 14) for x in range(7, 13)] + [(12, 10, "0"), (10, 14, ".")],
    "north-east": [(x, y, ".") for y in (12, 13) for x in range(10, 20)] +
                  [(12, 12, "0"), (13, 12, "0"), (14, 12, "m"), (15, 12, "m"), (16, 12, "0"), (17, 12, "d"),
                   (18, 12, "m"), (19, 12, "0"), (13, 13, "0"), (14, 13, "m"), (15, 13, "m"), (16, 13, "0"),
                   (17, 13, "0"), (18, 13, "0")] +
                  [(9, 19, "0"), (10, 19, "0"), (11, 19, "0"), (10, 20, "."), (11, 20, "."), (10, 17, "h")],
    "north": [(16, 11, "d"), (17, 11, "d"), (18, 11, "d"), (15, 12, "0"), (16, 12, "m"), (17, 12, "m"),
              (18, 12, "0"), (19, 12, "."), (15, 13, "0"), (16, 13, "m"), (17, 13, "m"), (18, 13, "0"),
              (19, 13, "."), (20, 13, ".")] + [(10, 20, "0"), (11, 20, "0"), (11, 18, "h")],
    "south": [(21, 18, "h")],
}


def helda_still(view):
    from heroine import clean_blobs
    from field_chars import place
    im = clean_blobs(snap(Image.open(os.path.join(SRC, "moa", "rot", view + ".png")), OVERRIDE["moa"]), gap=2)
    f = place([im])[0]
    hair_rows, edits = HELDA_VIEWS[view]
    out = f.copy()
    for k, v in HELDA_COLOURS.items():
        if k in "2vj":
            sel = (f == K[k])
            sel[hair_rows:] = False
            out[sel] = K[v]
        else:
            out[f == K[k]] = K[v]
    low = f == K["v"]                    # the skirt below the hair rows -> the long coat
    low[:hair_rows] = False
    out[low] = K["b"]
    for x, y, k in edits + HELDA_SHORT.get(view, []):
        put(out, x, y, k)
    return out


def helda_tags():
    from field_chars import breathe
    return [(tag, breathe(helda_still(v)), 150) for tag, v in
            (("idle_se", "south-east"), ("idle_ne", "north-east"), ("idle_s", "south"), ("idle_e", "east"),
             ("idle_n", "north"))]


def tags(name):
    from field_chars import breathe
    from heroine import clean_blobs
    if name == "helda":
        return helda_tags()
    if name in RECOLOUR:
        src, m = RECOLOUR[name]
        return [(t, [recolor(f, m) for f in fr], ms) for t, fr, ms in tags(src)]
    ov = OVERRIDE.get(name) or {}
    # every idle = ONE still + breathe() (main 2026-11-25, user: "NPC들 Idle모션도 너무 자글자글거리는데"):
    # idle_se / idle_ne used the PixelLab breathing template, which redraws hair, face and coat every frame
    # (100-220 px changed per frame = flicker). The still = the character's rotation for that direction,
    # or (no rotation saved) the template's first frame. breathe() runs AFTER placing: on the raw 36 px
    # image a head touching row 0 could not be lifted (Dowin's s / e / n idles did not move at all).
    out = []
    for tag, d in (("idle_se", "south-east"), ("idle_ne", "north-east"), ("idle_s", "south"), ("idle_e", "east"),
                   ("idle_n", "north")):
        p = os.path.join(SRC, name, "rot", d + ".png")
        if os.path.exists(p):
            still = clean_blobs(snap(Image.open(p), ov), gap=2)
        elif tag in ("idle_se", "idle_ne"):
            still = clip(f"{name}/{tag}", ov)[0]
        else:
            continue
        out.append((tag, breathe(place([still])[0]), 150))
    return out


def main(build=True, only=None):
    for n in only or NPCS:
        a = Asset(f"Assets/Art/Characters/npc_{n}.aseprite", 32, 32, ["body"], preview_bg=(214, 204, 228))
        for tag, frames, ms in tags(n):
            a.tag(tag, frames, ms)
        export(a, "field", build=build)
        print(n, [t[0] for t in a.tags], len(a.frames), "frames")


if __name__ == "__main__":
    args = [x for x in sys.argv[1:] if not x.startswith("--")]
    main("--no-build" not in sys.argv, args or None)
