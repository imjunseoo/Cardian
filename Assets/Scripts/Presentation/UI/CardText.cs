using System.Collections.Generic;

namespace Cardian
{
    /// <summary>카드 위·상세 상자 문구(Docs/UI_SPEC.md 5-3, 모두 측정해 62px 이하로 맞춘 문구).</summary>
    public static class CardText
    {
        public sealed class Entry
        {
            public string Kind, Line1, Line2, Bonus, Long, BonusLong;
        }

        static readonly Dictionary<string, Entry> Map = new Dictionary<string, Entry>
        {
            ["slash"] = new Entry { Kind = "공격", Line1 = "피해 6", Long = "적에게 피해 6." },
            ["chain_thrust"] = new Entry { Kind = "공격", Line1 = "피해 4", Bonus = "① 2회 타격", Long = "피해 4. 1번 칸이면 사슬 대시로 2회 타격.", BonusLong = "① 자리 보너스: 2회 타격" },
            ["arcane_slash"] = new Entry { Kind = "공격", Line1 = "마법 피해 5", Bonus = "③ 피해 +4", Long = "마법 피해 5. 3번 칸이면 피해 +4.", BonusLong = "③ 자리 보너스: 피해 +4" },
            ["hone"] = new Entry { Kind = "강화", Line1 = "오른쪽 공격", Line2 = "피해 ×1.5", Long = "오른쪽 칸 공격 피해 ×1.5." },
            ["rune"] = new Entry { Kind = "강화", Line1 = "오른쪽 공격", Line2 = "피해 +3", Bonus = "① 모든 공격 +2", Long = "오른쪽 칸 공격 피해 +3. 1번 칸이면 이번 턴 모든 공격 +2.", BonusLong = "① 자리 보너스: 모든 공격 +2" },
            ["guard"] = new Entry { Kind = "방어", Line1 = "받는 피해 -5", Bonus = "③ 받는 피해 -8", Long = "받는 피해 -5. 3번 칸이면 -8.", BonusLong = "③ 자리 보너스: 받는 피해 -8" },
            ["potion"] = new Entry { Kind = "회복", Line1 = "HP +6 회복", Bonus = "② 회복 +3", Long = "HP 6 회복. 2번 칸이면 +3 더.", BonusLong = "② 자리 보너스: 회복 +3" },
            ["parry"] = new Entry { Kind = "방어", Line1 = "적이 이 칸을", Line2 = "노리면 경합", Long = "적이 이 칸을 노리면 WASD 경합. 성공하면 반격." },
        };

        public static Entry Get(CardDef c) =>
            Map.TryGetValue(c.Id, out var e) ? e : new Entry { Kind = c.KindName, Line1 = c.Desc, Bonus = c.BonusDesc, Long = c.Desc, BonusLong = c.BonusDesc };
    }
}
