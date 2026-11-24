using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>클릭 받는 칸: 좌클릭·우클릭·더블클릭·마우스 올림.</summary>
    public sealed class UiClick : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action Left, Right, Double;
        public Action<bool> Hover;
        float _last = -1f;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) { Right?.Invoke(); return; }
            if (e.button != PointerEventData.InputButton.Left) return;
            bool dbl = Time.unscaledTime - _last < 0.3f;
            _last = dbl ? -1f : Time.unscaledTime;
            if (dbl && Double != null) Double(); else Left?.Invoke();
        }

        public void OnPointerEnter(PointerEventData e) => Hover?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => Hover?.Invoke(false);
    }

    /// <summary>
    /// 덱 인벤토리(UI_SPEC 11-2, Tab): 왼쪽 보유 카드(종류마다 한 칸, "덱 k / n"), 오른쪽 위 지금 덱, 오른쪽 아래 카드 상세 + 한 줄 설명.
    /// 좌클릭 = 고르기, 더블클릭·우클릭 = 넣기, 덱 줄 우클릭·[−] = 빼기. 10~20장. 10장 미만으로 닫으면 경고창.
    /// </summary>
    public sealed class DeckInventory : MonoBehaviour
    {
        public bool IsOpen => _rt != null && _rt.gameObject.activeSelf;

        RectTransform _rt, _grid, _rows, _detail, _warn;
        TextMeshProUGUI _total, _deckCount, _warnBody1, _warnBody2;
        readonly TextMeshProUGUI[] _kindCount = new TextMeshProUGUI[4];
        readonly Button[] _tabs = new Button[5];
        readonly TextMeshProUGUI[] _tabLabels = new TextMeshProUGUI[5];
        GameState _s;
        List<string> _snapshot;
        string _sel, _hover;
        int _filter;
        Action _onClose;
        int _openFrame;
        GameAssets A => GameAssets.Instance;

        static readonly string[] Kinds = { "공격", "강화", "방어", "회복" };
        static readonly string[] KindIcons = { "sword", "rune", "block", "heart" };
        static readonly char[] KindColors = { 'l', 'h', 'q', 'w' };
        static readonly string[] Filters = { "전체", "공격", "강화", "방어", "회복" };

        public static DeckInventory Create(RectTransform root)
        {
            var d = root.gameObject.AddComponent<DeckInventory>();
            d.Build(root);
            return d;
        }

        static int KindIndex(CardDef c) => Mathf.Max(0, Array.IndexOf(Kinds, CardText.Get(c).Kind));

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        Image Panel(Transform p, string name, string art, int x, int y, int w, int h)
        {
            var s = A.UiSprite(art);
            var img = s != null ? Ui.Image(p, name, s) : Ui.Panel(p, name, dark: true);
            img.rectTransform.Place(x, y, w, h);
            return img;
        }

        Button Btn(Transform p, string label, int x, int y, int w, int h, Action onClick, float size, out TextMeshProUGUI lab)
        {
            var b = Ui.Button(p, "Btn", label, () => { onClick(); }, "ui_button", size);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, w, h, sliced: true, canvasH: 20);
            var l = b.transform.Find("Label");
            lab = l != null ? l.GetComponent<TextMeshProUGUI>() : null;
            int th = size >= Ui.Big ? 14 : 12;
            if (l != null) ((RectTransform)l).Place(0, (h - th) / 2 - 1, w, th);
            return b;
        }

        void Build(RectTransform root)
        {
            _rt = Ui.Rect("DeckInventory", root).Place(0, 0, Layout.UiW, Layout.UiH);
            Ui.Image(_rt, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);

            // ── 보유 카드(왼쪽)
            Panel(_rt, "Owned", "ui_panel_inventory", 12, 12, 588, 516);
            T(_rt, "보유 카드", Ui.Big, '7', 22, 19, 120, 14);
            _total = T(_rt, "", Ui.Small, '8', 440, 20, 150, 12, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                _tabs[i] = Btn(_rt, Filters[i], 24 + 56 * i, 42, 52, 18, () => { _filter = k; AudioManager.Sfx("sfx_ui_click", 0.6f); Refresh(); }, Ui.Small, out _tabLabels[i]);
            }
            _grid = Ui.Rect("Grid", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            T(_rt, "좌클릭: 고르기 · 더블클릭·우클릭: 넣기/빼기 · Tab·Esc: 닫기", Ui.Tiny, '5', 24, 500, 564, 10);

            // ── 덱(오른쪽 위)
            Panel(_rt, "Deck", "ui_panel_deck", 608, 12, 340, 300);
            T(_rt, "덱", Ui.Big, '7', 618, 19, 40, 14);
            _deckCount = T(_rt, "", Ui.Big, '7', 780, 19, 136, 14, TextAlignmentOptions.MidlineRight);
            Btn(_rt, "×", 922, 17, 18, 18, TryClose, Ui.Small, out _);
            for (int i = 0; i < 4; i++)
            {
                var sp = A.Icon(KindIcons[i]);
                var ic = Ui.Image(_rt, "Icon", sp);
                Ui.PlaceSprite(ic, 618 + 80 * i, 42, 16, 16);
                ic.enabled = sp != null;
                _kindCount[i] = T(_rt, "", Ui.Small, '7', 636 + 80 * i, 44, 56, 12);
            }
            Ui.Image(_rt, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(618, 62, 320, 1);
            _rows = Ui.Rect("Rows", _rt).Place(0, 0, Layout.UiW, Layout.UiH);

            // ── 상세(오른쪽 아래)
            Panel(_rt, "Detail", "ui_panel_portrait", 608, 320, 340, 208);
            _detail = Ui.Rect("DetailBody", _rt).Place(0, 0, Layout.UiW, Layout.UiH);

            // ── 경고창(10장 미만으로 닫으려 할 때)
            _warn = Ui.Rect("Warn", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            Ui.Image(_warn, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.6f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            Panel(_warn, "Box", "ui_dialog", 330, 200, 300, 136);
            T(_warn, "덱이 10장보다 적어요", Ui.Big, 'm', 330, 216, 300, 14, TextAlignmentOptions.Midline);
            _warnBody1 = T(_warn, "", Ui.Small, '7', 330, 240, 300, 12, TextAlignmentOptions.Midline);
            _warnBody2 = T(_warn, "", Ui.Small, '7', 330, 254, 300, 12, TextAlignmentOptions.Midline);
            Btn(_warn, "계속 고치기", 344, 292, 132, 26, () => { AudioManager.Sfx("sfx_ui_click"); _warn.gameObject.SetActive(false); }, Ui.Big, out _);
            Btn(_warn, "처음대로", 484, 292, 132, 26, () =>
            {
                _s.Deck.Clear(); _s.Deck.AddRange(_snapshot); // 연 순간의 덱으로 되돌리고 닫음
                _warn.gameObject.SetActive(false);
                Close();
            }, Ui.Big, out _);
            _warn.gameObject.SetActive(false);
            _rt.gameObject.SetActive(false);
        }

        // ───────────────────────── 열기 · 닫기 ─────────────────────────

        public void Open(GameState s, Action onClose)
        {
            _s = s; _onClose = onClose;
            _snapshot = new List<string>(s.Deck);
            _sel = null; _hover = null; _filter = 0;
            _openFrame = Time.frameCount;
            _rt.gameObject.SetActive(true);
            _rt.SetAsLastSibling();
            _warn.gameObject.SetActive(false);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
            Refresh();
        }

        void TryClose()
        {
            if (_s.Deck.Count < GameState.DeckMin)
            {
                _warnBody1.text = $"지금 {_s.Deck.Count}장이에요.";
                _warnBody2.text = $"{GameState.DeckMin - _s.Deck.Count}장 더 넣어야 출발할 수 있어요.";
                _warn.gameObject.SetActive(true);
                _warn.SetAsLastSibling();
                AudioManager.SfxOr("sfx_clash_fail", "sfx_card_return", 0.5f);
                return;
            }
            Close();
        }

        void Close()
        {
            _rt.gameObject.SetActive(false);
            AudioManager.SfxOr("sfx_menu_close", "sfx_card_return", 0.7f);
            var cb = _onClose; _onClose = null;
            cb?.Invoke();
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openFrame) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
            {
                if (_warn.gameObject.activeSelf) _warn.gameObject.SetActive(false); else TryClose();
            }
        }

        // ───────────────────────── 조작 ─────────────────────────

        public void Select(string id) { _sel = id; Refresh(); }

        public void Add(string id)
        {
            _sel = id;
            if (_s.AddToDeck(id)) AudioManager.SfxOr("sfx_deck_add", "sfx_card_place");
            Refresh();
        }

        public void Remove(string id)
        {
            _sel = id;
            if (_s.RemoveFromDeck(id, enforceMin: false)) AudioManager.SfxOr("sfx_deck_remove", "sfx_card_return"); // 닫을 때 장수를 검사한다
            Refresh();
        }

        public void DebugTryClose() => TryClose();

        // ───────────────────────── 그리기 ─────────────────────────

        List<string> OwnedSorted()
        {
            var ids = new List<string>();
            foreach (var c in Cards.All) if (_s.OwnedCount(c.Id) > 0) ids.Add(c.Id);
            ids.Sort((a, b) =>
            {
                int ka = KindIndex(Cards.Get(a)), kb = KindIndex(Cards.Get(b));
                return ka != kb ? ka.CompareTo(kb) : Array.IndexOf(Cards.All, Cards.Get(a)).CompareTo(Array.IndexOf(Cards.All, Cards.Get(b)));
            });
            return ids;
        }

        static void Clear(RectTransform rt) { foreach (Transform t in rt) Destroy(t.gameObject); }

        /// <summary>보이기만 하는 카드(끌기·호버 없음).</summary>
        CardWidget ViewCard(Transform parent, CardDef def, int x, int y)
        {
            var w = CardWidget.Create(parent, def, null, x, y);
            var cg = w.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            var go = w.gameObject;
            Destroy(w);
            return w;
        }

        void Refresh()
        {
            var owned = OwnedSorted();
            int totalCards = 0;
            foreach (var id in owned) totalCards += _s.OwnedCount(id);
            _total.text = $"카드 {totalCards}장 · {owned.Count}종";

            for (int i = 0; i < 5; i++)
            {
                bool on = i == _filter;
                if (_tabLabels[i] != null) _tabLabels[i].color = Palette.K(on ? 'W' : '7');
                var sp = A.UiSprite("ui_button", on ? "ui_button/hover" : "ui_button/normal", "ui_button");
                if (sp != null) _tabs[i].GetComponent<Image>().sprite = sp;
            }

            // 보유 카드 칸: 종류(id)마다 한 칸
            Clear(_grid);
            int k = 0;
            foreach (var id in owned)
            {
                var def = Cards.Get(id);
                if (_filter > 0 && KindIndex(def) != _filter - 1) continue;
                if (k >= 21) break; // 한 쪽 21칸(지금 카드 수로는 넘지 않음 — 쪽 넘김은 카드가 늘면)
                int x = 30 + 80 * (k % 7), y = 68 + 120 * (k / 7);
                string cid = id;
                if (cid == _sel || cid == _hover)
                {
                    var hl = A.Sprite("ui_card_hl/" + (cid == _sel ? "select" : "hover"));
                    var hi = Ui.Image(_grid, "Hl", hl != null ? hl : Placeholder.Outline(80, 104, Palette.Accent));
                    if (hl != null) Ui.PlaceSprite(hi, x - 4, y - 4, 80, 104); else hi.rectTransform.Place(x - 4, y - 4, 80, 104);
                }
                ViewCard(_grid, def, x, y);
                int inDeck = _s.InDeck(id), have = _s.OwnedCount(id);
                T(_grid, $"덱 {inDeck} / {have}", Ui.Small, inDeck == have ? 'B' : inDeck == 0 ? '3' : '7', x, y + 100, 72, 12, TextAlignmentOptions.Midline);
                var hit = Ui.Image(_grid, "Hit", Placeholder.White(), new Color(0, 0, 0, 0), raycast: true);
                hit.rectTransform.Place(x, y, 72, 112);
                var click = hit.gameObject.AddComponent<UiClick>();
                click.Left = () => { AudioManager.Sfx("sfx_card_pick", 0.6f); Select(cid); };
                click.Double = () => Add(cid);
                click.Right = () => Add(cid);
                k++;
            }

            // 덱 줄: 카드마다 한 줄(×n)
            Clear(_rows);
            int n = _s.Deck.Count;
            _deckCount.text = $"{n} / {GameState.DeckMax}장";
            _deckCount.color = Palette.K(n < GameState.DeckMin || n > GameState.DeckMax ? 'm' : '7');
            var kindTotals = new int[4];
            int j = 0;
            foreach (var id in owned)
            {
                int c = _s.InDeck(id);
                var def = Cards.Get(id);
                kindTotals[KindIndex(def)] += c;
                if (c == 0 || j >= 12) continue;
                int ry = 68 + 18 * j;
                string cid = id;
                bool sel = cid == _sel;
                var bg = Ui.Image(_rows, "Row", Placeholder.White(), sel ? (Color)Palette.K('o') : new Color(0, 0, 0, 0), raycast: true);
                bg.rectTransform.Place(616, ry, 324, 18);
                var rc = bg.gameObject.AddComponent<UiClick>();
                rc.Left = () => { AudioManager.Sfx("sfx_card_pick", 0.6f); Select(cid); };
                rc.Right = () => Remove(cid);
                Ui.Image(_rows, "Bar", Placeholder.White(), (Color)Palette.K(KindColors[KindIndex(def)])).rectTransform.Place(618, ry + 3, 4, 12);
                T(_rows, def.Name, Ui.Small, sel ? 'x' : '7', 628, ry + 3, 200, 12);
                T(_rows, "×" + c, Ui.Small, '7', 852, ry + 3, 40, 12, TextAlignmentOptions.MidlineRight);
                Btn(_rows, "−", 902, ry + 1, 16, 16, () => Remove(cid), Ui.Small, out _);
                j++;
            }
            for (int i = 0; i < 4; i++)
            {
                _kindCount[i].text = $"{Kinds[i]} {kindTotals[i]}";
                _kindCount[i].color = Palette.K(kindTotals[i] == 0 ? '3' : '7');
            }

            // 상세
            Clear(_detail);
            var d = Cards.Get(_sel);
            if (d == null)
            {
                T(_detail, "카드를 고르면 설명이 보여요", Ui.Small, '5', 704, 400, 232, 12, TextAlignmentOptions.Midline);
                return;
            }
            var tx = CardText.Get(d);
            ViewCard(_detail, d, 620, 332);
            T(_detail, d.Name, Ui.Big, '7', 704, 332, 232, 14);
            var kindT = T(_detail, tx.Kind, Ui.Small, '7', 704, 350, 120, 12);
            kindT.color = Palette.KindText(d);
            T(_detail, $"보유 {_s.OwnedCount(d.Id)} · 덱 {_s.InDeck(d.Id)}", Ui.Small, '5', 816, 350, 120, 12, TextAlignmentOptions.MidlineRight);
            var longT = T(_detail, tx.Long ?? d.Desc, Ui.Small, '7', 704, 368, 232, 26, TextAlignmentOptions.TopLeft);
            longT.textWrappingMode = TextWrappingModes.Normal;
            longT.lineSpacing = 6f;
            T(_detail, tx.BonusLong ?? "", Ui.Small, '5', 704, 396, 232, 12);
            Ui.Image(_detail, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(704, 414, 232, 1);
            if (!string.IsNullOrEmpty(tx.Flavor)) T(_detail, "“" + tx.Flavor + "”", Ui.Small, '6', 704, 420, 232, 12); // 한 줄 설명은 여기서만
            var add = Btn(_detail, "덱에 넣기", 620, 490, 154, 26, () => Add(d.Id), Ui.Big, out var addL);
            add.interactable = _s.CanAddToDeck(d.Id);
            if (addL != null) addL.color = Palette.K(add.interactable ? '7' : '4');
            var rem = Btn(_detail, "덱에서 빼기", 782, 490, 154, 26, () => Remove(d.Id), Ui.Big, out var remL);
            rem.interactable = _s.InDeck(d.Id) > 0;
            if (remL != null) remL.color = Palette.K(rem.interactable ? '7' : '4');
        }
    }
}
