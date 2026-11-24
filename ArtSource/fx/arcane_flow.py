"""arcane_flow.py - preview of the dedicated arcane_slash staging (Docs/FX_LOG.md 1-4b), real sprites + FX.

Uses the dot session's `arcane_charge` (4x90 loop) and `arcane_slash` (9x60, release = frame 4, tip H(+25,+12)).
Positions/times come from the CONFIG below = FX_LOG 1-4b.
Out: previews/arcane_flow.gif (x3 world = 720x420, 20 ms steps), previews/arcane_flow_moments.png
Run: python ArtSource/fx/arcane_flow.py [--bonus]
"""
import math
import os
import random
import sys

from PIL import Image

import scene_fx as S

G = S.GROUND
HX, EX = 72, 168
CHARGE_AT = (-8, 12)      # H: blade centre of arcane_charge (dot session, ART_LOG)
TIP = (25, 12)            # H: release tip (dot session: frames 4-5)
REL_FRAME = 4             # arcane_slash frame that releases (dot session)
WAVE_END = (-10, 12)      # E: wave centre when it lands (leading edge = centre +10 = E(0,..))
FLY = 120
DIM = 0.45


def build(bonus):
    t_slash = 360
    t_rel = t_slash + (REL_FRAME - 1) * 60
    t_hit = t_rel + FLY
    t_big = t_hit + 120
    ev = [(0, "fx_arcane_charge", "play", lambda t: (HX + CHARGE_AT[0], G + CHARGE_AT[1])),
          (t_rel, "fx_arcane_charge", "release", lambda t: (HX + TIP[0], G + TIP[1])),
          (t_hit, "fx_arcane", "play", lambda t: (EX - 4, G + 9))]
    stops = [(t_hit, 110)]
    shakes = [(t_rel, 1, 60, 1), (t_hit, 4, 200, 1)]
    flashes = [t_hit]
    dim_off = t_hit
    if bonus:
        ev.append((t_big, "fx_arcane_big", "play", lambda t: (EX - 2, G + 13)))
        stops.append((t_big, 90))
        shakes.append((t_big, 4, 220, 1))
        dim_off = t_big
    end = (t_big if bonus else t_hit) + 650

    def clock(t):
        return t - sum(max(0, min(t, t0 + ms) - t0) for t0, ms in stops)

    def hero(t):
        if t < t_slash:
            return S.hf("arcane_charge", int(t // 90) % 4)
        el = clock(t) - clock(t_slash)
        return S.hf("arcane_slash", min(8, int(el // 60))) if el < 540 else S.hf("stance", 0)

    def gob(t):
        if t < t_hit:
            return S.gf("stance", int(t // 120) % 4)
        el = clock(t) - clock(t_hit)
        return S.gf("hurt", int(el // 70)) if el < 280 else S.gf("stance", 0)

    def dim_at(t):
        if t < 80:
            return DIM * t / 80
        if t < dim_off:
            return DIM
        return max(0.0, DIM * (1 - (t - dim_off) / 150))

    rng = random.Random(5)
    last = 1
    frames, durs = [], []
    for t in range(0, end, 20):
        world = S.background()
        d = dim_at(t)
        if d > 0:
            ink = Image.new("RGBA", world.size, (14, 12, 22, 255))
            world = Image.blend(world, ink, d)
        S.place_char(world, hero(t), HX)
        gi = gob(t)
        if t_hit <= t < t_hit + 40 or (bonus and t_big <= t < t_big + 40):   # enemy white flash 1 frame
            a = gi.split()[3]
            gi = Image.merge("RGBA", (*Image.new("RGB", gi.size, (255, 255, 255)).split(), a))
        S.place_char(world, gi, EX)
        if t_rel <= t < t_hit:  # wave flight (code-moved, integer px)
            u = (t - t_rel) / FLY
            x = round(S.lerp(HX + TIP[0], EX + WAVE_END[0], u))
            fr = S.load("FX/fx_arcane_wave")["fly"]
            S.place_fx(world, fr[int((t - t_rel) // 50) % len(fr)][0], x, G + TIP[1])
        for t0, name, tag, anchor in ev:
            el = t - t0
            if el < 0:
                continue
            acc = 0
            for im, ms in S.load("FX/" + name)[tag]:
                if el < acc + ms:
                    S.place_fx(world, im, *anchor(t))
                    break
                acc += ms
        ox = oy = 0
        for t0, A, T, dr in shakes:
            el = t - t0
            if 0 <= el < T:
                a = round(A * (1 - el / T))
                if a:
                    sgn = dr if el < 20 else -last
                    ox = sgn * rng.randint(max(1, a // 2), a)
                    oy = rng.randint(-math.ceil(a / 2), math.ceil(a / 2))
                    last = 1 if ox > 0 else -1
        im = S.up(world, 3)
        if any(0 <= t - f < 40 for f in flashes):   # screen white flash, 1 beat
            im = Image.blend(im, Image.new("RGBA", im.size, (255, 255, 255, 255)), 0.6)
        out = Image.new("RGBA", im.size, (14, 12, 22, 255))
        out.alpha_composite(im, (ox, oy))
        stop = any(0 <= t - t0 < ms for t0, ms in stops)
        phase = ("charge" if t < t_slash else "wind-up" if t < t_rel else "wave" if t < t_hit
                 else "hit" if (not bonus or t < t_big) else "bonus burst")
        S.label(out, f"{t:4d}ms  {phase}" + ("  [hitstop]" if stop else ""))
        frames.append(out.convert("RGB"))
        durs.append(20)
    durs[-1] = 900
    name = "arcane_flow_bonus" if bonus else "arcane_flow"
    pf = [f.quantize(colors=128, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE) for f in frames]
    pf[0].save(os.path.join(S.OUT, name + ".gif"), save_all=True, append_images=pf[1:], duration=durs, loop=0,
               disposal=1, optimize=False)
    picks = [60, 240, 340, t_rel, t_rel + 60, t_hit, t_hit + 100] + ([t_big, t_big + 100] if bonus else [])
    sheet = Image.new("RGB", (720 * 3, 420 * math.ceil(len(picks) / 3)), (14, 12, 22))
    for i, tp in enumerate(picks):
        f = frames[min(len(frames) - 1, tp // 20)]
        sheet.paste(f, ((i % 3) * 720, (i // 3) * 420))
    sheet.save(os.path.join(S.OUT, name + "_moments.png"))
    return len(frames), end


if __name__ == "__main__":
    for b in (False, True):
        print(build(b))
