using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 카드 한 장(72×96, UI_SPEC 5절). 손패 또는 장착칸에 있다.
    /// 끌어서 칸에 놓기 · 클릭 선택 → 칸 클릭/1·2·3 · 칸의 카드 클릭 → 손패로 · 칸→칸 드래그 → 맞바꿈.
    /// </summary>
    public sealed class CardWidget : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public const int W = 72, H = 96;

        public BattleUi Owner;
        public CardDef Card;
        public int HandIndex = -1;
        public int SlotIndex = -1;
        public bool Dragging { get; private set; }

        RectTransform _rt;
        CanvasGroup _cg;
        Image _hl, _dim, _shadow;
        TextMeshProUGUI _bonus;
        Vector2 _home, _grab;
        bool _selected, _hover, _busy;

        public RectTransform Rt => _rt;

        /// <summary>드로우 연출: 아직 덱에서 안 나온 카드는 안 보이고 눌리지도 않는다.</summary>
        public void SetHidden(bool on) { _cg.alpha = on ? 0f : 1f; _cg.blocksRaycasts = !on; }

        /// <summary>뒤집혀 펴지기(가운데 세로선에서 좌우로): 폭 50%로 step초 → 100%.</summary>
        public System.Collections.IEnumerator FlipOpen(float step)
        {
            _busy = true;
            _rt.pivot = new Vector2(0.5f, 1f);
            _rt.anchoredPosition = _home + new Vector2(W / 2, 0);
            _rt.localScale = new Vector3(0.5f, 1f, 1f);
            yield return new WaitForSeconds(step);
            if (_rt == null) yield break;
            _rt.localScale = Vector3.one;
            _rt.pivot = new Vector2(0f, 1f);
            _rt.anchoredPosition = _home;
            _busy = false;
            Refresh();
        }

        /// <summary>버린 더미로 날아가는 동안: 상호작용 끔.</summary>
        public void SetInert() { _busy = true; _cg.blocksRaycasts = false; _cg.interactable = false; _hl.enabled = false; _dim.enabled = false; }

        public static CardWidget Create(Transform parent, CardDef card, BattleUi owner, int x, int y)
        {
            var rt = Ui.Rect("Card_" + card.Id, parent).Place(x, y, W, H);
            var w = rt.gameObject.AddComponent<CardWidget>();
            w._rt = rt;
            w._home = rt.anchoredPosition;
            w.Owner = owner;
            w.Card = card;
            w._cg = rt.gameObject.AddComponent<CanvasGroup>();
            w.Build();
            return w;
        }

        void Build()
        {
            var a = GameAssets.Instance;
            var tx = CardText.Get(Card);

            _shadow = Ui.Image(_rt, "DragShadow", Placeholder.White(), (Color)Palette.A('0', 0.55f));
            _shadow.rectTransform.Place(4, 4, W, H); // G6: +3은 테두리에 가려 안 보임
            _shadow.enabled = false;

            // 1. 일러스트(틀 창 아래) 2. 틀
            var art = a.CardArt(Card.Id);
            Ui.PlaceSprite(Ui.Image(_rt, "Art", art != null ? art : Placeholder.CardArt(Card)), 4, 16, 64, 48);
            string frameName = Card.Kind switch { CardKind.Attack => "card_frame_attack", CardKind.Buff => "card_frame_buff", _ => "card_frame_defense" };
            var frame = a.Sprite(frameName);
            var fr = Ui.Image(_rt, "Frame", frame != null ? frame : Placeholder.CardFrame(Card.Kind), null, raycast: true);
            Ui.PlaceSprite(fr, 0, 0, W, H);

            // 3. 글자
            var name = Ui.Text(_rt, "Name", Card.Name, Ui.Small, Palette.Text, TextAlignmentOptions.Midline);
            name.rectTransform.Place(4, 3, 64, 12);
            Ui.Text(_rt, "Kind", tx.Kind, Ui.Tiny, Palette.Text, TextAlignmentOptions.Midline).rectTransform.Place(4, 54, 22, 10);
            int line = 0;
            void Line(string s, Color32 c, out TextMeshProUGUI t)
            {
                t = Ui.Text(_rt, "Line" + line, s, Ui.Tiny, c, TextAlignmentOptions.MidlineLeft);
                t.rectTransform.Place(5, 65 + 9 * line, 62, 9);
                line++;
            }
            // 공격 카드의 피해 줄: 물리 = 빨강, 마법 = 파랑(사용자 11-30)
            Line(tx.Line1, Card.Kind == CardKind.Attack ? Palette.K(Card.Magic ? 'A' : 'l') : Palette.TextInk, out _);
            if (!string.IsNullOrEmpty(tx.Line2)) Line(tx.Line2, Palette.TextInk, out _);
            if (!string.IsNullOrEmpty(tx.Bonus))
            {
                line = 2;
                Line(tx.Bonus, Palette.K('4'), out _bonus);
            }

            // 4. 강조 테두리
            _hl = Ui.Image(_rt, "Highlight", null);
            _hl.rectTransform.Place(-4, -4, 80, 104);
            _hl.enabled = false;

            _dim = Ui.Image(_rt, "Lock", Placeholder.White(), (Color)Palette.A('0', 0.70f));
            _dim.rectTransform.Place(0, 0, W, H);
            _dim.enabled = false;

            // 들림 틈 메우기(사용자 11-30 "경계에 마우스를 올리면 카드가 엄청 빨리 떨림"): 카드가 4~6px 들리면 아래로 빈 틈이 생겨
            // 마우스가 카드 밖 → 내려감 → 다시 안 → 들림을 되풀이했다. 들린 만큼 아래에 투명한 받침을 깔아 마우스가 계속 카드 안에 있게.
            _pad = Ui.Image(_rt, "HoverPad", Placeholder.White(), new Color(1f, 1f, 1f, 0f), raycast: true);
            _pad.rectTransform.Place(0, H, W, 1);
            _pad.enabled = false;
        }

        Image _pad;

        /// <summary>장착칸에 놓였고 그 칸이 자리 보너스 칸이면 보너스 줄을 활성색으로.</summary>
        public void SetBonusActive(bool on) { if (_bonus != null) _bonus.color = on ? Palette.AccentDark : Palette.K('4'); }

        public void SetLocked(bool on) => _dim.enabled = on;

        public void SetSelected(bool on) { _selected = on; Refresh(); }

        void SetHighlight(string tag)
        {
            if (tag == null) { _hl.enabled = false; return; }
            var s = GameAssets.Instance.Sprite("ui_card_hl/" + tag);
            _hl.sprite = s != null ? s : Placeholder.Outline(80, 104, tag == "invalid" ? Palette.Danger : Palette.Accent);
            _hl.enabled = true;
            Ui.PlaceSprite(_hl, -4, -4, 80, 104);
        }

        void Refresh()
        {
            if (Dragging || _busy) return;
            SetHighlight(_selected ? "select" : _hover ? "hover" : null);
            int lift = SlotIndex >= 0 ? 0 : _selected ? 6 : _hover ? 4 : 0;
            _rt.anchoredPosition = _home + new Vector2(0, lift);
            if (_pad != null) { _pad.enabled = lift > 0; if (lift > 0) _pad.rectTransform.Place(0, H, W, lift); }
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (Dragging || e.button != PointerEventData.InputButton.Left || e.dragging) return;
            Owner.ClickCard(this);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!Owner.PlanEnabled) return;
            Dragging = true;
            _cg.blocksRaycasts = false;
            transform.SetParent(Owner.DragLayer, true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Owner.DragLayer, e.position, null, out var p);
            _grab = _rt.anchoredPosition - p;
            _shadow.enabled = true;
            SetHighlight("select");
            Owner.BeginHold(this);
            AudioManager.Sfx("sfx_card_pick");
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Dragging) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Owner.DragLayer, e.position, null, out var p);
            var q = p + _grab;
            _rt.anchoredPosition = new Vector2(Mathf.Round(q.x), Mathf.Round(q.y));
            int slot = Owner.SlotAt(e.position);
            Owner.HoverSlot(slot);
            SetHighlight(slot >= 0 || Owner.OverInventory(e.position) ? "select" : "invalid");
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!Dragging) return;
            Dragging = false;
            _cg.blocksRaycasts = true;
            _shadow.enabled = false;
            Owner.Drop(this, e.position);
        }

        // ── 자동 검증(캡처)용 ──
        public void DebugHover() { _hover = true; Owner.HoverCard(this); Refresh(); }

        /// <summary>드래그 중 상태를 흉내: UI 좌표(960×540) 위치로 옮기고 그 아래 칸/무효 강조.</summary>
        public void DebugDrag(Vector2 uiTopLeft, int slot)
        {
            Dragging = true;
            transform.SetParent(Owner.DragLayer, false);
            _rt.Place(uiTopLeft.x, uiTopLeft.y, W, H);
            _shadow.enabled = true;
            Owner.BeginHold(this);
            Owner.HoverSlot(slot);
            SetHighlight(slot >= 0 ? "select" : "invalid");
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _hover = true;
            Owner.HoverCard(this);
            if (SlotIndex < 0 && Owner.PlanEnabled) AudioManager.Sfx("sfx_ui_hover", 0.5f);
            Refresh();
        }

        public void OnPointerExit(PointerEventData e)
        {
            _hover = false;
            Owner.HoverCard(null);
            Refresh();
        }
    }
}
