using System.Collections.Generic;

namespace Cardian
{
    public enum CardKind { Attack, Buff, Defense }

    /// <summary>카드 갈래(Docs/CARD_TREES.md, 사용자 11-30): 공용 · 묵직한 전사 · 마력 베기 · 사슬·도구.</summary>
    public enum CardTree { Common, Warrior, Arcane, Chain }

    /// <summary>카드 정의. 수치·자리 보너스는 Docs/GDD.md 5절 · 세 갈래는 Docs/CARD_TREES.md.</summary>
    public sealed class CardDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly CardKind Kind;
        public readonly int Value;
        public readonly string Desc;      // 기본 효과 한 줄
        public readonly int BonusSlot;    // 자리 보너스 칸(0부터), 없으면 -1
        public readonly string BonusDesc; // 자리 보너스 설명
        /// <summary>마법 피해(파란 글씨) — 아니면 물리 피해(빨간 글씨). 사용자 11-30 "마법·물리 피해를 명확히".</summary>
        public bool Magic;
        /// <summary>등급 0 노말 · 1 희귀 · 2 영웅 · 3 전설(Cardian.Rarity).</summary>
        public int Rarity;
        public CardTree Tree;
        /// <summary>[검술]: 칸 효과(선제·마무리)를 받지 않는다. 바로 왼쪽 칸 카드가 [검술]이면 콤보 효과.</summary>
        public bool Sword;
        /// <summary>[공명]: ①과 ③처럼 한 칸 띄워 둔 두 장이 모두 [공명]이면 둘 다 마법 피해 +4(붙이면 없음).</summary>
        public bool Resonance;
        /// <summary>[도구]: 공격력·칸 효과를 받지 않는 고정 수치(표창·연막탄·마름쇠).</summary>
        public bool Tool;
        /// <summary>그림이 아직 없을 때 대신 쓸 카드 그림(card_&lt;ArtAlt&gt;).</summary>
        public string ArtAlt;

        public CardDef(string id, string name, CardKind kind, int value, string desc, int bonusSlot = -1, string bonusDesc = null)
        {
            Id = id; Name = name; Kind = kind; Value = value; Desc = desc; BonusSlot = bonusSlot; BonusDesc = bonusDesc;
        }

        public string KindName => Kind switch
        {
            CardKind.Attack => "공격",
            CardKind.Buff => "강화",
            _ => "방어",
        };

        public string TreeName => Tree switch
        {
            CardTree.Warrior => "전사",
            CardTree.Arcane => "마력",
            CardTree.Chain => "사슬",
            _ => "공용",
        };
    }

    public static class Cards
    {
        // ── 기존(공용 · 각 갈래의 시작 카드)
        public static readonly CardDef Slash = new CardDef("slash", "베기", CardKind.Attack, 6, "피해 6") { Tree = CardTree.Warrior };
        public static readonly CardDef ChainThrust = new CardDef("chain_thrust", "사슬 찌르기", CardKind.Attack, 4, "피해 4", 0, "1칸: 대시 2회 타격") { Tree = CardTree.Chain };
        public static readonly CardDef ArcaneSlash = new CardDef("arcane_slash", "마력 베기", CardKind.Attack, 5, "마법 피해 5", 2, "3칸: 마법 피해 +4") { Magic = true, Resonance = true, Tree = CardTree.Arcane };
        public static readonly CardDef Hone = new CardDef("hone", "날 세우기", CardKind.Buff, 0, "오른쪽 공격 ×1.5");
        public static readonly CardDef Rune = new CardDef("rune", "룬 각인", CardKind.Buff, 3, "오른쪽 공격 +3", 0, "1칸: 이번 턴 모든 공격 +2") { Rarity = 1 };
        public static readonly CardDef Guard = new CardDef("guard", "막기", CardKind.Defense, 5, "방어도 5", 2, "3칸: 방어도 8");
        public static readonly CardDef Potion = new CardDef("potion", "응급약", CardKind.Defense, Stats.PotionPct, "최대 HP 15% 회복", 1, "2칸: 25%");
        public static readonly CardDef Parry = new CardDef("parry", "패링", CardKind.Defense, 0, "적이 이 칸을 노리면 경합");
        // 3장(02 C절): 미렐의 선금 · 석상의 형
        public static readonly CardDef ChainHook = new CardDef("chain_hook", "사슬 걸기", CardKind.Attack, 3, "피해 3, 맞은 적 공격 -3") { Rarity = 1, Tree = CardTree.Chain, ArtAlt = "chain_thrust" };
        public static readonly CardDef DeftParry = new CardDef("deft_parry", "흘려받기", CardKind.Defense, 0, "패링 + 경합 키 -1") { Rarity = 1, ArtAlt = "parry" };

        // ── 묵직한 전사(물리 · [검술] 콤보 · 공격력으로 성장)
        public static readonly CardDef HorizontalSlash = new CardDef("horizontal_slash", "횡베기", CardKind.Attack, 7, "피해 7") { Sword = true, Tree = CardTree.Warrior, ArtAlt = "slash" };
        public static readonly CardDef PowerUp = new CardDef("power_up", "힘 모으기", CardKind.Buff, 2, "이번 턴 물리 공격 +2") { Tree = CardTree.Warrior, ArtAlt = "hone" };
        public static readonly CardDef DeepSlash = new CardDef("deep_slash", "깊게 베기", CardKind.Attack, 10, "피해 10") { Rarity = 1, Tree = CardTree.Warrior, ArtAlt = "slash" };
        public static readonly CardDef Flurry = new CardDef("flurry", "연속 베기", CardKind.Attack, 5, "피해 5 × 2회") { Rarity = 1, Sword = true, Tree = CardTree.Warrior, ArtAlt = "slash" };
        public static readonly CardDef Brace = new CardDef("brace", "버티기", CardKind.Defense, 6, "방어도 6") { Rarity = 1, Sword = true, Tree = CardTree.Warrior, ArtAlt = "guard" };
        public static readonly CardDef Crush = new CardDef("crush", "내려찍기", CardKind.Attack, 12, "피해 12, 맞은 적 공격 -3") { Rarity = 2, Sword = true, Tree = CardTree.Warrior, ArtAlt = "slash" };
        public static readonly CardDef Resolve = new CardDef("resolve", "투지", CardKind.Buff, 1, "이번 싸움 공격력 +1") { Rarity = 2, Tree = CardTree.Warrior, ArtAlt = "hone" };
        public static readonly CardDef FlashCut = new CardDef("flash_cut", "일섬", CardKind.Attack, 15, "피해 15, 앞 칸 물리 공격마다 +5") { Rarity = 3, Tree = CardTree.Warrior, ArtAlt = "slash" };

        // ── 마력 베기(마법 · [공명]은 ①·③ 띄워서 · 칸에 묶임 · 무방비)
        public static readonly CardDef Imbue = new CardDef("imbue", "마력 깃들이기", CardKind.Buff, 4, "오른쪽 마법 피해 +4") { Tree = CardTree.Arcane, ArtAlt = "rune" };
        public static readonly CardDef ArcanePierce = new CardDef("arcane_pierce", "비전 찌르기", CardKind.Attack, 8, "마법 피해 8") { Rarity = 1, Magic = true, Resonance = true, Tree = CardTree.Arcane, ArtAlt = "arcane_slash" };
        public static readonly CardDef Overcharge = new CardDef("overcharge", "과충전", CardKind.Buff, 0, "오른쪽 마법 ×1.5, 무방비 3") { Rarity = 1, Tree = CardTree.Arcane, ArtAlt = "rune" };
        public static readonly CardDef ManaVeil = new CardDef("mana_veil", "마력 장막", CardKind.Defense, 4, "방어도 4") { Rarity = 1, Tree = CardTree.Arcane, ArtAlt = "guard" };
        public static readonly CardDef TwinWave = new CardDef("twin_wave", "쌍검기", CardKind.Attack, 6, "마법 피해 6") { Rarity = 2, Magic = true, Tree = CardTree.Arcane, ArtAlt = "arcane_slash" };
        public static readonly CardDef ManaBurst = new CardDef("mana_burst", "마력 폭발", CardKind.Attack, 18, "마법 피해 18(③에서만)") { Rarity = 2, Magic = true, Resonance = true, Tree = CardTree.Arcane, ArtAlt = "arcane_slash" };
        public static readonly CardDef StarCleave = new CardDef("star_cleave", "별 가르기", CardKind.Attack, 3, "덱 속 마력 베기마다 마법 피해 3") { Rarity = 3, Magic = true, Resonance = true, Tree = CardTree.Arcane, ArtAlt = "arcane_slash" };

        // ── 사슬·도구(유틸 · ① 선제 · 무게추 + 사슬 난무)
        public static readonly CardDef Shuriken = new CardDef("shuriken", "표창", CardKind.Attack, 3, "모든 적에게 피해 3") { Tool = true, Tree = CardTree.Chain, ArtAlt = "chain_thrust" };
        public static readonly CardDef SmokeBomb = new CardDef("smoke_bomb", "연막탄", CardKind.Defense, 3, "이번 턴 적 공격 -3") { Tool = true, Tree = CardTree.Chain, ArtAlt = "guard" };
        public static readonly CardDef ChainBind = new CardDef("chain_bind", "사슬 묶기", CardKind.Attack, 2, "피해 2") { Rarity = 1, Tree = CardTree.Chain, ArtAlt = "chain_thrust" };
        public static readonly CardDef Caltrops = new CardDef("caltrops", "마름쇠", CardKind.Defense, 6, "이 칸을 노린 적에게 피해 6") { Rarity = 1, Tool = true, Tree = CardTree.Chain, ArtAlt = "guard" };
        public static readonly CardDef ChainSkewer = new CardDef("chain_skewer", "사슬 꿰기", CardKind.Attack, 3, "피해 3, 맞은 적 공격 -2") { Rarity = 2, Tree = CardTree.Chain, ArtAlt = "chain_thrust" };
        public static readonly CardDef WeightHook = new CardDef("weight_hook", "무게추 걸기", CardKind.Buff, 2, "③ 공격 한 타마다 +2") { Rarity = 2, Tree = CardTree.Chain, ArtAlt = "rune" };
        public static readonly CardDef ChainFrenzy = new CardDef("chain_frenzy", "사슬 난무", CardKind.Attack, 1, "피해 1 × 8회") { Rarity = 3, Tree = CardTree.Chain, ArtAlt = "chain_thrust" };

        /// <summary>노린 칸에 있으면 경합이 되는 카드(패링·흘려받기).</summary>
        public static bool IsParry(string id) => id == "parry" || id == "deft_parry";

        public static readonly CardDef[] All =
        {
            Slash, ChainThrust, ArcaneSlash, Hone, Rune, Guard, Potion, Parry, ChainHook, DeftParry,
            HorizontalSlash, PowerUp, DeepSlash, Flurry, Brace, Crush, Resolve, FlashCut,
            Imbue, ArcanePierce, Overcharge, ManaVeil, TwinWave, ManaBurst, StarCleave,
            Shuriken, SmokeBomb, ChainBind, Caltrops, ChainSkewer, WeightHook, ChainFrenzy,
        };

        static Dictionary<string, CardDef> _byId;

        public static CardDef Get(string id)
        {
            if (id == null) return null;
            if (_byId == null)
            {
                _byId = new Dictionary<string, CardDef>();
                foreach (var c in All) _byId[c.Id] = c;
            }
            return _byId.TryGetValue(id, out var d) ? d : null;
        }

        /// <summary>시작 덱 12장(GDD 5절). 룬 각인은 보상 후보라 0장.</summary>
        public static List<string> StarterDeck() => new List<string>
        {
            "slash", "slash", "slash",
            "chain_thrust", "chain_thrust",
            "arcane_slash",
            "hone", "hone",
            "guard",
            "potion",
            "parry", "parry",
        };
    }
}
