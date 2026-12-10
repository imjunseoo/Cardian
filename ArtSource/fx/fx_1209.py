"""fx_1209.py - 12-09 사용자 "쌍검기·비전 찌르기·룬 각인 연출을 받아 둔 에셋 팩 이펙트로": 팩 그림을 우리 40색으로 다시 칠해 새 FX 셋.

  fx_twin_cross  (48x40) 쌍검기 명중: nerijs impacts/crit-hit(대각 섬광 + 폭발)를 좌우로 뒤집어 겹쳐 X자 → 1/2 축소 · 청록(ABCW)
  fx_arcane_lance(72x24) 비전 찌르기: nerijs melee/spear-thrust(찌르기 섬광, 칼끝 = 오른쪽) · 청록. 'fly' 고리 + 'pierce'(관통 꼬리)
  fx_rune_circle (48x40) 룬 각인: nerijs arcane/magic-circle(발밑 원 → 문양 → 빛기둥) 1/2 축소 · 금빛(ghnW). 아래 가운데 = 발밑

원본: ArtSource/third_party/fx_dl/nerijs_pvfx_foundry (CC0). 실행: python ArtSource/fx/fx_1209.py [preview]
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

import fxkit as fx
import plab
import third_party_fx as T

CYAN, GOLD = "ABCW", "ghnW"
PREV = os.path.join(fx.PREVIEWS, "fx_1209")


def union(a, b):
    """두 RGBA 프레임 겹치기(b가 위)."""
    out = a.copy()
    m = b[..., 3] >= 128
    out[m] = b[m]
    return out


def fit(frames, w, h, anchor="center"):
    """색 입힌 index 프레임들을 같은 기준점으로 캔버스에 놓는다(center = 합친 bbox 가운데, bottom = 아래 가운데, right = 오른쪽 가운데)."""
    x0, y0, x1, y1 = T.bbox(frames)
    if anchor == "bottom":
        sa, da = ((x0 + x1) // 2, y1), (w // 2, h)
    elif anchor == "right":
        sa, da = (x1, (y0 + y1) // 2), (w, h // 2)
    else:
        sa, da = ((x0 + x1) // 2, (y0 + y1) // 2), (w // 2, h // 2)
    out = []
    for f in frames:
        n = T.lost(f, w, h, sa, da)
        if n:
            print(f"   {n} px cropped")
        out.append(T.place(f, w, h, sa, da))
    return out


def twin_cross():
    src = T.nerijs("impacts/crit-hit")
    picks = [1, 2, 3, 9]   # 4~7은 거울 겹침이 얼굴처럼 보여 뺌
    rgba = [T.half(union(src[p], src[p][:, ::-1])) for p in picks]   # 대각 섬광 + 거울 = X
    frs = fit(T.recolor(rgba, CYAN), 48, 40)
    return [("play", frs, 55)]


def arcane_lance():
    src = T.nerijs("melee/spear-thrust")
    fly = [2, 3, 3]          # 가장 긴 섬광(날아가는 동안 고리)
    tail = [4, 5, 6, 7, 8]   # 흩어지는 꼬리(관통 뒤)
    col = T.recolor([src[p] for p in fly + tail], CYAN)
    frs = fit(col, 72, 24, "right")
    return [("fly", frs[:len(fly)], 50), ("pierce", frs[len(fly):], 55)]


def rune_circle():
    src = T.nerijs("arcane/magic-circle")
    picks = [2, 4, 5, 7, 9, 10, 11, 12, 13, 15, 17]
    rgba = [T.half(src[p]) for p in picks]
    frs = fit(T.recolor(rgba, GOLD), 48, 48, "bottom")
    return [("play", frs, 60)]


BUILDS = {"fx_twin_cross": (48, 40, twin_cross), "fx_arcane_lance": (72, 24, arcane_lance), "fx_rune_circle": (48, 48, rune_circle)}


def preview(name, tags, s=4):
    bg = fx.BG_WORLD
    rows = []
    for tag, frs, ms in tags:
        rows.append((f"{name} {tag} ({len(frs)} x {ms}ms)", [T.to_img(f, s, bg) for f in frs]))
    W = max(sum(i.width + 6 for i in r[1]) for r in rows) + 12
    H = sum(r[1][0].height + 20 for r in rows)
    sheet = Image.new("RGB", (max(W, 360), H), (28, 26, 46))
    d = ImageDraw.Draw(sheet)
    y = 0
    for lab, ims in rows:
        d.text((4, y + 2), lab, fill=(230, 226, 238))
        y += 16
        x = 6
        for im in ims:
            sheet.paste(im.convert("RGB"), (x, y))
            x += im.width + 6
        y += ims[0].height + 4
    os.makedirs(PREV, exist_ok=True)
    p = os.path.join(PREV, name + ".png")
    sheet.save(p)
    return p


if __name__ == "__main__":
    only_preview = len(sys.argv) > 1 and sys.argv[1] == "preview"
    for name, (w, h, fn) in BUILDS.items():
        tags = fn()
        print(name, preview(name, tags))
        if not only_preview:
            plab.build(name, w, h, tags)
            print("built", name)
