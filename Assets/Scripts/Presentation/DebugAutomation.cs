using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 자동 검증용 명령줄 옵션(일반 실행에는 영향 없음). 접두사 -cd.
    ///   -cdMute                       소리 끔
    ///   -cdSeed n                     전투 재현
    ///   -cdTarget 1|2|3               적이 노리는 칸 고정
    ///   -cdHand a,b,c                 첫 손패에 넣을 카드 id
    ///   -cdEnemyHp n / -cdHeroHp n    HP 바꿔 시작(승리·패배 빨리 보기)
    ///   -cdEncounter id               전투만 볼 때 싸움 구성(ch1_sight_1~3, lone_goblin)
    ///   -cdAuto                       자동 플레이(카드 자동 배치·개시, 경합 자동 입력)
    ///   -cdPlace a,b,c                자동 배치할 카드 id(칸 1·2·3, 빈 칸은 -)
    ///   -cdCommitDelay s              배치 후 개시까지 대기(기본 0.8)
    ///   -cdClashFail                  경합에서 일부러 틀림
    ///   -cdShot file.png              스크린샷 찍고 종료
    ///   -cdShotAt Phase -cdShotAfter s -cdShotTurn n   그 페이즈(n번째 턴) 진입 s초 뒤에 찍기(없으면 -cdDelay 초 뒤)
    ///   -cdSeq folder -cdSeqCount n -cdSeqInterval s   연속 캡처(GIF용), 시작은 -cdShotAt/-cdDelay와 같은 규칙
    /// </summary>
    public sealed class DebugAutomation : MonoBehaviour
    {
        public static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        public static bool Flag(string name)
        {
            foreach (var a in Environment.GetCommandLineArgs())
                if (string.Equals(a, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static float F(string name, float def) =>
            float.TryParse(Arg(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;

        public static int? Seed => int.TryParse(Arg("-cdSeed"), out var s) ? s : (int?)null;

        static bool _capturing;

        public static void Init(GameRoot root)
        {
            if (Flag("-cdMute")) AudioListener.volume = 0f;
            if (Flag("-cdAuto"))
            {
                BattleDirector.OnPlanStarted = AutoPlan;
                BattleDirector.ClashInputOverride = AutoClash;
            }
            string shot = Arg("-cdShot"), seq = Arg("-cdSeq");
            if (string.IsNullOrEmpty(shot) && string.IsNullOrEmpty(seq)) return;
            var go = new GameObject("DebugAutomation");
            var d = go.AddComponent<DebugAutomation>();
            string at = Arg("-cdShotAt");
            if (!string.IsNullOrEmpty(at))
            {
                int wantTurn = int.TryParse(Arg("-cdShotTurn"), out var tn) ? tn : 1;
                BattleDirector.OnPhase += p =>
                {
                    if (_capturing || !string.Equals(p.ToString(), at, StringComparison.OrdinalIgnoreCase)) return;
                    var m = GameRoot.Instance != null ? GameRoot.Instance.Model : null;
                    if (m != null && m.Turn < wantTurn && p != Phase.Victory && p != Phase.Defeat && p != Phase.Encounter) return;
                    _capturing = true;
                    d.StartCoroutine(d.Capture(shot, seq, F("-cdShotAfter", 0.5f)));
                };
            }
            else
            {
                _capturing = true;
                d.StartCoroutine(d.Capture(shot, seq, F("-cdDelay", 4f)));
            }
            // 안전장치: 너무 오래 걸리면 종료
            d.StartCoroutine(d.Timeout(F("-cdTimeout", 60f)));
        }

        public static void ApplyModel(BattleModel m)
        {
            if (int.TryParse(Arg("-cdTarget"), out int t)) m.ForcedTarget = t - 1;
            // -cdDeckOnly a,b,c…: 덱을 이 카드들로 바꾼다(새 카드·석상 시험 캡처용, 뽑기는 목록 끝에서)
            if (Arg("-cdDeckOnly") is string only && only.Length > 0)
            {
                m.DrawPile.Clear();
                foreach (var id in only.Split(',')) if (Cards.Get(id.Trim()) != null) m.DrawPile.Add(id.Trim());
            }
            // -cdHand a,b,c: 첫 손패에 그 카드들이 오도록 덱 맨 위로(뽑기는 목록 끝에서)
            var hand = Arg("-cdHand");
            if (!string.IsNullOrEmpty(hand))
                foreach (var id in hand.Split(','))
                {
                    int i = m.DrawPile.IndexOf(id.Trim());
                    if (i < 0) continue;
                    m.DrawPile.RemoveAt(i);
                    m.DrawPile.Add(id.Trim());
                }
            if (int.TryParse(Arg("-cdEnemyHp"), out int e)) foreach (var f in m.Foes) f.Hp = Mathf.Clamp(e, 1, f.Def.MaxHp);
            if (int.TryParse(Arg("-cdHeroHp"), out int h)) m.HeroHp = Mathf.Clamp(h, 1, m.HeroMaxHp);
        }

        // ───────────── 자동 플레이 ─────────────

        static void AutoPlan(BattleModel m, BattleUi ui)
        {
            var go = new GameObject("AutoPlan");
            go.AddComponent<DebugAutomation>().StartCoroutine(AutoPlanCo(m, ui, go));
        }

        static IEnumerator AutoPlanCo(BattleModel m, BattleUi ui, GameObject self)
        {
            yield return new WaitForSeconds(0.5f);
            var wanted = new List<string>();
            var place = Arg("-cdPlace");
            if (!string.IsNullOrEmpty(place)) wanted.AddRange(place.Split(','));
            for (int s = 0; s < Stats.SlotCount; s++)
            {
                string want = s < wanted.Count ? wanted[s].Trim() : null;
                if (want == "-") continue;
                int idx = -1;
                if (want != null) idx = m.Hand.IndexOf(want);
                if (idx < 0 && want == null)
                {
                    // 기본 전략: 노린 칸에 패링, 나머지는 공격 우선
                    if (s == m.TargetSlot) idx = m.Hand.IndexOf("parry");
                    if (idx < 0) idx = m.Hand.FindIndex(id => id != "parry" && Cards.Get(id).Kind == CardKind.Attack);
                    if (idx < 0) idx = m.Hand.FindIndex(id => id != "parry");
                }
                if (idx >= 0) { m.Place(idx, s); AudioManager.Sfx("sfx_card_place"); yield return new WaitForSeconds(0.2f); }
            }
            var hold = Arg("-cdHold"); // 예: 0:hover, 1:select, 0:slot1, 2:invalid
            if (!string.IsNullOrEmpty(hold))
            {
                var parts = hold.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[0], out int hi)) { yield return null; ui.DebugHold(hi, parts[1]); }
            }
            yield return new WaitForSeconds(F("-cdCommitDelay", 0.8f));
            GameRoot.Instance.Director.RequestCommit();
            Destroy(self);
        }

        static float _nextKey;

        static char? AutoClash(Clash c)
        {
            if (Time.unscaledTime < _nextKey) return null;
            _nextKey = Time.unscaledTime + F("-cdClashInterval", 0.28f);
            if (Flag("-cdClashFail") && c.Index == 2) return c.Keys[c.Index] == 'W' ? 'S' : 'W';
            return c.Keys[c.Index];
        }

        // ───────────── 캡처 ─────────────

        IEnumerator Capture(string shot, string seq, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (!string.IsNullOrEmpty(seq))
            {
                System.IO.Directory.CreateDirectory(seq);
                int count = int.TryParse(Arg("-cdSeqCount"), out var c) ? c : 40;
                float interval = F("-cdSeqInterval", 0.1f);
                for (int i = 0; i < count; i++)
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(seq, $"frame_{i:000}.png"));
                    yield return new WaitForSecondsRealtime(interval);
                }
            }
            if (!string.IsNullOrEmpty(shot))
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(shot);
            }
            yield return new WaitForSecondsRealtime(1.2f);
            Debug.Log($"[DebugAutomation] 캡처 완료 ({Screen.width}x{Screen.height})");
            Application.Quit();
        }

        IEnumerator Timeout(float s)
        {
            yield return new WaitForSecondsRealtime(s);
            Debug.LogWarning("[DebugAutomation] 시간 초과로 종료");
            Application.Quit();
        }
    }
}
