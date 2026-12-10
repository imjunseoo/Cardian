using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 필드에 떠다니는 것(12-09): 붉은 잎 · 먼지 알갱이를 한 알씩 코드로 띄운다.
    /// 전엔 네모난 영역 애니메이션(fx_red_leaves · fx_dust_motes)을 칸에 몇 개 놓아서, 잎이 그 네모 안에서만 떨어지고
    /// 끝이 보였다(사용자 "끝 네모 구역이 다 보여 부자연스러움"). 이제 지도 전체에 흩어져 생겨나고, 생길 때·사라질 때 옅게 번져 경계가 없다.
    /// 위치는 px 격자에 붙여 도트가 뭉개지지 않게.
    /// </summary>
    public sealed class FieldDrift : MonoBehaviour
    {
        public enum Kind { Leaf, Mote }

        sealed class Bit
        {
            public Transform T;
            public SpriteRenderer Sr;
            public Vector2 P;
            public float Vx, Vy, Sway, SwaySpd, Phase, Age, Life;
            public Color C;
        }

        Kind _kind;
        Rect _area;
        int _order;
        readonly List<Bit> _bits = new List<Bit>();
        static Sprite[] _leaf, _mote;

        static readonly Color[] LeafCols = { new Color(0.80f, 0.24f, 0.22f), new Color(0.91f, 0.42f, 0.24f), new Color(0.62f, 0.15f, 0.20f) };
        static readonly Color[] MoteCols = { new Color(1f, 0.97f, 0.86f), new Color(1f, 0.92f, 0.72f) };

        /// <summary>area = 지도 화면 px 사각형(아래 왼쪽 기준), count = 동시에 떠 있는 수.</summary>
        public static FieldDrift Create(Transform parent, Kind kind, Rect area, int count, int order, int seed)
        {
            var go = new GameObject(kind == Kind.Leaf ? "Leaves" : "Motes");
            go.transform.SetParent(parent, false);
            var d = go.AddComponent<FieldDrift>();
            d._kind = kind; d._area = area; d._order = order;
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++) d._bits.Add(d.Spawn(rng, true));
            return d;
        }

        Bit Spawn(System.Random rng, bool prewarm)
        {
            var go = new GameObject("b");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = _order;
            var b = new Bit { T = go.transform, Sr = sr };
            Reset(b, rng, prewarm);
            return b;
        }

        void Reset(Bit b, System.Random rng, bool prewarm)
        {
            float R() => (float)rng.NextDouble();
            bool leaf = _kind == Kind.Leaf;
            // 지도 아무 데서나 나타나 잠깐 떨어지다(또는 떠다니다) 사라진다 → 어디에도 "구역"이 생기지 않는다
            b.P = new Vector2(_area.xMin + R() * _area.width, _area.yMin + R() * _area.height);
            b.Vy = leaf ? 7f + R() * 7f : -(1.5f + R() * 2.5f);          // 잎 = 아래로, 먼지 = 아주 천천히 위로
            b.Vx = leaf ? 2f + R() * 4f : (R() - 0.5f) * 3f;             // 잎은 바람 따라 오른쪽으로 조금
            b.Sway = leaf ? 3f + R() * 5f : 1f + R() * 2f;
            b.SwaySpd = leaf ? 1.4f + R() * 1.2f : 0.6f + R() * 0.6f;
            b.Phase = R() * 6.28f;
            b.Life = leaf ? 5f + R() * 5f : 4f + R() * 5f;
            b.Age = prewarm ? R() * b.Life : 0f;
            b.C = leaf ? LeafCols[rng.Next(LeafCols.Length)] : MoteCols[rng.Next(MoteCols.Length)];
            if (!leaf) b.C.a = 0.55f + R() * 0.35f;
            b.Sr.sprite = leaf ? LeafShapes()[0] : MoteShapes()[rng.Next(2)];
        }

        readonly System.Random _rng = new System.Random(12345);

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var b in _bits)
            {
                b.Age += dt;
                if (b.Age >= b.Life) { Reset(b, _rng, false); }
                float s = Mathf.Sin(b.Phase + b.Age * b.SwaySpd);
                b.P.x += b.Vx * dt;
                b.P.y -= b.Vy * dt;
                float x = b.P.x + s * b.Sway;
                b.T.localPosition = new Vector3(Mathf.Round(x) / Placeholder.PPU, Mathf.Round(b.P.y) / Placeholder.PPU, 0f);
                if (_kind == Kind.Leaf)
                {
                    // 흔들림 방향이 바뀌는 순간 옆으로 선 잎(가는 모양) → 뒤집힌 듯 보인다
                    var sh = LeafShapes();
                    b.Sr.sprite = Mathf.Abs(s) > 0.75f ? sh[0] : Mathf.Abs(s) > 0.3f ? sh[1] : sh[2];
                    b.Sr.flipX = s < 0f;
                }
                // 처음 0.8초 번져 나타남 · 마지막 1.2초 옅어짐
                float a = Mathf.Min(1f, b.Age / 0.8f) * Mathf.Min(1f, (b.Life - b.Age) / 1.2f);
                var c = b.C; c.a *= a;
                b.Sr.color = c;
            }
        }

        static Sprite[] LeafShapes()
        {
            if (_leaf != null && _leaf[0] != null) return _leaf;
            _leaf = new[]
            {
                Make(new[] { "0111", "1110" }),        // 넓게 누운 잎(12-09: 한 치수 크게 — 작아서 안 보였음)
                Make(new[] { "011", "111", "110" }),
                Make(new[] { "1", "1", "1" }),          // 옆으로 선 잎
            };
            return _leaf;
        }

        static Sprite[] MoteShapes()
        {
            if (_mote != null && _mote[0] != null) return _mote;
            _mote = new[] { Make(new[] { "1" }), Make(new[] { "11" }) };
            return _mote;
        }

        static Sprite Make(string[] rows)
        {
            int h = rows.Length, w = rows[0].Length;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    t.SetPixel(x, h - 1 - y, rows[y][x] == '1' ? Color.white : new Color(1f, 1f, 1f, 0f));
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Placeholder.PPU);
        }
    }
}
