using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>
    /// 탑 로그라이크(Docs/GDD_TOWER.md, 사용자 2026-11-29): 한 판 = 탑 한 번 오르기. 1~10층 시작의 숲, 5층 중간 보스, 10층 보스.
    /// 층은 미리 만든 갈래 지도(tower_a/b/c, 보스 층 tower_boss)에 칸 종류만 판마다 섞는다.
    /// 아티팩트·그 판에 받은 카드는 판이 끝나면 사라진다. 기록 = 도달 층(최고·지난 판).
    /// </summary>
    /// <summary>Elite = 강적(더 센 무리, 이기면 아티팩트 + 카드) · Rest = 쉼터(쉬기 / 패 덜어 내기) — 12-08 "재미": 갈래마다 위험과 보상이 다르게.</summary>
    public enum NodeKind { Start, Enemy, Npc, Event, Boss, Stairs, Chest, Elite, Rest, Shop }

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
        /// <summary>행동 아티팩트(12-08): 경합 이기면 HP · ③ 두 번 · 강화 양옆 · 쓰러뜨리면 HP. Icon = 쓸 ui_relics 그림(없으면 id).</summary>
        public int ParryHeal, FinisherTwice, WideBuff, KillHeal;
        public string Icon;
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
            // 행동을 바꾸는 것(12-08 "재미": 숫자만이 아니라 놓는 법이 달라지게)
            new ArtifactDef { Id = "art_parry_knot", Name = "숨 고르는 매듭", Desc = "경합에서 이길 때마다 HP 3 회복", Rarity = 1, ParryHeal = 3, Icon = "quiet_bell" },
            new ArtifactDef { Id = "art_hungry_blade", Name = "굶주린 칼", Desc = "적을 쓰러뜨릴 때마다 HP 4 회복", Rarity = 1, KillHeal = 4, Icon = "red_leaf" },
            new ArtifactDef { Id = "art_wide_rune", Name = "번지는 룬", Desc = "강화 카드가 양옆 칸에 다 걸린다", Rarity = 2, WideBuff = 1, Icon = "blank_shard" },
            new ArtifactDef { Id = "art_twin_strike", Name = "두 번 우는 칼", Desc = "③ 칸 공격이 한 번 더 나간다", Rarity = 3, FinisherTwice = 1, Icon = "gold_edge" },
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
    public enum EventEffect { None, Heal, HealFull, Hurt, MaxHp, Card, Artifact, HurtForArtifact, HurtForCard, Loot, HurtForLoot, Story, HealPct, RemoveCard, HoneCard }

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
            new TowerEvent { Id = "ev_fallen_pack", Title = "버려진 패첩", Lines = new[] { "이끼 낀 바위 틈에 패첩 하나가 끼어 있다.", "가죽끈이 반쯤 삭았다. 주인은 보이지 않는다." },
                Choices = new[] { C("패를 한 장 꺼낸다", EventEffect.Card, 0, "손에 익은 형이 새겨진 패다."), C("겉주머니를 뒤진다", EventEffect.Loot, 1, "묵직한 것이 손에 걸렸다."), C("그대로 둔다", EventEffect.None, 0, "주인이 찾으러 올지도 모른다.") } },
            new TowerEvent { Id = "ev_lost_satchel", Title = "주인 잃은 짐꾸러미", Lines = new[] { "계단참 구석, 가시덤불에 짐꾸러미가 걸려 있다.", "먼저 오른 누군가가 두고 간 것 같다." },
                Choices = new[] { C("손 닿는 데만 뒤진다", EventEffect.Loot, 2, "쓸 만한 것이 몇 개 나왔다."), C("덤불에서 빼낸다(HP -6)", EventEffect.HurtForLoot, 3, "손등은 긁혔지만, 짐을 통째로 건졌다."), C("손대지 않는다", EventEffect.None, 0, "주인이 돌아올지도 모른다.") } },
            new TowerEvent { Id = "ev_spring", Title = "맑은 샘", Lines = new[] { "돌계단 옆에 맑은 샘이 고여 있다.", "물소리가 계단참까지 울린다." },
                Choices = new[] { C("물을 마신다", EventEffect.Heal, 12, "목이 시원하다. 기운이 돈다."), C("바닥을 더듬는다", EventEffect.Loot, 1, "차가운 물속에서 뭔가 손에 잡혔다."), C("그냥 지나간다", EventEffect.None, 0, "물소리가 등 뒤로 멀어진다.") } },
            new TowerEvent { Id = "ev_carved_wall", Title = "새겨진 벽", Lines = new[] { "벽에 칼자국으로 새긴 형이 남아 있다.", "따라 그으면 손이 베일 듯 날카롭다." },
                Choices = new[] { C("손끝으로 따라 그어 본다(HP -6)", EventEffect.HurtForCard, 6, "손끝에 피가 맺혔지만, 형은 손에 익었다."), C("눈으로만 본다", EventEffect.None, 0, "눈으로만 익히기엔 너무 빠른 형이다.") } },
            new TowerEvent { Id = "ev_red_root", Title = "붉은 뿌리", Lines = new[] { "바닥을 뚫고 붉은 뿌리가 솟아 있다.", "손을 대 보니 따뜻하다." },
                Choices = new[] { C("뿌리에 손을 얹는다", EventEffect.MaxHp, 5, "몸이 조금 단단해진 것 같다."), C("칼끝으로 쪼갠다(HP -8)", EventEffect.HurtForArtifact, 8, "뿌리가 움찔하더니, 안에서 뭔가 굴러 나왔다.") } },
            new TowerEvent { Id = "ev_echo", Title = "울리는 계단참", Lines = new[] { "위층에서 발소리가 울린다.", "그런데 아무도 내려오지 않는다." },
                Choices = new[] { C("귀를 기울인다", EventEffect.Card, 0, "발소리 박자가 칼 휘두르는 박자와 똑같았다."), C("서둘러 지나간다", EventEffect.Heal, 4, "숨을 고르며 걸었다.") } },
        };

        /// <summary>NPC 만남(랜덤 인카운터): 탑 안에서 만나는 사람들.</summary>
        public static readonly TowerEvent[] Npc =
        {
            new TowerEvent { Id = "npc_dowin", Npc = "dowin", Title = "도윈", Lines = new[] { "선배님! 망 보다가 몰래 따라왔어요!", "불 피워 놨으니까 좀 쉬었다 가세요." },
                Choices = new[] { C("불가에서 쉰다", EventEffect.HealFull, 0, "불을 쬐니 몸이 다 풀렸다."), C("주운 걸 받는다", EventEffect.Loot, 1, "도윈이 오다가 주운 걸 꺼내 줬다."), C("먼저 간다", EventEffect.None, 0, "“넵! 조심하세요, 선배님!”") } },
            new TowerEvent { Id = "npc_mirel", Npc = "mirel", Title = "미렐", Lines = new[] { "아, 리에트 씨! 이 층 각인을 적던 참이에요.", "시험작인데, 패 한 장 새겨 드릴까요?" },
                Choices = new[] { C("새겨 달라고 한다", EventEffect.Card, 0, "선이 곧은 패를 받았다."), C("괜찮다고 한다", EventEffect.None, 0, "“그럼 다음에요!”") } },
            new TowerEvent { Id = "npc_guruk", Npc = "guruk", Title = "구룩", Lines = new[] { "탑 안에서도 장사는 해야지. 크크.", "돈 대신 내 등짐 좀 들어 줄래?" },
                Choices = new[] { C("등짐을 들어 준다(HP -8)", EventEffect.HurtForArtifact, 8, "등짐을 날라 주고 묘한 물건을 하나 받았다."), C("잡동사니를 받는다(HP -6)", EventEffect.HurtForLoot, 2, "짐을 조금 들어 주고 잡동사니 보따리를 받았다."), C("사양한다", EventEffect.None, 0, "“흥, 다음엔 꼭 사 가.”") } },
            new TowerEvent { Id = "npc_mina", Npc = "mina", Title = "미나", Lines = new[] { "출근길 도시락 배달이야! 탑 안까진 처음이네.", "식기 전에 먹어. 진짜로, 지금 당장." },
                Choices = new[] { C("지금 먹는다", EventEffect.Heal, 18, "따뜻하다. 힘이 난다."), C("아껴 둔다", EventEffect.MaxHp, 3, "주머니가 든든하다."), C("덤을 받는다", EventEffect.Loot, 1, "미나가 주머니에서 반짝이는 걸 꺼내 줬다.") } },
        };

        /// <summary>
        /// 곁가지 글 이벤트(대본 08 9절, 사용자 ⚑3 "탑 안 한 번뿐인 글 이벤트로"): 맡은 판에만 TowerStory.Inject가 칸 하나를 바꾼다.
        /// 그대로 두면 다음 판에 또 나온다.
        /// </summary>
        public static readonly TowerEvent[] Story =
        {
            new TowerEvent { Id = TowerStory.EvToolbox, Title = "버려진 벌목 수레", Lines = new[] { "이끼 덮인 수레 옆에 연장 상자가 있다.", "뚜껑에 이름이 둘인데, 하나는 흐리다." },
                Choices = new[] { C("상자를 챙긴다", EventEffect.Story, 0, "하나는 토르벤이고, 하나는 흐려서 안 읽힌다.", TowerStory.EvToolbox),
                                  C("그대로 둔다", EventEffect.None, 0, "수레는 그대로 두었다. 다음에 와도 있겠지.") } },
            new TowerEvent { Id = TowerStory.EvDewcap, Title = "샘가 이슬갓", Lines = new[] { "그늘진 샘가에 이슬갓이 돋았다.", "갓마다 이슬이 맺혔다." },
                Choices = new[] { C("세 송이 딴다", EventEffect.Story, 0, "이슬갓 세 송이. 수프 한 그릇은 되겠다.", TowerStory.EvDewcap),
                                  C("지나간다", EventEffect.None, 0, "이슬갓은 다음에 따기로 했다.") } },
            // 2부(09 11-1 · 11-2 · 11-3): 나무꾼의 도끼 · 솜털이, 또 · 벽화 귀퉁이(한 번)
            new TowerEvent { Id = TowerStory2.EvAxe, Title = "베다 만 그루터기", Lines = new[] { "붉은 잎 깔린 비탈에 베다 만 그루터기.", "도끼 하나가 박힌 채 이끼가 앉았다." },
                Choices = new[] { C("도끼와 가지를 챙긴다", EventEffect.Story, 0, "자루의 이름은 지워져 읽을 수 없다.", TowerStory2.EvAxe),
                                  C("그대로 둔다", EventEffect.None, 0, "그루터기는 그대로 두었다. 다음에 와도 있겠지.") } },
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
            new TowerEvent { Id = "npc_guruk_2", Npc = "guruk", Title = "구룩", Lines = new[] { "여기까지 장사하러 왔지. 짐 좀 들어 줄래?", "붉은 잎 밑에선 물건이 잘 안 썩더라고." },
                Choices = new[] { C("등짐을 들어 준다(HP -8)", EventEffect.HurtForArtifact, 8, "등짐을 날라 주고 묘한 물건을 하나 받았다."), C("잡동사니를 받는다(HP -6)", EventEffect.HurtForLoot, 2, "짐을 조금 들어 주고 잡동사니 보따리를 받았다."), C("사양한다", EventEffect.None, 0, "“흥, 다음엔 꼭 사 가.”") } },
            new TowerEvent { Id = "npc_mina_2", Npc = "mina", Title = "미나", Lines = new[] { "도시락 배달, 오늘은 좀 멀리 왔어.", "아가씨 것도 있으니까 둘이 나눠 먹어." },
                Choices = new[] { C("지금 먹는다", EventEffect.Heal, 18, "따뜻하다. 힘이 난다."), C("아껴 둔다", EventEffect.MaxHp, 3, "주머니가 든든하다."), C("덤을 받는다", EventEffect.Loot, 1, "미나가 주머니에서 반짝이는 걸 꺼내 줬다.") } },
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

        /// <summary>쉼터 칸(12-08): 쉬기(최대 HP 30% 회복) 또는 이 판 덱에서 패 한 장 덜어 내기.</summary>
        public static readonly TowerEvent Rest = new TowerEvent { Id = "ev_rest", Title = "쉼터", Lines = new[] { "누가 피워 둔 모닥불이 아직 따뜻하다.", "여기서 잠깐 쉬어 가도 되겠다." },
            Choices = new[] { C("불가에서 쉰다", EventEffect.HealPct, 30, "불을 쬐며 한숨 돌리니 몸이 풀렸다."), C("패를 덜어 낸다", EventEffect.RemoveCard, 0, "손에 안 맞는 패를 한 장 골라 덜어 냈다."),
                              C("패를 벼린다", EventEffect.HoneCard, 0, "불빛 아래서 패 한 장의 날을 세웠다.") } };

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
            if (id == Rest.Id) return Rest;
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
        public readonly List<string> Removed = new List<string>();    // 쉼터에서 이 판 덱에서 덜어 낸 패(12-08)
        public readonly List<string> Honed = new List<string>();      // 쉼터에서 벼린 패(이 판, 12-08)
        /// <summary>오늘의 출근 조건 · 길드 목표(12-08). null = 없음.</summary>
        public string Condition, Goal;
        public int GoalNeed, ClashWins, Perfects, EliteKills;
        public bool GoalDone;
        public int Seed;
        public Rng Rng;
        public int Kills, Events;
        public string Layout;
        /// <summary>유실물 가방(6×4) · 안전 칸(2×1, 쓰러져도 남음) · 주웠지만 아직 가방에 안 넣은 것(창을 닫으면 버림).</summary>
        public readonly LootGrid Bag = new LootGrid(Tower.BagW, Tower.BagH);
        public readonly LootGrid Safe = new LootGrid(Tower.SafeW, Tower.SafeH);
        public readonly List<string> Pending = new List<string>();
        /// <summary>가방 화면의 임시 칸(사용자 12-08 "임시공간에 자유롭게"): 아직 가방에 안 넣은 것을 늘어놓은 자리. 정본은 Pending, 이건 자리만 기억한다(LootPanel이 맞춤).</summary>
        public readonly LootGrid LootTmp = new LootGrid(Tower.TmpW, Tower.TmpH);
        /// <summary>주운 것 모두 버림(임시 칸 자리까지).</summary>
        public void ClearPending() { Pending.Clear(); LootTmp.Clear(); }
        /// <summary>남은 카드 고르기(이벤트·5층 우두머리 → 셋 중 하나, 사용자 11-30).</summary>
        public int CardPicks;
        /// <summary>11층 들머리 채비(12-09 사용자 "11층 시작은 기본 아티팩트·카드를 고르게"): 남은 아티팩트 고르기 수. 도착하면 차례로 셋 중 하나.</summary>
        public int KitArts;
        /// <summary>이 판에 한 번만 일어나는 일(곁가지 이벤트를 넣었는지 등).</summary>
        public readonly HashSet<string> Flags = new HashSet<string>();
    }

    /// <summary>판 끝 기록(귀환 결산창 UI_SPEC 17-1): Tower.Finish가 판을 비우기 전에 담는다.</summary>
    public sealed class RunRecord
    {
        /// <summary>return(스스로 귀환 · 의뢰 귀환) · down(쓰러짐) · clear(10·20층 정복 · 강제 귀환).</summary>
        public string Mode;
        public int Floor, Runs, Kills, Events, KeptValue, LostValue, BestFloor, BestValue, StashCount;
        public bool NewBestFloor, NewBestValue, GoalDone;
        public string Condition, Goal;
        public int GreedBonus, GoalReward;
        /// <summary>판이 끝나 덱이 10장 아래가 되어 도로 넣은 패 장수(12-08).</summary>
        public int DeckRefilled;
        public readonly List<string> Kept = new List<string>(), Lost = new List<string>(), Cards = new List<string>(), Artifacts = new List<string>();
    }

    /// <summary>오늘의 출근 조건(12-08 "재미"): 위험을 지는 대신 보상. 탑 입구에서 셋 중 하나(또는 평소대로).</summary>
    public sealed class RunCondition { public string Id, Name, Desc; }

    /// <summary>길드 목표(12-08): 판마다 하나, 이루면 바로 은화.</summary>
    public sealed class RunGoal { public string Id, Text; public int Need, Reward; }

    public static class Tower
    {
        public static readonly RunCondition[] Conditions =
        {
            new RunCondition { Id = "greed", Name = "한몫 챙기기", Desc = "적 공격 +1 · 들고 나온 유실물 값의 절반을 은화로 더 받는다" },
            new RunCondition { Id = "bare", Name = "빈손 출근", Desc = "쉼터가 없다 · 희귀 이상 아티팩트 하나를 들고 시작한다" },
            new RunCondition { Id = "glass", Name = "다친 채 출근", Desc = "HP 절반으로 시작한다 · 카드 보상이 한 등급 높다" },
            new RunCondition { Id = "hunt", Name = "강적 사냥", Desc = "강적이 두 배로 나온다 · 강적을 이기면 카드를 하나 더 고른다" },
            new RunCondition { Id = "haste", Name = "칼퇴 작전", Desc = "계단에서 HP가 차지 않는다 · 층을 오를 때마다 은화 5닢" },
        };

        public static RunCondition ConditionOf(string id) { foreach (var c in Conditions) if (c.Id == id) return c; return null; }

        /// <summary>조건 셋(겹치지 않게).</summary>
        public static List<RunCondition> OfferConditions(Rng rng)
        {
            var pool = new List<RunCondition>(Conditions);
            var l = new List<RunCondition>();
            for (int i = 0; i < 3 && pool.Count > 0; i++) { int k = rng.Range(0, pool.Count); l.Add(pool[k]); pool.RemoveAt(k); }
            return l;
        }

        public static readonly RunGoal[] Goals =
        {
            new RunGoal { Id = "clash", Text = "경합에서 {n}번 이기기", Need = 6, Reward = 15 },
            new RunGoal { Id = "perfect", Text = "완벽 반격 {n}번 해내기", Need = 3, Reward = 20 },
            new RunGoal { Id = "elite", Text = "강적을 {n}번 꺾기", Need = 2, Reward = 25 },
            new RunGoal { Id = "floor", Text = "{n}층까지 오르기", Need = 0, Reward = 20 },
        };

        public static RunGoal GoalOf(string id) { foreach (var g in Goals) if (g.Id == id) return g; return null; }

        /// <summary>판의 길드 목표 정하기(첫 의뢰 중엔 없음). 층 목표 = 최고 기록 +1(최소 5, 꼭대기까지).</summary>
        public static void PickGoal(GameState s, TowerRun r)
        {
            if (TowerStory.FirstLeg(s)) return;
            var g = Goals[r.Rng.Range(0, Goals.Length)];
            r.Goal = g.Id;
            r.GoalNeed = g.Id == "floor" ? Math.Min(Top(s), Math.Max(5, s.TowerBest + 1)) : g.Need;
        }

        public static int GoalProgress(TowerRun r) => r.Goal switch { "clash" => r.ClashWins, "perfect" => r.Perfects, "elite" => r.EliteKills, "floor" => r.Floor, _ => 0 };

        public static string GoalText(TowerRun r) => r?.Goal == null ? null : GoalOf(r.Goal).Text.Replace("{n}", r.GoalNeed.ToString());

        /// <summary>목표를 막 이뤘으면 보상(은화)을 주고 그 값을, 아니면 0.</summary>
        public static int CheckGoal(GameState s)
        {
            var r = s.Run;
            if (r?.Goal == null || r.GoalDone || GoalProgress(r) < r.GoalNeed) return 0;
            r.GoalDone = true;
            int v = GoalOf(r.Goal).Reward;
            s.Silver += v;
            return v;
        }

        /// <summary>마지막으로 끝난 판의 기록(결산창).</summary>
        public static RunRecord LastRecord;

        public const int TopFloor = 10;      // 1부(시작의 숲) 꼭대기
        public const int Part2Top = 20;      // 2부(붉은 나무 · 유적) 꼭대기(09 ⚑1 A)
        public const string Part2Flag = "tower_open_2"; // 10층 위 안개가 열림(2부 이야기가 켬)
        /// <summary>11층 들머리 채비(12-09): 아티팩트 셋 중 하나 × KitArts(8층 일반 등급 = 기본적인 것 위주) + 카드 고르기 × KitCards.
        /// 전엔 8층 우두머리 등급 아티팩트 4개를 그냥 줬는데(사용자 "탑에 들어갈 때마다 아티팩트가 그대로 있음") → 직접 고르게.</summary>
        public const int KitArts = 4, KitCards = 3, KitTier = 8;
        public const float StairHeal = 0.2f;
        /// <summary>보물상자에 아티팩트(셋 중 하나)가 들 확률 %(12-02 사용자: 일반 적 = 카드, 아티팩트는 우두머리·보물상자·일부 이벤트에서만).</summary>
        public const int ChestArtifactPct = 40;

        /// <summary>
        /// 층별 적 세기(사용자 12-02 난이도 곡선: 1~3 아주 쉽게 · 4~10 적당히 어렵게 · 10~15 어렵게 · 15~20 아주 어렵게).
        /// [층] = 체력 배수 · 공격 더함. 수치는 Editor/BalanceSim으로 맞춘다(Docs/balance/).
        /// </summary>
        /// 시뮬레이션(마을 성장 · 보통 손, Docs/balance/sim_after.md): 3층까지 거의 안 쓰러짐 · 10층 넘김 약 76% · 15층 넘김 약 42% · 20층 정복 약 9%.
        /// 16층(돌문 안)부터 한 단 크게 뛴다.
        public static readonly float[] FoeHpCurve = { 1f, 1f, 1f, 1.05f, 1.12f, 1.2f, 1.25f, 1.3f, 1.36f, 1.42f, 1.5f, 1.85f, 1.95f, 2.05f, 2.15f, 2.25f, 3.7f, 4.2f, 4.6f, 5f, 4.5f }; // 12-08 강적 수식어·행동 아티팩트 뒤 다시 맞춤
        public static readonly int[] FoeAtkCurve = { 0, 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 3, 3, 3, 4, 4, 9, 10, 11, 12, 10 };
        public static float FoeHp(int f) => FoeHpCurve[Math.Max(1, Math.Min(FoeHpCurve.Length - 1, f))];
        public static int FoeAtk(int f) => FoeAtkCurve[Math.Max(1, Math.Min(FoeAtkCurve.Length - 1, f))];
        public const string Entrance = "mornhill";
        public const float EntranceX = 24f, EntranceY = 3f; // 숲 어귀(탑 입구) 안쪽 — 귀환석이 떨어뜨리는 곳
        // 12-09 사용자 "층마다 맵이 너무 일정함": 틀을 늘림(d = 3단 마름모 + 개울 · e = 4갈래 + 연못 · f = 꽃밭 · g = 빽빽한 숲 + 흙길)
        public static readonly string[] Layouts = { "tower_a", "tower_b", "tower_c", "tower_d", "tower_e", "tower_f", "tower_g" };
        public static readonly string[] RedLayouts = { "tower_red_a", "tower_red_b", "tower_red_c", "tower_red_d", "tower_red_e" };    // 11~14층 뿌리 길(09 ⚑5 A: 숲 틀 + 붉은 잎)
        public static readonly string[] RuinLayouts = { "tower_ruin_a", "tower_ruin_b", "tower_ruin_c", "tower_ruin_d", "tower_ruin_e" }; // 16~19층 벽화 계단(옛 회랑 타일)
        public const string RedTreeLayout = "tower_redtree", YardLayout = "tower_yard";                     // 15층 붉은 나무 · 20층 지킴의 마당(보스 틀)
        public const int BagW = 6, BagH = 4, SafeW = 2, SafeH = 1, TmpW = 13, TmpH = 5;

        /// <summary>이번 판에 오를 수 있는 꼭대기: 안개가 열리기 전엔 10층, 열린 뒤엔 2부 꼭대기.</summary>
        public static int Top(GameState s) => TowerStory.FirstLeg(s) ? TowerStory.FirstLegTop : s != null && s.Flags.Contains(Part2Flag) ? Part2Top : TopFloor; // 첫 의뢰 중엔 3층(12-07)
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
            string prev = r.Layout;
            string pick = pool[r.Rng.Range(0, pool.Length)];
            if (pick == prev) pick = pool[(Array.IndexOf(pool, pick) + 1 + r.Rng.Range(0, pool.Length - 1)) % pool.Length]; // 바로 앞 층과 같은 틀은 피함
            r.Layout = floor == 15 ? RedTreeLayout : floor >= Part2Top ? YardLayout : IsBossFloor(floor) ? "tower_boss" : pick;
        }

        /// <summary>
        /// 칸 종류 섞기(지도를 읽은 뒤 한 번): 적 ≈ 45% · NPC ≈ 20% · 글 이벤트 ≈ 20% · 보물상자 ≈ 15%. 갈래마다 적이 하나는 있게,
        /// 보스 층은 가운데 칸이 보스. 시작·계단 칸은 그대로.
        /// </summary>
        public static void AssignKinds(TowerRun r, IList<string> nodeIds)
        {
            if (r.Kinds.Count > 0) return;
            int i = 0;
            bool elite = false, rest = false, shop = false;
            foreach (var id in nodeIds)
            {
                if (id == "start") { r.Kinds[id] = NodeKind.Start; continue; }
                if (id == "stairs") { r.Kinds[id] = NodeKind.Stairs; continue; }
                NodeKind k;
                if (IsBossFloor(r.Floor)) k = NodeKind.Boss;
                else
                {
                    int roll = r.Rng.Range(0, 100);
                    // 적 38 · 강적 8(4층~, 층마다 하나) · 만남 15 · 글 이벤트 16 · 보물상자 11 · 쉼터 12(2층~, 층마다 하나) — 12-08
                    int eliteTop = r.Condition == "hunt" ? 54 : 46; // 사냥: 강적 두 배
                    k = roll < 38 ? NodeKind.Enemy : roll < eliteTop ? NodeKind.Elite : roll < 61 ? NodeKind.Npc : roll < 77 ? NodeKind.Event : roll < 84 ? NodeKind.Chest : roll < 89 ? NodeKind.Shop : NodeKind.Rest;
                    if (k == NodeKind.Shop && (r.Floor < ShopFrom || shop)) k = NodeKind.Chest;
                    if (k == NodeKind.Rest && r.Condition == "bare") k = NodeKind.Event; // 맨몸: 쉼터 없음
                    if (k == NodeKind.Elite && (r.Floor < EliteFrom || elite)) k = NodeKind.Enemy;
                    if (k == NodeKind.Rest && (r.Floor < RestFrom || rest)) k = NodeKind.Event;
                    if (i == 0 && k != NodeKind.Enemy) k = NodeKind.Enemy; // 층의 첫 칸 하나는 적(빈 층 방지)
                    elite |= k == NodeKind.Elite; rest |= k == NodeKind.Rest; shop |= k == NodeKind.Shop;
                }
                r.Kinds[id] = k;
                r.Content[id] = ContentFor(r, k);
                if (k == NodeKind.Enemy || k == NodeKind.Boss) r.Fights[id] = Fight(r, k);
                if (k == NodeKind.Elite) r.Fights[id] = Elite(Fight(r, NodeKind.Enemy), r.Rng);
                i++;
            }
        }

        static string ContentFor(TowerRun r, NodeKind k)
        {
            switch (k)
            {
                case NodeKind.Enemy: return "tower_fight";
                case NodeKind.Elite: return "tower_elite";
                case NodeKind.Shop: return "tower_shop";
                case NodeKind.Rest: return TowerEvents.Rest.Id;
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
            int atk = FoeAtk(f) + (r.Condition == "greed" ? 1 : 0); // 욕심: 적 공격 +1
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

        /// <summary>강적은 4층부터, 쉼터는 2층부터(1층은 안내 · 첫 싸움).</summary>
        public const int EliteFrom = 4, RestFrom = 2, ShopFrom = 3;
        public const float EliteHp = 1.4f;
        public const int EliteAtk = 2;

        /// <summary>강적 무리(12-08): 체력 ×1.4 · 공격 +2, 셋이 안 되면 앞 적을 하나 더. 이기면 아티팩트 + 카드.</summary>
        /// <summary>강적 우두머리에 붙는 수식어(12-08): id · 이름 앞말 · 설명.</summary>
        public static readonly (string id, string prefix, string desc)[] EliteMods =
        {
            ("thorns", "가시 돋친 ", "칠 때마다 가시에 2 피해를 입는다"),
            ("tough", "단단한 ", "턴마다 첫 한 방은 막아 낸다"),
            ("rage", "성난 ", "HP가 절반 아래면 공격 +3"),
            ("veil", "흐릿한 ", "어디를 노리는지 보이지 않는다"),
        };

        public static string ModDesc(string mod) { foreach (var m in EliteMods) if (m.id == mod) return m.desc; return null; }
        public static string ModPrefix(string mod) { foreach (var m in EliteMods) if (m.id == mod) return m.prefix; return null; }
        /// <summary>전투 화면 꼬리표(12-09 "강적 특성이 전투에서 안 보임"): 가시 · 단단함 · 분노 · 흐릿함.</summary>
        public static string ModName(string mod) => mod == "thorns" ? "가시" : mod == "tough" ? "단단함" : mod == "rage" ? "분노" : mod == "veil" ? "흐릿함" : null;

        public static EncounterDef Elite(EncounterDef e, Rng rng = null, string forceMod = null)
        {
            var l = new List<EnemyDef>();
            foreach (var f in e.Foes) l.Add(Scale(f, EliteHp, EliteAtk));
            if (l.Count < 3) l.Add(Scale(e.Foes[0], EliteHp, EliteAtk));
            var mod = EliteMods[rng != null ? rng.Range(0, EliteMods.Length) : 0];
            foreach (var em in EliteMods) if (em.id == forceMod) mod = em; // 캡처용(-cdEncounter elite_thorns)
            var lead = l[0];
            l[0] = new EnemyDef(lead.Id, mod.prefix + lead.Name, lead.MaxHp, lead.AtkMin, lead.AtkMax, 0, 0)
            {
                Habit = lead.Habit, Art = lead.Art, ArtAlt = lead.ArtAlt, TintR = lead.TintR, TintG = lead.TintG, TintB = lead.TintB,
                Ranged = lead.Ranged, ClashKeys = lead.ClashKeys, Statue = lead.Statue, Trial = lead.Trial, Mod = mod.id,
            };
            return new EncounterDef("tower_elite", 0, l.ToArray()) { Bg = e.Bg };
        }

        /// <summary>적 능력치를 층에 맞게(같은 이름·그림·버릇, 체력 ×hp, 공격 +atk). 은화는 없다(탑의 돈 = 유실물, 2단계).</summary>
        public static EnemyDef Scale(EnemyDef d, float hp, int atk)
        {
            var e = new EnemyDef(d.Id, d.Name, Math.Max(1, (int)Math.Round(d.MaxHp * hp)), d.AtkMin + atk, d.AtkMax + atk, 0, 0)
            {
                Habit = d.Habit, Art = d.Art, ArtAlt = d.ArtAlt, TintR = d.TintR, TintG = d.TintG, TintB = d.TintB,
                Ranged = d.Ranged, ClashKeys = d.ClashKeys, Statue = d.Statue, Trial = d.Trial, Mod = d.Mod,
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
                g.ParryHeal += a.ParryHeal; g.FinisherTwice += a.FinisherTwice; g.WideBuff += a.WideBuff; g.KillHeal += a.KillHeal;
            }
            return g;
        }

        /// <summary>이 판의 덱 = 마을 덱 + 이 판에 받은 카드.</summary>
        public static List<string> Deck(GameState s)
        {
            var d = new List<string>(s.Deck);
            if (s.Run != null) { d.AddRange(s.Run.Cards); foreach (var id in s.Run.Removed) d.Remove(id); }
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
                case EventEffect.HealPct: s.Hp = Math.Min(s.MaxHp, s.Hp + (int)Math.Ceiling(s.MaxHp * c.Value / 100.0)); break;
                case EventEffect.RemoveCard: return "removepick";
                case EventEffect.HoneCard: return "honepick";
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
            if (s.Run != null && s.Run.Condition == "glass") bonus += 30; // 유리: 카드 보상 등급 위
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
            if (r.Condition == "haste") s.Silver += 5; // 서두름: 회복 대신 은화
            else s.Hp = Math.Min(s.MaxHp, s.Hp + (int)Math.Ceiling(s.MaxHp * StairHeal));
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
            var rec = new RunRecord { Mode = died ? "down" : cleared && floor >= TopFloor ? "clear" : "return", Floor = floor, Runs = s.TowerRuns, NewBestFloor = floor > s.TowerBest };
            if (r != null) { rec.Kills = r.Kills; rec.Events = r.Events; rec.Cards.AddRange(r.Cards); rec.Artifacts.AddRange(r.Artifacts); if (died) rec.Lost.AddRange(r.Bag.Ids()); }
            int bestValueBefore = s.TowerBestValue;
            if (r != null)
            {
                res.Kept.AddRange(r.Safe.Ids());
                if (!died) res.Kept.AddRange(r.Bag.Ids());
                if (cleared) res.Kept.AddRange(r.Pending);
                res.KeptValue = Loot.ValueOf(res.Kept);
                res.LostValue = died ? r.Bag.Value : 0;
                s.Stash.AddRange(res.Kept);
                if (r.Condition == "greed" && !died) { rec.GreedBonus = res.KeptValue / 2; s.Silver += rec.GreedBonus; } // 욕심
                rec.Condition = r.Condition; rec.Goal = GoalText(r); rec.GoalDone = r.GoalDone; rec.GoalReward = r.Goal != null ? GoalOf(r.Goal).Reward : 0;
                s.TowerLastValue = res.KeptValue;
                s.TowerBestValue = Math.Max(s.TowerBestValue, res.KeptValue);
            }
            if (cleared) s.Flags.Add(floor >= Part2Top ? "tower_cleared_20" : "tower_cleared_10");
            s.TowerBest = Math.Max(s.TowerBest, floor);
            s.TowerLast = floor;
            rec.Kept.AddRange(res.Kept); rec.KeptValue = res.KeptValue; rec.LostValue = res.LostValue;
            rec.NewBestValue = res.KeptValue > bestValueBefore;
            rec.BestFloor = s.TowerBest; rec.BestValue = s.TowerBestValue; rec.StashCount = s.Stash.Count;
            LastRecord = rec;
            s.Run = null;
            rec.DeckRefilled = s.RefillDeck(); // 이 판 패가 빠져 10장이 안 되면 빼 둔 패를 도로 넣는다(12-08)
            s.RunMaxHp = 0;
            s.Hp = s.MaxHp;
            s.Map = Entrance; s.PosX = EntranceX; s.PosY = EntranceY;
            return res;
        }
    }
}
