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
        /// <summary>가방 탭에서 각인 부싯깃을 썼다: 화면을 닫고 쉬기 연출.</summary>
        public Action RestRequested;
        public const int TabDeck = 0, TabBag = 1, TabEquip = 2, TabLoot = 3, TabRelic = 4;
        const int TabCount = 5;
        /// <summary>지금 탭(UI_SPEC 16-0: 덱 Tab · 가방 I · 장비 C).</summary>
        public int Tab { get; private set; }
        static int _lastTab;

        RectTransform _rt, _deckRoot, _grid, _rows, _detail, _warn, _float;
        readonly Button[] _tabBtn = new Button[TabCount];
        readonly TextMeshProUGUI[] _tabL = new TextMeshProUGUI[TabCount], _tabNew = new TextMeshProUGUI[TabCount];
        // 유실물 · 아티팩트 탭(사용자 11-30 "유실물·아티팩트·장비를 Tab 한곳에서 창을 넘기며")
        RectTransform _lootRoot, _relicRoot;
        LootPanel _loot;
        TextMeshProUGUI _hp, _silver, _blank;
        readonly BagTab _bag = new BagTab();
        readonly EquipTab _equip = new EquipTab();
        static readonly string[] TabNames = { "덱 Tab", "가방 I", "장비 C", "유실물 B", "아티팩트 A" };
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

            // ── 머리띠(16-0): 탭 셋 · HP · 은화 · 빈 패 · ×
            for (int i = 0; i < TabCount; i++)
            {
                int k = i;
                _tabBtn[i] = Btn(_rt, TabNames[i], 12 + 92 * i, 6, 88, 22, () => SetTab(k, true), Ui.Small, out _tabL[i]);
                _tabNew[i] = T(_rt, "새", Ui.Tiny, 'h', 12 + 92 * i + 70, 12, 14, 10);
            }
            Header(_rt, "hp", "heart", 686, out _hp, 60);
            Header(_rt, "coin", null, 778, out _silver, 50);
            Header(_rt, "blank", null, 850, out _blank, 40);
            Btn(_rt, "×", 926, 6, 22, 22, TryClose, Ui.Small, out _);

            _deckRoot = Ui.Rect("DeckTab", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            var dr = _deckRoot;
            // ── 보유 카드(왼쪽) — 11-2를 20 내림(16-1)
            Panel(dr, "Owned", "ui_panel_inventory", 12, 32, 588, 496);
            T(dr, "보유 카드", Ui.Big, '7', 22, 39, 120, 14);
            _total = T(dr, "", Ui.Small, '8', 440, 40, 150, 12, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                _tabs[i] = Btn(dr, Filters[i], 24 + 56 * i, 62, 52, 18, () => { _filter = k; AudioManager.Sfx("sfx_ui_click", 0.6f); Refresh(); }, Ui.Small, out _tabLabels[i]);
            }
            _grid = Ui.Rect("Grid", dr).Place(0, 0, Layout.UiW, Layout.UiH);
            T(dr, "좌클릭: 고르기 · 더블클릭·우클릭: 넣기/빼기 · Tab·Esc: 닫기 · I·C·B·A: 화면 바꾸기", Ui.Tiny, '5', 24, 510, 564, 10);

            // ── 덱(오른쪽 위)
            Panel(dr, "Deck", "ui_panel_deck", 608, 32, 340, 280);
            T(dr, "덱", Ui.Big, '7', 618, 39, 40, 14);
            _deckCount = T(dr, "", Ui.Big, '7', 780, 39, 156, 14, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i < 4; i++)
            {
                var sp = A.Icon(KindIcons[i]);
                var ic = Ui.Image(dr, "Icon", sp);
                Ui.PlaceSprite(ic, 618 + 80 * i, 62, 16, 16);
                ic.enabled = sp != null;
                _kindCount[i] = T(dr, "", Ui.Small, '7', 636 + 80 * i, 64, 56, 12);
            }
            Ui.Image(dr, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(618, 82, 320, 1);
            _rows = Ui.Rect("Rows", dr).Place(0, 0, Layout.UiW, Layout.UiH);

            // ── 상세(오른쪽 아래)
            Panel(dr, "Detail", "ui_panel_portrait", 608, 320, 340, 208);
            _detail = Ui.Rect("DetailBody", dr).Place(0, 0, Layout.UiW, Layout.UiH);

            _bag.Build(_rt);
            _bag.Healed = n => { RefreshHeader(); FloatUp(n); };
            _bag.RestRequested = () => { ForceClose(); RestRequested?.Invoke(); };
            _equip.Build(_rt);
            _equip.HpChanged = n => { RefreshHeader(); if (n > 0) FloatUp(n); };
            _lootRoot = Ui.Rect("LootTab", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            _loot = LootPanel.CreateEmbedded(_lootRoot);
            _loot.CloseRequested = () => TryClose();
            _lootRoot.gameObject.SetActive(false);
            _relicRoot = Ui.Rect("RelicTab", _rt).Place(0, 0, Layout.UiW, Layout.UiH);
            _relicRoot.gameObject.SetActive(false);
            _float = Ui.Rect("Float", _rt).Place(0, 0, Layout.UiW, Layout.UiH);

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

        void Header(Transform p, string icon, string alt, int x, out TextMeshProUGUI t, int w)
        {
            var sp = A.Icon(icon) ?? (alt != null ? A.Icon(alt) : null);
            if (sp != null) Ui.PlaceSprite(Ui.Image(p, "Icon", sp), x, 9, 16, 16);
            t = T(p, "", Ui.Small, '7', x + 18, 11, w, 12);
        }

        void RefreshHeader()
        {
            if (_s == null) return;
            _hp.text = $"{_s.Hp}/{_s.MaxHp}";
            _hp.color = Palette.K(_s.Hp <= _s.MaxHp * 0.3f ? 'm' : '7');
            _silver.text = $"{_s.Silver}닢";
            _blank.text = $"{_s.BlankCards}장";
            bool[] nw = { false, BagTab.HasNew(_s), EquipTab.HasNew(_s), _s.Run != null && _s.Run.Pending.Count > 0, false };
            for (int i = 0; i < TabCount; i++)
            {
                bool on = i == Tab;
                if (_tabL[i] != null) _tabL[i].color = Palette.K(on ? 'W' : '7');
                var sp = A.UiSprite("ui_button", on ? "ui_button/hover" : "ui_button/normal", "ui_button");
                if (sp != null) _tabBtn[i].GetComponent<Image>().sprite = sp;
                _tabNew[i].gameObject.SetActive(nw[i] && !on);
            }
        }

        /// <summary>HP 숫자 위로 "+n"이 떠오름(600ms, 8px).</summary>
        void FloatUp(int n)
        {
            if (n <= 0) return;
            var t = T(_float, "+" + n, Ui.Small, 'w', 704, -2, 60, 12);
            Ui.Outline4(t);
            StartCoroutine(FloatCo(t));
        }

        System.Collections.IEnumerator FloatCo(TextMeshProUGUI t)
        {
            for (float a = 0f; a < 0.6f && t != null; a += Time.unscaledDeltaTime)
            {
                t.rectTransform.Place(704, Mathf.Round(-2 - 8 * a / 0.6f), 60, 12);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        /// <summary>탭 바꾸기(딤·틀 그대로). 떠나는 탭의 "새"를 지운다.</summary>
        public void SetTab(int t, bool sound = false)
        {
            if (t == Tab) return;
            if (Tab == TabBag) _bag.Leave(); else if (Tab == TabEquip) _equip.Leave(); else if (Tab == TabLoot) _loot.Leave();
            Tab = _lastTab = t;
            _deckRoot.gameObject.SetActive(t == TabDeck);
            _bag.Root.gameObject.SetActive(t == TabBag);
            _equip.Root.gameObject.SetActive(t == TabEquip);
            _lootRoot.gameObject.SetActive(t == TabLoot);
            _relicRoot.gameObject.SetActive(t == TabRelic);
            if (t == TabBag) _bag.Open(_s); else if (t == TabEquip) _equip.Open(_s);
            else if (t == TabLoot) _loot.ShowFor(_s);
            else if (t == TabRelic) RelicView.Build(_relicRoot, _s);
            else Refresh();
            if (sound) AudioManager.SfxOr("sfx_ui_tab", "sfx_ui_click", 0.6f);
            RefreshHeader();
        }

        // ───────────────────────── 열기 · 닫기 ─────────────────────────

        /// <summary>tab: -1 = 마지막으로 본 탭(처음엔 덱).</summary>
        public void Open(GameState s, Action onClose, int tab = -1)
        {
            _s = s; _onClose = onClose;
            _snapshot = new List<string>(s.Deck);
            _sel = null; _hover = null; _filter = 0;
            _openFrame = Time.frameCount;
            _rt.gameObject.SetActive(true);
            _rt.SetAsLastSibling();
            _warn.gameObject.SetActive(false);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
            Tab = -1;
            SetTab(tab >= 0 ? tab : _lastTab);
        }

        void TryClose()
        {
            // 탑 안: 주운 것이 남았으면 유실물 탭에서 "두고 갈까?"
            if (_s.Run != null && _s.Run.Pending.Count > 0)
            {
                if (Tab != TabLoot) SetTab(TabLoot);
                if (_loot.ConfirmLeave(TryClose)) return;
            }
            int play = _s.PlayDeckCount; // 탑 안이면 이 판 패까지 센다(사용자 12-08)
            if (play < GameState.DeckMin)
            {
                _warnBody1.text = _s.Run != null ? $"이 판 패까지 지금 {play}장이에요." : $"지금 {play}장이에요.";
                _warnBody2.text = $"{GameState.DeckMin - play}장 더 넣어야 출발할 수 있어요.";
                _warn.gameObject.SetActive(true);
                _warn.SetAsLastSibling();
                AudioManager.SfxOr("sfx_clash_fail", "sfx_card_return", 0.5f);
                return;
            }
            Close();
        }

        /// <summary>덱 검사 없이 닫음(부싯깃 쉬기). 덱이 모자라면 연 순간의 덱으로 되돌린다.</summary>
        void ForceClose()
        {
            if (_s.PlayDeckCount < GameState.DeckMin) { _s.Deck.Clear(); _s.Deck.AddRange(_snapshot); }
            Close();
        }

        void Close()
        {
            if (Tab == TabBag) _bag.Leave(); else if (Tab == TabEquip) _equip.Leave(); else if (Tab == TabLoot) _loot.Leave();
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
            if (_warn.gameObject.activeSelf)
            {
                if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) _warn.gameObject.SetActive(false);
                return;
            }
            if (kb.escapeKey.wasPressedThisFrame) { if (!(Tab == TabEquip && _equip.Cancel()) && !(Tab == TabLoot && _loot.Cancel())) TryClose(); return; }
            int want = kb.tabKey.wasPressedThisFrame ? TabDeck : kb.iKey.wasPressedThisFrame ? TabBag : kb.cKey.wasPressedThisFrame ? TabEquip
                     : kb.bKey.wasPressedThisFrame ? TabLoot : kb.aKey.wasPressedThisFrame ? TabRelic : -1;
            if (want >= 0) { if (want == Tab) TryClose(); else SetTab(want, true); return; } // 지금 탭의 키 = 닫기(덱 10장 검사는 닫을 때만)
            if (Tab == TabBag) _bag.HandleKeys(kb); else if (Tab == TabEquip) _equip.HandleKeys(kb);
        }

        // ───────────────────────── 조작 ─────────────────────────

        public void Select(string id) { if (Tab != TabDeck) SetTab(TabDeck); _sel = id; Refresh(); }

        public void Add(string id)
        {
            _sel = id;
            if (Tab != TabDeck) SetTab(TabDeck);
            if (_s.AddToDeck(id)) AudioManager.SfxOr("sfx_deck_add", "sfx_card_place");
            Refresh();
        }

        public void Remove(string id)
        {
            _sel = id;
            if (Tab != TabDeck) SetTab(TabDeck);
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
                int x = 30 + 80 * (k % 7), y = 88 + 120 * (k / 7);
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
            int runN = _s.Run != null ? _s.Run.Cards.Count : 0;
            int play = _s.PlayDeckCount;
            _deckCount.text = runN > 0 ? $"{n} / {GameState.DeckMax}장 + 이 판 {runN} = {play}장" : $"{n} / {GameState.DeckMax}장";
            RefreshHeader();
            _deckCount.color = Palette.K(play < GameState.DeckMin || n > GameState.DeckMax ? 'm' : '7');
            var kindTotals = new int[4];
            int j = 0;
            foreach (var id in owned)
            {
                int c = _s.InDeck(id);
                var def = Cards.Get(id);
                kindTotals[KindIndex(def)] += c;
                if (c == 0 || j >= 12) continue;
                int ry = 88 + 18 * j;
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
            // 이 판 카드(탑 이벤트·미렐에게서 받음, 판이 끝나면 사라짐 — 사용자 11-30 "Tab 덱에서 보여야"):
            // 마을 덱 줄 아래 금색 줄로. 이 판 전투 덱에 이미 들어가 있어 뺄 수 없다.
            if (runN > 0)
            {
                var runCount = new Dictionary<string, int>();
                var order = new List<string>();
                foreach (var id in _s.Run.Cards) { if (!runCount.ContainsKey(id)) { runCount[id] = 0; order.Add(id); } runCount[id]++; }
                foreach (var id in order)
                {
                    var def = Cards.Get(id);
                    if (def == null) continue;
                    kindTotals[KindIndex(def)] += runCount[id];
                    if (j >= 12) continue;
                    int ry = 88 + 18 * j;
                    string cid = id;
                    bool sel = cid == _sel;
                    var bg = Ui.Image(_rows, "RunRow", Placeholder.White(), sel ? (Color)Palette.K('o') : (Color)Palette.A('h', 0.16f), raycast: true);
                    bg.rectTransform.Place(616, ry, 324, 18);
                    var rc = bg.gameObject.AddComponent<UiClick>();
                    rc.Left = () => { AudioManager.Sfx("sfx_card_pick", 0.6f); Select(cid); };
                    Ui.Image(_rows, "Bar", Placeholder.White(), (Color)Palette.K(KindColors[KindIndex(def)])).rectTransform.Place(618, ry + 3, 4, 12);
                    T(_rows, def.Name, Ui.Small, sel ? 'x' : 'h', 628, ry + 3, 170, 12);
                    T(_rows, "이 판에서만", Ui.Tiny, 'h', 776, ry + 4, 70, 10, TextAlignmentOptions.MidlineRight);
                    T(_rows, "×" + runCount[id], Ui.Small, 'h', 852, ry + 3, 40, 12, TextAlignmentOptions.MidlineRight);
                    j++;
                }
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
            // 설명이 세 줄 이상이어도 겹치지 않게: 실제 높이만큼 아래 줄들을 내린다(사용자 11-30 "카드 설명 텍스트가 잘림")
            int ly = 368 + Mathf.Max(26, Mathf.CeilToInt(longT.GetPreferredValues(tx.Long ?? d.Desc ?? "", 232, 0).y)) + 2;
            T(_detail, tx.BonusLong ?? "", Ui.Small, '5', 704, ly, 232, 12);
            Ui.Image(_detail, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(704, ly + 18, 232, 1);
            if (!string.IsNullOrEmpty(tx.Flavor)) T(_detail, "“" + tx.Flavor + "”", Ui.Small, '6', 704, ly + 24, 232, 12); // 한 줄 설명은 여기서만
            var add = Btn(_detail, "덱에 넣기", 620, 490, 154, 26, () => Add(d.Id), Ui.Big, out var addL);
            add.interactable = _s.CanAddToDeck(d.Id);
            if (addL != null) addL.color = Palette.K(add.interactable ? '7' : '4');
            var rem = Btn(_detail, "덱에서 빼기", 782, 490, 154, 26, () => Remove(d.Id), Ui.Big, out var remL);
            rem.interactable = _s.InDeck(d.Id) > 0;
            if (remL != null) remL.color = Palette.K(rem.interactable ? '7' : '4');
        }
    }
}
