#!/bin/bash
# 캡처·자동 실행용: 게임을 보조 모니터에 "포커스 없이" 띄우고 끝날 때까지 기다린다(사용자 12-02, Tools/run_nofocus.ps1).
# 쓰기: Tools/cap_run.sh -cdField -cdTower 11 -cdShot out.png ...   (-monitor 2 -cdMute -cdNoSave 창 크기는 기본으로 붙음)
ROOT="$(cd "$(dirname "$0")/.." && (pwd -W 2>/dev/null || pwd))"
powershell -NoProfile -ExecutionPolicy Bypass -File "$ROOT/Tools/run_nofocus.ps1" -Exe "$ROOT/Builds/Win64/Cardian.exe" \
  -ArgLine "-monitor 2 -cdMute -cdNoSave -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 $*"
