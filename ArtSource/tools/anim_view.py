"""Zoomed strip of a frame list (crop region), for reviewing: anim_view(frames, out, crop=(x0,y0,x1,y1), s=6)"""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from px import *
from PIL import Image


def anim_view(frames, out, crop=(12, 12, 60, 48), s=6, labels=None, cols=None, bg=(214, 204, 228)):
    x0, y0, x1, y1 = crop
    fr = [f[y0:y1, x0:x1] for f in frames]
    cols = cols or len(fr)
    rows = (len(fr) + cols - 1) // cols
    w, h = (x1 - x0) * s, (y1 - y0) * s
    im = Image.new("RGBA", (cols * (w + 8) + 8, rows * (h + 22) + 4), bg + (255,))
    from PIL import ImageDraw
    d = ImageDraw.Draw(im)
    for i, f in enumerate(fr):
        x, y = 8 + (i % cols) * (w + 8), 4 + (i // cols) * (h + 22)
        im.alpha_composite(scaled(f, s, bg), (x, y + 18))
        d.text((x, y + 2), labels[i] if labels else str(i + 1), fill=(40, 30, 60), font=font(13))
    im.save(out)
    return out
