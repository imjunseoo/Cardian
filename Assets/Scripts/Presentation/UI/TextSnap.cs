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

        void Awake() { _t = GetComponent<TextMeshProUGUI>(); _rt = _t.rectTransform; }

        /// <summary>Place로 크기를 다시 정했을 때 기준 크기 갱신.</summary>
        public void Rebase() { _hasBase = false; _lastText = null; }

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
        }
    }
}
