using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>대장간 제작법: 은화 + 보관함 유실물 → 장비 하나.</summary>
    public sealed class Recipe
    {
        public string Equip;
        public int Silver;
        public string[] Loot;
        public int[] Count;
    }

    /// <summary>
    /// 토르벤의 대장간(사용자 11-30, GDD_TOWER 6절 · 3단계).
    /// 제작 = 은화 + 탑에서 들고 나온 유실물(보관함)로 새 장비. 마력 장비는 여기서만 나온다
    /// (사용자 "마법 피해는 대장간에서 새 장비를 '제작'하며 '마력' 스탯으로 증가").
    /// 강화 = 무기마다 +1~+5. 공격력 무기는 공격력, 마력이 공격력보다 큰 무기는 마력이 1씩 오른다.
    /// </summary>
    public static class Forge
    {
        public const int MaxLevel = 5;
        public static readonly int[] UpgradeCost = { 20, 40, 70, 110, 160 };

        public static readonly Recipe[] Recipes =
        {
            R("eq_sword_rune", 40, "loot_rune_stone", 2, "loot_silver_ingot", 1),
            R("eq_sword_iron", 40, "loot_iron_helmet", 1, "loot_rusty_gear", 2),
            R("eq_coat_mana", 30, "loot_pearl", 1, "loot_feather", 2),
            R("eq_acc_eye_ring", 30, "loot_monster_eye", 2, "loot_silver_coin", 1),
            R("eq_acc_ruby", 60, "loot_cut_ruby", 1, "loot_gold_ingot", 1),
        };

        static Recipe R(string eq, int silver, string a, int na, string b, int nb) =>
            new Recipe { Equip = eq, Silver = silver, Loot = new[] { a, b }, Count = new[] { na, nb } };

        /// <summary>보관함에 그 유실물이 몇 개 있나.</summary>
        public static int Have(GameState s, string loot) { int n = 0; foreach (var id in s.Stash) if (id == loot) n++; return n; }

        /// <summary>못 만들면 이유, 만들 수 있으면 null.</summary>
        public static string CraftBlock(GameState s, Recipe r)
        {
            if (r == null || Items.Equip(r.Equip) == null) return "모르는 장비예요";
            if (s.OwnedEquip(r.Equip) > 0) return "이미 가졌어요";
            for (int i = 0; i < r.Loot.Length; i++) if (Have(s, r.Loot[i]) < r.Count[i]) return "재료가 모자라요";
            if (s.Silver < r.Silver) return "은화가 모자라요";
            return null;
        }

        /// <summary>재료(보관함)와 은화를 쓰고 장비를 얻는다.</summary>
        public static bool Craft(GameState s, Recipe r)
        {
            if (CraftBlock(s, r) != null) return false;
            for (int i = 0; i < r.Loot.Length; i++)
                for (int k = 0; k < r.Count[i]; k++) s.Stash.Remove(r.Loot[i]);
            s.Silver -= r.Silver;
            s.GrantEquip(r.Equip);
            return true;
        }

        public static int Level(GameState s, string weapon) => weapon != null && s.Forged.TryGetValue(weapon, out int lv) ? lv : 0;

        /// <summary>강화가 마력을 올리는 무기인가(마력이 공격력보다 크면).</summary>
        public static bool MagicWeapon(EquipDef e) => e != null && e.Magic > e.Atk;

        /// <summary>다음 강화 값(다 벼렸으면 0).</summary>
        public static int NextCost(GameState s, string weapon) { int lv = Level(s, weapon); return lv >= MaxLevel ? 0 : UpgradeCost[lv]; }

        public static string UpgradeBlock(GameState s, string weapon)
        {
            var e = Items.Equip(weapon);
            if (e == null || e.Slot != EquipSlot.Weapon || s.OwnedEquip(weapon) == 0) return "가진 무기가 아니에요";
            if (Level(s, weapon) >= MaxLevel) return "다 벼렸어요";
            if (s.Silver < NextCost(s, weapon)) return "은화가 모자라요";
            return null;
        }

        public static bool Upgrade(GameState s, string weapon)
        {
            if (UpgradeBlock(s, weapon) != null) return false;
            s.Silver -= NextCost(s, weapon);
            s.Forged[weapon] = Level(s, weapon) + 1;
            return true;
        }

        /// <summary>그 무기를 끼면 강화로 더해지는 보정.</summary>
        public static void AddLevel(ref HeroGear g, GameState s, string weapon)
        {
            int lv = Level(s, weapon);
            if (lv <= 0) return;
            if (MagicWeapon(Items.Equip(weapon))) g.Magic += lv; else g.Atk += lv;
        }

        /// <summary>
        /// 장비 효과 글(강화까지 더한 값, UI 검수 #18 W7): 강화 0이면 정의의 글 그대로,
        /// 강화가 있으면 공격력·마력을 다시 세어 "공격력 +1 · 마력 +4"(+ 경합 시간 등 그 밖의 효과).
        /// </summary>
        public static string EffectOf(GameState s, string id)
        {
            var e = Items.Equip(id);
            if (e == null) return "";
            int lv = Level(s, id);
            if (lv <= 0) return e.Effect;
            bool mw = MagicWeapon(e);
            int atk = e.Atk + (mw ? 0 : lv), mag = e.Magic + (mw ? lv : 0);
            var l = new List<string>();
            if (atk != 0) l.Add($"공격력 +{atk}");
            if (mag != 0) l.Add($"마력 +{mag}");
            if (Math.Abs(e.ClashTime) > 0.001f) l.Add($"경합 {(e.ClashTime > 0 ? "+" : "−")}{Math.Abs(e.ClashTime):0.0}초");
            if (e.MaxHp != 0) l.Add($"HP 최대 +{e.MaxHp}");
            return string.Join(" · ", l);
        }

        /// <summary>장비 이름 + 강화 단계("손에 익은 한손검 +2").</summary>
        public static string NameOf(GameState s, string id)
        {
            var e = Items.Equip(id);
            if (e == null) return "";
            int lv = Level(s, id);
            return lv > 0 ? $"{e.Name} +{lv}" : e.Name;
        }
    }

    /// <summary>
    /// 미렐의 각인대(카드 가게, 사용자 11-30): 출근(판)할 때마다 카드 5장이 바뀐다. 가장 높이 오른 층이 높을수록 높은 등급이 나온다.
    /// 산 카드는 보유 카드로(종류마다 Shops.CardCap장까지) → Tab 덱에서 넣는다.
    /// </summary>
    public static class CardShop
    {
        public const int Size = 5;
        /// <summary>등급별 값: 노말 · 희귀 · 영웅 · 전설.</summary>
        public static readonly int[] Price = { 25, 50, 100, 180 };

        /// <summary>판이 바뀌었거나 비었으면 새로 채운다.</summary>
        public static void Ensure(GameState s)
        {
            if (s.CardStock.Count > 0 && s.CardStockAt == s.TowerRuns) return;
            Refresh(s, new Rng(Environment.TickCount ^ (s.TowerRuns * 7919)));
        }

        public static void Refresh(GameState s, Rng rng)
        {
            s.CardStock.Clear();
            s.CardStockAt = s.TowerRuns;
            for (int tries = 0; s.CardStock.Count < Size && tries < 60; tries++)
            {
                int want = Rarity.Of(rng.Range(0, 100) + s.TowerBest * 4);
                CardDef pick = null;
                for (int r = want; r >= 0 && pick == null; r--)
                {
                    var c = new List<CardDef>();
                    foreach (var d in Cards.All) if (d.Rarity == r && !s.CardStock.Contains(d.Id)) c.Add(d);
                    if (c.Count > 0) pick = c[rng.Range(0, c.Count)];
                }
                if (pick != null) s.CardStock.Add(pick.Id);
            }
        }

        public static int PriceOf(string id) { var c = Cards.Get(id); return c == null ? 0 : Price[Math.Max(0, Math.Min(3, c.Rarity))]; }
    }
}
