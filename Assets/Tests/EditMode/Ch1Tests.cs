using NUnit.Framework;

namespace Cardian.Tests
{
    public class Ch1Tests
    {
        [Test]
        public void Moa_FirstMeeting_ThenRepeatLine()
        {
            var s = new GameState();
            CollectionAssert.AreEqual(new[] { "ch1_moa_before_1", "ch1_moa_before_2", "ch1_moa_before_3" }, Ch1.TalkTo("moa", s).Lines);
            CollectionAssert.AreEqual(new[] { "ch1_moa_before_r1" }, Ch1.TalkTo("moa", s).Lines);
            Assert.IsFalse(Ch1.GateOpen(s));
        }

        [Test]
        public void AfterAccept_MoaStamps_ThenAlternates_AndDowinGoesToGate()
        {
            var s = new GameState();
            s.Quest.Accept();
            Assert.IsTrue(Ch1.GateOpen(s));
            Assert.AreEqual(4, Ch1.TalkTo("moa", s).Lines.Count);
            Assert.AreEqual("ch1_moa_active_r1", Ch1.TalkTo("moa", s).Lines[0]);
            Assert.AreEqual("ch1_moa_active_r2", Ch1.TalkTo("moa", s).Lines[0]);
            Assert.AreEqual("ch1_moa_active_r1", Ch1.TalkTo("moa", s).Lines[0]);

            Assert.IsFalse(Ch1.DowinAtGate(s));
            var first = Ch1.TalkTo("dowin", s);
            Assert.AreEqual("dowin_run", first.Event);
            Assert.AreEqual("ch1_deck_hint", first.Lines[first.Lines.Count - 1]);
            Assert.IsTrue(Ch1.DowinAtGate(s));
            Assert.AreEqual("ch1_dowin_active_r1", Ch1.TalkTo("dowin", s).Lines[0]);
            s.Win(Enemies.MossGoblin, 40, new Rng(1));
            CollectionAssert.AreEqual(new[] { "ch1_dowin_active_r2", "ch1_dowin_active_r3" }, Ch1.TalkTo("dowin", s).Lines);
        }

        [Test]
        public void Done_MoaReports_WithEndScene()
        {
            var s = new GameState();
            s.Quest.Accept();
            var rng = new Rng(2);
            for (int i = 0; i < 3; i++) s.Win(Enemies.MossGoblin, 40, rng);
            Assert.AreEqual("ch1_blank_3", Ch1.BlankLine(s.BlankCards));
            var t = Ch1.TalkTo("moa", s);
            Assert.AreEqual("report", t.Event);
            Assert.AreEqual("ch1_moa_done_1", t.Lines[0]);
            Assert.AreEqual("ch1_end_6", t.Lines[t.Lines.Count - 1]);
            s.ReportQuest();
            Assert.AreEqual("ch1_moa_after_r1", Ch1.TalkTo("moa", s).Lines[0]);
            Assert.AreEqual("ch1_mina_after_1", Ch1.TalkTo("mina", s).Lines[0]);
        }
    }
}
