using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>탑 2부(Docs/STORY/09_tower_ch2_script.md v0.2): 층 틀 · 싸움 · 체력제 석상 · 단계 · 곁가지.</summary>
    public class TowerPart2Tests
    {
        static readonly string[] NodesA = { "start", "a1", "a2", "a3", "b1", "b2", "stairs" };

        static GameState Part2(int stage)
        {
            var s = new GameState();
            TowerStory.Begin(s);
            TowerStory2.DebugStage(s, stage);
            return s;
        }

        [Test]
        public void Layouts_FollowFloorBands()
        {
            var s = Part2(8);
            Tower.Begin(s, 5);
            for (int f = 11; f <= 20; f++)
            {
                Tower.PlanFloor(s, f);
                string l = s.Run.Layout;
                if (f <= 14) Assert.That(Tower.RedLayouts, Does.Contain(l), f.ToString());
                else if (f == 15) Assert.AreEqual(Tower.RedTreeLayout, l);
                else if (f < 20) Assert.That(Tower.RuinLayouts, Does.Contain(l), f.ToString());
                else Assert.AreEqual(Tower.YardLayout, l);
            }
        }

        [Test]
        public void Floor20_IsHpStatue_NotTrial()
        {
            var s = Part2(10);
            var r = Tower.Begin(s, 3);
            Tower.PlanFloor(s, 20);
            var boss = Tower.Fight(r, NodeKind.Boss);
            Assert.AreEqual(1, boss.Foes.Length);
            var st = boss.Foes[0];
            Assert.AreEqual("gate_statue_tw", st.Id);
            Assert.IsTrue(st.Statue);
            Assert.IsFalse(st.Trial);                      // 체력제(⚑3 B): 공격이 박힌다
            Assert.Greater(st.MaxHp, Enemies.GateStatueTw.MaxHp); // 층 보정
            Assert.AreEqual("yard_bg", boss.Bg);
            Assert.IsTrue(Enemies.GateStatue.Trial);       // 07 석상은 시험 규칙 그대로
        }

        [Test]
        public void Floor15_Boss_IsRootsGroup_AndRuinFightsUseRuinBackgrounds()
        {
            var s = Part2(8);
            var r = Tower.Begin(s, 3);
            Tower.PlanFloor(s, 15);
            var boss = Tower.Fight(r, NodeKind.Boss);
            Assert.AreEqual(3, boss.Foes.Length);
            Assert.AreEqual("moss_goblin_big", boss.Foes[0].Id);
            Tower.PlanFloor(s, 17);
            Assert.AreEqual("cellar_bg", Tower.Fight(r, NodeKind.Enemy).Bg);
            Tower.PlanFloor(s, 18);
            Assert.AreEqual("colonnade_bg", Tower.Fight(r, NodeKind.Enemy).Bg);
            Tower.PlanFloor(s, 12);
            Assert.AreEqual("forest_bg", Tower.Fight(r, NodeKind.Enemy).Bg);
        }

        [Test]
        public void Floor11Plus_NpcsAndEventsComeFromPart2Pools()
        {
            var s = Part2(8);
            var r = Tower.Begin(s, 11);
            Tower.PlanFloor(s, 12);
            Tower.AssignKinds(r, NodesA);
            foreach (var kv in r.Kinds)
            {
                if (kv.Value == NodeKind.Npc) Assert.That(r.Content[kv.Key], Is.EqualTo("npc_guruk_2").Or.EqualTo("npc_mina_2"));
                if (kv.Value == NodeKind.Event) Assert.IsNotNull(TowerEvents.Get(r.Content[kv.Key]));
            }
        }

        [Test]
        public void Stages_FogDoorEnd()
        {
            var s = Part2(7);
            Assert.AreEqual(1, TowerStory2.Stage(s));
            Assert.IsTrue(TowerStory2.Escort(s));
            Assert.AreEqual(Tower.TopFloor, Tower.Top(s));
            Assert.IsTrue(TowerStory2.OnBoss10(s));           // 10층 위 안개가 열림
            Assert.AreEqual(Tower.Part2Top, Tower.Top(s));
            Assert.AreEqual(2, TowerStory2.Stage(s));
            s.BlankCards = 3;
            Assert.IsTrue(TowerStory2.OnBoss15(s));           // 돌문에 빈 패 한 장
            Assert.AreEqual(2, s.BlankCards);
            Assert.AreEqual(3, TowerStory2.Stage(s));
            Assert.IsFalse(TowerStory2.OnBoss15(s));          // 한 번만
            Assert.IsTrue(TowerStory2.OnBoss20(s));
            Assert.AreEqual(4, TowerStory2.Stage(s));
            Assert.IsFalse(TowerStory2.Escort(s));
            Assert.Greater(s.OwnedCount("deft_parry"), 0);
        }

        [Test]
        public void SideQuest_Axe_InjectPickReward()
        {
            var s = Part2(8);
            s.Flags.Add(TowerStory2.AxeOn);
            var r = Tower.Begin(s, 21);
            Tower.PlanFloor(s, 12);
            Tower.AssignKinds(r, NodesA);
            TowerStory2.Inject(s, r);
            bool placed = r.Content.ContainsValue(TowerStory2.EvAxe);
            bool anySlot = false;
            foreach (var k in r.Kinds.Values) anySlot |= k == NodeKind.Event || k == NodeKind.Npc;
            Assert.AreEqual(anySlot, placed);
            Assert.AreEqual("story:" + TowerStory2.EvAxe, TowerStory2.Pick(s, TowerStory2.EvAxe));
            int silver = s.Silver;
            Assert.AreEqual("sq3_axe_note_done", TowerStory2.Reward(s, "axe_done"));
            Assert.AreEqual(silver + 12, s.Silver);
            Assert.IsNull(TowerStory2.Reward(s, "axe_done"));  // 한 번만
        }

        [Test]
        public void EscortRemovesMirelEncounter()
        {
            var s = Part2(7);
            var r = Tower.Begin(s, 2);
            Tower.AssignKinds(r, NodesA);
            r.Content["a2"] = "npc_mirel";
            TowerStory2.Inject(s, r);
            Assert.AreNotEqual("npc_mirel", r.Content["a2"]);
        }
    }
}
