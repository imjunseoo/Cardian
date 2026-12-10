using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 개발자 도구(12-09 사용자 "개발자 도구로 15층 이후나 특정 조건들을 직접 살펴보게"). F10 또는 ` 로 열고 닫는다.
    /// 탑: 층으로 바로 · 지도 틀 · 출근 조건 · 11층 들머리 새 판 · 이야기 단계. 전투: 이 층 적·우두머리·강적(특성).
    /// 보정: HP · 은화 · 아티팩트(하나씩 넣고 빼기 · 고르기) · 카드 고르기. 빛: 광원·그림자 끄기, 분위기 층 미리보기.
    /// 화면 오른쪽 위에 떠 있고, 열려 있는 동안 필드 조작은 멈춘다(IsoField.Paused).
    /// </summary>
    public sealed class DevTools : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static DevTools _inst;

        const int PX = 552, PY = 6, PW = 402, PH = 528;
        static readonly string[] Tabs = { "탑", "전투", "보정", "빛·분위기" };

        CanvasScaler _scaler;
        RectTransform _root, _body;
        TextMeshProUGUI _status;
        float _statusT;
        int _tab;
        string _note;
        float _noteT;

        static GameRoot G => GameRoot.Instance;
        static GameState S => GameRoot.Instance != null ? GameRoot.Instance.State : null;

        public static void Create()
        {
            if (_inst != null) return;
            _inst = new GameObject("DevTools").AddComponent<DevTools>();
        }

        void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300; // 필드·전투 UI 위
            canvas.pixelPerfect = true;
            gameObject.AddComponent<GraphicRaycaster>();
            _scaler = gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.referencePixelsPerUnit = 32f;
            _root = Ui.Rect("Root", transform);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = new Vector2(Layout.UiW, Layout.UiH);
            _root.gameObject.SetActive(false);
        }

        void Start()
        {
            if (int.TryParse(DebugAutomation.Arg("-cdDevTab"), out int t)) { _tab = t; Toggle(); } // 캡처용: 도구를 그 탭으로 연 채
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.f10Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame)) Toggle();
            float s = Mathf.Min(Screen.width / (float)Layout.UiW, Screen.height / (float)Layout.UiH);
            if (s >= 1f) s = Mathf.Floor(s);
            if (!Mathf.Approximately(_scaler.scaleFactor, s)) _scaler.scaleFactor = s;
            if (!IsOpen) return;
            if (_noteT > 0f) _noteT -= Time.unscaledDeltaTime;
            if ((_statusT -= Time.unscaledDeltaTime) <= 0f) { _statusT = 0.25f; if (_status != null) _status.text = Status(); }
        }

        void Toggle()
        {
            IsOpen = !IsOpen;
            _root.gameObject.SetActive(IsOpen);
            if (IsOpen) Build();
        }

        // ───────────── 화면 ─────────────

        void Build()
        {
            foreach (Transform t in _root) Destroy(t.gameObject);
            Ui.Image(_root, "Bg", Placeholder.White(), new Color(0.04f, 0.04f, 0.07f, 1f), raycast: true).rectTransform.Place(PX, PY, PW, PH);
            Text(_root, "개발자 도구 (F10 · ` 닫기)", Ui.Big, 'h', PX + 8, PY + 4, 300);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int k = i;
                Btn(_root, Tabs[i], PX + 8 + i * 98, PY + 22, 94, () => { _tab = k; }, _tab == i, 20);
            }
            _body = Ui.Rect("Body", _root).Place(PX + 8, PY + 48, PW - 16, PH - 96);
            switch (_tab)
            {
                case 0: TowerTab(); break;
                case 1: FightTab(); break;
                case 2: BoostTab(); break;
                default: LookTab(); break;
            }
            _status = Text(_root, Status(), Ui.Tiny, '6', PX + 8, PY + PH - 46, PW - 16, 42, wrap: true);
            _status.alignment = TextAlignmentOptions.TopLeft;
        }

        void TowerTab()
        {
            int y = 0;
            Head("층으로 바로 — 판이 없으면 새 판(11층↑이면 안개도 엶)", ref y);
            for (int f = 1; f <= Tower.Part2Top; f++)
            {
                int ff = f, i = f - 1;
                bool cur = S?.Run != null && S.Run.Floor == f;
                Btn(_body, f.ToString(), (i % 10) * 38, y + (i / 10) * 20, 36, () => Warp(ff, null), cur);
            }
            y += 44;
            Btn(_body, "11층 들머리 새 판(짝돌 채비 그대로)", 0, y, 250, Start11);
            Btn(_body, "판 버리기", 256, y, 120, () => { if (S?.Run != null) { S.Run = null; S.RunMaxHp = 0; S.Hp = S.MaxHp; Note("판을 버렸다(기록 없음) — 마을로"); G.Travel(Tower.Entrance, Tower.EntranceX, Tower.EntranceY); } });
            y += 26;
            Head("지도 틀(지금 층 그대로, 틀만 바꿔 다시)", ref y);
            var maps = new List<string>();
            maps.AddRange(Tower.Layouts); maps.AddRange(Tower.RedLayouts); maps.AddRange(Tower.RuinLayouts);
            maps.Add("tower_boss"); maps.Add(Tower.RedTreeLayout); maps.Add(Tower.YardLayout);
            for (int i = 0; i < maps.Count; i++)
            {
                string m = maps[i];
                Btn(_body, m.Replace("tower_", ""), (i % 5) * 76, y + (i / 5) * 20, 74, () => Warp(S?.Run?.Floor ?? 1, m), S?.Run?.Layout == m);
            }
            y += ((maps.Count + 4) / 5) * 20 + 6;
            Head("출근 조건(이 판)", ref y);
            Btn(_body, "없음", 0, y, 60, () => SetCond(null), S?.Run != null && S.Run.Condition == null);
            for (int i = 0; i < Tower.Conditions.Length; i++)
            {
                var c = Tower.Conditions[i];
                int col = (i + 1) % 4, row = (i + 1) / 4;
                Btn(_body, c.Name, col * 96, y + row * 20, 92, () => SetCond(c.Id), S?.Run?.Condition == c.Id);
            }
            y += 46;
            Head("이야기 단계(높은 층 보스·대사가 이상하면 먼저)", ref y);
            (int st, string name)[] stages = { (5, "1부 끝"), (7, "2부 수락"), (8, "안개 엶"), (9, "돌문"), (10, "벽화 넷"), (11, "2장 끝") };
            for (int i = 0; i < stages.Length; i++)
            {
                var st = stages[i];
                Btn(_body, st.name, (i % 6) * 64, y, 62, () => { if (st.st >= 6) TowerStory2.DebugStage(S, st.st); else TowerStory.DebugStage(S, st.st); Note($"이야기 단계 {st.st}: {st.name}"); });
            }
        }

        void FightTab()
        {
            int y = 0;
            Head("지금 층의 싸움(판 덱·아티팩트·HP 그대로) — 지면 판이 끝난다", ref y);
            Btn(_body, "일반 적", 0, y, 120, () => Fight("enemy", null));
            Btn(_body, "우두머리", 126, y, 120, () => Fight("boss", null));
            Btn(_body, "강적(특성 무작위)", 252, y, 132, () => Fight("elite", null));
            y += 26;
            Head("강적 특성 고정", ref y);
            for (int i = 0; i < Tower.EliteMods.Length; i++)
            {
                string id = Tower.EliteMods[i].id;
                Btn(_body, "강적: " + Tower.ModName(id), (i % 4) * 96, y, 92, () => Fight("elite", id));
            }
            y += 26;
            Head("다른 층 적과 싸우려면 '탑' 탭에서 층을 옮긴 뒤", ref y);
        }

        void BoostTab()
        {
            int y = 0;
            Head("HP · 은화", ref y);
            Btn(_body, "HP 가득", 0, y, 90, () => { if (S != null) S.Hp = S.MaxHp; });
            Btn(_body, "HP 1", 94, y, 60, () => { if (S != null) S.Hp = 1; });
            Btn(_body, "최대 HP +20(이 판)", 158, y, 130, () => { if (S?.Run != null) { S.RunMaxHp += 20; S.Hp += 20; } else Note("탑 안에서만"); });
            Btn(_body, "은화 +100", 294, y, 90, () => { if (S != null) S.Silver += 100; });
            y += 26;
            Head("고르기(정식 창)", ref y);
            Btn(_body, "아티팩트 셋 중 하나(우두머리 급)", 0, y, 220, () => { Close(); G.Field?.DevPickArtifact(); });
            Btn(_body, "카드 고르기 +1", 226, y, 158, () => { Close(); G.Field?.DevPickCard(); });
            y += 26;
            Head("아티팩트 넣기·빼기(누르면 바뀜, 노란 = 가짐)", ref y);
            var all = Artifacts.All;
            for (int i = 0; i < all.Length; i++)
            {
                var a = all[i];
                bool has = S?.Run != null && S.Run.Artifacts.Contains(a.Id);
                Btn(_body, $"{a.Name} · {Rarity.Name(a.Rarity)}", (i % 2) * 194, y + (i / 2) * 20, 190, () => ToggleArt(a.Id), has);
            }
            y += ((all.Length + 1) / 2) * 20 + 4;
            Btn(_body, "전부 넣기", 0, y, 120, () => { if (S?.Run == null) return; foreach (var a in Artifacts.All) if (!S.Run.Artifacts.Contains(a.Id)) S.Run.Artifacts.Add(a.Id); });
            Btn(_body, "전부 빼기", 126, y, 120, () => S?.Run?.Artifacts.Clear());
            Btn(_body, "이 판 카드 비우기", 252, y, 132, () => S?.Run?.Cards.Clear());
        }

        void LookTab()
        {
            int y = 0;
            Head("빛", ref y);
            Btn(_body, WorldLight.NoLight ? "광원·그림자: 끔" : "광원·그림자: 켬", 0, y, 150, () => WorldLight.NoLight = !WorldLight.NoLight, !WorldLight.NoLight);
            Btn(_body, "해 그림자 ×" + Look.ShadowScale.ToString("0.#"), 156, y, 130, () => { Look.ShadowScale = Look.ShadowScale >= 1.4f ? 0f : Look.ShadowScale + 0.5f; RefreshLook(); }, Look.ShadowScale > 0f);
            y += 26;
            Head("분위기 미리보기(층마다 색·주변광·그림자 세기)", ref y);
            int[] floors = { 0, 1, 5, 8, 10, 13, 15, 17, 20 };
            for (int i = 0; i < floors.Length; i++)
            {
                int f = floors[i];
                Btn(_body, f == 0 ? "실제 층" : f + "층", (i % 5) * 76, y + (i / 5) * 20, 74, () => { Look.ForceFloor = f; RefreshLook(); }, Look.ForceFloor == f);
            }
            y += 46;
            Head("층을 옮기면(탑 탭) 그 층 그대로 다시 지어진다", ref y);
        }

        // ───────────── 일 ─────────────

        static void Warp(int floor, string layout)
        {
            var s = S;
            if (s == null || G == null) return;
            if (floor > Tower.TopFloor) s.Flags.Add(Tower.Part2Flag);
            if (s.Run == null) Tower.Begin(s, System.Environment.TickCount);
            Tower.PlanFloor(s, Mathf.Clamp(floor, 1, Tower.Part2Top));
            if (layout != null) s.Run.Layout = layout;
            _inst?.Note($"{s.Run.Floor}층 · {s.Run.Layout}");
            G.Travel(s.Run.Layout, -1f, -1f);
        }

        void Start11()
        {
            var s = S;
            if (s == null || G?.Field == null) return;
            s.Flags.Add(Tower.Part2Flag);
            if (s.Run != null) { s.Run = null; s.RunMaxHp = 0; s.Hp = s.MaxHp; }
            Close();
            G.Field.DevStartRun(11);
        }

        void SetCond(string id)
        {
            if (S?.Run == null) { Note("탑 안에서만"); return; }
            S.Run.Condition = id;
            G.Field?.DevRefresh();
        }

        void ToggleArt(string id)
        {
            if (S?.Run == null) { Note("탑 안에서만"); return; }
            if (!S.Run.Artifacts.Remove(id)) S.Run.Artifacts.Add(id);
            G.Field?.DevRefresh();
        }

        void Fight(string kind, string mod)
        {
            var s = S;
            if (s?.Run == null) { Note("탑 안에서만 — 탑 탭에서 층을 먼저"); return; }
            if (G.Field == null || !G.Field.gameObject.activeSelf) { Note("필드에서만"); return; }
            var e = Tower.Fight(s.Run, kind == "boss" ? NodeKind.Boss : NodeKind.Enemy);
            if (kind == "elite") e = Tower.Elite(e, s.Run.Rng, mod);
            Close();
            G.StartBattleFromField(e);
        }

        static void RefreshLook() => G?.Field?.DevRefreshLook();

        void Close() { if (IsOpen) Toggle(); }

        void Note(string s) { _note = s; _noteT = 4f; }

        string Status()
        {
            var s = S;
            if (s == null) return "";
            var r = s.Run;
            string run = r == null ? $"판 없음 · 지도 {s.Map}" :
                $"{r.Floor}층 · {r.Layout} · 조건 {(r.Condition == null ? "없음" : Tower.ConditionOf(r.Condition)?.Name ?? r.Condition)} · 아티팩트 {r.Artifacts.Count} · 이 판 카드 {r.Cards.Count}" + (r.KitArts > 0 ? $" · 채비 남음 {r.KitArts}" : "");
            string look = $"광원 {(WorldLight.NoLight ? "끔" : "켬")} · 그림자 ×{Look.ShadowScale:0.#} · 분위기 {(Look.ForceFloor > 0 ? Look.ForceFloor + "층" : "실제")}";
            string note = _noteT > 0f && _note != null ? "\n▶ " + _note : "";
            return $"HP {s.Hp}/{s.MaxHp} · 은화 {s.Silver}\n{run}\n{look}{note}";
        }

        // ───────────── 조각 ─────────────

        void Head(string s, ref int y)
        {
            Text(_body, s, Ui.Small, '7', 0, y, PW - 16);
            y += 16;
        }

        static TextMeshProUGUI Text(RectTransform p, string s, float size, char col, int x, int y, int w, int h = 14, bool wrap = false)
        {
            var t = Ui.Text(p, "T", s, size, Palette.K(col), TextAlignmentOptions.MidlineLeft, wrap);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        void Btn(RectTransform p, string label, int x, int y, int w, UnityAction act, bool on = false, int h = 18)
        {
            var b = Ui.Button(p, "B", label, () =>
            {
                act();
                G?.Field?.DevRefresh();
                if (IsOpen) Build();
            }, "ui_button", Ui.Tiny);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
            if (on) b.GetComponent<Image>().color = new Color(1f, 0.82f, 0.38f);
        }
    }
}
