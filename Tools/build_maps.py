# -*- coding: utf-8 -*-
"""1장 지도 만들기 → Assets/Resources/Maps/<이름>.txt (지형) + <이름>_objects.json (출구·NPC·조사 지점)

    python Tools/build_maps.py

지형 글자(IsoField와 같아야 함):
  . 풀  , 꽃 핀 풀  = 돌길  d 흙길  p 마을 돌바닥  ~ 물  B 다리
  / 계단(반 칸)  # 돌 단(1칸)  % 계단(1.5칸)  2 높은 단(2칸)  W 건물 벽(막힘, 2칸 높이)
  T 나무  R 붉은 나무  P 유적 기둥  C 상자  G 이끼 고블린  S 시작  (공백) 없음
끝에 "걸어서 갈 수 있는가" 검사를 한다(출구·NPC·상자·적 옆 칸까지).
"""
import io, json, os, sys
from collections import deque

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DST = os.path.join(ROOT, 'Assets', 'Resources', 'Maps')
out = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')

HEIGHT = {'.': 0, ',': 0, '=': 0, 'd': 0, 'p': 0, 'B': 0, 'S': 0, 'G': 0, '/': 1, '#': 2, '%': 3, '2': 4}


class Map:
    def __init__(self, name, w, h, area):
        self.name, self.w, self.h, self.area = name, w, h, area
        self.g = [['.'] * w for _ in range(h)]
        self.objects = []

    def put(self, x, y, c):
        self.g[y][x] = c

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.g[y][x] = c

    def border(self, c='T'):
        for x in range(self.w):
            self.g[0][x] = self.g[self.h - 1][x] = c
        for y in range(self.h):
            self.g[y][0] = self.g[y][self.w - 1] = c

    def obj(self, kind, x, y, **kw):
        # JsonUtility는 빠진 칸을 0/false로 읽으므로 기본값을 모두 적는다
        o = {'kind': kind, 'x': x, 'y': y, 'id': '', 'art': '', 'to': '', 'toX': 0, 'toY': 0,
             'altX': -1, 'altY': -1, 'gate': False, 'block': kind != 'exit', 'far': False}
        o.update(kw)
        self.objects.append(o)

    def height(self, x, y, blocked):
        if x < 0 or y < 0 or x >= self.w or y >= self.h or (x, y) in blocked:
            return -1
        return HEIGHT.get(self.g[y][x], -1)

    def reach(self):
        blocked = {(o['x'], o['y']) for o in self.objects if o['kind'] in ('npc', 'look', 'board') and o.get('block', True)}
        start = next(((x, y) for y in range(self.h) for x in range(self.w) if self.g[y][x] == 'S'), None)
        seen, q = {start}, deque([start])
        while q:
            x, y = q.popleft()
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                n = (x + dx, y + dy)
                if n in seen:
                    continue
                a, b = self.height(x, y, blocked), self.height(n[0], n[1], blocked)
                if b >= 0 and abs(a - b) <= 1:
                    seen.add(n)
                    q.append(n)
        return seen

    def check(self):
        seen = self.reach()
        bad = []
        targets = [(o['x'], o['y'], o['kind'] + ':' + o.get('id', o.get('to', ''))) for o in self.objects if not o.get('far')]
        targets += [(x, y, self.g[y][x]) for y in range(self.h) for x in range(self.w) if self.g[y][x] in 'CG' and (x, y) not in self.far]
        for x, y, what in targets:
            near = any((x + dx, y + dy) in seen for dx in (-1, 0, 1) for dy in (-1, 0, 1))
            if not near:
                bad.append((what, x, y))
        return bad

    far = set()  # 일부러 못 가게 둔 곳(다리 건너 상자 등)

    def write(self):
        os.makedirs(DST, exist_ok=True)
        head = ['; %s — Tools/build_maps.py가 만든 파일(직접 고치지 말고 스크립트를 고칠 것). 줄 = gy, 글자 = gx.' % self.name]
        with io.open(os.path.join(DST, self.name + '.txt'), 'w', encoding='utf-8', newline='\n') as f:
            f.write('\n'.join(head + [''.join(r) for r in self.g]) + '\n')
        # 지형(.txt)과 Resources 경로가 겹치지 않게 이름을 달리한다
        with io.open(os.path.join(DST, self.name + '_objects.json'), 'w', encoding='utf-8', newline='\n') as f:
            json.dump({'area': self.area, 'objects': self.objects}, f, ensure_ascii=False, indent=1)
            f.write('\n')
        bad = self.check()
        out.write('%s %dx%d objects %d %s\n' % (self.name, self.w, self.h, len(self.objects), 'OK' if not bad else 'UNREACHABLE %s' % bad))
        for r in self.g:
            out.write('  ' + ''.join(r) + '\n')


def mornhill():
    m = Map('mornhill', 24, 20, 'ch1_area_mornhill')
    m.border()
    # 개울(동쪽, 북동 → 남서로 흐름)
    for y in range(5, 19):
        x0 = 22 - (y - 5) // 2
        m.put(x0, y, '~'); m.put(x0 - 1, y, '~')
    # 길
    m.rect(3, 4, 20, 4, 'd')      # 길드 앞 큰길
    m.rect(3, 4, 3, 12, 'd')      # 여관 쪽
    m.rect(3, 12, 12, 12, 'd')
    m.rect(12, 9, 12, 18, 'd')    # 남쪽 길
    m.rect(20, 1, 20, 4, 'd')     # 숲 문으로
    m.rect(15, 8, 15, 10, 'd')    # 방앗간으로
    m.rect(9, 5, 14, 8, 'p')      # 우물 광장
    # 건물
    m.rect(9, 1, 12, 3, 'W')      # 길드 지부
    m.rect(5, 6, 6, 7, 'W')       # 여관
    m.rect(16, 9, 17, 10, 'W')    # 방앗간
    for x, y in ((2, 2), (6, 2), (15, 2), (17, 2), (7, 10), (8, 15), (5, 16), (14, 15), (2, 17), (9, 17), (7, 14)):
        m.put(x, y, 'T')
    for x, y in ((5, 2), (14, 3), (6, 9), (10, 14), (4, 15), (16, 13), (2, 9)):
        m.put(x, y, ',')
    m.put(11, 5, 'S')

    m.obj('npc', 10, 4, id='moa', art='npc_moa')
    m.obj('npc', 13, 7, id='dowin', art='npc_dowin', altX=19, altY=3)
    m.obj('npc', 4, 7, id='mina', art='npc_villager_a')
    m.obj('npc', 15, 11, id='torben', art='npc_villager_a')
    m.obj('board', 8, 3, id='q_ch1_moss', art='iso_questboard')
    m.obj('look', 13, 3, id='ch1_look_crest', art='iso_signpost')
    m.obj('look', 8, 2, id='ch1_look_helda_door', art='iso_signpost')
    m.obj('look', 12, 6, id='ch1_look_well', art='iso_well')
    m.obj('look', 4, 6, id='ch1_look_inn', art='iso_signpost')
    m.obj('look', 18, 10, id='ch1_look_mill', art='iso_crate')
    m.obj('look', 19, 2, id='ch1_look_gate_sign', art='iso_signpost')
    m.obj('exit', 20, 1, to='start_forest', toX=3, toY=19, gate=True, art='iso_gate')
    return m


def start_forest():
    m = Map('start_forest', 28, 22, 'ch1_area_forest')
    m.border()
    m.rect(21, 1, 22, 20, '~')            # 강
    # 옛 돌길: 입구 → 북 → 동 → 북 → 동 → 돌다리
    m.rect(3, 14, 3, 19, '=')
    m.rect(3, 14, 12, 14, '=')
    m.rect(12, 8, 12, 14, '=')
    m.rect(12, 8, 20, 8, '=')
    m.rect(21, 8, 22, 8, 'B')             # 돌다리
    m.rect(23, 8, 25, 8, '=')
    # 유적 단(계단으로만 오름)
    m.rect(6, 3, 10, 6, '#')
    m.put(5, 4, '/'); m.put(7, 4, '%'); m.put(8, 4, '2'); m.put(8, 5, '2'); m.put(9, 5, '2')
    for x, y in ((13, 6), (14, 10), (24, 5)):
        m.put(x, y, 'P')
    for x, y in ((7, 11), (15, 5), (18, 12)):
        m.put(x, y, 'G')
    for x, y in ((11, 5), (16, 17), (25, 3)):
        m.put(x, y, 'C')
    m.far.add((25, 3))                    # 다리 건너 상자: 1장에서는 보이기만
    m.put(19, 4, 'R')
    for x, y in ((2, 3), (4, 8), (9, 9), (6, 17), (9, 19), (14, 16), (17, 3), (19, 15), (10, 11), (15, 12), (25, 12), (24, 16), (26, 6), (13, 2), (2, 11), (18, 18), (11, 17), (5, 12)):
        m.put(x, y, 'T')
    for x, y in ((5, 15), (8, 16), (14, 13), (16, 10), (18, 6), (10, 2), (24, 10), (4, 5), (13, 19)):
        m.put(x, y, ',')
    m.put(3, 19, 'S')

    m.obj('exit', 2, 20, to='mornhill', toX=20, toY=2)
    m.obj('look', 4, 20, id='ch1_look_forest_sign', art='iso_signpost')
    m.obj('look', 20, 9, id='ch1_look_bridge', art='iso_signpost')
    m.obj('look', 23, 8, id='ch1_bridge_block', art='', block=True)   # 다리 끝: 1장에서는 못 건넘
    m.obj('look', 11, 13, id='ch1_look_arch', art='iso_pillar')
    m.obj('look', 16, 13, id='ch1_look_fog', art='iso_bush')
    return m


for build in (mornhill, start_forest):
    build().write()
out.flush()
