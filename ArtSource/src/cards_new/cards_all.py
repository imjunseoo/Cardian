"""Build all 22 new card pictures (review copies) and the look sheet.
  ArtSource/cards_new/card_<id>.aseprite (64x48, layer `art`) — NOT in Assets
  ArtSource/previews/cards_new/cards_22_by_tree.png (rows = warrior / arcane / chain, last row = the old cards)
Run: python ArtSource/src/cards_new/cards_all.py [--no-build]"""
import cards_tree as ct
import cards_more as cm
from cards_tree import *

TREES = [("warrior", ["flash_cut", "horizontal_slash", "power_up", "deep_slash", "flurry", "brace", "crush", "resolve"]),
         ("arcane", ["mana_burst", "imbue", "arcane_pierce", "overcharge", "mana_veil", "twin_wave", "star_cleave"]),
         ("chain", ["chain_frenzy", "shuriken", "smoke_bomb", "chain_bind", "caltrops", "chain_skewer", "weight_hook"])]
OLD = ["slash", "arcane_slash", "chain_thrust", "hone", "rune", "guard", "potion", "parry"]


def fn(n):
    return getattr(cm, "card_" + n, None) or getattr(ct, "card_" + n)


def main(build=True):
    out = {n: fn(n)() for _, names in TREES for n in names}
    for n, im in out.items():
        assert im.shape == (H, W) and (im >= 0).all(), n
        if build:
            a = Asset(f"{OUT}/card_{n}.aseprite", W, H, ["art"])
            a.add({"art": im})
            export(a, "cards_new", previews=False)
    old = [load(f"Cards/card_{n}.aseprite")[3][0] for n in OLD]
    p = os.path.join(px.PREVIEWS, "cards_new", "cards_22_by_tree.png")
    rows = [[to_rgba(out[n]) for n in names] for _, names in TREES] + [old]
    labels = [list(names) for _, names in TREES] + [["(old) " + n for n in OLD]]
    board(rows, p, s=3, bg=(214, 204, 228), labels=labels)
    return p


if __name__ == "__main__":
    print(main("--no-build" not in sys.argv))
