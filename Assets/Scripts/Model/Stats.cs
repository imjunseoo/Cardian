using System;

namespace Cardian
{
    /// <summary>밸런스 수치는 여기에만(GDD 5·6절).</summary>
    public static class Stats
    {
        public const int SlotCount = 3;
        public const int HandSize = 6;
        public const int HeroMaxHp = 40;

        // 칸 성격(사용자 11-30: 미루려다 "제대로 적용되는 것을 확인" → 그대로 둠)
        public const int VanguardFlat = 2;      // 1칸 선제: 공격 +2
        public const float FinisherMult = 1.5f; // 3칸 마무리: 공격 ×1.5
        // 치명타(사용자 11-30): 기본 확률 5% · 피해 +50%(=×1.5). 장비·아티팩트가 더한다.
        public const int HeroCritChance = 5, HeroCritDamage = 50;
        // 강화
        public const float HoneMult = 1.5f;
        public const int RuneAllFlat = 2;       // 룬 각인 1칸: 이번 턴 모든 공격 +2
        // 카드 자리 보너스
        public const int ChainDashHits = 2;     // 사슬 찌르기 1칸
        public const int ArcaneFinishFlat = 4;  // 마력 베기 3칸
        public const int GuardFinishBlock = 8;  // 막기 3칸: 방어도 8
        /// <summary>응급약(사용자 11-30 "최대 HP 기반 % 회복"): 최대 HP의 15%, 2칸이면 25%(올림).</summary>
        public const int PotionPct = 15, PotionLinkPct = 25;
        public static int PotionHeal(int maxHp, bool link) => (int)Math.Ceiling(maxHp * (link ? PotionLinkPct : PotionPct) / 100.0 - 1e-9);

        // 세 갈래 카드(Docs/CARD_TREES.md, 사용자 11-30) — 시작값
        public const int SweepCombo = 4;            // 횡베기 콤보: 피해 +4
        public const int CrushCombo = 8, CrushWeaken = 3; // 내려찍기 콤보 +8 · 맞은 적 공격 -3
        public const int BraceCombo = 5;            // 버티기 콤보: 방어도 +5
        public const int FlashPerPhys = 5;          // 일섬: 앞 칸 물리 공격 1장마다 +5
        public const int ResonanceFlat = 4;         // 공명(①·③ 둘 다): 각 +4
        public const float OverchargeMult = 1.5f;   // 과충전: 마법 ×1.5
        // 무방비(과충전 3 · 마력 폭발 2)는 12-09 사용자 요청으로 없앰
        public const int VeilPerMagic = 3;          // 마력 장막(②): 마법 카드 1장마다 방어도 +3
        public const int StarMaxCount = 8;          // 별 가르기: 덱 속 마력 베기 최대 8장
        public const int FrenzyHits = 8;            // 사슬 난무 타수
        public const int WeightFirst = 4;           // 무게추 걸기 ①이면 한 타 +4(아니면 +2)
        public const int SkewerWeaken = 2;          // 사슬 꿰기: 맞은 적 공격 -2

        // 패링 경합
        public const float ClashTime = 3f;
        /// <summary>완벽 패링(11-27 "잘하는 사람이 보상받는 구간"): 보통 경합을 제한 시간의 이 비율 이상 남기고 끝내면 반격 피해 ×PerfectMul(올림).</summary>
        public const float PerfectLeft = 0.5f;
        public const float PerfectMul = 1.5f;
        public const int ClashMinKeys = 4;
        public const int ClashMaxKeys = 6;

        // ── 3장(07 6·15절) ──
        /// <summary>문지기 석상 시험 n번째(0부터 = 넘은 시험 수)의 경합 키: 4 → 5 → 6.</summary>
        public static int TrialKeys(int passed) => 4 + passed;
        /// <summary>시험 경합 시간: 키가 늘수록 0.5초씩 더(6키 = 4초). 07 11-4 "경합 시간은 메인이 정함".</summary>
        public static float TrialTime(int keys) => ClashTime + 0.5f * (keys - 4);
        /// <summary>사슬 걸기: 맞은 적의 이번 턴 공격 피해 −3(최소 1).</summary>
        public const int HookWeaken = 3;
        /// <summary>흘려받기: 경합 키 −1, 최소 3개.</summary>
        public const int DeftKeyMinus = 1, DeftMinKeys = 3;
        public const int CounterBase = 6;
        public const int CounterPerKey = 2;
        /// <summary>튕겨내기 경합(UI_SPEC 15-3): 돌 하나마다 키 3개 · 2.0초. 돌이 여럿이면 무리로 이어 붙인다.</summary>
        public const int StoneKeys = 3;
        public const float StoneTime = 2f;
        /// <summary>사슬 찌르기로 투석 고블린을 지목하면 끌어당겨 한 대마다 +2(06 6절).</summary>
        public const int ChainPullFlat = 2;
        /// <summary>녹슨 이빨 물어뜯기 = 피해 ×2(06 15절 안 A).</summary>
        public const int BiteMult = 2;

        public static readonly string[] SlotNames = { "선제", "연계", "마무리" };

        /// <summary>피해 = floor((기본 + 가산) × 배수)</summary>
        public static int AttackDamage(int baseDmg, int flat, float mult) =>
            (int)Math.Floor((baseDmg + flat) * (double)mult + 1e-6);

        public static int CounterDamage(int keys) => CounterBase + CounterPerKey * keys;
    }

    /// <summary>적이 노릴 칸을 고르는 버릇(「결 보기」 0단계의 힌트, GDD 6-1). None = 매 턴 무작위.</summary>
    /// <summary>
    /// None = 매 턴 무작위(톱니쥐: 두 마리가 같은 칸도) · RepeatHit = 맞은 칸 다시 · FirstSlot = 늘 1칸(투석) ·
    /// IdleFirst = 첫 턴엔 안 치고 그 뒤 RepeatHit(서 있는 놈) · Boss = 1→2→3 → 감기 → 물기(녹슨 이빨, 06 15절).
    /// </summary>
    public enum EnemyHabit { None, RepeatHit, FirstSlot, IdleFirst, Boss, Trial }

    public sealed class EnemyDef
    {
        /// <summary>RepeatHit: 직전 턴에 자기를 마지막으로 때린 칸을 다시 노린다("고블린은 맞았던 데를 또 친대").</summary>
        public EnemyHabit Habit;
        public readonly string Id, Name;
        public readonly int MaxHp, AtkMin, AtkMax;
        /// <summary>쓰러뜨리면 주는 은화(닢) 범위. 잡몹 보상은 은화만.</summary>
        public readonly int SilverMin, SilverMax;
        /// <summary>그림 이름(전투). 아직 없으면 ArtAlt로 대신하고 Tint로 구분한다.</summary>
        public string Art, ArtAlt;
        public float TintR = 1f, TintG = 1f, TintB = 1f;
        /// <summary>멀리서 던지는 적(투석): 다른 적보다 먼저 공격, 패링하면 튕겨내기 경합, 사슬 찌르기 +2.</summary>
        public bool Ranged;
        /// <summary>경합 키 수(0 = 보통 4~6). 녹슨 이빨 = 5.</summary>
        public int ClashKeys;
        /// <summary>3장 문지기 석상: 긴 칼(멀리서 침)·돌에 튕김·경합 쇳불꽃·마지막에 터져 가루(11-28). 시험 세 칸 규칙은 3장 구현 때(07 15절).</summary>
        public bool Statue;
        /// <summary>07 시험 규칙(체력 = 남은 시험 칸, 공격은 튕김, 경합으로만 깎임). 탑 2부 석상(09 ⚑3 B)은 Statue지만 Trial이 아니다(체력제).</summary>
        public bool Trial;
        /// <summary>강적 수식어(12-08): thorns 가시(때리면 되받음) · tough 단단함(턴마다 첫 타 막음) · rage 분노(체력 반 아래 공격 +3) · veil 흐릿함(노림이 안 보임).</summary>
        public string Mod;

        public EnemyDef(string id, string name, int maxHp, int atkMin, int atkMax, int silverMin = 0, int silverMax = 0)
        {
            Id = id; Name = name; MaxHp = maxHp; AtkMin = atkMin; AtkMax = atkMax;
            SilverMin = silverMin; SilverMax = silverMax;
        }
    }

    public static class Enemies
    {
        public static readonly EnemyDef MossGoblin = new EnemyDef("moss_goblin", "이끼 고블린", 30, 7, 9, 6, 10) { Habit = EnemyHabit.RepeatHit, Art = "moss_goblin" };
        /// <summary>무리에 섞여 나오는 작은 놈·큰 놈(1장 목격 2·3, CH1_PLAN 5-2절 임시 수치). 버릇은 같다.</summary>
        public static readonly EnemyDef MossGoblinSmall = new EnemyDef("moss_goblin_small", "작은 이끼 고블린", 14, 3, 5, 2, 4)
            { Habit = EnemyHabit.RepeatHit, Art = "moss_goblin_small", ArtAlt = "moss_goblin", TintR = 0.82f, TintG = 1f, TintB = 0.86f };
        public static readonly EnemyDef MossGoblinBig = new EnemyDef("moss_goblin_big", "큰 이끼 고블린", 38, 8, 10, 10, 14)
            { Habit = EnemyHabit.RepeatHit, Art = "moss_goblin_big", ArtAlt = "moss_goblin", TintR = 1f, TintG = 0.84f, TintB = 0.74f };

        // ── 2장 (06 5절·13-1, 수치는 메인 임시) ──
        public static readonly EnemyDef SlingGoblin = new EnemyDef("sling_goblin", "투석 고블린", 18, 5, 7, 4, 7)
            { Habit = EnemyHabit.FirstSlot, Ranged = true, Art = "vine_slinger", ArtAlt = "moss_goblin_small" };
        // 시작의 숲 몬스터 추가(사용자 11-30 "숲 테마 몬스터 더"): Admurin 원본을 우리 팔레트로 칠한 그림(ART_LOG, adm_*)
        public static readonly EnemyDef MossSlime = new EnemyDef("moss_slime", "이끼 슬라임", 18, 4, 6, 2, 4)
            { Habit = EnemyHabit.None, Art = "adm_moss_slime", ArtAlt = "moss_goblin_small" };
        public static readonly EnemyDef ThornSlime = new EnemyDef("thorn_slime", "가시 슬라임", 26, 6, 8, 3, 6)
            { Habit = EnemyHabit.None, Art = "adm_moss_slime", ArtAlt = "moss_goblin_small", TintR = 1f, TintG = 0.72f, TintB = 0.62f };
        public static readonly EnemyDef MossWolf = new EnemyDef("moss_wolf", "이끼 늑대", 24, 7, 9, 4, 7)
            { Habit = EnemyHabit.None, Art = "adm_moss_wolf", ArtAlt = "moss_goblin" };
        public static readonly EnemyDef GearRat = new EnemyDef("gear_rat", "톱니쥐", 10, 3, 4, 2, 3)
            { Habit = EnemyHabit.None, Art = "adm_gear_rat", ArtAlt = "gear_rat" };
        public static readonly EnemyDef Stander = new EnemyDef("stander", "서 있는 놈", 34, 7, 9, 0, 0)
            { Habit = EnemyHabit.IdleFirst, Art = "stander", ArtAlt = "moss_goblin_big" };
        public static readonly EnemyDef RustTooth = new EnemyDef("rusttooth", "녹슨 이빨", 90, 8, 10, 30, 40)
            { Habit = EnemyHabit.Boss, ClashKeys = 5, Art = "rust_fang", ArtAlt = "moss_goblin_big" };

        // ── 3장 (07 15절) — 지금은 그림·연출 확인용 임시 수치(체력제). 시험 세 칸은 3장 구현 때 ──
        /// <summary>문지기 석상(07 15절 안 A): 체력 = 남은 시험 3칸. 공격 카드는 튕김(피해 0), 2칸 경합에 이기면 시험 한 칸. 첫 턴은 기다림, 그 뒤 늘 2칸.
        /// 한 방이 큼(이끼 덩치 8~10보다 아프게, 07 14-1).</summary>
        public static readonly EnemyDef GateStatue = new EnemyDef("gate_statue", "문지기 석상", 3, 11, 13, 0, 0)
            { Habit = EnemyHabit.Trial, ClashKeys = 4, Statue = true, Trial = true, Art = "gate_statue", ArtAlt = "moss_goblin_big" };
        /// <summary>탑 20층 문지기 석상(09 ⚑3 B = 체력제): 공격이 박히고, 경합은 키 6개. 첫 턴은 검을 맞댄 채 기다리고, 그 뒤 맞은 칸을 다시 친다.
        /// 한 방이 아주 크다(12-02 수치 균형: 20층 층 보정 뒤 체력 약 616 · 공격 28~30, 마을 성장 · 보통 손 승률 약 67%).</summary>
        public static readonly EnemyDef GateStatueTw = new EnemyDef("gate_statue_tw", "문지기 석상", 140, 18, 20, 0, 0)
            { Habit = EnemyHabit.IdleFirst, ClashKeys = 6, Statue = true, Art = "gate_statue", ArtAlt = "moss_goblin_big" };
    }

    /// <summary>필드에서 닿으면 벌어지는 싸움 한 판: 적 1~3마리(앞에서부터).</summary>
    public sealed class EncounterDef
    {
        public readonly string Id;
        public readonly EnemyDef[] Foes;
        /// <summary>1장 의뢰의 목격 지점 순서(1~3). 0 = 의뢰와 무관한 외톨이.</summary>
        public readonly int Sight;

        /// <summary>전투 배경 그림 이름(Environment/*.aseprite, 레이어 sky·far·mid·ground·front). 기본 = 숲.</summary>
        public string Bg = "forest_bg";

        public EncounterDef(string id, int sight, params EnemyDef[] foes) { Id = id; Sight = sight; Foes = foes; }
        public string Title
        {
            get
            {
                if (Foes.Length == 1) return Foes[0].Name;
                foreach (var f in Foes) if (f.Name != Foes[0].Name && !f.Name.Contains("이끼 고블린")) return $"{Foes[0].Name} 외 {Foes.Length - 1}마리";
                return Foes[0].Id.StartsWith("moss_goblin") ? $"이끼 고블린 {Foes.Length}마리" : $"{Foes[0].Name} {Foes.Length}마리";
            }
        }
    }

    public static class Encounters
    {
        public static readonly EncounterDef Lone = new EncounterDef("lone_goblin", 0, Enemies.MossGoblin);
        public static readonly EncounterDef Sight1 = new EncounterDef("ch1_sight_1", 1, Enemies.MossGoblin);
        public static readonly EncounterDef Sight2 = new EncounterDef("ch1_sight_2", 2, Enemies.MossGoblin, Enemies.MossGoblinSmall);
        public static readonly EncounterDef Sight3 = new EncounterDef("ch1_sight_3", 3, Enemies.MossGoblinSmall, Enemies.MossGoblinBig, Enemies.MossGoblinSmall);
        // 2장(06 5절)
        public static readonly EncounterDef Trace1 = new EncounterDef("ch2_fight_trace1", 0, Enemies.MossGoblin, Enemies.MossGoblin);
        public static readonly EncounterDef Trace2 = new EncounterDef("ch2_fight_trace2", 0, Enemies.MossGoblin, Enemies.SlingGoblin);
        public static readonly EncounterDef Vine = new EncounterDef("ch2_fight_vine", 0, Enemies.SlingGoblin, Enemies.MossGoblinSmall, Enemies.SlingGoblin);
        public static readonly EncounterDef Cellar = new EncounterDef("ch2_fight_cellar", 0, Enemies.GearRat, Enemies.GearRat, Enemies.GearRat) { Bg = "cellar_bg" };
        public static readonly EncounterDef StanderFight = new EncounterDef("ch2_fight_stander", 0, Enemies.Stander);
        public static readonly EncounterDef Colonnade = new EncounterDef("ch2_fight_colonnade", 0, Enemies.MossGoblin, Enemies.SlingGoblin, Enemies.MossGoblin) { Bg = "colonnade_bg" };
        public static readonly EncounterDef Boss = new EncounterDef("ch2_boss_rusttooth", 0, Enemies.RustTooth, Enemies.MossGoblin) { Bg = "colonnade_bg" };
        // 3장(07 5절). 석상 = 맞댐의 마당 배경
        public static readonly EncounterDef Path3 = new EncounterDef("ch3_fight_path", 0, Enemies.MossGoblin, Enemies.MossGoblin);
        public static readonly EncounterDef Roots3 = new EncounterDef("ch3_fight_roots", 0, Enemies.MossGoblinBig, Enemies.MossGoblin, Enemies.SlingGoblin);
        public static readonly EncounterDef Sheep3 = new EncounterDef("ch3_fight_sheep", 0, Enemies.MossGoblinSmall, Enemies.SlingGoblin, Enemies.MossGoblinSmall);
        public static readonly EncounterDef StatueBoss = new EncounterDef("ch3_boss_statue", 0, Enemies.GateStatue) { Bg = "yard_bg" }; // 맞댐의 마당(없으면 숲)
        /// <summary>캡처·확인용: 숲 몬스터 셋(이끼 늑대 · 이끼 슬라임 · 가시 슬라임) — 탑에서는 Tower.Fight가 섞는다.</summary>
        public static readonly EncounterDef ForestMix = new EncounterDef("forest_mix", 0, Enemies.MossWolf, Enemies.MossSlime, Enemies.ThornSlime) { Bg = "forest_bg" };
        public static readonly EncounterDef[] All = { Lone, Sight1, Sight2, Sight3, Trace1, Trace2, Vine, Cellar, StanderFight, Colonnade, Boss, Path3, Roots3, Sheep3, StatueBoss, ForestMix };

        public static EncounterDef Get(string id)
        {
            foreach (var e in All) if (e.Id == id) return e;
            return null;
        }
    }
}
