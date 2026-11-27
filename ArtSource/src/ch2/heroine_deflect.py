"""Riet's `deflect` (5 x 60) and `deflect_2` (7 x 60) battle tags — FX session request 2026-11-26 (parrying thrown
stones). heroine.aseprite belongs to the dot session and is rebuilt whole by heroine.py, so this only WRITES FRAMES:
  ArtSource/incoming/heroine/deflect/f1..f5.png + ms.txt     ArtSource/incoming/heroine/deflect_2/f1..f7.png + ms.txt
The frames are Riet's own finished frames put in a new order (so the look is exactly hers, no redraw):
  deflect   = parry 1 (ready) -> counter 2 (blade low and back: the pose held during the clash) -> counter 3 (HIT:
              sweeps up and forward, blade tip (+16, +15)) -> slash 3 (blade high, tip (+13, +24)) -> counter 7 (back)
  deflect_2 = parry 1 -> counter 2 -> counter 3 (HIT 1, tip (+16, +15)) -> slash 3 (blade turns over, high) ->
              slash 4 with the blade 2 px shorter (HIT 2: cuts down and forward, tip (+17, +9)) -> slash 5 (low
              finish) -> slash 7 (back towards stance)
Run: python ArtSource/src/ch2/heroine_deflect.py"""
from ch2_kit import *
from ch2_sheets import load
from pl_import import to_index

OUT = os.path.join(ROOT, "ArtSource", "incoming", "heroine")


def frames():
    _, _, t, _ = load("Characters/heroine.aseprite")
    g = lambda n, i: to_index(t[n][i - 1])
    hit2 = g("slash", 4).copy()                       # tip (+19, +9) -> (+17, +9): inside the FX target (+16, +11) +-2
    hit2[39, 49:52] = T
    hit2[38, 50:52] = T
    hit2[38, 49] = K["0"]
    d1 = [g("parry", 1), g("counter", 2), g("counter", 3), g("slash", 3), g("counter", 7)]
    d2 = [g("parry", 1), g("counter", 2), g("counter", 3), g("slash", 3), hit2, g("slash", 5), g("slash", 7)]
    return {"deflect": d1, "deflect_2": d2}


def tip(f):
    ys, xs = np.where(f >= 0)
    j = xs.argmax()
    return int(xs[j] - 32), int(47 - ys[j])


if __name__ == "__main__":
    fr = frames()
    for name, fs in fr.items():
        d = os.path.join(OUT, name)
        os.makedirs(d, exist_ok=True)
        for i, f in enumerate(fs):
            to_rgba(f).save(os.path.join(d, f"f{i + 1}.png"))
        open(os.path.join(d, "ms.txt"), "w").write("60")
        print(name, "tips (rightmost px, feet-relative):", [tip(f) for f in fs])
        save_gif(fs, [60] * len(fs), os.path.join(PREV, f"heroine__{name}.gif"), 4, BG)
    sheet([(n, f) for n, f in fr.items()], os.path.join(PREV, "heroine_deflect.png"), s=4)
