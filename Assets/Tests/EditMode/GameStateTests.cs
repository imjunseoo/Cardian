using NUnit.Framework;

namespace Cardian.Tests
{
    public class GameStateTests
    {
        [Test]
        public void Win_KeepsHp_AddsSilverInRange_AndRemembersFoe()
        {
            var s = new GameState();
            var r = s.Win(Enemies.MossGoblin, 23, new Rng(1), "foe:3,4");
            Assert.AreEqual(23, s.Hp);
            Assert.That(r.Silver, Is.InRange(Enemies.MossGoblin.SilverMin, Enemies.MossGoblin.SilverMax));
            Assert.AreEqual(r.Silver, s.Silver);
            Assert.IsTrue(s.Has("foe:3,4"));
        }

        [Test]
        public void Quest_CountsOnlyAfterAccept_CompletesOnThird_ThenReportPaysOnce()
        {
            var s = new GameState();
            var rng = new Rng(2);
            // 수락 전: 은화만, 의뢰는 안 움직인다
            var before = s.Win(Enemies.MossGoblin, 40, rng);
            Assert.AreEqual(0, before.BlankCards);
            Assert.AreEqual(0, s.Quest.Count);
            Assert.AreEqual(0, s.ReportQuest());

            Assert.IsTrue(s.Quest.Accept());
            Assert.IsFalse(s.Quest.Accept());
            Assert.IsFalse(s.Win(Enemies.MossGoblin, 40, rng).QuestJustDone);
            Assert.IsFalse(s.Win(Enemies.MossGoblin, 40, rng).QuestJustDone);
            Assert.IsTrue(s.Win(Enemies.MossGoblin, 40, rng).QuestJustDone);
            Assert.AreEqual(QuestStage.Done, s.Quest.Stage);
            Assert.AreEqual(3, s.BlankCards);
            // 달성 뒤의 고블린은 은화만
            Assert.AreEqual(0, s.Win(Enemies.MossGoblin, 40, rng).BlankCards);
            Assert.AreEqual(3, s.Quest.Count);

            int silver = s.Silver;
            Assert.AreEqual(s.Quest.RewardSilver, s.ReportQuest());
            Assert.AreEqual(silver + s.Quest.RewardSilver, s.Silver);
            Assert.AreEqual(QuestStage.Reported, s.Quest.Stage);
            Assert.AreEqual(0, s.ReportQuest());
        }

        [Test]
        public void Lose_TakesFifthOfSilver_RestoresHp_KeepsDeck()
        {
            var s = new GameState { Silver = 47, Hp = 3 };
            int deck = s.Deck.Count;
            Assert.AreEqual(9, s.Lose()); // floor(47 × 0.2)
            Assert.AreEqual(38, s.Silver);
            Assert.AreEqual(s.MaxHp, s.Hp);
            Assert.AreEqual(deck, s.Deck.Count);
        }

        [Test]
        public void Chest_PaysOnlyOnce()
        {
            var s = new GameState();
            var rng = new Rng(3);
            int first = s.OpenChest("chest:17,12", rng);
            Assert.That(first, Is.InRange(GameState.ChestSilverMin, GameState.ChestSilverMax));
            Assert.AreEqual(0, s.OpenChest("chest:17,12", rng));
            Assert.AreEqual(first, s.Silver);
        }

        [Test]
        public void Battle_StartsFromCarriedHp()
        {
            var m = new BattleModel(1, Enemies.MossGoblin, null, 17);
            Assert.AreEqual(17, m.HeroHp);
            Assert.AreEqual(Stats.HeroMaxHp, m.HeroMaxHp);
        }

        [Test]
        public void Deck_StartsWithThreeSpares_AndEditsWithinLimits()
        {
            var s = new GameState();
            Assert.AreEqual(12, s.Deck.Count);
            Assert.AreEqual(1, s.Spare("slash"));
            Assert.AreEqual(1, s.Spare("guard"));
            Assert.AreEqual(1, s.Spare("potion"));
            Assert.AreEqual(0, s.Spare("parry"));

            Assert.IsFalse(s.AddToDeck("parry"));  // 여벌 없음
            Assert.IsFalse(s.AddToDeck("rune"));   // 안 가진 카드
            Assert.IsTrue(s.AddToDeck("guard"));
            Assert.AreEqual(13, s.Deck.Count);
            Assert.AreEqual(0, s.Spare("guard"));

            // 최소 장수 아래로는 못 뺀다
            Assert.IsTrue(s.RemoveFromDeck("slash"));
            Assert.IsTrue(s.RemoveFromDeck("slash"));
            Assert.IsTrue(s.RemoveFromDeck("slash"));
            Assert.AreEqual(GameState.DeckMin, s.Deck.Count);
            Assert.IsFalse(s.RemoveFromDeck("hone"));
            Assert.IsTrue(s.DeckValid);
            Assert.AreEqual(4, s.Spare("slash"));
        }

        [Test]
        public void Save_RoundTrip_KeepsProgress()
        {
            var s = new GameState();
            var rng = new Rng(5);
            s.Quest.Accept();
            s.Win(Enemies.MossGoblin, 21, rng, "start_forest:foe:12,8");
            s.OpenChest("start_forest:chest:17,12", rng);
            s.AddToDeck("potion");
            s.PosX = 6.5f; s.PosY = 3f;

            var t = GameState.FromData(s.ToData());
            Assert.AreEqual(21, t.Hp);
            Assert.AreEqual(s.Silver, t.Silver);
            Assert.AreEqual(1, t.BlankCards);
            Assert.AreEqual(QuestStage.Active, t.Quest.Stage);
            Assert.AreEqual(1, t.Quest.Count);
            CollectionAssert.AreEqual(s.Deck, t.Deck);
            Assert.AreEqual(0, t.Spare("potion"));
            Assert.IsTrue(t.Has("start_forest:foe:12,8"));
            Assert.IsTrue(t.Has("start_forest:chest:17,12"));
            Assert.AreEqual(6.5f, t.PosX);
        }

        [Test]
        public void Load_DropsUnknownCards_AndFallsBackToStarterDeck()
        {
            var d = new GameState().ToData();
            d.deck = new[] { "slash", "no_such_card" }; // 규칙에 안 맞는 덱
            var t = GameState.FromData(d);
            Assert.AreEqual(12, t.Deck.Count);
            Assert.IsTrue(t.DeckValid);
        }
    }
}
