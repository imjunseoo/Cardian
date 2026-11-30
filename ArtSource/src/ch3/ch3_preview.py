"""Review sheets for the chapter 3 hand-drawn set (main 2026-11-28) -> ArtSource/previews/ch3/
  ch3_props.png        each field prop at 4x, beside Riet (field) and the old stand-ins they replace
  ch3_scene_redtree.png  a patch of the red tree clearing: door, roots, rune roots, branches, Riet (x3)
  ch3_scene_ruins.png  the stair (rune stones, root), the mural room (4 murals + carriers), the altar room (x3)
  ch3_cards.png        old card -> new card (x5)
  yard_bg.png          the yard backdrop alone and with Riet + the gate statue (x4)
Run after the builders (ch3_props / ch3_murals / ch3_cards / yard_bg): python ArtSource/src/ch3/ch3_preview.py"""
from ch3_kit import *
from PIL import ImageDraw
import ch3_props as P
import ch3_murals as M
import ch3_cards as C
import yard_bg as Y

BGC = (118, 112, 108)
FIELD = "Assets/Art/Field"


def A(name):
    return load_ase(f"{FIELD}/{name}.aseprite")


def label_sheet(items, path, s=4, bg=BGC, pad=12, title=None):
    font = px.font(12)
    widths = [max(im.shape[1] * s, len(n) * 7 + 4) for n, im in items]
    Wc = sum(w + pad for w in widths) + pad
    Hc = max(im.shape[0] * s for _, im in items) + 54 + (18 if title else 0)
    can = Image.new("RGBA", (Wc, Hc), bg + (255,))
    d = ImageDraw.Draw(can)
    y0 = 4
    if title:
        d.text((pad, 4), title, fill=(255, 255, 255, 255), font=font)
        y0 = 22
    x = pad
    for (n, im), wd in zip(items, widths):
        can.alpha_composite(scaled(im, s), (x, Hc - 8 - im.shape[0] * s))
        d.text((x, y0), n, fill=(255, 255, 255, 255), font=font)
        d.text((x, y0 + 15), f"{im.shape[1]}x{im.shape[0]}", fill=(210, 210, 210, 255), font=font)
        x += wd + pad
    can.save(path)
    return path


def iso_scene(n_w, n_h, tile_at, things, wall=None, overlays=(), s=3, bg=(14, 12, 22), extra_h=90):
    """tile_at(gx, gy) -> tile image or None; things = [(gx, gy, img, mode)] mode 'stand' (bottom centre 3px below the
    cell centre) or 'wall'; wall = (left_img, right_img, n_left, n_right) for rooms; overlays = [(gx, gy, img)]"""
    W, H = (n_w + n_h) * 16 + 64, (n_w + n_h) * 8 + extra_h + 40
    ox, oy = n_h * 16 + 32, extra_h
    img = blank(W, H)
    S = lambda gx, gy: (ox + (gx - gy) * 16, oy + (gx + gy) * 8)
    for d in range(n_w + n_h):
        for gx in range(n_w):
            gy = d - gx
            if 0 <= gy < n_h:
                t = tile_at(gx, gy)
                if t is not None:
                    sx, sy = S(gx, gy)
                    blit(img, t, sx - 16, sy - 8)
    if wall:
        wl, wr, nl, nr = wall
        for gy in range(nl):
            sx, sy = S(0, gy); blit(img, wl, sx - 16, sy - 48)
        for gx in range(nr):
            sx, sy = S(gx, 0); blit(img, wr, sx - 16, sy - 48)
    for gx, gy, ov in overlays:
        sx, sy = S(gx, gy)
        blit(img, ov, sx - ov.shape[1] // 2, sy - 24 - ov.shape[0] // 2)
    for gx, gy, p in sorted(things, key=lambda t: (t[0] + t[1], t[0])):
        sx, sy = S(gx, gy)
        x0, y0, x1, y1 = bbox(p)
        cut = p[y0:y1 + 1, x0:x1 + 1]
        blit(img, cut, int(round(sx - cut.shape[1] / 2)), sy + 3 - (cut.shape[0] - 1))
    return scaled(img, s, bg=bg)


def main():
    out = {n: fn() for n, fn in P.PIECES.items()}
    murals = M.build_all(False)
    cards = C.build(False)
    heroine = A("../Characters/heroine_field")
    # 1 - props
    label_sheet([("Riet", heroine)] + [(n, out[n]) for n in ("iso_root", "iso_root_rune", "iso_branch_red", "iso_stone_door")] +
                [("(now) iso_log", A("iso_log")), ("(now) iso_ruin_arch", A("iso_ruin_arch"))],
                os.path.join(PREV3, "ch3_props.png"), title="outdoor (the scrabling field colours + bark / rune / card in the 40)")
    label_sheet([("Riet", heroine), ("iso_rune_stone", out["iso_rune_stone"]), ("iso_altar", out["iso_altar"]),
                 ("(now) iso_stone", A("iso_stone")), ("(now) iso_ruin_blocks", A("iso_ruin_blocks"))],
                os.path.join(PREV3, "ch3_props_indoor.png"), title="indoor (Cardian 40, like the ruin walls)")
    # 2 - the red tree clearing (a 12x10 patch south of the trunk; the giant tree itself is the first-pass session's)
    grass = [A("iso_grass"), A("iso_grass_b"), A("iso_grass_c")]
    things = [(6, 4, out["iso_stone_door"]), (3, 3, out["iso_root"]), (8, 2, out["iso_root"]), (9, 5, out["iso_root_rune"]),
              (2, 6, out["iso_root_rune"]), (10, 8, out["iso_branch_red"]), (1, 1, A("iso_tree_red")), (11, 1, A("iso_tree_red")),
              (6, 7, heroine), (4, 8, out["iso_branch_red"]), (11, 4, A("iso_log"))]
    sc = iso_scene(12, 10, lambda gx, gy: grass[h(gx, gy, 1) % 3], things, bg=(40, 52, 40), extra_h=70)
    sc.save(os.path.join(PREV3, "ch3_scene_redtree.png"))
    # 3 - ruins: the stair (6x12, its west wall's rune stones + roots), the mural room 9x9, the altar 6x6
    fs, fd = A("iso_floor_stone"), A("iso_floor_dark")
    wl, wr = A("iso_wall_stone_l"), A("iso_wall_stone_r")
    stair = iso_scene(6, 12, lambda gx, gy: fs, [(0, y, out["iso_rune_stone"]) for y in (2, 5, 8, 11)] +
                      [(5, 6, out["iso_root"]), (5, 2, out["iso_root"]), (3, 9, heroine)], wall=(wl, wr, 12, 6))
    mr = [(0, 2, murals["iso_mural_1"][1]), (0, 6, murals["iso_mural_2"][1]), (2, 0, murals["iso_mural_3"][1]),
          (6, 0, murals["iso_mural_4"][1]), (0, 8, murals["iso_mural_carriers"][1])]
    mural = iso_scene(9, 9, lambda gx, gy: fs, [(4, 4, heroine)], wall=(wl, wr, 9, 9), overlays=mr)
    alt = iso_scene(6, 6, lambda gx, gy: fd, [(3, 1, out["iso_altar"]), (3, 4, heroine)], wall=(wl, wr, 6, 6))
    Wt = stair.width + mural.width + alt.width + 40
    can = Image.new("RGBA", (Wt, max(stair.height, mural.height, alt.height) + 30), (14, 12, 22, 255))
    d = ImageDraw.Draw(can)
    x = 0
    for name, im in (("ruin_stair: iso_rune_stone x4 (west wall), iso_root x2", stair),
                     ("ruin_mural: iso_mural_1..4 + carriers (overlays on the walls)", mural), ("ruin_altar: iso_altar", alt)):
        can.alpha_composite(im, (x, 26))
        d.text((x + 8, 6), name, fill=(230, 230, 240, 255), font=px.font(13))
        x += im.width + 20
    can.save(os.path.join(PREV3, "ch3_scene_ruins.png"))
    # mural flats (how each reads, unbent) x6
    flats = [(n, murals[n][0]) for n in ("iso_mural_1", "iso_mural_2", "iso_mural_3", "iso_mural_4")] + [("iso_mural_carriers", murals["iso_mural_carriers"][0])]
    label_sheet(flats, os.path.join(PREV3, "ch3_murals_flat.png"), s=6, bg=(30, 28, 40), title="the murals unbent (as painted, before they are laid on the walls)")
    # 4 - cards
    label_sheet([("(now) card_chain_thrust", A("../Cards/card_chain_thrust")), ("card_chain_hook", cards["card_chain_hook"]),
                 ("(now) card_parry", A("../Cards/card_parry")), ("card_deft_parry", cards["card_deft_parry"])],
                os.path.join(PREV3, "ch3_cards.png"), s=5, bg=(40, 40, 46))
    # 5 - the yard backdrop
    l = Y.main(False)
    bg = Y.flat(l)
    riet = A("../Characters/heroine")
    statue = load_ase("ArtSource/ch3/gate_statue.aseprite")
    fight = bg.copy()
    blit(fight, riet, 72 - riet.shape[1] // 2, 116 - riet.shape[0])
    blit(fight, statue, 168 - 56, 116 - 80)
    blit(fight, l["front"], 0, 0)
    a, b = scaled(bg, 4), scaled(fight, 4)
    can = Image.new("RGBA", (a.width, a.height * 2 + 8), (0, 0, 0, 255))
    can.alpha_composite(a, (0, 0)); can.alpha_composite(b, (0, a.height + 8))
    can.save(os.path.join(PREV3, "yard_bg.png"))
    print("previews ok")


if __name__ == "__main__":
    main()
