using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 탑 로그라이크(Docs/GDD_TOWER.md, 사용자 2026-11-29): 한 판 = 탑 한 번 오르기. 1~10층 시작의 숲, 5층 중간 보스, 10층 보스.
    /// 층은 미리 만든 갈래 지도(tower_a/b/c, 보스 층 tower_boss)에 칸 종류만 판마다 섞는다.
    /// 아티팩트·그 판에 받은 카드는 판이 끝나면 사라진다. 기록 = 도달 층(최고·지난 판).
    /// </summary>
    public enum NodeKind { Start, Enemy, Npc, Event, Boss, Stairs, Chest }

    /// <summary>등급(사용자 11-30): 노말 · 희귀 · 영웅 · 전설 — 아티팩트·유실물 공통.</summary>
    public static class Rarity
    {
        public const int Normal = 0, Rare = 1, Epic = 2, Legend = 3;
        public static readonly string[] Names = { "노말", "희귀", "영웅", "전설" };
        /// <summary>글자색(팔레트 키): 노말 흰 · 희귀 파랑 · 영웅 분홍보라 · 전설 금.</summary>
        public static readonly char[] Cols = { '7', 'B', '8', 'h' };
        public static string Name(int r) => Names[Math.Max(0, Math.Min(3, r))];
        public static char Col(int r) => Cols[Math.Max(0, Math.Min(3, r))];
        /// <summary>굴림 → 등급: 희귀 62+ · 영웅 95+ · 전설 125+(층 ×4, 우두머리 +30을 더한 값).</summary>
        public static int Of(int roll) => roll >= 125 ? Legend : roll >= 95 ? Epic : roll >= 62 ? Rare : Normal;
    }

    public sealed class ArtifactDef
    {
        public string Id, Name, Desc;
        /// <summary>Rarity: 0 노말 · 1 희귀 · 2 영웅 · 3 전설.</summary>
        public int Rarity;
        /// <summary>막기(방어도) 보정은 사용자 11-30 "아티팩트 막기 → HP" 로 없앰. TurnBlock·BattleBlock = 매 턴·싸움 첫 턴 방어도(높은 등급).</summary>
        public int Atk, DmgReduce, MaxHp, ChainFlat, CritChance, CritDamage, TurnBlock, BattleBlock, Magic;
        public float ClashTime;
    }

    public static class Artifacts
    {
        public static readonly ArtifactDef[] All =
        {
            // 노말
            new ArtifactDef { Id = "art_whetstone", Name = "닳은 숫돌", Desc = "공격력 +1", Atk = 1 },
            new ArtifactDef { Id = "art_moss_charm", Name = "이끼 부적", Desc = "최대 HP +6", MaxHp = 6 },
            new ArtifactDef { Id = "art_bark_guard", Name = "나무껍질 덧대기", Desc = "최대 HP +8", MaxHp = 8 },
            new ArtifactDef { Id = "art_old_buckle", Name = "낡은 버클", Desc = "받는 피해 -1", DmgReduce = 1 },
            new ArtifactDef { Id = "art_chain_ring", Name = "사슬 고리 조각", Desc = "사슬 찌르기 피해 +2", ChainFlat = 2 },
            new ArtifactDef { Id = "art_sand_glass", Name = "모래 한 줌", Desc = "경합 시간 +0.3초", ClashTime = 0.3f },
            new ArtifactDef { Id = "art_arrowhead", Name = "부러진 화살촉", Desc = "치명타 확률 +6%", CritChance = 6 },
            // 희귀
            new ArtifactDef { Id = "art_red_leaf", Name = "붉은 잎", Desc = "공격력 +2", Rarity = 1, Atk = 2 },
            new ArtifactDef { Id = "art_root_bead", Name = "뿌리 구슬", Desc = "최대 HP +12", Rarity = 1, MaxHp = 12 },
            new ArtifactDef { Id = "art_stone_skin", Name = "돌가루 주머니", Desc = "최대 HP +10 · 받는 피해 -1", Rarity = 1, MaxHp = 10, DmgReduce = 1 },
            new ArtifactDef { Id = "art_quiet_bell", Name = "소리 없는 방울", Desc = "경합 시간 +0.6초", Rarity = 1, ClashTime = 0.6f },
            new ArtifactDef { Id = "art_obsidian", Name = "흑요석 날", Desc = "치명타 피해 +30%", Rarity = 1, CritDamage = 30 },
            // 영웅
            new ArtifactDef { Id = "art_blank_shard", Name = "흰 돌잎 조각", Desc = "공격력 +3 · 최대 HP +6", Rarity = 2, Atk = 3, MaxHp = 6 },
            new ArtifactDef { Id = "art_ordin_thread", Name = "남색 실 한 올", Desc = "받는 피해 -2", Rarity = 2, DmgReduce = 2 },
            new ArtifactDef { Id = "art_gold_edge", Name = "금빛 칼끝", Desc = "치명타 확률 +8% · 치명타 피해 +25%", Rarity = 2, CritChance = 8, CritDamage = 25 },
            new ArtifactDef { Id = "art_root_ward", Name = "뿌리 결계", Desc = "싸움마다 첫 턴 방어도 +10", Rarity = 2, BattleBlock = 10 },
            // 전설
            new ArtifactDef { Id = "art_moss_shell", Name = "이끼 껍데기", Desc = "매 턴 시작에 방어도 +4", Rarity = 3, TurnBlock = 4 },
            new ArtifactDef { Id = "art_ordin_seal", Name = "오르딘의 각인", Desc = "공격력 +2 · 치명타 확률 +10% · 치명타 피해 +30%", Rarity = 3, Atk = 2, CritChance = 10, CritDamage = 30 },
        };

        public static ArtifactDef Get(string id) { foreach (var a in All) if (a.Id == id) return a; return null; }

        /// <summary>셋 중 하나 고르기 후보: 층이 오를수록(보스면 한 단 더) 높은 등급이 잘 나온다. 같은 것은 한 번만.</summary>
        public static List<ArtifactDef> Offer(Rng rng, int floor, bool boss, int n = 3)
        {
            var pool = new List<ArtifactDef>(All);
            var l = new List<ArtifactDef>();
            for (int k = 0; k < n && pool.Count > 0; k++)
            {
                int want = Cardian.Rarity.Of(rng.Range(0, 100) + floor * 4 + (boss ? 30 : 0));
                List<ArtifactDef> cands = null;
                for (int r = want; r >= 0 && (cands == null || cands.Count == 0); r--) { int rr = r; cands = pool.FindAll(a => a.Rarity == rr); }
                if (cands == null || cands.Count == 0) cands = pool;
                var pick = cands[rng.Range(0, cands.Count)];
                l.Add(pick);
                pool.Remove(pick);
            }
            return l;
        }
    }

    // ───────────── 글 이벤트 · NPC 만남(문구 = 스토리 세션 11-30 story_tower_text.json, 효과·값은 메인) ─────────────

    /// <summary>Story = 탑 출근판 곁가지 줍기(Card 칸에 이벤트 id, TowerStory.Pick).</summary>
    public enum EventEffect { None, Heal, HealFull, Hurt, MaxHp, Card, Artifact, HurtForArtifact, HurtForCard, Loot, HurtForLoot, Story }

    public sealed class EventChoice
    {
        public string Label, Result;
        public EventEffect Effect;
        public int Value;
        public string Card;
    }

    public sealed class TowerEvent
    {
        public string Id, Title, Npc;
        public string[] Lines;
        public EventChoice[] Choices;
    }

    public static class TowerEvents
    {
        static EventChoice C(string label, EventEffect e, int v = 0, string result = null, string card = null) => new EventChoice { Label = label, Effect = e, Value = v, Result = result, Card = card };

        /// <summary>글 이벤트(NPC 없이 글로만, 카드 보상이 나오는 곳).</summary>
        public static readonly TowerEvent[] Text =
        {
            new TowerEvent { Id = "ev_fallen_pack", Title = "버려진 패첩", Lines = new[] { "이끼 낀 바위 틈에 패첩 하나가 끼어 있다.", "가죽끈이 반쯤 삭았다. 주인은 없다." },
                Choices = new[] { C("패를 한 장 꺼낸다", EventEffect.Card, 0, "손에 익은 형이 새겨진 패다."), C("겉주머니를 뒤진다", EventEffect.Loot, 1, "묵직한 것이 손에 걸렸다."), C("그대로 둔다", EventEffect.None, 0, "주인이 찾으러 올지도 모른다.") } },
            new TowerEvent { Id = "ev_lost_satchel", Title = "주인 잃은 짐꾸러미", Lines = new[] { "계단참 구석, 가시덤불에 짐꾸러미가 걸려 있다.", "먼저 오른 누군가가 두고 간 것 같다." },
                Choices = new[] { C("손 닿는 데만 뒤진다", EventEffect.Loot, 2, "쓸 만한 것이 몇 개 나왔다."), C("덤불째 끌어낸다(HP -6)", EventEffect.HurtForLoot, 3, "손등이 긁혔지만, 통째로 얻었다."), C("손대지 않는다", EventEffect.None, 0, "주인이 돌아올지도 모른다.") } },
            new TowerEvent { Id = "ev_spring", Title = "맑은 샘", Lines = new[] { "돌계단 옆에 맑은 샘이 고여 있다.", "물소리가 층을 울린다." },
                Choices = new[] { C("물을 마신다", EventEffect.Heal, 12, "목이 시원하다. 기운이 돈다."), C("바닥을 더듬는다", EventEffect.Loot, 1, "차가운 물속에서 무언가 집혔다."), C("그냥 지나간다", EventEffect.None, 0, "물소리가 등 뒤로 멀어진다.") } },
            new TowerEvent { Id = "ev_carved_wall", Title = "새겨진 벽", Lines = new[] { "벽에 칼자국으로 새긴 형이 남아 있다.", "따라 그으면 손이 베일 듯 날카롭다." },
                Choices = new[] { C("손끝으로 따라 긋는다(HP -6)", EventEffect.HurtForCard, 6, "피가 맺혔지만, 형이 손에 남았다."), C("눈으로만 본다", EventEffect.None, 0, "눈으로 익히기엔 너무 빠른 형이다.") } },
            new TowerEvent { Id = "ev_red_root", Title = "붉은 뿌리", Lines = new[] { "바닥을 뚫고 붉은 뿌리가 솟아 있다.", "만지면 따뜻하다." },
                Choices = new[] { C("뿌리에 손을 얹는다", EventEffect.MaxHp, 5, "몸이 조금 단단해진 것 같다."), C("칼끝으로 쪼갠다(HP -8)", EventEffect.HurtForArtifact, 8, "뿌리가 움찔했다. 안에서 무언가 굴러 나왔다.") } },
            new TowerEvent { Id = "ev_echo", Title = "울리는 계단참", Lines = new[] { "위층에서 누군가의 발소리가 울린다.", "그러나 아무도 내려오지 않는다." },
                Choices = new[] { C("귀를 기울인다", EventEffect.Card, 0, "발소리의 박자가 칼의 결처럼 들렸다."), C("서둘러 지나간다", EventEffect.Heal, 4, "숨을 고르며 걸었다.") } },
        };

        /// <summary>NPC 만남(랜덤 인카운터): 탑 안에서 만나는 사람들.</summary>
        public static readonly TowerEvent[] Npc =
        {
            new TowerEvent { Id = "npc_dowin", Npc = "dowin", Title = "도윈", Lines = new[] { "선배님! 짐꾼 도윈, 여기까지 따라왔습니다!", "불 피워 놨어요. 좀 쉬었다 가세요." },
                Choices = new[] { C("불가에서 쉰다", EventEffect.HealFull, 0, "몸이 다 풀렸다."), C("주운 걸 받는다", EventEffect.Loot, 1, "도윈이 짐 속에서 하나 꺼내 줬다."), C("먼저 간다", EventEffect.None, 0, "“넵! 조심하세요, 선배님!”") } },
            new TowerEvent { Id = "npc_mirel", Npc = "mirel", Title = "미렐", Lines = new[] { "아, 리에트 씨! 이 층 각인을 적던 참이에요.", "시험작인데, 패 한 장 새겨 드릴까요?" },
                Choices = new[] { C("새겨 달라고 한다", EventEffect.Card, 0, "선이 곧은 패를 받았다."), C("괜찮다고 한다", EventEffect.None, 0, "“그럼 다음에요!”") } },
            new TowerEvent { Id = "npc_guruk", Npc = "guruk", Title = "구룩", Lines = new[] { "탑 안에서도 장사는 하지. 하나 사 갈래?", "돈은 됐고, 내 등짐 좀 위층까지 들어 줘." },
                Choices = new[] { C("물건을 고른다(HP -8)", EventEffect.HurtForArtifact, 8, "등짐을 날라 주고, 이상한 물건을 받았다."), C("잡동사니를 받는다(HP -6)", EventEffect.HurtForLoot, 2, "등짐을 날라 주고, 보따리째 받았다."), C("사양한다", EventEffect.None, 0, "“흥, 다음엔 사.”") } },
            new TowerEvent { Id = "npc_mina", Npc = "mina", Title = "미나", Lines = new[] { "출근길 도시락 배달이야! 탑 안까진 처음이네.", "식기 전에 먹어. 진짜로, 지금 당장." },
                Choices = new[] { C("지금 먹는다", EventEffect.Heal, 18, "따뜻하다. 힘이 난다."), C("아껴 둔다", EventEffect.MaxHp, 3, "주머니가 든든하다."), C("주운 걸 받는다", EventEffect.Loot, 1, "미나가 주머니에서 반짝이는 걸 꺼냈다.") } },
        };

        /// <summary>
        /// 곁가지 글 이벤트(대본 08 9절, 사용자 ⚑3 "탑 안 한 번뿐인 글 이벤트로"): 맡은 판에만 TowerStory.Inject가 칸 하나를 바꾼다.
        /// 그대로 두면 다음 판에 또 나온다.
        /// </summary>
        public static readonly TowerEvent[] Story =
        {
            new TowerEvent { Id = TowerStory.EvToolbox, Title = "버려진 벌목 수레", Lines = new[] { "이끼 덮인 수레 옆에 연장 상자.", "뚜껑에 이름이 둘. 하나는 흐리다." },
                Choices = new[] { C("상자를 챙긴다", EventEffect.Story, 0, "뚜껑에 이름이 둘. 하나는 토르벤. 하나는 흐려서 안 읽혀.", TowerStory.EvToolbox),
                                  C("그대로 둔다", EventEffect.None, 0, "수레는 그대로 두었다. 어디 안 간다.") } },
            new TowerEvent { Id = TowerStory.EvDewcap, Title = "샘가 이슬갓", Lines = new[] { "그늘진 샘가에 이슬갓이 돋았다.", "갓마다 이슬이 맺혔다." },
                Choices = new[] { C("세 송이 딴다", EventEffect.Story, 0, "이슬갓. 수프 한 그릇 몫.", TowerStory.EvDewcap),
                                  C("지나간다", EventEffect.None, 0, "이슬갓은 다음에 따기로 했다.") } },
            // 2부(09 11-1 · 11-2 · 11-3): 나무꾼의 도끼 · 솜털이, 또 · 벽화 귀퉁이(한 번)
            new TowerEvent { Id = TowerStory2.EvAxe, Title = "베다 만 그루터기", Lines = new[] { "붉은 잎 깔린 비탈에 베다 만 그루터기.", "도끼 하나가 박힌 채 이끼가 앉았다." },
                Choices = new[] { C("도끼와 가지를 챙긴다", EventEffect.Story, 0, "자루의 이름은 지워져 읽을 수 없다.", TowerStory2.EvAxe),
                                  C("그대로 둔다", EventEffect.None, 0, "그루터기는 그대로 두었다. 어디 안 간다.") } },
            new TowerEvent { Id = TowerStory2.EvSheep, Title = "위를 보는 양", Lines = new[] { "고블린 둘이 양 한 마리를 에워쌌다.", "양은 아랑곳없이 위쪽만 보고 서 있다." },
                Choices = new[] { C("쫓아낸다(HP -8)", EventEffect.Story, 0, "솜털이를 안고 내려가기로 했다.", TowerStory2.EvSheep),
                                  C("지나간다", EventEffect.None, 0, "솜털이는 다음에 데려가기로 했다.") } },
            new TowerEvent { Id = TowerStory2.EvCarriers, Title = "벽화 귀퉁이", Lines = new[] { "벽화 아래 귀퉁이에 작은 그림.", "등짐 진 이들이 돌잎을 나른다." },
                Choices = new[] { C("들여다본다", EventEffect.Story, 0, "귀가 뾰족한 이들이다.", TowerStory2.EvCarriers),
                                  C("지나간다", EventEffect.None, 0, "벽화는 위로 계속 이어진다.") } },
        };

        // ── 2부(09 11-3 · 11-4): 11층부터 만남 = 구룩·미나(2부판), 글 이벤트 = 공통 + 층대 것 ──
        public static readonly TowerEvent[] Npc2 =
        {
            new TowerEvent { Id = "npc_guruk_2", Npc = "guruk", Title = "구룩", Lines = new[] { "여기까지 장사하러 왔지. 하나 사 갈래?", "붉은 잎 밑에선 물건이 잘 안 썩더라고." },
                Choices = new[] { C("물건을 고른다(HP -8)", EventEffect.HurtForArtifact, 8, "등짐을 날라 주고, 이상한 물건을 받았다."), C("잡동사니를 받는다(HP -6)", EventEffect.HurtForLoot, 2, "등짐을 날라 주고, 보따리째 받았다."), C("사양한다", EventEffect.None, 0, "“흥, 다음엔 사.”") } },
            new TowerEvent { Id = "npc_mina_2", Npc = "mina", Title = "미나", Lines = new[] { "도시락 배달, 오늘은 좀 멀리 왔어.", "아가씨 것도 있으니까 둘이 나눠 먹어." },
                Choices = new[] { C("지금 먹는다", EventEffect.Heal, 18, "따뜻하다. 힘이 난다."), C("아껴 둔다", EventEffect.MaxHp, 3, "주머니가 든든하다."), C("주운 걸 받는다", EventEffect.Loot, 1, "미나가 주머니에서 반짝이는 걸 꺼냈다.") } },
        };

        /// <summary>11~15층(뿌리 길 · 붉은 나무) 글 이벤트.</summary>
        public static readonly TowerEvent[] TextRoot =
        {
            new TowerEvent { Id = "ev_leaf_fall", Title = "바람 없는 잎", Lines = new[] { "바람이 없는데 붉은 잎이 떨어진다.", "잎마다 결이 또렷하다." },
                Choices = new[] { C("잎을 줍는다", EventEffect.Card, 0, "잎맥이 칼의 결처럼 보였다."), C("그냥 지나간다", EventEffect.Heal, 4, "잎 밟는 소리만 따라왔다.") } },
            new TowerEvent { Id = "ev_old_camp", Title = "식은 모닥불 자리", Lines = new[] { "돌 셋을 둘러 놓은 모닥불 자리.", "재는 오래전에 식었다." },
                Choices = new[] { C("불을 다시 지핀다", EventEffect.Heal, 10, "잠깐 몸을 녹였다."), C("재를 헤집는다", EventEffect.Loot, 1, "재 밑에서 쓸 만한 것이 나왔다.") } },
        };

        /// <summary>16~19층(벽화 계단) 글 이벤트.</summary>
        public static readonly TowerEvent[] TextRuin =
        {
            new TowerEvent { Id = "ev_glyph_stone", Title = "깨어나는 각인석", Lines = new[] { "벽에 박힌 각인석이 깜박인다.", "손을 대면 푸른빛이 번진다." },
                Choices = new[] { C("손을 댄다", EventEffect.MaxHp, 5, "푸른빛이 손끝에서 몸으로 번졌다."), C("빼낸다(HP -8)", EventEffect.HurtForArtifact, 8, "돌이 빠지며 손등을 긁었다."), C("그대로 둔다", EventEffect.None, 0, "빛이 천천히 잦아든다.") } },
        };

        /// <summary>그 층에서 고를 글 이벤트: 1부 = 공통, 11~15 = 공통 + 뿌리 길, 16~ = 공통 + 벽화 계단.</summary>
        public static List<TowerEvent> TextFor(int floor)
        {
            var l = new List<TowerEvent>(Text);
            if (floor > Tower.TopFloor) l.AddRange(floor <= 15 ? TextRoot : TextRuin);
            return l;
        }

        /// <summary>한 번뿐인 곁가지 이벤트인가(TowerStory.Put이 다른 곁가지 칸을 덮지 않게).</summary>
        public static bool IsStory(string id) { foreach (var e in Story) if (e.Id == id) return true; return false; }

        public static TowerEvent Get(string id)
        {
            foreach (var e in Story) if (e.Id == id) return e;
            foreach (var e in Text) if (e.Id == id) return e;
            foreach (var e in TextRoot) if (e.Id == id) return e;
            foreach (var e in TextRuin) if (e.Id == id) return e;
            foreach (var e in Npc) if (e.Id == id) return e;
            foreach (var e in Npc2) if (e.Id == id) return e;
            return null;
        }

        /// <summary>(예전) 무작위 카드 하나 — 지금은 Tower.OfferCards 셋 중 하나를 쓴다. GiveCard(r, null)만 이걸 쓴다.</summary>
        public static readonly string[] CardPool = { "slash", "chain_thrust", "arcane_slash", "hone", "rune", "guard", "potion", "parry", "chain_hook", "deft_parry" };
    }

    // ───────────── 한 판 ─────────────

    /// <summary>지금 오르고 있는 한 판(저장하지 않음 — 판 중에 끄면 그 판은 끝난 것으로).</summary>
    public sealed class TowerRun
    {
        public int Floor = 1;
        public string At = "start";                                   // 지금 선 칸(지도 물건 id)
        public readonly List<string> Visited = new List<string>();    // 이 층에서 지나온 칸
        public readonly Dictionary<string, NodeKind> Kinds = new Dictionary<string, NodeKind>();
        public readonly Dictionary<string, string> Content = new Dictionary<string, string>(); // 칸 → 싸움 id · 이벤트 id
        public readonly Dictionary<string, EncounterDef> Fights = new Dictionary<string, EncounterDef>(); // 적·보스 칸의 싸움(층을 정할 때 미리)
        public readonly HashSet<string> Done = new HashSet<string>(); // 끝낸 칸(이긴 싸움 · 본 이벤트)
        public readonly List<string> Artifacts = new List<string>();
        public readonly List<string> Cards = new List<string>();      // 이 판에서 받은 카드(덱에 더해 씀)
        public int Seed;
        public Rng Rng;
        public int Kills, Events;
        public string Layout;
        /// <summary>유실물 가방(6×4) · 안전 칸(2×1, 쓰러져도 남음) · 주웠지만 아직 가방에 안 넣은 것(창을 닫으면 버림).</summary>
        public readonly LootGrid Bag = new LootGrid(Tower.BagW, Tower.BagH);
        public readonly LootGrid Safe = new LootGrid(Tower.SafeW, Tower.SafeH);
        public readonly List<string> Pending = new List<string>();
        /// <summary>남은 카드 고르기(이벤트·5층 우두머리 → 셋 중 하나, 사용자 11-30).</summary>
        public int CardPicks;
        /// <summary>이 판에 한 번만 일어나는 일(곁가지 이벤트를 넣었는지 등).</summary>
        public readonly HashSet<string> Flags = new HashSet<string>();
    }

    public static class Tower
    {
        public const int TopFloor = 10;      // 1부(시작의 숲) 꼭대기
        public const int Part2Top = 20;      // 2부(붉은 나무 · 유적) 꼭대기(09 ⚑1 A)
        public const string Part2Flag = "tower_open_2"; // 10층 위 안개가 열림(2부 이야기가 켬)
        public const float StairHeal = 0.2f;
        /// <summary>보물상자에 아티팩트(셋 중 하나)가 들 확률 %(12-02 사용자: 일반 적 = 카드, 아티팩트는 우두머리·보물상자·일부 이벤트에서만).</summary>
        public const int ChestArtifactPct = 40;

        /// <summary>
        /// 층별 적 세기(사용자 12-02 난이도 곡선: 1~3 아주 쉽게 · 4~10 적당히 어렵게 · 10~15 어렵게 · 15~20 아주 어렵게).
        /// [층] = 체력 배수 · 공격 더함. 수치는 Editor/BalanceSim으로 맞춘다(Docs/balance/).
        /// </summary>
        /// 시뮬레이션(마을 성장 · 보통 손, Docs/balance/sim_after.md): 3층까지 거의 안 쓰러짐 · 10층 넘김 약 76% · 15층 넘김 약 42% · 20층 정복 약 9%.
        /// 16층(돌문 안)부터 한 단 크게 뛴다.
        public static readonly float[] FoeHpCurve = { 1f, 1f, 1f, 1.05f, 1.15f, 1.25f, 1.3f, 1.35f, 1.42f, 1.5f, 1.6f, 1.9f, 2f, 2.1f, 2.2f, 2.3f, 3.6f, 4f, 4.4f, 4.8f, 4.4f };
        public static readonly int[] FoeAtkCurve = { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 3, 3, 4, 4, 4, 9, 10, 11, 12, 10 };
        public static float FoeHp(int f) => FoeHpCurve[Math.Max(1, Math.Min(FoeHpCurve.Length - 1, f))];
        public static int FoeAtk(int f) => FoeAtkCurve[Math.Max(1, Math.Min(FoeAtkCurve.Length - 1, f))];
        public const string Entrance = "mornhill";
        public const float EntranceX = 24f, EntranceY = 3f; // 숲 어귀(탑 입구) 안쪽 — 귀환석이 떨어뜨리는 곳
        public static readonly string[] Layouts = { "tower_a", "tower_b", "tower_c" };
        public static readonly string[] RedLayouts = { "tower_red_a", "tower_red_b", "tower_red_c" };    // 11~14층 뿌리 길(09 ⚑5 A: 숲 틀 + 붉은 잎)
        public static readonly string[] RuinLayouts = { "tower_ruin_a", "tower_ruin_b", "tower_ruin_c" }; // 16~19층 벽화 계단(옛 회랑 타일)
        public const string RedTreeLayout = "tower_redtree", YardLayout = "tower_yard";                     // 15층 붉은 나무 · 20층 지킴의 마당(보스 틀)
        public const int BagW = 6, BagH = 4, SafeW = 2, SafeH = 1;

        /// <summary>이번 판에 오를 수 있는 꼭대기: 안개가 열리기 전엔 10층, 열린 뒤엔 2부 꼭대기.</summary>
        public static int Top(GameState s) => s != null && s.Flags.Contains(Part2Flag) ? Part2Top : TopFloor;
        public static bool IsRuin(int f) => f > TopFloor;
        public static bool IsBossFloor(int f) => f == 5 || f == 10 || f == 15 || f == 20; // 15 = 나무를 보고 선 것들 · 20 = 문지기 석상(09 ⚑1 A)
        public static bool IsTowerMap(string map) => map != null && map.StartsWith("tower_", StringComparison.Ordinal);

        public static TowerRun Begin(GameState s, int seed)
        {
            var r = new TowerRun { Seed = seed, Rng = new Rng(seed) };
            s.Run = r;
            s.Hp = s.MaxHp;
            s.TowerRuns++;
            PlanFloor(s, 1);
            return r;
        }

        /// <summary>층을 정한다: 지도 틀 고르기 + 칸마다 종류·내용. nodes = (칸 id, 다음 칸들) — 지도 JSON에서 읽어 넘긴다.</summary>
        public static void PlanFloor(GameState s, int floor)
        {
            var r = s.Run;
            r.Floor = floor;
            r.At = "start";
            r.Visited.Clear();
            r.Kinds.Clear();
            r.Content.Clear();
            r.Fights.Clear();
            r.Done.Clear();
            var pool = floor > 15 ? RuinLayouts : floor > TopFloor ? RedLayouts : Layouts;
            r.Layout = floor == 15 ? RedTreeLayout : floor >= Part2Top ? YardLayout : IsBossFloor(floor) ? "tower_boss" : pool[r.Rng.Range(0, pool.Length)];
        }

        /// <summary>
        /// 칸 종류 섞기(지도를 읽은 뒤 한 번): 적 ≈ 45% · NPC ≈ 20% · 글 이벤트 ≈ 20% · 보물상자 ≈ 15%. 갈래마다 적이 하나는 있게,
        /// 보스 층은 가운데 칸이 보스. 시작·계단 칸은 그대로.
        /// </summary>
        public static void AssignKinds(TowerRun r, IList<string> nodeIds)
        {
            if (r.Kinds.Count > 0) return;
            int i = 0;
            foreach (var id in nodeIds)
            {
                if (id == "start") { r.Kinds[id] = NodeKind.Start; continue; }
                if (id == "stairs") { r.Kinds[id] = NodeKind.Stairs; continue; }
                NodeKind k;
                if (IsBossFloor(r.Floor)) k = NodeKind.Boss;
                else
                {
                    int roll = r.Rng.Range(0, 100);
                    k = roll < 45 ? NodeKind.Enemy : roll < 65 ? NodeKind.Npc : roll < 85 ? NodeKind.Event : NodeKind.Chest; // 보물상자 15%(사용자 11-30)
                    if (i == 0 && k != NodeKind.Enemy) k = NodeKind.Enemy; // 층의 첫 칸 하나는 적(빈 층 방지)
                }
                r.Kinds[id] = k;
                r.Content[id] = ContentFor(r, k);
                if (k == NodeKind.Enemy || k == NodeKind.Boss) r.Fights[id] = Fight(r, k);
                i++;
            }
        }

        static string ContentFor(TowerRun r, NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Enemy: return "tower_fight";
                case NodeKind.Boss: return "tower_boss_" + r.Floor;
                case NodeKind.Npc: { var p = IsRuin(r.Floor) ? TowerEvents.Npc2 : TowerEvents.Npc; return p[r.Rng.Range(0, p.Length)].Id; }
                case NodeKind.Event: { var p = TowerEvents.TextFor(r.Floor); return p[r.Rng.Range(0, p.Count)].Id; }
                case NodeKind.Chest: return "tower_chest";
            }
            return null;
        }

        /// <summary>
        /// 층의 싸움: 층이 오를수록 무리(1→2→3마리)·체력·공격이 오른다. 5층 = 이끼 덩치 무리 우두머리, 10층 = 녹슨 이빨(고블린 우두머리).
        /// </summary>
        public static EncounterDef Fight(TowerRun r, NodeKind k)
        {
            int f = r.Floor;
            float hp = FoeHp(f);
            int atk = FoeAtk(f);
            if (IsRuin(f)) return RuinFight(r, k, hp, atk);
            if (k == NodeKind.Boss)
            {
                var boss = f >= 10
                    ? new EncounterDef("tower_boss_10", 0, Scale(Enemies.RustTooth, hp, atk), Scale(Enemies.MossGoblin, hp, atk), Scale(Enemies.MossGoblin, hp, atk)) { Bg = "forest_bg" } // 녹슨 이빨 + 졸개 둘 = 빈 패 세 장(사용자 ⚑1)
                    : new EncounterDef("tower_boss_5", 0, Scale(Enemies.MossGoblinBig, 1.6f * hp, atk + 1), Scale(Enemies.SlingGoblin, hp, atk)) { Bg = "forest_bg" };
                return boss;
            }
            // 시작의 숲(1~10층) 몬스터: 고블린 무리 + 이끼 슬라임·가시 슬라임·이끼 늑대(사용자 11-30 "숲 테마 몬스터 더")
            var pool = f <= 2 ? new[] { Enemies.MossGoblin, Enemies.MossGoblinSmall, Enemies.MossSlime }
                     : f <= 4 ? new[] { Enemies.MossGoblin, Enemies.MossGoblinSmall, Enemies.SlingGoblin, Enemies.MossSlime, Enemies.MossWolf }
                     : f <= 7 ? new[] { Enemies.MossGoblin, Enemies.SlingGoblin, Enemies.MossGoblinBig, Enemies.MossWolf, Enemies.ThornSlime, Enemies.GearRat }
                     : new[] { Enemies.MossGoblinBig, Enemies.SlingGoblin, Enemies.MossWolf, Enemies.ThornSlime, Enemies.Stander };
            int n = f <= 2 ? 1 : f <= 4 ? 1 + r.Rng.Range(0, 2) : 2 + r.Rng.Range(0, 2);
            n = Math.Min(3, Math.Max(1, n));
            var foes = new EnemyDef[n];
            for (int i = 0; i < n; i++) foes[i] = Scale(pool[r.Rng.Range(0, pool.Length)], hp, atk);
            return new EncounterDef("tower_fight", 0, foes) { Bg = "forest_bg" }; // 10층까지는 숲(유적 배경은 10층 뒤)
        }

        /// <summary>
        /// 11층~(09 2절 · ⚑5 A): 11~14 뿌리 길 = 큰 이끼 고블린·투석·이끼 늑대·가시 슬라임·서 있는 놈(숲 배경),
        /// 15 = 나무를 보고 선 것들(이끼 덩치 + 이끼 고블린 + 투석), 16~19 벽화 계단 = 톱니쥐·서 있는 놈·가시 슬라임·큰 이끼 고블린
        /// (16·17 지하 · 18·19 회랑 배경), 20 = 문지기 석상(체력제, ⚑3 B).
        /// </summary>
        static EncounterDef RuinFight(TowerRun r, NodeKind k, float hp, int atk)
        {
            int f = r.Floor;
            if (k == NodeKind.Boss)
                return f >= Part2Top
                    ? new EncounterDef("tower_boss_" + f, 0, Scale(Enemies.GateStatueTw, hp, atk)) { Bg = "yard_bg" }
                    : new EncounterDef("tower_boss_" + f, 0, Scale(Enemies.MossGoblinBig, 1.6f * hp, atk + 1), Scale(Enemies.MossGoblin, hp, atk), Scale(Enemies.SlingGoblin, hp, atk)) { Bg = "forest_bg" };
            bool ruin = f > 15;
            var pool = !ruin ? new[] { Enemies.MossGoblinBig, Enemies.SlingGoblin, Enemies.MossWolf, Enemies.ThornSlime, Enemies.Stander }
                             : new[] { Enemies.GearRat, Enemies.Stander, Enemies.ThornSlime, Enemies.MossGoblinBig };
            int n = 2 + r.Rng.Range(0, 2);
            var foes = new EnemyDef[n];
            for (int i = 0; i < n; i++) foes[i] = Scale(pool[r.Rng.Range(0, pool.Length)], hp, atk);
            return new EncounterDef("tower_fight", 0, foes) { Bg = !ruin ? "forest_bg" : f <= 17 ? "cellar_bg" : "colonnade_bg" };
        }

        /// <summary>적 능력치를 층에 맞게(같은 이름·그림·버릇, 체력 ×hp, 공격 +atk). 은화는 없다(탑의 돈 = 유실물, 2단계).</summary>
        public static EnemyDef Scale(EnemyDef d, float hp, int atk)
        {
            var e = new EnemyDef(d.Id, d.Name, Math.Max(1, (int)Math.Round(d.MaxHp * hp)), d.AtkMin + atk, d.AtkMax + atk, 0, 0)
            {
                Habit = d.Habit, Art = d.Art, ArtAlt = d.ArtAlt, TintR = d.TintR, TintG = d.TintG, TintB = d.TintB,
                Ranged = d.Ranged, ClashKeys = d.ClashKeys, Statue = d.Statue, Trial = d.Trial,
            };
            return e;
        }

        /// <summary>아티팩트를 모두 더한 보정(장비 보정에 더해 전투로).</summary>
        public static HeroGear Gear(TowerRun r) => r == null ? new HeroGear() : GearOf(r.Artifacts);

        /// <summary>아티팩트 id 목록의 보정 합(탑 · 카드 시험장).</summary>
        public static HeroGear GearOf(IEnumerable<string> ids)
        {
            var g = new HeroGear();
            if (ids == null) return g;
            foreach (var id in ids)
            {
                var a = Artifacts.Get(id);
                if (a == null) continue;
                g.Atk += a.Atk; g.DmgReduce += a.DmgReduce; g.MaxHp += a.MaxHp; g.ChainFlat += a.ChainFlat; g.ClashTime += a.ClashTime;
                g.CritChance += a.CritChance; g.CritDamage += a.CritDamage; g.TurnBlock += a.TurnBlock; g.BattleBlock += a.BattleBlock;
                g.Magic += a.Magic;
            }
            return g;
        }

        /// <summary>이 판의 덱 = 마을 덱 + 이 판에 받은 카드.</summary>
        public static List<string> Deck(GameState s)
        {
            var d = new List<string>(s.Deck);
            if (s.Run != null) d.AddRange(s.Run.Cards);
            return d;
        }

        public static void Visit(TowerRun r, string node) { r.At = node; if (!r.Visited.Contains(node)) r.Visited.Add(node); }

        /// <summary>글 이벤트·NPC 선택의 결과를 적용. 받은 카드·아티팩트 id(없으면 null)를 돌려준다.</summary>
        public static string Apply(GameState s, EventChoice c)
        {
            var r = s.Run;
            switch (c.Effect)
            {
                case EventEffect.Heal: s.Hp = Math.Min(s.MaxHp, s.Hp + c.Value); break;
                case EventEffect.HealFull: s.Hp = s.MaxHp; break;
                case EventEffect.Hurt: s.Hp = Math.Max(1, s.Hp - c.Value); break;
                case EventEffect.MaxHp: s.RunMaxHp += c.Value; s.Hp += c.Value; break;
                case EventEffect.Card: if (c.Card != null) return GiveCard(r, c.Card); r.CardPicks++; return "cardpick";
                case EventEffect.HurtForCard: s.Hp = Math.Max(1, s.Hp - c.Value); if (c.Card != null) return GiveCard(r, c.Card); r.CardPicks++; return "cardpick";
                case EventEffect.Artifact: return GiveArtifact(r, null);
                case EventEffect.HurtForArtifact: s.Hp = Math.Max(1, s.Hp - c.Value); return GiveArtifact(r, null);
                case EventEffect.Loot: return GiveLoot(r, Math.Max(1, c.Value));
                case EventEffect.HurtForLoot: s.Hp = Math.Max(1, s.Hp - 6); return GiveLoot(r, Math.Max(1, c.Value));
                case EventEffect.Story: return TowerStory.Pick(s, c.Card);
            }
            return null;
        }

        public static string GiveCard(TowerRun r, string id)
        {
            if (r == null) return null;
            id = id ?? TowerEvents.CardPool[r.Rng.Range(0, TowerEvents.CardPool.Length)];
            r.Cards.Add(id);
            return id;
        }

        /// <summary>
        /// 카드 셋 중 하나(사용자 11-30, Docs/CARD_TREES.md 5절): 지금 덱(+이 판 카드)에 가장 많은 갈래 1장 + 다른 두 갈래 1장씩.
        /// 등급은 층이 오를수록(우두머리면 bonus만큼 더) 높게 — 그 등급이 그 갈래에 없으면 아래 등급.
        /// </summary>
        public static List<CardDef> OfferCards(GameState s, Rng rng, int floor, int bonus = 0)
        {
            var count = new int[4];
            foreach (var id in Deck(s)) { var c = Cards.Get(id); if (c != null) count[(int)c.Tree]++; }
            var trees = new List<CardTree> { CardTree.Warrior, CardTree.Arcane, CardTree.Chain };
            for (int i = trees.Count - 1; i > 0; i--) { int j = rng.Range(0, i + 1); (trees[i], trees[j]) = (trees[j], trees[i]); } // 같으면 무작위
            trees.Sort((a, b) => count[(int)b].CompareTo(count[(int)a]));
            var l = new List<CardDef>();
            foreach (var t in trees)
            {
                int want = Cardian.Rarity.Of(rng.Range(0, 100) + floor * 4 + bonus);
                CardDef pick = null;
                for (int r = want; r >= 0 && pick == null; r--)
                {
                    var c = new List<CardDef>();
                    foreach (var d in Cards.All) if (d.Tree == t && d.Rarity == r && !l.Contains(d)) c.Add(d);
                    if (c.Count > 0) pick = c[rng.Range(0, c.Count)];
                }
                if (pick != null) l.Add(pick);
            }
            return l;
        }

        /// <summary>유실물 n개를 주운 것(Pending)으로. 돌려주는 값 = "loot:id,id"(결과 글용).</summary>
        public static string GiveLoot(TowerRun r, int n)
        {
            if (r == null) return null;
            var got = new List<string>();
            for (int i = 0; i < n; i++) got.Add(Loot.One(r.Rng, r.Floor, 0).Id);
            r.Pending.AddRange(got);
            return "loot:" + string.Join(",", got);
        }

        public static string GiveArtifact(TowerRun r, string id)
        {
            if (r == null) return null;
            id = id ?? Artifacts.Offer(r.Rng, r.Floor, false, 1)[0].Id;
            r.Artifacts.Add(id);
            return id;
        }

        /// <summary>계단: 다음 층으로(체력 20% 회복). 10층을 넘으면 false(1부 정복).</summary>
        public static bool Climb(GameState s)
        {
            var r = s.Run;
            if (r == null) return false;
            if (r.Floor >= Top(s)) return false;
            s.Hp = Math.Min(s.MaxHp, s.Hp + (int)Math.Ceiling(s.MaxHp * StairHeal));
            PlanFloor(s, r.Floor + 1);
            s.TowerBest = Math.Max(s.TowerBest, r.Floor);
            return true;
        }

        /// <summary>판이 끝남(스스로 귀환 · 10층 보스). 돌려주는 값 = 이번 판 도달 층. 쓰러짐은 Finish(s, false, died: true).</summary>
        public static int End(GameState s, bool cleared) => Finish(s, cleared, false).Floor;

        /// <summary>
        /// 판 끝: 아티팩트·그 판 카드는 사라지고 기록만 남는다. 유실물 — 쓰러지면 안전 칸만, 아니면 가방+안전 칸
        /// (10층 정복이면 아직 못 넣은 것까지) 마을 보관함으로. 들고 나온 값 = 그 판 수익 기록.
        /// </summary>
        public static RunEnd Finish(GameState s, bool cleared, bool died)
        {
            var r = s.Run;
            int floor = r != null ? r.Floor : 0;
            var res = new RunEnd { Floor = floor };
            if (r != null)
            {
                res.Kept.AddRange(r.Safe.Ids());
                if (!died) res.Kept.AddRange(r.Bag.Ids());
                if (cleared) res.Kept.AddRange(r.Pending);
                res.KeptValue = Loot.ValueOf(res.Kept);
                res.LostValue = died ? r.Bag.Value : 0;
                s.Stash.AddRange(res.Kept);
                s.TowerLastValue = res.KeptValue;
                s.TowerBestValue = Math.Max(s.TowerBestValue, res.KeptValue);
            }
            if (cleared) s.Flags.Add(floor >= Part2Top ? "tower_cleared_20" : "tower_cleared_10");
            s.TowerBest = Math.Max(s.TowerBest, floor);
            s.TowerLast = floor;
            s.Run = null;
            s.RunMaxHp = 0;
            s.Hp = s.MaxHp;
            s.Map = Entrance; s.PosX = EntranceX; s.PosY = EntranceY;
            return res;
        }
    }
}
