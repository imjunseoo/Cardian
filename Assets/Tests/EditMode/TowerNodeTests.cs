using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>12-08 "재미" — 강적 칸 · 쉼터 칸(쉬기 / 패 덜어 내기).</summary>
    public class TowerNodeTests
    {
        static readonly string[] NodesC = { "start", "a1", "a2", "b1", "b2", "c1", "c2", "stairs" };

        [Test]
        public void EliteIsStrongerThanItsBaseFight_AndHasThreeFoes()
        {
            var s = new GameState();
            var r = Tower.Begin(s, 9);
            Tower.PlanFloor(s, 6);
            var baseFight = Tower.Fight(r, NodeKind.Enemy);
            var e = Tower.Elite(baseFight);
            Assert.AreEqual("tower_elite", e.Id);
            Assert.AreEqual(System.Math.Min(3, baseFight.Foes.Length + 1), e.Foes.Length);
            Assert.Greater(e.Foes[0].MaxHp, baseFight.Foes[0].MaxHp);
            Assert.AreEqual(baseFight.Foes[0].AtkMin + Tower.EliteAtk, e.Foes[0].AtkMin);
        }

        [Test]
        public void EliteAndRest_GatedByFloor_AtMostOnePerFloor()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var s = new GameState();
                var r = Tower.Begin(s, seed);
                Tower.AssignKinds(r, NodesC); // 1층
                foreach (var k in r.Kinds.Values) { Assert.AreNotEqual(NodeKind.Elite, k); Assert.AreNotEqual(NodeKind.Rest, k); }
                Tower.PlanFloor(s, 7);
                Tower.AssignKinds(r, NodesC);
                int el = 0, re = 0;
                foreach (var kv in r.Kinds)
                {
                    if (kv.Value == NodeKind.Elite) { el++; Assert.IsTrue(r.Fights.ContainsKey(kv.Key)); }
                    if (kv.Value == NodeKind.Rest) { re++; Assert.AreEqual(TowerEvents.Rest.Id, r.Content[kv.Key]); }
                }
                Assert.LessOrEqual(el, 1);
                Assert.LessOrEqual(re, 1);
            }
        }

        [Test]
        public void Rest_HealsThirty_OrRemovesACardForThisRunOnly()
        {
            var s = new GameState();
            var r = Tower.Begin(s, 3);
            s.Hp = 10;
            Tower.Apply(s, TowerEvents.Rest.Choices[0]);
            Assert.AreEqual(10 + (int)System.Math.Ceiling(s.MaxHp * 0.3), s.Hp);
            Assert.AreEqual("removepick", Tower.Apply(s, TowerEvents.Rest.Choices[1]));
            int before = Tower.Deck(s).Count, slashes = Tower.Deck(s).FindAll(c => c == "slash").Count;
            r.Removed.Add("slash");
            Assert.AreEqual(before - 1, Tower.Deck(s).Count);
            Assert.AreEqual(slashes - 1, Tower.Deck(s).FindAll(c => c == "slash").Count);
            Assert.AreEqual(Cards.StarterDeck().Count, s.Deck.Count); // 마을 덱은 그대로
        }

        [Test]
        public void DeckMin_CountsRunCards_AndRefillsAfterRun()
        {
            var s = new GameState();
            while (s.RemoveFromDeck(s.Deck[0])) { }            // 마을: 10장까지만 뺄 수 있다
            Assert.AreEqual(GameState.DeckMin, s.Deck.Count);
            Tower.Begin(s, 3);
            s.Run.Cards.Add("slash"); s.Run.Cards.Add("guard");
            Assert.AreEqual(GameState.DeckMin + 2, s.PlayDeckCount);
            Assert.IsTrue(s.RemoveFromDeck(s.Deck[0]));        // 탑: 이 판 패까지 세어 뺄 수 있다(사용자 12-08)
            Assert.IsTrue(s.RemoveFromDeck(s.Deck[0]));
            Assert.AreEqual(GameState.DeckMin - 2, s.Deck.Count);
            Assert.IsFalse(s.CanRemoveFromDeck(s.Deck[0]));    // 이 판 패 포함 10장이면 멈춤
            Assert.IsTrue(s.DeckValid);
            Tower.Finish(s, false, false);
            Assert.AreEqual(GameState.DeckMin, s.Deck.Count);  // 판이 끝나면 빼 둔 패를 도로 넣는다
            Assert.AreEqual(2, Tower.LastRecord.DeckRefilled);
        }

        [Test]
        public void LootFloor_ClearPending_EmptiesBoth()
        {
            var s = new GameState();
            var r = Tower.Begin(s, 3);
            r.Pending.Add("loot_pearl");
            r.LootTmp.AutoPlace("loot_pearl");
            r.ClearPending();
            Assert.AreEqual(0, r.Pending.Count);
            Assert.AreEqual(0, r.LootTmp.Items.Count);
            Assert.AreEqual(Tower.TmpW, r.LootTmp.W);
        }
    }
}
