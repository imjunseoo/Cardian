using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 유실물(Docs/GDD_TOWER.md 2단계, 사용자 2026-11-29·30): 탑에서 주워 격자 가방(6×4)에 테트리스처럼 넣어 들고 나와 상인에게 판다.
    /// 쓰러지면 가방은 비고 안전 칸(2×1)만 남는다. 귀환석·10층 정복이면 전부. 들고 나온 것은 마을 보관함으로(다음 출근은 빈 가방).
    /// 그림 = ui_loot/&lt;Icon&gt;(Cainos 아이콘을 우리 팔레트로, ArtSource/src/items/loot_icons.py).
    /// </summary>
    public sealed class LootDef
    {
        public string Id, Name, Desc, Icon;
        /// <summary>옆 창의 이야기 한 줄(감정하는 보로의 말 등, 임시 — 스토리 세션이 다듬음).</summary>
        public string Story;
        public int W = 1, H = 1, Value;
        /// <summary>0 노말 · 1 희귀 · 2 영웅 · 3 전설(Cardian.Rarity).</summary>
        public int Rarity;
        public int MinFloor = 1, MaxFloor = 10;
        /// <summary>우두머리만 떨어뜨림.</summary>
        public bool BossOnly;
        public int Cells => W * H;
    }

    public static class Loot
    {
        static LootDef D(string id, string name, int w, int h, int value, int rarity, int min, int max, string desc, string icon = null, bool boss = false)
            => new LootDef { Id = "loot_" + id, Name = name, W = w, H = h, Value = value, Rarity = rarity, MinFloor = min, MaxFloor = max, Desc = desc, Icon = icon ?? id, BossOnly = boss };

        public static readonly LootDef[] All =
        {
            D("copper_coin", "구리 동전", 1, 1, 2, 0, 1, 10, "누군가 흘린 동전. 탑 바깥 시세로 쳐 준다."),
            D("slime_gel", "이끼 점액", 1, 1, 3, 0, 1, 6, "끈적하다. 약초꾼이 고약에 섞는다."),
            D("feather", "잿빛 깃털", 1, 1, 3, 0, 1, 6, "탑 새의 깃. 깃펜 장수가 산다."),
            D("rusty_gear", "녹슨 톱니", 1, 1, 5, 0, 1, 10, "구룩이 좋아하는 물건."),
            D("silver_coin", "옛 은전", 1, 1, 7, 0, 2, 10, "모른힐이 생기기 전의 돈."),
            D("iron_key", "쇠 열쇠", 1, 1, 5, 0, 2, 8, "맞는 문은 이미 없을 것이다."),
            D("monster_eye", "이끼 눈돌", 1, 1, 9, 1, 3, 10, "눈처럼 반짝이는 돌. 들여다보면 마주 보는 것 같다."), // 사용자 11-30: 고블린 눈알 → 이끼 눈돌(정본: 고블린 = 덧쓰인 구룩의 식구)
            D("rune_stone", "룬 돌멩이", 1, 1, 11, 1, 4, 10, "각인이 희미하게 남은 돌."),
            D("pearl", "숲 진주", 1, 1, 15, 1, 5, 10, "샘 바닥에서 자란 흰 알."),
            D("cut_ruby", "다듬은 홍옥", 1, 1, 24, 2, 7, 10, "작지만 값은 가방 한 칸보다 크다."),
            D("knife", "부러진 단검", 1, 2, 6, 0, 1, 8, "날은 나갔지만 손잡이가 좋다."),
            D("candle", "녹은 양초", 1, 2, 4, 0, 1, 6, "계단참마다 누군가 켜 두었던 것."),
            D("scroll", "낡은 두루마리", 1, 2, 8, 0, 2, 10, "읽을 수 없는 글. 미렐이 궁금해할지도."),
            D("wine", "오래된 술병", 1, 2, 9, 0, 2, 10, "마개가 아직 단단하다."),
            D("silver_ingot", "은괴", 2, 1, 19, 1, 5, 10, "무겁다. 그만큼 값진다."),
            D("gold_ingot", "금괴", 2, 1, 36, 2, 8, 10, "탑 위층의 누군가가 숨겨 둔 것."),
            D("skull", "짐승 해골", 2, 2, 9, 0, 1, 8, "자리를 많이 먹는다. 수집가가 있다."), // 사용자 11-30: 고블린 해골 → 짐승 해골
            D("old_book", "곰팡이 핀 책", 2, 2, 13, 0, 2, 10, "표지의 금박만으로도 값이 나간다."),
            D("iron_helmet", "녹슨 투구", 2, 2, 17, 1, 4, 10, "옛 경비병의 것. 대장간에서 산다."),
            D("monster_egg", "이끼알", 2, 2, 30, 2, 6, 10, "따뜻하다. 무엇이 나올지는 모른다."),
            D("chest", "작은 보물 상자", 2, 2, 45, 3, 5, 10, "우두머리가 깔고 앉아 있던 상자.", null, true),
        };

        /// <summary>옆 창 이야기 줄(사용자 11-30 "가격 및 스토리 대사"). 문구 = 스토리 세션(11-30, story_tower_text.json).</summary>
        static readonly Dictionary<string, string> Stories = new Dictionary<string, string>
        {
            ["copper_coin"] = "보로: “탑 동전도 바깥 거랑 무게가 똑같아. 누가 찍었는지는 몰라도.”",
            ["slime_gel"] = "헬다: “손에 묻으면 사흘은 가네. 고약 쑤는 집에나 넘기게.”",
            ["feather"] = "보로: “탑 새를 본 사람은 없어. 그런데 깃털은 꼭 계단참에 떨어져 있지.”",
            ["rusty_gear"] = "구룩: “이빨 하나 빠졌네. 그래도 돌아. 돌면 쓸모 있는 거야.”",
            ["silver_coin"] = "모아: “옛 장부에 이 무늬가 있어. 모른힐보다 오래된 돈이야.”",
            ["iron_key"] = "도윈: “선배님, 이게 맞는 문이 탑 어딘가에 있지 않을까요? …없겠죠?”",
            ["monster_eye"] = "보로: “눈 마주치지 마. 팔 때까진 주머니에 넣어 둬.”",
            ["rune_stone"] = "미렐: “획이 반쯤 지워졌어요. 그래도 이건 ‘문’이라는 글자예요.”",
            ["pearl"] = "미나: “샘에서 자란 진주래. 도시락 열 개 값은 되겠다.”",
            ["cut_ruby"] = "보로: “칼이 아니라 공구로 다듬었어. 탑 안에 손 좋은 장인이 있었단 거지.”",
            ["knife"] = "헬다: “날은 버리게. 손잡이 가죽이 좋아. 요즘은 그렇게 못 감지.”",
            ["candle"] = "도윈: “계단마다 불이 켜져 있었잖아요. 그거 누가 켠 걸까요?”",
            ["scroll"] = "미렐: “벨카나 옛 서체예요. 각인원 서고에도 이런 건 몇 장 없어요.”",
            ["wine"] = "헬다: “마개는 따지 말게. 술은 마시는 것보다 파는 게 남네. 껄껄.”",
            ["silver_ingot"] = "보로: “이 무게면 집 기둥 한 칸 값은 나와.”",
            ["gold_ingot"] = "구룩: “금은 녹이 안 슬어. 그래서 재미가 없지. 대신 비싸.”",
            ["skull"] = "보로: “해골 모으는 손님이 있어. 이유는 묻지 마.”",
            ["old_book"] = "미렐: “곰팡이 밑에 각인 도안이 있어요! 팔기 전에 한 번만 보여 주세요.”",
            ["iron_helmet"] = "토르벤: “옛 경비병 투구로군. 녹만 벗기면 물레 축받이로 쓰겠네.”",
            ["monster_egg"] = "미나: “따뜻해라! 품어 볼까? 아, 팔아야 하는 거지?”",
            ["chest"] = "보로: “열쇠 구멍이 없는 상자야. 이대로 사지. 여는 건 내 재미로 남겨 두고.”",
        };

        public static string StoryOf(LootDef d) => d != null && Stories.TryGetValue(d.Icon, out var s) ? s : null;

        public static LootDef Get(string id) { foreach (var l in All) if (l.Id == id) return l; return null; }

        public static int ValueOf(IEnumerable<string> ids) { int v = 0; foreach (var id in ids) v += Get(id)?.Value ?? 0; return v; }

        /// <summary>
        /// 싸움에서 떨어지는 유실물(사용자 11-30 "일정 확률로 몬스터에게서도"): 쓰러뜨린 적마다 35% + 층×3%(최대 65%)로 하나.
        /// 우두머리는 큰 것(상자·2×2 희귀 이상) 하나 + 하나는 꼭.
        /// </summary>
        public static List<string> FromFight(Rng rng, int floor, int foes, bool boss)
        {
            var l = new List<string>();
            if (boss)
            {
                var big = new List<LootDef>();
                foreach (var d in All) if (d.BossOnly || (d.Cells >= 4 && d.Rarity >= Cardian.Rarity.Rare && In(d, floor))) big.Add(d);
                l.Add(big[rng.Range(0, big.Count)].Id);
                l.Add(One(rng, floor, 25).Id);
                return l;
            }
            int chance = Math.Min(65, 35 + 3 * floor);
            for (int i = 0; i < Math.Max(1, foes); i++) if (rng.Range(0, 100) < chance) l.Add(One(rng, floor, 0).Id);
            return l;
        }

        /// <summary>보물상자 칸: 2개 + 반 확률로 하나 더, 등급 굴림 +20.</summary>
        public static List<string> FromChest(Rng rng, int floor)
        {
            var l = new List<string> { One(rng, floor, 20).Id, One(rng, floor, 20).Id };
            if (rng.Range(0, 100) < 50) l.Add(One(rng, floor, 20).Id);
            return l;
        }

        /// <summary>예전 이름(이긴 칸마다 1~2개) — 지금은 FromFight를 쓴다.</summary>
        public static List<string> Roll(Rng rng, int floor, bool boss) => FromFight(rng, floor, 2, boss);

        // 11층~ 유적 전용 유실물이 생기기 전까지는 10층 표를 그대로 씀(빈 후보로 멈추지 않게)
        static bool In(LootDef d, int floor) { floor = Math.Min(floor, Tower.TopFloor); return floor >= d.MinFloor && floor <= d.MaxFloor; }

        /// <summary>하나 뽑기: 등급 굴림(층×3 + bonus) → 그 등급(없으면 아래 등급)에서 층대가 맞는 것.</summary>
        public static LootDef One(Rng rng, int floor, int bonus)
        {
            int want = Cardian.Rarity.Of(rng.Range(0, 100) + floor * 3 + bonus);
            for (int r = want; r >= 0; r--)
            {
                var c = new List<LootDef>();
                foreach (var d in All) if (!d.BossOnly && In(d, floor) && d.Rarity == r) c.Add(d);
                if (c.Count > 0) return c[rng.Range(0, c.Count)];
            }
            var any = new List<LootDef>();
            foreach (var d in All) if (!d.BossOnly && In(d, floor)) any.Add(d);
            return any[rng.Range(0, any.Count)];
        }

        /// <summary>보관함의 i번째를 판다(상인). 받은 은화.</summary>
        public static int Sell(GameState s, int index)
        {
            if (index < 0 || index >= s.Stash.Count) return 0;
            int v = Get(s.Stash[index])?.Value ?? 0;
            s.Stash.RemoveAt(index);
            s.Silver += v;
            s.LootSold += v;
            return v;
        }

        public static int SellAll(GameState s)
        {
            int v = ValueOf(s.Stash);
            s.Stash.Clear();
            s.Silver += v;
            s.LootSold += v;
            return v;
        }
    }

    /// <summary>격자에 놓인 유실물 하나: 왼쪽 위 칸 · 돌림(가로↔세로).</summary>
    public sealed class LootItem
    {
        public string Id;
        public int X, Y;
        public bool Rot;
        public LootDef Def => Loot.Get(Id);
        public int W => Rot ? Def.H : Def.W;
        public int H => Rot ? Def.W : Def.H;
    }

    /// <summary>테트리스 격자(가방 6×4 · 안전 칸 2×1). 겹치지 않게만 놓는다.</summary>
    public sealed class LootGrid
    {
        public readonly int W, H;
        public readonly List<LootItem> Items = new List<LootItem>();

        public LootGrid(int w, int h) { W = w; H = h; }

        public static (int w, int h) Size(string id, bool rot)
        {
            var d = Loot.Get(id);
            if (d == null) return (1, 1);
            return rot ? (d.H, d.W) : (d.W, d.H);
        }

        public LootItem At(int x, int y)
        {
            foreach (var it in Items) if (x >= it.X && x < it.X + it.W && y >= it.Y && y < it.Y + it.H) return it;
            return null;
        }

        public bool Fits(string id, int x, int y, bool rot, LootItem ignore = null)
        {
            var (w, h) = Size(id, rot);
            if (x < 0 || y < 0 || x + w > W || y + h > H) return false;
            foreach (var it in Items)
            {
                if (it == ignore) continue;
                if (x < it.X + it.W && it.X < x + w && y < it.Y + it.H && it.Y < y + h) return false;
            }
            return true;
        }

        public LootItem Place(string id, int x, int y, bool rot)
        {
            if (!Fits(id, x, y, rot)) return null;
            var it = new LootItem { Id = id, X = x, Y = y, Rot = rot };
            Items.Add(it);
            return it;
        }

        public bool Remove(LootItem it) => Items.Remove(it);

        /// <summary>빈 곳 찾아 넣기(위 줄부터, 안 돌린 것 먼저). 못 넣으면 null.</summary>
        public LootItem AutoPlace(string id)
        {
            foreach (bool rot in new[] { false, true })
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (Fits(id, x, y, rot)) return Place(id, x, y, rot);
            return null;
        }

        public int Value { get { int v = 0; foreach (var it in Items) v += it.Def?.Value ?? 0; return v; } }
        public int UsedCells { get { int n = 0; foreach (var it in Items) n += it.W * it.H; return n; } }

        public List<string> Ids() { var l = new List<string>(); foreach (var it in Items) l.Add(it.Id); return l; }

        public void Clear() => Items.Clear();
    }

    /// <summary>판 끝 결과(기록 창): 들고 나온 것 · 그 값 · 잃은 값.</summary>
    public sealed class RunEnd
    {
        public int Floor, KeptValue, LostValue;
        public readonly List<string> Kept = new List<string>();
    }
}
