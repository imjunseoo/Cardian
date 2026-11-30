using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 카드 시험장(사용자 11-30 "테스트 씬 하나 만들어서, 게임 안에서 접근해 테스트"): 일시정지(Esc) → [카드 시험장].
    /// 카드 32장으로 덱 짜기 · 상대 무리 고르기 · 아티팩트 켜고 끄기 → [시험 시작].
    /// 시험 전투는 보상·벌칙·저장이 없다(HP·덱·소지품·탑 진행 그대로). 끝나거나 Esc로 그만두면 이 창으로 돌아온다.
    /// 고른 구성은 게임을 끌 때까지 남는다.
    /// </summary>
    public sealed class TestArenaPanel : MonoBehaviour
    {
        public const int MinDeck = 3, MaxDeck = 40;
        static readonly CardTree[] TreeOrder = { CardTree.Common, CardTree.Warrior, CardTree.Arcane, CardTree.Chain };
        static readonly string[] TreeTitle = { "공용", "전사", "마력", "사슬" };
        static readonly char[] TreeCol = { '6', 'm', 'B', 'r' };

        // 고른 구성(다시 열어도 그대로)
        static List<string> _deck;
        static int _enc = -1;
        static readonly HashSet<string> _arts = new HashSet<string>();
        static bool _autoStarted;

        RectTransform _root, _box, _panel, _cardInfo, _artInfo;
        readonly Dictionary<string, TextMeshProUGUI> _counts = new Dictionary<string, TextMeshProUGUI>();
        readonly Dictionary<string, Image> _artIcons = new Dictionary<string, Image>(), _artBacks = new Dictionary<string, Image>();
        TextMeshProUGUI _deckLine, _encTitle, _encFoes, _encIndex, _gearLine;
        GameState _s;
        int _openFrame;

        public bool IsOpen => _box != null;
        /// <summary>[시험 시작]: 덱 · 상대 · 장비(낀 장비 + 켠 아티팩트).</summary>
        public Action<List<string>, EncounterDef, HeroGear> StartRequested;

        public static TestArenaPanel Create(RectTransform parent)
        {
            var rt = Ui.Rect("TestArena", parent).Place(0, 0, Layout.UiW, Layout.UiH);
            var p = rt.gameObject.AddComponent<TestArenaPanel>();
            p._root = rt;
            return p;
        }

        public void Close()
        {
            if (_box != null) Destroy(_box.gameObject);
            _box = null;
            _counts.Clear(); _artIcons.Clear(); _artBacks.Clear();
            _openFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen || Time.frameCount == _openFrame) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { AudioManager.SfxOr("sfx_menu_close", "sfx_ui_click", 0.6f); Close(); }
        }

        // ───────────── 열기 ─────────────

        public void Open(GameState s)
        {
            Close();
            _s = s;
            Seed();
            _openFrame = Time.frameCount;
            _root.SetAsLastSibling();
            _box = Ui.Rect("Box", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            Ui.Image(_box, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.6f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            _panel = Ui.Panel(_box, "Panel", dark: true, raycast: true).rectTransform.Place(16, 10, 928, 520);
            var p = _panel;
            T(p, "카드 시험장", Ui.Big, 'h', 16, 10, 300, 16);
            T(p, "보상·벌칙 없음 — HP·덱·소지품·탑 진행은 그대로 · 싸움 중 Esc = 그만두기 · 이 창 닫기 = Esc", Ui.Tiny, '5', 16, 28, 600, 10);

            BuildCards(p);
            BuildFoes(p);
            BuildArtifacts(p);
            B(p, "시험 시작", 600, 474, 200, 34, Go, Ui.Big);
            B(p, "닫기", 808, 474, 104, 34, () => { AudioManager.SfxOr("sfx_menu_close", "sfx_ui_click", 0.6f); Close(); });
            Refresh();
            AudioManager.SfxOr("sfx_menu_open", "sfx_ui_click", 0.6f);
            if (DebugAutomation.Flag("-cdArenaStart") && !_autoStarted) { _autoStarted = true; StartCoroutine(AutoStart()); }
        }

        System.Collections.IEnumerator AutoStart()
        {
            yield return new WaitForSeconds(1.2f);
            if (IsOpen) Go();
        }

        /// <summary>처음 열 때: 지금 덱 · 숲 무리(캡처: -cdArenaDeck a,b… · -cdArenaEnc id · -cdArenaArts a,b…).</summary>
        void Seed()
        {
            if (_deck == null)
            {
                var d = DebugAutomation.Arg("-cdArenaDeck");
                _deck = d != null ? d.Split(',').Where(id => Cards.Get(id) != null).ToList() : CurrentDeck();
                if (DebugAutomation.Arg("-cdArenaArts") is string a) foreach (var id in a.Split(',')) if (Artifacts.Get(id) != null) _arts.Add(id);
            }
            if (_enc < 0)
            {
                string want = DebugAutomation.Arg("-cdArenaEnc") ?? Encounters.ForestMix.Id;
                _enc = Math.Max(0, Array.FindIndex(Encounters.All, e => e.Id == want));
            }
        }

        List<string> CurrentDeck() => new List<string>(_s.Run != null ? Tower.Deck(_s) : _s.Deck);

        // ───────────── 카드(왼쪽) ─────────────

        void BuildCards(RectTransform p)
        {
            for (int t = 0; t < TreeOrder.Length; t++)
            {
                int x = 16 + t * 142, y = 64;
                T(p, TreeTitle[t], Ui.Small, TreeCol[t], x, 46, 140, 14);
                foreach (var c in Cards.All.Where(c => c.Tree == TreeOrder[t]).OrderBy(c => c.Rarity))
                {
                    var d = c;
                    B(p, "-", x, y, 18, 18, () => Change(d.Id, -1), Ui.Small);
                    var hit = Hit(p, x + 20, y, 86, 18, () => Change(d.Id, +1), () => Change(d.Id, -1), on => { if (on) ShowCard(d); });
                    T(hit, d.Name, Ui.Small, Rarity.Col(d.Rarity), 2, 2, 84, 14);
                    _counts[d.Id] = T(p, "0", Ui.Small, '5', x + 104, y + 2, 16, 14, TextAlignmentOptions.Midline);
                    B(p, "+", x + 122, y, 18, 18, () => Change(d.Id, +1), Ui.Small);
                    y += 21;
                }
            }
            string[] names = { "지금 덱", "전사 세트", "마력 세트", "사슬 세트", "비우기" };
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                B(p, names[i], 16 + i * 114, 262, 110, 22, () => Preset(k));
            }
            _deckLine = T(p, "", Ui.Small, '7', 16, 290, 568, 14);
            _cardInfo = Ui.Panel(p, "CardInfo", dark: true).rectTransform.Place(16, 310, 568, 196);
            ShowCard(null);
        }

        void Change(string id, int by)
        {
            if (by > 0 && _deck.Count >= MaxDeck) { Toast($"덱은 {MaxDeck}장까지"); return; }
            if (by > 0) _deck.Add(id);
            else if (!_deck.Remove(id)) return;
            AudioManager.SfxOr("sfx_ui_click", null, 0.4f);
            Refresh();
        }

        /// <summary>0 지금 덱 · 1~3 갈래 세트(그 갈래 카드 전부: 노말·희귀 2장, 영웅·전설 1장 + 막기·응급약·패링 1장씩) · 4 비우기.</summary>
        void Preset(int k)
        {
            if (k == 0) _deck = CurrentDeck();
            else if (k == 4) _deck.Clear();
            else
            {
                var tree = TreeOrder[k];
                _deck = new List<string>();
                foreach (var c in Cards.All.Where(c => c.Tree == tree).OrderBy(c => c.Rarity))
                    for (int n = c.Rarity <= 1 ? 2 : 1; n > 0; n--) _deck.Add(c.Id);
                _deck.AddRange(new[] { "guard", "potion", "parry" });
            }
            AudioManager.SfxOr("sfx_ui_click", null, 0.5f);
            Refresh();
        }

        void ShowCard(CardDef d)
        {
            for (int i = _cardInfo.childCount - 1; i >= 0; i--) Destroy(_cardInfo.GetChild(i).gameObject);
            if (d == null)
            {
                T(_cardInfo, "카드 이름에 마우스를 올리면 설명이 여기에 · 클릭 +1 · 우클릭 -1", Ui.Small, '5', 12, 12, 540, 14);
                return;
            }
            var cw = CardWidget.Create(_cardInfo, d, null, 10, 10);
            var cg = cw.GetComponent<CanvasGroup>();
            if (cg != null) { cg.blocksRaycasts = false; cg.interactable = false; }
            Destroy(cw);
            T(_cardInfo, d.Name, Ui.Big, Rarity.Col(d.Rarity), 94, 10, 460, 16);
            T(_cardInfo, $"{Rarity.Name(d.Rarity)} · {d.TreeName}{Tags(d)}", Ui.Small, '6', 94, 30, 460, 14);
            T(_cardInfo, CardText.Get(d).Long, Ui.Small, '7', 94, 50, 462, 140, TextAlignmentOptions.TopLeft, wrap: true);
        }

        static string Tags(CardDef d)
        {
            var l = new List<string>();
            if (d.Magic) l.Add("마법");
            if (d.Sword) l.Add("[검술]");
            if (d.Resonance) l.Add("[공명]");
            if (d.Tool) l.Add("[도구]");
            return l.Count > 0 ? " · " + string.Join(" ", l) : "";
        }

        // ───────────── 상대(오른쪽 위) ─────────────

        void BuildFoes(RectTransform p)
        {
            T(p, "상대", Ui.Small, 'h', 600, 46, 100, 14);
            _encIndex = T(p, "", Ui.Tiny, '5', 812, 48, 100, 10, TextAlignmentOptions.MidlineRight);
            B(p, "<", 600, 64, 26, 22, () => Cycle(-1));
            _encTitle = T(p, "", Ui.Small, '7', 630, 68, 252, 14, TextAlignmentOptions.Midline);
            B(p, ">", 886, 64, 26, 22, () => Cycle(+1));
            _encFoes = T(p, "", Ui.Small, '6', 604, 92, 308, 52, TextAlignmentOptions.TopLeft, wrap: true);
        }

        void Cycle(int by)
        {
            int n = Encounters.All.Length;
            _enc = ((_enc + by) % n + n) % n;
            AudioManager.SfxOr("sfx_ui_click", null, 0.5f);
            Refresh();
        }

        // ───────────── 아티팩트(오른쪽 가운데) ─────────────

        void BuildArtifacts(RectTransform p)
        {
            T(p, "아티팩트 — 클릭으로 켜고 끄기", Ui.Small, 'h', 600, 150, 312, 14);
            var all = Artifacts.All;
            for (int i = 0; i < all.Length; i++)
            {
                var a = all[i];
                int x = 600 + (i % 6) * 52, y = 168 + (i / 6) * 48;
                var back = Ui.Image(p, "Art", Placeholder.White(), Color.clear, raycast: true);
                back.rectTransform.Place(x, y, 50, 46);
                var c = back.gameObject.AddComponent<UiClick>();
                c.Left = () => Toggle(a.Id);
                c.Hover = on => { if (on) ShowArt(a); };
                _artBacks[a.Id] = back;
                _artIcons[a.Id] = LootPanel.Icon(back.rectTransform, LootPanel.RelicArt(a.Id), 0, 0, 50, 46);
            }
            _artInfo = Ui.Rect("ArtInfo", p).Place(600, 316, 312, 62);
            ShowArt(null);
            B(p, "모두 끄기", 600, 382, 100, 20, () => { _arts.Clear(); Refresh(); }, Ui.Small);
            B(p, "모두 켜기", 704, 382, 100, 20, () => { foreach (var a in Artifacts.All) _arts.Add(a.Id); Refresh(); }, Ui.Small);
            _gearLine = T(p, "", Ui.Small, '7', 600, 410, 312, 56, TextAlignmentOptions.TopLeft, wrap: true);
        }

        void Toggle(string id)
        {
            if (!_arts.Remove(id)) _arts.Add(id);
            AudioManager.SfxOr("sfx_ui_click", null, 0.5f);
            Refresh();
        }

        void ShowArt(ArtifactDef a)
        {
            for (int i = _artInfo.childCount - 1; i >= 0; i--) Destroy(_artInfo.GetChild(i).gameObject);
            if (a == null) { T(_artInfo, "아이콘에 마우스를 올리면 설명", Ui.Small, '5', 4, 4, 304, 14); return; }
            T(_artInfo, $"{a.Name}  ({Rarity.Name(a.Rarity)})", Ui.Small, Rarity.Col(a.Rarity), 4, 2, 304, 14);
            T(_artInfo, a.Desc, Ui.Small, '6', 4, 20, 304, 40, TextAlignmentOptions.TopLeft, wrap: true);
        }

        /// <summary>낀 장비(+리에트 기본 치명타) + 켠 아티팩트.</summary>
        HeroGear Gear()
        {
            var g = _s.WornGear;
            g.Add(Tower.GearOf(_arts));
            return g;
        }

        // ───────────── 갱신 · 시작 ─────────────

        void Refresh()
        {
            if (!IsOpen) return;
            foreach (var kv in _counts)
            {
                int n = _deck.Count(id => id == kv.Key);
                kv.Value.text = n.ToString();
                kv.Value.color = Palette.K(n > 0 ? 'h' : '4');
            }
            var per = new int[4];
            foreach (var id in _deck) { var c = Cards.Get(id); if (c != null) per[(int)c.Tree]++; }
            string trees = string.Join(" · ", Enumerable.Range(0, 4).Where(t => per[(int)TreeOrder[t]] > 0).Select(t => $"{TreeTitle[t]} {per[(int)TreeOrder[t]]}"));
            _deckLine.text = _deck.Count < MinDeck ? $"덱 {_deck.Count}장 — {MinDeck}장 이상 넣어야 시작할 수 있어요"
                                                   : $"덱 {_deck.Count}장" + (trees.Length > 0 ? " — " + trees : "");
            _deckLine.color = Palette.K(_deck.Count < MinDeck ? 'm' : '7');

            var e = Encounters.All[_enc];
            _encIndex.text = $"{_enc + 1} / {Encounters.All.Length}";
            _encTitle.text = e.Title;
            _encFoes.text = string.Join("\n", e.Foes.Select(f => $"{BattleUi.EnemyName(f)} — HP {f.MaxHp} · 공격 {f.AtkMin}~{f.AtkMax}"));

            foreach (var a in Artifacts.All)
            {
                bool on = _arts.Contains(a.Id);
                _artBacks[a.Id].color = (Color)Palette.A(Rarity.Col(a.Rarity), on ? 0.5f : 0.08f);
                _artIcons[a.Id].color = new Color(1, 1, 1, on ? 1f : 0.35f);
            }
            var g = Gear();
            var parts = new List<string> { $"최대 HP {Stats.HeroMaxHp + g.MaxHp}", $"공격력 +{g.Atk}", $"마력 +{g.Magic}", $"치명타 {g.CritChance}%(피해 +{g.CritDamage}%)" };
            if (g.DmgReduce > 0) parts.Add($"받는 피해 -{g.DmgReduce}");
            if (g.Block > 0) parts.Add($"막기 카드 방어도 +{g.Block}");
            if (g.TurnBlock > 0) parts.Add($"매 턴 방어도 {g.TurnBlock}");
            if (g.BattleBlock > 0) parts.Add($"첫 턴 방어도 {g.BattleBlock}");
            if (g.ChainFlat > 0) parts.Add($"사슬 피해 +{g.ChainFlat}");
            if (g.ClashTime != 0f) parts.Add($"경합 시간 {(g.ClashTime > 0 ? "+" : "")}{g.ClashTime:0.#}초");
            _gearLine.text = $"아티팩트 {_arts.Count}개 켬 (낀 장비 포함)\n" + string.Join(" · ", parts);
        }

        void Go()
        {
            if (_deck.Count < MinDeck) { Toast($"{MinDeck}장 이상 넣어 주세요"); return; }
            var deck = new List<string>(_deck);
            var enc = Encounters.All[_enc];
            var g = Gear();
            AudioManager.SfxOr("sfx_battle_start", "sfx_ui_click", 0.7f);
            Close();
            StartRequested?.Invoke(deck, enc, g);
        }

        void Toast(string s)
        {
            if (_deckLine == null) return;
            _deckLine.text = s;
            _deckLine.color = Palette.K('m');
            AudioManager.SfxOr("sfx_ui_error", "sfx_ui_click", 0.6f);
        }

        // ───────────── 만들기 도구 ─────────────

        static TextMeshProUGUI T(RectTransform p, string s, float size, char col, int x, int y, int w, int h, TextAlignmentOptions a = TextAlignmentOptions.MidlineLeft, bool wrap = false)
        {
            var t = Ui.Text(p, "T", s, size, Palette.K(col), a, wrap);
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        static void B(RectTransform p, string label, int x, int y, int w, int h, Action click, float size = Ui.Small)
        {
            var b = Ui.Button(p, "Btn", label, () => click?.Invoke(), fontSize: size);
            b.GetComponent<RectTransform>().Place(x, y, w, h);
        }

        static RectTransform Hit(RectTransform p, int x, int y, int w, int h, Action left, Action right, Action<bool> hover)
        {
            var img = Ui.Image(p, "Hit", Placeholder.White(), new Color(1, 1, 1, 0.04f), raycast: true);
            img.rectTransform.Place(x, y, w, h);
            var c = img.gameObject.AddComponent<UiClick>();
            c.Left = left; c.Right = right; c.Hover = hover;
            return img.rectTransform;
        }
    }
}
