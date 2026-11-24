"""portrait_check.py - portrait_heroine (dot session, read-only) over ui_portrait_bg inside the B panel frame,
every tag, compared with the old transparent-on-navy look. -> ArtSource/ui/previews/ui/portrait_bg_check.png"""
import glob
import os
import subprocess
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M  # noqa: E402

TMPD = os.path.join(M.ROOT, "ArtSource", "ui", "tmp", "portrait")
OUT = os.path.join(M.ROOT, "ArtSource", "ui", "previews", "ui", "portrait_bg_check.png")

if __name__ == "__main__":
    M.S = M.load_sprites()
    os.makedirs(TMPD, exist_ok=True)
    for f in glob.glob(os.path.join(TMPD, "*.png")):
        os.remove(f)
    src = os.path.join(M.ROOT, "Assets", "Art", "Portraits", "portrait_heroine.aseprite")
    subprocess.run([M.ASE, "-b", src, "--save-as", os.path.join(TMPD, "p_{tag}_{tagframe}.png")], capture_output=True)
    frames = sorted(glob.glob(os.path.join(TMPD, "p_*_0.png")))
    bg = M.spr("ui_portrait_bg")
    cols = len(frames) + 1
    cv = M.Canvas()
    W, H = cols * 124 + 4, 2 * 124 + 4
    cv.im = Image.new("RGBA", (W, H), M.C("1"))
    for i, f in enumerate(frames + [frames[0]]):
        p = Image.open(f).convert("RGBA")
        for row in range(2):
            x, y = 4 + i * 124, 4 + row * 124
            cv.panel(x, y, 116, 116, dark=False)
            use_bg = (row == 0) if i < len(frames) else False
            if use_bg:
                cv.paste(bg, x + 2, y + 2)
            if i < len(frames) or row == 0:
                cv.paste(p, x + 2, y + 2)
    # last column top: old look (no backdrop) for comparison; bottom rows: backdrop alone
    cv.im.paste(Image.new("RGBA", (116, 116), M.C("1")), (4 + len(frames) * 124, 128))
    cv.panel(4 + len(frames) * 124, 128, 116, 116, dark=False)
    cv.paste(bg, 4 + len(frames) * 124 + 2, 130)
    for i in range(len(frames)):  # second row = same frames without backdrop (old)
        pass
    cv.im.resize((W * 3, H * 3), Image.NEAREST).save(OUT)
    print(OUT, [os.path.basename(f) for f in frames])
