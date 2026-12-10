using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>탑 로그라이크 1단계(Docs/GDD_TOWER.md): 판 시작 · 칸 섞기 · 싸움 세기 · 이벤트 · 계단 · 판 끝 · 저장.</summary>
    public class TowerTests
    {
        static readonly string[] NodesA = { "start", "a1", "a2", "a3", "b1", "b2", "stairs" };

        [Test]
        public void Begin_PlansFloorOne_AndKindsAreMixed()
        {
            var s = new GameState();
            var r = Tower.Begin(s, 42);
            Assert.AreEqual(1, r.Floor);
            Assert.AreEqual(1, s.TowerRuns);
            Assert.That(Tower.Layouts, Does.Contain(r.Layout));
            Tower.AssignKinds(r, NodesA);
            Assert.AreEqual(NodeKind.Start, r.Kinds["start"]);
            Assert.AreEqual(NodeKind.Stairs, r.Kinds["stairs"]);
            Assert.AreEqual(NodeKind.Enemy, r.Kinds["a1"]); // 첫 칸은 적
            foreach (var id in new[] { "a1", "a2", "a3", "b1", "b2" })
            {
                var k = r.Kinds[id];
                Assert.IsTrue(k == NodeKind.Enemy || k == NodeKind.Npc || k == NodeKind.Event || k == NodeKind.Chest || k == NodeKind.Elite || k == NodeKind.Rest || k == NodeKind.Shop, id);
                if (k == NodeKind.Enemy || k == NodeKind.Elite) Assert.IsTrue(r.Fights.ContainsKey(id));
                else if (k == NodeKind.Chest) Assert.AreEqual("tower_chest", r.Content[id]);
                else Assert.IsNotNull(TowerEvents.Get(r.Content[id]));
            }
        }

        [Test]
        public void BossFloors_AreFiveAndTen_TenIsRustTooth()
        {
            var s = new GameState();
            var r = Tower.Begin(s, 3);
            Tower.PlanFloor(s, 5);
            Assert.AreEqual("tower_boss", r.Layout);
            Tower.PlanFloor(s, 10);
            Tower.AssignKinds(r, new[] { "start", "boss", "stairs" });
            Assert.AreEqual(NodeKind.Boss, r.Kinds["boss"]);
            Assert.AreEqual("rusttooth", r.Fights["boss"].Foes[0].Id);
            Assert.Greater(r.Fights["boss"].Foes[0].MaxHp, Enemies.RustTooth.MaxHp);
        }

        [Test]
        public void HigherFloors_HaveTougherFoes_AndNoSilver()
        {
            var s = new GameState();
            var r = Tower.Begin(s, 9);
            var low = Tower.Fight(r, NodeKind.Enemy);
            r.Floor = 9;
            var high = Tower.Fight(r, NodeKind.Enemy);
            Assert.That(low.Foes.Length, Is.EqualTo(1));
            Assert.That(high.Foes.Length, Is.InRange(2, 3));
            var g = Tower.Scale(Enemies.MossGoblin, 1.96f, 2);
            Assert.Greater(g.MaxHp, Enemies.MossGoblin.MaxHp);
            Assert.AreEqual(Enemies.MossGoblin.AtkMin + 2, g.AtkMin);
            Assert.AreEqual(0, g.SilverMax);
            Assert.AreEqual(Enemies.MossGoblin.Habit, g.Habit);
        }

        [Test]
        public void Artifacts_AddToGearAndMaxHp_OnlyDuringRun()
        {
            var s = new GameState();
            int baseMax = s.MaxHp;
            Tower.Begin(s, 1);
            s.Run.Artifacts.Add("art_root_bead"); // 최대 HP +12
            s.Run.Artifacts.Add("art_red_leaf");  // 공격 +2
            Assert.AreEqual(baseMax + 12, s.MaxHp);
            Assert.AreEqual(2, s.Gear.Atk);
            Assert.AreEqual(baseMax + 12 + 0, s.MaxHp);
            int f = Tower.End(s, false);
            Assert.AreEqual(1, f);
            Assert.IsNull(s.Run);
            Assert.AreEqual(baseMax, s.MaxHp);
            Assert.AreEqual(0, s.Gear.Atk);
            Assert.AreEqual(baseMax, s.Hp);
            Assert.AreEqual(Tower.Entrance, s.Map);
        }

        [Test]
        public void Events_ApplyEffects_CardsAreRunOnly()
        {
            var s = new GameState();
            Tower.Begin(s, 5);
            s.Hp = 10;
            Tower.Apply(s, new EventChoice { Effect = EventEffect.Heal, Value = 12 });
            Assert.AreEqual(22, s.Hp);
            string got = Tower.Apply(s, new EventChoice { Effect = EventEffect.HurtForCard, Value = 6 });
            Assert.AreEqual("cardpick", got);                 // 카드 보상 = 셋 중 하나 고르기(사용자 11-30)
            Assert.AreEqual(1, s.Run.CardPicks);
            Assert.AreEqual(16, s.Hp);
            var offer = Tower.OfferCards(s, s.Run.Rng, s.Run.Floor);
            Assert.AreEqual(3, offer.Count);
            Tower.GiveCard(s.Run, offer[0].Id);
            Assert.AreEqual(s.Deck.Count + 1, Tower.Deck(s).Count);
            Tower.Apply(s, new EventChoice { Effect = EventEffect.MaxHp, Value = 5 });
            Assert.AreEqual(5, s.RunMaxHp);
            string art = Tower.Apply(s, new EventChoice { Effect = EventEffect.Artifact });
            Assert.IsNotNull(Artifacts.Get(art));
            Tower.End(s, false);
            Assert.AreEqual(s.Deck.Count, Tower.Deck(s).Count);
            Assert.AreEqual(0, s.RunMaxHp);
        }

        [Test]
        public void Climb_HealsTwentyPercent_TenIsTop_RecordKept()
        {
            var s = new GameState();
            Tower.Begin(s, 2);
            s.Hp = 10;
            Assert.IsTrue(Tower.Climb(s));
            Assert.AreEqual(2, s.Run.Floor);
            Assert.AreEqual(10 + (int)System.Math.Ceiling(s.MaxHp * Tower.StairHeal), s.Hp);
            for (int i = 0; i < 8; i++) Assert.IsTrue(Tower.Climb(s));
            Assert.AreEqual(10, s.Run.Floor);
            Assert.IsFalse(Tower.Climb(s));
            Tower.End(s, true);
            Assert.AreEqual(10, s.TowerBest);
            Assert.IsTrue(s.Has("tower_cleared_10"));
            var d = GameState.FromData(s.ToData());
            Assert.AreEqual(10, d.TowerBest);
            Assert.AreEqual(1, d.TowerRuns);
        }

        [Test]
        public void SavingMidRun_EndsTheRunAtTheEntrance()
        {
            var s = new GameState();
            Tower.Begin(s, 4);
            s.Map = s.Run.Layout; s.Hp = 3;
            s.Run.Artifacts.Add("art_root_bead");
            var d = GameState.FromData(s.ToData());
            Assert.IsNull(d.Run);
            Assert.AreEqual(Tower.Entrance, d.Map);
            Assert.AreEqual(d.MaxHp, d.Hp);
        }

        [Test]
        public void ArtifactOffer_IsThreeDistinct()
        {
            var r = new TowerRun { Rng = new Rng(11), Floor = 7 };
            var o = Artifacts.Offer(r.Rng, 7, true);
            Assert.AreEqual(3, o.Count);
            Assert.AreEqual(3, o.Select(a => a.Id).Distinct().Count());
        }
    }
}
