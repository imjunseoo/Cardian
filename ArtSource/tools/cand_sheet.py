"""Grid of candidate PNGs with index labels: python cand_sheet.py <dir> <out.png> [scale] [cols]"""
import glob, os, sys
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(__file__))
from px import font

d, out = sys.argv[1], sys.argv[2]
s = int(sys.argv[3]) if len(sys.argv) > 3 else 4
cols = int(sys.argv[4]) if len(sys.argv) > 4 else 8
files = sorted(glob.glob(os.path.join(d, "*.png")))
ims = [Image.open(f).convert("RGBA") for f in files]
w, h = ims[0].size
cw, ch = w * s + 8, h * s + 18
rows = (len(ims) + cols - 1) // cols
sheet = Image.new("RGBA", (cols * cw, rows * ch), (214, 204, 228, 255))
dr = ImageDraw.Draw(sheet)
for i, (f, im) in enumerate(zip(files, ims)):
    x, y = (i % cols) * cw, (i // cols) * ch
    sheet.alpha_composite(im.resize((w * s, h * s), Image.NEAREST), (x + 4, y + 16))
    dr.text((x + 4, y + 2), os.path.splitext(os.path.basename(f))[0], fill=(40, 30, 60), font=font(12))
sheet.save(out)
print(out, sheet.size)
