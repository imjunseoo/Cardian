using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 탑 출근판 2부 연출(Docs/STORY/09_tower_ch2_script.md v0.2 흐름표, 사용자 결정 12-01). 규칙은 Model/TowerStory2.
    /// 마을: 길드 문 앞 미렐 → 길드 홀 모아 → 숲 어귀 도윈 · 단계 대사 · 곁가지. 탑: 안개벽 · 11층 짝돌 · 뿌리 문양 · 붉은 나무 · 돌문 · 벽화 · 석상 · 빈 제단 · 강제 귀환.
    /// </summary>
    public sealed partial class IsoField
    {
        /// <summary>탑 층에 들어간 뒤 띄울 한 줄(짝돌 시작 보정 · 도시락).</summary>
        static string _tw2EnterNote;

        // ───────────── 마을 ─────────────

        /// <summary>1장 끝 뒤 길드 문을 나서면(흐름표 1): 미렐이 빈 패를 알아보고 빈 패 갑 · 사슬 걸기를 준다 → 길드 홀로.</summary>
        IEnumerator Tw2OpenScene()
        {
            _busy = true;
            yield return new WaitForSeconds(0.7f);
            SpawnMirelNear();
            if (_mirel != null) { Face(ToScreen(_mirelPos.x, _mirelPos.y) - ToScreen(_pos.x, _pos.y)); PlayHero(false); }
            var ids = new List<string>();
            for (int i = 1; i <= 12; i++) ids.Add("ch3_tw_open_" + i);
            yield return TalkCo(ids.ToArray());
            if (State.OwnedCount("chain_hook") == 0) State.Grant("chain_hook");
            AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.8f);
            var card = HeroFx("fx_card_get", "appear", new Vector2(0, 44), 6, "loop");
            Toast(StoryDb.Text("ch3_tw_note_case", "빈 패 갑을 받았다"), BannerKind.Item);
            Toast(StoryDb.Text("ch3_note_chain_hook", "카드를 받았다: 사슬 걸기"), BannerKind.Item);
            yield return new WaitForSeconds(1.2f);
            if (card != null) Destroy(card);
            yield return TalkCo("ch3_tw_open_13");
            State.Flags.Add(TowerStory2.Open);
            GameRoot.Instance.Save();
            _busy = false;
            GameRoot.Instance.Travel("guild_hall", 9f, 5f);
        }

        /// <summary>길드 홀(흐름표 2): 모아가 지명 의뢰에 도장 → 목표 "10층 위 안개 열기".</summary>
        IEnumerator Tw2MoaScene()
        {
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            var moa = FindThing("moa");
            if (moa != null && moa.Data != null) { Face(ToScreen(moa.Data.x, moa.Data.y) - ToScreen(_pos.x, _pos.y)); PlayHero(false); }
            yield return TalkCo("ch3_moa_1", "ch3_moa_2", "ch3_moa_3", "ch3_moa_4", "ch3_moa_5", "ch3_moa_6");
            State.Flags.Add(TowerStory2.Accepted);
            State.Flags.Add(TowerStory.StoneNew); // 모아가 새 귀환석을 따로 챙겨 줌(ch3_moa_6)
            _hud.Stamp();
            AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
            Toast(StoryDb.Text("ch3_note_stamp", "의뢰: 미렐 유적 조사 호위"), BannerKind.Accept);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        /// <summary>2부 마을 대사(09 10절)·곁가지. 2부가 아니면 false.</summary>
        bool TalkNpcTower2(Thing th)
        {
            string shop = th.Id == "mina" || th.Id == "stall" ? th.Id : null; // 미나·보로는 대사 뒤 가게 창(1장과 같이)
            string after = "ch3_tw_after_" + (th.Id == "stall" ? "boro" : th.Id);
            if (TowerStory2.Stage(State) == 4 && StoryDb.Get(after) != null)
            { PlayThen(new List<string> { after }, () => OpenShop2(shop)); return true; } // 2장 끝 뒤 늘 하는 한마디(09 v0.3 열린 결말)
            var t = TowerStory2.TalkTo(th.Id, State);
            if (t == null || t.Lines.Count == 0) return false;
            PlayThen(t.Lines, () =>
            {
                switch (t.Event)
                {
                    case "lunch":
                        State.Flags.Add(TowerStory2.Lunch);
                        Toast(StoryDb.Text("ch3_note_lunch", "도시락 둘을 받았다"), BannerKind.Item);
                        break;
                    case "axe_on": Toast(StoryDb.Text("sq3_axe_title", "나무꾼의 도끼"), BannerKind.Accept); break;
                    case "sheep_on": Toast(StoryDb.Text("sq3_sheep_title", "솜털이, 또"), BannerKind.Accept); break;
                    case "axe_done":
                    case "sheep_done":
                        var note = TowerStory2.Reward(State, t.Event);
                        if (note != null) { AudioManager.SfxOr("sfx_quest_done", "sfx_victory", 0.8f); Toast(StoryDb.Text(note, "보상을 받았다"), BannerKind.Reward); }
                        break;
                }
                RefreshHud();
                GameRoot.Instance.Save();
                OpenShop2(shop);
            });
            return true;
        }

        void OpenShop2(string shop)
        {
            if (shop != null) _shop.Open(shop, State, () => { RefreshHud(); GameRoot.Instance.Save(); });
        }

        /// <summary>숲 어귀(탑 입구) 2부 첫 도착(흐름표 3) · 짝돌 뒤 시작 층 고르기(⚑6 A). 처리했으면 true.</summary>
        bool TowerEnter2(MapObject ex)
        {
            if (!TowerStory2.Ready(State)) return false;
            if (State.Has(TowerStory2.Accepted) && !State.Has(TowerStory2.DowinMet))
            {
                PlayThen(new List<string> { "ch3_tw_dowin_1", "ch3_tw_dowin_2", "ch3_tw_dowin_3", "ch3_tw_dowin_4" }, () => { State.Flags.Add(TowerStory2.DowinMet); GameRoot.Instance.Save(); TowerEnter(ex); });
                return true;
            }
            return false;
        }

        /// <summary>새 판 시작(출근 확인 뒤): 짝돌이 있으면 시작 층을 묻는다.</summary>
        void BeginRun()
        {
            if (State.Has(TowerStory2.Pair) && State.Has(Tower.Part2Flag) && !DebugAutomation.Flag("-cdTowerAuto")) { StartCoroutine(AskStartFloor()); return; }
            StartRun(1);
        }

        IEnumerator AskStartFloor()
        {
            yield return null; // 앞 확인창이 닫힌 뒤
            _menus.Ask(StoryDb.Text("menu_tower_start_title", "어디서 시작할까요?"), StoryDb.Text("tut_tw_start_1", "1층부터, 또는 11층 들머리부터."),
                StoryDb.Text("menu_tower_start_11", "11층 들머리부터"), StoryDb.Text("menu_tower_start_1", "1층부터"), () => StartRun(11), () => StartRun(1));
        }

        /// <summary>
        /// 판을 연다. 11층 들머리 시작 = 짝돌 채비(12-09): 아티팩트 셋 중 하나 × 4 + 카드 고르기 × 3(도착해서 고름).
        /// 미나 도시락이 있으면 이번 판 최대 HP +8.
        /// </summary>
        /// <summary>판을 연다 — 첫 의뢰가 끝난 뒤엔 "오늘의 출근 조건" 셋 중 하나(또는 평소대로)를 먼저 고른다(12-08).</summary>
        void StartRun(int floor)
        {
            if (TowerStory.FirstLeg(State) || State.TowerRuns < 1 || DebugAutomation.Flag("-cdTowerAuto")) { StartRunWith(floor, null); return; }
            var offer = Tower.OfferConditions(new Rng(DebugAutomation.Seed ?? System.Environment.TickCount));
            _towerUi.ChooseCondition(offer, c => StartRunWith(floor, c));
        }

        void StartRunWith(int floor, RunCondition cond)
        {
            Tower.Begin(State, DebugAutomation.Seed ?? System.Environment.TickCount);
            var notes = new List<string>();
            State.Run.Condition = cond?.Id;
            if (cond?.Id == "bare") { var a = Artifacts.Offer(State.Run.Rng, 8, true, 1)[0]; State.Run.Artifacts.Add(a.Id); notes.Add($"빈손 출근: {a.Name}"); }
            if (cond?.Id == "glass") State.Hp = Mathf.Max(1, State.MaxHp / 2);
            if (cond != null) notes.Add($"오늘의 조건: {cond.Name}");
            Tower.PickGoal(State, State.Run);
            if (Tower.GoalText(State.Run) is string gt) notes.Add($"길드 목표: {gt}");
            if (floor > 1)
            {
                Tower.PlanFloor(State, floor);
                State.Run.KitArts = Tower.KitArts;   // 도착하면 고른다(KitPicks)
                State.Run.CardPicks += Tower.KitCards;
                notes.Add($"짝돌: 아티팩트 {Tower.KitArts}번 · 카드 {Tower.KitCards}번 골라 채비");
            }
            if (State.Flags.Remove(TowerStory2.Lunch))
            {
                State.RunMaxHp += TowerStory2.LunchHp;
                State.Hp = State.MaxHp;
                notes.Add($"도시락: 이번 판 최대 HP +{TowerStory2.LunchHp}");
            }
            _tw2EnterNote = notes.Count > 0 ? string.Join(" · ", notes) : null;
            AudioManager.SfxOr("sfx_quest_accept", "sfx_area_enter", 0.8f);
            GameRoot.Instance.Travel(State.Run.Layout, -1f, -1f);
        }

        /// <summary>강제 귀환 뒤 숲 어귀(흐름표 23): 도윈 · 미렐 · 장 끝 카드.</summary>
        IEnumerator Tw2EndScene()
        {
            _busy = true;
            yield return new WaitForSeconds(0.4f);
            SpawnMirelNear();
            yield return TalkCo("ch3_out_1", "ch3_out_2", "ch3_out_3", "ch3_out_4");
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
            _hud.EndCard(StoryDb.Text("ch3_end_card_1", "2장 「붉은 나무 아래」 끝"), StoryDb.Text("ch3_end_card_2", "3장 「첫째 문」"), TalkAuto);
        }

        // ───────────── 탑 ─────────────

        /// <summary>층 도착(흐름표 8~18): 11층 짝돌 · 12~14 뿌리 문양 · 16~19 벽화. ids에 대사를 더하고, 대사 뒤에 할 일을 돌려준다.</summary>
        Action Arrive2(int f, List<string> ids)
        {
            if (!TowerStory2.Ready(State) || f <= Tower.TopFloor) return null;
            int st = TowerStory2.Stage(State);
            Action after = null;
            if (f == 11 && st >= 2 && State.Flags.Add(TowerStory2.F11))
            {
                for (int i = 1; i <= 4; i++) ids.Add("ch3_tw_f11_" + i);
                if (State.Flags.Add("tip:tw_start")) ids.Add("tut_tw_start_1");
                after = () => State.Flags.Add(TowerStory2.Pair);
            }
            if (f >= 12 && f <= 14 && st >= 2 && State.Flags.Add(TowerStory2.RootFlag + (f - 11)))
            {
                int n = f - 11;
                ids.Add($"ch3_root{n}_look");
                if (TowerStory2.Escort(State)) ids.Add($"ch3_mirel_root_{n}");
                after = () =>
                {
                    int c = TowerStory2.RootCount(State);
                    string id = c >= TowerStory2.Roots ? "ch3_note_root_done" : "ch3_note_root";
                    Toast(StoryDb.Text(id, c >= TowerStory2.Roots ? "뿌리 문양을 다 찾았다" : "뿌리 문양 {n}/3").Replace("{n}", c.ToString()), BannerKind.Progress);
                };
            }
            if (f >= 16 && f <= 19 && st == 3 && State.Flags.Add(TowerStory2.MuralFlag + (f - 15)))
            {
                int n = f - 15;
                if (n == 1) { ids.Add("ch3_mirel_enter_stair"); ids.Add("ch3_tw_f16_1"); ids.Add("ch3_tw_mural_intro"); }
                ids.Add($"ch3_mural{n}_look");
                ids.Add($"ch3_mural{n}_mirel");
                if (n == 3) ids.Add("ch3_mural3_r");
                if (n == 4) for (int i = 1; i <= 7; i++) ids.Add("ch3_mural_end_" + i);
                after = () =>
                {
                    Toast(StoryDb.Text("ch3_note_mural", "벽화 {n}/4").Replace("{n}", TowerStory2.MuralCount(State).ToString()), BannerKind.Progress);
                    if (n == 4)
                    {
                        State.Flags.Add(TowerStory2.MuralsDone);
                        Toast(StoryDb.Text("ch3_tw_note_mural_done", "벽화를 다 읽었다"), BannerKind.Progress);
                    }
                };
            }
            return after == null ? null : () => { after(); RefreshHud(); GameRoot.Instance.Save(); };
        }

        /// <summary>계단 앞(흐름표 7 · 14 · 26): 10층 안개벽 · 15층 돌문 · 11층~ 미렐 한마디(판마다 하나). 끝나면 then.</summary>
        void Stairs2(Action then)
        {
            if (!TowerStory2.Ready(State) || Run == null) { then(); return; }
            int f = Run.Floor;
            if (f == Tower.TopFloor && State.Has(Tower.Part2Flag))
            {
                if (State.Flags.Add(TowerStory2.FogSeen)) { StartCoroutine(FogScene(then)); return; }
                if (Run.Flags.Add("fog_again")) { PlayThen(new List<string> { "ch3_tw_fog_again" }, then); return; }
            }
            var ids = new List<string>();
            if (f == 15 && State.Has(TowerStory2.Door) && Run.Flags.Add("look_door") && State.Has("tw2_door_seen")) ids.Add("ch3_look_door");
            if (f == 15) State.Flags.Add("tw2_door_seen");
            if (f > Tower.TopFloor && TowerStory2.Escort(State) && Run.Flags.Add("mirel_stair")) ids.AddRange(MirelStairLine(f));
            PlayThen(ids, then);
        }

        /// <summary>미렐 계단 한마디(09 9-1): 그 층대 줄 중 처음 보는 것부터.</summary>
        List<string> MirelStairLine(int f)
        {
            var keys = new List<string> { "1", "2" };
            if (f <= 15) keys.Add("3"); else { keys.Add("4"); keys.Add("5"); }
            string pick = null;
            foreach (var k in keys) if (!State.Has("tw2_stair_" + k)) { pick = k; break; }
            pick = pick ?? keys[Run.Rng.Range(0, keys.Count)];
            State.Flags.Add("tw2_stair_" + pick);
            var l = new List<string> { "ch3_tw_mirel_stair_" + pick };
            if (pick == "3") l.Add("ch3_tw_mirel_stair_3r");
            return l;
        }

        IEnumerator FogScene(Action then)
        {
            _busy = true;
            yield return TalkCo("ch3_tw_fog_1", "ch3_tw_fog_2");
            AudioManager.SfxOr("sfx_rune", "sfx_area_enter", 0.9f);
            HeroFx("fx_rune", "play", new Vector2(0, 24), 7, null);
            for (int i = 0; i < 3; i++)
            {
                _cam.backgroundColor = Color.white; yield return new WaitForSeconds(0.08f);
                _cam.backgroundColor = Sky; yield return new WaitForSeconds(0.12f);
            }
            yield return TalkCo("ch3_tw_fog_3", "ch3_tw_fog_4", "ch3_tw_fog_5");
            Toast(StoryDb.Text("ch3_tw_note_fog", "10층 위 안개가 갈라졌다"), BannerKind.Progress);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
            then?.Invoke();
        }

        /// <summary>2부 우두머리 앞(흐름표 12 · 19): 처음만 대사.</summary>
        void BossIntro2(Action then)
        {
            int f = Run.Floor;
            var ids = new List<string>();
            if (f == 15 && TowerStory2.Stage(State) == 2 && State.Flags.Add(TowerStory2.TreeSeen)) for (int i = 1; i <= 3; i++) ids.Add("ch3_tree_" + i);
            if (f >= Tower.Part2Top && TowerStory2.Stage(State) == 3 && State.Flags.Add(TowerStory2.YardSeen)) for (int i = 1; i <= 4; i++) ids.Add("ch3_yard_" + i);
            PlayThen(ids, then);
        }

        string BossBanner2()
        {
            int f = Run.Floor;
            if (f == 15) return StoryDb.Text("ch3_battle_banner_roots", "나무를 보고 선 것들이 돌아선다!");
            if (f >= Tower.Part2Top)
            {
                bool again = !State.Flags.Add("tw2_statue_met");
                return again ? StoryDb.Text("ch3_tw_statue_again", "돌가루가 모여 다시 석상이 된다!") : StoryDb.Text("ch3_boss_banner", "문지기 석상이 검을 맞댄다!");
            }
            return null;
        }

        /// <summary>2부 첫 싸움 직전(흐름표 4): 미렐이 물러선다. 끝나면 then.</summary>
        void FirstFight2(Action then)
        {
            if (!TowerStory2.Escort(State) || !State.Flags.Add(TowerStory2.BattleSaid)) { then(); return; }
            PlayThen(new List<string> { "ch3_mirel_battle_1", "ch3_mirel_battle_2" }, then);
        }

        /// <summary>싸움 뒤(이김): 사슬 걸기를 처음 쓴 판(흐름표 6)이면 미렐의 한마디. 끝나면 then.</summary>
        void AfterFight2(Action then)
        {
            if (!TowerStory2.Escort(State) || !State.Has("tip:tut_hook_1") || !State.Flags.Add(TowerStory2.HookSaid)) { then(); return; }
            PlayThen(new List<string> { "ch3_mirel_hook_r", "ch3_mirel_hook_r2" }, then);
        }

        /// <summary>15층 우두머리를 처음 넘음(흐름표 13): 붉은 잎 · 돌문 · 빈 패 한 장. 그다음 then(아티팩트 고르기).</summary>
        void Boss15Story(Action then)
        {
            if (!TowerStory2.OnBoss15(State)) { then?.Invoke(); return; }
            StartCoroutine(Boss15Co(then));
        }

        IEnumerator Boss15Co(Action then)
        {
            _busy = true;
            yield return TalkCo("ch3_leaf_1", "ch3_leaf_2", "ch3_leaf_3", "ch3_leaf_4", "ch3_leaf_5");
            Toast(StoryDb.Text("ch3_note_door_found", "뿌리 아래 돌문을 찾았다"), BannerKind.Progress);
            yield return TalkCo("ch3_door_1", "ch3_door_2", "ch3_door_3", "ch3_door_4", "ch3_door_5", "ch3_door_6");
            AudioManager.SfxOr("sfx_rune", "sfx_card_place", 0.8f);
            HeroFx("fx_rune", "play", new Vector2(0, 24), 7, null);
            Toast(StoryDb.Text("ch3_tw_note_blank_used", "빈 패 한 장을 돌문에 두었다"), BannerKind.Item);
            yield return new WaitForSeconds(0.8f);
            yield return TalkCo("ch3_door_7", "ch3_door_8");
            AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.6f);
            Toast(StoryDb.Text("ch3_tw_note_stage3", "의뢰 갱신: 유적 위층"), BannerKind.Progress);
            RefreshHud();
            GameRoot.Instance.Save();
            then?.Invoke();
        }

        /// <summary>20층 석상을 넘음(흐름표 21~23): 처음 = 흘려받기 · 빈 제단 · 강제 귀환, 그 뒤 = "여기까지야" 후 귀환.</summary>
        void Boss20Story()
        {
            if (TowerStory2.OnBoss20(State)) { StartCoroutine(Boss20Co()); return; }
            if (TowerStory2.Ready(State) && State.Has(TowerStory2.Ended)) { PlayThen(new List<string> { "ch3_tw_top_block" }, () => LeaveTower(true)); return; }
            LeaveTower(true);
        }

        IEnumerator Boss20Co()
        {
            _busy = true;
            yield return TalkCo("ch3_statue_1");
            AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.8f);
            var card = HeroFx("fx_card_get", "appear", new Vector2(0, 44), 6, "loop");
            Toast(StoryDb.Text("ch3_note_deft_parry", "카드를 받았다: 흘려받기"), BannerKind.Item);
            yield return new WaitForSeconds(1.2f);
            if (card != null) Destroy(card);
            yield return TalkCo("ch3_statue_2", "ch3_statue_3", "ch3_statue_4");
            yield return TalkCo("ch3_altar_1", "ch3_altar_2", "ch3_altar_3", "ch3_altar_4", "ch3_ordin_wall_1", "ch3_ordin_wall_2",
                                "ch3_altar_5", "ch3_altar_6", "ch3_altar_7", "ch3_altar_8", "ch3_altar_9", "ch3_altar_10");
            yield return TalkCo("ch3_tw_end_1");
            AudioManager.SfxOr("sfx_rune", "sfx_area_enter", 0.9f);
            HeroFx("fx_rune", "play", new Vector2(0, 20), 7, null);
            for (int i = 0; i < 3; i++)
            {
                _cam.backgroundColor = Color.white; yield return new WaitForSeconds(0.06f);
                _cam.backgroundColor = Sky; yield return new WaitForSeconds(0.1f);
            }
            yield return TalkCo("ch3_tw_end_2");
            _busy = false;
            PendingReturn = "force2";
            LeaveTower(true);
        }

        /// <summary>이벤트 줍기에 딸린 대사(솜털이 · 벽화 귀퉁이)를 틀고 then.</summary>
        void PendingLines2(Action then)
        {
            if (TowerStory2.PendingLines.Count == 0) { then?.Invoke(); return; }
            var l = new List<string>(TowerStory2.PendingLines);
            TowerStory2.PendingLines.Clear();
            PlayThen(l, then);
        }
    }
}
