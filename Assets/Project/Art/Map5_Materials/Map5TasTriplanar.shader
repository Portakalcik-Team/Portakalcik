// Map5: taş doku dünya koordinatına göre döşenir.
// Böylece uzun ya da kısa duvarda doku uzamaz, her yerde aynı boyda görünür.
// Tiling = metre başına tekrar (0.5 = doku 2 metrede bir tekrar eder)
// URP sürümü: eski "surface shader" URP'de çizilmiyor, her şey pembe görünüyordu. Aynı ad ve özelliklerle
// URP için yeniden yazıldı (ışık: URP PBR, gölge/derinlik geçişleri URP Lit'ten).
Shader "Map5/Tas Triplanar"
{
    Properties
    {
        _MainTex ("Doku", 2D) = "white" {}
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _Color ("Renk", Color) = (1, 1, 1, 1)
        _Tiling ("Metre basina tekrar", Float) = 0.5
        _Glossiness ("Parlaklik", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _Tiling;
                half _Glossiness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // yüzey hangi yöne bakıyor? (x, y ya da z) ona göre karıştır
                float3 n = normalize(i.normalWS);
                float3 w = pow(abs(n), 4);
                w /= (w.x + w.y + w.z);

                // dünya pozisyonundan doku koordinatı
                float3 p = i.positionWS * _Tiling;
                float2 uvX = p.zy;
                float2 uvY = p.xz;
                float2 uvZ = p.xy;

                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvX) * w.x
                        + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvY) * w.y
                        + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvZ) * w.z;

                // normal map: üç yönün normalleri dünya uzayına çevrilip karıştırılır ("whiteout" karışımı)
                half3 tX = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX));
                half3 tY = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY));
                half3 tZ = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ));
                tX = half3(tX.xy + n.zy, abs(tX.z) * n.x);
                tY = half3(tY.xy + n.xz, abs(tY.z) * n.y);
                tZ = half3(tZ.xy + n.xy, abs(tZ.z) * n.z);
                float3 normalWS = normalize(tX.zyx * w.x + tY.xzy * w.y + tZ.xyz * w.z);

                InputData data = (InputData)0;
                data.positionWS = i.positionWS;
                data.positionCS = i.positionCS;
                data.normalWS = normalWS;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                data.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                data.fogCoord = i.fogFactor;
                data.bakedGI = SampleSH(normalWS);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                data.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = c.rgb * _Color.rgb;
                s.alpha = 1;
                s.metallic = 0;
                s.smoothness = _Glossiness;
                s.occlusion = 1;
                s.normalTS = half3(0, 0, 1);

                half4 color = UniversalFragmentPBR(data, s);
                color.rgb = MixFog(color.rgb, i.fogFactor);
                return color;
            }
            ENDHLSL
        }

        // gölge ve derinlik: URP Lit'in hazır geçişleri
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
