"""Top-down field test — standing props + characters (main 2026-11-24, user: "포켓몬식 탑다운도 시험판으로").
- Assets/Art/Field/top_tree / top_tree_red / top_pillar / top_chest: the iso props as they are (they were
  drawn as 3/4 views of a standing thing, which is also what a 3/4 top-down needs) — same pixels.
- Assets/Art/Characters/heroine_top.aseprite 32x32, feet bottom centre, ~28 px tall like heroine_field:
  idle_down/up/side 4x150 (template breathing-idle), walk_down/up/side 6x100 (v3 "sword stays lowered in
  her right hand"; walk_down redone from the idle_down first frame: the first try swapped hands and
  smeared the sword on frame 2). side = facing right (the game mirrors it for left).
- Assets/Art/Enemies/moss_goblin_top.aseprite 32x32: idle 4x150, walk_in 6x100, facing left (west).
Run: python ArtSource/src/field/top_field.py [--no-build]"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from px import *
from iso_props import props
from field_chars import clip, place


def heroine():
    t = "top/h_"
    return [("idle_down", place(clip(t + "idle_down")), 150), ("walk_down", place(clip(t + "walk_down2")), 100),
            ("idle_up", place(clip(t + "idle_up")), 150), ("walk_up", place(clip(t + "walk_up")), 100),
            ("idle_side", place(clip(t + "idle_side")), 150), ("walk_side", place(clip(t + "walk_side")), 100)]


def goblin():
    return [("idle", place(clip("top/g_idle")), 150), ("walk_in", place(clip("top/g_walk")), 100)]


def _valued(name, tags):
    """the enemy value pass (2026-11-30, ArtSource/src/enemies/enemy_value.py) on the finished frames"""
    sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "enemies"))
    from enemy_value import apply
    return apply(name, tags)


def main(build=True):
    for n, img in props().items():
        h, w = img.shape
        a = Asset(f"Assets/Art/Field/{n.replace('iso_', 'top_')}.aseprite", w, h, ["prop"])
        a.add(img, 100)
        export(a, "field", build=build, previews=False)
    for out, tags in (("Assets/Art/Characters/heroine_top.aseprite", heroine()),
                      ("Assets/Art/Enemies/moss_goblin_top.aseprite", _valued("moss_goblin_top", goblin()))):
        a = Asset(out, 32, 32, ["body"], preview_bg=(214, 204, 228))
        for name, frames, ms in tags:
            a.tag(name, frames, ms)
        export(a, "field", build=build)
        print(out, [t[0] for t in a.tags], len(a.frames), "frames")


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
