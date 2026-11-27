using TMPro;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 반 픽셀 방지(UI_SPEC 1-1): TMP가 홀수 여백을 반으로 나누면 글자가 0.5px 어긋난다.
    /// (칸 높이 − 덩어리 높이)가 홀수면 높이 −1, 가운데 정렬은 (칸 폭 − 글자 폭)이 홀수면 폭 −1. 위치(x, y)는 그대로.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class TextSnap : MonoBehaviour
    {
        TextMeshProUGUI _t;
        RectTransform _rt;
        Vector2 _base;
        bool _hasBase;
        string _lastText;
        float _lastSize;
        Vector2 _lastBaseSeen;
        int _settle = 3; // 처음 몇 프레임은 글이 같아도 다시 잰다(글꼴·레이아웃이 늦게 잡히면 첫 측정이 틀림 — 검수 #14 R1)

        void Awake() { _t = GetComponent<TextMeshProUGUI>(); _rt = _t.rectTransform; }

        /// <summary>Place로 크기를 다시 정했을 때 기준 크기 갱신.</summary>
        public void Rebase() { _hasBase = false; _lastText = null; _settle = 3; }

        static int Visible(float size) => size <= 8.5f ? 7 : size <= 10.5f ? 9 : 11;
        static int LineGap(float size) => size <= 8.5f ? 10 : size <= 10.5f ? 13 : 16;

        void LateUpdate()
        {
            if (!_hasBase || _rt.sizeDelta != _lastBaseSeen)
            {
                _base = _rt.sizeDelta;
                _hasBase = true;
                _lastText = null;
            }
            if (_settle > 0) { _settle--; if (_lastText == _t.text) _rt.sizeDelta = _base; _lastText = null; }
            if (_lastText == _t.text && Mathf.Approximately(_lastSize, _t.fontSize)) return;
            _lastText = _t.text;
            _lastSize = _t.fontSize;

            int lines = 1;
            if (_t.textWrappingMode != TextWrappingModes.NoWrap) { _t.ForceMeshUpdate(); lines = Mathf.Max(1, _t.textInfo.lineCount); }
            else if (!string.IsNullOrEmpty(_t.text)) lines = _t.text.Split('\n').Length;
            int block = Visible(_t.fontSize) + (lines - 1) * LineGap(_t.fontSize);
            int h = Mathf.RoundToInt(_base.y), w = Mathf.RoundToInt(_base.x);
            if (((h - block) & 1) != 0) h -= 1;
            var al = _t.alignment;
            bool center = al == TextAlignmentOptions.Midline || al == TextAlignmentOptions.Center || al == TextAlignmentOptions.Top || al == TextAlignmentOptions.Bottom;
            if (center && !string.IsNullOrEmpty(_t.text))
            {
                int pw = Mathf.RoundToInt(_t.GetPreferredValues(_t.text, 9999f, 9999f).x);
                if (((w - pw) & 1) != 0) w -= 1;
            }
            _rt.sizeDelta = new Vector2(w, h);
            _lastBaseSeen = _rt.sizeDelta;
            FixGeometryShift();
        }

        /// <summary>
        /// 세로 가운데(Midline)는 그 줄 글자들의 **실제 모양 범위**로 가운데를 잡는다. 쉼표·p·괄호처럼 기준 글자(가)보다
        /// 아래·위로 튀는 글자가 있으면 범위가 늘어 줄 전체가 0.5px 밀리고 화면에서는 1px 어긋난다(UI 검수 #9 K2, #10 M1).
        /// 첫 줄의 맨 위·끝 줄의 맨 아래가 기준 글자와 얼마나 다른지 재서, 그만큼 위나 아래 여백을 줘 되돌린다.
        /// 기준 글자와 범위가 같은 글(대부분)은 아무것도 바뀌지 않는다.
        /// </summary>
        void FixGeometryShift()
        {
            var margin = Vector4.zero;
            if (_t.verticalAlignment == VerticalAlignmentOptions.Geometry && !string.IsNullOrEmpty(_t.text) && _t.font != null
                && Ui.HasPixelFont && _t.font.characterLookupTable != null
                && (_t.font.characterLookupTable.TryGetValue('가', out var rc) || _t.font.characterLookupTable.TryGetValue('0', out rc)) && rc.glyph != null)
            {
                if (_t.margin != Vector4.zero) _t.margin = Vector4.zero;
                _t.ForceMeshUpdate();
                var info = _t.textInfo;
                if (info != null && info.lineCount > 0 && info.characterCount > 0)
                {
                    float refTop = rc.glyph.metrics.horizontalBearingY, refBottom = refTop - rc.glyph.metrics.height;
                    int firstLine = 0, lastLine = info.lineCount - 1;
                    float top = float.MinValue, bottom = float.MaxValue, scale = 1f;
                    for (int i = 0; i < info.characterCount; i++)
                    {
                        var ci = info.characterInfo[i];
                        if (!ci.isVisible || ci.textElement == null || ci.textElement.glyph == null) continue;
                        var m = ci.textElement.glyph.metrics;
                        float s = ci.scale > 0f ? ci.scale : 1f;
                        scale = s;
                        if (ci.lineNumber == firstLine) top = Mathf.Max(top, m.horizontalBearingY * s);
                        if (ci.lineNumber == lastLine) bottom = Mathf.Min(bottom, (m.horizontalBearingY - m.height) * s);
                    }
                    if (top > float.MinValue && bottom < float.MaxValue)
                    {
                        // 실제 가운데 − 기준 가운데(위가 +). 음수 = 글이 위로 밀려 있음 → 위 여백으로 내린다.
                        float delta = ((top - refTop * scale) + (bottom - refBottom * scale)) / 2f;
                        int px2 = Mathf.RoundToInt(Mathf.Abs(delta) * 2f);
                        if (px2 > 0 && px2 <= 8) { if (delta < 0f) margin.y = px2; else margin.w = px2; } // margin = (왼, 위, 오른, 아래)
                    }
                }
            }
            if (_t.margin != margin) _t.margin = margin;
        }
    }
}
