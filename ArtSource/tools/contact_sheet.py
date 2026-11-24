"""Build ArtSource/previews/contact_sheet.png + scene_mockup.png by reading the ACTUAL
Assets/Art/*.aseprite files back through the Aseprite CLI (what Unity will import).
Run: python ArtSource/tools/contact_sheet.py"""
import json, os, subprocess, sys
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(__file__))
from px import ROOT, ASEPRITE, TMP, PREVIEWS, font
from verify import SPEC

ART = os.path.join(ROOT, "Assets", "Art")
OUT = os.path.join(TMP, "_sheet")
BG = (52, 48, 64)
INK = (235, 230, 240)


def frames_of(rel, layer=None):
    os.makedirs(OUT, exist_ok=True)
    key = rel.replace("/", "_").replace(".aseprite", "") + (f"_{layer}" if layer else "")
    js, png = os.path.join(OUT, key + ".json"), os.path.join(OUT, key + ".png")
    cmd = [ASEPRITE, "-b", "--list-tags"]
    if layer:
        cmd += ["--layer", layer]
    cmd += [os.path.join(ART, rel), "--data", js, "--format", "json-array", "--sheet", png,
            "--sheet-type", "horizontal"]
    subprocess.run(cmd, check=True, capture_output=True)
    d = json.load(open(js, encoding="utf-8"))
    sheet = Image.open(png).convert("RGBA")
    fr = [sheet.crop((f["frame"]["x"], f["frame"]["y"], f["frame"]["x"] + f["frame"]["w"],
                      f["frame"]["y"] + f["frame"]["h"])) for f in d["frames"]]
    tags = [(t["name"], t["from"], t["to"]) for t in d["meta"]["frameTags"]]
    durs = [f["duration"] for f in d["frames"]]
    return fr, tags, durs


def up(im, s):
    return im.resize((im.width * s, im.height * s), Image.NEAREST)


def block(title, rows, width):
    """rows: list of (label, [images]) -> one image"""
    lab_h, gap = 16, 6
    h = 24 + sum(max(i.height for i in ims) + lab_h + gap for _, ims in rows)
    out = Image.new("RGBA", (width, h), BG + (255,))
    d = ImageDraw.Draw(out)
    d.text((6, 4), title, fill=(255, 220, 140), font=font(15))
    y = 24
    for lab, ims in rows:
        d.text((6, y), lab, fill=INK, font=font(12))
        x = 6
        for im in ims:
            out.alpha_composite(im, (x, y + lab_h))
            x += im.width + 4
        y += max(i.height for i in ims) + lab_h + gap
    return out


def main():
    W = 1700
    blocks = []
    for rel in ["Characters/heroine.aseprite", "Enemies/moss_goblin.aseprite"]:
        fr, tags, durs = frames_of(rel)
        rows = [(f"{n} ({b - a + 1}f, {sum(durs[a:b + 1])}ms)", [up(f.crop((8, 12, 60, 48)), 2) for f in fr[a:b + 1]])
                for n, a, b in tags]
        blocks.append(block(rel, rows, W))
    fr, tags, _ = frames_of("Portraits/portrait_heroine.aseprite")
    blocks.append(block("Portraits/portrait_heroine.aseprite (2x)",
                        [(" ".join(t[0] for t in tags), [up(fr[a], 2) for _, a, _ in tags] + [up(fr[1], 2)])], W))
    cards = [frames_of(r)[0][0] for r in SPEC if r.startswith("Cards/")]
    blocks.append(block("Cards (3x)", [("slash chain_thrust arcane_slash hone rune guard potion parry",
                                       [up(c, 3) for c in cards])], W))
    layers = ["sky", "far", "mid", "ground", "front"]
    lay = [frames_of("Environment/forest_bg.aseprite", l)[0][0] for l in layers]
    full = frames_of("Environment/forest_bg.aseprite")[0][0]
    blocks.append(block("Environment/forest_bg.aseprite: " + " / ".join(layers) + " / merged",
                        [("", [im.resize((im.width, im.height)) for im in lay] + [full])], W))
    H = sum(b.height for b in blocks)
    sheet = Image.new("RGBA", (W, H), BG + (255,))
    y = 0
    for b in blocks:
        sheet.alpha_composite(b, (0, y)); y += b.height
    sheet.save(os.path.join(PREVIEWS, "contact_sheet.png"))

    # scene mockup at x3 (UI scale): stance / clash, feet on the ground line (y=24 from bottom)
    hf, ht, _ = frames_of("Characters/heroine.aseprite")
    gf, gt, _ = frames_of("Enemies/moss_goblin.aseprite")
    hd = {n: a for n, a, _ in ht}; gd = {n: a for n, a, _ in gt}
    front = frames_of("Environment/forest_bg.aseprite", "front")[0][0]
    base = Image.new("RGBA", full.size)
    for l in layers[:4]:
        base.alpha_composite(frames_of("Environment/forest_bg.aseprite", l)[0][0])
    shots = []
    for hn, gn, hx, gx in [("stance", "stance", 72, 168), ("clash", "clash", 108, 132),
                           ("slash", "hurt", 72, 168), ("counter", "stagger", 108, 140)]:
        s = base.copy()
        hi = hf[hd[hn] + (3 if hn in ("slash", "counter") else 0)]
        gi = gf[gd[gn]]
        s.alpha_composite(hi, (hx - 32, 140 - 24 - 48))
        s.alpha_composite(gi, (gx - 32, 140 - 24 - 48))
        s.alpha_composite(front)
        shots.append(up(s, 3))
    mock = Image.new("RGBA", (shots[0].width * 2 + 8, shots[0].height * 2 + 8), (0, 0, 0, 255))
    for i, s in enumerate(shots):
        mock.alpha_composite(s, ((i % 2) * (s.width + 8), (i // 2) * (s.height + 8)))
    mock.save(os.path.join(PREVIEWS, "scene_mockup.png"))
    print(os.path.join(PREVIEWS, "contact_sheet.png"), sheet.size)
    print(os.path.join(PREVIEWS, "scene_mockup.png"), mock.size)


if __name__ == "__main__":
    main()
