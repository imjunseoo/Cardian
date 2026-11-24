"""digits_preview.py - lay out ui_digits popups with the UI_SPEC 4-4 rule (trimmed width, advance = w - 1)."""
import os

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
D = os.path.join(ROOT, "ArtSource", "ui", "tmp", "digits")
OUT = os.path.join(ROOT, "ArtSource", "ui", "previews", "ui", "ui_digits_popups.png")
GLYPHS = "0123456789+-!"
ICON = os.path.join(ROOT, "ArtSource", "ui", "tmp", "mock", "ui_icons__block.png")


def glyph(tag, ch):
    im = Image.open(os.path.join(D, f"d_{tag}_{GLYPHS.index(ch)}.png")).convert("RGBA")
    x0, _, x1, _ = im.getbbox()  # Unity trims both axes; PlaceSprite restores the canvas y -> keep full height
    return im.crop((x0, 0, x1, im.height))


def popup(tag, text, icon=None):
    parts = [glyph(tag, c) for c in text]
    w = sum(p.width for p in parts) - (len(parts) - 1)
    h = max(p.height for p in parts)
    if icon is not None:
        w += icon.width + 1
    im = Image.new("RGBA", (w, max(h, icon.height if icon else 0)), (0, 0, 0, 0))
    x = 0
    if icon is not None:
        im.alpha_composite(icon, (0, (im.height - icon.height) // 2))
        x = icon.width + 1
    for p in parts:
        im.alpha_composite(p, (x, im.height - p.height))  # bottom-aligned (baseline)
        x += p.width - 1
    return im


def main():
    icon = Image.open(ICON).convert("RGBA")
    icon = icon.crop(icon.getbbox())
    W, H = 300, 70
    bg = Image.new("RGBA", (W, H))
    arr = np.zeros((H, W, 4), np.uint8)
    for y in range(H):  # pastel sky like the forest (mint -> lavender)
        t = y / H
        arr[y, :, :3] = (np.array([208, 240, 220]) * (1 - t) + np.array([200, 188, 224]) * t).astype(np.uint8)
    arr[:, :, 3] = 255
    arr[:, W // 2:, :3] = (28, 26, 46)  # right half: dark panel, to check both
    bg = Image.fromarray(arr, "RGBA")
    items = [("white", "12", None), ("big", "18!", None), ("hurt", "-8", None), ("heal", "+6", None),
             ("block", "5", icon), ("counter", "18", None)]
    for i, (tag, s, ic) in enumerate(items):
        p = popup(tag, s, ic)
        bg.alpha_composite(p, (8 + (i % 3) * 48, 6 + (i // 3) * 30))
        bg.alpha_composite(p, (W // 2 + 8 + (i % 3) * 48, 6 + (i // 3) * 30))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bg.resize((W * 4, H * 4), Image.NEAREST).save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
