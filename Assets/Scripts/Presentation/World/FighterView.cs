using System.Collections;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 전투원 한 명(주인공·적). 위치는 월드 px(발 기준), 애니메이션은 Aseprite 태그.
    /// 태그가 없으면 비슷한 태그로 대신한다(아트가 일부만 와도 시퀀스가 돈다).
    /// </summary>
    public sealed class FighterView : MonoBehaviour
    {
        public SpriteAnimator Anim { get; private set; }
        public SpriteRenderer Sr { get; private set; }
        public float X { get; private set; }
        public float HomeX;
        public int OffsetX; // 경합 밀어붙이기 등 일시 오프셋(월드 px)
        public int OffsetY; // 공중에 뜬 높이(월드 px)
        public int KnockX;  // 맞고 밀린 거리(월드 px, 12-08 넉백). 경합 밀기(OffsetX)와 따로 더한다
        public bool Hold;   // 연출이 특정 프레임에 멈춰 둠
        /// <summary>평소 색(전용 그림이 아직 없는 적은 색으로 구분). 번쩍임이 끝나면 이 색으로 돌아온다.</summary>
        public Color BaseTint = Color.white;

        /// <summary>히트스톱: 캐릭터 애니·이동만 멈춤(이펙트는 계속, FX_LOG 0절).</summary>
        public static bool Frozen;

        public static FighterView Create(Transform parent, string name, AnimSet set, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<FighterView>();
            f.Sr = go.AddComponent<SpriteRenderer>();
            f.Sr.sortingOrder = order;
            f.Anim = go.AddComponent<SpriteAnimator>();
            f.Anim.SetSet(set, "idle");
            var sh = FlashShader;
            if (sh != null) { f._mat = new Material(sh); f.Sr.sharedMaterial = f._mat; }
            // 12-08 비주얼: 발밑 그림자(배경 위·인물 아래). 인물이 배경에 떠 보이지 않고 땅에 선다
            var shGo = new GameObject("Shadow");
            shGo.transform.SetParent(go.transform, false);
            f._shadow = shGo.AddComponent<SpriteRenderer>();
            f._shadow.sortingOrder = -60;
            return f;
        }

        public void SetX(float x)
        {
            X = x;
            transform.localPosition = new Vector3((Mathf.Round(x) + OffsetX + KnockX) / Placeholder.PPU, (Layout.GroundY + OffsetY) / Placeholder.PPU, 0f);
        }

        void LateUpdate()
        {
            Anim.Speed = Frozen || Hold ? 0f : 1f;
            UpdateShadow();
        }

        SpriteRenderer _shadow;
        static readonly Color ShadowColor = new Color(0.06f, 0.04f, 0.10f, 0.42f);

        void UpdateShadow()
        {
            if (_shadow == null) return;
            var s = Sr.sprite;
            _shadow.enabled = Sr.enabled && s != null;
            if (!_shadow.enabled) return;
            // 그림 칸 너비의 약 1/3 · 공중에 뜨면 작아짐
            int baseW = Mathf.RoundToInt(Mathf.Clamp(s.rect.width * 0.34f, 13f, 48f));
            int w = Mathf.RoundToInt(baseW * (1f - Mathf.Clamp01(OffsetY / 60f)));
            _shadow.sprite = WorldView.ShadowSprite(w);
            _shadow.transform.localPosition = new Vector3(0f, -OffsetY / Placeholder.PPU, 0f);
            var c = ShadowColor; c.a *= Sr.color.a;
            _shadow.color = c;
        }

        /// <summary>태그의 n번째 프레임(1부터)을 보여 주고 멈춰 둔다(hold) 또는 거기서부터 끝까지 재생.</summary>
        public void ShowFrame(string tag, int n, bool hold)
        {
            string t = Resolve(tag);
            Anim.Play(t, loop: false, restart: true);
            Anim.Seek(n - 1);
            Hold = hold;
            _onceTag = t;
            var c = Anim.Set?.Get(t);
            float left = 0f;
            if (c != null && c.durations != null) for (int i = n - 1; i < c.durations.Length; i++) left += c.durations[i];
            _onceLeft = hold ? 0f : left;
        }

        /// <summary>공중으로 살짝 떠서 날아간다(가속). arcPx = 가장 높이 뜨는 높이. onMove(현재 x)는 매 프레임.</summary>
        public IEnumerator FlyTo(float x, float duration, int arcPx, System.Action<float> onMove = null)
        {
            float from = X, t = 0f;
            while (t < duration)
            {
                if (Frozen) { yield return null; continue; }
                t += WorldTime.Dt;
                float k = Mathf.Clamp01(t / duration);
                OffsetY = Mathf.RoundToInt(Mathf.Sin(k * Mathf.PI) * arcPx);
                SetX(Mathf.Lerp(from, x, k * k));
                onMove?.Invoke(X);
                yield return null;
            }
            OffsetY = 0;
            SetX(x);
            onMove?.Invoke(X);
        }

        // 경합 밀기(OffsetX)까지 포함한 "지금 보이는" 발 위치 — 이펙트·숫자 기준(FX_LOG 12절)
        public Vector2 Feet => new Vector2(Mathf.Round(X) + OffsetX + KnockX, Layout.GroundY);
        public Vector2 Chest => Feet + new Vector2(0, 14);

        static readonly (string tag, string fallback)[] Fallbacks =
        {
            ("stance", "idle"), ("ready", "stance"), ("walk_in", "idle"), ("clash_push", "clash"), ("clash", "stance"),
            ("parry", "guard"), ("guard", "stance"), ("stagger", "hurt"), ("counter", "slash"), ("chain_thrust", "slash"),
            ("arcane_slash", "slash"), ("buff", "stance"), ("potion", "stance"), ("victory", "idle"), ("attack", "slash"),
            ("deflect_2", "deflect"), ("deflect", "parry"), ("attack_big", "attack"), ("wind", "stance"), ("jammed", "stance"), ("call", "stance"), ("throw", "attack"),
            ("hurt", "bounce"), ("death", "burst"),
        };

        public string Resolve(string tag)
        {
            for (int guard = 0; guard < 6 && tag != null && !Anim.Has(tag); guard++)
            {
                string next = null;
                foreach (var (t, f) in Fallbacks) if (t == tag) { next = f; break; }
                tag = next;
            }
            return tag != null && Anim.Has(tag) ? tag : "idle";
        }

        string _onceTag;
        float _onceLeft;

        public void Play(string tag, bool loop = false, string next = null)
        {
            string t = Resolve(tag);
            Hold = false;
            Anim.Play(t, loop, next != null ? Resolve(next) : null, restart: !loop);
            _onceTag = loop ? null : t;
            _onceLeft = loop ? 0f : Length(t);
        }

        /// <summary>마지막 한 번 재생(Play) 애니가 끝나기까지 남은 시간(히트스톱 동안은 줄지 않음). 대체 태그가 루프여도 한 바퀴 기준.</summary>
        public float OnceRemaining => _onceTag == null ? 0f : _onceLeft;

        void Update() { if (_onceLeft > 0f && !Frozen && !Hold) _onceLeft -= WorldTime.Dt; }

        public void Loop(string tag) { Hold = false; Anim.Play(Resolve(tag), loop: true); }

        /// <summary>태그 시작부터 hitFrame(1부터 센 번호) 프레임이 시작되기까지 걸리는 시간.</summary>
        public float TimeToFrame(string tag, int hitFrame)
        {
            var c = Anim.Set?.Get(Resolve(tag));
            if (c == null || c.durations == null) return 0.2f;
            float t = 0f;
            for (int i = 0; i < hitFrame - 1 && i < c.durations.Length; i++) t += c.durations[i];
            return t;
        }

        public float Length(string tag)
        {
            var c = Anim.Set?.Get(Resolve(tag));
            return c != null ? c.Length : 0.3f;
        }

        public IEnumerator MoveTo(float x, float duration, bool easeOut = true)
        {
            float from = X, t = 0f;
            while (t < duration)
            {
                if (Frozen) { yield return null; continue; }
                t += WorldTime.Dt;
                float k = Mathf.Clamp01(t / duration);
                k = easeOut ? 1f - (1f - k) * (1f - k) : k * k;
                SetX(Mathf.Lerp(from, x, k));
                yield return null;
            }
            SetX(x);
        }

        Coroutine _flash, _white;
        Material _mat;
        static Shader _flashShader;
        static bool _flashLooked;
        static Shader FlashShader
        {
            get
            {
                if (!_flashLooked) { _flashLooked = true; _flashShader = Resources.Load<Shader>("Shaders/SpriteFlash"); }
                return _flashShader;
            }
        }

        /// <summary>맞는 순간 흰색으로 덮기(11-27 게임 주스). 실제 시간 기준이라 히트스톱 중에도 정해진 길이만 하얗다.</summary>
        public void WhiteFlash(float seconds, float amount = 1f)
        {
            if (_mat == null) { Flash(new Color(1.6f, 1.6f, 1.6f), seconds); return; }
            if (_white != null) StopCoroutine(_white);
            _white = StartCoroutine(WhiteCo(seconds, amount));
        }

        IEnumerator WhiteCo(float d, float amount)
        {
            _mat.SetFloat("_Flash", amount);
            yield return new WaitForSecondsRealtime(d);
            _mat.SetFloat("_Flash", 0f);
            _white = null;
        }

        static Material _ghostMat;

        /// <summary>지금 모습 그대로의 잔상(진한 파랑으로 덮은 실루엣)을 남기고 life초(월드 시간)에 걸쳐 사라지게 한다. 대시용(11-28).</summary>
        public void Ghost(Color tint, float life)
        {
            if (Sr == null || Sr.sprite == null) return;
            var go = new GameObject("Ghost");
            go.transform.SetParent(transform.parent, false);
            go.transform.localPosition = transform.localPosition;
            go.transform.localScale = transform.localScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sr.sprite;
            sr.flipX = Sr.flipX;
            sr.sortingOrder = Sr.sortingOrder - 1;
            if (_ghostMat == null && FlashShader != null)
            {
                _ghostMat = new Material(FlashShader);
                _ghostMat.SetColor("_FlashColor", new Color(0.22f, 0.45f, 0.95f, 1f));
                _ghostMat.SetFloat("_Flash", 0.82f);
            }
            if (_ghostMat != null) sr.sharedMaterial = _ghostMat;
            sr.color = tint;
            go.AddComponent<GhostFade>().Begin(sr, tint.a, life);
        }

        sealed class GhostFade : MonoBehaviour
        {
            SpriteRenderer _sr; float _a, _life, _t;
            public void Begin(SpriteRenderer sr, float a, float life) { _sr = sr; _a = a; _life = Mathf.Max(0.01f, life); }
            void Update()
            {
                _t += WorldTime.Dt;
                float k = _t / _life;
                if (k >= 1f) { Destroy(gameObject); return; }
                var c = _sr.color; c.a = _a * (1f - k); _sr.color = c;
            }
        }

        public void Flash(Color c, float duration)
        {
            if (_flash != null) StopCoroutine(_flash);
            _flash = StartCoroutine(FlashCo(c, duration));
        }

        IEnumerator FlashCo(Color c, float d)
        {
            Sr.color = c;
            yield return new WaitForSeconds(d);
            Sr.color = BaseTint;
            _flash = null;
        }

        /// <summary>제자리에서 좌우로 1~2px 떨림(피격·경합).</summary>
        public IEnumerator Jitter(float duration, int px)
        {
            float t = 0f, baseX = X;
            while (t < duration)
            {
                t += Time.deltaTime;
                transform.localPosition = new Vector3((Mathf.Round(baseX) + (Random.value < 0.5f ? -px : px)) / Placeholder.PPU, Layout.GroundY / Placeholder.PPU, 0f);
                yield return new WaitForSeconds(0.03f);
            }
            SetX(baseX);
        }
    }
}
