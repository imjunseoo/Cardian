"""Gear rat (톱니쥐) — chapter 2, request A3. First pass, drawn in Python (rig.py), no PixelLab.
  Assets/Art/Enemies/gear_rat.aseprite        64x48, feet bottom centre, faces LEFT, the moss goblin's 10 tags
  Assets/Art/Enemies/gear_rat_field.aseprite  32x32, idle (down-left) / walk_in / idle_s / idle_e / idle_n
A small quick enemy (three per fight): dark plum fur, pink tail and feet, a little BRASS GEAR set in its ear
that turns. Standing height ~13 px. attack = a leap and bite (impact = 5th frame).
Run: python ArtSource/src/ch2/gear_rat.py [--no-build]"""
from rig import *
from outline_fix import unify_outline

W, H = 64, 48
FUR = "2234"; FUR_FAR = "0223"; PINK = "v998"
GROUND = 46

BASE = dict(x=33.0, y=40.0, tilt=0.0, st=1.0, hd=(0.0, 0.0), lf=(0.0, 0.0), lr=(0.0, 0.0), tail=(9.0, -5.0),
            gp=0.0, open=0.0, air=False, legs_up=False)


def P(base=BASE, **kw):
    return with_(base, **kw)


def draw(p, w=W, h=H):
    img = blank(w, h)
    x, y, st = p["x"], p["y"], p["st"]
    a = math.radians(p["tilt"])
    ca, sa = math.cos(a), math.sin(a)

    def R(dx, dy):
        return (x + dx * ca - dy * sa, y + dx * sa + dy * ca)

    def leg(hip, d, ramp, pink=True):
        dx, lift = d
        if p["legs_up"]:
            ft = (hip[0] + dx, hip[1] - 4.0)
        elif p["air"]:
            ft = (hip[0] + dx, hip[1] + 2.5)
        else:
            ft = (hip[0] + dx, GROUND - lift)
        paint(img, capsule(w, h, hip, ft, 1.3, 1.0), ramp, lit=0, dark=0, edge=False)
        if pink:
            sx = -1
            put(img, int(ft[0]), int(ft[1]), "9"); put(img, int(ft[0]) + sx, int(ft[1]), "9")

    # tail (behind everything)
    t0 = R(8.0 * st, 0.5)
    ex, ey = p["tail"]
    t2 = (t0[0] + ex, t0[1] + ey)
    t1 = (t0[0] + ex * 0.55, t0[1] + 2.5)
    for i in range(25):
        t = i / 24.0
        bx = (1 - t) ** 2 * t0[0] + 2 * (1 - t) * t * t1[0] + t * t * t2[0]
        by = (1 - t) ** 2 * t0[1] + 2 * (1 - t) * t * t1[1] + t * t * t2[1]
        put(img, int(bx), int(by), "9" if t < 0.75 else "8")
    # far legs
    leg(R(-4.0 * st - 1.5, 2.5), (p["lr"][0], p["lr"][1]), FUR_FAR)
    leg(R(5.5 * st - 1.5, 2.5), (p["lf"][0], p["lf"][1]), FUR_FAR)
    # body + haunch
    paint(img, ellipse(w, h, R(0, 0), 7.2 * st, 4.0, rot=p["tilt"]), FUR, lit=1, dark=1)
    paint(img, ellipse(w, h, R(4.2 * st, 0.3), 4.2, 4.2), FUR, lit=1, dark=1, edge=False)
    for k in (-2, 0, 2):                                            # paler belly line
        bx, by = R(k * st - 1, 3.3)
        put(img, int(bx), int(by), "5")
    # near legs
    leg(R(-5.0 * st, 3.0), p["lf"], FUR)
    leg(R(5.0 * st, 3.0), p["lr"], FUR)
    # head
    hx, hy = R(-8.0 * st, -1.0)
    hx += p["hd"][0]; hy += p["hd"][1]
    paint(img, ellipse(w, h, (hx + 3.0, hy - 3.6), 2.2, 2.4), FUR_FAR, lit=0, dark=0)            # far ear
    head = ellipse(w, h, (hx, hy), 4.0, 3.3) | poly(w, h, [(hx - 2, hy - 2.4), (hx - 7.2, hy + 1.2), (hx - 2, hy + 3.0)])
    if p["open"]:
        jaw = poly(w, h, [(hx - 1, hy + 2.0), (hx - 6.0, hy + 2.0 + p["open"]), (hx - 1, hy + 3.6 + p["open"] * 0.5)])
        paint(img, jaw, "0v" + "9" + "8", lit=0, dark=0)
        put(img, int(hx - 5), int(hy + 2), "W")
    paint(img, head, FUR, lit=1, dark=1)
    put(img, int(hx - 7), int(hy + 1), "9")                                                      # nose
    put(img, int(hx - 3), int(hy - 1), "l"); put(img, int(hx - 2), int(hy - 1), "0")            # eye
    put(img, int(hx - 5), int(hy + 2), "W") if p["open"] else None
    ec = (hx + 1.0, hy - 3.8)                                                                    # near ear = gear
    paint(img, ellipse(w, h, ec, 2.7, 2.7), FUR, lit=1, dark=0)
    paint(img, gear(w, h, ec, 1.3, 2.7, 6, phase=p["gp"]), "igh" + "n", lit=0, dark=0, edge=False)
    put(img, int(ec[0]), int(ec[1]), "i")
    return img


def finish(img):
    return fill_slits(unify_outline(close_outline(img)))


def frame(p, gp=None):
    if gp is not None:
        p = with_(p, gp=gp)
    return finish(draw(p))


def seq(poses, step=1 / 3.0):
    return [frame(p, i * step) for i, p in enumerate(poses)]


def L(a, b, t):
    return lerp_pose(a, b, t)


def build_tags():
    B = BASE
    S = P(x=34.0, y=40.0, tilt=10.0, hd=(0.0, 0.5), tail=(9.0, -5.0), lf=(-1.0, 0.0), lr=(1.0, 0.0), open=1.5)   # crouch
    TG = []
    TG.append(("idle", seq([B, P(hd=(0.0, -1.0)), P(hd=(-1.0, -1.0), tail=(9.0, -6.0)), P(hd=(0.0, -1.0), tail=(9.0, -6.0)),
                            B, P(tail=(9.0, -4.0))]), 130))
    wk = []
    for i in range(6):
        t = i / 6.0
        s_ = math.sin(2 * math.pi * t); c = math.cos(2 * math.pi * t)
        wk.append(P(y=39.5 + (0.5 if c > 0 else 0.0), lf=(2.5 * s_, 1.5 if c > 0.3 else 0.0),
                    lr=(-2.5 * s_, 1.5 if c < -0.3 else 0.0), tail=(9.0, -5.0 + s_)))
    TG.append(("walk_in", seq(wk), 100))
    TG.append(("ready", seq([P(hd=(0.0, -1.0)), L(B, S, 0.4), L(B, S, 0.8), S]), 90))
    TG.append(("stance", seq([S, S, P(S, y=39.5), P(S, y=39.5)], step=0.25), 150))
    A1 = P(S, x=36.0, tilt=14.0, st=0.92, tail=(8.0, -7.0))
    A2 = P(S, x=37.0, y=40.5, tilt=18.0, st=0.86, tail=(6.0, -10.0))
    A3 = P(x=31.0, y=34.0, tilt=-22.0, st=1.12, air=True, lf=(-3.0, 0.0), lr=(3.0, 0.0), tail=(9.0, 3.0), open=2.0)
    A4 = P(x=24.0, y=31.5, tilt=-4.0, st=1.18, air=True, lf=(-4.0, 0.0), lr=(4.0, 0.0), tail=(10.0, 1.0), open=3.0)
    A5 = P(x=20.0, y=35.0, tilt=20.0, st=1.12, air=True, lf=(-3.0, 0.0), lr=(4.0, 0.0), tail=(10.0, -4.0), open=3.0,
           hd=(0.0, 1.0))                                                                       # the bite (impact)
    A6 = P(x=22.0, y=39.5, tilt=8.0, st=0.95, tail=(9.0, -7.0), open=1.0)
    A7 = P(x=29.0, y=37.0, tilt=-8.0, air=True, lf=(1.0, 0.0), lr=(-1.0, 0.0), tail=(8.0, -2.0))
    TG.append(("attack", seq([A1, A2, A3, A4, A5, A6, A7, S]), 70))
    C = P(S, x=31.0, tilt=6.0, open=2.5, tail=(8.0, -7.0))
    TG.append(("clash", seq([C, P(C, x=32.0), P(C, x=32.0, y=39.5), P(C, y=39.5)], step=0.25), 80))
    TG.append(("clash_push", seq([P(C, x=35.0, tilt=-4.0, tail=(9.0, -3.0)), P(C, x=33.0, tilt=2.0), C]), 50))
    G1 = P(x=37.0, y=37.0, tilt=-28.0, lf=(-1.0, 3.0), lr=(1.0, 0.0), tail=(8.0, 4.0), open=2.0, hd=(0.0, -1.0))
    G2 = P(x=38.0, y=39.0, tilt=-10.0, lf=(-1.0, 1.0), tail=(9.0, -1.0), open=1.0)
    TG.append(("stagger", seq([G1, G2, L(G2, S, 0.6), S]), 80))
    H1 = P(x=36.0, y=38.5, tilt=-14.0, lf=(-1.0, 2.0), tail=(9.0, 2.0), open=2.0)
    TG.append(("hurt", seq([H1, P(H1, x=37.0), L(H1, S, 0.6), S]), 70))
    D1 = P(G1, x=38.0, y=35.0, tilt=-45.0, air=True)
    D2 = P(x=40.0, y=36.0, tilt=-100.0, air=True, tail=(6.0, 6.0), open=2.0)
    D3 = P(x=41.0, y=41.0, tilt=-165.0, air=True, tail=(-8.0, 3.0), open=2.0)
    DL = P(x=38.0, y=42.0, tilt=0.0, legs_up=True, lf=(-1.0, 0.0), lr=(1.0, 0.0), tail=(10.0, 2.0), hd=(0.0, 2.5), open=1.0)
    DL2 = P(DL, lf=(-2.0, 0.0), lr=(2.0, 0.0), hd=(0.0, 3.0), open=0.0)
    d = [frame(D1, 0.0), frame(D2, 1 / 3.0), frame(D3, 2 / 3.0), frame(DL, 0.8), frame(P(DL, y=41.5), 0.9)] + [frame(DL2, 0.9)] * 3
    TG.append(("death", d, 90))
    return TG


# ------------------------------------------------------------------ field (32x32)
FRONT = """
    ..00.....00..
    .0320...0hg0.
    .03200000gh0.
    ..023333320..
    .0234444320..
    .02l4444l20..
    .0234494320..
    ..02355320...
    .0233553320..
    .0234554320..
    .02345543200.
    .0223333220.9
    ..090..0900.9
    ..00...00.99.
"""
BACK = """
    ..00.....00..
    .0320...0hg0.
    .03200000gh0.
    ..023444320..
    .02344443220.
    .02344443220.
    .02334433220.
    .02344443220.
    .02344444320.
    .02344444320.
    .0233444332..
    ..02233322...
    ..090.9.090..
    ..00..9..00..
    ......99.....
"""


def field_tags():
    import field_chars
    def place32(img):
        ys, xs = np.where(img >= 0)
        c = blank(32, 32)
        sub = img[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        blit(c, sub, 16 - sub.shape[1] // 2, 32 - sub.shape[0])
        return c
    side = place32(frame(P(BASE, tail=(7.0, -6.0))))
    out = [("idle", field_chars.breathe(side, 0.5), 150)]
    wk = []
    for i in range(6):
        t = i / 6.0
        s_ = math.sin(2 * math.pi * t); c = math.cos(2 * math.pi * t)
        wk.append(place32(frame(P(tail=(7.0, -6.0 + s_), lf=(2.5 * s_, 1.5 if c > 0.3 else 0.0),
                                  lr=(-2.5 * s_, 1.5 if c < -0.3 else 0.0)), i / 3.0)))
    out.append(("walk_in", wk, 100))
    out.append(("idle_s", field_chars.breathe(place32(parse(FRONT)), 0.5), 150))
    out.append(("idle_e", field_chars.breathe(fliph(side), 0.5), 150))
    out.append(("idle_n", field_chars.breathe(place32(parse(BACK)), 0.5), 150))
    return out


def main(build=True):
    from enemy_value import apply as value_pass          # value pass (2026-11-30): lit back, dark belly (option B)
    tags = value_pass("gear_rat", build_tags())
    a = Asset("Assets/Art/Enemies/gear_rat.aseprite", 64, 48, ["body"], preview_bg=BG)
    for name, frames, ms in tags:
        a.tag(name, frames, ms)
    export(a, "ch2", build=build)
    st = tags[3][1][0]
    print(a.name, len(a.frames), "frames; stance height", 47 - np.where((st >= 0).any(1))[0].min() + 1)
    ft = value_pass("gear_rat_field", field_tags())
    b = Asset("Assets/Art/Enemies/gear_rat_field.aseprite", 32, 32, ["body"], preview_bg=BG)
    for name, frames, ms in ft:
        b.tag(name, frames, ms)
    export(b, "ch2", build=build)
    return tags, ft


if __name__ == "__main__":
    tags, ft = main("--no-build" not in sys.argv)
    t = {n: f for n, f, ms in tags}
    rows = [("a", t["idle"][:2] + t["walk_in"][1:3] + t["ready"][1:2] + t["stance"][:1] + t["clash"][:1]),
            ("b", t["attack"][:7]),
            ("c", t["clash_push"][:1] + t["stagger"][:2] + t["hurt"][:1] + t["death"][:3]),
            ("d", t["death"][3:6] + [np.pad(f, ((16, 0), (16, 16)), constant_values=-1) for f in
                                     (ft[0][1][0], ft[2][1][0], ft[3][1][0], ft[4][1][0])])]
    print(crop_sheet(rows, os.path.join(PREV, "_dbg_rat.png"), (4, 20, 56, 48), s=5, cols=7))
