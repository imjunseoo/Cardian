using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 소지품 창(UI_SPEC 13-1, I): 이야기 물건을 보기만 한다. 창 (240,84,480,372) 고정, 5줄/쪽.
    /// 줄 = 그림 칸(ui_items/&lt;물건&gt;) · 이름 · "새" · 수량(장·송이) · 한 줄 설명. 무엇이 들어 있는지는 Ch1.Items.
    /// 좌표 주석의 절대 좌표 − (240, 84) = 창 안 좌표.
    /// </summary>
    public sealed class ItemsPanel : MonoBehaviour
    {
        public bool IsOpen => _rt != null && _rt.gameObject.activeSelf;
        /// <summary>[덱 Tab] 또는 Tab 키: 이 창을 닫고 덱 인벤토리를 연다.</summary>
        public Action DeckRequested;

        RectTransform _root, _rt, _panel, _rows;
        TextMeshProUGUI _page, _empty;
        Button _prev, _next;
        Image _prevIcon, _nextIcon;
        GameState _s;
        List<Ch1.ItemRow> _items;
        Action<bool> _dim;
        Action _onClose;
        int _openFrame, _pageIndex;
        const int PerPage = 5;
        GameAssets A => GameAssets.Instance;

        public static ItemsPanel Create(RectTransform root, Action<bool> dim)
        {
            var p = root.gameObject.AddComponent<ItemsPanel>();
            p._root = root; p._dim = dim;
            p.Build();
            return p;
        }

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        Button Btn(Transform p, string label, int x, int y, int w, int h, Action onClick)
        {
            var b = Ui.Button(p, "Btn", label, () => { AudioManager.Sfx("sfx_ui_click", 0.6f); onClick(); }, "ui_button", Ui.Small);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, w, h, sliced: true, canvasH: 20);
            var lab = b.transform.Find("Label");
            if (lab != null) ((RectTransform)lab).Place(0, (h - 12) / 2, w, 12);
            return b;
        }

        void Build()
        {
            _rt = Ui.Rect("Items", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            var s = A.UiSprite("ui_dialog");
            var img = s != null ? Ui.Image(_rt, "Panel", s) : Ui.Panel(_rt, "Panel", dark: true);
            img.raycastTarget = true;
            _panel = img.rectTransform.Place(240, 84, 480, 372);
            img.gameObject.AddComponent<UiClick>().Right = Close; // 우클릭 = 닫기
            T(_panel, "소지품", Ui.Big, '7', 16, 14, 120, 14).WithShadow();
            Btn(_panel, "덱 Tab", 370, 12, 64, 18, () => { Close(); DeckRequested?.Invoke(); });
            Btn(_panel, "×", 444, 12, 18, 18, Close);
            Ui.Image(_panel, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(16, 36, 448, 1);
            _rows = Ui.Rect("Rows", _panel).Place(0, 0, 480, 372);
            _empty = T(_panel, StoryDb.Text("menu_items_empty", "아직 가진 것이 없다."), Ui.Small, '5', 0, 178, 480, 12, TextAlignmentOptions.Midline);
            _prev = Btn(_panel, "<", 196, 330, 24, 20, () => Turn(-1));
            _page = T(_panel, "", Ui.Small, '5', 224, 334, 32, 12, TextAlignmentOptions.Midline);
            _next = Btn(_panel, ">", 260, 330, 24, 20, () => Turn(+1));
            _prevIcon = HomeArt.PageIcon(_prev, true);
            _nextIcon = HomeArt.PageIcon(_next, false);
            T(_panel, "I·Esc: 닫기 · Tab: 덱", Ui.Tiny, '5', 16, 354, 448, 10);
            _rt.gameObject.SetActive(false);
        }

        public void Open(GameState s, Action onClose = null)
        {
            _s = s; _onClose = onClose;
            _items = Ch1.Items(s);
            _pageIndex = 0;
            _openFrame = Time.frameCount;
            _rt.gameObject.SetActive(true);
            _rt.SetAsLastSibling();
            _dim?.Invoke(true);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
            Rebuild();
        }

        int Pages => Mathf.Max(1, (_items.Count + PerPage - 1) / PerPage);

        void Turn(int d)
        {
            int p = Mathf.Clamp(_pageIndex + d, 0, Pages - 1);
            if (p == _pageIndex) return;
            _pageIndex = p;
            Rebuild();
        }

        void Rebuild()
        {
            foreach (Transform c in _rows) Destroy(c.gameObject);
            _empty.gameObject.SetActive(_items.Count == 0);
            bool paged = Pages > 1;
            _prev.gameObject.SetActive(paged); _next.gameObject.SetActive(paged); _page.gameObject.SetActive(paged);
            HomeArt.SetPage(_prev, _prevIcon, _pageIndex > 0); HomeArt.SetPage(_next, _nextIcon, _pageIndex < Pages - 1);
            _page.text = $"{_pageIndex + 1} / {Pages}";
            for (int r = 0; r < PerPage; r++)
            {
                int i = _pageIndex * PerPage + r;
                if (i >= _items.Count) break;
                var it = _items[i];
                var line = StoryDb.Get(it.TextId) ?? StoryDb.Get(it.Id);
                string name = line != null && line.t.Length > 0 ? line.t[0] : it.Id;
                int paren = name.IndexOf(" (", StringComparison.Ordinal); // "빈 패 (2장째)" → "빈 패"
                if (paren > 0) name = name.Substring(0, paren);
                string desc = line != null && line.t.Length > 1 ? line.t[1] : "";
                int y = 44 + 56 * r; // 줄 (256, 128 + 56i, 448, 52)
                var row = Ui.Image(_rows, "Row", Placeholder.White(), new Color(0f, 0f, 0f, 0f), raycast: true);
                row.rectTransform.Place(16, y, 448, 52);
                var cellN = HomeArt.Cell("normal"); var cellH = HomeArt.Cell("hover");
                var cell = cellN != null ? Ui.Image(_rows, "Cell", cellN) : Ui.Panel(_rows, "Cell", dark: true);
                cell.rectTransform.Place(20, y + 4, 44, 44);
                var art = A.Sprite("ui_items/" + it.Id.Substring("item_".Length));
                if (art != null) Ui.PlaceSprite(Ui.Image(_rows, "Art", art), 26, y + 10, 32, 32);
                var nameT = T(_rows, name, Ui.Big, '7', 76, y + 9, 260, 14);
                if (!_s.Has("seen:" + it.Id))
                {
                    int nw = Mathf.CeilToInt(nameT.GetPreferredValues(name).x);
                    T(_rows, "새", Ui.Small, 'h', 76 + nw + 6, y + 10, 20, 12);
                }
                string qty = it.Unit != null ? $"{it.Count}{it.Unit}" : it.Count > 1 ? $"×{it.Count}" : "";
                T(_rows, qty, Ui.Small, '7', 360, y + 10, 96, 12, TextAlignmentOptions.MidlineRight);
                T(_rows, desc, Ui.Small, '6', 76, y + 29, 380, 12);
                if (r < PerPage - 1 && i < _items.Count - 1) Ui.Image(_rows, "Sep", Placeholder.White(), (Color)Palette.K('2')).rectTransform.Place(76, y + 53, 388, 1);
                var hover = row.gameObject.AddComponent<UiClick>();
                hover.Right = Close;
                hover.Hover = on =>
                {
                    if (row == null) return;
                    row.color = on ? (Color)Palette.K('a') : new Color(0f, 0f, 0f, 0f);
                    nameT.color = Palette.K(on ? 'B' : '7');
                    if (cellH != null) cell.sprite = on ? cellH : cellN;
                };
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            foreach (var it in _items) _s.Flags.Add("seen:" + it.Id); // "새" 표시는 창을 닫으면 지운다
            _rt.gameObject.SetActive(false);
            _dim?.Invoke(false);
            AudioManager.SfxOr("sfx_menu_close", "sfx_card_return", 0.7f);
            var cb = _onClose; _onClose = null;
            cb?.Invoke();
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openFrame) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.iKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) Close();
            else if (kb.tabKey.wasPressedThisFrame) { Close(); DeckRequested?.Invoke(); }
            var ms = Mouse.current;
            if (ms != null && Pages > 1) { float w = ms.scroll.ReadValue().y; if (w > 0.01f) Turn(-1); else if (w < -0.01f) Turn(+1); }
        }
    }
}
