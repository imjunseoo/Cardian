using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    public enum BannerKind { Area, Accept, Progress, Item, Done, Reward, Plain }

    /// <summary>
    /// 필드 화면 정보(UI_SPEC 11-3·11-4): 왼쪽 위 HUD 한 덩어리(초상·이름·HP·은화·빈 패), 오른쪽 위 의뢰 한 줄,
    /// 화면 위 알림 배너(차례로), 의뢰서(양피지 + 접수 도장). 좌표는 UI 960×540, 왼쪽 위 원점.
    /// </summary>
    public sealed class FieldHud : MonoBehaviour
    {
        RectTransform _root;
        GameAssets A => GameAssets.Instance;

        // HUD
        TextMeshProUGUI _hp, _silver, _blank, _questText, _hint;
        HpBar _bar;
        Image _blankIcon;
        Image _mini;
        AnimSet _miniSet;
        bool _hintWanted, _modal;
        RectTransform _questPanel;
        Image _questIcon;
        RectTransform _hudPanel;
        bool _covered;
        /// <summary>의뢰 줄을 눌렀다: 그 의뢰를 따라간다(Ch1.TrackMain · TrackTorben · TrackMina).</summary>
        public Action<string> TrackRequested;
        Image _trackMark;
        readonly string[] _sideKey = new string[2];
        readonly RectTransform[] _sidePanel = new RectTransform[2];
        readonly bool[] _sideOn = new bool[2];

        /// <summary>화면을 덮는 창(덱 인벤토리)이 떠 있는 동안 HUD·의뢰 줄을 숨긴다(UI 검수 #9 L1: 패널 바깥으로 비쳐 보임).</summary>
        public void SetCovered(bool on)
        {
            if (_covered == on) return;
            _covered = on;
            _hudPanel.gameObject.SetActive(!on);
            _questPanel.gameObject.SetActive(!on && !_questHidden && _questWanted);
            for (int i = 0; i < _sidePanel.Length; i++) _sidePanel[i].gameObject.SetActive(!on && !_questHidden && _sideOn[i]);
        }

        bool _questHidden;

        /// <summary>가게·대장간 창이 떠 있는 동안 의뢰 줄(12-5)만 숨긴다 — HUD는 밝게 둔다(UI 검수 #18 W1).</summary>
        public void SetQuestHidden(bool on)
        {
            if (_questHidden == on) return;
            _questHidden = on;
            _questPanel.gameObject.SetActive(!on && !_covered && _questWanted);
            for (int i = 0; i < _sidePanel.Length; i++) _sidePanel[i].gameObject.SetActive(!on && !_covered && _sideOn[i]);
        }
        bool _questWanted;
        readonly TextMeshProUGUI[] _sideText = new TextMeshProUGUI[2];
        int _lastSilver = -1;

        // 배너
        readonly Queue<(string text, BannerKind kind)> _banners = new Queue<(string, BannerKind)>();
        bool _bannerBusy, _bannerHold;

        /// <summary>창(가게·덱)이나 꾸미기가 떠 있는 동안 배너를 보류한다: 떠 있던 것은 바로 지우고, 기다리던 것은 닫힌 뒤에 띄운다(UI 검수 #11 N1).</summary>
        public void SetBannerHold(bool on) => _bannerHold = on;

        // 의뢰서
        RectTransform _sheet, _paper, _stamp;
        Image _dim;
        TextMeshProUGUI _shArea, _shTitle, _shReward, _shFrom;
        readonly TextMeshProUGUI[] _shBody = new TextMeshProUGUI[3];
        Button _btnA, _btnB, _btnOk;
        TextMeshProUGUI _btnALabel, _btnBLabel;
        Action _onAccept;
        // 게시판 목록(2장 06 16-2, 사용자 11-27 "곁가지 의뢰 고르는 화면"): 같은 종이 자리에 줄 목록. 줄을 누르면 그 의뢰서, 의뢰서를 닫으면 목록으로.
        RectTransform _board;
        readonly List<GameObject> _boardRows = new List<GameObject>();
        Action _sheetBack;
        public bool SheetOpen => _sheet != null && _sheet.gameObject.activeSelf;
        public bool CardOpen { get; private set; }

        /// <summary>장 끝 카드: 화면이 0.8초에 어두워지고 두 줄이 차례로 뜬다. 좌클릭·Space(또는 auto초 뒤)에 0.6초로 걷힌다.</summary>
        public void EndCard(string line1, string line2, float auto = 0f) => StartCoroutine(EndCardCo(line1, line2, auto));

        IEnumerator EndCardCo(string line1, string line2, float auto)
        {
            CardOpen = true;
            var rt = Ui.Rect("EndCard", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            rt.SetAsLastSibling();
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            Ui.Image(rt, "Black", Placeholder.White(), (Color)Palette.K('0'), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            var a = T(rt, line1, Ui.Big, '7', 0, 244, Layout.UiW, 16, TextAlignmentOptions.Midline);
            var b = T(rt, line2, Ui.Big, 'h', 0, 276, Layout.UiW, 16, TextAlignmentOptions.Midline);
            b.alpha = 0f;
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime) { cg.alpha = t / 0.8f; yield return null; }
            cg.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.2f);
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { b.alpha = t / 0.6f; yield return null; }
            b.alpha = 1f;
            float waited = 0f;
            while (true)
            {
                waited += Time.unscaledDeltaTime;
                var kb = UnityEngine.InputSystem.Keyboard.current; var ms = UnityEngine.InputSystem.Mouse.current;
                if (waited > 0.5f && ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (ms != null && ms.leftButton.wasPressedThisFrame))) break;
                if (auto > 0f && waited > 2.5f) break;
                yield return null;
            }
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { cg.alpha = 1f - t / 0.6f; yield return null; }
            Destroy(rt.gameObject);
            CardOpen = false;
        }

        /// <summary>모달 딤(11-0): 필드 위·HUD 아래. 가게 창처럼 HUD가 밝게 남아야 하는 창이 켜고 끈다.</summary>
        public void SetDim(bool on) => _dim.gameObject.SetActive(on);

        /// <summary>꿈 글의 알파 계단(UI_SPEC v2.2: Linear 섞임이라 낮은 값부터 — 0.1 → 0.4 → 1).</summary>
        static readonly float[] DreamStep = { 0f, 0.1f, 0.4f, 1f };

        static bool AdvancePressed()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current; var ms = UnityEngine.InputSystem.Mouse.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) || (ms != null && ms.leftButton.wasPressedThisFrame);
        }

        /// <summary>
        /// 꿈 장면(UI_SPEC 12-6): 검은 바탕. 글은 가운데, 줄 간격 24, 한 화면 6줄까지(글 묶음 단위로 화면을 나눈다).
        /// 한 줄씩 알파 0.33 → 0.66 → 1(200ms씩, 계단식), 다음 줄까지 1.2초. 서술은 연보라, 따옴표로 시작하는 목소리는 얼음빛.
        /// 좌클릭·Space: 나오는 중이면 그 화면 줄을 모두 바로 보이고, 다 나왔으면 다음 화면. blocks = 글 묶음(대본 id 하나 = 1~3줄).
        /// </summary>
        public void Dream(List<string[]> blocks, float auto, Action done) => StartCoroutine(DreamCo(blocks, auto, done));

        IEnumerator DreamCo(List<string[]> blocks, float auto, Action done)
        {
            CardOpen = true;
            var rt = Ui.Rect("Dream", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            rt.SetAsLastSibling();
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            Ui.Image(rt, "Black", Placeholder.White(), (Color)Palette.K('0'), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            var hint = T(rt, "클릭·Space", Ui.Tiny, '4', 400, 470, 160, 10, TextAlignmentOptions.Midline);
            var nextSprite = A.Icon("next");
            var next = Ui.Image(rt, "Next", nextSprite);
            next.enabled = false;
            hint.alpha = 0f;

            // 화면 나누기: 글 묶음을 차례로 담다가 6줄을 넘으면 다음 화면
            var screens = new List<List<string>>();
            foreach (var b in blocks)
            {
                if (b == null || b.Length == 0) continue;
                if (screens.Count == 0 || screens[screens.Count - 1].Count + b.Length > 6) screens.Add(new List<string>());
                screens[screens.Count - 1].AddRange(b);
            }
            float gap = auto > 0f ? Mathf.Min(1.2f, auto) : 1.2f;
            yield return new WaitForSecondsRealtime(0.6f);
            foreach (var lines in screens)
            {
                int n = lines.Count, y0 = 270 - n * 12;
                var texts = new TextMeshProUGUI[n];
                for (int i = 0; i < n; i++)
                {
                    bool voice = lines[i].StartsWith("\"", StringComparison.Ordinal) || lines[i].StartsWith("“", StringComparison.Ordinal);
                    texts[i] = T(rt, lines[i], Ui.Big, voice ? 'C' : '6', 160, y0 + 24 * i, 640, 16, TextAlignmentOptions.Midline);
                    texts[i].alpha = 0f;
                }
                bool skip = false;
                for (int i = 0; i < n && !skip; i++)
                {
                    for (int step = 1; step <= 3 && !skip; step++) // 알파 계단: 0.1 → 0.4 → 1
                    {
                        texts[i].alpha = DreamStep[step];
                        for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime) { if (AdvancePressed()) { skip = true; break; } yield return null; }
                    }
                    if (i < n - 1) for (float t = 0f; t < gap && !skip; t += Time.unscaledDeltaTime) { if (AdvancePressed()) skip = true; else yield return null; }
                }
                foreach (var t in texts) t.alpha = 1f;
                yield return null; // 줄을 다 보이게 한 그 클릭이 바로 다음 화면으로 넘기지 않게
                hint.alpha = 1f;
                next.enabled = nextSprite != null;
                float waited = 0f;
                while (true)
                {
                    waited += Time.unscaledDeltaTime;
                    if (next.enabled) Ui.PlaceSprite(next, 472, 484 + ((int)(Time.unscaledTime / 0.3f) % 2 == 0 ? 0 : 2), 16, 16);
                    if (waited > 0.2f && AdvancePressed()) break;
                    if (auto > 0f && waited > Mathf.Max(auto, 0.6f)) break;
                    yield return null;
                }
                hint.alpha = 0f;
                next.enabled = false;
                for (int step = 2; step >= 0; step--) // 300ms에 지움(계단식)
                {
                    foreach (var t in texts) t.alpha = DreamStep[step];
                    yield return new WaitForSecondsRealtime(0.1f);
                }
                foreach (var t in texts) Destroy(t.gameObject);
            }
            yield return new WaitForSecondsRealtime(0.4f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { cg.alpha = 1f - t; yield return null; }
            Destroy(rt.gameObject);
            CardOpen = false;
            done?.Invoke();
        }

        public static FieldHud Create(RectTransform root)
        {
            var h = root.gameObject.AddComponent<FieldHud>();
            h._root = root;
            h.Build();
            return h;
        }

        Image Sliced(Transform parent, string name, string art, bool darkFallback = true)
        {
            var s = A.UiSprite(art);
            return s != null ? Ui.Image(parent, name, s) : Ui.Panel(parent, name, dark: darkFallback);
        }

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft, bool shadow = false)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            if (shadow) t.WithShadow();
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

        void Build()
        {
            // 모달 딤: 필드 위 · HUD 아래(11-0). 의뢰서가 열릴 때만 켠다.
            _dim = Ui.Image(_root, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true);
            _dim.rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            _dim.gameObject.SetActive(false);

            // ── HUD(11-3): 패널 (6,6,176,56). 자식 좌표 = 화면 좌표 − (6,6)
            var hud = Ui.Panel(_root, "Hud", dark: true).rectTransform.Place(6, 6, 176, 56);
            _hudPanel = hud;
            Ui.Panel(hud, "MiniFrame").rectTransform.Place(4, 4, 44, 44);
            // UI 검수 #8 K3·K4: 초상의 (60,46)부터 40×40만 보이게, 가장자리가 번지지 않게 스텐실 마스크, 깜빡임 없는 고정 프레임
            var clipImg = Ui.Image(hud, "MiniClip", Placeholder.White());
            var clip = clipImg.rectTransform.Place(6, 6, 40, 40);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var bg = A.Sprite("ui_portrait_bg");
            if (bg != null) PixelSprite.Attach(Ui.Image(clip, "Bg", bg), -60, -46, 112, 112);
            _miniSet = A.Anim("portrait_heroine");
            if (_miniSet != null)
            {
                _mini = Ui.Image(clip, "Face", MiniFrame("neutral"));
                PixelSprite.Attach(_mini, -60, -46, 112, 112);
            }
            T(hud, "리에트", Ui.Big, '7', 52, 4, 64, 14);
            _hp = T(hud, "", Ui.Small, '7', 118, 5, 52, 12, TextAlignmentOptions.MidlineRight);
            _bar = HpBar.Create(hud, "ui_hp_bar", "fill", 52, 22, 118, Palette.Danger);
            Icon(hud, "coin", 52, 34);
            _silver = T(hud, "", Ui.Small, '7', 70, 36, 40, 12);
            _blankIcon = Icon(hud, "blank", 112, 34);
            _blank = T(hud, "", Ui.Small, '7', 130, 36, 36, 12);

            // 오른쪽 위 의뢰 한 줄: 패널 (954 − W, 6, W, 24)
            _questPanel = Ui.Panel(_root, "QuestLine", dark: true).rectTransform;
            _questIcon = Icon(_questPanel, "quest", 6, 4);
            _questText = T(_questPanel, "", Ui.Small, '7', 26, 6, 200, 12);
            _questPanel.gameObject.SetActive(false);
            _questPanel.GetComponent<Image>().raycastTarget = true;
            _questPanel.gameObject.AddComponent<UiClick>().Left = () => TrackRequested?.Invoke(Ch1.TrackMain);
            var tm = A.Icon("pointer");
            _trackMark = Ui.Image(_root, "TrackMark", tm);   // 따라가는 의뢰 줄 왼쪽의 손가락 표시
            _trackMark.enabled = false;
            for (int i = 0; i < _sidePanel.Length; i++) // 곁가지 의뢰 줄(본 의뢰 줄 아래)
            {
                int k = i;
                _sidePanel[i] = Ui.Panel(_root, "SideLine" + i, dark: true, raycast: true).rectTransform;
                _sidePanel[i].gameObject.AddComponent<UiClick>().Left = () => { if (_sideKey[k] != null) TrackRequested?.Invoke(_sideKey[k]); };
                var si = Icon(_sidePanel[i], "side", 4, 2);
                if (!si.enabled) { si.sprite = A.Icon("quest"); si.enabled = si.sprite != null; if (si.enabled) Ui.PlaceSprite(si, 4, 2, 16, 16); }
                _sideText[i] = T(_sidePanel[i], "", Ui.Small, '6', 22, 4, 200, 12);
                _sidePanel[i].gameObject.SetActive(false);
            }

            _hint = T(_root, "우클릭: 이동 · 좌클릭: 말 걸기·조사 · Tab: 덱 · 휠: 확대", Ui.Tiny, '6', 8, 524, 600, 10);
            Ui.Outline4(_hint);

            BuildSheet();
        }

        // ───────────────────────── HUD ─────────────────────────

        Sprite MiniFrame(string tag)
        {
            var c = _miniSet?.Get(tag);
            return c != null && c.frames != null && c.frames.Length > 0 ? c.frames[0] : _miniSet?.defaultSprite;
        }

        /// <summary>대화·의뢰서·덱 화면이 떠 있는 동안에는 조작 안내 줄을 숨긴다(UI 검수 #8 K5).</summary>
        /// <summary>지금 보이는 지도(필드가 알려 줌). 진행 상태의 지도와 다를 수 있다(캡처용 지도 바꾸기 등).</summary>
        public string ViewMap;

        /// <summary>2장 목표 줄 기본 문구(대본 06 3절 표 — 데이터에 아직 없으면).</summary>
        static string Ch2Fallback(string id) => id switch
        {
            "ch2_goal_guruk" => "광장의 구룩 만나기",
            "ch2_goal_home" => "집에 가서 쉬기",
            "ch2_goal_board" => "게시판 확인하기",
            "ch2_goal_board_moa" => "모아에게 의뢰서 내밀기",
            "ch2_goal_trace" => "나무꾼의 흔적 {n}/2",
            "ch2_goal_colonnade" => "옛 회랑으로",
            "ch2_goal_hut" => "벌목지 오두막으로",
            "ch2_goal_report" => "길드에 보고하기",
            _ => id,
        };

        public void SetModal(bool on)
        {
            if (_modal == on) return;
            _modal = on;
            _hint.gameObject.SetActive(_hintWanted && !_modal);
        }

        public void Refresh(GameState s)
        {
            _hp.text = $"{s.Hp}/{s.MaxHp}";
            bool low = s.Hp <= s.MaxHp * 0.3f;
            _hp.color = Palette.K(low ? 'm' : '7');
            _bar.Set(s.Hp, s.MaxHp);
            if (_mini != null) _mini.sprite = MiniFrame(low ? "hurt" : "neutral");
            if (_lastSilver >= 0 && s.Silver != _lastSilver) AudioManager.SfxOr("sfx_silver", "sfx_card_place", 0.6f);
            _lastSilver = s.Silver;
            _silver.text = $"{s.Silver}닢";
            _blankIcon.gameObject.SetActive(s.BlankCards > 0 && _blankIcon.sprite != null);
            _blank.text = s.BlankCards > 0 ? $"{s.BlankCards}장" : "";

            var q = s.Quest;
            bool ch3 = Ch3.Active(s);
            bool ch2 = Ch2.Active(s);
            bool toGuild = !ch2 && q != null && q.Stage == QuestStage.Offered && s.Has(Ch1.DreamSeen); // 첫 장면 뒤: "길드로 출근하기"
            string goal2 = ch3 ? Ch3.GoalLine(s) : ch2 ? Ch2.GoalLine(s) : null;
            int goalN = ch3 ? Ch3.GoalCount(s) : ch2 ? Ch2.Traces(s) : 0;
            bool twOn = TowerStory.Active(s) && !ch2 && !ch3;   // 탑 출근판 1장(대본 08 3절): 단계 목표 한 줄
            string twGoal = twOn ? TowerStory.GoalId(s) : null;
            bool show = twOn ? twGoal != null : ch2 ? goal2 != null : q != null && (toGuild || (q.Stage != QuestStage.Offered && q.Stage != QuestStage.Reported));
            _questWanted = show;
            _questPanel.gameObject.SetActive(show && !_covered && !_questHidden);
            if (show)
            {
                bool done = q != null && q.Stage == QuestStage.Done;
                string goal = Ch1.GoalLine(s);
                _questText.text = twOn ? StoryDb.Text(twGoal, TowerStory.GoalFallback(twGoal))
                                : ch2 ? StoryDb.Text(goal2, Ch2Fallback(goal2), goalN).Replace("{n}", goalN.ToString())
                                : done ? StoryDb.Text("ch1_goal_report", "길드에 보고하기")
                                : toGuild ? StoryDb.Text("ch1_goal_guild", "길드로 출근하기")
                                : goal != null ? $"{StoryDb.Text(goal, Ch1.GoalFallback[Mathf.Clamp(q.Count, 0, 2)])} {q.Count}/{q.Goal}"
                                : $"{q.Title} {q.Count}/{q.Goal}";
                _questText.color = Palette.K(done ? 'w' : '7');
                int tw = Mathf.CeilToInt(_questText.GetPreferredValues(_questText.text).x);
                int w = 26 + tw + 10;
                if (w % 2 == 1) w++;
                _questPanel.Place(954 - w, 6, w, 24);
                _questText.rectTransform.Place(26, 6, tw + 2, 12);
            }
            var side = Ch3.Active(s) ? Ch3.SideLines(s) : Ch2.Active(s) ? Ch2.SideLines(s) : Ch1.SideLines(s);
            int sy = show ? 32 : 6;
            for (int i = 0; i < _sidePanel.Length; i++)
            {
                bool on = i < side.Count;
                _sideOn[i] = on;
                _sideKey[i] = on ? (side[i].Key.StartsWith("sq_torben", StringComparison.Ordinal) ? Ch1.TrackTorben : Ch1.TrackMina) : null;
                _sidePanel[i].gameObject.SetActive(on && !_covered && !_questHidden);
                if (!on) continue;
                string text = StoryDb.Text(side[i].Key, "", side[i].Value);
                _sideText[i].text = text;
                _sideText[i].color = Palette.K(side[i].Key.EndsWith("_return", StringComparison.Ordinal) ? 'w' : '6');
                int sw = 22 + Mathf.CeilToInt(_sideText[i].GetPreferredValues(text).x) + 8; // 12-5: W = 22 + 글자 폭 + 8
                if (sw % 2 == 1) sw++;
                _sidePanel[i].Place(954 - sw, sy, sw, 20);
                _sideText[i].rectTransform.Place(22, 4, sw - 28, 12);
                sy += 22;
            }
            // 따라가는 의뢰 줄 왼쪽에 손가락 표시(길 안내를 껐으면 숨김)
            string tracked = !GameSettings.Guide ? null : Ch1.Tracked(s);
            RectTransform trackedRt = tracked == Ch1.TrackMain && show ? _questPanel : null;
            for (int i = 0; i < _sidePanel.Length; i++) if (_sideOn[i] && _sideKey[i] == tracked) trackedRt = _sidePanel[i];
            _trackMark.enabled = trackedRt != null && _trackMark.sprite != null && !_covered;
            if (_trackMark.enabled) Ui.PlaceSprite(_trackMark, Mathf.RoundToInt(trackedRt.anchoredPosition.x) - 16, Mathf.RoundToInt(-trackedRt.anchoredPosition.y) + (trackedRt == _questPanel ? 4 : 2), 16, 16);
            bool home = (ViewMap ?? s.Map) == "riet_home"; // 집 문구는 리에트의 집 안에서만(검수 #14 R2)
            bool tower = Tower.IsTowerMap(ViewMap ?? s.Map); // 탑 층: 우클릭 이동 대신 갈래 칸 고르기
            _hint.text = home ? "우클릭: 이동 · Shift: 달리기 · R: 목표로 걷기 · 좌클릭: 조사(침대 = 쉬기) · F: 집 꾸미기 · Tab: 덱 · I: 가방 · C: 장비 · G: 길 안내 · Esc: 메뉴"
                              : "우클릭: 이동 · Shift: 달리기 · R: 목표로 걷기 · 좌클릭: 말 걸기·조사 · Tab: 덱 · I: 가방 · C: 장비 · G: 길 안내 · Esc: 메뉴";
            if (tower) _hint.text = "갈래: 클릭 고르기 · Space 확정 · B: 유실물 가방 · A: 아티팩트 · Tab: 덱 · Esc: 메뉴";
            _hintWanted = home || tower || (q != null && q.Stage == QuestStage.Offered); // 집 안·탑 안에서는 늘, 밖에서는 첫 의뢰 수락 전까지만
            _hint.gameObject.SetActive(_hintWanted && !_modal);
        }

        // ───────────────────────── 알림 배너(11-4) ─────────────────────────

        public void Banner(string text, BannerKind kind = BannerKind.Plain)
        {
            if (string.IsNullOrEmpty(text)) return;
            _banners.Enqueue((text, kind));
            if (!_bannerBusy && isActiveAndEnabled) StartCoroutine(BannerCo());
        }

        void OnEnable() { _bannerBusy = false; if (_banners.Count > 0) StartCoroutine(BannerCo()); }

        /// <summary>
        /// 필드가 꺼질 때(전투로 넘어감 등) 떠 있던 배너를 지운다. 코루틴은 꺼지는 순간 멈추므로, 지우지 않으면
        /// 그 배너가 화면에 영영 남고 다음 배너가 그 위에 겹친다(사용자 보고: "한번 나왔다가 다신 안 사라짐").
        /// </summary>
        void OnDisable()
        {
            if (_bannerObj != null) Destroy(_bannerObj);
            _bannerObj = null;
            _bannerBusy = false;
        }

        GameObject _bannerObj;

        IEnumerator BannerCo()
        {
            _bannerBusy = true;
            while (_banners.Count > 0)
            {
                while (_bannerHold) yield return null;
                var (text, kind) = _banners.Dequeue();
                string icon = kind == BannerKind.Accept || kind == BannerKind.Progress || kind == BannerKind.Done ? "quest"
                            : kind == BannerKind.Item ? "blank" : kind == BannerKind.Reward ? "coin" : null;
                char color = kind == BannerKind.Accept ? 'h' : kind == BannerKind.Item ? 'C' : kind == BannerKind.Done ? 'w' : kind == BannerKind.Reward ? 'n' : '7';
                var img = Sliced(_root, "Banner", kind == BannerKind.Area ? "ui_dialog" : "ui_panel_dark");
                var rt = img.rectTransform;
                _bannerObj = rt.gameObject;
                var cg = rt.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                var sp = icon != null ? A.Icon(icon) : null;
                var t = Ui.Text(rt, "T", text, Ui.Big, Palette.K(color)).WithShadow();
                int tw = Mathf.CeilToInt(t.GetPreferredValues(text).x);
                int w = tw + 24 + (sp != null ? 20 : 0);
                if (w % 2 == 1) w++;
                int x = 480 - w / 2;
                if (sp != null) Ui.PlaceSprite(Ui.Image(rt, "Icon", sp), 10, 6, 16, 16);
                t.rectTransform.Place(sp != null ? 30 : 12, 7, tw + 2, 14);
                // y 24 → 40 (4px 단위, 120ms) + 알파
                for (float e = 0f; e < 0.12f && !_bannerHold; e += Time.unscaledDeltaTime)
                {
                    float k = e / 0.12f;
                    rt.Place(x, 24 + Mathf.Floor(k * 4f) * 4f, w, 28);
                    cg.alpha = k;
                    yield return null;
                }
                rt.Place(x, 40, w, 28);
                cg.alpha = 1f;
                for (float e = 0f; e < 2.2f && !_bannerHold; e += Time.unscaledDeltaTime) yield return null;
                for (float e = 0f; e < 0.3f && !_bannerHold; e += Time.unscaledDeltaTime) { cg.alpha = 1f - e / 0.3f; yield return null; }
                Destroy(rt.gameObject); // 보류가 걸리면 떠 있던 배너는 바로 지운다
                _bannerObj = null;
            }
            _bannerBusy = false;
        }

        // ───────────────────────── 의뢰서(11-4) ─────────────────────────

        void BuildSheet()
        {
            _sheet = Ui.Rect("QuestSheet", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            var paperImg = Sliced(_sheet, "Paper", "ui_paper", darkFallback: false);
            paperImg.raycastTarget = true;
            _paper = paperImg.rectTransform.Place(290, 96, 380, 240);
            // 종이 위 글자는 그림자 없음. 좌표 = 화면 좌표 − (290,96)
            T(_paper, "의뢰서", Ui.Tiny, 'v', 16, 10, 80, 10);
            _shArea = T(_paper, "", Ui.Small, 'i', 16, 24, 200, 12);
            _shTitle = T(_paper, "", Ui.Big, 'k', 16, 40, 348, 14);
            Ui.Image(_paper, "Line", Placeholder.White(), (Color)Palette.K('t')).rectTransform.Place(16, 60, 348, 1);
            for (int i = 0; i < 3; i++) _shBody[i] = T(_paper, "", Ui.Small, '2', 16, 68 + 14 * i, 348, 14);
            Icon(_paper, "coin", 16, 120);
            _shReward = T(_paper, "", Ui.Small, '2', 36, 122, 160, 12);
            _shFrom = T(_paper, "", Ui.Small, 'v', 160, 122, 204, 12, TextAlignmentOptions.MidlineRight);

            var stampSprite = A.Sprite("ui_stamp");
            var stampImg = Ui.Image(_paper, "Stamp", stampSprite, stampSprite != null ? (Color?)null : (Color)Palette.A('l', 0.35f));
            _stamp = stampImg.rectTransform;
            if (stampSprite != null) Ui.PlaceSprite(stampImg, 300, 140, 40, 40); else _stamp.Place(300, 140, 40, 40);
            T(_stamp, "접수", Ui.Big, 'l', 0, 13, 40, 14, TextAlignmentOptions.Midline);

            _btnA = Btn("Accept", "수락", 70, 200, () => { var cb = _onAccept; _onAccept = null; cb?.Invoke(); }, out _btnALabel);
            _btnB = Btn("Close", "닫기", 198, 200, CloseSheet, out _btnBLabel);
            _btnOk = Btn("Ok", "확인", 134, 200, CloseSheet, out _);
            _sheet.gameObject.SetActive(false);
        }

        Button Btn(string name, string label, int x, int y, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI lab)
        {
            var b = Ui.Button(_paper, name, label, () => { AudioManager.Sfx("sfx_ui_click"); onClick(); }, "ui_button", Ui.Big);
            b.GetComponent<RectTransform>().Place(x, y, 112, 26);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, 112, 26, sliced: true, canvasH: 20);
            var l = b.transform.Find("Label");
            lab = l != null ? l.GetComponent<TextMeshProUGUI>() : null;
            if (l != null) ((RectTransform)l).Place(0, 6, 112, 14);
            return b;
        }

        /// <summary>의뢰서를 연다. accepted = 이미 받은 의뢰(도장 찍힌 채, [닫기]만). onAccept = [수락]을 눌렀을 때(도장 연출은 Stamp()).</summary>
        public void OpenSheet(string area, string title, string[] body, string reward, string from, bool accepted, Action onAccept)
        {
            _shArea.text = area; _shTitle.text = title; _shReward.text = reward; _shFrom.text = from;
            for (int i = 0; i < 3; i++) _shBody[i].text = i < body.Length ? body[i] : "";
            _stamp.gameObject.SetActive(accepted);
            _btnA.gameObject.SetActive(!accepted);
            _btnB.gameObject.SetActive(!accepted);
            _btnOk.gameObject.SetActive(accepted);
            _onAccept = onAccept;
            _dim.gameObject.SetActive(true);
            _sheet.gameObject.SetActive(true);
            if (_board != null) _board.gameObject.SetActive(false);
            _paper.gameObject.SetActive(true);
            _paper.Place(290, 96, 380, 240);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
        }

        /// <summary>게시판 한 줄: 제목 · 보수 한 줄 · 상태(받음/끝남, 비면 아직 안 받음).</summary>
        public struct BoardRow { public string Title, Reward, State; public Action Open; }

        /// <summary>게시판 목록을 연다. 줄을 누르면 row.Open(보통 OpenSheet → 닫으면 reopen으로 이 목록이 다시 뜬다).</summary>
        public void OpenBoard(string heading, List<BoardRow> rows, Action reopen)
        {
            if (_board == null)
            {
                var img = Sliced(_sheet, "Board", "ui_paper", darkFallback: false);
                img.raycastTarget = true;
                _board = img.rectTransform.Place(290, 96, 380, 240);
            }
            foreach (var g in _boardRows) Destroy(g);
            _boardRows.Clear();
            var head = T(_board, heading, Ui.Big, 'k', 16, 12, 348, 14);
            _boardRows.Add(head.gameObject);
            var line = Ui.Image(_board, "Line", Placeholder.White(), (Color)Palette.K('t'));
            line.rectTransform.Place(16, 32, 348, 1);
            _boardRows.Add(line.gameObject);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                int y = 40 + 30 * i;
                var b = Ui.Button(_board, "Row", "", () => { AudioManager.Sfx("sfx_ui_click"); r.Open?.Invoke(); }, "ui_button", Ui.Small);
                b.GetComponent<RectTransform>().Place(16, y, 348, 26);
                PixelSprite.Attach(b.GetComponent<Image>(), 16, y, 348, 26, sliced: true, canvasH: 20);
                bool done = !string.IsNullOrEmpty(r.State);
                var lab = b.transform.Find("Label");
                if (lab != null) lab.gameObject.SetActive(false);
                T(b.transform, r.Title, Ui.Small, done ? '5' : '7', 10, 7, 200, 12, shadow: true);               // 버튼 글자색(Ui.Button 라벨과 같음)
                T(b.transform, done ? "[" + r.State + "]" : r.Reward, Ui.Tiny, done ? '7' : '6', 196, 8, 144, 10, TextAlignmentOptions.MidlineRight, shadow: true);
                _boardRows.Add(b.gameObject);
            }
            var close = Ui.Button(_board, "Close", "닫기", () => { AudioManager.Sfx("sfx_ui_click"); _sheetBack = null; CloseSheet(); }, "ui_button", Ui.Big);
            close.GetComponent<RectTransform>().Place(134, 204, 112, 26);
            PixelSprite.Attach(close.GetComponent<Image>(), 134, 204, 112, 26, sliced: true, canvasH: 20);
            var cl = close.transform.Find("Label");
            if (cl != null) ((RectTransform)cl).Place(0, 6, 112, 14);
            _boardRows.Add(close.gameObject);
            _sheetBack = reopen;
            _dim.gameObject.SetActive(true);
            _sheet.gameObject.SetActive(true);
            _paper.gameObject.SetActive(false);
            _board.gameObject.SetActive(true);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
        }

        /// <summary>수락 순간: "접수" 도장 쿵(종이 전체 y +2 한 박자) → [확인] 하나만 남는다.</summary>
        public void Stamp() => StartCoroutine(StampCo());

        IEnumerator StampCo()
        {
            _stamp.gameObject.SetActive(true);
            _btnA.gameObject.SetActive(false);
            _btnB.gameObject.SetActive(false);
            _btnOk.gameObject.SetActive(true);
            AudioManager.SfxOr("sfx_stamp", "sfx_guard", 0.8f);
            _paper.Place(290, 98, 380, 240);
            yield return new WaitForSecondsRealtime(0.05f);
            _paper.Place(290, 96, 380, 240);
        }

        public void CloseSheet()
        {
            if (_sheetBack != null && _paper.gameObject.activeSelf)
            {
                var back = _sheetBack; // 게시판에서 연 의뢰서: 닫으면 게시판 목록으로
                AudioManager.SfxOr("sfx_menu_close", "sfx_card_return", 0.7f);
                back();
                return;
            }
            _sheetBack = null;
            _sheet.gameObject.SetActive(false);
            _dim.gameObject.SetActive(false);
            AudioManager.SfxOr("sfx_menu_close", "sfx_card_return", 0.7f);
        }
    }
}
