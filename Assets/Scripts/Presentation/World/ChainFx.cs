using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>사슬단검의 사슬 한 줄. 좌표는 월드 px.</summary>
    public sealed class ChainFx : MonoBehaviour
    {
        const int Tile = 16; // fx_chain/link 캔버스 폭 = 이음새 없는 타일
        Vector2 _from, _to;
        float _fly, _t;
        Transform _tip;
        readonly List<(Transform t, float left, float right)> _links = new List<(Transform, float, float)>();
        int _made;
        float _consumed = float.NegativeInfinity;

        public bool Landed => _t >= _fly;

        public void Begin(Vector2 from, Vector2 to, float flyTime)
        {
            _from = from; _to = to; _fly = Mathf.Max(0.01f, flyTime);
            var a = GameAssets.Instance;
            var tipS = a.Sprite("fx_chain/tip");
            _tip = Piece(tipS, from, 60, tipS == null);
        }

        void Update()
        {
            if (_t < _fly && !FighterView.Frozen)
            {
                _t += Time.deltaTime;
                var p = Vector2.Lerp(_from, _to, Mathf.Clamp01(_t / _fly));
                _tip.localPosition = Px(p);
                LayLinks(p.x);
            }
        }

        /// <summary>끝에서 손 쪽으로 16px 타일을 깐다: 타일 i의 범위 = [to.x − 16(i+1), to.x − 16i]. 끝이 지나간 타일만.</summary>
        void LayLinks(float tipX)
        {
            var link = GameAssets.Instance.Sprite("fx_chain/link");
            int total = Mathf.CeilToInt(Mathf.Max(0f, _to.x - _from.x) / Tile);
            // 손 쪽(뒤 번호)부터 나타나야 하므로 뒤에서 앞으로 확인
            for (int i = total - 1 - _made; i >= 0; i--)
            {
                float right = _to.x - Tile * i, left = right - Tile;
                if (right > tipX) break;
                if (right > _consumed)
                {
                    var t = Piece(link, new Vector2(left + Tile / 2f, _to.y), 5, link == null);
                    _links.Add((t, left, right));
                }
                _made++;
            }
        }

        /// <summary>x보다 왼쪽에 있는 링크를 지운다(주인공이 사슬을 타고 지나감).</summary>
        public void ConsumeBefore(float x)
        {
            _consumed = Mathf.Max(_consumed, x);
            for (int i = _links.Count - 1; i >= 0; i--)
            {
                if (_links[i].right > x) continue;
                if (_links[i].t != null) Destroy(_links[i].t.gameObject);
                _links.RemoveAt(i);
            }
        }

        static Vector3 Px(Vector2 p) => new Vector3(Mathf.Round(p.x) / Placeholder.PPU, Mathf.Round(p.y) / Placeholder.PPU, 0f);

        Transform Piece(Sprite s, Vector2 p, int order, bool placeholder)
        {
            var piece = new GameObject("piece");
            piece.transform.SetParent(transform, false);
            piece.transform.localPosition = Px(p);
            var sr = piece.AddComponent<SpriteRenderer>();
            sr.sprite = s != null ? s : Placeholder.White();
            if (placeholder) { sr.color = (Color)Palette.Stone; piece.transform.localScale = new Vector3(4f, 0.5f, 1f); }
            sr.sortingOrder = order;
            return piece.transform;
        }
    }
}
