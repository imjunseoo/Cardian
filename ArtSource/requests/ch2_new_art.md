# 2장 새 그림 요청 (도트 세션 → 도트 초기 제작 세션, 2026-11-26)

메인 결정(2026-11-26): 새 그림을 처음 만들거나 통째로 다시 만드는 일은 "Cardian 도트 초기 제작" 세션이 맡고, 기존 도트 세션(이 문서를 쓴 쪽)이 받아서 손질·verify·ART_LOG 기록·메인 보고를 함. **다 그린 것은 묶음마다 도트 세션에 알려 주세요**(파일 경로 + 확인 그림). 손질이 필요하면 도트 세션이 고침.

근거: `Docs/STORY/06_ch2_script.md`(2장 대본 v0.1: 2절 지역, 5절 싸움, 13절 적·가구), `Docs/STORY/00_bible.md` 4절(인물 생김새), `Docs/UI_SPEC.md` 13-5(보스 크기 한도), `Docs/ART_LOG.md`(지금까지의 규격·방식).

---

## 0. 꼭 지킬 것 (규칙)
- **PixelLab 등 추가 비용은 사용자 허락 없이 쓰지 않기**(이번 달 남은 크레딧 19.65, 12-20에 다시 참). 꼭 필요하면 쓰지 말고 "무엇에 몇 회"를 메인에 먼저.
- git 커밋 금지, Unity 에디터 실행 금지, `.meta` 만들거나 고치지 않기, aseprite-live의 `export_unity_*` 쓰지 않기.
- 미리보기·창은 보조 모니터(DISPLAY2, x=2560 y=757)에만, 소리 끔, 자동 재생 없음.
- 쓰는 곳: `Assets/Art/**`(FX·UI 폴더 제외), `ArtSource/**`(fx·ui 제외). `Assets/Resources/Maps/*`, `Tools/build_maps.py`는 메인 것(읽기만).
- 팔레트 40색 고정(`ArtSource/palette/cardian.gpl`, 키는 `ArtSource/tools/px.py` 맨 위). 반투명 없음. 외곽선은 보통 `0`(잉크).
- 만든 파일은 `python ArtSource/tools/verify.py`가 통과해야 함(크기·태그·프레임·팔레트·1px 틈·**필드 대기 = 한 장 + 1px 숨쉬기**). 새 파일은 `verify.py`의 SPEC에 한 줄 추가(도트 세션이 해도 됨).

## 1. 공통 규격 (기존 그림과 같게)
| 종류 | 캔버스 | 기준점 | 태그 | 참고 파일 |
|---|---|---|---|---|
| 전투 적 | **64×48**, 레이어 `body` | 발 = 캔버스 아래 가운데, **왼쪽을 봄** | `idle` 6×130, `walk_in` 6×100, `ready` 4×90, `stance` 4×150, `attack` 8×70(타격 5번째), `clash` 4×80, `clash_push` 3×50, `stagger` 4×80, `hurt` 4×70, `death` 8×90 | `Assets/Art/Enemies/moss_goblin.aseprite`, `ArtSource/src/enemies/moss_goblin.py` |
| 전투 적 키 한도 | 보통 적 **바닥 위 53px**, 보스 **64px**, 보스 반폭 **30 이하**(UI_SPEC 13-5) | | | |
| 필드 적·NPC | **32×32**, 레이어 `body` | 발 = 아래 가운데(맨 아래 줄 31, 가운데 x 15.5) | NPC: `idle_se` `idle_ne` `idle_s` `idle_e` `idle_n` 각 4×150 / 필드 적: `idle` 4×150(왼쪽 아래를 봄) `walk_in` 6×100 `idle_s` `idle_e` `idle_n` 4×150 | `npc_moa`, `moss_goblin_field`, `ArtSource/src/field/npc_field.py`·`field_chars.py` |
| 필드 대기 | **한 장 + 숨쉬기**: 2·3번째 프레임에 가슴 위만 1px 위로(`field_chars.breathe()`). 프레임마다 다시 그린 대기는 verify가 실패시킴(자글거림, 사용자 지적) | | | |
| 초상 | **112×112**, 투명 바탕, 가슴 위 상반신, **얼굴은 오른쪽을 봄** | | `neutral` 2프레임(3000 / 120ms 깜빡임) | `portrait_moa`·`portrait_dowin`, `ArtSource/src/portraits/portrait_npc.py` |
| 바닥 타일 | **32×32 iso 블록**(윗면 마름모 16 + 옆면 16), 레이어 `tile`, 모양은 verify의 블록 마스크 그대로 | 그림 중심 = 마름모 중심 8px 아래 | 1프레임 | `iso_grass`, `iso_floor_stone`, `ArtSource/src/field/iso_tiles.py` |
| 서 있는 소품(1칸) | 아무 크기, 레이어 `prop` | **아래 가운데 = 발**(코드가 칸 중심 3px 아래에 맞춤) | 1프레임(움직이면 첫 태그 반복, 예: 모닥불 `burn` 4×120) | `iso_crate`, `iso_campfire`, `ArtSource/src/field/village.py`·`forest.py` |
| 건물(여러 칸) | 아무 크기, 레이어 `prop` | **아래 가운데 = 차지한 칸 묶음의 앞(가장 아래) 꼭짓점** | 1프레임 | `iso_house_a`(2×2), `iso_guild`(3×2) |
| 집 가구 | 레이어 `prop` | 건물과 같은 규칙(앞 꼭짓점) | 1프레임, 돌린 그림 `_b`(gx↔gy, 다시 그려 빛은 왼쪽 위 그대로) | `ArtSource/src/field/home.py`의 `Iso` 상자 그리기 — 그대로 쓰면 규격이 맞음 |
| 빛 | 왼쪽 위. iso 블록은 왼쪽 옆면(+gy를 봄) 밝게, 오른쪽 옆면(+gx) 한 단 어둡게 | | | |

---

## 2. 요청 목록 (급한 순서)

### A. 적 (2장 싸움에 다 나옴 — 가장 급함)
1. **덩굴 투석 고블린** — 전투 `Enemies/vine_slinger.aseprite`(64×48, 위 태그 전부) + 필드 `Enemies/vine_slinger_field.aseprite`(32×32).
   - 대본: "덩굴 감은 돌을 던진다. 눈에 알아보는 빛이 없다."(`enemy_sling_goblin`). 멀리서 던지는 적, 경합 불가(막기만) ⚑.
   - 생김새: 이끼 고블린과 같은 종족·체격(키 25~28px)이지만 곤봉 대신 **덩굴로 감은 투석끈**, 허리에 돌 주머니, 덩굴이 팔·어깨에 감김, 눈은 빛 없이 흐림(이끼 고블린의 시안 고글/눈빛과 구별).
   - `attack` = **던지기**: 끈을 돌리다(2~3프레임) 앞으로 휘둘러 놓음(타격 5번째 = 손을 떠나는 순간). **돌은 그리지 않음**(돌 그림·날아가는 것은 FX 세션). `clash`·`clash_push`는 막는 자세로(경합 불가지만 태그는 있어야 함 — 이끼 고블린 것과 같은 길이).
2. **녹슨 이빨(보스)** — 전투 `Enemies/rust_fang.aseprite`. 캔버스 **64×64**(키 64 한도 때문에 48로는 부족), 발 = 아래 가운데, 왼쪽을 봄. 섰을 때 키 55~62px, **반폭 30 이하**(공격 프레임 포함).
   - 태그: 이끼 고블린과 같은 10개 + **`attack_big`**(보스 전용 큰 공격, 10×70 정도) + (FX 세션 추가 요청 2026-11-26) **`wind`**(루프 4×90, 턱 톱니를 감아 올리는 모습) · **`jammed`**(루프 4×120, 톱니가 걸려 멈춘 모습) · **`call`**(6×90, 졸개를 부르는 외침).
   - 넘길 때 적어 줄 것(FX 세션이 이펙트 자리를 잡음): **태그마다 턱(톱니) 중심 좌표**(프레임별, 64×64 캔버스 기준), **`attack_big` 타격 프레임 번호와 맞는 점 좌표**. 도트 세션이 ART_LOG에 옮겨 적음.
   - 대본: "턱 대신 톱니가 돈다. 숲 고블린의 우두머리였다." 버릇 1→2→3칸 차례로 노림.
   - 생김새: 이끼 고블린 덩치(`moss_goblin_big`)보다 한 단계 큰 우두머리. **아래턱이 녹슨 톱니바퀴**(돌아가는 느낌 — `idle`에서 톱니가 한 칸씩 돌면 좋음), 녹·이끼가 뒤덮인 갑옷 조각, 큰 무기(톱니 달린 몽둥이나 도끼). 색은 녹(`i` `j` `g`)과 이끼(`o`~`r`, `y` `z`).
   - (있으면) 필드 `Enemies/rust_fang_field.aseprite` 32×32(회랑 안에 서 있는 모습, `idle` 4×150만).
3. **톱니쥐** — 전투 `Enemies/gear_rat.aseprite`(64×48, 같은 태그) + 필드 `gear_rat_field`(32×32). 작고 빠른 적, 귀에 작은 톱니가 박힌 쥐. 전투 키 12~16px(작게), 한 판에 셋이 나옴.
4. (서 있는 놈 `stander`는 **도트 세션이 이끼 고블린을 고쳐서** 만듦 — 안 그려도 됨.)

### B. 인물
5. **미렐** — 필드 `Characters/npc_mirel.aseprite` + 초상 `Portraits/portrait_mirel.aseprite`.
   - 00_bible: 21세 견습 각인사. **붉은 갈색 땋은 머리, 잉크 묻은 손, 둥근 안경, 등에 휴대용 각인대.** 처음엔 회랑 기둥 위(보스전 전 장면), 뒤엔 여관 구석.
   - 초상 표정: `neutral` 필수. 있으면 `smile`·`surprised`(1프레임씩) — 대본 11-1에 놀라는 장면이 있음.
6. **구룩** — 필드 `Characters/npc_guruk.aseprite` + 초상 `Portraits/portrait_guruk.aseprite`. 고블린 행상: **등짐에 톱니·나사·말린 버섯**. 이끼 고블린과 같은 종족이지만 덧쓰이지 않아 눈에 빛이 있고, 옷을 입었음(앞치마·조끼 등). 광장에 노점처럼 섬.
7. **나무꾼** — 필드 `Characters/npc_woodcutter.aseprite`(+ 있으면 초상, 11-2 큰 장면에서 말함). 토르벤의 친구, 중년 남자, 도끼 없는 벌목꾼 차림(도끼는 흔적 1의 그루터기에 꽂혀 있음). 이름을 잃은 사람 — 멍한 얼굴.
8. (곁가지 ②) **양치기 할멈** `npc_shepherd`(필드 + 있으면 초상), **양 솜털이** `npc_sheep`(필드, 털에 이끼 몇 올) — 대본 12-2.

### C. 지형·소품 (iso)
9. **옛 회랑**(`old_colonnade`): 무너진 돌바닥 타일 `iso_colonnade_floor` `_b`(+ 금 간 변형 `_broken`), 각인 문양 기둥 `iso_col_pillar`(서 있는 소품, 문양은 시안 `B` 몇 px) · 부러진 기둥 `iso_col_pillar_broken`, 아치 `iso_col_arch`(gx로 2칸 걸침, 건물 규칙) + `_b`(gy로), 돌무더기 `iso_rubble`. 미렐이 올라가 있는 기둥도 같은 기둥 그림.
10. **벌목지 오두막**(`woodcutter_hut`): 건물 `iso_woodcutter_hut`(2×2, 통나무 오두막, 문은 +gx 쪽 — 반전 `_b`면 +gy), 장작더미 `iso_woodpile`, 도끼 박힌 그루터기 `iso_stump_axe`(흔적 1, 기존 `iso_stump` 재질과 맞게).
11. **흔적 2**: 징검돌 타일 `iso_stepping_stone`(물 위 돌 — 물 타일 `iso_water` 위에 얹는 소품이면 더 쉬움) + 징검돌에 걸린 모자 `iso_trace_hat`(작은 소품).
12. **빈 고블린 마을**(곁가지): 고블린 오두막 `iso_goblin_hut`(1×1 또는 2×2, 나뭇가지·가죽·톱니 장식). (마른 우물 `iso_well_dry`는 도트 세션이 기존 우물을 고쳐 만듦.)

### D. 집 가구 (곁가지 보상·구룩 가게 — 대본 13-3)
13. `home_wool_rug`(양털 깔개, 1×1 또는 2×2 납작, 크림 털에 이끼 한 올), `home_mill_model`(물레 모형, 1×1), `home_gear_chime`(톱니 풍경, 1×1, 매달린 톱니), `home_mushroom_pot`(버섯 화분, 1×1), `home_plate_frame`(깨진 각인판 조각 액자, 1×1 — 벽에 기대 세운 것). `home.py`의 `Iso` 로 그리면 규격·빛이 기존 가구와 같아짐. 돌릴 필요 있는 것만 `_b`.

### E. (있으면) 전투 배경
14. `Environment/colonnade_bg.aseprite`(240×140, 레이어 `sky` `far` `mid` `ground` `front` — `forest_bg`와 같은 구성, 땅선 y 116): 무너진 아치 줄 + 각인 기둥, 보스전에 씀. `cellar_bg`(여관 지하실, 술통·돌벽)도 있으면.

---

### F. 기존 그림에 태그 더하기 (FX 세션 요청)
15. 리에트 전투 `deflect`(5×60, 투석 돌 튕겨내기, 3번째 = 맞는 순간) · `deflect_2`(7×60, 돌 2개 연속, 3·5번째 = 맞는 프레임): **`heroine.aseprite`를 직접 고치지 말고** `ArtSource/incoming/heroine/<태그>/f1.png…` + `ms.txt`(내용 `60`)로. 64×48, 발 (32,47), 오른쪽을 봄. 3번째 프레임 칼끝 좌표를 함께 알려 주기.

## 3. 넘겨줄 때
- 묶음(A / B / C / D / E)마다: 만든 파일 경로, 확인 그림(`ArtSource/previews/...`), 다른 규격으로 한 것이 있으면 그 이유. → 도트 세션(`local_e40f6456-ec23-4a33-97ba-b1e8cea9b775`)에 메시지.
- 도트 세션이 verify·ART_LOG·메인 보고를 함.
