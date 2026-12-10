using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 탑 화면(Docs/GDD_TOWER.md): 글 이벤트·NPC 만남(선택지) · 아티팩트 셋 중 하나 · 계단(다음 층 / 귀환석) · 귀환 기록.
    /// 임시 UI — 그림·배치는 UI 세션이 UI_SPEC으로 다듬는다.
    /// </summary>
    public sealed partial class TowerPanel : MonoBehaviour
    {
        RectTransform _root, _box;
        public bool IsOpen => _box != null;

        public static TowerPanel Create(RectTransform parent)
        {
            var rt = Ui.Rect("TowerPanel", parent).Place(0, 0, Layout.UiW, Layout.UiH);
            var p = rt.gameObject.AddComponent<TowerPanel>();
            p._root = rt;
            return p;
        }

        public void Close()
        {
            if (_box != null) Destroy(_box.gameObject);
            _box = null;
        }

        RectTransform Open(int w, int h)
        {
            Close();
            _box = Ui.Rect("Box", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            _box.SetAsLastSibling();
            Ui.Image(_box, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.55f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            int x = (Layout.UiW - w) / 2, y = (Layout.UiH - h) / 2;
            var panel = Ui.Panel(_box, "Panel", dark: true, raycast: true);
            panel.rectTransform.Place(x, y, w, h);
            return panel.rectTransform;
        }

        static TextMeshProUGUI T(RectTransform p, string s, float size, char col, int x, int y, int w, int h, TextAlignmentOptions a = TextAlignmentOptions.MidlineLeft, bool wrap = false)
        {
            var t = Ui.Text(p, "T", s, size, Palette.K(col), a, wrap);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        static void B(RectTransform p, string label, int x, int y, int w, int h, Action click)
        {
            var b = Ui.Button(p, "Btn", label, () => click?.Invoke());
            b.GetComponent<RectTransform>().Place(x, y, w, h);
        }

        // ───────────── 글 이벤트 · NPC ─────────────

        // 12-09: 왼쪽 장면 그림(TowerPanelEvent) + 오른쪽 글·선택지. 결과 창도 같은 그림을 이어서 보여 준다.
        const int EvW = 640, EvArtW = 220, EvTextX = 252, EvTextW = 368;

        /// <summary>제목 · 글 · 선택지(최대 3). 고르면 결과 글 + [계속] → done.</summary>
        public void Event(TowerEvent ev, Func<EventChoice, string> choose, Action done)
        {
            int n = ev.Choices.Length;
            int h = Mathf.Max(200, 96 + 18 * ev.Lines.Length + 32 * n);
            var box = Open(EvW, h);
            EventArt(box, ev, 14, 14, EvArtW, h - 28);
            T(box, ev.Title, Ui.Big, 'h', EvTextX, 16, EvTextW, 16);
            Fill(box, 'h', 0.35f, EvTextX, 36, EvTextW, 1);
            int y = 46;
            foreach (var line in ev.Lines) { T(box, line, Ui.Small, '7', EvTextX, y, EvTextW, 14); y += 18; }
            y = Mathf.Max(y + 10, h - 14 - 32 * n);
            foreach (var c in ev.Choices)
            {
                var ch = c;
                B(box, ch.Label, EvTextX, y, EvTextW, 26, () =>
                {
                    string got = choose(ch);
                    Result(ev, ch.Result, got, done);
                });
                y += 32;
            }
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoClick(() => { string got = choose(ev.Choices[0]); Result(ev, ev.Choices[0].Result, got, done); }));
        }

        void Result(TowerEvent ev, string result, string got, Action done)
        {
            const int h = 200;
            var box = Open(EvW, h);
            EventArt(box, ev, 14, 14, EvArtW, h - 28);
            T(box, ev.Title, Ui.Big, 'h', EvTextX, 16, EvTextW, 16);
            Fill(box, 'h', 0.35f, EvTextX, 36, EvTextW, 1);
            T(box, string.IsNullOrEmpty(result) ? "……" : result, Ui.Small, '7', EvTextX, 48, EvTextW, 40, TextAlignmentOptions.TopLeft, wrap: true);
            if (got != null) T(box, got, Ui.Small, 'B', EvTextX, 96, EvTextW, 30, TextAlignmentOptions.TopLeft, wrap: true);
            B(box, "계속", EvTextX + (EvTextW - 120) / 2, h - 44, 120, 26, () => { Close(); done?.Invoke(); });
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoClick(() => { Close(); done?.Invoke(); }));
        }

        // ───────────── 아티팩트 셋 중 하나 ─────────────


        public void ChooseArtifact(List<ArtifactDef> offer, Action<ArtifactDef> picked)
        {
            int w = 150, gap = 12, total = offer.Count * w + (offer.Count - 1) * gap;
            var box = Open(total + 40, 226);
            T(box, "아티팩트를 하나 고른다 (이 판에서만)", Ui.Big, 'h', 20, 14, total, 16);
            for (int i = 0; i < offer.Count; i++)
            {
                var a = offer[i];
                int x = 20 + i * (w + gap);
                var card = Ui.Panel(box, "Card", dark: false, raycast: false).rectTransform.Place(x, 42, w, 136);
                LootPanel.Icon(card, LootPanel.RelicArt(a.Id), (w - 64) / 2, 6, 64, 64, 2); // 아이콘 2배(Cainos → 우리 팔레트)
                T(card, a.Name, Ui.Small, Rarity.Col(a.Rarity), 8, 74, w - 16, 14, TextAlignmentOptions.Midline);
                T(card, Rarity.Name(a.Rarity), Ui.Small, Rarity.Col(a.Rarity), 8, 90, w - 16, 12, TextAlignmentOptions.Midline);
                T(card, a.Desc, Ui.Small, '7', 8, 106, w - 16, 28, TextAlignmentOptions.Top, wrap: true);
                B(box, "고른다", x + 15, 186, w - 30, 26, () => { Close(); picked?.Invoke(a); });
            }
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoClick(() => { Close(); picked?.Invoke(offer[0]); }));
        }


        // ───────────── 카드 셋 중 하나(사용자 11-30) ─────────────

        public void ChooseCard(List<CardDef> offer, Action<CardDef> picked)
        {
            int w = 164, gap = 12, total = offer.Count * w + (offer.Count - 1) * gap;
            var box = Open(total + 40, 316);
            T(box, "카드를 하나 고른다 (이 판에서만)", Ui.Big, 'h', 20, 14, total, 16);
            for (int i = 0; i < offer.Count; i++)
            {
                var d = offer[i];
                int x = 20 + i * (w + gap);
                var card = Ui.Panel(box, "Card", dark: false, raycast: false).rectTransform.Place(x, 42, w, 228);
                var cw = CardWidget.Create(card, d, null, (w - CardWidget.W) / 2, 8);
                var cg = cw.GetComponent<CanvasGroup>();
                if (cg != null) { cg.blocksRaycasts = false; cg.interactable = false; }
                Destroy(cw);
                T(card, $"{Rarity.Name(d.Rarity)} · {d.TreeName}", Ui.Small, Rarity.Col(d.Rarity), 8, 110, w - 16, 12, TextAlignmentOptions.Midline);
                T(card, CardText.Get(d).Long, Ui.Small, '7', 8, 128, w - 16, 96, TextAlignmentOptions.TopLeft, wrap: true);
                B(box, "고른다", x + 20, 278, w - 40, 26, () => { Close(); picked?.Invoke(d); });
            }
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoClick(() => { Close(); picked?.Invoke(offer[0]); }));
        }

        // 쉼터 패 고르기 · 출근 조건 · 노점 = TowerPanelDeco.cs(12-08 디자인 다듬기)

        // ───────────── 갈래 고르기(사용자 11-30 "보여 주고 → 고르고 → 확정") ─────────────

        /// <summary>갈래 카드 하나: 칸 id · 종류 이름 · 내용 힌트 · 길 방향 · 색.</summary>
        public sealed class PathOption { public string Id, Kind, Detail, Side; public char Col; }

        RectTransform _bar, _go;
        readonly List<(RectTransform rt, Image bg, Image edge, PathOption o)> _cards = new List<(RectTransform, Image, Image, PathOption)>();
        int _sel = -1, _hover = -1;
        float _barAt;
        /// <summary>마우스를 올린 칸(없으면 null) · 고른 칸 · 확정한 칸.</summary>
        public Action<string> Hovered, Selected, Confirmed;
        public bool Choosing => _bar != null;
        public string SelectedId => _sel >= 0 && _sel < _cards.Count ? _cards[_sel].o.Id : null;

        const int CardW = 168, CardH = 74, CardGap = 14, BarY = 420;

        public void ShowPaths(List<PathOption> opts)
        {
            ClosePaths();
            _bar = Ui.Rect("Paths", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            _bar.SetAsFirstSibling(); // 이벤트 창보다 아래
            int total = opts.Count * CardW + (opts.Count - 1) * CardGap, x0 = (Layout.UiW - total) / 2;
            var head = Ui.Text(_bar, "Head", "갈래를 고른다", Ui.Small, Palette.K('6'), TextAlignmentOptions.Midline).WithShadow();
            head.rectTransform.Place(x0, BarY - 20, total, 14);
            for (int i = 0; i < opts.Count; i++)
            {
                var o = opts[i];
                int idx = i;
                var rt = Ui.Rect("Card_" + o.Id, _bar).Place(x0 + i * (CardW + CardGap), BarY, CardW, CardH);
                rt.gameObject.AddComponent<CanvasGroup>();
                var edge = Ui.Image(rt, "Edge", Placeholder.White(), (Color)Palette.K(o.Col), raycast: false);
                edge.rectTransform.Place(0, 0, CardW, CardH);
                var bg = Ui.Image(rt, "Bg", Placeholder.White(), (Color)Palette.A('0', 0.88f), raycast: true);
                bg.rectTransform.Place(2, 2, CardW - 4, CardH - 4);
                Ui.Image(rt, "Band", Placeholder.White(), (Color)Palette.A(o.Col, 0.85f)).rectTransform.Place(2, 2, CardW - 4, 20);
                Ui.Text(rt, "Key", (i + 1).ToString(), Ui.Small, Palette.K('0'), TextAlignmentOptions.Midline).rectTransform.Place(6, 5, 12, 14);
                Ui.Text(rt, "Kind", o.Kind, Ui.Small, Palette.K('0'), TextAlignmentOptions.MidlineLeft).rectTransform.Place(22, 5, CardW - 30, 14);
                Ui.Text(rt, "Detail", o.Detail, Ui.Small, Palette.K('7'), TextAlignmentOptions.MidlineLeft).rectTransform.Place(10, 28, CardW - 20, 14);
                Ui.Text(rt, "Side", o.Side, Ui.Small, Palette.K('4'), TextAlignmentOptions.MidlineLeft).rectTransform.Place(10, 48, CardW - 20, 14);
                var click = bg.gameObject.AddComponent<UiClick>();
                click.Left = () => { if (_sel == idx) Confirm(); else Select(idx); };
                click.Double = () => { Select(idx); Confirm(); };
                click.Right = () => Select(-1);
                click.Hover = on => Hover(on ? idx : (_hover == idx ? -1 : _hover));
                _cards.Add((rt, bg, edge, o));
            }
            _go = Ui.Rect("Go", _bar).Place((Layout.UiW - 200) / 2, BarY + CardH + 10, 200, 26);
            var goBtn = Ui.Button(_go, "GoBtn", "이 길로 간다  (Space)", Confirm, "ui_button_start");
            goBtn.GetComponent<RectTransform>().Place(0, 0, 200, 26);
            _go.gameObject.SetActive(false);
            _barAt = Time.unscaledTime;
            _sel = _hover = -1;
            AudioManager.SfxOr("sfx_ui_open", "sfx_card_place", 0.5f);
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoPath());
        }

        System.Collections.IEnumerator AutoPath()
        {
            var bar = _bar;
            yield return new WaitForSeconds(0.9f);
            if (_bar != bar || _bar == null) yield break;
            Select(0);
            yield return new WaitForSeconds(0.9f);
            if (_bar == bar && _bar != null) Confirm();
        }

        public void ClosePaths()
        {
            if (_bar != null) Destroy(_bar.gameObject);
            _bar = null; _go = null;
            _cards.Clear();
            _sel = _hover = -1;
        }

        void Hover(int i)
        {
            if (_hover == i) return;
            _hover = i;
            if (i >= 0) AudioManager.SfxOr("sfx_ui_hover", "sfx_ui_click", 0.35f);
            Hovered?.Invoke(i >= 0 ? _cards[i].o.Id : null);
        }

        /// <summary>고르기(-1 = 취소). 지도 표시를 눌러도 이리로 온다.</summary>
        public void Select(int i)
        {
            if (_bar == null || i >= _cards.Count) return;
            _sel = i;
            _go.gameObject.SetActive(i >= 0);
            AudioManager.SfxOr(i >= 0 ? "sfx_ui_select" : "sfx_ui_cancel", "sfx_ui_click", 0.6f);
            Selected?.Invoke(i >= 0 ? _cards[i].o.Id : null);
        }

        /// <summary>지도 위 표시를 눌렀을 때: 처음엔 고르기, 고른 것을 한 번 더 누르면 확정.</summary>
        public void SelectId(string id)
        {
            for (int i = 0; i < _cards.Count; i++)
                if (_cards[i].o.Id == id) { if (_sel == i) Confirm(); else Select(i); return; }
        }

        public void HoverId(string id)
        {
            int idx = -1;
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].o.Id == id) idx = i;
            Hover(idx);
        }

        public void Confirm()
        {
            if (_bar == null || _sel < 0) return;
            string id = _cards[_sel].o.Id;
            AudioManager.SfxOr("sfx_ui_confirm", "sfx_card_place", 0.7f);
            ClosePaths();
            Confirmed?.Invoke(id);
        }

        /// <summary>필드가 입력을 받을 수 있을 때마다 부름: 1·2·3 고르기, ←→ 옮기기, Space·Enter 확정.</summary>
        public void Keys()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (_bar == null || kb == null || _cards.Count == 0) return;
            if (kb.digit1Key.wasPressedThisFrame) Select(0);
            else if (kb.digit2Key.wasPressedThisFrame && _cards.Count > 1) Select(1);
            else if (kb.digit3Key.wasPressedThisFrame && _cards.Count > 2) Select(2);
            else if (kb.digit4Key.wasPressedThisFrame && _cards.Count > 3) Select(3); // 4갈래 틀(tower_e, 12-09)
            else if (kb.leftArrowKey.wasPressedThisFrame) Select(_sel <= 0 ? _cards.Count - 1 : _sel - 1);
            else if (kb.rightArrowKey.wasPressedThisFrame) Select((_sel + 1) % _cards.Count);
            else if ((kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) && _sel >= 0) Confirm();
        }

        bool _artOpen;

        void Update()
        {
            if (_artOpen && _box != null)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb != null && (kb.aKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) Close();
            }
            if (_box == null) _artOpen = false;
            if (_bar == null) return;
            // 아래에서 올라옴(0.18초) · 고른 카드는 6px 들림(테두리 금빛 깜빡임) · 올린 카드 2px · 고른 게 있으면 나머지는 흐리게
            float k = Mathf.Clamp01((Time.unscaledTime - _barAt) / 0.18f);
            float slide = 1f - (1f - k) * (1f - k);
            int total = _cards.Count * CardW + (_cards.Count - 1) * CardGap, x0 = (Layout.UiW - total) / 2;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                int lift = i == _sel ? 6 : i == _hover ? 2 : 0;
                c.rt.Place(x0 + i * (CardW + CardGap), Mathf.Round(BarY + (1f - slide) * 60f - lift), CardW, CardH);
                float pulse = i == _sel ? 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 8f) : 1f;
                c.edge.color = i == _sel ? new Color(1f, 0.85f, 0.4f, pulse) : i == _hover ? (Color)Palette.K('7') : (Color)Palette.K(c.o.Col);
                c.rt.GetComponent<CanvasGroup>().alpha = (_sel < 0 || i == _sel || i == _hover ? 1f : 0.55f) * slide;
            }
        }

        // ───────────── 아티팩트 보기(사용자 11-30) ─────────────

        public void ShowArtifacts(TowerRun r, HeroGear total)
        {
            var arts = new List<ArtifactDef>();
            if (r != null) foreach (var id in r.Artifacts) { var a = Artifacts.Get(id); if (a != null) arts.Add(a); }
            int rows = Mathf.Max(1, arts.Count);
            bool cards = r != null && r.Cards.Count > 0;
            var box = Open(460, 120 + 34 * rows + (cards ? 22 : 0));
            T(box, $"아티팩트 {arts.Count}개 — 이 판에서만", Ui.Big, 'h', 20, 14, 420, 16);
            var sum = new List<string>();
            if (total.Atk != 0) sum.Add($"공격력 +{total.Atk}");
            if (total.Block != 0) sum.Add($"막기 카드 방어도 +{total.Block}");
            if (total.CritChance != 0) sum.Add($"치명타 {total.CritChance}% · +{total.CritDamage}%");
            if (total.TurnBlock != 0) sum.Add($"매 턴 방어도 {total.TurnBlock}");
            if (total.DmgReduce != 0) sum.Add($"받는 피해 -{total.DmgReduce}");
            if (total.MaxHp != 0) sum.Add($"최대 HP +{total.MaxHp}");
            if (total.ChainFlat != 0) sum.Add($"사슬 +{total.ChainFlat}");
            if (total.ClashTime > 0.01f) sum.Add($"경합 +{total.ClashTime:0.0}초");
            T(box, sum.Count > 0 ? "합계(장비 포함): " + string.Join(" · ", sum) : "합계: 없음", Ui.Small, 'B', 20, 40, 420, 14);
            int y = 64;
            if (arts.Count == 0) { T(box, "아직 없다. 적을 이기면 셋 중 하나를 고른다.", Ui.Small, '4', 20, y, 420, 14); y += 18; }
            foreach (var a in arts)
            {
                Ui.Image(box, "IconBg", Placeholder.White(), (Color)Palette.A('0', 0.4f)).rectTransform.Place(20, y, 32, 32);
                LootPanel.Icon(box, LootPanel.RelicArt(a.Id), 20, y, 32, 32);
                T(box, a.Name, Ui.Small, Rarity.Col(a.Rarity), 60, y + 9, 140, 14);
                T(box, a.Desc, Ui.Small, '7', 200, y + 9, 240, 14);
                y += 34;
            }
            if (cards)
            {
                var names = new List<string>();
                foreach (var id in r.Cards) names.Add(Cards.Get(id)?.Name ?? id);
                T(box, "이 판 카드: " + string.Join(", ", names), Ui.Small, '6', 20, y + 4, 420, 14);
                y += 22;
            }
            B(box, "닫기 (A)", 170, y + 10, 120, 26, Close);
            _artOpen = true;
        }

        // ───────────── 계단 · 기록 ─────────────

        public void Stairs(int floor, string status, Action up, Action leave)
        {
            var box = Open(400, 150);
            T(box, $"{floor}층 계단", Ui.Big, 'h', 20, 14, 360, 16);
            T(box, status, Ui.Small, '7', 20, 42, 360, 14);
            T(box, StoryDb.Text("menu_tower_return_body", "가방째 마을로 돌아가요.") + " · 오를수록 좋은 것이 나와요.", Ui.Small, '4', 20, 62, 360, 14);
            B(box, $"{StoryDb.Text("menu_tower_up", "위층으로")} ({floor + 1}층)", 20, 104, 170, 28, () => { Close(); up?.Invoke(); });
            B(box, StoryDb.Text("menu_tower_return", "귀환석을 쓴다"), 210, 104, 170, 28, () => { Close(); leave?.Invoke(); });
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoClick(() => { Close(); up?.Invoke(); }));
        }

        public void Record(string title, string[] lines, Action done)
        {
            var box = Open(400, 84 + 18 * lines.Length);
            T(box, title, Ui.Big, 'h', 20, 14, 360, 16);
            int y = 42;
            foreach (var l in lines) { T(box, l, Ui.Small, '7', 20, y, 360, 14); y += 18; }
            B(box, "확인", 140, y + 8, 120, 26, () => { Close(); done?.Invoke(); });
        }

        System.Collections.IEnumerator AutoClick(Action a)
        {
            var mine = _box;
            yield return new WaitForSeconds(1.2f);
            if (_box == mine && _box != null) a();
        }
    }
}
