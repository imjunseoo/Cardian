"""mockup_field.py - 1920x1080 mockups for the field UI (UI_SPEC 11), drawn with the real UI sprites
over a real field build screenshot (Docs/shots, read-only; its old temporary HUD is painted over).

Run: python ArtSource/ui/src/mockup_field.py [dialog deck hud quest title pause]
"""
from __future__ import annotations

import os
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M  # noqa: E402

C = M.C
FIELD = os.path.join(M.ROOT, "Docs", "shots", "field_v041_zoom2.png")  # its old HUD sits on empty void
OLD_HUD = [(16, 14, 410, 140), (16, 990, 858, 1066)]  # screen px rects of the temporary HUD to hide


def field_bg():
    im = Image.open(FIELD).convert("RGBA")
    d = ImageDraw.Draw(im)
    for (x0, y0, x1, y1) in OLD_HUD:
        d.rectangle([x0, y0, x1, y1], fill=C("a"))
    return im


def ui_canvas():
    cv = M.Canvas()
    cv.im = Image.new("RGBA", (960, 540), (0, 0, 0, 0))
    cv.d = ImageDraw.Draw(cv.im)
    cv.d.fontmode = "1"
    return cv


def compose(cv, name, dim=None):
    base = field_bg()
    if dim is not None:  # dim the field (sRGB look of the Linear alpha in UI_SPEC 2)
        base.alpha_composite(Image.new("RGBA", base.size, C("0", dim)))
    base.alpha_composite(cv.im.resize((1920, 1080), Image.NEAREST))
    os.makedirs(M.OUTD, exist_ok=True)
    p = os.path.join(M.OUTD, name)
    base.convert("RGB").save(p)
    print("saved", p)
    for w in cv.warn:
        print("  !", w)


# ------------------------------------------------------------------ 11-1 dialogue
def placeholder_portrait(label):
    p = Image.new("RGBA", (112, 112), (0, 0, 0, 0))
    d = ImageDraw.Draw(p)
    d.ellipse([34, 16, 84, 70], fill=(132, 126, 140, 255))
    d.rectangle([16, 78, 100, 111], fill=(116, 110, 126, 255))
    d.ellipse([16, 66, 100, 112], fill=(116, 110, 126, 255))
    d.fontmode = "1"
    d.text((4, 2), label, font=M.Canvas().f[8], fill=(60, 56, 70, 255))
    return p


def draw_dialog(cv, speaker, kind, portrait, lines, choices=None, sel=0, done=True, hints=False, off=()):
    # with portrait: tall box (180,404,600,128); without (조사·나레이션): short box (180,460,600,72)
    tall = portrait is not None
    x, y, w, h = (180, 404, 600, 128) if tall else (180, 460, 600, 72)
    cv.nine("ui_dialog", x, y, w, h, 6, 6, 6, 6)
    tx = 196
    if portrait is not None:
        cv.panel(188, 410, 116, 116, dark=False)
        cv.paste(M.spr("ui_portrait_bg"), 190, 412)
        cv.paste(portrait, 190, 412)
        tx = 316
    tw = 766 - tx
    if speaker:
        nw = max(48, int(cv.f[12].getlength(speaker)) + 16)
        cv.nine(f"ui_nameplate/{kind}", tx, y - 10, nw, 18, 4, 4, 4, 4)
        cv.text(tx, y - 8, nw, 14, speaker, 12, C("7"), "c", fx="shadow")
    for i, s in enumerate(lines):
        cv.text(tx, y + 16 + 16 * i, tw, 16, s, 12, C("7"), fx="shadow")
    if done and not choices:
        cv.icon("next", 752, y + h - 26)
    if choices:
        n = len(choices)
        ph = 12 + 22 * n
        py = y - ph
        cv.panel(596, py, 184, ph)
        for i, c in enumerate(choices):
            ry = py + 6 + 22 * i
            if i == sel:
                cv.fill(602, ry, 172, 20, C("a"))
                cv.icon("pointer", 602, ry + 2)
            elif hints and i not in off:      # 13-2: number-key hint where the pointer would be
                cv.text(606, ry + 5, 8, 10, str(i + 1), 8, C("5"), "c", fx="shadow")
            col = C("4") if i in off else (C("B") if i == sel else C("7"))
            cv.text(620, ry + 3, 148, 14, c, 12, col, fx=None if i in off else "shadow")


def mock_dialog():
    riet = M.real_portrait("neutral")
    # A: NPC (모아) line with choices
    cv = ui_canvas()
    draw_dialog(cv, "모아", "npc", placeholder_portrait("NPC 112x112"),
                ["또 일등이네.", "오늘은 뭐 할 거야, 출근 도장 씨."],
                choices=["의뢰 볼게.", "그냥 들렀어.", "(나간다)"], sel=0)
    compose(cv, "field_dialog_npc_choices.png")
    # B: Riet speaking (3 lines, next mark)
    cv = ui_canvas()
    draw_dialog(cv, "리에트", "riet", riet,
                ["…고블린 세 마리.", "돌다리 쪽이면 해 지기 전에 끝나.", "다녀올게."])
    compose(cv, "field_dialog_riet.png")
    # C: inspection text (no portrait, no name)
    cv = ui_canvas()
    draw_dialog(cv, None, "npc", None,
                ["겹친 잎 세 장 문양. 길드 문장일까?"])
    compose(cv, "field_dialog_inspect.png")


# ------------------------------------------------------------------ 11-2 deck inventory
FLAVOR = {"slash": "스승의 마당에서 만 번 휘두른 형.", "chain_thrust": "던져 걸고, 당겨 날아간다.",
          "arcane_slash": "칼날을 따라 긋는 푸른 선 하나.", "hone": "다음 일격을 위한 숨 고르기.",
          "rune": "오르딘이 제일 아끼던 패.", "guard": "못 피하면, 덜 아프게.",
          "potion": "모른힐 약초꾼의 쓴맛.", "parry": "결을 읽어 흘려라. 칼이 먼저 안다."}
TYPE_KEY = {"공격": "l", "강화": "h", "방어": "q", "회복": "w"}
TYPE_ICON = [("공격", "sword"), ("강화", "rune"), ("방어", "block"), ("회복", "heart")]


def button(cv, x, y, w, h, label, state="normal", size=12):
    if state == "pressed":
        cv.nine("ui_button/pressed", x, y + 2, w, h - 2, 4, 4, 4, 4)
    else:
        cv.nine(f"ui_button/{state}", x, y, w, h, 4, 4, 4, 6)
    col = {"normal": C("7"), "hover": C("W"), "pressed": C("7"), "disabled": C("4")}[state]
    gh = 14 if size == 12 else 12
    cv.text(x, y + (h - 2 - gh) // 2 + (2 if state == "pressed" else 0), w, gh, label, size, col, "c",
            fx=None if state == "disabled" else "shadow")


def wrap(cv, s, size, width):
    words, rows, cur = s.split(" "), [], ""
    for wd in words:
        t = (cur + " " + wd).strip()
        if cv.f[size].getlength(t) <= width:
            cur = t
        else:
            rows.append(cur)
            cur = wd
    rows.append(cur)
    return rows


def draw_deck_inventory(cv, owned, deck, sel, tab=0, page=(1, 1), hover=None, dy=0, tabbed=False):
    """owned/deck: {id: count}. Coordinates = UI_SPEC 11-2 (16-1 tabbed: dy 20, no own buttons)."""
    ids = [c for c in M.CARDS if owned.get(c)]
    n_owned, n_deck = sum(owned.values()), sum(deck.values())
    # --- 보유 카드 (red header)
    cv.panel(12, 12 + dy, 588, 516 - dy, key="ui_panel_inventory")
    cv.text(22, 19 + dy, 120, 14, "보유 카드", 12, C("7"), fx="shadow")
    cv.text(440, 20 + dy, 150, 12, f"카드 {n_owned}장 · {len(ids)}종", 10, C("8"), "r", fx="shadow")
    for i, t in enumerate(["전체", "공격", "강화", "방어", "회복"]):
        button(cv, 24 + 56 * i, 42 + dy, 52, 18, t, "hover" if i == tab else "normal", size=10)
    for k, cid in enumerate(ids[:21]):
        x, y = 30 + 80 * (k % 7), 68 + dy + 120 * (k // 7)
        hl = "select" if cid == sel else ("hover" if cid == hover else None)
        M.draw_card(cv, cid, x, y, hl=hl)
        kd, ko = deck.get(cid, 0), owned[cid]
        cv.text(x, y + 100, 72, 12, f"덱 {kd} / {ko}", 10, C("B") if kd == ko else (C("7") if kd else C("3")), "c",
                fx="shadow")
    cur, tot = page
    button(cv, 262, 430 + dy, 24, 20, "◀", "disabled" if cur <= 1 else "normal", size=10)
    cv.text(290, 434 + dy, 32, 12, f"{cur} / {tot}", 10, C("5"), "c", fx="shadow")
    button(cv, 326, 430 + dy, 24, 20, "▶", "disabled" if cur >= tot else "normal", size=10)
    if tabbed:
        cv.text(24, 510, 564, 10, "좌클릭: 고르기 · 더블클릭·우클릭: 넣기/빼기 · Tab·Esc: 닫기 · I·C: 화면 바꾸기", 8, C("5"),
                fx="shadow")
    else:
        cv.text(24, 500, 564, 10, "좌클릭: 고르기 · 더블클릭·우클릭: 넣기/빼기 · Tab·Esc: 닫기", 8, C("5"), fx="shadow")
    # --- 덱 (teal header)
    cv.panel(608, 12 + dy, 340, 300 - dy, key="ui_panel_deck")
    cv.text(618, 19 + dy, 40, 14, "덱", 12, C("7"), fx="shadow")
    bad = n_deck < 10 or n_deck > 20
    cv.text(780, 19 + dy, 136, 14, f"{n_deck} / 20장", 12, C("m") if bad else C("7"), "r", fx="shadow")
    if not tabbed:
        button(cv, 664, 17, 72, 18, "소지품 I", "normal", size=10)   # 13-1
        button(cv, 922, 17, 18, 18, "×", "normal", size=10)
    counts = {t: 0 for t, _ in TYPE_ICON}
    for cid, k in deck.items():
        counts[M.CARDS[cid][2]] += k
    for i, (t, ic) in enumerate(TYPE_ICON):
        cv.icon(ic, 618 + 80 * i, 42 + dy)
        cv.text(636 + 80 * i, 44 + dy, 56, 12, f"{t} {counts[t]}", 10, C("7") if counts[t] else C("3"), fx="shadow")
    cv.fill(618, 62 + dy, 320, 1, C("3"))
    row = 0
    for cid in M.CARDS:
        k = deck.get(cid, 0)
        if not k:
            continue
        y = 68 + dy + 18 * row
        if cid == sel:
            cv.fill(616, y, 324, 18, C("o"))
        tname = M.CARDS[cid][2]
        cv.fill(618, y + 3, 4, 12, C(TYPE_KEY[tname]))
        cv.text(628, y + 3, 200, 12, M.CARDS[cid][0], 10, C("x") if cid == sel else C("7"), fx="shadow")
        cv.text(852, y + 3, 40, 12, f"×{k}", 10, C("7"), "r", fx="shadow")
        button(cv, 902, y + 1, 16, 16, "−", "normal", size=10)
        row += 1
    # --- 상세 (blue frame)
    cv.panel(608, 320, 340, 208, key="ui_panel_portrait")
    if sel:
        name, kind, tname, desc, bonus, icon, long, bonus_long = M.CARDS[sel]
        M.draw_card(cv, sel, 620, 332)
        cv.text(704, 332, 232, 14, name, 12, C("7"), fx="shadow")
        cv.text(704, 350, 120, 12, tname, 10, C(M.TYPE_COL[tname][0]), fx="shadow")
        cv.text(816, 350, 120, 12, f"보유 {owned[sel]} · 덱 {deck.get(sel, 0)}", 10, C("5"), "r", fx="shadow")
        cv.lines(704, 368, 232, 13, wrap(cv, long, 10, 232)[:2], 10, C("7"), fx="shadow")
        if bonus_long:
            cv.text(704, 396, 232, 12, bonus_long, 10, C("5"), fx="shadow")
        cv.fill(704, 414, 232, 1, C("3"))
        cv.text(704, 420, 232, 12, "“" + FLAVOR[sel] + "”", 10, C("6"), fx="shadow")
        can_add = deck.get(sel, 0) < owned[sel] and n_deck < 20
        can_rem = deck.get(sel, 0) > 0
        button(cv, 620, 490, 154, 26, "덱에 넣기", "hover" if can_add else "disabled")
        button(cv, 782, 490, 154, 26, "덱에서 빼기", "normal" if can_rem else "disabled")


def deck_warning(cv, n_deck):
    cv.nine("ui_dialog", 330, 200, 300, 136, 6, 6, 6, 6)
    cv.text(330, 216, 300, 14, "덱이 10장보다 적어요", 12, C("m"), "c", fx="shadow")
    cv.text(330, 240, 300, 12, f"지금 {n_deck}장이에요.", 10, C("7"), "c", fx="shadow")
    cv.text(330, 254, 300, 12, f"{10 - n_deck}장 더 넣어야 출발할 수 있어요.", 10, C("7"), "c", fx="shadow")
    button(cv, 344, 292, 132, 26, "계속 고치기", "hover")
    button(cv, 484, 292, 132, 26, "처음대로", "normal")


OWNED = {"slash": 4, "chain_thrust": 2, "arcane_slash": 1, "hone": 2, "guard": 2, "potion": 2, "parry": 2}
DECK = {"slash": 3, "chain_thrust": 2, "arcane_slash": 1, "hone": 2, "guard": 1, "potion": 1, "parry": 2}


def mock_deck():
    cv = ui_canvas()
    draw_deck_inventory(cv, OWNED, DECK, sel="chain_thrust", hover="guard")
    compose(cv, "field_deck_inventory.png", dim=150)
    cv = ui_canvas()
    small = {"slash": 2, "chain_thrust": 2, "hone": 1, "parry": 2, "guard": 1}
    draw_deck_inventory(cv, OWNED, small, sel="slash")
    cv.fill(0, 0, 960, 540, C("0", 110))
    deck_warning(cv, sum(small.values()))
    compose(cv, "field_deck_warning.png", dim=150)


# ------------------------------------------------------------------ 11-3 field HUD
MINI_CROP = {"riet": (60, 46)}  # 40x40 crop of the 112 portrait (eye centred + mouth), UI_SPEC v1.9


def draw_hud(cv, hp=34, hpmax=40, coin=120, blanks=1, quest=("이끼 고블린 퇴치", 1, 3), help_line=True,
             tag="neutral"):
    cv.panel(6, 6, 176, 56)
    cv.panel(10, 10, 44, 44, dark=False)
    bg = M.spr("ui_portrait_bg")
    cx, cy = MINI_CROP["riet"]
    cv.paste(bg.crop((cx, cy, cx + 40, cy + 40)), 12, 12)
    p = M.real_portrait(tag)
    if p is not None:
        cv.paste(p.crop((cx, cy, cx + 40, cy + 40)), 12, 12)
    cv.text(58, 10, 64, 14, "리에트", 12, C("7"), fx="shadow")
    cv.text(124, 11, 52, 12, f"{hp}/{hpmax}", 10, C("m") if hp <= hpmax * 0.3 else C("7"), "r", fx="shadow")
    cv.bar(58, 28, 118, hp, hpmax, "fill")
    cv.icon("coin", 58, 40)
    cv.text(76, 42, 40, 12, f"{coin}닢", 10, C("7"), fx="shadow")
    cv.icon("blank", 118, 40)
    cv.text(136, 42, 36, 12, f"{blanks}", 10, C("7"), fx="shadow")
    if quest:
        title, k, n = quest
        txt = f"{title} {k}/{n}" if k < n else "길드에 보고하기"
        tw = int(cv.f[10].getlength(txt))
        w = 26 + tw + 10
        x = 954 - w
        cv.panel(x, 6, w, 24)
        cv.icon("quest", x + 6, 10)
        cv.text(x + 26, 12, tw + 2, 12, txt, 10, C("7") if k < n else C("w"), fx="shadow")
    if help_line:
        cv.text(8, 524, 600, 10, "우클릭: 이동 · 좌클릭: 말 걸기·조사 · Tab: 덱 · Esc: 메뉴 · 휠: 확대", 8, C("6"),
                fx="outline")


def mock_hud():
    cv = ui_canvas()
    draw_hud(cv)
    cv.icon("look", 375, 270)          # over the stone pillar (hovered)
    compose(cv, "field_hud.png")


# ------------------------------------------------------------------ 11-4 quest sheet + banners
def draw_quest(cv, accepted=False):
    cv.nine("ui_paper", 290, 96, 380, 240, 6, 6, 6, 6)
    cv.text(306, 106, 80, 10, "의뢰서", 8, C("v"))
    cv.text(306, 120, 200, 12, "시작의 숲", 10, C("i"))
    cv.text(306, 136, 348, 14, "이끼 고블린 목격(3)", 12, C("k"))
    cv.fill(306, 156, 348, 1, C("t"))
    body = ["숲 초입 돌다리 부근에서 이끼 고블린 셋.", "길을 막고 나무꾼을 위협함. 퇴치 바람.", "덧쓰인 것이니 가까이 가지 말 것."]
    for i, line in enumerate(body):
        cv.text(306, 164 + 14 * i, 348, 14, line, 10, C("2"))
    cv.icon("coin", 306, 216)
    cv.text(326, 218, 160, 12, "보수: 은화 30닢", 10, C("2"))
    cv.text(450, 218, 204, 12, "모른힐 지부 · 모아", 10, C("v"), "r")
    if accepted:
        cv.paste(M.spr("ui_stamp"), 590, 236)
        cv.text(590, 249, 40, 14, "접수", 12, C("l"), "c")
        button(cv, 424, 296, 112, 26, "확인", "hover")
    else:
        button(cv, 360, 296, 112, 26, "수락", "hover")
        button(cv, 488, 296, 112, 26, "닫기", "normal")


BANNERS = {  # kind: (icon, text colour, panel)
    "accept": ("quest", "h", "dark"), "progress": ("quest", "7", "dark"), "done": ("quest", "w", "dark"),
    "reward": ("coin", "n", "dark"), "item": ("blank", "C", "dark"), "area": (None, "7", "dialog"),
}


def banner(cv, kind, text, y=40):
    icon, col, panel = BANNERS[kind]
    tw = int(cv.f[12].getlength(text))
    w = tw + 24 + (20 if icon else 0)
    x = 480 - w // 2
    if panel == "dialog":
        cv.nine("ui_dialog", x, y, w, 28, 6, 6, 6, 6)
    else:
        cv.panel(x, y, w, 28)
    tx = x + 12
    if icon:
        cv.icon(icon, x + 10, y + 6)
        tx = x + 30
    cv.text(tx, y + 7, tw + 2, 14, text, 12, C(col), fx="shadow")


def mock_quest():
    cv = ui_canvas()
    draw_hud(cv, quest=None, help_line=False)
    draw_quest(cv, accepted=False)
    compose(cv, "field_quest_sheet.png", dim=150)
    cv = ui_canvas()
    draw_hud(cv, quest=("이끼 고블린 퇴치", 0, 3), help_line=False)
    draw_quest(cv, accepted=True)
    compose(cv, "field_quest_accepted.png", dim=150)
    # banner sheet (over the field, no dim)
    cv = ui_canvas()
    draw_hud(cv, quest=("이끼 고블린 퇴치", 3, 3), help_line=False)
    rows = [("area", "시작의 숲"), ("accept", "의뢰 수락: 이끼 고블린 퇴치"), ("progress", "이끼 고블린 퇴치 2/3"),
            ("item", "빈 패 1장을 주웠다"), ("done", "의뢰 달성! 길드에 보고하자"), ("reward", "보수 은화 30닢을 받았다")]
    for i, (k, t) in enumerate(rows):
        banner(cv, k, t, y=40 + 36 * i)
    compose(cv, "field_banners.png")


# ------------------------------------------------------------------ 11-5 title / 11-6 pause / settings
def menu_list(cv, x, y, items, sel, w=160, h=28, pitch=34, disabled=()):
    for i, t in enumerate(items):
        st = "disabled" if t in disabled else ("hover" if i == sel else "normal")
        button(cv, x, y + pitch * i, w, h, t, st)
        if i == sel:
            cv.icon("pointer", x - 20, y + pitch * i + 6)


def draw_title(cv, has_save=True, sel=0):
    cv.paste(M.spr("ui_logo"), 320, 84)
    cv.text(320, 156, 320, 12, "(부제 자리 — 스토리 세션)", 10, C("6"), "c", fx="outline")
    items = ["이어 하기", "새로 시작", "설정", "끝내기"]
    menu_list(cv, 400, 296, items, sel, disabled=() if has_save else ("이어 하기",))
    if has_save:
        cv.text(400, 266, 160, 12, "1장 출근 · 모른힐", 10, C("6"), "c", fx="outline")
    cv.text(880, 524, 72, 10, "v0.1", 8, C("5"), "r", fx="outline")


def slider(cv, x, y, w, value):
    cv.bar(x, y + 3, w, value, 100, "fill", key="ui_timer_bar")
    kx = x + 2 + round((w - 4) * value / 100) - 6
    cv.paste(M.spr("ui_knob"), kx, y)


def draw_settings(cv, focus=4, shake=True, tut_done=False):
    """UI_SPEC 13-3 (11-5 + 화면 흔들림 + 튜토리얼 다시 보기)."""
    cv.nine("ui_dialog", 300, 118, 360, 304, 6, 6, 6, 6)
    cv.text(300, 132, 360, 14, "설정", 12, C("7"), "c", fx="shadow")
    rows = [164, 194, 228, 262, 296, 330]
    names = ["배경음", "효과음", "화면", "글자 속도", "화면 흔들림", "튜토리얼"]
    for i, (y, lab) in enumerate(zip(rows, names)):
        cv.text(324, y, 80, 12, lab, 10, C("7") if i == focus else C("5"), fx="shadow")
        if i == focus:
            cv.icon("pointer", 304, y - 2)
    for i, v in enumerate([80, 100]):
        y = rows[i]
        slider(cv, 420, y - 2, 180, v)
        cv.text(608, y, 30, 12, str(v), 10, C("7"), "r", fx="shadow")
    button(cv, 420, 223, 88, 22, "전체 화면", "hover", size=10)
    button(cv, 512, 223, 88, 22, "창", "normal", size=10)
    button(cv, 420, 257, 56, 22, "느리게", "normal", size=10)
    button(cv, 480, 257, 56, 22, "보통", "hover", size=10)
    button(cv, 540, 257, 60, 22, "빠르게", "normal", size=10)
    button(cv, 420, 291, 88, 22, "켜기", "hover" if shake else "normal", size=10)
    button(cv, 512, 291, 88, 22, "끄기", "normal" if shake else "hover", size=10)
    button(cv, 420, 325, 88, 22, "다시 보기", "disabled" if tut_done else "normal", size=10)
    if tut_done:
        cv.text(512, 331, 128, 10, "다음 전투부터 다시 나와요", 8, C("w"), fx="shadow")
    cv.fill(316, 360, 328, 1, C("3"))
    button(cv, 430, 376, 100, 26, "닫기", "normal")


def draw_pause(cv, sel=0, rows=("계속", "가방·덱", "설정", "타이틀로")):
    n = len(rows)                                                    # 16 (v2.8): n rows, centred
    y = 226 - 17 * n
    cv.nine("ui_dialog", 380, y, 200, 88 + 34 * n, 6, 6, 6, 6)
    cv.text(380, y + 14, 200, 14, "일시정지", 12, C("7"), "c", fx="shadow")
    menu_list(cv, 406, y + 42, list(rows), sel, w=148)
    cv.text(380, y + 54 + 34 * n, 200, 10, "자동 저장됨 · 1장 출근", 8, C("5"), "c", fx="shadow")


def mock_title():
    cv = ui_canvas()
    draw_title(cv, has_save=True, sel=0)
    compose(cv, "field_title.png", dim=110)
    cv = ui_canvas()
    draw_title(cv, has_save=True, sel=2)
    cv.fill(0, 0, 960, 540, C("0", 120))
    draw_settings(cv)
    compose(cv, "field_settings.png", dim=110)
    cv = ui_canvas()
    draw_hud(cv, help_line=False)
    draw_settings(cv, focus=5, shake=False, tut_done=True)
    compose(cv, "field_settings_pause.png", dim=150)
    cv = ui_canvas()
    draw_hud(cv, help_line=False)
    draw_pause(cv, sel=0)
    compose(cv, "field_pause.png", dim=150)


# ------------------------------------------------------------------ 12-3 home decorating
def iso_room():
    """Placeholder room in the FIELD world grid (640x360, x3): 8x7 wood floor, two plaster walls, a few boxes.
    Real floor/wall/furniture art = dot session (CH1_PLAN 5-5)."""
    W, H = 640, 360
    im = Image.new("RGBA", (W, H), C("a"))
    d = ImageDraw.Draw(im)
    ox, oy = 320, 120

    def tile(gx, gy):
        x, y = ox + (gx - gy) * 16, oy + (gx + gy) * 8
        return [(x, y), (x + 16, y + 8), (x, y + 16), (x - 16, y + 8)]

    # walls (gx=0 side = left, gy=0 side = right), height 56
    d.polygon([(ox, oy), (ox - 7 * 16, oy + 7 * 8), (ox - 7 * 16, oy + 7 * 8 - 56), (ox, oy - 56)], fill=C("5"))
    d.polygon([(ox, oy), (ox + 8 * 16, oy + 8 * 8), (ox + 8 * 16, oy + 8 * 8 - 56), (ox, oy - 56)], fill=C("6"))
    d.line([(ox, oy - 56), (ox, oy)], fill=C("4"))
    for gx in range(8):
        for gy in range(7):
            d.polygon(tile(gx, gy), fill=C("j" if (gx + gy) % 2 else "i"))
    return im, tile


def box(d, pts_base, h, top, left, right):
    (x0, y0), (x1, y1), (x2, y2), (x3, y3) = pts_base
    up = lambda p: (p[0], p[1] - h)
    d.polygon([pts_base[3], pts_base[2], up(pts_base[2]), up(pts_base[3])], fill=C(left))
    d.polygon([pts_base[2], pts_base[1], up(pts_base[1]), up(pts_base[2])], fill=C(right))
    d.polygon([up(p) for p in pts_base], fill=C(top))


ITEMS = [("침대", 1, "i"), ("탁자", 1, "j"), ("의자", 1, "j"), ("궤짝", 1, "g"), ("선반", 1, "i"),
         ("깔개", 1, "9"), ("작은 깔개", 0, "8"), ("화분", 0, "q")]


def thumb(colour):
    """Placeholder 32x28 thumbnail: a little iso box (real thumbnails = the furniture art at 1:1)."""
    t = Image.new("RGBA", (32, 28), (0, 0, 0, 0))
    d = ImageDraw.Draw(t)
    base = [(16, 12), (28, 18), (16, 24), (4, 18)]
    box(d, base, 10, colour, "1", "3")
    return t


def mock_home():
    room, tile = iso_room()
    d = ImageDraw.Draw(room)
    # furniture already placed (placeholders)
    box(d, [((tile(1, 1)[0][0] + tile(1, 2)[0][0]) // 2, tile(1, 1)[0][1])] + tile(1, 2)[1:2] + tile(1, 2)[2:3] + [tile(1, 1)[3]], 10, "e", "c", "d")
    box(d, tile(4, 1), 12, "j", "i", "v")
    box(d, tile(5, 4), 8, "h", "g", "i")
    # cursor: carrying the table over (3,4) ok, and a bad tile at (5,4)
    cur = M.spr("ui_iso_cursor/ok")
    bad = M.spr("ui_iso_cursor/bad")
    for (gx, gy, c) in ((3, 4, cur), (5, 4, bad)):
        x, y = tile(gx, gy)[0]
        room.alpha_composite(c, (x - 16, y))
    world = room.resize((1920, 1080), Image.NEAREST)

    cv = ui_canvas()
    draw_hud(cv, quest=("목격 지점: 벌목 자리", 1, 3), help_line=False)
    cv.nine("ui_dialog", 330, 52, 300, 40, 6, 6, 6, 6)
    cv.text(330, 57, 300, 14, "집 꾸미기", 12, C("7"), "c", fx="shadow")
    cv.text(330, 75, 300, 10, "좌클릭: 놓기·집기 · R: 돌리기 · 우클릭: 넣기 · F: 끝내기", 8, C("6"), "c", fx="shadow")
    cv.nine("ui_dialog", 120, 448, 720, 84, 6, 6, 6, 6)
    for i, t in enumerate(["가구", "바닥", "벽"]):
        button(cv, 132, 458 + 22 * i, 52, 20, t, "hover" if i == 0 else "normal", size=10)
    for i, (name, n, col) in enumerate(ITEMS):
        x, y = 196 + 52 * i, 458
        st = "select" if i == 1 else ("hover" if i == 3 else ("empty" if n == 0 else "normal"))
        cv.nine(f"ui_cell/{st}", x, y, 48, 48, 4, 4, 4, 4)
        th = thumb(col)
        if n == 0:
            th.putalpha(th.getchannel("A").point(lambda a: a * 2 // 5))
        cv.paste(th, x + 8, y + 8)
        cv.text(x + 26, y + 36, 18, 10, f"×{n}", 8, C("7") if n else C("3"), "r", fx="shadow")
    # hovered name tip
    cv.panel(196 + 52 * 3 - 20, 424, 88, 20)
    cv.text(196 + 52 * 3 - 20, 428, 88, 12, "궤짝", 10, C("7"), "c", fx="shadow")
    button(cv, 724, 458, 104, 26, "끝내기", "normal")
    cv.text(724, 488, 104, 10, "F 키", 8, C("5"), "c", fx="shadow")
    button(cv, 724, 502, 24, 20, "◀", "disabled", size=10)
    cv.text(752, 506, 48, 12, "1 / 1", 10, C("5"), "c", fx="shadow")
    button(cv, 804, 502, 24, 20, "▶", "disabled", size=10)
    base = world.copy()
    base.alpha_composite(cv.im.resize((1920, 1080), Image.NEAREST))
    p = os.path.join(M.OUTD, "field_home_decorate.png")
    base.convert("RGB").save(p)
    print("saved", p)
    for w in cv.warn:
        print("  !", w)


# ------------------------------------------------------------------ 12-4 shop
def card_thumb(cid):
    """36x36 centre crop of the card illustration, 1:1 (no scaling)."""
    art = M.card_art(cid)
    return art.crop((14, 6, 50, 42))


def draw_shop(cv, title, coins, items, sel=0, page=(1, 1), msg=None):
    cv.nine("ui_dialog", 180, 60, 600, 420, 6, 6, 6, 6)
    cv.text(196, 74, 360, 14, title, 12, C("7"), fx="shadow")
    ctw = int(cv.f[12].getlength(f"{coins}닢"))
    cv.icon("coin", 764 - ctw - 20, 72)
    cv.text(764 - ctw - 2, 74, ctw + 2, 14, f"{coins}닢", 12, C("7"), "r", fx="shadow")
    cv.fill(196, 94, 568, 1, C("3"))
    for i, it in enumerate(items[:6]):
        y = 100 + 50 * i
        name, desc, price, owned, thumb = it
        if i == sel:
            cv.fill(192, y, 576, 48, C("a"))
        cv.nine("ui_cell/normal", 196, y + 4, 40, 40, 4, 4, 4, 4)
        if thumb is not None:
            cv.paste(thumb, 196 + (40 - thumb.width) // 2, y + 4 + (40 - thumb.height) // 2)
        cv.text(244, y + 6, 300, 14, name, 12, C("7"), fx="shadow")
        cv.text(244, y + 24, 330, 12, desc, 10, C("5"), fx="shadow")
        cv.icon("coin", 588, y + 6)
        rich = coins >= price
        cv.text(606, y + 8, 50, 12, f"{price}닢", 10, C("7") if rich else C("m"), fx="shadow")
        cv.text(588, y + 28, 80, 10, f"가진 수 {owned}", 8, C("5"), fx="shadow")
        button(cv, 680, y + 10, 84, 26, "사기", ("hover" if i == sel else "normal") if rich else "disabled")
    if msg:
        txt, col = msg
        cv.text(196, 412, 400, 12, txt, 10, C(col), fx="shadow")
    cur, tot = page
    button(cv, 196, 440, 24, 20, "◀", "disabled" if cur <= 1 else "normal", size=10)
    cv.text(224, 444, 40, 12, f"{cur} / {tot}", 10, C("5"), "c", fx="shadow")
    button(cv, 268, 440, 24, 20, "▶", "disabled" if cur >= tot else "normal", size=10)
    button(cv, 664, 440, 100, 26, "닫기", "normal")


def mock_shop():
    cards = [("응급약", "HP 6 회복. 2번 칸이면 +3 더.", 15, 1, card_thumb("potion")),
             ("막기", "받는 피해 −5. 3번 칸이면 −8.", 15, 2, card_thumb("guard"))]
    cv = ui_canvas()
    draw_hud(cv, coin=34, quest=("목격 지점: 벌목 자리", 1, 3), help_line=False)
    draw_shop(cv, "미나의 여관 — 카드", 34, cards, sel=0, msg=("응급약 1장을 샀다. 덱 인벤토리에서 넣을 수 있어요.", "w"))
    compose(cv, "field_shop_cards.png", dim=150)
    furn = [(n, d, p, o, thumb(c)) for (n, d, p, o, c) in [
        ("선반", "벽에 붙이는 작은 선반. 1칸.", 20, 0, "i"), ("책상", "넓은 책상. 2×1칸.", 35, 0, "j"),
        ("난로", "무쇠 난로. 1칸.", 40, 0, "1"), ("화분", "모른힐 들꽃 화분. 1칸.", 10, 1, "q"),
        ("등잔", "밤에 켜 두는 등잔. 1칸.", 15, 0, "h"), ("깔개", "붉은 천 깔개. 2×2칸, 밟고 지나감.", 25, 0, "9")]]
    cv = ui_canvas()
    draw_hud(cv, coin=34, quest=("목격 지점: 벌목 자리", 1, 3), help_line=False)
    draw_shop(cv, "광장 노점 — 가구·바닥·벽", 34, furn, sel=2, page=(1, 2), msg=("은화가 모자라요.", "m"))
    compose(cv, "field_shop_furniture.png", dim=150)


# ------------------------------------------------------------------ 12-5 side quest lines
def draw_quest_lines(cv, main, sides):
    """main: (text, done) ; sides: [(text, done)] (max 2). Right-aligned stack under the HUD top-right."""
    y = 6
    for j, (txt, done) in enumerate([main] + sides):
        size = 10
        tw = int(cv.f[size].getlength(txt))
        if j == 0:
            w, h, icon, col = 26 + tw + 10, 24, "quest", ("w" if done else "7")
            x = 954 - w
            cv.panel(x, y, w, h)
            cv.icon(icon, x + 6, y + 4)
            cv.text(x + 26, y + 6, tw + 2, 12, txt, size, C(col), fx="shadow")
            y += h + 2
        else:
            w, h, icon, col = 22 + tw + 8, 20, "side", ("w" if done else "6")
            x = 954 - w
            cv.panel(x, y, w, h)
            cv.icon(icon, x + 4, y + 2)
            cv.text(x + 22, y + 4, tw + 2, 12, txt, size, C(col), fx="shadow")
            y += h + 2


def mock_sidequests():
    cv = ui_canvas()
    draw_hud(cv, quest=None, help_line=False)
    draw_quest_lines(cv, ("목격 지점: 벌목 자리 1/3", False),
                     [("토르벤의 연장 상자 0/1", False), ("미나에게 버섯 전하기", True)])
    compose(cv, "field_side_quests.png")


# ------------------------------------------------------------------ 12-6 dream
def mock_dream():
    cv = ui_canvas()
    cv.fill(0, 0, 960, 540, C("0"))
    lines = [("흰 안개 속에 문이 하나 서 있다.", "6", 255), ("문 너머에서 누가 이름을 부른다.", "6", 255),
             ("“……세 장을, 지켜라.”", "C", 255), ("손을 뻗자 종이처럼 얇은 패가 바스러진다.", "6", 150)]
    n = len(lines)
    top = 270 - (n * 24) // 2
    for i, (t, col, a) in enumerate(lines):
        cv.text(160, top + 24 * i, 640, 14, t, 12, C(col, a), "c")
    cv.text(400, 470, 160, 10, "클릭·Space", 8, C("4"), "c")
    cv.icon("next", 472, 484)
    base = Image.new("RGBA", (1920, 1080), C("0"))
    base.alpha_composite(cv.im.resize((1920, 1080), Image.NEAREST))
    p = os.path.join(M.OUTD, "field_dream.png")
    base.convert("RGB").save(p)
    print("saved", p)


# ------------------------------------------------------------------ 13-1 items (소지품, I)
ITEMS = [  # (layer, name, count, unit, desc, new) — texts: Docs/STORY/04_ch1_script.md
    ("blank_card", "빈 패", 3, "장", "아무것도 새겨지지 않은 차가운 패.", False),
    ("dowin_bullet", "부싯돌 각인탄", 1, "", "도윈의 한 발. 필요할 때 돌려준다.", False),
    ("dew_mushroom", "이슬갓", 2, "송이", "갓 끝에 이슬이 맺힌 숲 버섯.", False),
    ("torben_box", "연장 상자", 1, "", "토르벤 것. 뚜껑의 이름 하나가 흐리다.", True),
]


def draw_items(cv, items, hover=None, page=(1, 1)):
    """UI_SPEC 13-1."""
    cv.nine("ui_dialog", 240, 84, 480, 372, 6, 6, 6, 6)
    cv.text(256, 98, 120, 14, "소지품", 12, C("7"), fx="shadow")
    button(cv, 610, 96, 64, 18, "덱 Tab", "normal", size=10)
    button(cv, 684, 96, 18, 18, "×", "normal", size=10)
    cv.fill(256, 120, 448, 1, C("3"))
    if not items:
        cv.text(240, 262, 480, 12, "아직 가진 물건이 없어요", 10, C("5"), "c", fx="shadow")
    for i, (layer, name, n, unit, desc, new) in enumerate(items[:5]):
        y = 128 + 56 * i
        if i == hover:
            cv.fill(256, y, 448, 52, C("a"))
        cv.nine("ui_cell/" + ("hover" if i == hover else "normal"), 260, y + 4, 44, 44, 6, 6, 6, 6)
        cv.paste(M.spr(f"ui_items/{layer}"), 266, y + 10)
        cv.text(316, y + 9, 260, 14, name, 12, C("B") if i == hover else C("7"), fx="shadow")
        if new:
            nw = int(cv.f[12].getlength(name))
            cv.text(316 + nw + 6, y + 10, 20, 12, "새", 10, C("h"), fx="shadow")
        if unit or n > 1:
            cv.text(600, y + 10, 96, 12, f"{n}{unit}" if unit else f"×{n}", 10, C("7"), "r", fx="shadow")
        cv.text(316, y + 29, 380, 12, desc, 10, C("6"), fx="shadow")
        if i < len(items[:5]) - 1:
            cv.fill(316, y + 53, 388, 1, C("2"))
    cur, tot = page
    if tot > 1:
        cv.nine("ui_button/" + ("disabled" if cur == 1 else "normal"), 436, 414, 24, 20, 4, 4, 4, 6)
        cv.icon("page_l", 440, 416)
        cv.text(464, 418, 32, 12, f"{cur} / {tot}", 10, C("5"), "c", fx="shadow")
        cv.nine("ui_button/" + ("disabled" if cur == tot else "normal"), 500, 414, 24, 20, 4, 4, 4, 6)
        cv.icon("page_r", 504, 416)
    cv.text(256, 438, 448, 10, "I·Esc: 닫기 · Tab: 덱", 8, C("5"), fx="shadow")


def mock_items():
    cv = ui_canvas()
    draw_hud(cv, help_line=False, blanks=3)
    draw_items(cv, ITEMS, hover=1)
    compose(cv, "field_items.png", dim=150)
    cv = ui_canvas()
    draw_hud(cv, help_line=False, blanks=3)
    draw_items(cv, ITEMS + ITEMS[1:3], hover=None, page=(1, 2))
    compose(cv, "field_items_pages.png", dim=150)


# ------------------------------------------------------------------ 13-2 choices (keys)
def mock_choices():
    cv = ui_canvas()
    draw_hud(cv, help_line=False)
    draw_dialog(cv, "미렐", "npc", placeholder_portrait("NPC 112x112"),
                ["그 빈 패, 나한테 맡겨 볼래?", "새기는 건 못 해도 다듬는 건 해."],
                choices=["맡길게.", "생각해 볼게.", "빈 패를 내민다"], sel=1, hints=True, off=(2,))
    compose(cv, "field_dialog_choices_keys.png")


# ------------------------------------------------------------------ 13-4 quest board / journal / HUD overflow
BOARD_MAIN = dict(region="돌다리 너머", title="나무꾼 실종 수색",
                  body=["돌다리 너머 북쪽 벌목지.", "나무꾼 하나가 사흘째 귀가하지 않음.", "수색 바람."],
                  reward="보수: 은화 50닢", by="모른힐 지부 · 모아")
BOARD_SIDES = [  # (client, title, region, reward, state)
    ("의뢰인: 길드", "덩굴 투석 고블린 퇴치", "덩굴 골짜기", "은화 25닢", "taken"),
    ("의뢰인: 양치기 할멈", "잃어버린 양 찾기", "숲 초입 언덕", "은화 10닢 + 가구", "open"),
    ("의뢰인: 미나", "여관 지하실의 쥐", "여관 지하실", "은화 15닢 + 밥", "done"),
    ("의뢰인: 토르벤", "방앗간 각인판 닦기 보조", "모른힐 방앗간", "은화 8닢 + 가구", "open"),
]
STATE_TXT = {"open": ("눌러서 읽기", "v"), "taken": ("진행 중", "2"), "report": ("길드에 보고하기", "p"),
             "done": ("완료", "v")}


def paper_shadow(cv, x, y, w, h):
    cv.fill(x + 2, y + 2, w, h, C("0", 140))


def stamp_on(cv, x, y, word):
    cv.paste(M.spr("ui_stamp"), x, y)
    cv.text(x, y + 13, 40, 14, word, 12, C("l"), "c")


def nine_tiled(cv, key, x, y, w, h, b=6):
    """9-slice with a TILED centre (Unity Image.Type.Tiled) — the cork speckles must not stretch."""
    cv.nine(key, x, y, w, h, b, b, b, b)
    s = M.spr(key)
    tile = s.crop((b, b, s.width - b, s.height - b))
    layer = Image.new("RGBA", (w - 2 * b, h - 2 * b))
    for ty in range(0, h - 2 * b, tile.height):
        for tx in range(0, w - 2 * b, tile.width):
            layer.paste(tile, (tx, ty))
    cv.paste(layer, x + b, y + b)


def draw_board(cv, main_state="taken", hover=None, goal="흔적 찾기 1/2"):
    nine_tiled(cv, "ui_board", 174, 100, 612, 384)
    name = "모른힐 지부 게시판"
    nw = int(cv.f[12].getlength(name)) + 16
    cv.nine("ui_nameplate/npc", 480 - nw // 2, 90, nw, 18, 4, 4, 4, 4)
    cv.text(480 - nw // 2, 92, nw, 14, name, 12, C("7"), "c", fx="shadow")
    # main paper
    x, y, w, h = 194, 122, 210, 300
    paper_shadow(cv, x, y, w, h)
    cv.nine("ui_paper", x, y, w, h, 6, 6, 6, 6)
    m = BOARD_MAIN
    cv.text(x + 12, y + 12, 80, 12, "본 의뢰", 10, C("l"))
    cv.text(x + 12, y + 28, 186, 12, m["region"], 10, C("i"))
    cv.text(x + 12, y + 44, 186, 14, m["title"], 12, C("k"))
    cv.fill(x + 12, y + 64, 186, 1, C("t"))
    for i, ln in enumerate(m["body"]):
        cv.text(x + 12, y + 72 + 14 * i, 186, 14, ln, 10, C("2"))
    cv.icon("coin", x + 12, y + 124)
    cv.text(x + 32, y + 126, 166, 12, m["reward"], 10, C("2"))
    cv.text(x + 12, y + 144, 186, 12, m["by"], 10, C("v"))
    st, col = STATE_TXT[main_state]
    cv.text(x + 12, y + 272, 150, 12, goal if main_state == "taken" else st, 10, C(col))
    if main_state != "open":
        stamp_on(cv, x + 158, y + 248, "완료" if main_state == "done" else "접수")
    # side papers 2x2
    for k, (client, title, region, reward, state) in enumerate(BOARD_SIDES):
        c, r = k % 2, k // 2
        x, y, w, h = 418 + 180 * c, 122 + 152 * r, 170, 142
        if k == hover:
            y -= 2
        paper_shadow(cv, x, y, w, h + (2 if k == hover else 0))
        cv.nine("ui_paper", x, y, w, h, 6, 6, 6, 6)
        cv.text(x + 12, y + 12, 146, 10, client, 8, C("v"))
        cv.text(x + 12, y + 26, 146, 14, title, 12, C("k"))
        cv.fill(x + 12, y + 46, 146, 1, C("t"))
        cv.text(x + 12, y + 54, 146, 12, region, 10, C("i"))
        cv.icon("coin", x + 12, y + 72)
        cv.text(x + 32, y + 74, 126, 12, reward, 10, C("2"))
        st, col = STATE_TXT[state]
        cv.text(x + 12, y + 118, 110, 12, st, 10, C(col))
        if state != "open":
            stamp_on(cv, x + 118, y + 94, "완료" if state == "done" else "접수")
    cv.text(194, 458, 360, 10, "종이를 눌러 읽기 · Esc: 닫기", 8, C("6"), fx="outline")
    button(cv, 666, 450, 100, 26, "닫기", "normal")


JOURNAL = [  # (kind, title, goal, state, pinned)
    ("main", "나무꾼 실종 수색", "흔적 찾기 1/2 — 돌다리 너머", "taken", None),
    ("side", "여관 지하실의 쥐", "미나에게 알리기 — 여관", "report", False),
    ("side", "덩굴 투석 고블린 퇴치", "투석 고블린 0/2 — 덩굴 골짜기", "taken", True),
    ("side", "오래 서 있는 놈", "빈 고블린 마을로", "taken", True),
    ("side", "잃어버린 양 찾기", "양 찾기 — 숲 초입 언덕", "taken", False),
]
J_STATE = {"taken": ("진행 중", "5"), "report": ("보고하기", "w"), "done": ("완료", "4")}


def draw_journal(cv, rows, hover=None):
    cv.nine("ui_dialog", 240, 84, 480, 372, 6, 6, 6, 6)
    cv.text(256, 98, 120, 14, "의뢰 수첩", 12, C("7"), fx="shadow")
    n_on = sum(1 for r in rows if r[3] != "done")
    cv.text(536, 99, 140, 12, f"진행 {n_on} · 완료 0", 10, C("5"), "r", fx="shadow")
    button(cv, 684, 96, 18, 18, "×", "normal", size=10)
    cv.fill(256, 120, 448, 1, C("3"))
    for i, (kind, title, goal, state, pinned) in enumerate(rows[:5]):
        y = 128 + 56 * i
        if i == hover:
            cv.fill(256, y, 448, 52, C("a"))
        cv.icon("quest" if kind == "main" else "side", 264, y + 6)
        cv.text(286, y + 7, 270, 14, title, 12, C("B") if i == hover else C("7"), fx="shadow")
        st, col = J_STATE[state]
        cv.text(560, y + 8, 110, 12, st, 10, C(col), "r", fx="shadow")
        cv.text(286, y + 27, 380, 12, goal, 10, C("6"), fx="shadow")
        if kind == "side" and state != "done":
            cv.nine("ui_button/" + ("hover" if pinned else "normal"), 682, y + 16, 20, 20, 4, 4, 4, 6)
            if pinned:
                cv.icon("pin", 684, y + 17)
        if i < len(rows[:5]) - 1:
            cv.fill(264, y + 53, 440, 1, C("2"))
    cv.text(256, 438, 448, 10, "J·Esc: 닫기 · 핀: HUD에 띄울 곁가지(최대 2)", 8, C("5"), fx="shadow")


def draw_quest_overflow(cv, main, pinned, more, ready=False):
    """13-4: main + pinned sides (max 2) as in 12-5, then one small '+k · J' line."""
    draw_quest_lines(cv, main, pinned)
    y = 6 + 26 + 22 * len(pinned)
    txt = f"곁가지 {more}개 더 · J"
    tw = int(cv.f[8].getlength(txt))
    w = tw + 12
    cv.panel(954 - w, y, w, 16)
    cv.text(954 - w + 6, y + 3, tw + 2, 10, txt, 8, C("w") if ready else C("5"), fx="shadow")


def mock_board():
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_quest_lines(cv, ("흔적 찾기 1/2", False), [("투석 고블린 0/2", False)])
    draw_board(cv, hover=3)
    compose(cv, "field_board.png", dim=150)
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_quest_overflow(cv, ("흔적 찾기 1/2", False), [("투석 고블린 0/2", False), ("빈 고블린 마을로", False)],
                        2, ready=True)
    draw_journal(cv, JOURNAL, hover=1)
    compose(cv, "field_journal.png", dim=150)
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_quest_overflow(cv, ("흔적 찾기 1/2", False), [("투석 고블린 0/2", False), ("빈 고블린 마을로", False)],
                        2, ready=True)
    compose(cv, "field_hud_overflow.png")


# ------------------------------------------------------------------ 13-6 reward card / 13-7 engraving bench
def card_plus(cv, cid, x, y, rows, plus=True, hl=None):
    """Card widget with an upgraded name ('+' in B) and description rows [(text, changed_part)]."""
    base = M.CARDS[cid]
    M.CARDS["_tmp"] = ("",) + base[1:3] + ([],) + base[4:]
    M._ART_CACHE["_tmp"] = M.real_card_art(cid)
    M.draw_card(cv, "_tmp", x, y, hl=hl)
    name = base[0]
    f = cv.f[10]
    tw = f.getlength(name) + (f.getlength("+") if plus else 0)
    nx = int(x + 4 + (64 - tw) // 2)
    cv.text(nx, y + 3, int(f.getlength(name)) + 1, 12, name, 10, C("7"), check=False)
    if plus:
        cv.text(nx + int(f.getlength(name)), y + 3, 8, 12, "+", 10, C("B"), check=False)
    for i, (txt, hot) in enumerate(rows):
        cv.text(x + 5, y + 65 + 9 * i, 62, 9, txt, 8, C("2"))
        if hot:
            hx = x + 5 + int(cv.f[8].getlength(txt[: txt.rindex(hot)]))
            cv.fill(hx, y + 65 + 9 * i, int(cv.f[8].getlength(hot)) + 1, 9, C("s"))
            cv.text(hx, y + 65 + 9 * i, 20, 9, hot, 8, C("A"), check=False)


def draw_reward(cv, cid, src, deck_n=12):
    cv.nine("ui_dialog", 290, 110, 380, 284, 6, 6, 6, 6)
    cv.text(290, 124, 380, 14, "새 카드를 얻었다", 12, C("h"), "c", fx="shadow")
    cv.text(290, 142, 380, 12, src, 10, C("5"), "c", fx="shadow")
    M.draw_card(cv, cid, 314, 168, hl="select")
    name, kind, tname, desc, bonus, _, long_desc, bonus_long = M.CARDS[cid]
    cv.text(406, 168, 248, 14, name, 12, C("7"), fx="shadow")
    cv.text(406, 186, 120, 12, tname, 10, C({"공격": "m", "강화": "h", "방어": "q", "회복": "w"}[tname]), fx="shadow")
    for i, ln in enumerate(wrap(cv, long_desc, 10, 248)[:2]):
        cv.text(406, 204 + 13 * i, 248, 13, ln, 10, C("7"), fx="shadow")
    if bonus_long:
        cv.text(406, 232, 248, 12, bonus_long, 10, C("5"), fx="shadow")
    cv.fill(406, 250, 248, 1, C("3"))
    cv.text(406, 256, 248, 12, "“" + FLAVOR.get(cid, "") + "”", 10, C("6"), fx="shadow")
    cv.text(290, 288, 380, 12, f"덱에 넣을까요? (지금 덱 {deck_n} / 20장)", 10, C("7"), "c", fx="shadow")
    button(cv, 318, 312, 156, 26, "덱에 넣기", "hover")
    button(cv, 486, 312, 156, 26, "보관하기", "normal")
    cv.text(290, 352, 380, 10, "보관한 카드는 덱 인벤토리(Tab)에서 언제든 넣을 수 있어요", 8, C("5"), "c", fx="shadow")


ENGRAVE_OWNED = [("slash", 4, False), ("chain_thrust", 2, False), ("arcane_slash", 1, False), ("hone", 2, False),
                 ("rune", 1, False), ("guard", 2, True), ("potion", 2, False), ("parry", 2, False)]


def draw_engrave(cv, sel="slash", hover="chain_thrust", tokens=1, page=(1, 2)):
    cv.nine("ui_dialog", 180, 60, 600, 420, 6, 6, 6, 6)
    cv.text(196, 74, 300, 14, "미렐의 각인대", 12, C("7"), fx="shadow")
    t = f"남은 각인 {tokens}회"
    tw = int(cv.f[10].getlength(t))
    cv.icon("rune", 764 - tw - 20, 72)
    cv.text(764 - tw - 2, 75, tw + 2, 12, t, 10, C("B") if tokens else C("m"), "r", fx="shadow")
    cv.fill(196, 94, 568, 1, C("3"))
    for k, (cid, n, done) in enumerate(ENGRAVE_OWNED):
        c, r = k % 4, k // 4
        x, y = 200 + 80 * c, 104 + 128 * r
        hl = "select" if cid == sel else ("hover" if cid == hover else None)
        M.draw_card(cv, cid, x, y, hl=hl)
        if done:
            cv.fill(x, y, 72, 96, C("0", 150))
            cv.text(x, y + 100, 72, 10, "강화함", 8, C("4"), "c", fx="shadow")
        else:
            cv.text(x, y + 100, 72, 10, f"가진 수 {n}", 8, C("5"), "c", fx="shadow")
    # preview
    cv.panel(532, 104, 232, 250, dark=False)
    cv.text(548, 112, 72, 10, "지금", 8, C("5"), "c", fx="shadow")
    cv.text(676, 112, 72, 10, "새긴 뒤", 8, C("B"), "c", fx="shadow")
    M.draw_card(cv, sel, 548, 124)
    cv.icon("pointer", 640, 164)
    card_plus(cv, sel, 676, 124, [("피해 8", "8")])
    cv.text(548, 230, 200, 12, "피해 6 → 8", 10, C("7"), fx="shadow")
    cv.text(548 + int(cv.f[10].getlength("피해 6 → ")), 230, 12, 12, "8", 10, C("B"), fx="shadow")
    cv.text(548, 248, 200, 13, "적에게 피해 8.", 10, C("7"), fx="shadow")
    cv.fill(548, 300, 200, 1, C("3"))
    cv.text(548, 306, 200, 10, "카드 1장만 · 같은 카드는 한 번만", 8, C("5"), fx="shadow")
    cv.text(548, 320, 200, 10, "덱에 든 장부터 바뀌어요", 8, C("5"), fx="shadow")
    button(cv, 532, 362, 232, 28, "새기기", "hover" if tokens else "disabled")
    cur, tot = page
    cv.nine("ui_button/disabled", 196, 440, 24, 20, 4, 4, 4, 6)
    cv.icon("page_l", 200, 442)
    cv.text(224, 444, 40, 12, f"{cur} / {tot}", 10, C("5"), "c", fx="shadow")
    cv.nine("ui_button/normal", 268, 440, 24, 20, 4, 4, 4, 6)
    cv.icon("page_r", 272, 442)
    button(cv, 664, 440, 100, 26, "닫기", "normal")


def engrave_confirm(cv, name):
    cv.fill(0, 0, 960, 540, C("0", 110))
    cv.nine("ui_dialog", 330, 210, 300, 120, 6, 6, 6, 6)
    cv.text(330, 224, 300, 14, f"{name}를 새길까요?", 12, C("7"), "c", fx="shadow")
    cv.text(330, 248, 300, 12, "각인 1회를 써요. 되돌릴 수 없어요.", 10, C("m"), "c", fx="shadow")
    button(cv, 344, 278, 132, 26, "새기기", "normal")
    button(cv, 484, 278, 132, 26, "취소", "hover")


def mock_reward():
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_reward(cv, "rune", "헬다에게서")
    compose(cv, "field_reward_card.png", dim=150)


def mock_engrave():
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_engrave(cv)
    compose(cv, "field_engrave.png", dim=150)
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_engrave(cv)
    engrave_confirm(cv, "베기")
    compose(cv, "field_engrave_confirm.png", dim=150)


# ------------------------------------------------------------------ 14-1 route guide / 14-2 interact hint
BG_SCALE = 2   # field_v041_zoom2.png: 1 field px = 2 screen px (builds use 3 — dots drawn at the bg's own scale)


def guide_dots(base, pts, head):
    """World-space dots (field px sprite scaled like the background) at screen pts; dot #head is 'on'."""
    for i, (x, y) in enumerate(pts):
        d = M.spr("ui_guide_dot/" + ("on" if i == head else "off"))
        d = d.resize((d.width * BG_SCALE, d.height * BG_SCALE), Image.NEAREST)
        base.alpha_composite(d, (x - d.width // 2, y - d.height // 2))


def compose_world(cv, name, world_fn, dim=None):
    base = field_bg()
    world_fn(base)
    if dim is not None:
        base.alpha_composite(Image.new("RGBA", base.size, C("0", dim)))
    base.alpha_composite(cv.im.resize((1920, 1080), Image.NEAREST))
    p = os.path.join(M.OUTD, name)
    base.convert("RGB").save(p)
    print("saved", p)
    for w in cv.warn:
        print("  !", w)


def follow_mark(cv, main_w):
    cv.icon("pointer", 954 - main_w - 14, 10)


HELP_G = "우클릭: 이동 · 좌클릭: 말 걸기·조사 · Tab: 덱 · I: 소지품 · G: 길 안내 · Esc: 메뉴 · 휠: 확대"


def mock_guide():
    path = [(960 + 32 * i, 596 + 16 * i) for i in range(1, 8)] + [(1184 - 32 * j, 708 + 16 * j) for j in range(1, 3)]
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_quest_lines(cv, ("상자 찾기 0/1", False), [("이끼 고블린 퇴치 1/3", False)])
    tw = int(cv.f[10].getlength("상자 찾기 0/1"))
    follow_mark(cv, 26 + tw + 10)
    cv.paste(M.spr("ui_guide/target"), 559 - 8, 366 - 20)                       # goal: chest
    for (x, top) in ((383, 276), (655, 316), (543, 450)):                        # interactables in range
        cv.icon("hint", x - 8, top - 16)
    cv.text(8, 524, 600, 10, HELP_G, 8, C("6"), fx="outline")
    compose_world(cv, "field_guide.png", lambda b: guide_dots(b, path, head=3))
    # B: goal off-screen to the right -> edge arrow; dots run toward the edge
    cv = ui_canvas()
    draw_hud(cv, help_line=False, quest=None)
    draw_quest_lines(cv, ("벌목 자리로", False), [])
    tw = int(cv.f[10].getlength("벌목 자리로"))
    follow_mark(cv, 26 + tw + 10)
    cv.paste(M.spr("ui_guide/edge_e"), 920, 262)
    cv.text(856, 282, 60, 10, "벌목 자리", 8, C("C"), "r", fx="outline")
    path2 = [(960 + 32 * i, 596 + 16 * i) for i in range(1, 4)] + [(1056 + 32 * j, 644 - 16 * j) for j in range(1, 7)]
    compose_world(cv, "field_guide_edge.png", lambda b: guide_dots(b, path2, head=5))


# ------------------------------------------------------------------ 15-1 chapter card / day card
def mock_cards():
    cv = M.Canvas()   # black (0) full screen
    cv.text(0, 246, 960, 14, "2장 「빈 패」 끝", 12, C("7"), "c")
    cv.fill(440, 271, 80, 1, C("g"))
    cv.paste(M.spr("ui_enemy_mark/m1"), 474, 265)
    cv.text(0, 284, 960, 14, "3장 「붉은 나무 아래」", 12, C("h"), "c")
    cv.text(400, 470, 160, 10, "클릭·Space", 8, C("4"), "c")
    M.finish(cv, "field_chapter_card.png")
    cv = M.Canvas()
    cv.text(0, 256, 960, 14, "다음 날 아침", 12, C("6"), "c")
    cv.text(0, 276, 960, 10, "2일째", 8, C("5"), "c")
    M.finish(cv, "field_day_card.png")


# ------------------------------------------------------------------ 16 one menu, three tabs: 덱 / 가방 / 장비 (v2.8)
def menu_top(cv, tab, hp=(32, 40), coin=120, blanks=3, new=()):
    """16-0 common top bar: tabs, HP, coin, blank cards, close."""
    for i, (name, key) in enumerate([("덱", "Tab"), ("가방", "I"), ("장비", "C")]):
        x = 12 + 92 * i
        button(cv, x, 6, 88, 22, f"{name} {key}", "hover" if i == tab else "normal", size=10)
        if i in new and i != tab:
            cv.text(x + 70, 12, 14, 10, "새", 8, C("h"), fx="shadow")
    cv.icon("hp", 686, 9)
    cv.text(704, 11, 60, 12, f"{hp[0]}/{hp[1]}", 10, C("m") if hp[0] <= hp[1] * 0.3 else C("7"), fx="shadow")
    cv.icon("coin", 778, 9)
    cv.text(796, 11, 50, 12, f"{coin}닢", 10, C("7"), fx="shadow")
    cv.icon("blank", 850, 9)
    cv.text(868, 11, 40, 12, f"{blanks}장", 10, C("7"), fx="shadow")
    button(cv, 926, 6, 22, 22, "×", "normal", size=10)


def cell44(cv, x, y, state, art=None, size=44):
    cv.nine("ui_cell/" + state, x, y, size, size, 4, 4, 4, 4)
    if art:
        o = (size - 32) // 2
        cv.paste(M.spr(art), x + o, y + o)


EQ = {  # id: (layer, 종류, 이름, 효과(칸 줄), 효과(상세), 한 줄 설명) — 수치 = Docs/ITEM_STATS_DRAFT.md (11-26)
    "sword_start": ("ui_equip/sword_start", "무기", "손에 익은 한손검", "기본 장비", "기본 장비 — 바뀌는 능력치 없음.",
                    "삼 년째 같은 칼. 손에 맞는다."),
    "sword_rust": ("ui_equip/sword_rust", "무기", "톱날 한손검", "공격 +2 · 경합 −0.3초",
                   "공격 피해 +2. 경합 시간 −0.3초 (모든 경합).", "녹슨 이빨의 쇠막대를 벼렸다."),
    "coat_start": ("ui_equip/coat_start", "코트", "줄인 남색 코트", "기본 장비", "기본 장비 — 바뀌는 능력치 없음.",
                   "스승 코트를 줄였다. 소매가 삐뚤다."),
    "coat_wool": ("ui_equip/coat_wool", "코트", "양털 안감 코트", "받는 피해 −1", "받는 피해 −1 (한 대마다, 최소 1).",
                  "솜털이 털로 안을 댔다."),
    "coat_ordin": ("ui_equip/coat_ordin", "코트", "오르딘의 코트", "HP 최대 +10", "HP 최대 +10 (지금 HP도 같이 오름).",
                   "소매 끝 바느질이 삐뚤다."),
    "acc_gear": ("ui_equip/acc_gear", "장신구", "톱니 부적", "경합 시간 +0.3초", "경합 시간 +0.3초 (모든 경합).",
                 "구룩이 귀에 걸던 작은 톱니."),
    "acc_wrist": ("ui_equip/acc_wrist", "장신구", "가죽 손목띠", "막기 +2", "막기 +2.", "헬다가 젊을 때 감던 것."),
    "acc_chain_ring": ("ui_equip/acc_chain_ring", "장신구", "물레 사슬 고리", "사슬 찌르기 +1",
                       "사슬 찌르기 한 대마다 피해 +1.", "토르벤이 사슬 단검에 달아 줬다."),
    "acc_stamp": ("ui_equip/acc_stamp", "장신구", "출근 도장 부적", "싸움 은화 +20%", "싸움에서 받는 은화 +20% (올림).",
                  "모아가 도장 하나를 더 팠다."),
    # 고정(칸 없음, 16-3 고정 칸) — 상세 효과 문구는 대본 몫
    "pin_crescent": ("ui_equip/pin_crescent", "고정", "초승달 룬 핀", "결 보기 1단계", "결 보기 단계 표시 — 이야기로 단계가 오름.",
                     "앞머리 위에서 늘 빛난다."),
    "dagger_chain": ("ui_equip/dagger_chain", "고정", "사슬 단검", "사슬 카드의 바탕", "사슬 카드의 바탕 — 칸 없이 늘 지님.",
                     "(대본 몫)"),
}
FIXED = ["pin_crescent", "dagger_chain"]
OTHER = {"acc_chain_ring": "사슬 찌르기 한 대마다 피해 +1", "acc_stamp": "싸움 은화 +20%"}   # 능력치 줄에 없는 효과
STATS = [("hp", "HP 최대", "40"), ("sword", "공격 피해", "0"), ("block", "막기", "0"), ("coat", "받는 피해", "0"),
         ("time", "경합 시간", "0초")]   # 보정 0 = "0" 흐리게(5), 아니면 부호 + 값(7)


def draw_equip(cv, slots, owned, sel, sel_slot=None, diff=None, stat_hover=None, reason=None, newset=(), info=None,
               filt=0, stats=None):
    """16-3. slots: 4 ids or None (무기, 코트, 장신구 1, 장신구 2). owned: ids in grid order. sel: grid id or fixed id."""
    stats = stats or STATS
    cv.panel(12, 32, 300, 496, key="ui_panel_portrait")
    cv.panel(24, 44, 116, 116, dark=False)
    cv.paste(M.spr("ui_portrait_bg"), 26, 46)
    p = M.real_portrait("neutral")
    if p is not None:
        cv.paste(p, 26, 46)
    cv.text(152, 48, 148, 14, "리에트", 12, C("7"), fx="shadow")
    cv.text(152, 49, 148, 12, "견습 용병", 10, C("5"), "r", fx="shadow")
    for j, fid in enumerate(FIXED):                                    # fixed cells: pin, chain dagger
        y = 68 + 48 * j
        cell44(cv, 152, y, "select" if sel == fid else "fixed", EQ[fid][0])
        cv.icon("lock", 182, y + 30)
        cv.text(204, y + 2, 96, 10, "고정", 8, C("h"), fx="shadow")
        cv.text(204, y + 14, 96, 12, EQ[fid][2], 10, C("7"), fx="shadow")
        cv.text(204, y + 30, 96, 10, EQ[fid][3], 8, C("B") if j == 0 else C("6"), fx="shadow")
    kinds = ["무기", "코트", "장신구 1", "장신구 2"]
    empty_art = ["ui_equip/slot_weapon", "ui_equip/slot_coat", "ui_equip/slot_acc", "ui_equip/slot_acc"]
    for i, eid in enumerate(slots):
        y = 172 + 50 * i
        if eid is None:
            cell44(cv, 24, y, "select" if sel_slot == i else "empty", empty_art[i])
        else:
            cell44(cv, 24, y, "select" if sel_slot == i else "normal", EQ[eid][0])
        cv.text(76, y + 4, 224, 10, kinds[i], 8, C("5"), fx="shadow")
        if eid is None:
            cv.text(76, y + 16, 224, 14, "(비어 있음)", 12, C("4"))
        else:
            cv.text(76, y + 16, 224, 14, EQ[eid][2], 12, C("7"), fx="shadow")
            cv.text(76, y + 32, 224, 12, EQ[eid][3], 10, C("6") if EQ[eid][3] != "기본 장비" else C("5"), fx="shadow")
    cv.fill(24, 378, 276, 1, C("3"))
    cv.text(24, 384, 120, 14, "능력치", 12, C("7"), fx="shadow")
    for i, (ic, name, val) in enumerate(stats):
        y = 404 + 16 * i
        if stat_hover == i:
            cv.fill(20, y - 2, 284, 16, C("a"))
        cv.icon(ic, 24, y - 2)
        cv.text(44, y, 100, 12, name, 10, C("5"), fx="shadow")
        zero = val in ("0", "0초")
        cv.text(144, y, 64, 12, val, 10, C("5") if zero else C("7"), "r", fx="shadow")
        if diff and i in diff:
            d, good = diff[i]
            cv.text(214, y, 48, 12, d, 10, C("w") if good else C("m"), fx="shadow")
    if info:                                   # 마우스 올린 능력치 줄의 출처 (4-2 상태 설명 줄과 같은 방식)
        cv.text(24, 488, 276, 10, info[0], 8, C("7"), fx="shadow")
        cv.text(24, 500, 276, 10, info[1], 8, C("6"), fx="shadow")
    else:                                      # 안 올렸을 때: 능력치 줄에 없는 효과(낀 장신구 순서, 최대 2줄)
        others = [OTHER[x] for x in slots[2:] if x in OTHER]
        for k, t in enumerate(others[:2]):
            cv.text(24, 488 + 12 * k, 276, 10, "그 밖: " + t, 8, C("6"), fx="shadow")
    if diff:
        cv.text(24, 512, 276, 10, "초록·빨강 = 고른 장비로 바꾸면 달라지는 값", 8, C("5"), fx="shadow")
    # owned grid
    cv.panel(320, 32, 628, 496, key="ui_panel_inventory")
    cv.text(330, 39, 120, 14, "가진 장비", 12, C("7"), fx="shadow")
    cv.text(800, 40, 136, 12, f"장비 {len(owned)}개", 10, C("8"), "r", fx="shadow")
    for i, t in enumerate(["전체", "무기", "코트", "장신구"]):
        button(cv, 332 + 56 * i, 62, 52, 18, t, "hover" if i == filt else "normal", size=10)
    kind_of = {1: "무기", 2: "코트", 3: "장신구"}
    shown = [e for e in owned if filt == 0 or EQ[e][1] == kind_of[filt]]
    worn = set(x for x in slots if x)
    for k in range(40):
        c, r = k % 10, k // 10
        x, y = 334 + 60 * c, 90 + 56 * r
        if k < len(shown):
            eid = shown[k]
            cell44(cv, x, y, "select" if eid == sel else "normal", EQ[eid][0])
            if eid in worn:
                cv.text(x, y + 45, 44, 10, "낌", 8, C("B"), "c", fx="shadow")
            elif eid in newset:
                cv.text(x, y + 45, 44, 10, "새", 8, C("h"), "c", fx="shadow")
        else:
            cell44(cv, x, y, "empty")
    # detail
    cv.panel(328, 318, 612, 202, dark=False)
    layer, kind, name, _, eff, flavor = EQ[sel]
    cell44(cv, 340, 330, "normal", layer, size=60)
    cv.text(412, 332, 300, 14, name, 12, C("7"), fx="shadow")
    if kind == "고정":
        cv.text(412, 350, 300, 12, "고정 · 뺄 수 없음", 10, C("h"), fx="shadow")
    else:
        state = "끼고 있음" if sel in worn else "안 낌"
        cv.text(412, 350, 300, 12, f"{kind} · {state}", 10, C("5"), fx="shadow")
    cv.text(412, 368, 516, 12, eff, 10, C("7"), fx="shadow")
    cv.text(340, 404, 588, 12, "“" + flavor + "”", 10, C("6"), fx="shadow")
    if kind == "고정":
        cv.text(340, 466, 300, 10, "뺄 수 없는 장비예요", 8, C("5"), fx="shadow")
    elif sel in worn:
        if kind in ("무기", "코트"):
            button(cv, 340, 480, 140, 26, "빼기", "disabled")
            cv.text(340, 466, 300, 10, reason or "무기·코트는 비울 수 없어요 — 다른 것을 끼면 바뀜", 8, C("5"),
                    fx="shadow")
        else:
            button(cv, 340, 480, 140, 26, "빼기", "normal")
    else:
        empty_acc = [i for i in (2, 3) if slots[i] is None]
        label = "끼기" if (kind != "장신구" or empty_acc) else "바꾸기"
        button(cv, 340, 480, 140, 26, label, "hover")
        if kind == "장신구" and empty_acc:
            cv.text(340, 440, 588, 10, f"끼면: 장신구 {empty_acc[0] - 1} 칸 (비어 있음)", 8, C("5"), fx="shadow")
        elif kind in ("무기", "코트"):
            cur = slots[0 if kind == "무기" else 1]
            cv.text(340, 440, 588, 10, f"끼면: {EQ[cur][2]} → {name} (뺀 것은 목록에 남음)", 8, C("5"), fx="shadow")
    cv.text(500, 486, 428, 10, "클릭: 고르기 · 더블클릭·Enter: 끼기/빼기 · Tab·I·C: 화면 바꾸기 · Esc: 닫기", 8, C("5"),
            fx="shadow")


BAG = {  # id: (layer, 이름, 수량, 한 줄 설명, 종류, 필드, 전투, 효과 줄, 플레이버) — 수치 = Docs/ITEM_STATS_DRAFT.md (11-26)
    "salve": ("ui_items/salve", "약초 연고", "2개", "HP 10 회복 · 필드·전투", "쓰는 것", True, True,
              ["HP 10 회복.", "전투: 카드 칸 안 씀 · 한 턴에 하나."], "모른힐 약초꾼의 쓴 연고."),
    "dried_mushroom": ("ui_items/dried_mushroom", "말린 버섯", "4개", "HP 5 회복 · 필드·전투", "쓰는 것", True, True,
                       ["HP 5 회복.", "전투: 카드 칸 안 씀 · 한 턴에 하나."], "구룩표. 씹을수록 고소하다."),
    "dew_soup": ("ui_items/dew_soup", "이슬갓 수프", "1개", "HP 20 회복 · 필드·전투", "쓰는 것", True, True,
                 ["HP 20 회복.", "전투: 카드 칸 안 씀 · 한 턴에 하나."], "속이 따뜻해진다. 진짜로."),
    "lunchbox": ("ui_items/lunchbox", "미나의 도시락", "2개", "다음 싸움을 HP 가득으로 시작", "쓰는 것", True, False,
                 ["다음 싸움을 HP 가득으로 시작.", "필드에서 쓰면 다음 싸움까지 대기."], "식어도 맛있다. 출근길용."),
    "whetstone": ("ui_items/whetstone", "숫돌", "1개", "다음 싸움 첫 공격 피해 +4", "쓰는 것", True, False,
                  ["다음 싸움 첫 공격 피해 +4.", "필드에서 쓰면 다음 싸움까지 대기."], "날을 한 번 더 세운다."),
    "vine_stone": ("ui_items/vine_stone", "덩굴 감은 돌", "3개", "전투: 적 하나에 피해 5", "쓰는 것", False, True,
                   ["적 하나에 피해 5.", "카드 칸 안 씀 · 한 턴에 하나."], "투석 고블린의 돌. 던질 만하다."),
    "tinder": ("ui_items/tinder", "각인 부싯깃", "1개", "필드 아무 데서나 쉬기 한 번", "쓰는 것", True, False,
               ["필드 아무 데서나 쉬기 한 번 (HP 가득)."], "젖은 숲에서도 불이 붙는다."),
    "blank_card": ("ui_items/blank_card", "빈 패", "3장", "아무것도 새겨지지 않은 차가운 패.", "이야기 물건", False, False,
                   [], ""),
    "dowin_bullet": ("ui_items/dowin_bullet", "부싯돌 각인탄", "", "도윈의 한 발. 필요할 때 돌려준다.", "이야기 물건",
                     False, False, [], ""),
    "torben_box": ("ui_items/torben_box", "연장 상자", "", "토르벤 것. 뚜껑의 이름 하나가 흐리다.", "이야기 물건", False,
                   False, [], ""),
}


def draw_bag(cv, sections, sel, hover=None, newset=(), waiting=(), page=None, total=None, reason=None):
    """16-2. sections: [(head, [ids])] on this page. waiting: '다음 싸움' items already used (대기 중)."""
    cv.panel(12, 32, 560, 496, key="ui_panel_inventory")
    cv.text(22, 39, 120, 14, "가방", 12, C("7"), fx="shadow")
    n = total or sum(len(v) for _, v in sections)
    cv.text(420, 40, 140, 12, f"물건 {n}가지", 10, C("8"), "r", fx="shadow")
    for i, t in enumerate(["전체", "쓰는 것", "이야기"]):
        button(cv, 24 + 64 * i, 62, 60, 18, t, "hover" if i == 0 else "normal", size=10)
    if page:
        cur, tot = page
        cv.nine("ui_button/" + ("disabled" if cur == 1 else "normal"), 476, 62, 24, 18, 4, 4, 4, 6)
        cv.icon("page_l", 480, 63)
        cv.text(502, 65, 34, 12, f"{cur} / {tot}", 10, C("5"), "c", fx="shadow")
        cv.nine("ui_button/" + ("disabled" if cur == tot else "normal"), 538, 62, 24, 18, 4, 4, 4, 6)
        cv.icon("page_r", 542, 63)
    y = 88
    for head, ids in sections:
        cv.text(24, y + 2, 200, 10, head, 8, C("h"), fx="shadow")
        cv.fill(24, y + 14, 536, 1, C("3"))
        y += 20
        for j, iid in enumerate(ids):
            layer, name, cnt, desc = BAG[iid][:4]
            on = iid in (sel, hover)
            if on:
                cv.fill(20, y, 544, 52, C("a"))
            cell44(cv, 24, y + 4, "select" if iid == sel else ("hover" if iid == hover else "normal"), layer)
            cv.text(80, y + 9, 300, 14, name, 12, C("B") if iid == sel else C("7"), fx="shadow")
            nx = 80 + int(cv.f[12].getlength(name)) + 6
            if iid in waiting:
                cv.text(nx, y + 10, 40, 12, "대기 중", 10, C("B"), fx="shadow")
            elif iid in newset:
                cv.text(nx, y + 10, 20, 12, "새", 10, C("h"), fx="shadow")
            if cnt:
                cv.text(460, y + 10, 96, 12, cnt, 10, C("7"), "r", fx="shadow")
            cv.text(80, y + 29, 470, 12, desc, 10, C("6"), fx="shadow")
            if j < len(ids) - 1:
                cv.fill(80, y + 53, 476, 1, C("2"))
            y += 56
    cv.text(24, 510, 536, 10, "클릭: 고르기 · 더블클릭·Enter: 쓰기 · Tab·I·C: 화면 바꾸기 · Esc: 닫기", 8, C("5"), fx="shadow")
    # detail
    layer, name, cnt, desc, kind, f_ok, b_ok, eff, flavor = BAG[sel]
    cv.panel(580, 32, 368, 496, key="ui_panel_portrait")
    cell44(cv, 596, 48, "normal", layer, size=60)
    cv.text(668, 52, 264, 14, name, 12, C("7"), fx="shadow")
    cv.text(668, 70, 264, 12, f"{kind} · {cnt}" if cnt else kind, 10, C("5"), fx="shadow")
    if kind == "쓰는 것":
        for k, (t, ok) in enumerate((("필드", f_ok), ("전투", b_ok))):
            cv.panel(668 + 48 * k, 88, 44, 14)
            cv.text(668 + 48 * k, 90, 44, 10, t, 8, C("w") if ok else C("3"), "c", fx="shadow" if ok else None)
    for k, line_ in enumerate(eff[:3]):
        cv.text(596, 124 + 14 * k, 336, 12, line_, 10, C("7"), fx="shadow")
    cv.fill(596, 170, 336, 1, C("3"))
    cv.text(596, 178, 336, 12, "“" + (flavor or desc) + "”", 10, C("6"), fx="shadow")
    if sel in waiting:
        cv.text(596, 232, 336, 12, "다음 싸움에 쓰임 — 대기 중", 10, C("B"), fx="shadow")
    if kind == "쓰는 것":
        why = reason or ("이미 대기 중이에요" if sel in waiting else (None if f_ok else "전투에서만 쓸 수 있어요"))
        button(cv, 596, 480, 160, 26, "쓰기", "disabled" if why else "hover")
        if why:
            cv.text(764, 488, 168, 10, why, 8, C("5"), fx="shadow")


def mock_menu():
    # 16-1 deck tab
    cv = ui_canvas()
    menu_top(cv, 0, new=(2,))
    draw_deck_inventory(cv, OWNED, DECK, sel="chain_thrust", hover="guard", dy=20, tabbed=True)
    compose(cv, "menu_deck.png", dim=150)
    # 16-2 bag tab — 약초 연고 고름 (필드·전투 둘 다), 1쪽 = 쓰는 것 5 + 이야기 물건 1
    page1 = [("쓰는 것", ["salve", "dried_mushroom", "lunchbox", "whetstone", "vine_stone"]), ("이야기 물건", ["blank_card"])]
    cv = ui_canvas()
    menu_top(cv, 1, new=(2,))
    draw_bag(cv, page1, sel="salve", newset=("dried_mushroom",), page=(1, 2), total=8)
    compose(cv, "menu_bag.png", dim=150)
    # 16-2 B — 숫돌을 쓴 뒤: 대기 중(목록 꼬리표 + 상세 대기 줄), [쓰기] 막힘 + 이유
    cv = ui_canvas()
    menu_top(cv, 1)
    draw_bag(cv, page1, sel="whetstone", waiting=("whetstone",), page=(1, 2), total=8)
    compose(cv, "menu_bag_wait.png", dim=150)
    # 16-3 equip tab — 새로 얻은 톱니 부적: 장신구 2 칸이 비어 [끼기], 경합 시간 +0.3 미리보기, 그 밖 줄(사슬 고리)
    owned = ["sword_start", "sword_rust", "coat_start", "coat_wool", "acc_chain_ring", "acc_gear"]
    cv = ui_canvas()
    menu_top(cv, 2)
    draw_equip(cv, ["sword_start", "coat_start", "acc_chain_ring", None], owned,
               sel="acc_gear", diff={4: ("+0.3", True)}, newset=("acc_gear",))
    compose(cv, "menu_equip.png", dim=150)
    # 16-3 B — 무기 칸을 고름(거르기 = 무기): 톱날 한손검을 고르면 공격 +2 좋아짐 / 경합 −0.3 나빠짐, 경합 줄 마우스 → 출처
    st = list(STATS)
    st[4] = ("time", "경합 시간", "+0.3초")
    cv = ui_canvas()
    menu_top(cv, 2)
    draw_equip(cv, ["sword_start", "coat_start", "acc_chain_ring", "acc_gear"], owned, sel="sword_rust", sel_slot=0,
               filt=1, diff={1: ("+2", True), 4: ("−0.3", False)}, stat_hover=4, stats=st,
               info=("경합 시간 +0.3초", "기본 0 · 장비 +0.3 (톱니 부적) · 강화 0"))
    compose(cv, "menu_equip_stat.png", dim=150)
    # 16-3 C — 고정 칸(사슬 단검)을 고름: 버튼 없음 + 이유. 바꾼 뒤 능력치(+2 · −1 · −0.3), 그 밖 2줄
    st = [("hp", "HP 최대", "40"), ("sword", "공격 피해", "+2"), ("block", "막기", "0"), ("coat", "받는 피해", "−1"),
          ("time", "경합 시간", "−0.3초")]
    cv = ui_canvas()
    menu_top(cv, 2)
    draw_equip(cv, ["sword_rust", "coat_wool", "acc_chain_ring", "acc_stamp"], owned[:5] + ["acc_stamp"],
               sel="dagger_chain", stats=st)
    compose(cv, "menu_equip_fixed.png", dim=150)


ALL = {"dialog": mock_dialog, "deck": mock_deck, "hud": mock_hud, "quest": mock_quest,
       "title": mock_title, "home": mock_home,
       "shop": mock_shop, "side": mock_sidequests, "dream": mock_dream, "items": mock_items, "choices": mock_choices, "board": mock_board, "reward": mock_reward, "engrave": mock_engrave, "guide": mock_guide, "cards": mock_cards, "menu": mock_menu}

if __name__ == "__main__":
    M.S = M.load_sprites()
    M.BORDERS.update({"ui_panel_inventory": (6, 24, 6, 6), "ui_panel_deck": (6, 24, 6, 6)})
    for n in (sys.argv[1:] or list(ALL)):
        ALL[n]()
