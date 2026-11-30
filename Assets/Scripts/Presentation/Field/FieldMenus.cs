using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 설정(세이브와 따로 저장: &lt;저장 폴더&gt;/settings.json). 음량 0~100, 화면(전체/창), 글자 속도(느리게·보통·빠르게).
    /// 캡처·검증(-cdNoSave)일 때는 읽지도 쓰지도 않는다.
    /// </summary>
    public static class GameSettings
    {
        [Serializable] sealed class Data { public int music = 100, sfx = 100, textSpeed = 1, battleSpeed = 1; public bool fullscreen = true, shake = true, guide = true; }

        public static int Music = 100, Sfx = 100, TextSpeed = 1;
        public static bool Fullscreen = true;
        /// <summary>화면 흔들림(전투의 맞음·경합, 접수 도장의 종이 튐). 끄면 모두 0, 번쩍임·숫자·소리는 그대로.</summary>
        public static bool Shake = true;
        /// <summary>필드 길 안내(UI_SPEC 14-1, G로 켜고 끔). 세이브가 아니라 설정 파일에 남는다.</summary>
        public static bool Guide = true;
        /// <summary>전투 배속 단계(0 = ×1, 1 = ×1.5, 2 = ×2, 11-27 "속도감"). 개시 뒤 연출에만, 경합·배치는 늘 ×1.</summary>
        public static int BattleSpeedStep = 1;
        public static float BattleSpeed => BattleSpeedStep <= 0 ? 1f : BattleSpeedStep >= 2 ? 2f : 1.5f;
        static bool _loaded;

        static string FilePath => Path.Combine(DebugAutomation.Arg("-cdSaveDir") ?? Application.persistentDataPath, "settings.json");

        /// <summary>대사 한 글자가 나오는 간격(초): 느리게 40ms / 보통 25ms / 빠르게 12ms(UI_SPEC 11-1).</summary>
        public static float CharDelay => TextSpeed <= 0 ? 0.040f : TextSpeed >= 2 ? 0.012f : 0.025f;

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            Fullscreen = Screen.fullScreen;
            try
            {
                if (SaveSystem.Enabled && File.Exists(FilePath))
                {
                    var d = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                    Music = Mathf.Clamp(d.music, 0, 100); Sfx = Mathf.Clamp(d.sfx, 0, 100); TextSpeed = Mathf.Clamp(d.textSpeed, 0, 2); Shake = d.shake; Guide = d.guide; BattleSpeedStep = Mathf.Clamp(d.battleSpeed, 0, 2);
                }
            }
            catch (Exception e) { Debug.LogWarning("[Settings] 불러오기 실패: " + e.Message); }
            ApplyAudio();
        }

        public static void Save()
        {
            if (!SaveSystem.Enabled) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonUtility.ToJson(new Data { music = Music, sfx = Sfx, textSpeed = TextSpeed, fullscreen = Fullscreen, shake = Shake, guide = Guide, battleSpeed = BattleSpeedStep }, true));
            }
            catch (Exception e) { Debug.LogWarning("[Settings] 저장 실패: " + e.Message); }
        }

        public static void ApplyAudio() => AudioManager.SetScales(Music / 100f, Sfx / 100f);

        /// <summary>화면 모드는 사용자가 설정 창에서 바꿀 때만 적용한다(실행 인자로 정한 창 크기를 건드리지 않게).</summary>
        public static void ApplyScreen()
        {
            if (Fullscreen) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }

    /// <summary>바를 누르거나 끌면 0~1 값, 휠은 ±1.</summary>
    public sealed class UiDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IScrollHandler
    {
        public Action<float> Changed;
        public Action<int> Wheel;

        void Report(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var p)) return;
            Changed?.Invoke(Mathf.Clamp01((p.x - rt.rect.xMin) / rt.rect.width));
        }

        public void OnPointerDown(PointerEventData e) => Report(e);
        public void OnDrag(PointerEventData e) => Report(e);
        public void OnScroll(PointerEventData e) { if (Mathf.Abs(e.scrollDelta.y) > 0.01f) Wheel?.Invoke(e.scrollDelta.y > 0 ? 1 : -1); }
    }

    /// <summary>
    /// 타이틀(UI_SPEC 11-5) · 설정 · 일시정지(11-6) · 확인창. 필드 화면 위에 뜬다. 좌표는 UI 960×540 절대 좌표.
    /// 메뉴는 마우스 또는 ↑↓ + Enter/Space. 무엇을 할지는 GameRoot가 한다(이어 하기·새로 시작·타이틀로).
    /// </summary>
    public sealed class FieldMenus : MonoBehaviour
    {
        RectTransform _root, _title, _pause, _settings, _confirm;
        FieldHud _hud;
        GameAssets A => GameAssets.Instance;

        public bool TitleOpen => _title != null && _title.gameObject.activeSelf;
        public bool PauseOpen => _pause != null && _pause.gameObject.activeSelf;
        public bool SettingsOpen => _settings != null && _settings.gameObject.activeSelf;
        bool ConfirmOpen => _confirm != null && _confirm.gameObject.activeSelf;
        public bool AnyOpen => TitleOpen || PauseOpen || SettingsOpen || ConfirmOpen;

        /// <summary>일시정지의 "덱 보기": 덱 화면을 열고, 닫히면 인자로 받은 함수를 불러 일시정지로 돌아온다.</summary>
        public Action<Action> DeckRequested;
        /// <summary>일시정지의 "소지품": 소지품 창을 열고, 닫히면 일시정지로 돌아온다.</summary>
        public Action<Action> ItemsRequested;
        /// <summary>일시정지의 "모른힐로 돌아가기"(숲에서만 보인다).</summary>
        public Action ReturnTown;
        /// <summary>일시정지의 "카드 시험장"(사용자 11-30): 시험장 창을 연다.</summary>
        public Action ArenaRequested;
        /// <summary>설정의 튜토리얼 [다시 보기]: 본 기록을 지운다. 지울 기록이 있는지는 CanResetTutorial.</summary>
        public Action TutorialReset;
        public Func<bool> CanResetTutorial;

        sealed class Menu
        {
            public readonly List<Button> Items = new List<Button>();
            public Image Pointer;
            public int Sel, PointerX;
        }
        Menu _titleMenu, _pauseMenu, _confirmMenu;
        TextMeshProUGUI _saveInfo, _pauseNote, _cfTitle, _cfBody;
        Action _cfOk, _cfNo;
        int _openFrame;

        public static FieldMenus Create(RectTransform root, FieldHud hud)
        {
            var m = root.gameObject.AddComponent<FieldMenus>();
            m._root = root; m._hud = hud;
            GameSettings.Load();
            return m;
        }

        // ───────────── 만들기 도구 ─────────────

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        RectTransform Dialog(Transform parent, string name, int x, int y, int w, int h)
        {
            var s = A.UiSprite("ui_dialog");
            var img = s != null ? Ui.Image(parent, name, s) : Ui.Panel(parent, name, dark: true);
            img.raycastTarget = true;
            return img.rectTransform.Place(x, y, w, h);
        }

        Button Btn(Transform p, string label, int x, int y, int w, int h, Action onClick, float size = Ui.Big)
        {
            var b = Ui.Button(p, "Btn", label, () => { AudioManager.SfxOr("sfx_menu_select", "sfx_ui_click", 0.7f); onClick(); }, "ui_button", size);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, w, h, sliced: true, canvasH: 20);
            var lab = b.transform.Find("Label");
            int th = size >= Ui.Big ? 14 : 12;
            if (lab != null) ((RectTransform)lab).Place(0, (h - th) / 2, w, th);
            return b;
        }

        /// <summary>세로 메뉴: 줄마다 버튼, 왼쪽에 고른 줄을 가리키는 손가락 아이콘.</summary>
        Menu BuildMenu(Transform parent, int x, int y0, int w, int pointerX, params (string label, Action act)[] items)
        {
            var m = new Menu { PointerX = pointerX };
            for (int i = 0; i < items.Length; i++)
            {
                int k = i;
                var b = Btn(parent, items[i].label, x, y0 + 34 * i, w, 28, items[i].act);
                var hover = b.gameObject.AddComponent<UiClick>();
                hover.Hover = on => { if (on && b.interactable && m.Sel != k) { m.Sel = k; AudioManager.SfxOr("sfx_menu_move", "sfx_ui_hover", 0.4f); } };
                m.Items.Add(b);
            }
            var ps = A.Icon("pointer");
            m.Pointer = Ui.Image(parent, "Pointer", ps);
            m.Pointer.enabled = ps != null;
            return m;
        }

        static void PlacePointer(Menu m)
        {
            if (m == null || m.Pointer == null || !m.Pointer.enabled || m.Sel < 0 || m.Sel >= m.Items.Count) return;
            var rt = m.Items[m.Sel].GetComponent<RectTransform>();
            Ui.PlaceSprite(m.Pointer, m.PointerX, Mathf.RoundToInt(-rt.anchoredPosition.y) + 6, 16, 16);
        }

        static void Move(Menu m, int dir)
        {
            int n = m.Items.Count;
            for (int k = 1; k <= n; k++)
            {
                int i = ((m.Sel + dir * k) % n + n) % n;
                if (m.Items[i].interactable && m.Items[i].gameObject.activeSelf) { if (i != m.Sel) AudioManager.SfxOr("sfx_menu_move", "sfx_ui_hover", 0.4f); m.Sel = i; return; }
            }
        }

        void SetLabel(Button b, string text, bool on)
        {
            b.interactable = on;
            var lab = b.transform.Find("Label");
            if (lab == null) return;
            var t = lab.GetComponent<TextMeshProUGUI>();
            t.text = text;
            t.color = Palette.K(on ? '7' : '4');
        }

        // ───────────── 타이틀(11-5) ─────────────

        void BuildTitle()
        {
            _title = Ui.Rect("Title", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            Ui.Image(_title, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.5f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            var logo = A.Sprite("ui_logo");
            if (logo != null) Ui.PlaceSprite(Ui.Image(_title, "Logo", logo), 320, 84, 320, 64);
            else Ui.Outline4(T(_title, "CARDIAN", Ui.Big, 'h', 320, 108, 320, 14, TextAlignmentOptions.Midline));
            string sub = StoryDb.Text("menu_title_sub", "");
            if (!string.IsNullOrEmpty(sub)) Ui.Outline4(T(_title, sub, Ui.Small, '6', 320, 156, 320, 12, TextAlignmentOptions.Midline));
            _saveInfo = Ui.Outline4(T(_title, "", Ui.Small, '6', 400, 266, 160, 12, TextAlignmentOptions.Midline));
            _titleMenu = BuildMenu(_title, 400, 296, 160, 380,
                (StoryDb.Text("menu_continue", "이어 하기"), () => { CloseTitle(); GameRoot.Instance.ResumeGame(); }),
                (StoryDb.Text("menu_new", "새로 시작"), () =>
                {
                    if (!SaveSystem.Exists) { CloseTitle(); GameRoot.Instance.StartNewGame(); return; }
                    Confirm(StoryDb.Text("menu_new_confirm_title", "새로 시작할까요?"), StoryDb.Text("menu_new_confirm_body", "지금 저장은 지워져요."), 'm',
                            StoryDb.Text("menu_new_confirm_yes", "새로 시작"), () => { CloseTitle(); GameRoot.Instance.StartNewGame(); });
                }),
                (StoryDb.Text("menu_settings", "설정"), OpenSettings),
                (StoryDb.Text("menu_quit", "끝내기"), () => Confirm(StoryDb.Text("menu_quit_confirm_title", "끝낼까요?"), StoryDb.Text("menu_quit_confirm_body", "진행은 자동 저장됐어요."), '5',
                                                                    StoryDb.Text("menu_quit_confirm_yes", "끝내기"), () => Application.Quit())));
            Ui.Outline4(T(_title, "v" + Application.version, Ui.Tiny, '5', 880, 524, 72, 10, TextAlignmentOptions.MidlineRight));
            _title.gameObject.SetActive(false);
        }

        /// <summary>타이틀을 띄운다. saveInfo = "1장 출근 · 모른힐" 같은 저장 정보(저장이 없으면 null).</summary>
        public void OpenTitle(string saveInfo)
        {
            if (_title == null) BuildTitle();
            bool has = SaveSystem.Exists;
            _saveInfo.text = has ? saveInfo ?? "" : "";
            SetLabel(_titleMenu.Items[0], StoryDb.Text("menu_continue", "이어 하기"), has);
            _titleMenu.Sel = has ? 0 : 1; // 저장이 없으면 처음 고른 줄 = 새로 시작
            _title.gameObject.SetActive(true);
            _title.SetAsLastSibling();
            _openFrame = Time.frameCount;
            if (A.Audio("bgm_title") != null) AudioManager.Music("bgm_title", 0.45f);
        }

        void CloseTitle() { if (_title != null) _title.gameObject.SetActive(false); }

        // ───────────── 확인창 ─────────────

        void BuildConfirm()
        {
            _confirm = Ui.Rect("Confirm", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            Ui.Image(_confirm, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.6f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            Dialog(_confirm, "Box", 330, 210, 300, 120);
            _cfTitle = T(_confirm, "", Ui.Big, '7', 330, 224, 300, 14, TextAlignmentOptions.Midline);
            _cfBody = T(_confirm, "", Ui.Small, 'm', 330, 248, 300, 12, TextAlignmentOptions.Midline);
            _confirmMenu = new Menu();
            _confirmMenu.Items.Add(Btn(_confirm, "확인", 344, 278, 132, 26, () => { var ok = _cfOk; CloseConfirm(); ok?.Invoke(); }));
            _confirmMenu.Items.Add(Btn(_confirm, StoryDb.Text("menu_cancel", "취소"), 484, 278, 132, 26, () => { var no = _cfNo; CloseConfirm(); no?.Invoke(); }));
            _confirm.gameObject.SetActive(false);
        }

        /// <summary>예/아니오 확인창(3장 마지막 방 앞 등). 기본 선택 = 아니오.</summary>
        public void Ask(string title, string body, string okLabel, string noLabel, Action onOk, Action onNo = null)
        {
            Confirm(title, body, '7', okLabel, onOk);
            if (noLabel != null) SetLabel(_confirmMenu.Items[1], noLabel, true);
            _cfNo = onNo;
        }

        void Confirm(string title, string body, char bodyColor, string okLabel, Action onOk)
        {
            if (_confirm == null) BuildConfirm();
            _cfTitle.text = title; _cfBody.text = body; _cfBody.color = Palette.K(bodyColor);
            SetLabel(_confirmMenu.Items[0], okLabel, true);
            _cfOk = onOk;
            _cfNo = null;
            _confirmMenu.Sel = 1; // 기본 선택 = 취소
            _confirm.gameObject.SetActive(true);
            _confirm.SetAsLastSibling();
            _openFrame = Time.frameCount;
        }

        /// <summary>캡처용: "새로 시작" 확인창.</summary>
        public void DebugNewGameConfirm() => Confirm(StoryDb.Text("menu_new_confirm_title", "새로 시작할까요?"), StoryDb.Text("menu_new_confirm_body", "지금 저장은 지워져요."), 'm', StoryDb.Text("menu_new_confirm_yes", "새로 시작"), null);

        void CloseConfirm() { _confirm.gameObject.SetActive(false); _openFrame = Time.frameCount; }

        // ───────────── 설정(UI_SPEC 13-3) ─────────────

        readonly RectTransform[] _volFill = new RectTransform[2], _volKnob = new RectTransform[2];
        readonly TextMeshProUGUI[] _volNum = new TextMeshProUGUI[2];
        readonly Button[] _screenBtn = new Button[2], _speedBtn = new Button[3], _shakeBtn = new Button[2], _battleBtn = new Button[3];
        Button _tutorialBtn;
        TextMeshProUGUI _tutorialNote;
        bool _tutorialQueued;
        static readonly int[] RowY = { 147, 177, 211, 245, 279, 313, 347 };

        void BuildSettings()
        {
            _settings = Ui.Rect("Settings", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            Ui.Image(_settings, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.6f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            Dialog(_settings, "Box", 300, 101, 360, 338);
            T(_settings, StoryDb.Text("menu_settings", "설정"), Ui.Big, '7', 300, 115, 360, 14, TextAlignmentOptions.Midline);
            string[] names = { "배경음", "효과음", "화면", "글자 속도", "화면 흔들림", "튜토리얼", "전투 속도" };
            for (int i = 0; i < names.Length; i++) T(_settings, names[i], Ui.Small, '5', 324, RowY[i], 80, 12);
            var frame = A.UiSprite("ui_timer_bar", "ui_timer_bar/frame");
            var fill = A.Sprite("ui_timer_bar/fill");
            var knob = A.Sprite("ui_knob");
            for (int i = 0; i < 2; i++)
            {
                int k = i, y = RowY[i];
                var bar = frame != null ? Ui.Image(_settings, "Bar", frame) : Ui.Image(_settings, "Bar", Placeholder.White(), (Color)Palette.K('0'));
                bar.raycastTarget = true;
                bar.rectTransform.Place(420, y + 1, 180, 10);
                _volFill[i] = (fill != null ? Ui.Image(bar.rectTransform, "Fill", fill) : Ui.Image(bar.rectTransform, "Fill", Placeholder.White(), (Color)Palette.Accent)).rectTransform;
                _volFill[i].GetComponent<Image>().type = Image.Type.Simple;
                var kimg = knob != null ? Ui.Image(_settings, "Knob", knob) : Ui.Image(_settings, "Knob", Placeholder.White(), (Color)Palette.K('7'));
                _volKnob[i] = kimg.rectTransform;
                _volNum[i] = T(_settings, "", Ui.Small, '7', 608, y, 30, 12, TextAlignmentOptions.MidlineRight);
                var drag = bar.gameObject.AddComponent<UiDrag>();
                drag.Changed = v => SetVolume(k, Mathf.RoundToInt(v * 100f));
                drag.Wheel = d => SetVolume(k, (k == 0 ? GameSettings.Music : GameSettings.Sfx) + 5 * d); // 휠로 5씩
            }
            _screenBtn[0] = Btn(_settings, "전체 화면", 420, RowY[2] - 5, 88, 22, () => SetScreen(true), Ui.Small);
            _screenBtn[1] = Btn(_settings, "창", 512, RowY[2] - 5, 88, 22, () => SetScreen(false), Ui.Small);
            _speedBtn[0] = Btn(_settings, "느리게", 420, RowY[3] - 5, 56, 22, () => SetSpeed(0), Ui.Small);
            _speedBtn[1] = Btn(_settings, "보통", 480, RowY[3] - 5, 56, 22, () => SetSpeed(1), Ui.Small);
            _speedBtn[2] = Btn(_settings, "빠르게", 540, RowY[3] - 5, 60, 22, () => SetSpeed(2), Ui.Small);
            _shakeBtn[0] = Btn(_settings, "켜기", 420, RowY[4] - 5, 88, 22, () => SetShake(true), Ui.Small);
            _shakeBtn[1] = Btn(_settings, "끄기", 512, RowY[4] - 5, 88, 22, () => SetShake(false), Ui.Small);
            _tutorialBtn = Btn(_settings, "다시 보기", 420, RowY[5] - 5, 88, 22, () => { TutorialReset?.Invoke(); _tutorialQueued = true; RefreshSettings(); }, Ui.Small);
            _tutorialNote = T(_settings, "다음 전투부터 다시 나와요", Ui.Tiny, 'w', 512, RowY[5] + 1, 128, 10);
            _battleBtn[0] = Btn(_settings, "×1", 420, RowY[6] - 5, 56, 22, () => SetBattleSpeed(0), Ui.Small);
            _battleBtn[1] = Btn(_settings, "×1.5", 480, RowY[6] - 5, 56, 22, () => SetBattleSpeed(1), Ui.Small);
            _battleBtn[2] = Btn(_settings, "×2", 540, RowY[6] - 5, 60, 22, () => SetBattleSpeed(2), Ui.Small);
            T(_settings, "전투 중 Space·우클릭을 누르고 있으면 더 빨라져요", Ui.Tiny, 'w', 324, RowY[6] + 18, 300, 10);
            Ui.Image(_settings, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(316, 391, 328, 1);
            Btn(_settings, "닫기", 430, 403, 100, 26, CloseSettings);
            _settings.gameObject.SetActive(false);
        }

        void SetVolume(int which, int value)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (which == 0) GameSettings.Music = value; else GameSettings.Sfx = value;
            GameSettings.ApplyAudio();
            GameSettings.Save();
            if (which == 1) AudioManager.Sfx("sfx_ui_click", 0.6f); // 효과음 크기를 들어 보게
            RefreshSettings();
        }

        void SetScreen(bool full)
        {
            GameSettings.Fullscreen = full;
            GameSettings.ApplyScreen();
            GameSettings.Save();
            RefreshSettings();
        }

        void SetSpeed(int s) { GameSettings.TextSpeed = s; GameSettings.Save(); RefreshSettings(); }

        void SetShake(bool on) { GameSettings.Shake = on; GameSettings.Save(); RefreshSettings(); }

        void SetBattleSpeed(int s) { GameSettings.BattleSpeedStep = s; GameSettings.Save(); RefreshSettings(); }

        void RefreshSettings()
        {
            var hover = A.UiSprite("ui_button", "ui_button/hover");
            var normal = A.UiSprite("ui_button", "ui_button/normal", "ui_button");
            for (int i = 0; i < 2; i++)
            {
                int v = i == 0 ? GameSettings.Music : GameSettings.Sfx;
                _volFill[i].Place(2, 2, Mathf.RoundToInt(176f * v / 100f), 6);
                // 손잡이: 바 x + 2 + round(176 × 값/100) − 6, 줄 y − 2 (12×16)
                Ui.PlaceSprite(_volKnob[i].GetComponent<Image>(), 420 + 2 + Mathf.RoundToInt(176f * v / 100f) - 6, RowY[i] - 2, 12, 16);
                _volNum[i].text = v.ToString();
            }
            // 튜토리얼: 누른 뒤(또는 지울 기록이 없으면) 꺼짐
            bool can = !_tutorialQueued && (CanResetTutorial == null || CanResetTutorial());
            SetLabel(_tutorialBtn, "다시 보기", can);
            _tutorialNote.gameObject.SetActive(_tutorialQueued);
            if (hover == null) return;
            _screenBtn[0].GetComponent<Image>().sprite = GameSettings.Fullscreen ? hover : normal;
            _screenBtn[1].GetComponent<Image>().sprite = GameSettings.Fullscreen ? normal : hover;
            for (int i = 0; i < 3; i++) _speedBtn[i].GetComponent<Image>().sprite = GameSettings.TextSpeed == i ? hover : normal;
            _shakeBtn[0].GetComponent<Image>().sprite = GameSettings.Shake ? hover : normal;
            _shakeBtn[1].GetComponent<Image>().sprite = GameSettings.Shake ? normal : hover;
            for (int i = 0; i < 3; i++) _battleBtn[i].GetComponent<Image>().sprite = GameSettings.BattleSpeedStep == i ? hover : normal;
        }

        public void OpenSettings()
        {
            if (_settings == null) BuildSettings();
            _tutorialQueued = false;
            _settings.gameObject.SetActive(true);
            _settings.SetAsLastSibling();
            _openFrame = Time.frameCount;
            RefreshSettings();
        }

        void CloseSettings() { _settings.gameObject.SetActive(false); _openFrame = Time.frameCount; }

        // ───────────── 일시정지(11-6, 13-1에서 5줄로) ─────────────

        string _pauseNoteText;
        bool _pauseCanReturn;

        /// <summary>줄: 계속 / 가방·덱 / 설정 / 카드 시험장 / (숲에서만) 모른힐로 돌아가기 / 타이틀로. 창 높이는 줄 수에 맞춘다(5줄 = 258).</summary>
        void BuildPause(bool canReturn)
        {
            if (_pause != null) Destroy(_pause.gameObject);
            _pause = Ui.Rect("Pause", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            var items = new List<(string, Action)>
            {
                (StoryDb.Text("menu_resume", "계속"), ClosePause),
                (StoryDb.Text("menu_bag_deck", "가방·덱"), () => { HidePause(); DeckRequested?.Invoke(() => OpenPause(_pauseNoteText, _pauseCanReturn)); }), // 16-5: 덱 보기 + 소지품 → 한 줄(마지막 탭)
                (StoryDb.Text("menu_settings", "설정"), OpenSettings),
                (StoryDb.Text("menu_test_arena", "카드 시험장"), () => { HidePause(); _openFrame = Time.frameCount; ArenaRequested?.Invoke(); }), // 사용자 11-30: 게임 안 카드 시험
            };
            if (canReturn)
                items.Add((StoryDb.Text("menu_return_town", "모른힐로 돌아가기"), () => Confirm(StoryDb.Text("menu_return_town_confirm_title", "모른힐로 돌아갈까요?"),
                    StoryDb.Text("menu_return_town_confirm_body", "의뢰 진행은 그대로 남아요."), '5', StoryDb.Text("menu_return_town_confirm_yes", "돌아가기"), () => { ClosePause(); ReturnTown?.Invoke(); })));
            items.Add((StoryDb.Text("menu_to_title", "타이틀로"), () => Confirm(StoryDb.Text("menu_to_title_confirm_title", "타이틀로 갈까요?"),
                StoryDb.Text("menu_to_title_confirm_body", "진행은 자동 저장됐어요."), '5', StoryDb.Text("menu_to_title_confirm_yes", "타이틀로"), () => { ClosePause(); GameRoot.Instance.GoToTitle(); })));
            int n = items.Count, wy = 226 - 17 * n; // 16-5: 줄 수에 따라 화면 세로 가운데
            Dialog(_pause, "Box", 380, wy, 200, 88 + 34 * n);
            T(_pause, StoryDb.Text("menu_pause_title", "일시정지"), Ui.Big, '7', 380, wy + 14, 200, 14, TextAlignmentOptions.Midline);
            _pauseMenu = BuildMenu(_pause, 406, wy + 42, 148, 386, items.ToArray());
            _pauseNote = T(_pause, "", Ui.Tiny, '5', 380, wy + 54 + 34 * n, 200, 10, TextAlignmentOptions.Midline);
            _pause.gameObject.SetActive(false);
        }

        /// <summary>일시정지를 연다. note = 아래 안내 줄("자동 저장됨 · 1장 출근"), canReturn = "모른힐로 돌아가기"를 보일지(숲).</summary>
        public void OpenPause(string note, bool canReturn = false)
        {
            if (_pause == null || canReturn != _pauseCanReturn) BuildPause(canReturn);
            _pauseNoteText = note ?? ""; _pauseCanReturn = canReturn;
            _pauseNote.text = _pauseNoteText;
            _pauseMenu.Sel = 0;
            _hud.SetDim(true); // 11-0 딤: HUD는 밝게
            _pause.gameObject.SetActive(true);
            _pause.SetAsLastSibling();
            _openFrame = Time.frameCount;
            AudioManager.SfxOr("sfx_pause_open", "sfx_menu_open", 0.7f);
        }

        void HidePause() { _pause.gameObject.SetActive(false); _hud.SetDim(false); }

        public void ClosePause()
        {
            if (!PauseOpen) return;
            HidePause();
            _openFrame = Time.frameCount;
            AudioManager.SfxOr("sfx_pause_close", "sfx_menu_close", 0.7f);
        }

        // ───────────── 입력 ─────────────

        void Update()
        {
            Menu m = ConfirmOpen ? _confirmMenu : SettingsOpen ? null : TitleOpen ? _titleMenu : PauseOpen ? _pauseMenu : null;
            PlacePointer(TitleOpen ? _titleMenu : null);
            PlacePointer(PauseOpen ? _pauseMenu : null);
            if (!AnyOpen || Time.frameCount == _openFrame) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (ConfirmOpen) CloseConfirm();
                else if (SettingsOpen) CloseSettings();
                else if (PauseOpen) ClosePause();
                return;
            }
            if (m == null) return;
            bool horizontal = m == _confirmMenu;
            if (horizontal ? kb.leftArrowKey.wasPressedThisFrame : kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Move(m, -1);
            else if (horizontal ? kb.rightArrowKey.wasPressedThisFrame : kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Move(m, +1);
            else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                var b = m.Items[Mathf.Clamp(m.Sel, 0, m.Items.Count - 1)];
                if (b.interactable) b.onClick.Invoke();
            }
            // 고른 줄(버튼)은 hover 그림으로(UI_SPEC 11-5·11-6, 검수 #13 Q3)
            {
                var hover = A.UiSprite("ui_button", "ui_button/hover");
                var normal = A.UiSprite("ui_button", "ui_button/normal", "ui_button");
                if (hover != null) for (int i = 0; i < m.Items.Count; i++) m.Items[i].GetComponent<Image>().sprite = i == m.Sel ? hover : normal;
            }
        }
    }
}
