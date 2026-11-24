"""look.py - zoomed inspection strips (for checking pixels, not deliverables).
Usage from build scripts: look(name, frames_by_tag, scale, out_dir)."""
import os
from PIL import Image, ImageDraw
import fxkit as fx
import px

BGS = [(35, 86, 90), (200, 188, 224), (28, 26, 46)]  # teal forest, lavender fog, deep navy


def look(name, rows, s=8, out_dir=None, bgs=BGS):
    """rows: list of (tag, [frames]). Writes one PNG with each tag row repeated per background."""
    out_dir = out_dir or os.path.join(os.environ.get("FX_LOOK", fx.FX_DIR), "_look")
    os.makedirs(out_dir, exist_ok=True)
    strips = []
    for bg in bgs:
        for tag, frames in rows:
            strips.append(px.strip(frames, s, bg, pad=1, labels=[f"{tag} {i + 1}" for i in range(len(frames))]))
    W = max(i.width for i in strips)
    H = sum(i.height for i in strips)
    im = Image.new("RGBA", (W, H), (60, 60, 60, 255))
    y = 0
    for st in strips:
        im.alpha_composite(st, (0, y))
        y += st.height
    p = os.path.join(out_dir, f"{name}.png")
    im.save(p)
    return p
