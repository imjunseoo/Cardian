using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 2장 「나무꾼 실종」 진행(대본 Docs/STORY/06_ch2_script.md 1·3·4·9절). 진행은 깃발 + 본 의뢰(GameState.Quest)로 적는다.
    /// [A] 지부장실(자동) → [B] 그날 오후 구룩 → 집에서 자면 2일째 → [C] 게시판·모아 수락 → [D] 흔적 둘(순서 자유) →
    /// [E] 옛 회랑(녹슨 이빨) → [F] 오두막 → [G] 모아에게 보고.
    /// </summary>
    public static class Ch2
    {
        public const string QuestId = "q_ch2_woodcutter";
        public const string Started = "ch2_started", GurukMet = "ch2_guruk_met", Day2 = "ch2_day2", SheetSeen = "ch2_sheet_seen";
        public const string Trace1 = "ch2_trace1", Trace2 = "ch2_trace2", BossDone = "ch2_boss_done", HutDone = "ch2_hut_done", Ended = "ch2_ended";
        public const string RuneGot = "ch2_rune_got";
        public const int Reward = 50;

        // 곁가지(06 4절): 맡음 · 할 일 끝남 · 보상 받음
        public const string Vine = "sq2_vine", Sheep = "sq2_sheep", Cellar = "sq2_cellar", Mill = "sq2_mill", Guruk = "sq2_guruk";
        public static readonly string[] Sides = { Vine, Sheep, Cellar, Mill, Guruk };
        public static string On(string q) => q + "_on";
        public static string Met(string q) => q + "_met";   // 할 일(싸움·줍기·닦기) 끝남
        public static string Done(string q) => q + "_done"; // 보상까지 받음
        public const int MillSpots = 3;

        public static Quest Woodcutter() => new Quest { Id = QuestId, Title = "나무꾼 실종 수색", Goal = 2, RewardSilver = Reward };

        static bool Once(GameState s, string flag) => s.Flags.Add(flag);

        /// <summary>2장에 들어왔는가(1장 보고 뒤 지부장실 장면을 봤다).</summary>
        public static bool Active(GameState s) => s.Has(Started);

        // ───────────── 단계 ─────────────

        public enum Step { Office, Afternoon, Sleep, Board, Search, Colonnade, Hut, Report, After }

        public static Step StepOf(GameState s)
        {
            if (!s.Has(Started)) return Step.Office;
            if (!s.Has(Day2)) return s.Has(GurukMet) ? Step.Sleep : Step.Afternoon;
            var q = s.Quest;
            if (q == null || q.Id != QuestId || q.Stage == QuestStage.Offered) return Step.Board;
            if (q.Stage == QuestStage.Reported) return Step.After;
            if (q.Stage == QuestStage.Done) return Step.Report;
            if (!(s.Has(Trace1) && s.Has(Trace2))) return Step.Search;
            if (!s.Has(BossDone)) return Step.Colonnade;
            return Step.Hut;
        }

        public static int Traces(GameState s) => (s.Has(Trace1) ? 1 : 0) + (s.Has(Trace2) ? 1 : 0);

        /// <summary>지부장실 장면이 끝남: 룬 각인 카드를 받고, 본 의뢰는 2일째 게시판에 걸릴 때까지 "제안 전".</summary>
        public static void StartChapter(GameState s)
        {
            if (!Once(s, Started)) return;
            if (Once(s, RuneGot)) s.Grant("rune");
            s.Quest = Woodcutter();
        }

        /// <summary>집 침대: [B] 구룩을 만난 뒤 자면 다음 날 아침. true = 하루가 넘어감(06 1절 확정).</summary>
        public static bool CanSleep(GameState s) => s.Has(Started) && s.Has(GurukMet) && !s.Has(Day2);

        public static bool Sleep(GameState s)
        {
            if (!CanSleep(s)) return false;
            s.Flags.Add(Day2);
            s.Rest();
            return true;
        }

        /// <summary>모아에게 수락 → 돌다리가 열린다.</summary>
        public static bool Accept(GameState s)
        {
            if (StepOf(s) != Step.Board) return false;
            if (s.Quest == null || s.Quest.Id != QuestId) s.Quest = Woodcutter();
            return s.Quest.Accept();
        }

        public static bool BridgeOpen(GameState s) => StepOf(s) >= Step.Search;
        public static bool ColonnadeOpen(GameState s) => StepOf(s) >= Step.Colonnade;
        public static bool HutOpen(GameState s) => s.Has(BossDone);

        /// <summary>흔적 n(1·2)을 찾음. 둘 다 찾은 순간이면 true(알림 "흔적이 옛 회랑을 가리킨다").</summary>
        public static bool FindTrace(GameState s, int n)
        {
            if (StepOf(s) != Step.Search) return false;
            if (!Once(s, n == 1 ? Trace1 : Trace2)) return false;
            if (s.Quest != null) s.Quest.Count = Traces(s);
            return Traces(s) == 2;
        }

        public static void BeatBoss(GameState s)
        {
            if (StepOf(s) != Step.Colonnade) return;
            s.Flags.Add(BossDone);
            s.BlankCards++; // 큰 빈 패(06 5절) — 빈 패 수에 같이 센다
            s.Flags.Add("item_blank_card_big");
        }

        /// <summary>오두막에서 나무꾼을 찾음(전환점) → 본 의뢰 달성.</summary>
        public static void FindWoodcutter(GameState s)
        {
            if (StepOf(s) != Step.Hut) return;
            s.Flags.Add(HutDone);
            s.Quest.Count = s.Quest.Goal;
            s.Quest.Stage = QuestStage.Done;
        }

        /// <summary>모아에게 보고: 보상 은화. 2장 끝.</summary>
        public static int Report(GameState s)
        {
            if (StepOf(s) != Step.Report) return 0;
            int r = s.ReportQuest();
            s.Flags.Add(Ended);
            return r;
        }

        // ───────────── 곁가지 ─────────────

        public static bool SideActive(GameState s, string q) => s.Has(On(q)) && !s.Has(Done(q));

        /// <summary>게시판에 걸린 작은 의뢰(2일째부터, 맡기 전). 구룩의 부탁은 구룩에게서.</summary>
        public static List<string> BoardSides(GameState s)
        {
            var l = new List<string>();
            if (!s.Has(Day2)) return l;
            foreach (var q in new[] { Vine, Sheep, Cellar, Mill }) if (!s.Has(On(q))) l.Add(q);
            return l;
        }

        public static bool TakeSide(GameState s, string q)
        {
            if (q == Guruk ? !s.Has(Day2) : !BoardSides(s).Contains(q)) return false;
            return Once(s, On(q));
        }

        /// <summary>곁가지 할 일을 마침(싸움 이김 · 양 찾음 · 각인판 3곳 · 서 있는 놈 눕힘).</summary>
        public static bool MeetSide(GameState s, string q) => SideActive(s, q) && Once(s, Met(q));

        public static string MillSpotFlag(int i) => Mill + "_spot" + i;

        public static int MillCount(GameState s)
        {
            int n = 0;
            for (int i = 1; i <= MillSpots; i++) if (s.Has(MillSpotFlag(i))) n++;
            return n;
        }

        /// <summary>방앗간 각인판 i번 닦기. 셋 다 닦으면 할 일 끝.</summary>
        public static bool WipeMill(GameState s, int i)
        {
            if (!SideActive(s, Mill) || !Once(s, MillSpotFlag(i))) return false;
            if (MillCount(s) >= MillSpots) s.Flags.Add(Met(Mill));
            return true;
        }

        /// <summary>보상(06 4절 확정). 알림 문구 id(없으면 null).</summary>
        public static string SideReward(GameState s, string q)
        {
            if (!s.Has(Met(q)) || !Once(s, Done(q))) return null;
            switch (q)
            {
                case Vine: s.Silver += 25; break;
                case Sheep: s.Silver += 10; s.Home.Grant("home_wool_rug"); break;
                case Cellar: s.Silver += 15; s.Rest(); break; // 미나의 밥 = HP 가득
                case Mill: s.Silver += 8; s.Home.Grant("home_mill_model"); break;
                case Guruk: s.Silver += 20; s.Home.Grant("home_gear_chime"); break;
            }
            return q + "_note_done";
        }

        // ───────────── HUD · 길 안내 ─────────────

        /// <summary>본 의뢰 HUD 맨 위 줄 id({n} = 흔적 수).</summary>
        public static string GoalLine(GameState s)
        {
            switch (StepOf(s))
            {
                case Step.Afternoon: return "ch2_goal_guruk";
                case Step.Sleep: return "ch2_goal_home";
                case Step.Board: return s.Has(SheetSeen) ? "ch2_goal_board_moa" : "ch2_goal_board";
                case Step.Search: return "ch2_goal_trace";
                case Step.Colonnade: return "ch2_goal_colonnade";
                case Step.Hut: return "ch2_goal_hut";
                case Step.Report: return "ch2_goal_report";
                default: return null;
            }
        }

        public static List<KeyValuePair<string, int>> SideLines(GameState s)
        {
            var l = new List<KeyValuePair<string, int>>();
            foreach (var q in Sides)
            {
                if (!SideActive(s, q)) continue;
                bool met = s.Has(Met(q));
                if (q == Mill && !met) l.Add(new KeyValuePair<string, int>(Mill + "_goal", MillCount(s)));
                else l.Add(new KeyValuePair<string, int>(q + (met ? "_goal_return" : "_goal"), 0));
            }
            return l;
        }

        /// <summary>본 의뢰의 다음 할 일 자리(지도 물건). 흔적은 아직 못 찾은 앞 것부터.</summary>
        public static Ch1.Waypoint MainWaypoint(GameState s)
        {
            switch (StepOf(s))
            {
                case Step.Afternoon: return new Ch1.Waypoint("mornhill", "npc", "guruk");
                case Step.Sleep: return new Ch1.Waypoint("riet_home", "furn", "home_bed");
                case Step.Board: return s.Has(SheetSeen) ? new Ch1.Waypoint("guild_hall", "npc", "moa") : new Ch1.Waypoint("guild_hall", "board", null); // 2장 게시판은 길드 홀 안(바깥 게시판은 1장만)
                case Step.Search: return new Ch1.Waypoint("forest_north", "trace", s.Has(Trace1) ? "ch2_trace2" : "ch2_trace1");
                case Step.Colonnade: return new Ch1.Waypoint("old_colonnade", "foe", "ch2_boss_rusttooth");
                case Step.Hut: return new Ch1.Waypoint("woodcutter_hut", "npc", "woodcutter");
                case Step.Report: return new Ch1.Waypoint("guild_hall", "npc", "moa");
                default: return null;
            }
        }

        /// <summary>곁가지의 다음 할 일 자리.</summary>
        public static Ch1.Waypoint SideWaypoint(GameState s, string q)
        {
            if (!SideActive(s, q)) return null;
            bool met = s.Has(Met(q));
            switch (q)
            {
                case Vine: return met ? new Ch1.Waypoint("guild_hall", "board", null) : new Ch1.Waypoint("vine_hollow", "foe", "ch2_fight_vine");
                case Sheep: return met ? new Ch1.Waypoint("mornhill", "npc", "shepherd") : new Ch1.Waypoint("start_forest", "pick", "sq2_sheep_pick");
                case Cellar: return met ? new Ch1.Waypoint("mornhill", "npc", "mina") : new Ch1.Waypoint("inn_cellar", "foe", "ch2_fight_cellar");
                case Mill: return met ? new Ch1.Waypoint("mornhill", "npc", "torben") : new Ch1.Waypoint("mornhill", "pick", MillSpotFlag(MillCount(s) + 1));
                case Guruk: return met ? new Ch1.Waypoint("mornhill", "npc", "guruk") : new Ch1.Waypoint("goblin_village", "foe", "ch2_fight_stander");
            }
            return null;
        }

        // ───────────── 대화 ─────────────

        /// <summary>2장 NPC 대화(06 8·9·11절). Event: "ch2_accept" · "ch2_report" · "guruk_met" · "rest" · "shop:가게" · 곁가지 "sq2_*_reward".</summary>
        public static Ch1.Talk TalkTo(string npc, GameState s)
        {
            var t = new Ch1.Talk();
            var st = StepOf(s);
            bool day1 = st <= Step.Sleep;
            switch (npc)
            {
                case "moa":
                    if (day1) t.Lines.Add("ch2_moa_day1_1");
                    else if (st == Step.Board)
                    {
                        if (s.Has(SheetSeen)) { t.Add("ch2_moa_accept_", 1, 10); t.Event = "ch2_accept"; }
                        else t.Lines.Add(Once(s, "ch2_moa_before_seen") ? "ch2_moa_before_1" : "ch2_moa_before_r1");
                    }
                    else if (st == Step.Report) { t.Add("ch2_report_", 1, 12); t.Event = "ch2_report"; }
                    else if (st == Step.After) t.Lines.Add("ch2_moa_after_r1");
                    else t.Lines.Add(s.Flags.Add("ch2_moa_alt") ? "ch2_moa_search_r1" : RemoveAnd(s, "ch2_moa_alt", "ch2_moa_search_r2"));
                    break;
                case "helda":
                    t.Lines.Add(day1 ? "ch2_helda_day1_1" : st <= Step.Colonnade ? "ch2_helda_search_1" : st == Step.Hut || st == Step.Report ? "ch2_helda_hut_1" : "ch2_helda_after_1");
                    break;
                case "guruk":
                    if (st == Step.Afternoon) { t.Add("ch2_guruk_meet_", 1, 10); t.Event = "guruk_met"; }
                    else if (s.Has(Day2) && !s.Has(On(Guruk))) { t.Add("sq2_guruk_offer_", 1, 4); t.Event = "side:" + Guruk; }
                    else if (SideActive(s, Guruk) && s.Has(Met(Guruk))) { t.Add("sq2_guruk_done_", 1, 3); t.Event = "reward:" + Guruk; }
                    else if (SideActive(s, Guruk)) t.Lines.Add("sq2_guruk_active_1");
                    else { t.Lines.Add(s.Has(Done(Guruk)) ? "sq2_guruk_after_1" : "ch2_guruk_r1"); if (s.Has(Day2)) t.Event = "shop:guruk"; }
                    break;
                case "dowin":
                    if (st == Step.Search) t.Lines.Add(Once(s, "ch2_dowin_camp_seen") ? "ch2_dowin_camp_1" : "ch2_dowin_camp_search_1");
                    else if (st == Step.Colonnade) t.Lines.Add("ch2_dowin_camp_colonnade_1");
                    else if (st == Step.Hut) t.Lines.Add("ch2_dowin_camp_hut_1");
                    else t.Lines.Add("ch2_dowin_after_1");
                    if (st >= Step.Search && st <= Step.Hut) { t.Lines.Add("ch2_dowin_rest_1"); t.Event = "rest"; }
                    break;
                case "torben":
                    if (SideActive(s, Mill) && s.Has(Met(Mill))) { t.Add("sq2_mill_done_", 1, 3); t.Event = "reward:" + Mill; }
                    else t.Lines.Add(day1 ? "ch2_torben_day1_1" : st >= Step.After ? "ch2_torben_after_1" : "ch2_torben_search_1");
                    break;
                case "mina":
                    if (SideActive(s, Cellar) && s.Has(Met(Cellar))) { t.Add("sq2_cellar_done_", 1, 3); t.Event = "reward:" + Cellar; }
                    else { t.Lines.Add(day1 ? "ch2_mina_day1_1" : st >= Step.After ? "ch2_mina_after_1" : "ch2_mina_search_1"); t.Event = "shop:mina"; }
                    break;
                case "stall":
                    t.Lines.Add(day1 ? "ch2_boro_day1_1" : "ch2_boro_after_1");
                    t.Event = "shop:stall";
                    break;
                case "shepherd":
                    if (SideActive(s, Sheep) && s.Has(Met(Sheep))) { t.Add("sq2_sheep_done_", 1, 3); t.Event = "reward:" + Sheep; }
                    else t.Lines.Add(s.Has(Done(Sheep)) ? "sq2_sheep_after_1" : "sq2_sheep_offer_1");
                    break;
                case "mirel":
                    t.Lines.Add(st == Step.Hut ? "ch2_mirel_camp_1" : s.Flags.Add("ch2_mirel_alt") ? "ch2_mirel_inn_r1" : RemoveAnd(s, "ch2_mirel_alt", "ch2_mirel_inn_r2"));
                    break;
                case "woodcutter":
                    if (st == Step.Hut) { t.Add("ch2_hut_", 1, 11); t.Event = "ch2_hut"; }
                    else t.Lines.Add(s.Flags.Add("ch2_wc_alt") ? "ch2_woodcutter_after_1" : RemoveAnd(s, "ch2_wc_alt", "ch2_woodcutter_after_r1"));
                    break;
            }
            return t;
        }

        static string RemoveAnd(GameState s, string flag, string line) { s.Flags.Remove(flag); return line; }

        /// <summary>이야기 물건 줄(UI 16-2): 2장에서 생기는 것.</summary>
        public static void AddItems(GameState s, List<Ch1.ItemRow> l)
        {
            if (s.Has("item_blank_card_big")) l.Add(new Ch1.ItemRow { Id = "item_blank_card_big", TextId = "item_blank_card_big", Count = 1 });
        }
    
        // ───────────── 전투 안내(06 13·15절 tut_*, 사용자 11-27 "처음 만난 적 소개 상자") ─────────────

        /// <summary>새 적 id → (소개 글 id, 버릇 글 id). 처음 만난 싸움의 배치 때 한 번만(보스가 부른 졸개도 그 다음 배치 때).</summary>
        static readonly (string foe, string intro, string habit)[] Intros =
        {
            ("sling_goblin", "enemy_sling_goblin", "tut_habit_sling"),
            ("gear_rat", "enemy_gear_rat", "tut_habit_rat"),
            ("stander", "enemy_stander", "tut_habit_stander"),
            ("rusttooth", "enemy_rusttooth", "tut_habit_rusttooth"),
        };

        /// <summary>2장 전투 안내 글 id들. moment = plan · enemy · clash, foes = 지금 살아 있는 적 id들. 한 번 본 것은 다시 안 뜬다.</summary>
        public static List<string> BattleTips(string moment, int turn, IEnumerable<string> foes, GameState s)
        {
            var ids = new List<string>();
            if (!Active(s) && !TowerStory.Active(s)) return ids; // 탑 출근판: 처음 만난 적 소개·녹슨 이빨 안내도
            var set = new HashSet<string>(foes);
            if (moment == "plan")
            {
                if (s.OwnedCount("rune") > 0 && Once(s, "tip:tut_rune_1")) { ids.Add("tut_rune_1"); ids.Add("tut_rune_2"); }
                foreach (var (foe, intro, habit) in Intros)
                    if (set.Contains(foe) && Once(s, "seen:" + foe)) { ids.Add(intro); ids.Add(habit); }
                if (set.Contains("rusttooth") && Once(s, "tip:tut_boss_1")) ids.Add("tut_boss_1");
            }
            else if (moment == "clash")
            {
                if (set.Contains("rusttooth") && Once(s, "tip:tut_boss_clash_1")) ids.Add("tut_boss_clash_1");
                else if (set.Contains("sling_goblin") && Once(s, "tip:tut_sling_2")) { ids.Add("tut_sling_2"); ids.Add("tut_sling_4"); }
            }
            return ids;
        }

        /// <summary>2장 안내가 가리키는 곳(Ch1.TipTarget과 같은 이름): 적 소개·버릇 = 적, 룬 = 손패.</summary>
        public static string TipTarget(string id) =>
            id.StartsWith("enemy_") || id.StartsWith("tut_habit_") || id == "tut_boss_1" ? "enemy" : id.StartsWith("tut_rune_") ? "hand" : null;
    }
}
