# PixelLab vfx_workbench 렌더 기록 (FX v2)

- 도구: PixelLab MCP `vfx_workbench`(무료). 렌더러가 레시피(JSON)대로 그림 → `export`가 사용자 계정 **My effects**에 저장 + 스프라이트 시트 PNG/JSON.
- 공통 설정: 램프 = `cardian.gpl` 색만(hex 그대로) · `outline none` · `dither 0` · 불투명만 → 결과가 팔레트 색 그대로 나옴(변환 시 검사, 어긋난 색 0개).
- 길게 렌더해서 **1프레임이 타격 순간이 되도록 골라** 스펙 프레임 수·ms에 맞춤(`fx_v2.py`의 `pick`).
- 원본: `raw/<key>/<key>.png|json`. 다시 만들기: `python ArtSource/fx/fx_v2.py`.
- 사이트에서 슬라이더로 고치려면 아래 링크(사용자 계정) → 다시 export 후 `plab.fetch(<image id>, <key>, <stem>)`.

| 키 | 쓰임 | 캔버스·렌더 | 고른 프레임(1부터) | My effects |
|---|---|---|---|---|
| `slash` | **fx_slash v2** | 48×32, 10f @25 | 4 5 6 7 8 | [cardian_fx_slash](https://pixellab.ai/create-vfx?effect=17538ab1-a513-44b3-925b-cea4ebb2ae93) |
| `parry_flash` | **fx_parry_flash v2** | 48×48, 8f @25 | 1 2 3 4 5 7 | [cardian_fx_parry_flash](https://pixellab.ai/create-vfx?effect=dff500b0-12b4-47f4-8906-6996ad549321) |
| `counter` | **fx_counter v2** | 64×32, 9f @25 | 3 4 5 6 7 8 | [cardian_fx_counter](https://pixellab.ai/create-vfx?effect=1b477435-8edb-499a-8144-4084e5639a0c) |
| `enemy_hit` | **fx_enemy_hit v2** | 32×32, 7f @25 | 2 3 4 5 6 | [cardian_fx_enemy_hit](https://pixellab.ai/create-vfx?effect=6b5ce43d-4777-488c-83ac-83a3d6be76ed) |
| `arcane` | **fx_arcane v2** | 32×32, 8f @20 | 1 2 3 4 6 7 | [cardian_fx_arcane](https://pixellab.ai/create-vfx?effect=de6a76bd-4f4c-4984-a5fa-04e5d336290d) |
| `death` | **fx_death v2** | 32×32, 9f @17 | 1~8 | [cardian_fx_death](https://pixellab.ai/create-vfx?effect=0f853611-95ab-4859-b875-a0a385c6175e) |
| `clash_lv1~3` | 시험(안 씀) | 24×24, 5f @25 | — | [lv1](https://pixellab.ai/create-vfx?effect=d1c6cb2b-0ce5-407d-959e-25ffa7ddac21) · [lv2](https://pixellab.ai/create-vfx?effect=462b5452-7758-4eee-a0e0-0dbc4e886646) · [lv3](https://pixellab.ai/create-vfx?effect=19d9510c-dd1b-4161-b4cf-7f02dc56c55a) |
| `guard` | 시험(안 씀) | 24×32, 7f @20 | — | [cardian_fx_guard](https://pixellab.ai/create-vfx?effect=ecb38ab4-f159-4598-a688-2ec551644927) |

## 레시피 요점
- **slash**: `arc` profile `slash`(휘두르며 그려지고 꼬리가 조각나 부서짐), 중심 (13,16) 반지름 26 squash 0.55, start −118° sweep 195°, 두께 8, taper 8. 램프 c d e f W.
- **parry_flash**: 단단한 `glow` 섬광(9→0) + `rays` 4갈래 십자(21→23→8) + 대각 4갈래 + `ring` 충격파(7→21, 블록으로 부서짐) + `streak` 파편 9 + 반짝임 6. 램프 A B C W.
- **counter**: `arc` slash를 **경로(points)**로: 뒤 아래 (−28,+9) → (−8,+12) → (12,9) → (24,1) → 앞 위 (29,−10) = 낮게 휘둘러 올려 벰. 끝에서 반짝임. 램프 A B C W.
- **enemy_hit**: 오른쪽 위→왼쪽 아래 `arc` slash 경로 2줄(굵은 베임 + 얇은 발톱 자국, 램프 분리) + 섬광 + 왼쪽으로 튀는 `rays` + 녹 조각 `chunk`(중력, i j). 램프 k l m W.
- **arcane**: 섬광 + 십자 + 3갈래 `spiral` 소용돌이(0→140° 회전) + 얇은 `ring` + `glyphs` 룬 4개가 바깥으로 + 반짝 입자. 램프 A B C W.
- **death**: 몸 크기 민트 섬광 → `puffs` 연기 덩어리(라벤더 3~7, 위로 피어오르며 얇아짐) + 이끼 조각 `chunk`(땅에 떨어져 멈춤, y z) + 톱니 조각(g h) + 민트 입자 상승.

## 추가 (2026-11-24, 마력 베기 전용 연출)
| 키 | 쓰임 | 렌더 | 고른 프레임 | 링크 |
|---|---|---|---|---|
| `arcane_big` | **fx_arcane_big** (보너스 두 번째 폭발) | 48×48, 10f @20 | 1 2 3 4 5 7 9 | [cardian_fx_arcane_big](https://pixellab.ai/create-vfx?effect=b0f9e700-a03a-4265-822d-f764eacd428c) |
- **arcane_big**: `cardian_fx_arcane`를 `start --effect`로 불러 48×48로 키움. 섬광 9→6→0, 십자 8갈래(alternate 0.45), 소용돌이 4갈래(램프 A B만, 흰색 덩어리 방지), 충격 고리 `shock` 10→22(램프 A B C, 흰색 없음), 룬 6개, 입자 12. `fx_charge`·`fx_wave`는 손그림 스크립트(`fx_arcane_set.py`).
