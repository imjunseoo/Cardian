"""boss_check.py - FX_LOG 1-18c check: Rust Fang (rust_fang) FX on the real boss frames.
Jaw gear centres / hit points come from the dot initial-production session (ART_LOG, 2026-11-26).
Out: previews/boss_check.png
"""
import os

from PIL import Image

import scene_fx as S

G = S.GROUND
HX = 72
JAW = {"stance": (-16, 36), "wind": (-16, 31), "jammed": (-12, 29), "call": (-8, 36)}
BITE_HIT = (-24, 21)      # attack_big 7th frame, boss-relative
MACE_HIT = (-20, 10)      # attack 5th frame, mace head centre
APPROACH_BITE = 34        # boss feet = H.x + 34 -> bite point H(+10,+21)
APPROACH_MACE = 28        # boss feet = H.x + 28 -> mace head H(+8,+10)


def tile(boss_tag, bi, bx, hero, fx, label):
    w = S.background()
    S.place_char(w, S.hf(*hero), HX)
    S.place_char(w, S.load("Enemies/rust_fang")[boss_tag][bi][0], bx)
    for name, tag, i, x, y in fx:
        S.place_fx(w, S.fxf(name, tag, i), x, y)
    return S.label(S.up(w.crop((40, 40, 200, 130)), 3), label)


def main():
    ex = 168
    t = [
        tile("wind", 0, ex, ("stance", 0), [("fx_boss_wind", "start", 3, ex + JAW["wind"][0], G + JAW["wind"][1])],
             "wind + fx_boss_wind start @J(-16,+31)"),
        tile("wind", 1, ex, ("stance", 0), [("fx_boss_wind", "loop", 1, ex + JAW["wind"][0], G + JAW["wind"][1])],
             "wind + fx_boss_wind loop"),
        tile("attack_big", 6, HX + APPROACH_BITE, ("hurt", 0),
             [("fx_boss_chomp", "play", 0, HX + APPROACH_BITE + BITE_HIT[0], G + BITE_HIT[1])],
             f"bite: boss H.x+{APPROACH_BITE}, chomp E(-24,+21)=H(+6,+21) f1"),
        tile("attack_big", 6, HX + APPROACH_BITE, ("hurt", 1),
             [("fx_boss_chomp", "play", 1, HX + APPROACH_BITE + BITE_HIT[0], G + BITE_HIT[1])],
             "bite chomp f2"),
        tile("attack", 4, HX + APPROACH_MACE, ("hurt", 0),
             [("fx_boss_bite", "play", 0, HX + APPROACH_MACE + MACE_HIT[0] + 12, G + MACE_HIT[1] + 3)],
             f"mace: boss H.x+{APPROACH_MACE}, fx_boss_bite play"),
        tile("jammed", 0, ex, ("stance", 0), [("fx_boss_jam", "play", 2, ex + JAW["jammed"][0], G + JAW["jammed"][1])],
             "jammed + fx_boss_jam play f3 @J(-12,+29)"),
        tile("jammed", 1, ex, ("stance", 0), [("fx_boss_jam", "loop", 0, ex + JAW["jammed"][0], G + JAW["jammed"][1])],
             "jammed + fx_boss_jam loop"),
        tile("call", 2, ex, ("stance", 0), [("fx_boss_bite", "intro", 2, ex + JAW["call"][0], G + JAW["call"][1] + 1)],
             "call + fx_boss_bite intro @J(-8,+37)"),
    ]
    tw, th = t[0].size
    sheet = Image.new("RGB", (tw * 2, th * 4), (14, 12, 22))
    for i, im in enumerate(t):
        sheet.paste(im.convert("RGB"), ((i % 2) * tw, (i // 2) * th))
    out = os.path.join(S.OUT, "boss_check.png")
    sheet.save(out)
    return out


if __name__ == "__main__":
    print(main())
