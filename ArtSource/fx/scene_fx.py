"""Previews built from the real .aseprite files (read back through the Aseprite CLI):
  previews/fx_contact_sheet.png   every FX, every tag, every frame (x4)
  previews/scene_moments.png      8 key moments on the game screen (world x3 + UI x1 = real UI size)
  previews/scene_mockup.png       the clash moment at real screen scale (world x6, UI x2)
  previews/scene_sequence.gif     parry -> 5-key clash -> success -> counter, timed by Docs/FX_LOG.md (x3)
Background and characters are placeholders until the dot session's art exists (then they are used).
Run: python ArtSource/fx/scene_fx.py"""
import json
import math
import os
import random
import subprocess

from PIL import Image, ImageDraw

import fxkit as fx
from fxkit import blank, P, disc

ROOT = fx.px.ROOT
ASE = fx.px.ASEPRITE
ART = os.path.join(ROOT, "Assets", "Art")
OUT = fx.PREVIEWS
TMPD = os.path.join(fx.px.TMP, "_scene")
PAL = dict(zip(fx.KEYS, fx.RGB))
_cache = {}


def load(rel):
    """Assets/Art/<rel>.aseprite -> {tag: [(RGBA image, ms), ...]}"""
    if rel in _cache:
        return _cache[rel]
    os.makedirs(TMPD, exist_ok=True)
    key = rel.replace("/", "_")
    js, png = os.path.join(TMPD, key + ".json"), os.path.join(TMPD, key + ".png")
    subprocess.run([ASE, "-b", "--list-tags", os.path.join(ART, rel + ".aseprite"), "--data", js,
                    "--format", "json-array", "--sheet", png, "--sheet-type", "horizontal"],
                   check=True, capture_output=True)
    d = json.load(open(js, encoding="utf-8"))
    sheet = Image.open(png).convert("RGBA")
    frames = []
    for f in d["frames"]:
        r = f["frame"]
        frames.append((sheet.crop((r["x"], r["y"], r["x"] + r["w"], r["y"] + r["h"])), f["duration"]))
    tags = {t["name"]: frames[t["from"]:t["to"] + 1] for t in d["meta"]["frameTags"]} or {"": frames}
    _cache[rel] = tags
    return tags


def exists(rel):
    return os.path.exists(os.path.join(ART, rel + ".aseprite"))


def up(im, s):
    return im.resize((im.width * s, im.height * s), Image.NEAREST)


# ---------------------------------------------------------------- placeholder world
GROUND = 24


def background():
    if exists("Environment/forest_bg"):
        return load("Environment/forest_bg")[next(iter(load("Environment/forest_bg")))][0][0].copy()
    img = blank(240, 140)
    img[:, :] = fx.K["6"]
    img[0:22, :] = fx.K["5"]
    img[22:40, :] = fx.K["6"]
    img[40:70, :] = fx.K["7"]
    for x in range(240):  # far misty trees
        h = 58 + 8 * math.sin(x * 0.07) + 5 * math.sin(x * 0.19 + 1.3) + 3 * math.sin(x * 0.53)
        img[int(h):116, x] = fx.K["5"]
    for x in range(240):  # mid teal trees
        h = 82 + 7 * math.sin(x * 0.05 + 2) + 4 * math.sin(x * 0.23) + 2 * math.sin(x * 0.71)
        img[int(h):116, x] = fx.K["q"]
        if int(h) + 1 < 116:
            img[int(h), x] = fx.K["r"]
    for tx in (18, 55, 205, 226):  # trunks
        img[70:116, tx:tx + 4] = fx.K["p"]
    y0 = 140 - GROUND  # ground surface row
    img[y0:, :] = fx.K["3"]
    img[y0, :] = fx.K["z"]
    img[y0 + 1, :] = fx.K["y"]
    img[y0 + 2:y0 + 4, :] = fx.K["4"]
    for y in range(y0 + 6, 140, 6):
        img[y, :] = fx.K["2"]
        for x in range((y // 6 % 2) * 8, 240, 16):
            img[y:y + 6, x] = fx.K["2"]
    return fx.px.to_rgba(img)


def hero_sprite():
    if exists("Characters/heroine"):
        t = load("Characters/heroine")
        return (t.get("clash") or t.get("idle") or next(iter(t.values())))[0][0], "file"
    s = blank(32, 32)
    fx.px.rect(s, 11, 13, 9, 11, "b")             # coat
    fx.px.rect(s, 12, 14, 3, 9, "c")
    fx.px.rect(s, 12, 24, 3, 8, "a")               # legs
    fx.px.rect(s, 16, 24, 3, 8, "a")
    disc(s, 15, 8, 4.6, "e")                    # silver bob
    fx.px.rect(s, 15, 6, 4, 4, "s")                # face
    P(s, 17, 7, "1")
    fx.line(s, 19, 17, 30, 13, "f")             # sword forward
    P(s, 19, 17, "h")
    s = fx.px.outline(s, "1")
    return fx.px.to_rgba(s), "placeholder"


def goblin_sprite():
    if exists("Enemies/moss_goblin"):
        t = load("Enemies/moss_goblin")
        return (t.get("clash") or t.get("idle") or next(iter(t.values())))[0][0], "file"
    s = blank(32, 32)
    disc(s, 17, 20, 6.5, "y")                   # body
    disc(s, 16, 19, 4.5, "z")
    disc(s, 16, 12, 4.5, "y")                   # head
    fx.px.rect(s, 12, 11, 6, 2, "h")               # goggles
    P(s, 13, 11, "C")
    fx.px.rect(s, 14, 26, 2, 6, "i")               # legs
    fx.px.rect(s, 19, 26, 2, 6, "i")
    fx.line(s, 11, 20, 2, 16, "j")              # rusty blade forward (left)
    s = fx.px.outline(s, "0")
    return fx.px.to_rgba(s), "placeholder"


def place_char(canvas, spr, feet_x):
    # pivot = bottom centre of the sprite canvas
    canvas.alpha_composite(spr, (int(feet_x - spr.width // 2), 140 - GROUND - spr.height))


def place_fx(canvas, img, ax, ay):
    """FX canvas centre at world (ax, ay)."""
    canvas.alpha_composite(img, (int(round(ax - img.width / 2)), int(round(140 - ay - img.height / 2))))


def fxf(name, tag="play", i=0):
    fr = load("FX/" + name)[tag]
    return fr[min(i, len(fr) - 1)][0]


def flipx(im):
    return im.transpose(Image.FLIP_LEFT_RIGHT)


# ---------------------------------------------------------------- UI overlay (game-screen local UI px)
def clash_panel(ui, n, done, focus=None, fx_hit=None, fx_frame=0, miss=None):
    """keys per UI_SPEC 4-5 (absolute UI x - 240)."""
    KW = 44 * n - 4
    PW = KW + 24
    px_, kx = 600 - PW // 2 - 240, 600 - KW // 2 - 240
    d = ImageDraw.Draw(ui)
    d.rounded_rectangle([px_, 96, px_ + PW - 1, 96 + 88 - 1], radius=4, fill=PAL["1"] + (255,), outline=PAL["3"] + (255,))
    letters = "wasdwd"[:n]
    keys = load("UI/ui_key") if exists("UI/ui_key") else None
    for j in range(n):
        x, y = kx + 44 * j, 122
        tag = letters[j] + ("_done" if j < done else "") + ("_fail" if miss is not None and j >= miss else "")
        if keys and tag in keys:
            if focus == j:
                y -= 2
            ui.alpha_composite(keys[tag][0][0], (x, y))
            if focus == j:
                ui.alpha_composite(keys["focus"][0][0], (x, y))
        else:
            d.rounded_rectangle([x + 2, y + 2, x + 37, y + 37], radius=4, fill=PAL["e"] + (255,))
    # timer bar placeholder
    d.rectangle([kx, 168, kx + KW - 1, 177], fill=PAL["0"] + (255,))
    d.rectangle([kx + 1, 169, kx + int((KW - 2) * 0.55), 176], fill=PAL["B"] + (255,))
    if fx_hit is not None:
        name, j = fx_hit
        ui.alpha_composite(fxf(name, "play", fx_frame), (kx + 44 * j, 122))
    return ui


def compose(world, ui, s_world, s_ui):
    im = up(world, s_world)
    im.alpha_composite(up(ui, s_ui), (0, 0))
    return im


def label(im, text, s=1):
    d = ImageDraw.Draw(im)
    f = fx.px.font(12 * s)
    d.rectangle([0, 0, len(text) * 7 * s + 8, 16 * s], fill=(14, 12, 22, 255))
    d.text((4, 1), text, fill=(240, 226, 238), font=f)
    return im


# ---------------------------------------------------------------- moments
HERO, GOB = None, None


def hf(tag, i):
    """heroine animation frame (falls back to the static stand-in)."""
    if exists("Characters/heroine"):
        t = load("Characters/heroine")
        if tag in t:
            return t[tag][min(i, len(t[tag]) - 1)][0]
    return HERO


def gf(tag, i):
    if exists("Enemies/moss_goblin"):
        t = load("Enemies/moss_goblin")
        if tag in t:
            return t[tag][min(i, len(t[tag]) - 1)][0]
    return GOB


def moment(kind):
    """Offsets = Docs/FX_LOG.md section 1 (after the 2026-11-24 sword-tip measurements)."""
    world = background()
    ui = Image.new("RGBA", (720, 420), (0, 0, 0, 0))
    hx, ex = 72, 168
    G = GROUND
    if kind == "slash":
        hx = ex - 24
        place_char(world, hf("slash", 3), hx); place_char(world, gf("stance", 0), ex)
        place_fx(world, fxf("fx_slash"), hx + 12, G + 15)
        place_fx(world, fxf("fx_hit_spark"), ex - 5, G + 10)
        name = "slash 4f @E-24: fx_slash H(+12,+15) + hit_spark E(-5,+10)"
    elif kind == "chain":
        place_char(world, hf("chain_thrust", 2), hx); place_char(world, gf("stance", 0), ex)
        link, tip = fxf("fx_chain", "link"), fxf("fx_chain", "tip")
        x0, x1 = hx + 11, ex - 6
        x = x1 - 16
        while x > x0:
            place_fx(world, link, x, G + 17)
            x -= 16
        place_fx(world, tip, x1, G + 17)
        name = "chain_thrust 3f: hand H(+11,+17) -> tip E(-6,+17)"
    elif kind == "chain_hit":
        hx = ex - 24
        place_char(world, hf("chain_thrust", 4), hx); place_char(world, gf("stance", 0), ex)
        place_fx(world, fxf("fx_chain", "tip"), hx + 26, G + 13)
        place_fx(world, fxf("fx_hit_spark"), ex - 3, G + 13)
        name = "chain_thrust 5f: hit_spark E(-3,+13)"
    elif kind == "arcane":
        hx = ex - 24
        place_char(world, hf("arcane_slash", 5), hx); place_char(world, gf("stance", 0), ex)
        place_fx(world, fxf("fx_slash"), hx + 12, G + 15)
        place_fx(world, fxf("fx_arcane", "play", 1), ex - 4, G + 9)
        name = "arcane 6f: fx_slash H(+12,+15) + fx_arcane E(-4,+9)"
    elif kind == "parry_hit":
        ex = hx + 28
        place_char(world, hf("parry", 1), hx); place_char(world, gf("attack", 4), ex)
        place_fx(world, fxf("fx_clash_spark", "play_3", 0), hx + 12, G + 12)
        name = "Parry: g.attack 5f vs parry 2f, play_3 H(+12,+12)"
    elif kind == "hurt":
        ex = hx + 28
        place_char(world, hf("hurt", 0), hx); place_char(world, gf("attack", 4), ex)
        place_fx(world, fxf("fx_enemy_hit"), hx + 3, G + 10)
        name = "Hurt: g.attack 5f, fx_enemy_hit H(+3,+10)"
    elif kind == "clash":
        hx, ex = 112, 136
        place_char(world, hf("clash_push", 0), hx); place_char(world, gf("clash_push", 0), ex)
        place_fx(world, fxf("fx_clash_spark", "play_3", 0), (hx + ex) / 2, G + 17)
        clash_panel(ui, 6, 5, focus=5, fx_hit=("fx_key_hit", 4), fx_frame=1)
        name = "clash key 5/6: play_3 M(0,+17) + fx_key_hit"
    elif kind == "parry":
        hx, ex = 113, 137
        place_char(world, hf("clash", 0), hx); place_char(world, gf("clash", 0), ex)
        place_fx(world, fxf("fx_clash_spark", "play_3", 1), (hx + ex) / 2, G + 17)
        place_fx(world, fxf("fx_parry_flash", "play", 0), (hx + ex) / 2, G + 17)
        clash_panel(ui, 6, 6, fx_hit=("fx_key_hit", 5), fx_frame=0)
        name = "clash success: fx_parry_flash M(0,+17)"
    elif kind == "counter":
        ex = 147
        hx = ex - 22
        place_char(world, hf("counter", 3), hx); place_char(world, gf("stagger", 1), ex)
        place_fx(world, fxf("fx_counter"), hx + 14, G + 15)
        place_fx(world, fxf("fx_hit_spark", "play", 1), ex - 4, G + 18)
        name = "counter 4f @E-22: fx_counter H(+14,+15) + spark E(-4,+18)"
    elif kind == "buff":
        place_char(world, hf("buff", 3), hx); place_char(world, gf("stance", 0), ex)
        place_fx(world, fxf("fx_buff", "play", 3), hx + 7, G + 16)
        name = "buff 4f: fx_buff 4f H(+7,+16)"
    elif kind == "guard":
        place_char(world, hf("guard", 3), hx); place_char(world, gf("death", 7), ex)
        place_fx(world, fxf("fx_guard", "play", 2), hx + 14, G + 16)
        place_fx(world, fxf("fx_death", "play", 2), ex, G + 12)
        name = "guard 4f: fx_guard H(+14,+16) / fx_death E(0,+12)"
    elif kind == "heal":
        place_char(world, hf("potion", 3), hx); place_char(world, gf("stance", 0), ex)
        place_fx(world, fxf("fx_heal", "play", 3), hx, G + 14)
        name = "potion 4f: fx_heal H(0,+14)"
    return world, ui, name


KINDS = ["slash", "chain", "chain_hit", "arcane", "parry_hit", "hurt", "clash", "parry", "counter", "buff", "guard", "heal"]


def scene_moments():
    panels = []
    for k in KINDS:
        w, u, name = moment(k)
        panels.append(label(compose(w, u, 3, 1), name))
    W, H = 720, 420
    rows = (len(panels) + 1) // 2
    out = Image.new("RGBA", (W * 2 + 8, H * rows + 8 * (rows - 1)), (14, 12, 22, 255))
    for i, p in enumerate(panels):
        out.alpha_composite(p, ((i % 2) * (W + 8), (i // 2) * (H + 8)))
    out.save(os.path.join(OUT, "scene_moments.png"))
    w, u, name = moment("clash")
    big = label(compose(w, u, 6, 2), name + "  (world x6 / UI x2 = 1440x840 real screen px)", 2)
    big.save(os.path.join(OUT, "scene_mockup.png"))


# ---------------------------------------------------------------- sequence gif (FX_LOG timing)
def lerp(a, b, t):
    return a + (b - a) * max(0.0, min(1.0, t))


def scene_sequence(step=40):
    ev = []          # (t, fx name, tag, anchor fn(t)->(x,y) | 'ui', flip, ui key index)
    shakes = []      # (t, A, T, dir)
    stops = []       # (t, ms)
    marks = []       # (t, text)
    hero_keys = [(0, 72)]
    gob_keys = [(0, 168)]

    def at(t, name, tag, anchor, flip=False, key=None):
        ev.append((t, name, tag, anchor, flip, key))

    # EnemyAttack: dash 150ms then attack 8x70, hit frame 5 = +280
    marks.append((0, "EnemyAttack"))
    gob_keys += [(0, 168), (150, 100)]
    at(0, "fx_dust", "play", lambda: (168 + 6, GROUND + 4), True)
    t_hit = 150 + 280
    # Parry
    marks.append((t_hit, "Parry"))
    M = lambda: ((hero_x() + gob_x()) / 2, GROUND + 17)  # noqa: E731
    at(t_hit, "fx_clash_spark", "play_3", lambda: (hero_x() + 12, GROUND + 12))
    stops.append((t_hit, 120)); shakes.append((t_hit, 2, 120, 0))
    t = t_hit + 120
    hero_keys += [(t, 72), (t + 150, 108)]
    gob_keys += [(t, 100), (t + 150, 132)]
    at(t, "fx_dust", "play", lambda: (72 - 6, GROUND + 4))
    at(t, "fx_dust", "play", lambda: (100 + 6, GROUND + 4), True)
    t_keys = t + 150 + 100 + 30 * 5
    marks.append((t + 150, "ParryClash"))
    presses = [t_keys + 200 + i * 230 for i in range(5)]
    n = 5
    for k, tp in enumerate(presses, 1):
        last = k == n
        lv = 3 if last else min(3, 1 + (k - 1) // 2)
        tag = {1: "play", 2: "play_2", 3: "play_3"}[lv]
        jit = [(-1, 1), (1, 0), (0, -1), (-1, 0), (1, 1)][k - 1]
        at(tp, "fx_key_hit", "play", "ui", key=k - 1)
        at(tp, "fx_clash_spark", tag, lambda j=jit: (M()[0] + j[0], M()[1] + j[1]))
        if last:
            at(tp, "fx_parry_flash", "play", M)
            stops.append((tp, 160)); shakes.append((tp, 4, 200, 0))
            marks.append((tp, "clash success"))
        else:
            stops.append((tp, 25 + 10 * (k - 1))); shakes.append((tp, lv, 60 + 10 * k, 0))
            hero_keys.append((tp, 108 + k - 1)); hero_keys.append((tp + 1, 108 + k))
            gob_keys.append((tp, 132 + k - 1)); gob_keys.append((tp + 1, 132 + k))
    t_succ = presses[-1]
    # stagger: enemy pushed +10 over 160ms after the 160ms stop
    gob_keys += [(t_succ + 160, 132 + n - 1), (t_succ + 320, 132 + n - 1 + 10)]
    at(t_succ + 160, "fx_dust", "play", lambda: (gob_x() + 6, GROUND + 4), True)
    # Counter at +400: dust at 2f(+50), hit at 4f(+150)
    t_c = t_succ + 400
    marks.append((t_c, "Counter"))
    at(t_c + 50, "fx_dust", "play", lambda: (hero_x() - 6, GROUND + 4))
    hero_keys += [(t_c, 108 + n - 1), (t_c + 150, 132 + n - 1 + 10 - 22)]
    at(t_c + 150, "fx_counter", "play", lambda: (hero_x() + 14, GROUND + 15))
    at(t_c + 150, "fx_hit_spark", "play", lambda: (gob_x() - 4, GROUND + 18))
    stops.append((t_c + 150, 140)); shakes.append((t_c + 150, 5, 240, 1))
    end = t_c + 150 + 700

    # character animation tracks (real time, tag, loop); hit-stops freeze them (FX keep playing)
    hero_anim = [(0, "stance", True), (t_hit - 70, "parry", False), (t_hit + 320, "clash", True)]
    gob_anim = [(0, "stance", True), (150, "attack", False), (t_hit + 120, "clash", True)]
    for k, tp in enumerate(presses, 1):
        if k < n:
            hold = 25 + 10 * (k - 1)
            hero_anim += [(tp, "clash_push", False), (tp + 150 + hold, "clash", True)]
            gob_anim += [(tp, "clash_push", False), (tp + 150 + hold, "clash", True)]
    gob_anim += [(t_succ + 160, "stagger", False), (t_c + 150, "hurt", False), (t_c + 150 + 140 + 280, "stance", True)]
    hero_anim += [(t_c, "counter", False), (t_c + 400 + 140, "stance", True)]

    def clock(t):
        return t - sum(max(0, min(t, t0 + ms) - t0) for t0, ms in stops)

    def anim_frame(track, who, t):
        cur = [e for e in track if e[0] <= t][-1]
        frs = load(who)[cur[1]]
        el = clock(t) - clock(cur[0])
        total = sum(ms for _, ms in frs)
        if cur[2]:
            el %= total
        acc = 0
        for im, ms in frs:
            if el < acc + ms:
                return im
            acc += ms
        return frs[-1][0]

    real = exists("Characters/heroine") and exists("Enemies/moss_goblin")
    state = {"t": 0}

    def track(keys):
        t = state["t"]
        ks = sorted(keys)
        v = ks[0][1]
        for (t0, v0), (t1, v1) in zip(ks, ks[1:]):
            if t >= t1:
                v = v1
            elif t >= t0:
                v = lerp(v0, v1, (t - t0) / max(1, t1 - t0))
                break
        return v

    hero_x = lambda: track(hero_keys)  # noqa: E731
    gob_x = lambda: track(gob_keys)  # noqa: E731

    rng = random.Random(3)
    frames, durs = [], []
    last_dx = 1
    for t in range(0, end, step):
        state["t"] = t
        world = background()
        ui = Image.new("RGBA", (720, 420), (0, 0, 0, 0))
        place_char(world, anim_frame(hero_anim, "Characters/heroine", t) if real else HERO, round(hero_x()))
        place_char(world, anim_frame(gob_anim, "Enemies/moss_goblin", t) if real else GOB, round(gob_x()))
        # clash panel
        t_panel = t_hit + 120 + 150
        if t_panel <= t < t_succ + 160:
            done = sum(1 for tp in presses if tp <= t)
            hit = [(i, t - tp) for i, tp in enumerate(presses) if 0 <= t - tp < 200]
            clash_panel(ui, n, done, focus=done if done < n else None,
                        fx_hit=("fx_key_hit", hit[-1][0]) if hit else None,
                        fx_frame=(hit[-1][1] // 40) if hit else 0)
        for (t0, name, tag, anchor, flip, key) in ev:
            if anchor == "ui":
                continue
            el = t - t0
            if el < 0:
                continue
            fr = load("FX/" + name)[tag]
            acc, img = 0, None
            for im, ms in fr:
                if el < acc + ms:
                    img = im
                    break
                acc += ms
            if img is None:
                continue
            x, y = anchor()
            place_fx(world, flipx(img) if flip else img, x, y)
        # shake (UI px == image px at x3 world / x1 UI), rule from FX_LOG 0
        ox = oy = 0
        for (t0, A, T, dr) in shakes:
            el = t - t0
            if 0 <= el < T:
                a = round(A * (1 - el / T))
                if a:
                    sgn = -last_dx if not (dr and el == 0) else dr
                    ox = sgn * rng.randint(max(1, a // 2), a)
                    oy = rng.randint(-math.ceil(a / 2), math.ceil(a / 2))
                    last_dx = 1 if ox > 0 else -1
        im = up(world, 3)
        shaken = Image.new("RGBA", im.size, (14, 12, 22, 255))
        shaken.alpha_composite(im, (ox, oy))
        shaken.alpha_composite(up(ui, 1), (0, 0))
        stop = any(0 <= t - t0 < ms for t0, ms in stops)
        txt = [m for tm, m in marks if tm <= t][-1] if any(tm <= t for tm, _ in marks) else ""
        label(shaken, f"{t:5d}ms  {txt}" + ("  [hitstop]" if stop else ""))
        frames.append(shaken.convert("RGB"))
        durs.append(step)
    durs[-1] = 800
    pal_frames = [f.quantize(colors=96, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for f in frames]
    pal_frames[0].save(os.path.join(OUT, "scene_sequence.gif"), save_all=True, append_images=pal_frames[1:],
                       duration=durs, loop=0, disposal=1, optimize=False)
    return len(frames), end


# ---------------------------------------------------------------- contact sheet
ORDER = ["fx_slash", "fx_hit_spark", "fx_clash_spark", "fx_parry_flash", "fx_counter", "fx_enemy_hit",
         "fx_chain", "fx_arcane", "fx_arcane_charge", "fx_arcane_wave", "fx_arcane_big", "fx_rune", "fx_buff", "fx_guard", "fx_heal", "fx_dust", "fx_death", "fx_death_quick", "fx_target", "fx_sling_stone", "fx_deflect", "fx_boss_bite", "fx_boss_wind", "fx_boss_chomp", "fx_boss_jam", "fx_field_dust",
         "fx_key_hit", "fx_key_miss", "fx_card_place", "fx_slot_fire", "fx_card_get"]
UI_FX = {"fx_key_hit", "fx_key_miss", "fx_card_place", "fx_slot_fire", "fx_card_get"}


def contact_sheet(s=4):
    rows = []
    f12 = fx.px.font(12)
    for name in ORDER:
        tags = load("FX/" + name)
        bg = fx.BG_UI if name in UI_FX else fx.BG_WORLD
        for tag, frs in tags.items():
            w, h = frs[0][0].size
            sc = 2 if name in ("fx_card_place", "fx_slot_fire") else s
            cell_w, cell_h = w * sc + 8, h * sc + 8
            row = Image.new("RGBA", (220 + len(frs) * cell_w, cell_h + 18), (40, 36, 52, 255))
            d = ImageDraw.Draw(row)
            ms = "/".join(sorted({str(m) for _, m in frs}))
            d.text((6, 4), f"{name}", fill=(240, 226, 238), font=f12)
            d.text((6, 20), f"{tag}  {len(frs)}f x {ms}ms", fill=(168, 248, 255), font=f12)
            d.text((6, 36), f"{w}x{h} {'UI' if name in UI_FX else 'world'} x{sc}", fill=(156, 140, 190), font=f12)
            for i, (im, _) in enumerate(frs):
                x = 220 + i * cell_w
                cell = Image.new("RGBA", (cell_w - 4, cell_h - 4), bg + (255,))
                cell.alpha_composite(up(im, sc), (2, 2))
                row.alpha_composite(cell, (x, 16))
                d.text((x + 2, 2), str(i + 1), fill=(200, 188, 224), font=f12)
            rows.append(row)
    W = max(r.width for r in rows)
    out = Image.new("RGBA", (W, sum(r.height for r in rows) + 40), (40, 36, 52, 255))
    ImageDraw.Draw(out).text((8, 10), "Cardian FX contact sheet (read back from Assets/Art/FX/*.aseprite)",
                             fill=(240, 226, 238), font=fx.px.font(16))
    y = 40
    for r in rows:
        out.alpha_composite(r, (0, y))
        y += r.height
    out.save(os.path.join(OUT, "fx_contact_sheet.png"))
    return out.size


if __name__ == "__main__":
    HERO, hs = hero_sprite()
    GOB, gs = goblin_sprite()
    print("characters:", hs, gs, "| bg:", "file" if exists("Environment/forest_bg") else "placeholder")
    print("contact sheet", contact_sheet())
    scene_moments()
    print("moments + mockup ok")
    print("sequence frames/ms", scene_sequence())
