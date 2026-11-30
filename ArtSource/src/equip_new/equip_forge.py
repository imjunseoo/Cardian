"""Forge-made equipment icons (main 2026-11-30: the user added crafting at Torben's forge and a new `mana` stat).
DRAFTS for review — hand-drawn in Python, no PixelLab, in the grain of ui_equip (ArtSource/ui/src/field_ui.py
"16 equipment": 32x32, one icon = one layer, ink outline 0, light from the top left, Cardian palette).
Layers (names for ui_equip.aseprite): sword_rune, sword_iron, coat_mana, acc_eye_ring, acc_ruby.
Nothing is written to Assets / ui_equip.aseprite here; this only makes the look sheet
ArtSource/previews/equip_new/equip_forge_drafts.png (new 5 next to six existing icons).
Run: python ArtSource/src/equip_new/equip_forge.py"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "ArtSource", "ui", "src"))
import numpy as np
from PIL import Image, ImageDraw
from uilib import K, T, blank, disc, line, outline, put, rect
import field_ui as ui
import px


def eq_sword_rune():
    """룬 새긴 검: the plain one-handed sword's shape, a cool steel blade with three blue rune stones set along its
    spine, an engraved line between them, a cyan stone in the pommel (the mana weapon)."""
    img = ui._sword(blade=("e", "f", "d"), guard=("d", "c"), grip=("b", "a", "c"), pommel=("B", "C", "A"))
    for i in range(3, 15, 1):                               # the engraved channel down the blade
        if i % 4 != 1:
            put(img, 11 + i, 20 - i, "c")
    for (x, y) in ((14, 17), (18, 13), (22, 9)):            # rune stones (2 px: light over deep)
        put(img, x, y, "C"); put(img, x + 1, y, "B"); put(img, x, y + 1, "B"); put(img, x + 1, y + 1, "A")
    put(img, 28, 3, "C")                                    # the point takes the light
    for (x, y, k) in ((25, 2, "B"), (30, 5, "B"), (12, 13, "A"), (21, 16, "A")):   # a little glow off it
        if img[y, x] < 0:
            put(img, x, y, k)
    return img


def eq_sword_iron():
    """무쇠 덧날 검: a THICK one-handed sword of grey iron; a second, paler plate (the melted rusty helmet) is
    riveted over the lower half of the blade and stands a pixel proud of it, the point is blunt and heavy,
    plain iron guard, leather grip."""
    img = blank(32, 32)

    def band(i, keys, k0=-1):
        x, y = 10 + i, 21 - i
        for j, key in enumerate(keys):                      # across the blade: upper-left (lit) -> lower-right (shade)
            k = k0 + j
            put(img, x + k, y + k, key); put(img, x + k + 1, y + k, key)
    for i in range(16):                                     # the blade: (10,21) -> (25,6), about 4 px wide
        band(i, ("e", "d", "4"))
    for (x, y, k) in ((26, 4, "e"), (27, 4, "e"), (27, 5, "d"), (28, 5, "d"), (28, 6, "4"), (27, 6, "4")):   # blunt point
        put(img, x, y, k)
    for i in range(1, 9):                                   # the added plate, one step wider and paler
        band(i, ("f", "e", "e", "c"), k0=-2)
    band(9, ("3", "3", "3", "3"), k0=-2)                    # its forged-on end: a dark seam
    for i in (2, 5, 8):                                     # rivets
        put(img, 10 + i, 21 - i, "h")
    for (x, y) in ((22, 10), (24, 9), (21, 12)):            # old rust that came through
        put(img, x, y, "j")
    for t in range(-4, 5):                                  # heavy iron guard
        put(img, 8 + t, 22 + t, "4"); put(img, 9 + t, 22 + t, "3")
    put(img, 4, 18, "d"); put(img, 5, 18, "d")
    for i in range(4):                                      # leather grip
        x, y = 6 - i, 25 + i
        put(img, x, y, "u" if i % 2 == 0 else "i"); put(img, x + 1, y, "v")
    rect(img, 1, 28, 3, 3, "4"); put(img, 1, 28, "d"); put(img, 3, 30, "3")      # iron pommel
    return outline(img, "0")


def eq_coat_mana():
    """푸른 실 코트: the coat shape of the others in soft blue, the lining quilted with pale feather thread (the
    stitching shows along the front, hem and cuffs), white pearl buttons."""
    img = ui._coat("c", "b", "d", "e", "f", "A", "C", "W", short_right=True, edge="a")
    for y in range(11, 28, 2):                              # quilting down the front edge
        put(img, 17, y, "B"); put(img, 15, y + 1, "A")
    for x in range(8, 24, 2):                               # and along the hem
        put(img, x, 27, "B")
    rect(img, 7, 28, 18, 1, "A")
    for (x, y) in ((11, 15), (20, 13), (12, 23), (19, 21)):   # feather thread glints, few
        put(img, x, y, "e")
    for (x, y) in ((14, 14), (14, 18), (14, 22)):           # pearls: white with a grey underside
        put(img, x, y, "W"); put(img, x, y + 1, "e")
    put(img, 12, 2, "W"); put(img, 19, 2, "W")              # pale collar tips
    return outline(img, "0")


def eq_acc_eye_ring():
    """눈돌 반지: a silver ring seen from the front with one long brass bezel on top; in it two moss-green eye
    stones, almond shaped, set point to point so they look at each other (a dark slit in each, on its inner side)."""
    img = blank(32, 32)
    disc(img, 15.5, 20.0, 8.6, "d", r_in=5.6)               # band
    disc(img, 14.7, 19.2, 8.0, "e", r_in=6.4)               # lit inner-left edge
    yy, xx = np.mgrid[0:32, 0:32]
    band = (img == K["d"]) | (img == K["e"])
    img[band & (yy > 26)] = K["c"]                          # underside in shade
    rect(img, 8, 7, 16, 7, "g"); rect(img, 9, 6, 14, 1, "h"); rect(img, 8, 7, 16, 1, "h"); rect(img, 9, 14, 14, 1, "i")   # bezel
    put(img, 8, 7, "g"); put(img, 23, 13, "i"); put(img, 8, 13, "i")
    for cx, look in ((12.0, 1), (20.0, -1)):                # two almond stones, points towards the middle
        for y, w in ((8, 2), (9, 4), (10, 5), (11, 4), (12, 2)):
            x0 = int(round(cx - w / 2.0 + (0.5 * look if w < 5 else 0)))
            for x in range(x0, x0 + w):
                put(img, x, y, "z" if y < 10 else "y")
        put(img, int(cx + look * 1.0), 9, "0"); put(img, int(cx + look * 1.0), 10, "0"); put(img, int(cx + look * 1.0), 11, "1")
        put(img, int(cx - look * 1.0), 9, "x")              # glint on the outer side
    put(img, 15, 10, "n"); put(img, 16, 10, "n")            # the bead between them
    put(img, 9, 17, "f"); put(img, 8, 19, "f")              # shine on the band
    return outline(img, "0")


def eq_acc_ruby():
    """홍옥 목걸이: a fine gold chain hanging in a loop, one cut ruby in a gold claw at the bottom."""
    img = blank(32, 32)
    for k in range(0, 181, 9):                              # the chain: a hanging loop of links
        a = np.radians(k)
        x, y = 15.5 - 10.5 * np.cos(a), 4.0 + 13.0 * np.sin(a)
        put(img, int(round(x)), int(round(y)), "h" if (k // 9) % 2 == 0 else "g")
    put(img, 5, 3, "h"); put(img, 26, 3, "h"); put(img, 5, 2, "g"); put(img, 26, 2, "g")
    rect(img, 14, 17, 4, 2, "h"); put(img, 14, 18, "g"); put(img, 17, 18, "g"); put(img, 15, 16, "n")   # the claw
    gem = [(16, 19, 2), (15, 20, 4), (14, 21, 6), (13, 22, 8), (13, 23, 8), (14, 24, 6), (15, 25, 4), (16, 26, 2)]
    for x0, y, w in gem:                                    # the stone: a long cut drop
        for x in range(x0 - 1, x0 - 1 + w):
            put(img, x, y, "l")
    for (x, y) in ((13, 21), (12, 22), (12, 23), (13, 22), (14, 20)):           # lit upper-left facet
        put(img, x, y, "m")
    for (x, y) in ((18, 23), (19, 23), (18, 24), (17, 25), (16, 26), (19, 22), (15, 26)):   # deep lower-right facet
        put(img, x, y, "k")
    put(img, 13, 21, "n"); put(img, 14, 22, "W")            # the spark in it
    return outline(img, "0")


NEW = {"sword_rune": eq_sword_rune, "sword_iron": eq_sword_iron, "coat_mana": eq_coat_mana,
       "acc_eye_ring": eq_acc_eye_ring, "acc_ruby": eq_acc_ruby}
OLD = ["sword_start", "sword_rust", "coat_start", "coat_wool", "acc_gear", "acc_chain_ring"]


def sheet(path, s=6):
    cell_bg, page = (46, 37, 64), (28, 26, 46)
    f = px.font(11)
    cols = max(len(NEW), len(OLD))
    cw, ch = 32 * s + 12, 32 * s + 30
    out = Image.new("RGBA", (cols * cw + 12, 2 * ch + 32 * 2 + 44), page + (255,))
    d = ImageDraw.Draw(out)
    rows = [[(n, fn()) for n, fn in NEW.items()], [(n, ui.EQUIP[n]()) for n in OLD]]
    for r, row in enumerate(rows):
        for c, (name, img) in enumerate(row):
            x, y = 12 + c * cw, 8 + r * ch
            d.rectangle([x, y, x + 32 * s - 1, y + 32 * s - 1], fill=cell_bg + (255,))
            out.alpha_composite(px.scaled(img, s), (x, y))
            d.text((x + 2, y + 32 * s + 3), ("NEW  " if r == 0 else "(old) ") + name, fill=(230, 226, 240, 255), font=f)
    y2 = 8 + 2 * ch + 6                                      # the size they are really shown at (UI x2)
    d.text((12, y2 - 2), "at UI size (x2):", fill=(230, 226, 240, 255), font=f)
    x = 130
    for name, img in rows[0] + rows[1]:
        d.rectangle([x, y2, x + 63, y2 + 63], fill=cell_bg + (255,))
        out.alpha_composite(px.scaled(img, 2), (x, y2))
        x += 70
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return path


if __name__ == "__main__":
    pal = set(range(len(px.RGB)))
    for n, fn in NEW.items():
        im = fn()
        assert im.shape == (32, 32) and set(np.unique(im[im >= 0]).tolist()) <= pal, n
        ys, xs = np.where(im >= 0)
        print(n, "bbox x", xs.min(), xs.max(), "y", ys.min(), ys.max())
    print(sheet(os.path.join(ROOT, "ArtSource", "previews", "equip_new", "equip_forge_drafts.png")))
