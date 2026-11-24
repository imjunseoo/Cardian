"""Render the Cardian palette as a labelled swatch: ArtSource/previews/palette_cardian.png"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "tools"))
from PIL import Image, ImageDraw
from px import KEYS, RGB, HEX, PREVIEWS, font

ROWS = ["01234567", "98", "abc", "defW", "vuts", "gh", "ij", "klmn", "opqrwx", "yz", "ABC"]
NAMES = ["ink/shadow purple/fog", "rose/pink", "navy coat", "silver hair", "skin", "brass", "rust",
         "red/fire", "teal forest", "moss", "magic"]
S = 40
W = 8 * S + 170
H = len(ROWS) * (S + 6) + 10
im = Image.new("RGB", (W, H), (60, 58, 66))
d = ImageDraw.Draw(im)
for r, (row, nm) in enumerate(zip(ROWS, NAMES)):
    y = 6 + r * (S + 6)
    d.text((6, y + 12), nm, fill=(235, 235, 235), font=font(12))
    for c, k in enumerate(row):
        x = 160 + c * S
        col = RGB[KEYS.index(k)]
        d.rectangle([x, y, x + S - 2, y + S - 1], fill=col)
        lum = 0.3 * col[0] + 0.59 * col[1] + 0.11 * col[2]
        d.text((x + 3, y + 2), k, fill=(0, 0, 0) if lum > 120 else (255, 255, 255), font=font(11))
assert sorted("".join(ROWS)) == sorted(KEYS)
os.makedirs(PREVIEWS, exist_ok=True)
out = os.path.join(PREVIEWS, "palette_cardian.png")
im.save(out)
print(out, len(KEYS), "colors")
