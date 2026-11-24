"""Chapter 1 NPC field sprites (main 2026-11-24, Docs/CH1_PLAN.md priority 3; looks from Docs/STORY/00_bible.md 4절):
Assets/Art/Characters/npc_moa.aseprite (guild receptionist, ~30, ledger + stamp),
npc_dowin.aseprite (apprentice gunner, 16, straw hair, oversized leather vest, flintlock),
npc_villager_a.aseprite (village farmer). 32x32, layer `body`, feet = bottom centre like heroine_field:
tags idle_se 4x150 (facing screen down-right) and idle_ne 4x150 (up-right, 3/4 back); the game mirrors for sw / nw.
Source: PixelLab create_character v3 (32 px, low top-down — same view and figure height as Riet's field
sprite, 2 generations each) + template breathing-idle (1 per direction) -> ArtSource/pixellab/npc/<name>/.
Colours snapped to the Cardian palette (to_index), clips placed with field_chars.place (no redraw).
Run: python ArtSource/src/field/npc_field.py [--no-build]"""
import sys, os, glob
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from PIL import Image
from px import *
from pl_import import to_index
from field_chars import place

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "npc")
NPCS = ["moa", "dowin", "villager_a"]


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
    return [snap(Image.open(p), override or {}) for p in sorted(glob.glob(os.path.join(SRC, folder, "f*.png")))]


def tags(name):
    ov = OVERRIDE.get(name)
    return [("idle_se", place(clip(f"{name}/idle_se", ov)), 150), ("idle_ne", place(clip(f"{name}/idle_ne", ov)), 150)]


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
