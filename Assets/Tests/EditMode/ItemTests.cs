using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>가방·장비(UI_SPEC 16절, Docs/ITEM_STATS_DRAFT.md).</summary>
    public class ItemTests
    {
        [Test]
        public void FieldHeal_BlockedWhenFull_ThenHeals()
        {
            var s = new GameState();
            s.GrantItem("use_salve", 2);
            Assert.AreEqual("HP가 가득해요", s.FieldBlock("use_salve"));
            s.Hp = 25;
            Assert.IsNotNull(s.UseInField("use_salve"));
            Assert.AreEqual(35, s.Hp);
            Assert.AreEqual(1, s.ItemCount("use_salve"));
        }

        [Test]
        public void BattleOnlyItem_CannotUseInField()
        {
            var s = new GameState();
            s.GrantItem("use_vine_stone");
            Assert.AreEqual("전투에서만 쓸 수 있어요", s.FieldBlock("use_vine_stone"));
        }

        [Test]
        public void Pending_SameKindOnce_AppliedAtBattleStart()
        {
            var s = new GameState();
            s.GrantItem("use_whetstone", 2);
            s.GrantItem("use_lunchbox");
            s.Hp = 10;
            Assert.IsNotNull(s.UseInField("use_whetstone"));
            Assert.AreEqual("이미 대기 중이에요", s.FieldBlock("use_whetstone"));
            Assert.IsNotNull(s.UseInField("use_lunchbox"));
            Assert.Contains("use_lunchbox", s.BagOrder); // 0개여도 대기 중이면 줄이 남음

            var m = new BattleModel(1, null, null, s.Hp);
            s.StartBattle(m);
            Assert.AreEqual(m.HeroMaxHp, m.HeroHp);
            Assert.AreEqual(4, m.Whet);
            Assert.AreEqual(0, s.Pending.Count);
            Assert.IsFalse(s.BagOrder.Contains("use_lunchbox"));
        }

        [Test]
        public void Whet_AddsToFirstAttackOnly_ThenClears()
        {
            var m = new BattleModel(1);
            m.Whet = 4;
            m.BeginTurn();
            m.Hand.Clear(); m.Hand.AddRange(new[] { "slash", "slash" });
            m.Place(0, 1); m.Place(0, 2);
            var p = m.Preview();
            Assert.AreEqual(10, p[0].DamagePerHit);        // 2칸: 6 + 4
            Assert.AreEqual((int)(6 * 1.5f), p[1].DamagePerHit); // 3칸: 숫돌 없음
            m.Commit();
            Assert.AreEqual(0, m.Whet);
        }

        [Test]
        public void BattleItem_OncePerTurn_UnlocksNextTurn()
        {
            var m = new BattleModel(1, null, null, 20);
            var salve = Items.Use("use_salve");
            m.BeginTurn();
            Assert.AreEqual(10, m.UseItem(salve));
            Assert.AreEqual(30, m.HeroHp);
            Assert.AreEqual("이번 턴에 이미 하나 썼어요", m.ItemBlock(salve));
            m.Commit(); m.EndTurn(); m.BeginTurn();
            Assert.IsNull(m.ItemBlock(salve));
        }

        [Test]
        public void ThrowStone_DamagesChosenFoe()
        {
            var m = new BattleModel(1, null, null, 0, new[] { Enemies.MossGoblinSmall, Enemies.MossGoblinSmall });
            m.BeginTurn();
            Assert.AreEqual(5, m.UseItem(Items.Use("use_vine_stone"), 1));
            Assert.AreEqual(Enemies.MossGoblinSmall.MaxHp - 5, m.Foes[1].Hp);
        }

        [Test]
        public void Equip_WeaponCoatSwap_AccRules()
        {
            var s = new GameState();
            s.GrantEquip("eq_acc_gear"); s.GrantEquip("eq_acc_gear"); s.GrantEquip("eq_acc_wrist"); s.GrantEquip("eq_acc_stamp");
            Assert.IsTrue(s.Equip("eq_acc_gear"));
            Assert.AreEqual("같은 장신구는 하나만 낄 수 있어요", s.EquipBlock("eq_acc_gear"));
            Assert.IsTrue(s.Equip("eq_acc_wrist"));
            Assert.AreEqual("바꿀 장신구 칸을 고르세요", s.EquipBlock("eq_acc_stamp"));
            Assert.IsTrue(s.Equip("eq_acc_stamp", 0));
            Assert.AreEqual("eq_acc_stamp", s.Acc[0]);
            Assert.IsTrue(s.UnequipAcc(1));
            Assert.IsNull(s.Acc[1]);
        }

        [Test]
        public void OrdinCoat_MaxHpFollows_MinOne()
        {
            var s = new GameState();
            s.GrantEquip("eq_coat_ordin");
            s.Hp = 30;
            Assert.IsTrue(s.Equip("eq_coat_ordin"));
            Assert.AreEqual(50, s.MaxHp);
            Assert.AreEqual(40, s.Hp);
            s.Hp = 5;
            Assert.IsTrue(s.Equip(Items.CoatStart));
            Assert.AreEqual(1, s.Hp);

            // 전투로 넘길 때 50이 40으로 잘리지 않음
            s.Equip("eq_coat_ordin"); s.Hp = 48;
            var m = new BattleModel(1, null, null, s.Hp);
            s.StartBattle(m);
            Assert.AreEqual(50, m.HeroMaxHp);
            Assert.AreEqual(48, m.HeroHp);
        }

        [Test]
        public void Gear_AppliesInBattle()
        {
            var g = new HeroGear();
            g.Add(Items.Equip("eq_sword_rust")); g.Add(Items.Equip("eq_coat_wool"));
            g.Add(Items.Equip("eq_acc_wrist")); g.Add(Items.Equip("eq_acc_chain_ring"));
            var p = BattleModel.ComputePlan(new[] { "chain_thrust", "guard", null }, g, 0);
            Assert.AreEqual(4 + 2 + 2 + 1, p[0].DamagePerHit); // 기본 4 + 선제 2 + 무기 2 + 고리 1
            Assert.AreEqual(5 + 2, p[1].Block);
            Assert.AreEqual(1, g.Taken(1));
            Assert.AreEqual(6, g.Taken(7));
            Assert.AreEqual(2.7f, g.ClashLimit(3f), 1e-4f);
            var fast = new HeroGear { ClashTime = -5f };
            Assert.AreEqual(HeroGear.ClashMin, fast.ClashLimit(3f), 1e-4f);
        }

        [Test]
        public void StampCharm_SilverPlus20RoundUp()
        {
            var g = new HeroGear(); g.Add(Items.Equip("eq_acc_stamp"));
            Assert.AreEqual(12, g.Silver(10));
            Assert.AreEqual(9, g.Silver(7)); // 8.4 → 9
        }

        [Test]
        public void SaveRoundTrip_KeepsBagEquipPending()
        {
            var s = new GameState();
            s.GrantItem("use_salve", 3); s.GrantItem("use_whetstone");
            s.UseInField("use_whetstone");
            s.GrantEquip("eq_coat_ordin"); s.GrantEquip("eq_acc_gear");
            s.Equip("eq_coat_ordin"); s.Equip("eq_acc_gear", 1);
            s.Hp = 45;
            var r = GameState.FromData(s.ToData());
            Assert.AreEqual(3, r.ItemCount("use_salve"));
            Assert.IsTrue(r.Pending.Contains("use_whetstone"));
            Assert.AreEqual("eq_coat_ordin", r.Coat);
            Assert.AreEqual("eq_acc_gear", r.Acc[1]);
            Assert.AreEqual(50, r.MaxHp);
            Assert.AreEqual(45, r.Hp);
        }
    }
}
