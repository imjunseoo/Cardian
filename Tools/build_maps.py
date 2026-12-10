# -*- coding: utf-8 -*-
"""1장 지도 만들기 → Assets/Resources/Maps/<이름>.txt (지형) + <이름>_objects.json (출구·NPC·조사 지점·건물·소품)

    python Tools/build_maps.py

지형 글자(IsoField와 같아야 함):
  . 풀  , 꽃 핀 풀  = 옛 돌길  d 흙길  p 마을 돌바닥  ~ 물  B 나무 다리  b 돌다리(gx 방향)  h 돌다리(gy 방향)
  / 계단(반 칸)  # 돌 단(1칸)  % 계단(1.5칸)  2 높은 단(2칸)  c 흙 절벽 위 풀밭(1칸)  k 높은 흙 절벽(2칸, 못 감)  W 건물 벽(임시)
  T 나무  R 붉은 나무  P 유적 기둥  C 상자  G 이끼 고블린(외톨이)  S 시작  f 집 안 바닥  (공백) 없음
물건(JSON) 추가: foe(싸움 자리, id = 싸움 id) · pick(곁가지 의뢰로 줍는 것, id = sq_mina_pick / sq_torben_pick)
물건(JSON): npc · look(조사) · board(의뢰 게시판) · exit(출구) · building(여러 칸 건물) · prop(장식 소품)
  building/prop 의 art 가 아직 없으면 alt(대신 쓸 그림)로 나온다.

지도는 "손으로 정한 뼈대(길·강·건물·사건 위치) + 씨앗 고정 무작위 흩뿌리기(나무·덤불·바위…)"로 만든다.
끝에 걸어서 갈 수 있는지 검사하고, 막힌 곳이 있으면 길 쪽으로 틔운다.
"""
import io, json, math, os, random, sys
from collections import deque

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DST = os.path.join(ROOT, 'Assets', 'Resources', 'Maps')
out = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')

HEIGHT = {'.': 0, ',': 0, '=': 0, 'd': 0, 'p': 0, 'B': 0, 'b': 0, 'h': 0, 'S': 0, 'G': 0, 'f': 0, 'o': 0, '/': 1, '#': 2, 'c': 2, '%': 3, '2': 4, 'v': -1}
ROAD = '=dbBho'          # 안개 띠 안에서도 지나갈 수 있는 길(출구로 이어짐)
FOREST_PAD = 5          # 숲 지도 둘레에 덧대는 안개 띠(칸). 숲 안의 좌표는 모두 이만큼 밀린다
FOG_BLOCK = 3 + FOREST_PAD    # 가장자리에서 이만큼은 못 들어가고, 안개는 바로 이 못 가는 칸에만 낀다(IsoField.FogBlock과 같아야 함)
GROUND = '.,'


def vnoise(x, y, seed, scale):
    """0~1 값 잡음(부드럽게 이어짐)."""
    def h(ix, iy):
        n = (ix * 73856093) ^ (iy * 19349663) ^ (seed * 83492791)
        n = (n ^ (n >> 13)) * 1274126177 & 0xffffffff
        return ((n ^ (n >> 16)) & 0xffff) / 65535.0
    fx, fy = x / scale, y / scale
    ix, iy = int(math.floor(fx)), int(math.floor(fy))
    tx, ty = fx - ix, fy - iy
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    a = h(ix, iy) * (1 - tx) + h(ix + 1, iy) * tx
    b = h(ix, iy + 1) * (1 - tx) + h(ix + 1, iy + 1) * tx
    return a * (1 - ty) + b * ty


class Map:
    def __init__(self, name, w, h, area, seed):
        self.name, self.w, self.h, self.area = name, w, h, area
        self.g = [['.'] * w for _ in range(h)]
        self.objects = []
        self.keep = set()      # 흩뿌리기가 건드리지 않는 칸(길·건물 앞·사건 자리)
        self.far = set()       # 일부러 못 가게 둔 곳
        self.rnd = random.Random(seed)
        self.seed = seed
        self.edge = 'terrain'  # 경계 방식: terrain = 지형(절벽·울타리·강)으로 막음(마을), fog = 안개 속으로 사라짐(숲), indoor = 방
        self.room = None       # 방(집 말고): dict(floor=, wall=, roomW=, roomH=)

    # ── 지형
    def inside(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h

    def put(self, x, y, c, keep=True):
        if self.inside(x, y):
            self.g[y][x] = c
            if keep:
                self.keep.add((x, y))

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def road(self, pts, c, width=1):
        """꺾은선 길. 가로·세로 구간으로 잇는다."""
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            x, y = x0, y0
            while True:
                for dx in range(width):
                    for dy in range(width):
                        self.put(x + dx, y + dy, c)
                if (x, y) == (x1, y1):
                    break
                if x != x1:
                    x += 1 if x1 > x else -1
                else:
                    y += 1 if y1 > y else -1

    def blob(self, cx, cy, rx, ry, c, rough=0.45, salt=0, force=()):
        """사각형 대신 들쭉날쭉한 덩어리(11-27 사용자 "직사각형 플랫폼이 이상함 → 숲의 언덕·둔덕처럼").
        타원 + 잡음으로 가장자리를 흔든다. 물·길 칸은 건드리지 않는다. force = 꼭 c로 둘 칸(계단 옆·소품 자리)."""
        cells = set()
        for y in range(int(cy - ry - 2), int(cy + ry + 3)):
            for x in range(int(cx - rx - 2), int(cx + rx + 3)):
                if not self.inside(x, y) or self.g[y][x] in '~' + ROAD + '/%':
                    continue
                r = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
                n = vnoise(x, y, self.seed + 31 + salt, 2.3) - 0.5
                if r < 1.0 + rough * 2.0 * n:
                    cells.add((x, y))
        cells |= set(force)
        for (x, y) in cells:
            self.put(x, y, c)
        return cells

    def edge_props(self, cells, arts, p=0.35, avoid=()):
        """덩어리 가장자리 칸에 나무·덤불을 얹어 윤곽선을 가린다(덩어리 안쪽은 비워 둠)."""
        placed = 0
        for (x, y) in sorted(cells):
            if (x, y) in avoid or any(o['x'] == x and o['y'] == y for o in self.objects):
                continue
            nb = [(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy]
            if all(q in cells for q in nb) or self.rnd.random() > p:
                continue
            art, block = self.rnd.choice(arts)
            self.obj('prop', x, y, art=art, alt='iso_tree' if 'tree' in art or 'fir' in art else 'iso_bush', block=block)
            self.keep.discard((x, y))
            placed += 1
        return placed

    def clear_props(self, x0, y0, x1, y1):
        """(x0,y0)~(x1,y1) 안의 장식 소품(그림 있는 prop)을 지운다(문·표지판 둘레를 비울 때)."""
        self.objects = [o for o in self.objects if not (o['kind'] == 'prop' and o['art'] and x0 <= o['x'] <= x1 and y0 <= o['y'] <= y1)]

    TALL = {'iso_signpost': 40, 'iso_gate': 44, 'iso_lamp': 36}

    def fix_overlaps(self):
        """키 큰 물건(표지판·문·가로등) 그림 뒤에 다른 물건이 겹쳐 보이면(화면 x가 20px 안, 뒤쪽 높이 안) 장식 소품을 치운다.
        치울 수 없는 것(사람·조사·건물)은 경고만. 11-27 "숲 입구 표지판이 통나무와 겹쳐 AI 슬롭처럼 보임"."""
        def scr(o):
            fx, fy = o['x'] + o['w'] - 1, o['y'] + o['d'] - 1
            return ((fx - fy) * 16, (fx + fy) * 8)
        tall = [o for o in self.objects if o['art'] in self.TALL]
        drop, warn = [], []
        for t in tall:
            tx, ty = scr(t)
            half = 16 * t['w'] if t['art'] == 'iso_gate' else 20
            for o in self.objects:
                if o is t or not o['art'] or o['kind'] in ('exit', 'foe'):
                    continue
                ox, oy = scr(o)
                if abs(ox - tx) < half and 0 < ty - oy <= self.TALL[t['art']]:
                    if o['kind'] == 'prop' and o['art'] not in self.TALL:
                        drop.append(o)
                    else:
                        warn.append((t['art'], t['x'], t['y'], o['art'], o['x'], o['y']))
        ids = {id(o) for o in drop}
        self.objects = [o for o in self.objects if id(o) not in ids]
        for w in warn:
            out.write('  [겹침 경고] %s(%d,%d) 뒤 %s(%d,%d)' % w + chr(10))
        return len(drop)

    def edge_dist(self, x, y):
        return min(x, y, self.w - 1 - x, self.h - 1 - y)

    def pad(self, n):
        """지도 둘레에 n칸을 덧댄다(안개 띠). 모든 좌표가 +n 된다. 가장자리에 닿아 있던 물·길은 바깥 끝까지 잇는다."""
        w, h = self.w + 2 * n, self.h + 2 * n
        g = [['.'] * w for _ in range(h)]
        keep = {(x + n, y + n) for (x, y) in self.keep}
        for y in range(h):
            for x in range(w):
                sx, sy = min(max(x - n, 0), self.w - 1), min(max(y - n, 0), self.h - 1)
                c = self.g[sy][sx]
                if (sx, sy) == (x - n, y - n):
                    g[y][x] = c
                elif c in '~' + ROAD:
                    g[y][x] = c
                    keep.add((x, y))
        self.g, self.w, self.h, self.keep = g, w, h, keep
        self.far = {(x + n, y + n) for (x, y) in self.far}
        for o in self.objects:
            o['x'] += n; o['y'] += n
            if o['altX'] >= 0:
                o['altX'] += n; o['altY'] += n

    def cliff_edges(self, back=3):
        """마을 경계(지형): 화면 뒤쪽 두 변(gx·gy가 작은 쪽)은 계단식 흙 절벽 + 그 위 숲,
        앞쪽 두 변은 지도 끝이 그대로 낭떠러지로 보이므로 한 칸 안쪽에 울타리를 친다."""
        for y in range(self.h):
            for x in range(self.w):
                if (x, y) in self.keep:
                    continue
                # 11-27: 절벽 선이 자로 그은 듯 곧아 보임 → 변을 따라 0~2칸 들쭉날쭉(잡음)
                ox = int(round(2.2 * (vnoise(0, y, self.seed + 5, 4.0) - 0.5)))
                oy = int(round(2.2 * (vnoise(x, 0, self.seed + 9, 4.0) - 0.5)))
                d = min(x - ox, y - oy)
                if d < back:
                    self.g[y][x] = 'k' if d < back - 1 else 'c'
                    if self.rnd.random() < (0.55 if d < back - 1 else 0.25):
                        self.objects.append(dict(kind='prop', x=x, y=y, id='', art=self.rnd.choice(['iso_tree', 'iso_tree', 'iso_fir', 'iso_young_tree']),
                                                 alt='iso_tree', to='', toX=0, toY=0, altX=-1, altY=-1, w=1, d=1, gate=False, block=True, far=False, when=''))
        for x in range(back, self.w - 1):
            self.prop('iso_fence', x, self.h - 2)
        for y in range(back, self.h - 2):
            self.prop('iso_fence_b', self.w - 2, y, alt='iso_fence')

    def border(self, thick):
        for y in range(self.h):
            for x in range(self.w):
                if x < thick or y < thick or x >= self.w - thick or y >= self.h - thick:
                    if (x, y) not in self.keep:
                        self.g[y][x] = 'T'

    # ── 물건
    def obj(self, kind, x, y, **kw):
        # JsonUtility는 빠진 칸을 0/false로 읽으므로 기본값을 모두 적는다
        o = {'kind': kind, 'x': x, 'y': y, 'id': '', 'art': '', 'alt': '', 'to': '', 'toX': 0, 'toY': 0,
             'altX': -1, 'altY': -1, 'w': 1, 'd': 1, 'gate': False, 'block': kind != 'exit', 'far': False, 'when': ''}
        o.update(kw)
        self.objects.append(o)
        for dx in range(o['w']):
            for dy in range(o['d']):
                self.keep.add((x + dx, y + dy))
        return o

    def building(self, art, x, y, w=2, d=2, alt='iso_house_a'):
        """건물: (x,y)부터 w×d칸. 문은 +gx 쪽 벽 → 그 앞 한 줄을 흙길로."""
        self.obj('building', x, y, art=art, alt=alt, w=w, d=d)
        for dy in range(d):
            if self.g[y + dy][x + w] in GROUND:
                self.put(x + w, y + dy, 'd')

    def prop(self, art, x, y, block=True, alt='iso_crate'):
        if self.inside(x, y) and (x, y) not in self.keep and self.g[y][x] in GROUND:
            self.obj('prop', x, y, art=art, alt=alt, block=block)
            return True
        return False

    def scatter(self, tree=0.0, props=(), margin=1, scale=6.0, mask=None):
        """남은 풀밭에 나무(T)와 소품을 흩뿌린다. props = [(art, alt, 확률, 막힘)]. keep 칸과 그 둘레 margin 칸은 비워 둔다."""
        near = set()
        for (kx, ky) in self.keep:
            for dx in range(-margin, margin + 1):
                for dy in range(-margin, margin + 1):
                    near.add((kx + dx, ky + dy))
        for y in range(self.h):
            for x in range(self.w):
                if self.g[y][x] != '.' or (x, y) in near or (mask and not mask(x, y)):
                    continue
                n = vnoise(x, y, self.seed, scale)
                if self.rnd.random() < tree * (0.25 + 1.5 * n):   # 잡음으로 뭉치게: 빽빽한 곳과 트인 곳
                    self.g[y][x] = 'T'
                    continue
                r, acc, placed = self.rnd.random(), 0.0, False
                for art, alt, p, block in props:
                    acc += p
                    if r < acc:
                        self.obj('prop', x, y, art=art, alt=alt, block=block)
                        self.keep.discard((x, y))   # 흩뿌린 소품 둘레는 비워 둘 필요 없음
                        placed = True
                        break
                if not placed and self.rnd.random() < 0.05:
                    self.g[y][x] = ','

    # ── 걸어서 갈 수 있는가
    def blocked(self, open_when=False):
        b = set()
        for o in self.objects:
            if open_when and o.get('when'):
                continue   # 조건부로 사라지는 막이는 열린 것으로 본다
            if o['kind'] not in ('exit', 'foe') and o.get('block', True):
                for dx in range(o['w']):
                    for dy in range(o['d']):
                        b.add((o['x'] + dx, o['y'] + dy))
        return b

    def height(self, x, y, blocked):
        if not self.inside(x, y) or (x, y) in blocked:
            return -1
        if self.edge == 'fog' and self.edge_dist(x, y) < FOG_BLOCK and self.g[y][x] not in ROAD + 'S':
            return -1   # 짙은 안개 속은 못 들어감(길은 예외)
        return HEIGHT.get(self.g[y][x], -1)

    def reach(self, open_when=False):
        blocked = self.blocked(open_when)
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

    def targets(self):
        t = [(o['x'], o['y'], o['kind'] + ':' + (o.get('id') or o.get('to') or o.get('art')))
             for o in self.objects if o['kind'] in ('npc', 'look', 'board', 'exit', 'foe', 'pick', 'rest', 'trace') and not o.get('far')]
        t += [(x, y, self.g[y][x]) for y in range(self.h) for x in range(self.w) if self.g[y][x] in 'CG' and (x, y) not in self.far]
        return t

    def unreachable(self):
        seen = self.reach()
        return [(what, x, y) for x, y, what in self.targets()
                if not any((x + dx, y + dy) in seen for dx in (-1, 0, 1) for dy in (-1, 0, 1))]

    def open_up(self):
        """막힌 목표가 있으면 걸을 수 있는 곳까지 곧게 틔운다(나무·막는 소품을 치움)."""
        for _ in range(40):
            bad = self.unreachable()
            if not bad:
                return []
            seen = self.reach()
            what, tx, ty = bad[0]
            best = min(seen, key=lambda p: abs(p[0] - tx) + abs(p[1] - ty))
            x, y = tx, ty
            while (x, y) != best:
                if x != best[0]:
                    x += 1 if best[0] > x else -1
                else:
                    y += 1 if best[1] > y else -1
                if (x, y) == (tx, ty):
                    continue
                if self.g[y][x] in 'TRP':
                    self.g[y][x] = '.'
                self.objects = [o for o in self.objects if not (o['kind'] == 'prop' and o['block'] and (o['x'], o['y']) == (x, y))]
        return self.unreachable()

    def relief(self):
        """숲 외곽 단차(사용자: "숲 외곽이나 못 가는 곳은 1층~-1층 단차, 일정하지 않게 진짜 숲처럼").
        걸어서 닿는 칸과 그 바로 옆은 건드리지 않는다. 잡음으로 둔덕(c, +1층, 나무는 그 위로)과 꺼진 풀밭(v, -1층)을 뭉치게 놓는다.
        둔덕과 꺼진 칸은 붙지 않게(그 사이 옆면이 비어 보임), 꺼진 칸은 지도 끝·물·길 옆에 두지 않는다."""
        seen = self.reach(open_when=True)
        near = {(x + dx, y + dy) for (x, y) in seen for dx in (-1, 0, 1) for dy in (-1, 0, 1)}
        busy = {(o['x'] + dx, o['y'] + dy) for o in self.objects if o['kind'] != 'prop' for dx in range(o['w']) for dy in range(o['d'])}
        props = {(o['x'], o['y']): o for o in self.objects if o['kind'] == 'prop'}
        cand = [(x, y) for y in range(self.h) for x in range(self.w)
                if (x, y) not in near and (x, y) not in busy and (x, y) not in self.keep and self.g[y][x] in GROUND + 'T']
        up, down = set(), set()
        for (x, y) in cand:
            base = vnoise(x, y, self.seed + 7, 5.0)
            n = base * 0.75 + self.rnd.random() * 0.25   # 둔덕: 가장자리를 들쭉날쭉하게
            if n > 0.60:
                up.add((x, y))
            elif base < 0.40 and min(x, y, self.w - 1 - x, self.h - 1 - y) >= 2 and (x, y) not in props:
                down.add((x, y))
        def nb8(x, y):
            return [(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy]
        down = {p for p in down if not any(q in up for q in nb8(*p))
                and all(self.inside(*q) and (q in down or self.g[q[1]][q[0]] in GROUND + 'T') for q in nb8(*p))}
        # 한 층(16px) 깊이라 한 칸짜리 구덩이는 뒤 두 칸의 옆면이 바닥을 다 덮어 검은 구멍처럼 보인다 → 뭉친 것만 남긴다
        for _ in range(3):
            down = {p for p in down if sum(q in down for q in nb8(*p)) >= 3}
        groups, left = [], set(down)
        while left:
            st = [left.pop()]; grp = set(st)
            while st:
                c = st.pop()
                for q in nb8(*c):
                    if q in left:
                        left.discard(q); grp.add(q); st.append(q)
            groups.append(grp)
        down = set().union(*[g for g in groups if len(g) >= 6]) if groups else set()
        for (x, y) in up:
            if self.g[y][x] == 'T':
                self.obj('prop', x, y, art=self.rnd.choice(['iso_tree', 'iso_tree', 'iso_fir', 'iso_young_tree']), alt='iso_tree', block=True)
            self.g[y][x] = 'c'
        for (x, y) in down:
            self.g[y][x] = 'v'   # 꺼진 칸엔 나무를 두지 않는다(앞 칸 턱에 밑동이 겹침)
        return len(up), len(down)

    def write(self):
        os.makedirs(DST, exist_ok=True)
        dropped = self.fix_overlaps()
        if dropped:
            out.write('  겹친 소품 %d개 치움' % dropped + chr(10))
        bad = self.open_up()
        if self.edge == 'fog':
            nu, nd = self.relief()
            out.write('  relief: up %d, down %d' % (nu, nd) + chr(10))
            bad = self.unreachable()
        head = ['; %s — Tools/build_maps.py가 만든 파일(직접 고치지 말고 스크립트를 고칠 것). 줄 = gy, 글자 = gx.' % self.name]
        with io.open(os.path.join(DST, self.name + '.txt'), 'w', encoding='utf-8', newline='\n') as f:
            f.write('\n'.join(head + [''.join(r) for r in self.g]) + '\n')
        with io.open(os.path.join(DST, self.name + '_objects.json'), 'w', encoding='utf-8', newline='\n') as f:
            d = {'area': self.area, 'edge': self.edge, 'objects': self.objects}
            if self.room:
                d.update(self.room)
            json.dump(d, f, ensure_ascii=False, indent=0)
            f.write('\n')
        kinds = {}
        for o in self.objects:
            k = o['art'] if o['kind'] in ('prop', 'building') else o['kind']
            kinds[k] = kinds.get(k, 0) + 1
        letters = {}
        for r in self.g:
            for c in r:
                if c in 'TRPCG':
                    letters[c] = letters.get(c, 0) + 1
        out.write('%s %dx%d · 물건 %d · %s · %s\n' % (self.name, self.w, self.h, len(self.objects), letters, 'OK' if not bad else 'UNREACHABLE %s' % bad))
        out.write('  ' + ', '.join('%s×%d' % kv for kv in sorted(kinds.items())) + '\n')


def river(m, xfn, y0, y1, width, c='~'):
    for y in range(y0, y1 + 1):
        x0 = int(round(xfn(y)))
        for k in range(width):
            m.put(x0 + k, y, c)


# ═════════════════════════════════════ 모른힐 (56×44) ═════════════════════════════════════
def mornhill():
    m = Map('mornhill', 56, 44, 'ch1_area_mornhill', seed=11)
    rx = lambda y: 43 - y * 0.16 + 2.0 * math.sin(y / 5.0)      # 개울: 북동 → 남
    river(m, rx, 0, 43, 2)

    # 길: 큰길(동서 2칸) · 남북길(2칸) · 광장
    m.road([(3, 20), (52, 20)], 'd', 2)
    m.road([(24, 4), (24, 40)], 'd', 2)
    m.rect(19, 15, 30, 26, 'p')
    for y in (20, 21):                                           # 큰길이 개울을 건너는 나무 다리
        for x in range(int(round(rx(y))) - 0, int(round(rx(y))) + 2):
            m.put(x, y, 'B')
    m.road([(23, 0), (23, 4)], 'd', 3)                           # 숲 문으로(세 칸 폭) — 절벽을 문 너비만큼 터서 문이 절벽 사이에 끼게(11-27)

    # 길드 지부(3×2, 문은 +gx 쪽) + 앞마당
    m.building('iso_guild', 19, 9, 3, 2, alt='iso_house_b')
    m.rect(22, 8, 23, 13, 'd')
    m.put(24, 12, 'S')
    m.obj('exit', 22, 10, to='guild_hall', toX=9, toY=5)            # 길드 문 → 홀 안(모아·게시판은 1장부터 홀 안, 사용자 11-27)
    m.obj('npc', 26, 22, id='guruk', art='npc_guruk', alt='npc_villager_a')  # 탑 출근판(11-30): 처음부터 유실물 상인   # 구룩 행상(광장)
    m.obj('npc', 25, 4, id='shepherd', art='npc_shepherd', alt='npc_villager_a', when='side:sq2_sheep')   # 양치기 할멈(숲 문 옆)

    # 3장 [B] 길드 앞(07 8-3): 길드 문 옆에 미렐, 짐 보따리 멘 도윈 — 장면이 끝나면 미렐은 따라오고 도윈은 숲으로
    m.obj('npc', 24, 11, id='mirel', art='npc_mirel', alt='npc_villager_a', when='ch3gate')
    m.obj('npc', 25, 10, id='dowin', art='npc_dowin', when='ch3gate')
    m.obj('npc', 26, 4, id='shepherd', art='npc_shepherd', alt='npc_villager_a', when='ch3tw2')       # 3장: 솜털이, 또
    m.obj('npc', 20, 24, id='woodcutter', art='npc_woodcutter', alt='npc_villager_a', when='ch3tw1')  # 3장: 길을 잊은 나무꾼(광장)
    m.obj('look', 22, 9, id='ch1_look_crest', block=False)            # 문 위 길드 문장: 문 옆 칸(벽 그림을 눌러도 됨) — 표지판 안 세움(11-27)
    # 숲 어귀(문 그림 없음, 사용자 11-28 "문을 없애도 괜찮을 듯") — 절벽 사이 세 칸 고갯길 끝이 출구 · 표지판 · 도윈이 망보는 자리
    m.obj('exit', 24, 0, to='start_forest', toX=10 + FOREST_PAD, toY=59 + FOREST_PAD, gate=True)   # gate = 의뢰 받기 전엔 막힘(그림과 무관)
    m.obj('look', 21, 5, id='ch1_look_gate_sign', art='iso_signpost')
    m.obj('npc', 27, 18, id='dowin', art='npc_dowin', altX=26, altY=5, when='!ch3')
    # 우물 광장: 우물 · 가로등 · 노점 · 통과 상자
    m.obj('look', 24, 17, id='ch1_look_well', art='iso_well')
    for x, y in ((19, 15), (30, 15), (19, 26), (30, 26)):
        m.obj('prop', x, y, art='iso_lamp')
    for x, y in ((21, 17), (28, 17), (21, 24), (28, 24)):
        m.obj('prop', x, y, art='iso_stall', alt='iso_crate')
    for x, y, a in ((22, 17, 'iso_barrels'), (29, 18, 'iso_crate'), (20, 24, 'iso_crate'), (28, 25, 'iso_barrels'), (29, 23, 'iso_crate')):
        m.obj('prop', x, y, art=a, alt='iso_crate')
    # 여관 「졸린 물레」(서쪽) · 미나
    m.building('iso_inn', 9, 16, alt='iso_house_a')
    m.rect(11, 16, 12, 19, 'd')
    m.obj('npc', 12, 17, id='mina', art='npc_mina', alt='npc_villager_a')
    m.obj('look', 11, 16, id='ch1_look_inn', block=False)              # 여관 간판: 문 앞 칸(벽 그림을 눌러도 됨)
    for x, y in ((8, 18), (9, 18)):
        m.obj('prop', x, y, art='iso_barrels', alt='iso_crate')
    # 방앗간(개울가) · 토르벤 · 물레 각인판
    mx = int(round(rx(27))) - 3
    m.building('iso_mill_b', mx, 26, alt='iso_mill')            # 물레가 +gx(개울) 쪽인 반전본
    m.road([(mx - 1, 22), (mx - 1, 28)], 'd', 1)
    m.obj('npc', mx - 1, 27, id='torben', art='npc_torben', alt='npc_villager_a')
    m.obj('look', mx + 1, 28, id='ch1_look_mill', art='iso_crate')
    for i, (x, y) in enumerate(((mx + 2, 27), (mx + 2, 26), (mx + 1, 25)), 1):               # 2장 곁가지 ④: 닦을 각인판 세 곳
        m.obj('pick', x, y, id='sq2_mill_spot%d' % i, art='', block=False, when='side:sq2_mill')
    m.obj('exit', 10, 18, to='inn_cellar', toX=7, toY=5, when='side:sq2_cellar')           # 2장 곁가지 ③: 여관 지하실
    for x, y in ((mx - 2, 25), (mx - 3, 26)):
        m.obj('prop', x, y, art='iso_haystack', alt='iso_crate')
    # 집들(2×2, 문은 +gx 쪽 → 문 앞 한 줄이 흙길). 골목으로 큰길·남북길에 잇는다.
    # c·d는 원래 문이 +gy 쪽 → 문이 +gx 쪽인 반전본(_b)을 쓴다
    houses = [('iso_house_a', 5, 8), ('iso_house_b', 10, 8), ('iso_house_c_b', 15, 9),      # 북서 골목
              ('iso_house_d_b', 30, 9), ('iso_house_a', 35, 10),                             # 북동
              ('iso_house_b', 5, 27), ('iso_house_c_b', 11, 28), ('iso_house_d_b', 17, 30),  # 남서
              ('iso_house_a', 29, 30), ('iso_house_b', 30, 36),                              # 남쪽 길가
              ('iso_house_c_b', 46, 14), ('iso_house_d_b', 47, 26)]                          # 개울 건너
    for art, x, y in houses:
        m.building(art, x, y, alt='iso_house_a' if 'house_c' in art else 'iso_house_b')
    # 리에트의 집 = 북동쪽 (30,9) 집. 문 앞 칸이 출구 → 집 안(문 안쪽 칸)
    m.obj('exit', 32, 10, to='riet_home', toX=7, toY=3)
    m.obj('look', 32, 9, id='home_look_door', block=False)             # 문패: 문 옆 칸(벽 그림을 눌러도 됨)
    # 광장 노점 주인(가구 가게)
    m.obj('npc', 28, 16, id='stall', art='npc_stall', alt='npc_villager_a')
    # 미렐의 각인대(카드 가게, 마을 3단계 11-30) — 3장 길드 앞 장면(ch3gate)에선 그쪽 미렐이 따로 서 있음
    m.obj('npc', 21, 20, id='engraver', art='npc_mirel', alt='npc_villager_a', when='!ch3gate')
    m.road([(4, 11), (23, 11)], 'd', 1)                          # 북서 골목
    m.road([(7, 11), (7, 20)], 'd', 1)
    m.road([(26, 11), (38, 11)], 'd', 1); m.road([(32, 11), (32, 14)], 'd', 1)
    m.road([(4, 30), (23, 30)], 'd', 1); m.road([(13, 22), (13, 32)], 'd', 1)
    m.road([(26, 33), (33, 33)], 'd', 1); m.road([(32, 33), (32, 38)], 'd', 1)
    m.road([(48, 16), (48, 28)], 'd', 1); m.road([(48, 16), (49, 16)], 'd', 1)
    # 밭(남서): 흙 고랑 + 울타리 + 건초더미·수레
    for y in range(34, 40):
        for x in range(5, 17):
            m.put(x, y, 'd' if y % 2 == 0 else ',')
    for x in range(4, 18):
        m.obj('prop', x, 33, art='iso_fence')
        m.obj('prop', x, 40, art='iso_fence')
    for y in range(34, 40):
        m.obj('prop', 4, y, art='iso_fence_b', alt='iso_fence')
        if y != 36:
            m.obj('prop', 17, y, art='iso_fence_b', alt='iso_fence')
    m.road([(17, 36), (23, 36)], 'd', 1)
    for x, y, a in ((7, 35, 'iso_haystack'), (11, 37, 'iso_haystack'), (14, 35, 'iso_haystack'), (19, 37, 'iso_cart'), (20, 35, 'iso_barrels')):
        m.obj('prop', x, y, art=a, alt='iso_crate')
    # 큰길 가로등(북쪽 줄, 6칸마다) · 집 앞 울타리·상자
    for x in range(6, 52, 6):
        if m.g[19][x] in GROUND:
            m.obj('prop', x, 19, art='iso_lamp')
    for x, y, a in ((8, 10, 'iso_crate'), (13, 10, 'iso_barrels'), (33, 12, 'iso_crate'), (9, 29, 'iso_cart'), (50, 15, 'iso_haystack'), (51, 27, 'iso_crate'), (27, 31, 'iso_barrels')):
        m.prop(a, x, y, alt='iso_crate')
    for x, y in ((26, 9), (27, 9), (28, 9), (14, 26), (15, 26), (16, 26)):
        m.prop('iso_fence', x, y)
    for x, y in ((20, 19), (29, 22), (13, 16), (25, 27), (26, 14)):                          # 쉬어 가는 긴 의자
        m.prop('iso_bench', x, y, alt='iso_crate')
    for x, y in ((8, 7), (13, 7), (18, 8), (33, 8), (38, 9), (8, 26), (14, 27), (20, 29), (32, 29), (33, 35), (49, 13), (50, 25), (12, 15), (9, 20)):
        m.prop('iso_flowerbush', x, y, block=False, alt='iso_bush')                          # 집 앞 꽃덤불

    m.cliff_edges(3)                                             # 경계: 뒤쪽은 절벽, 앞쪽은 낭떠러지 + 울타리(나무 벽 없음)
    for y in range(0, 3):                                        # 고갯길 양쪽 벽: 숲 쪽은 높은 단, 마을 쪽 끝은 한 단으로 낮아짐
        for x in (22, 26):
            m.put(x, y, 'k' if y < 2 else 'c')
    m.clear_props(20, 0, 28, 5)                                  # 고갯길·표지판 둘레 나무를 비움
    for x, y, a in ((20, 0, 'iso_fir'), (28, 1, 'iso_tree'), (21, 0, 'iso_tree')):
        m.obj('prop', x, y, art=a, alt='iso_tree')
    # 남은 풀밭: 나무는 드문드문(마을), 덤불·바위·꽃
    m.scatter(tree=0.05, margin=1, scale=7.0,
              props=[('iso_bush', 'iso_bush', 0.03, False), ('iso_flowerbush', 'iso_bush', 0.02, False), ('iso_rock', 'iso_rock', 0.01, True),
                     ('iso_fir', 'iso_tree', 0.015, True), ('iso_young_tree', 'iso_tree', 0.02, True), ('iso_stump', 'iso_rock', 0.006, True)])
    return m


# ═════════════════════════════════════ 시작의 숲 (84×64) ═════════════════════════════════════
def start_forest():
    m = Map('start_forest', 84, 64, 'ch1_area_forest', seed=23)
    m.edge = 'fog'                                               # 경계: 숲은 넓다 → 가장자리가 안개 속으로 사라짐
    rx = lambda y: 62 + 3.0 * math.sin(y / 7.0)                  # 강: 북 → 남
    river(m, rx, 0, 63, 3)

    # 옛 돌길: 입구(남서) → 숲 안쪽 → 돌다리(북동)
    m.road([(10, 62), (10, 50), (20, 50), (20, 36), (32, 36), (32, 22), (46, 22), (46, 18), (60, 18)], '=', 1)
    m.road([(10, 56), (11, 56)], '=', 1)
    by = 18
    for x in range(int(round(rx(by))), int(round(rx(by))) + 3):  # 돌다리(gx 방향)
        m.put(x, by, 'b')
    bx_end = int(round(rx(by))) + 3
    m.road([(bx_end, by), (bx_end + 8, by)], '=', 1)
    m.put(10, 59, 'S')
    m.obj('exit', 10, 61, to='mornhill', toX=24, toY=5)         # 안개가 시작되는 첫 칸 = 출구(안개 속을 걷지 않는다)
    m.obj('look', 11, 60, id='ch1_look_forest_sign', art='iso_signpost')
    m.obj('look', int(round(rx(by))) - 1, by, id='ch1_look_bridge', block=False)   # 돌다리: 다리 앞 칸(표지판 안 세움)
    m.obj('look', bx_end, by, id='ch1_bridge_block', art='', block=True, when='!bridge')      # 다리 끝: 2장 본 의뢰 수락 전에는 못 건넘
    m.obj('exit', bx_end + 8, by, to='forest_north', toX=4 + FOREST_PAD, toY=31 + FOREST_PAD, when='bridge')   # 2장: 돌다리 너머(갈림길)
    # 곁길
    m.road([(20, 44), (30, 44), (30, 52)], '=', 1)               # 연못으로
    m.road([(32, 30), (42, 30), (42, 38)], '=', 1)               # 절벽 위 풀밭으로
    m.road([(20, 36), (12, 36), (12, 28), (18, 28), (18, 20)], '=', 1)   # 유적 단으로
    m.road([(46, 22), (54, 22), (54, 30)], '=', 1)               # 강가 쉼터로

    # 유적 단(북서): 무너진 돌 단(11-27 "직사각형이라 동떨어져 보임" → 모서리가 깨지고 이빠진 단) + 가운데 높은 단 + 계단 + 기둥
    low = m.blob(19, 15.5, 6.2, 4.6, '#', rough=0.55, salt=1, force=[(18, 19), (17, 19), (19, 19), (16, 15), (22, 16), (17, 15), (21, 16)])
    high = m.blob(19, 15.5, 2.4, 2.0, '2', rough=0.5, salt=2, force=[(17, 15), (21, 16), (18, 15), (20, 16), (19, 15), (19, 16)])
    for (x, y) in sorted(low - high):                            # 단 가장자리 몇 칸은 무너져 풀밭 + 돌무더기
        if (x, y) in ((18, 19), (17, 19), (19, 19), (16, 15), (22, 16)):
            continue
        edge = any((x + dx, y + dy) not in low for dx in (-1, 0, 1) for dy in (-1, 0, 1))
        if edge and m.rnd.random() < 0.22:
            m.put(x, y, '.')
            m.obj('prop', x, y, art='iso_rubble', alt='iso_ruin_blocks', block=False)
    m.put(18, 20, '/'); m.put(16, 15, '%'); m.put(22, 16, '%')
    for x, y in ((13, 11), (25, 11), (13, 20), (25, 20), (19, 13), (15, 18), (23, 13), (27, 16), (11, 15)):
        if m.g[y][x] in GROUND:      # 돌 단 위에는 세우지 않는다(글자 물건은 땅 높이에만)
            m.put(x, y, 'P')
    m.put(26, 18, 'C')
    m.obj('look', 19, 21, id='ch1_look_arch', art='iso_ruin_pillar', alt='iso_pillar')
    m.obj('building', 21, 21, art='iso_ruin_arch', alt='iso_pillar', w=1, d=2)             # 무너진 아치(gy 방향 2칸)
    for x, y in ((12, 13), (26, 13), (12, 19), (27, 21), (16, 22), (24, 22), (10, 17)):
        m.prop('iso_ruin_blocks', x, y, alt='iso_rock')
    for x, y in ((11, 12), (28, 18), (15, 23)):
        m.prop('iso_ruin_pillar', x, y, alt='iso_pillar')
    # 벌목 자리(남쪽 길가): 그루터기·통나무 실은 수레
    for x, y in ((14, 53), (16, 54), (13, 55), (17, 52), (15, 56), (18, 55)):
        m.prop('iso_stump', x, y, alt='iso_rock')
    m.prop('iso_cart_logs', 15, 54, alt='iso_log')
    m.prop('iso_log', 12, 53, alt='iso_rock')
    # 절벽 위 풀밭(가운데 동쪽): 둔덕(11-27 사각 절벽 → 들쭉날쭉한 언덕) + 계단 두 곳 + 모닥불 쉼터
    camp = [(x, y) for x in range(43, 49) for y in range(41, 46)] + [(42, 39), (52, 43), (40, 45), (50, 40), (51, 46), (47, 42)]
    mound = m.blob(45, 43, 7.6, 4.8, 'c', rough=0.5, salt=3, force=camp)
    m.put(42, 38, '/'); m.put(53, 43, '/')
    m.edge_props(mound, [('iso_bush', False), ('iso_fern', False), ('iso_young_tree', True), ('iso_flowerbush', False)], p=0.3,
                 avoid=set(camp) | {(42, 39), (52, 43), (41, 39), (43, 39), (52, 42), (52, 44)})
    m.obj('prop', 45, 43, art='iso_campfire', alt='iso_rock', block=True)
    m.obj('rest', 45, 43, id='ch1_rest_campfire')                # 쉬는 곳: 누르면 HP 가득(목격 2와 3 사이)
    for x, y, a in ((44, 42, 'iso_log'), (46, 44, 'iso_log'), (47, 42, 'iso_rock'), (40, 45, 'iso_bush'), (50, 40, 'iso_fir'), (51, 46, 'iso_deadtree')):
        m.obj('prop', x, y, art=a, alt='iso_tree' if 'tree' in a or 'fir' in a else 'iso_rock')
    # 연못(남쪽 가운데)
    for y in range(52, 59):
        for x in range(24, 37):
            if ((x - 30) / 6.0) ** 2 + ((y - 55.5) / 3.2) ** 2 <= 1.0:
                m.put(x, y, '~')
    # 강가 쉼터(동쪽): 통나무·바위·상자
    for x, y, a in ((55, 31, 'iso_log'), (53, 32, 'iso_rock'), (56, 29, 'iso_bush')):
        m.obj('prop', x, y, art=a, alt='iso_rock')

    # 적 · 상자 · 기둥 · 붉은 나무 · 안개 덤불
    for x, y in ((30, 27), (44, 25), (52, 14)):                   # 외톨이 고블린(의뢰와 무관, 은화만)
        m.put(x, y, 'G')
    # 목격 지점 3곳(의뢰): 앞 지점을 끝내야 다음이 나타난다. id = Model/Stats.cs 의 Encounters
    m.obj('foe', 15, 50, id='ch1_sight_1', block=False)          # 벌목 자리(숲 초입 길 위): 1마리
    m.obj('foe', 30, 50, id='ch1_sight_2', block=False)          # 연못가 곁길: 2마리
    m.obj('foe', 58, 18, id='ch1_sight_3', block=False)          # 돌다리 앞: 3마리
    for x, y in ((7, 42), (33, 53), (54, 33), (50, 28), (44, 14)):
        m.put(x, y, 'C')
    m.put(int(round(rx(12))) + 10, 12, 'C'); m.far.add((int(round(rx(12))) + 10, 12))      # 강 건너 상자: 1장에서는 보이기만
    for x, y in ((24, 34), (34, 20), (40, 20), (48, 16), (28, 40), (8, 52), (57, 20)):
        m.put(x, y, 'P')
    m.put(50, 10, 'R')
    m.put(int(round(rx(24))) + 8, 24, 'R'); m.far.add((int(round(rx(24))) + 8, 24))
    m.obj('look', 34, 34, id='ch1_look_fog', art='iso_bush')
    for x, y in ((9, 58), (12, 57), (21, 49), (19, 37), (33, 23), (45, 19)):                 # 길가 이정표 삼아 놓은 바위·통나무
        m.prop(m.rnd.choice(['iso_rock', 'iso_log']), x, y, alt='iso_rock')

    # 곁가지 의뢰로 줍는 것: 토르벤의 연장 상자(벌목 자리 수레 옆) · 미나의 버섯 세 송이
    m.obj('pick', 14, 55, id='sq_torben_pick', art='iso_crate')
    m.obj('pick', 6, 47, id='sq2_sheep_pick', art='iso_bush', when='side:sq2_sheep')         # 2장 ②: 이끼 덤불에 걸린 양(언덕 귀퉁이)
    for x, y in ((8, 54), (26, 48), (14, 30)):
        m.obj('pick', x, y, id='sq_mina_pick', art='iso_mushrooms')

    m.put(10, 63, '=')                                           # 마을로 가는 길은 안개 속으로 이어진다
    m.pad(FOREST_PAD)                                            # 둘레에 안개 띠를 덧댐 — 여기부터 좌표가 +FOREST_PAD (걸을 수 있는 넓이는 그대로)
    # 숲: 나무 빽빽하게(길·사건 자리 둘레 1칸은 비움), 전나무·고목·덤불·바위·통나무·버섯
    m.scatter(tree=0.20, margin=1, scale=6.0,
              props=[('iso_fir', 'iso_tree', 0.06, True), ('iso_young_tree', 'iso_tree', 0.03, True), ('iso_bush', 'iso_bush', 0.04, False),
                     ('iso_fern', 'iso_bush', 0.04, False), ('iso_flowerbush', 'iso_bush', 0.015, False), ('iso_mushrooms', 'iso_bush', 0.02, False),
                     ('iso_rock', 'iso_rock', 0.018, True), ('iso_rock_big', 'iso_rock', 0.006, True), ('iso_stump', 'iso_rock', 0.012, True),
                     ('iso_deadtree', 'iso_tree', 0.015, True), ('iso_log', 'iso_rock', 0.012, True),
                     ('iso_ruin_blocks', 'iso_rock', 0.004, True), ('iso_ruin_pillar', 'iso_pillar', 0.003, True)])
    return m


# ═════════════════════════════════════ 리에트의 집 안 (8×7 + 문 앞 칸) ═════════════════════════════════════
def riet_home():
    """방 바닥만 깐다. 벽·가구는 게임이 진행 상태(Home)대로 그린다. 크기는 Model/Home.cs 의 W·H·DoorX·DoorY·WakeX·WakeY와 같아야 한다."""
    m = Map('riet_home', 9, 7, 'ch1_area_home', seed=5)
    m.edge = 'indoor'
    m.g = [[' '] * 9 for _ in range(7)]
    for y in range(7):
        for x in range(8):
            m.put(x, y, 'f')
    m.put(8, 3, 'f')                                              # 문 앞 칸(출구)
    m.put(1, 1, 'S')                                              # 침대 옆: 꿈에서 깨어나는 자리
    m.obj('exit', 8, 3, to='mornhill', toX=32, toY=11)
    return m


# ═════════════════════════════════════ 2장 ═════════════════════════════════════
def room(name, w, h, area, floor, wall, door, to, toX, toY, seed):
    """방(집 말고): 바닥 'f' w×h + 문 앞 칸. 벽은 게임이 뒤쪽 두 변에 세운다. door = (x, y) 문 앞 칸(앞쪽 변 바깥)."""
    m = Map(name, w + 1, h + 1, area, seed)
    m.edge = 'indoor'
    m.room = {'floor': floor, 'wall': wall, 'roomW': w, 'roomH': h}
    m.g = [[' '] * (w + 1) for _ in range(h + 1)]
    for y in range(h):
        for x in range(w):
            m.put(x, y, 'f', keep=False)
    m.put(door[0], door[1], 'f')
    m.obj('exit', door[0], door[1], to=to, toX=toX, toY=toY)
    return m


def guild_hall():
    """길드 홀 10×8(06 16-1): 창구 카운터(북쪽 = gy 0 벽 앞), 게시판(서쪽 = gx 0 벽, 창구 왼쪽), 카드 꽂이, 난로, 긴 의자, 지부장실 문(동쪽 벽)."""
    m = room('guild_hall', 10, 8, 'ch2_area_hall', 'floor_wood', 'wall_wood', (10, 5), 'mornhill', 23, 10, 31)
    m.put(8, 6, 'S')
    for x in range(3, 8):                                                  # 창구 카운터(뒤쪽 변 앞 한 줄)
        m.obj('prop', x, 1, art='home_table', alt='iso_crate')
    m.obj('npc', 5, 0, id='moa', art='npc_moa')                            # 카운터 안
    m.obj('board', 0, 3, id='q_board', art='iso_questboard')               # 서쪽 벽 게시판(1·2장)
    m.obj('look', 8, 0, id='ch1_look_card_rack', art='home_shelf', alt='iso_crate')
    m.obj('look', 0, 6, id='ch1_look_stove', art='home_stove', alt='iso_barrels')
    for y in (5, 6):
        m.obj('prop', 3, y, art='iso_bench', alt='iso_crate')
    m.obj('look', 3, 4, id='ch1_look_bench', art='', block=False)
    m.obj('prop', 1, 1, art='home_lamp', alt='iso_lamp')
    m.obj('prop', 9, 7, art='home_plant', alt='iso_bush', block=True)
    m.obj('exit', 9, 0, to='guild_office', toX=4, toY=4, when='ch2')        # 지부장실 문(오른쪽 벽 끝 칸 — 게임이 벽에 문을 그린다, 12-08)
    m.obj('look', 9, 0, id='ch1_look_helda_door', art='', block=True, when='ch1')
    return m


def guild_office():
    """지부장실 6×5(06 16-1): 책상(술병 둘), 벽 지도, 벽의 두손검, 창, 손님 의자 둘, 헬다(책상 뒤)."""
    m = room('guild_office', 6, 5, 'ch2_area_office', 'floor_dark', 'wall_plaster', (6, 4), 'guild_hall', 9, 1, 37)
    m.put(4, 3, 'S')
    m.obj('look', 2, 2, id='ch2_look_office_desk', art='home_desk', alt='iso_crate')
    m.obj('npc', 2, 1, id='helda', art='npc_helda', alt='npc_villager_a')
    m.obj('look', 0, 2, id='ch2_look_office_map', art='', block=True)
    m.obj('look', 4, 0, id='ch2_look_office_sword', art='', block=True)
    m.obj('look', 1, 0, id='ch2_look_office_window', art='', block=True)
    for x, y in ((3, 3), (1, 3)):
        m.obj('prop', x, y, art='home_chair', alt='iso_crate')
    m.obj('prop', 5, 0, art='home_shelf', alt='iso_crate')
    return m


def forest_north():
    """돌다리 너머(갈림길, 06 2절): 입구(남서) · 도윈의 모닥불 · 갈래 표지판 · 동쪽 벌목 자리(흔적 1) · 서쪽 개울 징검다리(흔적 2) ·
    북쪽 옛 회랑 길(흔적 둘 뒤) · 북서 덩굴 골짜기 · 개울 건너 빈 고블린 마을."""
    m = Map('forest_north', 46, 38, 'ch2_area_north', seed=41)
    m.edge = 'fog'
    rx = lambda y: 9 + 2.0 * math.sin(y / 5.0)                             # 서쪽 개울(북 → 남)
    river(m, rx, 0, 37, 2)
    m.road([(4, 37), (4, 30), (14, 30), (14, 22), (22, 22), (22, 0)], '=', 1)   # 입구 → 갈림길 → 북쪽(회랑)
    m.road([(14, 22), (36, 22), (36, 16)], '=', 1)                          # 동쪽 벌목 길
    m.road([(14, 26), (12, 26), (12, 12)], '=', 1)                          # 서쪽 개울가
    m.put(4, 34, 'S')
    m.obj('exit', 4, 37, to='start_forest', toX=79, toY=23)                 # 돌다리 쪽으로 돌아감(숲 좌표는 pad 포함)
    # 도윈의 모닥불(쉬기 + 대화)
    m.obj('prop', 8, 30, art='iso_campfire', alt='iso_rock')
    m.obj('npc', 7, 29, id='dowin', art='npc_dowin', when='!ch3')       # 3장엔 붉은 나무 모닥불로
    for x, y, a in ((7, 31, 'iso_log'), (9, 29, 'iso_log'), (6, 30, 'iso_woodpile')):
        m.obj('prop', x, y, art=a, alt='iso_rock')
    m.obj('look', 15, 23, id='ch2_look_signpost', art='iso_signpost')
    # 흔적 1: 벌목 자리(동쪽) — 그루터기에 박힌 도끼 · 쓰러진 수레. 앞에 싸움
    for x, y in ((33, 14), (38, 15), (35, 12), (39, 18), (32, 17)):
        m.prop('iso_stump', x, y, alt='iso_rock')
    m.obj('trace', 36, 14, id='ch2_trace1', art='iso_stump_axe', alt='iso_stump')
    m.obj('look', 38, 17, id='ch2_look_cart', art='iso_cart', alt='iso_crate')
    m.obj('foe', 36, 18, id='ch2_fight_trace1', block=False)
    # 흔적 2: 개울 징검다리(서쪽) — 징검돌에 걸린 모자. 앞에 싸움
    sx = int(round(rx(12)))
    for k in range(2):
        m.put(sx + k, 12, '=')
        m.obj('prop', sx + k, 12, art='iso_stepping_stone', alt='iso_rock', block=False)
    m.obj('trace', sx, 11, id='ch2_trace2', art='iso_trace_hat', alt='iso_rock')
    m.obj('foe', 12, 14, id='ch2_fight_trace2', block=False)
    # 북쪽: 옛 회랑으로(흔적 둘 뒤에 열림) · 그 전엔 덤불이 막음
    m.obj('exit', 22, 0, to='old_colonnade', toX=8, toY=15, when='colonnade')
    m.obj('look', 22, 1, id='ch2_look_moss_tall', art='iso_bush', block=True, when='!colonnade')
    # 곁가지 길: 북서 덩굴 골짜기 · 개울 건너 빈 고블린 마을
    m.road([(12, 12), (12, 6), (16, 6)], '=', 1)
    m.obj('exit', 16, 4, to='vine_hollow', toX=8, toY=15, when='side:sq2_vine')
    m.road([(sx - 1, 20), (2, 20)], '=', 1)
    for k in range(2):
        m.put(int(round(rx(20))) + k, 20, 'B')
    m.obj('exit', 2, 20, to='goblin_village', toX=19, toY=14, when='side:sq2_guruk')
    for x, y in ((28, 28), (40, 30), (18, 8)):
        m.put(x, y, 'C')
    # 3장: 갈림길 남쪽 → 뿌리 길(덩굴이 걷힘). 2장엔 덩굴 덤불이 막음
    m.road([(14, 30), (24, 30), (24, 37)], '=', 1)
    m.obj('exit', 24, 37, to='root_path', toX=9 + FOREST_PAD, toY=2 + FOREST_PAD, when='ch3path')
    m.obj('look', 24, 36, id='ch2_look_moss_tall', art='iso_bush', block=True, when='!ch3path')
    m.obj('look', 25, 35, id='ch3_look_path_entry', art='', block=True, when='ch3path')
    m.pad(FOREST_PAD)
    m.scatter(tree=0.24, margin=1, scale=6.0,
              props=[('iso_fir', 'iso_tree', 0.07, True), ('iso_young_tree', 'iso_tree', 0.03, True), ('iso_bush', 'iso_bush', 0.04, False),
                     ('iso_fern', 'iso_bush', 0.05, False), ('iso_mushrooms', 'iso_bush', 0.02, False), ('iso_rock', 'iso_rock', 0.02, True),
                     ('iso_deadtree', 'iso_tree', 0.02, True), ('iso_log', 'iso_rock', 0.012, True), ('iso_stump', 'iso_rock', 0.01, True)])
    return m


def old_colonnade():
    """옛 회랑(06 11-1): 남서 입구 → 무너진 아치 줄이 늘어선 긴 판석 길 → 회랑 앞 싸움 → 안쪽 보스 → 오두막 길(보스 뒤)."""
    m = Map('old_colonnade', 40, 18, 'ch2_area_colonnade', seed=53)
    m.edge = 'fog'
    m.rect(2, 8, 37, 11, 'o')                                               # 판석 회랑(gx 방향 긴 길, 폭 4)
    m.put(3, 10, 'S')
    m.obj('exit', 1, 10, to='forest_north', toX=22 + FOREST_PAD, toY=2 + FOREST_PAD)
    for x in range(5, 37, 4):                                               # 양쪽 기둥 줄 · 아치
        m.obj('prop', x, 7, art='iso_col_pillar', alt='iso_pillar')
        m.obj('prop', x, 12, art='iso_col_pillar_broken' if x % 8 == 1 else 'iso_col_pillar', alt='iso_pillar')
    for x in (9, 21, 33):
        m.obj('prop', x, 7, art='iso_col_arch', alt='iso_ruin_arch')
    m.obj('look', 12, 12, id='ch2_look_arch', art='', block=True)
    m.obj('look', 26, 7, id='ch2_look_carving', art='', block=True)
    for x, y in ((14, 9), (18, 11), (29, 8)):
        m.obj('prop', x, y, art='iso_rubble', alt='iso_ruin_blocks', block=False)
    m.obj('foe', 15, 10, id='ch2_fight_colonnade', block=False)
    m.obj('foe', 31, 10, id='ch2_boss_rusttooth', block=False)
    m.obj('npc', 34, 8, id='mirel', art='npc_mirel', alt='npc_villager_a', when='ch2hut')   # 3장엔 리에트를 따라다님
    m.obj('exit', 38, 10, to='woodcutter_hut', toX=7, toY=13, when='hut')
    m.obj('look', 37, 10, id='ch2_look_moss_tall', art='iso_bush', block=True, when='!hut')
    m.pad(FOREST_PAD)
    m.scatter(tree=0.18, margin=1, scale=5.0,
              props=[('iso_fir', 'iso_tree', 0.05, True), ('iso_ruin_blocks', 'iso_rock', 0.03, True), ('iso_ruin_pillar', 'iso_pillar', 0.02, True),
                     ('iso_fern', 'iso_bush', 0.05, False), ('iso_bush', 'iso_bush', 0.03, False), ('iso_rock', 'iso_rock', 0.02, True)])
    return m


def woodcutter_hut():
    """벌목지 오두막(06 11-2): 흰 안개 속 작은 빈터, 오두막(침상·창), 장작더미, 나무꾼."""
    m = Map('woodcutter_hut', 18, 16, 'ch2_area_hut', seed=59)
    m.edge = 'fog'
    m.road([(1, 8), (9, 8)], '=', 1)
    m.put(2, 8, 'S')
    m.obj('exit', 0, 8, to='old_colonnade', toX=36 + FOREST_PAD, toY=10 + FOREST_PAD)
    m.building('iso_woodcutter_hut', 10, 6, 3, 3, alt='iso_house_a')
    m.obj('npc', 9, 9, id='woodcutter', art='npc_woodcutter', alt='npc_villager_a')
    m.obj('look', 13, 6, id='ch2_look_hut_window', art='', block=True)
    m.obj('look', 11, 9, id='ch2_look_hut_bed', art='', block=True)
    for x, y in ((8, 5), (7, 11)):
        m.obj('prop', x, y, art='iso_woodpile', alt='iso_log')
    m.pad(FOREST_PAD)
    m.scatter(tree=0.15, margin=2, scale=5.0, props=[('iso_fir', 'iso_tree', 0.05, True), ('iso_stump', 'iso_rock', 0.03, True), ('iso_fern', 'iso_bush', 0.04, False)])
    return m


def vine_hollow():
    """덩굴 골짜기(곁가지 ①): 좁은 골짜기, 투석 고블린 소굴, 상자."""
    m = Map('vine_hollow', 22, 18, 'ch2_area_vine', seed=61)
    m.edge = 'fog'
    m.road([(1, 10), (16, 10), (16, 6)], '=', 1)
    m.put(3, 10, 'S')
    m.obj('exit', 1, 10, to='forest_north', toX=16 + FOREST_PAD, toY=6 + FOREST_PAD)
    m.obj('foe', 14, 9, id='ch2_fight_vine', block=False, when='side:sq2_vine')
    m.obj('look', 17, 7, id='ch2_look_vine_stones', art='iso_rock_big', alt='iso_rock')
    m.put(18, 5, 'C')
    m.blob(9, 4.5, 3.8, 2.2, 'c', rough=0.5, salt=4); m.blob(11, 14.5, 3.8, 2.2, 'c', rough=0.5, salt=5)   # 둔덕(사각 → 들쭉날쭉)
    m.pad(FOREST_PAD)
    m.scatter(tree=0.22, margin=1, scale=5.0, props=[('iso_fern', 'iso_bush', 0.08, False), ('iso_bush', 'iso_bush', 0.05, False), ('iso_rock', 'iso_rock', 0.03, True)])
    return m


def goblin_village():
    """빈 고블린 마을(구룩의 부탁): 빈 오두막들, 마른 우물, 오래 서 있는 놈."""
    m = Map('goblin_village', 20, 18, 'ch2_area_village', seed=67)
    m.edge = 'fog'
    m.rect(5, 5, 15, 13, 'd')
    m.road([(16, 9), (19, 9)], 'd', 1)
    m.put(15, 9, 'S')
    m.obj('exit', 19, 9, to='forest_north', toX=3 + FOREST_PAD, toY=20 + FOREST_PAD)
    for x, y in ((5, 5), (11, 4), (5, 11)):
        m.obj('building', x, y, art='iso_goblin_hut', alt='iso_house_a', w=2, d=2)
    m.obj('look', 9, 9, id='ch2_look_village_well', art='iso_well_dry', alt='iso_well')
    m.obj('look', 7, 7, id='ch2_look_village_door', art='', block=True)
    m.obj('foe', 10, 10, id='ch2_fight_stander', block=False, when='side:sq2_guruk')
    m.pad(FOREST_PAD)
    m.scatter(tree=0.20, margin=1, scale=5.0, props=[('iso_deadtree', 'iso_tree', 0.05, True), ('iso_fern', 'iso_bush', 0.04, False), ('iso_rock', 'iso_rock', 0.03, True)])
    return m


def inn_cellar():
    """여관 지하실(곁가지 ③): 술통, 쥐구멍."""
    m = room('inn_cellar', 8, 6, 'ch2_area_cellar', 'floor_stone', 'wall_stone', (8, 5), 'mornhill', 11, 18, 71)
    m.put(6, 5, 'S')
    for x, y in ((1, 1), (2, 1), (1, 2), (6, 1)):
        m.obj('prop', x, y, art='iso_barrels', alt='iso_crate')
    m.obj('look', 4, 0, id='ch2_look_cellar_hole', art='', block=True)
    m.obj('foe', 4, 3, id='ch2_fight_cellar', block=False, when='side:sq2_cellar')
    return m


# ───────────────────────── 3장 「붉은 나무 아래」(07 2절) ─────────────────────────

def root_path():
    """뿌리 길(07 2절): 돌다리 너머 남쪽 → 땅 위로 솟은 뿌리, 들린 옛 돌길(조각난 판석), 싸움 1, 붉은 가지 1(곁가지)."""
    m = Map('root_path', 18, 34, 'ch3_area_path', seed=71)
    m.edge = 'fog'
    m.road([(9, 0), (9, 8), (7, 12), (7, 20), (10, 24), (10, 33)], '=', 1)
    for y0, y1, x in ((4, 7, 8), (14, 18, 6), (26, 30, 9)):                 # 들린 옛 돌길(판석 조각)
        m.rect(x, y0, x + 2, y1, 'o')
    m.put(9, 2, 'S')
    m.obj('exit', 9, 0, to='forest_north', toX=24 + FOREST_PAD, toY=35 + FOREST_PAD)
    m.obj('exit', 10, 33, to='red_tree', toX=20 + FOREST_PAD, toY=32 + FOREST_PAD)
    for x, y in ((6, 6), (11, 9), (5, 13), (10, 16), (4, 19), (12, 21), (8, 27), (13, 29)):   # 솟은 뿌리
        m.obj('prop', x, y, art='iso_root', alt='iso_log')
    m.obj('look', 11, 6, id='ch3_look_path_roots', art='', block=False)
    m.obj('foe', 8, 16, id='ch3_fight_path', block=False)
    m.obj('trace', 13, 23, id='sq3_boro_pick1', art='iso_branch_red', alt='iso_log', when='sq3pick:1')
    m.pad(FOREST_PAD)
    m.scatter(tree=0.24, margin=1, scale=5.0,
              props=[('iso_fir', 'iso_tree', 0.06, True), ('iso_fern', 'iso_bush', 0.05, False), ('iso_bush', 'iso_bush', 0.04, False),
                     ('iso_deadtree', 'iso_tree', 0.03, True), ('iso_rock', 'iso_rock', 0.02, True), ('iso_log', 'iso_rock', 0.02, True)])
    return m


def red_tree():
    """붉은 나무(07 2·11-1~11-2절): 가운데 아주 큰 붉은 나무, 큰 뿌리 셋(동·서·북)의 문양, 가운데 뿌리 아래 돌문(남쪽),
    도윈의 모닥불, 나무를 보고 선 덧쓰인 것들(싸움 2), 서쪽 끝 솜털이(곁가지), 붉은 가지 둘(곁가지, 북쪽 뿌리 아래)."""
    m = Map('red_tree', 40, 36, 'ch3_area_redtree', seed=73)
    m.edge = 'fog'
    m.road([(20, 35), (20, 24)], '=', 1)
    m.blob(20, 15, 9.5, 8.5, ',', rough=0.25, salt=3)                       # 나무 둘레 붉은 잎이 깔린 빈터
    m.blob(20, 14, 2.6, 2.2, 'R', rough=0.1, salt=1)                        # 붉은 나무 줄기(못 감)
    m.put(20, 33, 'S')
    m.obj('exit', 20, 35, to='root_path', toX=10 + FOREST_PAD, toY=31 + FOREST_PAD)
    m.obj('look', 22, 17, id='ch3_look_tree', art='', block=True)
    m.obj('look', 16, 18, id='ch3_look_tree_shade', art='', block=False)
    # 큰 뿌리 셋(동·서·북)과 문양
    for x, y in ((25, 14), (26, 15), (14, 14), (13, 15), (20, 9), (19, 8)):
        m.obj('prop', x, y, art='iso_root', alt='iso_log')
    m.obj('trace', 27, 14, id='ch3_root1', art='iso_root_rune', alt='iso_rock')    # 동쪽
    m.obj('trace', 12, 14, id='ch3_root2', art='iso_root_rune', alt='iso_rock')    # 서쪽
    m.obj('trace', 21, 8, id='ch3_root3', art='iso_root_rune', alt='iso_rock')     # 북쪽
    # 가운데 뿌리 아래 돌문(문양 셋 뒤 덩굴을 걷어 냄) · 열린 뒤 입구
    m.obj('trace', 20, 18, id='ch3_door', art='iso_bush', alt='iso_bush', when='ch3')   # 문양 셋 전엔 덩굴 — 뒤엔 ShowDoor가 iso_stone_door로
    m.obj('exit', 20, 19, to='ruin_stair', toX=3, toY=10, when='ch3door')
    # 도윈의 모닥불(남동)
    m.obj('prop', 27, 25, art='iso_campfire', alt='iso_rock')
    m.obj('npc', 26, 24, id='dowin', art='npc_dowin', when='ch3camp')
    for x, y, a in ((26, 26, 'iso_log'), (28, 24, 'iso_log'), (29, 26, 'iso_woodpile')):
        m.obj('prop', x, y, art=a, alt='iso_rock')
    # 나무를 보고 선 덧쓰인 것들(싸움 2, 남서 뿌리 곁)
    m.obj('foe', 17, 21, id='ch3_fight_roots', block=False)
    # 곁가지: 서쪽 끝 솜털이 · 붉은 가지 둘
    m.road([(14, 22), (4, 22), (4, 16)], '=', 1)
    m.obj('npc', 3, 15, id='sheep3', art='npc_sheep', alt='npc_villager_a', when='sq3sheep')
    m.obj('foe', 5, 17, id='ch3_fight_sheep', block=False, when='sq3sheep')
    m.obj('trace', 23, 7, id='sq3_boro_pick2', art='iso_branch_red', alt='iso_log', when='sq3pick:2')
    m.obj('trace', 16, 8, id='sq3_boro_pick3', art='iso_branch_red', alt='iso_log', when='sq3pick:3')
    m.pad(FOREST_PAD)
    m.scatter(tree=0.20, margin=1, scale=6.0,
              props=[('iso_fir', 'iso_tree', 0.05, True), ('iso_fern', 'iso_bush', 0.05, False), ('iso_bush', 'iso_bush', 0.03, False),
                     ('iso_tree_red', 'iso_tree', 0.02, True), ('iso_rock', 'iso_rock', 0.02, True), ('iso_mushrooms', 'iso_bush', 0.02, False)])
    return m


def ruin_stair():
    """뿌리 계단(07 2절): 붉은 나무 아래로 내려가는 좁은 길, 벽에 박힌 각인석(지나가면 푸르게), 벽을 뚫은 뿌리."""
    m = room('ruin_stair', 6, 12, 'ch3_area_stair', 'floor_stone', 'wall_stone', (3, 12), 'red_tree', 20 + FOREST_PAD, 21 + FOREST_PAD, 79)
    m.put(3, 10, 'S')
    m.obj('exit', 3, 0, to='ruin_mural', toX=4, toY=7)
    for y in (2, 5, 8, 11):                                                 # 서쪽 벽 각인석
        m.obj('look', 0, y, id='ch3_look_stair_stone', art='iso_rune_stone', alt='iso_stone', block=True)
    m.obj('look', 5, 6, id='ch3_look_stair_root', art='iso_root', alt='iso_log', block=True)
    m.obj('prop', 5, 2, art='iso_root', alt='iso_log')
    return m


def ruin_mural():
    """벽화의 방(07 11-3): 둥근 방 9×9, 벽화 넷(서쪽 벽 둘 · 북쪽 벽 둘), 아래 귀퉁이 그림(고블린), 바닥의 겹친 잎, 안쪽 길(벽화 넷 뒤)."""
    m = room('ruin_mural', 9, 9, 'ch3_area_mural', 'floor_stone', 'wall_stone', (4, 9), 'ruin_stair', 3, 1, 83)
    m.put(4, 7, 'S')
    m.obj('trace', 0, 2, id='ch3_mural1', art='', block=True)
    m.obj('trace', 0, 6, id='ch3_mural2', art='', block=True)
    m.obj('trace', 2, 0, id='ch3_mural3', art='', block=True)
    m.obj('trace', 6, 0, id='ch3_mural4', art='', block=True)
    m.obj('look', 0, 8, id='ch3_look_carriers', art='', block=True)
    m.obj('look', 4, 4, id='ch3_look_mural_floor', art='', block=False)
    m.put(9, 4, 'f')                                                        # 안쪽 길(동쪽, 벽화 넷 뒤 열림)
    m.obj('exit', 9, 4, to='ruin_yard', toX=5, toY=8, when='ch3inner')
    m.obj('look', 9, 4, id='ch3_look_mural_floor', art='iso_rubble', alt='iso_rock', block=True, when='!ch3inner')
    return m


def ruin_yard():
    """맞댐의 마당(07 11-4): 천장이 뚫린 돌마당 10×10, 붉은 잎 바닥, 둘러싼 뿌리, 통로 벽 글자, 가운데 문지기 석상, 뒤쪽 작은 문(석상 뒤 → 빈 제단)."""
    m = room('ruin_yard', 10, 10, 'ch3_area_yard', 'floor_stone', 'wall_stone', (5, 10), 'ruin_mural', 8, 4, 89)
    m.put(5, 8, 'S')
    m.obj('look', 0, 8, id='ch3_look_yard_writing', art='', block=True)
    m.obj('look', 3, 7, id='ch3_look_yard_leaves', art='', block=False)
    for x, y in ((0, 1), (1, 0), (9, 1), (0, 5)):
        m.obj('prop', x, y, art='iso_root', alt='iso_log')
    m.obj('foe', 5, 4, id='ch3_boss_statue', block=False)
    m.obj('look', 5, 4, id='ch3_look_statue_after', art='', block=False, when='ch3statue')
    m.obj('exit', 5, 0, to='ruin_altar', toX=3, toY=4, when='ch3statue')
    return m


def ruin_altar():
    """빈 제단(07 11-5): 작은 방 6×6, 가운데 큰 홈이 빈 제단, 하얗게 바랜 돌, 제단 뒤 벽 글씨. 들어가면 장면 → 문 밖(11-6)."""
    m = room('ruin_altar', 6, 6, 'ch3_area_altar', 'floor_dark', 'wall_stone', (3, 6), 'ruin_yard', 5, 1, 97)
    m.put(3, 4, 'S')
    m.obj('look', 3, 1, id='ch3_look_altar', art='iso_altar', alt='iso_ruin_blocks', block=True)
    m.obj('look', 2, 1, id='ch3_look_altar_dust', art='', block=True)
    m.obj('look', 3, 0, id='ch3_look_altar', art='', block=True)
    return m


# ───────────────────────── 탑(Docs/GDD_TOWER.md) — 층 지도 틀 ─────────────────────────
# 한 층 = 아이소 지도 한 장. 아래(시작) → 갈래 칸들 → 위(계단). 칸 = 물건 kind 'node'(id, to = 다음 칸들 쉼표). 칸 종류는 판마다 게임이 섞는다.
# 칸과 칸 사이 길은 가로(gx) 먼저, 그다음 세로(gy)로 꺾은선 — 게임이 리에트를 같은 모서리로 걷게 한다(IsoField.Tower).

TOWER_LAYOUTS = {
    'tower_a': ({'start': (24, 24), 'a1': (13, 25), 'a2': (19, 19), 'a3': (25, 13), 'b1': (10, 18), 'b2': (18, 10), 'stairs': (6, 6)},
                {'start': 'a1,a2,a3', 'a1': 'b1', 'a2': 'b1,b2', 'a3': 'b2', 'b1': 'stairs', 'b2': 'stairs'}),
    'tower_b': ({'start': (24, 24), 'a1': (15, 23), 'a2': (23, 15), 'b1': (9, 18), 'b2': (14, 14), 'b3': (18, 9), 'stairs': (6, 6)},
                {'start': 'a1,a2', 'a1': 'b1,b2', 'a2': 'b2,b3', 'b1': 'stairs', 'b2': 'stairs', 'b3': 'stairs'}),
    'tower_c': ({'start': (24, 24), 'a1': (16, 24), 'a2': (24, 16), 'b1': (11, 19), 'b2': (19, 11), 'c1': (6, 14), 'c2': (14, 6), 'stairs': (5, 5)},
                {'start': 'a1,a2', 'a1': 'b1,b2', 'a2': 'b2', 'b1': 'c1', 'b2': 'c1,c2', 'c1': 'stairs', 'c2': 'stairs'}),
    'tower_boss': ({'start': (22, 22), 'boss': (14, 14), 'stairs': (6, 6)},
                   {'start': 'boss', 'boss': 'stairs'}),
    # 12-09 사용자 "층마다 맵 타일이 너무 일정함 → 샘플 맵 4~5가지": 갈래 모양 둘 더
    # d = 3단 마름모(바깥 길은 멀리 돌고 가운데는 곧장) · e = 첫 갈래 넷이 둘로 모였다가 계단으로
    'tower_d': ({'start': (25, 25), 'a1': (25, 17), 'a2': (17, 25), 'b1': (25, 9), 'b2': (17, 17), 'b3': (9, 25), 'c1': (15, 7), 'c2': (7, 15), 'stairs': (6, 6)},
                {'start': 'a1,a2', 'a1': 'b1,b2', 'a2': 'b2,b3', 'b1': 'c1', 'b2': 'c1,c2', 'b3': 'c2', 'c1': 'stairs', 'c2': 'stairs'}),
    'tower_e': ({'start': (24, 24), 'a1': (11, 25), 'a2': (17, 21), 'a3': (21, 17), 'a4': (25, 11), 'b1': (9, 15), 'b2': (15, 9), 'stairs': (6, 6)},
                {'start': 'a1,a2,a3,a4', 'a1': 'b1', 'a2': 'b1', 'a3': 'b2', 'a4': 'b2', 'b1': 'stairs', 'b2': 'stairs'}),
}


def tower_water(m, feat, nodes, path):
    """지형 특징(12-09): brook = 오른쪽 위 → 왼쪽 아래로 굽이치는 개울(길과 만나면 돌다리) · pond = 길에서 먼 곳의 연못.
    칸 둘레 빈터와 칸 자리는 물로 덮지 않는다."""
    road = set(ROAD + path)
    near_node = {(x + dx, y + dy) for (x, y) in nodes.values() for dx in range(-2, 3) for dy in range(-2, 3)}
    cells = set()
    if feat == 'brook':
        # 갈래 첫 단과 둘째 단 사이(x + y ≈ s0)를 가로지른다
        a = [x + y for k, (x, y) in nodes.items() if k.startswith('a')]
        b = [x + y for k, (x, y) in nodes.items() if k.startswith('b')]
        s0 = (min(a) + max(b)) // 2 if a and b else 30
        for y in range(m.h):
            for x in range(m.w):
                wig = 1.6 * math.sin((x - y) / 3.3 + m.seed)
                if s0 - 1.5 <= x + y + wig < s0 + 1.6:   # 대각선 띠 3칸 폭(1칸이면 계단처럼 끊겨 보임)
                    cells.add((x, y))
    elif feat == 'pond':
        roads = {(x, y) for y in range(m.h) for x in range(m.w) if m.g[y][x] in road}
        busy = roads | near_node
        best, bd = None, 0
        for cy in range(4, m.h - 4):
            for cx in range(4, m.w - 4):
                d = min(abs(cx - x) + abs(cy - y) for (x, y) in busy)
                if d > bd:
                    best, bd = (cx, cy), d
        if best and bd >= 4:
            r = min(4.5, bd - 1.5)
            for y in range(m.h):
                for x in range(m.w):
                    n = vnoise(x, y, m.seed + 5, 2.2) - 0.5
                    if ((x - best[0]) / r) ** 2 + ((y - best[1]) / (r * 0.8)) ** 2 < 1.0 + 0.6 * n:
                        cells.add((x, y))
    water = set()
    for (x, y) in cells:
        if not m.inside(x, y) or (x, y) in near_node:
            continue
        c = m.g[y][x]
        if c in road:
            # 길 방향을 보고 다리(gx 쪽 = b, gy 쪽 = h)
            gx = any(m.inside(x + d, y) and m.g[y][x + d] in road | {'b', 'h'} for d in (-1, 1))
            m.put(x, y, 'b' if gx else 'h')
        else:
            m.put(x, y, '~')
            water.add((x, y))
    # 물가 둘레에 바위·고사리
    shore = {(x + dx, y + dy) for (x, y) in water for dx in (-1, 0, 1) for dy in (-1, 0, 1)} - water
    shore = {p for p in shore if m.inside(*p) and m.g[p[1]][p[0]] in GROUND and p not in near_node}
    m.edge_props(shore, [('iso_rock', True), ('iso_fern', False), ('iso_stone', False)], p=0.18)
    return len(water)


def tower(name, seed, layout=None, ruin=False, red=False, feat=None, mirror=False):
    """ruin=True: 16~19층 벽화 계단(09 ⚑5 A) — 같은 갈래 틀, 판석 길·빈터 + 무너진 기둥·잔해.
    red=True: 11~14층 뿌리 길(09 ⚑5 A) — 숲 갈래 틀 그대로 + 붉은 잎(붉은 나무·뿌리).
    12-09 지형 특징 feat: brook(개울+돌다리) · pond(연못) · meadow(꽃밭·나무 드묾) · grove(빽빽한 숲 + 흙길). mirror = 갈래를 gx↔gy로 뒤집음."""
    nodes, nexts = TOWER_LAYOUTS[layout or name]
    if mirror:
        nodes = {k: (y, x) for k, (x, y) in nodes.items()}
    m = Map(name, 30, 30, 'tower_area', seed=seed)
    m.edge = 'fog'
    path = 'o' if ruin else 'd' if feat == 'grove' else '='
    for a, tos in nexts.items():
        for b in tos.split(','):
            m.road([nodes[a], nodes[b]], path, 1)
    for nid, (x, y) in nodes.items():
        m.blob(x, y, 1.6, 1.6, 'o' if ruin else ',', rough=0.3, salt=x * 7 + y)   # 칸 둘레 빈터(숲 = 꽃 핀 풀 · 유적 = 판석)
        m.put(x, y, path)
        m.obj('node', x, y, id=nid, to=nexts.get(nid, ''), block=False)
    sx, sy = nodes['start']
    m.put(sx, sy, 'S')
    tx, ty = nodes['stairs']
    m.obj('prop', tx - 1, ty - 1, art='iso_tower_stairs', alt='iso_ruin_arch')   # 위층 계단(그림이 오기 전엔 돌 아치)
    if ruin:
        m.obj('prop', tx + 1, ty - 1, art='iso_col_pillar', alt='iso_pillar')       # 계단 양옆 기둥
        m.obj('prop', tx - 1, ty + 1, art='iso_col_pillar_broken', alt='iso_pillar')
    if feat in ('brook', 'pond'):
        tower_water(m, feat, nodes, path)
    m.pad(FOREST_PAD)
    if ruin:
        m.scatter(tree=0.16, margin=1, scale=5.0,
                  props=[('iso_ruin_blocks', 'iso_rock', 0.04, True), ('iso_ruin_pillar', 'iso_pillar', 0.03, True), ('iso_col_pillar_broken', 'iso_pillar', 0.02, True),
                         ('iso_rubble', 'iso_ruin_blocks', 0.03, False), ('iso_root', 'iso_log', 0.03, False), ('iso_tree_red', 'iso_tree', 0.03, True),
                         ('iso_fir', 'iso_tree', 0.03, True), ('iso_fern', 'iso_bush', 0.04, False), ('iso_deadtree', 'iso_tree', 0.02, True)])
    elif red:
        m.scatter(tree=0.22, margin=1, scale=5.0,
                  props=[('iso_tree_red', 'iso_tree', 0.08, True), ('iso_fir', 'iso_tree', 0.02, True), ('iso_root', 'iso_log', 0.03, False),
                         ('iso_fern', 'iso_bush', 0.04, False), ('iso_bush', 'iso_bush', 0.03, False), ('iso_mushrooms', 'iso_bush', 0.02, False),
                         ('iso_rock', 'iso_rock', 0.02, True), ('iso_deadtree', 'iso_tree', 0.01, True)])
    elif feat == 'meadow':   # 꽃밭: 나무는 드문드문, 꽃 핀 풀이 넓게
        m.scatter(tree=0.10, margin=1, scale=6.0,
                  props=[('iso_flowerbush', 'iso_bush', 0.05, False), ('iso_rock', 'iso_rock', 0.03, True), ('iso_young_tree', 'iso_tree', 0.03, True),
                         ('iso_stump', 'iso_log', 0.02, False), ('iso_fern', 'iso_bush', 0.02, False)])
        for y in range(m.h):
            for x in range(m.w):
                if m.g[y][x] == '.' and vnoise(x, y, m.seed + 3, 3.0) > 0.45:
                    m.g[y][x] = ','
    elif feat == 'grove':    # 빽빽한 숲: 나무 많고 흙길
        m.scatter(tree=0.42, margin=1, scale=4.0,
                  props=[('iso_fir', 'iso_tree', 0.08, True), ('iso_deadtree', 'iso_tree', 0.03, True), ('iso_log', 'iso_log', 0.03, False),
                         ('iso_mushrooms', 'iso_bush', 0.04, False), ('iso_fern', 'iso_bush', 0.05, False), ('iso_stump', 'iso_log', 0.02, False)])
    else:
        m.scatter(tree=0.26, margin=1, scale=5.0,
                  props=[('iso_fir', 'iso_tree', 0.06, True), ('iso_fern', 'iso_bush', 0.05, False), ('iso_bush', 'iso_bush', 0.04, False),
                         ('iso_young_tree', 'iso_tree', 0.03, True), ('iso_rock', 'iso_rock', 0.02, True), ('iso_mushrooms', 'iso_bush', 0.02, False),
                         ('iso_tree_red', 'iso_tree', 0.01, True), ('iso_deadtree', 'iso_tree', 0.02, True)])
    return m


def tower_a(): return tower('tower_a', 101)
def tower_b(): return tower('tower_b', 103)
def tower_c(): return tower('tower_c', 107)
def tower_boss(): return tower('tower_boss', 109)
def tower_ruin_a(): return tower('tower_ruin_a', 201, 'tower_a', ruin=True)
def tower_ruin_b(): return tower('tower_ruin_b', 203, 'tower_b', ruin=True)
def tower_ruin_c(): return tower('tower_ruin_c', 207, 'tower_c', ruin=True)
def tower_red_a(): return tower('tower_red_a', 301, 'tower_a', red=True)
def tower_red_b(): return tower('tower_red_b', 303, 'tower_b', red=True)
def tower_red_c(): return tower('tower_red_c', 307, 'tower_c', red=True)
# 12-09 새 틀: 숲 d(개울) · e(연못 + 꽃밭 아님: 연못) · f(꽃밭, a 뒤집음) · g(빽빽한 숲 + 흙길, b 뒤집음) / 뿌리 길 d · e / 벽화 계단 d · e
def tower_d(): return tower('tower_d', 111, 'tower_d', feat='brook')
def tower_e(): return tower('tower_e', 113, 'tower_e', feat='pond')
def tower_f(): return tower('tower_f', 115, 'tower_a', feat='meadow', mirror=True)
def tower_g(): return tower('tower_g', 117, 'tower_b', feat='grove', mirror=True)
def tower_red_d(): return tower('tower_red_d', 311, 'tower_d', red=True, feat='brook')
def tower_red_e(): return tower('tower_red_e', 313, 'tower_e', red=True, feat='pond')
def tower_ruin_d(): return tower('tower_ruin_d', 211, 'tower_d', ruin=True, feat='brook')
def tower_ruin_e(): return tower('tower_ruin_e', 213, 'tower_e', ruin=True, feat='pond', mirror=True)


def tower_redtree():
    """15층 붉은 나무(09 ⚑5 A): red_tree 지도를 보스 틀로 — 시작(남) → 우두머리(나무를 보고 선 것들) → 계단 = 가운데 뿌리 아래 돌문."""
    m = Map('tower_redtree', 40, 36, 'tower_area', seed=73)
    m.edge = 'fog'
    nodes = {'start': (20, 33), 'boss': (16, 24), 'stairs': (20, 19)}
    nexts = {'start': 'boss', 'boss': 'stairs'}
    m.blob(20, 15, 9.5, 8.5, ',', rough=0.25, salt=3)                       # 나무 둘레 붉은 잎이 깔린 빈터
    m.blob(20, 14, 2.6, 2.2, 'R', rough=0.1, salt=1)                        # 붉은 나무 줄기(못 감)
    m.road([nodes['start'], nodes['boss']], '=', 1)
    m.road([nodes['boss'], nodes['stairs']], '=', 1)
    for nid, (x, y) in nodes.items():
        m.put(x, y, '=')
        m.obj('node', x, y, id=nid, to=nexts.get(nid, ''), block=False)
    m.put(20, 33, 'S')
    for x, y in ((25, 14), (26, 15), (14, 14), (13, 15), (20, 9), (19, 8)):
        m.obj('prop', x, y, art='iso_root', alt='iso_log')
    for x, y in ((27, 14), (12, 14), (21, 8)):                                # 뿌리 문양 셋(12·13·14층에서 본 것)
        m.obj('prop', x, y, art='iso_root_rune', alt='iso_rock')
    m.obj('prop', 20, 18, art='iso_stone_door', alt='iso_ruin_arch')         # 뿌리 아래 돌문 = 16층 계단
    m.pad(FOREST_PAD)
    m.scatter(tree=0.20, margin=1, scale=6.0,
              props=[('iso_fir', 'iso_tree', 0.05, True), ('iso_fern', 'iso_bush', 0.05, False), ('iso_bush', 'iso_bush', 0.03, False),
                     ('iso_tree_red', 'iso_tree', 0.03, True), ('iso_rock', 'iso_rock', 0.02, True), ('iso_mushrooms', 'iso_bush', 0.02, False)])
    return m


def tower_yard():
    """20층 마당(09 ⚑5 A): ruin_yard 방을 보스 틀로 — 들어온 문(남) → 가운데 문지기 석상 → 안쪽 작은 문(빈 제단). 나가는 문은 없음."""
    w = h = 10
    m = Map('tower_yard', w + 1, h + 1, 'tower_area', 89)
    m.edge = 'indoor'
    m.room = {'floor': 'floor_stone', 'wall': 'wall_stone', 'roomW': w, 'roomH': h}
    m.g = [[' '] * (w + 1) for _ in range(h + 1)]
    for y in range(h):
        for x in range(w):
            m.put(x, y, 'f', keep=False)
    m.put(5, 10, 'f')
    nodes = {'start': (5, 9), 'boss': (5, 5), 'stairs': (5, 1)}
    nexts = {'start': 'boss', 'boss': 'stairs'}
    for nid, (x, y) in nodes.items():
        m.obj('node', x, y, id=nid, to=nexts.get(nid, ''), block=False)
    m.put(5, 9, 'S')
    for x, y in ((0, 1), (1, 0), (9, 1), (0, 5), (9, 6)):
        m.obj('prop', x, y, art='iso_root', alt='iso_log')
    m.obj('prop', 5, 0, art='iso_ruin_arch', alt='iso_ruin_blocks')          # 안쪽 작은 문(빈 제단)
    return m


for build in (mornhill, start_forest, riet_home, guild_hall, guild_office, forest_north, old_colonnade, woodcutter_hut, vine_hollow, goblin_village, inn_cellar,
              root_path, red_tree, ruin_stair, ruin_mural, ruin_yard, ruin_altar, tower_a, tower_b, tower_c, tower_boss,
              tower_ruin_a, tower_ruin_b, tower_ruin_c, tower_red_a, tower_red_b, tower_red_c, tower_redtree, tower_yard,
              tower_d, tower_e, tower_f, tower_g, tower_red_d, tower_red_e, tower_ruin_d, tower_ruin_e):
    build().write()
out.flush()
