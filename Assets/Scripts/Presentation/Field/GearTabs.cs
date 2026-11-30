using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>탭 화면(UI_SPEC 16절) 공용 그리기 도우미.</summary>
    public static class MenuKit
    {
        static GameAssets A => GameAssets.Instance;

        public static TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        public static Image Panel(Transform p, string name, string art, int x, int y, int w, int h)
        {
            var s = A.UiSprite(art);
            var img = s != null ? Ui.Image(p, name, s) : Ui.Panel(p, name, dark: true);
            img.rectTransform.Place(x, y, w, h);
            return img;
        }

        public static Button Btn(Transform p, string label, int x, int y, int w, int h, Action onClick, float size, out TextMeshProUGUI lab)
        {
            var b = Ui.Button(p, "Btn", label, () => onClick(), "ui_button", size);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, w, h, sliced: true, canvasH: 20);
            var l = b.transform.Find("Label");
            lab = l != null ? l.GetComponent<TextMeshProUGUI>() : null;
            int th = size >= Ui.Big ? 14 : 12;
            if (l != null) ((RectTransform)l).Place(0, (h - th) / 2 - 1, w, th);
            return b;
        }

        public static void SetBtn(Button b, TextMeshProUGUI lab, bool on)
        {
            b.interactable = on;
            if (lab != null) lab.color = Palette.K(on ? '7' : '4');
        }

        /// <summary>칸 그림(ui_cell/태그) + 그 안 32×32 그림(+6, +6).</summary>
        public static Image Cell(Transform p, string tag, int x, int y, int size, Sprite art)
        {
            var cs = HomeArt.Cell(tag);
            var cell = cs != null ? Ui.Image(p, "Cell", cs) : Ui.Panel(p, "Cell", dark: true);
            cell.rectTransform.Place(x, y, size, size);
            if (art != null) Ui.PlaceSprite(Ui.Image(p, "Art", art), x + (size - 32) / 2, y + (size - 32) / 2, 32, 32);
            return cell;
        }

        public static Image Hit(Transform p, int x, int y, int w, int h)
        {
            var hit = Ui.Image(p, "Hit", Placeholder.White(), new Color(0, 0, 0, 0), raycast: true);
            hit.rectTransform.Place(x, y, w, h);
            return hit;
        }

        public static void Clear(RectTransform rt) { foreach (Transform t in rt) UnityEngine.Object.Destroy(t.gameObject); }

        public static Sprite ItemArt(string layer) => A.Sprite("ui_items/" + layer);
        public static Sprite EquipArt(string layer, EquipSlot? kind = null)
        {
            var s = A.Sprite("ui_equip/" + layer);
            if (s == null && kind.HasValue) s = A.Sprite("ui_equip/slot_" + (kind == EquipSlot.Weapon ? "weapon" : kind == EquipSlot.Coat ? "coat" : "acc"));
            return s;
        }

        public static string Signed(int v) => v > 0 ? "+" + v : v < 0 ? "−" + (-v) : "0";
        public static string SignedSec(float v) => Mathf.Abs(v) < 0.001f ? "0초" : (v > 0 ? "+" : "−") + Mathf.Abs(v).ToString("0.0") + "초";
    }

    // ═══════════════════════════ 가방 탭(16-2) ═══════════════════════════

    /// <summary>가방 탭: 왼쪽 목록(쓰는 것 → 이야기 물건), 오른쪽 상세 + [쓰기].</summary>
    public sealed class BagTab
    {
        sealed class Entry
        {
            public string Id, Name, Desc, Qty, Layer;
            public ConsumableDef Use;      // null = 이야기 물건
            public bool Pending;
        }

        /// <summary>쓰기 결과를 바깥에 알림: 쉬기(각인 부싯깃) = 화면을 닫고 쉬기.</summary>
        public Action RestRequested;
        /// <summary>HP 숫자 위에 "+n"(머리띠가 그림).</summary>
        public Action<int> Healed;

        RectTransform _rt, _rows, _detail;
        TextMeshProUGUI _total, _page, _empty;
        Button _prev, _next;
        Image _prevIcon, _nextIcon;
        readonly Button[] _filters = new Button[3];
        readonly TextMeshProUGUI[] _filterL = new TextMeshProUGUI[3];
        GameState _s;
        readonly List<Entry> _all = new List<Entry>();
        readonly List<Entry> _list = new List<Entry>();
        readonly List<List<(Entry e, int y, string head)>> _pages = new List<List<(Entry, int, string)>>();
        int _filter, _pageIndex, _sel;
        static readonly string[] FilterNames = { "전체", "쓰는 것", "이야기" };

        public RectTransform Root => _rt;

        public void Build(RectTransform parent)
        {
            _rt = Ui.Rect("Bag", parent).Place(0, 0, Layout.UiW, Layout.UiH);
            MenuKit.Panel(_rt, "List", "ui_panel_inventory", 12, 32, 560, 496);
            MenuKit.T(_rt, "가방", Ui.Big, '7', 22, 39, 120, 14);
            _total = MenuKit.T(_rt, "", Ui.Small, '8', 420, 40, 140, 12, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _filters[i] = MenuKit.Btn(_rt, FilterNames[i], 24 + 64 * i, 62, 60, 18, () => { _filter = k; _pageIndex = 0; _sel = 0; AudioManager.Sfx("sfx_ui_click", 0.6f); Refresh(); }, Ui.Small, out _filterL[i]);
            }
            _prev = MenuKit.Btn(_rt, "<", 476, 62, 24, 18, () => Turn(-1), Ui.Small, out _);
            _page = MenuKit.T(_rt, "", Ui.Small, '5', 502, 65, 34, 12, TextAlignmentOptions.Midline);
            _next = MenuKit.Btn(_rt, ">", 538, 62, 24, 18, () => Turn(+1), Ui.Small, out _);
            _prevIcon = HomeArt.PageIcon(_prev, true);
            _nextIcon = HomeArt.PageIcon(_next, false);
            _rows = Ui.Rect("Rows", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            _empty = MenuKit.T(_rt, "아직 가진 물건이 없어요", Ui.Small, '5', 12, 274, 560, 12, TextAlignmentOptions.Midline);
            MenuKit.T(_rt, "클릭: 고르기 · 더블클릭·Enter: 쓰기 · Tab·I·C: 화면 바꾸기 · Esc: 닫기", Ui.Tiny, '5', 24, 510, 536, 10);
            MenuKit.Panel(_rt, "Detail", "ui_panel_portrait", 580, 32, 368, 496);
            _detail = Ui.Rect("DetailBody", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
        }

        public void Open(GameState s)
        {
            _s = s;
            _pageIndex = 0; _sel = 0;
            Refresh();
        }

        /// <summary>탭을 떠날 때: "새" 표시를 지운다.</summary>
        public void Leave()
        {
            if (_s == null) return;
            foreach (var e in _all) _s.Flags.Add("seen:" + e.Id);
        }

        /// <summary>아직 안 본 새 물건이 있는가(탭 머리 "새").</summary>
        public static bool HasNew(GameState s)
        {
            foreach (var id in s.BagOrder) if (!s.Has("seen:" + id)) return true;
            foreach (var it in Ch1.Items(s)) if (!s.Has("seen:" + it.Id)) return true;
            return false;
        }

        void Collect()
        {
            _all.Clear();
            foreach (var id in _s.BagOrder)
            {
                var d = Items.Use(id);
                if (d == null) continue;
                int n = _s.ItemCount(id);
                bool pend = _s.Pending.Contains(id);
                _all.Add(new Entry { Id = id, Name = d.Name, Desc = d.Effect + (d.Field && d.Battle ? " · 필드·전투" : d.Battle && !d.Field ? " · 전투" : ""), Qty = n > 0 ? n + "개" : "", Layer = d.Layer, Use = d, Pending = pend });
            }
            foreach (var it in Ch1.Items(_s))
            {
                var line = StoryDb.Get(it.TextId) ?? StoryDb.Get(it.Id);
                string name = line != null && line.t.Length > 0 ? line.t[0] : it.Id;
                int paren = name.IndexOf(" (", StringComparison.Ordinal);
                if (paren > 0) name = name.Substring(0, paren);
                string desc = line != null && line.t.Length > 1 ? line.t[1] : "";
                string qty = it.Unit != null ? $"{it.Count}{it.Unit}" : it.Count > 1 ? $"×{it.Count}" : "";
                _all.Add(new Entry { Id = it.Id, Name = name, Desc = desc, Qty = qty, Layer = it.Id.Substring("item_".Length) });
            }
            _list.Clear();
            foreach (var e in _all) if (_filter == 0 || (_filter == 1) == (e.Use != null)) _list.Add(e);
        }

        void Paginate()
        {
            _pages.Clear();
            var page = new List<(Entry, int, string)>();
            int y = 88;
            string group = null;
            foreach (var e in _list)
            {
                string g = e.Use != null ? "쓰는 것" : "이야기 물건";
                bool head = g != group || page.Count == 0;
                int need = (head ? 20 : 0) + 52;
                if (page.Count > 0 && y + need > 500) { _pages.Add(page); page = new List<(Entry, int, string)>(); y = 88; head = true; }
                if (head) { page.Add((null, y, g)); y += 20; }
                page.Add((e, y, null));
                y += 56;
                group = g;
            }
            if (page.Count > 0) _pages.Add(page);
        }

        void Turn(int d)
        {
            int p = Mathf.Clamp(_pageIndex + d, 0, Mathf.Max(0, _pages.Count - 1));
            if (p == _pageIndex) return;
            _pageIndex = p;
            foreach (var (e, _, _) in _pages[p]) if (e != null) { _sel = _list.IndexOf(e); break; }
            Refresh();
        }

        int PageOf(int sel)
        {
            for (int p = 0; p < _pages.Count; p++) foreach (var (e, _, _) in _pages[p]) if (e != null && _list.IndexOf(e) == sel) return p;
            return 0;
        }

        public void HandleKeys(Keyboard kb)
        {
            if (_list.Count == 0) return;
            int d = kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame ? -1 : kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ? 1 : 0;
            if (d != 0) { _sel = Mathf.Clamp(_sel + d, 0, _list.Count - 1); _pageIndex = PageOf(_sel); AudioManager.Sfx("sfx_card_pick", 0.5f); Refresh(); }
            if (kb.enterKey.wasPressedThisFrame) UseSelected();
            var ms = Mouse.current;
            if (ms != null && _pages.Count > 1) { float w = ms.scroll.ReadValue().y; if (w > 0.01f) Turn(-1); else if (w < -0.01f) Turn(+1); }
        }

        void UseSelected()
        {
            if (_sel < 0 || _sel >= _list.Count) return;
            var e = _list[_sel];
            if (e.Use == null || _s.FieldBlock(e.Id) != null) { AudioManager.SfxOr("sfx_ui_error", "sfx_card_return", 0.4f); return; }
            int hp = _s.Hp;
            var d = _s.UseInField(e.Id);
            if (d == null) return;
            if (d.Use == UseEffect.Heal) { AudioManager.SfxOr("sfx_heal", "sfx_ui_click", 0.8f); Healed?.Invoke(_s.Hp - hp); }
            else if (d.Use == UseEffect.Rest) { RestRequested?.Invoke(); return; }
            else AudioManager.SfxOr("sfx_ui_equip", "sfx_ui_click", 0.7f);
            GameRoot.Instance.Save();
            Refresh();
        }

        public void Refresh()
        {
            Collect();
            Paginate();
            _sel = Mathf.Clamp(_sel, 0, Mathf.Max(0, _list.Count - 1));
            _pageIndex = Mathf.Clamp(_pageIndex, 0, Mathf.Max(0, _pages.Count - 1));
            if (_pages.Count > 0 && PageOf(_sel) != _pageIndex) _pageIndex = PageOf(_sel);
            _total.text = $"물건 {_all.Count}가지";
            for (int i = 0; i < 3; i++)
            {
                bool on = i == _filter;
                if (_filterL[i] != null) _filterL[i].color = Palette.K(on ? 'W' : '7');
                var sp = GameAssets.Instance.UiSprite("ui_button", on ? "ui_button/hover" : "ui_button/normal", "ui_button");
                if (sp != null) _filters[i].GetComponent<Image>().sprite = sp;
            }
            bool paged = _pages.Count > 1;
            _prev.gameObject.SetActive(paged); _next.gameObject.SetActive(paged); _page.gameObject.SetActive(paged);
            HomeArt.SetPage(_prev, _prevIcon, _pageIndex > 0); HomeArt.SetPage(_next, _nextIcon, _pageIndex < _pages.Count - 1);
            _page.text = $"{_pageIndex + 1} / {Mathf.Max(1, _pages.Count)}";
            _empty.gameObject.SetActive(_list.Count == 0);

            MenuKit.Clear(_rows);
            if (_pages.Count > 0)
            {
                var pg = _pages[_pageIndex];
                for (int r = 0; r < pg.Count; r++)
                {
                    var (e, y, head) = pg[r];
                    if (e == null)
                    {
                        MenuKit.T(_rows, head, Ui.Tiny, 'h', 24, y + 2, 200, 10);
                        Ui.Image(_rows, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(24, y + 14, 536, 1);
                        continue;
                    }
                    DrawRow(e, y, r + 1 < pg.Count && pg[r + 1].e != null);
                }
            }
            DrawDetail();
        }

        void DrawRow(Entry e, int y, bool sepBelow)
        {
            int idx = _list.IndexOf(e);
            bool sel = idx == _sel;
            var row = Ui.Image(_rows, "Row", Placeholder.White(), sel ? (Color)Palette.K('a') : new Color(0, 0, 0, 0), raycast: true);
            row.rectTransform.Place(20, y, 544, 52);
            var cell = MenuKit.Cell(_rows, sel ? "select" : "normal", 24, y + 4, 44, MenuKit.ItemArt(e.Layer));
            var nameT = MenuKit.T(_rows, e.Name, Ui.Big, sel ? 'B' : '7', 80, y + 9, 300, 14);
            int nw = Mathf.CeilToInt(nameT.GetPreferredValues(e.Name).x);
            if (e.Pending) MenuKit.T(_rows, "대기 중", Ui.Small, 'B', 80 + nw + 6, y + 10, 40, 12);
            else if (!_s.Has("seen:" + e.Id)) MenuKit.T(_rows, "새", Ui.Small, 'h', 80 + nw + 6, y + 10, 20, 12);
            MenuKit.T(_rows, e.Qty, Ui.Small, '7', 460, y + 10, 96, 12, TextAlignmentOptions.MidlineRight);
            MenuKit.T(_rows, e.Desc, Ui.Small, '6', 80, y + 29, 470, 12);
            if (sepBelow) Ui.Image(_rows, "Sep", Placeholder.White(), (Color)Palette.K('2')).rectTransform.Place(80, y + 53, 476, 1);
            var c = row.gameObject.AddComponent<UiClick>();
            c.Left = () => { _sel = idx; AudioManager.Sfx("sfx_card_pick", 0.5f); Refresh(); };
            c.Double = () => { _sel = idx; UseSelected(); };
            c.Hover = on =>
            {
                if (row == null || idx == _sel) return;
                row.color = on ? (Color)Palette.K('a') : new Color(0, 0, 0, 0);
                if (cell != null) cell.sprite = HomeArt.Cell(on ? "hover" : "normal"); // 검수 #17 U2
            };
        }

        void DrawDetail()
        {
            MenuKit.Clear(_detail);
            if (_sel < 0 || _sel >= _list.Count) return;
            var e = _list[_sel];
            MenuKit.Cell(_detail, "normal", 596, 48, 60, MenuKit.ItemArt(e.Layer));
            MenuKit.T(_detail, e.Name, Ui.Big, '7', 668, 52, 264, 14);
            MenuKit.T(_detail, (e.Use != null ? "쓰는 것" : "이야기 물건") + (e.Qty != "" ? " · " + e.Qty : ""), Ui.Small, '5', 668, 70, 264, 12);
            if (e.Use == null)
            {
                MenuKit.T(_detail, "“" + e.Desc + "”", Ui.Small, '6', 596, 124, 336, 12);
                return;
            }
            var d = e.Use;
            for (int k = 0; k < 2; k++)
            {
                bool can = k == 0 ? d.Field : d.Battle;
                var chip = Ui.Panel(_detail, "Chip", dark: true);
                chip.rectTransform.Place(668 + 48 * k, 88, 44, 14);
                var ct = MenuKit.T(_detail, k == 0 ? "필드" : "전투", Ui.Tiny, can ? 'w' : '3', 668 + 48 * k, 88, 44, 14, TextAlignmentOptions.Midline);
                if (can) ct.WithShadow();
            }
            string second = d.Pending ? "필드에서 쓰면 다음 싸움까지 대기." : d.Battle ? "전투: 카드 칸 안 씀 · 한 턴에 하나." : null;
            MenuKit.T(_detail, d.Effect + ".", Ui.Small, '7', 596, 124, 336, 12);
            if (second != null) MenuKit.T(_detail, second, Ui.Small, '7', 596, 138, 336, 12);
            Ui.Image(_detail, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(596, 170, 336, 1);
            MenuKit.T(_detail, "“" + d.Flavor + "”", Ui.Small, '6', 596, 178, 336, 12);
            if (e.Pending) MenuKit.T(_detail, "다음 싸움에 쓰임 — 대기 중", Ui.Small, 'B', 596, 232, 336, 12);
            string why = _s.FieldBlock(e.Id);
            if (e.Pending && why == null) why = "이미 대기 중이에요";
            var b = MenuKit.Btn(_detail, "쓰기", 596, 480, 160, 26, UseSelected, Ui.Big, out var bl);
            MenuKit.SetBtn(b, bl, why == null);
            if (why != null) MenuKit.T(_detail, why, Ui.Tiny, '5', 764, 488, 168, 10);
        }
    }

    // ═══════════════════════════ 장비 탭(16-3) ═══════════════════════════

    /// <summary>장비 탭: 왼쪽 리에트 판(고정 칸 2 · 장비 칸 4 · 능력치 5줄), 오른쪽 가진 장비 격자 + 상세 + [끼기]/[빼기]/[바꾸기].</summary>
    public sealed class EquipTab
    {
        public Action<int> HpChanged;

        RectTransform _rt, _left, _info, _grid, _detail;
        readonly Image[] _statHl = new Image[6];
        float[] _now;
        TextMeshProUGUI _total;
        readonly Button[] _filters = new Button[4];
        readonly TextMeshProUGUI[] _filterL = new TextMeshProUGUI[4];
        GameState _s;
        int _filter, _selItem = -1, _selSlot = -1, _selFixed = -1, _hoverStat = -1;
        bool _pickAcc;
        float _blink;
        readonly List<Image> _accCells = new List<Image>();
        static readonly string[] FilterNames = { "전체", "무기", "코트", "장신구" };
        static readonly string[] SlotNames = { "무기", "코트", "장신구 1", "장신구 2" };
        static readonly string[] StatIcons = { "hp", "sword", "block", "coat", "time", "magic" };
        /// <summary>보이는 줄 순서: 최대 HP · 공격력 · 마력 · 방어도 · 받는 피해 · 경합 시간(마력 = 5번, 사용자 11-30).</summary>
        static readonly int[] StatOrder = { 0, 1, 5, 2, 3, 4 };
        static readonly string[] StatNames = { "최대 HP", "공격력", "방어도", "받는 피해", "경합 시간", "마력" }; // 용어 통일(사용자 11-30)

        public RectTransform Root => _rt;

        public void Build(RectTransform parent)
        {
            _rt = Ui.Rect("Equip", parent).Place(0, 0, Layout.UiW, Layout.UiH);
            MenuKit.Panel(_rt, "Hero", "ui_panel_portrait", 12, 32, 300, 496);
            var frame = Ui.Panel(_rt, "Frame");
            frame.rectTransform.Place(24, 44, 116, 116);
            var bg = GameAssets.Instance.Sprite("ui_portrait_bg");
            if (bg != null) PixelSprite.Attach(Ui.Image(_rt, "Bg", bg), 26, 46, 112, 112); // 잘린 그림을 원래 자리·1:1로(검수 #17 U1)
            var set = GameAssets.Instance.Anim("portrait_heroine");
            if (set != null)
            {
                var face = Ui.Image(_rt, "Portrait", set.defaultSprite);
                PixelSprite.Attach(face, 26, 46, 112, 112);
                face.gameObject.AddComponent<SpriteAnimator>().SetSet(set, "neutral");
            }
            MenuKit.T(_rt, "리에트", Ui.Big, '7', 152, 48, 148, 14);
            MenuKit.T(_rt, StoryDb.Text("menu_equip_title", "견습 용병"), Ui.Small, '5', 152, 49, 148, 12, TextAlignmentOptions.MidlineRight);
            _left = Ui.Rect("Left", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            _info = Ui.Rect("Info", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            MenuKit.Panel(_rt, "Owned", "ui_panel_inventory", 320, 32, 628, 496);
            MenuKit.T(_rt, "가진 장비", Ui.Big, '7', 330, 39, 120, 14);
            _total = MenuKit.T(_rt, "", Ui.Small, '8', 800, 40, 136, 12, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                _filters[i] = MenuKit.Btn(_rt, FilterNames[i], 332 + 56 * i, 62, 52, 18, () => { _filter = k; AudioManager.Sfx("sfx_ui_click", 0.6f); Refresh(); }, Ui.Small, out _filterL[i]);
            }
            _grid = Ui.Rect("Grid", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            MenuKit.Panel(_rt, "Detail", "ui_panel", 328, 318, 612, 202);
            _detail = Ui.Rect("DetailBody", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
        }

        public void Open(GameState s)
        {
            _s = s;
            _selItem = -1; _selSlot = -1; _selFixed = -1; _pickAcc = false; _filter = 0;
            Refresh();
        }

        public void Leave()
        {
            if (_s == null) return;
            foreach (var id in _s.EquipOwned) _s.Flags.Add("seen:" + id);
            _pickAcc = false;
        }

        public static bool HasNew(GameState s)
        {
            foreach (var id in s.EquipOwned) if (id != Items.SwordStart && id != Items.CoatStart && !s.Has("seen:" + id)) return true;
            return false;
        }

        /// <summary>Esc: 장신구 칸 고르기 중이면 그것만 그만둔다(true = 먹음).</summary>
        public bool Cancel()
        {
            if (!_pickAcc) return false;
            _pickAcc = false; Refresh();
            return true;
        }

        public void HandleKeys(Keyboard kb)
        {
            if (kb.enterKey.wasPressedThisFrame) Act();
            if (_pickAcc)
            {
                _blink += Time.unscaledDeltaTime;
                bool on = ((int)(_blink / 0.3f)) % 2 == 0;
                foreach (var c in _accCells) if (c != null) c.sprite = HomeArt.Cell(on ? "hover" : "normal");
            }
        }

        string SlotItem(int i) => i == 0 ? _s.Weapon : i == 1 ? _s.Coat : _s.Acc[i - 2];

        List<int> Shown()
        {
            var l = new List<int>();
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < _s.EquipOwned.Count; i++)
                {
                    var e = Items.Equip(_s.EquipOwned[i]);
                    if (e == null || (int)e.Slot != pass) continue;
                    if (_filter > 0 && (int)e.Slot != _filter - 1) continue;
                    l.Add(i);
                }
            return l;
        }

        /// <summary>목록의 i번째 장비가 지금 끼워진 것인가(같은 id가 둘이면 앞의 것만 "낌").</summary>
        bool WornAt(int i)
        {
            string id = _s.EquipOwned[i];
            if (!_s.IsWorn(id)) return false;
            int wornCount = (_s.Weapon == id ? 1 : 0) + (_s.Coat == id ? 1 : 0) + (_s.Acc[0] == id ? 1 : 0) + (_s.Acc[1] == id ? 1 : 0);
            int before = 0;
            for (int k = 0; k < i; k++) if (_s.EquipOwned[k] == id) before++;
            return before < wornCount;
        }

        HeroGear GearWith(int slot, string id)
        {
            var g = new HeroGear();
            for (int i = 0; i < 4; i++) g.Add(Items.Equip(i == slot ? id : SlotItem(i)));
            Forge.AddLevel(ref g, _s, slot == 0 ? id : SlotItem(0)); // 대장간 강화
            return g;
        }

        /// <summary>고른 장비를 끼면 들어갈 칸(-1 = 정할 수 없음).</summary>
        int TargetSlot(EquipDef e)
        {
            if (e.Slot == EquipSlot.Weapon) return 0;
            if (e.Slot == EquipSlot.Coat) return 1;
            if (_selSlot >= 2) return _selSlot;
            if (_s.Acc[0] == null) return 2;
            if (_s.Acc[1] == null) return 3;
            return -1;
        }

        static float[] StatVals(HeroGear g) => new float[] { Stats.HeroMaxHp + g.MaxHp, g.Atk, g.Block, -g.DmgReduce, g.ClashTime, g.Magic };

        void Act()
        {
            if (_selItem < 0 || _selItem >= _s.EquipOwned.Count) return;
            string id = _s.EquipOwned[_selItem];
            var e = Items.Equip(id);
            int hp = _s.Hp;
            bool ok;
            if (WornAt(_selItem))
            {
                if (e.Slot != EquipSlot.Acc) { AudioManager.SfxOr("sfx_ui_error", "sfx_card_return", 0.4f); return; }
                ok = _s.UnequipAcc(_s.Acc[0] == id ? 0 : 1);
            }
            else
            {
                int slot = TargetSlot(e);
                if (e.Slot == EquipSlot.Acc && slot < 0) { _pickAcc = true; _blink = 0f; AudioManager.Sfx("sfx_ui_click", 0.6f); Refresh(); return; }
                ok = _s.Equip(id, e.Slot == EquipSlot.Acc ? slot - 2 : -1);
            }
            Done(ok, hp);
        }

        void Done(bool ok, int hpBefore)
        {
            if (!ok) { AudioManager.SfxOr("sfx_ui_error", "sfx_card_return", 0.4f); return; }
            _pickAcc = false;
            AudioManager.SfxOr("sfx_ui_equip", "sfx_ui_click", 0.8f);
            if (_s.Hp != hpBefore) HpChanged?.Invoke(_s.Hp - hpBefore);
            GameRoot.Instance.Save();
            Refresh();
        }

        void ClickSlot(int i)
        {
            if (_pickAcc && i >= 2 && _selItem >= 0)
            {
                int hp = _s.Hp;
                Done(_s.Equip(_s.EquipOwned[_selItem], i - 2), hp);
                return;
            }
            _selSlot = i; _selFixed = -1;
            _filter = i == 0 ? 1 : i == 1 ? 2 : 3;
            string id = SlotItem(i);
            _selItem = id != null ? _s.EquipOwned.IndexOf(id) : -1;
            if (id != null) for (int k = 0; k < _s.EquipOwned.Count; k++) if (_s.EquipOwned[k] == id && WornAt(k)) { _selItem = k; break; }
            AudioManager.Sfx("sfx_card_pick", 0.5f);
            Refresh();
        }

        public void Refresh()
        {
            if (_s == null) return;
            var gear = _s.Gear;
            // ── 왼쪽
            MenuKit.Clear(_left);
            _accCells.Clear();
            string[] fixedL = { "pin_crescent", "dagger_chain" }, fixedN = { "초승달 룬 핀", "사슬 단검" };
            string[] fixedE = { StoryDb.Text("menu_pin_effect", "결 보기 1단계"), "사슬 카드의 바탕" };
            for (int j = 0; j < 2; j++)
            {
                int y = 68 + 48 * j, jj = j;
                MenuKit.Cell(_left, _selFixed == j ? "select" : "fixed", 152, y, 44, MenuKit.EquipArt(fixedL[j]));
                var lk = GameAssets.Instance.Icon("lock");
                if (lk != null) Ui.PlaceSprite(Ui.Image(_left, "Lock", lk), 182, y + 30, 16, 16);
                MenuKit.T(_left, "고정", Ui.Tiny, 'h', 204, y + 2, 96, 10);
                MenuKit.T(_left, fixedN[j], Ui.Small, '7', 204, y + 14, 96, 12);
                MenuKit.T(_left, fixedE[j], Ui.Tiny, j == 0 ? 'B' : '6', 204, y + 30, 96, 10);
                MenuKit.Hit(_left, 152, y, 148, 44).gameObject.AddComponent<UiClick>().Left = () => { _selFixed = jj; _selSlot = -1; _selItem = -1; _pickAcc = false; AudioManager.Sfx("sfx_card_pick", 0.5f); Refresh(); };
            }
            for (int i = 0; i < 4; i++)
            {
                int y = 172 + 50 * i, ii = i;
                string id = SlotItem(i);
                var e = Items.Equip(id);
                var kind = i == 0 ? EquipSlot.Weapon : i == 1 ? EquipSlot.Coat : EquipSlot.Acc;
                var cell = MenuKit.Cell(_left, _selSlot == i ? "select" : id == null ? "empty" : "normal", 24, y, 44, e != null ? MenuKit.EquipArt(e.Layer, kind) : MenuKit.EquipArt("slot_" + (i == 0 ? "weapon" : i == 1 ? "coat" : "acc")));
                if (i >= 2 && _pickAcc) _accCells.Add(cell);
                MenuKit.T(_left, SlotNames[i], Ui.Tiny, '5', 76, y + 4, 224, 10);
                if (e != null)
                {
                    MenuKit.T(_left, Forge.NameOf(_s, e.Id), Ui.Big, '7', 76, y + 16, 224, 14);
                    MenuKit.T(_left, Forge.EffectOf(_s, e.Id), Ui.Small, e.Basic && Forge.Level(_s, e.Id) == 0 ? '5' : '6', 76, y + 32, 224, 12); // W7: 강화까지
                }
                else MenuKit.T(_left, "(비어 있음)", Ui.Big, '4', 76, y + 16, 224, 14);
                var c = MenuKit.Hit(_left, 24, y, 276, 44).gameObject.AddComponent<UiClick>();
                c.Left = () => ClickSlot(ii);
                if (i >= 2) { c.Double = () => { int hp = _s.Hp; Done(_s.UnequipAcc(ii - 2), hp); }; c.Right = c.Double; }
            }
            Ui.Image(_left, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(24, 372, 276, 1); // 검수 #18 W5
            MenuKit.T(_left, "능력치", Ui.Big, '7', 24, 376, 120, 14);

            // 바뀜 미리보기: 고른 안 낀 장비를 그 칸에 끼면
            float[] now = StatVals(gear), after = null;
            if (_selItem >= 0 && _selItem < _s.EquipOwned.Count && !WornAt(_selItem))
            {
                var se = Items.Equip(_s.EquipOwned[_selItem]);
                int ts = se != null ? TargetSlot(se) : -1;
                if (ts >= 0 && _s.EquipBlock(se.Id, ts >= 2 ? ts - 2 : -1) == null) after = StatVals(GearWith(ts, se.Id));
            }
            bool anyChange = false;
            for (int r = 0; r < StatOrder.Length; r++)
            {
                int i = StatOrder[r];
                int y = 392 + 16 * r, ii = i; // 6줄(마력 추가): 간격 16, 위로 6(검수 #18 W5) — 마지막 줄 끝 486 < 출처 줄 488
                _statHl[i] = Ui.Image(_left, "Hl", Placeholder.White(), (Color)Palette.K('a'));
                _statHl[i].rectTransform.Place(20, y - 1, 284, 16);
                _statHl[i].enabled = _hoverStat == i;
                var ic = GameAssets.Instance.Icon(StatIcons[i]) ?? (i == 0 ? GameAssets.Instance.Icon("heart") : null);
                if (ic != null) Ui.PlaceSprite(Ui.Image(_left, "Icon", ic), 24, y, 16, 16);
                MenuKit.T(_left, StatNames[i], Ui.Small, '5', 44, y + 2, 100, 12);
                string v = i == 0 ? ((int)now[0]).ToString() : i == 4 ? MenuKit.SignedSec(now[4]) : MenuKit.Signed((int)now[i]);
                MenuKit.T(_left, v, Ui.Small, Mathf.Abs(now[i]) < 0.001f && i > 0 ? '5' : '7', 144, y + 2, 64, 12, TextAlignmentOptions.MidlineRight);
                if (after != null && Mathf.Abs(after[i] - now[i]) > 0.001f)
                {
                    anyChange = true;
                    float dv = after[i] - now[i];
                    bool better = i == 3 ? dv < 0 : dv > 0;
                    string dt = i == 4 ? MenuKit.SignedSec(dv) : i == 0 ? ((int)after[0]).ToString() : MenuKit.Signed((int)dv);
                    MenuKit.T(_left, dt, Ui.Small, better ? 'w' : 'm', 214, y + 2, 48, 12);
                }
                var hc = MenuKit.Hit(_left, 20, y - 1, 284, 16).gameObject.AddComponent<UiClick>();
                hc.Hover = on => { if (on) _hoverStat = ii; else if (_hoverStat == ii) _hoverStat = -1; DrawInfo(); };
            }
            _now = now;
            _anyChange = anyChange;
            DrawInfo();

            // ── 오른쪽 격자
            DrawGrid();
            DrawDetail();
        }

        bool _anyChange;

        /// <summary>능력치 줄 마우스 → 출처 두 줄, 아니면 "그 밖" 효과. 줄 자체는 다시 만들지 않는다(마우스 들어옴·나감이 되풀이되지 않게).</summary>
        void DrawInfo()
        {
            MenuKit.Clear(_info);
            for (int i = 0; i < _statHl.Length; i++) if (_statHl[i] != null) _statHl[i].enabled = _hoverStat == i;
            var now = _now;
            var _left = _info;
            if (_hoverStat >= 0)
            {
                string line1 = StatNames[_hoverStat] + " " + (_hoverStat == 0 ? ((int)now[0]).ToString() : _hoverStat == 4 ? MenuKit.SignedSec(now[4]) : MenuKit.Signed((int)now[_hoverStat]));
                var parts = new List<string>();
                for (int s = 0; s < 4; s++)
                {
                    var e = Items.Equip(SlotItem(s));
                    if (e == null) continue;
                    float v = _hoverStat == 0 ? e.MaxHp : _hoverStat == 1 ? e.Atk : _hoverStat == 2 ? e.Block : _hoverStat == 3 ? -e.DmgReduce : _hoverStat == 5 ? e.Magic : e.ClashTime;
                    if (Mathf.Abs(v) > 0.001f) parts.Add((_hoverStat == 4 ? MenuKit.SignedSec(v).Replace("초", "") : MenuKit.Signed((int)v)) + " (" + e.Name + ")");
                }
                string baseV = _hoverStat == 0 ? Stats.HeroMaxHp.ToString() : "0";
                MenuKit.T(_left, line1, Ui.Tiny, '7', 24, 488, 276, 10);
                int lv = Forge.Level(_s, _s.Weapon);
                bool forgeHere = lv > 0 && (_hoverStat == 1 && !Forge.MagicWeapon(Items.Equip(_s.Weapon)) || _hoverStat == 5 && Forge.MagicWeapon(Items.Equip(_s.Weapon)));
                MenuKit.T(_left, $"기본 {baseV} · 장비 " + (parts.Count > 0 ? string.Join(", ", parts) : "0") + $" · 강화 {(forgeHere ? "+" + lv : "0")}", Ui.Tiny, '6', 24, 500, 276, 10);
            }
            else
            {
                int line = 0;
                for (int a = 0; a < 2; a++)
                {
                    var e = Items.Equip(_s.Acc[a]);
                    if (e == null || (e.ChainFlat == 0 && e.SilverPct == 0)) continue;
                    string t = e.ChainFlat != 0 ? $"그 밖: 사슬 찌르기 한 대마다 피해 +{e.ChainFlat}" : $"그 밖: 싸움 은화 +{e.SilverPct}%";
                    MenuKit.T(_left, t, Ui.Tiny, '6', 24, 488 + 12 * line++, 276, 10);
                }
            }
            if (_anyChange) MenuKit.T(_left, "초록·빨강 = 고른 장비로 바꾸면 달라지는 값", Ui.Tiny, '5', 24, 512, 276, 10);
        }

        void DrawGrid()
        {
            for (int i = 0; i < 4; i++)
            {
                bool on = i == _filter;
                if (_filterL[i] != null) _filterL[i].color = Palette.K(on ? 'W' : '7');
                var sp = GameAssets.Instance.UiSprite("ui_button", on ? "ui_button/hover" : "ui_button/normal", "ui_button");
                if (sp != null) _filters[i].GetComponent<Image>().sprite = sp;
            }
            _total.text = $"장비 {_s.EquipOwned.Count}개";
            MenuKit.Clear(_grid);
            var shown = Shown();
            for (int k = 0; k < 40; k++)
            {
                int x = 334 + 60 * (k % 10), y = 90 + 56 * (k / 10);
                if (k >= shown.Count) { MenuKit.Cell(_grid, "empty", x, y, 44, null); continue; }
                int idx = shown[k];
                string id = _s.EquipOwned[idx];
                var e = Items.Equip(id);
                var cell = MenuKit.Cell(_grid, idx == _selItem ? "select" : "normal", x, y, 44, MenuKit.EquipArt(e.Layer, e.Slot));
                if (WornAt(idx)) MenuKit.T(_grid, "낌", Ui.Tiny, 'B', x, y + 45, 44, 10, TextAlignmentOptions.Midline);
                else if (id != Items.SwordStart && id != Items.CoatStart && !_s.Has("seen:" + id)) MenuKit.T(_grid, "새", Ui.Tiny, 'h', x, y + 45, 44, 10, TextAlignmentOptions.Midline);
                var c = MenuKit.Hit(_grid, x, y, 44, 44).gameObject.AddComponent<UiClick>();
                c.Left = () => { _selItem = idx; _selFixed = -1; _pickAcc = false; AudioManager.Sfx("sfx_card_pick", 0.5f); Refresh(); };
                c.Double = () => { _selItem = idx; Act(); };
                c.Hover = on => { if (cell != null && idx != _selItem) cell.sprite = HomeArt.Cell(on ? "hover" : "normal"); };
            }
        }

        void DrawDetail()
        {
            MenuKit.Clear(_detail);
            const string help = "클릭: 고르기 · 더블클릭·Enter: 끼기/빼기 · Tab·I·C: 화면 바꾸기 · Esc: 닫기";
            if (_selFixed >= 0)
            {
                bool pin = _selFixed == 0;
                MenuKit.Cell(_detail, "normal", 340, 330, 60, MenuKit.EquipArt(pin ? "pin_crescent" : "dagger_chain"));
                MenuKit.T(_detail, pin ? "초승달 룬 핀" : "사슬 단검", Ui.Big, '7', 412, 332, 300, 14);
                MenuKit.T(_detail, "고정 · 뺄 수 없음", Ui.Small, 'h', 412, 350, 300, 12);
                MenuKit.T(_detail, pin ? "결 보기 단계 표시 — 이야기로 단계가 오름." : "사슬 카드의 바탕 — 칸 없이 늘 지님.", Ui.Small, '7', 412, 368, 516, 12);
                MenuKit.T(_detail, "“" + (pin ? "앞머리 위에서 늘 빛난다." : "뒤허리에 늘 찬다. 던지고 당긴다.") + "”", Ui.Small, '6', 340, 404, 588, 12);
                MenuKit.T(_detail, "뺄 수 없는 장비예요", Ui.Tiny, '5', 340, 466, 300, 10);
                MenuKit.T(_detail, help, Ui.Tiny, '5', 500, 486, 428, 10);
                return;
            }
            if (_selItem < 0 || _selItem >= _s.EquipOwned.Count)
            {
                MenuKit.T(_detail, "장비를 고르면 설명이 보여요", Ui.Small, '5', 328, 410, 612, 12, TextAlignmentOptions.Midline);
                MenuKit.T(_detail, help, Ui.Tiny, '5', 500, 486, 428, 10);
                return;
            }
            string id = _s.EquipOwned[_selItem];
            var e = Items.Equip(id);
            bool worn = WornAt(_selItem);
            string kindN = e.Slot == EquipSlot.Weapon ? "무기" : e.Slot == EquipSlot.Coat ? "코트" : "장신구";
            MenuKit.Cell(_detail, "normal", 340, 330, 60, MenuKit.EquipArt(e.Layer, e.Slot));
            MenuKit.T(_detail, Forge.NameOf(_s, e.Id), Ui.Big, '7', 412, 332, 300, 14);
            int flv = Forge.Level(_s, e.Id);
            MenuKit.T(_detail, kindN + " · " + (worn ? "끼고 있음" : "안 낌") + (flv > 0 ? $" · 대장간 강화 +{flv}({(Forge.MagicWeapon(e) ? "마력" : "공격력")} +{flv})" : ""), Ui.Small, '5', 412, 350, 400, 12);
            MenuKit.T(_detail, e.Basic ? "기본 장비 — 바뀌는 능력치 없음." : Detail(e), Ui.Small, '7', 412, 368, 516, 12);
            MenuKit.T(_detail, "“" + e.Flavor + "”", Ui.Small, '6', 340, 404, 588, 12);

            string label, why = null, then = null;
            if (worn)
            {
                label = "빼기";
                if (e.Slot != EquipSlot.Acc) why = "무기·코트는 비울 수 없어요 — 다른 것을 끼면 바뀜";
            }
            else
            {
                int ts = TargetSlot(e);
                label = e.Slot == EquipSlot.Acc && _s.Acc[0] != null && _s.Acc[1] != null ? "바꾸기" : "끼기";
                why = _s.EquipBlock(id, e.Slot == EquipSlot.Acc && ts >= 2 ? ts - 2 : -1);
                if (why == "바꿀 장신구 칸을 고르세요") why = _pickAcc ? why : null;
                if (why == null && ts >= 0)
                {
                    var cur = Items.Equip(SlotItem(ts));
                    then = cur != null ? $"끼면: {cur.Name} → {e.Name} (뺀 것은 목록에 남음)" : $"끼면: {SlotNames[ts]} 칸 (비어 있음)";
                }
            }
            if (_pickAcc) why = "바꿀 장신구 칸을 고르세요 · Esc: 그만";
            if (then != null) MenuKit.T(_detail, then, Ui.Tiny, '5', 340, 440, 588, 10);
            var b = MenuKit.Btn(_detail, label, 340, 480, 140, 26, Act, Ui.Big, out var bl);
            MenuKit.SetBtn(b, bl, why == null || _pickAcc);
            if (why != null) MenuKit.T(_detail, why, Ui.Tiny, '5', 340, 466, 588, 10);
            MenuKit.T(_detail, help, Ui.Tiny, '5', 500, 486, 428, 10);
        }

        static string Detail(EquipDef e)
        {
            var l = new List<string>();
            if (e.Atk != 0) l.Add($"공격력 {MenuKit.Signed(e.Atk)}(물리).");
            if (e.Magic != 0) l.Add($"마력 {MenuKit.Signed(e.Magic)}(마법 공격 피해).");
            if (Mathf.Abs(e.ClashTime) > 0.001f) l.Add($"경합 시간 {MenuKit.SignedSec(e.ClashTime)} (모든 경합).");
            if (e.DmgReduce != 0) l.Add($"받는 피해 −{e.DmgReduce} (한 대마다, 최소 1).");
            if (e.MaxHp != 0) l.Add($"HP 최대 +{e.MaxHp} (지금 HP도 같이 오름).");
            if (e.Block != 0) l.Add($"막기 카드 방어도 +{e.Block}.");
            if (e.ChainFlat != 0) l.Add($"사슬 찌르기 한 대마다 피해 +{e.ChainFlat}.");
            if (e.SilverPct != 0) l.Add($"싸움에서 받는 은화 +{e.SilverPct}% (올림).");
            return string.Join(" ", l);
        }
    }
}
