using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 3장 「붉은 나무 아래」 필드 흐름(대본 Docs/STORY/07_ch3_script.md, 진행 모델 Model/Ch3.cs).
    /// 지도에 들어올 때의 자동 장면 · 미렐 따라다니기 · 문양·벽화·가지 조사 · 돌문 · 석상 · 빈 제단 · 문 밖.
    /// </summary>
    public sealed partial class IsoField
    {
        MapObject[] _rawObjects; // 조건(when)으로 거르기 전의 지도 물건(장면 뒤 새로 열리는 출구를 그 자리에서 놓을 때)

        // ───────────────────────── 들어올 때 ─────────────────────────

        IEnumerator Ch3Enter()
        {
            yield return null; // BuildHero·BuildUi 뒤
            var st = Ch3.StepOf(State);
            if (Ch3.Following(State) && MapName != "riet_home") SpawnMirelNear();
            Ch3Ambient(st);
            switch (MapName)
            {
                case "guild_hall": if (st == Ch3.Step.Guild) yield return MoaScene3(); break;
                case "mornhill": if (st == Ch3.Step.Gate) yield return GateScene3(); break;
                case "forest_north": if (Ch3.Following(State)) yield return MirelOnce("ch3_mirel_enter_north"); break;
                case "root_path": yield return MirelOnce("ch3_mirel_enter_path"); break;
                case "red_tree":
                    if (st == Ch3.Step.Go && State.Flags.Add(Ch3.TreeSeen)) yield return TreeScene3();
                    else if (st == Ch3.Step.Door) yield return DoorScene3();
                    else if (st == Ch3.Step.End && !State.Has(Ch3.Ended)) yield return OutScene3();
                    break;
                case "ruin_stair": yield return MirelOnce("ch3_mirel_enter_stair"); break;
                case "ruin_mural": yield return MirelOnce("ch3_mirel_enter_mural"); break;
                case "ruin_yard": if (st == Ch3.Step.Yard && State.Flags.Add(Ch3.StatueSeen)) yield return YardScene3(); break;
                case "ruin_altar": if (st == Ch3.Step.Altar) yield return AltarScene3(); break;
            }
        }

        /// <summary>미렐의 혼잣말(지도에 처음 들어왔을 때 한 번).</summary>
        IEnumerator MirelOnce(string id)
        {
            if (!Ch3.Following(State) || !State.Flags.Add("said:" + id)) yield break;
            yield return new WaitForSeconds(0.8f);
            yield return TalkCo(id);
        }

        /// <summary>지도마다 깔리는 이펙트(07 2절): 붉은 잎(붉은 나무·마당), 먼지(유적 안), 각인석 빛, 3장 끝 흰 안개.</summary>
        void Ch3Ambient(Ch3.Step st)
        {
            switch (MapName)
            {
                case "red_tree":
                    foreach (var (x, y) in new[] { (25, 15), (21, 12), (30, 17), (19, 20), (28, 21), (23, 24) })
                        FieldFx("fx_red_leaves", "loop", x, y, new Vector2(0, 70), 9000, true);
                    if (State.Has(Ch3.Ended) || st == Ch3.Step.End) WhiteFog();
                    if (Ch3.RootCount(State) >= Ch3.Roots) ShowDoor(false);
                    break;
                case "ruin_yard":
                    foreach (var (x, y) in new[] { (3, 3), (7, 4), (5, 7) }) FieldFx("fx_red_leaves", "loop", x, y, new Vector2(0, 70), 9000, true);
                    if (State.Has(Ch3.StatueDone)) FieldFx("fx_statue_burst", "mark", 5, 4, new Vector2(0, 2), -4, true);
                    break;
                case "ruin_stair":
                    for (int y = 2; y <= 11; y += 3) FieldFx("fx_stone_glow", "loop", 0, y, new Vector2(0, 20), 4, true);
                    FieldFx("fx_dust_motes", "loop", 3, 5, new Vector2(0, 30), 9000, true);
                    break;
                case "ruin_mural":
                    FieldFx("fx_dust_motes", "loop", 4, 4, new Vector2(0, 30), 9000, true);
                    break;
            }
        }

        void WhiteFog()
        {
            for (int y = 6; y < _h - 4; y += 6)
                for (int x = 6; x < _w - 4; x += 10)
                    FieldFx("fx_fog_bank", "loop", x + (y / 6 % 2) * 5, y, new Vector2(0, 6), 9100, true);
        }

        /// <summary>지도 칸 위(높이 포함)에 이펙트. orderAdd ≥ 9000이면 모든 것 앞(하늘에서 내리는 잎·먼지·안개).</summary>
        GameObject FieldFx(string name, string tag, float gx, float gy, Vector2 dyPx, int orderAdd, bool loop)
        {
            var set = GameAssets.Instance.Anim(name);
            if (set == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(_world, false);
            int gh = Mathf.Max(0, GroundHeight(Mathf.RoundToInt(gx), Mathf.RoundToInt(gy)));
            go.transform.localPosition = Px(ToScreen(gx, gy) + new Vector2(0, gh * 8) + dyPx);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = orderAdd >= 9000 ? orderAdd : Mathf.RoundToInt(Depth(gx, gy) * 10f) + 6 + orderAdd;
            var an = go.AddComponent<SpriteAnimator>();
            an.SetSet(set);
            if (set.Get(tag) == null) tag = set.clips.Count > 0 ? set.clips[0].tag : null;
            if (tag == null) { Destroy(go); return null; }
            if (loop) an.Play(tag, loop: true);
            else an.Play(tag, loop: false, onDone: () => { if (go != null) Destroy(go); });
            return go;
        }

        // ───────────────────────── 미렐(따라다님, 07 9절) ─────────────────────────

        SpriteRenderer _mirel;
        Vector2 _mirelPos;
        readonly List<Vector2> _trail = new List<Vector2>();

        void SpawnMirelNear()
        {
            Vector2 at = _pos;
            foreach (var d in new[] { new Vector2(0, 1), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, -1), new Vector2(1, 1), new Vector2(-1, 1) })
            {
                var p = _pos + d;
                if (Height(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)) >= 0) { at = p; break; }
            }
            SpawnMirelAt(at);
        }

        void SpawnMirelAt(Vector2 at)
        {
            if (_mirel != null) Destroy(_mirel.gameObject);
            var set = GameAssets.Instance.Anim("npc_mirel");
            _mirel = Stand("Mirel", set != null ? set.defaultSprite : IsoArt.Person("mirel"), Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y), 0);
            if (set != null) _mirel.gameObject.AddComponent<SpriteAnimator>().SetSet(set, set.Get("idle_se") != null ? "idle_se" : null);
            _mirelPos = at;
            _trail.Clear();
            PlaceMirel(0);
        }

        /// <summary>리에트가 지나간 자리를 1.6칸 뒤에서 그대로 밟아 온다(벽·절벽을 가로지르지 않게). 너무 멀어지면 바로 뒤로.</summary>
        void UpdateMirel()
        {
            if (_mirel == null) return;
            if (_trail.Count == 0 || (_trail[_trail.Count - 1] - _pos).sqrMagnitude > 0.04f) _trail.Add(_pos);
            if (_trail.Count > 300) { _trail.RemoveRange(0, _trail.Count - 8); _mirelPos = _trail[0]; }
            float dist = (_pos - _mirelPos).magnitude;
            int bob = 0;
            if (dist > 1.6f && _trail.Count > 0 && !_busy)
            {
                float step = (dist > 3f ? 4.2f : 2.4f) * Time.deltaTime;
                while (step > 0f && _trail.Count > 0)
                {
                    var d = _trail[0] - _mirelPos;
                    float len = d.magnitude;
                    if (len <= step) { _mirelPos = _trail[0]; _trail.RemoveAt(0); step -= len; }
                    else
                    {
                        _mirelPos += d / len * step;
                        Vector2 sd = ToScreen(d.x, d.y) - ToScreen(0, 0);
                        if (Mathf.Abs(sd.x) > 0.01f) _mirel.flipX = sd.x > 0; // NPC 그림은 왼쪽(남서)을 봄
                        step = 0f;
                    }
                }
                bob = (int)(Time.time / 0.16f) % 2;
            }
            PlaceMirel(bob);
        }

        void PlaceMirel(int bob)
        {
            if (_mirel == null) return;
            int gh = Mathf.Max(0, GroundHeight(Mathf.RoundToInt(_mirelPos.x), Mathf.RoundToInt(_mirelPos.y)));
            _mirel.transform.localPosition = StandPos(_mirel.sprite, ToScreen(_mirelPos.x, _mirelPos.y) + new Vector2(0, (_top ? -6 : -3) + gh * 8 + bob));
            _mirel.sortingOrder = Mathf.RoundToInt(Depth(_mirelPos.x, _mirelPos.y) * 10f) + 6 + (gh > 0 ? 10 : 0);
        }

        bool MirelAt(int gx, int gy) => _mirel != null && Mathf.RoundToInt(_mirelPos.x) == gx && Mathf.RoundToInt(_mirelPos.y) == gy;

        void TalkMirel()
        {
            var t = Ch3.TalkTo("mirel", State);
            if (t.Lines.Count > 0) _dlg.Play(t.Lines, () => GameRoot.Instance.Save(), null, TalkAuto);
        }

        // ───────────────────────── [시작] 꿈 · [A] 모아 · [B] 길드 앞 ─────────────────────────

        /// <summary>2장 뒤 집 침대에서 자면: 꿈(붉은 나무 뿌리) → 깸 → 3장 아침(07 8-1).</summary>
        IEnumerator Ch3Dream()
        {
            _busy = true;
            AudioManager.SfxOr("sfx_sleep", "sfx_heal", 0.7f);
            yield return TalkCo("ch2_dayend_1");
            if (GameAssets.Instance.Audio("bgm_dream") != null) AudioManager.Music("bgm_dream", 0.4f);
            var blocks = new List<string[]>();
            foreach (var id in StoryDb.Expand(new[] { "ch3_dream_*" })) { var l = StoryDb.Get(id); if (l != null && l.t != null) blocks.Add(l.t); }
            bool done = false;
            _hud.Dream(blocks, TalkAuto, () => done = true);
            while (!done) yield return null;
            Ch3.StartChapter(State);
            AudioManager.SfxOr("sfx_wake", "sfx_card_place", 0.6f);
            PlayMusic();
            _busy = false;
            yield return TalkCo("ch3_wake_1", "ch3_wake_2");
            Note("ch3_goal_guild", "길드로 출근하기", BannerKind.Progress);
            RefreshHud();
            GameRoot.Instance.Save();
        }

        IEnumerator MoaScene3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            yield return TalkCo("ch3_moa_1", "ch3_moa_2", "ch3_moa_3", "ch3_moa_4", "ch3_moa_5", "ch3_moa_6");
            Ch3.MeetMoa(State);
            _hud.Stamp();
            AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
            Note("ch3_note_stamp", "출근 도장: 유적 조사 호위", BannerKind.Accept);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        Thing ThingById(string id)
        {
            foreach (var kv in _things) if (kv.Value.Id == id) return kv.Value;
            return null;
        }

        void RemoveThing(Thing th)
        {
            if (th == null) return;
            if (th.Sr != null) Destroy(th.Sr.gameObject);
            if (th.Mark != null) Destroy(th.Mark.gameObject);
            if (th.Data != null) { int key = th.Data.y * _w + th.Data.x; _things.Remove(key); _blocked.Remove(key); }
        }

        /// <summary>[B] 길드 앞(07 8-3): 미렐의 선금 「사슬 걸기」 → 도윈은 먼저 붉은 나무로 → 미렐이 따라온다.</summary>
        IEnumerator GateScene3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.5f);
            var mirel = ThingById("mirel");
            var dowin = ThingById("dowin");
            if (mirel != null) { Face(ToScreen(mirel.Data.x, mirel.Data.y) - ToScreen(_pos.x, _pos.y)); PlayHero(false); }
            yield return TalkCo("ch3_gate_1", "ch3_gate_2", "ch3_gate_3", "ch3_gate_4", "ch3_gate_5", "ch3_gate_6", "ch3_gate_7", "ch3_gate_8", "ch3_gate_9", "ch3_gate_10");
            Ch3.Join(State);
            AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.8f);
            var card = HeroFx("fx_card_get", "appear", new Vector2(0, 44), 6, "loop");
            Note("ch3_note_chain_hook", "사슬 걸기를 받았다", BannerKind.Item);
            yield return new WaitForSeconds(1.2f);
            if (card != null) Destroy(card);
            yield return TalkCo("ch3_gate_11", "ch3_gate_12", "ch3_gate_13");
            if (dowin != null && dowin.Sr != null)
            {
                // 도윈이 숲 어귀 쪽으로 뜀
                var from = new Vector2(dowin.Data.x, dowin.Data.y);
                _blocked.Remove(dowin.Data.y * _w + dowin.Data.x);
                _things.Remove(dowin.Data.y * _w + dowin.Data.x);
                yield return WalkActor(dowin.Sr, from, new Vector2(24, 4), 1.3f, "idle_n", false);
                Destroy(dowin.Sr.gameObject);
            }
            yield return TalkCo("ch3_gate_14", "ch3_gate_15");
            if (mirel != null)
            {
                var at = new Vector2(mirel.Data.x, mirel.Data.y);
                RemoveThing(mirel);
                SpawnMirelAt(at);
            }
            Note("ch3_note_mirel_join", "미렐이 따라온다", BannerKind.Progress);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        // ───────────────────────── [D] 붉은 나무 · 문양 · 돌문 ─────────────────────────

        Foe FoeByEnc(string encId)
        {
            foreach (var f in _foes) if (f.Enc.Id == encId) return f;
            return null;
        }

        /// <summary>붉은 나무 앞(07 11-1): 나무를 보고 선 덧쓰인 것 셋이 한꺼번에 돌아선다 → 싸움 2.</summary>
        IEnumerator TreeScene3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.8f);
            yield return TalkCo("ch3_tree_1", "ch3_tree_2", "ch3_tree_3");
            var f = FoeByEnc("ch3_fight_roots");
            if (f == null) { _busy = false; yield break; }
            f.Sr.flipX = false; // 돌아섬
            foreach (var m in f.Mates) m.flipX = false;
            _busy = false;
            yield return Encounter(f, StoryDb.Text("ch3_battle_banner_roots", "뿌리 둘레의 것들이 돌아선다!"));
        }

        /// <summary>싸움 2 뒤(07 11-1): 바람 없이 붉은 잎 하나가 리에트 앞에 → "꿈에서 봤어." → 도윈의 모닥불 → 뿌리 문양 찾기.</summary>
        IEnumerator LeafScene3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            var leaf = FieldFx("fx_red_leaves", "loop", _pos.x, _pos.y, new Vector2(0, 30), 9000, true);
            yield return new WaitForSeconds(1.6f);
            if (leaf != null) Destroy(leaf);
            yield return TalkCo("ch3_leaf_1", "ch3_leaf_2", "ch3_leaf_3", "ch3_leaf_4", "ch3_leaf_5");
            var dowin = ThingById("dowin");
            if (dowin != null) { Face(ToScreen(dowin.Data.x, dowin.Data.y) - ToScreen(_pos.x, _pos.y)); PlayHero(false); yield return TalkCo("ch3_dowin_camp_1"); }
            Note("ch3_goal_roots", "뿌리 문양 {n}/3", BannerKind.Progress, Ch3.RootCount(State));
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        /// <summary>돌문 그림: 문양 셋 전엔 덩굴(덤불), 뒤엔 돌문.</summary>
        void ShowDoor(bool fx)
        {
            var door = ThingById("ch3_door");
            if (door == null || door.Sr == null) return;
            var sp = GameAssets.Instance.Sprite("iso_stone_door") ?? GameAssets.Instance.Sprite("iso_ruin_arch");
            if (sp != null) { door.Sr.sprite = sp; door.Sr.transform.localPosition = StandPos(sp, ToScreen(door.Data.x, door.Data.y) + new Vector2(0, _top ? -6 : -3)); }
            if (fx) FieldFx("fx_door_circle", "play", door.Data.x, door.Data.y, new Vector2(0, 16), 20, false);
        }

        /// <summary>돌문(07 11-2): 덩굴을 걷어 냄 → 도윈이 뛰어옴 → 큰 빈 패가 홈에 들어가고 문이 열림.</summary>
        IEnumerator DoorScene3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.5f);
            var door = ThingById("ch3_door");
            if (door != null) { yield return WalkHeroTo(door.Data.x, door.Data.y + 2); Face(ToScreen(door.Data.x, door.Data.y) - ToScreen(_pos.x, _pos.y)); PlayHero(false); }
            AudioManager.SfxOr("sfx_slash", "sfx_card_place", 0.6f);
            ShowDoor(false);
            Note("ch3_note_door_found", "뿌리 아래 돌문이 있다", BannerKind.Progress);
            yield return new WaitForSeconds(0.6f);
            var dowin = ThingById("dowin");
            Vector2 dHome = dowin != null ? new Vector2(dowin.Data.x, dowin.Data.y) : Vector2.zero;
            Vector2 dNear = door != null ? new Vector2(door.Data.x + 1, door.Data.y + 2) : dHome;
            if (dowin != null && dowin.Sr != null) yield return WalkActor(dowin.Sr, dHome, dNear, 1.0f, "idle_n", false);
            yield return TalkCo("ch3_door_1", "ch3_door_2", "ch3_door_3", "ch3_door_4", "ch3_door_5", "ch3_door_6");
            Ch3.OpenDoor(State);
            AudioManager.SfxOr("sfx_door_insert", "sfx_card_place", 0.8f);
            Note("ch3_note_big_blank_used", "큰 빈 패가 홈에 들어갔다", BannerKind.Item);
            yield return new WaitForSeconds(0.5f);
            AudioManager.SfxOr("sfx_door_roll", "sfx_area_enter", 0.8f);
            ShowDoor(true);
            yield return new WaitForSeconds(1.2f);
            yield return TalkCo("ch3_door_7", "ch3_door_8", "ch3_door_9");
            if (dowin != null && dowin.Sr != null) yield return WalkActor(dowin.Sr, dNear, dHome, 1.0f, "idle_se", true);
            OpenNewExits();
            Note("ch3_goal_mural", "벽화 읽기 {n}/4", BannerKind.Progress, 0);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        /// <summary>장면 뒤 조건이 새로 맞은 출구를 지금 지도에 놓는다(지도를 다시 읽지 않고).</summary>
        void OpenNewExits()
        {
            if (_rawObjects == null) return;
            foreach (var o in _rawObjects)
            {
                if (o.kind != "exit" || !When(o.when, State)) continue;
                int key = o.y * _w + o.x;
                if (_exits.ContainsKey(key)) continue;
                _exits[key] = o;
                Put("Exit", _top ? IsoArt.SquareMark("exit_sq", Palette.A('h', 0.8f), true) : IsoArt.Diamond("exit", Palette.A('h', 0.8f), true), ToScreen(o.x, o.y), -89);
                if (_things.TryGetValue(key, out var th) && th.Data != null && th.Data.block) { RemoveThing(th); } // 막고 있던 잔해(벽화의 방 안쪽 길)
            }
        }

        // ───────────────────────── 조사(문양·벽화·가지) ─────────────────────────

        void UseTrace3(Thing th)
        {
            string id = th.Id;
            var st = Ch3.StepOf(State);
            if (id.StartsWith("ch3_root", System.StringComparison.Ordinal))
            {
                int n = id[id.Length - 1] - '0';
                if (st != Ch3.Step.Roots || State.Has(id)) { _dlg.Play(new[] { $"ch3_root{n}_look" }, null, null, TalkAuto); return; }
                _dlg.Play(new[] { $"ch3_root{n}_look" }, () =>
                {
                    bool all = Ch3.FindRoot(State, n);
                    int c = Ch3.RootCount(State);
                    AudioManager.SfxOr("sfx_rune_glow", "sfx_rune", 0.8f);
                    FieldFx("fx_root_rune", "play", th.Data.x, th.Data.y, new Vector2(0, 8), 20, false);
                    if (th.Sr != null) th.Sr.color = OpenedTint;
                    Note("ch3_note_root", "뿌리 문양을 찾았다", BannerKind.Progress);
                    RefreshHud();
                    GameRoot.Instance.Save();
                    _dlg.Play(new[] { $"ch3_mirel_root_{Mathf.Clamp(c, 1, 3)}" }, () =>
                    {
                        if (!all) return;
                        Note("ch3_note_root_done", "세 잎 끝이 한 점에 모인다", BannerKind.Done);
                        StartCoroutine(DoorScene3());
                    }, null, TalkAuto);
                }, null, TalkAuto);
                return;
            }
            if (id == "ch3_door")
            {
                if (st == Ch3.Step.Door) { StartCoroutine(DoorScene3()); return; }
                if (State.Has(Ch3.DoorOpen)) { _dlg.Play(new[] { "ch3_look_door", "ch3_look_door_ring" }, null, null, TalkAuto); return; }
                _dlg.Play(new[] { "ch3_look_path_roots" }, null, null, TalkAuto); // 문양 셋 전: 덩굴 덮인 뿌리
                return;
            }
            if (id.StartsWith("ch3_mural", System.StringComparison.Ordinal))
            {
                int n = id[id.Length - 1] - '0';
                if (st != Ch3.Step.Mural || State.Has(id)) { _dlg.Play(new[] { $"ch3_mural{n}_look" }, null, null, TalkAuto); return; }
                var lines = new List<string> { $"ch3_mural{n}_look", $"ch3_mural{n}_mirel" };
                if (n == 3) lines.Add("ch3_mural3_r");
                _dlg.Play(lines, () =>
                {
                    bool all = Ch3.ReadMural(State, n);
                    if (th.Sr != null) th.Sr.color = OpenedTint;
                    AudioManager.SfxOr("sfx_mural_read", "sfx_rune", 0.6f);
                    Note("ch3_note_mural", "미렐이 벽화를 읽었다", BannerKind.Progress);
                    RefreshHud();
                    GameRoot.Instance.Save();
                    if (all) StartCoroutine(MuralEnd3());
                }, null, TalkAuto);
                return;
            }
            if (id.StartsWith("sq3_boro_pick", System.StringComparison.Ordinal))
            {
                int i = id[id.Length - 1] - '0';
                int n = Ch3.PickBranch(State, i);
                if (n == 0) return;
                RemoveThing(th);
                AudioManager.SfxOr("sfx_pick", "sfx_card_place", 0.8f);
                foreach (var kv in Ch3.SideLines(State)) if (kv.Key.StartsWith(Ch3.Boro, System.StringComparison.Ordinal)) Toast(StoryDb.Text(kv.Key, "", kv.Value), BannerKind.Progress);
                RefreshHud();
                GameRoot.Instance.Save();
                _dlg.Play(new[] { $"sq3_boro_pick_{Mathf.Clamp(n, 1, 3)}" }, null, null, TalkAuto);
                return;
            }
            _dlg.Play(new[] { id }, null, null, TalkAuto);
        }

        /// <summary>벽화 넷(07 11-3 끝): "카르드이안" → 긴 코트의 옅은 얼굴 → 안쪽 길.</summary>
        IEnumerator MuralEnd3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.4f);
            yield return TalkCo("ch3_mural_end_1", "ch3_mural_end_2", "ch3_mural_end_3", "ch3_mural_end_4", "ch3_mural_end_5", "ch3_mural_end_6", "ch3_mural_end_7");
            Note("ch3_note_mural_done", "안쪽으로 길이 열렸다", BannerKind.Done);
            OpenNewExits();
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        /// <summary>조사 글 뒤에 따로 붙는 한마디(아래 귀퉁이 그림 → 리에트 → 미렐).</summary>
        bool Look3(Thing th)
        {
            if (th.Id != "ch3_look_carriers" || !State.Flags.Add("ch3_carriers_seen")) return false;
            State.Flags.Add(LookedPrefix + th.Id);
            var lines = new List<string> { "ch3_look_carriers", "ch3_carriers_r" };
            if (Ch3.Following(State)) lines.Add("ch3_mirel_carriers");
            _dlg.Play(lines, () => GameRoot.Instance.Save(), null, TalkAuto);
            return true;
        }

        // ───────────────────────── [F] 맞댐의 마당 · [G] 빈 제단 · [H] 문 밖 ─────────────────────────

        IEnumerator YardScene3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.6f);
            yield return TalkCo("ch3_yard_1", "ch3_yard_2", "ch3_yard_3", "ch3_yard_4");
            var f = FoeByEnc("ch3_boss_statue");
            _busy = false;
            if (f != null) yield return Encounter(f, StoryDb.Text("ch3_boss_banner", "문지기 석상이 검을 맞댄다!"));
        }

        /// <summary>석상 뒤(07 11-4): 잿빛 가루 자국 위로 패 한 장이 떠오름 → 흘려받기 → "시험관이었어요." → 작은 문이 열림.</summary>
        IEnumerator StatueAfter3()
        {
            _busy = true;
            FieldFx("fx_statue_burst", "mark", 5, 4, new Vector2(0, 2), -4, true);
            var glint = FieldFx("fx_card_glint", "loop", 5, 4, new Vector2(0, 22), 9000, true);
            yield return new WaitForSeconds(1.0f);
            yield return TalkCo("ch3_statue_1");
            Ch3.BeatStatue(State);
            AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.8f);
            var card = HeroFx("fx_card_get", "appear", new Vector2(0, 44), 6, "loop");
            Note("ch3_note_deft_parry", "흘려받기를 받았다", BannerKind.Item);
            yield return new WaitForSeconds(1.2f);
            if (card != null) Destroy(card);
            if (glint != null) Destroy(glint);
            yield return TalkCo("ch3_statue_2", "ch3_statue_3", "ch3_statue_4");
            AudioManager.SfxOr("sfx_door_roll", "sfx_area_enter", 0.6f);
            OpenNewExits();
            Note("ch3_goal_altar", "가장 안쪽 방으로", BannerKind.Progress);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
        }

        /// <summary>마지막 방 앞 확인창(07 12-4): 들어가면 3장이 끝나고 곁가지는 여기까지.</summary>
        bool AltarConfirm(MapObject ex)
        {
            if (ex.to != "ruin_altar" || State.Has(Ch3.AltarSeen)) return false;
            StopPath();
            _pos = _lastSafe;
            string body = StoryDb.Text("ch3_confirm_altar_1", "안쪽 방으로 들어가면 3장이 끝난다.") + "\n" + StoryDb.Text("ch3_confirm_altar_2", "맡은 작은 의뢰는 여기까지다.");
            _menus.Ask(StoryDb.Text("ch3_area_altar", "빈 제단"), body, StoryDb.Text("ch3_confirm_altar_yes", "들어간다"), StoryDb.Text("ch3_confirm_altar_no", "아직"),
                       () => GameRoot.Instance.Travel(ex.to, ex.toX, ex.toY));
            if (DebugAutomation.Flag("-cdCh3Run")) GameRoot.Instance.Travel(ex.to, ex.toX, ex.toY);
            return true;
        }

        /// <summary>빈 제단(07 11-5, 전환점): 큰 홈 · 오르딘의 글씨 → "살아 있어." → 암전 → 문 밖.</summary>
        IEnumerator AltarScene3()
        {
            _busy = true;
            if (_mirel != null) { Destroy(_mirel.gameObject); _mirel = null; } // 각인대를 내려놓고 물러섬 — 장면은 글로
            yield return new WaitForSeconds(0.8f);
            yield return TalkCo("ch3_altar_1", "ch3_altar_2", "ch3_altar_3", "ch3_altar_4", "ch3_ordin_wall_1", "ch3_ordin_wall_2");
            yield return new WaitForSeconds(TalkAuto > 0f ? 0.3f : 1.2f);
            yield return TalkCo("ch3_altar_5", "ch3_altar_6", "ch3_altar_7", "ch3_altar_8", "ch3_altar_9", "ch3_altar_10");
            Ch3.SeeAltar(State);
            GameRoot.Instance.Save();
            _hud.SetDim(true);
            yield return new WaitForSeconds(0.8f);
            _hud.SetDim(false);
            _busy = false;
            GameRoot.Instance.Travel("red_tree", 20 + 5, 21 + 5); // 돌문 밖(숲 좌표는 안개 띠 5칸 포함)
        }

        /// <summary>3장 끝(07 11-6): 안개가 뿌리 높이까지 · 미렐의 나침반이 남쪽 → 장 끝 카드.</summary>
        IEnumerator OutScene3()
        {
            _busy = true;
            yield return new WaitForSeconds(0.8f);
            yield return TalkCo("ch3_out_1", "ch3_out_2", "ch3_out_3", "ch3_out_4");
            State.Flags.Add(Ch3.Ended);
            AudioManager.SfxOr("sfx_chapter_end", "sfx_quest_report", 0.8f);
            RefreshHud();
            GameRoot.Instance.Save();
            _busy = false;
            _hud.EndCard(StoryDb.Text("ch3_end_card_1", "3장 「붉은 나무 아래」 끝"), StoryDb.Text("ch3_end_card_2", "4장 「첫째 문」"), TalkAuto);
        }

        // ───────────────────────── 싸움 앞뒤 ─────────────────────────

        /// <summary>3장 첫 싸움 직전(07 9-1): "뒤로." / "네, 네! 기록할게요!"</summary>
        IEnumerator BeforeBattle3()
        {
            if (!Ch3.Following(State) || !State.Flags.Add("said:ch3_mirel_battle")) yield break;
            yield return TalkCo("ch3_mirel_battle_1", "ch3_mirel_battle_2");
        }

        /// <summary>필드로 돌아온 뒤 3장 싸움마다 이어지는 장면. true = 여기서 처리함.</summary>
        bool AfterBattle3(string encId, bool won)
        {
            if (!won || !Ch3.Active(State)) return false;
            switch (encId)
            {
                case "ch3_fight_roots": if (State.Flags.Add(Ch3.LeafSeen)) StartCoroutine(LeafScene3()); break;
                case "ch3_boss_statue": StartCoroutine(StatueAfter3()); break;
                case "ch3_fight_sheep":
                    RemoveThing(ThingById("sheep3"));
                    var lines = new List<string> { "sq3_sheep_pick_1" };
                    if (Ch3.Following(State)) lines.Add("sq3_sheep_pick_2");
                    _dlg.Play(lines, () => { Note("sq3_sheep_goal_return", "솜털이를 할멈에게", BannerKind.Progress); RefreshHud(); }, null, TalkAuto);
                    break;
                case "ch3_fight_path":
                    if (Ch3.Following(State) && State.Flags.Add("said:ch3_mirel_hook_r")) _dlg.Play(new[] { "ch3_mirel_hook_r", "ch3_mirel_hook_r2" }, null, null, TalkAuto);
                    break;
            }
            return false;
        }

        // ───────────────────────── 말 걸기 · 게시판 ─────────────────────────

        void TalkNpc3(Thing th)
        {
            var talk = Ch3.TalkTo(th.Id, State);
            if (talk.Lines.Count == 0) return;
            string ev = talk.Event;
            _dlg.Play(talk.Lines, () =>
            {
                if (ev == "rest")
                {
                    State.Rest();
                    AudioManager.SfxOr("sfx_sleep", "sfx_heal", 0.7f);
                    Note("ch3_dowin_rest", "모닥불에서 쉬었다. 체력 가득", BannerKind.Reward);
                }
                else if (ev == "gift:chain_ring") { State.GrantEquip("eq_acc_chain_ring"); AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.6f); Note("ch3_note_chain_ring", "물레 사슬 고리를 받았다", BannerKind.Item); }
                else if (ev == "gift:lunch") { State.GrantItem("use_lunchbox", 2); AudioManager.SfxOr("sfx_card_get", "sfx_victory", 0.6f); Note("ch3_note_lunch", "미나의 도시락 2개를 받았다", BannerKind.Item); }
                else if (ev != null && ev.StartsWith("side:", System.StringComparison.Ordinal) && Ch3.TakeSide(State, ev.Substring(5)))
                {
                    AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.6f);
                    Note("sq3_note_accept", "곁가지 의뢰를 맡았다", BannerKind.Accept);
                }
                else if (ev != null && ev.StartsWith("reward:", System.StringComparison.Ordinal))
                {
                    string note = Ch3.SideReward(State, ev.Substring(7));
                    if (note != null) { AudioManager.SfxOr("sfx_side_done", "sfx_victory", 0.6f); Note(note, "보상을 받았다", BannerKind.Reward); }
                }
                else if (ev != null && ev.StartsWith("shop:", System.StringComparison.Ordinal))
                    _shop.Open(ev.Substring(5), State, () => { RefreshHud(); GameRoot.Instance.Save(); });
                RefreshHud();
                GameRoot.Instance.Save();
            }, NpcName(th.Id), TalkAuto);
        }

        /// <summary>3장 게시판: 미렐의 의뢰서(받음) + 작은 의뢰 둘(07 4절).</summary>
        void OpenBoard3()
        {
            var rows = new List<FieldHud.BoardRow>();
            var quest = State.Quest ?? Ch3.Ruin();
            rows.Add(new FieldHud.BoardRow
            {
                Title = StoryDb.Text("ch3_sheet_title", quest.Title), Reward = StoryDb.Text("ch3_sheet_reward", "").Replace("보수: ", ""), State = "받음",
                Open = () =>
                {
                    string[] body = { StoryDb.Text("ch3_sheet_1"), StoryDb.Text("ch3_sheet_2"), StoryDb.Text("ch3_sheet_3") };
                    _hud.OpenSheet("붉은 나무 아래", StoryDb.Text("ch3_sheet_title", quest.Title), body, StoryDb.Text("ch3_sheet_reward", ""), "미렐 · 벨카나 각인원", true, null);
                }
            });
            foreach (var q in Ch3.Sides)
            {
                string id = q;
                bool on = State.Has(Ch3.On(id)), done = State.Has(Ch3.Done(id));
                rows.Add(new FieldHud.BoardRow
                {
                    Title = StoryDb.Text(id + "_title", id), Reward = StoryDb.Text(id + "_sheet_3", "").Replace("보수: ", ""),
                    State = done ? "끝남" : on ? "받음" : !Ch3.SidesOpen(State) ? "—" : null,
                    Open = () =>
                    {
                        string[] body = { StoryDb.Text(id + "_sheet_1", ""), StoryDb.Text(id + "_sheet_2", "") };
                        _hud.OpenSheet("작은 의뢰", StoryDb.Text(id + "_title", id), body, StoryDb.Text(id + "_sheet_3", ""), "모른힐 지부 게시판", on || done || !Ch3.SidesOpen(State), () =>
                        {
                            if (!Ch3.TakeSide(State, id)) return;
                            _hud.Stamp();
                            AudioManager.SfxOr("sfx_quest_accept", "sfx_commit", 0.8f);
                            Note("sq3_note_accept", "곁가지 의뢰를 맡았다", BannerKind.Accept);
                            RefreshHud();
                            GameRoot.Instance.Save();
                        });
                    }
                });
            }
            _boardRowsDebug = rows;
            _hud.OpenBoard("게시판", rows, OpenBoard3);
        }

        Ch1.Waypoint Ch3Waypoint()
        {
            var wp = Ch3.MainWaypoint(State);
            if (wp != null) return wp;
            foreach (var q in Ch3.Sides) { var w = Ch3.SideWaypoint(State, q); if (w != null) return w; }
            return null;
        }

        // ── 자동 검증용(-cdCh3Run): 클릭 없이 3장의 사건을 일으킨다 ──
        public bool Busy3 => _busy || (_dlg != null && _dlg.Active);
        public void DebugUseThing(string id) { var th = ThingById(id); if (th != null) { _pos = new Vector2(th.Data.x, th.Data.y + 1); Interact(th.Data.x, th.Data.y); } }
        public void DebugFight(string encId) { var f = FoeByEnc(encId); if (f != null && !_busy) StartCoroutine(Encounter(f)); }
        public void DebugExitTo(string map) { foreach (var kv in _exits) if (kv.Value.to == map) { GameRoot.Instance.Travel(kv.Value.to, kv.Value.toX, kv.Value.toY); return; } }
    }
}
