using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 2D 라이팅(12-09 사용자 "라이팅 넣어 줘"): 새 그림·URP 2D 조명 없이, 화면 단위 "빛 지도"로 한다.
    ///  · 게임 카메라(필드·전투)마다 자식 빛 카메라 하나 → 레이어 8("Light")의 광원(LightSpot)만 렌더 텍스처에 그린다.
    ///  · 게임 화면 RawImage의 WorldGrade 셰이더가 장면 × (주변광 + 빛 지도)로 곱한다.
    ///    → 캐릭터·지형·FX 모두 같은 빛을 받고, 스프라이트 재질을 바꿀 필요가 없다.
    ///  · 주변광은 층 분위기(Look.Mood.Amb): 낮은 층 = 1(그대로), 높은 층 = 어두워져 모닥불·등불·주인공 등불이 돋보인다.
    /// </summary>
    public sealed class WorldLight : MonoBehaviour
    {
        public const int Layer = 8;      // 광원(LightSpot) → 빛 지도
        public const int ShadeLayer = 9; // 해 그림자(CastShade) → 그림자 지도(12-09 라이팅 2)
        static readonly List<WorldLight> All = new List<WorldLight>();

        /// <summary>0 = 낮(주변광 1) … 1 = 가장 어두운 밤. 광원 세기를 낮·밤에 맞출 때 쓴다.</summary>
        public static float Dark { get; private set; }

        /// <summary>광원·그림자 끄기(캡처 -cdNoLight · 개발자 도구). 주변광은 그대로.</summary>
        public static bool NoLight = DebugAutomation.Flag("-cdNoLight");
        Camera _main, _cam, _shadeCam;
        RawImage _view;
        RenderTexture _rt, _shadeRt;

        /// <summary>게임 카메라에 빛 카메라·그림자 카메라를 붙인다(게임 카메라는 그 두 레이어를 안 그리게).</summary>
        public static WorldLight Attach(Camera main)
        {
            if (main == null) return null;
            var w = main.GetComponent<WorldLight>();
            if (w != null) return w;
            w = main.gameObject.AddComponent<WorldLight>();
            w._main = main;
            main.cullingMask &= ~((1 << Layer) | (1 << ShadeLayer));
            w._cam = SubCamera(main, "LightCamera", Layer);
            w._shadeCam = SubCamera(main, "ShadeCamera", ShadeLayer);
            All.Add(w);
            return w;
        }

        static Camera SubCamera(Camera main, string name, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(main.transform, false);
            var c = go.AddComponent<Camera>();
            c.orthographic = true;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Color.clear; // 0은 색 공간과 상관없이 0
            c.cullingMask = 1 << layer;
            c.allowMSAA = false;
            c.allowHDR = false;
            c.nearClipPlane = main.nearClipPlane;
            c.farClipPlane = main.farClipPlane;
            c.depth = main.depth - 1;
            return c;
        }

        void OnDestroy()
        {
            All.Remove(this);
            Free(_cam, ref _rt);
            Free(_shadeCam, ref _shadeRt);
        }

        static void Free(Camera c, ref RenderTexture rt)
        {
            if (rt == null) return;
            if (c != null) c.targetTexture = null;
            rt.Release();
            Destroy(rt);
            rt = null;
        }

        /// <summary>Look.Apply가 부른다: 이 화면(RawImage)을 그리는 카메라의 빛·그림자 지도를 잇고, 낮·밤 정도를 정한다.</summary>
        public static void Bind(RawImage img, Color amb)
        {
            Dark = Mathf.Clamp01((1f - (amb.r + amb.g + amb.b) / 3f) / 0.4f);
            if (img == null) return;
            foreach (var w in All)
                if (w != null && w._main != null && w._main.targetTexture != null && w._main.targetTexture == img.texture) { w._view = img; w.Sync(); }
        }

        void LateUpdate() => Sync();

        /// <summary>보조 카메라의 렌더 텍스처를 게임 화면과 같은 크기로(필드 줌이 바뀌면 다시).</summary>
        static void Fit(Camera c, ref RenderTexture rt, RenderTexture src, string name)
        {
            if (rt == null || rt.width != src.width || rt.height != src.height)
            {
                Free(c, ref rt);
                rt = new RenderTexture(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                { filterMode = FilterMode.Point, antiAliasing = 1, name = name };
                rt.Create();
                c.targetTexture = rt;
            }
        }

        void Sync()
        {
            if (_main == null || _cam == null || _shadeCam == null) return;
            var src = _main.targetTexture;
            if (src == null) return;
            Fit(_cam, ref _rt, src, "LightRT");
            Fit(_shadeCam, ref _shadeRt, src, "ShadeRT");
            _cam.orthographicSize = _shadeCam.orthographicSize = _main.orthographicSize;
            if (_view != null && _view.texture == src)
            {
                var m = _view.material;
                if (m != null && m.HasProperty("_LightTex"))
                {
                    m.SetTexture("_LightTex", _rt);
                    m.SetTexture("_ShadeTex", _shadeRt);
                    m.SetFloat("_LightOn", NoLight ? 0f : 1f);
                    var v = _main.backgroundColor.linear; // 빈 하늘 색: 그림자가 지도 밖 하늘에 떨어지지 않게(WorldGrade가 이 색인 곳은 건너뜀)
                    m.SetVector("_VoidCol", new Vector4(v.r, v.g, v.b, 1f));
                }
            }
        }

        // ── 광원 공용 ──
        static Material _mat, _shadeMat, _maskMat;
        static bool _looked, _shadeLooked, _maskLooked;

        /// <summary>그림자 지우개(사물 자신의 실루엣 자리 = 그림자 0).</summary>
        internal static Material MaskMat
        {
            get
            {
                if (_maskMat == null && !_maskLooked)
                {
                    _maskLooked = true;
                    var sh = Resources.Load<Shader>("Shaders/ShadowMask");
                    if (sh != null) _maskMat = new Material(sh) { name = "ShadowMask" };
                }
                return _maskMat;
            }
        }

        internal static Material ShadeMat
        {
            get
            {
                if (_shadeMat == null && !_shadeLooked)
                {
                    _shadeLooked = true;
                    var sh = Resources.Load<Shader>("Shaders/ShadowBlob");
                    if (sh != null) _shadeMat = new Material(sh) { name = "ShadowBlob" };
                }
                return _shadeMat;
            }
        }
        static readonly Dictionary<int, Sprite> Blobs = new Dictionary<int, Sprite>();
        static readonly float[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        internal static Material BlobMat
        {
            get
            {
                if (_mat == null && !_looked)
                {
                    _looked = true;
                    var sh = Resources.Load<Shader>("Shaders/LightBlob");
                    if (sh != null) _mat = new Material(sh) { name = "LightBlob" };
                }
                return _mat;
            }
        }

        /// <summary>
        /// 둥근 빛 그림(1px = 그림 1px): 알파 = 빛 세기, 5단계로 끊고 경계는 4×4 바이어 점무늬.
        /// 세로 반지름 = 반지름 × squash(필드 바닥 빛은 납작하게). 반지름·납작함별로 한 번만 만든다.
        /// </summary>
        internal static Sprite Blob(int r, float squash)
        {
            r = Mathf.Clamp(r, 4, 120);
            int ry = Mathf.Max(2, Mathf.RoundToInt(r * squash));
            int key = r * 1000 + ry;
            if (Blobs.TryGetValue(key, out var s) && s != null) return s;
            int w = r * 2 + 1, h = ry * 2 + 1;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - r) / (float)r, dy = (y - ry) / (float)ry;
                    float f = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    f = f * f * (1.6f - 0.6f * f);                                   // 가운데는 넓게, 끝은 길게 옅어짐
                    float b = (Bayer4[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
                    float v = Mathf.Clamp01(Mathf.Floor(f * 5f + b) / 5f);           // 5단계 + 점무늬 경계
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(v * 255f));
                }
            t.SetPixels32(px);
            t.Apply();
            s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Placeholder.PPU, 0, SpriteMeshType.FullRect);
            Blobs[key] = s;
            return s;
        }
    }

    /// <summary>
    /// 광원 하나: 둥근 빛(반지름 px, 납작함), 색 × 세기. 낮·밤(WorldLight.Dark)에 따라 세기를 바꾸고,
    /// 흔들림(모닥불)·맥동(룬)·사라짐(스킬 섬광)을 준다. 부모(소품·인물)를 따라 움직인다.
    /// </summary>
    public sealed class LightSpot : MonoBehaviour
    {
        public Color Color = Color.white;
        /// <summary>밤(Dark = 1) 세기(0..1).</summary>
        public float Intensity = 0.5f;
        /// <summary>낮(Dark = 0)에는 Intensity × Day. 1 = 낮에도 그대로, 0 = 밤에만.</summary>
        public float Day = 1f;
        public float Flicker, Pulse;
        /// <summary>0보다 크면 그 시간 동안 사라진다(스킬 섬광).</summary>
        public float Life = -1f;

        float _age, _seed;
        SpriteRenderer _sr;

        /// <summary>광원을 세운다. worldPos = 월드 좌표(유닛), radiusPx = 반지름(그림 px), squash = 세로 납작함(필드 바닥 빛은 0.6쯤).</summary>
        public static LightSpot Spot(Transform parent, Vector3 worldPos, float radiusPx, Color c, float intensity, float squash = 1f)
        {
            var mat = WorldLight.BlobMat;
            if (mat == null || parent == null) return null;
            var go = new GameObject("Light") { layer = WorldLight.Layer };
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(worldPos.x, worldPos.y, parent.position.z);
            var ps = parent.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(ps.x)), 1f / Mathf.Max(0.001f, Mathf.Abs(ps.y)), 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldLight.Blob(Mathf.RoundToInt(radiusPx), squash);
            sr.sharedMaterial = mat;
            var s = go.AddComponent<LightSpot>();
            s._sr = sr;
            s.Color = c;
            s.Intensity = intensity;
            s._seed = Random.value * 100f;
            s.Apply();
            return s;
        }

        /// <summary>잠깐 번쩍이고 사라지는 빛(스킬·타격). 낮에도 보이게 Day를 높게.</summary>
        public static LightSpot Flash(Transform parent, Vector3 worldPos, float radiusPx, Color c, float intensity, float life)
        {
            var s = Spot(parent, worldPos, radiusPx, c, intensity, 0.8f);
            if (s == null) return null;
            s.Day = 0.7f;
            s.Life = Mathf.Max(0.05f, life);
            s.Apply();
            return s;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (Life > 0f && _age >= Life) { Destroy(gameObject); return; }
            Apply();
        }

        void Apply()
        {
            if (_sr == null) return;
            float k = Intensity * Mathf.Lerp(Day, 1f, WorldLight.Dark);
            if (Flicker > 0f) k *= 1f + Flicker * (Mathf.PerlinNoise(_seed, _age * 7f) - 0.5f) * 2f;
            if (Pulse > 0f) k *= 1f + Pulse * Mathf.Sin(_age * 2.4f + _seed);
            if (Life > 0f) { float t = 1f - _age / Life; k *= t * t; }
            // 정점 색: rgb는 선형으로 바뀌어 들어가므로 미리 감마로(빛 색 = 적은 값 그대로), 알파 = 세기
            _sr.color = new Color(Mathf.LinearToGammaSpace(Color.r), Mathf.LinearToGammaSpace(Color.g), Mathf.LinearToGammaSpace(Color.b), Mathf.Clamp01(k));
        }
    }
}
