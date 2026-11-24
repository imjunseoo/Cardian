"""mockup_regions.py - 1920x1080 mockups of the region-colour variants (user picks one).

Game area (D) = the latest real build screenshot (Docs/shots, read-only) scaled to the UI grid, so the
mockup shows the real forest/heroine/goblin; A/B/C/E are redrawn by mockup.py with each variant's panels.
Run: python ArtSource/ui/src/mockup_regions.py -> ArtSource/ui/mockups/regions_*.png
"""
from __future__ import annotations

import os
import sys

from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mockup as M  # noqa: E402
import region_panels as RP  # noqa: E402
from uilib import px  # noqa: E402

SHOT = os.path.join(M.ROOT, "Docs", "shots", "build_v015_plan.png")


def install(variant):
    """Put the variant's panel sprites into the mockup sprite table and theme."""
    for r, (pk, inner, dim, line, head) in RP.VARIANTS[variant].items():
        M.S[f"ui_panel_r{r}"] = px.to_rgba(RP.region_panel(**pk))
        M.S[f"ui_inner_r{r}"] = px.to_rgba(RP.inner_box(inner))
        M.BORDERS[f"ui_panel_r{r}"] = RP.HEADER_BORDER if pk.get("header") else (6, 6, 6, 6)
        M.THEME[r] = dict(panel=f"ui_panel_r{r}", inner=f"ui_inner_r{r}", dim=dim, line=line, head=head,
                          zero=RP.ZERO.get(variant, {}).get(r, "3"))


def render(variant):
    install(variant)
    cv = M.Canvas()
    world = Image.open(SHOT).convert("RGBA").resize((960, 540), Image.NEAREST).crop((240, 0, 960, 420))
    cv.paste(world, 240, 0)
    M.draw_inventory(cv, ["guard", "potion", "parry", "slash", "hone", None], hover=1, detail="potion")
    M.draw_portrait(cv, 34, 40, 0, [("hone", 1), ("parry", 1)], hint="날 세우기: 공격 ×1.5")
    M.draw_deck(cv, 6, 2, top_discard="arcane_slash")
    M.draw_slots(cv, ["chain_thrust", "hone", "parry"], ["filled"] * 3,
                 [("sword", "18", M.C("n"), ["2회 타격", "×1.5 +2"]), ("hone", "강화", M.C("h"), ["→ ①③ 강화"]),
                  ("parry", "패링", M.C("B"), ["노리면 경합"])], "normal", totals=(18, 0))
    M.finish(cv, f"regions_{variant}.png")


if __name__ == "__main__":
    M.S = M.load_sprites()
    for v in (sys.argv[1:] or list(RP.VARIANTS)):
        render(v)
