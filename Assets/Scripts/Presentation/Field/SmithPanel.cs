using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 토르벤의 대장간(사용자 11-30 "대장간과 카드 가게를 동시에", GDD_TOWER 3단계).
    /// [제작] 은화 + 보관함 유실물로 새 장비(마력 장비는 여기서만) · [강화] 무기마다 +1~+5(공격력 무기 = 공격력, 마력 무기 = 마력).
    /// 임시 UI — 그림·배치는 UI 세션이 다듬는다. Esc · 우클릭 · [닫기]로 닫는다.
    /// </summary>
    public sealed class SmithPanel : MonoBehaviour
    {
        RectTransform _root, _box, _panel, _rows;
        TextMeshProUGUI _silver, _note;
        Image _coin;
        Button _tabCraft, _tabUp;
        TextMeshProUGUI _tabCraftL, _tabUpL;
        GameState _s;
        Action _changed;
        int _tab, _openFrame;
        float _noteUntil;

        public bool IsOpen => _box != null;

        public static SmithPanel Create(RectTransform parent)
        {
            var rt = Ui.Rect("Smith", parent).Place(0, 0, Layout.UiW, Layout.UiH);
            var p = rt.gameObject.AddComponent<SmithPanel>();
            p._root = rt;
            return p;
        }

        public void Open(GameState s, Action changed, int tab = 0)
        {
            Close();
            _s = s; _changed = changed; _tab = tab;
            _openFrame = Time.frameCount;
            _root.SetAsLastSibling();
            _box = Ui.Rect("Box", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            var dim = Ui.Image(_box, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.6f), raycast: true);
            dim.rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            dim.gameObject.AddComponent<UiClick>().Right = Close;
            var sp = GameAssets.Instance.UiSprite("ui_dialog");
            var img = sp != null ? Ui.Image(_box, "Panel", sp) : Ui.Panel(_box, "Panel", dark: true);
            img.raycastTarget = true;
            img.gameObject.AddComponent<UiClick>().Right = Close;
            _panel = img.rectTransform.Place(130, 66, 700, 460); // UI_SPEC 16-7(검수 #18 W1: 초상 HUD를 덮지 않게)
            MenuKit.T(_panel, "토르벤의 대장간", Ui.Big, '7', 16, 14, 300, 14); // W8: 가게 이름처럼 7
            _silver = MenuKit.T(_panel, "", Ui.Big, '7', 480, 14, 204, 14, TextAlignmentOptions.MidlineRight);
            _coin = Ui.Image(_panel, "Coin", GameAssets.Instance.Icon("coin"));
            _coin.enabled = _coin.sprite != null;
            _tabCraft = MenuKit.Btn(_panel, "제작", 16, 38, 96, 22, () => SetTab(0), Ui.Small, out _tabCraftL);
            _tabUp = MenuKit.Btn(_panel, "무기 강화", 116, 38, 96, 22, () => SetTab(1), Ui.Small, out _tabUpL);
            Ui.Image(_panel, "Line", Placeholder.White(), (Color)Palette.K('3')).rectTransform.Place(16, 66, 668, 1);
            _rows = Ui.Rect("Rows", _panel).Place(0, 0, 700, 460);
            _note = MenuKit.T(_panel, "", Ui.Small, 'w', 16, 428, 440, 12);
            MenuKit.Btn(_panel, "닫기", 580, 420, 104, 28, Close, Ui.Big, out _);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
            Rebuild();
        }

        public void Close()
        {
            if (_box != null) Destroy(_box.gameObject);
            _box = null;
            _openFrame = Time.frameCount;
        }

        void Update()
        {
            if (!IsOpen) return;
            if (_note != null && _noteUntil > 0f && Time.unscaledTime > _noteUntil) { _note.text = ""; _noteUntil = 0f; }
            if (Time.frameCount == _openFrame) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { AudioManager.SfxOr("sfx_menu_close", "sfx_ui_click", 0.6f); Close(); }
        }

        void SetTab(int t)
        {
            if (_tab == t) return;
            _tab = t;
            AudioManager.Sfx("sfx_ui_click", 0.6f);
            Rebuild();
        }

        void Note(string s, char col)
        {
            _note.text = s;
            _note.color = Palette.K(col);
            _noteUntil = Time.unscaledTime + 2.5f;
        }

        static void Tab(Button b, TextMeshProUGUI l, bool on)
        {
            if (l != null) l.color = Palette.K(on ? 'W' : '7');
            var sp = GameAssets.Instance.UiSprite("ui_button", on ? "ui_button/hover" : "ui_button/normal", "ui_button");
            if (sp != null) b.GetComponent<Image>().sprite = sp;
        }

        /// <summary>줄 값: coin 아이콘 (470, y+16) + 글 (488, y+18, 62, 12)(W4).</summary>
        void Price(int y, string text, char col)
        {
            var c = Ui.Image(_rows, "Coin", GameAssets.Instance.Icon("coin"));
            c.enabled = c.sprite != null;
            if (c.enabled) Ui.PlaceSprite(c, 470, y + 16, 16, 16);
            MenuKit.T(_rows, text, Ui.Small, col, 488, y + 18, 62, 12);
        }

        static string Hex(char k) => "#" + ColorUtility.ToHtmlStringRGB((Color)Palette.K(k));

        void Rebuild()
        {
            MenuKit.Clear(_rows);
            // W4: 가게처럼 coin 아이콘 + "120닢"(오른쪽 끝 684)
            string sv = $"{_s.Silver}닢";
            _silver.text = sv;
            int sw = Mathf.CeilToInt(_silver.GetPreferredValues(sv).x);
            _silver.rectTransform.Place(684 - sw - 2, 14, sw + 2, 14);
            if (_coin.enabled) Ui.PlaceSprite(_coin, 684 - sw - 20, 12, 16, 16);
            // W3: 고른 탭 = hover 그림 + 글 W, 나머지 = normal + 7(16-0)
            Tab(_tabCraft, _tabCraftL, _tab == 0);
            Tab(_tabUp, _tabUpL, _tab == 1);
            if (_tab == 0) BuildCraft(); else BuildUpgrade();
        }

        // ───────────── 제작 ─────────────

        void BuildCraft()
        {
            MenuKit.T(_rows, "재료는 마을 보관함의 유실물(탑에서 들고 나온 것) · 마력 = 마법 공격 피해 +", Ui.Tiny, '5', 224, 44, 460, 10);
            for (int r = 0; r < Forge.Recipes.Length; r++)
            {
                var rc = Forge.Recipes[r];
                var e = Items.Equip(rc.Equip);
                if (e == null) continue;
                int y = 72 + 68 * r;
                bool owned = _s.OwnedEquip(e.Id) > 0;
                string block = Forge.CraftBlock(_s, rc);
                MenuKit.Cell(_rows, "normal", 16, y + 4, 52, MenuKit.EquipArt(e.Layer, e.Slot));
                string kind = e.Slot == EquipSlot.Weapon ? "무기" : e.Slot == EquipSlot.Coat ? "코트" : "장신구";
                var nt = MenuKit.T(_rows, e.Name, Ui.Big, owned ? '5' : '7', 78, y + 4, 240, 14);
                MenuKit.T(_rows, kind, Ui.Tiny, '5', 78 + Mathf.CeilToInt(nt.GetPreferredValues(e.Name).x) + 6, y + 7, 60, 10);
                MenuKit.T(_rows, e.Effect, Ui.Small, '6', 78, y + 22, 300, 12); // W2: 빨강은 모자람·안 됨에만
                var parts = new List<string>();
                for (int i = 0; i < rc.Loot.Length; i++)
                {
                    var l = Loot.Get(rc.Loot[i]);
                    int have = Forge.Have(_s, rc.Loot[i]);
                    parts.Add($"<color={Hex(have >= rc.Count[i] ? '7' : 'm')}>{(l != null ? l.Name : rc.Loot[i])} {have}/{rc.Count[i]}</color>");
                }
                MenuKit.T(_rows, "재료: " + string.Join(" · ", parts), Ui.Small, '6', 78, y + 38, 380, 12);
                Price(y, $"{rc.Silver}닢", _s.Silver >= rc.Silver ? '7' : 'm');
                var recipe = rc;
                var b = MenuKit.Btn(_rows, owned ? "가짐" : "만들기", 564, y + 12, 120, 28, () => Craft(recipe), Ui.Big, out var bl);
                MenuKit.SetBtn(b, bl, block == null);
                if (!owned && block != null) MenuKit.T(_rows, block, Ui.Tiny, '5', 564, y + 44, 120, 10, TextAlignmentOptions.Midline);
                if (r < Forge.Recipes.Length - 1) Ui.Image(_rows, "Sep", Placeholder.White(), (Color)Palette.K('2')).rectTransform.Place(16, y + 64, 668, 1);
            }
        }

        void Craft(Recipe rc)
        {
            var e = Items.Equip(rc.Equip);
            if (!Forge.Craft(_s, rc)) { AudioManager.SfxOr("sfx_buy_fail", "sfx_clash_fail", 0.5f); Note(Forge.CraftBlock(_s, rc) ?? "만들 수 없어요", 'm'); return; }
            AudioManager.SfxOr("sfx_anvil", "sfx_buy", 0.8f);
            Note($"만들었다: {e.Name} — Tab 장비에서 낄 수 있다", 'w');
            _changed?.Invoke();
            Rebuild();
        }

        // ───────────── 무기 강화 ─────────────

        void BuildUpgrade()
        {
            MenuKit.T(_rows, $"무기마다 +{Forge.MaxLevel}까지 · 공격력 무기는 공격력, 마력이 더 큰 무기는 마력이 1씩 올라요", Ui.Tiny, '5', 224, 44, 460, 10);
            var seen = new HashSet<string>();
            int r = 0;
            foreach (var id in _s.EquipOwned)
            {
                var e = Items.Equip(id);
                if (e == null || e.Slot != EquipSlot.Weapon || !seen.Add(id)) continue;
                int y = 72 + 68 * r++;
                int lv = Forge.Level(_s, id);
                bool magic = Forge.MagicWeapon(e);
                string stat = magic ? "마력" : "공격력";
                MenuKit.Cell(_rows, "normal", 16, y + 4, 52, MenuKit.EquipArt(e.Layer, e.Slot));
                MenuKit.T(_rows, Forge.NameOf(_s, id) + (_s.Weapon == id ? "  (끼고 있음)" : ""), Ui.Big, '7', 78, y + 4, 380, 14);
                int baseV = magic ? e.Magic : e.Atk;
                MenuKit.T(_rows, $"지금 {stat} +{baseV + lv}  (장비 {baseV} + 강화 {lv})", Ui.Small, '7', 78, y + 22, 380, 12); // W2
                MenuKit.T(_rows, $"강화 {lv}/{Forge.MaxLevel}", Ui.Small, 'h', 78, y + 38, 120, 12);
                string block = Forge.UpgradeBlock(_s, id);
                if (lv < Forge.MaxLevel)
                {
                    MenuKit.T(_rows, $"다음 +{lv + 1}: {stat} +1", Ui.Small, '6', 200, y + 38, 260, 12);
                    Price(y, $"{Forge.NextCost(_s, id)}닢", _s.Silver >= Forge.NextCost(_s, id) ? '7' : 'm');
                }
                else MenuKit.T(_rows, "다 벼렸어요", Ui.Small, '5', 200, y + 38, 260, 12); // W6
                var wid = id;
                var b = MenuKit.Btn(_rows, lv >= Forge.MaxLevel ? "최고" : "강화", 564, y + 12, 120, 28, () => Upgrade(wid), Ui.Big, out var bl);
                MenuKit.SetBtn(b, bl, block == null);
                if (block != null && lv < Forge.MaxLevel) MenuKit.T(_rows, block, Ui.Tiny, '5', 564, y + 44, 120, 10, TextAlignmentOptions.Midline);
                Ui.Image(_rows, "Sep", Placeholder.White(), (Color)Palette.K('2')).rectTransform.Place(16, y + 64, 668, 1);
                if (r >= 5) break;
            }
        }

        void Upgrade(string id)
        {
            if (!Forge.Upgrade(_s, id)) { AudioManager.SfxOr("sfx_buy_fail", "sfx_clash_fail", 0.5f); Note(Forge.UpgradeBlock(_s, id) ?? "강화할 수 없어요", 'm'); return; }
            AudioManager.SfxOr("sfx_anvil", "sfx_buy", 0.8f);
            Note($"벼렸다: {Forge.NameOf(_s, id)}", 'w');
            _changed?.Invoke();
            Rebuild();
        }
    }
}
