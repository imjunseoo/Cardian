using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 유실물 화면(Docs/GDD_TOWER.md 2단계). 왼쪽 = 물건 자리, 오른쪽 = 고른 물건의 옆 창(값·이야기, 사용자 11-30).
    /// 탑 안 = 격자 가방(6×4) + 안전 칸(2×1) + 주운 것. 마을 = 보관함 보기 / 상인 앞 팔기.
    /// 두 가지로 쓴다: Tab 창의 "유실물" 탭 안(CreateEmbedded, 사용자 11-30 "Tab 한곳에서") · 상인 팔기 창(Create, 화면을 덮음).
    /// 조작: 클릭 = 고르기(옆 창) · 고른 것을 한 번 더 / 더블클릭 = 집기 · 빈 칸 클릭 = 놓기 · R 돌리기 · 우클릭 되돌리기 · 하나만 걸리면 맞바꿈.
    /// </summary>
    public sealed class LootPanel : MonoBehaviour
    {
        public bool IsOpen => _box != null;
        public const int Cell = 40;
        /// <summary>Tab 창 안에서 "닫아 달라"(자동 넣기 캡처 등).</summary>
        public Action CloseRequested;

        RectTransform _root, _box, _items, _tray, _confirm, _detail;
        bool _embedded;
        TowerRun _run;
        GameState _s;
        string _buyer;
        Action _closed, _changed;
        TextMeshProUGUI _value;
        int _openFrame;

        sealed class GridView { public LootGrid G; public int X, Y; public Image[] Cells; }
        GridView _bag, _safe;

        // 들고 있는 것
        string _held;
        bool _heldRot;
        LootGrid _fromGrid;
        int _fromX, _fromY;
        bool _fromRot;
        RectTransform _heldRt;
        // 고른 것(옆 창) · 마우스가 올라간 칸
        LootItem _selItem;
        int _selPending = -1;
        string _selKind; // 보관함에서 고른 종류
        GridView _hv;
        int _hx = -1, _hy = -1;
        string _hoverId;
        string _shownId;

        // 왼쪽(물건) · 오른쪽(옆 창) 자리 = Tab 창 내용 칸과 같게
        const int LX = 12, LY = 32, LW = 588, LH = 496, RX = 608, RW = 340;
        const int GX = 28, GY = 72;

        public static LootPanel Create(RectTransform parent)
        {
            var rt = Ui.Rect("LootPanel", parent).Place(0, 0, Layout.UiW, Layout.UiH);
            var p = rt.gameObject.AddComponent<LootPanel>();
            p._root = rt;
            return p;
        }

        /// <summary>Tab 창 탭 안에 넣어 쓰기(딤·닫기 단추 없음 — 창이 맡음).</summary>
        public static LootPanel CreateEmbedded(RectTransform host)
        {
            var p = host.gameObject.AddComponent<LootPanel>();
            p._root = host;
            p._embedded = true;
            return p;
        }

        // ───────────── 그림 ─────────────

        public static Sprite LootArt(LootDef d) => d == null ? null : GameAssets.Instance.Sprite("ui_loot/" + d.Icon);
        public static Sprite RelicArt(string artId) => artId == null ? null : GameAssets.Instance.Sprite("ui_relics/" + (artId.StartsWith("art_") ? artId.Substring(4) : artId));

        /// <summary>32×32 아이콘(잘린 스프라이트)을 cw×ch 칸 가운데에 k배로.</summary>
        public static Image Icon(Transform parent, Sprite s, int x, int y, int cw, int ch, int k = 1, bool raycast = false)
        {
            var img = Ui.Image(parent, "Icon", s, Color.white, raycast);
            if (s == null) { img.color = new Color(1, 1, 1, 0.15f); img.rectTransform.Place(x + 4, y + 4, cw - 8, ch - 8); return img; }
            var r = s.rect;
            var p = s.pivot;
            const int src = 32;
            int ox = Mathf.RoundToInt(src * 0.5f - p.x), ob = Mathf.RoundToInt(src * 0.5f - p.y);
            int ot = src - ob - (int)r.height;
            int bx = x + (cw - src * k) / 2, by = y + (ch - src * k) / 2;
            img.type = Image.Type.Simple;
            img.rectTransform.Place(bx + ox * k, by + ot * k, r.width * k, r.height * k);
            return img;
        }

        static Color RCol(int r, float a) => (Color)Palette.A(Rarity.Col(r), a);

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

        RectTransform Open(string title)
        {
            Kill();
            _box = Ui.Rect("Box", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            _box.SetAsLastSibling();
            if (!_embedded)
            {
                Ui.Image(_box, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
                B(_box, "×", 926, 6, 22, 22, Close); // 제목은 왼쪽 칸 머리에(필드 HUD와 겹치지 않게)
            }
            Ui.ZonePanel(_box, "Left", "ui_panel_inventory", out _).rectTransform.Place(LX, LY, LW, LH);
            Ui.ZonePanel(_box, "Right", "ui_panel_portrait", out _).rectTransform.Place(RX, LY, RW, LH);
            _detail = Ui.Rect("Detail", _box).Place(0, 0, Layout.UiW, Layout.UiH);
            _openFrame = Time.frameCount;
            _selItem = null; _selPending = -1; _selKind = null; _hoverId = null; _shownId = "?";
            return _box;
        }

        void Kill()
        {
            if (_box != null) Destroy(_box.gameObject);
            _box = null; _items = null; _tray = null; _confirm = null; _heldRt = null; _detail = null;
            _bag = _safe = _hv = null;
            _held = null;
        }

        // ───────────── 탑 안: 가방 ─────────────

        /// <summary>Tab 창 "유실물" 탭: 탑 안이면 가방, 마을이면 보관함.</summary>
        public void ShowFor(GameState s)
        {
            if (s.Run != null) ShowBag(s.Run, null);
            else ShowStash(s, null, null);
        }

        /// <summary>가방. 주운 것(run.Pending)은 왼쪽 아래 줄에 늘어놓는다. 닫을 때 남은 주운 것은 버린다(물어봄).</summary>
        public void ShowBag(TowerRun run, Action closed)
        {
            _run = run; _s = null; _buyer = null;
            _closed = closed;
            var box = Open("유실물 가방");
            T(box, "유실물 가방", Ui.Big, '7', LX + 10, LY + 7, 200, 14);
            _value = T(box, "", Ui.Small, '6', LX + 220, LY + 8, LW - 230, 12, TextAlignmentOptions.MidlineRight);
            _bag = BuildGrid(box, run.Bag, GX, GY);
            int rx = GX + Tower.BagW * Cell + 28;
            T(box, "안전 칸 — 쓰러져도 남는다", Ui.Small, 'w', rx, GY - 6, 260, 12);
            _safe = BuildGrid(box, run.Safe, rx, GY + 12);
            T(box, "R: 돌리기 · 우클릭: 되돌리기", Ui.Tiny, '4', rx, GY + 62, 260, 10);
            T(box, "하나만 걸리면 맞바꾼다", Ui.Tiny, '4', rx, GY + 74, 260, 10);
            int by = GY + Tower.BagH * Cell + 8, bw = (Tower.BagW * Cell - 8) / 2;
            B(box, "빈 곳에 넣기", GX, by, bw, 26, AutoPlace);
            var trash = Ui.Image(box, "Trash", Placeholder.White(), (Color)Palette.A('k', 0.35f), raycast: true);
            trash.rectTransform.Place(GX + bw + 8, by, bw, 26);
            T(trash.rectTransform, "버리기 (들고 와서 클릭)", Ui.Small, 'n', 0, 0, bw, 26, TextAlignmentOptions.Midline);
            var tc = trash.gameObject.AddComponent<UiClick>();
            tc.Left = Discard;
            tc.Right = CancelHeld;
            T(box, "주운 것 — 가방에 넣어야 가져간다", Ui.Small, 'B', GX, by + 38, 400, 12);
            _tray = Ui.Rect("Tray", box).Place(GX, by + 56, LW - 2 * (GX - LX), LY + LH - (by + 56) - 26);
            T(box, "클릭: 고르기(오른쪽에 자세히) · 한 번 더·더블클릭: 집기 · 빈 칸 클릭: 놓기", Ui.Tiny, '5', LX + 12, LY + LH - 18, LW - 24, 10);
            _items = Ui.Rect("Items", box).Place(0, 0, Layout.UiW, Layout.UiH);
            _heldRt = null;
            Rebuild();
            if (!_embedded) AudioManager.SfxOr("sfx_ui_open", "sfx_ui_click", 0.5f);
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoBag());
            else if (DebugAutomation.Flag("-cdLootDemo")) StartCoroutine(Demo());
        }

        GridView BuildGrid(RectTransform box, LootGrid g, int x, int y)
        {
            var v = new GridView { G = g, X = x, Y = y, Cells = new Image[g.W * g.H] };
            Ui.Image(box, "GridBg", Placeholder.White(), (Color)Palette.K('0')).rectTransform.Place(x - 2, y - 2, g.W * Cell + 4, g.H * Cell + 4);
            for (int cy = 0; cy < g.H; cy++)
                for (int cx = 0; cx < g.W; cx++)
                {
                    var c = Ui.Image(box, "Cell", Placeholder.White(), CellCol(v, false), raycast: true);
                    c.rectTransform.Place(x + cx * Cell + 1, y + cy * Cell + 1, Cell - 2, Cell - 2);
                    int ix = cx, iy = cy;
                    var click = c.gameObject.AddComponent<UiClick>();
                    click.Left = () => OnCell(v, ix, iy);
                    click.Double = () => { if (_held == null) { var it = v.G.At(ix, iy); if (it != null) { _selItem = it; OnCell(v, ix, iy); } } else OnCell(v, ix, iy); };
                    click.Right = () => { if (_held != null) CancelHeld(); else Deselect(); };
                    click.Hover = on => { if (on) { _hv = v; _hx = ix; _hy = iy; } else if (_hv == v && _hx == ix && _hy == iy) { _hv = null; _hx = _hy = -1; } };
                    v.Cells[cy * g.W + cx] = c;
                }
            return v;
        }

        Color CellCol(GridView v, bool used) => v == _safe ? (Color)Palette.A('p', used ? 0.55f : 0.35f) : (Color)Palette.A('2', used ? 0.9f : 0.75f);

        /// <summary>격자 위 물건 · 주운 것 줄 · 값 글을 다시 그린다.</summary>
        void Rebuild()
        {
            if (_box == null || _bag == null) return;
            foreach (Transform t in _items) Destroy(t.gameObject);
            foreach (Transform t in _tray) Destroy(t.gameObject);
            foreach (var v in new[] { _bag, _safe })
                foreach (var it in v.G.Items)
                {
                    var d = it.Def;
                    int x = v.X + it.X * Cell, y = v.Y + it.Y * Cell, w = it.W * Cell, h = it.H * Cell;
                    if (it == _selItem) Ui.Image(_items, "Sel", Placeholder.White(), new Color(1f, 0.85f, 0.4f, 0.9f)).rectTransform.Place(x, y, w, h);
                    var frame = Ui.Image(_items, "Item", Placeholder.White(), RCol(d?.Rarity ?? 0, 0.25f));
                    frame.rectTransform.Place(x + 2, y + 2, w - 4, h - 4);
                    var img = Icon(_items, LootArt(d), x, y, w, h, Mathf.Min(it.W, it.H) >= 2 ? 2 : 1);
                    if (it.Rot) RotateIcon(img);
                }
            // 주운 것: 왼쪽부터 늘어놓기(모양 그대로, 줄이 차면 다음 줄)
            int tx = 0, ty = 0, rowH = 0, tw = (int)_tray.rect.width;
            for (int i = 0; i < _run.Pending.Count; i++)
            {
                var d = Loot.Get(_run.Pending[i]);
                if (d == null) continue;
                int w = d.W * Cell, h = d.H * Cell;
                if (tx + w > tw) { tx = 0; ty += rowH + 4; rowH = 0; }
                if (i == _selPending) Ui.Image(_tray, "Sel", Placeholder.White(), new Color(1f, 0.85f, 0.4f, 0.9f)).rectTransform.Place(tx - 2, ty - 2, w + 2, h + 2);
                var bg = Ui.Image(_tray, "Pend", Placeholder.White(), RCol(d.Rarity, 0.3f), raycast: true);
                bg.rectTransform.Place(tx, ty, w - 2, h - 2);
                Icon(_tray, LootArt(d), tx, ty, w - 2, h - 2, Mathf.Min(d.W, d.H) >= 2 ? 2 : 1);
                int idx = i;
                string id = d.Id;
                var c = bg.gameObject.AddComponent<UiClick>();
                c.Left = () => ClickPending(idx);
                c.Double = () => { _selPending = idx; ClickPending(idx); };
                c.Right = () => { if (_held != null) CancelHeld(); else Deselect(); };
                c.Hover = on => _hoverId = on ? id : (_hoverId == id ? null : _hoverId);
                tx += w + 4; rowH = Mathf.Max(rowH, h);
            }
            int used = _run.Bag.UsedCells;
            _value.text = $"가방 {_run.Bag.Value}닢 · 안전 칸 {_run.Safe.Value}닢 · {used}/{Tower.BagW * Tower.BagH}칸";
            if (_heldRt != null) _heldRt.SetAsLastSibling();
            _shownId = "?"; // 옆 창 다시
        }

        /// <summary>돌린 물건: 아이콘을 90° 돌려 그린다(픽셀은 그대로).</summary>
        static void RotateIcon(Image img)
        {
            var rt = img.rectTransform;
            var c = rt.anchoredPosition + new Vector2(rt.sizeDelta.x * 0.5f, -rt.sizeDelta.y * 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = c;
            rt.localEulerAngles = new Vector3(0, 0, 90f);
        }

        // ───────────── 고르기 · 집기 · 놓기 ─────────────

        void OnCell(GridView v, int x, int y)
        {
            if (_held == null)
            {
                var it = v.G.At(x, y);
                if (it == null) { Deselect(); return; }
                if (it != _selItem) // 처음 누르면 고르기(옆 창)
                {
                    _selItem = it; _selPending = -1;
                    AudioManager.SfxOr("sfx_ui_select", "sfx_ui_click", 0.5f);
                    Rebuild();
                    return;
                }
                v.G.Remove(it); // 고른 것을 한 번 더 = 집기
                _selItem = null;
                Hold(it.Id, it.Rot, v.G, it.X, it.Y);
                return;
            }
            if (v.G.Fits(_held, x, y, _heldRot))
            {
                _selItem = v.G.Place(_held, x, y, _heldRot);
                Drop();
                AudioManager.SfxOr("sfx_card_place", "sfx_ui_click", 0.6f);
                return;
            }
            // 하나만 걸리면 맞바꾸기
            var (w, h) = LootGrid.Size(_held, _heldRot);
            LootItem block = null;
            int n = 0;
            foreach (var it in v.G.Items)
                if (x < it.X + it.W && it.X < x + w && y < it.Y + it.H && it.Y < y + h) { block = it; n++; }
            if (n == 1 && v.G.Fits(_held, x, y, _heldRot, block))
            {
                v.G.Remove(block);
                _selItem = v.G.Place(_held, x, y, _heldRot);
                Drop();
                Hold(block.Id, block.Rot, v.G, block.X, block.Y);
                return;
            }
            AudioManager.SfxOr("sfx_buy_fail", "sfx_ui_cancel", 0.5f);
        }

        void ClickPending(int i)
        {
            if (_held != null || i < 0 || i >= _run.Pending.Count) return;
            if (_selPending != i) { _selPending = i; _selItem = null; AudioManager.SfxOr("sfx_ui_select", "sfx_ui_click", 0.5f); Rebuild(); return; }
            string id = _run.Pending[i];
            _run.Pending.RemoveAt(i);
            _selPending = -1;
            Hold(id, false, null, 0, 0);
        }

        void Deselect()
        {
            if (_selItem == null && _selPending < 0) return;
            _selItem = null; _selPending = -1;
            Rebuild();
        }

        void Hold(string id, bool rot, LootGrid from, int fx, int fy)
        {
            _held = id; _heldRot = rot; _fromGrid = from; _fromX = fx; _fromY = fy; _fromRot = rot;
            _heldRt = Ui.Rect("Held", _box); // 화면 전체 기준(물건 다시 그리기와 따로)
            _heldRt.SetAsLastSibling();
            AudioManager.SfxOr("sfx_pick", "sfx_card_pick", 0.6f);
            DrawHeld();
            Rebuild();
        }

        void DrawHeld()
        {
            if (_heldRt == null) return;
            foreach (Transform t in _heldRt) Destroy(t.gameObject);
            var d = Loot.Get(_held);
            var (w, h) = LootGrid.Size(_held, _heldRot);
            _heldRt.sizeDelta = new Vector2(w * Cell, h * Cell);
            var bg = Ui.Image(_heldRt, "Bg", Placeholder.White(), new Color(1f, 0.85f, 0.4f, 0.25f));
            bg.rectTransform.Place(0, 0, w * Cell, h * Cell);
            var img = Icon(_heldRt, LootArt(d), 0, 0, w * Cell, h * Cell, Mathf.Min(w, h) >= 2 ? 2 : 1);
            if (_heldRot) RotateIcon(img);
        }

        void Drop()
        {
            _held = null; _fromGrid = null;
            if (_heldRt != null) Destroy(_heldRt.gameObject);
            _heldRt = null;
            Rebuild();
        }

        /// <summary>들고 있던 것을 원래 자리로(자리가 찼으면 빈 곳, 그것도 없으면 주운 것으로).</summary>
        void CancelHeld()
        {
            if (_held == null) return;
            string id = _held;
            if (_fromGrid == null) _run.Pending.Insert(0, id);
            else
            {
                _selItem = _fromGrid.Place(id, _fromX, _fromY, _fromRot) ?? _fromGrid.AutoPlace(id);
                if (_selItem == null) _run.Pending.Insert(0, id);
            }
            AudioManager.SfxOr("sfx_ui_cancel", "sfx_ui_click", 0.5f);
            Drop();
        }

        void Discard()
        {
            if (_held != null) { AudioManager.SfxOr("sfx_furn_pick", "sfx_ui_cancel", 0.6f); Drop(); return; }
            DiscardSelected();
        }

        /// <summary>고른 것을 버림(옆 창 [버리기]).</summary>
        void DiscardSelected()
        {
            if (_selItem != null) { _bag.G.Remove(_selItem); _safe.G.Remove(_selItem); _selItem = null; }
            else if (_selPending >= 0 && _selPending < _run.Pending.Count) { _run.Pending.RemoveAt(_selPending); _selPending = -1; }
            else return;
            AudioManager.SfxOr("sfx_furn_pick", "sfx_ui_cancel", 0.6f);
            Rebuild();
        }

        /// <summary>고른 것을 안전 칸으로(빈자리가 있으면).</summary>
        void ToSafe()
        {
            string id = _selItem?.Id ?? (_selPending >= 0 && _selPending < _run.Pending.Count ? _run.Pending[_selPending] : null);
            if (id == null || (_selItem != null && _safe.G.Items.Contains(_selItem))) return;
            var keep = _selItem;
            if (keep != null) _bag.G.Remove(keep);
            var placed = _safe.G.AutoPlace(id);
            if (placed == null) { if (keep != null) _bag.G.Items.Add(keep); AudioManager.SfxOr("sfx_buy_fail", "sfx_ui_cancel", 0.5f); return; }
            if (keep == null) { _run.Pending.RemoveAt(_selPending); _selPending = -1; }
            _selItem = placed;
            AudioManager.SfxOr("sfx_card_place", "sfx_ui_click", 0.6f);
            Rebuild();
        }

        void AutoPlace()
        {
            if (_held != null) CancelHeld();
            // 큰 것부터 넣어야 잘 들어간다
            var order = new List<string>(_run.Pending);
            order.Sort((a, b) => (Loot.Get(b)?.Cells ?? 0).CompareTo(Loot.Get(a)?.Cells ?? 0));
            int placed = 0;
            foreach (var id in order)
                if (_run.Bag.AutoPlace(id) != null) { _run.Pending.Remove(id); placed++; }
            _selPending = -1;
            AudioManager.SfxOr(placed > 0 ? "sfx_card_place" : "sfx_buy_fail", "sfx_ui_click", 0.6f);
            Rebuild();
        }

        // ───────────── 옆 창(사용자 11-30 "클릭하면 오른쪽 옆 UI에 가격·이야기") ─────────────

        string ShownId()
        {
            if (_held != null) return _held;
            if (_bag != null)
            {
                if (_selItem != null) return _selItem.Id;
                if (_selPending >= 0 && _run != null && _selPending < _run.Pending.Count) return _run.Pending[_selPending];
                if (_hoverId != null) return _hoverId;
                return _hv != null ? _hv.G.At(_hx, _hy)?.Id : null;
            }
            return _selKind ?? _hoverId;
        }

        void RefreshDetail()
        {
            if (_detail == null) return;
            string id = ShownId();
            if (id == _shownId) return;
            _shownId = id;
            foreach (Transform t in _detail) Destroy(t.gameObject);
            var d = Loot.Get(id);
            int x = RX + 14, y = LY + 12, w = RW - 28;
            if (d == null)
            {
                T(_detail, "유실물을 누르면", Ui.Small, '4', RX, LY + 200, RW, 12, TextAlignmentOptions.Midline);
                T(_detail, "여기에 값과 이야기가 나온다.", Ui.Small, '4', RX, LY + 216, RW, 12, TextAlignmentOptions.Midline);
                if (_s != null && _buyer != null && _s.Stash.Count > 0) SellAllButton();
                return;
            }
            Ui.Image(_detail, "IconBg", Placeholder.White(), RCol(d.Rarity, 0.3f)).rectTransform.Place(x, y, 72, 72);
            Icon(_detail, LootArt(d), x, y, 72, 72, 2);
            T(_detail, d.Name, Ui.Big, Rarity.Col(d.Rarity), x + 84, y + 6, w - 84, 14);
            T(_detail, $"{Rarity.Name(d.Rarity)} · {d.W}×{d.H}칸", Ui.Small, '6', x + 84, y + 26, w - 84, 12);
            int count = 0;
            if (_s != null) foreach (var sid in _s.Stash) if (sid == d.Id) count++;
            T(_detail, $"판매가 {d.Value}닢" + (count > 1 ? $" · {count}개 {d.Value * count}닢" : ""), Ui.Small, 'h', x + 84, y + 44, w - 84, 12);
            Ui.Image(_detail, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(x, y + 84, w, 1);
            T(_detail, d.Desc, Ui.Small, '7', x, y + 94, w, 30, TextAlignmentOptions.TopLeft, wrap: true);
            string story = Loot.StoryOf(d);
            if (story != null) T(_detail, story, Ui.Small, '6', x, y + 132, w, 60, TextAlignmentOptions.TopLeft, wrap: true);
            T(_detail, d.BossOnly ? "나오는 곳: 탑 우두머리" : $"나오는 곳: 탑 {d.MinFloor}~{d.MaxFloor}층", Ui.Tiny, '4', x, y + 204, w, 10);
            int by = LY + LH - 40;
            if (_bag != null && _held == null && (_selItem != null || _selPending >= 0))
            {
                B(_detail, "안전 칸으로", x, by, 96, 26, ToSafe);
                B(_detail, "집기", x + 104, by, 96, 26, PickSelected);
                B(_detail, "버리기", x + 208, by, w - 208, 26, DiscardSelected);
            }
            else if (_s != null && _buyer != null && _selKind == d.Id && count > 0)
            {
                B(_detail, $"이것 팔기 ({d.Value}닢)", x, by - 34, w, 26, () => SellOne(d.Id));
                SellAllButton();
            }
        }

        void PickSelected()
        {
            if (_selItem != null)
            {
                var it = _selItem;
                var g = _bag.G.Items.Contains(it) ? _bag.G : _safe.G;
                g.Remove(it); _selItem = null;
                Hold(it.Id, it.Rot, g, it.X, it.Y);
            }
            else if (_selPending >= 0) ClickPending(_selPending);
        }

        // ───────────── 닫기 ─────────────

        /// <summary>창을 떠날 때(닫기·Tab 창 닫기): 주운 것이 남았으면 "두고 갈까?"를 묻는다. 물었으면 true.</summary>
        public bool ConfirmLeave(Action proceed)
        {
            if (_held != null) CancelHeld();
            if (_run == null || _run.Pending.Count == 0 || _box == null || _bag == null) return false;
            if (_confirm != null) return true;
            _confirm = Ui.Rect("Confirm", _box).Place(0, 0, Layout.UiW, Layout.UiH);
            Ui.Image(_confirm, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.5f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            var p = Ui.Panel(_confirm, "Box", dark: false, raycast: true).rectTransform;
            p.Place((Layout.UiW - 320) / 2, (Layout.UiH - 110) / 2, 320, 110);
            T(p, $"주운 것 {_run.Pending.Count}개({Loot.ValueOf(_run.Pending)}닢)를 두고 갈까?", Ui.Small, '7', 16, 16, 288, 16);
            T(p, "가방에 안 넣은 것은 여기 버려진다.", Ui.Small, '4', 16, 36, 288, 14);
            B(p, "두고 간다", 16, 66, 136, 28, () => { _run.Pending.Clear(); Destroy(_confirm.gameObject); _confirm = null; proceed?.Invoke(); });
            B(p, "다시 넣는다", 168, 66, 136, 28, () => { Destroy(_confirm.gameObject); _confirm = null; });
            return true;
        }

        /// <summary>Esc: 묻는 창 닫기 · 들고 있으면 되돌리기 · 고른 것이 있으면 풀기. 무언가 했으면 true(Tab 창이 닫히지 않게).</summary>
        public bool Cancel()
        {
            if (_confirm != null) { Destroy(_confirm.gameObject); _confirm = null; return true; }
            if (_held != null) { CancelHeld(); return true; }
            if (_selItem != null || _selPending >= 0 || _selKind != null)
            {
                _selItem = null; _selPending = -1; _selKind = null;
                if (_bag != null) Rebuild();
                else if (_s != null) ShowStash(_s, _buyer, _changed, _closed);
                _shownId = "?";
                return true;
            }
            return false;
        }

        void TryClose()
        {
            if (ConfirmLeave(Close)) return;
            Close();
        }

        /// <summary>떠남(Tab 창에서 다른 탭으로 · 닫힘): 들고 있던 것은 제자리로.</summary>
        public void Leave()
        {
            if (_held != null) CancelHeld();
        }

        public void Close()
        {
            if (_box == null) return;
            if (_held != null) CancelHeld();
            if (_embedded) { CloseRequested?.Invoke(); return; }
            Kill();
            AudioManager.SfxOr("sfx_ui_close", "sfx_ui_click", 0.4f);
            var c = _closed;
            _closed = null;
            c?.Invoke();
        }

        void Update()
        {
            if (_box == null) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (kb != null && Time.frameCount != _openFrame)
            {
                if (_bag != null && kb.rKey.wasPressedThisFrame && _held != null) { _heldRot = !_heldRot; DrawHeld(); AudioManager.SfxOr("sfx_ui_hover", "sfx_ui_click", 0.4f); }
                else if (!_embedded && kb.escapeKey.wasPressedThisFrame) { if (!Cancel()) TryClose(); }
                else if (!_embedded && kb.bKey.wasPressedThisFrame) TryClose();
            }
            if (_box == null) return;
            if (_bag != null)
            {
                // 들고 있는 것은 마우스를 따라감: 왼쪽 위 칸의 가운데가 커서(놓이는 자리 = 커서가 올라간 칸부터)
                if (_heldRt != null && mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(_box, mouse.position.ReadValue(), null, out var p))
                {
                    var (w, h) = LootGrid.Size(_held, _heldRot);
                    _heldRt.Place(p.x - Cell * 0.5f, -p.y - Cell * 0.5f, w * Cell, h * Cell);
                }
                PaintCells();
            }
            RefreshDetail();
        }

        void PaintCells()
        {
            foreach (var v in new[] { _bag, _safe })
            {
                for (int y = 0; y < v.G.H; y++)
                    for (int x = 0; x < v.G.W; x++)
                        v.Cells[y * v.G.W + x].color = CellCol(v, v.G.At(x, y) != null);
                if (_held == null || _hv != v) continue;
                var (w, h) = LootGrid.Size(_held, _heldRot);
                bool ok = v.G.Fits(_held, _hx, _hy, _heldRot);
                Color c = ok ? new Color(0.45f, 0.85f, 0.55f, 0.9f) : new Color(0.9f, 0.35f, 0.35f, 0.85f);
                for (int y = _hy; y < _hy + h && y < v.G.H; y++)
                    for (int x = _hx; x < _hx + w && x < v.G.W; x++)
                        v.Cells[y * v.G.W + x].color = c;
            }
        }

        System.Collections.IEnumerator AutoBag()
        {
            var mine = _box;
            yield return new WaitForSeconds(1.0f);
            if (_box != mine || _box == null) yield break;
            AutoPlace();
            yield return new WaitForSeconds(1.2f);
            if (_box != mine || _box == null) yield break;
            _run.Pending.Clear();
            Close();
        }

        /// <summary>캡처용: 빈 곳에 넣기 → 첫 물건 고르기(옆 창) → 남은 것(없으면 그 물건)을 집어 (3,2) 칸 위에 올린 상태.</summary>
        System.Collections.IEnumerator Demo()
        {
            yield return new WaitForSeconds(1.2f);
            if (_box == null) yield break;
            AutoPlace();
            if (_run.Bag.Items.Count > 0) { _selItem = _run.Bag.Items[0]; Rebuild(); }
            yield return new WaitForSeconds(1.0f);
            if (_box == null) yield break;
            if (_run.Pending.Count > 0) { _selPending = 0; ClickPending(0); }
            else PickSelected();
            _hv = _bag; _hx = 3; _hy = 2;
        }

        // ───────────── 마을: 보관함 · 팔기 ─────────────

        /// <summary>보관함(같은 것끼리 묶음). buyer = 상인 이름(눌러서 고르고 옆 창에서 팔기 · 전부 팔기). changed = 은화가 바뀐 뒤.</summary>
        public void ShowStash(GameState s, string buyer, Action changed, Action closed = null)
        {
            string keepSel = _selKind;
            _run = null; _s = s; _buyer = buyer; _changed = changed;
            bool sell = buyer != null;
            var box = Open(sell ? $"{buyer}에게 유실물을 판다" : "보관함");
            _closed = closed;
            _selKind = keepSel != null && s.Stash.Contains(keepSel) ? keepSel : null;
            var kinds = new List<string>();
            var count = new Dictionary<string, int>();
            foreach (var id in s.Stash) { if (!count.ContainsKey(id)) { count[id] = 0; kinds.Add(id); } count[id]++; }
            kinds.Sort((a, b) => (Loot.Get(b)?.Value ?? 0).CompareTo(Loot.Get(a)?.Value ?? 0));
            T(box, sell ? $"{buyer}에게 판다" : "보관함 — 탑에서 들고 나온 것", Ui.Big, '7', LX + 10, LY + 7, 400, 14);
            T(box, $"{s.Stash.Count}개 · 모두 {Loot.ValueOf(s.Stash)}닢 · 가진 은화 {s.Silver}닢 · 판 값 누계 {s.LootSold}닢", Ui.Small, '6', LX + 10, LY + 28, LW - 20, 12);
            const int cols = 4, tw = 136, th = 44, gap = 6;
            int x0 = LX + 12, y0 = LY + 50;
            if (kinds.Count == 0) T(box, "비었다. 탑에서 주운 것을 가방에 넣어 들고 나오면 여기 쌓인다.", Ui.Small, '4', x0, y0 + 10, LW - 24, 14);
            for (int i = 0; i < kinds.Count; i++)
            {
                var d = Loot.Get(kinds[i]);
                int x = x0 + (i % cols) * (tw + gap), y = y0 + (i / cols) * (th + gap);
                if (d.Id == _selKind) Ui.Image(box, "Sel", Placeholder.White(), new Color(1f, 0.85f, 0.4f, 0.9f)).rectTransform.Place(x - 2, y - 2, tw + 4, th + 4);
                var bg = Ui.Image(box, "Tile", Placeholder.White(), RCol(d.Rarity, 0.2f), raycast: true);
                bg.rectTransform.Place(x, y, tw, th);
                Icon(box, LootArt(d), x + 2, y + 2, 40, 40);
                T(box, d.Name + (count[d.Id] > 1 ? $" ×{count[d.Id]}" : ""), Ui.Small, Rarity.Col(d.Rarity), x + 44, y + 6, tw - 48, 14);
                T(box, $"{d.Value}닢", Ui.Small, '6', x + 44, y + 24, tw - 48, 12);
                string id = d.Id;
                var c = bg.gameObject.AddComponent<UiClick>();
                c.Hover = on => _hoverId = on ? id : (_hoverId == id ? null : _hoverId);
                c.Left = () => { _selKind = id; AudioManager.SfxOr("sfx_ui_select", "sfx_ui_click", 0.5f); ShowStash(s, buyer, changed, closed); };
                if (sell) c.Double = () => SellOne(id);
            }
            T(box, sell ? "클릭: 고르기(오른쪽에 값·이야기) · 더블클릭: 하나 팔기" : "클릭: 고르기(오른쪽에 값·이야기) · 구룩·보로에게 가져가면 판다", Ui.Tiny, '5', LX + 12, LY + LH - 18, LW - 24, 10);
            if (sell && s.Stash.Count > 0 && DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoSell());
            if (DebugAutomation.Arg("-cdLootSel") is string ls && _selKind == null && s.Stash.Contains(ls)) _selKind = ls; // 캡처용
        }

        void SellAllButton()
        {
            if (_s == null || _buyer == null || _s.Stash.Count == 0) return;
            B(_detail, $"전부 판다 ({Loot.ValueOf(_s.Stash)}닢)", RX + 14, LY + LH - 40, RW - 28, 26, () => { Sold(Loot.SellAll(_s)); _selKind = null; _changed?.Invoke(); ShowStash(_s, _buyer, _changed, _closed); });
        }

        void SellOne(string id)
        {
            if (_s == null || _buyer == null) return;
            Sold(Loot.Sell(_s, _s.Stash.IndexOf(id)));
            _changed?.Invoke();
            ShowStash(_s, _buyer, _changed, _closed);
        }

        void Sold(int got)
        {
            if (got <= 0) return;
            AudioManager.SfxOr("sfx_buy", "sfx_card_place", 0.7f);
        }

        System.Collections.IEnumerator AutoSell()
        {
            var mine = _box;
            yield return new WaitForSeconds(1.5f);
            if (_box != mine || _box == null) yield break;
            Sold(Loot.SellAll(_s)); _changed?.Invoke();
            ShowStash(_s, _buyer, _changed, _closed);
        }
    }
}
