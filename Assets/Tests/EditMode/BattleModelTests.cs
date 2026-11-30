using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    public class BattleModelTests
    {
        [Test]
        public void MossGoblin_TargetsTheSlotThatHitItLast()
        {
            var m = new BattleModel(7, Enemies.MossGoblin, new[] { "slash", "slash", "slash", "slash", "slash", "slash", "guard", "guard", "guard", "guard", "guard", "guard" });
            m.BeginTurn();
            Assert.AreEqual(-1, m.LastAttackSlot);
            int slash = m.Hand.IndexOf("slash");
            Assert.IsTrue(m.Place(slash, 1));          // 2번 칸에서만 공격
            m.Commit();
            Assert.AreEqual(1, m.LastAttackSlot);
            m.EnemyAttack();
            m.EndTurn();
            m.BeginTurn();
            Assert.AreEqual(1, m.TargetSlot);          // 다음 턴: 맞았던 칸을 다시 노린다

            // 공격하지 않은 턴 뒤에는 그대로(마지막으로 맞은 칸)
            m.Commit(); m.EnemyAttack(); m.EndTurn(); m.BeginTurn();
            Assert.AreEqual(1, m.TargetSlot);
        }

        [Test]
        public void EnemyWithoutHabit_KeepsRandomTarget_AndForcedTargetWins()
        {
            var plain = new EnemyDef("dummy", "허수아비", 30, 1, 1);
            var m = new BattleModel(7, plain) { ForcedTarget = 2 };
            m.BeginTurn();
            Assert.AreEqual(2, m.TargetSlot);
            var g = new BattleModel(7, Enemies.MossGoblin) { ForcedTarget = 0 };
            g.BeginTurn();
            int idx = g.Hand.FindIndex(id => Cards.Get(id).Kind == CardKind.Attack);
            g.Place(idx, 2); g.Commit(); g.EnemyAttack(); g.EndTurn(); g.BeginTurn();
            Assert.AreEqual(0, g.TargetSlot);          // 강제 지정(디버그)이 버릇보다 먼저
        }

        static BattleModel Model(int target = 0)
        {
            var m = new BattleModel(1) { ForcedTarget = target };
            m.BeginTurn();
            return m;
        }

        static SlotAction At(string a, string b, string c, int slot) =>
            BattleModel.ComputePlan(new[] { a, b, c }).First(x => x.Slot == slot);

        [Test]
        public void StarterDeck_DrawsHandOfSix()
        {
            var m = Model();
            Assert.AreEqual(12, Cards.StarterDeck().Count);
            Assert.AreEqual(Stats.HandSize, m.Hand.Count);
            Assert.AreEqual(6, m.DrawPile.Count);
            Assert.AreEqual(Phase.Plan, m.Phase);
        }

        [Test]
        public void SlotPersonality_VanguardAndFinisher()
        {
            Assert.AreEqual(8, At("slash", null, null, 0).DamagePerHit);  // 6 + 선제 2
            Assert.AreEqual(6, At(null, "slash", null, 1).DamagePerHit);  // 연계 칸은 공격 보너스 없음
            Assert.AreEqual(9, At(null, null, "slash", 2).DamagePerHit);  // 6 × 1.5
        }

        [Test]
        public void Hone_InLinkSlot_BuffsBothSides()
        {
            Assert.AreEqual(12, At("slash", "hone", "slash", 0).DamagePerHit); // (6+2) × 1.5
            Assert.AreEqual(13, At("slash", "hone", "slash", 2).DamagePerHit); // 6 × 1.5 × 1.5 = 13.5 → 13
            Assert.AreEqual(9, At("hone", "slash", null, 1).DamagePerHit);     // 1칸 강화 → 오른쪽만
        }

        [Test]
        public void CardSlotBonuses()
        {
            var chain = At("chain_thrust", null, null, 0);
            Assert.AreEqual(2, chain.Hits);
            Assert.AreEqual(6, chain.DamagePerHit);
            Assert.AreEqual(13, At(null, null, "arcane_slash", 2).DamagePerHit); // (5+4) × 1.5
            Assert.AreEqual(11, At("rune", "slash", null, 1).DamagePerHit);      // 6 + 룬 3 + 룬 전체 2
            Assert.AreEqual(8, At(null, null, "guard", 2).Block);
            Assert.AreEqual(5, At("guard", null, null, 0).Block);
            Assert.AreEqual(10, At(null, "potion", null, 1).Heal);  // 최대 HP 40의 25%(사용자 11-30 % 회복)
            Assert.AreEqual(6, At("potion", null, null, 0).Heal);   // 15% = 6
        }

        [Test]
        public void Place_SwapsOccupantBackToHand_AndUnplace()
        {
            var m = Model();
            string first = m.Hand[0], second = m.Hand[1];
            Assert.IsTrue(m.Place(0, 1));
            Assert.AreEqual(first, m.Slots[1]);
            Assert.AreEqual(5, m.Hand.Count);
            Assert.IsTrue(m.Place(0, 1)); // second가 들어가고 first가 손패로
            Assert.AreEqual(second, m.Slots[1]);
            Assert.Contains(first, m.Hand);
            Assert.IsTrue(m.Unplace(1));
            Assert.AreEqual(6, m.Hand.Count);
            Assert.IsNull(m.Slots[1]);
        }

        [Test]
        public void EnemyHit_AppliesBlock()
        {
            var m = new BattleModel(3, null, Enumerable.Repeat("guard", 12)) { ForcedTarget = 1 };
            m.BeginTurn();
            m.Place(0, 2);
            foreach (var a in m.Commit()) m.ApplyAction(a);
            Assert.AreEqual(8, m.Block);
            var r = m.EnemyAttack();
            Assert.IsFalse(r.Parried);
            Assert.LessOrEqual(r.Taken, 1); // 공격 7~9, 방어 8 → 최대 1
            Assert.AreEqual(r.RawDamage - r.Blocked, r.Taken);
            Assert.AreEqual(Phase.Hurt, m.Phase);
        }

        [Test]
        public void ParryOnTarget_StartsClash_SuccessCounters()
        {
            var m = new BattleModel(5, null, Enumerable.Repeat("parry", 12)) { ForcedTarget = 2 };
            m.BeginTurn();
            m.Place(0, 2);
            m.Commit();
            var r = m.EnemyAttack();
            Assert.IsTrue(r.Parried);
            Assert.AreEqual(Phase.ParryClash, m.Phase);
            var c = m.Clash;
            Assert.That(c.Keys.Length, Is.InRange(Stats.ClashMinKeys, Stats.ClashMaxKeys));
            c.Tick(c.TimeLimit * 0.6f); // 시간을 반 넘게 써서 보통 성공(완벽 패링 아님)
            foreach (var k in c.Keys) Assert.IsTrue(c.Press(k));
            Assert.AreEqual(ClashState.Success, c.State);
            int hp = m.EnemyHp;
            int dmg = m.FinishClash();
            Assert.AreEqual(Stats.CounterDamage(c.Keys.Length), dmg);
            Assert.AreEqual(hp - dmg, m.EnemyHp);
            Assert.AreEqual(Stats.HeroMaxHp, m.HeroHp);
        }

        [Test]
        public void ParryOnWrongSlot_TakesDamage()
        {
            var m = new BattleModel(5, null, Enumerable.Repeat("parry", 12)) { ForcedTarget = 0 };
            m.BeginTurn();
            m.Place(0, 2);
            m.Commit();
            var r = m.EnemyAttack();
            Assert.IsFalse(r.Parried);
            Assert.AreEqual(Stats.HeroMaxHp - r.Taken, m.HeroHp);
        }

        [Test]
        public void Clash_WrongKeyOrTimeout_Fails()
        {
            var c = new Clash(new[] { 'W', 'A', 'S', 'D' }, 3f);
            Assert.IsTrue(c.Press('w'));
            Assert.IsFalse(c.Press('D'));
            Assert.AreEqual(ClashState.Failed, c.State);

            var t = new Clash(new[] { 'W', 'A', 'S', 'D' }, 1f);
            t.Tick(0.6f);
            Assert.AreEqual(ClashState.Running, t.State);
            t.Tick(0.5f);
            Assert.AreEqual(ClashState.Failed, t.State);
        }

        [Test]
        public void Clash_FastFinish_IsPerfect()
        {
            var fast = new Clash(new[] { 'W', 'A', 'S', 'D' }, 3f);
            fast.Tick(1.0f);
            foreach (var k in "WASD") fast.Press(k);
            Assert.IsTrue(fast.Perfect, "시간을 반 넘게 남기고 끝냄");

            var slow = new Clash(new[] { 'W', 'A', 'S', 'D' }, 3f);
            slow.Tick(1.8f);
            foreach (var k in "WASD") slow.Press(k);
            Assert.AreEqual(ClashState.Success, slow.State);
            Assert.IsFalse(slow.Perfect, "반 넘게 써서 성공은 보통");
            Assert.AreEqual(9, (int)System.Math.Ceiling(6 * Stats.PerfectMul), "반격 ×1.5 올림");
        }

        [Test]
        public void ClashFail_HeroTakesHit()
        {
            var m = new BattleModel(5, null, Enumerable.Repeat("parry", 12)) { ForcedTarget = 0 };
            m.BeginTurn();
            m.Place(0, 0);
            m.Commit();
            m.EnemyAttack();
            m.Clash.Press(m.Clash.Keys[0] == 'W' ? 'A' : 'W');
            int taken = m.FinishClash();
            Assert.That(taken, Is.InRange(7, 9));
            Assert.AreEqual(Stats.HeroMaxHp - taken, m.HeroHp);
            Assert.AreEqual(Phase.Hurt, m.Phase);
        }

        [Test]
        public void VictoryAndDefeat()
        {
            var m = Model();
            m.Commit();
            m.HitEnemy(999);
            Assert.AreEqual(Phase.Victory, m.Phase);

            var d = new BattleModel(9, null, Enumerable.Repeat("hone", 12)) { ForcedTarget = 0 };
            d.HeroHp = 1;
            d.BeginTurn();
            d.Commit();
            d.EnemyAttack();
            Assert.AreEqual(Phase.Defeat, d.Phase);
        }

        [Test]
        public void EndTurn_DiscardsSlots_RefillsAndReshuffles()
        {
            var m = Model();
            for (int turn = 0; turn < 6; turn++)
            {
                for (int s = 0; s < 3 && m.Hand.Count > 0; s++) m.Place(0, s);
                m.Commit();
                m.EndTurn();
                m.BeginTurn();
                Assert.AreEqual(Stats.HandSize, m.Hand.Count, $"turn {turn}");
                Assert.AreEqual(12, m.Hand.Count + m.DrawPile.Count + m.Discard.Count);
            }
        }
    }
}
