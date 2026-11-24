"""Re-render every sound, measure, rebuild the preview page.  python render_all.py

In-game files (Assets/Audio) come from CC0 sources via cc0_assets.py (user decision 2026-11-24).
The synthesized set is still rendered to build/synth/ for comparison.
CC0 steps need the downloads in build/cc0 (see Docs/SOUND_LOG.md) and run with `python -I` (untrusted files).
"""
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
have_cc0 = (HERE / "build" / "cc0" / "x").exists()
steps = [[s] for s in ("make_sfx.py", "make_bgm.py", "make_field_bgm.py", "make_amb.py", "encode_ogg.py",
                           "verify_sfx.py")]
if have_cc0:
    steps.append(["-I", "cc0_assets.py"])
else:
    print("!! build/cc0 missing: Assets/Audio is left as committed (CC0 files)")
steps.append(["analyze.py"])
if have_cc0:
    steps.append(["-I", "cc0_compare.py"])
steps.append(["build_preview.py"])
for args in steps:
    print(f"=== {' '.join(args)}")
    subprocess.run([sys.executable, *args[:-1], str(HERE / args[-1])], cwd=HERE, check=True)
