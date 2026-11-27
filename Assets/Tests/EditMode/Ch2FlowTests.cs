using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>2장 진행(06 1·3·4절).</summary>
    public class Ch2FlowTests
    {
        static GameState AfterCh1()
        {
            var s = new GameState();
            s.Quest.Accept(); for (int i = 0; i < 3; i++) s.Quest.Progress(); s.ReportQuest();
            s.Flags.Add(Ch1.Ended);
            return s;
        }

        [Test]
        public void Office_GivesRune_ThenGuruk_Sleep_Day2()
        {
            var s = AfterCh1();
            Assert.AreEqual(Ch2.Step.Office, Ch2.StepOf(s));
            int rune = s.OwnedCount("rune");
            Ch2.StartChapter(s);
            Assert.AreEqual(rune + 1, s.OwnedCount("rune"));
            Assert.AreEqual(Ch2.Step.Afternoon, Ch2.StepOf(s));
            Assert.IsFalse(Ch2.CanSleep(s)); // 구룩 먼저
            Assert.AreEqual("guruk", Ch2.MainWaypoint(s).Id);
            var t = Ch2.TalkTo("guruk", s);
            Assert.AreEqual("guruk_met", t.Event);
            s.Flags.Add(Ch2.GurukMet);
            Assert.AreEqual(Ch2.Step.Sleep, Ch2.StepOf(s));
            s.Hp = 10;
            Assert.IsTrue(Ch2.Sleep(s));
            Assert.AreEqual(s.MaxHp, s.Hp);
            Assert.AreEqual(Ch2.Step.Board, Ch2.StepOf(s));
            Assert.IsFalse(Ch2.Sleep(s));
        }

        [Test]
        public void Board_Moa_Accept_OpensBridge_TracesAnyOrder()
        {
            var s = AfterCh1(); Ch2.StartChapter(s); s.Flags.Add(Ch2.GurukMet); Ch2.Sleep(s);
            Assert.IsFalse(Ch2.BridgeOpen(s));
            Assert.AreEqual("board", Ch2.MainWaypoint(s).Kind);
            s.Flags.Add(Ch2.SheetSeen);
            Assert.AreEqual("ch2_accept", Ch2.TalkTo("moa", s).Event);
            Assert.IsTrue(Ch2.Accept(s));
            Assert.IsTrue(Ch2.BridgeOpen(s));
            Assert.AreEqual("ch2_trace1", Ch2.MainWaypoint(s).Id);
            Assert.IsFalse(Ch2.FindTrace(s, 2));
            Assert.AreEqual("ch2_trace1", Ch2.MainWaypoint(s).Id);
            Assert.IsFalse(Ch2.ColonnadeOpen(s));
            Assert.IsTrue(Ch2.FindTrace(s, 1));
            Assert.IsTrue(Ch2.ColonnadeOpen(s));
            Assert.AreEqual(Ch2.Step.Colonnade, Ch2.StepOf(s));
        }

        [Test]
        public void Boss_Hut_Report_EndsChapter()
        {
            var s = AfterCh1(); Ch2.StartChapter(s); s.Flags.Add(Ch2.GurukMet); Ch2.Sleep(s); s.Flags.Add(Ch2.SheetSeen); Ch2.Accept(s);
            Ch2.FindTrace(s, 1); Ch2.FindTrace(s, 2);
            int blanks = s.BlankCards;
            Ch2.BeatBoss(s);
            Assert.AreEqual(blanks + 1, s.BlankCards);
            Assert.IsTrue(Ch2.HutOpen(s));
            Assert.AreEqual("ch2_hut", Ch2.TalkTo("woodcutter", s).Event);
            Ch2.FindWoodcutter(s);
            Assert.AreEqual(Ch2.Step.Report, Ch2.StepOf(s));
            int silver = s.Silver;
            Assert.AreEqual(Ch2.Reward, Ch2.Report(s));
            Assert.AreEqual(silver + Ch2.Reward, s.Silver);
            Assert.AreEqual(Ch2.Step.After, Ch2.StepOf(s));
        }

        [Test]
        public void Sides_Board_Take_Meet_Reward()
        {
            var s = AfterCh1(); Ch2.StartChapter(s);
            Assert.AreEqual(0, Ch2.BoardSides(s).Count); // 1일째엔 없음
            s.Flags.Add(Ch2.GurukMet); Ch2.Sleep(s);
            Assert.AreEqual(4, Ch2.BoardSides(s).Count);
            Assert.IsTrue(Ch2.TakeSide(s, Ch2.Mill));
            Assert.IsNull(Ch2.SideReward(s, Ch2.Mill)); // 아직 안 닦음
            for (int i = 1; i <= 3; i++) Ch2.WipeMill(s, i);
            Assert.IsTrue(s.Has(Ch2.Met(Ch2.Mill)));
            int silver = s.Silver;
            Assert.AreEqual("sq2_mill_note_done", Ch2.SideReward(s, Ch2.Mill));
            Assert.AreEqual(silver + 8, s.Silver);
            Assert.IsNull(Ch2.SideReward(s, Ch2.Mill)); // 한 번만
            Assert.IsTrue(Ch2.TakeSide(s, Ch2.Guruk));
            Assert.AreEqual("goblin_village", Ch2.SideWaypoint(s, Ch2.Guruk).Map);
        }

        [Test]
        public void Ch2Quest_SurvivesSave()
        {
            var s = AfterCh1(); Ch2.StartChapter(s); s.Flags.Add(Ch2.GurukMet); Ch2.Sleep(s); s.Flags.Add(Ch2.SheetSeen); Ch2.Accept(s);
            Ch2.FindTrace(s, 2);
            var r = GameState.FromData(s.ToData());
            Assert.AreEqual(Ch2.QuestId, r.Quest.Id);
            Assert.AreEqual(Ch2.Step.Search, Ch2.StepOf(r));
            Assert.AreEqual(1, Ch2.Traces(r));
        }
    }
}
