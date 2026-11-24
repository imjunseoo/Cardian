using System;
using System.Collections.Generic;

namespace Cardian
{
    /// <summary>의뢰 단계: 제안됨(게시판에 붙어 있음) → 진행 중 → 목표 달성 → 보고함.</summary>
    public enum QuestStage { Offered, Active, Done, Reported }

    /// <summary>의뢰 한 건(GDD_FIELD 6절, 스토리 02_game_storyline A절). 지금은 "적 n마리 퇴치"형만.</summary>
    public sealed class Quest
    {
        public string Id, Title, EnemyId;
        public int Goal, Count, RewardSilver;
        public QuestStage Stage = QuestStage.Offered;

        /// <summary>목표를 채웠는가(보고 전·후 모두).</summary>
        public bool Done => Stage == QuestStage.Done || Stage == QuestStage.Reported;

        public bool Accept()
        {
            if (Stage != QuestStage.Offered) return false;
            Stage = QuestStage.Active;
            return true;
        }

        /// <summary>진행 중일 때만 센다. 목표를 채우면 달성 단계로.</summary>
        public bool Progress()
        {
            if (Stage != QuestStage.Active) return false;
            Count++;
            if (Count >= Goal) Stage = QuestStage.Done;
            return true;
        }

        /// <summary>1장: 「이끼 고블린 목격(3) 퇴치」. 보상 수치는 임시(CH1_PLAN 1절).</summary>
        public static Quest GoblinHunt() => new Quest { Id = "ch1_goblin_hunt", Title = "이끼 고블린 퇴치", EnemyId = "moss_goblin", Goal = 3, RewardSilver = 30 };

        public static Quest ById(string id) => id == "ch1_goblin_hunt" ? GoblinHunt() : null;
    }

    public struct BattleReward
    {
        public int Silver;        // 은화(닢). 잡몹 보상은 은화만(사용자 결정)
        public int BlankCards;    // 빈 패(스토리 아이템, 진행 중인 의뢰 대상에게서만)
        public bool QuestJustDone;
    }

    /// <summary>저장 파일 한 칸(JSON으로 그대로 쓴다).</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int hp, maxHp, silver, blankCards;
        public string[] deck, ownedIds, flags;
        public int[] ownedCounts;
        public string questId;
        public int questStage, questCount;
        public string map;
        public float posX = -1f, posY = -1f;
    }

    /// <summary>
    /// 전투 사이에 이어지는 진행 상태(순수 C#, 저장 대상): HP·보유 카드·덱·은화·의뢰·필드에서 일어난 일(연 상자, 쓰러뜨린 적)·위치.
    /// 죽어도 덱은 남는다(사용자 결정). 패배하면 은화 일부를 잃고 HP를 채워 쉬던 곳에서 다시("오늘은 퇴근").
    /// </summary>
    public sealed class GameState
    {
        public const float DefeatSilverLoss = 0.2f;
        public const int ChestSilverMin = 5, ChestSilverMax = 9;
        /// <summary>덱 장수 범위(CH1_PLAN 1절 기본값). 손패 6장 + 한 턴 3장 사용을 감안한 최소.</summary>
        public const int DeckMin = 10, DeckMax = 20;

        public int MaxHp = Stats.HeroMaxHp;
        public int Hp = Stats.HeroMaxHp;
        public int Silver;
        public int BlankCards;
        /// <summary>지금 덱(전투에 들고 가는 카드).</summary>
        public readonly List<string> Deck = new List<string>(Cards.StarterDeck());
        /// <summary>보유 장수(덱에 든 것 포함). 덱 인벤토리에서 넣고 뺄 수 있는 범위.</summary>
        public readonly Dictionary<string, int> Owned = new Dictionary<string, int>();
        public readonly HashSet<string> Flags = new HashSet<string>();
        public Quest Quest = Quest.GoblinHunt();
        public string Map = "mornhill"; // 새로 시작 = 모른힐 길드 앞
        public float PosX = -1f, PosY = -1f; // -1 = 그 지도의 시작 지점

        public GameState()
        {
            foreach (var id in Deck) Grant(id);
            // 여벌 3장: 새 카드를 얻기 전에도 덱 편집이 의미 있게
            Grant("slash"); Grant("guard"); Grant("potion");
        }

        public bool Has(string flag) => flag != null && Flags.Contains(flag);

        // ───────────── 보유 카드 · 덱 편집 ─────────────

        public void Grant(string id, int n = 1)
        {
            if (Cards.Get(id) == null || n <= 0) return;
            Owned.TryGetValue(id, out int c);
            Owned[id] = c + n;
        }

        public int OwnedCount(string id) => Owned.TryGetValue(id, out int c) ? c : 0;

        public int InDeck(string id)
        {
            int n = 0;
            foreach (var d in Deck) if (d == id) n++;
            return n;
        }

        /// <summary>덱에 안 든 여벌 장수.</summary>
        public int Spare(string id) => OwnedCount(id) - InDeck(id);

        public bool CanAddToDeck(string id) => Spare(id) > 0 && Deck.Count < DeckMax;
        public bool CanRemoveFromDeck(string id) => InDeck(id) > 0 && Deck.Count > DeckMin;

        public bool AddToDeck(string id)
        {
            if (!CanAddToDeck(id)) return false;
            Deck.Add(id);
            return true;
        }

        /// <summary>enforceMin = false: 덱 인벤토리처럼 편집 중에는 최소 장수 아래로도 뺄 수 있다(닫을 때 DeckValid로 검사).</summary>
        public bool RemoveFromDeck(string id, bool enforceMin = true)
        {
            if (enforceMin ? !CanRemoveFromDeck(id) : InDeck(id) <= 0) return false;
            Deck.Remove(id);
            return true;
        }

        public bool DeckValid => Deck.Count >= DeckMin && Deck.Count <= DeckMax;

        // ───────────── 전투 결과 · 필드 ─────────────

        /// <summary>전투 승리: 남은 HP를 이어받고 은화를 얻는다. foeFlag가 있으면 그 적은 다시 나오지 않는다.</summary>
        public BattleReward Win(EnemyDef enemy, int hpLeft, Rng rng, string foeFlag = null)
        {
            Hp = Math.Max(1, Math.Min(MaxHp, hpLeft));
            if (foeFlag != null) Flags.Add(foeFlag);
            var r = new BattleReward { Silver = enemy.SilverMax > 0 ? rng.Range(enemy.SilverMin, enemy.SilverMax + 1) : 0 };
            Silver += r.Silver;
            if (Quest != null && Quest.EnemyId == enemy.Id && Quest.Progress())
            {
                r.BlankCards = 1; // 덧쓰인 고블린의 가슴에서 빈 패가 떨어진다(1장)
                BlankCards++;
                r.QuestJustDone = Quest.Stage == QuestStage.Done;
            }
            return r;
        }

        /// <summary>전투 패배: 은화의 20%(내림)를 잃고 HP를 가득 채운다. 잃은 은화를 돌려준다.</summary>
        public int Lose()
        {
            int lost = (int)Math.Floor(Silver * DefeatSilverLoss);
            Silver -= lost;
            Hp = MaxHp;
            PosX = PosY = -1f;
            return lost;
        }

        /// <summary>상자 열기: 처음 한 번만 은화. 이미 연 상자는 0.</summary>
        public int OpenChest(string flag, Rng rng)
        {
            if (!Flags.Add(flag)) return 0;
            int s = rng.Range(ChestSilverMin, ChestSilverMax + 1);
            Silver += s;
            return s;
        }

        /// <summary>달성한 의뢰를 보고: 보상 은화를 받는다(이미 보고했거나 아직 못 채웠으면 0).</summary>
        public int ReportQuest()
        {
            if (Quest == null || Quest.Stage != QuestStage.Done) return 0;
            Quest.Stage = QuestStage.Reported;
            Silver += Quest.RewardSilver;
            return Quest.RewardSilver;
        }

        public void Rest() => Hp = MaxHp;

        // ───────────── 저장 ─────────────

        public SaveData ToData()
        {
            var ids = new List<string>(Owned.Keys);
            ids.Sort(StringComparer.Ordinal);
            var counts = new int[ids.Count];
            for (int i = 0; i < ids.Count; i++) counts[i] = Owned[ids[i]];
            var flags = new List<string>(Flags);
            flags.Sort(StringComparer.Ordinal);
            return new SaveData
            {
                hp = Hp, maxHp = MaxHp, silver = Silver, blankCards = BlankCards,
                deck = Deck.ToArray(), ownedIds = ids.ToArray(), ownedCounts = counts, flags = flags.ToArray(),
                questId = Quest?.Id, questStage = Quest != null ? (int)Quest.Stage : 0, questCount = Quest?.Count ?? 0,
                map = Map, posX = PosX, posY = PosY,
            };
        }

        /// <summary>저장 내용으로 되살린다. 모르는 카드 id는 버리고, 덱이 규칙에 안 맞으면 기본 덱으로.</summary>
        public static GameState FromData(SaveData d)
        {
            if (d == null) return null;
            var s = new GameState();
            s.MaxHp = d.maxHp > 0 ? d.maxHp : Stats.HeroMaxHp;
            s.Hp = Math.Max(1, Math.Min(s.MaxHp, d.hp));
            s.Silver = Math.Max(0, d.silver);
            s.BlankCards = Math.Max(0, d.blankCards);
            if (d.ownedIds != null && d.ownedCounts != null && d.ownedIds.Length == d.ownedCounts.Length && d.ownedIds.Length > 0)
            {
                s.Owned.Clear();
                for (int i = 0; i < d.ownedIds.Length; i++) s.Grant(d.ownedIds[i], d.ownedCounts[i]);
            }
            if (d.deck != null)
            {
                var deck = new List<string>();
                var used = new Dictionary<string, int>();
                foreach (var id in d.deck)
                {
                    used.TryGetValue(id, out int u);
                    if (Cards.Get(id) == null || u >= s.OwnedCount(id)) continue; // 모르는 카드·보유보다 많은 장수는 버림
                    used[id] = u + 1;
                    deck.Add(id);
                }
                if (deck.Count >= DeckMin && deck.Count <= DeckMax) { s.Deck.Clear(); s.Deck.AddRange(deck); }
            }
            if (d.flags != null) foreach (var f in d.flags) s.Flags.Add(f);
            var q = Quest.ById(d.questId);
            if (q != null)
            {
                q.Stage = (QuestStage)Math.Max(0, Math.Min(3, d.questStage));
                q.Count = Math.Max(0, Math.Min(q.Goal, d.questCount));
                s.Quest = q;
            }
            if (!string.IsNullOrEmpty(d.map)) s.Map = d.map;
            s.PosX = d.posX; s.PosY = d.posY;
            return s;
        }
    }
}
