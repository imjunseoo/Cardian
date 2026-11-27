"""Verify Assets/Art/FX/*.aseprite against Docs/ASSET_SPEC.md section 4 (+ FX_LOG P1 extra tags):
canvas size, tags, frame counts, frame ms, 40-colour palette, no semi-transparent pixels.
Run: python ArtSource/fx/verify_fx.py"""
import json, os, subprocess, sys
import numpy as np
from PIL import Image

import fxkit as fx
from fxkit import RGB

ROOT = fx.px.ROOT
ART = os.path.join(ROOT, "Assets", "Art", "FX")
ASEPRITE = fx.px.ASEPRITE

# name -> (w, h, {tag: (frames, ms)})
SPEC = {
    "fx_slash": (48, 32, {"play": (5, 40)}),
    "fx_hit_spark": (16, 16, {"play": (4, 40)}),
    "fx_chain": (16, 8, {"link": (1, None), "tip": (1, None)}),
    "fx_arcane": (32, 32, {"play": (6, 50)}),
    "fx_buff": (32, 32, {"play": (6, 60)}),
    "fx_guard": (24, 32, {"play": (5, 50)}),
    "fx_heal": (24, 32, {"play": (8, 60)}),
    "fx_enemy_hit": (32, 32, {"play": (5, 40)}),
    "fx_clash_spark": (24, 24, {"play": (4, 40), "play_2": (4, 40), "play_3": (4, 40)}),  # play_2/3 = FX_LOG P1
    "fx_parry_flash": (48, 48, {"play": (6, 40)}),
    "fx_counter": (64, 32, {"play": (6, 40)}),
    "fx_dust": (16, 8, {"play": (5, 60)}),
    "fx_death": (32, 32, {"play": (8, 60)}),
    "fx_card_place": (84, 108, {"play": (5, 40)}),
    "fx_slot_fire": (84, 108, {"play": (6, 50)}),
    "fx_key_hit": (40, 40, {"play": (5, 40)}),
    "fx_key_miss": (40, 40, {"play": (4, 60)}),
    # arcane_slash set (main request 2026-11-24, FX_LOG P2)
    "fx_arcane_charge": (32, 32, {"play": (6, 60), "release": (2, 40)}),
    "fx_arcane_wave": (32, 32, {"fly": (3, 50)}),
    "fx_arcane_big": (48, 48, {"play": (7, 50)}),
    # group battle + field (2026-11-25, FX_LOG 1-15 / 1-16)
    "fx_death_quick": (32, 32, {"play": (5, 50)}),
    "fx_target": (48, 16, {"play": (9, 40), "play_s": (9, 40), "play_l": (9, 40)}),
    "fx_field_dust": (16, 8, {"step": (4, 80), "stop": (5, 60)}),
    # chapter 2 (FX_LOG 1-17)
    "fx_sling_stone": (24, 24, {"fly": (4, 50), "hit": (5, 40), "return": (4, 40)}),
    "fx_boss_bite": (64, 48, {"play": (6, 40), "intro": (8, 70)}),
    "fx_rune": (32, 32, {"play": (7, 60)}),
    "fx_card_get": (160, 192, {"appear": (7, 50), "loop": (6, 100)}),
    # deflect + Rust Fang set (drawn by the "dot initial production" session, FX_LOG 1-18b/1-18c)
    "fx_deflect": (32, 32, {"play": (5, 40)}),
    "fx_boss_wind": (32, 32, {"start": (6, 60), "loop": (4, 80)}),
    "fx_boss_chomp": (48, 48, {"play": (6, 40)}),
    "fx_boss_jam": (32, 32, {"play": (6, 60), "loop": (4, 120)}),
}
PAL = set(RGB)


def inspect(path):
    d = os.path.join(fx.px.TMP, "_verify")
    os.makedirs(d, exist_ok=True)
    js, png = os.path.join(d, "v.json"), os.path.join(d, "v.png")
    subprocess.run([ASEPRITE, "-b", "--list-tags", path, "--data", js, "--format", "json-array", "--sheet", png],
                   check=True, capture_output=True)
    meta = json.load(open(js, encoding="utf-8"))
    return meta, np.array(Image.open(png).convert("RGBA"))


def main():
    ok, missing = True, []
    for name, (w, h, tags) in SPEC.items():
        p = os.path.join(ART, name + ".aseprite")
        if not os.path.exists(p):
            missing.append(name)
            continue
        meta, sheet = inspect(p)
        errs = []
        fw, fh = meta["frames"][0]["sourceSize"]["w"], meta["frames"][0]["sourceSize"]["h"]
        if (fw, fh) != (w, h):
            errs.append(f"size {fw}x{fh} != {w}x{h}")
        got = {t["name"]: (t["from"], t["to"]) for t in meta["meta"]["frameTags"]}
        durs = [f["duration"] for f in meta["frames"]]
        for tn, (n, ms) in tags.items():
            if tn not in got:
                errs.append(f"missing tag {tn}")
                continue
            a, b = got[tn]
            if b - a + 1 != n:
                errs.append(f"{tn}: {b - a + 1} frames != {n}")
            if ms and any(d != ms for d in durs[a:b + 1]):
                errs.append(f"{tn}: ms {durs[a:b + 1]} != {ms}")
        extra = set(got) - set(tags)
        if extra:
            errs.append(f"extra tags {sorted(extra)}")
        alpha = sheet[..., 3]
        if np.any((alpha > 0) & (alpha < 255)):
            errs.append("semi-transparent pixels")
        off = set(map(tuple, sheet[alpha > 0][:, :3].tolist())) - PAL
        if off:
            errs.append(f"{len(off)} off-palette colours")
        # every frame must draw something
        nfr = len(durs)
        fwid = sheet.shape[1] // nfr if sheet.shape[1] >= nfr * w else w
        empty = [i + 1 for i in range(nfr) if sheet[:, i * fwid:(i + 1) * fwid, 3].max() == 0] if sheet.shape[1] == nfr * w else []
        if empty:
            errs.append(f"empty frames {empty}")
        ok &= not errs
        print(f"{'OK ' if not errs else 'ERR'} {name:16s} {fw}x{fh} tags={','.join(f'{k}:{got[k][1]-got[k][0]+1}' for k in got)} {'; '.join(errs)}")
    print(f"\n{len(SPEC) - len(missing)}/{len(SPEC)} present" + (f"  missing: {', '.join(missing)}" if missing else ""))
    return ok and not missing


if __name__ == "__main__":
    sys.exit(0 if main() else 1)
