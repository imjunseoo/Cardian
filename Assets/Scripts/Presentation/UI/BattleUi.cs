using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    public enum FloatKind { EnemyDamage, HeroDamage, Blocked, Heal, Counter, Info }

    /// <summary>
    /// 전투 화면 UI(코드 생성 uGUI). 좌표·색·글자 단계는 Docs/UI_SPEC.md 그대로(UI 960×540 px, 화면 ×2).
    /// A 인벤토리 / B 초상·상태 / C 덱 / D 게임 화면 위 / E 장착칸·전투 개시.
    /// </summary>
    public sealed class BattleUi : MonoBehaviour
    {
        public event Action CommitRequested;
        public event Action RetryRequested;

        public RectTransform Root { get; private set; }
        public RectTransform DragLayer { get; private set; }
        public bool PlanEnabled { get; private set; }
        public bool DebugRevealTarget;

        BattleModel _m;
        CanvasScaler _scaler;
        GameAssets A => GameAssets.Instance;

        // A
        RectTransform _inventory, _hand;
        TextMeshProUGUI _handCount, _dName, _dKind, _dDesc, _dBonus, _dEmpty, _dEmpty2;
        readonly List<CardWidget> _cards = new List<CardWidget>();
        int _selectedHand = -1;
        CardWidget _hover, _held;
        int _hoverSlot = -1;

        // B
        SpriteAnimator _portraitAnim;
        TextMeshProUGUI _heroHp, _block, _statusDesc;
        HpBar _heroBar;
        RectTransform _statusRow;

        // C
        TextMeshProUGUI _deckN, _discardN;
        RectTransform _pile;
        // 드로우 연출 중 화면에 보일 값(-1 = 모델 값 그대로). 모델은 한 번에 다 뽑고, 화면은 한 장씩 따라간다.
        int _showDeck = -1, _showDiscard = -1, _dealHide;
        readonly List<string> _discardTop = new List<string>();
        public bool Dealing { get; private set; }
        const float DealGap = 0.07f, DealFly = 0.18f, DealFlip = 0.05f; // 간격 · 비행 · 뒤집기 반쪽(뒷면 접힘 + 앞면 펴짐 = 100ms)

        // D
        RectTransform _gameRect, _overlay, _banner;
        RawImage _game;
        TextMeshProUGUI _turn, _enemyName, _enemyHp, _bannerText;
        HpBar _enemyBar;
        CanvasGroup _bannerCg;
        Coroutine _bannerCo;
        float _lastFloatTime;
        int _floatSeq;

        // 경합
        RectTransform _clash;
        readonly List<Image> _keys = new List<Image>();
        readonly List<TextMeshProUGUI> _keyLetters = new List<TextMeshProUGUI>();
        readonly List<PixelSprite> _keyPx = new List<PixelSprite>();
        PixelSprite _focusPx;
        RectTransform _clashPanel;
        TextMeshProUGUI _clashTitle;
        Image _focus;
        HpBar _timer;
        TextMeshProUGUI _timeText;
        char[] _clashKeys;
        int _clashBaseX;

        // 결과
        RectTransform _result;
        TextMeshProUGUI _resTitle, _resLine1, _resLine2;

        // E
        RectTransform _slotBar;
        readonly RectTransform[] _slot = new RectTransform[Stats.SlotCount];
        readonly Image[] _slotImg = new Image[Stats.SlotCount];
        readonly int[] _pIconX = new int[Stats.SlotCount];
        readonly TextMeshProUGUI[] _emptyNum = new TextMeshProUGUI[Stats.SlotCount], _emptyName = new TextMeshProUGUI[Stats.SlotCount];
        readonly Image[] _pIcon = new Image[Stats.SlotCount];
        readonly TextMeshProUGUI[] _pValue = new TextMeshProUGUI[Stats.SlotCount], _pMemo1 = new TextMeshProUGUI[Stats.SlotCount], _pMemo2 = new TextMeshProUGUI[Stats.SlotCount];
        readonly bool[] _target = new bool[Stats.SlotCount];
        TextMeshProUGUI _sumDmg, _sumBlock, _startLabel, _startKey;
        Button _start;

        // ───────────────────────── 생성 ─────────────────────────

        public static BattleUi Create(RenderTexture world)
        {
            var go = new GameObject("BattleUi");
            var ui = go.AddComponent<BattleUi>();
            ui.Build(world);
            return ui;
        }

        void Build(RenderTexture world)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            _scaler = gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.referencePixelsPerUnit = 32f; // 스프라이트 PPU 32와 같게(9-slice 테두리 1:1)
            gameObject.AddComponent<GraphicRaycaster>();
            UpdateScale();

            Ui.Image(transform, "Backdrop", Placeholder.White(), (Color)Palette.Ink).rectTransform.Stretch(-4f);
            Root = Ui.Rect("Root", transform);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0.5f, 0.5f);
            Root.sizeDelta = new Vector2(Layout.UiW, Layout.UiH);

            BuildGame(world);
            BuildInventory();
            BuildPortrait();
            BuildDeck();
            BuildSlots();
            BuildBanner();
            _clash = Ui.Rect("Clash", _overlay).Place(0, 0, 720, 420);
            _clash.gameObject.SetActive(false);
            BuildResult();
            DragLayer = Ui.Rect("DragLayer", Root).Place(0, 0, Layout.UiW, Layout.UiH);
        }

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        Image Icon(Transform p, string name, int x, int y)
        {
            var s = A.Icon(name);
            var img = Ui.Image(p, "Icon_" + name, s);
            Ui.PlaceSprite(img, x, y, 16, 16);
            img.enabled = s != null;
            return img;
        }

        Image Line(Transform p, int x, int y, int w) { var i = Ui.Image(p, "Line", Placeholder.White(), (Color)Palette.Line); i.rectTransform.Place(x, y, w, 1); return i; }

        void BuildInventory()
        {
            _inventory = Ui.ZonePanel(Root, "A_Inventory", "ui_panel_inventory", out bool zone).rectTransform.Place(0, 0, 240, 300);
            T(_inventory, "인벤토리", Ui.Big, '7', 10, 6, 120, 14);
            _handCount = T(_inventory, "", Ui.Small, zone ? '8' : '5', 170, 7, 60, 12, TextAlignmentOptions.MidlineRight); // 머리띠 위 8
            var box = Ui.Panel(_inventory, "Detail").rectTransform.Place(6, 228, 228, 66);
            _dName = T(_inventory, "", Ui.Big, '7', 12, 232, 150, 14);
            _dKind = T(_inventory, "", Ui.Small, '5', 178, 233, 50, 12, TextAlignmentOptions.MidlineRight);
            _dDesc = T(_inventory, "", Ui.Small, '7', 12, 248, 216, 26, TextAlignmentOptions.TopLeft);
            _dDesc.textWrappingMode = TextWrappingModes.Normal;
            _dBonus = T(_inventory, "", Ui.Small, '5', 12, 275, 216, 12);
            _dEmpty = T(_inventory, "카드를 끌어 칸에 놓으세요", Ui.Small, '5', 12, 254, 216, 12, TextAlignmentOptions.Midline);
            _dEmpty2 = T(_inventory, "클릭: 선택 → 칸 클릭", Ui.Small, '5', 12, 267, 216, 12, TextAlignmentOptions.Midline);
            _hand = Ui.Rect("Hand", _inventory).Place(0, 0, 240, 300);
            box.SetAsFirstSibling();
            _inventory.GetComponent<Image>().transform.SetAsFirstSibling();
        }

        void BuildPortrait()
        {
            var p = Ui.ZonePanel(Root, "B_Portrait", "ui_panel_portrait", out _).rectTransform.Place(0, 300, 240, 144);
            Ui.Panel(p, "Frame").rectTransform.Place(8, 14, 116, 116);
            var pbg = A.Sprite("ui_portrait_bg"); // J1: 초상 뒤 밝은 배경(있을 때만)
            if (pbg != null) PixelSprite.Attach(Ui.Image(p, "FaceBg", pbg), 10, 16, 112, 112);
            var set = A.Anim("portrait_heroine");
            var face = Ui.Image(p, "Face", set != null ? set.defaultSprite : Placeholder.Portrait());
            PixelSprite.Attach(face, 10, 16, 112, 112);
            if (set != null) { _portraitAnim = face.gameObject.AddComponent<SpriteAnimator>(); _portraitAnim.SetSet(set, "neutral"); }
            T(p, "리에트", Ui.Big, '7', 132, 12, 100, 14);
            Icon(p, "hp", 132, 30);
            T(p, "HP", Ui.Small, '5', 150, 32, 24, 12);
            _heroHp = T(p, "", Ui.Small, '7', 182, 32, 50, 12, TextAlignmentOptions.MidlineRight);
            _heroBar = HpBar.Create(p, "ui_hp_bar", "fill", 132, 50, 100, Palette.Danger);
            Icon(p, "block", 132, 66);
            T(p, "방어", Ui.Small, '5', 150, 68, 30, 12);
            _block = T(p, "0", Ui.Big, '3', 200, 67, 32, 14, TextAlignmentOptions.MidlineRight);
            Line(p, 132, 88, 100);
            T(p, "상태", Ui.Tiny, '5', 132, 92, 40, 10);
            _statusRow = Ui.Rect("Status", p).Place(132, 104, 100, 18);
            _statusDesc = T(p, "", Ui.Tiny, '5', 132, 124, 100, 10);
        }

        void BuildDeck()
        {
            var p = Ui.ZonePanel(Root, "C_Deck", "ui_panel_deck", out bool zone).rectTransform.Place(0, 444, 240, 96);
            char head = zone ? 'w' : '5'; // 머리띠(p) 위 글자
            Icon(p, "deck", 10, 6);
            T(p, "덱", Ui.Small, head, 28, 8, 20, 12);
            _deckN = T(p, "", Ui.Big, '7', 70, 7, 44, 14, TextAlignmentOptions.MidlineRight);
            Icon(p, "discard", 124, 6);
            T(p, "버린 더미", Ui.Small, head, 142, 8, 50, 12);
            _discardN = T(p, "", Ui.Big, '7', 194, 7, 36, 14, TextAlignmentOptions.MidlineRight);
            var clip = Ui.Image(p, "Clip", Placeholder.White());
            _pile = clip.rectTransform.Place(6, 24, 228, 66);
            _pile.gameObject.AddComponent<Mask>().showMaskGraphic = false; // G4: RectMask2D 경계 번짐 → 스텐실
        }

        void BuildGame(RenderTexture world)
        {
            _gameRect = Ui.Rect("D_Game", Root).Place(Layout.GameX, Layout.GameY, 720, 420);
            _game = Ui.Rect("World", _gameRect).Place(0, 0, 720, 420).gameObject.AddComponent<RawImage>();
            _game.texture = world;
            _game.raycastTarget = false;
            var frame = A.UiSprite("ui_frame");
            if (frame != null) Ui.Image(_gameRect, "Frame", frame).rectTransform.Place(0, 0, 720, 420);
            _overlay = Ui.Rect("Overlay", _gameRect).Place(0, 0, 720, 420);

            Ui.Panel(_overlay, "TurnBox", dark: true).rectTransform.Place(8, 8, 64, 24);
            _turn = T(_overlay, "", Ui.Big, '7', 8, 13, 64, 14, TextAlignmentOptions.Midline);

            Ui.Panel(_overlay, "EnemyBox", dark: true).rectTransform.Place(504, 8, 208, 40);
            _enemyName = T(_overlay, "", Ui.Big, '7', 512, 13, 120, 14);
            _enemyHp = T(_overlay, "", Ui.Small, '7', 632, 14, 72, 12, TextAlignmentOptions.MidlineRight);
            _enemyBar = HpBar.Create(_overlay, "ui_hp_bar", "fill_enemy", 512, 32, 192, Palette.Moss);
        }

        void BuildSlots()
        {
            _slotBar = Ui.ZonePanel(Root, "E_Slots", "ui_panel_slots", out _).rectTransform.Place(240, 420, 720, 120);
            for (int k = 0; k < Stats.SlotCount; k++)
            {
                int slot = k, sx = 12 + 168 * k, ix = sx + 88;
                var hit = Ui.Image(_slotBar, "Slot" + (k + 1), Placeholder.White(), new Color(1f, 1f, 1f, 0f), raycast: true);
                _slot[k] = hit.rectTransform.Place(sx, 6, 84, 108);
                _slotImg[k] = Ui.Image(_slot[k], "Frame", null);
                var b = _slot[k].gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => ClickSlot(slot));
                _emptyNum[k] = T(_slot[k], (k + 1).ToString(), Ui.Big, '3', 6, 40, 72, 14, TextAlignmentOptions.Midline);
                _emptyName[k] = T(_slot[k], Stats.SlotNames[k], Ui.Small, '3', 6, 56, 72, 12, TextAlignmentOptions.Midline);

                T(_slotBar, (k + 1).ToString(), Ui.Big, 'h', ix, 9, 10, 14);
                T(_slotBar, Stats.SlotNames[k], Ui.Small, '7', ix + 12, 10, 52, 12);
                var (e1, e2) = SlotEffect(k);
                T(_slotBar, e1, Ui.Tiny, '5', ix, 26, 64, 10);
                T(_slotBar, e2, Ui.Tiny, '5', ix, 36, 64, 10);
                Line(_slotBar, ix, 50, 60);
                T(_slotBar, "예상", Ui.Tiny, '5', ix, 54, 64, 10);
                _pIcon[k] = Ui.Image(_slotBar, "PIcon", null);
                _pIcon[k].rectTransform.Place(ix, 66, 16, 16);
                _pIconX[k] = ix;
                _pValue[k] = T(_slotBar, "—", Ui.Big, '3', ix + 20, 67, 44, 14);
                _pMemo1[k] = T(_slotBar, "", Ui.Tiny, '5', ix, 86, 64, 10);
                _pMemo2[k] = T(_slotBar, "", Ui.Tiny, '5', ix, 96, 64, 10);
            }
            Icon(_slotBar, "sword", 522, 12);
            T(_slotBar, "예상 피해", Ui.Small, '5', 540, 14, 60, 12);
            _sumDmg = T(_slotBar, "0", Ui.Big, 'n', 656, 13, 44, 14, TextAlignmentOptions.MidlineRight);
            Icon(_slotBar, "block", 522, 32);
            T(_slotBar, "방어", Ui.Small, '5', 540, 34, 60, 12);
            _sumBlock = T(_slotBar, "0", Ui.Big, 'e', 656, 33, 44, 14, TextAlignmentOptions.MidlineRight);

            _start = Ui.Button(_slotBar, "Start", null, () => { if (PlanEnabled) { AudioManager.Sfx("sfx_ui_click"); CommitRequested?.Invoke(); } }, "ui_button_start");
            var srt = _start.GetComponent<RectTransform>().Place(563, 62, 96, 40);
            PixelSprite.Attach(_start.GetComponent<Image>(), 563, 62, 96, 40);
            _startLabel = T(srt, "전투 개시", Ui.Big, '1', 0, 7, 96, 14, TextAlignmentOptions.Midline);
            _startKey = T(srt, "SPACE", Ui.Tiny, 'i', 0, 23, 96, 10, TextAlignmentOptions.Midline);
        }

        static (string, string) SlotEffect(int k) => k switch
        {
            0 => ("공격 피해 +2", ""),
            1 => ("강화 효과가", "양옆에 적용"),
            _ => ("공격 피해", "×1.5"),
        };

        void BuildBanner()
        {
            _banner = Ui.Rect("Banner", _overlay).Place(240, 84, 240, 32);
            _bannerCg = _banner.gameObject.AddComponent<CanvasGroup>();
            _bannerCg.blocksRaycasts = false;
            Ui.Panel(_banner, "Bg", dark: true).rectTransform.Stretch();
            _bannerText = Ui.Outline4(T(_banner, "", Ui.Big, '7', 0, 9, 240, 14, TextAlignmentOptions.Midline));
            _banner.gameObject.SetActive(false);
        }

        void BuildResult()
        {
            _result = Ui.Rect("Result", _overlay).Place(0, 0, 720, 420);
            Ui.Image(_result, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true).rectTransform.Place(0, 0, 720, 420);
            Ui.Panel(_result, "Panel", dark: true).rectTransform.Place(240, 120, 240, 124);
            _resTitle = Ui.Outline4(T(_result, "", Ui.Big, 'h', 240, 134, 240, 14, TextAlignmentOptions.Midline));
            _resLine1 = T(_result, "", Ui.Small, '7', 240, 156, 240, 12, TextAlignmentOptions.Midline);
            _resLine2 = T(_result, "", Ui.Small, '5', 240, 172, 240, 12, TextAlignmentOptions.Midline);
            Line(_result, 256, 192, 208);
            var retry = Ui.Button(_result, "Retry", "다시하기", () => { AudioManager.Sfx("sfx_ui_click"); RetryRequested?.Invoke(); });
            retry.GetComponent<RectTransform>().Place(320, 206, 80, 24);
            PixelSprite.Attach(retry.GetComponent<Image>(), 320, 206, 80, 24, sliced: true, canvasH: 20);
            var rl = retry.transform.Find("Label");
            if (rl != null) ((RectTransform)rl).Place(0, 5, 80, 12); // I2: 본문 TMP(그림자 복제본 아님), 왼쪽 위 앵커
            _retryLabel = rl != null ? rl.GetComponent<TextMeshProUGUI>() : null;
            _result.gameObject.SetActive(false);
        }

        // ───────────────────────── 갱신 ─────────────────────────

        public void Bind(BattleModel m)
        {
            if (_m != null) _m.Changed -= OnChanged;
            _m = m;
            _m.Changed += OnChanged;
            _enemyName.text = m.Enemy.Name;
            _selectedHand = -1;
            _held = null;
            _showDeck = _showDiscard = -1; _dealHide = 0; Dealing = false;
            _discardTop.Clear();
            if (DragLayer != null) foreach (Transform t in DragLayer) if (t.name == "Fly") Destroy(t.gameObject);
            for (int i = 0; i < _target.Length; i++) _target[i] = false;
            _result.gameObject.SetActive(false);
            HideClash();
            _banner.gameObject.SetActive(false);
            _heroBar.Set(m.HeroHp, m.HeroMaxHp, lag: false);
            _enemyBar.Set(m.EnemyHp, m.Enemy.MaxHp, lag: false);
            RebuildCards();
            UpdateStats();
        }

        void OnChanged()
        {
            UpdateStats();
            if (_m.Phase == Phase.Plan) RebuildCards();
        }

        /// <summary>전투 화면 전체를 숨김/보임(필드 시험판과 오갈 때). 숨긴 동안은 입력도 받지 않는다.</summary>
        public void SetVisible(bool on)
        {
            GetComponent<Canvas>().enabled = on;
            enabled = on;
        }

        public void SetPlanEnabled(bool on)
        {
            PlanEnabled = on;
            _start.interactable = on;
            _startLabel.color = Palette.K(on ? '1' : '4');
            _startKey.color = Palette.K(on ? 'i' : '3');
            if (!on) { _selectedHand = -1; _held = null; _hoverSlot = -1; }
            foreach (var c in _cards) if (c != null) { c.SetLocked(!on && c.SlotIndex < 0); c.SetSelected(false); }
            UpdateSlots();
        }

        void UpdateStats()
        {
            if (_m == null) return;
            int deck = _showDeck >= 0 ? _showDeck : _m.DrawPile.Count;
            _handCount.text = $"손패 {_m.Hand.Count - _dealHide}/{Stats.HandSize}";
            _deckN.text = deck.ToString();
            _deckN.color = Palette.K(deck == 0 ? '3' : '7');
            _discardN.text = (_showDiscard >= 0 ? _showDiscard : _m.Discard.Count).ToString();
            _turn.text = $"턴 {Mathf.Max(1, _m.Turn)}";
            _heroHp.text = $"{_m.HeroHp}/{_m.HeroMaxHp}";
            _heroHp.color = Palette.K(_m.HeroHp <= _m.HeroMaxHp * 0.3f ? 'm' : '7');
            _block.text = _m.Block.ToString();
            _block.color = Palette.K(_m.Block > 0 ? 'e' : '3');
            _enemyHp.text = $"{_m.EnemyHp}/{_m.Enemy.MaxHp}";
            _heroBar.Set(_m.HeroHp, _m.HeroMaxHp);
            _enemyBar.Set(_m.EnemyHp, _m.Enemy.MaxHp);
            BuildPile();
            UpdateStatus();
            UpdateSlots();
            UpdateDetail();
        }

        void Update()
        {
            UpdateScale();
            UpdateFloats();
            var kb = Keyboard.current;
            if (kb == null || _m == null) return;
            if (PlanEnabled)
            {
                if (_selectedHand >= 0)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) ClickSlot(0);
                    else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) ClickSlot(1);
                    else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) ClickSlot(2);
                }
                if (kb.f1Key.wasPressedThisFrame) { DebugRevealTarget = !DebugRevealTarget; UpdateSlots(); }
            }
            if (_result.gameObject.activeSelf && kb.rKey.wasPressedThisFrame) RetryRequested?.Invoke();
        }

        void UpdateScale()
        {
            float s = Mathf.Min(Screen.width / (float)Layout.UiW, Screen.height / (float)Layout.UiH);
            if (s >= 1f) s = Mathf.Floor(s); // 정수 배율(1920×1080 → ×2)
            if (_scaler != null && !Mathf.Approximately(_scaler.scaleFactor, s)) _scaler.scaleFactor = s;
        }

        /// <summary>손패·칸 카드 다시 만들기.</summary>
        public void RebuildCards()
        {
            foreach (var c in _cards) if (c != null) Destroy(c.gameObject);
            _cards.Clear();
            _hover = null;
            if (_m == null) return;
            for (int i = 0; i < _m.Hand.Count; i++)
            {
                var def = Cards.Get(_m.Hand[i]);
                if (def == null) continue;
                var w = CardWidget.Create(_hand, def, this, 6 + 78 * (i % 3), 24 + 102 * (i / 3));
                w.HandIndex = i;
                w.SetSelected(i == _selectedHand);
                w.SetLocked(!PlanEnabled && !Dealing);
                if (i >= _m.Hand.Count - _dealHide) w.SetHidden(true);
                _cards.Add(w);
            }
            for (int s = 0; s < Stats.SlotCount; s++)
            {
                var def = Cards.Get(_m.Slots[s]);
                if (def == null) continue;
                var w = CardWidget.Create(_slot[s], def, this, 6, 6);
                w.SlotIndex = s;
                w.SetBonusActive(def.BonusSlot == s);
                _cards.Add(w);
            }
            UpdateSlots();
            UpdateDetail();
        }

        void BuildPile()
        {
            foreach (Transform t in _pile) Destroy(t.gameObject);
            int d = _showDeck >= 0 ? _showDeck : _m.DrawPile.Count;
            int backs = d >= 5 ? 3 : d >= 2 ? 2 : d >= 1 ? 1 : 0;
            var back = A.Sprite("card_back");
            for (int i = backs - 1; i >= 0; i--)
                Ui.PlaceSprite(Ui.Image(_pile, "Back", back != null ? back : Placeholder.CardFrame(CardKind.Defense)), 20 + 2 * i, 4 - 2 * i, 72, 96);
            if (d == 0) T(_pile, "비어 있음", Ui.Small, '3', 20, 22, 72, 12, TextAlignmentOptions.Midline);

            int n = _showDiscard >= 0 ? _showDiscard : _m.Discard.Count;
            int fronts = n >= 5 ? 3 : n >= 2 ? 2 : n >= 1 ? 1 : 0;
            // 섞기 연출 전에는 모델의 버린 더미가 이미 비어 있다 → 마지막으로 보였던 위쪽 카드를 기억해 뒀다가 보여 준다
            int real = _m.Discard.Count;
            if (_showDiscard < 0 && real > 0)
            {
                _discardTop.Clear();
                for (int i = 0; i < 3 && i < real; i++) _discardTop.Add(_m.Discard[real - 1 - i]);
            }
            for (int i = fronts - 1; i >= 0; i--)
            {
                string id = real >= n && real - 1 - i >= 0 ? _m.Discard[real - 1 - i] : i < _discardTop.Count ? _discardTop[i] : null;
                var def = Cards.Get(id);
                if (def == null)
                {
                    Ui.PlaceSprite(Ui.Image(_pile, "Back", back != null ? back : Placeholder.CardFrame(CardKind.Defense)), 134 + 2 * i, 4 - 2 * i, 72, 96);
                    continue;
                }
                var w = CardWidget.Create(_pile, def, this, 134 + 2 * i, 4 - 2 * i);
                var cg = w.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;
                Destroy(w); // 보이기만(상호작용 없음)
            }
            if (n == 0) T(_pile, "비어 있음", Ui.Small, '3', 134, 22, 72, 12, TextAlignmentOptions.Midline);
        }

        void UpdateStatus()
        {
            foreach (Transform t in _statusRow) Destroy(t.gameObject);
            var list = new List<(string icon, string desc)>();
            if (_m.Phase != Phase.Victory && _m.Phase != Phase.Defeat)
            {
                foreach (var id in _m.Slots)
                {
                    if (id == "parry") list.Add(("parry", "패링 대기: 노린 칸이면 경합"));
                    else if (id == "hone") list.Add(("hone", "날 세우기: 공격 ×1.5"));
                    else if (id == "rune") list.Add(("rune", "룬 각인: 공격 +3"));
                }
                if (_m.Block > 0) list.Add(("block", $"방어 {_m.Block}"));
            }
            for (int k = 0; k < list.Count && k < 5; k++)
            {
                var cell = Ui.Panel(_statusRow, "Cell", dark: false).rectTransform.Place(20 * k, 0, 18, 18);
                var s = A.Icon(list[k].icon);
                if (s != null) Ui.PlaceSprite(Ui.Image(cell, "I", s), 1, 1, 16, 16);
            }
            _statusDesc.text = list.Count > 0 ? list[0].desc : "";
        }

        // ── 장착칸 정보 열 ──

        void UpdateSlots()
        {
            if (_m == null) return;
            bool holding = PlanEnabled && (_held != null || _selectedHand >= 0);
            for (int k = 0; k < Stats.SlotCount; k++)
            {
                bool filled = _m.Slots[k] != null;
                string tag = _target[k] || (DebugRevealTarget && PlanEnabled && _m.TargetSlot == k) ? "target"
                           : holding && _hoverSlot == k ? "hover"
                           : holding ? "ready"
                           : filled ? "filled" : "empty";
                var s = A.Sprite("ui_slot/" + tag) ?? A.Sprite("ui_slot/empty", "ui_slot");
                _slotImg[k].sprite = s != null ? s : Placeholder.Panel(Palette.K('1'), tag == "target" ? Palette.Danger : tag == "hover" ? Palette.Accent : Palette.Line, Palette.K('2'));
                if (s != null) Ui.PlaceSprite(_slotImg[k], 0, 0, 84, 108);
                else { _slotImg[k].type = Image.Type.Sliced; _slotImg[k].rectTransform.Place(0, 0, 84, 108); }
                _slotImg[k].transform.SetAsFirstSibling();
                _emptyNum[k].gameObject.SetActive(!filled);
                _emptyName[k].gameObject.SetActive(!filled);
            }

            // 예상 값: 잡은 카드를 올린 칸이 있으면 그 배치로 미리보기(B색)
            var slots = (string[])_m.Slots.Clone();
            bool preview = false;
            if (holding && _hoverSlot >= 0)
            {
                var heldId = _held != null ? _held.Card.Id : (_selectedHand >= 0 && _selectedHand < _m.Hand.Count ? _m.Hand[_selectedHand] : null);
                if (heldId != null)
                {
                    if (_held != null && _held.SlotIndex >= 0) (slots[_held.SlotIndex], slots[_hoverSlot]) = (slots[_hoverSlot], slots[_held.SlotIndex]);
                    else slots[_hoverSlot] = heldId;
                    preview = true;
                }
            }
            var plan = BattleModel.ComputePlan(slots);
            int sum = 0, block = 0;
            for (int k = 0; k < Stats.SlotCount; k++)
            {
                SlotAction a = null;
                foreach (var x in plan) if (x.Slot == k) a = x;
                SetPrediction(k, a, preview);
                if (a != null) { sum += a.TotalDamage; block += a.Block; }
            }
            _sumDmg.text = sum.ToString();
            _sumDmg.color = sum == 0 ? Palette.Line : preview ? Palette.Accent : Palette.Warm;
            _sumBlock.text = block.ToString();
            _sumBlock.color = block == 0 ? Palette.Line : preview ? Palette.Accent : Palette.BlockC;
        }

        void SetPrediction(int k, SlotAction a, bool preview)
        {
            string icon = null, value = "—", m1 = "", m2 = "";
            char col = '3';
            float size = Ui.Big;
            if (a != null)
            {
                var c = a.Card;
                switch (c.Kind)
                {
                    case CardKind.Attack:
                        icon = c.Id == "arcane_slash" ? "magic" : "sword";
                        value = a.TotalDamage.ToString();
                        col = a.Notes.Count > 0 ? 'n' : '7';
                        var mods = new List<string>();
                        foreach (var n in a.Notes)
                        {
                            if (n.Contains("2연타")) { m1 = "2회 타격"; continue; }
                            int sp = n.LastIndexOf(' ');
                            mods.Add(sp >= 0 ? n.Substring(sp + 1) : n);
                        }
                        string ms = string.Join(" ", mods);
                        if (m1 == "") m1 = ms; else m2 = ms;
                        break;
                    case CardKind.Buff:
                        icon = c.Id; value = "강화"; size = Ui.Small; col = 'h';
                        m1 = k == 1 ? "→ ①③ 강화" : k == 0 ? "→ ② 공격" : "대상 없음";
                        if (c.Id == "rune" && k == 0) m2 = "모든 공격 +2";
                        break;
                    default:
                        if (a.IsParry) { icon = "parry"; value = "패링"; size = Ui.Small; col = 'B'; m1 = "노리면 경합"; }
                        else if (a.Block > 0) { icon = "block"; value = a.Block.ToString(); col = 'e'; if (k == 2) m1 = "③ 보너스"; }
                        else if (a.Heal > 0) { icon = "heart"; value = "+" + a.Heal; col = 'w'; if (k == 1) m1 = "② 보너스"; }
                        break;
                }
                if (preview) col = 'B';
            }
            var s = icon != null ? A.Icon(icon) : null;
            _pIcon[k].sprite = s;
            _pIcon[k].enabled = s != null;
            Ui.PlaceSprite(_pIcon[k], _pIconX[k], 66, 16, 16);
            var t = _pValue[k];
            t.font = Ui.FontFor(size, out float snapped);
            t.fontSize = snapped;
            t.text = value;
            t.color = Palette.K(col);
            _pMemo1[k].text = m1;
            _pMemo2[k].text = m2;
        }

        // ── 상세 상자 ──

        void UpdateDetail()
        {
            CardWidget w = _hover != null ? _hover : _held;
            CardDef c = w != null ? w.Card : (_selectedHand >= 0 && _m != null && _selectedHand < _m.Hand.Count ? Cards.Get(_m.Hand[_selectedHand]) : null);
            bool has = c != null && _m != null && _m.Phase == Phase.Plan;
            _dEmpty.gameObject.SetActive(!has);
            _dEmpty2.gameObject.SetActive(!has);
            if (_m != null)
            {
                var (l1, l2, col) = _m.Phase switch
                {
                    Phase.Plan => ("카드를 끌어 칸에 놓으세요", "클릭: 선택 → 칸 클릭", '5'),
                    Phase.PlayerAttack => ("공격 중...", "", '3'),
                    Phase.Counter => ("공격 중...", "", '3'),
                    Phase.EnemyAttack => ("적의 공격!", "", '3'),
                    Phase.Hurt => ("적의 공격!", "", '3'),
                    Phase.ParryClash => ("W A S D 순서대로 입력!", "3초 안에", 'B'),
                    _ => ("", "", '3'),
                };
                // 한 줄이면 두 줄 칸의 가운데(254+6)에
                _dEmpty.rectTransform.Place(12, l2 == "" ? 260 : 254, 216, 12);
                _dEmpty.text = l1;
                _dEmpty2.text = l2;
                _dEmpty.color = _dEmpty2.color = Palette.K(col);
            }
            _dName.text = has ? c.Name : "";
            if (!has) { _dKind.text = _dDesc.text = _dBonus.text = ""; return; }
            var tx = CardText.Get(c);
            _dKind.text = tx.Kind;
            _dKind.color = Palette.KindText(c);
            _dDesc.text = tx.Long;
            _dBonus.text = tx.BonusLong ?? "";
            bool active = w != null && ((w.SlotIndex >= 0 && w.SlotIndex == c.BonusSlot) || (_hoverSlot >= 0 && _hoverSlot == c.BonusSlot));
            _dBonus.color = Palette.K(active ? 'B' : '5');
        }

        /// <summary>자동 검증(캡처)용: 손패 i번 카드를 hover / select / slot0~2(드래그 칸 위) / invalid(드래그 무효) 상태로.</summary>
        public void DebugHold(int hand, string mode)
        {
            CardWidget w = null;
            foreach (var c in _cards) if (c != null && c.HandIndex == hand && c.SlotIndex < 0) w = c;
            if (w == null) return;
            switch (mode)
            {
                case "hover": w.DebugHover(); break;
                case "select": ClickCard(w); break;
                case "invalid": w.DebugDrag(new Vector2(560, 180), -1); break;
                default:
                    if (mode.StartsWith("slot") && int.TryParse(mode.Substring(4), out int s) && s >= 0 && s < Stats.SlotCount)
                        w.DebugDrag(new Vector2(240 + 12 + 168 * s + 20, 420 + 6 + 30), s);
                    break;
            }
        }

        // ───────────────────────── 카드 조작 ─────────────────────────

        public int SlotAt(Vector2 screen)
        {
            for (int s = 0; s < Stats.SlotCount; s++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_slot[s], screen, null)) return s;
            return -1;
        }

        public bool OverInventory(Vector2 screen) => RectTransformUtility.RectangleContainsScreenPoint(_inventory, screen, null);

        public void BeginHold(CardWidget w) { _held = w; UpdateSlots(); UpdateDetail(); }

        public void HoverSlot(int s)
        {
            if (s == _hoverSlot) return;
            _hoverSlot = s;
            UpdateSlots();
            UpdateDetail();
        }

        public void HoverCard(CardWidget w)
        {
            _hover = w;
            UpdateDetail();
        }

        public void ClickCard(CardWidget w)
        {
            if (!PlanEnabled) return;
            if (w.SlotIndex >= 0)
            {
                if (_m.Unplace(w.SlotIndex)) AudioManager.Sfx("sfx_card_return");
                return;
            }
            _selectedHand = _selectedHand == w.HandIndex ? -1 : w.HandIndex;
            foreach (var c in _cards) if (c != null && c.SlotIndex < 0) c.SetSelected(c.HandIndex == _selectedHand);
            AudioManager.Sfx("sfx_card_pick");
            UpdateSlots();
            UpdateDetail();
        }

        public void ClickSlot(int slot)
        {
            if (!PlanEnabled || _selectedHand < 0) return;
            int h = _selectedHand;
            _selectedHand = -1;
            if (_m.Place(h, slot)) { AudioManager.Sfx("sfx_card_place"); UiFx("fx_card_place", _slot[slot]); }
        }

        public void Drop(CardWidget w, Vector2 screen)
        {
            _held = null;
            _hoverSlot = -1;
            bool changed = false;
            if (PlanEnabled)
            {
                int s = SlotAt(screen);
                if (s >= 0)
                {
                    changed = w.SlotIndex >= 0 ? _m.MoveSlot(w.SlotIndex, s) : _m.Place(w.HandIndex, s);
                    if (changed) { AudioManager.Sfx("sfx_card_place"); UiFx("fx_card_place", _slot[s]); }
                }
                else if (w.SlotIndex >= 0 && OverInventory(screen))
                {
                    changed = _m.Unplace(w.SlotIndex);
                    if (changed) AudioManager.Sfx("sfx_card_return");
                }
            }
            if (!changed) { if (w.SlotIndex < 0 || !OverInventory(screen)) AudioManager.Sfx("sfx_card_return"); RebuildCards(); }
        }

        // ───────────────────────── 드로우 · 섞기 · 버리기 ─────────────────────────

        /// <summary>rt의 왼쪽 위를 DragLayer(화면 전체 960×540, 왼쪽 위 원점, y 아래로) 좌표로.</summary>
        Vector2 TopLeft(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c); // 1 = 왼쪽 위
            Vector3 p = DragLayer.InverseTransformPoint(c[1]);
            return new Vector2(Mathf.Round(p.x), Mathf.Round(-p.y));
        }

        Vector2 DeckPos => TopLeft(_pile) + new Vector2(20, 4);
        Vector2 DiscardPos => TopLeft(_pile) + new Vector2(134, 4);

        /// <summary>날아가는 카드 뒷면(가운데 피벗 — 뒤집기 때 가운데로 접힌다).</summary>
        RectTransform MakeBack(Vector2 topLeft)
        {
            var rt = Ui.Rect("Fly", DragLayer);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(CardWidget.W, CardWidget.H);
            SetFly(rt, topLeft);
            var back = A.Sprite("card_back");
            Ui.PlaceSprite(Ui.Image(rt, "Back", back != null ? back : Placeholder.CardFrame(CardKind.Defense)), 0, 0, CardWidget.W, CardWidget.H);
            return rt;
        }

        static void SetFly(RectTransform rt, Vector2 topLeft)
            => rt.anchoredPosition = new Vector2(Mathf.Round(topLeft.x) + CardWidget.W / 2, -(Mathf.Round(topLeft.y) + CardWidget.H / 2));

        static IEnumerator FlyBack(RectTransform rt, Vector2 from, Vector2 to, float dur)
        {
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                if (rt == null) yield break;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / dur), 3f); // 빠르게 나가서 부드럽게 도착
                // 위로 볼록한 호(최대 12 UI px, FX_LOG 1-14): 나눠 주는 느낌
                SetFly(rt, Vector2.Lerp(from, to, k) - new Vector2(0, Mathf.Sin(k * Mathf.PI) * 12f));
                yield return null;
            }
            if (rt != null) SetFly(rt, to);
        }

        /// <summary>BeginTurn 직후(같은 프레임) 호출: 새로 뽑은 카드를 숨기고 덱·버린 더미 숫자를 뽑기 전으로 돌려 놓는다.</summary>
        public void BeginDeal()
        {
            int drawn = _m.LastDrawn;
            if (drawn <= 0) return;
            Dealing = true;
            int pre = _m.LastDrawnBeforeReshuffle;
            _dealHide = drawn;
            _showDeck = pre >= 0 ? pre : _m.DrawPile.Count + drawn;
            _showDiscard = pre >= 0 ? _m.LastReshuffled : _m.Discard.Count;
            RebuildCards();
            UpdateStats();
        }

        /// <summary>덱 → 손패: 한 장씩(70ms 간격) 뒷면이 날아가(180ms) 뒤집힌다(100ms). 덱이 비면 중간에 버린 더미를 덱으로 섞는다.</summary>
        public IEnumerator DealCo()
        {
            if (!Dealing) yield break;
            int drawn = _m.LastDrawn, pre = _m.LastDrawnBeforeReshuffle;
            int first = _m.Hand.Count - drawn, flying = 0;
            for (int k = 0; k < drawn; k++)
            {
                if (k == pre) yield return ReshuffleCo();
                _showDeck = Mathf.Max(0, _showDeck - 1);
                UpdateStats();
                flying++;
                StartCoroutine(DealOne(first + k, k, () => flying--));
                yield return new WaitForSeconds(DealGap);
            }
            while (flying > 0) yield return null;
            _dealHide = 0; _showDeck = _showDiscard = -1; Dealing = false;
            UpdateStats();
        }

        IEnumerator DealOne(int handIndex, int order, Action done)
        {
            CardWidget w = null;
            foreach (var c in _cards) if (c != null && c.SlotIndex < 0 && c.HandIndex == handIndex) w = c;
            AudioManager.Sfx("sfx_draw", 0.8f, 1f + 0.03f * order);
            if (w != null)
            {
                Vector2 from = DeckPos, to = TopLeft(w.Rt);
                var back = MakeBack(from);
                yield return FlyBack(back, from, to, DealFly);
                // 뒤집힘(FX_LOG 1-14): 폭 100 → 50 → 12%(뒷면) → 앞면으로 교체 → 50 → 100%, 단계마다 20ms. 폭은 짝수 px(36, 8)
                if (back != null) back.localScale = new Vector3(0.5f, 1f, 1f);
                yield return new WaitForSeconds(0.02f);
                if (back != null) back.localScale = new Vector3(8f / CardWidget.W, 1f, 1f);
                yield return new WaitForSeconds(0.02f);
                if (back != null) Destroy(back.gameObject);
                if (w != null) { w.SetHidden(false); yield return w.FlipOpen(0.02f); }
            }
            _dealHide = Mathf.Max(0, _dealHide - 1);
            if (_m != null) _handCount.text = $"손패 {_m.Hand.Count - _dealHide}/{Stats.HandSize}";
            done();
        }

        /// <summary>버린 더미 → 덱(뒷면 3장이 60ms 간격으로 넘어감).</summary>
        IEnumerator ReshuffleCo()
        {
            AudioManager.SfxOr("sfx_shuffle", "sfx_card_return");
            int n = Mathf.Min(3, _showDiscard), flying = 0;
            Vector2 from = DiscardPos, to = DeckPos;
            _showDiscard = 0;
            UpdateStats();
            for (int i = 0; i < n; i++)
            {
                flying++;
                StartCoroutine(ReshuffleOne(from, to, () => flying--));
                yield return new WaitForSeconds(0.06f);
            }
            while (flying > 0) yield return null;
            _showDeck = _m.LastReshuffled;
            UpdateStats();
            yield return new WaitForSeconds(0.12f);
        }

        IEnumerator ReshuffleOne(Vector2 from, Vector2 to, Action done)
        {
            var back = MakeBack(from);
            yield return FlyBack(back, from, to, 0.16f);
            if (back != null) Destroy(back.gameObject);
            done();
        }

        /// <summary>턴 끝: 칸에 놓았던 카드가 1→3 순서로 버린 더미에 날아간다(60ms 간격, 160ms, 가속). 이 뒤에 모델 EndTurn.</summary>
        public IEnumerator DiscardCo()
        {
            int flying = 0;
            Vector2 to = DiscardPos;
            var used = _cards.FindAll(c => c != null && c.SlotIndex >= 0);
            used.Sort((p, q) => p.SlotIndex.CompareTo(q.SlotIndex));
            foreach (var c in used)
            {
                _cards.Remove(c);
                flying++;
                StartCoroutine(DiscardOne(c, to, () => flying--));
                AudioManager.SfxOr("sfx_discard", "sfx_card_return", 0.7f);
                yield return new WaitForSeconds(0.06f);
            }
            while (flying > 0) yield return null;
        }

        IEnumerator DiscardOne(CardWidget c, Vector2 to, Action done)
        {
            var rt = c.Rt;
            c.SetInert();
            Vector2 from = TopLeft(rt);
            rt.SetParent(DragLayer, false);
            rt.gameObject.name = "Fly";
            for (float t = 0f; t < 0.16f; t += Time.deltaTime)
            {
                if (rt == null) break;
                float k = Mathf.Clamp01(t / 0.16f);
                k *= k; // 가속 = "치워짐"(드로우의 감속과 대비)
                var p = Vector2.Lerp(from, to, k);
                rt.anchoredPosition = new Vector2(Mathf.Round(p.x), -Mathf.Round(p.y));
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
            done();
        }

        // ───────────────────────── 연출 ─────────────────────────

        /// <summary>턴 배너(UI_SPEC 4-4): 폭 40→240(20px 단위, 120ms) · 유지 800ms · 150ms 사라짐.</summary>
        public void Banner(string text, char color = '7', float hold = 0.8f)
        {
            if (_bannerCo != null) StopCoroutine(_bannerCo);
            _bannerText.text = text;
            _bannerText.color = Palette.K(color);
            _bannerCo = StartCoroutine(BannerCo(hold));
        }

        IEnumerator BannerCo(float hold)
        {
            _banner.gameObject.SetActive(true);
            _bannerCg.alpha = 1f;
            _bannerText.enabled = false;
            for (int w = 40; w <= 240; w += 20)
            {
                _banner.Place(360 - w / 2, 84, w, 32);
                yield return new WaitForSecondsRealtime(0.012f);
            }
            _bannerText.enabled = true;
            yield return new WaitForSecondsRealtime(hold);
            float e = 0f;
            while (e < 0.15f) { e += Time.unscaledDeltaTime; _bannerCg.alpha = 1f - e / 0.15f; yield return null; }
            _banner.gameObject.SetActive(false);
            _bannerCo = null;
        }

        public void HideBanner() { if (_bannerCo != null) StopCoroutine(_bannerCo); _bannerCo = null; _banner.gameObject.SetActive(false); }

        sealed class FloatItem
        {
            public RectTransform Rt;
            public CanvasGroup Cg;
            public int Target;
            public Vector2 Base;
            public float AppearAt, Age;
            public int Push, PushFrom, PushTo;
            public float PushT = 1f;
            public float KillT = -1f;   // 넘쳐서 강제로 사라지는 중(100ms)
        }

        readonly List<FloatItem> _floats = new List<FloatItem>();

        /// <summary>
        /// 떠오르는 숫자(UI_SPEC v1.4 4-4 "밀어 올리기"): 새 숫자가 생기면 같은 대상에 떠 있는 숫자를 전부 18px 위로 밀고(80ms),
        /// 새 숫자는 밀기가 끝난 뒤 기준점에서 나타난다. x 오프셋 [0,+8,−8][k%3]. 최대 3개(넘치면 가장 오래된 것 100ms 페이드).
        /// 그림은 ui_digits(색 태그 · "0123456789+-!"), 없으면 TMP(8방향 외곽선).
        /// </summary>
        public void Float(Vector2 feet, string text, FloatKind kind)
        {
            int target = kind == FloatKind.EnemyDamage || kind == FloatKind.Counter ? 1 : kind == FloatKind.Info ? 2 : 0;
            float now = Time.unscaledTime;
            _floats.RemoveAll(f => f.Rt == null);
            var alive = _floats.FindAll(f => f.Target == target && f.KillT < 0f);
            int k = alive.Count;
            if (alive.Count >= 3) { alive[0].KillT = 0f; alive.RemoveAt(0); }
            foreach (var f in alive) { f.PushFrom = f.Push; f.PushTo += 18; f.PushT = 0f; }

            int[] xo = { 0, 8, -8 };
            var head = Layout.WorldToUiPos(feet + new Vector2(0, 28)) - new Vector2(Layout.GameX, Layout.GameY);
            int bx = Mathf.RoundToInt(head.x) + xo[k % 3];
            int by = Mathf.RoundToInt(head.y);

            var root = Ui.Rect("Float", _overlay);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            string digits = "";
            foreach (char ch in text) if (char.IsDigit(ch)) digits += ch;
            var set = A.Anim("ui_digits");
            if (set != null && kind != FloatKind.Info && digits.Length > 0) BuildDigits(root, set, digits, kind, bx, by);
            else
            {
                char col = kind switch { FloatKind.HeroDamage => 'm', FloatKind.Blocked => 'e', FloatKind.Heal => 'w', FloatKind.Counter => 'B', FloatKind.Info => 'B', _ => 'W' };
                root.Place(bx - 50, by - 7, 100, 14);
                Ui.Outline8(T(root, text, Ui.Big, col, 0, 0, 100, 14, TextAlignmentOptions.Midline));
            }
            var item = new FloatItem { Rt = root, Cg = cg, Target = target, Base = root.anchoredPosition, AppearAt = now + (alive.Count > 0 ? 0.08f : 0f) };
            cg.alpha = item.AppearAt > now ? 0f : 1f;
            _floats.Add(item);
        }

        void BuildDigits(RectTransform root, AnimSet set, string digits, FloatKind kind, int bx, int by)
        {
            const string order = "0123456789+-!";
            string tag = kind switch { FloatKind.HeroDamage => "hurt", FloatKind.Heal => "heal", FloatKind.Blocked => "block", FloatKind.Counter => "counter", _ => "white" };
            string s = kind == FloatKind.HeroDamage ? "-" + digits : kind == FloatKind.Heal ? "+" + digits : digits;
            if (kind == FloatKind.EnemyDamage && int.TryParse(digits, out int v) && v >= 15) { tag = "big"; s += "!"; }
            var clip = set.Get(tag) ?? set.Get("white") ?? set.clips[0];
            var icon = kind == FloatKind.Blocked ? A.Icon("block") : null;
            var sprites = new List<Sprite>();
            int w = 0;
            foreach (char ch in s)
            {
                int i = order.IndexOf(ch);
                if (i < 0 || i >= clip.frames.Length) continue;
                sprites.Add(clip.frames[i]);
                w += (int)clip.frames[i].rect.width;
            }
            if (sprites.Count == 0) return;
            w -= sprites.Count - 1;
            if (icon != null) w += 17;
            int left = bx - Mathf.FloorToInt(w / 2f);
            root.Place(left, by - 8, w, 17);
            int pen = 0;
            if (icon != null) { Ui.PlaceSprite(Ui.Image(root, "Icon", icon), 0, 0, 16, 16); pen = 17; }
            foreach (var sp in sprites)
            {
                var img = Ui.Image(root, sp.name, sp);
                int rw = (int)sp.rect.width, rh = (int)sp.rect.height;
                int offBottom = Mathf.RoundToInt(17 * 0.5f - sp.pivot.y);
                int offTop = 17 - offBottom - rh;
                img.rectTransform.Place(pen, offTop, rw, rh);
                pen += rw - 1;
            }
        }

        /// <summary>떠오르는 숫자 진행(실시간): 화면 y = 기준 − 올라간 양(500ms·18px) − 밀린 양, 유지, 200ms 페이드.</summary>
        void UpdateFloats()
        {
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i];
                if (f.Rt == null) { _floats.RemoveAt(i); continue; }
                if (f.PushT < 0.08f)
                {
                    f.PushT += dt;
                    f.Push = Mathf.RoundToInt(Mathf.Lerp(f.PushFrom, f.PushTo, Mathf.Clamp01(f.PushT / 0.08f)));
                }
                else f.Push = f.PushTo;
                if (now < f.AppearAt) { f.Cg.alpha = 0f; continue; }
                f.Age += dt;
                float k = Mathf.Clamp01(f.Age / 0.5f);
                int rise = Mathf.RoundToInt(18f * (1f - (1f - k) * (1f - k)));
                f.Rt.anchoredPosition = f.Base + new Vector2(0, rise + f.Push);
                float a = f.Age > 0.8f ? 1f - (f.Age - 0.8f) / 0.2f : 1f;
                if (f.KillT >= 0f) { f.KillT += dt; a = Mathf.Min(a, 1f - f.KillT / 0.1f); }
                f.Cg.alpha = Mathf.Clamp01(a);
                if (f.Age >= 1f || (f.KillT >= 0.1f)) { Destroy(f.Rt.gameObject); _floats.RemoveAt(i); }
            }
        }

        Coroutine _shakeCo;
        int _shakeLeftA;

        /// <summary>
        /// 게임 화면(월드)만 UI px 단위로 흔든다(FX_LOG 0절): 33ms마다 정수 오프셋, dx 부호 번갈아, dy는 절반, 선형 감소.
        /// dir: +1 오른쪽으로 첫 밀림(→), −1 왼쪽(←), 0 없음. 겹치면 큰 쪽으로 교체.
        /// </summary>
        public void Shake(int amplitude, float durationMs, int dir = 0)
        {
            if (amplitude <= 0 || amplitude < _shakeLeftA) return;
            if (_shakeCo != null) StopCoroutine(_shakeCo);
            _shakeCo = StartCoroutine(ShakeCo(amplitude, durationMs / 1000f, dir));
        }

        IEnumerator ShakeCo(int amp, float d, int dir)
        {
            var rt = _game.rectTransform;
            float e = 0f;
            int sign = dir != 0 ? dir : (UnityEngine.Random.value < 0.5f ? -1 : 1);
            bool first = true;
            while (e < d)
            {
                int a = Mathf.RoundToInt(amp * (1f - e / d));
                _shakeLeftA = a;
                int dx = first && dir != 0 ? amp * dir : sign * UnityEngine.Random.Range(a > 0 ? 1 : 0, a + 1);
                int hy = Mathf.CeilToInt(a / 2f);
                rt.anchoredPosition = new Vector2(dx, UnityEngine.Random.Range(-hy, hy + 1));
                sign = -sign;
                first = false;
                yield return new WaitForSecondsRealtime(0.033f);
                e += 0.033f;
            }
            rt.anchoredPosition = Vector2.zero;
            _shakeLeftA = 0;
            _shakeCo = null;
        }

        /// <summary>전투 개시: 채워진 칸 1→2→3 순서로 60ms 간격 빛(FX_LOG 1-2).</summary>
        public IEnumerator CommitGlow()
        {
            for (int k = 0; k < Stats.SlotCount; k++)
            {
                if (_m.Slots[k] == null) continue;
                UiFx("fx_card_place", _slot[k]);
                yield return new WaitForSecondsRealtime(0.06f);
            }
        }

        public void SlotGlow(int k) { if (k >= 0 && k < Stats.SlotCount) UiFx("fx_card_place", _slot[k]); }

        public void FireSlot(int slot) => UiFx("fx_slot_fire", _slot[slot]);

        /// <summary>적이 노린 칸 공개(ui_slot/target).</summary>
        public void RevealTarget(int slot, bool on)
        {
            for (int i = 0; i < _target.Length; i++) _target[i] = on && i == slot;
            UpdateSlots();
        }

        /// <summary>UI 이펙트(아트가 있을 때만): 대상 가운데에 원래 크기로 재생.</summary>
        public void UiFx(string name, RectTransform target)
        {
            var r = target.rect;
            UiFxAt(name, target, 0, 0, Mathf.RoundToInt(r.width), Mathf.RoundToInt(r.height));
        }

        /// <summary>UI 이펙트를 parent 안 (x, y, cw×ch) 캔버스 자리에 1:1로(잘린 프레임은 PixelSprite가 매 프레임 자리 계산).</summary>
        public void UiFxAt(string name, RectTransform parent, int x, int y, int cw, int ch)
        {
            var set = A.Anim(name);
            if (set == null || set.clips.Count == 0) return;
            var img = Ui.Image(parent, name, set.defaultSprite);
            PixelSprite.Attach(img, x, y, cw, ch);
            var anim = img.gameObject.AddComponent<SpriteAnimator>();
            anim.SetSet(set);
            anim.Play(set.Get("play") != null ? "play" : set.clips[0].tag, loop: false, onDone: () => { if (img != null) Destroy(img.gameObject); });
        }

        public void Portrait(string tag)
        {
            if (_portraitAnim != null && _portraitAnim.Has(tag)) _portraitAnim.Play(tag, loop: true);
        }

        // ───────────────────────── 경합 패널(UI_SPEC 4-5, 6) ─────────────────────────

        public void ShowClash(Clash c) => StartCoroutine(ShowClashCo(c));

        IEnumerator ShowClashCo(Clash c)
        {
            foreach (Transform t in _clash) Destroy(t.gameObject);
            _keys.Clear();
            _keyLetters.Clear();
            _keyPx.Clear();
            _clashKeys = c.Keys;
            int n = c.Keys.Length, kw = 44 * n - 4, pw = kw + 24;
            int px = 600 - pw / 2 - Layout.GameX, kx = 600 - kw / 2 - Layout.GameX;
            _clashBaseX = kx;
            var panel = Ui.Rect("Panel", _clash).Place(px, 76, pw, 88);
            _clashPanel = panel;
            Ui.Panel(panel, "Bg", dark: true).rectTransform.Stretch();
            _clashTitle = Ui.Outline4(T(panel, "패링! 경합", Ui.Big, 'B', 12, 6, 100, 14));
            _timeText = T(panel, "", Ui.Small, '7', pw - 52, 7, 40, 12, TextAlignmentOptions.MidlineRight);
            for (int j = 0; j < n; j++)
            {
                var img = Ui.Image(panel, "Key" + j, KeySprite(c.Keys[j], ""));
                _keyPx.Add(PixelSprite.Attach(img, kx - px + 44 * j, 26, 40, 40));
                img.enabled = false;
                _keys.Add(img);
                bool art = A.Sprite("ui_key/" + char.ToLowerInvariant(c.Keys[j])) != null;
                var letter = T(img.rectTransform, art ? "" : c.Keys[j].ToString(), Ui.Big, '7', 0, 13, 40, 14, TextAlignmentOptions.Midline);
                _keyLetters.Add(letter);
            }
            _focus = Ui.Image(panel, "Focus", A.Sprite("ui_key/focus") ?? Placeholder.Outline(40, 40, Palette.Accent));
            _focusPx = PixelSprite.Attach(_focus, kx - px, 26, 40, 40);
            _focus.enabled = false;
            _timer = HpBar.Create(panel, "ui_timer_bar", "fill", kx - px, 72, kw, Palette.Accent);
            _timer.Set(1, 1, lag: false);
            _clash.gameObject.SetActive(true);

            for (int y = 76; y <= 96; y += 4) { panel.Place(px, y, pw, 88); yield return new WaitForSecondsRealtime(0.02f); }
            for (int j = 0; j < n; j++) { _keys[j].enabled = true; yield return new WaitForSecondsRealtime(0.03f); }
            UpdateClash(c);
        }

        Sprite KeySprite(char key, string suffix)
        {
            string k = char.ToLowerInvariant(key).ToString();
            var s = A.Sprite("ui_key/" + k + suffix);
            if (s != null) return s;
            char bg = suffix == "_done" ? 'q' : suffix == "_fail" ? 'k' : 'b';
            return Placeholder.Panel(Palette.K(bg), Palette.K('0'), Palette.K('d'));
        }

        public void UpdateClash(Clash c)
        {
            if (!_clash.gameObject.activeSelf || c == null || _timer == null) return;
            float k = c.TimeLimit > 0 ? c.TimeLeft / c.TimeLimit : 0f;
            _timer.Set(k, 1f, lag: false);
            _timer.SetSprite("ui_timer_bar", k > 0.5f ? "fill" : k > 0.25f ? "fill_warn" : "fill_danger");
            _timer.SetColor(k > 0.5f ? (Color)Palette.Accent : k > 0.25f ? (Color)Palette.Gold : (Color)Palette.Danger);
            _timeText.text = c.TimeLeft.ToString("0.0");
            if (c.State == ClashState.Success) { _clashTitle.text = "패링 성공!"; _clashTitle.color = Palette.Accent; _timeText.text = ""; }
            else if (c.State == ClashState.Failed) { _clashTitle.text = "경합 실패"; _clashTitle.color = Palette.Danger; _timeText.text = ""; }
            _timeText.color = Palette.K(c.TimeLeft < 1f ? 'l' : '7');
            bool running = c.State == ClashState.Running;
            for (int j = 0; j < _keyPx.Count; j++)
            {
                int lift = running && j == c.Index ? -2 : 0;
                if (_keyPx[j].Lift != lift) { _keyPx[j].Lift = lift; _keyPx[j].Apply(); }
            }
            if (running && c.Index < _keys.Count && _keys[c.Index].enabled)
            {
                _focus.enabled = true;
                if (_focusPx.X != _keyPx[c.Index].X) { _focusPx.X = _keyPx[c.Index].X; _focusPx.Lift = -2; _focusPx.Apply(); }
                _focus.transform.SetAsLastSibling();
            }
            else _focus.enabled = false;
        }

        /// <summary>키 판정 표시: 성공 → x_done + fx_key_hit / 실패 → x_fail 흔들기 + 남은 키 전부 x_fail.</summary>
        public void ClashKeyResult(int index, bool ok)
        {
            if (index < 0 || index >= _keys.Count) return;
            if (ok)
            {
                _keys[index].sprite = KeySprite(_clashKeys[index], "_done");
                UiFxAt("fx_key_hit", _clashPanel, _keyPx[index].X, 26, 40, 40);
                return;
            }
            for (int j = index; j < _keys.Count; j++) _keys[j].sprite = KeySprite(_clashKeys[j], "_fail");
            UiFxAt("fx_key_miss", _clashPanel, _keyPx[index].X, 26, 40, 40);
            StartCoroutine(KeyShake(_keys[index].rectTransform));
        }

        /// <summary>시간 초과: 남은 키 전부 실패 표시.</summary>
        public void ClashTimeout(int fromIndex)
        {
            for (int j = fromIndex; j < _keys.Count; j++) _keys[j].sprite = KeySprite(_clashKeys[j], "_fail");
        }

        static IEnumerator KeyShake(RectTransform rt)
        {
            var p = rt.anchoredPosition;
            for (int i = 0; i < 3 && rt != null; i++)
            {
                rt.anchoredPosition = p + new Vector2(2, 0);
                yield return new WaitForSecondsRealtime(0.03f);
                if (rt == null) yield break;
                rt.anchoredPosition = p - new Vector2(2, 0);
                yield return new WaitForSecondsRealtime(0.03f);
            }
            if (rt != null) rt.anchoredPosition = p;
        }

        public void HideClash() { if (_clash != null) _clash.gameObject.SetActive(false); }

        /// <summary>H2: 결과("패링 성공!")를 읽을 수 있게 늦게 닫기(실시간).</summary>
        public void HideClashAfter(float seconds) => StartCoroutine(HideClashCo(seconds));

        IEnumerator HideClashCo(float s) { yield return new WaitForSecondsRealtime(s); HideClash(); }

        // ───────────────────────── 결과(UI_SPEC 4-6) ─────────────────────────

        /// <summary>필드에서 시작한 전투: 결과 둘째 줄(보상·패배 문구)과 버튼 글자를 바꾼다. null이면 기본값.</summary>
        public string ResultNote, RetryLabel;
        TextMeshProUGUI _retryLabel;

        public void ShowResult(bool victory)
        {
            _resTitle.text = victory ? "승리!" : "패배...";
            _resTitle.color = Palette.K(victory ? 'h' : 'l');
            _resLine1.text = victory ? $"{_m.Enemy.Name}을 쓰러뜨렸다" : "리에트가 쓰러졌다...";
            _resLine2.text = ResultNote ?? (victory ? $"남은 HP {_m.HeroHp}/{_m.HeroMaxHp} · {_m.Turn}턴" : $"{_m.Turn}턴 버팀");
            if (_retryLabel != null) _retryLabel.text = RetryLabel ?? "다시하기";
            _result.gameObject.SetActive(true);
            _result.SetAsLastSibling();
        }
    }
}
