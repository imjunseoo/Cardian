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


def draw_dialog(cv, speaker, kind, portrait, lines, choices=None, sel=0, done=True):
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
            cv.text(620, ry + 3, 148, 14, c, 12, C("B") if i == sel else C("7"), fx="shadow")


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


def draw_deck_inventory(cv, owned, deck, sel, tab=0, page=(1, 1), hover=None):
    """owned/deck: {id: count}. Coordinates = UI_SPEC 11-2."""
    ids = [c for c in M.CARDS if owned.get(c)]
    n_owned, n_deck = sum(owned.values()), sum(deck.values())
    # --- 보유 카드 (red header)
    cv.panel(12, 12, 588, 516, key="ui_panel_inventory")
    cv.text(22, 19, 120, 14, "보유 카드", 12, C("7"), fx="shadow")
    cv.text(440, 20, 150, 12, f"카드 {n_owned}장 · {len(ids)}종", 10, C("8"), "r", fx="shadow")
    for i, t in enumerate(["전체", "공격", "강화", "방어", "회복"]):
        button(cv, 24 + 56 * i, 42, 52, 18, t, "hover" if i == tab else "normal", size=10)
    for k, cid in enumerate(ids[:21]):
        x, y = 30 + 80 * (k % 7), 68 + 120 * (k // 7)
        hl = "select" if cid == sel else ("hover" if cid == hover else None)
        M.draw_card(cv, cid, x, y, hl=hl)
        kd, ko = deck.get(cid, 0), owned[cid]
        cv.text(x, y + 100, 72, 12, f"덱 {kd} / {ko}", 10, C("B") if kd == ko else (C("7") if kd else C("3")), "c",
                fx="shadow")
    cur, tot = page
    button(cv, 262, 430, 24, 20, "◀", "disabled" if cur <= 1 else "normal", size=10)
    cv.text(290, 434, 32, 12, f"{cur} / {tot}", 10, C("5"), "c", fx="shadow")
    button(cv, 326, 430, 24, 20, "▶", "disabled" if cur >= tot else "normal", size=10)
    cv.text(24, 500, 564, 10, "좌클릭: 고르기 · 더블클릭·우클릭: 넣기/빼기 · Tab·Esc: 닫기", 8, C("5"), fx="shadow")
    # --- 덱 (teal header)
    cv.panel(608, 12, 340, 300, key="ui_panel_deck")
    cv.text(618, 19, 40, 14, "덱", 12, C("7"), fx="shadow")
    bad = n_deck < 10 or n_deck > 20
    cv.text(780, 19, 136, 14, f"{n_deck} / 20장", 12, C("m") if bad else C("7"), "r", fx="shadow")
    button(cv, 922, 17, 18, 18, "×", "normal", size=10)
    counts = {t: 0 for t, _ in TYPE_ICON}
    for cid, k in deck.items():
        counts[M.CARDS[cid][2]] += k
    for i, (t, ic) in enumerate(TYPE_ICON):
        cv.icon(ic, 618 + 80 * i, 42)
        cv.text(636 + 80 * i, 44, 56, 12, f"{t} {counts[t]}", 10, C("7") if counts[t] else C("3"), fx="shadow")
    cv.fill(618, 62, 320, 1, C("3"))
    row = 0
    for cid in M.CARDS:
        k = deck.get(cid, 0)
        if not k:
            continue
        y = 68 + 18 * row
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


def draw_settings(cv):
    cv.nine("ui_dialog", 300, 140, 360, 236, 6, 6, 6, 6)
    cv.text(300, 154, 360, 14, "설정", 12, C("7"), "c", fx="shadow")
    for i, (lab, v) in enumerate([("배경음", 80), ("효과음", 100)]):
        y = 186 + 30 * i
        cv.text(324, y, 80, 12, lab, 10, C("5"), fx="shadow")
        slider(cv, 420, y - 2, 180, v)
        cv.text(608, y, 30, 12, str(v), 10, C("7"), "r", fx="shadow")
    cv.text(324, 250, 80, 12, "화면", 10, C("5"), fx="shadow")
    button(cv, 420, 245, 88, 22, "전체 화면", "hover", size=10)
    button(cv, 512, 245, 88, 22, "창", "normal", size=10)
    cv.text(324, 284, 80, 12, "글자 속도", 10, C("5"), fx="shadow")
    button(cv, 420, 279, 56, 22, "느리게", "normal", size=10)
    button(cv, 480, 279, 56, 22, "보통", "hover", size=10)
    button(cv, 540, 279, 60, 22, "빠르게", "normal", size=10)
    button(cv, 430, 334, 100, 26, "닫기", "normal")


def draw_pause(cv, sel=0):
    cv.nine("ui_dialog", 380, 140, 200, 224, 6, 6, 6, 6)
    cv.text(380, 154, 200, 14, "일시정지", 12, C("7"), "c", fx="shadow")
    menu_list(cv, 406, 182, ["계속", "덱 보기", "설정", "타이틀로"], sel, w=148)
    cv.text(380, 330, 200, 10, "자동 저장됨 · 1장 출근", 8, C("5"), "c", fx="shadow")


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
    draw_pause(cv, sel=0)
    compose(cv, "field_pause.png", dim=150)


ALL = {"dialog": mock_dialog, "deck": mock_deck, "hud": mock_hud, "quest": mock_quest,
       "title": mock_title}

if __name__ == "__main__":
    M.S = M.load_sprites()
    M.BORDERS.update({"ui_panel_inventory": (6, 24, 6, 6), "ui_panel_deck": (6, 24, 6, 6)})
    for n in (sys.argv[1:] or list(ALL)):
        ALL[n]()
