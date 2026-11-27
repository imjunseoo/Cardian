"""group_check.py - FX_LOG 1-15 (enemies 1~3) check sheet: every enemy-anchored FX on each enemy size,
at the 3-enemy positions 142 / 172 / 202, with the rule  E'(dx,dy) = (round(k*dx), round(k*dy)).
Out: previews/group_check.png
"""
import os

from PIL import Image

import scene_fx as S

G = S.GROUND
HX = 72
POS = [142, 172, 202]
KIND = ["moss_goblin_small", "moss_goblin_big", "moss_goblin_small"]
K = {"moss_goblin": 1.0, "moss_goblin_small": 0.85, "moss_goblin_big": 1.2}
TARGET = {"moss_goblin": ("play", -2), "moss_goblin_small": ("play_s", -2), "moss_goblin_big": ("play_l", -3)}


def E(k, dx, dy):
    return round(k * dx), round(k * dy)


def frame(kind, ti, moment):
    w = S.background()
    who = KIND[ti]
    k = K[who]
    ex = POS[ti]
    fx = []
    hero, hx = ("stance", 0), HX
    pose = ("stance", 0)
    if moment == "slash":
        hx = ex - round(24 * k)
        hero = ("slash", 3)
        fx = [("fx_slash", "play", 0, hx + 12, G + 15), ("fx_hit_spark", "play", 0, hx + 19, G + 10)]
    elif moment == "chain":
        hero = ("chain_thrust", 1)
        dx, _ = E(k, -6, 0)
        fx = [("fx_chain", "tip", 0, ex + dx, G + 17), ("fx_hit_spark", "play", 1, ex + dx, G + 17)]
        x = ex + dx - 16
        while x > hx + 11:
            fx.insert(0, ("fx_chain", "link", 0, x, G + 17))
            x -= 16
    elif moment == "arcane":
        hero = ("arcane_slash", 6)
        dx, dy = E(k, -4, 9)
        fx = [("fx_arcane", "play", 1, ex + dx, G + dy)]
    elif moment == "bonus":
        hero = ("arcane_slash", 7)
        dx, dy = E(k, -2, 13)
        fx = [("fx_arcane_big", "play", 1, ex + dx, G + dy)]
    elif moment == "counter":
        hx = ex - round(22 * k)
        hero = ("counter", 3)
        fx = [("fx_counter", "play", 0, hx + 14, G + 15), ("fx_hit_spark", "play", 0, hx + 18, G + 18)]
    elif moment == "death":
        dx, dy = E(k, 0, 12)
        pose = ("death", 4)
        fx = [("fx_death_quick", "play", 2, ex + dx, G + dy)]
    elif moment == "target":
        tag, dx = TARGET[who]
        fx = [("fx_target", tag, 3, ex + dx, G + 0)]
    # draw: target ring behind characters, everything else in front
    for name, tag, i, x, y in fx:
        if name == "fx_target" or (name == "fx_chain" and tag == "link"):
            S.place_fx(w, S.fxf(name, tag, i), x, y)
    for j, (px, kd) in enumerate(zip(POS, KIND)):
        if j == ti:
            continue
        S.place_char(w, S.load("Enemies/" + kd)["stance"][0][0], px)
    S.place_char(w, S.load("Enemies/" + who)[pose[0]][pose[1]][0], ex)
    S.place_char(w, S.hf(*hero), hx)
    for name, tag, i, x, y in fx:
        if not (name == "fx_target" or (name == "fx_chain" and tag == "link")):
            S.place_fx(w, S.fxf(name, tag, i), x, y)
    crop = w.crop((40, 60, 240, 130))
    return S.label(S.up(crop, 3), f"{moment} -> {who.replace('moss_goblin', 'goblin')} @{ex}")


def main():
    moments = ["target", "slash", "chain", "arcane", "bonus", "counter", "death"]
    tiles = [[frame(None, ti, m) for ti in (0, 1)] for m in moments]
    tw, th = tiles[0][0].size
    sheet = Image.new("RGB", (tw * 2, th * len(moments)), (14, 12, 22))
    for r, row in enumerate(tiles):
        for c, t in enumerate(row):
            sheet.paste(t.convert("RGB"), (c * tw, r * th))
    out = os.path.join(S.OUT, "group_check.png")
    sheet.save(out)
    return out


if __name__ == "__main__":
    print(main())
