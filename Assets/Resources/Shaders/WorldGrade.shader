// 게임 화면(전투·필드 렌더 텍스처를 띄우는 RawImage) 색보정: 채도 · 어두운 곳/밝은 곳 색 · 도트 디더 가장자리 어둡게 · 위쪽 안개.
// 층이 오를수록 어두워지는 분위기(Look.ForFloor)에 쓴다. UI 위에 얹히는 글·창에는 영향 없음.
// 12-09 라이팅: 장면 × (주변광 _Amb + 빛 지도 _LightTex×2). 빛 지도는 WorldLight의 빛 카메라가 광원(LightBlob)만 그린 것.
Shader "Cardian/WorldGrade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Lift ("Lift", Color) = (0,0,0,1)
        _Gain ("Gain", Color) = (1,1,1,1)
        _Sat ("Saturation", Float) = 1
        _Vig ("Vignette", Float) = 0
        _VigColor ("Vignette Color", Color) = (0.05,0.03,0.08,1)
        _Fog ("Fog (rgb, a=amount)", Color) = (0,0,0,0)
        _FogH ("Fog Start (0 bottom .. 1 top)", Float) = 0.55
        _Px ("Texture Pixels", Vector) = (240,140,0,0)
        _Amb ("Ambient light (linear)", Vector) = (1,1,1,1)
        _LightTex ("Light Map", 2D) = "black" {}
        _ShadeTex ("Shadow Map", 2D) = "black" {}
        _LightOn ("Light Map On", Float) = 0
        _ShadowK ("Shadow Strength", Float) = 0
        _VoidCol ("Void Color (linear)", Vector) = (-1,-1,-1,1)

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            fixed4 _Color, _Lift, _Gain, _VigColor, _Fog;
            float _Sat, _Vig, _FogH;
            float4 _Px;
            float4 _Amb, _VoidCol;
            sampler2D _LightTex, _ShadeTex;
            float _LightOn, _ShadowK;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            // 4×4 바이어 행렬(0..1): 그라데이션을 도트 점무늬로 끊어 픽셀 느낌을 지킨다
            float Bayer(float2 p)
            {
                int x = (int)fmod(p.x, 4.0), y = (int)fmod(p.y, 4.0);
                const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                return (m[y * 4 + x] + 0.5) / 16.0;
            }

            // 0..1 값을 4단계로 끊되 경계는 점무늬로 섞는다
            float Steps(float v, float b) { return saturate(floor(v * 4.0 + b) / 4.0); }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                // 빛: 주변광 + 광원(지도 0..1 = 빛 0..2). 1을 넘으면 그만큼 밝아지되 1.7에서 멈춤
                float3 L = _Amb.rgb;
                if (_LightOn > 0.5)
                {
                    float4 lt = tex2D(_LightTex, i.uv);
                    float sh = saturate(tex2D(_ShadeTex, i.uv).r * _ShadowK); // 해 그림자: 푸르스름하게 깎는다
                    sh *= step(0.03, distance(c.rgb, _VoidCol.rgb));          // 지도 밖 빈 하늘엔 안 떨어짐
                    // 선형 공간 곱이라 눈에는 약하게 보인다 → 깊게(화면 밝기로 대략 r .65 · g .69 · b .82)
                    L = L * (1.0 - sh * float3(0.62, 0.56, 0.36)) + lt.rgb * 2.0;
                }
                L = min(L, 1.7);
                float3 col = c.rgb * L;
                float l = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(l.xxx, col, _Sat);
                col = _Lift.rgb + col * (_Gain.rgb - _Lift.rgb);

                float2 px = floor(i.uv * _Px.xy);
                float b = Bayer(px);
                float2 p = (px + 0.5) / _Px.xy;
                float2 d = (p - 0.5) * 2.0;
                float r = length(d * float2(1.0, 0.85));
                float v = saturate((r - 0.62) / 0.7);
                col = lerp(col, _VigColor.rgb, Steps(v * v, b) * _Vig);

                float f = saturate((p.y - _FogH) / max(0.001, 1.0 - _FogH));
                col = lerp(col, _Fog.rgb, Steps(f, b) * _Fog.a);
                return fixed4(saturate(col), c.a);
            }
            ENDCG
        }
    }
}
