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
        /// <summary>전투 가방(16-4): 손패 머리띠의 [가방] 버튼.</summary>
        public BattleBag Bag { get; private set; }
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
            BuildTip(); // 강조·안내 상자는 다른 것 위에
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
            _hBadge = Ui.Image(_inventory, "HabitBadge", null);
            _hBadge.enabled = false;
            _dEmpty = T(_inventory, "카드를 끌어 칸에 놓으세요", Ui.Small, '5', 12, 254, 216, 12, TextAlignmentOptions.Midline);
            _dEmpty2 = T(_inventory, "클릭: 선택 → 칸 클릭", Ui.Small, '5', 12, 267, 216, 12, TextAlignmentOptions.Midline);
            _hand = Ui.Rect("Hand", _inventory).Place(0, 0, 240, 300);
            box.SetAsFirstSibling();
            _inventory.GetComponent<Image>().transform.SetAsFirstSibling();
            Bag = BattleBag.Create(_inventory, Root, this);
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
            T(p, "방어도", Ui.Small, '5', 150, 68, 44, 12); // 용어 통일(사용자 11-30)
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
            Look.Apply(_game, Look.Now);
            var frame = A.UiSprite("ui_frame");
            if (frame != null) Ui.Image(_gameRect, "Frame", frame).rectTransform.Place(0, 0, 720, 420);
            _overlay = Ui.Rect("Overlay", _gameRect).Place(0, 0, 720, 420);

            Ui.Panel(_overlay, "TurnBox", dark: true).rectTransform.Place(8, 8, 64, 24);
            _turn = T(_overlay, "", Ui.Big, '7', 8, 13, 64, 14, TextAlignmentOptions.Midline);

            Ui.Panel(_overlay, "EnemyBox", dark: true).rectTransform.Place(504, 8, 208, 40);
            _enemyName = T(_overlay, "", Ui.Big, '7', 512, 13, 120, 14);
            _enemyHp = T(_overlay, "", Ui.Small, '7', 632, 14, 72, 12, TextAlignmentOptions.MidlineRight);
            _enemyBar = HpBar.Create(_overlay, "ui_hp_bar", "fill_enemy", 512, 32, 192, Palette.Moss);

            // 여러 마리 싸움(UI_SPEC 12-1): 적마다 누르는 칸 + 머리 위 작은 HP 막대 + 표식(◆●▲) + 지목 화살표. 한 마리일 때는 안 보인다.
            // 자식 좌표는 "머리 기준 상자"(가운데 = 적 중심 x, 위 = 머리 위 26px) 안에서: 상자 폭 68.
            var miniFrame = A.Bordered(A.Sprite("ui_hp_mini/frame"), new Vector4(1, 1, 1, 1));
            var fill = A.Sprite("ui_hp_mini/fill");
            var arrow = A.Sprite("ui_target/target");
            _enemyMark = Ui.Image(_overlay, "EnemyMark", null);
            _enemyMark.rectTransform.Place(512, 14, 12, 12);
            _enemyMark.enabled = false;
            // 적 표식 풀이(사용자 11-30 "적 HP 바 옆 노란·초록 아이콘이 뭔지 모르겠다"): 여러 마리 싸움에서만
            _legend = Ui.Panel(_overlay, "MarkLegend", dark: true).rectTransform.Place(504, 50, 208, 30);
            for (int j = 0; j < 3; j++)
            {
                var mk = Ui.Image(_legend, "M" + (j + 1), A.Sprite("ui_enemy_mark/m" + (j + 1)));
                Ui.PlaceSprite(mk, 6 + 13 * j, 3, 12, 12);
                mk.enabled = mk.sprite != null;
            }
            Ui.Text(_legend, "T1", "= 적 구분 표식(머리 위·예상 칸)", Ui.Tiny, Palette.K('6'), TextAlignmentOptions.MidlineLeft).rectTransform.Place(46, 4, 158, 10);
            Ui.Text(_legend, "T2", "화살표 = 칠 적 · 바꾸기: 적 클릭·Q/E", Ui.Tiny, Palette.K('6'), TextAlignmentOptions.MidlineLeft).rectTransform.Place(6, 17, 198, 10);
            _legend.gameObject.SetActive(false);
            // 강적 특성 줄(12-09): 이름 상자 바로 아래
            _modChip = Ui.Panel(_overlay, "ModChip", dark: true).rectTransform.Place(504, 50, 208, 20);
            _modText = Ui.Text(_modChip, "T", "", Ui.Small, Palette.K('7'), TextAlignmentOptions.MidlineLeft);
            _modText.rectTransform.Place(6, 4, 198, 12);
            _modChip.gameObject.SetActive(false);
            for (int i = 0; i < _foeHit.Length; i++)
            {
                int foe = i;
                var hit = Ui.Image(_overlay, "Foe" + (i + 1), Placeholder.White(), new Color(1f, 1f, 1f, 0f), raycast: true);
                _foeHit[i] = hit.rectTransform.Place(0, 0, 68, 120);
                var b = hit.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => ClickFoe(foe));
                // 작은 HP 막대: (cx − 18, headY − 12, 36, 5)
                _foeCg[i] = hit.gameObject.AddComponent<CanvasGroup>();
                var over = hit.gameObject.AddComponent<UiClick>();
                over.Hover = on => { if (on) _foeHover = foe; else if (_foeHover == foe) _foeHover = -1; };
                var bg = Ui.Image(_foeHit[i], "BarBg", miniFrame != null ? miniFrame : Placeholder.White(), miniFrame != null ? (Color?)null : (Color)Palette.K('0'));
                bg.rectTransform.Place(16, 14, 36, 5);
                var lagSprite = A.Sprite("ui_hp_mini/fill_lag");
                _foeLag[i] = Ui.Image(_foeHit[i], "BarLag", lagSprite != null ? lagSprite : Placeholder.White(), lagSprite != null ? (Color?)null : (Color)Palette.K('7')).rectTransform.Place(17, 15, 34, 3);
                _foeLag[i].GetComponent<Image>().type = Image.Type.Simple;
                _foeFill[i] = Ui.Image(_foeHit[i], "BarFill", fill != null ? fill : Placeholder.White(), fill != null ? (Color?)null : (Color)Palette.Moss).rectTransform.Place(17, 15, 34, 3);
                _foeFill[i].GetComponent<Image>().type = Image.Type.Simple;
                // 표식: (cx − 32, headY − 16, 12, 12)
                _foeBadge[i] = Ui.Image(_foeHit[i], "Badge", A.Sprite("ui_enemy_mark/m" + (i + 1)));
                Ui.PlaceSprite(_foeBadge[i], 2, 10, 12, 12);
                _foeBadge[i].enabled = _foeBadge[i].sprite != null;
                // 지목 화살표: (cx − 6, headY − 26, 12, 10)
                if (arrow != null)
                {
                    var am = Ui.Image(_foeHit[i], "Mark", arrow);
                    _foeMark[i] = am.rectTransform;
                    _foeMarkImg[i] = am;
                    Ui.PlaceSprite(am, 28, 0, 12, 10);
                }
                else
                {
                    _foeMark[i] = Ui.Rect("Mark", _foeHit[i]).Place(28, 0, 12, 8);
                    for (int r = 0; r < 3; r++) Ui.Image(_foeMark[i], "M" + r, Placeholder.White(), (Color)Palette.K('B')).rectTransform.Place(2 * r, 2 * r, 12 - 4 * r, 2);
                }
                // 강적 꼬리표(12-09): 화살표 위
                _foeMod[i] = Ui.Text(_foeHit[i], "Mod", "", Ui.Tiny, Palette.K('7'), TextAlignmentOptions.Midline).WithShadow();
                _foeMod[i].rectTransform.Place(0, -12, 68, 10);
                _foeHit[i].gameObject.SetActive(false);
            }
        }

        readonly RectTransform[] _foeHit = new RectTransform[3], _foeFill = new RectTransform[3], _foeMark = new RectTransform[3], _foeLag = new RectTransform[3];
        readonly Image[] _foeBadge = new Image[3], _foeMarkImg = new Image[3];
        readonly TextMeshProUGUI[] _foeMod = new TextMeshProUGUI[3];
        RectTransform _modChip;
        TextMeshProUGUI _modText;
        readonly CanvasGroup[] _foeCg = new CanvasGroup[3];
        readonly float[] _foeLagW = new float[3], _foeLagAt = new float[3], _foeBounceAt = { -9f, -9f, -9f };
        readonly int[] _foeFillW = { -1, -1, -1 };
        int _foeHover = -1;
        Image _enemyMark;
        RectTransform _legend;

        readonly float[] _headPx = { -1f, -1f, -1f };

        /// <summary>
        /// 발에서 머리 꼭대기까지(월드 px). 그림의 타이트 메시 꼭짓점 맨 위 = 투명 여백을 뺀 맨 위 불투명 줄.
        /// 싸움마다 처음 한 번만 재고(Bind에서 지움) 그 뒤로는 고정.
        /// </summary>
        float HeadPx(int i, FighterView v, WorldView world)
        {
            if (_headPx[i] >= 0f) return _headPx[i];
            var sp = v.Sr.sprite;
            if (sp == null) return 28f;
            float top = float.MinValue;
            foreach (var p in sp.vertices) top = Mathf.Max(top, p.y);
            float worldTop = v.Sr.transform.position.y + top * v.Sr.transform.lossyScale.y;
            float px = (worldTop - world.transform.position.y) * Placeholder.PPU - v.Feet.y;
            if (px < 8f) return 28f; // 아직 그림이 안 잡힘
            return _headPx[i] = Mathf.Round(px);
        }

        /// <summary>적 표식 그림(◆●▲). 한 마리 싸움은 늘 ◆.</summary>
        Sprite FoeBadge(int foe) => A.Sprite("ui_enemy_mark/m" + (Mathf.Clamp(foe, 0, 2) + 1));

        void ClickFoe(int foe)
        {
            if (_m == null || !(PlanEnabled || _tipDo)) return;
            if (Bag != null && Bag.Aiming) { Bag.Throw(foe); return; } // 덩굴 감은 돌 지목
            if (_m.SetFocus(foe)) AudioManager.SfxOr("sfx_target", "sfx_card_pick", 0.7f);
        }

        /// <summary>지목을 다음/이전의 살아 있는 적으로(Q·E).</summary>
        void CycleFocus(int dir)
        {
            int n = _m.Foes.Count;
            for (int k = 1; k < n; k++)
            {
                int i = ((_m.Focus + dir * k) % n + n) % n;
                if (_m.Foes[i].Alive) { ClickFoe(i); return; }
            }
        }

        /// <summary>적별 표시를 지금 그림 위치에 맞춘다(적이 움직이므로 매 프레임).</summary>
        void UpdateFoes()
        {
            var world = GameRoot.Instance != null ? GameRoot.Instance.World : null;
            bool many = _m != null && world != null && _m.Foes.Count > 1;
            for (int i = 0; i < _foeHit.Length; i++)
            {
                bool exists = many && i < _m.Foes.Count && !_result.gameObject.activeSelf;
                bool alive = exists && _m.Foes[i].Alive;
                // 쓰러지면 막대·표식을 200ms에 걸쳐 지운다
                if (alive) _foeCg[i].alpha = 1f;
                else if (exists && _foeHit[i].gameObject.activeSelf) _foeCg[i].alpha = Mathf.Max(0f, _foeCg[i].alpha - Time.unscaledDeltaTime / 0.2f);
                bool on = alive || (exists && _foeHit[i].gameObject.activeSelf && _foeCg[i].alpha > 0f);
                if (_foeHit[i].gameObject.activeSelf != on) _foeHit[i].gameObject.SetActive(on);
                _foeCg[i].blocksRaycasts = alive;
                if (!on) { _foeFillW[i] = -1; if (_foeHover == i) _foeHover = -1; continue; }
                var f = _m.Foes[i];
                var view = world.Foes[i];
                Vector2 feet = view.Feet;
                // 머리 = 그 적 그림의 맨 위 불투명 줄(한 번 재서 고정 — 움직임에 출렁이지 않게, 검수 #16 T2)
                float topPx = feet.y + HeadPx(i, view, world);
                int cx = Mathf.RoundToInt(feet.x * Layout.WorldToUi), headY = Mathf.RoundToInt((Layout.WorldH - topPx) * Layout.WorldToUi);
                int groundY = Mathf.RoundToInt((Layout.WorldH - feet.y) * Layout.WorldToUi);
                _foeHit[i].Place(cx - 34, headY - 26, 68, groundY - headY + 26 + 16);
                int fw = Mathf.FloorToInt(34f * f.Hp / f.Def.MaxHp);
                if (_foeFillW[i] < 0) { _foeLagW[i] = fw; }                                     // 처음 보일 때는 흔적 없이
                else if (fw < _foeFillW[i]) { if (_foeLagW[i] < _foeFillW[i]) _foeLagW[i] = _foeFillW[i]; _foeLagAt[i] = Time.unscaledTime + 0.3f; } // 줄어들면 300ms 뒤부터 따라온다
                _foeFillW[i] = fw;
                if (_foeLagW[i] > fw && Time.unscaledTime >= _foeLagAt[i]) _foeLagW[i] = Mathf.Max(fw, _foeLagW[i] - 120f * Time.unscaledDeltaTime);
                if (_foeLagW[i] < fw) _foeLagW[i] = fw;
                _foeFill[i].Place(17, 15, fw, 3);
                _foeLag[i].Place(17, 15, Mathf.RoundToInt(_foeLagW[i]), 3);
                if (_foeMod[i] != null)
                {
                    string mn = Tower.ModName(f.Def.Mod) ?? "";
                    if (_foeMod[i].text != mn) { _foeMod[i].text = mn; _foeMod[i].color = ModColor(f.Def.Mod); }
                }
                // 표식: 공격하는 순간 120ms 동안 y −2
                Ui.PlaceSprite(_foeBadge[i], 2, Time.unscaledTime - _foeBounceAt[i] < 0.12f ? 8 : 10, 12, 12);
                // 화살표: 지목한(또는 공격 중인) 적 = target, 배치 중 마우스를 올린 다른 적 = hover
                bool cur = _m.CurIndex == i;
                bool hover = !cur && alive && (PlanEnabled || _tipDo) && _foeHover == i;
                bool mark = cur || hover;
                if (_foeMark[i].gameObject.activeSelf != mark) _foeMark[i].gameObject.SetActive(mark);
                if (mark && _foeMarkImg[i] != null)
                {
                    var ms = A.Sprite(hover ? "ui_target/hover" : "ui_target/target");
                    if (ms != null && _foeMarkImg[i].sprite != ms) _foeMarkImg[i].sprite = ms;
                    Ui.PlaceSprite(_foeMarkImg[i], 28, cur && (int)(Time.unscaledTime / 0.4f) % 2 == 1 ? -2 : 0, 12, 10); // 400ms마다 y 0 ↔ −2
                }
            }
            bool legend = many && !_result.gameObject.activeSelf;
            if (_legend != null && _legend.gameObject.activeSelf != legend) _legend.gameObject.SetActive(legend);
            // EnemyBox: 지목한(또는 공격 중인) 적의 표식을 이름 앞에
            var badge = many ? A.Sprite("ui_enemy_mark/m" + (_m.CurIndex + 1)) : null;
            _enemyMark.enabled = badge != null;
            if (badge != null) _enemyMark.sprite = badge;
            _enemyName.rectTransform.Place(badge != null ? 528 : 512, 13, badge != null ? 104 : 120, 14);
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
                _pTarget[k] = Ui.Image(_slotBar, "PTarget", null);       // 공격 칸의 대상 표식: (ix + 50, 488)
                _pTarget[k].rectTransform.Place(ix + 50, 68, 12, 12);
                _pTarget[k].enabled = false;
                // 버릇 꼬리표(UI_SPEC 14-4): (sx + 42 − W/2, 400, W, 16) = 칸 바로 위 게임 화면 바닥. 표식 + "다시 노림"(위험색 m)
                var tag = Ui.Panel(_slotBar, "HabitTag", dark: true, raycast: true);
                _habitTag[k] = tag.rectTransform;
                for (int j = 0; j < 3; j++) { _slotHint[k, j] = Ui.Image(_habitTag[k], "Mark", null); _slotHint[k, j].enabled = false; }
                _slotHintText[k] = Ui.Text(_habitTag[k], "T", "", Ui.Tiny, Palette.K('m'), TextAlignmentOptions.MidlineLeft).WithShadow();
                var hv = tag.gameObject.AddComponent<PointerHover>();
                int hk = k;
                hv.On = on => { _habitHover = on ? hk : (_habitHover == hk ? -1 : _habitHover); UpdateDetail(); };
                var sh = _slot[k].gameObject.AddComponent<PointerHover>(); // 빈 칸에 마우스를 올려도 버릇 설명
                sh.On = on => { _habitSlotHover = on ? hk : (_habitSlotHover == hk ? -1 : _habitSlotHover); UpdateDetail(); };
                _habitTag[k].gameObject.SetActive(false);
                _slotMark[k] = Ui.Image(_slotBar, "SlotMark", null);     // 적이 노린 칸 표식: (sx + 36, 418) — 칸 틀 위 가운데에 걸침
                _slotMark[k].rectTransform.Place(sx + 36, -2, 12, 12);
                _slotMark[k].enabled = false;
                _pMemo1[k] = T(_slotBar, "", Ui.Tiny, '5', ix, 86, 64, 10);
                _pMemo2[k] = T(_slotBar, "", Ui.Tiny, '5', ix, 96, 64, 10);
            }
            Icon(_slotBar, "sword", 522, 12);
            T(_slotBar, "예상 피해", Ui.Small, '5', 540, 14, 60, 12);
            _sumDmg = T(_slotBar, "0", Ui.Big, 'n', 656, 13, 44, 14, TextAlignmentOptions.MidlineRight);
            _sumTarget = Ui.Image(_slotBar, "SumTarget", null);          // 합계가 어느 적에게 가는지: (844, 434)
            _sumTarget.rectTransform.Place(604, 14, 12, 12);
            _sumTarget.enabled = false;
            Icon(_slotBar, "block", 522, 32);
            T(_slotBar, "방어도", Ui.Small, '5', 540, 34, 60, 12);
            _sumBlock = T(_slotBar, "0", Ui.Big, 'e', 656, 33, 44, 14, TextAlignmentOptions.MidlineRight);

            _start = Ui.Button(_slotBar, "Start", null, () => { if (PlanEnabled) { AudioManager.Sfx("sfx_ui_click"); CommitRequested?.Invoke(); } }, "ui_button_start");
            var srt = _start.GetComponent<RectTransform>().Place(563, 62, 96, 40);
            PixelSprite.Attach(_start.GetComponent<Image>(), 563, 62, 96, 40);
            _startLabel = T(srt, "전투 개시", Ui.Big, '1', 0, 7, 96, 14, TextAlignmentOptions.Midline);
            _startKey = T(srt, "SPACE", Ui.Tiny, 'i', 0, 23, 96, 10, TextAlignmentOptions.Midline);
        }

        static (string, string) SlotEffect(int k) => k switch
        {
            0 => ("피해 +2", ""),
            1 => ("강화 효과가", "양옆에 적용"),
            _ => ("피해 ×1.5", ""),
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

        // ───────────── 튜토리얼 안내 상자(UI_SPEC 12-2) ─────────────
        // 좌표는 화면 절대 좌표(Root 기준). 가리키는 곳이 화면 위쪽(y < 120)이면 상자를 아래 자리(y 330)로 내린다.

        /// <summary>안내 한 쪽. Target = 가리키는 곳(slots · slot0~2 · hand · enemy · start · enemybox, 없으면 null). Do = 직접 해 보기(대상만 입력을 받고 그 행동이 일어나면 넘어간다).</summary>
        public sealed class TipPage
        {
            /// <summary>화자(StoryLine.who). 있으면 초상화 + 이름 대화창으로(사용자 12-07 "리에트가 말하는 느낌으로").</summary>
            public string Who;
            public string[] Lines;
            public string Target;
            public bool Do;
        }

        RectTransform _tip, _focusRoot;
        TextMeshProUGUI _tipKeys;
        Image _tipNext, _focusFrame;
        TextMeshProUGUI _tipPage, _tipPlate;
        Image _tipFace, _tipFaceBg;
        readonly TextMeshProUGUI[] _tipLines = new TextMeshProUGUI[3];
        readonly RectTransform[] _focusDim = new RectTransform[4];
        bool _tipDo;
        const int TipX = 300, TipY = 52, TipYLow = 330, TipW = 600;

        void BuildTip()
        {
            // 강조: 대상 바깥 네 장을 어둡게(0 α0.6) + 대상 둘레 테두리(ui_focus, 가운데 투명). 어두운 곳은 클릭을 막는다.
            _focusRoot = Ui.Rect("TipFocus", Root).Place(0, 0, Layout.UiW, Layout.UiH);
            for (int i = 0; i < 4; i++)
                _focusDim[i] = Ui.Image(_focusRoot, "Dim" + i, Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true).rectTransform;
            var fs = A.Bordered(A.Sprite("ui_focus"), new Vector4(6, 6, 6, 6));
            _focusFrame = fs != null ? Ui.Image(_focusRoot, "Frame", fs) : Ui.Image(_focusRoot, "Frame", Placeholder.Panel(new Color32(0, 0, 0, 0), Palette.Accent, new Color32(0, 0, 0, 0)));
            _focusFrame.type = Image.Type.Sliced;
            _focusFrame.fillCenter = false;
            _focusRoot.gameObject.SetActive(false);

            var s = A.UiSprite("ui_dialog");
            var img = s != null ? Ui.Image(Root, "Tip", s) : Ui.Panel(Root, "Tip", dark: true);
            img.raycastTarget = true; // 상자 위 클릭이 뒤로 새지 않게
            _tip = img.rectTransform.Place(TipX, TipY, TipW, 56);
            for (int i = 0; i < 3; i++) _tipLines[i] = T(_tip, "", Ui.Big, '7', 16, 12 + 16 * i, 560, 16).WithShadow();
            _tipPage = T(_tip, "", Ui.Small, '5', 544, 8, 40, 10, TextAlignmentOptions.MidlineRight);
            _tipKeys = T(_tip, "클릭·Space", Ui.Small, '5', 468, 38, 92, 10, TextAlignmentOptions.MidlineRight);
            var plateSprite = A.UiSprite("ui_nameplate", "ui_nameplate/npc", "ui_nameplate");
            var plate = plateSprite != null ? Ui.Image(_tip, "Plate", plateSprite) : Ui.Panel(_tip, "Plate", dark: true);
            plate.rectTransform.Place(16, -10, 48, 18);
            _tipPlate = T(plate.rectTransform, "안내", Ui.Big, '7', 0, 2, 48, 14, TextAlignmentOptions.Midline).WithShadow();
            var fbg = A.Sprite("ui_portrait_bg");
            _tipFaceBg = fbg != null ? Ui.Image(_tip, "FaceBg", fbg) : Ui.Image(_tip, "FaceBg", Placeholder.White(), (Color)Palette.A('0', 0.4f));
            _tipFace = Ui.Image(_tip, "Face", Placeholder.Portrait());
            _tipFaceBg.enabled = _tipFace.enabled = false;
            var next = A.Icon("next");
            _tipNext = Ui.Image(_tip, "Next", next);
            _tipNext.enabled = next != null;
            _tip.gameObject.SetActive(false);
        }

        public bool TipOpen => _tip != null && _tip.gameObject.activeSelf;

        /// <summary>가리키는 곳의 화면 rect(절대 좌표, UI_SPEC 12-2 표). 모르는 대상이면 null.</summary>
        Rect? TipRect(string target)
        {
            switch (target)
            {
                case "slots": return new Rect(252, 426, 488, 108);
                case "habit": // 지목한 적이 다시 노릴 칸(아직 맞은 적이 없으면 칸 셋)
                {
                    int hs = _m != null ? _m.Foes[_m.Focus].LastHitSlot : -1;
                    return hs >= 0 ? new Rect(252 + 168 * hs, 398, 152, 136) : new Rect(252, 426, 488, 108); // 칸 + 그 위 꼬리표
                }
                case "slot0": return new Rect(252, 426, 152, 108);
                case "slot1": return new Rect(420, 426, 152, 108);
                case "slot2": return new Rect(588, 426, 152, 108);
                case "hand": return new Rect(6, 24, 228, 198);
                case "start": return new Rect(803, 482, 96, 40);
                case "enemybox": return new Rect(744, 8, 208, 40);
                case "enemy":
                {
                    var world = GameRoot.Instance != null ? GameRoot.Instance.World : null;
                    if (world == null || _m == null) return null;
                    float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue;
                    for (int i = 0; i < _m.Foes.Count && i < world.Foes.Length; i++)
                    {
                        if (!_m.Foes[i].Alive) continue;
                        var v = world.Foes[i];
                        float topPx = v.Feet.y + HeadPx(i, v, world);
                        float cx = Layout.GameX + v.Feet.x * Layout.WorldToUi, headY = (Layout.WorldH - topPx) * Layout.WorldToUi;
                        x0 = Mathf.Min(x0, cx - 34); x1 = Mathf.Max(x1, cx + 30); y0 = Mathf.Min(y0, headY - 30);
                    }
                    if (x0 > x1) return null;
                    return new Rect(Mathf.Round(x0), Mathf.Round(y0), Mathf.Round(x1 - x0), 348 + 4 - Mathf.Round(y0)); // 표식·막대·몸 포함
                }
                default: return null;
            }
        }

        void ShowFocus(Rect? target)
        {
            _focusRoot.gameObject.SetActive(target.HasValue);
            if (!target.HasValue) return;
            var r = target.Value;
            float x = r.x - 4, y = r.y - 4, w = r.width + 8, h = r.height + 8; // 대상 rect −4, +8
            _focusDim[0].Place(0, 0, Layout.UiW, Mathf.Max(0, y));
            _focusDim[1].Place(0, y + h, Layout.UiW, Mathf.Max(0, Layout.UiH - y - h));
            _focusDim[2].Place(0, y, Mathf.Max(0, x), h);
            _focusDim[3].Place(x + w, y, Mathf.Max(0, Layout.UiW - x - w), h);
            _focusFrame.rectTransform.Place(x, y, w, h);
            _focusRoot.SetAsLastSibling();
            _tip.SetAsLastSibling();
            if (DragLayer != null) DragLayer.SetAsLastSibling();
        }

        /// <summary>
        /// 안내 글을 쪽마다 띄운다. 안내(info) = 좌클릭·Space·Enter로 넘김. 해 보기(do) = 대상만 눌리고, 그 행동(지금은 적 지목 바꾸기)이 일어나면 넘어간다.
        /// 자동 검증 중에는 스스로 넘어간다.
        /// </summary>
        public IEnumerator TipCo(List<TipPage> pages)
        {
            float auto = float.TryParse(DebugAutomation.Arg("-cdTipAuto"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v
                       : DebugAutomation.Flag("-cdAuto") ? 0.35f : 0f;
            int only = int.TryParse(DebugAutomation.Arg("-cdTipPage"), out int op) ? op : -1; // 캡처용: 그 쪽만 띄운다
            _tip.gameObject.SetActive(true);
            for (int p = 0; p < pages.Count; p++)
            {
                if (only >= 0 && p != only) continue;
                var page = pages[p];
                int n = Mathf.Min(3, page.Lines.Length);
                int h = n <= 2 ? 56 : 72;
                var rect = page.Target != null ? TipRect(page.Target) : null;
                int boxY = rect.HasValue && rect.Value.y < 120 ? TipYLow : TipY;
                _tip.Place(TipX, boxY, TipW, h);
                bool talk = !string.IsNullOrEmpty(page.Who);
                if (talk) h = Mathf.Max(h, 120); // 대화창: 초상화(112, 원래 크기) 들어갈 높이
                _tip.Place(TipX, boxY, TipW, h);
                var faceSet = talk ? FieldDialogue.PortraitOf(page.Who) : null;
                _tipFace.enabled = _tipFaceBg.enabled = talk;
                if (talk)
                {
                    _tipFace.sprite = faceSet != null ? faceSet.defaultSprite : Placeholder.Portrait();
                    PixelSprite.Attach(_tipFaceBg, 4, 4, 112, 112);
                    PixelSprite.Attach(_tipFace, 4, 4, 112, 112);
                }
                _tipPlate.text = talk ? page.Who : "안내";
                _tipPlate.rectTransform.parent.GetComponent<RectTransform>().Place(talk ? 124 : 16, -10, talk ? 64 : 48, 18);
                _tipPlate.rectTransform.Place(0, 2, talk ? 64 : 48, 14);
                for (int i = 0; i < 3; i++) { _tipLines[i].text = i < n ? page.Lines[i] : ""; _tipLines[i].rectTransform.Place(talk ? 124 : 16, (talk ? 24 : 12) + 16 * i, talk ? 452 : 560, 16); }
                _tipPage.text = pages.Count > 1 ? $"{p + 1} / {pages.Count}" : "";
                bool doIt = page.Do && (auto <= 0f || DebugAutomation.Flag("-cdTipDo")) && page.Target == "enemy" && rect.HasValue && _m.AliveCount > 1 && _m.Phase == Phase.Plan;
                _tipKeys.text = doIt ? "직접 해 보세요" : "클릭·Space";
                _tipKeys.color = Palette.K(doIt ? 'B' : '5');
                _tipKeys.rectTransform.Place(doIt ? 488 : 468, h - 18, 92, 10);
                _tipNext.gameObject.SetActive(!doIt);
                ShowFocus(rect);
                _tipDo = doIt;
                int startFocus = _m.Focus;
                AudioManager.SfxOr("sfx_tip", "sfx_ui_click", 0.5f);
                float t = 0f;
                while (true)
                {
                    yield return null;
                    t += Time.unscaledDeltaTime;
                    _focusFrame.enabled = t % 0.75f < 0.5f; // 500ms 보임 / 250ms 숨김
                    if (!doIt && _tipNext.enabled) Ui.PlaceSprite(_tipNext, 564, h - 24 + ((int)(Time.unscaledTime / 0.3f) % 2 == 0 ? 0 : 2), 16, 16);
                    if (doIt)
                    {
                        if (_m.Focus != startFocus) { yield return new WaitForSecondsRealtime(0.4f); break; }
                        if (auto > 0f && t >= auto) break;
                        continue;
                    }
                    if (auto > 0f) { if (t >= auto) break; continue; }
                    var kb = Keyboard.current; var ms = Mouse.current;
                    if (t > 0.2f && ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (ms != null && ms.leftButton.wasPressedThisFrame))) break;
                }
                _tipDo = false;
            }
            _focusRoot.gameObject.SetActive(false);
            _tip.gameObject.SetActive(false);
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
            Look.Apply(_game, Look.Now); // 싸움마다 그 층 분위기
            if (_m != null) _m.Changed -= OnChanged;
            _m = m;
            _m.Changed += OnChanged;
            _enemyName.text = EnemyName(m.Enemy);
            for (int i = 0; i < _headPx.Length; i++) _headPx[i] = -1f;
            _selectedHand = -1;
            _held = null;
            _showDeck = _showDiscard = -1; _dealHide = 0; Dealing = false;
            _discardTop.Clear();
            if (DragLayer != null) foreach (Transform t in DragLayer) if (t.name == "Fly") Destroy(t.gameObject);
            for (int i = 0; i < _target.Length; i++) { _target[i] = false; _slotMark[i].enabled = false; }
            for (int i = 0; i < _foeFillW.Length; i++) { _foeFillW[i] = -1; _foeCg[i].alpha = 1f; _foeHit[i].gameObject.SetActive(false); }
            _foeHover = -1;
            _result.gameObject.SetActive(false);
            HideClash();
            _banner.gameObject.SetActive(false);
            _heroBar.Set(m.HeroHp, m.HeroMaxHp, lag: false);
            _enemyBar.Set(m.EnemyHp, m.Enemy.MaxHp, lag: false);
            Bag.Bind(m);
            _handCount.rectTransform.Place(Bag.Visible ? 140 : 170, 7, 60, 12); // 버튼이 있으면 손패 수는 x 140
            RebuildCards();
            UpdateStats();
        }

        void OnChanged()
        {
            UpdateStats();
            Bag.Refresh();
            if (_m.Phase == Phase.Plan) RebuildCards();
        }

        /// <summary>전투 화면 전체를 숨김/보임(필드 시험판과 오갈 때). 숨긴 동안은 입력도 받지 않는다.</summary>
        RectTransform _testBadge;

        /// <summary>카드 시험장 전투 표시(턴 상자 오른쪽): "카드 시험장 · Esc = 그만두기".</summary>
        public void SetTestBadge(bool on)
        {
            if (_testBadge == null)
            {
                _testBadge = Ui.Panel(_overlay, "TestBadge", dark: true).rectTransform.Place(78, 8, 176, 24);
                T(_testBadge, "카드 시험장 · Esc = 그만두기", Ui.Small, 'h', 0, 5, 176, 14, TextAlignmentOptions.Midline);
            }
            _testBadge.gameObject.SetActive(on);
        }

        public void SetVisible(bool on)
        {
            GetComponent<Canvas>().enabled = on;
            enabled = on;
        }

        /// <summary>적 이름: 대본의 enemy_&lt;id&gt;가 있으면 그쪽, 없으면 규칙 코드의 이름.</summary>
        public static string EnemyName(EnemyDef d)
        {
            string n = StoryDb.Text("enemy_" + d.Id, d.Name);
            if (Tower.ModPrefix(d.Mod) is string p && !n.StartsWith(p, System.StringComparison.Ordinal)) n = p + n; // 강적 앞말(글 DB 이름이 덮어써서 사라지던 것, 12-09)
            return n;
        }

        /// <summary>강적 특성 색(꼬리표·설명 줄).</summary>
        public static Color ModColor(string mod) => mod == "thorns" ? new Color(1f, 0.42f, 0.38f) : mod == "tough" ? new Color(0.78f, 0.84f, 0.92f) : mod == "rage" ? new Color(1f, 0.6f, 0.25f) : new Color(0.78f, 0.62f, 1f);

        /// <summary>이름 상자 아래 특성 줄: 지목한 적이 강적이면 "가시 — 칠 때마다 가시에 2 피해를 입는다".</summary>
        void RefreshModChip()
        {
            if (_modChip == null || _m == null) return;
            var d = _m.Enemy;
            bool on = d != null && Tower.ModName(d.Mod) != null && !_result.gameObject.activeSelf;
            if (_modChip.gameObject.activeSelf != on) _modChip.gameObject.SetActive(on);
            if (on) { _modText.text = $"<b>{Tower.ModName(d.Mod)}</b> — {Tower.ModDesc(d.Mod)}"; _modText.color = ModColor(d.Mod); }
            if (_legend != null) _legend.anchoredPosition = new Vector2(_legend.anchoredPosition.x, on ? -72 : -50);
        }

        public void SetPlanEnabled(bool on)
        {
            PlanEnabled = on;
            _start.interactable = on;
            _startLabel.color = Palette.K(on ? '1' : '4');
            _startKey.color = Palette.K(on ? 'i' : '3');
            if (!on) { _selectedHand = -1; _held = null; _hoverSlot = -1; Bag.CancelAim(); }
            Bag.Refresh();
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
            _enemyName.text = EnemyName(_m.Enemy);
            RefreshModChip();
            // 서 있는 놈(IdleFirst): 첫 턴엔 치지 않는다 → 이름 옆에 "가만히"(사용자 11-27 "가만히 서 있는 적 표시"). 이름 상자는 한 마리 싸움에도 보인다.
            if ((_m.Enemy.Habit == EnemyHabit.IdleFirst || _m.Enemy.Habit == EnemyHabit.Trial) && _m.Turn <= 1 && _m.Phase == Phase.Plan)
                _enemyName.text += Ui.Colorize(" · " + StoryDb.Text("tut_slot_idle", "가만히"), Palette.K('h'));
            _enemyHp.text = _m.Enemy.Trial ? $"{StoryDb.Text("ch3_trial_label", "시험")} {_m.Cur.Passed}/{_m.Enemy.MaxHp}" : $"{_m.EnemyHp}/{_m.Enemy.MaxHp}"; // 석상: 체력 대신 넘은 시험
            _heroBar.Set(_m.HeroHp, _m.HeroMaxHp);
            _enemyBar.Set(_m.EnemyHp, _m.Enemy.MaxHp);
            BuildPile();
            UpdateStatus();
            UpdateSlots();
            UpdateDetail();
        }

        void Update()
        {
            UpdateCardZoom();
            UpdateScale();
            UpdateFloats();
            UpdateFoes();
            var kb = Keyboard.current;
            if (kb == null || _m == null) return;
            if ((PlanEnabled || _tipDo) && _m.Foes.Count > 1)
            {
                if (kb.qKey.wasPressedThisFrame) CycleFocus(-1);
                else if (kb.eKey.wasPressedThisFrame) CycleFocus(+1);
            }
            if (PlanEnabled)
            {
                int key = kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame ? 0
                        : kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame ? 1
                        : kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame ? 2 : -1;
                if (key >= 0)
                {
                    if (_selectedHand < 0 && _hover != null && _hover.SlotIndex < 0 && !_hover.Dragging) _selectedHand = _hover.HandIndex;
                    if (_selectedHand >= 0) ClickSlot(key);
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
            var plan = _m.PreviewFor(slots); // 공격력·숫돌·끌어당김·석상·최대 HP까지(사용자 11-30 "예상에 공격력을 더한 값")
            int sum = 0, block = 0;
            for (int k = 0; k < Stats.SlotCount; k++)
            {
                SlotAction a = null;
                foreach (var x in plan) if (x.Slot == k) a = x;
                SetPrediction(k, a, preview);
                if (a != null) { sum += a.TotalDamage; block += a.Block; }
            }
            UpdateSlotHints();
            var sumBadge = _m.Foes.Count > 1 && sum > 0 && _m.Phase == Phase.Plan ? FoeBadge(_m.Focus) : null;
            _sumTarget.enabled = sumBadge != null;
            if (sumBadge != null) _sumTarget.sprite = sumBadge;
            _sumDmg.text = sum.ToString();
            _sumDmg.color = sum == 0 ? Palette.Line : preview ? Palette.Accent : Palette.Warm;
            _sumBlock.text = block.ToString();
            _sumBlock.color = block == 0 ? Palette.Line : preview ? Palette.Accent : Palette.BlockC;
        }

        readonly Image[] _pTarget = new Image[Stats.SlotCount], _slotMark = new Image[Stats.SlotCount];
        readonly Image[,] _slotHint = new Image[Stats.SlotCount, 3];
        readonly TextMeshProUGUI[] _slotHintText = new TextMeshProUGUI[Stats.SlotCount];
        readonly RectTransform[] _habitTag = new RectTransform[Stats.SlotCount];
        readonly List<int>[] _habitFoes = { new List<int>(), new List<int>(), new List<int>() };
        int _habitHover = -1, _habitSlotHover = -1;

        /// <summary>마우스를 올렸을 때만 알려 주는 작은 부품(클릭은 받지 않음).</summary>
        sealed class PointerHover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
        {
            public Action<bool> On;
            public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => On?.Invoke(true);
            public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => On?.Invoke(false);
        }

        /// <summary>적의 버릇 설명 글 id(대본 04 9절 표: 제목 / 본문1 / 본문2).</summary>
        static string HabitTextId(EnemyDef d) => d.Id == "gate_statue_tw" ? "tut_habit_statue_tw" : d.Habit switch // 탑 20층 석상(체력제)은 IdleFirst지만 제 이름의 버릇 글(09 v0.2)
        {
            EnemyHabit.RepeatHit => "tut_habit_moss",
            EnemyHabit.FirstSlot => "tut_habit_sling",
            EnemyHabit.Boss => "tut_habit_rusttooth",
            EnemyHabit.IdleFirst => "tut_habit_stander",
            EnemyHabit.Trial => "tut_habit_statue",
            EnemyHabit.None when d.Id == "gear_rat" => "tut_habit_rat",
            _ => null,
        };

        /// <summary>이 칸 위 꼬리표에 이 적을 세울까: 맞은 칸 다시(고블린) · 늘 1칸(투석) · 이번 턴 노림(보스·맞은 뒤 서 있는 놈).</summary>
        /// <summary>노림 공개(12-08 사용자 "재미있게"): 배치 중 모든 적의 이번 턴 노림 칸을 보여 준다(무작위로 노리는 적도). 버릇은 다음 턴을 내다보는 데 쓴다.</summary>
        public const bool ShowAllIntents = true;

        static bool HintsSlot(BattleFoe f, int k)
        {
            if (!f.Alive || f.TargetSlot < 0) return false;
            if (f.Def.Mod == "veil") return false; // 흐릿한 강적: 노림이 안 보인다
            if (ShowAllIntents && f.Move != FoeMove.Arrive) return f.TargetSlot == k;
            return f.Def.Habit switch
            {
                EnemyHabit.RepeatHit => f.LastHitSlot == k,
                EnemyHabit.FirstSlot => k == 0,
                EnemyHabit.Boss => f.TargetSlot == k,
                EnemyHabit.IdleFirst => f.LastHitSlot == k,
                EnemyHabit.Trial => k == 1,
                _ => false,
            };
        }

        /// <summary>
        /// 버릇 예고(UI_SPEC 12-1 "노린 칸 예고"): 배치 중에, 맞은 칸을 다시 노리는 버릇이 있는 적이 이번 턴에 노릴 칸 위에 그 적의 표식을 옅게 띄운다.
        /// 사용자: "고블린이 어디를 노렸었는지 어떻게 알아야 하지? 표기가 불분명" → 외워야 했던 것을 화면에 보여 준다.
        /// </summary>
        void UpdateSlotHints()
        {
            bool plan = _m != null && _m.Phase == Phase.Plan;
            for (int k = 0; k < Stats.SlotCount; k++)
            {
                var foes = _habitFoes[k];
                foes.Clear();
                if (plan)
                    for (int i = 0; i < _m.Foes.Count && foes.Count < 3; i++)
                    {
                        var f = _m.Foes[i];
                        if (HintsSlot(f, k)) foes.Add(i);
                    }
                bool show = foes.Count > 0;
                int n = _m != null && _m.Foes.Count > 1 ? foes.Count : 0; // 한 마리 싸움은 적 표식을 안 쓰므로 꼬리표에도 글만(검수 #15 S1)
                if (_habitTag[k].gameObject.activeSelf != show) _habitTag[k].gameObject.SetActive(show);
                if (!show) continue;
                var t = _slotHintText[k];
                bool big = false, always = false, next = false, habit = false;
                int dmin = 0, dmax = 0;
                foreach (int i in foes)
                {
                    var f = _m.Foes[i];
                    int mul = f.Move == FoeMove.Bite ? Stats.BiteMult : 1;
                    dmin += f.Def.AtkMin * mul; dmax += f.Def.AtkMax * mul;
                    habit |= f.Def.Habit == EnemyHabit.RepeatHit || f.Def.Habit == EnemyHabit.IdleFirst;
                    big |= f.Move == FoeMove.Bite;
                    always |= f.Def.Habit == EnemyHabit.FirstSlot || f.Def.Habit == EnemyHabit.Trial;
                    next |= f.Def.Habit == EnemyHabit.Boss;
                }
                string lbl = big ? StoryDb.Text("tut_slot_big", "큰 공격") : always ? StoryDb.Text("tut_slot_always", "늘 노림")
                       : next ? StoryDb.Text("tut_slot_next", "다음 노림") : habit && !ShowAllIntents ? StoryDb.Text("tut_slot_again", "다시 노림") : StoryDb.Text("tut_slot_hit", "노림");
                t.text = ShowAllIntents ? $"{lbl} {dmin}~{dmax}" : lbl; // 피해량(공격 범위 합, 막기·사슬 걸기 전)
                t.color = Palette.K(big ? 'l' : 'm');
                int tw = Mathf.CeilToInt(t.GetPreferredValues(t.text).x);
                int w = n > 0 ? 4 + 14 * n + 2 + tw + 6 : 6 + tw + 6;
                if (w % 2 == 1) w++;
                int sx = 12 + 168 * k;
                _habitTag[k].Place(sx + 42 - w / 2, -20, w, 16);
                for (int j = 0; j < 3; j++)
                {
                    var img = _slotHint[k, j];
                    if (j >= n) { img.enabled = false; continue; }
                    img.sprite = FoeBadge(foes[j]);
                    img.enabled = img.sprite != null;
                    Ui.PlaceSprite(img, 4 + 14 * j, 2, 12, 12);
                }
                t.rectTransform.Place(n > 0 ? 4 + 14 * n + 2 : 6, 3, tw + 2, 10);
                _habitTag[k].SetAsLastSibling();
            }
        }
        Image _sumTarget, _hBadge;

        void SetPrediction(int k, SlotAction a, bool preview)
        {
            // 여러 마리 싸움: 공격 칸의 예상 값 옆에 지목한 적의 표식
            bool aim = _m != null && _m.Foes.Count > 1 && a != null && a.Card.Kind == CardKind.Attack && Phase.Plan == _m.Phase;
            var badge = aim ? FoeBadge(_m.Focus) : null;
            _pTarget[k].enabled = badge != null;
            if (badge != null) _pTarget[k].sprite = badge;
            string icon = null, value = "—", m1 = "", m2 = "";
            char col = '3';
            float size = Ui.Big;
            if (a != null)
            {
                var c = a.Card;
                switch (c.Kind)
                {
                    case CardKind.Attack:
                        icon = a.Magic ? "magic" : "sword";
                        value = a.TotalDamage.ToString();
                        if (a.Hits > 1 && !a.Notes.Exists(x => x.Contains("2연타"))) m2 = $"{a.DamagePerHit}×{a.Hits}회";
                        col = a.Magic ? 'C' : 'm'; // 마법 = 파랑, 물리 = 빨강(사용자 11-30)
                        var mods = new List<string>();
                        foreach (var n in a.Notes)
                        {
                            if (n.Contains("2연타")) { m1 = "2회 타격"; continue; }
                            int sp = n.LastIndexOf(' ');
                            bool num = n.Contains("+") || n.Contains("×");
                            mods.Add(num && sp >= 0 ? n.Substring(sp + 1) : n); // "+2"·"×1.5"는 숫자만, "콤보"·"모든 적"·"③에서만"은 그대로
                        }
                        string ms = string.Join(" ", mods);
                        if (m1 == "") m1 = ms; else m2 = ms;
                        break;
                    case CardKind.Buff:
                        icon = c.Id == "hone" || c.Id == "rune" ? c.Id : "hone"; value = "강화"; size = Ui.Small; col = c.Tree == CardTree.Arcane ? 'B' : 'h';
                        if (c.Id == "hone" || c.Id == "rune" || c.Id == "imbue" || c.Id == "overcharge") m1 = k == 1 ? "→ ①③ 강화" : k == 0 ? "→ ② 공격" : "대상 없음";
                        else m1 = a.Notes.Count > 0 ? a.Notes[0] : "";
                        if (c.Id == "rune" && k == 0) m2 = "모든 공격 +2";
                        if (a.Vulnerable > 0) m2 = $"무방비 +{a.Vulnerable}";
                        break;
                    default:
                        if (a.IsParry) { icon = "parry"; value = "패링"; size = Ui.Small; col = 'B'; m1 = "노리면 경합"; }
                        else if (a.Block > 0) { icon = "block"; value = a.Block.ToString(); col = 'e'; if (c.Id == "guard" && k == 2) m1 = "③ 보너스"; else if (a.Notes.Count > 0) m1 = a.Notes[0]; }
                        else if (c.Id == "smoke_bomb") { icon = "block"; value = "연막"; size = Ui.Small; col = '6'; m1 = a.Notes.Count > 0 ? a.Notes[0] : ""; }
                        else if (c.Id == "caltrops") { icon = "block"; value = "가시"; size = Ui.Small; col = 'h'; m1 = a.Notes.Count > 0 ? a.Notes[0] : ""; }
                        else if (a.Heal > 0) { icon = "heart"; value = "+" + a.Heal; col = 'w'; if (k == 1) m1 = "② 보너스"; }
                        break;
                }
                if (preview && c.Kind != CardKind.Attack) col = 'B';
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
                    Phase.Plan => ("카드를 끌어 칸에 놓으세요", "클릭: 선택 → 칸 · Q: 크게 보기", '5'),
                    Phase.PlayerAttack => ("공격 중...", "", '3'),
                    Phase.Counter => ("공격 중...", "", '3'),
                    Phase.EnemyAttack => ("적의 공격!", "", '3'),
                    Phase.Hurt => ("적의 공격!", "", '3'),
                    Phase.ParryClash => ("표시된 순서대로 입력!", _m.Clash != null ? $"{_m.Clash.TimeLimit:0.#}초 안에" : "3초 안에", 'B'),
                    _ => ("", "", '3'),
                };
                // 한 줄이면 두 줄 칸의 가운데(254+6)에
                _dEmpty.rectTransform.Place(12, l2 == "" ? 260 : 254, 216, 12);
                _dEmpty.text = l1;
                _dEmpty2.text = l2;
                _dEmpty.color = _dEmpty2.color = Palette.K(col);
            }
            // 버릇 꼬리표(또는 그 칸)에 마우스 → 버릇 설명(UI_SPEC 14-4). 카드를 고른 동안엔 카드 설명이 먼저
            int hs = _habitHover >= 0 ? _habitHover : _habitSlotHover;
            bool habit = !has && hs >= 0 && _m != null && _m.Phase == Phase.Plan && _habitFoes[hs].Count > 0;
            _hBadge.enabled = false;
            if (habit)
            {
                var foe = _m.Foes[_habitFoes[hs][0]];
                var l = StoryDb.Get(HabitTextId(foe.Def) ?? "");
                _dEmpty.gameObject.SetActive(false); _dEmpty2.gameObject.SetActive(false);
                _hBadge.sprite = _m.Foes.Count > 1 ? FoeBadge(_habitFoes[hs][0]) : null;
                _hBadge.enabled = _hBadge.sprite != null;
                if (_hBadge.enabled) Ui.PlaceSprite(_hBadge, 12, 233, 12, 12);
                _dName.rectTransform.Place(_hBadge.enabled ? 28 : 12, 232, 200, 14);
                _dName.text = l != null && l.t.Length > 0 ? l.t[0] : EnemyName(foe.Def) + "의 버릇";
                _dKind.text = "";
                _dDesc.text = l != null && l.t.Length > 1 ? l.t[1] + (l.t.Length > 2 ? "\n" + l.t[2] : "") : "";
                _dDesc.color = Palette.K('7');
                _dBonus.text = $"→ {hs + 1}번 칸({Stats.SlotNames[hs]})";
                _dBonus.rectTransform.Place(12, 275, 216, 12);
                _dBonus.color = Palette.K('m');
                return;
            }
            _dName.rectTransform.Place(12, 232, 150, 14);
            _dName.text = has ? c.Name : "";
            if (!has) { _dKind.text = _dDesc.text = _dBonus.text = ""; return; }
            var tx = CardText.Get(c);
            _dKind.text = tx.Kind;
            _dKind.color = Palette.KindText(c);
            _dDesc.text = tx.Long;
            _dDesc.color = Palette.K('7');
            _dBonus.text = tx.BonusLong ?? "";
            int dh = Mathf.CeilToInt(_dDesc.GetPreferredValues(tx.Long ?? "", 216, 0).y);
            _dBonus.rectTransform.Place(12, 248 + Mathf.Max(26, dh) + 1, 216, 12); // 설명이 세 줄이면 보너스 줄을 한 줄 내림(겹침 방지)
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

        // ── 카드 크게 보기(사용자 12-07 "전투 씬 내에서 카드 상세보기 키"): 카드 위에서 Q 또는 우클릭 → 크게 + 설명. Q·우클릭·클릭·Esc로 닫음 ──
        RectTransform _zoom;
        float _zoomAt;

        void UpdateCardZoom()
        {
            var kb = Keyboard.current; var ms = Mouse.current;
            bool q = kb != null && kb.qKey.wasPressedThisFrame, right = ms != null && ms.rightButton.wasPressedThisFrame;
            if (_zoom != null)
            {
                if (_zoom.GetSiblingIndex() != _zoom.parent.childCount - 1) _zoom.SetAsLastSibling();
                bool any = q || right || (ms != null && ms.leftButton.wasPressedThisFrame) || (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame));
                if (any && Time.unscaledTime - _zoomAt > 0.1f) CloseZoom();
                return;
            }
            if ((q || right) && _hover != null && _hover.Card != null && !TipOpen) OpenZoom(_hover.Card);
            else if (!_zoomShown && DebugAutomation.Flag("-cdCardZoom") && _m != null && _m.Phase == Phase.Plan && !TipOpen && _m.Hand.Count > 0) // 캡처용: 안내가 1초 동안 없을 때
            { _zoomWait += Time.unscaledDeltaTime; if (_zoomWait > 1f) { _zoomShown = true; OpenZoom(Cards.Get(_m.Hand[0])); } }
            else _zoomWait = 0f;
        }

        bool _zoomShown;
        float _zoomWait;

        public bool ZoomOpen => _zoom != null;

        void CloseZoom()
        {
            if (_zoom != null) Destroy(_zoom.gameObject);
            _zoom = null;
            AudioManager.SfxOr("sfx_ui_close", "sfx_ui_click", 0.4f);
        }

        void OpenZoom(CardDef c)
        {
            _zoomAt = Time.unscaledTime;
            _zoom = Ui.Rect("CardZoom", Root).Place(0, 0, Layout.UiW, Layout.UiH);
            _zoom.SetAsLastSibling(); // 손패·칸·안내 위로
            Ui.Image(_zoom, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.72f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            const int scale = 3, cx = 196, cy = 112;
            var big = CardWidget.Create(_zoom, c, this, cx, cy);
            big.SetInert();
            big.GetComponent<RectTransform>().localScale = new Vector3(scale, scale, 1f);
            var box = Ui.Panel(_zoom, "Info", dark: true).rectTransform.Place(cx + CardWidget.W * scale + 24, cy + 8, 380, 272);
            int y = 14;
            T(box, c.Name, Ui.Big, Rarity.Col(c.Rarity), 16, y, 348, 16).WithShadow(); y += 22;
            T(box, $"{c.TreeName} · {c.KindName} · {Rarity.Name(c.Rarity)}" + (c.Magic ? " · 마법 피해" : c.Kind == CardKind.Attack ? " · 물리 피해" : ""), Ui.Small, '5', 16, y, 348, 12); y += 20;
            Line(box, 16, y, 348); y += 10;
            T(box, c.Desc, Ui.Big, '7', 16, y, 348, 16).WithShadow(); y += 24;
            if (!string.IsNullOrEmpty(c.BonusDesc)) { T(box, "자리 보너스 — " + c.BonusDesc, Ui.Small, 'h', 16, y, 348, 12); y += 18; }
            var tags = new List<string>();
            if (c.Sword) tags.Add("[검술] 칸 효과(선제·마무리)를 받지 않는다. 바로 왼쪽 칸도 [검술]이면 콤보.");
            if (c.Resonance) tags.Add("[공명] ①·③처럼 한 칸 띄운 두 장이 모두 [공명]이면 둘 다 마법 피해 +4.");
            if (c.Tool) tags.Add("[도구] 공격력·칸 효과를 받지 않는 고정 수치.");
            if (Cards.IsParry(c.Id)) tags.Add("적이 이 칸을 노리면 경합이 열린다. 이기면 받아 내고 반격.");
            foreach (var tg in tags) { T(box, tg, Ui.Small, '7', 16, y, 348, 28); y += 32; }
            T(box, "Q · 우클릭 · 클릭: 닫기", Ui.Small, '5', 16, 248, 348, 12);
            AudioManager.SfxOr("sfx_ui_open", "sfx_ui_click", 0.5f);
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
            if (_m.Place(h, slot)) { AudioManager.Sfx("sfx_card_place"); UiFx("fx_card_place", _slot[slot]); StartCoroutine(DropIn(slot)); }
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
                    if (changed) { AudioManager.Sfx("sfx_card_place"); UiFx("fx_card_place", _slot[s]); StartCoroutine(DropIn(s)); }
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
            if (!GameSettings.Shake) return; // 설정: 화면 흔들림 끄기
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

        // ───────────── 카드 놓기·쓰기 연출(11-27 사용자 "카드 장착·사용 연출") ─────────────

        CardWidget SlotCard(int slot)
        {
            foreach (var c in _cards) if (c != null && c.SlotIndex == slot) return c;
            return null;
        }

        /// <summary>칸에 놓는 순간 "철컥": 카드가 10px 위에서 70ms에 떨어져 박히고, 칸이 아래로 2px 눌렸다 1px 튄다.</summary>
        IEnumerator DropIn(int slot)
        {
            yield return null; // 모델 알림으로 다시 만든 카드를 잡는다
            var w = SlotCard(slot);
            if (w == null) yield break;
            var rt = w.Rt;
            Vector2 at = rt.anchoredPosition;
            for (float t = 0f; t < 0.07f; t += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float k = t / 0.07f;
                rt.anchoredPosition = at + new Vector2(0, Mathf.Round(10f * (1f - k * k)));
                yield return null;
            }
            if (rt == null) yield break;
            rt.anchoredPosition = at;
            var srt = _slot[slot];
            Vector2 sa = srt.anchoredPosition;
            srt.anchoredPosition = sa + new Vector2(0, -2);
            yield return new WaitForSecondsRealtime(0.04f);
            srt.anchoredPosition = sa + new Vector2(0, 1);
            yield return new WaitForSecondsRealtime(0.04f);
            srt.anchoredPosition = sa;
        }

        bool _startPulse;
        float _startPulseAt;

        /// <summary>세 칸이 다 차면 [전투 개시]가 숨 쉬듯 밝아졌다 어두워진다(놓기 끝 → 개시 유도).</summary>
        public void PulseStart(bool on) { if (on && !_startPulse) _startPulseAt = Time.unscaledTime; _startPulse = on; }

        void LateUpdate()
        {
            if (_start == null) return;
            var img = _start.GetComponent<Image>();
            if (_startPulse && PlanEnabled)
            {
                float k = 0.5f + 0.5f * Mathf.Sin((Time.unscaledTime - _startPulseAt) * 6f);
                img.color = Color.Lerp(Color.white, new Color(1f, 0.93f, 0.6f), k);
            }
            else img.color = Color.white;
        }

        static Color KindColor(CardKind k) => k == CardKind.Attack ? new Color(1f, 0.82f, 0.38f) : k == CardKind.Defense ? new Color(0.55f, 0.85f, 1f) : new Color(0.62f, 1f, 0.7f);

        /// <summary>
        /// 칸 발동: ① 카드가 8px 떠오르며 하얗게 빛남(60ms) ② 카드 이름이 칸 위로 크게 튀어나옴 ③ 빛줄기가 칸에서 리에트 가슴으로 날아감(110ms)
        /// ④ 카드는 흐려져 제자리(썼음). heroWorld = 리에트 가슴(월드 px). 다 날아가면 끝.
        /// </summary>
        public IEnumerator CastCo(int slot, CardDef def, Vector2 heroWorld)
        {
            FireSlot(slot);
            var w = SlotCard(slot);
            RectTransform rt = w != null ? w.Rt : null;
            Vector2 at = rt != null ? rt.anchoredPosition : Vector2.zero;
            Image glow = null;
            if (rt != null)
            {
                glow = Ui.Image(rt, "CastGlow", Placeholder.White(), new Color(1f, 1f, 1f, 0f));
                glow.rectTransform.Place(0, 0, CardWidget.W, CardWidget.H);
            }
            StartCoroutine(NamePop(slot, def));
            for (float t = 0f; t < 0.06f; t += Time.deltaTime)
            {
                float k = t / 0.06f;
                if (rt != null) rt.anchoredPosition = at + new Vector2(0, Mathf.Round(8f * k));
                if (glow != null) glow.color = new Color(1f, 1f, 1f, 0.7f * k);
                yield return null;
            }
            Vector2 from = TopLeft(_slot[slot]) + new Vector2(6 + CardWidget.W / 2, 6 + CardWidget.H / 2 - 8);
            Vector2 to = Layout.WorldToUiPos(heroWorld);
            yield return Streak(from, to, KindColor(def.Kind), 0.11f);
            if (glow != null) Destroy(glow.gameObject);
            if (rt != null) { rt.anchoredPosition = at; var cg = rt.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 0.55f; }
        }

        IEnumerator NamePop(int slot, CardDef def)
        {
            var root = Ui.Rect("CastName", DragLayer);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(160, 18);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            var tl = TopLeft(_slot[slot]);
            Vector2 c = new Vector2(tl.x + 6 + CardWidget.W / 2, tl.y - 4);
            var t = Ui.Outline8(T(root, def.Name, Ui.Big, '7', 0, 0, 160, 18, TextAlignmentOptions.Midline));
            t.color = KindColor(def.Kind);
            for (float e = 0f; e < 0.7f; e += Time.deltaTime)
            {
                if (root == null) yield break;
                // 0~80ms 아래에서 튀어 오름(+2 넘침), 그다음 천천히 4px 더 오르며 450ms부터 사라짐
                float y = e < 0.08f ? Mathf.Lerp(-6f, 14f, e / 0.08f) : e < 0.13f ? Mathf.Lerp(14f, 12f, (e - 0.08f) / 0.05f) : 12f + 4f * (e - 0.13f) / 0.57f;
                root.anchoredPosition = new Vector2(Mathf.Round(c.x), -Mathf.Round(c.y - y));
                cg.alpha = e < 0.45f ? 1f : 1f - (e - 0.45f) / 0.25f;
                yield return null;
            }
            if (root != null) Destroy(root.gameObject);
        }

        /// <summary>빛줄기: 머리(6px) + 꼬리 4개가 위로 볼록한 호를 그리며 날아간다. DragLayer 좌표(왼쪽 위 원점, y 아래로).</summary>
        IEnumerator Streak(Vector2 from, Vector2 to, Color col, float dur)
        {
            const int N = 5;
            var parts = new RectTransform[N];
            for (int i = 0; i < N; i++)
            {
                int s = i == 0 ? 10 : 9 - i;
                var img = Ui.Image(DragLayer, "Streak", Placeholder.White(), i == 0 ? Color.white : new Color(col.r, col.g, col.b, 1f - 0.18f * i));
                parts[i] = img.rectTransform;
                parts[i].anchorMin = parts[i].anchorMax = new Vector2(0f, 1f);
                parts[i].pivot = new Vector2(0.5f, 0.5f);
                parts[i].sizeDelta = new Vector2(s, s);
                parts[i].gameObject.SetActive(false);
            }
            Vector2 P(float k) => Vector2.Lerp(from, to, k) - new Vector2(0, Mathf.Sin(k * Mathf.PI) * 60f);
            for (float t = 0f; t < dur + 0.05f; t += Time.deltaTime)
            {
                for (int i = 0; i < N; i++)
                {
                    float k = Mathf.Clamp01((t - 0.012f * i) / dur);
                    k = k * k; // 빨려 들어가듯 가속
                    var p = P(k);
                    parts[i].anchoredPosition = new Vector2(Mathf.Round(p.x), -Mathf.Round(p.y));
                    parts[i].gameObject.SetActive(t >= 0.012f * i && (t - 0.012f * i) < dur);
                }
                yield return null;
            }
            foreach (var p in parts) if (p != null) Destroy(p.gameObject);
        }

        /// <summary>강한 카드 컷인: 화면 가운데를 가로지르는 띠에 리에트 눈매가 오른쪽에서 미끄러져 들어와 머문 뒤 왼쪽으로 빠진다(실제 시간 1.0초, 11-28 "너무 빨리 지나감" 520ms → 1.0초).</summary>
        public IEnumerator CutInCo(string title)
        {
            var band = Ui.Rect("CutIn", _overlay).Place(0, 150, 720, 64);
            Ui.Image(band, "Bg", Placeholder.White(), new Color(0.04f, 0.05f, 0.1f, 0.92f)).rectTransform.Place(0, 0, 720, 64);
            var mask = Ui.Rect("Mask", band).Place(0, 2, 720, 60);
            mask.gameObject.AddComponent<RectMask2D>();
            var set = A.Anim("portrait_heroine");
            var clip = set != null ? (set.Get("focus") ?? set.Get("neutral")) : null;
            var face = Ui.Image(mask, "Face", clip != null && clip.frames.Length > 0 ? clip.frames[0] : set != null ? set.defaultSprite : Placeholder.Portrait());
            var frt = face.rectTransform;
            Ui.Image(band, "LineT", Placeholder.White(), new Color(0.55f, 0.95f, 1f, 1f)).rectTransform.Place(0, 0, 720, 2);
            Ui.Image(band, "LineB", Placeholder.White(), new Color(0.55f, 0.95f, 1f, 1f)).rectTransform.Place(0, 62, 720, 2);
            var name = Ui.Outline8(T(band, title, Ui.Big, '7', 0, 24, 220, 18, TextAlignmentOptions.MidlineRight));
            name.color = new Color(0.55f, 0.95f, 1f);
            var nrt = name.rectTransform;
            // 얼굴 112×112를 3배(336): 눈 줄(초상 y≈CutInEyeY)이 띠 가운데(30)에 오게
            const int S = 336;
            int faceY = 30 - CutInEyeY * 3;
            float inT = 0.16f, hold = 0.66f, outT = 0.18f;
            for (float t = 0f; t < inT + hold + outT; t += Time.unscaledDeltaTime)
            {
                float x;
                // 눈(초상 x≈85 → 3배 255)이 띠 가운데쯤(≈430)에 머물게: 얼굴 x 720 → 180, 머무는 동안 156까지 밀림, 그다음 왼쪽으로 빠짐
                if (t < inT) x = Mathf.Lerp(720f, 180f, 1f - Mathf.Pow(1f - t / inT, 3f));
                else if (t < inT + hold) x = 180f - 30f * (t - inT) / hold;
                else x = Mathf.Lerp(150f, -400f, Mathf.Pow((t - inT - hold) / outT, 2f));
                frt.Place(Mathf.RoundToInt(x), faceY, S, S);
                nrt.Place(Mathf.RoundToInt(x) - 150, 22, 140, 18);
                yield return null;
            }
            Destroy(band.gameObject);
        }

        /// <summary>컷인에서 눈 줄 높이(초상 112px 안, 위에서).</summary>
        public static int CutInEyeY = 60;

        RectTransform _fastMark;
        TextMeshProUGUI _fastText;

        /// <summary>빨리 감기 표시(게임 화면 오른쪽 위 ">> ×2").</summary>
        public void FastMark(float speed)
        {
            bool on = speed > 1.01f;
            if (_fastMark == null)
            {
                if (!on) return;
                _fastMark = Ui.Rect("Fast", _overlay).Place(80, 11, 72, 18);
                Ui.Panel(_fastMark, "Bg", dark: true).rectTransform.Place(0, 0, 72, 18);
                _fastText = T(_fastMark, "", Ui.Small, '7', 0, 3, 72, 12, TextAlignmentOptions.Midline);
            }
            _fastMark.gameObject.SetActive(on);
            if (on) _fastText.text = speed >= 2.5f ? ">> ×3" : speed >= 1.9f ? ">> ×2" : ">> ×1.5";
        }

        /// <summary>적이 노린 칸 공개(ui_slot/target).</summary>
        /// <summary>적이 노린 칸을 드러낸다: 칸 틀이 target으로 바뀌고 칸 위 가운데에 공격하는 적의 표식이 붙는다. 그 적의 머리 위 표식은 한 번 튄다.</summary>
        public void RevealTarget(int slot, bool on)
        {
            for (int i = 0; i < _target.Length; i++)
            {
                _target[i] = on && i == slot;
                var badge = _target[i] && _m != null ? FoeBadge(_m.CurIndex) : null;
                _slotMark[i].enabled = badge != null;
                if (badge != null) { _slotMark[i].sprite = badge; _slotMark[i].transform.SetAsLastSibling(); }
            }
            if (on && _m != null && _m.CurIndex < _foeBounceAt.Length) _foeBounceAt[_m.CurIndex] = Time.unscaledTime;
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

        public void ShowClash(Clash c) => ShowClash(c, null);

        /// <summary>throwers: 튕겨내기 경합에서 무리(돌)마다 던진 적 번호(무리 위에 그 적 표식).</summary>
        public void ShowClash(Clash c, int[] throwers) { _throwers = throwers; StartCoroutine(ShowClashCo(c)); }

        int[] _throwers;

        /// <summary>무리 사이 틈(UI_SPEC 15-3: 8px).</summary>
        int KeyX(Clash c, int j) => 44 * j + (c.GroupStart != null ? 8 * c.GroupOf(j) : 0);

        IEnumerator ShowClashCo(Clash c)
        {
            HideBanner();
            foreach (Transform t in _clash) Destroy(t.gameObject);
            _keys.Clear();
            _keyLetters.Clear();
            _keyPx.Clear();
            _clashKeys = c.Keys;
            _clashStones = c.GroupStart != null;
            int groups = c.GroupCount;
            int n = c.Keys.Length, kw = 44 * n - 4 + (_clashStones ? 8 * (groups - 1) : 0), pw = kw + 24;
            int px = 600 - pw / 2 - Layout.GameX, kx = 600 - kw / 2 - Layout.GameX;
            bool tall = _clashStones && groups > 1;
            int keyY = tall ? 40 : 26, barY = tall ? 86 : 72, ph = tall ? 102 : 88;
            _clashKeyY = keyY;
            _clashBaseX = kx;
            var panel = Ui.Rect("Panel", _clash).Place(px, 76, pw, ph);
            _clashPanel = panel;
            Ui.Panel(panel, "Bg", dark: true).rectTransform.Stretch();
            _clashTitle = Ui.Outline4(T(panel, _clashStones ? "튕겨내기! 경합" : "패링! 경합", Ui.Big, 'B', 12, 6, 120, 14));
            if (tall && _throwers != null)
                for (int g = 0; g < groups && g < _throwers.Length; g++)
                {
                    int g0 = c.GroupStart[g], g1 = g + 1 < groups ? c.GroupStart[g + 1] - 1 : n - 1;
                    int mid = (kx - px + KeyX(c, g0) + kx - px + KeyX(c, g1) + 40) / 2;
                    var badge = Ui.Image(panel, "Thrower", FoeBadge(_throwers[g]));
                    if (badge.sprite != null) Ui.PlaceSprite(badge, mid - 6, 24, 12, 12); else badge.enabled = false;
                }
            _timeText = T(panel, c.TimeLimit.ToString("0.0"), Ui.Small, '7', pw - 52, 7, 40, 12, TextAlignmentOptions.MidlineRight); // 처음부터 채움(검수 #16 T4)
            for (int j = 0; j < n; j++)
            {
                var img = Ui.Image(panel, "Key" + j, KeySprite(c.Keys[j], ""));
                _keyPx.Add(PixelSprite.Attach(img, kx - px + KeyX(c, j), keyY, 40, 40));
                img.enabled = false;
                _keys.Add(img);
                bool art = A.Sprite("ui_key/" + char.ToLowerInvariant(c.Keys[j])) != null;
                var letter = T(img.rectTransform, art ? "" : c.Keys[j].ToString(), Ui.Big, '7', 0, 13, 40, 14, TextAlignmentOptions.Midline);
                _keyLetters.Add(letter);
            }
            _focus = Ui.Image(panel, "Focus", A.Sprite("ui_key/focus") ?? Placeholder.Outline(40, 40, Palette.Accent));
            _focusPx = PixelSprite.Attach(_focus, kx - px, keyY, 40, 40);
            _focus.enabled = false;
            _timer = HpBar.Create(panel, "ui_timer_bar", "fill", kx - px, barY, kw, Palette.Accent);
            _timer.Set(1, 1, lag: false);
            _clash.gameObject.SetActive(true);

            int y0 = tall ? 64 : 96;
            for (int y = y0 - 20; y <= y0; y += 4) { panel.Place(px, y, pw, ph); yield return new WaitForSecondsRealtime(0.02f); }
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
            if (_clashStones && c.State != ClashState.Running)
            {
                int ok = 0; foreach (var g in c.GroupOk) if (g) ok++;
                int all = c.GroupOk.Length;
                _clashTitle.text = ok == 0 ? "경합 실패" : ok == all ? (all > 1 ? $"튕겨냄! ×{all}" : "튕겨냄!") : $"튕겨냄 {ok}/{all}";
                _clashTitle.color = ok == 0 ? Palette.Danger : Palette.Accent;
                _timeText.text = "";
            }
            else if (c.State == ClashState.Success) { _clashTitle.text = "패링 성공!"; _clashTitle.color = Palette.Accent; _timeText.text = ""; }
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
                UiFxAt("fx_key_hit", _clashPanel, _keyPx[index].X, _clashKeyY, 40, 40);
                return;
            }
            // 무리 경합이면 그 무리(돌) 키만 실패로, 다음 무리는 계속(06 6절)
            int end = _keys.Count;
            if (_clashStones && _clashGroupEnd != null) end = _clashGroupEnd(index);
            for (int j = index; j < end; j++) _keys[j].sprite = KeySprite(_clashKeys[j], "_fail");
            UiFxAt("fx_key_miss", _clashPanel, _keyPx[index].X, _clashKeyY, 40, 40);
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

        /// <summary>싸움 중 적 수가 바뀜(졸개 등장): 머리 위 막대를 처음 상태로.</summary>
        public void SyncFoes()
        {
            for (int i = 0; i < _foeFillW.Length; i++) { _foeFillW[i] = -1; _foeCg[i].alpha = 1f; }
            UpdateStats();
        }

        bool _clashStones;
        int _clashKeyY = 26;
        /// <summary>키 번호 → 그 무리 끝(연출이 넣음).</summary>
        public Func<int, int> _clashGroupEnd;

        // ── 슬로우모션 가장자리 띠(UI_SPEC 15-3: 게임 화면 안쪽 3단, 8px씩, α0.75/0.55/0.35, 두 단계로 나타남·사라짐) ──
        RectTransform _bands;
        readonly List<Image> _bandImgs = new List<Image>();

        public void SlowBands(bool on) => StartCoroutine(SlowBandsCo(on));

        IEnumerator SlowBandsCo(bool on)
        {
            if (_bands == null)
            {
                _bands = Ui.Rect("SlowBands", Root).Place(Layout.GameX, 0, 720, 420);
                float[] al = { 0.75f, 0.55f, 0.35f };
                for (int b = 0; b < 3; b++)
                {
                    int o = 8 * b;
                    foreach (var (x, y, w, h) in new[] { (o, o, 720 - 2 * o, 8), (o, 420 - o - 8, 720 - 2 * o, 8), (o, o + 8, 8, 420 - 2 * o - 16), (720 - o - 8, o + 8, 8, 420 - 2 * o - 16) })
                    {
                        var img = Ui.Image(_bands, "Band", Placeholder.White(), (Color)Palette.A('0', al[b]));
                        img.rectTransform.Place(x, y, w, h);
                        _bandImgs.Add(img);
                    }
                }
                _bands.gameObject.SetActive(false);
            }
            _bands.SetAsLastSibling();
            if (_clash != null) _clash.SetAsLastSibling();
            float[] steps = on ? new[] { 0.5f, 1f } : new[] { 0.5f, 0f };
            if (on) _bands.gameObject.SetActive(true);
            for (int i = 0; i < _bandImgs.Count; i++) _bandImgs[i].canvasRenderer.SetAlpha(on ? 0f : 1f);
            foreach (var k in steps)
            {
                foreach (var img in _bandImgs) img.canvasRenderer.SetAlpha(k);
                yield return new WaitForSecondsRealtime(0.05f);
            }
            if (!on) _bands.gameObject.SetActive(false);
        }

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
            _resLine1.text = !victory ? "리에트가 쓰러졌다..." : _m.Foes.Count > 1 ? "적을 모두 쓰러뜨렸다" : $"{EnemyName(_m.Enemy)}을 쓰러뜨렸다";
            _resLine2.text = ResultNote ?? (victory ? $"남은 HP {_m.HeroHp}/{_m.HeroMaxHp} · {_m.Turn}턴" : $"{_m.Turn}턴 버팀");
            if (_retryLabel != null) _retryLabel.text = RetryLabel ?? "다시하기";
            _result.gameObject.SetActive(true);
            _result.SetAsLastSibling();
        }
    }
}
