using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>탑 2단계 유실물(Docs/GDD_TOWER.md): 격자 가방 · 돌리기 · 판 끝(쓰러짐/귀환/정복) · 보관함 · 저장 · 팔기.</summary>
    public class LootTests
    {
        [Test]
        public void Grid_PlacesWithoutOverlap_AndRotates()
        {
            var g = new LootGrid(6, 4);
            Assert.IsNotNull(g.Place("loot_skull", 0, 0, false));              // 2×2
            Assert.IsFalse(g.Fits("loot_copper_coin", 1, 1, false));           // 해골 안
            Assert.IsTrue(g.Fits("loot_copper_coin", 2, 0, false));
            Assert.IsFalse(g.Fits("loot_knife", 5, 3, false));                 // 1×2: 아래로 넘침
            Assert.IsTrue(g.Fits("loot_knife", 4, 3, true));                   // 돌리면 2×1로 들어감
            var it = g.Place("loot_knife", 4, 3, true);
            Assert.AreEqual(2, it.W); Assert.AreEqual(1, it.H);
            Assert.AreSame(it, g.At(5, 3));
            Assert.AreEqual(4 + 2, g.UsedCells);
            Assert.AreEqual(Loot.Get("loot_skull").Value + Loot.Get("loot_knife").Value, g.Value);
        }

        [Test]
        public void AutoPlace_FillsThenFails()
        {
            var safe = new LootGrid(Tower.SafeW, Tower.SafeH);
            Assert.IsNotNull(safe.AutoPlace("loot_silver_ingot"));             // 2×1 꼭 맞음
            Assert.IsNull(safe.AutoPlace("loot_copper_coin"));
            var bag = new LootGrid(6, 4);
            for (int i = 0; i < 6; i++) Assert.IsNotNull(bag.AutoPlace("loot_skull"));
            Assert.IsNull(bag.AutoPlace("loot_copper_coin"));                  // 2×2 여섯 개 = 24칸 꽉
        }

        [Test]
        public void Roll_RespectsFloors_AndBossGivesBigOne()
        {
            var rng = new Rng(7);
            for (int k = 0; k < 40; k++)
                foreach (var id in Loot.Roll(rng, 1, false))
                {
                    var d = Loot.Get(id);
                    Assert.IsNotNull(d);
                    Assert.LessOrEqual(d.MinFloor, 1, id);
                    Assert.IsFalse(d.BossOnly, id);
                }
            var b = Loot.Roll(new Rng(3), 5, true);
            Assert.GreaterOrEqual(b.Count, 2);
            Assert.GreaterOrEqual(Loot.Get(b[0]).Cells, 4);
        }

        static GameState RunWithLoot()
        {
            var s = new GameState();
            Tower.Begin(s, 11);
            s.Run.Bag.Place("loot_skull", 0, 0, false);        // 9
            s.Run.Bag.Place("loot_copper_coin", 2, 0, false);  // 2
            s.Run.Safe.Place("loot_cut_ruby", 0, 0, false);    // 24
            s.Run.Pending.Add("loot_pearl");                   // 15
            return s;
        }

        [Test]
        public void Death_KeepsOnlySafeSlot()
        {
            var s = RunWithLoot();
            var e = Tower.Finish(s, false, true);
            CollectionAssert.AreEquivalent(new[] { "loot_cut_ruby" }, s.Stash);
            Assert.AreEqual(24, e.KeptValue);
            Assert.AreEqual(11, e.LostValue);
            Assert.AreEqual(24, s.TowerLastValue);
            Assert.IsNull(s.Run);
        }

        [Test]
        public void Return_KeepsBagAndSafe_ClearAlsoKeepsPending()
        {
            var s = RunWithLoot();
            var e = Tower.Finish(s, false, false);
            Assert.AreEqual(3, s.Stash.Count);
            Assert.AreEqual(35, e.KeptValue);
            Assert.AreEqual(0, e.LostValue);
            Assert.AreEqual(35, s.TowerBestValue);

            var c = RunWithLoot();
            Tower.Finish(c, true, false);
            Assert.AreEqual(4, c.Stash.Count);
            Assert.AreEqual(50, c.TowerBestValue);
        }

        [Test]
        public void SaveMidRun_IsLikeDeath_StashSurvives()
        {
            var s = RunWithLoot();
            s.Stash.Add("loot_wine");
            s.TowerBestValue = 40;
            var d = GameState.FromData(s.ToData());
            Assert.IsNull(d.Run);
            CollectionAssert.AreEquivalent(new[] { "loot_wine", "loot_cut_ruby" }, d.Stash);
            Assert.AreEqual(40, d.TowerBestValue);
            Assert.AreEqual(1, s.Stash.Count); // 저장은 지금 상태를 바꾸지 않음
        }

        [Test]
        public void Sell_GivesSilver_AndCountsTotal()
        {
            var s = new GameState();
            int silver = s.Silver;
            s.Stash.AddRange(new[] { "loot_skull", "loot_copper_coin", "loot_copper_coin" });
            Assert.AreEqual(2, Loot.Sell(s, 1));
            Assert.AreEqual(silver + 2, s.Silver);
            Assert.AreEqual(11, Loot.SellAll(s));
            Assert.AreEqual(0, s.Stash.Count);
            Assert.AreEqual(silver + 13, s.Silver);
            Assert.AreEqual(13, s.LootSold);
        }

        [Test]
        public void LootEvent_PutsFindsInPending()
        {
            var s = new GameState();
            Tower.Begin(s, 5);
            string got = Tower.Apply(s, new EventChoice { Effect = EventEffect.Loot, Value = 2 });
            StringAssert.StartsWith("loot:", got);
            Assert.AreEqual(2, s.Run.Pending.Count);
            int hp = s.Hp;
            Tower.Apply(s, new EventChoice { Effect = EventEffect.HurtForLoot, Value = 1 });
            Assert.AreEqual(hp - 6, s.Hp);
            Assert.AreEqual(3, s.Run.Pending.Count);
        }

        [Test]
        public void EveryLootAndArtifact_HasAnIconName()
        {
            foreach (var d in Loot.All) { Assert.IsFalse(string.IsNullOrEmpty(d.Icon), d.Id); Assert.Greater(d.Value, 0, d.Id); }
            foreach (var a in Artifacts.All) StringAssert.StartsWith("art_", a.Id);
        }
    }
}
