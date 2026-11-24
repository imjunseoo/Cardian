using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 아트가 아직 없을 때 쓰는 런타임 생성 도트(아트가 연결되면 자동으로 안 쓰인다).
    /// 캐릭터는 64×48 캔버스, 발 = 아래 가운데. 포즈만 바꿔 태그별 프레임을 만든다.
    /// </summary>
    public static class Placeholder
    {
        public const float PPU = 32f;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // ───────────── 기본 래스터 ─────────────

        sealed class Canvas
        {
            public readonly int W, H;
            public readonly Color32[] Px;
            public Canvas(int w, int h) { W = w; H = h; Px = new Color32[w * h]; }
            public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
            public void Rect(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Set(x + i, y + j, c); }
            public void Disc(float cx, float cy, float r, Color32 c)
            {
                for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++)
                for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
                    if ((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy) <= r * r) Set(x, y, c);
            }
            public void Line(int x0, int y0, int x1, int y1, Color32 c)
            {
                int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
                while (true)
                {
                    Set(x0, y0, c);
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }
            public void Outline(Color32 o)
            {
                var src = (Color32[])Px.Clone();
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (src[y * W + x].a != 0) continue;
                    bool near = false;
                    for (int k = 0; k < 4 && !near; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx >= 0 && ny >= 0 && nx < W && ny < H && src[ny * W + nx].a != 0) near = true;
                    }
                    if (near) Px[y * W + x] = o;
                }
            }
            public void FlipX()
            {
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W / 2; x++)
                    (Px[y * W + x], Px[y * W + W - 1 - x]) = (Px[y * W + W - 1 - x], Px[y * W + x]);
            }
            public Sprite ToSprite(string name, Vector2 pivot, Vector4 border = default)
            {
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "ph_" + name };
                tex.SetPixels32(Px);
                tex.Apply(false, true);
                var s = Sprite.Create(tex, new Rect(0, 0, W, H), pivot, PPU, 0, SpriteMeshType.FullRect, border);
                s.name = name;
                return s;
            }
        }

        static Color32 A(Color32 c, byte a) => new Color32(c.r, c.g, c.b, a);

        public static Sprite White()
        {
            if (Cache.TryGetValue("white", out var s) && s != null) return s;
            var c = new Canvas(4, 4);
            c.Rect(0, 0, 4, 4, new Color32(255, 255, 255, 255));
            return Cache["white"] = c.ToSprite("white", new Vector2(0.5f, 0.5f));
        }

        /// <summary>9-slice 패널(테두리 3px). fill·border 색 지정.</summary>
        public static Sprite Panel(Color32 fill, Color32 border, Color32? light = null)
        {
            string key = $"panel_{fill}_{border}";
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var c = new Canvas(12, 12);
            c.Rect(0, 0, 12, 12, border);
            c.Rect(1, 1, 10, 10, light ?? Color32.Lerp(fill, new Color32(255, 255, 255, 255), 0.25f));
            c.Rect(2, 1, 9, 9, fill);
            c.Set(0, 0, default); c.Set(11, 0, default); c.Set(0, 11, default); c.Set(11, 11, default);
            return Cache[key] = c.ToSprite(key, new Vector2(0.5f, 0.5f), new Vector4(3, 3, 3, 3));
        }

        // ───────────── 캐릭터 ─────────────

        enum Pose { Stand, Walk, Windup, Strike, Thrust, Guard, Hurt, Clash, Push, Down, Cheer }

        sealed class Look
        {
            public Color32 Hair, HairDark, Skin, Coat, CoatDark, Inner, Legs, Blade, Hilt, Eye, Outline;
            public bool Goblin;
        }

        static readonly Look HeroLook = new Look
        {
            Hair = Palette.Silver, HairDark = Palette.Sky, Skin = Palette.Skin, Coat = Palette.Navy, CoatDark = Palette.Ink,
            Inner = Palette.White, Legs = Palette.Black, Blade = Palette.Cyan, Hilt = Palette.Gold, Eye = Palette.Blue, Outline = Palette.Black,
        };

        static readonly Look GoblinLook = new Look
        {
            Hair = Palette.Moss, HairDark = Palette.MossDark, Skin = Palette.Moss, Coat = Palette.Rust, CoatDark = Palette.MossDark,
            Inner = Palette.Stone, Legs = Palette.MossDark, Blade = Palette.Stone, Hilt = Palette.Rust, Eye = Palette.Gold, Outline = Palette.Black, Goblin = true,
        };

        static Sprite Figure(Look L, Pose p, int bob, string name)
        {
            var c = new Canvas(64, 48);
            int cx = 32;
            int lean = p switch { Pose.Strike => 2, Pose.Thrust => 3, Pose.Clash => 1, Pose.Push => 2, Pose.Hurt => -2, Pose.Windup => -1, _ => 0 };
            bool gob = L.Goblin;
            int legH = gob ? 6 : 9, bodyH = gob ? 8 : 11, headR = gob ? 5 : 4;
            int top = legH + bodyH;

            if (p == Pose.Down)
            {
                c.Rect(cx - 10, 1, 20, 4, L.Coat);
                c.Disc(cx - 12, 4, 3.5f, L.Hair);
                c.Line(cx + 8, 2, cx + 20, 1, L.Blade);
                c.Outline(L.Outline);
                return c.ToSprite(name, new Vector2(0.5f, 0f));
            }

            // 다리
            int stride = p == Pose.Walk ? (bob == 0 ? 2 : -2) : (p == Pose.Strike || p == Pose.Thrust || p == Pose.Push ? 3 : 1);
            c.Rect(cx - 2 - stride, 0, 2, legH, L.Legs);
            c.Rect(cx + 1 + stride, 0, 2, legH, L.Legs);
            // 몸통(코트)
            int bx = cx - 5 + lean, by = legH - 1 - bob;
            c.Rect(bx, by, 11, bodyH, L.Coat);
            c.Rect(bx + 4, by + 2, 3, bodyH - 2, L.Inner);
            if (!gob) { c.Rect(bx - 1, by - 2, 4, 4, L.CoatDark); c.Line(bx, by + bodyH - 2, bx + 10, by + 3, L.Hilt); } // 코트 자락·사선 벨트
            // 머리
            float hx = cx + lean + 0.5f, hy = top + headR - 1 - bob;
            c.Disc(hx, hy, headR + 0.5f, L.Skin);
            if (!gob)
            {
                // 은발 보브: 위·뒤를 덮고 왼쪽 눈을 가림(오른쪽을 봄)
                c.Disc(hx - 1, hy + 1, headR + 0.5f, L.Hair);
                c.Rect((int)hx - 5, (int)hy - 4, 4, 6, L.Hair);
                c.Rect((int)hx + 1, (int)hy - 1, 3, 3, L.Skin);
                c.Set((int)hx + 2, (int)hy - 1, L.Eye); c.Set((int)hx + 2, (int)hy, L.Eye);
                c.Set((int)hx - 3, (int)hy + 2, L.HairDark); c.Set((int)hx - 2, (int)hy + 3, L.HairDark);
                c.Set((int)hx + 1, (int)hy + 3, Palette.Cyan); // 머리핀
            }
            else
            {
                c.Rect((int)hx - 1, (int)hy, 6, 2, L.Eye); // 고글
                c.Rect((int)hx - 6, (int)hy + 1, 3, 2, L.Skin); // 귀
                c.Rect((int)hx - 3, (int)hy + 4, 5, 2, L.HairDark); // 이끼
            }

            // 팔 + 검 (오른쪽이 앞)
            int sx = bx + 10, sy = by + bodyH - 3;
            switch (p)
            {
                case Pose.Windup: c.Line(sx - 2, sy, sx - 9, sy + 9, L.Blade); c.Set(sx - 2, sy, L.Hilt); break;
                case Pose.Strike: c.Line(sx, sy - 1, sx + 14, sy - 3, L.Blade); c.Set(sx, sy - 1, L.Hilt); break;
                case Pose.Thrust:
                    c.Line(sx, sy - 2, sx + 15, sy - 2, L.Blade); c.Set(sx, sy - 2, L.Hilt);
                    if (!gob) for (int i = 0; i < 6; i++) c.Set(bx - 2 - i * 2, by + 2, Palette.Stone); // 사슬
                    break;
                case Pose.Guard: c.Line(sx + 2, by, sx + 2, by + bodyH + 8, L.Blade); c.Set(sx + 2, sy - 2, L.Hilt); break;
                case Pose.Clash:
                case Pose.Push: c.Line(sx, sy - 2, sx + 9, sy + 6, L.Blade); c.Set(sx, sy - 2, L.Hilt); break;
                case Pose.Hurt: c.Line(sx - 1, sy - 2, sx - 6, sy - 9, L.Blade); break;
                case Pose.Cheer: c.Line(sx, sy + 2, sx + 3, sy + 14, L.Blade); c.Set(sx, sy + 2, L.Hilt); break;
                default: c.Line(sx, sy - 2, sx + 5, sy - 10, L.Blade); c.Set(sx, sy - 2, L.Hilt); break;
            }
            c.Outline(L.Outline);
            if (gob) c.FlipX(); // 적은 왼쪽을 봄
            return c.ToSprite(name, new Vector2(0.5f, 0f));
        }

        static AnimClipData Clip(Look L, string set, string tag, float ms, params Pose[] poses)
        {
            var frames = new Sprite[poses.Length];
            var durs = new float[poses.Length];
            for (int i = 0; i < poses.Length; i++)
            {
                bool bobPose = poses[i] == Pose.Stand || poses[i] == Pose.Walk || poses[i] == Pose.Clash;
                frames[i] = Figure(L, poses[i], bobPose ? i % 2 : 0, $"{set}_{tag}_{i}");
                durs[i] = ms / 1000f;
            }
            return new AnimClipData { tag = tag, frames = frames, durations = durs };
        }

        static AnimSet _hero, _goblin;

        /// <summary>ASSET_SPEC 3-1 태그·프레임 수·타격 프레임 순서를 그대로 따른다(연출 타이밍이 진짜 아트와 같게).</summary>
        public static AnimSet Heroine()
        {
            if (_hero != null) return _hero;
            var L = HeroLook; const string n = "heroine";
            var s = new AnimSet { name = n };
            s.clips.Add(Clip(L, n, "idle", 240, Pose.Stand, Pose.Stand));
            s.clips.Add(Clip(L, n, "walk_in", 120, Pose.Walk, Pose.Walk));
            s.clips.Add(Clip(L, n, "ready", 90, Pose.Stand, Pose.Windup, Pose.Windup, Pose.Clash));
            s.clips.Add(Clip(L, n, "stance", 220, Pose.Clash, Pose.Clash));
            s.clips.Add(Clip(L, n, "slash", 60, Pose.Windup, Pose.Windup, Pose.Windup, Pose.Strike, Pose.Strike, Pose.Strike, Pose.Stand, Pose.Stand));
            s.clips.Add(Clip(L, n, "chain_thrust", 60, Pose.Windup, Pose.Windup, Pose.Thrust, Pose.Thrust, Pose.Thrust, Pose.Thrust, Pose.Stand, Pose.Stand));
            s.clips.Add(Clip(L, n, "arcane_slash", 60, Pose.Windup, Pose.Windup, Pose.Windup, Pose.Windup, Pose.Windup, Pose.Strike, Pose.Strike, Pose.Strike, Pose.Stand, Pose.Stand));
            s.clips.Add(Clip(L, n, "buff", 80, Pose.Guard, Pose.Guard, Pose.Cheer, Pose.Cheer, Pose.Guard, Pose.Stand));
            s.clips.Add(Clip(L, n, "guard", 80, Pose.Stand, Pose.Guard, Pose.Guard, Pose.Guard));
            s.clips.Add(Clip(L, n, "potion", 90, Pose.Stand, Pose.Cheer, Pose.Cheer, Pose.Cheer, Pose.Stand, Pose.Stand));
            s.clips.Add(Clip(L, n, "parry", 50, Pose.Guard, Pose.Clash, Pose.Clash, Pose.Clash));
            s.clips.Add(Clip(L, n, "clash", 80, Pose.Clash, Pose.Clash, Pose.Clash, Pose.Clash));
            s.clips.Add(Clip(L, n, "clash_push", 50, Pose.Push, Pose.Push, Pose.Clash));
            s.clips.Add(Clip(L, n, "counter", 50, Pose.Windup, Pose.Windup, Pose.Windup, Pose.Strike, Pose.Strike, Pose.Strike, Pose.Strike, Pose.Stand));
            s.clips.Add(Clip(L, n, "hurt", 70, Pose.Hurt, Pose.Hurt, Pose.Hurt, Pose.Stand));
            s.clips.Add(Clip(L, n, "death", 100, Pose.Hurt, Pose.Hurt, Pose.Hurt, Pose.Down, Pose.Down, Pose.Down, Pose.Down, Pose.Down));
            s.clips.Add(Clip(L, n, "victory", 120, Pose.Stand, Pose.Cheer, Pose.Cheer, Pose.Cheer, Pose.Stand, Pose.Stand));
            s.defaultSprite = s.clips[0].frames[0];
            return _hero = s;
        }

        public static AnimSet MossGoblin()
        {
            if (_goblin != null) return _goblin;
            var L = GoblinLook; const string n = "moss_goblin";
            var s = new AnimSet { name = n };
            s.clips.Add(Clip(L, n, "idle", 260, Pose.Stand, Pose.Stand));
            s.clips.Add(Clip(L, n, "walk_in", 130, Pose.Walk, Pose.Walk));
            s.clips.Add(Clip(L, n, "ready", 90, Pose.Stand, Pose.Windup, Pose.Windup, Pose.Clash));
            s.clips.Add(Clip(L, n, "stance", 240, Pose.Clash, Pose.Clash));
            s.clips.Add(Clip(L, n, "attack", 70, Pose.Windup, Pose.Windup, Pose.Windup, Pose.Windup, Pose.Strike, Pose.Strike, Pose.Strike, Pose.Stand));
            s.clips.Add(Clip(L, n, "clash", 80, Pose.Clash, Pose.Clash, Pose.Clash, Pose.Clash));
            s.clips.Add(Clip(L, n, "clash_push", 50, Pose.Hurt, Pose.Hurt, Pose.Clash));
            s.clips.Add(Clip(L, n, "stagger", 80, Pose.Hurt, Pose.Hurt, Pose.Hurt, Pose.Stand));
            s.clips.Add(Clip(L, n, "hurt", 70, Pose.Hurt, Pose.Hurt, Pose.Hurt, Pose.Stand));
            s.clips.Add(Clip(L, n, "death", 90, Pose.Hurt, Pose.Hurt, Pose.Down, Pose.Down, Pose.Down, Pose.Down, Pose.Down, Pose.Down));
            s.defaultSprite = s.clips[0].frames[0];
            return _goblin = s;
        }

        // ───────────── 배경 ─────────────

        /// <summary>240×140 숲 배경(왼쪽 아래 피벗). 레이어 하나로 합친 임시 그림.</summary>
        public static Sprite ForestBackground()
        {
            if (Cache.TryGetValue("forest_bg", out var s) && s != null) return s;
            var c = new Canvas(240, 140);
            // 하늘: 아래 분홍 안개 → 위 민트
            for (int y = 0; y < 140; y++)
            {
                float t = y / 139f;
                var col = t < 0.5f ? Color32.Lerp(Palette.Pink, Palette.Mint, t * 2f) : Color32.Lerp(Palette.Mint, new Color32(0x9c, 0xc8, 0xd8, 255), (t - 0.5f) * 2f);
                c.Rect(0, y, 240, 1, col);
            }
            // 먼 나무(라벤더 실루엣)
            for (int i = 0; i < 9; i++) { int x = 10 + i * 28; c.Rect(x + 4, 24, 4, 50, Palette.Lavender); c.Disc(x + 6, 80 + (i % 3) * 6, 14, Palette.Lavender); }
            // 중간 나무(청록)
            Color32 mid = Color32.Lerp(Palette.Teal, Palette.Mint, 0.3f);
            for (int i = 0; i < 5; i++) { int x = 2 + i * 52; c.Rect(x + 6, 24, 6, 70, Palette.Teal); c.Disc(x + 9, 100 + (i % 2) * 8, 20, mid); }
            // 포인트 붉은 나무
            c.Rect(206, 24, 7, 72, Palette.Rust); c.Disc(210, 104, 22, new Color32(0xc8, 0x5a, 0x5a, 255));
            // 바닥: 돌길 + 풀
            c.Rect(0, 0, 240, 24, Palette.StoneDark);
            for (int x = 0; x < 240; x += 12) for (int y = 2; y < 22; y += 7) c.Rect(x + ((y / 7) % 2) * 6, y, 10, 5, Palette.Stone);
            c.Rect(0, 22, 240, 3, Palette.Moss);
            for (int x = 0; x < 240; x += 5) c.Set(x, 25, Palette.Moss);
            return Cache["forest_bg"] = c.ToSprite("forest_bg", Vector2.zero);
        }

        // ───────────── 이펙트·카드 ─────────────

        /// <summary>임시 이펙트: 커지며 사라지는 십자 섬광 4프레임.</summary>
        public static AnimSet Burst(string name, int size, Color32 color)
        {
            string key = $"fx_{name}";
            var set = new AnimSet { name = name };
            var frames = new Sprite[4];
            var durs = new float[4];
            for (int f = 0; f < 4; f++)
            {
                var c = new Canvas(size, size);
                float r = size * (0.15f + 0.12f * f);
                byte a = (byte)(255 - f * 50);
                int m = size / 2;
                c.Disc(m, m, r * 0.6f, A(Palette.White, a));
                c.Line(m - (int)r * 2, m, m + (int)r * 2, m, A(color, a));
                c.Line(m, m - (int)r * 2, m, m + (int)r * 2, A(color, a));
                c.Line(m - (int)r, m - (int)r, m + (int)r, m + (int)r, A(color, a));
                frames[f] = c.ToSprite($"{key}_{f}", new Vector2(0.5f, 0.5f));
                durs[f] = 0.05f;
            }
            set.clips.Add(new AnimClipData { tag = "play", frames = frames, durations = durs });
            set.defaultSprite = frames[0];
            return set;
        }

        /// <summary>속이 빈 1px 사각 테두리(강조·포커스 자리).</summary>
        public static Sprite Outline(int w, int h, Color32 color)
        {
            string key = $"outline_{w}_{h}_{color}";
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var c = new Canvas(w, h);
            c.Rect(2, 2, w - 4, 2, color); c.Rect(2, h - 4, w - 4, 2, color);
            c.Rect(2, 2, 2, h - 4, color); c.Rect(w - 4, 2, 2, h - 4, color);
            return Cache[key] = c.ToSprite(key, new Vector2(0.5f, 0.5f));
        }

        /// <summary>카드 틀 자리(72×96): 종류색 띠 + 이름판 + 투명 창 + 양피지.</summary>
        public static Sprite CardFrame(CardKind kind)
        {
            string key = "frame_" + kind;
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var c = new Canvas(72, 96);
            var band = Palette.ForKind(kind);
            c.Rect(0, 0, 72, 96, Palette.K('0'));
            c.Rect(1, 1, 70, 94, band);
            c.Rect(3, 96 - 15, 66, 12, Palette.K('1'));      // 이름판 y3~14
            c.Rect(4, 96 - 64, 64, 48, default);              // 일러스트 창(투명) y16~63
            c.Rect(3, 96 - 93, 66, 28, Palette.K('7'));      // 양피지 y65~92
            return Cache[key] = c.ToSprite(key, new Vector2(0.5f, 0.5f));
        }

        /// <summary>카드 일러스트 자리: 종류 색 바탕 + 큰 기호.</summary>
        public static Sprite CardArt(CardDef card)
        {
            string key = "art_" + card.Id;
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var c = new Canvas(64, 48);
            var bg = Color32.Lerp(Palette.ForKind(card.Kind), Palette.Ink, 0.55f);
            c.Rect(0, 0, 64, 48, bg);
            var fg = Palette.Silver;
            switch (card.Id)
            {
                case "slash": c.Line(14, 8, 50, 40, fg); c.Line(15, 8, 51, 40, Palette.Cyan); break;
                case "chain_thrust": for (int i = 0; i < 8; i++) c.Rect(6 + i * 5, 22, 3, 3, Palette.Stone); c.Line(46, 23, 58, 23, fg); break;
                case "arcane_slash": c.Disc(32, 24, 12, Palette.Cyan); c.Line(12, 6, 52, 42, fg); break;
                case "hone": c.Line(10, 24, 54, 24, fg); c.Rect(28, 18, 8, 12, Palette.Gold); break;
                case "rune": c.Disc(32, 24, 14, Palette.Gold); c.Disc(32, 24, 10, bg); c.Line(26, 18, 38, 30, Palette.Gold); break;
                case "guard": c.Rect(22, 10, 20, 26, Palette.Sky); c.Rect(26, 6, 12, 4, Palette.Sky); break;
                case "potion": c.Rect(26, 6, 12, 22, Palette.Pink); c.Rect(29, 28, 6, 8, Palette.Stone); c.Rect(28, 8, 8, 8, Palette.Red); break;
                case "parry": c.Line(12, 10, 52, 38, fg); c.Line(12, 38, 52, 10, fg); c.Disc(32, 24, 4, Palette.Gold); break;
            }
            return Cache[key] = c.ToSprite(key, new Vector2(0.5f, 0.5f));
        }

        /// <summary>포트레이트 자리(112×112): 큰 머리 실루엣.</summary>
        public static Sprite Portrait()
        {
            if (Cache.TryGetValue("portrait", out var s) && s != null) return s;
            var c = new Canvas(112, 112);
            c.Rect(0, 0, 112, 112, Palette.Ink);
            c.Rect(20, 0, 72, 30, Palette.Navy);
            c.Disc(56, 60, 30, Palette.Skin);
            c.Disc(50, 70, 32, Palette.Silver);
            c.Rect(56, 38, 26, 30, Palette.Skin);
            c.Rect(66, 52, 6, 8, Palette.Blue);
            c.Rect(24, 30, 18, 46, Palette.Silver);
            c.Rect(70, 82, 6, 6, Palette.Cyan);
            return Cache["portrait"] = c.ToSprite("portrait", new Vector2(0.5f, 0.5f));
        }
    }
}
