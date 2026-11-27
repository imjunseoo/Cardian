"""Chapter 2 field NPCs (request B) — first pass, drawn in Python, no PixelLab.
  Assets/Art/Characters/npc_mirel / npc_guruk / npc_woodcutter / npc_shepherd / npc_sheep  (.aseprite)
  32x32, layer `body`, feet = bottom centre, tags idle_se / idle_ne / idle_s / idle_e / idle_n, 4x150 each,
  every idle = ONE still + field_chars.breathe() (the verify rule).
How: a small "cylinder chibi": the head and body are treated as cylinders seen from angle psi (0 = facing the
camera = s, 45 = se, 90 = e, 135 = ne, 180 = n), so the face, eyes, glasses, apron, braid, backpack ... land
in the right place for all five views from one description. A look is changed by editing its spec below.
Run: python ArtSource/src/ch2/ch2_npcs.py [--no-build]"""
from rig import *
from outline_fix import unify_outline
import field_chars

W = H = 32
CX = 16.0
VIEWS = (("idle_se", 45), ("idle_ne", 135), ("idle_s", 0), ("idle_e", 90), ("idle_n", 180))
SKINH = "vtss"


def chibi(psi, s):
    img = blank(W, H)
    ps = math.radians(psi)
    sh = s.get("short", 0)                      # px shorter (goblin)
    feet = 31.0
    hip = 23.6 + sh * 0.3
    shoulder = 14.0 + sh
    hc = (CX + 0.7 * math.sin(ps), 8.0 + sh)    # head centre
    hrx, hry = s.get("head", (5.6, 5.3))
    Rt = 3.2 + 1.2 * abs(math.cos(ps)) + s.get("fat", 0)
    back = math.cos(ps + math.pi)               # > 0: the back faces the camera
    parts = []                                  # (z, fn)

    def A(beta):                                # character angle -> (sin, cos) on screen
        a = ps + math.radians(beta)
        return math.sin(a), math.cos(a)

    # ---- legs / skirt
    def legs():
        for sgn in (-1, 1):
            sx_, z = A(90 * sgn)
            x = CX + 2.0 * sx_ + (0.6 * sgn * abs(math.sin(ps)))
            paint(img, capsule(W, H, (x, hip - 1), (x, feet - 1.5), 1.7), s["pants"], lit=1, dark=0)
            b = capsule(W, H, (x - 0.2 + 0.8 * math.sin(ps), feet - 0.6), (x + 0.6 * math.sin(ps), feet - 0.6), 1.7)
            b[: int(feet) - 1] = False
            paint(img, b, s["boots"], lit=0, dark=0)
        if s.get("skirt"):
            hem = s.get("hem", 28.0)
            m = poly(W, H, [(CX - Rt - 0.3, hip - 3.5), (CX + Rt + 0.3, hip - 3.5), (CX + Rt + 1.6, hem), (CX - Rt - 1.6, hem)])
            paint(img, m, s["skirt"], lit=1, dark=1)
    parts.append((-3, legs))

    # ---- torso (+ apron panel on the front)
    def torso():
        m = ellipse(W, H, (CX, (shoulder + hip) / 2 - 0.5), Rt + 0.6, (hip - shoulder) / 2 + 1.6)
        m |= poly(W, H, [(CX - Rt - 0.4, shoulder + 1), (CX + Rt + 0.4, shoulder + 1), (CX + Rt, hip), (CX - Rt, hip)])
        paint(img, m, s["top"], lit=1, dark=1)
        if s.get("apron"):
            lo = s.get("apron_to", 27.0)
            for y in range(int(shoulder) + 2, int(lo)):
                for x in range(W):
                    if img[y, x] < 0 or KEYS[img[y, x]] == "0":
                        continue
                    u = (x + 0.5 - CX) / (Rt + 1.2)
                    if abs(u) >= 1:
                        continue
                    beta = math.degrees(math.asin(u)) - psi
                    if abs(beta) < 38 and not (psi > 90):
                        img[y, x] = K[s["apron"][2 if u < 0.3 else 1]]
        if s.get("belt") and psi < 180:
            y = int(hip) - 3
            for x in range(int(CX - Rt), int(CX + Rt) + 1):
                if img[y, x] >= 0 and KEYS[img[y, x]] != "0":
                    img[y, x] = K[s["belt"]]
        if s.get("plaid"):
            for y in range(int(shoulder), int(hip)):
                for x in range(int(CX - Rt) - 1, int(CX + Rt) + 2):
                    if img[y, x] >= 0 and KEYS[img[y, x]] in s["top"][2:] and ((x % 3 == 0) or (y % 3 == 1)):
                        img[y, x] = K[s["plaid"]]
    parts.append((0, torso))

    # ---- arms
    for sgn in (-1, 1):
        sx_, z = A(90 * sgn)
        def arm(sx_=sx_, sgn=sgn):
            x = CX + (Rt + 0.9) * sx_
            top = (x, shoulder + 1.5)
            hand = (x + 0.3 * sx_, hip - 3.0)
            paint(img, capsule(W, H, top, hand, 1.6, 1.4), s.get("sleeve", s["top"]), lit=1, dark=0)
            hm = capsule(W, H, hand, (hand[0], hand[1] + 1.0), 1.5)
            hm[: int(hand[1])] = False
            paint(img, hm, s.get("hand", SKINH), lit=0, dark=0, edge=False)
            if s.get("staff") == sgn:
                paint(img, capsule(W, H, (hand[0] + sgn * 1.2, 3.5), (hand[0] + sgn * 1.2, feet), 0.7), s["staff_c"],
                      lit=0, dark=0, edge=False)
                hk = capsule(W, H, (hand[0] + sgn * 1.2, 3.5), (hand[0] - sgn * 1.2, 2.0), 0.7) | \
                     capsule(W, H, (hand[0] - sgn * 1.2, 2.0), (hand[0] - sgn * 2.2, 4.0), 0.7)
                paint(img, hk, s["staff_c"], lit=0, dark=0, edge=False)
        parts.append((1 if z >= -0.2 else -1, arm))

    # ---- things on the back (rack / pack)
    if s.get("back"):
        def backitem():
            s["back"](img, psi, CX + (Rt + 1.5) * math.sin(ps + math.pi), shoulder, hip, back)
        parts.append((7 if back > 0.3 else -4, backitem))

    # ---- hair behind the head (braid / bun), ears
    def hairback():
        bx = hc[0] + (hrx - 0.8) * math.sin(ps + math.pi)
        if s.get("braid"):
            end = (bx + 0.5 * math.sin(ps + math.pi), hip - 3.0)
            m = capsule(W, H, (bx, hc[1] + 1.0), end, 1.5, 1.2)
            paint(img, m, s["hair"], lit=0, dark=0)
            for y in range(int(hc[1]) + 4, int(end[1]), 2):                 # plait notches
                for x in range(W):
                    if m[y, x] and KEYS[img[y, x]] != "0":
                        img[y, x] = K[s["hair"][1]]
            put(img, int(end[0]), int(end[1]), s.get("ribbon", "B"))
        if s.get("bun"):
            paint(img, ellipse(W, H, (bx, hc[1] - 3.0), 2.6, 2.4), s["hair"], lit=1, dark=1)
    parts.append((5 if back > 0.3 else 3.5, hairback))

    def ears(front):
        for sgn in (-1, 1):
            sx_, z = A(90 * sgn)
            if (z >= -0.1) != front:
                continue
            root = (hc[0] + 4.4 * sx_, hc[1] + 0.5)
            tip = (root[0] + 5.2 * sx_ - 4.2 * math.sin(ps) * abs(z), root[1] - 3.0)
            m = poly(W, H, [(root[0], root[1] - 2.2), tip, (root[0], root[1] + 2.0)])
            paint(img, m, s["skin"], lit=1, dark=0)
    if s.get("ears"):
        parts.append((3.8, lambda: ears(False)))
        parts.append((4.5, lambda: ears(True)))

    # ---- head: hair cap + face window + features
    def head():
        hm = ellipse(W, H, hc, hrx, hry)
        paint(img, hm, s["hair"] if s.get("hair") else s["skin"], lit=1, dark=1)
        face = np.zeros_like(hm)
        fw = s.get("face_w", 62) + 16 * abs(math.sin(ps))
        for y, x in zip(*np.where(hm)):
            if img[y, x] == K[(s["hair"] if s.get("hair") else s["skin"])[0]] and s.get("hair"):
                pass
            u = max(-1.0, min(1.0, (x + 0.5 - hc[0]) / hrx))
            v = (y + 0.5 - hc[1]) / hry
            beta = math.degrees(math.asin(u)) - psi
            hl = s.get("hairline", -0.28) + (0.10 if abs(beta) > 28 else 0.0) + s.get("part", 0.0) * (1 if abs(beta) < 8 else 0)
            if abs(beta) < fw and v > hl and v < 0.93:
                face[y, x] = True
        face &= ~(hm & dilate(~hm, 1, diag=False)) if psi == 0 else np.ones_like(face)
        if s.get("hair"):
            sk = s["skin"]
            img[face] = K[sk[3]]
            under = face & ~shift(face, 0, 1)                    # shadow under the fringe
            img[under] = K[sk[2]]
            if s.get("beard"):
                for y, x in zip(*np.where(face)):
                    if (y + 0.5 - hc[1]) / hry > 0.55:
                        img[y, x] = K[s["beard"]]
            rimf = face & dilate(~hm, 1, diag=False)
            img[rimf] = K["0"]
        ey = int(round(hc[1] + s.get("eye_y", 0.6)))
        for sgn in (-1, 1):
            a = ps + math.radians(24 * sgn)
            if abs(math.sin(a)) > 0.985 or math.cos(a) < 0.12:
                continue
            ex = int(hc[0] + hrx * 0.86 * math.sin(a))
            put(img, ex, ey, s.get("eye", "1"))
            if not s.get("flat_eye"):
                put(img, ex, ey + 1, s.get("eye2", s.get("eye", "1")))
            if s.get("glasses"):
                g = s["glasses"]
                out_ = 1 if ex + 0.5 >= hc[0] else -1
                for dx, dy in ((out_, 0), (0, 2), (out_, 1)):
                    if face[min(H - 1, ey + dy), min(W - 1, max(0, ex + dx))]:
                        put(img, ex + dx, ey + dy, g)
        a = ps
        if math.cos(a) > 0.25 and s.get("mouth"):
            mx = int(hc[0] + hrx * 0.62 * math.sin(a))
            put(img, mx, int(hc[1] + 3.2), s["mouth"])
            if s.get("mouth_w"):
                put(img, mx + 1, int(hc[1] + 3.2), s["mouth"])
        if s.get("locks"):                                       # hair strands framing the face
            for sgn in (-1, 1):
                sx_, z = A(78 * sgn)
                if z < -0.3:
                    continue
                x = hc[0] + (hrx - 1.0) * sx_
                paint(img, capsule(W, H, (x, hc[1]), (x, hc[1] + s["locks"]), 1.3), s["hair"], lit=0, dark=0)
        if s.get("hat"):
            s["hat"](img, psi, hc, hrx, hry)
    parts.append((4, head))

    for z, fn in sorted(parts, key=lambda t: t[0]):
        fn()
    return fill_slits(unify_outline(img))


# ------------------------------------------------------------------ back items / hats
def rack(img, psi, bx, shoulder, hip, back):
    """Mirel's portable engraving stand: a wooden frame taller than her shoulders with a pale plate and a cyan line"""
    ps = math.radians(psi)
    wid = 3.2 + 2.6 * abs(math.cos(ps))                     # seen from the side it is thin
    cx = bx if abs(math.sin(ps)) > 0.3 else CX
    cx += 0.6 * math.sin(ps + math.pi)
    top, bot = shoulder - 6.5, hip - 1.0
    m = poly(W, H, [(cx - wid, top), (cx + wid, top), (cx + wid, bot), (cx - wid, bot)])
    paint(img, m, "0igh", lit=1, dark=1)
    if back > 0.3:                                          # the plate is on the outer face
        pm = poly(W, H, [(cx - wid + 1.5, top + 2), (cx + wid - 1.5, top + 2), (cx + wid - 1.5, bot - 3), (cx - wid + 1.5, bot - 3)])
        paint(img, pm, "3566", lit=0, dark=1, edge=False)
        for k in range(-2, 3):
            put(img, int(cx + k * 0.9), int(top + 5 + (k % 2)), "B")
        put(img, int(cx), int(top + 8), "A"); put(img, int(cx - 1), int(top + 9), "B"); put(img, int(cx + 1), int(top + 9), "B")
    else:
        for y in (top + 2, top + 5):                        # frame rungs seen past the head / shoulder
            for x in range(int(cx - wid) + 1, int(cx + wid)):
                if get(img, x, int(y)) == "g":
                    put(img, x, int(y), "i")


def pack(img, psi, bx, shoulder, hip, back):
    """Guruk's pedlar pack: a bulging sack with gears and dried mushrooms tied on"""
    ps = math.radians(psi)
    cx = bx if abs(math.sin(ps)) > 0.3 else CX
    cx += 1.2 * math.sin(ps + math.pi)
    wid = 4.0 + 2.2 * abs(math.cos(ps))
    c = (cx, (shoulder + hip) / 2 - 2.0)
    paint(img, ellipse(W, H, c, wid, 6.2), "0v" + "ug", lit=1, dark=2)
    paint(img, capsule(W, H, (c[0] - wid + 1, c[1] - 5.5), (c[0] + wid - 1, c[1] - 5.5), 1.5), "0ijg", lit=1, dark=0)   # bedroll
    for dx, dy, col in ((-2.5, -8.2, "98"), (0.5, -9.0, "98"), (2.8, -8.0, "kl")):       # mushrooms on top
        x, y = int(c[0] + dx), int(c[1] + dy)
        put(img, x, y + 1, "7"); put(img, x - 1, y, col[0]); put(img, x, y, col[1]); put(img, x + 1, y, col[0])
        put(img, x, y - 1, col[1])
    if back > -0.5:
        g = gear(W, H, (c[0] + 0.5 * math.sin(ps + math.pi) * 3, c[1] + 1.5), 1.6, 3.0, 6, phase=0.3)
        paint(img, g, "igh" + "n", lit=0, dark=0, edge=False)
        put(img, int(c[0] + 0.5 * math.sin(ps + math.pi) * 3), int(c[1] + 1.5), "0")
        put(img, int(c[0] - 2), int(c[1] + 4.5), "h"); put(img, int(c[0] + 2), int(c[1] - 2), "d")


def kerchief(img, psi, hc, hrx, hry):
    """shepherd's head scarf: covers the crown, knot under the chin side"""
    m = ellipse(W, H, (hc[0], hc[1] - 1.2), hrx + 0.5, hry - 0.6)
    m[int(hc[1]) + 1:] = False
    ps = math.radians(psi)
    keep = np.zeros_like(m)
    for y, x in zip(*np.where(m)):
        u = max(-1.0, min(1.0, (x + 0.5 - hc[0]) / (hrx + 0.5)))
        beta = math.degrees(math.asin(u)) - psi
        v = (y + 0.5 - hc[1]) / hry
        if not (abs(beta) < 50 and v > -0.45):
            keep[y, x] = True
    paint(img, keep, "0k" + "lm", lit=1, dark=1)


def cap(img, psi, hc, hrx, hry):
    """woodcutter's flat wool cap with a short peak towards the face"""
    ps = math.radians(psi)
    m = ellipse(W, H, (hc[0], hc[1] - 3.6), hrx + 0.2, 2.4)
    m[int(hc[1]) - 2:] = False
    paint(img, m, "0234", lit=1, dark=1)
    if math.cos(ps) > -0.3:
        px_ = hc[0] + (hrx - 0.5) * math.sin(ps)
        paint(img, capsule(W, H, (px_ - 2 * math.cos(ps), hc[1] - 2.8), (px_ + 2 * math.cos(ps) + 1.5 * math.sin(ps), hc[1] - 2.8), 0.8),
              "0223", lit=0, dark=0)


# ------------------------------------------------------------------ the people
MIREL = dict(hair="0ijg", skin="vuts", braid=True, locks=4.5, ribbon="B", glasses="h", eye="1", mouth="u",
             top="0eff"[0] + "eff", sleeve="0effW"[:1] + "efW", hand="0223", apron="0244", apron_to=27.0,
             skirt="0opq", pants="0v" + "tt", boots="0122", back=rack, hairline=-0.22, part=-0.12)
GURUK = dict(skin="opqr", ears=True, eye="C", eye2="B", mouth="o", mouth_w=True, short=3, head=(5.8, 5.2), fat=0.6,
             top="0ijg", sleeve="0pqr", hand="opqr", apron="3eff", apron_to=26.0, belt="h",
             pants="0v" + "uu", boots="0122", back=pack)
WOODCUTTER = dict(hair="0v" + "2v", skin="vuts", beard="u", eye="2", flat_eye=True, mouth="v", mouth_w=True, hat=cap,
                  top="0klm", sleeve="0klm", plaid="k", belt="2", pants="0abc", boots="0v" + "2v", fat=0.5, hairline=-0.1)
SHEPHERD = dict(hair="0def", skin="vuts", eye="2", flat_eye=True, mouth="u", hat=kerchief, bun=True,
                top="0345", sleeve="0345", apron="3eff", apron_to=22.0, skirt="0opq", hem=29.0, pants="0v" + "tt",
                boots="0122", staff=1, staff_c="0vig"[:2] + "ii", hairline=-0.1, short=1)


def plaid(img, s):
    return img


# ------------------------------------------------------------------ the sheep (솜털이)
def sheep(psi):
    img = blank(W, H)
    ps = math.radians(psi)
    side = abs(math.sin(ps)); front = math.cos(ps)
    rx = 5.6 + 3.4 * side
    c = (CX - 0.5 * math.sin(ps), 23.5)
    WOOL = "4eff"[:1] + "efW"
    for sgn in (-1, 1):                                               # legs
        for k in (-1, 1):
            x = c[0] + k * (rx - 2.4) * (0.55 + 0.45 * side) + sgn * 0.9 * (1 - side) * 0
            if side < 0.3:
                x = c[0] + sgn * 2.6 + k * 0.0
            paint(img, capsule(W, H, (x, 26.0), (x, 30.8), 1.25), "0123", lit=0, dark=0)
    head_dx = (rx - 0.5) * math.sin(ps)
    hc = (c[0] + head_dx, 20.5 + 2.5 * max(0.0, front) - 1.0 * max(0.0, -front))

    def head():
        paint(img, ellipse(W, H, hc, 3.0, 3.4), "0234", lit=1, dark=1)
        for sgn in (-1, 1):                                           # ears
            ex = hc[0] + sgn * 3.2 * abs(math.cos(ps)) - 1.5 * math.sin(ps) * (1 if sgn > 0 else 0.2)
            paint(img, capsule(W, H, (ex, hc[1] - 1.5), (ex + sgn * 1.5 * abs(math.cos(ps)) - 1.2 * math.sin(ps), hc[1] - 0.8), 1.0),
                  "0234", lit=0, dark=0)
        if front > -0.2:
            for sgn in (-1, 1):
                a = ps + math.radians(30 * sgn)
                if math.cos(a) > 0.15:
                    put(img, int(hc[0] + 2.8 * math.sin(a)), int(hc[1] - 0.5), "7")
            put(img, int(hc[0] + 2.0 * math.sin(ps)), int(hc[1] + 2.2), "9")
        paint(img, ellipse(W, H, (hc[0] - 0.3 * math.sin(ps), hc[1] - 3.2), 2.2, 1.5), WOOL, lit=1, dark=0)   # wool cap

    def body():
        m = ellipse(W, H, c, rx, 5.6)
        for k in range(7):                                            # fluffy rim
            a = k / 7.0 * 2 * math.pi + 0.4
            m |= ellipse(W, H, (c[0] + (rx - 0.6) * math.cos(a), c[1] + 4.6 * math.sin(a)), 2.2, 2.2)
        paint(img, m, WOOL, lit=2, dark=2)
        for dx, dy, k in ((-2, -3, "z"), (-1, -3, "y"), (2, 1, "z"), (3, 1, "y"), (-3, 2, "y")):     # strands of moss
            if m[int(c[1] + dy), int(c[0] + dx * (0.6 + 0.6 * side))]:
                put(img, int(c[0] + dx * (0.6 + 0.6 * side)), int(c[1] + dy), k)
        if front < -0.5:                                              # tail seen from behind
            paint(img, ellipse(W, H, (c[0], c[1] + 1.0), 1.6, 1.6), WOOL, lit=1, dark=1)
    if front < -0.2:
        head(); body()
    else:
        body(); head()
    return fill_slits(unify_outline(img))


NPCS = (("mirel", lambda psi: chibi(psi, MIREL)), ("guruk", lambda psi: chibi(psi, GURUK)),
        ("woodcutter", lambda psi: chibi(psi, WOODCUTTER)), ("shepherd", lambda psi: chibi(psi, SHEPHERD)),
        ("sheep", sheep))


def stills(fn):
    # finishing pass by the dot session (2026-11-26): volume from the top-left light on every colour mass,
    # before breathe() — see ArtSource/src/field/polish_npc.py
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "field"))
    from polish_npc import polish
    return {name: polish(fill_slits(fn(psi), min_run=2)) for name, psi in VIEWS}


def main(build=True):
    allv = {}
    for nm, fn in NPCS:
        st = stills(fn)
        allv[nm] = st
        a = Asset(f"Assets/Art/Characters/npc_{nm}.aseprite", 32, 32, ["body"], preview_bg=BG)
        for tag, _ in VIEWS:
            a.tag(tag, field_chars.breathe(st[tag], 0.5 if nm == "sheep" else 0.45), 150)
        export(a, "ch2", build=build)
    return allv


if __name__ == "__main__":
    allv = main("--no-build" not in sys.argv)
    rows = [(nm, [v[t] for t in ("idle_s", "idle_se", "idle_e", "idle_ne", "idle_n")]) for nm, v in allv.items()]
    print(crop_sheet(rows, os.path.join(PREV, "_dbg_npc.png"), (3, 2, 29, 32), s=5))
