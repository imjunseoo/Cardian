// 빛 지도용 광원 한 개(12-09 라이팅): 둥근 빛 그림(WorldLight.Blob, 알파 = 빛 세기 · 도트 단계)을 더한다(Blend One One).
// WorldLight의 빛 카메라만 이것을 그린다(레이어 8 "Light"). 빛 지도 = 광원만 모은 렌더 텍스처 → WorldGrade가 장면에 곱한다.
// 정점 색 rgb = 빛 색, a = 세기. 출력은 절반으로 담는다(지도 0..1 = 빛 0..2).
// 2D 렌더러는 LightMode 없는 패스(SRPDefaultUnlit)도 그린다(SpriteFlash와 같은 틀).
Shader "Cardian/LightBlob"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Blend One One
        ColorMask RGB
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.color.a;
                return half4(i.color.rgb * a * 0.5, 0); // 알파 칸은 그림자(ShadowBlob)가 쓴다
            }
            ENDHLSL
        }
    }
}
