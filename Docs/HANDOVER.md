# Cardian — 이어받기 메모 (메인 세션, 2026-11-25 작성)

> 사용자: "그만, 여기까지 하고 남은작업 정리해둬, 세션초기화돼면 다시시작할거야"
> 새로 시작한 메인 세션은 이 문서부터 읽고, 자세한 것은 `Docs/DEV_LOG.md` 끝(v0.6.0~v0.6.3)과 `Docs/CH1_PLAN.md` 5절을 본다.

## 0-7. 탑 2부 · 공개 저장소 (2026-12-01) — v0.16.0
- **지금 게임 구조**: 탑 로그라이크(Docs/GDD_TOWER.md). 1부 1~10층 + 1장(대본 08), **2부 11~20층 + 2장 「붉은 나무 아래」(대본 09 v0.2)**. 규칙 `Model/Tower.cs`·`TowerStory.cs`(1장)·`TowerStory2.cs`(2부), 연출 `IsoField.Tower/Story/Story2.cs`. 2부 결정은 09 ⚑ 표(1A 2A 3B 4A 5A 6A 7A).
- **GitHub 공개 저장소** https://github.com/imjunseoo/Cardian (origin, main). 재배포·AI 학습 금지 에셋은 이력에서 지우고 `.gitignore` 끝에 넣음 — 새 외부 에셋은 라이선스 먼저 보기. 커밋·push는 사용자가 시킬 때만.
- **방향(12-02 사용자)**: 한 판 최대 20층이 게임의 전부. 이야기는 2장 끝에서 열린 결말로 멈춤(3장·21층 이후 없음, 새 에셋 못 만듦). 다음은 핵심 루프 다듬기(수치 · 조작감 · UI · 연출) + 사용자 플레이 의견.

## 나중에 할 일 (사용자 지시로 미뤄 둔 것)
- **2장 그림을 PixelLab으로 다시 다듬기** — 사용자(2026-11-26): "지금은 픽셀랩 토큰이 모자라서, 디테일작업을 안하고 너가 준 시안대로 쓸건데, 나중에 Pixellab 토큰들어오면 pixellab으로 전부 다시 다 다듬을 거니까". 크레딧 충전(12월 20일) 뒤, **사용 횟수는 그때 사용자 허락을 다시 받고**, 도트 초기 제작 세션(`local_022d37cd-edd3-4f48-841c-fc5f71618652`)이 한다. 그때까지 시안 그대로 쓰고 디테일 손질은 하지 않음.
  - 대상(목록·자리는 공유 노트 `dot_first_ch2.md`, 스크립트 `ArtSource/src/ch2/`): 적 `vine_slinger`(+field)·`rust_fang`(태그 14)·`gear_rat`(+field) / 인물 `npc_mirel`·`npc_guruk`·`npc_woodcutter`·`npc_shepherd`·`npc_sheep`, 초상 `portrait_mirel`(모아 초상 바탕이라 닮음 → 따로 생긴 얼굴로)·`portrait_guruk` / 지형·소품 `iso_colonnade_floor` 3종·`iso_col_pillar`(+broken)·`iso_col_arch`(+_b)·`iso_rubble`·`iso_woodcutter_hut`(+_b)·`iso_woodpile`·`iso_stump_axe`·`iso_stepping_stone`·`iso_trace_hat`·`iso_goblin_hut` / 가구 `home_wool_rug`·`home_mill_model`·`home_gear_chime`·`home_mushroom_pot`·`home_plate_frame`(+_b) / 전투 배경 `colonnade_bg`·`cellar_bg` / FX `fx_deflect`·`fx_boss_wind`·`fx_boss_chomp`·`fx_boss_jam`, 리에트 `deflect`·`deflect_2`.
  - 그때 같이 정할 것: 아직 없는 `rust_fang_field`, 미렐 smile·surprised 표정, 나무꾼·양치기 할멈 초상도 만들지.
  - **주의**: 파일 이름·캔버스·태그·프레임 수·타격 프레임·발 위치는 그대로(코드와 FX 타이밍 표가 거기 맞춰져 있음, 좌표는 ART_LOG·FX_LOG).

## 0-5. 2장 전투 (2026-11-27) — 테스트 69/69, 빌드 확인
- 모델: `EnemyHabit` FirstSlot·IdleFirst·Boss, `EnemyDef.Ranged/ClashKeys`, 2장 적 4종·싸움 7개(Stats.cs `Encounters`), `FoeMove`(Attack/Idle/Wind/Bite/Howl/Jammed/Arrive), 먼저 던짐(`NextAttacker`), 돌 묶음 `EnemyAttackResult.Stones` + `Clash.Stones`(돌마다 3키·2초, 틀린 돌만 실패 `GroupOk`), 반사 `DamageFoe`, 보스 1→2→3→감기→물기(×2), 물기 경합 성공 = 다음 턴 멈춤, 체력 반 울음 = 투석 2(최대 3마리, 그 턴 행동 대신·순서 안 셈), 사슬 찌르기 투석 +2. 테스트 `Ch2BattleTests.cs`.
- 화면: `WorldTime.Scale`(월드만 슬로우), BattleDirector `RangedTurn`(포물선 돌·u0.6 슬로우 0.05·띠·튕김·되돌아감·반사 숫자), `FoeArrivals`(울음·졸개 등장), `FoeStillMoves`(감기·걸림), 보스 근접 거리·이펙트, 경합 불꽃 공식(N키), BattleUi 무리 경합 패널(틈 8·높이 102·던진 적 표식·"튕겨냄 m/n"), 슬로우 띠 `SlowBands`, 꼬리표 늘 노림/다음 노림/큰 공격, 버릇 글 id. 캡처 `Docs/shots/ch2_battle/`.
- **진행 모델 `Model/Ch2.cs`(테스트 74/74, `Ch2FlowTests.cs`)**: 단계 Office→Afternoon(구룩)→Sleep(집 침대)→Board(게시판→모아 수락)→Search(흔적 둘, 순서 자유)→Colonnade(보스)→Hut(나무꾼)→Report→After. `StartChapter`(룬 각인 지급·본 의뢰 걸기), `Sleep`(2일째·HP 가득), `Accept/FindTrace/BeatBoss(큰 빈 패)/FindWoodcutter/Report`, 곁가지 5개(게시판 4 + 구룩) `TakeSide/MeetSide/WipeMill/SideReward`(06 4절 보상), `GoalLine/SideLines/MainWaypoint/SideWaypoint`, `TalkTo`(모아·헬다·구룩·도윈·토르벤·미나·보로·할멈·미렐·나무꾼). **필드(IsoField)와 아직 안 이음** — 새 지도가 있어야 함.
- **지도·필드 연결 끝(빌드 11-27)**: `Tools/build_maps.py`에 2장 지도 8장(방 = edge indoor + floor·wall·roomW·roomH, 회랑 바닥 지형 'o'), 물건 `when` 조건(ch1·ch2·bridge·colonnade·hut·side:…·flag:…, IsoField.When이 불러올 때 거름). 1장 지도도 손봄(밖의 모아·게시판 = ch1만, 길드 문 → 홀(ch2), 돌다리 끝 → forest_north(bridge), 방앗간 각인판 3·지하실 문·양 찾기 자리). IsoField: 집 말고 방(_home/_indoor 나눔), `TalkNpc2`·`UseTrace`·`UseBoard2`(1일째 조사 / 의뢰서 → 모아 수락 / 다시 보면 곁가지 4장 맡음)·침대 `Ch2.Sleep`·`OfficeScene`(1장 끝 카드 → 지부장실 → 룬 각인)·길 안내 `Ch2Waypoint`, HUD 2장 목표 줄, GameRoot `Ch2Win`(흔적·회랑 빈 패, 보스 큰 빈 패, 곁가지 싸움). 캡처 인자 `-cdCh2 afternoon|sleep|board|search|colonnade|hut|report`. 캡처 `Docs/shots/ch2_maps/`·`ch2_flow/`. Ch1Run 통과(끝나면 guild_office로).
- 아직: 1장 길드 장면을 홀 안으로 옮기기(지금 1장은 밖 그대로) · 2장 처음부터 끝까지 자동 플레이 검증(Ch2Run) · 싸움별 전투 배경(회랑·지하실) · 2장 문구 id 일부 데이터에 없음(스토리 세션에 요청함: ch2_goal_board 등, 기본 문구로 대신 표시) · 지부장실 장면 화면 확인 안 함.
- (옛 줄) 다음: 새 지도(guild_hall·guild_office·forest_north·old_colonnade·woodcutter_hut·vine_hollow·goblin_village·inn_cellar) → IsoField에 Ch2 연결(1장 끝 → 지부장실 → StartChapter, 침대 → Sleep, 게시판 여러 장, 흔적 kind "trace", 문 잠금).
- 아직: 싸움마다 배경(회랑 `colonnade_bg`)·등장 배너 문구, 서 있는 놈 "가만히", 보스 소멸 연출 둘, 첫 만남 적 소개 상자, 룬 각인 `fx_rune`, 사운드 이름(sfx_sling_throw 등 없으면 대체음).

## 0-4. 2장 구현 시작 (2026-11-26 저녁)
- 헬다 대사(사용자 직접 수정 → 스토리 반영) ch1·ch2 json 재생성, v0.7.2 재빌드. 검수 #16 캡처 `Docs/shots/r16/` → UI 세션.
- 결정: 전투 소모품 = 카드 칸 안 씀·한 턴 하나 / 무기·코트 못 비움 / 같은 장신구 둘 못 낌 / 최대 HP 바뀌면 지금 HP 따라감(최소 1) / 다음 싸움 효과 = 다른 종류 같이, 같은 종류 하나. 수치 `Docs/ITEM_STATS_DRAFT.md`, 화면 UI_SPEC 16절 v2.9.1.
- **모델 끝(테스트 58/58)**: `Model/Items.cs`(소모품 7·장비 9·HeroGear), GameState 가방·대기·장비·저장(MaxHp는 이제 속성), BattleModel `ApplyGear`·`Whet`·`UseItem`/`ItemBlock`(한 턴 하나), 코트 감소·장비 공격·막기·사슬 고리·경합 시간(최소 2.4)·은화 +20%. GameRoot 필드 전투 시작에 `State.StartBattle(Model)`. 테스트 `Tests/EditMode/ItemTests.cs`.
- **화면 끝(빌드 11-26 저녁)**: 탭 셋(DeckInventory = 틀·덱 탭, Field/GearTabs.cs = 가방·장비 탭, MenuKit), 전투 [가방](UI/BattleBag.cs, 덩굴 돌 지목, BattleDirector.UseBagItem), 일시정지 4줄 "가방·덱", I·C 키, 조작 안내. ItemsPanel.cs는 안 씀(지워도 됨). 캡처 Docs/shots/tabs/. 캡처 인자 -cdGiveItems, -cdEquip a,b, -cdMenu bag|equip.
- 아직: 클릭으로 쓰기·끼기·던지기를 직접 돌려 본 확인 없음 / 얻는 곳(가게·곁가지 보상) 연결 / 검수 #16 T1~T4(UI 세션 보고) / 스토리 문구 menu_bag_deck.
- 무료 에셋 후보 Docs/ASSET_CANDIDATES.md (아이소 유지 — 탑다운은 안 찾음, 사용자 11-26). 받기는 매번 허락.

## 0-3. 다시 시작 (2026-11-26) — v0.7.2
- 0-2의 1~5번(확정 문구, 검수 #14, 14절, 소지품 그림)은 **v0.7.2로 끝남**(DEV_LOG v0.7.2). 남은 것: 0-2의 6번(13·15·16절 화면, FX 연결, 2장).
- 새 세션 "Cardian 도트 초기 제작"(`local_022d37cd-edd3-4f48-841c-fc5f71618652`, Fable·high): 새 그림 첫 생성·통째 재생성만. 수정은 도트·FX 세션(메모리 `art-first-gen-session`).
- 2장 결정은 아래 0-2 "2장 결정" 줄 + 그 뒤 확정: 장비 칸 = 무기·코트·장신구×2(사슬 없음, 겉모습 그대로), 덱·가방·장비 = 탭 셋 한 화면(UI_SPEC 16절), 1장 길드 장면은 길드 홀 지도 안으로, 헬다 술병 복선 넣음, 녹슨 이빨 경합은 시간 그대로(+1초 없음), 돌 여럿은 틀린 돌만 맞고 계속.
- 2장 그림·이펙트(초기 제작 세션 35개, 리에트 `deflect`·`deflect_2`, 녹슨 이빨 `wind`·`jammed`·`call`, `fx_deflect`·`fx_boss_*`)는 도트·FX 세션이 등록함 — 코드 연결은 2장 구현 때.

## 0-2. 멈춘 자리 (2026-11-25 밤, 사용자: "작업 여기까지 정리하고 세션 초기화돼면 다시 진행합시다")
**지금 상태**: 코드 = 빌드 v0.7.1 그대로(빌드 뒤에 바꾼 코드 없음). 테스트 47/47, 1장 자동 진행 통과. 커밋 안 함(마지막 커밋 `8b084b3`).
**다시 시작하면 이 순서로** (모두 아직 손대지 않음 — 읽고 설계만 해 둠):
1. **확정 문구 넣기**: 스토리 세션이 `04_ch1_script.md`에 적음 → `python Tools/build_story_data.py` 실행.
   - `tut_b1_habit_1/2`(버릇 안내, "자기를 마지막으로 때린 칸" — 처음 보낸 글은 정본과 반대라 고쳐 받음), `tut_slot_again`("다시 노림"), `tut_slot_next`("다음 노림"), 버릇 설명 `tut_habit_moss`(한 id에 제목·본문 1·본문 2 — 04 대본 9절 표 아래. 2장 적은 06 대본 13-1의 `tut_habit_rusttooth`·`_sling`·`_rat`·`_stander`, 뒤 셋은 ⚑ 제안 기준), `menu_items_empty`.
   - `BattleUi`의 "다시 노림"은 지금 코드에 직접 적혀 있음 → `StoryDb.Text("tut_slot_again", …)`로. 소지품 빈 글도 `menu_items_empty`로.
2. **UI 검수 #14** (UI_LOG #14)
   - R1 소지품 [덱 Tab] 글 가로 1px: 원인 찾음 — `TextSnap`이 가운데 정렬 폭을 잴 때 첫 `GetPreferredValues`가 글자 정보가 만들어지기 전 값을 냄. 재기 전에 `_t.ForceMeshUpdate()`를 부르면 됨(에디터 측정: 64 → 63으로 줄고 글자 시작 16.0).
   - R2 마을·숲에서 조작 안내가 집 안 문구: `FieldHud.Refresh`가 `s.Map == "riet_home"`으로 판단 → 캡처 인자 `-cdFieldMap`은 진행 상태의 지도를 안 바꿔서 생긴 일. `FieldHud.Indoor`를 두고 `IsoField`가 `_indoor`로 넣어 주면 됨.
3. **UI_SPEC 14절(v2.4.1) 구현** — v0.7.1의 임시 모양을 규격으로. 새 그림은 이미 임포트됨(`ui_guide` 태그 target·edge_*, `ui_guide_dot` on/off, `ui_icons/hint`).
   - 준비: `IsoField.BuildUi`에서 `_view` 다음에 표시용 층 `_marks`(HUD 아래)를 만들고, 지도 px → UI 좌표 함수(`_cam.WorldToViewportPoint(_world.position + px/PPU)` × 960·540, y는 1−)를 둔다. 카메라는 `PlaceHero`에서 먼저 옮겨지므로 그 뒤에 계산하면 한 프레임 밀리지 않음.
   - 14-1 길 안내: 목표 화살표를 UI 그림 `ui_guide/target` (cx−8, headY−20, 400ms 0↔−2)로. 목표가 화면 밖이면 (480,270)→목표 선이 (16,100)~(944,508)과 만나는 곳에 `edge_*` 8방향 + 곳 이름(S `C`, 다른 지도면 "→ 지역 이름"). 바닥 점 = `ui_guide_dot`, 다음 칸부터 최대 12개, `on` 하나가 120ms마다 먼 쪽으로 + 끝에서 400ms 쉼, 목표 1칸 안이면 점 숨김, 대화·창 중에는 멈춤. G 켜고 끔은 배너 없이 `sfx_ui_click`, 저장은 세이브 깃발(`Ch1.GuideOff`) 대신 설정 파일(`GameSettings`에 `Guide` 칸 추가). HUD 따라가는 표시는 패널 x−16(지금 −18).
   - 14-2 상호작용 별: UI 그림 `ui_icons/hint` (cx−8, topY−16, 300ms 0↔−1). 길 안내 목표인 대상엔 별 대신 화살표. 한 번 읽은 조사 대상은 α0.4(조사할 때 깃발 `seen:<id>` 남기기 — `IsoField` 1495줄 근처). 문(출구)에도 별(이어진 출구 칸 묶음마다 하나).
   - 14-3 높낮이: **v2.4.1로 바뀜 — UI_SPEC 14-3과 ART_LOG를 먼저 읽을 것.** 윗면 밝게 덧칠(`IsoArt.TopTint`)은 끔, 코드로 그린 앞쪽 밝은 턱도 없앰, 뒤쪽 변은 도트 세션 덧그림 `iso_edge_back_l/_r`(풀: 숲 `c`, 모른힐 `k`·`c`) · `iso_edge_back_stone_l/_r`(돌: 숲 `#`) 32×20을 얹음, 높은 풀·마을 땅(숲 `c`, 모른힐 `k`·`c`)의 옆면을 `iso_cliff`(회색 바위) 대신 흙 절벽 타일로: 맨 위 블록 `iso_cliff_top`·`_b`, 아래 블록 `iso_cliff_face`·`_b`·`_c`(ART_LOG "마을 절벽" 절). `#`(돌 유적 단) = `iso_stone`, 반 단 = `stone_half`는 그대로. 벼랑 밑 그늘(낮은 땅 2px, `0` α0.35)은 유지. 덧그림은 높은 칸의 뒤쪽 이웃이 낮을 때만 그 칸 위에. 1단 차이(계단)는 선·그늘 없음. 고칠 곳: `IsoField.AddHeightEdges`, `IsoArt.TopEdge`, 타일 고르는 줄(450줄 근처).
   - 14-4 버릇 꼬리표(전투): 칸 틀 위 글 대신 `ui_panel_dark` 꼬리표 (sx+42−W/2, 400, W, 16) — `_slotBar` 기준으로는 y −20. 표식 (x+4+14i, 402), 글 S `m` + 그림자. W = 4 + 14·표식 수 + 2 + 글자 폭 + 6. 꼬리표나 빈 칸에 마우스를 올리면 인벤토리 상세 상자에 버릇 설명(표식 (12,233) + "○○의 버릇" (28,232,200,14) + 2줄 + `m` "→ 3번 칸(마무리)" (12,275)), 카드를 고른 동안엔 카드 설명이 먼저. 고칠 곳: `BattleUi.BuildSlots`·`UpdateSlotHints`·`UpdateDetail`, 안내 강조 `TipRect("habit")`도 꼬리표까지 넓히기.
4. **먼저 정리할 것**: 취소된 도트 세션 아이콘 `Assets/Art/Items/ui_items.aseprite`(+ `.meta`, 폴더째)가 UI 세션의 `Assets/Art/UI/ui_items.aseprite`와 이름이 겹침 → `AssetWiring`이 엉뚱한 쪽을 잡을 수 있음. 사용자에게 지워도 되는지 묻고 `Assets/Art/Items/` 폴더를 지운다.
   **임포트 설정**: `ui_items`가 한 장으로 합쳐져 임포트됨(26×28) → `AsepriteImportDefaults`의 레이어별 임포트 대상(`ui_icons`만 있음)에 `ui_items`를 더하면 `ItemsPanel`이 이미 찾는 `ui_items/<레이어>`가 생겨 소지품 칸 그림이 나옴(도트 세션에 낸 아이콘 요청은 취소함). `ui_board`는 Tiled, `ui_boss_bar`는 9-slice 2(`GameAssets.BorderFor`) — 2장에서 쓸 때.
5. 빌드 → 캡처(길 안내 화면 안/밖, 별, 높낮이, 버릇 꼬리표와 마우스 올림, 소지품 그림, Q4·Q6: 세 마리 전투의 ▲ 표식과 경합 패널이 뜨는 순간) → UI 세션에 검수 #15 요청.
6. 그 뒤: UI_SPEC 13-2 선택지 · 13-4 게시판/수첩(J) · 13-5 보스전 · 13-6 새 카드 · 13-7 각인대 · 13-8 구룩 가게, FX_LOG 1-15~1-18, 그리고 2장(먼저 `06_ch2_script.md` 6절 ⚑ 항목을 사용자와 정함).
**2장 결정(사용자, 2026-11-26)**: ① 잠 → 다음 날 ② 회랑은 흔적 두 곳을 찾으면 열림, 흔적 찾기는 의뢰로 이어짐 ③ 원거리 공격(투석)도 패링 가능 — 패링하면 튕겨내기 모션, 입을 피해를 그 적에게 반사("경합 불가" 안은 버림) ④ 보스는 특별한 패턴 기믹이 필요 → 스토리 세션이 안 2~3개 준비 중, 사용자가 고름 ⑤ 카드 강화는 2장에서 뺌(나중에 강화 콘텐츠·재화를 따로) ⑥ 톱니쥐 추천대로 ⑧ 지부장실·길드 내부를 새 지도로 그림 ⑩ 앞으로 생길 시스템: 인벤토리·소모품·장비 장착/해제·강화에 따른 능력치 변화(설계 때 고려). 그 뒤 확정: ⑦ 바쿠 첫 턴엔 안 침 ⑨ 곁가지 보상 4절 표대로, 보스 녹슨 이빨 = A+B(톱니 감기 + 체력 반에 투석 2마리 부름), 투석 = 먼저 던짐·사슬 +2·늘 1칸, 튕겨내기 = WASD 경합(UI 제안 3키·2초) + 경합 중 슬로우모션, 튕겨내는 모션은 돌 개수에 따라 다름. 아직 답 없음: 4장 헬다 술병 장면(복선 28)을 넣을지. UI 15절(v2.5, 장 카드·날 카드·침대·2장 적 표시)은 받았고 15-3 투석 부분은 ③에 맞게 다시 고치는 중.
**사용자 답을 기다리는 것**: v0.7.1에서 고친 것들(이동 속도, 길 안내, 높낮이, 상호작용 표시, 배너, 버릇 예고, 6시·12시 방향 그림, NPC 대기)이 플레이에서 괜찮은지.
**도트 세션에 전달해 둔 것**: 2장 적 키 한도(보통 53px, 보스 64px), 보스전 적 자리(졸개 136·164, 보스 206).

## 0-1. v0.7.1 (2026-11-25 밤) — 사용자 플레이 의견 반영, 지금 빌드
- 빌드 = **v0.7.1**, 테스트 47/47. 내용은 DEV_LOG v0.7.1(이동 속도, 길 안내, 높낮이 선, 상호작용 표시, 남는 배너, 버릇 예고, 소지품·일시정지·설정, 헬다 장면, UI 검수 #13).
- **사용자 답을 기다리는 것**: 위 여섯 가지가 플레이에서 괜찮은지.
- **도트 세션 수정분은 v0.7.1에 들어감**: 리에트 6시 방향(`idle_s`·`walk_s`), 12시로 걷기(`walk_n`), NPC·필드 고블린 대기 떨림. 게임 화면에서 재서 떨림 없음 확인. 사용자가 다시 보고 답할 차례.
- 소지품 창의 물건 그림(아이콘)은 아직 없음 → 도트/UI 세션에 요청할 것.
- **받았지만 아직 안 넣은 것**: 도트(헬다 그림·초상, NPC 초상 3명, 마을 절벽·폭포) · 사운드(타이틀 곡, 메뉴 소리, 1장 끝, 2장) · FX(적마다 크기, 지목 이펙트, 필드 먼지, 2장 타이밍 — FX_LOG 1-15~1-18).
- **남은 UI 규격**: 13-2 대화 선택지, 13-3 설정 키보드 이동, 13-4 게시판 여러 의뢰, 13-5 보스. 길 안내·상호작용 표시·높낮이 선·"다시 노림"은 내가 임시로 만든 모양 → UI 세션에 규격 요청함.
- **2장**: `Docs/STORY/06_ch2_script.md` 6절의 ⚑ 결정 항목부터(하루 넘기기, 회랑 여는 조건, 투석 고블린 규칙, 보스 맞댐, 카드 강화, "오래 서 있는 놈").

## 0. 2026-11-25 작업 재개 뒤 바뀐 것 (v0.7.0)
- 사용자: "멈췄던 작업들 전부 다시 가동시키고 현재 pixellab 잔여 토큰 얼마남았는지 파악해서 보고해". PixelLab은 2000회 중 **19.65회** 남음(12-20에 다시 참) — 쓰기 전에 사용자 허락.
- 아래 3-1의 2·3번(UI 12-1·12-2 남은 부분, K2·M1, 의자 네 방향)과 3-2의 타이틀·설정·일시정지는 **끝남**(DEV_LOG v0.7.0). 빌드는 v0.7.0, 테스트 44/44.
- 하위 세션에 다시 맡긴 것: 스토리(헬다 장면 연출 순서, 메뉴 문구 `menu_*`, 2장 대본 `Docs/STORY/06_ch2_script.md`) · 도트(헬다, NPC 초상, 마을 절벽·폭포, 2장 적·인물·지형) · UI(13절: 소지품 화면, 대화 선택지, 설정 창 보완, 2장 화면) · 사운드(타이틀·메뉴, 1장 끝, 2장) · FX(여러 마리 전투 점검, 지목 표시, 2장 이펙트). 결과가 오면 넣고 빌드해서 확인.
- 아직 남은 내 일: 헬다 등장 연출, 소지품 화면, 대화 선택지, 창문 조사, 메뉴 문구를 대본 id로 바꾸기, 2장.

## 1. 지금 상태
- **빌드**: v0.6.3 = `Builds/Win64/Cardian.exe` (마지막 빌드에 아래 내용이 모두 들어 있음).
- **커밋**: 마지막 커밋은 `8b084b3`. 그 뒤 작업(필드 경계·안개·8방향·1장 채우기·집·가게·튜토리얼·UI 12절)은 **전부 커밋 전**. 커밋은 사용자가 요청할 때만.
- **검증**: EditMode 테스트 43/43. 1장 자동 진행(`-cdCh1Run`) 통과. 집 문 드나들기는 걸어서 확인. UI 세션 검수 #12까지 통과.
- **확인 못 한 것**: 사람이 직접 조작한 플레이 전체(사용자가 플레이 중에 멈춤), 소리(귀로 안 들어 봄), 꿈 장면의 목소리 줄 색, 고친 대기 모션이 움직일 때 자연스러운지.
- **옛 저장**: 숲 좌표가 바뀌어 안 맞음. 처음부터 보려면 게임 안에서 F9.

## 2. 사용자가 이번에 정한 것 (그대로 지킬 것)
- 1장 = 꿈(메인 스토리 떡밥) → 집에서 깨어남 → 길드 출근 → 고블린 사냥 + 전투 튜토리얼. **2장부터 자유도.**
- "게임의 전반적 전투 시스템은 언제든지 바뀔 수 있음" → 튜토리얼은 표(`Ch1.Tips`)와 글(`tut_*`)만 고치면 되게 유지.
- 집은 들어가서 꾸밀 수 있는 집. 숲 경계는 점묘 안개(걸을 수 있는 칸에는 안개 없음), 마을 경계는 지형.
- 리에트 필드 그림은 8방향 모두 따로 그린 그림(반전 금지).
- 플레이 의견: "주인공 도트 12시방향 바라보는 모습, 1시~3시방향을 바라보는 모습의 Idle모션이 어색함" → 도트 세션이 `idle_n`·`idle_ne`·`idle_e`를 다시 만들었고 v0.6.3에 들어감. **사용자가 다시 보고 괜찮은지 아직 답하지 않음.**

## 3. 남은 작업 (권하는 순서)
### 3-1. 바로 이어서 할 것
1. **사용자 플레이 의견 받기**: 대기 모션 재확인, 전투 난이도, 걷는 거리, 글, 화면. 의견이 오면 그것이 먼저.
2. **UI 규격 남은 부분** (`Docs/UI_SPEC.md` 12절, 그림은 이미 있음)
   - 12-1: 적이 노린 칸 위 표식(공격하는 적의 ◆●▲), 장착칸 정보 열·합계 옆 대상 표식, 마우스 올린 적 화살표(`ui_target/hover`), 쓰러질 때 200ms 알파, 작은 HP `fill_lag`.
   - 12-2: 가리키는 곳 테두리(`ui_focus`) + 바깥 어둡게, "직접 해 보기"(대상만 입력 받고 그 행동이 일어나면 다음). `Ch1.Tip`에 대상·종류 칸을 더해야 함.
   - K2·M1(UI_LOG 검수 #9·#10·#11): 쉼표·`p`처럼 기준선 아래로 내려가는 글자가 든 줄이 화면 1px 위로 올라감. Midline 대신 글꼴 기준(Top/Baseline) 정렬로. 대화창·의뢰서 본문·덱 상세·안내 상자 "클릭·Space"·꿈 첫 줄이 해당.
3. **의자 네 방향**: 도트 세션이 `home_chair_c`·`_d`를 그려 둠. 지금 돌리기는 `PlacedItem.flip`(두 방향)뿐 → 0~3 회전으로 넓혀야 씀(저장 형식·`Home.Place`·테스트 같이).
4. **아직 연결 안 한 글**: `home_look_window`(창은 벽 그림이라 누르는 자리가 없음), 소지품 설명 `item_dowin_bullet`·`item_blank_card`·`item_torben_box`·`item_dew_mushroom`(소지품 화면이 없음).

### 3-2. 1장 마무리에 남은 것 (이전부터)
- 타이틀·설정·일시정지 메뉴(UI_SPEC 11-5·11-6). 지금은 실행하면 바로 시작하고 새 게임은 F9.
- 헬다 등장 연출과 그림(1장 끝 장면).
- 대화 선택지(곁가지 의뢰는 지금 말을 걸면 자동으로 맡음).
- 카드 짧은 이름/긴 이름 칸.
- NPC·외톨이 고블린의 대기 방향 그림 쓰기(그림은 있음: `idle_e`·`idle_s`·`idle_n`).
- 전투 수치는 모두 임시(`Model/Stats.cs`). 모의 전투로는 싸움 3이 체력이 깎인 채 가면 위험해서 숲 모닥불(쉬는 곳)을 넣어 둠. 첫 싸움은 2턴이면 끝나 조금 짧음.

### 3-3. 그다음
- **2장 「빈 패」**: 돌다리 너머·옛 회랑·벌목지 오두막 지도, 덩굴 투석 고블린, 보스 녹슨 이빨(맞댐 5키), 룬 각인 카드, 미렐 합류, 구룩 행상. `Docs/STORY/02_game_storyline.md` A절. 자유도(사용자 방침).
- 미뤄 둔 것: 마을 절벽 전용 그림과 폭포, 「결 보기」(GDD 6-1), 비용 체계, 새 카드 얻기.

## 4. 일하는 방법 (잊기 쉬운 것)
- **Unity는 MCP로**(에디터가 열려 있어야 함). 스크립트를 고친 뒤: `AssetDatabase.Refresh()` → 다음 호출에서 `EditorApplication.isCompiling` / `EditorUtility.scriptCompilationFailed` 확인(`plugin_reconnected` 오류 = 도메인 리로드, 다시 시도). 컴파일 오류 내용은 `%LOCALAPPDATA%\Unity\Editor\Editor.log`의 `error CS`.
- 테스트 전에 `Cardian.EditorTools.ProjectSetup.QuietScenes()`. 빌드는 `ProjectSetup.WireAndBuild(false)`(timeout 280). 열린 에디터에서 `BuildBatch`·`SaveOpenScenes()` 금지.
- **빌드 전에 게임이 켜져 있는지 확인**(`Get-Process Cardian`). 켜져 있으면 실행 파일을 못 덮어쓰니 사용자에게 꺼 달라고 한다.
- 캡처: `C:\Users\imjun\GameDevKit\unity\helpers\shots.ps1` (보조 모니터 `-monitor 2`, `-cdMute`, **`-cdNoSave` 또는 `-cdSaveDir`로 사용자 저장을 건드리지 않게**). 인자 목록은 DEV_LOG v0.6.0·v0.6.2 끝.
  - `-cdFieldMap`으로 지도만 바꿔 찍으면 진행 상태의 지도는 그대로(집)라 HUD 안내 줄 등이 실제와 다르게 보일 수 있음.
- 지도는 `python Tools/build_maps.py`, 대본 → 게임 글은 `python Tools/build_story_data.py`(대본에 없는 id는 `Model/Provisional.cs`의 임시 글).
- 코드 패치는 스크래치패드의 파이썬 스크립트(정확히 한 번 나오는 글 바꾸기, CRLF 보존)로 했음. Bash에서 여러 줄 heredoc에 작은따옴표가 섞이면 깨질 때가 있어 스크립트는 Write로 파일에 쓴 뒤 실행.
- 편집기 진단(LSP)은 옛 코드를 볼 때가 많음 → Unity 컴파일 결과만 믿는다.

## 5. 하위 세션 (같은 폴더, 커밋·Unity 실행·.meta 금지, 추가 비용은 사용자 허락)
| 세션 | id | 지금 |
|---|---|---|
| 도트 | `local_e40f6456-ec23-4a33-97ba-b1e8cea9b775` | 집·가구·고블린 변형·노점 주인·대기 모션 수정 끝. 기록 `Docs/ART_LOG.md` |
| UI | `local_e50bc6e8-d492-4489-9b64-8b62a233051b` | UI_SPEC v2.2(12절), 검수 #12까지. 기록 `Docs/UI_LOG.md` |
| 스토리 | `local_a3628bba-ef34-4f37-bf4a-2480e14c9d65` | 대본 v0.2(8~13절), 남은 글 요청 없음 |
| 사운드 | `local_1e650ad9-16c2-477c-86ee-4f3fa9d849ba` | 집·꿈 배경음 2곡 + 효과음 13개 넣음(귀로 미확인). 기록 `Docs/SOUND_LOG.md` |
| FX | `local_4836356e-334b-44eb-8c51-401c89436719` | 이번에는 맡긴 것 없음 |
- 도트 세션이 서쪽 방향 그림 때 PixelLab 크레딧 5를 허락 없이 쓴 적이 있음(사용자에게 보고함). 이후 요청마다 "추가 비용은 허락 먼저"를 적고 있음.
- 새로 여는 세션은 `claude-opus-5-5`(사용자 지시).

## 6. 이번에 생긴 주요 코드 (찾아볼 곳)
- 전투 여러 마리: `Model/BattleModel.cs`(`Foes`·`Focus`·`Acting`·`SetFocus`·`NextAttacker`), `Model/Stats.cs`(`Enemies`·`Encounters`), `BattleDirector`(`_cur`), `WorldView.SetupFoes`, `BattleUi`(적 표식·안내 상자). 규칙은 `Docs/GDD.md` 4-1절.
- 1장 진행: `Model/Ch1.cs`(목격 지점 `SightOpen`, 안내 `Tips`, 곁가지 `sq_*`, 줍기 `TakePick`).
- 집·가게: `Model/Home.cs`(`Home`·`Furniture`·`Shops`), `Field/HomeDecor.cs`, `Field/ShopPanel.cs`(`HomeArt` 포함), `Field/IsoField.cs`(집 안 그리기·꾸미기·줍기·쉬는 곳·첫 장면), `Field/FieldHud.cs`(곁가지 줄·꿈 장면·배너 보류).
- 테스트: `Assets/Tests/EditMode/GroupBattleTests.cs`, `HomeTests.cs`.
