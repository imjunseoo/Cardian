using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    public enum BannerKind { Area, Accept, Progress, Item, Done, Reward, Plain }

    /// <summary>
    /// 필드 화면 정보(UI_SPEC 11-3·11-4): 왼쪽 위 HUD 한 덩어리(초상·이름·HP·은화·빈 패), 오른쪽 위 의뢰 한 줄,
    /// 화면 위 알림 배너(차례로), 의뢰서(양피지 + 접수 도장). 좌표는 UI 960×540, 왼쪽 위 원점.
    /// </summary>
    public sealed class FieldHud : MonoBehaviour
    {
        RectTransform _root;
        GameAssets A => GameAssets.Instance;

        // HUD
        TextMeshProUGUI _hp, _silver, _blank, _questText, _hint;
        HpBar _bar;
        Image _blankIcon;
        Image _mini;
        AnimSet _miniSet;
        bool _hintWanted, _modal;
        RectTransform _questPanel;
        Image _questIcon;
        int _lastSilver = -1;

        // 배너
        readonly Queue<(string text, BannerKind kind)> _banners = new Queue<(string, BannerKind)>();
        bool _bannerBusy;

        // 의뢰서
        RectTransform _sheet, _paper, _stamp;
        Image _dim;
        TextMeshProUGUI _shArea, _shTitle, _shReward, _shFrom;
        readonly TextMeshProUGUI[] _shBody = new TextMeshProUGUI[3];
        Button _btnA, _btnB, _btnOk;
        TextMeshProUGUI _btnALabel, _btnBLabel;
        Action _onAccept;
        public bool SheetOpen => _sheet != null && _sheet.gameObject.activeSelf;

        public static FieldHud Create(RectTransform root)
        {
            var h = root.gameObject.AddComponent<FieldHud>();
            h._root = root;
            h.Build();
            return h;
        }

        Image Sliced(Transform parent, string name, string art, bool darkFallback = true)
        {
            var s = A.UiSprite(art);
            return s != null ? Ui.Image(parent, name, s) : Ui.Panel(parent, name, dark: darkFallback);
        }

        TextMeshProUGUI T(Transform p, string text, float size, char color, int x, int y, int w, int h, TextAlignmentOptions al = TextAlignmentOptions.MidlineLeft, bool shadow = false)
        {
            var t = Ui.Text(p, "T", text, size, Palette.K(color), al);
            if (shadow) t.WithShadow();
            t.rectTransform.Place(x, y, w, h);
            return t;
        }

        Image Icon(Transform p, string name, int x, int y)
        {
            var s = A.Icon(name);
            var img = Ui.Image(p, "Icon_" + name, s);
            Ui.PlaceSprite(img, x, y, 16, 16);
            img.enabled = s != null;
            return img;
        }

        void Build()
        {
            // 모달 딤: 필드 위 · HUD 아래(11-0). 의뢰서가 열릴 때만 켠다.
            _dim = Ui.Image(_root, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true);
            _dim.rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            _dim.gameObject.SetActive(false);

            // ── HUD(11-3): 패널 (6,6,176,56). 자식 좌표 = 화면 좌표 − (6,6)
            var hud = Ui.Panel(_root, "Hud", dark: true).rectTransform.Place(6, 6, 176, 56);
            Ui.Panel(hud, "MiniFrame").rectTransform.Place(4, 4, 44, 44);
            // UI 검수 #8 K3·K4: 초상의 (60,46)부터 40×40만 보이게, 가장자리가 번지지 않게 스텐실 마스크, 깜빡임 없는 고정 프레임
            var clipImg = Ui.Image(hud, "MiniClip", Placeholder.White());
            var clip = clipImg.rectTransform.Place(6, 6, 40, 40);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var bg = A.Sprite("ui_portrait_bg");
            if (bg != null) PixelSprite.Attach(Ui.Image(clip, "Bg", bg), -60, -46, 112, 112);
            _miniSet = A.Anim("portrait_heroine");
            if (_miniSet != null)
            {
                _mini = Ui.Image(clip, "Face", MiniFrame("neutral"));
                PixelSprite.Attach(_mini, -60, -46, 112, 112);
            }
            T(hud, "리에트", Ui.Big, '7', 52, 4, 64, 14);
            _hp = T(hud, "", Ui.Small, '7', 118, 5, 52, 12, TextAlignmentOptions.MidlineRight);
            _bar = HpBar.Create(hud, "ui_hp_bar", "fill", 52, 22, 118, Palette.Danger);
            Icon(hud, "coin", 52, 34);
            _silver = T(hud, "", Ui.Small, '7', 70, 36, 40, 12);
            _blankIcon = Icon(hud, "blank", 112, 34);
            _blank = T(hud, "", Ui.Small, '7', 130, 36, 36, 12);

            // 오른쪽 위 의뢰 한 줄: 패널 (954 − W, 6, W, 24)
            _questPanel = Ui.Panel(_root, "QuestLine", dark: true).rectTransform;
            _questIcon = Icon(_questPanel, "quest", 6, 4);
            _questText = T(_questPanel, "", Ui.Small, '7', 26, 6, 200, 12);
            _questPanel.gameObject.SetActive(false);

            _hint = T(_root, "우클릭: 이동 · 좌클릭: 말 걸기·조사 · Tab: 덱 · 휠: 확대", Ui.Tiny, '6', 8, 524, 600, 10);
            Ui.Outline4(_hint);

            BuildSheet();
        }

        // ───────────────────────── HUD ─────────────────────────

        Sprite MiniFrame(string tag)
        {
            var c = _miniSet?.Get(tag);
            return c != null && c.frames != null && c.frames.Length > 0 ? c.frames[0] : _miniSet?.defaultSprite;
        }

        /// <summary>대화·의뢰서·덱 화면이 떠 있는 동안에는 조작 안내 줄을 숨긴다(UI 검수 #8 K5).</summary>
        public void SetModal(bool on)
        {
            if (_modal == on) return;
            _modal = on;
            _hint.gameObject.SetActive(_hintWanted && !_modal);
        }

        public void Refresh(GameState s)
        {
            _hp.text = $"{s.Hp}/{s.MaxHp}";
            bool low = s.Hp <= s.MaxHp * 0.3f;
            _hp.color = Palette.K(low ? 'm' : '7');
            _bar.Set(s.Hp, s.MaxHp);
            if (_mini != null) _mini.sprite = MiniFrame(low ? "hurt" : "neutral");
            if (_lastSilver >= 0 && s.Silver != _lastSilver) AudioManager.SfxOr("sfx_silver", "sfx_card_place", 0.6f);
            _lastSilver = s.Silver;
            _silver.text = $"{s.Silver}닢";
            _blankIcon.gameObject.SetActive(s.BlankCards > 0 && _blankIcon.sprite != null);
            _blank.text = s.BlankCards > 0 ? $"{s.BlankCards}장" : "";

            var q = s.Quest;
            bool show = q != null && q.Stage != QuestStage.Offered && q.Stage != QuestStage.Reported;
            _questPanel.gameObject.SetActive(show);
            if (show)
            {
                bool done = q.Stage == QuestStage.Done;
                _questText.text = done ? "길드에 보고하기" : $"{q.Title} {q.Count}/{q.Goal}";
                _questText.color = Palette.K(done ? 'w' : '7');
                int tw = Mathf.CeilToInt(_questText.GetPreferredValues(_questText.text).x);
                int w = 26 + tw + 10;
                if (w % 2 == 1) w++;
                _questPanel.Place(954 - w, 6, w, 24);
                _questText.rectTransform.Place(26, 6, tw + 2, 12);
            }
            _hintWanted = q != null && q.Stage == QuestStage.Offered; // 첫 의뢰 수락 전까지만
            _hint.gameObject.SetActive(_hintWanted && !_modal);
        }

        // ───────────────────────── 알림 배너(11-4) ─────────────────────────

        public void Banner(string text, BannerKind kind = BannerKind.Plain)
        {
            if (string.IsNullOrEmpty(text)) return;
            _banners.Enqueue((text, kind));
            if (!_bannerBusy && isActiveAndEnabled) StartCoroutine(BannerCo());
        }

        void OnEnable() { _bannerBusy = false; if (_banners.Count > 0) StartCoroutine(BannerCo()); }

        IEnumerator BannerCo()
        {
            _bannerBusy = true;
            while (_banners.Count > 0)
            {
                var (text, kind) = _banners.Dequeue();
                string icon = kind == BannerKind.Accept || kind == BannerKind.Progress || kind == BannerKind.Done ? "quest"
                            : kind == BannerKind.Item ? "blank" : kind == BannerKind.Reward ? "coin" : null;
                char color = kind == BannerKind.Accept ? 'h' : kind == BannerKind.Item ? 'C' : kind == BannerKind.Done ? 'w' : kind == BannerKind.Reward ? 'n' : '7';
                var img = Sliced(_root, "Banner", kind == BannerKind.Area ? "ui_dialog" : "ui_panel_dark");
                var rt = img.rectTransform;
                var cg = rt.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                var sp = icon != null ? A.Icon(icon) : null;
                var t = Ui.Text(rt, "T", text, Ui.Big, Palette.K(color)).WithShadow();
                int tw = Mathf.CeilToInt(t.GetPreferredValues(text).x);
                int w = tw + 24 + (sp != null ? 20 : 0);
                if (w % 2 == 1) w++;
                int x = 480 - w / 2;
                if (sp != null) Ui.PlaceSprite(Ui.Image(rt, "Icon", sp), 10, 6, 16, 16);
                t.rectTransform.Place(sp != null ? 30 : 12, 7, tw + 2, 14);
                // y 24 → 40 (4px 단위, 120ms) + 알파
                for (float e = 0f; e < 0.12f; e += Time.unscaledDeltaTime)
                {
                    float k = e / 0.12f;
                    rt.Place(x, 24 + Mathf.Floor(k * 4f) * 4f, w, 28);
                    cg.alpha = k;
                    yield return null;
                }
                rt.Place(x, 40, w, 28);
                cg.alpha = 1f;
                yield return new WaitForSecondsRealtime(2.2f);
                for (float e = 0f; e < 0.3f; e += Time.unscaledDeltaTime) { cg.alpha = 1f - e / 0.3f; yield return null; }
                Destroy(rt.gameObject);
            }
            _bannerBusy = false;
        }

        // ───────────────────────── 의뢰서(11-4) ─────────────────────────

        void BuildSheet()
        {
            _sheet = Ui.Rect("QuestSheet", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            var paperImg = Sliced(_sheet, "Paper", "ui_paper", darkFallback: false);
            paperImg.raycastTarget = true;
            _paper = paperImg.rectTransform.Place(290, 96, 380, 240);
            // 종이 위 글자는 그림자 없음. 좌표 = 화면 좌표 − (290,96)
            T(_paper, "의뢰서", Ui.Tiny, 'v', 16, 10, 80, 10);
            _shArea = T(_paper, "", Ui.Small, 'i', 16, 24, 200, 12);
            _shTitle = T(_paper, "", Ui.Big, 'k', 16, 40, 348, 14);
            Ui.Image(_paper, "Line", Placeholder.White(), (Color)Palette.K('t')).rectTransform.Place(16, 60, 348, 1);
            for (int i = 0; i < 3; i++) _shBody[i] = T(_paper, "", Ui.Small, '2', 16, 68 + 14 * i, 348, 14);
            Icon(_paper, "coin", 16, 120);
            _shReward = T(_paper, "", Ui.Small, '2', 36, 122, 160, 12);
            _shFrom = T(_paper, "", Ui.Small, 'v', 160, 122, 204, 12, TextAlignmentOptions.MidlineRight);

            var stampSprite = A.Sprite("ui_stamp");
            var stampImg = Ui.Image(_paper, "Stamp", stampSprite, stampSprite != null ? (Color?)null : (Color)Palette.A('l', 0.35f));
            _stamp = stampImg.rectTransform;
            if (stampSprite != null) Ui.PlaceSprite(stampImg, 300, 140, 40, 40); else _stamp.Place(300, 140, 40, 40);
            T(_stamp, "접수", Ui.Big, 'l', 0, 13, 40, 14, TextAlignmentOptions.Midline);

            _btnA = Btn("Accept", "수락", 70, 200, () => { var cb = _onAccept; _onAccept = null; cb?.Invoke(); }, out _btnALabel);
            _btnB = Btn("Close", "닫기", 198, 200, CloseSheet, out _btnBLabel);
            _btnOk = Btn("Ok", "확인", 134, 200, CloseSheet, out _);
            _sheet.gameObject.SetActive(false);
        }

        Button Btn(string name, string label, int x, int y, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI lab)
        {
            var b = Ui.Button(_paper, name, label, () => { AudioManager.Sfx("sfx_ui_click"); onClick(); }, "ui_button", Ui.Big);
            b.GetComponent<RectTransform>().Place(x, y, 112, 26);
            PixelSprite.Attach(b.GetComponent<Image>(), x, y, 112, 26, sliced: true, canvasH: 20);
            var l = b.transform.Find("Label");
            lab = l != null ? l.GetComponent<TextMeshProUGUI>() : null;
            if (l != null) ((RectTransform)l).Place(0, 6, 112, 14);
            return b;
        }

        /// <summary>의뢰서를 연다. accepted = 이미 받은 의뢰(도장 찍힌 채, [닫기]만). onAccept = [수락]을 눌렀을 때(도장 연출은 Stamp()).</summary>
        public void OpenSheet(string area, string title, string[] body, string reward, string from, bool accepted, Action onAccept)
        {
            _shArea.text = area; _shTitle.text = title; _shReward.text = reward; _shFrom.text = from;
            for (int i = 0; i < 3; i++) _shBody[i].text = i < body.Length ? body[i] : "";
            _stamp.gameObject.SetActive(accepted);
            _btnA.gameObject.SetActive(!accepted);
            _btnB.gameObject.SetActive(!accepted);
            _btnOk.gameObject.SetActive(accepted);
            _onAccept = onAccept;
            _dim.gameObject.SetActive(true);
            _sheet.gameObject.SetActive(true);
            _paper.Place(290, 96, 380, 240);
            AudioManager.SfxOr("sfx_menu_open", "sfx_card_pick", 0.7f);
        }

        /// <summary>수락 순간: "접수" 도장 쿵(종이 전체 y +2 한 박자) → [확인] 하나만 남는다.</summary>
        public void Stamp() => StartCoroutine(StampCo());

        IEnumerator StampCo()
        {
            _stamp.gameObject.SetActive(true);
            _btnA.gameObject.SetActive(false);
            _btnB.gameObject.SetActive(false);
            _btnOk.gameObject.SetActive(true);
            AudioManager.SfxOr("sfx_stamp", "sfx_guard", 0.8f);
            _paper.Place(290, 98, 380, 240);
            yield return new WaitForSecondsRealtime(0.05f);
            _paper.Place(290, 96, 380, 240);
        }

        public void CloseSheet()
        {
            _sheet.gameObject.SetActive(false);
            _dim.gameObject.SetActive(false);
            AudioManager.SfxOr("sfx_menu_close", "sfx_card_return", 0.7f);
        }
    }
}
