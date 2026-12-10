// 그림자 지도(12-09 라이팅 2): 사물 그림의 실루엣을 그림자 카메라(레이어 9)의 렌더 텍스처에 1로 쓴다(더하기 → 1에서 멈추니 겹쳐도 더 진해지지 않음).
// 처음엔 빛 지도의 알파 칸에 쓰려 했는데 알파가 화면까지 안 넘어와서(원인 미확인) 따로 뺐다. WorldGrade가 값 × _ShadowK만큼 주변광을 푸르스름하게 깎는다.
// 정점 색 알파 = 그림자 세기(0..1). 틀은 SpriteFlash·LightBlob과 같다(2D 렌더러가 LightMode 없는 패스도 그림).
Shader "Cardian/ShadowBlob"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Blend One One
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
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                a = step(0.5, a) * i.color.a; // 도트 실루엣(반투명 가장자리 없이)
                return half4(a, a, a, 0);
            }
            ENDHLSL
        }
    }
}
