using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 전투 가방(UI_SPEC 16-4): 손패 패널 머리띠의 [가방] 버튼 → 손패 위로 목록. 카드 칸을 안 쓰고 한 턴에 하나, 쓴 턴엔 잠김.
    /// 덩굴 감은 돌은 지목 모드(적 클릭 = 던짐, Esc·우클릭 = 그만, 잠기지 않음). 효과 적용·연출은 Use(BattleDirector)가 맡는다.
    /// </summary>
    public sealed class BattleBag : MonoBehaviour
    {
        /// <summary>쓰기: (소모품, 적 번호 또는 -1). BattleDirector가 넣는다.</summary>
        public Action<ConsumableDef, int> Use;
        public bool Visible { get; private set; }
        /// <summary>덩굴 감은 돌을 던질 적을 고르는 중.</summary>
        public bool Aiming => _aim != null;

        RectTransform _a, _list, _tip, _aimNote;
        Button _btn;
        Image _icon;
        TextMeshProUGUI _count, _aimText;
        BattleUi _ui;
        BattleModel _m;
        ConsumableDef _aim;
        bool _open;
        GameAssets A => GameAssets.Instance;
        static GameState S => GameRoot.Instance != null ? GameRoot.Instance.State : null;

        public static BattleBag Create(RectTransform inventory, RectTransform root, BattleUi ui)
        {
            var b = inventory.gameObject.AddComponent<BattleBag>();
            b._a = inventory; b._ui = ui;
            b._btn = Ui.Button(inventory, "BagBtn", "", b.Toggle, "ui_button", Ui.Small);
            b._btn.GetComponent<RectTransform>().Place(206, 4, 28, 20);
            b._icon = Ui.Image(b._btn.transform, "Icon", b.A.Icon("bag"));
            Ui.PlaceSprite(b._icon, 6, 1, 16, 16);
            b._count = MenuKit.T(inventory, "", Ui.Tiny, '7', 218, 14, 14, 10, TextAlignmentOptions.MidlineRight);
            Ui.Outline4(b._count);
            var hover = b._btn.gameObject.AddComponent<UiClick>();
            hover.Hover = on => b.ShowTip(on ? (b.Locked ? null : (ConsumableDef)null) : null, on && b.Locked, on);
            b._list = Ui.Rect("BagList", inventory).Place(0, 0, 240, 300);
            b._tip = Ui.Rect("BagTip", inventory).Place(0, 0, 240, 300);
            b._aimNote = Ui.Rect("BagAim", root).Place(0, 0, Layout.UiW, Layout.UiH);
            b._aimText = MenuKit.T(b._aimNote, "던질 적을 고르세요 · Esc: 그만", Ui.Tiny, '7', 240, 40, 720, 10, TextAlignmentOptions.Midline);
            Ui.Outline4(b._aimText);
            b._aimNote.gameObject.SetActive(false);
            b.SetShown(false);
            return b;
        }

        bool Locked => _m != null && _m.ItemUsed;

        /// <summary>싸움 시작: 전투에서 쓸 수 있는 것이 하나라도 있으면 그 싸움 내내 보임(16-4).</summary>
        public void Bind(BattleModel m)
        {
            _m = m;
            _aim = null; _open = false;
            var s = S;
            SetShown(s != null && s.BattleItems().Count > 0);
            Refresh();
        }

        void SetShown(bool on)
        {
            Visible = on;
            _btn.gameObject.SetActive(on);
            _count.gameObject.SetActive(on);
            if (!on) { _list.gameObject.SetActive(false); _tip.gameObject.SetActive(false); _aimNote.gameObject.SetActive(false); }
        }

        public void Refresh()
        {
            if (!Visible || _m == null) return;
            var items = S.BattleItems();
            int total = 0;
            foreach (var d in items) total += S.ItemCount(d.Id);
            bool plan = _m.Phase == Phase.Plan && _ui.PlanEnabled;
            bool locked = Locked;
            _btn.interactable = plan && !locked && total > 0;
            _icon.sprite = locked ? A.Icon("lock") : A.Icon("bag");
            if (_icon.sprite != null) Ui.PlaceSprite(_icon, 6, 1, 16, 16);
            _icon.enabled = _icon.sprite != null;
            var dis = A.UiSprite("ui_button", "ui_button/disabled");
            if (locked && dis != null) _btn.GetComponent<Image>().sprite = dis;
            else { var n = A.UiSprite("ui_button", "ui_button/normal", "ui_button"); if (n != null) _btn.GetComponent<Image>().sprite = n; }
            _count.text = total > 0 && !locked ? total.ToString() : "";
            _count.color = Palette.K(_btn.interactable ? '7' : '4');
            if (_open && (!plan || locked)) Close();
            if (_open) DrawList(items);
        }

        void Toggle()
        {
            if (Locked) { AudioManager.SfxOr("sfx_ui_error", "sfx_card_return", 0.4f); return; }
            if (_open) { Close(); return; }
            if (!_btn.interactable) return;
            _open = true;
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.6f);
            DrawList(S.BattleItems());
        }

        void Close()
        {
            _open = false;
            _list.gameObject.SetActive(false);
            _tip.gameObject.SetActive(false);
        }

        void DrawList(List<ConsumableDef> items)
        {
            MenuKit.Clear(_list);
            _list.gameObject.SetActive(true);
            _list.SetAsLastSibling(); _tip.SetAsLastSibling();
            int n = Mathf.Min(4, items.Count);
            var bg = MenuKit.Panel(_list, "Box", "ui_panel_inventory", 8, 26, 224, 36 + 40 * n);
            bg.raycastTarget = true;
            bg.gameObject.AddComponent<UiClick>().Right = Close;
            MenuKit.T(_list, "가방", Ui.Big, '7', 18, 31, 100, 14);
            MenuKit.T(_list, "Esc·우클릭: 닫기", Ui.Tiny, '8', 120, 32, 104, 12, TextAlignmentOptions.MidlineRight);
            for (int i = 0; i < n; i++)
            {
                var d = items[i];
                int y = 54 + 40 * i;
                string why = _m.ItemBlock(d);
                var row = Ui.Image(_list, "Row", Placeholder.White(), new Color(0, 0, 0, 0), raycast: true);
                row.rectTransform.Place(12, y, 216, 38);
                var art = MenuKit.ItemArt(d.Layer);
                if (art != null) Ui.PlaceSprite(Ui.Image(_list, "Art", art), 14, y + 3, 32, 32);
                var name = MenuKit.T(_list, d.Name, Ui.Small, why == null ? '7' : '4', 50, y + 5, 120, 12);
                MenuKit.T(_list, "×" + S.ItemCount(d.Id), Ui.Small, '7', 176, y + 5, 48, 12, TextAlignmentOptions.MidlineRight);
                MenuKit.T(_list, why ?? d.Effect, Ui.Tiny, why == null ? '5' : 'm', 50, y + 21, 174, 10);
                var c = row.gameObject.AddComponent<UiClick>();
                var dd = d;
                c.Left = () => Pick(dd);
                c.Right = Close;
                c.Hover = on =>
                {
                    if (row == null) return;
                    row.color = on ? (Color)Palette.K('a') : new Color(0, 0, 0, 0);
                    name.color = Palette.K(why != null ? '4' : on ? 'B' : '7');
                    ShowTip(dd, false, on);
                };
            }
        }

        void Pick(ConsumableDef d)
        {
            string why = _m.ItemBlock(d);
            if (why != null) { AudioManager.SfxOr("sfx_ui_error", "sfx_card_return", 0.4f); return; }
            Close();
            if (d.Use == UseEffect.Throw)
            {
                if (_m.AliveCount == 1) { for (int i = 0; i < _m.Foes.Count; i++) if (_m.Foes[i].Alive) { Use?.Invoke(d, i); break; } return; }
                _aim = d;
                _aimNote.gameObject.SetActive(true);
                _aimNote.SetAsLastSibling();
                AudioManager.Sfx("sfx_ui_click", 0.6f);
                return;
            }
            Use?.Invoke(d, -1);
        }

        /// <summary>지목 모드에서 적을 눌렀다(BattleUi.ClickFoe가 부른다).</summary>
        public void Throw(int foe)
        {
            var d = _aim;
            CancelAim();
            if (d != null && foe >= 0 && foe < _m.Foes.Count && _m.Foes[foe].Alive) Use?.Invoke(d, foe);
        }

        public void CancelAim()
        {
            _aim = null;
            _aimNote.gameObject.SetActive(false);
        }

        /// <summary>A 상세 상자(6, 228, 228, 66) 자리에 소모품 설명 또는 잠긴 이유를 덮어 그린다.</summary>
        void ShowTip(ConsumableDef d, bool locked, bool on)
        {
            MenuKit.Clear(_tip);
            _tip.gameObject.SetActive(on && (d != null || locked));
            if (!_tip.gameObject.activeSelf) return;
            _tip.SetAsLastSibling();
            Ui.Panel(_tip, "Box").rectTransform.Place(6, 228, 228, 66);
            if (locked)
            {
                MenuKit.T(_tip, "가방", Ui.Big, '7', 12, 232, 150, 14);
                MenuKit.T(_tip, "잠김", Ui.Small, '5', 162, 233, 66, 12, TextAlignmentOptions.MidlineRight);
                MenuKit.T(_tip, "이번 턴에 이미 하나 썼어요.", Ui.Small, '7', 12, 248, 216, 12);
                MenuKit.T(_tip, "다음 턴 계획 때 다시 열려요.", Ui.Small, '7', 12, 261, 216, 12);
                MenuKit.T(_tip, "소모품은 한 턴에 하나", Ui.Small, '5', 12, 275, 216, 12);
                return;
            }
            MenuKit.T(_tip, d.Name, Ui.Big, '7', 12, 232, 150, 14);
            MenuKit.T(_tip, "소모품", Ui.Small, 'w', 162, 233, 66, 12, TextAlignmentOptions.MidlineRight);
            MenuKit.T(_tip, d.Effect + ".", Ui.Small, '7', 12, 248, 216, 12);
            MenuKit.T(_tip, "“" + d.Flavor + "”", Ui.Small, '6', 12, 261, 216, 12);
            MenuKit.T(_tip, "카드 칸 안 씀 · 한 턴에 하나", Ui.Small, '5', 12, 275, 216, 12);
        }

        void Update()
        {
            if (!Visible) return;
            var kb = Keyboard.current; var ms = Mouse.current;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool rc = ms != null && ms.rightButton.wasPressedThisFrame;
            if (Aiming && (esc || rc || _m == null || _m.Phase != Phase.Plan)) CancelAim();
            else if (_open && esc) Close();
        }
    }
}
