using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// Tab 창 "아티팩트" 탭(사용자 11-30 "유실물·아티팩트·장비를 Tab 한곳에서"): 왼쪽 = 이 판의 아티팩트(아이콘·등급·효과),
    /// 오른쪽 = 리에트 능력치 합계(장비 + 아티팩트 + 기본 치명타) · 고른 아티팩트 자세히.
    /// </summary>
    public static class RelicView
    {
        const int LX = 12, LY = 32, LW = 588, LH = 496, RX = 608, RW = 340;

        static TextMeshProUGUI T(RectTransform p, string s, float size, char col, int x, int y, int w, int h, TextAlignmentOptions a = TextAlignmentOptions.MidlineLeft, bool wrap = false)
        {
            var t = Ui.Text(p, "T", s, size, Palette.K(col), a, wrap);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        public static void Build(RectTransform root, GameState s, string selected = null)
        {
            foreach (Transform t in root) Object.Destroy(t.gameObject);
            Ui.ZonePanel(root, "Left", "ui_panel_inventory", out _).rectTransform.Place(LX, LY, LW, LH);
            Ui.ZonePanel(root, "Right", "ui_panel_portrait", out _).rectTransform.Place(RX, LY, RW, LH);
            var run = s.Run;
            var arts = new List<ArtifactDef>();
            if (run != null) foreach (var id in run.Artifacts) { var a = Artifacts.Get(id); if (a != null) arts.Add(a); }
            T(root, run != null ? $"아티팩트 {arts.Count}개 — 이 판에서만" : "아티팩트", Ui.Big, '7', LX + 10, LY + 7, 400, 14);
            if (run == null) T(root, "탑 안에서 적을 이기면 셋 중 하나를 고른다. 판이 끝나면 사라진다.", Ui.Small, '4', LX + 12, LY + 40, LW - 24, 12);
            else if (arts.Count == 0) T(root, "아직 없다. 적을 이기면 셋 중 하나를 고른다.", Ui.Small, '4', LX + 12, LY + 40, LW - 24, 12);
            var detail = Ui.Rect("Detail", root).Place(0, 0, Layout.UiW, Layout.UiH);
            for (int i = 0; i < arts.Count; i++)
            {
                var a = arts[i];
                int col = i / 11, row = i % 11, x = LX + 12 + col * 286, y = LY + 34 + row * 40;
                if (a.Id == selected) Ui.Image(root, "Sel", Placeholder.White(), new Color(1f, 0.85f, 0.4f, 0.9f)).rectTransform.Place(x - 2, y - 2, 282, 40);
                var bg = Ui.Image(root, "Row", Placeholder.White(), (Color)Palette.A(Rarity.Col(a.Rarity), 0.16f), raycast: true);
                bg.rectTransform.Place(x, y, 278, 36);
                Ui.Image(root, "IconBg", Placeholder.White(), (Color)Palette.A('0', 0.45f)).rectTransform.Place(x + 2, y + 2, 32, 32);
                LootPanel.Icon(root, LootPanel.RelicArt(a.Id), x + 2, y + 2, 32, 32);
                T(root, a.Name, Ui.Small, Rarity.Col(a.Rarity), x + 40, y + 4, 160, 12);
                T(root, Rarity.Name(a.Rarity), Ui.Tiny, Rarity.Col(a.Rarity), x + 200, y + 5, 72, 10, TextAlignmentOptions.MidlineRight);
                T(root, a.Desc, Ui.Tiny, '6', x + 40, y + 21, 234, 10);
                var c = bg.gameObject.AddComponent<UiClick>();
                var aa = a;
                c.Left = () => { AudioManager.SfxOr("sfx_ui_select", "sfx_ui_click", 0.5f); Build(root, s, aa.Id); };
                c.Hover = on => { if (on) Detail(detail, aa); else if (selected != null) Detail(detail, Artifacts.Get(selected)); else Detail(detail, null); };
            }
            if (run != null && run.Cards.Count > 0)
            {
                var names = new List<string>();
                foreach (var id in run.Cards) names.Add(Cards.Get(id)?.Name ?? id);
                T(root, "이 판 카드: " + string.Join(", ", names), Ui.Small, '6', LX + 12, LY + LH - 22, LW - 24, 12);
            }

            // 오른쪽: 능력치 합계
            var g = s.Gear;
            T(root, "리에트 능력치", Ui.Big, '7', RX + 14, LY + 10, RW - 28, 14);
            var lines = new List<(string, string)>
            {
                ("최대 HP", $"{s.MaxHp}"),
                ("공격력(물리)", $"+{g.Atk}"),
                ("마력(마법)", $"+{g.Magic}"),
                ("치명타 확률", $"{g.CritChance}%"),
                ("치명타 피해", $"+{g.CritDamage}%"),
                ("받는 피해", g.DmgReduce > 0 ? $"-{g.DmgReduce}" : "0"),
                ("막기 카드 방어도", $"+{g.Block}"),
                ("매 턴 방어도", $"{g.TurnBlock}"),
                ("싸움 첫 턴 방어도", $"{g.BattleBlock}"),
                ("경합 시간", $"{(g.ClashTime >= 0 ? "+" : "")}{g.ClashTime:0.0}초"),
            };
            if (g.ChainFlat != 0) lines.Add(("사슬 찌르기 피해", $"+{g.ChainFlat}"));
            for (int i = 0; i < lines.Count; i++)
            {
                int y = LY + 34 + i * 17;
                T(root, lines[i].Item1, Ui.Small, '6', RX + 14, y, 180, 12);
                T(root, lines[i].Item2, Ui.Small, '7', RX + 194, y, RW - 208, 12, TextAlignmentOptions.MidlineRight);
            }
            Ui.Image(root, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(RX + 14, LY + 34 + lines.Count * 17 + 4, RW - 28, 1);
            detail.SetAsLastSibling();
            Detail(detail, selected != null ? Artifacts.Get(selected) : null);
        }

        static void Detail(RectTransform d, ArtifactDef a)
        {
            foreach (Transform t in d) Object.Destroy(t.gameObject);
            int x = RX + 14, y = LY + 230, w = RW - 28;
            if (a == null) { T(d, "아티팩트를 누르면 여기에 자세히 나온다.", Ui.Small, '4', RX, y + 40, RW, 12, TextAlignmentOptions.Midline); return; }
            Ui.Image(d, "IconBg", Placeholder.White(), (Color)Palette.A(Rarity.Col(a.Rarity), 0.3f)).rectTransform.Place(x, y, 72, 72);
            LootPanel.Icon(d, LootPanel.RelicArt(a.Id), x, y, 72, 72, 2);
            T(d, a.Name, Ui.Big, Rarity.Col(a.Rarity), x + 84, y + 8, w - 84, 14);
            T(d, Rarity.Name(a.Rarity), Ui.Small, '6', x + 84, y + 28, w - 84, 12);
            T(d, a.Desc, Ui.Small, '7', x, y + 84, w, 40, TextAlignmentOptions.TopLeft, wrap: true);
            T(d, "판이 끝나면(귀환·쓰러짐) 사라진다.", Ui.Tiny, '4', x, y + 130, w, 10);
        }
    }
}
