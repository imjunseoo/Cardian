using System.Collections.Generic;
using UnityEngine;

namespace Cardian
{
    /// <summary>
    /// 고정 팔레트 ArtSource/palette/cardian.gpl(40색). UI_SPEC은 키 문자('0'~'9','a'~'z','A'~'C','W')로 색을 지정한다 → K('7').
    /// </summary>
    public static class Palette
    {
        static readonly Dictionary<char, Color32> Keys = new Dictionary<char, Color32>
        {
            ['0'] = C(0x0e0c16), ['1'] = C(0x1c1a2e), ['2'] = C(0x2e2540), ['3'] = C(0x4a3a5e), ['4'] = C(0x6e5a80),
            ['5'] = C(0x9c8cbe), ['6'] = C(0xc8bce0), ['7'] = C(0xf0e2ee), ['8'] = C(0xe8b0c0), ['9'] = C(0xc97f9a),
            ['a'] = C(0x232c4e), ['b'] = C(0x33416e), ['c'] = C(0x4c5e94),
            ['d'] = C(0x8597c0), ['e'] = C(0xb9c8e2), ['f'] = C(0xe6eef8), ['W'] = C(0xffffff),
            ['v'] = C(0x6b4552), ['u'] = C(0xb06d6e), ['t'] = C(0xe3a991), ['s'] = C(0xf6dccb),
            ['g'] = C(0xa8743a), ['h'] = C(0xe0b25c), ['i'] = C(0x6e3424), ['j'] = C(0xb05a32),
            ['k'] = C(0x7a1f34), ['l'] = C(0xc0384a), ['m'] = C(0xf07060), ['n'] = C(0xffc98a),
            ['o'] = C(0x173538), ['p'] = C(0x23565a), ['q'] = C(0x36807a), ['r'] = C(0x5aaa94), ['w'] = C(0x94d4b4), ['x'] = C(0xd0f0dc),
            ['y'] = C(0x5e7a32), ['z'] = C(0x9cba4a), ['A'] = C(0x2a8cc8), ['B'] = C(0x3ce0f0), ['C'] = C(0xa8f8ff),
        };

        static Color32 C(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public static Color32 K(char key) => Keys.TryGetValue(key, out var c) ? c : new Color32(255, 0, 255, 255);

        public static Color32 A(char key, float alpha) { var c = K(key); c.a = (byte)Mathf.RoundToInt(alpha * 255f); return c; }

        // 의미 이름(UI_SPEC 2절)
        public static Color32 Ink => K('0');
        public static Color32 Text => K('7');
        public static Color32 TextDim => K('5');
        public static Color32 TextInk => K('2');
        public static Color32 Line => K('3');
        public static Color32 Accent => K('B');
        public static Color32 AccentDark => K('A');
        public static Color32 Gold => K('h');
        public static Color32 Warm => K('n');
        public static Color32 Danger => K('l');
        public static Color32 DangerLight => K('m');
        public static Color32 Heal => K('w');
        public static Color32 BlockC => K('e');
        public static Color32 White => K('W');

        // 플레이스홀더 도트용 이름(같은 팔레트 안에서)
        public static Color32 Black => K('0');
        public static Color32 Shadow => K('3');
        public static Color32 Navy => K('a');
        public static Color32 Blue => K('c');
        public static Color32 Sky => K('d');
        public static Color32 Cyan => K('B');
        public static Color32 Silver => K('e');
        public static Color32 Skin => K('s');
        public static Color32 Moss => K('y');
        public static Color32 MossDark => K('o');
        public static Color32 Teal => K('q');
        public static Color32 Mint => K('w');
        public static Color32 Pink => K('8');
        public static Color32 Lavender => K('6');
        public static Color32 Rust => K('j');
        public static Color32 Red => K('l');
        public static Color32 Stone => K('4');
        public static Color32 StoneDark => K('2');

        /// <summary>종류 글자색(어두운 바탕): 공격 m, 강화 h, 방어 r, 회복 w.</summary>
        public static Color32 KindText(CardDef c) => c.Id == "potion" ? K('w') : c.Kind switch
        {
            CardKind.Attack => K('m'),
            CardKind.Buff => K('h'),
            _ => K('r'),
        };

        public static Color32 ForKind(CardKind k) => k switch
        {
            CardKind.Attack => K('l'),
            CardKind.Buff => K('h'),
            _ => K('q'),
        };

        public static string Hex(Color32 c) => $"#{c.r:x2}{c.g:x2}{c.b:x2}";
    }
}
