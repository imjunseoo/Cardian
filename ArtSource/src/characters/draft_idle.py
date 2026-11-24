"""Idle design draft (one frame) — for the user's look approval."""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from hr_parts import *
from PIL import Image

X0, Y0 = 17, 18  # local (30x30 design grid) -> canvas

LEGS = parse("""
.0210430..
.0210430..
.0210430..
.0210430..
.0ji0ji0..
.0ji0jii0.
.00000000.
""")


def L(x, y):
    return (x + X0, y + Y0)


def arm(sh, el, hand, sleeve=("b", "c"), lit_left=True):
    lay = blank(W, H)
    # sleeve (upper arm) 2px navy, forearm 1px skin, hand 2x2
    stroke(lay, [sh, el], sleeve[0], 2)
    stroke(lay, [el, hand], "s", 1)
    hx, hy = hand
    rect(lay, hx, hy, 2, 2, "s")
    put(lay, hx + 1, hy + 1, "t")
    lay = outline(lay, "1")
    # light edge on sleeve
    for (x, y) in [sh, el]:
        pass
    return lay


def sword(grip, tip, guard_half=1):
    lay = blank(W, H)
    gx, gy = grip
    tx, ty = tip
    # blade
    line(lay, gx + 1, gy + 1, tx, ty, "e")
    for (x, y) in list(zip(*np.where(lay.T >= 0))):
        pass
    line(lay, gx + 2, gy + 1, tx + 1, ty, "c")  # under-edge shadow
    line(lay, gx + 1, gy + 1, tx, ty, "f")
    put(lay, tx, ty, "W")
    # guard perpendicular-ish
    put(lay, gx + 2, gy, "h"); put(lay, gx, gy + 2, "g")
    put(lay, gx + 1, gy + 1, "h")
    # grip + pommel behind hand
    put(lay, gx, gy, "2"); put(lay, gx - 1, gy - 1, "h")
    return outline(lay, "1")


def idle_frame():
    c = blank(W, H)
    # far arm (behind)
    blit(c, arm(L(11, 13), L(10, 16), L(9, 19)), 0, 0)
    # legs
    blit(c, LEGS, *L(11, 23))
    # coat skirt, torso, head
    blit(c, SKIRT, *L(9, 20))
    blit(c, TORSO, *L(11, 12))
    blit(c, HEAD, *L(9, 2))
    # chain dagger at back hip: brass ring + grip, sheath pointing back-down
    for (x, y, k) in [(9, 19, "h"), (10, 19, "g"), (8, 20, "2"), (7, 21, "2"), (6, 22, "3"), (11, 20, "d"), (12, 21, "e")]:
        put(c, *L(x, y), k)
    # sword (front) + near arm
    blit(c, sword(L(20, 19), L(26, 28)), 0, 0)
    blit(c, arm(L(18, 13), L(19, 16), L(20, 19)), 0, 0)
    return c


if __name__ == "__main__":
    f = idle_frame()
    out = os.path.join(PREVIEWS, "tmp", "draft_idle.png")
    big = scaled(f, 8, BG_DEFAULT)
    small = scaled(f, 4, (214, 204, 228))
    im = Image.new("RGBA", (big.width + small.width + 20, big.height), BG_DEFAULT + (255,))
    im.alpha_composite(big, (0, 0)); im.alpha_composite(small, (big.width + 20, 0))
    im.save(out); print(out)
