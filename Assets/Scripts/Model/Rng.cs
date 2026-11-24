using System.Collections.Generic;

namespace Cardian
{
    /// <summary>시드 고정 난수(xorshift32). 테스트·자동 검증에서 같은 전투를 재현하기 위해 System.Random 대신 쓴다.</summary>
    public sealed class Rng
    {
        uint _s;

        public Rng(int seed)
        {
            _s = (uint)seed * 2654435761u + 0x9E3779B9u;
            if (_s == 0) _s = 1;
        }

        public uint Next()
        {
            _s ^= _s << 13;
            _s ^= _s >> 17;
            _s ^= _s << 5;
            return _s;
        }

        /// <summary>[min, maxExclusive)</summary>
        public int Range(int min, int maxExclusive) =>
            maxExclusive <= min ? min : min + (int)(Next() % (uint)(maxExclusive - min));

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
