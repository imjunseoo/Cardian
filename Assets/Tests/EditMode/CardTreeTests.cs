using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>카드 세 갈래(Docs/CARD_TREES.md, 사용자 11-30): 기획서 예시 값 · [검술] 콤보 · [공명] 띄우기 · [도구] · 연막·마름쇠·묶기·무방비·투지 · 셋 중 하나.</summary>
    public class CardTreeTests
    {
        static System.Collections.Generic.List<SlotAction> P(string a, string b, string c, int arcane = 0) =>
            BattleModel.ComputePlan(new[] { a, b, c }, default, 0, false, Stats.HeroMaxHp, arcane);

        static int Total(System.Collections.Generic.List<SlotAction> p) => p.Sum(x => x.TotalDamage);

        [Test]
        public void PlanExamples_MatchTheDoc()
        {
            Assert.AreEqual(59, Total(P("deep_slash", "flurry", "flash_cut")));         // 12 + 10 + (15+10)×1.5
            Assert.AreEqual(42, Total(P("horizontal_slash", "flurry", "crush")));       // 7 + 5×3 + 20 (검술 콤보)
            Assert.AreEqual(54, Total(P("arcane_slash", "imbue", "mana_burst")));       // 15 + 39 (공명 + 깃들이기 양옆)
            Assert.AreEqual(65, Total(P("arcane_slash", "overcharge", "mana_burst")));  // 16 + 49
            Assert.AreEqual(56, Total(P("weight_hook", "parry", "chain_frenzy")));      // (1+4)×1.5 = 7 × 8
            Assert.AreEqual(8, Total(P(null, "parry", "chain_frenzy")));                // 무게추 없으면 1 × 8
        }

        [Test]
        public void Sword_NoSlotEffects_ComboOnlyAfterSword()
        {
            Assert.AreEqual(7, P("horizontal_slash", null, null)[0].DamagePerHit);      // 선제 +2 없음
            Assert.AreEqual(7, P(null, null, "horizontal_slash")[0].DamagePerHit);      // 마무리 ×1.5 없음
            Assert.AreEqual(11, P("flurry", "horizontal_slash", null)[1].DamagePerHit); // 왼쪽 [검술] → 콤보 +4
            Assert.AreEqual(7, P("slash", "horizontal_slash", null)[1].DamagePerHit);   // 왼쪽이 베기면 콤보 없음
            Assert.AreEqual(2, P(null, "flurry", null)[0].Hits);
            Assert.AreEqual(11, P("brace", "brace", null)[1].Block);                    // 버티기 콤보 +5
        }

        [Test]
        public void Resonance_OnlyWhenSpaced()
        {
            var spaced = P("arcane_slash", null, "arcane_pierce");
            Assert.AreEqual(5 + 2 + 4, spaced[0].DamagePerHit);                         // 선제 +2, 공명 +4
            Assert.AreEqual((int)((8 + 4) * 1.5f), spaced[1].DamagePerHit);             // 마무리 ×1.5, 공명 +4
            var adjacent = P("arcane_slash", "arcane_pierce", null);
            Assert.AreEqual(7, adjacent[0].DamagePerHit);                               // 붙이면 공명 없음
            Assert.AreEqual(8, adjacent[1].DamagePerHit);
            Assert.AreEqual(0, P("mana_burst", null, null)[0].DamagePerHit);            // 마력 폭발은 ③에서만(선제 +2도 안 남음)
            Assert.AreEqual(4 + 2, P("arcane_pierce", null, null)[0].DamagePerHit);     // 비전 찌르기 ①: 절반(4) + 선제 2
            Assert.AreEqual(36, P(null, null, "star_cleave", 8)[0].DamagePerHit);       // 별 가르기 8장 = 24 × 1.5
        }

        [Test]
        public void Tool_IgnoresAttackPowerAndSlots_ShurikenHitsAll()
        {
            var g = new HeroGear { Atk = 5 };
            var p = BattleModel.ComputePlan(new[] { "shuriken", null, null }, g, 0, false);
            Assert.AreEqual(3, p[0].DamagePerHit);
            Assert.IsTrue(p[0].AllFoes);
            var m = new BattleModel(4, null, Enumerable.Repeat("shuriken", 12), 0, new[] { Enemies.MossGoblinSmall, Enemies.MossGoblin });
            m.BeginTurn();
            m.Place(0, 0);
            foreach (var a in m.Commit()) m.ApplyAction(a);
            Assert.AreEqual(Enemies.MossGoblinSmall.MaxHp - 3, m.Foes[0].Hp);
            Assert.AreEqual(Enemies.MossGoblin.MaxHp - 3, m.Foes[1].Hp);
        }

        [Test]
        public void SmokeBomb_FirstAttackMisses_ThenWeaker()
        {
            var m = new BattleModel(6, null, Enumerable.Repeat("smoke_bomb", 12), 0, new[] { Enemies.MossGoblin, Enemies.MossGoblin }) { ForcedTarget = 2 };
            m.BeginTurn();
            m.Place(0, 0);
            foreach (var a in m.Commit()) m.ApplyAction(a);
            int hp = m.HeroHp;
            var r1 = m.EnemyAttack();
            Assert.IsTrue(r1.Missed);
            Assert.AreEqual(hp, m.HeroHp);
            var r2 = m.EnemyAttack();
            Assert.IsFalse(r2.Missed);
            Assert.LessOrEqual(r2.RawDamage, Enemies.MossGoblin.AtkMax - 3);
        }

        [Test]
        public void Caltrops_HurtsTheAttacker_Vulnerable_AddsDamage()
        {
            var m = new BattleModel(7, null, Enumerable.Repeat("caltrops", 12)) { ForcedTarget = 1 };
            m.BeginTurn();
            m.Place(0, 1);
            foreach (var a in m.Commit()) m.ApplyAction(a);
            var r = m.EnemyAttack();
            Assert.AreEqual(6, r.Thorns);
            Assert.AreEqual(Enemies.MossGoblin.MaxHp - 6, m.Foes[0].Hp);

            var v = new BattleModel(7, null, Enumerable.Repeat("overcharge", 12)) { ForcedTarget = 1 };
            v.BeginTurn();
            v.Place(0, 0);
            foreach (var a in v.Commit()) v.ApplyAction(a);
            Assert.AreEqual(Stats.OverchargeVulnerable, v.TurnVulnerable);
            var rv = v.EnemyAttack();
            Assert.AreEqual(rv.RawDamage + Stats.OverchargeVulnerable, rv.Taken); // 무방비 +3
        }

        [Test]
        public void ChainBind_FromVanguard_MakesFoeAimAtSlotTwo()
        {
            var m = new BattleModel(8, null, Enumerable.Repeat("chain_bind", 12)) { ForcedTarget = 0 };
            m.BeginTurn();
            Assert.AreEqual(0, m.Foes[0].TargetSlot);
            m.Place(0, 0);
            foreach (var a in m.Commit()) m.ApplyAction(a);
            Assert.AreEqual(1, m.Foes[0].TargetSlot);
            Assert.IsTrue(m.Bound);
        }

        [Test]
        public void Resolve_StacksAttackPowerForTheBattle()
        {
            var m = new BattleModel(9, null, Enumerable.Repeat("resolve", 6).Concat(Enumerable.Repeat("slash", 6)));
            m.BeginTurn();
            var p = m.PreviewFor(new[] { "resolve", "slash", null });
            Assert.AreEqual(6 + 1, p[1].DamagePerHit);                 // 오른쪽 칸부터 +1
            m.ApplyExtras(p[0]);
            Assert.AreEqual(1, m.BattleAtk);
            Assert.AreEqual(6 + 2 + 1, m.PreviewFor(new[] { "slash", null, null })[0].DamagePerHit); // 다음부터 늘 +1
        }

        [Test]
        public void OfferCards_ThreeTrees_DominantFirst()
        {
            var s = new GameState();
            Tower.Begin(s, 12);
            s.Run.Cards.AddRange(new[] { "arcane_slash", "arcane_slash", "arcane_slash", "arcane_slash", "arcane_slash" });
            for (int k = 0; k < 20; k++)
            {
                var o = Tower.OfferCards(s, s.Run.Rng, 5);
                Assert.AreEqual(3, o.Count);
                Assert.AreEqual(CardTree.Arcane, o[0].Tree);
                Assert.AreEqual(3, o.Select(c => c.Tree).Distinct().Count());
                Assert.IsTrue(o.All(c => c.Tree != CardTree.Common));
            }
        }

        [Test]
        public void EveryCard_HasTextAndTree_AllTiersExist()
        {
            Assert.AreEqual(32, Cards.All.Length);
            foreach (var c in Cards.All) Assert.IsFalse(string.IsNullOrEmpty(CardText.Get(c).Line1), c.Id);
            for (int r = 0; r < 4; r++)
                foreach (var t in new[] { CardTree.Warrior, CardTree.Arcane, CardTree.Chain })
                    Assert.IsTrue(Cards.All.Any(c => c.Tree == t && c.Rarity == r), $"{t} 등급 {r}");
        }
    }
}
