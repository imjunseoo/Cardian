using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 12-09 사용자 "이벤트 칸 UI도 상황에 맞는 그림으로 꾸며 줘": 글 이벤트·NPC 만남 창 왼쪽에 장면 그림.
    /// 새 그림 없이(PixelLab 못 씀) 있는 것만 겹쳐 만든다 — 전투 배경 층(숲·지하·회랑) + 지도 소품(iso_*) + 초상화 + 유실물 아이콘.
    /// 층 분위기(Look.Now.Gain)로 물들여 높은 층 이벤트는 노을·붉은 밤 빛으로 보인다.
    /// </summary>
    public sealed partial class TowerPanel
    {
        const int ArtK = 2; // 그림 1px = UI 2px(전투 화면은 3px) — 창 안에 장면이 넉넉히 들어오게

        /// <summary>(배경, 소품[(그림, 창 가운데 기준 x, 바닥에서 띄울 y)]) — 이벤트 id별 장면.</summary>
        static (string bg, (string art, int x, int y)[] props) Scene(TowerEvent ev, int floor)
        {
            string bg = floor > 17 ? "colonnade_bg" : floor > 15 ? "cellar_bg" : "forest_bg";
            switch (ev.Id)
            {
                case "ev_fallen_pack": return (bg, new[] { ("iso_rock_big", -38, 0), ("iso_fern", 30, 0), ("iso_mushrooms", 52, -2) });
                case "ev_lost_satchel": return (bg, new[] { ("iso_flowerbush", -40, 0), ("iso_crate", 6, 0), ("iso_bush", 46, 0) });
                case "ev_spring": return (bg, new[] { ("iso_water", -16, -4), ("iso_water_2", 16, -4), ("iso_rock", -54, 0), ("iso_fern", 52, 0) });
                case "ev_carved_wall": return ("cellar_bg", new[] { ("iso_mural_1", 0, 0), ("iso_rubble", -56, -2), ("iso_ruin_blocks", 54, 0) });
                case "ev_red_root": return (bg, new[] { ("iso_tree_red", -36, 0), ("iso_root_rune", 22, 0), ("iso_branch_red", 58, -2) });
                case "ev_echo": return ("colonnade_bg", new[] { ("iso_ruin_arch", 0, 0), ("iso_col_pillar_broken", -60, 0), ("iso_stone", 52, -2) });
                case "ev_leaf_fall": return (bg, new[] { ("iso_tree_red", 0, 0), ("iso_branch_red", -50, -2), ("iso_fern", 50, 0) });
                case "ev_old_camp": return (bg, new[] { ("iso_campfire", 0, 0), ("iso_log", -46, 0), ("iso_stump", 48, 0) });
                case "ev_glyph_stone": return ("cellar_bg", new[] { ("iso_rune_stone", 0, 0), ("iso_rubble", -52, -2), ("iso_stone", 50, 0) });
                case "ev_rest": return (bg, new[] { ("iso_campfire", 8, 0), ("iso_bench", -44, 0), ("iso_woodpile", 52, 0) });
                case "npc_dowin": return (bg, new[] { ("iso_campfire", 46, 0), ("iso_log", 70, 0) });
                case "npc_mirel": return (bg, new[] { ("iso_rune_stone", 50, 0), ("iso_fern", 74, 0) });
                case "npc_guruk": return (bg, new[] { ("iso_cart", 50, 0), ("iso_barrels", 78, 0) });
            }
            // 이야기 곁가지·벽화 등: 층에 맞는 소품
            return floor > 15
                ? (bg, new[] { ("iso_col_pillar_broken", -46, 0), ("iso_rubble", 8, -2), ("iso_ruin_blocks", 52, 0) })
                : (bg, new[] { ("iso_tree", -44, 0), ("iso_rock", 10, 0), ("iso_fern", 50, 0) });
        }

        /// <summary>창 안 (x, y, w, h)에 이벤트 장면을 그린다.</summary>
        void EventArt(RectTransform box, TowerEvent ev, int x, int y, int w, int h)
        {
            int floor = GameRoot.Instance?.State?.Run?.Floor ?? 1;
            var mood = Look.ForFloor(floor).Gain;
            var tint = new Color(Mathf.Clamp01(mood.r), Mathf.Clamp01(mood.g), Mathf.Clamp01(mood.b), 1f);
            var (bg, props) = Scene(ev, floor);

            Fill(box, '0', 1f, x - 2, y - 2, w + 4, h + 4);                    // 테두리(잉크)
            var win = Ui.Rect("Art", box).Place(x, y, w, h);
            win.gameObject.AddComponent<RectMask2D>();
            Fill(win, '1', 1f, 0, 0, w, h);

            // 전투 배경 층: 캔버스 왼쪽 아래 피벗(WorldView.AddBg와 같음) → 모두 같은 점에 맞춘다. 가운데 아래쪽을 보여 줌.
            var a = GameAssets.Instance;
            var parts = a.SpritesOf(bg);
            float ox = (w - Layout.WorldW * ArtK) / 2f, oy = -(Layout.WorldH * ArtK - h) * 0.3f;
            foreach (var layer in new[] { "sky", "far", "mid", "ground" })
                foreach (var ns in parts)
                {
                    string n = ns.name.Substring(bg.Length + 1).ToLowerInvariant();
                    if (n != layer && !n.StartsWith(layer + "_") && !n.EndsWith("_" + layer)) continue;
                    var img = Ui.Image(win, "Bg_" + layer, ns.sprite, Color.white);
                    var rt = img.rectTransform;
                    var s = ns.sprite;
                    rt.anchorMin = rt.anchorMax = Vector2.zero;
                    rt.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                    rt.sizeDelta = s.rect.size * ArtK;
                    rt.anchoredPosition = new Vector2(Mathf.Round(ox), Mathf.Round(oy));
                    var dt = layer == "sky" ? 0.84f : layer == "far" ? 0.78f : layer == "mid" ? 0.86f : 0.94f; // 먼 층일수록 어둡게(전투와 같음)
                    img.color = new Color(tint.r * dt, tint.g * dt, tint.b * (dt + 0.06f), 1f);
                    break;
                }

            // 바닥 줄(전투 배경의 땅 높이) 위에 소품
            int ground = h - Mathf.RoundToInt(oy + Layout.GroundY * ArtK);
            foreach (var (art, px, py) in props)
            {
                var sp = a.Sprite(art);
                if (sp == null) continue;
                int sw = (int)sp.rect.width * ArtK, sh = (int)sp.rect.height * ArtK;
                var img = Ui.Image(win, art, sp, tint);
                img.rectTransform.Place(w / 2 + px - sw / 2, ground - sh - py * ArtK + 6, sw, sh);
            }

            // NPC: 초상(창 왼쪽 아래, 이름판)
            if (ev.Npc != null && FieldDialogue.PortraitOf(ev.Title) is AnimSet face && face.defaultSprite != null)
            {
                var img = Ui.Image(win, "Face", face.defaultSprite);
                PixelSprite.Attach(img, 6, h - 118, 112, 112);
                var plate = a.UiSprite("ui_nameplate");
                if (plate != null) Ui.Image(win, "Plate", plate).rectTransform.Place(18, h - 18, 88, 16);
                else Fill(win, 'v', 1f, 18, h - 18, 88, 16);
                T(win, ev.Title, Ui.Small, '7', 18, h - 16, 88, 12, TMPro.TextAlignmentOptions.Midline);
            }

            // 위아래 옅은 그늘 → 글 창과 이어져 보이게
            Fill(win, '0', 0.25f, 0, 0, w, 6);
            Fill(win, '0', 0.35f, 0, h - 8, w, 8);
        }
    }
}
