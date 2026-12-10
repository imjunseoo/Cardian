using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 필드 시험판(GDD_FIELD 2절 — 정식 구현 아님). 같은 지도를 두 시점으로 그려 비교한다.
    /// · 아이소메트릭(B안, F2): 마름모 타일 32×16. 격자 (gx, gy) → 화면 px  x = (gx − gy)·16,  y(아래로) = (gx + gy)·8.
    /// · 탑다운(A안, F3): 정사각 타일 16×16. x = gx·16,  y(아래로) = gy·16. 높은 칸은 위로 올려 그리고 앞면 절벽을 붙인다.
    /// 공통: 높이 반 칸 = 8px, 우클릭 이동(길찾기)·좌클릭 상호작용, 앞뒤 가림, 적과 닿으면 전투.
    /// 그림: `iso_*`/`top_*` 스프라이트, `heroine_field`/`heroine_top` 애니가 있으면 그것, 없으면 코드가 만든 임시 도트.
    /// </summary>
    public sealed partial class IsoField : MonoBehaviour
    {
        // 줌: 화면 px ÷ 월드 px. 6 = 전투와 같은 크기(320×180만 보임), 3 = 기본(640×360), 2 = 가장 넓게(960×540). 마우스 휠로 바꾼다.
        static readonly int[] ZoomLevels = { 6, 4, 3, 2 };
        int _zoom = 3;
        int ViewW => 1920 / _zoom;
        int ViewH => 1080 / _zoom;
        RawImage _view;
        GameState State => GameRoot.Instance.State;
        FieldHud _hud;
        DeckInventory _deck;
        const float PPU = Placeholder.PPU;
        bool _top; // true = 탑다운(A안), false = 아이소메트릭(B안)
        public bool TopDown => _top;

        // '.' 풀  ',' 꽃 핀 풀  '=' 돌길  '~' 물  'B' 다리  '/' 계단(반 칸)  '#' 돌 단(1칸)  '%' 계단(1.5칸)  '2' 높은 단(2칸)
        // 'T' 나무  'R' 붉은 나무  'P' 유적 기둥  'C' 상자  'S' 시작  'G' 이끼 고블린  ' ' 없음(섬 바깥)
        static readonly string[] Rows =
        {
            "TTTTTTTTTTTTTTTTTTT ",
            "T..,....~~...P....R ",
            "T.S.....~~........, ",
            "T...==..~~..,..P... ",
            "T...=====BB=====... ",
            "T,..==..~~.....=... ",
            "T...==..~~..C..=.,. ",
            "T.P.==.~~~.....=... ",
            "T...==.~~...G..=... ",
            "T...==.~~......=... ",
            "T...==.~~...#####.. ",
            "T,..==.~~../#%2##.. ",
            "T...==.~~...##22#C. ",
            "T...==.~~...#####.. ",
            "T..G==..~~......... ",
            "                    ",
        };

        int _w, _h;
        char[,] _t;
        Camera _cam;
        RenderTexture _rt;
        Canvas _canvas;
        CanvasScaler _scaler;
        Transform _world;
        readonly List<SpriteRenderer> _water = new List<SpriteRenderer>();
        Sprite _waterA, _waterB;

        // 주인공
        Transform _hero;
        SpriteRenderer _heroSr, _heroShadow;
        SpriteAnimator _heroAnim;
        bool _fieldArt, _topArt, _north, _west, _sideways;
        string _dir8 = "se"; // 보는 방향 8가지: n ne e se s sw w nw

        // 좌클릭 상호작용 대상(상자·기둥·붉은 나무)
        // Kind: 지형 글자 C 상자 · P 유적 기둥 · R 붉은 나무, 지도 JSON n NPC · l 조사 지점 · b 의뢰 게시판
        // 그 밖: h 집 가구(침대 = 쉬기) · k 곁가지 의뢰로 줍는 것(버섯·연장 상자)
        sealed class Thing { public char Kind; public SpriteRenderer Sr, Mark; public bool Used; public string Id; public MapObject Data; }

        /// <summary>지도 JSON(Resources/Maps/&lt;이름&gt;.json, Tools/build_maps.py가 만든다)의 한 줄.</summary>
        [System.Serializable]
        public sealed class MapObject
        {
            public string kind, id, art, alt, to;
            /// <summary>나오는 때(비면 늘): ch1 · ch2 · bridge · colonnade · hut · day2 · side:sq2_x — 앞에 !를 붙이면 반대. 지도를 불러올 때 거른다.</summary>
            public string when;
            public int x, y, altX = -1, altY = -1, w = 1, d = 1;
            public float toX, toY;
            public bool gate, block = true, far;
        }
        /// <summary>floor·wall·roomW·roomH: 집 말고 다른 방(길드 홀 등, edge = "indoor")의 바닥·벽 그림과 방 크기(0이면 집 크기).</summary>
        [System.Serializable] sealed class MapFile { public string area, edge, floor, wall; public int roomW, roomH; public MapObject[] objects; }

        // 경계: 마을은 지형(절벽·울타리)으로, 숲은 안개로 막는다(지도 JSON의 edge = "fog").
        // 안개는 **못 가는 칸에만** 낀다(사용자 결정): 걸을 수 있는 곳이 끝나는 자리부터 바깥으로 갈수록 짙어진다.
        const int FogBlock = 8;                 // 가장자리에서 못 들어가는 칸 수 = 안개 띠 폭. Tools/build_maps.py 의 FOG_BLOCK과 같아야 한다
        const int FogSolid = 3;                 // 앞쪽 변에서 이 안쪽의 소품은 그리지 않는다(짙은 안개에 밑동만 가려져 떠 보임)
        const string FogRoad = "=dbBhS";        // 안개 속에서도 이어지는 길(출구로 간다)
        MapFile _map;
        bool _fog;
        /// <summary>집 안(지도 JSON의 edge = "indoor"): 바닥·벽·가구를 진행 상태의 Home대로 그리고, F로 꾸미기에 들어간다.</summary>
        bool _indoor;
        /// <summary>리에트의 집(가구·꾸미기). 다른 방은 _indoor만.</summary>
        bool _home;
        int RoomW => _map != null && _map.roomW > 0 ? _map.roomW : Home.W;
        int RoomH => _map != null && _map.roomH > 0 ? _map.roomH : Home.H;
        readonly List<SpriteRenderer> _floorTiles = new List<SpriteRenderer>();
        readonly List<KeyValuePair<SpriteRenderer, bool>> _wallTiles = new List<KeyValuePair<SpriteRenderer, bool>>(); // (벽 그림, 왼쪽 벽인가)
        readonly List<GameObject> _furnObjs = new List<GameObject>(), _ghostObjs = new List<GameObject>();
        readonly HashSet<int> _homeBlocked = new HashSet<int>();
        HomeDecor _decorUi;
        ShopPanel _shop;
        bool _decor;
        string _holdId, _ghostKey;
        int _holdRot;
        /// <summary>지도 바깥 색(짙은 안개와 같은 색이라 지도 끝이 보이지 않는다).</summary>
        static Color32 Sky => Palette.K('e');
        Color _void = (Color)Palette.K('e');                       // 지금 빈 하늘 색(탑 높은 층은 어둡게, 12-08)
        readonly List<SpriteRenderer> _fogs = new List<SpriteRenderer>(); // 지도 가장자리 안개(빈 하늘 색으로 그려 둠)

        /// <summary>빈 하늘과 가장자리 안개를 c 색으로(안개 그림은 하늘색 'e'로 그려져 있어 곱해서 맞춘다).</summary>
        void SetVoid(Color c)
        {
            _void = c;
            if (!_indoor) _cam.backgroundColor = c;
            Color e = Sky;
            var k = new Color(Mathf.Clamp01(c.r / e.r), Mathf.Clamp01(c.g / e.g), Mathf.Clamp01(c.b / e.b), 1f);
            foreach (var f in _fogs) if (f != null) f.color = k;
        }

        int EdgeDist(int gx, int gy) => Mathf.Min(Mathf.Min(gx, gy), Mathf.Min(_w - 1 - gx, _h - 1 - gy));
        /// <summary>안개 띠는 못 들어간다. 길은 예외(출구로 이어짐).</summary>
        bool FogWall(int gx, int gy) => _fog && EdgeDist(gx, gy) < FogBlock && FogRoad.IndexOf(At(gx, gy)) < 0;
        /// <summary>앞쪽 변(화면 아래·옆)인가. 앞쪽은 안개 기둥이 위로 갈수록 옅어진다.</summary>
        bool FogFront(int gx, int gy) => Mathf.Min(gx, gy) > Mathf.Min(_w - 1 - gx, _h - 1 - gy);
        /// <summary>앞쪽 변의 짙은 안개 칸에 선 것은 그리지 않는다(밑동만 가려지고 우듬지가 허공에 떠 보인다).</summary>
        bool FogHides(int gx, int gy) => _fog && !_top && EdgeDist(gx, gy) < FogSolid && FogFront(gx, gy);

        readonly HashSet<int> _blocked = new HashSet<int>();            // 사물·NPC가 서 있어 못 지나가는 칸
        readonly Dictionary<int, MapObject> _exits = new Dictionary<int, MapObject>();
        string _area;
        FieldDialogue _dlg;
        bool _dlgWas;
        Vector2 _lastSafe;
        FieldMenus _menus;
        /// <summary>타이틀이 떠 있는가(이 필드는 배경일 뿐이라 저장하지 않는다).</summary>
        public bool TitleOpen => _menus != null && _menus.TitleOpen;
        bool _titleMode;
        TestArenaPanel _arena;
        SmithPanel _smith;
        bool _cardBought;

        /// <summary>대장간 창(토르벤). tab 0 = 제작, 1 = 무기 강화.</summary>
        void OpenSmith(int tab = 0)
        {
            StopPath();
            _smith.Open(State, () => { RefreshHud(); GameRoot.Instance.Save(); }, tab);
        }

        /// <summary>미렐의 각인대(카드 가게): 출근마다 바뀌는 카드 5장.</summary>
        void OpenCardShop()
        {
            StopPath();
            _shop.Open("mirel", State, () => { _cardBought = true; RefreshHud(); GameRoot.Instance.Save(); },
                       "미렐: “오늘 새긴 패예요. 내일 아침엔 또 다른 걸 새겨 둘게요.”"); // 문구 = 스토리 세션
        }

        /// <summary>마을 3단계(사용자 11-30): 토르벤 = 대장간(이야기도 고를 수 있음), 미렐(각인대) = 카드 가게. 열었으면 true.</summary>
        bool VillageShop(Thing th)
        {
            if (_tower || _smith == null) return false;
            if (th.Id == "engraver" && TowerStory2.Stage(State) == 4 && State.Flags.Add("tw2_after_mirel")) { PlayThen(new List<string> { "ch3_tw_after_mirel" }, OpenCardShop); return true; } // 2장 끝 뒤 미렐 한마디(갑을 고침) → 각인대
            if (th.Id == "engraver") { TipOnce("tw_shop", OpenCardShop, new[] { "ch1_tw_mirel_1", "ch1_tw_mirel_2", "ch1_tw_mirel_3", "ch1_tw_mirel_4" }, "tut_tw_shop_1", "tut_tw_shop_2"); return true; } // 흐름표 31
            if (th.Id != "torben") return false;
            if (DebugAutomation.Flag("-cdTowerAuto")) { OpenSmith(); return true; }
            if (TwOn && !State.Has("tw1:tw_smith")) { TipOnce("tw_smith", () => OpenSmith(), new[] { "ch1_tw_torben_smith_1" }, "tut_tw_smith_1"); return true; } // 처음 대장간(흐름표 30)
            _menus.Ask("토르벤", "“물레만 돌리는 줄 알았나? 쇠도 좀 만지네.\n재료는 탑에서 들고 나온 걸로 하세.”", "대장간", "이야기만", () => OpenSmith(), () => TalkNpc(th)); // 문구 = 스토리 세션
            return true;
        }

        /// <summary>카드 시험장 창을 연다(일시정지 · 시험 전투가 끝난 뒤).</summary>
        public void OpenArena()
        {
            StopPath();
            _arena.Open(State);
        }

        bool Paused => DevTools.IsOpen || _busy || _decor || (_arena != null && _arena.IsOpen) || (_smith != null && _smith.IsOpen) || (_menus != null && _menus.AnyOpen) || (_dlg != null && _dlg.Active) || (_hud != null && (_hud.SheetOpen || _hud.CardOpen)) || (_deck != null && _deck.IsOpen) || (_shop != null && _shop.IsOpen);
        static float TalkAuto => float.TryParse(DebugAutomation.Arg("-cdTalkAuto"), out float v) ? v : DebugAutomation.Flag("-cdCh1Run") ? 0.3f : 0f; // 캡처용: 대사 자동 넘김(초)
        readonly Dictionary<int, Thing> _things = new Dictionary<int, Thing>();
        int _useAfterWalk = -1;
        Vector2 _pos, _start;
        float _z;
        bool _busy;

        // 마우스 클릭 이동: 칸 중심을 잇는 경로를 따라 걷는다
        readonly List<Vector2> _path = new List<Vector2>();
        Vector2 _segFrom;
        float _segT, _segDur, _repathAt;
        bool _run;
        SpriteRenderer _cursor, _goal;

        sealed class Foe
        {
            public Transform Tr; public SpriteRenderer Sr, Alert; public SpriteAnimator Anim;
            public Vector2 Pos, Home; public float Dir = 1f; public bool Chasing;
            /// <summary>제자리에 선 적(3장: 나무를 보고 선 것들 · 문지기 석상) — 순찰·추격 없이 장면이나 닿으면 싸움.</summary>
            public bool Still;
            public EncounterDef Enc = Encounters.Lone; public string Flag;
            /// <summary>무리의 나머지(대장 뒤를 따라다니는 그림만).</summary>
            public readonly List<SpriteRenderer> Mates = new List<SpriteRenderer>();
        }
        static readonly Vector2[] MateOffset = { new Vector2(-0.75f, 0.45f), new Vector2(0.5f, -0.8f) };
        readonly List<Foe> _foes = new List<Foe>();
        Foe _fighting;

        /// <summary>캡처용(-cdHomeDemo): 가구·모양을 모두 가진 꾸민 방. "wood"·"stone"을 주면 그 벽·바닥으로.</summary>
        static void HomeDemo(GameState s, string style)
        {
            var h = s.Home;
            foreach (var f in Furniture.All) if (h.OwnedCount(f.Id) == 0) h.Grant(f.Id);
            h.Grant("home_chair"); h.Grant("home_plant");
            foreach (var st in Furniture.Styles) h.Styles.Add(st.Id);
            if (style == "wood") { h.SetStyle("wall_wood"); h.SetStyle("floor_dark"); }
            else if (style == "stone") { h.SetStyle("wall_stone"); h.SetStyle("floor_stone"); }
            h.Place("home_shelf", 3, 0, false); h.Place("home_stove", 6, 0, false); h.Place("home_plant", 7, 0, false);
            h.Place("home_desk", 0, 3, true); h.Place("home_chair", 1, 3, 3); h.Place("home_lamp", 0, 2, false);
            h.Place("home_rug", 3, 3, false); h.Place("home_rug_small", 6, 3, false); h.Place("home_plant", 2, 6, false);
        }

        /// <summary>진행 상태의 지도 대신 이 지도를 연다(타이틀 배경용). 만든 뒤에는 null로 되돌린다.</summary>
        public static string ForcedMap;
        static bool _debugFieldUsed;
        bool _firstDebug;

        public static IsoField Create(bool topDown = false)
        {
            if (DebugAutomation.Arg("-cdHomeDemo") is string demo && GameRoot.Instance.State.Home.Items.Count <= 4) HomeDemo(GameRoot.Instance.State, demo);
            var go = new GameObject(topDown ? "TopField" : "IsoField");
            var f = go.AddComponent<IsoField>();
            f._top = topDown;
            f._firstDebug = !_debugFieldUsed; // 캡처용 -cdFieldMap·-cdFieldAt·-cdFieldClick·-cdFieldUse는 처음 만든 필드에만(지도를 옮긴 뒤엔 실제 흐름대로)
            f.MapName = (f._firstDebug ? DebugAutomation.Arg("-cdFieldMap") : null) ?? ForcedMap ?? GameRoot.Instance.State.Map ?? "mornhill";
            f.Build();
            if (ForcedMap == null) _debugFieldUsed = true;
            return f;
        }

        // ───────────────────────── 지도 ─────────────────────────

        char At(int gx, int gy) => gx < 0 || gy < 0 || gx >= _w || gy >= _h ? ' ' : _t[gx, gy];

        /// <summary>지도 물건이 지금 나오는가(MapObject.when).</summary>
        public static bool When(string when, GameState s)
        {
            if (string.IsNullOrEmpty(when)) return true;
            bool not = when[0] == '!';
            string w = not ? when.Substring(1) : when;
            bool v = w switch
            {
                "ch1" => !Ch2.Active(s),
                "ch2" => Ch2.Active(s),
                "day2" => s.Has(Ch2.Day2),
                "bridge" => Ch2.BridgeOpen(s),
                "colonnade" => Ch2.ColonnadeOpen(s),
                "hut" => Ch2.HutOpen(s),
                "ch2hut" => Ch2.HutOpen(s) && !Ch3.Active(s),
                "boss" => !s.Has(Ch2.BossDone) && Ch2.ColonnadeOpen(s),
                _ when w.StartsWith("side:") => Ch2.SideActive(s, w.Substring(5)),
                // 3장(07): 길드 앞 장면 · 뿌리 길 · 도윈의 모닥불 · 문양 셋 · 돌문 · 안쪽 길 · 석상 뒤 · 곁가지
                "ch3" => Ch3.Active(s),
                "ch3tw1" => Ch3.Active(s) || TowerStory2.Stage(s) >= 1,   // 나무꾼: 3장 또는 탑 2부 t1~
                "ch3tw2" => Ch3.Active(s) || TowerStory2.Stage(s) >= 2,   // 양치기 할멈: 3장 또는 탑 2부 t2~
                "ch3gate" => Ch3.Active(s) && Ch3.StepOf(s) == Ch3.Step.Gate,
                "ch3path" => s.Has(Ch3.Joined),
                "ch3camp" => s.Has(Ch3.Joined),
                "ch3roots" => Ch3.RootCount(s) >= Ch3.Roots,
                "ch3door" => s.Has(Ch3.DoorOpen),
                "ch3inner" => s.Has(Ch3.MuralsDone),
                "ch3statue" => s.Has(Ch3.StatueDone),
                "sq3sheep" => Ch3.SideActive(s, Ch3.Sheep) && !s.Has(Ch3.Met(Ch3.Sheep)),
                _ when w.StartsWith("sq3pick:") => Ch3.SideActive(s, Ch3.Boro) && !s.Has(Ch3.BoroFlag(w[w.Length - 1] - '0')),
                _ when w.StartsWith("flag:") => s.Has(w.Substring(5)),
                _ => true,
            };
            return not ? !v : v;
        }

        /// <summary>높이(반 칸 단위). 못 가는 곳은 -1.</summary>
        int Height(int gx, int gy)
        {
            if (_blocked.Contains(gy * _w + gx)) return -1;
            if (_indoor && _homeBlocked.Contains(gy * _w + gx)) return -1;
            if (FogWall(gx, gy)) return -1;
            switch (At(gx, gy))
            {
                case '.': case ',': case '=': case 'B': case 'S': case 'G': case 'd': case 'p': case 'b': case 'h': case 'f': case 'o': return 0;
                case '/': return 1;
                case '#': case 'c': return 2;
                case '%': return 3;
                case '2': return 4;
                default: return -1; // 물·나무·기둥·상자·바깥
            }
        }

        /// <summary>바닥 블록의 높이(막힌 칸도 바닥은 있다). 그 칸에 무엇이 서 있든 지형 글자로만 정한다.</summary>
        int GroundHeight(int gx, int gy)
        {
            switch (At(gx, gy))
            {
                case ' ': return -1;
                case '/': return 1;
                case '#': case 'c': return 2;
                case '%': return 3;
                case 'v': return -2; // v = 움푹 꺼진 풀밭(숲 외곽, 한 층 아래, 못 감)
                case '2': case 'W': case 'k': return 4; // W = 건물 벽(임시 그림: 돌 블록 2칸 높이), k = 높은 흙 절벽(마을 경계, 못 올라감)
                default: return 0;
            }
        }

        Vector2 ToScreen(float gx, float gy) => _top ? new Vector2(gx * 16f, -gy * 16f) : new Vector2((gx - gy) * 16f, -(gx + gy) * 8f);

        /// <summary>앞뒤 순서 기준(클수록 앞): 아이소메트릭은 gx+gy, 탑다운은 gy.</summary>
        float Depth(float gx, float gy) => _top ? gy : gx + gy;

        float SpeedY => _top ? 60f : 30f; // 화면 세로 속도(px/s). 가로는 60. 아이소메트릭은 세로가 절반.

        static Vector3 Px(Vector2 p) => new Vector3(Mathf.Round(p.x) / PPU, Mathf.Round(p.y) / PPU, 0f);

        // ───────────────────────── 만들기 ─────────────────────────

        void Build()
        {
            transform.position = new Vector3(_top ? 1200f : 600f, 0f, 0f); // 전투 월드·다른 시점 필드와 겹치지 않게 멀리
            // 지도: Resources/Maps/<이름>.txt(줄 = gy, 글자 = gx, ;로 시작하는 줄은 주석). 없으면 코드 안의 Rows.
            var rows = new List<string>(Rows);
            var mapFile = Resources.Load<TextAsset>("Maps/" + MapName);
            if (mapFile != null)
            {
                rows.Clear();
                foreach (var line in mapFile.text.Replace("\r", "").Split('\n'))
                    if (line.Length > 0 && !line.StartsWith(";")) rows.Add(line);
            }
            _h = rows.Count;
            _w = 0;
            foreach (var r in rows) _w = Mathf.Max(_w, r.Length);
            _t = new char[_w, _h];
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                    _t[x, y] = x < rows[y].Length ? rows[y][x] : ' ';

            var objFile = Resources.Load<TextAsset>("Maps/" + MapName + "_objects");
            _map = objFile != null ? JsonUtility.FromJson<MapFile>(objFile.text) : null;
            _rawObjects = _map?.objects;
            if (_map != null && _map.objects != null) _map.objects = System.Array.FindAll(_map.objects, o => When(o.when, State));
            _fog = _map != null && _map.edge == "fog";
            _indoor = _map != null && _map.edge == "indoor" && !_top;
            _home = _indoor && MapName == "riet_home";
            if (_indoor) _zoom = 4; // 방은 작다 → 조금 크게
            if (int.TryParse(DebugAutomation.Arg("-cdFieldZoom"), out int dz) && System.Array.IndexOf(ZoomLevels, dz) >= 0) _zoom = dz;
            var camGo = new GameObject("FieldCamera");
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = _indoor ? (Color)Palette.Ink : (Color)Sky;
            _cam.allowMSAA = false;
            _cam.allowHDR = false;
            WorldLight.Attach(_cam); // 빛 지도(12-09 라이팅)
            ApplyZoom();

            _world = new GameObject("Map").transform;
            _world.SetParent(transform, false);
            BuildTiles();
            BuildObjects();
            BuildFog();
            if (_indoor) { BuildWalls(); if (_home) RebuildHome(); }
            if (MapName == "guild_office" && State.Has(Ch1.Ended) && !Ch2.Active(State))
            {
                if (TwOn) { if (!State.Has(TowerStory.OfficeDone)) StartCoroutine(TowerOfficeScene()); } // 탑 출근판 1장 끝(대본 08 8-2)
                else StartCoroutine(OfficeScene()); // 2장 [A]
            }
            if (MapName == "guild_hall" && TwOn && State.Quest != null && State.Quest.Stage == QuestStage.Offered && !State.Has(TowerStory.MoaIntro))
                StartCoroutine(MoaIntroScene()); // 탑 출근판: 길드 홀 첫 입장 = 모아의 의뢰(흐름표 2)
            if (MapName == "guild_hall" && TowerStory.ReportPending(State)) StartCoroutine(Report3Scene()); // 3층 보고(08 v0.2 흐름표 20c, 들어오면 자동)
            if (MapName == "mornhill" && TowerStory2.Ready(State) && !State.Has(TowerStory2.Open)) StartCoroutine(Tw2OpenScene());             // 2부: 길드 문 앞 미렐(09 5-1)
            if (MapName == "guild_hall" && State.Has(TowerStory2.Open) && !State.Has(TowerStory2.Accepted)) StartCoroutine(Tw2MoaScene());     // 2부: 모아의 도장(09 5-2)
            BuildHero();
            BuildUi();
            if (Ch3.Active(State)) StartCoroutine(Ch3Enter()); // 3장: 지도에 들어올 때의 장면 · 미렐 · 이펙트
            TowerBuild(); // 탑 층이면 갈래 칸 · 층 표시(Docs/GDD_TOWER.md), 마을이면 귀환 기록 창
            _cursor = Put("Cursor", _top ? IsoArt.SquareMark("cursor_sq", Palette.A('W', 0.9f), false) : IsoArt.Diamond("cursor", Palette.A('W', 0.9f), false), Vector2.zero, -90);
            _goal = Put("Goal", _top ? IsoArt.SquareMark("goal_sq", Palette.A('B', 0.75f), true) : IsoArt.Diamond("goal", Palette.A('B', 0.75f), true), Vector2.zero, -91);
            _cursor.enabled = _goal.enabled = false;
            _debugClick = _firstDebug ? DebugAutomation.Arg("-cdFieldClick") : null; // 캡처용: 그 칸을 우클릭(이동)한 것처럼(첫 프레임 뒤에 적용)
            _debugUse = _firstDebug ? DebugAutomation.Arg("-cdFieldUse") : null;     // 캡처용: 그 칸을 좌클릭(상호작용)한 것처럼
        }

        string _debugClick, _debugUse;
        static bool _debugMenuUsed;
        string _debugMenu = _debugMenuUsed ? null : DebugAutomation.Arg("-cdMenu");        // 캡처용: pause · settings · newgame(새로 시작 확인창)
        string _debugShop = DebugAutomation.Arg("-cdShop");        // 캡처용: 시작하자마자 그 가게 창을 연다(mina / stall)
        bool _debugDecor = DebugAutomation.Flag("-cdDecor");       // 캡처용: 집 안에서 꾸미기를 켠다
        string _debugHold = DebugAutomation.Arg("-cdDecorHold");   // 캡처용: "가구id,gx,gy" 를 들고 그 칸 위에 있는 것처럼
        bool _debugDeck = DebugAutomation.Flag("-cdDeck"); // 캡처용: 시작하자마자 덱 인벤토리를 연다

        /// <summary>지금 지도 이름(진행 상태의 Map). 지도를 옮기면 GameRoot.Travel이 필드를 새로 만든다.</summary>
        public string MapName { get; private set; } = "start_forest";

        /// <summary>줌에 맞는 크기로 렌더 텍스처를 다시 만든다(정수 배율이라 픽셀이 뭉개지지 않는다).</summary>
        void ApplyZoom()
        {
            if (_rt != null) { _cam.targetTexture = null; _rt.Release(); Destroy(_rt); }
            _rt = new RenderTexture(ViewW, ViewH, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, antiAliasing = 1, name = "FieldRT" };
            _rt.Create();
            _cam.orthographicSize = ViewH / 2f / PPU;
            _cam.targetTexture = _rt;
            if (_view != null) { _view.texture = _rt; Look.Refresh(_view); }
        }

        void StepZoom(int dir)
        {
            int i = System.Array.IndexOf(ZoomLevels, _zoom) - dir; // 휠 위 = 확대(앞쪽 = 큰 배율)
            i = Mathf.Clamp(i, 0, ZoomLevels.Length - 1);
            if (ZoomLevels[i] == _zoom) return;
            _zoom = ZoomLevels[i];
            ApplyZoom();
        }

        Sprite Art(string name, System.Func<Sprite> make)
        {
            var s = GameAssets.Instance.Sprite(name);
            return s != null ? s : make();
        }

        SpriteRenderer Put(string name, Sprite s, Vector2 centerPx, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_world, false);
            go.transform.localPosition = Px(centerPx);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>바닥에 서 있는 것(나무·기둥·상자): 그림의 아래 가운데를 칸 중심 조금 아래에 맞춘다(피벗이 무엇이든).</summary>
        SpriteRenderer Stand(string name, Sprite s, int gx, int gy, int order, int dy = int.MinValue)
        {
            var b = s.bounds;
            int lift = Mathf.Max(0, GroundHeight(gx, gy)) * 8; // 돌 단·절벽 위에 선 것은 그 높이만큼 위에
            Vector2 foot = ToScreen(gx, gy) + new Vector2(0, (dy != int.MinValue ? dy : _top ? -6 : -3) + lift);
            var sr = Put(name, s, Vector2.zero, lift > 0 ? order + 10 : order); // 높은 칸 위면 밟은 블록·앞 블록보다 앞에
            sr.transform.localPosition = StandPos(s, foot);
            return sr;
        }

        /// <summary>
        /// 그림의 아래 가운데를 foot에 두되, **그림의 왼쪽 아래 모서리가 정수 픽셀에 오게** 맞춘다.
        /// 잘린 그림의 폭이 홀수면 가운데가 0.5px에 걸려 그림 전체가 반 픽셀 어긋나고, 카메라가 움직일 때마다
        /// 픽셀이 이쪽저쪽으로 튀어 깨져 보인다(사용자 보고: 걸을 때 건물·환경 도트가 깨짐).
        /// </summary>
        static Vector3 StandPos(Sprite s, Vector2 foot)
        {
            var b = s.bounds;
            float left = Mathf.Round(Mathf.Round(foot.x) - b.size.x * PPU / 2f); // 왼쪽 모서리(px, 정수)
            float bottom = Mathf.Round(foot.y);                                   // 아래 모서리(px, 정수)
            return new Vector3(left / PPU - b.min.x, bottom / PPU - b.min.y, 0f);
        }

        Sprite Prop(string topName, string isoName, System.Func<Sprite> make)
        {
            var a = GameAssets.Instance;
            return (_top ? a.Sprite(topName) : null) ?? a.Sprite(isoName) ?? make();
        }

        void AddProps(char c, int gx, int gy)
        {
            int objOrder = Mathf.RoundToInt(Depth(gx, gy)) * 10 + 6;
            SpriteRenderer sr = null;
            if ((c == 'T' || c == 'R' || c == 'P') && FogHides(gx, gy)) return;
            if (c == 'T') CastShadow(Stand("Tree", Prop("top_tree", "iso_tree", () => IsoArt.Tree("tree", 'p', 'q', 'r', 'w')), gx, gy, objOrder));
            else if (c == 'R') sr = Stand("RedTree", Prop("top_tree_red", "iso_tree_red", () => IsoArt.Tree("tree_red", 'k', 'l', 'm', 'n')), gx, gy, objOrder);
            else if (c == 'P') sr = Stand("Pillar", Prop("top_pillar", "iso_pillar", IsoArt.Pillar), gx, gy, objOrder);
            else if (c == 'C') sr = Stand("Chest", Prop("top_chest", "iso_chest", IsoArt.Chest), gx, gy, objOrder);
            else if (c == 'S') _start = new Vector2(gx, gy);
            else if (c == 'G') { if (!State.Has(FoeFlag(gx, gy))) AddFoe(gx, gy, Encounters.Lone, FoeFlag(gx, gy)); } // 이미 쓰러뜨린 적은 안 나온다
            CastShadow(sr); // 해 그림자(12-09)
            if (sr != null)
            {
                var th = new Thing { Kind = c, Sr = sr, Used = c == 'C' && State.Has(ChestFlag(gx, gy)) };
                if (th.Used) sr.color = OpenedTint;
                _things[gy * _w + gx] = th;
            }
        }

        /// <summary>탑다운: 16×16 바닥. 높은 칸은 윗면을 높이만큼 올려 그리고 그 아래에 8px 절벽 줄을 쌓는다.</summary>
        void BuildTilesTop()
        {
            var a = GameAssets.Instance;
            var grassSet = new List<Sprite> { Art("top_grass", () => IsoArt.Square("t_grass", 'r', 'w', 'q', 1)) };
            foreach (var n in new[] { "top_grass_b", "top_grass_c" }) { var v = a.Sprite(n); if (v != null) grassSet.Add(v); }
            var pathSet = new List<Sprite> { Art("top_path", () => IsoArt.Square("t_path", '5', '6', '4', 3)) };
            { var v = a.Sprite("top_path_b"); if (v != null) pathSet.Add(v); }
            var flower = Art("top_grass_flower", () => IsoArt.Square("t_flower", 'r', '8', 'w', 2));
            var stone = Art("top_stone", () => IsoArt.Square("t_stone", '6', 'f', '5', 4));
            var wall = Art("top_wall", IsoArt.Wall);
            var bridge = Art("top_bridge", () => IsoArt.Square("t_bridge", 'g', 'h', 'i', 5, planks: true));
            _waterA = Art("top_water", () => IsoArt.Square("t_waterA", 'A', 'B', 'c', 6));
            _waterB = a.Sprite("top_water_2") ?? IsoArt.Square("t_waterB", 'A', 'C', 'c', 7);

            for (int gy = 0; gy < _h; gy++)
            for (int gx = 0; gx < _w; gx++)
            {
                char c = _t[gx, gy];
                if (c == ' ') continue;
                int vh = (((gx * 73856093) ^ (gy * 19349663)) >> 3) & 0x7fffffff;
                int hh = GroundHeight(gx, gy);
                bool raised = hh > 0;
                Sprite top = c == '~' ? _waterA : c == 'B' ? bridge : c == '=' ? pathSet[vh % pathSet.Count] : raised ? stone : c == ',' ? flower : grassSet[vh % grassSet.Count];
                Vector2 center = ToScreen(gx, gy);
                int order = raised ? gy * 10 + 5 : -5000 + gy * 2;
                var sr = Put("Tile", top, center + new Vector2(0, hh * 8), order);
                if (c == '~') _water.Add(sr);
                for (int k = 0; k < hh; k++) // 앞면 절벽: 윗면 아래로 8px씩
                    Put("Wall", wall, center + new Vector2(0, hh * 8 - 12 - 8 * k), order - 1);
                AddProps(c, gx, gy);
            }
        }

        void BuildTiles()
        {
            if (_top) { BuildTilesTop(); return; }
            var grass = Art("iso_grass", () => IsoArt.Block("grass", 'r', 'w', 'q', 'q', 'v', 'p', '3', 1));
            var grass2 = Art("iso_grass_flower", () => IsoArt.Block("grass2", 'r', '8', 'w', 'q', 'v', 'p', '3', 2));
            var path = Art("iso_path", () => IsoArt.Block("path", '5', '6', '4', '4', '3', '3', '2', 3));
            var stone = Art("iso_stone", () => IsoArt.Block("stone", '6', 'f', '5', '5', '4', '4', '3', 4, brick: true));
            var stoneHalf = Art("iso_stone_half", () => IsoArt.Block("stone_half", '6', 'f', '5', '5', '4', '4', '3', 4, brick: true, sideH: 8));
            var bridge = Art("iso_bridge", () => IsoArt.Block("bridge", 'g', 'h', 'i', 'i', 'v', 'v', '3', 5, planks: true));
            _waterA = Art("iso_water", () => IsoArt.Block("waterA", 'A', 'B', 'c', 'c', 'b', 'b', 'a', 6));
            _waterB = GameAssets.Instance.Sprite("iso_water_2") ?? IsoArt.Block("waterB", 'A', 'C', 'c', 'c', 'b', 'b', 'a', 7);

            // 같은 타일이 32px마다 되풀이되면 눈이 피곤하다(사용자 의견) → 칸마다 변형을 섞는다(있는 것만)
            var grassSet = new List<Sprite> { grass };
            foreach (var n in new[] { "iso_grass_b", "iso_grass_c" }) { var v = GameAssets.Instance.Sprite(n); if (v != null) grassSet.Add(v); }
            var pathSet = new List<Sprite> { path };
            { var v = GameAssets.Instance.Sprite("iso_path_b"); if (v != null) pathSet.Add(v); }
            Sprite dirt = GameAssets.Instance.Sprite("iso_dirt"), plaza = GameAssets.Instance.Sprite("iso_plaza"); // 마을 바닥(없으면 돌길로 대신)
            var dirtSet = new List<Sprite>(); var plazaSet = new List<Sprite>();
            foreach (var n in new[] { "iso_dirt", "iso_dirt_b" }) { var v = GameAssets.Instance.Sprite(n); if (v != null) dirtSet.Add(v); }
            foreach (var n in new[] { "iso_plaza", "iso_plaza_b" }) { var v = GameAssets.Instance.Sprite(n); if (v != null) plazaSet.Add(v); }
            Sprite bridgeStone = GameAssets.Instance.Sprite("iso_bridge_stone"), bridgeStoneB = GameAssets.Instance.Sprite("iso_bridge_stone_b");
            Sprite cliff = GameAssets.Instance.Sprite("iso_cliff");
            var colSet = new List<Sprite>(); // 옛 회랑 바닥(2장): 금 간 판석 섞임
            foreach (var n in new[] { "iso_colonnade_floor", "iso_colonnade_floor", "iso_colonnade_floor_b", "iso_colonnade_floor", "iso_colonnade_floor_broken" }) { var v = GameAssets.Instance.Sprite(n); if (v != null) colSet.Add(v); }
            var cliffTop = new List<Sprite>(); var cliffFace = new List<Sprite>(); // 둔덕(c·k): 맨 위 = 풀 윗면 + 흙 절벽, 아래 = 흙 면(UI_SPEC 14-3)
            foreach (var n in new[] { "iso_cliff_top", "iso_cliff_top_b" }) { var v = GameAssets.Instance.Sprite(n); if (v != null) cliffTop.Add(v); }
            foreach (var n in new[] { "iso_cliff_face", "iso_cliff_face_b", "iso_cliff_face_c" }) { var v = GameAssets.Instance.Sprite(n); if (v != null) cliffFace.Add(v); }

            for (int gy = 0; gy < _h; gy++)
            for (int gx = 0; gx < _w; gx++)
            {
                char c = _t[gx, gy];
                if (c == ' ') continue;
                int vh = (((gx * 73856093) ^ (gy * 19349663)) >> 3) & 0x7fffffff;
                grass = grassSet[vh % grassSet.Count];
                path = pathSet[vh % pathSet.Count];
                int hh = GroundHeight(gx, gy);
                Vector2 center = ToScreen(gx, gy);
                bool raised = hh > 0;
                if (dirtSet.Count > 0) dirt = dirtSet[vh % dirtSet.Count];
                if (plazaSet.Count > 0) plaza = plazaSet[(gx + gy) % plazaSet.Count];
                bool floor = c == 'f' || (_indoor && c == 'S');             // 집 안: 깨어나는 칸도 마루
                bool mat = floor && (gx >= RoomW || gy >= RoomH);            // 문 앞 칸
                Sprite top = mat ? (GameAssets.Instance.Sprite("iso_floor_mat") ?? FloorSprite()) : floor ? FloorSprite() : c == '~' ? _waterA : c == 'B' ? bridge : c == 'b' ? (bridgeStone ?? bridge) : c == 'h' ? (bridgeStoneB ?? bridge)
                           : c == '=' ? path : c == 'o' ? (colSet.Count > 0 ? colSet[vh % colSet.Count] : path) : raised ? (c == 'c' || c == 'k' ? (cliff ?? stone) : stone) : c == ',' ? grass2
                           : c == 'd' ? (dirt ?? path) : c == 'p' ? (plaza ?? pathSet[pathSet.Count - 1]) : grass;

                // 블록 그림은 32×32(윗면 마름모 16 + 옆면 16). 그림 중심 = 마름모 중심보다 8px 아래. 높은 칸은 아래에 블록을 더 쌓는다.
                int lift = hh * 8 - (c == '~' ? 3 : 0);
                int flatOrder = -5000 + (gx + gy) * 2;
                int order = raised ? (gx + gy) * 10 + 3 : hh < -1 ? flatOrder - 4000 : flatOrder; // 꺼진 칸은 둘레 땅의 옆면이 그 위를 덮게 더 먼저 // 높은 칸: 블록 +3(아래층 +2) · 밝기 덧칠 +4 · 가장자리 선 +5 · 그 위 물건 +6~
                if (!floor && ScrablingGround(c, gx, gy, hh, vh, center, order))
                {
                    if (raised) AddHeightEdges(gx, gy, hh, center + new Vector2(0, hh * 8));
                    AddProps(c, gx, gy);
                    continue;
                }
                for (int l = lift; ; l -= 16)
                {
                    // 땅에서 8px만 솟은 층은 옆면 8px짜리(16px짜리는 땅 아래로 삐져나와 앞 칸을 덮는다)
                    bool dirtCliff = raised && (c == 'c' || c == 'k') && cliffTop.Count > 0 && cliffFace.Count > 0;
                    Sprite blk = dirtCliff && l == lift ? cliffTop[vh % cliffTop.Count]
                               : dirtCliff && l != 8 ? cliffFace[vh % cliffFace.Count]
                               : raised && l == 8 ? stoneHalf : top;
                    var sr = Put("Tile", blk, center + new Vector2(0, l - 8), l == lift ? order : order - 1);
                    if (c == '~') _water.Add(sr);
                    if (floor && !mat) _floorTiles.Add(sr);
                    if (!raised || l - 16 <= 0) break;
                }
                if (raised) AddHeightEdges(gx, gy, hh, center + new Vector2(0, lift));

                AddProps(c, gx, gy);
            }
        }

        /// <summary>바닥을 scrabling 원본 타일 그대로 깐다(사용자 11-27: "에셋 폴더에서 그대로 가져온 타일로"). 끄려면 실행 인자 -cdOldTiles.</summary>
        public static bool Scrabling => !DebugAutomation.Flag("-cdOldTiles");

        static readonly int[] ScGrass = { 22, 23, 24 }, ScFace = { 1, 5, 8, 2, 10, 6 };
        static Sprite Sc(int i) => GameAssets.Instance.Sprite("sc_" + i.ToString("000"));

        /// <summary>
        /// 원본 블록은 반 블록(그림 32×32: 윗면 마름모 8~23줄 + 옆면 8px, 그림 중심 = 마름모 중심). 높이 한 단(8px)마다 한 장씩 쌓고,
        /// 앞쪽 두 이웃(gx+1·gy+1) 중 더 낮은 곳까지 옆면이 닿게 아래로 더 쌓는다(꺼진 칸 둘레의 벽). 맨 위 장만 그 칸 종류의 윗면, 아래 장은 흙·돌.
        /// 원본 그림은 바꾸지 않는다(풀 칸 테두리도 원본 그대로).
        /// </summary>
        bool ScrablingGround(char c, int gx, int gy, int hh, int vh, Vector2 center, int order)
        {
            if (!Scrabling || _indoor || _top) return false;
            int top, low; int[] lowSet = null; int over = -1;
            switch (c)
            {
                case '.': case 'S': case 'G': case 'v': case 'T': case 'R': case 'P': case 'C': top = ScGrass[vh % 3]; low = 3; break;
                case ',': top = 24; low = 3; over = 47; break;
                case 'd': top = vh % 2 == 0 ? 9 : 5; low = 3; break;
                case '=': top = 61; low = 61; break;
                case 'p': top = 63; low = 63; break;
                case '#': case '/': case '%': case '2': top = 61; low = 63; break;
                case 'c': case 'k': top = vh % 2 == 0 ? 22 : 24; low = 3; lowSet = ScFace; break;
                case '~': top = 104; low = -1; break;
                default: return false;
            }
            var topS = Sc(top);
            if (topS == null) return false;
            int lift = c == '~' ? 0 : hh * 8;
            int floorL = lift;
            if (c != '~')
                foreach (var (nx, ny) in new[] { (gx + 1, gy), (gx, gy + 1) })
                {
                    int nh = GroundHeight(nx, ny);
                    if (nh == -1) continue; // 지도 밖·빈 칸: 원래 옆면만
                    floorL = Mathf.Min(floorL, At(nx, ny) == '~' ? 0 : nh * 8);
                }
            int k = 0;
            for (int l = lift; ; l -= 8, k++)
            {
                Sprite blk = k == 0 ? topS : Sc(lowSet != null ? lowSet[(vh + k) % lowSet.Length] : low) ?? topS;
                var sr = Put("Tile", blk, center + new Vector2(0, l), k == 0 ? order : order - 1);
                if (k > 0) sr.transform.localPosition += new Vector3(0, 0, 0.001f * k); // 아래 장일수록 뒤(같은 순서 안에서)
                if (low < 0 || l - 8 <= floorL) break;
            }
            if (over >= 0 && Sc(over) is Sprite o)
            {
                var sr = Put("Tile", o, center + new Vector2(0, lift + 4), order);
                sr.transform.localPosition += new Vector3(0, 0, -0.001f);
            }
            if (c == '~')
                foreach (var sp in vh % 2 == 0 ? new[] { 82, 84 } : new[] { 83, 85 })
                    if (Sc(sp) is Sprite spark) { var sr = Put("Tile", spark, center, order); sr.transform.localPosition += new Vector3(0, 0, -0.001f); }
            return true;
        }

        /// <summary>
        /// 높은 칸의 윗면에 높낮이 표시를 얹는다(사용자: "타일 테두리가 없어서 2층인지 단일 층인지 구분이 안 가").
        /// 같은 풀밭 그림이 위·아래에 이어져 있으면 단이 안 보이므로: ① 윗면을 높이만큼 조금 밝게 ② 옆 칸이 한 단(2) 이상 낮은 변마다 선을 긋는다 —
        /// 뒤쪽 두 변(절벽 면이 안 보이는 쪽)은 어두운 선, 앞쪽 두 변(절벽 면이 보이는 쪽)은 밝은 턱 선. 계단처럼 반 단 차이인 변은 비워 둬 "여기로 오른다"가 보인다.
        /// </summary>
        void AddHeightEdges(int gx, int gy, int hh, Vector2 top)
        {
            // UI_SPEC 14-3 v2.4.1: 윗면 밝게는 끔, 앞쪽 턱은 절벽 그림(iso_cliff_top)에 있으므로 코드로 안 그림.
            int order = (gx + gy) * 10;
            bool stoneTop = At(gx, gy) == '#';
            // 0 = 뒤 오른쪽(gy−1) · 1 = 뒤 왼쪽(gx−1) · 2 = 앞 오른쪽(gx+1) · 3 = 앞 왼쪽(gy+1)
            for (int e = 0; e < 4; e++)
            {
                int nx = gx + (e == 2 ? 1 : e == 1 ? -1 : 0), ny = gy + (e == 3 ? 1 : e == 0 ? -1 : 0);
                int nh = GroundHeight(nx, ny);
                if (hh - nh < 2) continue; // 반 단 차이(계단)는 비워 둔다
                if (e < 2)
                {
                    // 뒤쪽 변: 도트 덧그림(32×20, 그림 왼쪽 위 = 맨 위 타일 그림의 왼쪽 위에서 4px 위 → 그림 중심 = 윗면 중심 + 2)
                    string art = "iso_edge_back" + (stoneTop ? "_stone" : "") + (e == 1 ? "_l" : "_r");
                    var s = GameAssets.Instance.Sprite(art);
                    if (s != null) Put("HeightEdge", s, top + new Vector2(0, 2), order + 5);
                    else Put("HeightEdge", IsoArt.TopEdge(e), top, order + 5);
                }
                else
                {
                    // 앞쪽 변: 벼랑 밑 낮은 땅에 2px 그늘(0 α0.35). 낮은 칸에서 보면 이 변은 그 칸의 뒤쪽 변
                    if (nh < 0) continue;
                    var low = ToScreen(nx, ny) + new Vector2(0, Mathf.Max(0, nh) * 8);
                    int lo = nh > 0 ? (nx + ny) * 10 + 4 : order + 6; // 벼랑 타일 위에(아래 끝 테두리가 그늘 첫 줄을 덮지 않게, 검수 #16b V1). 낮은 칸 윗면 안에만 칠해짐
                    Put("CliffShade", IsoArt.BaseShade(e == 2 ? 1 : 0), low, lo);
                }
            }
        }

        /// <summary>
        /// 안개 경계(숲): 가장자리의 못 가는 띠(FogBlock칸)에 칸마다 안개 기둥을 얹는다. 걸을 수 있는 칸에는 얹지 않는다. 바깥으로 갈수록 짙어져 맨 끝은 바깥 색과 같아진다.
        /// 뒤쪽 변(화면 위)은 기둥 전체가 같은 짙기라 나무까지 묻히고, 앞쪽 변(화면 아래)은 위로 갈수록 옅어져 안쪽 땅을 가리지 않는다.
        /// 길 둘레는 옅게 남겨 "이쪽으로 나간다"가 보인다. 그림은 격자에 맞춘 점묘(팔레트 색 그대로).
        /// </summary>
        void BuildFog()
        {
            if (!_fog || _top) return;
            for (int gy = 0; gy < _h; gy++)
            for (int gx = 0; gx < _w; gx++)
            {
                int ed = EdgeDist(gx, gy);
                if (ed >= FogBlock || _t[gx, gy] == ' ') continue;
                // 걸을 수 있는 곳과 맞닿은 칸은 아주 옅게 시작해서 바깥으로 갈수록 짙어지고, 맨 끝 2칸은 꽉 찬다
                float t = (FogBlock - 1 - ed) / (FogBlock - 1f);   // 0 = 안쪽 경계, 1 = 맨 끝
                float d = ed <= 1 ? 1f : Mathf.Pow((FogBlock - ed) / (FogBlock - 1f), 1.3f);
                if (d < 1f)
                {
                    int vh = (((gx * 73856093) ^ (gy * 19349663)) >> 5) & 0xff;
                    d += (vh / 255f - 0.5f) * 0.1f; // 띠가 자로 잰 듯 보이지 않게 칸마다 조금씩 다르게
                }
                int road = 9;
                for (int oy = -2; oy <= 2 && road > 0; oy++)
                for (int ox = -2; ox <= 2; ox++)
                    if (FogRoad.IndexOf(At(gx + ox, gy + oy)) >= 0) road = Mathf.Min(road, Mathf.Max(Mathf.Abs(ox), Mathf.Abs(oy)));
                // 길 둘레는 옅게(맨 끝으로 갈수록 다시 짙어져 길이 안개 속으로 사라진다)
                if (road <= 2) d = Mathf.Min(d, Mathf.Lerp(0.1f, 0.85f, Mathf.Pow(t, 1.5f)) + road * 0.2f);
                int level = Mathf.Clamp(Mathf.RoundToInt(d * 16f), 0, 16);
                bool front = FogFront(gx, gy);
                int mode = !front ? 0 : ed == 0 ? 2 : 1; // 맨 끝 칸은 바닥 블록 옆면(지도의 끝)을 꽉 덮는다
                if (level == 0 && mode != 2) continue;
                int hh = Mathf.Max(0, GroundHeight(gx, gy));
                int fogOrder = Mathf.RoundToInt(Depth(gx, gy)) * 10 + 9 + (hh > 0 ? 10 : 0);
                _fogs.Add(Put("Fog", IsoArt.Fog(level, mode), ToScreen(gx, gy) + new Vector2(0, IsoArt.FogLift + hh * 8), fogOrder));
                // 물 칸은 3px 낮게 놓여 있어 맨 끝에서 옆면 아래가 삐져나온다 → 한 장 더(4px 아래, 점묘 격자는 그대로)
                if (mode == 2 && _t[gx, gy] == '~') _fogs.Add(Put("Fog", IsoArt.Fog(level, mode), ToScreen(gx, gy) + new Vector2(0, IsoArt.FogLift - 4), fogOrder));
            }
        }

        void BuildHero()
        {
            var a = GameAssets.Instance;
            var topSet = _top ? a.Anim("heroine_top") : null;
            _topArt = topSet != null;
            var field = topSet ?? a.Anim("heroine_field");
            _fieldArt = field != null;
            var set = field ?? a.Anim("heroine") ?? Placeholder.Heroine();
            _heroShadow = Put("Shadow", IsoArt.Shadow(), Vector2.zero, 0);
            var go = new GameObject("FieldHero");
            go.transform.SetParent(_world, false);
            _hero = go.transform;
            _heroSr = go.AddComponent<SpriteRenderer>();
            _heroAnim = go.AddComponent<SpriteAnimator>();
            _heroAnim.SetSet(set, _topArt ? "idle_down" : _fieldArt ? "idle_se" : "idle");
            HeroLight();
            CastShadow(_heroSr, true);
            _pos = _start;
            // 이어 하기: 저장된 위치가 이 지도의 걸을 수 있는 칸이면 거기서
            var st = State;
            if (st.Map == MapName && st.PosX >= 0 && Height(Mathf.RoundToInt(st.PosX), Mathf.RoundToInt(st.PosY)) >= 0) _pos = new Vector2(st.PosX, st.PosY);
            if (_firstDebug && DebugAutomation.Arg("-cdFieldAt") is string at)
            {
                var p = at.Split(',');
                if (p.Length == 2 && float.TryParse(p[0], out float x) && float.TryParse(p[1], out float y)) _pos = new Vector2(x, y);
            }
            _z = Mathf.Max(0, Height(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y))) * 8f;
            _lastSafe = _pos;
        }

        static readonly Color OpenedTint = new Color(0.6f, 0.6f, 0.65f);
        string FoeFlag(int gx, int gy) => $"{MapName}:foe:{gx},{gy}";
        string ChestFlag(int gx, int gy) => $"{MapName}:chest:{gx},{gy}";

        /// <summary>지도 JSON의 NPC·조사 지점·게시판·출구를 놓는다.</summary>
        void BuildObjects()
        {
            var mf = _map;
            if (mf == null) return;
            _area = mf.area;
            if (mf.objects == null) return;
            var a = GameAssets.Instance;
            foreach (var o in mf.objects)
            {
                int gx = o.x, gy = o.y;
                if (o.kind == "npc" && o.id == "dowin" && Ch1.DowinAtGate(State) && o.altX >= 0) { gx = o.altX; gy = o.altY; }
                int key = gy * _w + gx;
                int order = Mathf.RoundToInt(Depth(gx, gy)) * 10 + 6;
                if (o.kind == "foe") continue; // 싸움 자리(목격 지점): SpawnFoes가 때에 맞춰 세운다
                if (o.kind == "node") continue; // 탑 갈래 칸: IsoField.Tower가 표시를 세운다
                if (o.kind == "pick")
                {
                    // 곁가지 의뢰로 줍는 것: 맡았고 아직 안 주운 것만 보인다(머리 위 표시로 흩뿌린 장식과 구분)
                    if (!Ch1.PickOpen(o.id, Ch1.PickFlag(o.id, MapName, o.x, o.y), State)) continue;
                    var psr2 = Stand("Pick_" + o.id, a.Sprite(o.art) ?? IsoArt.Chest(), gx, gy, order);
                    CastShadow(psr2, true);
                    var mark = Put("PickMark", IsoArt.Alert(), ToScreen(gx, gy) + new Vector2(0, 30), 9000);
                    mark.color = Palette.K('h');
                    _things[key] = new Thing { Kind = 'k', Sr = psr2, Mark = mark, Id = o.id, Data = o };
                    _blocked.Add(key);
                    continue;
                }
                if (o.kind == "exit")
                {
                    _exits[key] = o;
                    var mark = Put("Exit", _top ? IsoArt.SquareMark("exit_sq", Palette.A('h', 0.8f), true) : IsoArt.Diamond("exit", Palette.A('h', 0.8f), true), ToScreen(gx, gy), -89);
                    continue;
                }
                if (o.kind == "prop" || o.kind == "building")
                {
                    if (o.kind == "prop" && FogHides(gx, gy)) continue;
                    // 장식 소품(1칸)·건물(w×d칸). 기준 = 차지한 칸 묶음의 앞(가장 아래) 칸. 그림이 아직 없으면 alt로.
                    int w = Mathf.Max(1, o.w), d = Mathf.Max(1, o.d);
                    int fx = gx + w - 1, fy = gy + d - 1;
                    string art = !string.IsNullOrEmpty(o.art) && (a.Sprite(o.art) != null || a.Anim(o.art) != null) ? o.art : o.alt;
                    if (!string.IsNullOrEmpty(art))
                    {
                        var pset = a.Anim(art);
                        var sp = a.Sprite(art) ?? pset?.defaultSprite;
                        if (sp != null)
                        {
                            var psr = Stand(o.kind == "building" ? "Building" : "Prop", sp, fx, fy,
                                            Mathf.RoundToInt(Depth(fx, fy)) * 10 + 6, o.kind == "building" && !_top ? -8 : int.MinValue);
                            PropLight(art, psr);
                            CastShadow(psr, psr.GetComponent<SpriteAnimator>() != null);
                            if (pset != null && pset.clips.Count > 0 && pset.clips[0].frames != null && pset.clips[0].frames.Length > 1)
                                psr.gameObject.AddComponent<SpriteAnimator>().SetSet(pset, pset.clips[0].tag); // 모닥불처럼 움직이는 소품
                        }
                    }
                    if (o.block)
                        for (int bx = gx; bx < gx + w; bx++)
                            for (int by = gy; by < gy + d; by++) _blocked.Add(by * _w + bx);
                    continue;
                }
                SpriteRenderer sr = null;
                if (o.kind == "npc")
                {
                    var set = a.Anim(o.art) ?? (string.IsNullOrEmpty(o.alt) ? null : a.Anim(o.alt));
                    if (set != null)
                    {
                        sr = Stand("Npc_" + o.id, set.defaultSprite, gx, gy, order);
                        var an = sr.gameObject.AddComponent<SpriteAnimator>();
                        an.SetSet(set, set.Get("idle_se") != null ? "idle_se" : null);
                    }
                    else sr = Stand("Npc_" + o.id, IsoArt.Person(o.id), gx, gy, order);
                }
                else if (!string.IsNullOrEmpty(o.art))
                    sr = Stand("Obj_" + o.id, a.Sprite(o.art) ?? (string.IsNullOrEmpty(o.alt) ? null : a.Sprite(o.alt)) ?? IsoArt.Sign(), gx, gy, order);
                if (o.kind == "trace" && State.Has(o.id)) { if (sr != null) sr.color = OpenedTint; } // 찾은 흔적은 흐리게
                CastShadow(sr, true);
                char kind = o.kind == "npc" ? 'n' : o.kind == "board" ? 'b' : o.kind == "rest" ? 'r' : o.kind == "trace" ? 't' : 'l';
                _things[key] = new Thing { Kind = kind, Sr = sr, Id = o.id, Data = o };
                if (o.block) _blocked.Add(key);
            }
            SpawnFoes();
        }

        /// <summary>지도 JSON의 싸움 자리(kind = foe, id = 싸움 id) 가운데 지금 나와야 하는 것을 세운다. 목격 지점은 앞 지점을 끝내야 다음이 나타난다.</summary>
        void SpawnFoes()
        {
            if (_map == null || _map.objects == null) return;
            foreach (var o in _map.objects)
            {
                if (o.kind != "foe") continue;
                var enc = Encounters.Get(o.id);
                if (enc == null) continue;
                string flag = "foe:" + enc.Id;
                if (State.Has(flag) || (enc.Sight > 0 && !Ch1.SightOpen(enc.Sight, State))) continue;
                bool there = false;
                foreach (var f in _foes) if (f.Flag == flag) there = true;
                if (!there) AddFoe(o.x, o.y, enc, flag);
            }
        }

        /// <summary>필드에 세울 적 그림: 그 적의 필드 그림(&lt;id&gt;_field, 예: moss_goblin_small_field)이 있으면 그것, 없으면 이끼 고블린.</summary>
        AnimSet FoeSet(EnemyDef d = null) => (d != null && d.Statue ? GameAssets.Instance.Anim("gate_statue") : null)
                                             ?? (_top ? GameAssets.Instance.Anim("moss_goblin_top") : null) ?? (d != null ? GameAssets.Instance.Anim(d.Id + "_field") : null)
                                             ?? (d != null && d.Art != null && d.Art.StartsWith("adm_") ? GameAssets.Instance.Anim(d.Art) : null) // 숲 몬스터(슬라임·늑대)는 전투 그림 그대로
                                             ?? GameAssets.Instance.Anim("moss_goblin_field") ?? GameAssets.Instance.Anim("moss_goblin") ?? Placeholder.MossGoblin();

        void AddFoe(int gx, int gy, EncounterDef enc, string flag)
        {
            var go = new GameObject("FieldGoblin");
            go.transform.SetParent(_world, false);
            var f = new Foe { Tr = go.transform, Pos = new Vector2(gx, gy), Home = new Vector2(gx, gy), Enc = enc, Flag = flag, Still = enc.Id == "ch3_fight_roots" || enc.Id == "ch3_boss_statue" };
            f.Sr = go.AddComponent<SpriteRenderer>();
            f.Anim = go.AddComponent<SpriteAnimator>();
            f.Anim.SetSet(FoeSet(enc.Foes[0]), "idle");
            CastShadow(f.Sr, true);
            for (int i = 1; i < enc.Foes.Length && i <= MateOffset.Length; i++)
            {
                var mg = new GameObject("FieldGoblinMate");
                mg.transform.SetParent(_world, false);
                var msr = mg.AddComponent<SpriteRenderer>();
                mg.AddComponent<SpriteAnimator>().SetSet(FoeSet(enc.Foes[i]), "idle");
                CastShadow(msr, true);
                f.Mates.Add(msr);
            }
            f.Alert = Put("Alert", IsoArt.Alert(), Vector2.zero, 9000);
            f.Alert.enabled = false;
            _foes.Add(f);
        }

        void BuildUi()
        {
            var go = new GameObject("FieldUi");
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 10;
            go.AddComponent<GraphicRaycaster>(); // 의뢰서 선택지 버튼
            _scaler = go.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.referencePixelsPerUnit = 32f;
            Ui.Image(go.transform, "Backdrop", Placeholder.White(), (Color)Palette.Ink).rectTransform.Stretch(-4f);
            var root = Ui.Rect("Root", go.transform);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(Layout.UiW, Layout.UiH);
            _view = new GameObject("View", typeof(RectTransform)).AddComponent<RawImage>();
            _view.transform.SetParent(root, false);
            _view.texture = _rt;
            _view.raycastTarget = false;
            Look.Apply(_view, Look.Now); // 층별 분위기(12-08). 탑 층은 RefreshFloorLabel이 다시 맞춘다
            _view.rectTransform.Place(0, 0, Layout.UiW, Layout.UiH); // 화면 전체. 렌더 텍스처 크기가 줌에 따라 바뀐다
            _marks = Ui.Rect("Marks", root).Place(0, 0, Layout.UiW, Layout.UiH); // 길 안내 화살표·상호작용 별(UI_SPEC 14절) — 지도 위, HUD 아래

            _hud = FieldHud.Create(root);       // HUD · 배너 · 의뢰서(UI_SPEC 11-3·11-4)
            _hud.TrackRequested = TrackQuest;   // 의뢰 줄을 누르면 그 의뢰를 따라간다(길 안내)
            _hud.ViewMap = MapName;             // 조작 안내 문구는 지금 보이는 지도로(검수 #14 R2)
            _dlg = FieldDialogue.Create(root);  // 대화창(11-1) — HUD보다 위
            _deck = DeckInventory.Create(root); // 덱 인벤토리(11-2, Tab) — 화면을 덮는다
            _shop = ShopPanel.Create(root, on => _hud.SetDim(on)); // 가게 창(12-4)
            _decorUi = HomeDecor.Create(root);  // 집 꾸미기(12-3)
            _decorUi.Picked = DecorPick;
            _decorUi.StylePicked = DecorStyle;
            _decorUi.Closed = () => ToggleDecor(false);
            _deck.RestRequested = RestHere; // 가방의 각인 부싯깃(16-2)
            _menus = FieldMenus.Create(root, _hud); // 타이틀·설정·일시정지(11-5·11-6)
            _menus.DeckRequested = back => OpenDeck(back);
            _arena = TestArenaPanel.Create(root); // 카드 시험장(사용자 11-30) — 일시정지에서 연다
            _smith = SmithPanel.Create(root);     // 토르벤의 대장간(사용자 11-30, 마을 3단계)
            _arena.StartRequested = (deck, enc, gear) => GameRoot.Instance.StartTestBattle(deck, enc, gear);
            _menus.ArenaRequested = OpenArena;
            _menus.ReturnTown = () => { AudioManager.SfxOr("sfx_area_enter", "sfx_ui_click", 0.7f); GameRoot.Instance.Travel("mornhill", 24f, 6f); }; // 숲 문 안쪽
            _menus.TutorialReset = () => { Ch1.ResetTips(State); GameRoot.Instance.Save(); };
            _menus.CanResetTutorial = () => Ch1.HasTipRecord(State);
        }

        /// <summary>
        /// 덱 인벤토리를 연다(Tab). 닫히면 저장하고, [소지품 I]·I 키로 닫은 것이면 소지품 창으로 넘어간다.
        /// then = 그 밖의 닫힘 뒤에 할 일(일시정지로 돌아가기 등).
        /// </summary>
        void OpenDeck(System.Action then = null, int tab = -1)
        {
            StopPath();
            _deck.Open(State, () =>
            {
                GameRoot.Instance.Save();
                RefreshHud();
                then?.Invoke();
            }, tab);
        }

        /// <summary>각인 부싯깃: 그 자리에서 쉬기(HP 가득).</summary>
        void RestHere()
        {
            State.Rest();
            AudioManager.SfxOr("sfx_sleep", "sfx_heal", 0.7f);
            Toast(StoryDb.Text("ch1_note_rest", "한숨 돌렸다. HP가 가득 찼다"), BannerKind.Reward);
            RefreshHud();
            GameRoot.Instance.Save();
        }

        /// <summary>지도 이름 → 지역 이름("모른힐"). 저장 정보·안내 줄에 쓴다.</summary>
        public static string AreaName(string map)
        {
            var file = Resources.Load<TextAsset>("Maps/" + map + "_objects");
            var mf = file != null ? JsonUtility.FromJson<MapFile>(file.text) : null;
            var l = mf != null ? StoryDb.Get(mf.area) : null;
            return l != null && l.t != null && l.t.Length > 0 ? l.t[0] : "";
        }

        const string ChapterName = "1장 출근";

        /// <summary>타이틀 화면: 이 필드(모른힐)를 배경으로 두고 메뉴를 띄운다. 주인공·HUD는 숨기고 카메라는 광장 위를 천천히 떠돈다.</summary>
        public void ShowTitle()
        {
            _titleMode = true;
            _heroSr.enabled = _heroShadow.enabled = false;
            string area = AreaName(State.Map);
            _menus.OpenTitle(string.IsNullOrEmpty(area) ? ChapterName : $"{ChapterName} · {area}");
        }

        // ───────────────────────── 집 안 · 꾸미기 ─────────────────────────

        Sprite FloorSprite()
        {
            string id = _home || _map == null || string.IsNullOrEmpty(_map.floor) ? State.Home.Floor : _map.floor; // floor_wood → 그림 iso_floor_wood
            return Art("iso_" + id, () => id == "floor_stone" ? IsoArt.Block("f_stone", '6', 'f', '5', '5', '4', '4', '3', 41, brick: true)
                                        : id == "floor_dark" ? IsoArt.Block("f_dark", 'i', 'v', 'h', 'v', '3', '3', '2', 42, planks: true)
                                        : IsoArt.Block("f_wood", 'g', 'h', 'i', 'i', 'v', 'v', '3', 43, planks: true));
        }

        /// <summary>벽 그림. win = 창이 난 변형(있을 때만). own = 도트 그림인가(32×48 캔버스, 놓는 자리가 임시 그림과 다르다).</summary>
        Sprite WallSprite(bool left, bool win, out bool own)
        {
            string wall = _home || _map == null || string.IsNullOrEmpty(_map.wall) ? State.Home.Wall : _map.wall;
            string name = "iso_" + wall + (left ? "_l" : "_r"); // wall_plaster → iso_wall_plaster_l / _r
            var a = GameAssets.Instance;
            var s = (win ? a.Sprite(name + "_win") : null) ?? a.Sprite(name);
            own = s != null;
            return s ?? IsoArt.WallPanel(wall, left);
        }

        /// <summary>창이 나는 자리: 왼쪽 벽 한 곳, 오른쪽 벽 두 곳.</summary>
        bool WallWindow(int i, bool left) => !MapName.StartsWith("ruin_", System.StringComparison.Ordinal) && (left ? i == 3 : i == 2 || i == 5); // 3장 유적 방은 창 없이(벽화 판이 덮음)

        /// <summary>방 뒤쪽 두 변에 칸마다 벽 한 장(왼쪽 벽 = gx 0 쪽 변, 오른쪽 벽 = gy 0 쪽 변). 앞쪽 두 변은 벽 없이 열어 둔다.</summary>
        void BuildWalls()
        {
            for (int gy = 0; gy < RoomH; gy++) AddWall(0, gy, true);
            for (int gx = 0; gx < RoomW; gx++) AddWall(gx, 0, false);
            _officeDoor = null;
            if (MapName == "guild_hall") _officeDoor = Put("OfficeDoor", IsoArt.WallDoor(false), ToScreen(OfficeDoorX, 0) + new Vector2(0, 24), -189); // 지부장실 문(12-08: 헬다가 벽에서 나오지 않게)
            if (MapName == "ruin_mural") // 벽화의 방(07 11-3): 벽 그림 위에 벽화 판(가운데 칸 + 양옆 = 벽 3장 폭)과 아래 귀퉁이 그림(ART_LOG 3장 필드)
                foreach (var (art, gx, gy) in new[] { ("iso_mural_1", 0, 2), ("iso_mural_2", 0, 6), ("iso_mural_3", 2, 0), ("iso_mural_4", 6, 0), ("iso_mural_carriers", 0, 8) })
                {
                    var sp = GameAssets.Instance.Sprite(art);
                    if (sp != null) Put("Mural_" + art, sp, ToScreen(gx, gy) + new Vector2(0, 24), -190);
                }
        }

        /// <summary>길드 홀 오른쪽 벽의 지부장실 문(그 칸 = 문 앞, 지부장실로 가는 출구).</summary>
        const int OfficeDoorX = 9;
        SpriteRenderer _officeDoor;
        void SetOfficeDoor(bool open) { if (_officeDoor != null) _officeDoor.sprite = IsoArt.WallDoor(open); }

        void AddWall(int gx, int gy, bool left)
        {
            var sr = Put("Wall", null, Vector2.zero, -200 + (left ? gy : gx));
            sr.name = left ? "WallL" + gy : "WallR" + gx;
            _wallTiles.Add(new KeyValuePair<SpriteRenderer, bool>(sr, left));
            PlaceWall(sr, gx, gy, left);
        }

        /// <summary>
        /// 벽 한 장을 제자리에. 도트 그림(32×48, 피벗 = 캔버스 가운데): 칸의 윗꼭짓점 = 그림의 (16, 40) → 그림 가운데 = 칸 중심 + 24px 위.
        /// 임시 그림(16×48): 반 칸 옆으로(왼쪽 벽 −8, 오른쪽 벽 +8).
        /// </summary>
        void PlaceWall(SpriteRenderer sr, int gx, int gy, bool left)
        {
            sr.sprite = WallSprite(left, WallWindow(left ? gy : gx, left), out bool own);
            sr.transform.localPosition = Px(ToScreen(gx, gy) + new Vector2(own ? 0 : left ? -8 : 8, 24));
        }

        void ReskinRoom()
        {
            var floor = FloorSprite();
            foreach (var sr in _floorTiles) if (sr != null) sr.sprite = floor;
            for (int i = 0; i < _wallTiles.Count; i++)
            {
                var w = _wallTiles[i];
                if (w.Key == null) continue;
                int n = int.Parse(w.Key.name.Substring(5));
                PlaceWall(w.Key, w.Value ? 0 : n, w.Value ? n : 0, w.Value);
            }
        }

        /// <summary>가구 그림: 돌린 그림(_b)이 있으면 그것, 없으면 원래 그림을 좌우로 뒤집는다. 그림이 아직 없으면 대신 쓸 소품.</summary>
        Sprite FurnSprite(FurnitureDef d, int rot, out bool mirror)
        {
            var a = GameAssets.Instance;
            mirror = false;
            if (rot > 0)
            {
                // 돌린 그림: 1 _b · 2 _c · 3 _d. 없으면 같은 칸 모양(홀수 = _b, 짝수 = 원래)으로, 그것도 없으면 원래 그림을 뒤집는다.
                string suffix = rot == 1 ? "_b" : rot == 2 ? "_c" : "_d";
                var r = a.Sprite(d.Id + suffix) ?? a.Anim(d.Id + suffix)?.defaultSprite;
                if (r == null && rot == 3) r = a.Sprite(d.Id + "_b") ?? a.Anim(d.Id + "_b")?.defaultSprite;
                if (r != null) return r;
                mirror = (rot & 1) == 1;
            }
            return a.Sprite(d.Id) ?? a.Anim(d.Id)?.defaultSprite ?? (d.Alt != null ? a.Sprite(d.Alt) ?? a.Anim(d.Alt)?.defaultSprite : null) ?? IsoArt.Chest();
        }

        /// <summary>가구 하나를 그린다(깔개는 납작하게, 그림이 없으면 칸마다 마름모). 만든 오브젝트를 into에 담는다.</summary>
        SpriteRenderer DrawFurniture(FurnitureDef d, int rot, int x, int y, List<GameObject> into, Color tint)
        {
            Home.Size(d, (rot & 1) == 1, out int w, out int dd);
            SpriteRenderer first = null;
            // 도트 가구(home_*)는 건물과 같은 규칙: 그림의 아래 가운데 = 차지한 칸 묶음의 앞(가장 아래) 꼭짓점(ART_LOG). 대신 쓰는 소품은 소품 규칙.
            bool own = GameAssets.Instance.Sprite(d.Id) != null || GameAssets.Instance.Anim(d.Id) != null;
            if (d.Rug)
            {
                var art = GameAssets.Instance.Sprite(d.Id);
                if (art != null)
                {
                    first = Stand("Rug", art, x + w - 1, y + dd - 1, -150, -8);
                    first.color = tint;
                    into.Add(first.gameObject);
                    return first;
                }
                for (int cx = x; cx < x + w; cx++)
                    for (int cy = y; cy < y + dd; cy++)
                    {
                        bool rim = cx == x || cy == y || cx == x + w - 1 || cy == y + dd - 1;
                        var sr = Put("Rug", IsoArt.Rug(d.Id == "home_rug" ? "rug_a" : "rug_b", d.Id == "home_rug" ? 'l' : 'c', d.Id == "home_rug" ? 'n' : 'B'), ToScreen(cx, cy), -150 + (rim ? 0 : 1));
                        sr.color = tint;
                        into.Add(sr.gameObject);
                        first = first ?? sr;
                    }
                return first;
            }
            int fx = x + w - 1, fy = y + dd - 1;
            var s = FurnSprite(d, rot, out bool mirror);
            first = Stand("Furn_" + d.Id, s, fx, fy, Mathf.RoundToInt(Depth(fx, fy)) * 10 + 6, own ? -8 : int.MinValue);
            first.flipX = mirror;
            first.color = tint;
            var set = GameAssets.Instance.Anim(d.Id);
            if (set != null && set.clips.Count > 0 && set.clips[0].frames != null && set.clips[0].frames.Length > 1)
                first.gameObject.AddComponent<SpriteAnimator>().SetSet(set, set.clips[0].tag); // 난로 불처럼 움직이는 가구
            into.Add(first.gameObject);
            return first;
        }

        /// <summary>놓인 가구를 처음부터 다시 그린다(막힌 칸·눌러 볼 수 있는 칸도 함께).</summary>
        void RebuildHome()
        {
            foreach (var g in _furnObjs) if (g != null) Destroy(g);
            _furnObjs.Clear();
            _homeBlocked.Clear();
            var old = new List<int>();
            foreach (var kv in _things) if (kv.Value.Kind == 'h') old.Add(kv.Key);
            foreach (int k in old) _things.Remove(k);
            foreach (var it in State.Home.Items)
            {
                var d = Furniture.Get(it.id);
                if (d == null) continue;
                var sr = DrawFurniture(d, it.rot, it.x, it.y, _furnObjs, Color.white);
                if (d.Rug) continue;
                Home.Size(d, it.flip, out int w, out int dd);
                for (int cx = it.x; cx < it.x + w; cx++)
                    for (int cy = it.y; cy < it.y + dd; cy++)
                    {
                        _homeBlocked.Add(cy * _w + cx);
                        _things[cy * _w + cx] = new Thing { Kind = 'h', Sr = sr, Id = it.id };
                    }
            }
        }

        void RefreshDecor() => _decorUi.Refresh(State.Home, _holdId);

        // 바닥 칸 표시(UI_SPEC 12-3, 월드 격자): ui_iso_cursor 의 ok(놓을 수 있음) · bad(못 놓음) · pick(집을 수 있음). 가구가 차지하는 칸마다 하나씩.
        readonly List<SpriteRenderer> _cellMarks = new List<SpriteRenderer>();
        string _markKey;

        void ShowCellMarks(int x, int y, int w, int dd, string tag)
        {
            string key = $"{x},{y},{w},{dd},{tag}";
            if (key == _markKey) return;
            _markKey = key;
            var sp = GameAssets.Instance.Sprite("ui_iso_cursor/" + tag) ?? IsoArt.Diamond("cell_" + tag, Palette.A(tag == "ok" ? 'w' : tag == "bad" ? 'l' : 'B', 0.9f), false);
            int n = 0;
            for (int cx = x; cx < x + w; cx++)
                for (int cy = y; cy < y + dd; cy++)
                {
                    if (At(cx, cy) != 'f' && !(At(cx, cy) == 'S' && _indoor)) continue;
                    if (n >= _cellMarks.Count) _cellMarks.Add(Put("CellMark", sp, Vector2.zero, -100));
                    var m = _cellMarks[n++];
                    m.sprite = sp;
                    m.transform.localPosition = Px(ToScreen(cx, cy));
                    m.enabled = true;
                }
            for (; n < _cellMarks.Count; n++) _cellMarks[n].enabled = false;
        }

        void HideCellMarks()
        {
            if (_markKey == null) return;
            _markKey = null;
            foreach (var m in _cellMarks) m.enabled = false;
        }

        void ClearGhost()
        {
            foreach (var g in _ghostObjs) if (g != null) Destroy(g);
            _ghostObjs.Clear();
            _ghostKey = null;
        }

        /// <summary>손에 든 가구를 내려놓는다(보관함으로 돌아간다).</summary>
        void DropHold() { _holdId = null; ClearGhost(); HideCellMarks(); }

        /// <summary>꾸미기 켜고 끄기(집 안에서 F). 끌 때 저장한다.</summary>
        public void ToggleDecor(bool on)
        {
            if (!_home || _decor == on) return;
            DropHold();
            _decor = on;
            StopPath();
            _cursor.enabled = false;
            _decorUi.Show(on);
            HideCellMarks();
            if (on) { RefreshDecor(); AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f); }
            else { AudioManager.SfxOr("sfx_menu_close", "sfx_card_return", 0.7f); GameRoot.Instance.Save(); }
        }

        void DecorPick(string id)
        {
            if (!_decor) return;
            bool same = _holdId == id;
            DropHold();
            if (!same && State.Home.Stock(id) > 0) { _holdId = id; _holdRot = 0; AudioManager.SfxOr("sfx_furn_pick", "sfx_card_pick", 0.7f); }
            RefreshDecor();
        }

        void DecorStyle(string id)
        {
            if (!State.Home.SetStyle(id)) return;
            ReskinRoom();
            RefreshDecor();
            AudioManager.SfxOr("sfx_furn_rotate", "sfx_card_place", 0.6f);
        }

        /// <summary>리에트가 서 있는 칸에는 막는 가구를 못 놓는다.</summary>
        bool HeroIn(FurnitureDef d, bool flip, int x, int y)
        {
            if (d.Rug) return false;
            Home.Size(d, flip, out int w, out int dd);
            int hx = Mathf.RoundToInt(_pos.x), hy = Mathf.RoundToInt(_pos.y);
            return hx >= x && hx < x + w && hy >= y && hy < y + dd;
        }

        void UpdateDecor()
        {
            var mouse = Mouse.current; var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && _holdId != null) { DropHold(); RefreshDecor(); return; }
            if (kb != null && (kb.fKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) { ToggleDecor(false); return; }
            if (mouse == null) return;
            bool overUi = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            int gx = -99, gy = -99;
            bool hit = !overUi && PickTile(mouse.position.ReadValue(), out gx, out gy);
            if (!hit) { gx = gy = -99; _cursor.enabled = false; }
            var home = State.Home;
            if (_holdId != null)
            {
                var d = Furniture.Get(_holdId);
                if (kb != null && kb.rKey.wasPressedThisFrame && d.Rots > 1) { _holdRot = (_holdRot + 1) % d.Rots; AudioManager.SfxOr("sfx_furn_rotate", "sfx_card_place", 0.6f); }
                bool ok = hit && home.CanPlace(_holdId, gx, gy, (_holdRot & 1) == 1) && !HeroIn(d, (_holdRot & 1) == 1, gx, gy);
                _cursor.enabled = false;
                string key = hit ? $"{_holdId},{gx},{gy},{_holdRot},{ok}" : null;
                if (key != _ghostKey)
                {
                    ClearGhost();
                    _ghostKey = key;
                    // 들고 있는 가구: 그 자리에 α0.6(못 놓으면 0.35)으로 미리 보여 준다
                    if (hit) DrawFurniture(d, _holdRot, gx, gy, _ghostObjs, new Color(1f, 1f, 1f, ok ? 0.5f : 0.25f));
                }
                if (hit) { Home.Size(d, (_holdRot & 1) == 1, out int hw, out int hd); ShowCellMarks(gx, gy, hw, hd, ok ? "ok" : "bad"); }
                else HideCellMarks();
                if (hit && mouse.leftButton.wasPressedThisFrame)
                {
                    if (ok)
                    {
                        home.Place(_holdId, gx, gy, _holdRot);
                        AudioManager.SfxOr("sfx_furn_place", "sfx_card_place", 0.8f);
                        if (home.Stock(_holdId) <= 0) _holdId = null; // 같은 가구가 더 있으면 이어서 놓는다
                        ClearGhost();
                        RebuildHome();
                        RefreshDecor();
                    }
                    else AudioManager.SfxOr("sfx_furn_bad", "sfx_clash_fail", 0.4f);
                }
                else if (mouse.rightButton.wasPressedThisFrame) { DropHold(); RefreshDecor(); AudioManager.SfxOr("sfx_card_return", "sfx_ui_click", 0.6f); }
                return;
            }
            if (!hit) { HideCellMarks(); return; }
            int i = home.ItemAt(gx, gy);
            _cursor.enabled = false;
            if (i < 0) { HideCellMarks(); return; }
            var over = home.Items[i];
            Home.Size(Furniture.Get(over.id), over.flip, out int ow, out int od);
            ShowCellMarks(over.x, over.y, ow, od, "pick"); // 집을 수 있는 가구
            if (mouse.leftButton.wasPressedThisFrame)
            {
                var p = home.Take(i); // 집어 든다(다시 놓을 때까지 보관함에 있는 셈)
                _holdId = p.id; _holdRot = p.rot;
                AudioManager.SfxOr("sfx_furn_pick", "sfx_card_pick", 0.7f);
                RebuildHome();
                RefreshDecor();
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                home.Take(i); // 바로 보관함으로
                AudioManager.SfxOr("sfx_card_return", "sfx_ui_click", 0.6f);
                RebuildHome();
                RefreshDecor();
            }
        }

        /// <summary>집 가구를 눌렀을 때: 침대 = 쉬기(HP 가득, 공짜).</summary>
        void UseFurniture(string id)
        {
            string look = "home_look_" + id.Substring("home_".Length); // home_desk → home_look_desk
            if (id != "home_bed") { if (StoryDb.Get(look) != null) _dlg.Play(new[] { look }, null, null, TalkAuto); return; }
            if (Ch3.CanStart(State)) { StartCoroutine(Ch3Dream()); return; } // 2장 뒤에 자면 3장(07 8-1)
            if (Ch2.CanSleep(State))
            {
                // 2장: 자면 다음 날 아침(06 1절 확정)
                Ch2.Sleep(State);
                AudioManager.SfxOr("sfx_sleep", "sfx_heal", 0.7f);
                _dlg.Play(new[] { "ch2_dayend_1" }, () =>
                {
                    _hud.EndCard(StoryDb.Text("ch2_note_day", "2일째 아침"), "", TalkAuto);
                    _dlg.Play(new[] { "ch2_wake_1" }, () => { RefreshHud(); GameRoot.Instance.Save(); }, "리에트", TalkAuto);
                }, "리에트", TalkAuto);
                return;
            }
            State.Rest();
            AudioManager.SfxOr("sfx_sleep", "sfx_heal", 0.7f);
            _dlg.Play(new[] { "home_bed_1" }, () =>
            {
                Toast(StoryDb.Text("home_bed_note", "푹 쉬었다. 체력이 가득 찼다."), BannerKind.Reward);
                RefreshHud();
                GameRoot.Instance.Save();
            }, "리에트", TalkAuto);
        }

        /// <summary>곁가지 의뢰로 줍기(버섯·연장 상자).</summary>
        void TakePick(Thing th, int key)
        {
            var talk = Ch1.TakePick(th.Id, Ch1.PickFlag(th.Id, MapName, th.Data.x, th.Data.y), State);
            if (talk.Event == null) return;
            Destroy(th.Sr.gameObject);
            if (th.Mark != null) Destroy(th.Mark.gameObject);
            _things.Remove(key);
            _blocked.Remove(key);
            AudioManager.SfxOr("sfx_pick", "sfx_card_place", 0.8f);
            foreach (var kv in Ch1.SideLines(State)) if (kv.Key.StartsWith(th.Id == Ch1.TorbenPick ? "sq_torben" : "sq_mina", System.StringComparison.Ordinal)) Toast(StoryDb.Text(kv.Key, "", kv.Value), BannerKind.Progress);
            RefreshHud();
            GameRoot.Instance.Save();
            if (talk.Lines.Count > 0) _dlg.Play(talk.Lines, null, "리에트", TalkAuto);
        }

        /// <summary>
        /// 첫 장면(새 게임): 꿈(검은 화면 + 글) → 집 침대 옆에서 깨어나 혼잣말 → 지역 이름. 한 번만.
        /// </summary>
        public void PlayOpening()
        {
            if (!State.Flags.Add(Ch1.DreamSeen)) { ShowAreaName(); return; }
            _busy = true;
            if (GameAssets.Instance.Audio("bgm_dream") != null) AudioManager.Music("bgm_dream", 0.4f);
            var blocks = new List<string[]>();
            foreach (var id in StoryDb.Expand(new[] { "ch1_dream_*" })) { var l = StoryDb.Get(id); if (l != null && l.t != null) blocks.Add(l.t); }
            _hud.Dream(blocks, TalkAuto, () =>
            {
                _busy = false;
                AudioManager.SfxOr("sfx_wake", "sfx_card_place", 0.6f);
                PlayMusic();
                _dlg.Play(new[] { "ch1_wake_*" }, () => { ShowAreaName(); GameRoot.Instance.Save(); }, "리에트", TalkAuto);
            });
        }

        // ── 자동 검증용(-cdCh1Run)
        public int DebugPickAll()
        {
            int n = 0;
            foreach (int key in new List<int>(_things.Keys))
                if (_things.TryGetValue(key, out var th) && th.Kind == 'k') { TakePick(th, key); n++; }
            return n;
        }
        public bool DebugShopBuy(int index) => _shop.DebugBuy(index);
        public void DebugShopClose() => _shop.Close();
        public bool ShopOpen => _shop != null && _shop.IsOpen;

        // ───────────────────────── 켜고 끄기 ─────────────────────────

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            _busy = false;
            StopPath();
            if (on)
            {
                PlayMusic();
                RefreshHud();
            }
        }

        /// <summary>이 지도의 배경음(전투에서 돌아올 때도 다시 건다).</summary>
        public void PlayMusic()
        {
            if (_home) { AudioManager.Music(GameAssets.Instance.Audio("bgm_home") != null ? "bgm_home" : "bgm_village", 0.30f); AudioManager.Ambience(null); }
            else if (_indoor) { AudioManager.Music(GameAssets.Instance.Audio("bgm_guild") != null ? "bgm_guild" : "bgm_village", 0.30f); AudioManager.Ambience(null); }
            else if (MapName == "mornhill") { AudioManager.Music("bgm_village", 0.40f); AudioManager.Ambience(null); }
            else if (MapName == "old_colonnade" && GameAssets.Instance.Audio("bgm_ruin_field") != null) { AudioManager.Music("bgm_ruin_field", 0.40f); AudioManager.Ambience("amb_forest", 0.20f); } // 옛 회랑(유적)
            else { AudioManager.Music("bgm_forest_field", 0.40f); AudioManager.Ambience("amb_forest", 0.30f); }
        }

        /// <summary>한마디(패배 뒤 마을에서 모아의 말 등).</summary>
        public void Say(string id, string speaker = null) => _dlg.Play(new[] { id }, null, speaker, TalkAuto);

        public bool Busy => Paused;

        public void Notify(string text, BannerKind kind = BannerKind.Plain) => Toast(text, kind);

        // ── 캡처·자동 검증용(-cdCh1Run): 클릭 없이 1장의 사건을 일으킨다
        public void DebugAccept()
        {
            var q = State.Quest;
            if (q != null && q.Accept()) { Toast(StoryDb.Text("ch1_note_accept", "의뢰 수락"), BannerKind.Accept); RefreshHud(); GameRoot.Instance.Save(); }
        }

        public bool DebugTalk(string npcId)
        {
            foreach (var th in _things.Values) if (th.Kind == 'n' && th.Id == npcId) { TalkNpc(th); return true; }
            return false;
        }

        public void WritePosition(GameState s)
        {
            s.Map = MapName;
            s.PosX = _pos.x; s.PosY = _pos.y;
        }

        /// <summary>전투에서 돌아옴: 이겼으면 싸운 적이 사라지고, 졌으면 시작 지점으로. 보상·손실은 GameRoot가 이미 진행 상태에 반영했다.</summary>
        public void ReturnFromBattle(bool won, string toast = null, string monologue = null, BannerKind kind = BannerKind.Plain)
        {
            Show(true);
            if (won && monologue != null) _dlg.Play(new[] { monologue }, null, null, TalkAuto); // 빈 패를 주운 뒤의 혼잣말
            string encId = _fighting != null ? _fighting.Enc.Id : null;
            if (_fighting != null && won)
            {
                Destroy(_fighting.Tr.gameObject);
                Destroy(_fighting.Alert.gameObject);
                foreach (var m in _fighting.Mates) Destroy(m.gameObject);
                _foes.Remove(_fighting);
                Toast(toast ?? "이끼 고블린 처치!", kind);
                SpawnFoes(); // 다음 목격 지점
            }
            else if (_fighting != null)
            {
                _pos = _start;
                StopPath();
                _fighting.Pos = _fighting.Home;
                _fighting.Chasing = false;
                Toast(toast ?? "쓰러졌다… 시작 지점에서 다시");
            }
            _fighting = null;
            RefreshHud();
            if (encId != null) AfterBattle3(encId, won);
            if (_tower) TowerAfterBattle(won);
        }

        void RefreshHud() => _hud.Refresh(State);

        void Toast(string s, BannerKind kind = BannerKind.Plain) => _hud.Banner(s, kind);

        // ───────────────────────── 매 프레임 ─────────────────────────

        void Update()
        {
            float s = Mathf.Min(UnityEngine.Screen.width / (float)Layout.UiW, UnityEngine.Screen.height / (float)Layout.UiH);
            if (s >= 1f) s = Mathf.Floor(s);
            if (!Mathf.Approximately(_scaler.scaleFactor, s)) _scaler.scaleFactor = s;

            int phase = Time.time % 1.2f < 0.6f ? 0 : 1; // 물결: 두 그림을 번갈아
            for (int i = 0; i < _water.Count; i++) _water[i].sprite = ((i + phase) & 1) == 0 ? _waterA : _waterB;

            if (_debugClick != null && Time.timeSinceLevelLoad > 0.5f)
            {
                var c = _debugClick.Split(',');
                _debugClick = null;
                if (c.Length == 2 && int.TryParse(c[0], out int cx) && int.TryParse(c[1], out int cy) && !FogSay(cx, cy)) SetGoal(cx, cy);
            }
            if (_debugUse != null && Time.timeSinceLevelLoad > 0.5f)
            {
                var c = _debugUse.Split(',');
                _debugUse = null;
                if (c.Length == 2 && int.TryParse(c[0], out int cx) && int.TryParse(c[1], out int cy)) Interact(cx, cy);
            }
            // 대화·의뢰서가 떠 있는 동안, 그리고 닫힌 바로 그 프레임(닫는 클릭이 필드에 먹지 않게)은 입력을 받지 않는다
            bool talking = _dlg.Active || _hud.SheetOpen || _hud.CardOpen || _deck.IsOpen || _shop.IsOpen || _menus.AnyOpen || (_arena != null && _arena.IsOpen) || (_smith != null && _smith.IsOpen) || (_towerUi != null && _towerUi.IsOpen) || (_loot != null && _loot.IsOpen);
            _hud.SetModal(talking || _decor);
            _hud.SetCovered(_deck.IsOpen || _titleMode);
            _hud.SetQuestHidden(_shop.IsOpen || (_smith != null && _smith.IsOpen)); // UI 검수 #18 W1
            if (_cardBought && !_shop.IsOpen && !_dlg.Active) { _cardBought = false; TipOnce("tw_deck", null, null, "tut_tw_deck_1"); } // 카드를 처음 산 뒤(흐름표 32)
            _hud.SetBannerHold(_decor || _shop.IsOpen || _deck.IsOpen || _hud.SheetOpen || _menus.AnyOpen);
            // Esc = 일시정지(다른 창이 없을 때만. 창을 닫은 바로 그 Esc로 열리지 않게 한 프레임 쉰다)
            if (!_titleMode && !_busy && !talking && !_dlgWas && !_decor && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                StopPath();
                GameRoot.Instance.Save();
                _menus.OpenPause(StoryDb.Text("menu_pause_saved", "자동 저장됨 · {n}장 {장 제목}").Replace("{n}장 {장 제목}", ChapterName), _fog && !_tower); // 숲(안개 지도)에서만 "모른힐로 돌아가기" — 탑 안에선 계단의 귀환석으로만
                talking = true;
            }
            // I = 가방 탭, C = 장비 탭(16-0, 전투 밖, 다른 창이 없을 때)
            if (!_titleMode && !_busy && !talking && !_dlgWas && !_decor && Keyboard.current != null && (Keyboard.current.iKey.wasPressedThisFrame || Keyboard.current.cKey.wasPressedThisFrame))
            {
                OpenDeck(null, Keyboard.current.iKey.wasPressedThisFrame ? DeckInventory.TabBag : DeckInventory.TabEquip);
                talking = true;
            }
            // B = 유실물: 탑 안에선 가방(TowerInput), 마을에선 보관함 — 모두 Tab 창의 "유실물" 탭(사용자 11-30)
            if (!_tower && !_titleMode && !_busy && !talking && !_dlgWas && !_decor && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                OpenDeck(null, DeckInventory.TabLoot);
                talking = true;
            }
            // Tab = 덱 인벤토리(전투 밖이면 어디서나). 닫으면 저장.
            var kbd = Keyboard.current;
            bool wantDeck = kbd != null && kbd.tabKey.wasPressedThisFrame;
            if (_debugDeck && Time.timeSinceLevelLoad > 0.6f) { _debugDeck = false; wantDeck = true; }
            if (_debugMenu != null && Time.timeSinceLevelLoad > 0.8f)
            {
                _debugMenuUsed = true;
                if (_debugMenu == "pause") _menus.OpenPause($"자동 저장됨 · {ChapterName}", _fog);
                else if (_debugMenu == "items" || _debugMenu == "bag") OpenDeck(null, DeckInventory.TabBag); // (유실물 가방은 lootbag)
                else if (_debugMenu == "equip") OpenDeck(null, DeckInventory.TabEquip);
                else if (_debugMenu == "board") UseBoard2();           // 2장 게시판 목록
                else if (_debugMenu == "boardsheet") { UseBoard2(); OpenBoardRowDebug(1); } // 목록에서 둘째 줄(첫 작은 의뢰)을 누른 것처럼
                else if (_debugMenu == "settings") _menus.OpenSettings();
                else if (_debugMenu == "arena") OpenArena();
                else if (_debugMenu.StartsWith("talk:", System.StringComparison.Ordinal)) DebugTalk(_debugMenu.Substring(5)); // 캡처용: 그 NPC에게 말 걸기
                else if (_debugMenu == "smith") OpenSmith(0);           // 대장간 제작
                else if (_debugMenu == "smithup") OpenSmith(1);         // 대장간 무기 강화
                else if (_debugMenu == "cardshop") OpenCardShop();      // 미렐의 각인대             // 카드 시험장(-cdArenaStart면 1.2초 뒤 시작)
                else if (_debugMenu == "artifacts" && _tower) ToggleArtifacts();  // 탑: 아티팩트 창
                else if (_debugMenu == "lootbag" && _tower) OpenBag();             // 탑: 유실물 가방(-cdPending으로 주운 것)
                else if (_debugMenu == "cardpick" && _tower) { Run.CardPicks++; PickCards(null); } // 탑: 카드 셋 중 하나
                else if (_debugMenu == "remove" && _tower) ChooseRemove(null);                    // 탑: 쉼터 패 덜어 내기
                else if (_debugMenu == "hone" && _tower) ChooseHone(null);                        // 탑: 쉼터 패 벼리기
                else if (_debugMenu == "shop" && _tower) OpenShop("dbg");                        // 탑: 구룩의 노점
                else if (_debugMenu == "condition") _towerUi.ChooseCondition(Tower.OfferConditions(new Rng(3)), _ => { }); // 출근 조건
                else if (_debugMenu == "stash" && !_tower) _loot.ShowStash(State, null, RefreshHud);      // 마을: 보관함
                else if (_debugMenu == "sell" && !_tower) _loot.ShowStash(State, "보로", RefreshHud);     // 마을: 보로에게 팔기
                else if (_debugMenu == "newgame") _menus.DebugNewGameConfirm();
                else if (_debugMenu == "continue") { _debugMenu = null; GameRoot.Instance.ResumeGame(); return; }  // 타이틀에서 [이어 하기]를 누른 것처럼
                else if (_debugMenu == "new") { _debugMenu = null; GameRoot.Instance.StartNewGame(); return; }       // [새로 시작] → 확인까지 누른 것처럼
                _debugMenu = null; talking = true;
            }
            if (_debugShop != null && Time.timeSinceLevelLoad > 0.6f)
            {
                _shop.Open(_debugShop, State, RefreshHud);
                if (int.TryParse(DebugAutomation.Arg("-cdShopPage"), out int sp)) _shop.DebugPage(sp);
                if (int.TryParse(DebugAutomation.Arg("-cdShopBuy"), out int sb)) _shop.DebugBuy(sb);
                _debugShop = null; talking = true;
            }
            if (_debugDecor && _indoor && Time.timeSinceLevelLoad > 0.6f)
            {
                _debugDecor = false;
                ToggleDecor(true);
                if (int.TryParse(DebugAutomation.Arg("-cdDecorTab"), out int dt)) _decorUi.DebugTab(dt);
                if (_debugHold != null)
                {
                    var hp = _debugHold.Split(',');
                    if (hp.Length == 3 && int.TryParse(hp[1], out int hx) && int.TryParse(hp[2], out int hy) && Furniture.Get(hp[0]) != null)
                    {
                        _holdId = hp[0];
                        bool ok = State.Home.CanPlace(_holdId, hx, hy, false);
                        DrawFurniture(Furniture.Get(_holdId), 0, hx, hy, _ghostObjs, new Color(1f, 1f, 1f, ok ? 0.5f : 0.25f));
                        Home.Size(Furniture.Get(_holdId), false, out int dw, out int dh);
                        ShowCellMarks(hx, hy, dw, dh, ok ? "ok" : "bad");
                        _ghostKey = "debug";
                        RefreshDecor();
                        _debugHold = "held";
                    }
                }
            }
            // F = 집 꾸미기(집 안에서만)
            if (_home && !_decor && !_busy && !talking && !_dlgWas && kbd != null && kbd.fKey.wasPressedThisFrame) { ToggleDecor(true); _dlgWas = true; }
            else if (_decor && !talking && _debugHold != "held") UpdateDecor();
            if (wantDeck && !_busy && !talking && !_dlgWas && !_decor)
            {
                OpenDeck();
                talking = true;
                if (DebugAutomation.Arg("-cdDeckPick") is string pick) _deck.Select(pick);
                if (int.TryParse(DebugAutomation.Arg("-cdDeckRemove"), out int rm))
                {
                    for (int i = 0; i < rm && State.Deck.Count > 0; i++) _deck.Remove(State.Deck[State.Deck.Count - 1]);
                    _deck.DebugTryClose();
                }
            }
            if (_tower) { if (!_busy && !talking && !_dlgWas) TowerInput(); } // 탑: 우클릭 대신 갈래 칸 고르기
            else if (!_busy && !talking && !_dlgWas && !_decor) { MoveHero(); CheckExit(); }
            else if (!_busy) PlayHero(false);
            _dlgWas = talking;
            // R = 길 안내 목표까지 알아서 걷기(11-27). 다른 지도면 그쪽 출구까지.
            if (!_titleMode && !_busy && !talking && !_decor && kbd != null && kbd.rKey.wasPressedThisFrame) AutoWalkToGuide();
            // G = 길 안내 켜고 끄기
            if (!_titleMode && !_busy && !talking && !_decor && kbd != null && kbd.gKey.wasPressedThisFrame)
            {
                GameSettings.Guide = !GameSettings.Guide; // 배너 없이 HUD 따라가는 표시만 생기고 사라짐(UI_SPEC 14-1), 설정 파일에 저장
                GameSettings.Save();
                AudioManager.SfxOr("sfx_ui_click", "sfx_card_place", 0.6f);
                _guideAt = 0f; _guideFrom = -1;
                RefreshHud();
            }
            UpdateFoes();
            PlaceHero();
            UpdateMirel();
            TowerUpdate();
            UpdateGuide(_decor || _hud.CardOpen || _deck.IsOpen || _menus.TitleOpen, talking); // PlaceHero가 카메라를 옮긴 뒤라 UI 좌표가 이 프레임 것
            UpdateHints(_decor || _titleMode || _hud.CardOpen || _deck.IsOpen || talking);
            UpdateLooks(_decor || _titleMode || _hud.CardOpen || _deck.IsOpen || talking);
        }

        /// <summary>지역 이름(들어왔을 때 한 번).</summary>
        public void ShowAreaName()
        {
            var l = StoryDb.Get(_area);
            if (l != null && l.t != null && l.t.Length > 0) Toast(l.t.Length > 1 ? $"{l.t[0]} · {l.t[1]}" : l.t[0], BannerKind.Area);
        }

        /// <summary>출구 칸을 밟으면 다른 지도로. 수락 전의 숲 문은 막고 한마디.</summary>
        void CheckExit()
        {
            int gx = Mathf.RoundToInt(_pos.x), gy = Mathf.RoundToInt(_pos.y);
            if (!_exits.TryGetValue(gy * _w + gx, out var ex)) { _lastSafe = _pos; return; }
            if (TowerEnter(ex)) return; // 숲 어귀 = 탑 입구(사용자 11-29)
            if (ex.gate && !Ch1.GateOpen(State))
            {
                StopPath();
                _pos = _lastSafe; // 한 발 물러남
                _dlg.Play(new[] { "ch1_gate_block" }, null, null, TalkAuto);
                return;
            }
            if (AltarConfirm(ex)) return; // 3장 마지막 방 앞 확인창
            StopPath();
            bool door = _indoor || ex.to == "riet_home"; // 집을 드나들 때는 문 소리
            AudioManager.SfxOr(door && GameAssets.Instance.Audio("sfx_door") != null ? "sfx_door" : "sfx_area_enter", "sfx_ui_click", 0.7f);
            GameRoot.Instance.Travel(ex.to, ex.toX, ex.toY);
        }

        bool Walkable(Vector2 p, int fromH)
        {
            const float r = 0.22f;
            for (int k = 0; k < 4; k++)
            {
                float ox = (k & 1) == 0 ? -r : r, oy = (k & 2) == 0 ? -r : r;
                int h = Height(Mathf.RoundToInt(p.x + ox), Mathf.RoundToInt(p.y + oy));
                if (h < 0 || Mathf.Abs(h - fromH) > 1) return false; // 반 칸(계단)까지만 오르내림
            }
            return true;
        }

        void MoveHero()
        {
            var kb = Keyboard.current;
            int ix = 0, iy = 0;
            if (kb != null && _top) // 아이소메트릭은 마우스만(사용자 결정). 탑다운은 화면 방향 그대로라 키보드도 허용
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ix -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ix += 1;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) iy += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) iy -= 1;
            }
            if (DebugAutomation.Arg("-cdFieldWalk") is string walk && Time.timeSinceLevelLoad < 30f)
            {
                var p = walk.Split(',');
                if (p.Length == 2 && float.TryParse(p[0], out float wx) && float.TryParse(p[1], out float wy)) { ix = (int)Mathf.Sign(wx) * (wx != 0 ? 1 : 0); iy = (int)Mathf.Sign(wy) * (wy != 0 ? 1 : 0); }
            }
            _run = kb != null && kb.leftShiftKey.isPressed;
            UpdateMouse();

            bool keys = ix != 0 || iy != 0;
            if (keys)
            {
                StopPath();
                // 화면 속도를 프레임당 정수 px에 맞춘다(가로 60px/s = 1px/프레임, 세로는 절반). 대각선 = 아이소메트릭 축 방향.
                // 이전에는 52px/s + 정규화라 프레임마다 0px·1px이 불규칙하게 섞여 끊겨 보였다.
                float k = MoveMul * Time.deltaTime;
                float dsx = ix * 60f * k, dsy = -iy * SpeedY * k;
                float dgx = _top ? dsx / 16f : (dsx / 16f + dsy / 8f) / 2f, dgy = _top ? dsy / 16f : (dsy / 8f - dsx / 16f) / 2f;
                _useAfterWalk = -1;
                _sideways = ix != 0 && iy == 0 || (ix != 0 && _sideways);
                if (iy != 0 && ix == 0) _sideways = false;
                int h = Mathf.Max(0, Height(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y)));
                var both = _pos + new Vector2(dgx, dgy);
                if (Walkable(both, h)) _pos = both;
                else if (Walkable(_pos + new Vector2(dgx, 0), h)) _pos.x += dgx;   // 벽을 따라 미끄러짐
                else if (Walkable(_pos + new Vector2(0, dgy), h)) _pos.y += dgy;
                if (ix < 0) _west = true; else if (ix > 0) _west = false;
                if (iy > 0) _north = true; else if (iy < 0) _north = false;
            }
            else FollowPath();
            PlayHero(keys || _path.Count > 0);
        }

        // ───────────────────────── 마우스 이동 ─────────────────────────

        void StopPath()
        {
            _path.Clear();
            _segDur = 0f;
            if (_goal != null) _goal.enabled = false;
        }

        /// <summary>화면의 마우스 위치 → 가리키는 칸. 높은 칸부터 검사해서 돌 단 윗면도 집힌다.</summary>
        bool PickTile(Vector2 mouse, out int gx, out int gy)
        {
            gx = gy = 0;
            float s = _scaler.scaleFactor;
            float px = Layout.UiW * s / ViewW; // 월드 1px이 화면에서 차지하는 px(줌)
            float vx = (mouse.x - (UnityEngine.Screen.width - Layout.UiW * s) / 2f) / px;
            float vy = (mouse.y - (UnityEngine.Screen.height - Layout.UiH * s) / 2f) / px;
            if (vx < 0 || vy < 0 || vx >= ViewW || vy >= ViewH) return false;
            Vector3 cam = _cam.transform.localPosition * PPU;
            float wx = cam.x + vx - ViewW / 2f, wy = cam.y + vy - ViewH / 2f;
            for (int hh = 4; hh >= 0; hh--)
            {
                float sy = -(wy - hh * 8f);
                int x = _top ? Mathf.RoundToInt(wx / 16f) : Mathf.RoundToInt((wx / 16f + sy / 8f) / 2f);
                int y = _top ? Mathf.RoundToInt(sy / 16f) : Mathf.RoundToInt((sy / 8f - wx / 16f) / 2f);
                if (At(x, y) != ' ' && GroundHeight(x, y) == hh) { gx = x; gy = y; return true; }
            }
            return false;
        }

        void PlaceMarker(SpriteRenderer m, int gx, int gy)
        {
            int hh = GroundHeight(gx, gy);
            m.transform.localPosition = Px(ToScreen(gx, gy) + new Vector2(0, Mathf.Max(0, hh) * 8f));
            m.sortingOrder = hh > 0 ? Mathf.RoundToInt(Depth(gx, gy)) * 10 + 6 : -90;
            m.enabled = true;
        }

        void UpdateMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel > 0.01f) StepZoom(+1); else if (wheel < -0.01f) StepZoom(-1);
            var mpos = mouse.position.ReadValue();
            bool tile = PickTile(mpos, out int gx, out int gy);
            bool tileThing = tile && (_things.ContainsKey(gy * _w + gx) || FoeAt(gx, gy) != null);
            if (!tileThing && LookAbove(mpos, out int lx, out int ly)) { gx = lx; gy = ly; tile = true; } // 벽·간판 그림 위
            if (!tile) { _cursor.enabled = false; return; }
            PlaceMarker(_cursor, gx, gy);
            bool look = _things.TryGetValue(gy * _w + gx, out var hov) && (hov.Kind == 'l' || hov.Kind == 't');
            if (!_top) _cursor.sprite = look ? IsoArt.CornerDiamond("cursor_look", Palette.A('W', 1f)) : IsoArt.Diamond("cursor", Palette.A('W', 0.9f), false);
            _cursor.color = look ? new Color(1f, 0.86f, 0.55f) : _things.ContainsKey(gy * _w + gx) || FoeAt(gx, gy) != null ? (Color)Palette.K('h') : Color.white; // 조사 칸 = 따뜻한 겨냥, 사람·물건 = 금색
            // 우클릭 = 이동(누르고 있으면 0.2초마다 다시 찾아 따라감), 좌클릭 = 상호작용
            bool press = mouse.rightButton.wasPressedThisFrame;
            if (press || (mouse.rightButton.isPressed && Time.unscaledTime >= _repathAt))
            {
                _repathAt = Time.unscaledTime + 0.2f;
                _useAfterWalk = -1;
                if (press && FogSay(gx, gy)) return;
                if (SetGoal(gx, gy) && press) AudioManager.Sfx("sfx_ui_click", 0.6f);
            }
            if (mouse.leftButton.wasPressedThisFrame) Interact(gx, gy);
        }

        float _fogSaidAt = -99f;

        /// <summary>
        /// 안개 속 칸을 가라고 누르면 걷는 대신 리에트가 한마디 한다(대본 4-2절).
        /// 처음은 긴 대사, 그 뒤로는 짧은 대사 — 연달아 누를 때 창이 계속 뜨지 않게 6초에 한 번만.
        /// </summary>
        bool FogSay(int gx, int gy)
        {
            if (!FogWall(gx, gy)) return false;
            StopPath();
            if (Time.unscaledTime - _fogSaidAt < 6f && State.Has(Ch1.FogSeen)) return true;
            _fogSaidAt = Time.unscaledTime;
            Face(ToScreen(gx, gy) - ToScreen(_pos.x, _pos.y));
            PlayHero(false);
            Say(Ch1.FogLine(State), "리에트");
            GameRoot.Instance.Save();
            return true;
        }

        Foe FoeAt(int gx, int gy)
        {
            foreach (var f in _foes) if ((f.Pos - new Vector2(gx, gy)).sqrMagnitude < 0.8f) return f;
            return null;
        }

        /// <summary>좌클릭: 상자·기둥·붉은 나무는 옆 칸이면 바로, 멀면 걸어가서 조사. 적을 누르면 다가간다(닿으면 전투).</summary>
        void Interact(int gx, int gy)
        {
            if (FoeAt(gx, gy) != null) { _useAfterWalk = -1; SetGoal(gx, gy); return; }
            if (MirelAt(gx, gy)) { StopPath(); Face(ToScreen(gx, gy) - ToScreen(_pos.x, _pos.y)); TalkMirel(); return; }
            if (!_things.TryGetValue(gy * _w + gx, out var th)) return;
            bool near = Mathf.Abs(_pos.x - gx) <= 1.3f && Mathf.Abs(_pos.y - gy) <= 1.3f
                        && Mathf.Abs(Mathf.Max(0, Height(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y))) - GroundHeight(gx, gy)) <= 1;
            if (!near) { if (SetGoal(gx, gy)) _useAfterWalk = gy * _w + gx; return; }
            StopPath();
            _useAfterWalk = -1;
            Vector2 d = ToScreen(gx, gy) - ToScreen(_pos.x, _pos.y);
            Face(d);
            if (th.Kind == 'n' && VillageShop(th)) return;
            if (th.Kind == 'n' && LootBuyer(th)) return;
            if (th.Kind == 'n') { TalkNpc(th); return; }
            if (th.Kind == 'b') { UseBoard(); return; }
            if (th.Kind == 'h') { UseFurniture(th.Id); return; }
            if (th.Kind == 'r')
            {
                // 쉬는 곳(숲의 모닥불): HP 가득. 집 침대와 같다.
                State.Rest();
                AudioManager.SfxOr("sfx_sleep", "sfx_heal", 0.7f);
                _dlg.Play(new[] { th.Id }, () => { Toast(StoryDb.Text("ch1_note_rest", "한숨 돌렸다. HP가 가득 찼다"), BannerKind.Reward); RefreshHud(); GameRoot.Instance.Save(); }, "리에트", TalkAuto);
                return;
            }
            if (th.Kind == 'k') { TakePick(th, gy * _w + gx); return; }
            if (th.Kind == 't' && (th.Id.StartsWith("ch3_", System.StringComparison.Ordinal) || th.Id.StartsWith("sq3_", System.StringComparison.Ordinal))) { UseTrace3(th); return; }
            if (th.Kind == 't') { UseTrace(th); return; }
            if (th.Kind == 'l' && Look3(th)) return;
            if (th.Kind == 'l') { State.Flags.Add(LookedPrefix + th.Id); _dlg.Play(new[] { th.Id }, null, null, TalkAuto); return; } // 읽은 조사 대상은 별을 흐리게(14-2)
            // 문구: Docs/STORY/04_ch1_script.md 4절. 재화 = 은화(단위 닢).
            if (th.Kind == 'C')
            {
                if (th.Used) _dlg.Play(new[] { "ch1_look_chest_empty" }, null, null, TalkAuto);
                else
                {
                    int got = State.OpenChest(ChestFlag(gx, gy), GameRoot.Instance.FieldRng);
                    th.Used = true;
                    th.Sr.color = OpenedTint;
                    AudioManager.Sfx("sfx_card_place");
                    AudioManager.SfxOr("sfx_chest_open", "sfx_card_place");
                    Toast(StoryDb.Text("ch1_note_chest", $"은화 {got}닢을 얻었다", got), BannerKind.Reward);
                    RefreshHud();
                    GameRoot.Instance.Save();
                }
            }
            else if (th.Kind == 'P') _dlg.Play(new[] { "ch1_look_pillar" }, null, null, TalkAuto);
            else _dlg.Play(new[] { "ch1_look_redtree" }, null, null, TalkAuto);
        }

        static string NpcName(string id) => id == "moa" ? "모아" : id == "dowin" ? "도윈" : id == "torben" ? "토르벤" : id == "mina" ? "미나"
                                          : id == "stall" ? "보로" : id == "helda" ? "헬다" : id == "guruk" ? "구룩" : id == "mirel" ? "미렐"
                                          : id == "woodcutter" ? "나무꾼" : id == "shepherd" ? "양치기 할멈" : id == "engraver" ? "미렐" : null;

        // ───────────────────────── 2장(Model/Ch2.cs) ─────────────────────────

        void Note(string id, string fallback, BannerKind kind, int n = 0) => Toast(StoryDb.Text(id, fallback, n), kind);

        void TalkNpc2(Thing th)
        {
            var talk = Ch2.TalkTo(th.Id, State);
            if (talk.Lines.Count == 0) return;
            string ev = talk.Event;
            _dlg.Play(talk.Lines, () =>
            {
                if (ev == "guruk_met")
                {
                    State.Flags.Add(Ch2.GurukMet);
                    Note("ch2_goal_home", "집에 가서 쉬기", BannerKind.Progress);
                }
                else if (ev == "ch2_accept" && Ch2.Accept(State))
                {
                    AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
                    Note("ch2_note_accept", "의뢰 수락: 나무꾼 실종 수색", BannerKind.Accept);
                }
                else if (ev == "ch2_report")
                {
                    int got = Ch2.Report(State);
                    AudioManager.SfxOr("sfx_chapter_end", "sfx_quest_report", 0.8f);
                    Toast(StoryDb.Text("ch2_note_report", $"의뢰 완료: 은화 {got}닢", got), BannerKind.Reward);
                    _hud.EndCard(StoryDb.Text("ch2_end_card_1", "2장 끝"), StoryDb.Text("ch2_end_card_2", ""), TalkAuto);
                }
                else if (ev == "ch2_hut")
                {
                    Ch2.FindWoodcutter(State);
                    Note("ch2_note_done", "나무꾼을 찾았다", BannerKind.Done);
                }
                else if (ev == "rest")
                {
                    State.Rest();
                    AudioManager.SfxOr("sfx_sleep", "sfx_heal", 0.7f);
                    Note("ch1_note_rest", "한숨 돌렸다. HP가 가득 찼다", BannerKind.Reward);
                }
                else if (ev != null && ev.StartsWith("side:", System.StringComparison.Ordinal) && Ch2.TakeSide(State, ev.Substring(5)))
                {
                    AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.6f);
                    Note("sq2_note_accept", "곁가지 의뢰를 맡았다", BannerKind.Accept);
                }
                else if (ev != null && ev.StartsWith("reward:", System.StringComparison.Ordinal))
                {
                    string note = Ch2.SideReward(State, ev.Substring(7));
                    if (note != null) { AudioManager.SfxOr("sfx_side_done", "sfx_victory", 0.6f); Note(note, "보상을 받았다", BannerKind.Reward); }
                }
                else if (ev != null && ev.StartsWith("shop:", System.StringComparison.Ordinal))
                    _shop.Open(ev.Substring(5), State, () => { RefreshHud(); GameRoot.Instance.Save(); });
                RefreshHud();
                GameRoot.Instance.Save();
            }, NpcName(th.Id), TalkAuto);
        }

        /// <summary>흔적(06 3-1): 조사 문구 → 찾음 알림. 둘 다면 "흔적이 옛 회랑을 가리킨다" + 리에트 한마디.</summary>
        void UseTrace(Thing th)
        {
            int n = th.Id == "ch2_trace2" ? 2 : 1;
            if (State.Has(th.Id)) { _dlg.Play(new[] { $"ch2_trace{n}_look" }, null, null, TalkAuto); return; }
            if (Ch2.StepOf(State) != Ch2.Step.Search) { _dlg.Play(new[] { $"ch2_trace{n}_look" }, null, null, TalkAuto); return; }
            _dlg.Play(new[] { $"ch2_trace{n}_look", $"ch2_trace{n}_r" }, () =>
            {
                bool both = Ch2.FindTrace(State, n);
                if (th.Sr != null) th.Sr.color = OpenedTint;
                AudioManager.SfxOr("sfx_pick", "sfx_card_place", 0.7f);
                Note($"ch2_note_trace_{n}", n == 1 ? "흔적을 찾았다: 박힌 도끼" : "흔적을 찾았다: 걸린 모자", BannerKind.Progress);
                if (both)
                {
                    Note("ch2_note_trace_done", "흔적이 옛 회랑을 가리킨다", BannerKind.Done);
                    _dlg.Play(new[] { "ch2_trace_done_r" }, null, "리에트", TalkAuto);
                }
                RefreshHud();
                GameRoot.Instance.Save();
            }, null, TalkAuto);
        }

        /// <summary>1장 끝 → 지부장실: 헬다 이야기(06 8-1) → 룬 각인 받음 → 2장 시작.</summary>
        IEnumerator OfficeScene()
        {
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            var ids = new List<string>();
            for (int i = 1; i <= 15; i++) if (StoryDb.Get("ch2_office_" + i) != null) ids.Add("ch2_office_" + i);
            if (ids.Count > 0) yield return TalkCo(ids.ToArray());
            Ch2.StartChapter(State);
            // 룬 각인 카드를 받는 순간(사용자 11-27 "룬 효과"): 리에트 머리 위에 카드 획득(fx_card_get) + 룬이 새겨지는 빛(fx_rune)
            AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.8f);
            var card = HeroFx("fx_card_get", "appear", new Vector2(0, 44), 6, "loop");
            yield return new WaitForSeconds(0.35f);
            AudioManager.SfxOr("sfx_rune", "sfx_card_place", 0.7f);
            HeroFx("fx_rune", "play", new Vector2(0, 44), 7, null);
            Note("ch2_note_rune", "카드를 받았다: 룬 각인", BannerKind.Item);
            yield return new WaitForSeconds(1.3f);
            if (card != null) Destroy(card);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        /// <summary>리에트 위(dy px)에 이펙트 한 번(끝나면 지움). then = 끝난 뒤 이어서 돌 태그(있으면 지우지 않고 남김 → 부른 쪽이 Destroy).</summary>
        GameObject HeroFx(string name, string tag, Vector2 dyPx, int orderAdd, string then)
        {
            var set = GameAssets.Instance.Anim(name);
            if (set == null || _heroSr == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(_world, false); // 지도 좌표(Put과 같은 기준): 리에트가 선 칸 + 높이 + dy
            int gh = Mathf.Max(0, GroundHeight(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y)));
            go.transform.localPosition = Px(ToScreen(_pos.x, _pos.y) + new Vector2(0, gh * 8) + dyPx);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = _heroSr.sortingOrder + orderAdd;
            var anim = go.AddComponent<SpriteAnimator>();
            anim.SetSet(set);
            if (set.Get(tag) == null) tag = set.clips.Count > 0 ? set.clips[0].tag : null;
            if (tag == null) { Destroy(go); return null; }
            if (then != null && set.Get(then) != null) anim.Play(tag, loop: false, next: then);
            else anim.Play(tag, loop: false, onDone: () => { if (go != null) Destroy(go); });
            return go;
        }

        IEnumerator AfterCh1Card()
        {
            yield return new WaitForSeconds(TalkAuto > 0f ? 2.5f : 4.5f);
            GameRoot.Instance.Travel("guild_office", 4, 3);
        }

        /// <summary>NPC에게 말 걸기: 의뢰 단계에 맞는 대사(Ch1) → 끝난 뒤 사건(보고·도윈 이동).</summary>
        void TalkNpc(Thing th)
        {
            if (Ch3.Active(State)) { TalkNpc3(th); return; }
            if (Ch2.Active(State)) { TalkNpc2(th); return; }
            if (TalkNpcTower2(th)) return; // 탑 출근판 2부(대본 09 10·11절)
            if (TalkNpcTower(th)) return; // 탑 출근판 1장(대본 08 4·7절)
            var talk = Ch1.TalkTo(th.Id, State);
            if (talk.Lines.Count == 0) return;
            if (talk.Event == "report") { StartCoroutine(Ch1Ending(th)); return; } // 1장 끝: 헬다 등장 장면(대본 5-3절)
            _dlg.Play(talk.Lines, () =>
            {
                if (talk.Event == "dowin_run") Toast(StoryDb.Text("ch1_note_bullet", "부싯돌 각인탄을 맡았다"), BannerKind.Item);
                if (talk.Event == "dowin_run" && th.Data != null && th.Data.altX >= 0)
                {
                    // 도윈이 숲 문으로 뛰어감: 자리만 옮긴다(달리는 연출은 나중에)
                    _blocked.Remove(th.Data.y * _w + th.Data.x);
                    _things.Remove(th.Data.y * _w + th.Data.x);
                    int key = th.Data.altY * _w + th.Data.altX;
                    _things[key] = th;
                    _blocked.Add(key);
                    Vector2 foot = ToScreen(th.Data.altX, th.Data.altY) + new Vector2(0, _top ? -6 : -3);
                    th.Sr.transform.localPosition = StandPos(th.Sr.sprite, foot);
                    th.Sr.sortingOrder = Mathf.RoundToInt(Depth(th.Data.altX, th.Data.altY)) * 10 + 6;
                }
                else if (talk.Event == "side_accept")
                {
                    AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.6f);
                    Toast(StoryDb.Text("sq_note_accept", "곁가지 의뢰를 맡았다"), BannerKind.Accept);
                }
                else if (talk.Event == "sq_torben_reward" || talk.Event == "sq_mina_reward")
                {
                    string note = Ch1.SideReward(talk.Event, State);
                    if (note != null) { AudioManager.SfxOr("sfx_side_done", "sfx_victory", 0.6f); Toast(StoryDb.Text(note, "보상을 받았다"), BannerKind.Reward); }
                }
                else if (talk.Event != null && talk.Event.StartsWith("shop:", System.StringComparison.Ordinal))
                    _shop.Open(talk.Event.Substring(5), State, () => { RefreshHud(); GameRoot.Instance.Save(); });
                RefreshHud();
                GameRoot.Instance.Save();
            }, NpcName(th.Id), TalkAuto);
        }

        // ───────────────────────── 1장 끝 장면(대본 5-3절) ─────────────────────────

        IEnumerator TalkCo(params string[] ids)
        {
            bool done = false;
            _dlg.Play(ids, () => done = true, null, TalkAuto);
            while (!done) yield return null;
        }

        /// <summary>연출 중(_busy)에 리에트를 그 칸으로 걷게 한다.</summary>
        IEnumerator WalkHeroTo(int x, int y)
        {
            if ((_pos - new Vector2(x, y)).sqrMagnitude < 0.05f || !SetGoal(x, y)) yield break;
            _goal.enabled = false;
            while (_path.Count > 0) { FollowPath(); PlayHero(true); yield return null; }
            PlayHero(false);
        }

        /// <summary>등장인물 그림을 칸에서 칸으로 옮긴다(걷기 그림이 없는 NPC: 한 걸음마다 1px 오르내림). tag = 가는 동안의 그림, flip = 좌우 뒤집기.</summary>
        IEnumerator WalkActor(SpriteRenderer sr, Vector2 from, Vector2 to, float seconds, string tag, bool flip, float fadeFrom = 1f, float fadeTo = 1f)
        {
            var an = sr.GetComponent<SpriteAnimator>();
            if (an != null && an.Has(tag) && an.CurrentTag != tag) an.Play(tag, loop: true);
            sr.flipX = flip;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Vector2 p = Vector2.Lerp(from, to, t / seconds);
                int bob = (int)(t / 0.16f) % 2;
                sr.transform.localPosition = StandPos(sr.sprite, ToScreen(p.x, p.y) + new Vector2(0, -3 + bob));
                sr.sortingOrder = Mathf.RoundToInt(Depth(p.x, p.y) * 10f) + 6;
                if (fadeFrom != 1f || fadeTo != 1f) sr.color = new Color(1f, 1f, 1f, Mathf.Lerp(fadeFrom, fadeTo, t / seconds)); // 문을 드나들 때(12-08)
                if (bob == 1 && (int)((t - Time.deltaTime) / 0.16f) % 2 == 0) AudioManager.SfxOr("sfx_helda_step", "sfx_ui_hover", 0.5f);
                yield return null;
            }
            sr.transform.localPosition = StandPos(sr.sprite, ToScreen(to.x, to.y) + new Vector2(0, -3));
            sr.sortingOrder = Mathf.RoundToInt(Depth(to.x, to.y) * 10f) + 6;
            if (fadeFrom != 1f || fadeTo != 1f) sr.color = new Color(1f, 1f, 1f, fadeTo);
        }

        /// <summary>제자리에서 돌아선다(tag 그림 · flip).</summary>
        static void TurnActor(SpriteRenderer sr, string tag, bool flip)
        {
            var an = sr.GetComponent<SpriteAnimator>();
            if (an != null && an.Has(tag) && an.CurrentTag != tag) an.Play(tag, loop: true);
            sr.flipX = flip;
        }

        /// <summary>
        /// 1장 끝: 보고 대사 → 지부장실 문이 열리고 헬다가 걸어 나와 리에트 옆에 멈춤 → "그거, 오르딘이 찾던 거다." → 헬다가 들어가고 리에트가 뒤따름 → 암전 → 장 끝 카드.
        /// 길드 홀(1장부터 모아는 홀 안, 11-27): 리에트 = 카운터 앞 (7,2) · 문 = 오른쪽 벽 (9,0)(문이 열리고 문간에서 나타남) → (9,1) → 리에트 옆 (8,1).
        /// 12-08 사용자: 예전엔 모른힐 자리(모아 기준 두 칸 뒤)를 그대로 써서 홀에선 헬다가 벽 뒤에서 걸어 나왔다.
        /// </summary>
        IEnumerator Ch1Ending(Thing moa)
        {
            _busy = true;
            StopPath();
            int mx = moa.Data != null ? moa.Data.x : 22, my = moa.Data != null ? moa.Data.y : 11;
            bool hall = MapName == "guild_hall" && _officeDoor != null;
            Vector2 door, mid, stop, hero;
            if (hall) { door = new Vector2(OfficeDoorX, 0); mid = new Vector2(OfficeDoorX, 1); stop = new Vector2(OfficeDoorX - 1, 1); hero = new Vector2(OfficeDoorX - 2, 2); }
            else { door = new Vector2(mx, my - 2); mid = new Vector2(mx + 1, my - 2); stop = new Vector2(mx + 1, my - 1); hero = new Vector2(mx + 1, my); } // 옛 모른힐 자리
            yield return WalkHeroTo((int)hero.x, (int)hero.y); // 창구 앞 정해진 자리로
            Face(ToScreen(mx, my) - ToScreen(_pos.x, _pos.y));
            PlayHero(false);
            yield return TalkCo("ch1_moa_done_1", "ch1_moa_done_2", "ch1_moa_done_3", "ch1_moa_done_4", "ch1_end_1", "ch1_end_2");

            // 지부장실 문이 열린다 → 리에트가 돌아본다 → 헬다가 문간에서 걸어 나온다
            AudioManager.SfxOr("sfx_door", "sfx_area_enter", 0.8f);
            SetOfficeDoor(true);
            Face(ToScreen(door.x, door.y) - ToScreen(_pos.x, _pos.y));
            PlayHero(false);
            yield return new WaitForSeconds(0.6f);
            var a = GameAssets.Instance;
            var set = a.Anim("npc_helda");
            var helda = Stand("Npc_helda", set != null ? set.defaultSprite : IsoArt.Person("helda"), (int)door.x, (int)door.y, 0);
            if (set != null) helda.gameObject.AddComponent<SpriteAnimator>().SetSet(set, set.Get("idle_se") != null ? "idle_se" : null);
            if (hall)
            {
                helda.color = new Color(1f, 1f, 1f, 0f);
                yield return WalkActor(helda, door + new Vector2(0, -0.5f), door, 0.45f, "idle_se", true, 0f, 1f); // 문간(벽 선) → 문 앞: 어둠에서 걸어 나옴
                yield return WalkActor(helda, door, mid, 0.6f, "idle_se", true);   // 문 앞 → 한 칸 앞(화면 왼쪽 아래)
                yield return WalkActor(helda, mid, stop, 0.6f, "idle_n", true);    // → 리에트 옆(화면 왼쪽 위)
                TurnActor(helda, "idle_se", true);                                  // 리에트 쪽(왼쪽)으로 돌아선다
            }
            else
            {
                yield return WalkActor(helda, door, mid, 0.7f, "idle_se", false);
                yield return WalkActor(helda, mid, stop, 0.7f, "idle_se", true);
            }
            Face(ToScreen(stop.x, stop.y) - ToScreen(_pos.x, _pos.y));
            PlayHero(false);
            yield return new WaitForSeconds(0.3f);
            yield return TalkCo("ch1_end_3", "ch1_end_4");
            yield return new WaitForSeconds(TalkAuto > 0f ? 0.3f : 1.6f); // 빈 패를 집지 않고 내려다본다(대화창 없는 정적)
            yield return TalkCo("ch1_end_5", "ch1_end_6", "ch1_end_7");

            // 헬다가 돌아서 지부장실로 들어가고 리에트가 뒤따른다
            if (hall)
            {
                yield return WalkActor(helda, stop, mid, 0.6f, "idle_se", false);  // 화면 오른쪽 아래
                yield return WalkActor(helda, mid, door, 0.6f, "idle_n", false);   // 문 앞(화면 오른쪽 위)
                yield return WalkActor(helda, door, door + new Vector2(0, -0.5f), 0.4f, "idle_n", false, 1f, 0f); // 문간 어둠 속으로
            }
            else
            {
                yield return WalkActor(helda, stop, mid, 0.7f, "idle_n", false);
                yield return WalkActor(helda, mid, door, 0.7f, "idle_n", true);
            }
            Destroy(helda.gameObject);
            yield return WalkHeroTo((int)mid.x, (int)mid.y);
            AudioManager.SfxOr("sfx_door", "sfx_area_enter", 0.8f);
            yield return new WaitForSeconds(0.4f);

            int got = State.ReportQuest();
            State.Flags.Add(Ch1.Ended);
            AudioManager.SfxOr("sfx_chapter_end", "sfx_quest_report", 0.8f);
            Toast(StoryDb.Text("ch1_note_report", $"의뢰 완료: 은화 {got}닢", got), BannerKind.Reward);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
            if (TwOn) { GameRoot.Instance.Travel("guild_office", 4, 3); yield break; } // 탑 출근판: 지부장실 장면 뒤에 장 끝 카드(대본 08 8-2)
            // 장 끝 카드: 암전 → "1장 「출근」 끝" / "2장 「빈 패」" → 다시 필드
            _hud.EndCard(StoryDb.Text("ch1_end_card_1", "1장 끝"), StoryDb.Text("ch1_end_card_2", ""), TalkAuto);
            StartCoroutine(AfterCh1Card()); // 장 카드 뒤 → 지부장실(2장 [A])
        }

        /// <summary>의뢰 게시판: 의뢰서(양피지)를 연다. 수락 전이면 [수락]/[닫기], 받은 뒤면 도장이 찍힌 채 [확인].</summary>
        void UseBoard()
        {
            if (Ch3.Active(State)) { OpenBoard3(); return; }
            if (Ch2.Active(State)) { UseBoard2(); return; }
            var q = State.Quest;
            if (q == null) return;
            if (TwOn && q.Stage == QuestStage.Offered) { _dlg.Play(new[] { "ch1_look_board_old", "ch1_look_board_old_r" }, null, null, TalkAuto); return; } // 의뢰는 모아가 창구에서
            string[] body = { StoryDb.Text("ch1_sheet_1"), StoryDb.Text("ch1_sheet_2"), StoryDb.Text("ch1_sheet_3") };
            bool accepted = q.Stage != QuestStage.Offered;
            _hud.OpenSheet("시작의 숲", q.Title, body, $"보수: 은화 {q.RewardSilver}닢", "모른힐 지부 · 모아", accepted, () =>
            {
                if (!q.Accept()) return;
                _hud.Stamp();
                AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
                Toast(StoryDb.Text("ch1_note_accept", "의뢰 수락: " + q.Title), BannerKind.Accept);
                RefreshHud();
                GameRoot.Instance.Save();
            });
            if (!accepted && DebugAutomation.Arg("-cdAskAuto") != null) StartCoroutine(AutoAccept());
        }

        /// <summary>2장 게시판(06 16-2): 1일째는 조사 문구, 2일째는 본 의뢰서(수락은 모아에게) → 다시 보면 작은 의뢰 4장을 맡음.</summary>
        void UseBoard2()
        {
            var st = Ch2.StepOf(State);
            if (!State.Has(Ch2.Day2)) { _dlg.Play(new[] { "ch2_look_board" }, null, null, TalkAuto); return; }
            if (Ch2.SideActive(State, Ch2.Vine) && State.Has(Ch2.Met(Ch2.Vine)))
            {
                // 덩굴 투석 고블린 퇴치 보고는 게시판에서(06 의뢰표: 의뢰처 = 게시판)
                _dlg.Play(new[] { "sq2_vine_done_1", "sq2_vine_done_2" }, () =>
                {
                    string note = Ch2.SideReward(State, Ch2.Vine);
                    if (note != null) { AudioManager.SfxOr("sfx_side_done", "sfx_victory", 0.6f); Note(note, "보상을 받았다", BannerKind.Reward); }
                    RefreshHud();
                    GameRoot.Instance.Save();
                }, null, TalkAuto);
                return;
            }
            OpenBoard2();
        }

        List<FieldHud.BoardRow> _boardRowsDebug;
        void OpenBoardRowDebug(int i) { if (_boardRowsDebug != null && i < _boardRowsDebug.Count) _boardRowsDebug[i].Open?.Invoke(); }

        /// <summary>2일째 게시판 목록: 본 의뢰서 + 작은 의뢰 4장. 줄을 누르면 그 의뢰서([수락] = 맡기), 의뢰서를 닫으면 목록으로.</summary>
        void OpenBoard2()
        {
            var rows = new List<FieldHud.BoardRow>();
            var st = Ch2.StepOf(State);
            var quest = State.Quest ?? Ch2.Woodcutter();
            bool mainTaken = st != Ch2.Step.Board;
            rows.Add(new FieldHud.BoardRow
            {
                Title = quest.Title, Reward = $"은화 {Ch2.Reward}닢",
                State = mainTaken ? "받음" : State.Has(Ch2.SheetSeen) ? "모아에게" : null,
                Open = () =>
                {
                    string[] body = { StoryDb.Text("ch2_sheet_1"), StoryDb.Text("ch2_sheet_2"), StoryDb.Text("ch2_sheet_3") };
                    _hud.OpenSheet("돌다리 너머", quest.Title, body, $"보수: 은화 {Ch2.Reward}닢", "모른힐 지부 · 모아", mainTaken || State.Has(Ch2.SheetSeen), () =>
                    {
                        if (!State.Flags.Add(Ch2.SheetSeen)) return;
                        _hud.Stamp();
                        AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
                        Note("ch2_goal_board_moa", "모아에게 의뢰서를 내밀자", BannerKind.Progress);
                        RefreshHud();
                        GameRoot.Instance.Save();
                    });
                }
            });
            foreach (var q in new[] { Ch2.Vine, Ch2.Sheep, Ch2.Cellar, Ch2.Mill })
            {
                string id = q;
                bool on = State.Has(Ch2.On(id)), done = State.Has(Ch2.Done(id));
                string reward = StoryDb.Text(id + "_sheet_3", "").Replace("보수: ", "");
                rows.Add(new FieldHud.BoardRow
                {
                    Title = StoryDb.Text(id + "_title", id), Reward = reward,
                    State = done ? "끝남" : on ? "받음" : null,
                    Open = () =>
                    {
                        string[] body = { StoryDb.Text(id + "_sheet_1", ""), StoryDb.Text(id + "_sheet_2", "") };
                        _hud.OpenSheet("작은 의뢰", StoryDb.Text(id + "_title", id), body, StoryDb.Text(id + "_sheet_3", ""), "모른힐 지부 게시판", on || done, () =>
                        {
                            if (!Ch2.TakeSide(State, id)) return;
                            _hud.Stamp();
                            AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
                            Note("sq2_note_accept", "곁가지 의뢰를 맡았다", BannerKind.Accept);
                            RefreshHud();
                            GameRoot.Instance.Save();
                        });
                    }
                });
            }
            _boardRowsDebug = rows;
            _hud.OpenBoard("게시판", rows, OpenBoard2);
        }

        /// <summary>캡처용(-cdAskAuto): [수락]을 누른 것처럼.</summary>
        IEnumerator AutoAccept()
        {
            yield return new WaitForSeconds(1.5f);
            var q = State.Quest;
            if (q != null && q.Accept())
            {
                _hud.Stamp();
                Toast(StoryDb.Text("ch1_note_accept", "의뢰 수락: " + q.Title), BannerKind.Accept);
                RefreshHud();
                GameRoot.Instance.Save();
            }
            if (DebugAutomation.Arg("-cdAskAuto") == "close") { yield return new WaitForSeconds(1.2f); _hud.CloseSheet(); }
        }

        void Face(Vector2 screenDelta)
        {
            if (screenDelta.x < -0.5f) _west = true; else if (screenDelta.x > 0.5f) _west = false;
            if (screenDelta.y > 0.5f) _north = true; else if (screenDelta.y < -0.5f) _north = false;
            _sideways = Mathf.Abs(screenDelta.x) > Mathf.Abs(screenDelta.y);
            // 8방향(아이소메트릭): 칸 축으로 걸으면 화면 대각선(2:1), 칸 대각선으로 걸으면 화면 상하좌우
            float ax = Mathf.Abs(screenDelta.x), ay = Mathf.Abs(screenDelta.y);
            if (ax > 0.5f || ay > 0.5f)
            {
                string v = screenDelta.y > 0 ? "n" : "s", h = screenDelta.x > 0 ? "e" : "w";
                _dir8 = ay < ax * 0.236f ? h : ay > ax * 1.62f ? v : v + h;
            }
        }

        float[] _pfCost; int[] _pfPrev; bool[] _pfDone;

        bool Step(int ax, int ay, int bx, int by)
        {
            int ha = Height(ax, ay), hb = Height(bx, by);
            return ha >= 0 && hb >= 0 && Mathf.Abs(ha - hb) <= 1; // 반 칸(계단)까지만 오르내림
        }

        /// <summary>(tx,ty) 또는 거기서 가장 가까운 갈 수 있는 칸까지 걸어간다.</summary>
        bool SetGoal(int tx, int ty)
        {
            // 걷는 중이면 지금 향하던 칸부터 이어서(되돌아가는 떨림 방지)
            Vector2 keep = _path.Count > 0 ? _path[0] : new Vector2(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y));
            var rev = FindPath((int)keep.x, (int)keep.y, tx, ty);
            if (rev == null) return false;
            bool walking = _path.Count > 0;
            _path.Clear();
            if (walking) _path.AddRange(rev);            // 향하던 칸(= rev[0])까지는 지금 구간 그대로
            else { _path.AddRange(rev); _segDur = 0f; }  // 서 있었으면 먼저 지금 칸 중심으로 맞춘 뒤 출발
            var last = rev[rev.Count - 1];
            PlaceMarker(_goal, (int)last.x, (int)last.y);
            _goal.sortingOrder -= 1;
            return true;
        }

        /// <summary>
        /// (sx,sy)에서 (tx,ty) 또는 거기서 가장 가까운 갈 수 있는 칸까지의 길: [시작 칸, …, 끝 칸]. 8방향, 모서리 가로지르기 금지. 시작 칸이 막혀 있으면 null.
        /// </summary>
        List<Vector2> FindPath(int sx, int sy, int tx, int ty)
        {
            if (Height(sx, sy) < 0) return null;
            if (_pfCost == null || _pfCost.Length != _w * _h) { _pfCost = new float[_w * _h]; _pfPrev = new int[_w * _h]; _pfDone = new bool[_w * _h]; }
            var cost = _pfCost; var prev = _pfPrev; var done = _pfDone;
            for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; prev[i] = -1; done[i] = false; }
            cost[sy * _w + sx] = 0f;
            var open = new SortedSet<(float c, int n)> { (0f, sy * _w + sx) }; // 비용이 가장 작은 칸부터
            while (open.Count > 0)
            {
                var min = open.Min;
                open.Remove(min);
                int cur = min.n;
                if (done[cur]) continue;
                done[cur] = true;
                int cx = cur % _w, cy = cur / _w;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= _w || ny >= _h) continue;
                    int ni = ny * _w + nx;
                    if (done[ni] || !Step(cx, cy, nx, ny)) continue;
                    bool diag = dx != 0 && dy != 0;
                    if (diag && !(Step(cx, cy, nx, cy) && Step(cx, cy, cx, ny) && Step(nx, cy, nx, ny) && Step(cx, ny, nx, ny))) continue;
                    // 걸리는 시간에 맞춘 값(축 한 칸 = 1): 아이소메트릭에서 격자 대각선은 화면 상하(dx·dy 같은 부호) 1.01, 화면 좌우 1.34. 탑다운은 1.41
                    float c = cost[cur] + (diag ? (_top ? 1.41f : dx == dy ? 1.01f : 1.34f) : 1f);
                    if (c < cost[ni]) { cost[ni] = c; prev[ni] = cur; open.Add((c, ni)); }
                }
            }
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < done.Length; i++)
            {
                if (!done[i]) continue;
                int x = i % _w, y = i / _w;
                float d = (x - tx) * (x - tx) + (y - ty) * (y - ty) + cost[i] * 0.001f;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return null;
            var rev = new List<Vector2>();
            for (int n = best; n >= 0; n = prev[n]) rev.Add(new Vector2(n % _w, n / _w));
            rev.Reverse();
            return rev;
        }

        // ───────────────────────── 표시 층(UI 좌표) ─────────────────────────
        // 길 안내 화살표·상호작용 별은 UI 그림이라 지도 위 UI 층(_marks)에 둔다(UI_SPEC 14-1·14-2). 지도 px → UI 좌표(960×540, 위가 0).

        RectTransform _marks;

        Vector2 MapToUi(Vector2 mapPx)
        {
            var w = _world.TransformPoint(new Vector3(mapPx.x / PPU, mapPx.y / PPU, 0f));
            var v = _cam.WorldToViewportPoint(w);
            return new Vector2(Mathf.Round(v.x * Layout.UiW), Mathf.Round((1f - v.y) * Layout.UiH));
        }

        /// <summary>그 칸 대상의 위 끝(지도 px): 그림이 있으면 그림 맨 위, 없으면 칸 위 24px.</summary>
        Vector2 TopOf(SpriteRenderer sr, int gx, int gy)
        {
            if (sr != null && sr.enabled)
            {
                var b = sr.bounds;
                var lo = _world.InverseTransformPoint(new Vector3(b.center.x, b.max.y, 0f));
                return new Vector2(lo.x * PPU, lo.y * PPU);
            }
            return ToScreen(gx, gy) + new Vector2(0, 24 + Mathf.Max(0, GroundHeight(gx, gy)) * 8);
        }

        Image MarkImage(string name)
        {
            var img = Ui.Image(_marks, name, null);
            img.raycastTarget = false;
            img.enabled = false;
            return img;
        }

        // ───────────────────────── 상호작용 표시(UI_SPEC 14-2) ─────────────────────────
        // 사용자: "상호작용할 수 있는 사물 같은 경우에도 표시를 해 주었으면 함".
        // 4.5칸 안의 대상(사람·조사·게시판·안 연 상자·쉬는 곳·침대·출구) 위 (cx−8, topY−16)에 ui_icons/hint, 300ms마다 0 ↔ −1.
        // 길 안내 목표에는 별 대신 화살표. 한 번 읽은 조사 대상은 α0.4. 줍는 것은 자기 "!"가 있어 뺀다.

        readonly List<Image> _hintPool = new List<Image>();
        readonly HashSet<object> _hintSeen = new HashSet<object>();
        const float HintRange = 4.5f;
        public const string LookedPrefix = "looked:";

        bool Usable(Thing th)
        {
            if (th.Kind == 'k') return false;                       // 줍는 것: 자기 표시가 있다
            if (th.Kind == 'C') return !th.Used;                    // 연 상자는 빼고
            if (th.Kind == 'h') return th.Id == "home_bed" || StoryDb.Get("home_look_" + th.Id.Substring("home_".Length)) != null;
            return true;                                            // 사람 · 게시판 · 조사 지점 · 기둥 · 붉은 나무 · 쉬는 곳
        }

        void UpdateHints(bool hidden)
        {
            int used = 0;
            _hintSeen.Clear();
            var hint = GameAssets.Instance.Icon("hint");
            int bob = (int)(Time.unscaledTime / 0.3f) % 2 == 0 ? 0 : -1;
            int guideCell = _guideShown ? Mathf.RoundToInt(_guideCell.y) * _w + Mathf.RoundToInt(_guideCell.x) : -1;
            void Show(Vector2 topMap, float alpha)
            {
                if (used >= _hintPool.Count) _hintPool.Add(MarkImage("Hint"));
                var img = _hintPool[used++];
                img.sprite = hint;
                img.enabled = hint != null;
                img.color = new Color(1f, 1f, 1f, alpha);
                var u = MapToUi(topMap);
                Ui.PlaceSprite(img, (int)u.x - 8, (int)u.y - 16 + bob, 16, 16);
            }
            if (!hidden && hint != null)
            {
                foreach (var kv in _things)
                {
                    var th = kv.Value;
                    if (!Usable(th)) continue;
                    if (th.Kind == 'l' || th.Kind == 't') continue;          // 조사 칸·흔적: 별 대신 바닥에서 티끌이 피어오른다(UpdateLooks)
                    int gx = kv.Key % _w, gy = kv.Key / _w;
                    if ((new Vector2(gx, gy) - _pos).sqrMagnitude > HintRange * HintRange) continue;
                    if (kv.Key == guideCell) continue;                       // 길 안내 목표: 화살표가 대신
                    object key = th.Sr != null ? (object)th.Sr : th;         // 여러 칸을 차지한 가구는 그림 하나에 별도 하나
                    if (!_hintSeen.Add(key)) continue;
                    bool read = th.Kind == 'l' && State.Has(LookedPrefix + th.Id);
                    Show(TopOf(th.Sr, gx, gy), read ? 0.4f : 1f);
                }
                // 출구: 같은 곳으로 가는 칸 묶음마다 하나(가장 가까운 칸 위)
                var bestExit = new Dictionary<string, (float d, int key)>();
                foreach (var kv in _exits)
                {
                    int gx = kv.Key % _w, gy = kv.Key / _w;
                    float d = (new Vector2(gx, gy) - _pos).sqrMagnitude;
                    if (d > HintRange * HintRange) continue;
                    string to = kv.Value.to ?? "";
                    if (!bestExit.TryGetValue(to, out var b) || d < b.d) bestExit[to] = (d, kv.Key);
                }
                foreach (var b in bestExit.Values)
                {
                    if (b.key == guideCell) continue;
                    int gx = b.key % _w, gy = b.key / _w;
                    Show(ToScreen(gx, gy) + new Vector2(0, 6 + Mathf.Max(0, GroundHeight(gx, gy)) * 8), 1f);
                }
            }
            for (int i = used; i < _hintPool.Count; i++) _hintPool[i].enabled = false;
        }

        // ───────────────────────── 조사 칸(11-27 사용자 "칸과 상호작용하듯, 건물 입구와 구별되게, 필드에 녹아들게") ─────────────────────────
        // 표지판을 세우지 않는다. 조사할 칸 바닥에서 1px 티끌이 가끔 피어오르고(읽은 곳은 드물게·흐리게), 리에트가 1.6칸 안에 오면 머리 위 "…",
        // 마우스를 올리면 마름모 꼭짓점만 있는 따뜻한 겨냥 커서. 벽에 붙은 것(창문·간판·지도)은 칸 위 44px 벽 그림을 눌러도 된다.
        // 출구 = 꽉 찬 마름모 + 화살표(그대로).

        sealed class Mote { public SpriteRenderer Sr; public Vector2 From; public float Born, Life, Drift; }
        readonly List<Mote> _motes = new List<Mote>();
        readonly Dictionary<int, float> _moteNext = new Dictionary<int, float>();
        SpriteRenderer _ponder;
        static Sprite _px1, _dots3, _plus;

        /// <summary>3×3 십자 반짝(가운데 흰색, 팔은 반투명).</summary>
        static Sprite PlusSprite()
        {
            if (_plus != null) return _plus;
            var t = new Texture2D(3, 3) { filterMode = FilterMode.Point };
            for (int y = 0; y < 3; y++) for (int x = 0; x < 3; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
            t.SetPixel(1, 1, Color.white);
            foreach (var p in new[] { (0, 1), (2, 1), (1, 0), (1, 2) }) t.SetPixel(p.Item1, p.Item2, new Color(1f, 1f, 1f, 0.55f));
            t.Apply();
            return _plus = Sprite.Create(t, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), PPU);
        }

        static Sprite PxSprite(ref Sprite cache, int w, params int[] xs)
        {
            if (cache != null) return cache;
            var t = new Texture2D(w, 1) { filterMode = FilterMode.Point };
            for (int x = 0; x < w; x++) t.SetPixel(x, 0, new Color(1f, 1f, 1f, 0f));
            foreach (int x in xs) t.SetPixel(x, 0, Color.white);
            t.Apply();
            return cache = Sprite.Create(t, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f), PPU);
        }

        bool LookUnread(Thing th) => th.Kind == 'l' ? !State.Has(LookedPrefix + th.Id) : th.Kind == 't' && !State.Has(th.Id);

        void UpdateLooks(bool hidden)
        {
            float now = Time.time;
            var px = PxSprite(ref _px1, 1, 0);
            Thing near = null; float nearD = 1.6f * 1.6f;
            if (!hidden && !_top)
            {
                foreach (var kv in _things)
                {
                    var th = kv.Value;
                    if (th.Kind != 'l' && th.Kind != 't') continue;
                    int gx = kv.Key % _w, gy = kv.Key / _w;
                    float d = (new Vector2(gx, gy) - _pos).sqrMagnitude;
                    if (d > 64f) continue;
                    bool unread = LookUnread(th);
                    if (unread && d < nearD) { nearD = d; near = th; }
                    if (!_moteNext.TryGetValue(kv.Key, out float at)) { _moteNext[kv.Key] = now + UnityEngine.Random.Range(0f, 1.2f); continue; }
                    if (now < at) continue;
                    _moteNext[kv.Key] = now + (unread ? UnityEngine.Random.Range(0.35f, 0.7f) : UnityEngine.Random.Range(1.8f, 2.8f));
                    Mote m = null;
                    foreach (var o in _motes) if (!o.Sr.enabled) { m = o; break; }
                    if (m == null) { m = new Mote { Sr = Put("Mote", px, Vector2.zero, 0) }; _motes.Add(m); }
                    int hh = Mathf.Max(0, GroundHeight(gx, gy));
                    m.From = ToScreen(gx, gy) + new Vector2(UnityEngine.Random.Range(-6, 7), UnityEngine.Random.Range(-2, 3) + hh * 8);
                    m.Born = now; m.Life = UnityEngine.Random.Range(1.0f, 1.5f); m.Drift = UnityEngine.Random.Range(-2f, 2f);
                    m.Sr.sortingOrder = Mathf.RoundToInt(Depth(gx, gy)) * 10 + 7;
                    var col = th.Kind == 't' ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.97f, 0.82f);
                    m.Sr.color = new Color(col.r, col.g, col.b, 0f);
                    bool glint = unread && UnityEngine.Random.value < 0.3f;   // 셋에 하나는 십자 반짝
                    m.Sr.sprite = glint ? PlusSprite() : px;
                    m.Sr.transform.localScale = new Vector3(1f, !glint && UnityEngine.Random.value < 0.4f ? 2f : 1f, 1f);
                    m.Sr.enabled = true;
                }
            }
            foreach (var m in _motes)
            {
                if (!m.Sr.enabled) continue;
                float k = (now - m.Born) / m.Life;
                if (k >= 1f || hidden) { m.Sr.enabled = false; continue; }
                m.Sr.transform.localPosition = Px(m.From + new Vector2(m.Drift * k, 18f * k));
                var c = m.Sr.color;
                float alpha = k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f;
                m.Sr.color = new Color(c.r, c.g, c.b, 0.9f * alpha);
            }
            // 리에트 머리 위 "…"(아직 안 본 조사 칸·흔적이 1.6칸 안)
            if (_ponder == null) { _ponder = Put("Ponder", PxSprite(ref _dots3, 5, 0, 2, 4), Vector2.zero, 9000); _ponder.color = new Color(1f, 0.97f, 0.85f); }
            _ponder.enabled = near != null && !hidden && _path.Count == 0;
            if (_ponder.enabled)
            {
                var top = TopOf(_heroSr, Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y));
                int bob = (int)(Time.unscaledTime / 0.4f) % 2 == 0 ? 0 : 1;
                _ponder.transform.localPosition = Px(top + new Vector2(0, 4 + bob));
            }
        }

        /// <summary>마우스가 벽에 붙은 조사 칸 위 벽 그림(칸 중심에서 위로 44px, 좌우 10px)에 있으면 그 칸.</summary>
        bool LookAbove(Vector2 mouse, out int gx, out int gy)
        {
            gx = gy = 0;
            if (_top) return false;
            float s = _scaler.scaleFactor;
            float px = Layout.UiW * s / ViewW;
            float vx = (mouse.x - (UnityEngine.Screen.width - Layout.UiW * s) / 2f) / px;
            float vy = (mouse.y - (UnityEngine.Screen.height - Layout.UiH * s) / 2f) / px;
            if (vx < 0 || vy < 0 || vx >= ViewW || vy >= ViewH) return false;
            Vector3 cam = _cam.transform.localPosition * PPU;
            var w = new Vector2(cam.x + vx - ViewW / 2f, cam.y + vy - ViewH / 2f);
            float best = 999f; bool found = false;
            foreach (var kv in _things)
            {
                var th = kv.Value;
                if (th.Kind != 'l' || th.Sr != null) continue; // 그림이 있는 대상은 그림·칸으로 집힌다
                int x = kv.Key % _w, y = kv.Key / _w;
                var c = ToScreen(x, y) + new Vector2(0, Mathf.Max(0, GroundHeight(x, y)) * 8);
                float dx = w.x - c.x, dy = w.y - c.y;
                if (Mathf.Abs(dx) > 10f || dy < -4f || dy > 44f) continue;
                float d = Mathf.Abs(dx) + Mathf.Abs(dy) * 0.25f;
                if (d < best) { best = d; gx = x; gy = y; found = true; }
            }
            return found;
        }

        // ───────────────────────── 길 안내(UI_SPEC 14-1) ─────────────────────────
        // 따라가는 의뢰(Ch1.Tracked)의 다음 할 일까지: 목표 위 ui_guide/target(화면 밖이면 가장자리 edge_* + 곳 이름),
        // 발밑 다음 칸부터 목표까지 바닥 점 ui_guide_dot 최대 12개(on 하나가 120ms마다 먼 쪽으로, 끝에서 400ms 쉼).
        // 목표가 다른 지도에 있으면 그쪽으로 가는 출구가 목표가 된다. G = 켜고 끄기(설정 파일에 저장).

        Image _guideArrow;
        TextMeshProUGUI _guideName;
        readonly List<SpriteRenderer> _guideDots = new List<SpriteRenderer>();
        float _guideAt, _waveT;
        int _guideFrom = -1, _guideTo = -1, _guideDotCount;
        bool _guideHas, _guideShown;
        Vector2 _guideCell;
        string _guidePlace;
        const int GuideMaxDots = 12;
        static readonly Rect GuideInner = new Rect(16, 100, 928, 408); // 화면 밖 화살표가 붙는 안쪽 사각형 (16,100)~(944,508)
        static readonly string[] EdgeTags = { "edge_e", "edge_ne", "edge_n", "edge_nw", "edge_w", "edge_sw", "edge_s", "edge_se" };

        static readonly Dictionary<string, List<MapObject>> ExitCache = new Dictionary<string, List<MapObject>>();

        static List<MapObject> ExitsOf(string map)
        {
            if (ExitCache.TryGetValue(map, out var list)) return list;
            list = new List<MapObject>();
            var file = Resources.Load<TextAsset>("Maps/" + map + "_objects");
            var mf = file != null ? JsonUtility.FromJson<MapFile>(file.text) : null;
            if (mf != null && mf.objects != null) foreach (var o in mf.objects) if (o.kind == "exit") list.Add(o);
            return ExitCache[map] = list; // 조건(when)은 NextMapToward에서 지금 상태로 거른다(캐시는 상태와 무관하게)
        }

        /// <summary>이 지도에서 target 지도로 가려면 먼저 가야 하는 옆 지도(출구로 이어진 지도들을 넓이 우선으로). 길이 없으면 null.</summary>
        string NextMapToward(string target)
        {
            var from = new Dictionary<string, string> { { MapName, null } };
            var q = new Queue<string>();
            q.Enqueue(MapName);
            while (q.Count > 0)
            {
                string m = q.Dequeue();
                if (m == target)
                {
                    while (from[m] != null && from[m] != MapName) m = from[m];
                    return m;
                }
                foreach (var e in ExitsOf(m)) if (!string.IsNullOrEmpty(e.to) && When(e.when, State) && !from.ContainsKey(e.to)) { from[e.to] = m; q.Enqueue(e.to); }
            }
            return null;
        }

        /// <summary>지금 지도에서 가야 할 칸을 찾는다(여럿이면 가장 가까운 것). place = 화면 밖 화살표 옆 곳 이름(다른 지도면 "→ 지역 이름").</summary>
        bool ResolveGuide(out Vector2 cell, out string place)
        {
            cell = default; place = null;
            if (_tower) return false; // 탑 안: 길 안내 대신 갈래 칸 표시
            var wp = Ch3.Active(State) ? Ch3Waypoint() : Ch2.Active(State) ? Ch2Waypoint() : Ch1.CurrentWaypoint(State);
            if (wp == null) return false;
            float best = float.MaxValue;
            bool found = false;
            void Offer(float x, float y, ref Vector2 c) { float d = (new Vector2(x, y) - _pos).sqrMagnitude; if (d < best) { best = d; c = new Vector2(x, y); found = true; } }
            if (wp.Map != MapName)
            {
                string next = NextMapToward(wp.Map);
                if (next == null) return false;
                foreach (var kv in _exits) if (kv.Value.to == next) Offer(kv.Key % _w, kv.Key / _w, ref cell);
                string an = AreaName(next);
                place = string.IsNullOrEmpty(an) ? null : "→ " + an;
                return found;
            }
            if (wp.Kind == "exit") // 그 지도로 가는 출구(예: 탑 입구 = start_forest)
            {
                foreach (var kv in _exits) if (kv.Value.to == wp.Id) Offer(kv.Key % _w, kv.Key / _w, ref cell);
                return found;
            }
            if (wp.Kind == "foe")
            {
                foreach (var f in _foes) if (f.Flag == "foe:" + wp.Id) Offer(f.Pos.x, f.Pos.y, ref cell);
                return found;
            }
            char kind = wp.Kind == "npc" ? 'n' : wp.Kind == "board" ? 'b' : wp.Kind == "trace" ? 't' : wp.Kind == "furn" ? 'h' : 'k';
            foreach (var kv in _things)
                if (kv.Value.Kind == kind && (wp.Id == null || kv.Value.Id == wp.Id)) Offer(kv.Key % _w, kv.Key / _w, ref cell);
            return found;
        }

        /// <summary>2장 길 안내: 본 의뢰가 끝났으면 맡은 곁가지.</summary>
        Ch1.Waypoint Ch2Waypoint()
        {
            var wp = Ch2.MainWaypoint(State);
            if (wp != null) return wp;
            foreach (var q in Ch2.Sides) { var w = Ch2.SideWaypoint(State, q); if (w != null) return w; }
            return null;
        }

        /// <summary>R: 길 안내가 가리키는 칸(또는 가장 가까운 갈 수 있는 칸)까지 걷는다. 안내가 꺼져 있어도 목표는 계산한다.</summary>
        void AutoWalkToGuide()
        {
            if (_top || !ResolveGuide(out var cell, out _)) { AudioManager.SfxOr("sfx_ui_error", "sfx_card_return", 0.6f); return; }
            int tx = Mathf.RoundToInt(cell.x), ty = Mathf.RoundToInt(cell.y);
            if (SetGoal(tx, ty)) AudioManager.SfxOr("sfx_ui_click", "sfx_card_place", 0.5f);
            else AudioManager.SfxOr("sfx_ui_error", "sfx_card_return", 0.6f);
        }

        void HideGuide()
        {
            if (_guideArrow != null) _guideArrow.enabled = false;
            if (_guideName != null) _guideName.gameObject.SetActive(false);
            foreach (var d in _guideDots) d.enabled = false;
            _guideFrom = _guideTo = -1;
            _guideShown = false;
        }

        /// <summary>안내 표시를 갱신한다. frozen = 대화·창이 떠 있음(그대로 두고 물결만 멈춤).</summary>
        void UpdateGuide(bool hidden, bool frozen)
        {
            if (_top || hidden || _titleMode || !GameSettings.Guide) { HideGuide(); return; }
            if (Time.unscaledTime >= _guideAt)
            {
                _guideAt = Time.unscaledTime + 0.35f;
                _guideHas = ResolveGuide(out _guideCell, out _guidePlace);
            }
            if (!_guideHas) { HideGuide(); return; }
            _guideShown = true;
            int tx = Mathf.RoundToInt(_guideCell.x), ty = Mathf.RoundToInt(_guideCell.y);
            if (_guideArrow == null)
            {
                _guideArrow = MarkImage("GuideArrow");
                _guideName = Ui.Outline4(Ui.Text(_marks, "GuidePlace", "", Ui.Tiny, Palette.K('C'), TextAlignmentOptions.MidlineRight));
                _guideName.raycastTarget = false;
                var off = GameAssets.Instance.Sprite("ui_guide_dot/off") ?? IsoArt.GuideDot();
                for (int i = 0; i < GuideMaxDots; i++) { var d = Put("GuideDot", off, Vector2.zero, -88); d.enabled = false; _guideDots.Add(d); }
            }

            // 목표 위 끝(UI): 사람·적·게시판은 그림 맨 위, 그 밖은 칸 위
            SpriteRenderer tsr = null;
            if (_things.TryGetValue(ty * _w + tx, out var th) && th.Kind != 'k') tsr = th.Sr;
            var foe = FoeAt(tx, ty);
            if (foe != null) tsr = foe.Sr;
            var top = MapToUi(tsr != null ? TopOf(tsr, tx, ty) : ToScreen(tx, ty) + new Vector2(0, 10 + Mathf.Max(0, GroundHeight(tx, ty)) * 8));
            bool on400 = (int)(Time.unscaledTime / 0.4f) % 2 == 1;
            if (GuideInner.Contains(top))
            {
                _guideArrow.sprite = GameAssets.Instance.Sprite("ui_guide/target") ?? IsoArt.GuideArrow();
                _guideArrow.enabled = true;
                Ui.PlaceSprite(_guideArrow, (int)top.x - 8, (int)top.y - 20 + (on400 ? -2 : 0), 16, 16);
                _guideName.gameObject.SetActive(false);
            }
            else
            {
                // 화면 가운데(480,270)에서 목표로 그은 선이 안쪽 사각형과 만나는 곳
                var c = new Vector2(480, 270);
                var d = top - c;
                float t = 1f;
                if (d.x > 0.01f) t = Mathf.Min(t, (GuideInner.xMax - c.x) / d.x); else if (d.x < -0.01f) t = Mathf.Min(t, (GuideInner.xMin - c.x) / d.x);
                if (d.y > 0.01f) t = Mathf.Min(t, (GuideInner.yMax - c.y) / d.y); else if (d.y < -0.01f) t = Mathf.Min(t, (GuideInner.yMin - c.y) / d.y);
                var p = c + d * t;
                float ang = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg; // 화면 위가 +
                int oct = Mathf.RoundToInt(((ang % 360f) + 360f) % 360f / 45f) % 8;
                var dir = new Vector2(Mathf.Cos(oct * 45f * Mathf.Deg2Rad), -Mathf.Sin(oct * 45f * Mathf.Deg2Rad));
                var push = on400 ? new Vector2(Mathf.Round(dir.x), Mathf.Round(dir.y)) : Vector2.zero;
                _guideArrow.sprite = GameAssets.Instance.Sprite("ui_guide/" + EdgeTags[oct]) ?? IsoArt.GuideArrow();
                _guideArrow.enabled = true;
                int ax = Mathf.RoundToInt(p.x) - 8, ay = Mathf.RoundToInt(p.y) - 8;
                Ui.PlaceSprite(_guideArrow, ax + (int)push.x, ay + (int)push.y, 16, 16);
                bool named = !string.IsNullOrEmpty(_guidePlace);
                _guideName.gameObject.SetActive(named);
                if (named)
                {
                    _guideName.text = _guidePlace;
                    bool right = dir.x > 0.5f, left = dir.x < -0.5f;
                    _guideName.alignment = right ? TextAlignmentOptions.MidlineRight : left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
                    if (right) _guideName.rectTransform.Place(ax - 64, ay + 20, 60, 10);
                    else if (left) _guideName.rectTransform.Place(ax + 20, ay + 20, 60, 10);
                    else if (dir.y < 0) _guideName.rectTransform.Place(ax - 22, ay + 20, 60, 10); // 위쪽 화살표: 아래에
                    else _guideName.rectTransform.Place(ax - 22, ay - 12, 60, 10);               // 아래쪽 화살표: 위에
                }
            }

            // 바닥 점: 리에트가 칸을 옮겼거나 목표가 바뀌었을 때만 길을 다시 찾는다. 목표와 1칸 안이면 숨김
            int from = Mathf.RoundToInt(_pos.y) * _w + Mathf.RoundToInt(_pos.x), to = ty * _w + tx;
            bool near = Mathf.Abs(from % _w - tx) <= 1 && Mathf.Abs(from / _w - ty) <= 1;
            if (near) { foreach (var dd in _guideDots) dd.enabled = false; _guideFrom = from; _guideTo = to; _guideDotCount = 0; return; }
            if (from != _guideFrom || to != _guideTo)
            {
                _guideFrom = from; _guideTo = to;
                var path = FindPath(from % _w, from / _w, tx, ty);
                int n = 0;
                if (path != null)
                    for (int i = 1; i < path.Count && n < GuideMaxDots; i++) // 발밑 칸은 빼고
                    {
                        int gx = (int)path[i].x, gy = (int)path[i].y;
                        var dot = _guideDots[n++];
                        int hh = Mathf.Max(0, GroundHeight(gx, gy));
                        dot.transform.localPosition = Px(ToScreen(gx, gy) + new Vector2(0, hh * 8));
                        dot.sortingOrder = hh > 0 ? Mathf.RoundToInt(Depth(gx, gy)) * 10 + 6 : -88;
                        dot.enabled = true;
                    }
                for (int i = n; i < _guideDots.Count; i++) _guideDots[i].enabled = false;
                _guideDotCount = n;
            }
            // 물결: on 하나가 120ms마다 먼 쪽으로, 끝에 닿으면 400ms 쉬고 다시(대화·창 중에는 멈춤)
            if (!frozen) _waveT += Time.unscaledDeltaTime;
            Sprite onS = GameAssets.Instance.Sprite("ui_guide_dot/on"), offS = GameAssets.Instance.Sprite("ui_guide_dot/off") ?? IsoArt.GuideDot();
            float cycle = _guideDotCount * 0.12f + 0.4f;
            int wave = _guideDotCount > 0 ? (int)((_waveT % cycle) / 0.12f) : -1;
            for (int i = 0; i < _guideDotCount; i++) _guideDots[i].sprite = i == wave && onS != null ? onS : offS;
        }

        /// <summary>따라갈 의뢰를 바꾼다(HUD의 의뢰 줄을 누름).</summary>
        void TrackQuest(string key)
        {
            if (!Ch1.Track(State, key)) return;
            if (!GameSettings.Guide) { GameSettings.Guide = true; GameSettings.Save(); } // 고르면 안내도 켠다
            AudioManager.SfxOr("sfx_target", "sfx_ui_click", 0.7f);
            _guideAt = 0f; _guideFrom = -1;
            RefreshHud();
            GameRoot.Instance.Save();
        }

        const float CardinalSpeedX = 90f, CardinalSpeedY = 60f; // 화면 좌우·상하로 걸을 때의 속도(px/s)
        /// <summary>걷기 배율(11-27 사용자 "이동이 너무 번거롭다"): ×1.5 = 프레임당 1.5px(1·2px 번갈아, 고르게 보임). Shift 달리기는 그 위에 ×2.</summary>
        const float WalkMul = 2.2f; // 사용자 11-30 "필드 움직임이 느려 답답" → 1.5 → 2.2
        float MoveMul => WalkMul * (_run ? 2f : 1f);

        void FollowPath()
        {
            float dt = Time.deltaTime;
            while (_path.Count > 0 && dt > 0f)
            {
                Vector2 target = _path[0];
                if (_segDur <= 0f)
                {
                    _segFrom = _pos;
                    Vector2 d = ToScreen(target.x, target.y) - ToScreen(_segFrom.x, _segFrom.y);
                    // 화면 대각선(격자 축 방향): 가로 60px/s · 세로 30px/s(프레임당 1px·0.5px) → 한 칸 0.27초.
                    // 화면 좌우·상하(격자 대각선): 예전에는 같은 식이라 한 칸 0.53초로 눈에 띄게 느렸다(사용자: "3시 12시 6시 9시 이동은 너무 느려").
                    // → 좌우 90px/s(한 칸 0.36초), 상하 60px/s(한 칸 0.27초). 프레임당 1.5px·1px이라 걸음이 고르게 보인다. 달리기는 2배.
                    bool flatX = !_top && Mathf.Abs(d.y) < 0.5f, flatY = !_top && Mathf.Abs(d.x) < 0.5f;
                    _segDur = (flatX ? Mathf.Abs(d.x) / CardinalSpeedX : flatY ? Mathf.Abs(d.y) / CardinalSpeedY
                                     : Mathf.Max(Mathf.Abs(d.x) / 60f, Mathf.Abs(d.y) / SpeedY)) / MoveMul;
                    _segT = 0f;
                    Face(d);
                    if (_segDur <= 0.0001f) { _pos = target; _path.RemoveAt(0); _segDur = 0f; continue; }
                }
                float left = _segDur - _segT;
                if (dt < left) { _segT += dt; _pos = Vector2.Lerp(_segFrom, target, _segT / _segDur); dt = 0f; }
                else { dt -= left; _pos = target; _path.RemoveAt(0); _segDur = 0f; } // 남은 시간은 다음 구간으로 넘김(칸마다 멈칫하지 않게)
            }
            if (_path.Count == 0)
            {
                _goal.enabled = false;
                if (_useAfterWalk >= 0) { int u = _useAfterWalk; _useAfterWalk = -1; Interact(u % _w, u / _w); } // 걸어가서 조사
            }
        }

        void PlayHero(bool moving)
        {
            if (_heroAnim != null) _heroAnim.Speed = moving ? (_run ? 1.9f : 1.35f) : 1f; // 빨라진 걸음에 발을 맞춤(미끄러져 보이지 않게)
            if (_topArt)
            {
                // 탑다운 4방향: 아래·위·옆(오른쪽 그림, 왼쪽은 반전)
                string dir = _sideways ? "side" : _north ? "up" : "down";
                string tag = (moving ? "walk_" : "idle_") + dir;
                _heroSr.flipX = _sideways && _west;
                if (_heroAnim.CurrentTag != tag && _heroAnim.Has(tag)) _heroAnim.Play(tag, loop: true);
            }
            else if (_fieldArt)
            {
                // 그림이 있는 방향을 그대로 쓴다(s·n·e·se·ne, 서쪽은 동쪽 그림을 뒤집음).
                // 상하좌우 그림이 아직 없으면 예전처럼 대각선 4방향으로.
                string pre = moving ? "walk_" : "idle_";
                string east = _dir8.Replace('w', 'e');
                string diag = (_north ? "n" : "s") + (_west ? "w" : "e");
                string tag;
                if (_heroAnim.Has(pre + _dir8)) { tag = pre + _dir8; _heroSr.flipX = false; }
                else if (_heroAnim.Has(pre + east)) { tag = pre + east; _heroSr.flipX = east != _dir8; }
                else if (_heroAnim.Has(pre + diag)) { tag = pre + diag; _heroSr.flipX = false; }
                else { tag = pre + (_north ? "ne" : "se"); _heroSr.flipX = _west; }
                if (_heroAnim.CurrentTag != tag && _heroAnim.Has(tag)) _heroAnim.Play(tag, loop: true);
            }
            else
            {
                string tag = moving ? "walk_in" : "idle";
                if (_heroAnim.CurrentTag != tag && _heroAnim.Has(tag)) _heroAnim.Play(tag, loop: true);
                _heroSr.flipX = _west; // 전투용 옆모습 그림을 임시로 씀(오른쪽을 봄)
            }
        }

        void PlaceHero()
        {
            int gx = Mathf.RoundToInt(_pos.x), gy = Mathf.RoundToInt(_pos.y);
            int h = Mathf.Max(0, Height(gx, gy));
            _z = Mathf.MoveTowards(_z, h * 8f, 90f * Time.deltaTime);
            Vector2 feet = ToScreen(_pos.x, _pos.y) + new Vector2(0, _z - 2);
            _hero.localPosition = Px(feet);
            // 높은 칸 위에 서 있으면 자기가 밟은 블록보다 앞에 그려져야 한다
            int order = Mathf.RoundToInt(Depth(_pos.x, _pos.y) * 10f) + 6 + (h > 0 ? 10 : 0);
            _heroSr.sortingOrder = order;
            _heroShadow.transform.localPosition = Px(feet + new Vector2(0, 1));
            _heroShadow.sortingOrder = order - 1;
            // 집 안은 방이 한 화면에 다 들어오므로 카메라를 방 가운데에 둔다(꾸미기 중에는 아래 가구 줄만큼 방을 올린다)
            Vector2 look = _indoor ? ToScreen((Home.W - 1) / 2f, (Home.H - 1) / 2f) + new Vector2(0, 12) : feet + new Vector2(0, 14); // 방 가운데 = 화면 가운데(꾸미기 패널 사이 y 92~448에 방이 다 들어온다)
            if (_titleMode) // 타이틀 배경: 광장 위를 천천히 떠돈다
                look = ToScreen(_w / 2f, _h / 2f) + new Vector2(Mathf.Sin(Time.unscaledTime * 0.11f) * 90f, Mathf.Cos(Time.unscaledTime * 0.07f) * 40f);
            _cam.transform.localPosition = Px(look) + new Vector3(0, 0, -10f);
        }

        void UpdateFoes()
        {
            foreach (var f in _foes)
            {
                Vector2 to = _pos - f.Pos;
                float dist = to.magnitude;
                bool sameLevel = Height(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y)) <= 1;
                f.Chasing = !Paused && sameLevel && dist < 3.6f && !f.Still;
                Vector2 step;
                if (f.Still) step = Vector2.zero; // 제자리(나무를 봄 · 석상)
                else if (f.Chasing) step = to.normalized * 1.9f * Time.deltaTime;
                else
                {
                    // 순찰: 시작 칸에서 gx 방향으로 ±2칸
                    if (f.Pos.x > f.Home.x + 2f) f.Dir = -1f; else if (f.Pos.x < f.Home.x - 2f) f.Dir = 1f;
                    step = new Vector2(f.Dir, 0) * 0.9f * Time.deltaTime;
                    if (Mathf.Abs(f.Pos.y - f.Home.y) > 0.05f) step.y = Mathf.Sign(f.Home.y - f.Pos.y) * 0.9f * Time.deltaTime;
                }
                if (!Paused)
                {
                    if (Walkable(f.Pos + step, 0)) f.Pos += step;
                    else if (!f.Chasing) f.Dir = -f.Dir;
                }
                string tag = f.Anim.Has("walk_in") && !f.Still ? "walk_in" : "idle";
                if (f.Anim.CurrentTag != tag) f.Anim.Play(tag, loop: true);
                float sdx = _top ? step.x : step.x - step.y; // 화면에서 오른쪽으로 가는가
                if (Mathf.Abs(sdx) > 0.0001f) f.Sr.flipX = sdx > 0; // 고블린 그림은 왼쪽을 봄
                Vector2 feet = ToScreen(f.Pos.x, f.Pos.y) + new Vector2(0, -2);
                f.Tr.localPosition = Px(feet);
                f.Sr.sortingOrder = Mathf.RoundToInt(Depth(f.Pos.x, f.Pos.y) * 10f) + 6;
                f.Alert.enabled = f.Chasing;
                f.Alert.transform.localPosition = Px(feet + new Vector2(0, 40));
                for (int i = 0; i < f.Mates.Count; i++) // 무리: 대장 곁에 붙어 다닌다
                {
                    Vector2 mp = f.Pos + MateOffset[i];
                    var msr = f.Mates[i];
                    msr.transform.localPosition = Px(ToScreen(mp.x, mp.y) + new Vector2(0, -2));
                    msr.sortingOrder = Mathf.RoundToInt(Depth(mp.x, mp.y) * 10f) + 6;
                    msr.flipX = f.Sr.flipX;
                    var man = msr.GetComponent<SpriteAnimator>();
                    if (man.CurrentTag != tag) man.Play(tag, loop: true);
                }
                if (!Paused && dist < 0.55f) { StartCoroutine(Encounter(f)); break; }
            }
        }

        IEnumerator Encounter(Foe f, string banner = null)
        {
            _busy = true;
            _fighting = f;
            f.Alert.enabled = true;
            if (Ch3.Active(State)) { _busy = false; yield return BeforeBattle3(); _busy = true; }
            AudioManager.SfxOr("sfx_encounter", "sfx_parry", 0.7f);
            if (banner != null) Toast(banner);
            else Toast(f.Enc.Foes.Length > 1 ? StoryDb.Text("ch1_battle_banner_many", "이끼 고블린 무리가 길을 막는다!") : StoryDb.Text("ch1_battle_banner", "이끼 고블린과 마주쳤다!"));
            PlayHero(false);
            for (int i = 0; i < 4; i++) // 깜빡임으로 전환을 알림
            {
                _cam.backgroundColor = Color.white; _heroSr.color = f.Sr.color = new Color(1f, 1f, 1f, 0.3f);
                yield return new WaitForSeconds(0.07f);
                _cam.backgroundColor = _void; _heroSr.color = f.Sr.color = Color.white;
                yield return new WaitForSeconds(0.07f);
            }
            GameRoot.Instance.StartBattleFromField(f.Enc, f.Flag);
        }
    }

    /// <summary>시험판용 코드 생성 도트(팔레트 고정).</summary>
    static class IsoArt
    {
        sealed class Pix
        {
            public readonly int W, H;
            readonly Color32[] _p;
            public Pix(int w, int h) { W = w; H = h; _p = new Color32[w * h]; }
            public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) _p[(H - 1 - y) * W + x] = c; } // y = 위에서부터
            public bool Filled(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && _p[(H - 1 - y) * W + x].a != 0;
            public void Rect(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Set(x + i, y + j, c); }
            public void Disc(float cx, float cy, float r, Color32 c)
            {
                for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++)
                for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
                    if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r) Set(x, y, c);
            }
            public void Outline(Color32 o)
            {
                var add = new List<(int, int)>();
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (!Filled(x, y) && (Filled(x + 1, y) || Filled(x - 1, y) || Filled(x, y + 1) || Filled(x, y - 1))) add.Add((x, y));
                foreach (var (x, y) in add) Set(x, y, o);
            }
            public Sprite ToSprite(string name)
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "iso_" + name };
                tex.SetPixels32(_p);
                tex.Apply(false, true);
                var s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), Placeholder.PPU, 0, SpriteMeshType.FullRect);
                s.name = "iso_" + name;
                return s;
            }
        }

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Color32 K(char c) => Palette.K(c);
        static int Hash(int x, int y, int seed) { unchecked { int h = x * 374761393 + y * 668265263 + seed * 1274126177; h = (h ^ (h >> 13)) * 1274126177; return (h ^ (h >> 16)) & 0x7fffffff; } }

        /// <summary>블록 32×32: 위 16줄 = 윗면 마름모, 아래 = 옆면 16px(왼쪽 밝게, 오른쪽 어둡게, 위 3px은 lip 색).</summary>
        public static Sprite Block(string name, char top, char speckA, char speckB, char lipL, char sideL, char lipR, char sideR, int seed, bool brick = false, bool planks = false, int sideH = 16)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(32, 32);
            for (int x = 0; x < 32; x++)
            {
                int edge = x < 16 ? 8 + x / 2 : 8 + (31 - x) / 2; // 마름모 아래 변
                for (int k = 1; k <= sideH; k++)
                {
                    bool left = x < 16;
                    char col = k <= 3 ? (left ? lipL : lipR) : (left ? sideL : sideR);
                    if (brick && (k == 8 || k == 16)) col = left ? sideR : '2';
                    if (k == sideH && !brick) col = left ? sideR : '2';
                    p.Set(x, edge + k, K(col));
                }
            }
            for (int y = 0; y < 16; y++)
            {
                int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y);
                for (int x = 16 - half; x < 16 + half; x++)
                {
                    int h = Hash(x, y, seed) % 23;
                    char col = h == 0 ? speckA : h == 1 || h == 2 ? speckB : top;
                    if (planks && ((x + 2 * y) % 8 == 0)) col = speckB;
                    p.Set(x, y, K(col));
                }
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>
        /// 방 벽 한 장(임시 그림) 16×48: 높이 40, 아래 변이 칸의 변을 따라 8px 기운다.
        /// left = 왼쪽 벽(칸의 왼쪽 꼭짓점 → 윗꼭짓점, 오른쪽으로 갈수록 올라감), 아니면 오른쪽 벽(윗꼭짓점 → 오른쪽 꼭짓점).
        /// </summary>
        public static Sprite WallPanel(string style, bool left)
        {
            string name = style + (left ? "_l" : "_r");
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            bool stone = style == "wall_stone", wood = style == "wall_wood";
            char face = stone ? '5' : wood ? 'h' : '7', shade = stone ? '4' : wood ? 'i' : '6', trim = stone ? '3' : 'v';
            var p = new Pix(16, 48);
            for (int x = 0; x < 16; x++)
            {
                int up = left ? x / 2 : (15 - x) / 2;
                for (int k = 0; k < 40; k++)
                {
                    char col = left ? shade : face; // 왼쪽 벽은 그늘
                    if (k < 3 || k >= 37) col = trim;                                   // 걸레받이 · 윗띠
                    else if (wood && x % 4 == 0) col = trim;                             // 널빤지 틈
                    else if (stone && (k % 8 == 3 || (x + (k / 8 % 2) * 4) % 8 == 0)) col = trim; // 돌 줄눈
                    else if (!wood && !stone && k == 20) col = shade == col ? face : shade;     // 회벽 가운데 띠
                    p.Set(x, 47 - up - k, K(col));
                }
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>
        /// 오른쪽 벽(gy 0 쪽 변) 한 장 위에 덧그리는 문(32×48, 벽 도트 그림과 같은 자리 — 벽 면 = x 16~31, 아래 변이 오른쪽으로 갈수록 내려감).
        /// open = 열린 문: 안쪽 어둠 + 안으로 젖혀진 문짝 한 줄 + 바닥에 새어 나오는 등불(12-08 길드 홀 지부장실 문).
        /// </summary>
        public static Sprite WallDoor(bool open)
        {
            string name = open ? "wall_door_open" : "wall_door";
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(32, 48);
            const int x0 = 19, x1 = 29, top = 30; // 문틀 왼쪽·오른쪽 기둥 · 높이(바닥에서)
            for (int x = x0; x <= x1; x++)
            {
                int baseY = 47 - (15 - (x - 16)) / 2; // 그 열의 바닥(벽 아래 변)
                for (int k = 0; k <= top; k++)
                {
                    int y = baseY - k;
                    bool post = x == x0 || x == x1, lintel = k >= top - 1;
                    char col;
                    if (post || lintel) col = k == top || x == x0 ? '1' : 'v';                       // 문틀(왼쪽 기둥·윗선은 그늘)
                    else if (open)
                    {
                        if (x <= x0 + 2) col = x == x0 + 1 ? 'i' : 'g';                           // 안으로 젖혀진 문짝(옆면)
                        else if (k <= 1) col = x % 2 == 0 ? 'j' : 'i';                            // 문지방 너머 바닥에 비친 등불
                        else if (k <= 4) col = '2';
                        else col = k >= top - 5 ? '0' : '1';                                       // 안쪽 어둠(위로 갈수록 짙게)
                    }
                    else
                    {
                        col = (x - x0) % 3 == 0 ? 'i' : 'g';                                       // 널빤지 · 틈
                        if (k == 8 || k == top - 8) col = 'i';                                     // 가로 띠
                        if (x == x1 - 2 && (k == 14 || k == 15)) col = 'h';                        // 손잡이
                    }
                    p.Set(x, y, K(col));
                }
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>바닥 깔개 한 칸(임시 그림): 꽉 찬 마름모 + 테두리.</summary>
        public static Sprite Rug(string name, char fill, char rim)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(32, 16);
            bool In(int x, int y) { if (y < 0 || y > 15) return false; int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y); return x >= 16 - half && x < 16 + half; }
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
            {
                if (!In(x, y)) continue;
                bool edge = !In(x - 2, y) || !In(x + 2, y) || !In(x, y - 1) || !In(x, y + 1);
                p.Set(x, y, K(edge ? rim : fill));
            }
            return Cache[name] = p.ToSprite(name);
        }

        static bool InTop(int x, int y) { if (y < 0 || y > 15) return false; int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y); return x >= 16 - half && x < 16 + half; }

        /// <summary>높은 칸 윗면을 밝게 덧칠할 흰 마름모(32×16). 알파는 쓰는 쪽에서 정한다.</summary>
        public static Sprite TopTint()
        {
            if (Cache.TryGetValue("top_tint", out var c) && c != null) return c;
            var p = new Pix(32, 16);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 32; x++) if (InTop(x, y)) p.Set(x, y, new Color32(255, 255, 255, 255));
            return Cache["top_tint"] = p.ToSprite("top_tint");
        }

        /// <summary>
        /// 높은 칸 윗면의 한 변을 따라 긋는 선(32×16). e: 0 뒤 오른쪽 · 1 뒤 왼쪽(어두운 선 2줄) · 2 앞 오른쪽 · 3 앞 왼쪽(밝은 턱 선 1줄 + 바로 안쪽 옅은 줄).
        /// 바닥 그림이 무엇이든 보이도록 반투명 어둠/밝음으로 그린다.
        /// </summary>
        public static Sprite TopEdge(int e)
        {
            string name = "top_edge_" + e;
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(32, 16);
            bool back = e < 2, right = e == 0 || e == 2;
            for (int y = back ? 0 : 8; y < (back ? 8 : 16); y++)
            {
                int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y);
                for (int k = 0; k < 4; k++) // 그 줄의 바깥쪽 4픽셀: 바깥 2 = 진한 줄, 안쪽 2 = 옅은 줄
                {
                    int x = right ? 16 + half - 1 - k : 16 - half + k;
                    if (!InTop(x, y)) continue;
                    byte a = (byte)(k < 2 ? (back ? 150 : 120) : (back ? 60 : 40));
                    p.Set(x, y, back ? new Color32(13, 16, 30, a) : new Color32(255, 255, 240, a));
                }
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>벼랑 밑 그늘(UI_SPEC 14-3): 낮은 칸 윗면의 뒤쪽 한 변을 따라 2px, 0 α0.35. e: 0 뒤 오른쪽 · 1 뒤 왼쪽.</summary>
        public static Sprite BaseShade(int e)
        {
            string name = "base_shade_" + e;
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(32, 16);
            for (int y = 0; y < 8; y++)
            {
                int half = 2 * (y + 1);
                for (int k = 0; k < 4; k++) // 변이 2:1이라 가로 4px = 세로 2px(검수 #16 T3)
                {
                    int x = e == 0 ? 16 + half - 1 - k : 16 - half + k;
                    if (InTop(x, y)) p.Set(x, y, new Color32(13, 16, 30, 89));
                }
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>길 안내: 목표 위에 뜨는 아래쪽 화살표(11×9, 놋쇠 + 어두운 테두리).</summary>
        public static Sprite GuideArrow()
        {
            if (Cache.TryGetValue("guide_arrow", out var c) && c != null) return c;
            var p = new Pix(13, 11);
            for (int y = 0; y < 4; y++) p.Rect(4, 1 + y, 5, 1, K('h'));           // 몸통
            for (int y = 0; y < 5; y++) p.Rect(2 + y, 5 + y, 9 - 2 * y, 1, K('h')); // 화살촉
            p.Rect(5, 2, 3, 2, K('n'));
            p.Outline(K('0'));
            return Cache["guide_arrow"] = p.ToSprite("guide_arrow");
        }

        /// <summary>상호작용 표시: 작은 흰 마름모(5×5) + 어두운 테두리. 길 안내(놋쇠)와 색으로 구분된다.</summary>
        public static Sprite InteractDot()
        {
            if (Cache.TryGetValue("interact_dot", out var c) && c != null) return c;
            var p = new Pix(7, 7);
            p.Rect(3, 1, 1, 1, K('W')); p.Rect(2, 2, 3, 1, K('W')); p.Rect(1, 3, 5, 1, K('W')); p.Rect(2, 4, 3, 1, K('7')); p.Rect(3, 5, 1, 1, K('7'));
            p.Outline(K('0'));
            return Cache["interact_dot"] = p.ToSprite("interact_dot");
        }

        /// <summary>길 안내: 바닥에 찍는 점(6×3 마름모, 놋쇠).</summary>
        public static Sprite GuideDot()
        {
            if (Cache.TryGetValue("guide_dot", out var c) && c != null) return c;
            var p = new Pix(8, 5);
            p.Rect(3, 1, 2, 1, K('h')); p.Rect(1, 2, 6, 1, K('h')); p.Rect(3, 3, 2, 1, K('h'));
            p.Outline(K('0'));
            return Cache["guide_dot"] = p.ToSprite("guide_dot");
        }

        const int FogExt = 72, FogFrontExt = 28;
        /// <summary>안개 그림을 놓을 때 칸 중심에서 위로 올리는 값(그림 중심 → 마름모 중심).</summary>
        public const int FogLift = (FogExt + 32) / 2 - 24;
        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>
        /// 안개 기둥 한 칸(32×104): 아래 16px(바닥 블록 옆면) + 마름모 + 위로 72px. level 1~16 = 짙기(16이면 꽉 참).
        /// 점묘 무늬는 4px 격자에 맞춰 있어 이웃 칸과 겹쳐도 어긋나지 않는다(칸은 가로 16·세로 8px씩 놓임).
        /// mode 0 = 뒤쪽 변(기둥 전체가 같은 짙기), 1 = 앞쪽 변(위로 갈수록 옅어짐), 2 = 앞쪽 맨 끝 칸(1과 같되 마름모 아래 옆면은 꽉 채움).
        /// </summary>
        public static Sprite Fog(int level, int mode)
        {
            bool front = mode != 0;
            string name = "fog_" + level + "_" + mode;
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            int hgt = FogExt + 32;
            var p = new Pix(32, hgt);
            var col = Palette.K('e');
            for (int x = 0; x < 32; x++)
            {
                int dx = x < 16 ? 15 - x : x - 16;
                for (int y = dx / 2; y <= hgt - 1 - dx / 2; y++)
                {
                    float k = level;
                    int up = FogExt + 8 - y; // 마름모 중심보다 얼마나 위인가
                    // 앞쪽 변: 옅은 칸일수록 기둥도 낮다(안쪽의 걸을 수 있는 땅을 덮지 않게)
                    if (front && up > 0) k *= Mathf.Clamp01(1f - up / (FogFrontExt * (0.3f + 0.7f * level / 16f)));
                    int yb = hgt - 1 - y;
                    bool side = y > FogExt + 15 - dx / 2; // 마름모 아랫변보다 아래 = 바닥 블록 옆면 자리
                    if ((mode == 2 && side) || Bayer[(x & 3) + ((yb & 3) << 2)] < k) p.Set(x, y, col);
                }
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>칸 표시용 마름모 32×16: 테두리만, 또는 안쪽을 반투명으로 채움.</summary>
        /// <summary>조사 칸 커서: 마름모 테두리를 네 꼭짓점 둘레만 남긴 "겨냥" 모양(출구·이동 커서의 꽉 찬 테두리와 구별).</summary>
        public static Sprite CornerDiamond(string name, Color32 color)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(32, 16);
            bool In(int x, int y) { if (y < 0 || y > 15) return false; int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y); return x >= 16 - half && x < 16 + half; }
            Vector2[] corners = { new Vector2(0, 7.5f), new Vector2(31, 7.5f), new Vector2(15.5f, 0), new Vector2(15.5f, 15) };
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
            {
                if (!In(x, y)) continue;
                bool edge = !In(x - 2, y) || !In(x + 2, y) || !In(x, y - 1) || !In(x, y + 1);
                if (!edge) continue;
                float best = 99f;
                foreach (var k in corners) best = Mathf.Min(best, Mathf.Abs(x - k.x) / 2f + Mathf.Abs(y - k.y));
                if (best <= 3.6f) p.Set(x, y, color);
            }
            return Cache[name] = p.ToSprite(name);
        }

        public static Sprite Diamond(string name, Color32 color, bool fill)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(32, 16);
            bool In(int x, int y) { if (y < 0 || y > 15) return false; int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y); return x >= 16 - half && x < 16 + half; }
            var inner = new Color32(color.r, color.g, color.b, (byte)(color.a / 3));
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
            {
                if (!In(x, y)) continue;
                bool edge = !In(x - 2, y) || !In(x + 2, y) || !In(x, y - 1) || !In(x, y + 1);
                if (edge) p.Set(x, y, color); else if (fill) p.Set(x, y, inner);
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>탑다운 바닥 16×16.</summary>
        public static Sprite Square(string name, char top, char speckA, char speckB, int seed, bool planks = false)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(16, 16);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int h = Hash(x, y, seed) % 23;
                char col = h == 0 ? speckA : h == 1 || h == 2 ? speckB : top;
                if (planks && x % 4 == 0) col = speckB;
                p.Set(x, y, K(col));
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>탑다운 절벽 앞면 한 줄 16×8(돌).</summary>
        public static Sprite Wall()
        {
            if (Cache.TryGetValue("wall", out var c) && c != null) return c;
            var p = new Pix(16, 8);
            p.Rect(0, 0, 16, 8, K('4'));
            p.Rect(0, 0, 16, 1, K('5'));
            p.Rect(0, 7, 16, 1, K('3'));
            p.Rect(7, 1, 1, 6, K('3'));
            return Cache["wall"] = p.ToSprite("wall");
        }

        /// <summary>탑다운 칸 표시 16×16: 테두리(또는 안쪽 반투명 채움).</summary>
        public static Sprite SquareMark(string name, Color32 color, bool fill)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(16, 16);
            var inner = new Color32(color.r, color.g, color.b, (byte)(color.a / 3));
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool edge = x == 0 || y == 0 || x == 15 || y == 15;
                if (edge) p.Set(x, y, color); else if (fill) p.Set(x, y, inner);
            }
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>NPC 임시 그림(그림이 오기 전): 이름마다 옷·머리 색이 다른 작은 사람.</summary>
        public static Sprite Person(string id)
        {
            string name = "person_" + id;
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            char[] coats = { 'l', 'g', 'q', 'c', '9', 'y' };
            char[] hairs = { 'i', 'h', '4', 'v', 'j', '2' };
            int h = Hash(id.Length, id[0], 7);
            char coat = coats[h % coats.Length], hair = hairs[(h / 7) % hairs.Length];
            var p = new Pix(14, 28);
            p.Rect(4, 3, 6, 6, K('s'));          // 얼굴
            p.Rect(3, 1, 8, 3, K(hair));         // 머리
            p.Rect(3, 3, 1, 4, K(hair));
            p.Rect(3, 9, 8, 10, K(coat));        // 몸
            p.Rect(2, 10, 1, 7, K(coat)); p.Rect(11, 10, 1, 7, K(coat));
            p.Rect(4, 19, 2, 7, K('3')); p.Rect(8, 19, 2, 7, K('3')); // 다리
            p.Rect(6, 5, 1, 1, K('1')); p.Rect(8, 5, 1, 1, K('1'));   // 눈
            p.Outline(K('1'));
            return Cache[name] = p.ToSprite(name);
        }

        /// <summary>조사 지점 임시 그림: 작은 나무 표지판.</summary>
        public static Sprite Sign()
        {
            if (Cache.TryGetValue("sign", out var c) && c != null) return c;
            var p = new Pix(14, 18);
            p.Rect(6, 8, 2, 9, K('i'));
            p.Rect(1, 2, 12, 7, K('g'));
            p.Rect(1, 2, 12, 1, K('h'));
            p.Rect(3, 4, 8, 1, K('i')); p.Rect(3, 6, 6, 1, K('i'));
            p.Outline(K('1'));
            return Cache["sign"] = p.ToSprite("sign");
        }

        public static Sprite Tree(string name, char dark, char mid, char light, char hi)
        {
            if (Cache.TryGetValue(name, out var c) && c != null) return c;
            var p = new Pix(34, 50);
            p.Rect(15, 34, 4, 14, K('i'));
            p.Rect(17, 34, 2, 14, K('v'));
            p.Disc(17, 21, 13, K(dark));
            p.Disc(11, 25, 8, K(dark));
            p.Disc(23, 25, 8, K(dark));
            p.Disc(16, 18, 10.5f, K(mid));
            p.Disc(10, 23, 5.5f, K(mid));
            p.Disc(23, 23, 5, K(mid));
            p.Disc(14, 14, 6.5f, K(light));
            p.Disc(12, 12, 3, K(hi));
            p.Outline(K('1'));
            return Cache[name] = p.ToSprite(name);
        }

        public static Sprite Pillar()
        {
            if (Cache.TryGetValue("pillar", out var c) && c != null) return c;
            var p = new Pix(16, 34);
            p.Rect(4, 6, 8, 26, K('6'));
            p.Rect(4, 6, 2, 26, K('f'));
            p.Rect(10, 6, 2, 26, K('4'));
            p.Rect(2, 3, 12, 4, K('6'));
            p.Rect(2, 3, 12, 1, K('f'));
            p.Rect(11, 1, 3, 2, K('5')); // 부서진 윗부분
            p.Rect(2, 29, 12, 3, K('5'));
            p.Rect(3, 27, 3, 2, K('y'));
            p.Rect(8, 30, 4, 1, K('z'));
            p.Rect(6, 14, 1, 5, K('4'));
            p.Outline(K('1'));
            return Cache["pillar"] = p.ToSprite("pillar");
        }

        public static Sprite Chest()
        {
            if (Cache.TryGetValue("chest", out var c) && c != null) return c;
            var p = new Pix(18, 16);
            p.Rect(2, 6, 14, 8, K('g'));
            p.Rect(2, 2, 14, 5, K('h'));
            p.Rect(2, 2, 14, 1, K('n'));
            p.Rect(2, 7, 14, 1, K('i'));
            p.Rect(12, 6, 4, 8, K('j'));
            p.Rect(8, 6, 2, 3, K('n'));
            p.Outline(K('1'));
            return Cache["chest"] = p.ToSprite("chest");
        }

        public static Sprite Shadow()
        {
            if (Cache.TryGetValue("shadow", out var c) && c != null) return c;
            var p = new Pix(16, 7);
            var col = Palette.A('0', 0.35f);
            for (int y = 0; y < 7; y++)
            for (int x = 0; x < 16; x++)
            {
                float dx = (x + 0.5f - 8f) / 8f, dy = (y + 0.5f - 3.5f) / 3.5f;
                if (dx * dx + dy * dy <= 1f) p.Set(x, y, col);
            }
            return Cache["shadow"] = p.ToSprite("shadow");
        }

        public static Sprite Alert()
        {
            if (Cache.TryGetValue("alert", out var c) && c != null) return c;
            var p = new Pix(7, 12);
            p.Rect(2, 1, 3, 6, K('m'));
            p.Rect(2, 8, 3, 2, K('m'));
            p.Rect(2, 1, 1, 6, K('n'));
            p.Outline(K('0'));
            return Cache["alert"] = p.ToSprite("alert");
        }
    }
}
