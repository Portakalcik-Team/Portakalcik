// DesertVortex_UnityPack'ten (karanlık kumul girdabı). Map4: sahnenin sisine uyması için fog eklendi.
Shader "DesertLabyrinth/GroundVortex"
{
    Properties
    {
        _CoreColor ("Dip Karanlık Rengi", Color) = (0.027, 0.020, 0.016, 1)
        _SandColor ("Kum Girdap Rengi", Color) = (0.478, 0.322, 0.176, 1)
        _AccentColor ("Vurgu / Kor Rengi", Color) = (0.878, 0.545, 0.212, 1)
        _SwirlSpeed ("Dönüş Hızı", Range(0.1, 5.0)) = 1.20
        _SpiralTwist ("Spiral Kıvrım", Range(1.0, 10.0)) = 8.50
        _GlowIntensity ("Parıltı Şiddeti", Range(0.2, 3.0)) = 1.50
        _EdgeSoftness ("Kenar Yumuşaklığı", Range(0.05, 0.5)) = 0.22
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                float4 vertex : SV_POSITION;
            };

            fixed4 _CoreColor;
            fixed4 _SandColor;
            fixed4 _AccentColor;
            float _SwirlSpeed;
            float _SpiralTwist;
            float _GlowIntensity;
            float _EdgeSoftness;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                float3 pos = v.vertex.xyz;
                float r = length(v.uv - 0.5) * 2.0;
                float wave = sin(r * 14.0 - _Time.y * _SwirlSpeed * 3.0) * 0.03 * (1.0 - saturate(r));
                pos.y += wave;
                o.vertex = UnityObjectToClipPos(float4(pos, 1.0));
                o.uv = v.uv;
                UNITY_TRANSFER_FOG(o, o.vertex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 centered = (i.uv - 0.5) * 2.0;
                float r = length(centered);
                float angle = atan2(centered.y, centered.x);

                float t = _Time.y * _SwirlSpeed;
                float swirlAngle = angle + (1.0 / (r + 0.18)) * _SpiralTwist * 0.55 - t * 1.4;

                float2 polarUV = float2(swirlAngle / 6.28318 * 4.0, r * 3.5 + t * 0.65);
                float n1 = valueNoise(polarUV * 2.4);
                float n2 = valueNoise(polarUV * 5.2 - float2(0.0, t * 0.9));
                float grains = n1 * 0.65 + n2 * 0.35;

                float arms = sin(swirlAngle * 3.0 + grains * 2.4) * 0.5 + 0.5;
                float coreMask = smoothstep(0.08, 0.42, r);
                float edgeAlpha = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, r);

                float3 sandTone = lerp(_CoreColor.rgb, _SandColor.rgb, coreMask * (0.45 + 0.55 * grains));
                float accentVeins = pow(arms * grains, 2.2) * smoothstep(0.14, 0.55, r) * (1.0 - smoothstep(0.65, 0.98, r));
                float3 finalCol = sandTone + _AccentColor.rgb * accentVeins * _GlowIntensity;

                // İç karanlık yutak çekirdeği
                finalCol = lerp(_CoreColor.rgb, finalCol, smoothstep(0.12, 0.30, r));

                fixed4 col = fixed4(finalCol, saturate(edgeAlpha * (0.85 + 0.15 * arms)));
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
}
