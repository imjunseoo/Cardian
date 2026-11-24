"""Heroine (Riet) portrait — Assets/Art/Portraits/portrait_heroine.aseprite (UI grid 112x112, transparent bg).
v3 2026-11-24 (user): the user's own sample picture (bangs lifted, both eyes) becomes `reveal`, and the
covered-eye expressions are re-made from the same sample — see portrait_riet_v6.py for the pipeline
(Chunckxel 8.5 px grid -> Cardian palette -> 112 crop; bangs-down inpaint; restrained expressions).
Previous versions (kept, not used): ArtSource/backup/portrait_heroine_F.aseprite (anime F),
ArtSource/backup/portrait_heroine_C.aseprite + portrait_heroine_C.py (candidate C, hand-drawn eyes).
Tags: neutral 2 frames (open 3000 ms / blink 120 ms) · focus · hurt · smile · reveal (1 frame each).
Run: python ArtSource/src/portraits/portrait_heroine.py"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "..", "tools"))
from px import *
from portrait_riet_v6 import faces


def frames():
    e = faces()
    return [
        ("neutral", [e["neutral"], e["blink"]], [3000, 120]),
        ("focus", [e["focus"]], [100]),
        ("hurt", [e["hurt"]], [100]),
        ("smile", [e["smile"]], [100]),
        ("reveal", [e["reveal"]], [100]),
    ]


def main(build=True):
    a = Asset("Assets/Art/Portraits/portrait_heroine.aseprite", 112, 112, ["portrait"], preview_bg=(60, 56, 80))
    for name, fr, durs in frames():
        a.tag(name, fr, durs)
    export(a, "portraits", build=build, s=3)
    print("tags:", [t[0] for t in a.tags])


if __name__ == "__main__":
    main("--no-build" not in sys.argv)
