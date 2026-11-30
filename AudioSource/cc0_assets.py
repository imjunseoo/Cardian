"""In-game sounds from CC0 sources -> Assets/Audio.

python -I cc0_assets.py        (-I: the downloads under build/cc0 are untrusted data; see cc0_compare.py)

History
- v1 (2026-11-24, user: "전부 CC0로 바꾸자"): one CC0 file per sound, loudness/timing matched.
  Backup: build/backup/cc0_v1_2026-11-24/
- v2 (2026-11-24, user via main session: "전투 효과음들이 좀 밋밋한거같은데 더 강렬하고 더 화려한 사운드들로"):
  combat sounds are layered anime-action style from the CC0 material already downloaded (no new downloads):
  sharp swish + heavy low impact (Kenney impactMining) + metal ring (impactMetal / impactBell) + sparkly high tail
  (Vehicle sword-knife-clash) + short reverb tail + light saturation. Bigger skills are bigger and louder.
  New: sfx_arcane_charge, sfx_arcane_wave, sfx_shuffle, sfx_discard. sfx_arcane is now the hit explosion.

- SFX: Assets/Audio/SFX/<name>.wav, 44.1 kHz / 16-bit / mono, per-sound loudness target (LUFS-M), TP <= -1 dBTP.
- Timing: where the code plays a sound at anim start, its loudest point sits on the FX_LOG hit frame
  (slash 0.17 s, enemy_attack 0.28 s, counter 0.15 s, heal chime 0.27 s). Hit / burst sounds start on their impact.
- Ear fatigue: non-combat sounds get the lowest-impact low-pass (none / 9 / 8 / 7 kHz) that meets the guideline;
  combat sounds are allowed to sparkle (12 kHz air filter only) - the brightness is reported as a warning.
- Loops: Assets/Audio/BGM/{bgm_forest_battle, amb_forest}.ogg, stereo, seamless (seam fixed + checked after decode).
- Credits/processing for every file -> build/cc0_assets.json (preview page) and Docs/SOUND_LOG.md.
"""
import json
import zlib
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

from nb.dsp import (SR, N, a2db, db2a, true_peak, limiter, hp, lp, fade, write_wav, mix_into, room, sat,  # noqa: E402
                    circular_process, maximum_filter1d, uniform_filter1d)
from nb.measure import momentary_max, integrated_lufs, band_ratios, loop_seam  # noqa: E402
import cc0_compare as C  # noqa: E402  (SOURCES, paths)
import encode_ogg as E  # noqa: E402  (encode, rotations)
import make_sfx  # noqa: E402  (per-sound loudness targets of the original set)

ASSETS = HERE.parent / "Assets" / "Audio"
STAGE = HERE / "build"  # candidates waiting for the user's listening check: opt stage="<folder>" -> build/<folder>/; not in Assets


def L(src, rel, at=0.0, db=0.0, rate=1.0, maxdur=None, key=None, rev=False, tail=None, ramp=None, hpf=None,
      lpf=None, peak_at=None):
    """one layer of a sound, taken from a CC0 file (`src` = credits id).
    at      start time (s), or with peak_at: put the layer's loudest 10 ms at that time (lead-in cut if needed)
    db      gain;  rate: playback-rate pitch change (0.9 = 10 % lower, longer);  ramp=(r0, r1): rate glides
    rev     reverse (a decay becomes a swell);  tail: keep only the last N s (after rev)
    maxdur  cap the length with a fade;  hpf / lpf: per-layer filters"""
    if src == "synth":  # our own synthesized material: "ch3/..." (ch3_synth.py), "cards/..." (cards_synth.py)
        path = HERE / "build" / "synth" / rel
    else:
        path = C.RAW / rel if (key or src) == "raw" else C.x(key or src, rel)
    return {"src": src, "path": path, "at": at, "db": db, "rate": rate, "maxdur": maxdur, "rev": rev, "tail": tail,
            "ramp": ramp, "hpf": hpf, "lpf": lpf, "peak_at": peak_at}


SW = "sword.{}.ogg"
CL = "sword_clash.{}.ogg"
P = "impactPunch_heavy_00{}.ogg"
MINE = "impactMining_00{}.ogg"
MAG = "oga_jaggedstone_magical_{}.ogg"
SPARK = "sword-knife-clash-0{}.wav"


def boom(n=0, db=0.0, rate=1.0, **kw):  # deep low impact (Kenney impactMining, centre ~110 Hz)
    return L("kenney_impact", MINE.format(n), db=db, rate=rate, **kw)


def ring(name, db=0.0, rate=1.0, **kw):  # metal ring / body (Kenney impact)
    return L("kenney_impact", name, db=db, rate=rate, **kw)


def sparkle(n=1, db=-10.0, rate=1.0, **kw):  # bright shimmering steel tail (Vehicle sword-knife-clash, ~8.7 kHz)
    return L("vehicle", SPARK.format(n), db=db, rate=rate, hpf=2500.0, **kw)


def shing(db=-9.0, **kw):  # thin blade 'shing' (Kenney drawKnife1, ~6 kHz)
    return L("kenney_rpg", "drawKnife1.ogg", db=db, **kw)


# name: (layers, options, description)
#   options: target (LUFS-M), align (anchor s: move the loudest point of `layers` there),
#            anchor_layers (placed relative to the anchor; their `peak_at` is an offset from it),
#            verb=(rt60, wet), drive (soft saturation), bright (combat: 12 kHz air filter only), pad, fade_out
SPEC = {}


def add(name, layers, desc, **opt):
    SPEC[name] = (layers, opt, desc)


# ---------------------------------------------------------------- cards / UI (unchanged from v1, except draw)
add("sfx_card_pick", [L("kenney_casino", "card-slide-1.ogg")], "카드 집기: Kenney 카드 슬라이드", target=-27.0)
add("sfx_card_place", [L("kenney_casino", "card-place-1.ogg")], "카드 꽂기: Kenney 카드 내려놓기", target=-23.0)
add("sfx_card_return", [L("kenney_casino", "card-slide-3.ogg")], "카드 되돌리기: Kenney 카드 슬라이드", target=-26.0)
add("sfx_draw", [L("kenney_casino", "card-slide-2.ogg", rate=1.08, maxdur=0.2)],
    "카드 뽑기(v2): 짧은 카드 슬라이드를 8% 높이고 0.2초로 잘라 또렷하게. 한 장마다 연속 재생용", target=-27.0, fade_out=0.06)
add("sfx_shuffle", [L("kenney_casino", "card-shuffle.ogg", maxdur=1.3)],
    "덱 섞기(신규): Kenney 카드 셔플 1.3초(뒤 0.25초 페이드)", target=-24.0, fade_out=0.25)
add("sfx_discard", [L("kenney_casino", "card-shove-3.ogg", maxdur=0.5), L("kenney_casino", "card-place-2.ogg", at=0.12,
                                                                          db=-8.0, maxdur=0.3)],
    "버린 더미로(신규): Kenney 카드 밀어내기 + 0.12초에 살짝 내려앉는 소리", target=-25.0, fade_out=0.15)
add("sfx_ui_hover", [L("kenney_ui", "rollover2.ogg")], "UI 호버: Kenney 롤오버", target=-33.0)
add("sfx_ui_click", [L("kenney_ui", "click3.ogg")],
    "UI 클릭: Kenney 클릭. 소리 전체가 순간 피크라 피크 상한 −1 dBTP에서 −29 LUFS-M이 최대", target=-29.0)
add("sfx_commit", [L("artisticdude", "battle/sword-unsheathe.wav")], "전투 개시: 칼 뽑는 소리", target=-17.0)

# ---------------------------------------------------------------- player attacks (v2: layered)
for _i, (_n, _r) in enumerate([(1, 1.04), (4, 1.0), (3, 1.06)], 1):
    add(f"sfx_slash_0{_i}",
        [L("starninjas", SW.format(_n), rate=_r)],
        f"베기 {_i}(v2): StarNinjas 칼 휘두르기(최고점 0.17초) + 같은 소리를 낮춘 몸통 바람 + 칼날 '스링' + 금속 반짝임 꼬리",
        target=-20.5, align=0.17, bright=True, verb=(0.45, 0.12),
        anchor_layers=[L("starninjas", SW.format(_n), rate=_r * 0.6, db=-9.0, peak_at=0.0),
                       shing(db=-10.0, peak_at=-0.015),
                       sparkle(2, db=-17.0, peak_at=0.01, maxdur=0.6)])
add("sfx_chain_throw",
    [L("rubberduck", "chain_01.ogg")],
    "사슬 던지기(v2): rubberduck 사슬(최고점 0.12초) + 짧은 바람 + 금속 걸쇠 '착' + 반짝임",
    target=-20.5, align=0.12, bright=True, verb=(0.35, 0.1),
    anchor_layers=[L("artisticdude", "battle/swing.wav", rate=1.2, db=-5.0, peak_at=-0.04),
                   L("kenney_rpg", "metalLatch.ogg", db=-9.0, peak_at=0.0),
                   sparkle(2, db=-20.0, peak_at=0.0, maxdur=0.4)])
add("sfx_chain_dash",
    [L("rubberduck", "chain_03.ogg")],
    "사슬 대시(v2): rubberduck 사슬 감기 + 몸이 끌려가는 큰 바람(최고점 0.1초) + 0.12초 찌르기 무게(저음)",
    target=-19.5, bright=True, verb=(0.35, 0.1),
    anchor_layers=[L("starninjas", SW.format(5), rate=0.85, db=-3.0, peak_at=0.10),
                   boom(1, db=-11.0, rate=1.4, peak_at=0.12)])
add("sfx_arcane_charge",
    [L("jaggedstone", MAG.format(4), key="raw", rev=True, tail=0.5, ramp=(0.8, 1.45)),
     L("jaggedstone", MAG.format("7_0"), key="raw", rev=True, tail=0.5, ramp=(0.9, 1.6), db=-4.0),
     L("artisticdude", "inventory/metal-ringing.wav", rev=True, tail=0.45, ramp=(1.0, 1.5), db=-10.0, hpf=2500.0)],
    "마력 모으기(신규): JaggedStone 마법 2개 + 금속 울림을 거꾸로 재생(점점 커짐)하면서 재생 속도를 올려 음이 올라감. "
    "약 0.4초, 끝에서 가장 큼", target=-20.0, bright=True, fade_out=0.03, swell=2.0)
add("sfx_arcane_wave",
    [L("starninjas", SW.format(5), rate=1.15)],
    "검기 발사(신규): StarNinjas 휘두르기를 높여 '슈욱'(최고점 0.1초) + 낮춘 몸통 바람 + 주문음 + 칼날 '스링'",
    target=-18.5, align=0.10, bright=True, verb=(0.7, 0.16),
    anchor_layers=[L("starninjas", SW.format(5), rate=0.7, db=-7.0, peak_at=0.0),
                   L("rubberduck", "spell_01.ogg", db=-5.0, peak_at=0.0),
                   shing(db=-9.0, peak_at=-0.02)])
add("sfx_arcane",
    [boom(0), ring("impactGlass_medium_001.ogg", db=-4.0), ring("impactMetal_heavy_000.ogg", db=-7.0),
     L("jaggedstone", MAG.format(2), key="raw", db=-3.0, peak_at=0.03),
     L("rubberduck", "spell_fire_05.ogg", db=-7.0, peak_at=0.08),
     sparkle(1, db=-8.0, at=0.01), L("jaggedstone", MAG.format("7_0"), key="raw", db=-11.0, peak_at=0.25)],
    "마력 베기 명중 폭발(v2, 역할 바뀜): 첫 순간에 저음 폭발 + 결정 깨짐 + 금속 + 마법 개화 + 불꽃 + 반짝임 꼬리, 긴 잔향. "
    "**명중 순간에 재생**(파일 시작 = 폭발)", target=-14.5, bright=True, verb=(1.6, 0.24), drive=1.3)
add("sfx_buff", [L("jaggedstone", MAG.format(5), key="raw")], "강화: JaggedStone 마법음", target=-21.0)
add("sfx_guard",
    [ring("impactPlate_heavy_000.ogg"), ring("impactBell_heavy_002.ogg", db=-6.0), boom(1, db=-9.0, rate=1.2),
     L("jaggedstone", MAG.format("6_0"), key="raw", db=-9.0, peak_at=0.12)],
    "막기(v2): Kenney 금속판 충격 + 종 울림 + 저음 + 방벽 마법 반짝임", target=-19.0, bright=True, verb=(0.8, 0.18))
add("sfx_heal", [L("artisticdude", "inventory/bottle.wav"), L("jaggedstone", MAG.format(3), at=0.27, db=-3.0, key="raw")],
    "응급약: 병 소리(0초) + 마시는 프레임 0.27초에 JaggedStone 마법 차임", target=-21.0)

# ---------------------------------------------------------------- hits (v2)
for _i, (_p, _cut, _b, _br, _rg) in enumerate([(0, "knifeSlice2.ogg", 0, 1.0, "impactMetal_light_000.ogg"),
                                               (1, "chop.ogg", 1, 1.1, "impactMetal_light_001.ogg"),
                                               (3, "knifeSlice2.ogg", 0, 0.95, "impactMetal_light_000.ogg")], 1):
    add(f"sfx_hit_enemy_0{_i}",
        [L("kenney_impact", P.format(_p)), L("kenney_rpg", _cut, db=-5.0, rate=1.08 if _i == 3 else 1.0, maxdur=0.12),
         boom(_b, db=-3.0, rate=_br), ring(_rg, db=-10.0, rate=1.0 + 0.05 * _i), sparkle(2, db=-18.0, at=0.01, maxdur=0.6)],
        f"적 타격 {_i}(v2): Kenney 묵직한 타격 + 칼 베임 + 깊은 저음 폭발 + 금속 울림 + 반짝임 꼬리",
        target=-19.0, bright=True, verb=(0.5, 0.12), drive=1.3)
for _i, _p in enumerate([2, 4], 1):
    add(f"sfx_hit_player_0{_i}",
        [L("kenney_impact", P.format(_p), rate=0.9), boom(1, db=-2.0, rate=0.85),
         ring("impactMetal_medium_000.ogg", db=-10.0, rate=0.8), L("kenney_impact", "impactSoft_heavy_000.ogg", db=-6.0)],
        f"주인공 피격 {_i}(v2): 낮춘 묵직한 타격 + 더 깊은 저음 + 녹슨 금속 '탱' + 둔탁한 몸통. 반짝임 없이 어둡게(적 타격과 구분)",
        target=-18.5, bright=True, verb=(0.4, 0.1), drive=1.4)
add("sfx_enemy_attack",
    [L("starninjas", SW.format(7), rate=0.9)],
    "고블린 공격(v2): 낮춘 StarNinjas 휘두르기(최고점 0.28초) + 날카로운 짧은 바람 + 훨씬 낮춘 몸통 바람 + 감는 '착'",
    target=-20.5, align=0.28, bright=True, verb=(0.35, 0.1),
    anchor_layers=[L("artisticdude", "battle/swing2.wav", rate=0.8, db=-4.0, peak_at=0.0),
                   L("starninjas", SW.format(7), rate=0.55, db=-8.0, peak_at=0.0),
                   L("kenney_rpg", "metalLatch.ogg", rate=0.7, db=-12.0, peak_at=-0.26)])

# ---------------------------------------------------------------- parry / clash (v2)
add("sfx_parry",
    [L("starninjas", CL.format(1), key="starninjas_clash"), sparkle(1, db=-6.0), ring("impactMetal_heavy_000.ogg", db=-4.0),
     boom(0, db=-6.0, rate=1.2)],
    "패링(v2): StarNinjas 칼 맞부딪힘 + 긴 강철 반짝임 + 무거운 금속 + 저음 쿵, 잔향 꼬리",
    target=-15.0, bright=True, verb=(0.9, 0.18), drive=1.2)
for _k in range(1, 7):
    _r = 2 ** (2 * (_k - 1) / 12)
    add(f"sfx_clash_key_{_k}",
        [L("starninjas", CL.format(3), key="starninjas_clash", rate=_r), ring("impactMetal_light_000.ogg", db=-10.0, rate=_r),
         sparkle(2, db=-14.0 + 1.2 * (_k - 1), rate=_r, maxdur=0.6), boom(1, db=-15.0 + 1.6 * (_k - 1), rate=1.0 + 0.05 * _k)],
        f"경합 {_k}번째 키(v2): 칼 맞부딪힘·금속 울림·반짝임을 +{2 * (_k - 1)}반음 올림. 번호↑ = 음높이·저음·반짝임·잔향·크기↑",
        target=-21.0 + 0.6 * (_k - 1), bright=True, verb=(0.3 + 0.1 * _k, 0.08 + 0.02 * _k), drive=1.1 + 0.04 * _k)
add("sfx_clash_fail", [L("vehicle", "sword-table-leg-scrape-01.wav", maxdur=0.8)],
    "경합 실패: Vehicle 칼 긁힘(0.8초로 자름)", target=-19.0, fade_out=0.3)
add("sfx_parry_success",
    [L("starninjas", CL.format(9), key="starninjas_clash"), ring("impactBell_heavy_001.ogg", db=-4.0),
     ring("impactMetal_heavy_001.ogg", db=-3.0), boom(0, db=-2.0, rate=0.9), sparkle(1, db=-4.0),
     L("jaggedstone", MAG.format("7_0"), key="raw", db=-10.0, at=0.02)]
    + [L("rubberduck", "item_gem_03.ogg", db=-14.0, rate=_r, at=_t) for _t, _r in ((0.08, 1.0), (0.14, 1.26), (0.2, 1.5))],
    "경합 성공(v2): 앞 0.05초 비움 → 칼 부딪힘 + 종 + 무거운 금속 + 큰 저음 폭발 + 긴 강철 반짝임 + 마법 꼬리 + 올라가는 보석 반짝임 3번, 긴 잔향",
    target=-13.5, bright=True, verb=(1.4, 0.22), drive=1.2, pad=0.05)
add("sfx_counter",
    [L("starninjas", SW.format(10), rate=1.03)],
    "반격(v2): 큰 휘두르기(최고점 0.15초) + 0.15초에 묵직한 타격·칼 베임·큰 저음 폭발·무거운 금속·반짝임, 직전에 칼날 '스링'",
    target=-13.5, align=0.15, bright=True, verb=(1.0, 0.18), drive=1.2,
    anchor_layers=[L("kenney_impact", P.format(0), db=-1.0, peak_at=0.0), L("kenney_rpg", "knifeSlice2.ogg", db=-6.0, peak_at=0.0, maxdur=0.12),
                   boom(0, db=-1.0, peak_at=0.0), ring("impactMetal_heavy_001.ogg", db=-6.0, peak_at=0.0),
                   sparkle(1, db=-8.0, peak_at=0.01), shing(db=-8.0, peak_at=-0.03)])
add("sfx_victory", [L("kenney_jingles", C.JING.format(2))], "승리: Kenney 피치카토 징글(음이 올라감)", target=-16.0)
add("sfx_defeat", [L("kenney_jingles", C.JING.format(1))], "패배: Kenney 피치카토 징글(음이 내려감)", target=-18.0)

# ---------------------------------------------------------------- chapter 1 field / village (2026-11-24, 신규)
GRASS = "footstep_grass_00{}.ogg"
CONC = "footstep_concrete_00{}.ogg"
for _i, _n in enumerate([0, 3, 4], 1):
    add(f"sfx_step_grass_0{_i}", [L("kenney_impact", GRASS.format(_n), maxdur=0.22)],
        f"발소리 잔디 {_i}(신규): Kenney 잔디 발소리, 0.22초로 짧게. 걸음마다 랜덤 + pitch ±4%", target=-31.0, fade_out=0.08)
for _i, (_n, _g) in enumerate([(1, 0), (2, 1), (4, 0)], 1):
    add(f"sfx_step_stone_0{_i}", [L("kenney_impact", CONC.format(_n), rate=1.0 + 0.04 * (_i - 2)),
                                  L("kenney_rpg", f"footstep0{_g}.ogg", db=-7.0, maxdur=0.12)],
        f"발소리 돌길 {_i}(신규): Kenney 콘크리트 발소리 + 부츠 자갈 질감(−7 dB)", target=-31.0, fade_out=0.05)
add("sfx_talk_blip", [], "대사 글자음(신규, 합성): 아주 짧은 부드러운 '삑'(45 ms). 2~3글자마다 1번, pitch ±6% 랜덤",
    target=-30.0, synth="sfx_talk_blip")
add("sfx_quest_accept", [L("kenney_rpg", "bookOpen.ogg"), L("kenney_jingles", C.JING.format(16), at=0.08, db=-2.0)],
    "의뢰 수락(신규): 의뢰서 펼치는 종이 소리 + 0.08초에 짧게 올라가는 피치카토(PIZZI16)", target=-21.0)
add("sfx_quest_done", [L("kenney_jingles", C.JING.format(4)), L("rubberduck", "item_gem_02.ogg", at=0.35, db=-10.0)],
    "의뢰 달성(신규, 3마리): 크게 올라가는 피치카토(PIZZI04, +9반음) + 끝에 작은 반짝임", target=-19.0)
add("sfx_quest_report", [L("kenney_rpg", "bookPlace3.ogg"), L("kenney_jingles", C.JING.format(10), at=0.12, db=-2.0)],
    "의뢰 보고(신규): 의뢰서를 책상에 '탁' + 올라가는 피치카토(PIZZI10). 보상 은화는 sfx_silver를 이어서", target=-20.0)
add("sfx_silver", [L("rubberduck", "item_coins_01.ogg"), L("kenney_rpg", "handleCoins2.ogg", at=0.04, db=-6.0)],
    "은화 획득(신규): rubberduck 동전 + Kenney 동전 쥐는 소리", target=-22.0)
add("sfx_chest_open", [L("rubberduck", "lock_02.ogg"), L("kenney_rpg", "creak1.ogg", at=0.12, db=-3.0),
                       L("rubberduck", "item_gem_02.ogg", at=0.55, db=-9.0)],
    "상자 열기(신규): 자물쇠 '딸깍' → 뚜껑 삐걱 → 작은 반짝임", target=-20.0)
add("sfx_encounter",
    [L("vehicle", SPARK.format(1), rev=True, tail=0.4, db=-4.0, hpf=1500.0),
     L("kenney_jingles", "Hit jingles/jingles_HIT10.ogg", at=0.38), ring("impactMetal_heavy_001.ogg", db=-6.0, at=0.38),
     boom(0, db=-5.0, at=0.38), sparkle(2, db=-12.0, at=0.39, maxdur=0.8)],
    "적과 마주침(신규): 0.38초 동안 강철 울림을 거꾸로(점점 커지는 '스으읍') → 0.38초에 타격 징글 + 금속 + 저음 '쾅'. "
    "전투로 넘어가는 신호", target=-16.0, bright=True, verb=(0.8, 0.15))
add("sfx_menu_open", [L("kenney_rpg", "bookOpen.ogg"), L("kenney_interface", "maximize_001.ogg", db=-9.0)],
    "메뉴 열기(신규): 책 펼침 + 위로 올라가는 작은 '슉'", target=-24.0)
add("sfx_menu_close", [L("kenney_rpg", "bookClose.ogg"), L("kenney_interface", "minimize_001.ogg", db=-9.0)],
    "메뉴 닫기(신규): 책 덮음 + 내려가는 작은 '슉'", target=-24.0)
add("sfx_deck_add", [L("kenney_casino", "card-slide-5.ogg", maxdur=0.35), L("kenney_interface", "pluck_001.ogg", at=0.1, db=-7.0)],
    "덱에 넣기(신규): 카드가 덱으로 미끄러짐 + 0.1초에 '똥'(플럭)", target=-25.0, fade_out=0.08)
add("sfx_deck_remove", [L("kenney_casino", "card-slide-6.ogg", maxdur=0.35),
                        L("kenney_interface", "pluck_002.ogg", at=0.12, db=-7.0, rate=0.85)],
    "덱에서 빼기(신규): 카드가 빠져나옴 + 0.12초에 낮은 '똥'(넣기와 구분)", target=-25.0, fade_out=0.08)
add("sfx_area_enter",
    [L("artisticdude", "inventory/metal-ringing.wav", rev=True, tail=0.45, db=-8.0, hpf=1200.0),
     L("jaggedstone", MAG.format("6_0"), key="raw", peak_at=0.45, db=-2.0),
     L("kenney_interface", "glass_001.ogg", at=0.45, db=-8.0)],
    "지역 이름(신규): 점점 커지는 맑은 울림 → 0.45초(이름이 뜨는 순간)에 부드러운 마법음 + 유리 '팅'",
    target=-23.0, verb=(1.2, 0.2))

# ---------------------------------------------------------------- home · dream · shop · decorating (2026-11-25, 신규)
add("sfx_door", [L("kenney_rpg", "doorOpen_1.ogg"), L("kenney_rpg", "doorClose_2.ogg", at=0.55, db=-2.0)],
    "문(신규): 나무문 열림 → 0.55초에 닫힘. 집에 드나드는 화면 전환에 한 번", target=-22.0, verb=(0.4, 0.1))
add("sfx_sleep", [L("kenney_rpg", "cloth3.ogg"), L("jaggedstone", MAG.format(3), key="raw", at=0.35, db=-2.0),
                  L("rubberduck", "item_gem_02.ogg", at=1.0, db=-10.0)],
    "쉬기(신규, HP 가득): 이불 바스락 → 0.35초에 따뜻한 회복 마법음 → 끝에 작은 반짝임", target=-21.0, verb=(0.9, 0.18))
add("sfx_wake",
    [L("jaggedstone", MAG.format("7_0"), key="raw", rev=True, tail=0.6, db=0.0),
     L("kenney_impact", "impactGlass_light_002.ogg", at=0.6, db=-4.0), L("kenney_rpg", "cloth2.ogg", at=0.62, db=-4.0)],
    "깨어남(신규): 0.6초 동안 거꾸로 차오르는 마법음(꿈이 빨려 나감) → 0.6초에 맑은 '팅' + 이불 바스락(몸을 일으킴)",
    target=-21.0, verb=(1.0, 0.2))
add("sfx_furn_place", [L("kenney_impact", "impactWood_medium_000.ogg"),
                       L("kenney_impact", "impactPlank_medium_000.ogg", db=-7.0, maxdur=0.4)],
    "가구 놓기(신규): 묵직한 나무 '쿵' + 마룻바닥 울림", target=-22.0, fade_out=0.08)
add("sfx_furn_pick", [L("kenney_rpg", "cloth4.ogg", db=-4.0), L("kenney_impact", "impactWood_light_001.ogg", at=0.02, db=-3.0)],
    "가구 집기(신규): 가볍게 들어 올리는 나무 '톡' + 스치는 소리", target=-24.0)
add("sfx_furn_rotate", [L("rubberduck", "wood_02.ogg"), L("kenney_rpg", "creak2.ogg", rate=1.25, maxdur=0.3, db=-6.0),
                        L("kenney_impact", "impactWood_light_000.ogg", at=0.18, db=-6.0)],
    "가구 돌리기(신규): 나무 끌림 + 짧은 삐걱 + 0.18초에 내려놓는 '톡'", target=-24.0, fade_out=0.08)
add("sfx_furn_bad", [L("kenney_impact", "impactSoft_medium_000.ogg"), L("kenney_interface", "error_004.ogg", at=0.02, db=-4.0)],
    "못 놓는 칸(신규): 둔탁한 '퉁' + 낮은 오류음", target=-24.0)
add("sfx_buy", [L("rubberduck", "item_coins_03.ogg"), L("kenney_casino", "chip-lay-1.ogg", db=-6.0),
                L("kenney_interface", "confirmation_003.ogg", at=0.12, db=-5.0)],
    "사기(신규): 동전 짤랑 + 계산대에 내려놓는 '착' + 0.12초에 확인음", target=-21.0)
add("sfx_buy_fail", [L("kenney_interface", "error_003.ogg"), L("rubberduck", "item_coins_01.ogg", rate=0.8, db=-14.0, maxdur=0.25)],
    "은화 모자람(신규): 오류음 + 아주 작은 동전 한 닢(모자란 느낌)", target=-23.0)
add("sfx_target", [L("kenney_interface", "select_001.ogg"),
                   L("starninjas", CL.format(2), key="starninjas_clash", rate=1.6, maxdur=0.12, db=-14.0)],
    "적 지목(신규): 또렷한 '틱' + 아주 짧은 칼날 반짝임(조준이 맞는 느낌)", target=-24.0, fade_out=0.05)
add("sfx_tip", [L("kenney_rpg", "bookFlip3.ogg")], "안내 상자 넘김(신규): 짧은 종이 넘김", target=-27.0)
add("sfx_pick", [L("rubberduck", "item_misc_01.ogg"), L("artisticdude", "inventory/bubble2.wav", db=-8.0)],
    "줍기(신규): 버섯·물건을 집는 소리 + 작은 '퐁'", target=-23.0)
add("sfx_side_done", [L("kenney_jingles", C.JING.format(15)), L("rubberduck", "item_gem_02.ogg", at=0.4, db=-10.0)],
    "곁가지 의뢰 끝(신규): 오르는 피치카토(PIZZI15, +4.9반음) + 작은 반짝임. 본 의뢰 달성(sfx_quest_done)보다 작고 짧게",
    target=-20.0)

# ---------------------------------------------------------------- title · menus · ch1 end · group battle · ch2 (2026-11-26)
add("sfx_menu_move", [L("kenney_interface", "select_002.ogg")], "메뉴 줄 옮김(신규): 아주 짧고 부드러운 '톡'", target=-29.0)
add("sfx_menu_select", [L("kenney_interface", "confirmation_001.ogg"), L("kenney_interface", "tick_004.ogg", db=-8.0)],
    "메뉴 고름(신규): '딸깍' + 따뜻한 확인음", target=-24.0)
add("sfx_pause_open", [L("rubberduck", "lock_03.ogg", rate=1.1), L("kenney_interface", "maximize_002.ogg", db=-5.0)],
    "일시정지 열기(신규): 태엽이 멈추는 금속 '딸칵' + 올라가는 '슉'(덱 메뉴의 책 소리와 구분)", target=-25.0)
add("sfx_pause_close", [L("kenney_interface", "minimize_002.ogg", db=-5.0), L("rubberduck", "lock_03.ogg", rate=0.9, at=0.05)],
    "일시정지 닫기(신규): 내려가는 '슉' + 태엽이 다시 걸리는 '딸칵'", target=-25.0)
add("sfx_helda_step", [L("kenney_impact", "footstep_wood_000.ogg", rate=0.9),
                       L("kenney_impact", "impactWood_heavy_001.ogg", db=-5.0),
                       L("vehicle", "belt-buckle-01.wav", at=0.02, db=-16.0, maxdur=0.15)],
    "헬다 발소리(신규): 길드 마루 위 묵직한 부츠 '쿵' + 허리의 검·버클이 살짝 '찰'. 한 걸음씩 재생", target=-24.0, fade_out=0.1)
add("sfx_chapter_end", [], "장 끝 카드(신규, 합성): 하프가 D장조로 올라가고 벨·패드가 가라앉은 뒤 시계 '똑, 딱' 두 번(내일도 출근). 약 4.9초(뒤 1초는 잔향 꼬리)",
    target=-18.0, synth="sfx_chapter_end", fade_out=0.6)
add("sfx_foe_down", [L("kenney_impact", "impactSoft_heavy_002.ogg"),
                     L("rubberduck", "creature_hurt_01.ogg", rate=1.1, maxdur=0.4, db=-8.0),
                     L("kenney_impact", "footstep_grass_001.ogg", at=0.05, db=-10.0, maxdur=0.3)],
    "무리 중 한 마리 쓰러짐(신규): 둔탁하게 쓰러지는 '털썩' + 짧은 신음 + 이끼·풀 바스락. 징글 없이 짧게(승리음과 구분)",
    target=-21.0)
add("sfx_sling_throw", [L("artisticdude", "battle/swing2.wav", rate=1.3, db=-6.0),
                        L("artisticdude", "battle/swing2.wav", rate=1.35, at=0.13, db=-4.0),
                        L("artisticdude", "battle/swing.wav", rate=1.1, peak_at=0.28),
                        L("rubberduck", "item_stone_02.ogg", db=-12.0)]
    + [L("artisticdude", "battle/swing2.wav", rate=1.8 + 0.1 * _k, at=0.36 + 0.1 * _k, db=-14.0 + 3.0 * _k) for _k in range(3)],
    "투석 던지기(2026-11-26 타이밍 맞춤): 덩굴 투석끈을 두 번 '휭휭' 돌리고 0.28초(= 임시 던지는 프레임 attack 5번째)에 '휙' 놓음 "
    "→ 0.36~0.6초 덩굴 감은 돌이 '휘리릭' 돌며 다가옴(FX 비행 300 ms) + 돌 달그락. attack 애니 시작에 재생, 300 ms 뒤 sfx_sling_hit",
    target=-22.0)
add("sfx_sling_hit", [L("rubberduck", "stones_04.ogg"), L("kenney_impact", "impactPunch_medium_000.ogg", db=-3.0),
                      L("rubberduck", "item_stone_01.ogg", at=0.03, db=-8.0)],
    "투석 맞음(신규): 돌이 '딱' 맞는 소리 + 둔탁한 타격 + 부스러기(칼 타격과 구분)", target=-20.0)
add("sfx_boss_roar", [L("rubberduck", "creature_roar_03.ogg", rate=0.85),
                      L("artisticdude", "NPC/giant/giant1.wav", rate=0.8, at=0.05, db=-4.0),
                      L("rubberduck", "creature_roar_02.ogg", rate=0.7, db=-6.0), boom(3, db=-6.0),
                      L("vehicle", "sword-thermos-scrape-02.wav", rate=0.6, maxdur=0.8, hpf=800.0, db=-14.0)],
    "보스 등장(신규, 녹슨 이빨): 낮춘 포효 두 겹 + 거인의 으르렁 + 저음 + 녹슨 톱니가 긁히는 소리, 긴 잔향",
    target=-15.0, verb=(1.2, 0.2))
add("sfx_boss_bite",
    [L("starninjas", SW.format(5), rate=0.7)],
    "보스 큰 공격(신규): 크게 벌리는 바람(최고점 0.2초) → 0.2초에 쇠 턱이 '철컥' 맞물림 + 무거운 판금 + 으르렁 + 저음 폭발 + 녹슨 냄비 울림",
    target=-15.0, align=0.2, bright=True, verb=(0.8, 0.16), drive=1.2,
    anchor_layers=[ring("impactMetal_heavy_001.ogg", rate=0.75, peak_at=0.0), ring("impactPlate_heavy_000.ogg", rate=0.8, db=-3.0, peak_at=0.0),
                   L("rubberduck", "creature_monster_03.ogg", db=-6.0, peak_at=0.05), boom(0, db=-2.0, peak_at=0.0),
                   L("kenney_rpg", "metalPot3.ogg", rate=0.7, db=-10.0, peak_at=0.05)])
add("sfx_card_get", [L("kenney_casino", "card-slide-4.ogg", at=0.15, maxdur=0.25, db=-8.0),
                     L("kenney_casino", "card-fan-1.ogg", peak_at=0.36),
                     L("jaggedstone", MAG.format("1_0"), key="raw", peak_at=0.45, db=-3.0)]
    + [L("rubberduck", "item_gem_03.ogg", db=-12.0, rate=_r, at=_t) for _t, _r in ((0.48, 1.0), (0.54, 1.26), (0.60, 1.5))],
    "새 카드 얻음(2026-11-26 FX 1-18 타이밍): 0.15초 카드가 올라오는 '스윽' → 0.36초 뒤집힘 → 0.45초 금빛 번쩍과 함께 마법음 + "
    "올라가는 반짝임 3번. fx_card_get 연출 시작(화면 어두워짐, 0 ms)에 재생", target=-19.0, verb=(0.9, 0.18))
add("sfx_rune", [L("artisticdude", "inventory/metal-ringing.wav", rev=True, tail=0.2, db=-12.0, hpf=1500.0),
                 L("jaggedstone", MAG.format(4), key="raw", rate=0.8, peak_at=0.2, db=-3.0),
                 L("rubberduck", "item_stone_02.ogg", at=0.18, db=-4.0),
                 ring("impactBell_heavy_003.ogg", rate=1.5, at=0.18, db=-10.0),
                 L("vehicle", "sword-thermos-scrape-01.wav", rate=1.3, at=0.24, maxdur=0.15, hpf=1500.0, db=-8.0)],
    "룬 각인 발동(2026-11-26 FX 1-18 타이밍): 룬 원이 도는 동안 차오르는 울림 → 0.18초 칼날에 '칭' 찍힘(정 + 종) → "
    "0.24~0.39초 새김 줄을 긋는 '스륵' + 낮게 울리는 마법 공명. fx_rune과 같은 순간(buff 애니 80 ms)에 재생, sfx_buff와 구분",
    target=-20.0, verb=(1.0, 0.2))

# ---------------------------------------------------------------- ch2 boss · deflect · ui (2026-11-27)
_WIND = ((0.10, 0.85), (0.30, 0.90), (0.47, 0.96), (0.61, 1.02), (0.73, 1.08))
add("sfx_boss_wind",
    [L("rubberduck", "lock_01.ogg", rate=_r * 1.15, peak_at=_t, maxdur=0.1, db=-4.0, lpf=6000.0) for _t, _r in _WIND]
    + [L("rubberduck", "lock_03.ogg", rate=_r, peak_at=_t + 0.06, maxdur=0.14, lpf=6000.0) for _t, _r in _WIND]
    + [L("kenney_rpg", "creak3.ogg", rate=0.8, at=0.05, db=-8.0), L("kenney_rpg", "creak1.ogg", rate=0.9, at=0.38, db=-10.0, maxdur=0.5),
       L("vehicle", "sword-thermos-scrape-02.wav", rate=0.7, at=0.08, maxdur=0.75, hpf=900.0, db=-16.0),
       L("kenney_rpg", "metalPot3.ogg", rate=0.6, peak_at=0.86, maxdur=0.5, db=-10.0)],
    "보스 턱 톱니 감기(신규): '끼-릭' 톱니 걸림 5번이 점점 빨라지고 높아짐 + 녹슨 축 삐걱 + 쇠 긁힘, 끝에 무거운 쇠가 '덜컥' 걸림. "
    "다음 턴 큰 물기 예고 때 1번 재생(약 1초)", target=-20.0, verb=(0.5, 0.12))
add("sfx_boss_down",
    [ring("impactMetal_heavy_001.ogg", rate=0.7), boom(2, db=-1.0, rate=0.85),
     L("rubberduck", "creature_die_01.ogg", rate=0.85, db=-5.0),
     ring("impactPlate_heavy_000.ogg", rate=0.6, at=0.14, db=-2.0),
     L("vehicle", "sword-thermos-scrape-02.wav", rate=0.5, at=0.2, maxdur=1.1, hpf=600.0, db=-12.0),
     L("rubberduck", "metal_01.ogg", rate=0.8, at=0.32, db=-8.0),
     ring("impactPlate_heavy_002.ogg", rate=0.7, at=0.55, db=-3.0), boom(3, db=-6.0, rate=0.8, at=0.55),
     L("rubberduck", "metal_02.ogg", rate=0.75, at=0.78, db=-12.0),
     L("kenney_rpg", "metalPot3.ogg", rate=0.6, at=0.95, db=-12.0),
     L("rubberduck", "lock_03.ogg", rate=0.7, at=1.2, db=-14.0)],
    "보스 쓰러짐(신규): 무거운 쇠 몸통이 '쿠웅' 무너짐 + 마지막 신음 → 0.55초 바닥에 한 번 더 '쾅' → 부품이 굴러 떨어지며 "
    "'달그락', 톱니가 '끼릭' 멈춤. 긴 잔향 꼬리(월드 슬로 동안 이어짐, 약 3초)", target=-15.0, verb=(2.0, 0.28), drive=1.1, fade_out=0.8)
add("sfx_deflect",
    [L("starninjas", CL.format(2), key="starninjas_clash", rate=1.15, maxdur=0.45), ring("impactGlass_light_002.ogg", db=-8.0),
     L("rubberduck", "stones_04.ogg", db=-10.0), sparkle(1, db=-14.0, rate=1.2, maxdur=0.35)],
    "투석 쳐냄(신규): 칼날이 돌을 '쨍' 하고 짧고 맑게 튕겨냄 + 돌 부딪힘. 경합 성공보다 짧고 가벼움(약 0.5초)",
    target=-18.0, bright=True, verb=(0.5, 0.12), fade_out=0.12)
add("sfx_slow_in",
    [L("starninjas", SW.format(5), rate=0.55, rev=True, tail=0.3, lpf=4000.0), boom(2, rate=0.7, rev=True, tail=0.3, db=-6.0),
     L("artisticdude", "inventory/metal-ringing.wav", ramp=(0.6, 0.35), at=0.26, maxdur=0.5, lpf=3000.0, db=-10.0),
     boom(1, rate=0.6, at=0.26, db=-8.0)],
    "슬로 진입(신규): 숨을 들이쉬듯 0.3초 '스으읍' 차오름 → 시간이 늘어지듯 낮게 내려가는 '우웅'. 돌이 날아드는 순간(슬로 시작)에 재생, 약 0.8초",
    target=-20.0, fade_out=0.25)
add("sfx_key_miss",
    [ring("impactSoft_medium_000.ogg"), L("kenney_interface", "error_004.ogg", db=-4.0),
     L("starninjas", CL.format(4), key="starninjas_clash", rate=0.7, maxdur=0.25, lpf=1500.0, db=-8.0)],
    "경합 키 틀림(신규): 둔하게 막히는 '퉁' + 짧은 실패음 + 먹먹한 칼 소리(약 0.3초). 경합 실패(긁힘)보다 짧고 작음",
    target=-21.0, fade_out=0.08)
add("sfx_stamp",
    [ring("impactWood_medium_001.ogg"), ring("impactSoft_medium_000.ogg", db=-6.0), L("kenney_rpg", "bookPlace1.ogg", db=-6.0),
     L("kenney_rpg", "metalLatch.ogg", rate=0.7, at=0.2, db=-20.0, lpf=4000.0)],
    "'접수' 도장(신규): 책상 위 의뢰서에 도장 '쿵' + 종이 눌림 + 도장 손잡이 '딸깍'", target=-20.0)
add("sfx_ui_equip",
    [L("kenney_rpg", "metalClick.ogg", peak_at=0.08, lpf=4000.0), L("vehicle", "belt-buckle-04.wav", at=0.0, db=-10.0, maxdur=0.25, lpf=3500.0),
     L("kenney_rpg", "handleSmallLeather.ogg", db=-4.0)],
    "장비 착용(신규): 버클·쇠고리 '찰칵' + 가죽 끈 소리", target=-24.0)
add("sfx_ui_error",
    [L("kenney_interface", "error_006.ogg", maxdur=0.25), L("kenney_interface", "error_001.ogg", db=-8.0)],
    "할 수 없는 행동(신규): 낮은 '붑' 거절음 2겹(약 0.25초)", target=-24.0, fade_out=0.06)
add("sfx_ui_tab",
    [L("kenney_ui", "switch7.ogg", lpf=5000.0), L("kenney_rpg", "bookFlip1.ogg", peak_at=0.02, maxdur=0.15, db=-14.0, lpf=5000.0)],
    "탭 넘기기(신규): 가벼운 스위치 '탁' + 아주 작은 종이 넘김(가방·장비·덱 탭)", target=-27.0)

# ---------------------------------------------------------------- ch3 「붉은 나무 아래」 (2026-11-28) — 검수용(stage="ch3" → build/ch3/SFX)
# "synth" layers = ch3_synth.py (stone grinding, spreading cracks, ash dust, leaves, door breath, rune glow)
R3 = "rubberduck"
add("sfx_statue_crack",
    [L("synth", "ch3/crack_spread.wav"), L("synth", "ch3/crack_small.wav", at=0.2, db=-6.0), L("synth", "ch3/crack_small.wav", at=0.38, db=-4.0),
     L(R3, "stones_02.ogg", rate=0.7, at=0.1, db=-8.0), L(R3, "stones_01.ogg", rate=1.2, at=0.3, db=-10.0),
     L("artisticdude", "inventory/metal-ringing.wav", rev=True, tail=0.45, hpf=1200.0, db=-14.0),
     L("kenney_impact", "impactMining_004.ogg", rev=True, tail=0.45, rate=0.8, db=-8.0)],
    "석상 금 번짐(3장): 칼끝이 닿은 자리에서 '빠지직' 금이 점점 빨라지며 온몸으로 번짐 + 낮게 차오르는 울림 + 새어 나오는 빛의 '이잉'. "
    "0.5초 동안 커지다 끝 → 바로 sfx_statue_burst(석상 burst 시작에 재생, 7번째 프레임 = +500 ms에 터짐)",
    target=-19.0, verb=(0.4, 0.1), fade_out=0.05, stage="ch3")
add("sfx_statue_slam",
    [boom(0), L("kenney_impact", "impactMining_003.ogg", rate=0.8, db=-3.0), L("kenney_impact", P.format(1), rate=0.7, db=-4.0),
     ring("impactPlate_heavy_000.ogg", rate=0.55, db=-5.0), L(R3, "stones_04.ogg", rate=0.7, db=-3.0),
     L("kenney_impact", "footstep_concrete_000.ogg", rate=0.6, db=-2.0), L("synth", "ch3/dust_small.wav", at=0.02, db=-8.0)]
    + [L(R3, f"item_stone_0{_k + 1}.ogg", rate=_r, at=_t, db=_d) for _k, (_t, _r, _d) in
       enumerate(((0.12, 0.9, -12.0), (0.2, 1.1, -14.0), (0.31, 0.8, -15.0)))],
    "석상 내려찍기(3장): 큰 돌칼이 바닥을 '쿠웅' 찍음(저음 폭발 + 돌바닥 깨짐 + 칼날 쇳소리) + 먼지 + 돌 부스러기 튐. 파일 시작 = 맞는 순간",
    target=-14.5, verb=(1.2, 0.2), drive=1.2, stage="ch3")
add("sfx_statue_burst",
    [boom(0), boom(2, rate=0.7, db=-2.0), boom(3, rate=0.6, at=0.03, db=-4.0), L("kenney_impact", "impactMining_001.ogg", rate=0.5, db=-4.0),
     L(R3, "stones_03.ogg", rate=0.8, db=-3.0), L(R3, "stones_02.ogg", rate=0.9, at=0.05, db=-6.0),
     L("synth", "ch3/dust_burst.wav", db=-2.0), L("synth", "ch3/leaves_burst.wav", at=0.02, db=-8.0)]
    + [L(R3, f"item_stone_0{1 + _k % 4}.ogg", rate=_r, at=_t, db=_d) for _k, (_t, _r, _d) in
       enumerate(((0.16, 0.9, -10.0), (0.27, 1.1, -12.0), (0.36, 0.8, -13.0), (0.5, 1.2, -15.0), (0.68, 1.0, -17.0), (0.9, 0.9, -19.0)))]
    + [L(R3, "item_gem_03.ogg", db=-16.0, rate=_r, at=_t) for _t, _r in ((0.30, 1.0), (0.38, 1.26), (0.46, 1.5))],
    "석상 터짐(3장, 가장 큰 한 방): 돌이 '펑' 하고 터짐(깊은 저음 폭발 여러 겹 + 돌 깨짐) + 잿빛 가루 '화악' + 붉은 잎 바스락 + 돌 조각이 "
    "흩어져 떨어짐 → 0.3초부터 금빛 알갱이 '띵띵띵'(보상 카드가 떠오름), 긴 잔향(월드 슬로 동안). 파일 시작 = 깨지는 순간",
    target=-13.0, verb=(2.2, 0.3), drive=1.3, fade_out=0.8, stage="ch3")
add("sfx_statue_grind",
    [L("synth", "ch3/grind_wake.wav"), L(R3, "stones_03.ogg", rate=0.5, at=0.3, db=-8.0),
     L("kenney_rpg", "creak2.ogg", rate=0.5, at=0.2, lpf=1500.0, db=-10.0),
     L(R3, "item_stone_04.ogg", rate=0.8, at=0.6, db=-16.0), L(R3, "item_stone_03.ogg", rate=0.8, at=0.95, db=-16.0),
     L("kenney_impact", "impactMining_004.ogg", rate=0.8, at=1.3, db=-6.0)],
    "석상 깨어남(3장): 돌 관절이 '그그극' 갈리며 고개를 듦 + 낮은 돌 신음 + 부스러기가 떨어짐 → 1.3초 자세를 잡으며 '쿵'(약 2초)",
    target=-18.0, verb=(1.0, 0.18), fade_out=0.3, stage="ch3")
add("sfx_statue_bounce",
    [L(R3, "stones_04.ogg"), L("kenney_impact", "footstep_concrete_000.ogg", rate=0.8, db=-2.0),
     L("kenney_impact", "impactPunch_medium_001.ogg", db=-6.0),
     L("starninjas", CL.format(4), key="starninjas_clash", rate=0.85, maxdur=0.3, lpf=2500.0, db=-6.0),
     L("synth", "ch3/crack_small.wav", at=0.01, db=-10.0), L(R3, "item_stone_04.ogg", at=0.06, db=-14.0)],
    "공격이 돌에 튕김(3장, 자주 남): 칼이 돌에 '퉁' 막히는 둔탁한 소리 + 먹먹한 칼 소리 + 돌 부스러기. 반짝임 없음(적 타격과 구분, 약 0.4초)",
    target=-20.0, verb=(0.4, 0.1), fade_out=0.1, stage="ch3")
add("sfx_trial_pass",
    [L("synth", "ch3/crack_small.wav", db=-4.0), L(R3, "stones_01.ogg", rate=1.3, db=-10.0),
     ring("impactBell_heavy_000.ogg", rate=1.5, at=0.03, db=-2.0), ring("impactBell_heavy_003.ogg", rate=2.0, at=0.03, db=-8.0),
     L("jaggedstone", MAG.format(2), key="raw", at=0.05, db=-6.0)]
    + [L(R3, "item_gem_03.ogg", db=-12.0, rate=_r, at=_t) for _t, _r in ((0.12, 1.0), (0.2, 1.26), (0.28, 1.5))],
    "시험 한 칸 넘김(3장): 석상에 금이 '빡' 가고 맑은 종이 '댕—' 길게 울림 + 마법음 + 올라가는 금빛 반짝임 3번(약 1.8초)",
    target=-16.0, bright=True, verb=(1.6, 0.24), stage="ch3")
add("sfx_door_insert",
    [L("kenney_casino", "card-slide-5.ogg"), L("kenney_impact", "impactWood_medium_000.ogg", rate=0.8, at=0.32, db=-6.0),
     L(R3, "item_stone_02.ogg", rate=0.8, at=0.32, db=-6.0), L("synth", "ch3/rune_glow.wav", at=0.3, hpf=500.0, db=-12.0)],
    "돌문 홈에 카드를 끼움(3장): 패가 홈으로 '스르륵' 미끄러져 들어가고 0.32초 '똑' 자리 잡음 + 홈이 낮게 '웅' 받아들임(약 1.5초)",
    target=-21.0, verb=(0.8, 0.16), fade_out=0.3, stage="ch3")
add("sfx_door_roll",
    [L("synth", "ch3/door_breath.wav"), boom(4, rate=0.6, at=0.05, db=-6.0), L("synth", "ch3/grind_roll.wav", at=0.8),
     L(R3, "stones_03.ogg", rate=0.6, at=1.0, db=-10.0), L(R3, "stones_02.ogg", rate=0.5, at=2.0, db=-12.0),
     L("synth", "ch3/dust_small.wav", at=0.9, db=-14.0),
     L("kenney_impact", "impactMining_002.ogg", rate=0.6, at=3.3, db=-3.0),
     L("kenney_impact", "footstep_concrete_000.ogg", rate=0.5, at=3.3, db=-6.0)],
    "둥근 돌문이 굴러 열림(3장): 돌문이 숨 쉬듯 한 번 '우웅' 떨리고(0~0.9초) → 0.8초부터 무겁게 '그르르릉' 굴러감 + 틈의 가루 → "
    "3.3초 다 열려 '쿵'(약 4.5초)", target=-17.0, verb=(1.6, 0.25), fade_out=0.6, stage="ch3")
add("sfx_rune_glow",
    [L("synth", "ch3/rune_glow.wav"), L("jaggedstone", MAG.format("6_0"), key="raw", rev=True, tail=0.5, db=-8.0),
     L("jaggedstone", MAG.format(3), key="raw", at=0.45, db=-12.0), L(R3, "item_gem_01.ogg", rate=0.8, db=-12.0)],
    "뿌리 문양·각인이 푸르게 켜짐(3장): 작은 '팅'과 함께 부드러운 화음이 '우우웅' 차오르고 작은 반짝임이 떠오름(약 1.5초). "
    "sfx_rune(칼에 찍는 '칭')과 구분", target=-21.0, verb=(1.4, 0.25), fade_out=0.3, stage="ch3")
add("sfx_mural_read",
    [L(R3, "item_gem_04.ogg", rate=0.75, lpf=4000.0), L(R3, "item_gem_02.ogg", rate=0.9, at=0.1, db=-8.0, lpf=4000.0),
     L("jaggedstone", MAG.format(5), key="raw", lpf=6000.0, db=-14.0), L(R3, "book_01.ogg", db=-14.0)],
    "벽화 읽기(3장): 손끝이 벽을 스치는 아주 작은 소리 + 부드러운 '띠링' 반짝임(약 1초)", target=-24.0, verb=(1.2, 0.22), stage="ch3")
add("sfx_chain_hook",
    [L("artisticdude", "battle/swing.wav", rate=1.3, db=-8.0), L(R3, "chain_02.ogg", peak_at=0.06, db=-4.0),
     L("kenney_rpg", "metalLatch.ogg", rate=0.8, peak_at=0.16), L("kenney_rpg", "metalClick.ogg", rate=0.7, peak_at=0.17, db=-6.0),
     L(R3, "chain_01.ogg", rate=0.8, at=0.22, db=-2.0), L(R3, "chain_03.ogg", rate=0.7, at=0.3, maxdur=0.5, db=-6.0),
     L("vehicle", "sword-thermos-scrape-01.wav", rate=0.6, at=0.25, maxdur=0.35, hpf=800.0, db=-12.0)],
    "사슬 걸기(3장 새 카드): '휙' 던진 사슬이 0.16초에 '철컥' 걸리고 → 0.22초부터 '촤르륵' 팽팽하게 당겨짐(약 0.9초). sfx_chain_throw와 구분",
    target=-19.5, bright=True, verb=(0.4, 0.1), drive=1.1, stage="ch3")
add("sfx_deft_parry",
    [L("starninjas", CL.format(5), key="starninjas_clash", rate=1.25, maxdur=0.4, db=-4.0), shing(db=-8.0, at=0.02),
     sparkle(2, db=-16.0, rate=1.3, maxdur=0.3), L("artisticdude", "battle/swing2.wav", rate=1.6, at=0.04, db=-14.0)],
    "흘려받기(3장 새 카드): 칼끝으로 가볍게 '챙' 받아 '스르릉' 흘려보냄 + 스치는 바람 + 작은 반짝임. sfx_parry보다 가볍고 짧음(약 0.6초)",
    target=-18.0, bright=True, verb=(0.6, 0.14), stage="ch3")

# ---------------------------------------------------------------- new cards (2026-11-30, Docs/CARD_TREES.md) — 사용자 "다 넣어" → Assets (메인이 넣음)
# made for pitch 1.0 / volume 1.0 in game (BattleDirector's SfxOr pitch/volume were tuned for the fallback sounds)
VS = "vehicle"
_SPIN = [(0.0, "a", 1.0, 0.0), (0.05, "b", 1.04, -2.0), (0.1, "c", 0.97, -3.0), (0.15, "a", 1.08, -5.0)]
add("sfx_flash_charge",
    [L(VS, "seax-sheathe-01.wav", rate=0.8, maxdur=0.3, db=-2.0), L(VS, "knife-sheathe-01.wav", rate=0.6, maxdur=0.3, lpf=3000.0, db=-6.0),
     L("starninjas", SW.format(5), rate=0.6, rev=True, tail=0.25, lpf=2500.0, db=-10.0),
     L("kenney_rpg", "metalClick.ogg", rate=1.2, peak_at=0.24, db=-10.0)],
    "일섬 발도 자세(새 카드): 칼집 속 칼날이 낮게 '스릉' 자리 잡고 숨을 들이쉬듯 차오름 → 0.24초 엄지로 칼을 미는 작은 '칙'(약 0.35초)",
    target=-22.0, fade_out=0.06)
add("sfx_flash_cut",
    [L("synth", "cards/slice_air.wav"), L("starninjas", SW.format(6), rate=1.3, maxdur=0.15), L("starninjas", SW.format(8), rate=1.5, maxdur=0.12, db=-6.0)],
    "일섬 꿰뚫기(새 카드): 눈에 안 보이게 '슥' 공기만 찢고 지나감. 아주 짧게(0.15초, 잔향 없음) — 뒤의 0.28초 정적이 살도록",
    target=-19.0, bright=True, fade_out=0.05)
add("sfx_flash_cut_hit",
    [L("starninjas", CL.format(3), key="starninjas_clash"), L("starninjas", CL.format(6), key="starninjas_clash", rate=1.1, at=0.035, db=-2.0),
     sparkle(1, db=-6.0), ring("impactBell_heavy_001.ogg", rate=2.0, db=-8.0), L("kenney_impact", P.format(0), db=-4.0),
     boom(1, db=-6.0), shing(db=-8.0, at=0.01)],
    "일섬 늦게 터지는 베임(새 카드): 정적 뒤 X자로 '챙-챙!' 두 번(35 ms 간격) + 높은 종 울림 + 묵직한 타격 + 긴 강철 반짝임·잔향. 파일 시작 = 터지는 순간",
    target=-14.0, bright=True, verb=(1.6, 0.25), drive=1.2)
add("sfx_jump",
    [L(VS, "boots-leather-jump-01.wav"), L("kenney_rpg", "cloth3.ogg", rate=1.2, db=-2.0),
     L("artisticdude", "battle/swing2.wav", rate=0.9, at=0.02, db=-6.0), L("kenney_rpg", "cloth2.ogg", at=0.12, db=-6.0)],
    "내려찍기 뛰어오름(새 카드): 땅을 박차는 부츠 + 짧은 바람 + 코트 자락 '펄럭' 두 번(약 0.5초)", target=-22.0)
add("sfx_crush",
    [boom(0), L("kenney_impact", "impactMining_003.ogg", db=-2.0), L("kenney_impact", P.format(2), db=-3.0),
     L("starninjas", CL.format(4), key="starninjas_clash", lpf=4000.0, maxdur=0.3, db=-8.0),
     L("synth", "ch3/crack_small.wav", db=-4.0), L(R3, "stones_04.ogg", db=-3.0), L(R3, "stones_02.ogg", rate=0.8, at=0.05, db=-6.0),
     L("synth", "ch3/dust_small.wav", at=0.02, db=-10.0)]
    + [L(R3, f"item_stone_0{_k + 1}.ogg", rate=_r, at=_t, db=_d) for _k, (_t, _r, _d) in enumerate(((0.1, 1.0, -12.0), (0.19, 1.2, -14.0), (0.3, 0.9, -16.0)))],
    "내려찍기 착지(새 카드): 칼과 함께 '쿠웅' 내리꽂힘 + 땅이 '쩌적' 갈라짐 + 먼지·돌 부스러기. 파일 시작 = 착지",
    target=-14.0, verb=(1.0, 0.18), drive=1.2)
add("sfx_mana_charge",
    [L("synth", "cards/mana_hum.wav"), L("jaggedstone", MAG.format("1_0"), key="raw", rev=True, tail=0.6, rate=0.9, db=-6.0),
     L("artisticdude", "inventory/metal-ringing.wav", rev=True, tail=0.45, hpf=1500.0, at=0.15, db=-14.0)],
    "마력 폭발 모으기(새 카드): 칼끝 구슬에 낮은 '웅'이 모여 점점 높아지고 빨리 맥동함(0.6초에 가장 큼, 바로 다음 방출)",
    target=-20.0, fade_out=0.02)
add("sfx_mana_release",
    [L(R3, "spell_fire_06.ogg", rate=1.2, maxdur=0.3, lpf=6000.0), L("starninjas", SW.format(4), rate=0.8, db=-6.0, maxdur=0.35),
     L("jaggedstone", MAG.format(5), key="raw", rate=1.3, maxdur=0.3, db=-10.0)],
    "마력 폭발 방출(새 카드): 찌르듯 구슬을 날리는 '슈욱'(최고점 약 0.1초, 0.3초에 사라짐 → 0.2초 뒤 폭발)",
    target=-20.0, fade_out=0.08)
add("sfx_mana_blast",
    [boom(0), boom(2, rate=0.8, db=-2.0), L("kenney_impact", P.format(0), db=-3.0), L(R3, "spell_fire_01.ogg", peak_at=0.02, db=-4.0),
     ring("impactGlass_heavy_000.ogg", db=-4.0), ring("impactGlass_medium_000.ogg", rate=1.3, db=-6.0),
     L("synth", "cards/glass_sparkle.wav", at=0.02, db=-4.0), L("jaggedstone", MAG.format("7_0"), key="raw", peak_at=0.05, db=-6.0),
     sparkle(1, db=-8.0)],
    "마력 폭발(새 카드): 깊은 '쿠과앙' 마력 폭발 + 깨지는 유리 같은 반짝임이 쏟아짐 + 마법 꼬리, 긴 잔향. 파일 시작 = 폭발",
    target=-13.5, bright=True, verb=(1.8, 0.26), drive=1.3)
add("sfx_fizzle",
    [L("synth", "cards/fizzle.wav"), L(R3, "spell_fire_07.ogg", rate=1.5, maxdur=0.2, db=-12.0)],
    "불발(③이 아닐 때): 모인 구슬이 '피슉' 내려가며 꺼짐 + 작게 지직(약 0.4초)", target=-24.0)
add("sfx_star_charge",
    [L("synth", "cards/star_gather.wav"), L("jaggedstone", MAG.format("7_0"), key="raw", rev=True, tail=0.56, db=-8.0),
     ring("impactBell_heavy_000.ogg", rate=2.0, rev=True, tail=0.5, at=0.06, db=-12.0)]
    + [L(R3, "item_gem_03.ogg", db=-15.0 + 2.0 * _k, rate=_r, at=_t) for _k, (_t, _r) in
       enumerate(((0.12, 1.0), (0.24, 1.12), (0.34, 1.26), (0.42, 1.41), (0.5, 1.5)))],
    "별 가르기 모으기(새 카드): 위에서 별빛이 '반짝반짝' 모여들며 점점 촘촘하고 높아짐(0.56초에 가장 큼)", target=-20.0)
add("sfx_star_cleave",
    [L("starninjas", SW.format(5), rate=0.55, peak_at=0.08), L("starninjas", SW.format(1), rate=0.7, peak_at=0.09, db=-4.0),
     L("artisticdude", "battle/swing.wav", rate=0.6, db=-6.0),
     boom(0, at=0.11, db=-2.0), boom(3, rate=0.7, at=0.11, db=-4.0), L("jaggedstone", MAG.format(4), key="raw", at=0.1, db=-6.0),
     sparkle(1, db=-6.0, at=0.11), ring("impactBell_heavy_000.ogg", at=0.11, db=-8.0)]
    + [L(R3, "item_gem_03.ogg", db=-14.0, rate=_r, at=_t) for _t, _r in ((0.2, 1.0), (0.27, 1.26), (0.34, 1.5))],
    "별 가르기(새 카드 비기): 하늘에서 큰 검기가 깊게 '슈와악' 내리그어지고(최고점 0.08초) 0.11초에 떨어져 '쿠웅' + 종 + 반짝임, 긴 잔향",
    target=-13.0, bright=True, verb=(2.0, 0.28), drive=1.2)
add("sfx_chain_whirl",
    [L(R3, "chain_03.ogg", maxdur=0.3), L("synth", "cards/whirl_air.wav", db=-2.0), L(R3, "chain_01.ogg", rate=1.2, at=0.1, maxdur=0.2, db=-6.0),
     L("artisticdude", "battle/swing3.wav", rate=1.2, db=-8.0), L("artisticdude", "battle/swing3.wav", rate=1.3, at=0.1, db=-8.0)],
    "사슬 난무 휘돌리기(새 카드): 사슬을 몸 둘레로 '촤르릉' 휘돌리는 회전 바람 두 바퀴(약 0.3초) → 뒤이어 기존 sfx_slash 8번",
    target=-20.0, bright=True, fade_out=0.06)
add("sfx_shuriken",
    [L("kenney_rpg", "drawKnife1.ogg", rate=1.4, db=-12.0)]
    + [L("synth", f"cards/spin_{_v}.wav", rate=_r, at=_t, db=_d) for _t, _v, _r, _d in _SPIN],
    "표창(새 카드): 여러 개가 '휙휙휙' 돌며 날아감(0~0.4초, 도는 휘파람이 멀어지며 낮아짐). 맞는 소리는 기존 sfx_hit_enemy",
    target=-21.0, fade_out=0.05)
add("sfx_smoke_throw",
    [L("artisticdude", "battle/swing2.wav", rate=1.4, maxdur=0.25), L("kenney_rpg", "cloth4.ogg", rate=1.2, db=-10.0)],
    "연막탄 던지기(새 카드): 짧은 '휙' + 소매 스침(약 0.25초)", target=-23.0, fade_out=0.06)
add("sfx_smoke",
    [ring("impactSoft_heavy_000.ogg"), boom(4, rate=1.2, db=-8.0), L("synth", "cards/hiss.wav", at=0.02, db=-2.0),
     L("synth", "ch3/dust_small.wav", db=-8.0), ring("impactGlass_light_000.ogg", rate=1.2, db=-10.0)],
    "연막(새 카드): 구슬이 '퍽' 깨지고 연기가 '쉬이익' 퍼짐(약 1.1초)", target=-20.0, fade_out=0.2)
add("sfx_caltrops",
    [L("kenney_rpg", "cloth4.ogg", db=-12.0), L(R3, "item_coins_01.ogg", rate=0.8, at=0.03, db=-4.0),
     L(R3, "item_coins_03.ogg", rate=0.75, at=0.1, db=-6.0), L(R3, "metal_03.ogg", rate=1.1, at=0.05, db=-8.0)]
    + [ring("impactMetal_light_001.ogg", rate=_r, at=_t, db=_d) for _t, _r, _d in ((0.08, 1.3, -8.0), (0.14, 1.5, -10.0), (0.21, 1.2, -12.0), (0.27, 1.6, -14.0))],
    "마름쇠(새 카드): 주머니에서 쇠붙이를 '짤랑' 뿌리고 하나씩 '틱 틱' 떨어짐(약 0.6초)", target=-21.0)
add("sfx_crit",
    [ring("impactBell_heavy_004.ogg", rate=2.5, db=-4.0), L(VS, "sword-knife-clash-05.wav", hpf=3000.0, maxdur=0.35, db=-4.0),
     L("kenney_rpg", "metalClick.ogg", rate=1.5, peak_at=0.0, db=-8.0), L(R3, "item_gem_02.ogg", rate=1.5, db=-8.0),
     L("jaggedstone", MAG.format("7_0"), key="raw", peak_at=0.02, maxdur=0.35, db=-10.0)],
    "치명타(공통): 타격 소리 위에 겹치는 날카롭고 높은 '칭!' + 반짝 꼬리(약 0.4초). 사슬 난무 8연타에도 뭉개지지 않게 짧게",
    target=-19.0, bright=True, verb=(0.4, 0.1), fade_out=0.1)
add("sfx_whiff",
    [L("artisticdude", "battle/swing.wav", rate=0.85, lpf=3000.0), L("artisticdude", "battle/swing2.wav", rate=0.7, at=0.03, lpf=3000.0, db=-6.0),
     L("synth", "cards/hiss.wav", maxdur=0.3, lpf=4000.0, db=-14.0)],
    "빗나감(연막, 공통): 연기 속을 가르는 먹먹한 헛손질 바람 '훅'(약 0.4초)", target=-22.0, fade_out=0.08)

LOOPS = {
    "bgm_forest_battle": {"src": "heartfelt", "path": C.RAW / "oga_heartfelt_battle_loop.ogg", "target": -18.0,
                          "fold_ms": 8.0, "desc": "Heartfelt Battle(루프용, 현악·피아노·호른 판타지 전투곡) 153.6초. "
                                                  "파일 시작의 짧은 페이드인 때문에 생긴 이음새 '틱'을 8 ms 겹침으로 없앰"},
    "amb_forest": {"src": "tinyworlds", "path": C.RAW / "oga_tinyworlds_forest_ambience.mp3", "target": -24.0,
                   "fold_ms": 0.0, "desc": "TinyWorlds Forest Ambience(루프용 숲 녹음) 44.7초. 48 kHz → 44.1 kHz는 주기 신호 "
                                           "FFT 리샘플(이음새 보존)"},
    # chapter 1 field music: original compositions (make_field_bgm.py), not CC0 downloads
    "bgm_village": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_village.wav", "target": -19.0, "fold_ms": 0.0,
                    "desc": "모른힐의 아침(신규, 원곡): F장조 3/4 왈츠, 105 BPM, 40마디 68.57초. 류트·플루트·피들·글로켄슈필, "
                            "브리지에 길드 시계 '똑딱'. 전투곡보다 1 dB 작게(−19 LUFS)"},
    "bgm_forest_field": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_forest_field.wav", "target": -19.0,
                         "fold_ms": 0.0,
                         "desc": "안개 숲(신규, 원곡): E 도리안, 84 BPM, 32마디 91.43초. 하프 아르페지오·현악 패드·벨·멀리서 "
                                 "메아리치는 오카리나·심장박동 같은 프레임 드럼·먼 시계 틱. 잔잔하고 조금 신비롭게(−19 LUFS)"},
    "bgm_home": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_home.wav", "target": -20.0, "fold_ms": 0.0,
                 "desc": "리에트의 집(신규, 원곡): D장조 70 BPM, 32마디 109.71초. 하프 분산화음·오르골 테마·오카리나·"
                         "부드러운 현악 패드, 벽시계 '똑딱'. 북 없이 조용하고 아늑하게(−20 LUFS)"},
    "bgm_title": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_title.wav", "target": -18.0, "fold_ms": 0.0,
                  "desc": "타이틀(신규, 원곡): D단조 80 BPM, 24마디 72.0초. 하프 분산화음과 태엽 틱으로 열고, 호른이 테마를 "
                          "부르고 플루트가 답한 뒤 현악·피들·팀파니로 부풀었다가 다시 태엽 틱으로 돌아옴(−18 LUFS)"},
    "bgm_ruin_field": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_ruin_field.wav", "target": -19.0,
                       "fold_ms": 0.0, "lead_ms": 30.0,
                       "desc": "옛 회랑(신규, 원곡, 2장): D단조 + 프리지안 E♭, 90 BPM, 32마디 85.33초. 태엽 탈진기 틱과 2마디마다 "
                               "낡은 톱니 '덜컹'(D음)이 박자가 되고, 살짝 어긋난 오르골 벨·멀리서 오카리나·낮은 드론(−19 LUFS)"},
    "bgm_boss": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_boss.wav", "target": -17.0, "fold_ms": 0.0,
                 "desc": "보스 녹슨 이빨(신규, 원곡, 2장): C단조 140 BPM, 32마디 54.86초. 현악 말발굽 리듬·타이코·스네어, 호른 "
                         "테마 → 피들 리드 + 호른 찌르기 → 프리지안 D♭ 브레이크다운(녹슨 톱니 쇳소리·팀파니 롤·라이저) → 테마 머리 "
                         "복귀. 일반 전투곡보다 1 dB 크게(−17 LUFS)"},
    "bgm_dream": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_dream.wav", "target": -21.0, "fold_ms": 0.0,
                  "desc": "꿈(신규, 원곡): 박자 없는 48초 루프. 낮은 A 드론에 맥놀이·삼전음, 단2도로 비벼지는 화음이 숨 쉬듯 "
                          "부풀고, 6초마다 숨소리, 아무것도 없는 데서 거꾸로 차오르는 종(A·E♭), 희미하고 느린 심장 소리(−21 LUFS)"},
    # chapter 3 「붉은 나무 아래」 (make_ch3.py, original) — 검수용: stage="ch3" → build/ch3/BGM (사용자가 고르면 Assets)
    "bgm_red_tree": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_red_tree.wav", "target": -19.0, "fold_ms": 0.0, "stage": "ch3",
                     "desc": "붉은 나무 아래(3장 필드, 원곡): A 에올리안 3/4, 84 BPM, 40마디 85.71초. 핑거피킹 기타·쓸쓸한 오카리나 테마·"
                             "낮고 따뜻한 피들 대선율, C절에 떨어지는 붉은 잎 벨 3음과 1장 꿈의 거꾸로 차오르는 종(기시감) 한 번(−19 LUFS)"},
    "bgm_ruin_inner": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_ruin_inner.wav", "target": -20.0, "fold_ms": 0.0, "stage": "ch3",
                       "desc": "유적 안(3장 뿌리 계단·벽화의 방, 원곡): D 도리안, D 지속음 위에서 화음만 바뀌는 60 BPM 24마디 96.0초. "
                               "낮은 드론·물방울 같은 하프·푸른 각인 불빛 같은 높은 종(긴 메아리)·먼 오카리나. 조용하고 신비롭게(−20 LUFS)"},
    "bgm_statue": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_statue.wav", "target": -17.0, "fold_ms": 0.0, "stage": "ch3",
                   "desc": "문지기 석상전(3장 보스, 원곡): E 프리지안/단조, 98 BPM 32마디 78.37초. 3+3+2 '돌의 행진' 타이코·낮은 현악 "
                           "8분 반복·낮은 호른 합창 테마·큰 종 울림·합창 패드·피들 긴 음·프리지안 F 브레이크다운. 녹슨 이빨보다 느리고 "
                           "무겁고 장중하게(−17 LUFS)"},
    "bgm_altar": {"src": "synth", "path": HERE / "build" / "masters" / "bgm_altar.wav", "target": -20.0, "fold_ms": 0.0, "stage": "ch3",
                  "desc": "빈 제단·3장 끝(원곡): D장조 63 BPM 24마디 91.43초. 하프·부드러운 피아노, B절에 리에트 집의 오르골 테마를 "
                          "느리고 슬픈 화음으로, C절 독주 피들. 북 없이 고요하게(−20 LUFS)"},
    "amb_ruin": {"src": "synth", "path": HERE / "build" / "masters" / "amb_ruin.wav", "target": -24.0, "fold_ms": 0.0, "stage": "ch3",
                 "desc": "유적 안 앰비언스(3장, 합성): 60초. 돌 틈 바람과 틈 휘파람, 두세 군데 물방울(긴 동굴 잔향), 먼 돌 부스러기, "
                         "아주 낮은 각인 웅웅거림. 새소리 없음(−24 LUFS)"},
    "amb_red_tree": {"src": "synth", "path": HERE / "build" / "masters" / "amb_red_tree.wav", "target": -24.0, "fold_ms": 0.0, "stage": "ch3",
                     "desc": "붉은 나무 앰비언스(3장, 합성): 60초. 잎 바스락과 부드러운 바람(돌풍 때 바스락이 짙어짐), 큰 나무 가지의 "
                             "느린 삐걱 2번, 잎 하나가 내려앉는 작은 바스락. 새·시냇물·시계 없음(−24 LUFS)"},
}


# ------------------------------------------------------------------ helpers
def varispeed(m, r0, r1):
    """playback rate gliding r0 -> r1 (pitch glides with it)"""
    n_out = int(len(m) / ((r0 + r1) / 2))
    pos = np.concatenate([[0.0], np.cumsum(np.linspace(r0, r1, n_out))[:-1]])
    pos = pos[pos < len(m) - 1]
    return np.interp(pos, np.arange(len(m)), m)


def trim_lead(m, rel_db=-50):
    env = maximum_filter1d(np.abs(m), size=N(0.005))
    idx = np.nonzero(env > np.max(env) * db2a(rel_db))[0]
    return m[max(0, idx[0] - N(0.002)):] if len(idx) else m


def load_mono(layer):
    y, sr = sf.read(str(layer["path"]), always_2d=True)
    m = y.mean(axis=1).astype(float)
    if sr != SR:
        m = signal.resample_poly(m, SR, sr)
    m = hp(m, 25, 2)
    m = trim_lead(m - m.mean())
    if layer["rev"]:
        m = trim_lead(m[::-1])
    if layer["tail"]:
        m = m[-N(layer["tail"]):]
    if layer["rate"] != 1.0:
        m = signal.resample(m, int(round(len(m) / layer["rate"])))
    if layer["ramp"]:
        m = varispeed(m, *layer["ramp"])
    if layer["hpf"]:
        m = hp(m, layer["hpf"], 2)
    if layer["lpf"]:
        m = lp(m, layer["lpf"], 2)
    if layer["maxdur"] and len(m) > N(layer["maxdur"]):
        m = fade(m[:N(layer["maxdur"])], 0.0, min(0.25, layer["maxdur"] * 0.4))
    # some sources end abruptly (hiss stops dead) -> every layer gets a short fade-in and a <= 60 ms fade-out
    return fade(m, 0.002, min(0.06, 0.2 * len(m) / SR)) * db2a(layer["db"])


def env_peak(m):
    e = uniform_filter1d(m ** 2, size=N(0.01))
    return int(np.argmax(e)), np.sqrt(e)


def place_layers(base, layers, origin=0.0):
    """mix layers into `base` (may be empty); `peak_at`/`at` are relative to `origin` seconds"""
    out = base.copy()
    for l in layers:
        p = load_mono(l)
        if l["peak_at"] is not None:
            s = N(origin + l["peak_at"]) - env_peak(p)[0]
        else:
            s = N(origin + l["at"])
        if s < 0:
            p, s = fade(p[-s:], 0.003, 0.0), 0  # head cut -> short fade-in, no click
        if s + len(p) > len(out):
            out = np.concatenate([out, np.zeros(s + len(p) - len(out))])
        mix_into(out, p, s)
    return out


def align(m, anchor):
    """move the loudest 10 ms onto `anchor` seconds: pad silence in front, or cut only the quiet lead-in"""
    pk, e = env_peak(m)
    shift = N(anchor) - pk
    if shift >= 0:
        return np.concatenate([np.zeros(shift), m]), shift / SR
    loud = np.nonzero(e > e.max() * db2a(-20))[0][0]
    cut = min(-shift, max(0, loud - N(0.01)))
    return m[cut:], -cut / SR


def tame(m, circular=False):
    """lowest-impact low-pass that meets the ear-fatigue guideline (>= 7 kHz); returns (signal, cutoff, ok)"""
    for fc in (None, 9000.0, 8000.0, 7000.0):
        if fc is None:
            y = m
        elif circular:
            y = circular_process(m, lambda z: lp(z, fc, 4), reps=2)
        else:
            y = lp(m, fc, 4)
        b = band_ratios(y)
        if b["high5k-10k"] <= -18 and b["air>10k"] <= -32:
            return y, fc, True
    return y, fc, False


def finish_sfx(m, target, fade_out=0.03):
    src = m
    extra = 0.0
    for _ in range(6):  # peaky sounds: push a little harder into the limiter (max +4 dB) to reach the target
        m = src * db2a(target - momentary_max(src) + extra)
        if a2db(true_peak(m)) > -1.0:
            m = limiter(m, -1.3)
        miss = target - momentary_max(m)
        if miss < 0.4 or extra >= 4.0:
            break
        extra = min(4.0, extra + miss)
    m = m - m.mean()
    tp = a2db(true_peak(m))
    if tp > -1.05:  # bright metal: inter-sample peaks can survive the sample-domain limiter
        m = m * db2a(-1.1 - tp)
    env = maximum_filter1d(np.abs(m), size=N(0.01))
    idx = np.nonzero(env > db2a(-62))[0]
    m = m[:min(len(m), idx[-1] + N(0.005))]
    return fade(m, 0.0008, min(fade_out, 0.25 * len(m) / SR))


SYNTH_CREDIT = {"src": "synth", "pack": "Cardian 원곡·합성(사운드 세션, AudioSource 스크립트)", "author": "Cardian 사운드 세션",
                "url": "", "license": "자체 제작"}


def credits(srcs):
    out = []
    for src, path in srcs:
        c = dict(SYNTH_CREDIT, orig=Path(path).name) if src == "synth" else C.credit(src, path)
        if c not in out:
            out.append(c)
    return out


# ------------------------------------------------------------------ main
def build_sfx(meta, staged_only=False):
    for order, (name, (layers, opt, desc)) in enumerate(SPEC.items()):
        if staged_only and opt.get("stage") != staged_only:
            continue
        dst = (STAGE / opt["stage"] if opt.get("stage") else ASSETS) / "SFX"
        dst.mkdir(parents=True, exist_ok=True)
        target = opt.get("target", make_sfx.SFX.get(name, (None, -20.0))[1])
        if opt.get("synth"):  # original synthesized sound (make_sfx.py) as the base
            m = make_sfx.SFX[opt["synth"]][0]()
        else:
            m = place_layers(np.zeros(0), layers)
        shift = None
        if "align" in opt:
            m, shift = align(m, opt["align"])
        if opt.get("anchor_layers"):
            m = place_layers(m, opt["anchor_layers"], origin=opt.get("align", 0.0))
        if opt.get("pad"):
            m = np.concatenate([np.zeros(N(opt["pad"])), m])
        if opt.get("swell"):  # crescendo to the very end (gathering power)
            m = m * np.linspace(0.0, 1.0, len(m)) ** opt["swell"]
        if opt.get("verb"):
            rt, wet = opt["verb"]
            m = room(m, rt=rt, wet=wet, seed=50, brightness=7000.0)
        if opt.get("drive"):
            pk = np.max(np.abs(m)) + 1e-12
            m = sat(m / pk, opt["drive"]) * pk
        if opt.get("bright"):
            m = lp(m, 12000.0, 2)
            fc = 12000.0
            b = band_ratios(m)
            ok = b["high5k-10k"] <= -18 and b["air>10k"] <= -32
        else:
            m, fc, ok = tame(m)
        m = finish_sfx(m, target, opt.get("fade_out", 0.03))
        write_wav(dst / f"{name}.wav", m, seed=zlib.crc32(name.encode()) & 0xFFFF)
        b = band_ratios(m)
        srcs = [(l["src"], l["path"]) for l in layers + opt.get("anchor_layers", [])]
        if opt.get("synth"):
            srcs.append(("synth", Path("make_sfx.py")))
        meta[name] = {"desc": desc, "credits": credits(srcs), "lpf": fc, "bright_ok": ok, "order": order, "stage": opt.get("stage") or None,
                      "shift_s": round(shift, 3) if shift is not None else None,
                      "peak_s": round(env_peak(m)[0] / SR, 3), "dur": round(len(m) / SR, 3),
                      "lufs_m": round(momentary_max(m), 1), "tp": round(float(a2db(true_peak(m))), 1),
                      "hi": round(b["high5k-10k"], 1), "target_lufs_m": target}
        print(f"{name:20s} {len(m) / SR:5.2f}s  peak {meta[name]['peak_s']:5.3f}s  LPF {fc or '-':>7}  "
              f"5-10k {b['high5k-10k']:6.1f}{'' if ok else ' (bright)'}  LUFS-M {meta[name]['lufs_m']:6.1f} / {target}")


def build_loops(meta, staged_only=False):
    for name, o in LOOPS.items():
        if staged_only and o.get("stage") != staged_only:
            continue
        dst = (STAGE / o["stage"] if o.get("stage") else ASSETS) / "BGM"
        dst.mkdir(parents=True, exist_ok=True)
        y, sr = sf.read(str(o["path"]), always_2d=True)
        y = y.T.astype(float)
        if y.shape[0] == 1:
            y = np.vstack([y, y])
        if sr != SR:  # periodic signal -> FFT resample keeps the loop seamless
            y = signal.resample(y, int(round(y.shape[-1] * SR / sr)), axis=-1)
        if o["fold_ms"]:
            n = N(o["fold_ms"] / 1000)
            k = np.arange(n) / n
            fin, fout = np.sin(0.5 * np.pi * k), np.cos(0.5 * np.pi * k)
            head = y[:, :n] * fin + y[:, -n:] * fout
            y = np.concatenate([head, y[:, n:-n]], axis=-1)
        if o.get("lead_ms"):  # rotate the (periodic) loop so bar 1's attacks sit a few ms after the file edge
            y = np.roll(y, N(o["lead_ms"] / 1000), axis=1)
        y = y - y.mean(axis=-1, keepdims=True)
        y, fc, ok = tame(y, circular=True)
        y = y * db2a(o["target"] - integrated_lufs(y))
        if a2db(true_peak(y)) > -1.5:
            y = circular_process(y, lambda z: limiter(z, -1.8), reps=2)
        best = None
        tmp = HERE / "build" / f"_{name}.ogg"
        for rot in (E.rotations(y) if name.startswith("amb_") else [0]):
            yr = np.roll(y, -rot, axis=1) if rot else y
            for level in (0.4, 0.2):
                d = E.encode(yr, tmp, level)
                tp = float(a2db(true_peak(d)))
                seam = max(s["step_ratio"] for s in loop_seam(d))
                if d.shape == yr.shape and tp <= -1.0 and seam < E.SEAM_MAX:
                    best = (rot, level, tp, seam)
                    break
            if best:
                break
        assert best, f"{name}: no encoding passed"
        tmp.replace(dst / f"{name}.ogg")
        b = band_ratios(y)
        meta[name] = {"desc": o["desc"], "credits": credits([(o["src"], o["path"])]), "lpf": fc, "bright_ok": ok, "stage": o.get("stage") or None,
                      "dur": round(y.shape[-1] / SR, 3), "samples": int(y.shape[-1]), "lufs_i": round(integrated_lufs(y), 1),
                      "tp": round(best[2], 1), "seam": round(best[3], 2), "rot_s": round(best[0] / SR, 3),
                      "hi": round(b["high5k-10k"], 1)}
        print(f"{name:20s} {y.shape[-1] / SR:7.2f}s  LPF {fc or '-'}  LUFS-I {meta[name]['lufs_i']}  TP {best[2]:.1f}  "
              f"seam {best[3]:.2f}  rot {best[0] / SR:.2f}s  level {best[1]}")


def main(only=None):
    """only: None = everything, "sfx" = all SFX (keep loop entries), "ch3" / "cards" = that staging folder only (keep the rest)"""
    meta = {}
    staged = only if only in ("ch3", "cards") else False
    build_sfx(meta, staged_only=staged)
    if only != "sfx":
        build_loops(meta, staged_only=staged)
    if only in ("sfx", "ch3", "cards"):  # keep the entries this run did not rebuild
        old = HERE / "build" / "cc0_assets.json"
        if old.exists():
            for k, v in json.loads(old.read_text(encoding="utf-8")).items():
                if k not in meta and (staged or not k.startswith("sfx_")):
                    meta[k] = v
    (HERE / "build" / "cc0_assets.json").write_text(json.dumps(meta, ensure_ascii=False, indent=1), encoding="utf-8")
    print("build/cc0_assets.json written")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else None)
