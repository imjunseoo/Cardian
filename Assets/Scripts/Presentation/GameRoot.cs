using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Cardian
{
    /// <summary>씬 진입점(씬에는 이것·카메라·Global Light 2D만). 월드·UI·연출을 코드로 만든다.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }
        public BattleModel Model { get; private set; }
        public WorldView World { get; private set; }
        public BattleUi Ui { get; private set; }
        public BattleDirector Director { get; private set; }
        /// <summary>필드 시험판: F2 = 아이소메트릭, F3 = 탑다운, F1 = 전투 화면(실행 인자 -cdField / -cdFieldTop). 처음 들어갈 때 만든다.</summary>
        public IsoField Field { get; private set; }
        IsoField _isoField, _topField;
        bool _fromField;

        /// <summary>전투 사이에 이어지는 진행 상태(HP·덱·은화·의뢰·필드 기록).</summary>
        public GameState State { get; private set; }
        public Rng FieldRng { get; private set; } = new Rng(System.Environment.TickCount);
        string _foeFlag, _returnToast, _returnTalk, _tutEnc;
        bool _towerDied;
        EncounterDef _enc = Encounters.Lone;
        BannerKind _returnKind;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            State = SaveSystem.Load() ?? new GameState(); // 저장이 있으면 이어 하기(타이틀 화면이 생기면 거기서 고름)
            if (!State.Has(TowerStory.On) && !State.Has(Ch1.Ended) && !Ch2.Active(State) && !Ch3.Active(State)) TowerStory.Begin(State); // 탑 출근판 1장(대본 08)
            if (int.TryParse(DebugAutomation.Arg("-cdQuestOn"), out int qn)) // 캡처용: 의뢰·곁가지 의뢰를 맡고 목격 n곳을 끝낸 상태로
            {
                State.Quest.Accept();
                for (int i = 0; i < qn; i++) State.Quest.Progress();
                State.Flags.Add(Ch1.TorbenOn); State.Flags.Add(Ch1.MinaOn); State.Flags.Add(Ch1.DreamSeen);
                State.Silver = 60;
            }
            if (DebugAutomation.Arg("-cdCh2") is string c2) // 캡처용: 2장 그 단계까지 진행한 상태로(afternoon·sleep·board·search·colonnade·hut·report)
            {
                if (c2 == "office") State = new GameState(); // 시험 빌드: 1장을 막 끝낸 새 상태로, 지점장실에서 2장 첫 장면부터
                State.Quest.Accept(); for (int i = 0; i < 3; i++) State.Quest.Progress(); State.ReportQuest();
                State.Flags.Add(Ch1.Ended); State.Flags.Add(Ch1.DreamSeen);
                string[] order = { "afternoon", "sleep", "board", "search", "colonnade", "hut", "report" };
                int k = System.Array.IndexOf(order, c2);
                if (c2 == "office") { State.Map = "guild_office"; State.PosX = 4; State.PosY = 3; }
                else Ch2.StartChapter(State);
                if (k >= 1) State.Flags.Add(Ch2.GurukMet);
                if (k >= 2) Ch2.Sleep(State);
                if (k >= 3) { State.Flags.Add(Ch2.SheetSeen); Ch2.Accept(State); }
                if (k >= 4) { Ch2.FindTrace(State, 1); Ch2.FindTrace(State, 2); }
                if (k >= 5) Ch2.BeatBoss(State);
                if (k >= 6) Ch2.FindWoodcutter(State);
            }
            if (DebugAutomation.Arg("-cdCh3") is string c3) // 캡처용: 3장 그 단계까지 진행한 상태로(sleep·guild·gate·go·roots·door·mural·yard·altar·end)
            {
                State = new GameState();
                State.Quest.Accept(); for (int i = 0; i < 3; i++) State.Quest.Progress(); State.ReportQuest();
                State.Flags.Add(Ch1.Ended); State.Flags.Add(Ch1.DreamSeen);
                Ch2.StartChapter(State); State.Flags.Add(Ch2.GurukMet); Ch2.Sleep(State); State.Flags.Add(Ch2.SheetSeen); Ch2.Accept(State);
                Ch2.FindTrace(State, 1); Ch2.FindTrace(State, 2); Ch2.BeatBoss(State); Ch2.FindWoodcutter(State); Ch2.Report(State);
                string[] order = { "sleep", "guild", "gate", "go", "roots", "door", "mural", "yard", "altar", "end" };
                int k = System.Array.IndexOf(order, c3);
                if (k >= 1) Ch3.StartChapter(State);
                if (k >= 2) Ch3.MeetMoa(State);
                if (k >= 3) Ch3.Join(State);
                if (k >= 4) { State.Flags.Add(Ch3.TreeSeen); State.Flags.Add(Ch3.RootsWon); State.Flags.Add(Ch3.LeafSeen); State.Flags.Add(Ch3.PathWon); }
                if (k >= 5) for (int i = 1; i <= Ch3.Roots; i++) Ch3.FindRoot(State, i);
                if (k >= 6) Ch3.OpenDoor(State);
                if (k >= 7) for (int i = 1; i <= Ch3.Murals; i++) Ch3.ReadMural(State, i);
                if (k >= 8) { State.Flags.Add(Ch3.StatueSeen); State.Flags.Add(Ch3.StatueDone); Ch3.BeatStatue(State); }
                if (k >= 9) Ch3.SeeAltar(State);
                string[] maps = { "riet_home", "guild_hall", "guild_hall", "red_tree", "red_tree", "red_tree", "ruin_mural", "ruin_yard", "ruin_yard", "red_tree" };
                float[,] at = { { 6, 2 }, { 9, 5 }, { 9, 5 }, { 25, 37 }, { 25, 30 }, { 25, 30 }, { 4, 7 }, { 5, 8 }, { 5, 2 }, { 25, 30 } };
                if (k >= 0) { State.Map = maps[k]; State.PosX = at[k, 0]; State.PosY = at[k, 1]; }
            }
            if (int.TryParse(DebugAutomation.Arg("-cdTower"), out int tf)) // 캡처용: 탑 그 층에서 새 판을 시작한 상태로
            {
                Tower.Begin(State, DebugAutomation.Seed ?? 7);
                if (tf > Tower.TopFloor) State.Flags.Add(Tower.Part2Flag); // 11층~은 안개가 열린 상태로
                if (tf > 1) Tower.PlanFloor(State, Mathf.Clamp(tf, 1, Tower.Part2Top));
                State.Map = State.Run.Layout; State.PosX = State.PosY = -1f;
                if (DebugAutomation.Flag("-cdKit")) { State.Run.KitArts = Tower.KitArts; State.Run.CardPicks += Tower.KitCards; } // 캡처용: 11층 채비
            }
            if (DebugAutomation.Flag("-cdGiveItems")) // 캡처용: 소모품·장비를 하나씩(16절 화면 확인)
            {
                foreach (var c in Items.Consumables) State.GrantItem(c.Id, c.Id == "use_salve" ? 3 : 1);
                foreach (var e in Items.Equips) if (State.OwnedEquip(e.Id) == 0) State.GrantEquip(e.Id);
                State.Hp = 28;
            }
            if (int.TryParse(DebugAutomation.Arg("-cdSilver"), out int silver)) State.Silver = silver; // 캡처용: 은화
            if (DebugAutomation.Arg("-cdFlags") is string dfl) foreach (var df in dfl.Split(',')) State.Flags.Add(df.Trim()); // 캡처용: 깃발 더하기
            if (int.TryParse(DebugAutomation.Arg("-cdTwStage"), out int tws)) { if (tws >= 6) TowerStory2.DebugStage(State, tws); else TowerStory.DebugStage(State, tws); } // 캡처용: 탑 출근판 단계(6~10 = 2부)
            if (DebugAutomation.Arg("-cdMapAt") is string ma && ma.Split(':') is var mp && mp.Length == 3 && float.TryParse(mp[1], out float mx) && float.TryParse(mp[2], out float my))
            { State.Map = mp[0]; State.PosX = mx; State.PosY = my; } // 캡처용: 지도:x:y에서 시작
            if (DebugAutomation.Arg("-cdForge") is string fg) foreach (var kv in fg.Split(',')) { var p = kv.Split(':'); if (p.Length == 2 && int.TryParse(p[1], out int lv)) State.Forged[p[0]] = lv; } // 캡처용: 무기:단계
            if (DebugAutomation.Arg("-cdEquip") is string eqs) foreach (var id in eqs.Split(',')) State.Equip(id); // 캡처용: 끼고 시작
            EnsureEventSystem();
            var cam = Camera.main;
            if (cam != null)
            {
                // 화면 카메라는 검은 바탕만. 월드는 WorldView 카메라가 렌더 텍스처에 그린다.
                cam.cullingMask = 0;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }
            AudioManager.Create();
            World = WorldView.Create();
            Ui = BattleUi.Create(World.Texture);
            Director = gameObject.AddComponent<BattleDirector>();
            Ui.RetryRequested += OnRetry;
            BattleDirector.OnPhase += OnBattlePhase;
            // 전투 튜토리얼(필드에서 들어온 싸움만): 무엇을 언제 띄울지는 Ch1.Tips, 글은 ch1.json(없으면 임시 글)
            BattleDirector.TipSource = (m, moment) =>
            {
                if (TestBattle || (!_fromField && !DebugAutomation.Flag("-cdTips"))) return null;
                var pages = new System.Collections.Generic.List<BattleUi.TipPage>();
                var tips = State.Run != null && TowerStory.Active(State) ? TowerStory.BattleTips(State, _tutEnc, moment, m.Turn) : Ch1.BattleTips(_enc.Id, moment, m.Turn, State);
                foreach (var id in StoryDb.Expand(tips))
                {
                    var l = StoryDb.Get(id);
                    if (l != null && l.t != null && l.t.Length > 0) pages.Add(new BattleUi.TipPage { Who = l.who, Lines = l.t, Target = Ch1.TipTarget(id), Do = Ch1.TipDo(id) });
                }
                // 2장: 처음 만난 적 소개 + 버릇, 룬·투석·우두머리 안내(Ch2.BattleTips, 글은 ch2.json)
                var alive = new System.Collections.Generic.List<string>();
                foreach (var f in m.Foes) if (f.Hp > 0) alive.Add(f.Def.Id);
                foreach (var id in Ch2.BattleTips(moment, m.Turn, alive, State))
                {
                    var l = StoryDb.Get(id);
                    if (l != null && l.t != null && l.t.Length > 0) pages.Add(new BattleUi.TipPage { Who = l.who, Lines = l.t, Target = Ch2.TipTarget(id) });
                }
                // 3장: 사슬 걸기 · 문지기 석상(시험 세 번) · 흘려받기(Ch3.BattleTips, 글은 ch3.json)
                int passed = 0; foreach (var f in m.Foes) passed += f.Passed;
                foreach (var id in Ch3.BattleTips(moment, m.Turn, alive, m.Hand, passed, State))
                {
                    var l = StoryDb.Get(id);
                    if (l != null && l.t != null && l.t.Length > 0) pages.Add(new BattleUi.TipPage { Who = l.who, Lines = l.t, Target = Ch3.TipTarget(id) });
                }
                // 탑 2부: 문지기 석상(체력제) · 사슬 걸기 · 흘려받기(TowerStory2.BattleTips, 글은 ch3·tower2.json)
                foreach (var id in TowerStory2.BattleTips(moment, m.Turn, alive, m.Hand, State))
                {
                    var l = StoryDb.Get(id);
                    if (l != null && l.t != null && l.t.Length > 0) pages.Add(new BattleUi.TipPage { Who = l.who, Lines = l.t, Target = id.StartsWith("tut_tw_statue_") ? "enemy" : Ch3.TipTarget(id) });
                }
                return pages;
            };
            DebugAutomation.Init(this);
            DevTools.Create(); // F10 · ` : 개발자 도구(12-09)
        }

        void Start()
        {
            // 정식 흐름은 필드에서 시작. 전투만 바로 보는 것은 -cdBattle(또는 전투용 자동화 인자 -cdAuto / -cdShotAt).
            bool battleOnly = DebugAutomation.Flag("-cdBattle") || DebugAutomation.Flag("-cdAuto") || DebugAutomation.Arg("-cdShotAt") != null;
            if (DebugAutomation.Flag("-cdFieldTop")) EnterField(true);
            else if (battleOnly && !DebugAutomation.Flag("-cdField")) StartBattle();
            else if (WantTitle) ShowTitleScreen();
            else { EnterField(false); OpeningOrAreaName(); }
            if (DebugAutomation.Flag("-cdCh1Run")) StartCoroutine(Ch1Run());
        }

        /// <summary>전투가 끝나는 순간(결과 패널이 뜨기 전): 필드에서 온 전투면 보상·손실을 진행 상태에 반영하고 패널 문구를 정한다.</summary>
        void OnBattlePhase(Phase p)
        {
            if (!_fromField || Model == null) return;
            if (TestBattle) // 카드 시험장: 보상·벌칙·저장 없음
            {
                if (p != Phase.Victory && p != Phase.Defeat) return;
                Ui.ResultNote = p == Phase.Victory ? $"시험 끝 — {Model.Turn}턴 · 남은 HP {Model.HeroHp}/{Model.HeroMaxHp} · 보상·벌칙 없음"
                                                   : $"시험 끝 — {Model.Turn}턴 버팀 · 보상·벌칙 없음";
                Ui.RetryLabel = "시험장으로";
                if (DebugAutomation.Flag("-cdAutoReturn")) StartCoroutine(AutoReturn());
                return;
            }
            if (State.Run != null && (p == Phase.Victory || p == Phase.Defeat)) // 탑(Docs/GDD_TOWER.md): 은화 없음(유실물은 2단계), 쓰러지면 귀환석
            {
                _towerDied = p == Phase.Defeat;
                if (p == Phase.Victory) State.Hp = Mathf.Clamp(Model.HeroHp, 1, State.MaxHp);
                Ui.ResultNote = p == Phase.Victory ? "승리 — 아티팩트를 고를 수 있다" : "귀환석이 빛난다… 마을로 돌아간다";
                Ui.RetryLabel = p == Phase.Victory ? "계속" : "귀환";
                _returnToast = null; _returnTalk = null; _returnKind = BannerKind.Plain;
                if (DebugAutomation.Flag("-cdAutoReturn")) StartCoroutine(AutoReturn());
                return;
            }
            if (p == Phase.Victory)
            {
                var r = State.Win(_enc.Foes, Model.HeroHp, FieldRng, _foeFlag, _enc.Sight > 0);
                Ch2Win(_enc.Id, ref r);
                Ch3Win(_enc.Id, ref r);
                Ui.ResultNote = _enc.Id == "ch3_boss_statue" ? StoryDb.Text("ch3_trial_done", "시험을 모두 넘었다")
                              : r.BlankCards > 0 ? $"은화 +{r.Silver}닢 · 빈 패 1장을 주웠다" : $"은화 +{r.Silver}닢";
                _returnToast = r.QuestJustDone ? StoryDb.Text("ch1_note_done", "의뢰 달성: 길드에 보고하자")
                             : r.BlankCards > 0 ? StoryDb.Text("ch1_note_kill", "", State.Quest.Count) : $"은화 +{r.Silver}닢";
                _returnTalk = r.BlankCards > 0 ? Ch1.BlankLine(State.BlankCards) : null; // 빈 패를 주운 뒤의 혼잣말
                _returnKind = r.QuestJustDone ? BannerKind.Done : r.BlankCards > 0 ? BannerKind.Progress : BannerKind.Reward;
            }
            else if (p == Phase.Defeat)
            {
                int lost = State.Lose();
                _returnTalk = null;
                _returnKind = BannerKind.Plain;
                Ui.ResultNote = "오늘은 퇴근... 내일 다시 출근.";
                _returnToast = lost > 0 ? $"은화 {lost}닢을 잃었다…" : "쓰러졌다… 시작 지점에서 다시";
            }
            if (p == Phase.Victory || p == Phase.Defeat) Save();
            // 캡처용: 결과 패널의 [돌아가기]를 누른 것처럼(자동 입력이 없어 못 보던 "전투 → 필드 복귀" 확인)
            if ((p == Phase.Victory || p == Phase.Defeat) && DebugAutomation.Flag("-cdAutoReturn")) StartCoroutine(AutoReturn());
        }

        System.Collections.IEnumerator AutoReturn()
        {
            yield return new WaitForSeconds(4f);
            if (_fromField) OnRetry();
        }

        bool InField => Field != null && Field.gameObject.activeSelf;

        /// <summary>타이틀부터 시작하는가: 보통 실행은 그렇고, 캡처·자동 검증·필드 바로 보기(-cdField…)는 -cdTitle이 있을 때만.</summary>
        static bool WantTitle
        {
            get
            {
                if (DebugAutomation.Flag("-cdTitle")) return true;
                return DebugAutomation.Arg("-cdShot") == null && DebugAutomation.Arg("-cdSeq") == null && !DebugAutomation.Flag("-cdCh1Run")
                    && !DebugAutomation.Flag("-cdField") && DebugAutomation.Arg("-cdFieldMap") == null;
            }
        }

        void DropFields()
        {
            if (_isoField != null) Destroy(_isoField.gameObject);
            if (_topField != null) Destroy(_topField.gameObject);
            _isoField = _topField = null; Field = null;
        }

        /// <summary>타이틀 화면(UI_SPEC 11-5): 모른힐을 배경으로 띄우고 메뉴를 연다. 진행 상태는 건드리지 않는다.</summary>
        public void ShowTitleScreen()
        {
            DropFields();
            IsoField.ForcedMap = "mornhill";
            EnterField(false);
            IsoField.ForcedMap = null;
            Field.ShowTitle();
        }

        /// <summary>일시정지의 "타이틀로": 저장하고 타이틀로.</summary>
        public void GoToTitle() { Save(); ShowTitleScreen(); }

        /// <summary>타이틀의 "이어 하기": 저장된 지도·자리에서.</summary>
        public void ResumeGame()
        {
            DropFields();
            EnterField(false);
            OpeningOrAreaName();
        }

        /// <summary>타이틀의 "새로 시작": 저장을 지우고 처음(꿈 → 집)부터.</summary>
        public void StartNewGame()
        {
            SaveSystem.Delete();
            State = new GameState();
            TowerStory.Begin(State); // 새 게임 = 탑 출근판 1장
            DropFields();
            EnterField(false);
            OpeningOrAreaName();
        }

        /// <summary>새 게임(집에서 시작, 아직 꿈을 안 봄)이면 첫 장면, 아니면 지역 이름만. 캡처·자동 검증 중에는 -cdOpening이 있을 때만 튼다.</summary>
        void OpeningOrAreaName()
        {
            bool auto = DebugAutomation.Arg("-cdShot") != null || DebugAutomation.Arg("-cdSeq") != null || DebugAutomation.Flag("-cdCh1Run");
            if (DebugAutomation.Flag("-cdTitle")) auto = false; // 타이틀부터 보는 실행은 실제 흐름 그대로
            if (Field.MapName == "riet_home" && !State.Has(Ch1.DreamSeen) && (!auto || DebugAutomation.Flag("-cdOpening"))) Field.PlayOpening();
            else Field.ShowAreaName();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (TestBattle && !InField && kb.escapeKey.wasPressedThisFrame) { EndTestBattle(); return; } // 시험 전투 그만두기
            if (kb.f2Key.wasPressedThisFrame) EnterField(false);
            else if (kb.f3Key.wasPressedThisFrame) EnterField(true);
            else if (kb.f9Key.wasPressedThisFrame && InField) NewGame();
            else if (kb.f1Key.wasPressedThisFrame && InField) { _fromField = false; Field.Show(false); Ui.SetVisible(true); Ui.ResultNote = null; Ui.RetryLabel = null; StartBattle(); }
        }

        /// <summary>결과 화면의 다시하기(R): 필드에서 시작한 전투면 필드로 돌아가고, 아니면 전투를 다시.</summary>
        void OnRetry()
        {
            if (!_fromField) { StartBattle(); return; }
            if (TestBattle) { EndTestBattle(); return; }
            bool won = Model != null && Model.Phase == Phase.Victory;
            _fromField = false;
            Director.Halt();
            Ui.SetVisible(false);
            Ui.ResultNote = null; Ui.RetryLabel = null;
            if (!won && _towerDied)
            {
                _towerDied = false;
                IsoField.TowerDefeat(State); // 귀환석: 마을 탑 입구로, 기록 창은 다음 필드가 띄운다
                Travel(Tower.Entrance, Tower.EntranceX, Tower.EntranceY);
                return;
            }
            if (!won)
            {
                // 패배: "오늘은 퇴근" — 모른힐 길드 앞으로 돌아오고 모아가 한마디(대본 7절). 은화 손실은 이미 반영됨.
                Travel("mornhill", -1f, -1f);
                if (!string.IsNullOrEmpty(_returnToast)) Field.Notify(_returnToast);
                Field.Say("ch1_defeat_return_1", "모아");
                return;
            }
            Field.ReturnFromBattle(won, _returnToast, won ? _returnTalk : null, _returnKind);
        }

        /// <summary>
        /// 자동 검증(-cdCh1Run, 함께 -cdAuto -cdEnemyHp 1): 1장을 처음부터 끝까지 사건만 이어서 돌린다
        /// (수락 → 모아 → 도윈 → 숲 → 고블린 3번 → 마을 → 보고 → 장 끝). 걷기·클릭은 건너뛴다. 끝나면 저장 폴더에 ch1run.txt.
        /// </summary>
        System.Collections.IEnumerator Ch1Run()
        {
            var log = new System.Text.StringBuilder();
            System.Action<string> step = s => { log.AppendLine($"{Time.realtimeSinceStartup:0.0}s {s} | 의뢰 {State.Quest.Stage} {State.Quest.Count}/{State.Quest.Goal} · 은화 {State.Silver} · 빈 패 {State.BlankCards} · HP {State.Hp} · 지도 {State.Map}"); Debug.Log("[Ch1Run] " + s); };
            System.Func<bool> idle = () => InField && !Field.Busy;
            yield return new WaitForSeconds(1.5f);
            step("시작(집: 가구 " + State.Home.Items.Count + ")");
            if (State.Map != "mornhill") { Travel("mornhill", 24f, 12f); yield return new WaitForSeconds(1f); }
            step("마을로 나옴");
            Travel("guild_hall", 9f, 5f); yield return new WaitForSeconds(1f); step("길드 홀"); // 모아·게시판은 홀 안(11-27)
            Field.DebugTalk("moa"); yield return new WaitUntil(idle); step("모아 첫 대화");
            Field.DebugAccept(); yield return new WaitForSeconds(0.5f); step("의뢰 수락");
            Field.DebugTalk("moa"); yield return new WaitUntil(idle); step("모아 도장");
            Travel("mornhill", 24f, 12f); yield return new WaitForSeconds(1f);
            Field.DebugTalk("dowin"); yield return new WaitUntil(idle); step("도윈 → 숲 문 (" + Ch1.DowinAtGate(State) + ")");
            Field.DebugTalk("torben"); yield return new WaitUntil(idle); step("토르벤 곁가지(" + State.Has(Ch1.TorbenOn) + ")");
            Field.DebugTalk("mina"); yield return new WaitUntil(idle); step("미나 곁가지(" + State.Has(Ch1.MinaOn) + ")");
            Travel("start_forest", 15f, 64f); yield return new WaitForSeconds(1f); step("숲 도착");
            int picked = Field.DebugPickAll(); yield return new WaitForSeconds(0.5f); yield return new WaitUntil(idle);
            step("줍기 " + picked + "곳(버섯 " + Ch1.MinaCount(State) + ", 연장 상자 " + State.Has(Ch1.TorbenGot) + ")");
            for (int i = 1; i <= 3; i++)
            {
                StartBattleFromField(Encounters.Get("ch1_sight_" + i), "ch1run:foe:" + i);
                yield return new WaitUntil(() => Model != null && Model.IsOver);
                step($"전투 {i} 끝({Model.Phase}, {Model.Turn}턴)");
                yield return new WaitForSeconds(4f);
                if (_fromField) OnRetry();
                yield return new WaitForSeconds(0.5f);
                yield return new WaitUntil(idle);
                step($"필드 복귀 {i}");
            }
            Travel("mornhill", 24f, 12f); yield return new WaitForSeconds(1f); step("마을 도착");
            Field.DebugTalk("torben"); yield return new WaitForSeconds(0.5f); yield return new WaitUntil(idle); step("토르벤 보상(선반 " + State.Home.Stock("home_shelf") + ")");
            Field.DebugTalk("mina"); yield return new WaitForSeconds(0.5f); yield return new WaitUntil(idle); step("미나 보상(깔개 " + State.Home.Stock("home_rug") + ", 응급약 " + State.OwnedCount("potion") + ")");
            Field.DebugTalk("stall"); yield return new WaitForSeconds(0.5f); yield return new WaitUntil(() => Field.ShopOpen);
            bool bought = Field.DebugShopBuy(7); Field.DebugShopClose(); yield return new WaitUntil(idle);
            step("노점에서 화분 사기(" + bought + ", 화분 " + State.Home.Stock("home_plant") + ")");
            Travel("guild_hall", 9f, 5f); yield return new WaitForSeconds(1f);
            Field.DebugTalk("moa"); yield return new WaitForSeconds(1f); yield return new WaitUntil(idle); step("보고 · 장 끝(" + State.Has(Ch1.Ended) + ")");
            Field.DebugTalk("moa"); yield return new WaitUntil(idle); step("보고 뒤 모아");
            bool placed = State.Home.Place("home_shelf", 3, 0, false) & State.Home.Place("home_rug", 3, 3, false) & State.Home.Place("home_plant", 7, 0, false);
            Travel("riet_home", Home.DoorX, Home.DoorY); yield return new WaitForSeconds(1f);
            Save();
            step("집에 돌아와 가구 놓기(" + placed + ", 놓인 가구 " + State.Home.Items.Count + ")");
            string dir = DebugAutomation.Arg("-cdSaveDir") ?? Application.persistentDataPath;
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "ch1run.txt"), log.ToString());
        }

        /// <summary>자동 저장(전투 후·상자·의뢰 변화). 필드에 있으면 지금 위치도 함께.</summary>
        public void Save()
        {
            if (Field != null && Field.TitleOpen) return; // 타이틀 배경 필드는 진행 상태가 아니다
            if (Field != null && Field.gameObject.activeSelf) Field.WritePosition(State);
            SaveSystem.Save(State);
        }

        /// <summary>F9(시험용, 타이틀 화면이 생기기 전까지): 저장을 지우고 처음부터.</summary>
        void NewGame() => StartNewGame();

        void OnApplicationQuit() { if (InField) Save(); }

        /// <summary>다른 지도로 이동: 진행 상태의 지도·위치를 바꾸고 필드를 새로 만든다.</summary>
        /// <summary>2장 싸움의 결과(06 5절): 흔적·회랑 앞 = 빈 패 1장, 녹슨 이빨 = 큰 빈 패, 곁가지 싸움 = 할 일 끝.</summary>
        void Ch2Win(string id, ref BattleReward r)
        {
            switch (id)
            {
                case "ch2_fight_trace1": case "ch2_fight_trace2": case "ch2_fight_colonnade":
                    if (State.Flags.Add("blank:" + id)) { State.BlankCards++; r.BlankCards = 1; }
                    break;
                case "ch2_boss_rusttooth": Ch2.BeatBoss(State); r.BlankCards = 1; break;
                case "ch2_fight_vine": Ch2.MeetSide(State, Ch2.Vine); break;
                case "ch2_fight_cellar": Ch2.MeetSide(State, Ch2.Cellar); break;
                case "ch2_fight_stander": Ch2.MeetSide(State, Ch2.Guruk); break;
            }
        }

        /// <summary>3장 싸움의 결과(07 5절): 뿌리 길·붉은 나무 앞·솜털이 = 빈 패 1장, 석상 = 없음(흘려받기는 필드 장면에서), 솜털이 = 할 일 끝.</summary>
        void Ch3Win(string id, ref BattleReward r)
        {
            switch (id)
            {
                case "ch3_fight_path": case "ch3_fight_roots": case "ch3_fight_sheep":
                    if (State.Flags.Add("blank:" + id)) { State.BlankCards++; r.BlankCards = 1; }
                    if (id == "ch3_fight_sheep") Ch3.MeetSide(State, Ch3.Sheep);
                    break;
            }
        }

        public void Travel(string map, float x, float y)
        {
            State.Map = map; State.PosX = x; State.PosY = y;
            bool top = Field != null && Field.TopDown;
            if (_isoField != null) Destroy(_isoField.gameObject);
            if (_topField != null) Destroy(_topField.gameObject);
            _isoField = _topField = null; Field = null;
            EnterField(top);
            Field.ShowAreaName();
            SaveSystem.Save(State);
        }

        public void EnterField(bool topDown = false)
        {
            _fromField = false;
            Director.Halt();
            Ui.SetVisible(false);
            if (Field != null) Field.Show(false);
            if (topDown) { if (_topField == null) _topField = IsoField.Create(true); Field = _topField; }
            else { if (_isoField == null) _isoField = IsoField.Create(false); Field = _isoField; }
            Field.Show(true);
        }

        /// <summary>필드에서 적과 닿음 → 전투 씬으로. HP·덱을 이어 간다. foeFlag = 이기면 그 적이 다시 나오지 않게 남기는 기록.</summary>
        public void StartBattleFromField(EncounterDef enc = null, string foeFlag = null)
        {
            _fromField = true;
            _foeFlag = foeFlag;
            _enc = enc ?? Encounters.Lone;
            _tutEnc = State.Run != null && TowerStory.Active(State) ? TowerStory.TutorialFight(State, _enc.Foes.Length) : null; // 탑: 04 전투 안내를 첫 싸움·첫 무리 싸움에
            Field.Show(false);
            Ui.SetVisible(true);
            Ui.ResultNote = null;
            Ui.RetryLabel = "돌아가기";
            int seed = DebugAutomation.Seed ?? System.Environment.TickCount;
            BattleModel.Honed = State.Run != null ? new System.Collections.Generic.HashSet<string>(State.Run.Honed) : new System.Collections.Generic.HashSet<string>(); // 쉼터에서 벼린 패(12-08)
            Model = new BattleModel(seed, null, State.Run != null ? Tower.Deck(State) : State.Deck, State.Hp, _enc.Foes); // 탑: 마을 덱 + 이 판 카드
            State.StartBattle(Model); // 장비 보정 · 대기 중인 "다음 싸움" 효과(도시락·숫돌)
            DebugAutomation.ApplyModel(Model);
            World.SetBackground(_enc.Bg);
            Director.Run(Model, World, Ui);
        }

        /// <summary>카드 시험장 전투 중인가: 보상·벌칙·저장·튜토리얼 없음, 전투 가방을 써도 안 줄어든다.</summary>
        public bool TestBattle { get; private set; }

        /// <summary>카드 시험장(사용자 11-30): 고른 덱 · 상대 · 장비로 싸운다. HP는 가득, 끝나거나 Esc면 시험장 창으로(제자리).</summary>
        public void StartTestBattle(System.Collections.Generic.List<string> deck, EncounterDef enc, HeroGear gear)
        {
            TestBattle = true;
            _fromField = true;
            _foeFlag = null; _towerDied = false;
            _enc = enc ?? Encounters.Lone;
            Field.Show(false);
            Ui.SetVisible(true);
            Ui.ResultNote = null;
            Ui.RetryLabel = "시험장으로";
            Ui.SetTestBadge(true);
            int seed = DebugAutomation.Seed ?? System.Environment.TickCount;
            BattleModel.Honed = new System.Collections.Generic.HashSet<string>();
            Model = new BattleModel(seed, null, deck, 0, _enc.Foes);
            Model.ApplyGear(gear);
            Model.HeroHp = Model.HeroMaxHp;
            DebugAutomation.ApplyModel(Model);
            World.SetBackground(_enc.Bg);
            Director.Run(Model, World, Ui);
        }

        void EndTestBattle()
        {
            TestBattle = false;
            _fromField = false;
            Director.Halt();
            Ui.SetTestBadge(false);
            Ui.SetVisible(false);
            Ui.ResultNote = null; Ui.RetryLabel = null;
            Field.Show(true);
            Field.OpenArena();
        }

        public void StartBattle()
        {
            int seed = DebugAutomation.Seed ?? System.Environment.TickCount;
            _enc = Encounters.Get(DebugAutomation.Arg("-cdEncounter")) ?? Encounters.Lone;
            if (DebugAutomation.Arg("-cdEncounter") is string ea && ea.StartsWith("elite_")) _enc = Tower.Elite(Encounters.Lone, null, ea.Substring(6)); // 캡처용: 강적 특성 고정
            Model = new BattleModel(seed, null, null, 0, _enc.Foes);
            DebugAutomation.ApplyModel(Model);
            World.SetBackground(_enc.Bg);
            Director.Run(Model, World, Ui);
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>().pixelDragThreshold = 8; // UI 4px(UI_SPEC 5-5)
            var m = go.AddComponent<InputSystemUIInputModule>(); // 구식 StandaloneInputModule 금지
            m.AssignDefaultActions();
        }
    }
}
