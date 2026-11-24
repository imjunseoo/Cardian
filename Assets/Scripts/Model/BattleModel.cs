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

    public sealed class EnemyAttackResult
    {
        public int Slot;       // 노린 칸(0부터)
        public int RawDamage;
        public bool Parried;   // 노린 칸에 패링 카드 → 경합
        public int Blocked;
        public int Taken;
    }

    /// <summary>
    /// 순수 C# 전투 규칙(Unity 의존 없음). 연출은 BattleDirector가 이 메서드들을 순서대로 부르며 그 사이에 애니메이션을 끼운다.
    /// 턴: BeginTurn → Place/Unplace/MoveSlot → Commit → (HitEnemy/ApplySupport)* → EnemyAttack → [FinishClash] → EndTurn
    /// </summary>
    public sealed class BattleModel
    {
        public readonly Rng Rng;
        public readonly EnemyDef Enemy;
        public int HeroHp, HeroMaxHp, EnemyHp;
        public int Block;
        public readonly List<string> DrawPile = new List<string>();
        public readonly List<string> Hand = new List<string>();
        public readonly List<string> Discard = new List<string>();
        public readonly string[] Slots = new string[Stats.SlotCount];

        /// <summary>이번 턴 적이 노리는 칸(0부터, 숨김). 디버그·자동 검증은 ForcedTarget으로 고정.</summary>
        public int TargetSlot { get; private set; } = -1;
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

        public event Action Changed;

        /// <summary>heroHp: 필드에서 이어 온 HP(0 이하면 가득).</summary>
        public BattleModel(int seed, EnemyDef enemy = null, IEnumerable<string> deck = null, int heroHp = 0)
        {
            Rng = new Rng(seed);
            Enemy = enemy ?? Enemies.MossGoblin;
            HeroMaxHp = Stats.HeroMaxHp;
            HeroHp = heroHp > 0 ? Math.Min(heroHp, HeroMaxHp) : HeroMaxHp;
            EnemyHp = Enemy.MaxHp;
            DrawPile.AddRange(deck ?? Cards.StarterDeck());
            Rng.Shuffle(DrawPile);
        }

        void Notify() => Changed?.Invoke();

        // ───────────── 배치 ─────────────

        public void BeginTurn()
        {
            if (IsOver) return;
            Turn++;
            Block = 0;
            Clash = null;
            LastEnemyAttack = null;
            Draw();
            TargetSlot = ForcedTarget.HasValue ? Math.Max(0, Math.Min(Stats.SlotCount - 1, ForcedTarget.Value)) : Rng.Range(0, Stats.SlotCount);
            Phase = Phase.Plan;
            Notify();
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

        public List<SlotAction> Preview() => ComputePlan(Slots);

        /// <summary>
        /// 칸 성격 + 카드별 자리 보너스 + 강화 카드를 미리 계산(GDD 5절).
        /// 강화는 오른쪽 1칸에, 2칸(연계)에 놓이면 양옆(1·3칸)에 적용.
        /// </summary>
        public static List<SlotAction> ComputePlan(string[] slots)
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
                        if (c.Id == "guard") { a.Block = i == 2 ? Stats.GuardFinishBlock : c.Value; if (i == 2) a.Notes.Add("마무리 방어"); }
                        else if (c.Id == "potion") { a.Heal = c.Value + (i == 1 ? Stats.PotionLinkExtra : 0); if (i == 1) a.Notes.Add($"연계 +{Stats.PotionLinkExtra}"); }
                        else if (c.Id == "parry") a.IsParry = true;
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
            Phase = Phase.PlayerAttack;
            Notify();
            return plan;
        }

        /// <summary>공격 한 타. 적 HP가 0이 되면 승리.</summary>
        public int HitEnemy(int dmg)
        {
            if (IsOver) return 0;
            dmg = Math.Max(0, dmg);
            EnemyHp = Math.Max(0, EnemyHp - dmg);
            if (EnemyHp == 0) Phase = Phase.Victory;
            Notify();
            return dmg;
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
            if (a.Card.Kind == CardKind.Attack) for (int h = 0; h < a.Hits && !IsOver; h++) HitEnemy(a.DamagePerHit);
            else ApplySupport(a);
        }

        /// <summary>적 공격. 노린 칸에 패링 카드가 있으면 경합 시작, 아니면 즉시 피해(막기 적용).</summary>
        public EnemyAttackResult EnemyAttack()
        {
            if (Phase != Phase.PlayerAttack) return null;
            var r = new EnemyAttackResult { Slot = TargetSlot, RawDamage = Rng.Range(Enemy.AtkMin, Enemy.AtkMax + 1) };
            LastEnemyAttack = r;
            if (ValidSlot(TargetSlot) && Slots[TargetSlot] == "parry")
            {
                r.Parried = true;
                Clash = new Clash(Rng);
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
            r.Blocked = Math.Min(Block, r.RawDamage);
            r.Taken = r.RawDamage - r.Blocked;
            HeroHp = Math.Max(0, HeroHp - r.Taken);
        }

        /// <summary>경합이 끝난 뒤 호출. 성공 = 반격 피해(반환), 실패 = 적 피해를 받음(반환: 받은 피해).</summary>
        public int FinishClash()
        {
            if (Phase != Phase.ParryClash || Clash == null || Clash.State == ClashState.Running) return 0;
            if (Clash.State == ClashState.Success)
            {
                Phase = Phase.Counter;
                return HitEnemy(Stats.CounterDamage(Clash.Keys.Length));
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
            Notify();
        }
    }
}
