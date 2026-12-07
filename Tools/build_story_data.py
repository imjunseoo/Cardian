# -*- coding: utf-8 -*-
"""Docs/STORY/04_ch1_script.md 의 표 → Assets/Resources/Story/ch1.json

대본(스토리 세션 소유)을 게임 데이터로 옮긴다. 대본을 고친 뒤 다시 실행하면 된다:
    python Tools/build_story_data.py
규칙: 첫 칸이 `ch1_...`(대사·문구) 또는 `item_...`(스토리 아이템: 이름 / 한 줄 설명) id 인 표 줄만 읽는다.
비고 칸이 "3줄: …"로 시작하면 그 문장을 셋째 줄로 붙인다(조사 문구 3줄 허용). 표 머리의 "화자" 칸이 있으면 화자, 없으면 해설(화자 없음).
줄 앞의 "(리에트)" 는 화자 리에트로 바꾼다. "문구" 칸 하나짜리 표는 " / " 로 줄을 나눈다.
"""
import io, json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
# (대본, 게임 데이터) 쌍. 게임은 Resources/Story 의 모든 json을 읽어 id로 찾는다(뒤 파일이 같은 id를 덮어씀).
BOOKS = [('04_ch1_script.md', 'ch1.json'), ('06_ch2_script.md', 'ch2.json'), ('07_ch3_script.md', 'ch3.json'),
         ('08_tower_ch1_script.md', 'tower1.json'), ('09_tower_ch2_script.md', 'tower2.json')]  # 탑 출근판 1장(11-30): 04의 같은 id를 덮어씀(Resources는 이름순이라 tower1이 맨 뒤)
MAX_COLS = 28


def cells(line):
    return [c.strip() for c in line.strip().strip('|').split('|')]


def build(src_name, dst_name, out):
    SRC = os.path.join(ROOT, 'Docs', 'STORY', src_name)
    DST = os.path.join(ROOT, 'Assets', 'Resources', 'Story', dst_name)
    if not os.path.exists(SRC):
        return
    lines_out, header, problems = [], None, []
    for raw in io.open(SRC, encoding='utf-8'):
        s = raw.rstrip('\n')
        if not s.startswith('|'):
            header = None
            continue
        row = cells(s)
        if set(''.join(row)) <= set('-: '):
            continue
        if header is None:
            header = row
            continue
        m = re.match(r'^`((?:ch\d+|item|tut|sq\d*|home|shop|furn|enemy|menu)_[a-z0-9_]+)`$', row[0])
        if not m:
            continue
        lid = m.group(1)
        col = {name: (row[i] if i < len(row) else '') for i, name in enumerate(header)}
        who = col.get('화자', '')
        if who.startswith('('):
            who = ''  # (화면) 같은 표시
        if '줄1' in col:
            text = [col.get('줄1', ''), col.get('줄2', ''), col.get('줄3', '')]
            m3 = re.match(r'^3줄:\s*(.+?)\s*(?:\(|$)', col.get('비고', ''))
            if m3 and not text[2]:
                text[2] = m3.group(1)
        elif '제목' in col and '본문1' in col:
            # 버릇 설명 표(제목 / 본문1 / 본문2)
            text = [col.get('제목', ''), col.get('본문1', ''), col.get('본문2', '')]
        elif any(k.startswith('이름') for k in col):
            # 지역 이름 표(이름 / 부제), 스토리 아이템·가구 표(이름 / 한 줄 설명), 적 이름 표(이름(전투·도감) / 도감 한 줄)
            name = next(col[k] for k in col if k.startswith('이름'))
            text = [name, col.get('부제', '') or next((col[k] for k in col if k.startswith('한 줄') or k.startswith('도감')), '')]
        else:
            body = next((col[k] for k in col if k.startswith('문구')), '')
            text = [t.strip() for t in body.split(' / ')]
        text = [t for t in text if t and t != '—']
        if text and text[0].startswith('(리에트)'):
            who, text[0] = '리에트', text[0][len('(리에트)'):].strip()
        if text and text[0].startswith('(') and text[0].endswith(')') and len(text) == 1 and '→' in text[0]:
            continue  # "(의뢰서 팝업 → 선택지)" 같은 연출 지시
        for t in text:
            if len(t) > MAX_COLS:
                problems.append((lid, len(t), t))
        lines_out.append({'id': lid, 'who': who, 't': text})

    # 화자가 표에 없는 한 줄(대본 7절 "그 밖의 문구")
    who_fix = {'ch1_defeat_return_1': '모아', 'ch1_deck_hint': '도윈'}
    for l in lines_out:
        if l['id'] in who_fix and not l['who']:
            l['who'] = who_fix[l['id']]

    # 대본 비고에만 있는 한 줄
    if dst_name == 'ch1.json':
        lines_out.append({'id': 'ch1_look_board_old_r', 'who': '리에트', 't': ['매일 보는 거야.']})

    ids = [l['id'] for l in lines_out]
    dup = sorted({i for i in ids if ids.count(i) > 1})
    os.makedirs(os.path.dirname(DST), exist_ok=True)
    with io.open(DST, 'w', encoding='utf-8', newline='\n') as f:
        json.dump({'lines': lines_out}, f, ensure_ascii=False, indent=1)
        f.write('\n')
    out.write('lines %d -> %s\n' % (len(lines_out), DST))
    for d in dup:
        out.write('DUPLICATE %s\n' % d)
    for p in problems:
        out.write('TOO LONG %s (%d) %s\n' % p)


def main():
    out = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
    for src_name, dst_name in BOOKS:
        build(src_name, dst_name, out)
    out.flush()


if __name__ == '__main__':
    main()
