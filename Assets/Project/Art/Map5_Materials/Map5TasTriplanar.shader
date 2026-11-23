// Map5: taş doku dünya koordinatına göre döşenir.
// Böylece uzun ya da kısa duvarda doku uzamaz, her yerde aynı boyda görünür.
// Tiling = metre başına tekrar (0.5 = doku 2 metrede bir tekrar eder)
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
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        float _Tiling;
        half _Glossiness;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            // yüzey hangi yöne bakıyor? (x, y ya da z) ona göre karıştır
            float3 n = WorldNormalVector(IN, float3(0, 0, 1));
            float3 w = pow(abs(n), 4);
            w /= (w.x + w.y + w.z);

            // dünya pozisyonundan doku koordinatı
            float3 p = IN.worldPos * _Tiling;
            float2 uvX = p.zy;
            float2 uvY = p.xz;
            float2 uvZ = p.xy;

            fixed4 c = tex2D(_MainTex, uvX) * w.x + tex2D(_MainTex, uvY) * w.y + tex2D(_MainTex, uvZ) * w.z;
            o.Albedo = c.rgb * _Color.rgb;

            float3 nm = UnpackNormal(tex2D(_BumpMap, uvX)) * w.x
                      + UnpackNormal(tex2D(_BumpMap, uvY)) * w.y
                      + UnpackNormal(tex2D(_BumpMap, uvZ)) * w.z;
            o.Normal = normalize(nm);
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
