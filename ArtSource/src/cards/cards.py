"""Card illustrations — Assets/Art/Cards/card_<id>.aseprite (UI grid, 64x48, 1 frame, opaque).
Each = one PixelLab Pro candidate (Cardian palette), picked from ArtSource/pixellab/cards/<id>/.
Run: python ArtSource/src/cards/cards.py"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
from px import *
from heroine_base import load_idx
from PIL import Image

PL = os.path.join(ROOT, "ArtSource", "pixellab", "cards")
# id -> picked candidate (see ArtSource/previews/cards/cards_candidates_<id>.png)
# 2026-11-24 UI session: the card frame's type tag covers the bottom-left 22x10 (x0-21, y38-47)
# -> chain_thrust/arcane_slash/hone/rune re-picked so nothing important sits there.
PICK = {"slash": "c08", "chain_thrust": "c07", "arcane_slash": "c04", "hone": "c10",
        "rune": "c01", "guard": "c06", "potion": "c09", "parry": "c08"}
TAG_ZONE = (0, 38, 22, 48)  # x0, y0, x1, y1 covered by the frame's type tag


def card(cid):
    return load_idx(os.path.join(PL, cid, PICK[cid] + ".png"))


def main(build=True):
    imgs = {}
    for cid in PICK:
        img = card(cid)
        assert img.shape == (48, 64) and (img >= 0).all(), (cid, img.shape)
        a = Asset(f"Assets/Art/Cards/card_{cid}.aseprite", 64, 48, ["art"])
        a.add(img, 100)
        export(a, "cards", build=build, previews=False)
        imgs[cid] = img
    # sheet of all picks at 3x
    s = 3
    ids = list(imgs)
    sheet = Image.new("RGBA", (4 * (64 * s + 8) + 8, ((len(ids) + 3) // 4) * (48 * s + 24) + 8), (40, 36, 52, 255))
    from PIL import ImageDraw
    d = ImageDraw.Draw(sheet)
    for i, cid in enumerate(ids):
        x, y = 8 + (i % 4) * (64 * s + 8), 8 + (i // 4) * (48 * s + 24)
        sheet.alpha_composite(scaled(imgs[cid], s), (x, y + 16))
        d.text((x, y), cid, fill=(230, 230, 230), font=font(13))
    os.makedirs(os.path.join(PREVIEWS, "cards"), exist_ok=True)
    sheet.save(os.path.join(PREVIEWS, "cards", "cards_sheet.png"))
    print("cards:", ids)


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
