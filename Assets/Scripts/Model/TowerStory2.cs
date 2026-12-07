using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 탑 출근판 2부(Docs/STORY/09_tower_ch2_script.md v0.2, 사용자 결정 12-01: ⚑ 1A 2A 3B 4A 5A 6A 7A).
    /// 1장 보고 뒤 길드 문 앞 미렐 → 의뢰 「미렐 유적 조사 호위」(t1) → 10층 위 안개를 빈 패로 엶(t2) → 12·13·14층 뿌리 문양
    /// → 15층 붉은 나무(중간 보스) · 돌문에 빈 패 한 장(t3) → 16~19층 벽화 → 20층 지킴의 마당 문지기 석상(체력제) → 빈 제단 → 강제 귀환 → 2장 끝.
    /// s.Quest는 1장 것(보고 끝)을 그대로 두고, 2부는 깃발로만 센다. 미렐은 t1~t3 동안 탑에 같이 들어간다(말로만, ⚑4 A).
    /// </summary>
    public static class TowerStory2
    {
        public const string Open = "tw2_open", Accepted = "tw2_accepted", DowinMet = "tw2_dowin", FogSeen = "tw2_fog", Pair = "tw2_pair",
            F11 = "tw2_f11", Door = "tw2_door", TreeSeen = "tw2_tree", MuralsDone = "tw2_murals", YardSeen = "tw2_yard", Ended = "tw2_end",
            Lunch = "tw2_lunch", BattleSaid = "tw2_battle_said", HookSaid = "tw2_hook_said";
        public const string RootFlag = "tw2_root_", MuralFlag = "tw2_mural_";
        public const int Roots = 3, Murals = 4;
        /// <summary>미나 도시락(09 10-2, 메인 수치): 다음 판 최대 HP +8.</summary>
        public const int LunchHp = 8;

        /// <summary>1장이 끝났다(지부장실 장면 뒤) — 2부 이야기가 열린다.</summary>
        public static bool Ready(GameState s) => TowerStory.Active(s) && s.Has(TowerStory.OfficeDone);

        /// <summary>단계(마을 대사 키): 0 = t0(미렐 전) · 1 = t1(수락~안개 전) · 2 = t2(안개~15층) · 3 = t3(돌문~20층) · 4 = 2장 끝.</summary>
        public static int Stage(GameState s) =>
            s == null || !s.Has(Accepted) ? 0 : !s.Has(Tower.Part2Flag) ? 1 : !s.Has(Door) ? 2 : !s.Has(Ended) ? 3 : 4;

        /// <summary>미렐이 탑에 같이 들어가는가(⚑4 A: 의뢰 중).</summary>
        public static bool Escort(GameState s) { int st = Stage(s); return st >= 1 && st <= 3; }

        public static int RootCount(GameState s) { int n = 0; for (int i = 1; i <= Roots; i++) if (s.Has(RootFlag + i)) n++; return n; }
        public static int MuralCount(GameState s) { int n = 0; for (int i = 1; i <= Murals; i++) if (s.Has(MuralFlag + i)) n++; return n; }

        /// <summary>10층 우두머리를 넘음: 의뢰 중(t1)이면 안개가 열린 것으로(꼭대기 20층). 열렸으면 true.</summary>
        public static bool OnBoss10(GameState s)
        {
            if (Stage(s) != 1) return false;
            s.Flags.Add(Tower.Part2Flag);
            return true;
        }

        /// <summary>15층 우두머리를 처음 넘음 → 돌문에 빈 패 한 장(3 → 2), t3. 처음이면 true.</summary>
        public static bool OnBoss15(GameState s)
        {
            if (Stage(s) != 2) return false;
            s.Flags.Add(Door);
            s.BlankCards = System.Math.Max(0, s.BlankCards - 1);
            return true;
        }

        /// <summary>20층 석상을 처음 넘음 → 흘려받기 · 2장 끝(강제 귀환). 처음이면 true.</summary>
        public static bool OnBoss20(GameState s)
        {
            if (Stage(s) != 3) return false;
            s.Flags.Add(Ended);
            if (!(s.OwnedCount("deft_parry") > 0)) s.Grant("deft_parry");
            return true;
        }

        /// <summary>HUD 목표 줄 id(09 4절). 2부 밖이면 null(1장 줄).</summary>
        public static string GoalId(GameState s)
        {
            switch (Stage(s))
            {
                case 1: return "ch3_tw_goal_fog";
                case 2: return "ch3_tw_goal_tree";
                case 3: return s.Has(MuralsDone) ? "ch3_tw_goal_yard" : "ch3_tw_goal_ruin";
                case 4: return "ch3_tw_goal_after"; // 2장 끝 뒤(12-02 사용자: 이야기는 열린 결말로 멈춤, 한 판 최대 20층 반복)
            }
            return null;
        }

        public static string GoalFallback(string id)
        {
            switch (id)
            {
                case "ch3_tw_goal_fog": return "10층 위 안개 열기";
                case "ch3_tw_goal_tree": return "15층 붉은 나무까지";
                case "ch3_tw_goal_ruin": return "돌문 안 유적을 오르기";
                case "ch3_tw_goal_yard": return "20층 지킴의 마당으로";
                case "ch3_tw_goal_after": return "탑 20층까지 다시 오르기";
            }
            return null;
        }

        /// <summary>층 이름(09 12절): 11~14 뿌리 길 · 15 붉은 나무 · 16~19 벽화 계단 · 20 지킴의 마당. 1부는 null.</summary>
        public static string AreaId(int f) => f <= Tower.TopFloor ? null : f <= 14 ? "ch3_tw_area_path" : f == 15 ? "ch3_area_redtree" : f < Tower.Part2Top ? "ch3_tw_area_ruin" : "ch3_area_yard";

        public static string AreaFallback(int f) => f <= 14 ? "뿌리 길" : f == 15 ? "붉은 나무" : f < Tower.Part2Top ? "벽화 계단" : "지킴의 마당";

        // ───────────── 마을 대사(09 10절) ─────────────

        public const string AxeOn = "tw2_axe_on", AxeGot = "tw2_axe_got", AxeDone = "tw2_axe_done", AxeAfter = "tw2_axe_after";
        public const string SheepOn = "tw2_sheep_on", SheepGot = "tw2_sheep_got", SheepDone = "tw2_sheep_done";

        static bool Once(GameState s, string key) => s.Flags.Add(key);

        /// <summary>2부 마을 대사. Event: "axe_on" · "axe_done" · "sheep_on" · "sheep_done" · "lunch". 2부가 아니면 null(1장 대사).</summary>
        public static Ch1.Talk TalkTo(string npc, GameState s)
        {
            if (!Ready(s)) return null;
            int st = Stage(s);
            if (st < 1 || st > 3) return null;
            var t = new Ch1.Talk();
            switch (npc)
            {
                case "moa":
                    if (st == 2 && Once(s, "tw2_moa_s2")) { t.Lines.Add("ch3_tw_moa_s2"); return t; }
                    if (st == 3 && Once(s, "tw2_moa_s3")) { t.Lines.Add("ch3_tw_moa_s3"); return t; }
                    t.Lines.Add(Flip(s, "tw2_moa_flip") ? "ch3_moa_go_r2" : "ch3_moa_go_r1");
                    return t;
                case "helda":
                    if (st == 3 && Once(s, "tw2_helda_s3")) { t.Lines.Add("ch3_tw_helda_s3"); return t; }
                    t.Lines.Add(Once(s, "tw2_helda_1") ? "ch3_helda_go_1" : "ch3_helda_go_2");
                    return t;
                case "dowin":
                    t.Lines.Add(st == 1 ? "ch3_tw_dowin_4" : st == 2 ? "ch3_tw_dowin_s2" : "ch3_tw_dowin_s3");
                    return t;
                case "torben":
                    t.Lines.Add("ch3_torben_go_r1");
                    return t;
                case "mina":
                    if (s.Has(AxeDone) && Once(s, AxeAfter)) { t.Lines.Add("sq3_axe_after_1"); return t; }
                    if (Once(s, "tw2_mina_1")) { t.Add("ch3_mina_go_", 1, 3); t.Event = "lunch"; return t; }
                    t.Lines.Add("ch3_mina_go_r1");
                    return t;
                case "stall": // 보로
                    if (!s.Has(AxeOn)) { t.Add("sq3_axe_offer_", 1, 2); t.Event = "axe_on"; return t; }
                    t.Lines.Add("ch3_boro_go_r1");
                    return t;
                case "woodcutter":
                    if (s.Has(AxeGot) && !s.Has(AxeDone)) { t.Add("sq3_axe_done_", 1, 4); t.Event = "axe_done"; return t; }
                    t.Lines.Add(s.Has(AxeOn) && !s.Has(AxeDone) ? "sq3_axe_active_1" : "ch3_woodcutter_go_1");
                    return t;
                case "shepherd":
                    if (st < 2) return null;
                    if (!s.Has(SheepOn)) { t.Add("sq3_sheep_offer_", 1, 2); t.Event = "sheep_on"; return t; }
                    if (s.Has(SheepGot) && !s.Has(SheepDone)) { t.Add("sq3_sheep_done_", 1, 2); t.Event = "sheep_done"; return t; }
                    t.Lines.Add(s.Has(SheepDone) ? "sq3_sheep_after_1" : "sq3_sheep_offer_1");
                    return t;
                case "guruk":
                    if (st == 3 && s.Has(Door) && Once(s, "tw2_guruk_s3")) { t.Lines.Add("ch3_tw_guruk_s3"); return t; }
                    if (Once(s, "tw2_guruk_1")) { t.Add("ch3_guruk_go_", 1, 3); return t; }
                    return null;
            }
            return null;
        }

        static bool Flip(GameState s, string key) { bool on = s.Has(key); if (on) s.Flags.Remove(key); else s.Flags.Add(key); return on; }

        /// <summary>곁가지 보상(09 11-1·11-2). 알림 문구 id.</summary>
        public static string Reward(GameState s, string ev)
        {
            if (ev == "axe_done" && Once(s, AxeDone)) { s.Silver += 12; s.Home.Grant("home_red_shelf"); return "sq3_axe_note_done"; }
            if (ev == "sheep_done" && Once(s, SheepDone)) { s.Silver += 15; s.GrantEquip("eq_coat_wool"); return "sq3_sheep_note_done"; }
            return null;
        }

        // ───────────── 탑 안 곁가지 · 한 번뿐인 글 이벤트(09 11-3) ─────────────

        public const string EvAxe = "ev_axe", EvSheep = "ev_sheep", EvCarriers = "ev_carriers", Carriers = "tw2_carriers";
        /// <summary>이벤트가 끝난 뒤 필드가 이어 틀 대사(줍기 결과에 딸린 줄).</summary>
        public static readonly List<string> PendingLines = new List<string>();

        static bool AxeOpen(GameState s) => s.Has(AxeOn) && !s.Has(AxeGot);
        static bool SheepOpen(GameState s) => s.Has(SheepOn) && !s.Has(SheepGot);

        /// <summary>층을 정한 뒤: 맡은 곁가지·벽화 귀퉁이를 그 층대의 칸 하나로, 미렐 동행 중이면 만남 칸 npc_mirel을 다른 만남으로.</summary>
        public static void Inject(GameState s, TowerRun r)
        {
            if (s == null || r == null) return;
            int f = r.Floor;
            TowerStory.Put(s, r, EvAxe, AxeOpen(s) && f >= 11 && f <= 14);
            TowerStory.Put(s, r, EvSheep, SheepOpen(s) && f >= 12 && f <= 14);
            TowerStory.Put(s, r, EvCarriers, !s.Has(Carriers) && f >= 16 && f < Tower.Part2Top);
            if (Escort(s))
                foreach (var id in new List<string>(r.Content.Keys))
                    if (r.Content[id] == "npc_mirel") r.Content[id] = f > Tower.TopFloor ? "npc_mina_2" : "npc_guruk";
        }

        /// <summary>줍기(EventEffect.Story). 결과 = "story:…" · "cardpick" · null.</summary>
        public static string Pick(GameState s, string key)
        {
            var r = s.Run;
            if (key == EvAxe && AxeOpen(s)) { s.Flags.Add(AxeGot); return "story:" + key; }
            if (key == EvSheep && SheepOpen(s))
            {
                s.Hp = System.Math.Max(1, s.Hp - 8);
                s.Flags.Add(SheepGot);
                PendingLines.Add("sq3_sheep_pick_1"); PendingLines.Add("sq3_sheep_pick_2");
                return "story:" + key;
            }
            if (key == EvCarriers && Once(s, Carriers))
            {
                PendingLines.Add("ch3_carriers_r");
                if (Escort(s)) PendingLines.Add("ch3_mirel_carriers");
                if (r != null) { r.CardPicks++; return "cardpick"; }
            }
            return null;
        }

        // ───────────── 전투 안내(09 6-3 · 8-1) ─────────────

        /// <summary>2부 탑 싸움 안내: 문지기 석상(체력제) 첫 만남 · 사슬 걸기 · 흘려받기.</summary>
        public static List<string> BattleTips(string moment, int turn, IEnumerable<string> foes, IEnumerable<string> hand, GameState s)
        {
            var ids = new List<string>();
            if (s == null || s.Run == null || !Ready(s) || moment != "plan") return ids;
            var set = new HashSet<string>(foes);
            var cards = new HashSet<string>(hand);
            if (set.Contains("gate_statue_tw") && Once(s, "seen:gate_statue_tw"))
            { ids.Add("enemy_gate_statue_tw"); ids.Add("tut_habit_statue_tw"); ids.Add("tut_tw_statue_1"); ids.Add("tut_tw_statue_2"); }
            if (cards.Contains("chain_hook") && Once(s, "tip:tut_hook_1")) { ids.Add("tut_hook_1"); ids.Add("tut_hook_2"); }
            if (cards.Contains("deft_parry") && Once(s, "tip:tut_deft_1")) ids.Add("tut_deft_1");
            return ids;
        }

        /// <summary>캡처·검증용 단계: 6 = 1장 끝(미렐 전) · 7 = 수락(t1) · 8 = 안개를 엶(t2, 문양 둘) · 9 = 돌문(t3, 벽화 셋) · 10 = 벽화 넷 · 11 = 2장 끝.</summary>
        public static void DebugStage(GameState s, int stage)
        {
            if (stage < 6) return;
            TowerStory.DebugStage(s, 5);
            s.Flags.Add(TowerStory.OfficeDone); s.Flags.Add(TowerStory.RuneGiven); s.Flags.Add(TowerStory.StoneNew);
            if (stage >= 7) { s.Flags.Add(Open); s.Flags.Add(Accepted); s.Flags.Add(DowinMet); if (s.OwnedCount("chain_hook") == 0) s.Grant("chain_hook"); }
            if (stage >= 8) { s.Flags.Add(Tower.Part2Flag); s.Flags.Add(FogSeen); s.Flags.Add(F11); s.Flags.Add(Pair); s.Flags.Add(RootFlag + 1); s.Flags.Add(RootFlag + 2); }
            if (stage >= 9) { s.Flags.Add(RootFlag + 3); s.Flags.Add(Door); s.Flags.Add(TreeSeen); s.BlankCards = 2; for (int i = 1; i <= 3; i++) s.Flags.Add(MuralFlag + i); }
            if (stage >= 10) { s.Flags.Add(MuralFlag + 4); s.Flags.Add(MuralsDone); }
            if (stage >= 11) { s.Flags.Add(YardSeen); s.Flags.Add(Ended); if (s.OwnedCount("deft_parry") == 0) s.Grant("deft_parry"); }
        }
    }
}
