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
    /// 조작: 클릭 = 고르기(옆 창) · 고른 것을 한 번 더 / 더블클릭 = 집기 · 빈 칸 클릭 = 놓기 · R 돌리기(0→1→2→3, 시계 방향) · 우클릭 되돌리기 · 하나만 걸리면 맞바꿈.
    /// 사용자 12-07: 모양 블록(차지하는 칸 기준으로 놓기·맞바꾸기·미리보기) · 같은 것 위에 놓으면 겹치기 · Shift+클릭 = 무더기에서 하나만 집기(들고 있으면 하나 더).
    /// </summary>
    public sealed class LootPanel : MonoBehaviour
    {
        public bool IsOpen => _box != null;
        public const int Cell = 40;
        /// <summary>Tab 창 안에서 "닫아 달라"(자동 넣기 캡처 등).</summary>
        public Action CloseRequested;

        RectTransform _root, _box, _items, _confirm, _detail, _overRt;
        bool _embedded;
        TowerRun _run;
        GameState _s;
        string _buyer;
        Action _closed, _changed;
        TextMeshProUGUI _value;
        int _openFrame;

        sealed class GridView { public LootGrid G; public int X, Y; public Image[] Cells; }
        GridView _bag, _safe, _tmp;
        /// <summary>임시 칸에도 자리가 없어 못 늘어놓은 것(칸이 비면 저절로 들어간다).</summary>
        readonly List<string> _overflow = new List<string>();

        // 들고 있는 것(무더기면 개수까지)
        string _held;
        int _heldRot, _heldCount = 1;
        LootGrid _fromGrid;
        int _fromX, _fromY, _fromRot;
        LootItem _fromItem; // 하나만 떼어 든 무더기(되돌리면 여기로 다시 얹는다)
        RectTransform _heldRt;
        // 고른 것(옆 창) · 마우스가 올라간 칸
        LootItem _selItem;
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

        /// <summary>
        /// 그림 찾기(사용자 12-07): 모양 그림 파일 loot_&lt;icon&gt;(Art/UI/loot_shapes, 물건마다 한 파일) → ui_loot_shapes/&lt;icon&gt; → ui_loot/&lt;icon&gt;.
        /// 모양 그림은 캔버스 = 바운딩 박스(칸당 32px), 모양 밖은 투명. 없으면 null(모양이면 ShapeArt가 대체 그림).
        /// </summary>
        public static Sprite LootArt(LootDef d) => d == null ? null : GameAssets.Instance.Sprite("loot_" + d.Icon, "ui_loot_shapes/" + d.Icon, "ui_loot/" + d.Icon);
        public static Sprite RelicArt(string artId) => artId == null ? null : GameAssets.Instance.Sprite("ui_relics/" + (Artifacts.Get(artId)?.Icon ?? (artId.StartsWith("art_") ? artId.Substring(4) : artId))); // Icon = 그림을 빌려 쓰는 아티팩트(12-08)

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

        // ───────────── 모양 블록 · 겹치기 그림(사용자 12-07) ─────────────

        static List<(int x, int y)> Occupied(LootDef d, int rot) => d != null ? d.CellsAt(rot) : new List<(int x, int y)> { (0, 0) };
        static bool Occ(LootDef d, int rot, int x, int y) => d != null ? d.FilledAt(rot, x, y) : x == 0 && y == 0;

        /// <summary>차지하는 칸을 물들인다(rot번 돌린 모양, 칸 = cell px, 박스 왼쪽 위 (x, y)). 이웃한 찬 칸 쪽은 틈 없이 잇고 바깥쪽만 inset만큼 들인다(음수 = 바깥으로).</summary>
        static void ShapeCells(Transform parent, LootDef d, int rot, int x, int y, int cell, int inset, Color col, string name)
        {
            foreach (var (cx, cy) in Occupied(d, rot))
            {
                int l = Occ(d, rot, cx - 1, cy) ? 0 : inset, r = Occ(d, rot, cx + 1, cy) ? 0 : inset;
                int t = Occ(d, rot, cx, cy - 1) ? 0 : inset, b = Occ(d, rot, cx, cy + 1) ? 0 : inset;
                Ui.Image(parent, name, Placeholder.White(), col).rectTransform.Place(x + cx * cell + l, y + cy * cell + t, cell - l - r, cell - t - b);
            }
        }

        /// <summary>격자 칸 위 유실물 그림: (x, y) = rot번 돌린 바운딩 박스 왼쪽 위(칸 = Cell px), pad = 상자에서 뺄 px(주운 것 줄).</summary>
        static void ItemArt(Transform parent, LootDef d, int x, int y, int rot, int pad = 0)
        {
            var (w, h) = d != null ? d.SizeAt(rot) : (1, 1);
            int cw = w * Cell - pad, ch = h * Cell - pad;
            if (d != null && d.Shape != null) { ShapeArt(parent, d, x, y, cw, ch, rot, 1f, Cell); return; }
            var img = Icon(parent, LootArt(d), x, y, cw, ch, Mathf.Min(w, h) >= 2 ? 2 : 1); // 네모: 옛 32px 아이콘(2×2 이상은 2배)
            if (LootDef.Norm(rot) != 0) RotateIcon(img.rectTransform, rot);
        }

        /// <summary>
        /// 모양 그림: 캔버스 = 바운딩 박스(칸당 32px, 피벗 = 캔버스 가운데 · 잘린 스프라이트도 자리 되찾음)를 cw×ch 상자 가운데에 scale배로, rot번 시계 방향으로 돌려서.
        /// 그림이 없으면 차지하는 칸(cell px)을 물들이고 첫 칸 가운데에 비슷한 기존 아이콘(AltIcon, ui_loot).
        /// </summary>
        static void ShapeArt(Transform parent, LootDef d, int x, int y, int cw, int ch, int rot, float scale, int cell)
        {
            rot = LootDef.Norm(rot);
            var s = LootArt(d);
            if (s == null)
            {
                var (rw, rh) = d.SizeAt(rot);
                int ox = x + (cw - rw * cell) / 2, oy = y + (ch - rh * cell) / 2;
                ShapeCells(parent, d, rot, ox, oy, cell, Mathf.Max(1, cell / 10), RCol(d.Rarity, 0.45f), "Block");
                var alt = GameAssets.Instance.Sprite("ui_loot/" + (d.AltIcon ?? d.Icon));
                var cells = d.CellsAt(rot);
                var (ax, ay) = cells.Count > 0 ? cells[0] : (0, 0);
                if (cell >= 32) Icon(parent, alt, ox + ax * cell, oy + ay * cell, cell, cell);
                else Icon(parent, alt, x, y, cw, ch);
                return;
            }
            int bw = d.W * 32, bh = d.H * 32; // 안 돌린 그림 캔버스
            var holder = Ui.Rect("Art", parent).Place(x + (cw - bw) / 2, y + (ch - bh) / 2, bw, bh);
            var img = Ui.Image(holder, "Icon", s, Color.white);
            var r = s.rect;
            var p = s.pivot;
            int left = Mathf.RoundToInt(bw * 0.5f - p.x), bottom = Mathf.RoundToInt(bh * 0.5f - p.y);
            img.type = Image.Type.Simple;
            img.rectTransform.Place(left, bh - bottom - (int)r.height, r.width, r.height);
            RotateIcon(holder, rot); // 가운데 기준(줄일 때도 가운데로)
            if (scale != 1f) holder.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>작은 상자(cw×ch) 안에 모양 그림을 통째로(옆 창 · 보관함): 줄인 칸 + 그림(1배를 넘지 않게).</summary>
        static void ShapeThumb(Transform parent, LootDef d, int x, int y, int cw, int ch)
        {
            float scale = Mathf.Min(1f, Mathf.Min(cw / (d.W * 32f), ch / (d.H * 32f)));
            int cell = Mathf.Max(4, Mathf.FloorToInt(32 * scale));
            if (LootArt(d) != null) ShapeCells(parent, d, 0, x + (cw - d.W * cell) / 2, y + (ch - d.H * cell) / 2, cell, 1, RCol(d.Rarity, 0.35f), "Block");
            ShapeArt(parent, d, x, y, cw, ch, 0, scale, cell);
        }

        /// <summary>겹친 개수: 칸(x, y, Cell px) 오른쪽 아래 작은 숫자.</summary>
        static void CountLabel(RectTransform p, int x, int y, int n)
        {
            if (n <= 1) return;
            T(p, n.ToString(), Ui.Tiny, '7', x + 2, y + Cell - 12, Cell - 5, 10, TextAlignmentOptions.MidlineRight).WithShadow();
        }

        static string SizeText(LootDef d)
            => (d.Shape != null ? $"{d.Cells}칸 모양({d.W}×{d.H})" : $"{d.W}×{d.H}칸") + (d.MaxStack > 1 ? $" · {d.MaxStack}개까지 겹침" : "");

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
            _selItem = null; _selKind = null; _hoverId = null; _shownId = "?";
            return _box;
        }

        void Kill()
        {
            if (_box != null) Destroy(_box.gameObject);
            _box = null; _items = null; _overRt = null; _confirm = null; _heldRt = null; _detail = null;
            _bag = _safe = _tmp = _hv = null;
            _held = null; _fromItem = null; _heldCount = 1;
        }

        // ───────────── 탑 안: 가방 ─────────────

        /// <summary>Tab 창 "유실물" 탭: 탑 안이면 가방, 마을이면 보관함.</summary>
        public void ShowFor(GameState s)
        {
            if (s.Run != null) ShowBag(s.Run, null);
            else ShowStash(s, null, null);
        }

        /// <summary>가방. 주운 것(run.Pending)은 아래 임시 칸(13×5)에 늘어놓고 자유롭게 옮긴다(사용자 12-08). 닫을 때 임시 칸에 남은 것은 버린다(물어봄).</summary>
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
            T(box, "R: 돌리기(네 방향) · 우클릭: 되돌리기", Ui.Tiny, '4', rx, GY + 62, 260, 10);
            T(box, "하나만 걸리면 맞바꾼다", Ui.Tiny, '4', rx, GY + 74, 260, 10);
            T(box, "같은 것 위에 놓으면 겹친다(동전 등)", Ui.Tiny, '4', rx, GY + 86, 260, 10);
            T(box, "Shift+클릭: 겹친 것에서 하나만 집기", Ui.Tiny, '4', rx, GY + 98, 260, 10);
            int by = GY + Tower.BagH * Cell + 8, bw = (Tower.BagW * Cell - 8) / 2;
            B(box, "가방에 다 넣기", GX, by, bw, 26, AutoPlace); // 임시 칸 것을 큰 것부터 가방 빈 곳에
            var trash = Ui.Image(box, "Trash", Placeholder.White(), (Color)Palette.A('k', 0.35f), raycast: true);
            trash.rectTransform.Place(GX + bw + 8, by, bw, 26);
            T(trash.rectTransform, "버리기 (들고 와서 클릭)", Ui.Small, 'n', 0, 0, bw, 26, TextAlignmentOptions.Midline);
            var tc = trash.gameObject.AddComponent<UiClick>();
            tc.Left = Discard;
            tc.Right = CancelHeld;
            T(box, "임시 칸 — 주운 것 · 가방 정리할 때 잠깐 두는 곳", Ui.Small, 'B', GX, by + 38, 330, 12);
            T(box, "가방에 넣어야 가져간다", Ui.Tiny, '4', GX + 330, by + 39, Tower.TmpW * Cell - 330, 10, TextAlignmentOptions.MidlineRight);
            SyncIn();
            _tmp = BuildGrid(box, run.LootTmp, GX, by + 56);
            _overRt = Ui.Rect("Over", box).Place(GX, by + 56 + Tower.TmpH * Cell + 4, Tower.TmpW * Cell, 12);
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
                    click.Left = () => ClickCell(v, ix, iy, false);
                    click.Double = () => ClickCell(v, ix, iy, true);
                    click.Right = () => { if (_held != null) CancelHeld(); else Deselect(); };
                    click.Hover = on => { if (on) { _hv = v; _hx = ix; _hy = iy; } else if (_hv == v && _hx == ix && _hy == iy) { _hv = null; _hx = _hy = -1; } };
                    v.Cells[cy * g.W + cx] = c;
                }
            return v;
        }

        Color CellCol(GridView v, bool used) => v == _safe ? (Color)Palette.A('p', used ? 0.55f : 0.35f) : v == _tmp ? (Color)Palette.A('1', used ? 0.85f : 0.6f) : (Color)Palette.A('2', used ? 0.9f : 0.75f);
        /// <summary>마우스가 올라간 물건이 차지한 칸(빈손일 때).</summary>
        Color HoverCol(GridView v) => v == _safe ? (Color)Palette.A('p', 0.75f) : v == _tmp ? (Color)Palette.A('2', 0.95f) : (Color)Palette.A('3', 0.95f);

        /// <summary>격자 위 물건 · 주운 것 줄 · 값 글을 다시 그린다.</summary>
        void Rebuild()
        {
            if (_box == null || _bag == null) return;
            foreach (Transform t in _items) Destroy(t.gameObject);
            foreach (Transform t in _overRt) Destroy(t.gameObject);
            for (int i = 0; i < _overflow.Count;) { if (_run.LootTmp.AutoPlace(_overflow[i]) != null) _overflow.RemoveAt(i); else i++; } // 칸이 비었으면 밀린 것부터
            // 같은 것 덜 찬 무더기는 저절로 합친다(12-09). 고른 무더기가 합쳐져 없어졌으면 고름을 푼다
            foreach (var v in new[] { _bag, _safe, _tmp }) v.G.Consolidate();
            if (_selItem != null && GridOf(_selItem) == null) _selItem = null;
            foreach (var v in new[] { _bag, _safe, _tmp })
                foreach (var it in v.G.Items)
                {
                    var d = it.Def;
                    int x = v.X + it.X * Cell, y = v.Y + it.Y * Cell;
                    // 차지하는 칸만(모양 블록의 빈 칸은 비워 둔다)
                    if (it == _selItem) ShapeCells(_items, d, it.Rot, x, y, Cell, 0, new Color(1f, 0.85f, 0.4f, 0.9f), "Sel");
                    ShapeCells(_items, d, it.Rot, x, y, Cell, 2, RCol(d?.Rarity ?? 0, 0.25f), "Item");
                    ItemArt(_items, d, x, y, it.Rot);
                    var (ax, ay) = LootGrid.Anchor(it.Id, it.Rot);
                    CountLabel(_items, x + ax * Cell, y + ay * Cell, it.Count);
                }
            if (_overflow.Count > 0) // 임시 칸에도 못 늘어놓은 것: 누르면 하나 집는다
            {
                var ob = Ui.Image(_overRt, "OverBtn", Placeholder.White(), (Color)Palette.A('m', 0.25f), raycast: true);
                ob.rectTransform.Place(0, 0, Tower.TmpW * Cell, 12);
                T(_overRt, $"자리가 없어 못 늘어놓은 것 {_overflow.Count}개 — 누르면 하나 집는다", Ui.Tiny, 'm', 4, 1, Tower.TmpW * Cell - 8, 10);
                var oc = ob.gameObject.AddComponent<UiClick>();
                oc.Left = () => { if (_held != null || _overflow.Count == 0) return; string oid = _overflow[0]; _overflow.RemoveAt(0); Hold(oid, 0, 1, null, 0, 0); };
            }
            SyncOut();
            int used = _run.Bag.UsedCells;
            _value.text = $"가방 {_run.Bag.Value}닢 · 안전 칸 {_run.Safe.Value}닢 · {used}/{Tower.BagW * Tower.BagH}칸";
            if (_heldRt != null) _heldRt.SetAsLastSibling();
            _shownId = "?"; // 옆 창 다시
        }

        /// <summary>돌린 물건: 그림을 rot번 시계 방향 90°씩 돌려 그린다(제 가운데 기준, 픽셀은 그대로). Place로 놓은 뒤에 부른다.</summary>
        static void RotateIcon(RectTransform rt, int rot)
        {
            var c = rt.anchoredPosition + new Vector2(rt.sizeDelta.x * 0.5f, -rt.sizeDelta.y * 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = c;
            rt.localEulerAngles = new Vector3(0, 0, -90f * LootDef.Norm(rot)); // UI는 +가 반시계 → 시계 방향은 −
        }

        // ───────────── 고르기 · 집기 · 놓기 ─────────────

        static bool ShiftHeld()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.shiftKey.isPressed;
        }

        /// <summary>격자 칸 클릭(dbl = 더블클릭). Shift = 하나만 집기가 먼저.</summary>
        void ClickCell(GridView v, int x, int y, bool dbl)
        {
            if (ShiftHeld() && TakeOne(v, x, y)) return;
            if (dbl && _held == null)
            {
                var it = v.G.At(x, y);
                if (it == null) return;
                _selItem = it; // 더블클릭 = 바로 집기
            }
            OnCell(v, x, y);
        }

        /// <summary>
        /// Shift+클릭(사용자 12-07 "겹친 것에서 하나만"): 빈손이면 무더기에서 하나만 떼어 집고(하나뿐이면 그냥 집기),
        /// 같은 것을 들고 있으면 그 무더기에서 하나 더 집는다(MaxStack까지). 아무것도 안 했으면 false.
        /// </summary>
        bool TakeOne(GridView v, int x, int y)
        {
            var it = v.G.At(x, y);
            if (it == null) return false;
            if (_held == null)
            {
                _selItem = null;
                if (it.Count > 1) { it.Count--; Hold(it.Id, it.Rot, 1, v.G, it.X, it.Y, it); }
                else { v.G.Remove(it); Hold(it.Id, it.Rot, 1, v.G, it.X, it.Y); }
                return true;
            }
            if (_held != it.Id || _heldCount >= (it.Def?.MaxStack ?? 1)) return false;
            if (it.Count > 1) it.Count--;
            else { v.G.Remove(it); if (_selItem == it) _selItem = null; }
            _heldCount++;
            AudioManager.SfxOr("sfx_pick", "sfx_card_pick", 0.6f);
            DrawHeld();
            Rebuild();
            return true;
        }

        void OnCell(GridView v, int x, int y)
        {
            if (_held == null)
            {
                var it = v.G.At(x, y);
                if (it == null) { Deselect(); return; }
                if (it != _selItem) // 처음 누르면 고르기(옆 창)
                {
                    _selItem = it;
                    AudioManager.SfxOr("sfx_ui_select", "sfx_ui_click", 0.5f);
                    Rebuild();
                    return;
                }
                v.G.Remove(it); // 고른 것을 한 번 더 = 집기(무더기는 통째로)
                _selItem = null;
                Hold(it.Id, it.Rot, it.Count, v.G, it.X, it.Y);
                return;
            }
            // 같은 것 무더기 위 = 겹치기(사용자 12-07). 다 못 얹으면 남은 것은 계속 든다
            var on = v.G.At(x, y);
            if (on != null && on.Id == _held && on.Room > 0)
            {
                _heldCount -= v.G.StackOnto(on, _held, _heldCount);
                _selItem = on;
                AudioManager.SfxOr("sfx_card_place", "sfx_ui_click", 0.6f);
                if (_heldCount <= 0) Drop();
                else { DrawHeld(); Rebuild(); }
                return;
            }
            // 커서가 올라간 칸 = 든 것의 첫 칸(손잡이) → 바운딩 박스 왼쪽 위는 그만큼 앞
            var (ax, ay) = LootGrid.Anchor(_held, _heldRot);
            int ox = x - ax, oy = y - ay;
            // 빈자리에 내려놓아도 같은 것 덜 찬 무더기가 있으면 거기에 먼저 얹는다(12-09)
            foreach (var same in v.G.Items)
                if (_heldCount > 0 && same.Id == _held && same.Room > 0) { _heldCount -= v.G.StackOnto(same, _held, _heldCount); _selItem = same; }
            if (_heldCount <= 0) { Drop(); AudioManager.SfxOr("sfx_card_place", "sfx_ui_click", 0.6f); return; }
            if (v.G.Fits(_held, ox, oy, _heldRot))
            {
                _selItem = v.G.Place(_held, ox, oy, _heldRot, _heldCount);
                Drop();
                AudioManager.SfxOr("sfx_card_place", "sfx_ui_click", 0.6f);
                return;
            }
            // 하나만 걸리면 맞바꾸기(차지하는 칸 기준)
            var blocks = v.G.Blockers(_held, ox, oy, _heldRot);
            if (blocks != null && blocks.Count == 1 && v.G.Fits(_held, ox, oy, _heldRot, blocks[0]))
            {
                var block = blocks[0];
                v.G.Remove(block);
                _selItem = v.G.Place(_held, ox, oy, _heldRot, _heldCount);
                Drop();
                Hold(block.Id, block.Rot, block.Count, v.G, block.X, block.Y);
                return;
            }
            AudioManager.SfxOr("sfx_buy_fail", "sfx_ui_cancel", 0.5f);
        }

        /// <summary>
        /// 임시 칸 맞추기(창을 열 때): Pending(정본)에 없는 것은 칸에서 빼고, 칸에 없는 Pending은 빈 곳에 큰 것부터.
        /// 자리가 없으면 _overflow(칸이 비면 Rebuild가 넣는다).
        /// </summary>
        void SyncIn()
        {
            var need = new Dictionary<string, int>();
            foreach (var id in _run.Pending) need[id] = need.TryGetValue(id, out var n) ? n + 1 : 1;
            var fl = _run.LootTmp.Items;
            for (int i = fl.Count - 1; i >= 0; i--)
            {
                var it = fl[i];
                need.TryGetValue(it.Id, out var n);
                int keep = Math.Min(n, it.Count);
                if (keep <= 0) { fl.RemoveAt(i); continue; }
                it.Count = keep;
                need[it.Id] = n - keep;
            }
            _overflow.Clear();
            var rest = new List<string>();
            foreach (var id in _run.Pending) if (need.TryGetValue(id, out var n) && n > 0) { rest.Add(id); need[id] = n - 1; }
            rest.Sort((a, b) => (Loot.Get(b)?.Cells ?? 0).CompareTo(Loot.Get(a)?.Cells ?? 0));
            foreach (var id in rest) if (_run.LootTmp.AutoPlace(id) == null) _overflow.Add(id);
        }

        /// <summary>Pending = 임시 칸에 놓인 것 + 밀린 것(다른 곳의 "두고 갈까?" · 판 끝 계산이 그대로 Pending을 본다).</summary>
        void SyncOut()
        {
            _run.Pending.Clear();
            _run.Pending.AddRange(_run.LootTmp.Ids());
            _run.Pending.AddRange(_overflow);
        }

        LootGrid GridOf(LootItem it) => it == null ? null : _bag.G.Items.Contains(it) ? _bag.G : _safe.G.Items.Contains(it) ? _safe.G : _tmp.G.Items.Contains(it) ? _tmp.G : null;

        void Deselect()
        {
            if (_selItem == null) return;
            _selItem = null;
            Rebuild();
        }

        /// <summary>집어 든다. count = 무더기 개수 · fromItem = 하나만 떼어 낸 무더기(되돌리면 거기로).</summary>
        void Hold(string id, int rot, int count, LootGrid from, int fx, int fy, LootItem fromItem = null)
        {
            _held = id; _heldRot = LootDef.Norm(rot); _heldCount = Math.Max(1, count);
            _fromGrid = from; _fromX = fx; _fromY = fy; _fromRot = _heldRot; _fromItem = fromItem;
            _heldRt = Ui.Rect("Held", _box); // 화면 전체 기준(물건 다시 그리기와 따로)
            _heldRt.SetAsLastSibling();
            AudioManager.SfxOr("sfx_pick", "sfx_card_pick", 0.6f);
            DrawHeld();
            Rebuild();
        }

        /// <summary>마우스를 따라다니는 든 것: 차지하는 칸만 물들이고 그림 · 개수.</summary>
        void DrawHeld()
        {
            if (_heldRt == null) return;
            foreach (Transform t in _heldRt) Destroy(t.gameObject);
            var d = Loot.Get(_held);
            var (w, h) = LootGrid.Size(_held, _heldRot);
            _heldRt.sizeDelta = new Vector2(w * Cell, h * Cell);
            ShapeCells(_heldRt, d, _heldRot, 0, 0, Cell, 0, new Color(1f, 0.85f, 0.4f, 0.25f), "Bg");
            ItemArt(_heldRt, d, 0, 0, _heldRot);
            var (ax, ay) = LootGrid.Anchor(_held, _heldRot);
            CountLabel(_heldRt, ax * Cell, ay * Cell, _heldCount);
        }

        void Drop()
        {
            _held = null; _fromGrid = null; _fromItem = null; _heldCount = 1;
            if (_heldRt != null) Destroy(_heldRt.gameObject);
            _heldRt = null;
            Rebuild();
        }

        /// <summary>들고 있던 것을 원래 자리로(떼어 낸 무더기 → 원래 자리 → 빈 곳 → 그것도 없으면 주운 것으로). 무더기는 개수 그대로.</summary>
        void CancelHeld()
        {
            if (_held == null) return;
            string id = _held;
            int left = _heldCount;
            if (_fromGrid != null)
            {
                if (_fromItem != null && _fromGrid.Items.Contains(_fromItem))
                {
                    left -= _fromGrid.StackOnto(_fromItem, id, left);
                    _selItem = _fromItem;
                }
                if (left > 0)
                {
                    var back = _fromGrid.Place(id, _fromX, _fromY, _fromRot, left);
                    if (back != null) { _selItem = back; left = 0; }
                }
                if (left > 0)
                {
                    left -= _fromGrid.AutoPlaceMany(id, left, out var last);
                    if (last != null) _selItem = last;
                }
            }
            if (left > 0) left -= _run.LootTmp.AutoPlaceMany(id, left, out _); // 그래도 남으면 임시 칸 → 밀린 것
            for (; left > 0; left--) _overflow.Insert(0, id);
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
            if (_selItem == null) return;
            GridOf(_selItem)?.Remove(_selItem); _selItem = null;
            AudioManager.SfxOr("sfx_furn_pick", "sfx_ui_cancel", 0.6f);
            Rebuild();
        }

        /// <summary>고른 것을 안전 칸으로(빈자리가 있으면).</summary>
        void ToSafe()
        {
            MoveSelected(_safe.G);
        }

        /// <summary>고른 것(가방·임시 칸)을 to 격자 빈 곳으로(무더기는 들어가는 만큼, 못 옮긴 나머지는 제자리).</summary>
        void MoveSelected(LootGrid to)
        {
            var keep = _selItem;
            var from = GridOf(keep);
            if (keep == null || from == null || from == to) return;
            string id = keep.Id;
            int n = keep.Count;
            from.Remove(keep);
            int put = to.AutoPlaceMany(id, n, out var placed); // 무더기는 들어가는 만큼(같은 것 무더기 먼저 채움)
            if (put == 0) { from.Items.Add(keep); AudioManager.SfxOr("sfx_buy_fail", "sfx_ui_cancel", 0.5f); return; }
            if (put < n) { keep.Count = n - put; from.Items.Add(keep); } // 못 옮긴 나머지는 제자리에
            _selItem = placed;
            AudioManager.SfxOr("sfx_card_place", "sfx_ui_click", 0.6f);
            Rebuild();
        }

        void AutoPlace()
        {
            if (_held != null) CancelHeld();
            // 큰 것부터 넣어야 잘 들어간다
            var order = new List<LootItem>(_run.LootTmp.Items);
            order.Sort((a, b) => (b.Def?.Cells ?? 0).CompareTo(a.Def?.Cells ?? 0));
            int placed = 0;
            foreach (var it in order)
            {
                int put = _run.Bag.AutoPlaceMany(it.Id, it.Count, out _);
                placed += put;
                if (put >= it.Count) _run.LootTmp.Remove(it); else it.Count -= put;
            }
            for (int i = 0; i < _overflow.Count;) { if (_run.Bag.AutoPlace(_overflow[i]) != null) { _overflow.RemoveAt(i); placed++; } else i++; }
            if (_selItem != null && GridOf(_selItem) == null) _selItem = null;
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
                if (_hoverId != null) return _hoverId;
                return _hv != null ? _hv.G.At(_hx, _hy)?.Id : null;
            }
            return _selKind ?? _hoverId;
        }

        /// <summary>옆 창에 보이는 무더기 개수(ShownId와 같은 차례, 가방에서만).</summary>
        int ShownCount()
        {
            if (_held != null) return _heldCount;
            if (_bag == null) return 1;
            if (_selItem != null) return _selItem.Count;
            if (_hoverId != null) return 1;
            return _hv != null ? (_hv.G.At(_hx, _hy)?.Count ?? 1) : 1;
        }

        void RefreshDetail()
        {
            if (_detail == null) return;
            string id = ShownId();
            int stack = ShownCount();
            string key = id == null ? null : id + "#" + stack; // 개수가 바뀌어도 다시 그림
            if (key == _shownId) return;
            _shownId = key;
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
            if (d.Shape != null) ShapeThumb(_detail, d, x, y, 72, 72);
            else Icon(_detail, LootArt(d), x, y, 72, 72, 2);
            T(_detail, d.Name, Ui.Big, Rarity.Col(d.Rarity), x + 84, y + 6, w - 84, 14);
            T(_detail, $"{Rarity.Name(d.Rarity)} · {SizeText(d)}", Ui.Small, '6', x + 84, y + 26, w - 84, 12);
            int count = 0;
            if (_s != null) foreach (var sid in _s.Stash) if (sid == d.Id) count++;
            int many = _s != null ? count : stack; // 보관함 = 가진 수 · 가방 = 그 무더기 개수
            T(_detail, $"판매가 {d.Value}닢" + (many > 1 ? $" · {many}개 {d.Value * many}닢" : ""), Ui.Small, 'h', x + 84, y + 44, w - 84, 12);
            Ui.Image(_detail, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(x, y + 84, w, 1);
            T(_detail, d.Desc, Ui.Small, '7', x, y + 94, w, 30, TextAlignmentOptions.TopLeft, wrap: true);
            string story = Loot.StoryOf(d);
            if (story != null) T(_detail, story, Ui.Small, '6', x, y + 132, w, 60, TextAlignmentOptions.TopLeft, wrap: true);
            T(_detail, d.BossOnly ? "나오는 곳: 탑 우두머리" : $"나오는 곳: 탑 {d.MinFloor}~{d.MaxFloor}층", Ui.Tiny, '4', x, y + 204, w, 10);
            int by = LY + LH - 40;
            if (_bag != null && _held == null && _selItem != null)
            {
                bool onTmp = GridOf(_selItem) == _tmp.G;
                if (onTmp) B(_detail, "가방에 넣기", x, by - 32, w, 26, () => MoveSelected(_bag.G));
                else B(_detail, "임시 칸으로", x, by - 32, w, 26, () => MoveSelected(_tmp.G));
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
                var g = GridOf(it);
                if (g == null) return;
                g.Remove(it); _selItem = null;
                Hold(it.Id, it.Rot, it.Count, g, it.X, it.Y);
            }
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
            T(p, $"임시 칸의 {_run.Pending.Count}개({Loot.ValueOf(_run.Pending)}닢)를 두고 갈까?", Ui.Small, '7', 16, 16, 288, 16);
            T(p, "가방에 안 넣은 것은 여기 버려진다.", Ui.Small, '4', 16, 36, 288, 14);
            B(p, "두고 간다", 16, 66, 136, 28, () => { _run.ClearPending(); _overflow.Clear(); Destroy(_confirm.gameObject); _confirm = null; proceed?.Invoke(); });
            B(p, "다시 넣는다", 168, 66, 136, 28, () => { Destroy(_confirm.gameObject); _confirm = null; });
            return true;
        }

        /// <summary>Esc: 묻는 창 닫기 · 들고 있으면 되돌리기 · 고른 것이 있으면 풀기. 무언가 했으면 true(Tab 창이 닫히지 않게).</summary>
        public bool Cancel()
        {
            if (_confirm != null) { Destroy(_confirm.gameObject); _confirm = null; return true; }
            if (_held != null) { CancelHeld(); return true; }
            if (_selItem != null || _selKind != null)
            {
                _selItem = null; _selKind = null;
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
                if (_bag != null && kb.rKey.wasPressedThisFrame && _held != null) { _heldRot = (_heldRot + 1) % 4; DrawHeld(); AudioManager.SfxOr("sfx_ui_hover", "sfx_ui_click", 0.4f); } // 0→1→2→3(시계 방향)
                else if (!_embedded && kb.escapeKey.wasPressedThisFrame) { if (!Cancel()) TryClose(); }
                else if (!_embedded && kb.bKey.wasPressedThisFrame) TryClose();
            }
            if (_box == null) return;
            if (_bag != null)
            {
                // 들고 있는 것은 마우스를 따라감: 첫 칸(손잡이)의 가운데가 커서(놓이는 자리 = 커서가 올라간 칸에 첫 칸)
                if (_heldRt != null && mouse != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(_box, mouse.position.ReadValue(), null, out var p))
                {
                    var (w, h) = LootGrid.Size(_held, _heldRot);
                    var (ax, ay) = LootGrid.Anchor(_held, _heldRot);
                    _heldRt.Place(p.x - Cell * (ax + 0.5f), -p.y - Cell * (ay + 0.5f), w * Cell, h * Cell);
                }
                PaintCells();
            }
            RefreshDetail();
        }

        void PaintCells()
        {
            foreach (var v in new[] { _bag, _safe, _tmp })
            {
                for (int y = 0; y < v.G.H; y++)
                    for (int x = 0; x < v.G.W; x++)
                        v.Cells[y * v.G.W + x].color = CellCol(v, v.G.At(x, y) != null);
                if (_hv != v || _hx < 0 || _hy < 0 || _hx >= v.G.W || _hy >= v.G.H) continue;
                var on = v.G.At(_hx, _hy);
                if (_held == null)
                {
                    // 빈손: 마우스가 올라간 물건이 차지한 칸만 밝게
                    if (on != null)
                        foreach (var (cx, cy) in Occupied(on.Def, on.Rot))
                        {
                            int gx = on.X + cx, gy = on.Y + cy;
                            if (gx >= 0 && gy >= 0 && gx < v.G.W && gy < v.G.H) v.Cells[gy * v.G.W + gx].color = HoverCol(v);
                        }
                    continue;
                }
                Color good = new Color(0.45f, 0.85f, 0.55f, 0.9f), bad = new Color(0.9f, 0.35f, 0.35f, 0.85f);
                if (on != null && on.Id == _held && on.Room > 0) { v.Cells[_hy * v.G.W + _hx].color = good; continue; } // 겹치기
                // 놓일 자리 미리보기: 차지하는 칸만 초록(들어감) / 빨강(안 들어감)
                var (ax, ay) = LootGrid.Anchor(_held, _heldRot);
                int ox = _hx - ax, oy = _hy - ay;
                Color c = v.G.Fits(_held, ox, oy, _heldRot) ? good : bad;
                foreach (var (cx, cy) in LootGrid.CellsOf(_held, _heldRot))
                {
                    int gx = ox + cx, gy = oy + cy;
                    if (gx >= 0 && gy >= 0 && gx < v.G.W && gy < v.G.H) v.Cells[gy * v.G.W + gx].color = c;
                }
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
            _run.ClearPending(); _overflow.Clear();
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
            if (_run.LootTmp.Items.Count > 0) _selItem = _run.LootTmp.Items[0];
            PickSelected();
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
                if (d.Shape != null) ShapeThumb(box, d, x + 2, y + 2, 40, 40);
                else Icon(box, LootArt(d), x + 2, y + 2, 40, 40);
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
