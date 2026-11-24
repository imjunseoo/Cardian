"""Head drafts — render for iteration."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from px import *
from PIL import Image

HEADS = {
"v5": parse("""
...bbbbbb...
.bbfffeeebb.
bffWWffeeedb
bfefeeeeeedb
bfeedesssdeb
bedee11ssdsv
bddessAssdsv
bdddstssssv.
bddbtssusv..
.bb.vtssv...
.....vvv....
"""),
"v6": parse("""
...bbbbbb...
.bbfffeeebb.
bffWWffeeedb
bhfeeeeeeedb
bfgedesssdeb
bedee11ssdsv
bddessAssdsv
bdddstssssv.
bddbtssusv..
.bdbvtssv...
..b..vvv....
"""),
}

if __name__ == "__main__":
    out = os.path.join(PREVIEWS, "tmp", "draft_head.png")
    ims = []
    for k, h in HEADS.items():
        ims.append(scaled(h, 16, BG_DEFAULT))
    for k, h in HEADS.items():
        ims.append(scaled(h, 6, (214, 204, 228)))
    W = sum(i.width for i in ims) + 20 * len(ims)
    im = Image.new("RGBA", (W, max(i.height for i in ims)), BG_DEFAULT + (255,))
    x = 0
    for i in ims:
        im.alpha_composite(i, (x, 0)); x += i.width + 20
    im.save(out); print(out)
