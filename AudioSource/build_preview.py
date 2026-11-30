"""Build AudioSource/preview.html from the files in Assets/Audio + report/metrics.json + build/sfx_meta.json.

Open the page directly from disk (file://) - plain <audio> elements, no server needed. Nothing plays until you click.
"""
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
AUD = ROOT / "Assets" / "Audio"
STAGES = ("ch3", "cards")  # build/<folder>/: 후보(사용자 검수 전, Assets에 없음) — 3장 · 새 카드

# recommended mixer group levels (dB) - mirrored in Docs/SOUND_LOG.md
GROUPS = {"BGM": -8, "SFX": 0, "Ambient": -6}

LONG_DESC = {
    "bgm_forest_battle": ("시작의 숲 전투", "126 BPM · A단조 · 40마디(76.19초) 루프. 인트로(류트 오스티나토·타이코·태엽 틱) → A 플루트 테마 → "
                          "B 피들 + 호른 + 현악 스타카토 질주(3+3+2) → C 브리지(A 도리안: 벨·하프·태엽 째깍, 하프타임) → "
                          "A2 플루트·피들 옥타브 + 호른 대선율 → 턴어라운드 F-G-E-E → 처음(Am)으로."),
    "amb_forest": ("숲 앰비언스", "60초 루프. 돌풍 따라 흔들리는 나뭇잎 바람 + 먼 시냇물 + 새(지저귐 10·휘파람 5·멧비둘기풍 2음) + "
                   "나무 삐걱임 2번 + 28초쯤 먼 마을 시계탑(톱니 '덜컥' + 종 두 번)."),
    "bgm_village": ("모른힐(마을)", ""),
    "bgm_forest_field": ("시작의 숲(필드)", ""),
    "bgm_home": ("리에트의 집", ""),
    "bgm_dream": ("꿈", ""),
    "bgm_title": ("타이틀", ""),
    "bgm_ruin_field": ("옛 회랑(2장)", ""),
    "bgm_boss": ("보스 녹슨 이빨(2장)", ""),
    "bgm_red_tree": ("붉은 나무(3장 필드)", ""),
    "bgm_ruin_inner": ("유적 안(3장)", ""),
    "bgm_statue": ("문지기 석상전(3장 보스)", ""),
    "bgm_altar": ("빈 제단·3장 끝", ""),
    "amb_ruin": ("유적 안 앰비언스", ""),
    "amb_red_tree": ("붉은 나무 앰비언스", ""),
}
LOOPS = {"bgm_forest_battle", "amb_forest", "bgm_village", "bgm_forest_field", "bgm_home", "bgm_dream", "bgm_title",
         "bgm_ruin_field", "bgm_boss", "bgm_red_tree", "bgm_ruin_inner", "bgm_statue", "bgm_altar", "amb_ruin", "amb_red_tree"}


PREV = HERE / "build" / "backup" / "cc0_v1_2026-11-24"  # in-game set before the v2 "더 강렬하게" pass


def prev_of(f):
    """relative path of the v1 backup of an in-game file, only when the file has changed since"""
    p = PREV / f.parent.name / f.name
    if not p.exists() or p.read_bytes() == f.read_bytes():
        return None
    return str(p.relative_to(HERE)).replace("\\", "/")


def main():
    metrics = json.loads((HERE / "report" / "metrics.json").read_text(encoding="utf-8"))
    for st in STAGES:  # staged candidates (analyze.py --dir build/<folder>)
        sm = HERE / "report" / st / "metrics.json"
        if sm.exists():
            metrics.update(json.loads(sm.read_text(encoding="utf-8")))
    sfx_meta = json.loads((HERE / "build" / "sfx_meta.json").read_text(encoding="utf-8"))
    ca = HERE / "build" / "cc0_assets.json"  # in-game files made from CC0 sources (cc0_assets.py)
    game_meta = json.loads(ca.read_text(encoding="utf-8")) if ca.exists() else {}
    items = []
    stage_of = {f: st for st in STAGES for f in (HERE / "build" / st).rglob("*")
                if not (AUD / f.parent.name / f.name).exists()}  # already moved into the game -> show only the game file
    staged = sorted(stage_of)
    for f in sorted(AUD.rglob("*")) + staged:
        if f.suffix.lower() not in (".wav", ".ogg"):
            continue
        name = f.stem
        cat = "Ambient" if name.startswith("amb_") else f.parent.name
        m = metrics.get(name, {})
        synth_desc = sfx_meta.get(name, {}).get("desc", "") if cat == "SFX" else LONG_DESC.get(name, ("", ""))[1]
        title = "" if cat == "SFX" else LONG_DESC.get(name, ("", ""))[0]
        g = game_meta.get(name)
        synth = HERE / "build" / "synth" / f.parent.name / f.name
        items.append({
            "name": name, "cat": cat, "src": "../" + str(f.relative_to(ROOT)).replace("\\", "/"), "stage": stage_of.get(f),
            "title": title, "desc": g["desc"] if g else synth_desc, "loop": name in LOOPS,
            "credits": g["credits"] if g else [], "lpf": g.get("lpf") if g else None,
            "synth": ("build/synth/" + f.parent.name + "/" + f.name) if synth.exists() else None,
            "prev": prev_of(f) if (g and "(v2" in g.get("desc", "")) else None,  # only sounds reworked in v2
            "synth_desc": synth_desc,
            "dur": m.get("dur_s"), "tp": m.get("true_peak_dbtp"), "lufs_i": m.get("lufs_i"),
            "lufs_m": m.get("lufs_m_max"), "ch": m.get("channels"), "hi": m.get("high5k-10k"),
        })
    order = lambda n: game_meta.get(n, {}).get("order", sfx_meta.get(n, {}).get("order", 999))  # noqa: E731
    items.sort(key=lambda d: (d["cat"] != "SFX", order(d["name"]), d["name"]))
    reports = sorted(p.name for p in (HERE / "report").glob("*.png"))
    cj = HERE / "build" / "cc0" / "compare" / "compare.json"
    cc0 = json.loads(cj.read_text(encoding="utf-8")) if cj.exists() else {}
    html = TEMPLATE.replace("__DATA__", json.dumps(items, ensure_ascii=False)) \
        .replace("__CC0__", json.dumps(cc0, ensure_ascii=False)) \
        .replace("__GROUPS__", json.dumps(GROUPS)) \
        .replace("__REPORTS__", json.dumps(reports))
    bc = HERE / "bgm_candidates.json"  # chiptune BGM candidates (links only, not downloaded)
    html = html.replace("__BGMCAND__", bc.read_text(encoding="utf-8") if bc.exists() else "null")
    (HERE / "preview.html").write_text(html, encoding="utf-8")
    print("preview.html:", len(items), "sounds")


TEMPLATE = r"""<!doctype html>
<html lang="ko">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Cardian 사운드</title>
<style>
:root{
  --bg:#141a26; --panel:#1c2433; --panel2:#243046; --line:#33415c; --text:#e6ecf5; --muted:#9aa7bd;
  --silver:#b8d4ee; --mint:#5fd6c0; --rose:#e88aa8; --red:#e05a4f; --gold:#f0c46a;
}
@media (prefers-color-scheme: light){
  :root:not([data-theme="dark"]){
    --bg:#eef2f7; --panel:#ffffff; --panel2:#e6ecf4; --line:#c8d2e2; --text:#1c2433; --muted:#5a6880;
    --silver:#2f5f8f; --mint:#137a68; --rose:#a8456a; --red:#a3322a; --gold:#8a5f10;
  }
}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--text);font:14px/1.5 "Segoe UI","Malgun Gothic",system-ui,sans-serif}
header{padding:20px 16px 8px;max-width:1120px;margin:auto}
h1{margin:0;font-size:22px;letter-spacing:.3px}
h1 small{color:var(--muted);font-weight:400;font-size:13px;margin-left:8px}
.lead{color:var(--muted);margin:6px 0 0}
main{max-width:1120px;margin:auto;padding:0 16px 40px}
.bar{position:sticky;top:0;z-index:5;background:var(--bg);border-bottom:1px solid var(--line);padding:10px 0;display:flex;flex-wrap:wrap;gap:10px 18px;align-items:center}
.bar label{display:flex;gap:6px;align-items:center;color:var(--muted);font-size:13px}
.bar input[type=range]{width:110px;accent-color:var(--mint)}
.bar output{min-width:44px;color:var(--text);font-variant-numeric:tabular-nums}
button{font:inherit;border:1px solid var(--line);background:var(--panel2);color:var(--text);border-radius:6px;padding:5px 10px;cursor:pointer}
button:hover{border-color:var(--mint)}
button.on{background:var(--mint);color:#0e1a1a;border-color:var(--mint)}
button.stop{border-color:var(--red);color:var(--red)}
h2{font-size:16px;margin:26px 0 8px;display:flex;gap:10px;align-items:baseline;flex-wrap:wrap}
h2 span{color:var(--muted);font-size:12px;font-weight:400}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(320px,1fr));gap:10px}
.card{background:var(--panel);border:1px solid var(--line);border-radius:8px;padding:10px 12px;display:flex;flex-direction:column;gap:6px}
.card.playing{border-color:var(--mint)}
.row{display:flex;gap:8px;align-items:center;flex-wrap:wrap}
.name{font-family:Consolas,monospace;font-size:13px;font-weight:600;word-break:break-all}
.tag{font-size:11px;padding:1px 6px;border-radius:10px;border:1px solid var(--line);color:var(--muted)}
.tag.loop{color:var(--mint);border-color:var(--mint)}
.desc{color:var(--muted);font-size:12.5px}
.meta{font-size:11.5px;color:var(--muted);font-variant-numeric:tabular-nums}
.tests{display:grid;grid-template-columns:repeat(auto-fill,minmax(300px,1fr));gap:10px}
.test{background:var(--panel2);border:1px dashed var(--line);border-radius:8px;padding:10px 12px}
.test p{margin:4px 0 8px;color:var(--muted);font-size:12.5px}
.test .row button{min-width:64px}
.ladder{display:flex;gap:4px;align-items:flex-end;height:46px;margin:6px 0 8px}
.ladder i{flex:1;background:var(--line);border-radius:3px 3px 0 0;transition:background .08s}
.ladder i.hit{background:var(--gold)}
.ladder i.win{background:var(--mint)}
.ladder i.fail{background:var(--red)}
.log{font:12px Consolas,monospace;color:var(--muted);min-height:18px}
progress{width:100%;height:6px;accent-color:var(--mint)}
.setsel{display:flex;gap:4px;align-items:center;color:var(--muted);font-size:13px;flex-wrap:wrap}
.setsel button{padding:3px 8px;font-size:12.5px}
.ab{display:flex;flex-direction:column;gap:5px}
.ab .opt{display:flex;gap:8px;align-items:baseline;font-size:12px;color:var(--muted)}
.ab .opt button{min-width:52px;padding:3px 8px;flex:none}
.ab .opt a{color:var(--silver)}
.warn{color:var(--rose)}
.reports{display:grid;grid-template-columns:repeat(auto-fill,minmax(260px,1fr));gap:10px}
.reports a{display:block;background:var(--panel);border:1px solid var(--line);border-radius:8px;padding:6px;color:var(--muted);font-size:12px;text-decoration:none}
.reports img{width:100%;display:block;border-radius:4px;margin-bottom:4px;background:#000}
</style>
</head>
<body>
<header>
  <h1>Cardian — 사운드 미리듣기 <small>게임 파일 = CC0(Kenney·OpenGameArt) · 합성 버전은 비교용 · 44.1kHz 16-bit</small></h1>
  <p class="lead">아무것도 자동으로 재생되지 않습니다. <b>버튼을 눌러야</b> 소리가 납니다. 볼륨은 <b>권장 믹서 그룹 값</b>(BGM −8 dB, 앰비언스 −6 dB, SFX 0 dB)으로 시작합니다.
  위쪽 <b>전투 시뮬레이션</b>은 FX_LOG 타이밍대로 소리를 이어 붙여 들려줍니다.</p>
</header>
<main>
  <div class="bar">
    <label>BGM <input type="range" min="-30" max="6" step="1" data-g="BGM"><output></output></label>
    <label>SFX <input type="range" min="-30" max="6" step="1" data-g="SFX"><output></output></label>
    <label>앰비언스 <input type="range" min="-30" max="6" step="1" data-g="Ambient"><output></output></label>
    <button class="stop" id="stopAll">■ 전부 정지</button>
    <span class="setsel" id="setsel" title="전투 시뮬레이션·인게임 믹스에 쓸 소리 세트">소리 세트:
      <button data-set="0" class="on">게임(지금, CC0 강화판)</button><button data-set="p">강화 전(CC0 v1)</button><button data-set="s">합성(처음 버전)</button><button data-set="1">CC0 후보1</button><button data-set="2">CC0 후보2</button><button data-set="3">CC0 후보3</button><button data-set="4">CC0 후보4</button></span>
  </div>

  <h2>전투 시뮬레이션 <span>실제 게임 순서·타이밍(Docs/FX_LOG.md)으로 겹쳐 듣기</span></h2>
  <div class="tests">
    <div class="test"><b>① 카드 배치 → 전투 개시</b><p>덱 섞기 → 손패 6장 뽑기(한 장씩 75ms) → 카드 3장 집어서 칸에 꽂기(하나는 되돌렸다 다시) → 개시.</p>
      <div class="row"><button data-seq="plan">▶ 재생</button></div></div>
    <div class="test"><b>② 내 공격 턴</b><p>1칸 베기 → 2칸 사슬 찌르기(던지기·대시·2회 타격) → 3칸 마력 베기(모으기 → 검기 발사 → 명중 폭발) → 쓴 카드 3장 버린 더미로. 칸 발동 120ms 뒤 동작 시작.</p>
      <div class="row"><button data-seq="attack">▶ 재생</button><button data-seq="buffturn">강화·막기·약 턴</button></div></div>
    <div class="test"><b>③ 패링 경합 — 성공</b><p>적 공격 → 패링 '캉' → 키 N개(약 0.35초 간격) → 마지막 키에서 성공음이 터짐 → 반격. 키마다 칼 소리가 온음씩 높아지고 마지막에 성공음이 터짐. 맨 위 "소리 세트"를 합성으로 바꾸면 이전 합성 사다리(A4→G5→A5 해결).</p>
      <div class="ladder" id="ladder"></div>
      <div class="row"><button data-seq="clash4">4키</button><button data-seq="clash5">5키</button><button data-seq="clash6">6키</button><button data-seq="ladder">키 소리만 1→6</button></div>
      <div class="log" id="clashlog"></div></div>
    <div class="test"><b>④ 패링 경합 — 실패 / 피격</b><p>2키 맞히고 3번째에서 틀림 → 실패음 → 150ms 뒤 피격. 또는 패링 없이 그대로 맞기.</p>
      <div class="row"><button data-seq="fail">경합 실패</button><button data-seq="hurt">패링 없이 피격</button></div></div>
    <div class="test"><b>⑤ 승리 / 패배</b><p>반격으로 마무리 → (적 소멸 뒤) 승리 징글. / 마지막 피격 → 패배 징글. BGM은 징글 전에 0.5초 페이드아웃.</p>
      <div class="row"><button data-seq="victory">승리</button><button data-seq="defeat">패배</button></div></div>
    <div class="test"><b>⑥ 인게임 믹스</b><p>BGM + 숲 앰비언스를 깔고, 배치 → 공격 → 적 공격(가끔 경합)을 반복합니다. 권장 그룹 볼륨 적용. 오래 들어도 피곤하지 않은지 확인해 주세요.</p>
      <div class="row"><button data-test="mix">▶ 시작</button></div></div>
    <div class="test"><b>⑦ 1장 필드 (신규)</b><p>마을: 모른힐 배경음 + 돌길 발소리 → 대사 글자음 → 의뢰 수락 → 덱 메뉴(빼기·넣기). /
      숲: 지역 이름 → 잔디 발소리 → 상자·은화 → <b>마주침 → 필드곡 0.4초 페이드아웃 → 전투곡</b> → 승리 → 의뢰 달성 → 필드곡 1.5초 페이드인. /
      보고: 길드에서 보고 + 은화.</p>
      <div class="row"><button data-seq="village">마을</button><button data-seq="forest">숲 → 전투 → 복귀</button><button data-seq="report">보고</button></div></div>
    <div class="test"><b>⑧ 꿈·집·가게 (신규)</b><p>첫 장면: 꿈 배경음 → 깨어남(꿈 1.2초 페이드아웃) → 집 배경음 2초 페이드인 → 문 열고 모른힐로. /
      꾸미기: 가구 집기 → 돌리기 ×2 → 못 놓는 칸 → 놓기 → 침대에서 쉬기. / 곁가지: 가게 사기·은화 모자람 → 숲 버섯 줍기 3번 → 곁가지 끝 → 전투 지목·안내 상자.</p>
      <div class="row"><button data-seq="dream">꿈 → 집 → 출근</button><button data-seq="decor">집 꾸미기</button><button data-seq="side">가게·줍기·지목</button></div></div>
    <div class="test"><b>⑨ 타이틀·1장 끝·2장 (신규)</b><p>타이틀: 타이틀 곡 + 메뉴 옮김·고름, 일시정지 열기/닫기. /
      1장 끝: 헬다가 걸어 나오는 발소리 → 장 끝 카드. / 무리 전투: 지목 → 베기 → 한 마리 쓰러짐 ×2 → 반격 → 승리. /
      2장: 옛 회랑 곡 + 투석 던지기·맞음 → 새 카드 → 룬 각인 → 보스 등장(회랑 곡 페이드아웃 → 보스 곡) → 큰 공격.</p>
      <div class="row"><button data-seq="title">타이틀·메뉴</button><button data-seq="ch1end">1장 끝</button><button data-seq="group">무리 전투</button><button data-seq="ch2">2장 회랑·보스</button></div></div>
    <div class="test"><b>⑩ 보스 2막·의뢰·가방 (신규 2026-11-27)</b><p>보스: 보스 곡 + 턱 톱니 감기(예고) → 큰 물기 → 패링 /
      투석 던지기 → 슬로 진입 → 칼로 쳐냄 / 경합 키 2번 → 틀린 키 / 보스 쓰러짐(보스 곡 1.5초 페이드아웃, 월드 슬로). /
      의뢰·가방: 대화 → '접수' 도장 → 탭 넘기기 ×3 → 장비 착용 → 할 수 없는 행동 → 탭.</p>
      <div class="row"><button data-seq="boss2">보스 2막</button><button data-seq="guildbag">의뢰·가방</button></div></div>
    <div class="test"><b>⑪ 3장 「붉은 나무 아래」 (후보, 검수용)</b><p>붉은 나무: 앰비언스 + 붉은 나무 곡, 발소리 → 뿌리 문양 셋이 켜짐 → 돌문 홈에 카드 → 돌문이 굴러 열림. /
      유적 안: 유적 곡 + 유적 앰비언스, 돌 계단 발소리 → 각인석 켜짐 → 벽화 읽기 ×2. /
      석상전: 석상 곡 + 깨어남 → 베기가 돌에 튕김 ×2 → 내려찍기(맞음) → 경합 키 3번 → 시험 통과 → 흘려받기 → 사슬 걸기 → 경합 → 시험 통과 → 금 번짐 → 0.5초 뒤 터짐(곡 1.5초 페이드아웃). /
      제단: 제단 곡(2.5초 페이드인).</p>
      <div class="row"><button data-seq="ch3tree">붉은 나무·돌문</button><button data-seq="ch3inner">유적 안</button><button data-seq="ch3statue">석상전</button><button data-seq="ch3altar">제단</button></div></div>
    <div class="test"><b>⑫ 새 카드 (게임에 들어감 · 2026-11-30)</b><p>연출 코드(BattleDirector) 시간 그대로, 소리는 원래 높이(pitch 1.0)로. 맞는 소리 = 기존 sfx_hit_enemy.
      일섬: 발도 자세 → 0.3초 '슥' → 0.28초 정적 → 늦게 터지는 베임. / 내려찍기: 뛰어오름 → 0.42초 착지. / 마력 폭발: 모으기 0.6초 → 방출 → 폭발(불발 버튼 따로). /
      별 가르기: 별빛 모으기 0.56초 → 검기 → 폭발. / 사슬 난무: 휘돌리기 → 베기 8연타(치명타 2번). / 표창 · 연막탄(→ 적 공격 빗나감) · 마름쇠 · 치명타.</p>
      <div class="row"><button data-seq="cFlash">일섬</button><button data-seq="cCrush">내려찍기</button><button data-seq="cMana">마력 폭발</button><button data-seq="cFizzle">불발</button>
        <button data-seq="cStar">별 가르기</button><button data-seq="cFrenzy">사슬 난무</button><button data-seq="cShuriken">표창</button><button data-seq="cSmoke">연막탄·빗나감</button>
        <button data-seq="cCaltrops">마름쇠</button><button data-seq="cCrit">치명타</button><button data-seq="cAll">전투곡 위에 차례로</button></div></div>
  </div>

  <h2>CC0 비교 <span>게임 = 지금 Assets에 들어간 것(CC0 가공) · 합성 = 이전 우리 합성 · B = CC0 후보 원음(같은 크기로 맞춤, 효과음은 모노) · 고음 = 5–10 kHz 에너지 비율(낮을수록 부드러움, 귀 피로 기준 −18 dB 이하)</span></h2>
  <p class="desc" id="cc0note"></p>
  <div class="grid" id="cc0"></div>

  <div id="lists"></div>

  <h2>칩튠 BGM 후보 <span>아직 받지 않음 · 링크로 들어보기(OpenGameArt 페이지에 재생기가 있음) · 허락 후 다운로드</span></h2>
  <div id="bgmcand"></div>

  <h2>측정 리포트 <span>AudioSource/report/*.png · 가로선 = 5 kHz / 10 kHz</span></h2>
  <div class="reports" id="reports"></div>
</main>
<script>
const DATA = __DATA__;
const GROUPS = __GROUPS__;
const REPORTS = __REPORTS__;
const BGMCAND = __BGMCAND__;
const CC0 = __CC0__;
let setIdx = 0;   // 0 = in-game file (Assets), "s" = previous synth, n = raw CC0 candidate n (clamped; none -> in-game)
function resolve(name){
  const d = DATA.find(e => e.name === name); if (!d) return null;
  if (!setIdx) return {src: d.src, cat: d.cat};
  if (setIdx === "s") return {src: d.synth || d.src, cat: d.cat};
  if (setIdx === "p") return {src: d.prev || d.src, cat: d.cat};
  const m = name.match(/^sfx_clash_key_(\d)$/);
  if (m && CC0._ladder) return {src: CC0._ladder[+m[1]-1].file, cat: d.cat};
  const key = name.replace(/^(sfx_slash|sfx_hit_enemy|sfx_hit_player)_\d\d$/, "$1_01");
  const list = CC0[key];
  if (list && list.length) return {src: list[Math.min(setIdx, list.length) - 1].file, cat: d.cat};
  return {src: d.src, cat: d.cat};
}
const gainDb = Object.assign({}, GROUPS);
const live = new Set();
const timers = new Set();
const lin = db => Math.pow(10, db/20);
const vol = (cat, extraDb=0) => Math.min(1, lin(gainDb[cat] + extraDb));
const byName = Object.fromEntries(DATA.map(d => [d.name, d]));
function fmt(v, d=1){ return (v===null||v===undefined) ? "–" : Number(v).toFixed(d); }

function playOnce(name, extraDb=0, rate=1){
  const d = resolve(name); if(!d) { console.warn("missing", name); return null; }
  const a = new Audio(d.src); a.volume = vol(d.cat, extraDb); a.playbackRate = rate;
  a.preservesPitch = false; a.mozPreservesPitch = false; a.webkitPreservesPitch = false;
  a.dataset.cat = d.cat; a.dataset.extra = extraDb; live.add(a); a.onended = () => live.delete(a); a.play(); return a;
}
function playSrcOnce(src, cat, extraDb=0){
  const a = new Audio(src); a.volume = vol(cat, extraDb); a.dataset.cat = cat; live.add(a);
  a.onended = () => live.delete(a); a.play(); return a;
}
function later(ms, fn){ const t = setTimeout(() => { timers.delete(t); fn(); }, ms); timers.add(t); return t; }
function stopAll(){
  timers.forEach(t => clearTimeout(t)); timers.clear();
  live.forEach(a => { a.pause(); a.currentTime = 0; }); live.clear();
  Object.values(tests).forEach(t => t.stop && t.stop());
  document.querySelectorAll(".card.playing").forEach(c => c.classList.remove("playing"));
  document.querySelectorAll("button.on").forEach(b => { b.classList.remove("on"); if(b.dataset.label) b.textContent = b.dataset.label; });
  ladderReset();
}
document.getElementById("stopAll").onclick = stopAll;

document.querySelectorAll(".bar input[type=range]").forEach(r => {
  const g = r.dataset.g; r.value = gainDb[g]; const o = r.nextElementSibling; o.textContent = r.value + " dB";
  r.oninput = () => { gainDb[g] = +r.value; o.textContent = r.value + " dB";
    live.forEach(a => { if (a.dataset.cat === g) a.volume = vol(a.dataset.cat, +(a.dataset.extra||0)); }); };
});

// ---------- sound set selector
document.querySelectorAll("#setsel button").forEach(b => b.onclick = () => {
  setIdx = (b.dataset.set === "s" || b.dataset.set === "p") ? b.dataset.set : +b.dataset.set; document.querySelectorAll("#setsel button").forEach(x => x.classList.toggle("on", x === b));
});

// ---------- CC0 A/B rows
function toggleSrc(btn, src, cat){
  if (btn._a && !btn._a.paused){ btn._a.pause(); live.delete(btn._a); btn.classList.remove("on"); return; }
  const a = new Audio(src); a.volume = vol(cat); a.dataset.cat = cat; live.add(a);
  a.onended = () => { live.delete(a); btn.classList.remove("on"); };
  btn._a = a; btn.classList.add("on"); a.play();
}
const cc0 = document.getElementById("cc0");
const CC0_SHORT = {sfx_slash_01: "sfx_slash_01..03", sfx_hit_enemy_01: "sfx_hit_enemy_01..03", sfx_hit_player_01: "sfx_hit_player_01..02"};
const packs = new Set();
for (const [name, list] of Object.entries(CC0)){
  if (name.startsWith("_") || !byName[name]) continue;
  const d = byName[name];
  const long = d.cat !== "SFX";
  const card = document.createElement("div"); card.className = "card ab";
  card.innerHTML = `<div class="row"><span class="name">${CC0_SHORT[name] || name}</span></div>`;
  const rowA = document.createElement("div"); rowA.className = "opt";
  const bA = document.createElement("button"); bA.textContent = "게임 ▶"; bA.onclick = () => toggleSrc(bA, d.src, d.cat);
  rowA.appendChild(bA);
  const lp = d.lpf ? ` · 로우패스 ${Math.round(d.lpf/1000)} kHz` : "";
  rowA.insertAdjacentHTML("beforeend", `<span><b>지금 게임 파일</b> · ${fmt(d.dur,1)} s · 고음 ${fmt(d.hi)} dB${lp}<br>${d.desc||""}</span>`);
  card.appendChild(rowA);
  if (d.synth){
    const rowS = document.createElement("div"); rowS.className = "opt";
    const bS = document.createElement("button"); bS.textContent = "합성 ▶"; bS.onclick = () => toggleSrc(bS, d.synth, d.cat);
    rowS.appendChild(bS); rowS.insertAdjacentHTML("beforeend", `<span>이전 우리 합성</span>`); card.appendChild(rowS);
  }
  list.forEach((c, i) => {
    packs.add(c.pack);
    const r = document.createElement("div"); r.className = "opt";
    const b = document.createElement("button"); b.textContent = `B${i+1} ▶`; b.onclick = () => toggleSrc(b, c.file, d.cat);
    r.appendChild(b);
    let extra = "";
    if (long){
      extra = c.fade_ends ? ` · <span class="warn">앞뒤가 페이드되는 곡(루프용 아님)</span>`
            : (c.seam >= 1 ? ` · <span class="warn">루프 이음새 ${c.seam} (이어 붙이면 '틱' 가능)</span>` : ` · 루프 이음새 ${c.seam}`);
      if (!c.fade_ends){   // listen across the loop point: start 4 s before the end, loop on
        const s = document.createElement("button"); s.textContent = "↻"; s.title = "이음새 듣기(끝 4초 전부터 → 처음으로 이어지는지)";
        s.onclick = () => {
          if (s._a && !s._a.paused){ s._a.pause(); live.delete(s._a); s.classList.remove("on"); return; }
          const a = new Audio(c.file); a.loop = true; a.volume = vol(d.cat); a.dataset.cat = d.cat; live.add(a);
          a.addEventListener("loadedmetadata", () => { a.currentTime = Math.max(0, a.duration - 4); a.play(); }, {once: true});
          a.load(); s._a = a; s.classList.add("on");
        };
        r.appendChild(s);
      }
    }
    const tag = c.genre ? `<span class="tag loop">${c.genre}</span> ` : "";
    const note = c.note ? `<br>${c.note}` : "";
    r.insertAdjacentHTML("beforeend", `<span>${tag}${c.orig} · ${fmt(c.dur,1)} s · 고음 ${fmt(c.hi)} dB${extra}${note}<br><a href="${c.url}" target="_blank" rel="noopener">${c.pack}</a> — ${c.author} · ${c.license}</span>`);
    card.appendChild(r);
  });
  cc0.appendChild(card);
}
document.getElementById("cc0note").textContent = Object.keys(CC0).length
  ? `후보 출처 ${packs.size}곳, 전부 CC0. 맨 위 "소리 세트"로 전투 시뮬레이션·인게임 믹스를 게임 파일 / 이전 합성 / CC0 후보 원음 중 하나로 바꿔 들을 수 있습니다.`
  : "CC0 비교 파일이 없습니다(AudioSource에서 python -I cc0_compare.py 실행).";

// ---------- cards
const sections = [["SFX","새 카드 후보 · 효과음","cards"],["BGM","3장 후보 · 배경음악","ch3"],["Ambient","3장 후보 · 앰비언스","ch3"],["SFX","3장 후보 · 효과음","ch3"],
                  ["SFX","효과음 (모노)",null],["BGM","배경음악",null],["Ambient","앰비언스",null]];
const lists = document.getElementById("lists");
const picked = new Set();
const pickBox = document.createElement("div"); pickBox.className = "test"; pickBox.id = "ch3";
if (DATA.some(d => d.stage)){
  pickBox.innerHTML = `<b>후보 검수 (새 카드 · 3장)</b><p>아직 게임(Assets)에 없는 후보입니다. 들어 보고 넣을 것에 <b>☑ 넣기</b>를 체크하세요. 아래 글을 복사해 채팅에 붙여 주면 그것만 Assets에 넣습니다. 다시 만들 것은 이름과 원하는 느낌을 적어 주세요.</p><div class="log" id="pickOut">고른 것: (없음)</div><div class="row" style="margin-top:6px"><button id="pickCopy">글 복사</button></div>`;
  lists.appendChild(pickBox);
  document.getElementById("pickCopy").onclick = () => navigator.clipboard && navigator.clipboard.writeText(document.getElementById("pickOut").textContent);
}
const showPicked = () => { const o = document.getElementById("pickOut"); if (o) o.textContent = "고른 것: " + (picked.size ? [...picked].join(", ") : "(없음)"); };
for (const [cat, label, stg] of sections){
  const rows = DATA.filter(d => d.cat === cat && (d.stage || null) === stg); if(!rows.length) continue;
  const h = document.createElement("h2"); h.innerHTML = `${label} <span>${rows.length}개 · ${rows[0].src.replace("../","").replace(/[^/]+$/,"")}</span>`; lists.appendChild(h);
  const grid = document.createElement("div"); grid.className = "grid"; lists.appendChild(grid);
  for (const d of rows){
    const c = document.createElement("div"); c.className = "card";
    const loud = d.cat === "SFX" ? `LUFS-M ${fmt(d.lufs_m)}` : `LUFS-I ${fmt(d.lufs_i)}`;
    c.innerHTML = `<div class="row"><span class="name">${d.name}</span>${d.title?`<span class="tag">${d.title}</span>`:""}${d.loop?'<span class="tag loop">루프</span>':""}</div>
      <div class="desc">${d.desc||""}</div>
      ${(d.credits||[]).length ? `<div class="meta">출처: ${d.credits.map(c => `<a href="${c.url}" target="_blank" rel="noopener" style="color:var(--silver)">${c.pack}</a> (${c.author}, ${c.orig}, ${c.license})`).join(" + ")}</div>` : ""}
      <div class="meta">${fmt(d.dur,2)} s · ${d.ch===2?"스테레오":"모노"} · ${loud} · TP ${fmt(d.tp)} dBTP · 고음 ${fmt(d.hi)} dB${d.lpf ? ` · 로우패스 ${Math.round(d.lpf/1000)} kHz` : ""}</div>`;
    const ctr = document.createElement("div"); ctr.className = "row";
    const audio = new Audio(d.src); audio.preload = "none"; audio.dataset.cat = d.cat;
    const prog = document.createElement("progress"); prog.max = 1; prog.value = 0;
    const b = document.createElement("button"); b.textContent = "▶ 재생"; b.dataset.label = "▶ 재생";
    b.onclick = () => {
      if (!audio.paused){ audio.pause(); audio.currentTime = 0; b.classList.remove("on"); b.textContent = b.dataset.label; c.classList.remove("playing"); live.delete(audio); return; }
      audio.loop = d.loop; audio.volume = vol(d.cat); live.add(audio); audio.currentTime = 0; audio.play();
      b.classList.add("on"); b.textContent = "■ 정지"; c.classList.add("playing");
    };
    audio.onended = () => { b.classList.remove("on"); b.textContent = b.dataset.label; c.classList.remove("playing"); live.delete(audio); };
    audio.ontimeupdate = () => { if (audio.duration) prog.value = audio.currentTime / audio.duration; };
    ctr.appendChild(b);
    if (d.stage){
      const lb = document.createElement("label"); lb.className = "meta"; lb.style.marginLeft = "auto";
      const cb = document.createElement("input"); cb.type = "checkbox";
      cb.onchange = () => { cb.checked ? picked.add(d.name) : picked.delete(d.name); showPicked(); };
      lb.appendChild(cb); lb.appendChild(document.createTextNode(" 넣기")); ctr.appendChild(lb);
    }
    if (d.prev){
      const bp = document.createElement("button"); bp.textContent = "강화 전 ▶"; bp.title = "v1(강화 전) 파일과 비교";
      bp.onclick = () => toggleSrc(bp, d.prev, d.cat); ctr.appendChild(bp);
    }
    if (d.loop){
      const s = document.createElement("button"); s.textContent = "↻ 이음새 듣기";
      s.title = "끝 4초 전부터 재생 → 루프 지점을 넘어 처음으로 이어지는지 확인";
      s.onclick = () => { audio.loop = true; audio.volume = vol(d.cat); live.add(audio);
        const go = () => { audio.currentTime = Math.max(0, audio.duration - 4); audio.play(); };
        if (isNaN(audio.duration)) { audio.preload = "auto"; audio.addEventListener("loadedmetadata", go, {once:true}); audio.load(); } else go();
        b.classList.add("on"); b.textContent = "■ 정지"; c.classList.add("playing"); };
      ctr.appendChild(s);
    }
    c.appendChild(ctr); c.appendChild(prog); grid.appendChild(c);
  }
}

// ---------- battle sequences (ms timelines, FX_LOG timing)
const pick = arr => arr[Math.floor(Math.random()*arr.length)];
const rate = (r=0.03) => 1 - r + Math.random()*2*r;
const SLASH = ["sfx_slash_01","sfx_slash_02","sfx_slash_03"];
const HITE = ["sfx_hit_enemy_01","sfx_hit_enemy_02","sfx_hit_enemy_03"];
const HITP = ["sfx_hit_player_01","sfx_hit_player_02"];
const run = (events, t0=0) => { let end = 0; for (const [t, n, db, r] of events){ later(t0 + t, () => playOnce(n, db||0, r||rate())); end = Math.max(end, t); } return t0 + end; };

function seqPlan(t0=0){
  const ev = [[0, "sfx_shuffle", 0, 1]];      // deck refilled from the discard pile
  for (let k=0;k<6;k++) ev.push([1350 + 75*k, "sfx_draw", -Math.random()*1.5, rate(0.05)]);
  const d = 1100;  // planning starts after shuffle + draw
  ev.push([d+900, "sfx_ui_hover", 0, 1], [d+1100, "sfx_card_pick"], [d+1500, "sfx_card_place"], [d+1500, "sfx_ui_hover", -6, 1],
          [d+2100, "sfx_card_pick"], [d+2500, "sfx_card_place"], [d+2900, "sfx_card_return"], [d+3300, "sfx_card_pick"], [d+3700, "sfx_card_place"],
          [d+4200, "sfx_card_pick"], [d+4600, "sfx_card_place"], [d+5200, "sfx_ui_hover", 0, 1], [d+5450, "sfx_commit", 0, 1]);
  return run(ev, t0);
}
function seqAttack(t0=0){
  // slot fire 0 -> anim 120 (+dash 120 for melee). slash 8x60 hit 180; chain 8x60 throw 0, dash 120, hit 240 (+360); arcane 10x60 hit 300
  const ev = [];
  let t = 0;
  ev.push([t+240, pick(SLASH)], [t+240+180, pick(HITE)]); t += 240 + 480 + 200;
  ev.push([t+120, "sfx_chain_throw"], [t+240, "sfx_chain_dash"], [t+360, pick(HITE)], [t+480, pick(HITE), -1.5]); t += 120 + 480 + 200;
  // arcane (proposal): charge on slot fire (anim -120), wave so its swoosh peaks just before the hit, explosion on the hit (anim 300)
  const A = t + 120;
  ev.push([A-120, "sfx_arcane_charge", 0, 1], [A+180, "sfx_arcane_wave", 0, 1], [A+300, "sfx_arcane", 0, 1]); t = A + 600 + 300;
  for (let k=0;k<3;k++) ev.push([t + 90*k, "sfx_discard", -Math.random()*1.5, rate(0.04)]);  // used cards -> discard pile
  return run(ev, t0);
}
function seqBuffTurn(t0=0){
  return run([[200, "sfx_buff"], [200+240, "sfx_card_place", -6], [1100, "sfx_guard"], [1900, "sfx_heal"]], t0);
}
function enemyAttack(t0){ run([[0, "sfx_enemy_attack"]], t0); return t0 + 280; }

const ladder = document.getElementById("ladder");
for (let k=0;k<6;k++){ const i = document.createElement("i"); i.style.height = (12 + 6*k) + "px"; ladder.appendChild(i); }
const clashlog = document.getElementById("clashlog");
function ladderReset(){ ladder.querySelectorAll("i").forEach(i => i.className = ""); if (clashlog) clashlog.textContent = ""; }
function mark(k, cls){ const i = ladder.children[k]; if (i) i.className = cls; }
const NOTES = ["A4","B4","C#5","D#5","F5","G5"];

function seqClash(nKeys, failAt=0, t0=0){
  later(t0, ladderReset);
  let t = enemyAttack(t0);                    // 280: blades meet
  run([[0, "sfx_parry", 0, 1]], t);
  t += 270 + 40*nKeys;                        // keys appear
  for (let k=1; k<=nKeys; k++){
    t += 300 + Math.random()*120;
    const kk = k;
    if (failAt && k === failAt){
      later(t, () => { mark(kk-1, "fail"); clashlog.textContent = `${kk}번째 키 틀림 → sfx_clash_fail`; });
      run([[0, "sfx_clash_fail", 0, 1], [150, pick(HITP)]], t);
      return t + 150;
    }
    later(t, () => { mark(kk-1, kk === nKeys ? "win" : "hit"); clashlog.textContent = `sfx_clash_key_${kk} (${NOTES[kk-1]})` + (kk === nKeys ? " + sfx_parry_success" : ""); });
    run([[0, `sfx_clash_key_${k}`, 0, 1]], t);
    if (k === nKeys){
      run([[0, "sfx_parry_success", 0, 1]], t);
      run([[400, "sfx_counter", 0, 1]], t);     // 1-8: +400 -> Counter (impact at +150 inside the file)
      return t + 400;
    }
  }
}
function seqLadder(){
  ladderReset();
  for (let k=1;k<=6;k++){ const kk = k; later(450*(k-1), () => { mark(kk-1, kk===6?"win":"hit"); clashlog.textContent = `sfx_clash_key_${kk} (${NOTES[kk-1]})`; }); run([[450*(k-1), `sfx_clash_key_${k}`, 0, 1]]); }
  run([[450*5, "sfx_parry_success", 0, 1]]);
}
function fadeBgm(ms){
  live.forEach(a => { if (a.dataset.cat === "BGM"){ const v0 = a.volume, st = performance.now();
    const step = () => { const u = (performance.now()-st)/ms; if (u >= 1){ a.pause(); live.delete(a); return; } a.volume = v0*(1-u); requestAnimationFrame(step); }; step(); } });
}
// ---------- chapter 1 field scenes (proposed transitions: see SOUND_LOG "필드 ↔ 전투 전환")
function loopFade(name, ms, extraDb=0){
  const a = playOnce(name, extraDb, 1); if (!a) return null;
  a.loop = true; const target = a.volume; a.volume = 0; const st = performance.now();
  const step = () => { const u = Math.min(1, (performance.now()-st)/ms); a.volume = target*u; if (u < 1 && !a.paused) requestAnimationFrame(step); };
  step(); return a;
}
function fadeOutEl(a, ms){
  if (!a) return; const v0 = a.volume, st = performance.now();
  const step = () => { const u = (performance.now()-st)/ms; if (u >= 1){ a.pause(); live.delete(a); return; } a.volume = v0*(1-u); requestAnimationFrame(step); };
  step();
}
const STONE = ["sfx_step_stone_01","sfx_step_stone_02","sfx_step_stone_03"];
const GRASS = ["sfx_step_grass_01","sfx_step_grass_02","sfx_step_grass_03"];
function steps(t0, n, set, gap){ const ev = []; for (let k=0;k<n;k++) ev.push([t0 + gap*k + Math.random()*20, pick(set), -Math.random()*2, rate(0.04)]); return ev; }
function talk(t0, letters){ const ev = []; let t = t0; for (let k=0;k<letters;k++){ if (k % 3 === 0) ev.push([t, "sfx_talk_blip", -Math.random()*1.5, rate(0.06)]); t += 55 + (k % 14 === 13 ? 350 : 0); } return ev; }
function seqVillage(){
  later(0, () => loopFade("bgm_village", 800));
  run([...steps(600, 12, STONE, 330), ...talk(4800, 42), [8600, "sfx_quest_accept", 0, 1],
       [9800, "sfx_menu_open", 0, 1], [10600, "sfx_deck_remove", 0, 1], [11300, "sfx_deck_add", 0, 1], [12100, "sfx_menu_close", 0, 1],
       ...steps(12800, 8, STONE, 330)]);
}
function seqForest(){
  let field = null;
  later(0, () => { field = loopFade("bgm_forest_field", 1500); loopFade("amb_forest", 1500); });
  run([[300, "sfx_area_enter", 0, 1], ...steps(1600, 10, GRASS, 360), [5400, "sfx_chest_open", 0, 1], [6100, "sfx_silver", 0, 1],
       ...steps(6800, 6, GRASS, 360), [9200, "sfx_encounter", 0, 1]]);
  let battle = null;
  later(9200, () => fadeOutEl(field, 400));                       // field music out fast on contact
  later(9800, () => { battle = loopFade("bgm_forest_battle", 150); });  // battle theme in after the stinger hit (0.38 s)
  run([[10800, pick(SLASH)], [10980, pick(HITE)], [11900, "sfx_counter", 0, 1]]);
  later(12900, () => fadeOutEl(battle, 500));                     // as in the battle: BGM out 0.5 s before the jingle
  run([[13400, "sfx_victory", 0, 1], [14700, "sfx_quest_done", 0, 1]]);
  later(15600, () => { field = loopFade("bgm_forest_field", 1500); });  // field music back in
  run(steps(16200, 8, GRASS, 360));
}
function seqReport(){
  later(0, () => loopFade("bgm_village", 600));
  run([...talk(800, 28), [3200, "sfx_quest_report", 0, 1], [4100, "sfx_silver", 0, 1], ...talk(5200, 20)]);
}
const SEQ = {
  village: () => seqVillage(), forest: () => seqForest(), report: () => seqReport(),
  title: () => {
    let t = null;
    later(0, () => { t = loopFade("bgm_title", 1500); });
    run([[3000, "sfx_menu_move", 0, 1], [3400, "sfx_menu_move", 0, 1], [3800, "sfx_menu_move", 0, 1], [4300, "sfx_menu_move", 0, 1],
         [5200, "sfx_menu_select", 0, 1], [7000, "sfx_pause_open", 0, 1], [7600, "sfx_menu_move", 0, 1], [8100, "sfx_menu_move", 0, 1],
         [9000, "sfx_pause_close", 0, 1]]);
  },
  ch1end: () => {
    let v = null;
    later(0, () => { v = loopFade("bgm_village", 800); });
    run([[800, "sfx_helda_step", 0, 1], [1400, "sfx_helda_step", -1, 0.97], [2000, "sfx_helda_step", 0, 1.02], [2600, "sfx_helda_step", -1, 0.98],
         [3200, "sfx_helda_step", 0, 1], ...talk(4000, 36)]);
    later(7200, () => fadeOutEl(v, 1000));
    run([[8000, "sfx_chapter_end", 0, 1]]);
  },
  group: () => {
    let b = null;
    later(0, () => { b = loopFade("bgm_forest_battle", 300); });
    run([[600, "sfx_target", 0, 1], [1200, pick(SLASH)], [1380, pick(HITE)], [1700, "sfx_foe_down", 0, 1],
         [2700, "sfx_target", 0, 1], [3300, pick(SLASH)], [3480, pick(HITE)], [3800, "sfx_foe_down", 0, 1],
         [4800, "sfx_target", 0, 1], [5400, "sfx_counter", 0, 1]]);
    later(6600, () => fadeOutEl(b, 500));
    run([[7100, "sfx_victory", 0, 1]]);
  },
  ch2: () => {
    let r = null, boss = null;
    later(0, () => { r = loopFade("bgm_ruin_field", 1500); });
    run([...steps(1000, 8, STONE, 340), [4000, "sfx_sling_throw", 0, 1], [4580, "sfx_sling_hit", 0, 1],
         [6000, "sfx_card_get", 0, 1], [8000, "sfx_rune", 0, 1], [10500, "sfx_boss_roar", 0, 1]]);
    later(10500, () => fadeOutEl(r, 600));
    later(11600, () => { boss = loopFade("bgm_boss", 200); });
    run([[13500, "sfx_boss_bite", 0, 1], [13700, pick(HITP)], [15500, "sfx_boss_bite", 0, 1], [15700, "sfx_parry", 0, 1]]);
  },
  boss2: () => {
    let boss = null;
    later(0, () => { boss = loopFade("bgm_boss", 300); });
    run([[800, "sfx_boss_wind", 0, 1], [2600, "sfx_boss_bite", 0, 1], [2800, "sfx_parry", 0, 1],
         [4200, "sfx_sling_throw", 0, 1], [4560, "sfx_slow_in", 0, 1], [5200, "sfx_deflect", 0, 1],
         [6400, "sfx_clash_key_1", 0, 1], [6750, "sfx_clash_key_2", 0, 1], [7100, "sfx_key_miss", 0, 1],
         [8400, "sfx_boss_down", 0, 1]]);
    later(8400, () => fadeOutEl(boss, 1500));
  },
  ch3tree: () => {
    later(0, () => { loopFade("amb_red_tree", 1500); loopFade("bgm_red_tree", 2500); });
    run([...steps(1200, 8, GRASS, 360), [4800, "sfx_rune_glow", 0, 1], [6800, "sfx_rune_glow", -1, 1.03], [8800, "sfx_rune_glow", 0, 0.97],
         [11000, "sfx_door_insert", 0, 1], [12600, "sfx_door_roll", 0, 1]]);
  },
  ch3inner: () => {
    later(0, () => { loopFade("amb_ruin", 1500); loopFade("bgm_ruin_inner", 2000); });
    run([...steps(1000, 8, STONE, 400), [2600, "sfx_rune_glow", -8, 1.1], [4200, "sfx_rune_glow", -8, 1.05],
         [6500, "sfx_mural_read", 0, 1], [9500, "sfx_mural_read", 0, 1.04]]);
  },
  ch3statue: () => {
    let b = null;
    later(0, () => { b = loopFade("bgm_statue", 300); });
    run([[600, "sfx_statue_grind", 0, 1], [3600, pick(SLASH)], [3780, "sfx_statue_bounce", 0, 1], [5000, pick(SLASH)], [5180, "sfx_statue_bounce", 0, 0.97],
         [6800, "sfx_statue_slam", 0, 1], [8600, "sfx_clash_key_1", 0, 1], [8950, "sfx_clash_key_2", 0, 1], [9300, "sfx_clash_key_3", 0, 1],
         [9800, "sfx_trial_pass", 0, 1], [11800, "sfx_deft_parry", 0, 1], [13200, "sfx_chain_hook", 0, 1],
         [14800, "sfx_clash_key_3", 0, 1], [15150, "sfx_clash_key_4", 0, 1], [15500, "sfx_clash_key_5", 0, 1], [16000, "sfx_trial_pass", 0, 1],
         [18200, "sfx_statue_crack", 0, 1], [18700, "sfx_statue_burst", 0, 1]]);
    later(18700, () => fadeOutEl(b, 1500));
  },
  cFlash: (t0=0) => run([[0, "sfx_flash_charge", 0, 1], [300, "sfx_flash_cut", 0, 1], [640, "sfx_flash_cut_hit", 0, 1], [640, pick(HITE)]], t0),
  cCrush: (t0=0) => run([[140, "sfx_jump", 0, 1], [420, "sfx_crush", 0, 1], [420, pick(HITE)]], t0),
  cMana: (t0=0) => run([[0, "sfx_mana_charge", 0, 1], [600, "sfx_mana_release", 0, 1], [800, "sfx_mana_blast", 0, 1], [800, pick(HITE)]], t0),
  cFizzle: (t0=0) => run([[0, "sfx_mana_charge", 0, 1], [600, "sfx_fizzle", 0, 1]], t0),
  cStar: (t0=0) => run([[0, "sfx_star_charge", 0, 1], [630, "sfx_star_cleave", 0, 1], [740, pick(HITE)]], t0),
  cFrenzy: (t0=0) => { const ev = [[0, "sfx_chain_whirl", 0, 1]];
    for (let h = 0; h < 8; h++){ const t = 210 + 95 * h; ev.push([t, "sfx_slash_01", -5, 1.05 + 0.05 * h], [t + 10, pick(HITE), -2, 1]); if (h === 2 || h === 6) ev.push([t + 10, "sfx_crit", -4, 1]); }
    return run(ev, t0); },
  cShuriken: (t0=0) => run([[140, "sfx_shuriken", 0, 1], [360, pick(HITE)], [370, pick(HITE), -3, 1.05]], t0),
  cSmoke: (t0=0) => run([[140, "sfx_smoke_throw", 0, 1], [300, "sfx_smoke", 0, 1], [1500, "sfx_enemy_attack", 0, 1], [1780, "sfx_whiff", 0, 1]], t0),
  cCaltrops: (t0=0) => run([[0, "sfx_caltrops", 0, 1]], t0),
  cCrit: (t0=0) => run([[0, pick(SLASH)], [180, pick(HITE)], [180, "sfx_crit", -4, 1]], t0),
  cAll: () => {
    let b = null;
    later(0, () => { b = loopFade("bgm_forest_battle", 400); });
    const order = ["cFlash", "cCrush", "cMana", "cFizzle", "cStar", "cFrenzy", "cShuriken", "cSmoke", "cCaltrops", "cCrit"];
    const gap = {cFlash: 2600, cCrush: 2000, cMana: 2600, cFizzle: 1600, cStar: 2800, cFrenzy: 2200, cShuriken: 1600, cSmoke: 3000, cCaltrops: 1400, cCrit: 1600};
    let t = 900; for (const k of order){ SEQ[k](t); t += gap[k]; }
    later(t, () => fadeOutEl(b, 800));
  },
  ch3altar: () => { later(0, () => loopFade("bgm_altar", 2500)); },
  guildbag: () => {
    later(0, () => loopFade("bgm_village", 600));
    run([...talk(600, 20), [2600, "sfx_stamp", 0, 1], [3600, "sfx_ui_tab", 0, 1], [4100, "sfx_ui_tab", 0, 1], [4600, "sfx_ui_tab", 0, 1],
         [5400, "sfx_ui_equip", 0, 1], [6300, "sfx_ui_error", 0, 1], [7100, "sfx_ui_tab", 0, 1]]);
  },
  dream: () => {   // new game: dream -> wake in bed -> home -> out the door to Mornhill
    let dream = null, home = null;
    later(0, () => { dream = loopFade("bgm_dream", 1500); });
    later(9000, () => fadeOutEl(dream, 1200));
    run([[9000, "sfx_wake", 0, 1], ...talk(10600, 30)]);
    later(10200, () => { home = loopFade("bgm_home", 2000); });
    run([...steps(13500, 6, STONE, 380).map(e => [e[0], e[1], -6, e[3]]), [16000, "sfx_door", 0, 1]]);
    later(16100, () => fadeOutEl(home, 600));
    later(16900, () => loopFade("bgm_village", 1500));
    run(steps(17200, 8, STONE, 330));
  },
  decor: () => {
    later(0, () => loopFade("bgm_home", 800));
    run([[700, "sfx_menu_open", 0, 1], [1500, "sfx_furn_pick", 0, 1], [2300, "sfx_furn_rotate", 0, 1], [2900, "sfx_furn_rotate", 0, 1],
         [3700, "sfx_furn_bad", 0, 1], [4500, "sfx_furn_place", 0, 1], [5300, "sfx_furn_pick", 0, 1], [6100, "sfx_furn_place", 0, 1],
         [6900, "sfx_menu_close", 0, 1], [8000, "sfx_sleep", 0, 1]]);
  },
  side: () => {
    let v = null, f = null;
    later(0, () => { v = loopFade("bgm_village", 800); });
    run([...talk(600, 24), [2600, "sfx_buy", 0, 1], ...talk(3400, 12), [4600, "sfx_buy_fail", 0, 1]]);
    later(6000, () => fadeOutEl(v, 2000));
    later(6000, () => { f = loopFade("bgm_forest_field", 2000); loopFade("amb_forest", 2000); });
    run([[6200, "sfx_area_enter", 0, 1], ...steps(7600, 5, GRASS, 360), [9500, "sfx_pick", 0, 1], ...steps(10000, 4, GRASS, 360),
         [11600, "sfx_pick", 0, 1], ...steps(12100, 4, GRASS, 360), [13700, "sfx_pick", 0, 1], [14300, "sfx_side_done", 0, 1],
         [16000, "sfx_encounter", 0, 1]]);
    later(16000, () => fadeOutEl(f, 400));
    later(16600, () => loopFade("bgm_forest_battle", 150));
    run([[17600, "sfx_tip", 0, 1], [18800, "sfx_tip", 0, 1], [19800, "sfx_target", 0, 1], [20500, "sfx_target", 0, 1],
         [21300, pick(SLASH)], [21480, pick(HITE)]]);
  },
  plan: () => seqPlan(),
  attack: () => seqAttack(),
  buffturn: () => seqBuffTurn(),
  clash4: () => seqClash(4), clash5: () => seqClash(5), clash6: () => seqClash(6),
  ladder: () => seqLadder(),
  ladderCC0: () => {   // one CC0 sword clash pitched up in the same whole-tone steps, then a CC0 clash as "success"
    ladderReset();
    (CC0._ladder || []).forEach((c, i) => later(450 * i, () => {
      mark(i, i === 5 ? "win" : "hit"); clashlog.textContent = `CC0 칼 소리 ${c.note} (${NOTES[i]})`; playSrcOnce(c.file, "SFX"); }));
    const ps = (CC0.sfx_parry_success || [])[1];
    if (ps) later(450 * 5, () => playSrcOnce(ps.file, "SFX"));
  },
  fail: () => seqClash(5, 3),
  hurt: () => { const t = enemyAttack(0); run([[0, pick(HITP), 0, 1]], t); },
  victory: () => { const t = seqClash(4); later(t + 150 + 140 + 630 + 480 + 200 - 500, () => fadeBgm(500)); run([[0, "sfx_victory", 0, 1]], t + 150 + 140 + 630 + 480 + 200); },
  defeat: () => { const t = enemyAttack(0); run([[0, "sfx_hit_player_02", 0, 1]], t); later(t + 200, () => fadeBgm(500)); run([[0, "sfx_defeat", 0, 1]], t + 200 + 500); },
};
document.querySelectorAll("button[data-seq]").forEach(b => { b.onclick = () => SEQ[b.dataset.seq](); });

// ---------- in-game mix (loops until stopped)
function loopBed(names){
  const els = names.map(([n, extra]) => { const a = playOnce(n, extra||0, 1); if (a){ a.loop = true; a.dataset.extra = extra||0; } return a; });
  return () => els.forEach(a => { if(a){ a.pause(); live.delete(a); } });
}
const tests = {
  mix: { start(){
    this.alive = true;
    this.s = [loopBed([["bgm_forest_battle"],["amb_forest"]])];
    const turn = () => {
      if (!this.alive) return;
      let t = seqPlan(800);
      t = seqAttack(t + 600);
      later(t + 1200, () => {
        if (!this.alive) return;
        const r = Math.random();
        const end = r < 0.45 ? seqClash(4 + Math.floor(Math.random()*3)) : r < 0.65 ? seqClash(5, 2 + Math.floor(Math.random()*3)) : (run([[0, "sfx_enemy_attack"], [280, pick(HITP)]]), 280);
        later(end + 2500, turn);
      });
    };
    turn();
  }, stop(){ this.alive = false; timers.forEach(t => clearTimeout(t)); timers.clear(); (this.s||[]).forEach(f => f()); this.s = [];
    live.forEach(a => { a.pause(); }); live.clear(); ladderReset(); } },
};
document.querySelectorAll("button[data-test]").forEach(b => {
  b.dataset.label = b.textContent;
  b.onclick = () => { const t = tests[b.dataset.test];
    if (b.classList.contains("on")){ t.stop(); b.classList.remove("on"); b.textContent = b.dataset.label; return; }
    t.start(); b.classList.add("on"); b.textContent = "■ 정지"; };
});

// ---------- chiptune BGM candidates (links only)
(function(){
  const box = document.getElementById("bgmcand");
  if (!BGMCAND){ box.textContent = "후보 목록 없음"; return; }
  const esc = s => String(s).replace(/[&<>"]/g, c => ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;"}[c]));
  let h = `<p class="desc">${esc(BGMCAND.note)}</p><div class="grid">`;
  for (const c of BGMCAND.candidates){
    h += `<div class="card"><div class="row"><span class="tag">${c.rank}순위</span><span class="name">${esc(c.title)}</span></div>
      <div class="desc">${esc(c.why)}</div>
      <div class="meta">${esc(c.author)} · ${esc(c.license)} · ${esc(c.file)} · ${esc(c.size)}<br>${esc(c.loop)}</div>
      <div class="meta"><a href="${esc(c.url)}" target="_blank" rel="noopener" style="color:var(--silver)">${esc(c.url)}</a></div></div>`;
  }
  h += `</div><p class="desc" style="margin-top:10px"><b>그 밖의 CC0 후보</b>: ` + BGMCAND.also.map(a =>
    `<a href="${esc(a.url)}" target="_blank" rel="noopener" style="color:var(--silver)">${esc(a.title)}</a> (${esc(a.author)}, ${esc(a.size)} — ${esc(a.note)})`).join(" · ") + `</p>`;
  h += `<p class="desc"><b>제외</b>: ` + BGMCAND.excluded.map(e => `${esc(e.title)} — ${esc(e.reason)}`).join(" · ") + `</p>`;
  const p = BGMCAND.pixellab;
  h += `<p class="desc"><b>PixelLab으로 만들기</b>: create_music ${esc(p.create_music)} / make_music_loop ${esc(p.make_music_loop)}. 지금 계정: ${esc(p.account_now)}.</p>`;
  if (BGMCAND.field){
    h += `<h2 style="margin-top:18px">1장 필드곡 CC0 대안 <span>${esc(BGMCAND.field.note)}</span></h2><div class="grid">`;
    for (const c of BGMCAND.field.items){
      h += `<div class="card"><div class="row"><span class="tag">${esc(c.use)}</span><span class="name">${esc(c.title)}</span></div>
        <div class="desc">${esc(c.note)}</div><div class="meta">${esc(c.author)} · CC0 · ${esc(c.size)} · 미다운로드<br>
        <a href="${esc(c.url)}" target="_blank" rel="noopener" style="color:var(--silver)">${esc(c.url)}</a></div></div>`;
    }
    h += `</div>`;
  }
  box.innerHTML = h;
})();

// ---------- reports
const rep = document.getElementById("reports");
for (const r of REPORTS){
  const a = document.createElement("a"); a.href = "report/" + r; a.target = "_blank";
  a.innerHTML = `<img loading="lazy" src="report/${r}" alt="${r}">${r}`; rep.appendChild(a);
}
</script>
</body>
</html>
"""

if __name__ == "__main__":
    main()
