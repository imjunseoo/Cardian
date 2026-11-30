using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>여러 마리 싸움(GDD 4-1절): 지목 · 차례 공격 · 적마다 다른 칸 · 무리 보상.</summary>
    public class GroupBattleTests
    {
        static readonly EnemyDef[] Trio = { Enemies.MossGoblinSmall, Enemies.MossGoblinBig, Enemies.MossGoblinSmall };

        static BattleModel Group(int seed, string card, params EnemyDef[] foes) =>
            new BattleModel(seed, null, Enumerable.Repeat(card, 12), 0, foes);

        [Test]
        public void SingleFoe_BehavesAsBefore()
        {
            var a = new BattleModel(11, Enemies.MossGoblin);
            var b = new BattleModel(11, null, null, 0, new[] { Enemies.MossGoblin });
            a.BeginTurn(); b.BeginTurn();
            Assert.AreEqual(a.TargetSlot, b.TargetSlot);
            CollectionAssert.AreEqual(a.Hand, b.Hand);
            Assert.AreEqual(1, b.Foes.Count);
        }

        [Test]
        public void Focus_ChoosesWhoGetsHit_AndMovesOnWhenItFalls()
        {
            var m = Group(3, "slash", Trio);
            m.BeginTurn();
            Assert.AreEqual(0, m.Focus);
            Assert.IsTrue(m.SetFocus(2));
            Assert.IsFalse(m.SetFocus(2), "같은 적을 다시 고르면 바뀐 게 없다");
            Assert.IsFalse(m.SetFocus(5));
            m.Place(0, 0); m.Place(0, 1); m.Place(0, 2);
            var plan = m.Commit();
            Assert.IsFalse(m.SetFocus(0), "배치가 끝나면 못 바꾼다");
            m.ApplyAction(plan[0]);                       // 선제 6+2 = 8
            Assert.AreEqual(Enemies.MossGoblinSmall.MaxHp - 8, m.Foes[2].Hp);
            Assert.AreEqual(Enemies.MossGoblinSmall.MaxHp, m.Foes[0].Hp);
            m.ApplyAction(plan[1]);                       // 6 → 남은 HP 0
            Assert.IsFalse(m.Foes[2].Alive);
            Assert.AreEqual(0, m.Focus, "쓰러지면 살아 있는 가장 앞의 적으로");
            Assert.AreEqual(Phase.PlayerAttack, m.Phase);
            m.ApplyAction(plan[2]);                       // 마무리 9 → 첫째 적
            Assert.AreEqual(Enemies.MossGoblinSmall.MaxHp - 9, m.Foes[0].Hp);
            Assert.AreEqual(2, m.Foes[0].LastHitSlot, "맞은 적이 그 칸을 기억한다");
        }

        [Test]
        public void EveryLivingFoe_AttacksOnce_InOrder()
        {
            var m = Group(5, "guard", Trio);
            m.BeginTurn();
            m.Commit();
            int hp = m.HeroHp;
            var r1 = m.EnemyAttack(); var r2 = m.EnemyAttack(); var r3 = m.EnemyAttack();
            Assert.AreEqual(0, r1.Foe); Assert.AreEqual(1, r2.Foe); Assert.AreEqual(2, r3.Foe);
            Assert.IsNull(m.EnemyAttack(), "한 턴에 한 번씩만");
            Assert.AreEqual(hp - r1.Taken - r2.Taken - r3.Taken, m.HeroHp);
            Assert.That(r2.RawDamage, Is.InRange(Enemies.MossGoblinBig.AtkMin, Enemies.MossGoblinBig.AtkMax));
            m.EndTurn(); m.BeginTurn();
            Assert.AreEqual(-1, m.Acting);
            Assert.AreEqual(0, m.NextAttacker);
        }

        [Test]
        public void Block_IsUsedUpAcrossTheTurn()
        {
            // 방어도(사용자 11-30): 그 턴 동안 남고, 막은 만큼 깎인다
            var m = Group(5, "guard", Enemies.MossGoblinSmall, Enemies.MossGoblinSmall);
            m.BeginTurn();
            m.Place(0, 0);
            foreach (var a in m.Commit()) m.ApplyAction(a);
            Assert.AreEqual(5, m.Block);
            var r1 = m.EnemyAttack(); var r2 = m.EnemyAttack();
            Assert.AreEqual(System.Math.Min(5, r1.RawDamage), r1.Blocked);
            Assert.AreEqual(System.Math.Min(5 - r1.Blocked, r2.RawDamage), r2.Blocked);
            Assert.AreEqual(5 - r1.Blocked - r2.Blocked, m.Block);
            m.EndTurn(); m.BeginTurn();
            Assert.AreEqual(0, m.Block); // 다음 턴엔 사라짐
        }

        [Test]
        public void Counter_HitsTheAttacker_NotTheFocus()
        {
            var m = Group(5, "parry", Enemies.MossGoblinSmall, Enemies.MossGoblin);
            m.ForcedTarget = 1;
            m.BeginTurn();
            m.Place(0, 1);
            m.Commit();
            m.EnemyAttack();                               // 첫째(작은 놈)가 2칸을 노림 → 경합
            Assert.AreEqual(Phase.ParryClash, m.Phase);
            foreach (char k in m.Clash.Keys) m.Clash.Press(k);
            int dmg = m.FinishClash();
            Assert.Greater(dmg, 0);
            Assert.IsFalse(m.Foes[0].Alive, "반격은 공격한 적이 맞는다(작은 놈 HP 14 < 반격 14 이상)");
            Assert.AreEqual(Enemies.MossGoblin.MaxHp, m.Foes[1].Hp);
            Assert.AreEqual(Phase.Counter, m.Phase, "남은 적이 있으면 싸움은 이어진다");
            var r2 = m.EnemyAttack();                      // 둘째도 같은 칸 → 또 경합(패링은 턴 내내)
            Assert.AreEqual(1, r2.Foe);
            Assert.IsTrue(r2.Parried);
        }

        [Test]
        public void Victory_OnlyWhenAllFall()
        {
            var m = Group(2, "slash", Enemies.MossGoblinSmall, Enemies.MossGoblinSmall);
            m.BeginTurn();
            m.HitEnemy(99);
            Assert.AreEqual(Phase.Plan, m.Phase);
            Assert.AreEqual(1, m.Focus);
            Assert.AreEqual(1, m.AliveCount);
            m.HitEnemy(99);
            Assert.AreEqual(Phase.Victory, m.Phase);
        }

        [Test]
        public void GroupWin_AddsSilverPerFoe_AndCountsQuestOnce()
        {
            var s = new GameState();
            s.Quest.Accept();
            var r = s.Win(Encounters.Sight3.Foes, 30, new Rng(4), "foe:ch1_sight_3", true);
            int min = Trio.Sum(e => e.SilverMin), max = Trio.Sum(e => e.SilverMax);
            Assert.That(r.Silver, Is.InRange(min, max));
            Assert.AreEqual(1, s.Quest.Count);
            Assert.AreEqual(1, r.BlankCards);
            Assert.IsTrue(s.Has("foe:ch1_sight_3"));
            var lone = s.Win(Encounters.Lone.Foes, 30, new Rng(4), "x", false);
            Assert.AreEqual(1, s.Quest.Count, "외톨이 고블린은 의뢰에 안 든다");
            Assert.AreEqual(0, lone.BlankCards);
            Assert.Greater(lone.Silver, 0);
        }

        [Test]
        public void Sightings_OpenOneAfterAnother()
        {
            var s = new GameState();
            Assert.IsFalse(Ch1.SightOpen(1, s), "수락 전에는 없다");
            s.Quest.Accept();
            Assert.IsTrue(Ch1.SightOpen(1, s));
            Assert.IsFalse(Ch1.SightOpen(2, s));
            Assert.AreEqual("ch1_goal_1", Ch1.GoalLine(s));
            s.Win(Encounters.Sight1.Foes, 40, new Rng(1), null, true);
            Assert.IsFalse(Ch1.SightOpen(1, s));
            Assert.IsTrue(Ch1.SightOpen(2, s));
            s.Win(Encounters.Sight2.Foes, 40, new Rng(1), null, true);
            s.Win(Encounters.Sight3.Foes, 40, new Rng(1), null, true);
            Assert.AreEqual(QuestStage.Done, s.Quest.Stage);
            Assert.IsNull(Ch1.GoalLine(s));
            Assert.IsFalse(Ch1.SightOpen(3, s));
        }
        [Test]
        public void Tips_ShowOnce_AtTheirMoment()
        {
            var s = new GameState();
            Assert.AreEqual(0, Ch1.BattleTips("ch1_sight_1", "plan", 3, s).Count);
            CollectionAssert.AreEqual(new[] { "tut_b1_plan_*" }, Ch1.BattleTips("ch1_sight_1", "plan", 1, s));
            Assert.AreEqual(0, Ch1.BattleTips("ch1_sight_1", "plan", 1, s).Count, "한 번 본 안내는 다시 안 뜬다");
            Assert.AreEqual("ch1_battle_hint", Ch1.BattleTips("ch1_sight_1", "plan", 2, s)[0]);
            Assert.AreEqual("tut_clash_*", Ch1.BattleTips("lone_goblin", "clash", 4, s)[0], "경합 안내는 어느 싸움에서든 처음 한 번");
            Assert.AreEqual(0, Ch1.BattleTips("ch1_sight_2", "clash", 1, s).Count);
            Assert.AreEqual(1, Ch1.BattleTips("ch1_sight_2", "plan", 1, s).Count);
            foreach (var t in Ch1.Tips) Assert.IsNotNull(Provisional.Get(t.Lines[0].Replace("*", "1")), t.Lines[0]);
        }
    }
}
