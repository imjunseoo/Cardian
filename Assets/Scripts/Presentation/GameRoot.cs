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

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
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
            DebugAutomation.Init(this);
        }

        void Start()
        {
            if (DebugAutomation.Flag("-cdFieldTop")) EnterField(true);
            else if (DebugAutomation.Flag("-cdField")) EnterField(false);
            else StartBattle();
        }

        bool InField => Field != null && Field.gameObject.activeSelf;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f2Key.wasPressedThisFrame) EnterField(false);
            else if (kb.f3Key.wasPressedThisFrame) EnterField(true);
            else if (kb.f1Key.wasPressedThisFrame && InField) { _fromField = false; Field.Show(false); Ui.SetVisible(true); StartBattle(); }
        }

        /// <summary>결과 화면의 다시하기(R): 필드에서 시작한 전투면 필드로 돌아가고, 아니면 전투를 다시.</summary>
        void OnRetry()
        {
            if (!_fromField) { StartBattle(); return; }
            bool won = Model != null && Model.Phase == Phase.Victory;
            _fromField = false;
            Director.Halt();
            Ui.SetVisible(false);
            Field.ReturnFromBattle(won);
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

        /// <summary>필드에서 적과 닿음 → 전투 씬으로.</summary>
        public void StartBattleFromField()
        {
            _fromField = true;
            Field.Show(false);
            Ui.SetVisible(true);
            StartBattle();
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
