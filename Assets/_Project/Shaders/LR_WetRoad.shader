// LR / Istanbul Sokak Yarislari - Islak yol: PBR + duzlemsel yansima (PlanarReflection.cs) + fresnel.
Shader "LR/WetRoad"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Metallic ("Metalik", Range(0,1)) = 0
        _Glossiness ("Puruzsuzluk", Range(0,1)) = 0.6
        [HDR] _EmissionColor ("Isima", Color) = (0,0,0,1)
        _EmissionMap ("Isima Dokusu", 2D) = "white" {}
        _Clearcoat ("Vernik", Range(0,1)) = 0
        _WetBoost ("Islaklik carpani", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-10" }
        LOD 300
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        sampler2D _LRReflTex;      // global: PlanarReflection
        float _LRWet;              // global: 0 kuru .. 1 cok islak
        float _LRReflOn;           // global: 0/1
        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        half _WetBoost;
        struct Input
        {
            float2 uv_MainTex;
            float4 screenPos;
            float3 worldPos;
        };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float wet = saturate(_LRWet * _WetBoost);
            // gozenekli yuzey: koyu tonlar daha cok su tutar
            float lum = dot(c.rgb, float3(0.3, 0.59, 0.11));
            float puddle = saturate(wet * (1.25 - lum * 0.9));
            o.Albedo = c.rgb * lerp(1.0, 0.55, puddle);
            o.Metallic = _Metallic;
            o.Smoothness = lerp(_Glossiness, 0.93, puddle);
            float3 v = normalize(_WorldSpaceCameraPos - IN.worldPos);
            float fres = 0.18 + 0.82 * pow(1.0 - saturate(v.y), 4.0);
            float2 suv = IN.screenPos.xy / max(IN.screenPos.w, 0.0001);
            suv.x += (lum - 0.5) * 0.012 * puddle;   // dokuya bagli hafif kirilma
            half3 refl = tex2D(_LRReflTex, suv).rgb;
            o.Emission = refl * puddle * fres * _LRReflOn * 0.95;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
