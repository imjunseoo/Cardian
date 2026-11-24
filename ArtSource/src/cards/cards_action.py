"""Action card illustrations — trial (main 2026-11-24, user: "카드 일러스트 디자인을 사물만 넣지말고, 그림자 음영처리된
도트 캐릭터가 모션을 취하는 일러스트로 바꾸도록해줘"). Game files are NOT touched until the user picks a style.
Source: PixelLab Pro 64x48 (16 candidates per card, Cardian palette, references = the heroine sprite and the
current slash card for composition) -> ArtSource/pixellab/cards_action/<id>/cNN.png.
Two shading levels per card:
  coloured   = a candidate with the character in colour (shaded, rim-lit)
  silhouette = a candidate drawn as a dark silhouette + rim light (slash, potion); parry had none with body
               mass (its silhouette batch came out as outline-only stick figures), so its silhouette is
               made here from the coloured pick: inside her box the brightest tones become a cool rim (d)
               and everything else sinks to the dark navy ramp.
Writes ArtSource/previews/cards/card_action_candidates.png (current | coloured | silhouette, 1x + 4x).
Run: python ArtSource/src/cards/cards_action.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image, ImageDraw
from px import *
from pl_import import to_index
from cards import old_card as card, TAG_ZONE   # "now" column = the v1 objects-only card

PL = os.path.join(ROOT, "ArtSource", "pixellab", "cards_action")
PICK = {  # id -> (coloured, silhouette); a silhouette given as ("make", box) is derived from the coloured pick
    "slash": (("slash", 3), ("slash", 10)),
    "parry": (("parry", 3), ("make", (17, 2, 37, 47))),
    "potion": (("potion", 4), ("potion", 13)),   # 11 had a bright blue backdrop unlike the other cards
}
# shadow map: the picture's own brightest (top-left lit) tones stay as a cool rim (d), mid tones sink to
# navy, darks to near black -> the pose reads by its lit edge, like the AI silhouettes
SHADOW = {"W": "d", "f": "d", "7": "d", "6": "d", "s": "c",
          "e": "b", "t": "b", "5": "b", "c": "a", "n": "c",
          "d": "a", "u": "a", "8": "a", "9": "a", "a": "1", "b": "1", "v": "1", "i": "1", "j": "1"}
BG = ("0", "1")


def load(cid, n):
    return to_index(Image.open(os.path.join(PL, cid, f"c{n:02d}.png")))


def silhouette(img, box):
    x0, y0, x1, y1 = box
    out = img.copy()
    for y in range(y0, y1):
        for x in range(x0, x1):
            k = KEYS[img[y, x]]
            if k in SHADOW:
                out[y, x] = K[SHADOW[k]]
    return out


def variants(cid):
    (c_id, c_n), sil = PICK[cid]
    col = load(c_id, c_n)
    sil = silhouette(col, sil[1]) if sil[0] == "make" else load(*sil)
    return col, sil


def sheet(out):
    rows = []
    for cid in PICK:
        col, sil = variants(cid)
        rows.append((cid, [("now", card(cid)), ("coloured", col), ("silhouette", sil)]))
    S = 4
    cw = 64 * S + 64 + 24
    im = Image.new("RGBA", (90 + 3 * cw, len(rows) * (48 * S + 28) + 8), (20, 18, 34, 255))
    d = ImageDraw.Draw(im)
    for r, (cid, cells) in enumerate(rows):
        y = 8 + r * (48 * S + 28)
        d.text((6, y + 48 * S // 2), cid, fill=(230, 230, 240))
        for c, (label, img) in enumerate(cells):
            x = 90 + c * cw
            d.text((x, y), label, fill=(200, 200, 215))
            im.alpha_composite(scaled(img, S), (x, y + 16))
            im.alpha_composite(to_rgba(img), (x + 64 * S + 10, y + 16))       # actual size
            if c:   # show where the card frame's type tag will sit
                tx0, ty0, tx1, ty1 = TAG_ZONE
                d.rectangle([x + tx0 * S, y + 16 + ty0 * S, x + tx1 * S - 1, y + 16 + ty1 * S - 1], outline=(240, 112, 96))
    im.save(out)
    return out


if __name__ == "__main__":
    print(sheet(os.path.join(PREVIEWS, "cards", "card_action_candidates.png")))
