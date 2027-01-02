// LR / Istanbul Sokak Yarislari - Islak yol: PBR + duzlemsel yansima (PlanarReflection.cs) + fresnel.
// Gurultu ile birikinti dagilimi (dunya XZ, tekrarsiz), islakta koyu albedo, birikintide keskin,
// islak asfaltta dikey uzayan bulanik yansima.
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
        float _LRSnow;             // global: 0/1 kar ortusu
        float _LRDay;              // global: 0 gece .. 1 gunduz
        float _LRReflK;            // global: yansima gucu (ayar)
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

        // isinsiz hash + deger gurultusu (mobilde hassas)
        inline float LRHash12(float2 p)
        {
            float3 p3 = frac(float3(p.xyx) * 0.1031);
            p3 += dot(p3, p3.yzx + 33.33);
            return frac((p3.x + p3.y) * p3.z);
        }
        inline float LRNoise(float2 x)
        {
            float2 i = floor(x);
            float2 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            float a = LRHash12(i);
            float b = LRHash12(i + float2(1, 0));
            float c = LRHash12(i + float2(0, 1));
            float d = LRHash12(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float wet = saturate(_LRWet * _WetBoost);
            // gozenekli yuzey: koyu tonlar daha cok su tutar
            float lum = dot(c.rgb, float3(0.3, 0.59, 0.11));

            // birikinti dagilimi: iki olcekli gurultu, islaklik arttikca alan buyur
            float2 xz = IN.worldPos.xz;
            float nz = LRNoise(xz * 0.28) * 0.65 + LRNoise(xz * 1.35 + 7.3) * 0.35;
            // genis leke: ayni asfalt dokusu yol boyunca tekrar etmez (yama, yag, guneste solma)
            float patchy = LRNoise(xz * 0.07 + 3.1);
            if (_WetBoost < 1.2) c.rgb *= lerp(0.84, 1.14, patchy);
            float lo = 0.62 - wet * 0.42;
            float pool = smoothstep(lo, lo + 0.12, nz + (0.5 - lum) * 0.25);
            float puddle = saturate(max(pool * wet * 1.15, wet * saturate(1.25 - lum * 0.9) * 0.45));
            if (_WetBoost > 1.2) puddle = max(puddle, wet);   // su yuzeyi

            // kar: kenarlarda ve seritler arasinda birikir, tekerlek izlerinde erir
            float wheel = abs(abs(abs(xz.x) - 1.75) - 0.78);
            float snow = _LRSnow * (_WetBoost > 1.2 ? 0.0 : 1.0) * smoothstep(0.30, 0.75, nz * 0.75 + saturate(wheel * 1.4) * 0.45);
            puddle *= 1.0 - snow;

            // islak asfalt koyulasir (gozenekler suyla dolar), birikinti daha da koyu
            o.Albedo = c.rgb * lerp(1.0, 0.62, wet) * lerp(1.0, 0.55, puddle);
            o.Albedo = lerp(o.Albedo, float3(0.44, 0.49, 0.57) * (0.85 + 0.15 * nz) * (1.0 - 0.12 * _LRDay), snow);
            o.Metallic = _Metallic;
            // kuru asfaltta puruz de degisir: her yer ayni parlamaz
            float dry = saturate(_Glossiness * lerp(0.70, 1.15, nz));
            o.Smoothness = lerp(lerp(dry, 0.8, wet), 0.96, puddle);
            o.Smoothness = lerp(o.Smoothness, 0.28, snow);

            // Schlick fresnel (su F0 ~0.02) yatay yuzeyde: dik bakista zayif, sivri acida cok guclu
            float3 v = normalize(_WorldSpaceCameraPos - IN.worldPos);
            float nv = saturate(abs(v.y));
            float x = 1.0 - nv;
            float x2 = x * x;
            float fres = min(0.06 + 0.94 * x2 * x2 * x, 0.62);      // sivri acida ayna gibi beyazlamaz

            float2 suv = IN.screenPos.xy / max(IN.screenPos.w, 0.0001);
            suv.x += (nz - 0.5) * 0.008 * (1.0 - puddle);   // puruzlu islak yuzeyde hafif kirilma
            // birikintide keskin, islak asfaltta dikey uzayan (isik kuyrugu) yansima
            float k = (1.0 - puddle) * 0.018;
            half3 refl = tex2D(_LRReflTex, suv).rgb * 0.5;
            refl += tex2D(_LRReflTex, suv + float2(0, k)).rgb * 0.3;
            refl += tex2D(_LRReflTex, suv + float2(0, k * 2.2)).rgb * 0.2;
            float reflAmt = lerp(wet * 0.45, 1.0, puddle);
            refl = min(refl, 0.90);                                     // parlak gok ve panolar yolu agartmaz
            o.Emission = refl * (reflAmt * fres * _LRReflOn * _LRReflK * (1.0 - 0.45 * _LRDay) * (1.0 - snow * 0.9));
            o.Smoothness *= 1.0 - 0.30 * _LRDay;                        // gunduz gunes ve gok parlamasi yumusar
            o.Occlusion = 1.0 - 0.60 * saturate(reflAmt) * _LRReflOn;   // ayni yansima iki kez eklenmez
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
