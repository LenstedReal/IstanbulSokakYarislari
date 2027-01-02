// LR / Istanbul Sokak Yarislari - PBR (Built-in RP surface shader). Arac boyasi, bina, objeler.
// Arac boyasi icin: GGX taban katman (BRDF1, platform kademesinden bagimsiz) + ayri fresnelli vernik
// (clearcoat) lobu + metalik pul parlamasi + kutu projeksiyonlu ortam yansimasi + zemine yakin ortam kararmasi.
Shader "LR/Lit"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Metallic ("Metalik", Range(0,1)) = 0
        _Glossiness ("Puruzsuzluk", Range(0,1)) = 0.5
        [HDR] _EmissionColor ("Isima", Color) = (0,0,0,1)
        _EmissionMap ("Isima Dokusu", 2D) = "white" {}
        _Clearcoat ("Vernik", Range(0,1)) = 0
        _DayOff ("Gunduz soner", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Off
        CGPROGRAM
        #pragma surface surf LRCar fullforwardshadows addshadow nometa
        #pragma target 3.0
        #include "UnityPBSLighting.cginc"

        sampler2D _MainTex;
        sampler2D _EmissionMap;
        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _EmissionColor;
        half _Clearcoat;
        half _DayOff;
        float _LRDay;              // global: 0 gece .. 1 gunduz

        // global (WorldManager): yansima probu merkezi ve sokak olcusunde kutu (w > 0.5 ise acik)
        float4 _LRProbeCenter;
        float4 _LRBoxMin;
        float4 _LRBoxMax;

        // vernik puruzlulugu (alfa = puruzluluk^2 degil, dogrudan GGX alfa)
        #define LR_CC_ALPHA 0.035
        #define LR_CC_MIP 0.45

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
        };

        struct SurfaceOutputLR
        {
            fixed3 Albedo;
            float3 Normal;
            half3 Emission;
            half Metallic;
            half Smoothness;
            half Occlusion;
            fixed Alpha;
            half Flake;      // pul parlama maskesi (0..1)
            float3 FlakeN;   // pul normali (dunya)
        };

        inline float LRPow5(float x) { float x2 = x * x; return x2 * x2 * x; }

        // isinsiz hash (mobilde sin hassasiyet sorunu yok)
        inline float3 LRHash33(float3 p)
        {
            float3 p3 = frac(p * float3(0.1031, 0.1030, 0.0973));
            p3 += dot(p3, p3.yxz + 33.33);
            return frac((p3.xxy + p3.yxx) * p3.zyx);
        }

        // Sokak kutusuna gore yansima yonu duzeltmesi. Kutu disinda ya da probdan uzakta sonsuz kup kullanilir.
        inline float3 LRBoxDir(float3 r, float3 wp)
        {
            if (_LRBoxMax.w > 0.5)
            {
                float3 rs = r + step(abs(r), 1e-5) * 1e-5;
                float3 tMax = (_LRBoxMax.xyz - wp) / rs;
                float3 tMin = (_LRBoxMin.xyz - wp) / rs;
                float3 t;
                t.x = rs.x > 0.0 ? tMax.x : tMin.x;
                t.y = rs.y > 0.0 ? tMax.y : tMin.y;
                t.z = rs.z > 0.0 ? tMax.z : tMin.z;
                float fa = min(min(t.x, t.y), t.z);
                float3 ins = step(_LRBoxMin.xyz, wp) * step(wp, _LRBoxMax.xyz);
                // prob eski konumda kaldiysa (yuksek hiz) projeksiyonu yumusakca birak
                float w = ins.x * ins.y * ins.z * saturate(2.0 - abs(wp.z - _LRProbeCenter.z) / 30.0);
                float3 pr = wp + r * max(fa, 0.0) - _LRProbeCenter.xyz;
                r = lerp(r, pr, w);
            }
            return r;
        }

        inline half3 LRSampleEnv(float3 r, float3 wp, half mip)
        {
            r = LRBoxDir(r, wp);
            half4 rgbm = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, mip);
            return DecodeHDR(rgbm, unity_SpecCube0_HDR);
        }

        inline half4 LightingLRCar(SurfaceOutputLR s, float3 viewDir, UnityGI gi)
        {
            s.Normal = normalize(s.Normal);
            half oneMinusReflectivity;
            half3 specColor;
            half3 diffColor = DiffuseAndSpecularFromMetallic(s.Albedo, s.Metallic, specColor, oneMinusReflectivity);
            half outputAlpha;
            diffColor = PreMultiplyAlpha(diffColor, s.Alpha, oneMinusReflectivity, outputAlpha);
            // taban katman: her kademede GGX (mobil BRDF2/3 "karton" gorunumunu onler)
            half4 c = BRDF1_Unity_PBS(diffColor, specColor, oneMinusReflectivity, s.Smoothness, s.Normal, viewDir, gi.light, gi.indirect);
            c.a = outputAlpha;

            float3 N = s.Normal;
            float3 L = gi.light.dir;
            float3 hv = L + viewDir;
            float3 H = hv * rsqrt(max(dot(hv, hv), 0.001));
            float nl = saturate(dot(N, L));
            float nh = saturate(dot(N, H));
            float lh = saturate(dot(L, H));

            if (_Clearcoat > 0.001)
            {
                // vernik: tabani kendi fresneli kadar zayiflatir, ustune keskin GGX lobu ekler
                float nv = saturate(abs(dot(N, viewDir)));
                float fcv = (0.04 + 0.96 * LRPow5(1.0 - nv)) * _Clearcoat;
                float a2 = LR_CC_ALPHA * LR_CC_ALPHA;
                float d = nh * nh * (a2 - 1.0) + 1.0;
                float D = a2 / (UNITY_PI * d * d + 1e-7);
                float V = 0.25 / max(lh * lh, 0.05);              // Kelemen gorunurluk
                float F = 0.04 + 0.96 * LRPow5(1.0 - lh);
                float spec = min(D * V * F * UNITY_PI * nl, 48.0);
                c.rgb = c.rgb * (1.0 - fcv) + gi.light.color * (spec * _Clearcoat);
            }

            // metalik pullar: dar lob, rastgele egik pul normalleri -> isik yakininda ince parilti
            if (s.Flake > 0.001)
            {
                float fh = saturate(dot(s.FlakeN, H));
                float sp = pow(fh, 350.0) * nl * s.Flake;
                c.rgb += gi.light.color * (specColor + 0.25) * (sp * 3.0);
            }
            return c;
        }

        inline void LightingLRCar_GI(SurfaceOutputLR s, UnityGIInput data, inout UnityGI gi)
        {
            float3 n = normalize(s.Normal);
            gi = UnityGI_Base(data, s.Occlusion, n);
            // taban katman ortam yansimasi: puruzluluga gore mip + sokak kutusu projeksiyonu
            half pr = 1.0 - s.Smoothness;
            half mip = pr * (1.7 - 0.7 * pr) * 6.0;
            float3 r = reflect(-data.worldViewDir, n);
            gi.indirect.specular = LRSampleEnv(r, data.worldPos, mip) * s.Occlusion;
        }

        void surf (Input IN, inout SurfaceOutputLR o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float3 wp = IN.worldPos;
            float3 v = normalize(_WorldSpaceCameraPos - wp);
            float3 n = normalize(IN.worldNormal);
            n = dot(n, v) < 0.0 ? -n : n;      // cift yuzlu parcalar

            // zemine yakin ortam kararmasi (sadece dolayli isik): yukari bakan yuzeyler (yol, kaput) etkilenmez
            half low = 1.0 - smoothstep(0.0, 0.6, wp.y);
            half ao = 1.0 - low * 0.5 * (1.0 - saturate(n.y));
            ao *= 1.0 - saturate(-n.y) * 0.35 * (1.0 - smoothstep(0.0, 1.0, wp.y));   // arac alti / asagi bakan
            o.Occlusion = ao;

            // vernikli metalik boyada taban katman biraz daha mat: derinlik hissi (keskin yansima vernikte)
            half cm = _Clearcoat * _Metallic;
            o.Smoothness = _Glossiness * (1.0 - 0.22 * cm);
            o.Metallic = _Metallic;

            // pullar: nesne uzayinda (arac hareket edince kaymaz), metre olcusunde ~7 mm hucre
            o.Flake = 0;
            o.FlakeN = n;
            half3 alb = c.rgb;
            if (cm > 0.01)
            {
                float sc = length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x));
                float3 op = mul(unity_WorldToObject, float4(wp, 1.0)).xyz * sc;
                float3 h = LRHash33(floor(op * 140.0) + 17.0);
                float dist = distance(_WorldSpaceCameraPos, wp);
                half fade = saturate(1.8 - dist * 0.13);   // uzakta titresim olmasin
                o.Flake = step(0.5, h.x) * fade * cm;
                o.FlakeN = normalize(n + (h - 0.5) * 0.6);
                alb *= 1.0 + (h.y - 0.5) * 0.08 * fade * cm;   // ince tanecik
            }
            o.Albedo = alb;

            half3 e = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb * (1.0 - 0.88 * _LRDay * _DayOff);
            // vernik ortam yansimasi: kendi fresneli, keskin mip, kutu projeksiyonu
            if (_Clearcoat > 0.001)
            {
                float nv = saturate(dot(n, v));
                half f = 0.04 + 0.96 * LRPow5(1.0 - nv);
                float3 r = reflect(-v, n);
                half3 env = LRSampleEnv(r, wp, LR_CC_MIP);
                e += env * (f * _Clearcoat * lerp(0.5, 1.0, ao));
            }
            o.Emission = e;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
