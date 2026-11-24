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
        public const int ViewW = 320, ViewH = 180;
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
        TextMeshProUGUI _toast;
        Transform _world;
        readonly List<SpriteRenderer> _water = new List<SpriteRenderer>();
        Sprite _waterA, _waterB;

        // 주인공
        Transform _hero;
        SpriteRenderer _heroSr, _heroShadow;
        SpriteAnimator _heroAnim;
        bool _fieldArt, _topArt, _north, _west, _sideways;

        // 좌클릭 상호작용 대상(상자·기둥·붉은 나무)
        sealed class Thing { public char Kind; public SpriteRenderer Sr; public bool Used; }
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
            f.Build();
            return f;
        }

        // ───────────────────────── 지도 ─────────────────────────

        char At(int gx, int gy) => gx < 0 || gy < 0 || gx >= _w || gy >= _h ? ' ' : _t[gx, gy];

        /// <summary>높이(반 칸 단위). 못 가는 곳은 -1.</summary>
        int Height(int gx, int gy)
        {
            switch (At(gx, gy))
            {
                case '.': case ',': case '=': case 'B': case 'S': case 'G': return 0;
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
            _h = Rows.Length;
            _w = Rows[0].Length;
            _t = new char[_w, _h];
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                    _t[x, y] = x < Rows[y].Length ? Rows[y][x] : ' ';

            _rt = new RenderTexture(ViewW, ViewH, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, antiAliasing = 1, name = "FieldRT" };
            _rt.Create();
            var camGo = new GameObject("FieldCamera");
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = ViewH / 2f / PPU;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.K('a');
            _cam.targetTexture = _rt;
            _cam.allowMSAA = false;
            _cam.allowHDR = false;

            _world = new GameObject("Map").transform;
            _world.SetParent(transform, false);
            BuildTiles();
            BuildHero();
            BuildUi();
            _cursor = Put("Cursor", _top ? IsoArt.SquareMark("cursor_sq", Palette.A('W', 0.9f), false) : IsoArt.Diamond("cursor", Palette.A('W', 0.9f), false), Vector2.zero, -90);
            _goal = Put("Goal", _top ? IsoArt.SquareMark("goal_sq", Palette.A('B', 0.75f), true) : IsoArt.Diamond("goal", Palette.A('B', 0.75f), true), Vector2.zero, -91);
            _cursor.enabled = _goal.enabled = false;
            _debugClick = DebugAutomation.Arg("-cdFieldClick"); // 캡처용: 그 칸을 우클릭(이동)한 것처럼(첫 프레임 뒤에 적용)
            _debugUse = DebugAutomation.Arg("-cdFieldUse");     // 캡처용: 그 칸을 좌클릭(상호작용)한 것처럼
        }

        string _debugClick, _debugUse;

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
            else if (c == 'G') AddFoe(gx, gy);
            if (sr != null) _things[gy * _w + gx] = new Thing { Kind = c, Sr = sr };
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
                Sprite top = c == '~' ? _waterA : c == 'B' ? bridge : c == '=' ? path : raised ? stone : c == ',' ? grass2 : grass;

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
            if (DebugAutomation.Arg("-cdFieldAt") is string at)
            {
                var p = at.Split(',');
                if (p.Length == 2 && float.TryParse(p[0], out float x) && float.TryParse(p[1], out float y)) _pos = new Vector2(x, y);
            }
            _z = Mathf.Max(0, Height(Mathf.RoundToInt(_pos.x), Mathf.RoundToInt(_pos.y))) * 8f;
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
            _scaler = go.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.referencePixelsPerUnit = 32f;
            Ui.Image(go.transform, "Backdrop", Placeholder.White(), (Color)Palette.Ink).rectTransform.Stretch(-4f);
            var root = Ui.Rect("Root", go.transform);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(Layout.UiW, Layout.UiH);
            var view = new GameObject("View", typeof(RectTransform)).AddComponent<RawImage>();
            view.transform.SetParent(root, false);
            view.texture = _rt;
            view.raycastTarget = false;
            view.rectTransform.Place(0, 0, Layout.UiW, Layout.UiH); // 320×180 ×3 UI px = ×6 화면 px

            var tag = Ui.Panel(root, "Tag", dark: true).rectTransform.Place(8, 8, 264, 40);
            Ui.Text(tag, "T1", _top ? "탑다운 필드 시험판 (F3)" : "아이소메트릭 필드 시험판 (F2)", Ui.Big, Palette.K('7')).rectTransform.Place(8, 5, 290, 14);
            Ui.Text(tag, "T2", "우클릭 이동(누르고 있으면 따라감) · 좌클릭 상호작용", Ui.Small, Palette.K('5')).rectTransform.Place(8, 20, 290, 12);
            Ui.Text(tag, "T3", _top ? "Shift 달리기 · WASD도 가능 · F2 아이소메트릭 · F1 전투" : "Shift 달리기 · F3 탑다운 · F1 전투", Ui.Small, Palette.K('5')).rectTransform.Place(8, 33, 290, 12);
            tag.sizeDelta = new Vector2(304, 50);
            _toast = Ui.Text(root, "Toast", "", Ui.Big, Palette.K('h'), TextAlignmentOptions.Midline).WithShadow();
            _toast.rectTransform.Place(280, 60, 400, 16);
        }

        // ───────────────────────── 켜고 끄기 ─────────────────────────

        public void Show(bool on)
        {
            gameObject.SetActive(on);
            _busy = false;
            StopPath();
        }

        /// <summary>전투에서 돌아옴: 이겼으면 싸운 적이 사라지고, 졌으면 시작 지점으로.</summary>
        public void ReturnFromBattle(bool won)
        {
            Show(true);
            if (_fighting != null && won)
            {
                Destroy(_fighting.Tr.gameObject);
                Destroy(_fighting.Alert.gameObject);
                _foes.Remove(_fighting);
                Toast("이끼 고블린 처치!");
            }
            else if (_fighting != null)
            {
                _pos = _start;
                StopPath();
                _fighting.Pos = _fighting.Home;
                _fighting.Chasing = false;
                Toast("쓰러졌다… 시작 지점에서 다시");
            }
            _fighting = null;
        }

        float _toastUntil;
        void Toast(string s) { _toast.text = s; _toastUntil = Time.unscaledTime + 2.2f; }

        // ───────────────────────── 매 프레임 ─────────────────────────

        void Update()
        {
            float s = Mathf.Min(UnityEngine.Screen.width / (float)Layout.UiW, UnityEngine.Screen.height / (float)Layout.UiH);
            if (s >= 1f) s = Mathf.Floor(s);
            if (!Mathf.Approximately(_scaler.scaleFactor, s)) _scaler.scaleFactor = s;
            if (_toast.text.Length > 0 && Time.unscaledTime > _toastUntil) _toast.text = "";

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
            if (!_busy) MoveHero();
            UpdateFoes();
            PlaceHero();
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
            float vx = (mouse.x - (UnityEngine.Screen.width - Layout.UiW * s) / 2f) / (3f * s);
            float vy = (mouse.y - (UnityEngine.Screen.height - Layout.UiH * s) / 2f) / (3f * s);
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
            // 문구: Docs/STORY/03_text_guide.md 8절(필드 임시 문구). 재화 = 은화(단위 닢).
            if (th.Kind == 'C')
            {
                if (th.Used) Toast("빈 상자다.");
                else { th.Used = true; th.Sr.color = new Color(0.6f, 0.6f, 0.65f); AudioManager.Sfx("sfx_card_place"); Toast("이끼 낀 상자 안에 은화 몇 닢."); }
            }
            else if (th.Kind == 'P') Toast("겹친 잎 세 장 문양. 길드 문장일까?");
            else Toast("바람도 없는데 붉은 잎이 떨어진다.");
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
                f.Chasing = !_busy && sameLevel && dist < 3.6f;
                Vector2 step;
                if (f.Chasing) step = to.normalized * 1.9f * Time.deltaTime;
                else
                {
                    // 순찰: 시작 칸에서 gx 방향으로 ±2칸
                    if (f.Pos.x > f.Home.x + 2f) f.Dir = -1f; else if (f.Pos.x < f.Home.x - 2f) f.Dir = 1f;
                    step = new Vector2(f.Dir, 0) * 0.9f * Time.deltaTime;
                    if (Mathf.Abs(f.Pos.y - f.Home.y) > 0.05f) step.y = Mathf.Sign(f.Home.y - f.Pos.y) * 0.9f * Time.deltaTime;
                }
                if (!_busy)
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
                if (!_busy && dist < 0.55f) StartCoroutine(Encounter(f));
            }
        }

        IEnumerator Encounter(Foe f)
        {
            _busy = true;
            _fighting = f;
            f.Alert.enabled = true;
            AudioManager.Sfx("sfx_parry", 0.7f);
            Toast("이끼 고블린과 마주쳤다!");
            PlayHero(false);
            for (int i = 0; i < 4; i++) // 깜빡임으로 전환을 알림
            {
                _cam.backgroundColor = Color.white; _heroSr.color = f.Sr.color = new Color(1f, 1f, 1f, 0.3f);
                yield return new WaitForSeconds(0.07f);
                _cam.backgroundColor = Palette.K('a'); _heroSr.color = f.Sr.color = Color.white;
                yield return new WaitForSeconds(0.07f);
            }
            GameRoot.Instance.StartBattleFromField();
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
