"""mockup_tower.py - tower return record (UI_SPEC 17-1): one paper "출근 기록" sheet, three moods by how the run ended.
Drawn with the real UI sprites (ui_paper, ui_seal, ui_loot, ui_relics, ui_icons) over the field background.

Run: python ArtSource/ui/src/mockup_tower.py
Writes ArtSource/ui/mockups/tower_record_{return,down,clear}.png (1920x1080).
"""
from __future__ import annotations

import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M  # noqa: E402
import mockup_field as F  # noqa: E402

C = M.C
PX, PY, PW, PH = 200, 40, 560, 460          # the paper (UI px); everything below is paper-relative
RARITY_EDGE = ["u", "A", "9", "g"]           # 노말 · 희귀 · 영웅 · 전설 (on paper: darker than the field Rarity.Col)
LOOT = {  # id: (value, rarity) from Assets/Scripts/Model/Loot.cs
    "copper_coin": (2, 0), "slime_gel": (3, 0), "feather": (3, 0), "rusty_gear": (5, 0), "silver_coin": (7, 0),
    "iron_key": (5, 0), "monster_eye": (9, 1), "rune_stone": (11, 1), "pearl": (15, 1), "cut_ruby": (24, 2),
    "knife": (6, 0), "candle": (4, 0), "scroll": (8, 0), "wine": (9, 0), "silver_ingot": (19, 1), "gold_ingot": (36, 2),
    "skull": (9, 0), "old_book": (13, 0), "iron_helmet": (17, 1), "monster_egg": (30, 2), "chest": (45, 3),
}
MOOD = {  # title colour, seal tag, seal word + colour, floor value colour, rule colours
    "return": dict(title="k", seal="return", word=("귀환", "A"), floor="2", rules=("t",)),
    "down": dict(title="l", seal="down", word=("쓰러짐", "l"), floor="l", rules=("t",)),
    "clear": dict(title="i", seal="clear", word=("정복", "i"), floor="i", rules=("g", "h")),
}


def P(x, y):
    return PX + x, PY + y


def text(cv, x, y, w, h, s, size, col, align="l"):
    ax, ay = P(x, y)
    cv.text(ax, ay, w, h, s, size, C(col), align)


def fill(cv, x, y, w, h, col, a=255):
    ax, ay = P(x, y)
    cv.fill(ax, ay, w, h, C(col, a))


def rule(cv, y, mood):
    for i, k in enumerate(MOOD[mood]["rules"]):
        fill(cv, 16, y + 2 * i, 528, 1, k)


def group(ids):
    out = []
    for i in ids:
        for g in out:
            if g[0] == i:
                g[1] += 1
                break
        else:
            out.append([i, 1])
    return out


def loot_cell(cv, x, y, lid, n, lost=False):
    """36x36 paper inset: rarity edge 1px, fill t, icon 32 at +2; value S under; count badge top right."""
    val, rar = LOOT[lid]
    fill(cv, x, y, 36, 36, RARITY_EDGE[rar] if not lost else "u")
    fill(cv, x + 1, y + 1, 34, 34, "t")
    icon = M.spr("ui_loot/" + lid)
    if lost:  # Linear a0.2 = looks ~0.4 (UI_SPEC 2): blend toward the cell
        icon = icon.copy()
        icon.putalpha(icon.getchannel("A").point(lambda v: v * 4 // 10))
    ax, ay = P(x + 2, y + 2)
    cv.paste(icon, ax, ay)
    if n > 1:
        fill(cv, x + 22, y + 1, 13, 10, "s")
        text(cv, x + 22, y + 1, 13, 10, f"×{n}", 8, "2", "c")
    text(cv, x - 2, y + 38, 40, 10, (f"−{val * n}" if lost else f"{val * n}") + "닢", 8, "l" if lost else "2", "c")


def loot_rows(cv, y0, ids, lost=False, rows=2, per=13, pitch=50):
    """groups of the same id share a cell; when more groups than cells, the very last cell says "+n" (items left)."""
    g = group(ids)
    cap = rows * per
    shown = g if len(g) <= cap else g[:cap - 1]
    for i, (lid, n) in enumerate(shown):
        loot_cell(cv, 16 + 40 * (i % per), y0 + pitch * (i // per), lid, n, lost)
    if len(g) > cap:
        x, y = 16 + 40 * (per - 1), y0 + pitch * (rows - 1)
        fill(cv, x, y, 36, 36, "u"); fill(cv, x + 1, y + 1, 34, 34, "t")
        text(cv, x, y + 12, 36, 12, f"+{sum(n for _, n in g[cap - 1:])}", 10, "v", "c")
    return min(len(shown) + (1 if len(g) > cap else 0), per)


def record(mood, runs, floor, kills, events, cards, kept, lost, relics, best, best_val, new_floor, new_val, stash):
    cv = F.ui_canvas()
    F.draw_hud(cv, hp=40, hpmax=40, coin=60, blanks=0, quest=None, help_line=False)
    md = MOOD[mood]
    cv.nine("ui_paper", PX, PY, PW, PH, 6, 6, 6, 6)

    # header
    text(cv, 16, 14, 300, 10, f"탑 출근 기록 · {runs}번째 출근", 8, "v")
    title = {"return": "귀환석으로 돌아왔다", "down": "쓰러졌다 — 귀환석이 빛났다", "clear": f"{floor}층 정복! 강제 귀환"}[mood]
    text(cv, 16, 28, 400, 14, title, 12, md["title"])
    sx, sy = P(488, 8)
    cv.paste(M.spr("ui_seal/" + md["seal"]), sx, sy)
    w, wc = md["word"]
    text(cv, 488, 29, 56, 14, w, 12, wc, "c")
    rule(cv, 66, mood)

    # this run
    cols = [("도달한 층", f"{floor}층", md["floor"]), ("쓰러뜨린 적", f"{kills}", "2"),
            ("만난 일", f"{events}", "2"), ("받은 카드", f"{len(cards)}장", "2")]
    for i, (lab, val, col) in enumerate(cols):
        x = 16 + 132 * i
        text(cv, x, 74, 124, 10, lab, 8, "v")
        text(cv, x, 88, 124, 14, val, 12, col)
        if i == 0 and new_floor:
            vw = int(cv.f[12].getlength(val))
            text(cv, x + vw + 6, 90, 50, 10, "새 기록", 8, "k")
    fill(cv, 16, 110, 528, 1, "t")

    # loot kept (+ lost when down)
    kv = sum(LOOT[i][0] for i in kept)
    text(cv, 16, 118, 200, 10, "들고 나온 유실물", 8, "v")
    summ = f"{len(kept)}개 · {kv}닢"
    text(cv, 344, 117, 200, 12, summ, 10, "2", "r")
    if new_val:
        sw = int(cv.f[10].getlength(summ))
        text(cv, 544 - sw - 46, 118, 40, 10, "새 기록", 8, "k", "r")
    if kept:
        loot_rows(cv, 134, kept, rows=1 if mood == "down" else 2)
    else:
        text(cv, 16, 146, 300, 12, "없음 — 안전 칸이 비어 있었다", 10, "v")
    if mood == "down":
        lv = sum(LOOT[i][0] for i in lost)
        text(cv, 16, 186, 300, 10, "잃은 것 — 가방째 두고 옴", 8, "l")
        text(cv, 344, 184, 200, 14, f"−{lv}닢", 12, "l", "r")
        n = loot_rows(cv, 200, lost, lost=True, rows=1)
        fill(cv, 14, 217, 40 * n, 1, "l")                    # ledger strike-through across the lost row

    # gone with the run
    text(cv, 16, 256, 360, 10, "이 판에만 있던 것 — 마을엔 못 가져옴", 8, "v")
    text(cv, 344, 255, 200, 12, f"아티팩트 {len(relics)}개", 10, "2", "r")
    for i, rid in enumerate(relics[:15]):
        im = M.spr("ui_relics/" + rid).copy()
        im.putalpha(im.getchannel("A").point(lambda v: v * 55 // 100))
        ax, ay = P(16 + 36 * i, 270)
        cv.paste(im, ax, ay)
    text(cv, 16, 308, 528, 12, ("받은 카드: " + " · ".join(cards)) if cards else "받은 카드 없음", 10, "2" if cards else "v")
    rule(cv, 328, mood)

    # records + stash
    text(cv, 16, 336, 60, 10, "기록", 8, "v")
    text(cv, 16, 350, 400, 12, f"최고 {best}층 · 한 판 최고 {best_val}닢", 10, "2")
    text(cv, 16, 368, 528, 12, f"보관함 {stash}개 — 보로·구룩에게 팔 수 있어요 (B: 보관함)", 10, "2")
    bx, by = P(220, 420)
    F.button(cv, bx, by, 120, 26, "확인", "hover")
    for wmsg in cv.warn:
        print("  !", wmsg)
    F.compose(cv, f"tower_record_{mood}.png", dim=150)


def main():
    M.S = M.load_sprites()
    record("return", 7, 7, 12, 3, ["마력 베기", "횡베기"],
           ["rune_stone", "rune_stone", "pearl", "silver_ingot", "rusty_gear", "rusty_gear", "rusty_gear", "scroll",
            "feather", "copper_coin", "copper_coin", "knife", "iron_helmet"],
           [], ["whetstone", "moss_charm", "sand_glass"], 7, 132, True, False, 16)
    record("down", 9, 9, 15, 4, ["내려찍기"],
           ["cut_ruby", "silver_coin"],
           ["gold_ingot", "monster_egg", "pearl", "pearl", "old_book", "wine", "rusty_gear", "slime_gel", "copper_coin"],
           ["obsidian", "red_leaf", "stone_skin", "quiet_bell"], 10, 254, False, False, 18)
    record("clear", 11, 10, 21, 5, ["마력 베기", "횡베기", "사슬 난무"],
           ["chest", "gold_ingot", "monster_egg", "cut_ruby", "cut_ruby", "silver_ingot", "iron_helmet", "pearl",
            "rune_stone", "monster_eye", "old_book", "scroll", "wine", "silver_coin", "silver_coin", "rusty_gear",
            "candle"],
           [], ["gold_edge", "ordin_seal", "root_ward", "moss_shell", "arrowhead", "chain_ring"], 10, 283, True, True, 31)


if __name__ == "__main__":
    main()
