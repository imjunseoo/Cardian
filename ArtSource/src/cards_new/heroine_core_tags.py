"""Riet's new battle tags for the seven key cards (main 2026-11-30, user: "각 핵심 카드들은 새로운 이펙트·모션·공격
방식이 나와야 해"). No PixelLab: each tag is put together from her own finished frames (new order, lifted into the
air, mirrored for the spin), so the look is exactly hers. heroine.aseprite is the dot session's and is rebuilt
whole by heroine.py, so this only WRITES FRAMES:
    ArtSource/incoming/heroine/<tag>/f1.png ... + ms.txt (one number, heroine.py's format) + ms_frames.txt (per frame)
64x48, feet = (32, 47), facing right. heroine.py ignores a tag until its name is added to ORDER there.
Run: python ArtSource/src/cards_new/heroine_core_tags.py"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
for d in ("../ch2", "../../tools"):
    sys.path.insert(0, os.path.join(HERE, d))
from ch2_kit import *
from ch2_sheets import load
from pl_import import to_index

OUT = os.path.join(ROOT, "ArtSource", "incoming", "heroine")
_T = {}


def g(tag, i):
    if not _T:
        _T.update(load("Characters/heroine.aseprite")[2])
    return to_index(_T[tag][i - 1])


def up(f, n, dx=0):
    """the same frame n px higher (in the air) and dx px forward"""
    out = blank(64, 48)
    blit(out, f, dx, -n)
    return out


def turn(f):
    """mirrored about her feet (x 32): she faces left for a moment (the spin)"""
    out = blank(64, 48)
    blit(out, fliph(f), 1, 0)
    return out


def breath(f, cut=37):
    """the upper body 1 px lower (rows above the waist slide down one; the feet stay): a held pose that breathes"""
    out = f.copy()
    out[1:cut + 1] = np.where(f[0:cut] >= 0, f[0:cut], np.where(f[1:cut + 1] >= 0, T, f[1:cut + 1]))
    out[0] = T
    keep = (f[cut + 1] >= 0)
    return out


# tag -> ([frames], [ms per frame], notes)
def tags():
    T = {}
    # 일섬: ① iai crouch (held 300) ② stretched dash ③ past the enemy, blade lowered (200) ④ flicks the blade ⑤ stands
    T["flash_cut"] = ([g("counter", 2), g("arcane_slash", 4), g("slash", 5), g("victory", 2), g("stance", 1)],
                      [300, 60, 200, 120, 120])
    # 내려찍기: ① crouch ② leaps, blade overhead ③ the top ④ drives down ⑤ LANDS low, point on the ground ⑥ up
    T["crush"] = ([g("counter", 2), up(g("slash", 1), 7), up(g("slash", 2), 12, 1), up(g("slash", 3), 6, 2), g("slash", 5),
                   g("slash", 7)], [100, 80, 100, 60, 160, 120])
    # 마력 폭발: ①② gathers, blade levelled forward (loop ①②) ③ thrusts = RELEASE ④ thrown back by the blast ⑤ up
    T["mana_burst"] = ([g("guard", 3), g("guard", 4), g("chain_thrust", 5), g("hurt", 1), g("hurt", 4)],
                       [120, 120, 80, 160, 120])
    # 별 가르기: ① blade to the sky ② held up (loop) ③ the great stroke starts ④ MIDDLE = hit ⑤ all the way down ⑥ up
    T["star_cleave"] = ([g("slash", 1), breath(g("slash", 1)), g("slash", 3), g("slash", 4), g("slash", 5), g("slash", 7)],
                        [120, 150, 60, 80, 140, 120])
    # 사슬 난무: ①-④ turns on the spot whirling the chain (loop) ⑤⑥ the last haul in
    T["chain_frenzy"] = ([g("chain_thrust", 2), g("counter", 2), turn(g("chain_thrust", 2)), turn(g("counter", 2)),
                          g("chain_thrust", 2), g("counter", 1)], [70, 70, 70, 70, 100, 140])
    # 던지기 (표창 · 연막탄): ① draws back ② arm out = LETS GO ③ follows through ④ stance
    T["throw"] = ([g("chain_thrust", 1), g("chain_thrust", 2), g("chain_thrust", 7), g("chain_thrust", 8)],
                  [100, 80, 100, 100])
    return T


def tip(f):
    ys, xs = np.where(f >= 0)
    j = xs.argmax()
    return int(xs[j] - 32), int(47 - ys[j])


if __name__ == "__main__":
    T = tags()
    rows = []
    for name, (fs, ms) in T.items():
        d = os.path.join(OUT, name)
        os.makedirs(d, exist_ok=True)
        fs[:] = [fill_slits(f) for f in fs]        # the verify rule (slash 1 keeps its blade 1 px off her face)
        for i, f in enumerate(fs):
            assert f.shape == (48, 64)
            to_rgba(f).save(os.path.join(d, f"f{i + 1}.png"))
        open(os.path.join(d, "ms.txt"), "w").write(str(round(sum(ms) / len(ms))))
        open(os.path.join(d, "ms_frames.txt"), "w").write(" ".join(map(str, ms)))
        save_gif(fs, ms, os.path.join(px.PREVIEWS, "cards_new", f"heroine__{name}.gif"), 4, BG)
        rows.append((name, fs))
        print(name, len(fs), "f", ms, "front-most px (feet-relative):", [tip(f) for f in fs])
    print(sheet(rows, os.path.join(px.PREVIEWS, "cards_new", "heroine_core_tags.png"), s=4))
