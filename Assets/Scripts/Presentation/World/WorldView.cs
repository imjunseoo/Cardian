using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>화면 배치 상수(ASSET_SPEC 1절). UI는 960×540 격자, 게임 화면 월드는 240×140 px.</summary>
    public static class Layout
    {
        public const int UiW = 960, UiH = 540;
        public const int WorldW = 240, WorldH = 140;
        public const int WorldToUi = 3;              // 월드 1px = UI 3px = 화면 6px
        public const int GameX = 240, GameY = 0;     // 게임 화면 UI 위치(왼쪽 위)
        public const int GroundY = 24;
        public const int HeroX = 72, EnemyX = 168;
        public const int ClashHeroX = 108, ClashEnemyX = 132; // ASSET_SPEC 1절·FX_LOG 1-6: 간격 24px

        /// <summary>월드 px(왼쪽 아래 원점) → UI px(왼쪽 위 원점).</summary>
        public static Vector2 WorldToUiPos(Vector2 w) => new Vector2(GameX + w.x * WorldToUi, GameY + (WorldH - w.y) * WorldToUi);
    }

    /// <summary>
    /// 로우픽셀 월드: 240×140 렌더 텍스처에 그린다(UI가 ×3으로 표시). 배경 레이어, 두 전투원, 월드 이펙트.
    /// </summary>
    public sealed partial class WorldView : MonoBehaviour
    {
        public RenderTexture Texture { get; private set; }
        public FighterView Hero { get; private set; }
        /// <summary>적 자리 3개(앞에서부터). 싸움마다 SetupFoes로 그림·자리를 정하고 안 쓰는 자리는 끈다.</summary>
        public readonly FighterView[] Foes = new FighterView[3];
        public FighterView Enemy => Foes[0];
        static readonly int[][] FoeX = { new[] { Layout.EnemyX }, new[] { 158, 194 }, new[] { 142, 172, 202 } }; // UI_SPEC 12-1: 30px 이상 떨어져야 머리 위 표시가 안 겹친다
        Camera _cam;
        Transform _fxRoot;
        SpriteRenderer _dim, _flash;
        Coroutine _dimCo, _flashCo;
        float _dimHold;

        public static WorldView Create()
        {
            var go = new GameObject("World");
            var w = go.AddComponent<WorldView>();
            w.Build();
            return w;
        }

        void Build()
        {
            Texture = new RenderTexture(Layout.WorldW, Layout.WorldH, 16, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point,
                antiAliasing = 1,
                name = "WorldRT",
            };
            Texture.Create();

            var camGo = new GameObject("WorldCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(Layout.WorldW / 2f / Placeholder.PPU, Layout.WorldH / 2f / Placeholder.PPU, -10f);
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = Layout.WorldH / 2f / Placeholder.PPU;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Palette.Black;
            _cam.targetTexture = Texture;
            _cam.allowMSAA = false;
            _cam.allowHDR = false;
            WorldLight.Attach(_cam); // 빛 지도(12-09 라이팅)

            BuildBackground();
            Hero = FighterView.Create(transform, "Hero", GameAssets.Instance.Anim("heroine") ?? Placeholder.Heroine(), 10);
            for (int i = 0; i < Foes.Length; i++)
                Foes[i] = FighterView.Create(transform, "Enemy" + (i + 1), GameAssets.Instance.Anim("moss_goblin") ?? Placeholder.MossGoblin(), 9 - i);
            Foes[1].gameObject.SetActive(false); Foes[2].gameObject.SetActive(false);
            FighterLights();
            _fxRoot = new GameObject("FX").transform;
            _fxRoot.SetParent(transform, false);
            _dim = Cover("Dim", 0, Palette.Ink);     // 배경(−100~−70)과 전투원(9·10) 사이: 배경만 어두워진다
            _flash = Cover("Flash", 200, Color.white); // 전부 위
        }

        SpriteRenderer Cover(string name, int order, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(Layout.WorldW / 2f / Placeholder.PPU, Layout.WorldH / 2f / Placeholder.PPU, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Placeholder.White(); // 4×4 px
            go.transform.localScale = new Vector3(Layout.WorldW / 4f + 2f, Layout.WorldH / 4f + 2f, 1f);
            sr.sortingOrder = order;
            color.a = 0f;
            sr.color = color;
            return sr;
        }

        /// <summary>큰 기술 연출: 배경을 alpha만큼 어둡게(0 = 해제).</summary>
        public void Dim(float alpha, float dur)
        {
            _dimHold = alpha;
            if (_dimCo != null) StopCoroutine(_dimCo);
            _dimCo = StartCoroutine(FadeCo(_dim, alpha, dur));
        }

        /// <summary>화면 전체 번쩍(alpha에서 0으로).</summary>
        public void Flash(Color color, float alpha, float dur)
        {
            // 12-08 비주얼: 큰 번쩍(≥0.5)은 화면을 하얗게 덮지 않고 배경만 확 어두워졌다 돌아온다(인물·이펙트는 밝게 남아 튄다) + 옅은 빛
            if (alpha >= 0.5f) { Pulse(Mathf.Min(0.72f, alpha * 0.8f), Mathf.Max(0.14f, dur * 3f)); alpha *= 0.4f; }
            if (_flashCo != null) StopCoroutine(_flashCo);
            color.a = alpha;
            _flash.color = color;
            _flashCo = StartCoroutine(FadeCo(_flash, 0f, dur));
        }

        /// <summary>배경을 순간 a만큼 어둡게 했다가 back초에 걸쳐 원래(Dim 유지값)로.</summary>
        public void Pulse(float a, float back)
        {
            if (_dimCo != null) StopCoroutine(_dimCo);
            var c = _dim.color; c.a = Mathf.Max(c.a, a); _dim.color = c;
            _dimCo = StartCoroutine(FadeCo(_dim, _dimHold, back));
        }

        public void ResetCovers()
        {
            _dimHold = 0f;
            if (_dimCo != null) StopCoroutine(_dimCo);
            if (_flashCo != null) StopCoroutine(_flashCo);
            var c = _dim.color; c.a = 0f; _dim.color = c;
            c = _flash.color; c.a = 0f; _flash.color = c;
        }

        static IEnumerator FadeCo(SpriteRenderer sr, float to, float dur)
        {
            var c = sr.color;
            float from = c.a;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                c.a = Mathf.Lerp(from, to, t / dur);
                sr.color = c;
                yield return null;
            }
            c.a = to;
            sr.color = c;
        }

        static readonly (string layer, int order)[] BgLayers =
        {
            ("sky", -100), ("far", -90), ("mid", -80), ("ground", -70), ("front", 100),
        };

        string _bgName;

        /// <summary>전투 배경을 바꾼다(싸움마다 EncounterDef.Bg). 그림이 없으면 숲.</summary>
        public void SetBackground(string name)
        {
            if (string.IsNullOrEmpty(name) || GameAssets.Instance.SpritesOf(name).Count == 0) name = "forest_bg";
            if (name == _bgName) return;
            foreach (Transform c in transform) if (c.name.StartsWith("Bg_")) Destroy(c.gameObject);
            BuildBackground(name);
        }

        void BuildBackground(string name = "forest_bg")
        {
            _bgName = name;
            var a = GameAssets.Instance;
            var parts = a.SpritesOf(name);
            int placed = 0;
            foreach (var (layer, order) in BgLayers)
            {
                foreach (var ns in parts)
                {
                    string n = ns.name.Substring(name.Length + 1).ToLowerInvariant();
                    if (n != layer && !n.StartsWith(layer + "_") && !n.EndsWith("_" + layer)) continue;
                    AddBg(ns.sprite, order, layer, canvasPivot: true);
                    placed++;
                    break;
                }
            }
            if (placed == 0)
            {
                var one = a.Sprite(name);
                AddBg(one != null ? one : Placeholder.ForestBackground(), -100, "bg");
            }
        }

        void AddBg(Sprite s, int order, string name, bool canvasPivot = false)
        {
            var go = new GameObject("Bg_" + name);
            go.transform.SetParent(transform, false);
            // 레이어별 임포트는 캔버스 왼쪽 아래 피벗(잘린 레이어도 원래 자리) → 원점에 그대로. 한 장짜리·임시 그림만 경계로 맞춤.
            var b = s.bounds;
            go.transform.localPosition = canvasPivot ? Vector3.zero : new Vector3(-b.min.x, -b.min.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.color = DepthTint(name);
        }

        /// <summary>12-08 비주얼: 배경이 인물만큼 밝고 촘촘해 인물이 묻힘 → 먼 층일수록 살짝 어둡고 푸르게.</summary>
        static Color DepthTint(string layer) => layer switch
        {
            "sky" => new Color(0.84f, 0.86f, 0.95f),
            "far" => new Color(0.76f, 0.79f, 0.90f),
            "mid" => new Color(0.84f, 0.86f, 0.93f),
            "ground" => new Color(0.93f, 0.93f, 0.96f),
            "front" => Color.white, // 앞 가림막은 반투명 테두리가 있어 어둡게 하면 네모가 드러남(12-08 캡처) → 그대로
            _ => new Color(0.84f, 0.86f, 0.93f),
        };

        /// <summary>월드 이펙트 재생(px 좌표, 끝나면 삭제). 아트가 없으면 임시 섬광.</summary>
        public void Fx(string name, Vector2 px, int order = 50, string tag = "play", bool flipX = false, Color32? phColor = null, int phSize = 16, Color? tint = null)
            => FxObject(name, px, order, tag, false, flipX, phColor, phSize, tint);

        /// <summary>움직이는 이펙트용: 만든 오브젝트를 돌려준다(MoveFx로 옮기고, loop면 호출한 쪽이 Destroy).</summary>
        public GameObject FxObject(string name, Vector2 px, int order = 50, string tag = "play", bool loop = false, bool flipX = false, Color32? phColor = null, int phSize = 16, Color? tint = null)
        {
            var set = GameAssets.Instance.Anim(name) ?? Placeholder.Burst(name, phSize, phColor ?? Palette.Gold);
            var go = new GameObject(name);
            go.transform.SetParent(_fxRoot, false);
            MoveFx(go, px);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            sr.flipX = flipX;
            if (tint.HasValue) sr.color = tint.Value;
            var anim = go.AddComponent<SpriteAnimator>();
            anim.SetSet(set);
            if (set.Get(tag) == null) { tag = set.Get("play") != null ? "play" : (set.clips.Count > 0 ? set.clips[0].tag : null); loop = false; }
            if (tag == null) { Destroy(go); return null; }
            if (loop) anim.Play(tag, loop: true);
            else anim.Play(tag, loop: false, onDone: () => { if (go != null) Destroy(go); });
            return go;
        }

        public static void MoveFx(GameObject go, Vector2 px)
        {
            if (go != null) go.transform.localPosition = new Vector3(Mathf.Round(px.x) / Placeholder.PPU, Mathf.Round(px.y) / Placeholder.PPU, 0f);
        }

        /// <summary>사슬: 두 점 사이에 fx_chain/link를 반복 배치(지속 시간 뒤 삭제).</summary>
        /// <summary>
        /// 사슬(FX_LOG 1-4): 끝(tip)이 손 → 적으로 날아가고, 지나간 자리에 link(16px 타일, 끝에서 손 쪽으로)가 깔린다.
        /// 주인공이 당겨 날아오면 ConsumeBefore(손 x)로 지나간 링크부터 지운다. Destroy(gameObject)로 전체 삭제.
        /// </summary>
        public ChainFx Chain(Vector2 from, Vector2 to, float flyTime)
        {
            var go = new GameObject("Chain");
            go.transform.SetParent(_fxRoot, false);
            var c = go.AddComponent<ChainFx>();
            c.Begin(from, to, flyTime);
            return c;
        }

        /// <summary>이번 싸움의 적들을 자리에 세운다(그림·색·제자리). 전용 그림이 없으면 대신 쓸 그림 + 색으로 구분.</summary>
        public void SetupFoes(IReadOnlyList<BattleFoe> foes)
        {
            var a = GameAssets.Instance;
            int n = Mathf.Clamp(foes.Count, 1, Foes.Length);
            for (int i = 0; i < Foes.Length; i++)
            {
                var v = Foes[i];
                bool on = i < n;
                v.gameObject.SetActive(on);
                if (!on) continue;
                var d = foes[i].Def;
                var set = !string.IsNullOrEmpty(d.Art) ? a.Anim(d.Art) : null;
                bool own = set != null;
                set = set ?? (!string.IsNullOrEmpty(d.ArtAlt) ? a.Anim(d.ArtAlt) : null) ?? a.Anim("moss_goblin") ?? Placeholder.MossGoblin();
                v.Anim.SetSet(set, "idle");
                v.BaseTint = own ? Color.white : new Color(d.TintR, d.TintG, d.TintB, 1f);
                v.Sr.color = v.BaseTint;
                v.Sr.enabled = true;
                v.OffsetX = v.OffsetY = 0;
                v.Hold = false;
                v.HomeX = FoeX[n - 1][i];
            }
        }

        /// <summary>
        /// 싸움 중 들어온 적(보스의 졸개 부르기): 그 칸 그림만 새로 세우고, 살아 있는 수에 맞춰 모두의 제자리(HomeX)를 다시 정한다.
        /// 새 적은 화면 오른쪽 밖에서 시작(연출이 걸어 들어오게).
        /// </summary>
        public void AddFoe(int index, IReadOnlyList<BattleFoe> foes)
        {
            var a = GameAssets.Instance;
            int n = Mathf.Clamp(foes.Count, 1, Foes.Length);
            var v = Foes[index];
            v.gameObject.SetActive(true);
            var d = foes[index].Def;
            var set = !string.IsNullOrEmpty(d.Art) ? a.Anim(d.Art) : null;
            bool own = set != null;
            set = set ?? (!string.IsNullOrEmpty(d.ArtAlt) ? a.Anim(d.ArtAlt) : null) ?? a.Anim("moss_goblin") ?? Placeholder.MossGoblin();
            v.Anim.SetSet(set, "walk_in");
            v.BaseTint = own ? Color.white : new Color(d.TintR, d.TintG, d.TintB, 1f);
            v.Sr.color = v.BaseTint;
            v.Sr.enabled = true;
            v.OffsetX = v.OffsetY = 0;
            v.Hold = false;
            for (int i = 0; i < n; i++) Foes[i].HomeX = FoeX[n - 1][i];
            v.SetX(Layout.WorldW + 24);
        }

        /// <summary>적 소멸 등: 전투원 숨기기/보이기.</summary>
        public void SetVisible(FighterView f, bool on) => f.Sr.enabled = on;

        // ───────────── 흔들림(월드 카메라를 월드 px 단위로) ─────────────
        // 화면 흔들림의 주 연출은 UI(게임 화면 RawImage)를 UI px 단위로 흔드는 BattleUi.Shake.
    }
}
