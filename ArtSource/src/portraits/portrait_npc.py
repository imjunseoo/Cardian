"""Chapter 1 NPC portraits for the dialog box (main 2026-11-24 priority 4; size from UI_SPEC 11-1):
Assets/Art/Portraits/portrait_moa.aseprite, portrait_dowin.aseprite — 112x112 like Riet, transparent,
bust from the chest up, face turned to the RIGHT (the lines are on the right of the portrait).
Tag neutral = 2 frames (open 3000 ms / blink 120 ms), the same as portrait_heroine.
Source: PixelLab create_image_pro 112 (Cardian palette, Riet's portrait as the style / framing reference,
4 candidates each) -> ArtSource/pixellab/npc/<name>_pN.png. The AI put a white strip under the bust
(rows 105-107) and left rows 108-111 empty: the strip goes and the picture moves down 7 px so the bust
reaches the frame bottom like Riet's. Blink drawn here: the eye opening is filled with skin and a closed
lid line is drawn across its lower middle (corners 1 px higher).
Run: python ArtSource/src/portraits/portrait_npc.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
from pl_import import to_index

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "npc")
SHIFT = 7

# name -> (candidate, skin key, keys kept inside the eye boxes, eyes: [(x0, x1, y0, y1, line row, lash key)])
# boxes / rows are in the candidate's own coordinates (before the 7 px shift)
NPC = {
    "moa": ("moa_p0", "s", "stgh", [(51, 61, 48, 52, 51, "1"), (71, 78, 48, 53, 51, "1")]),
    "dowin": ("dowin_p0", "n", "ntsigh", [(52, 62, 44, 50, 48, "0"), (72, 78, 44, 50, 48, "0")]),
}


def base(src):
    img = to_index(Image.open(os.path.join(SRC, src + ".png")))
    img[105:] = T                                   # white strip + empty rows
    out = np.full_like(img, T)
    out[SHIFT:] = img[:112 - SHIFT]
    return out


def blink(img, skin, keep, eyes):
    out = img.copy()
    kk = [K[k] for k in keep]
    for x0, x1, y0, y1, row, lash in eyes:
        y0, y1, row = y0 + SHIFT, y1 + SHIFT, row + SHIFT
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if out[y, x] >= 0 and out[y, x] not in kk:
                    out[y, x] = K[skin]
        for x in range(x0 + 1, x1):
            out[row, x] = K[lash]
        out[row - 1, x0 + 1] = K[lash]              # corners lift a little
        out[row - 1, x1 - 1] = K[lash]
    return out


# small fixes after the shift: a 2x2 near-black spot sat in the middle of Moa's hair like a hole
PATCH = {"moa": [(64, 25, "v"), (65, 25, "v"), (64, 26, "v"), (65, 26, "v")]}


def frames(name):
    src, skin, keep, eyes = NPC[name]
    b = base(src)
    for x, y, k in PATCH.get(name, []):
        put(b, x, y, k)
    return [("neutral", [b, blink(b, skin, keep, eyes)], [3000, 120])]


def preview(out):
    """both portraits (open / blink) on the dialog's dusk portrait background (UI session's preview png)"""
    bgp = os.path.join(ROOT, "ArtSource", "ui", "previews", "ui", "ui_portrait_bg.png")
    bg = Image.open(bgp).convert("RGBA") if os.path.exists(bgp) else Image.new("RGBA", (112, 112), (74, 58, 94, 255))
    bg = bg.resize((112, 112), Image.NEAREST) if bg.size != (112, 112) else bg
    s = 3
    sheet = Image.new("RGBA", (4 * (112 * s + 8) + 8, 112 * s + 16), (20, 18, 34, 255))
    i = 0
    for n in NPC:
        for img in frames(n)[0][1]:
            c = bg.copy()
            c.alpha_composite(to_rgba(img))
            sheet.alpha_composite(c.resize((112 * s, 112 * s), Image.NEAREST), (8 + i * (112 * s + 8), 8))
            i += 1
    sheet.save(out)
    return out


def main(build=True):
    for n in NPC:
        a = Asset(f"Assets/Art/Portraits/portrait_{n}.aseprite", 112, 112, ["portrait"], preview_bg=(74, 58, 94))
        for tag, fr, durs in frames(n):
            a.tag(tag, fr, durs)
        export(a, "portraits", build=build, s=3)
        print(n, [t[0] for t in a.tags])
    print(preview(os.path.join(PREVIEWS, "portraits", "npc_portraits_on_bg.png")))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
