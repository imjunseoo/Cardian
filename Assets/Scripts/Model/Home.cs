using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>가구 한 종류. W×D = 차지하는 칸(gx×gy, 돌리면 서로 바뀜). Rug = 바닥 깔개(안 막히고 가구 밑에 깔린다).</summary>
    public sealed class FurnitureDef
    {
        public readonly string Id, Name, Alt;
        public readonly int W, D, Price;
        public readonly bool Rug;
        /// <summary>돌린 그림(id + "_b")이 있는 가구.</summary>
        public readonly bool Turns;
        /// <summary>돌릴 수 있는 방향 수: 1(안 돌아감) · 2(원래 그림과 _b) · 4(_b·_c·_d까지, 의자).</summary>
        public readonly int Rots;

        public FurnitureDef(string id, string name, int w, int d, int price, string alt, bool rug = false, bool turns = true, int rots = 0)
        {
            Id = id; Name = name; W = w; D = d; Price = price; Alt = alt; Rug = rug; Turns = turns; Rots = rots > 0 ? rots : turns ? 2 : 1;
        }
    }

    /// <summary>바닥·벽 모양 한 가지(가게에서 사면 고를 수 있다).</summary>
    public sealed class StyleDef
    {
        public readonly string Id, Name;
        public readonly int Price;
        public readonly bool Wall;
        public StyleDef(string id, string name, int price, bool wall) { Id = id; Name = name; Price = price; Wall = wall; }
    }

    /// <summary>가구·모양 목록(CH1_PLAN 5-5절). 이름·값은 임시 — 이름은 대본의 furn_&lt;id&gt;가 오면 그쪽을 쓴다.</summary>
    public static class Furniture
    {
        public static readonly FurnitureDef[] All =
        {
            new FurnitureDef("home_bed", "침대", 1, 2, 30, "iso_haystack"),
            new FurnitureDef("home_table", "탁자", 1, 1, 12, "iso_crate", turns: false),
            new FurnitureDef("home_chair", "의자", 1, 1, 8, "iso_stump", rots: 4),
            new FurnitureDef("home_trunk", "궤짝", 1, 1, 12, "iso_chest"),
            new FurnitureDef("home_shelf", "선반", 1, 1, 18, "iso_barrels"),
            new FurnitureDef("home_desk", "책상", 2, 1, 20, "iso_bench"),
            new FurnitureDef("home_stove", "난로", 1, 1, 25, "iso_campfire", turns: false),
            new FurnitureDef("home_plant", "화분", 1, 1, 6, "iso_flowerbush", turns: false),
            new FurnitureDef("home_lamp", "스탠드 등", 1, 1, 10, "iso_lamp", turns: false),
            new FurnitureDef("home_rug", "큰 깔개", 2, 2, 16, null, rug: true, turns: false),
            new FurnitureDef("home_rug_small", "작은 깔개", 1, 1, 6, null, rug: true, turns: false),
            // 곁가지 보상(가게엔 안 팜): 2장 양 찾기 · 각인판 닦기 · 구룩의 부탁, 3장 붉은 나무 가지
            new FurnitureDef("home_wool_rug", "양털 깔개", 1, 1, 0, null, rug: true, turns: false),
            new FurnitureDef("home_mill_model", "물레방앗간 모형", 1, 1, 0, "iso_crate"),
            new FurnitureDef("home_gear_chime", "톱니 풍경", 1, 1, 0, "iso_lamp", turns: false),
            new FurnitureDef("home_red_shelf", "붉은 나무 선반", 1, 1, 0, "home_shelf"),
        };

        public static readonly StyleDef[] Styles =
        {
            new StyleDef("floor_wood", "밝은 마루", 0, false),
            new StyleDef("floor_dark", "짙은 마루", 14, false),
            new StyleDef("floor_stone", "돌 바닥", 14, false),
            new StyleDef("wall_plaster", "회벽", 0, true),
            new StyleDef("wall_wood", "널빤지 벽", 14, true),
            new StyleDef("wall_stone", "돌벽", 14, true),
        };

        public static FurnitureDef Get(string id)
        {
            foreach (var f in All) if (f.Id == id) return f;
            return null;
        }

        public static StyleDef Style(string id)
        {
            foreach (var s in Styles) if (s.Id == id) return s;
            return null;
        }
    }

    [Serializable]
    public sealed class PlacedItem
    {
        public string id;
        public int x, y;
        /// <summary>돌린 횟수(0~3). 홀수면 차지하는 칸의 gx·gy가 바뀐다. 그림: 0 원래 · 1 _b · 2 _c · 3 _d.</summary>
        public int rot;
        public bool flip => (rot & 1) == 1;
    }

    /// <summary>
    /// 리에트의 집(순수 C#, 저장 대상): 가진 가구와 놓인 자리, 바닥·벽 모양.
    /// 방은 W×H칸(gx 0~7, gy 0~6). 문 안쪽 칸과 깨어나는 칸은 막는 가구를 못 놓는다.
    /// </summary>
    public sealed class Home
    {
        public const int W = 8, H = 7;
        public const int DoorX = 7, DoorY = 3;   // 문 안쪽 칸(들어오면 서는 자리)
        public const int WakeX = 1, WakeY = 1;   // 침대 옆(꿈에서 깨어나 서는 자리)

        public readonly List<PlacedItem> Items = new List<PlacedItem>();
        /// <summary>가진 가구 수(놓인 것 포함).</summary>
        public readonly Dictionary<string, int> Owned = new Dictionary<string, int>();
        public readonly HashSet<string> Styles = new HashSet<string> { "floor_wood", "wall_plaster" };
        public string Floor = "floor_wood", Wall = "wall_plaster";

        /// <summary>처음 집: 침대·탁자·의자·궤짝이 놓여 있다.</summary>
        public static Home Default()
        {
            var h = new Home();
            h.Grant("home_bed"); h.Grant("home_table"); h.Grant("home_chair"); h.Grant("home_trunk");
            h.Place("home_bed", 0, 0, false);
            h.Place("home_table", 4, 1, false);
            h.Place("home_chair", 5, 1, false);
            h.Place("home_trunk", 0, 5, false);
            return h;
        }

        public void Grant(string id, int n = 1)
        {
            if (Furniture.Get(id) == null || n <= 0) return;
            Owned.TryGetValue(id, out int c);
            Owned[id] = c + n;
        }

        public int OwnedCount(string id) => Owned.TryGetValue(id, out int c) ? c : 0;

        public int PlacedCount(string id)
        {
            int n = 0;
            foreach (var p in Items) if (p.id == id) n++;
            return n;
        }

        /// <summary>아직 안 놓은 수.</summary>
        public int Stock(string id) => OwnedCount(id) - PlacedCount(id);

        /// <summary>놓였을 때 차지하는 칸 수(돌리면 gx·gy가 바뀐다).</summary>
        public static void Size(FurnitureDef d, bool flip, out int w, out int dd)
        {
            w = flip ? d.D : d.W;
            dd = flip ? d.W : d.D;
        }

        static bool Covers(PlacedItem p, int x, int y)
        {
            var d = Furniture.Get(p.id);
            if (d == null) return false;
            Size(d, p.flip, out int w, out int dd);
            return x >= p.x && x < p.x + w && y >= p.y && y < p.y + dd;
        }

        /// <summary>그 칸의 물건(가구 먼저, 없으면 깔개). 없으면 -1.</summary>
        public int ItemAt(int x, int y)
        {
            int rug = -1;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                if (!Covers(Items[i], x, y)) continue;
                if (!Furniture.Get(Items[i].id).Rug) return i;
                if (rug < 0) rug = i;
            }
            return rug;
        }

        /// <summary>막는 가구가 놓인 칸인가(걸어서 못 지나간다).</summary>
        public bool Blocked(int x, int y)
        {
            foreach (var p in Items) if (!Furniture.Get(p.id).Rug && Covers(p, x, y)) return true;
            return false;
        }

        /// <summary>놓을 수 있는가: 남은 것이 있고, 방 안이고, 같은 층(가구끼리·깔개끼리)과 안 겹치고, 문 안쪽·깨어나는 칸을 막지 않는다.</summary>
        public bool CanPlace(string id, int x, int y, bool flip)
        {
            var d = Furniture.Get(id);
            if (d == null || Stock(id) <= 0) return false;
            Size(d, flip, out int w, out int dd);
            if (x < 0 || y < 0 || x + w > W || y + dd > H) return false;
            for (int cx = x; cx < x + w; cx++)
                for (int cy = y; cy < y + dd; cy++)
                {
                    if (!d.Rug && ((cx == DoorX && cy == DoorY) || (cx == WakeX && cy == WakeY))) return false;
                    foreach (var p in Items)
                        if (Furniture.Get(p.id).Rug == d.Rug && Covers(p, cx, cy)) return false;
                }
            return true;
        }

        public bool Place(string id, int x, int y, bool flip) => Place(id, x, y, flip ? 1 : 0);

        /// <summary>rot = 돌린 횟수(0~3). 그 가구가 가진 방향 수를 넘으면 그 안으로 접는다.</summary>
        public bool Place(string id, int x, int y, int rot)
        {
            var d = Furniture.Get(id);
            if (d == null) return false;
            rot = ((rot % d.Rots) + d.Rots) % d.Rots;
            if (!CanPlace(id, x, y, (rot & 1) == 1)) return false;
            Items.Add(new PlacedItem { id = id, x = x, y = y, rot = rot });
            return true;
        }

        /// <summary>놓인 것을 도로 넣는다(가진 수는 그대로).</summary>
        public PlacedItem Take(int index)
        {
            if (index < 0 || index >= Items.Count) return null;
            var p = Items[index];
            Items.RemoveAt(index);
            return p;
        }

        public bool SetStyle(string id)
        {
            var s = Furniture.Style(id);
            if (s == null || !Styles.Contains(id)) return false;
            if (s.Wall) Wall = id; else Floor = id;
            return true;
        }

        /// <summary>가진 모양 가운데 다음 것으로(바닥 또는 벽).</summary>
        public string NextStyle(bool wall)
        {
            var have = new List<string>();
            foreach (var s in Furniture.Styles) if (s.Wall == wall && Styles.Contains(s.Id)) have.Add(s.Id);
            if (have.Count == 0) return wall ? Wall : Floor;
            int i = have.IndexOf(wall ? Wall : Floor);
            string next = have[(i + 1) % have.Count];
            SetStyle(next);
            return next;
        }

        // ───────────── 저장 ─────────────

        public string[] ItemsData()
        {
            var a = new string[Items.Count];
            for (int i = 0; i < a.Length; i++) a[i] = $"{Items[i].id},{Items[i].x},{Items[i].y},{Items[i].rot}";
            return a;
        }

        /// <summary>저장 내용으로 되살린다. 모르는 가구·못 놓는 자리는 버린다(가진 수는 남는다).</summary>
        public static Home FromData(string[] ownedIds, int[] ownedCounts, string[] items, string[] styles, string floor, string wall)
        {
            if (ownedIds == null || ownedCounts == null || ownedIds.Length != ownedCounts.Length || ownedIds.Length == 0) return Default();
            var h = new Home();
            for (int i = 0; i < ownedIds.Length; i++) h.Grant(ownedIds[i], ownedCounts[i]);
            if (styles != null) foreach (var s in styles) if (Furniture.Style(s) != null) h.Styles.Add(s);
            if (!string.IsNullOrEmpty(floor)) h.SetStyle(floor);
            if (!string.IsNullOrEmpty(wall)) h.SetStyle(wall);
            if (items != null)
                foreach (var line in items)
                {
                    var p = (line ?? "").Split(',');
                    if (p.Length == 4 && int.TryParse(p[1], out int x) && int.TryParse(p[2], out int y)) h.Place(p[0], x, y, int.TryParse(p[3], out int rot) ? rot : 0);
                }
            return h;
        }
    }

    /// <summary>가게 물건 한 줄. Kind: card(카드 한 장) · furn(가구 하나) · style(바닥·벽 모양, 한 번만).</summary>
    public sealed class ShopItem
    {
        public readonly string Kind, Id;
        public readonly int Price;
        public ShopItem(string kind, string id, int price) { Kind = kind; Id = id; Price = price; }
    }

    public static class Shops
    {
        /// <summary>카드는 한 종류에 이만큼까지만 가질 수 있다(가게로 덱이 한 장으로 도배되지 않게).</summary>
        public const int CardCap = 4;

        public static List<ShopItem> Of(string shop, GameState s = null)
        {
            var list = new List<ShopItem>();
            if (shop == "mirel" && s != null) // 미렐의 각인대(사용자 11-30): 출근마다 바뀌는 카드 5장
            {
                CardShop.Ensure(s);
                foreach (var id in s.CardStock) list.Add(new ShopItem("card", id, CardShop.PriceOf(id)));
                return list;
            }
            if (shop == "mina")
            {
                list.Add(new ShopItem("card", "potion", 15));
                list.Add(new ShopItem("card", "guard", 15));
            }
            else if (shop == "stall")
            {
                foreach (var f in Furniture.All) list.Add(new ShopItem("furn", f.Id, f.Price));
                foreach (var st in Furniture.Styles) if (st.Price > 0) list.Add(new ShopItem("style", st.Id, st.Price));
            }
            return list;
        }
    }
}
