"""cards_check.py - all 8 cards (real art + frame + UI_SPEC 5-2 text) in hand / bonus-active / locked states, x4."""
import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M  # noqa: E402

OUT = os.path.join(M.ROOT, "ArtSource", "ui", "previews", "ui", "cards_text_check.png")

if __name__ == "__main__":
    M.S = M.load_sprites()
    ids = ["slash", "chain_thrust", "arcane_slash", "hone", "rune", "guard", "potion", "parry"]
    cv = M.Canvas()
    W, H = 8 * 78 + 6, 3 * 102 + 6
    cv.im = Image.new("RGBA", (W, H), M.C("1"))
    from PIL import ImageDraw
    cv.d = ImageDraw.Draw(cv.im)
    cv.d.fontmode = "1"
    for i, cid in enumerate(ids):
        x = 6 + 78 * i
        M.draw_card(cv, cid, x, 6)                                   # hand
        M.draw_card(cv, cid, x, 108, bonus_active=True)              # bonus active (in its slot)
        M.draw_card(cv, cid, x, 210, dim=True)                       # locked (preview uses sRGB alpha)
    for w in cv.warn:
        print("  !", w)
    cv.im.resize((W * 3, H * 3), Image.NEAREST).save(OUT)
    print(OUT)
