"""Hand-over look sheets for the chapter 2 first-pass bundles -> ArtSource/previews/ch2/<bundle>.png
(reads the built .aseprite files back through Aseprite, so the sheet shows what is really in the files).
Run: python ArtSource/src/ch2/ch2_sheets.py A|B|C|D|E"""
from ch2_kit import *
import json, subprocess

ART = os.path.join(ROOT, "Assets", "Art")


def load(rel):
    """-> (w, h, {tag: [RGBA frames]}, [all frames])"""
    d = os.path.join(px.TMP, "_ch2_sheet")
    os.makedirs(d, exist_ok=True)
    js, png = os.path.join(d, "s.json"), os.path.join(d, "s.png")
    subprocess.run([ASEPRITE, "-b", "--list-tags", os.path.join(ART, rel), "--data", js, "--format", "json-array",
                    "--sheet", png, "--sheet-type", "horizontal"], check=True, capture_output=True)
    meta = json.load(open(js, encoding="utf-8"))
    im = Image.open(png).convert("RGBA")
    w, h = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
    frames = [im.crop((i * w, 0, (i + 1) * w, h)) for i in range(len(meta["frames"]))]
    tags = {t["name"]: frames[t["from"]:t["to"] + 1] for t in meta["meta"].get("frameTags", [])}
    return w, h, tags, frames


def board(rows, path, s=4, bg=BG, gap=4, labels=None):
    """rows: list of lists of RGBA images (bottom aligned per row)"""
    f = font(11)
    hs = [max(im.height for im in r) * s + (14 if labels else 0) for r in rows]
    Wd = max(sum(im.width * s + gap for im in r) for r in rows) + gap
    out = Image.new("RGBA", (Wd, sum(hs) + gap * (len(rows) + 1)), bg + (255,))
    dr = ImageDraw.Draw(out)
    y = gap
    for ri, r in enumerate(rows):
        x = gap
        rh = hs[ri] - (14 if labels else 0)
        for ci, im in enumerate(r):
            big = im.resize((im.width * s, im.height * s), Image.NEAREST)
            out.alpha_composite(big, (x, y + rh - big.height))
            if labels and labels[ri][ci]:
                dr.text((x + 2, y + rh + 1), labels[ri][ci], fill=(40, 30, 60, 255), font=f)
            x += big.width + gap
        y += hs[ri] + gap
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path)
    return path


def bundle_A():
    _, _, he, _ = load("Characters/heroine.aseprite")
    _, _, mg, _ = load("Enemies/moss_goblin.aseprite")
    _, _, vs, _ = load("Enemies/vine_slinger.aseprite")
    _, _, vf, _ = load("Enemies/vine_slinger_field.aseprite")
    _, _, rf, _ = load("Enemies/rust_fang.aseprite")
    _, _, gr, _ = load("Enemies/gear_rat.aseprite")
    _, _, gf, _ = load("Enemies/gear_rat_field.aseprite")
    c = lambda im, x0=8, x1=56: im.crop((x0, 16, x1, 48))
    rows = [[c(he["stance"][0]), c(mg["stance"][0]), c(vs["idle"][0]), c(vs["stance"][0])] + [c(f, 0, 56) for f in vs["attack"][:6]],
            [c(vs["clash"][0]), c(vs["stagger"][0]), c(vs["hurt"][0]), c(vs["death"][7], 0, 56)] + [vf[k][0] for k in ("idle", "idle_s", "idle_e", "idle_n")] + [vf["walk_in"][1]],
            [rf["idle"][0], rf["stance"][0], rf["attack"][2], rf["attack"][4], rf["clash"][0], rf["stagger"][0], rf["death"][7]],
            [rf["walk_in"][1], rf["hurt"][0]] + [rf["attack_big"][i] for i in (0, 3, 5, 6)],
            [c(gr["idle"][0]), c(gr["stance"][0])] + [c(f, 0, 56) for f in gr["attack"][2:6]] + [c(gr["death"][7])] +
            [gf[k][0] for k in ("idle", "idle_s", "idle_e", "idle_n")]]
    lab = [["riet", "moss goblin", "slinger idle", "stance", "attack 1", "2", "3", "4", "5 release", "6"],
           ["clash", "stagger", "hurt", "death 8", "field idle", "idle_s", "idle_e", "idle_n", "walk"],
           ["rust_fang idle", "stance", "attack 3", "attack 5 hit", "clash", "stagger", "death 8"],
           ["walk_in 2", "hurt 1", "attack_big 1", "4", "6", "7 hit"],
           ["gear_rat idle", "stance", "attack 3", "4", "5 bite", "6", "death 8", "field idle", "idle_s", "idle_e", "idle_n"]]
    return board(rows, os.path.join(PREV, "A_enemies.png"), s=4, labels=lab)


def bundle_B():
    names = "mirel guruk woodcutter shepherd sheep".split()
    _, _, hf, _ = load("Characters/heroine_field.aseprite")
    _, _, moa, _ = load("Characters/npc_moa.aseprite")
    rows, lab = [], []
    for n in names:
        _, _, t, _ = load(f"Characters/npc_{n}.aseprite")
        rows.append([t[k][0] for k in ("idle_s", "idle_se", "idle_e", "idle_ne", "idle_n")] + [t["idle_s"][1], hf["idle_s"][0], moa["idle_s"][0]])
        lab.append([n + " s", "se", "e", "ne", "n", "s (breath)", "riet", "moa"])
    p1 = board(rows, os.path.join(PREV, "B_npcs_field.png"), s=4, labels=lab)
    pr = []
    for n in ("mirel", "guruk", "moa"):
        _, _, t, _ = load(f"Portraits/portrait_{n}.aseprite")
        pr += t["neutral"][:2]
    p2 = board([pr], os.path.join(PREV, "B_portraits.png"), s=2, bg=(74, 58, 94),
               labels=[["mirel", "blink", "guruk", "blink", "(moa, for scale)", ""]])
    return p1 + " | " + p2


def bundle_C():
    t = "iso_colonnade_floor iso_colonnade_floor_b iso_colonnade_floor_broken iso_stone iso_floor_stone".split()
    p1 = "iso_col_pillar iso_col_pillar_broken iso_col_arch iso_col_arch_b iso_rubble iso_ruin_pillar".split()
    p2 = "iso_woodcutter_hut iso_woodcutter_hut_b iso_woodpile iso_stump_axe iso_stump iso_stepping_stone iso_trace_hat iso_goblin_hut iso_house_a".split()
    hf = load("Characters/heroine_field.aseprite")[2]["idle_se"][0]
    L = lambda n: load(f"Field/{n}.aseprite")[3][0]
    rows = [[L(n) for n in t], [L(n) for n in p1] + [hf], [L(n) for n in p2] + [hf]]
    lab = [[n.replace("iso_", "") for n in t[:3]] + ["(iso_stone)", "(iso_floor_stone)"],
           [n.replace("iso_", "") for n in p1[:5]] + ["(iso_ruin_pillar)", "riet"],
           [n.replace("iso_", "") for n in p2[:4]] + ["(iso_stump)"] + [n.replace("iso_", "") for n in p2[5:8]] + ["(iso_house_a)", "riet"]]
    return board(rows, os.path.join(PREV, "C_props.png"), s=3, bg=(90, 170, 148), labels=lab)


def bundle_D():
    new = "home_wool_rug home_mill_model home_gear_chime home_mushroom_pot home_plate_frame home_plate_frame_b".split()
    old = "home_rug_small home_table home_lamp home_plant home_shelf".split()
    L = lambda n: load(f"Field/{n}.aseprite")[3][0]
    hf = load("Characters/heroine_field.aseprite")[2]["idle_se"][0]
    rows = [[L(n) for n in new] + [hf], [L(n) for n in old]]
    lab = [[n.replace("home_", "") for n in new] + ["riet"], ["(" + n + ")" for n in old]]
    return board(rows, os.path.join(PREV, "D_home.png"), s=4, bg=(168, 116, 58), labels=lab)


def bundle_E():
    """scene mock: backdrop layers + fighters on the feet line (row 116), `front` over them"""
    import subprocess as sp
    def layers(name):
        d = os.path.join(px.TMP, "_ch2_sheet", name)
        os.makedirs(d, exist_ok=True)
        sp.run([ASEPRITE, "-b", "--split-layers", os.path.join(ART, "Environment", name + ".aseprite"), "--save-as",
                os.path.join(d, "{layer}.png")], check=True, capture_output=True)
        return {n: Image.open(os.path.join(d, n + ".png")).convert("RGBA") for n in ("sky", "far", "mid", "ground", "front")}
    he = load("Characters/heroine.aseprite")[2]["stance"][0]
    rf = load("Enemies/rust_fang.aseprite")[2]["stance"][0]
    gr = load("Enemies/gear_rat.aseprite")[2]
    vs = load("Enemies/vine_slinger.aseprite")[2]["stance"][0]
    outs = []
    for name, actors in (("colonnade_bg", [(he, 72), (rf, 172)]),
                         ("cellar_bg", [(he, 72), (gr["stance"][0], 150), (gr["idle"][0], 172), (gr["clash"][0], 196)])):
        L = layers(name)
        im = Image.new("RGBA", (240, 140))
        for n in ("sky", "far", "mid", "ground"):
            im.alpha_composite(L[n])
        for spr, x in actors:
            im.alpha_composite(spr, (x - spr.width // 2, 117 - spr.height))
        im.alpha_composite(L["front"])
        outs.append(im)
    return board([outs], os.path.join(PREV, "E_backgrounds.png"), s=2, bg=(40, 30, 60),
                 labels=[["colonnade_bg + riet + rust_fang", "cellar_bg + riet + gear_rat x3"]])


if __name__ == "__main__":
    for b in sys.argv[1:]:
        print(globals()["bundle_" + b]())
