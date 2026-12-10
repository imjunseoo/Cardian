using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>탑 출근판 1장(Docs/STORY/08_tower_ch1_script.md, 사용자 11-30): 의뢰 세 단계 · 빈 패 3장 · 목표 줄 · 곁가지 이벤트 · 전투 안내 자리 · 저장.</summary>
    public class TowerStoryTests
    {
        static GameState NewGame()
        {
            var s = new GameState();
            TowerStory.Begin(s);
            return s;
        }

        [Test]
        public void Begin_GivesTowerQuest_GoalAfterDream()
        {
            var s = NewGame();
            Assert.IsTrue(TowerStory.Active(s));
            Assert.AreEqual(TowerStory.QuestId, s.Quest.Id);
            Assert.AreEqual(0, TowerStory.Stage(s));
            Assert.IsNull(TowerStory.GoalId(s));
            s.Flags.Add(Ch1.DreamSeen);
            Assert.AreEqual("ch1_goal_guild", TowerStory.GoalId(s));
        }

        [Test]
        public void Quest_ThreeStages_Floor3_Boss5_Boss10_GivesThreeBlankCards()
        {
            var s = NewGame();
            s.Quest.Accept();
            Assert.AreEqual("ch1_tw_goal_gate", TowerStory.GoalId(s));
            s.Flags.Add(Ch1.DowinSent);
            Assert.AreEqual("ch1_goal_1", TowerStory.GoalId(s));
            Assert.AreEqual(TowerStory.FirstLegTop, Tower.Top(s));      // 첫 의뢰 = 3층까지(12-07)
            Assert.AreEqual(0, TowerStory.OnBoss(s, 5));                 // 3층 전엔 5층 우두머리로 안 넘어감
            Assert.IsTrue(TowerStory.ClearF3(s));                        // 3층 계단 → 귀환
            Assert.IsFalse(TowerStory.ClearF3(s));                       // 한 번만
            Assert.AreEqual("ch1_tw_goal_report3", TowerStory.GoalId(s));
            Assert.AreEqual("tw_report3", TowerStory.TalkTo("moa", s).Event);
            Assert.IsTrue(TowerStory.Report3(s));                        // 모아에게 보고 → 2단계
            Assert.AreEqual(Tower.TopFloor, Tower.Top(s));
            Assert.AreEqual(2, TowerStory.Stage(s));
            Assert.AreEqual("ch1_goal_2", TowerStory.GoalId(s));
            Assert.AreEqual(0, TowerStory.OnBoss(s, 10));
            Assert.AreEqual(3, TowerStory.OnBoss(s, 5));
            Assert.AreEqual("ch1_goal_3", TowerStory.GoalId(s));
            Assert.AreEqual(0, TowerStory.OnBoss(s, 5));                 // 다시 잡아도 그대로
            Assert.AreEqual(4, TowerStory.OnBoss(s, 10));
            Assert.AreEqual(TowerStory.BlankCards, s.BlankCards);
            Assert.IsTrue(s.Has(TowerStory.StoneCracked));
            Assert.AreEqual(QuestStage.Done, s.Quest.Stage);
            Assert.AreEqual("ch1_goal_report", TowerStory.GoalId(s));
            Assert.AreEqual(0, TowerStory.OnBoss(s, 10));                // 보고 전·뒤엔 더 안 줌
            Assert.AreEqual(TowerStory.RewardSilver, s.ReportQuest());
            Assert.AreEqual(5, TowerStory.Stage(s));
            Assert.AreEqual("ch1_tw_goal_next", TowerStory.GoalId(s));
        }

        [Test]
        public void Talk_GurukTellsOnceAtStage3_ThenGoal3b_MoaIntroAtStart()
        {
            var s = NewGame();
            Assert.AreEqual("tw_moa_intro", TowerStory.TalkTo("moa", s).Event);
            s.Quest.Accept(); s.Flags.Add(Ch1.DowinSent);
            Assert.AreEqual("ch1_tw_guruk_sell_1", TowerStory.TalkTo("guruk", s).Lines[0]); // 1단계엔 꼭대기 이야기 없음
            TowerStory.ClearF3(s); TowerStory.Report3(s); TowerStory.OnBoss(s, 5);
            var t = TowerStory.TalkTo("guruk", s);
            Assert.AreEqual(5, t.Lines.Count);
            Assert.AreEqual("ch1_goal_3b", TowerStory.GoalId(s));
            Assert.AreEqual(1, TowerStory.TalkTo("guruk", s).Lines.Count);                 // 한 번만
            Assert.AreEqual("ch1_tw_dowin_s3", TowerStory.TalkTo("dowin", s).Lines[0]);
        }

        [Test]
        public void SideQuests_BecomeOneTimeTowerEvents()
        {
            var s = NewGame();
            s.Quest.Accept();
            Tower.Begin(s, 3);
            var r = s.Run;
            r.Floor = 2;
            r.Kinds.Clear(); r.Content.Clear();
            r.Kinds["a"] = NodeKind.Event; r.Content["a"] = TowerEvents.Text[0].Id;
            r.Kinds["b"] = NodeKind.Npc; r.Content["b"] = TowerEvents.Npc[0].Id;
            TowerStory.Inject(s, r);
            Assert.AreEqual(TowerEvents.Text[0].Id, r.Content["a"]);                       // 맡은 곁가지가 없으면 그대로
            s.Flags.Add(Ch1.TorbenOn); s.Flags.Add(Ch1.MinaOn);
            TowerStory.Inject(s, r);
            Assert.AreEqual(TowerStory.EvToolbox, r.Content["a"]);
            Assert.AreEqual(TowerStory.EvDewcap, r.Content["b"]);
            Assert.AreEqual(NodeKind.Event, r.Kinds["b"]);
            var box = TowerEvents.Get(TowerStory.EvToolbox);
            Assert.AreEqual("story:" + TowerStory.EvToolbox, Tower.Apply(s, box.Choices[0]));
            Assert.IsTrue(s.Has(Ch1.TorbenGot));
            Tower.Apply(s, TowerEvents.Get(TowerStory.EvDewcap).Choices[0]);
            Assert.AreEqual(Ch1.MinaGoal, Ch1.MinaCount(s));
            Assert.AreEqual("sq_mina_reward", Ch1.TalkTo("mina", s).Event);                // 셋 다 따면 미나에게 보상
        }

        [Test]
        public void BattleTutorial_FirstFight_ThenFirstGroup()
        {
            var s = NewGame();
            Assert.AreEqual("ch1_sight_1", TowerStory.TutorialFight(s, 1));
            var ids = TowerStory.BattleTips(s, "ch1_sight_1", "plan", 1);
            Assert.IsTrue(ids.Contains("tut_b1_plan_*"));
            Assert.IsNull(TowerStory.TutorialFight(s, 1));
            Assert.AreEqual("ch1_sight_2", TowerStory.TutorialFight(s, 2));
            var g = TowerStory.BattleTips(s, "ch1_sight_2", "plan", 1);
            Assert.IsTrue(g.Contains("tut_b2_plan_*") && g.Contains("tut_b3_plan_*") && g.Contains("tut_tw_target_1"));
            Assert.Less(g.IndexOf("tut_b2_plan_*"), g.IndexOf("tut_tw_target_1"));
            Assert.Less(g.IndexOf("tut_tw_target_1"), g.IndexOf("tut_b3_plan_*"));
            Assert.IsNull(TowerStory.TutorialFight(s, 3));
        }

        [Test]
        public void Save_KeepsTowerQuestAndStage()
        {
            var s = NewGame();
            s.Quest.Accept(); TowerStory.ClearF3(s); TowerStory.Report3(s);
            var r = GameState.FromData(UnityEngine.JsonUtility.FromJson<SaveData>(UnityEngine.JsonUtility.ToJson(s.ToData())));
            Assert.IsTrue(TowerStory.Active(r));
            Assert.AreEqual(TowerStory.QuestId, r.Quest.Id);
            Assert.AreEqual(2, TowerStory.Stage(r));
        }

        [Test]
        public void TenthFloorBoss_IsRustToothWithTwoGoblins()
        {
            var s = NewGame();
            Tower.Begin(s, 5);
            s.Run.Floor = 10;
            var e = Tower.Fight(s.Run, NodeKind.Boss);
            Assert.AreEqual(3, e.Foes.Length);
            Assert.AreEqual(Enemies.RustTooth.Id, e.Foes[0].Id);
            Assert.IsTrue(e.Foes.Skip(1).All(f => f.Id == Enemies.MossGoblin.Id));
        }
    }
}
