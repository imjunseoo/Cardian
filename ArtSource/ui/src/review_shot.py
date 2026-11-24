"""review_shot.py - compare a 1920x1080 build screenshot with the UI_SPEC reference render.

For each probe (UI rect + palette key) finds the bounding box of that colour inside the rect
in both images (screen px) and prints the offset. Also reports text drawn off the x2 grid.

Run: python ArtSource/ui/src/review_shot.py
"""
from __future__ import annotations

import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M  # noqa: E402

ROOT = M.ROOT
SHOTS = os.path.join(ROOT, "Docs", "shots")
S = "C:/Users/imjun/AppData/Local/Temp/claude/71c21e030e1d6e88/1c73a9d0-8ac6-489d-afd5-6781e9d918fb/scratchpad"


def ref_plan():
    cv = M.Canvas()
    cv.paste(M.world_placeholder(), 240, 0)
    M.draw_game_hud(cv, 1, 30, 30)
    M.draw_inventory(cv, ["guard", "potion", "parry", None, None, None])
    M.draw_portrait(cv, 40, 40, 0, [("hone", 1), ("parry", 1)], hint="날 세우기: 공격 ×1.5")
    M.draw_deck(cv, 6, 0)
    M.draw_slots(cv, ["chain_thrust", "hone", "parry"], ["filled"] * 3,
                 [("sword", "18", M.C("n"), ["2회 타격", "×1.5 +2"]), ("hone", "강화", M.C("h"), ["→ ①③ 강화"]),
                  ("parry", "패링", M.C("B"), ["노리면 경합"])], "normal", totals=(18, 0))
    return cv.im.resize((1920, 1080), Image.NEAREST).convert("RGB")


def ref_clash():
    cv = M.Canvas()
    cv.paste(M.world_placeholder(clash=True), 240, 0)
    M.draw_game_hud(cv, 1, 12, 30)
    M.draw_inventory(cv, ["guard", "potion", "parry", None, None, None], locked=True,
                     phase_text=(["W A S D 순서대로 입력!", "3초 안에"], M.C("B")))
    M.draw_portrait(cv, 40, 40, 0, [("hone", 1), ("parry", 1)], hint="날 세우기: 공격 ×1.5")
    M.draw_deck(cv, 6, 0)
    M.draw_slots(cv, ["chain_thrust", "hone", "parry"], ["filled", "filled", "target"],
                 [("sword", "18", M.C("n"), ["2회 타격", "×1.5 +2"]), ("hone", "강화", M.C("h"), ["→ ①③ 강화"]),
                  ("parry", "패링", M.C("B"), ["노리면 경합"])], "disabled", totals=(18, 0))
    M.clash_panel(cv, ["d", "s", "d", "a", "a", "w"], done=4, t_left=2.0)
    return cv.im.resize((1920, 1080), Image.NEAREST).convert("RGB")


def bbox(arr, rect, rgb, tol=3):
    x, y, w, h = [v * 2 for v in rect]
    sub = arr[y:y + h, x:x + w].astype(int)
    m = (np.abs(sub - np.array(rgb)).max(-1) <= tol)
    if not m.any():
        return None
    ys, xs = np.where(m)
    return (x + xs.min(), y + ys.min(), x + xs.max(), y + ys.max(), int(m.sum()))


PROBES = [  # name, UI rect to search, palette key
    ("A 제목 인벤토리", (8, 2, 130, 22), "7"),
    ("A 손패 수", (160, 2, 78, 22), "5"),
    ("A 카드0 이름(막기)", (6, 24, 72, 16), "7"),
    ("A 카드0 설명", (10, 88, 66, 30), "2"),
    ("A 카드0 종류 태그 글자", (10, 78, 22, 10), "7"),
    ("A 상세 힌트", (8, 250, 224, 36), "5"),
    ("B 이름", (130, 308, 100, 20), "7"),
    ("B HP 수치", (180, 328, 54, 18), "7"),
    ("B HP 바 채움", (130, 348, 104, 14), "r"),
    ("B 방어 라벨", (148, 364, 34, 18), "5"),
    ("B 상태 라벨", (130, 390, 44, 14), "5"),
    ("B 상태 설명", (130, 422, 104, 14), "5"),
    ("C 덱 장수", (60, 448, 58, 20), "7"),
    ("C 버린 장수", (190, 448, 44, 20), "7"),
    ("C 비어 있음", (126, 486, 100, 20), "3"),
    ("D 턴", (250, 10, 60, 20), "7"),
    ("D 적 이름", (750, 10, 124, 20), "7"),
    ("D 적 HP 수치", (870, 10, 76, 20), "7"),
    ("D 적 HP 채움", (750, 30, 196, 14), "l"),
    ("E 칸1 번호", (338, 426, 14, 20), "h"),
    ("E 칸1 성격", (350, 426, 54, 18), "7"),
    ("E 칸1 효과", (338, 444, 66, 24), "5"),
    ("E 칸1 예상값", (358, 484, 48, 20), "n"),
    ("E 칸1 메모", (338, 504, 66, 24), "5"),
    ("E 칸2 예상(강화)", (526, 484, 48, 20), "h"),
    ("E 칸3 예상(패링)", (694, 484, 48, 20), "B"),
    ("E 칸1 카드 이름", (258, 432, 72, 16), "7"),
    ("E 칸1 카드 보너스줄", (262, 512, 66, 12), "A"),
    ("E 합계 피해", (890, 430, 54, 20), "n"),
    ("E 합계 방어", (890, 450, 54, 20), "e"),
    ("E 개시 글자", (806, 486, 90, 18), "1"),
    ("E SPACE(i)", (806, 502, 90, 14), "i"),
    ("E SPACE(g)", (806, 502, 90, 14), "g"),
]

CLASH_PROBES = [
    ("경합 제목", (440, 98, 140, 20), "B"),
    ("경합 시간", (680, 98, 66, 20), "7"),
    ("경합 시간 바", (460, 164, 290, 16), "B"),
    ("상세 상자 문구(경합)", (8, 250, 224, 36), "B"),
]


def run(name, ref_fn, probes):
    shot = np.asarray(Image.open(os.path.join(SHOTS, f"build_v010_{name}.png")).convert("RGB"))
    ref = np.asarray(ref_fn())
    Image.fromarray(ref).save(os.path.join(S, f"ref_{name}.png"))
    print(f"== {name}")
    for pn, rect, key in probes:
        rgb = M.P[key]
        a = bbox(shot, rect, rgb)
        b = bbox(ref, rect, rgb)
        if a is None or b is None:
            print(f"  {pn:22s} shot={a} ref={b}")
            continue
        dx, dy = a[0] - b[0], a[1] - b[1]
        dw, dh = (a[2] - a[0]) - (b[2] - b[0]), (a[3] - a[1]) - (b[3] - b[1])
        flag = "" if (dx, dy, dw, dh) == (0, 0, 0, 0) else "  <<"
        print(f"  {pn:22s} shot=({a[0]},{a[1]})-({a[2]},{a[3]}) ref=({b[0]},{b[1]})-({b[2]},{b[3]}) d=({dx},{dy}) size d=({dw},{dh}){flag}")


if __name__ == "__main__":
    M.S = M.load_sprites()
    run("plan", ref_plan, PROBES)
    run("clash", ref_clash, CLASH_PROBES)
