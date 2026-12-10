using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 유실물(Docs/GDD_TOWER.md 2단계, 사용자 2026-11-29·30): 탑에서 주워 격자 가방(6×4)에 테트리스처럼 넣어 들고 나와 상인에게 판다.
    /// 쓰러지면 가방은 비고 안전 칸(2×1)만 남는다. 귀환석·10층 정복이면 전부. 들고 나온 것은 마을 보관함으로(다음 출근은 빈 가방).
    /// 그림 = ui_loot/&lt;Icon&gt;(Cainos 아이콘을 우리 팔레트로, ArtSource/src/items/loot_icons.py).
    /// 모양 블록(사용자 12-07): Shape가 있으면 바운딩 박스 W×H 안의 일부 칸만 차지하고, 그림 = Art/UI/loot_shapes/loot_&lt;Icon&gt;(칸당 32px).
    /// </summary>
    public sealed class LootDef
    {
        public string Id, Name, Desc, Icon;
        /// <summary>옆 창의 이야기 한 줄(감정하는 보로의 말 등, 임시 — 스토리 세션이 다듬음).</summary>
        public string Story;
        /// <summary>W·H = 바운딩 박스(안 돌린 것).</summary>
        public int W = 1, H = 1, Value;
        /// <summary>0 노말 · 1 희귀 · 2 영웅 · 3 전설(Cardian.Rarity).</summary>
        public int Rarity;
        public int MinFloor = 1, MaxFloor = 10;
        /// <summary>우두머리만 떨어뜨림.</summary>
        public bool BossOnly;
        /// <summary>모양(사용자 12-07 "다양한 블록 모양"): 줄은 '/'로 나누고 'X' = 차지하는 칸 · '.' = 빈 칸. null = W×H 꽉 찬 네모.</summary>
        public string Shape;
        /// <summary>한 칸에 겹칠 수 있는 수(사용자 12-07 "동전처럼 부피가 작은 것은 겹치게"). 1 = 안 겹침.</summary>
        public int MaxStack = 1;
        /// <summary>모양 그림이 아직 없을 때 첫 칸에 작게 그릴 기존 아이콘(ui_loot).</summary>
        public string AltIcon;

        bool[] _mask;

        bool[] Mask
        {
            get
            {
                if (_mask != null) return _mask;
                var m = new bool[Math.Max(1, W * H)];
                if (string.IsNullOrEmpty(Shape)) { for (int i = 0; i < m.Length; i++) m[i] = true; }
                else
                {
                    var rows = Shape.Split('/');
                    for (int y = 0; y < H && y < rows.Length; y++)
                        for (int x = 0; x < W && x < rows[y].Length; x++)
                            m[y * W + x] = rows[y][x] == 'X' || rows[y][x] == 'x';
                }
                return _mask = m;
            }
        }

        /// <summary>차지하는 칸 수(모양이면 'X' 수).</summary>
        public int Cells { get { int n = 0; foreach (var b in Mask) if (b) n++; return n; } }

        /// <summary>안 돌린 모양에서 (x, y) 칸을 차지하나(박스 밖이면 false).</summary>
        public bool Filled(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && Mask[y * W + x];

        /// <summary>돌린 횟수를 0~3으로.</summary>
        public static int Norm(int rot) => ((rot % 4) + 4) % 4;

        /// <summary>rot번(시계 방향 90°씩) 돌린 바운딩 박스.</summary>
        public (int w, int h) SizeAt(int rot) => (Norm(rot) & 1) == 1 ? (H, W) : (W, H);

        /// <summary>
        /// rot번(시계 방향 90°씩) 돌린 뒤 박스 안 (rx, ry) 칸을 차지하나. 시계 방향 한 번 = 원래 (x, y) → (H-1-y, x)(y는 아래로).
        /// </summary>
        public bool FilledAt(int rot, int rx, int ry)
        {
            switch (Norm(rot))
            {
                case 1: return Filled(ry, H - 1 - rx);
                case 2: return Filled(W - 1 - rx, H - 1 - ry);
                case 3: return Filled(W - 1 - ry, rx);
                default: return Filled(rx, ry);
            }
        }

        /// <summary>rot번 돌린 뒤 차지하는 칸(박스 왼쪽 위 기준, 위 줄부터 · 왼쪽부터). [0] = 첫 칸.</summary>
        public List<(int x, int y)> CellsAt(int rot)
        {
            var (w, h) = SizeAt(rot);
            var l = new List<(int x, int y)>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (FilledAt(rot, x, y)) l.Add((x, y));
            return l;
        }
    }

    public static class Loot
    {
        static LootDef D(string id, string name, int w, int h, int value, int rarity, int min, int max, string desc, string icon = null, bool boss = false,
                         string shape = null, int stack = 1, string alt = null)
            => new LootDef { Id = "loot_" + id, Name = name, W = w, H = h, Value = value, Rarity = rarity, MinFloor = min, MaxFloor = max, Desc = desc, Icon = icon ?? id, BossOnly = boss,
                             Shape = shape, MaxStack = Math.Max(1, stack), AltIcon = alt };

        public static readonly LootDef[] All =
        {
            D("copper_coin", "구리 동전", 1, 1, 2, 0, 1, 10, "누군가 흘린 동전. 탑 바깥 시세로 쳐 준다.", stack: 5),
            D("slime_gel", "이끼 점액", 1, 1, 3, 0, 1, 6, "끈적하다. 약초꾼이 고약에 섞는다."),
            D("feather", "잿빛 깃털", 1, 1, 3, 0, 1, 6, "탑 새의 깃. 깃펜 장수가 산다.", stack: 3),
            D("rusty_gear", "녹슨 톱니", 1, 1, 5, 0, 1, 10, "구룩이 좋아하는 물건."),
            D("silver_coin", "옛 은전", 1, 1, 7, 0, 2, 10, "모른힐이 생기기 전의 돈.", stack: 5),
            D("iron_key", "쇠 열쇠", 1, 1, 5, 0, 2, 8, "맞는 문은 이미 없을 것이다."),
            D("monster_eye", "이끼 눈돌", 1, 1, 9, 1, 3, 10, "눈처럼 반짝이는 돌. 들여다보면 마주 보는 것 같다.", stack: 3), // 사용자 11-30: 고블린 눈알 → 이끼 눈돌(정본: 고블린 = 덧쓰인 구룩의 식구)
            D("rune_stone", "룬 돌멩이", 1, 1, 11, 1, 4, 10, "각인이 희미하게 남은 돌."),
            D("pearl", "숲 진주", 1, 1, 15, 1, 5, 10, "샘 바닥에서 자란 흰 알.", stack: 3),
            D("cut_ruby", "다듬은 홍옥", 1, 1, 24, 2, 7, 10, "작아도 가방 한 칸 값은 충분히 한다.", stack: 3),
            D("knife", "부러진 단검", 1, 2, 6, 0, 1, 8, "날은 나갔지만 손잡이가 좋다."),
            D("candle", "녹은 양초", 1, 2, 4, 0, 1, 6, "계단참마다 누군가 켜 두었던 것."),
            D("scroll", "낡은 두루마리", 1, 2, 8, 0, 2, 10, "읽을 수 없는 글. 미렐이 궁금해할지도."),
            D("wine", "오래된 술병", 1, 2, 9, 0, 2, 10, "마개가 아직 단단하다."),
            D("silver_ingot", "은괴", 2, 1, 19, 1, 5, 10, "무거운 만큼 값도 나간다."),
            D("gold_ingot", "금괴", 2, 1, 36, 2, 8, 10, "탑 위층의 누군가가 숨겨 둔 것."),
            D("skull", "짐승 해골", 2, 2, 9, 0, 1, 8, "자리를 많이 차지하지만, 사 가는 수집가가 있다."), // 사용자 11-30: 고블린 해골 → 짐승 해골
            D("old_book", "곰팡이 핀 책", 2, 2, 13, 0, 2, 10, "표지의 금박만으로도 값이 나간다."),
            D("iron_helmet", "녹슨 투구", 2, 2, 17, 1, 4, 10, "옛 경비병의 것. 대장간에서 산다."),
            D("monster_egg", "이끼알", 2, 2, 30, 2, 6, 10, "따뜻하다. 무엇이 나올지는 모른다."),
            D("chest", "작은 보물 상자", 2, 2, 45, 3, 5, 10, "우두머리가 깔고 앉아 있던 상자.", null, true),
            // 모양 블록(사용자 12-07 "다양한 블록 모양 추가, 정사각형 모양보단 비싸게"): 값·층 = 12-07 지시값. alt = 그림이 없을 때 첫 칸에 그릴 기존 아이콘
            D("spear", "부러진 창", 1, 3, 14, 0, 1, 10, "자루가 길어 가방 자리를 꽤 차지한다. 창날은 아직 곧다.", shape: "X/X/X", alt: "knife"),
            D("bone", "짐승 뼈", 2, 2, 9, 0, 1, 8, "크게 굽은 짐승 뼈. 아교 끓이는 집에서 사 간다.", shape: "XX/X.", alt: "skull"),
            D("sickle", "녹슨 낫", 2, 3, 17, 0, 2, 10, "풀 베던 낫인데 왜 탑에 있을까. 날만 세우면 다시 쓴다.", shape: "XX/X./X.", alt: "knife"),
            D("pickaxe", "곡괭이", 3, 3, 26, 1, 3, 10, "자루가 아직 멀쩡하다. 광부들이 반길 물건이다.", shape: "XXX/.X./.X.", alt: "rusty_gear"),
            D("chain", "쇠사슬 뭉치", 3, 2, 20, 1, 3, 10, "단단히 엉켜서 풀리지 않는다. 대장간에서 녹여 쓴다.", shape: ".XX/XX.", alt: "rusty_gear"),
            D("antler", "사슴뿔", 3, 2, 28, 1, 4, 10, "탑에 사슴이 산다는 말은 들은 적이 없다. 장식 장수가 비싸게 산다.", shape: "X.X/XXX", alt: "skull"),
            D("bow", "옛 활", 2, 3, 48, 2, 6, 10, "시위는 끊어졌지만 활대는 아직 곧다. 옛 사냥꾼이 쓰던 것.", shape: "XX/X./XX", alt: "knife"),
        };

        /// <summary>옆 창 이야기 줄(사용자 11-30 "가격 및 스토리 대사"). 문구 = 스토리 세션(11-30, story_tower_text.json).</summary>
        static readonly Dictionary<string, string> Stories = new Dictionary<string, string>
        {
            ["copper_coin"] = "보로: “탑 동전도 바깥 거랑 무게가 똑같아. 누가 찍었는지는 모르지만.”",
            ["slime_gel"] = "헬다: “손에 묻으면 사흘은 가네. 고약 쑤는 집에나 넘기게.”",
            ["feather"] = "보로: “탑 새를 본 사람은 없어. 그런데 깃털은 꼭 계단참에 떨어져 있지.”",
            ["rusty_gear"] = "구룩: “이빨 하나 빠졌네. 그래도 잘 돌아. 돌기만 하면 쓸모는 있는 거야.”",
            ["silver_coin"] = "모아: “옛 장부에 이 무늬가 있어. 모른힐보다 오래된 돈이야.”",
            ["iron_key"] = "도윈: “선배님, 이 열쇠에 맞는 문이 탑 어딘가에 있지 않을까요? 아, 없겠죠?”",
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
            // 모양 블록(사용자 12-07, 임시 — 스토리 세션이 다듬음)
            ["spear"] = "도윈: “선배님, 이거 들고 계단 오르다가 천장에 몇 번이나 부딪혔어요!”",
            ["bone"] = "보로: “국물 낼 뼈는 아니야. 아교 끓이는 집에 넘기면 돼.”",
            ["sickle"] = "헬다: “풀 베던 낫이 탑엔 왜 있는지 모르겠군. 날만 세우면 아직 쓸 만하겠네.”",
            ["pickaxe"] = "구룩: “누가 이걸로 탑을 팠을까? 아래로 팠을까, 위로 팠을까. 크크.”",
            ["chain"] = "토르벤: “엉킨 건 풀면 되지. 고리 하나하나가 다 쓸 만한 쇠라네.”",
            ["antler"] = "미나: “탑 안에 사슴이 산다고? 그럼 풀밭도 있겠네!”",
            ["bow"] = "모아: “옛 장부에 사냥꾼 조합 표시가 있거든. 활대 무늬가 딱 그거야.”",
        };

        public static string StoryOf(LootDef d) => d != null && Stories.TryGetValue(d.Icon, out var s) ? s : null;

        public static LootDef Get(string id) { foreach (var l in All) if (l.Id == id) return l; return null; }

        public static int ValueOf(IEnumerable<string> ids) { int v = 0; foreach (var id in ids) v += Get(id)?.Value ?? 0; return v; }

        /// <summary>
        /// 싸움에서 떨어지는 유실물(사용자 11-30 "일정 확률로 몬스터에게서도"): 쓰러뜨린 적마다 35% + 층×3%(최대 65%)로 하나.
        /// 우두머리는 큰 것(상자·4칸 이상 희귀 이상 — 모양 블록 포함) 하나 + 하나는 꼭.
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

    /// <summary>격자에 놓인 유실물 하나(같은 것이 겹친 무더기일 수 있음): 바운딩 박스 왼쪽 위 칸 · 돌림 · 개수.</summary>
    public sealed class LootItem
    {
        public string Id;
        public int X, Y;
        /// <summary>시계 방향 90°씩 돌린 횟수(0~3, 사용자 12-07). 홀수면 가로↔세로.</summary>
        public int Rot;
        /// <summary>겹친 개수(1~MaxStack, 사용자 12-07). 값·판 끝 보관함은 개수만큼.</summary>
        public int Count = 1;
        LootDef _def;
        public LootDef Def => _def != null && _def.Id == Id ? _def : (_def = Loot.Get(Id));
        public int W => LootGrid.Size(Id, Rot).w;
        public int H => LootGrid.Size(Id, Rot).h;
        /// <summary>이 무더기에 더 얹을 수 있는 수.</summary>
        public int Room => Math.Max(0, (Def?.MaxStack ?? 1) - Count);

        /// <summary>격자 칸 (x, y)를 차지하나(바운딩 박스가 아니라 모양 칸 기준).</summary>
        public bool Covers(int x, int y)
        {
            var d = Def;
            return d == null ? x == X && y == Y : d.FilledAt(Rot, x - X, y - Y);
        }
    }

    /// <summary>테트리스 격자(가방 6×4 · 안전 칸 2×1). 겹치지 않게만 놓는다(모양 칸 기준). 같은 것은 MaxStack까지 한 칸에 겹친다.</summary>
    public sealed class LootGrid
    {
        public readonly int W, H;
        public readonly List<LootItem> Items = new List<LootItem>();

        public LootGrid(int w, int h) { W = w; H = h; }

        /// <summary>rot번 돌린 바운딩 박스. 모르는 id = 1×1.</summary>
        public static (int w, int h) Size(string id, int rot)
        {
            var d = Loot.Get(id);
            return d == null ? (1, 1) : d.SizeAt(rot);
        }

        public static (int w, int h) Size(string id, bool rot) => Size(id, rot ? 1 : 0);

        /// <summary>rot번 돌린 뒤 차지하는 칸(박스 왼쪽 위 기준). [0] = 첫 칸(위 줄 왼쪽부터). 모르는 id = (0,0) 하나.</summary>
        public static List<(int x, int y)> CellsOf(string id, int rot)
        {
            var d = Loot.Get(id);
            return d == null ? new List<(int x, int y)> { (0, 0) } : d.CellsAt(rot);
        }

        /// <summary>집어 든 것의 손잡이 칸 = 첫 칸(커서가 올라간 칸에 이 칸이 놓인다).</summary>
        public static (int x, int y) Anchor(string id, int rot)
        {
            var c = CellsOf(id, rot);
            return c.Count > 0 ? c[0] : (0, 0);
        }

        public LootItem At(int x, int y)
        {
            foreach (var it in Items) if (it.Covers(x, y)) return it;
            return null;
        }

        public bool Fits(string id, int x, int y, bool rot, LootItem ignore = null) => Fits(id, x, y, rot ? 1 : 0, ignore);

        /// <summary>id를 박스 왼쪽 위 (x, y)에 rot번 돌려 놓을 수 있나: 차지하는 칸이 모두 격자 안 · 빈 칸.</summary>
        public bool Fits(string id, int x, int y, int rot, LootItem ignore = null)
        {
            foreach (var (cx, cy) in CellsOf(id, rot))
            {
                int gx = x + cx, gy = y + cy;
                if (gx < 0 || gy < 0 || gx >= W || gy >= H) return false;
                foreach (var it in Items) if (it != ignore && it.Covers(gx, gy)) return false;
            }
            return true;
        }

        /// <summary>그렇게 놓으면 걸리는 물건들(맞바꾸기용, 중복 없음). 격자 밖으로 나가면 null.</summary>
        public List<LootItem> Blockers(string id, int x, int y, int rot)
        {
            var l = new List<LootItem>();
            foreach (var (cx, cy) in CellsOf(id, rot))
            {
                int gx = x + cx, gy = y + cy;
                if (gx < 0 || gy < 0 || gx >= W || gy >= H) return null;
                var it = At(gx, gy);
                if (it != null && !l.Contains(it)) l.Add(it);
            }
            return l;
        }

        public LootItem Place(string id, int x, int y, bool rot) => Place(id, x, y, rot ? 1 : 0);

        /// <summary>새로 놓기. count = 무더기 개수(MaxStack 이하로 넘길 것).</summary>
        public LootItem Place(string id, int x, int y, int rot, int count = 1)
        {
            if (!Fits(id, x, y, rot)) return null;
            var it = new LootItem { Id = id, X = x, Y = y, Rot = LootDef.Norm(rot), Count = Math.Max(1, count) };
            Items.Add(it);
            return it;
        }

        /// <summary>같은 것 무더기 it에 n개까지 얹는다(MaxStack까지). 얹은 수(다른 것·가득이면 0).</summary>
        public int StackOnto(LootItem it, string id, int n)
        {
            if (it == null || it.Id != id || n <= 0 || !Items.Contains(it)) return 0;
            int k = Math.Min(n, it.Room);
            it.Count += k;
            return k;
        }

        public bool Remove(LootItem it) => Items.Remove(it);

        /// <summary>
        /// 같은 것의 덜 찬 무더기를 합친다(사용자 12-09 "겹칠 수 있는 유실물은 알아서 겹쳐지게"): 위 줄·왼쪽 무더기부터 채우고 빈 무더기는 치운다.
        /// 합친 뒤 없어진 무더기 수.
        /// </summary>
        public int Consolidate()
        {
            int gone = 0;
            var order = new List<LootItem>(Items);
            order.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            for (int i = 0; i < order.Count; i++)
            {
                var dst = order[i];
                if (dst.Count <= 0 || dst.Room <= 0) continue;
                for (int j = i + 1; j < order.Count && dst.Room > 0; j++)
                {
                    var src = order[j];
                    if (src.Id != dst.Id || src.Count <= 0) continue;
                    int k = Math.Min(src.Count, dst.Room);
                    dst.Count += k; src.Count -= k;
                    if (src.Count <= 0) { Items.Remove(src); gone++; }
                }
            }
            return gone;
        }

        /// <summary>
        /// 하나 자동으로 넣기: 같은 것 무더기가 덜 찼으면 거기 먼저 얹고(사용자 12-07),
        /// 아니면 빈 곳(돌림 0→3 순, 위 줄부터). 넣은(얹은) 물건, 못 넣으면 null.
        /// </summary>
        public LootItem AutoPlace(string id)
        {
            foreach (var it in Items) if (it.Id == id && it.Room > 0) { it.Count++; return it; }
            for (int rot = 0; rot < 4; rot++)
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (Fits(id, x, y, rot)) return Place(id, x, y, rot);
            return null;
        }

        /// <summary>n개를 하나씩 자동으로(무더기 채우기 먼저). 넣은 수 · last = 마지막으로 넣은 물건.</summary>
        public int AutoPlaceMany(string id, int n, out LootItem last)
        {
            last = null;
            int put = 0;
            for (; put < n; put++)
            {
                var it = AutoPlace(id);
                if (it == null) break;
                last = it;
            }
            return put;
        }

        /// <summary>값 = 물건 값 × 겹친 개수.</summary>
        public int Value { get { int v = 0; foreach (var it in Items) v += (it.Def?.Value ?? 0) * it.Count; return v; } }
        /// <summary>차지한 칸(모양 칸 · 무더기는 한 칸).</summary>
        public int UsedCells { get { int n = 0; foreach (var it in Items) n += it.Def?.Cells ?? 1; return n; } }

        /// <summary>id 목록(무더기는 개수만큼 되풀이 — 판 끝 보관함·값 계산용).</summary>
        public List<string> Ids() { var l = new List<string>(); foreach (var it in Items) for (int i = 0; i < Math.Max(1, it.Count); i++) l.Add(it.Id); return l; }

        public void Clear() => Items.Clear();
    }

    /// <summary>판 끝 결과(기록 창): 들고 나온 것 · 그 값 · 잃은 값.</summary>
    public sealed class RunEnd
    {
        public int Floor, KeptValue, LostValue;
        public readonly List<string> Kept = new List<string>();
    }
}
