"""review.py - grid contact sheet of Assets/Art/UI/*.aseprite via Aseprite CLI (frames/layers horizontally)."""
import os, subprocess, sys, tempfile
from PIL import Image, ImageDraw
ASE = r"C:\Users\imjun\Tools\aseprite\src\build\bin\aseprite.exe"
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
UI = os.path.join(ROOT, "Assets", "Art", "UI")
out, scale, names = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
rows = []
tmp = tempfile.mkdtemp()
for n in names:
    f = os.path.join(UI, n + ".aseprite"); p = os.path.join(tmp, n + ".png")
    args = [ASE, "-b"] + (["--split-layers"] if n in ("ui_icons", "ui_items", "ui_equip") else []) + [f]
    args += ["--sheet", p, "--sheet-type", "horizontal"]
    if n in ("ui_icons", "ui_items", "ui_equip"):
        args += ["--border-padding", "0", "--shape-padding", "2"]
    else:
        args += ["--shape-padding", "4"]
    subprocess.run(args, check=True, capture_output=True)
    im = Image.open(p).convert("RGBA")
    rows.append((n, im.resize((im.width * scale, im.height * scale), Image.NEAREST)))
W = max(r.width for _, r in rows) + 16; H = sum(r.height + 22 for _, r in rows) + 8
s = Image.new("RGBA", (W, H), (96, 92, 100, 255)); d = ImageDraw.Draw(s); y = 4
for n, r in rows:
    d.text((8, y), n, fill=(255, 255, 255)); y += 16
    s.alpha_composite(r, (8, y)); y += r.height + 6
s.save(out); print(s.size)
