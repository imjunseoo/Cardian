using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 탑 출근판 1장 연출(Docs/STORY/08_tower_ch1_script.md 1절 흐름표, 사용자 11-30). 규칙은 Model/TowerStory.
    /// 안내(tut_tw_*)는 처음 한 번씩 — 깃발 "tip:…"이라 설정의 [튜토리얼 다시 보기]로 다시 볼 수 있다.
    /// 이야기 줄(리에트·NPC)은 그 순간 한 번(깃발 "tw1:…").
    /// </summary>
    public sealed partial class IsoField
    {
        bool TwOn => TowerStory.Active(State);

        /// <summary>돌아온 까닭(마을 필드가 기록 창 뒤에 이어 줄 이야기): force(10층 강제 귀환) · down(쓰러짐) · back(스스로).</summary>
        public static string PendingReturn;

        /// <summary>대사 id들을 차례로(비었으면 바로 then).</summary>
        void PlayThen(List<string> ids, Action then)
        {
            if (ids == null || ids.Count == 0) { then?.Invoke(); return; }
            StopPath();
            if (_tower && _towerUi != null) { _towerUi.ClosePaths(); PreviewPath(null, false); } // 갈래 카드가 대화창을 덮지 않게(대사가 끝나면 다시 뜬다)
            _dlg.Play(ids, () => then?.Invoke(), null, TalkAuto);
        }

        /// <summary>안내 한 번(tip:key) — 탑 출근판일 때만. 이야기 줄(story)이 있으면 그 줄도 같은 때 한 번(tw1:key).</summary>
        void TipOnce(string key, Action then, string[] story, params string[] tips)
        {
            var ids = new List<string>();
            if (TwOn)
            {
                if (story != null && story.Length > 0 && State.Flags.Add("tw1:" + key)) ids.AddRange(story);
                if (tips.Length > 0 && State.Flags.Add("tip:" + key)) ids.AddRange(tips);
            }
            PlayThen(ids, then);
        }

        // ───────────── 마을 ─────────────

        /// <summary>길드 홀 첫 입장(자동, 흐름표 2): 모아가 창구에서 의뢰 + 출근 도장 + 귀환석.</summary>
        IEnumerator MoaIntroScene()
        {
            _busy = true;
            yield return new WaitForSeconds(0.7f);
            var moa = FindThing("moa");
            if (moa != null && moa.Data != null) { Face(ToScreen(moa.Data.x, moa.Data.y) - ToScreen(_pos.x, _pos.y)); PlayHero(false); }
            yield return TalkCo("ch1_moa_before_1", "ch1_moa_before_2", "ch1_moa_before_3", "ch1_tw_moa_1", "ch1_tw_moa_2", "ch1_tw_moa_3", "ch1_tw_moa_4",
                                "ch1_moa_before_4", "ch1_moa_before_5", "ch1_tw_moa_5", "ch1_tw_moa_6");
            AcceptTowerQuest();
            _busy = false;
        }

        void AcceptTowerQuest()
        {
            State.Flags.Add(TowerStory.MoaIntro);
            State.Flags.Add(Ch1.MoaMet); State.Flags.Add(Ch1.MoaStamped);
            if (State.Quest != null && State.Quest.Accept())
            {
                _hud.Stamp();
                AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
                Toast(StoryDb.Text("ch1_note_accept", "의뢰: 탑 이끼 고블린 퇴치"), BannerKind.Accept);
                Toast(StoryDb.Text("ch1_tw_note_stone", "귀환석을 받았다"), BannerKind.Item);
            }
            RefreshHud();
            GameRoot.Instance.Save();
        }

        /// <summary>숲 어귀(탑 입구) 첫 도착(흐름표 3): 도윈에게 탄 한 발을 맡기고 망을 보게 한다. 끝나면 then.</summary>
        void DowinIntro(Action then)
        {
            var ids = new List<string>();
            for (int i = 1; i <= 7; i++) ids.Add("ch1_dowin_accept_" + i);
            PlayThen(ids, () =>
            {
                State.Flags.Add(Ch1.DowinSent);
                State.Flags.Add(Ch1.Bullet);
                Toast(StoryDb.Text("ch1_note_bullet", "부싯돌 각인탄을 맡았다"), BannerKind.Item);
                RefreshHud();
                GameRoot.Instance.Save();
                then?.Invoke();
            });
        }

        /// <summary>탑 출근판 NPC 대사(없으면 false → 1장 공통 대사).</summary>
        bool TalkNpcTower(Thing th)
        {
            if (!TwOn) return false;
            var t = TowerStory.TalkTo(th.Id, State);
            if (t == null) return false;
            if (t.Event == "tw_moa_intro") { StartCoroutine(MoaIntroScene()); return true; }
            if (t.Event == "tw_dowin_intro") { DowinIntro(null); return true; }
            if (t.Event == "tw_report3") { StartCoroutine(Report3Scene()); return true; } // 3층 보고 → 의뢰 2단계(12-07)
            PlayThen(t.Lines, () =>
            {
                if (t.Event == "tw_stone_new") Toast(StoryDb.Text("ch1_tw_note_stone", "귀환석을 받았다"), BannerKind.Item);
                RefreshHud();
                GameRoot.Instance.Save();
            });
            return true;
        }

        Thing FindThing(string id)
        {
            foreach (var kv in _things) if (kv.Value != null && kv.Value.Id == id) return kv.Value;
            return null;
        }

        /// <summary>마을로 돌아온 뒤(기록 창을 닫은 다음): 강제 귀환 · 처음 쓰러짐 · 처음 스스로 돌아옴.</summary>
        void AfterReturnStory(string why)
        {
            if (!TwOn || why == null) return;
            if (why == "force2") { StartCoroutine(Tw2EndScene()); return; } // 2장 끝(09 8-4)
            if (why == "f3") // 첫 의뢰 3층을 넘고 귀환(12-07): 도윈 → 목표 "길드에 보고"
            {
                PlayThen(new List<string> { "ch1_tw_f3_back_*" }, () =>
                {
                    Toast(StoryDb.Text("ch1_tw_goal_report3", "길드에 3층 보고하기"), BannerKind.Progress);
                    RefreshHud();
                    GameRoot.Instance.Save();
                });
                return;
            }
            if (TowerStory2.Escort(State) && why == "down") { TipOnce("tw2_down", null, new[] { "ch3_tw_down_1", "ch3_tw_down_2" }); return; }
            if (TowerStory2.Escort(State) && why == "back") { TipOnce("tw2_back", null, new[] { "ch3_tw_back_1", "ch3_tw_back_2" }); return; }
            if (why == "force") { PlayThen(new List<string> { "ch1_tw_force_dowin_1", "ch1_tw_force_dowin_2" }, () => { RefreshHud(); GameRoot.Instance.Save(); }); return; }
            if (why == "down") { TipOnce("tw_down", null, new[] { "ch1_tw_down_1", "ch1_tw_down_2" }); return; }
            if (why == "back") TipOnce("tw_back", null, new[] { "ch1_tw_back_1", "ch1_tw_back_2" }, "tut_tw_sell_hint");
        }

        // ───────────── 탑 ─────────────

        /// <summary>층에 들어온 뒤: 1층 첫 갈래 안내 · 3층 의뢰 갱신.</summary>
        IEnumerator ArriveStory()
        {
            if (!TwOn || Run == null) yield break;
            yield return new WaitForSeconds(0.9f);
            if (Run == null) yield break;
            int f = Run.Floor;
            var ids = new List<string>();
            if (f == 1)
            {
                if (State.Flags.Add("tw1:f1")) ids.Add("ch1_tw_f1_1");
                if (State.Flags.Add("tip:tw_route")) { ids.Add("tut_tw_route_1"); ids.Add("tut_tw_route_2"); }
            }
            if (f == TowerStory.FirstLegTop && TowerStory.FirstLeg(State) && State.Flags.Add("tw1:f3")) ids.Add("ch1_tw_f3_1"); // 첫 의뢰의 마지막 층(12-07)
            bool stage2 = false;
            var after2 = Arrive2(f, ids); // 2부 층 도착(09 흐름표 8~18)
            PlayThen(ids, () =>
            {
                after2?.Invoke();
                if (stage2)
                {
                    AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.6f);
                    Toast(StoryDb.Text("ch1_tw_note_stage2", "의뢰 갱신: 5층 우두머리"), BannerKind.Progress);
                    RefreshHud();
                    GameRoot.Instance.Save();
                }
            });
        }

        /// <summary>안내를 처음 보기 전 1층 싸움은 이끼 고블린 한 마리(04 전투 안내의 버릇 설명이 맞게).</summary>
        void FirstFightGoblin()
        {
            if (!TwOn || Run == null || Run.Floor != 1 || State.Has("tip:tut_b1_plan_*")) return;
            foreach (var id in new List<string>(Run.Fights.Keys))
                if (Run.Kinds.TryGetValue(id, out var k) && k == NodeKind.Enemy)
                    Run.Fights[id] = new EncounterDef("tower_fight", 0, Enemies.MossGoblin) { Bg = "forest_bg" };
        }

        /// <summary>우두머리 앞(흐름표 21·23): 처음만 리에트의 말(+5층 안내). 배너는 매번.</summary>
        void BossIntro(Action then)
        {
            if (!TwOn || Run == null) { then?.Invoke(); return; }
            if (Tower.IsRuin(Run.Floor)) { BossIntro2(then); return; } // 2부(09 흐름표 12 · 19)
            bool top = Run.Floor >= Tower.TopFloor;
            if (top) TipOnce("tw_boss10", then, new[] { "ch1_tw_f10_1", "ch1_tw_f10_2" });
            else TipOnce("tw_boss5", then, new[] { "ch1_tw_f5_1" }, "tut_tw_boss_1");
        }

        string BossBanner() => !TwOn || Run == null ? null : Tower.IsRuin(Run.Floor) ? BossBanner2()
            : Run.Floor >= Tower.TopFloor ? StoryDb.Text("ch1_tw_boss10_banner", "녹슨 이빨이 톱니를 간다!")
            : StoryDb.Text("ch1_tw_boss5_banner", "이끼 덩치가 통나무를 든다!");

        /// <summary>5층 우두머리를 처음 쓰러뜨린 뒤(흐름표 22). 그다음 then(아티팩트 고르기).</summary>
        void Boss5Story(Action then)
        {
            if (TowerStory.OnBoss(State, Run.Floor) != 3) { then?.Invoke(); return; }
            PlayThen(new List<string> { "ch1_tw_f5_win_1", "ch1_tw_f5_win_2" }, () =>
            {
                AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.6f);
                Toast(StoryDb.Text("ch1_tw_note_stage3", "의뢰 갱신: 10층 우두머리"), BannerKind.Progress);
                RefreshHud();
                GameRoot.Instance.Save();
                then?.Invoke();
            });
        }

        /// <summary>
        /// 10층 우두머리를 쓰러뜨린 뒤(흐름표 24): 처음이면 빈 패 세 장 → 귀환석이 저절로 갈라짐 → 강제 귀환.
        /// 1장이 끝난 뒤면 "위는 안개가 벽이야"(흐름표 34) → 강제 귀환.
        /// </summary>
        void Boss10Story()
        {
            int st = TowerStory.OnBoss(State, Run.Floor);
            if (st == 4)
            {
                StartCoroutine(BlankCardsScene());
                return;
            }
            if (TwOn && State.Quest != null && State.Quest.Stage != QuestStage.Active)
            {
                PlayThen(new List<string> { "ch1_tw_top_block" }, () => LeaveTower(true));
                return;
            }
            LeaveTower(true);
        }

        IEnumerator BlankCardsScene()
        {
            _busy = true;
            yield return TalkCo("ch1_blank_1", "ch1_blank_2", "ch1_blank_3");
            AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.8f);
            var card = HeroFx("fx_card_get", "appear", new Vector2(0, 44), 6, "loop");
            Toast(StoryDb.Text("ch1_note_blank", "빈 패 3장을 얻었다"), BannerKind.Item);
            RefreshHud();
            yield return new WaitForSeconds(1.2f);
            if (card != null) Destroy(card);
            // 허리춤의 귀환석이 하얗게 빛나다 저절로 갈라진다
            AudioManager.SfxOr("sfx_rune", "sfx_area_enter", 0.9f);
            HeroFx("fx_rune", "play", new Vector2(0, 20), 7, null);
            for (int i = 0; i < 3; i++)
            {
                _cam.backgroundColor = Color.white; yield return new WaitForSeconds(0.06f);
                _cam.backgroundColor = Sky; yield return new WaitForSeconds(0.1f);
            }
            yield return TalkCo("ch1_tw_force_1", "ch1_tw_force_2");
            _busy = false;
            PendingReturn = "force";
            LeaveTower(true);
        }

        /// <summary>길드 홀(08 v0.2 흐름표 20c): 3층을 넘고 돌아오면 모아에게 보고 → 의뢰 2단계(5층 우두머리) · 도장.</summary>
        IEnumerator Report3Scene()
        {
            if (_busy) yield break;
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            var moa = FindThing("moa");
            if (moa != null && moa.Data != null) { Face(ToScreen(moa.Data.x, moa.Data.y) - ToScreen(_pos.x, _pos.y)); PlayHero(false); }
            yield return TalkCo("ch1_tw_moa_report3_*");
            if (TowerStory.Report3(State))
            {
                _hud.Stamp();
                AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
                Toast(StoryDb.Text("ch1_tw_note_stage2", "의뢰 갱신: 5층 우두머리"), BannerKind.Progress);
            }
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        /// <summary>첫 의뢰의 3층 계단(12-07): 의뢰를 채웠으니 귀환석으로 마을로. 보고 전에 다시 와도 3층이 끝.</summary>
        IEnumerator F3EndScene()
        {
            _busy = true;
            if (TowerStory.ClearF3(State))
            {
                yield return TalkCo("ch1_tw_f3_end_*");
                AudioManager.SfxOr("sfx_rune", "sfx_area_enter", 0.9f);
                HeroFx("fx_rune", "play", new Vector2(0, 20), 7, null);
                for (int i = 0; i < 2; i++)
                {
                    _cam.backgroundColor = Color.white; yield return new WaitForSeconds(0.07f);
                    _cam.backgroundColor = Sky; yield return new WaitForSeconds(0.1f);
                }
                PendingReturn = "f3";
            }
            else Toast(StoryDb.Text("ch1_tw_goal_report3", "길드에 3층 보고하기"), BannerKind.Progress);
            _busy = false;
            LeaveTower(true);
        }

        // ───────────── 지부장실(흐름표 26) ─────────────

        /// <summary>보고 뒤 지부장실: 헬다(하게체) → 룬 각인(사용자 ⚑2) → 장 끝 카드 → 다음 목표 "붉은 나무로: 10층 위".</summary>
        IEnumerator TowerOfficeScene()
        {
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            var ids = new List<string>();
            for (int i = 1; i <= 9; i++) ids.Add("ch1_office_" + i);
            yield return TalkCo(ids.ToArray());
            yield return TalkCo("ch1_office_rune_1", "ch1_office_rune_2");
            if (State.Flags.Add(TowerStory.RuneGiven))
            {
                State.Grant("rune");
                AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.8f);
                var card = HeroFx("fx_card_get", "appear", new Vector2(0, 44), 6, "loop");
                yield return new WaitForSeconds(0.35f);
                AudioManager.SfxOr("sfx_rune", "sfx_card_place", 0.7f);
                HeroFx("fx_rune", "play", new Vector2(0, 44), 7, null);
                Toast(StoryDb.Text("ch1_tw_note_rune", "카드를 받았다: 룬 각인"), BannerKind.Item);
                yield return new WaitForSeconds(1.3f);
                if (card != null) Destroy(card);
            }
            yield return TalkCo("ch1_office_rune_3", "ch1_office_10", "ch1_office_11");
            State.Flags.Add(TowerStory.OfficeDone);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
            _hud.EndCard(StoryDb.Text("ch1_end_card_1", "1장 끝"), StoryDb.Text("ch1_end_card_2", ""), TalkAuto);
        }
    }
}
