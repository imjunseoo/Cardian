using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 탑 귀환 결산창 "탑 출근 기록"(Docs/UI_SPEC.md 17-1, 사용자 12-07 "결산창이 텍스트밖에 없어서 심심해").
    /// 길드에 내는 기록부 한 장(ui_paper + 도장): 이번 판 4칸 → 들고 나온 유실물 → (쓰러짐) 잃은 것 → 이 판에만 있던 것 → 기록.
    /// 분위기는 도장·제목·층 숫자 색·줄 색만 바꾼다(귀환 · 쓰러짐 · 정복). 나오는 차례가 있고, 클릭·Space면 다 보인다.
    /// </summary>
    public sealed partial class TowerPanel
    {
        const int PaperX = 200, PaperY = 40, PaperW = 560, PaperH = 460;

        static char RarityBorder(int r) => r >= Rarity.Legend ? 'g' : r >= Rarity.Epic ? '9' : r >= Rarity.Rare ? 'A' : 'u';

        /// <summary>결산창을 띄운다. 닫으면 done.</summary>
        public void RecordSheet(RunRecord rec, string title, Action done)
        {
            Close();
            _box = Ui.Rect("Box", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            _box.SetAsLastSibling();
            Ui.Image(_box, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.75f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            var ps = GameAssets.Instance.UiSprite("ui_paper");
            var paperImg = ps != null ? Ui.Image(_box, "Paper", ps) : Ui.Panel(_box, "Paper", dark: false);
            paperImg.raycastTarget = true;
            var paper = paperImg.rectTransform.Place(PaperX, PaperY, PaperW, PaperH);
            StartCoroutine(RecordCo(rec, title, paper, done));
        }

        sealed class Step { public float At; public Action Show; }

        IEnumerator RecordCo(RunRecord rec, string title, RectTransform paper, Action done)
        {
            var mine = _box;
            bool down = rec.Mode == "down", clear = rec.Mode == "clear";
            char titleCol = down ? 'l' : clear ? 'i' : 'k', floorCol = down ? 'l' : clear ? 'i' : '2';
            var steps = new List<Step>();
            float t = 0f;
            void At(float delay, Action a) { t += delay; steps.Add(new Step { At = t, Show = a }); }
            RectTransform Hidden(string name) { var r = Ui.Rect(name, paper).Place(0, 0, PaperW, PaperH); r.gameObject.SetActive(false); return r; }
            void HLine(RectTransform p, int y, char col) => Ui.Image(p, "Line", Placeholder.White(), (Color)Palette.K(col)).rectTransform.Place(16, y, 528, 1);

            // 1. 머리 · 제목 · 이번 판 4칸(숫자는 세며 오름)
            T(paper, $"탑 출근 기록 · {rec.Runs}번째 출근", Ui.Tiny, 'v', 16, 14, 300, 10);
            T(paper, title, Ui.Big, titleCol, 16, 28, 400, 14);
            HLine(paper, 66, clear ? 'g' : 't');
            if (clear) HLine(paper, 68, 'h');
            string[] names = { "도달한 층", "쓰러뜨린 적", "만난 일", "받은 카드" };
            int[] vals = { rec.Floor, rec.Kills, rec.Events, rec.Cards.Count };
            string[] units = { "층", "", "", "장" };
            var valTexts = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                T(paper, names[i], Ui.Tiny, 'v', 16 + 132 * i, 74, 124, 10);
                valTexts[i] = T(paper, "0" + units[i], Ui.Big, i == 0 ? floorCol : '2', 16 + 132 * i, 88, 124, 14);
            }
            if (rec.NewBestFloor)
            {
                var nb = T(paper, "새 기록", Ui.Tiny, 'k', 16 + 6 + 8 * (rec.Floor.ToString().Length + 1) + 4, 90, 60, 10);
                nb.gameObject.SetActive(false);
                At(0.35f, () => nb.gameObject.SetActive(true));
            }
            HLine(paper, 110, 't');

            // 2. 들고 나온 유실물(같은 id는 한 칸 ×n, 값 큰 것부터)
            var keptRoot = Hidden("Kept");
            T(keptRoot, "들고 나온 유실물", Ui.Tiny, 'v', 16, 118, 200, 10);
            T(keptRoot, $"{rec.Kept.Count}개 · {rec.KeptValue}닢", Ui.Small, '2', 344, 117, 200, 12, TextAlignmentOptions.MidlineRight);
            if (rec.NewBestValue && rec.KeptValue > 0) T(keptRoot, "새 기록", Ui.Tiny, 'k', 384, 118, 60, 10, TextAlignmentOptions.MidlineRight); // 오른쪽 합계 왼쪽
            At(0.35f, () => keptRoot.gameObject.SetActive(true));
            var kept = Group(rec.Kept);
            int keptRows = down ? 1 : 2, keptMax = 13 * keptRows;
            if (kept.Count == 0) T(keptRoot, down ? "없음 — 안전 칸이 비어 있었다" : "없음", Ui.Small, 'v', 16, 146, 300, 12);
            for (int k = 0; k < kept.Count && k < keptMax; k++)
            {
                bool over = k == keptMax - 1 && kept.Count > keptMax;
                int x = 16 + 40 * (k % 13), y = 134 + 50 * (k / 13);
                var cell = LootCell(paper, kept[k], x, y, over ? kept.Count - keptMax + 1 : 0, false);
                cell.gameObject.SetActive(false);
                At(0.04f, () => { cell.gameObject.SetActive(true); });
            }

            // 3. 쓰러짐: 잃은 것(흐리게 · 빨간 줄)
            if (down)
            {
                var lostRoot = Hidden("Lost");
                T(lostRoot, "잃은 것 — 가방째 두고 옴", Ui.Tiny, 'l', 16, 186, 300, 10);
                T(lostRoot, $"−{rec.LostValue}닢", Ui.Big, 'l', 344, 184, 200, 14, TextAlignmentOptions.MidlineRight);
                var lost = Group(rec.Lost);
                int n = Math.Min(13, lost.Count);
                for (int k = 0; k < n; k++)
                {
                    bool over = k == 12 && lost.Count > 13;
                    LootCell(lostRoot, lost[k], 16 + 40 * k, 200, over ? lost.Count - 12 : 0, true);
                }
                if (lost.Count == 0) T(lostRoot, "없음", Ui.Small, 'v', 16, 212, 300, 12);
                var strike = Ui.Image(lostRoot, "Strike", Placeholder.White(), (Color)Palette.K('l')).rectTransform;
                strike.Place(14, 217, 0, 1);
                int strikeW = 40 * n;
                At(0.15f, () => lostRoot.gameObject.SetActive(true));
                for (int i = 1; i <= 5; i++) { int w = strikeW * i / 5; At(0.04f, () => strike.Place(14, 217, w, 1)); }
            }

            // 4. 이 판에만 있던 것 · 기록
            var goneRoot = Hidden("Gone");
            T(goneRoot, "이 판에만 있던 것 — 마을엔 못 가져옴", Ui.Tiny, 'v', 16, 256, 360, 10);
            T(goneRoot, $"아티팩트 {rec.Artifacts.Count}개", Ui.Small, '2', 344, 255, 200, 12, TextAlignmentOptions.MidlineRight);
            if (rec.Artifacts.Count == 0) T(goneRoot, "아티팩트 없음", Ui.Tiny, 'v', 16, 280, 200, 10);
            for (int i = 0; i < rec.Artifacts.Count && i < 15; i++)
            {
                var sp = LootPanel.RelicArt(rec.Artifacts[i]);
                var img = Ui.Image(goneRoot, "Art", sp != null ? sp : Placeholder.White(), sp != null ? new Color(1f, 1f, 1f, 0.3f) : (Color)Palette.A('v', 0.3f));
                img.preserveAspect = true;
                img.rectTransform.Place(16 + 36 * i, 270, 32, 32);
            }
            var cardNames = new List<string>();
            foreach (var id in rec.Cards) { var c = Cards.Get(id); if (c != null) cardNames.Add(c.Name); }
            string cardLine = cardNames.Count == 0 ? "받은 카드 없음" : "받은 카드: " + (cardNames.Count > 6 ? string.Join(" · ", cardNames.GetRange(0, 6)) + $" … 외 {cardNames.Count - 6}장" : string.Join(" · ", cardNames));
            T(goneRoot, cardLine, Ui.Small, cardNames.Count == 0 ? 'v' : '2', 16, 308, 528, 12);
            HLine(goneRoot, 328, clear ? 'g' : 't');
            if (clear) HLine(goneRoot, 330, 'h');
            T(goneRoot, "기록", Ui.Tiny, 'v', 16, 336, 60, 10);
            T(goneRoot, $"최고 {rec.BestFloor}층 · 한 판 최고 {rec.BestValue}닢", Ui.Small, '2', 16, 350, 400, 12);
            T(goneRoot, $"보관함 {rec.StashCount}개 — 보로·구룩에게 팔 수 있어요 (B: 보관함)", Ui.Small, '2', 16, 368, 528, 12);
            var extra = new List<string>();
            if (rec.Goal != null) extra.Add(rec.GoalDone ? $"길드 목표 \"{rec.Goal}\" 달성 +{rec.GoalReward}닢" : $"길드 목표 \"{rec.Goal}\" 못 이룸");
            if (rec.DeckRefilled > 0) extra.Add($"덱 10장을 채우려 빼 둔 패 {rec.DeckRefilled}장을 도로 넣음");
            if (Tower.ConditionOf(rec.Condition) is RunCondition rc) extra.Add($"조건: {rc.Name}" + (rec.GreedBonus > 0 ? $" — 보너스 +{rec.GreedBonus}닢" : ""));
            if (extra.Count > 0) T(goneRoot, string.Join(" · ", extra), Ui.Small, rec.GoalDone ? 'k' : '2', 16, 386, 528, 12);
            At(0.15f, () => goneRoot.gameObject.SetActive(true));

            // 5. 도장 쿵
            var sealRoot = Hidden("Seal");
            var seal = GameAssets.Instance.Sprite("ui_seal/" + rec.Mode);
            var sealImg = Ui.Image(sealRoot, "SealImg", seal != null ? seal : Placeholder.White(), seal != null ? (Color?)null : (Color)Palette.A(titleCol, 0.3f));
            if (seal != null) Ui.PlaceSprite(sealImg, 488, 8, 56, 56); else sealImg.rectTransform.Place(488, 8, 56, 56);
            T(sealRoot, down ? "쓰러짐" : clear ? "정복" : "귀환", Ui.Big, down ? 'l' : clear ? 'i' : 'A', 488, 29, 56, 14, TextAlignmentOptions.Midline);
            At(0.2f, () =>
            {
                sealRoot.gameObject.SetActive(true);
                AudioManager.SfxOr(clear ? "sfx_reward" : "sfx_stamp", "sfx_stamp", 0.8f);
                if (_box == mine) StartCoroutine(Thump(paper, clear ? 2 : 1));
            });

            // 버튼(처음부터 누를 수 있음 — 누르면 남은 차례를 건너뛰지 않고 바로 닫음)
            bool closed = false;
            void Finish() { if (closed) return; closed = true; Close(); done?.Invoke(); }
            B(paper, "확인", 220, 420, 120, 26, Finish);

            // 나오는 차례: 종이 y +8 → 0, 숫자 세기, 나머지는 시간표대로. 클릭·Space면 다 보임
            float clock = 0f; int next = 0;
            float slide = 0f;
            while (_box == mine && !closed)
            {
                float dt = Time.unscaledDeltaTime;
                clock += dt;
                if (slide < 0.1f) { slide += dt; int off = Mathf.Max(0, 8 - 4 * Mathf.FloorToInt(slide / 0.05f)); paper.Place(PaperX, PaperY + off, PaperW, PaperH); }
                float k01 = Mathf.Clamp01(clock / 0.3f);
                for (int i = 0; i < 4; i++) valTexts[i].text = Mathf.RoundToInt(vals[i] * k01) + units[i];
                bool skip = (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
                if (skip && next < steps.Count) { while (next < steps.Count) steps[next++].Show(); clock = Mathf.Max(clock, 0.3f); }
                else if (skip && next >= steps.Count && clock > 0.5f && Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) Finish();
                while (next < steps.Count && steps[next].At <= clock)
                {
                    steps[next++].Show();
                    if (next % 3 == 0) AudioManager.SfxOr("sfx_ui_click", "sfx_ui_hover", 0.25f);
                }
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && next >= steps.Count) Finish();
                yield return null;
            }
        }

        IEnumerator Thump(RectTransform paper, int times)
        {
            for (int i = 0; i < times; i++)
            {
                if (paper == null) yield break;
                paper.Place(PaperX, PaperY + 2, PaperW, PaperH);
                yield return new WaitForSecondsRealtime(0.04f);
                if (paper == null) yield break;
                paper.Place(PaperX, PaperY, PaperW, PaperH);
                yield return new WaitForSecondsRealtime(0.04f);
            }
        }

        /// <summary>같은 id를 한 칸으로(값 큰 것부터).</summary>
        static List<(string id, int n)> Group(List<string> ids)
        {
            var order = new List<string>();
            var count = new Dictionary<string, int>();
            foreach (var id in ids) { if (!count.ContainsKey(id)) { count[id] = 0; order.Add(id); } count[id]++; }
            var l = new List<(string, int)>();
            foreach (var id in order) l.Add((id, count[id]));
            l.Sort((a, b) => ((Loot.Get(b.Item1)?.Value ?? 0) * b.Item2).CompareTo((Loot.Get(a.Item1)?.Value ?? 0) * a.Item2));
            return l;
        }

        /// <summary>유실물 칸 하나(36×36, 등급 색 테두리 · 그림 · ×n · 값). overflow > 0이면 "+n" 칸.</summary>
        static RectTransform LootCell(RectTransform parent, (string id, int n) g, int x, int y, int overflow, bool lost)
        {
            var d = Loot.Get(g.id);
            var root = Ui.Rect("Cell", parent).Place(0, 0, PaperW, PaperH);
            Ui.Image(root, "Border", Placeholder.White(), (Color)Palette.K(lost ? 'u' : RarityBorder(d?.Rarity ?? 0))).rectTransform.Place(x, y, 36, 36);
            Ui.Image(root, "In", Placeholder.White(), (Color)Palette.K('t')).rectTransform.Place(x + 1, y + 1, 34, 34);
            if (overflow > 0)
            {
                T(root, $"+{overflow}", Ui.Small, 'v', x, y + 12, 36, 12, TextAlignmentOptions.Midline);
                return root;
            }
            var sp = LootPanel.LootArt(d);
            if (sp != null)
            {
                var img = Ui.Image(root, "Art", sp, lost ? new Color(1f, 1f, 1f, 0.2f) : Color.white);
                img.preserveAspect = true;
                img.rectTransform.Place(x + 2, y + 2, 32, 32);
            }
            if (g.n > 1)
            {
                Ui.Image(root, "CountBg", Placeholder.White(), (Color)Palette.K('s')).rectTransform.Place(x + 22, y + 1, 13, 10);
                T(root, "×" + g.n, Ui.Tiny, '2', x + 22, y + 1, 13, 10, TextAlignmentOptions.Midline);
            }
            int v = (d?.Value ?? 0) * g.n;
            T(root, (lost ? "−" : "") + v + "닢", Ui.Tiny, lost ? 'l' : '2', x - 2, y + 38, 40, 10, TextAlignmentOptions.Midline);
            return root;
        }
    }
}
