# Cardian — 사운드 로그 (사운드 세션)

최종 갱신: 2026-11-30 · 스펙: `Docs/ASSET_SPEC.md` 6절 · 타이밍 기준: `Docs/FX_LOG.md` 1절

## 상태 요약
- **6절의 파일 36개가 모두 있다.** SFX 34개(`Assets/Audio/SFX/*.wav`, 44.1 kHz/16-bit/모노)와 루프 2개(`Assets/Audio/BGM/bgm_forest_battle.ogg`, `amb_forest.ogg`, OGG Vorbis 스테레오)다. 파일 이름은 스펙 그대로라서 코드 쪽은 바꿀 게 없다.
- **2026-11-24 사용자 결정: "전부 CC0로 바꾸자".** 게임 파일 36개는 이제 전부 CC0 소스(Kenney, OpenGameArt)로 만든 것이다. 처음에 만든 합성 버전은 `AudioSource/build/synth/`에 그대로 다시 만들어 두었고, 미리듣기에서 비교할 수 있다.
- CC0 원음은 손대지 않았다. 다만 스펙과 게임에 맞추려고 아래 가공만 했다(`AudioSource/cc0_assets.py`).
  - 형식: 모노 합치기, 44.1 kHz, 16-bit, 트루피크 ≤ −1 dBTP로 맞췄다.
  - 음량: 이전 합성과 같은 목표 라우드니스(소리별 LUFS-M, BGM −18, 앰비언스 −24 LUFS-I)에 맞췄다. 그래서 믹서 값이 그대로다.
  - 타이밍: 소리의 최고점을 FX_LOG 타격 프레임으로 옮겼다(앞 무음을 더하거나 조용한 앞부분만 자름).
  - 고음: 7–9 kHz 로우패스를 걸었다. 원음 특색을 살리려고 7 kHz 아래로는 내리지 않았다.
  - 루프: 이음새를 손봤고, 인코딩한 뒤 디코드해서 다시 검사했다.
- **측정 검사 통과**(`AudioSource/report/analyze_log.txt`): 형식, 트루피크, 클리핑, DC, 목표 라우드니스(±1 LU), 루프 이음새 모두 통과했다.
- **경고(고음)**: 칼·금속·사슬 녹음은 원래 고음이 많다. 7 kHz 로우패스 뒤에도 25개 파일이 귀 피로 기준(5–10 kHz ≤ −18 dB)보다 밝다(아래 표의 "고음" 열). 사실적인 대신 오래 들으면 피곤할 수 있다. 사용자가 들어 보고 귀가 아프다고 하면 더 깎는다.
- **사용자 청취 요청**: 아래 "사용자 청취 요청" 절을 봐 주세요.
- **새 카드 효과음 18개 (2026-11-30, 메인 요청 → 사용자 "다 넣어")**: 일섬·내려찍기·마력 폭발·별 가르기·사슬 난무·표창·연막탄·마름쇠 + 치명타·빗나감. 받아 둔 CC0 + 합성 재료. **메인이 `Assets/Audio/SFX/`에 그대로 넣음**(후보와 바이트까지 같음 확인). 이제 SFX 109개. 새 다운로드·비용 없음(아래 "새 카드" 절).
- **3장 「붉은 나무 아래」 후보 18개 (2026-11-28, 메인 요청 — 사용자 청취 검수 전)**: 배경음 4곡·앰비언스 2개(원곡·합성)와 효과음 12개(받아 둔 CC0 + 합성 재료)를 **`AudioSource/build/ch3/`에만** 만들었다. 새 다운로드·비용은 없다. 사용자가 미리듣기 ⑪ 칸·"3장 후보" 칸에서 고른 것만 `Assets/Audio`에 넣는다(아래 "3장" 절).
- **2장 보스 2막·쳐내기·UI 효과음 9개 (2026-11-27, 메인 요청)**: `sfx_boss_wind`·`sfx_boss_down`·`sfx_deflect`·`sfx_slow_in`·`sfx_key_miss`·`sfx_stamp`·`sfx_ui_equip`·`sfx_ui_error`·`sfx_ui_tab`을 받아 둔 CC0로 만들었다. 새 다운로드·비용은 없다. 이제 SFX 91개, BGM·앰비언스 9개다(아래 "2장 보스 2막" 절).
- **타이틀·메뉴 · 1장 끝 · 무리 전투 · 2장 준비 (2026-11-26, 메인 요청)**: 배경음 `bgm_title`·`bgm_ruin_field`·`bgm_boss`(원곡 합성)와 효과음 13개를 추가했다. 새 다운로드·비용은 없다. 이제 SFX 82개, BGM·앰비언스 9개다(아래 "타이틀·메뉴" 절).
- **꿈·집·가게·꾸미기 소리 (2026-11-25, 메인 요청)**: 배경음 `bgm_home`·`bgm_dream`(원곡 합성)과 효과음 13개(문·쉬기·깨어남·가구 4종·사기 2종·지목·안내 넘김·줍기·곁가지 끝)를 추가했다. 새 다운로드·비용은 없다. 이제 SFX 69개, BGM·앰비언스 6개다(아래 "꿈·집" 절).
- **1장 필드·마을 소리 (2026-11-24, 메인 요청)**: 배경음 `bgm_village`·`bgm_forest_field`(원곡 합성)와 효과음 18개(발소리·글자음·의뢰·은화·상자·마주침·메뉴·덱·지역 이름)를 추가했다. 이제 SFX 56개, BGM·앰비언스 4개다. 전환 페이드 제안과 CC0 대안 목록(허락 필요)은 아래 "1장" 절에 있다.
- **v2 (2026-11-24, 메인 세션 경유 사용자 요청 "전투 효과음들이 밋밋하다, 더 강렬하고 화려하게")**: 전투 효과음 22개와 `sfx_draw`를 다시 만들었고, 새 효과음 4개를 추가했다(아래 "v2" 절). 이제 SFX는 38개다. 칩튠 BGM 후보는 목록만 만들었고 **아직 받지 않았다**(아래 "칩튠 BGM 후보" 절). v1 파일은 `AudioSource/build/backup/cc0_v1_2026-11-24/`에 백업했다.

## v2 — 전투 효과음 강화 · 새 효과음 (2026-11-24)
**방향**: 애니메이션 액션 게임처럼 과장된 타격감이다. 날카로운 '휙'에 묵직한 저음 임팩트, 금속 울림, 반짝이는 고음 꼬리, 짧은 잔향을 더했다. 큰 기술일수록 더 화려하고 크게 했다(반격·경합 성공 −13.5, 마력 폭발 −14.5, 패링 −15 LUFS-M).
**재료는 이미 받아 둔 CC0만 썼다**(새 다운로드 없음). 저음 폭발은 Kenney `impactMining`(중심 ~110 Hz), 반짝이는 강철 꼬리는 Vehicle `sword-knife-clash`(~8.7 kHz 울림), 금속 울림은 Kenney `impactMetal`·`impactBell`, 칼날 '스링'은 Kenney `drawKnife1`, 폭발·마법은 rubberduck `spell_fire`·JaggedStone, 덱 섞기는 Kenney `card-shuffle`에서 가져왔다. 겹치기·음높이·재생 속도 변화·뒤집기·잔향·새츄레이션은 `cc0_assets.py`의 `SPEC` 표에 소리별로 적혀 있다.

| 파일 | v2에서 한 것 | 길이(s) | 최고점(s) | 목표 / 측정 LUFS-M | TP | 고음 | 저음(60–250 Hz) |
|---|---|---:|---:|---|---:|---:|---:|
| `sfx_slash_01..03` | 휘두르기 + 같은 소리를 낮춘 몸통 바람 + '스링' + 반짝임 꼬리, 잔향 | 0.69–1.16 | 0.17–0.19 | −20.5 / −20.5 | −5.8 ~ −9.9 | −2.4 ~ −4.7 | −40 ~ −42 |
| `sfx_chain_throw` | 사슬 + 짧은 바람 + 걸쇠 '착' + 반짝임 | 0.42 | 0.08 | −20.5 / −20.5 | −8.7 | −6.2 | −23.6 |
| `sfx_chain_dash` | 사슬 감기 + 큰 몸통 바람(0.1초) + 0.12초 찌르기 저음 | 1.02 | 0.10 | −19.5 / −19.5 | −10.6 | −2.8 | −10.7 |
| **`sfx_arcane_charge`(신규)** | 마법 2개 + 금속 울림을 거꾸로 재생(점점 커짐) + 재생 속도를 올려 음이 올라감 | 0.44 | 0.30(끝까지 큼) | −20.0 / −20.0 | −10.5 | −7.9 | −26.8 |
| **`sfx_arcane_wave`(신규)** | 높인 휘두르기 '슈욱'(0.1초) + 낮춘 몸통 바람 + 주문음 + '스링', 잔향 | 1.17 | 0.10 | −18.5 / −18.5 | −6.2 | −4.4 | −10.2 |
| `sfx_arcane` | **역할 바뀜 → 명중 폭발.** 첫 순간에 저음 폭발 + 결정 깨짐 + 금속 + 마법 개화 + 불꽃 + 반짝임, 긴 잔향(1.6 s) | 1.81 | 0.01 | −14.5 / −14.5 | −3.0 | −23.2 | −0.7 |
| `sfx_guard` | 금속판 + 종 + 저음 + 방벽 마법 반짝임 | 0.79 | 0.00 | −19.0 / −19.0 | −1.7 | −27.3 | −2.6 |
| `sfx_hit_enemy_01..03` | 묵직한 타격 + 칼 베임(앞 0.12초만) + 깊은 저음 폭발 + 금속 울림 + 반짝임 꼬리 | 0.66–0.82 | 0.01–0.05 | −19.0 / −19.0 | −6.9 ~ −8.7 | −25 ~ −28 | −1.1 ~ −1.3 |
| `sfx_hit_player_01..02` | 낮춘 타격 + 더 깊은 저음 + 녹슨 금속 '탱' + 둔탁한 몸통(반짝임 없음 → 적 타격과 구분) | 0.85 | 0.03–0.04 | −18.5 / −18.5 | −6.0 ~ −8.1 | −34 ~ −36 | −0.4 ~ −1.1 |
| `sfx_enemy_attack` | 낮춘 휘두르기(0.28초) + 날카로운 짧은 바람 + 훨씬 낮춘 몸통 바람 + 감는 '착' | 0.83 | 0.28 | −20.5 / −20.5 | −10.6 | −2.0 | −21.6 |
| `sfx_parry` | 칼 맞부딪힘 + 긴 강철 반짝임 + 무거운 금속 + 저음 쿵, 잔향 | 0.98 | 0.01 | −15.0 / −15.0 | −4.4 | −1.7 | −14.8 |
| `sfx_clash_key_1..6` | 칼 맞부딪힘·금속 울림·반짝임을 +0~+10반음(온음씩) 올림. 번호↑ = 음높이·저음·반짝임·잔향·크기↑ | 0.56–0.77 | 0.01 | −21.0 → −18.0 / 같음 | −2.2 ~ −10.7 | −1.4 ~ −8.2 | −21.8 → −4.3 |
| `sfx_parry_success` | 앞 0.05초 비움 → 칼 부딪힘 + 종 + 무거운 금속 + 큰 저음 폭발 + 긴 강철 반짝임 + 마법 꼬리 + 올라가는 보석 반짝임 3번, 긴 잔향 | 1.83 | 0.06 | −13.5 / −13.9 | −1.3 | −7.8 | −4.1 |
| `sfx_counter` | 큰 휘두르기(0.15초) + 0.15초에 타격·칼 베임·큰 저음 폭발·무거운 금속·반짝임, 직전 '스링' | 1.36 | 0.16 | −13.5 / −13.5 | −3.4 | −6.7 | −2.9 |
| `sfx_draw` | 0.2초로 자르고 8% 높여 짧고 또렷하게(한 장마다 연속 재생) | 0.17 | 0.07 | −27.0 / −27.0 | −7.3 | −16.2 | −2.7 |
| **`sfx_shuffle`(신규)** | Kenney 카드 셔플 1.3초 | 1.26 | 0.26 | −24.0 / −24.0 | −1.6 | −6.7 | −7.0 |
| **`sfx_discard`(신규)** | 카드 밀어내기 + 0.12초에 살짝 내려앉는 소리 | 0.47 | 0.14 | −25.0 / −25.0 | −4.5 | −8.0 | −6.1 |

- 검증(`AudioSource/report/verify_sfx.txt`, `analyze_log.txt`): 형식·트루피크·라우드니스·DC 모두 통과했다. 경합 키는 스펙트럼 전체가 정확히 +0/+2/+4/+6/+8/+10반음 올라가고, 음량도 키마다 커진다. 타격 시점은 베기 158–188 ms, 고블린 278 ms, 반격 133 ms, 마력 폭발 4 ms, 경합 성공 53 ms다. 겹친 재료가 뚝 끊겨 생기는 클릭은 따로 검사해서 없앴다.
- 고음: 전투 소리는 "화려하게" 요청에 맞춰 반짝이는 고음을 일부러 살렸다(12 kHz 위만 정리). 그래서 귀 피로 기준(5–10 kHz ≤ −18 dB)보다 밝은 파일이 많고, 이건 `analyze.py`에서 경고로만 나온다. 오래 들어 귀가 아프면 반짝임 층만 줄이면 된다(`SPEC`의 `sparkle(... db=...)`).
- 이전 파일(v1)은 `AudioSource/build/backup/cc0_v1_2026-11-24/SFX/`(34개)와 그때의 `cc0_assets.py`·`cc0_assets.json`에 있다. 미리듣기의 "강화 전 ▶" 버튼과 맨 위 "소리 세트 → 강화 전(CC0 v1)"으로 비교할 수 있다.

### 메인 세션에 요청·제안 (스펙·코드)
- **스펙 추가 제안**(`ASSET_SPEC.md` 6절 표, 메인 소유): `sfx_arcane_charge`, `sfx_arcane_wave`(카드 발동), `sfx_shuffle`, `sfx_discard`(카드 조작). 파일은 이미 `Assets/Audio/SFX/`에 있다.
- **`sfx_arcane` 재생 시점이 바뀐다**: 이제 명중 폭발이라 **타격 순간(애니 300ms)에 재생**한다. 파일 시작이 곧 폭발이다. 마력 베기 3단계 제안은 다음과 같다(애니 시작 = 0).
  | 소리 | 시점 | 이유 |
  |---|---|---|
  | `sfx_arcane_charge` | −120ms(칸 발동 `fx_slot_fire` 순간) | 0.44초 동안 점점 커지며 음이 올라가 애니 +210ms 무렵 가장 큼 |
  | `sfx_arcane_wave` | +180ms | 파일 안 '슈욱' 최고점이 0.1초 → 애니 +280ms, 타격 직전 |
  | `sfx_arcane` | +300ms(6번째 프레임 = 타격) | 폭발. 이때 `sfx_hit_enemy`는 생략하거나 −6 dB |
- `sfx_shuffle`: 덱이 비어 버린 더미를 섞을 때 한 번(1.26초). `sfx_discard`: 쓴 카드가 버린 더미로 갈 때 한 장마다(90ms 간격, pitch ±4%).
- `sfx_draw`: 한 장마다 60–80ms 간격으로 그대로 쓰면 된다(0.17초로 짧아짐).
- 볼륨 목표가 올라간 소리가 있다(큰 기술 +1.5~3 dB). 믹서 값(SFX 0 dB)은 그대로 두면 된다.

## 새 카드 효과음 (2026-11-30, 메인 요청 — 사용자 "다 넣어" → 게임에 들어감)
기획 `Docs/CARD_TREES.md`, 연출 시간은 `BattleDirector.cs`(FlashCut·Crush·ManaBurst·StarCleave·ChainFrenzy·SmokeBomb·Shuriken·HitEnemy·HeroHurt)에 맞췄다.
**새로 받은 파일·비용은 없다.** 받아 둔 CC0 녹음에, 없는 결(마력 '웅', 연기 '쉬익', 불발 '피슉', 모이는 별빛, 사슬 회전 바람, 유리 반짝임, 일섬의 공기 가르기, 도는 표창 휘파람)을
합성 재료로 만들어 겹쳤다(`AudioSource/cards_synth.py` → `build/synth/cards/`).
- 게임 파일: `Assets/Audio/SFX/`(메인이 넣음, .meta는 Unity). `cc0_assets.py`의 `stage` 표시는 지웠다 → 다시 만들면 바로 Assets로 간다. 원래 후보는 `build/cards/SFX/`에 남아 있다. 측정 **ALL CHECKS PASSED**.
- 듣는 곳: `AudioSource/preview.html` → "효과음" 목록, 장면은 **⑫ 칸**(카드별 버튼 + "전투곡 위에 차례로").
- 음량: 기존 효과음과 같은 기준(LUFS-M). 큰 기술은 기존 큰 기술과 같은 급(일섬 베임 −14 · 내려찍기 −14 · 마력 폭발 −13.5 · 별 가르기 −13 ≈ 반격·경합 성공 −13.5), 준비·보조 소리는 −19~−24.
- **메인에 부탁(코드)**: 지금 `AudioManager.SfxOr(name, fallback, volume, pitch)`는 **새 파일이 있어도 같은 volume·pitch로 재생**한다. 그 값은 대체 소리에 맞춘 것이라(예: `sfx_star_cleave` pitch 0.6, `sfx_flash_cut` 1.4, `sfx_mana_blast` 0.7) 새 파일이 늘어지거나 빨라진다. **새 파일은 volume 1 · pitch 1로 만들었으니**, 파일이 있을 때는 1·1로 내고 volume·pitch는 대체 소리에만 쓰게 해 주세요(사슬 난무의 `sfx_slash` 연타 pitch 상승은 그대로 좋음).

| 파일 | 재료 | 길이(s) | 최고점(s) | 목표/측정 LUFS-M | TP | 고음 |
|---|---|---:|---:|---|---:|---:|
| `sfx_flash_charge` | 칼집 속 칼날 '스릉'(Vehicle `seax/knife-sheathe`, 낮춤) + 거꾸로 차오르는 바람 → **0.24초 엄지로 미는 '칙'**(Kenney `metalClick`) | 0.39 | 0.25 | −22 / −22.0 | −7.9 | −18.4 |
| `sfx_flash_cut` | 합성 공기 가르기 + 높인 StarNinjas 휘두르기 2개, **0.15초로 짧게·잔향 없음**(뒤 0.28초 정적이 살도록) | 0.15 | 0.02 | −19 / −19.0 | −2.0 | −1.4 |
| `sfx_flash_cut_hit` | X자로 칼 부딪힘 두 번(StarNinjas `sword_clash.3`·`.6`, 35 ms 간격) + 높은 종(×2) + 타격 + 저음 + 긴 강철 반짝임, 잔향 1.6초 | 1.47 | 0.04 | −14 / −14.0 | −4.3 | −3.7 |
| `sfx_jump` | 부츠가 땅을 박참(Vehicle `boots-leather-jump`) + 짧은 바람 + 코트 '펄럭' 두 번(Kenney `cloth3/2`) | 0.46 | 0.05 | −22 / −22.0 | −3.0 | −28.4 |
| `sfx_crush` | 저음 폭발 + `impactMining` + 무거운 주먹 + 먹먹한 칼 + 합성 금 '쩌적' + 돌 깨짐(`stones_04/02`) + 먼지 + 부스러기 3번 | 1.27 | 0.05 | −14 / −14.0 | −2.6 | −20.6 |
| `sfx_mana_charge` | 합성 마력 '웅'(95 → 520 Hz로 올라가며 맥동이 빨라짐) + 거꾸로 JaggedStone + 거꾸로 금속 울림. **0.53초가 가장 큼, 0.6초에 끝** | 0.66 | 0.53 | −20 / −20.0 | −9.5 | −18.3 |
| `sfx_mana_release` | 불꽃 마법 '슈욱'(rubberduck `spell_fire_06`) + 낮춘 휘두르기 + 마법음, 0.2초 비행 끝(= 폭발)으로 커짐 | 0.32 | 0.21 | −20 / −20.0 | −9.7 | −2.2 |
| `sfx_mana_blast` | 저음 폭발 2겹 + 타격 + 불꽃 + 유리 깨짐(Kenney `impactGlass_heavy/medium`) + **합성 유리 반짝임 소나기** + JaggedStone + 강철 반짝임, 잔향 1.8초 | 1.83 | 0.02 | −13.5 / −13.5 | −5.0 | −10.2 |
| `sfx_fizzle` | 합성 '피슉' 내려가며 꺼짐 + 지직 + 작은 불꽃 | 0.38 | 0.01 | −24 / −24.0 | −9.6 | −18.6 |
| `sfx_star_charge` | 합성 별빛 방울이 점점 촘촘·높아짐 + 거꾸로 JaggedStone·종 + 올라가는 보석 반짝임 5번. **0.56초가 가장 큼** | 0.77 | 0.56 | −20 / −20.0 | −10.8 | −2.4 |
| `sfx_star_cleave` | 깊게 낮춘 휘두르기 '슈와악' 2겹(최고점 0.08초) → **0.11초 검기가 떨어짐**: 저음 폭발 2겹 + JaggedStone + 강철 반짝임 + 종 → 보석 3번, 잔향 2초 | 2.19 | 0.13 | −13 / −13.0 | −5.9 | −7.0 |
| `sfx_chain_whirl` | 사슬 '촤르릉'(rubberduck `chain_03/01`) + 합성 회전 바람(두 바퀴) + 짧은 휘두르기 2번 | 0.32 | 0.04 | −20 / −20.0 | −9.7 | −4.7 |
| `sfx_shuriken` | 꺼내는 '칭'(아주 작게) + 합성 도는 휘파람 4개(0·0.05·0.1·0.15초, 멀어지며 낮아짐) | 0.35 | 0.18 | −21 / −21.0 | −11.9 | −26.7 |
| `sfx_smoke_throw` | 높인 휘두르기 '휙' + 소매 스침 | 0.30 | 0.02 | −23 / −23.0 | −2.4 | −26.4 |
| `sfx_smoke` | '퍽'(Kenney `impactSoft_heavy` + 저음) + 작은 껍질 깨짐 + 합성 '쉬이익'·먼지 | 1.09 | 0.01 | −20 / −20.0 | −6.7 | −13.0 |
| `sfx_caltrops` | 주머니 + 쇠붙이 '짤랑'(rubberduck `item_coins`·`metal_03`) + 하나씩 '틱'(Kenney `impactMetal_light` 4번) | 0.71 | 0.22 | −21 / −21.0 | −6.1 | −7.2 |
| `sfx_crit` | 높은 종 ×2.5 + 밝은 칼 울림(Vehicle, 3 kHz 위) + '틱' + 보석 + 마법 반짝. 짧게(8연타에도 안 뭉개지게) | 0.39 | 0.01 | −19 / −19.0 | −2.9 | −5.7 |
| `sfx_whiff` | 먹먹하게 깎은 휘두르기 2겹(3 kHz 아래) + 아주 작은 연기 쉬익 | 0.29 | 0.05 | −22 / −22.0 | −4.5 | −28.0 |

- 출처·라이선스: 모두 아래 "CC0 출처·라이선스" 표의 CC0(Kenney Impact/RPG, rubberduck, StarNinjas, artisticdude, JaggedStone, Vehicle) + Cardian 사운드 세션 합성(`cards_synth.py`, `ch3_synth.py`의 금·먼지). 소리별 출처는 `build/cc0_assets.json`·미리듣기 카드에 있다.
- 고음 경고(밝음): 칼·마법 쪽(`flash_cut`·`flash_cut_hit`·`crit`·`chain_whirl`·`mana_release`·`star_charge`·`star_cleave`·`mana_blast`·`caltrops`)은 기존 전투음처럼 반짝임을 살렸다. 특히 `sfx_crit`은 자주 날 수 있으니 귀가 아프면 반짝임 층을 줄인다.

### SfxOr 점검 (2026-11-30)
- 메인이 `AudioManager.SfxFb(name, fallback, fbVolume, fbPitch)`를 만들어 새 카드 18곳을 바꿈 → **파일이 있으면 음량 1·높낮이 1**, 없을 때만 대체 소리에 값을 건다. 확인함.
- 나머지 `SfxOr` 중 **이미 있는 파일에 pitch ≠ 1**이 걸리는 곳 6곳은 모두 **같은 소리를 다른 자리에 일부러 다시 쓴 것**으로 보인다(그대로 둬도 됨):
  `sfx_slow_in` ×1.3(Windup, 음량 0.4) · ×1.4(사슬 팽팽, 0.35) / `sfx_arcane` ×1.15(쌍검기 둘째 검기) / `sfx_chain_dash` ×1.2(도착 휘두름) /
  `sfx_arcane_charge` ×1.2(파일 안 최고점 0.30 → 0.25초로 당겨짐) / `sfx_arcane_wave` ×0.85(최고점 0.10 → 0.12초로 늦어짐). 앞의 둘은 FX_LOG 시각과 조금 어긋나니, 의도가 아니면 1로.
- **음량만 크게 줄인 곳(0.35~0.5 = −6~−9 dB)**: `sfx_talk_blip` 0.35 · `sfx_ui_hover` 0.35/0.4 · `sfx_menu_move` 0.4 · `sfx_ui_error` 0.4(8곳) · `sfx_furn_bad` 0.4 ·
  `sfx_buy_fail` 0.5 · `sfx_ui_click` 0.5 · `sfx_helda_step` 0.5 · `sfx_tip` 0.5. 파일은 이미 다른 소리와 크기를 맞춰 두었으므로, 대체 소리 때 맞춘 값이면 `SfxFb`로(특히 `sfx_ui_error`는 −32 LUFS-M까지 작아져 거절이 잘 안 들릴 수 있음). 게임에서 듣고 일부러 줄인 거면 그대로.
- 제안: 덱 장수 부족 경고(`DeckInventory`, "N장 더 넣어야 출발")가 **전투 경합 실패 긁힘**(`sfx_clash_fail`, 0.8초)을 쓴다 → 이 자리를 위해 만든 `sfx_ui_error`가 맞다.
- 코드가 부르지만 파일이 없는 이름(대체 소리로 남): `sfx_battle_start` · `sfx_ui_open` · `sfx_ui_close` · `sfx_ui_confirm` · `sfx_ui_select` · `sfx_ui_cancel` — 필요하면 만든다. 3장 이름(석상·돌문·각인·벽화)은 사용자 검수 대기 중(`build/ch3/`).

### 재생 시점 (지금 코드 그대로 쓰면 되는 것)
| 소리 | 코드 위치 | 파일 안 시각 |
|---|---|---|
| `sfx_flash_charge` → `sfx_flash_cut` → `sfx_flash_cut_hit` | FlashCut: 0 → +300 ms → 대시 60 ms + 정적 280 ms 뒤 | charge 0.24초 '칙' · cut 0.15초에 끝 · hit 파일 시작 = 터짐 |
| `sfx_jump` → `sfx_crush` | Crush: +140 ms → 착지(+420 ms) | crush 파일 시작 = 착지 |
| `sfx_mana_charge` → `sfx_mana_release` → `sfx_mana_blast` (또는 `sfx_fizzle`) | ManaBurst: 0 → +600 ms → +800 ms (불발은 +600 ms) | charge 0.53초 최고 · release 0.2초에 가장 큼 = 폭발 직전 |
| `sfx_star_charge` → `sfx_star_cleave` | StarCleave: 0 → +630 ms(검기 맞음 +110 ms) | cleave 0.11초 = 떨어짐 |
| `sfx_chain_whirl` | ChainFrenzy 시작(회전 210 ms) | 뒤이어 `sfx_slash` 8번은 지금 코드 그대로 |
| `sfx_smoke_throw` → `sfx_smoke` / `sfx_shuriken` | ThrowPose 뒤 / 구슬 0.16초 뒤 / 표창 비행 0.22초 동안 | |
| `sfx_caltrops` | 마름쇠 카드(지금 `caltrops` 분기) | |
| `sfx_crit` · `sfx_whiff` | HitEnemy 치명타 / HeroHurt 빗나감 | crit 파일 시작 = 타격(`sfx_hit_enemy`와 같이) |

## 3장 「붉은 나무 아래」 후보 (2026-11-28, 메인 요청 — 검수 전, Assets에 아직 없음)
대본 `Docs/STORY/07_ch3_script.md`, 석상 연출 `Docs/FX_LOG.md` 19절·`BattleDirector.StatueBurst`(금 번짐 → +500 ms 터짐) 기준으로 만들었다.
**새로 받은 파일·비용·계정은 없다.** 효과음은 받아 둔 CC0 녹음에, CC0에 없는 결(돌이 갈리는 소리, 번지는 금, 잿빛 가루, 붉은 잎 바스락, 돌문의 떨림, 각인의 푸른 울림)을
합성 재료로 만들어 겹쳤다(`AudioSource/ch3_synth.py` → `build/synth/ch3/`). 배경음·앰비언스는 원곡·합성이다(`AudioSource/make_ch3.py`).
- 후보 위치: `AudioSource/build/ch3/BGM/*.ogg`, `build/ch3/SFX/*.wav`(`cc0_assets.py`에서 `stage=True`). 측정: `python analyze.py --dir build/ch3` → **ALL CHECKS PASSED**(`report/ch3/`).
- 듣는 곳: `AudioSource/preview.html` → "3장 후보" 칸(☑ 넣기 체크 → "글 복사"로 고른 목록), 장면은 ⑪ 칸(붉은 나무·돌문 / 유적 안 / 석상전 / 제단).
- 고른 뒤: 해당 항목의 `stage=True`를 지우고 `python -I cc0_assets.py` → `Assets/Audio/BGM·SFX`에 이름 그대로 들어간다(.meta는 Unity가 만든다).
- 크기: 메인이 말한 "기존 −18 LUFS 규칙"은 지금까지 써 온 곡 종류별 값으로 맞췄다(필드 −19, 조용한 곳 −20, 보스 −17, 앰비언스 −24). 그래서 믹서 값(BGM −8, 앰비언스 −6)은 그대로다.

### 배경음 · 앰비언스 (OGG 스테레오 루프, 모두 원곡·합성)
| 파일 | 길이 | 내용 | 측정 |
|---|---|---|---|
| `bgm_red_tree` | **85.714 s** | 붉은 나무·뿌리 길 필드. A 에올리안 3/4, 84 BPM, 40마디. 핑거피킹 기타·쓸쓸한 오카리나 테마·낮고 따뜻한 피들 대선율. C절에 떨어지는 붉은 잎 벨 3음(E·C·A)과 **1장 꿈의 거꾸로 차오르는 종(A·E♭) 한 번**(꿈에서 본 기시감). 북 없음, A2절에 아주 작은 심장 박동. 화음 일치 0.91 | −19 LUFS, TP −5.2, 이음새 0.06 |
| `bgm_ruin_inner` | **96.000 s** | 유적 안(뿌리 계단·벽화의 방). D 도리안, D 지속음 위에서 화음만 바뀜, 60 BPM 24마디. 낮은 드론·물방울 같은 하프·푸른 각인 불빛 같은 높은 종(긴 메아리)·B절에 먼 오카리나. 박자 없이 조용하고 신비롭게. 화음 일치 0.94 | −20 LUFS, TP −6.9, 이음새 0.03 |
| `bgm_statue` | **78.367 s** | 문지기 석상전. E 프리지안/단조, 98 BPM 32마디. 3+3+2 '돌의 행진' 타이코, 낮은 현악 8분 반복, 낮은 호른 합창 테마, 화음 근음에 맞춘 큰 종 울림, 합창 패드, 피들 긴 음, 프리지안 F 브레이크다운 + 라이저. 녹슨 이빨(C단조 140 BPM 말발굽)보다 **느리고 무겁고 어둡게**. 화음 일치 0.90 | **−17 LUFS**, TP −3.5, 이음새 0.07 |
| `bgm_altar` | **91.429 s** | 빈 제단·3장 끝. D장조 63 BPM 24마디. 하프·부드러운 피아노, B절에 **리에트 집의 오르골 테마**(`bgm_home`)를 느리고 슬픈 화음(Bm7·Gmaj7·Em7·F#m7)으로, C절 독주 피들, 끝에 흰 안개 같은 숨. 북 없음. 화음 일치 0.86 | −20 LUFS, TP −7.2, 이음새 0.06 |
| `amb_ruin` | 60.000 s | 유적 안: 돌 틈 바람 + 틈 휘파람(620·930 Hz), 세 군데 물방울(일정한 음높이, 긴 동굴 잔향), 먼 돌 부스러기 2번, 아주 낮은 각인 웅웅거림. 새소리 없음 | −24 LUFS, TP −10.5, 이음새 0.08 |
| `amb_red_tree` | 60.000 s | 붉은 나무: 잎 바스락·부드러운 바람(돌풍 때 바스락이 짙어짐), 큰 나무 가지의 느린 삐걱 2번, 잎 하나가 내려앉는 작은 바스락 4번. 새·시냇물·시계 없음(쓸쓸하게) | −24 LUFS, TP −8.4, 이음새 0.06 |

### 효과음 (WAV 44.1k/16bit/모노, 12개)
| 파일 | 재료 | 길이(s) | 최고점(s) | 목표/측정 LUFS-M | TP | 고음 |
|---|---|---:|---:|---|---:|---:|
| `sfx_statue_crack` | 합성 '빠지직'이 점점 빨라짐 + rubberduck `stones_01/02` + 거꾸로 차오르는 금속 울림(빛이 샘) + 거꾸로 저음. **0.5초에 가장 크고 끝남** | 1.00 | 0.50 | −19 / −19.0 | −7.3 | −20.4 |
| `sfx_statue_slam` | Kenney 저음 폭발·`impactMining`·주먹 + 낮춘 판금(칼날) + 돌 깨짐(`stones_04`) + 합성 먼지 + 돌 부스러기 3번 | 1.44 | 0.04 | −14.5 / −14.5 | −1.4 | −24.7 |
| `sfx_statue_burst` | 저음 폭발 4겹 + 돌 깨짐(`stones_03/02`) + 합성 잿빛 가루·붉은 잎 + 돌 조각 6번 떨어짐 + 0.3초부터 금빛 알갱이 3번, 잔향 2.2초 | 3.20 | 0.06 | **−13 / −13.0** | −4.5 | −18.4 |
| `sfx_statue_grind` | 합성 돌 갈림(걸렸다 미끄러짐) + 낮춘 돌·삐걱 + 부스러기 → **1.3초 '쿵'** | 2.25 | 1.32 | −18 / −18.0 | −6.5 | −27.8 |
| `sfx_statue_bounce` | 돌 '퉁'(`stones_04` + `footstep_concrete`) + 먹먹한 칼(StarNinjas, 2.5 kHz 로우패스) + 작은 금. 반짝임 없음 | 0.40 | 0.02 | −20 / −20.0 | −1.1 | −15.4 |
| `sfx_trial_pass` | 작은 금 '빡' + 맑은 종(Kenney `impactBell_heavy` ×1.5·×2) + JaggedStone 마법음 + 올라가는 금빛 3번 | 1.93 | 0.04 | −16 / −16.2 | −1.2 | −16.5 |
| `sfx_door_insert` | Kenney 카드 슬라이드 → **0.32초 '똑'**(나무·돌) + 합성 푸른 울림 | 1.88 | 0.33 | −21 / −21.0 | −2.5 | −14.7 |
| `sfx_door_roll` | 합성 '우웅' 떨림(0~0.9초) + 저음 → 0.8초부터 합성 돌 굴림 + 돌 부스러기·가루 → **3.3초 '쿵'** | 4.79 | 0.58 | −17 / −17.0 | −4.8 | −35.1 |
| `sfx_rune_glow` | 합성 푸른 화음이 차오름 + 거꾸로 JaggedStone + 작은 '팅'(`item_gem_01`) | 2.42 | 0.63 | −21 / −21.0 | −12.6 | −18.9 |
| `sfx_mural_read` | 낮춘 보석 반짝임(`item_gem_04/02`, 4 kHz 로우패스) + 아주 작은 마법음 + 책장 스침 | 1.39 | 0.31 | −24 / −24.0 | −5.7 | −11.3 |
| `sfx_chain_hook` | '휙'(artisticdude `swing`) + 사슬(`chain_02`) → **0.16초 '철컥'**(Kenney `metalLatch`·`metalClick`) → 0.22초부터 '촤르륵'(`chain_01/03`) + 팽팽한 긁힘(Vehicle) | 0.77 | 0.16 | −19.5 / −19.5 | −10.3 | −1.5 |
| `sfx_deft_parry` | 높인 가벼운 칼 부딪힘(StarNinjas `sword_clash.5` ×1.25) + '스르릉'(Kenney `drawKnife1`) + 스치는 바람 + 작은 반짝임. 패링(−15)보다 가볍게 | 0.40 | 0.02 | −18 / −18.0 | −3.0 | −1.6 |

- 출처·라이선스: 위 CC0 재료는 모두 아래 "CC0 출처·라이선스" 표에 있는 것(Kenney Impact/RPG/Casino, rubberduck 80 CC0 RPG SFX, StarNinjas, artisticdude, JaggedStone, Vehicle). 합성 재료와 배경음·앰비언스는 Cardian 사운드 세션 원작(`ch3_synth.py`, `make_ch3.py`). 소리별 출처는 `build/cc0_assets.json`과 미리듣기 카드에 있다.
- 고음 경고(밝음): `sfx_chain_hook`·`sfx_deft_parry`(전투 금속음, 기존 전투음과 같은 방식), `sfx_mural_read`·`sfx_door_insert`·`sfx_statue_bounce`(약간). 오래 들어 귀가 아프면 더 깎는다.

### 재생 방법 제안 (메인 코드)
| 소리 | 언제 | 메모 |
|---|---|---|
| `bgm_red_tree` + `amb_red_tree` | `root_path`·`red_tree` 필드 | 숲 곡에서 넘어올 때 1.5초 교차 |
| `bgm_ruin_inner` + `amb_ruin` | `ruin_stair`·`ruin_mural`·`ruin_yard`(싸움 전) | 돌문을 지나 계단에 들어설 때 2초 페이드인 |
| `bgm_statue` | 석상전 | 끝(터짐)과 함께 1.5초 페이드아웃 |
| `bgm_altar` | `ruin_altar`에 들어갈 때 2.5초 페이드인, 3장 끝 문 밖까지 | 장 끝 카드 직전 1초 페이드아웃(1장과 같게) |
| `sfx_statue_crack` → `sfx_statue_burst` | 지금 코드 그대로(`burst` 태그 시작에 crack, 7번째 프레임 = +500 ms에 burst) | crack은 0.5초에 끝나도록 만듦. burst 파일 시작 = 깨지는 순간 |
| `sfx_statue_slam` | 지금 코드 그대로(석상 공격이 리에트에게 맞을 때) | 파일 시작 = 맞는 순간 |
| `sfx_statue_grind` | 석상이 고개를 들 때(`ch3_yard_1` 다음 연출) | 1.3초 '쿵' = 자세를 잡는 순간 |
| `sfx_statue_bounce` | 공격 카드가 돌에 튕길 때마다(`ch3_statue_bounce`) | 자주 나므로 pitch ±4% 랜덤 권장. 이때 `sfx_hit_enemy`는 생략 |
| `sfx_trial_pass` | 경합 성공 → "시험 {n}/3 통과!" 배너와 함께 | `sfx_parry_success` 대신(또는 −6 dB로 겹침) |
| `sfx_door_insert` → `sfx_door_roll` | 큰 빈 패가 홈에 들어갈 때 insert, 돌문이 떨리기 시작할 때 roll | roll 0.8초부터 굴러감, 3.3초 다 열림 |
| `sfx_rune_glow` | 뿌리 문양을 찾았을 때 / 각인석이 하나씩 켜질 때(계단은 −6~−8 dB) | |
| `sfx_mural_read` | 벽화를 조사할 때 | |
| `sfx_chain_hook` | 「사슬 걸기」 카드 발동 | 0.16초 '철컥' = 걸리는 프레임. 애니가 정해지면 맞춤 |
| `sfx_deft_parry` | 「흘려받기」가 결 하나를 흘려보낼 때 | 파일 시작 = 받는 순간 |
- 스펙 추가 요청(메인, `ASSET_SPEC.md` 6절): 사용자가 고른 것만(최대 BGM 4 + 앰비언스 2 + SFX 12).

## 2장 보스 2막 · 쳐내기 · UI 효과음 (2026-11-27, 메인 요청)
메인이 지금 대체 소리로 쓰는 9개를 정해진 이름 그대로 만들었다. 받아 둔 CC0만 겹쳤고(새 다운로드·비용 없음), 측정 검사(`analyze.py`)를 모두 통과했다. 레시피는 `cc0_assets.py`의 "ch2 boss · deflect · ui (2026-11-27)" 블록에 있다.

| 파일 | 대신하던 소리 | 재료·내용 | 길이(s) | 최고점(s) | 목표/측정 LUFS-M | TP | 고음 |
|---|---|---|---:|---:|---|---:|---:|
| `sfx_boss_wind` | `sfx_card_place` | '끼-릭' 톱니 걸림 5번(rubberduck `lock_01`+`lock_03`)이 점점 빨라지고 높아짐(0.10→0.73초) + 녹슨 축 삐걱(Kenney `creak3/1`) + 쇠 긁힘, **0.86초에 무거운 쇠가 '덜컥' 걸림**(`metalPot3` ×0.6) | 1.45 | 0.86 | −20 / −20.0 | −11.5 | −15.2 |
| `sfx_boss_down` | `sfx_foe_down` | 무거운 쇠 몸통 '쿠웅'(`impactMetal_heavy_001` ×0.7 + 저음) + 마지막 신음(`creature_die_01`) → 0.14초 판금 → **0.55초 바닥에 한 번 더 '쾅'** → 부품 굴러 떨어짐 '달그락'(`metal_01/02`, `metalPot3`) → 1.2초 톱니 '끼릭' 멈춤. 잔향 2초 | 3.36 | 0.02 | −15 / −15.0 | −5.7 | −18.0 |
| `sfx_deflect` | `sfx_parry_success` | 칼날이 돌을 '쨍' 하고 짧고 맑게 튕겨냄(StarNinjas `sword_clash.2` ×1.15) + 유리같은 울림 + 돌 부딪힘(`stones_04`) + 짧은 반짝임. 경합 성공보다 짧고 가벼움 | 0.39 | 0.03 | −18 / −18.0 | −5.5 | −1.4 |
| `sfx_slow_in` | `sfx_parry` | 숨 들이쉬듯 0.3초 '스으읍' 차오름(휘두르기·저음을 거꾸로) → 시간이 늘어지듯 낮게 내려가는 '우웅'(금속 울림 재생 속도 0.6→0.35) | 1.16 | 0.45 | −20 / −20.0 | −11.4 | −16.0 |
| `sfx_key_miss` | `sfx_clash_fail` | 둔하게 막히는 '퉁'(`impactSoft_medium_000`) + 짧은 실패음(`error_004`) + 먹먹한 칼 소리. 경합 실패(긁힘 0.8초)보다 짧고 작음 | 0.25 | 0.01 | −21 / −21.0 | −1.4 | −15.4 |
| `sfx_stamp` | `sfx_guard` | 책상 위 의뢰서에 도장 '쿵'(`impactWood_medium_001`) + 고무 눌림 + 종이(`bookPlace1`) + 0.2초 손잡이 '딸깍'(아주 작게) | 0.53 | 0.00 | −20 / −20.0 | −2.0 | −18.5 |
| `sfx_ui_equip` | `sfx_ui_click` | 버클·쇠고리 '찰칵'(Kenney `metalClick` + Vehicle `belt-buckle-04`) + 가죽 끈(`handleSmallLeather`) | 0.25 | 0.08 | −24 / −24.0 | −3.8 | −11.6 |
| `sfx_ui_error` | `sfx_card_return` | 낮은 '붑' 거절음 2겹(Kenney `error_006` 0.25초 + `error_001`) | 0.22 | 0.08 | −24 / −24.0 | −11.5 | −25.0 |
| `sfx_ui_tab` | `sfx_ui_click` | 가벼운 스위치 '탁'(Kenney UI `switch7`) + 아주 작은 종이 넘김(`bookFlip1`) | 0.18 | 0.03 | −27 / −27.0 | −3.4 | −12.7 |

### 재생 방법 제안 (메인 코드)
| 소리 | 언제 | 메모 |
|---|---|---|
| `sfx_boss_wind` | 다음 턴 큰 물기 예고가 뜰 때 1번 | 마지막 '덜컥'이 0.86초. 예고 아이콘이 확정되는 순간에 맞추려면 그만큼 먼저 재생 |
| `sfx_boss_down` | 보스 HP 0 → 쓰러짐 연출 시작(월드 슬로 시작)에 1번 | 0.55초 두 번째 '쾅', 꼬리 약 3초. 보스 곡은 같은 순간 1.5초 페이드아웃 권장. 슬로 중 pitch를 낮추지 말 것(이미 낮춤) |
| `sfx_slow_in` → `sfx_deflect` | 돌이 날아들어 슬로가 시작될 때 slow_in, 칼로 쳐내는 순간 deflect | slow_in 최고점 0.45초. deflect는 파일 시작 = '쨍'(최고점 0.03초) |
| `sfx_key_miss` | 경합 중 틀린 키를 누를 때마다 | 연속 입력 시 120 ms 안 겹침 생략 권장. 경합 전체 실패는 계속 `sfx_clash_fail` |
| `sfx_stamp` | 모아가 '접수'·출근 도장을 찍는 순간(`ch2_moa_accept_1`, `ch2_report_5/10`, `sq2_vine_done_1`) | 파일 시작 = '쿵' |
| `sfx_ui_equip` | 장비를 끼울 때(벗을 때도 같은 소리, pitch −5% 권장) | |
| `sfx_ui_error` | 할 수 없는 행동(장비 칸 안 맞음, 은화 부족 외의 거절 등) | 가게 은화 부족은 계속 `sfx_buy_fail` |
| `sfx_ui_tab` | 가방·장비·덱 탭을 바꿀 때 | 같은 탭 다시 누르면 생략 |
- 미리듣기 ⑩ 칸: "보스 2막"(보스 곡 + 톱니 감기 → 큰 물기 → 패링 → 투석 → 슬로 → 쳐냄 → 경합 키 2번 → 틀린 키 → 쓰러짐) / "의뢰·가방"(대화 → 도장 → 탭 ×3 → 장비 → 거절 → 탭).
- 스펙 추가 요청(메인, `ASSET_SPEC.md` 6절): 위 SFX 9개.

## 타이틀·메뉴 · 1장 끝 · 무리 전투 · 2장 준비 (2026-11-26, 메인 요청)
새로 받은 파일과 비용은 없다. 효과음은 받아 둔 CC0를 겹쳐 만들었고(장 끝 카드만 합성), 배경음 3곡은 원곡을 합성했다(`make_field_bgm.py`의 `bgm_title()`·`bgm_ruin_field()`·`bgm_boss()`). 이름이 겹치는 기존 소리는 없었다. 측정 검사를 모두 통과했다.

### 배경음 (`Assets/Audio/BGM/`, OGG 스테레오 루프)
| 파일 | 길이 | 내용 | 측정 |
|---|---|---|---|
| `bgm_title.ogg` | **72.000 s** | 타이틀. D단조 80 BPM, 24마디. 하프 분산화음과 태엽 틱(게임의 '출근' 모티프)으로 열고 → 호른이 테마, 플루트가 답함 → 현악·피들·팀파니로 부풂 → 다시 태엽 틱으로 → 처음으로. 화음 일치 0.89 | −18 LUFS, TP −5.5, 이음새 0.05/0.03 |
| `bgm_ruin_field.ogg` | **85.333 s** | 2장 옛 회랑. D단조에 E♭(프리지안)을 섞은 90 BPM, 32마디. 태엽 탈진기 틱과 2마디마다 낡은 톱니 '덜컹'(D음)이 박자가 되고, 살짝 어긋난 오르골 벨(고장 난 기계 느낌), 멀리서 오카리나, 낮은 드론. 숲 필드곡보다 어둡고 기계적. 화음 일치 0.87 | −19 LUFS, TP −4.3, 이음새 0.01/0.02 |
| `bgm_boss.ogg` | **54.857 s** | 2장 보스 '녹슨 이빨'. C단조 140 BPM, 32마디. 현악 말발굽 리듬·타이코(마디 근음에 맞춤)·스네어, 호른 테마 → 피들 리드 + 호른 찌르기 → 프리지안 D♭ 브레이크다운(녹슨 톱니 쇳소리, 팀파니 롤, 라이저) → 테마 머리 복귀. 화음 일치 0.75 | **−17 LUFS**(일반 전투곡보다 1 dB 크게), TP −2.9, 이음새 0.04/0.17 |
- `bgm_ruin_field`는 첫 박의 시작음이 파일 경계와 겹치지 않게 반복 구간을 30 ms 돌려 두었다(이음새 고음 검사 통과용, 들리는 차이 없음).

### 효과음 (`Assets/Audio/SFX/`, 13개)
| 파일 | 재료 | 길이(s) | 최고점(s) | 목표/측정 LUFS-M | TP |
|---|---|---:|---:|---|---:|
| `sfx_menu_move` | Kenney `select_002` — 아주 짧은 '톡' | 0.04 | 0.00 | −29 / −29.0 | −7.2 |
| `sfx_menu_select` | Kenney `confirmation_001` + `tick_004` — '딸깍' + 따뜻한 확인음 | 0.29 | 0.01 | −24 / −24.0 | −14.0 |
| `sfx_pause_open` | 태엽이 멈추는 금속 '딸칵'(rubberduck `lock_03`) + 올라가는 '슉'(`maximize_002`) | 0.27 | 0.15 | −25 / −25.0 | −15.8 |
| `sfx_pause_close` | 내려가는 '슉'(`minimize_002`) + '딸칵' | 0.35 | 0.03 | −25 / −25.0 | −18.0 |
| `sfx_helda_step` | 낮은 나무 마루 발소리(`footstep_wood_000` ×0.9) + 무거운 나무 '쿵' + 검·버클 '찰'(아주 작게) | 0.25 | 0.00 | −24 / −24.0 | −4.9 |
| `sfx_chapter_end` | **합성**: 하프가 D장조로 올라가고 벨·패드가 가라앉은 뒤 시계 '똑, 딱'(내일도 출근) | 4.95(뒤 1초 잔향) | 0.54 | −18 / −18.0 | −10.1 |
| `sfx_foe_down` | 둔탁하게 쓰러짐(`impactSoft_heavy_002`) + 짧은 신음(rubberduck `creature_hurt_01`) + 풀 바스락. 징글 없음 | 0.52 | 0.01 | −21 / −21.0 | −6.3 |
| `sfx_sling_throw` | 투석끈을 '휭휭' 두 번 돌리고(artisticdude `swing2`) **0.28초에 '휙' 놓음** → 0.36~0.6초 덩굴 감은 돌이 '휘리릭' 다가옴 + 돌 달그락 *(11-26 FX 1-18 타이밍에 맞춤)* | 0.62 | 0.28 | −22 / −22.0 | −3.5 |
| `sfx_sling_hit` | 돌 '딱'(rubberduck `stones_04`) + 둔탁한 타격 + 부스러기 — 칼 타격과 구분 | 0.51 | 0.03 | −20 / −20.3 | −1.1 |
| `sfx_boss_roar` | 낮춘 포효 두 겹(rubberduck `creature_roar_03/02`) + 거인 으르렁(artisticdude `giant1`) + 저음 + 녹슨 톱니 긁힘, 긴 잔향 | 1.58 | 0.34 | −15 / −15.0 | −5.8 |
| `sfx_boss_bite` | 크게 벌리는 바람(최고점 0.2초) → **0.2초에** 쇠 턱 '철컥' + 판금 + 으르렁 + 저음 폭발 + 녹슨 냄비 울림 | 1.37 | 0.20 | −15 / −15.0 | −6.2 |
| `sfx_card_get` | 0.15초 카드가 올라오는 '스윽' → **0.36초 뒤집힘**(`card-fan-1`) → **0.45초 금빛 번쩍**과 함께 마법음 + 올라가는 반짝임 3번 *(11-26 FX 1-18 타이밍)* | 1.63 | 0.45 | −19 / −19.0 | −5.9 |
| `sfx_rune` | 룬 원이 도는 동안 차오르는 울림 → **0.18초 칼날에 '칭' 찍힘**(정 + 종) → 0.24~0.39초 새김 줄 긋는 '스륵' + 낮은 마법 공명. `sfx_buff`와 구분 *(11-26 FX 1-18 `fx_rune` 4번째 프레임에 맞춤)* | 1.98 | 0.19 | −20 / −20.0 | −6.2 |

### 재생 방법 제안 (메인 코드)
| 소리 | 언제 | 메모 |
|---|---|---|
| `bgm_title` | 타이틀 화면. 새로 시작 → 꿈 장면으로 갈 때 1.5초 페이드아웃 → `bgm_dream` | |
| `sfx_menu_move` / `sfx_menu_select` | 타이틀·일시정지 메뉴에서 줄 옮김 / 고름 | 옮김은 같은 줄 반복 시 생략 |
| `sfx_pause_open` / `_close` | 일시정지(Esc) 열고 닫을 때 | 덱 메뉴(`sfx_menu_open/close`, 책 소리)와 구분됨. 열려 있는 동안 BGM −6 dB 권장 |
| `sfx_helda_step` | 헬다가 걸어 나오는 연출에서 한 걸음마다(약 0.6초 간격, 느리고 무겁게) | pitch ±2%, 볼륨 −1~0 dB 랜덤 |
| `sfx_chapter_end` | 장 끝 카드가 뜨는 순간 1번. 직전에 BGM 1초 페이드아웃 | 0.54초가 가장 크게 열리는 순간, 3.0·3.35초에 시계 '똑, 딱' |
| `sfx_foe_down` | 여러 마리 전투에서 **마지막이 아닌** 적이 쓰러질 때 | 마지막 적은 기존 흐름(BGM 페이드 → `sfx_victory`) |
| `sfx_sling_throw` → `sfx_sling_hit` | 투석 고블린 `attack` 애니 시작에 throw(파일 0.28초 = 임시 던지는 프레임 5번째 280 ms) → 돌이 닿는 순간(던짐 +300 ms) hit | 던지는 프레임이 그림으로 확정되면 맞춰 다시 조정 |
| `sfx_boss_roar` | 녹슨 이빨 등장 연출. 회랑 곡 0.6초 페이드아웃과 함께, 포효가 끝나갈 때(+1.1초) 보스 곡 시작 | |
| `sfx_boss_bite` | 녹슨 이빨 큰 공격 애니 시작에 재생 | 파일 0.2초 = 턱이 닫히는 순간(타격 프레임에 맞추거나 애니에 맞게 알려 주면 조정) |
| `sfx_card_get` | `fx_card_get` 연출 시작(화면 어두워지는 0 ms)에 1번 | FX 1-18: 350 ms 뒤집힘, 450 ms 번쩍 |
| `sfx_rune` | 룬 각인 카드 발동, `fx_rune`과 같은 순간(`buff` 애니 2번째 = 80 ms) | `rune` 카드만 이 소리, `hone`은 계속 `sfx_buff` |
- 미리듣기 ⑨ 칸: 타이틀·메뉴 / 1장 끝 / 무리 전투 / 2장 회랑·보스 순서로 들을 수 있다.
- 스펙 추가 요청(메인, `ASSET_SPEC.md` 6절): 위 BGM 3 + SFX 13.

## 꿈·집·가게·꾸미기 소리 (2026-11-25, 메인 요청 — `Docs/CH1_PLAN.md` 5절)
새로 받은 파일과 비용은 없다. 효과음은 받아 둔 CC0를 겹쳐 만들었고, 배경음 2곡은 원곡을 합성했다(`make_field_bgm.py`의 `bgm_home()`·`bgm_dream()`). 측정 검사를 모두 통과했다.

### 배경음 (`Assets/Audio/BGM/`, OGG 스테레오 루프)
| 파일 | 길이 | 내용 | 측정 |
|---|---|---|---|
| `bgm_home.ogg` | **109.714 s**(4,838,400 샘플) | "리에트의 집". D장조 70 BPM 32마디, 북 없음. 하프 분산화음 + 부드러운 현악 패드 + 벽시계 '똑딱'(아주 작게) → 오르골 테마 → 오카리나와 오르골 응답 → 오르골을 한 옥타브 낮춰 마무리 → 처음으로. 마디별 화음 일치 0.86 | **−20 LUFS**(마을보다 1 dB 조용), TP −6.4, 이음새 0.12/0.17 |
| `bgm_dream.ogg` | **48.000 s** | "꿈". 박자 없는 루프. 낮은 A(55 Hz) 드론 + 맥놀이 + 삼전음(E♭), 단2도로 비벼지는 A3-B♭3-E4 화음이 천천히 숨 쉬듯 부풂, 6초마다 숨소리, 아무것도 없는 데서 거꾸로 차오르는 종(A4·E♭5, 12초 간격), 1.6초마다 희미한 심장 소리 | **−21 LUFS**, TP −8.1, 이음새 0.38/0.23, 스펙트럼 중심 92 Hz(낮게 깔림) |
- 꿈 배경음은 저음 위주라 노트북 스피커에서는 작게 들릴 수 있다. 헤드폰·스피커 둘 다로 들어 보길 권한다.

### 효과음 (`Assets/Audio/SFX/`, 13개)
| 파일 | 재료(CC0) | 길이(s) | 최고점(s) | 목표/측정 LUFS-M | TP |
|---|---|---:|---:|---|---:|
| `sfx_door` | Kenney 문 열림(`doorOpen_1`) → 0.55초에 닫힘(`doorClose_2`) | 1.12 | 0.20 | −22 / −22.0 | −7.3 |
| `sfx_sleep` | 이불 바스락(`cloth3`) → 0.35초 회복 마법음(JaggedStone `magical_3`) → 반짝임 | 2.34 | 0.79 | −21 / −21.0 | −15.0 |
| `sfx_wake` | 0.6초 동안 거꾸로 차오르는 마법음(`magical_7` 역재생) → 0.6초에 유리 '팅' + 이불(몸을 일으킴) | 1.49 | 0.61 | −21 / −21.0 | −6.8 |
| `sfx_furn_pick` | 스치는 천(`cloth4`) + 가벼운 나무 '톡'(`impactWood_light_001`) | 0.38 | 0.03 | −24 / −24.0 | −4.4 |
| `sfx_furn_place` | 묵직한 나무 '쿵'(`impactWood_medium_000`) + 마룻바닥 울림(`impactPlank_medium_000`) | 0.40 | 0.00 | −22 / −22.0 | −3.5 |
| `sfx_furn_rotate` | 나무 끌림(rubberduck `wood_02`) + 짧은 삐걱(`creak2`) + 0.18초 '톡' | 0.33 | 0.01 | −24 / −24.0 | −1.8 |
| `sfx_furn_bad` | 둔탁한 '퉁'(`impactSoft_medium_000`) + 낮은 오류음(`error_004`) | 0.12 | 0.01 | −24 / −24.0 | −6.8 |
| `sfx_buy` | 동전(`item_coins_03`) + 계산대 '착'(`chip-lay-1`) + 0.12초 확인음(`confirmation_003`) | 0.46 | 0.13 | −21 / −21.0 | −11.5 |
| `sfx_buy_fail` | 오류음(`error_003`) + 아주 작은 동전 한 닢 | 0.38 | 0.06 | −23 / −23.0 | −10.1 |
| `sfx_target` | 또렷한 '틱'(`select_001`) + 아주 짧은 칼날 반짝임(StarNinjas `sword_clash.2` ×1.6) | 0.11 | 0.00 | −24 / −24.0 | −3.1 |
| `sfx_tip` | 짧은 종이 넘김(`bookFlip3`) | 0.23 | 0.04 | −27 / −27.0 | −3.3 |
| `sfx_pick` | 물건 집기(rubberduck `item_misc_01`) + 작은 '퐁'(artisticdude `bubble2`) | 0.36 | 0.01 | −23 / −23.0 | −3.5 |
| `sfx_side_done` | 오르는 피치카토(`PIZZI15`, +4.9반음) + 반짝임 — 본 의뢰 달성(`sfx_quest_done`)보다 작고 짧게 | 0.79 | 0.13 | −20 / −20.0 | −13.2 |

### 재생 방법 제안 (메인 코드)
| 소리 | 언제 | 메모 |
|---|---|---|
| `bgm_dream` | 새 게임 → 꿈 장면(검은 화면 + 글) 동안 1.5초 페이드인 | 글 넘김에 `sfx_tip`을 써도 어울림 |
| `sfx_wake` | 꿈 → 침대 전환 순간. 동시에 `bgm_dream` 1.2초 페이드아웃 | 파일 0.6초가 '번쩍 깨는' 순간 → 화면 밝아짐을 여기에 맞추면 좋음 |
| `bgm_home` | 깨어남 +1.2초부터 2초 페이드인. 집 안에 있는 동안 | 집 ↔ 모른힐: `sfx_door` + 0.6초 페이드아웃 → 상대 곡 1.5초 페이드인 |
| `sfx_door` | 집 출구 칸에 들어가 화면이 바뀔 때 1번 | 들어올 때·나갈 때 같은 소리 |
| `sfx_sleep` | 침대에서 쉬기 → HP 가득 | 화면 어두워짐 → 밝아짐(약 2초)과 함께 |
| `sfx_furn_pick` / `_place` / `_rotate` / `_bad` | 꾸미기: 집기 / 놓기 / R 돌리기 / 막힌 칸에 놓으려 할 때 | `_bad`는 같은 칸 연타 시 0.2초 간격 제한 |
| `sfx_buy` / `sfx_buy_fail` | 가게에서 사기 성공 / 은화 모자람 | 성공 뒤 은화 수치가 줄어드는 연출과 같이 |
| `sfx_target` | 전투에서 적을 눌러 지목을 바꿀 때 | 같은 적 다시 누르면 생략 |
| `sfx_tip` | 튜토리얼 안내 상자를 넘길 때(클릭/Space) | |
| `sfx_pick` | 숲에서 버섯·상자 내용물 줍기 | 상자 자체는 `sfx_chest_open`, 은화는 `sfx_silver` |
| `sfx_side_done` | 곁가지 의뢰(토르벤·미나) 끝 | 보상 가구·카드를 받을 때 |
- 미리듣기 ⑧ "꿈·집·가게" 칸에서 세 장면(꿈 → 집 → 출근, 집 꾸미기, 가게·줍기·지목)을 이 순서대로 들을 수 있다.
- 스펙 추가 요청(메인, `ASSET_SPEC.md` 6절): 위 BGM 2 + SFX 13.

## 1장 「출근」 필드·마을 소리 (2026-11-24, 메인 요청 — `Docs/CH1_PLAN.md` C6)
새로 받은 파일은 없다. 효과음은 이미 받아 둔 CC0를 쓰고(대사 글자음만 합성), 배경음 2곡은 합성 툴킷으로 **원곡**을 작곡했다. 받아 둔 CC0 곡은 전부 전투곡이라 마을·탐험에 맞는 게 없었다. CC0 대안은 아래 "허락이 필요한 것"에 목록만 있다.

### 배경음 (`Assets/Audio/BGM/`, OGG 스테레오 루프, −19 LUFS = 전투곡보다 1 dB 작게)
| 파일 | 길이 | 내용 | 측정 |
|---|---|---|---|
| `bgm_village.ogg` | **68.571 s**(3,024,000 샘플) | "모른힐의 아침". F장조 **3/4 왈츠**, 105 BPM, 40마디. 인트로(류트 분산화음 + 글로켄슈필) → A 플루트 테마(쿵-짝-짝 반주) → A′(현악 패드) → B 브리지(D단조, 피들·하프·벨 + **길드 시계 '똑딱'**) → A2(플루트 + 피들 옥타브, 셰이커) → 끝맺음 → 처음으로. 북은 거의 없이 한가하게 | −19.0 LUFS, TP −6.1, 이음새 0.08/0.02, 마디별 화음 일치 0.87 |
| `bgm_forest_field.ogg` | **91.429 s**(4,032,000 샘플) | "안개 숲". **E 도리안**, 84 BPM, 32마디. A 하프 아르페지오 + 느린 현악 패드 → B 벨 테마 → C 메아리치는 오카리나 + 심장박동 같은 프레임 드럼 → D 얇아지며 먼 시계 틱 → 처음으로. 전투곡(A단조 126 BPM, 타이코)과 확실히 다르게 잔잔하고 조금 신비롭게 | −19.0 LUFS, TP −5.6, 이음새 0.12/0.02, 화음 일치 0.89 |
- 숲 필드에서는 `amb_forest`를 함께 깐다(Ambient −6 dB). 마을에서는 앰비언스 없이 시작하길 권한다(마을 앰비언스가 필요하면 말해 주세요).
- 스크립트는 `AudioSource/make_field_bgm.py`이고, `render_all.py`가 다시 만든다.

### 효과음 (`Assets/Audio/SFX/`, WAV 44.1k/16bit/모노, 18개)
| 파일 | 재료(전부 CC0, 글자음만 합성) | 길이(s) | 목표 / 측정 LUFS-M | TP |
|---|---|---:|---|---:|
| `sfx_step_grass_01..03` | Kenney `footstep_grass_000/003/004`, 0.22초로 짧게 | 0.22 | −31 / −31.0 | −8.6 ~ −9.3 |
| `sfx_step_stone_01..03` | Kenney `footstep_concrete_001/002/004` + 부츠 자갈 질감(`footstep00/01`, −7 dB) | 0.12 | −31 / −31.0 | −11.5 ~ −12.4 |
| `sfx_talk_blip` | **합성**: 25% 펄스 + 사인 '삑', 660 Hz, 45 ms | 0.06 | −30 / −30.0 | −13.3 |
| `sfx_quest_accept` | 의뢰서 펼침(`bookOpen`) + 0.08초에 짧게 오르는 피치카토(`PIZZI16`) | 0.53 | −21 / −21.0 | −12.3 |
| `sfx_quest_done` | 크게 오르는 피치카토(`PIZZI04`, +9반음) + 작은 반짝임 | 0.54 | −19 / −19.0 | −9.7 |
| `sfx_quest_report` | 책상에 '탁'(`bookPlace3`) + 오르는 피치카토(`PIZZI10`) | 0.90 | −20 / −20.0 | −6.7 |
| `sfx_silver` | 동전(`item_coins_01`) + 쥐는 소리(`handleCoins2`) | 0.35 | −22 / −22.3 | −1.1 |
| `sfx_chest_open` | 자물쇠 '딸깍'(`lock_02`) → 뚜껑 삐걱(`creak1`) → 반짝임 | 0.73 | −20 / −20.0 | −1.1 |
| `sfx_encounter` | 강철 울림을 거꾸로(0.38초 동안 커짐) → 0.38초에 타격 징글(`HIT10`) + 무거운 금속 + 저음 '쾅' + 반짝임 | 1.67 | −16 / −16.0 | −6.2 |
| `sfx_menu_open` / `sfx_menu_close` | 책 펼침/덮음 + 위로/아래로 작은 '슉'(`maximize_001`/`minimize_001`) | 0.26 / 0.25 | −24 / −24 | −18.3 / −7.4 |
| `sfx_deck_add` / `sfx_deck_remove` | 카드 슬라이드(`card-slide-5`/`-6`) + 0.1초에 '똥'(플럭, 빼기는 낮게) | 0.31 / 0.30 | −25 / −25.0 | −3.0 / −5.4 |
| `sfx_area_enter` | 점점 커지는 맑은 울림(거꾸로 재생) → 0.45초에 부드러운 마법음 + 유리 '팅' | 1.13 | −23 / −23.0 | −17.0 |
- 발소리·글자음은 자주 나는 소리라 작게 잡았다(−30~−31). 배틀 카드 소리(`sfx_card_*`)와 덱 편집 소리(`sfx_deck_*`)는 재료를 달리해서 구분된다.
- 측정 검사 통과(`report/analyze_log.txt`). 고음 경고는 동전·상자·카드 슬라이드 같은 녹음의 성격이다.

### 재생 방법 제안 (메인 코드)
| 소리 | 언제 | 권장 |
|---|---|---|
| `sfx_step_*` | 발이 땅에 닿는 애니 프레임마다(걷기 약 0.33초 간격) | 바닥 타일 종류로 잔디/돌 선택, 3개 랜덤 + pitch ±4% + 볼륨 −2~0 dB |
| `sfx_talk_blip` | 글자가 찍힐 때 **2~3글자마다 1번**(공백·문장부호 건너뜀) | pitch ±6% 랜덤. 화자마다 기본 pitch를 바꾸면 목소리 구분(리에트 0.95, 모아 1.1, 도윈 1.2, 헬다 0.8 등) |
| `sfx_quest_accept` / `_done` / `_report` | 게시판 수락 / 3마리째 처치 직후(승리 징글 끝난 뒤) / 길드 보고 | `_report` 바로 뒤에 `sfx_silver`(+0.8초) |
| `sfx_silver` | 은화를 얻을 때 | 여러 번이면 120 ms 간격 최대 3번 |
| `sfx_chest_open` | 상자 열 때 | 내용물 표시와 함께 `sfx_silver` 등 |
| `sfx_menu_open/close` | Tab(덱 인벤토리) 열고 닫을 때 | |
| `sfx_deck_add/remove` | 카드를 덱에 넣고 뺄 때 | 연타는 60 ms 간격 제한 |
| `sfx_area_enter` | 지역 이름이 뜨기 시작할 때 | 파일 0.45초 지점이 이름이 또렷해지는 순간 |
| `sfx_encounter` | 적과 닿는 순간 | 아래 전환 표 참고 |

### 필드 ↔ 전투 전환 (페이드 제안)
| 순간 | 소리 | 길이 |
|---|---|---|
| 적과 닿음(0 ms) | `sfx_encounter` 재생 + **필드곡 0.4초 페이드아웃**(재생 위치 저장) | 0.4 s |
| +0.6 s(징글 '쾅'이 0.38 s → 전투 화면 전환 중) | 전투곡 `bgm_forest_battle` 시작, 0.15초 페이드인 | 0.15 s |
| 전투 중 | `amb_forest`는 그대로 두되 −4 dB 낮춤(전투에 집중) | 1 s로 내림 |
| 승리 | 기존대로 전투곡 0.5초 페이드아웃 → `sfx_victory` | 0.5 s |
| 의뢰 마지막 적이었다면 | 승리 징글 끝(약 1.0 s) +0.3 s에 `sfx_quest_done` | |
| 필드 복귀 | 징글이 끝나고 0.5초 뒤 **필드곡을 저장한 위치부터 1.5초 페이드인**, 앰비언스 원래대로 | 1.5 s |
| 패배 | 기존대로(전투곡 0.5 s 페이드아웃 → `sfx_defeat`), 다시하기 때 필드곡 처음부터 1.0 s 페이드인 | |
| 마을 ↔ 숲 출구 | 두 필드곡 **2.0초 크로스페이드** + `amb_forest` 2.0 s 페이드인/아웃 + `sfx_area_enter` | 2.0 s |
| 대화창 | 배경음 그대로(덕킹 없음 — 글자음이 작아서 필요 없음) | |
- 필드곡을 전투 뒤에 처음부터 다시 틀면 같은 도입부가 반복돼 지루하다. 그래서 **재생 위치를 저장했다가 이어서 트는 것**을 권한다(Unity `AudioSource.time`).
- 미리듣기 ⑦ "숲 → 전투 → 복귀" 버튼이 이 표대로 이어서 들려준다.

### 스펙 추가 요청 (메인, `ASSET_SPEC.md` 6절)
- BGM: `bgm_village`, `bgm_forest_field`
- SFX: `sfx_step_grass_01..03`, `sfx_step_stone_01..03`, `sfx_talk_blip`, `sfx_quest_accept`, `sfx_quest_done`, `sfx_quest_report`, `sfx_silver`, `sfx_chest_open`, `sfx_encounter`, `sfx_menu_open`, `sfx_menu_close`, `sfx_deck_add`, `sfx_deck_remove`, `sfx_area_enter`
- (v2에서 만든 것도 아직 스펙에 없음: `sfx_arcane_charge`, `sfx_arcane_wave`, `sfx_shuffle`, `sfx_discard`)

### 허락이 필요한 것 — CC0 대안 배경음 (받지 않음, 목록만)
지금 들어간 두 곡은 원곡 합성이다. 전투곡처럼 CC0 녹음 곡으로 바꾸고 싶으면 아래에서 고르면 된다. 각 페이지 License 칸에서 CC0를 확인했고(2026-11-24), 길이는 받은 뒤 잰다.

| 용도 | 곡 | 만든 사람 | 받을 파일 · 크기 | 메모 |
|---|---|---|---|---|
| 마을 | [Town Theme RPG](https://opengameart.org/content/town-theme-rpg) | cynicmusic | `TownTheme.mp3` 1.3 MB | 하프·리코더, 잔잔한 RPG 마을곡 |
| 마을 | [Hot Springs Town](https://opengameart.org/node/155383) | Kistol | `hot_spring_town_1.ogg` 4.4 MB | 아늑·잔잔, "거의 끊김 없이 반복" |
| 마을 | [Castle Town](https://opengameart.org/node/82991) | Will Carpenter | `Castle_Town.zip` 0.75 MB | 짧은 마을곡, 여러 번 반복용 |
| 마을 | [Peaceful Town](https://opengameart.org/node/131208) | ARoachIFoundOnMyPillow | `peacful_town.ogg` 2.4 MB | MIDI로 만든 곡 |
| 마을·숲 | [Fort Fairy](https://opengameart.org/node/155893) | iamoneabe | `fort_fairy_0.mp3` 5.5 MB | 몽환적인 숲 요정 마을 느낌, 반복 2번 들어 있음 |
| 숲 | [Cathedral in the forest (ambient loop)](https://opengameart.org/content/cathedral-in-the-forest-ambient-loop) | congusbongus | `forest_2_0.ogg` 2.9 MB | 패드·벨 앰비언트 루프, 신비로움 |
| 숲 | [Ukulele Forest (Beginning, Loop and End)](https://opengameart.org/node/123981) | StarNinjas | `forest_loop.ogg` 0.11 MB(+시작·끝) | 가볍고 밝은 숲 |
| 숲 | [Flowerbed Fields [Loop]](https://opengameart.org/content/flowerbed-fields-loop) | Zane Little Music | `flowerbed_fields.ogg` 1.7 MB | 들판·숲 탐험 루프 |
| 숲 | [Forest Exploration](https://opengameart.org/node/136308) | Tsorthan Grove | `forest_exploration_loop.flac` 17.5 MB | 페이지 표시는 CC0(검색 요약에는 CC-BY로 나온 적 있음 → 받기 전 다시 확인) |
- 제외(CC0 아님): Indie Meditations(CC-BY 4.0), RPG village theme(CC-BY 4.0), Squirrel Village(CC-BY 4.0), InspectorJ "In Tranquil Spring"·"Market on the Sea"(CC-BY 3.0).
- 추천 묶음: 마을 3곡(Town Theme RPG, Hot Springs Town, Castle Town) + 숲 3곡(Cathedral in the forest, Ukulele Forest, Flowerbed Fields)으로 합계 약 11 MB다. 받으면 전투곡 때처럼 루프 손보기, −19 LUFS 맞춤, 이음새 검사를 거쳐 비교 칸에 넣는다.

## 메인 세션이 알아야 할 바뀐 점 (합성 → CC0)
- 파일 이름·폴더·형식은 같다. Unity는 내용이 바뀐 파일을 다시 임포트하기만 하면 된다(`.meta`는 그대로).
- **재생 시점 표(아래)는 그대로 유효하다.** 베기 0.17초, 고블린 공격 0.27초, 마력 베기 0.30초, 반격 타격 0.15초는 CC0 파일에서도 최고점을 그 시각에 맞춰 두었다.
- 사슬 두 소리는 CC0 원음이다. 그래서 합성 때처럼 '꽂힘 0.12초 / 찌르기 0.12초' 지점이 따로 있지 않다. 재생 시점(0ms / 120ms)은 그대로 두면 된다.
- 승리·패배 징글이 짧아졌다(약 1초, Kenney 피치카토 징글). 이전 합성은 3초였다.
- `bgm_forest_battle`은 153.59초, `amb_forest`는 44.74초 루프다(이전 76.19초 / 60초).
- `sfx_ui_click`은 −29 LUFS-M으로 이전보다 3 dB 작다. 클릭 전체가 순간 피크라서 피크 상한 안에서는 이게 최대다.
- 경합 키 6개는 −22.0 → −19.4 LUFS-M으로 올라간다. 이전 사다리보다 약 1 dB 작은데, 6번 키가 피크 한계에 걸리기 때문이다.

## 게임 파일 목록 — SFX (`Assets/Audio/SFX/`, 우선순위 순)
"최고점"은 파일 시작부터 가장 큰 10 ms 구간까지의 시간(초)이다. "고음"은 5–10 kHz 대역 에너지 비율(dB)이고, 기준은 −18 이하다.

| 파일 | CC0 원본(만든 사람 `파일`) | 길이(s) | 최고점(s) | 목표 / 측정 LUFS-M | TP(dBTP) | 로우패스 | 고음 |
|---|---|---:|---:|---|---:|---|---:|
| `sfx_card_pick` | Kenney `card-slide-1.ogg` | 0.56 | 0.12 | −27.0 / −27.0 | −5.9 | 7k | −18.3 |
| `sfx_card_place` | Kenney `card-place-1.ogg` | 0.68 | 0.16 | −23.0 / −23.3 | −1.2 | 7k | −15.3 |
| `sfx_card_return` | Kenney `card-slide-3.ogg` | 0.60 | 0.09 | −26.0 / −26.0 | −5.5 | 7k | −13.3 |
| `sfx_draw` | Kenney `card-slide-2.ogg` | 0.58 | 0.08 | −26.0 / −26.0 | −6.5 | 7k | −16.8 |
| `sfx_ui_hover` | Kenney `rollover2.ogg` | 0.06 | 0.03 | −33.0 / −33.0 | −6.7 | 7k | −17.8 |
| `sfx_ui_click` | Kenney `click3.ogg` | 0.09 | 0.03 | −29.0 / −29.0 | −1.3 | 7k | −14.0 |
| `sfx_commit` | artisticdude `sword-unsheathe.wav` | 0.38 | 0.17 | −17.0 / −17.0 | −7.2 | 7k | −2.2 |
| `sfx_slash_01` | StarNinjas `sword.1.ogg` | 0.82 | 0.17 | −21.0 / −21.0 | −9.1 | 7k | −5.3 |
| `sfx_slash_02` | StarNinjas `sword.4.ogg` | 0.55 | 0.17 | −21.0 / −21.0 | −10.0 | 7k | −2.0 |
| `sfx_slash_03` | StarNinjas `sword.3.ogg` | 0.60 | 0.19 | −21.0 / −21.0 | −7.3 | 7k | −1.6 |
| `sfx_chain_throw` | rubberduck `chain_01.ogg` | 0.40 | 0.17 | −21.0 / −21.0 | −5.1 | 7k | −1.6 |
| `sfx_chain_dash` | rubberduck `chain_03.ogg` | 0.76 | 0.03 | −20.0 / −20.0 | −2.6 | 7k | −0.8 |
| `sfx_arcane` | JaggedStone `magical_2.ogg` | 1.46 | 0.30 | −18.0 / −18.0 | −10.9 | 8k | −18.6 |
| `sfx_buff` | JaggedStone `magical_5.ogg` | 1.44 | 0.26 | −21.0 / −21.0 | −15.8 | 7k | −13.6 |
| `sfx_guard` | Kenney `impactPlate_heavy_000.ogg` | 0.46 | 0.00 | −20.0 / −20.5 | −1.3 | 9k | −25.9 |
| `sfx_heal` | artisticdude `bottle.wav` + JaggedStone `magical_3.ogg`(0.27초, −3 dB) | 2.09 | 0.04 | −21.0 / −21.0 | −7.9 | 9k | −19.9 |
| `sfx_hit_enemy_01` | Kenney `impactPunch_heavy_000.ogg` + `knifeSlice2.ogg`(−6 dB) | 0.55 | 0.04 | −20.0 / −20.0 | −4.7 | 7k | −13.7 |
| `sfx_hit_enemy_02` | Kenney `impactPunch_heavy_001.ogg` + `chop.ogg`(−6 dB) | 0.47 | 0.03 | −20.0 / −20.0 | −4.7 | — | −29.9 |
| `sfx_hit_enemy_03` | Kenney `impactPunch_heavy_003.ogg` + `knifeSlice2.ogg`(×1.08, −6 dB) | 0.44 | 0.03 | −20.0 / −20.0 | −6.0 | 7k | −12.9 |
| `sfx_hit_player_01` | Kenney `impactPunch_heavy_002.ogg`(×0.9, 더 어둡게) | 0.48 | 0.03 | −19.0 / −19.0 | −4.9 | — | −59.0 |
| `sfx_hit_player_02` | Kenney `impactPunch_heavy_004.ogg`(×0.9) | 0.53 | 0.04 | −19.0 / −19.0 | −3.3 | — | −49.3 |
| `sfx_enemy_attack` | StarNinjas `sword.7.ogg`(×0.9, 더 무겁게) | 0.75 | 0.28 | −21.0 / −21.0 | −10.5 | 7k | −1.2 |
| `sfx_parry` | StarNinjas `sword_clash.1.ogg` | 0.88 | 0.01 | −16.0 / −16.0 | −3.9 | 7k | −0.6 |
| `sfx_clash_key_1..6` | StarNinjas `sword_clash.3.ogg`를 +0/+2/+4/+6/+8/+10반음 | 0.77→0.46 | 0.01 | −22.0 → −19.0 / −22.0 → −19.4 | −8.5 ~ −1.1 | 7k | −0.4 ~ −1.8 |
| `sfx_clash_fail` | Vehicle `sword-table-leg-scrape-01.wav`(0.8초로 자름) | 0.78 | 0.28 | −19.0 / −19.0 | −7.4 | 7k | −4.4 |
| `sfx_parry_success` | 앞 0.05초 무음 + StarNinjas `sword_clash.9.ogg` + Kenney `impactBell_heavy_001.ogg`(−5 dB) | 1.71 | 0.06 | −15.0 / −15.0 | −2.9 | 7k | −5.9 |
| `sfx_counter` | StarNinjas `sword.10.ogg`(최고점 0.15초) + 0.15초에 Kenney `impactPunch_heavy_000.ogg`(−3 dB)·`knifeSlice2.ogg`(−8 dB) | 0.95 | 0.15 | −15.0 / −15.0 | −2.7 | 7k | −6.6 |
| `sfx_victory` | Kenney `jingles_PIZZI02.ogg`(음이 올라감) | 0.95 | 0.13 | −16.0 / −16.0 | −9.4 | — | −32.1 |
| `sfx_defeat` | Kenney `jingles_PIZZI01.ogg`(음이 내려감) | 0.99 | 0.59 | −18.0 / −18.0 | −11.8 | — | −33.1 |

- `×0.9`, `×1.08`은 재생 속도로 음 높이를 바꾼 것이다(0.9 = 10% 낮고 조금 길어짐).

## 게임 파일 — BGM·앰비언스 (`Assets/Audio/BGM/`)
| 파일 | CC0 원본 | 길이 | 측정 | 가공 |
|---|---|---|---|---|
| `bgm_forest_battle.ogg` | Heartfelt Battle (Loopable, fantasy, strings/piano/horn) `heartfelt-battle_loop.ogg` | **153.592 s (6,773,407 샘플)** | −18.0 LUFS, TP −3.4 dBTP, 이음새 0.13 / 0.11 | 원본 루프 파일은 시작에 짧은 페이드인이 있어 끝(−0.10)과 처음(−0.003)이 어긋났다. 원래 이음새 비율이 1.39였다. 끝 8 ms를 처음 8 ms에 겹쳐 이어 붙였다(길이 8 ms 줄어듦). 9 kHz 로우패스는 원형 처리해서 이음새를 보존했다. |
| `amb_forest.ogg` | TinyWorlds `Forest_Ambience.mp3` | **44.736 s (1,972,858 샘플)** | −24.1 LUFS, TP −5.6 dBTP, 이음새 0.02 / 0.01 | 48 kHz를 44.1 kHz로 바꿨다(주기 신호 FFT 리샘플이라 이음새 보존). 7 kHz 로우패스는 원형 처리했다. 처음부터 끝까지 고른 숲 녹음이라 루프마다 꺼지는 구간이 없다. 고음은 −15.6 dB로 기준보다 조금 밝다. |

- 이음새 수치는 파일 경계의 샘플 점프를 파일 안 99.9퍼센타일 점프와 비교한 비율이다. 1 미만이면 OK다.

## 재생 시점 (메인 세션 연결용, FX_LOG 1절 기준)
모든 시점은 해당 상태·애니 시작을 0으로 잡은 ms다. **소리는 애니 시작에 재생**한다. 타격 지점은 파일 안에서 맞춰 두었다.

| 상황 | 재생 | 시점 | 비고 |
|---|---|---|---|
| 덱 섞기 | `sfx_shuffle` (v2 신규) | 버린 더미를 덱으로 섞을 때 | 1.26초 |
| 손패 채우기 | `sfx_draw` | 카드 1장마다 60–80ms 간격 | pitch ±5% 랜덤 |
| 버린 더미로 | `sfx_discard` (v2 신규) | 쓴 카드 한 장마다 90ms 간격 | pitch ±4% |
| 카드 집기 / 놓기 / 되돌리기 | `sfx_card_pick` / `sfx_card_place` / `sfx_card_return` | 그 순간 | `card_place`는 `fx_card_place`와 같이 |
| 버튼 호버 / 클릭 | `sfx_ui_hover` / `sfx_ui_click` | 그 순간 | 호버는 같은 버튼에서 반복 금지, 최소 간격 60ms |
| Commit | `sfx_commit` | Space·버튼 순간 | 칼 뽑는 소리 |
| slash | `sfx_slash_01..03` | 애니 0 (최고점 0.17–0.19초) | 180ms(타격)에 `sfx_hit_enemy_*` |
| chain_thrust | `sfx_chain_throw` 0 → `sfx_chain_dash` 120 | | 240ms(·2회 타격 360ms)에 `sfx_hit_enemy_*` |
| arcane_slash (v2) | `sfx_arcane_charge` → `sfx_arcane_wave` → `sfx_arcane` | −120 / +180 / **+300(타격)** | `sfx_arcane`은 이제 명중 폭발(파일 시작 = 폭발). 같은 순간 `sfx_hit_enemy`는 생략 또는 −6 dB |
| hone / rune | `sfx_buff` | 80ms (`fx_buff`와 함께) | |
| guard | `sfx_guard` | 80ms | |
| potion | `sfx_heal` | 애니 0 (병 0초 → 차임 0.27초) | |
| 적 공격 | `sfx_enemy_attack` | `attack` 0 (최고점 0.28초, 타격음 없음) | 280ms에 아래 둘 중 하나 |
| ↳ 패링 | `sfx_parry` | 280 (1-6의 0) | |
| ↳ 피격 | `sfx_hit_player_01..02` | 280 (1-10의 0) | 막기로 피해 0이면 `sfx_guard` + `sfx_hit_player` −8 dB |
| 경합 k번째 키 | `sfx_clash_key_k` | 키 입력 순간 | 번호가 클수록 음이 높고 소리가 큼 |
| 경합 성공(마지막 키) | `sfx_clash_key_N` + `sfx_parry_success` | **같은 순간** | 성공음은 앞 0.05초가 비어 있어 키 소리 바로 뒤에 터진다 |
| 경합 실패 | `sfx_clash_fail` | 틀린 키·시간 초과 순간 | 150ms 뒤 피격음(1-10) |
| Counter | `sfx_counter` | `counter` 0 (타격 0.15초 포함) | 같은 순간 `sfx_hit_enemy`는 **생략**(이미 들어 있음) |
| Victory | `sfx_victory` | 주인공 `victory` 시작(1-12의 630+480+200) | 0.5초 전부터 BGM 페이드아웃 |
| Defeat | `sfx_defeat` | 1-13의 800(화면 어두워질 때) | BGM 0.5초 페이드아웃 |
| 전투 중 계속 | `bgm_forest_battle` + `amb_forest` | Encounter부터 루프 | 승리·패배 뒤 앰비언스는 유지 권장 |

- 변형(`_01..`)은 랜덤으로 고르되 같은 것이 연속되지 않게 한다. pitch 0.97–1.03과 볼륨 −1.5~0 dB 랜덤을 권장한다. 같은 소리의 동시 재생은 최대 3개, 30ms 안에 다시 트리거되면 무시한다.

## 권장 Unity 설정
| 대상 | Load Type | Compression | 기타 |
|---|---|---|---|
| SFX (짧은 모노) | Decompress On Load | ADPCM (UI·카드는 PCM도 OK) | Preload Audio Data, 이미 모노 |
| `bgm_forest_battle` | Streaming | Vorbis Quality 60 | Load In Background, AudioSource `loop = true` |
| `amb_forest` | Compressed In Memory | Vorbis Quality 60 | `loop = true` |

- 루프 파일은 이음새를 검사했다. **MP3로 바꾸지 말 것**(앞뒤 패딩 때문에 이음새가 생긴다).
- `amb_forest`는 스펙대로 `Assets/Audio/BGM/`에 있다. 믹서는 Ambient 그룹으로 보낸다.

## 라우드니스 기준과 권장 믹서 볼륨 (이전과 같음)
| 카테고리 | 파일 레벨 | 권장 믹서 그룹 | 실효 |
|---|---|---|---|
| BGM | −18.0 LUFS (integrated) | **BGM −8 dB** | ≈ −26 LUFS |
| 앰비언스 | −24.1 LUFS | **Ambient −6 dB** | ≈ −30 LUFS |
| SFX | 소리별 목표(위 표, 순간 최대 LUFS-M, 듀얼 모노) | **SFX 0 dB** | 타격 −20 → 음악보다 약 6 LU 위 |

- AudioSource 볼륨은 기본 1.0이다. 스펙의 "피크 −1dBFS"는 상한(트루피크 ≤ −1 dBTP)으로 해석했다.

## CC0 출처·라이선스
모두 **CC0**(퍼블릭 도메인 헌정)다. 크레딧은 의무가 아니지만, 게임 크레딧에 적어 두길 권한다(특히 Kenney는 크레딧을 반긴다).
받기 전에 각 페이지의 License 칸이 CC0인지 확인했고, Kenney는 압축 안 `License.txt`에도 CC0라고 적혀 있다. 받은 날짜는 2026-11-24, 사용자 요청으로 받았다.

| 출처 | 만든 사람 | 링크 | 상태 |
|---|---|---|---|
| Casino Audio | Kenney | https://kenney.nl/assets/casino-audio | **사용 중**(카드 4개) |
| UI Audio | Kenney | https://kenney.nl/assets/ui-audio | **사용 중**(호버·클릭) |
| Impact Sounds | Kenney | https://kenney.nl/assets/impact-sounds | **사용 중**(막기·타격·피격·반격·성공) |
| RPG Audio | Kenney | https://kenney.nl/assets/rpg-audio | **사용 중**(칼 베임·내려찍기 겹침) |
| Music Jingles | Kenney | https://kenney.nl/assets/music-jingles | **사용 중**(승리·패배) |
| Interface Sounds | Kenney | https://kenney.nl/assets/interface-sounds | 비교용 |
| 20 Sword Sound Effects (Attacks and Clashes) | StarNinjas | https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes | **사용 중**(베기·고블린 공격·패링·경합 키·성공·반격) |
| RPG Sound Pack | artisticdude | https://opengameart.org/content/rpg-sound-pack | **사용 중**(개시 칼 뽑기, 약병) |
| 80 CC0 RPG SFX | rubberduck | https://opengameart.org/content/80-cc0-rpg-sfx | **사용 중**(사슬 2개) |
| Magic Spell SFX | JaggedStone | https://opengameart.org/content/magic-spell-sfx | **사용 중**(마력 베기·강화·회복 차임) |
| Fantasy Weapons and Apparel SFX Library | Vehicle (Jan Schupke) | https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library | **사용 중**(경합 실패) |
| Heartfelt Battle (Loopable, fantasy, strings/piano/horn) | OGA "request" | https://opengameart.org/content/heartfelt-battle-loopable-fantasy-stringspianohorn | **사용 중**(BGM) |
| Forest Ambience | TinyWorlds | https://opengameart.org/node/23888 | **사용 중**(앰비언스) |
| Medieval: Battle | RandomMind | https://opengameart.org/content/medieval-battle | 비교용(앞뒤 페이드 곡) |
| Fantasy - Battlegrounds | Doge | https://opengameart.org/node/114717 | 비교용(앞뒤 페이드 곡) |
| JRPG Epic Rock Battle Theme #1 | HydroGene | https://opengameart.org/content/jrpg-epic-rock-battle-theme-1 | 비교용(이음새 1.11) |
| Birds and Wind - Ambient | Spring Spring | https://opengameart.org/content/birds-and-wind-ambient-birds-wind-and-synth | 비교용 |
| 8-bit - Jester Battle | HydroGene | https://opengameart.org/node/159970 | 비교용(칩튠 BGM B1) |
| 8bit Action Boss Battle (+ Climax) | MintoDog | https://opengameart.org/node/172914 | 비교용(칩튠 BGM B2·B3) |
| Chiptune Battle Music | pmiller | https://opengameart.org/content/chiptune-battle-music | 비교용(칩튠 BGM B4) |

- 받지 않은 것: "Medieval sound effects - Weapon impacts"(CC0, 7z 두 개 156 MB). 검색에 나온 "Spell Sounds Starter Pack"은 CC-BY-SA/GPL이라 제외했다.
- 원본 위치(git 제외): `AudioSource/build/cc0/raw/`(받은 파일 45 MB), `x/`(풀어 둔 오디오 54 MB, 오디오·텍스트만 풀었고 실행 파일은 버렸다), `compare/`(비교용 14 MB). 받은 파일은 신뢰할 수 없는 데이터로 다뤄서, 읽는 스크립트(`cc0_assets.py`, `cc0_compare.py`)는 `python -I`로 실행한다.
- **새로 받는 사람은**: 위 링크에서 같은 파일을 받아 `build/cc0/raw/`에 넣고 풀어야 `cc0_assets.py`를 다시 돌릴 수 있다. 없으면 `render_all.py`는 커밋된 `Assets/Audio`를 그대로 둔다.

## 칩튠 BGM 후보 (2026-11-24 — **1·2·4순위는 받아서 비교 칸에 넣음**, 3·5순위는 아직 안 받음)
> **결정(2026-11-24)**: 사용자가 들어 보고 "지금이 나은거같긴하다" → **게임 BGM은 지금(Heartfelt Battle) 유지.** 아래 칩튠은 비교용으로만 남긴다.

### 받은 것 (사용자 허락: "1·2·4순위 받아서 BGM 비교 칸에 넣어줘")
게임 BGM은 그대로(Heartfelt Battle)다. 아래는 **미리듣기 "CC0 비교" → `bgm_forest_battle` 칸의 B1~B4**에서 들어볼 수 있다. −18 LUFS로 맞췄고, OGG로 바꾼 뒤 다시 디코드해서 루프 이음새를 재 확인했다(1 미만 = 틱 없음).

| 비교 칸 | 곡 | 받은 파일(크기) | 루프 처리 | 길이 | 이음새 | 고음 |
|---|---|---|---|---:|---:|---:|
| B1 | HydroGene "8-bit - Jester Battle" | `jester_battle.mp3` (3.84 MB) | MP3 인코더가 붙인 앞 22 ms·뒤 15 ms 무음을 걷어내고, 140 BPM 56마디(정확히 96.000 s)로 맞춤. 넘친 음 꼬리 15 ms는 루프 시작에 겹쳐 붙임 | 96.0 s | 0.02 | −15.7 |
| B2 | MintoDog "8bit Action Boss Battle" | `boss_battle_bpm145.ogg` (1.72 MB) | 그대로(파일 길이 = 145 BPM 정확히 38마디) | 62.9 s | 0.68 | −16.2 |
| B3 | 같은 곡 "Climax" | `boss_battle_climax_bpm185.ogg` (1.50 MB) | 그대로(185 BPM 정확히 42마디). 적 HP가 낮을 때 등 전환용 | 54.5 s | 0.23 | −15.8 |
| B4 | pmiller "Chiptune Battle Music" | `battle_music_01-loop.ogg` (2.72 MB) | 반복이 돌아가는 지점을 찾음 = 정확히 8.000 s(끝 1초와 상관 0.9986). 반복 구간 8.0~152.0 s(120 BPM 72마디)만 잘라 루프, 앞 8초 인트로는 뺌 | 144.0 s | 0.06 | −24.4 |

- 받은 위치(git 제외): `AudioSource/build/cc0/raw/chip_*/`(파일마다 따로 만든 빈 폴더), 비교용 OGG는 `AudioSource/build/cc0/compare/bgm_forest_battle__cc0_1..4.ogg`. 처리 코드는 `cc0_compare.py`의 `LONG_CANDIDATES`에 있다.
- 들어 보는 법: 미리듣기 "CC0 비교"의 `bgm_forest_battle` 카드에서 **B1~B4 ▶**(처음부터), **↻**(끝 4초 전부터 → 루프가 이어지는지)를 누른다. 맨 위 "소리 세트"를 **CC0 후보1~4**로 바꾸고 **⑥ 인게임 믹스**를 누르면 그 곡으로 전투 전체를 들어 볼 수 있다.
- 게임에 쓰기로 정하면 `cc0_assets.py`의 `LOOPS["bgm_forest_battle"]`만 바꾸면 된다(같은 루프 처리 + −18 LUFS + 디코드 후 이음새 검사). MintoDog를 고르면 Climax를 따로 `bgm_forest_battle_climax` 같은 이름으로 넣고 코드에서 전환하는 방안도 있다(스펙 추가 필요).

### 처음 조사한 후보 목록
- 사용자가 말한 느낌("언더테일 사운드트랙 같은 BGM")의 장르 이름은 **칩튠(chiptune)**이다. 옛 8비트·16비트 게임기 음원(사각파·삼각파·노이즈)으로 만든 음악이다. 그중에서도 멜로디가 또렷한 **레트로 RPG(JRPG) 전투곡**에 해당한다. 영어로는 "8-bit / 16-bit RPG battle theme", "chiptune battle loop"으로 검색하면 된다.
- 특정 게임 곡을 쓰거나 흉내 내지 않는다. 아래는 같은 장르의 **CC0 원곡**이다. 각 페이지의 License 칸에서 CC0를 확인했다. 길이는 페이지에 없어서 받은 뒤 잰다. 미리듣기 페이지 아래 "칩튠 BGM 후보" 칸에 링크가 있고, OpenGameArt 페이지 안의 재생기로 바로 들어 볼 수 있다.

| 순위 | 곡 | 만든 사람 | 받을 파일 · 크기 | 루프 | 왜 |
|---|---|---|---|---|---|
| 1 | [8-bit - Jester Battle](https://opengameart.org/node/159970) | HydroGene | `11._jester_battle_0.mp3` 3.8 MB | 작가: 끊김 없이 반복 | 장난스럽고 멜로디가 또렷한 8비트 전투곡 |
| 2 | [8bit Action Boss Battle](https://opengameart.org/node/172914) | MintoDog | `8bit_action_boss_battle_bpm145_0.ogg` 1.7 MB + `…climax_bpm185_0.ogg` 1.5 MB | 작가: loopable | 145 BPM 본편 + 185 BPM "Climax"(적 HP 낮을 때 전환) |
| 3 | [16-bit - Battle Theme I](https://opengameart.org/node/178920) | HydroGene | `battle_theme_i.zip` 30 MB | 받은 뒤 확인 | 16비트 SNES RPG 음색, 레트로 RPG 전투 느낌에 가장 가까움 |
| 4 | [Chiptune Battle Music](https://opengameart.org/content/chiptune-battle-music) | pmiller | `battle_music_01-loop.ogg` 2.7 MB | 두 번째부터 약 7.5초 지점으로 돌아감 | RPG 전투용 칩튠, 인트로 + 루프 구간 |
| 5 | [Boss Battle #1 \[8-bit re-upload\]](https://opengameart.org/content/boss-battle-1-8-bit-re-upload) | nene | `Boss Battle #1 V1.wav` 35.9 MB(V2도 같은 크기) | 작가: 두 버전 모두 loopable | 긴장감 있는 보스전 |

- 그 밖의 CC0 후보: [8-bit Danger!! Strong Boss](https://opengameart.org/content/8-bit-danger-strong-boss)(HydroGene, 5.3 MB), [Chip Bit Danger](https://opengameart.org/content/chip-bit-danger)(Sudocolon, 2.4 MB), [Chipped urgency](https://opengameart.org/content/chipped-urgency)(Centurion_of_war, 1.3 MB), [4 Chiptunes (Adventure)](https://opengameart.org/content/4-chiptunes-adventure)(Juhani Junkala, 8.1 MB, 모험용), [Level & Battle Theme](https://opengameart.org/node/127063)(Trex0n, 32 MB).
- 제외: "Chiptune RPG Soundtrack (6 Loops)"는 CC-BY 4.0(CC0 아님)이다. "Zelda Style 8-bit Boss Theme"은 특정 게임 스타일을 내세워서 뺐다.
- 다운로드: 1·2·4순위(약 9.7 MB)는 받았다(위 "받은 것"). 3순위(30 MB zip)와 5순위(WAV 35.9 MB)는 아직 안 받았고, 받으려면 다시 허락이 필요하다.
- **PixelLab으로 만들기**(생성은 허락 전까지 안 함):
  - `create_music`: 2테이크에 10 generations 또는 크레딧 $0.08이고, 20–60초(바쁠 때 최대 2.5분) 걸린다. 결과는 MP3다. `make_music_loop`(끊김 없는 루프 버전, 루프 시작·끝 표시)는 4 generations 또는 $0.033이다. 둘 다 **Tier 2 이상 구독이 필요**하다.
  - 지금 계정은 **Tier 1(Pixel Apprentice)**이다. 남은 generations 319.65/2000(12-20 초기화), 크레딧 $0.00이라 **구독을 올리기 전에는 음악 생성이 안 된다**. 도트 세션도 같은 generations를 쓴다.
  - 스타일 초안: "Retro RPG battle theme: a bright square-wave lead carries a catchy, heroic melody over a driving triangle bassline and punchy noise drums, with quick arpeggio chords on a second pulse channel; tense but playful, loops back to the start without an ending." BPM 150, 연주곡, exclude "fade out"으로 잡는다. 두 테이크 중 하나를 `make_music_loop`로 루프화하면 총 14 generations다.
- **다른 방법(다운로드·비용 없음)**: 합성 툴킷(`nb/music.py`의 칩 리드·삼각파 베이스·노이즈 드럼)으로 원곡 칩튠 전투곡을 직접 작곡할 수도 있다. 넥서스 부수기 BGM과 같은 방식이고, 허락 없이 바로 할 수 있다.

## 이전 합성 버전 (비교용, `AudioSource/build/synth/`)
- 처음 만든 합성 세트다. SFX 34개, 126 BPM A단조 40마디 BGM(76.19초), 60초 숲 앰비언스가 있고, 측정·검증을 전부 통과했다. `render_all.py`가 매번 다시 만든다.
- 설계 요점: 검은 얇은 칼날 비정수 공진과 칼바람, 마법은 A장조 유리·종 공진, 사슬은 링크 알갱이로 만들었다. 퓨전펑크 장치는 태엽 틱·모루·먼 시계탑이다. 경합 사다리는 A4→G5 온음 상승 후 `parry_success`가 A5로 해결된다(FFT 확인 ±4센트). 스크립트는 `make_sfx.py`, `make_bgm.py`, `make_amb.py`, `nb/fantasy.py`다.
- 다시 쓰고 싶으면 `build/synth/`의 파일을 `Assets/Audio`로 복사하거나, 소리별로 말해 주면 그것만 되돌린다.

## 측정 방법 · 재생성
- 전체: `cd AudioSource` → `python render_all.py`(약 1분). 순서는 이렇다.
  1. 합성 세트를 `build/synth/`에 만들고 `verify_sfx.py`로 검증한다.
  2. CC0 다운로드가 있으면 `python -I cc0_assets.py`로 `Assets/Audio`를 만든다.
  3. `analyze.py`가 게임 파일을 측정한다.
  4. `python -I cc0_compare.py`가 비교 세트를 만든다.
  5. `build_preview.py`가 미리듣기 페이지를 만든다.
- 측정: `analyze.py` → `report/metrics.json`, 스펙트로그램·이음새·평균 스펙트럼 PNG. 고음 기준 초과는 오류가 아니라 **WARNINGS**로 따로 출력한다.
- 소리 하나를 다른 CC0로 바꾸려면 `cc0_assets.py`의 `SPEC` 표에서 그 줄만 고친다(파일, 겹침, 시각, 음량, 음높이).

## 사용자 청취 요청 🎧
**여는 법**: 파일 탐색기에서 `C:\Users\imjun\Cardian\AudioSource\preview.html`을 더블클릭하거나, PowerShell에서 `Start-Process "C:\Users\imjun\Cardian\AudioSource\preview.html"`을 실행한다. 자동 재생은 없고, 버튼을 눌러야 소리가 난다. **■ 전부 정지**로 언제든 멈춘다.

**들어 볼 것**
1. **③ 패링 경합 4키/5키/6키**: CC0 칼 소리가 온음씩 높아지며 긴장이 쌓이는지, 마지막 성공음이 터지는지.
2. **⑥ 인게임 믹스**: 몇 분 틀어 두고 칼·금속 고음 때문에 귀가 피곤하지 않은지. BGM 카드의 "↻ 이음새 듣기"로 루프가 매끄러운지.
3. **CC0 비교 칸**: 각 소리의 "게임 ▶"(지금 파일), "합성 ▶"(이전), "B ▶"(다른 CC0 후보 원음)을 비교한다. 맨 위 "소리 세트"로 시뮬레이션 전체를 바꿔 들을 수도 있다.

"칼 소리 더 부드럽게", "slash는 B2로", "BGM은 합성으로 되돌려" 같은 식으로 알려 주면 바로 바꾼다.

## 제안 (스펙 변경 아님, 선택)
- **2장 대본(`STORY/06_ch2_script.md`)에서 나온 후보 (2026-11-26)** — 메인이 정하면 바로 만든다(지금 방식, 다운로드 없음).
  - ~~`sfx_stamp`~~ → 2026-11-27 만듦("2장 보스 2막" 절). 모아가 접수·출근 도장을 찍는 "(쿵)"(`ch2_moa_accept_1`, `ch2_report_5/10`, `sq2_vine_done_1`). 지금은 `sfx_quest_report`로 대신할 수 있지만, 짧고 묵직한 도장 '쿵' 하나가 대사와 더 잘 맞는다.
  - `sfx_door_bang`: "길드 문이 벌컥 열림"(미렐 등장). 지금 `sfx_door`는 열고 닫는 조용한 소리다.
  - `amb_ruin`: 옛 회랑 앰비언스. 대본에 "새소리가 없다"가 있는데, 지금 숲 앰비언스(`amb_forest`)에는 새소리가 들어 있다 → 돌 사이 바람, 물방울, 먼 톱니 삐걱만 있는 새 없는 루프.
  - (선택) `sfx_rat`: 지하실 "긁는 소리"·쥐 퇴치 곁가지(`sq2_cellar`)가 전투·조사로 나오면.
  - ~~투석 "쳐내기"~~ → 2026-11-27 `sfx_deflect`로 만듦. (이전 제안: 새 이름 없이 `sfx_clash_key_2`(−2 dB) + `sfx_sling_hit`(−6 dB)를 같은 순간에 내는 것)
- `sfx_enemy_death`: 적 소멸(`fx_death`, 1-12의 630ms)에 쓴다. 지금은 무음이다.
- `sfx_clash_start`: 경합 키 UI가 등장할 때(1-6의 270ms) 쓴다.
- `sfx_clash_timer`: 경합 남은 시간이 1초 이하일 때 째깍 틱.

## 남은 것
- [ ] 사용자 청취 피드백 반영(특히 v2 전투음의 반짝이는 고음 피로)
- [x] 칩튠 BGM 1·2·4순위 받아서 비교 칸(B1~B4)에 넣기(2026-11-24)
- [x] 칩튠 BGM 비교 → **사용자 결정(2026-11-24): "지금이 나은거같긴하다" → 게임 BGM은 Heartfelt Battle 유지.** 칩튠 4곡은 비교용으로 `build/cc0/`에만 남겨 둠(게임에는 안 들어감)
- [ ] 메인: `ASSET_SPEC.md` 6절에 새 효과음 4개 추가, `sfx_arcane` 재생 시점을 타격 순간으로 변경
- [ ] 메인: 1장 소리 20개(BGM 2 + SFX 18) 스펙 추가, 필드↔전투 전환 페이드 반영("1장" 절 표)
- [ ] 사용자: 1장 배경음(원곡) 청취 → 유지 / CC0 대안 다운로드(약 11 MB) 결정
- [ ] 메인: 꿈·집 소리 15개(BGM 2 + SFX 13) 스펙 추가·연결("꿈·집" 절 재생 표)
- [ ] 사용자: 꿈·집 배경음 청취(꿈은 헤드폰 권장)
- [ ] 메인: 타이틀·1장 끝·무리 전투·2장 소리 16개(BGM 3 + SFX 13) 스펙 추가·연결("타이틀·메뉴" 절 재생 표). `sfx_boss_bite` 타격 시각은 보스 애니가 정해지면 맞춤
- [ ] 사용자: 타이틀·회랑·보스 배경음 청취
- [x] 2장 효과음 3개(투석 던지기·새 카드·룬)를 FX_LOG 1-18 타이밍에 맞춤(2026-11-26, 이전 파일 `AudioSource/build/backup/pre_2026-11-26/`)
- [ ] 메인: 2장 대본에서 나온 소리 후보(`sfx_stamp`·`sfx_door_bang`·`amb_ruin` 등, "제안" 절) 필요 여부 결정
- [ ] (선택) 위 제안 3개, 메인 세션 결정 후
- [x] 2장 보스 2막·쳐내기·UI 효과음 9개(2026-11-27, 메인 요청)
- [ ] 메인: 위 9개 스펙 추가·연결("2장 보스 2막" 절 재생 표)
- [x] 3장 후보 18개(BGM 4·앰비언스 2·SFX 12) 만들기(2026-11-28, `build/ch3/`)
- [ ] **사용자: 3장 후보 청취 → 고르기**(미리듣기 "3장 후보" 칸·⑪ 칸)
- [ ] 고른 것만 `Assets/Audio`에 넣기 → 메인에 이름 알리기
- [x] 새 카드 효과음 후보 18개(2026-11-30, `build/cards/`)
- [x] 새 카드 18개 → 사용자 "다 넣어" → 메인이 Assets에 넣음(2026-11-30)
- [ ] 사용자: 게임에서 새 카드 소리 듣고 의견(메인이 전달)
- [x] 메인: 새 카드 18곳 `SfxFb`로(파일 있으면 1·1) — 2026-11-30
- [ ] 메인: 나머지 `SfxOr` 음량 0.35~0.5 곳·덱 경고 소리 확인("SfxOr 점검")
- [ ] 게임 크레딧에 CC0 출처 적기(선택, 메인 세션)
- 메모: `Assets/Audio/**/*.meta`는 Unity(메인 세션 쪽)가 만든 것이다. 사운드 세션은 `.meta`를 만들거나 고치지 않았다.
