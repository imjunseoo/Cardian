using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Cardian.EditorTools
{
    /// <summary>
    /// 수치 균형 자동 시뮬레이션(사용자 12-02 "1~3 아주 쉽게 · 4~10 적당히 어렵게 · 10~15 어렵게 · 15~20 아주 어렵게").
    /// 전투 규칙(BattleModel)·탑 규칙(Tower)을 그대로 쓰고, 사람처럼 놓는 배치 · 키 수별 경합 성공률 · 갈래·이벤트·아티팩트·카드 고르기를 붙여
    /// 1~20층 판을 여러 번 돌린다. 연출 없음(배치 모드에서 몇 분).
    ///   Unity -batchmode -quit -projectPath . -executeMethod Cardian.EditorTools.BalanceSim.Run [-simRuns 150] [-simOut 경로.md] [-simTag 이름]
    /// </summary>
    public static class BalanceSim
    {
        // ───────────── 갈래 틀(Tools/build_maps.py TOWER_LAYOUTS와 같음) ─────────────
        static readonly Dictionary<string, string[][]> Frames = new Dictionary<string, string[][]>
        {
            { "a", new[] { new[] { "start", "a1,a2,a3" }, new[] { "a1", "b1" }, new[] { "a2", "b1,b2" }, new[] { "a3", "b2" }, new[] { "b1", "stairs" }, new[] { "b2", "stairs" }, new[] { "stairs", "" } } },
            { "b", new[] { new[] { "start", "a1,a2" }, new[] { "a1", "b1,b2" }, new[] { "a2", "b2,b3" }, new[] { "b1", "stairs" }, new[] { "b2", "stairs" }, new[] { "b3", "stairs" }, new[] { "stairs", "" } } },
            { "c", new[] { new[] { "start", "a1,a2" }, new[] { "a1", "b1,b2" }, new[] { "a2", "b2" }, new[] { "b1", "c1" }, new[] { "b2", "c1,c2" }, new[] { "c1", "stairs" }, new[] { "c2", "stairs" }, new[] { "stairs", "" } } },
            { "boss", new[] { new[] { "start", "boss" }, new[] { "boss", "stairs" }, new[] { "stairs", "" } } },
        };

        static string[][] FrameOf(string layout) =>
            layout.EndsWith("_a") ? Frames["a"] : layout.EndsWith("_b") ? Frames["b"] : layout.EndsWith("_c") ? Frames["c"] : Frames["boss"];

        // ───────────── 실력 · 성장 ─────────────

        sealed class Skill
        {
            public string Name;
            public float Offset;     // 경합 성공률에 더함
            public float PerfectRate; // 성공한 경합 중 완벽 반격 비율
        }

        static readonly Skill Casual = new Skill { Name = "서툰 손", Offset = -0.12f, PerfectRate = 0.2f };
        static readonly Skill Average = new Skill { Name = "보통 손", Offset = 0f, PerfectRate = 0.4f };
        static readonly Skill Skilled = new Skill { Name = "익숙한 손", Offset = 0.08f, PerfectRate = 0.6f };

        sealed class Profile
        {
            public string Name;
            public Action<GameState> Setup;
        }

        static readonly Profile Fresh = new Profile
        {
            Name = "성장 없음(시작 덱 + 룬 각인 · 기본 장비)",
            Setup = s => { s.Grant("rune"); s.Deck.Add("rune"); },
        };

        static readonly Profile Grown = new Profile
        {
            Name = "마을 성장(무쇠 덧날 검 +3강 · 양털 코트 · 톱니 부적 · 손목띠 · 좋은 카드 3장)",
            Setup = s =>
            {
                s.Grant("rune"); s.Deck.Add("rune");
                foreach (var e in new[] { "eq_sword_iron", "eq_coat_wool", "eq_acc_gear", "eq_acc_wrist" }) { s.GrantEquip(e); s.Equip(e); }
                s.Forged["eq_sword_iron"] = 3;
                foreach (var c in new[] { "deep_slash", "brace", "flurry" }) { s.Grant(c); s.Deck.Add(c); }
                s.Hp = s.MaxHp;
            },
        };

        // ───────────── 기록 ─────────────

        sealed class Stat
        {
            public int Runs;
            public readonly int[] Reached = new int[22];   // 그 층에 들어간 판 수
            public readonly int[] Died = new int[22];      // 그 층에서 쓰러진 판 수
            public readonly double[] HpPctSum = new double[22]; // 그 층에 들어갈 때 HP %
            public readonly int[] Fights = new int[22];
            public readonly double[] TakenSum = new double[22]; // 싸움 한 번에 받은 피해
            public readonly double[] TurnSum = new double[22];
            public readonly int[] BossTry = new int[22], BossWin = new int[22];
            public readonly double[] AtkSum = new double[22], MaxHpSum = new double[22], FoeHpSum = new double[22];
            public int Cleared;
            public double ArtSum, CardSum;
        }

        /// <summary>싸움 한 번을 턴마다 적어 본다(시뮬레이터 확인용).</summary>
        public static void Trace()
        {
            var s = new GameState(); Fresh.Setup(s); s.Flags.Add(Tower.Part2Flag);
            var r = Tower.Begin(s, 1234);
            var enc = Tower.Fight(r, NodeKind.Enemy);
            var m = new BattleModel(99, null, Tower.Deck(s), s.Hp, enc.Foes);
            s.StartBattle(m);
            var rng = new Rng(5);
            var sb = new StringBuilder();
            sb.AppendLine($"foes: {string.Join(", ", m.Foes.Select(f => f.Def.Name + " " + f.Hp))} hero {m.HeroHp}/{m.HeroMaxHp}");
            for (int t = 0; t < 12 && !m.IsOver; t++)
            {
                m.BeginTurn();
                sb.AppendLine($"T{m.Turn} hand [{string.Join(",", m.Hand)}] targets [{string.Join(",", m.Foes.Select(f => f.TargetSlot))}]");
                ChoosePlan(m, Average);
                sb.AppendLine($"  slots [{string.Join(",", m.Slots.Select(x => x ?? "-"))}]");
                var plan = m.Commit();
                foreach (var a in plan) { if (m.IsOver) break; m.ApplyAction(a); sb.AppendLine($"  act {a.Card?.Id} dmg {a.TotalDamage} block {a.Block} -> foes {string.Join(",", m.Foes.Select(f => f.Hp))} phase {m.Phase}"); }
                while (!m.IsOver) { var e = m.EnemyAttack(); if (e == null) break; if (m.Phase == Phase.ParryClash) { ResolveClash(m.Clash, Average, rng); m.FinishClash(); } sb.AppendLine($"  enemy {e.Foe} slot {e.Slot} raw {e.RawDamage} taken {e.Taken} parried {e.Parried} hero {m.HeroHp} phase {m.Phase}"); }
                if (!m.IsOver) m.EndTurn();
            }
            sb.AppendLine($"end {m.Phase} hero {m.HeroHp}");
            Debug.Log("[BalanceSim trace] " + sb.ToString().Replace("\n", " | "));
        }

        public static void Run()
        {
            int runs = IntArg("-simRuns", 150);
            string tag = StrArg("-simTag") ?? "now";
            string outPath = StrArg("-simOut") ?? Path.Combine("Docs", "balance", $"sim_{tag}.md");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var cases = new List<(Profile p, Skill k)> { (Fresh, Average), (Fresh, Casual), (Fresh, Skilled), (Grown, Average) };
            var results = new List<(Profile p, Skill k, Stat st)>();
            foreach (var c in cases)
            {
                var st = new Stat();
                for (int i = 0; i < runs; i++) SimRun(c.p, c.k, 1000 + i * 7919, st);
                results.Add((c.p, c.k, st));
                Debug.Log($"[BalanceSim] {c.p.Name} / {c.k.Name}: 20층 정복 {Pct(st.Cleared, st.Runs)} · {sw.Elapsed.TotalSeconds:F0}s");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, Report(results, runs, tag), new UTF8Encoding(false));
            Debug.Log($"[BalanceSim] done {sw.Elapsed.TotalSeconds:F0}s → {outPath}");
        }

        /// <summary>
        /// 곡선 후보 여럿을 한 번에: 파일의 줄마다 "이름|체력 배수 20개|공격 더함 20개"(쉼표). 경우는 성장 없음·보통 손 · 마을 성장·보통 손.
        ///   -executeMethod Cardian.EditorTools.BalanceSim.Sweep -simVariants 후보.txt -simRuns 150 -simOut 결과.md
        /// </summary>
        public static void Sweep()
        {
            int runs = IntArg("-simRuns", 150);
            var lines = File.ReadAllLines(StrArg("-simVariants"));
            var sb = new StringBuilder();
            sb.Append("| 후보 · 경우 |"); for (int f = 1; f <= 20; f++) sb.Append($" {f} |"); sb.AppendLine(" 정복 | 5·10·15·20 우두머리 승률 |");
            sb.Append("|---|"); for (int f = 1; f <= 21; f++) sb.Append("---|"); sb.AppendLine("---|");
            var hp0 = (float[])Tower.FoeHpCurve.Clone(); var atk0 = (int[])Tower.FoeAtkCurve.Clone();
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                var p = line.Split('|');
                var hp = p[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var atk = p[2].Split(',').Select(int.Parse).ToArray();
                for (int f = 1; f <= 20; f++) { Tower.FoeHpCurve[f] = hp[f - 1]; Tower.FoeAtkCurve[f] = atk[f - 1]; }
                if (p.Length > 3) // 석상: 체력,공격 최소,공격 최대,경합 키(읽기 전용 필드라 반사로)
                {
                    var sv = p[3].Split(',').Select(int.Parse).ToArray();
                    var t = typeof(EnemyDef);
                    t.GetField("MaxHp").SetValue(Enemies.GateStatueTw, sv[0]);
                    t.GetField("AtkMin").SetValue(Enemies.GateStatueTw, sv[1]);
                    t.GetField("AtkMax").SetValue(Enemies.GateStatueTw, sv[2]);
                    Enemies.GateStatueTw.ClashKeys = sv[3];
                }
                foreach (var c in new[] { (Fresh, Average), (Grown, Average) })
                {
                    var st = new Stat();
                    for (int i = 0; i < runs; i++) SimRun(c.Item1, c.Item2, 1000 + i * 7919, st);
                    sb.Append($"| {p[0]} · {Short(c.Item1)} |");
                    for (int f = 1; f <= 20; f++) sb.Append($" {Pct(st.Reached[f] - st.Died[f], st.Runs)} |");
                    sb.AppendLine($" {Pct(st.Cleared, st.Runs)} | {Pct(st.BossWin[5], st.BossTry[5])} · {Pct(st.BossWin[10], st.BossTry[10])} · {Pct(st.BossWin[15], st.BossTry[15])} · {Pct(st.BossWin[20], st.BossTry[20])} |");
                }
            }
            for (int f = 0; f < hp0.Length; f++) { Tower.FoeHpCurve[f] = hp0[f]; Tower.FoeAtkCurve[f] = atk0[f]; }
            File.WriteAllText(StrArg("-simOut"), sb.ToString(), new UTF8Encoding(false));
            Debug.Log("[BalanceSim] sweep done");
        }

        static string Pct(int a, int b) => b <= 0 ? "-" : $"{100.0 * a / b:F0}%";

        static string Report(List<(Profile p, Skill k, Stat st)> rs, int runs, string tag)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# 수치 균형 시뮬레이션 — {tag} ({DateTime.Now:yyyy-MM-dd HH:mm})");
            sb.AppendLine();
            sb.AppendLine($"경우마다 {runs}판. 1층부터 20층까지(안개 열림). 경합 성공률(보통 손): 키 3개 93% · 4개 86% · 5개 76% · 6개 64%(+경합 시간 0.3초마다 4%p), 돌 하나 90%.");
            sb.AppendLine("배치 = 칸마다 손패 조합을 다 미리 보고(실제 계산 그대로) 예상 피해·막기·패링·처치를 따져 고름. 적의 노림은 버릇으로 보이는 것만 앎.");
            sb.AppendLine();
            sb.AppendLine("## 요약: 그 층을 넘긴 판 비율(살아남은 비율)");
            sb.AppendLine();
            sb.Append("| 경우 |"); for (int f = 1; f <= 20; f++) sb.Append($" {f} |"); sb.AppendLine(" 정복 |");
            sb.Append("|---|"); for (int f = 1; f <= 20; f++) sb.Append("---|"); sb.AppendLine("---|");
            foreach (var r in rs)
            {
                sb.Append($"| {Short(r.p)} · {r.k.Name} |");
                for (int f = 1; f <= 20; f++) sb.Append($" {Pct(r.st.Reached[f] - r.st.Died[f], r.st.Runs)} |");
                sb.AppendLine($" {Pct(r.st.Cleared, r.st.Runs)} |");
            }
            foreach (var r in rs)
            {
                sb.AppendLine();
                sb.AppendLine($"## {r.p.Name} · {r.k.Name}");
                sb.AppendLine();
                sb.AppendLine("| 층 | 들어감 | 그 층에서 쓰러짐 | 그 층 사망률 | 들어갈 때 HP | 최대 HP | 공격력(장비+아티팩트) | 싸움당 적 체력 합 | 싸움당 받은 피해 | 싸움당 턴 | 우두머리 승률 |");
                sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
                var st = r.st;
                for (int f = 1; f <= 20; f++)
                {
                    if (st.Reached[f] == 0) { sb.AppendLine($"| {f} | 0 | - | - | - | - | - | - | - | - | - |"); continue; }
                    string boss = st.BossTry[f] > 0 ? Pct(st.BossWin[f], st.BossTry[f]) : "";
                    sb.AppendLine($"| {f} | {st.Reached[f]} | {st.Died[f]} | {Pct(st.Died[f], st.Reached[f])} | {st.HpPctSum[f] / st.Reached[f]:F0}% | {st.MaxHpSum[f] / st.Reached[f]:F0} | {st.AtkSum[f] / st.Reached[f]:F1} | {(st.Fights[f] > 0 ? st.FoeHpSum[f] / st.Fights[f] : 0):F0} | " +
                                  $"{(st.Fights[f] > 0 ? st.TakenSum[f] / st.Fights[f] : 0):F1} | {(st.Fights[f] > 0 ? st.TurnSum[f] / st.Fights[f] : 0):F1} | {boss} |");
                }
                sb.AppendLine();
                sb.AppendLine($"한 판 평균 아티팩트 {st.ArtSum / st.Runs:F1}개 · 이 판 카드 {st.CardSum / st.Runs:F1}장.");
            }
            return sb.ToString();
        }

        static string Short(Profile p) => p == Fresh ? "성장 없음" : "마을 성장";

        // ───────────── 한 판 ─────────────

        static void SimRun(Profile prof, Skill skill, int seed, Stat st)
        {
            var s = new GameState();
            prof.Setup(s);
            s.Flags.Add(Tower.Part2Flag); // 20층까지
            var r = Tower.Begin(s, seed);
            var rng = new Rng(seed * 31 + 7);
            st.Runs++;
            while (true)
            {
                int f = r.Floor;
                st.Reached[f]++;
                st.HpPctSum[f] += 100.0 * s.Hp / Math.Max(1, s.MaxHp);
                st.AtkSum[f] += s.Gear.Atk + s.Gear.Magic * 0.5; st.MaxHpSum[f] += s.MaxHp;
                var frame = FrameOf(r.Layout);
                var next = frame.ToDictionary(e => e[0], e => e[1]);
                Tower.AssignKinds(r, frame.Select(e => e[0]).ToList());
                string at = "start";
                Tower.Visit(r, at);
                bool died = false, topCleared = false;
                while (true)
                {
                    var opts = next[at].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Where(id => !r.Visited.Contains(id)).ToList();
                    if (opts.Count == 0) break;
                    at = ChoosePath(s, r, opts, rng);
                    Tower.Visit(r, at);
                    if (at == "stairs") break;
                    var k = r.Kinds[at];
                    if (k == NodeKind.Enemy || k == NodeKind.Boss || k == NodeKind.Elite)
                    {
                        bool boss = k == NodeKind.Boss, elite = k == NodeKind.Elite;
                        if (boss) st.BossTry[f]++;
                        int hp0 = s.Hp;
                        foreach (var fe in r.Fights[at].Foes) st.FoeHpSum[f] += fe.MaxHp;
                        bool won = Fight(s, r.Fights[at], rng.Range(1, int.MaxValue), skill, out int turns);
                        st.Fights[f]++; st.TakenSum[f] += Math.Max(0, hp0 - s.Hp); st.TurnSum[f] += turns;
                        if (!won) { died = true; break; }
                        if (boss) st.BossWin[f]++;
                        r.Done.Add(at);
                        if (boss && f >= Tower.Top(s)) { topCleared = true; break; }
                        if (boss || elite) r.Artifacts.Add(Artifacts.Offer(r.Rng, f, true).OrderByDescending(ArtValue).First().Id); // 우두머리·강적 = 아티팩트 + 카드
                        r.CardPicks++;                                                                                      // 일반 적 = 카드(12-02)
                    }
                    else if (k == NodeKind.Shop) r.Done.Add(at); // 노점: 은화를 안 셈(시뮬레이션 밖)
                    else if (k == NodeKind.Rest) // 쉼터: HP가 70% 아래면 쉬고, 아니면 약한 패(응급약 → 날 세우기) 덜어 내기
                    {
                        if (s.Hp < s.MaxHp * 0.7f || Tower.Deck(s).Count <= 8) Tower.Apply(s, TowerEvents.Rest.Choices[0]);
                        else { var dk = Tower.Deck(s); string rm = dk.Contains("potion") ? "potion" : dk.Contains("hone") ? "hone" : dk[0]; r.Removed.Add(rm); }
                        r.Done.Add(at);
                    }
                    else if (k == NodeKind.Npc || k == NodeKind.Event)
                    {
                        var ev = TowerEvents.Get(r.Content[at]);
                        if (ev != null)
                        {
                            var c = ev.Choices.OrderByDescending(x => ChoiceValue(s, x)).First();
                            Tower.Apply(s, c);
                        }
                        r.Done.Add(at);
                    }
                    else
                    {
                        if (r.Rng.Range(0, 100) < Tower.ChestArtifactPct) r.Artifacts.Add(Artifacts.Offer(r.Rng, f, false).OrderByDescending(ArtValue).First().Id); // 보물상자: 가끔 아티팩트
                        r.Done.Add(at);
                    }
                    while (r.CardPicks > 0)
                    {
                        r.CardPicks--;
                        var cards = Tower.OfferCards(s, r.Rng, f, Tower.IsBossFloor(f) ? 30 : 0);
                        if (cards.Count > 0) Tower.GiveCard(r, cards.OrderByDescending(c => c.Rarity).First().Id);
                    }
                }
                if (died) { st.Died[f]++; break; }
                if (topCleared) { st.Cleared++; break; }
                if (!Tower.Climb(s)) { st.Cleared++; break; }
            }
            st.ArtSum += r.Artifacts.Count;
            st.CardSum += r.Cards.Count;
            s.Run = null;
        }

        static string ChoosePath(GameState s, TowerRun r, List<string> opts, Rng rng)
        {
            if (opts.Count == 1) return opts[0];
            float hp = (float)s.Hp / Math.Max(1, s.MaxHp);
            var w = new List<float>();
            foreach (var id in opts)
            {
                if (id == "stairs") { w.Add(1f); continue; }
                var k = r.Kinds[id];
                w.Add(k == NodeKind.Enemy ? (hp > 0.6f ? 3f : hp > 0.35f ? 1f : 0.3f) : k == NodeKind.Elite ? (hp > 0.75f ? 2.5f : 0.2f)
                      : k == NodeKind.Rest ? (hp < 0.6f ? 4f : 0.8f) : k == NodeKind.Boss ? 1f : k == NodeKind.Chest ? 1.2f : 2f);
            }
            float sum = w.Sum(), roll = rng.Range(0, 10000) / 10000f * sum;
            for (int i = 0; i < opts.Count; i++) { roll -= w[i]; if (roll <= 0) return opts[i]; }
            return opts[opts.Count - 1];
        }

        static float ArtValue(ArtifactDef a) =>
            a.Atk * 4f + a.MaxHp * 0.5f + a.DmgReduce * 5f + a.ChainFlat + a.ClashTime * 12f + a.CritChance * 0.3f + a.CritDamage * 0.08f + a.TurnBlock * 3f + a.BattleBlock * 0.8f + a.Magic * 2f;

        static float ChoiceValue(GameState s, EventChoice c)
        {
            int miss = s.MaxHp - s.Hp;
            switch (c.Effect)
            {
                case EventEffect.Heal: return Math.Min(c.Value, miss);
                case EventEffect.HealFull: return miss;
                case EventEffect.Hurt: return -c.Value;
                case EventEffect.MaxHp: return c.Value * 1.3f;
                case EventEffect.Card: return 7f;
                case EventEffect.HurtForCard: return s.Hp > c.Value + 10 ? 7f - c.Value : -50f;
                case EventEffect.Artifact: return 9f;
                case EventEffect.HurtForArtifact: return s.Hp > c.Value + 10 ? 9f - c.Value : -50f;
                case EventEffect.Loot: return 1f;
                case EventEffect.HurtForLoot: return s.Hp > 16 ? -5f : -50f;
                case EventEffect.Story: return -1f;
            }
            return 0f;
        }

        // ───────────── 싸움 한 번 ─────────────

        static bool Fight(GameState s, EncounterDef enc, int seed, Skill skill, out int turns)
        {
            BattleModel.Honed = new HashSet<string>();
            var m = new BattleModel(seed, null, Tower.Deck(s), s.Hp, enc.Foes);
            s.StartBattle(m);
            var rng = new Rng(seed ^ 0x5bd1e995);
            turns = 0;
            while (!m.IsOver && turns < 60)
            {
                m.BeginTurn();
                turns++;
                if (m.IsOver) break;
                ChoosePlan(m, skill);
                var plan = m.Commit();
                if (plan != null) foreach (var a in plan) { if (m.IsOver) break; m.ApplyAction(a); }
                while (!m.IsOver)
                {
                    var r = m.EnemyAttack();
                    if (r == null) break;
                    if (m.Phase == Phase.ParryClash) { ResolveClash(m.Clash, skill, rng); m.FinishClash(); }
                }
                if (!m.IsOver) m.EndTurn();
            }
            s.Hp = Math.Max(0, m.HeroHp);
            return m.Phase == Phase.Victory;
        }

        static float ClashP(int keys, float timeLimit, float nominal, Skill k)
        {
            float b = keys <= 3 ? 0.93f : keys == 4 ? 0.86f : keys == 5 ? 0.76f : 0.64f;
            b += (timeLimit - nominal) / 0.3f * 0.04f + k.Offset;
            return Mathf.Clamp(b, 0.05f, 0.98f);
        }

        static void ResolveClash(Clash c, Skill k, Rng rng)
        {
            if (c == null) return;
            if (c.GroupStart != null) // 돌 묶음: 돌마다 따로
            {
                for (int g = 0; g < c.GroupCount && c.State == ClashState.Running; g++)
                {
                    bool ok = rng.Range(0, 1000) < (int)(1000 * Mathf.Clamp(0.9f + k.Offset, 0.05f, 0.98f));
                    if (ok) { while (c.State == ClashState.Running && c.GroupOf(c.Index) == g) c.Press(c.Keys[c.Index]); }
                    else c.Press(Wrong(c.Keys[c.Index]));
                }
                return;
            }
            float p = ClashP(c.Keys.Length, c.TimeLimit, Stats.ClashTime, k);
            if (rng.Range(0, 1000) >= (int)(1000 * p)) { c.Press(Wrong(c.Keys[0])); return; }
            if (rng.Range(0, 1000) >= (int)(1000 * k.PerfectRate)) c.Tick(c.TimeLimit * 0.6f); // 완벽 반격이 아니면 시간 절반 넘게 씀
            while (c.State == ClashState.Running) c.Press(c.Keys[c.Index]);
        }

        static char Wrong(char want) => want == 'W' ? 'A' : 'W';

        // ── 배치: 손패로 만들 수 있는 칸 조합을 모두 미리 보고 가장 좋은 것 ──

        static void ChoosePlan(BattleModel m, Skill k)
        {
            int focus = PickFocus(m);
            m.SetFocus(focus);
            var ids = m.Hand.ToList();
            var counts = new Dictionary<string, int>();
            foreach (var id in ids) counts[id] = counts.TryGetValue(id, out int n) ? n + 1 : 1;
            var keys = counts.Keys.ToList();
            string[] best = new string[Stats.SlotCount];
            float bestScore = float.MinValue;
            var cur = new string[Stats.SlotCount];
            void Rec(int slot)
            {
                if (slot == Stats.SlotCount)
                {
                    float sc = Score(m, cur, k);
                    if (sc > bestScore) { bestScore = sc; Array.Copy(cur, best, cur.Length); }
                    return;
                }
                cur[slot] = null;
                Rec(slot + 1);
                foreach (var id in keys)
                {
                    if (counts[id] <= 0) continue;
                    counts[id]--; cur[slot] = id;
                    Rec(slot + 1);
                    counts[id]++; cur[slot] = null;
                }
            }
            Rec(0);
            for (int sl = 0; sl < best.Length; sl++)
                if (best[sl] != null) { int hi = m.Hand.IndexOf(best[sl]); if (hi >= 0) m.Place(hi, sl); }
        }

        static float AvgAtk(EnemyDef d) => (d.AtkMin + d.AtkMax) * 0.5f;

        static int PickFocus(BattleModel m)
        {
            int best = m.Focus; float bv = float.MinValue;
            for (int i = 0; i < m.Foes.Count; i++)
            {
                var f = m.Foes[i];
                if (!f.Alive || f.Def.Trial) continue;
                float v = (AvgAtk(f.Def) + (f.Def.Ranged ? 3f : 0f)) / Math.Max(1, f.Hp);
                if (v > bv) { bv = v; best = i; }
            }
            return best;
        }

        /// <summary>그 적의 이번 노림이 화면에 보이는가(버릇 · 우두머리 순서 · 석상).</summary>
        static bool Known(BattleModel m, BattleFoe f)
        {
            if (f.Def.Mod == "veil") return false; // 흐릿한 강적
            if (BattleUi.ShowAllIntents) return true; // 12-08: 모든 적의 이번 노림이 보인다
            switch (f.Def.Habit)
            {
                case EnemyHabit.FirstSlot: case EnemyHabit.Boss: case EnemyHabit.Trial: return true;
                case EnemyHabit.RepeatHit: case EnemyHabit.IdleFirst: return f.LastHitSlot >= 0;
            }
            return false;
        }

        static float Score(BattleModel m, string[] slots, Skill k)
        {
            var plan = m.PreviewFor(slots);
            var g = m.Gear;
            int dmg = 0, all = 0, block = 0, heal = 0, weak = 0, down = 0, vuln = 0;
            bool miss = false;
            var thorns = new int[Stats.SlotCount];
            foreach (var a in plan)
            {
                if (a.Card == null) continue;
                if (a.Card.Kind == CardKind.Attack)
                {
                    if (a.AllFoes) all += a.DamagePerHit; else dmg += a.TotalDamage;
                    if (a.TotalDamage > 0) weak = Math.Max(weak, BattleModel.WeakenOf(a.Card.Id));
                }
                else { block += a.Block; heal += a.Heal; }
                down += a.EnemyDown; vuln += a.Vulnerable; miss |= a.MissFirst;
                if (a.Thorns > 0 && a.Slot >= 0 && a.Slot < thorns.Length) thorns[a.Slot] += a.Thorns;
            }
            // 피해 나눠 보기: 지목한 적부터, 남으면 다음 적(연타·다음 카드는 다음 적으로 넘어감)
            var hp = m.Foes.Select(f => f.Alive ? f.Hp : 0).ToArray();
            var killed = new bool[hp.Length];
            float dealt = 0f;
            if (all > 0) for (int i = 0; i < hp.Length; i++) if (hp[i] > 0 && !m.Foes[i].Def.Trial) { int d = Math.Min(all, hp[i]); hp[i] -= d; dealt += d; }
            int rem = dmg;
            var order = new List<int> { m.Focus };
            for (int i = 0; i < hp.Length; i++) if (i != m.Focus) order.Add(i);
            foreach (int i in order)
            {
                if (rem <= 0 || hp[i] <= 0) continue;
                int d = Math.Min(rem, hp[i]); hp[i] -= d; rem -= d; dealt += d;
            }
            float killValue = 0f;
            for (int i = 0; i < hp.Length; i++)
                if (m.Foes[i].Alive && hp[i] <= 0) { killed[i] = true; killValue += AvgAtk(m.Foes[i].Def) * 1.2f + 4f; }
            // 받을 피해(기대값)
            float taken = 0f, counter = 0f, biggest = 0f;
            for (int i = 0; i < m.Foes.Count; i++)
            {
                var f = m.Foes[i];
                if (!f.Alive || killed[i] || f.TargetSlot < 0 || f.Move == FoeMove.Arrive) continue;
                float raw = AvgAtk(f.Def) * (f.Move == FoeMove.Bite ? Stats.BiteMult : 1);
                if (i == m.Focus) raw -= Math.Min(weak, raw - 1);
                raw = Math.Max(1f, raw - down) + vuln;
                raw = Math.Max(1f, raw - g.DmgReduce);
                biggest = Math.Max(biggest, raw);
                float sumT = 0f, sumC = 0f; int n = 0;
                for (int t = 0; t < Stats.SlotCount; t++)
                {
                    if (Known(m, f) && t != f.TargetSlot) continue;
                    n++;
                    if (Cards.IsParry(slots[t]))
                    {
                        float p = f.Def.Ranged ? Mathf.Clamp(0.9f + k.Offset, 0.05f, 0.98f)
                                : ClashP(f.Def.Trial ? Stats.TrialKeys(f.Passed) : f.Def.ClashKeys > 0 ? f.Def.ClashKeys : 5, g.ClashLimit(Stats.ClashTime), Stats.ClashTime, k);
                        if (slots[t] == "deft_parry") p = Mathf.Min(0.98f, p + 0.1f);
                        sumT += (1 - p) * raw;
                        sumC += p * (f.Def.Ranged ? raw : Stats.CounterDamage(5) * (1f + 0.5f * k.PerfectRate));
                    }
                    else { sumT += raw; sumC += thorns[t]; }
                }
                if (n > 0) { taken += sumT / n; counter += sumC / n; }
            }
            if (miss) taken -= biggest * 0.8f;
            taken = Math.Max(0f, taken - block);
            float hpRatio = (float)m.HeroHp / Math.Max(1, m.HeroMaxHp);
            float healEff = Math.Min(heal, m.HeroMaxHp - m.HeroHp) * (hpRatio < 0.5f ? 1.1f : 0.4f);
            float danger = taken >= m.HeroHp ? 200f : 0f; // 이번 턴에 쓰러질 배치는 피한다
            return dealt + killValue + counter * 0.7f - taken * 1.3f + healEff - danger;
        }

        static int IntArg(string name, int def) => int.TryParse(StrArg(name), out int v) ? v : def;

        static string StrArg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }
    }
}
