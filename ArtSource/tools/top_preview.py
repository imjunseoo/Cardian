"""Render the field prototype map (same Rows as IsoField.cs) in TOP-DOWN 3/4 with the top_* art, and put it
next to the isometric render for comparison. Rules assumed for the game: cell (gx, gy) = 16x16 at
(gx*16, gy*16); a raised cell (height h half-cells) draws its top h*8 px higher and h top_wall rows
(16x8) under it; rows are drawn top to bottom and the standing things / characters of a row right
after its tiles (bottom centre 2 px above the cell bottom); ground variants mixed per cell by hash.
python ArtSource/tools/top_preview.py  -> ArtSource/previews/field/top_vs_iso.png, top_closeup.png"""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from PIL import Image, ImageDraw
from px import ROOT, to_rgba
from iso_preview import ROWS, HEIGHT, variant_index, shadow


def render_top(art, hero=None, foe=None):
    H_, W_ = len(ROWS), len(ROWS[0])
    top_pad = 24
    can = Image.new("RGBA", (W_ * 16 + 8, H_ * 16 + top_pad + 8), (35, 44, 78, 255))
    ox, oy = 4, top_pad

    def pick(base, gx, gy):
        vs = [v for v in (base, base + "_b", base + "_c") if v in art]
        return art[vs[variant_index(gx, gy, len(vs))]]

    for gy in range(H_):
        for gx in range(W_):
            c = ROWS[gy][gx]
            if c == " ":
                continue
            h = HEIGHT.get(c, 0)
            x, y = ox + gx * 16, oy + gy * 16
            base = ("top_water" if c == "~" else "top_bridge" if c == "B" else "top_path" if c == "=" else
                    "top_stone" if h > 0 else "top_grass_flower" if c == "," else "top_grass")
            if h > 0:
                can.alpha_composite(pick(base, gx, gy), (x, y - h * 8))
                for k in range(h):
                    can.alpha_composite(art["top_wall"], (x, y + 16 - h * 8 + k * 8))
            else:
                can.alpha_composite(pick(base, gx, gy), (x, y))
        for gx in range(W_):
            c = ROWS[gy][gx]
            x, y = ox + gx * 16 + 8, oy + gy * 16 + 14
            obj = {"T": "top_tree", "R": "top_tree_red", "P": "top_pillar", "C": "top_chest"}.get(c)
            if obj:
                im = art[obj]
                can.alpha_composite(im, (x - im.width // 2, y - im.height))
            for ch, spr in (("S", hero), ("G", foe)):
                if c == ch and spr is not None:
                    can.alpha_composite(shadow(), (x - 8, y - 4))
                    can.alpha_composite(spr, (x - spr.width // 2, y + 1 - spr.height))
    return can


def side_by_side(iso, top, out, s=2):
    w, h = iso.width + top.width + 24, max(iso.height, top.height) + 30
    can = Image.new("RGBA", (w, h), (20, 18, 34, 255))
    can.alpha_composite(iso, (8, 26))
    can.alpha_composite(top, (iso.width + 16, 26))
    can = can.resize((w * s, h * s), Image.NEAREST)
    d = ImageDraw.Draw(can)
    d.text((8 * s, 6 * s), "isometric (32x16 diamonds)", fill=(230, 230, 240))
    d.text(((iso.width + 16) * s, 6 * s), "top-down 3/4 (16x16)", fill=(230, 230, 240))
    can.save(out)
    return out
