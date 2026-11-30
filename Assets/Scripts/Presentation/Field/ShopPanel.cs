using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>집·가게 화면에서 쓰는 그림 찾기와 "칸 안에 1:1로 놓기"(UI_SPEC 12-3·12-4: 축소·확대 없음, 넘치면 칸에서 잘림).</summary>
    public static class HomeArt
    {
        /// <summary>가구 그림(없으면 대신 쓰는 소품).</summary>
        public static Sprite Furniture(FurnitureDef d)
        {
            var a = GameAssets.Instance;
            return a.Sprite(d.Id) ?? a.Anim(d.Id)?.defaultSprite ?? (d.Alt != null ? a.Sprite(d.Alt) ?? a.Anim(d.Alt)?.defaultSprite : null);
        }

        /// <summary>바닥·벽 견본: floor_wood → iso_floor_wood, wall_plaster → iso_wall_plaster_r.</summary>
        public static Sprite Style(StyleDef s) => GameAssets.Instance.Sprite("iso_" + s.Id + (s.Wall ? "_r" : ""));

        public static Sprite Cell(string tag)
        {
            var a = GameAssets.Instance;
            return a.Bordered(a.Sprite("ui_cell/" + tag) ?? a.Sprite("ui_cell/normal") ?? a.Sprite("ui_cell"), new Vector4(4, 4, 4, 4));
        }

        /// <summary>
        /// (x, y, w, h) 칸 안쪽에 그림을 원래 크기로 가운데에 놓는다. 칸보다 크면 가장자리가 잘린다.
        /// offset을 주면 가운데 대신 그림의 그 점(왼쪽 위 기준 px)이 칸의 왼쪽 위에 온다(카드 일러스트 잘라 보기).
        /// </summary>
        public static Image Clipped(Transform parent, Sprite s, int x, int y, int w, int h, float alpha = 1f, Vector2Int? offset = null)
        {
            var clip = Ui.Image(parent, "Clip", Placeholder.White());
            clip.rectTransform.Place(x, y, w, h);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var img = Ui.Image(clip.rectTransform, "Art", s, new Color(1f, 1f, 1f, alpha));
            img.type = Image.Type.Simple;
            if (s == null) { img.enabled = false; return img; }
            int sw = Mathf.RoundToInt(s.rect.width), sh = Mathf.RoundToInt(s.rect.height);
            if (offset.HasValue) img.rectTransform.Place(-offset.Value.x, -offset.Value.y, sw, sh);
            else img.rectTransform.Place(Mathf.FloorToInt((w - sw) / 2f), sh > h ? h - sh : Mathf.FloorToInt((h - sh) / 2f), sw, sh); // 넘치면 아래 가운데 기준(검수 #11 N4)
            return img;
        }

        /// <summary>쪽 넘김 버튼(24×20)에 화살표 아이콘(ui_icons/page_l·page_r)을 (+4, +2)에 얹는다. 아이콘이 없으면 글자 "&lt;" "&gt;"가 남는다.</summary>
        public static Image PageIcon(Button b, bool left)
        {
            var s = GameAssets.Instance.Icon(left ? "page_l" : "page_r");
            if (s == null) return null;
            var lab = b.transform.Find("Label");
            if (lab != null) lab.gameObject.SetActive(false);
            var img = Ui.Image(b.transform, "Icon", s);
            Ui.PlaceSprite(img, 4, 2, 16, 16);
            return img;
        }

        /// <summary>쪽 넘김 버튼 켜고 끄기: 꺼지면 아이콘 α0.4.</summary>
        public static void SetPage(Button b, Image icon, bool on)
        {
            b.interactable = on;
            if (icon != null) icon.color = new Color(1f, 1f, 1f, on ? 1f : 0.2f);
        }
    }

    /// <summary>
    /// 가게 창(UI_SPEC 12-4): 창 (180,60,600,420) 고정. 물건 줄 6줄/쪽(그림 칸 · 이름 · 한 줄 설명 · 값 · 가진 수 · [사기]),
    /// 알림 줄, 쪽 넘김, [닫기](Esc·우클릭). 확인창 없이 바로 산다. 카드 가게(미나)와 가구 가게(보로)가 같이 쓴다.
    /// 좌표 주석의 절대 좌표 − (180, 60) = 창 안 좌표.
    /// </summary>
    public sealed class ShopPanel : MonoBehaviour
    {
        public bool IsOpen => _rt != null && _rt.gameObject.activeSelf;

        RectTransform _root, _rt, _panel, _rows;
        TextMeshProUGUI _title, _silver, _note, _page;
        Image _coin, _prevIcon, _nextIcon;
        Button _prev, _next;
        GameState _s;
        List<ShopItem> _items;
        Action _onChange;
        Action<bool> _dim;
        int _openFrame, _pageIndex;
        Coroutine _noteCo;
        const int PerPage = 6, RowH = 50;
        GameAssets A => GameAssets.Instance;

        /// <summary>dim = 모달 딤 켜고 끄기(HUD 아래에 깔리는 11-0 딤. 가게 창이 떠도 HUD는 밝게 보인다).</summary>
        public static ShopPanel Create(RectTransform root, Action<bool> dim)
        {
            var p = root.gameObject.AddComponent<ShopPanel>();
            p._root = root;
            p._dim = dim;
            p.Build();
            return p;
        }

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        Button Btn(Transform p, string name, string label, int x, int y, int w, int h, Action onClick, float size)
        {
            var b = Ui.Button(p, name, label, () => onClick(), "ui_button", size);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, w, h, sliced: true, canvasH: 20);
            var lab = b.transform.Find("Label");
            int th = size >= Ui.Big ? 14 : 12;
            if (lab != null) ((RectTransform)lab).Place(0, (h - th) / 2, w, th);
            return b;
        }

        void Build()
        {
            _rt = Ui.Rect("Shop", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            var s = A.UiSprite("ui_dialog");
            var img = s != null ? Ui.Image(_rt, "Panel", s) : Ui.Panel(_rt, "Panel", dark: true);
            img.raycastTarget = true;
            _panel = img.rectTransform.Place(180, 60, 600, 420);
            var rc = img.gameObject.AddComponent<UiClick>();
            rc.Right = Close; // 창 위 우클릭 = 닫기
            _title = T(_panel, "", Ui.Big, '7', 16, 14, 360, 14);
            _silver = T(_panel, "", Ui.Big, '7', 464, 14, 120, 14, TextAlignmentOptions.MidlineRight);
            _coin = Ui.Image(_panel, "Coin", A.Icon("coin"));
            _coin.enabled = _coin.sprite != null;
            Ui.Image(_panel, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(16, 34, 568, 1);
            _rows = Ui.Rect("Rows", _panel).Place(0, 0, 600, 420);
            _note = T(_panel, "", Ui.Small, 'w', 16, 352, 400, 12);
            _prev = Btn(_panel, "Prev", "<", 16, 380, 24, 20, () => Turn(-1), Ui.Small);
            _page = T(_panel, "", Ui.Small, '5', 44, 384, 40, 12, TextAlignmentOptions.Midline);
            _next = Btn(_panel, "Next", ">", 88, 380, 24, 20, () => Turn(+1), Ui.Small);
            _prevIcon = HomeArt.PageIcon(_prev, true);
            _nextIcon = HomeArt.PageIcon(_next, false);
            Btn(_panel, "Close", "닫기", 484, 380, 100, 26, Close, Ui.Big);
            _rt.gameObject.SetActive(false);
        }

        static string Title(string shop) => shop == "mirel" ? "미렐의 각인대" : shop == "mina" ? "졸린 물레 — 카드" : "보로의 노점 — 가구·바닥·벽";
        /// <summary>제목 옆 작은 글(각인대: 스토리 세션 문구).</summary>
        static string Sub(string shop) => shop == "mirel" ? "출근할 때마다 새 패 5장" : "";
        TextMeshProUGUI _sub;
        string _shopId;

        void Describe(ShopItem it, out string name, out string desc, out int have, out Sprite art, out Vector2Int? crop)
        {
            crop = null;
            if (it.Kind == "card")
            {
                var c = Cards.Get(it.Id);
                var tx = CardText.Get(c);
                name = c.Name;
                // 카드 면의 줄을 이어서(사용자 11-30 "카드 설명이 잘림": 한 줄 330 안에 들어가는 짧은 글)
                desc = $"{Rarity.Name(c.Rarity)} · {c.TreeName} — {tx.Line1}" + (string.IsNullOrEmpty(tx.Line2) ? "" : " " + tx.Line2) + (string.IsNullOrEmpty(tx.Bonus) ? "" : " · " + tx.Bonus);
                have = _s.OwnedCount(it.Id);
                art = A.CardArt(it.Id);
                crop = new Vector2Int(14, 6); // 카드 일러스트의 (14, 6)부터 36×36
            }
            else if (it.Kind == "furn")
            {
                var f = Furniture.Get(it.Id);
                var l = StoryDb.Get("furn_" + it.Id);
                name = l != null && l.t.Length > 0 ? l.t[0] : f.Name;
                desc = l != null && l.t.Length > 1 ? l.t[1] : (f.Rug ? "바닥에 까는 깔개" : $"{f.W}×{f.D}칸");
                have = _s.Home.OwnedCount(it.Id);
                art = HomeArt.Furniture(f);
            }
            else
            {
                var st = Furniture.Style(it.Id);
                var l = StoryDb.Get("furn_" + it.Id);
                name = l != null && l.t.Length > 0 ? l.t[0] : st.Name;
                desc = l != null && l.t.Length > 1 ? l.t[1] : (st.Wall ? "벽 모양" : "바닥 모양");
                have = _s.Home.Styles.Contains(it.Id) ? 1 : 0;
                art = HomeArt.Style(st);
            }
        }

        public void Open(string shop, GameState s, Action onChange, string greet = null)
        {
            _s = s; _onChange = onChange;
            _items = Shops.Of(shop, s);
            _shopId = shop;
            _title.text = Title(shop);
            if (_sub == null) _sub = T(_panel, "", Ui.Small, '5', 0, 16, 300, 12);
            _sub.text = Sub(shop);
            _sub.rectTransform.Place(16 + Mathf.CeilToInt(_title.GetPreferredValues(_title.text).x) + 10, 16, 300, 12);
            _note.text = "";
            _pageIndex = 0;
            _openFrame = Time.frameCount;
            _rt.gameObject.SetActive(true);
            _rt.SetAsLastSibling();
            _dim?.Invoke(true);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
            Rebuild();
            if (!string.IsNullOrEmpty(greet)) Note(greet, '6', 5f);
        }

        int Pages => Mathf.Max(1, (_items.Count + PerPage - 1) / PerPage);

        void Turn(int d)
        {
            int p = Mathf.Clamp(_pageIndex + d, 0, Pages - 1);
            if (p == _pageIndex) return;
            _pageIndex = p;
            AudioManager.Sfx("sfx_ui_click", 0.6f);
            Rebuild();
        }

        void Rebuild()
        {
            foreach (Transform c in _rows) Destroy(c.gameObject);
            string silver = $"{_s.Silver}닢";
            _silver.text = silver;
            int sw = Mathf.CeilToInt(_silver.GetPreferredValues(silver).x);
            _silver.rectTransform.Place(584 - sw - 2, 14, sw + 2, 14);                 // 오른쪽 끝 764에 맞춤
            if (_coin.enabled) Ui.PlaceSprite(_coin, 584 - sw - 20, 12, 16, 16);
            bool paged = Pages > 1;
            _prev.gameObject.SetActive(paged); _next.gameObject.SetActive(paged); _page.gameObject.SetActive(paged);
            HomeArt.SetPage(_prev, _prevIcon, _pageIndex > 0); HomeArt.SetPage(_next, _nextIcon, _pageIndex < Pages - 1);
            _page.text = $"{_pageIndex + 1} / {Pages}";

            for (int r = 0; r < PerPage; r++)
            {
                int i = _pageIndex * PerPage + r;
                if (i >= _items.Count) break;
                var it = _items[i];
                Describe(it, out string name, out string desc, out int have, out var art, out var crop);
                bool sold = _s.SoldOut(it), can = _s.CanBuy(it);
                int y = 40 + RowH * r; // 줄 (192, 100 + 50i, 576, 48)
                var row = Ui.Image(_rows, "Row", Placeholder.White(), new Color(0f, 0f, 0f, 0f), raycast: true);
                row.rectTransform.Place(12, y, 576, 48);
                var hover = row.gameObject.AddComponent<UiClick>();
                hover.Hover = on => row.color = on ? (Color)Palette.K('a') : new Color(0f, 0f, 0f, 0f);
                hover.Right = Close;
                var cell = HomeArt.Cell("normal");
                (cell != null ? Ui.Image(_rows, "Cell", cell) : Ui.Panel(_rows, "Cell", dark: true)).rectTransform.Place(16, y + 4, 40, 40);
                HomeArt.Clipped(_rows, art, 18, y + 6, 36, 36, sold ? 0.2f : 1f, crop);
                char nameCol = sold ? '4' : it.Kind == "card" && Cards.Get(it.Id) is CardDef cd ? Rarity.Col(cd.Rarity) : '7'; // 카드 = 등급 색
                T(_rows, name, Ui.Big, nameCol, 64, y + 6, 300, 14);
                T(_rows, desc, Ui.Small, '5', 64, y + 24, 330, 12);
                var coin = Ui.Image(_rows, "Coin", A.Icon("coin"));
                coin.enabled = coin.sprite != null;
                if (coin.enabled) Ui.PlaceSprite(coin, 408, y + 6, 16, 16);
                T(_rows, sold ? "—" : $"{it.Price}닢", Ui.Small, sold ? '4' : can ? '7' : 'm', 426, y + 8, 50, 12);
                bool style = it.Kind == "style";
                T(_rows, style ? (have > 0 ? "가짐" : "") : $"가진 수 {have}", Ui.Tiny, style ? 'w' : '5', 408, y + 28, 80, 10);
                var item = it;
                var b = Btn(_rows, "Buy", sold && !style ? "품절" : "사기", 500, y + 10, 84, 26, () => Buy(item), Ui.Big);
                b.interactable = can;
                if (!can) // 꺼진 버튼 글자: 색 4, 그림자 없음(UI_SPEC 7절, 검수 #12 O1)
                {
                    var lab = b.transform.Find("Label");
                    if (lab != null)
                    {
                        lab.GetComponent<TextMeshProUGUI>().color = Palette.K('4');
                        foreach (var sh in lab.GetComponents<TextShadow>()) Destroy(sh);
                    }
                }
            }
        }

        void Buy(ShopItem it)
        {
            Describe(it, out string name, out _, out _, out _, out _);
            if (_s.Buy(it))
            {
                AudioManager.SfxOr("sfx_buy", "sfx_silver", 0.8f);
                Note(StoryDb.Text("shop_buy_ok", "샀다: {name}").Replace("{name}", name) + (it.Kind == "card" ? " — Tab 덱에서 넣을 수 있다" : ""), 'w');
                _onChange?.Invoke();
            }
            else
            {
                AudioManager.SfxOr("sfx_buy_fail", "sfx_clash_fail", 0.5f);
                Note(StoryDb.Text("shop_no_silver", "은화가 모자라다."), 'm');
            }
            Rebuild();
        }

        /// <summary>알림 줄: 2초 뒤 지운다.</summary>
        void Note(string text, char color, float secs = 2f)
        {
            _note.text = text;
            _note.color = Palette.K(color);
            if (_noteCo != null) StopCoroutine(_noteCo);
            _noteCo = StartCoroutine(NoteCo(secs));
        }

        IEnumerator NoteCo(float secs)
        {
            yield return new WaitForSecondsRealtime(secs);
            _note.text = "";
            _noteCo = null;
        }

        /// <summary>자동 검증용: n번째 물건을 산다(쪽과 상관없이).</summary>
        public bool DebugBuy(int index)
        {
            if (!IsOpen || index < 0 || index >= _items.Count) return false;
            int before = _s.Silver;
            Buy(_items[index]);
            return _s.Silver < before;
        }

        /// <summary>캡처용: 그 쪽을 보여 준다.</summary>
        public void DebugPage(int page) { _pageIndex = Mathf.Clamp(page, 0, Pages - 1); Rebuild(); }

        public void Close()
        {
            if (!IsOpen) return;
            _rt.gameObject.SetActive(false);
            _dim?.Invoke(false);
            AudioManager.SfxOr("sfx_menu_close", "sfx_card_return", 0.7f);
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openFrame) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }
    }
}
