"""Draw skeleton keyframes (from a poses module) over the base sprite, 6x, one cell per frame.
python skel_preview.py <poses_module_dir> <module> <tag> <base_png> <out_png>"""
import importlib, os, sys
from PIL import Image, ImageDraw

PARENT = {"chest": "pelvis", "neck": "chest", "head": "neck", "head_front": "head",
          "near_shoulder": "chest", "near_elbow": "near_shoulder", "near_wrist": "near_elbow",
          "far_shoulder": "chest", "far_elbow": "far_shoulder", "far_wrist": "far_elbow",
          "sword_hilt": "far_wrist", "sword_mid": "sword_hilt", "sword_tip": "sword_mid",
          "near_hip": "pelvis", "near_knee": "near_hip", "near_ankle": "near_knee", "near_toe": "near_ankle",
          "far_hip": "pelvis", "far_knee": "far_hip", "far_ankle": "far_knee", "far_toe": "far_ankle",
          "coat_1": "pelvis", "coat_2": "coat_1", "coat_tip": "coat_2",
          "hair_1": "head", "hair_2": "hair_1", "hair_tip": "hair_2"}


def col(n):
    if n.startswith("sword"):
        return (255, 230, 60)
    if n.startswith("near") or n.startswith("right"):
        return (60, 200, 255)
    if n.startswith("far") or n.startswith("left"):
        return (255, 80, 80)
    if n.startswith("coat") or n.startswith("hair"):
        return (120, 255, 120)
    return (255, 255, 255)


def main(mdir, mod, tag, base, out, s=6):
    sys.path.insert(0, mdir)
    m = importlib.import_module(mod)
    frames = m.TAGS[tag]()
    parent = {j["name"]: j["parent"] for j in m.RIG if j["parent"]} if hasattr(m, "RIG") else PARENT
    b = Image.open(base).convert("RGBA")
    w, h = b.size
    bb = b.resize((w * s, h * s), Image.NEAREST)
    dim = Image.new("RGBA", bb.size, (40, 36, 52, 255))
    dim.alpha_composite(Image.blend(Image.new("RGBA", bb.size, (40, 36, 52, 255)), bb, 0.35))
    cells = []
    for i, p in enumerate([m.P()] + list(frames)):
        im = dim.copy() if i else Image.new("RGBA", bb.size, (40, 36, 52, 255))
        if i == 0:
            im.alpha_composite(bb)
        d = ImageDraw.Draw(im)
        for n, par in parent.items():
            (x0, y0), (x1, y1) = p[par], p[n]
            d.line([(x0 * s, y0 * s), (x1 * s, y1 * s)], fill=col(n), width=3)
        d.text((4, 4), "base" if i == 0 else str(i), fill=(255, 255, 255))
        cells.append(im)
    cols = 5
    rows = (len(cells) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * (w * s + 6), rows * (h * s + 6)), (20, 20, 20, 255))
    for i, c in enumerate(cells):
        sheet.alpha_composite(c, ((i % cols) * (w * s + 6), (i // cols) * (h * s + 6)))
    sheet.save(out)
    print(out)


if __name__ == "__main__":
    main(*sys.argv[1:6])
