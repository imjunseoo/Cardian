using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Cardian.EditorTools
{
    /// <summary>
    /// 카드 글 넘침 검사(사용자 11-30 "카드 설명 텍스트가 잘리는 경우"): 게임과 같은 글꼴·크기로 재서, 자리보다 긴 글을 적는다.
    /// 실행: Unity -batchmode -executeMethod Cardian.EditorTools.TextAudit.Run (결과 Logs/text_audit.txt).
    /// </summary>
    public static class TextAudit
    {
        static TextMeshProUGUI _t;

        static Vector2 Measure(string s, float size, float wrapW)
        {
            if (string.IsNullOrEmpty(s)) return Vector2.zero;
            _t.font = Ui.FontFor(size, out float snapped);
            _t.fontSize = snapped;
            _t.textWrappingMode = wrapW > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            _t.font.TryAddCharacters(s);
            return _t.GetPreferredValues(s, wrapW > 0 ? wrapW : 9999f, 0f);
        }

        public static void Run()
        {
            var go = new GameObject("Audit", typeof(RectTransform));
            _t = go.AddComponent<TextMeshProUGUI>();
            _t.richText = true;
            _t.margin = Vector4.zero;
            var sb = new StringBuilder();
            int bad = 0;
            void Check(string where, string id, string s, float size, float w, float maxW, float maxH)
            {
                var v = Measure(s, size, w);
                bool over = (maxW > 0 && v.x > maxW + 0.5f) || (maxH > 0 && v.y > maxH + 0.5f);
                if (!over) return;
                bad++;
                sb.AppendLine($"{where}\t{id}\t{v.x:0}x{v.y:0} (자리 {maxW:0}x{maxH:0})\t{s}");
            }
            foreach (var c in Cards.All)
            {
                var tx = CardText.Get(c);
                Check("카드면.이름", c.Id, c.Name, Ui.Small, 0, 64, 0);
                Check("카드면.줄1", c.Id, tx.Line1, Ui.Tiny, 0, 62, 0);
                Check("카드면.줄2", c.Id, tx.Line2, Ui.Tiny, 0, 62, 0);
                Check("카드면.보너스", c.Id, tx.Bonus, Ui.Tiny, 0, 62, 0);
                Check("전투.설명", c.Id, tx.Long, Ui.Small, 216, 0, 26);
                Check("전투.보너스", c.Id, tx.BonusLong, Ui.Small, 0, 216, 0);
                Check("덱.설명", c.Id, tx.Long, Ui.Small, 232, 0, 26);
                Check("덱.보너스", c.Id, tx.BonusLong, Ui.Small, 0, 232, 0);
                Check("덱.한줄", c.Id, "“" + tx.Flavor + "”", Ui.Small, 0, 232, 0);
                Check("카드고르기.설명", c.Id, tx.Long, Ui.Small, 148, 0, 96);
                // 참고: 한 줄 높이
            }
            sb.Insert(0, $"넘침 {bad}곳 · 한 줄 높이 Small {Measure("가", Ui.Small, 0).y:0} / Tiny {Measure("가", Ui.Tiny, 0).y:0}\n");
            Object.DestroyImmediate(go);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/text_audit.txt", sb.ToString(), new UTF8Encoding(false));
            Debug.Log("[TextAudit] " + bad);
        }
    }
}
