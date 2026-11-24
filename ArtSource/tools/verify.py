"""Verify the dot session's .aseprite files in Assets/Art against Docs/ASSET_SPEC.md
(canvas size, tags, frame counts, frame durations, impact frame start) and the fixed
40-colour palette ArtSource/palette/cardian.gpl.
Run: python ArtSource/tools/verify.py   (FX/UI folders are other sessions' and are skipped)"""
import json, os, subprocess, sys
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(__file__))
from px import ROOT, ASEPRITE, RGB, TMP

ART = os.path.join(ROOT, "Assets", "Art")

# rel path -> (w, h, {tag: (frames, ms, loop_hint)} | None, required_layers | None)
HEROINE = {
    "idle": (6, 120), "walk_in": (8, 90), "ready": (4, 90), "stance": (4, 150),
    "slash": (8, 60), "chain_thrust": (8, 60), "chain_pull": (3, 80), "arcane_charge": (4, 90), "arcane_slash": (9, 60), "buff": (6, 80),
    "guard": (4, 80), "potion": (6, 90), "parry": (4, 50), "clash": (4, 80),
    "clash_push": (3, 50), "counter": (8, 50), "hurt": (4, 70), "death": (8, 100), "victory": (6, 120),
}
GOBLIN = {
    "idle": (6, 130), "walk_in": (6, 100), "ready": (4, 90), "stance": (4, 150), "attack": (8, 70),
    "clash": (4, 80), "clash_push": (3, 50), "stagger": (4, 80), "hurt": (4, 70), "death": (8, 90),
}
CARDS = "slash chain_thrust arcane_slash hone rune guard potion parry".split()

SPEC = {
    "Characters/heroine.aseprite": (64, 48, HEROINE, None),
    "Enemies/moss_goblin.aseprite": (64, 48, GOBLIN, None),
    "Environment/forest_bg.aseprite": (240, 140, "bg", ["sky", "far", "mid", "ground", "front"]),
    "Portraits/portrait_heroine.aseprite": (112, 112, {"neutral": (2, None), "focus": (None, None),
                                                       "hurt": (None, None), "smile": (None, None),
                                                       "reveal": (None, None)}, None),
}
for c in CARDS:
    SPEC[f"Cards/card_{c}.aseprite"] = (64, 48, "single", None)

# isometric field test set (main 2026-11-24, user: "아이소메트릭쪽의 가능성을 봐보고싶네")
FIELD_TILES = "grass grass_b grass_c grass_flower path path_b stone stone_half bridge water water_2".split()
FIELD_PROPS = "tree tree_red pillar chest".split()
for t in FIELD_TILES:
    SPEC[f"Field/iso_{t}.aseprite"] = (32, 32, "single", ["tile"])
for t in FIELD_PROPS:
    SPEC[f"Field/iso_{t}.aseprite"] = (None, None, "single", ["prop"])
SPEC["Characters/heroine_field.aseprite"] = (32, 32, {"idle_se": (4, 150), "walk_se": (6, 100),
                                                      "idle_ne": (4, 150), "walk_ne": (6, 100)}, None)
SPEC["Enemies/moss_goblin_field.aseprite"] = (32, 32, {"idle": (4, 150), "walk_in": (6, 100)}, None)
# chapter 1 Morunhill village set (main 2026-11-24, Docs/CH1_PLAN.md) — ArtSource/src/field/village.py
VILLAGE_TILES = "dirt dirt_b plaza plaza_b".split()
VILLAGE_PROPS = "guild house_a house_b gate gate_b questboard well signpost crate lamp fence fence_b".split()
for t in VILLAGE_TILES:
    FIELD_TILES.append(t)
    SPEC[f"Field/iso_{t}.aseprite"] = (32, 32, "single", ["tile"])
for t in VILLAGE_PROPS:
    SPEC[f"Field/iso_{t}.aseprite"] = (None, None, "single", ["prop"])
# chapter 1 starting-forest additions — ArtSource/src/field/forest.py
for t in "bridge_stone bridge_stone_b cliff".split():
    FIELD_TILES.append(t)
    SPEC[f"Field/iso_{t}.aseprite"] = (32, 32, "single", ["tile"])
for t in "bush rock log".split():
    SPEC[f"Field/iso_{t}.aseprite"] = (None, None, "single", ["prop"])
SPEC["Field/iso_campfire.aseprite"] = (None, None, {"burn": (4, 120)}, ["prop"])
# chapter 1 NPCs: field sprites (ArtSource/src/field/npc_field.py) + dialog portraits (portrait_npc.py)
for n in "moa dowin villager_a".split():
    SPEC[f"Characters/npc_{n}.aseprite"] = (32, 32, {"idle_se": (4, 150), "idle_ne": (4, 150)}, None)
for n in "moa dowin".split():
    SPEC[f"Portraits/portrait_{n}.aseprite"] = (112, 112, {"neutral": (2, None)}, None)
# top-down field test set (main 2026-11-24, user: "포켓몬식 탑다운도 시험판으로 만들어봐")
TOP_TILES = "grass grass_b grass_c grass_flower path path_b stone bridge water water_2".split()
for t in TOP_TILES:
    SPEC[f"Field/top_{t}.aseprite"] = (16, 16, "single", ["tile"])
SPEC["Field/top_wall.aseprite"] = (16, 8, "single", ["tile"])
for t in FIELD_PROPS:
    SPEC[f"Field/top_{t}.aseprite"] = (None, None, "single", ["prop"])
SPEC["Characters/heroine_top.aseprite"] = (32, 32, {"idle_down": (4, 150), "walk_down": (6, 100),
                                                    "idle_up": (4, 150), "walk_up": (6, 100),
                                                    "idle_side": (4, 150), "walk_side": (6, 100)}, None)
SPEC["Enemies/moss_goblin_top.aseprite"] = (32, 32, {"idle": (4, 150), "walk_in": (6, 100)}, None)


def iso_block_mask(side_h=16):
    """IsoField.cs IsoArt.Block: top diamond rows 0..15 + side faces edge+1..edge+side_h per column."""
    m = np.zeros((32, 32), bool)
    for y in range(16):
        half = 2 * (y + 1) if y < 8 else 2 * (16 - y)
        m[y, 16 - half:16 + half] = True
    for x in range(32):
        edge = 8 + x // 2 if x < 16 else 8 + (31 - x) // 2
        m[edge + 1:edge + side_h + 1, x] = True
    return m

# (file, tag) -> 0-based impact frame index (spec: slash 4th, chain_thrust 5th, arcane 4th = release
# of the crescent wave (v2 2026-11-24),
# counter 4th, goblin attack 5th). When frames are added for smoothness the impact frame
# may move; ALT_IMPACT lets the art say where it went (logged in ART_LOG).
IMPACT = {("Characters/heroine.aseprite", "slash"): 3, ("Characters/heroine.aseprite", "chain_thrust"): 4,
          ("Characters/heroine.aseprite", "arcane_slash"): 3, ("Characters/heroine.aseprite", "counter"): 3,
          ("Enemies/moss_goblin.aseprite", "attack"): 4}
PAL = set(RGB)


def inspect(path):
    d = os.path.join(TMP, "_verify")
    os.makedirs(d, exist_ok=True)
    js, png = os.path.join(d, "v.json"), os.path.join(d, "v.png")
    subprocess.run([ASEPRITE, "-b", "--list-tags", "--list-layers", "--list-slices", path, "--data", js,
                    "--format", "json-array", "--sheet", png], check=True, capture_output=True)
    meta = json.load(open(js, encoding="utf-8"))
    return meta, np.array(Image.open(png).convert("RGBA"))


def main(only=None):
    ok = True
    missing = []
    for rel, (w, h, tags, layers) in SPEC.items():
        if only and only not in rel:
            continue
        p = os.path.join(ART, rel)
        if not os.path.exists(p):
            missing.append(rel)
            continue
        meta, sheet = inspect(p)
        errs, notes = [], []
        fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
        if w is not None and (fw, fh) != (w, h):
            errs.append(f"size {fw}x{fh} != {w}x{h}")
        got = {t["name"]: (t["from"], t["to"]) for t in meta["meta"]["frameTags"]}
        durs = [f["duration"] for f in meta["frames"]]
        if isinstance(tags, dict):
            for tn, (n, ms) in tags.items():
                if tn not in got:
                    errs.append(f"missing tag {tn}")
                    continue
                a, b = got[tn]
                cnt = b - a + 1
                if n and cnt < n:
                    errs.append(f"tag {tn} has {cnt} frames, want >= {n}")
                elif n and cnt != n:
                    notes.append(f"{tn}:{cnt}f(spec {n})")
                if ms and n:
                    total = sum(durs[a:b + 1])
                    if abs(total - n * ms) > ms:  # more frames allowed, clip length must stay
                        notes.append(f"{tn}:{total}ms(spec {n * ms})")
                imp = IMPACT.get((rel, tn))
                if imp is not None and ms:
                    want = imp * ms
                    got_start = sum(durs[a:a + imp])
                    if cnt == n and got_start != want:
                        notes.append(f"{tn}: impact starts {got_start}ms (spec {want})")
        elif tags == "single":
            if len(durs) != 1:
                errs.append(f"{len(durs)} frames, want 1")
        if layers:
            names = [l["name"] for l in meta["meta"].get("layers", [])]
            for ln in layers:
                if ln not in names:
                    errs.append(f"missing layer {ln}")
        alpha = sheet[..., 3]
        if rel.startswith("Field/iso_") and layers == ["tile"]:
            m = iso_block_mask(8 if "half" in rel else 16)
            a = alpha[:32, :32] > 0
            if (a & ~m).any():
                errs.append(f"{int((a & ~m).sum())} px outside the iso block shape")
            if (m & ~a).any():
                errs.append(f"{int((m & ~a).sum())} holes inside the iso block shape")
        if np.any((alpha > 0) & (alpha < 255)):
            errs.append("semi-transparent pixels")
        px = sheet[alpha > 0]
        off = set(map(tuple, px[:, :3].tolist())) - PAL
        if off:
            errs.append(f"{len(off)} off-palette colors")
        status = "OK " if not errs else "ERR"
        ok &= not errs
        print(f"{status} {rel:40s} {fw}x{fh} tags={len(got)} {'; '.join(errs)}"
              + (f"  [note: {', '.join(notes)}]" if notes else ""))
    n = len([r for r in SPEC if not only or only in r])
    print(f"\n{n - len(missing)}/{n} present")
    if missing:
        print("missing:", ", ".join(missing))
    return ok and not missing





def holes(sheet_rgba, fw, fh, min_run=3):
    """1px see-through slits: transparent pixels whose left+right (or up+down) neighbours are both
    opaque, forming a straight run of >= min_run. Returns [(frame, x, y0, y1, 'v'|'h')]."""
    a = sheet_rgba[..., 3] > 0
    out = []
    nfx = sheet_rgba.shape[1] // fw
    nfy = sheet_rgba.shape[0] // fh
    for fy in range(nfy):
        for fx in range(nfx):
            f = a[fy * fh:(fy + 1) * fh, fx * fw:(fx + 1) * fw]
            if not f.any():
                continue
            idx = fy * nfx + fx
            lr = np.zeros_like(f); lr[:, 1:-1] = ~f[:, 1:-1] & f[:, :-2] & f[:, 2:]
            ud = np.zeros_like(f); ud[1:-1, :] = ~f[1:-1, :] & f[:-2, :] & f[2:, :]
            for x in range(f.shape[1]):
                run = 0
                for y in range(f.shape[0] + 1):
                    if y < f.shape[0] and lr[y, x]:
                        run += 1
                    else:
                        if run >= min_run:
                            out.append((idx, x, y - run, y - 1, "v"))
                        run = 0
            for y in range(f.shape[0]):
                run = 0
                for x in range(f.shape[1] + 1):
                    if x < f.shape[1] and ud[y, x]:
                        run += 1
                    else:
                        if run >= min_run:
                            out.append((idx, y, x - run, x - 1, "h"))
                        run = 0
    return out


# intended gaps (checked by eye 2026-11-24): a blade/hand held 1px away from the face or coat.
ALLOWED_GAPS = {
    ("Characters/heroine.aseprite", "walk_in 1", 36), ("Characters/heroine.aseprite", "walk_in 3", 36),
    ("Characters/heroine.aseprite", "walk_in 5", 36), ("Characters/heroine.aseprite", "walk_in 7", 36),
    ("Characters/heroine.aseprite", "slash 1", 36),
    ("Characters/heroine.aseprite", "buff 2", 37), ("Characters/heroine.aseprite", "buff 3", 37),
    ("Characters/heroine.aseprite", "buff 5", 37),
    ("Enemies/moss_goblin_field.aseprite", "idle 1", 11),   # sword grip held 1px off the leg (AI)
}


def hole_report(only=("Characters", "Enemies")):
    found = False
    for rel, (w, h, tags, layers) in SPEC.items():
        if not any(o in rel for o in only):
            continue
        p = os.path.join(ART, rel)
        if not os.path.exists(p):
            continue
        d = os.path.join(TMP, "_verify")
        js, png = os.path.join(d, "h.json"), os.path.join(d, "h.png")
        subprocess.run([ASEPRITE, "-b", "--list-tags", p, "--data", js, "--format", "json-array", "--sheet", png,
                        "--sheet-type", "horizontal"], check=True, capture_output=True)
        meta = json.load(open(js, encoding="utf-8"))
        tagmap = {}
        for t in meta["meta"].get("frameTags", []):
            for i in range(t["from"], t["to"] + 1):
                tagmap[i] = f'{t["name"]} {i - t["from"] + 1}'
        for (i, a, b0, b1, k) in holes(np.array(Image.open(png).convert("RGBA")), w, h):
            if k == "v" and (rel, tagmap.get(i), a) in ALLOWED_GAPS:
                continue
            found = True
            where = f"x={a}, y={b0}~{b1}" if k == "v" else f"y={a}, x={b0}~{b1}"
            print(f"HOLE {rel} [{tagmap.get(i, i)}] {where}")
    if not found:
        print("no 1px slits (>=3 long) in characters/enemies")
    return not found


if __name__ == "__main__":
    ok = main(sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] != "--holes" else None)
    ok &= hole_report()
    sys.exit(0 if ok else 1)
