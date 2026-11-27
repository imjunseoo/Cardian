using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>길 안내: 따라가는 의뢰와 그 다음 할 일이 있는 곳 · 소지품 목록.</summary>
    public class GuideTests
    {
        static void Expect(GameState s, string map, string kind, string id)
        {
            var w = Ch1.CurrentWaypoint(s);
            Assert.IsNotNull(w);
            Assert.AreEqual(map, w.Map);
            Assert.AreEqual(kind, w.Kind);
            Assert.AreEqual(id, w.Id);
        }

        [Test]
        public void MainQuest_WalksThroughEveryStep()
        {
            var s = new GameState();
            Assert.AreEqual(Ch1.TrackMain, Ch1.Tracked(s));
            Expect(s, "guild_hall", "npc", "moa");              // 출근: 먼저 모아
            Ch1.TalkTo("moa", s);
            Expect(s, "guild_hall", "board", null);             // 게시판에서 수락
            s.Quest.Accept();
            Expect(s, "guild_hall", "npc", "moa");              // 접수 도장
            Ch1.TalkTo("moa", s);
            Expect(s, "mornhill", "npc", "dowin");             // 수습을 숲 문으로
            Ch1.TalkTo("dowin", s);
            Expect(s, "start_forest", "foe", "ch1_sight_1");
            s.Win(Encounters.Sight1.Foes, 40, new Rng(1), null, true);
            Expect(s, "start_forest", "foe", "ch1_sight_2");
            s.Win(Encounters.Sight2.Foes, 40, new Rng(1), null, true);
            s.Win(Encounters.Sight3.Foes, 40, new Rng(1), null, true);
            Expect(s, "guild_hall", "npc", "moa");              // 보고
            s.ReportQuest();
            Assert.IsNull(Ch1.CurrentWaypoint(s));
            Assert.IsNull(Ch1.Tracked(s));
        }

        [Test]
        public void SideQuest_CanBeTracked_AndFallsBackWhenDone()
        {
            var s = new GameState();
            Assert.IsFalse(Ch1.Track(s, Ch1.TrackTorben), "맡지 않은 의뢰는 못 고른다");
            s.Quest.Accept();
            Ch1.TalkTo("torben", s);
            Ch1.TalkTo("mina", s);
            Assert.AreEqual(Ch1.TrackMain, Ch1.Tracked(s), "고르기 전에는 본 의뢰");
            Assert.IsTrue(Ch1.Track(s, Ch1.TrackTorben));
            Expect(s, "start_forest", "pick", Ch1.TorbenPick);
            Ch1.TakePick(Ch1.TorbenPick, "x", s);
            Expect(s, "mornhill", "npc", "torben");
            Assert.IsTrue(Ch1.Track(s, Ch1.TrackMina));
            Expect(s, "start_forest", "pick", Ch1.MinaPick);
            Assert.IsTrue(Ch1.Track(s, Ch1.TrackMain));
            Assert.AreEqual(Ch1.TrackMain, Ch1.Tracked(s));
            // 고른 곁가지를 끝내면 본 의뢰로 돌아온다
            Ch1.Track(s, Ch1.TrackTorben);
            Ch1.SideReward(Ch1.TalkTo("torben", s).Event, s);
            Assert.AreEqual(Ch1.TrackMain, Ch1.Tracked(s));
        }

        [Test]
        public void Items_ListWhatRietCarries()
        {
            var s = new GameState();
            Assert.AreEqual(0, Ch1.Items(s).Count);
            s.Quest.Accept();
            Ch1.TalkTo("moa", s);
            Ch1.TalkTo("dowin", s);                             // 도윈의 한 발을 맡는다
            Ch1.TalkTo("mina", s);
            Ch1.TakePick(Ch1.MinaPick, Ch1.PickFlag(Ch1.MinaPick, "start_forest", 1, 1), s);
            Ch1.TakePick(Ch1.MinaPick, Ch1.PickFlag(Ch1.MinaPick, "start_forest", 2, 2), s);
            s.Win(Encounters.Sight1.Foes, 40, new Rng(1), null, true);
            s.Win(Encounters.Sight2.Foes, 40, new Rng(1), null, true);
            var items = Ch1.Items(s);
            Assert.AreEqual("item_blank_card", items[0].Id, "빈 패가 맨 위");
            Assert.AreEqual("item_blank_card_2", items[0].TextId);
            Assert.AreEqual(2, items[0].Count);
            Assert.AreEqual(Ch1.Bullet, items[1].Id);
            Assert.AreEqual("item_dew_mushroom", items[2].Id);
            Assert.AreEqual("송이", items[2].Unit);
            Assert.AreEqual(2, items[2].Count);
            Assert.IsTrue(Ch1.HasTipRecord(s) == false);
            Ch1.BattleTips("ch1_sight_1", "plan", 1, s);
            Assert.IsTrue(Ch1.HasTipRecord(s));
            Assert.Greater(Ch1.ResetTips(s), 0);
            Assert.AreEqual(1, Ch1.BattleTips("ch1_sight_1", "plan", 1, s).Count, "지운 뒤에는 다시 나온다");
        }
    }
}
