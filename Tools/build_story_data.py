# -*- coding: utf-8 -*-
"""Docs/STORY/04_ch1_script.md 의 표 → Assets/Resources/Story/ch1.json

대본(스토리 세션 소유)을 게임 데이터로 옮긴다. 대본을 고친 뒤 다시 실행하면 된다:
    python Tools/build_story_data.py
규칙: 첫 칸이 `ch1_...` id 인 표 줄만 읽는다. 표 머리의 "화자" 칸이 있으면 화자, 없으면 해설(화자 없음).
줄 앞의 "(리에트)" 는 화자 리에트로 바꾼다. "문구" 칸 하나짜리 표는 " / " 로 줄을 나눈다.
"""
import io, json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Docs', 'STORY', '04_ch1_script.md')
DST = os.path.join(ROOT, 'Assets', 'Resources', 'Story', 'ch1.json')
MAX_COLS = 28


def cells(line):
    return [c.strip() for c in line.strip().strip('|').split('|')]


def main():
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
        m = re.match(r'^`(ch1_[a-z0-9_]+)`$', row[0])
        if not m:
            continue
        lid = m.group(1)
        col = {name: (row[i] if i < len(row) else '') for i, name in enumerate(header)}
        who = col.get('화자', '')
        if who.startswith('('):
            who = ''  # (화면) 같은 표시
        if '줄1' in col:
            text = [col.get('줄1', ''), col.get('줄2', ''), col.get('줄3', '')]
        elif '이름' in col:
            text = [col.get('이름', ''), col.get('부제', '')]  # 지역 이름 표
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

    # 대본 비고에만 있는 한 줄
    lines_out.append({'id': 'ch1_look_board_old_r', 'who': '리에트', 't': ['매일 보는 거야.']})

    ids = [l['id'] for l in lines_out]
    dup = sorted({i for i in ids if ids.count(i) > 1})
    os.makedirs(os.path.dirname(DST), exist_ok=True)
    with io.open(DST, 'w', encoding='utf-8', newline='\n') as f:
        json.dump({'lines': lines_out}, f, ensure_ascii=False, indent=1)
        f.write('\n')
    out = io.TextIOWrapper(sys.stdout.buffer, encoding='utf-8')
    out.write('lines %d -> %s\n' % (len(lines_out), DST))
    for d in dup:
        out.write('DUPLICATE %s\n' % d)
    for p in problems:
        out.write('TOO LONG %s (%d) %s\n' % p)
    out.flush()


if __name__ == '__main__':
    main()
