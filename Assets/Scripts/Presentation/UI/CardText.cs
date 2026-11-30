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
            // 용어(사용자 11-30): 공격 = "피해 n"(물리 = 빨강) · "마법 피해 n"(파랑) · 막기 카드 = "방어도 n"(이번 턴 동안, 막은 만큼 줄어듦)
            ["slash"] = new Entry { Kind = "공격", Line1 = "피해 6", Long = "물리 피해 6.", Flavor = "스승의 마당에서 만 번 휘두른 형." },
            ["chain_thrust"] = new Entry { Kind = "공격", Line1 = "피해 4", Bonus = "① 2회 타격", Long = "물리 피해 4. 1번 칸이면 사슬 대시로 2회 타격.", BonusLong = "① 자리 보너스: 2회 타격", Flavor = "던져 걸고, 당겨 날아간다." },
            ["arcane_slash"] = new Entry { Kind = "공격", Line1 = "마법 피해 5", Line2 = "[공명]", Bonus = "③ 마법 피해 +4", Long = "마법 피해 5. [공명]: ①과 ③에 띄워 놓은 두 장이 모두 [공명]이면 둘 다 +4.", BonusLong = "③ 자리 보너스: 마법 피해 +4", Flavor = "칼날을 따라 긋는 푸른 선 하나." },
            ["hone"] = new Entry { Kind = "강화", Line1 = "오른쪽 공격", Line2 = "피해 ×1.5", Long = "오른쪽 칸 공격 피해 ×1.5.", Flavor = "다음 일격을 위한 숨 고르기." },
            ["rune"] = new Entry { Kind = "강화", Line1 = "오른쪽 공격", Line2 = "피해 +3", Bonus = "① 모든 공격 +2", Long = "오른쪽 칸 공격 피해 +3. 1번 칸이면 이번 턴 모든 공격 +2.", BonusLong = "① 자리 보너스: 모든 공격 +2", Flavor = "오르딘이 제일 아끼던 패." },
            ["guard"] = new Entry { Kind = "방어", Line1 = "방어도 5", Bonus = "③ 방어도 8", Long = "방어도 5. 이번 턴 동안 그만큼 피해를 막고, 막은 만큼 줄어든다. 3번 칸이면 방어도 8.", BonusLong = "③ 자리 보너스: 방어도 8", Flavor = "못 피하면, 덜 아프게." },
            ["potion"] = new Entry { Kind = "회복", Line1 = "최대 HP 15%", Line2 = "회복", Bonus = "② 25% 회복", Long = "최대 HP의 15% 회복(올림). 2번 칸이면 25%.", BonusLong = "② 자리 보너스: 최대 HP 25% 회복", Flavor = "모른힐 약초꾼의 쓴맛." },
            ["parry"] = new Entry { Kind = "방어", Line1 = "적이 이 칸을", Line2 = "노리면 경합", Long = "적이 이 칸을 노리면 WASD 경합. 성공하면 반격.", Flavor = "결을 읽어 흘려라. 칼이 먼저 안다." },
            ["chain_hook"] = new Entry { Kind = "공격", Line1 = "피해 3", Line2 = "적 공격 -3", Long = "물리 피해 3. 맞은 적은 이번 턴 공격 피해 -3.", Flavor = "미렐의 첫 각인. 선이 곧다." },
            // ── 묵직한 전사(Docs/CARD_TREES.md) — 한 줄 설명은 임시(스토리 세션이 다듬음)
            ["horizontal_slash"] = new Entry { Kind = "공격", Line1 = "피해 7", Line2 = "[검술]", Bonus = "콤보: +4", Long = "물리 피해 7. [검술]: 칸 효과(선제·마무리)를 받지 않고, 왼쪽 칸이 [검술]이면 콤보.", BonusLong = "콤보(왼쪽 칸 [검술]): 피해 +4", Flavor = "옆으로 크게, 한 번에." },
            ["power_up"] = new Entry { Kind = "강화", Line1 = "이번 턴 물리", Line2 = "공격 +2", Long = "이번 턴 모든 물리 공격 피해 +2(마법·도구 제외).", Flavor = "숨을 들이쉬고 칼자루를 고쳐 쥔다." },
            ["deep_slash"] = new Entry { Kind = "공격", Line1 = "피해 10", Long = "물리 피해 10. 베기의 상위 형.", Flavor = "베기보다 한 치 더 깊게." },
            ["flurry"] = new Entry { Kind = "공격", Line1 = "피해 5×2", Line2 = "[검술]", Bonus = "콤보: 3회", Long = "물리 피해 5를 2번. [검술]: 칸 효과 없음. 왼쪽 칸이 [검술]이면 콤보: 3번.", BonusLong = "콤보(왼쪽 칸 [검술]): 3회 타격", Flavor = "멈추지 않는 칼끝." },
            ["brace"] = new Entry { Kind = "방어", Line1 = "방어도 6", Line2 = "[검술]", Bonus = "콤보: +5", Long = "방어도 6. [검술]: 왼쪽 칸이 [검술]이면 콤보: 방어도 +5.", BonusLong = "콤보(왼쪽 칸 [검술]): 방어도 +5", Flavor = "칼을 세우고, 발을 박는다." },
            ["crush"] = new Entry { Kind = "공격", Line1 = "피해 12", Line2 = "적 공격 -3", Bonus = "[검술] 콤보 +8", Long = "물리 피해 12. 맞은 적은 이번 턴 공격 -3. [검술]: 칸 효과 없음, 왼쪽이 [검술]이면 콤보.", BonusLong = "콤보(왼쪽 칸 [검술]): 피해 +8", Flavor = "위에서 아래로, 무게를 실어." },
            ["resolve"] = new Entry { Kind = "강화", Line1 = "이번 싸움", Line2 = "공격력 +1", Long = "이번 싸움 동안 공격력 +1(오른쪽 칸부터, 쓸 때마다 쌓인다).", Flavor = "칼을 땅에 꽂고 숨을 고른다." },
            ["flash_cut"] = new Entry { Kind = "공격", Line1 = "피해 15", Line2 = "앞 물리마다+5", Long = "물리 피해 15. 이번 턴 앞 칸에서 쓴 물리 공격 1장마다 +5. 베기의 최상위 형.", Flavor = "빛이 먼저 지나가고, 소리는 나중에." },
            // ── 마력 베기
            ["imbue"] = new Entry { Kind = "강화", Line1 = "오른쪽 마법", Line2 = "피해 +4", Long = "오른쪽 칸 마법 피해 +4. 2번 칸이면 양옆에(연계).", Flavor = "칼날에 푸른 숨을 불어 넣는다." },
            ["arcane_pierce"] = new Entry { Kind = "공격", Line1 = "마법 피해 8", Line2 = "[공명]", Bonus = "① 절반", Long = "마법 피해 8. 1번 칸이면 절반. [공명]: ①과 ③에 [공명] 두 장을 띄워 놓으면 둘 다 +4.", BonusLong = "① 자리: 피해 절반", Flavor = "가늘게, 깊게." },
            ["overcharge"] = new Entry { Kind = "강화", Line1 = "오른쪽 마법", Line2 = "×1.5 무방비3", Long = "오른쪽 칸 마법 피해 ×1.5(2번 칸이면 양옆). 대가: 이번 턴 받는 피해 +3.", Flavor = "넘치는 마력은 몸을 먼저 긁는다." },
            ["mana_veil"] = new Entry { Kind = "방어", Line1 = "방어도 4", Bonus = "② 마법당 +3", Long = "방어도 4. 2번 칸이면 이번 턴 놓은 마법 공격 1장마다 방어도 +3.", BonusLong = "② 자리: 마법 공격 1장마다 방어도 +3", Flavor = "얇지만, 한 번은 막는다." },
            ["twin_wave"] = new Entry { Kind = "공격", Line1 = "마법 피해 6", Bonus = "② 2회", Long = "마법 피해 6. 2번 칸이면 2번.", BonusLong = "② 자리: 2회 타격", Flavor = "검기 하나, 그림자 하나." },
            ["mana_burst"] = new Entry { Kind = "공격", Line1 = "마법 피해 18", Line2 = "[공명] 무방비2", Bonus = "③에서만", Long = "마법 피해 18. 3번 칸이 아니면 피해 0. [공명]. 대가: 이번 턴 받는 피해 +2.", BonusLong = "③ 자리에서만 발동", Flavor = "모은 것을 한 번에 놓는다." },
            ["star_cleave"] = new Entry { Kind = "공격", Line1 = "마력 베기당", Line2 = "마법 피해 3", Bonus = "[공명] 최대 8장", Long = "덱 속 마력 베기 1장마다 마법 피해 3(최대 8장 = 24). [공명].", Flavor = "별빛 한 줄로 어둠을 가른다." },
            // ── 사슬·도구
            ["shuriken"] = new Entry { Kind = "공격", Line1 = "모든 적", Line2 = "피해 3", Bonus = "[도구]", Long = "모든 적에게 물리 피해 3. [도구]: 공격력·칸 효과를 받지 않는다.", Flavor = "작고, 많고, 빠르다." },
            ["smoke_bomb"] = new Entry { Kind = "방어", Line1 = "적 공격 -3", Line2 = "[도구]", Bonus = "① 첫 타 빗나감", Long = "이번 턴 적 공격 피해 -3. 1번 칸이면 적의 첫 공격이 빗나간다.", BonusLong = "① 자리: 첫 공격 빗나감", Flavor = "보이지 않으면 맞지 않는다." },
            ["chain_bind"] = new Entry { Kind = "공격", Line1 = "피해 2", Bonus = "① 적이 ② 노림", Long = "물리 피해 2. 1번 칸이면 맞은 적은 이번 턴 2번 칸을 노린다(그 칸에 패링을 두자).", BonusLong = "① 자리: 맞은 적이 2번 칸을 노림", Flavor = "감긴 쪽으로 몸이 돈다." },
            ["caltrops"] = new Entry { Kind = "방어", Line1 = "노린 적에게", Line2 = "피해 6", Bonus = "[도구]", Long = "이 칸을 노린 적이 피해 6을 입는다(공격은 그대로 맞는다). [도구].", Flavor = "발밑을 조심해." },
            ["chain_skewer"] = new Entry { Kind = "공격", Line1 = "피해 3", Line2 = "적 공격 -2", Bonus = "① 3회", Long = "물리 피해 3, 맞은 적은 이번 턴 공격 -2. 1번 칸이면 3번 꿰뚫는다.", BonusLong = "① 자리: 3회 타격", Flavor = "한 줄에 꿰어 끌어당긴다." },
            ["weight_hook"] = new Entry { Kind = "강화", Line1 = "③ 공격", Line2 = "한 타마다 +2", Bonus = "① 한 타 +4", Long = "3번 칸 공격의 한 타마다 피해 +2. 1번 칸에 두면 +4. 사슬 난무와 함께.", BonusLong = "① 자리: 한 타마다 +4", Flavor = "사슬 끝의 쇳덩이가 무게를 싣는다." },
            ["chain_frenzy"] = new Entry { Kind = "공격", Line1 = "피해 1×8", Bonus = "무게추와 함께", Long = "물리 피해 1을 8번(한 타마다 치명타). 무게추 걸기와 함께 ③에서 크게 터진다.", Flavor = "사슬이 여덟 갈래로 휘몰아친다." },
            ["deft_parry"] = new Entry { Kind = "방어", Line1 = "패링 +", Line2 = "경합 키 -1", Long = "패링과 같다. 경합 키가 하나 줄어든다(최소 3개).", Flavor = "맞댐의 마당, 얼굴 없는 석상의 형." },
        };

        public static Entry Get(CardDef c) =>
            Map.TryGetValue(c.Id, out var e) ? e : new Entry { Kind = c.KindName, Line1 = c.Desc, Bonus = c.BonusDesc, Long = c.Desc, BonusLong = c.BonusDesc };
    }
}
