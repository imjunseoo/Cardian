using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>소모품을 쓰면 일어나는 일(Docs/ITEM_STATS_DRAFT.md).</summary>
    public enum UseEffect { Heal, NextFullHp, NextWhet, Throw, Rest }

    /// <summary>소모품(쓰면 사라짐). 이름·설명 = 대본 06 17-1, 수치 = ITEM_STATS_DRAFT, 그림 = ui_items/Layer.</summary>
    public sealed class ConsumableDef
    {
        public string Id, Layer, Name, Flavor, Effect;
        public UseEffect Use;
        public int Value, Price;
        public bool Field, Battle;
        /// <summary>"다음 싸움" 효과: 필드에서 써 두면 다음 싸움이 시작될 때 쓰인다.</summary>
        public bool Pending => Use == UseEffect.NextFullHp || Use == UseEffect.NextWhet;
    }

    public enum EquipSlot { Weapon, Coat, Acc }

    /// <summary>장비(칸에 끼우고 뺌). 겉모습은 바뀌지 않고 능력치만(사용자 확정 11-26).</summary>
    public sealed class EquipDef
    {
        public string Id, Layer, Name, Flavor, Effect;
        public EquipSlot Slot;
        public int Atk, Block, DmgReduce, MaxHp, ChainFlat, SilverPct;
        /// <summary>마력: 마법 공격 피해에 더함(대장간 제작 장비, 사용자 11-30).</summary>
        public int Magic;
        public float ClashTime;
        public bool Basic => Atk == 0 && Magic == 0 && Block == 0 && DmgReduce == 0 && MaxHp == 0 && ChainFlat == 0 && SilverPct == 0 && ClashTime == 0f;
    }

    /// <summary>낀 장비를 모두 더한 능력치 보정(전투에 넘긴다).</summary>
    public struct HeroGear
    {
        /// <summary>Atk = 공격력(물리 공격 피해에 더함) · Magic = 마력(마법 공격 피해에 더함, 사용자 11-30) · Block = 방어도 카드에 더하는 방어도 · CritChance/CritDamage = 치명타 확률·피해(%) ·
        /// TurnBlock = 매 턴 시작 방어도 · BattleBlock = 싸움 첫 턴 방어도(아티팩트).</summary>
        public int Atk, Block, DmgReduce, MaxHp, ChainFlat, SilverPct;
        public int CritChance, CritDamage, TurnBlock, BattleBlock;
        public int Magic;
        public float ClashTime;
        /// <summary>행동 아티팩트(12-08 "재미"): 경합 이기면 HP 회복 · ③ 공격 두 번 발동 · 강화가 양옆 칸 모두에 · 적을 쓰러뜨리면 HP 회복.</summary>
        public int ParryHeal, FinisherTwice, WideBuff, KillHeal;

        public const float ClashMin = 2.4f;

        public float ClashLimit(float baseTime) => Math.Max(ClashMin, baseTime + ClashTime);
        public int Silver(int s) => SilverPct > 0 ? (int)Math.Ceiling(s * (100 + SilverPct) / 100.0 - 1e-9) : s;
        public int Taken(int raw) => raw <= 0 ? 0 : Math.Max(1, raw - DmgReduce);

        /// <summary>다른 보정(아티팩트 합 등)을 그대로 더한다.</summary>
        public void Add(HeroGear t)
        {
            Atk += t.Atk; Block += t.Block; DmgReduce += t.DmgReduce; MaxHp += t.MaxHp; ChainFlat += t.ChainFlat; SilverPct += t.SilverPct;
            CritChance += t.CritChance; CritDamage += t.CritDamage; TurnBlock += t.TurnBlock; BattleBlock += t.BattleBlock; ClashTime += t.ClashTime;
            Magic += t.Magic;
            ParryHeal += t.ParryHeal; FinisherTwice += t.FinisherTwice; WideBuff += t.WideBuff; KillHeal += t.KillHeal;
        }

        public void Add(EquipDef e)
        {
            if (e == null) return;
            Atk += e.Atk; Block += e.Block; DmgReduce += e.DmgReduce; MaxHp += e.MaxHp; Magic += e.Magic;
            ChainFlat += e.ChainFlat; SilverPct += e.SilverPct; ClashTime += e.ClashTime;
        }
    }

    public static class Items
    {
        public const string SwordStart = "eq_sword_start", CoatStart = "eq_coat_start";

        public static readonly ConsumableDef[] Consumables =
        {
            new ConsumableDef { Id = "use_salve", Layer = "salve", Name = "약초 연고", Flavor = "모른힐 약초꾼의 쓴 연고.", Effect = "HP 10 회복", Use = UseEffect.Heal, Value = 10, Price = 12, Field = true, Battle = true },
            new ConsumableDef { Id = "use_dried_mushroom", Layer = "dried_mushroom", Name = "말린 버섯", Flavor = "구룩표. 씹을수록 고소하다.", Effect = "HP 5 회복", Use = UseEffect.Heal, Value = 5, Price = 5, Field = true, Battle = true },
            new ConsumableDef { Id = "use_dew_soup", Layer = "dew_soup", Name = "이슬갓 수프", Flavor = "속이 따뜻해진다. 진짜로.", Effect = "HP 20 회복", Use = UseEffect.Heal, Value = 20, Price = 25, Field = true, Battle = true },
            new ConsumableDef { Id = "use_lunchbox", Layer = "lunchbox", Name = "미나의 도시락", Flavor = "식어도 맛있다. 출근길용.", Effect = "다음 싸움을 HP 가득으로 시작", Use = UseEffect.NextFullHp, Field = true },
            new ConsumableDef { Id = "use_whetstone", Layer = "whetstone", Name = "숫돌", Flavor = "날을 한 번 더 세운다.", Effect = "다음 싸움 첫 공격 피해 +4", Use = UseEffect.NextWhet, Value = 4, Price = 15, Field = true },
            new ConsumableDef { Id = "use_vine_stone", Layer = "vine_stone", Name = "덩굴 감은 돌", Flavor = "투석 고블린의 돌. 던질 만하다.", Effect = "적 하나에 피해 5", Use = UseEffect.Throw, Value = 5, Battle = true },
            new ConsumableDef { Id = "use_tinder", Layer = "tinder", Name = "각인 부싯깃", Flavor = "젖은 숲에서도 불이 붙는다.", Effect = "필드 아무 데서나 쉬기 한 번", Use = UseEffect.Rest, Price = 30, Field = true },
        };

        public static readonly EquipDef[] Equips =
        {
            new EquipDef { Id = SwordStart, Layer = "sword_start", Slot = EquipSlot.Weapon, Name = "손에 익은 한손검", Flavor = "삼 년째 같은 칼. 손에 맞는다.", Effect = "기본 장비" },
            new EquipDef { Id = "eq_sword_rust", Layer = "sword_rust", Slot = EquipSlot.Weapon, Name = "톱날 한손검", Flavor = "녹슨 이빨의 쇠막대를 벼렸다.", Effect = "공격력 +2 · 경합 −0.3초", Atk = 2, ClashTime = -0.3f },
            new EquipDef { Id = CoatStart, Layer = "coat_start", Slot = EquipSlot.Coat, Name = "줄인 남색 코트", Flavor = "스승 코트를 줄였다. 소매가 삐뚤다.", Effect = "기본 장비" },
            new EquipDef { Id = "eq_coat_wool", Layer = "coat_wool", Slot = EquipSlot.Coat, Name = "양털 안감 코트", Flavor = "솜털이 털로 안을 댔다.", Effect = "받는 피해 −1", DmgReduce = 1 },
            new EquipDef { Id = "eq_coat_ordin", Layer = "coat_ordin", Slot = EquipSlot.Coat, Name = "오르딘의 코트", Flavor = "소매 끝 바느질이 삐뚤다.", Effect = "HP 최대 +10", MaxHp = 10 },
            new EquipDef { Id = "eq_acc_gear", Layer = "acc_gear", Slot = EquipSlot.Acc, Name = "톱니 부적", Flavor = "구룩이 귀에 걸던 작은 톱니.", Effect = "경합 시간 +0.3초", ClashTime = 0.3f },
            new EquipDef { Id = "eq_acc_wrist", Layer = "acc_wrist", Slot = EquipSlot.Acc, Name = "가죽 손목띠", Flavor = "헬다가 젊을 때 감던 것.", Effect = "막기 카드 방어도 +2", Block = 2 },
            new EquipDef { Id = "eq_acc_chain_ring", Layer = "acc_chain_ring", Slot = EquipSlot.Acc, Name = "물레 사슬 고리", Flavor = "토르벤이 사슬 단검에 달아 줬다.", Effect = "사슬 찌르기 피해 +1", ChainFlat = 1 },
            // 대장간 제작(Forge.Recipes, 사용자 11-30) — 한 줄 설명 = 스토리 세션(story_village3_text.json)
            new EquipDef { Id = "eq_sword_rune", Layer = "sword_rune", Slot = EquipSlot.Weapon, Name = "룬 새긴 검", Flavor = "칼등에 박은 룬이 푸르게 운다.", Effect = "공격력 +1 · 마력 +2", Atk = 1, Magic = 2 },
            new EquipDef { Id = "eq_sword_iron", Layer = "sword_iron", Slot = EquipSlot.Weapon, Name = "무쇠 덧날 검", Flavor = "투구를 녹여 덧댄 날. 묵직하다.", Effect = "공격력 +3", Atk = 3 },
            new EquipDef { Id = "eq_coat_mana", Layer = "coat_mana", Slot = EquipSlot.Coat, Name = "푸른 실 코트", Flavor = "깃털 실로 누빈 안감, 진주 단추.", Effect = "마력 +1 · HP 최대 +5", Magic = 1, MaxHp = 5 },
            new EquipDef { Id = "eq_acc_eye_ring", Layer = "acc_eye_ring", Slot = EquipSlot.Acc, Name = "눈돌 반지", Flavor = "이끼 눈돌 두 알이 서로를 본다.", Effect = "마력 +2", Magic = 2 },
            new EquipDef { Id = "eq_acc_ruby", Layer = "acc_ruby", Slot = EquipSlot.Acc, Name = "홍옥 목걸이", Flavor = "금줄에 홍옥 한 알. 손이 따뜻하다.", Effect = "마력 +3", Magic = 3 },
            new EquipDef { Id = "eq_acc_stamp", Layer = "acc_stamp", Slot = EquipSlot.Acc, Name = "출근 도장 부적", Flavor = "모아가 도장 하나를 더 팠다.", Effect = "싸움 은화 +20%", SilverPct = 20 },
        };

        static Dictionary<string, ConsumableDef> _use;
        static Dictionary<string, EquipDef> _eq;

        public static ConsumableDef Use(string id)
        {
            if (id == null) return null;
            if (_use == null) { _use = new Dictionary<string, ConsumableDef>(); foreach (var c in Consumables) _use[c.Id] = c; }
            return _use.TryGetValue(id, out var d) ? d : null;
        }

        public static EquipDef Equip(string id)
        {
            if (id == null) return null;
            if (_eq == null) { _eq = new Dictionary<string, EquipDef>(); foreach (var e in Equips) _eq[e.Id] = e; }
            return _eq.TryGetValue(id, out var d) ? d : null;
        }
    }
}
