"""mockup_battle.py - battle-screen mockups for UI_SPEC 12 (multi-enemy, tutorial box).
World = real forest_bg + heroine + moss_goblin frames (read-only, via Aseprite CLI) composed at world
scale (240x140) and drawn x3 into the game rect; UI drawn with mockup.py at 960x540, all x2.
Run: python ArtSource/ui/src/mockup_battle.py [multi tutorial]
"""
from __future__ import annotations

import glob
import os
import subprocess
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M  # noqa: E402

C = M.C
ART = os.path.join(M.ROOT, "Assets", "Art")
TMPB = os.path.join(M.ROOT, "ArtSource", "ui", "tmp", "battle")

# enemy world x by count (CH1_PLAN / main message, temporary)
ENEMY_X = {1: [168], 2: [156, 190], 3: [148, 174, 200]}
# head height above the ground line (world px) per enemy kind; small/big art does not exist yet
HEAD = {"small": 20, "goblin": 28, "big": 36}
MARKS = ["m1", "m2", "m3"]


def frame0(rel, tag):
    os.makedirs(TMPB, exist_ok=True)
    name = os.path.splitext(os.path.basename(rel))[0]
    out = os.path.join(TMPB, f"{name}_{tag}_0.png")
    if not os.path.exists(out):
        subprocess.run([M.ASE, "-b", "--tag", tag, os.path.join(ART, rel),
                        "--save-as", os.path.join(TMPB, f"{name}_{tag}_{{tagframe}}.png")], capture_output=True)
    return Image.open(out).convert("RGBA")


def world(enemies):
    """enemies: list of kinds. Returns the 720x420 game image (world x3)."""
    bg = os.path.join(TMPB, "forest_bg.png")
    if not os.path.exists(bg):
        os.makedirs(TMPB, exist_ok=True)
        subprocess.run([M.ASE, "-b", os.path.join(ART, "Environment", "forest_bg.aseprite"), "--save-as", bg],
                       capture_output=True)
    w = Image.open(bg).convert("RGBA").crop((0, 0, 240, 140))
    hero = frame0("Characters/heroine.aseprite", "stance")
    gob = frame0("Enemies/moss_goblin.aseprite", "stance")
    w.alpha_composite(hero, (72 - hero.width // 2, 116 - hero.height))
    for x in ENEMY_X[len(enemies)]:
        w.alpha_composite(gob, (x - gob.width // 2, 116 - gob.height))
    return w.resize((720, 420), Image.NEAREST)


def use_battle_theme():
    M.THEME.update({
        "A": dict(panel="ui_panel_inventory", inner="ui_panel", dim="5", line="3", head="8", zero="3"),
        "B": dict(panel="ui_panel_portrait", inner="ui_panel", dim="5", line="3", head=None, zero="3"),
        "C": dict(panel="ui_panel_deck", inner="ui_panel", dim="5", line="3", head="w", zero="3"),
        "E": dict(panel="ui_panel_slots", inner="ui_panel", dim="5", line="3", head=None, zero="3"),
    })
    M.BORDERS.update({"ui_panel_inventory": (6, 24, 6, 6), "ui_panel_deck": (6, 24, 6, 6)})


# ------------------------------------------------------------------ 12-1 per-enemy overlay
def enemy_layout(n, kinds):
    """Absolute UI positions per enemy (UI_SPEC 12-1)."""
    out = []
    for i, (wx, kind) in enumerate(zip(ENEMY_X[n], kinds)):
        cx = 240 + wx * 3
        head = 420 - (24 + HEAD[kind]) * 3
        bar_y = head - 12
        out.append(dict(cx=cx, head=head, bar=(cx - 18, bar_y, 36, 5), mark=(cx - 18 - 14, bar_y - 4),
                        arrow=(cx - 6, bar_y - 14), hit=(cx - 24, head - 8, 48, 420 - 72 - head + 16)))
    return out


def draw_enemy_overlays(cv, lay, hps, target, hover=None, attacking=None):
    for i, e in enumerate(lay):
        hp, mx = hps[i]
        x, y, w, h = e["bar"]
        cv.nine("ui_hp_mini/frame", x, y, w, h, 1, 1, 1, 1)
        if hp > 0:
            fw = max(1, (w - 2) * hp // mx)
            cv.paste(M.spr("ui_hp_mini/fill").crop((1, 1, 15, 4)).resize((fw, 3), Image.NEAREST), x + 1, y + 1)
        mx_, my_ = e["mark"]
        cv.paste(M.spr(f"ui_enemy_mark/{MARKS[i]}"), mx_, my_ - (2 if attacking == i else 0))
        if i == target:
            ax, ay = e["arrow"]
            cv.paste(M.spr("ui_target/target"), ax, ay)
        elif i == hover:
            ax, ay = e["arrow"]
            cv.paste(M.spr("ui_target/hover"), ax, ay)


def draw_enemy_box(cv, name, hp, mx, mark):
    cv.panel(744, 8, 208, 40)
    cv.paste(M.spr(f"ui_enemy_mark/{mark}"), 752, 14)
    cv.text(768, 13, 104, 14, name, 12, C("7"), fx="shadow")
    cv.text(872, 14, 72, 12, f"{hp}/{mx}", 10, C("7"), "r", fx="shadow")
    cv.bar(752, 32, 192, hp, mx, "fill_enemy")


def base_battle(cv, enemies, slots, states, preview, start="normal", totals=(0, 0), hand=None, bag=False, hp=(40, 40),
                statuses=()):
    cv.paste(world(enemies), 240, 0)
    cv.nine("ui_frame", 240, 0, 720, 420, 4, 4, 4, 4)
    cv.panel(248, 8, 64, 24)
    cv.text(248, 13, 64, 14, "턴 1", 12, C("7"), "c", fx="shadow")
    M.draw_inventory(cv, hand or ["slash", "hone", "guard", "parry", "chain_thrust", "potion"], count_x=140 if bag else 170)
    M.draw_portrait(cv, hp[0], hp[1], 0, list(statuses))
    M.draw_deck(cv, 6, 0)
    M.draw_slots(cv, slots, states, preview, start, totals=totals)


def mock_multi():
    kinds = ["goblin", "goblin", "goblin"]  # small/big art not drawn yet -> same goblin, same head height
    lay = enemy_layout(3, kinds)
    hps = [(14, 14), (30, 30), (6, 14)]
    # A: Plan — target = middle goblin, hover on the right one
    cv = M.Canvas()
    base_battle(cv, kinds, ["slash", None, None], ["filled", "ready", "ready"],
                [("sword", "8", C("7"), ["피해 6+2"]), None, None], totals=(8, 0))
    cv.paste(M.spr("ui_enemy_mark/m2"), 252 + 88 + 50, 488)   # 12-1: target mark beside the value
    cv.paste(M.spr("ui_enemy_mark/m2"), 762 + 82, 434)         # and beside the damage total
    draw_enemy_overlays(cv, lay, hps, target=1, hover=2)
    draw_enemy_box(cv, "이끼 고블린", 30, 30, "m2")
    M.finish(cv, "battle_multi_plan.png")
    # B: EnemyAttack — the right small goblin (▲) attacks slot 2, slot shows ▲
    cv = M.Canvas()
    base_battle(cv, kinds, ["slash", "guard", "parry"], ["filled", "target", "filled"],
                [("sword", "8", C("7"), ["피해 6+2"]), ("block", "5", C("e"), ["받는 피해 −5"]),
                 ("parry", "패링", C("B"), ["노리면 경합"])], start="disabled", totals=(8, 5))
    draw_enemy_overlays(cv, lay, hps, target=1, attacking=2)
    cv.paste(M.spr("ui_enemy_mark/m3"), 420 + 36, 418)   # 12-1: attacker mark on the targeted slot (top centre)
    cv.panel(480, 84, 240, 32)
    cv.text(480, 93, 240, 14, "적의 공격", 12, C("m"), "c", fx="outline")
    draw_enemy_box(cv, "이끼 고블린", 30, 30, "m2")
    M.finish(cv, "battle_multi_attack.png")


# ------------------------------------------------------------------ 12-2 tutorial box
def dim_except(cv, rect, alpha=110):
    x, y, w, h = rect
    for (a, b, c, d) in ((0, 0, 960, y), (0, y + h, 960, 540 - y - h), (0, y, x, h), (x + w, y, 960 - x - w, h)):
        if c > 0 and d > 0:
            cv.fill(a, b, c, d, C("0", alpha))


def tutorial_box(cv, lines, step=None, kind="info", y=52):
    x, w, h = 300, 600, 56
    cv.nine("ui_dialog", x, y, w, h, 6, 6, 6, 6)
    cv.nine("ui_nameplate/npc", x + 16, y - 10, 48, 18, 4, 4, 4, 4)
    cv.text(x + 16, y - 8, 48, 14, "안내", 12, C("7"), "c", fx="shadow")
    for i, s in enumerate(lines):
        cv.text(x + 16, y + 12 + 16 * i, 560, 16, s, 12, C("7"), fx="shadow")
    if step:
        cv.text(x + w - 56, y + 8, 40, 10, step, 8, C("5"), "r", fx="shadow")
    if kind == "info":
        cv.text(x + w - 112, y + h - 18, 72, 10, "클릭·Space", 8, C("5"), "r", fx="shadow")
        cv.icon("next", x + w - 36, y + h - 24)
    else:
        cv.text(x + w - 112, y + h - 18, 92, 10, "직접 해 보세요", 8, C("B"), "r", fx="shadow")


def focus(cv, rect, pad=4):
    x, y, w, h = rect
    cv.nine("ui_focus", x - pad, y - pad, w + 2 * pad, h + 2 * pad, 6, 6, 6, 6)


def mock_tutorial():
    kinds = ["goblin"]
    # A: info step pointing at slot 1
    cv = M.Canvas()
    base_battle(cv, kinds, [None, None, None], ["empty", "empty", "empty"], [None, None, None])
    lay = enemy_layout(1, kinds)
    draw_enemy_overlays(cv, lay, [(30, 30)], target=0)
    draw_enemy_box(cv, "이끼 고블린", 30, 30, "m1")
    target = (252, 426, 152, 108)          # slot 1 + its info column
    dim_except(cv, target)
    focus(cv, target)
    tutorial_box(cv, ["1번 칸은 선제. 여기 놓은 공격 카드는 피해 +2.",
                      "먼저 치는 카드를 놓아 보자."], step="2 / 6")
    M.finish(cv, "battle_tutorial_info.png")
    # B: do step pointing at the enemy (click to target)
    cv = M.Canvas()
    kinds2 = ["goblin", "goblin"]
    base_battle(cv, kinds2, [None, None, None], ["empty", "empty", "empty"], [None, None, None])
    lay = enemy_layout(2, kinds2)
    draw_enemy_overlays(cv, lay, [(30, 30), (14, 14)], target=0, hover=1)
    draw_enemy_box(cv, "이끼 고블린", 30, 30, "m1")
    e = lay[1]
    hit = (e["cx"] - 34, e["head"] - 30, 64, 348 - e["head"] + 34)   # 12-2 enemy focus rect
    dim_except(cv, hit)
    focus(cv, hit)
    tutorial_box(cv, ["작은 놈부터 줄이면 맞는 횟수가 준다.", "오른쪽 고블린을 눌러 지목하자."],
                 step="1 / 3", kind="do")
    M.finish(cv, "battle_tutorial_do.png")


# ------------------------------------------------------------------ 13-5 boss battle
BOSS_X = [136, 164, 206]      # minions left, boss rightmost (UI_SPEC 13-5 proposal)


def boss_world(clash=False):
    """Placeholder: the boss = moss goblin x2 (no boss art yet). Returns (720x420 image, boss head uiY)."""
    bg = os.path.join(TMPB, "forest_bg.png")
    world(["goblin"])  # makes sure forest_bg exists
    w = Image.open(bg).convert("RGBA").crop((0, 0, 240, 140))
    hero = frame0("Characters/heroine.aseprite", "stance")
    gob = frame0("Enemies/moss_goblin.aseprite", "stance")
    boss = gob.resize((gob.width * 2, gob.height * 2), Image.NEAREST)
    if clash:
        w.alpha_composite(hero, (108 - hero.width // 2, 116 - hero.height))
        bx = 132
    else:
        w.alpha_composite(hero, (72 - hero.width // 2, 116 - hero.height))
        for x in BOSS_X[:2]:
            w.alpha_composite(gob, (x - gob.width // 2, 116 - gob.height))
        bx = BOSS_X[2]
    w.alpha_composite(boss, (bx - boss.width // 2, 116 - boss.height))
    top = boss.getbbox()[1]
    head_wy = 116 - boss.height + top          # image y (top-down) of the boss's first opaque row
    head_ui = head_wy * 3
    return w.resize((720, 420), Image.NEAREST), 240 + bx * 3, head_ui


def boss_panel(cv, name, title, hp, mx, lag=None):
    cv.nine("ui_dialog", 324, 6, 408, 46, 6, 6, 6, 6)
    cv.paste(M.spr("ui_enemy_mark/m3"), 336, 13)
    cv.text(352, 12, 140, 14, name, 12, C("n"), fx="shadow")
    nw = int(cv.f[12].getlength(name))
    cv.text(352 + nw + 8, 15, 140, 10, title, 8, C("6"), fx="shadow")
    cv.text(620, 13, 100, 12, f"{hp}/{mx}", 10, C("7"), "r", fx="shadow")
    cv.nine("ui_boss_bar/frame", 336, 30, 384, 16, 2, 2, 2, 2)
    if lag and lag > hp:
        lw = 380 * lag // mx
        cv.paste(M.spr("ui_boss_bar/fill_lag").crop((2, 2, 14, 14)).resize((lw, 12), Image.NEAREST), 338, 32)
    if hp > 0:
        fw = max(1, 380 * hp // mx)
        cv.paste(M.spr("ui_boss_bar/fill").crop((2, 2, 14, 14)).resize((fw, 12), Image.NEAREST), 338, 32)


def clash_panel_at(cv, seq, done, y0=96, t_left=2.4, t_max=3.0, title="패링! 경합"):
    """4-5 clash panel with a vertical offset (13-5: boss fights use y0 = 64)."""
    n = len(seq)
    KW = 44 * n - 4
    PW = KW + 24
    px_ = 600 - PW // 2
    kx = 600 - KW // 2
    dy = y0 - 96
    cv.panel(px_, 96 + dy, PW, 88)
    cv.text(px_ + 12, 102 + dy, 120, 14, title, 12, C("B"), fx="outline")
    cv.text(px_ + PW - 52, 103 + dy, 40, 12, f"{t_left:.1f}", 10, C("l") if t_left < 1 else C("7"), "r", fx="shadow")
    for j, L in enumerate(seq):
        x = kx + 44 * j
        if j < done:
            cv.paste(M.spr(f"ui_key/{L}_done"), x, 122 + dy)
        elif j == done:
            cv.paste(M.spr(f"ui_key/{L}"), x, 120 + dy)
            cv.paste(M.spr("ui_key/focus"), x, 120 + dy)
        else:
            cv.paste(M.spr(f"ui_key/{L}"), x, 122 + dy)
    r = t_left / t_max
    fill = "fill" if r > 0.5 else "fill_warn" if r >= 0.25 else "fill_danger"
    cv.bar(kx, 168 + dy, KW, t_left, t_max, fill, key="ui_timer_bar")


def mock_boss():
    # A: Plan — boss panel on top, target = left minion (enemy box shows it), boss has mark + no mini bar
    cv = M.Canvas()
    img, bcx, bhead = boss_world()
    cv.paste(img, 240, 0)
    cv.nine("ui_frame", 240, 0, 720, 420, 4, 4, 4, 4)
    cv.panel(248, 8, 64, 24)
    cv.text(248, 13, 64, 14, "턴 2", 12, C("7"), "c", fx="shadow")
    M.draw_inventory(cv, ["slash", "hone", "guard", "parry", "chain_thrust", "potion"])
    M.draw_portrait(cv, 40, 40, 0, [])
    M.draw_deck(cv, 6, 0)
    M.draw_slots(cv, ["slash", None, None], ["filled", "ready", "ready"],
                 [("sword", "8", C("7"), ["피해 6+2"]), None, None], totals=(8, 0))
    lay = enemy_layout(2, ["goblin", "goblin"])
    for e, x in zip(lay, BOSS_X[:2]):          # move overlays to the boss-fight x positions
        cx = 240 + x * 3
        e.update(cx=cx, bar=(cx - 18, e["bar"][1], 36, 5), mark=(cx - 32, e["mark"][1]), arrow=(cx - 6, e["arrow"][1]))
    draw_enemy_overlays(cv, lay, [(14, 14), (10, 14)], target=0)
    cv.paste(M.spr("ui_enemy_mark/m3"), bcx - 6, bhead - 14)            # boss: mark only, no mini bar
    cv.paste(M.spr("ui_target/hover"), bcx - 6, bhead - 26)
    boss_panel(cv, "녹슨 이빨", "숲 고블린 우두머리", 46, 60, lag=52)
    draw_enemy_box(cv, "투석 고블린", 14, 14, "m1")
    M.finish(cv, "battle_boss_plan.png")
    # B: ParryClash with 5 keys, panel raised to y 64 so a tall boss head stays clear
    cv = M.Canvas()
    img, bcx, bhead = boss_world(clash=True)
    cv.paste(img, 240, 0)
    cv.nine("ui_frame", 240, 0, 720, 420, 4, 4, 4, 4)
    cv.panel(248, 8, 64, 24)
    cv.text(248, 13, 64, 14, "턴 2", 12, C("7"), "c", fx="shadow")
    M.draw_inventory(cv, ["hone", "guard", "potion"], locked=True)
    M.draw_portrait(cv, 40, 40, 0, [])
    M.draw_deck(cv, 6, 0)
    M.draw_slots(cv, ["slash", "guard", "parry"], ["filled", "filled", "target"],
                 [("sword", "8", C("7"), ["피해 6+2"]), ("block", "5", C("e"), ["받는 피해 −5"]),
                  ("parry", "패링", C("B"), ["노리면 경합"])], "disabled", totals=(8, 5))
    boss_panel(cv, "녹슨 이빨", "숲 고블린 우두머리", 46, 60)
    clash_panel_at(cv, ["w", "d", "s", "a", "w"], 2, y0=64, t_left=2.1, t_max=3.4)
    cv.fill(bcx - 1, bhead, 3, 1, C("m"))    # debug tick: boss head line (mockup only)
    M.finish(cv, "battle_boss_clash5.png")
    print("boss head uiY:", bhead)


# ------------------------------------------------------------------ 14-4 habit preview (Plan)
def habit_tag(cv, slot, marks, text="다시 노림"):
    sx = 252 + 168 * slot
    tw = int(cv.f[8].getlength(text))
    w = 4 + 14 * len(marks) + 2 + tw + 6
    x = sx + 42 - w // 2
    cv.panel(x, 400, w, 16)
    for i, m in enumerate(marks):
        cv.paste(M.spr(f"ui_enemy_mark/{m}"), x + 4 + 14 * i, 402)
    cv.text(x + 4 + 14 * len(marks) + 2, 403, tw + 2, 10, text, 8, C("m"), fx="shadow")
    return (x, 400, w, 16)


def mock_habit():
    kinds = ["goblin"]
    lay = enemy_layout(1, kinds)
    # A: Plan turn 2 — goblin will hit slot 3 again; slot 3 already holds a card
    cv = M.Canvas()
    base_battle(cv, kinds, ["slash", "chain_thrust", "slash"], ["filled", "filled", "filled"],
                [("sword", "8", C("7"), ["+2"]), ("sword", "4", C("7"), []), ("sword", "9", C("7"), ["×1.5"])],
                totals=(21, 0), hand=["potion", "hone", "hone"])
    cv.text(248, 13, 64, 14, "", 12, C("7"))
    draw_enemy_overlays(cv, lay, [(2, 30)], target=0)
    draw_enemy_box(cv, "이끼 고블린", 2, 30, "m1")
    habit_tag(cv, 2, ["m1"])
    M.finish(cv, "battle_habit_plan.png")
    # B: mouse over the tag -> habit explained in the inventory detail box
    cv = M.Canvas()
    base_battle(cv, kinds, [None, None, None], ["ready", "ready", "ready"], [None, None, None],
                hand=["slash", "potion", "chain_thrust", "hone", "hone", "slash"])
    draw_enemy_overlays(cv, lay, [(2, 30)], target=0)
    draw_enemy_box(cv, "이끼 고블린", 2, 30, "m1")
    cv.panel(6, 228, 228, 66, key=M.T("A", "inner"))
    cv.paste(M.spr("ui_enemy_mark/m1"), 12, 233)
    cv.text(28, 232, 200, 14, "이끼 고블린의 버릇", 12, C("7"), fx="shadow")
    cv.lines(12, 248, 216, 13, ["지난 턴에 맞은 칸을", "다음 턴에 그대로 노린다."], 10, C("7"), fx="shadow")
    cv.text(12, 275, 216, 12, "→ 3번 칸(마무리)", 10, C("m"), fx="shadow")
    x, y, w, h = habit_tag(cv, 2, ["m1"])
    cv.nine("ui_focus", x - 2, y - 2, w + 4, h + 4, 6, 6, 6, 6) if False else None
    M.finish(cv, "battle_habit_hover.png")


# ------------------------------------------------------------------ 15-3 chapter-2 enemies (sling / stander)
def habit_tag2(cv, slot, marks, text, noparry=False):
    sx = 252 + 168 * slot
    tw = int(cv.f[8].getlength(text))
    w = 4 + 14 * len(marks) + 2 + tw + (2 + 16 if noparry else 0) + 6
    x = sx + 42 - w // 2
    cv.panel(x, 400, w, 16)
    for i, m in enumerate(marks):
        cv.paste(M.spr(f"ui_enemy_mark/{m}"), x + 4 + 14 * i, 402)
    tx = x + 4 + 14 * len(marks) + 2
    cv.text(tx, 403, tw + 2, 10, text, 8, C("m"), fx="shadow")
    if noparry:
        cv.icon("noparry", tx + tw + 2, 400)
    return (x, 400, w, 16)


def enemy_detail(cv, mark, name, intro, habit):
    cv.panel(6, 228, 228, 66, key=M.T("A", "inner"))
    cv.paste(M.spr(f"ui_enemy_mark/{mark}"), 12, 233)
    cv.text(28, 232, 200, 14, name, 12, C("7"), fx="shadow")
    cv.lines(12, 248, 216, 13, intro, 10, C("6"), fx="shadow")
    cv.text(12, 275, 216, 12, habit, 10, C("m"), fx="shadow")


def mock_sling():
    kinds = ["goblin", "goblin"]
    lay = enemy_layout(2, kinds)
    cv = M.Canvas()
    base_battle(cv, kinds, ["parry", "hone", "slash"], ["filled", "filled", "filled"],
                [("parry", "튕겨냄", C("B"), ["성공: 반사 7", "실패: 7 맞음"]), ("hone", "강화", C("h"), ["→ ③ 강화"]),
                 ("sword", "9", C("7"), ["×1.5"])], totals=(9, 0), hand=["guard", "potion", "slash"])
    draw_enemy_overlays(cv, lay, [(10, 10), (30, 30)], target=1, hover=0)
    draw_enemy_box(cv, "이끼 고블린", 30, 30, "m2")
    habit_tag2(cv, 0, ["m1"], "늘 노림")
    habit_tag2(cv, 2, ["m2"], "다시 노림")
    enemy_detail(cv, "m1", "투석 고블린", ["덩굴 감은 돌을 던진다.", "눈에 알아보는 빛이 없다."],
                 "늘 1칸을 노린다 · 먼저 던진다")
    # stander-style "won't attack" badge on the right enemy (illustration of 15-3, same mock)
    e = lay[1]
    bx, by, bw, bh = e["bar"]
    cv.text(bx + bw + 4, by - 3, 40, 10, "", 8, C("5"))
    M.finish(cv, "battle_sling.png")
    # B: ranged parry clash (3 keys, shorter) on the sling's stone
    cv = M.Canvas()
    base_battle(cv, kinds, ["parry", "hone", "slash"], ["target", "filled", "filled"],
                [("parry", "튕겨냄", C("B"), ["성공: 반사 7", "실패: 7 맞음"]), ("hone", "강화", C("h"), ["→ ③ 강화"]),
                 ("sword", "9", C("7"), ["×1.5"])], "disabled", totals=(9, 0), hand=["guard", "potion", "slash"])
    draw_enemy_box(cv, "투석 고블린", 10, 10, "m1")
    cv.paste(M.spr("ui_enemy_mark/m1"), 252 + 36, 418)
    clash_panel_at(cv, ["a", "w", "d"], 1, y0=96, t_left=1.4, t_max=2.0, title="튕겨내기! 경합")
    M.finish(cv, "battle_sling_clash.png")


# ------------------------------------------------------------------ 15-5 boss A+B, multi-stone clash, slow-mo bands
def boss_world2(minions, boss_hp_ratio=1.0):
    """forest + heroine + minions at BOSS_X[:2] + boss (goblin x2) at BOSS_X[2]."""
    world(["goblin"])
    w = Image.open(os.path.join(TMPB, "forest_bg.png")).convert("RGBA").crop((0, 0, 240, 140))
    hero = frame0("Characters/heroine.aseprite", "stance")
    gob = frame0("Enemies/moss_goblin.aseprite", "stance")
    boss = gob.resize((gob.width * 2, gob.height * 2), Image.NEAREST)
    w.alpha_composite(hero, (72 - hero.width // 2, 116 - hero.height))
    for x in BOSS_X[:minions]:
        w.alpha_composite(gob, (x - gob.width // 2, 116 - gob.height))
    w.alpha_composite(boss, (BOSS_X[2] - boss.width // 2, 116 - boss.height))
    top = boss.getbbox()[1]
    return w.resize((720, 420), Image.NEAREST), 240 + BOSS_X[2] * 3, (116 - boss.height + top) * 3


def boss_tick(cv, ratio=0.5):
    x = 338 + int(380 * ratio)
    cv.fill(x, 32, 1, 12, C("W"))
    for i, w in enumerate((5, 3, 1)):
        cv.fill(x - w // 2, 26 + i, w, 1, C("h"))


def gear_chip(cv, text, full=False):
    tw = int(cv.f[8].getlength(text))
    w = 2 + 16 + 2 + tw + 6
    x = 732 - w
    cv.panel(x, 54, w, 18)
    cv.icon("gear", x + 2, 55)
    cv.text(x + 20, 58, tw + 2, 10, text, 8, C("m") if full else C("h"), fx="shadow")


def slowmo_bands(cv):
    for k, a in enumerate((119, 77, 45)):          # sRGB look of Linear 0.75 / 0.55 / 0.35
        i = 8 * k
        x0, y0, x1, y1 = 240 + i, i, 960 - i, 420 - i
        cv.fill(x0, y0, x1 - x0, 8, C("0", a)); cv.fill(x0, y1 - 8, x1 - x0, 8, C("0", a))
        cv.fill(x0, y0 + 8, 8, y1 - y0 - 16, C("0", a)); cv.fill(x1 - 8, y0 + 8, 8, y1 - y0 - 16, C("0", a))


def clash_groups(cv, groups, done, y0=64, t_left=2.6, t_max=4.0, title="튕겨내기! 경합"):
    """15-5: several stones in ONE panel — keys grouped per stone (gap 8) with the thrower's mark above each group."""
    n = sum(len(g) for _, g in groups)
    gaps = 8 * (len(groups) - 1)
    KW = 44 * n - 4 + gaps
    PW = KW + 24
    px_, kx = 600 - PW // 2, 600 - KW // 2
    cv.panel(px_, y0, PW, 102)
    cv.text(px_ + 12, y0 + 6, 120, 14, title, 12, C("B"), fx="outline")
    cv.text(px_ + PW - 52, y0 + 7, 40, 12, f"{t_left:.1f}", 10, C("7"), "r", fx="shadow")
    x, j = kx, 0
    for gi, (mark, keys) in enumerate(groups):
        gw = 44 * len(keys) - 4
        cv.paste(M.spr(f"ui_enemy_mark/{mark}"), x + gw // 2 - 6, y0 + 24)
        for L in keys:
            if j < done:
                cv.paste(M.spr(f"ui_key/{L}_done"), x, y0 + 40)
            elif j == done:
                cv.paste(M.spr(f"ui_key/{L}"), x, y0 + 38); cv.paste(M.spr("ui_key/focus"), x, y0 + 38)
            else:
                cv.paste(M.spr(f"ui_key/{L}"), x, y0 + 40)
            x += 44; j += 1
        x += 8 - 0
    cv.bar(kx, y0 + 86, KW, t_left, t_max, "fill", key="ui_timer_bar")


def mock_boss_ab():
    # A: Plan above half HP — 50% tick on the boss bar, gear chip 2/3, "다음 노림" on slot 2
    cv = M.Canvas()
    img, bcx, bhead = boss_world2(2)
    cv.paste(img, 240, 0)
    cv.nine("ui_frame", 240, 0, 720, 420, 4, 4, 4, 4)
    cv.panel(248, 8, 64, 24); cv.text(248, 13, 64, 14, "턴 3", 12, C("7"), "c", fx="shadow")
    M.draw_inventory(cv, ["guard", "parry", "slash", "hone", "potion", "chain_thrust"])
    M.draw_portrait(cv, 34, 40, 0, [])
    M.draw_deck(cv, 4, 6)
    M.draw_slots(cv, [None, None, None], ["ready", "ready", "ready"], [None, None, None])
    lay = enemy_layout(2, ["goblin", "goblin"])
    for e, x in zip(lay, BOSS_X[:2]):
        cx = 240 + x * 3
        e.update(cx=cx, bar=(cx - 18, e["bar"][1], 36, 5), mark=(cx - 32, e["mark"][1]), arrow=(cx - 6, e["arrow"][1]))
    draw_enemy_overlays(cv, lay, [(10, 10), (14, 14)], target=0)
    cv.paste(M.spr("ui_enemy_mark/m3"), bcx - 6, bhead - 14)
    boss_panel(cv, "녹슨 이빨", "숲 고블린 우두머리", 41, 60, lag=46)
    boss_tick(cv, 0.5)
    gear_chip(cv, "톱니 감기 2/3")
    draw_enemy_box(cv, "투석 고블린", 10, 10, "m1")
    habit_tag2(cv, 0, ["m1"], "늘 노림")
    habit_tag2(cv, 1, ["m3"], "다음 노림")
    M.finish(cv, "battle_boss_wind.png")
    # B: after the call (two slings) — both throw at slot 1 (parry): one clash panel, 2 groups, slow-mo bands
    cv = M.Canvas()
    img, bcx, bhead = boss_world2(2)
    cv.paste(img, 240, 0)
    slowmo_bands(cv)
    cv.nine("ui_frame", 240, 0, 720, 420, 4, 4, 4, 4)
    cv.panel(248, 8, 64, 24); cv.text(248, 13, 64, 14, "턴 5", 12, C("7"), "c", fx="shadow")
    M.draw_inventory(cv, ["guard", "potion", "slash"], locked=True)
    M.draw_portrait(cv, 30, 40, 0, [])
    M.draw_deck(cv, 2, 8)
    M.draw_slots(cv, ["parry", "slash", "hone"], ["target", "filled", "filled"],
                 [("parry", "튕겨냄", C("B"), ["성공: 반사 7+7", "실패: 14 맞음"]), ("sword", "8", C("7"), []),
                  ("hone", "강화", C("h"), [])], "disabled", totals=(8, 0))
    cv.paste(M.spr("ui_enemy_mark/m1"), 252 + 36 - 7, 418)
    cv.paste(M.spr("ui_enemy_mark/m2"), 252 + 36 + 7, 418)
    boss_panel(cv, "녹슨 이빨", "숲 고블린 우두머리", 27, 60)
    clash_groups(cv, [("m1", ["a", "w", "d"]), ("m2", ["s", "w", "a"])], done=4)
    M.finish(cv, "battle_boss_stones.png")


# ------------------------------------------------------------------ 16-4 battle bag (v2.9: button beside the hand = A header, popup drops over the hand)
BAG_X, BAG_Y = 206, 4


def bag_button(cv, n, state="normal"):
    """states: normal / hover / pressed / disabled (Plan 아님·다 씀) / locked (이번 턴에 씀)."""
    x, y = BAG_X, BAG_Y
    if state == "pressed":
        cv.nine("ui_button/pressed", x, y + 2, 28, 18, 4, 4, 4, 4)
        cv.icon("bag", x + 6, y + 4)
    else:
        cv.nine("ui_button/" + ("disabled" if state == "locked" else state), x, y, 28, 20, 4, 4, 4, 6)
        cv.icon("lock" if state == "locked" else "bag", x + 6, y + 1)
    if n and state != "locked":
        cv.text(x + 12, y + 10, 14, 10, str(n), 8, C("7") if state != "disabled" else C("4"), "r", fx="outline")


def bag_popup(cv, rows, hover=0):
    n = len(rows)
    h = 36 + 40 * n          # n = 4 -> bottom 222 = hand bottom
    y0 = 26
    cv.nine("ui_panel_inventory", 8, y0, 224, h, 6, 24, 6, 6)
    cv.text(18, y0 + 5, 100, 14, "가방", 12, C("7"), fx="shadow")
    cv.text(120, y0 + 6, 104, 12, "Esc·우클릭: 닫기", 8, C("8"), "r", fx="shadow")
    for i, (layer, name, cnt, eff, ok) in enumerate(rows):
        y = y0 + 28 + 40 * i
        if i == hover:
            cv.fill(12, y, 216, 38, C("a"))
        cv.paste(M.spr(layer), 14, y + 3)
        cv.text(50, y + 5, 120, 12, name, 10, (C("B") if i == hover else C("7")) if ok else C("4"), fx="shadow")
        cv.text(176, y + 5, 48, 12, cnt, 10, C("7"), "r", fx="shadow")
        cv.text(50, y + 21, 174, 10, eff, 8, C("5") if ok else C("m"), fx="shadow")


def a_detail(cv, name, right, rcol, lines, last, lcol):
    """A 상세 상자(4-1)에 카드 대신 가방·소모품 설명."""
    cv.panel(6, 228, 228, 66, key=M.T("A", "inner"))
    cv.text(12, 232, 150, 14, name, 12, C("7"), fx="shadow")
    cv.text(162, 233, 66, 12, right, 10, rcol, "r", fx="shadow")
    for k, (t, col) in enumerate(lines[:2]):
        cv.text(12, 248 + 13 * k, 216, 12, t, 10, col, fx="shadow")
    cv.text(12, 275, 216, 12, last, 10, lcol, fx="shadow")


BATTLE_BAG = [("ui_items/salve", "약초 연고", "×2", "HP 10 회복", True),
              ("ui_items/dried_mushroom", "말린 버섯", "×4", "HP 5 회복", True),
              ("ui_items/dew_soup", "이슬갓 수프", "×1", "HP 20 회복", True),
              ("ui_items/vine_stone", "덩굴 감은 돌", "×3", "적 하나에 피해 5", True)]


def mock_bag():
    kinds = ["goblin", "goblin"]
    lay = enemy_layout(2, kinds)
    # A: Plan — [가방]을 눌러 목록이 손패 위로 내려옴, 약초 연고에 마우스 → A 상세 상자에 설명
    cv = M.Canvas()
    base_battle(cv, kinds, ["slash", None, None], ["filled", "ready", "ready"],
                [("sword", "6", C("7"), ["피해 6"]), None, None], totals=(6, 0), bag=True, hp=(28, 40))
    draw_enemy_overlays(cv, lay, [(10, 10), (30, 30)], target=1)
    draw_enemy_box(cv, "이끼 고블린", 30, 30, "m2")
    bag_button(cv, 10, "pressed")
    bag_popup(cv, BATTLE_BAG, hover=0)
    a_detail(cv, "약초 연고", "소모품", C("w"), [("HP 10 회복.", C("7")), ("“모른힐 약초꾼의 쓴 연고.”", C("6"))],
             "카드 칸 안 씀 · 한 턴에 하나", C("5"))
    M.finish(cv, "battle_bag.png")
    # B: 이번 턴에 이미 씀 → 버튼 잠김(자물쇠), 마우스를 올리면 A 상세 상자에 이유. 숫돌(필드에서 씀)은 상태 칸에
    cv = M.Canvas()
    base_battle(cv, kinds, ["slash", None, None], ["filled", "ready", "ready"],
                [("sword", "10", C("7"), ["피해 6+4"]), None, None], totals=(10, 0), bag=True, hp=(38, 40),
                statuses=[("whet", 1)])
    draw_enemy_overlays(cv, lay, [(10, 10), (30, 30)], target=1)
    draw_enemy_box(cv, "이끼 고블린", 30, 30, "m2")
    bag_button(cv, 9, "locked")
    a_detail(cv, "가방", "잠김", C("5"), [("이번 턴에 이미 하나 썼어요.", C("7")), ("다음 턴 계획 때 다시 열려요.", C("7"))],
             "소모품은 한 턴에 하나", C("5"))
    M.finish(cv, "battle_bag_locked.png")


ALL = {"multi": mock_multi, "tutorial": mock_tutorial, "boss": mock_boss, "habit": mock_habit, "sling": mock_sling, "boss_ab": mock_boss_ab, "bag": mock_bag}

if __name__ == "__main__":
    M.S = M.load_sprites()
    use_battle_theme()
    for n in (sys.argv[1:] or list(ALL)):
        ALL[n]()
