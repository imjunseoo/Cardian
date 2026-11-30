using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>사용자 11-30 전투 규칙: 방어도 · 치명타 · 응급약 % · 예상 = 실제 · 마법/물리 · 등급 4단 · 숲 몬스터 · 유실물 확률.</summary>
    public class CombatRulesTests
    {
        [Test]
        public void ArtifactBlock_TurnAndBattleStart()
        {
            var m = new BattleModel(3, null, Enumerable.Repeat("slash", 12));
            m.ApplyGear(new HeroGear { TurnBlock = 4, BattleBlock = 10 });
            m.BeginTurn();
            Assert.AreEqual(14, m.Block);       // 첫 턴 = 매 턴 4 + 첫 턴 10
            Assert.AreEqual(14, m.StartBlock);
            m.Commit(); m.EndTurn(); m.BeginTurn();
            Assert.AreEqual(4, m.Block);        // 그 뒤로는 매 턴 4만
        }

        [Test]
        public void Crit_AlwaysWhenChanceIs100()
        {
            var m = new BattleModel(1);
            m.ApplyGear(new HeroGear { CritChance = 100, CritDamage = 50 });
            Assert.AreEqual(15, m.RollCrit(10, out bool crit));
            Assert.IsTrue(crit);
            m.ApplyGear(new HeroGear());
            Assert.AreEqual(10, m.RollCrit(10, out crit));
            Assert.IsFalse(crit);
            var s = new GameState();
            Assert.AreEqual(Stats.HeroCritChance, s.Gear.CritChance); // 리에트 기본 치명타
            Assert.AreEqual(Stats.HeroCritDamage, s.Gear.CritDamage);
        }

        [Test]
        public void Preview_IncludesAttackPower_AndPotionUsesMaxHp()
        {
            var m = new BattleModel(2, null, Enumerable.Repeat("slash", 12));
            m.ApplyGear(new HeroGear { Atk = 3, MaxHp = 20 });
            var p = m.PreviewFor(new[] { "slash", "potion", null });
            Assert.AreEqual(6 + 2 + 3, p[0].DamagePerHit);              // 피해 6 + 선제 2 + 공격력 3
            Assert.AreEqual(Stats.PotionHeal(60, true), p[1].Heal);      // 최대 HP 60의 25% = 15
            Assert.AreEqual(15, p[1].Heal);
        }

        [Test]
        public void MagicAndPhysical_AreMarked()
        {
            var p = BattleModel.ComputePlan(new[] { "slash", null, "arcane_slash" });
            Assert.IsFalse(p.First(a => a.Slot == 0).Magic);
            Assert.IsTrue(p.First(a => a.Slot == 2).Magic);
            Assert.IsTrue(Cards.ArcaneSlash.Magic);
        }

        [Test]
        public void Rarity_FourTiers_AllUsedByArtifacts()
        {
            Assert.AreEqual("노말", Rarity.Name(0)); Assert.AreEqual("전설", Rarity.Name(3));
            Assert.AreEqual(Rarity.Normal, Rarity.Of(10)); Assert.AreEqual(Rarity.Rare, Rarity.Of(62));
            Assert.AreEqual(Rarity.Epic, Rarity.Of(95)); Assert.AreEqual(Rarity.Legend, Rarity.Of(125));
            for (int r = 0; r < 4; r++) Assert.IsTrue(Artifacts.All.Any(a => a.Rarity == r), "등급 " + r);
            Assert.IsTrue(Artifacts.All.Any(a => a.CritChance > 0) && Artifacts.All.Any(a => a.CritDamage > 0));
            Assert.IsTrue(Artifacts.All.Where(a => a.TurnBlock > 0 || a.BattleBlock > 0).All(a => a.Rarity >= Rarity.Epic)); // 방어도 아티팩트는 높은 등급
            Assert.IsTrue(Loot.All.Any(l => l.Rarity == Rarity.Legend));
        }

        [Test]
        public void ForestFloors_UseForestBg_AndNewMonsters()
        {
            var s = new GameState();
            var r = Tower.Begin(s, 21);
            bool slimeOrWolf = false;
            for (int f = 1; f <= 9; f++)
            {
                r.Floor = f;
                for (int k = 0; k < 6; k++)
                {
                    var e = Tower.Fight(r, NodeKind.Enemy);
                    Assert.AreEqual("forest_bg", e.Bg, "층 " + f);
                    slimeOrWolf |= e.Foes.Any(x => x.Id == "moss_slime" || x.Id == "moss_wolf" || x.Id == "thorn_slime");
                }
            }
            r.Floor = 10;
            Assert.AreEqual("forest_bg", Tower.Fight(r, NodeKind.Boss).Bg);
            Assert.IsTrue(slimeOrWolf);
        }

        [Test]
        public void MonsterDrops_AreChanceBased_ChestGivesTwoOrThree()
        {
            var rng = new Rng(9);
            int total = 0, fights = 200;
            for (int i = 0; i < fights; i++) { var l = Loot.FromFight(rng, 1, 1, false); Assert.LessOrEqual(l.Count, 1); total += l.Count; }
            Assert.That(total, Is.InRange(fights / 5, fights * 3 / 5)); // 1층 38% 언저리
            for (int i = 0; i < 20; i++) Assert.That(Loot.FromChest(rng, 3).Count, Is.InRange(2, 3));
        }
    }
}
