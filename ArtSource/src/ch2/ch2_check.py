"""Check the chapter 2 first-pass files with the dot session's verify.py rules (size / tags / frames / ms /
palette / no semi-transparency / iso block shape / 1 px slits / field idle = one still + 1 px lift) WITHOUT
editing verify.py: its SPEC table is replaced in memory by SPEC2 below. The dot session can paste SPEC2's
lines into ArtSource/tools/verify.py when it takes the files over.
Run: python ArtSource/src/ch2/ch2_check.py"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "tools"))
import verify

GOBLIN = verify.GOBLIN
FIELD_ENEMY = {"idle": (4, 150), "walk_in": (6, 100), "idle_s": (4, 150), "idle_e": (4, 150), "idle_n": (4, 150)}
NPC = {"idle_se": (4, 150), "idle_ne": (4, 150), "idle_s": (4, 150), "idle_e": (4, 150), "idle_n": (4, 150)}
SPEC2 = {
    "Enemies/vine_slinger.aseprite": (64, 48, GOBLIN, None),
    "Enemies/vine_slinger_field.aseprite": (32, 32, FIELD_ENEMY, None),
    "Enemies/rust_fang.aseprite": (64, 64, dict(GOBLIN, attack_big=(10, 70), wind=(4, 90), jammed=(4, 120), call=(6, 90)), None),
    "Enemies/gear_rat.aseprite": (64, 48, GOBLIN, None),
    "Enemies/gear_rat_field.aseprite": (32, 32, FIELD_ENEMY, None),
}
for _n in "mirel guruk woodcutter shepherd sheep".split():
    SPEC2[f"Characters/npc_{_n}.aseprite"] = (32, 32, NPC, None)
for _n in "mirel guruk".split():
    SPEC2[f"Portraits/portrait_{_n}.aseprite"] = (112, 112, {"neutral": (2, None)}, ["portrait"])
for _n in "colonnade_floor colonnade_floor_b colonnade_floor_broken".split():
    SPEC2[f"Field/iso_{_n}.aseprite"] = (32, 32, "single", ["tile"])
for _n in ("col_pillar col_pillar_broken col_arch col_arch_b rubble woodcutter_hut woodcutter_hut_b woodpile stump_axe "
           "stepping_stone trace_hat goblin_hut").split():
    SPEC2[f"Field/iso_{_n}.aseprite"] = (None, None, "single", ["prop"])
for _n in "wool_rug mill_model gear_chime mushroom_pot plate_frame plate_frame_b".split():
    SPEC2[f"Field/home_{_n}.aseprite"] = (None, None, "single", ["prop"])
_BG = ["sky", "far", "mid", "ground", "front"]
SPEC2["Environment/colonnade_bg.aseprite"] = (240, 140, "bg", _BG)
SPEC2["Environment/cellar_bg.aseprite"] = (240, 140, "bg", _BG)
# effects asked for by the FX session (they register them in ArtSource/fx/verify_fx.py)
SPEC2["FX/fx_deflect.aseprite"] = (32, 32, {"play": (5, 40)}, ["fx"])
SPEC2["FX/fx_boss_wind.aseprite"] = (32, 32, {"start": (6, 60), "loop": (4, 80)}, ["fx"])
SPEC2["FX/fx_boss_chomp.aseprite"] = (48, 48, {"play": (6, 40)}, ["fx"])
SPEC2["FX/fx_boss_jam.aseprite"] = (32, 32, {"play": (6, 60), "loop": (4, 120)}, ["fx"])
IMPACT2 = {("Enemies/vine_slinger.aseprite", "attack"): 4, ("Enemies/rust_fang.aseprite", "attack"): 4,
           ("Enemies/rust_fang.aseprite", "attack_big"): 6, ("Enemies/gear_rat.aseprite", "attack"): 4}

if __name__ == "__main__":
    verify.SPEC.clear(); verify.SPEC.update(SPEC2); verify.IMPACT.update(IMPACT2)
    ok = verify.main(sys.argv[1] if len(sys.argv) > 1 else None)
    ok &= verify.hole_report()
    ok &= verify.idle_report()
    sys.exit(0 if ok else 1)
