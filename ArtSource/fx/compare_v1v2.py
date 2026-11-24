"""previews/compare_v1_v2.png: for every FX changed in v2, the v1 row (hand-drawn) above the v2 row (PixelLab)."""
import os

from PIL import Image, ImageDraw

import fxkit as fx
import fx_v2
import scene_fx

CHANGED = ["fx_slash", "fx_parry_flash", "fx_counter", "fx_enemy_hit", "fx_arcane", "fx_death"]
S = 4
BG = fx.BG_WORLD


def row(frames, label, ink):
    w, h = frames[0].shape[1], frames[0].shape[0]
    cw = w * S + 6
    im = Image.new("RGBA", (150 + len(frames) * cw, h * S + 8), (40, 36, 52, 255))
    d = ImageDraw.Draw(im)
    d.text((6, 4), label, fill=ink, font=fx.px.font(12))
    for i, f in enumerate(frames):
        cell = Image.new("RGBA", (w * S, h * S), BG + (255,))
        cell.alpha_composite(scene_fx.up(fx.px.to_rgba(f), S), (0, 0))
        im.alpha_composite(cell, (150 + i * cw, 4))
    return im


def main():
    rows = []
    for name in CHANGED:
        v1 = fx_v2.v1_frames(name)
        v2 = fx_v2.v1_frames.__wrapped__(name) if hasattr(fx_v2.v1_frames, "__wrapped__") else None
        cur = scene_fx.load("FX/" + name)
        for tag in v1:
            rows.append(row(v1[tag], f"{name}\n{tag}  v1 손도트", (200, 188, 224)))
            v2f = [fx.px.parse("."), ]  # placeholder, replaced below
            frames = []
            for im, _ in cur[tag]:
                arr = __import__("numpy").array(im)
                idx = __import__("numpy").full(arr.shape[:2], -1, "int16")
                ys, xs = (arr[..., 3] > 0).nonzero()
                for y, x in zip(ys, xs):
                    idx[y, x] = fx_v2.plab.PAL[tuple(int(v) for v in arr[y, x, :3])]
                frames.append(idx)
            rows.append(row(frames, f"{name}\n{tag}  v2 PixelLab", (168, 248, 255)))
        rows.append(Image.new("RGBA", (10, 10), (14, 12, 22, 255)))
    W = max(r.width for r in rows)
    out = Image.new("RGBA", (W, sum(r.height for r in rows) + 30), (14, 12, 22, 255))
    ImageDraw.Draw(out).text((6, 8), "FX v1 (hand) vs v2 (PixelLab vfx_workbench)  x4", fill=(240, 226, 238),
                             font=fx.px.font(14))
    y = 30
    for r in rows:
        out.alpha_composite(r, (0, y))
        y += r.height
    p = os.path.join(fx.PREVIEWS, "compare_v1_v2.png")
    out.save(p)
    print(p, out.size)


if __name__ == "__main__":
    main()
