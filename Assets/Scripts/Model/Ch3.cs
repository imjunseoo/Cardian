using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 3장 「붉은 나무 아래」 진행(대본 Docs/STORY/07_ch3_script.md 1·3·4·5절, ⚑ 15절 모두 안 A). 진행은 깃발 + 본 의뢰(GameState.Quest)로 적는다.
    /// [시작] 2장 뒤 집에서 자면 꿈 → [A] 길드 홀 모아 → [B] 길드 앞 미렐(사슬 걸기) → [C] 뿌리 길 → [D] 붉은 나무(싸움) → 뿌리 문양 셋 → 돌문(큰 빈 패)
    /// → [E] 벽화 넷 → [F] 맞댐의 마당(문지기 석상, 흘려받기) → [G] 빈 제단 → [H] 문 밖(3장 끝).
    /// </summary>
    public static class Ch3
    {
        public const string QuestId = "q_ch3_ruin";
        public const string Started = "ch3_started", MoaSeen = "ch3_moa_seen", Joined = "ch3_joined", TreeSeen = "ch3_tree_seen";
        public const string RootsWon = "foe:ch3_fight_roots", PathWon = "foe:ch3_fight_path";
        public const string DoorOpen = "ch3_door_open", MuralsDone = "ch3_murals_done", StatueDone = "foe:ch3_boss_statue", StatueSeen = "ch3_yard_seen";
        public const string AltarSeen = "ch3_altar_seen", Ended = "ch3_ended", LeafSeen = "ch3_leaf_seen";
        public const int Roots = 3, Murals = 4;

        // 곁가지(07 4절): 맡음 · 할 일 끝남 · 보상 받음 — 이름 규칙은 2장과 같다
        public const string Sheep = "sq3_sheep", Boro = "sq3_boro";
        public static readonly string[] Sides = { Sheep, Boro };
        public const int BoroPicks = 3;

        public static Quest Ruin() => new Quest { Id = QuestId, Title = "미렐 유적 조사 호위", Goal = 1, RewardSilver = 0, Stage = QuestStage.Active };

        static bool Once(GameState s, string flag) => s.Flags.Add(flag);

        /// <summary>3장에 들어왔는가(2장 끝 뒤 집에서 자고 꿈을 봤다).</summary>
        public static bool Active(GameState s) => s.Has(Started);

        /// <summary>2장을 마치고 아직 3장 꿈을 안 봤다 → 집 침대에서 자면 3장이 시작된다(07 1절).</summary>
        public static bool CanStart(GameState s) => s.Has(Ch2.Ended) && !s.Has(Started);

        // ───────────── 단계 ─────────────

        public enum Step { Guild, Gate, Go, Roots, Door, Mural, Yard, Altar, End }

        public static Step StepOf(GameState s)
        {
            if (!s.Has(MoaSeen)) return Step.Guild;
            if (!s.Has(Joined)) return Step.Gate;
            if (!s.Has(RootsWon)) return Step.Go;
            if (RootCount(s) < Roots) return Step.Roots;
            if (!s.Has(DoorOpen)) return Step.Door;
            if (!s.Has(MuralsDone)) return Step.Mural;
            if (!s.Has(StatueDone)) return Step.Yard;
            if (!s.Has(AltarSeen)) return Step.Altar;
            return Step.End;
        }

        public static string RootFlag(int i) => "ch3_root" + i;
        public static string MuralFlag(int i) => "ch3_mural" + i;
        public static int RootCount(GameState s) { int n = 0; for (int i = 1; i <= Roots; i++) if (s.Has(RootFlag(i))) n++; return n; }
        public static int MuralCount(GameState s) { int n = 0; for (int i = 1; i <= Murals; i++) if (s.Has(MuralFlag(i))) n++; return n; }

        /// <summary>미렐이 따라다니는가([B] 합류 ~ 빈 제단 장면 전).</summary>
        public static bool Following(GameState s) => Active(s) && s.Has(Joined) && !s.Has(AltarSeen);

        /// <summary>꿈을 보고 깸: 2장 작은 의뢰는 내려가고(06 4절), 미렐의 의뢰서가 본 의뢰가 된다(2장 끝에 이미 접수).</summary>
        public static void StartChapter(GameState s)
        {
            if (!Once(s, Started)) return;
            s.Quest = Ruin();
            s.Rest();
        }

        /// <summary>새 카드를 받는다: 보유에 넣고, 덱에 자리가 있으면 덱에도(첫 싸움 안내에 쓰이도록).</summary>
        public static void GiveCard(GameState s, string id)
        {
            s.Grant(id);
            if (s.CanAddToDeck(id)) s.Deck.Add(id);
        }

        public static void MeetMoa(GameState s) => s.Flags.Add(MoaSeen);

        /// <summary>[B] 길드 앞: 미렐의 선금 「사슬 걸기」를 받고 미렐이 따라온다.</summary>
        public static void Join(GameState s)
        {
            if (!Once(s, Joined)) return;
            GiveCard(s, "chain_hook");
        }

        /// <summary>뿌리 문양 i(1~3)를 찾음. 셋째면 true(→ 돌문 장면).</summary>
        public static bool FindRoot(GameState s, int i)
        {
            if (StepOf(s) != Step.Roots || !Once(s, RootFlag(i))) return false;
            return RootCount(s) == Roots;
        }

        /// <summary>돌문을 엶: 큰 빈 패는 홈에 남고 가방에서 사라진다(⚑2 A).</summary>
        public static void OpenDoor(GameState s)
        {
            if (StepOf(s) != Step.Door || !Once(s, DoorOpen)) return;
            if (s.Flags.Remove("item_blank_card_big")) s.BlankCards = System.Math.Max(0, s.BlankCards - 1);
            s.Flags.Add("item_blank_card_big_used");
        }

        /// <summary>벽화 i(1~4)를 읽음. 넷째면 true(→ "카르드이안" 장면 · 안쪽 길).</summary>
        public static bool ReadMural(GameState s, int i)
        {
            if (StepOf(s) != Step.Mural || !Once(s, MuralFlag(i))) return false;
            if (MuralCount(s) < Murals) return false;
            s.Flags.Add(MuralsDone);
            return true;
        }

        /// <summary>석상을 넘음: 흘려받기(빈 패는 없음 — 덧쓰인 것이 아니라 시험관).</summary>
        public static void BeatStatue(GameState s)
        {
            if (Once(s, "ch3_deft_got")) GiveCard(s, "deft_parry");
        }

        /// <summary>빈 제단 장면을 봄(전환점) → 의뢰 달성, 3장 끝으로.</summary>
        public static void SeeAltar(GameState s)
        {
            if (!Once(s, AltarSeen)) return;
            if (s.Quest != null && s.Quest.Id == QuestId) { s.Quest.Count = s.Quest.Goal; s.Quest.Stage = QuestStage.Reported; }
        }

        // ───────────── 곁가지 ─────────────

        public static string On(string q) => q + "_on";
        public static string Met(string q) => q + "_met";
        public static string Done(string q) => q + "_done";
        public static bool SideActive(GameState s, string q) => s.Has(On(q)) && !s.Has(Done(q));
        /// <summary>곁가지를 맡을 수 있는 때: [B] 뒤 ~ [G] 장면 전(07 4절).</summary>
        public static bool SidesOpen(GameState s) => Active(s) && s.Has(Joined) && !s.Has(AltarSeen);

        public static bool TakeSide(GameState s, string q) => SidesOpen(s) && System.Array.IndexOf(Sides, q) >= 0 && Once(s, On(q));
        public static bool MeetSide(GameState s, string q) => SideActive(s, q) && Once(s, Met(q));

        public static string BoroFlag(int i) => Boro + "_pick" + i;
        public static int BoroCount(GameState s) { int n = 0; for (int i = 1; i <= BoroPicks; i++) if (s.Has(BoroFlag(i))) n++; return n; }

        /// <summary>붉은 가지 i번을 주움. 몇 번째로 주웠는지(1~3, 대사 pick_n), 못 주우면 0. 셋이면 할 일 끝.</summary>
        public static int PickBranch(GameState s, int i)
        {
            if (!SideActive(s, Boro) || !Once(s, BoroFlag(i))) return 0;
            int n = BoroCount(s);
            if (n >= BoroPicks) s.Flags.Add(Met(Boro));
            return n;
        }

        /// <summary>보상(07 4절). 알림 문구 id(없으면 null).</summary>
        public static string SideReward(GameState s, string q)
        {
            if (!s.Has(Met(q)) || !Once(s, Done(q))) return null;
            switch (q)
            {
                case Sheep: s.Silver += 15; s.GrantEquip("eq_coat_wool"); break;
                case Boro: s.Silver += 12; s.Home.Grant("home_red_shelf"); break;
            }
            return q + "_note_done";
        }

        // ───────────── HUD · 길 안내 ─────────────

        /// <summary>본 의뢰 HUD 맨 위 줄 id({n} = 문양·벽화 수).</summary>
        public static string GoalLine(GameState s)
        {
            switch (StepOf(s))
            {
                case Step.Guild: return "ch3_goal_guild";
                case Step.Gate: return "ch3_goal_mirel";
                case Step.Go: return "ch3_goal_redtree";
                case Step.Roots: return "ch3_goal_roots";
                case Step.Door: return "ch3_goal_door";
                case Step.Mural: return "ch3_goal_mural";
                case Step.Yard: return "ch3_goal_yard";
                case Step.Altar: return "ch3_goal_altar";
                default: return null;
            }
        }

        public static int GoalCount(GameState s) => StepOf(s) == Step.Roots ? RootCount(s) : StepOf(s) == Step.Mural ? MuralCount(s) : 0;

        public static List<KeyValuePair<string, int>> SideLines(GameState s)
        {
            var l = new List<KeyValuePair<string, int>>();
            foreach (var q in Sides)
            {
                if (!SideActive(s, q)) continue;
                bool met = s.Has(Met(q));
                if (q == Boro && !met) l.Add(new KeyValuePair<string, int>(Boro + "_goal", BoroCount(s)));
                else l.Add(new KeyValuePair<string, int>(q + (met ? "_goal_return" : "_goal"), 0));
            }
            return l;
        }

        /// <summary>본 의뢰의 다음 할 일 자리(지도 물건). 문양·벽화는 아직 못 찾은 앞 것부터.</summary>
        public static Ch1.Waypoint MainWaypoint(GameState s)
        {
            switch (StepOf(s))
            {
                case Step.Guild: return new Ch1.Waypoint("guild_hall", "npc", "moa");
                case Step.Gate: return new Ch1.Waypoint("mornhill", "npc", "mirel");
                case Step.Go: return new Ch1.Waypoint("red_tree", "foe", "ch3_fight_roots");
                case Step.Roots: for (int i = 1; i <= Roots; i++) if (!s.Has(RootFlag(i))) return new Ch1.Waypoint("red_tree", "trace", RootFlag(i)); break;
                case Step.Door: return new Ch1.Waypoint("red_tree", "trace", "ch3_door");
                case Step.Mural: for (int i = 1; i <= Murals; i++) if (!s.Has(MuralFlag(i))) return new Ch1.Waypoint("ruin_mural", "trace", MuralFlag(i)); break;
                case Step.Yard: return new Ch1.Waypoint("ruin_yard", "foe", "ch3_boss_statue");
                case Step.Altar: return new Ch1.Waypoint("ruin_altar", "exit", null);
            }
            return null;
        }

        public static Ch1.Waypoint SideWaypoint(GameState s, string q)
        {
            if (!SideActive(s, q)) return null;
            bool met = s.Has(Met(q));
            switch (q)
            {
                case Sheep: return met ? new Ch1.Waypoint("mornhill", "npc", "shepherd") : new Ch1.Waypoint("red_tree", "foe", "ch3_fight_sheep");
                case Boro:
                    if (met) return new Ch1.Waypoint("mornhill", "npc", "stall");
                    for (int i = 1; i <= BoroPicks; i++) if (!s.Has(BoroFlag(i))) return new Ch1.Waypoint(i == 1 ? "root_path" : "red_tree", "trace", BoroFlag(i));
                    break;
            }
            return null;
        }

        // ───────────── 대화 ─────────────

        /// <summary>3장 NPC 대화(07 9·10·13절). Event: "rest" · "shop:가게" · "side:sq3_x"(맡기) · "reward:sq3_x" · "gift:chain_ring" · "gift:lunch".</summary>
        public static Ch1.Talk TalkTo(string npc, GameState s)
        {
            var t = new Ch1.Talk();
            var st = StepOf(s);
            bool go = st >= Step.Go || s.Has(Joined);
            switch (npc)
            {
                case "moa":
                    t.Lines.Add(s.Flags.Add("ch3_moa_alt") ? "ch3_moa_go_r1" : RemoveAnd(s, "ch3_moa_alt", "ch3_moa_go_r2"));
                    break;
                case "helda":
                    t.Lines.Add(Once(s, "ch3_helda_1") ? "ch3_helda_go_1" : "ch3_helda_go_2");
                    break;
                case "torben":
                    if (SideReady(s, Boro)) break;
                    if (s.Has(Ch2.Done(Ch2.Mill)) && s.Has(Joined) && Once(s, "ch3_torben_ring")) { t.Add("ch3_torben_mill_", 1, 3); t.Event = "gift:chain_ring"; }
                    else t.Lines.Add("ch3_torben_go_r1");
                    break;
                case "mina":
                    if (s.Has(Joined) && Once(s, "ch3_mina_lunch")) { t.Add("ch3_mina_go_", 1, 3); t.Event = "gift:lunch"; }
                    else { t.Lines.Add("ch3_mina_go_r1"); t.Event = "shop:mina"; }
                    break;
                case "stall":
                    if (SideReady(s, Boro)) { t.Add("sq3_boro_done_", 1, 2); t.Event = "reward:" + Boro; }
                    else if (SidesOpen(s) && !s.Has(On(Boro))) { t.Add("sq3_boro_offer_", 1, 2); t.Event = "side:" + Boro; }
                    else { t.Lines.Add("ch3_boro_go_r1"); t.Event = "shop:stall"; }
                    break;
                case "guruk":
                    if (s.Has(Joined) && Once(s, "ch3_guruk_1")) t.Add("ch3_guruk_go_", 1, 3);
                    else { t.Lines.Add("ch3_guruk_go_r1"); t.Event = "shop:guruk"; }
                    break;
                case "woodcutter":
                    t.Lines.Add(Once(s, "ch3_wc_1") ? "ch3_woodcutter_go_1" : "ch3_woodcutter_go_r1");
                    break;
                case "shepherd":
                    if (SideReady(s, Sheep)) { t.Add("sq3_sheep_done_", 1, 2); t.Event = "reward:" + Sheep; }
                    else if (SidesOpen(s) && !s.Has(On(Sheep))) { t.Add("sq3_sheep_offer_", 1, 2); t.Event = "side:" + Sheep; }
                    else t.Lines.Add(s.Has(Done(Sheep)) ? "sq3_sheep_after_1" : "sq3_sheep_offer_1");
                    break;
                case "dowin":
                    t.Lines.Add(st <= Step.Roots ? "ch3_dowin_camp_roots" : st == Step.Door ? "ch3_dowin_camp_door" : "ch3_dowin_camp_ruin");
                    if (go && st < Step.End) t.Event = "rest";
                    break;
                case "mirel":
                    t.Lines.AddRange(MirelLines(s, st));
                    break;
            }
            return t;
        }

        static bool SideReady(GameState s, string q) => SideActive(s, q) && s.Has(Met(q));

        /// <summary>미렐 말 걸기(07 9-2): 단계별, 번갈아.</summary>
        static IEnumerable<string> MirelLines(GameState s, Step st)
        {
            bool alt = !s.Flags.Add("ch3_mirel_alt");
            if (alt) s.Flags.Remove("ch3_mirel_alt");
            switch (st)
            {
                case Step.Go: return new[] { alt && s.Map == "mornhill" ? "ch3_mirel_go_2" : "ch3_mirel_go_1" };
                case Step.Roots: case Step.Door: return alt ? new[] { "ch3_mirel_roots_1", "ch3_mirel_roots_2" } : new[] { "ch3_mirel_roots_1" };
                case Step.Mural: case Step.Yard: return new[] { alt ? "ch3_mirel_mural_2" : "ch3_mirel_mural_1" };
                default: return new[] { "ch3_mirel_altar_1" };
            }
        }

        static string RemoveAnd(GameState s, string flag, string line) { s.Flags.Remove(flag); return line; }

        /// <summary>이야기 물건 줄: 돌문에 꽂아 둔 큰 빈 패.</summary>
        public static void AddItems(GameState s, List<Ch1.ItemRow> l)
        {
            if (s.Has("item_blank_card_big_used")) l.Add(new Ch1.ItemRow { Id = "item_blank_card_big_used", TextId = "item_blank_card_big_used", Count = 1 });
        }

        // ───────────── 전투 안내(07 6·7절) ─────────────

        /// <summary>3장 전투 안내 글 id들. moment = plan · enemy · clash · trial_fail, hand = 지금 손패.</summary>
        public static List<string> BattleTips(string moment, int turn, IEnumerable<string> foes, IEnumerable<string> hand, int trialsPassed, GameState s)
        {
            var ids = new List<string>();
            if (!Active(s)) return ids;
            var set = new HashSet<string>(foes);
            var cards = new HashSet<string>(hand);
            bool statue = set.Contains("gate_statue");
            if (moment == "plan")
            {
                if (statue && Once(s, "seen:gate_statue")) { ids.Add("enemy_gate_statue"); ids.Add("tut_habit_statue"); ids.Add("tut_statue_1"); ids.Add("tut_statue_2"); ids.Add("tut_statue_3"); }
                if (statue && trialsPassed == 2 && Once(s, "tip:ch3_trial_last")) { ids.Add("ch3_trial_last_r"); ids.Add("ch3_trial_last_echo"); }
                if (cards.Contains("chain_hook") && Once(s, "tip:tut_hook_1")) { ids.Add("tut_hook_1"); ids.Add("tut_hook_2"); }
                if (cards.Contains("deft_parry") && Once(s, "tip:tut_deft_1")) ids.Add("tut_deft_1");
            }
            else if (moment == "trial_fail" && statue && Once(s, "tip:tut_statue_4")) ids.Add("tut_statue_4");
            return ids;
        }

        public static string TipTarget(string id) =>
            id.StartsWith("enemy_") || id.StartsWith("tut_habit_") || id.StartsWith("tut_statue_") ? "enemy" : id.StartsWith("tut_hook_") || id == "tut_deft_1" ? "hand" : null;
    }
}
