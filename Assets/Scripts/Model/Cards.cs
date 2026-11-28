using System.Collections.Generic;

namespace Cardian
{
    public enum CardKind { Attack, Buff, Defense }

    /// <summary>카드 정의. 수치·자리 보너스는 Docs/GDD.md 5절.</summary>
    public sealed class CardDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly CardKind Kind;
        public readonly int Value;
        public readonly string Desc;      // 기본 효과 한 줄
        public readonly int BonusSlot;    // 자리 보너스 칸(0부터), 없으면 -1
        public readonly string BonusDesc; // 자리 보너스 설명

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
    }

    public static class Cards
    {
        public static readonly CardDef Slash = new CardDef("slash", "베기", CardKind.Attack, 6, "피해 6");
        public static readonly CardDef ChainThrust = new CardDef("chain_thrust", "사슬 찌르기", CardKind.Attack, 4, "피해 4", 0, "1칸: 대시 2회 타격");
        public static readonly CardDef ArcaneSlash = new CardDef("arcane_slash", "마력 베기", CardKind.Attack, 5, "마법 피해 5", 2, "3칸: 피해 +4");
        public static readonly CardDef Hone = new CardDef("hone", "날 세우기", CardKind.Buff, 0, "오른쪽 공격 ×1.5");
        public static readonly CardDef Rune = new CardDef("rune", "룬 각인", CardKind.Buff, 3, "오른쪽 공격 +3", 0, "1칸: 이번 턴 모든 공격 +2");
        public static readonly CardDef Guard = new CardDef("guard", "막기", CardKind.Defense, 5, "받는 피해 -5", 2, "3칸: -8");
        public static readonly CardDef Potion = new CardDef("potion", "응급약", CardKind.Defense, 6, "HP +6", 1, "2칸: +3 추가");
        public static readonly CardDef Parry = new CardDef("parry", "패링", CardKind.Defense, 0, "적이 이 칸을 노리면 경합");
        // 3장(02 C절): 미렐의 선금 · 석상의 형
        public static readonly CardDef ChainHook = new CardDef("chain_hook", "사슬 걸기", CardKind.Attack, 3, "피해 3, 맞은 적 공격 -3");
        public static readonly CardDef DeftParry = new CardDef("deft_parry", "흘려받기", CardKind.Defense, 0, "패링 + 경합 키 -1");

        /// <summary>노린 칸에 있으면 경합이 되는 카드(패링·흘려받기).</summary>
        public static bool IsParry(string id) => id == "parry" || id == "deft_parry";

        public static readonly CardDef[] All = { Slash, ChainThrust, ArcaneSlash, Hone, Rune, Guard, Potion, Parry, ChainHook, DeftParry };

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
