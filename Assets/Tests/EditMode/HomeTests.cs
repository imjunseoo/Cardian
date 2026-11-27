using NUnit.Framework;

namespace Cardian.Tests
{
    /// <summary>리에트의 집(가구 놓기·저장) · 가게 · 곁가지 의뢰.</summary>
    public class HomeTests
    {
        [Test]
        public void DefaultHome_HasStarterFurniturePlaced()
        {
            var h = Home.Default();
            Assert.AreEqual(4, h.Items.Count);
            Assert.AreEqual(0, h.Stock("home_bed"));
            Assert.IsTrue(h.Blocked(0, 0)); Assert.IsTrue(h.Blocked(0, 1)); // 침대 1×2
            Assert.IsFalse(h.Blocked(Home.WakeX, Home.WakeY));
            Assert.IsFalse(h.Blocked(Home.DoorX, Home.DoorY));
        }

        [Test]
        public void Place_RespectsBoundsOverlapAndStock()
        {
            var h = Home.Default();
            Assert.IsFalse(h.CanPlace("home_shelf", 3, 3, false), "안 가진 가구");
            h.Grant("home_shelf");
            Assert.IsFalse(h.CanPlace("home_shelf", 0, 0, false), "침대와 겹침");
            Assert.IsFalse(h.CanPlace("home_shelf", Home.W, 0, false), "방 밖");
            Assert.IsFalse(h.CanPlace("home_shelf", Home.DoorX, Home.DoorY, false), "문 안쪽 칸은 못 막는다");
            Assert.IsTrue(h.Place("home_shelf", 3, 3, false));
            Assert.AreEqual(0, h.Stock("home_shelf"));
            Assert.IsFalse(h.CanPlace("home_shelf", 5, 5, false), "남은 것이 없다");
            int i = h.ItemAt(3, 3);
            Assert.AreEqual("home_shelf", h.Items[i].id);
            h.Take(i);
            Assert.AreEqual(1, h.Stock("home_shelf"));
            Assert.AreEqual(-1, h.ItemAt(3, 3));
        }

        [Test]
        public void Flip_SwapsFootprint_AndRugsGoUnderFurniture()
        {
            var h = Home.Default();
            h.Grant("home_desk"); h.Grant("home_rug"); h.Grant("home_rug_small");
            Assert.IsFalse(h.CanPlace("home_desk", 7, 5, false), "2×1은 오른쪽 끝에서 넘친다");
            Assert.IsTrue(h.Place("home_desk", 7, 5, true), "돌리면 1×2");
            Assert.IsTrue(h.Blocked(7, 6));
            Assert.IsTrue(h.Place("home_rug", 3, 0, false), "깔개는 가구(탁자 4,1) 밑에 깔 수 있다");
            Assert.IsFalse(h.Blocked(3, 0));
            Assert.IsFalse(h.CanPlace("home_rug_small", 4, 1, false), "깔개끼리는 안 겹친다");
            Assert.AreEqual("home_table", h.Items[h.ItemAt(4, 1)].id, "가구가 깔개보다 먼저 집힌다");
            Assert.AreEqual("home_rug", h.Items[h.ItemAt(3, 0)].id);
        }

        [Test]
        public void Styles_CycleThroughOwnedOnly()
        {
            var h = Home.Default();
            Assert.AreEqual("floor_wood", h.NextStyle(false), "하나뿐이면 그대로");
            Assert.IsFalse(h.SetStyle("floor_stone"));
            h.Styles.Add("floor_stone");
            Assert.AreEqual("floor_stone", h.NextStyle(false));
            Assert.AreEqual("floor_stone", h.Floor);
            Assert.AreEqual("floor_wood", h.NextStyle(false));
            Assert.AreEqual("wall_plaster", h.Wall);
        }

        [Test]
        public void Home_SurvivesSaveAndLoad()
        {
            var s = new GameState();
            s.Silver = 100;
            Assert.IsTrue(s.Buy(new ShopItem("furn", "home_plant", 6)));
            Assert.IsTrue(s.Buy(new ShopItem("style", "wall_wood", 14)));
            Assert.IsTrue(s.Home.Place("home_plant", 6, 6, false));
            s.Home.SetStyle("wall_wood");
            s.Home.Take(s.Home.ItemAt(5, 1)); // 의자를 도로 넣음
            var json = UnityEngine.JsonUtility.ToJson(s.ToData());
            var t = GameState.FromData(UnityEngine.JsonUtility.FromJson<SaveData>(json));
            Assert.AreEqual(80, t.Silver);
            Assert.AreEqual(4, t.Home.Items.Count);
            Assert.AreEqual("home_plant", t.Home.Items[t.Home.ItemAt(6, 6)].id);
            Assert.AreEqual(1, t.Home.Stock("home_chair"));
            Assert.AreEqual("wall_wood", t.Home.Wall);
            Assert.IsTrue(t.Home.Styles.Contains("wall_wood"));
            Assert.AreEqual("riet_home", new GameState().Map, "새 게임은 집에서 시작");
            Assert.AreEqual(4, GameState.FromData(new SaveData { hp = 10 }).Home.Items.Count, "옛 저장 = 처음 집");
        }

        [Test]
        public void Shop_ChargesSilver_AndCapsCards()
        {
            var s = new GameState();
            var potion = Shops.Of("mina")[0];
            Assert.AreEqual("potion", potion.Id);
            Assert.IsFalse(s.Buy(potion), "은화 0");
            s.Silver = 200;
            int had = s.OwnedCount("potion");
            while (s.OwnedCount("potion") < Shops.CardCap) Assert.IsTrue(s.Buy(potion));
            Assert.AreEqual(200 - potion.Price * (Shops.CardCap - had), s.Silver);
            Assert.IsTrue(s.SoldOut(potion));
            Assert.IsFalse(s.Buy(potion));
            var stall = Shops.Of("stall");
            Assert.IsTrue(stall.Exists(i => i.Kind == "furn" && i.Id == "home_bed"));
            Assert.IsFalse(stall.Exists(i => i.Id == "floor_wood"), "처음부터 가진 모양은 안 판다");
        }

        [Test]
        public void SideQuests_Torben_FetchAndReward()
        {
            var s = new GameState();
            Assert.AreEqual("ch1_torben_before_1", Ch1.TalkTo("torben", s).Lines[0]);
            Assert.IsFalse(s.Has(Ch1.TorbenOn), "본 의뢰 수락 전에는 안 맡긴다");
            s.Quest.Accept();
            var offer = Ch1.TalkTo("torben", s);
            Assert.AreEqual("sq_torben_offer_*", offer.Lines[0]);
            Assert.AreEqual("side_accept", offer.Event);
            Assert.AreEqual("sq_torben_active_1", Ch1.TalkTo("torben", s).Lines[0]);
            Assert.AreEqual("sq_torben_goal", Ch1.SideLines(s)[0].Key);
            string flag = Ch1.PickFlag(Ch1.TorbenPick, "start_forest", 19, 60);
            Assert.IsTrue(Ch1.PickOpen(Ch1.TorbenPick, flag, s));
            Assert.AreEqual("sq_torben_pick_1", Ch1.TakePick(Ch1.TorbenPick, flag, s).Lines[0]);
            Assert.IsFalse(Ch1.PickOpen(Ch1.TorbenPick, flag, s));
            Assert.AreEqual("sq_torben_goal_return", Ch1.SideLines(s)[0].Key);
            var done = Ch1.TalkTo("torben", s);
            Assert.AreEqual("sq_torben_reward", done.Event);
            Assert.AreEqual("sq_torben_note_done", Ch1.SideReward(done.Event, s));
            Assert.AreEqual(Ch1.TorbenSilver, s.Silver);
            Assert.AreEqual(1, s.Home.Stock("home_shelf"));
            Assert.IsNull(Ch1.SideReward(done.Event, s), "보상은 한 번");
            Assert.AreEqual(0, Ch1.SideLines(s).Count);
        }

        [Test]
        public void SideQuests_Mina_ThreeMushrooms_ThenShop()
        {
            var s = new GameState();
            s.Quest.Accept();
            string f1 = Ch1.PickFlag(Ch1.MinaPick, "start_forest", 1, 1), f2 = Ch1.PickFlag(Ch1.MinaPick, "start_forest", 2, 2), f3 = Ch1.PickFlag(Ch1.MinaPick, "start_forest", 3, 3);
            Assert.IsFalse(Ch1.PickOpen(Ch1.MinaPick, f1, s), "맡기 전에는 안 보인다");
            Assert.AreEqual("side_accept", Ch1.TalkTo("mina", s).Event);
            Assert.AreEqual("shop:mina", Ch1.TalkTo("mina", s).Event);
            Assert.AreEqual(1, Ch1.TakePick(Ch1.MinaPick, f1, s).Lines.Count, "첫 송이만 한마디");
            Assert.AreEqual(0, Ch1.TakePick(Ch1.MinaPick, f1, s).Lines.Count, "같은 자리는 한 번");
            Ch1.TakePick(Ch1.MinaPick, f2, s);
            Assert.AreEqual(2, Ch1.SideLines(s)[0].Value);
            Ch1.TakePick(Ch1.MinaPick, f3, s);
            Assert.AreEqual("sq_mina_goal_return", Ch1.SideLines(s)[0].Key);
            int potions = s.OwnedCount("potion");
            var done = Ch1.TalkTo("mina", s);
            Assert.AreEqual("sq_mina_reward", done.Event);
            Assert.AreEqual("sq_mina_note_done", Ch1.SideReward(done.Event, s));
            Assert.AreEqual(potions + 1, s.OwnedCount("potion"));
            Assert.AreEqual(1, s.Home.Stock("home_rug"));
            Assert.AreEqual("shop:mina", Ch1.TalkTo("mina", s).Event);
        }

        [Test]
        public void Chair_TurnsFourWays_AndSurvivesSave()
        {
            var h = Home.Default();
            h.Grant("home_chair"); h.Grant("home_desk");
            Assert.AreEqual(4, Furniture.Get("home_chair").Rots);
            Assert.AreEqual(2, Furniture.Get("home_desk").Rots);
            Assert.AreEqual(1, Furniture.Get("home_table").Rots);
            Assert.IsTrue(h.Place("home_chair", 6, 5, 3));
            Assert.AreEqual(3, h.Items[h.ItemAt(6, 5)].rot);
            Assert.IsTrue(h.Place("home_desk", 7, 0, 5), "방향 수를 넘으면 접는다(5 → 1 = 1×2)");
            Assert.AreEqual(1, h.Items[h.ItemAt(7, 1)].rot);
            var s = new GameState { Home = h };
            var t = GameState.FromData(UnityEngine.JsonUtility.FromJson<SaveData>(UnityEngine.JsonUtility.ToJson(s.ToData())));
            Assert.AreEqual(3, t.Home.Items[t.Home.ItemAt(6, 5)].rot);
            Assert.IsTrue(t.Home.Items[t.Home.ItemAt(7, 1)].flip);
        }

        [Test]
        public void ProvisionalText_CoversNewIds()
        {
            foreach (var id in new[] { "ch1_dream_1", "ch1_wake_1", "sq_torben_offer_1", "sq_mina_goal", "shop_buy_ok", "home_bed_1", "ch1_goal_3", "sq_mina_goal_return" })
                Assert.IsNotNull(Provisional.Get(id), id);
        }
    }
}
