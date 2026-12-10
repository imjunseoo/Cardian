# ART LOG — 도트 세션

> **팔레트 확정 (2026-11-24)** — `ArtSource/palette/cardian.gpl`, **40색**. 월드·UI·FX 모두 이 팔레트만 씁니다.
> 견본: `ArtSource/previews/palette_cardian.png` · 키 문자(1글자 = 1색) 매핑은 `ArtSource/tools/px.py`가 gpl에서 직접 읽음(이름 첫 단어 = 키).

## 팔레트 (dark → light)
| 램프 | 키 | 색 | 쓰임 |
|---|---|---|---|
| 잉크·그림자 보라·안개 | `0 1 2 3 4 5 6 7` | #0e0c16 #1c1a2e #2e2540 #4a3a5e #6e5a80 #9c8cbe #c8bce0 #f0e2ee | `0` 어두운 장비 외곽선(최암색), `1` 남색 코트 외곽선, `2~4` 탁한 보라 그림자, `5~7` 라벤더 안개·하늘 |
| 장미·분홍 | `9 8` | #c97f9a #e8b0c0 | 분홍 안개·꽃·돌 유적 |
| 남색 코트 | `a b c` | #232c4e #33416e #4c5e94 | 주인공 코트 |
| 은발(푸른) | `d e f W` | #8597c0 #b9c8e2 #e6eef8 #ffffff | 머리카락·밝은 안쪽 옷·칼날 강철·하이라이트 |
| 피부 | `v u t s` | #6b4552 #b06d6e #e3a991 #f6dccb | `v`는 피부 외곽선·입·가죽 |
| 놋쇠 | `g h` | #a8743a #e0b25c | 버클·머리핀·태엽·고블린 장비 |
| 녹 | `i j` | #6e3424 #b05a32 | 녹슨 태엽 칼·나무 줄기 |
| 붉은 포인트 | `k l m n` | #7a1f34 #c0384a #f07060 #ffc98a | 붉은 나무·불빛·피격 |
| 청록 숲 | `o p q r w x` | #173538 #23565a #36807a #5aaa94 #94d4b4 #d0f0dc | 숲·잎·민트 하늘 |
| 이끼 | `y z` | #5e7a32 #9cba4a | 이끼·고블린 |
| 마법 | `A B C` | #2a8cc8 #3ce0f0 #a8f8ff | 마력·룬·시안 빛 |

- 광원 좌상단. 외곽선은 재질의 어두운 톤(머리 `d`/`c`, 피부 `v`, 코트 `1`), 어두운 장비는 `0`.
- 반투명 픽셀 없음(알파 0 또는 255). 색 모드 RGB, 팔레트는 각 .aseprite에 내장.

## 도구 / 파이프라인
- Aseprite(소스 빌드): `C:\Users\imjun\Tools\aseprite\src\build\bin\aseprite.exe`, CLI `-b --script`.
- `ArtSource/tools/px.py` — GameDevKit px.py를 이 팔레트로 고친 것. ASCII 격자(1글자=1픽셀) → Lua → .aseprite + 4배 미리보기.
- `ArtSource/tools/verify.py` — 스펙 검사(크기·태그·프레임 수·ms·팔레트). `contact_sheet.py` — 전체 시트.

## 진행 상황
| 에셋 | 상태 |
|---|---|
| 팔레트 | ✅ 확정 (40색) |
| 주인공 `Characters/heroine` | ✅ 19태그(스펙 17 + 메인 요청 `chain_pull` `arcane_charge`) |
| 이끼 고블린 `Enemies/moss_goblin` | ✅ 10태그 전부 |
| 숲 배경 `Environment/forest_bg` | ✅ 5레이어 |
| 포트레이트 `Portraits/portrait_heroine` | ✅ 리에트 v3(사용자 샘플), 표정 5종(neutral·focus·hurt·smile·reveal) |
| 카드 일러스트 8 `Cards/card_*` | ✅ 8장 |
| 아이소메트릭 필드 시험 세트 `Field/iso_*` + `heroine_field` + `moss_goblin_field` | ✅ 17파일 (보기 시험용, 정식 에셋 아님) |
| 탑다운 필드 시험 세트 `Field/top_*` + `heroine_top` + `moss_goblin_top` | ✅ 17파일 (보기 시험용) |
| **전체** | **12/12 파일, `python ArtSource/tools/verify.py` 전부 OK (크기·태그·프레임 수·ms·타격 프레임·40색 팔레트·반투명 없음)** |

- 미리보기: 전체 `ArtSource/previews/contact_sheet.png`(실제 .aseprite를 Aseprite CLI로 다시 읽어 만든 시트, 재생성 `python ArtSource/tools/contact_sheet.py`), 장면 목업 `ArtSource/previews/scene_mockup.png`(배경+주인공+고블린, 바닥선 y=24, 대치/경합/slash 타격/반격). 태그별 4배 GIF: `ArtSource/previews/characters/heroine__<태그>.gif`, `enemies/moss_goblin__<태그>.gif`, `portraits/`, `cards/cards_sheet.png`, `environment/forest_bg_layers.png`.
- PixelLab 사용(사용자 지시 "pixellab 사용해"): 이번 세션 약 **184생성**(잔여 387, 12/20 리셋). 디자인 후보(주인공 2회·고블린 1회), 뼈대 애니(주인공 10작업·고블린 4작업), 배경 1, 포트레이트 2, 카드 8.

## 수정 이력 (2026-11-24, 첫 완료 후)
- **외곽선 통일**(사용자: "도트 외곽선 색상이 좀 안맞는거같은데, 그것도 맞춰"): 주인공의 바깥 외곽선이 잉크 0·남색 1·코트 a·보라 4로 섞여 있었고 프레임마다 비율이 달랐음(고블린은 거의 0). `ArtSource/tools/outline_fix.py`로 두 캐릭터의 **바깥 테두리를 잉크 `0` 하나로**(UI 틀의 검은 선과 같은 색) 통일. 어둡거나 안쪽보다 어두운 테두리 픽셀만 바꾸고, 안쪽 선·밝은 가장자리(머리 광택·칼 반짝임·이끼 끝)는 그대로. 결과: 주인공 테두리 94%, 고블린 85%가 0.
- **stance 뒷다리 구멍**(메인 제보): 코트 자락 흔들림을 "옮기기"로 만들다 경계 열 x=29(y38~45)에 1px 틈이 생겼음 → "늘리기"로 바꿔 해결. `verify.py`에 **1px 틈 검사** 추가(좌우/위아래가 불투명한데 혼자 투명한 픽셀이 3줄 이상). 칼·손이 얼굴/코트에서 1px 떨어진 의도된 틈 8곳(walk_in 1·3·5·7, slash 1, buff 2·3·5)은 허용 목록(arcane_slash 1은 v2로 바뀌며 빠짐).
- **하늘 줄무늬**(메인 제보): 배경 13~22행 x102~161의 시안·흰 체크무늬 띠는 AI 잡티 → 하늘색으로 정리. 34~37행 분홍 점선은 안개 디더링이라 유지.
- **카드 태그 자리**(UI 세션): 카드 틀의 종류 태그가 일러스트 왼쪽 아래 22×10(x0~21, y38~47)을 덮음 → chain_thrust(c07)·arcane_slash(c04)·hone(c10)·rune(c01)을 그 자리가 빈 후보로 교체. 틀에 얹은 확인: `ArtSource/previews/cards/cards_in_frames.png`.
- **포트레이트 교체**(사용자: "옆모습말고 3/4 사선" → "좀더 애니메이션풍으로?" → **F 선택**): 3/4 사선 애니풍(큰 눈, 앞머리로 한쪽 눈 가림, 초승달 핀). 224로 그려 112로 줄인 1px 디테일, 배경 투명. 표정은 F의 눈(x75~85, y41~50)·입(x66~71, y64~65)을 손으로 바꿈. 후보: `ArtSource/previews/portraits/portrait_anime_candidates.png`.
- PixelLab 추가 사용 60생성(포트레이트 6안) → 잔여 약 327.
- **`chain_pull` 추가**(메인 요청, 사용자: 사슬이 먼저 튀어나가 적에게 닿은 다음 사슬을 당기며 날아가 공격): 3·80 루프 태그를 `chain_thrust` 뒤에 추가(PixelLab 2생성). 스펙 표에는 없는 태그라 ASSET_SPEC 반영은 메인 몫. verify에도 등록.
- **패링 낮게**(FX 세션 제안): 예전 패링은 칼을 위로 세워 받아서 낮게 들어오는 고블린 attack 5번째(칼끝 높이 +5)와 맞닿는 느낌이 약했음 → 앞아래에서 수평으로 받는 자세로 다시 생성(PixelLab 3생성, `heroine_poses_core.parry_low`). 2번째 칼끝 (+14,+12).
- **마력 베기 전용 모션**(메인 요청, 사용자: "마력베기와 같이 강력한 공격카드는 모션을 개별로 만들어"): 예전 `arcane_slash`는 `slash`와 실루엣이 거의 같았음 → 제자리 기술로 다시 만듦(PixelLab 3생성 → 잔여 약 319, 작업 `bbe2f4fa`, 원본 `ArtSource/pixellab/heroine/anim/arcane_v2`). 새 태그 `arcane_charge` 4·90 루프(낮게 웅크리고 칼을 몸 뒤·허리 옆으로 당김) + `arcane_slash` 9·60(한 발 깊게 내딛으며 크게 가로 베기 → **4번째 = 방출**(팔 끝까지 앞으로, 칼 수평, 뒷손은 뒤로 펼친 T자) → 5·6 유지 → 7·8 복귀 → 9 = stance). 손본 곳: 모으기·끌기 프레임에 AI가 숨긴 칼날을 그려 넣음, 방출 프레임 등 뒤의 AI 궤적(라벤더 띠)을 지우고 앞 칼날을 9px 수평 칼로 다시 그림, 유지 2프레임은 방출 프레임 그대로(2번째는 1px 내려앉음)라 흔들리지 않음, AI 모으기 1번째는 1px 떠 있어 루프에서 튀어서 빼고 2·3·4·3 왕복 루프로 씀. 비교: `ArtSource/previews/characters/heroine_arcane_vs_slash.png`, 흐름: `heroine_arcane_sequence.gif`. 예전 원본 `arcane_slash_v1`은 보관만(안 씀).
- **초상 후보(리에트, 진행 중)**(메인 요청, 사용자: "스토리에서 확정된 주인공의 묘사와 함께 Portrait도 수정이 필요할거같은데"): 설정집 4.1 기준(열아홉쯤 숙련 용병, 표정이 거의 없음, 스승의 낡은 코트를 줄인 것). `neutral` 후보 3개를 지금 F와 나란히: `ArtSource/previews/portraits/portrait_riet_candidates.png`. A = F를 손으로(볼터치 뺌, 위 눈꺼풀 1px 무겁게, 깃 끝 해짐, 어깨 기운 자국) · B = AI(F를 참고 이미지로, 얼굴 길고 차분, 큰 깃, 어깨에 바랜 자국) · C = AI(더 어른스럽게, 눈꺼풀 무겁고 입은 일자). 머리핀 위치는 그대로. → **사용자가 C 선택**, `portrait_heroine.aseprite`를 C로 교체(아래 포트레이트 절). PixelLab 20생성(잔여 약 232). 만드는 법 `ArtSource/src/portraits/portrait_riet_cands.py`, 원본 `ArtSource/pixellab/portrait/v4/`. **표정 절제**(사용자: "표정도 캐릭터 컨셉에 맞게 다시 다듬어야할듯? 좀 감정이 많아보이는데"): 후보마다 시안을 같은 그림에 — neutral(눈꺼풀을 내려 반쯤 차분한 눈: A 2px·B 1px·C 그대로, 볼터치 없음, 입 일자) · blink(일자 눈꺼풀 선) · focus(neutral에서 눈꺼풀만 2px 더) · hurt(눈을 가늘게 + 아래 눈꺼풀 1px 올림 + 안쪽 눈썹 1px 내림 + 다문 입을 조금 진하게·넓게, 입 벌림·질끈 감기 없음) · smile(입꼬리만 1px, 볼터치는 112px에서 흉터처럼 보여서 뺌). 비교 그림은 2배(= 화면에 실제로 보이는 크기).
- **새 초상 그림 픽셀화 시험**(사용자: 새 일러스트를 "chunkxel로 해상도 유지시켜서 픽셀화"): chunkxel이라는 도구는 찾지 못해 직접 처리(`ArtSource/src/portraits/chunk_pixelate.py`, 외부 업로드 없음). 원본(1122×1402, 일정한 픽셀 격자가 없는 AI 그림, `ArtSource/pixellab/portrait/user_ref/riet_v5.webp`)을 같은 크기 그대로 N×N 블록으로: 배경 분리 → 팔레트 대응 → 블록마다 다수결(어두운 선 가중) → 외딴 점 정리. 블록 10px(= 112×140 격자, 게임 초상 폭 112와 같음)·8px(140×175) × 팔레트 2종(게임 40색 / 그림에서 뽑은 40색). 비교 `ArtSource/previews/portraits/riet_v5_chunk_compare.png`, 얼굴 확대 `riet_v5_chunk_face.png`, 결과 `riet_v5_chunk_<팔레트>_n<N>.png`(원본 크기)·`..._grid.png`(작은 격자, 배경 투명). 게임 파일은 안 바꿈. → 이어서 사용자가 말한 **Chunckxel**(NexusBreaker의 Aseprite 확장, 다른 세션 제작)로도 돌림(헤드리스, 읽기만): 자동 검출은 격자 없는 그림이라 칸 3×6px로 잘못 잡힘 → 칸을 수동 10px·8px로 주니 원본색(라벤더 머리·시안 눈·금핀·입선)이 제 버전보다 잘 남음. 비교 `riet_v5_chunckxel_compare.png`, 얼굴 `riet_v5_chunckxel_face.png`, 원본 크기 결과 `riet_v5_chunckxel_n10_c1.png` 등, 후보·점수 `ArtSource/previews/portraits/chunckxel/`.
- **새 초상 그림 2(riet_v6) Chunckxel**: 자동 검출은 또 칸 3×4px(격자가 섞인 그림) → 블록 경계를 재 보니 머리·옷은 약 17px, 얼굴은 더 잘게 섞인 그림. 칸 17px은 눈이 뭉개지고, **칸 8.5px(113×155 격자)이 얼굴·머리 결 모두 살아 가장 좋음**. 비교 `ArtSource/previews/portraits/riet_v6_chunckxel_compare.png`·`_face.png`, 원본 크기 `riet_v6_chunckxel_8_5px.png`.
- **Aseprite 실시간 MCP 연결**(사용자 요청 "Aseprite mcp연결 진행해봐"): aseprite-live-mcp(oaktreegames, MIT) 설치 — 저장소 `C:/Users/imjun/Tools/aseprite-live-mcp`(전용 가상환경, `mcp<2` 고정: 2.x에서 FastMCP 이름이 바뀌어 서버가 안 뜸), Claude Code 로컬 범위(Cardian 전용) 등록 `aseprite-live`(live 모드), 연결 스크립트 `%APPDATA%/Aseprite/scripts/claude-bridge.lua`, 중계 서버 127.0.0.1:9877/9878(내 컴퓨터 안에서만). 시험 파일 `ArtSource/scratch/live_test_riet.png`(게임 파일 아님). `.meta`를 만드는 Unity 내보내기 도구는 쓰지 않음(규칙).

## 주인공 `Assets/Art/Characters/heroine.aseprite`
- 외형 확정(2026-11-24, 사용자 선택): PixelLab Pro 후보 `cand2/c06`, 코트만 남색 램프로 바꿈(`2→a`, `3→b`). 얼굴·칼은 원본 그대로(사용자: "그냥 원본쓰자").
- 몸 키 27px(머리 10px), 캔버스 64×48, **발 = 캔버스 아래 가운데(x≈32, 맨 아래 줄 y=47)**, 오른쪽을 봄. 레이어 1장(`body`).
- 만드는 법: PixelLab `animate_with_skeleton_v3`(뼈대 28관절: 몸·팔·다리·칼 3점·코트 3점·머리카락 3점)에 우리가 짠 키프레임(`ArtSource/src/characters/heroine_poses*.py`)을 넣어 생성 → 다시 그리지 않고 팔레트만 맞춤(`ArtSource/tools/pl_import.py`, 기준 프레임에 쓰인 색으로만) → 손질(`ArtSource/src/characters/heroine.py`).
  - 숨쉬기 루프(`idle` `stance`)와 경합 떨림(`clash`)은 키 프레임 1장을 1px씩 옮겨 만듦 → 루프가 깜빡이지 않음.
  - AI가 칼날을 빠뜨린 프레임(slash 1, counter 5·6, arcane_charge 전부, arcane_slash 2·4~6)은 같은 2px 칼날로 손으로 그려 넣음. slash 2는 칼이 머리 뒤에 숨은 프레임.
- 재생성: `python ArtSource/src/characters/heroine.py` (원본 프레임 `ArtSource/pixellab/heroine/anim/*`).

| 태그 | 프레임·ms | 루프 | 메모 |
|---|---|---|---|
| `idle` | 6·120 | 루프 | 칼을 아래로 내린 편한 자세, 숨쉬기 |
| `ready` | 4·90 | 1회 | 칼을 들어 자세 잡기(코트가 펄럭이며 열림) → 끝 프레임 = `stance` 1번과 같음 |
| `stance` | 4·150 | 루프 | 칼을 앞으로 겨눔, 숨쉬기 + 코트 자락 1px 흔들림 |
| `slash` | 8·60 | 1회 | 1 칼 세움 → 2 머리 뒤로 감음 → 3 내딛으며 휘두름 → **4 타격**(깊은 런지, 칼 앞으로) → 5·6 마무리 → 7 복귀 → 8 = stance |
| `parry` | 4·50 | 1회 | (v2) 1 칼을 앞아래로 → **2 낮게 수평으로 받음**(칼끝 발 기준 (+14,+12), 고블린 attack 5번째의 낮은 칼과 맞닿는 높이) → 3 밀려 살짝 내려감 → 4 위로 밀어 올려 `clash` 자세로 이어짐 |
| `clash` | 4·80 | 루프 | 칼 맞대고 앞으로 기댐, 상체가 1px 원을 그리며 버팀 |
| `clash_push` | 3·50 | 1회 | 1 크게 밀어붙임 → 2 되돌아옴 → 3 = `clash` 1번 |
| `counter` | 8·50 | 1회 | 1·2 칼을 낮게 뒤로 → 3 올려 베기 → **4 타격**(크게 내딛음, 칼 앞위로) → 5·6 칼이 위로 따라감 → 7 내림 → 8 = stance |
| `hurt` | 4·70 | 1회 | 뒤로 젖혀지며 밀려남 → 4번째가 stance 근처 |
| `walk_in` | 8·90 | 루프 | 칼을 내린 채 걷기(이동은 코드). 긴 코트라 다리 움직임은 작음 |
| `chain_thrust` | 8·60 | 1회 | 1 웅크림 → 2 뒷손으로 사슬단검 던짐 → 3·4 끌려가며 대시 → **5 타격**(찌르기, 칼 수평) → 6 유지 → 7 복귀 → 8 = stance. 사슬·단검은 그림에 없음(`fx_chain`이 그림) |
| `chain_pull` | 3·80 | 루프 | (추가, 메인 요청) 사슬에 끌려 날아가는 자세: 뒷손을 앞으로 뻗어 사슬을 쥠(손 발 기준 (+14~15, +17~18)), 몸이 앞으로 크게 기울고 발이 3px 뜸, 코트·머리가 뒤로 날림, 칼은 허리에서 앞으로. `chain_thrust` 2번째(던지기) 뒤 날아가는 동안 반복 → 5번째(찌르기)로 |
| `arcane_charge` | 4·90 | 루프 | (v2, 메인 요청) 마력 모으기: 낮게 웅크리고 칼을 몸 뒤·허리 옆으로 당김, 앞손은 앞으로. 칼날이 등 뒤 코트 위로 비스듬히 보임 — 칼 손잡이 쪽 (−4, +10) ~ 칼끝 (−12, +13)(발 기준). 코트·머리가 살짝 날림. 마력 빛은 `fx_arcane_charge` |
| `arcane_slash` | 9·60 | 1회 | (v2) 1 웅크린 채 앞발을 듦 → 2 깊게 내딛고 칼은 허리 뒤에 끌림 → 3 몸을 돌려 휘감음(칼날은 정면을 향해 안 보임) → **4 방출**(팔을 끝까지 앞으로, 칼 수평, 뒷손 뒤로 — 초승달 검기 `fx_arcane_wave`가 나가는 프레임) → 5·6 뻗은 자세 유지(6은 1px 내려앉음) → 7·8 복귀 → 9 = stance |
| `buff` | 6·80 | 1회 | 칼을 세우고 뒷손으로 칼날을 쓸어 올림(룬 빛은 `fx_buff`) → 6 = stance 근처 |
| `guard` | 4·80 | 1회, 끝 유지 | 웅크리며 칼을 앞으로 수평에 가깝게 들어 막기 |
| `potion` | 6·90 | 1회 | 칼은 내린 채, 뒷손으로 갈색 약병을 입에 댐(2~4) → 6 = idle 자세 |
| `death` | 8·100 | 1회, 끝 유지 | 비틀 → 무릎 → 칼을 땅에 → 앞으로 엎어짐(6~8 엎드린 자세, 칼은 옆에) |
| `victory` | 6·120 | 1회 | 칼 털기(1·2) → 세워 듦(3·4) → 내림 → 6 = `idle` 1번 자세(그대로 idle로 이어짐) |

- 추가 타격 지점(발 기준): `chain_thrust` 5번째 칼끝 (+22, +13) · `arcane_slash` **4번째(방출) 칼끝 (+25, +12)** = 캔버스 (57,35), 칼날은 x49~57·y34~37의 수평 칼(유지 5번째 같음, 6번째는 (+25, +11)) · `guard` 4번째 칼끝 (+15, +17).
- 스펙과 다른 점: `arcane_slash`(9·60, 방출 4번째)·`arcane_charge`·`chain_pull`만 메인 요청으로 다름(아래 "스펙과 다른 점"). 나머지 프레임 수·ms·타격 번호는 스펙 그대로. `victory`는 칼집이 없는 디자인이라 "집어넣기" 대신 칼을 내려 idle 자세로 끝냄. `walk_in`은 걷는 폭이 작은 편 — 더 크게 원하면 다시 뽑을 수 있음.

- 타격 지점(캔버스 px, 발 기준 = 캔버스 x−32, 47−y): `slash` 4번째 칼끝 (51,38) → 발 기준 (+19, +9) · `counter` 4번째 칼끝 (50,26) → (+18, +21) · `clash` 1번째 칼끝 (47,26) → (+15, +21), `clash_push` 1번째 (50,26) → (+18, +21). 경합 스파크(`fx_clash_spark`)는 칼끝보다 2~4px 안쪽, 대략 발 기준 (+12~+14, +19)이 칼이 맞닿는 곳.
- 몸이 움직이는 범위: 런지 프레임에서 몸통이 +3~4px 앞으로 나감(코드 이동 없이 그림 안에서). 코트 자락이 뒤로 최대 x=19까지 펄럭임.

### 카드 핵심 모션 6종 합침 (2026-11-30, 메인 요청 — 사용자 승인된 카드 모션, 초기 제작 세션이 그림)
- `ArtSource/incoming/heroine/<태그>/`(f*.png + `ms_frames.txt`)를 `heroine.py`로 그대로 합쳐 `Assets/Art/Characters/heroine.aseprite`를 다시 만듦 → **태그 27개 · 151프레임**. 새 태그는 맨 끝(파일 프레임 120~151, 1부터 셈).
- 프레임 그림은 손대지 않음(64×48, 40색, 반투명 0, 발 = 아래 가운데 47줄 — `crush` 2~4번째만 공중). 겉 테두리 통일(`unify_outline`)로 `star_cleave` 2번째의 1px만 잉크 `0`으로 바뀜.
- 기존 21태그는 다시 만든 뒤에도 **픽셀·프레임 시간 모두 그대로**(대조 확인). `.meta`는 그대로. 되돌리기: `Backups/heroine_before_core_tags_20261130/heroine.aseprite`.

| 태그 | 프레임 · ms | 타격·방출(태그 안 번호) | 루프 |
|---|---|---|---|
| `flash_cut` | 5 · 300 60 200 120 120 | ② 돌진 / ③ 뒤 자세 | 1회 |
| `crush` | 6 · 100 80 100 60 160 120 | ⑤ (②~④ 공중 그림이라 코드로 띄우지 않음) | 1회 |
| `mana_burst` | 5 · 120 120 80 160 120 | ③ | 1회 |
| `star_cleave` | 6 · 120 150 60 80 140 120 | ④ | 1회 |
| `chain_frenzy` | 6 · 70 70 70 70 100 140 | — (연출 코드가 ①~④를 돌림) | **루프** |
| `throw` | 4 · 100 80 100 100 | ② 놓는 순간 | 1회 |

- 고친 곳: `heroine.py` — `ORDER` 끝에 여섯 이름, `incoming_tags()`가 `ms_frames.txt`(프레임마다 ms)를 읽음(없으면 전처럼 `ms.txt` 하나). `verify.py` `HEROINE`에 여섯 태그(프레임 수만, ms는 프레임마다 달라 비움) → verify OK.
- 확인 그림 `ArtSource/previews/characters/heroine_core_tags_merged.png`(합친 파일에서 다시 읽은 것, 타격 프레임 빨간 테두리), 태그별 GIF `heroine__<태그>.gif`.
- 루프 여부는 Aseprite 태그에 없으므로 메인 코드(애니 세트) 몫 — `chain_frenzy`만 루프.

## 이끼 고블린 `Assets/Art/Enemies/moss_goblin.aseprite`
- 외형: PixelLab Pro 후보 `goblin/cand1/c02`(청록 피부, 긴 귀, 머리·어깨 이끼, 놋쇠 고글+시안 렌즈, 녹슨 톱날 태엽 칼). 64×48, **발 = 아래 가운데(y=47)**, **왼쪽을 봄**(그림 자체). 레이어 1장 `body`.
- 키 27px(이끼 뭉치 포함). 스펙 22~26보다 1px 큼 — 주인공과 같은 높이라 대치가 잘 보여서 그대로 둠(줄여야 하면 말해 주세요).
- 만드는 법은 주인공과 같음(뼈대 20관절, `ArtSource/src/enemies/goblin_poses.py` → `moss_goblin.py`).

| 태그 | 프레임·ms | 루프 | 메모 |
|---|---|---|---|
| `idle` | 6·130 | 루프 | 칼을 어깨에 걸침, 숨쉬기 |
| `walk_in` | 6·100 | 루프 | 칼을 어깨에 걸치고 걷기(이동은 코드) |
| `ready` | 4·90 | 1회 | 어깨의 칼을 앞으로 들어 자세 → 끝 = `stance` 1번 |
| `stance` | 4·150 | 루프 | 칼을 앞위로 겨눔, 숨쉬기 |
| `attack` | 8·70 | 1회 | 1·2 칼을 머리 뒤로 → 3 뛰어오름 → 4 내려침 → **5 타격**(낮게 앞으로) → 6 박힘 → 7 들어올림 → 8 = stance |
| `clash` | 4·80 | 루프 | 칼 맞대고 앞으로(왼쪽) 기댐, 상체 1px 떨림 |
| `clash_push` | 3·50 | 1회 | 밀려남 → 버팀 → 3 = `clash` 1번 |
| `stagger` | 4·80 | 1회 | 패링당해 칼이 위로 튕기고 뒤로 휘청 → 낮게 → 균형 → 4 = stance 근처 |
| `hurt` | 4·70 | 1회 | 뒤로 젖혀짐 |
| `death` | 8·90 | 1회, 끝 유지 | 비틀 → 칼을 떨어뜨림 → 뒤로 넘어가 눕기(4~8). AI 8번째가 깨져 7번째를 유지 |

- 타격 지점(발 기준, 왼쪽이 −): `attack` 5번째 칼끝 (−28, +5) — 주인공 쪽으로 낮게 휘두름. `clash` 1번째 칼끝 (−21, +24).

## 적 명암 보강 — 14개 파일 적용 (2026-11-30, 메인 요청 — 시안 승인 "B안으로 전부 적용")

메인 검사(pixel-artist 기준): 적 그림 안쪽 명암 폭(L* 10~90%)이 리에트·NPC(59~88)보다 좁아, 회색조에서 고블린 피부·옷·다리가 한 덩어리로 보였음. 기준은 맞닿은 재질끼리 L* 12 이상, 폭 약 60, 파스텔 배경보다 어두운 형체 유지, 빛은 왼쪽 위, 40색 그대로.
- **방식**: 각 빌드 스크립트가 만든 프레임(옛 파일과 픽셀까지 같음 — 14개 모두 대조 확인) 위에 `ArtSource/src/enemies/enemy_value.py`의 명암 단계를 내보내기 직전에 한 번 더 거침. 빌드 스크립트 `main()`에 연결해 둠(`moss_goblin.py` · `goblin_variants.py` · `ch2/vine_slinger.py` · `ch2/gear_rat.py` · `field/field_chars.py`(고블린만) · `field/top_field.py`(고블린만)) → 스크립트를 다시 돌려도 명암이 유지됨. `rust_fang`은 파이썬 꼭두각시라 `rust_fang.py`의 부위별 색 단계(`SKIN_HEAD` `SKIN_UP` `LEG` `LEG_FAR`)로 바꿈.
  - **전투 고블린**(`moss_goblin` `_small` `_big` `stander` `vine_slinger`): 프레임마다 그 프레임을 만든 **포즈 뼈대**(`goblin_poses.py`, `_small`·`_big`은 발 기준으로 같은 비율로 줄이고 늘림)에서 가장 가까운 뼈로 청록 피부를 머리·몸통·팔·다리로 나눔(머리 뼈는 목 위에서 시작). 머리·몸통·팔은 한 단계 밝게, 그 왼쪽 위 절반은 한 단계 더(입·눈구멍 같은 `o`는 그대로), 다리는 한 단계 어둡게. 허리 천은 윗변 밝게·아래로 그늘(이끼 `z y p o` · `_big` 녹 `j i 2` · `vine_slinger` 담쟁이 `l k 2`). `stander`는 이끼가 온몸 윗변을 덮은 그림이라 천 처리는 뺌. 고글·눈·놋쇠·무기·외곽선은 그대로.
  - **필드·탑다운 고블린**(32×32, 늘 서 있음): 같은 처리를 띠로 — 머리 = 피부 맨 윗줄부터 키의 36%, 다리 = 발에서 키의 30%.
  - **기어쥐**(`gear_rat`, `gear_rat_field`, **B안**): 털을 세로줄마다 등(밝음 `5`) → `4` → `3` → `2` → 배(`1`)로, 주둥이 `u`/`v`, 발가락 분홍 `8`. 앞·뒤 모습(`idle_s` `idle_n`)은 주둥이 처리 없이.
  - **숨쉬기·떨림 태그**(전투 `idle` `stance` `clash`, 필드 `idle*`): 1번째 프레임만 칠하고, 나머지는 원래와 같은 "윗몸 1px 이동"을 칠한 그림에 그대로 적용(외곽선을 다시 그린 몇 픽셀만 그 프레임에서 칠함) → **한 장 + 1px 숨쉬기** 규칙 그대로, 프레임 사이 경계가 튀지 않음.
- **지킨 것(전부 대조 확인)**: 14개 모두 태그·프레임 수·프레임 시간·실루엣(불투명 범위) 그대로 = 발 기준점·타격 프레임 그대로, 팔레트 밖 색 0. `.meta` 그대로. 되돌리기: `Backups/enemy_value_before_20261130/<이름>.aseprite`를 덮어쓰기(+ 위 스크립트들의 명암 연결 줄을 빼기).

| 파일 | 명암 폭 전 → 후 | 평균 L* 전 → 후 |
|---|---|---|
| `moss_goblin` | 54 → 70 | 38 → 47 |
| `moss_goblin_small` | 60 → 76 | 39 → 46 |
| `moss_goblin_big` | 45 → 76 | 34 → 43 |
| `stander` | 61 → 61 | 38 → 46 |
| `vine_slinger` | 45 → 76 | 33 → 42 |
| `rust_fang` | 45 → 60 | 35 → 35 |
| `gear_rat` | 44 → 51 | 30 → 34 |
| `moss_goblin_field` | 59 → 76 | 38 → 45 |
| `moss_goblin_small_field` | 60 → 76 | 39 → 44 |
| `moss_goblin_big_field` | 45 → 71 | 32 → 38 |
| `stander_field` | 68 → 68 | 35 → 41 |
| `vine_slinger_field` | 45 → 76 | 32 → 40 |
| `moss_goblin_top` | 60 → 76 | 38 → 46 |
| `gear_rat_field` | 26 → 51 | 30 → 34 |

- 잰 법: 메인 `pa_value.py`와 같음(`idle*`·`stance*` 프레임, 외곽에서 2px 안쪽 픽셀, L* 90% − 10%). `stander`는 원래 61로 기준을 넘었고(이끼 옷 `z`가 밝은 쪽 끝) 폭은 그대로지만 얼굴·몸이 밝아져 이끼·다리와 갈림. 쥐는 사용자가 고른 B안(바닥보다 어둡게)이라 51.
- 확인 그림 `ArtSource/previews/enemy_value/`: `value_after_idle.png`(14개 1번째 대기, 색·회색조 전/후) · `value_after_moves.png`(전투 움직이는 태그: 고블린 attack·walk_in·death, big attack, small stagger, stander hurt, vine attack, 쥐 attack, rust_fang attack_big) · `value_after_moves_field.png`(필드 walk_in·idle) · GIF `value_after_<파일>__<태그>.gif`(왼쪽 전, 오른쪽 후) · 수치 `value_after_numbers.txt`. 시안 때 그림(`value_mock_*`)과 스크립트(`enemy_value_mock.py`)는 그대로 둠.

## 숲 배경 `Assets/Art/Environment/forest_bg.aseprite`
- 240×140, 1프레임, 레이어(아래→위) `sky` `far` `mid` `ground` `front`. 원본: PixelLab Pro 장면 1장(`ArtSource/pixellab/bg/scene_v1.png`) → `ArtSource/src/environment/forest_bg.py`.
- **바닥선 y=24(아래에서) = 돌다리 길 위**: 원본을 11px 위로 올리고 아래 11줄은 다리 벽돌을 이어 그림(맨 아래 3줄은 다리 밑 그림자). 장면 목업에서 발이 길 위에 섬을 확인.
- 레이어 나눔: `sky` = 불투명 그라데이션 + 보이는 하늘 / `far` = 가운데의 옅은 안개 숲·유적 / `mid` = 양쪽 나무·돌 아치·붉은 나무·난간·뒤쪽 풀 / `ground` = 돌다리 길과 벽(행 111~139) / `front` = 위쪽 양 끝 나뭇잎(캐릭터 위에 그림). **다섯 장을 합치면 원본과 픽셀 단위로 같음**(스크립트가 검사).
- 캐릭터가 서는 가운데(x 40~200, y 24~80)는 원래 안개라 명도 대비가 낮음. 패럴랙스로 레이어를 움직이려면 경계가 거친 곳(far↔mid, front 상자 경계)이 있으니 **정지 배경으로 쓰는 걸 권장**. 살랑임 `loop` 태그는 넣지 않음(선택 항목).

## 포트레이트 `Assets/Art/Portraits/portrait_heroine.aseprite` — 리에트 (v3, 2026-11-24 사용자 샘플)
- 사용자: "저 도트아트를 가렸던 머리를 올린 포트레이트로 지정하고, 나머지 눈 가린버전의 다양한 표정들을 ... 저 샘플을 가지고 재창조". UI 격자 112×112, 배경 투명, 게임 팔레트 40색.
- 만드는 법(`ArtSource/src/portraits/portrait_riet_v6.py`): 사용자 샘플(`ArtSource/pixellab/portrait/user_ref/riet_v6.png`, 1122×1402 "도트 스타일" 그림) → **Chunckxel**(칸 8.5px, 113×155 격자) → 머리카락 사이로 보이던 배경 구멍(6px 이상 덩어리) 투명 → 게임 팔레트 대응(분홍·빨강·초록 제외: 목 그늘이 피부색으로) → 위 112줄 자르기.
  - 머리색: 샘플은 라벤더지만 팔레트로 옮기면 회청색(설정집 "푸른 기가 도는 은발", 전투 그림과 같음).
  - `reveal` = 샘플 그대로(앞머리 올림, 두 눈 다 보임).
  - 눈 가린 바탕 = 그 눈 위치 상자(x46~74, y46~68)만 PixelLab inpaint로 "앞머리가 오른쪽 눈을 덮고 뺨 위에서 끝남"(2안 중 b: a는 뺨에 흰 얼룩) → 팔레트 대응 후 상자만 얹음.
- 표정(눈 가린 바탕 + 보이는 왼쪽 눈 x79~89 · 입 y80만 바꿈, 절제 기준 그대로):

| 태그 | 프레임 | 내용 |
|---|---|---|
| `neutral` | 2 (3000 / 120 ms) | 샘플 그대로의 무표정 / 깜빡임 = 손으로 그린 일자 눈꺼풀 선(눈 폭 안에서 끝남, 얼굴 윤곽선 x89~90은 그대로 — 처음 자동 선이 옆머리까지 나가서 고침) |
| `focus` | 1 | 위 눈꺼풀 2px 내려옴 |
| `hurt` | 1 | 눈꺼풀 2px + 아래 눈꺼풀 올림 + 안쪽 눈썹 1px 내림 + 다문 입을 조금 진하게 |
| `smile` | 1 | 입꼬리만 1px |
| `reveal` | 1 | 앞머리 올린 샘플 그대로(은빛 오른쪽 눈 보임) |

- 미리보기: `ArtSource/previews/portraits/portrait_riet_expressions.png`(6프레임 2배·1배·얼굴 확대). PixelLab 20생성(inpaint 2안) → 잔여 약 193.
- 이전 판 백업(안 씀): F `ArtSource/backup/portrait_heroine_F.aseprite`, C안 `ArtSource/backup/portrait_heroine_C.aseprite` + 만드는 법 `portrait_heroine_C.py`.

## 카드 일러스트 `Assets/Art/Cards/card_<id>.aseprite` — v2 행동 일러스트 (2026-11-24)
- UI 격자 64×48, 1프레임, 레이어 `art`, 배경 불투명(어두운 남색, 대부분 비네트) — 카드 틀 안 창을 꽉 채움.
- **v2 (지금)**: 메인 요청 — 사용자: "사물만 넣지말고, 그림자 음영처리된 도트 캐릭터가 모션을 취하는 일러스트로". 시안(채색형 / 실루엣형) 중 사용자가 **채색형** 선택.
  - 주인공(리에트)이 카드 행동을 하는 그림. PixelLab Pro 64×48, 카드당 16장(참조 = 주인공 스프라이트 + v1 slash 카드). 원본 `ArtSource/pixellab/cards_action/<id>/cNN.png`, 후보 시트 `ArtSource/previews/cards/action_cands_<id>.png`.
  - 고른 것(`ArtSource/src/cards/cards.py`의 `PICK`, 바꾸려면 PICK만 고치고 다시 실행): slash c03(내려베기 + 흰 초승달 궤적) · chain_thrust c01(돌진하며 사슬단검 던지기) · arcane_slash c00(몸을 낮춰 청록 마력 궤적으로 베기 — 사용자 지정, 처음 고른 건 c04) · hone c06(칼날에 불꽃 튀기며 날 세우기) · rune = arcane_slash 묶음 c08(손으로 칼날에 청록 마력을 불어넣기 — 사용자 지정, 처음 고른 건 rune c06) · guard c06(육각 방벽으로 막기 + 충격) · potion c04(약병 마시기) · parry = arcane_slash 묶음 c05(칼로 방패를 받아치며 청록 충격 — 사용자 지정, 시안 때 고른 건 parry c03).
  - 비교 `ArtSource/previews/cards/cards_v1_vs_v2.png`, 8장 모음 `cards_sheet.png`. 왼쪽 아래 종류 표시 자리(x0–21, y38–47)에는 발·코트·어두운 배경만 들어감(chain_thrust 뒷발, rune 손목 끝이 살짝 걸침, arcane_slash c00은 청록 궤적 끝이 이 칸을 지나감). `PICK`에 `<폴더>/cNN`을 쓰면 다른 카드 묶음의 후보도 고를 수 있음.
  - 스타일 차이: chain_thrust·hone·rune·guard는 머리가 더 큰 SD 비율로 나옴. chain_thrust만 배경이 비네트 없는 단색 남흑색.
  - 시안 시트 `card_action_candidates.png`(v1 | 채색형 | 실루엣형)와 조립 스크립트 `cards_action.py`는 기록용으로 남김. 실루엣 후보 `parry_sil`은 막대 인형처럼 나와 안 씀.
  - PixelLab 사용 90 gens(시안 40 + 나머지 5장 50).
- **v1 (사물만, 백업)**: `ArtSource/backup/cards_objects/card_<id>.aseprite`. 원본 `ArtSource/pixellab/cards/<id>/`, `cards.py`의 `OLD_PICK`·`old_card()`로 다시 만들 수 있음. slash(은빛 칼 + 초승달 궤적) · chain_thrust(사슬단검) · arcane_slash(청록 궤적) · hone(숫돌 + 불꽃) · rune(룬 원) · guard(육각 방벽) · potion(빨간 약병) · parry(칼 vs 톱날 칼).
- 이야기 카드(chain_hook·deft_parry·carrier_knot)는 나중에 같은 v2 방식으로.

## 아이소메트릭 필드 시험 세트 (2026-11-24, 메인 요청 — 사용자: "아이소메트릭쪽의 가능성을 봐보고싶네")
정식 에셋이 아니라 "아이소메트릭으로 가면 이런 그림이 나온다"를 보기 위한 최소 세트. 파일 이름·규격은 메인 시험판(`IsoField.cs`) 그대로라 넣으면 임시 그림 대신 바로 쓰임.
- 비교: `ArtSource/previews/field/iso_compare.png`(왼쪽 = 코드가 그린 임시 그림, 오른쪽 = 새 그림, 시험판 지도 그대로 같은 규칙으로 배치), 게임 화면 크기(320×180) 확대: `iso_closeup.png`, 캐릭터 GIF: `heroine_field__*.gif`, `moss_goblin_field__*.gif`.
- 만드는 법: `ArtSource/src/field/iso_tiles.py`(타일) · `iso_props.py`(세워진 것) · `field_chars.py`(캐릭터), 배치 미리보기 `ArtSource/tools/iso_preview.py`. 원본은 `ArtSource/pixellab/field/`.
- PixelLab 67생성(타일 9, 소품 30, 주인공 16, 고블린 12) → 잔여 약 252.
- **반복 무늬 줄임**(사용자: "맵 타일에 반복되는 패턴이 너무많아서 눈이 아플수도 있겠는데"): 같은 타일이 32px마다 똑같이 반복돼 점·돌 무늬가 격자로 보였음 → ① 풀 윗면을 AI 점무늬 대신 **밝은 청록 한 색 + 작은 풀포기·그늘 몇 개**로(마름모 가장자리에서 2px 안쪽이라 이음매 없음) ② 돌길·유적 돌의 틈 대비를 낮춤 ③ **변형 타일** `iso_grass_b` `iso_grass_c` `iso_path_b`(다른 배치·다른 돌)를 더 만들어 칸마다 섞어 쓰면 격자가 안 보임 — 섞는 코드는 메인 몫(제안: `h = (gx*73856093 ^ gy*19349663) >> 3`, `h % 개수`로 고름, 미리보기 `iso_preview.py`도 같은 식).

| 파일 | 크기 | 내용 |
|---|---|---|
| `iso_grass` (+ `_b` `_c`) | 32×32 | 블록(윗면 마름모 32×16 + 옆면 16). 밝은 청록 한 색 + 풀포기 2개·그늘 몇 점(변형마다 자리 다름), 옆면 흙(보라 갈색) |
| `iso_grass_flower` | 32×32 | **같은 풀** 위에 분홍·흰 작은 꽃 7송이 → 풀과 섞여도 이음매 없음 |
| `iso_path` (+ `_b`) | 32×32 | 라벤더 회색 둥근 돌길(틈 대비 낮춤, `_b`는 돌 배치가 다른 AI 타일), 옆면 흙 |
| `iso_stone` / `iso_stone_half` | 32×32 | 유적 돌 단(돌판 윗면 + 벽돌 옆면 + 이끼). 반 칸은 옆면 8px, 아래 8px 비움 |
| `iso_bridge` | 32×32 | 나무 널빤지 다리 |
| `iso_water` / `iso_water_2` | 32×32 | 직접 그림. 물결·반짝임이 마름모 격자 주기(32,0)(16,8)로 반복돼 옆 칸과 이음매 없음. 2번은 물결 2px 이동 + 반짝임 위치 바뀜(번갈아 표시) |
| `iso_tree` | 32×59 | 키 큰 청록 나무(뿌리 보임). 캔버스 아래 가운데 = 밑동 |
| `iso_tree_red` | 36×57 | 붉은 단풍나무(전투 배경의 붉은 나무와 같은 색) |
| `iso_pillar` | 18×40 | 부서진 유적 기둥, 밑에 이끼 |
| `iso_chest` | 18×20 | 금테 나무 상자 |
| `Characters/heroine_field` | 32×32 | `idle_se` 4·150 · `walk_se` 6·100 · `idle_ne` 4·150 · `walk_ne` 6·100 (루프). 발 = 아래 가운데. 칼을 오른손에 내려 든 채 걸음 |
| `Enemies/moss_goblin_field` | 32×32 | `idle` 4·150 · `walk_in` 6·100, 왼쪽 아래를 봄(고글·이끼·녹슨 칼) |

- 타일: PixelLab 아이소메트릭 블록(32px)이 우리 블록과 모양이 거의 같음 → 색만 우리 팔레트로 바꿈(풀 윗면은 위 "반복 무늬 줄임"대로 다시 칠함)(AI 질감·명암은 그대로 두고 **밝기 순위로** 청록/라벤더/흙 램프에 대응) → 우리 블록 모양 밖은 지우고 안쪽 구멍은 메움. `verify.py`가 블록 모양(밖 픽셀 0, 안 구멍 0)을 검사.
- 소품: 48px 한 번(16후보)에 나무·기둥·상자를 같이 뽑았는데 나무가 낮고 넓어(40×37) 숲 테두리가 덤불처럼 보여서 64px로 키 큰 나무를 다시 뽑음. 상자는 26px로 너무 커서 24px로 다시 뽑음(64후보 중 1번). 기둥은 받침 땅을 잘라냄.
- 캐릭터: PixelLab 캐릭터(pro, 36px, 전투 그림을 콘셉트로, 우리 팔레트) → 대기 = 숨쉬기 템플릿, 주인공 걷기 = "칼을 계속 내려 든 채" 직접 지시(템플릿 걷기는 절반 프레임에서 칼이 사라짐), 고블린 걷기 = 템플릿. 다시 그리지 않고 클립마다 한 번만 옮겨 발을 아래 가운데에 맞춤.
- 스펙과 다른 점(제안): 필드 주인공 키 **약 28px**(요청 약 24px) — 전투 그림(27px)과 거의 같은 비율. 나무는 32×48 대신 **약 32×58**(키 큰 나무가 숲 벽으로 더 잘 읽힘). 상자 18×20(요청 약 16×16).
- 왼쪽 방향(sw·nw)은 코드가 좌우 반전 → 칼이 왼손으로 바뀌어 보임(작은 화면에선 거의 안 보임). 신경 쓰이면 `idle_sw` 등을 따로 뽑을 수 있음(방향당 1생성).

## 1장 모른힐 마을 세트 (2026-11-24, 메인 요청 — 사용자: "1장 작업에 들어가자", `Docs/CH1_PLAN.md`)
- 스크립트 `ArtSource/src/field/village.py`(실행: `python ArtSource/src/field/village.py`). 시안 지도 `ArtSource/previews/field/village_mock.png`(게임 데이터 아님, 크기·색 확인용). verify 62/62 OK.
- 규칙은 아이소메트릭 시험 세트와 같음(`Assets/Art/Field/`, 1프레임, 타일 레이어 `tile`, 세워진 것 레이어 `prop`, 팔레트 고정).
- **바닥 타일 32×32**(손그림, 잔디처럼 차분하게):
  - `iso_dirt` / `iso_dirt_b`: 다져진 흙길(황토 한 톤 + 바퀴 자국·자갈 몇 점). 옆면은 잔디 블록의 흙 옆면, 풀 테두리는 흙색.
  - `iso_plaza` / `iso_plaza_b`: 마을 돌바닥. 칸마다 2×2 판석이 아이소 축을 따라 깔리고 줄눈이 이웃 칸으로 이어짐. `_b`는 한 줄씩 반 장 어긋난 쌓기. 옆면은 돌 기초.
- **건물·소품 원본**: PixelLab `create_image_pixflux`(장당 1, 아이소메트릭, 팔레트 견본 이미지로 색 고정) → `ArtSource/pixellab/village/<이름>.png`. 작은 바닥판(잔디·포석)이 붙어 나와서 벽 밑선 아래를 잘라 냄(`cut()` / `strip()`).
- **건물(여러 칸) — 기준점: 캔버스 아래 가운데 = 차지하는 칸 묶음의 앞(가장 아래) 꼭짓점**. 앞 칸(가장 큰 gx·gy)의 칸 중심에서 8px 아래이며, 맨 아래 줄 = 그 칸 윗면 마름모의 맨 아래 줄. W = gx 방향 칸 수, D = gy 방향 칸 수.
  | 파일 | 크기 | 차지 W×D | 메모 |
  |---|---|---|---|
  | `iso_guild` | 102×111 | 3×2 | 2층 반목조, 청록 지붕·지붕창. **오른쪽 벽(+gx 쪽)에 아치 문 + 잎 세 장 문장 간판 + 등불**, 왼쪽 벽(+gy 쪽)에 창 3개. 앞으로 한 줄 비워 두면 3×3처럼 쓰임 |
  | `iso_house_a` | 78×72 | 2×2 | 크림 벽 + 붉은 기와 + 굴뚝, 문은 오른쪽 벽 |
  | `iso_house_b` | 66×69 | 2×2 | 보라 돌벽 + 청록 지붕 + 둥근 창, 문은 오른쪽 벽 |
  | `iso_gate` | 72×60 | 3×1 (gx 방향) | 나무 문(열린 문짝·등불). **가운데 칸이 지나가는 출구**, 양쪽 기둥은 옆 칸에 섬(옆 칸은 막힘으로) |
  | `iso_gate_b` | 72×60 | 1×3 (gy 방향) | `iso_gate` 좌우 반전(그래서 빛이 오른쪽에서 옴) |
- **소품(1칸) — 기준점: 기존과 같음(아래 가운데 = 발, `Stand()`가 칸 중심 3px 아래에 둠)**:
  `iso_questboard` 32×42(지붕 달린 게시판, 맨 위에 누런 의뢰서) · `iso_well` 32×40(돌 우물 + 지붕 + 두레박) · `iso_signpost` 20×37(화살표 판 2개) · `iso_crate` 30×31(나무 상자 두 개 쌓음 — 통은 안 나옴) · `iso_lamp` 20×54(쇠 가로등 + 놋쇠 등, 사람 키의 두 배) · `iso_fence` / `iso_fence_b` 20×22(손그림 나무 울타리 한 칸, 각각 gx / gy 방향으로 칸 중심을 지나며 이웃 칸과 레일이 이어짐, 기둥은 먼 쪽 끝과 가운데).
- 크기 감: 리에트(약 27px) 기준으로 문 높이는 길드 32px · 집 약 24px.
- 스토리 대본의 방앗간·여관은 이번 목록에 없어서 안 만듦(집 그림을 빌려 쓰거나 다음에 추가).
- PixelLab: 이 세트에 15를 씀(시험·재픽셀화 포함). 남은 크레딧 약 88.

## 1장 시작의 숲 추가 (2026-11-24, 메인 요청 2번) — `ArtSource/src/field/forest.py`
- **타일 32×32(손그림)**:
  - `iso_bridge_stone` / `iso_bridge_stone_b`: 돌다리 바닥. 각각 gx / gy 방향으로 놓이며, 길을 가로지르는 판석에 양쪽 긴 변은 연석. 옆면은 `iso_stone`과 같은 돌.
  - `iso_cliff`: 흙 절벽 블록. 윗면은 잔잔한 잔디(`iso_grass`와 같음), 옆면은 층진 바위(밝은 왼쪽 면, 어두운 오른쪽 면, 금·뿌리 몇 점). 높인 땅을 쌓으면 절벽으로 읽힘.
- **소품(1칸, 아래 가운데 = 발)**: PixelLab pixflux(장당 1). `iso_bush` 28×25 · `iso_rock` 22×20 · `iso_log` 32×21(gy 방향으로 누운 통나무, 잔디판 잘라 냄). AI가 연두로 그린 잎·이끼는 숲 나무와 같은 청록 계열로 바꿈.
- **`iso_campfire` 30×27, 태그 `burn` 4×120ms 반복**: 돌 둘레·장작은 AI 그림(불 없는 상태로 요청), 불꽃은 손그림(높이 9~12px로 흔들리고 기울며 불티 1점). 앞쪽 장작·돌은 불꽃 앞에 남음.
- PixelLab 4 사용.

## 1장 NPC 필드 그림 (2026-11-24, 메인 요청 3번) — `ArtSource/src/field/npc_field.py`
- `Assets/Art/Characters/npc_moa` · `npc_dowin` · `npc_villager_a`: 32×32, 레이어 `body`, 발 = 아래 가운데(리에트 `heroine_field`와 같은 자리·등신 약 28px). 태그 `idle_se` 4×150, `idle_ne` 4×150(남서·북서는 게임에서 좌우 반전).
- 출처: PixelLab `create_character` v3(32px, low top-down, 각 2) + 템플릿 `breathing-idle`(방향당 1) → `ArtSource/pixellab/npc/<이름>/`. 캐릭터 id: 모아 `0987a782…`, 도윈 `1b4a9853…`, 주민 `ea8295a6…`(나중에 걷기 등 추가 가능).
- 팔레트 맞춤: v3가 옷·머리를 매우 어둡게 그려 가까운 색으로만 맞추면 검게 뭉침 → 일부 원본 색을 직접 지정(`OVERRIDE`). 모아: 머리 갈색, 조끼 짙은 청록, 치마 진홍. 도윈: 가죽 조끼 갈색.
- 모습: 모아(올림머리·둥근 안경·장부와 도장), 도윈(밀짚색 더벅머리·큰 가죽 조끼·허리 권총), 주민 A(밀짚모자·수염·회청 튜닉의 농부).
- 시안 지도 `ArtSource/previews/field/village_mock.png`에 세 사람과 리에트를 세워 크기 확인.
- PixelLab 12 사용.

## 1장 NPC 초상 (2026-11-24, 메인 요청 4번, 규격 UI_SPEC 11-1) — `ArtSource/src/portraits/portrait_npc.py`
- `Assets/Art/Portraits/portrait_moa` · `portrait_dowin`: 112×112, 투명 배경, 가슴 위 흉상, **얼굴은 오른쪽을 봄**, 레이어 `portrait`. 태그 `neutral` 2프레임(눈 뜸 3000ms / 깜빡임 120ms, 리에트와 같음).
- 출처: PixelLab `create_image_pro` 112(Cardian 팔레트, 리에트 초상을 화풍·구도 참조로, 후보 4장씩) → `ArtSource/pixellab/npc/<이름>_pN.png`. 둘 다 0번 사용(모아: 차분한 무표정 + 안경 + 잎 세 장 핀, 도윈: 들뜬 웃음 + 주근깨). 다른 후보(모아: 안경 고쳐 쓰기·깃펜·서류 / 도윈: 떠드는 얼굴·식은땀 웃음)는 표정 태그를 늘릴 때 참고용.
- 손질: AI가 흉상 아래에 흰 띠를 붙이고 맨 아래 4줄을 비워 둠 → 띠를 지우고 그림을 7px 내려 흉상이 틀 아래까지 닿게 함. 모아 머리 가운데 검은 점(2×2)은 메움. 깜빡임은 손그림(눈 자리를 피부색으로 채우고 감은 눈 선).
- UI 세션 요청(황혼 보라 배경에서 어두운 머리·옷이 묻히지 않게): 모아 머리는 중간 갈색 + 검은 외곽선, 도윈은 밀짚색이라 문제없음. 확인 그림 `ArtSource/previews/portraits/npc_portraits_on_bg.png`(UI의 `ui_portrait_bg` 위에 얹음).
- PixelLab 20 사용. **남은 크레딧 약 52**(12월 20일 충전).

## 1장 오브젝트 추가 + 큰 모른힐 배치안 (2026-11-25, 사용자: "맵이 지금 너무 작은데, 훨씬 더 크게, 배치되는 오브젝트도 많이 추가하고싶음")
- 출처는 같음(PixelLab pixflux 장당 1, 아이소메트릭, Cardian 팔레트 → 바닥판 잘라 냄). 기준점 규칙도 같음(건물 = 차지 칸 앞 꼭짓점, 소품 = 발).
- **건물(`village.py` BUILD)**:
  | 파일 | 크기 | 차지 W×D | 메모 |
  |---|---|---|---|
  | `iso_mill` | 84×86 | 2×2 | 방앗간. **물레방아는 왼쪽 벽(+gy 쪽)** → 그쪽 칸에 물(`~`)을 두면 바퀴가 물에 잠긴 듯 보임(바퀴 아래는 땅선에서 자름) |
  | `iso_inn` | 102×105 | 2×2 | 여관 「졸린 물레」: 초승달 걸이 간판, 노란 창, **문 앞 의자(왼쪽 벽 앞)**와 등잔. 벽이 2×2보다 살짝(약 0.3칸) 넓음 |
  | `iso_house_c` | 72×73 | 2×2 | 초가지붕 흰 돌집 |
  | `iso_house_d` | 70×78 | 2×2 | 푸른 슬레이트 지붕 2층 집, 창 화분 |
- **마을 소품(1칸)**: `iso_stall` 42×36(줄무늬 차양 시장 좌판, 깔개 잘라 냄) · `iso_haystack` 26×20 · `iso_cart` 48×31(곡식 자루 손수레) · `iso_barrels` 28×24(통 셋) · `iso_bench` 22×22.
- **숲 소품(1칸, `forest.py`)**: `iso_fir` 24×56(전나무) · `iso_young_tree` 22×48(가는 어린 나무) · `iso_deadtree` 30×48(고목) · `iso_stump` 26×25(그루터기, 이끼 둘레) · `iso_mushrooms` 22×28 · `iso_fern` 30×26(고사리) · `iso_ruin_arch` 60×54(무너진 돌 아치, gy 방향으로 약 2칸 — 옆 칸도 막기). 연두 이끼는 청록으로.
- **NPC 필드 그림 추가**: `npc_torben`(방앗간 주인: 밀짚·회색 머리, 수염, 앞치마, 밀가루 자루), `npc_mina`(여관 주인: 적갈 머리 + 머릿수건, 붉은 옷 + 앞치마). 태그 `idle_se`·`idle_ne` 4×150. 캐릭터 id 토르벤 `7f4d4ddd…`, 미나 `8fb7df81…`. 떨어진 점 한 개는 `clean_blobs`로 정리.
- **큰 모른힐 배치안(게임 데이터 아님, 메인용 제안)**: `ArtSource/src/field/mornhill_big.py` → `ArtSource/previews/field/mornhill_big_layout.txt`(메인 `mornhill.txt`와 같은 글자 규칙의 48×36 격자 + 건물 15채·오브젝트 약 100개·NPC 5명 위치), 렌더 `ArtSource/previews/field/mornhill_big.png`.
  - 북쪽 가운데 길드 + 광장(우물·가로등·벤치·게시판), 광장 남쪽 시장 좌판, 서쪽 여관과 집들, 동쪽 개울(북→남, 방앗간 아래에서 서쪽으로 꺾임)과 방앗간, 돌다리(`b` = `iso_bridge_stone`)를 건너 북동쪽 끝 숲 문(`iso_gate`, 가운데 칸 44,0이 출구), 남쪽 농가(건초·손수레·울타리)와 나무다리(`B`), 동쪽 강가 폐허 아치·모닥불.
  - 새 글자는 `b`(돌다리)와 `W`(건물 자리, 메인이 이미 벽으로 쓰는 글자) 두 개뿐. 나무는 테두리 `T`/`R` + 안쪽은 오브젝트(덤불·어린 나무·전나무·바위·고사리·그루터기·버섯·통나무·고목).
- PixelLab: 이번에 24 사용(마을 9, 숲 7, NPC 8). **남은 크레딧 약 28**(12월 20일 충전).
- **문·물레 방향 (메인이 큰 지도(모른힐 56×44, 숲 84×64)에서 문·물레를 +gx 쪽으로 놓음)**: `iso_mill`은 물레가 **+gy**(왼쪽 벽) 쪽이고 문은 +gx 쪽. `iso_house_c`·`iso_house_d`는 문이 **+gy**(왼쪽 벽) 쪽. → 좌우 반전본 `iso_mill_b`(물레 +gx, 문 +gy), `iso_house_c_b`·`iso_house_d_b`(문 +gx)를 추가함. 크기·2×2·기준점은 같고, 반전본만 빛이 오른쪽 위에서 옴. 다른 건물(길드·house_a·house_b·inn)은 문이 +gx 쪽.
- **흩뿌리기용 추가(메인 요청: 그루터기·꽃덤불·큰 바위·부서진 수레·유적 조각)**: `iso_flowerbush` 28×25(덤불 + 분홍·흰 꽃, 손그림) · `iso_rock_big` 36×33(이끼 큰 바위) · `iso_cart_logs` 34×27(부서진 수레를 요청했으나 통나무 실은 수레로 나옴 — 숲 벌목 자리용) · `iso_ruin_pillar` 26×35(부러진 룬 기둥 + 받침돌) · `iso_ruin_blocks` 28×22(무너진 돌덩이 더미). 기존 `iso_stump`·`iso_fern`·`iso_young_tree`·`iso_ruin_arch`(gy 방향 약 2칸)도 흩뿌리기에 쓸 수 있음. PixelLab 4 사용, **남은 크레딧 약 24**.

## 필드 상하좌우 방향 추가 (2026-11-25, 메인 요청 — 사용자: "캐릭터 회전할 때마다 어색하다, 방향을 더 늘려야 할 듯")
- 이동은 8방향인데 그림이 대각선(se·ne)뿐이라 똑바로 옆·위·아래로 걸을 때 어색했음 → 같은 파일에 태그 추가(기존 태그·프레임은 그대로, 32×32, 발 = 아래 가운데). 서쪽(w)은 게임이 e를 좌우 반전.
- **리에트 `heroine_field`**: `idle_e` 4×150 · `walk_e` 6×100(옆모습, 화면 오른쪽) · `idle_s`/`walk_s`(정면) · `idle_n`/`walk_n`(뒷모습). 탑다운 시험판 클립(`ArtSource/pixellab/field/top/h_*`)을 그대로 씀 — 같은 PixelLab 캐릭터·시점·캔버스이고 칼은 오른손에 낮게(정면에서는 그림 왼쪽, 뒷모습에서는 그림 오른쪽). 정면 걷기는 손이 바뀌던 걸 고친 `h_walk_down2`. 태그 10개·50프레임.
- **이끼 고블린 `moss_goblin_field`**, **NPC `npc_moa`·`npc_dowin`·`npc_mina`·`npc_torben`·`npc_villager_a`**: `idle_s`·`idle_e`·`idle_n` 4×150. 각 캐릭터의 PixelLab 회전 그림(정면·동·북) 한 장에 숨쉬기를 직접 만듦(`field_chars.breathe()`: 2·3프레임에 가슴선 위를 1px 들어 올림, PixelLab 숨쉬기 템플릿과 같은 움직임).
- PixelLab 0 사용(남은 약 24).

## 리에트 필드 서쪽 3방향 + 머리핀·칼 손 점검 (2026-11-25, 메인 요청 — 사용자: "따로 그리고")
- 설정: **머리핀 = 리에트의 오른쪽 머리, 칼 = 오른손**. 그쪽이 화면 뒤로 가면 안 그림. 좌우 반전으로 서쪽을 쓰면 둘 다 왼쪽으로 가서, 서쪽을 따로 만듦.
- `heroine_field` 태그 16개·80프레임(모두 32×32, 발 = 아래 가운데): 기존 se·ne·e·s·n + **`idle_w`/`walk_w`, `idle_sw`/`walk_sw`, `idle_nw`/`walk_nw`**(4×150 / 6×100). 서쪽은 이제 반전 없이 씀.
- 점검(`ArtSource/src/field/heroine_dirs.py`, PixelLab 회전 그림 기준):
  - 맞음: 정면(S) · 옆(E) · 북동(NE) · 뒷모습(N) · 남서(SW).
  - **틀렸던 것 → 고침**:
    - **남동(SE)**: 칼이 먼 손(왼손)에 있었음(기존 `idle_se`·`walk_se`도). → 가까운 오른손에 쥐고 칼끝이 왼쪽 아래(정면과 같은 방향)를 향함. `idle_se` = 고친 정지 그림 + 숨쉬기, `walk_se` = 새로 뽑음(`heroine/walk3_se`).
    - **북서(NW)**: AI 회전 그림이 북동을 뒤집은 것(핀·칼 모두 왼쪽) → 핀을 머리 오른쪽 끝으로, 칼은 오른손에서 오른쪽 아래로(뒷모습과 같은 방향).
    - **서(W)**: AI 회전 그림은 칼을 앞손(왼손)에 쥐었음 → 앞손은 비우고, 칼날이 몸 뒤(오른손)에서 뒤쪽 아래로 보이게 그림(북서와 이어짐). 칼날을 앞에 둔 첫 시도는 걷기에서 다시 앞손에 쥐어져 버렸음.
    - **뒷모습 대기(`idle_n`)**: 머리핀이 빠져 있었음(걷기에는 있음) → 머리 오른쪽에 다시 찍음.
  - 서쪽 3방향과 남동의 대기 = 고친 정지 그림 + `breathe()`, 걷기 = PixelLab v3(고친 정지 그림을 시작 프레임으로, 방향당 1) → `ArtSource/pixellab/field/heroine/walk_w2`, `walk_sw`, `walk_nw`, `walk3_se`. 고친 정지 그림은 `heroine/fixed/`.
- 확인 그림 `ArtSource/previews/field/heroine_field_8dir.png`(8방향 대기·걷기 1장씩).
- PixelLab 5 사용(걷기 4 + 서쪽 다시 1). **남은 크레딧 약 19**.

## 리에트 필드 대기 북·북동·동 다시 (2026-11-25, 메인 요청 — 사용자: "12시방향 ..., 1시~3시방향을 바라보는 모습의 Idle모션이 어색함")
- 원인: 세 방향 대기만 PixelLab 숨쉬기 템플릿을 그대로 쓰고 있었음.
  - 북동 `idle_ne`: 3·4번째 프레임에서 몸 전체가 왼쪽·위로 1px 밀렸다 돌아옴(발이 들림).
  - 동 `idle_e`: 손·칼·코트 자락을 프레임마다 다르게 그리고 흰 점이 튐.
  - 북 `idle_n`: 먼 팔과 머리핀 자리가 흔들림.
  - 지적 없는 남동·서·남서·북서는 "한 장 + `breathe()`"(2·3번째 프레임에 가슴 위 1px)라 박자가 달랐음.
- 고침: 세 방향도 **캐릭터 회전 그림 한 장(`pixellab/field/heroine/rot/north|north-east|east`) + `breathe()`, 4×150**. 발 위치 고정, 움직임 폭·박자가 남동과 같음. 핀(오른쪽 머리)·칼(오른손)은 회전 그림에 이미 맞게 있음.
- 전/후 비교 `ArtSource/previews/field/heroine_idle_fix_before_after.gif`(움직임) · `.png`(첫 프레임). 위 = 전, 아래 = 후, 오른쪽 두 칸은 기준(남동·남).
- PixelLab 0.
- **추가(같은 날, 사용자: "6시를 바라보는 캐릭터도 좀 어색하네") — 남쪽 `idle_s`·`walk_s`**:
  - `idle_s`도 템플릿이라 프레임마다 얼굴(눈·앞머리)과 코트가 다시 그려져 흔들렸음 → 다른 일곱 방향과 같이 **정면 회전 그림 한 장 + 숨쉬기**.
  - `walk_s`는 다리·칼은 괜찮았지만 머리가 **두 눈이 다 보이는 얼굴**(설정·초상은 앞머리가 오른쪽 눈 = 화면 왼쪽 눈을 덮음)이고 대기보다 머리가 1줄 짧았음 → 프레임마다 정면 그림의 머리를 그 프레임의 턱 위치에 얹음(걸음의 위아래 흔들림은 그대로, 몸·다리·칼은 걷기 그대로).
  - 여덟 방향 대기 확인: 발 31줄 모두 같음, 머리 꼭대기 4줄(정면·남동·남서)·5줄(나머지, 옆·뒤 각도라 1px 낮음), 키 27~28px, 숨쉬기 = 모두 2·3번째 프레임에 가슴 위 1px, 4×150. 머리핀은 오른쪽 머리(서·남서에서는 가려짐), 칼은 오른손.
  - 확인 그림: `ArtSource/previews/field/heroine_idle_8dir.gif`·`.png`(여덟 방향 대기 나란히, 빨간 줄 = 머리 4줄, 파란 줄 = 발), `heroine_south_fix_before_after.gif`·`.png`(위 = 전, 아래 = 후, 남쪽 대기·걷기 + 기준 남동·남서).

## 적: Admurin 「Enemy Galore I」 — **크기 확정** (2026-11-26, 메인 요청 — 사용자가 받은 무료 에셋) — `ArtSource/src/enemies/admurin_drafts.py`
- **확정(11-26, 사용자)**: 쥐만 x2, 나머지는 x1이에요. 정본은 `Assets/Art/Enemies/`에 있고 모두 64×48이에요.
  - `adm_gear_rat` (x2)
  - `adm_moss_slime`, `adm_rust_golem`, `adm_moss_wolf`, `adm_frost_wolf` (x1)
  - 쓰지 않는 배율(`adm_gear_rat_x1`, 나머지 `_x2`)은 Unity에 안 들어가게 `ArtSource/drafts/admurin/`에 따로 빌드해요(스크립트의 `SCALE`).
  - Assets의 `adm_*_x1.aseprite` 5개는 지웠어요. Unity가 만든 짝 `.meta` 5개는 도트 세션 규칙상 손대지 않았어요. Unity가 다음 새로고침 때 주인 없는 .meta로 알아서 지워요.
  - 게임 연결은 2장 전투를 넣을 때 메인이 해요.
- 아래는 시안 단계 기록이에요(크기 이야기는 확정 전 판단).
- **원본**: `ArtSource/third_party/admurin_enemy_galore_1/`. 조건은 `LICENSE_NOTE.md`에 있어요.
  - 상업적 사용 OK, 크레딧은 필요 없어요.
  - **AI 학습 금지**예요. 그래서 PixelLab이나 다른 생성 도구에 넣지 않았어요. 이 스크립트는 색 바꾸기, 2배 키우기, 손 덧그리기만 해요.
- **짝지은 것** (파일은 `Assets/Art/Enemies/adm_*.aseprite`, 레이어 `body`)

  | 시안 | 원본 | 쓸 곳 | 손본 것 |
  |---|---|---|---|
  | `adm_gear_rat` | Rat | 2장 톱니쥐 | 꼬리는 놋쇠(g/h)로 바꾸고 등에 놋쇠 톱니바퀴를 덧그렸어요(프레임마다 반 톱니씩 돎). 귀·코는 분홍(9/8)이에요. 몸은 옛 톱니쥐와 같은 보라회색 3/4/5예요. |
  | `adm_moss_slime` | Slime_Spiked | 2장 덩굴 골짜기 같은 곳의 잡몹 제안 | 청록 o~x |
  | `adm_rust_golem` | Golem (갑옷 없음, 떠 있는 손) | 녹슨 이빨 보조 | 녹슨 쇠빛(0/1/2, i, v, j, g, h) |
  | `adm_moss_wolf` | Canine Gray | 4장 이끼 늑대 | 어두운 청록에 등을 따라 이끼 뭉치(z/y), 눈은 h. 처음에는 이끼를 한 줄로 이었더니 도마뱀 볏처럼 보여서 뭉치로 나눴어요. |
  | `adm_frost_wolf` | Canine White | 9장 서리 늑대 | 남색·은색 단계, 눈은 시안 B |

- **크기**: 요청대로 x2(Scale2x)로 만들고, x1 대안(`_x1`, 64×48)도 같이 만들었어요.
  - **우리 캐릭터는 생각보다 작아요.** 리에트와 고블린 키가 28px 정도예요. Admurin은 원래 크기(x1)가 이미 우리와 같은 픽셀 밀도예요.
  - x2로 하면 늑대 키 46px(달릴 때 길이 90px), 골렘 키 56px가 돼요. 녹슨 이빨(보스, 61px)과 비슷하거나 더 넓어요. 픽셀도 2×2 덩어리라 리에트 옆에서 거칠어 보여요.
  - 쥐만 x2(30×22)가 지금 톱니쥐(35×16)와 크기가 맞아요. x1 쥐는 15px밖에 안 돼요.
  - **제안**: 쥐는 x2, 늑대·골렘·슬라임은 x1이에요.
- **캔버스**
  - x2: 쥐 64×48, 슬라임 72×56, 골렘 72×64, 늑대 112×56
  - x1: 모두 64×48
  - 발은 아래 가운데에 있고 모두 왼쪽을 봐요(쥐·슬라임·골렘은 뒤집었어요).
  - Admurin에는 외곽선이 없어서 우리 1px 잉크 외곽선(0)을 둘렀어요. 1px 틈(다리 사이, 떠 있는 손)은 `fill_slits`로 메웠어요.
- **태그**: 우리 적과 같은 10개, 프레임 수·ms도 같아요.
  - idle 6×130, walk_in 6×100, ready 4×90, stance 4×150, attack 8×70(**타격 5번째**), clash 4×80, clash_push 3×50, stagger 4×80, hurt 4×70, death 8×90
  - 원본 동작을 골라 엮었어요(스크립트 `CREATURES`의 tags 순서 문자열).
    - idle: 원본 4장을 왕복
    - 쥐: stance = 뒷발로 선 경계 자세(Ability), attack 5번째 = 뛰어 물기
    - 슬라임: attack = 점프해서 내려 덮치는 Jump, 5번째가 납작 착지
    - 골렘: attack = 손 휘두르기(AttackB), stance = 손을 모은 AttackA 앞부분
    - 늑대: stance = 몸을 낮춘 으르렁 자세(Attack 뒷부분), attack 5번째 = 날아든 물기
    - stagger = hit를 1~2px씩 뒤로 밀며
    - 원본 효과(*_FX.png)는 쓰지 않았어요. 효과는 FX 세션 몫이에요.
- verify: 10개 모두 OK(SPEC과 IMPACT 등록), 1px 틈 없음.
- 확인 그림(`ArtSource/previews/enemies/admurin/`)
  - `compare_current.png`
    - 1줄: 리에트와 지금 적
    - 2~3줄: x2 idle과 attack 5번째
    - 4~5줄: x1 idle과 attack 5번째
    - 각 줄 아래 선이 발 위치예요.
  - `<이름>_tags.png`: 태그별 전체 프레임, 타격 프레임은 빨간 틀이에요.

## 필드 바닥·소품 scrabling — **확정** (2026-11-26, 메인 요청 — 사용자: "숲이랑 마을 전부 다시 칠해봐, 얼마나 퀄리티 차이가 나는지 궁금해서" → 시험판을 보고 "그대로 쓰자") — `ArtSource/src/field/scrabling_swap.py`
- **확정(11-26)**: 아래 시험판을 사용자가 그대로 쓰기로 했어요. 이제 이 그림이 정본이에요.
  - 옛 그림은 `Backups/field_before_scrabling_20261126/`에 기록으로만 남아 있어요.
  - 크레딧은 `Docs/CREDITS.md`(메인이 정리)에 있어요.
  - 게임 안 전후 캡처는 `Docs/shots/scrabling_after/cmp_*.png`(village, forest, forest_far)이고, 전 캡처는 `Docs/shots/scrabling_before/`에 있어요.
  - 이 이름들을 고칠 때는 `iso_tiles.py`·`village.py`·`forest.py`가 아니라 `scrabling_swap.py`를 고쳐요(옛 스크립트를 다시 돌리면 덮이니 그 뒤에 이 스크립트를 한 번 더).
- **원본**: 무료 에셋 scrabling 「32x32 Pixel Isometric Tiles」. 상업적 사용과 수정은 되지만 단독 재배포는 안 되고, 크레딧 "scrabling"이 필요해요. 파일은 `ArtSource/third_party/scrabling_iso/src/isometric tileset/separated images/tile_NNN.png`이고, 번호표는 `compare.png`에 있어요.
- **되돌리기**: `Backups/field_before_scrabling_20261126/Assets_Art_Field/`에서 같은 이름 파일을 복사해 오면 돼요.
- **이름·규격은 그대로**예요. 바닥은 32×32, 레이어 `tile`, 윗면 마름모 0~15줄, 옆면 16px(`stone_half` 8px)이고 verify의 블록 모양과 딱 맞아요.
  - scrabling 블록은 **반 블록**이에요(마름모 8~23줄, 옆면 8px). 그래서 우리 16px 옆면은 그 타일 자기 옆면 8px 아래에 다른 scrabling 옆면 8px을 붙였어요. scrabling 블록 둘을 쌓은 모양이에요.
- **색**: scrabling 색을 재료마다 표를 만들어 손으로 우리 40색에 맞췄어요(스크립트의 `GRASS`, `DIRT_TOP`, `EARTH`, `STONE`, `WATER`, `FOLIAGE`, `FLOWERS`, `WOOD`, `ROCK`).
  - 풀: 라임 → 마을의 차분한 청록 `r`
  - 흙길: 갈색 → 놋쇠흙 `g`, 얼룩은 `j`
  - 돌: 회청 → 라벤더 `6`(본체) / `7` / `5` / `4`
  - 물: 옅은 하늘색 → 우리 강물 `A`, 반짝임 `C`
- 모양이 달라서 빈 픽셀은 같은 면의 가장 가까운 픽셀로 채웠어요.
- **바꾼 바닥 14개**
  - `iso_grass` / `_b` / `_c` ← 22 / 23 / 24, 옆면 아래쪽 8px은 3번 흙 옆면.
    - 첫 시험에서 scrabling 풀 윗면 가장자리의 풀잎 술이, 칸을 이어 깔면 앞쪽 가장자리마다 점선처럼 줄을 그었어요.
    - 그래서 윗면은 평평한 `r`로 두고, 그 술 모양(`q` 2~3px 잎)을 칸마다 0~3개 안쪽에 흩었어요.
    - 술 자체는 옆면 위쪽(가장자리에 걸친 풀)에 남아 있어요.
  - `iso_grass_flower` ← 풀 + 47번 바닥 꽃잎. 빨강은 장미색 `9`/`8`, 노랑은 `h`/`n`이에요.
  - `iso_dirt` / `_b` ← 9 / 5.
    - scrabling 땅은 밝은 칸에 어두운 얼룩이 있는 조각보 모양이라(`compare.png` 왼쪽) 얼룩은 살렸어요.
    - 칸 테두리를 따라 그어진 어두운 선(2px)만 지웠어요. 남기면 격자로 보였어요.
  - `iso_path` ← 61(자갈 블록). `iso_path_b` ← 61의 이음매 두 군데에 청록 이끼를 넣었어요(scrabling에 자갈 블록이 하나뿐).
  - `iso_plaza` ← 63(큰 판석). `iso_plaza_b` ← 63에 가는 금 하나(아래쪽에 밝은 턱)를 그었어요.
  - `iso_stone` ← 61 윗면, 옆면은 61 위 + 63 아래. `iso_stone_half` ← 61 그대로예요(scrabling이 반 블록이라 딱 맞음).
  - `iso_water` / `_2` ← 104(평평한 물) + 반짝임 82·84 / 83·85.
    - 물결 줄무늬 대신 점 반짝임이 두 장에서 번갈아 켜져요.
    - scrabling 물 표면은 4px 낮게 그려져 있어서 마름모 위치로 올렸어요. 게임은 원래대로 3px 내려 그려요.
    - 옆면은 104의 4px 옆면을 아래로 이어 그렸고, 맨 아래 줄은 `a`예요.
- **바꾼 소품 7개** (레이어 `prop`, 아래 가운데 = 발)
  - `iso_bush` ← 45 (작은 잎덤불)
  - `iso_fern` ← 43 (풀잎 무더기)
  - `iso_flowerbush` ← 44 (분홍 꽃 덤불)
  - `iso_rock` ← 62 (둥근 돌 무더기)
  - `iso_rock_big` ← 65 (둥근 바위) 오른쪽 발치에 67(작은 돌 무더기)을 붙였어요.
  - `iso_log` ← 50 (풀 난 통나무)
  - `iso_stump` ← 52 (속 빈 그루터기)
  - **캔버스**: 전과 같은 크기 안에 아래 가운데로 세웠어요. 다만 두 개는 그림이 안 들어가서 넓혔어요. `iso_fern` 30→**31**, `iso_rock` 22→**24**이에요. `Stand()`가 그림의 아래 가운데로 맞추고 피벗을 보지 않아서 코드는 그대로 둬도 돼요.
  - scrabling 소품은 전보다 작고 어두워요. 잎은 `q` 본체에 `p`·`o` 그늘이고 검은 테두리가 없어요. 밝은 풀 `r` 위에서 그 대비로 보여요.
- **안 바꾼 것**
  - `iso_cliff_top` / `_b`, `iso_cliff_face` / `_b` / `_c`:
    - scrabling에는 절벽 재료가 없어요.
    - 흙 옆면(0~10)을 쌓아 벽을 만들면 덩어리 줄 + 블록마다 세로 이음이 생겨 **돌담처럼** 보였어요. 모서리 세로줄을 지워 봐도 마찬가지였어요.
    - 줄무늬 옆면(14~16, 25)은 나무 판자처럼 보였어요.
    - 시도한 모습은 `ground_before_after.png` 마지막 줄 오른쪽에 있어요. `--cliffs`를 주면 그래도 만들어요.
  - `iso_mushrooms`: scrabling에 버섯이 없어요.
  - 나무·울타리·집·폐허·길드 등은 요청대로 그대로예요.
  - 2장 `iso_stump_axe`는 옛 `iso_stump`에서 만든 그림이라 지금은 옛 그루터기 모양 그대로예요. 맞추려면 `ch2_props.py`를 다시 돌려야 하는데, 도끼 위치를 다시 봐야 해요.
- **주의**: `iso_tiles.py` / `village.py` / `forest.py`를 다시 돌리면 이 이름들이 옛 그림으로 덮여요. 그 뒤에 이 스크립트를 한 번 더 돌리면 돼요.
- 확인 그림(`ArtSource/previews/field/scrabling/`)
  - `ground_before_after.png`: 왼쪽 전, 오른쪽 후, 5×5칸씩. 마지막 줄은 절벽 시도예요.
  - `props_before_after.png`: 위 전, 아래 후.
  - `mock_before_after.png`: 숲길·마을 바닥·강을 섞은 작은 모의 화면이에요. 게임 데이터가 아니에요.
  - `ground_tiles.png`
- **원본 그대로 시험판** (2026-11-27, 메인 요청 — 사용자가 "에셋 폴더 그대로"와 비교하고 싶어 함): `python ArtSource/src/field/scrabling_swap.py --raw [--preview]`
  - 위의 21개 이름(바닥 14, 소품 7)을 `ArtSource/third_party/scrabling_iso/raw_test/`에 같은 이름으로 만들어요. Assets는 건드리지 않고, 바꿔 끼우기와 게임 캡처는 메인이 해요.
  - **원본 그대로인 것**:
    - 색은 scrabling 원래 색이고, 40색에 하나도 맞추지 않았어요.
    - 풀 술과 칸 가장자리도 원래대로예요. 평평한 윗면·풀 포기·`seamless`·물 바닥 줄·`_b` 이끼와 금 같은 손질이 없어요.
    - `iso_path_b`·`iso_plaza_b`는 각각 `iso_path`·`iso_plaza`와 같은 블록이에요.
  - **유지한 것**: 반 블록 둘을 쌓은 16px 옆면, 캔버스, 기준점, 블록 마스크(verify의 마스크와 똑같음), 꽃잎 47, rock_big(65+67).
  - **앞쪽 점선**은 원본에서 뚜렷해요.
    - 풀: 칸마다 앞쪽 두 가장자리의 진한 풀잎 술이 이어져 들판 전체에 한 칸 간격 격자를 그려요. 윗 모서리에는 검은 점이 하나씩 있어요.
    - 흙: 얼룩 테두리가 칸 경계를 따라 격자처럼 보여요.
    - 판석: 칸마다 작은 점무늬가 되풀이돼요(약함).
    - 자갈과 물은 괜찮아요. 물 반짝임은 원본대로 어두운 점이에요.
  - 확인 그림은 `mock_current_vs_raw.png`예요. 왼쪽이 지금 게임(`Assets/Art/Field`)이고 오른쪽이 원본 그대로예요.
  - 다시 만들기: `--raw-test` (11-27 뒤로 `--raw`는 아래 정식 판을 만들어요).

## 필드 환경 scrabling 원본 색 — **정식** (2026-11-27, 메인 요청 — 사용자가 게임 안 비교 뒤 "원본 색 쪽")
- 비교 캡처는 `Docs/shots/scrabling_raw_cmp_village.png`, `scrabling_raw_cmp_forest.png`예요.
- **되돌리기**: `Backups/field_before_rawcolor_20261127/Assets_Art_Field/`에 바꾸기 직전 필드 148개(.aseprite + .meta)가 있어요. 그때 필드 스크립트는 `ArtSource_src_field/`에 있어요.
- **색**: `ArtSource/palette/scrabling_apollo.gpl`이에요.
  - scrabling 타일셋의 색인 Apollo 46색이고, 회색 10 + 파랑·초록·갈색·주황·빨강·보라 6씩이에요.
  - scrabling 물 타일에만 있는 물거품 4색(`#8fc2c5` `#96d0d5` `#9cd7d9` `#293957`)도 써요.
  - verify는 `Field/` 파일에 한해 이 색들을 허용해요(`PAL_FIELD`).
- **만드는 순서**:
  1. `python ArtSource/src/field/rawcolor_field.py` — 백업의 40색 그림을 다시 칠해요.
  2. `python ArtSource/src/field/scrabling_swap.py --raw` — 이 단계가 1번 결과(`BANK` 표와 백업)를 읽으니 순서를 지켜요.
  - 미리보기는 `rawcolor_field.py --preview-only`로 만들어요.
- **주의**: 옛 스크립트(`iso_tiles.py`·`village.py`·`forest.py`·`cliffs.py`·`ch2_props.py`)를 다시 돌리면 40색 그림으로 덮여요. 그 뒤에는 위 두 줄을 다시 돌려요.
- **바닥** (`scrabling_swap.py --raw`):
  - raw_test 21개가 정식이에요.
  - **풀 블록 4개**(`iso_grass` `_b` `_c` `_flower`)는 고쳤어요. 원본은 칸마다 윗면 가장자리에 풀 술과 모서리 검은 점이 있어서 넓게 깔면 격자가 보였어요.
    - 윗면은 원본의 평평한 연두 `#a8ca58`만 남기고, 그 술 무늬를 조금씩 안쪽에 흩었어요(`RAW_TUFTS`, 변형마다 자리가 달라요).
    - **옆면**은 원본 흙 옆면 대신 우리 옛 둔덕의 층진 흙에 풀 턱을 얹은 것을 새 색으로 바꿔 썼어요(`banks()`).
    - 그래서 한 단 올라간 칸(`iso_cliff_top`/`_b`)과 한 단 꺼진 칸(풀 블록 옆면이 보임)이 같은 모양이에요.
    - 원본 흙 옆면을 쌓아 절벽을 만들어 보니 블록마다 밝은 이음매가 생겨 벽돌담처럼 보였어요(`raw_cliffs()`, 기록용으로만 남겨 둠).
  - `iso_cliff_top`/`_b`는 위 풀 블록과 같고, 윗면 술 자리만 `iso_grass`/`_b`와 같아요.
  - `iso_stump_axe`는 새 그루터기(scrabling 52)에 2장 도끼(`AXE`)를 꽂아 다시 만들었어요.
  - 흙(`iso_dirt`)과 판석(`iso_plaza`)은 원본 그대로라 칸 경계가 조금 보여요. 고치지 않았어요.
- **다시 칠한 것** (`rawcolor_field.py`의 `JOBS`): 재료마다 손 색표를 써요(`FOLIAGE` `BARK` `WOOD` `EARTH` `STONE` `DEADWOOD` `WATER` `SILVER` `REDLEAF` `FLOWER` `FIRE` `HAY`).
  - 나무: `iso_tree` `_red` `iso_fir` `iso_young_tree` `iso_deadtree`
    - 청록 잎은 초록 6단, 껍질은 보라갈색이 돼요.
    - 죽은 나무는 풍화된 회색, 단풍은 빨강·주황이에요.
  - 자연 소품: `iso_mushrooms`(버섯 갓은 연회색), `iso_haystack`, `iso_woodpile`, `iso_rubble`, `iso_stepping_stone`, `iso_campfire`(불꽃도 원본 주황·빨강)
  - 폐허·옛 회랑: `iso_pillar` `iso_ruin_arch` `iso_ruin_blocks` `iso_ruin_pillar` `iso_col_arch` `_b` `iso_col_pillar` `_broken` `iso_colonnade_floor` `_b` `_broken`
    - 라벤더 돌은 길·바위와 같은 회녹색 돌이 돼요.
    - 시안 각인 `A` `B` `C`는 이야기 표시라 그대로 뒀어요(`KEEP_RUNES`).
  - 둔덕·물: `iso_cliff` `iso_cliff_face` `_b` `_c`(층진 흙), `iso_edge_back_l` `_r` `_stone_l` `_stone_r`, `iso_waterfall` `_b`, `iso_bridge` `iso_bridge_stone` `_b`
  - 사람이 만든 소품은 식물·물만 바꿨어요(`iso_cart_logs` `iso_lamp` `iso_stall` `iso_well`). 나무·놋쇠·천은 옆 건물과 맞게 40색 그대로예요. 식물이 없는 소품은 파일을 건드리지 않았어요.
  - 다시 칠한 파일은 레이어·프레임·태그를 그대로 두고 칸 그림만 바꿨어요(Aseprite에서 열어 칠함). 팔레트는 `scrabling_apollo.gpl`이에요.
- **그대로 둔 것**:
  - 건물(집·여관·길드·방앗간·오두막·고블린 움막), 실내(`home_*` `iso_floor_*` `iso_wall_*`), `iso_trace_hat`
  - 탑다운 시험판 `top_*`
- **어색할 수 있는 건물** (지금 색 그대로):
  - `iso_house_b`와 `iso_woodcutter_hut`/`_b`의 청록 지붕, `iso_guild`의 짙은 청록 지붕은 필드에 남은 유일한 청록이에요.
  - `iso_house_b` `iso_house_c` `iso_mill`의 라벤더 돌벽은 회녹색이 된 길·바위·폐허 돌과 색이 달라요.
- 확인 그림은 `ArtSource/previews/field/scrabling/rawcolor_village_forest.png`예요. 마을이 위, 숲이 아래이고, 왼쪽이 전(40색), 오른쪽이 후예요. 게임 데이터가 아니에요.
- verify: Field 148/148 통과.

## 필드 흙길·광장 칸 경계 지움 · 건물 색 맞춤 · 남은 결정 (2026-11-30, 사용자 직접)

사용자가 남은 결정을 정해 줌: ① 흙길·광장 칸 경계 "네 추천대로 고치자" ② 따로 노는 건물 색 "맞춰야지" ③ 문지기 석상 크기 한도 넘음 "보스전 해봤는데 괜찮은 듯" → **그대로 둠** ④ PixLeroy 크레딧 "나중에 엔딩 크레딧에 넣어야지" → `Docs/CREDITS.md`에 줄 추가 ⑤ 3장 추가 변형(돌문 열린 모습·빈 홈, 잠든 각인석)은 사용자가 확인 뒤 알려 줌.
- **흙길·광장**(`iso_dirt` `_b` `iso_plaza` `_b`, `scrabling_swap.py --raw`의 `clean_top()`): 원본 윗면은 앞 가장자리를 따라 흙덩이(흙)·밝고 어두운 줄(판석)이 있어 넓게 깔면 칸마다 격자가 보였음 → 풀처럼 **윗면은 바탕색 하나**(흙 `#ad7757`, 판석 `#819796`)에 흙덩이·자갈·잔금 몇 개만 가장자리에서 떨어진 안쪽에(`TOP_MARKS`, 변형마다 자리 다름). `_b`는 흙이 더 거칠게(덩이 5), 판석 `_b`는 이제 `iso_plaza`와 다른 그림. 옆면은 그대로.
- **건물**(`rawcolor_field.py` `JOBS`에 추가, 사람이 만든 것이라 40색 팔레트 그대로 두고 그 색만 바꿈): 필드에 남은 청록 지붕·라벤더 돌벽을 필드 색으로.
  - `iso_house_b`: 청록 지붕 → 붉은 지붕(`ROOF_RED` = Apollo red1~5), 라벤더 돌벽 → 회녹 돌(`WALL_STONE`, 바위·폐허와 같은 grey4~8)
  - `iso_house_c` `_b`: 라벤더 돌벽 → 회녹 돌(초가지붕 그대로)
  - `iso_mill` `_b`: 아래 돌 → 회녹 돌, 남색 벽돌 → Apollo blue0~2(지붕 그대로)
  - `iso_woodcutter_hut` `_b`: 청록 지붕 → 이끼 초록 지붕(`ROOF_MOSS` = green0~4), 굴뚝 → 회녹 돌
  - `iso_guild`: 짙은 청록 지붕·창유리 → 짙은 청회색(`ROOF_SLATE` = blue0~4)
  - 나무·회반죽·문·창틀·놋쇠·간판은 그대로(다른 건물과 같은 40색).
- 확인 그림 `ArtSource/previews/field/scrabling/rawcolor_village_forest.png`(마을: 흙길·광장·house_b). 되돌리기: `Backups/field_before_buildings_20261130/`(바꾼 12개). `.meta` 그대로.
- 다시 만들 때 순서는 전과 같음: `rawcolor_field.py` → `scrabling_swap.py --raw`.

## 3장 보스 「문지기 석상」 `enemy_gate_statue` — 검수용 초안 (2026-11-28, 메인 요청 — 사용자: "석상 다듬게 해서 나한테 보고")
- **게임에 안 넣음.** 파일은 `ArtSource/ch3/gate_statue.aseprite`이고, 스크립트는 `ArtSource/src/ch3/gate_statue.py`예요(`--no-build`면 미리보기만 만들어요).
- **바탕**: PixLeroy 「Pixel Traps - Pixel Knight」 `Trap_SwordsmannTrap_Ambient.png`(14프레임)
  - 상업적 사용은 되지만 원본 재배포는 안 되고, 출처는 선택이에요(`ArtSource/third_party/pixleroy_knight/LICENSE_NOTE.txt`).
  - 원본 시트는 읽기만 해요. 게임에 넣을 때 `Docs/CREDITS.md`에 적을지는 메인이 정해요.
- **캔버스 112×80**, 레이어 `body` 하나예요.
  - 발은 아래 가운데(x 56, 맨 아래 줄 79)이고 왼쪽을 봐요. 원본을 좌우로 뒤집었어요.
  - 크기는 원본 1배 그대로예요. 리에트 키 27에 비해 서 있을 때 키 48, 검을 세우면 63이에요.
- **고친 것**:
  1. 원본 진회색 7단을 우리 돌 색으로 바꿨어요: 외곽 `1`, 그늘 `2`, 중간 `4`, 밝은 면 `5`, 칼날 `3`/`5`/`6`. 윗면 밝기 `6`도 넣었어요.
     - 원본은 오른쪽에서 빛을 받아서, 뒤집으면 빛이 왼쪽 위에서 와요(쿼터 광원).
  2. **얼굴을 없앴어요**: 빨간 눈빛을 지우고, 투구 눈구멍을 한 단 어두운 닳은 홈(`4`)으로 바꿨어요.
  3. **이끼**(`o`/`y`/`z`/`p`): 투구 꼭대기, 뒤 어깨(늘어진 가닥 둘), 다리 덩어리 위와 그늘 쪽이에요.
  4. **붉은 나무 뿌리** (11-28 검수에서 고침: 붉은 색이 작게 보면 피 웅덩이처럼 읽혀서, 녹슨 갈색의 굵은 뿌리로 바꿈)
     - 색: 껍질 `j`/`i`/`v`, 마디에 `g`가 한 점, 그늘 쪽은 한 단 어둡게.
     - 굵기: 바닥에서 솟는 밑동은 4px(퍼진 발), 다리 덩어리를 감는 곳은 3px, 끝은 2px이에요.
     - 테두리: 공중에서는 `1`, 돌 위에서는 `2`.
     - 왼쪽 뿌리는 바닥에서 비스듬히 솟아 다리 덩어리 앞을 감고 뒤로 돌아가요(잔뿌리 하나). 오른쪽 뿌리는 옆을 타고 올라가요.
  5. **금**: 시험 1은 다리 덩어리, 2는 뒤 어깨, 3은 투구예요. 어두운 선 오른쪽에 빛 받는 벽(`6`)을 붙였고, 생기는 첫 프레임은 흰색 `7`이에요.
- **태그**(프레임·ms):
  - `idle` 4×240: 검을 비스듬히 내민 맞댐 자세(원본 12번째)이고, 이끼 가닥 끝만 1px 흔들려요.
  - `wake` 6 (320 140 110 110 100 160): 숙인 고개가 3px→0px로 들리고, 어깨에서 돌가루가 떨어진 뒤 검이 비스듬히 내려와요.
  - `attack` 11 (100 90 90 80 140 **70** 70 90 140 100 110): 원본 그대로 들어 올려 초승달 베기를 하고 돌아와요. **6번째가 타격**(초승달 자국)이에요.
    - 7~9번째는 칼끝이 바닥선 아래로 잘려서 땅에 박힌 것처럼 보여요.
  - `clash` 4×80 루프: 상체 전체(투구·몸·검)를 리에트 쪽으로 3→4→5→4px 기울여 밀고, 미는 두 프레임은 1px 내려앉아요(허리만 꺾임). 11-28 검수에서 "idle과 거의 같다"고 해서 키웠어요.
  - `bounce` 4 (50 60 70 90): 상체가 1px 뒤로 튀고, 가슴 앞에서 돌가루가 튀었다 떨어져요.
  - `trial` / `trial_2` / `trial_3` 5 (70 110 130 110 200): 상체가 다리 덩어리 위에서 뒤로 크게 흔들려요(3→6→4→−2→0px, 허리만 꺾임).
    - 금 n번째가 흰색으로 생기고, 그 전 금은 남아 있어요. 돌가루도 떨어져요.
  - `burst` 11 (120 120 100 50 50 60 **60** 60 70 90 1000) — 11-28 검수에서 `kneel` 대신 들어왔어요(사용자: "터져서 가루 이펙트가 펑 하고 터지는 느낌"). `trial_3`의 마지막 자세에서 시작해요.
    1. 1~2번째: 금이 온몸으로 번져요. 금 셋 위에 잔금 7개, 그다음 14개(어두운 선 + 빛 받는 벽).
    2. 3번째: 금 속으로 빛이 새요(`C`).
    3. 4~6번째: 금이 하얗게(`W`, 양옆 `C`) 빛나고, 몸 전체가 +2 → −2 → +1px로 크게 한 번 떨려요. 뿌리는 그대로예요.
    4. **7번째 = 깨지는 순간**: 몸 모양 그대로 빛(`C`, 금 자리 `W`)이 차고, 그 위에서 몸이 조각 14개(검 2조각 포함)로 1px씩 벌어져요. 조각 사이 잘린 면은 `2`예요.
    5. 8~10번째: 조각이 몸 중심에서 바깥으로 날아가 떨어져요. 아래 조각은 바닥에 닿으면 멈춰요. 10번째는 남은 잔해 위로 마지막 조각 몇 개가 떨어지는 중이에요.
    6. 11번째(유지): 남은 잔해예요.
       - 뿌리와 다리 덩어리 자리의 작은 돌무더기(이끼 몇 점)가 있어요.
       - 얼굴 없는 투구가 옆으로 누워 오른쪽에 있고, 손잡이가 부러진 칼이 왼쪽 바닥에 비스듬히 박혀 있어요.
    - **FX 맞춤**: 몸 중심(빛·조각이 퍼지는 점)은 캔버스 (55.6, 57.6), 발 기준 **(0, +21)**이에요(위가 +).
      - 깨지는 프레임은 `burst` 7번째(파일 전체로는 51번째)예요. 가루 구름·파편은 FX `fx_statue_burst`가 이 프레임부터 겹쳐요.
    - 빛 색 `W`/`C`는 옛 회랑 각인과 같은 시안 흰빛이에요. FX와 다르면 스크립트의 `GLOW_CORE`/`GLOW_EDGE` 두 값만 바꾸면 돼요.
- **UI 한도와 다른 점** (UI_SPEC 13-5는 보스 키 ≤ 64·반폭 ≤ 30):
  - `idle`/`clash`는 키 48인데, 내민 칼끝 때문에 반폭이 41이에요(리에트 쪽).
  - `attack` 4~6번째는 들어 올린 칼과 초승달이 키 73~74, 반폭 55예요.
  - `burst` 9~10번째는 날아가는 조각이 반폭 55까지 가요. 마지막 잔해는 키 12, 반폭 32예요.
  - 반폭 한도는 졸개와 겹치지 않으려는 것인데 석상전은 석상 하나뿐이에요. 키는 공격하는 동안만 넘어요.
  - 맞추려면 들어 올림을 뒤로 눕히고 칼을 짧게 하면 돼요(메인 결정).
- **게임에 넣을 때 정할 것**:
  - 금 상태가 다른 대기 그림(`idle` 금 1~2개)이 필요한지 정해야 해요. 지금 `idle`·`clash`·`bounce`는 금이 없고, `trial_n`과 `burst`에만 있어요. 스크립트에서 `n_cracks`만 넘기면 만들 수 있어요.
  - 일반 적 태그 이름과 이어 붙이는 일(`stance`=`idle` 등)도 남아 있어요.
- 확인 그림 (`ArtSource/previews/ch3/`):
  - `gate_statue_tags.png`: 태그마다 한 줄, 3배, 프레임 위 숫자가 ms예요.
  - `gate_statue_size.png`: 리에트 대기 그림 옆에 석상 `idle`·`clash` 3번째·`attack` 6번째·`burst` 7번째(깨짐)·`burst` 끝(잔해)을 세웠고, 키와 반폭을 적었어요.
  - `gate_statue__<태그>.gif`
- 검사: 팔레트 40색 안, 반투명 없음. 55프레임, 태그 9개(`kneel` 대신 `burst`).

## 3장 필드·카드·전투 배경 — 손그림 검수용 초안 (2026-11-28, 메인 요청)

게임엔 이미 3장 흐름이 들어가 대체 그림으로 돌아가고 있어서, 게임이 찾는 이름 그대로 손으로(파이썬) 그림. **PixelLab 0, Admurin 안 씀.** 사용자 검수 전이라 **`ArtSource/ch3/`에만** 두고 Assets·.meta·커밋·Unity는 손대지 않음(검수 뒤 메인이 옮김 — 필드 것은 `Assets/Art/Field/`, 카드는 `Cards/`, 배경은 `Environment/`). 아주 큰 붉은 나무는 초기 제작 세션 몫이라 뺌.
- 스크립트 `ArtSource/src/ch3/`: `ch3_kit.py`(공용 — scrabling 색을 두 글자 키 `Gy0..9 Bl Gr Br Or Rd Pu`로 등록, 원통 그리기 `tube`) · `ch3_props.py` · `ch3_murals.py` · `ch3_cards.py` · `yard_bg.py` · `ch3_preview.py`(모아 보기).
- 모아 보기 `ArtSource/previews/ch3/`: `ch3_props.png`(바깥 소품 + 리에트·지금 대체 그림) · `ch3_props_indoor.png` · `ch3_scene_redtree.png`(붉은 나무 빈터 모의) · `ch3_scene_ruins.png`(뿌리 계단 · 벽화의 방 · 빈 제단 모의) · `ch3_murals_flat.png`(벽화를 펴서 본 것) · `ch3_cards.png`(지금 → 새) · `yard_bg.png`(배경만 / 리에트·석상 세움).
- 검사: 15장 모두 1프레임, 반투명 0, 팔레트 밖 색 0(바깥 소품은 40색 + scrabling 색 — verify가 `Field/`에 허용하는 범위).

| 파일(= 게임 이름) | 크기 · 레이어 | 대신하던 것 | 그림 |
|---|---|---|---|
| `iso_root` | 32×24 `prop` | `iso_log` | 땅에서 솟아 둥글게 넘어가 다시 박히는 굵은 뿌리, 밑에 그늘 틈. 껍질 = **석상 뿌리와 같은 `v i j`**(+ 놋쇠 `g` 마디), 테두리·흙·풀 = 필드 통나무와 같은 scrabling 색 |
| `iso_root_rune` | 34×30 `prop` | `iso_rock` | 같은 뿌리(더 크게 솟음), 앞면 껍질이 벗겨진 자리에 매끈한 돌 + **잎 한 장** 문양(각인빛 `A B C`, 잎맥 가운데 `C`) |
| `iso_branch_red` | 30×17 `prop` | `iso_log` | 바닥에 떨어진 가지(붉은 나무 줄기 색), 두 가지 끝에 붉은 잎 몇 장 + 옆에 떨어진 잎 둘. 잎 = `iso_tree_red`와 같은 `Rd2~5` |
| `iso_stone_door` | 52×66 `prop` | `iso_ruin_arch` | 가운데 뿌리가 아치처럼 넘어가는 아래 둥근 돌문. 돌 틀(이끼) + 매끈한 문판, **겹친 잎 세 장**(가운데 잎이 앞), 가운데 잎 잎맥 자리에 **얇고 긴 홈 + 꽂힌 큰 빈 패**(상아색 `7`, 위 끝 금빛 `h`), 둘레에 둥글게 도는 옛 글자. 문은 남쪽(+gy, 화면 왼쪽 아래)을 보되 둥근 모양·문양이 읽히게 반만 돌림(4:1) |
| `iso_rune_stone` | 32×44 `prop` | `iso_stone` | 서쪽 벽에 기대 박힌 각인석(반 칸 두께 비석). 넓은 면(+gx, 방 쪽)에 각인 넷이 **푸르게 깬 상태**(`B` + 심 `C`, 둘레 `A`), 앞 바닥에 푸른 빛 몇 점 + 돌 조각. 돌 = 남청 회색 `b c d e`(라벤더 벽과 구별) |
| `iso_altar` | 56×44 `prop` | `iso_ruin_blocks` | 계단식 받침 위 넓은 돌 제단, 윗면에 패 모양의 **아주 큰 홈**(빔), **홈 둘레가 하얗게 바램**(`W 7` → 바깥 `6`), 가장자리에서 흰 가루가 줄져 흐르고 발치에 가루 몇 점, 앞면에 잎 세 장 작게. 폭 44px → `(3,1)`에 서면 막힌 칸 `(2,1)`·`(3,0)`까지 덮는 크기 |
| `iso_mural_1` ~ `_4` | 64×64 `mural` | (없음) | 아래 「벽화」 |
| `iso_mural_carriers` | 32×48 `mural` | (없음) | 서쪽 벽 맨 앞 칸(gy 8) 아래쪽 작은 그림: 등짐 진 귀 뾰족한 작은 이 셋이 돌잎을 나름 |
| `card_chain_hook` | 64×48 `art` | — | `card_chain_thrust` 바탕: 같은 돌진 자세, 사슬이 팽팽히 오른쪽으로 뻗어 고블린 손목을 두 번 감고 갈고리가 물림, 녹슨 식칼이 리에트 쪽으로 끌려 넘어옴(휘두른 자국 두 줄) |
| `card_deft_parry` | 64×48 `art` | — | `card_parry` 바탕: 같은 막기 자세, 큰 시안 폭발을 지우고(뒤 밤하늘을 둘레 색으로 메움) 적의 회색 돌칼이 리에트 칼날을 따라 미끄러져 아래로 빠짐, 그 길을 **가는 시안 빛줄기 하나**가 따라감 + 칼날 위 작은 불티 |
| `yard_bg` | 240×140 `sky far mid ground front` | (석상전 배경 없음) | 아래 「맞댐의 마당」 |

- **1칸 소품 기준점**: 지금 규칙 그대로(보이는 그림의 아래 가운데 = 발, `Stand()`가 칸 중심 3px 아래). 각인석은 벽 쪽(왼쪽 위)으로 붙은 비석이라 보이는 범위가 가운데에 오도록 앞 바닥에 빛·조각을 둠 — 그래서 `Stand()`로 놓아도 벽에 붙어 보임.
- **색 결정(메인 확인 필요)**: 요청은 "40색"이었지만 바깥 필드는 11-27부터 자연물·폐허가 scrabling 색이라, 바깥 소품 4개는 **돌·흙·풀·잎을 이웃(`iso_ruin_arch`·`iso_log`·`iso_tree_red`)과 같은 색**으로, **뿌리 껍질·각인빛·빈 패는 40색**(석상 뿌리와 같은 `v i j g`)으로 칠함. 실내 2개·벽화·카드·배경은 40색만.
- **벽화 얹는 법**(메인 몫): 벽 그림은 그대로 두고 그 위에 한 장 더.
  - `iso_mural_1` 서쪽 벽(gx 0) gy 2 · `_2` gy 6 · `_3` 북쪽 벽(gy 0) gx 2 · `_4` gx 6 — 각각 **가운데 칸 + 양옆 한 칸씩 = 벽 3장 폭**에 걸친 그림(64×64).
  - `iso_mural_carriers` 서쪽 벽 gy 8 한 칸(32×48 = 벽 한 장).
  - 놓는 자리: **`PlaceWall`과 같게** — 피벗 Center(캔버스 기준, 지금 Field 임포트 규칙 그대로), 위치 `ToScreen(gx, gy) + (0, 24)`(가운데 칸 기준). 정렬은 벽(−200+i)보다 바로 위(예: −190), 바닥·소품보다 아래.
  - 벽화 판이 덮는 칸에 창(왼쪽 벽 3번째, 오른쪽 벽 3·6번째)이 나면 창이 판 가장자리로 삐져나옴 → **유적 방(ruin_*)은 창 없이**(`WallWindow`를 끄거나 `iso_wall_stone_*_win` 대신 민벽).
  - 조사 칸(`ch3_mural1~4`, `ch3_look_carriers`)은 지도 그대로 쓰면 됨(그림이 그 칸 벽 가운데에 옴).
- **벽화**(07 11-3, 빛바랜 벽화 — 바래지 않은 건 넷째 벽의 남색 코트뿐): 벽보다 밝은 회반죽 판 + 새긴 테두리, 판 아래에 옛 글자 띠(미렐이 따라 읽는 "띠", 네 장 모두).
  1. 사람들이 돌잎에 새김(망치 든 이·끌 든 이), 위로 칼·물레·새·나무·별이 떠오름(새긴 것이 살아 움직임).
  2. 커다란 돌잎에 산(눈 덮인 봉우리)·강·도시, 오른쪽 가장자리가 찢겨 **그 틈만 칠하지 않은 맨 회반죽**.
  3. 왼쪽에서 하얀 것이 도시를 삼키며 손가락처럼 뻗음, 얼굴부터 지워진 사람(흰 머리), 오른쪽에 큰 돌잎 셋을 든 사람들.
  4. 칸 셋: 붉은 나무 아래 · 호수 위 종루 · 흰 성벽, 각 앞에 돌잎과 얼굴 옅은 사람. **붉은 나무 옆 한 사람만 긴 코트 짙은 남색(`a`)**(카메라가 가는 그 얼굴).
- **맞댐의 마당 `yard_bg`**: `colonnade_bg` 코드(`ch2_bg.py`)를 불러 같은 틀(줄눈 포장 바닥, 발 줄 116, 가운데 x 40~200 낮은 대비)로. 
  - `sky` 뚫린 천장 너머 밝은 하늘. 
  - `far` 큰 돌블록 뒷벽(가장자리 무너짐) · 천장 구멍으로 드는 빛줄기 둘 · 뒷벽을 타고 내려오는 뿌리들 · 가운데 **작은 문**(빈 제단으로, 위에 흐린 각인 둘) · 잠든 각인석 넷 · 맨 위에 붉은 나무 잎 가장자리. 
  - `mid` 양옆에서 솟아 안쪽으로 굽는 **큰 뿌리 벽**(석상 뿌리 색 + 이끼) · 낮은 담. 
  - `ground` 포장 바닥 위 **붉은 잎**(가장자리 짙게, 가운데 싸우는 자리는 옅게). 
  - `front` 양쪽 아래 큰 뿌리 발치 · 위 구석 늘어진 잔뿌리 · 떠 있는 잎 몇 장.
  - 리에트(x 72)·석상(x 168)을 세운 확인 그림 = `yard_bg.png` 아래 줄.
- 스펙과 다른 점: 돌문 52×66(1칸 소품이지만 큰 뿌리째라 넓음, `iso_ruin_arch` 60×54와 비슷) · 제단 56×44(막힌 세 칸을 덮게).
- `ArtSource/previews/ch3/door_closed_v1.png`(나무 문짝 + 그루터기, 16:51)는 이 세션 것이 아님 — 건드리지 않음. 이번 `iso_stone_door`는 대본(둥근 돌문 · 잎 세 장 · 가운데 홈)대로 새로 그림.
- 남은 것(검수 뒤): 돌문 열린 모습·빈 홈(꽂기 전) 변형, 각인석 잠든 모습(지나가기 전), 벽화 띠 하나로 잇기 — 필요하면 메인이 말해 주면 그림.


## 2장 E 묶음 — 전투 배경 2장 (2026-11-26, 초기 제작 세션이 그림 → 이 세션이 받아 손질) · 2장 요청 A~E 첫 판 끝
- `Environment/colonnade_bg.aseprite` · `Environment/cellar_bg.aseprite`: **240×140**, 1프레임, 레이어(아래→위) `sky` `far` `mid` `ground` `front` — `forest_bg`와 같은 구성, `sky` 불투명. **발 줄 = 위에서 116번째 줄**(바닥 윗면은 112줄부터). 가운데(x 40~200)는 세부 없이 비움. `ArtSource/src/ch2/ch2_bg.py`.
  - 옛 회랑: 라벤더 하늘 + 옅은 구름 / 분홍 안개 숲 + 먼 아치 줄(몇 개 무너짐) / 양 끝 큰 아치·시안 각인 기둥·담쟁이, 부러진 기둥 둘, 낮은 무너진 담 / 판석 바닥 + 돌 기초 / 위 양 모서리 덩굴 + 아래 모서리 돌무더기. 보스전(녹슨 이빨)에 씀.
  - 여관 지하실: 큰 돌벽 + 등불 빛 / 왼쪽 선반(병·단지)·술통, 오른쪽 술통 셋·궤짝, 쇠사슬 등불 / 돌바닥 / 천장 들보·구석 거미줄·자루. 톱니쥐 싸움에 씀.
- **손질(이 세션)**: 지하실 벽이 어두워 톱니쥐(짙은 자주)와 리에트 코트가 묻힘 → `cellar()`에서 싸우는 자리 뒤 벽 띠(타원 (124,100), 116×26)를 한 단 밝게, 발밑 바닥에 빛 웅덩이(타원 (124,116), 100×7) 한 단 밝게. 확인 그림 `ArtSource/previews/ch2/E_cellar_fixed.png`(리에트 + 톱니쥐 셋을 발 줄에 세움).
- 레이어를 따로 움직이면(패럴랙스) `far`의 아치 밑동이 `mid`의 낮은 담 뒤에서 드러남 → `forest_bg`처럼 **정지 배경** 권장.
- 확인 그림 `ArtSource/previews/ch2/E_backgrounds.png`(손질 전, 배경 + 리에트 + 녹슨 이빨 / 톱니쥐).
- **2장 요청 첫 판 정리**(초기 제작 세션 공유 노트 `dot_first_ch2.md`): 파일 35개 전부 받아 verify 등록(전체 198/198).
- **verify 고침**: 임시 폴더 `ArtSource/previews/tmp/_verify`를 세션끼리 같이 써서, 두 세션이 동시에 돌리면 서로의 결과가 섞였음(초기 제작 세션이 발견 — gear_rat이 32×32로 찍힘) → 프로세스마다 `_verify_<pid>`를 쓰고 끝나면 지움. 안 만든 것("있으면" 항목): 필드 `rust_fang_field`, 미렐 `smile`·`surprised`, 나무꾼·할멈 초상. 그리고 FX 세션 요청분(보스 `wind`·`jammed`·`call`, 리에트 `deflect`·`deflect_2`)은 아직.

## 2장 D 묶음 — 집 가구 5종 (2026-11-26, 초기 제작 세션이 그림 → 이 세션이 받음)
- `ArtSource/src/ch2/ch2_home.py`(home.py의 `Iso` 상자 그대로 → 크기·빛·기준점이 1장 가구와 같음, PixelLab 0). 전부 `Assets/Art/Field/`, 레이어 `prop`, 1프레임, **1×1, 아래 가운데 = 그 칸의 앞 꼭짓점(가구 규칙, `Stand` dy −8)**. 손질 없음.

| 이름 | 크기 | 내용 | 얻는 곳(대본 13-3) |
|---|---|---|---|
| `home_wool_rug` | 22×15 | 양털 깔개(크림 털, 들쭉날쭉한 가장자리, 이끼 한 올), 납작 → 깔개처럼 바닥 바로 위 정렬 | 양 찾기 |
| `home_mill_model` | 24×30 | 받침 탁자 위 물레방앗간 모형(붉은 지붕 + +gy 쪽 벽 물레바퀴) | 각인판 닦기 |
| `home_gear_chime` | 18×40 | 놋쇠 스탠드에 매달린 작은 톱니 셋. 움직임 없음(흔들림 태그가 필요하면 `CHIME`을 1px 옮긴 프레임 추가) | 구룩의 부탁 |
| `home_mushroom_pot` | 18×25 | `home_plant`와 같은 테라코타 화분 + 분홍 버섯 | 구룩 가게 |
| `home_plate_frame` / `_b` | 28×34 | 나무 액자 속 깨진 각인판 조각(시안 문양, 한 귀퉁이가 떨어져 뒤판이 보임). 기본 = 그림 면이 +gy(gy=0 쪽 벽에 기대 세움), `_b` = +gx(gx=0 쪽 벽, 다시 그림) | 구룩 가게 |

- 확인 그림 `ArtSource/previews/ch2/D_home.png`(아랫줄 = 기존 가구 비교), 방 모형(이 세션) `D_mock_room.png`.

## 2장 C 묶음 — 지형·소품 15개 (2026-11-26, 초기 제작 세션이 그림 → 이 세션이 받음)
- `ArtSource/src/ch2/ch2_props.py`(home.py의 `Iso` 상자 + rig.py, PixelLab 0). 전부 `Assets/Art/Field/`, 1프레임. 손질 없음(블록 모양·팔레트 통과, 아래 모형으로 기준점 확인).

| 이름 | 크기 | 종류·놓는 법 | 내용 |
|---|---|---|---|
| `iso_colonnade_floor` `_b` `_broken` | 32×32, `tile` | 바닥 블록(다른 타일과 같음) | 반 갈린 큰 판석(gx 방향 / gy 방향), 금 + 꺼진 앞 모서리 판석. 라벤더 돌(`5`·`6` 톤 = `iso_floor_stone`과 같은 재질 — `iso_stone`(밝은 돌)과 다름, 맞추려면 `ch2_props.py` 맨 위 `ST` 두 줄), 줄눈 이끼, 옆면 = 돌 기초 |
| `iso_col_pillar` | 24×57, `prop` | 1칸 소품(아래 가운데 = 발) | 받침 + 세로 홈 기둥 + 머리, +gy 면에 시안 각인. 미렐이 올라가는 기둥도 이것: **꼭대기 윗면 중심 = 그림 위에서 약 6줄, 가운데** |
| `iso_col_pillar_broken` | 30×34 | 1칸 소품 | 부러진 밑동 + 떨어진 조각 둘 |
| `iso_rubble` | 26×18 | 1칸 소품 | 돌덩이 더미(한 덩이에 시안 각인) |
| `iso_col_arch` / `_b` | 58×71 | **건물 규칙**(앞 꼭짓점), 2×1 / 1×2 | 양 끝 기둥 + 계단식 아치돌 + 윗돌(한쪽 무너짐, 앞면 시안 각인), 기둥 사이 약 1칸. `_b`는 다시 그림(빛 왼쪽 위) |
| `iso_woodcutter_hut` / `_b` | 62×67 | 건물 2×2 | 통나무 오두막, 청록 널지붕(용마루 gx 방향), 돌 굴뚝, 문 +gx 쪽(`_b`는 +gy 쪽, 다시 그림), 창 반대 벽 |
| `iso_goblin_hut` | 64×62 | 건물 2×2 | 나뭇가지 원뿔 + 가죽 덧댐 + 놋쇠 톱니, 입구 +gx 쪽. 아래 5줄쯤 비어 있음(바닥 원이 2×2 마름모 안) |
| `iso_woodpile` | 28×25 | 1칸 소품 | 장작더미, +gx 쪽에 나이테 단면, 말뚝 둘 |
| `iso_stump_axe` | 34×32 | 1칸 소품 | `iso_stump` 그대로 + 윗면에 박힌 도끼(흔적 1) |
| `iso_stepping_stone` | 24×13 | 1칸 소품(물 칸 위) | 납작한 둥근 돌 |
| `iso_trace_hat` | 13×7 | 1칸 소품 | 붉은 띠 밀짚모자(흔적 2). **돌 위에 얹을 때는 돌 그림 가운데에서 3~4px 위** |

- 확인 그림 `ArtSource/previews/ch2/C_props.png`(괄호 = 기존 그림 비교), 배치 모형(이 세션) `C_mock_colonnade.png`(판석·아치·기둥·돌무더기 + 리에트) · `C_mock_hut.png`(오두막·장작·도끼 그루터기·고블린 오두막·징검돌·모자).
- 그림체: 기존 PixelLab 건물(`iso_house_a` 등)보다 선이 곧고 단순(상자 쌓기). 2장 새 지역끼리는 맞음.

## 2장 B 묶음 — 인물 (2026-11-26, 초기 제작 세션이 그림 → 이 세션이 받아 손질)
- **필드** `Characters/npc_mirel` `npc_guruk` `npc_woodcutter` `npc_shepherd` `npc_sheep`: 32×32, 레이어 `body`, 발 = 맨 아래 줄 31·가운데, `idle_se` `idle_ne` `idle_s` `idle_e` `idle_n` 4×150, 모두 한 장 + 숨쉬기. 키 미렐 29 · 구룩 26 · 나무꾼 30 · 할멈 31(지팡이 포함) · 양 15(모아 30).
  - 그린 법(`ArtSource/src/ch2/ch2_npcs.py`): 머리·몸을 원통으로 보고 다섯 각도에 맞춰 얼굴·안경·앞치마·땋은 머리·등짐 자리를 계산. 생김새는 파일 아래 표(MIREL / GURUK / WOODCUTTER / SHEPHERD)만 바꾸면 다섯 방향이 같이 바뀜.
  - 미렐: 붉은 갈색 머리 + 등 뒤 땋은 머리(시안 리본), 놋쇠 둥근 안경, 흰 블라우스 + 자줏빛 앞치마 + 청록 치마, 잉크색 손, 등에 나무 각인대(뒤·북동에서 판과 시안 문양). 구룩: 청록 피부·긴 귀·빛 있는 시안 눈, 갈색 조끼 + 흰 앞치마 + 놋쇠 허리띠, 등짐(자루·말이·버섯·놋쇠 톱니). 나무꾼: 납작 모자, 붉은 체크 셔츠, 남색 바지, 수염, 한 점 눈(멍한 얼굴), 도끼 없음. 양치기 할멈: 붉은 머릿수건 + 흰 머리 쪽, 회보라 윗옷 + 흰 앞치마 + 청록 긴 치마, 갈고리 지팡이. 양 솜털이: 흰 털 + 짙은 얼굴·다리, 털에 이끼 몇 올.
  - **손질(이 세션)**: 생성 그림은 면이 평평해 PixelLab NPC(모아·리에트) 옆에서 붙인 것처럼 보임 → `ArtSource/src/field/polish_npc.py`: 색 덩어리마다 왼쪽·위 가장자리 1px 한 단 밝게, 오른쪽·아래 가장자리 1px 한 단 어둡게(3px 이상 넓은 덩어리만, 외곽선·흰색·시안 빛은 그대로). 숨쉬기 전에 정지 그림에 적용(`ch2_npcs.stills()`에서 부름) → 대기 규칙 그대로. 그래도 PixelLab 그림보다 단순한 그림체 — 따로 다듬거나 PixelLab으로 다시 하려면 사용자 허락(1명 2회).
- **초상** `Portraits/portrait_mirel` `portrait_guruk`: 112×112, 레이어 `portrait`, 오른쪽을 봄, `neutral` 2프레임(3000/120). 미렐 = 모아 초상을 바탕(헬다·미나와 같은 방식 — 붉은 갈색 머리, 어깨 앞으로 내려오는 땋은 머리 + 시안 리본, 초록 눈, 자줏빛 앞치마 + 각인대 멜빵, 뺨에 잉크 자국, 어깨 뒤 각인대 틀) → 모아와 닮음. 구룩 = 처음부터 그림(큰 귀, 시안 눈, 톱니 핀 모자, 웃는 입 + 작은 엄니, 어깨 뒤 등짐·버섯·톱니). 손질 없음.
- 안 만든 것("있으면" 항목): 미렐 `smile`·`surprised`, 나무꾼·할멈 초상.
- 확인 그림 `ArtSource/previews/ch2/B_npcs_field.png`(다섯 방향 + 리에트·모아 키 비교, 손질 전), `B_portraits.png`, 손질 뒤 시트 `previews/ch2/npc_<이름>.png`.

## 2장 A 묶음 — 적 3종 (2026-11-26, 초기 제작 세션이 그림 → 이 세션이 받음)
- 그린 곳: 초기 제작 세션, 파이썬(`ArtSource/src/ch2/` — `vine_slinger.py` `rust_fang.py` `gear_rat.py`, 공용 `rig.py` `ch2_kit.py`, 확인 시트 `ch2_sheets.py`), PixelLab 0. 확인 그림 `ArtSource/previews/ch2/A_enemies.png`(태그별 시트·GIF는 `previews/ch2/<파일>.png`·`<파일>__<태그>.gif`).
- 받아서 한 것: `verify.py` SPEC·IMPACT에 등록(초기 제작 세션의 `ch2_check.py` SPEC2 그대로), 전체 verify. 손질 없음(키·반폭 한도, 팔레트, 1px 틈, 필드 대기 모두 통과).

| 파일 | 캔버스 | 태그 | 타격 | 크기·메모 |
|---|---|---|---|---|
| `Enemies/vine_slinger` | 64×48, 발 아래 가운데, 왼쪽 봄 | 이끼 고블린과 같은 10개(51프레임) | `attack` 5번째 = 끈을 놓는 순간. **끈 끝(돌이 떠나는 자리) 발 기준 (−25, +13)**(처음 알린 (−28, +11)은 틀림 — 초기 제작 세션 정정) | 몸 = 이끼 고블린 완성 프레임에서 곤봉 뗌. 새로: 덩굴 투석끈(끈+돌받이), 허리 돌주머니, 흐린 회보라 눈. 돌받이의 돌은 `attack` 1~4번째에만(날아가는 돌 = FX). 머리·어깨 이끼를 **붉은 담쟁이(`k` `l`)** 로 바꿔 이끼 고블린과 구별 — `vine_slinger.py`의 `DULL` 표에서 `y` `z` 두 줄을 지우면 원래 이끼색 |
| `Enemies/vine_slinger_field` | 32×32 | `idle` 4×150 `walk_in` 6×100 `idle_s/e/n` 4×150 | | 이끼 고블린 필드 그림에서 칼을 떼고 작은 투석끈 |
| `Enemies/rust_fang`(보스) | **64×64**, 발 = 아래 가운데(x 32, 맨 아래 줄 63), 왼쪽 봄 | 10개 + **`attack_big` 10×70** + (FX 요청, 다시 빌드) **`wind` 4×90 루프 · `jammed` 4×120 루프 · `call` 6×90** = 태그 14개 75프레임 | `attack` 5번째 · `attack_big` 7번째. **맞는 점(발 기준, 위가 +): attack 5 = 철퇴 머리 (−20, +10), clash 1 = 철퇴 머리 (−20, +23)**, 철퇴 머리 반지름 약 8. **`attack_big`은 물어뜯기로 바뀜**(FX 1-18c): 턱 톱니 중심 (−20, +19), 맞는 점 (−24, +21) — 처음 알린 "철퇴 (−20, +9)"는 이제 틀림. **턱 톱니 중심**: stance (−16, +36) · idle (−14, +38) · wind (−16, +31) · jammed (−12, +29) · call 2~5번째 (−8, +36) | 섰을 때 키 59, 전 프레임 x 2~56(반폭 30 안)·y 0~63(`call`에서 투구 뿔이 맨 윗줄에 닿음 = 키 64, 한도 그대로) → UI 한도(64·30) 안. 굽은 큰 우두머리, 아래턱 = 녹슨 놋쇠 톱니바퀴(매 프레임 1/3칸 돎, `death` 3번째 뒤 멈춤), 녹슨 투구·어깨 갑옷·이끼, 무기 = 머리가 톱니바퀴인 철퇴. `idle` 철퇴를 지팡이처럼 짚음 / `stance` 앞으로 낮게 / `death` 철퇴 떨구고 무릎(끝 3프레임 유지). 자세는 `rust_fang.py` 자세 표(STANCE, A1~A6, B1~B8…) 숫자로 고침 |
| `Enemies/gear_rat` | 64×48, 왼쪽 봄 | 10개(51프레임) | `attack` 5번째 = 뛰어올라 물기, **주둥이 끝 발 기준 (−27, +14)**(처음 알린 (−20, +10)은 틀림 — 정정) | 짙은 자주 털, 분홍 꼬리·발, 귀에 놋쇠 톱니(돎). 키 16~17(귀 톱니 포함, 몸만 약 12 — 요청 12~16보다 1 큼) |
| `Enemies/gear_rat_field` | 32×32 | 필드 적 5개 | | `idle`(왼쪽 옆) · `idle_s`(정면) · `idle_e` · `idle_n`(뒷모습) |

- (추가 2026-11-26) 보스 `wind`·`jammed`·`call`과 턱 위치, 리에트 `deflect`·`deflect_2`는 아래 "리에트 전투 deflect" 항목·위 표에 반영함. 필드 `rust_fang_field`(있으면 항목)는 안 만듦.
- 메인 쪽: 보스 캔버스가 64×64라 전투 배치 코드가 48 높이를 가정하고 있으면 확인 필요(발 = 아래 가운데는 같음).

## 작업 재개 (2026-11-26): 정리 · 2장 새 그림 넘김 · 자잘한 그림
- **역할 바뀜(메인)**: 새 그림을 처음 만들거나 통째로 다시 만드는 일은 "Cardian 도트 초기 제작" 세션(`local_022d37cd-edd3-4f48-841c-fc5f71618652`)이 맡음. 이 세션은 받아서 손질·verify·ART_LOG·메인 보고 + 기존 그림 수정·자잘한 고침.
- **정리**: 취소한 소지품 아이콘 `Assets/Art/Items/ui_items.aseprite`(+ `.meta`, 폴더 `Items` + `Items.meta`)를 지움(메인 허락, `.meta`는 이번만 예외). UI 세션의 `Assets/Art/UI/ui_items.aseprite`만 남음. `verify.py`의 `Items/ui_items` 줄도 뺌. `ArtSource/src/items/items.py`는 참고용으로 두되 실행하면 멈추게 함.
- **2장 새 그림 요청서** `ArtSource/requests/ch2_new_art.md`를 초기 제작 세션에 보냄(규칙·공통 규격·급한 순서). 적 덩굴 투석 고블린 `vine_slinger`(전투+필드) · 녹슨 이빨 `rust_fang`(전투 64×64, 키 ≤ 64·반폭 ≤ 30, `attack_big`) · 톱니쥐 `gear_rat` / 인물 미렐·구룩(필드+초상)·나무꾼·양치기 할멈·양 / 옛 회랑(바닥·각인 기둥·아치·돌무더기)·벌목지 오두막·장작더미·도끼 박힌 그루터기·징검돌·모자·고블린 오두막 / 집 가구 5개(대본 13-3) / (있으면) 전투 배경 `colonnade_bg`·`cellar_bg`. 받으면 이 세션이 verify·기록.
- **이 세션이 직접 한 것**:
  - `home_trunk_c` `_d`(자물쇠가 뒤로 — 보이는 면은 경첩 둘 달린 뒷면), `home_shelf_c` `_d`(선반을 돌려 세운 것 — 널빤지 뒷판, 책은 안 보임). `_c` = −gy를 봄, `_d` = −gx를 봄(의자 `_c`·`_d`와 같은 규칙). 크기는 기본과 같음(26×27, 32×51). 확인 그림 `ArtSource/previews/field/home_trunk_shelf_4dir.png`(기본·`_b`·`_c`·`_d` 순).
  - **서 있는 놈(바쿠)** `Enemies/stander.aseprite`(전투 64×48, 이끼 고블린과 같은 태그 10개·타격 5번째) + `stander_field.aseprite`(필드 32×32, 태그 5개): 이끼 고블린 그림에서 피부를 한 단 어둡게, 고글 빛을 줄이고, 머리·어깨·팔·곤봉의 위쪽 가장자리마다 이끼 2줄(실루엣을 따라가서 프레임 사이에 깜빡이지 않음). **필드 대기는 숨도 안 쉼**(네 프레임이 같은 그림 — 대본: 몇 달째 서 있다가 맞으면 깨어남). `goblin_variants.py`.
  - **마른 우물** `Field/iso_well_dry`(빈 고블린 마을): `iso_well`과 같은 캔버스·발, 물 대신 어두운 우물 속 + 낙엽 몇 장. 확인 그림 `ArtSource/previews/field/well_dry_cmp.png`.
- PixelLab 0.
- **리에트 전투 `deflect`(투석 돌 튕겨내기, 5×60, FX 세션 요청 → 초기 제작 세션이 그림)**: `heroine.aseprite`는 `heroine.py`가 통째로 다시 쓰므로, 초기 제작 세션은 프레임만 `ArtSource/incoming/heroine/deflect/f1..f5.png`(+ `ms.txt`)로 넘기고 이 세션이 `parry` 다음에 붙여 빌드함(`heroine.incoming_tags()` — 폴더가 없으면 아무것도 안 함). **받아서 붙임(2026-11-26)**: `heroine.aseprite` 태그 21개 119프레임(`parry` 다음에 `deflect` 5×60, `deflect_2` 7×60). verify `HEROINE`·IMPACT(둘 다 3번째) 등록.
    - 만든 법: 초기 제작 세션 `ArtSource/src/ch2/heroine_deflect.py` — 리에트의 완성 프레임을 새 순서로 엮음(다시 그린 것 아님). `deflect` = parry 1 → counter 2 → counter 3 → slash 3 → counter 7. `deflect_2` = parry 1 → counter 2 → counter 3 → slash 3 → slash 4(칼날 2px 줄임) → slash 5 → slash 7. 확인 그림 `ArtSource/previews/ch2/heroine_deflect.png`.
    - **칼끝(가장 오른쪽 픽셀, 발 (32,47) 기준, 위가 +) — 이 세션이 빌드된 그림에서 다시 잼**: `deflect` **3번째 (+16, +15)**, 4번째 (+13, +24) / `deflect_2` **3번째 (+16, +15)**, **5번째 (+17, +9)**. FX_LOG 1-18b가 쓰는 값.
    - 주의: `heroine_deflect.py`는 빌드된 `heroine.aseprite`의 parry·counter·slash를 읽음 → 그 태그를 고치면 `heroine_deflect.py`를 다시 돌린 뒤 `heroine.py`를 빌드.
  - 추가(FX 세션 2026-11-26, 튕겨내기 확정 = WASD 경합 + 슬로우모션): **`deflect_2`**(7×60, 돌 2개 연속, 3·5번째 = 맞는 프레임)도 같은 방식(`incoming/heroine/deflect_2/`, `heroine.py` ORDER에 넣어 둠, verify `deflect_2: (7, 60)`). 보스 `rust_fang`에 **`wind`(루프 4×90) · `jammed`(루프 4×120) · `call`(6×90)** 추가 — 받으면 태그마다 턱(톱니) 위치와 `attack_big` 타격 프레임·맞는 점을 여기에 적기. 요청서 `ArtSource/requests/ch2_new_art.md` A-2·F에 반영함.

## 소지품 물건 그림 `ui_items` (2026-11-25, 메인 요청 — UI_SPEC 13-1) — **취소됨**
- **취소(메인 2026-11-25)**: UI 세션이 이미 `Assets/Art/UI/ui_items.aseprite`를 그려 둠. 아래 도트 쪽 `Assets/Art/Items/ui_items.aseprite`는 **같은 이름이 둘**이 되므로 지워야 함(Unity가 `.meta`까지 만들어 둠 — 폴더째 지우는 건 메인/사용자 확인 후). 지우면 `ArtSource/tools/verify.py`의 `Items/ui_items` 줄도 같이 뺄 것.
- `Assets/Art/Items/ui_items.aseprite`: **32×32, 1프레임, 레이어 = 물건**(이름 = 대본 id에서 `item_` 뺀 것), 팔레트 40색, 외곽선 `0`, 가운데 맞춤. 파이썬으로 그림(`ArtSource/src/items/items.py`, PixelLab 0). 생김새는 UI 목업의 임시 그림을 따름.
  - `blank_card`: 세운 은빛 카드, 가운데 빈 홈(위·왼쪽 그늘, 아래·오른쪽 빛), 오른쪽 위 얼음빛 반짝.
  - `dowin_bullet`: 놋쇠 탄피(밝은 줄·홈·뇌관) + 검은 부싯돌 탄두에 시안 각인.
  - `torben_box`: 나무 연장 상자, 쇠 손잡이·모서리 쇠붙이·걸쇠, 흐린 이름판(글자 일부가 지워진 듯 옅음).
  - `dew_mushroom`: 분홍 갓 + 흰 점, 아래 주름, 크림색 대, 갓 오른쪽 끝에 이슬 한 방울, 발치에 이끼.
- **놓은 곳이 UI 폴더가 아님**: 도트 세션은 `Assets/Art/UI/`(UI 세션 폴더)를 건드리지 않아 `Assets/Art/Items/`에 둠. 이름이 `ui_items`라 `AssetWiring`이 그대로 찾음. 다만 코드가 `ui_items/<레이어>`로 찾으므로 **임포터가 레이어를 나눠야 함** — 지금 `AsepriteImportDefaults`는 `/UI/ui_icons.aseprite`만 Individual Layers라, `ui_items.aseprite`도 같은 규칙(Individual Layers · Canvas 피벗 · Center)에 넣어야 함(메인 몫). UI 폴더로 옮기는 쪽이 낫다면 옮겨도 됨.
- 확인 그림 `ArtSource/previews/items/ui_items.png`(위 6배, 아래 2배 = 창에서 보이는 크기, 칸 색 바탕).

## NPC·고블린 대기 자글거림 + 리에트 북쪽 걷기 (2026-11-25, 메인 요청 — 사용자: "NPC들 Idle모션도 너무 자글자글거리는데, 오류난거같아" / "메인 캐릭터가 12시방향으로 걸어가는 모션도 어색해")
- **원인(대기)**: NPC의 `idle_se`·`idle_ne`와 필드 고블린 `idle`이 PixelLab 숨쉬기 템플릿 그대로였음 — 프레임마다 머리·얼굴·옷을 새로 그려서 100~220px가 바뀜 = 지글거림. 또 `breathe()`를 자리 잡기 전(36px 원본)에 해서 머리가 맨 윗줄에 닿은 도윈은 `idle_s/e/n`이 아예 안 움직였음. 작은·큰 고블린은 숨쉬기 프레임을 하나씩 키우고 줄여서 1px 들림이 0~2px로 고르지 않게 다시 그려졌음.
- **고침**: 대기는 모두 **한 장 + 숨쉬기**(2·3번째 프레임에 가슴 위 1px, 4×150), 자리 잡은 뒤에 숨쉬기.
  - NPC(`npc_moa` `dowin` `villager_a` `torben` `mina` `stall`, 헬다는 이미 그랬음): 한 장 = 그 방향의 회전 그림(모아는 5방향 다 있음), 회전 그림이 없는 남동·북동은 템플릿 첫 프레임.
  - 고블린 `moss_goblin_field` `idle` = 템플릿 첫 프레임 + 숨쉬기(나머지 `idle_s/e/n`은 원래 한 장). 작은·큰(전투 `idle`·`stance` 포함)은 첫 프레임만 키우고 줄인 뒤 원본과 같은 방식으로 다시 숨쉬기.
  - 이제 대기 프레임 사이에 바뀌는 픽셀 = 1px 들림이 만드는 것뿐(그림마다 80~165px: 모자 챙·머리 윤곽이 큰 NPC일수록 많음, 2→3·4→1 프레임은 0).
- **verify에 검사 추가** `idle_report()`: 필드 캐릭터·적(32×32)의 `idle*` 태그는 모든 프레임이 첫 프레임과 같거나 "어느 줄 위를 정확히 1px 들어 올린 것"이어야 통과. 다시 그린 프레임이 있으면 `IDLE … frames [..] are redrawn` 으로 실패.
- **리에트 `walk_n`(뒷모습 걷기)**: 원래 PixelLab 걷기는 긴 코트 밑 두 부츠가 거의 안 움직여(프레임 사이 40~79px) 미끄러지듯 보였고 머리 윤곽도 프레임마다 다시 그려졌음. → 북쪽 정지 그림으로 다시 만듦(`field_chars.walk_back`): 부츠가 번갈아 1 → 2 → 1px 들리고(들린 부츠는 코트 밑으로 덜 보임), 발이 가장 높을 때 몸이 1px 오르고, 코트 자락 아래 4줄이 들린 다리 쪽으로 1px 흔들림. 머리·핀·칼은 정지 그림 그대로라 깜빡임 없음. 6×100.
  - `walk_ne`(템플릿 계열)·`walk_nw`(고친 정지 그림에서 뽑음)는 다리가 보이게 걸어서 그대로 둠.
- 확인 그림: `ArtSource/previews/field/npc_idle_fix_before_after.gif`·`.png`(줄 = 남동 전·후, 북동 전·후 / 칸 = 모아·도윈·마을사람A·토르벤·미나·보로·고블린), `heroine_walk_n_before_after.gif`·`.png`(북쪽 걷기 전·후 + 기준 남동 걷기).
- PixelLab 0.

## 헬다·초상 4장·마을 절벽·폭포 (2026-11-25, 메인 요청 — 작업 재개, PixelLab 없이)
- PixelLab 0. 남은 크레딧이 19.65라 기존 PixelLab 그림을 고쳐서 만듦 → **모아·도윈과 닮은 친척처럼 보임**. 따로 생긴 얼굴이 필요하면 PixelLab 비용은 아래 "PixelLab으로 다시 할 때" 참고(사용자 허락 필요).
- **`npc_helda`**(`Characters/`, `npc_field.py`): 모아의 몸(회전 그림 5방향)에서 머리 → 백발, 옷 전부 → 지부장의 긴 남색 코트, 장부·도장 지움, **왼손 없음**(소매만 남음 — 정면·남동에서 보임). 태그는 다른 NPC와 같은 5개(`idle_se` `idle_ne` `idle_s` `idle_e` `idle_n` 4×150), 다섯 방향 모두 한 장 + 숨쉬기(리에트 고친 대기와 같은 박자). 얼굴 칼자국은 32px에서 안 보여 초상에만 있음.
- **초상**(`Portraits/`, `ArtSource/src/portraits/portrait_more.py`, 112×112, `neutral` 2프레임 3000/120 — 모아·도윈과 같음):
  - `portrait_helda` ← 모아: 백발, 안경 벗김, 칼자국, 눈가·입가 주름, 남색 코트. **고침(스토리 세션 설명 "짧은 백발, 이마에서 광대까지 칼자국, 왼쪽 소매를 접어 핀으로 고정한 외팔")**: 모아의 뒤 올림머리·귀 앞 긴 머리를 잘라 **짧은 머리**(목덜미·귀 아래에서 끝남), 칼자국을 **이마 → 가까운 눈 안쪽 옆 → 광대**로 옮김, 먼 쪽(왼쪽) 셔츠 소매에 접힌 줄 + 놋쇠 핀. 필드 `npc_helda`도 올림머리를 지우고(목덜미가 보임) 왼쪽 소매를 팔꿈치 높이로 접어 놋쇠 핀 1px(정면·남동·북동·북에서 보임).
  - `portrait_mina` ← 모아: 생강빛 머리, 안경 벗김, 웃는 입꼬리·볼 홍조, 붉은 조끼.
  - `portrait_torben` ← 도윈(아들과 닮은 게 맞음): 금빛 수염(웃는 입은 열림), 눈가 주름, 밀가루 묻은 앞치마.
  - `portrait_boro` ← 도윈: 회색 머리 + 빨간 모자(필드 그림과 같은 색), 입을 덮는 회색 수염, 미간 주름, 청록 셔츠.
  - 확인 그림 `ArtSource/previews/portraits/npc_portraits_more.png`(위 = 뜬 눈, 아래 = 깜빡임).
- **마을 절벽**(`ArtSource/src/field/cliffs.py`, 32×32 iso 블록, 레이어 `tile` — 다른 바닥 타일과 똑같이 놓음):
  - `iso_cliff_top` `iso_cliff_top_b`: 풀 윗면 + 가장자리에 늘어진 풀 + 뿌리 몇 가닥 + 흙 면. **절벽 칸의 맨 위 블록**(`c` 높이 2 = 이것 한 장, `k` 높이 4 = 위 블록).
  - `iso_cliff_face` `_b` `_c`: 흙 면만(윗면은 가려지므로 풀). **맨 위 아래에 쌓는 블록 전부**(`k`의 아래 블록). 칸마다 해시로 셋 중 하나.
  - 흙 면 무늬는 아래로 16px·옆으로 16px마다 이어지게 그려서(지층이 살짝 물결, 블록 경계에 어두운 줄 없음) 위아래로 쌓아도, 옆 칸과 붙여도 이음매가 안 보임. 변형은 돌·금 자리만 다름.
- **폭포** `iso_waterfall`(+gy 쪽, 왼쪽 옆면으로 떨어짐) · `iso_waterfall_b`(+gx 쪽, 오른쪽 옆면): **32×56**, 레이어 `water`, 태그 **`fall` 4×100**.
  - **맞추는 법: 그림 왼쪽 위 = 그 물 칸 타일 그림의 왼쪽 위**(물처럼 3px 내려간 자리 그대로). 위 32줄은 물 타일과 겹치고(가장자리 거품), 물줄기가 옆면을 덮고 24px 더 내려가 물보라로 흩어짐. 물 타일 바로 위 순서로 그림. Unity 피벗으로 쓰면 (0.5, 40/56).
  - 모른힐에서는 개울이 지도 앞쪽(gy 끝)으로 나가므로 맨 아랫줄 물 칸 2개에 `iso_waterfall`.
- 확인 그림 `ArtSource/previews/field/cliff_edge_mock.png`(k·c 두 단 절벽 + 앞으로 떨어지는 개울).
- **뒤쪽 변 덧그림**(UI 세션 요청, UI_SPEC 14-3 v2.4.1 — 높은 윗면의 옆면이 안 보이는 뒤쪽 변): `iso_edge_back_l` `iso_edge_back_r`(풀 윗면용) + `iso_edge_back_stone_l` `_r`(돌 윗면 `#` 칸용). **32×20**, 레이어 `edge`, 1프레임(`cliffs.py`).
  - **맞추는 법: 그림 왼쪽 위 = 그 높은 칸 맨 위 타일 그림의 왼쪽 위에서 4px 위(x 같음)**. 즉 그림 4번째 줄 = 타일 0번째 줄. `_l` = 뒤 왼쪽 변(윗꼭짓점 → 왼꼭짓점, gx−1 이웃이 낮을 때), `_r` = 뒤 오른쪽 변(윗꼭짓점 → 오른꼭짓점, gy−1 이웃이 낮을 때). 둘 다 낮으면 둘 다 얹음(윗꼭짓점에서 이어짐). 타일 위 순서로.
  - 풀: 윗면 가장자리 줄에 밝은 테 `w` 1px, 그 바로 바깥(낮은 쪽)에 어두운 선 `p` 1px(풀 위에서 0 α0.5와 비슷한 밝기), 변 너머로 삐죽한 풀잎 3개(높이 2·3·2px, `q` 몸 + `p` 끝 = 앞쪽 `iso_cliff_top` 풀 턱과 같은 색).
  - 돌: 테 `7` + 선 `2`, 풀잎 없음.
  - 확인 그림 `ArtSource/previews/field/edge_back_mock.png`(풀 둔덕 c + 돌 단 #, 낮은 풀밭 위).
- **PixelLab으로 다시 할 때(쓰지 않음, 참고용)**: 필드 NPC = `create_character`(32px, 8방향) 1명 2회. 초상 = `create_image_pixflux` 112px 1장 1회(후보 2장이면 2회), 모아·도윈과 같은 품질(`create_image_pro`)이면 1명 10회.

## 리에트의 집 안: 바닥·벽·가구 (2026-11-25, 메인 요청 — CH1_PLAN 5-5, 사용자: "커스터마이징 가능한 집으로")
- 전부 파이썬으로 직접 그림(`ArtSource/src/field/home.py`, PixelLab 0). 폴더 `Assets/Art/Field/`, 1프레임(난로만 애니).
- **바닥** `iso_floor_wood`(밝은 마루) `iso_floor_dark`(짙은 마루) `iso_floor_stone`(돌판) `iso_floor_mat`(밝은 마루 + 가운데 붉은 깔개): 32×32, 레이어 `tile`, 기존 iso 블록과 같은 모양(윗면 마름모 16 + 옆면 16). 윗면은 칸마다 같은 그림이 반복되므로 눈에 띄는 무늬 없이 차분하게(널 4장/칸·이음 줄은 연하게, 돌판 2×2/칸). 옆면(방 앞쪽 가장자리에 보임) = 바닥 두께 2줄 + 돌 기초.
- **벽** `iso_wall_<plaster|wood|stone>_<l|r>` + 창 `…_l_win` `…_r_win`(12장): **32×48**, 레이어 `wall`, 높이 40px.
  - **맞추는 법: 벽 그림의 왼쪽 위 = 그 칸 바닥 타일 그림의 왼쪽 위에서 40px 위(x 같음).** 즉 칸의 윗꼭짓점(타일 그림의 (16, 0)) = 벽 그림의 **(16, 40)**(왼쪽 위 기준 px). Unity 피벗으로 쓰면 (0.5, 8/48) = 아래에서 8px, 가운데.
  - `_l` = 왼쪽 열 0~15에만 그림(윗꼭짓점 → 왼꼭짓점, gx=0 쪽 변), `_r` = 오른쪽 열 16~31(윗꼭짓점 → 오른꼭짓점, gy=0 쪽 변). 그림 모양은 바닥 마름모의 뒤쪽 가장자리 줄 **위에** 서도록(그 줄을 덮음) → 칸마다 이어 붙이면 계단 없이 이어짐. 빛은 왼쪽 위: `_r`(+gy를 봄)이 밝고 `_l`(+gx를 봄)이 한 단 어두움.
  - 회벽 = 아래 나무 판벽(높이 12) + 띠 + 흰 회벽 + 위 들보. 나무 = 가로 널빤지. 돌 = 엇갈려 쌓은 돌. 창 = 나무 틀 + 십자 창살 + 하늘빛 유리 + 창턱.
- **가구** `home_*`: 레이어 `prop`. **기준점이 1칸 소품과 다름(스펙과 다른 점)**: 그림의 **아래 가운데 = 차지한 칸 묶음의 앞(가장 아래) 꼭짓점** — 건물과 같은 규칙(코드 `Stand(..., dy=-8)`). 납작한 깔개와 1×2 침대가 칸을 정확히 덮어야 해서. 소품 규칙(칸 중심 + 3px)으로 놓으면 5px 아래로 내려가 보임.
  - `_b` = gx·gy를 바꾼 방향을 **다시 그림**(좌우 반전 아님) → 돌려도 빛은 왼쪽 위 그대로.

| 이름 | 칸(gx×gy) | 캔버스 | 내용 |
|---|---|---|---|
| `home_bed` / `_b` | 1×2 / 2×1 | 64×47 | 짙은 나무 침대, 머리판은 뒤쪽(gy=0 / gx=0 끝), 흰 베개·시트 + 남색 누비 이불(놋쇠 바느질) |
| `home_table` | 1×1 | 28×28 | 밝은 나무 탁자 + 찻잔 |
| `home_chair` / `_b` | 1×1 | 20×35 | 등받이 의자. 기본은 +gy(화면 왼쪽 아래)를 봄, `_b`는 +gx |
| `home_chair_c` / `_d` | 1×1 | 20×32 | (v0.6.0 캡처 보고 추가) 등받이가 보는 사람 쪽: `_c`는 −gy(화면 오른쪽 위), `_d`는 −gx(화면 왼쪽 위)를 봄. 탁자의 +gx 쪽에 놓은 의자가 `_b`로는 탁자를 등져서 → 4방향이면 어느 쪽에 놓아도 탁자를 볼 수 있음. 확인 그림 `home_chairs4.png`(탁자 둘레 4방향) |
| `home_trunk` / `_b` | 1×1 | 26×27 | 놋쇠 띠·자물쇠 나무 궤짝, 앞(자물쇠)이 +gy / +gx |
| `home_shelf` / `_b` | 1×1 | 32×51 | 책·병 선반, 등이 gy=0 벽 / gx=0 벽에 붙음 |
| `home_desk` / `_b` | 2×1 / 1×2 | 58×39 | 책상(오른쪽 서랍 2칸) + 펼친 책·잉크병·깃펜·초 |
| `home_stove` | 1×1 | 24×57 | 무쇠 난로 + 연통, 놋쇠 문 안에 불. 태그 **`burn` 4×120**(모닥불과 같음) |
| `home_plant` | 1×1 | 18×28 | 테라코타 화분 + 잎 |
| `home_lamp` | 1×1 | 12×35 | 놋쇠 스탠드 등 |
| `home_rug` | 2×2 | 54×31 | 붉은 깔개(놋쇠 테두리·가운데 마름모 무늬), 납작 |
| `home_rug_small` | 1×1 | 22×15 | 둥근 청록 땋은 깔개, 납작 |

- 확인 그림: `ArtSource/previews/field/home_start.png`(시작 가구 4개 + 리에트), `home_plaster.png` `home_wood.png` `home_stone.png`(벽·바닥 3종에 가구 전부, 돌린 그림 포함), `home_furniture_sheet.png`(가구 낱장 4배).

## 작은·큰 고블린, 노점 주인, 꿈 배경 (2026-11-25, 같은 요청)
- **고블린 변형**(`ArtSource/src/enemies/goblin_variants.py`, PixelLab 0): 이끼 고블린의 완성 프레임을 그대로 키우고 줄임 → **태그·프레임 수·ms·캔버스·발 위치 모두 원본과 같음**(전투 64×48 태그 10개 51프레임, 공격 타격 5번째 / 필드 32×32 태그 5개 22프레임).
  - `moss_goblin_small` · `moss_goblin_small_field`: 폭 0.78 · 키 0.84(전투 키 약 23px), 몸이 한 단 밝은 초록 → 마르고 작은 놈.
  - `moss_goblin_big` · `moss_goblin_big_field`: 폭 1.30 · 키 1.16(전투 키 약 31px), 몸 초록 한 단 짙게 + 머리 이끼를 녹슨 갈색으로 → 어깨 넓은 큰 놈. 몸통에서 12px 넘게 뻗은 곳(곤봉 끝·쓰러진 몸)은 폭을 늘리지 않아 캔버스 밖으로 안 나감.
  - 크기 바꾸는 법: Scale2x 3번(8배, 사선이 깨지지 않게) → 발(아래 가운데) 기준으로 다시 찍기 → 끊긴 외곽선 메움.
  - UI 한도(UI_SPEC 13-5: 보통 적 키 ≤ 53px, 보스 ≤ 64px·반폭 ≤ 30) 대조(2026-11-25, 전 프레임): 이끼 고블린 섰을 때 키 27·반폭 15 / 가장 큰 프레임(공격) 키 39·반폭 28, 작은 23·12 / 33·22, 큰 32·20 / 45·31 — **모두 53 안**(캔버스가 48이라 넘을 수 없음). 반폭 최대는 공격 때 곤봉 끝. 2장 보스(녹슨 이빨)는 키 64·반폭 30 안으로 그릴 것. 확인 그림 `ArtSource/previews/enemies/goblin_variants_cmp.png`(위부터 보통·작은·큰).
- **노점 주인 `npc_stall`**(`Characters/`, `npc_field.py`): `npc_villager_a`를 다시 칠한 것(빨간 모자·청록 셔츠, 얼굴·수염·장화는 그대로). 태그는 다른 NPC와 같은 5개(`idle_se` `idle_ne` `idle_s` `idle_e` `idle_n` 4×150). 몸 모양이 마을 사람 A와 같으니 둘을 나란히 세우면 닮아 보임 — 따로 생긴 사람이 필요하면 PixelLab(1~2 크레딧, 사용자 허락 필요)으로 새로 뽑을 수 있음.
- **꿈 배경 `dream_bg`**(`Assets/Art/Environment/dream_bg.aseprite`, `ArtSource/src/environment/dream_bg.py`): **320×180**, 1프레임. 대본(04_ch1_script 8-1)이 "검은 화면 + 하얀 글자, 붉은 잎만 붉게, 1장에서는 설명하지 않음"이라 **어두운 그림**으로 그림 — 거의 검은 바탕, 아래쪽 옅은 안개, 왼쪽 1/3에 어두운 붉은 나무(뿌리 사이에 작은 흰 싸개, 얼굴 없음), 오른쪽 멀리 남색 코트 자락(위는 어둠에 묻힘), 차가운 흰 점 몇 개, 가운데 위쪽에 **밝은 붉은 잎 하나**. 가운데(x 120~230, y 60~120)는 글자 자리로 비움.
  - 레이어 6개 `sky` `fog` `tree` `coat` `snow` `leaf` — Merge Frame으로 들이면 한 장, Individual Layers로 들이면 줄마다 하나씩 켜는 연출 가능(예: dream_2에 `leaf`, dream_3에 `tree`, dream_4에 `snow`, dream_5에 `coat`).
- PixelLab 0 사용(남은 약 19).

## 탑다운 필드 시험 세트 (2026-11-24, 메인 요청 — 사용자: "포켓몬식 탑다운도 시험판으로 만들어봐")
아이소메트릭 시험판과 **같은 지도**를 비스듬히 내려다본 탑다운(바닥은 위에서, 서 있는 것은 3/4 앞모습)으로 비교하기 위한 최소 세트.
- 비교: `ArtSource/previews/field/top_vs_iso.png`(왼쪽 아이소 / 오른쪽 탑다운, 같은 지도·같은 규칙으로 배치), 화면 크기(320×180) 확대: `top_closeup.png`. 배치 미리보기 `ArtSource/tools/top_preview.py`(칸 16×16, 높은 칸은 윗면을 높이×8px 올리고 `top_wall`을 그 아래에 쌓음, 줄 순서대로 그리고 그 줄의 서 있는 것을 바로 뒤에).
- 만드는 법: 타일 `ArtSource/src/field/top_tiles.py`(직접 그림, 크레딧 0) · 소품·캐릭터 `top_field.py`. PixelLab 9생성(주인공 7, 고블린 2) → 잔여 약 213.

| 파일 | 크기 | 내용 |
|---|---|---|
| `top_grass` `_b` `_c` | 16×16 | 밝은 청록 한 색 + 풀포기·그늘 몇 개(변형마다 자리 다름). 무늬가 16px마다 이어져 이음매 없음 |
| `top_grass_flower` | 16×16 | 같은 풀 + 작은 꽃 3송이 |
| `top_path` `_b` | 16×16 | 평평한 옅은 라벤더 길 + 자갈 몇 개(보로노이 돌길을 먼저 해봤는데 16px에선 지저분하고 반복이 커서 버림) |
| `top_stone` | 16×16 | 유적 돌 단 윗면: 엇갈린 돌판(16×8 줄눈), 실금 1개, 줄눈 모서리 이끼 |
| `top_wall` | 16×8 | 절벽 앞면(윗면보다 어두운 돌, 반 줄씩 엇갈린 줄눈, 이끼 한 방울) — 위아래로 쌓아도 이어짐 |
| `top_bridge` | 16×16 | 나무 다리(좌우로 건넘): 세로 널빤지 + 위아래 난간·못 |
| `top_water` `_2` | 16×16 | 파란 물 + 물결·반짝임(16px마다 이어짐), 2번은 물결 2px 이동·반짝임 위치 바뀜 |
| `top_tree` `top_tree_red` `top_pillar` `top_chest` | 아이소용과 같음 | 아이소용도 "서 있는 것의 3/4 모습"으로 그린 그림이라 **같은 픽셀 그대로 복사**(32×59 · 36×57 · 18×40 · 18×20) |
| `Characters/heroine_top` | 32×32 | `idle_down` `idle_up` `idle_side` 4·150, `walk_down` `walk_up` `walk_side` 6·100(루프), side = 오른쪽. 칼을 오른손에 내려 든 채. 키 약 28px(필드용과 같음) |
| `Enemies/moss_goblin_top` | 32×32 | `idle` 4·150, `walk_in` 6·100, 왼쪽을 봄 |

- 주인공 `walk_down`: 처음 뽑은 것은 2번째 프레임에서 칼이 가로 막대로 깨지고 3~6번째에서 칼이 반대 손으로 바뀜 → 대기 첫 프레임을 시작 자세로 넣어 다시 뽑음(모든 프레임 같은 손).
- 탑다운에서 물가·길 가장자리 전용 타일(물가 테두리 등)은 없음 — 시험판 지도엔 사각 경계로 보임. 정식으로 가면 가장자리 타일 세트가 필요.

## Unity 임포트 제안 (메인 세션용)
- 공통: PPU 32, Filter Point, Compression None. 색 모드 RGB, 반투명 없음.
- heroine / moss_goblin: Import Mode **Merge Frame**, 피벗 **Bottom Center**(발 = 캔버스 아래 가운데). 루프 태그: `idle walk_in stance clash`(둘 다) + 주인공 `chain_pull` `arcane_charge` — 나머지 1회. `guard` `death`는 끝 프레임 유지.
- forest_bg: 정지 배경이면 Merge Frame 1장, 레이어별로 쓰려면 **Individual Layers**(`front`는 캐릭터보다 위 정렬). 피벗 Bottom Left 권장(월드 0,0 = 화면 왼쪽 아래).
- portrait: Merge Frame, 피벗 Center, `neutral`만 루프(깜빡임). 표정 태그는 1프레임.
- 카드: Merge Frame, 피벗 Center.
- 필드 타일 `iso_*`(32×32 블록): 피벗 **Center**(시험판 코드 `Put()`이 그림 중심 = 마름모 중심 8px 아래로 놓음). 세워진 것·`heroine_field`·`moss_goblin_field`: 피벗 Bottom Center(코드 `Stand()`는 피벗과 상관없이 아래 가운데를 맞춤). 필드 캐릭터 루프 태그: 전부.

## 스펙과 다른 점 / 제안 (스펙 문서는 수정하지 않음)
- 고블린 키 27px(스펙 22~26) — 위 참고.
- 주인공 `victory`: 칼집이 없는 디자인이라 "집어넣기" 대신 칼을 내려 idle 자세로 끝남.
- 배경: 패럴랙스용으로 레이어를 따로 움직이면 경계가 보일 수 있음 → 정지 배경 권장.
- 프레임 수·ms·타격 번호는 스펙 그대로. 예외(메인 요청으로 바뀜, ASSET_SPEC 갱신은 메인 몫): `arcane_slash` 10·60·타격 6번째 → **9·60·방출 4번째**, 새 태그 `arcane_charge` 4·90 루프, `chain_pull` 3·80 루프.

## 남은 것 / 다음에 할 수 있는 것
- (선택) 고블린 `ready_high/mid/low`(노린 칸 예고 자세) — GDD 추후 항목.
- (선택) 배경 `loop` 살랑임, 주인공 `walk_in` 보폭 키우기.
- PixelLab 원본·후보는 `ArtSource/pixellab/`에 보관(다시 뽑지 않고 재조립 가능).

## 탑 유실물·아티팩트 아이콘 (2026-11-30, 메인) — 공개 에셋 리컬러
- **원본**: Cainos 「Pixel Art Icon Pack - RPG」(itch.io, $0, 32×32 107개) → `ArtSource/third_party/cainos_icons_rpg/`. 상업·수정 가능, **크레딧 불필요**, **재배포·재판매 금지**(그래서 원본 폴더는 공개 저장소·배포에 올리지 않음). 사용자 11-30 허락.
- **스크립트**: `ArtSource/src/items/loot_icons.py` — 흰 스티커 테두리 지우기 → (붉은 잎·남색 실·뿌리 구슬만 색상 돌림) → OKLab 색상으로 우리 팔레트의 **색 가족(빨강·갈색·금·풀·청록·파랑·보라·분홍·안개·강철)**을 고르고 밝기로 칸 고르기 → 바깥 테두리 = 잉크 `0`.
  - 처음엔 가장 가까운 색 하나로만 바꿨더니 회색·베이지가 살색·청록으로 얼룩졌음 → 색 가족 방식으로 바꿈. 쇠붙이는 `steel`(d e f), 뼈·진주는 `fog`(4~7), 나무 방패·상자·모래는 낮은 문턱으로 갈색 유지.
- **결과**: `Assets/Art/UI/ui_loot.aseprite`(유실물 21) · `ui_relics.aseprite`(아티팩트 12), 레이어 하나 = 아이콘 하나(`ui_items`와 같은 임포트 규칙에 추가). 미리 보기 `ArtSource/previews/items/loot_relics.png`(왼쪽 원본 · 오른쪽 리컬러).
- 아티팩트 짝: 숫돌=은괴(채도↓) · 이끼 부적=에메랄드 · 나무껍질 덧대기=나무 방패 · 낡은 버클=허리띠 · 사슬 고리=밧줄(강철색) · 모래 한 줌=은 조각 더미 · 붉은 잎=깃털(빨갛게) · 뿌리 구슬=진주(주황) · 돌가루 주머니=배낭 · 소리 없는 방울=등불 · 흰 돌잎 조각=다이아 · 남색 실=실패(남색).
- 아트 세션 몫(나중): 우리 손으로 다시 그리거나 다듬기(특히 2×2 물건은 지금 2배 확대라 픽셀이 굵음).


## 모양 있는 유실물 7개 (2026-12-07, 메인 요청 — 사용자: "유실물이 전부 정사각형 모양이라 돌리는 기능의 의미가 없어. 다양한 블록 모양의 유실물을 추가해야 할 것 같아.") — 도트 초기 제작 세션
- 손그림(파이썬, PixelLab 0, 팩 그림 안 씀): `ArtSource/src/items/loot_shapes.py`. 기존 `ui_loot` 결(덩어리감 있는 명암 + 잉크 외곽선 `0`, 빛 왼쪽 위, 40색).
- **규칙**: 가방 한 칸 = 32px. 캔버스 = 모양의 바깥 상자(가로 칸×32, 세로 칸×32). 모양에 안 드는 칸은 완전히 투명(스크립트가 칸 밖 픽셀 0을 확인). 그림 방향 = 아래 표의 모양 그대로(게임이 90°씩 돌림).
- **파일**: `Assets/Art/UI/loot_shapes/<id>.aseprite` — 물건 하나에 파일 하나(캔버스 = 그 상자, 레이어 `icon`, 1프레임). `ui_loot.aseprite`는 32×32를 레이어로 나누는 파일이라 크기가 다른 그림을 넣을 수 없어 따로 둠. 임포트는 Merge Frame · 피벗 Center(또는 왼쪽 위)면 됨 — 규칙 추가는 메인 몫.

| id | 모양(위 줄부터) | 캔버스 | 그림 |
|---|---|---|---|
| `loot_spear` | X / X / X | 32×96 | 부러진 창: 위 칸 강철 창날(가운데 능선, 녹) + 놋쇠 물미 + 찢긴 붉은 깃, 아래로 나무 자루, 맨 아래 부러진 끝 |
| `loot_bone` | XX / X. | 64×64 | 짐승 턱뼈: 윗줄 두 칸에 이빨 줄, 왼쪽 아래 칸으로 턱가지(끝에 관절 둘), 신경 구멍·금 |
| `loot_sickle` | XX / X. / X. | 64×96 | 녹슨 낫: 왼쪽 세 칸에 자루(가죽 감개·놋쇠 물미), 윗줄로 휘어 넘어가는 날(안쪽 날 밝게, 녹 점) |
| `loot_pickaxe` | XXX / .X. / .X. | 96×96 | 곡괭이: 윗줄 세 칸에 양날 머리(가운데 눈 + 쐐기), 가운데 열로 자루 |
| `loot_chain` | .XX / XX. | 96×64 | 쇠사슬 뭉치: 오른쪽 위에서 왼쪽 아래로 이어지는 큰 고리들 + 뒤쪽 어두운 고리들, 끝에 놋쇠 고리 |
| `loot_antler` | X.X / XXX | 96×64 | 사슴뿔 한 쌍: 아래 가운데 머리뼈 조각에서 양쪽 위 칸으로 뻗는 뿔(가지 셋씩), 위 가운데 칸은 비어 있음 |
| `loot_bow` | XX / X. / XX | 64×96 | 옛 활: 오른쪽으로 열린 C 모양 활대(손잡이 감개·힘줄 묶음·뼈 고자), 끊어진 시위가 위 고자에서 늘어지고 아래에 말려 있음(가운데 오른쪽 칸은 비어 있음) |

- 칸마다 채운 비율은 0.11~0.64(가는 물건이라 낮은 칸이 있음: 활의 고자 칸 0.11~0.12). 미리 보기 `ArtSource/previews/items/loot_shapes.png`(위 = 가방 격자 위, 아래 = 90° 돌린 모습).
