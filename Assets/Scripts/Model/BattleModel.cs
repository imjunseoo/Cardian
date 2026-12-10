using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>전투 상태. 이름은 GDD 4절 = 코드·FX·사운드 공통 키.</summary>
    public enum Phase { Encounter, Plan, PlayerAttack, EnemyAttack, ParryClash, Counter, Hurt, Victory, Defeat }

    /// <summary>장착칸 하나의 발동 결과(미리 계산).</summary>
    public sealed class SlotAction
    {
        public int Slot;
        public CardDef Card;
        public int Hits;
        public int DamagePerHit;
        public int Heal;
        public int Block;
        public bool IsParry;
        /// <summary>마법 피해(파랑) / 물리 피해(빨강).</summary>
        public bool Magic;
        /// <summary>모든 적에게(표창) · 이번 턴 받는 피해 +n(무방비) · 이번 싸움 공격력 +n(투지) · 이번 턴 적 공격 -n(연막탄) ·
        /// 첫 공격 빗나감(연막탄 ①) · 이 칸을 노린 적에게 n(마름쇠).</summary>
        public bool AllFoes, MissFirst;
        public int Vulnerable, BattleAtk, EnemyDown, Thorns;
        public readonly List<string> Notes = new List<string>(); // "선제 +2", "마무리 ×1.5" …
        public int TotalDamage => Hits * DamagePerHit;
    }

    /// <summary>이번 턴 적이 하는 일. Attack 말고는 칸을 치지 않는다(Bite는 1칸을 피해 ×2로 친다).</summary>
    public enum FoeMove { Attack, Idle, Wind, Bite, Howl, Jammed, Arrive }

    /// <summary>전투 중인 적 한 마리. 노리는 칸·버릇은 적마다 따로다.</summary>
    public sealed class BattleFoe
    {
        public readonly EnemyDef Def;
        public int Hp;
        /// <summary>이번 턴에 노리는 칸(0부터, 숨김).</summary>
        public int TargetSlot = -1;
        /// <summary>직전에 이 적을 마지막으로 때린 칸(없으면 -1). 버릇(RepeatHit)이 이 칸을 다시 노린다.</summary>
        public int LastHitSlot = -1;
        /// <summary>이번 턴 할 일(BeginTurn이 정함).</summary>
        public FoeMove Move;
        /// <summary>이번 턴 이미 공격했는가(먼저 던지는 적·돌 묶음 때문에 순서가 앞뒤로 바뀐다).</summary>
        public bool Acted;
        /// <summary>보스: 1→2→3→감기→물기 순서의 몇 번째인가 · 다음 턴 멈춤(물기 경합에 짐) · 졸개를 불렀는가.</summary>
        public int Step;
        public bool Jammed, Called;
        /// <summary>단단함: 이번 턴 첫 타를 이미 막았는가.</summary>
        public bool ToughUsed;
        /// <summary>사슬 걸기에 맞음: 이번 턴 공격 피해 −n(턴마다 0으로).</summary>
        public int Weak;
        /// <summary>문지기 석상이 넘겨 준 시험 수(체력 = 남은 시험).</summary>
        public int Passed => Def.Trial ? Def.MaxHp - Hp : 0;
        public bool Alive => Hp > 0;
        public BattleFoe(EnemyDef def) { Def = def; Hp = def.MaxHp; }
    }

    public sealed class EnemyAttackResult
    {
        public int Foe;        // 공격한 적(Foes의 번호)
        public int Slot;       // 노린 칸(0부터)
        public int RawDamage;
        public bool Parried;   // 노린 칸에 패링 카드 → 경합
        public bool Bite;      // 녹슨 이빨 물어뜯기(피해 ×2, 경합에 지면 다음 턴 멈춤)
        public int Weakened;   // 사슬 걸기로 줄어든 양
        /// <summary>돌 묶음(투석 고블린이 패링 칸으로 같이 던진 돌). 비었으면 보통 공격.</summary>
        public readonly List<StoneHit> Stones = new List<StoneHit>();
        public int Blocked;
        public int Taken;
        /// <summary>연막탄에 빗나감 · 마름쇠로 그 적이 받은 피해.</summary>
        public bool Missed;
        public int Thorns;
    }

    /// <summary>튕겨내기 경합의 돌 하나: 던진 적 · 피해 · 결과(성공 = 그 적에게 반사, 실패 = 리에트가 맞음).</summary>
    public sealed class StoneHit
    {
        public int Foe, Raw;
        public bool Ok;
        public int Reflected, Blocked, Taken;
    }

    /// <summary>
    /// 순수 C# 전투 규칙(Unity 의존 없음). 연출은 BattleDirector가 이 메서드들을 순서대로 부르며 그 사이에 애니메이션을 끼운다.
    /// 턴: BeginTurn → Place/Unplace/MoveSlot/SetFocus → Commit → (HitEnemy/ApplySupport)* → (EnemyAttack → [FinishClash])* → EndTurn
    /// 적은 1~3마리(GDD 4-1절): 내 공격은 지목한 적(Focus)을 치고, 살아 있는 적이 앞에서부터 한 번씩 공격한다.
    /// </summary>
    public sealed class BattleModel
    {
        public readonly Rng Rng;
        public readonly List<BattleFoe> Foes = new List<BattleFoe>();
        /// <summary>내가 지목한 적(배치 중에 바꾼다). 쓰러지면 살아 있는 다음 적으로 넘어간다.</summary>
        public int Focus { get; private set; }
        /// <summary>지금 공격 중인 적(적 차례가 아니면 -1).</summary>
        public int Acting { get; private set; } = -1;
        /// <summary>지금 상대하는 적: 적 차례에는 공격하는 적, 그 밖에는 지목한 적.</summary>
        public int CurIndex => Acting >= 0 ? Acting : Focus;
        public BattleFoe Cur => Foes[CurIndex];
        public EnemyDef Enemy => Cur.Def;
        public int EnemyHp { get => Cur.Hp; set => Cur.Hp = value; }
        public int HeroHp, HeroMaxHp;
        /// <summary>방어도(사용자 11-30): 이번 턴 동안만 남고, 맞으면 그만큼 깎이며 피해를 막는다. StartBlock = 턴 시작에 아티팩트로 받은 양.</summary>
        public int Block, StartBlock;
        /// <summary>이번 턴: 받는 피해 +n(무방비) · 적 공격 −n(연막탄) · 첫 적 공격 빗나감 · 칸별 가시(마름쇠). 이번 싸움: 공격력 +n(투지).</summary>
        public int TurnVulnerable, TurnEnemyDown, BattleAtk;
        /// <summary>결(12-08 "재미"): 완벽 반격을 이어 가면 하나씩 쌓여 이번 싸움 공격력 +1(최대 3). 경합에 지면 흩어진다.</summary>
        public int Flow;
        public const int FlowMax = 3;
        /// <summary>이번 싸움 기록(길드 목표): 이긴 경합 · 완벽 반격.</summary>
        public int ClashWins, Perfects;
        /// <summary>쉼터에서 벼린 패(이번 판, 12-08): 공격 피해·방어도가 오른다. GameRoot가 싸움마다 넣는다.</summary>
        public static HashSet<string> Honed = new HashSet<string>();
        public const int ThornsBack = 2, RageAtk = 3, HonedBlock = 3;
        public bool MissNext;
        public readonly int[] Thorns = new int[Stats.SlotCount];
        /// <summary>낀 장비 보정(GameState.StartBattle이 넣는다). 기본 = 0.</summary>
        public HeroGear Gear { get; private set; }
        /// <summary>숫돌: 맨 앞 공격 카드 피해 +n(공격을 개시하면 0).</summary>
        public int Whet;
        /// <summary>이번 턴에 소모품을 썼는가(한 턴에 하나, 다음 턴 Plan에서 풀림).</summary>
        public bool ItemUsed { get; private set; }
        public readonly List<string> DrawPile = new List<string>();
        public readonly List<string> Hand = new List<string>();
        public readonly List<string> Discard = new List<string>();
        public readonly string[] Slots = new string[Stats.SlotCount];

        /// <summary>이번 턴 적이 노리는 칸(0부터, 숨김). 디버그·자동 검증은 ForcedTarget으로 고정.</summary>
        public int TargetSlot => Cur.TargetSlot;
        public int? ForcedTarget;
        public Phase Phase { get; private set; } = Phase.Encounter;
        public int Turn { get; private set; }
        public Clash Clash { get; private set; }
        public EnemyAttackResult LastEnemyAttack { get; private set; }
        public bool IsOver => Phase == Phase.Victory || Phase == Phase.Defeat;

        /// <summary>이번 BeginTurn에서 뽑은 장수(손패 끝에 붙는다) — 드로우 연출용.</summary>
        public int LastDrawn { get; private set; }
        /// <summary>덱이 비어 버린 더미를 섞기 전까지 뽑은 장수(-1 = 이번에는 안 섞음).</summary>
        public int LastDrawnBeforeReshuffle { get; private set; } = -1;
        /// <summary>섞을 때 덱으로 돌아간 버린 더미 장수.</summary>
        public int LastReshuffled { get; private set; }

        /// <summary>직전에 적을 마지막으로 때린 칸(0부터, 아직 없으면 -1).</summary>
        public int LastAttackSlot => Cur.LastHitSlot;
        /// <summary>지금 발동 중인 칸(연출·ApplyAction이 넣는다). 이 칸으로 맞은 적이 그 칸을 기억한다. -1 = 기록 안 함(반격).</summary>
        public int HitSlot = -1;
        public int AliveCount { get { int n = 0; foreach (var f in Foes) if (f.Alive) n++; return n; } }
        /// <summary>이번 턴 시작에 새로 들어온 적(보스의 졸개 부르기). 연출이 그림을 세운다.</summary>
        public readonly List<int> Joined = new List<int>();

        public event Action Changed;

        /// <summary>heroHp: 필드에서 이어 온 HP(0 이하면 가득).</summary>
        /// <summary>group: 여러 마리(앞에서부터, 3마리까지). 주면 enemy는 무시한다.</summary>
        /// <summary>치명타 굴림(다른 난수 순서를 건드리지 않게 따로).</summary>
        public readonly Rng CritRng;

        public BattleModel(int seed, EnemyDef enemy = null, IEnumerable<string> deck = null, int heroHp = 0, IList<EnemyDef> group = null)
        {
            Rng = new Rng(seed);
            CritRng = new Rng(seed * 7919 + 13);
            if (group != null) foreach (var e in group) if (e != null && Foes.Count < 3) Foes.Add(new BattleFoe(e));
            if (Foes.Count == 0) Foes.Add(new BattleFoe(enemy ?? Enemies.MossGoblin));
            HeroMaxHp = Stats.HeroMaxHp;
            HeroHp = heroHp > 0 ? Math.Min(heroHp, HeroMaxHp) : HeroMaxHp;
            DrawPile.AddRange(deck ?? Cards.StarterDeck());
            Rng.Shuffle(DrawPile);
        }

        void Notify() => Changed?.Invoke();

        /// <summary>장비 보정(필드 HP는 이미 장비 반영값이라 최대만 맞춘다).</summary>
        public void ApplyGear(HeroGear g)
        {
            Gear = g;
            HeroMaxHp = Stats.HeroMaxHp + g.MaxHp;
            HeroHp = Math.Min(HeroHp, HeroMaxHp);
            Notify();
        }

        /// <summary>전투 소모품을 쓸 수 있는가(배치 중, 이번 턴에 아직 안 씀). 못 쓰면 이유.</summary>
        public string ItemBlock(ConsumableDef d)
        {
            if (d == null || !d.Battle) return "전투에서 못 써요";
            if (Phase != Phase.Plan) return "계획 중에만 쓸 수 있어요";
            if (ItemUsed) return "이번 턴에 이미 하나 썼어요";
            if (d.Use == UseEffect.Heal && HeroHp >= HeroMaxHp) return "HP가 가득해요";
            return null;
        }

        /// <summary>소모품 하나를 쓴다(카드 칸은 안 씀). Throw는 foe에게. 돌려줌: 피해 또는 회복량(못 쓰면 -1).</summary>
        public int UseItem(ConsumableDef d, int foe = -1)
        {
            if (ItemBlock(d) != null) return -1;
            int v;
            if (d.Use == UseEffect.Heal)
            {
                v = Math.Min(d.Value, HeroMaxHp - HeroHp);
                HeroHp += v;
            }
            else if (d.Use == UseEffect.Throw)
            {
                if (foe < 0 || foe >= Foes.Count || !Foes[foe].Alive) return -1;
                var f = Foes[foe];
                v = Math.Min(d.Value, f.Hp);
                f.Hp -= v;
                if (f.Hp == 0) { if (AliveCount == 0) Phase = Phase.Victory; else FocusAlive(); }
            }
            else return -1;
            ItemUsed = true;
            Notify();
            return v;
        }

        // ───────────── 배치 ─────────────

        public void BeginTurn()
        {
            if (IsOver) return;
            Turn++;
            // 방어도는 한 턴만(사용자 11-30): 턴마다 0에서, 아티팩트가 주는 것만 먼저 깔고 시작
            Block = Math.Max(0, Gear.TurnBlock) + (Turn == 1 ? Math.Max(0, Gear.BattleBlock) : 0);
            StartBlock = Block;
            TurnVulnerable = 0; TurnEnemyDown = 0; MissNext = false;
            for (int i = 0; i < Thorns.Length; i++) Thorns[i] = 0;
            ItemUsed = false;
            Clash = null;
            LastEnemyAttack = null;
            Draw();
            Acting = -1;
            HitSlot = -1;
            FocusAlive();
            Joined.Clear();
            bool summon = false;
            foreach (var f in Foes)
            {
                if (!f.Alive) continue;
                f.Acted = false;
                f.Weak = 0;
                f.ToughUsed = false;
                f.Move = FoeMove.Attack;
                int random = Rng.Range(0, Stats.SlotCount); // 버릇이 있어도 난수는 적마다 늘 한 번 뽑는다(씨앗 재현성)
                int slot;
                switch (f.Def.Habit)
                {
                    case EnemyHabit.FirstSlot: slot = 0; break;
                    case EnemyHabit.IdleFirst:
                        if (Turn == 1) { f.Move = FoeMove.Idle; slot = -1; }
                        else slot = f.LastHitSlot >= 0 ? f.LastHitSlot : random;
                        break;
                    case EnemyHabit.Boss: slot = BossPlan(f, ref summon); break;
                    case EnemyHabit.Trial: // 문지기 석상: 첫 턴은 검을 맞댄 채 기다리고, 그 뒤 늘 가운데(2칸)
                        if (Turn == 1) { f.Move = FoeMove.Idle; slot = -1; }
                        else slot = 1;
                        break;
                    case EnemyHabit.RepeatHit: slot = f.LastHitSlot >= 0 ? f.LastHitSlot : random; break;
                    default: slot = random; break;
                }
                if (slot >= 0 && ForcedTarget.HasValue && f.Move == FoeMove.Attack) slot = Math.Max(0, Math.Min(Stats.SlotCount - 1, ForcedTarget.Value));
                f.TargetSlot = slot;
            }
            if (summon) Summon(Enemies.SlingGoblin, 2);
            Phase = Phase.Plan;
            Notify();
        }

        // 녹슨 이빨(06 15절 안 A+B): 처음 1→2→3→감기→물기, 그 뒤 2→3→감기→물기를 되풀이.
        // 물기 경합에 지면(=리에트가 이기면) 다음 턴 멈춤. 체력이 반 아래면 한 번 울어 졸개를 부른다(그 턴 행동 대신, 순서는 이어서 셈).
        const int W = -2, B = -3;
        static readonly int[] BossFirst = { 0, 1, 2, W, B }, BossLoop = { 1, 2, W, B };

        int BossPlan(BattleFoe f, ref bool summon)
        {
            if (f.Jammed) { f.Jammed = false; f.Move = FoeMove.Jammed; return -1; }
            if (!f.Called && f.Hp * 2 < f.Def.MaxHp) { f.Called = true; f.Move = FoeMove.Howl; summon = true; return -1; }
            int code = f.Step < BossFirst.Length ? BossFirst[f.Step] : BossLoop[(f.Step - BossFirst.Length) % BossLoop.Length];
            f.Step++;
            if (code == W) { f.Move = FoeMove.Wind; return -1; }
            if (code == B) { f.Move = FoeMove.Bite; return 0; }
            return code;
        }

        /// <summary>다음 보스 행동을 미리 본다(꼬리표 "큰 공격"용): 다음 턴이 물기면 true.</summary>
        public static bool NextIsBite(BattleFoe f)
        {
            int s = f.Step;
            int code = s < BossFirst.Length ? BossFirst[s] : BossLoop[(s - BossFirst.Length) % BossLoop.Length];
            return code == B;
        }

        /// <summary>졸개 n마리를 쓰러진 자리(없으면 뒤)에 세운다. 한 싸움 최대 3마리 살아 있게. 들어온 턴엔 치지 않는다.</summary>
        void Summon(EnemyDef def, int n)
        {
            for (int k = 0; k < n && AliveCount < 3; k++)
            {
                int at = -1;
                for (int i = 0; i < Foes.Count; i++) if (!Foes[i].Alive) { at = i; break; }
                var nf = new BattleFoe(def) { Move = FoeMove.Arrive, Acted = true };
                if (at >= 0) Foes[at] = nf;
                else if (Foes.Count < 3) { Foes.Add(nf); at = Foes.Count - 1; }
                else break;
                Joined.Add(at);
            }
        }

        /// <summary>손패를 6장까지 채움. 안 쓴 카드는 유지. 덱이 비면 버린 더미를 섞어 덱으로.</summary>
        void Draw()
        {
            LastDrawn = 0; LastDrawnBeforeReshuffle = -1; LastReshuffled = 0;
            while (Hand.Count < Stats.HandSize)
            {
                if (DrawPile.Count == 0)
                {
                    if (Discard.Count == 0) break;
                    LastDrawnBeforeReshuffle = LastDrawn;
                    LastReshuffled = Discard.Count;
                    DrawPile.AddRange(Discard);
                    Discard.Clear();
                    Rng.Shuffle(DrawPile);
                }
                Hand.Add(DrawPile[DrawPile.Count - 1]);
                DrawPile.RemoveAt(DrawPile.Count - 1);
                LastDrawn++;
            }
        }

        static bool ValidSlot(int s) => s >= 0 && s < Stats.SlotCount;

        /// <summary>지목한 적이 쓰러져 있으면 살아 있는 가장 앞의 적으로 옮긴다.</summary>
        void FocusAlive()
        {
            if (Focus >= 0 && Focus < Foes.Count && Foes[Focus].Alive) return;
            for (int i = 0; i < Foes.Count; i++) if (Foes[i].Alive) { Focus = i; return; }
        }

        /// <summary>칠 적을 고른다(배치 중, 살아 있는 적만).</summary>
        public bool SetFocus(int index)
        {
            if (Phase != Phase.Plan || index < 0 || index >= Foes.Count || !Foes[index].Alive || index == Focus) return false;
            Focus = index;
            Notify();
            return true;
        }

        /// <summary>손패 카드를 칸에 놓기. 칸에 카드가 있으면 그 카드는 손패 같은 자리로 돌아간다.</summary>
        public bool Place(int handIndex, int slot)
        {
            if (Phase != Phase.Plan || !ValidSlot(slot) || handIndex < 0 || handIndex >= Hand.Count) return false;
            string id = Hand[handIndex];
            Hand.RemoveAt(handIndex);
            if (Slots[slot] != null) Hand.Insert(handIndex, Slots[slot]);
            Slots[slot] = id;
            Notify();
            return true;
        }

        public bool Unplace(int slot)
        {
            if (Phase != Phase.Plan || !ValidSlot(slot) || Slots[slot] == null) return false;
            Hand.Add(Slots[slot]);
            Slots[slot] = null;
            Notify();
            return true;
        }

        /// <summary>칸끼리 옮기기(대상 칸에 카드가 있으면 맞바꿈).</summary>
        public bool MoveSlot(int from, int to)
        {
            if (Phase != Phase.Plan || !ValidSlot(from) || !ValidSlot(to) || from == to || Slots[from] == null) return false;
            (Slots[from], Slots[to]) = (Slots[to], Slots[from]);
            Notify();
            return true;
        }

        public int PlacedCount
        {
            get { int n = 0; foreach (var s in Slots) if (s != null) n++; return n; }
        }

        // ───────────── 계산 ─────────────

        public List<SlotAction> Preview() => PreviewFor(Slots);

        /// <summary>임의 배치의 예상(화면 미리보기) — 공격력·숫돌·끌어당김·석상·최대 HP까지 실제와 같게.</summary>
        public List<SlotAction> PreviewFor(string[] slots)
        {
            var g = Gear;
            g.Atk += BattleAtk; // 투지로 쌓인 공격력
            var plan = ComputePlan(slots, g, Whet, Foes[Focus].Def.Ranged, HeroMaxHp, ArcaneInDeck);
            if (FocusIsStone) Bounce(plan);
            return plan;
        }

        /// <summary>이 싸움 덱(뽑을 더미 · 손패 · 버린 더미 · 칸)의 마력 베기 장수(별 가르기).</summary>
        public int ArcaneInDeck
        {
            get
            {
                int k = 0;
                foreach (var id in DrawPile) if (id == "arcane_slash") k++;
                foreach (var id in Hand) if (id == "arcane_slash") k++;
                foreach (var id in Discard) if (id == "arcane_slash") k++;
                foreach (var id in Slots) if (id == "arcane_slash") k++;
                return k;
            }
        }

        /// <summary>칸이 발동할 때 붙는 것(공격·강화·방어 모두): 무방비 · 투지 · 연막탄 · 마름쇠. 연출은 발동 순간에 부른다.</summary>
        public void ApplyExtras(SlotAction a)
        {
            if (a == null || IsOver) return;
            TurnVulnerable += a.Vulnerable;
            BattleAtk += a.BattleAtk;
            TurnEnemyDown += a.EnemyDown;
            if (a.MissFirst) MissNext = true;
            if (a.Thorns > 0 && ValidSlot(a.Slot)) Thorns[a.Slot] += a.Thorns;
            Notify();
        }

        /// <summary>표창: 살아 있는 모든 적에게 같은 피해(석상은 안 깎임). 돌려줌: 적마다 깎인 양.</summary>
        public int[] HitAll(int dmg)
        {
            var got = new int[Foes.Count];
            for (int i = 0; i < Foes.Count; i++)
            {
                var f = Foes[i];
                if (!f.Alive || f.Def.Trial) continue;
                got[i] = Math.Min(Math.Max(0, dmg), f.Hp);
                f.Hp -= got[i];
            }
            if (AliveCount == 0) Phase = Phase.Victory;
            else if (Acting < 0) FocusAlive();
            Notify();
            return got;
        }

        /// <summary>치명타 굴림: 확률(장비 포함 %)에 걸리면 피해 × (100 + 치명타 피해)%. 피해 0은 굴리지 않음.</summary>
        public int RollCrit(int dmg, out bool crit)
        {
            crit = false;
            if (dmg <= 0 || Gear.CritChance <= 0) return dmg;
            if (CritRng.Range(0, 100) >= Gear.CritChance) return dmg;
            crit = true;
            return (int)Math.Floor(dmg * (100 + Math.Max(0, Gear.CritDamage)) / 100.0 + 1e-6);
        }

        /// <summary>지목한 적이 문지기 석상(돌)인가 — 공격 카드는 튕긴다(07 6절).</summary>
        public bool FocusIsStone => Foes[Focus].Def.Trial;

        /// <summary>돌에 튕김: 공격 카드의 피해를 0으로(예상 값에도 같게).</summary>
        public static void Bounce(List<SlotAction> plan)
        {
            foreach (var a in plan) if (a.Card.Kind == CardKind.Attack) { a.DamagePerHit = 0; a.Notes.Add("돌: 튕김"); }
        }

        /// <summary>
        /// 칸 성격 + 카드별 자리 보너스 + 강화 카드를 미리 계산(GDD 5절).
        /// 강화는 오른쪽 1칸에, 2칸(연계)에 놓이면 양옆(1·3칸)에 적용.
        /// </summary>
        public static List<SlotAction> ComputePlan(string[] slots) => ComputePlan(slots, default, 0, false);
        public static List<SlotAction> ComputePlan(string[] slots, HeroGear gear, int whet) => ComputePlan(slots, gear, whet, false);

        /// <summary>
        /// gear: 장비 보정(공격력·방어도·사슬 찌르기), whet: 숫돌(맨 앞 공격 카드 +n), pull: 지목한 적이 투석(사슬 찌르기 +2),
        /// maxHp: 응급약 % 회복의 기준, arcane: 덱 속 마력 베기 장수(별 가르기).
        /// 세 갈래 카드(Docs/CARD_TREES.md): [검술] 칸 효과 없음 + 왼쪽이 [검술]이면 콤보 · [공명] ①·③ 둘 다면 +4 · [도구] 고정 수치.
        /// </summary>
        public static List<SlotAction> ComputePlan(string[] slots, HeroGear gear, int whet, bool pull, int maxHp = Stats.HeroMaxHp, int arcane = 0)
        {
            int n = slots.Length;
            var defs = new CardDef[n];
            for (int i = 0; i < n; i++) defs[i] = Cards.Get(slots[i]);
            var flat = new int[n];
            var mult = new float[n];
            var mFlat = new int[n];     // 마법만: 마력 깃들이기
            var mMult = new float[n];   // 마법만: 과충전
            var notes = new List<string>[n];
            for (int i = 0; i < n; i++) { mult[i] = 1f; mMult[i] = 1f; notes[i] = new List<string>(); }
            int allFlat = 0, physAll = 0, weight = 0;

            for (int i = 0; i < n; i++)
            {
                var c = defs[i];
                if (c == null || c.Kind != CardKind.Buff) continue;
                foreach (int t in BuffTargets(i, n, gear.WideBuff > 0))
                {
                    if (c.Id == "hone") { mult[t] *= Stats.HoneMult; notes[t].Add("날 세우기 ×1.5"); }
                    else if (c.Id == "rune") { flat[t] += c.Value; notes[t].Add($"룬 +{c.Value}"); }
                    else if (c.Id == "imbue") { mFlat[t] += c.Value; notes[t].Add($"깃들이기 +{c.Value}"); }
                    else if (c.Id == "overcharge") { mMult[t] *= Stats.OverchargeMult; notes[t].Add("과충전 ×1.5"); }
                }
                if (c.Id == "rune" && i == 0) allFlat += Stats.RuneAllFlat;
                if (c.Id == "power_up") physAll += c.Value;
                if (c.Id == "weight_hook") weight += i == 0 ? Stats.WeightFirst : c.Value; // 무게추: ③ 공격 한 타마다, ①이면 더
            }
            bool resonance = n >= 3 && defs[0] != null && defs[0].Resonance && defs[2] != null && defs[2].Resonance;
            int magicCards = 0;
            foreach (var c in defs) if (c != null && c.Kind == CardKind.Attack && c.Magic) magicCards++;

            var result = new List<SlotAction>();
            int physBefore = 0, resolveBefore = 0;
            for (int i = 0; i < n; i++)
            {
                var c = defs[i];
                if (c == null) continue;
                var a = new SlotAction { Slot = i, Card = c, Magic = c.Magic };
                bool combo = c.Sword && i > 0 && defs[i - 1] != null && defs[i - 1].Sword;
                switch (c.Kind)
                {
                    case CardKind.Attack:
                    {
                        int baseDmg = c.Value, f = 0;
                        float m = 1f;
                        a.Hits = 1;
                        // 카드마다의 칸 조건·바탕
                        if (c.Id == "arcane_pierce" && i == 0) { baseDmg /= 2; a.Notes.Add("1번 칸: 절반"); }
                        if (c.Id == "mana_burst" && i != n - 1) { baseDmg = 0; a.Notes.Add("③에서만"); }
                        if (c.Id == "star_cleave") { int k = Math.Min(Stats.StarMaxCount, Math.Max(0, arcane)); baseDmg = c.Value * k; a.Notes.Add($"마력 베기 {k}장"); }
                        if (c.Id == "flash_cut" && physBefore > 0) { baseDmg += Stats.FlashPerPhys * physBefore; a.Notes.Add($"앞 물리 +{Stats.FlashPerPhys * physBefore}"); }
                        if (c.Id == "twin_wave" && i == 1) { a.Hits = 2; a.Notes.Add("2번 칸: 2회"); }
                        if (c.Id == "chain_skewer" && i == 0) { a.Hits = 3; a.Notes.Add("선제 3회"); }
                        if (c.Id == "chain_frenzy") a.Hits = Stats.FrenzyHits;
                        if (c.Id == "flurry") a.Hits = combo ? 3 : 2;
                        if (combo)
                        {
                            if (c.Id == "horizontal_slash") baseDmg += Stats.SweepCombo;
                            if (c.Id == "crush") baseDmg += Stats.CrushCombo;
                            a.Notes.Add("콤보");
                        }
                        if (c.Id == "shuriken") { a.AllFoes = true; a.Notes.Add("모든 적"); }
                        if (!c.Tool)
                        {
                            f += flat[i]; m *= mult[i];
                            if (allFlat > 0) { f += allFlat; a.Notes.Add($"룬 전체 +{allFlat}"); }
                            // 공격력 = 물리 공격만, 마력 = 마법 공격만(사용자 11-30 "마법 피해는 '마력' 스탯으로")
                            if (!c.Magic && gear.Atk != 0) { f += gear.Atk; a.Notes.Add($"공격력 {gear.Atk:+0;-0}"); }
                            if (c.Magic && gear.Magic != 0) { f += gear.Magic; a.Notes.Add($"마력 {gear.Magic:+0;-0}"); }
                            if (!c.Magic && resolveBefore > 0) { f += resolveBefore; a.Notes.Add($"투지 +{resolveBefore}"); }
                            if (!c.Magic && physAll > 0) { f += physAll; a.Notes.Add($"힘 +{physAll}"); }
                            if (c.Magic) { f += mFlat[i]; m *= mMult[i]; }
                            if (c.Id == "chain_thrust" && gear.ChainFlat != 0) { f += gear.ChainFlat; a.Notes.Add($"사슬 고리 +{gear.ChainFlat}"); }
                            if (c.Id == "chain_thrust" && pull) { f += Stats.ChainPullFlat; a.Notes.Add($"끌어당김 +{Stats.ChainPullFlat}"); }
                            if (whet > 0) { f += whet; a.Notes.Add($"숫돌 +{whet}"); whet = 0; }
                            if (!c.Sword && i == 0) { f += Stats.VanguardFlat; a.Notes.Add($"선제 +{Stats.VanguardFlat}"); }
                            if (c.Id == "chain_thrust" && i == 0) { a.Hits = Stats.ChainDashHits; a.Notes.Add("사슬 대시 2연타"); }
                            if (c.Id == "arcane_slash" && i == 2) { f += Stats.ArcaneFinishFlat; a.Notes.Add($"마력 폭발 +{Stats.ArcaneFinishFlat}"); }
                            if (c.Resonance && resonance && (i == 0 || i == 2)) { f += Stats.ResonanceFlat; a.Notes.Add($"공명 +{Stats.ResonanceFlat}"); }
                            if (weight > 0 && i == n - 1) { f += weight; a.Notes.Add($"무게추 +{weight}"); }
                            if (!c.Sword && i == 2) { m *= Stats.FinisherMult; a.Notes.Add("마무리 ×1.5"); }
                        }
                        if (Honed.Contains(c.Id)) { int hb = a.Hits > 1 ? 1 : Math.Max(2, c.Value / 3); baseDmg += hb; a.Notes.Add($"벼림 +{hb}"); }
                        if (gear.FinisherTwice > 0 && i == n - 1 && !a.AllFoes) { a.Hits *= 2; a.Notes.Add("③ 두 번 발동"); }
                        a.Notes.InsertRange(0, notes[i]);
                        a.DamagePerHit = Stats.AttackDamage(baseDmg, f, m);
                        if (c.Id == "mana_burst" && i != n - 1) a.DamagePerHit = 0; // ③이 아니면 아예 터지지 않음
                        if (!c.Magic && !c.Tool) physBefore++;
                        break;
                    }
                    case CardKind.Buff:
                    {
                        var ts = BuffTargets(i, n, gear.WideBuff > 0);
                        if (c.Id == "power_up") a.Notes.Add($"이번 턴 물리 +{c.Value}");
                        else if (c.Id == "weight_hook") a.Notes.Add($"→ ③ 한 타 +{(i == 0 ? Stats.WeightFirst : c.Value)}");
                        else if (c.Id == "resolve") { a.BattleAtk = c.Value; a.Notes.Add("공격력 +1(싸움 내내)"); }
                        else a.Notes.Add(ts.Count == 0 ? "대상 없음" : (ts.Count == 2 ? "연계: 양옆 칸" : $"→ {ts[0] + 1}칸"));
                        if (c.Id == "rune" && i == 0) a.Notes.Add($"모든 공격 +{Stats.RuneAllFlat}");
                        if (c.Id == "resolve") resolveBefore += c.Value;
                        break;
                    }
                    default:
                        if (c.Id == "guard")
                        {
                            a.Block = (i == 2 ? Stats.GuardFinishBlock : c.Value) + gear.Block;
                            if (i == 2) a.Notes.Add("마무리: 방어도 8");
                            if (gear.Block != 0) a.Notes.Add($"장비 방어도 +{gear.Block}");
                        }
                        else if (c.Id == "brace") { a.Block = c.Value + (combo ? Stats.BraceCombo : 0); if (combo) a.Notes.Add("콤보"); }
                        else if (c.Id == "mana_veil") { a.Block = c.Value + (i == 1 ? Stats.VeilPerMagic * magicCards : 0); if (i == 1 && magicCards > 0) a.Notes.Add($"마법 {magicCards}장"); }
                        else if (c.Id == "potion") { a.Heal = Stats.PotionHeal(maxHp, i == 1); a.Notes.Add(i == 1 ? $"연계: 최대 HP {Stats.PotionLinkPct}%" : $"최대 HP {Stats.PotionPct}%"); }
                        else if (c.Id == "smoke_bomb") { a.EnemyDown = c.Value; a.MissFirst = i == 0; a.Notes.Add(i == 0 ? "첫 공격 빗나감" : $"적 공격 -{c.Value}"); }
                        else if (c.Id == "caltrops") { a.Thorns = c.Value; a.Notes.Add($"노리면 {c.Value}"); }
                        else if (Cards.IsParry(c.Id)) a.IsParry = true;
                        if (a.Block > 0 && Honed.Contains(c.Id)) { a.Block += HonedBlock; a.Notes.Add($"벼림 +{HonedBlock}"); }
                        break;
                }
                result.Add(a);
            }
            return result;
        }

        static List<int> BuffTargets(int i, int n, bool wide = false)
        {
            var ts = new List<int>();
            if (wide) { if (i > 0) ts.Add(i - 1); if (i + 1 < n) ts.Add(i + 1); return ts; } // 번지는 룬: 양옆 모두
            if (i == 1) { ts.Add(0); if (n > 2) ts.Add(2); }
            else if (i + 1 < n) ts.Add(i + 1);
            return ts;
        }

        /// <summary>맞은 적에게 붙는 것: 사슬 걸기 −3 · 사슬 꿰기 −2 · 내려찍기 −3(이번 턴 공격 피해).</summary>
        public static int WeakenOf(string id) => id == "chain_hook" ? Stats.HookWeaken : id == "chain_skewer" ? Stats.SkewerWeaken : id == "crush" ? Stats.CrushWeaken : 0;

        // ───────────── 전투 ─────────────

        /// <summary>전투 개시. 칸이 비어 있어도 된다.</summary>
        public List<SlotAction> Commit()
        {
            if (Phase != Phase.Plan) return null;
            var plan = Preview();
            // 이번 턴에 적을 마지막으로 때리는 칸(버릇이 있는 적이 다음 턴에 노린다). 공격이 없으면 그대로 둔다.
            foreach (var a in plan) if (a.Card != null && a.Card.Kind == CardKind.Attack && a.TotalDamage > 0) Foes[Focus].LastHitSlot = a.Slot;
            foreach (var a in plan) if (a.Card != null && a.Card.Kind == CardKind.Attack) { Whet = 0; break; } // 숫돌은 첫 공격에 쓰이고 끝
            Phase = Phase.PlayerAttack;
            Notify();
            return plan;
        }

        /// <summary>공격 한 타: 지금 상대하는 적(Cur)이 맞는다. 모두 쓰러지면 승리, 지목한 적만 쓰러지면 다음 적으로 지목이 넘어간다.</summary>
        public int HitEnemy(int dmg)
        {
            if (IsOver) return 0;
            dmg = Math.Max(0, dmg);
            var f = Cur;
            if (!f.Alive) return 0;
            if (f.Def.Trial) dmg = 0; // 돌: 공격으로는 깎이지 않는다(시험은 경합으로만)
            if (f.Def.Mod == "tough" && dmg > 0 && Acting < 0 && !f.ToughUsed) { f.ToughUsed = true; dmg = 0; } // 단단함: 턴마다 첫 타
            f.Hp = Math.Max(0, f.Hp - dmg);
            if (dmg > 0 && HitSlot >= 0 && Acting < 0) f.LastHitSlot = HitSlot;
            if (dmg > 0 && Acting < 0 && ValidSlot(HitSlot))
            {
                int weak = WeakenOf(Slots[HitSlot]); // 사슬 걸기 −3 · 사슬 꿰기 −2 · 내려찍기 −3: 맞은 적 하나만
                if (weak > f.Weak) f.Weak = weak;
                // 사슬 묶기 ①: 맞은 적은 이번 턴 2번 칸을 노린다(패링 유도)
                if (Slots[HitSlot] == "chain_bind" && HitSlot == 0 && f.TargetSlot >= 0 && f.Move == FoeMove.Attack && f.TargetSlot != 1) { f.TargetSlot = 1; Bound = true; }
            }
            if (f.Def.Mod == "thorns" && dmg > 0 && Acting < 0) HeroHp = Math.Max(1, HeroHp - ThornsBack); // 가시: 때리면 되받음
            if (f.Hp == 0 && Acting < 0 && Gear.KillHeal > 0) HeroHp = Math.Min(HeroMaxHp, HeroHp + Gear.KillHeal); // 굶주린 칼
            if (f.Hp == 0)
            {
                if (AliveCount == 0) Phase = Phase.Victory;
                else if (Acting < 0) FocusAlive();
            }
            Notify();
            return dmg;
        }

        /// <summary>적 하나에 피해(반사·던지기 등, 지목과 무관). 실제로 깎인 양을 돌려준다.</summary>
        public int DamageFoe(int index, int dmg)
        {
            if (index < 0 || index >= Foes.Count || !Foes[index].Alive || dmg <= 0) return 0;
            var f = Foes[index];
            int d = Math.Min(dmg, f.Hp);
            f.Hp -= d;
            if (f.Hp == 0)
            {
                if (AliveCount == 0) Phase = Phase.Victory;
                else if (Acting < 0) FocusAlive();
            }
            Notify();
            return d;
        }

        /// <summary>방어·회복 카드 적용.</summary>
        public void ApplySupport(SlotAction a)
        {
            if (IsOver || a == null) return;
            Block += a.Block;
            HeroHp = Math.Min(HeroMaxHp, HeroHp + a.Heal);
            Notify();
        }

        /// <summary>사슬 묶기로 적의 노림이 바뀌었다(연출이 한 번 읽고 끈다).</summary>
        public bool Bound;

        /// <summary>한 칸을 통째로 적용(테스트·스킵용). 연출에서는 HitEnemy를 타마다 부른다.</summary>
        public void ApplyAction(SlotAction a)
        {
            ApplyExtras(a);
            if (a.Card.Kind == CardKind.Attack)
            {
                HitSlot = a.Slot;
                if (a.AllFoes) { HitAll(a.DamagePerHit); return; }
                var f = Cur; // 한 카드의 연타는 처음 겨눈 적에게만(쓰러지면 남은 타는 사라진다)
                for (int h = 0; h < a.Hits && !IsOver && f.Alive; h++) HitEnemy(RollCrit(a.DamagePerHit, out _));
            }
            else ApplySupport(a);
        }

        /// <summary>아직 공격하지 않은, 이번 턴 칠 칸이 있는 다음 적(없으면 -1). 멀리서 던지는 적이 먼저(06 6절).</summary>
        public int NextAttacker
        {
            get
            {
                for (int i = 0; i < Foes.Count; i++) { var f = Foes[i]; if (f.Alive && !f.Acted && f.TargetSlot >= 0 && f.Def.Ranged) return i; }
                for (int i = 0; i < Foes.Count; i++) { var f = Foes[i]; if (f.Alive && !f.Acted && f.TargetSlot >= 0) return i; }
                return -1;
            }
        }

        /// <summary>
        /// 다음 적의 공격(살아 있는 적이 앞에서부터 한 번씩, 다 했으면 null). 노린 칸에 패링 카드가 있으면 경합 시작, 아니면 즉시 피해(방어도 적용).
        /// 방어도는 그 턴 동안 남고, 막은 만큼 깎여 다음 공격엔 남은 양만 막는다.
        /// </summary>
        public EnemyAttackResult EnemyAttack()
        {
            if (Phase != Phase.PlayerAttack && Phase != Phase.Hurt && Phase != Phase.Counter) return null;
            int next = NextAttacker;
            if (next < 0) return null;
            Acting = next;
            HitSlot = -1;
            var foe = Foes[next];
            foe.Acted = true;
            int slot = foe.TargetSlot;
            var r = new EnemyAttackResult { Foe = next, Slot = slot, RawDamage = Rng.Range(Enemy.AtkMin, Enemy.AtkMax + 1), Bite = foe.Move == FoeMove.Bite };
            if (r.Bite) r.RawDamage *= Stats.BiteMult;
            if (foe.Def.Mod == "rage" && foe.Hp * 2 < foe.Def.MaxHp) r.RawDamage += RageAtk; // 분노: 체력 반 아래
            if (foe.Weak > 0) { int w = Math.Min(foe.Weak, r.RawDamage - 1); r.RawDamage -= w; r.Weakened = w; }
            if (TurnEnemyDown > 0) r.RawDamage = Math.Max(1, r.RawDamage - TurnEnemyDown); // 연막탄
            LastEnemyAttack = r;
            if (MissNext) // 연막탄 ①: 이번 턴 첫 공격은 빗나감(경합도 없음)
            {
                MissNext = false;
                r.Missed = true;
                Phase = Phase.Hurt;
                Notify();
                return r;
            }
            if (ValidSlot(slot) && Cards.IsParry(Slots[slot]))
            {
                r.Parried = true;
                if (foe.Def.Ranged)
                {
                    // 같은 칸으로 같이 날아오는 돌은 경합 한 번에 묶는다(UI_SPEC 15-3)
                    r.Stones.Add(new StoneHit { Foe = next, Raw = r.RawDamage });
                    for (int i = 0; i < Foes.Count; i++)
                    {
                        var o = Foes[i];
                        if (i == next || !o.Alive || o.Acted || !o.Def.Ranged || o.TargetSlot != slot) continue;
                        o.Acted = true;
                        r.Stones.Add(new StoneHit { Foe = i, Raw = Rng.Range(o.Def.AtkMin, o.Def.AtkMax + 1) });
                    }
                    int n = r.Stones.Count;
                    Clash = Clash.Stones(Rng, n, Stats.StoneKeys, Math.Max(1f, Stats.StoneTime * n + Gear.ClashTime));
                }
                else
                {
                    int keys = foe.Def.Trial ? Stats.TrialKeys(foe.Passed) : foe.Def.ClashKeys;
                    float time = foe.Def.Trial ? Stats.TrialTime(keys) : Stats.ClashTime;
                    if (Slots[slot] == "deft_parry") // 흘려받기: 키 −1(최소 3)
                    {
                        if (keys == 0) keys = Rng.Range(Stats.ClashMinKeys, Stats.ClashMaxKeys + 1);
                        keys = Math.Max(Stats.DeftMinKeys, keys - Stats.DeftKeyMinus);
                    }
                    Clash = new Clash(Rng, Gear.ClashLimit(time), keys);
                }
                Phase = Phase.ParryClash;
            }
            else
            {
                ApplyHeroDamage(r);
                if (ValidSlot(slot) && Thorns[slot] > 0) r.Thorns = DamageFoe(next, Thorns[slot]); // 마름쇠: 이 칸을 노린 적이 밟음
                Phase = HeroHp <= 0 ? Phase.Defeat : AliveCount == 0 ? Phase.Victory : Phase.Hurt;
            }
            Notify();
            return r;
        }

        void ApplyHeroDamage(EnemyAttackResult r)
        {
            int dmg = Gear.Taken(r.RawDamage + TurnVulnerable); // 무방비 +n · 코트: 받는 피해 −n(최소 1)
            r.Blocked = Math.Min(Block, dmg);
            Block -= r.Blocked;                // 방어도는 막은 만큼 깎인다(사용자 11-30)
            r.Taken = dmg - r.Blocked;
            HeroHp = Math.Max(0, HeroHp - r.Taken);
        }

        /// <summary>경합이 끝난 뒤 호출. 성공 = 반격 피해(반환), 실패 = 적 피해를 받음(반환: 받은 피해).</summary>
        public int FinishClash()
        {
            if (Phase != Phase.ParryClash || Clash == null || Clash.State == ClashState.Running) return 0;
            var last = LastEnemyAttack;
            if (last.Stones.Count > 0)
            {
                // 튕겨내기: 돌마다 따로. 성공 = 던진 놈이 그 피해를 맞음(막기 전 값), 실패 = 리에트가 맞음(막기·코트 적용)
                int taken = 0; bool any = false;
                for (int k = 0; k < last.Stones.Count; k++)
                {
                    var s = last.Stones[k];
                    s.Ok = k < Clash.GroupOk.Length && Clash.GroupOk[k];
                    if (s.Ok) { any = true; s.Reflected = DamageFoe(s.Foe, s.Raw); }
                    else
                    {
                        int dmg = Gear.Taken(s.Raw + TurnVulnerable);
                        s.Blocked = Math.Min(Block, dmg);
                        Block -= s.Blocked;
                        s.Taken = dmg - s.Blocked;
                        HeroHp = Math.Max(0, HeroHp - s.Taken);
                        taken += s.Taken;
                    }
                }
                last.Taken = taken;
                Phase = HeroHp <= 0 ? Phase.Defeat : AliveCount == 0 ? Phase.Victory : any ? Phase.Counter : Phase.Hurt;
                Notify();
                return taken;
            }
            if (Clash.State == ClashState.Success)
            {
                var tf = Foes[last.Foe];
                if (tf.Def.Trial)
                {
                    // 시험 한 칸 넘김(07 15절): 체력 = 남은 시험. 셋을 넘으면 승리. 돌려주는 값 = 넘은 시험 수
                    tf.Hp = Math.Max(0, tf.Hp - 1);
                    Phase = AliveCount == 0 ? Phase.Victory : Phase.Counter;
                    Notify();
                    return tf.Passed;
                }
                Phase = Phase.Counter;
                if (last.Bite) Foes[last.Foe].Jammed = true; // 톱니가 걸려 다음 턴 멈춤
                ClashWins++;
                if (Clash.Perfect) { Perfects++; if (Flow < FlowMax) { Flow++; BattleAtk += 1; } } // 결이 쌓인다
                if (Gear.ParryHeal > 0) HeroHp = Math.Min(HeroMaxHp, HeroHp + Gear.ParryHeal);
                int counter = Stats.CounterDamage(Clash.Keys.Length);
                if (Clash.Perfect) counter = (int)Math.Ceiling(counter * Stats.PerfectMul);
                return HitEnemy(counter);
            }
            if (Flow > 0) { BattleAtk -= Flow; Flow = 0; } // 결이 흩어진다
            ApplyHeroDamage(LastEnemyAttack);
            Phase = HeroHp <= 0 ? Phase.Defeat : Phase.Hurt;
            Notify();
            return LastEnemyAttack.Taken;
        }

        /// <summary>쓴 카드 → 버린 더미. 다음 턴은 BeginTurn.</summary>
        public void EndTurn()
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                if (Slots[i] != null) Discard.Add(Slots[i]);
                Slots[i] = null;
            }
            Acting = -1;
            HitSlot = -1;
            FocusAlive();
            Notify();
        }
    }
}
