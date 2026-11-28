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
        /// <summary>빨리 감기를 받는 구간(개시 ~ 다음 배치 전, 경합·안내 제외).</summary>
        bool _fast, _inClash;
        /// <summary>지금 발동 중인 칸(0~2, 아니면 −1): 1→2→3칸으로 갈수록 타격이 세진다.</summary>
        int _slotNow = -1;
        int _filledBefore;

        /// <summary>자동 검증용: 배치 단계에 들어오면 호출.</summary>
        public static Action<BattleModel, BattleUi> OnPlanStarted;
        /// <summary>자동 검증용: 경합 중 매 프레임 키 입력을 대신 넣는다(null이면 키보드).</summary>
        public static Func<Clash, char?> ClashInputOverride;
        public static Action<Phase> OnPhase;
        /// <summary>튜토리얼 안내(없으면 null): (전투, 시점 plan·enemy·clash) → 띄울 글 쪽들(쪽마다 1~3줄). 클릭으로 넘길 때까지 전투가 멈춘다.</summary>
        public static Func<BattleModel, string, System.Collections.Generic.List<BattleUi.TipPage>> TipSource;

        IEnumerator Tips(string moment)
        {
            var pages = TipSource?.Invoke(_m, moment);
            if (pages == null || pages.Count == 0) yield break;
            yield return _ui.TipCo(pages);
            yield return null; // 안내를 넘긴 Space가 같은 프레임에 [전투 개시]로 먹지 않게
        }

        FighterView Hero => _w.Hero;
        /// <summary>지금 상대하는 적의 그림: 내 공격 때는 지목한 적, 적 차례에는 공격하는 적.</summary>
        FighterView Enemy => _cur != null ? _cur : _w.Foes[0];
        FighterView _cur;
        FighterView View(int foe) => _w.Foes[Mathf.Clamp(foe, 0, _w.Foes.Length - 1)];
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
            WorldTime.Scale = 1f;
            WorldTime.Frozen = false;
            _fast = _inClash = false;
            _slotNow = -1;
            _filledBefore = 0;
            ClearBossFx();
            _sayDeflect = false;
            _ui.CommitRequested -= OnCommit;
            _ui.CommitRequested += OnCommit;
            _ui.Bind(m);
            _ui.Bag.Use = UseBagItem;
            Hero.OffsetX = Hero.OffsetY = 0;
            Hero.Hold = false;
            _w.ResetCovers();
            _w.SetupFoes(m.Foes);
            _cur = View(m.Focus);
            StartCoroutine(Battle());
        }

        /// <summary>전투를 멈추고 비운다(필드로 나갈 때).</summary>
        public void Halt()
        {
            StopAllCoroutines();
            FighterView.Frozen = false;
            WorldTime.Frozen = false;
            _freezing = false;
            _fast = _inClash = false;
            Time.timeScale = 1f;
            WorldTime.Scale = 1f;
            _m = null;
        }

        void OnDisable() { Time.timeScale = 1f; WorldTime.Frozen = false; WorldTime.Scale = 1f; }

        void OnCommit() { if (_m != null && _m.Phase == Phase.Plan) _commit = true; }

        /// <summary>전투 가방(16-4): 카드 칸을 안 쓰고 한 턴에 하나. 회복 = 리에트 머리 숫자, 덩굴 감은 돌 = 그 적이 맞음.</summary>
        void UseBagItem(ConsumableDef d, int foe)
        {
            var s = GameRoot.Instance != null ? GameRoot.Instance.State : null;
            if (_m == null || s == null || _m.ItemBlock(d) != null || s.ItemCount(d.Id) <= 0) return;
            bool alive = foe >= 0 && _m.Foes[foe].Alive;
            int v = _m.UseItem(d, foe);
            if (v < 0) return;
            s.SpendInBattle(d.Id);
            if (d.Use == UseEffect.Heal)
            {
                AudioManager.SfxOr("sfx_heal", "sfx_ui_click", 0.8f);
                _ui.Float(Hero.Feet, "+" + v, FloatKind.Heal);
            }
            else if (d.Use == UseEffect.Throw)
            {
                var view = View(foe);
                AudioManager.SfxOr("sfx_sling_hit", "sfx_hit_enemy", 0.8f); // 되돌린 돌이 던진 놈을 맞힘
                view.Play("hurt", next: _m.Foes[foe].Alive ? "stance" : null);
                view.Flash(new Color(1f, 0.75f, 0.75f), 0.04f);
                _ui.Float(view.Feet, v.ToString(), FloatKind.EnemyDamage);
                if (alive && !_m.Foes[foe].Alive && !_m.IsOver) StartCoroutine(FoeDown(view));
                if (_m.IsOver) _cur = view;
            }
            GameRoot.Instance.Save();
        }

        public void RequestCommit() => OnCommit();

        void Update()
        {
            if (_m != null && _m.Phase == Phase.Plan && _ui.PlanEnabled && !_ui.TipOpen && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                _commit = true;
            // 빨리 감기(11-27): 설정 배속(×1·×1.5·×2) × Space 또는 마우스 오른쪽을 누르는 동안 ×2(최대 ×3). 경합·안내·배치 중에는 ×1.
            float want = 1f;
            if (_m != null && _fast && !_inClash && !_ui.TipOpen)
            {
                want = GameSettings.BattleSpeed;
                bool hold = (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) || (Mouse.current != null && Mouse.current.rightButton.isPressed)
                            || DebugAutomation.Flag("-cdFast");
                if (hold) want = Mathf.Min(3f, want * 2f);
            }
            if (!Mathf.Approximately(Time.timeScale, want)) Time.timeScale = want;
            if (_ui != null) _ui.FastMark(want > GameSettings.BattleSpeed + 0.01f ? want : 1f); // 설정 배속은 늘 그대로라 표시 안 함, 눌러서 더 빠를 때만
            // 세 칸이 다 차면: 리에트가 자세를 다잡고 [전투 개시]가 숨 쉰다
            if (_m != null && _m.Phase == Phase.Plan && _ui.PlanEnabled)
            {
                int filled = 0;
                for (int i = 0; i < Stats.SlotCount; i++) if (_m.Slots[i] != null) filled++;
                if (filled == Stats.SlotCount && _filledBefore < Stats.SlotCount) { Hero.Play("ready", next: "stance"); AudioManager.SfxOr("sfx_ui_equip", "sfx_card_place", 0.6f); }
                _ui.PulseStart(filled == Stats.SlotCount);
                _filledBefore = filled;
            }
            else if (_ui != null) _ui.PulseStart(false);
        }

        static IEnumerator Ms(float ms) { if (ms > 0f) yield return new WaitForSeconds(ms / 1000f); }

        void Signal(Phase p) => OnPhase?.Invoke(p);

        // ── 히트스톱(11-27 게임 주스): 캐릭터·이펙트·날아가는 돌까지 월드 전체가 멈춤, 겹치면 긴 쪽 하나. UI·흔들림·경합 타이머는 계속 ──

        void Stop(int ms)
        {
            float until = Time.unscaledTime + ms / 1000f / Mathf.Max(1f, Time.timeScale);
            if (until > _freezeUntil) _freezeUntil = until;
            if (!_freezing) StartCoroutine(FreezeCo());
        }

        IEnumerator FreezeCo()
        {
            _freezing = true;
            FighterView.Frozen = true;
            WorldTime.Frozen = true;
            while (Time.unscaledTime < _freezeUntil) yield return null;
            FighterView.Frozen = false;
            WorldTime.Frozen = false;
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
            int foes = _m.Foes.Count;
            // 문지기 석상(사용자 11-28 "뿌리째 미끄러져 옴"): 석상은 처음부터 제자리에 박혀 있고 움직이지 않는다. 리에트가 칼끝 닿는 거리까지 다가선다
            bool statueFight = foes == 1 && _m.Foes[0].Def.Statue;
            if (statueFight) { View(0).HomeX = StatueHomeX; Hero.HomeX = StatueHomeX - StatueStand; }

            // 1-1 Encounter
            Signal(Phase.Encounter);
            bool bossFight = false;
            foreach (var f in _m.Foes) bossFight |= f.Def.Habit == EnemyHabit.Boss;
            bossFight |= statueFight;
            string bossSong = statueFight && GameAssets.Instance.Audio("bgm_statue") != null ? "bgm_statue" : "bgm_boss";
            AudioManager.Music(bossFight && GameAssets.Instance.Audio(bossSong) != null ? bossSong : "bgm_forest_battle"); // 우두머리 싸움은 보스 곡
            AudioManager.Ambience("amb_forest");
            _ui.SetPlanEnabled(false);
            Hero.SetX(-24);
            Hero.Loop("walk_in");
            if (statueFight) { var v = View(0); v.SetX(v.HomeX); v.ShowFrame("wake", 1, hold: true); } // 고개 숙인 채 기다림
            else for (int i = 0; i < foes; i++) { var v = View(i); v.SetX(Layout.WorldW + 24 + 26 * i); v.Loop("walk_in"); StartCoroutine(v.MoveTo(v.HomeX, 1.1f)); }
            if (statueFight) _ui.Banner(Tx("ch3_boss_banner", "문지기 석상이 검을 맞댄다!"), 'h', 1.2f);
            else _ui.Banner(foes > 1 ? $"시작의 숲 — 이끼 고블린 {foes}마리 출현!" : $"시작의 숲 — {BattleUi.EnemyName(_m.Enemy)} 출현!", 'h', 1.2f);
            yield return Hero.MoveTo(Hero.HomeX, 1.1f);
            Dust(H(-6, 4), false);
            if (statueFight)
            {
                // 리에트가 다가서자 석상이 고개를 들고 검을 비스듬히 내민다(wake)
                var v = View(0);
                v.Play("wake", next: "stance");
                AudioManager.SfxOr("sfx_statue_grind", "sfx_card_place", 0.8f);
                _ui.Shake(1, 400);
                Hero.Play("ready", next: "stance");
                yield return Ms(Mathf.Max(v.Length("wake") * 1000f, 350f));
            }
            else
            {
                for (int i = 0; i < foes; i++) { var v = View(i); Dust(v.Feet + new Vector2(6, 4), true); v.Play("ready", next: "stance"); }
                Hero.Play("ready", next: "stance");
                yield return Ms(Mathf.Max(Hero.Length("ready") * 1000f, 350f));
            }

            while (!_m.IsOver)
            {
                // 1-2 Plan
                _m.BeginTurn();
                _ui.BeginDeal(); // 같은 프레임: 새 카드를 숨기고 덱 숫자를 뽑기 전으로
                Hero.Loop("stance");
                for (int i = 0; i < foes; i++) if (_m.Foes[i].Alive) View(i).Loop("stance");
                _cur = View(_m.Focus);
                _ui.Portrait("neutral");
                _ui.Banner($"턴 {_m.Turn} · 카드 배치", '7');
                yield return _ui.DealCo(); // 덱 → 손패 한 장씩
                _ui.RebuildCards();
                yield return FoeArrivals(); // 2장: 보스 울음 · 졸개 등장
                yield return Tips("plan");
                _commit = false;
                _fast = false;
                _filledBefore = 0;
                _ui.SetPlanEnabled(true);
                Signal(Phase.Plan);
                OnPlanStarted?.Invoke(_m, _ui);
                while (!_commit && !_m.IsOver) yield return null;
                if (_m.IsOver) break; // 덩굴 감은 돌로 마지막 적을 쓰러뜨림
                _ui.SetPlanEnabled(false);
                _ui.HideBanner();
                AudioManager.Sfx("sfx_commit");
                var plan = _m.Commit();
                _ui.PulseStart(false);
                _fast = true;
                yield return _ui.CommitGlow();
                yield return Ms(180);

                // 1-3·1-4 PlayerAttack
                Signal(Phase.PlayerAttack);
                _ui.Banner("공격!", 'n', 0.4f);
                foreach (var a in plan)
                {
                    if (_m.IsOver) break;
                    yield return PlayAction(a);
                }
                _slotNow = -1;
                if (_m.IsOver) break;

                // 1-5 EnemyAttack ~ 1-11
                yield return EnemyTurn();
                if (_m.IsOver) break;

                yield return _ui.DiscardCo(); // 쓴 카드 → 버린 더미
                _m.EndTurn();
                _fast = false;
                yield return Ms(160);
            }

            _ui.SetPlanEnabled(false);
            _ui.HideClash();
            if (_m.Phase == Phase.Victory) yield return Victory();
            else yield return Defeat();
        }

        // ───────────────────────── 1-3·1-4 내 카드 발동 ─────────────────────────

        // 베기 1프레임(칼을 치켜든 자세)의 칼끝, 발 기준(heroine 64×48, 발 = (32, 47))
        static readonly Vector2 SlashRaiseTip = new Vector2(6, 28);
        static readonly Color GhostTint = new Color(1f, 1f, 1f, 0.75f); // 잔상 색은 FighterView.Ghost의 진한 파랑(안개 낀 배경에 묻히지 않게)

        /// <summary>
        /// 근접 돌진 전 숨 고르기(11-28): 월드가 0.3배로 느려지고, 리에트가 칼을 치켜들며(베기 1프레임) 4px 물러난 뒤 칼끝이 반짝 → 원래 속도로.
        /// 게임 시간 약 0.24초 + 슬로우 드나듦 0.09초(실제).
        /// </summary>
        IEnumerator Windup(Vector2 tip)
        {
            Hero.ShowFrame("slash", 1, hold: true);
            AudioManager.SfxOr("sfx_slow_in", "sfx_parry", 0.4f, 1.3f);
            StartCoroutine(SlowTo(0.3f, 0.04f));
            StartCoroutine(Hero.MoveTo(Hero.X - 4, 0.05f));
            yield return Ms(80);
            _w.Fx("fx_hit_spark", tip, 61, "play", false, Palette.White, 8);
            yield return Ms(160);
            yield return SlowTo(1f, 0.05f);
        }

        /// <summary>빠른 돌진(ease-out) + 14px마다 잔상(파란 실루엣, 0.2초에 사라짐).</summary>
        IEnumerator DashTo(FighterView f, float x, float dur)
        {
            float from = f.X, t = 0f, lastX = float.MinValue;
            while (t < dur)
            {
                if (FighterView.Frozen) { yield return null; continue; }
                if (Mathf.Abs(f.X - lastX) >= 14f) { f.Ghost(GhostTint, 0.2f); lastX = f.X; }
                t += WorldTime.Dt;
                float k = Mathf.Clamp01(t / dur);
                f.SetX(Mathf.Lerp(from, x, 1f - (1f - k) * (1f - k)));
                yield return null;
            }
            f.SetX(x);
        }

        IEnumerator PlayAction(SlotAction a)
        {
            _cur = View(_m.Focus); // 앞 칸에서 지목한 적이 쓰러졌으면 다음 적으로 넘어가 있다
            _m.HitSlot = a.Slot;
            _slotNow = a.Slot;
            string id = a.Card.Id;
            if (id == "arcane_slash") yield return _ui.CutInCo(a.Card.Name); // 강한 카드: 리에트 눈매 컷인
            yield return _ui.CastCo(a.Slot, a.Card, H(0, 16));
            Hero.WhiteFlash(0.04f, 0.35f); // 카드 힘이 리에트에게 들어감
            yield return Ms(40);

            if (a.Card.Kind == CardKind.Attack)
            {
                // 기본 베기만 공용 근접 연출. 그 밖의 공격 카드는 카드마다 전용 모션·연출(GDD 5-1).
                if (id == "chain_thrust" || id == "chain_hook") yield return ChainThrust(a); // 사슬 걸기도 던져 걸고 당기는 같은 형
                else if (id == "arcane_slash") yield return ArcaneSlash(a);
                else
                {
                    // 근접(11-28 사용자 "적 앞으로 가기 전에 살짝 슬로우 후 대시"):
                    // ① 숨 고르기(Windup) ② 베기 2프레임(칼을 뒤로 뺀 자세)으로 적 앞 E.x − 24까지 잔상 대시 90ms
                    // ③ 도착하자마자 3프레임(휘두름)부터 → 4프레임에 명중(칼끝 +19가 고블린 몸 앞에 닿는 거리)
                    yield return Windup(H(SlashRaiseTip.x, SlashRaiseTip.y));
                    Dust(H(-6, 4), false);
                    AudioManager.SfxOr("sfx_chain_dash", "sfx_slash", 0.6f, 1.2f);
                    Hero.ShowFrame("slash", 2, hold: true);
                    yield return DashTo(Hero, Enemy.X - 24, 0.09f);
                    Hero.ShowFrame("slash", 3, hold: false);
                    AudioManager.Sfx("sfx_slash");
                    yield return Ms(60);
                    _w.Fx("fx_slash", H(12, 15), 60, "play", false, Palette.White, 24);
                    _w.Fx("fx_hit_spark", E(-5 + UnityEngine.Random.Range(-1, 2), 10 + UnityEngine.Random.Range(-1, 2)), 61, "play", false, Palette.Gold, 12);
                    yield return HitEnemy(a.DamagePerHit, 50, 2, 90);
                    yield return WaitAnimEnd(Hero);
                }
                if (!_m.IsOver)
                {
                    yield return Ms(130);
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
                    yield return Ms(100);
                    yield break;
            }
            yield return Ms(140);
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
            // 팽팽해지는 한 박자 = 슬로우(11-28 "가기 전에 살짝 슬로우 후 대시")
            StartCoroutine(SlowTo(0.3f, 0.04f));
            AudioManager.SfxOr("sfx_slow_in", "sfx_parry", 0.35f, 1.4f);
            yield return Ms(150);
            yield return SlowTo(1f, 0.05f);

            // ③ 잡아당기며 날아감
            AudioManager.Sfx("sfx_chain_dash");
            Dust(H(-6, 4), false);
            // 전용 자세 chain_pull(3·80 루프, 그림에서 발이 3px 뜸, 쥔 손 +15)이 있으면 그걸, 없으면 chain_thrust 3·4프레임 고정
            bool pull = Hero.Anim.Has("chain_pull");
            if (pull) Hero.Loop("chain_pull"); else Hero.ShowFrame(tag, 3, hold: true);
            float target = Enemy.X - 24, start = Hero.X;
            bool pose4 = false;
            int handX = pull ? 15 : 11;
            float lastGhost = float.MinValue;
            yield return Hero.FlyTo(target, 0.16f, pull ? 3 : 5, x =>
            {
                if (chain != null) chain.ConsumeBefore(x + handX);
                if (Mathf.Abs(x - lastGhost) >= 12f) { Hero.Ghost(GhostTint, 0.2f); lastGhost = x; }
                if (!pull && !pose4 && x > (start + target) / 2f) { pose4 = true; Hero.ShowFrame(tag, 4, hold: true); }
            });

            // ④ 타격
            Hero.ShowFrame(tag, 5, hold: false);
            _w.Fx("fx_hit_spark", E(-3, 13), 61, "play", false, Palette.Gold, 12);
            AudioManager.Sfx("sfx_slash");
            yield return HitEnemy(a.DamagePerHit, 50, 1, 80);
            yield return Ms(60);
            if (chain != null) Destroy(chain.gameObject);
            if (a.Hits > 1 && !_m.IsOver && _hitFoeAlive)
            {
                // 두 번째 찌르기: 4 → 5프레임을 한 번 더(처음 겨눈 적이 쓰러졌으면 남은 타는 사라진다)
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
            GameObject chargeFx = null;
            if (art.Anim("fx_arcane_charge") != null) chargeFx = _w.FxObject("fx_arcane_charge", H(ArcaneChargeAt.x, ArcaneChargeAt.y), 60, "play", loop: true); // 모으는 내내 돈다
            else _w.Fx("fx_buff", H(7, 16), 60, "play", false, Palette.Cyan, 24, ArcaneTint);
            yield return Ms(480); // 11-28 "너무 빨리 지나감": 300 → 480
            Hero.Flash(ArcaneTint, 0.08f);
            yield return Ms(80);
            if (chargeFx != null) Destroy(chargeFx);

            // ② 방출: 방출 프레임에 검기가 칼끝에서 나간다
            int startFrame = hasCharge ? 1 : 3;
            Hero.ShowFrame(tag, startFrame, hold: false);
            yield return Ms((Hero.TimeToFrame(tag, ArcaneReleaseFrame) - Hero.TimeToFrame(tag, startFrame)) * 1000f);
            AudioManager.SfxOr("sfx_arcane_wave", "sfx_slash", 1f, 0.85f);
            _ui.Shake(1, 60, +1);
            // 검기 중심: 칼끝 T → E(−10, T.y) 등속(앞날이 중심 +10이라 도착 때 적 몸에 닿음), 높이 고정.
            // 11-28 "너무 빨리 지나감": 나가는 순간 50ms 멈칫 → 월드 0.55배 슬로우 속에서 0.2초(월드 시간) 날아간다(전엔 120ms 그냥)
            Vector2 from = H(ArcaneTip.x, ArcaneTip.y), to = new Vector2(Enemy.Feet.x - 10, from.y);
            if (art.Anim("fx_arcane_charge")?.Get("release") != null) _w.Fx("fx_arcane_charge", from, 61, "release");
            bool hasWave = art.Anim("fx_arcane_wave") != null;
            var wave = hasWave ? _w.FxObject("fx_arcane_wave", from, 62, "fly", loop: true)
                               : _w.FxObject("fx_slash", from, 62, "play", loop: false, tint: ArcaneTint);
            yield return StopWait(50);
            StartCoroutine(SlowTo(0.55f, 0.03f));
            const float fly = 0.2f;
            for (float t = 0f; t < fly && wave != null; t += WorldTime.Dt)
            {
                WorldView.MoveFx(wave, Vector2.Lerp(from, to, t / fly));
                yield return null;
            }
            if (wave != null) Destroy(wave);
            WorldTime.Scale = 1f;

            // ③ 명중
            AudioManager.Sfx("sfx_arcane");
            _w.Fx("fx_arcane", E(-4, 9), 61, "play", false, Palette.Cyan, 32);
            _w.Flash(Color.white, 0.5f, 0.04f); // 번쩍은 첫 명중 한 번만
            bool bonus = a.Slot == 2; // 3번 칸(마무리) 보너스 "마력 폭발"
            if (!bonus) _w.Dim(0f, 0.15f);
            yield return HitEnemy(a.DamagePerHit, 110, 4, 200);
            if (!bonus && !_m.IsOver) StartCoroutine(SlowPulse(0.4f, 0.16f)); // 폭발 여운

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
            var foe = _m.Cur;
            var view = Enemy;
            bool weakBefore = foe.Weak > 0;
            _m.HitEnemy(dmg);
            _hitFoeAlive = foe.Alive;
            // 1→2→3칸으로 갈수록: 스톱 +15ms씩, 3칸은 흔들림 +1, 타격음이 반음씩 올라감(11-27 "3칸이 마무리처럼")
            int slot = Mathf.Clamp(_slotNow, 0, 2);
            stopMs += 15 * slot;
            if (slot == 2) shakeA += 1;
            AudioManager.Sfx("sfx_hit_enemy", 0.9f, 1f + 0.06f * slot);
            if (dmg >= 12) { stopMs += 20; shakeA += 1; }
            if (_m.IsOver) { stopMs = Mathf.Max(stopMs, 200); shakeA = Mathf.Max(shakeA, 4); shakeMs = Mathf.Max(shakeMs, 300); }
            else if (!foe.Alive) { stopMs = Mathf.Max(stopMs, 140); shakeA = Mathf.Max(shakeA, 3); }
            view.Play("hurt", next: foe.Alive ? "stance" : null);
            view.WhiteFlash(0.05f);
            if (IsStatue(view) && foe.Alive) _w.Fx("fx_rock_shatter", view.Feet + new Vector2(-14, 20), 62, "play", false, Palette.Stone, 24);
            _ui.Shake(shakeA, shakeMs, +1);
            yield return StopWait(stopMs);
            if (foe.Def.Statue)
            {
                _ui.Float(view.Feet, Tx("ch3_statue_bounce_short", "튕김"), FloatKind.Info);
                if (!_saidBounce) { _saidBounce = true; _ui.Banner(Tx("ch3_statue_bounce", "돌에 튕겼다!") + "  “" + Tx("ch3_statue_bounce_r", "돌이야. 안 베여.") + "”", '7', 1.0f); }
            }
            else _ui.Float(view.Feet, dmg.ToString(), FloatKind.EnemyDamage);
            if (!weakBefore && foe.Weak > 0 && foe.Alive) _ui.Float(view.Feet + new Vector2(0, 12), $"공격 -{foe.Weak}", FloatKind.Info); // 사슬 걸기
            if (!foe.Alive && !_m.IsOver) StartCoroutine(FoeDown(view));
        }

        bool _hitFoeAlive = true;
        // 문지기 석상 자리: 석상은 156에 박혀 있고 리에트는 50px 앞(긴 칼 반폭 55 안), 맞댈 때는 38px(내민 칼끝 반폭 41)
        const float StatueHomeX = 156f, StatueStand = 50f, StatueClashDist = 38f;
        bool _saidBounce, _saidTrialFail;

        /// <summary>
        /// 석상 시험 한 칸 넘김(07 11-4): 반격 대신 리에트의 칼끝이 석상 가슴에 닿고, 금이 하나 늘며(trial·trial_2·trial_3) 금빛 돌 조각이 튄다.
        /// 셋째면 여기서 끝나고 Victory → StatueBurst(금이 온몸으로 번져 펑).
        /// </summary>
        IEnumerator TrialPass()
        {
            int passed = _m.FinishClash();
            Signal(Phase.Counter);
            Hero.Play("counter");
            AudioManager.Sfx("sfx_counter");
            StartCoroutine(Hero.MoveTo(Enemy.X - 26, 0.15f, easeOut: false));
            yield return Ms(150);
            Enemy.Play(passed >= 3 ? "trial_3" : passed == 2 ? "trial_2" : "trial", next: _m.IsOver ? null : "stance");
            Enemy.WhiteFlash(0.06f);
            _w.Fx("fx_rock_shatter", E(-14, 20), 71, "gold", false, Palette.Gold, 24);
            AudioManager.SfxOr("sfx_trial_pass", "sfx_parry_success", 0.9f);
            _w.Flash(Color.white, 0.4f, 0.05f);
            _ui.Shake(5, 260, +1);
            yield return StopWait(_m.IsOver ? 240 : 200);
            _ui.Banner(StoryDb.Text("ch3_trial_pass", "시험 {n}/3 통과!", passed), 'B', 0.9f);
            yield return WaitAnimEnd(Hero);
            yield return Ms(300);
            if (_m.IsOver) yield break;
            _ui.Banner(Tx("ch3_trial_up", "결이 한층 무거워진다."), 'h', 0.9f);
            Hero.Loop("stance");
            yield return Hero.MoveTo(Hero.HomeX, 0.2f);
        }

        /// <summary>여러 마리 가운데 한 마리가 쓰러짐(마지막 한 마리는 Victory가 맡는다).</summary>
        IEnumerator FoeDown(FighterView v)
        {
            if (IsStatue(v)) { yield return StatueBurst(v); yield break; }
            if (IsBoss(v)) { yield return BossDown(v); yield break; }
            v.Play("death");
            AudioManager.SfxOr("sfx_foe_down", "sfx_ui_click", 0.8f); // 마지막이 아닌 적이 쓰러질 때(SOUND_LOG)
            yield return Ms(630);
            _w.Fx("fx_death", v.Feet + new Vector2(0, 12), 70, "play", false, Palette.Moss, 32);
            yield return Ms(60);
            _w.SetVisible(v, false);
        }

        bool IsStatue(FighterView v)
        {
            int i = System.Array.IndexOf(_w.Foes, v);
            return i >= 0 && i < _m.Foes.Count && _m.Foes[i].Def.Statue;
        }

        /// <summary>
        /// 문지기 석상 쓰러짐(사용자 11-28 "터져서 가루 이펙트가 펑"): 금이 번지고 빛이 새다가(burst 1~6) 7번째에 깨지는 순간
        /// fx_statue_burst(잿빛 구름·붉은 잎·금빛 알갱이)가 겹치고, 조각이 구름 속으로 흩어진 뒤 잔해와 잿빛 자국(mark)이 남는다.
        /// </summary>
        IEnumerator StatueBurst(FighterView v)
        {
            v.Play("burst");
            AudioManager.SfxOr("sfx_statue_crack", "sfx_foe_down", 0.8f);
            if (Hero.X > Hero.HomeX + 8f) // 바로 앞에서 친 리에트는 금이 번지는 동안 뒤로 물러나 터지는 걸 본다
            {
                Dust(H(4, 4), true);
                StartCoroutine(Hero.MoveTo(Mathf.Max(Hero.HomeX, Hero.X - 40f), 0.24f));
            }
            _ui.Shake(2, 500, +1);
            while (v.Anim.CurrentTag == "burst" && v.Anim.Frame < BurstBreakFrame - 1 && v.Anim.IsPlaying) yield return null;
            var at = v.Feet + new Vector2(0, 28);
            _w.Fx("fx_statue_burst", at, 72, "play", false, Palette.Stone, 40);
            _w.Flash(Color.white, 0.45f, 0.05f);
            AudioManager.SfxOr("sfx_statue_burst", "sfx_boss_down", 0.9f);
            _ui.Shake(5, 420, +1);
            yield return StopWait(120);
            yield return SlowTo(0.35f, 0.08f);
            yield return Ms(500);
            yield return SlowTo(1f, 0.25f);
            yield return Ms(450); // 가루(790ms)가 다 가라앉을 때까지
            _w.FxObject("fx_statue_burst", at, 4, "mark", loop: true); // 남는 잿빛 자국(잔해 아래, 장면 끝까지)
        }
        const int BurstBreakFrame = 7; // ART_LOG 3장 보스: burst 7번째 = 깨지는 순간

        bool IsBoss(FighterView v)
        {
            int i = System.Array.IndexOf(_w.Foes, v);
            return i >= 0 && i < _m.Foes.Count && _m.Foes[i].Def.Habit == EnemyHabit.Boss;
        }

        /// <summary>
        /// 우두머리 쓰러짐(사용자 11-27 "보스 쓰러짐 효과"): 월드가 느려지고(0.3) 화면이 흔들리며, 쓰러지는 몸 위로 fx_death가
        /// 시간차를 두고 두 번(위쪽 작은 것 → 발치 큰 것) 터진 뒤 원래 빠르기로.
        /// </summary>
        IEnumerator BossDown(FighterView v)
        {
            ClearBossFx();
            v.Play("death");
            AudioManager.SfxOr("sfx_boss_down", "sfx_foe_down", 0.9f);
            _ui.Shake(4, 420, +1);
            yield return SlowTo(0.3f, 0.12f);
            yield return Ms(260);
            _w.Fx("fx_death", v.Feet + new Vector2(-6, 30), 70, "play", false, Palette.Moss, 32);
            yield return Ms(220);
            _w.Fx("fx_death", v.Feet + new Vector2(8, 10), 71, "play", true, Palette.Moss, 32);
            _ui.Shake(3, 300, +1);
            yield return Ms(400);
            yield return SlowTo(1f, 0.25f);
            yield return Ms(350); // 느린 동안 덜 끝난 death 동작이 마저 끝나도록
            _w.SetVisible(v, false);
            yield return Ms(200);
        }

        // ───────────────────────── 1-5 ~ 1-11 적 공격 · 패링 경합 · 반격 ─────────────────────────

        /// <summary>살아 있는 적이 앞에서부터 한 번씩 공격한다.</summary>
        IEnumerator EnemyTurn()
        {
            Signal(Phase.EnemyAttack);
            yield return Tips("enemy");
            while (!_m.IsOver && _m.NextAttacker >= 0)
            {
                _cur = View(_m.NextAttacker);
                if (_m.Foes[_m.NextAttacker].Def.Ranged) yield return RangedTurn();
                else yield return EnemyTurnOne();
                if (!_m.IsOver && _m.NextAttacker >= 0) yield return Ms(180);
            }
            if (!_m.IsOver) yield return FoeStillMoves(); // 감기 · 톱니 걸림 · 가만히
        }

        // ───────────────────────── 2장: 보스 행동 · 졸개 · 돌 튕겨내기 (FX_LOG 1-18b·1-18c, UI_SPEC 15-3) ─────────────────────────

        GameObject _windFx, _jamFx;
        bool _sayDeflect;

        static string Tx(string id, string fallback) => StoryDb.Text(id, fallback);

        /// <summary>보스 턱 톱니 자리 J(태그마다 다름, FX_LOG 1-18c 실측).</summary>
        Vector2 Jaw(FighterView v, string tag) => v.Feet + (tag == "wind" ? new Vector2(-16, 31) : tag == "jammed" ? new Vector2(-12, 29) : tag == "call" ? new Vector2(-8, 36) : new Vector2(-16, 36));

        void ClearBossFx()
        {
            if (_windFx != null) Destroy(_windFx);
            if (_jamFx != null) Destroy(_jamFx);
            _windFx = _jamFx = null;
        }

        /// <summary>Plan 시작: 체력 반 보스의 울음 → 투석 둘이 걸어 들어옴(06 15절 안 B).</summary>
        IEnumerator FoeArrivals()
        {
            if (_jamFx != null) { Destroy(_jamFx); _jamFx = null; }
            for (int i = 0; i < _m.Foes.Count; i++)
            {
                var f = _m.Foes[i];
                if (!f.Alive || f.Move != FoeMove.Howl) continue;
                var v = View(i);
                _ui.Banner(Tx("ch2_boss_call", "녹슨 이빨이 톱니를 갈며 운다!"), 'm', 1.0f);
                v.Play("call", next: "stance");
                _w.Fx("fx_boss_bite", Jaw(v, "call"), 70, "intro", false, Palette.Gold, 48);
                AudioManager.SfxOr("sfx_boss_roar", "sfx_enemy_attack", 0.9f); // 울부짖어 졸개를 부름
                _ui.Shake(3, 250);
                yield return Ms(900);
            }
            if (_m.Joined.Count == 0) yield break;
            int n = _m.Foes.Count;
            foreach (int j in _m.Joined) _w.AddFoe(j, _m.Foes);
            for (int i = 0; i < n; i++)
            {
                var v = View(i);
                if (_m.Joined.Contains(i)) { v.Loop("walk_in"); StartCoroutine(v.MoveTo(v.HomeX, 1.1f)); }
                else if (_m.Foes[i].Alive) StartCoroutine(v.MoveTo(v.HomeX, 0.4f));
            }
            _ui.Banner(Tx("ch2_boss_call_join", "투석 고블린이 달려왔다!"), 'h', 1.0f);
            yield return Ms(1150);
            foreach (int j in _m.Joined) { var v = View(j); Dust(v.Feet + new Vector2(6, 4), true); v.Play("ready", next: "stance"); }
            _ui.SyncFoes();
            yield return Ms(300);
        }

        /// <summary>적 차례 끝: 치지 않는 적의 행동(감기 예고 · 톱니 걸림).</summary>
        IEnumerator FoeStillMoves()
        {
            for (int i = 0; i < _m.Foes.Count; i++)
            {
                var f = _m.Foes[i];
                if (!f.Alive) continue;
                var v = View(i);
                if (f.Move == FoeMove.Wind)
                {
                    _ui.Banner(Tx("ch2_boss_wind", "녹슨 이빨이 턱 톱니를 감는다!"), 'm', 1.0f);
                    v.Loop("wind");
                    if (_windFx != null) Destroy(_windFx);
                    _windFx = _w.FxObject("fx_boss_wind", Jaw(v, "wind"), 69, "loop", loop: true, phColor: Palette.Gold, phSize: 24);
                    _w.Fx("fx_boss_wind", Jaw(v, "wind"), 70, "start", false, Palette.Gold, 24);
                    AudioManager.SfxOr("sfx_boss_wind", "sfx_card_place", 0.8f);
                    _ui.Shake(1, 200);
                    yield return Ms(900);
                }
                else if (f.Move == FoeMove.Idle && f.Def.Habit == EnemyHabit.Trial)
                {
                    _ui.Banner(Tx("ch3_statue_wait", "석상은 검을 맞댄 채 기다린다."), '7', 0.9f);
                    yield return Ms(700);
                }
                else if (f.Move == FoeMove.Idle && f.Def.Habit == EnemyHabit.IdleFirst)
                {
                    _ui.Banner(Tx("ch2_stander_idle", "서 있는 놈은 꿈쩍도 하지 않는다."), '7', 0.9f); // 첫 턴: 치지 않음
                    yield return Ms(700);
                }
                else if (f.Move == FoeMove.Jammed)
                {
                    _ui.Banner(Tx("ch2_boss_jam_turn", "톱니가 걸려 움직이지 못한다!"), 'B', 0.9f);
                    v.Loop("jammed");
                    if (_jamFx != null) Destroy(_jamFx);
                    _jamFx = _w.FxObject("fx_boss_jam", Jaw(v, "jammed"), 70, "loop", loop: true, phColor: Palette.Gold, phSize: 24);
                    yield return Ms(800);
                }
            }
        }

        /// <summary>
        /// 투석 고블린의 차례(FX_LOG 1-18·1-18b): 제자리에서 던짐. 노린 칸에 패링이 있으면 같은 칸으로 날아오는 돌을 묶어 튕겨내기 경합 한 번 —
        /// 돌이 비행 60%에 오면 월드만 느려지고(0.05) 경합이 열린다. 돌마다 성공하면 던진 놈에게 되돌아가고, 실패한 돌만 맞는다.
        /// </summary>
        IEnumerator RangedTurn()
        {
            _ui.Banner(Tx("ch2_battle_banner_sling", "돌이 날아온다!"), 'm', 0.5f);
            var r = _m.EnemyAttack();
            int n = r.Stones.Count > 0 ? r.Stones.Count : 1;
            var thrower = new int[n];
            for (int k = 0; k < n; k++) thrower[k] = r.Stones.Count > 0 ? r.Stones[k].Foe : r.Foe;
            foreach (int t in thrower) View(t).Play("attack", next: "stance");
            AudioManager.SfxOr("sfx_sling_throw", "sfx_enemy_attack", 0.8f);
            yield return Ms(280);
            _ui.RevealTarget(r.Slot, true);

            var stones = new GameObject[n];
            var from = new Vector2[n]; var to = new Vector2[n]; var dur = new float[n]; var u = new float[n];
            for (int k = 0; k < n; k++)
            {
                from[k] = View(thrower[k]).Feet + new Vector2(-25, 13);
                to[k] = !r.Parried ? H(2, 14) : k == 0 ? H(16, 15) : H(17, 9);
                dur[k] = 0.3f + 0.12f * k;
                stones[k] = _w.FxObject("fx_sling_stone", from[k], 72, "fly", loop: true, phColor: Palette.Stone, phSize: 8);
            }
            void Place(int k)
            {
                if (stones[k] == null) return;
                float t = Mathf.Clamp01(u[k]);
                float top = Mathf.Max(from[k].y, to[k].y) + 16f;
                // 포물선: x 등속, 최고점 = 두 끝 중 높은 쪽 +16
                float y = Mathf.Lerp(from[k].y, to[k].y, t) + (top - Mathf.Max(from[k].y, to[k].y)) * 4f * t * (1f - t) + Mathf.Abs(from[k].y - to[k].y) * 0f;
                WorldView.MoveFx(stones[k], new Vector2(Mathf.Round(Mathf.Lerp(from[k].x, to[k].x, t)), Mathf.Round(y)));
            }

            if (!r.Parried)
            {
                while (u[0] < 1f) { u[0] += WorldTime.Dt / dur[0]; Place(0); yield return null; }
                Destroy(stones[0]);
                _w.Fx("fx_sling_stone", r.Blocked > 0 ? H(14, 15) : H(2, 14), 72, "hit", false, Palette.Stone, 12);
                yield return HeroHurt(r);
                yield return Ms(200);
                _ui.RevealTarget(r.Slot, false);
                yield break;
            }

            // ── 튕겨내기 경합 ──
            Signal(Phase.ParryClash);
            var cap = new float[n];
            for (int k = 0; k < n; k++) cap[k] = k == 0 ? 0.95f : 0.55f;
            while (u[0] < 0.6f)
            {
                for (int k = 0; k < n; k++) { u[k] = Mathf.Min(cap[k], u[k] + WorldTime.Dt / dur[k]); Place(k); }
                yield return null;
            }
            string deflect = n > 1 ? "deflect_2" : "deflect";
            StartCoroutine(SlowTo(0.05f, 0.15f));
            _w.Dim(0.3f, 0.15f);
            _ui.SlowBands(true);
            _inClash = true;
            AudioManager.SfxOr("sfx_slow_in", "sfx_parry", 0.6f);
            Hero.ShowFrame(deflect, 2, hold: true);
            _ui.Portrait("focus");

            var c = _m.Clash;
            _ui._clashGroupEnd = j => { int g = c.GroupOf(j); return g + 1 < c.GroupCount ? c.GroupStart[g + 1] : c.Keys.Length; };
            yield return Tips("clash");
            _ui.ShowClash(c, thrower);
            float wait = 0.12f + 0.03f * c.Keys.Length;
            for (float t = 0f; t < wait; t += Time.unscaledDeltaTime)
            {
                for (int k = 0; k < n; k++) { u[k] = Mathf.Min(cap[k], u[k] + WorldTime.Dt / dur[k]); Place(k); }
                yield return null;
            }
            while (c.State == ClashState.Running)
            {
                char? key = ClashInputOverride != null ? ClashInputOverride(c) : ReadWasd();
                if (key.HasValue)
                {
                    int idx = c.Index;
                    bool ok = c.Press(key.Value);
                    _ui.ClashKeyResult(idx, ok);
                    if (ok) { AudioManager.Sfx("sfx_clash_key_" + Mathf.Clamp(idx % Stats.StoneKeys + 1, 1, 6)); _w.Fx("fx_clash_spark", H(14, 16), 70, "play", false, Palette.Gold, 12); }
                    else AudioManager.SfxOr("sfx_key_miss", "sfx_clash_fail", 0.6f);
                }
                int before = c.Index;
                c.Tick(Time.unscaledDeltaTime); // 경합 타이머는 실제 시간
                if (c.State != ClashState.Running && !key.HasValue && before < c.Keys.Length) _ui.ClashTimeout(before);
                for (int k = 0; k < n; k++) { u[k] = Mathf.Min(cap[k], u[k] + WorldTime.Dt / dur[k]); Place(k); }
                _ui.UpdateClash(c);
                yield return null;
            }
            _ui.UpdateClash(c);
            _m.FinishClash();
            StartCoroutine(SlowTo(1f, 0.08f));
            _w.Dim(0f, 0.15f);
            _ui.SlowBands(false);
            _inClash = false;
            _ui.HideClashAfter(0.5f);

            int okN = 0;
            for (int k = 0; k < n; k++)
            {
                var s = r.Stones[k];
                // 접점까지(80ms) — 결과 시각이 늘 같게
                float u0 = u[k];
                for (float t = 0f; t < 0.08f; t += Time.deltaTime) { u[k] = Mathf.Lerp(u0, 1f, t / 0.08f); Place(k); yield return null; }
                u[k] = 1f; Place(k);
                if (s.Ok)
                {
                    okN++;
                    Hero.ShowFrame(deflect, k == 0 ? 3 : 5, hold: false);
                    _w.Fx("fx_deflect", to[k], 73, "play", false, Palette.Cyan, 16);
                    AudioManager.SfxOr("sfx_deflect", "sfx_parry_success", 0.9f);
                    _ui.Shake(2, 100, +1);
                    Stop(60);
                    StartCoroutine(StoneReturn(stones[k], to[k], s));
                    stones[k] = null;
                    yield return Ms(180);
                }
                else
                {
                    var go = stones[k]; stones[k] = null;
                    for (float t = 0f; t < 0.12f && go != null; t += Time.deltaTime) { WorldView.MoveFx(go, Vector2.Lerp(to[k], H(2, 14 - 4 * k), t / 0.12f)); yield return null; }
                    if (go != null) Destroy(go);
                    _w.Fx("fx_sling_stone", H(2, 14 - 4 * k), 72, "hit", false, Palette.Stone, 12);
                    Hero.Play("hurt", next: _m.IsOver ? null : "stance");
                    Hero.Flash(new Color(1f, 0.7f, 0.7f), 0.04f);
                    AudioManager.Sfx("sfx_hit_player");
                    _ui.Portrait("hurt");
                    _ui.Shake(2 + k, 120 + 20 * k, -1);
                    yield return StopWait(70);
                    if (s.Blocked > 0) _ui.Float(Hero.Feet, $"막음 {s.Blocked}", FloatKind.Blocked);
                    if (s.Taken > 0) _ui.Float(Hero.Feet, "-" + s.Taken, FloatKind.HeroDamage);
                    yield return Ms(120);
                }
            }
            if (okN > 0)
            {
                string line = n == 1 ? Tx("ch2_sling_deflect", "돌을 튕겨 냈다!")
                            : okN == n ? Tx("ch2_sling_deflect_many", "돌 {n}개를 다 튕겨 냈다!").Replace("{n}", n.ToString())
                            : Tx("ch2_sling_deflect_some", "돌 {n}개 중 {m}개를 튕겼다!").Replace("{n}", n.ToString()).Replace("{m}", okN.ToString());
                _ui.Banner(line, 'B', 0.8f);
                if (!_sayDeflect) { _sayDeflect = true; _ui.Portrait("smile"); }
            }
            yield return Ms(520);
            if (!_m.IsOver)
            {
                Hero.Loop("stance");
                _ui.Portrait("neutral");
            }
            _ui.RevealTarget(r.Slot, false);
            _ui._clashGroupEnd = null;
        }

        /// <summary>튕겨낸 돌이 던진 놈에게 직선으로 돌아가 맞는다(160ms) → 부서짐(flipX) + 반사 숫자.</summary>
        IEnumerator StoneReturn(GameObject fly, Vector2 at, StoneHit s)
        {
            if (fly != null) Destroy(fly);
            var v = View(s.Foe);
            var go = _w.FxObject("fx_sling_stone", at, 72, "return", loop: true, phColor: Palette.Stone, phSize: 8);
            Vector2 end = v.Feet + new Vector2(-4, 12);
            for (float t = 0f; t < 0.16f; t += WorldTime.Dt) { WorldView.MoveFx(go, Vector2.Lerp(at, end, t / 0.16f)); yield return null; }
            Destroy(go);
            _w.Fx("fx_sling_stone", end, 72, "hit", true, Palette.Stone, 12);
            AudioManager.Sfx("sfx_hit_enemy", 0.8f);
            bool alive = _m.Foes[s.Foe].Alive;
            v.Play("hurt", next: alive ? "stance" : null);
            v.Flash(new Color(1f, 0.75f, 0.75f), 0.04f);
            _ui.Shake(2, 120, +1);
            yield return Ms(70);
            if (s.Reflected > 0) _ui.Float(v.Feet, s.Reflected.ToString(), FloatKind.Counter);
            if (!alive)
            {
                if (_m.IsOver) _cur = v; // 마지막 적이면 Victory가 쓰러뜨림
                else StartCoroutine(FoeDown(v));
            }
        }

        /// <summary>월드 시간 배율을 실제 시간 dur 동안 옮김(들어갈 때 ease-out, 나올 때 ease-in).</summary>
        /// <summary>잠깐 슬로우: 40ms에 target까지 내려가 hold초 머문 뒤 200ms에 돌아온다(실제 시간).</summary>
        IEnumerator SlowPulse(float target, float hold)
        {
            yield return SlowTo(target, 0.04f);
            yield return new WaitForSecondsRealtime(hold);
            yield return SlowTo(1f, 0.2f);
        }

        IEnumerator SlowTo(float target, float dur)
        {
            float a = WorldTime.Scale;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                k = target < a ? 1f - (1f - k) * (1f - k) : k * k;
                WorldTime.Scale = Mathf.Lerp(a, target, k);
                yield return null;
            }
            WorldTime.Scale = target;
        }

        IEnumerator EnemyTurnOne()
        {
            var actor = _m.Foes[_m.NextAttacker];
            bool boss = actor.Def.Habit == EnemyHabit.Boss, bite = actor.Move == FoeMove.Bite, statue = actor.Def.Statue;
            _ui.Banner(bite ? Tx("ch2_boss_bite", "톱니 턱이 1칸을 문다!") : _m.Foes.Count > 1 ? $"{BattleUi.EnemyName(actor.Def)}의 공격" : "적의 공격", 'm', bite ? 0.8f : 0.5f);
            if (bite && _windFx != null) { Destroy(_windFx); _windFx = null; } // 예고 끔
            if (!statue) // 석상은 제자리에서 긴 칼로 친다
            {
                Dust(E(6, 4), true);
                yield return Enemy.MoveTo(Hero.X + (bite ? 34 : 28), 0.15f);
            }
            var r = _m.EnemyAttack();
            Enemy.Play(bite ? "attack_big" : "attack");
            if (bite) yield return Ms(Mathf.Max(0f, Enemy.TimeToFrame("attack_big", 7) * 1000f - 210f));
            if (statue) yield return Ms(Mathf.Max(0f, Enemy.TimeToFrame("attack", 6) * 1000f - 210f));
            AudioManager.Sfx("sfx_enemy_attack");
            yield return Ms(210);
            if (r.Parried) Hero.Play("parry", next: "clash");
            yield return Ms(70);
            _ui.RevealTarget(r.Slot, true);

            if (!r.Parried)
            {
                if (boss) { _w.Fx(bite ? "fx_boss_chomp" : "fx_boss_bite", bite ? H(10, 21) : H(16, 14), 63, "play", false, Palette.Red, 32); _ui.Shake(bite ? 5 : 4, bite ? 260 : 200, -1); AudioManager.SfxOr("sfx_boss_bite", "sfx_hit_player", 0.9f); }
                if (statue) { _w.Fx("fx_statue_slam", H(6, 24), 63, "play", false, Palette.Stone, 32); _ui.Shake(4, 220, -1); AudioManager.SfxOr("sfx_statue_slam", "sfx_hit_player", 0.9f); }
                yield return HeroHurt(r);
                yield return EnemyReturn();
                _ui.RevealTarget(r.Slot, false);
                yield break;
            }

            // 1-6 Parry
            Signal(Phase.ParryClash);
            AudioManager.Sfx("sfx_parry");
            _inClash = true;
            if (statue) _w.Fx("fx_statue_clash", H(14, 16), 70, "play", false, Palette.Gold, 24);
            else _w.Fx("fx_clash_spark", H(12, 12), 70, "play_3", false, Palette.White, 24);
            _w.Flash(Color.white, 0.35f, 0.05f);
            Hero.WhiteFlash(0.05f); Enemy.WhiteFlash(0.05f);
            _ui.Shake(2, 120);
            _ui.Portrait("focus");
            yield return StopWait(150);
            Dust(H(-6, 4), false);
            if (statue) yield return Hero.MoveTo(Enemy.X - StatueClashDist, 0.15f); // 석상은 그대로, 리에트만 맞댈 거리로
            else
            {
                Dust(E(6, 4), true);
                StartCoroutine(Enemy.MoveTo(Layout.ClashEnemyX, 0.15f));
                yield return Hero.MoveTo(Layout.ClashHeroX, 0.15f);
            }
            Hero.Loop("clash"); Enemy.Loop("clash");

            var c = _m.Clash;
            _clashN = c.Keys.Length;
            _bossClash = boss;
            yield return Tips("clash"); // 타이머는 ShowClash 뒤에 돈다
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
                c.Tick(Time.unscaledDeltaTime); // 경합 타이머는 실제 시간(빨리 감기·슬로우와 무관)
                if (c.State == ClashState.Failed && !key.HasValue) _ui.ClashTimeout(before);
                _ui.UpdateClash(c);
                yield return null;
            }
            _ui.UpdateClash(c);
            _inClash = false;
            bool perfect = c.Perfect;

            if (c.State == ClashState.Success)
            {
                // 1-8 경합 성공: 마지막 키 = 가장 큰 순간(스톱 200, 완벽이면 240 + 화면 번쩍), 그다음 잠깐 슬로우로 밀려나는 적을 보여 준다
                AudioManager.Sfx("sfx_clash_key_" + Mathf.Clamp(c.Keys.Length, 1, 6));
                AudioManager.Sfx("sfx_parry_success");
                _w.Fx("fx_clash_spark", H(12, 17), 70, "play_3", false, Palette.White, 28);
                _w.Fx("fx_parry_flash", H(12, 17), 71, "play", false, Palette.Cyan, 32);
                Enemy.WhiteFlash(0.06f);
                if (perfect)
                {
                    _w.Flash(Color.white, 0.55f, 0.06f);
                    _ui.Banner(Tx("battle_perfect", "완벽한 패링!"), 'B', 0.7f);
                    AudioManager.Sfx("sfx_parry_success", 0.8f, 1.25f);
                }
                _ui.Shake(perfect ? 5 : 4, perfect ? 260 : 200);
                _ui.HideClashAfter(0.4f); // H2: 결과를 읽을 시간
                yield return StopWait(perfect ? 240 : 200);
                StartCoroutine(SlowPulse(0.3f, 0.22f));
                Hero.OffsetX = Enemy.OffsetX = 0;
                Hero.SetX(Hero.X); Enemy.SetX(Enemy.X);
                if (statue) yield return Ms(120);
                else
                {
                    Enemy.Play("stagger");
                    Dust(E(6, 4), true);
                    StartCoroutine(Enemy.MoveTo(Enemy.X + 10, 0.16f));
                    yield return Ms(240);
                }
                _ui.RevealTarget(r.Slot, false);

                if (r.Bite)
                {
                    // 톱니 걸림(06 15절 안 A): 다음 턴 멈춤
                    _w.Fx("fx_boss_jam", Jaw(Enemy, "jammed"), 71, "play", false, Palette.Gold, 24);
                    _ui.Banner(Tx("ch2_boss_jam", "톱니가 걸려 멈췄다!"), 'B', 0.7f);
                    _ui.Shake(5, 240);
                    yield return Ms(500);
                }
                if (statue) { yield return TrialPass(); if (!_m.IsOver) _ui.Portrait("neutral"); yield break; }
                // 1-11 Counter
                int dmg = _m.FinishClash();
                Signal(Phase.Counter);
                _ui.Banner(perfect ? Tx("battle_perfect_counter", "완벽 반격!") : "반격!", 'B', 0.4f);
                Hero.Play("counter");
                AudioManager.Sfx("sfx_counter");
                StartCoroutine(Hero.MoveTo(Enemy.X - 22, 0.15f, easeOut: false));
                yield return Ms(50);
                Dust(H(-6, 4), false);
                yield return Ms(100);
                _w.Fx("fx_counter", H(14, 15), 70, "play", false, Palette.Cyan, 32);
                _w.Fx("fx_hit_spark", E(-4, 18), 71, "play", false, Palette.Gold, 12);
                AudioManager.Sfx("sfx_hit_enemy");
                bool down = !_m.Cur.Alive; // 반격에 쓰러짐(다른 적이 남았으면 싸움은 이어진다)
                Enemy.Play("hurt", next: down ? null : "stance");
                Enemy.WhiteFlash(0.06f);
                bool fatal = _m.IsOver;
                if (fatal || perfect) _w.Flash(Color.white, 0.4f, 0.05f);
                _ui.Shake(5, fatal ? 300 : 240, +1);
                yield return StopWait(fatal ? 220 : perfect ? 180 : 150);
                _ui.Float(Enemy.Feet, dmg.ToString(), FloatKind.Counter);
                yield return WaitAnimEnd(Hero);
                yield return Ms(200);
                if (!_m.IsOver)
                {
                    Hero.Loop("stance");
                    if (down) { StartCoroutine(FoeDown(Enemy)); yield return Hero.MoveTo(Hero.HomeX, 0.2f); }
                    else
                    {
                        Enemy.Loop("stance");
                        StartCoroutine(Hero.MoveTo(Hero.HomeX, 0.2f));
                        yield return Enemy.MoveTo(Enemy.HomeX, 0.2f);
                    }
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
                Enemy.Play(r.Bite ? "attack_big" : "attack");
                if (statue)
                {
                    yield return Ms(Mathf.Max(0f, Enemy.TimeToFrame("attack", 6) * 1000f));
                    _w.Fx("fx_statue_slam", H(6, 24), 63, "play", false, Palette.Stone, 32); _ui.Shake(4, 220, -1); AudioManager.SfxOr("sfx_statue_slam", "sfx_hit_player", 0.9f);
                    if (!_saidTrialFail) { _saidTrialFail = true; _ui.Banner("“" + Tx("ch3_trial_fail_r", "무거워.") + "”", '7', 0.8f); }
                }
                if (boss) { _w.Fx(r.Bite ? "fx_boss_chomp" : "fx_boss_bite", r.Bite ? H(10, 21) : H(16, 14), 63, "play", false, Palette.Red, 32); _ui.Shake(r.Bite ? 5 : 4, r.Bite ? 260 : 200, -1); AudioManager.SfxOr("sfx_boss_bite", "sfx_hit_player", 0.9f); }
                yield return HeroHurt(_m.LastEnemyAttack);
                if (!_m.IsOver)
                {
                    Hero.Loop("stance");
                    StartCoroutine(Hero.MoveTo(Hero.HomeX, 0.16f));
                    if (statue) yield return Tips("trial_fail"); // 넘은 시험은 줄지 않는다(07 tut_statue_4)
                }
                yield return EnemyReturn();
                _ui.RevealTarget(r.Slot, false);
            }
            if (!_m.IsOver) _ui.Portrait("neutral");
        }

        /// <summary>1-7 경합 키 k번째 성공(마지막 키 제외): 단계·스톱·흔들림이 점점 커지고 칼 맞댄 지점이 적 쪽으로 1px씩.</summary>
        int _clashN = 4;
        bool _bossClash;

        void ClashBeat(int k)
        {
            // FX_LOG 1-18: lv = min(3, 1 + ⌊3(k−1)/(N−1)⌋) — 4키 1·2·3, 5키 1·1·2·3, 6키 1·1·2·2·3
            int lv = Mathf.Min(3, 1 + 3 * (k - 1) / Mathf.Max(1, _clashN - 1));
            AudioManager.Sfx("sfx_clash_key_" + Mathf.Clamp(k, 1, 6));
            Hero.Play("clash_push", next: "clash");
            Enemy.Play("clash_push", next: "clash");
            _push++;
            Hero.OffsetX = _push;
            Enemy.OffsetX = _push;
            Hero.SetX(Hero.X); Enemy.SetX(Enemy.X);
            Vector2[] jitter = { new Vector2(-1, 1), new Vector2(1, 0), new Vector2(0, -1), new Vector2(-1, 0), new Vector2(1, 1) };
            _w.Fx("fx_clash_spark", H(12, 17) + jitter[(k - 1) % jitter.Length], 70, lv == 1 ? "play" : "play_" + lv, false, Palette.Gold, 12 + 4 * lv);
            _ui.Shake(lv + (_bossClash ? 1 : 0), 60 + 10 * k);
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
                Hero.WhiteFlash(0.04f);
                Hero.Flash(new Color(1f, 0.6f, 0.6f), 0.12f);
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
            yield return Ms(90);
            Enemy.Loop("stance");
            Dust(E(-6, 4), false);
            yield return Enemy.MoveTo(Enemy.HomeX, 0.16f);
        }

        // ───────────────────────── 1-12·1-13 승패 ─────────────────────────

        IEnumerator Victory()
        {
            Signal(Phase.Victory);
            if (IsStatue(Enemy)) yield return StatueBurst(Enemy);
            else if (IsBoss(Enemy)) yield return BossDown(Enemy);
            else
            {
                Enemy.Play("death");
                yield return Ms(630);
                _w.Fx("fx_death", E(0, 12), 70, "play", false, Palette.Moss, 32);
                yield return Ms(60);
                _w.SetVisible(Enemy, false);
            }
            yield return Ms(450);
            Hero.Play("victory", next: "idle");
            _ui.Portrait("smile");
            AudioManager.Sfx("sfx_victory");
            yield return Ms(600);
            _fast = false;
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
            _fast = false;
            _ui.ShowResult(false);
        }
    }
}
