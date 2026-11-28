using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>3장 전투 규칙(07 6·15절): 문지기 석상 시험 세 칸 · 사슬 걸기 · 흘려받기.</summary>
    public class Ch3BattleTests
    {
        static void WinClash(BattleModel m)
        {
            var c = m.Clash;
            c.Tick(c.TimeLimit * 0.6f);
            foreach (var k in c.Keys) Assert.IsTrue(c.Press(k));
            Assert.AreEqual(ClashState.Success, c.State);
        }

        static BattleModel Statue(params string[] deck) => new BattleModel(11, Enemies.GateStatue, deck.Length > 0 ? deck : Enumerable.Repeat("parry", 12));

        [Test]
        public void Statue_FirstTurnWaits_ThenAlwaysMiddle()
        {
            var m = Statue();
            m.BeginTurn();
            Assert.AreEqual(FoeMove.Idle, m.Cur.Move);
            Assert.AreEqual(-1, m.TargetSlot);
            m.Commit();
            Assert.IsNull(m.EnemyAttack());
            m.EndTurn();
            for (int t = 0; t < 3; t++)
            {
                m.BeginTurn();
                Assert.AreEqual(1, m.TargetSlot);
                m.Commit();
                m.EnemyAttack();
                m.EndTurn();
            }
        }

        [Test]
        public void Statue_AttackCardsBounce()
        {
            var m = Statue(Enumerable.Repeat("slash", 12).ToArray());
            m.BeginTurn();
            m.Place(0, 0); m.Place(0, 1); m.Place(0, 2);
            var plan = m.Commit();
            Assert.IsTrue(plan.All(a => a.DamagePerHit == 0));
            foreach (var a in plan) m.ApplyAction(a);
            Assert.AreEqual(3, m.EnemyHp);
            Assert.IsFalse(m.IsOver);
        }

        [Test]
        public void Statue_ThreeClashWins_KeysGrow_ThenVictory()
        {
            var m = Statue();
            m.BeginTurn(); m.Commit(); m.EndTurn(); // 첫 턴: 기다림
            for (int trial = 0; trial < 3; trial++)
            {
                m.BeginTurn();
                m.Place(0, 1);
                m.Commit();
                var r = m.EnemyAttack();
                Assert.IsTrue(r.Parried);
                Assert.AreEqual(4 + trial, m.Clash.Keys.Length);
                Assert.AreEqual(Stats.TrialTime(4 + trial), m.Clash.TimeLimit, 1e-4);
                WinClash(m);
                Assert.AreEqual(trial + 1, m.FinishClash());
                Assert.AreEqual(trial + 1, m.Cur.Passed);
                if (trial < 2) { Assert.IsFalse(m.IsOver); m.EndTurn(); }
            }
            Assert.AreEqual(Phase.Victory, m.Phase);
        }

        [Test]
        public void Statue_ClashFail_HitsHard_PassedStays()
        {
            var m = Statue();
            m.BeginTurn(); m.Commit(); m.EndTurn();
            m.BeginTurn(); m.Place(0, 1); m.Commit(); m.EnemyAttack(); WinClash(m); m.FinishClash(); m.EndTurn();
            m.BeginTurn(); m.Place(0, 1); m.Commit(); m.EnemyAttack();
            m.Clash.Press(m.Clash.Keys[0] == 'W' ? 'A' : 'W');
            m.FinishClash();
            Assert.That(m.LastEnemyAttack.Taken, Is.InRange(11, 13));
            Assert.AreEqual(1, m.Cur.Passed);
        }

        [Test]
        public void DeftParry_IsParry_OneKeyLess_MinThree()
        {
            var m = Statue(Enumerable.Repeat("deft_parry", 12).ToArray());
            m.BeginTurn(); m.Commit(); m.EndTurn();
            m.BeginTurn(); m.Place(0, 1); m.Commit();
            Assert.IsTrue(m.EnemyAttack().Parried);
            Assert.AreEqual(3, m.Clash.Keys.Length); // 4 − 1
            var g = new BattleModel(5, null, Enumerable.Repeat("deft_parry", 12)) { ForcedTarget = 2 };
            g.BeginTurn(); g.Place(0, 2); g.Commit();
            Assert.IsTrue(g.EnemyAttack().Parried);
            Assert.That(g.Clash.Keys.Length, Is.InRange(Stats.DeftMinKeys, Stats.ClashMaxKeys - 1));
        }

        [Test]
        public void ChainHook_WeakensOnlyTheFoeItHit()
        {
            var m = new BattleModel(9, null, Enumerable.Repeat("chain_hook", 12), group: new[] { Enemies.MossGoblin, Enemies.MossGoblin }) { ForcedTarget = 0 };
            m.BeginTurn();
            m.Place(0, 1);
            var plan = m.Commit();
            Assert.AreEqual(3, plan[0].DamagePerHit);
            m.ApplyAction(plan[0]);
            Assert.AreEqual(Stats.HookWeaken, m.Foes[0].Weak);
            Assert.AreEqual(0, m.Foes[1].Weak);
            var r = m.EnemyAttack();
            Assert.AreEqual(0, r.Foe);
            Assert.AreEqual(Stats.HookWeaken, r.Weakened);
            Assert.That(r.RawDamage, Is.InRange(Enemies.MossGoblin.AtkMin - 3, Enemies.MossGoblin.AtkMax - 3));
            m.EndTurn();
            m.BeginTurn();
            Assert.AreEqual(0, m.Foes[0].Weak); // 이번 턴만
        }
    }
}
