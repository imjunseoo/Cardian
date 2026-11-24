# Cardian — 사운드 로그 (사운드 세션)

최종 갱신: 2026-11-24 · 스펙: `Docs/ASSET_SPEC.md` 6절 · 타이밍 기준: `Docs/FX_LOG.md` 1절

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
- [ ] (선택) 위 제안 3개, 메인 세션 결정 후
- [ ] 게임 크레딧에 CC0 출처 적기(선택, 메인 세션)
- 메모: `Assets/Audio/**/*.meta`는 Unity(메인 세션 쪽)가 만든 것이다. 사운드 세션은 `.meta`를 만들거나 고치지 않았다.
