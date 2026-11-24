"""region_panels.py - per-region panel designs (UI_SPEC 2-1). Variants for the user to choose from.

Each region panel is a 24x24 (or taller, for header variants) 9-slice: outline 0, bevel band in the
region colour, dark groove, centre fill. Used by mockup_regions.py and, once chosen, by build_ui.py.
"""
from __future__ import annotations

from uilib import K, bevel, blank, rect, ring, rivet

# region colour ramps (hi, body, shade) from cardian.gpl
RAMP = {
    "red": ("m", "l", "k"),        # A inventory  (user sketch: red)
    "blue": ("B", "A", "a"),       # B portrait   (user sketch: blue)
    "green": ("r", "q", "p"),      # C deck       (user sketch: green; teal-forest ramp)
    "violet": ("6", "5", "4"),     # E slots      (not in sketch; lavender fog)
    "brass": ("n", "h", "g"),
    "navy": ("c", "b", "a"),       # current look
}
RIVET = {"red": ("n", "h"), "blue": ("C", "B"), "green": ("x", "w"), "violet": ("W", "6"),
         "brass": ("W", "n"), "navy": ("h", "g")}


def region_panel(ramp, center="1", groove="0", band=2, header=None, h=24):
    """band = colour band width inside the 1px outline (1 bevel + band-1 body).
    header = (key, rows) -> a header strip of `rows` px under the frame, in colour `key`
    (the 9-slice top border then becomes 4 + rows + 1)."""
    hi, body, sh = RAMP[ramp]
    w = 24
    img = blank(w, h)
    rect(img, 0, 0, w, h, center)
    bevel(img, 0, 0, w, h, "0", hi, body, sh, ch=1)
    for i in range(1, band):
        ring(img, 1 + i, 1 + i, w - 2 - 2 * i, h - 2 - 2 * i, body)
    g = 1 + band
    rect(img, g + 1, g + 1, w - 2 * g - 2, h - 2 * g - 2, center)  # bevel() filled everything with body
    ring(img, g, g, w - 2 * g, h - 2 * g, groove)
    if header:
        key, rows = header
        rect(img, g + 1, g + 1, w - 2 * g - 2, rows, key)
        rect(img, g + 1, g + 1 + rows, w - 2 * g - 2, 1, groove)
    for (x, y) in ((1, 1), (w - 3, 1), (1, h - 3), (w - 3, h - 3)):
        rivet(img, x, y, *RIVET[ramp])
    return img


def inner_box(center, edge_dark="0", edge_light="b"):
    """Recessed inner box (like ui_panel) with a given centre colour."""
    img = blank(24, 24)
    rect(img, 0, 0, 24, 24, center)
    bevel(img, 0, 0, 24, 24, "0", edge_dark if edge_dark != "0" else "1", center, edge_light, ch=1)
    return img


# Variants shown to the user. Each: region -> (panel kwargs, inner centre, dim text, divider, header text)
# Header panels are 24x34 with a 9-slice top border of 24 (frame 4 + groove 1 + header 18 + groove 1).
HDR = dict(h=34)
VARIANTS = {
    "1_frame": {  # 1안 테두리: coloured 3px frames + a faint dark tint of the same hue inside
        "A": (dict(ramp="red", center="2", band=3), "1", "5", "4", None),
        "B": (dict(ramp="blue", center="a", band=3), "1", "5", "c", None),
        "C": (dict(ramp="green", center="o", band=3), "1", "5", "p", None),
        "E": (dict(ramp="violet", center="1", band=3), "a", "5", "3", None),
    },
    "2_header": {  # 2안 머리띠: 1안 + coloured title bars on the regions that have a title row (A, C)
        "A": (dict(ramp="red", center="1", band=3, header=("k", 18), **HDR), "a", "5", "3", "8"),
        "B": (dict(ramp="blue", center="1", band=3), "a", "5", "3", None),
        "C": (dict(ramp="green", center="1", band=3, header=("p", 18), **HDR), "a", "5", "3", "w"),
        "E": (dict(ramp="violet", center="1", band=3), "a", "5", "3", None),
    },
    "3_bold": {  # 3안 진한 바탕: whole region in its colour (closest to the sketch's blocks); dim text re-picked
        "A": (dict(ramp="red", center="k", band=3), "1", "8", "v", None),
        "B": (dict(ramp="blue", center="b", band=3), "a", "e", "c", None),
        "C": (dict(ramp="green", center="p", band=3), "o", "w", "q", None),
        "E": (dict(ramp="violet", center="3", band=3), "2", "6", "4", None),
    },
}
HEADER_BORDER = (6, 24, 6, 6)  # L, T, R, B for header panels
# "0 / 비어 있음 / 비활성" text colour per region (default 3); bold centres need lighter muted tones
ZERO = {"3_bold": {"A": "9", "B": "d", "C": "r", "E": "5"}}
