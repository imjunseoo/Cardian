"""CC0 comparison set: for each spec name pick 2-4 CC0 candidates, loudness-match them to our synthesized version
and write build/cc0/compare/*.ogg + compare.json (read by build_preview.py -> "CC0 비교" section).

Run with isolation, because the downloads are untrusted data:   python -I cc0_compare.py
(-I keeps the current/script directory off sys.path; this script adds only AudioSource/ and the user site-packages.)

Sources (all CC0, downloaded 2026-11-24 with the user's OK) are listed in SOURCES and in Docs/SOUND_LOG.md.
Raw downloads: build/cc0/raw/, extracted audio: build/cc0/x/<pack>/ (both git-ignored, nothing is copied into Assets).
"""
import json
import site
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
for _p in (str(HERE), site.getusersitepackages()):
    if _p not in sys.path:
        sys.path.append(_p)

import numpy as np  # noqa: E402
import soundfile as sf  # noqa: E402
from scipy import signal  # noqa: E402

from nb.dsp import SR, a2db, db2a, true_peak, limiter, hp, fade, maximum_filter1d, N, wrap  # noqa: E402
from nb.measure import momentary_max, integrated_lufs, band_ratios, loop_seam  # noqa: E402

X = HERE / "build" / "cc0" / "x"
RAW = HERE / "build" / "cc0" / "raw"
OUT = HERE / "build" / "cc0" / "compare"

SOURCES = {
    "kenney_casino": ("Kenney — Casino Audio", "Kenney", "https://kenney.nl/assets/casino-audio"),
    "kenney_impact": ("Kenney — Impact Sounds", "Kenney", "https://kenney.nl/assets/impact-sounds"),
    "kenney_interface": ("Kenney — Interface Sounds", "Kenney", "https://kenney.nl/assets/interface-sounds"),
    "kenney_ui": ("Kenney — UI Audio", "Kenney", "https://kenney.nl/assets/ui-audio"),
    "kenney_rpg": ("Kenney — RPG Audio", "Kenney", "https://kenney.nl/assets/rpg-audio"),
    "kenney_jingles": ("Kenney — Music Jingles", "Kenney", "https://kenney.nl/assets/music-jingles"),
    "starninjas": ("20 Sword Sound Effects (Attacks and Clashes)", "StarNinjas",
                   "https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes"),
    "artisticdude": ("RPG Sound Pack", "artisticdude", "https://opengameart.org/content/rpg-sound-pack"),
    "rubberduck": ("80 CC0 RPG SFX", "rubberduck", "https://opengameart.org/content/80-cc0-rpg-sfx"),
    "jaggedstone": ("Magic Spell SFX", "JaggedStone", "https://opengameart.org/content/magic-spell-sfx"),
    "vehicle": ("Fantasy Weapons and Apparel SFX Library", "Vehicle (Jan Schupke)",
                "https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library"),
    "randommind": ("Medieval: Battle", "RandomMind", "https://opengameart.org/content/medieval-battle"),
    "heartfelt": ("Heartfelt Battle (Loopable, fantasy, strings/piano/horn)", "(OGA 'request')",
                  "https://opengameart.org/content/heartfelt-battle-loopable-fantasy-stringspianohorn"),
    "doge": ("Fantasy - Battlegrounds", "Doge", "https://opengameart.org/node/114717"),
    "hydrogene": ("JRPG Epic Rock Battle Theme #1", "HydroGene",
                  "https://opengameart.org/content/jrpg-epic-rock-battle-theme-1"),
    "tinyworlds": ("Forest Ambience", "TinyWorlds", "https://opengameart.org/node/23888"),
    "springspring": ("Birds and Wind - Ambient", "Spring Spring",
                     "https://opengameart.org/content/birds-and-wind-ambient-birds-wind-and-synth"),
    # chiptune BGM candidates (downloaded 2026-11-24 with the user's OK: "1·2·4순위 받아서 BGM 비교 칸에 넣어줘")
    "hydrogene_jester": ("8-bit - Jester Battle", "HydroGene", "https://opengameart.org/node/159970"),
    "mintodog": ("8bit Action Boss Battle", "MintoDog", "https://opengameart.org/node/172914"),
    "pmiller": ("Chiptune Battle Music", "pmiller", "https://opengameart.org/content/chiptune-battle-music"),
}

K = {"kenney_casino": "kenney_casino-audio/Audio", "kenney_impact": "kenney_impact-sounds/Audio",
     "kenney_interface": "kenney_interface-sounds/Audio", "kenney_ui": "kenney_ui-audio/Audio",
     "kenney_rpg": "kenney_rpg-audio/Audio", "kenney_jingles": "kenney_music-jingles/Audio",
     "starninjas": "oga_starninjas_sword/sword - StarNinjas", "starninjas_clash": "oga_starninjas_clash",
     "artisticdude": "oga_artisticdude_rpg_sound_pack/RPG Sound Pack", "rubberduck": "oga_rubberduck_80_rpg_sfx",
     "vehicle": "oga_vehicle_weapons_apparel/sfx", "jaggedstone": "../raw"}


def x(src_key, rel):
    return X / K[src_key] / rel


def c(src, rel, key=None):
    """candidate: (source id for credits, path)"""
    return (src, x(key or src, rel))


JING = "Pizzicato jingles/jingles_PIZZI{:02d}.ogg"
STEEL = "Steel jingles/jingles_STEEL{:02d}.ogg"

# spec name -> candidates
SFX_CANDIDATES = {
    "sfx_card_pick": [c("kenney_casino", "card-slide-1.ogg"), c("kenney_casino", "card-slide-5.ogg"),
                      c("kenney_casino", "card-fan-2.ogg")],
    "sfx_card_place": [c("kenney_casino", "card-place-1.ogg"), c("kenney_casino", "card-place-3.ogg"),
                       c("kenney_casino", "card-shove-2.ogg")],
    "sfx_card_return": [c("kenney_casino", "card-slide-3.ogg"), c("kenney_casino", "card-shove-4.ogg")],
    "sfx_draw": [c("kenney_casino", "cards-pack-take-out-1.ogg"), c("kenney_casino", "card-slide-7.ogg"),
                 c("kenney_casino", "card-fan-1.ogg")],
    "sfx_ui_hover": [c("kenney_ui", "rollover2.ogg"), c("kenney_interface", "tick_002.ogg")],
    "sfx_ui_click": [c("kenney_ui", "click3.ogg"), c("kenney_interface", "click_001.ogg"),
                     c("kenney_interface", "select_001.ogg")],
    "sfx_commit": [c("artisticdude", "battle/sword-unsheathe.wav"), c("vehicle", "seax-unsheathe-01.wav"),
                   c("kenney_interface", "confirmation_002.ogg")],
    "sfx_slash_01": [c("starninjas", "sword.1.ogg"), c("starninjas", "sword.4.ogg"),
                     c("artisticdude", "battle/swing.wav"), c("rubberduck", "blade_01.ogg")],
    "sfx_chain_throw": [c("rubberduck", "chain_01.ogg"), c("rubberduck", "chain_02.ogg"),
                        c("artisticdude", "inventory/chainmail1.wav")],
    "sfx_chain_dash": [c("rubberduck", "chain_03.ogg"), c("artisticdude", "inventory/chainmail2.wav")],
    "sfx_arcane": [c("jaggedstone", "oga_jaggedstone_magical_1_0.ogg"), c("jaggedstone", "oga_jaggedstone_magical_4.ogg"),
                   c("rubberduck", "spell_01.ogg"), c("artisticdude", "battle/magic1.wav")],
    "sfx_buff": [c("jaggedstone", "oga_jaggedstone_magical_2.ogg"), c("jaggedstone", "oga_jaggedstone_magical_5.ogg"),
                 c("rubberduck", "spell_02.ogg")],
    "sfx_guard": [c("kenney_impact", "impactPlate_heavy_000.ogg"), c("kenney_impact", "impactBell_heavy_000.ogg"),
                  c("rubberduck", "metal_02.ogg")],
    "sfx_heal": [c("artisticdude", "inventory/bottle.wav"), c("artisticdude", "inventory/bubble.wav"),
                 c("jaggedstone", "oga_jaggedstone_magical_3.ogg")],
    "sfx_hit_enemy_01": [c("kenney_impact", "impactPunch_heavy_000.ogg"), c("kenney_rpg", "chop.ogg"),
                         c("kenney_rpg", "knifeSlice.ogg"), c("rubberduck", "blade_02.ogg")],
    "sfx_hit_player_01": [c("kenney_impact", "impactPunch_heavy_002.ogg"),
                          c("kenney_impact", "impactSoft_heavy_000.ogg"), c("kenney_impact", "impactMetal_medium_000.ogg")],
    "sfx_enemy_attack": [c("artisticdude", "battle/swing3.wav"), c("starninjas", "sword.7.ogg"),
                         c("rubberduck", "blade_03.ogg")],
    "sfx_parry": [c("starninjas", "sword_clash.1.ogg", "starninjas_clash"),
                  c("starninjas", "sword_clash.5.ogg", "starninjas_clash"),
                  c("vehicle", "sword-knife-clash-01.wav"), c("kenney_impact", "impactMetal_heavy_000.ogg")],
    "sfx_clash_fail": [c("vehicle", "sword-table-leg-scrape-01.wav"), c("vehicle", "sword-thermos-scrape-01.wav"),
                       c("kenney_interface", "error_004.ogg")],
    "sfx_parry_success": [c("kenney_impact", "impactBell_heavy_001.ogg"),
                          c("starninjas", "sword_clash.9.ogg", "starninjas_clash"), c("jaggedstone", "oga_jaggedstone_magical_7_0.ogg")],
    "sfx_counter": [c("starninjas", "sword.10.ogg"), c("artisticdude", "battle/swing2.wav")],
    "sfx_victory": [c("kenney_jingles", JING.format(2)), c("kenney_jingles", STEEL.format(2)),
                    c("kenney_jingles", JING.format(10))],
    "sfx_defeat": [c("kenney_jingles", STEEL.format(1)), c("kenney_jingles", JING.format(1)),
                   c("kenney_jingles", STEEL.format(14))],
}
# CC0 clash ladder: one sword clash pitched up in the same whole-tone steps as our sfx_clash_key_1..6
LADDER_SRC = ("starninjas", x("starninjas_clash", "sword_clash.3.ogg"))

# (credits id, file[, loop options]) - loop options make the file itself loop seamlessly:
#   pad_bars=(bpm, bars): MP3 -> drop the encoder's leading/trailing digital silence, keep exactly `bars` 4/4 bars and
#                         fold the few ms of note tails past the loop end back onto the start (like make_bgm's wrap)
#   loop_from=sec:        "loop" file whose repeat restarts at `sec` (found by matching the end with the audio before it)
LONG_CANDIDATES = {
    "bgm_forest_battle": [("hydrogene_jester", RAW / "chip_hydrogene_jester" / "jester_battle.mp3",
                           {"pad_bars": (140.0, 56), "genre": "칩튠 8비트", "note": "140 BPM · 56마디"}),
                          ("mintodog", RAW / "chip_mintodog_boss" / "boss_battle_bpm145.ogg",
                           {"genre": "칩튠 8비트", "note": "145 BPM · 38마디(파일 길이 = 정확히 38마디)"}),
                          ("mintodog", RAW / "chip_mintodog_climax" / "boss_battle_climax_bpm185.ogg",
                           {"genre": "칩튠 8비트", "note": "Climax 185 BPM · 42마디 — 적 HP가 낮을 때 등 전환용"}),
                          ("pmiller", RAW / "chip_pmiller_battle" / "battle_music_01-loop.ogg",
                           {"loop_from": 8.0, "genre": "칩튠", "note": "120 BPM · 반복 구간 8.0~152.0초(72마디)만 잘라 루프, "
                                                                     "앞 8초 인트로는 뺌"}),
                          ("randommind", RAW / "oga_randommind_medieval_battle.mp3"),
                          ("heartfelt", RAW / "oga_heartfelt_battle_loop.ogg"),
                          ("doge", RAW / "oga_doge_fantasy_battlegrounds.mp3"),
                          ("hydrogene", RAW / "oga_hydrogene_jrpg_battle_loop.mp3")],
    "amb_forest": [("tinyworlds", RAW / "oga_tinyworlds_forest_ambience.mp3"),
                   ("springspring", RAW / "oga_springspring_birds_wind.ogg")],
}
LONG_TARGET = {"bgm_forest_battle": -18.0, "amb_forest": -24.0}


def load(path):
    y, sr = sf.read(str(path), always_2d=True)
    y = y.T.astype(float)
    if sr != SR:
        y = signal.resample_poly(y, SR, sr, axis=-1)
    return y


def trim(m):
    env = maximum_filter1d(np.abs(m), size=N(0.01))
    idx = np.nonzero(env > db2a(-60) * np.max(np.abs(m)) / 0.9)[0] if np.max(np.abs(m)) > 0 else []
    if len(idx) == 0:
        return m
    a = max(0, idx[0] - N(0.0015))
    idx2 = np.nonzero(env > db2a(-62) * np.max(np.abs(m)) / 0.9)[0]
    b = min(len(m), idx2[-1] + N(0.005))
    return m[a:b]


def ceil_tp(y, ceiling=-1.0):
    if a2db(true_peak(y)) > ceiling:
        y = limiter(y, ceiling - 0.3)
    return y


def write_ogg(y, path):
    data = np.ascontiguousarray((y if y.ndim == 2 else y[None, :]).T, dtype=np.float32)
    with sf.SoundFile(str(path), "w", SR, data.shape[1], format="OGG", subtype="VORBIS", compression_level=0.3) as f:
        for i in range(0, len(data), 8192):
            f.write(data[i:i + 8192])


def metrics(y, long=False):
    b = band_ratios(y)
    out = {"dur": round(y.shape[-1] / SR, 2), "tp": round(float(a2db(true_peak(y))), 1),
           "hi": round(b["high5k-10k"], 1), "air": round(b["air>10k"], 1), "cent": int(b["centroid_hz"])}
    if long:
        out["lufs_i"] = round(integrated_lufs(y), 1)
    else:
        out["lufs_m"] = round(momentary_max(y), 1)
    return out


def credit(src, path):
    t, a, url = SOURCES[src]
    orig = path.name[len(f"oga_{src}_"):] if path.name.startswith(f"oga_{src}_") else path.name
    return {"src": src, "pack": t, "author": a, "url": url, "orig": orig, "license": "CC0"}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    meta = json.loads((HERE / "build" / "sfx_meta.json").read_text(encoding="utf-8"))
    res = {}
    for name, cands in SFX_CANDIDATES.items():
        target = meta[name]["target_lufs_m"]
        rows = []
        for k, (src, path) in enumerate(cands, 1):
            m = trim(hp(load(path).mean(axis=0), 25, 2))
            m = m - m.mean()
            m = m * db2a(target - momentary_max(m))
            m = fade(ceil_tp(m), 0.0008, min(0.03, 0.25 * len(m) / SR))
            fn = f"{name}__cc0_{k}.ogg"
            write_ogg(m, OUT / fn)
            rows.append({"file": "build/cc0/compare/" + fn, **credit(src, path), **metrics(m)})
        res[name] = rows
        print(f"{name:20s} {len(rows)} candidates (target LUFS-M {target})")
    # ladder
    src, path = LADDER_SRC
    base = trim(load(path).mean(axis=0))
    ladder = []
    for k in range(1, 7):
        ratio = 2 ** (2 * (k - 1) / 12)
        y = signal.resample(base, int(round(len(base) / ratio)))
        target = meta[f"sfx_clash_key_{k}"]["target_lufs_m"]
        y = y * db2a(target - momentary_max(y))
        y = fade(ceil_tp(y), 0.0008, 0.02)
        fn = f"sfx_clash_key_{k}__cc0_ladder.ogg"
        write_ogg(y, OUT / fn)
        ladder.append({"file": "build/cc0/compare/" + fn, **credit(src, path), **metrics(y),
                       "note": f"+{2 * (k - 1)} 반음"})
    res["_ladder"] = ladder
    print("clash ladder: 6 pitched copies")
    for name, cands in LONG_CANDIDATES.items():
        rows = []
        for k, cand in enumerate(cands, 1):
            src, path = cand[0], cand[1]
            opt = cand[2] if len(cand) > 2 else {}
            y = load(path)
            if y.shape[0] == 1:
                y = np.vstack([y, y])
            if opt.get("pad_bars"):
                bpm, bars = opt["pad_bars"]
                nz = np.nonzero(np.abs(y).max(axis=0) > 1e-4)[0]
                Lp = int(round(bars * 240.0 / bpm * SR))
                y = wrap(y[:, nz[0]:], Lp)
            if opt.get("loop_from"):
                y = y[:, N(opt["loop_from"]):]
            y = y - y.mean(axis=-1, keepdims=True)
            y = y * db2a(LONG_TARGET[name] - integrated_lufs(y))
            y = ceil_tp(y)
            fn = f"{name}__cc0_{k}.ogg"
            write_ogg(y, OUT / fn)
            mt = metrics(y, long=True)
            dec = sf.read(str(OUT / fn), always_2d=True)[0].T  # seam as the player will see it (after Vorbis)
            mt["seam"] = round(max(s["step_ratio"] for s in loop_seam(dec)), 2)
            mt.update({kk: opt[kk] for kk in ("genre", "note") if kk in opt})
            ends = [float(a2db(np.sqrt(np.mean(y[:, sl] ** 2)) + 1e-9)) - mt["lufs_i"]
                    for sl in (slice(0, N(0.3)), slice(-N(0.3), None))]
            mt["fade_ends"] = bool(min(ends) < -25.0)  # starts/ends in near-silence -> a song, not a loop
            rows.append({"file": "build/cc0/compare/" + fn, **credit(src, path), **mt})
            print(f"{name:20s} {src:12s} {mt['dur']:6.1f}s  LUFS-I {mt['lufs_i']}  seam {mt['seam']}  "
                  f"fade_ends {mt['fade_ends']}  hi {mt['hi']}")
        res[name] = rows
    (OUT / "compare.json").write_text(json.dumps(res, ensure_ascii=False, indent=1), encoding="utf-8")
    print("compare.json written")


if __name__ == "__main__":
    main()
