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
