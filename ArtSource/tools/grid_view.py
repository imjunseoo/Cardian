"""Zoomed frames with a pixel grid + coordinate labels, for hand fixes."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from px import *
from PIL import Image, ImageDraw


def grid_view(frames, out, crop=(16, 14, 56, 48), s=14, labels=None, bg=(214, 204, 228)):
    x0, y0, x1, y1 = crop
    cells = []
    for i, f in enumerate(frames):
        im = scaled(f[y0:y1, x0:x1], s, bg)
        d = ImageDraw.Draw(im)
        for x in range(0, im.width, s):
            d.line([(x, 0), (x, im.height)], fill=(0, 0, 0, 40))
        for y in range(0, im.height, s):
            d.line([(0, y), (im.width, y)], fill=(0, 0, 0, 40))
        for x in range(x0, x1, 2):
            d.text(((x - x0) * s + 1, 0), str(x), fill=(200, 0, 0), font=font(9))
        for y in range(y0, y1, 2):
            d.text((0, (y - y0) * s + 2), str(y), fill=(200, 0, 0), font=font(9))
        if labels:
            d.text((im.width - 40, 2), labels[i], fill=(0, 0, 160), font=font(14))
        cells.append(im)
    W = sum(c.width for c in cells) + 6 * len(cells)
    sheet = Image.new("RGBA", (W, cells[0].height), (40, 40, 40, 255))
    x = 0
    for c in cells:
        sheet.alpha_composite(c, (x, 0)); x += c.width + 6
    sheet.save(out)
    return out
