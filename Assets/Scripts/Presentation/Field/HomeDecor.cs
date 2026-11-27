using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 집 꾸미기 화면(UI_SPEC 12-3): 위 가운데 모드 패널(제목 + 조작 안내), 아래 가구 줄(탭 가구/바닥/벽 · 칸 10개/쪽 · 이름 풍선 · [끝내기] · 쪽 넘김).
    /// 가구 칸을 누르면 그 가구를 든다. 바닥·벽 칸은 누르는 즉시 집 전체에 적용된다. 놓기·집기·돌리기는 IsoField가 한다.
    /// 좌표는 UI 960×540 절대 좌표.
    /// </summary>
    public sealed class HomeDecor : MonoBehaviour
    {
        RectTransform _root, _mode, _bar, _cells, _tip;
        TextMeshProUGUI _tipText, _page;
        readonly Button[] _tabs = new Button[3];
        Button _prev, _next;
        Image _prevIcon, _nextIcon;
        public Action<string> Picked;       // 가구 id
        public Action<string> StylePicked;  // 바닥·벽 모양 id
        public Action Closed;
        public bool IsOpen => _bar != null && _bar.gameObject.activeSelf;
        int _tab, _pageIndex;
        Home _home;
        string _holding;
        const int PerPage = 10;
        static readonly string[] TabNames = { "가구", "바닥", "벽" };
        GameAssets A => GameAssets.Instance;

        public static HomeDecor Create(RectTransform root)
        {
            var d = root.gameObject.AddComponent<HomeDecor>();
            d._root = root;
            d.Build();
            return d;
        }

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        Button Btn(Transform p, string label, int x, int y, int w, int h, Action onClick, float size)
        {
            var b = Ui.Button(p, "Btn", label, () => { AudioManager.Sfx("sfx_ui_click", 0.6f); onClick(); }, "ui_button", size);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, w, h, sliced: true, canvasH: 20);
            var lab = b.transform.Find("Label");
            int th = size >= Ui.Big ? 14 : 12;
            if (lab != null) ((RectTransform)lab).Place(0, (h - th) / 2, w, th);
            return b;
        }

        RectTransform Dialog(string name, int x, int y, int w, int h)
        {
            var s = A.UiSprite("ui_dialog");
            var img = s != null ? Ui.Image(_root, name, s) : Ui.Panel(_root, name, dark: true);
            img.raycastTarget = true; // 패널 위 클릭이 방 바닥으로 새지 않게
            return img.rectTransform.Place(x, y, w, h);
        }

        void Build()
        {
            // 모드 패널 (330, 52, 300, 40)
            _mode = Dialog("DecorMode", 330, 52, 300, 40);
            T(_mode, "집 꾸미기", Ui.Big, '7', 0, 5, 300, 14, TextAlignmentOptions.Midline);
            T(_mode, "좌클릭: 놓기·집기 · R: 돌리기 · 우클릭: 넣기 · F: 끝내기", Ui.Tiny, '6', 0, 23, 300, 10, TextAlignmentOptions.Midline);

            // 가구 줄 (120, 448, 720, 84). 자식 좌표 = 절대 − (120, 448)
            _bar = Dialog("DecorBar", 120, 448, 720, 84);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _tabs[i] = Btn(_bar, TabNames[i], 12, 10 + 22 * i, 52, 20, () => { _tab = k; _pageIndex = 0; Redraw(); }, Ui.Small);
            }
            _cells = Ui.Rect("Cells", _bar).Place(0, 0, 720, 84);
            Btn(_bar, "끝내기", 604, 10, 104, 26, () => Closed?.Invoke(), Ui.Big);
            T(_bar, "F 키", Ui.Tiny, '5', 604, 40, 104, 10, TextAlignmentOptions.Midline);
            _prev = Btn(_bar, "<", 604, 54, 24, 20, () => Turn(-1), Ui.Small);
            _page = T(_bar, "1 / 1", Ui.Small, '5', 632, 58, 48, 12, TextAlignmentOptions.Midline);
            _next = Btn(_bar, ">", 684, 54, 24, 20, () => Turn(+1), Ui.Small);
            _prevIcon = HomeArt.PageIcon(_prev, true);
            _nextIcon = HomeArt.PageIcon(_next, false);

            // 이름 풍선 (칸 x − 20, 424, 88, 20)
            _tip = Ui.Panel(_root, "DecorTip", dark: true).rectTransform.Place(0, 424, 88, 20);
            _tipText = T(_tip, "", Ui.Small, '7', 0, 4, 88, 12, TextAlignmentOptions.Midline);
            Show(false);
        }

        static string NameOf(string id, string fallback)
        {
            var l = StoryDb.Get("furn_" + id);
            return l != null && l.t != null && l.t.Length > 0 ? l.t[0] : fallback;
        }

        public void Show(bool on)
        {
            _mode.gameObject.SetActive(on);
            _bar.gameObject.SetActive(on);
            _tip.gameObject.SetActive(false);
            if (on) { _mode.SetAsLastSibling(); _bar.SetAsLastSibling(); _tip.SetAsLastSibling(); _tab = 0; _pageIndex = 0; }
        }

        void Turn(int d) { _pageIndex += d; Redraw(); }

        /// <summary>캡처용: 탭 고르기(0 가구 · 1 바닥 · 2 벽).</summary>
        public void DebugTab(int tab) { _tab = Mathf.Clamp(tab, 0, 2); _pageIndex = 0; Redraw(); }

        /// <summary>집 상태가 바뀌었을 때 다시 그린다. holding = 지금 손에 든 가구(없으면 null).</summary>
        public void Refresh(Home home, string holding)
        {
            _home = home;
            _holding = holding;
            Redraw();
        }

        void Redraw()
        {
            if (_home == null) return;
            foreach (Transform c in _cells) Destroy(c.gameObject);
            _tip.gameObject.SetActive(false);
            var hoverTab = A.UiSprite("ui_button", "ui_button/hover");
            var normalTab = A.UiSprite("ui_button", "ui_button/normal", "ui_button");
            for (int i = 0; i < 3; i++) // 고른 탭은 hover 그림
                if (hoverTab != null) _tabs[i].GetComponent<Image>().sprite = i == _tab ? hoverTab : normalTab;

            // 이 탭의 칸들: (그림, 이름, 남은 수 또는 -1, 상태 태그, 누르면)
            var list = new List<(Sprite art, string name, int count, string tag, float alpha, Action click)>();
            if (_tab == 0)
            {
                foreach (var f in Furniture.All)
                {
                    if (_home.OwnedCount(f.Id) <= 0) continue;
                    bool held = _holding == f.Id;
                    int stock = _home.Stock(f.Id) - (held ? 1 : 0);
                    string id = f.Id;
                    list.Add((HomeArt.Furniture(f), NameOf(f.Id, f.Name), Mathf.Max(0, stock), held ? "select" : stock > 0 ? "normal" : "empty",
                              stock > 0 || held ? 1f : 0.2f, () => Picked?.Invoke(id)));
                }
            }
            else
            {
                foreach (var s in Furniture.Styles)
                {
                    if (s.Wall != (_tab == 2) || !_home.Styles.Contains(s.Id)) continue;
                    bool now = (s.Wall ? _home.Wall : _home.Floor) == s.Id;
                    string id = s.Id;
                    list.Add((HomeArt.Style(s), NameOf(s.Id, s.Name), -1, now ? "select" : "normal", 1f, () => StylePicked?.Invoke(id)));
                }
            }

            int pages = Mathf.Max(1, (list.Count + PerPage - 1) / PerPage);
            _pageIndex = Mathf.Clamp(_pageIndex, 0, pages - 1);
            _page.text = $"{_pageIndex + 1} / {pages}";
            HomeArt.SetPage(_prev, _prevIcon, _pageIndex > 0);
            HomeArt.SetPage(_next, _nextIcon, _pageIndex < pages - 1);

            for (int k = 0; k < PerPage; k++)
            {
                int i = _pageIndex * PerPage + k;
                if (i >= list.Count) break;
                var it = list[i];
                int x = 76 + 52 * k; // 칸 (196 + 52i, 458, 48, 48)
                var normal = HomeArt.Cell(it.tag);
                var hover = HomeArt.Cell("hover");
                var cell = normal != null ? Ui.Image(_cells, "Cell", normal) : Ui.Panel(_cells, "Cell", dark: true);
                cell.raycastTarget = true;
                cell.rectTransform.Place(x, 10, 48, 48);
                HomeArt.Clipped(_cells, it.art, x + 4, 14, 40, 40, it.alpha);
                if (it.count >= 0) T(_cells, $"×{it.count}", Ui.Tiny, it.count > 0 ? '7' : '3', x + 26, 46, 18, 10, TextAlignmentOptions.MidlineRight);
                var click = cell.gameObject.AddComponent<UiClick>();
                click.Left = () => { AudioManager.Sfx("sfx_ui_click", 0.6f); it.click(); };
                string name = it.name, tag = it.tag;
                click.Hover = on =>
                {
                    if (cell == null) return;
                    if (hover != null && tag == "normal") cell.sprite = on ? hover : normal;
                    _tip.gameObject.SetActive(on);
                    if (!on) return;
                    _tipText.text = name;
                    _tip.Place(120 + x - 20, 424, 88, 20);
                    _tip.SetAsLastSibling();
                };
            }
        }
    }
}
