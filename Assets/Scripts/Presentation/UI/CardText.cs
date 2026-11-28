using System.Collections.Generic;

namespace Cardian
{
    /// <summary>카드 위·상세 상자 문구(Docs/UI_SPEC.md 5-3, 모두 측정해 62px 이하로 맞춘 문구).</summary>
    public static class CardText
    {
        public sealed class Entry
        {
            public string Kind, Line1, Line2, Bonus, Long, BonusLong;
            /// <summary>한 줄 설명(플레이버, Docs/STORY/03_text_guide.md 3절). 덱 인벤토리·도감에서만 보인다(사용자 결정).</summary>
            public string Flavor;
        }

        static readonly Dictionary<string, Entry> Map = new Dictionary<string, Entry>
        {
            ["slash"] = new Entry { Kind = "공격", Line1 = "피해 6", Long = "적에게 피해 6.", Flavor = "스승의 마당에서 만 번 휘두른 형." },
            ["chain_thrust"] = new Entry { Kind = "공격", Line1 = "피해 4", Bonus = "① 2회 타격", Long = "피해 4. 1번 칸이면 사슬 대시로 2회 타격.", BonusLong = "① 자리 보너스: 2회 타격", Flavor = "던져 걸고, 당겨 날아간다." },
            ["arcane_slash"] = new Entry { Kind = "공격", Line1 = "마법 피해 5", Bonus = "③ 피해 +4", Long = "마법 피해 5. 3번 칸이면 피해 +4.", BonusLong = "③ 자리 보너스: 피해 +4", Flavor = "칼날을 따라 긋는 푸른 선 하나." },
            ["hone"] = new Entry { Kind = "강화", Line1 = "오른쪽 공격", Line2 = "피해 ×1.5", Long = "오른쪽 칸 공격 피해 ×1.5.", Flavor = "다음 일격을 위한 숨 고르기." },
            ["rune"] = new Entry { Kind = "강화", Line1 = "오른쪽 공격", Line2 = "피해 +3", Bonus = "① 모든 공격 +2", Long = "오른쪽 칸 공격 피해 +3. 1번 칸이면 이번 턴 모든 공격 +2.", BonusLong = "① 자리 보너스: 모든 공격 +2", Flavor = "오르딘이 제일 아끼던 패." },
            ["guard"] = new Entry { Kind = "방어", Line1 = "받는 피해 -5", Bonus = "③ 받는 피해 -8", Long = "받는 피해 -5. 3번 칸이면 -8.", BonusLong = "③ 자리 보너스: 받는 피해 -8", Flavor = "못 피하면, 덜 아프게." },
            ["potion"] = new Entry { Kind = "회복", Line1 = "HP +6 회복", Bonus = "② 회복 +3", Long = "HP 6 회복. 2번 칸이면 +3 더.", BonusLong = "② 자리 보너스: 회복 +3", Flavor = "모른힐 약초꾼의 쓴맛." },
            ["parry"] = new Entry { Kind = "방어", Line1 = "적이 이 칸을", Line2 = "노리면 경합", Long = "적이 이 칸을 노리면 WASD 경합. 성공하면 반격.", Flavor = "결을 읽어 흘려라. 칼이 먼저 안다." },
            ["chain_hook"] = new Entry { Kind = "공격", Line1 = "피해 3", Line2 = "적 공격 -3", Long = "피해 3. 맞은 적은 이번 턴 공격 피해 -3.", Flavor = "미렐의 첫 각인. 선이 곧다." },
            ["deft_parry"] = new Entry { Kind = "방어", Line1 = "패링 +", Line2 = "경합 키 -1", Long = "패링과 같다. 경합 키가 하나 줄어든다(최소 3개).", Flavor = "맞댐의 마당, 얼굴 없는 석상의 형." },
        };

        public static Entry Get(CardDef c) =>
            Map.TryGetValue(c.Id, out var e) ? e : new Entry { Kind = c.KindName, Line1 = c.Desc, Bonus = c.BonusDesc, Long = c.Desc, BonusLong = c.BonusDesc };
    }
}
