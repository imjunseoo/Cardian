using System;

namespace Cardian
{
    /// <summary>밸런스 수치는 여기에만(GDD 5·6절).</summary>
    public static class Stats
    {
        public const int SlotCount = 3;
        public const int HandSize = 6;
        public const int HeroMaxHp = 40;

        // 칸 성격
        public const int VanguardFlat = 2;      // 1칸 선제: 공격 +2
        public const float FinisherMult = 1.5f; // 3칸 마무리: 공격 ×1.5
        // 강화
        public const float HoneMult = 1.5f;
        public const int RuneAllFlat = 2;       // 룬 각인 1칸: 이번 턴 모든 공격 +2
        // 카드 자리 보너스
        public const int ChainDashHits = 2;     // 사슬 찌르기 1칸
        public const int ArcaneFinishFlat = 4;  // 마력 베기 3칸
        public const int GuardFinishBlock = 8;  // 막기 3칸
        public const int PotionLinkExtra = 3;   // 응급약 2칸

        // 패링 경합
        public const float ClashTime = 3f;
        public const int ClashMinKeys = 4;
        public const int ClashMaxKeys = 6;
        public const int CounterBase = 6;
        public const int CounterPerKey = 2;

        public static readonly string[] SlotNames = { "선제", "연계", "마무리" };

        /// <summary>피해 = floor((기본 + 가산) × 배수)</summary>
        public static int AttackDamage(int baseDmg, int flat, float mult) =>
            (int)Math.Floor((baseDmg + flat) * (double)mult + 1e-6);

        public static int CounterDamage(int keys) => CounterBase + CounterPerKey * keys;
    }

    public sealed class EnemyDef
    {
        public readonly string Id, Name;
        public readonly int MaxHp, AtkMin, AtkMax;
        /// <summary>쓰러뜨리면 주는 은화(닢) 범위. 잡몹 보상은 은화만.</summary>
        public readonly int SilverMin, SilverMax;

        public EnemyDef(string id, string name, int maxHp, int atkMin, int atkMax, int silverMin = 0, int silverMax = 0)
        {
            Id = id; Name = name; MaxHp = maxHp; AtkMin = atkMin; AtkMax = atkMax;
            SilverMin = silverMin; SilverMax = silverMax;
        }
    }

    public static class Enemies
    {
        public static readonly EnemyDef MossGoblin = new EnemyDef("moss_goblin", "이끼 고블린", 30, 7, 9, 6, 10);
    }
}
