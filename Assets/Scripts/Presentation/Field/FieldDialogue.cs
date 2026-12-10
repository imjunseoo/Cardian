using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>대사 한 상자: 화자(없으면 해설) + 최대 3줄. Resources/Story/&lt;장&gt;.json (Tools/build_story_data.py가 대본에서 만든다).</summary>
    [Serializable]
    public sealed class StoryLine
    {
        public string id, who;
        public string[] t;
    }

    [Serializable]
    sealed class StoryFile { public StoryLine[] lines; }

    public static class StoryDb
    {
        static Dictionary<string, StoryLine> _lines;

        static void Load()
        {
            _lines = new Dictionary<string, StoryLine>();
            foreach (var ta in Resources.LoadAll<TextAsset>("Story"))
            {
                var f = JsonUtility.FromJson<StoryFile>(ta.text);
                if (f?.lines == null) continue;
                foreach (var l in f.lines) if (!string.IsNullOrEmpty(l.id)) _lines[l.id] = l;
            }
        }

        public static StoryLine Get(string id)
        {
            if (_lines == null) Load();
            if (id == null) return null;
            if (_lines.TryGetValue(id, out var l)) return l;
            var p = Provisional.Get(id); // 대본에 아직 없는 글: 임시 글로
            if (p == null) return null;
            l = new StoryLine { id = id, who = p.Who, t = p.T };
            _lines[id] = l;
            return l;
        }

        /// <summary>"머리말_*" → 대본에 있는 만큼(_1, _2, …)으로 풀어 준다. 그 밖의 id는 그대로.</summary>
        public static List<string> Expand(IEnumerable<string> ids)
        {
            var list = new List<string>();
            foreach (var id in ids)
            {
                if (id == null || !id.EndsWith("_*", StringComparison.Ordinal)) { list.Add(id); continue; }
                string head = id.Substring(0, id.Length - 1);
                for (int i = 1; i <= 12 && Get(head + i) != null; i++) list.Add(head + i);
            }
            return list;
        }

        /// <summary>한 줄짜리 알림 문구({n} 자리 채움). 없으면 fallback.</summary>
        public static string Text(string id, string fallback = "", int n = 0)
        {
            var l = Get(id);
            string s = l != null && l.t != null && l.t.Length > 0 ? l.t[0] : fallback;
            return s.Replace("{n}", n.ToString());
        }
    }

    /// <summary>
    /// 필드 대화창(UI_SPEC 11-1). 초상이 있는 화자는 높은 상자(180,404,600,128) + 초상 112 + 이름표,
    /// 초상이 없는 글(조사·해설·아직 초상이 없는 NPC)은 낮은 상자(180,460,600,72).
    /// 한 글자 25ms, 문장부호 뒤 쉼. 좌클릭·Space: 나오는 중이면 한 번에 다, 다 나왔으면 다음.
    /// </summary>
    public sealed class FieldDialogue : MonoBehaviour
    {
        public bool Active { get; private set; }

        RectTransform _root, _tall, _low, _plate;
        Image _plateImg, _next;
        SpriteAnimator _face;
        Image _faceImg;
        TextMeshProUGUI _name;
        readonly TextMeshProUGUI[] _tallLines = new TextMeshProUGUI[3], _lowLines = new TextMeshProUGUI[3];
        bool _advance;
        int _shownFrame;
        GameAssets A => GameAssets.Instance;

        public static FieldDialogue Create(RectTransform root)
        {
            var d = root.gameObject.AddComponent<FieldDialogue>();
            d._root = root;
            d.Build();
            return d;
        }

        Image Box(string name, int x, int y, int w, int h)
        {
            var s = A.UiSprite("ui_dialog");
            var img = s != null ? Ui.Image(_root, name, s) : Ui.Panel(_root, name, dark: true);
            img.rectTransform.Place(x, y, w, h);
            img.gameObject.SetActive(false);
            return img;
        }

        void Build()
        {
            // 초상 있는 대화. 자식 좌표는 상자 왼쪽 위 기준(화면 좌표 − 상자 위치).
            _tall = Box("DialogTall", 180, 404, 600, 128).rectTransform;
            Ui.Panel(_tall, "FaceFrame").rectTransform.Place(8, 6, 116, 116);
            var bg = A.Sprite("ui_portrait_bg");
            if (bg != null) PixelSprite.Attach(Ui.Image(_tall, "FaceBg", bg), 10, 8, 112, 112);
            _faceImg = Ui.Image(_tall, "Face", null);
            _faceImg.enabled = false; // 그림이 정해지기 전에 흰 칸이 보이지 않게
            PixelSprite.Attach(_faceImg, 10, 8, 112, 112);
            _face = _faceImg.gameObject.AddComponent<SpriteAnimator>();
            for (int i = 0; i < 3; i++)
            {
                _tallLines[i] = Ui.Text(_tall, "L" + i, "", Ui.Big, Palette.K('7'), TextAlignmentOptions.TopLeft).WithShadow(); // 위 정렬(UI 검수 #13 Q1): 쉼표·p가 있어도 줄이 안 뜬다
                _tallLines[i].rectTransform.Place(136, 17 + 16 * i, 450, 16);
            }

            // 초상 없는 글
            _low = Box("DialogLow", 180, 460, 600, 72).rectTransform;
            for (int i = 0; i < 3; i++)
            {
                _lowLines[i] = Ui.Text(_low, "L" + i, "", Ui.Big, Palette.K('7'), TextAlignmentOptions.TopLeft).WithShadow();
                _lowLines[i].rectTransform.Place(16, 17 + 16 * i, 570, 16);
            }

            // 이름표(상자 위 테두리에 걸침)와 다음 표시는 화면 좌표로
            _plateImg = Ui.Image(_root, "Nameplate", null);
            _plate = _plateImg.rectTransform;
            _name = Ui.Text(_plate, "Name", "", Ui.Big, Palette.K('7'), TextAlignmentOptions.Midline).WithShadow();
            _plate.gameObject.SetActive(false);
            var nextIcon = A.Icon("next");
            _next = Ui.Image(_root, "Next", nextIcon);
            _next.enabled = nextIcon != null;
            Ui.PlaceSprite(_next, 752, 506, 16, 16); // 그림(10×6)을 늘리지 않고 16×16 칸 안 제자리에(UI 검수 #8 K1)
            _next.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!Active || Time.frameCount == _shownFrame) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                _advance = true;
            if (_next.gameObject.activeSelf) // 300ms마다 y 0 ↔ +2
                Ui.PlaceSprite(_next, 752, 506 + ((int)(Time.unscaledTime / 0.3f) % 2 == 0 ? 0 : 2), 16, 16);
        }

        /// <summary>화자의 초상 세트(없으면 null → 낮은 상자).</summary>
        public static AnimSet PortraitOf(string who) => who == "리에트" ? GameAssets.Instance.Anim("portrait_heroine") : GameAssets.Instance.Anim("portrait_" + PortraitId(who));

        static string PortraitId(string who) => who == "모아" ? "moa" : who == "도윈" ? "dowin" : who == "헬다" ? "helda" : who == "토르벤" ? "torben" : who == "미나" ? "mina" : who == "보로" ? "boro"
            : who == "구룩" ? "guruk" : who.StartsWith("미렐") ? "mirel"
            : who == "나무꾼" ? "woodcutter" : who.StartsWith("양치기") ? "shepherd" : who == "바쿠" ? "baku" : "none";

        /// <summary>대사 id들을 차례로 보여 준다. speaker가 있으면 화자 없는 줄의 화자로 쓴다.</summary>
        public void Play(IEnumerable<string> ids, Action done = null, string speaker = null, float autoAdvance = 0f)
        {
            var list = new List<StoryLine>();
            foreach (var id in StoryDb.Expand(ids))
            {
                var l = StoryDb.Get(id);
                if (l != null && l.t != null && l.t.Length > 0) list.Add(l);
            }
            StopAllCoroutines();
            if (autoAdvance <= 0f && float.TryParse(DebugAutomation.Arg("-cdTalkAuto"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ta))
                autoAdvance = ta; // 캡처용: 대사를 s초마다 저절로 넘김
            StartCoroutine(PlayCo(list, done, speaker, autoAdvance));
        }

        void Layout(string who)
        {
            var set = string.IsNullOrEmpty(who) ? null : PortraitOf(who);
            bool tall = set != null;
            _tall.gameObject.SetActive(tall);
            _low.gameObject.SetActive(!tall);
            if (tall) { _face.SetSet(set, "neutral"); _faceImg.enabled = true; }
            bool named = !string.IsNullOrEmpty(who);
            _plate.gameObject.SetActive(named);
            if (!named) return;
            _name.text = who;
            int w = Mathf.Max(48, Mathf.CeilToInt(_name.GetPreferredValues(who).x) + 16);
            if (w % 2 == 1) w++;
            string tag = who == "리에트" ? "ui_nameplate/riet" : "ui_nameplate/npc";
            var s = A.UiSprite("ui_nameplate", tag, "ui_nameplate");
            _plateImg.sprite = s != null ? s : A.UiSprite("ui_panel_dark");
            _plateImg.type = Image.Type.Sliced;
            _plate.Place(tall ? 316 : 196, tall ? 394 : 450, w, 18);
            _name.rectTransform.Place(0, 2, w, 14);
        }

        static float PauseAfter(char c, bool lineEnd)
        {
            if (lineEnd) return 0f;
            if (c == '.' || c == '!' || c == '?') return 0.18f;
            if (c == ',') return 0.09f;
            if (c == '…') return 0.24f;
            return 0f;
        }

        IEnumerator PlayCo(List<StoryLine> lines, Action done, string speaker, float auto)
        {
            Active = lines.Count > 0;
            _shownFrame = Time.frameCount;
            foreach (var l in lines)
            {
                string who = string.IsNullOrEmpty(l.who) ? speaker : l.who;
                Layout(who);
                var rows = _tall.gameObject.activeSelf ? _tallLines : _lowLines;
                for (int i = 0; i < 3; i++) rows[i].text = "";
                _next.gameObject.SetActive(false);
                _advance = false;

                // 줄마다 한 글자씩(25ms). 누르면 그 상자를 한 번에 다 보여 준다.
                bool skip = false;
                int typed = 0;
                for (int r = 0; r < l.t.Length && r < 3 && !skip; r++)
                {
                    string line = l.t[r];
                    for (int n = 1; n <= line.Length; n++)
                    {
                        rows[r].text = line.Substring(0, n);
                        char c = line[n - 1];
                        typed++;
                        if (typed % 2 == 0 && !char.IsWhiteSpace(c) && !char.IsPunctuation(c)) AudioManager.SfxOr("sfx_talk_blip", "sfx_ui_hover", 0.35f);
                        float wait = GameSettings.CharDelay + PauseAfter(c, n == line.Length);
                        for (float t = 0f; t < wait; t += Time.unscaledDeltaTime)
                        {
                            if (_advance) { skip = true; break; }
                            yield return null;
                        }
                        if (skip) break;
                    }
                }
                for (int r = 0; r < 3; r++) rows[r].text = r < l.t.Length ? l.t[r] : "";
                _advance = false;
                _next.gameObject.SetActive(true);
                float waited = 0f;
                while (!_advance)
                {
                    waited += Time.unscaledDeltaTime;
                    if (auto > 0f && waited >= auto) break; // 캡처·자동 검증용
                    yield return null;
                }
                _advance = false;
                AudioManager.Sfx("sfx_ui_click", 0.5f);
            }
            _tall.gameObject.SetActive(false);
            _low.gameObject.SetActive(false);
            _plate.gameObject.SetActive(false);
            _next.gameObject.SetActive(false);
            Active = false;
            done?.Invoke();
        }
    }
}
