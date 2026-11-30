using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 1장 「출근」의 진행 규칙(순수 C#): 누구에게 말을 걸면 어떤 대사가 나오는가.
    /// 대사 문구는 Docs/STORY/04_ch1_script.md → Resources/Story/ch1.json, 여기서는 id만 고른다.
    /// </summary>
    public static class Ch1
    {
        public const string MoaMet = "ch1_moa_met", MoaStamped = "ch1_moa_stamped", MoaAlt = "ch1_moa_alt";
        public const string DowinMet = "ch1_dowin_met", DowinSent = "ch1_dowin_sent";
        public const string MinaMet = "ch1_mina_met", FogSeen = "ch1_fog_seen";
        const string DowinGate1 = "ch1_dowin_gate_1", DowinGate2 = "ch1_dowin_gate_2", DowinGate3 = "ch1_dowin_gate_3";
        /// <summary>스토리 아이템: 도윈의 한 발(부싯돌 각인탄). 1장에서 리에트가 맡아 두고 4장 이끼 거한전에서 돌려준다.</summary>
        public const string Bullet = "item_dowin_bullet";
        public const string Ended = "ch1_ended";
        /// <summary>첫 장면(꿈 → 집에서 깨어남)을 봤는가.</summary>
        public const string DreamSeen = "ch1_dream_seen";

        // 곁가지 의뢰(CH1_PLAN 5-4절): 본 의뢰를 수락한 뒤 말을 걸면 맡는다. 진행은 깃발로 적는다.
        public const string TorbenOn = "sq_torben_on", TorbenGot = "sq_torben_got", TorbenDone = "sq_torben_done";
        public const string MinaOn = "sq_mina_on", MinaDone = "sq_mina_done";
        public const string TorbenPick = "sq_torben_pick", MinaPick = "sq_mina_pick";
        public const int MinaGoal = 3, TorbenSilver = 12;

        public sealed class Talk
        {
            public readonly List<string> Lines = new List<string>();
            /// <summary>대사가 끝난 뒤 일어나는 일: "report"(의뢰 보고 + 1장 끝 장면), "dowin_run"(도윈이 숲 문으로 감), 없으면 null.</summary>
            /// <summary>곁가지: "side_accept"(맡음) · "sq_torben_reward" · "sq_mina_reward"(보상) · "shop:가게"(대사 뒤 가게 창) · "pick"(주움).</summary>
            public string Event;

            public Talk Add(string prefix, int from, int to)
            {
                for (int i = from; i <= to; i++) Lines.Add(prefix + i);
                return this;
            }
        }

        /// <summary>도윈은 수락 뒤 리에트가 망을 보라고 시키면 숲 문으로 옮겨 간다.</summary>
        public static bool DowinAtGate(GameState s) => s.Has(DowinSent) || TowerStory.Active(s); // 탑 출근판: 처음부터 숲 어귀(탑 입구) 옆

        /// <summary>수락 전에는 숲 문을 못 나간다("의뢰서 없이 가면 공짜 노동이야").</summary>
        public static bool GateOpen(GameState s) => s.Quest == null || s.Quest.Stage != QuestStage.Offered;

        /// <summary>안개 쪽으로 가려 할 때 리에트의 한마디: 처음 한 번은 긴 것, 그 뒤로는 짧은 것.</summary>
        public static string FogLine(GameState s) => Once(s, FogSeen) ? "ch1_fog_block_1" : "ch1_fog_block_r1";

        /// <summary>목격 지점 n(1~3)의 고블린이 지금 나와 있는가: 의뢰 진행 중이고 앞 지점을 끝냈을 때만(차례로 나타난다).</summary>
        public static bool SightOpen(int sight, GameState s) =>
            s.Quest != null && s.Quest.Stage == QuestStage.Active && s.Quest.Count == sight - 1;

        /// <summary>HUD에 띄울 다음 목격 지점 문구 id(진행 중이 아니면 null).</summary>
        public static string GoalLine(GameState s) =>
            s.Quest != null && s.Quest.Stage == QuestStage.Active && s.Quest.Count < s.Quest.Goal ? "ch1_goal_" + (s.Quest.Count + 1) : null;

        public static readonly string[] GoalFallback = { "목격 지점: 벌목 자리", "목격 지점: 연못가", "목격 지점: 돌다리 앞" };

        // ───────────── 전투 튜토리얼(CH1_PLAN 5-3절) ─────────────
        // 전투 규칙은 바뀔 수 있다 → 여기는 "언제 무엇을 띄울지"만 정하고, 글은 ch1.json(tut_*)에서 읽는다.

        public sealed class Tip
        {
            /// <summary>싸움 id(null = 아무 싸움). 시점: plan(배치 시작) · enemy(적 공격 직전) · clash(맞댐 시작). 턴(0 = 아무 턴).</summary>
            public readonly string Enc, Moment;
            public readonly int Turn;
            public readonly string[] Lines;
            public Tip(string enc, string moment, int turn, params string[] lines) { Enc = enc; Moment = moment; Turn = turn; Lines = lines; }
            public string Flag => "tip:" + Lines[0];
        }

        /// <summary>글 id 끝의 "_*" = 대본에 있는 만큼(_1, _2, …). 화면 쪽(StoryDb.Expand)이 풀어 준다.</summary>
        public static readonly Tip[] Tips =
        {
            new Tip("ch1_sight_1", "plan", 1, "tut_b1_plan_*"),
            new Tip("ch1_sight_1", "enemy", 1, "tut_b1_enemy_*"),
            new Tip("ch1_sight_1", "plan", 2, "ch1_battle_hint", "tut_b1_habit_*"), // 버릇: 리에트의 한마디 + 규칙을 풀어 쓴 안내(칸 위 표식을 가리킨다)
            new Tip(null, "clash", 0, "tut_clash_*"),
            new Tip("ch1_sight_2", "plan", 1, "tut_b2_plan_*"),
            new Tip("ch1_sight_3", "plan", 1, "tut_b3_plan_*"),
        };

        /// <summary>
        /// 그 안내가 화면의 어디를 가리키는가(UI_SPEC 12-2): slots(칸 셋) · slot0~2 · hand(손패) · enemy(적) · start(전투 개시) · 없으면 null.
        /// 전투 화면이 바뀌면 여기와 글만 고친다.
        /// </summary>
        public static string TipTarget(string id)
        {
            switch (id)
            {
                case "tut_b1_plan_1": return "slots";
                case "tut_b1_plan_2": return "slot0";
                case "tut_b1_plan_3": return "slots";
                case "tut_b1_plan_4": case "tut_b1_plan_5": return "hand";
                case "tut_b1_enemy_1": case "tut_b1_enemy_2": return "slots";
                case "ch1_battle_hint": case "tut_b1_habit_1": case "tut_b1_habit_2": return "habit"; // 그 적이 다시 노릴 칸(없으면 칸 셋)
                case "tut_b2_plan_1": case "tut_b2_plan_2": return "enemy";
                case "tut_b3_plan_1": case "tut_b3_plan_2": return "enemy";
                case "tut_tw_target_1": return "enemy";
                default: return null;
            }
        }

        /// <summary>"직접 해 보기" 안내인가(그 행동을 해야 넘어간다). 지금은 적 지목 바꾸기 하나.</summary>
        public static bool TipDo(string id) => id == "tut_b2_plan_1";

        /// <summary>지금 띄울 안내 글 id들(없으면 빈 목록). 한 번 본 안내는 다시 안 뜬다.</summary>
        public static List<string> BattleTips(string encId, string moment, int turn, GameState s)
        {
            var ids = new List<string>();
            foreach (var t in Tips)
            {
                if (t.Moment != moment || (t.Enc != null && t.Enc != encId) || (t.Turn != 0 && t.Turn != turn)) continue;
                if (Once(s, t.Flag)) ids.AddRange(t.Lines);
            }
            return ids;
        }

        public static string BlankLine(int blankCards) => blankCards >= 1 && blankCards <= 3 ? "ch1_blank_" + blankCards : null;

        static bool Once(GameState s, string flag) => s.Flags.Add(flag);

        // ───────────── 곁가지 의뢰 ─────────────

        public static int MinaCount(GameState s)
        {
            int n = 0;
            foreach (var f in s.Flags) if (f.StartsWith(MinaPick + ":", System.StringComparison.Ordinal)) n++;
            return n;
        }

        /// <summary>숲의 줍는 자리(지도 JSON kind = pick)의 깃발 이름.</summary>
        public static string PickFlag(string id, string map, int x, int y) => $"{id}:{map}:{x},{y}";

        /// <summary>그 줍는 자리가 지금 보이는가(맡은 의뢰의 것이고 아직 안 주웠을 때).</summary>
        public static bool PickOpen(string id, string flag, GameState s)
        {
            if (id == TorbenPick) return s.Has(TorbenOn) && !s.Has(TorbenGot);
            if (id == MinaPick) return s.Has(MinaOn) && !s.Has(MinaDone) && !s.Has(flag) && MinaCount(s) < MinaGoal;
            return false;
        }

        /// <summary>줍는다: 깃발을 적고 리에트의 한마디를 돌려준다(이미 주웠거나 맡지 않았으면 빈 대사).</summary>
        public static Talk TakePick(string id, string flag, GameState s)
        {
            var t = new Talk();
            if (!PickOpen(id, flag, s)) return t;
            if (id == TorbenPick) { s.Flags.Add(TorbenGot); t.Lines.Add("sq_torben_pick_1"); }
            else { bool first = MinaCount(s) == 0; s.Flags.Add(flag); if (first) t.Lines.Add("sq_mina_pick_1"); }
            t.Event = "pick";
            return t;
        }

        /// <summary>보상을 준다(대사가 끝난 뒤). 알림 문구 id를 돌려준다.</summary>
        public static string SideReward(string evt, GameState s)
        {
            if (evt == "sq_torben_reward" && s.Has(TorbenGot) && s.Flags.Add(TorbenDone))
            {
                s.Silver += TorbenSilver;
                s.Home.Grant("home_shelf");
                return "sq_torben_note_done";
            }
            if (evt == "sq_mina_reward" && MinaCount(s) >= MinaGoal && s.Flags.Add(MinaDone))
            {
                s.Grant("potion");
                s.Home.Grant("home_rug");
                return "sq_mina_note_done";
            }
            return null;
        }

        // ───────────── 길 안내(사용자 요청 2026-11-25) ─────────────
        // "메인퀘스트나 내가 목표로 설정한 퀘스트에 따라 안내" — 지금 따라가는 의뢰의 다음 할 일이 어느 지도의 무엇인지 알려 준다.
        // 실제 칸·길은 필드(IsoField)가 지도에서 찾는다.

        public sealed class Waypoint
        {
            /// <summary>Map = 지도 이름. Kind = 지도 물건 종류(npc · board · foe · pick), Id = 그 물건의 id.</summary>
            public readonly string Map, Kind, Id;
            public Waypoint(string map, string kind, string id) { Map = map; Kind = kind; Id = id; }
        }

        public const string TrackMain = "main", TrackTorben = "sq_torben", TrackMina = "sq_mina";
        const string TrackFlag = "track:";
        /// <summary>길 안내를 끈 상태(G 키).</summary>
        public const string GuideOff = "guide_off";

        static bool SideActive(GameState s, string key) =>
            key == TrackTorben ? s.Has(TorbenOn) && !s.Has(TorbenDone) : key == TrackMina && s.Has(MinaOn) && !s.Has(MinaDone);

        static bool MainActive(GameState s) => s.Quest != null && s.Quest.Stage != QuestStage.Reported;

        /// <summary>지금 따라가는 의뢰: 고른 곁가지가 아직 진행 중이면 그것, 아니면 본 의뢰, 본 의뢰가 끝났으면 남은 곁가지. 없으면 null.</summary>
        public static string Tracked(GameState s)
        {
            foreach (var key in new[] { TrackTorben, TrackMina })
                if (s.Has(TrackFlag + key) && SideActive(s, key)) return key;
            if (MainActive(s)) return TrackMain;
            foreach (var key in new[] { TrackTorben, TrackMina })
                if (SideActive(s, key)) return key;
            return null;
        }

        /// <summary>따라갈 의뢰를 고른다(HUD의 의뢰 줄을 누름). 진행 중이 아닌 것은 못 고른다.</summary>
        public static bool Track(GameState s, string key)
        {
            if (key != TrackMain && !SideActive(s, key)) return false;
            if (key == TrackMain && !MainActive(s)) return false;
            s.Flags.Remove(TrackFlag + TrackTorben); s.Flags.Remove(TrackFlag + TrackMina);
            if (key != TrackMain) s.Flags.Add(TrackFlag + key);
            return true;
        }

        /// <summary>그 의뢰의 다음 할 일이 있는 곳(없으면 null).</summary>
        public static Waypoint WaypointOf(string key, GameState s)
        {
            if (key == TrackMain && TowerStory.Active(s)) return TowerStory.Waypoint(s);
            if (key != TrackMain && TowerStory.Active(s) && SideActive(s, key))   // 곁가지: 탑에서 주움 → 탑 입구, 주웠으면 맡긴 사람
                return key == TrackTorben ? (s.Has(TorbenGot) ? new Waypoint("mornhill", "npc", "torben") : new Waypoint("mornhill", "npc", "dowin"))
                                          : (MinaCount(s) >= MinaGoal ? new Waypoint("mornhill", "npc", "mina") : new Waypoint("mornhill", "npc", "dowin"));
            if (key == TrackMain)
            {
                var q = s.Quest;
                if (q == null) return null;
                switch (q.Stage)
                {
                    case QuestStage.Offered: return s.Has(MoaMet) ? new Waypoint("guild_hall", "board", null) : new Waypoint("guild_hall", "npc", "moa");
                    case QuestStage.Active:
                        if (!s.Has(MoaStamped)) return new Waypoint("guild_hall", "npc", "moa");
                        if (!s.Has(DowinSent)) return new Waypoint("mornhill", "npc", "dowin");
                        return new Waypoint("start_forest", "foe", "ch1_sight_" + (q.Count + 1));
                    case QuestStage.Done: return new Waypoint("guild_hall", "npc", "moa");
                    default: return null;
                }
            }
            if (key == TrackTorben && SideActive(s, key)) return s.Has(TorbenGot) ? new Waypoint("mornhill", "npc", "torben") : new Waypoint("start_forest", "pick", TorbenPick);
            if (key == TrackMina && SideActive(s, key)) return MinaCount(s) >= MinaGoal ? new Waypoint("mornhill", "npc", "mina") : new Waypoint("start_forest", "pick", MinaPick);
            return null;
        }

        public static Waypoint CurrentWaypoint(GameState s)
        {
            string key = Tracked(s);
            return key != null ? WaypointOf(key, s) : null;
        }

        // ───────────── 소지품(UI_SPEC 13-1) ─────────────

        public sealed class ItemRow
        {
            /// <summary>Id = 물건 id(그림 ui_items/&lt;item_ 뺀 이름&gt;). TextId = 이름·설명을 읽을 대본 id. Unit = 세는 말(없으면 null).</summary>
            public string Id, TextId, Unit;
            public int Count;
        }

        /// <summary>지금 가진 이야기 물건: 빈 패가 맨 위, 나머지는 얻는 순. 돌려주거나 다 쓴 것은 빠진다.</summary>
        public static List<ItemRow> Items(GameState s)
        {
            var l = new List<ItemRow>();
            if (s.BlankCards > 0)
            {
                bool ended = s.Quest != null && s.Quest.Stage == QuestStage.Reported;
                string text = ended ? "item_blank_card_end" : s.BlankCards >= 3 ? "item_blank_card_3" : s.BlankCards == 2 ? "item_blank_card_2" : "item_blank_card";
                l.Add(new ItemRow { Id = "item_blank_card", TextId = text, Count = s.BlankCards, Unit = "장" });
            }
            if (s.Has(Bullet)) l.Add(new ItemRow { Id = Bullet, TextId = Bullet, Count = 1 });
            if (TowerStory.Active(s) && s.Quest != null && s.Quest.Stage != QuestStage.Offered) // 귀환석(10층에서 갈라짐 → 보고 뒤 새것)
            {
                bool cracked = s.Has(TowerStory.StoneCracked) && !s.Has(TowerStory.StoneNew);
                l.Add(new ItemRow { Id = cracked ? "item_return_stone_cracked" : "item_return_stone", TextId = cracked ? "item_return_stone_cracked" : "item_return_stone", Count = 1 });
            }
            if (s.Has(TorbenGot) && !s.Has(TorbenDone)) l.Add(new ItemRow { Id = "item_torben_box", TextId = "item_torben_box", Count = 1 });
            int m = MinaCount(s);
            if (m > 0 && !s.Has(MinaDone)) l.Add(new ItemRow { Id = "item_dew_mushroom", TextId = "item_dew_mushroom", Count = m, Unit = "송이" });
            Ch3.AddItems(s, l);
            return l;
        }

        /// <summary>전투 안내를 본 기록이 있는가(설정의 [다시 보기]를 켤지).</summary>
        public static bool HasTipRecord(GameState s)
        {
            foreach (var f in s.Flags) if (f.StartsWith("tip:", System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>전투 안내를 본 기록을 지운다 → 다음 전투부터 처음처럼 다시 나온다.</summary>
        public static int ResetTips(GameState s) => s.Flags.RemoveWhere(f => f.StartsWith("tip:", System.StringComparison.Ordinal));

        /// <summary>HUD에 띄울 곁가지 의뢰 줄: (문구 id, {n}에 넣을 수).</summary>
        public static List<KeyValuePair<string, int>> SideLines(GameState s)
        {
            var l = new List<KeyValuePair<string, int>>();
            if (s.Has(TorbenOn) && !s.Has(TorbenDone)) l.Add(new KeyValuePair<string, int>(s.Has(TorbenGot) ? "sq_torben_goal_return" : "sq_torben_goal", 0));
            if (s.Has(MinaOn) && !s.Has(MinaDone))
            {
                int n = MinaCount(s);
                l.Add(new KeyValuePair<string, int>(n >= MinaGoal ? "sq_mina_goal_return" : "sq_mina_goal", n));
            }
            return l;
        }

        public static Talk TalkTo(string npc, GameState s)
        {
            var t = new Talk();
            var stage = s.Quest != null ? s.Quest.Stage : QuestStage.Reported;
            switch (npc)
            {
                case "moa":
                    if (stage == QuestStage.Offered)
                    {
                        if (Once(s, MoaMet)) t.Add("ch1_moa_before_", 1, 5); else t.Lines.Add("ch1_moa_before_r1");
                    }
                    else if (stage == QuestStage.Active)
                    {
                        if (Once(s, MoaStamped)) t.Add("ch1_moa_accept_", 1, 4);
                        else if (Once(s, MoaAlt)) t.Lines.Add("ch1_moa_active_r1");
                        else { s.Flags.Remove(MoaAlt); t.Lines.Add("ch1_moa_active_r2"); } // 번갈아
                    }
                    else if (stage == QuestStage.Done)
                    {
                        t.Add("ch1_moa_done_", 1, 4).Add("ch1_end_", 1, 7); // 헬다 등장 장면까지(연출 순서는 대본 5-3절, 필드가 맡는다)
                        t.Event = "report";
                    }
                    else t.Lines.Add("ch1_moa_after_r1");
                    break;

                case "dowin":
                    if (stage == QuestStage.Offered)
                    {
                        if (Once(s, DowinMet)) t.Add("ch1_dowin_before_", 1, 2); else t.Lines.Add("ch1_dowin_before_r1");
                    }
                    else if (stage == QuestStage.Active)
                    {
                        if (Once(s, DowinSent))
                        {
                            // 리에트가 탄을 맡고 망을 보라고 시킨다(대본 3-2). 탄은 스토리 아이템으로 남는다.
                            t.Add("ch1_dowin_accept_", 1, 7);
                            t.Lines.Add("ch1_deck_hint");
                            s.Flags.Add(Bullet);
                            t.Event = "dowin_run";
                        }
                        else if (s.Has(DowinGate1) && s.Has(DowinGate2) && Once(s, DowinGate3)) t.Add("ch1_dowin_active_r", 4, 5); // 숲 문에서 세 번째
                        else
                        {
                            if (!Once(s, DowinGate1)) Once(s, DowinGate2);
                            if (s.Quest.Count >= 1) t.Add("ch1_dowin_active_r", 2, 3);
                            else t.Lines.Add("ch1_dowin_active_r1");
                        }
                    }
                    else if (stage == QuestStage.Done) t.Add("ch1_dowin_done_", 1, 2);
                    else t.Lines.Add("ch1_dowin_after_r1");
                    break;

                case "torben":
                    if (stage == QuestStage.Offered) t.Lines.Add("ch1_torben_before_1");
                    else if (Once(s, TorbenOn)) { t.Lines.Add("sq_torben_offer_*"); t.Event = "side_accept"; } // *: 대본에 있는 만큼(_1, _2, …)
                    else if (!s.Has(TorbenDone))
                    {
                        if (s.Has(TorbenGot)) { t.Lines.Add("sq_torben_done_*"); t.Event = "sq_torben_reward"; }
                        else t.Lines.Add("sq_torben_active_1");
                    }
                    else t.Lines.Add(stage == QuestStage.Active ? "ch1_torben_active_1" : stage == QuestStage.Done ? "ch1_torben_done_1" : "sq_torben_after_1");
                    break;

                case "stall":
                    t.Lines.Add(Once(s, "ch1_stall_met") ? "shop_stall_hello_*" : "ch1_stall_1");
                    t.Event = "shop:stall";
                    break;

                case "mina":
                    if (stage == QuestStage.Offered)
                    {
                        if (Once(s, MinaMet)) t.Add("ch1_mina_before_", 1, 5); else t.Lines.Add("ch1_mina_before_r1"); // 코트 소매 이야기는 처음 한 번만
                    }
                    else if (Once(s, MinaOn)) { t.Lines.Add("sq_mina_offer_*"); t.Event = "side_accept"; }
                    else if (!s.Has(MinaDone) && MinaCount(s) >= MinaGoal) { t.Lines.Add("sq_mina_done_*"); t.Event = "sq_mina_reward"; }
                    else
                    {
                        // 평소: 한마디 뒤에 가게 창(카드)
                        t.Lines.Add(!s.Has(MinaDone) ? "sq_mina_active_1" : stage == QuestStage.Reported ? "ch1_mina_after_1" : "sq_mina_after_1");
                        t.Event = "shop:mina";
                    }
                    break;
            }
            return t;
        }
    }
}
