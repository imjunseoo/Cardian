using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>3장 진행(07 1·3·4절): 시작 조건 · 단계 순서 · 큰 빈 패 · 곁가지 보상.</summary>
    public class Ch3FlowTests
    {
        static GameState AfterCh2()
        {
            var s = new GameState();
            s.Quest.Accept(); for (int i = 0; i < 3; i++) s.Quest.Progress(); s.ReportQuest();
            s.Flags.Add(Ch1.Ended); s.Flags.Add(Ch1.DreamSeen);
            Ch2.StartChapter(s); s.Flags.Add(Ch2.GurukMet); Ch2.Sleep(s); s.Flags.Add(Ch2.SheetSeen); Ch2.Accept(s);
            Ch2.FindTrace(s, 1); Ch2.FindTrace(s, 2); Ch2.BeatBoss(s); Ch2.FindWoodcutter(s); Ch2.Report(s);
            return s;
        }

        [Test]
        public void StartsOnlyAfterCh2_ThenStepsInOrder()
        {
            var s = AfterCh2();
            Assert.IsTrue(Ch3.CanStart(s));
            Assert.IsFalse(Ch3.Active(s));
            Ch3.StartChapter(s);
            Assert.IsTrue(Ch3.Active(s));
            Assert.AreEqual(Ch3.QuestId, s.Quest.Id);
            Assert.AreEqual(Ch3.Step.Guild, Ch3.StepOf(s));
            Ch3.MeetMoa(s);
            Assert.AreEqual(Ch3.Step.Gate, Ch3.StepOf(s));
            Ch3.Join(s);
            Assert.AreEqual(1, s.OwnedCount("chain_hook"));
            Assert.IsTrue(Ch3.Following(s));
            Assert.AreEqual(Ch3.Step.Go, Ch3.StepOf(s));
            Assert.IsFalse(Ch3.FindRoot(s, 1)); // 싸움 2 전엔 문양을 못 찾음
            s.Flags.Add(Ch3.RootsWon);
            Assert.AreEqual(Ch3.Step.Roots, Ch3.StepOf(s));
            Assert.IsFalse(Ch3.FindRoot(s, 2));
            Assert.IsFalse(Ch3.FindRoot(s, 2)); // 같은 문양 두 번은 안 셈
            Assert.IsFalse(Ch3.FindRoot(s, 1));
            Assert.IsTrue(Ch3.FindRoot(s, 3));
            Assert.AreEqual(Ch3.Step.Door, Ch3.StepOf(s));
        }

        [Test]
        public void Door_UsesBigBlankCard_ItStaysInTheDoor()
        {
            var s = AfterCh2();
            Ch3.StartChapter(s); Ch3.MeetMoa(s); Ch3.Join(s); s.Flags.Add(Ch3.RootsWon);
            for (int i = 1; i <= 3; i++) Ch3.FindRoot(s, i);
            int blanks = s.BlankCards;
            Assert.IsTrue(s.Has("item_blank_card_big"));
            Ch3.OpenDoor(s);
            Assert.AreEqual(blanks - 1, s.BlankCards);
            Assert.IsFalse(s.Has("item_blank_card_big"));
            Assert.IsTrue(s.Has("item_blank_card_big_used"));
            Assert.AreEqual(Ch3.Step.Mural, Ch3.StepOf(s));
            for (int i = 1; i <= 3; i++) Assert.IsFalse(Ch3.ReadMural(s, i));
            Assert.IsTrue(Ch3.ReadMural(s, 4));
            Assert.AreEqual(Ch3.Step.Yard, Ch3.StepOf(s));
            s.Flags.Add(Ch3.StatueDone); Ch3.BeatStatue(s);
            Assert.AreEqual(1, s.OwnedCount("deft_parry"));
            Assert.AreEqual(Ch3.Step.Altar, Ch3.StepOf(s));
            Ch3.SeeAltar(s);
            Assert.AreEqual(Ch3.Step.End, Ch3.StepOf(s));
            Assert.IsFalse(Ch3.Following(s));
        }

        [Test]
        public void Sides_TakeMeetReward()
        {
            var s = AfterCh2();
            Ch3.StartChapter(s); Ch3.MeetMoa(s);
            Assert.IsFalse(Ch3.TakeSide(s, Ch3.Boro)); // [B] 전엔 못 맡음
            Ch3.Join(s);
            Assert.IsTrue(Ch3.TakeSide(s, Ch3.Boro));
            Assert.IsTrue(Ch3.TakeSide(s, Ch3.Sheep));
            Assert.AreEqual(1, Ch3.PickBranch(s, 2));
            Assert.AreEqual(0, Ch3.PickBranch(s, 2));
            Assert.AreEqual(2, Ch3.PickBranch(s, 1));
            Assert.IsNull(Ch3.SideReward(s, Ch3.Boro));
            Assert.AreEqual(3, Ch3.PickBranch(s, 3));
            int silver = s.Silver;
            Assert.AreEqual("sq3_boro_note_done", Ch3.SideReward(s, Ch3.Boro));
            Assert.AreEqual(silver + 12, s.Silver);
            Assert.AreEqual(1, s.Home.OwnedCount("home_red_shelf"));
            Assert.IsTrue(Ch3.MeetSide(s, Ch3.Sheep));
            Assert.AreEqual("sq3_sheep_note_done", Ch3.SideReward(s, Ch3.Sheep));
            Assert.AreEqual(1, s.OwnedEquip("eq_coat_wool"));
            Assert.IsNull(Ch3.SideReward(s, Ch3.Sheep));
        }

        [Test]
        public void Ch2RewardFurniture_IsReallyGranted()
        {
            var s = new GameState();
            foreach (var id in new[] { "home_wool_rug", "home_mill_model", "home_gear_chime" })
            {
                s.Home.Grant(id);
                Assert.AreEqual(1, s.Home.OwnedCount(id), id);
            }
        }
    }
}
