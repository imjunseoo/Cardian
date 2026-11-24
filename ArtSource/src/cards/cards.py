"""Card illustrations — Assets/Art/Cards/card_<id>.aseprite (UI grid, 64x48, 1 frame, opaque).
v2 2026-11-24 (user, via main: "사물만 넣지말고, 그림자 음영처리된 도트 캐릭터가 모션을 취하는 일러스트로",
picked the coloured style): the heroine doing the card's action. Each = one PixelLab Pro candidate (Cardian
palette, refs = heroine sprite + old slash card) from ArtSource/pixellab/cards_action/<id>/
(candidate sheets ArtSource/previews/cards/action_cands_<id>.png; trial sheet card_action_candidates.png).
v1 (objects only) is kept: ArtSource/backup/cards_objects/*.aseprite, rebuildable from OLD_PL/OLD_PICK.
Run: python ArtSource/src/cards/cards.py"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "characters"))
from px import *
from heroine_base import load_idx
from PIL import Image

PL = os.path.join(ROOT, "ArtSource", "pixellab", "cards_action")
# id -> picked candidate ("cNN" = from the card's own folder, "<folder>/cNN" = from another card's batch).
# The card frame's type tag covers the bottom-left 22x10 (x0-21, y38-47, UI session).
# User 2026-11-24: arcane_slash c00 (not c04); rune = arcane_slash c08 (hand charging the blade with
# cyan magic); parry = arcane_slash c05 (blade meets a shield in a cyan burst).
PICK = {"slash": "c03", "chain_thrust": "c01", "arcane_slash": "c00", "hone": "c06",
        "rune": "arcane_slash/c08", "guard": "c06", "potion": "c04", "parry": "arcane_slash/c05"}
TAG_ZONE = (0, 38, 22, 48)  # x0, y0, x1, y1 covered by the frame's type tag
# v1 objects-only cards (ArtSource/previews/cards/cards_candidates_<id>.png)
OLD_PL = os.path.join(ROOT, "ArtSource", "pixellab", "cards")
OLD_PICK = {"slash": "c08", "chain_thrust": "c07", "arcane_slash": "c04", "hone": "c10",
            "rune": "c01", "guard": "c06", "potion": "c09", "parry": "c08"}


def card(cid):
    p = PICK[cid] if "/" in PICK[cid] else f"{cid}/{PICK[cid]}"
    return load_idx(os.path.join(PL, p + ".png"))


def old_card(cid):
    return load_idx(os.path.join(OLD_PL, cid, OLD_PICK[cid] + ".png"))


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
    compare_sheet(ids)
    print("cards:", ids)


def compare_sheet(ids, s=3):
    """v1 (objects) | v2 (action) per card, 3x + 1x, type-tag zone outlined on v2"""
    from PIL import ImageDraw
    cw = 64 * s + 64 + 20
    sheet = Image.new("RGBA", (2 * (2 * cw) + 16, ((len(ids) + 1) // 2) * (48 * s + 24) + 8), (40, 36, 52, 255))
    d = ImageDraw.Draw(sheet)
    for i, cid in enumerate(ids):
        x0, y = 8 + (i % 2) * (2 * cw), 8 + (i // 2) * (48 * s + 24)
        for j, img in enumerate((old_card(cid), card(cid))):
            x = x0 + j * cw
            sheet.alpha_composite(scaled(img, s), (x, y + 16))
            sheet.alpha_composite(to_rgba(img), (x + 64 * s + 6, y + 16))
            if j:
                tx0, ty0, tx1, ty1 = TAG_ZONE
                d.rectangle([x + tx0 * s, y + 16 + ty0 * s, x + tx1 * s - 1, y + 16 + ty1 * s - 1], outline=(240, 112, 96))
        d.text((x0, y), f"{cid}  (v1 -> v2)", fill=(230, 230, 230), font=font(13))
    sheet.save(os.path.join(PREVIEWS, "cards", "cards_v1_vs_v2.png"))


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
