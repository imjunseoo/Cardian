# Cardian — 에셋 스펙 v1 (세션 간 계약)

파일명·태그명·크기·폴더를 바꾸면 코드가 깨진다. 바꿔야 하면 **이 문서를 먼저 고치자고 LOG에 제안**하고 메인 세션에 알린다.
기획: `Docs/GDD.md` · 진행 방식: `C:\Users\imjun\GameDevKit\README.md` · 참고 그림: `ArtSource/compare/`(layout.png 화면 스케치, 배경jpg.jpg 배경, 캐릭터jpg.jpg 캐릭터)

---

## 0. 소유권

| 세션 | 쓸 수 있는 곳 |
|---|---|
| 메인(코드) | `Assets/Scripts`, `Assets/Scenes`, `Assets/Resources`, `Assets/Fonts`, `Packages`, `ProjectSettings`, `Docs/GDD.md`, 이 문서, `Docs/DEV_LOG.md` |
| 도트 | `Assets/Art/**`(단 `FX/`·`UI/` 제외), `ArtSource/**`(단 `fx/`·`ui/` 제외, 공용 `ArtSource/tools/`·`ArtSource/palette/` 관리), `Docs/ART_LOG.md` |
| 이펙트 FX | `Assets/Art/FX/**`, `ArtSource/fx/**`, `Docs/FX_LOG.md` |
| UI 디자인·설계 | `Assets/Art/UI/**`, `ArtSource/ui/**`, `Docs/UI_SPEC.md`, `Docs/UI_LOG.md` |
| 사운드 | `Assets/Audio/**`, `AudioSource/**`, `Docs/SOUND_LOG.md` |

공통: **git commit 금지 · Unity 에디터 실행 금지 · `.meta` 만들거나 고치지 않기** · 추가 다운로드·설치·계정·유료 크레딧 사용은 사용자 허락 · 미리보기 창은 **서브 모니터(DISPLAY2, x=2560)**에 **소리 끄고**, 자동 재생 금지 · 스펙과 다르게 할 땐 자기 LOG에 제안으로 적고 알리기.

---

## 1. 화면과 해상도 (고정: 1920×1080)

두 겹의 픽셀 격자를 쓴다. **월드는 로우픽셀, UI·카드·포트레이트는 고픽셀.**

| 층 | 논리 해상도 | 1920×1080에서 배율 | 쓰는 것 |
|---|---|---|---|
| 월드 | 게임 화면 **240×140** (전체 320×180 격자의 일부) | ×6 | 캐릭터·적·배경·월드 이펙트 |
| UI | **960×540** | ×2 | 패널·카드·슬롯·포트레이트·버튼·글자·UI 이펙트 |

→ 월드 1px = UI 3px = 화면 6px. 모든 그림은 **자기 층의 1px = 1픽셀**로 그린다(확대 금지, 반픽셀 금지).

### 화면 구역 (UI 960×540 좌표, 왼쪽 위 원점) — 세부는 `Docs/UI_SPEC.md`가 정함
| 구역 | x, y, w, h |
|---|---|
| 인벤토리(손패 6장) | 0, 0, 240, 300 |
| 캐릭터 포트레이트 + 스킬(상태) | 0, 300, 240, 144 |
| 카드 덱(덱·버린 더미) | 0, 444, 240, 96 |
| 게임 화면(월드 240×140 ×3) | 240, 0, 720, 420 |
| 장착칸 3개 + 전투 개시 버튼 | 240, 420, 720, 120 |

### 월드(게임 화면 240×140 px, 왼쪽 아래 원점)
- **바닥선 y = 24** (캐릭터 발이 닿는 높이).
- 주인공 서는 x ≈ **72**, 적 x ≈ **168**. 경합 때는 둘이 x ≈ 108 / 132까지 다가간다(코드 이동).
- 주인공은 **오른쪽을 봄**, 적은 **왼쪽을 봄**(그림 자체가 그 방향. 코드는 flip 안 함).

---

## 2. 도트 공통 규칙
- 원본 `.aseprite` → Unity Aseprite 임포터. **PPU 32**, Point, 무압축. **태그명 = 애니메이션 상태명**(소문자 snake_case, 아래 표 그대로).
- 프레임 시간은 Aseprite duration으로(표는 기준값, 더 부드럽게 프레임을 늘리는 건 자유 — **타격 프레임 번호가 바뀌면 LOG에 적기**).
- 피벗: 캐릭터·적 = **바닥 중앙**(캔버스 아래 가운데 = 발 사이). 이펙트·아이콘·UI = 중앙.
- 광원 **좌상단**. 외곽선은 재질색의 어두운 톤(셀렉티브 아웃라인), 어두운 장비는 팔레트 최암색.
- **팔레트 고정**: `ArtSource/palette/cardian.gpl` 하나(40색 이내). 도트 세션이 **가장 먼저** 만들고 FX·UI 세션에 알린다. 월드·UI 모두 이 팔레트만.
  - 방향: 주인공 은발(푸른 기운) + 남색 코트 + 밝은 안쪽 옷 / 숲은 청록·민트, 안개는 분홍·라벤더 파스텔, 그림자는 탁한 보라 / 포인트 붉은 나무·불빛 / 마법은 시안·하늘색.
- 미리보기: 각자 폴더 `previews/`에 4배 PNG/GIF.

---

## 3. 도트 세션 에셋

### 3-1. 주인공 — `Assets/Art/Characters/heroine.aseprite`
- **몸 기준 32×32**(키 26~28px, 머리 약 9~10px): 사용자 지정 "32×32 로우픽셀". 칼·사슬·대시가 삐져나가므로 **파일 캔버스는 64×48**, 발은 캔버스 아래 가운데.
- 외형 고정(모든 프레임 동일): 은발 보브(한쪽 눈 가림), 남색 긴 코트(짧은 소매), 밝은 안쪽 옷, 사선 벨트, 허리 사슬단검, 오른손 한손검, 머리핀(룬/초승달). 무표정.

| 태그 | 프레임·ms | 메모 |
|---|---|---|
| `idle` | 6·120 루프 | 숨쉬기 |
| `walk_in` | 8·90 루프 | 조우 때 걸어 들어옴 |
| `ready` | 4·90 | 검 뽑고 자세 잡기 → `stance`로 |
| `stance` | 4·150 루프 | 카드 고르는 동안 |
| `slash` | 8·60 | **4번째 = 타격** |
| `chain_thrust` | 8·60 | 사슬단검 던져 끌려가는 대시 찌르기, **5번째 = 타격**(이동은 코드) |
| `chain_pull` | 3·80 루프 | (2026-11-24 추가) 사슬을 잡아당기며 날아가는 동안. 그림에서 발이 3px 뜸, 쥔 손 (+14~15, +17~18). 흐름: chain_thrust 1~2 → 걸리는 동안 2 유지 → chain_pull → chain_thrust 5~8 |
| `arcane_charge` | 4·90 루프 | (2026-11-24 추가) 마력 베기 ① 모으기: 낮게 웅크리고 칼을 몸 뒤·허리 옆으로. 칼날 (−4,+10)~(−12,+13) |
| `arcane_slash` | 9·60 | (2026-11-24 다시 그림, 제자리 기술) 깊게 내딛으며 큰 가로 베기. **4번째 = 검기 방출**, 칼끝 (+25,+12). 5·6 유지 → 복귀. 연출은 FX_LOG 1-4b |
| `buff` | 6·80 | 강화 카드: 검에 룬 빛(빛 자체는 FX) |
| `guard` | 4·80 | 마지막 프레임 유지 |
| `potion` | 6·90 | 약 마심 |
| `parry` | 4·50 | 검으로 받아냄 → `clash`로 |
| `clash` | 4·80 루프 | 칼 맞대고 버팀 |
| `clash_push` | 3·50 | WASD 하나 맞힐 때 밀어붙이는 1박 |
| `counter` | 8·50 | 반격, **4번째 = 타격** |
| `hurt` | 4·70 | |
| `death` | 8·100 | 마지막 유지 |
| `victory` | 6·120 | 검 털고 집어넣기 |

### 3-2. 적 — `Assets/Art/Enemies/moss_goblin.aseprite`
- 이끼 고블린: 시작의 숲 몬스터, 퓨전펑크(녹슨 태엽 칼·고글·이끼). 키 22~26px, 캔버스 64×48, 왼쪽을 봄.

| 태그 | 프레임·ms | 메모 |
|---|---|---|
| `idle` 6·130 루프 · `walk_in` 6·100 루프 · `ready` 4·90 · `stance` 4·150 루프 | | |
| `attack` | 8·70 | **5번째 = 타격** |
| `clash` | 4·80 루프 | |
| `clash_push` | 3·50 | 밀려남 |
| `stagger` | 4·80 | 패링 성공 직후 휘청 |
| `hurt` | 4·70 | |
| `death` | 8·90 | 마지막 유지(또는 사라짐) |

### 3-3. 배경 — `Assets/Art/Environment/forest_bg.aseprite`
- 캔버스 **240×140**(게임 화면 그대로), **레이어 = 깊이**, 레이어 이름: `sky`, `far`, `mid`, `ground`, `front`(캐릭터 앞 전경 잎사귀, 화면 가장자리만). 1프레임(살랑임은 선택: 태그 `loop`).
- 참고 `배경jpg.jpg`: 평면 채색 회화풍 숲, 안개 낀 다층, 돌 유적·돌다리, 덩굴, 파스텔 하늘, 포인트 붉은 나무. 캐릭터가 서는 가운데(x 40~200, y 24~80)는 **명도 대비 낮게**(캐릭터가 묻히지 않게).

### 3-4. 포트레이트 — `Assets/Art/Portraits/portrait_heroine.aseprite` (UI 격자, 고픽셀)
- 캔버스 **112×112**(UI px). 태그 `neutral`(2·눈 깜빡임용, 기본 3000/120), `focus`(경합 중), `hurt`, `smile`(승리, 아주 살짝). 가슴 위 흉상.

### 3-5. 카드 일러스트 — `Assets/Art/Cards/card_<id>.aseprite` (UI 격자, 고픽셀)
- 캔버스 **64×48**(UI px), 1프레임. 카드 틀은 UI 세션 담당, 일러스트만.
- id: `slash`, `chain_thrust`, `arcane_slash`, `hone`, `rune`, `guard`, `potion`, `parry`.

---

## 4. 이펙트 FX 세션 에셋 — `Assets/Art/FX/`
월드용은 **월드 격자**, UI용은 **UI 격자**. 피벗 중앙, 태그 `play`(한 번) 또는 `loop`.

| 파일 | 격자·캔버스 | 태그 | 쓰임 |
|---|---|---|---|
| `fx_slash.aseprite` | 월드 48×32 | `play` 5·40 | 베기 궤적 |
| `fx_hit_spark.aseprite` | 월드 16×16 | `play` 4·40 | 타격 스파크(작은) |
| `fx_chain.aseprite` | 월드 16×8 | `link`(1), `tip`(1) | 사슬 마디(코드가 반복 배치)·단검 끝 |
| `fx_arcane.aseprite` | 월드 32×32 | `play` 6·50 | 마력 베기 폭발 |
| `fx_buff.aseprite` | 월드 32×32 | `play` 6·60 | 강화(검에 룬 빛) |
| `fx_guard.aseprite` | 월드 24×32 | `play` 5·50 | 막기 방벽 |
| `fx_heal.aseprite` | 월드 24×32 | `play` 8·60 | 회복 |
| `fx_enemy_hit.aseprite` | 월드 32×32 | `play` 5·40 | 적이 주인공을 때림 |
| `fx_clash_spark.aseprite` | 월드 24×24 | `play` 4·40 | 경합 키 하나 맞힐 때 칼날 불꽃 |
| `fx_parry_flash.aseprite` | 월드 48×48 | `play` 6·40 | 패링 성공 섬광 |
| `fx_counter.aseprite` | 월드 64×32 | `play` 6·40 | 반격 큰 베기 |
| `fx_dust.aseprite` | 월드 16×8 | `play` 5·60 | 착지·대시 먼지 |
| `fx_death.aseprite` | 월드 32×32 | `play` 8·60 | 적 소멸 |
| `fx_card_place.aseprite` | UI 84×108 | `play` 5·40 | 카드가 칸에 꽂힐 때 테두리 빛 |
| `fx_slot_fire.aseprite` | UI 84×108 | `play` 6·50 | 칸의 카드가 발동할 때 |
| `fx_key_hit.aseprite` | UI 40×40 | `play` 5·40 | WASD 키 성공 팡 |
| `fx_key_miss.aseprite` | UI 40×40 | `play` 4·60 | 키 실패 |

- 연출 타이밍(히트스톱 ms, 화면 흔들림 px·시간, 재생 위치·순서)은 `Docs/FX_LOG.md`에 **상태별 제안 표**로 → 메인이 코드에 반영(v0.1.0-proto에서 1절 전부 반영).
- **FX_LOG P1 채택(2026-11-24)**: `fx_clash_spark`에 태그 `play_2` `play_3`(각 4·40) 추가. 경합 k번째 키 → `lv = min(3, 1 + ⌊(k−1)/2⌋)` → `play`/`play_2`/`play_3`(확대 대신 단계별 그림).

---

## 5. UI 디자인·설계 세션 에셋 — `Assets/Art/UI/` (UI 격자)
- 먼저 `Docs/UI_SPEC.md`: 1절 구역 안의 모든 요소 좌표·크기(UI px), 글자 단계(Galmuri 12/10/8 → 화면 24/20/16), 9-slice 값, 버튼 상태, 색 규칙, 카드 레이아웃(틀 안 일러스트·이름·설명·코스트/종류 위치).
- 메인 코드가 쓰는 기본값(UI_SPEC이 바꾸면 따름): 카드 **72×96**, 장착칸 틀 **84×108**, 손패 3열×2행.

| 파일 | 크기 | 비고 |
|---|---|---|
| `ui_panel.aseprite`, `ui_panel_dark.aseprite` | 24×24 | 9-slice, 테두리 값 UI_SPEC에 |
| `ui_button.aseprite` | 48×20 | 태그 `normal` `hover` `pressed` `disabled` |
| `ui_button_start.aseprite` | 96×40 | 전투 개시 큰 버튼, 같은 태그 |
| `card_frame_attack.aseprite`, `card_frame_buff.aseprite`, `card_frame_defense.aseprite` | 72×96 | 종류별 카드 틀(일러스트 64×48 창 포함) |
| `card_back.aseprite` | 72×96 | 덱 뒷면 |
| `ui_slot.aseprite` | 84×108 | 태그 `empty` `hover` `filled`, 칸 번호·성격(선제/연계/마무리) 표시 자리 |
| `ui_hp_bar.aseprite` | 틀 + 채움 | 주인공·적 HP |
| `ui_key.aseprite` | 40×40 | 태그 `w` `a` `s` `d`(각 1프레임) + `done`/`fail` 상태 변형은 UI_SPEC에 |
| `ui_timer_bar.aseprite` | 틀 + 채움 | 경합 제한 시간 |
| `ui_icons.aseprite` | 16×16 레이어별 | `deck` `discard` `hp` `block` `sword` `heart` `rune` 등 (IndividualLayers 임포트, 메인이 자동 적용) |

- **UI_LOG P1~P9 채택(2026-11-24)**: `ui_card_hl`(80×104, 태그 `hover` `select` `invalid`), `ui_frame`(게임 화면 테두리, 9-slice 4), `ui_slot` 태그 `ready` `target` 추가, `ui_key` 태그 `w..d` + `w_done..d_done` + `w_fail..d_fail` + `focus`, `ui_hp_bar`·`ui_timer_bar`는 한 파일에 태그(`frame` `fill` `fill_enemy` `fill_lag` / `fill_warn` `fill_danger`), 응급약은 `card_frame_defense` 사용. 세부 값은 `Docs/UI_SPEC.md`가 기준. 메인 코드는 전부 반영됨(없는 파일·태그는 임시 그림으로 대체).

- 빌드 스크린샷 검수: 메인이 `Docs/shots/`에 넣는 PNG를 보고 `Docs/UI_LOG.md`에 **고칠 목록**(글자 넘침·정렬·겹침·대비).

---

## 6. 사운드 세션 에셋
- SFX: `Assets/Audio/SFX/*.wav` 44.1k/16bit/모노, 피크 −1dBFS. 변형은 `_01.._0N`(코드가 랜덤 선택).
- BGM·앰비언스: `Assets/Audio/BGM/*.ogg` 스테레오 끊김 없는 루프.

| 이름 | 쓰임 |
|---|---|
| `sfx_card_pick`, `sfx_card_place`, `sfx_card_return`, `sfx_draw` | 카드 조작·뽑기 |
| `sfx_ui_hover`, `sfx_ui_click`, `sfx_commit` | UI, 전투 개시 |
| `sfx_slash_01..03`, `sfx_chain_throw`, `sfx_chain_dash`, `sfx_arcane`, `sfx_buff`, `sfx_guard`, `sfx_heal` | 카드 발동 |
| `sfx_hit_enemy_01..03`, `sfx_hit_player_01..02`, `sfx_enemy_attack` | 타격·피격 |
| `sfx_parry` | 패링 순간(칼 맞부딪힘) |
| `sfx_clash_key_1` … `sfx_clash_key_6` | 경합 키 성공 — **번호가 커질수록 음 높이·긴장 상승**(1번째 키, 2번째 키…) |
| `sfx_clash_fail`, `sfx_parry_success`, `sfx_counter` | 경합 결과·반격 |
| `sfx_victory`, `sfx_defeat` | 짧은 징글 |
| `bgm_forest_battle` | 시작의 숲 전투 루프(판타지, 퓨전펑크 맛 약간) |
| `amb_forest` | 숲 앰비언스 루프 |

- CC0 소스(예: Kenney)는 **사용자 허락 후** 다운로드, 출처·라이선스를 `SOUND_LOG.md`에.

---

## 7. 코드가 아트를 찾는 법(참고)
- `Assets/Art/**`의 `.aseprite` 파일명(확장자 제외) = 이름. 메인의 `AssetWiring`이 Resources의 `GameAssets`에 자동 연결. 없으면 **플레이스홀더**가 대신 그림 → 아트가 늦어도 게임은 돈다.
- 오디오도 파일명 = 이름.

---

## 추가분 (2026-11-24, 다듬기 1차 — 위 표에 아직 안 옮긴 것)
- **주인공 이름**: 리에트(스토리 정본 `Docs/STORY/00_bible.md`). 게임 문구는 `Docs/STORY/03_text_guide.md`를 따르고, 새 문구는 스토리 세션에 요청.
- **초상** `Portraits/portrait_heroine.aseprite`(C안으로 교체, 이전 F는 `ArtSource/backup/portrait_heroine_F.aseprite`): 태그 `neutral`(2프레임 깜빡임) `focus` `hurt` `smile` + 새 **`reveal`**(앞머리가 걷혀 은빛 오른쪽 눈이 보임 — 스토리 연출용, 코드에서 아직 안 씀). 표정은 절제(무표정 기준).
- **FX**(FX_LOG 1-4b): `fx_arcane_charge` 32×32 `play` 6·60 + `release` 2·40 / `fx_arcane_wave` 32×32 `fly` 3·50 루프 / `fx_arcane_big` 48×48 `play` 7·50.
- **SFX**: `sfx_arcane_charge`, `sfx_arcane_wave`, `sfx_shuffle`, `sfx_discard` 추가. 전투 효과음 22개 + `sfx_draw`는 v2(강화판).
- **아이소메트릭 필드 시험 세트**(GDD_FIELD 2절 B안 시험판용, 정식 아님) `Assets/Art/Field/`: 블록 타일 32×32(위 16줄 윗면 마름모 + 옆면 16px, 피벗 Center) `iso_grass` `iso_grass_b` `iso_grass_c` `iso_grass_flower` `iso_path` `iso_path_b` `iso_stone` `iso_stone_half` `iso_bridge` `iso_water` `iso_water_2` / 세워진 것(아래 가운데 = 밑동) `iso_tree` `iso_tree_red` `iso_pillar` `iso_chest`.
  - `Characters/heroine_field.aseprite` 32×32: `idle_se` 4·150, `walk_se` 6·100, `idle_ne`, `walk_ne`(왼쪽 방향은 코드 반전, `_sw`/`_nw` 태그가 있으면 그걸 씀).
  - `Enemies/moss_goblin_field.aseprite` 32×32: `idle` 4·150, `walk_in` 6·100(왼쪽 아래를 봄).

