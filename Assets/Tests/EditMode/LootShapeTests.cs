using System.Linq;
using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>유실물 모양 블록 · 네 방향 돌리기 · 겹치기(사용자 12-07).</summary>
    public class LootShapeTests
    {
        [Test]
        public void EveryShape_FillsItsBox_AndHasFallbackIcon()
        {
            foreach (var d in Loot.All)
            {
                Assert.Greater(d.Cells, 0, d.Id);
                Assert.GreaterOrEqual(d.MaxStack, 1, d.Id);
                if (d.Shape == null) { Assert.AreEqual(d.W * d.H, d.Cells, d.Id); continue; }
                var rows = d.Shape.Split('/');
                Assert.AreEqual(d.H, rows.Length, d.Id);
                foreach (var r in rows) Assert.AreEqual(d.W, r.Length, d.Id);
                // 바운딩 박스의 줄·열마다 찬 칸이 있다(박스가 격자 밖으로 나가지 않게)
                for (int y = 0; y < d.H; y++) Assert.IsTrue(Enumerable.Range(0, d.W).Any(x => d.Filled(x, y)), d.Id + " 줄 " + y);
                for (int x = 0; x < d.W; x++) Assert.IsTrue(Enumerable.Range(0, d.H).Any(y => d.Filled(x, y)), d.Id + " 열 " + x);
                Assert.IsFalse(string.IsNullOrEmpty(d.AltIcon), d.Id);
                Assert.AreEqual(1, d.MaxStack, d.Id + ": 모양 블록은 안 겹친다");
            }
            foreach (var id in new[] { "spear", "bone", "sickle", "pickaxe", "chain", "antler", "bow" })
            {
                var d = Loot.Get("loot_" + id);
                Assert.IsNotNull(d, id);
                Assert.IsNotNull(d.Shape, id);
                Assert.IsNotNull(Loot.StoryOf(d), id);
            }
        }

        [Test]
        public void Bone_L_LeavesFourthCellFree_SoACoinFitsThere()
        {
            var g = new LootGrid(6, 4);
            var bone = g.Place("loot_bone", 0, 0, 0);                         // XX/X.
            Assert.IsNotNull(bone);
            Assert.AreEqual(3, g.UsedCells);
            Assert.AreSame(bone, g.At(0, 0));
            Assert.AreSame(bone, g.At(1, 0));
            Assert.AreSame(bone, g.At(0, 1));
            Assert.IsNull(g.At(1, 1));                                         // 넷째 칸은 빈다
            Assert.IsFalse(g.Fits("loot_copper_coin", 1, 0, 0));
            Assert.IsTrue(g.Fits("loot_copper_coin", 1, 1, 0));
            Assert.IsNotNull(g.Place("loot_copper_coin", 1, 1, 0));
            Assert.AreEqual(4, g.UsedCells);
        }

        [Test]
        public void Rotations_TurnClockwise()
        {
            var r = new LootGrid(2, 2);
            var b1 = r.Place("loot_bone", 0, 0, 1);                           // 시계 방향 한 번: XX/.X
            Assert.AreSame(b1, r.At(0, 0)); Assert.AreSame(b1, r.At(1, 0)); Assert.AreSame(b1, r.At(1, 1));
            Assert.IsNull(r.At(0, 1));
            r.Clear();
            r.Place("loot_bone", 0, 0, 2);                                     // .X/XX
            Assert.IsNull(r.At(0, 0));
            Assert.IsNotNull(r.At(1, 0)); Assert.IsNotNull(r.At(0, 1)); Assert.IsNotNull(r.At(1, 1));
            r.Clear();
            r.Place("loot_bone", 0, 0, 3);                                     // X./XX
            Assert.IsNull(r.At(1, 0));
            Assert.IsNotNull(r.At(0, 0)); Assert.IsNotNull(r.At(0, 1)); Assert.IsNotNull(r.At(1, 1));

            // 쇠사슬 .XX/XX.(3×2) → 돌리면 2×3: X./XX/.X
            Assert.AreEqual((2, 3), LootGrid.Size("loot_chain", 1));
            Assert.AreEqual((3, 2), LootGrid.Size("loot_chain", 2));
            CollectionAssert.AreEquivalent(new[] { (0, 0), (0, 1), (1, 1), (1, 2) }, LootGrid.CellsOf("loot_chain", 1));
            Assert.AreEqual((1, 0), LootGrid.Anchor("loot_chain", 0));        // 첫 칸 = 위 줄 왼쪽부터
            Assert.AreEqual((0, 0), LootGrid.Anchor("loot_chain", 1));
            // 옛 bool 호출은 돌림 1과 같다
            Assert.AreEqual(LootGrid.Size("loot_knife", 1), LootGrid.Size("loot_knife", true));
        }

        [Test]
        public void Fits_UsesOccupiedCells_NotBoundingBoxes()
        {
            var g = new LootGrid(6, 4);
            Assert.IsNotNull(g.Place("loot_chain", 0, 0, 0));                  // (1,0)(2,0)(0,1)(1,1)
            Assert.IsNull(g.At(0, 0));
            Assert.IsTrue(g.Fits("loot_copper_coin", 0, 0, 0));
            Assert.IsTrue(g.Fits("loot_chain", 2, 0, 0));                      // 박스는 겹쳐도 칸은 맞물린다
            Assert.IsFalse(g.Fits("loot_chain", 1, 0, 0));
            Assert.IsFalse(g.Fits("loot_spear", 0, 2, 0));                     // 1×3: 아래로 넘침
            Assert.IsTrue(g.Fits("loot_spear", 3, 3, 1));                      // 돌리면 3×1
            Assert.IsFalse(g.Fits("loot_pickaxe", 4, 0, 0));                   // 3×3: 오른쪽으로 넘침

            // 맞바꾸기: 걸리는 물건은 차지하는 칸 기준
            var h = new LootGrid(6, 4);
            var coin = h.Place("loot_copper_coin", 1, 1, 0);
            Assert.AreEqual(0, h.Blockers("loot_bone", 0, 0, 0).Count);        // 빈 넷째 칸이 동전 위
            var bl = h.Blockers("loot_bone", 0, 0, 1);                         // XX/.X → (1,1)에 걸림
            Assert.AreEqual(1, bl.Count);
            Assert.AreSame(coin, bl[0]);
            Assert.IsTrue(h.Fits("loot_bone", 0, 0, 1, coin));
            Assert.IsNull(h.Blockers("loot_bone", 5, 0, 0));                   // 격자 밖
        }

        [Test]
        public void Stack_UpToMax_ThenNewStack()
        {
            Assert.AreEqual(5, Loot.Get("loot_copper_coin").MaxStack);
            Assert.AreEqual(3, Loot.Get("loot_pearl").MaxStack);
            Assert.AreEqual(1, Loot.Get("loot_knife").MaxStack);
            var g = new LootGrid(6, 4);
            var first = g.AutoPlace("loot_copper_coin");
            for (int i = 1; i < 5; i++) Assert.AreSame(first, g.AutoPlace("loot_copper_coin"));
            Assert.AreEqual(5, first.Count);
            Assert.AreEqual(1, g.Items.Count);
            Assert.AreEqual(1, g.UsedCells);                                   // 무더기는 한 칸
            var second = g.AutoPlace("loot_copper_coin");                      // 가득 → 새 무더기
            Assert.AreNotSame(first, second);
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual(2, g.Items.Count);
            // 손으로 얹기: 들어가는 만큼만
            Assert.AreEqual(4, g.StackOnto(second, "loot_copper_coin", 6));
            Assert.AreEqual(5, second.Count);
            Assert.AreEqual(0, g.StackOnto(second, "loot_copper_coin", 1));    // 가득
            Assert.AreEqual(0, g.StackOnto(first, "loot_silver_coin", 1));     // 다른 것은 안 겹침
            // 안 겹치는 것은 따로
            Assert.AreNotSame(g.AutoPlace("loot_knife"), g.AutoPlace("loot_knife"));
        }

        [Test]
        public void Consolidate_MergesPartialStacks()
        {
            var g = new LootGrid(6, 4);
            var a = g.Place("loot_copper_coin", 0, 0, 0, 2);
            var b = g.Place("loot_copper_coin", 3, 0, 0, 2);
            var c = g.Place("loot_copper_coin", 0, 2, 0, 3);
            g.Place("loot_pearl", 5, 3, 0, 1);
            Assert.AreEqual(1, g.Consolidate());                              // 2 + 2 + 3 = 7 → 5 + 2(무더기 하나 사라짐)
            Assert.AreEqual(5, a.Count);
            Assert.AreEqual(2, b.Count + (g.Items.Contains(c) ? c.Count : 0));
            Assert.AreEqual(3, g.Items.Count);                                // 동전 둘 + 진주
            Assert.AreEqual(0, g.Consolidate());                              // 더 합칠 것 없음
        }

        [Test]
        public void AutoPlace_TopsUpExistingStackFirst_AndTriesRotations()
        {
            var g = new LootGrid(6, 4);
            var a = g.Place("loot_pearl", 5, 3, 0, 2);                         // 덜 찬 무더기(구석)
            Assert.AreSame(a, g.AutoPlace("loot_pearl"));
            Assert.AreEqual(3, a.Count);
            var c = g.AutoPlace("loot_pearl");                                 // 가득 → 새 무더기(위 줄부터)
            Assert.AreNotSame(a, c);
            Assert.AreEqual(0, c.X); Assert.AreEqual(0, c.Y);

            var safe = new LootGrid(Tower.SafeW, Tower.SafeH);
            Assert.AreEqual(4, safe.AutoPlaceMany("loot_feather", 4, out var last)); // 3 + 1
            Assert.AreEqual(2, safe.Items.Count);
            Assert.AreEqual(1, last.Count);
            Assert.AreEqual(2, safe.AutoPlaceMany("loot_feather", 5, out _));       // 남은 자리 2
            Assert.AreEqual(0, safe.AutoPlaceMany("loot_feather", 1, out _));
            Assert.IsNull(safe.AutoPlace("loot_bone"));

            var row = new LootGrid(3, 1);                                      // 돌려야만 들어감
            var sp = row.AutoPlace("loot_spear");
            Assert.IsNotNull(sp);
            Assert.AreEqual(1, sp.Rot);
            Assert.AreEqual(3, sp.W); Assert.AreEqual(1, sp.H);
        }

        [Test]
        public void IdsAndValue_CountEveryUnitOfAStack()
        {
            var g = new LootGrid(6, 4);
            var c = g.Place("loot_copper_coin", 0, 0, 0, 3);
            Assert.AreEqual(3, c.Count);
            g.Place("loot_bone", 2, 0, 0);
            var ids = g.Ids();
            Assert.AreEqual(4, ids.Count);
            Assert.AreEqual(3, ids.Count(i => i == "loot_copper_coin"));
            int coin = Loot.Get("loot_copper_coin").Value, bone = Loot.Get("loot_bone").Value;
            Assert.AreEqual(coin * 3 + bone, g.Value);
            Assert.AreEqual(Loot.ValueOf(ids), g.Value);
            Assert.AreEqual(1 + 3, g.UsedCells);
        }

        [Test]
        public void Finish_PutsEveryStackUnitInStash()
        {
            int coin = Loot.Get("loot_copper_coin").Value, pearl = Loot.Get("loot_pearl").Value;
            var s = new GameState();
            Tower.Begin(s, 11);
            s.Run.Bag.Place("loot_copper_coin", 0, 0, 0, 4);
            s.Run.Safe.Place("loot_pearl", 0, 0, 0, 2);
            var e = Tower.Finish(s, false, false);
            Assert.AreEqual(6, s.Stash.Count);
            Assert.AreEqual(4, s.Stash.Count(i => i == "loot_copper_coin"));
            Assert.AreEqual(4 * coin + 2 * pearl, e.KeptValue);

            var d = new GameState();
            Tower.Begin(d, 11);
            d.Run.Bag.Place("loot_copper_coin", 0, 0, 0, 4);
            d.Run.Safe.Place("loot_pearl", 0, 0, 0, 2);
            var died = Tower.Finish(d, false, true);
            CollectionAssert.AreEquivalent(new[] { "loot_pearl", "loot_pearl" }, d.Stash);
            Assert.AreEqual(4 * coin, died.LostValue);
        }
    }
}
