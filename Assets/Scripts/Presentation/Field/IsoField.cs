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
    public sealed class IsoField : MonoBehaviour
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

        // 좌클릭 상호작용 대상(상자·기둥·붉은 나무)
        // Kind: 지형 글자 C 상자 · P 유적 기둥 · R 붉은 나무, 지도 JSON n NPC · l 조사 지점 · b 의뢰 게시판
        sealed class Thing { public char Kind; public SpriteRenderer Sr; public bool Used; public string Id; public MapObject Data; }

        /// <summary>지도 JSON(Resources/Maps/&lt;이름&gt;.json, Tools/build_maps.py가 만든다)의 한 줄.</summary>
        [System.Serializable]
        public sealed class MapObject
        {
            public string kind, id, art, to;
            public int x, y, altX = -1, altY = -1;
            public float toX, toY;
            public bool gate, block = true, far;
        }
        [System.Serializable] sealed class MapFile { public string area; public MapObject[] objects; }

        readonly HashSet<int> _blocked = new HashSet<int>();            // 사물·NPC가 서 있어 못 지나가는 칸
        readonly Dictionary<int, MapObject> _exits = new Dictionary<int, MapObject>();
        string _area;
        FieldDialogue _dlg;
        bool _dlgWas;
        Vector2 _lastSafe;
        bool Paused => _busy || (_dlg != null && _dlg.Active) || (_hud != null && _hud.SheetOpen) || (_deck != null && _deck.IsOpen);
        static float TalkAuto => float.TryParse(DebugAutomation.Arg("-cdTalkAuto"), out float v) ? v : 0f; // 캡처용: 대사 자동 넘김(초)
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
        }
        readonly List<Foe> _foes = new List<Foe>();
        Foe _fighting;

        public static IsoField Create(bool topDown = false)
        {
            var go = new GameObject(topDown ? "TopField" : "IsoField");
            var f = go.AddComponent<IsoField>();
            f._top = topDown;
            f.MapName = DebugAutomation.Arg("-cdFieldMap") ?? GameRoot.Instance.State.Map ?? "mornhill";
            f.Build();
            return f;
        }

        // ───────────────────────── 지도 ─────────────────────────

        char At(int gx, int gy) => gx < 0 || gy < 0 || gx >= _w || gy >= _h ? ' ' : _t[gx, gy];

        /// <summary>높이(반 칸 단위). 못 가는 곳은 -1.</summary>
        int Height(int gx, int gy)
        {
            if (_blocked.Contains(gy * _w + gx)) return -1;
            switch (At(gx, gy))
            {
                case '.': case ',': case '=': case 'B': case 'S': case 'G': case 'd': case 'p': return 0;
                case '/': return 1;
                case '#': return 2;
                case '%': return 3;
                case '2': return 4;
                default: return -1; // 물·나무·기둥·상자·바깥
            }
        }

        /// <summary>바닥 블록의 높이(막힌 칸도 바닥은 있다).</summary>
        int GroundHeight(int gx, int gy)
        {
            char c = At(gx, gy);
            if (c == ' ') return -1;
            if (c == 'W') return 4; // 건물 벽(임시 그림: 돌 블록 2칸 높이)
            if (_blocked.Contains(gy * _w + gx)) return 0;
            int h = Height(gx, gy);
            return h < 0 ? 0 : h;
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

            if (int.TryParse(DebugAutomation.Arg("-cdFieldZoom"), out int dz) && System.Array.IndexOf(ZoomLevels, dz) >= 0) _zoom = dz;
            var camGo = new GameObject("FieldCamera");
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.K('a');
            _cam.allowMSAA = false;
            _cam.allowHDR = false;
            ApplyZoom();

            _world = new GameObject("Map").transform;
            _world.SetParent(transform, false);
            BuildTiles();
            BuildObjects();
            BuildHero();
            BuildUi();
            _cursor = Put("Cursor", _top ? IsoArt.SquareMark("cursor_sq", Palette.A('W', 0.9f), false) : IsoArt.Diamond("cursor", Palette.A('W', 0.9f), false), Vector2.zero, -90);
            _goal = Put("Goal", _top ? IsoArt.SquareMark("goal_sq", Palette.A('B', 0.75f), true) : IsoArt.Diamond("goal", Palette.A('B', 0.75f), true), Vector2.zero, -91);
            _cursor.enabled = _goal.enabled = false;
            _debugClick = DebugAutomation.Arg("-cdFieldClick"); // 캡처용: 그 칸을 우클릭(이동)한 것처럼(첫 프레임 뒤에 적용)
            _debugUse = DebugAutomation.Arg("-cdFieldUse");     // 캡처용: 그 칸을 좌클릭(상호작용)한 것처럼
        }

        string _debugClick, _debugUse;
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
            if (_view != null) _view.texture = _rt;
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
        SpriteRenderer Stand(string name, Sprite s, int gx, int gy, int order)
        {
            var b = s.bounds;
            Vector2 foot = ToScreen(gx, gy) + new Vector2(0, _top ? -6 : -3);
            var sr = Put(name, s, Vector2.zero, order);
            sr.transform.localPosition = new Vector3(Mathf.Round(foot.x) / PPU - b.center.x, Mathf.Round(foot.y) / PPU - b.min.y, 0f);
            return sr;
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
            if (c == 'T') Stand("Tree", Prop("top_tree", "iso_tree", () => IsoArt.Tree("tree", 'p', 'q', 'r', 'w')), gx, gy, objOrder);
            else if (c == 'R') sr = Stand("RedTree", Prop("top_tree_red", "iso_tree_red", () => IsoArt.Tree("tree_red", 'k', 'l', 'm', 'n')), gx, gy, objOrder);
            else if (c == 'P') sr = Stand("Pillar", Prop("top_pillar", "iso_pillar", IsoArt.Pillar), gx, gy, objOrder);
            else if (c == 'C') sr = Stand("Chest", Prop("top_chest", "iso_chest", IsoArt.Chest), gx, gy, objOrder);
            else if (c == 'S') _start = new Vector2(gx, gy);
            else if (c == 'G') { if (!State.Has(FoeFlag(gx, gy))) AddFoe(gx, gy); } // 이미 쓰러뜨린 적은 안 나온다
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
                Sprite top = c == '~' ? _waterA : c == 'B' ? bridge : c == '=' ? path : raised ? stone : c == ',' ? grass2
                           : c == 'd' ? (dirt ?? path) : c == 'p' ? (plaza ?? pathSet[pathSet.Count - 1]) : grass;

                // 블록 그림은 32×32(윗면 마름모 16 + 옆면 16). 그림 중심 = 마름모 중심보다 8px 아래. 높은 칸은 아래에 블록을 더 쌓는다.
                int lift = hh * 8 - (c == '~' ? 3 : 0);
                int flatOrder = -5000 + (gx + gy) * 2;
                int order = raised ? (gx + gy) * 10 + 5 : flatOrder;
                for (int l = lift; ; l -= 16)
                {
                    // 땅에서 8px만 솟은 층은 옆면 8px짜리(16px짜리는 땅 아래로 삐져나와 앞 칸을 덮는다)
                    var sr = Put("Tile", raised && l == 8 ? stoneHalf : top, center + new Vector2(0, l - 8), l == lift ? order : order - 1);
                    if (c == '~') _water.Add(sr);
                    if (!raised || l - 16 <= 0) break;
                }

                AddProps(c, gx, gy);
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
            _pos = _start;
            // 이어 하기: 저장된 위치가 이 지도의 걸을 수 있는 칸이면 거기서
            var st = State;
            if (st.Map == MapName && st.PosX >= 0 && Height(Mathf.RoundToInt(st.PosX), Mathf.RoundToInt(st.PosY)) >= 0) _pos = new Vector2(st.PosX, st.PosY);
            if (DebugAutomation.Arg("-cdFieldAt") is string at)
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
            var ta = Resources.Load<TextAsset>("Maps/" + MapName + "_objects");
            var mf = ta != null ? JsonUtility.FromJson<MapFile>(ta.text) : null;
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
                if (o.kind == "exit")
                {
                    _exits[key] = o;
                    var mark = Put("Exit", _top ? IsoArt.SquareMark("exit_sq", Palette.A('h', 0.8f), true) : IsoArt.Diamond("exit", Palette.A('h', 0.8f), true), ToScreen(gx, gy), -89);
                    continue;
                }
                SpriteRenderer sr = null;
                if (o.kind == "npc")
                {
                    var set = a.Anim(o.art);
                    if (set != null)
                    {
                        sr = Stand("Npc_" + o.id, set.defaultSprite, gx, gy, order);
                        var an = sr.gameObject.AddComponent<SpriteAnimator>();
                        an.SetSet(set, set.Get("idle_se") != null ? "idle_se" : null);
                    }
                    else sr = Stand("Npc_" + o.id, IsoArt.Person(o.id), gx, gy, order);
                }
                else if (!string.IsNullOrEmpty(o.art))
                    sr = Stand("Obj_" + o.id, a.Sprite(o.art) ?? IsoArt.Sign(), gx, gy, order);
                char kind = o.kind == "npc" ? 'n' : o.kind == "board" ? 'b' : 'l';
                _things[key] = new Thing { Kind = kind, Sr = sr, Id = o.id, Data = o };
                if (o.block) _blocked.Add(key);
            }
        }

        void AddFoe(int gx, int gy)
        {
            var a = GameAssets.Instance;
            var go = new GameObject("FieldGoblin");
            go.transform.SetParent(_world, false);
            var f = new Foe { Tr = go.transform, Pos = new Vector2(gx, gy), Home = new Vector2(gx, gy) };
            f.Sr = go.AddComponent<SpriteRenderer>();
            f.Anim = go.AddComponent<SpriteAnimator>();
            f.Anim.SetSet((_top ? a.Anim("moss_goblin_top") : null) ?? a.Anim("moss_goblin_field") ?? a.Anim("moss_goblin") ?? Placeholder.MossGoblin(), "idle");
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
            _view.rectTransform.Place(0, 0, Layout.UiW, Layout.UiH); // 화면 전체. 렌더 텍스처 크기가 줌에 따라 바뀐다

            _hud = FieldHud.Create(root);       // HUD · 배너 · 의뢰서(UI_SPEC 11-3·11-4)
            _dlg = FieldDialogue.Create(root);  // 대화창(11-1) — HUD보다 위
            _deck = DeckInventory.Create(root); // 덱 인벤토리(11-2, Tab) — 화면을 덮는다
        }

        // ───────────────────────── 켜고 끄기 ─────────────────────────

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            _busy = false;
            StopPath();
            if (on)
            {
                RefreshHud();
            }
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
            if (_fighting != null && won)
            {
                Destroy(_fighting.Tr.gameObject);
                Destroy(_fighting.Alert.gameObject);
                _foes.Remove(_fighting);
                Toast(toast ?? "이끼 고블린 처치!", kind);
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
                if (c.Length == 2 && int.TryParse(c[0], out int cx) && int.TryParse(c[1], out int cy)) SetGoal(cx, cy);
            }
            if (_debugUse != null && Time.timeSinceLevelLoad > 0.5f)
            {
                var c = _debugUse.Split(',');
                _debugUse = null;
                if (c.Length == 2 && int.TryParse(c[0], out int cx) && int.TryParse(c[1], out int cy)) Interact(cx, cy);
            }
            // 대화·의뢰서가 떠 있는 동안, 그리고 닫힌 바로 그 프레임(닫는 클릭이 필드에 먹지 않게)은 입력을 받지 않는다
            bool talking = _dlg.Active || _hud.SheetOpen || _deck.IsOpen;
            _hud.SetModal(talking);
            // Tab = 덱 인벤토리(전투 밖이면 어디서나). 닫으면 저장.
            var kbd = Keyboard.current;
            bool wantDeck = kbd != null && kbd.tabKey.wasPressedThisFrame;
            if (_debugDeck && Time.timeSinceLevelLoad > 0.6f) { _debugDeck = false; wantDeck = true; }
            if (wantDeck && !_busy && !talking && !_dlgWas)
            {
                StopPath();
                _deck.Open(State, () => GameRoot.Instance.Save());
                talking = true;
                if (DebugAutomation.Arg("-cdDeckPick") is string pick) _deck.Select(pick);
                if (int.TryParse(DebugAutomation.Arg("-cdDeckRemove"), out int rm))
                {
                    for (int i = 0; i < rm && State.Deck.Count > 0; i++) _deck.Remove(State.Deck[State.Deck.Count - 1]);
                    _deck.DebugTryClose();
                }
            }
            if (!_busy && !talking && !_dlgWas) { MoveHero(); CheckExit(); }
            else if (!_busy) PlayHero(false);
            _dlgWas = talking;
            UpdateFoes();
            PlaceHero();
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
            if (ex.gate && !Ch1.GateOpen(State))
            {
                StopPath();
                _pos = _lastSafe; // 한 발 물러남
                _dlg.Play(new[] { "ch1_gate_block" }, null, null, TalkAuto);
                return;
            }
            StopPath();
            AudioManager.SfxOr("sfx_area_enter", "sfx_ui_click", 0.7f);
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
                float k = (_run ? 2f : 1f) * Time.deltaTime;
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
            if (!PickTile(mouse.position.ReadValue(), out int gx, out int gy)) { _cursor.enabled = false; return; }
            PlaceMarker(_cursor, gx, gy);
            _cursor.color = _things.ContainsKey(gy * _w + gx) || FoeAt(gx, gy) != null ? (Color)Palette.K('h') : Color.white; // 상호작용할 수 있는 칸은 금색
            // 우클릭 = 이동(누르고 있으면 0.2초마다 다시 찾아 따라감), 좌클릭 = 상호작용
            bool press = mouse.rightButton.wasPressedThisFrame;
            if (press || (mouse.rightButton.isPressed && Time.unscaledTime >= _repathAt))
            {
                _repathAt = Time.unscaledTime + 0.2f;
                _useAfterWalk = -1;
                if (SetGoal(gx, gy) && press) AudioManager.Sfx("sfx_ui_click", 0.6f);
            }
            if (mouse.leftButton.wasPressedThisFrame) Interact(gx, gy);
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
            if (!_things.TryGetValue(gy * _w + gx, out var th)) return;
            bool near = Mathf.Abs(_pos.x - gx) <= 1.3f && Mathf.Abs(_pos.y - gy) <= 1.3f
                        && Mathf.Abs(Mathf.Max(0, Height(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y))) - GroundHeight(gx, gy)) <= 1;
            if (!near) { if (SetGoal(gx, gy)) _useAfterWalk = gy * _w + gx; return; }
            StopPath();
            _useAfterWalk = -1;
            Vector2 d = ToScreen(gx, gy) - ToScreen(_pos.x, _pos.y);
            Face(d);
            if (th.Kind == 'n') { TalkNpc(th); return; }
            if (th.Kind == 'b') { UseBoard(); return; }
            if (th.Kind == 'l') { _dlg.Play(new[] { th.Id }, null, null, TalkAuto); return; }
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

        static string NpcName(string id) => id == "moa" ? "모아" : id == "dowin" ? "도윈" : id == "torben" ? "토르벤" : id == "mina" ? "미나" : null;

        /// <summary>NPC에게 말 걸기: 의뢰 단계에 맞는 대사(Ch1) → 끝난 뒤 사건(보고·도윈 이동).</summary>
        void TalkNpc(Thing th)
        {
            var talk = Ch1.TalkTo(th.Id, State);
            if (talk.Lines.Count == 0) return;
            _dlg.Play(talk.Lines, () =>
            {
                if (talk.Event == "dowin_run" && th.Data != null && th.Data.altX >= 0)
                {
                    // 도윈이 숲 문으로 뛰어감: 자리만 옮긴다(달리는 연출은 나중에)
                    _blocked.Remove(th.Data.y * _w + th.Data.x);
                    _things.Remove(th.Data.y * _w + th.Data.x);
                    int key = th.Data.altY * _w + th.Data.altX;
                    _things[key] = th;
                    _blocked.Add(key);
                    var b = th.Sr.sprite.bounds;
                    Vector2 foot = ToScreen(th.Data.altX, th.Data.altY) + new Vector2(0, _top ? -6 : -3);
                    th.Sr.transform.localPosition = new Vector3(Mathf.Round(foot.x) / PPU - b.center.x, Mathf.Round(foot.y) / PPU - b.min.y, 0f);
                    th.Sr.sortingOrder = Mathf.RoundToInt(Depth(th.Data.altX, th.Data.altY)) * 10 + 6;
                }
                else if (talk.Event == "report")
                {
                    int got = State.ReportQuest();
                    State.Flags.Add(Ch1.Ended);
                    AudioManager.SfxOr("sfx_quest_report", "sfx_victory", 0.8f);
                    Toast(StoryDb.Text("ch1_note_report", $"의뢰 완료: 은화 {got}닢"), BannerKind.Reward);
                    Toast(StoryDb.Text("ch1_end_card_1", "1장 끝"), BannerKind.Area);
                    Toast(StoryDb.Text("ch1_end_card_2", ""), BannerKind.Area);
                }
                RefreshHud();
                GameRoot.Instance.Save();
            }, NpcName(th.Id), TalkAuto);
        }

        /// <summary>의뢰 게시판: 의뢰서(양피지)를 연다. 수락 전이면 [수락]/[닫기], 받은 뒤면 도장이 찍힌 채 [확인].</summary>
        void UseBoard()
        {
            var q = State.Quest;
            if (q == null) return;
            string[] body = { "시작의 숲 초입, 돌다리 부근.", "이끼 고블린 3마리 목격. 퇴치 바람.", "" };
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
        }

        bool Step(int ax, int ay, int bx, int by)
        {
            int ha = Height(ax, ay), hb = Height(bx, by);
            return ha >= 0 && hb >= 0 && Mathf.Abs(ha - hb) <= 1; // 반 칸(계단)까지만 오르내림
        }

        /// <summary>(tx,ty) 또는 거기서 가장 가까운 갈 수 있는 칸까지 길을 찾는다(8방향, 모서리 가로지르기 금지).</summary>
        bool SetGoal(int tx, int ty)
        {
            // 걷는 중이면 지금 향하던 칸부터 이어서(되돌아가는 떨림 방지)
            Vector2 keep = _path.Count > 0 ? _path[0] : new Vector2(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y));
            int sx = (int)keep.x, sy = (int)keep.y;
            if (Height(sx, sy) < 0) return false;
            var cost = new float[_w, _h];
            var prev = new int[_w, _h];
            var done = new bool[_w, _h];
            for (int y = 0; y < _h; y++) for (int x = 0; x < _w; x++) { cost[x, y] = float.MaxValue; prev[x, y] = -1; }
            cost[sx, sy] = 0f;
            var open = new List<int> { sy * _w + sx };
            while (open.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < open.Count; i++) if (cost[open[i] % _w, open[i] / _w] < cost[open[bi] % _w, open[bi] / _w]) bi = i;
                int cur = open[bi]; open.RemoveAt(bi);
                int cx = cur % _w, cy = cur / _w;
                if (done[cx, cy]) continue;
                done[cx, cy] = true;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 0 || ny < 0 || nx >= _w || ny >= _h || done[nx, ny] || !Step(cx, cy, nx, ny)) continue;
                    bool diag = dx != 0 && dy != 0;
                    if (diag && !(Step(cx, cy, nx, cy) && Step(cx, cy, cx, ny) && Step(nx, cy, nx, ny) && Step(cx, ny, nx, ny))) continue;
                    // 아이소메트릭: 격자 대각선(화면에서 똑바로 가로·세로) = 축 이동 두 번과 같은 시간, 살짝 우선. 탑다운: 대각선이 조금 더 멂.
                    float c = cost[cx, cy] + (diag ? (_top ? 1.41f : 1.99f) : 1f);
                    if (c < cost[nx, ny]) { cost[nx, ny] = c; prev[nx, ny] = cur; open.Add(ny * _w + nx); }
                }
            }
            int best = -1; float bestD = float.MaxValue;
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                if (!done[x, y]) continue;
                float d = (x - tx) * (x - tx) + (y - ty) * (y - ty) + cost[x, y] * 0.001f;
                if (d < bestD) { bestD = d; best = y * _w + x; }
            }
            if (best < 0) return false;
            var rev = new List<Vector2>();
            for (int n = best; n >= 0; n = prev[n % _w, n / _w]) rev.Add(new Vector2(n % _w, n / _w));
            rev.Reverse(); // [시작 칸, …, 목표 칸]
            bool walking = _path.Count > 0;
            _path.Clear();
            if (walking) _path.AddRange(rev);            // 향하던 칸(= rev[0])까지는 지금 구간 그대로
            else { _path.AddRange(rev); _segDur = 0f; }  // 서 있었으면 먼저 지금 칸 중심으로 맞춘 뒤 출발
            PlaceMarker(_goal, best % _w, best / _w);
            _goal.sortingOrder -= 1;
            return true;
        }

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
                    // 가로 60px/s, 세로 30px/s(= 프레임당 1px·0.5px): 축 한 칸 0.27초, 대각선 한 칸 0.53초. 달리기는 2배.
                    _segDur = Mathf.Max(Mathf.Abs(d.x) / 60f, Mathf.Abs(d.y) / SpeedY) / (_run ? 2f : 1f);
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
                string dir = _north ? "ne" : "se";
                string tag = (moving ? "walk_" : "idle_") + dir;
                string exact = (moving ? "walk_" : "idle_") + (_north ? "n" : "s") + (_west ? "w" : "e");
                if (_heroAnim.Has(exact)) { tag = exact; _heroSr.flipX = false; } else _heroSr.flipX = _west;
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
            _cam.transform.localPosition = Px(feet + new Vector2(0, 14)) + new Vector3(0, 0, -10f);
        }

        void UpdateFoes()
        {
            foreach (var f in _foes)
            {
                Vector2 to = _pos - f.Pos;
                float dist = to.magnitude;
                bool sameLevel = Height(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y)) <= 1;
                f.Chasing = !Paused && sameLevel && dist < 3.6f;
                Vector2 step;
                if (f.Chasing) step = to.normalized * 1.9f * Time.deltaTime;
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
                string tag = f.Anim.Has("walk_in") ? "walk_in" : "idle";
                if (f.Anim.CurrentTag != tag) f.Anim.Play(tag, loop: true);
                float sdx = _top ? step.x : step.x - step.y; // 화면에서 오른쪽으로 가는가
                if (Mathf.Abs(sdx) > 0.0001f) f.Sr.flipX = sdx > 0; // 고블린 그림은 왼쪽을 봄
                Vector2 feet = ToScreen(f.Pos.x, f.Pos.y) + new Vector2(0, -2);
                f.Tr.localPosition = Px(feet);
                f.Sr.sortingOrder = Mathf.RoundToInt(Depth(f.Pos.x, f.Pos.y) * 10f) + 6;
                f.Alert.enabled = f.Chasing;
                f.Alert.transform.localPosition = Px(feet + new Vector2(0, 40));
                if (!Paused && dist < 0.55f) StartCoroutine(Encounter(f));
            }
        }

        IEnumerator Encounter(Foe f)
        {
            _busy = true;
            _fighting = f;
            f.Alert.enabled = true;
            AudioManager.SfxOr("sfx_encounter", "sfx_parry", 0.7f);
            Toast(StoryDb.Text("ch1_battle_banner", "이끼 고블린과 마주쳤다!"));
            PlayHero(false);
            for (int i = 0; i < 4; i++) // 깜빡임으로 전환을 알림
            {
                _cam.backgroundColor = Color.white; _heroSr.color = f.Sr.color = new Color(1f, 1f, 1f, 0.3f);
                yield return new WaitForSeconds(0.07f);
                _cam.backgroundColor = Palette.K('a'); _heroSr.color = f.Sr.color = Color.white;
                yield return new WaitForSeconds(0.07f);
            }
            GameRoot.Instance.StartBattleFromField(Enemies.MossGoblin, FoeFlag(Mathf.RoundToInt(f.Home.x), Mathf.RoundToInt(f.Home.y)));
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

        /// <summary>칸 표시용 마름모 32×16: 테두리만, 또는 안쪽을 반투명으로 채움.</summary>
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
