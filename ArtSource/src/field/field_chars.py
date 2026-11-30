"""Field (isometric test) characters, 32x32, feet = bottom centre:
- Assets/Art/Characters/heroine_field.aseprite  idle_se 4x150, walk_se 6x100, idle_ne 4x150, walk_ne 6x100
  (se = facing screen down-right, ne = up-right / 3/4 back; the game mirrors them for sw / nw)
  + idle_e / walk_e (screen right, side view), idle_s / walk_s (screen down, front), idle_n / walk_n (screen up,
  back) 4x150 / 6x100 — w = the game mirrors e
- Assets/Art/Enemies/moss_goblin_field.aseprite  idle 4x150, walk_in 6x100 (facing screen down-left)
  + idle_s / idle_e / idle_n 4x150 (its PixelLab rotations + breathe(), 0 generations)
Source: PixelLab create_character (pro, 36 px, low top-down, Cardian palette, the battle sprite as
concept art) -> idle = template breathing-idle; heroine walk = v3 custom ("sword stays lowered in the
right hand": the template walk dropped the sword on half the frames); goblin walk = template walking.
Frames are not redrawn: each clip is placed so its feet centre sits on x 15.5 and its lowest foot on
row 31 (one offset per clip, so the walk bob and sway stay as drawn).
Run: python ArtSource/src/field/field_chars.py [--no-build]"""
import sys, os, glob
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
import numpy as np
from PIL import Image
from px import *
from pl_import import to_index

SRC = os.path.join(ROOT, "ArtSource", "pixellab", "field")
FEET_ROWS = 4  # rows from the lowest opaque row used to find the feet centre


def clip(folder):
    return [to_index(Image.open(p)) for p in sorted(glob.glob(os.path.join(SRC, folder, "f*.png")))]


def place(frames, size=32):
    """one offset for the whole clip: lowest foot -> row size-1, feet centre -> x (size-1)/2."""
    bottom = max(np.where((f >= 0).any(1))[0].max() for f in frames)
    xs = []
    for f in frames:
        rows = f[bottom - FEET_ROWS + 1:bottom + 1]
        cols = np.where((rows >= 0).any(0))[0]
        if len(cols):
            xs.append((cols.min() + cols.max()) / 2)
    cx = float(np.median(xs))
    dx = int(round((size - 1) / 2 - cx))
    dy = (size - 1) - bottom
    out = []
    for f in frames:
        c = blank(size, size)
        blit(c, f, dx, dy)
        lost = (f >= 0).sum() - (c >= 0).sum()
        assert lost == 0, f"{lost} px fell off the {size}x{size} canvas"
        out.append(c)
    return out


def heroine():
    # straight directions (main 2026-11-25, user: "캐릭터 회전할 때마다 어색하다, 방향을 더 늘려야 할 듯"):
    # the top-down test clips are the SAME PixelLab character, view and canvas (south / north / east idle =
    # template breathing-idle, walks = v3 custom with the sword kept low; walk south = the fixed walk_down2).
    # West side drawn on its own (user: "따로 그리고" — mirroring moved the pin / sword to her left), and the
    # setting check (pin = her right side of the head, sword = her right hand) fixed south-east, whose
    # template clips had the sword in her far LEFT hand: see heroine_dirs.py. Those idles = breathe() of the
    # fixed stills, those walks = PixelLab v3 started from the fixed stills.
    # idle n / ne / e (main 2026-11-25, user: "12시방향 ..., 1시~3시방향을 바라보는 모습의 Idle모션이 어색함"):
    # the PixelLab breathing-idle templates of those three jittered — the whole figure slid 1 px left/up
    # between frames (ne), the hand / sword / coat hem were redrawn differently every frame with stray light
    # pixels (e), the hairpin and the far arm wobbled (n). Now like the idles nobody minded (se, w, sw, nw):
    # one clean still (the character's own rotation, pin / sword already right) + breathe() at 150 ms.
    import heroine_dirs
    st = heroine_dirs.stills()
    rot = lambda d: still(os.path.join(SRC, "heroine", "rot", d + ".png"))
    return [("idle_se", place(breathe(st["south-east"])), 150), ("walk_se", place(clip("heroine/walk3_se")), 100),
            ("idle_ne", place(breathe(rot("north-east"))), 150), ("walk_ne", place(clip("heroine/walk2_ne")), 100),
            ("idle_e", place(breathe(rot("east"))), 150), ("walk_e", place(clip("top/h_walk_side")), 100),
            ("idle_s", place(breathe(rot("south"))), 150),
            ("walk_s", place(head_swap(clip("top/h_walk_down2"), rot("south"))), 100),
            ("idle_n", place(breathe(rot("north"))), 150), ("walk_n", walk_back(place([rot("north")])[0]), 100),
            ("idle_w", place(breathe(st["west"])), 150), ("walk_w", place(clip("heroine/walk_w2")), 100),
            ("idle_sw", place(breathe(st["south-west"])), 150), ("walk_sw", place(clip("heroine/walk_sw")), 100),
            ("idle_nw", place(breathe(st["north-west"])), 150), ("walk_nw", place(clip("heroine/walk_nw")), 100)]


# 6-frame walk seen from behind: (left boot lift, right boot lift, body bob); a boot lifts 1 -> 2 -> 1 while
# the other stays planted; the body rises 1 px when a boot is at its highest
BACK_STEPS = [(1, 0, 0), (0, 1, 0), (0, 2, 1), (0, 1, 0), (1, 0, 0), (2, 0, 1)]


def walk_back(base):
    """north walk (main 2026-11-25, user: "메인 캐릭터가 12시방향으로 걸어가는 모션도 어색해"): the PixelLab walk
    kept both boots almost still under the long coat (she slid) and redrew the hair outline every frame.
    Rebuilt from the north still: boots lift in turn (a raised boot shows less of itself under the hem), the
    upper body bobs 1 px at the passing frames, the hem sways 1 px toward the lifted leg; head, hair, pin and
    sword stay the still's (no redraw flicker). base = the placed 32x32 north still (boots on rows 30-31)."""
    bottom = int(np.where((base >= 0).any(1))[0].max())          # 31
    boots_top = bottom - 1                                        # rows 30-31 are the boots
    cols = np.where((base[boots_top:bottom + 1] >= 0).any(0))[0]
    # split the boot columns into the two boots (a gap column between them)
    groups, cur = [], [cols[0]]
    for c in cols[1:]:
        if c == cur[-1] + 1:
            cur.append(c)
        else:
            groups.append(cur); cur = [c]
    groups.append(cur)
    left, right = groups[0], groups[1]          # (a third group further right = the sword tip)
    body = base.copy()
    body[boots_top:bottom + 1, :] = T
    ys, xs = np.where(base >= 0)
    hem = boots_top - 1                                           # the coat's lowest row
    frames = []
    for li, ri, bob in BACK_STEPS:
        f = blank(32, 32)
        b = body.copy()
        # hem sway: the coat's lower 4 rows lean 1 px toward the lifted leg
        sway = 1 if ri == 2 else -1 if li == 2 else 0
        if sway:
            low = b[hem - 3:hem + 1].copy()
            b[hem - 3:hem + 1] = T
            blit(b, low, sway, hem - 3)
        if bob:                                                    # body up 1, the row above the hem doubled
            top = int(np.where((b >= 0).any(1))[0].min())
            b[top - 1:hem - 1] = b[top:hem].copy()
        blit(f, b, 0, 0)
        for grp, lift in ((left, li), (right, ri)):
            x0, x1 = grp[0], grp[-1] + 1
            boot = base[boots_top:bottom + 1, x0:x1]
            if lift == 0:
                blit(f, boot, x0, boots_top)
            elif lift == 1:                                        # raised: only its upper row, one up
                blit(f, boot[:1], x0, boots_top)
                f[bottom, x0:x1] = T
                f[boots_top, x0:x1] = np.where(boot[0] >= 0, boot[0], f[boots_top, x0:x1])
            else:                                                  # highest: just the sole under the hem
                f[boots_top, x0:x1] = np.where(boot[1] >= 0, boot[1], T)
                f[bottom, x0:x1] = T
        frames.append(f)
    return frames


def _chin(img, lo=6, hi=20):
    """the lowest head row: the last row (lo..hi) with >= 4 light-skin pixels"""
    rows = [y for y in range(lo, hi) if int((img[y] == K["s"]).sum()) >= 4]
    return max(rows)


def head_swap(frames, still):
    """south walk (main 2026-11-25, user: "6시를 바라보는 캐릭터도 좀 어색하네"): the walk's head was drawn
    with BOTH eyes open (her bangs cover the right eye — the portrait / the south still) and a shorter head than
    the idle. Every walk frame gets the still's head (top .. chin), placed on that frame's own chin (the bob
    stays) and centred on that frame's head; the body, legs and sword stay as walked."""
    cs = _chin(still)
    ts = int(np.where((still >= 0).any(1))[0].min())
    head = still[ts:cs + 1]
    hx = np.where((head >= 0).any(0))[0]
    hcx = (hx.min() + hx.max()) / 2.0
    out = []
    for f in frames:
        cf = _chin(f)
        tf = int(np.where((f >= 0).any(1))[0].min())
        fx = np.where((f[tf:cf + 1] >= 0).any(0))[0]
        fcx = (fx.min() + fx.max()) / 2.0
        g = f.copy()
        g[:cf + 1] = T
        blit(g, head, int(round(fcx - hcx)), cf - (cs - ts))
        out.append(g)
    return out


def pin_back(frames):
    """the template idle seen from behind lost her hairpin (the walk and the north rotation have it on the
    right of the head): put it back, one pixel in from the head's right outline, 4 rows under its top"""
    out = []
    for f in frames:
        f = f.copy()
        top = int(np.where((f >= 0).any(1))[0].min())
        row = f[top + 4]
        right = int(np.where(row >= 0)[0].max())
        f[top + 4, right - 1] = K["h"]
        out.append(f)
    return out


def breathe(base, seam_frac=0.45):
    """4-frame idle from one still (0 generations), like PixelLab's breathing-idle template: frames 2-3 lift
    everything above the chest line 1 px (the chest row is doubled, so nothing opens). base: index image."""
    ys = np.where((base >= 0).any(1))[0]
    top, bottom = ys.min(), ys.max()
    seam = top + int(round(seam_frac * (bottom - top)))
    up = base.copy()
    up[top - 1:seam] = base[top:seam + 1] if top > 0 else up[top - 1:seam]
    return [base, up, up, base]


def still(path):
    return to_index(Image.open(path))


def goblin():
    # + idle_s / idle_e / idle_n (main 2026-11-25): the character's own rotations + breathe()
    # idle (main 2026-11-25: NPC / goblin idles flickered): the template's first frame + breathe(), like the
    # other idles (the template redrew the goblin every frame, 110-250 px changed)
    g = os.path.join(SRC, "goblin", "rot")
    return [("idle", breathe(place(clip("goblin/idle_sw")[:1])[0]), 150),
            ("walk_in", place(clip("goblin/walk_sw")), 100),
            ("idle_s", breathe(place([still(os.path.join(g, "south.png"))])[0]), 150),
            ("idle_e", breathe(place([still(os.path.join(g, "east.png"))])[0]), 150),
            ("idle_n", fill_slits(breathe(place([still(os.path.join(g, "north.png"))])[0]),
                                  [(15, y) for y in range(29, 32)] + [(20, y) for y in range(25, 28)]), 150)]


def fill_slits(frames, pts):
    """close 1 px vertical slits (verify rule) with the colour of the pixel to their left"""
    out = []
    for f in frames:
        f = f.copy()
        for x, y in pts:
            if f[y, x] < 0 and f[y, x - 1] >= 0:
                f[y, x] = f[y, x - 1]
        out.append(f)
    return out


def _valued(name, tags):
    """the enemy value pass (2026-11-30, ArtSource/src/enemies/enemy_value.py) on the finished frames"""
    sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "enemies"))
    from enemy_value import apply
    return apply(name, tags)


def main(build=True):
    for out, tags in (("Assets/Art/Characters/heroine_field.aseprite", heroine()),
                      ("Assets/Art/Enemies/moss_goblin_field.aseprite", _valued("moss_goblin_field", goblin()))):
        a = Asset(out, 32, 32, ["body"], preview_bg=(214, 204, 228))
        for name, frames, ms in tags:
            a.tag(name, frames, ms)
        export(a, "field", build=build)
        print(out, [t[0] for t in a.tags], len(a.frames), "frames")


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
