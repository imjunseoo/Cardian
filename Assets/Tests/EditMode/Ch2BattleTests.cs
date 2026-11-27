using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>2장 전투 규칙(06 5·6·15절): 투석 · 튕겨내기 · 돌 묶음 · 녹슨 이빨 · 서 있는 놈 · 톱니쥐.</summary>
    public class Ch2BattleTests
    {
        static BattleModel Make(params EnemyDef[] foes) => new BattleModel(7, null, null, 40, foes);

        static void PlaceParry(BattleModel m, int slot)
        {
            m.Hand.Clear(); m.Hand.Add("parry");
            Assert.IsTrue(m.Place(0, slot));
        }

        static void PressAll(Clash c, bool[] okPerGroup = null)
        {
            int keysPer = c.GroupStart != null ? Stats.StoneKeys : c.Keys.Length;
            while (c.State == ClashState.Running)
            {
                int g = c.GroupOf(c.Index);
                bool ok = okPerGroup == null || okPerGroup[g];
                char k = c.Keys[c.Index];
                c.Press(ok ? k : (k == 'W' ? 'A' : 'W'));
            }
        }

        [Test]
        public void Sling_AlwaysSlot1_AndActsFirst()
        {
            var m = Make(Enemies.MossGoblin, Enemies.SlingGoblin);
            m.BeginTurn();
            Assert.AreEqual(0, m.Foes[1].TargetSlot);
            m.Commit();
            Assert.AreEqual(1, m.NextAttacker); // 투석이 뒤에 있어도 먼저
        }

        [Test]
        public void ChainThrust_PullsSling_Plus2()
        {
            var m = Make(Enemies.SlingGoblin);
            m.BeginTurn();
            m.Hand.Clear(); m.Hand.Add("chain_thrust");
            m.Place(0, 1);
            var p = m.Preview();
            Assert.AreEqual(4 + Stats.ChainPullFlat, p[0].DamagePerHit);
        }

        [Test]
        public void SlingParried_Success_ReflectsRawDamage()
        {
            var m = Make(Enemies.SlingGoblin);
            m.BeginTurn();
            PlaceParry(m, 0);
            m.Commit();
            var r = m.EnemyAttack();
            Assert.IsTrue(r.Parried);
            Assert.AreEqual(1, r.Stones.Count);
            Assert.AreEqual(Stats.StoneKeys, m.Clash.Keys.Length);
            Assert.AreEqual(Stats.StoneTime, m.Clash.TimeLimit, 1e-4f);
            PressAll(m.Clash);
            int hp = m.HeroHp;
            m.FinishClash();
            Assert.AreEqual(hp, m.HeroHp);
            Assert.AreEqual(Enemies.SlingGoblin.MaxHp - r.Stones[0].Raw, m.Foes[0].Hp);
        }

        [Test]
        public void Volley_TwoStones_WrongOneOnlyHits_RestContinues()
        {
            var m = Make(Enemies.SlingGoblin, Enemies.SlingGoblin);
            m.BeginTurn();
            PlaceParry(m, 0);
            m.Commit();
            var r = m.EnemyAttack();
            Assert.AreEqual(2, r.Stones.Count);
            Assert.AreEqual(6, m.Clash.Keys.Length);
            Assert.AreEqual(4f, m.Clash.TimeLimit, 1e-4f);
            PressAll(m.Clash, new[] { false, true }); // 첫 돌 놓침, 둘째는 성공
            Assert.IsFalse(m.Clash.GroupOk[0]);
            Assert.IsTrue(m.Clash.GroupOk[1]);
            m.FinishClash();
            Assert.AreEqual(40 - r.Stones[0].Raw, m.HeroHp);
            Assert.AreEqual(Enemies.SlingGoblin.MaxHp, m.Foes[r.Stones[0].Foe].Hp);
            Assert.AreEqual(Enemies.SlingGoblin.MaxHp - r.Stones[1].Raw, m.Foes[r.Stones[1].Foe].Hp);
            Assert.AreEqual(-1, m.NextAttacker); // 둘 다 던졌으니 남은 공격 없음
        }

        [Test]
        public void Volley_Timeout_FailsRemainingGroups()
        {
            var c = Clash.Stones(new Rng(1), 2, 3, 4f);
            c.Press(c.Keys[0]); c.Press(c.Keys[1]); c.Press(c.Keys[2]);
            c.Tick(5f);
            Assert.IsTrue(c.GroupOk[0]);
            Assert.IsFalse(c.GroupOk[1]);
            Assert.AreEqual(ClashState.Failed, c.State);
            Assert.IsTrue(c.AnyOk);
        }

        [Test]
        public void Boss_Pattern_123_Wind_Bite_Then_23WindBite()
        {
            var m = Make(Enemies.RustTooth);
            var want = new[] { "0", "1", "2", "W", "B", "1", "2", "W", "B" };
            for (int t = 0; t < want.Length; t++)
            {
                m.BeginTurn();
                var f = m.Foes[0];
                string got = f.Move == FoeMove.Wind ? "W" : f.Move == FoeMove.Bite ? "B" : f.TargetSlot.ToString();
                Assert.AreEqual(want[t], got, "turn " + (t + 1));
                if (f.Move == FoeMove.Bite) Assert.AreEqual(0, f.TargetSlot);
                m.Commit(); while (m.EnemyAttack() != null) { } m.EndTurn();
                m.HeroHp = 40;
            }
        }

        [Test]
        public void Boss_BiteParried_FiveKeys_JamsNextTurn()
        {
            var m = Make(Enemies.RustTooth);
            for (int t = 0; t < 4; t++) { m.BeginTurn(); m.Commit(); while (m.EnemyAttack() != null) { } m.EndTurn(); m.HeroHp = 40; }
            m.BeginTurn();
            Assert.AreEqual(FoeMove.Bite, m.Foes[0].Move);
            PlaceParry(m, 0);
            m.Commit();
            var r = m.EnemyAttack();
            Assert.IsTrue(r.Bite && r.Parried);
            Assert.AreEqual(5, m.Clash.Keys.Length);
            PressAll(m.Clash);
            m.FinishClash();
            m.EndTurn();
            m.BeginTurn();
            Assert.AreEqual(FoeMove.Jammed, m.Foes[0].Move);
            Assert.AreEqual(-1, m.Foes[0].TargetSlot);
            m.EndTurn(); m.BeginTurn();
            Assert.AreEqual(1, m.Foes[0].TargetSlot); // 멈춘 뒤 순서는 이어서(2칸)
        }

        [Test]
        public void Boss_BiteUnparried_DoubleDamage()
        {
            var m = Make(Enemies.RustTooth);
            for (int t = 0; t < 4; t++) { m.BeginTurn(); m.Commit(); while (m.EnemyAttack() != null) { } m.EndTurn(); m.HeroHp = 40; }
            m.BeginTurn(); m.Commit();
            var r = m.EnemyAttack();
            Assert.IsTrue(r.Bite);
            Assert.GreaterOrEqual(r.RawDamage, Enemies.RustTooth.AtkMin * 2);
        }

        [Test]
        public void Boss_HalfHp_HowlsOnce_SummonsTwoSlings_Max3()
        {
            var m = Make(Enemies.RustTooth, Enemies.MossGoblin);
            m.BeginTurn(); m.Commit(); while (m.EnemyAttack() != null) { } m.EndTurn(); m.HeroHp = 40;
            m.Foes[0].Hp = Enemies.RustTooth.MaxHp / 2 - 1;
            m.BeginTurn();
            Assert.AreEqual(FoeMove.Howl, m.Foes[0].Move);
            Assert.AreEqual(1, m.Joined.Count); // 보스 + 고블린 + 1 = 3마리까지
            Assert.AreEqual(3, m.AliveCount);
            Assert.IsTrue(m.Foes[m.Joined[0]].Def.Ranged);
            Assert.AreEqual(-1, m.Foes[m.Joined[0]].TargetSlot); // 들어온 턴엔 안 침
            m.Commit(); while (m.EnemyAttack() != null) { } m.EndTurn(); m.HeroHp = 40;
            m.BeginTurn();
            Assert.AreNotEqual(FoeMove.Howl, m.Foes[0].Move); // 한 번만
            Assert.AreEqual(1, m.Foes[0].TargetSlot); // 울음 턴은 순서를 안 셈 → 2칸
        }

        [Test]
        public void Stander_IdleFirstTurn_ThenRepeatHit()
        {
            var m = Make(Enemies.Stander);
            m.BeginTurn();
            Assert.AreEqual(FoeMove.Idle, m.Foes[0].Move);
            m.Hand.Clear(); m.Hand.Add("slash"); m.Place(0, 2);
            var plan = m.Commit();
            Assert.IsNull(m.EnemyAttack());
            m.EndTurn(); m.BeginTurn();
            Assert.AreEqual(2, m.Foes[0].TargetSlot);
        }

        [Test]
        public void GearRats_NoHabit_Random()
        {
            var m = Make(Enemies.GearRat, Enemies.GearRat, Enemies.GearRat);
            m.BeginTurn();
            foreach (var f in m.Foes) Assert.That(f.TargetSlot, Is.InRange(0, 2));
        }
    }
}
