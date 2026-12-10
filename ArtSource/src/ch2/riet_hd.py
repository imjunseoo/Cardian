"""Riet at twice the pixels, ink outline kept — a DRAFT (user 2026-12-10: "잉크선 유지하고 픽셀수를 올리고 해상도를
올려서 찍어봐"). Hand-placed in Python (no PixelLab), inside cardian.gpl, following the study notes' way of placing
pixels: two value zones (pale hair / dark coat), each material in two values, big clean masses (no stray dots, no
anti-aliasing, no dither), light from above (crown, shoulders, upper arm, the blade's upper edge), the outer line
= ink 0, inner lines kept to a minimum. Her design is unchanged (no new accent colour).
    canvas 128x96 (the battle canvas 64x48 doubled), feet = bottom centre (64, 95), faces right, height ~52 px
    stance key pose + an 8-frame stance loop (110 ms): chest, then hair one frame later, coat tail two, hair tips three
Nothing is written to Assets. Out: ArtSource/previews/style/riet_hd.png, riet_hd__stance.gif, riet_hd_frames/*.png
Run: python ArtSource/src/ch2/riet_hd.py"""
from rig import *
import anim_metrics as am
from PIL import ImageDraw

W, H = 128, 96


def paint2(img, m, light, shade, k=3, dx=1, deep=None, kd=1):
    """two values, lit from above: the mass in `light`, its underside (k px, leaning right) in `shade`"""
    if not m.any():
        return
    img[m] = K[light]
    img[m & ~shift(m, -dx, -k)] = K[shade]
    if deep:
        img[m & ~shift(m, 0, -kd)] = K[deep]


def clump(img, pts, key, only):
    for x, y in pts:
        for dx, dy in ((0, 0), (1, 0), (0, 1)):
            if get(img, x + dx, y + dy) == only:
                put(img, x + dx, y + dy, key)


def draw(b=0, h=0, t=0, s=0):
    """b = chest up, h = hair up, t = coat tail up, s = hair tips / blade tip up (each 0 or 1)"""
    img = blank(W, H)
    Y, X = np.mgrid[0:H, 0:W]
    # ---- hair behind the head (the bob's back lobe, ends cut in points)
    back = ellipse(W, H, (53.0, 60.0 - h), 6.5, 7.5) | ellipse(W, H, (58.5, 56 - h), 12.0, 10.5)
    tips = poly(W, H, [(47, 63 - h), (49.5, 70 - s), (52, 66 - h), (54.5, 71 - s), (57, 66 - h), (59.5, 69 - s), (61, 64 - h)])
    paint2(img, back | tips, "d", "c", k=2)
    # ---- coat tail, flung back and low
    tail = poly(W, H, [(54, 75 - b), (61, 79), (60, 88), (52, 91 - t), (46, 94 - t), (41, 90 - t), (35, 92 - t), (30, 87 - t),
                       (37, 84 - t), (45, 79)])
    paint2(img, tail, "a", "1", k=3)
    top = tail & ~shift(tail, 0, 1) & (X < 52)
    img[top | shift(top, 0, 1) & tail] = K["b"]                        # light catches the top of the tail
    # ---- legs (bare) and short boots
    for hip, knee, ankle, toe, far in (((57, 81), (53.5, 86.5), (51.5, 90), 47, True), ((63, 81), (68.5, 86), (70, 90), 66, False)):
        leg = capsule(W, H, hip, knee, 3.3, 2.8) | capsule(W, H, knee, ankle, 2.8, 2.4)
        paint2(img, leg, "t" if far else "s", "u" if far else "t", k=2)
        boot = poly(W, H, [(ankle[0] - 3.5, 89), (ankle[0] + 3.5, 89), (toe + 10, 93), (toe + 11, 96), (toe, 96)])
        paint2(img, boot, "i" if far else "j", "2" if far else "i", k=2)
        img[boot & (Y == 89)] = K["i" if far else "g"]                 # cuff
    # ---- body: coat with the pale inner dress showing at the front
    body = poly(W, H, [(53, 67 - b), (66, 66 - b), (69, 71 - b), (68, 80), (62, 85), (55, 81), (52, 74 - b)])
    paint2(img, body, "a", "1", k=3)
    shoulder = body & (Y <= 69 - b)
    img[shoulder] = K["b"]
    inner = poly(W, H, [(63, 68 - b), (67, 68 - b), (68, 79), (64, 84), (62, 78)])
    paint2(img, inner & body, "7", "6", k=2)
    flap = poly(W, H, [(66, 76), (70, 79), (73, 86), (69, 90), (66, 85)])
    paint2(img, flap, "a", "1", k=2)
    for i in range(13):                                                # the slanted belt, brass
        x, y = 54 + i, 75 - b + i * 0.34
        put(img, int(x), int(y), "h"); put(img, int(x), int(y) + 1, "g")
    put(img, 64, 68 - b, "f"); put(img, 65, 68 - b, "f"); put(img, 65, 67 - b, "W")   # collar
    # ---- head
    face = ellipse(W, H, (63.5, 58.5 - b), 9.0, 9.0)
    paint2(img, face, "s", "t", k=2, dx=0)
    put(img, 71, 65 - b, "u"); put(img, 70, 65 - b, "u")              # mouth
    for (x, y, k) in ((67, 59, "1"), (68, 59, "1"), (69, 59, "1"), (68, 60, "c"), (69, 60, "1"), (68, 61, "b"), (69, 61, "1"),
                      (68, 62, "b"), (69, 62, "a"), (68, 60, "W")):
        put(img, x, y - b, k)                                          # the one eye that shows
    # ---- hair over it: a bob — crown, a fringe cut in points over the brow, the lock in front of the ear
    cap = ellipse(W, H, (59.5, 56.0 - h), 12.0, 10.0)
    window = poly(W, H, [(65.0, 57.5 - h), (74, 55.5 - h), (75, 64 - h), (73, 80), (64.5, 80), (64.5, 62 - h)])
    lock = poly(W, H, [(59.5, 58 - h), (65, 57 - h), (65.5, 65 - h), (63.5, 70 - s), (62, 65 - h), (60, 68 - s)])
    fringe = poly(W, H, [(63, 50 - h), (72.5, 53 - h), (73.5, 58.5 - s), (71.5, 56 - h), (70, 59.5 - s), (67.5, 56.5 - h), (65.5, 59 - h)])
    front = (cap & ~window) | lock | fringe
    for nx in (47.5, 52.5, 57.0):                                      # the bob's hem is cut in points: the shaded layer shows between
        front &= ~poly(W, H, [(nx, 68 - h), (nx + 2.2, 61.5 - h), (nx + 4.4, 68 - h)])
    img[front] = K["f"]
    shade = front & ((Y >= 61 - h) & (X < 60) | lock & (Y >= 60 - h) | (front & ~shift(front, 0, -2) & (Y > 54 - h)))
    img[shade] = K["d"]
    img[shift(fringe, 0, 1) & ~front & face] = K["t"]                  # the fringe's shadow on her brow
    for i in range(12):                                                # the top light: one streak along the crown
        x = 51 + i; y = int(round(51.5 - h - 3.2 * math.sin(i / 11.0 * math.pi * 0.9)))
        if get(img, x, y) == "f":
            put(img, x, y, "W"); put(img, x, y + 1, "W") if 2 <= i <= 8 and get(img, x, y + 1) == "f" else None
    for (x0, y0, x1, y1) in ((57, 49, 53, 60), (63, 48, 61, 57)):      # two partings between the locks (shade value)
        for x, y in pts_line(x0, y0 - h, x1, y1 - h):
            if get(img, x, y) == "f":
                put(img, x, y, "d")
    clump(img, [(62, 53 - h), (55, 56 - h)], "7", "f")                # same value, warmer
    clump(img, [(50, 63 - h), (56, 64 - h)], "5", "d")                # same value, violet, in the shade
    for (x, y, k) in ((51, 54, "h"), (52, 53, "h"), (53, 53, "h"), (50, 55, "h"), (50, 56, "g"), (51, 57, "g"), (52, 57, "h")):
        put(img, x, y - h, k)                                          # the crescent pin
    # ---- sword arm and sword
    hand = (77.0, 74.0 - b)
    tip = (95.0, 51.0 - b - s)
    blade = poly(W, H, [(hand[0] + 0.5, hand[1] - 3.0), (hand[0] + 2.6, hand[1] - 0.9), (tip[0] + 0.6, tip[1] + 2.0), tip])
    blade |= shift(blade, 1, 0)
    img[blade] = K["e"]
    img[blade & ~shift(blade, 1, 1)] = K["W"]                          # the upper edge catches the light
    img[blade & ~shift(blade, -1, -1)] = K["d"]
    paint2(img, capsule(W, H, (74.5, 70.5 - b), (80.5, 76.5 - b), 1.3), "h", "g", k=1)   # guard
    paint2(img, capsule(W, H, (75.5, 76.0 - b), (73.5, 79.0 - b), 1.2), "c", "a", k=1)   # grip
    put(img, 73, 80 - b, "h"); put(img, 72, 80 - b, "h")
    sleeve = capsule(W, H, (62.5, 70.0 - b), (68.5, 74.0 - b), 3.4, 3.0)
    paint2(img, sleeve, "b", "a", k=3)
    fore = capsule(W, H, (69.0, 74.5 - b), (75.5, 74.5 - b), 2.3, 2.2) | ellipse(W, H, hand, 2.8, 2.8)
    paint2(img, fore, "s", "t", k=2)
    img[shift(sleeve, 0, 1) & ~sleeve & body & ~fore] = K["1"]         # the one inner line: under the arm
    return fill_slits(outline(img, "0"))


def loop():
    up = lambda i: 1 if 1 <= i % 8 <= 4 else 0
    return [draw(b=up(i), h=up(i - 1), t=up(i - 2), s=up(i - 3)) for i in range(8)]


def main():
    from ch2_sheets import load
    from pl_import import to_index
    frames = loop()
    key = frames[0]
    d = os.path.join(px.PREVIEWS, "style")
    fd = os.path.join(d, "riet_hd_frames")
    os.makedirs(fd, exist_ok=True)
    for i, f in enumerate(frames):
        ys, xs = np.where(f >= 0)
        to_rgba(f[ys.min():ys.max() + 1, xs.min():xs.max() + 1]).save(os.path.join(fd, f"stance{i + 1}.png"))
    save_gif(frames, [110] * 8, os.path.join(d, "riet_hd__stance.gif"), 4, BG)
    ys, xs = np.where(key >= 0)
    print("height", ys.max() - ys.min() + 1, "width", xs.max() - xs.min() + 1, "feet row", ys.max(), "colours", len(np.unique(key[key >= 0])))
    st = am.tag_stats(frames, loop=True)
    print("loop: unique %d/8, step mean %.3f max %.3f, whole-body %.0f%%, seam %.3f" %
          (st["unique"], st["step_mean"], st["step_max"], st["whole_shift_share"] * 100, st["seam"]))
    old = to_index(load("Characters/heroine.aseprite")[2]["stance"][0])
    oy, ox = np.where(old >= 0)
    oldc = old[oy.min():oy.max() + 1, ox.min():ox.max() + 1]
    newc = key[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    # sheet: old x8 | new x4 (same size on screen) | new x8 ; then the loop x3 ; then both at x2 on the forest
    out = Image.new("RGBA", (1280, 520 + 190 + 200), (28, 26, 46, 255))
    dr = ImageDraw.Draw(out)
    f = font(12)
    def panel(x, w, img, s, label):
        dr.rectangle([x, 8, x + w - 8, 8 + 470], fill=(214, 204, 228, 255))
        big = to_rgba(img).resize((img.shape[1] * s, img.shape[0] * s), Image.NEAREST)
        out.alpha_composite(big, (x + (w - 8 - big.width) // 2, 8 + 470 - big.height - 12))
        dr.text((x + 2, 8 + 474), label, fill=(230, 226, 240, 255), font=f)
    panel(8, 300, oldc, 8, "now: 27 px tall, shown x8")
    panel(308, 300, newc, 4, "new draft: 52 px tall, shown x4 (same size on screen)")
    panel(608, 664, newc, 8, "new draft, shown x8 (the pixels)")
    x = 8
    for i, fr in enumerate(frames):
        c = fr[ys.min() - 2:ys.max() + 1, xs.min() - 2:xs.max() + 3]
        dr.rectangle([x, 520, x + 150, 520 + 170], fill=(214, 204, 228, 255))
        out.alpha_composite(to_rgba(c).resize((c.shape[1] * 2, c.shape[0] * 2), Image.NEAREST), (x + 8, 520 + 170 - c.shape[0] * 2 - 6))
        dr.text((x + 2, 522), f"stance {i + 1}", fill=(60, 50, 80, 255), font=f)
        x += 158
    import subprocess
    bgp = os.path.join(px.TMP, "_style", "bg.png")
    os.makedirs(os.path.dirname(bgp), exist_ok=True)
    subprocess.run([ASEPRITE, "-b", os.path.join(ROOT, "Assets", "Art", "Environment", "forest_bg.aseprite"), "--save-as", bgp],
                   check=True, capture_output=True)
    bg = Image.open(bgp).convert("RGBA")
    # the same piece of the forest: at today's grid (x4) with the 27 px sprite, and at a doubled grid (x2) with the new one
    a = bg.crop((40, 60, 200, 140)).resize((640, 320), Image.NEAREST)
    b = a.copy()
    o = to_rgba(oldc).resize((oldc.shape[1] * 4, oldc.shape[0] * 4), Image.NEAREST)
    a.alpha_composite(o, (320 - o.width // 2 - 90, (116 - 60) * 4 + 4 - o.height))
    n = to_rgba(newc).resize((newc.shape[1] * 2, newc.shape[0] * 2), Image.NEAREST)
    b.alpha_composite(n, (320 - n.width // 2 - 90, (116 - 60) * 4 + 4 - n.height))
    out.alpha_composite(a.crop((0, 130, 640, 320)), (8, 712))
    out.alpha_composite(b.crop((0, 130, 640, 320)), (656, 712))
    dr.text((10, 694), "on the forest backdrop: now", fill=(230, 226, 240, 255), font=f)
    dr.text((658, 694), "on the forest backdrop: new draft at the same screen size (the backdrop itself is not redrawn)", fill=(230, 226, 240, 255), font=f)
    p = os.path.join(d, "riet_hd.png")
    out.save(p)
    print(p)


if __name__ == "__main__":
    main()
