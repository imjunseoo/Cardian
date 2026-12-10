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

        public static Quest ById(string id) => id == "ch1_goblin_hunt" ? GoblinHunt() : id == Ch2.QuestId ? Ch2.Woodcutter() : id == TowerStory.QuestId ? TowerStory.NewQuest() : null;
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
        // 리에트의 집: 가진 가구(놓인 것 포함) · 놓인 자리("id,x,y,돌림") · 가진 모양 · 지금 바닥/벽
        public string[] furnIds, homeItems, styles;
        public int[] furnCounts;
        public string homeFloor, homeWall;
        // 가방(소모품, 얻은 순) · 대기 중인 "다음 싸움" 효과 · 가진 장비(얻은 순, 같은 것 여럿 가능) · 낀 장비
        public string[] bagIds, pending, equipIds;
        public int[] bagCounts;
        public string weapon, coat, acc0, acc1;
        public int towerBest, towerLast, towerRuns;
        // 유실물(탑 2단계): 마을 보관함 · 판 수익 기록(지난 판 · 최고) · 상인에게 판 누계
        public string[] stash;
        public int towerLastValue, towerBestValue, lootSold;
        // 마을 3단계(11-30): 대장간 무기 강화(무기 id · 단계) · 미렐의 각인대 진열(카드 id · 그 진열을 만든 출근 횟수)
        public string[] forgeIds, cardStock;
        public int[] forgeLevels;
        public int cardStockAt = -1;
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

        /// <summary>최대 HP = 기본 + 장비(코트). 장비를 바꾸면 지금 HP도 같은 만큼 바뀐다(최소 1, 사용자 확정 11-26).</summary>
        public int MaxHp => Stats.HeroMaxHp + Gear.MaxHp + RunMaxHp;
        /// <summary>탑 밖(아티팩트·이벤트 빼고) 최대 HP.</summary>
        public int EquipMaxHp { get { var g = new HeroGear(); g.Add(Items.Equip(Weapon)); g.Add(Items.Equip(Coat)); g.Add(Items.Equip(Acc[0])); g.Add(Items.Equip(Acc[1])); return Stats.HeroMaxHp + g.MaxHp; } }

        // ───────────── 탑(Docs/GDD_TOWER.md) ─────────────
        /// <summary>지금 오르는 한 판(없으면 마을). 저장하지 않는다.</summary>
        public TowerRun Run;
        /// <summary>그 판에서 이벤트로 늘린 최대 HP(판이 끝나면 0).</summary>
        public int RunMaxHp;
        /// <summary>기록: 가장 높이 오른 층 · 지난 판 도달 층 · 출근(판) 횟수.</summary>
        public int TowerBest, TowerLast, TowerRuns;
        /// <summary>마을 보관함: 탑에서 들고 나온 유실물(상인에게 판다). 다음 출근은 빈 가방.</summary>
        public readonly List<string> Stash = new List<string>();
        /// <summary>판 수익 기록: 지난 판 들고 나온 값 · 한 판 최고 · 상인에게 판 누계(은화).</summary>
        public int TowerLastValue, TowerBestValue, LootSold;
        /// <summary>대장간 무기 강화 단계(무기 id → 1~5).</summary>
        public readonly Dictionary<string, int> Forged = new Dictionary<string, int>();
        /// <summary>미렐의 각인대 진열(카드 id) · 그 진열을 채운 때의 출근 횟수(다르면 새로 채움).</summary>
        public readonly List<string> CardStock = new List<string>();
        public int CardStockAt = -1;
        public int Hp = Stats.HeroMaxHp;
        public int Silver;
        public int BlankCards;
        /// <summary>지금 덱(전투에 들고 가는 카드).</summary>
        public readonly List<string> Deck = new List<string>(Cards.StarterDeck());
        /// <summary>보유 장수(덱에 든 것 포함). 덱 인벤토리에서 넣고 뺄 수 있는 범위.</summary>
        public readonly Dictionary<string, int> Owned = new Dictionary<string, int>();
        public readonly HashSet<string> Flags = new HashSet<string>();
        public Quest Quest = Quest.GoblinHunt();
        public Home Home = Home.Default();
        public string Map = "riet_home"; // 새로 시작 = 리에트의 집(꿈에서 깨어난다)
        public float PosX = -1f, PosY = -1f; // -1 = 그 지도의 시작 지점

        /// <summary>가방(소모품) 장수. 순서는 BagOrder(얻은 순).</summary>
        public readonly Dictionary<string, int> Bag = new Dictionary<string, int>();
        public readonly List<string> BagOrder = new List<string>();
        /// <summary>필드에서 써 둔 "다음 싸움" 효과(소모품 id). 다른 종류는 같이, 같은 종류는 하나만.</summary>
        public readonly HashSet<string> Pending = new HashSet<string>();
        /// <summary>가진 장비(낀 것 포함, 얻은 순).</summary>
        public readonly List<string> EquipOwned = new List<string> { Items.SwordStart, Items.CoatStart };
        public string Weapon = Items.SwordStart, Coat = Items.CoatStart;
        /// <summary>장신구 두 칸(null = 빔).</summary>
        public readonly string[] Acc = new string[2];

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
        /// <summary>싸움에 드는 장수(사용자 12-08): 탑 안이면 이 판에 얻은 패를 더하고 쉼터에서 덜어 낸 패를 뺀다. 최소 장수는 이 수로 센다.</summary>
        public int PlayDeckCount => Tower.Deck(this).Count;

        public bool CanRemoveFromDeck(string id) => InDeck(id) > 0 && PlayDeckCount > DeckMin;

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

        public bool DeckValid => PlayDeckCount >= DeckMin && Deck.Count <= DeckMax;

        /// <summary>
        /// 덱이 최소 장수보다 적으면 덱에 안 든 가진 패로 채운다(12-08: 탑 안에선 이 판 패까지 세므로 기본 패를 빼 둘 수 있고,
        /// 판이 끝나 그 패가 사라지면 모자랄 수 있다). 채운 장수.
        /// </summary>
        public int RefillDeck()
        {
            int added = 0;
            foreach (var id in new List<string>(Owned.Keys))
                while (Deck.Count < DeckMin && Spare(id) > 0) { Deck.Add(id); added++; }
            return added;
        }

        // ───────────── 전투 결과 · 필드 ─────────────

        /// <summary>전투 승리: 남은 HP를 이어받고 은화를 얻는다. foeFlag가 있으면 그 적은 다시 나오지 않는다.</summary>
        public BattleReward Win(EnemyDef enemy, int hpLeft, Rng rng, string foeFlag = null) => Win(new[] { enemy }, hpLeft, rng, foeFlag, true);

        /// <summary>
        /// 여러 마리 싸움의 승리: 은화는 적마다 더한다. counts = 의뢰에 드는 싸움인가(1장: 목격 지점만 센다, 외톨이 고블린은 은화만).
        /// 의뢰는 싸움 한 판에 한 번 오르고 빈 패도 한 장이다.
        /// </summary>
        public BattleReward Win(IList<EnemyDef> enemies, int hpLeft, Rng rng, string foeFlag, bool counts)
        {
            Hp = Math.Max(1, Math.Min(MaxHp, hpLeft));
            if (foeFlag != null) Flags.Add(foeFlag);
            var r = new BattleReward();
            bool target = false;
            foreach (var e in enemies)
            {
                r.Silver += e.SilverMax > 0 ? rng.Range(e.SilverMin, e.SilverMax + 1) : 0;
                if (Quest != null && Quest.EnemyId != null && e.Id.StartsWith(Quest.EnemyId, StringComparison.Ordinal)) target = true;
            }
            r.Silver = Gear.Silver(r.Silver); // 출근 도장 부적: 싸움 은화 +20%(올림)
            Silver += r.Silver;
            if (counts && target && Quest.Progress())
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

        // ───────────── 가게 ─────────────

        /// <summary>더 살 수 없는 물건인가: 카드는 종류마다 Shops.CardCap장까지, 바닥·벽 모양은 한 번만.</summary>
        public bool SoldOut(ShopItem it) =>
            it.Kind == "card" ? OwnedCount(it.Id) >= Shops.CardCap : it.Kind == "style" && Home.Styles.Contains(it.Id);

        public bool CanBuy(ShopItem it) => it != null && Silver >= it.Price && !SoldOut(it);

        /// <summary>은화를 내고 산다: 카드는 보유 카드에, 가구는 집 보관함에, 모양은 고를 수 있는 목록에.</summary>
        public bool Buy(ShopItem it)
        {
            if (!CanBuy(it)) return false;
            if (it.Kind == "card") { if (Cards.Get(it.Id) == null) return false; Grant(it.Id); }
            else if (it.Kind == "furn") { if (Furniture.Get(it.Id) == null) return false; Home.Grant(it.Id); }
            else if (it.Kind == "style") { if (Furniture.Style(it.Id) == null) return false; Home.Styles.Add(it.Id); }
            else return false;
            Silver -= it.Price;
            return true;
        }

        // ───────────── 가방 · 소모품 ─────────────

        public int ItemCount(string id) => id != null && Bag.TryGetValue(id, out int c) ? c : 0;

        public void GrantItem(string id, int n = 1)
        {
            if (Items.Use(id) == null || n <= 0) return;
            if (!BagOrder.Contains(id)) BagOrder.Add(id);
            Bag[id] = ItemCount(id) + n;
        }

        void TakeItem(string id)
        {
            int c = ItemCount(id) - 1;
            if (c > 0) Bag[id] = c;
            else { Bag.Remove(id); if (!Pending.Contains(id)) BagOrder.Remove(id); }
        }

        /// <summary>필드에서 쓸 수 있는가. 못 쓰면 이유(UI_SPEC 16-2 문구).</summary>
        public string FieldBlock(string id)
        {
            var d = Items.Use(id);
            if (d == null || ItemCount(id) <= 0) return "가진 것이 없어요";
            if (!d.Field) return "전투에서만 쓸 수 있어요";
            if (d.Pending && Pending.Contains(id)) return "이미 대기 중이에요";
            if ((d.Use == UseEffect.Heal || d.Use == UseEffect.Rest) && Hp >= MaxHp) return "HP가 가득해요";
            return null;
        }

        /// <summary>필드에서 쓴다: 회복·쉬기는 바로, "다음 싸움" 효과는 대기. 쓴 것을 돌려준다(못 쓰면 null).</summary>
        public ConsumableDef UseInField(string id)
        {
            if (FieldBlock(id) != null) return null;
            var d = Items.Use(id);
            if (d.Use == UseEffect.Heal) Hp = Math.Min(MaxHp, Hp + d.Value);
            else if (d.Use == UseEffect.Rest) Rest();
            else if (d.Pending) Pending.Add(id);
            TakeItem(id);
            return d;
        }

        /// <summary>전투에서 쓸 수 있는 것(가진 것만, 가방 순서).</summary>
        public List<ConsumableDef> BattleItems()
        {
            var l = new List<ConsumableDef>();
            foreach (var id in BagOrder) { var d = Items.Use(id); if (d != null && d.Battle && ItemCount(id) > 0) l.Add(d); }
            return l;
        }

        /// <summary>전투에서 하나 썼다(효과는 BattleModel.UseItem이 적용).</summary>
        public bool SpendInBattle(string id)
        {
            var d = Items.Use(id);
            if (d == null || !d.Battle || ItemCount(id) <= 0) return false;
            TakeItem(id);
            return true;
        }

        /// <summary>싸움이 시작될 때: 장비 보정을 넣고, 대기 중인 효과를 전투에 넘기고 지운다.</summary>
        public void StartBattle(BattleModel m)
        {
            m.ApplyGear(Gear);
            m.HeroHp = Math.Max(1, Math.Min(Hp, m.HeroMaxHp)); // 생성자는 기본 최대(40)로 잘라 둠 → 장비 반영 최대로 다시
            foreach (var id in Pending)
            {
                var d = Items.Use(id);
                if (d == null) continue;
                if (d.Use == UseEffect.NextFullHp) m.HeroHp = m.HeroMaxHp;
                else if (d.Use == UseEffect.NextWhet) m.Whet = d.Value;
                if (ItemCount(id) <= 0) BagOrder.Remove(id);
            }
            Pending.Clear();
        }

        // ───────────── 장비 ─────────────

        /// <summary>낀 장비를 모두 더한 보정.</summary>
        public HeroGear Gear
        {
            get
            {
                var g = WornGear;
                if (Run != null) g.Add(Tower.Gear(Run)); // 탑 안: 아티팩트도 더한다
                return g;
            }
        }

        /// <summary>리에트 기본 치명타 + 낀 장비만(아티팩트 빼고). 카드 시험장이 여기에 고른 아티팩트를 더한다.</summary>
        public HeroGear WornGear
        {
            get
            {
                var g = new HeroGear { CritChance = Stats.HeroCritChance, CritDamage = Stats.HeroCritDamage }; // 리에트 기본 치명타
                g.Add(Items.Equip(Weapon)); g.Add(Items.Equip(Coat));
                g.Add(Items.Equip(Acc[0])); g.Add(Items.Equip(Acc[1]));
                Forge.AddLevel(ref g, this, Weapon); // 대장간 강화
                return g;
            }
        }

        public void GrantEquip(string id) { if (Items.Equip(id) != null) EquipOwned.Add(id); }

        public int OwnedEquip(string id) { int n = 0; foreach (var e in EquipOwned) if (e == id) n++; return n; }

        public bool IsWorn(string id) => id != null && (Weapon == id || Coat == id || Acc[0] == id || Acc[1] == id);

        /// <summary>낄 수 있는가. 못 끼면 이유(UI_SPEC 16-3 문구). accSlot: 장신구를 넣을 칸(-1 = 빈 앞 칸).</summary>
        public string EquipBlock(string id, int accSlot = -1)
        {
            var e = Items.Equip(id);
            if (e == null || OwnedEquip(id) == 0) return "가진 장비가 아니에요";
            if (e.Slot != EquipSlot.Acc) return IsWorn(id) ? "이미 끼고 있어요" : null;
            if (accSlot >= 0 && Acc[accSlot] == id) return "이미 끼고 있어요";
            if (accSlot >= 0 ? Acc[1 - accSlot] == id : IsWorn(id)) return "같은 장신구는 하나만 낄 수 있어요";
            if (accSlot < 0 && Acc[0] != null && Acc[1] != null) return "바꿀 장신구 칸을 고르세요";
            return null;
        }

        /// <summary>낀다(무기·코트는 맞바꿈, 장신구는 고른 칸이나 빈 앞 칸). 최대 HP가 바뀌면 지금 HP도 같은 만큼(최소 1).</summary>
        public bool Equip(string id, int accSlot = -1)
        {
            if (EquipBlock(id, accSlot) != null) return false;
            int before = MaxHp;
            var e = Items.Equip(id);
            if (e.Slot == EquipSlot.Weapon) Weapon = id;
            else if (e.Slot == EquipSlot.Coat) Coat = id;
            else Acc[accSlot >= 0 ? accSlot : (Acc[0] == null ? 0 : 1)] = id;
            FollowMaxHp(before);
            return true;
        }

        /// <summary>장신구 칸을 비운다(무기·코트 칸은 비울 수 없음).</summary>
        public bool UnequipAcc(int accSlot)
        {
            if (accSlot < 0 || accSlot > 1 || Acc[accSlot] == null) return false;
            int before = MaxHp;
            Acc[accSlot] = null;
            FollowMaxHp(before);
            return true;
        }

        void FollowMaxHp(int before)
        {
            int d = MaxHp - before;
            if (d != 0) Hp = Math.Max(1, Math.Min(MaxHp, Hp + d));
        }

        // ───────────── 저장 ─────────────

        public SaveData ToData()
        {
            var ids = new List<string>(Owned.Keys);
            ids.Sort(StringComparer.Ordinal);
            var counts = new int[ids.Count];
            for (int i = 0; i < ids.Count; i++) counts[i] = Owned[ids[i]];
            var flags = new List<string>(Flags);
            flags.Sort(StringComparer.Ordinal);
            var furn = new List<string>(Home.Owned.Keys);
            furn.Sort(StringComparer.Ordinal);
            var furnN = new int[furn.Count];
            for (int i = 0; i < furn.Count; i++) furnN[i] = Home.Owned[furn[i]];
            var styles = new List<string>(Home.Styles);
            styles.Sort(StringComparer.Ordinal);
            return new SaveData
            {
                // 판 중에 저장되면(끄면) 그 판은 끝난 것으로: 탑 입구에서 HP 가득으로 다시
                hp = Run != null ? EquipMaxHp : Hp, maxHp = Run != null ? EquipMaxHp : MaxHp, silver = Silver, blankCards = BlankCards,
                deck = Deck.ToArray(), ownedIds = ids.ToArray(), ownedCounts = counts, flags = flags.ToArray(),
                questId = Quest?.Id, questStage = Quest != null ? (int)Quest.Stage : 0, questCount = Quest?.Count ?? 0,
                map = Run != null ? Tower.Entrance : Map, posX = Run != null ? Tower.EntranceX : PosX, posY = Run != null ? Tower.EntranceY : PosY,
                furnIds = furn.ToArray(), furnCounts = furnN, homeItems = Home.ItemsData(), styles = styles.ToArray(),
                homeFloor = Home.Floor, homeWall = Home.Wall,
                bagIds = BagOrder.ToArray(), bagCounts = BagOrder.ConvertAll(ItemCount).ToArray(), pending = new List<string>(Pending).ToArray(),
                equipIds = EquipOwned.ToArray(), weapon = Weapon, coat = Coat, acc0 = Acc[0], acc1 = Acc[1],
                towerBest = TowerBest, towerLast = TowerLast, towerRuns = TowerRuns,
                // 판 중에 끄면 쓰러진 것과 같게: 안전 칸에 든 것만 보관함으로
                stash = (Run != null ? StashWith(Run.Safe.Ids()) : Stash).ToArray(),
                towerLastValue = TowerLastValue, towerBestValue = TowerBestValue, lootSold = LootSold,
                forgeIds = new List<string>(Forged.Keys).ToArray(), forgeLevels = new List<int>(Forged.Values).ToArray(),
                cardStock = CardStock.ToArray(), cardStockAt = CardStockAt,
            };
        }

        List<string> StashWith(List<string> more) { var l = new List<string>(Stash); l.AddRange(more); return l; }

        /// <summary>저장 내용으로 되살린다. 모르는 카드 id는 버리고, 덱이 규칙에 안 맞으면 기본 덱으로.</summary>
        static bool Fits(GameState s, string id, EquipSlot k) { var e = Items.Equip(id); return e != null && e.Slot == k && s.OwnedEquip(id) > 0; }

        public static GameState FromData(SaveData d)
        {
            if (d == null) return null;
            var s = new GameState();
            if (d.equipIds != null && d.equipIds.Length > 0)
            {
                s.EquipOwned.Clear();
                foreach (var id in d.equipIds) s.GrantEquip(id);
                if (!s.EquipOwned.Contains(Items.SwordStart)) s.EquipOwned.Insert(0, Items.SwordStart);
                if (!s.EquipOwned.Contains(Items.CoatStart)) s.EquipOwned.Insert(1, Items.CoatStart);
            }
            // 낀 장비: 가진 것이고 칸이 맞을 때만(아니면 기본)
            if (Fits(s, d.weapon, EquipSlot.Weapon)) s.Weapon = d.weapon;
            if (Fits(s, d.coat, EquipSlot.Coat)) s.Coat = d.coat;
            if (Fits(s, d.acc0, EquipSlot.Acc)) s.Acc[0] = d.acc0;
            if (Fits(s, d.acc1, EquipSlot.Acc) && d.acc1 != s.Acc[0]) s.Acc[1] = d.acc1;
            s.Hp = Math.Max(1, Math.Min(s.MaxHp, d.hp));
            if (d.bagIds != null && d.bagCounts != null && d.bagIds.Length == d.bagCounts.Length)
                for (int i = 0; i < d.bagIds.Length; i++) s.GrantItem(d.bagIds[i], d.bagCounts[i]);
            if (d.pending != null)
                foreach (var id in d.pending)
                {
                    var u = Items.Use(id);
                    if (u == null || !u.Pending) continue;
                    s.Pending.Add(id);
                    if (!s.BagOrder.Contains(id)) s.BagOrder.Add(id);
                }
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
            s.TowerBest = d.towerBest; s.TowerLast = d.towerLast; s.TowerRuns = d.towerRuns;
            if (d.stash != null) foreach (var id in d.stash) if (Loot.Get(id) != null) s.Stash.Add(id);
            s.TowerLastValue = Math.Max(0, d.towerLastValue); s.TowerBestValue = Math.Max(0, d.towerBestValue); s.LootSold = Math.Max(0, d.lootSold);
            if (d.forgeIds != null && d.forgeLevels != null && d.forgeIds.Length == d.forgeLevels.Length)
                for (int i = 0; i < d.forgeIds.Length; i++)
                    if (Items.Equip(d.forgeIds[i]) != null && d.forgeLevels[i] > 0) s.Forged[d.forgeIds[i]] = Math.Min(Forge.MaxLevel, d.forgeLevels[i]);
            if (d.cardStock != null) foreach (var id in d.cardStock) if (Cards.Get(id) != null) s.CardStock.Add(id);
            s.CardStockAt = d.cardStockAt;
            if (Tower.IsTowerMap(s.Map)) { s.Map = Tower.Entrance; s.PosX = Tower.EntranceX; s.PosY = Tower.EntranceY; }
            s.Home = Home.FromData(d.furnIds, d.furnCounts, d.homeItems, d.styles, d.homeFloor, d.homeWall); // 옛 저장 = 처음 집
            return s;
        }
    }
}
