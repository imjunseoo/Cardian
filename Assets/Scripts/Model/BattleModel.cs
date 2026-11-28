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
        /// <summary>사슬 걸기에 맞음: 이번 턴 공격 피해 −n(턴마다 0으로).</summary>
        public int Weak;
        /// <summary>문지기 석상이 넘겨 준 시험 수(체력 = 남은 시험).</summary>
        public int Passed => Def.Statue ? Def.MaxHp - Hp : 0;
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
        public int Block;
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
        public BattleModel(int seed, EnemyDef enemy = null, IEnumerable<string> deck = null, int heroHp = 0, IList<EnemyDef> group = null)
        {
            Rng = new Rng(seed);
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
            Block = 0;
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

        public List<SlotAction> Preview()
        {
            var plan = ComputePlan(Slots, Gear, Whet, Foes[Focus].Def.Ranged);
            if (Foes[Focus].Def.Statue) // 돌이라 공격 카드는 튕긴다(07 6절)
                foreach (var a in plan) if (a.Card.Kind == CardKind.Attack) { a.DamagePerHit = 0; a.Notes.Add("돌: 튕김"); }
            return plan;
        }

        /// <summary>
        /// 칸 성격 + 카드별 자리 보너스 + 강화 카드를 미리 계산(GDD 5절).
        /// 강화는 오른쪽 1칸에, 2칸(연계)에 놓이면 양옆(1·3칸)에 적용.
        /// </summary>
        public static List<SlotAction> ComputePlan(string[] slots) => ComputePlan(slots, default, 0, false);
        public static List<SlotAction> ComputePlan(string[] slots, HeroGear gear, int whet) => ComputePlan(slots, gear, whet, false);

        /// <summary>gear: 장비 보정(공격·막기·사슬 찌르기), whet: 숫돌(맨 앞 공격 카드 +n), pull: 지목한 적이 투석(사슬 찌르기 +2).</summary>
        public static List<SlotAction> ComputePlan(string[] slots, HeroGear gear, int whet, bool pull)
        {
            int n = slots.Length;
            var flat = new int[n];
            var mult = new float[n];
            var notes = new List<string>[n];
            for (int i = 0; i < n; i++) { mult[i] = 1f; notes[i] = new List<string>(); }
            int allFlat = 0;

            for (int i = 0; i < n; i++)
            {
                var c = Cards.Get(slots[i]);
                if (c == null || c.Kind != CardKind.Buff) continue;
                foreach (int t in BuffTargets(i, n))
                {
                    if (c.Id == "hone") { mult[t] *= Stats.HoneMult; notes[t].Add("날 세우기 ×1.5"); }
                    else if (c.Id == "rune") { flat[t] += c.Value; notes[t].Add($"룬 +{c.Value}"); }
                }
                if (c.Id == "rune" && i == 0) allFlat += Stats.RuneAllFlat;
            }

            var result = new List<SlotAction>();
            for (int i = 0; i < n; i++)
            {
                var c = Cards.Get(slots[i]);
                if (c == null) continue;
                var a = new SlotAction { Slot = i, Card = c };
                switch (c.Kind)
                {
                    case CardKind.Attack:
                    {
                        int f = flat[i];
                        float m = mult[i];
                        a.Hits = 1;
                        if (allFlat > 0) { f += allFlat; a.Notes.Add($"룬 전체 +{allFlat}"); }
                        if (gear.Atk != 0) { f += gear.Atk; a.Notes.Add($"장비 {gear.Atk:+0;-0}"); }
                        if (c.Id == "chain_thrust" && gear.ChainFlat != 0) { f += gear.ChainFlat; a.Notes.Add($"사슬 고리 +{gear.ChainFlat}"); }
                        if (c.Id == "chain_thrust" && pull) { f += Stats.ChainPullFlat; a.Notes.Add($"끌어당김 +{Stats.ChainPullFlat}"); }
                        if (whet > 0) { f += whet; a.Notes.Add($"숫돌 +{whet}"); whet = 0; }
                        if (i == 0) { f += Stats.VanguardFlat; a.Notes.Add($"선제 +{Stats.VanguardFlat}"); }
                        if (c.Id == "chain_thrust" && i == 0) { a.Hits = Stats.ChainDashHits; a.Notes.Add("사슬 대시 2연타"); }
                        if (c.Id == "arcane_slash" && i == 2) { f += Stats.ArcaneFinishFlat; a.Notes.Add($"마력 폭발 +{Stats.ArcaneFinishFlat}"); }
                        if (i == 2) { m *= Stats.FinisherMult; a.Notes.Add("마무리 ×1.5"); }
                        a.Notes.InsertRange(0, notes[i]);
                        a.DamagePerHit = Stats.AttackDamage(c.Value, f, m);
                        break;
                    }
                    case CardKind.Buff:
                    {
                        var ts = BuffTargets(i, n);
                        a.Notes.Add(ts.Count == 0 ? "대상 없음" : (ts.Count == 2 ? "연계: 양옆 칸" : $"→ {ts[0] + 1}칸"));
                        if (c.Id == "rune" && i == 0) a.Notes.Add($"모든 공격 +{Stats.RuneAllFlat}");
                        break;
                    }
                    default:
                        if (c.Id == "guard")
                        {
                            a.Block = (i == 2 ? Stats.GuardFinishBlock : c.Value) + gear.Block;
                            if (i == 2) a.Notes.Add("마무리 방어");
                            if (gear.Block != 0) a.Notes.Add($"장비 막기 +{gear.Block}");
                        }
                        else if (c.Id == "potion") { a.Heal = c.Value + (i == 1 ? Stats.PotionLinkExtra : 0); if (i == 1) a.Notes.Add($"연계 +{Stats.PotionLinkExtra}"); }
                        else if (Cards.IsParry(c.Id)) a.IsParry = true;
                        break;
                }
                result.Add(a);
            }
            return result;
        }

        static List<int> BuffTargets(int i, int n)
        {
            var ts = new List<int>();
            if (i == 1) { ts.Add(0); if (n > 2) ts.Add(2); }
            else if (i + 1 < n) ts.Add(i + 1);
            return ts;
        }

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
            if (f.Def.Statue) dmg = 0; // 돌: 공격으로는 깎이지 않는다(시험은 경합으로만)
            f.Hp = Math.Max(0, f.Hp - dmg);
            if (dmg > 0 && HitSlot >= 0 && Acting < 0) f.LastHitSlot = HitSlot;
            if (dmg > 0 && Acting < 0 && ValidSlot(HitSlot) && Slots[HitSlot] == "chain_hook") f.Weak = Stats.HookWeaken; // 사슬 걸기: 맞은 적 하나만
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

        /// <summary>한 칸을 통째로 적용(테스트·스킵용). 연출에서는 HitEnemy를 타마다 부른다.</summary>
        public void ApplyAction(SlotAction a)
        {
            if (a.Card.Kind == CardKind.Attack)
            {
                HitSlot = a.Slot;
                var f = Cur; // 한 카드의 연타는 처음 겨눈 적에게만(쓰러지면 남은 타는 사라진다)
                for (int h = 0; h < a.Hits && !IsOver && f.Alive; h++) HitEnemy(a.DamagePerHit);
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
        /// 다음 적의 공격(살아 있는 적이 앞에서부터 한 번씩, 다 했으면 null). 노린 칸에 패링 카드가 있으면 경합 시작, 아니면 즉시 피해(막기 적용).
        /// 막기는 그 턴 내내 남는다(공격마다 다시 적용).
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
            if (foe.Weak > 0) { int w = Math.Min(foe.Weak, r.RawDamage - 1); r.RawDamage -= w; r.Weakened = w; }
            LastEnemyAttack = r;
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
                    int keys = foe.Def.Statue ? Stats.TrialKeys(foe.Passed) : foe.Def.ClashKeys;
                    float time = foe.Def.Statue ? Stats.TrialTime(keys) : Stats.ClashTime;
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
                Phase = HeroHp <= 0 ? Phase.Defeat : Phase.Hurt;
            }
            Notify();
            return r;
        }

        void ApplyHeroDamage(EnemyAttackResult r)
        {
            int dmg = Gear.Taken(r.RawDamage); // 코트: 받는 피해 −n(최소 1)
            r.Blocked = Math.Min(Block, dmg);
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
                        int dmg = Gear.Taken(s.Raw);
                        s.Blocked = Math.Min(Block, dmg);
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
                if (tf.Def.Statue)
                {
                    // 시험 한 칸 넘김(07 15절): 체력 = 남은 시험. 셋을 넘으면 승리. 돌려주는 값 = 넘은 시험 수
                    tf.Hp = Math.Max(0, tf.Hp - 1);
                    Phase = AliveCount == 0 ? Phase.Victory : Phase.Counter;
                    Notify();
                    return tf.Passed;
                }
                Phase = Phase.Counter;
                if (last.Bite) Foes[last.Foe].Jammed = true; // 톱니가 걸려 다음 턴 멈춤
                int counter = Stats.CounterDamage(Clash.Keys.Length);
                if (Clash.Perfect) counter = (int)Math.Ceiling(counter * Stats.PerfectMul);
                return HitEnemy(counter);
            }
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
