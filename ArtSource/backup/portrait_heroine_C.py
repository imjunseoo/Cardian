"""Heroine (Riet) portrait — Assets/Art/Portraits/portrait_heroine.aseprite (UI grid 112x112, transparent bg).
v2 2026-11-24: user picked candidate C (story bible 4.1: ~19, veteran mercenary, almost expressionless,
master's old navy coat cut down). Base = PixelLab Pro 224 (portrait F as the reference) -> 2x2 majority
-> 112 (portrait_riet_cands.cand_ai). Previous F portrait: ArtSource/backup/portrait_heroine_F.aseprite.
EYES ARE HAND-DRAWN (user: "눈 도트가 뭉개지고 튀는데?"): the downscaled eye was a cyan blob with stray
whites outside it, so the whole eye box is repainted per expression with a clean structure — even
1-2 px upper lash curve, whites, 2-tone iris (A dark / B bright) + dark pupil, highlight inside the
iris, nothing outside the outline. Mature look kept: the upper lid covers the top of the iris
(eye ~6 rows x ~11 px). Restrained expressions (user: "좀 감정이 많아보이는데"):
  neutral 2 frames (open 3000 ms / blink 120 ms: a line inside the eye width) · focus (lid down,
  half the iris) · hurt (narrow, iris still 4 px, lower lid up, inner brow down, closed mouth set) ·
  smile (mouth corners up 1 px, eyes = neutral) · reveal (= neutral face, bangs swept aside; the
  swept hair is a PixelLab inpaint of that area, the silver eye itself is hand-drawn like the other).
Run: python ArtSource/src/portraits/portrait_heroine.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from px import *
from portrait_riet_cands import cand_ai, FACES, brow_furrow, mouth

PICK = "C"
REVEAL_BOX = (48, 32, 72, 56)   # 112-px box where the inpaint changed pixels (224-px mask 98,66 46x46)

# visible (left) eye box: x 73..87, rows 40..50. '.' keeps the pixel (face outline / side hair).
# v2 sizes (user: "눈이 너무작아졌는데"): eye ~10 rows x 12 px like the old F eye, iris 6x6 with a 2x2-ish
# pupil, 1-2 px highlight inside the iris; the lid shadow row (1) over the iris top keeps her calm look.
EYE_X, EYE_Y = 73, 40
EYES = {
    "neutral": [
        "s s s s s s s s s t t t t . .",
        "s s s s s s 0 0 0 0 0 0 t . .",
        "s s s s 0 0 0 0 0 0 0 0 0 0 .",
        "s s s 0 0 1 1 1 1 1 1 0 0 0 c",
        "s s 0 e A A A A A A W W 0 0 b",
        "s s s 0 A W a a A A W W 0 . b",
        "s s s 0 A a a a B A W e 0 . .",
        "s s s s B B a B B B e e 0 . .",
        "s s s s B B B B C B e 0 . . .",
        "s s s s t B B B B t 0 . . . .",
        "s s s s s t u u u u t . . . .",
    ],
    "blink": [
        "s s s s s s s s s s s s t . .",
        "s s s s s s s s s s s s t . .",
        "s s s s s s s s s s s s t t c",
        "s s s s s s s s s s s s s t c",
        "s s s s s t t t t t t s s t c",
        "s s s s s s s s s s s s s t b",
        "s s s 0 0 0 0 0 0 0 0 0 t . .",
        "s s s s t t t t t t t 0 . . .",
        "s s s s s s s s s s s . . . .",
        "s s s s s s s s s s s . . . .",
        "s s s s s s s s s s s . . . .",
    ],
    "focus": [            # lid comes down: about half the iris shows
        "s s s s s s s s s s s s t . .",
        "s s s s s s s s s s s s t . .",
        "s s s s s s s s s s s s t t c",
        "s s s s t t t t t t t t t t c",
        "s s s s 0 0 0 0 0 0 0 0 0 0 c",
        "s s s 0 0 1 1 1 1 1 1 0 0 0 b",
        "s s 0 e A W a a B A W e 0 . .",
        "s s s 0 B B a B B B e e 0 . .",
        "s s s s B B B B C B e 0 . . .",
        "s s s s t B B B B t 0 . . . .",
        "s s s s s t u u u u t . . . .",
    ],
    "hurt": [             # narrowed, lower lid up, but 2 rows x 6 px of iris still show
        "s s s s s s s s s s s s t . .",
        "s s s s s s s s s s s s t . .",
        "s s s s s s s s s s s s t t c",
        "s s s s t t t t t t t t t t c",
        "s s s s 0 0 0 0 0 0 0 0 0 0 c",
        "s s s 0 0 1 1 1 1 1 1 0 0 0 b",
        "s s 0 0 A a a B B A e 0 0 . .",
        "s s s 0 B B a B B B e 0 . . .",
        "s s s s 0 u u u u u 0 . . . .",
        "s s s s s t t t t t s . . . .",
        "s s s s s s s s s s s . . . .",
    ],
}
# revealed right eye (near eye, image left): x 49..64, rows 42..51.
# v5 (user: "캐릭터가 사선을 보고있으니 ... 왼쪽 끝부분이 더 확장되게"): in 3/4 view the eye nearer the
# camera is WIDER than the far one (15 px vs 12) and its outer corner sweeps further out and down;
# the far eye stays compressed by the face contour. Gaze matches the other eye (iris a little left
# of centre); silver iris reads against the whites (d ring, e body, dark 3 pupil, W highlight inside,
# one faint cyan C = the grain of power). 1 px lower than the far eye: the face is tilted a little.
# v6 (user circled the lower inner part: "여기가 더 늘어나야", "원형이아니잖아"): the white now runs
# all the way round to the inner corner and a soft lower contour (v, ink at the corners) closes the
# almond; the iris is a round 6x6 (4-6-6-6-6-4 rows), top row under the lid shadow.
REVEAL_X, REVEAL_Y = 49, 42
REVEAL_EYE = [
    "s s s s s s t 0 0 0 0 0 0 0 s s",
    "s s 0 0 0 0 0 0 0 0 0 0 0 0 0 s",
    "0 0 0 0 1 1 1 1 1 1 1 0 0 0 0 s",
    "s 0 0 W W d d d d W W W W e 0 s",
    "s s 0 W d W 3 3 e d W W W W 0 s",
    "s s 0 e d 3 3 3 e d W W W e 0 s",
    "s s s 0 d e 3 e e d W W e 0 s s",
    "s s s 0 d e e C e d e e 0 s s s",
    "s s s s v d f f d v v v s s s s",
    "s s s s s t u u u u t s s s s s",
]


def patch(img, x0, y0, grid):
    out = img.copy()
    for j, row in enumerate(grid):
        for i, ch in enumerate(row.split()):
            if ch != ".":
                put(out, x0 + i, y0 + j, ch)
    return out


def eye(img, name):
    out = img.copy()
    return patch(out, EYE_X, EYE_Y, EYES[name])


def reveal(neutral):
    r = cand_ai("p224_c_reveal")
    out = neutral.copy()
    x0, y0, x1, y1 = REVEAL_BOX
    out[y0:y1, x0:x1] = r[y0:y1, x0:x1]
    for x in (54, 61, 62):            # rust / pink specks the inpaint left above the eye -> skin shade
        put(out, x, 41, "t")
    return patch(out, REVEAL_X, REVEAL_Y, REVEAL_EYE)


def faces():
    b = cand_ai("p224_c")
    f = FACES[PICK]
    n = eye(b, "neutral")
    return {
        "neutral": n,
        "blink": eye(b, "blink"),
        "focus": eye(b, "focus"),
        "hurt": mouth(brow_furrow(eye(b, "hurt"), f), f, "set"),
        "smile": mouth(n, f, "lift"),
        "reveal": reveal(n),
    }


def frames():
    e = faces()
    return [
        ("neutral", [e["neutral"], e["blink"]], [3000, 120]),
        ("focus", [e["focus"]], [100]),
        ("hurt", [e["hurt"]], [100]),
        ("smile", [e["smile"]], [100]),
        ("reveal", [e["reveal"]], [100]),
    ]


def main(build=True):
    a = Asset("Assets/Art/Portraits/portrait_heroine.aseprite", 112, 112, ["portrait"], preview_bg=(60, 56, 80))
    for name, fr, durs in frames():
        a.tag(name, fr, durs)
    export(a, "portraits", build=build, s=3)
    print("tags:", [t[0] for t in a.tags])


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
