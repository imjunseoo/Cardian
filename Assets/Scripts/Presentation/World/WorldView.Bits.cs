using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 12-08 비주얼: 새 그림 없이 코드로 그리는 타격 보조 효과.
    /// 부스러기(1~2px 조각이 튀었다 떨어짐) · 빛 번짐(점무늬 원) · 발밑 그림자.
    /// 모두 월드 px 격자에 붙여 도트가 뭉개지지 않는다. 히트스톱(WorldTime.Frozen) 동안은 같이 멈춘다.
    /// </summary>
    public sealed partial class WorldView
    {
        static Sprite _pixel;
        static readonly Dictionary<int, Sprite> Glows = new Dictionary<int, Sprite>();

        static Sprite PixelSprite()
        {
            if (_pixel != null) return _pixel;
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            t.SetPixel(0, 0, Color.white); t.Apply();
            return _pixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), Placeholder.PPU);
        }

        /// <summary>타격 부스러기 n개. dir = 튀는 쪽(+1 오른쪽, −1 왼쪽).</summary>
        public void Debris(Vector2 at, Color c, int n, int dir)
        {
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Bit");
                go.transform.SetParent(_fxRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PixelSprite();
                sr.sortingOrder = 64;
                sr.color = i % 3 == 0 ? Color.white : c;
                // 12-09 사용자 "파티클이 너무 빨라 안 보임": 속도 ½ · 중력 ½ · 수명 ×1.7 · 2px 조각을 더 많이
                float s = Random.value < 0.6f ? 2f : 1f;
                go.transform.localScale = new Vector3(s, s, 1f);
                var v = new Vector2(dir * Random.Range(12f, 42f), Random.Range(28f, 62f));
                go.AddComponent<HitBit>().Begin(at + new Vector2(Random.Range(-2, 3), Random.Range(-2, 3)), v, Random.Range(0.65f, 1.05f), sr);
            }
        }

        /// <summary>점무늬 빛 번짐(반지름 r px). 기본은 인물 뒤(order 5)에 깔려 타격점이 튄다.</summary>
        public void Glow(Vector2 at, Color c, int r, float life, int order = 5, float alpha = 0.65f)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(_fxRoot, false);
            go.transform.localPosition = new Vector3(Mathf.Round(at.x) / Placeholder.PPU, Mathf.Round(at.y) / Placeholder.PPU, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GlowSprite(r);
            sr.sortingOrder = order;
            c.a = alpha; // 인물 뒤(배경 위)에 깔려 맞은 인물이 빛 앞에 실루엣으로 선다
            sr.color = c;
            go.AddComponent<HitBit>().BeginFade(life, sr);
            // 빛 번짐이 주변도 그 색으로 밝힌다(12-09 라이팅) — 스킬·타격마다 땅·인물에 빛이 비친다
            LightSpot.Flash(_fxRoot, go.transform.position, Mathf.Clamp(r * 3f, 28f, 100f), c, Mathf.Min(1f, 0.5f + alpha * 0.8f), life * 1.1f);
        }

        /// <summary>전투원 둘레 빛(어두운 층에서만): 주인공은 따뜻하게, 적은 차갑게 → 밤에도 인물이 묻히지 않는다.</summary>
        void FighterLights()
        {
            float px = 1f / Placeholder.PPU;
            var h = LightSpot.Spot(Hero.transform, Hero.transform.position + new Vector3(0f, 16f * px, 0f), 56, new Color(1f, 0.9f, 0.76f), 0.65f, 0.9f);
            if (h != null) h.Day = 0f;
            foreach (var f in Foes)
            {
                var s = LightSpot.Spot(f.transform, f.transform.position + new Vector3(0f, 16f * px, 0f), 46, new Color(0.86f, 0.86f, 1f), 0.4f, 0.9f);
                if (s != null) s.Day = 0f;
            }
        }

        static Sprite GlowSprite(int r)
        {
            r = Mathf.Clamp(r, 3, 40);
            if (Glows.TryGetValue(r, out var s) && s != null) return s;
            int n = r * 2 + 1;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - r) * (x - r) + (y - r) * (y - r)) / r; // 0 가운데 .. 1 가장자리
                    float k = 1f - d;                                                // 가운데일수록 진함
                    float b = (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
                    // 가운데 단단한 원 + 바깥은 점무늬로 옅어짐(가장자리 2단계)
                    float a = d > 1f ? 0f : k > 0.55f ? 1f : k > 0.25f ? (b < 0.6f ? 0.7f : 0f) : (b < 0.25f ? 0.5f : 0f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px); t.Apply();
            return Glows[r] = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), Placeholder.PPU);
        }

        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        static readonly Dictionary<int, Sprite> Shadows = new Dictionary<int, Sprite>();

        /// <summary>발밑 그림자(너비 w px, 높이 5px 납작한 타원, 가장자리 점무늬).</summary>
        public static Sprite ShadowSprite(int w)
        {
            w = Mathf.Clamp(w | 1, 9, 61);
            if (Shadows.TryGetValue(w, out var s) && s != null) return s;
            const int h = 5;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color[w * h];
            float[] rows = { 0.62f, 0.92f, 1f, 0.92f, 0.62f };
            for (int y = 0; y < h; y++)
            {
                float half = w * 0.5f * rows[y];
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f);
                    float a = dx > half ? 0f : dx > half - 2f ? (((x + y) & 1) == 0 ? 1f : 0f) : 1f;
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(px); t.Apply();
            return Shadows[w] = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Placeholder.PPU);
        }
    }

    /// <summary>부스러기 하나(포물선 → 바닥에서 한 번 튐 → 사라짐) 또는 제자리에서 옅어지는 빛.</summary>
    public sealed class HitBit : MonoBehaviour
    {
        Vector2 _p, _v;
        float _t, _life;
        bool _fly;
        SpriteRenderer _sr;
        Color _c;

        public void Begin(Vector2 p, Vector2 v, float life, SpriteRenderer sr)
        {
            _p = p; _v = v; _life = life; _sr = sr; _c = sr.color; _fly = true;
            Place();
        }

        public void BeginFade(float life, SpriteRenderer sr) { _life = Mathf.Max(0.02f, life); _sr = sr; _c = sr.color; }

        void Place() => transform.localPosition = new Vector3(Mathf.Round(_p.x) / Placeholder.PPU, Mathf.Round(_p.y) / Placeholder.PPU, 0f);

        void Update()
        {
            float dt = WorldTime.Dt;
            if (dt <= 0f) return;
            _t += dt;
            if (_fly)
            {
                _v.y -= 150f * dt;
                _p += _v * dt;
                if (_p.y < Layout.GroundY && _v.y < 0f) { _p.y = Layout.GroundY; _v.y *= -0.35f; _v.x *= 0.5f; }
                Place();
            }
            float k = _t / _life;
            var c = _c;
            c.a = _c.a * (_fly ? (k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f) : 1f - k * k); // 빛은 처음에 오래 머물다 사라짐
            _sr.color = c;
            if (_t >= _life) Destroy(gameObject);
        }
    }
}
