using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>마을 3단계(사용자 11-30): 마력 스탯(마법 피해) · 대장간 제작·무기 강화 · 미렐의 각인대(카드 가게) · 저장.</summary>
    public class ForgeTests
    {
        [Test]
        public void AttackPower_IsPhysicalOnly_MagicPower_IsMagicOnly()
        {
            var g = new HeroGear { Atk = 3, Magic = 2 };
            var p = BattleModel.ComputePlan(new[] { "slash", null, "arcane_slash" }, g, 0, false);
            Assert.AreEqual(6 + 2 + 3, p.First(a => a.Slot == 0).DamagePerHit);                     // 베기: 공격력만
            Assert.AreEqual((int)((5 + Stats.ArcaneFinishFlat + 2) * Stats.FinisherMult), p.First(a => a.Slot == 2).DamagePerHit); // 마력 베기: 마력만
        }

        [Test]
        public void Craft_UsesStashLootAndSilver_GivesGear()
        {
            var s = new GameState();
            var r = Forge.Recipes.First(x => x.Equip == "eq_acc_eye_ring");
            Assert.AreEqual("재료가 모자라요", Forge.CraftBlock(s, r));
            s.Stash.AddRange(new[] { "loot_monster_eye", "loot_monster_eye", "loot_silver_coin", "loot_feather" });
            Assert.AreEqual("은화가 모자라요", Forge.CraftBlock(s, r));
            s.Silver = 100;
            Assert.IsTrue(Forge.Craft(s, r));
            Assert.AreEqual(100 - r.Silver, s.Silver);
            CollectionAssert.AreEqual(new[] { "loot_feather" }, s.Stash);        // 재료만 빠짐
            Assert.AreEqual(1, s.OwnedEquip("eq_acc_eye_ring"));
            Assert.AreEqual("이미 가졌어요", Forge.CraftBlock(s, r));
            Assert.IsTrue(s.Equip("eq_acc_eye_ring"));
            Assert.AreEqual(2, s.Gear.Magic);
        }

        [Test]
        public void Upgrade_RaisesWeaponStat_CostsRise_CapsAtFive()
        {
            var s = new GameState { Silver = 1000 };
            int atk0 = s.Gear.Atk;
            Assert.IsTrue(Forge.Upgrade(s, Items.SwordStart));
            Assert.AreEqual(1000 - Forge.UpgradeCost[0], s.Silver);
            Assert.AreEqual(atk0 + 1, s.Gear.Atk);                             // 기본 검 = 공격력 무기
            for (int i = 1; i < Forge.MaxLevel; i++) Assert.IsTrue(Forge.Upgrade(s, Items.SwordStart));
            Assert.AreEqual(Forge.MaxLevel, Forge.Level(s, Items.SwordStart));
            Assert.IsFalse(Forge.Upgrade(s, Items.SwordStart));
            Assert.AreEqual("손에 익은 한손검 +5", Forge.NameOf(s, Items.SwordStart));

            s.GrantEquip("eq_sword_rune");                                     // 마력 +2 > 공격력 +1 → 강화는 마력
            Assert.IsTrue(s.Equip("eq_sword_rune"));
            Assert.IsTrue(Forge.Upgrade(s, "eq_sword_rune"));
            Assert.AreEqual(1, s.Gear.Atk);
            Assert.AreEqual(3, s.Gear.Magic);
        }

        [Test]
        public void CardShop_FiveDistinct_RefreshesEachRun_PriceByRarity()
        {
            var s = new GameState();
            CardShop.Refresh(s, new Rng(3));
            Assert.AreEqual(CardShop.Size, s.CardStock.Count);
            Assert.AreEqual(CardShop.Size, s.CardStock.Distinct().Count());
            var before = s.CardStock.ToList();
            CardShop.Ensure(s);
            CollectionAssert.AreEqual(before, s.CardStock);                    // 같은 판 = 그대로
            s.TowerRuns++;
            CardShop.Ensure(s);
            Assert.AreEqual(s.TowerRuns, s.CardStockAt);                       // 출근하면 새로
            var items = Shops.Of("mirel", s);
            Assert.AreEqual(CardShop.Size, items.Count);
            foreach (var it in items) Assert.AreEqual(CardShop.Price[Cards.Get(it.Id).Rarity], it.Price);
            s.Silver = 999;
            Assert.IsTrue(s.Buy(items[0]));
            Assert.Greater(s.OwnedCount(items[0].Id), 0);
        }

        [Test]
        public void CardShop_HigherBest_GivesHigherRarity()
        {
            int low = 0, high = 0;
            for (int k = 0; k < 40; k++)
            {
                var a = new GameState { TowerBest = 0 }; CardShop.Refresh(a, new Rng(k));
                var b = new GameState { TowerBest = 15 }; CardShop.Refresh(b, new Rng(k));
                low += a.CardStock.Sum(id => Cards.Get(id).Rarity);
                high += b.CardStock.Sum(id => Cards.Get(id).Rarity);
            }
            Assert.Greater(high, low);
        }

        [Test]
        public void Save_KeepsForgeLevelsAndCardStock()
        {
            var s = new GameState { Silver = 500 };
            Forge.Upgrade(s, Items.SwordStart); Forge.Upgrade(s, Items.SwordStart);
            CardShop.Refresh(s, new Rng(5));
            var r = GameState.FromData(UnityEngine.JsonUtility.FromJson<SaveData>(UnityEngine.JsonUtility.ToJson(s.ToData())));
            Assert.AreEqual(2, Forge.Level(r, Items.SwordStart));
            CollectionAssert.AreEqual(s.CardStock, r.CardStock);
            Assert.AreEqual(s.CardStockAt, r.CardStockAt);
            Assert.AreEqual(s.Gear.Atk, r.Gear.Atk);
        }
    }
}
