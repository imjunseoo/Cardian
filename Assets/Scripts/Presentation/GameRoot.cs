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
        string _foeFlag, _returnToast, _returnTalk;
        BannerKind _returnKind;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            State = SaveSystem.Load() ?? new GameState(); // 저장이 있으면 이어 하기(타이틀 화면이 생기면 거기서 고름)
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
            DebugAutomation.Init(this);
        }

        void Start()
        {
            // 정식 흐름은 필드에서 시작. 전투만 바로 보는 것은 -cdBattle(또는 전투용 자동화 인자 -cdAuto / -cdShotAt).
            bool battleOnly = DebugAutomation.Flag("-cdBattle") || DebugAutomation.Flag("-cdAuto") || DebugAutomation.Arg("-cdShotAt") != null;
            if (DebugAutomation.Flag("-cdFieldTop")) EnterField(true);
            else if (battleOnly && !DebugAutomation.Flag("-cdField")) StartBattle();
            else { EnterField(false); Field.ShowAreaName(); }
        }

        /// <summary>전투가 끝나는 순간(결과 패널이 뜨기 전): 필드에서 온 전투면 보상·손실을 진행 상태에 반영하고 패널 문구를 정한다.</summary>
        void OnBattlePhase(Phase p)
        {
            if (!_fromField || Model == null) return;
            if (p == Phase.Victory)
            {
                var r = State.Win(Model.Enemy, Model.HeroHp, FieldRng, _foeFlag);
                Ui.ResultNote = r.BlankCards > 0 ? $"은화 +{r.Silver}닢 · 빈 패 1장을 주웠다" : $"은화 +{r.Silver}닢";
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

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f2Key.wasPressedThisFrame) EnterField(false);
            else if (kb.f3Key.wasPressedThisFrame) EnterField(true);
            else if (kb.f9Key.wasPressedThisFrame && InField) NewGame();
            else if (kb.f1Key.wasPressedThisFrame && InField) { _fromField = false; Field.Show(false); Ui.SetVisible(true); Ui.ResultNote = null; Ui.RetryLabel = null; StartBattle(); }
        }

        /// <summary>결과 화면의 다시하기(R): 필드에서 시작한 전투면 필드로 돌아가고, 아니면 전투를 다시.</summary>
        void OnRetry()
        {
            if (!_fromField) { StartBattle(); return; }
            bool won = Model != null && Model.Phase == Phase.Victory;
            _fromField = false;
            Director.Halt();
            Ui.SetVisible(false);
            Ui.ResultNote = null; Ui.RetryLabel = null;
            Field.ReturnFromBattle(won, _returnToast, won ? _returnTalk : null, _returnKind);
        }

        /// <summary>자동 저장(전투 후·상자·의뢰 변화). 필드에 있으면 지금 위치도 함께.</summary>
        public void Save()
        {
            if (Field != null && Field.gameObject.activeSelf) Field.WritePosition(State);
            SaveSystem.Save(State);
        }

        /// <summary>F9(시험용, 타이틀 화면이 생기기 전까지): 저장을 지우고 처음부터.</summary>
        void NewGame()
        {
            SaveSystem.Delete();
            State = new GameState();
            if (_isoField != null) Destroy(_isoField.gameObject);
            if (_topField != null) Destroy(_topField.gameObject);
            _isoField = _topField = null; Field = null;
            EnterField(false);
        }

        void OnApplicationQuit() { if (InField) Save(); }

        /// <summary>다른 지도로 이동: 진행 상태의 지도·위치를 바꾸고 필드를 새로 만든다.</summary>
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
        public void StartBattleFromField(EnemyDef enemy = null, string foeFlag = null)
        {
            _fromField = true;
            _foeFlag = foeFlag;
            Field.Show(false);
            Ui.SetVisible(true);
            Ui.ResultNote = null;
            Ui.RetryLabel = "돌아가기";
            int seed = DebugAutomation.Seed ?? System.Environment.TickCount;
            Model = new BattleModel(seed, enemy ?? Enemies.MossGoblin, State.Deck, State.Hp);
            DebugAutomation.ApplyModel(Model);
            Director.Run(Model, World, Ui);
        }

        public void StartBattle()
        {
            int seed = DebugAutomation.Seed ?? System.Environment.TickCount;
            Model = new BattleModel(seed, Enemies.MossGoblin);
            DebugAutomation.ApplyModel(Model);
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
