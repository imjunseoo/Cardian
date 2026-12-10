"""mockup.py - 1920x1080 mockups that follow Docs/UI_SPEC.md coordinates exactly.

Reads the real Assets/Art/UI/*.aseprite through the Aseprite CLI (so the mockup shows
what Unity imports). World art that does not exist yet is a grey placeholder.
Text: Galmuri at design size (12/10/8, no anti-aliasing) on the 960x540 UI grid, then x2.

Run: python ArtSource/ui/src/mockup.py   ->  ArtSource/ui/mockups/*.png
"""
from __future__ import annotations

import glob
import math
import os
import subprocess

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
UI = os.path.join(ROOT, "Assets", "Art", "UI")
TMP = os.path.join(ROOT, "ArtSource", "ui", "tmp", "mock")
OUTD = os.path.join(ROOT, "ArtSource", "ui", "mockups")
ASE = r"C:\Users\imjun\Tools\aseprite\src\build\bin\aseprite.exe"
GAL = r"C:\Users\imjun\GameDevKit\unity\fonts\Galmuri"


# ------------------------------------------------------------------ palette
def _gpl():
    pal = {}
    for ln in open(os.path.join(ROOT, "ArtSource", "palette", "cardian.gpl"), encoding="utf-8"):
        p = ln.split()
        if len(p) >= 4 and all(v.isdigit() for v in p[:3]):
            pal[p[3]] = tuple(int(v) for v in p[:3])
    return pal


P = _gpl()


def C(k, a=255):
    return P[k] + (a,)


# ------------------------------------------------------------------ sprites
def load_sprites():
    os.makedirs(TMP, exist_ok=True)
    for f in glob.glob(os.path.join(TMP, "*.png")):
        os.remove(f)
    for f in glob.glob(os.path.join(UI, "*.aseprite")):
        name = os.path.splitext(os.path.basename(f))[0]
        if name in ("ui_icons", "ui_items", "ui_equip", "ui_loot", "ui_relics"):
            args = [ASE, "-b", "--split-layers", f, "--save-as", os.path.join(TMP, name + "__{layer}.png")]
        else:
            args = [ASE, "-b", f, "--save-as", os.path.join(TMP, name + "__{tag}.png")]
        subprocess.run(args, capture_output=True)
    spr = {}
    for f in glob.glob(os.path.join(TMP, "*.png")):
        n = os.path.splitext(os.path.basename(f))[0]
        name, _, tag = n.partition("__")
        key = name if tag in ("", "1") else f"{name}/{tag}"
        spr[key] = Image.open(f).convert("RGBA")
    # untagged single-frame files come out as name__.png or name__{tag}.png literal
    for k in list(spr):
        if k.endswith("/{tag}"):
            spr[k[: -len("/{tag}")]] = spr.pop(k)
    return spr


S = None


def spr(key):
    return S[key]


# ------------------------------------------------------------------ drawing
class Canvas:
    def __init__(self):
        self.im = Image.new("RGBA", (960, 540), C("0"))
        self.d = ImageDraw.Draw(self.im)
        self.d.fontmode = "1"
        self.f = {12: ImageFont.truetype(os.path.join(GAL, "Galmuri11.ttf"), 12),
                  10: ImageFont.truetype(os.path.join(GAL, "Galmuri9.ttf"), 10),
                  8: ImageFont.truetype(os.path.join(GAL, "Galmuri7.ttf"), 8)}
        self.gh = {12: 11, 10: 9, 8: 7}
        self.warn = []

    def paste(self, img, x, y):
        self.im.alpha_composite(img, (int(x), int(y)))

    def paste_clip(self, img, x, y, clip):
        cx, cy, cw, ch = clip
        layer = Image.new("RGBA", self.im.size, (0, 0, 0, 0))
        layer.alpha_composite(img, (int(x), int(y)))
        mask = Image.new("L", self.im.size, 0)
        ImageDraw.Draw(mask).rectangle([cx, cy, cx + cw - 1, cy + ch - 1], fill=255)
        layer.putalpha(Image.composite(layer.getchannel("A"), Image.new("L", self.im.size, 0), mask))
        self.im.alpha_composite(layer)

    def fill(self, x, y, w, h, col):
        layer = Image.new("RGBA", self.im.size, (0, 0, 0, 0))
        ImageDraw.Draw(layer).rectangle([x, y, x + w - 1, y + h - 1], fill=col)
        self.im.alpha_composite(layer)

    def nine(self, key, x, y, w, h, l, t, r, b):
        s = spr(key)
        W, H = s.size
        xs = [(0, l, 0, l), (l, W - r, l, w - r), (W - r, W, w - r, w)]
        ys = [(0, t, 0, t), (t, H - b, t, h - b), (H - b, H, h - b, h)]
        for sx0, sx1, dx0, dx1 in xs:
            for sy0, sy1, dy0, dy1 in ys:
                if dx1 <= dx0 or dy1 <= dy0:
                    continue
                part = s.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST)
                self.paste(part, x + dx0, y + dy0)

    def panel(self, x, y, w, h, dark=True, key=None):
        key = key or ("ui_panel_dark" if dark else "ui_panel")
        self.nine(key, x, y, w, h, *BORDERS.get(key, (6, 6, 6, 6)))

    def text(self, x, y, w, h, s, size, col, align="l", fx=None, check=True):
        f = self.f[size]
        tw = f.getlength(s)
        if check and tw > w:
            self.warn.append(f"overflow {tw:.0f}>{w}: {s!r}")
        if align == "c":
            tx = x + (w - tw) // 2
        elif align == "r":
            tx = x + w - tw
        else:
            tx = x
        ty = y + (h - self.gh[size]) // 2 - 1
        tx, ty = int(tx), int(ty)
        if fx == "shadow":
            self.d.text((tx + 1, ty + 1), s, font=f, fill=C("0"))
        elif fx == "outline":
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1)):
                self.d.text((tx + dx, ty + dy), s, font=f, fill=C("0"))
        self.d.text((tx, ty), s, font=f, fill=col)

    def lines(self, x, y, w, pitch, rows, size, col, align="l", fx=None):
        for i, s in enumerate(rows):
            self.text(x, y + i * pitch, w, pitch, s, size, col, align, fx)

    def bar(self, x, y, w, val, mx, fill="fill", key="ui_hp_bar", lag=None):
        self.nine(f"{key}/frame", x, y, w, 10, 2, 2, 2, 2)
        if lag is not None and lag > val:
            lw = max(1, math.floor((w - 4) * lag / mx))
            self.nine(f"{key}/fill_lag", x, y, lw + 4, 10, 2, 2, 2, 2)
        if val > 0:
            fw = max(1, math.floor((w - 4) * val / mx))
            self.nine(f"{key}/{fill}", x, y, fw + 4, 10, 2, 2, 2, 2)

    def icon(self, name, x, y):
        self.paste(spr(f"ui_icons/{name}"), x, y)


# ------------------------------------------------------------------ cards
CARDS = {
    "slash": ("베기", "attack", "공격", ["피해 6"], None, "sword", "적에게 피해 6.", None),
    "chain_thrust": ("사슬 찌르기", "attack", "공격", ["피해 4"], "① 2회 타격", "sword",
                     "피해 4. 1번 칸이면 사슬 대시로 2회 타격.", "① 자리 보너스: 2회 타격"),
    "arcane_slash": ("마력 베기", "attack", "공격", ["마법 피해 5"], "③ 피해 +4", "magic",
                     "마법 피해 5. 3번 칸이면 피해 +4.", "③ 자리 보너스: 피해 +4"),
    "hone": ("날 세우기", "buff", "강화", ["오른쪽 공격", "피해 ×1.5"], None, "hone", "오른쪽 칸 공격 피해 ×1.5.", None),
    "rune": ("룬 각인", "buff", "강화", ["오른쪽 공격", "피해 +3"], "① 모든 공격 +2", "rune",
             "오른쪽 칸 공격 피해 +3. 1번 칸이면 이번 턴 모든 공격 +2.", "① 자리 보너스: 모든 공격 +2"),
    "guard": ("막기", "defense", "방어", ["받는 피해 −5"], "③ 받는 피해 −8", "block",
              "받는 피해 −5. 3번 칸이면 −8.", "③ 자리 보너스: 받는 피해 −8"),
    "potion": ("응급약", "defense", "회복", ["HP +6 회복"], "② 회복 +3", "heart",
               "HP 6 회복. 2번 칸이면 +3 더.", "② 자리 보너스: 회복 +3"),
    "parry": ("패링", "defense", "방어", ["적이 이 칸을", "노리면 경합"], None, "parry",
              "적이 이 칸을 노리면 WASD 경합. 성공하면 반격.", None),
}
TYPE_COL = {"공격": ("m", "k"), "강화": ("h", "g"), "방어": ("r", "p"), "회복": ("w", "q")}
ART_BG = {"attack": ("4", "3", "9"), "buff": ("4", "3", "g"), "defense": ("4", "3", "p")}


_ART_CACHE = {}


def real_card_art(cid):
    """Dot session's Assets/Art/Cards/card_<id>.aseprite (64x48, read-only) via Aseprite CLI, or None."""
    if cid in _ART_CACHE:
        return _ART_CACHE[cid]
    src = os.path.join(ROOT, "Assets", "Art", "Cards", f"card_{cid}.aseprite")
    im = None
    if os.path.exists(src):
        out = os.path.join(TMP, f"card_{cid}.png")
        subprocess.run([ASE, "-b", src, "--save-as", out], capture_output=True)
        if os.path.exists(out):
            im = Image.open(out).convert("RGBA")
    _ART_CACHE[cid] = im
    return im


def real_portrait(tag="neutral"):
    """Dot session's portrait_heroine first frame of `tag` (112x112, transparent bg), or None."""
    key = "portrait_" + tag
    if key in _ART_CACHE:
        return _ART_CACHE[key]
    src = os.path.join(ROOT, "Assets", "Art", "Portraits", "portrait_heroine.aseprite")
    im = None
    if os.path.exists(src):
        d = os.path.join(TMP, "portrait")
        os.makedirs(d, exist_ok=True)
        subprocess.run([ASE, "-b", src, "--save-as", os.path.join(d, "p_{tag}_{tagframe}.png")], capture_output=True)
        f = os.path.join(d, f"p_{tag}_0.png")
        if os.path.exists(f):
            im = Image.open(f).convert("RGBA")
    _ART_CACHE[key] = im
    return im


def card_art(cid):
    """Real illustration if the dot session made it, else placeholder (muted bands + type icon)."""
    real = real_card_art(cid)
    if real is not None:
        return real
    name, kind, *_ = CARDS[cid]
    icon = CARDS[cid][5]
    im = Image.new("RGBA", (64, 48), C("3"))
    d = ImageDraw.Draw(im)
    top, mid, acc = ART_BG[kind]
    d.rectangle([0, 0, 63, 27], fill=C(top))
    d.rectangle([0, 28, 63, 47], fill=C(mid))
    for x in range(0, 64, 6):
        d.point((x, 28), fill=C(acc))
    ic = spr(f"ui_icons/{icon}")
    im.alpha_composite(ic, (24, 14))
    return im


def draw_card(cv: Canvas, cid, x, y, bonus_active=False, lift=0, dim=False, hl=None):
    name, kind, tname, desc, bonus, _, _, _ = CARDS[cid]
    y -= lift
    if hl:
        cv.paste(spr(f"ui_card_hl/{hl}"), x - 4, y - 4)
    cv.paste(card_art(cid), x + 4, y + 16)
    cv.paste(spr(f"card_frame_{kind}"), x, y)
    cv.text(x + 4, y + 3, 64, 12, name, 10, C("7"), "c")
    cv.text(x + 4, y + 54, 22, 10, tname, 8, C("7"), "c")
    rows = list(desc)
    for i, s in enumerate(rows):
        cv.text(x + 5, y + 65 + 9 * i, 62, 9, s, 8, C("2"))
    if bonus:
        cv.text(x + 5, y + 83, 62, 9, bonus, 8, C("A") if bonus_active else C("4"))
    if dim:
        cv.fill(x, y, 72, 96, C("0", 115))


# ------------------------------------------------------------------ world placeholder
def world_placeholder(clash=False):
    """240x140 grey world (light to dark layers, like the misty forest), x3 -> 720x420."""
    w = Image.new("RGBA", (240, 140), (176, 176, 182, 255))
    d = ImageDraw.Draw(w)
    for y in range(0, 60):
        g = 186 - y // 6
        d.line([(0, y), (239, y)], fill=(g, g, g + 6, 255))
    layers = [(70, 18, 0.045, 1.3, (160, 160, 166)), (56, 10, 0.08, 0.4, (140, 140, 146)),
              (44, 6, 0.15, 2.0, (118, 118, 124))]
    for base, amp, fr, ph, col in layers:
        for x in range(240):
            top = int(140 - base - amp * (0.6 + 0.4 * math.sin(x * fr + ph)) * (0.7 + 0.3 * math.sin(x * fr * 2.7)))
            d.line([(x, top), (x, 139)], fill=col + (255,))
    # trees (tall rectangles) far/mid
    for tx, tw, th, col in ((18, 10, 100, (128, 128, 134)), (206, 12, 110, (122, 122, 128)), (190, 6, 70, (140, 140, 146))):
        d.rectangle([tx, 140 - th, tx + tw, 139], fill=col + (255,))
    # ground: y 0..24 (world, bottom-left origin) -> rows 116..139
    d.rectangle([0, 116, 239, 139], fill=(96, 96, 102, 255))
    d.line([(0, 116), (239, 116)], fill=(132, 132, 138, 255))
    for x in range(0, 240, 9):
        d.point((x, 118 + (x // 9) % 3), fill=(110, 110, 116, 255))

    def figure(cx, h, col, face_right=True):
        # body block + head, feet at ground (row 116)
        d.rectangle([cx - 5, 116 - h + 9, cx + 5, 115], fill=col)
        d.ellipse([cx - 5, 116 - h, cx + 5, 116 - h + 10], fill=col)
        sx = 6 if face_right else -6
        d.line([(cx + sx, 116 - h + 14), (cx + sx * 3, 116 - h + 4)], fill=col, width=2)  # sword

    hx, ex = (108, 132) if clash else (72, 168)
    figure(hx, 27, (74, 74, 82, 255), True)
    figure(ex, 24, (84, 84, 90, 255), False)
    return w.resize((720, 420), Image.NEAREST)


# ------------------------------------------------------------------ screen parts (UI_SPEC section 4)
# region theme (UI_SPEC 2-1): panel sprite, inner box sprite, dim text, divider per region A/B/C/E
THEME = {r: dict(panel="ui_panel_dark", inner="ui_panel", dim="5", line="3", head=None, zero="3") for r in "ABCE"}
BORDERS = {}  # sprite key -> (L, T, R, B) when not 6,6,6,6


def T(r, k):
    return THEME[r][k]


def draw_inventory(cv, hand, hover=None, detail=None, locked=False, phase_text=None, count_x=170):
    cv.panel(0, 0, 240, 300, key=T("A", "panel"))
    cv.text(10, 6, 120, 14, "인벤토리", 12, C("7"), fx="shadow")
    n = sum(1 for c in hand if c)
    cv.text(count_x, 7, 60, 12, f"손패 {n}/6", 10, C(T("A", "head") or T("A", "dim")), "r", fx="shadow")
    for i, cid in enumerate(hand):
        if not cid:
            continue
        x, y = 6 + 78 * (i % 3), 24 + 102 * (i // 3)
        draw_card(cv, cid, x, y, lift=4 if hover == i else 0, hl="hover" if hover == i else None, dim=locked)
    cv.panel(6, 228, 228, 66, key=T("A", "inner"))
    if detail:
        name, kind, tname, _, _, _, long, bonus = CARDS[detail]
        cv.text(12, 232, 150, 14, name, 12, C("7"), fx="shadow")
        cv.text(178, 233, 50, 12, tname, 10, C(TYPE_COL[tname][0]), "r", fx="shadow")
        # wrap long text into 2 lines of 216px (simple greedy by words)
        words, rows, cur = long.split(" "), [], ""
        for wd in words:
            t = (cur + " " + wd).strip()
            if cv.f[10].getlength(t) <= 216:
                cur = t
            else:
                rows.append(cur)
                cur = wd
        rows.append(cur)
        cv.lines(12, 248, 216, 13, rows[:2], 10, C("7"), fx="shadow")
        if bonus:
            cv.text(12, 275, 216, 12, bonus, 10, C("B") if detail_bonus_active.get(detail) else C("5"), fx="shadow")
    elif phase_text is not None:
        rows, col = phase_text
        cv.lines(12, 254, 216, 13, rows, 10, col, "c", fx="shadow")
    else:
        cv.lines(12, 254, 216, 13, ["카드를 끌어 칸에 놓으세요", "클릭: 선택 → 칸 클릭"], 10, C("5"), "c", fx="shadow")


detail_bonus_active = {}


def draw_portrait(cv, hp, hpmax, block, statuses, hint="", lag=None, face="focus"):
    cv.panel(0, 300, 240, 144, key=T("B", "panel"))
    cv.panel(8, 314, 116, 116, key=T("B", "inner"))
    real = real_portrait()
    if real is not None:
        if "ui_portrait_bg" in S:
            cv.paste(spr("ui_portrait_bg"), 10, 316)
        cv.paste(real, 10, 316)
    else:  # placeholder 112x112 (dot session asset)
        p = Image.new("RGBA", (112, 112), (150, 150, 158, 255))
        d = ImageDraw.Draw(p)
        d.ellipse([30, 14, 82, 70], fill=(124, 124, 132, 255))
        d.rectangle([18, 72, 94, 111], fill=(116, 116, 124, 255))
        d.ellipse([18, 62, 94, 112], fill=(116, 116, 124, 255))
        cv.paste(p, 10, 316)
    cv.text(132, 312, 100, 14, "리에트", 12, C("7"), fx="shadow")
    cv.icon("hp", 132, 330)
    cv.text(150, 332, 24, 12, "HP", 10, C(T("B", "dim")), fx="shadow")
    cv.text(182, 332, 50, 12, f"{hp}/{hpmax}", 10, C("m") if hp <= hpmax * 0.3 else C("7"), "r", fx="shadow")
    cv.bar(132, 350, 100, hp, hpmax, "fill", lag=lag)
    cv.icon("block", 132, 366)
    cv.text(150, 368, 30, 12, "방어", 10, C(T("B", "dim")), fx="shadow")
    cv.text(200, 367, 32, 14, str(block), 12, C("e") if block else C(T("B", "zero")), "r", fx="shadow")
    cv.fill(132, 388, 100, 1, C(T("B", "line")))
    cv.text(132, 392, 40, 10, "상태", 8, C(T("B", "dim")), fx="shadow")
    for k, (ic, cnt) in enumerate(statuses):
        x = 132 + 20 * k
        cv.fill(x, 404, 18, 18, C("0"))
        cv.fill(x + 1, 405, 16, 16, C("a"))
        cv.icon(ic, x + 1, 405)
        if cnt > 1:
            cv.text(x + 6, 413, 12, 10, str(cnt), 8, C("7"), "r", fx="shadow")
    if hint:
        cv.text(132, 424, 100, 10, hint, 8, C(T("B", "dim")), fx="shadow")


def draw_deck(cv, deck_n, disc_n, top_discard=None):
    cv.panel(0, 444, 240, 96, key=T("C", "panel"))
    cv.icon("deck", 10, 450)
    cv.text(28, 452, 20, 12, "덱", 10, C(T("C", "head") or T("C", "dim")), fx="shadow")
    cv.text(70, 451, 44, 14, str(deck_n), 12, C("7") if deck_n else C(T("C", "zero")), "r", fx="shadow")
    cv.icon("discard", 124, 450)
    cv.text(142, 452, 50, 12, "버린 더미", 10, C(T("C", "head") or T("C", "dim")), fx="shadow")
    cv.text(194, 451, 36, 14, str(disc_n), 12, C("7"), "r", fx="shadow")
    clip = (6, 468, 228, 66)
    layers = 3 if deck_n >= 5 else 2 if deck_n >= 2 else 1 if deck_n >= 1 else 0
    for k in reversed(range(layers)):
        cv.paste_clip(spr("card_back"), 26 + 2 * k, 472 - 2 * k, clip)
    if top_discard and disc_n:
        tmp = Canvas()
        tmp.im = Image.new("RGBA", (72, 96), (0, 0, 0, 0))
        tmp.d = ImageDraw.Draw(tmp.im)
        tmp.d.fontmode = "1"
        dl = 3 if disc_n >= 5 else 2 if disc_n >= 2 else 1
        for k in reversed(range(1, dl)):
            cv.paste_clip(spr("card_back"), 140 + 2 * k, 472 - 2 * k, clip)
        draw_card(tmp, top_discard, 0, 0)
        cv.paste_clip(tmp.im, 140, 472, clip)
    elif not disc_n:
        cv.text(140, 490, 72, 12, "비어 있음", 10, C(T("C", "zero")), "c")


SLOT_INFO = [("선제", ["공격 피해 +2"]), ("연계", ["강화 효과가", "양옆에 적용"]), ("마무리", ["공격 피해", "×1.5"])]


def draw_slots(cv, slots, states, preview, start_state="normal", totals=(0, 0)):
    """slots: [cid|None]*3; states: tag per slot; preview: [(icon, value, color, notes)|None]*3."""
    cv.panel(240, 420, 720, 120, key=T("E", "panel"))
    for k in range(3):
        sx, ix = 252 + 168 * k, 252 + 168 * k + 88
        cv.paste(spr(f"ui_slot/{states[k]}"), sx, 426)
        if slots[k]:
            draw_card(cv, slots[k], sx + 6, 432, bonus_active=CARDS[slots[k]][4] is not None and CARDS[slots[k]][4][0] == "①②③"[k])
        else:
            col = C("B") if states[k] == "hover" else C(T("E", "zero"))
            cv.text(sx + 6, 466, 72, 14, str(k + 1), 12, col, "c")
            cv.text(sx + 6, 482, 72, 12, SLOT_INFO[k][0], 10, col, "c")
        cv.text(ix, 429, 10, 14, str(k + 1), 12, C("h"), fx="shadow")
        cv.text(ix + 12, 430, 52, 12, SLOT_INFO[k][0], 10, C("7"), fx="shadow")
        cv.lines(ix, 446, 64, 10, SLOT_INFO[k][1], 8, C(T("E", "dim")), fx="shadow")
        cv.fill(ix, 470, 60, 1, C(T("E", "line")))
        cv.text(ix, 474, 64, 10, "예상", 8, C(T("E", "dim")), fx="shadow")
        pv = preview[k]
        if pv:
            ic, val, col, notes = pv
            cv.icon(ic, ix, 486)
            sz = 12 if any(ch.isdigit() for ch in val) else 10
            cv.text(ix + 20, 487, 44, 14, val, sz, col, fx="shadow")
            cv.lines(ix, 506, 64, 10, notes, 8, C(T("E", "dim")), fx="shadow")
        else:
            cv.text(ix + 20, 487, 44, 14, "—", 12, C(T("E", "zero")))
    cv.icon("sword", 762, 432)
    cv.text(780, 434, 60, 12, "예상 피해", 10, C(T("E", "dim")), fx="shadow")
    cv.text(896, 433, 44, 14, str(totals[0]), 12, C("n") if totals[0] else C(T("E", "zero")), "r", fx="shadow")
    cv.icon("block", 762, 452)
    cv.text(780, 454, 60, 12, "방어", 10, C(T("E", "dim")), fx="shadow")
    cv.text(896, 453, 44, 14, str(totals[1]), 12, C("e") if totals[1] else C(T("E", "zero")), "r", fx="shadow")
    cv.paste(spr(f"ui_button_start/{start_state}"), 803, 482)
    off = 2 if start_state == "pressed" else 0
    dis = start_state == "disabled"
    cv.text(803, 489 + off, 96, 14, "전투 개시", 12, C("4") if dis else C("1"), "c")
    cv.text(803, 505 + off, 96, 10, "SPACE", 8, C("3") if dis else C("i"), "c")


def draw_game_hud(cv, turn, enemy_hp, enemy_max, enemy_lag=None):
    cv.nine("ui_frame", 240, 0, 720, 420, 4, 4, 4, 4)
    cv.panel(248, 8, 64, 24)
    cv.text(248, 13, 64, 14, f"턴 {turn}", 12, C("7"), "c", fx="shadow")
    cv.panel(744, 8, 208, 40)
    cv.text(752, 13, 120, 14, "이끼 고블린", 12, C("7"), fx="shadow")
    cv.text(872, 14, 72, 12, f"{enemy_hp}/{enemy_max}", 10, C("7"), "r", fx="shadow")
    cv.bar(752, 32, 192, enemy_hp, enemy_max, "fill_enemy", lag=enemy_lag)


def banner(cv, s, col):
    cv.panel(480, 84, 240, 32)
    cv.text(480, 93, 240, 14, s, 12, col, "c", fx="outline")


def float_num(cv, s, x, y, col, size=12):
    w = int(cv.f[size].getlength(s)) + 2
    cv.text(x - w // 2, y, w, 14, s, size, col, "c", fx="outline")


def clash_panel(cv, seq, done, failed=False, t_left=2.4, t_max=3.0):
    n = len(seq)
    KW = 44 * n - 4
    PW = KW + 24
    px_ = 600 - PW // 2
    kx = 600 - KW // 2
    cv.panel(px_, 96, PW, 88)
    cv.text(px_ + 12, 102, 100, 14, "패링! 경합", 12, C("B"), fx="outline")
    cv.text(px_ + PW - 52, 103, 40, 12, f"{t_left:.1f}", 10, C("l") if t_left < 1 else C("7"), "r", fx="shadow")
    for j, L in enumerate(seq):
        x = kx + 44 * j
        if j < done:
            cv.paste(spr(f"ui_key/{L}_done"), x, 122)
        elif failed:
            cv.paste(spr(f"ui_key/{L}_fail"), x, 122)
        elif j == done:
            cv.paste(spr(f"ui_key/{L}"), x, 120)
            cv.paste(spr("ui_key/focus"), x, 120)
        else:
            cv.paste(spr(f"ui_key/{L}"), x, 122)
    r = t_left / t_max
    fill = "fill" if r > 0.5 else "fill_warn" if r >= 0.25 else "fill_danger"
    cv.bar(kx, 168, KW, t_left, t_max, fill, key="ui_timer_bar")


def finish(cv, name, label=None):
    os.makedirs(OUTD, exist_ok=True)
    big = cv.im.resize((1920, 1080), Image.NEAREST)
    p = os.path.join(OUTD, name)
    big.convert("RGB").save(p)
    print("saved", p)
    for w in cv.warn:
        print("  !", w)


# ------------------------------------------------------------------ screens
def mock_plan():
    cv = Canvas()
    cv.paste(world_placeholder(), 240, 0)
    draw_game_hud(cv, 2, 21, 30)
    banner(cv, "턴 2 · 카드 배치", C("7"))
    hand = ["slash", None, "hone", "guard", "parry", "potion"]  # slot 1 (index 1) is being dragged
    detail_bonus_active["arcane_slash"] = True
    draw_inventory(cv, hand, hover=None, detail="arcane_slash")
    draw_portrait(cv, 31, 40, 0, [("rune", 1), ("hone", 2)], hint="모든 공격 +2 (이번 턴)")
    draw_deck(cv, 4, 3, top_discard="slash")
    slots = ["chain_thrust", "rune", None]
    states = ["filled", "filled", "hover"]
    preview = [("sword", "14", C("n"), ["2회 타격", "4+2+3 ×2"]),
               ("rune", "강화", C("h"), ["→ ①③ 공격", "+3"]),
               ("magic", "21", C("B"), ["5+2+3+4", "×1.5"])]
    draw_slots(cv, slots, states, preview, "normal", totals=(28, 0))
    # dragged card over slot 3 (shadow + select ring), slightly offset from the slot
    dx, dy = 588 + 6 + 3, 432 - 10
    cv.fill(dx + 3, dy + 3, 72, 96, C("0", 90))
    draw_card(cv, "arcane_slash", dx, dy, bonus_active=True, hl="select")
    finish(cv, "mock_plan_1920x1080.png")


def mock_clash():
    cv = Canvas()
    cv.paste(world_placeholder(clash=True), 240, 0)
    draw_game_hud(cv, 3, 12, 30)
    hand = ["slash", "hone", None, "guard", "slash", None]
    draw_inventory(cv, hand, detail=None, locked=True, phase_text=(["W A S D 순서대로 입력!", "3초 안에"], C("B")))
    draw_portrait(cv, 24, 40, 5, [("block", 5)], hint="받는 피해 −5 (이번 턴)", lag=31)
    draw_deck(cv, 1, 8, top_discard="chain_thrust")
    slots = ["slash", "parry", "guard"]
    states = ["filled", "target", "filled"]
    preview = [("sword", "8", C("7"), ["피해 6+2"]), ("parry", "패링", C("B"), ["노리면 경합"]),
               ("block", "8", C("e"), ["③ 보너스"])]
    draw_slots(cv, slots, states, preview, "disabled", totals=(8, 8))
    clash_panel(cv, ["a", "w", "d", "s", "d"], done=2, t_left=1.3)
    finish(cv, "mock_clash_1920x1080.png")


def mock_result():
    cv = Canvas()
    cv.paste(world_placeholder(), 240, 0)
    draw_game_hud(cv, 4, 0, 30)
    draw_inventory(cv, ["slash", "hone", "guard", "parry", "slash", "potion"], locked=True, phase_text=([], C("3")))
    draw_portrait(cv, 32, 40, 0, [])
    draw_deck(cv, 2, 6, top_discard="arcane_slash")
    draw_slots(cv, [None, None, None], ["empty"] * 3, [None] * 3, "disabled")
    cv.fill(240, 0, 720, 420, C("0", 140))
    cv.panel(480, 120, 240, 124)
    cv.text(480, 134, 240, 14, "승리!", 12, C("h"), "c", fx="outline")
    cv.text(480, 156, 240, 12, "이끼 고블린을 쓰러뜨렸다", 10, C("7"), "c", fx="shadow")
    cv.text(480, 172, 240, 12, "남은 HP 32/40 · 4턴", 10, C("5"), "c", fx="shadow")
    cv.fill(496, 192, 208, 1, C("3"))
    cv.nine("ui_button/hover", 560, 206, 80, 24, 4, 4, 4, 6)
    cv.text(560, 211, 80, 12, "다시하기", 10, C("W"), "c", fx="shadow")
    finish(cv, "mock_result_1920x1080.png")


if __name__ == "__main__":
    S = load_sprites()
    mock_plan()
    mock_clash()
    mock_result()
