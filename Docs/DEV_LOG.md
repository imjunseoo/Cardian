# Cardian — 개발 로그 (메인 세션)

## v0.1.0-proto (2026-11-24) — 핵심 시퀀스
- 조우 → 배치(손패 6장 유지, 칸 3개 드래그/클릭/1·2·3) → 전투 개시(Space) → 내 공격(1→2→3칸) → 적 공격(숨겨진 노림 칸)
  → [패링 카드가 노린 칸이면 WASD 경합(4~6키, 3초) → 반격] / [피격(막기 적용)] → 반복 → 승리·패배(다시하기, R).
- 규칙: `Assets/Scripts/Model`(순수 C#, `BattleModel.ComputePlan`이 칸 성격·자리 보너스·강화를 미리 계산). EditMode 테스트 12개.
- 연출: `BattleDirector` = Docs/FX_LOG.md 1절 타이밍(히트스톱은 캐릭터만 정지, 방향성 흔들림, 경합 단계별 상승).
- UI: `BattleUi`·`CardWidget`·`HpBar` = Docs/UI_SPEC.md v1 좌표 그대로(960×540 ×2).
- 아트: UI·FX 세션 그림 연결됨. 캐릭터·적·배경·포트레이트·카드 일러스트는 도트 세션 진행 중 → 지금은 `Placeholder`(코드 생성 임시 도트).
- 사운드: 사운드 세션 효과음 연결됨(파일 없으면 조용히 넘어감).

## v0.1.1 (2026-11-24) — UI 검수 #1 반영
- 잘린 스프라이트 1:1 배치(`Ui.PlaceSprite`, `PixelSprite`), 바 채움 Simple, 반 픽셀 방지(`TextSnap`), 딤 알파(Linear), 상세 상자 단계별 문구, 결과 패널 124, SPACE `i`, 합계 0 → `3`, 드래그 임계 8px.
- 버그: 없는 태그를 루프 태그로 대신하면 "애니 끝 대기"가 2초 늘어지던 문제 → `FighterView.OnceRemaining`.
- 주인공 아트(핵심 9태그) 연결됨. 캡처 플래그 추가: `-cdHold i:hover|select|slot0~2|invalid`, `-cdClashInterval s`, `-cdClashFailHold`.

## v0.1.5 (2026-11-24)
- UI 검수 #2~#6 반영(도트 숫자 `ui_digits` + 밀어 올리기 쌓기, 경합 결과 제목, 결과 패널 등) → 검수 #5·#6 "고칠 것 없음".
- 도트 세션 아트 전부 연결: 주인공 17태그, 이끼 고블린, 숲 배경 5레이어(캔버스 피벗 그대로 원점에), 카드 일러스트 8, 초상. CC0 사운드 36개.
- Unity-MCP(AI Game Developer) `com.ivanmurzak.unity.mcp` 1.10.0 추가(openupm scoped registry). `.mcp.json`은 사용자가 에디터 플러그인 창에서 생성(.gitignore에 있음).
- 초상 뒤 배경 `ui_portrait_bg`가 있으면 (10,316)에 깔림(UI_LOG J1 대비).

## v0.1.7 (2026-11-24) — 임포트 버그
- **함정**: `.aseprite` 그림만 바뀌면(셀 크기·아틀라스 크기는 그대로) Aseprite 임포터가 `.meta`의 옛 스프라이트 사각형을 유지 → 새 그림이 옛 불투명 범위로 잘린다(초상·이펙트 v2가 잘려 보임).
  해결: `AsepriteImportDefaults.ClearStoredSpriteRects`(임포트 전 저장된 사각형 비움) + `ReimportAllArt`(연결·빌드 때마다 강제 재임포트). 확인: 초상이 원본과 픽셀 일치.
- 캡처 플래그 `-cdHand a,b,c`(첫 손패 지정).

## v0.1.8 (2026-11-24) — 사슬 찌르기 연출, 하위 세션 중지
- 사슬 찌르기(사용자 지정): 사슬 발사(140ms) → 걸림(불꽃·떨림, 110ms 대기) → 당기며 날아감(160ms, 최대 5px 뜸, 지나간 링크 삭제) → 도착 찌르기·2연타. `ChainFx`, `FighterView.ShowFrame/FlyTo`. GIF: `Docs/shots/chain_thrust_v018.gif`.
- FX_LOG 8절 위치 21곳 반영(근접 E.x−24, 반격 E.x−22로 내딛기 등).
- 사용자 요청으로 하위 세션 4개 진행 중지(세션 부족). 멈춘 시점에 미완료였던 것:
  - UI: 구역별 패널 색 다르게(`ui_panel_inventory/portrait/deck/slots` 제안) — 목업 단계에서 중지.
  - FX: FX_LOG 1-4 chain_thrust 줄을 새 연출에 맞게 고치기 요청.
  - 도트: 사슬 당김 전용 자세 `chain_pull` 제안(선택).

## v0.1.9 (2026-11-24) — 재개, 구역 색
- 중지 후 점검: 도트 verify 12/12(1px 틈 없음), FX verify 17/17, 사운드 36개, 테스트 12/12, 빌드 성공 → 유실 없음.
- UI_SPEC v1.6 구역 색(2안 머리띠) 반영: `Ui.ZonePanel` + 9-slice(inventory·deck 6,24,6,6 / portrait·slots 6), 머리띠 위 글자색(손패 수 `8`, 덱 `w`).
- 하위 세션 재개: UI(v019 검수), 도트(`chain_pull`), FX(FX_LOG 1-4 사슬 줄 + 위치 검수).

## v0.2.0 (2026-11-24) — chain_pull
- 주인공 18태그: `chain_pull`(3·80 루프)을 사슬 당김 비행 구간에 사용(없으면 chain_thrust 3·4 고정). 손 기준 x+15, 코드 아치 3px. ASSET_SPEC 3-1에 행 추가. GIF `Docs/shots/chain_thrust_v020.gif`.
- UI 검수 #7 통과(구역 색 v1.6). FX 위치 검수용 캡처 11장 `Docs/shots/build_v019_fx_*.png` 전달.

## v0.3.0 (2026-11-24) — 다듬기 1차: 카드 이동 연출, 마력 베기 전용 연출
- 드로우: `BattleModel.LastDrawn/LastDrawnBeforeReshuffle/LastReshuffled` → `BattleUi.BeginDeal`(같은 프레임에 새 카드 숨김·덱 숫자 되돌림) + `DealCo`(70ms 간격, 뒷면 비행 180ms, 뒤집기 100ms, 장마다 `sfx_draw`). 덱이 비면 중간에 `ReshuffleCo`(버린 더미 → 덱). 턴 끝 `DiscardCo`(칸 카드 → 버린 더미) 뒤에 `EndTurn`.
- 마력 베기: `BattleDirector.ArcaneSlash` — 제자리에서 모으기 360ms(배경 45% 어둡게 `WorldView.Dim`) → 방출 프레임에 검기(`fx_arcane_wave` `fly`, 120ms 비행, `WorldView.FxObject/MoveFx`) → 명중(`fx_arcane` + `WorldView.Flash` + 스톱 110 + 흔들림 4/200) → 3번 칸이면 폭발 한 번 더(`fx_arcane_big`). 새 그림·소리가 없으면 기존 것으로 대신(`AudioManager.SfxOr`).
  - 임시값: 방출 프레임 6, 칼끝 H(+18,+10), 모으는 위치 H(−4,+14) → 도트·FX 세션 값이 오면 `ArcaneReleaseFrame/ArcaneTip/ArcaneChargeAt` 교체.
- 규칙 추가(GDD 5-1): 기본 베기 외 공격 카드는 카드마다 전용 모션·연출.
- 새 효과음 이름(사운드 세션 요청): `sfx_arcane_charge`, `sfx_arcane_wave`, `sfx_shuffle`, `sfx_discard`.
- 문서: 필드 씬 기획 초안 `Docs/GDD_FIELD.md`, 다음 단계 `Docs/ROADMAP.md`. 스토리 세션 시작(`Docs/STORY/`).
- 캡처 요령: 첫 드로우는 Plan 신호 전에 일어남 → `-cdShotAt Encounter -cdShotAfter 1.35 -cdSeq …`. GIF `Docs/shots/deal_v030.gif`, `arcane_slash_v030.gif`.
- 새 세션 모델: 메인만 Fable, 새로 여는 세션은 Opus(사용자 지정).

## v0.3.1 (2026-11-24) — 아이소메트릭 필드 시험판
- `IsoField`(Presentation/Field): 320×180 렌더 텍스처를 화면 전체(×6)로. 전투 월드와 겹치지 않게 x=600 유닛에 둠. 지도는 코드 안 글자 배열(`Rows`).
- 전환: `GameRoot.EnterField / StartBattleFromField / OnRetry`, `BattleDirector.Halt`, `BattleUi.SetVisible`. F2 = 필드 ↔ 전투.
- 캡처 플래그: `-cdField`(필드로 시작) `-cdFieldAt gx,gy`(주인공 위치) `-cdFieldWalk x,y`(그 방향으로 계속 걷기).
- 확인: 걷기·가림·높은 단·다리 캡처, 적과 닿아 전투 진입 캡처. **미확인**: 전투 후 R로 필드 복귀(자동 입력이 없어 캡처 못 함).

## v0.3.2 (2026-11-24) — 마력 베기 확정값, 드로우 다듬기
- 주인공 19태그: `arcane_charge`(4·90 루프) 추가, `arcane_slash` 9·60으로 다시 그림(방출 4번째, 칼끝 H(+25,+12)). FX 3종(`fx_arcane_charge` play/release, `fx_arcane_wave` fly, `fx_arcane_big`).
- `ArcaneSlash`를 FX_LOG 1-4b 값으로: 모으기 fx H(−8,+12), 검기 T → E(−10,T.y) 120ms, 번쩍 50%·40ms, 보너스 폭발 E(−2,+13) 스톱 90·4/220, 어둡게 해제는 마지막 폭발부터. 숫자는 하나(모델이 한 번에 피해).
- 드로우(FX_LOG 1-14): 호 12px, 뒤집힘 단계식(20ms×4), 버림 1→3 순서 160ms 가속.
- GIF `Docs/shots/arcane_slash_v032.gif`, `deal_v032.gif`.

## v0.3.3 (2026-11-24) — 필드 시험판: 마우스 이동
- 사용자 의견 "WASD로 이동하니까 불편하고 버벅인다, 마우스 이동은?" → 클릭 이동 추가(`IsoField.SetGoal/FollowPath/PickTile`): 8방향 길찾기(모서리 가로지르기 금지, 높이 반 칸까지), 못 가는 칸을 누르면 가장 가까운 갈 수 있는 칸으로, 누르고 있으면 0.2초마다 다시 찾음, 칸 커서·목표 표시.
- 끊김 원인: 52px/s + 정규화 이동이라 프레임당 0px·1px이 불규칙하게 섞임 → 가로 60px/s(1px/프레임)·세로 30px/s로 고정(키·마우스 공통), 구간 사이 남은 시간 이월.
- 캡처 플래그 `-cdFieldClick gx,gy`(그 칸을 클릭한 것처럼). 확인: 다리 건너기·목표 도착·계단으로 돌 단 오르기 캡처. **미확인**: 실제 마우스 좌표로 칸 집기(자동 입력 없음).
- 사운드 v2(전투 효과음 22개 강화 + 새 4개)가 이 빌드부터 들어감.

## v0.3.4 (2026-11-24) — 스토리 확정 문구
- 스토리 정본 `Docs/STORY/`(00 설정집 · 01 줄거리 · 02 게임용 요약 · 03 문구 가이드 · novel 12장). 주인공 이름 **리에트**.
- 03_text_guide 2절 반영: 포트레이트 이름 "용병" → "리에트", 패배 문장 "리에트가 쓰러졌다...".
- 규칙: 대사·툴팁·적/지역/보상 이름이 필요하면 자리와 글자 수 제한을 붙여 스토리 세션에 요청(설정집에 먼저 적고 회신).

## v0.3.5 (2026-11-24) — 필드 시험판에 실제 그림
- 도트 세션 아이소메트릭 시험 세트 연결: `Assets/Art/Field/iso_*`(타일 11, 나무·기둥·상자 4), `heroine_field`(idle/walk × se·ne, 왼쪽은 코드 반전), `moss_goblin_field`.
- 사용자 의견 "맵 타일에 반복되는 패턴이 너무 많아서 눈이 아플 수도" → 칸마다 변형을 섞음(`iso_grass`·`_b`·`_c`, `iso_path`·`_b`, 칸 좌표 해시).
- 화면 `Docs/shots/iso_field_art_*.png`.
- 초상: 확정 설정(리에트)에 맞춘 수정 후보 3개 + 절제된 표정을 도트 세션에 요청(사용자가 고르기 전에는 게임 파일 유지). 머리핀은 설정집을 "오른쪽 머리"로 고침.

## v0.3.6 (2026-11-24) — 리에트 초상 C안
- 초상을 확정 설정에 맞춰 교체(C안: 더 어른스럽고 무표정, 눈은 손으로 다시 그림). 표정 절제(피격 = 한쪽 찡그림·입 다묾, 승리 = 입꼬리 1px), 새 태그 `reveal`(은빛 눈, 아직 코드에서 안 씀).
- 확인: 테스트 12/12, 빌드, 배치·피격·승리 화면의 초상 캡처(`Docs/shots/build_v036_plan.png`).
- BGM: 칩튠 후보 4곡을 받아 미리듣기 비교 칸에 넣었으나 사용자가 지금 곡 유지로 정리(사운드 세션).
- 이 시점에 하위 세션 6개(도트·FX·UI·사운드·스토리) 모두 대기 상태. **커밋은 아직 한 번도 안 함.**

## v0.3.7 (2026-11-24) — 첫 커밋, 초상 눈 재수정
- 초상: 사용자가 도트 세션에 직접 준 의견(눈이 얼굴 밖으로 튀어나옴, 다시 그린 눈이 너무 작음) 반영판을 빌드에 넣어 확인.
- **첫 커밋 `87e12d0`**(사용자 요청). main, 푸시 안 함.

## v0.3.8 (2026-11-24) — 필드 시험판 두 시점, 우클릭 이동·좌클릭 상호작용
- `IsoField`를 두 시점 겸용으로: `Create(topDown)`, `ToScreen/Depth/SpeedY`가 시점에 따라 바뀜. 탑다운은 `BuildTilesTop`(16×16 바닥 + 8px 절벽 줄), 4방향 태그(`idle/walk_down·up·side`).
- 조작(사용자 결정): 우클릭 = 이동, 좌클릭 = 상호작용(`Interact`: 상자 열기·기둥·붉은 나무 조사, 멀면 걸어가서. 적을 누르면 다가감). 상호작용할 수 있는 칸은 커서가 금색. 아이소메트릭은 키보드 이동 없음, 탑다운은 WASD 허용.
- 키: F2 아이소메트릭, F3 탑다운, F1 전투 화면. 인자 `-cdFieldTop`, `-cdFieldUse gx,gy`(좌클릭한 것처럼).
- 확인(캡처): 탑다운 시작·돌 단·다리 건너기, 두 시점의 기둥 조사·상자 열기. 탑다운 캡처에 실제 마우스 위치의 칸 커서가 찍힘(칸 집기 동작). **미확인**: 실제 클릭 입력, 전투 후 R 복귀.
- 조사 문구·재화 이름은 임시(스토리 세션에 요청함). 탑다운 그림은 도트 세션에 요청함.

## v0.3.9 (2026-11-24) — 탑다운 시험 그림, 스토리 문구
- 도트 세션 탑다운 시험 세트 연결(`top_*` 타일 11 + `top_wall`, 세워진 것 4, `heroine_top` 4방향, `moss_goblin_top`). 두 시점 같은 장면 비교 `Docs/shots/field_top_vs_iso_build.png`.
- 도트 세션 메모: 탑다운 정식판은 물가·길 가장자리용 테두리 타일이 따로 필요(지금은 경계가 네모로 보임).
- 필드 조사 문구를 스토리 문구로(03_text_guide 8절), 재화 이름 은화(닢). 「결 보기」 3단계 설계안을 GDD 6-1절에 기록(사용자 확인 대기, 구현은 나중).
- 초상 `reveal`(은빛 눈) 재수정판도 이 빌드에 포함(게임에서 아직 안 씀).

## v0.4.0 준비 (2026-11-24) — 결정: 아이소메트릭, 결 보기, Unity-MCP
- 사용자 결정: 필드 시점 **아이소메트릭 확정** · 「결 보기」 3단계 설계안 승인 · **앞으로 Unity 작업은 Unity-MCP로**.
- Unity-MCP: `.mcp.json`(http, ai-game.dev 중계, 인증 헤더 포함 → gitignore). 에디터가 열려 있어야 `list_engine_instances`에 잡힘. 에디터가 열려 있으면 배치 빌드는 거부됨.
- 열린 에디터용 빌드 입구 `ProjectSetup.WireAndBuild()`(메뉴 `Cardian/Wire + Build Windows (에디터 유지)`). `BuildBatch`는 에디터를 끝내므로 열린 에디터에서 호출 금지.
- 초상 v3(사용자 샘플 기반, 도트 세션)로 교체됨. 이전 C안 백업 `ArtSource/backup/portrait_heroine_C.aseprite`.

## v0.4.0 (2026-11-24) — Unity-MCP로 첫 빌드, 초상 v3
- Unity-MCP로 진행: `tests-run` EditMode 12/12, `script-execute`로 `ProjectSetup.WireAndBuild(true)` 빌드.
- **함정 1**: 메인이 추가한 `WireAndBuild`의 문자열에 줄바꿈이 들어가 컴파일 오류 → 에디터가 Safe Mode로 뜸. 파일을 고친 뒤 에디터에서 Ctrl+R(Refresh)로 복구. 스크립트를 패치로 고칠 때 `
` 같은 이스케이프를 넣지 말 것.
- **함정 2**: 배치 빌드 결과물 위에 에디터 증분 빌드를 얹자 Managed DLL은 옛것(18:31), 데이터만 새것 → 플레이어가 "different serialization layout (UniversalRenderPipelineAsset) … Crash"로 시작 직후 종료. `BuildOptions.CleanBuildCache`(=`WireAndBuild(true)`, 메뉴 `Cardian/Wire + Clean Build Windows`)로 해결.
- 초상 v3(사용자 샘플 기반, 사용자 확정)가 빌드에 들어감: 배치·피격·승리 화면 캡처 확인(`Docs/shots/build_v040_plan.png`). 관찰: 머리색(회청)이 초상 배경(라벤더)과 비슷해 윤곽 대비가 낮음.
- 에디터가 연 뒤 바뀐 파일: `ProjectSettings.asset`(preloadedAssets 1개 추가), `URPProjectSettings.asset`(머티리얼 버전 9→10), `Assets/Scenes/SampleScene.unity`, `.claude/`(MCP 스킬 폴더, 미추적).

## v0.4.1 (2026-11-24) — 필드 정식 구현 1단계(아이소메트릭)
- **진행 상태** `Model/GameState.cs`(순수 C#): HP·덱·은화·빈 패·의뢰(`Quest`, 1장 「이끼 고블린 퇴치」 3마리)·기록(`Flags`: 연 상자, 쓰러뜨린 적). `Win/Lose/OpenChest`. 테스트 5개 추가(EditMode 17/17).
- **전투 연결**: `GameRoot.StartBattleFromField(enemy, foeFlag)` — 필드의 HP·덱으로 전투 시작(`BattleModel(seed, enemy, deck, heroHp)`). 끝나는 순간 `OnBattlePhase`가 보상·손실을 반영: 승리 = 은화(이끼 고블린 6~10닢) + 의뢰 진행 + 빈 패, 패배 = 은화 20% 잃고 HP 가득·시작 지점. 결과 패널 둘째 줄·버튼([돌아가기])이 바뀜(`BattleUi.ResultNote/RetryLabel`).
- **게임이 필드에서 시작**. 전투만 보기: `-cdBattle`(또는 `-cdAuto`/`-cdShotAt`, 게임 안 F1).
- **줌**: 필드 렌더 텍스처를 줌에 맞춰 다시 만듦(화면 px ÷ 월드 px = 6/4/**3 기본**/2, 마우스 휠, `-cdFieldZoom n`). 사용자 의견 "시야가 너무 제한적, 넓게 볼 수 있게".
- **지도 데이터**: `Assets/Resources/Maps/start_forest.txt`(줄 = gy, 글자 = gx, `;` 주석). 없으면 코드 안 `Rows`.
- **HUD(임시)**: 왼쪽 위 이름·HP 바·은화/빈 패·현재 의뢰, 아래 조작 안내. 상자는 은화 5~9닢(한 번만, 기록됨).
- 캡처 플래그 `-cdAutoReturn`(결과 뒤 4초에 [돌아가기]) → **전투 후 필드 복귀를 처음으로 확인**: 승리 = 그 적 사라짐·은화/빈 패/의뢰 1/3 반영, 패배 = 시작 지점·HP 가득.
- 에디터 빌드 전에 씬·에셋 자동 저장(`WireAndBuild`) — 빌드마다 뜨던 Save 창 방지.
- 화면: `Docs/shots/field_v041_zoom3.png`, `field_v041_zoom2.png`, `field_v041_after_win.png`.
- 다음: 저장/불러오기(JSON), 모른힐 마을·NPC 대화·의뢰 보고(F3~F4), 1장 지도 정식 설계(스토리 02 A절), 필드 HUD·대화창 UI 설계(UI 세션).

## v0.4.2 (2026-11-24) — 1장 작업 시작: 의뢰 단계 · 덱 규칙 · 저장 (CH1_PLAN C1)
- 계획 `Docs/CH1_PLAN.md`(단계 C1~C7, 메인 기본값, 세션별 요청). 스토리(1장 대본)·UI(대화창·덱 인벤토리·HUD·타이틀)·도트(모른힐·NPC)·사운드(필드 소리)에 요청 보냄.
- `GameState`: 의뢰 단계 `QuestStage`(Offered→Active→Done→Reported, `Accept/Progress/ReportQuest`), 보유 카드 `Owned` + 덱 편집(`AddToDeck/RemoveFromDeck`, 10~20장, 시작 12장 + 여벌 베기·막기·응급약), `ToData/FromData`(모르는 카드·규칙 밖 덱은 기본 덱으로).
- `SaveSystem`: `<저장 폴더>/save1.json` 자동 저장(전투 후·상자·의뢰 수락·종료 시 위치). 시작할 때 저장이 있으면 이어 함. **F9 = 저장 지우고 처음부터(임시)**.
- 캡처·검증 인자: `-cdSaveDir "폴더"`(다른 저장 폴더), `-cdNoSave`(읽지도 쓰지도 않음) — **앞으로 캡처에는 둘 중 하나를 꼭 붙일 것**(사용자의 실제 저장을 건드리지 않게).
- 임시: 의뢰 게시판이 없어서 숲에 들어서면 1장 의뢰를 자동 수락.
- 확인: EditMode 20/20, 저장 폴더를 따로 둔 두 번 실행(상자 열고 종료 → 다시 켜면 같은 위치·은화 6닢·열린 상자·의뢰 진행 중), 실제 저장 폴더는 안 건드림.

## v0.4.3 (2026-11-24) — 1장: 모른힐·대화·의뢰 게시판·지도 이동 (CH1_PLAN C2~C4)
- 대본 → 데이터: `Tools/build_story_data.py`(대본 표 81줄 → `Resources/Story/ch1.json`), `StoryDb`. 대사 선택 규칙 `Model/Ch1.cs`(모아·도윈·토르벤·미나, 의뢰 단계별, 보고 → 1장 끝 장면) + 테스트 3개(EditMode 23/23).
- 지도: `Tools/build_maps.py` → `mornhill`(24×20: 길드·광장·여관·방앗간·숲 문), `start_forest`(28×22: 옛 돌길·유적 단·돌다리, 이끼 고블린 3, 상자 3 중 하나는 다리 건너). 지형 글자 추가 `d` 흙길 `p` 돌바닥 `W` 건물 벽(임시: 돌 블록).
- 필드: `_objects.json`의 NPC·조사 지점·게시판·출구(`IsoField.BuildObjects`), 출구 칸을 밟으면 `GameRoot.Travel`(필드를 새로 만듦, 지역 이름 표시). 수락 전 숲 문은 막고 한마디. 다리 끝도 막음(2장에서 열림).
- 대화창 `FieldDialogue`(임시 배치): 화자 + 최대 3줄, 한 글자씩, 좌클릭·Space·E. 의뢰서 팝업(선택지 2개). 대화 중에는 이동·적이 멈춤.
- 새 게임은 모른힐에서 시작(`GameState.Map = "mornhill"`). 숲에서 자동 수락하던 임시 코드 제거.
- 캡처 인자: `-cdFieldMap 이름`, `-cdTalkAuto 초`(대사 자동 넘김), `-cdAskAuto 0|1`(선택지 자동).
- **버그 2개(캡처로 발견·수정)**: 대사가 안 나옴(글자음 판정에서 `full[-1]` 예외로 코루틴이 죽음), 선택 버튼 글자 없음(`Ui.Button`은 빈 글자면 Label을 안 만듦).
- 확인(캡처): 모른힐 전경, 모아 첫 대사, 의뢰서 팝업, 수락 후 HUD, 도윈이 숲 문으로 이동, 숲으로 이동·지역 이름, 수락 전 숲 문 막힘. **미확인**: 3마리 → 보고 → 끝 장면을 통으로 한 판.
- NPC·건물·표지판은 코드가 만든 임시 그림(도트 세션 작업 대기), 대화창·HUD는 임시 배치(UI 세션 설계 대기).

## v0.4.4 (2026-11-24) — 필드 UI를 설계대로 (UI_SPEC 11-1·11-3·11-4)
- `FieldDialogue` 다시 씀(11-1): 초상 있는 높은 상자 / 초상 없는 낮은 상자, 이름표(`ui_nameplate` riet·npc), 25ms/자 + 문장부호 쉼. NPC 초상(`portrait_<id>`)이 없으면 낮은 상자.
- `FieldHud`(11-3·11-4): HUD 한 덩어리(작은 초상 마스크, HP, 은화, 빈 패), 오른쪽 위 의뢰 줄, 알림 배너 큐(`BannerKind` 7종), 의뢰서(양피지 `ui_paper` + 접수 도장 `ui_stamp`). `IsoField`의 임시 HUD·토스트·선택 팝업 제거.
- `GameAssets.BorderFor`: `ui_dialog` 6, `ui_paper` 6, `ui_nameplate` 4.
- 도트 세션의 마을 그림 일부(흙길·돌바닥·표지판·게시판·우물·상자·문)가 들어와 자동 반영됨. 건물은 아직 돌 블록.
- 확인(캡처 `Docs/shots/ch1_v044_*.png`): 리에트 초상 대화, NPC 낮은 상자, 의뢰서, 도장 뒤 HUD 의뢰 줄, 지역 배너. UI 세션에 검수 요청(작은 초상 자르는 자리가 v3 초상과 안 맞음).
- 미구현: 대화 선택지 패널, 상자 열림 움직임, 대상 위 표시 아이콘, 덱 인벤토리(11-2), 타이틀·일시정지(11-5·11-6).

## v0.4.5 (2026-11-24) — 덱 인벤토리 화면 (UI_SPEC 11-2)
- `Field/DeckInventory.cs`: 필드에서 Tab. 보유 카드(종류마다 한 칸 + "덱 k / n", 거르기 탭 5개), 덱 목록(종류색 막대·×n·[−], 종류별 장수), 상세(긴 설명·자리 보너스·**한 줄 설명**), [덱에 넣기]/[덱에서 빼기], 10장 미만으로 닫으면 경고창([계속 고치기]/[처음대로]). 닫으면 자동 저장.
- 모델: `RemoveFromDeck(id, enforceMin)`(편집 중에는 최소 장수 아래로도 뺄 수 있고 닫을 때 검사), `CardText.Entry.Flavor`(03_text_guide 3절 문구 8장).
- 캡처 인자 `-cdDeck`, `-cdDeckPick id`, `-cdDeckRemove n`. 확인: `Docs/shots/ch1_v045_deck.png`, `ch1_v045_deck_warn.png`. EditMode 23/23.
- 도트 세션의 새 카드 일러스트(동작하는 리에트, 채색형)가 들어와 카드에 자동 반영됨.
- 미구현(다음): 타이틀·설정(11-5), 일시정지(11-6), 필드 배경음 연결(`bgm_village`·`bgm_forest_field` 파일은 들어와 있음), 카드 짧은/긴 이름 필드(UI_SPEC v1.8 5-3), 대화 선택지, 대상 위 아이콘, 1장 통 검증.

## v0.4.6 (2026-11-25) — 하루 마감 빌드
- UI 검수 #8 반영: 다음 표시 PlaceSprite(K1), 작은 초상 (60,46)·고정 프레임·스텐실 마스크(K3·K4), 대화·모달 중 조작 안내 숨김(K5).
- 도트 세션: 카드 일러스트 8장(동작하는 리에트, 채색형), 모른힐 바닥·소품, 숲 추가 타일·소품(모닥불 포함), NPC 필드 그림 3명, NPC 초상 2명(모아·도윈) → 초상이 생긴 NPC는 대화창이 자동으로 높은 상자가 됨.
- 사운드 세션: `bgm_village`, `bgm_forest_field`, 필드 효과음 18개(일부는 `SfxOr`로 이미 재생됨).
- 확인: EditMode 23/23, 빌드(Unity-MCP `WireAndBuild`), 캡처 `Docs/shots/ch1_v046_*.png`(모른힐·모아 초상 대화·숲) + 전투 화면.
- **다음에 이어서 할 것**(CH1_PLAN): ① 필드 배경음 연결(마을·숲·전투 전환 페이드, SOUND_LOG 제안) ② 타이틀·설정(11-5)·일시정지(11-6) ③ UI 검수 #9(쉼표 든 줄 1px — TMP Midline 원인, 덱 화면 HUD 비침·경고창 딤) ④ 건물 그림(`iso_guild`·`iso_house_*`)을 지도에 놓기(지금은 돌 블록), 숲 추가 소품 배치 ⑤ 카드 짧은/긴 이름 필드(UI_SPEC v1.8) ⑥ 1장 통으로 한 판 검증(3마리 → 빈 패 독백 → 보고 → 헬다 끝 장면), 헬다 등장 연출·장 끝 카드 ⑦ 적 버릇(이끼 고블린: 직전에 맞은 칸) ⑧ 대화 선택지·대상 위 아이콘.

## 실행·빌드
- 플레이: `Builds\Win64\Cardian.exe` (1920×1080 창, D3D11 고정 — 이 PC에서 D3D12는 장치 제거 크래시).
- 배치: `Unity.exe -batchmode -quit -projectPath . -executeMethod Cardian.EditorTools.ProjectSetup.BuildBatch` (연결 + 빌드)
- 아트·사운드만 다시 연결: `...ProjectSetup.WireBatch` / 처음 셋업: `...ProjectSetup.RunBatch`
- 테스트: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/tests.xml`
- 캡처(서브 모니터·음소거): GameDevKit `unity/helpers/shots.ps1`, RegKey `HKCU\Software\Cardian\Cardian`,
  ArgTemplate `-monitor 2 -screen-fullscreen 0 -popupwindow -screen-width 1920 -screen-height 1080 -cdMute -cdShot "{shot}" {extra}`.

## 디버그 플래그(-cd)
`-cdAuto`(자동 배치·개시·경합) `-cdTarget 1|2|3` `-cdSeed n` `-cdEnemyHp n` `-cdHeroHp n` `-cdPlace a,b,c` `-cdCommitDelay s` `-cdClashFail`
`-cdShot file -cdShotAt Plan|ParryClash|Counter|Victory|Defeat -cdShotAfter s` `-cdSeq folder -cdSeqCount n -cdSeqInterval s` `-cdMute`
- 게임 안: F1 = 적이 노린 칸 표시(디버그).

## 남은 것
- 도트 세션 아트(주인공 외형 사용자 확인 대기) → 오면 `WireBatch` + 빌드 + 캡처.
- UI 세션 검수 목록(`Docs/UI_LOG.md`) 반영, 버튼 pressed 글자 y+2.
- 맞은 캐릭터 흰색 번쩍(FX_LOG 0절)은 셰이더가 필요해 지금은 붉은 틴트로 대신.
- Unity-MCP(AI Game Developer) 패키지는 다운로드라 사용자 허락 후 추가.
