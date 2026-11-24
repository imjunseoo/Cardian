import os, sys
from PIL import Image
d = os.path.join(os.path.dirname(__file__), "..", "previews", "ui")
out = sys.argv[1]; horiz = sys.argv[2] == "h"; names = sys.argv[3:]
ims = [Image.open(os.path.join(d, n + ".png")).convert("RGBA") for n in names]
if horiz:
    W = sum(i.width for i in ims); H = max(i.height for i in ims)
else:
    W = max(i.width for i in ims); H = sum(i.height for i in ims)
s = Image.new("RGBA", (W, H), (118, 112, 108, 255)); p = 0
for i in ims:
    s.alpha_composite(i, (p, 0) if horiz else (0, p)); p += i.width if horiz else i.height
s.save(out); print(s.size)
