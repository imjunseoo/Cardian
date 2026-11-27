"""deflect_flow.py - preview of FX_LOG 1-18b (stone deflect: WASD clash + slow motion, 1 or 2 stones).

Real sprites: vine_slinger attack, heroine deflect / deflect_2 (from ArtSource/incoming/heroine/ until the dot session
merges them), fx_sling_stone fly/return/hit, fx_deflect, fx_clash_spark. 20 ms real-time steps, world x3.
The clash itself is shortened to CLASH ms (keys at even steps) - only the in/out ramps matter here.
Out: previews/deflect_flow_1.gif, deflect_flow_2.gif
"""
import math
import os
import random

from PIL import Image, ImageDraw

import scene_fx as S

G = S.GROUND
HX = 72
INC = os.path.join(S.ROOT, "ArtSource", "incoming", "heroine")
C1, C2 = (16, 15), (17, 9)          # H-relative contact points (deflect f3 tip / deflect_2 f5 tip)
SPAWN = (-25, 13)                    # vine_slinger attack f5, sling end
HIT_E = (-4, 12)
SLOW, IN_MS, OUT_MS = 0.05, 150, 80
CLASH = 1290                         # shortened clash for the preview (real ms, from the end of slow-in)


def hero_tag(tag):
    if tag in S.load("Characters/heroine"):
        return [im for im, _ in S.load("Characters/heroine")[tag]]
    d = os.path.join(INC, tag)
    n = len([f for f in os.listdir(d) if f.startswith("f") and f.endswith(".png")])
    return [Image.open(os.path.join(d, f"f{i}.png")).convert("RGBA") for i in range(1, n + 1)]


def arc(p0, p1, u):
    x = p0[0] + (p1[0] - p0[0]) * u
    peak = max(p0[1], p1[1]) + 16
    # parabola through p0, p1 with the vertex height `peak`
    y = (1 - u) * p0[1] + u * p1[1] + 4 * (peak - (p0[1] + p1[1]) / 2) * u * (1 - u)
    return x, y


def build(two):
    slingers = [142, 202] if two else [142]
    others = [("rust_fang", 172)] if two else []
    contacts = [C1, C2] if two else [C1]
    flights = [300, 420] if two else [300]
    deflect = hero_tag("deflect_2" if two else "deflect")
    # real-time milestones
    t_in = 180                         # A at u = 0.6
    t_hold = t_in + IN_MS
    R = t_hold + CLASH
    keys = [t_hold + 130 + i * (CLASH - 130) // (4 if two else 3) for i in range(1, (4 if two else 3) + 1)]
    contact_t = [R + 80, R + 260] if two else [R + 80]
    ret_t = [c + 60 for c in contact_t]
    hit_t = [r + 160 for r in ret_t]
    stops = [(c, 60) for c in contact_t] + [(h, 70) for h in hit_t]
    shakes = [(c, 2, 100) for c in contact_t] + [(h, 2 if i == 0 else 3, 120 if i == 0 else 140) for i, h in enumerate(hit_t)]
    end = hit_t[-1] + 700

    def scale(t):
        if t < t_in:
            return 1.0
        if t < t_hold:
            p = (t - t_in) / IN_MS
            return SLOW + (1 - SLOW) * (1 - p) ** 2
        if t < R:
            return SLOW
        if t < R + OUT_MS:
            p = (t - R) / OUT_MS
            return SLOW + (1 - SLOW) * p * p
        return 1.0

    # world clock (integrated), and stone progress u_i(t) with the clamps / forced approach after R
    wt, us, last = {}, {}, 0.0
    u_at_R = None
    for t in range(0, end + 20, 20):
        wt[t] = last
        last += 20 * scale(t)
    for t in range(0, end + 20, 20):
        row = []
        for i, fl in enumerate(flights):
            if t < R:
                u = min(wt[t] / fl, 0.95 if i == 0 else 0.55)
            else:
                if u_at_R is None:
                    u_at_R = [min(wt[R] / f, 0.95 if j == 0 else 0.55) for j, f in enumerate(flights)]
                span = contact_t[i] - R
                u = u_at_R[i] + (1 - u_at_R[i]) * min(1.0, (t - R) / span)
            row.append(u)
        us[t] = row

    def frozen(t):
        return any(t0 <= t < t0 + ms for t0, ms in stops)

    rng = random.Random(2)
    last_dx = 1
    frames = []
    hero_clock = 0.0       # world time for the heroine's deflect after R (frozen during stops)
    for t in range(0, end, 20):
        w = S.background()
        d = 0.3 if t_in <= t < R else (0.3 * max(0.0, 1 - (t - R) / 150) if t >= R else 0)
        if t_in <= t < t_hold:
            d = 0.3 * (t - t_in) / IN_MS
        if d:
            w = Image.blend(w, Image.new("RGBA", w.size, (14, 12, 22, 255)), d)
        # enemies
        for name, x in others:
            S.place_char(w, S.load("Enemies/" + name)["stance"][0][0], x)
        sl = S.load("Enemies/vine_slinger")
        for i, x in enumerate(slingers):
            if t >= (hit_t[i] if i < len(hit_t) else 1e9) and t < hit_t[i] + 280:
                fr = sl["hurt"][min(3, int((t - hit_t[i]) // 70))][0]
            else:
                k = 4 + int(wt[t] // 70)
                fr = sl["attack"][k][0] if k < 8 else sl["stance"][0][0]
            S.place_char(w, fr, x)
        # heroine
        if t < t_in:
            hf = S.hf("stance", 0)
        elif t < t_hold:
            hf = deflect[0]
        elif t < contact_t[0]:
            hf = deflect[1]
        else:
            if not frozen(t):
                hero_clock += 20
            hf = deflect[min(len(deflect) - 1, 2 + int(hero_clock // 60))]
            if hero_clock > 60 * (len(deflect) - 2) + 120:
                hf = S.hf("stance", 0)
        S.place_char(w, hf, HX)
        # stones
        for i, x in enumerate(slingers):
            p0 = (x + SPAWN[0], G + SPAWN[1])
            p1 = (HX + contacts[i][0], G + contacts[i][1])
            if t < contact_t[i]:
                u = us[t][i]
                sx, sy = arc(p0, p1, u)
                img = S.fxf("fx_sling_stone", "fly", int(wt[t] // 50) % 4)
                S.place_fx(w, img, round(sx), round(sy))
            elif t < ret_t[i]:
                S.place_fx(w, S.fxf("fx_sling_stone", "fly", 0), p1[0], p1[1])
            elif t < hit_t[i]:
                q = (t - ret_t[i]) / 160
                ex, ey = x + HIT_E[0], G + HIT_E[1]
                S.place_fx(w, S.fxf("fx_sling_stone", "return", int((t - ret_t[i]) // 40) % 4),
                           round(p1[0] + (ex - p1[0]) * q), round(p1[1] + (ey - p1[1]) * q))
            elif t < hit_t[i] + 200:
                img = S.fxf("fx_sling_stone", "hit", int((t - hit_t[i]) // 40))
                S.place_fx(w, S.flipx(img), x + HIT_E[0], G + HIT_E[1])
            if contact_t[i] <= t < contact_t[i] + 200:
                S.place_fx(w, S.fxf("fx_deflect", "play", int((t - contact_t[i]) // 40)), p1[0], p1[1])
        # per-key blade glint (real time)
        for k, tk in enumerate(keys[:-1]):
            if tk <= t < tk + 160:
                S.place_fx(w, S.fxf("fx_clash_spark", "play" if k < 2 else "play_2", int((t - tk) // 40)), HX + 14, G + 16)
        # shake
        ox = oy = 0
        for t0, A, T in shakes:
            el = t - t0
            if 0 <= el < T:
                a = round(A * (1 - el / T))
                if a:
                    sgn = 1 if el < 20 else -last_dx
                    ox = sgn * rng.randint(max(1, a // 2), a)
                    oy = rng.randint(-math.ceil(a / 2), math.ceil(a / 2))
                    last_dx = 1 if ox > 0 else -1
        im = S.up(w, 3)
        out = Image.new("RGBA", im.size, (14, 12, 22, 255))
        out.alpha_composite(im, (ox, oy))
        # tiny clash panel stand-in (UI, real time)
        if t_hold <= t < R + 160:
            dr = ImageDraw.Draw(out)
            n = 4 if two else 3
            done = sum(1 for tk in keys if tk <= t)
            x0 = 360 - (44 * n - 4) // 2
            dr.rectangle([x0 - 12, 96, x0 + 44 * n + 8, 160], fill=(28, 26, 46), outline=(74, 58, 94))
            for j in range(n):
                c = (60, 224, 240) if j < done else (185, 200, 226)
                dr.rectangle([x0 + 44 * j, 112, x0 + 44 * j + 36, 148], outline=c, width=2)
        ph = ("throw" if t < t_in else "slow-in" if t < t_hold else "clash x0.05" if t < R else
              "slow-out" if t < R + OUT_MS else "deflect / return")
        S.label(out, f"{t:5d}ms  {ph}  world x{scale(t):.2f}" + ("  [hitstop]" if frozen(t) else ""))
        frames.append(out.convert("RGB"))
    durs = [20] * len(frames)
    durs[-1] = 900
    name = "deflect_flow_2" if two else "deflect_flow_1"
    pf = [f.quantize(colors=128, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for f in frames]
    pf[0].save(os.path.join(S.OUT, name + ".gif"), save_all=True, append_images=pf[1:], duration=durs, loop=0,
               disposal=1, optimize=False)
    picks = [100, t_in + 60, t_hold + 200, contact_t[0], contact_t[0] + 100] + \
        ([contact_t[1]] if two else []) + [hit_t[0]] + ([hit_t[1]] if two else [])
    sheet = Image.new("RGB", (720 * 2, 420 * math.ceil(len(picks) / 2)), (14, 12, 22))
    for i, tp in enumerate(picks):
        sheet.paste(frames[min(len(frames) - 1, tp // 20)], ((i % 2) * 720, (i // 2) * 420))
    sheet.save(os.path.join(S.OUT, name + "_moments.png"))
    return len(frames), dict(R=R, contacts=contact_t, hits=hit_t)


if __name__ == "__main__":
    for two in (False, True):
        print(build(two))
