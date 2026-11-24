using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// HP·시간 바(UI_SPEC 5-4): frame 9-slice + fill(폭 fillW+4, 테두리 2px 투명) + fill_lag(줄어든 흔적, 300ms 뒤 120ms 동안 정수 단계로 줄임).
    /// 아트가 없으면 단색 플레이스홀더.
    /// </summary>
    public sealed class HpBar : MonoBehaviour
    {
        Image _fill, _lag;
        int _w;
        bool _art;
        int _lagW, _curW = -1;
        Coroutine _lagCo;

        public static HpBar Create(Transform parent, string file, string fillTag, int x, int y, int w, Color32 phColor)
        {
            var a = GameAssets.Instance;
            var rt = Ui.Rect("Bar", parent).Place(x, y, w, 10);
            var bar = rt.gameObject.AddComponent<HpBar>();
            bar._w = w;
            var frame = a.UiSprite(file, file + "/frame");
            bar._art = frame != null;
            if (bar._art)
            {
                Ui.Image(rt, "Frame", frame).rectTransform.Place(0, 0, w, 10);
                bar._lag = Ui.Image(rt, "Lag", a.Sprite(file + "/fill_lag", file + "/fill"));
                bar._fill = Ui.Image(rt, "Fill", a.Sprite(file + "/" + fillTag, file + "/fill"));
            }
            else
            {
                Ui.Image(rt, "Frame", Placeholder.White(), (Color)Palette.K('1')).rectTransform.Place(0, 0, w, 10);
                bar._lag = Ui.Image(rt, "Lag", Placeholder.White(), (Color)Palette.K('7'));
                bar._fill = Ui.Image(rt, "Fill", Placeholder.White(), (Color)phColor);
            }
            return bar;
        }

        public void SetSprite(string file, string tag)
        {
            if (!_art) return;
            var s = GameAssets.Instance.Sprite(file + "/" + tag);
            if (s != null) _fill.sprite = s;
        }

        public void SetColor(Color c) { if (!_art) _fill.color = c; }

        /// <summary>값 반영. lag=false면 흔적 없이 즉시.</summary>
        public void Set(float value, float max, bool lag = true)
        {
            int fw = value <= 0f ? 0 : Mathf.Max(1, Mathf.FloorToInt((_w - 4) * value / Mathf.Max(0.0001f, max)));
            if (fw == _curW) return;
            bool shrink = _curW >= 0 && fw < _curW;
            if (shrink && lag && isActiveAndEnabled)
            {
                if (_lagCo == null) _lagW = _curW;
                Apply(_lag, _lagW);
                if (_lagCo != null) StopCoroutine(_lagCo);
                _lagCo = StartCoroutine(LagCo(fw));
            }
            else
            {
                if (_lagCo != null) { StopCoroutine(_lagCo); _lagCo = null; }
                Apply(_lag, 0);
            }
            _curW = fw;
            Apply(_fill, fw);
        }

        IEnumerator LagCo(int target)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            int from = _lagW;
            float e = 0f;
            while (e < 0.12f)
            {
                e += Time.unscaledDeltaTime;
                _lagW = Mathf.RoundToInt(Mathf.Lerp(from, target, e / 0.12f));
                Apply(_lag, _lagW);
                yield return null;
            }
            Apply(_lag, 0);
            _lagCo = null;
        }

        void Apply(Image img, int fw)
        {
            img.enabled = fw > 0;
            img.type = Image.Type.Simple; // UI_SPEC 5-4 v1.1: 잘린 12×6 채움을 안쪽 칸에 가로로만 늘림
            img.rectTransform.Place(2, 2, fw, 6);
        }
    }
}
