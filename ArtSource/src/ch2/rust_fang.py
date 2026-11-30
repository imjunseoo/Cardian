"""Rust Fang (녹슨 이빨) — chapter 2 boss, request A2. First pass, drawn in Python (rig.py), no PixelLab.
  Assets/Art/Enemies/rust_fang.aseprite   64x64, feet bottom centre (x 32, row 63), faces LEFT
  tags = the moss goblin's 10 + attack_big (10x70, impact = 7th frame)
Look: a goblin chief a head taller than the big moss goblin, hunched; the LOWER JAW IS A RUSTED GEAR that
keeps turning (one tooth every 3 frames in idle), rust plates + moss over the shoulders, a mace whose head is
a big rusted gear. Height standing ~59 px, everything stays inside x 2..61 (half width <= 30, UI_SPEC 13-5).
Run: python ArtSource/src/ch2/rust_fang.py [--no-build]"""
from rig import *
from outline_fix import unify_outline

W = H = 64
SKIN = "opqr"; SKIN_FAR = "0opq"
# value pass (main 2026-11-30, enemy_value.py: touching materials >= 12 L* apart, lit from the top left): head and chest one
# step lighter, legs one step darker (were all SKIN / SKIN_FAR)
SKIN_HEAD = SKIN_UP = "oqrw"; LEG = "0opq"; LEG_FAR = "00op"
RUST = "2ijg"; RUST_FAR = "02ij"
IRON = "0123"; BRASS = "igh" + "n"; MOSS = "oyzz"; BONE = "3567"; HIDE = "0v2v"
UP, FORE, THIGH, SHIN = 11.0, 11.0, 9.5, 9.5

# ------------------------------------------------------------------ poses
# pel = pelvis, ch = chest relative to the pelvis, hd = head centre relative to the chest,
# hf / hb = front / back hand (absolute; hb None = on the shaft), wa = weapon angle (deg, 0 = right, -90 = up),
# ff / fb = front / back ankle, jaw = gear phase (tooth periods), open = jaw drop px
STANCE = dict(pel=(36.0, 41.0), ch=(-4.0, -17.0), hd=(-12.0, -5.0), hf=(20.0, 39.0), hb=None, grip=0.0,
              wa=125.0, ff=(25.0, 60.0), fb=(43.0, 60.0), jaw=0.0, open=0.0, jx=0.0, fbend=1, bbend=1, wz=1)
# idle: upright, both hands on the shaft, the mace head resting on the ground in front like a cane
IDLE = with_(STANCE, pel=(35.0, 40.0), ch=(-2.0, -18.0), hd=(-12.0, -5.0), hf=(22.0, 40.0), wa=93.0,
             ff=(28.0, 60.0), fb=(41.0, 60.0))


def P(base=STANCE, **kw):
    return with_(base, **kw)


# ------------------------------------------------------------------ drawing
def weapon(img, hand, ang, grip=0.0):
    """gear mace: shaft through the hand, gear head at the far end. Returns the head centre."""
    a = math.radians(ang)
    ux, uy = math.cos(a), math.sin(a)
    butt = (hand[0] - ux * (6 + grip), hand[1] - uy * (6 + grip))
    head = (hand[0] + ux * (15 - grip), hand[1] + uy * (15 - grip))
    paint(img, capsule(W, H, butt, head, 1.4), "0v2u"[0] + "2v4", lit=1, dark=1)       # dark wood shaft
    paint(img, capsule(W, H, butt, butt, 2.0), BRASS, lit=1, dark=1)                   # pommel
    g = gear(W, H, head, 5.0, 7.6, 8, phase=ang / 45.0)
    paint(img, g, RUST, lit=1, dark=2, speck=("i", 0.18), anchor=head, seed=3)
    paint(img, ellipse(W, H, head, 2.6, 2.6), BRASS, lit=1, dark=1)
    put(img, int(head[0]), int(head[1]), "0")
    return head


def limb(img, a, b, c, r0, r1, r2, ramp):
    paint(img, capsule(W, H, a, b, r0, r1), ramp)
    paint(img, capsule(W, H, b, c, r1, r2), ramp)


def draw(p):
    img = blank(W, H)
    pel = p["pel"]
    chest = (pel[0] + p["ch"][0], pel[1] + p["ch"][1])
    head = (chest[0] + p["hd"][0], chest[1] + p["hd"][1])
    tx, ty = p["ch"]
    tl = math.hypot(tx, ty)
    ux, uy = tx / tl, ty / tl                       # torso axis (pelvis -> chest)
    nx, ny = uy, -ux                                # torso normal: +n = towards the BACK (right) when upright
    sh_f = (chest[0] - nx * 6.0 + ux * 1.0, chest[1] - ny * 6.0 + uy * 1.0)      # front (near) shoulder
    sh_b = (chest[0] + nx * 6.5 - ux * 1.0, chest[1] + ny * 6.5 - uy * 1.0)      # far shoulder
    hip_f = (pel[0] - 3.5, pel[1] + 2.0)
    hip_b = (pel[0] + 4.0, pel[1] + 2.0)
    hf = p["hf"]
    wa = math.radians(p["wa"])
    hb = p["hb"] or (hf[0] + math.cos(wa) * 6.0, hf[1] + math.sin(wa) * 6.0)   # second hand further up the shaft

    # --- far leg, far arm
    kb = ik(hip_b, p["fb"], THIGH, SHIN, -p["bbend"])
    limb(img, hip_b, kb, p["fb"], 5.0, 4.0, 3.2, LEG_FAR)
    foot(img, p["fb"], LEG_FAR)
    eb = ik(sh_b, hb, UP, FORE, 1)
    limb(img, sh_b, eb, hb, 4.2, 3.6, 3.2, SKIN_FAR)
    paint(img, capsule(W, H, ((eb[0] + hb[0]) / 2, (eb[1] + hb[1]) / 2), hb, 3.9, 3.6), IRON, lit=0, dark=1)   # far bracer
    paint(img, ellipse(W, H, hb, 3.4, 3.4), SKIN_FAR)

    if not p["wz"]:
        weapon(img, hf, p["wa"], p["grip"])

    # --- moss cloak down the back, torso
    back = (chest[0] - nx * 9.0 + ux * 1.0, chest[1] - ny * 9.0 + uy * 1.0)      # (-n = the back, screen right)
    low = (pel[0] - nx * 9.0 + ux * 3.0, pel[1] - ny * 9.0 + uy * 3.0)
    paint(img, capsule(W, H, back, low, 5.0, 3.5), MOSS, lit=1, dark=2, speck=("o", 0.10), anchor=pel, seed=5)
    belly = (pel[0] + ux * 5.0 - nx * 1.0, pel[1] + uy * 5.0 - ny * 1.0)
    paint(img, ellipse(W, H, belly, 10.5, 9.0), SKIN, lit=1, dark=2)
    chm = (chest[0] + ux * -2.0, chest[1] + uy * -2.0)
    paint(img, ellipse(W, H, chm, 12.0, 9.5, rot=math.degrees(math.atan2(uy, ux)) + 90), SKIN_UP, lit=2, dark=2)
    paint(img, capsule(W, H, (sh_b[0] - nx * 2, sh_b[1] - ny * 2), (pel[0] - nx * 9 + ux * 3, pel[1] - ny * 9 + uy * 3), 1.3),
          "0122", lit=0, dark=0)                                                 # strap across the chest
    for k in range(3):                                                           # belly scar
        put(img, int(belly[0] - 4 + k), int(belly[1] + 1 - k), "o")
    put(img, int(belly[0] + 2), int(belly[1] + 3), "p"); put(img, int(belly[0] + 3), int(belly[1] + 3), "p")
    # belt + loincloth
    b0 = (pel[0] - 9.0, pel[1] + 0.5); b1 = (pel[0] + 8.0, pel[1] + 1.5)
    paint(img, poly(W, H, [(pel[0] - 6, pel[1] + 1), (pel[0] + 3, pel[1] + 1), (pel[0] + 1, pel[1] + 11),
                           (pel[0] - 2, pel[1] + 8), (pel[0] - 5, pel[1] + 10)]), "0i" + "jg", lit=0, dark=1)
    paint(img, capsule(W, H, b0, b1, 1.6), IRON, lit=1, dark=0)
    put(img, int(pel[0] - 2), int(pel[1] + 1), "h"); put(img, int(pel[0] - 1), int(pel[1] + 1), "g")

    # --- near leg
    kf = ik(hip_f, p["ff"], THIGH, SHIN, -p["fbend"])
    limb(img, hip_f, kf, p["ff"], 5.4, 4.4, 3.4, LEG)
    paint(img, capsule(W, H, kf, kf, 3.4), IRON, lit=1, dark=1)                 # knee cap
    foot(img, p["ff"], LEG)

    # --- head
    head_group(img, head, p["jaw"], p["open"], p["jx"])

    # --- weapon, near arm, pauldron
    if p["wz"]:
        weapon(img, hf, p["wa"], p["grip"])
    ef = ik(sh_f, hf, UP, FORE, 1)
    limb(img, sh_f, ef, hf, 4.8, 4.2, 3.6, SKIN)
    paint(img, capsule(W, H, ((ef[0] + hf[0]) / 2, (ef[1] + hf[1]) / 2), hf, 4.4, 3.9), IRON, lit=1, dark=1)                                                     # bracer
    paint(img, ellipse(W, H, hf, 3.8, 3.8), SKIN)                               # fist
    put(img, int(hf[0] - 1), int(hf[1]), "p"); put(img, int(hf[0] + 1), int(hf[1]), "p")
    pc = (sh_f[0] + 2.5, sh_f[1] - 1.5)
    for sx, sy in ((-4.5, -6.5), (0.5, -8.0)):                                   # two iron spikes
        paint(img, poly(W, H, [(pc[0] + sx - 1.6, pc[1] - 2), (pc[0] + sx + 1.6, pc[1] - 2), (pc[0] + sx, pc[1] + sy)]),
              BONE, lit=1, dark=0)
    paint(img, ellipse(W, H, pc, 6.4, 4.6, rot=-12), RUST, lit=2, dark=2, speck=("i", 0.2), anchor=pc, seed=4)
    paint(img, ellipse(W, H, (pc[0] + 3.5, pc[1] - 2.5), 3.2, 2.2), MOSS, lit=1, dark=1)
    put(img, int(pc[0] - 3), int(pc[1] + 1), "h"); put(img, int(pc[0] + 1), int(pc[1] + 2), "h")
    return img


def foot(img, ankle, ramp):
    ax, ay = ankle
    paint(img, poly(W, H, [(ax - 7.5, ay + 4), (ax - 5, ay + 0.5), (ax - 1, ay - 2), (ax + 3.5, ay - 1), (ax + 4, ay + 4)]), ramp)
    for cx in (-7, -5, -3):                                                     # claws
        put(img, int(ax + cx), int(ay + 3), "6")


def head_group(img, c, jaw, opened, jx=0.0):
    cx, cy = c
    # far ear, gear jaw (under the skull), skull, near ear, helmet plate, face
    paint(img, poly(W, H, [(cx + 3, cy - 5), (cx + 13, cy - 15), (cx + 9, cy - 1)]), SKIN_FAR)
    gc = (cx - 3.5 + jx, cy + 8.0 + opened)
    paint(img, gear(W, H, gc, 6.6, 9.8, 9, phase=jaw), "ijgh", lit=1, dark=2, speck=("j", 0.25), anchor=gc, seed=7)
    paint(img, ellipse(W, H, gc, 2.4, 2.4), BRASS)
    put(img, int(gc[0]), int(gc[1]), "0")
    skull = ellipse(W, H, (cx, cy - 0.5), 9.5, 8.0, rot=-6) | ellipse(W, H, (cx - 7.5, cy + 2.0), 4.2, 3.6)
    paint(img, skull, SKIN_HEAD, lit=2, dark=2)
    # iron bracket bolting the gear to the cheek
    paint(img, capsule(W, H, (cx + 4.5, cy + 3.0), (gc[0] + 2.0, gc[1] - 0.5), 2.0, 1.6), IRON, lit=1, dark=0)
    put(img, int(cx + 4), int(cy + 3), "h")
    # near ear: long, pointing back-up, notched
    ear = poly(W, H, [(cx + 4, cy - 4), (cx + 16, cy - 14), (cx + 13, cy - 6), (cx + 14.5, cy - 4.5), (cx + 9, cy + 3)])
    paint(img, ear, SKIN_HEAD, lit=1, dark=1)
    paint(img, poly(W, H, [(cx + 7, cy - 2), (cx + 13, cy - 9), (cx + 10, cy - 1)]), "oopp", lit=0, dark=0, edge=False)
    # rusted helmet plate over the crown + iron spike + moss
    paint(img, poly(W, H, [(cx - 8, cy - 5.5), (cx - 2, cy - 10), (cx + 5, cy - 9), (cx + 7, cy - 4.5), (cx + 1, cy - 5.5),
                           (cx - 5, cy - 3)]), RUST, lit=1, dark=1, speck=("i", 0.2), anchor=c, seed=9)
    paint(img, poly(W, H, [(cx - 3.5, cy - 8.5), (cx - 0.5, cy - 9), (cx - 3, cy - 14)]), BONE, lit=1, dark=0)
    paint(img, ellipse(W, H, (cx + 3.5, cy - 9.0), 3.0, 2.0), MOSS, lit=1, dark=1)
    put(img, int(cx - 5), int(cy - 5), "h"); put(img, int(cx + 4), int(cy - 6), "h")
    # heavy brow, ember eye (no cyan light), nostril, upper tusks hanging over the gear
    for x in range(-9, -3):
        put(img, int(cx + x), int(cy - 2), "o")
    put(img, int(cx - 4), int(cy - 1), "o")
    for x, k in ((-8, "0"), (-7, "m"), (-6, "l"), (-5, "0")):
        put(img, int(cx + x), int(cy - 1), k)
    put(img, int(cx - 7), int(cy), "o"); put(img, int(cx - 6), int(cy), "o")
    put(img, int(cx - 11), int(cy + 1), "o")
    for tx_, n in ((-10, 2), (-7, 3), (-4, 2)):
        for k in range(n):
            put(img, int(cx + tx_), int(cy + 5 + k), "7" if k < n - 1 else "6")
            put(img, int(cx + tx_ + 1), int(cy + 5 + k), "3" if k < n - 1 else ".") if k < n - 1 else None
    return img


def frame(p, jaw=None):
    if jaw is not None:
        p = with_(p, jaw=jaw)
    return fill_slits(unify_outline(draw(p)))


def seq(poses, jaw0=0.0, step=1 / 3.0):
    return [frame(p, jaw0 + i * step) for i, p in enumerate(poses)]


def L(a, b, t):
    return lerp_pose(a, b, t)


def build_tags():
    S, I = STANCE, IDLE
    TG = []
    up = dict(ch=(-2.0, -19.0))
    TG.append(("idle", seq([I, I, P(I, **up), P(I, **up), P(I, **up), I]), 130))
    wk = []
    for i in range(6):
        t = i / 6.0
        sn = math.sin(2 * math.pi * t); c = math.cos(2 * math.pi * t)
        bob = 1.0 if abs(sn) > 0.8 else 0.0
        wk.append(P(I, pel=(35.0, 40.0 + bob), ff=(28.0 + 5 * sn, 60.0 - (3.0 if c > 0.3 else 0.0)),
                    fb=(41.0 - 5 * sn, 60.0 - (3.0 if c < -0.3 else 0.0)), hf=(23.0, 37.0 + bob), wa=108.0))
    TG.append(("walk_in", seq(wk), 100))
    TG.append(("ready", seq([P(I, hf=(22.0, 38.0), wa=100.0), P(L(I, S, 0.5), hf=(21.0, 35.0), wa=118.0),
                             P(S, hf=(20.0, 37.0)), S]), 90))
    TG.append(("stance", seq([S, S, P(S, ch=(-4.0, -18.0)), P(S, ch=(-4.0, -18.0))], step=0.25), 150))
    A1 = P(pel=(37.0, 42.0), ch=(-2.0, -17.0), hf=(26.0, 32.0), wa=-150.0)
    A2 = P(pel=(38.0, 41.0), ch=(1.0, -18.0), hf=(31.0, 26.0), wa=-97.0, open=2.0)
    A3 = P(pel=(38.0, 41.0), ch=(2.0, -18.0), hf=(36.0, 25.0), wa=-52.0, open=2.0)
    A4 = P(pel=(35.0, 41.0), ch=(-6.0, -16.0), hd=(-11.0, -5.0), hf=(26.0, 28.0), wa=-172.0, open=1.0)
    A5 = P(pel=(35.0, 43.0), ch=(-7.0, -14.0), hd=(-11.0, -3.0), hf=(22.0, 42.0), wa=132.0, ff=(22.0, 60.0))
    A6 = P(A5, pel=(35.0, 44.0))
    TG.append(("attack", seq([A1, A2, A3, A4, A5, A6, L(A5, S, 0.6), S]), 70))     # impact = 5th
    C = P(pel=(35.0, 42.0), ch=(-7.0, -15.0), hd=(-11.0, -5.0), hf=(24.0, 42.0), wa=-172.0, grip=3.0)
    TG.append(("clash", seq([C, P(C, ch=(-6.0, -15.0)), P(C, ch=(-6.0, -16.0), hf=(25.0, 42.0)), P(C, hf=(25.0, 41.0))],
                            step=0.25), 80))
    TG.append(("clash_push", seq([P(C, pel=(38.0, 42.0), ch=(-3.0, -17.0), hf=(28.0, 40.0), wa=-165.0),
                                  P(C, pel=(37.0, 42.0), ch=(-5.0, -16.0), hf=(26.0, 41.0)), C]), 50))
    G1 = P(pel=(39.0, 41.0), ch=(3.0, -18.0), hd=(-10.0, -6.0), hf=(35.0, 23.0), wa=-58.0, open=3.0, fb=(45.0, 60.0))
    G2 = P(pel=(38.0, 43.0), ch=(-1.0, -16.0), hf=(26.0, 36.0), wa=-178.0, open=2.0, fb=(45.0, 60.0))
    TG.append(("stagger", seq([G1, G2, L(G2, S, 0.6), S]), 80))
    H1 = P(pel=(38.0, 41.0), ch=(1.0, -18.0), hd=(-10.0, -6.0), hf=(23.0, 40.0), wa=118.0, open=2.0)
    TG.append(("hurt", seq([H1, P(H1, pel=(39.0, 41.0), ch=(2.0, -18.0)), L(H1, S, 0.6), S]), 70))
    # death: reels, the mace drops, sinks to its knees with the head bowed; the gear jaw STOPS turning
    D1 = P(G1, hf=(33.0, 26.0), wa=-70.0)
    D2 = P(pel=(38.0, 43.0), ch=(0.0, -17.0), hf=(24.0, 40.0), wa=140.0, open=3.0)
    D3 = P(pel=(37.0, 47.0), ch=(-3.0, -16.0), hd=(-11.0, -2.0), hf=(26.0, 50.0), wa=165.0, grip=-2.0, open=3.0,
           ff=(28.0, 60.0), fb=(45.0, 60.0))
    D4 = P(pel=(37.0, 51.0), ch=(-5.0, -14.0), hd=(-10.0, 1.0), hf=(28.0, 57.0), wa=178.0, grip=-2.0, open=2.0,
           ff=(31.0, 60.0), fb=(47.0, 60.0), hb=(33.0, 57.0))
    D5 = P(D4, pel=(37.0, 52.0), ch=(-6.0, -13.0), hd=(-9.0, 3.0), open=1.0)
    D6 = P(D5, ch=(-7.0, -12.0), hd=(-9.0, 4.0), open=0.0)
    d = [frame(D1, 0.0), frame(D2, 1 / 3.0), frame(D3, 2 / 3.0), frame(D4, 0.8), frame(D5, 0.9)] + [frame(D6, 0.9)] * 3
    TG.append(("death", d, 90))
    # attack_big = THE BITE (FX 1-18c "물어뜯기"): the jaw gear spins up, it rears back, lunges and snaps shut.
    back = dict(hf=(30.0, 46.0), wa=20.0)                         # the mace is dragged behind during the bite
    B1 = P(pel=(36.0, 43.0), ch=(-5.0, -15.0), open=2.0)
    B2 = P(pel=(38.0, 40.0), ch=(2.0, -18.0), hd=(-10.0, -7.0), open=3.0, hf=(26.0, 42.0), wa=95.0)
    B3 = P(pel=(38.0, 40.0), ch=(3.0, -18.0), hd=(-9.0, -8.0), open=4.0, **back)
    B4 = P(B3, open=5.0, hd=(-9.0, -9.0))
    B5 = P(pel=(36.0, 42.0), ch=(-5.0, -15.0), hd=(-12.0, -3.0), open=5.0, **back)
    B6 = P(pel=(36.0, 44.0), ch=(-9.0, -11.0), hd=(-11.0, 2.0), open=5.0, ff=(22.0, 60.0), **back)
    B7 = P(B6, hd=(-11.0, 3.0), open=0.0)                         # IMPACT: shut
    B8 = P(B7, pel=(36.0, 45.0))
    TG.append(("attack_big", seq([B1, B2, B3, B4, B5, B6, B7, B8, L(B7, S, 0.6), S], step=0.5), 70))   # impact = 7th
    # FX session's extra tags (FX_LOG 1-18c)
    Wd = P(pel=(36.0, 42.0), ch=(-5.0, -16.0), hd=(-12.0, -5.0), open=3.0)               # winding the gear: jaw open
    TG.append(("wind", seq([Wd, P(Wd, ch=(-5.0, -17.0)), Wd, P(Wd, hd=(-12.0, -4.0))], step=0.5), 90))
    Jm = P(pel=(36.0, 42.0), ch=(-3.0, -16.0), hd=(-11.0, -2.0), open=2.0, jx=2.0, hf=(22.0, 44.0), wa=110.0)   # jammed: jaw askew
    TG.append(("jammed", [frame(q, 0.3) for q in (Jm, Jm, P(Jm, ch=(-3.0, -17.0)), P(Jm, hd=(-10.0, -2.0)))], 120))
    Cl = P(pel=(37.0, 41.0), ch=(0.0, -18.0), hd=(-10.0, -8.0), open=4.0, hf=(21.0, 41.0), wa=118.0)            # the call
    TG.append(("call", [frame(q, ph) for q, ph in ((P(S, open=2.0, pel=(36.0, 42.0)), 0.0), (Cl, 0.3), (P(Cl, hd=(-10.0, -9.0)), 0.1),
                                                    (Cl, 0.4), (P(Cl, hd=(-10.0, -9.0)), 0.2), (L(Cl, S, 0.6), 0.5))], 90))
    global JAWS
    JAWS = {"attack_big hit (7th)": B7, "wind": Wd, "jammed": Jm, "call (2nd-5th)": Cl, "stance": S, "idle": I}
    return TG


def report(tags):
    x0 = y0 = 99; x1 = y1 = -1
    for n, fr, ms in tags:
        for f in fr:
            ys, xs = np.where(f >= 0)
            x0, x1, y0, y1 = min(x0, xs.min()), max(x1, xs.max()), min(y0, ys.min()), max(y1, ys.max())
            if xs.min() < 2 or xs.max() > 61:
                print("  !! outside half width 30:", n, fr.index(f) + 1, xs.min(), xs.max())
    st = tags[3][1][0]
    print(f"bbox all frames x {x0}..{x1}, y {y0}..{y1}; stance height {63 - np.where((st >= 0).any(1))[0].min() + 1}")


def main(build=True):
    tags = build_tags()
    a = Asset("Assets/Art/Enemies/rust_fang.aseprite", 64, 64, ["body"], preview_bg=BG)
    for name, frames, ms in tags:
        a.tag(name, frames, ms)
    report(tags)
    for nm, q in JAWS.items():                       # the jaw gear's centre, feet-relative (x - 32, 63 - y)
        cx = q["pel"][0] + q["ch"][0] + q["hd"][0]; cy = q["pel"][1] + q["ch"][1] + q["hd"][1]
        print(f"  jaw {nm}: ({cx - 3.5 + q['jx'] - 32:+.0f}, {63 - (cy + 8 + q['open']):+.0f})"
              + (f"  bite point ({cx - 8 - 32:+.0f}, {63 - (cy + 6):+.0f})" if "hit" in nm else ""))
    export(a, "ch2", build=build)
    print(a.name, [t[0] for t in a.tags], len(a.frames), "frames")
    return tags


if __name__ == "__main__":
    tags = main("--no-build" not in sys.argv)
    t = {n: f for n, f, ms in tags}
    rows = [("a", t["idle"][:2] + t["walk_in"][1:3] + t["ready"][1:3] + t["stance"][:1]), ("b", t["attack"][:7]),
            ("c", t["clash"][:1] + t["clash_push"][:1] + t["stagger"][:2] + t["hurt"][:1] + t["death"][2:3] + t["death"][-1:]),
            ("d", t["attack_big"][:8]), ("e", t["wind"][:2] + t["jammed"][:1] + t["call"][:4])]
    print(crop_sheet(rows, os.path.join(PREV, "_dbg_boss.png"), (0, 0, 64, 64), s=4, cols=8))
