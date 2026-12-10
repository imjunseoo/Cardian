using UnityEngine;
using UnityEngine.UI;

namespace Cardian
{
    /// <summary>
    /// 화면 분위기(12-08 비주얼): 게임 화면 RawImage에 색보정 셰이더(Resources/Shaders/WorldGrade)를 씌운다.
    /// 새 그림 없이 층이 오를수록 아침 → 오후 → 노을 → 붉은 밤으로 어두워져 난이도 곡선이 눈에 보이게.
    /// 0층 = 탑 밖(마을·이야기)은 거의 그대로.
    /// </summary>
    public static class Look
    {
        public struct Mood
        {
            public float Sat, Vig, FogH;
            public Color Lift, Gain, Fog; // Fog.a = 안개 세기
            public Color Amb;             // 주변광(12-09 라이팅): 장면에 곱함. 1 = 그대로, 낮을수록 어두워 광원이 돋보인다
        }

        static Mood M(float sat, Color lift, Color gain, float vig, Color fog, float fogH = 0.55f)
            => new Mood { Sat = sat, Lift = lift, Gain = gain, Vig = vig, Fog = fog, FogH = fogH, Amb = Color.white };

        static Mood M(float sat, Color lift, Color gain, float vig, Color fog, Color amb)
        {
            var m = M(sat, lift, gain, vig, fog);
            m.Amb = amb;
            return m;
        }

        public static readonly Mood Town = M(1.0f, new Color(0.0f, 0.0f, 0.015f), new Color(1f, 0.99f, 0.97f), 0.25f, new Color(0, 0, 0, 0));

        // 층 → 분위기(사이 층은 섞음). 난이도 곡선(1~3 쉽게, 4~10 적당히, 11~15 어렵게, 16~20 아주 어렵게)에 맞춤.
        // 12-09 사용자 "비 오는 날처럼 너무 흐림": 검은색을 들어 올리던 Lift를 거의 0으로(대비 살림) · 채도는 낮추지 않고 색(Gain)으로만 물들임
        // · 위쪽 안개는 높은 층에만 옅게 · 가장자리 어둡게도 줄임.
        static readonly (int floor, Mood m)[] Keys =
        {
            (1,  M(1.06f, new Color(0.0f, 0.0f, 0.02f), new Color(1.03f, 1.01f, 0.96f), 0.25f, new Color(0, 0, 0, 0))),                       // 아침: 맑게
            (3,  M(1.06f, new Color(0.0f, 0.0f, 0.02f), new Color(1.04f, 1.00f, 0.94f), 0.28f, new Color(0, 0, 0, 0))),
            (8,  M(1.04f, new Color(0.0f, 0.0f, 0.025f), new Color(1.06f, 0.96f, 0.86f), 0.34f, new Color(1f, 0.82f, 0.60f, 0.04f), new Color(0.97f, 0.96f, 0.95f))), // 오후
            (13, M(1.0f,  new Color(0.01f, 0.0f, 0.03f), new Color(1.08f, 0.92f, 0.86f), 0.42f, new Color(0.95f, 0.55f, 0.38f, 0.07f), new Color(0.80f, 0.74f, 0.78f))), // 노을
            (17, M(0.92f, new Color(0.01f, 0.0f, 0.04f), new Color(1.10f, 0.90f, 1.0f), 0.52f, new Color(0.50f, 0.16f, 0.28f, 0.12f), new Color(0.56f, 0.50f, 0.64f))), // 붉은 밤
            (20, M(0.88f, new Color(0.01f, 0.0f, 0.04f), new Color(1.08f, 0.86f, 0.98f), 0.58f, new Color(0.42f, 0.10f, 0.20f, 0.16f), new Color(0.46f, 0.40f, 0.55f))),
        };

        public static Mood ForFloor(int floor)
        {
            if (ForceFloor > 0) floor = ForceFloor;
            if (floor <= 0) return Town;
            if (floor <= Keys[0].floor) return Keys[0].m;
            for (int i = 1; i < Keys.Length; i++)
                if (floor <= Keys[i].floor)
                    return Lerp(Keys[i - 1].m, Keys[i].m, (floor - Keys[i - 1].floor) / (float)(Keys[i].floor - Keys[i - 1].floor));
            return Keys[Keys.Length - 1].m;
        }

        /// <summary>탑 필드의 빈 하늘(지도 바깥) 색: 낮은 층은 원래 하늘색, 높을수록 저녁 → 밤.</summary>
        public static Color VoidFor(int floor)
        {
            var sky = new Color(0.725f, 0.784f, 0.886f);
            if (floor <= 3) return sky;
            if (floor <= 8) return Color.Lerp(sky, new Color(0.62f, 0.62f, 0.70f), (floor - 3) / 5f);
            if (floor <= 13) return Color.Lerp(new Color(0.62f, 0.62f, 0.70f), new Color(0.40f, 0.30f, 0.38f), (floor - 8) / 5f);
            if (floor <= 17) return Color.Lerp(new Color(0.40f, 0.30f, 0.38f), new Color(0.17f, 0.10f, 0.17f), (floor - 13) / 4f);
            return new Color(0.13f, 0.08f, 0.14f);
        }

        /// <summary>지금 진행 상태의 분위기(탑 안이면 그 층, 밖이면 마을).</summary>
        public static Mood Now => ForFloor(GameRoot.Instance?.State?.Run?.Floor ?? 0);

        static Mood Lerp(Mood a, Mood b, float t) => new Mood
        {
            Sat = Mathf.Lerp(a.Sat, b.Sat, t), Vig = Mathf.Lerp(a.Vig, b.Vig, t), FogH = Mathf.Lerp(a.FogH, b.FogH, t),
            Lift = Color.Lerp(a.Lift, b.Lift, t), Gain = LerpUnclamped(a.Gain, b.Gain, t), Fog = Color.Lerp(a.Fog, b.Fog, t),
            Amb = Color.Lerp(a.Amb, b.Amb, t),
        };

        static Color LerpUnclamped(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f);

        /// <summary>낮 해 그림자 세기(12-09 라이팅 2).</summary>
        public const float ShadowDay = 1f;
        /// <summary>개발자 도구(12-09): 해 그림자 세기 배율(0 = 끔) · 분위기 층 미리보기(0 = 실제 층).</summary>
        public static float ShadowScale = 1f;
        public static int ForceFloor = int.TryParse(DebugAutomation.Arg("-cdLookFloor"), out var lf) ? lf : 0; // 캡처용 -cdLookFloor n

        static Shader _shader;
        static bool _looked;

        /// <summary>RawImage에 분위기를 씌운다(셰이더가 없으면 아무것도 안 함).</summary>
        public static void Apply(RawImage img, Mood m)
        {
            if (img == null) return;
            if (!_looked) { _looked = true; _shader = Resources.Load<Shader>("Shaders/WorldGrade"); }
            if (_shader == null) return;
            var mat = img.material;
            if (mat == null || mat.shader != _shader) { mat = new Material(_shader) { name = "WorldGrade" }; img.material = mat; }
            mat.SetFloat("_Sat", m.Sat);
            mat.SetColor("_Lift", m.Lift);
            mat.SetColor("_Gain", m.Gain);
            mat.SetFloat("_Vig", m.Vig);
            mat.SetColor("_Fog", m.Fog);
            mat.SetFloat("_FogH", m.FogH);
            mat.SetVector("_Amb", new Vector4(m.Amb.r, m.Amb.g, m.Amb.b, 1f)); // SetVector = 색 공간 변환 없이 그대로
            float dark = Mathf.Clamp01((1f - (m.Amb.r + m.Amb.g + m.Amb.b) / 3f) / 0.4f);
            mat.SetFloat("_ShadowK", ShadowDay * ShadowScale * (1f - 0.75f * dark)); // 해 그림자: 낮에 뚜렷, 밤엔 옅게(달빛)
            Refresh(img);
            WorldLight.Bind(img, m.Amb);
        }

        /// <summary>렌더 텍스처 크기가 바뀌면(필드 줌) 도트 점무늬 간격을 다시 맞춘다.</summary>
        public static void Refresh(RawImage img)
        {
            if (img == null || img.texture == null || _shader == null) return;
            var mat = img.material;
            if (mat == null || mat.shader != _shader) return;
            mat.SetVector("_Px", new Vector4(img.texture.width, img.texture.height, 0, 0));
        }
    }
}
