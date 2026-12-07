<div align="center">

<img src="Docs/readme/title.png" alt="Cardian 타이틀 화면" width="820">

# CARDIAN

**매일 아침, 탑으로 출근하는 용병의 이야기**

칸에 카드를 놓는 덱빌딩 전투 · 패링 경합 · 탑 로그라이크 · 도트 아이소메트릭 RPG

![Unity](https://img.shields.io/badge/Unity-6000.3.5f2-000000?logo=unity)
![URP 2D](https://img.shields.io/badge/URP-2D-4a90d9)
![C#](https://img.shields.io/badge/C%23-.NET-512BD4?logo=csharp)
![Aseprite](https://img.shields.io/badge/Aseprite-pixel%20art-7d929e)
![Python](https://img.shields.io/badge/Python-tools-3776AB?logo=python&logoColor=white)
![Claude Code](https://img.shields.io/badge/Claude%20Code-multi--agent-d97757)

</div>

---

## 어떤 게임인가요

작은 마을 **모른힐**의 용병 **리에트**는 매일 아침 길드에 출근 도장을 찍고, 마을 숲 어귀에 솟은 **탑**을 오릅니다.
층마다 갈림길을 골라 적과 싸우고, 사람을 만나고, 이상한 일을 겪습니다. 주운 물건은 가방에 빈틈없이 채워 들고 나와야 은화가 됩니다.
쓰러지면 허리춤의 귀환석이 마을로 데려다주지만, 가방에 든 것은 전부 잃습니다.

10층에서 고블린 우두머리를 쓰러뜨리자 나온 것은 아무것도 새겨지지 않은 카드 세 장, **빈 패**였습니다.
삼 년 전 탑 위로 사라진 스승 오르딘, 안개 너머의 붉은 나무, 벽화 속 **카르드이안**(패를 지키는 이)이라는 이름까지.
출근길은 조금씩 더 높고 깊은 곳으로 이어집니다.

<div align="center">
<img src="Docs/readme/battle.png" alt="전투 화면: 문지기 석상" width="49%">
<img src="Docs/readme/clash.png" alt="패링 경합: WASD 입력" width="49%">
</div>

## 핵심 재미

### ⚔️ 칸에 놓는 카드 전투
- 손패에서 카드 3장을 **선제 · 연계 · 마무리** 세 칸에 놓고 개시합니다. 같은 카드도 어느 칸에 두느냐에 따라 위력이 달라집니다.
- 적은 이번 턴에 노릴 칸을 숨긴 채 공격합니다. 적마다 **버릇**(맞은 칸을 다시 친다, 늘 첫 칸을 노린다, 첫 턴엔 기다린다 등)이 있어 읽어 낼 수 있습니다.
- 노린 칸에 패링 카드가 있으면 **WASD 실시간 경합**이 열립니다. 제한 시간 안에 키를 다 누르면 반격하고, 여유 있게 끝내면 **완벽 반격**이 됩니다.
- 카드는 **전사 · 마력 · 사슬** 세 갈래로 나뉘고, 노말부터 전설까지 등급이 있습니다.

### 🗼 탑 로그라이크
- 한 판 = 탑 한 번 오르기. 층마다 **적 · 만남 · 글 이벤트 · 보물상자** 칸이 판마다 다르게 섞인 갈래 길을 고릅니다.
- 5층·10층에는 우두머리가 있고, 이기면 그 판에서만 쓰는 **아티팩트**를 셋 중 하나 고릅니다.
- 주운 유실물은 **테트리스식 격자 가방**에 모양대로 쌓아야 들고 나올 수 있습니다. 쓰러져도 남는 **안전 칸**에 무엇을 넣을지가 매 판의 고민입니다.
- 한 판이 끝나면 도달 층과 들고 나온 유실물 값이 기록됩니다.

### 🏘️ 마을과 성장
- 유실물을 상인에게 팔아 번 은화로 **대장간에서 무기 강화**, **각인대에서 카드 각인**, 덱 편집, **집 꾸미기**를 합니다.
- 길드 접수원 모아, 짐꾼 도윈, 각인사 견습 미렐, 지부장 헬다, 고블린 상인 구룩 등 마을 사람마다 말투와 사정이 있고, 이야기가 진행될수록 대사가 바뀝니다.

<div align="center">
<img src="Docs/readme/tower.png" alt="탑 층 갈래 고르기" width="49%">
<img src="Docs/readme/field.png" alt="붉은 나무가 있는 숲" width="49%">
<img src="Docs/readme/deck.png" alt="덱 편집 화면" width="70%">
</div>

## 개발 현황

| 부분 | 상태 |
|---|---|
| 전투(칸 배치 · 패링 경합 · 카드 세 갈래 · 적 버릇 · 보스 패턴) | 플레이 가능 |
| 탑 1부 1~10층(시작의 숲) + 1장 이야기 · 튜토리얼 | 플레이 가능 |
| 마을(의뢰 · 상점 · 대장간 · 각인대 · 집 꾸미기 · 저장) | 플레이 가능 |
| 탑 2부 11~20층(붉은 나무 · 벽화 계단 · 지킴의 마당) + 2장 이야기 | 플레이 가능 · 수치 조정 중 |

한 판은 **최대 20층**입니다. 이야기는 2장 끝에서 열린 결말로 잠시 멈추고, 지금은 전투 · 탑 한 판 · 마을 성장으로 이어지는 **핵심 루프를 다듬는 중**입니다.

자세한 변경 이력은 [`Docs/DEV_LOG.md`](Docs/DEV_LOG.md)에 있습니다.

---

## 기술 스택

### 게임
| 분야 | 사용한 것 |
|---|---|
| 엔진 | **Unity 6** (6000.3.5f2), **URP 2D** |
| 언어 | **C#** — 규칙(Model)과 화면(Presentation)을 나눠, 전투·탑·이야기 규칙은 Unity 없이 테스트 가능 |
| 입력 | **Input System** (`InputSystemUIInputModule`, 구식 입력 모듈 미사용) |
| UI · 글자 | 코드로 짜는 uGUI + **TextMeshPro**, 픽셀 한글 글꼴 **Galmuri** |
| 화면 | 아이소메트릭 필드(높이·단차·안개 경계) + 옆에서 보는 전투 장면, 픽셀 퍼펙트 렌더 텍스처 |
| 테스트 | **Unity Test Framework** EditMode 테스트(전투 모델 · 카드 갈래 · 탑 규칙) |
| 자동 검증 | 실행 인자로 원하는 장면을 바로 띄우고 연속 캡처(`-cdTower 11`, `-cdSeq` 등) → 화면을 이미지로 확인 |

### 아트 · 사운드 파이프라인
| 분야 | 사용한 것 |
|---|---|
| 도트 그림 | **Aseprite** — `.aseprite` 파일을 Unity에서 바로 읽음. 게임 전체를 **40색 팔레트** 하나로 통일 |
| **Chunckxel** (직접 제작) | AI가 그린 "가짜 도트"(격자가 없는 픽셀풍 일러스트)를 진짜 1:1 도트로 바꾸는 **Aseprite 확장**. 칸 크기를 재서(예: 8.5px) 블록마다 색을 정하고 팔레트에 맞춤. 인물 초상화가 이 과정을 거침 |
| 생성 스크립트 | **Python (Pillow · numpy)** — 카드 그림, 이펙트, 팔레트 다시 칠하기, 미리보기 시트를 스크립트로 만듦(`ArtSource/`) |
| 초기 캐릭터 | **PixelLab** — 캐릭터·애니메이션 초안 생성 후 손으로 다듬음 |
| 지도 | **Python 지도 빌더**(`Tools/build_maps.py`) — 마을·숲·탑 층의 아이소메트릭 지도를 코드로 생성(타일 · 높이 · 소품 흩뿌리기 · 갈래 칸) |
| 대본 | 마크다운 대본(`Docs/STORY/`) → **JSON 빌더**(`Tools/build_story_data.py`) → 게임이 대사 id로 읽음. 한 상자 3줄 × 28자 규칙을 빌드 때 검사 |
| 사운드 | **CC0** 소리(Kenney, OpenGameArt)를 스크립트로 겹치고 가공해 효과음 100여 개와 배경음을 만듦 |

### AI 협업 개발 — 병렬 에이전트
이 게임은 **Claude Code**(Anthropic)를 여러 세션으로 나눠 **병렬 에이전트 팀**처럼 운영하며 만들고 있습니다. 방향과 결정은 사람이 하고, 각 세션이 맡은 분야를 동시에 진행합니다.

| 세션 | 맡은 일 |
|---|---|
| **메인** | 기획 정리 · 코드 · 통합 · 빌드 · 테스트 · 캡처 검증, 다른 세션에 일을 나누고 결과를 합침 |
| **스토리** | 세계관 설정집 · 장별 대본 · 인물 말투 시트 · 복선 관리 |
| **도트 / 도트 초기 제작** | 새 그림 첫 제작과 기존 그림 수정을 나눠 맡음(명암 · 팔레트 · 애니메이션 타이밍) |
| **UI** | 화면 배치 · 가독성 검토 · UI 스펙 |
| **이펙트(FX)** | 전투 · 필드 이펙트, 타격감(게임 주스) |
| **사운드** | 효과음 · 배경음 제작과 라이선스 관리 |

- 세션끼리는 메시지와 공유 노트로 주고받고, 모든 작업은 분야별 기록 문서(`Docs/ART_LOG.md`, `FX_LOG.md`, `SOUND_LOG.md`, `UI_LOG.md`, `DEV_LOG.md`)에 남겨 다음 세션이 이어받습니다(`Docs/HANDOVER.md`).
- 결정이 필요한 곳은 "⚑ 안 A / 안 B" 표로 정리해 사람이 고르고, 고른 결과만 구현합니다.

**MCP 연결 도구**
- **Unity MCP**(AI Game Developer) — 에디터 안에서 C# 실행, 테스트 실행, 게임 화면 캡처
- **Aseprite Live MCP** — 열려 있는 Aseprite를 실시간으로 조작해 도트 수정
- **PixelLab MCP** — 초기 캐릭터·애니메이션 생성

**사용한 스킬(Skills)**
- **pixel-artist** — 도트 명암 · 재질 대비 · 팔레트 검사 기준
- **Unity MCP 스킬 묶음**(`.claude/skills/`) — `script-execute`, `tests-run`, `screenshot-game-view`, `rql-query` 등 에디터 조작용
- **unity-cli · unity-initial-setup** — 프로젝트 · MCP 플러그인 설정

---

## 폴더 구조
```
Assets/
  Scripts/Model/          규칙: 전투(BattleModel) · 카드 · 탑(Tower) · 이야기 단계 · 유실물 · 저장
  Scripts/Presentation/   화면: 전투 연출 · 아이소 필드 · UI · 사운드
  Art/  Audio/  Fonts/    게임 리소스(.aseprite 직접 사용)
  Resources/Maps|Story/   지도 · 대사 데이터(도구가 생성)
  Tests/EditMode/         규칙 테스트
ArtSource/                그림 원본 · 생성 스크립트 · 미리보기
AudioSource/              소리 가공 스크립트
Docs/                     기획(GDD) · 대본(STORY) · 작업 기록 · 스크린샷
Tools/                    지도 빌더 · 대본 빌더
```

## 직접 열어 보기
1. **Unity 6000.3.5f2**로 이 폴더를 엽니다.
2. 지도·대사를 고쳤다면 `python Tools/build_maps.py`, `python Tools/build_story_data.py`로 다시 만듭니다.
3. 빌드는 `Cardian.EditorTools.ProjectSetup.BuildBatch`(배치 모드)로 합니다.

> 재배포가 금지된 외부 에셋 원본과, 그것을 바탕으로 만든 일부 적 그림(문지기 석상 등)은 이 저장소에 포함하지 않았습니다. 그 적들은 대체 그림으로 나옵니다.

## 조작
| 입력 | 동작 |
|---|---|
| 마우스 | 카드 배치 · 갈래 고르기 · 대화 |
| Space | 전투 개시 |
| W A S D | 패링 경합 |
| Tab | 덱 · 인벤토리 |
| A / B | 탑: 아티팩트 / 가방 |

## 크레딧
| 에셋 | 작가 | 조건 |
|---|---|---|
| 32x32 Pixel Isometric Tiles | scrabling | CC BY 4.0 (팔레트에 맞게 다시 칠함) |
| PPVFX General Pack 1 | DryRainEnt | 상업 이용 가능 |
| PVFX Foundry | nerijs | CC0 |
| Pixel Traps – Pixel Knight | PixLeroy | 문지기 석상의 바탕(원본 재배포 금지 — 저장소 미포함) |
| Galmuri | 갈무리 글꼴 | SIL Open Font License |
| 효과음 · 배경음 재료 | Kenney, OpenGameArt | CC0 |

자세한 내용은 [`Docs/CREDITS.md`](Docs/CREDITS.md)를 보세요.

## 라이선스
게임 코드 · 그림 · 글의 라이선스는 아직 정하지 않았습니다. 별도 표기 전까지 모든 권리는 제작자에게 있습니다.
