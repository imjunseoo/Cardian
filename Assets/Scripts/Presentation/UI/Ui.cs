using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// uGUI 생성 헬퍼. 좌표는 UI 격자 px(960×540, 화면에서는 ×2), 부모의 왼쪽 위 기준.
    /// 픽셀 폰트는 설계 크기로만(12/10/8). &lt;size&gt; 태그 금지.
    /// </summary>
    public static class Ui
    {
        public const float Big = 12f, Small = 10f, Tiny = 8f;

        static TMP_FontAsset _devFont;
        static readonly System.Collections.Generic.HashSet<TMP_FontAsset> _primed = new System.Collections.Generic.HashSet<TMP_FontAsset>();

        public static bool HasPixelFont => GameAssets.Instance.font != null;

        public static TMP_FontAsset FontFor(float size, out float snapped)
        {
            var a = GameAssets.Instance;
            if (a.font == null) { snapped = size; return DevOsFont(); }
            TMP_FontAsset f;
            if (size <= 8.5f && a.fontTiny != null) { f = a.fontTiny; snapped = 8f; }
            else if (size <= 10.5f && a.fontSmall != null) { f = a.fontSmall; snapped = 10f; }
            else { f = a.font; snapped = 12f; }
            if (f.atlasTextures != null) foreach (var t in f.atlasTextures) if (t != null && t.filterMode != FilterMode.Point) t.filterMode = FilterMode.Point;
            // 동적 아틀라스: TextSnap 보정의 기준 글자('가'·'0')가 아직 안 그려졌으면 보정을 건너뛴다 → 미리 넣어 둠(검수 #17b U4)
            if (_primed.Add(f)) f.TryAddCharacters("가0");
            return f;
        }

        /// <summary>개발용: 픽셀 폰트가 연결되기 전에는 OS 한글 폰트(빌드 미포함).</summary>
        static TMP_FontAsset DevOsFont()
        {
            if (_devFont != null) return _devFont;
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "malgun.ttf");
            try { if (File.Exists(path)) _devFont = TMP_FontAsset.CreateFontAsset(path, 0, 32, 4, GlyphRenderMode.SDFAA, 1024, 1024); }
            catch (Exception e) { Debug.LogWarning("[Ui] OS 폰트 실패: " + e.Message); }
            if (_devFont == null) _devFont = TMP_Settings.defaultFontAsset;
            return _devFont;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            return (RectTransform)go.transform;
        }

        /// <summary>부모 왼쪽 위 기준 (x, y)에 w×h. 정수 픽셀로 맞춘다.</summary>
        public static RectTransform Place(this RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            rt.sizeDelta = new Vector2(Mathf.Round(w), Mathf.Round(h));
            return rt;
        }

        /// <summary>잘린 스프라이트를 캔버스(cw×ch) 기준 원래 자리·1:1 크기로(UI_SPEC 3-1). 플레이스홀더(안 잘림)는 그대로 칸 크기.</summary>
        public static void PlaceSprite(Image img, int x, int y, int cw, int ch)
        {
            var s = img.overrideSprite;
            if (s == null) { img.rectTransform.Place(x, y, cw, ch); return; }
            var r = s.rect;
            var p = s.pivot;
            int offX = Mathf.RoundToInt(cw * 0.5f - p.x);
            int offBottom = Mathf.RoundToInt(ch * 0.5f - p.y);
            int offTop = ch - offBottom - (int)r.height;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.rectTransform.Place(x + offX, y + offTop, (int)r.width, (int)r.height);
        }

        public static RectTransform Stretch(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color? color = null, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        /// <summary>패널: UI 아트(ui_panel / ui_panel_dark)가 있으면 그것, 없으면 임시 9-slice.</summary>
        public static Image Panel(Transform parent, string name, bool dark = false, bool raycast = false)
        {
            var a = GameAssets.Instance;
            string n = dark ? "ui_panel_dark" : "ui_panel";
            var s = a.UiSprite(n) ?? (dark ? Placeholder.Panel(Palette.K('1'), Palette.K('0'), Palette.K('3')) : Placeholder.Panel(Palette.K('a'), Palette.K('0'), Palette.K('b')));
            return Image(parent, name, s, null, raycast);
        }

        /// <summary>구역 패널(UI_SPEC v1.6 2-1): 구역별 그림이 있으면 그것, 없으면 ui_panel_dark.</summary>
        public static Image ZonePanel(Transform parent, string name, string art, out bool hasArt)
        {
            var s = GameAssets.Instance.UiSprite(art);
            hasArt = s != null;
            return hasArt ? Image(parent, name, s, null, false) : Panel(parent, name, dark: true);
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size = Big,
                                           Color32? color = null, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool wrap = false)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = FontFor(size, out float snapped);
            t.fontSize = snapped;
            t.color = color ?? Palette.White;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            t.margin = Vector4.zero;
            t.text = text;
            rt.gameObject.AddComponent<TextSnap>(); // 반 픽셀 방지(UI_SPEC 1-1)
            return t;
        }

        public static TextMeshProUGUI WithShadow(this TextMeshProUGUI t)
        {
            if (t.GetComponent<TextShadow>() == null) t.gameObject.AddComponent<TextShadow>();
            return t;
        }

        /// <summary>4방향 1px 외곽선(그림자 복제 4개, 색 0). 떠오르는 숫자·배너·경합 제목용(UI_SPEC 1-2).</summary>
        public static TextMeshProUGUI Outline4(TextMeshProUGUI t)
        {
            foreach (var o in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) })
            {
                var sh = t.gameObject.AddComponent<TextShadow>();
                sh.offset = o;
            }
            return t;
        }

        /// <summary>떠오르는 숫자용(UI_SPEC v1.2 G1): 8방향 1px 외곽선 + 아래 2px 그림자. 밝은 하늘 위에서도 또렷하게.</summary>
        public static TextMeshProUGUI Outline8(TextMeshProUGUI t)
        {
            var drop = t.gameObject.AddComponent<TextShadow>();
            drop.offset = new Vector2(0, -2);
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                t.gameObject.AddComponent<TextShadow>().offset = new Vector2(dx, dy);
            }
            return t;
        }

        public static TextMeshProUGUI Fit(this TextMeshProUGUI t)
        {
            var f = t.GetComponent<TextFit>();
            if (f == null) f = t.gameObject.AddComponent<TextFit>();
            f.maxSize = t.fontSize;
            return t;
        }

        /// <summary>버튼: ui_button(태그 normal/hover/pressed/disabled)이 있으면 스프라이트 교체, 없으면 임시 + 색 변화.</summary>
        public static Button Button(Transform parent, string name, string label, UnityAction onClick, string art = "ui_button", float fontSize = Small)
        {
            var a = GameAssets.Instance;
            var normal = a.UiSprite(art, art + "/normal", art) ?? Placeholder.Panel(art == "ui_button_start" ? Palette.K('h') : Palette.K('c'), Palette.K('0'), Palette.K('d'));
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = normal;
            if (normal.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var hover = a.UiSprite(art, art + "/hover");
            var pressed = a.UiSprite(art, art + "/pressed");
            var disabled = a.UiSprite(art, art + "/disabled");
            if (hover != null || pressed != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState { highlightedSprite = hover, pressedSprite = pressed, selectedSprite = normal, disabledSprite = disabled };
            }
            else
            {
                var cb = btn.colors;
                cb.highlightedColor = new Color(1.12f, 1.12f, 1.05f);
                cb.pressedColor = new Color(0.75f, 0.72f, 0.7f);
                cb.selectedColor = Color.white;
                cb.disabledColor = new Color(0.45f, 0.45f, 0.5f, 1f);
                btn.colors = cb;
            }
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            if (onClick != null) btn.onClick.AddListener(onClick);
            if (!string.IsNullOrEmpty(label))
            {
                var t = Text(rt, "Label", label, fontSize, Palette.K('7'), TextAlignmentOptions.Midline).WithShadow();
                t.rectTransform.Stretch();
            }
            return btn;
        }

        public static string Colorize(string s, Color32 c) => $"<color={Palette.Hex(c)}>{s}</color>";
    }
}
