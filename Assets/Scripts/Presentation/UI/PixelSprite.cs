using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 잘린 스프라이트를 1:1로 놓기(UI_SPEC 3-1). Aseprite 임포터는 투명 테두리를 잘라내므로
    /// 캔버스 크기(cw×ch)·피벗으로 실제 자리를 계산한다. 버튼 SpriteSwap처럼 그림이 바뀌면 다시 계산.
    /// sliced = 9-slice 버튼: 위쪽이 잘린 상태(pressed)면 (x, y+잘린 줄, w, h−잘린 줄).
    /// </summary>
    public sealed class PixelSprite : MonoBehaviour
    {
        Image _img;
        int _x, _y, _w, _h, _ch;
        bool _sliced;
        Sprite _last;
        public int Lift;                 // 지금 키 y −2 등 위아래 오프셋
        public int X { get => _x; set => _x = value; }

        public static PixelSprite Attach(Image img, int x, int y, int w, int h, bool sliced = false, int canvasH = 0)
        {
            var p = img.GetComponent<PixelSprite>();
            if (p == null) p = img.gameObject.AddComponent<PixelSprite>();
            p._img = img; p._x = x; p._y = y; p._w = w; p._h = h; p._sliced = sliced; p._ch = canvasH > 0 ? canvasH : h;
            p._last = null;
            p.Apply();
            return p;
        }

        void LateUpdate() { if (_img != null && _img.overrideSprite != _last) Apply(); }

        public void Apply()
        {
            var s = _img.overrideSprite;
            _last = s;
            if (s == null) { _img.rectTransform.Place(_x, _y + Lift, _w, _h); return; }
            if (_sliced)
            {
                int trim = Mathf.Max(0, _ch - (int)s.rect.height);
                _img.type = s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                _img.rectTransform.Place(_x, _y + Lift + trim, _w, _h - trim);
                return;
            }
            Ui.PlaceSprite(_img, _x, _y + Lift, _w, _h);
        }
    }
}
