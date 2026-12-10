using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 탑 출근판 1장(Docs/STORY/08_tower_ch1_script.md, 사용자 11-30 "퀘스트도 자연스럽게 탑 10층으로 유도해서 빈 패 → 다음 스토리").
    /// 의뢰 「탑 이끼 고블린 퇴치」 세 단계: 3층까지 → 5층 우두머리 → 10층 녹슨 이빨(+졸개 둘) → 빈 패 3장 · 귀환석이 갈라져 강제 귀환
    /// → 길드 보고 · 헬다 · 지부장실(룬 각인) → 다음 목표 "붉은 나무로: 10층 위". 쓰러져도 의뢰는 남는다.
    /// 단계(마을 대사): 0 의뢰 전 · 1 수락~3층 전 · 2 3층 도달 · 3 5층 처치 · 4 10층 처치(보고 전) · 5 보고 뒤.
    /// 사용자 결정(11-30): 10층 = 녹슨 이빨 + 이끼 고블린 둘 → 빈 패 세 장 · 헬다가 1장 끝에 룬 각인 · 옛 곁가지는 탑 글 이벤트로.
    /// </summary>
    public static class TowerStory
    {
        /// <summary>이 저장은 탑 출근판 이야기를 따른다(새 게임 · 옛 1장 도중 저장).</summary>
        public const string On = "tw1";
        public const string QuestId = "q_ch1_tower";
        public const int RewardSilver = 60, BlankCards = 3;
        public const string MoaIntro = "tw1_moa_intro", StoneCracked = "tw1_stone_cracked", StoneNew = "tw1_stone_new";
        public const string GurukTold = "tw1_guruk_told", OfficeDone = "tw1_office_done", RuneGiven = "tw1_rune";

        public static bool Active(GameState s) => s != null && s.Has(On);

        // ───────────── 첫 의뢰 = 3층까지(사용자 12-07: 3층을 넘으면 강제 귀환 → 길드 보고 → 다음 의뢰) ─────────────

        public const string F3Done = "tw1_f3_done";
        public const int FirstLegTop = 3;

        /// <summary>의뢰 1단계(3층까지) 중인가 — 이 동안 판의 꼭대기는 3층(Tower.Top).</summary>
        public static bool FirstLeg(GameState s) => Active(s) && s.Quest != null && s.Quest.Stage == QuestStage.Active && s.Quest.Count == 0;

        /// <summary>3층 계단에 닿음: 처음이면 true(귀환 장면). 그 뒤 보고 전엔 false.</summary>
        public static bool ClearF3(GameState s) => FirstLeg(s) && s.Flags.Add(F3Done);

        /// <summary>3층을 넘고 아직 길드에 보고하지 않았다.</summary>
        public static bool ReportPending(GameState s) => FirstLeg(s) && s.Has(F3Done);

        /// <summary>모아에게 3층 보고 → 의뢰 2단계(5층 우두머리). 했으면 true.</summary>
        public static bool Report3(GameState s)
        {
            if (!ReportPending(s)) return false;
            s.Quest.Progress();
            return true;
        }

        public static Quest NewQuest() => new Quest { Id = QuestId, Title = "탑 이끼 고블린 퇴치", EnemyId = "moss_goblin", Goal = 3, RewardSilver = RewardSilver };

        /// <summary>탑 출근판으로 시작(새 게임) · 옛 1장 도중 저장을 옮김(받은 의뢰는 받은 채, 단계는 처음부터).</summary>
        public static void Begin(GameState s)
        {
            var old = s.Quest;
            s.Quest = NewQuest();
            if (old != null && old.Stage != QuestStage.Offered) { s.Quest.Stage = QuestStage.Active; s.Flags.Add(MoaIntro); }
            s.Flags.Add(On);
        }

        /// <summary>마을 대사 단계 0~5.</summary>
        public static int Stage(GameState s)
        {
            var q = s.Quest;
            if (q == null) return 0;
            switch (q.Stage)
            {
                case QuestStage.Offered: return 0;
                case QuestStage.Active: return 1 + q.Count;
                case QuestStage.Done: return 4;
                default: return 5;
            }
        }

        /// <summary>(예전) 3층에 닿으면 2단계로 — 12-07부터는 3층 계단에서 귀환 → 모아 보고(Report3)로 넘어간다. 늘 false.</summary>
        public static bool OnFloor(GameState s, int floor) => false;

        /// <summary>
        /// 우두머리 처치. 5층(2단계 → 3단계) = 3, 10층(3단계 → 보고 전) = 4(빈 패 3장 · 귀환석이 갈라짐), 그대로 = 0.
        /// </summary>
        public static int OnBoss(GameState s, int floor)
        {
            if (!Active(s) || s.Quest == null || s.Quest.Stage != QuestStage.Active) return 0;
            if (floor == 5 && s.Quest.Count == 1) { s.Quest.Progress(); return 3; }
            if (floor == Tower.TopFloor && s.Quest.Count == 2)
            {
                s.Quest.Progress();
                s.BlankCards = BlankCards;
                s.Flags.Add(StoneCracked);
                return 4;
            }
            return 0;
        }

        /// <summary>캡처·검증용: 그 단계까지 진행한 상태로(1 수락 · 2 3층 · 3 5층 처치 · 4 10층 처치 · 5 보고 뒤).</summary>
        public static void DebugStage(GameState s, int stage)
        {
            if (!Active(s) || stage <= 0) return;
            s.Flags.Add(MoaIntro); s.Flags.Add(Ch1.MoaMet); s.Flags.Add(Ch1.MoaStamped); s.Flags.Add(Ch1.DowinSent); s.Flags.Add(Ch1.Bullet);
            s.Flags.Add("tip:tw_gate"); s.Flags.Add("tw1:f1"); s.Flags.Add("tip:tw_route");
            s.Quest.Accept();
            if (stage >= 2) s.Flags.Add(F3Done);
            for (int i = 1; i < stage && i <= 3; i++) s.Quest.Progress();
            if (stage >= 4) { s.BlankCards = BlankCards; s.Flags.Add(StoneCracked); }
            if (stage >= 5) { s.ReportQuest(); s.Flags.Add(Ch1.Ended); }
        }

        /// <summary>1장이 끝났는가(보고 뒤).</summary>
        public static bool Reported(GameState s) => Active(s) && s.Quest != null && s.Quest.Stage == QuestStage.Reported;

        /// <summary>HUD 목표 줄 id(대본 3절).</summary>
        public static string GoalId(GameState s)
        {
            var g2 = TowerStory2.GoalId(s); // 2부(09 4절)
            if (g2 != null) return g2;
            var q = s.Quest;
            if (q == null) return null;
            switch (q.Stage)
            {
                case QuestStage.Offered: return s.Has(Ch1.DreamSeen) ? "ch1_goal_guild" : null;
                case QuestStage.Active:
                    if (!s.Has(Ch1.DowinSent)) return "ch1_tw_goal_gate";
                    if (ReportPending(s)) return "ch1_tw_goal_report3";
                    return q.Count >= 2 && s.Has(GurukTold) ? "ch1_goal_3b" : "ch1_goal_" + (q.Count + 1);
                case QuestStage.Done: return "ch1_goal_report";
                default: return "ch1_tw_goal_next";
            }
        }

        public static string GoalFallback(string id)
        {
            if (TowerStory2.GoalFallback(id) is string g2) return g2;
            switch (id)
            {
                case "ch1_goal_guild": return "길드로 출근하기";
                case "ch1_tw_goal_gate": return "숲 어귀(탑 입구)로";
                case "ch1_goal_1": return "탑 3층까지 오르기";
                case "ch1_goal_2": return "탑 5층 우두머리 쓰러뜨리기";
                case "ch1_goal_3": return "탑 10층 우두머리 쓰러뜨리기";
                case "ch1_goal_3b": return "10층 녹슨 이빨 쓰러뜨리기";
                case "ch1_goal_report": return "빈 패를 길드에 보이기";
                case "ch1_tw_goal_report3": return "길드에 3층 보고하기";
                default: return "붉은 나무로: 10층 위";
            }
        }

        /// <summary>길 안내(G): 의뢰 전·보고 전 = 길드 모아, 나머지 = 탑 입구의 도윈.</summary>
        public static Ch1.Waypoint Waypoint(GameState s)
        {
            var q = s.Quest;
            if (q == null) return null;
            switch (q.Stage)
            {
                case QuestStage.Offered: case QuestStage.Done: return new Ch1.Waypoint("guild_hall", "npc", "moa");
                case QuestStage.Active:
                    if (!s.Has(Ch1.DowinSent)) return new Ch1.Waypoint("mornhill", "npc", "dowin");
                    if (ReportPending(s)) return new Ch1.Waypoint("guild_hall", "npc", "moa");
                    return new Ch1.Waypoint("mornhill", "exit", "start_forest"); // 도윈에게 맡긴 뒤엔 탑 입구(사용자 12-07: 안내가 도윈에서 멈춤)
                default:
                    int st2 = TowerStory2.Stage(s); // 2부 의뢰 중: 탑 입구
                    return st2 >= 1 && st2 <= 3 ? new Ch1.Waypoint("mornhill", "exit", "start_forest") : null;
            }
        }

        /// <summary>탑 출근판 마을 대사(대본 4-2 · 4-3 · 7-1 · 7-2). null이면 1장 공통(Ch1.TalkTo)을 쓴다.</summary>
        public static Ch1.Talk TalkTo(string npc, GameState s)
        {
            int st = Stage(s);
            var t = new Ch1.Talk();
            switch (npc)
            {
                case "moa":
                    if (st == 0) { t.Event = "tw_moa_intro"; return t; }               // 창구에서 의뢰(필드가 장면으로)
                    if (ReportPending(s)) { t.Lines.Add("ch1_tw_moa_report3_*"); t.Event = "tw_report3"; return t; } // 3층 보고 → 5층 우두머리(12-07)
                    bool rec = st <= 3 && s.TowerRuns > 0 && s.Flags.Add("tw1_rec_" + s.TowerRuns); // 다녀온 뒤 처음 말 걸면 장부 한마디
                    if (st == 1) { if (!rec) return null; t.Lines.Add("ch1_tw_moa_rec"); return t; } // 아니면 04 active_r1/r2 번갈아
                    if (rec) t.Lines.Add("ch1_tw_moa_rec");
                    if (st == 2) { t.Lines.Add("ch1_tw_moa_s2"); return t; }
                    if (st == 3) { t.Lines.Add("ch1_tw_moa_s3"); return t; }
                    if (st == 4) return null;                                          // 보고(04 흐름 → 필드의 1장 끝 장면)
                    if (s.Flags.Add(StoneNew)) t.Event = "tw_stone_new";              // 금 간 귀환석 → 새것
                    t.Lines.Add("ch1_moa_after_r1");
                    return t;
                case "dowin":
                    if (st == 1 && !s.Has(Ch1.DowinSent)) { t.Event = "tw_dowin_intro"; return t; }
                    if (st <= 2) return null;                                          // 04 active_r1 · r4 · r5
                    t.Lines.Add(st >= 5 ? "ch1_tw_dowin_s5" : "ch1_tw_dowin_s3");
                    return t;
                case "guruk":
                    if (st >= 3 && st < 5 && s.Flags.Add(GurukTold)) { t.Add("ch1_tw_guruk_rt_", 1, 5); t.Event = "tw_guruk_told"; return t; }
                    t.Lines.Add("ch1_tw_guruk_sell_1");
                    return t;
            }
            return null;
        }

        // ───────────── 곁가지 → 탑 안 한 번뿐인 글 이벤트(대본 9절, 사용자 ⚑3) ─────────────

        public const string EvToolbox = "ev_toolbox", EvDewcap = "ev_dewcap";

        static bool TorbenOpen(GameState s) => s.Has(Ch1.TorbenOn) && !s.Has(Ch1.TorbenGot);
        static bool MinaOpen(GameState s) => s.Has(Ch1.MinaOn) && !s.Has(Ch1.MinaDone) && Ch1.MinaCount(s) < Ch1.MinaGoal;

        /// <summary>맡은 곁가지가 있으면 그 층대의 글 이벤트(없으면 만남) 칸 하나를 그 이벤트로 바꾼다. 한 판에 하나씩.</summary>
        public static void Inject(GameState s, TowerRun r)
        {
            if (s == null || r == null) return;
            Put(s, r, EvToolbox, TorbenOpen(s) && r.Floor >= 2 && r.Floor <= 4);
            Put(s, r, EvDewcap, MinaOpen(s) && r.Floor >= 1 && r.Floor <= 4);
        }

        /// <summary>그 층의 아직 안 간 글 이벤트(없으면 만남) 칸 하나를 곁가지 이벤트 ev로 바꾼다(한 판에 한 번). TowerStory2도 쓴다.</summary>
        internal static void Put(GameState s, TowerRun r, string ev, bool want)
        {
            if (!want || r.Content.ContainsValue(ev) || r.Flags.Contains(ev)) return;
            string pick = null;
            foreach (var kind in new[] { NodeKind.Event, NodeKind.Npc })
            {
                foreach (var kv in r.Kinds)
                    if (kv.Value == kind && !r.Done.Contains(kv.Key) && !r.Visited.Contains(kv.Key)
                        && r.Content.TryGetValue(kv.Key, out var c) && !TowerEvents.IsStory(c)) { pick = kv.Key; break; }
                if (pick != null) break;
            }
            if (pick == null) return;
            r.Kinds[pick] = NodeKind.Event;
            r.Content[pick] = ev;
            r.Flags.Add(ev);
        }

        /// <summary>곁가지 이벤트에서 줍기: 스토리 아이템(가방 칸을 안 먹고 쓰러져도 안 잃음). 결과 = "story:…".</summary>
        public static string Pick(GameState s, string key)
        {
            if (key == EvToolbox && TorbenOpen(s)) { s.Flags.Add(Ch1.TorbenGot); return "story:" + key; }
            if (key == EvDewcap && MinaOpen(s))
            {
                for (int i = Ch1.MinaCount(s); i < Ch1.MinaGoal; i++) s.Flags.Add(Ch1.PickFlag(Ch1.MinaPick, "tower", i, 0));
                return "story:" + key;
            }
            return TowerStory2.Pick(s, key); // 2부 곁가지 · 벽화 귀퉁이(09 11-3)
        }

        // ───────────── 전투 안내(04 tut_*)를 탑 싸움에 묶기 ─────────────

        /// <summary>
        /// 탑 싸움이 어느 옛 안내 싸움 자리인가: 처음 싸움 = ch1_sight_1(배치·적 공격·버릇), 여러 마리 처음 = ch1_sight_2(+ sight_3 · 지목 안내).
        /// </summary>
        public static string TutorialFight(GameState s, int foes)
        {
            if (!s.Has("tip:tut_b1_plan_*")) return "ch1_sight_1";
            if (foes >= 2 && !s.Has("tip:tut_b2_plan_*")) return "ch1_sight_2";
            return null;
        }

        public static List<string> BattleTips(GameState s, string tutEnc, string moment, int turn)
        {
            var ids = Ch1.BattleTips(tutEnc, moment, turn, s);
            // 리에트 대화창 줄(08 v0.2, 12-07): 첫 싸움 배치 1턴 안내 앞 · 첫 경합 성공 직후
            if (tutEnc == "ch1_sight_1" && moment == "plan" && turn == 1 && s.Flags.Add("tw1:b1_r")) ids.Insert(0, "ch1_tw_b1_r");
            if (moment == "clash_win" && s.Flags.Add("tw1:clash_r")) ids.Add("ch1_tw_clash_r");
            if (tutEnc == "ch1_sight_2")
            {
                if (moment == "plan" && turn == 1 && s.Flags.Add("tip:tut_tw_target_1")) ids.Add("tut_tw_target_1"); // b2(지목 바꾸기) 뒤, b3 앞(스토리 세션 11-30)
                ids.AddRange(Ch1.BattleTips("ch1_sight_3", moment, turn, s));
            }
            return ids;
        }
    }
}
