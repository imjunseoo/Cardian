using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 필드 광원(12-09 라이팅): 모닥불 · 등불 · 룬석 · 보물 상자 · 주인공 등불 · 그림 속 빛나는 자리(벽등·창·룬·화덕).
    /// 빛 자체는 WorldLight(빛 지도)가 화면에 곱한다. 낮은 층(주변광 1)에선 은은하게, 높은 층 밤에는 빛 웅덩이로 보인다.
    /// </summary>
    public sealed partial class IsoField
    {
        static readonly Color FireCol = new Color(1f, 0.62f, 0.30f);
        static readonly Color LampCol = new Color(1f, 0.84f, 0.52f);
        static readonly Color RuneCol = new Color(0.45f, 0.85f, 1f);
        static readonly Color RootCol = new Color(1f, 0.48f, 0.36f);
        static readonly Color GoldCol = new Color(1f, 0.86f, 0.45f);

        /// <summary>빛을 내는 소품이면 광원을 붙인다(소품 그림의 자식 → 소품이 사라지면 함께).</summary>
        void PropLight(string art, SpriteRenderer sr)
        {
            if (sr == null || string.IsNullOrEmpty(art)) return;
            var b = sr.bounds;
            float px = 1f / PPU;
            LightSpot s;
            switch (art)
            {
                case "iso_campfire":
                case "top_campfire":
                    s = LightSpot.Spot(sr.transform, new Vector3(b.center.x, b.min.y + 6 * px), 64, FireCol, 0.95f, 0.62f);
                    if (s != null) { s.Day = 0.35f; s.Flicker = 0.22f; }
                    break;
                case "iso_lamp":
                case "home_lamp":
                    s = LightSpot.Spot(sr.transform, new Vector3(b.center.x, b.max.y - 8 * px), 46, LampCol, 0.75f, 0.8f);
                    if (s != null) { s.Day = 0.3f; s.Flicker = 0.06f; }
                    break;
                case "iso_rune_stone":
                    s = LightSpot.Spot(sr.transform, b.center, 32, RuneCol, 0.5f, 0.7f);
                    if (s != null) { s.Day = 0.3f; s.Pulse = 0.25f; }
                    break;
                case "iso_root_rune":
                    s = LightSpot.Spot(sr.transform, b.center, 30, RootCol, 0.45f, 0.7f);
                    if (s != null) { s.Day = 0.3f; s.Pulse = 0.3f; }
                    break;
                default:
                    if (Glows.TryGetValue(art, out var g)) foreach (var p in g.pts) PixLight(sr, g.w, g.h, p);
                    break;
            }
        }

        /// <summary>
        /// 그림 속에서 빛나는 자리(12-09 사용자 "빛이 나는 오브젝트들에도 광원"): 그림 크기(w,h) 기준 픽셀(x, 위에서 y) · 반지름 · 종류 · 세기.
        /// 종류 L = 벽등 · W = 불 켜진 창 · R = 룬(푸른빛, 맥동) · F = 불. 자리는 Aseprite 그림에서 밝은 픽셀 덩어리를 찾아 골랐다.
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<string, (int w, int h, (int x, int y, int r, char c, float k)[] pts)> Glows =
            new System.Collections.Generic.Dictionary<string, (int, int, (int, int, int, char, float)[])>
        {
            { "iso_guild", (102, 111, new[] { (58, 89, 30, 'L', 0.6f), (83, 77, 30, 'L', 0.6f) }) },              // 길드 문 옆 벽등 둘
            { "iso_inn", (102, 105, new[] { (32, 50, 34, 'W', 0.5f), (70, 52, 34, 'W', 0.5f), (28, 73, 32, 'W', 0.5f) }) }, // 여관 불 켜진 창
            { "iso_col_arch", (58, 71, new[] { (16, 17, 34, 'R', 0.5f) }) },                                     // 회랑 아치 룬
            { "iso_col_pillar", (24, 57, new[] { (8, 32, 28, 'R', 0.45f) }) },                                  // 회랑 기둥 룬
            { "iso_col_pillar_broken", (30, 34, new[] { (10, 16, 22, 'R', 0.4f) }) },
            { "iso_rubble", (26, 18, new[] { (12, 11, 16, 'R', 0.3f) }) },                                      // 돌무더기 속 룬 조각
            { "iso_stone_door", (52, 66, new[] { (26, 30, 52, 'R', 0.65f) }) },                                 // 돌문 둥근 룬
            { "home_stove", (24, 57, new[] { (7, 44, 40, 'F', 0.8f) }) },                                       // 집 화덕 불
        };

        static readonly Color WindowCol = new Color(1f, 0.78f, 0.46f);

        /// <summary>그림의 픽셀 자리에 광원 하나(그림이 뒤집혀 있으면 좌우도). 그림 크기가 다르면 비율로 맞춘다.</summary>
        void PixLight(SpriteRenderer sr, int w, int h, (int x, int y, int r, char c, float k) p)
        {
            var sp = sr.sprite;
            if (sp == null) return;
            var rect = sp.rect;
            float fx = (p.x + 0.5f) * rect.width / w, fy = rect.height - (p.y + 0.5f) * rect.height / h;
            var local = new Vector3((fx - sp.pivot.x) / sp.pixelsPerUnit, (fy - sp.pivot.y) / sp.pixelsPerUnit, 0f);
            if (sr.flipX) local.x = -local.x;
            Color col = p.c == 'F' ? FireCol : p.c == 'R' ? RuneCol : p.c == 'W' ? WindowCol : LampCol;
            var l = LightSpot.Spot(sr.transform, sr.transform.TransformPoint(local), p.r, col, p.k, 0.75f);
            if (l == null) return;
            l.Day = p.c == 'R' ? 0.3f : p.c == 'F' ? 0.35f : 0.25f;
            if (p.c == 'F') l.Flicker = 0.22f;
            else if (p.c == 'R') l.Pulse = 0.25f;
            else l.Flicker = 0.05f;
        }

        /// <summary>탑 칸 위 그림의 빛: 쉼터 모닥불 · 보물 상자 금빛 · 우두머리 붉은 기운(밤에만).</summary>
        void NodeLight(NodeKind k, SpriteRenderer sr)
        {
            if (sr == null) return;
            var b = sr.bounds;
            LightSpot s = null;
            if (k == NodeKind.Rest) { PropLight("iso_campfire", sr); return; }
            if (k == NodeKind.Chest) s = LightSpot.Spot(sr.transform, b.center, 26, GoldCol, 0.4f, 0.7f);
            else if (k == NodeKind.Boss) s = LightSpot.Spot(sr.transform, b.center, 40, new Color(1f, 0.36f, 0.3f), 0.4f, 0.7f);
            if (s != null) { s.Day = 0f; s.Pulse = 0.2f; }
        }

        /// <summary>
        /// 해 그림자(12-09 라이팅 2, 사용자 "필드에선 라이팅이 전혀 체감 안 됨 · 그림자 음영이 없어서?"):
        /// 나무·건물·소품·인물의 실루엣을 발밑에 붙인 채 비스듬히 눕혀 그림자 지도에 그린다(방향은 CastShade.Kx·Ky).
        /// 방 안(_indoor)은 해가 없으니 안 그린다. moving = 움직이거나 그림이 바뀌는 것(주인공·NPC·적) → 매 프레임 따라감.
        /// </summary>
        void CastShadow(SpriteRenderer sr, bool moving = false)
        {
            if (sr == null || _indoor || WorldLight.ShadeMat == null || WorldLight.MaskMat == null) return;
            CastShade.Make(_world, sr, moving);
        }

        /// <summary>주인공 등불: 어두운 층에서만 발밑 둘레를 밝힌다(낮 = 0).</summary>
        void HeroLight()
        {
            if (_hero == null) return;
            var s = LightSpot.Spot(_hero, _hero.position + new Vector3(0f, 12f / PPU, 0f), 58, new Color(1f, 0.9f, 0.74f), 0.75f, 0.7f);
            if (s != null) { s.Day = 0f; s.Flicker = 0.04f; }
        }
    }
}

namespace Cardian
{
    /// <summary>
    /// 사물 하나의 해 그림자(12-09 라이팅 3): 실루엣을 발밑(그림 아래 가운데)에 붙인 채 전단(x += Kx·y, y *= Ky)해서 눕힌다.
    /// 전엔 회전 + 세로 납작이라 밑변이 사물 발밑과 어긋나 비뚤어져 보였다(사용자 "그림자 위치가 이상함 · 광원 위치를 바꿔 봐").
    /// 전단은 Unity 변환(회전·크기)만으로 못 만드니 2×2 특이값 분해: 뿌리 회전 φ·크기 (s1,s2) → 가운데 회전 θ → 실루엣.
    /// 사물 자신의 자리는 지우개(ShadowMask)로 0 → 그림자는 바닥에만, 그림 위엔 안 덮인다. 그림자 카메라만 본다(레이어 9).
    /// </summary>
    public sealed class CastShade : MonoBehaviour
    {
        // 해 = 앞 왼쪽 → 그림자는 뒤 오른쪽(아이소 바닥 기울기 1:2를 따라). 캡처 비교용 -cdShadeK kx,ky
        static float Kx = 0.62f, Ky = 0.31f;
        static bool _read;
        static float _phi, _s1, _s2, _theta;

        SpriteRenderer _src, _dst, _mask;
        Transform _cast;
        Sprite _last;
        bool _lastFlip;

        static void Solve()
        {
            if (_read) return;
            _read = true;
            var arg = DebugAutomation.Arg("-cdShadeK");
            if (!string.IsNullOrEmpty(arg))
            {
                var p = arg.Split(',');
                if (p.Length == 2 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var a)
                    && float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var b)) { Kx = a; Ky = b; }
            }
            // M = [[1, Kx], [0, Ky]] = R(φ) · diag(s1, s2) · R(θ)
            float e = (1f + Ky) / 2f, f = (1f - Ky) / 2f, g = Kx / 2f, h = -Kx / 2f;
            float q = Mathf.Sqrt(e * e + h * h), r = Mathf.Sqrt(f * f + g * g);
            _s1 = q + r; _s2 = q - r;
            float a1 = Mathf.Atan2(g, f), a2 = Mathf.Atan2(h, e);
            _theta = (a2 - a1) / 2f * Mathf.Rad2Deg;
            _phi = (a2 + a1) / 2f * Mathf.Rad2Deg;
        }

        static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name) { layer = WorldLight.ShadeLayer };
            go.transform.SetParent(parent, false);
            return go;
        }

        public static CastShade Make(Transform world, SpriteRenderer src, bool moving)
        {
            Solve();
            var box = Node("Shade", world);
            var cast = Node("c", box.transform);
            cast.transform.localRotation = Quaternion.Euler(0f, 0f, _phi);
            cast.transform.localScale = new Vector3(_s1, _s2, 1f);
            var mid = Node("r", cast.transform);
            mid.transform.localRotation = Quaternion.Euler(0f, 0f, _theta);
            var dst = Node("s", mid.transform).AddComponent<SpriteRenderer>();
            dst.sharedMaterial = WorldLight.ShadeMat;
            dst.sortingOrder = -30000; // 그림자 먼저
            var mask = Node("m", box.transform).AddComponent<SpriteRenderer>();
            mask.sharedMaterial = WorldLight.MaskMat;
            mask.sortingOrder = 30000; // 지우개는 맨 나중
            var c = box.AddComponent<CastShade>();
            c._src = src; c._dst = dst; c._mask = mask; c._cast = cast.transform;
            c.Place();
            if (!moving) c.enabled = false; // 가만히 있는 것은 한 번만 놓는다
            return c;
        }

        void LateUpdate()
        {
            if (_src == null) { Destroy(gameObject); return; }
            Place();
        }

        void Place()
        {
            if (_src == null || _dst == null) return;
            bool on = _src.enabled && _src.gameObject.activeInHierarchy && _src.sprite != null;
            _dst.enabled = _mask.enabled = on;
            if (!on) return;
            var s = _src.sprite;
            var b = _src.bounds;
            var t = _src.transform;
            _cast.position = new Vector3(Mathf.Round(b.center.x * Placeholder.PPU) / Placeholder.PPU, Mathf.Round(b.min.y * Placeholder.PPU) / Placeholder.PPU, t.position.z);
            var mt = _mask.transform;
            mt.position = t.position;
            mt.rotation = t.rotation;
            mt.localScale = t.lossyScale;
            bool flip = _src.flipX;
            if (s != _last || flip != _lastFlip)
            {
                _last = s; _lastFlip = flip;
                _dst.sprite = _mask.sprite = s;
                _dst.flipX = _mask.flipX = flip;
                var ls = t.lossyScale;
                float sx = Mathf.Abs(ls.x), sy = Mathf.Abs(ls.y);
                _dst.transform.localScale = new Vector3(sx, sy, 1f);
                float cx = s.bounds.center.x * (flip ? -1f : 1f);
                _dst.transform.localPosition = new Vector3(-cx * sx, -s.bounds.min.y * sy, 0f); // 그림의 아래 가운데 = 뿌리
            }
            var col = new Color(1f, 1f, 1f, _src.color.a);
            _dst.color = col;
            _mask.color = col;
        }
    }
}
