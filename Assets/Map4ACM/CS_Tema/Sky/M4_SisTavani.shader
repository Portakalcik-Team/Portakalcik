// Map4 · Sis tavanı: duvarların üstünde üst üste yarı saydam pus katmanları. Yukarısı kapalı görünür,
// ay bu katmanların arkasından soluk parlar. Doku iki farklı yönde yavaşça kayar (sis dalgalanır).
Shader "Map4/Sis Tavani"
{
    Properties
    {
        _NoiseMap ("Bulut", 2D) = "white" {}
        _Color ("Renk", Color) = (0.3, 0.25, 0.1, 0.35)
        _Speed ("Kayma hızı", Float) = 0.004
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NoiseMap);
            SAMPLER(sampler_NoiseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseMap_ST;
                half4 _Color;
                float _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _NoiseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _Speed;
                half a = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.uv + float2(t, t * 0.6)).r;
                half b = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.uv * 1.7 + float2(-t * 0.8, t)).r;
                half cloud = saturate(0.45 + 0.75 * (a * b));   // hiç boşluk kalmaz, sadece koyu/açık dalgalanır
                return half4(_Color.rgb, _Color.a * cloud);
            }
            ENDHLSL
        }
    }
}
