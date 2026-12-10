using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 12-08 재미 요소 창 다듬기(사용자 "새로 추가된 UI들 디자인 고도화"): 출근 조건표(종이 + 표 셋) · 구룩의 노점(초상 + 물건 줄) · 쉼터 패 고르기(카드 그림 격자).
    /// 새 그림 없이 있는 것(ui_paper · ui_icons · 카드 그림 · 아티팩트 아이콘 · 초상화)만 쓴다.
    /// </summary>
    public sealed partial class TowerPanel
    {
        static Image IconAt(RectTransform p, string icon, int x, int y, int box, int k = 1) => SpriteAt(p, GameAssets.Instance.UiIcon(icon), x, y, box, box, k);

        /// <summary>잘린 그림의 보이는 픽셀을 bw×bh 칸 가운데에 k배로(피벗 무시 — 아이콘 크기가 16·32 섞여 있어도 가운데).</summary>
        static Image SpriteAt(RectTransform p, Sprite s, int x, int y, int bw, int bh, int k)
        {
            var img = Ui.Image(p, "Icon", s, Color.white);
            if (s == null) { img.color = new Color(1, 1, 1, 0.15f); img.rectTransform.Place(x + 4, y + 4, bw - 8, bh - 8); return img; }
            while (k > 1 && ((int)s.rect.width * k > bw || (int)s.rect.height * k > bh)) k--; // 칸을 넘으면 한 단계씩 줄임
            int w = (int)s.rect.width * k, h = (int)s.rect.height * k;
            img.type = Image.Type.Simple;
            img.rectTransform.Place(x + (bw - w) / 2, y + (bh - h) / 2, w, h);
            return img;
        }

        static Image Fill(RectTransform p, char col, float a, int x, int y, int w, int h, bool raycast = false)
        {
            var img = Ui.Image(p, "Fill", Placeholder.White(), (Color)Palette.A(col, a), raycast);
            img.rectTransform.Place(x, y, w, h);
            return img;
        }

        /// <summary>딤 + 가운데 종이 한 장(ui_paper, 없으면 밝은 패널).</summary>
        RectTransform OpenPaper(int w, int h)
        {
            Close();
            _box = Ui.Rect("Box", _root).Place(0, 0, Layout.UiW, Layout.UiH);
            _box.SetAsLastSibling();
            Ui.Image(_box, "Dim", Placeholder.White(), (Color)Palette.A('0', 0.6f), raycast: true).rectTransform.Place(0, 0, Layout.UiW, Layout.UiH);
            var ps = GameAssets.Instance.UiSprite("ui_paper");
            var img = ps != null ? Ui.Image(_box, "Paper", ps) : Ui.Panel(_box, "Paper", dark: false);
            img.raycastTarget = true;
            return img.rectTransform.Place((Layout.UiW - w) / 2, (Layout.UiH - h) / 2, w, h);
        }

        // ───────────── 오늘의 출근 조건 ─────────────

        static (char col, string icon) CondLook(string id) => id switch
        {
            "greed" => ('h', "coin"),
            "bare" => ('5', "bag"),
            "glass" => ('l', "hp"),
            "hunt" => ('k', "sword"),
            "haste" => ('A', "time"),
            _ => ('4', "quest"),
        };

        /// <summary>오늘의 출근 조건(12-08): 길드 출근 조건표(종이)에 표 셋 — 색 띠 · 큰 아이콘 · 위험/보상 두 칸. 표를 누르면 그 조건, [평소대로 간다] = null.</summary>
        public void ChooseCondition(List<RunCondition> offer, Action<RunCondition> picked)
        {
            const int tw = 180, th = 196, gap = 12;
            int n = offer.Count, w = Math.Max(420, n * tw + (n - 1) * gap + 48), h = 340;
            var paper = OpenPaper(w, h);
            T(paper, "모른힐 지부 · 출근 조건표", Ui.Tiny, 'v', 24, 16, 300, 10);
            T(paper, "오늘의 출근 조건", Ui.Big, 'k', 24, 30, 300, 14);
            T(paper, "하나를 고르면 더 위험해지는 대신 더 챙겨 온다.", Ui.Small, 'v', 24, 50, w - 48, 12);
            Fill(paper, 't', 1f, 24, 68, w - 48, 1);
            int x0 = (w - (n * tw + (n - 1) * gap)) / 2;
            for (int i = 0; i < n; i++)
            {
                var c = offer[i];
                var (col, icon) = CondLook(c.Id);
                int bx = x0 + i * (tw + gap), by = 80;
                var tk = Ui.Rect("Ticket_" + c.Id, paper).Place(bx, by, tw, th);
                var edge = Fill(tk, 'v', 0.9f, 0, 0, tw, th);
                Ui.Panel(tk, "Bg", dark: true).rectTransform.Place(2, 2, tw - 4, th - 4);
                Fill(tk, col, 0.95f, 2, 2, tw - 4, 22);
                T(tk, c.Name, Ui.Small, '0', 2, 6, tw - 4, 14, TextAlignmentOptions.Midline);
                Fill(tk, '0', 0.45f, tw / 2 - 34, 30, 68, 62);
                SpriteAt(tk, GameAssets.Instance.UiIcon(icon), tw / 2 - 34, 30, 68, 62, 4);
                var parts = (c.Desc ?? "").Split(new[] { " · " }, 2, StringSplitOptions.None);
                Fill(tk, 'k', 1f, 10, 98, 30, 12);
                T(tk, "위험", Ui.Tiny, '7', 10, 99, 30, 10, TextAlignmentOptions.Midline);
                T(tk, parts[0], Ui.Small, 'm', 10, 112, tw - 20, 28, TextAlignmentOptions.TopLeft, wrap: true);
                Fill(tk, 'p', 1f, 10, 144, 30, 12);
                T(tk, "보상", Ui.Tiny, '7', 10, 145, 30, 10, TextAlignmentOptions.Midline);
                T(tk, parts.Length > 1 ? parts[1] : "", Ui.Small, 'w', 10, 158, tw - 20, 30, TextAlignmentOptions.TopLeft, wrap: true);
                T(tk, (i + 1).ToString(), Ui.Tiny, '4', tw - 16, 30, 10, 10, TextAlignmentOptions.Midline);
                var hit = Fill(tk, '0', 0f, 0, 0, tw, th, raycast: true);
                var click = hit.gameObject.AddComponent<UiClick>();
                var cond = c;
                click.Left = () => { AudioManager.SfxOr("sfx_stamp", "sfx_ui_confirm", 0.7f); Close(); picked?.Invoke(cond); };
                click.Hover = on =>
                {
                    edge.color = on ? new Color(1f, 0.85f, 0.4f, 1f) : (Color)Palette.A('v', 0.9f);
                    tk.Place(bx, on ? by - 3 : by, tw, th);
                    if (on) AudioManager.SfxOr("sfx_ui_hover", "sfx_ui_click", 0.35f);
                };
            }
            T(paper, "고른 조건은 이번 판 내내 붙는다.", Ui.Tiny, 'v', 24, h - 32, 220, 10);
            B(paper, "평소대로 간다", w / 2 - 70, h - 40, 140, 26, () => { Close(); picked?.Invoke(null); });
        }

        // ───────────── 구룩의 노점 ─────────────

        public sealed class ShopItem { public string Kind, Id, Name, Desc; public int Price; }

        /// <summary>
        /// 구룩의 노점(12-08): 왼쪽 = 구룩 초상 · 이름 · 한마디, 오른쪽 = 물건 줄(그림 칸 · 이름(등급 색) · 효과 · 종류 · 값 · [산다]).
        /// buy가 true면 그 줄이 빠지고 다시 그린다. [가던 길 간다] = done.
        /// </summary>
        public void Shop(List<ShopItem> stock, int silver, Func<ShopItem, bool> buy, Action done)
        {
            const int w = 640, rowH = 58, lx = 152, rw = w - lx - 16;
            int h = Math.Max(300, 58 + Math.Max(1, stock.Count) * rowH + 52);
            var box = Open(w, h);
            T(box, "구룩의 노점", Ui.Big, 'h', 16, 14, 200, 16);
            IconAt(box, "coin", w - 124, 8, 28, 2);
            T(box, $"{silver}닢", Ui.Big, '7', w - 94, 14, 78, 16);
            Fill(box, '3', 1f, 16, 38, w - 32, 1);

            // 왼쪽: 초상 · 이름판 · 한마디
            var bgS = GameAssets.Instance.UiSprite("ui_portrait_bg");
            var faceBg = Ui.Image(box, "FaceBg", bgS != null ? bgS : Placeholder.White(), bgS != null ? (Color?)null : (Color)Palette.K('1'));
            PixelSprite.Attach(faceBg, 16, 48, 112, 112);
            var set = FieldDialogue.PortraitOf("구룩");
            var face = Ui.Image(box, "Face", set != null ? set.defaultSprite : Placeholder.Portrait());
            PixelSprite.Attach(face, 16, 48, 112, 112);
            var plateS = GameAssets.Instance.UiSprite("ui_nameplate");
            if (plateS != null) Ui.Image(box, "Plate", plateS).rectTransform.Place(28, 154, 88, 18);
            else Fill(box, 'v', 1f, 28, 154, 88, 18);
            T(box, "구룩", Ui.Small, '7', 28, 157, 88, 12, TextAlignmentOptions.Midline);
            string say = stock.Count == 0 ? "“다 팔렸어. 다음에 또 와, 크크.”" : "“탑 안이라 값이 좀 세. 깎아 달란 말은 마, 크크.”";
            T(box, say, Ui.Small, '6', 16, 182, 124, 72, TextAlignmentOptions.TopLeft, wrap: true);

            // 오른쪽: 물건 줄
            for (int i = 0; i < stock.Count; i++)
            {
                var it = stock[i];
                int y = 48 + i * rowH;
                var (name, rarity, kind, art) = ShopLook(it);
                char rc = Rarity.Col(rarity);
                bool afford = silver >= it.Price;
                Fill(box, '0', 0.35f, lx, y, rw, rowH - 6);
                Fill(box, rc, 1f, lx, y, 3, rowH - 6);
                Fill(box, '0', 0.6f, lx + 10, y + 2, 64, 48);
                if (it.Kind == "card" && art != null) Ui.PlaceSprite(Ui.Image(box, "Art", art), lx + 10, y + 2, 64, 48);
                else if (it.Kind == "art") SpriteAt(box, LootPanel.RelicArt(it.Id), lx + 10, y + 2, 64, 48, 2);
                else SpriteAt(box, GameAssets.Instance.UiIcon("heart"), lx + 10, y + 2, 64, 48, 3);
                T(box, name, Ui.Small, rc, lx + 84, y + 4, 260, 12);
                T(box, it.Desc, Ui.Small, '6', lx + 84, y + 20, 270, 12);
                T(box, kind, Ui.Tiny, '4', lx + 84, y + 36, 260, 10);
                IconAt(box, "coin", lx + rw - 124, y + 12, 26, 2);
                T(box, $"{it.Price}", Ui.Big, afford ? 'h' : 'l', lx + rw - 96, y + 16, 30, 16);
                var item = it;
                B(box, afford ? "산다" : "모자람", lx + rw - 64, y + 12, 56, 26, () => { if (buy(item)) Shop(stock, silver - item.Price, buy, done); });
            }
            if (stock.Count == 0) T(box, "빈 좌판", Ui.Small, '4', lx, 48 + 18, rw, 14, TextAlignmentOptions.Midline);
            B(box, "가던 길 간다", w / 2 - 60, h - 38, 120, 26, () => { Close(); done?.Invoke(); });
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoClick(() => { Close(); done?.Invoke(); }));
        }

        /// <summary>노점 물건의 보이는 이름 · 등급 · 종류 글 · 카드 그림.</summary>
        static (string name, int rarity, string kind, Sprite art) ShopLook(ShopItem it)
        {
            if (it.Kind == "card" && Cards.Get(it.Id) is CardDef c) return (c.Name, c.Rarity, $"카드 · {Rarity.Name(c.Rarity)} · 이 판 덱에 들어간다", GameAssets.Instance.CardArt(c.Id));
            if (it.Kind == "art" && Artifacts.Get(it.Id) is ArtifactDef a) return (a.Name, a.Rarity, $"아티팩트 · {Rarity.Name(a.Rarity)} · 이 판에서만", null);
            return (it.Name, 0, "바로 마신다", null);
        }

        // ───────────── 쉼터: 패 고르기(덜어 내기 · 벼리기) ─────────────

        /// <summary>
        /// 쉼터 패 고르기(12-08): 이 판 덱의 카드 종류마다 카드 그림 한 장(×장수). 누르면 고르고(아래에 자세히) [덜어 낸다 / 날을 세운다]로 확정, 더블클릭은 바로.
        /// hone = 벼리기(카드 아래에 붙는 값 미리보기). [그만두기] = null.
        /// </summary>
        public void ChooseRemove(List<(CardDef d, int n)> rows, Action<CardDef> picked, string title = null, string sub = null, bool hone = false)
        {
            const int cw = 92, ch = 120, perRow = 6;
            int count = Math.Min(rows.Count, perRow * 2);
            int cols = Math.Max(1, Math.Min(perRow, count)), lines = Math.Max(1, (count + perRow - 1) / perRow);
            int w = Math.Max(460, cols * cw + 40), h = 70 + lines * ch + 92;
            var box = Open(w, h);
            IconAt(box, hone ? "whet" : "discard", 12, 6, 30, 2);
            T(box, title ?? "덜어 낼 패를 고른다 (이 판에서만)", Ui.Big, 'h', 46, 14, w - 60, 16);
            int total = 0;
            foreach (var r in rows) total += r.n;
            T(box, sub ?? $"덱이 얇을수록 좋은 패가 자주 손에 온다 · 지금 이 판 덱 {total}장", Ui.Small, '5', 46, 34, w - 60, 12);
            int x0 = (w - cols * cw) / 2, y0 = 56;
            int sel = -1;
            var hl = new List<Image>();
            TextMeshProUGUI detail = null;
            RectTransform okRt = null;
            void Pick(int i)
            {
                sel = i;
                for (int k = 0; k < hl.Count; k++) hl[k].enabled = k == i;
                if (detail != null) detail.text = i >= 0 ? $"{rows[i].d.Name} — {CardText.Get(rows[i].d).Long}" : "카드를 누르면 여기에 자세히 나온다.";
                if (okRt != null) okRt.gameObject.SetActive(i >= 0);
                if (i >= 0) AudioManager.SfxOr("sfx_card_pick", "sfx_ui_click", 0.6f);
            }
            for (int i = 0; i < count; i++)
            {
                var (d, n) = rows[i];
                int x = x0 + (i % perRow) * cw + (cw - CardWidget.W) / 2, y = y0 + (i / perRow) * ch;
                var hs = GameAssets.Instance.Sprite("ui_card_hl/select");
                var hi = Ui.Image(box, "Hl", hs != null ? hs : Placeholder.Outline(80, 104, Palette.Accent));
                if (hs != null) Ui.PlaceSprite(hi, x - 4, y - 4, 80, 104); else hi.rectTransform.Place(x - 4, y - 4, 80, 104);
                hi.enabled = false;
                hl.Add(hi);
                var cwgt = CardWidget.Create(box, d, null, x, y);
                var cg = cwgt.GetComponent<CanvasGroup>();
                if (cg != null) { cg.blocksRaycasts = false; cg.interactable = false; }
                Destroy(cwgt);
                // 카드 아래 한 줄: 장수(· 벼림 미리보기)
                T(box, $"×{n}장", Ui.Tiny, '6', x - 10, y + CardWidget.H + 5, CardWidget.W + 20, 10, TextAlignmentOptions.Midline).gameObject.SetActive(!hone);
                if (hone) T(box, $"×{n} · {HonePreview(d)}", Ui.Tiny, 'w', x - 10, y + CardWidget.H + 5, CardWidget.W + 20, 10, TextAlignmentOptions.Midline);
                var hit = Fill(box, '0', 0f, x, y, CardWidget.W, CardWidget.H, raycast: true);
                var click = hit.gameObject.AddComponent<UiClick>();
                int idx = i;
                click.Left = () => Pick(idx);
                click.Double = () => { Close(); picked?.Invoke(rows[idx].d); };
                click.Right = () => Pick(-1);
            }
            Fill(box, '3', 1f, 16, h - 84, w - 32, 1);
            detail = T(box, "", Ui.Small, '7', 20, h - 78, w - 40, 30, TextAlignmentOptions.TopLeft, wrap: true);
            okRt = Ui.Rect("Ok", box).Place(w / 2 - 136, h - 40, 128, 26);
            var ok = Ui.Button(okRt, "OkBtn", hone ? "날을 세운다" : "덜어 낸다", () => { if (sel >= 0) { Close(); picked?.Invoke(rows[sel].d); } }, "ui_button_start");
            ok.GetComponent<RectTransform>().Place(0, 0, 128, 26);
            B(box, "그만두기", w / 2 + 8, h - 40, 128, 26, () => { Close(); picked?.Invoke(null); });
            Pick(-1);
            if (DebugAutomation.Flag("-cdTowerAuto")) StartCoroutine(AutoClick(() => { Close(); picked?.Invoke(rows.Count > 0 ? rows[0].d : null); }));
            else if (DebugAutomation.Flag("-cdMenuPick") && rows.Count > 0) Pick(0); // 캡처용: 첫 카드를 고른 상태
        }

        /// <summary>벼리면 붙는 값(BattleModel.ComputePlan과 같은 셈).</summary>
        static string HonePreview(CardDef d)
        {
            if (d.Kind == CardKind.Attack) return $"피해 +{Math.Max(2, d.Value / 3)}"; // 연타는 한 타 +1(부제에 적음)
            return $"방어도 +{BattleModel.HonedBlock}";
        }
    }
}
