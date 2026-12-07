using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 탑 층 필드(Docs/GDD_TOWER.md, 사용자 2026-11-29): 우클릭 자유 이동 대신 **정해진 갈래 칸을 골라** 그쪽 길로 걷는다.
    /// 칸 = 적(이기면 아티팩트 셋 중 하나) · NPC 만남 · 글 이벤트 · 보스 · 계단(다음 층 / 귀환석).
    /// 쓰러지면 귀환석이 마을 탑 입구로(GameRoot) — 기록 창.
    /// </summary>
    public sealed partial class IsoField
    {
        bool _tower;
        TowerPanel _towerUi;
        LootPanel _loot;
        RectTransform _artStrip;
        TextMeshProUGUI _artTip;
        readonly Dictionary<string, MapObject> _nodes = new Dictionary<string, MapObject>();
        readonly List<string> _nodeOrder = new List<string>();
        readonly Dictionary<string, (RectTransform rt, Image bg, TextMeshProUGUI t)> _badges = new Dictionary<string, (RectTransform, Image, TextMeshProUGUI)>();
        readonly Dictionary<string, SpriteRenderer> _nodeArt = new Dictionary<string, SpriteRenderer>();
        TextMeshProUGUI _floorLabel;
        string _fightNode;

        /// <summary>귀환한 뒤 마을에서 띄울 기록 창(제목 · 줄들). 판이 끝날 때 채우고 다음 필드가 띄운다.</summary>
        public static (string title, string[] lines)? PendingRecord;

        TowerRun Run => State.Run;

        // ───────────── 만들기 ─────────────

        void TowerBuild()
        {
            _towerUi = TowerPanel.Create(_marks.parent as RectTransform);
            _loot = LootPanel.Create(_marks.parent as RectTransform);
            if (PendingRecord is var rec && rec != null && !Tower.IsTowerMap(MapName)) { PendingRecord = null; StartCoroutine(ShowRecordSoon(rec.Value)); }
            else if (PendingReturn != null && !Tower.IsTowerMap(MapName)) { string why = PendingReturn; PendingReturn = null; AfterReturnStory(why); }
            if (DebugAutomation.Arg("-cdStash") is string st && State.Stash.Count == 0) State.Stash.AddRange(st.Split(',')); // 캡처용 보관함
            if (!Tower.IsTowerMap(MapName)) return;
            if (Run == null) { Tower.Begin(State, System.Environment.TickCount); State.Run.Layout = MapName; }
            _tower = true;
            _nodes.Clear(); _nodeOrder.Clear();
            if (_rawObjects != null)
                foreach (var o in _rawObjects) if (o.kind == "node") { _nodes[o.id] = o; _nodeOrder.Add(o.id); }
            Tower.AssignKinds(Run, _nodeOrder);
            TowerStory.Inject(State, Run);   // 맡은 곁가지 → 이 층의 글 이벤트 하나(대본 08 9절)
            FirstFightGoblin();              // 전투 안내 전 1층 싸움 = 이끼 고블린
            TowerStory2.Inject(State, Run);  // 2부 곁가지 · 벽화 귀퉁이 · 미렐 동행 중 만남(대본 09 11절)
            if (DebugAutomation.Arg("-cdArtifacts") is string arts && Run.Artifacts.Count == 0) Run.Artifacts.AddRange(arts.Split(',')); // 캡처용
            if (DebugAutomation.Arg("-cdRunCards") is string rcs && Run.Cards.Count == 0) Run.Cards.AddRange(rcs.Split(',')); // 캡처용: 이 판 카드
            if (DebugAutomation.Arg("-cdPending") is string pend && Run.Pending.Count == 0 && Run.Bag.Items.Count == 0) Run.Pending.AddRange(pend.Split(',')); // 캡처용 주운 것
            if (_nodes.TryGetValue(Run.At, out var at)) _pos = new Vector2(at.x, at.y);
            Tower.Visit(Run, Run.At);
            foreach (var id in _nodeOrder) { BuildNodeArt(id); BuildBadge(id); }
            Ui.Image(_marks, "FloorPlate", Placeholder.White(), (Color)Palette.A('0', 0.85f)).rectTransform.Place(350, 6, 200, 22);
            _floorLabel = Ui.Text(_marks, "Floor", "", Ui.Big, Palette.K('h'), TextAlignmentOptions.Midline).WithShadow();
            _floorLabel.rectTransform.Place(340, 8, 220, 18);
            var artBtn = Ui.Button(_marks, "ArtBtn", "아티팩트 (A)", ToggleArtifacts);
            artBtn.GetComponent<RectTransform>().Place(566, 6, 104, 22);
            var bagBtn = Ui.Button(_marks, "BagBtn", "가방 (B)", () => OpenBag());
            bagBtn.GetComponent<RectTransform>().Place(676, 6, 84, 22);
            _artStrip = Ui.Rect("ArtStrip", _marks).Place(0, 0, Layout.UiW, Layout.UiH);
            _artTip = Ui.Text(_marks, "ArtTip", "", Ui.Small, Palette.K('7'), TextAlignmentOptions.MidlineRight).WithShadow();
            _artTip.rectTransform.Place(Layout.UiW - 612, ArtStripY - 18, 600, 14);
            _towerUi.Hovered = id => PreviewPath(id ?? _towerUi.SelectedId, _towerUi.SelectedId != null && (id == null || id == _towerUi.SelectedId));
            _towerUi.Selected = id => PreviewPath(id, id != null);
            _towerUi.Confirmed = id => { PreviewPath(id, true); StartCoroutine(GoTo(id)); };
            RefreshFloorLabel();
            string area = TowerStory2.AreaId(Run.Floor) is string aid ? StoryDb.Text(aid, TowerStory2.AreaFallback(Run.Floor)) + " · " : ""; // 2부 층 이름(09 12절)
            Toast(area + $"탑 {Run.Floor}층" + (Tower.IsBossFloor(Run.Floor) ? " · 우두머리" : ""), BannerKind.Area);
            if (_tw2EnterNote != null) { Toast(_tw2EnterNote, BannerKind.Item); _tw2EnterNote = null; }
            if (TowerStory2.Escort(State)) SpawnMirelNear(); // 미렐 동행(⚑4 A, 말로만)
            StartCoroutine(ArriveStory());
        }

        IEnumerator ShowRecordSoon((string title, string[] lines) rec)
        {
            yield return new WaitForSeconds(0.6f);
            string why = PendingReturn; PendingReturn = null;
            _towerUi.Record(rec.title, rec.lines, () => { GameRoot.Instance.Save(); AfterReturnStory(why); }); // 탑 출근판: 강제 귀환 · 처음 쓰러짐 · 처음 귀환
            if (DebugAutomation.Flag("-cdTowerAuto")) { yield return new WaitForSeconds(2.5f); _towerUi.Close(); AfterReturnStory(why); }
        }

        void RefreshFloorLabel()
        {
            if (_floorLabel == null || Run == null) return;
            _floorLabel.text = $"탑 {Run.Floor}층 · 가방 {Run.Bag.Value + Run.Safe.Value}닢" + (Run.Cards.Count > 0 ? $" · 카드 +{Run.Cards.Count}" : "");
            RefreshArtStrip();
        }

        /// <summary>위 가운데 아티팩트 아이콘 줄(올리면 이름·효과).</summary>
        /// <summary>아티팩트 아이콘 줄 자리: 화면 오른쪽 아래(5시 방향, 사용자 11-30), 오른쪽부터 왼쪽으로 · 한 줄 10개, 넘치면 위 줄.</summary>
        const int ArtStripY = 500, ArtPerRow = 10;

        void RefreshArtStrip()
        {
            if (_artStrip == null) return;
            foreach (Transform t in _artStrip) Destroy(t.gameObject);
            int n = Run.Artifacts.Count, w = 34;
            for (int i = 0; i < n; i++)
            {
                var a = Artifacts.Get(Run.Artifacts[i]);
                if (a == null) continue;
                int x = Layout.UiW - 12 - 32 - (i % ArtPerRow) * w, y = ArtStripY - (i / ArtPerRow) * w;
                var bg = Ui.Image(_artStrip, "Art", Placeholder.White(), (Color)Palette.A('0', 0.6f), raycast: true);
                bg.rectTransform.Place(x, y, 32, 32);
                Ui.Image(_artStrip, "Tier", Placeholder.White(), (Color)Palette.K(Rarity.Col(a.Rarity))).rectTransform.Place(x, y + 30, 32, 2); // 등급 색 띠
                LootPanel.Icon(_artStrip, LootPanel.RelicArt(a.Id), x, y, 32, 32);
                var c = bg.gameObject.AddComponent<UiClick>();
                c.Hover = on => { if (_artTip != null) _artTip.text = on ? $"{a.Name} — {a.Desc}" : ""; };
                c.Left = ToggleArtifacts;
            }
        }

        /// <summary>유실물 가방(B · 싸움·이벤트 뒤 주운 것이 있으면 저절로). 닫으면 갈래를 다시 연다.</summary>
        void OpenBag(System.Action after = null)
        {
            // 못 열면 after는 바로 부른다(싸움 뒤 _busy가 풀리지 않는 일 방지). 가방 = Tab 창의 "유실물" 탭(사용자 11-30)
            if (Run == null || (_busy && after == null) || _deck.IsOpen || _towerUi.IsOpen) { after?.Invoke(); return; }
            _towerUi.ClosePaths();
            PreviewPath(null, false);
            void Open() => OpenDeck(() => { RefreshFloorLabel(); after?.Invoke(); }, DeckInventory.TabLoot);
            if (Run.Pending.Count > 0) TipOnce("tw_loot", Open, new[] { "ch1_tw_loot_r" }, "tut_tw_loot_1", "tut_tw_loot_2", "tut_tw_safe_1", "tut_tw_safe_2"); // 첫 유실물(흐름표 14)
            else TipOnce("tw_bag", Open, null, "tut_tw_bag_1");                                                                                            // 처음 [B](15)
        }

        static readonly Dictionary<NodeKind, (string label, char col)> KindLook = new Dictionary<NodeKind, (string, char)>
        {
            { NodeKind.Enemy, ("적", 'm') }, { NodeKind.Npc, ("만남", 'B') }, { NodeKind.Event, ("이벤트", 'h') },
            { NodeKind.Boss, ("우두머리", 'l') }, { NodeKind.Stairs, ("계단", 'w') }, { NodeKind.Chest, ("보물상자", 'n') },
        };

        void BuildBadge(string id)
        {
            if (!Run.Kinds.TryGetValue(id, out var k) || k == NodeKind.Start) return;
            var look = KindLook[k];
            var rt = Ui.Rect("Node_" + id, _marks);
            var bg = Ui.Image(rt, "Bg", Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true);
            bg.rectTransform.Place(0, 0, 56, 18);
            var t = Ui.Text(rt, "T", look.label, Ui.Small, Palette.K(look.col), TextAlignmentOptions.Midline);
            t.rectTransform.Place(0, 2, 56, 14);
            string nid = id;
            var click = bg.gameObject.AddComponent<UiClick>();
            click.Left = () => { if (CanGo(nid)) _towerUi.SelectId(nid); };
            click.Double = () => { if (CanGo(nid)) { _towerUi.SelectId(nid); _towerUi.Confirm(); } };
            click.Right = () => _towerUi.Select(-1);
            click.Hover = on => { if (CanGo(nid)) _towerUi.HoverId(on ? nid : null); };
            _badges[id] = (rt, bg, t);
        }

        /// <summary>칸 위에 서 있는 것: 적(그 싸움의 앞 적 필드 그림) · NPC(그 사람). 끝낸 칸은 없음.</summary>
        void BuildNodeArt(string id)
        {
            if (Run.Done.Contains(id)) return;
            if (!_nodes.TryGetValue(id, out var o)) return;
            if (!Run.Kinds.TryGetValue(id, out var k)) return;
            AnimSet set = null;
            if ((k == NodeKind.Enemy || k == NodeKind.Boss) && Run.Fights.TryGetValue(id, out var enc)) set = FoeSet(enc.Foes[0]);
            else if (k == NodeKind.Npc && TowerEvents.Get(Run.Content[id]) is TowerEvent ev && ev.Npc != null) set = GameAssets.Instance.Anim("npc_" + ev.Npc);
            if (k == NodeKind.Chest)
            {
                _nodeArt[id] = Stand("NodeArt_" + id, Prop("top_chest", "iso_chest", IsoArt.Chest), o.x, o.y, Mathf.RoundToInt(Depth(o.x, o.y)) * 10 + 6);
                return;
            }
            if (set == null) return;
            var sr = Stand("NodeArt_" + id, set.defaultSprite, o.x, o.y, Mathf.RoundToInt(Depth(o.x, o.y)) * 10 + 6);
            sr.gameObject.AddComponent<SpriteAnimator>().SetSet(set, set.Get("idle_se") != null ? "idle_se" : set.Get("idle") != null ? "idle" : null);
            _nodeArt[id] = sr;
        }

        // ───────────── 매 프레임 ─────────────

        List<string> NextOf(string id) => _nodes.TryGetValue(id, out var o) && !string.IsNullOrEmpty(o.to) ? new List<string>(o.to.Split(',')) : new List<string>();

        bool CanGo(string id) => _tower && !_busy && Run != null && NextOf(Run.At).Contains(id) && !Run.Visited.Contains(id) && (Run.Done.Contains(Run.At) || Run.At == "start");

        void TowerUpdate()
        {
            if (!_tower || Run == null) return;
            if (!_busy && !_towerUi.Choosing && !_towerUi.IsOpen && !_loot.IsOpen && !_deck.IsOpen && !Paused && _fightNode == null
                && (Run.Done.Contains(Run.At) || Run.At == "start") && Run.Kinds.TryGetValue(Run.At, out var hk) && hk != NodeKind.Stairs)
                OfferPaths();
            AnimateDots();
            foreach (var kv in _badges)
            {
                var o = _nodes[kv.Key];
                Vector2 ui = MapToUi(ToScreen(o.x, o.y) + new Vector2(0, 30 + Mathf.Max(0, GroundHeight(o.x, o.y)) * 8));
                kv.Value.rt.Place(ui.x - 28, ui.y - 9, 56, 18);
                bool go = CanGo(kv.Key) && _towerUi.Choosing, here = Run.At == kv.Key, past = Run.Visited.Contains(kv.Key) && !here;
                bool picked = _towerUi.SelectedId == kv.Key;
                float pulse = go ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                kv.Value.bg.color = picked ? new Color(0.55f, 0.42f, 0.12f, 0.95f) : here ? (Color)Palette.A('c', 0.9f) : go ? (Color)Palette.A('0', 0.85f) * new Color(1, 1, 1, pulse) : (Color)Palette.A('0', past ? 0.3f : 0.5f);
                kv.Value.t.alpha = go || here ? 1f : past ? 0.35f : 0.55f;
                kv.Value.bg.raycastTarget = go;
                if (picked) kv.Value.rt.Place(ui.x - 28, ui.y - 13 - Mathf.Round(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 3f), 56, 18); // 고른 칸은 통통
            }
        }

        /// <summary>탑 층에선 우클릭 이동 대신 칸 고르기(칸 표시를 누름). 휠 = 확대, Esc 등은 Update가 처리.</summary>
        void TowerInput()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current; // (아래에서 우클릭 취소에도 씀)
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel > 0.01f) StepZoom(+1); else if (wheel < -0.01f) StepZoom(-1);
            }
            PlayHero(false);
            _towerUi.Keys();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.aKey.wasPressedThisFrame) ToggleArtifacts();
            if (kb != null && kb.bKey.wasPressedThisFrame) OpenBag();
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && _towerUi.SelectedId != null) _towerUi.Select(-1);
        }

        /// <summary>아티팩트 = Tab 창의 "아티팩트" 탭(사용자 11-30 "Tab 한곳에서").</summary>
        void ToggleArtifacts()
        {
            if (_deck.IsOpen || _towerUi.IsOpen || _busy) return;
            _towerUi.ClosePaths();
            PreviewPath(null, false);
            OpenDeck(null, DeckInventory.TabRelic);
        }

        /// <summary>갈 수 있는 칸을 카드로(화면 왼쪽 길부터): 종류 · 내용 힌트 · 길 방향.</summary>
        void OfferPaths()
        {
            var opts = new List<TowerPanel.PathOption>();
            var cur = _nodes[Run.At];
            foreach (var id in NextOf(Run.At))
            {
                if (!CanGo(id)) continue;
                var k = Run.Kinds[id];
                var look = KindLook[k];
                var o = _nodes[id];
                string detail;
                if (k == NodeKind.Enemy) detail = Run.Fights.TryGetValue(id, out var e) ? e.Title : "적";
                else if (k == NodeKind.Boss) detail = Run.Fights.TryGetValue(id, out var b) ? b.Foes[0].Name : "우두머리";
                else if (k == NodeKind.Npc) detail = "누군가 기다린다";
                else if (k == NodeKind.Event) detail = "무언가 있다";
                else if (k == NodeKind.Chest) detail = "유실물이 든 상자";
                else detail = Run.Floor >= Tower.Top(State) ? "꼭대기" : $"{Run.Floor + 1}층으로 · HP 회복";
                float sx = (ToScreen(o.x, o.y) - ToScreen(cur.x, cur.y)).x;
                string side = Mathf.Abs(sx) < 24f ? "가운데 길" : sx < 0 ? "왼쪽 길" : "오른쪽 길";
                opts.Add(new TowerPanel.PathOption { Id = id, Kind = look.label, Detail = detail, Side = side, Col = look.col });
            }
            if (opts.Count == 0) return;
            opts.Sort((a, c) => ToScreen(_nodes[a.Id].x, _nodes[a.Id].y).x.CompareTo(ToScreen(_nodes[c.Id].x, _nodes[c.Id].y).x));
            _towerUi.ShowPaths(opts);
        }

        // ── 길 미리 보기: 지금 칸 → 그 칸까지 걸을 꺾은선 위에 마름모가 흐른다(고르면 금빛 고정) ──
        readonly List<SpriteRenderer> _dots = new List<SpriteRenderer>();
        bool _dotsLocked;

        void PreviewPath(string id, bool locked)
        {
            foreach (var d in _dots) if (d != null) Destroy(d.gameObject);
            _dots.Clear();
            _dotsLocked = locked;
            if (id == null || !_nodes.TryGetValue(id, out var to) || !_nodes.TryGetValue(Run.At, out var from)) return;
            var tiles = new List<Vector2Int>();
            int x = from.x, y = from.y;
            while (x != to.x) { x += to.x > x ? 1 : -1; tiles.Add(new Vector2Int(x, y)); }
            while (y != to.y) { y += to.y > y ? 1 : -1; tiles.Add(new Vector2Int(x, y)); }
            var sp = IsoArt.Diamond("pathdot", Palette.A('W', 1f), true);
            foreach (var t in tiles)
            {
                int gh = Mathf.Max(0, GroundHeight(t.x, t.y));
                var sr = Put("PathDot", sp, ToScreen(t.x, t.y) + new Vector2(0, gh * 8), -88);
                sr.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
                _dots.Add(sr);
            }
        }

        void AnimateDots()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < _dots.Count; i++)
            {
                if (_dots[i] == null) continue;
                float wave = Mathf.Max(0f, Mathf.Sin(t * 7f - i * 0.55f));
                Color c = _dotsLocked ? new Color(1f, 0.82f, 0.35f) : new Color(0.75f, 0.92f, 1f);
                c.a = (_dotsLocked ? 0.75f : 0.45f) + 0.25f * wave;
                _dots[i].color = c;
            }
        }

        /// <summary>지금 칸 → 고른 칸: 지도 길과 같은 꺾은선(가로 먼저, 그다음 세로)으로 걷는다.</summary>
        IEnumerator GoTo(string id)
        {
            _busy = true;
            var to = _nodes[id];
            var pts = new[] { new Vector2(to.x, _pos.y), new Vector2(to.x, to.y) };
            float stepAt = 0f, walked = 0f;
            int stepN = 0;
            foreach (var p in pts)
            {
                while ((p - _pos).sqrMagnitude > 0.0004f)
                {
                    var d = p - _pos;
                    float step = 5.2f * Time.deltaTime;
                    Face(ToScreen(d.x, d.y) - ToScreen(0, 0));
                    _pos = d.magnitude <= step ? p : _pos + d.normalized * step;
                    walked += Mathf.Min(step, d.magnitude);
                    for (int i = 0; i < _dots.Count && i < (int)walked; i++) if (_dots[i] != null) _dots[i].enabled = false; // 밟은 점은 꺼짐
                    PlayHero(true);
                    if (Time.time >= stepAt) { stepAt = Time.time + 0.2f; AudioManager.SfxOr("sfx_step_grass_0" + (1 + stepN++ % 3), "sfx_ui_hover", 0.35f); }
                    yield return null;
                }
            }
            PreviewPath(null, false);
            PlayHero(false);
            Tower.Visit(Run, id);
            _busy = false;
            Resolve(id);
        }

        void Resolve(string id)
        {
            var k = Run.Kinds[id];
            switch (k)
            {
                case NodeKind.Enemy: case NodeKind.Boss: StartCoroutine(TowerFight(id)); break;
                case NodeKind.Npc: case NodeKind.Event:
                    var ev = TowerEvents.Get(Run.Content[id]);
                    if (ev == null) { Run.Done.Add(id); break; }
                    _busy = true;
                    TipOnce("tw_event", () => // 첫 글 이벤트·만남(흐름표 16)
                    {
                        _busy = false;
                        _towerUi.Event(ev, c => Describe(Tower.Apply(State, c)), () =>
                        {
                            Run.Done.Add(id); Run.Events++; RemoveNodeArt(id); RefreshHud(); RefreshFloorLabel();
                            GameRoot.Instance.Save();
                            PendingLines2(() => PickCards(() => { if (Run.Pending.Count > 0) OpenBag(); })); // 줍기에 딸린 대사(솜털이 · 벽화 귀퉁이) 먼저
                        });
                    }, null, "tut_tw_event_1");
                    break;
                case NodeKind.Stairs: OpenStairs(); break;
                case NodeKind.Chest: OpenChest(id); break;
            }
        }

        /// <summary>보물상자 칸(사용자 11-30): 열면 유실물 2~3개 → 가방(유실물 탭).</summary>
        void OpenChest(string id)
        {
            var got = Loot.FromChest(Run.Rng, Run.Floor);
            Run.Pending.AddRange(got);
            Run.Done.Add(id);
            Run.Events++;
            if (_nodeArt.TryGetValue(id, out var sr) && sr != null) sr.color = new Color(0.7f, 0.7f, 0.75f, 1f); // 연 상자는 흐리게
            AudioManager.SfxOr("sfx_chest_open", "sfx_card_place", 0.8f);
            var names = new List<string>();
            foreach (var g in got) names.Add(Loot.Get(g)?.Name ?? g);
            Toast($"보물상자: {string.Join(", ", names)}", BannerKind.Reward);
            RefreshFloorLabel();
            bool art = Run.Rng.Range(0, 100) < Tower.ChestArtifactPct; // 가끔 아티팩트(12-02)
            _busy = true;
            TipOnce("tw_chest", () =>
            {
                if (art) ChooseArtifactThen(Artifacts.Offer(Run.Rng, Run.Floor, false), () => OpenBag(() => _busy = false));
                else OpenBag(() => _busy = false);
            }, null, "tut_tw_chest_1"); // 첫 보물상자(흐름표 18)
        }

        /// <summary>아티팩트 셋 중 하나(우두머리 · 보물상자). 고른 뒤 then.</summary>
        void ChooseArtifactThen(List<ArtifactDef> offer, System.Action then)
        {
            TipOnce("tw_art", () => _towerUi.ChooseArtifact(offer, a =>
            {
                Run.Artifacts.Add(a.Id);
                AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.7f);
                Toast($"아티팩트: {a.Name} — {a.Desc}", BannerKind.Item);
                RefreshHud(); RefreshFloorLabel();
                then?.Invoke();
            }), null, "tut_tw_art_1", "tut_tw_art_2"); // 첫 아티팩트
        }

        /// <summary>남은 카드 고르기를 차례로(셋 중 하나 → 이 판 덱에). 다 하면 then.</summary>
        void PickCards(System.Action then)
        {
            if (Run == null || Run.CardPicks <= 0) { then?.Invoke(); return; }
            Run.CardPicks--;
            var offer = Tower.OfferCards(State, Run.Rng, Run.Floor, Tower.IsBossFloor(Run.Floor) ? 30 : 0);
            if (offer.Count == 0) { PickCards(then); return; }
            TipOnce("tw_card", () => _towerUi.ChooseCard(offer, c =>
            {
                Tower.GiveCard(Run, c.Id);
                AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.7f);
                Toast($"카드: {c.Name} — 이 판에서만", BannerKind.Item);
                RefreshFloorLabel();
                PickCards(then);
            }), null, "tut_tw_card_1", "tut_tw_card_2"); // 첫 카드 셋 중 하나(흐름표 17)
        }

        static string Describe(string got)
        {
            if (got == null) return null;
            if (got == "cardpick") return "카드를 하나 고른다 — 이 판에서만";
            if (got == "story:" + TowerStory.EvToolbox) return "연장 상자를 챙겼다 — 토르벤에게 가져가자(가방 칸은 안 먹는다)";
            if (got == "story:" + TowerStory.EvDewcap) return "이슬갓 세 송이 — 미나에게 가져가자(가방 칸은 안 먹는다)";
            if (got == "story:" + TowerStory2.EvAxe) return "나무꾼의 도끼를 챙겼다 — 나무꾼에게 가져가자(가방 칸은 안 먹는다)";
            if (got == "story:" + TowerStory2.EvSheep) return "솜털이를 안았다 — 양치기 할멈에게 데려가자";
            if (got.StartsWith("loot:", System.StringComparison.Ordinal))
            {
                var names = new List<string>();
                foreach (var lid in got.Substring(5).Split(',')) names.Add(Loot.Get(lid)?.Name ?? lid);
                return $"유실물을 주웠다: {string.Join(", ", names)} — 가방에 넣어야 가져간다";
            }
            var c = Cards.Get(got);
            if (c != null) return $"카드를 받았다: {c.Name} (이 판에서만)";
            var a = Artifacts.Get(got);
            return a != null ? $"아티팩트를 얻었다: {a.Name} — {a.Desc}" : null;
        }

        void RemoveNodeArt(string id)
        {
            if (_nodeArt.TryGetValue(id, out var sr) && sr != null) Destroy(sr.gameObject);
            _nodeArt.Remove(id);
        }

        IEnumerator TowerFight(string id)
        {
            _busy = true;
            _fightNode = id;
            bool boss = Run.Kinds[id] == NodeKind.Boss;
            if (boss) // 우두머리 앞(흐름표 21·23): 처음만 리에트의 말
            {
                bool said = false;
                BossIntro(() => said = true);
                while (!said) yield return null;
                _busy = true;
            }
            bool ready2 = false;
            FirstFight2(() => ready2 = true); // 2부 첫 싸움: 미렐이 물러선다(09 흐름표 4)
            while (!ready2) yield return null;
            _busy = true;
            AudioManager.SfxOr("sfx_encounter", "sfx_parry", 0.7f);
            Toast(boss ? (BossBanner() ?? $"{Run.Floor}층 우두머리!") : "적이 길을 막는다!");
            PlayHero(false);
            for (int i = 0; i < 4; i++)
            {
                _cam.backgroundColor = Color.white; _heroSr.color = new Color(1f, 1f, 1f, 0.3f);
                yield return new WaitForSeconds(0.07f);
                _cam.backgroundColor = Sky; _heroSr.color = Color.white;
                yield return new WaitForSeconds(0.07f);
            }
            GameRoot.Instance.StartBattleFromField(Run.Fights[id], null);
        }

        /// <summary>싸움 뒤(이기면): 아티팩트 셋 중 하나. 10층 우두머리면 강제 귀환(1부 정복 · 이야기는 4단계).</summary>
        void TowerAfterBattle(bool won)
        {
            _busy = false;
            string id = _fightNode;
            _fightNode = null;
            if (!won || id == null || Run == null) return;
            Run.Done.Add(id);
            Run.Kills++;
            RemoveNodeArt(id);
            bool boss = Run.Kinds[id] == NodeKind.Boss;
            int foes = Run.Fights.TryGetValue(id, out var fe) ? fe.Foes.Length : 1;
            Run.Pending.AddRange(Loot.FromFight(Run.Rng, Run.Floor, foes, boss)); // 유실물: 쓰러뜨린 적마다 확률로, 우두머리는 큰 것까지(사용자 11-30)
            if (boss && Run.Floor == Tower.TopFloor) TowerStory2.OnBoss10(State); // 2부 의뢰 중이면 10층 위 안개가 열림 → 꼭대기 20층(09 흐름표 7)
            if (boss && Run.Floor >= Tower.Top(State)) { _busy = true; if (Run.Floor == Tower.TopFloor) Boss10Story(); else Boss20Story(); return; } // 10층 정복 = 주운 것까지 전부 가져감(처음이면 빈 패 · 강제 귀환)
            _busy = true; // 보상·가방이 끝날 때까지 갈래를 띄우지 않음
            System.Action finish = () => PickCards(() =>
            {
                if (Run.Pending.Count > 0) OpenBag(() => _busy = false);
                else _busy = false;
            });
            // 보상(12-02 사용자 "일반 적 = 카드, 아티팩트는 귀하게"): 일반 적 = 카드 셋 중 하나, 우두머리 = 아티팩트 셋 중 하나 + 카드
            System.Action choose = boss
                ? () => ChooseArtifactThen(Artifacts.Offer(Run.Rng, Run.Floor, true), () => { Run.CardPicks++; finish(); })
                : (System.Action)(() => { Run.CardPicks++; finish(); });
            AfterFight2(() => // 사슬 걸기를 처음 쓴 판이면 미렐 한마디(09 흐름표 6)
            {
                if (boss && Run.Floor == 15) Boss15Story(choose);   // 15층 처음 = 붉은 잎 · 돌문(09 흐름표 13)
                else if (boss) Boss5Story(choose);                 // 5층 우두머리를 처음 쓰러뜨리면 의뢰 갱신(08 흐름표 22)
                else choose();
            });
        }

        void OpenStairs()
        {
            Stairs2(() => TipOnce("tw_stairs", OpenStairsPanel, new[] { "ch1_tw_stairs_r" }, "tut_tw_stairs_1", "tut_tw_stairs_2")); // 2부 계단 장면(09) → 첫 계단(08 흐름표 19)
        }

        void OpenStairsPanel()
        {
            string status = $"HP {State.Hp}/{State.MaxHp} · 아티팩트 {Run.Artifacts.Count}개 · 가방 {Run.Bag.Value}닢 · 안전 칸 {Run.Safe.Value}닢";
            _towerUi.Stairs(Run.Floor, status, () =>
            {
                Run.Done.Add("stairs");
                if (!Tower.Climb(State)) { LeaveTower(true); return; }
                AudioManager.SfxOr("sfx_area_enter", "sfx_ui_click", 0.8f);
                GameRoot.Instance.Travel(Run.Layout, -1f, -1f);
            }, () => LeaveTower(false));
        }

        /// <summary>판을 끝내고 마을로: 스스로 귀환(계단) · 10층 정복. 쓰러진 귀환은 GameRoot가 TowerDefeat로.</summary>
        void LeaveTower(bool cleared)
        {
            if (PendingReturn == null) PendingReturn = cleared ? null : "back";
            int runs = State.TowerRuns;
            var end = Tower.Finish(State, cleared, false);
            PendingRecord = (cleared ? $"{end.Floor}층 정복! 강제 귀환" : "귀환석으로 돌아왔다", RecordLines(State, end, runs, false));
            AudioManager.SfxOr("sfx_rune", "sfx_area_enter", 0.8f);
            GameRoot.Instance.Travel(Tower.Entrance, Tower.EntranceX, Tower.EntranceY);
        }

        /// <summary>쓰러졌을 때(GameRoot에서): 귀환석이 자동으로 마을 밖으로.</summary>
        public static void TowerDefeat(GameState s)
        {
            int runs = s.TowerRuns;
            var end = Tower.Finish(s, false, true);
            PendingRecord = ("쓰러졌다 — 귀환석이 빛났다", RecordLines(s, end, runs, true));
            PendingReturn = "down";
        }

        /// <summary>기록 창 줄: 층 · 들고 나온 유실물 값(잃은 값) · 최고 기록 · 보관함.</summary>
        static string[] RecordLines(GameState s, RunEnd e, int runs, bool died)
        {
            var l = new List<string>
            {
                died ? $"이번 판: {e.Floor}층에서 쓰러짐 · {runs}번째 출근" : $"이번 판: {e.Floor}층까지 · {runs}번째 출근",
                $"들고 나온 유실물 {e.Kept.Count}개 — {e.KeptValue}닢어치" + (e.LostValue > 0 ? $" (잃은 것 {e.LostValue}닢)" : ""),
                $"최고 기록: {s.TowerBest}층 · 한 판 최고 {s.TowerBestValue}닢",
                $"보관함 {s.Stash.Count}개 · 보로·구룩에게 팔 수 있다 (B: 보관함)",
                "아티팩트와 이 판의 카드는 사라졌다.",
            };
            return l.ToArray();
        }

        /// <summary>마을 상인(보로·구룩): 보관함에 유실물이 있으면 먼저 팔지 묻는다. 물었으면 true.</summary>
        bool LootBuyer(Thing th)
        {
            if (_tower || (th.Id != "stall" && th.Id != "guruk") || State.Stash.Count == 0 || _loot == null) return false;
            string who = NpcName(th.Id);
            void Sell() => TipOnce("tw_sell", () => _loot.ShowStash(State, who, () => { RefreshHud(); GameRoot.Instance.Save(); }),
                                   new[] { th.Id == "guruk" ? "ch1_tw_guruk_sell_1" : "ch1_tw_boro_sell_1" }, "tut_tw_sell_1", "tut_tw_sell_2");
            if (DebugAutomation.Flag("-cdTowerAuto")) { Sell(); return true; }
            _menus.Ask(who, $"유실물 {State.Stash.Count}개({Loot.ValueOf(State.Stash)}닢어치)를 팔까?", "판다", "이야기만", Sell, () => TalkNpc(th));
            return true;
        }

        /// <summary>마을 숲 어귀(이제 탑 입구): 출근할지 묻고 새 판을 시작한다.</summary>
        bool TowerEnter(MapObject ex)
        {
            if (ex.to != "start_forest" || State.Run != null) return false;
            StopPath();
            _pos = _lastSafe;
            if (TwOn && State.Quest != null && State.Quest.Stage == QuestStage.Offered) { Toast(StoryDb.Text("ch1_goal_guild", "길드로 출근하기")); return true; } // 의뢰 전: 길드부터
            if (TwOn && !State.Has(Ch1.DowinSent)) { DowinIntro(() => TowerEnter(ex)); return true; }                                                     // 숲 어귀 첫 도착(흐름표 3)
            if (TwOn && !State.Has("tip:tw_gate")) { TipOnce("tw_gate", () => TowerEnter(ex), null, "tut_tw_gate_1"); return true; }                       // 첫 출근(흐름표 4)
            if (TowerEnter2(ex)) return true;                                                                                                              // 2부 첫 숲 어귀(09 흐름표 3)
            string body = StoryDb.Text("menu_tower_enter_body", "아티팩트와 탑에서 받은 카드는 / 판이 끝나면 사라져요.").Replace(" / ", "\n");
            string title = StoryDb.Text("menu_tower_enter_title", "탑에 출근할까요?") + (State.TowerBest > 0 ? $" · 최고 {State.TowerBest}층" : "");
            void Go() => BeginRun(); // 짝돌이 있으면 시작 층을 묻는다(09 ⚑6 A)
            _menus.Ask(title, body, StoryDb.Text("menu_tower_enter_yes", "출근한다"), StoryDb.Text("menu_cancel", "아직"), Go);
            if (DebugAutomation.Flag("-cdTowerAuto")) Go();
            return true;
        }
    }
}
