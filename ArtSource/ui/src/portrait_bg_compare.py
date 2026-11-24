"""portrait_bg_compare.py - portrait v3 (all tags) over each ui_portrait_bg scheme, in the battle B frame."""
import os, sys
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M
import build_ui as B
from uilib import px
OUT = os.path.join(M.ROOT, "ArtSource", "ui", "previews", "ui", "portrait_bg_compare.png")
if __name__ == "__main__":
    M.S = M.load_sprites()
    tags = ["neutral", "focus", "hurt", "smile"]
    schemes = list(B.PORTRAIT_BG)
    cv = M.Canvas(); W, H = len(tags) * 124 + 4, len(schemes) * 124 + 4
    cv.im = Image.new("RGBA", (W, H), M.C("1"))
    from PIL import ImageDraw; cv.d = ImageDraw.Draw(cv.im); cv.d.fontmode = "1"
    for r, sc in enumerate(schemes):
        bg = px.to_rgba(B.portrait_bg_img(sc))
        for c, t in enumerate(tags):
            p = M.real_portrait(t)
            x, y = 4 + c * 124, 4 + r * 124
            cv.nine("ui_panel_portrait", x - 2, y - 2, 120, 120, 6, 6, 6, 6) if False else cv.panel(x, y, 116, 116, dark=False)
            cv.paste(bg, x + 2, y + 2)
            if p is not None: cv.paste(p, x + 2, y + 2)
        cv.text(4 + len(tags) * 124 - 60, 4 + r * 124 + 100, 56, 12, sc, 10, M.C("W"), "r", fx="outline", check=False)
    cv.im.resize((W * 2, H * 2), Image.NEAREST).save(OUT); print(OUT)
