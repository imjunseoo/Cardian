using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cardian
{
    /// <summary>
    /// 전투 페이즈 연출(GDD 4절): 조우 → 배치 → 개시 → 내 공격(1→2→3칸) → 적 공격 → [패링 경합 → 반격] / 피격 → 반복 → 승패.
    /// 규칙은 BattleModel, 여기서는 순서·타이밍·애니·이펙트·소리. 시점·위치·히트스톱·흔들림은 Docs/FX_LOG.md 1절 표 그대로.
    /// 위치 표기: H(dx,dy) = 주인공 발 기준, E = 적 발 기준, M = 두 발의 중점(월드 px).
    /// </summary>
    public sealed class BattleDirector : MonoBehaviour
    {
        BattleModel _m;
        WorldView _w;
        BattleUi _ui;
        bool _commit;
        float _freezeUntil;
        bool _freezing;
        int _push;

        /// <summary>자동 검증용: 배치 단계에 들어오면 호출.</summary>
        public static Action<BattleModel, BattleUi> OnPlanStarted;
        /// <summary>자동 검증용: 경합 중 매 프레임 키 입력을 대신 넣는다(null이면 키보드).</summary>
        public static Func<Clash, char?> ClashInputOverride;
        public static Action<Phase> OnPhase;

        FighterView Hero => _w.Hero;
        FighterView Enemy => _w.Enemy;
        Vector2 H(float dx, float dy) => Hero.Feet + new Vector2(dx, dy);
        Vector2 E(float dx, float dy) => Enemy.Feet + new Vector2(dx, dy);
        Vector2 M(float dx, float dy) => (Hero.Feet + Enemy.Feet) / 2f + new Vector2(dx, dy);

        public void Run(BattleModel m, WorldView w, BattleUi ui)
        {
            StopAllCoroutines();
            FighterView.Frozen = false;
            _freezing = false;
            Time.timeScale = 1f;
            _m = m; _w = w; _ui = ui;
            _ui.CommitRequested -= OnCommit;
            _ui.CommitRequested += OnCommit;
            _ui.Bind(m);
            Hero.OffsetX = Enemy.OffsetX = 0;
            Hero.OffsetY = Enemy.OffsetY = 0;
            Hero.Hold = Enemy.Hold = false;
            _w.ResetCovers();
            _w.SetVisible(Enemy, true);
            StartCoroutine(Battle());
        }

        /// <summary>전투를 멈추고 비운다(필드로 나갈 때).</summary>
        public void Halt()
        {
            StopAllCoroutines();
            FighterView.Frozen = false;
            _freezing = false;
            _m = null;
        }

        void OnCommit() { if (_m != null && _m.Phase == Phase.Plan) _commit = true; }

        public void RequestCommit() => OnCommit();

        void Update()
        {
            if (_m != null && _m.Phase == Phase.Plan && _ui.PlanEnabled && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                _commit = true;
        }

        static IEnumerator Ms(float ms) { if (ms > 0f) yield return new WaitForSeconds(ms / 1000f); }

        void Signal(Phase p) => OnPhase?.Invoke(p);

        // ── 히트스톱: 캐릭터 애니·이동만 멈춤, 겹치면 긴 쪽 하나 ──

        void Stop(int ms)
        {
            float until = Time.unscaledTime + ms / 1000f;
            if (until > _freezeUntil) _freezeUntil = until;
            if (!_freezing) StartCoroutine(FreezeCo());
        }

        IEnumerator FreezeCo()
        {
            _freezing = true;
            FighterView.Frozen = true;
            while (Time.unscaledTime < _freezeUntil) yield return null;
            FighterView.Frozen = false;
            _freezing = false;
        }

        IEnumerator StopWait(int ms)
        {
            Stop(ms);
            while (FighterView.Frozen) yield return null;
        }

        void Dust(Vector2 p, bool flip) => _w.Fx("fx_dust", p, 5, "play", flip, Palette.Stone, 12);

        // ───────────────────────── 전체 흐름 ─────────────────────────

        IEnumerator Battle()
        {
            Hero.HomeX = Layout.HeroX;
            Enemy.HomeX = Layout.EnemyX;

            // 1-1 Encounter
            Signal(Phase.Encounter);
            AudioManager.Music("bgm_forest_battle");
            AudioManager.Ambience("amb_forest");
            _ui.SetPlanEnabled(false);
            Hero.SetX(-24); Enemy.SetX(Layout.WorldW + 24);
            Hero.Loop("walk_in"); Enemy.Loop("walk_in");
            _ui.Banner($"시작의 숲 — {_m.Enemy.Name} 출현!", 'h', 1.2f);
            StartCoroutine(Enemy.MoveTo(Enemy.HomeX, 1.1f));
            yield return Hero.MoveTo(Hero.HomeX, 1.1f);
            Dust(H(-6, 4), false);
            Dust(E(6, 4), true);
            Hero.Play("ready", next: "stance");
            Enemy.Play("ready", next: "stance");
            yield return Ms(Mathf.Max(Hero.Length("ready") * 1000f, 350f));

            while (!_m.IsOver)
            {
                // 1-2 Plan
                _m.BeginTurn();
                _ui.BeginDeal(); // 같은 프레임: 새 카드를 숨기고 덱 숫자를 뽑기 전으로
                Hero.Loop("stance"); Enemy.Loop("stance");
                _ui.Portrait("neutral");
                _ui.Banner($"턴 {_m.Turn} · 카드 배치", '7');
                yield return _ui.DealCo(); // 덱 → 손패 한 장씩
                _ui.RebuildCards();
                _commit = false;
                _ui.SetPlanEnabled(true);
                Signal(Phase.Plan);
                OnPlanStarted?.Invoke(_m, _ui);
                while (!_commit) yield return null;
                _ui.SetPlanEnabled(false);
                _ui.HideBanner();
                AudioManager.Sfx("sfx_commit");
                var plan = _m.Commit();
                yield return _ui.CommitGlow();
                yield return Ms(300);

                // 1-3·1-4 PlayerAttack
                Signal(Phase.PlayerAttack);
                _ui.Banner("공격!", 'n', 0.4f);
                foreach (var a in plan)
                {
                    if (_m.IsOver) break;
                    yield return PlayAction(a);
                }
                if (_m.IsOver) break;

                // 1-5 EnemyAttack ~ 1-11
                yield return EnemyTurn();
                if (_m.IsOver) break;

                yield return _ui.DiscardCo(); // 쓴 카드 → 버린 더미
                _m.EndTurn();
                yield return Ms(240);
            }

            _ui.SetPlanEnabled(false);
            _ui.HideClash();
            if (_m.Phase == Phase.Victory) yield return Victory();
            else yield return Defeat();
        }

        // ───────────────────────── 1-3·1-4 내 카드 발동 ─────────────────────────

        IEnumerator PlayAction(SlotAction a)
        {
            _ui.FireSlot(a.Slot);
            yield return Ms(120);
            string id = a.Card.Id;

            if (a.Card.Kind == CardKind.Attack)
            {
                // 기본 베기만 공용 근접 연출. 그 밖의 공격 카드는 카드마다 전용 모션·연출(GDD 5-1).
                if (id == "chain_thrust") yield return ChainThrust(a);
                else if (id == "arcane_slash") yield return ArcaneSlash(a);
                else
                {
                    // 근접: 적 앞 E.x − 24까지 대시 120ms(칼끝 +19가 고블린 몸 앞에 닿는 거리)
                    Dust(H(-6, 4), false);
                    yield return Hero.MoveTo(Enemy.X - 24, 0.12f, easeOut: true);
                    Hero.Play("slash");
                    AudioManager.Sfx("sfx_slash");
                    yield return Ms(180);
                    _w.Fx("fx_slash", H(12, 15), 60, "play", false, Palette.White, 24);
                    _w.Fx("fx_hit_spark", E(-5 + UnityEngine.Random.Range(-1, 2), 10 + UnityEngine.Random.Range(-1, 2)), 61, "play", false, Palette.Gold, 12);
                    yield return HitEnemy(a.DamagePerHit, 60, 2, 100);
                    yield return WaitAnimEnd(Hero);
                }
                if (!_m.IsOver)
                {
                    yield return Ms(200);
                    Hero.Loop("stance");
                    if (Mathf.Abs(Hero.X - Hero.HomeX) > 0.5f) // 제자리 기술(마력 베기)은 돌아올 필요 없음
                    {
                        Dust(H(6, 4), true);
                        yield return Hero.MoveTo(Hero.HomeX, 0.16f);
                    }
                }
                yield break;
            }

            switch (id)
            {
                case "hone":
                case "rune":
                    Hero.Play("buff", next: "stance");
                    AudioManager.Sfx("sfx_buff");
                    yield return Ms(80);
                    _w.Fx("fx_buff", H(7, 16), 60, "play", false, Palette.Gold, 24);
                    yield return Ms(240);
                    if (a.Slot == 1) { _ui.SlotGlow(0); _ui.SlotGlow(2); } else _ui.SlotGlow(a.Slot + 1);
                    yield return WaitAnimEnd(Hero);
                    break;
                case "guard":
                    Hero.Play("guard");
                    AudioManager.Sfx("sfx_guard");
                    yield return Ms(80);
                    _w.Fx("fx_guard", H(14, 16), 60, "play", false, Palette.Sky, 24);
                    _m.ApplySupport(a);
                    _ui.Float(Hero.Feet, $"막기 {a.Block}", FloatKind.Blocked);
                    yield return WaitAnimEnd(Hero);
                    break;
                case "potion":
                    Hero.Play("potion", next: "stance");
                    yield return Ms(270);
                    AudioManager.Sfx("sfx_heal");
                    _w.Fx("fx_heal", H(0, 14), 60, "play", false, Palette.Mint, 24);
                    _m.ApplySupport(a);
                    yield return Ms(240);
                    _ui.Float(Hero.Feet, "+" + a.Heal, FloatKind.Heal);
                    yield return WaitAnimEnd(Hero);
                    break;
                default: // parry: 발동 없음, 대기 표시만
                    _ui.SlotGlow(a.Slot);
                    yield return Ms(150);
                    yield break;
            }
            yield return Ms(200);
        }

        /// <summary>
        /// 사슬 찌르기(사용자 지정 연출): ① 사슬단검을 던진다 → ② 사슬 끝이 날아가 적에게 걸린다(팽팽해지는 한 박자)
        /// → ③ 사슬을 잡아당기며 주인공이 공중으로 날아간다(지나간 사슬은 사라짐) → ④ 도착하며 찌른다.
        /// 프레임: 1~2 던지기, 3~4 날아가는 자세, 5 타격, 6~8 복귀. 위치는 FX_LOG 1-4.
        /// </summary>
        IEnumerator ChainThrust(SlotAction a)
        {
            const string tag = "chain_thrust";
            // ① 던지기
            Hero.Play(tag);
            yield return Ms(60);
            Hero.ShowFrame(tag, 2, hold: true);
            AudioManager.Sfx("sfx_chain_throw");
            var hand = H(11, 17);
            var end = E(-6, 17);
            var chain = _w.Chain(hand, end, 0.14f);
            while (chain != null && !chain.Landed) yield return null;

            // ② 걸림: 작은 불꽃 + 적이 움찔 + 팽팽해지는 한 박자
            _w.Fx("fx_hit_spark", end, 61, "play", false, Palette.Gold, 12);
            AudioManager.Sfx("sfx_hit_enemy", 0.45f, 1.3f);
            StartCoroutine(Enemy.Jitter(0.08f, 1));
            _ui.Shake(1, 60, +1);
            yield return Ms(110);

            // ③ 잡아당기며 날아감
            AudioManager.Sfx("sfx_chain_dash");
            Dust(H(-6, 4), false);
            // 전용 자세 chain_pull(3·80 루프, 그림에서 발이 3px 뜸, 쥔 손 +15)이 있으면 그걸, 없으면 chain_thrust 3·4프레임 고정
            bool pull = Hero.Anim.Has("chain_pull");
            if (pull) Hero.Loop("chain_pull"); else Hero.ShowFrame(tag, 3, hold: true);
            float target = Enemy.X - 24, start = Hero.X;
            bool pose4 = false;
            int handX = pull ? 15 : 11;
            yield return Hero.FlyTo(target, 0.16f, pull ? 3 : 5, x =>
            {
                if (chain != null) chain.ConsumeBefore(x + handX);
                if (!pull && !pose4 && x > (start + target) / 2f) { pose4 = true; Hero.ShowFrame(tag, 4, hold: true); }
            });

            // ④ 타격
            Hero.ShowFrame(tag, 5, hold: false);
            _w.Fx("fx_hit_spark", E(-3, 13), 61, "play", false, Palette.Gold, 12);
            AudioManager.Sfx("sfx_slash");
            yield return HitEnemy(a.DamagePerHit, 50, 1, 80);
            yield return Ms(60);
            if (chain != null) Destroy(chain.gameObject);
            if (a.Hits > 1 && !_m.IsOver)
            {
                // 두 번째 찌르기: 4 → 5프레임을 한 번 더
                Hero.ShowFrame(tag, 4, hold: false);
                yield return Ms(60);
                _w.Fx("fx_hit_spark", E(-1, 15), 61, "play", false, Palette.Gold, 12);
                AudioManager.Sfx("sfx_slash");
                yield return HitEnemy(a.DamagePerHit, 70, 2, 100);
            }
            yield return WaitAnimEnd(Hero);
        }

        // 마력 베기(ART_LOG·FX_LOG 1-4b): 방출 프레임(1부터) · 그 프레임의 칼끝 T · 모으는 동안 칼날 가운데
        const int ArcaneReleaseFrame = 4;
        static readonly Vector2 ArcaneTip = new Vector2(25, 12), ArcaneChargeAt = new Vector2(-8, 12);
        static readonly Color ArcaneTint = new Color(0.55f, 0.95f, 1f, 1f);

        /// <summary>
        /// 마력 베기(전용 연출, 제자리, FX_LOG 1-4b): ① 배경이 어두워지며 검에 마력을 모은다(360ms) → ② 크게 휘둘러 초승달 검기를 쏜다(120ms 비행)
        /// → ③ 명중 폭발(번쩍 50%·40ms + 히트스톱 110 + 흔들림 4/200) → ④ 3번 칸(마무리) 보너스면 120ms 뒤 큰 폭발(스톱 90, 4/220).
        /// 새 그림(arcane_charge, fx_arcane_charge, fx_arcane_wave)이 아직 없으면 기존 그림으로 대신한다.
        /// </summary>
        IEnumerator ArcaneSlash(SlotAction a)
        {
            const string tag = "arcane_slash";
            var art = GameAssets.Instance;
            bool hasCharge = Hero.Anim.Has("arcane_charge");

            // ① 모으기
            _w.Dim(0.45f, 0.08f);
            if (hasCharge) Hero.Loop("arcane_charge"); else Hero.ShowFrame(tag, 2, hold: true);
            AudioManager.SfxOr("sfx_arcane_charge", "sfx_buff", 1f, 1.2f);
            if (art.Anim("fx_arcane_charge") != null) _w.Fx("fx_arcane_charge", H(ArcaneChargeAt.x, ArcaneChargeAt.y), 60);
            else _w.Fx("fx_buff", H(7, 16), 60, "play", false, Palette.Cyan, 24, ArcaneTint);
            yield return Ms(300);
            Hero.Flash(ArcaneTint, 0.06f);
            yield return Ms(60);

            // ② 방출: 방출 프레임에 검기가 칼끝에서 나간다
            int startFrame = hasCharge ? 1 : 3;
            Hero.ShowFrame(tag, startFrame, hold: false);
            yield return Ms((Hero.TimeToFrame(tag, ArcaneReleaseFrame) - Hero.TimeToFrame(tag, startFrame)) * 1000f);
            AudioManager.SfxOr("sfx_arcane_wave", "sfx_slash", 1f, 0.85f);
            _ui.Shake(1, 60, +1);
            // 검기 중심: 칼끝 T → E(−10, T.y) 등속 120ms(앞날이 중심 +10이라 도착 때 적 몸에 닿음), 높이 고정
            Vector2 from = H(ArcaneTip.x, ArcaneTip.y), to = new Vector2(Enemy.Feet.x - 10, from.y);
            if (art.Anim("fx_arcane_charge")?.Get("release") != null) _w.Fx("fx_arcane_charge", from, 61, "release");
            bool hasWave = art.Anim("fx_arcane_wave") != null;
            var wave = hasWave ? _w.FxObject("fx_arcane_wave", from, 62, "fly", loop: true)
                               : _w.FxObject("fx_slash", from, 62, "play", loop: false, tint: ArcaneTint);
            const float fly = 0.12f;
            for (float t = 0f; t < fly && wave != null; t += Time.deltaTime)
            {
                WorldView.MoveFx(wave, Vector2.Lerp(from, to, t / fly));
                yield return null;
            }
            if (wave != null) Destroy(wave);

            // ③ 명중
            AudioManager.Sfx("sfx_arcane");
            _w.Fx("fx_arcane", E(-4, 9), 61, "play", false, Palette.Cyan, 32);
            _w.Flash(Color.white, 0.5f, 0.04f); // 번쩍은 첫 명중 한 번만
            bool bonus = a.Slot == 2; // 3번 칸(마무리) 보너스 "마력 폭발"
            if (!bonus) _w.Dim(0f, 0.15f);
            yield return HitEnemy(a.DamagePerHit, 110, 4, 200);

            // ④ 보너스 폭발: 피해는 모델이 한 번에 넣었으므로 숫자는 하나, 폭발·스톱·흔들림만 한 번 더(명중 +120ms)
            _w.Dim(0f, 0.15f);
            if (bonus && !_m.IsOver)
            {
                yield return Ms(10);
                AudioManager.Sfx("sfx_arcane", 0.8f, 1.2f);
                _w.Fx(art.Anim("fx_arcane_big") != null ? "fx_arcane_big" : "fx_arcane", E(-2, 13), 61, "play", false, Palette.Cyan, 32);
                Enemy.Flash(ArcaneTint, 0.04f);
                _ui.Shake(4, 220, +1);
                yield return StopWait(90);
            }
            yield return WaitAnimEnd(Hero);
        }

        static IEnumerator WaitAnimEnd(FighterView f)
        {
            while (f.OnceRemaining > 0f) yield return null;
        }

        /// <summary>적에게 한 타: 큰 피해(≥12) +20ms·흔들림+1, 마무리 일격 200ms·4/300. 숫자는 히트스톱 끝에.</summary>
        IEnumerator HitEnemy(int dmg, int stopMs, int shakeA, int shakeMs)
        {
            _m.HitEnemy(dmg);
            AudioManager.Sfx("sfx_hit_enemy", 0.9f);
            if (dmg >= 12) { stopMs += 20; shakeA += 1; }
            if (_m.IsOver) { stopMs = Mathf.Max(stopMs, 200); shakeA = Mathf.Max(shakeA, 4); shakeMs = Mathf.Max(shakeMs, 300); }
            Enemy.Play("hurt", next: _m.IsOver ? null : "stance");
            Enemy.Flash(new Color(1f, 0.75f, 0.75f), 0.04f);
            _ui.Shake(shakeA, shakeMs, +1);
            yield return StopWait(stopMs);
            _ui.Float(Enemy.Feet, dmg.ToString(), FloatKind.EnemyDamage);
        }

        // ───────────────────────── 1-5 ~ 1-11 적 공격 · 패링 경합 · 반격 ─────────────────────────

        IEnumerator EnemyTurn()
        {
            Signal(Phase.EnemyAttack);
            _ui.Banner("적의 공격", 'm', 0.5f);
            Dust(E(6, 4), true);
            yield return Enemy.MoveTo(Hero.X + 28, 0.15f);
            var r = _m.EnemyAttack();
            Enemy.Play("attack");
            AudioManager.Sfx("sfx_enemy_attack");
            yield return Ms(210);
            if (r.Parried) Hero.Play("parry", next: "clash");
            yield return Ms(70);
            _ui.RevealTarget(r.Slot, true);

            if (!r.Parried)
            {
                yield return HeroHurt(r);
                yield return EnemyReturn();
                _ui.RevealTarget(r.Slot, false);
                yield break;
            }

            // 1-6 Parry
            Signal(Phase.ParryClash);
            AudioManager.Sfx("sfx_parry");
            _w.Fx("fx_clash_spark", H(12, 12), 70, "play_3", false, Palette.White, 24);
            _ui.Shake(2, 120);
            _ui.Portrait("focus");
            yield return StopWait(120);
            Dust(H(-6, 4), false);
            Dust(E(6, 4), true);
            StartCoroutine(Enemy.MoveTo(Layout.ClashEnemyX, 0.15f));
            yield return Hero.MoveTo(Layout.ClashHeroX, 0.15f);
            Hero.Loop("clash"); Enemy.Loop("clash");

            var c = _m.Clash;
            _ui.ShowClash(c);
            yield return new WaitForSecondsRealtime(0.12f + 0.03f * c.Keys.Length); // 키 등장 끝 → 타이머 시작
            _push = 0;
            while (c.State == ClashState.Running)
            {
                char? key = ClashInputOverride != null ? ClashInputOverride(c) : ReadWasd();
                if (key.HasValue)
                {
                    int idx = c.Index;
                    bool ok = c.Press(key.Value);
                    _ui.ClashKeyResult(idx, ok);
                    if (ok && c.State == ClashState.Running) ClashBeat(idx + 1);
                }
                int before = c.Index;
                c.Tick(Time.deltaTime);
                if (c.State == ClashState.Failed && !key.HasValue) _ui.ClashTimeout(before);
                _ui.UpdateClash(c);
                yield return null;
            }
            _ui.UpdateClash(c);

            if (c.State == ClashState.Success)
            {
                // 1-8 경합 성공
                AudioManager.Sfx("sfx_clash_key_" + Mathf.Clamp(c.Keys.Length, 1, 6));
                AudioManager.Sfx("sfx_parry_success");
                _w.Fx("fx_clash_spark", H(12, 17), 70, "play_3", false, Palette.White, 28);
                _w.Fx("fx_parry_flash", H(12, 17), 71, "play", false, Palette.Cyan, 32);
                _ui.Shake(4, 200);
                _ui.HideClashAfter(0.4f); // H2: 결과를 읽을 시간
                yield return StopWait(160);
                Hero.OffsetX = Enemy.OffsetX = 0;
                Hero.SetX(Hero.X); Enemy.SetX(Enemy.X);
                Enemy.Play("stagger");
                Dust(E(6, 4), true);
                StartCoroutine(Enemy.MoveTo(Enemy.X + 10, 0.16f));
                yield return Ms(240);
                _ui.RevealTarget(r.Slot, false);

                // 1-11 Counter
                int dmg = _m.FinishClash();
                Signal(Phase.Counter);
                _ui.Banner("반격!", 'B', 0.4f);
                Hero.Play("counter");
                AudioManager.Sfx("sfx_counter");
                StartCoroutine(Hero.MoveTo(Enemy.X - 22, 0.15f, easeOut: false));
                yield return Ms(50);
                Dust(H(-6, 4), false);
                yield return Ms(100);
                _w.Fx("fx_counter", H(14, 15), 70, "play", false, Palette.Cyan, 32);
                _w.Fx("fx_hit_spark", E(-4, 18), 71, "play", false, Palette.Gold, 12);
                AudioManager.Sfx("sfx_hit_enemy");
                Enemy.Play("hurt", next: _m.IsOver ? null : "stance");
                Enemy.Flash(new Color(1f, 0.75f, 0.75f), 0.04f);
                bool fatal = _m.IsOver;
                _ui.Shake(5, fatal ? 300 : 240, +1);
                yield return StopWait(fatal ? 200 : 140);
                _ui.Float(Enemy.Feet, dmg.ToString(), FloatKind.Counter);
                yield return WaitAnimEnd(Hero);
                yield return Ms(200);
                if (!_m.IsOver)
                {
                    Hero.Loop("stance"); Enemy.Loop("stance");
                    StartCoroutine(Hero.MoveTo(Hero.HomeX, 0.2f));
                    yield return Enemy.MoveTo(Enemy.HomeX, 0.2f);
                }
            }
            else
            {
                // 1-9 경합 실패: 불꽃은 밀린 자리 그대로에서, 그다음 밀기 풀기
                AudioManager.Sfx("sfx_clash_fail");
                _w.Fx("fx_clash_spark", H(12, 15), 70, "play", false, Palette.Red, 16);
                Hero.OffsetX = Enemy.OffsetX = 0;
                Hero.SetX(Hero.X); Enemy.SetX(Enemy.X);
                _ui.Shake(2, 120);
                yield return StopWait(80);
                yield return Ms(70);
                if (DebugAutomation.Flag("-cdClashFailHold")) yield return Ms(1500); // 캡처용
                _ui.HideClash();
                _m.FinishClash();
                Enemy.Play("attack");
                yield return HeroHurt(_m.LastEnemyAttack);
                if (!_m.IsOver)
                {
                    Hero.Loop("stance");
                    StartCoroutine(Hero.MoveTo(Hero.HomeX, 0.16f));
                }
                yield return EnemyReturn();
                _ui.RevealTarget(r.Slot, false);
            }
            if (!_m.IsOver) _ui.Portrait("neutral");
        }

        /// <summary>1-7 경합 키 k번째 성공(마지막 키 제외): 단계·스톱·흔들림이 점점 커지고 칼 맞댄 지점이 적 쪽으로 1px씩.</summary>
        void ClashBeat(int k)
        {
            int lv = Mathf.Min(3, 1 + (k - 1) / 2);
            AudioManager.Sfx("sfx_clash_key_" + Mathf.Clamp(k, 1, 6));
            Hero.Play("clash_push", next: "clash");
            Enemy.Play("clash_push", next: "clash");
            _push++;
            Hero.OffsetX = _push;
            Enemy.OffsetX = _push;
            Hero.SetX(Hero.X); Enemy.SetX(Enemy.X);
            Vector2[] jitter = { new Vector2(-1, 1), new Vector2(1, 0), new Vector2(0, -1), new Vector2(-1, 0), new Vector2(1, 1) };
            _w.Fx("fx_clash_spark", H(12, 17) + jitter[(k - 1) % jitter.Length], 70, lv == 1 ? "play" : "play_" + lv, false, Palette.Gold, 12 + 4 * lv);
            _ui.Shake(lv, 60 + 10 * k);
            Stop(25 + 10 * (k - 1)); // 애니만 정지, 타이머·입력은 계속
        }

        static char? ReadWasd()
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            if (kb.wKey.wasPressedThisFrame) return 'W';
            if (kb.aKey.wasPressedThisFrame) return 'A';
            if (kb.sKey.wasPressedThisFrame) return 'S';
            if (kb.dKey.wasPressedThisFrame) return 'D';
            return null;
        }

        /// <summary>1-10 Hurt(0 = 맞는 순간).</summary>
        IEnumerator HeroHurt(EnemyAttackResult r)
        {
            Signal(Phase.Hurt);
            bool fatal = _m.IsOver;
            int stop, a, t;
            if (r.Taken > 0)
            {
                _w.Fx("fx_enemy_hit", H(3, 10), 60, "play", false, Palette.Red, 24);
                if (r.Blocked > 0) { _w.Fx("fx_guard", H(14, 16), 61, "play", false, Palette.Sky, 24); AudioManager.Sfx("sfx_guard"); stop = 90; a = 2; t = 120; }
                else { stop = 90; a = 3; t = 160; }
                Hero.Play("hurt", next: fatal ? null : "stance");
                Hero.Flash(new Color(1f, 0.7f, 0.7f), 0.04f);
                AudioManager.Sfx("sfx_hit_player");
                _ui.Portrait("hurt");
            }
            else
            {
                _w.Fx("fx_guard", H(14, 16), 61, "play", false, Palette.Sky, 24);
                _w.Fx("fx_hit_spark", H(12, 10), 62, "play", false, Palette.Gold, 12);
                AudioManager.Sfx("sfx_guard");
                stop = 60; a = 1; t = 80;
            }
            if (fatal) { stop = 200; a = 4; t = 300; }
            _ui.Shake(a, t, -1);
            yield return StopWait(stop);
            if (r.Blocked > 0) _ui.Float(Hero.Feet, $"막음 {r.Blocked}", FloatKind.Blocked);
            if (r.Taken > 0)
            {
                if (r.Blocked > 0) yield return new WaitForSeconds(0.08f);
                _ui.Float(Hero.Feet, "-" + r.Taken, FloatKind.HeroDamage);
            }
        }

        IEnumerator EnemyReturn()
        {
            if (_m.IsOver) yield break;
            yield return Ms(120);
            Enemy.Loop("stance");
            Dust(E(-6, 4), false);
            yield return Enemy.MoveTo(Enemy.HomeX, 0.16f);
        }

        // ───────────────────────── 1-12·1-13 승패 ─────────────────────────

        IEnumerator Victory()
        {
            Signal(Phase.Victory);
            Enemy.Play("death");
            yield return Ms(630);
            _w.Fx("fx_death", E(0, 12), 70, "play", false, Palette.Moss, 32);
            yield return Ms(60);
            _w.SetVisible(Enemy, false);
            yield return Ms(620);
            Hero.Play("victory", next: "idle");
            _ui.Portrait("smile");
            AudioManager.Sfx("sfx_victory");
            yield return Ms(600);
            _ui.ShowResult(true);
        }

        IEnumerator Defeat()
        {
            Signal(Phase.Defeat);
            Hero.Play("death");
            _ui.Portrait("hurt");
            AudioManager.Sfx("sfx_defeat");
            yield return Ms(500);
            Dust(H(-8, 4), false);
            Dust(H(8, 4), true);
            _ui.Shake(2, 150);
            yield return Ms(300);
            _ui.ShowResult(false);
        }
    }
}
