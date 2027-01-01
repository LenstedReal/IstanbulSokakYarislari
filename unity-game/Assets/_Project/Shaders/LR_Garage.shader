// LR / Istanbul Sokak Yarislari - Garaj: pismis isik (genel + yalniz LR tabelasi) x doku + yansima.
// Gercek zamanli isik almaz; LR neonu _LRGaraj (0..1) ile yanip sonunce duvar, zemin ve esyalardaki isigi da degisir.
Shader "LR/Garage"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Doku (a: puruzsuzluk)", 2D) = "white" {}
        _LightA ("Genel Isik (a: yansitma)", 2D) = "black" {}
        _LightB ("LR Isigi", 2D) = "black" {}
        _Tile ("Metre Basina Doku", Float) = 0
        _Kind ("0 parca, 1 duvar, 2 zemin, 3 tabla", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _LightA, _LightB;
            sampler2D _LRReflTex;        // global: PlanarReflection
            float _LRReflOn;             // global: 0/1
            float _LRGaraj;              // global: LR neonunun parlakligi
            float4 _LRGarajKok;          // global: garajin dunya konumu
            float4 _LRProbeCenter, _LRBoxMin, _LRBoxMax;
            half4 _Color;
            float _Tile, _Kind;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wp : TEXCOORD1;
                float3 n : TEXCOORD2;
                float4 sp : TEXCOORD3;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal);
                o.sp = ComputeScreenPos(o.pos);
                return o;
            }

            half3 Env (float3 r, float3 wp, half mip)
            {
                float3 rs = r + step(abs(r), 1e-5) * 1e-5;
                float3 a = (_LRBoxMax.xyz - wp) / rs;
                float3 b = (_LRBoxMin.xyz - wp) / rs;
                float3 t = max(a, b);
                float fa = min(min(t.x, t.y), t.z);
                float3 d = wp + r * max(fa, 0.0) - _LRProbeCenter.xyz;
                half4 c = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, d, mip);
                return DecodeHDR(c, unity_SpecCube0_HDR);
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 la = tex2D(_LightA, i.uv);
                half3 lb = tex2D(_LightB, i.uv).rgb;
                half3 light = (la.rgb * la.rgb + lb * lb * _LRGaraj) * 6.0;   // kodlama: karekok, tavan 6

                float3 n = normalize(i.n);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                n = dot(n, v) < 0.0 ? -n : n;
                float x = 1.0 - saturate(dot(n, v));
                float x2 = x * x;
                float fr = x2 * x2 * x;

                half4 tex = half4(1, 1, 1, 1);
                if (_Tile > 0.0001)
                {
                    float3 q = (i.wp - _LRGarajKok.xyz) * _Tile;
                    float2 st = _Kind > 1.5 ? q.zx : (abs(n.x) > 0.5 ? q.zy : q.xy);
                    tex = tex2D(_MainTex, st);
                }
                half3 col = tex.rgb * _Color.rgb * light;

                if (_Kind > 1.5)
                {
                    // zemin ve doner tabla: canli duzlem yansimasi (araba ve LR tabelasi), uzaga dogru dagilir
                    float amt = _Kind > 2.5 ? 0.07 + 0.75 * fr : (0.04 + 0.96 * fr) * tex.a * tex.a * 0.8;
                    float2 suv = i.sp.xy / max(i.sp.w, 0.0001);
                    float k = _Kind > 2.5 ? 0.004 : 0.009;
                    half3 rf = tex2D(_LRReflTex, suv).rgb * 0.34;
                    rf += tex2D(_LRReflTex, suv + float2(k * 0.5, k)).rgb * 0.22;
                    rf += tex2D(_LRReflTex, suv + float2(-k * 0.5, k)).rgb * 0.22;
                    rf += tex2D(_LRReflTex, suv + float2(0, k * 2.4)).rgb * 0.22;
                    half3 env = Env(reflect(-v, n), i.wp, 3.0);
                    col += lerp(env, rf, saturate(_LRReflOn)) * amt;
                }
                else if (_Kind < 0.5)
                {
                    float amt = la.a + (1.0 - la.a) * fr * 0.35;
                    col += Env(reflect(-v, n), i.wp, 2.5) * amt;
                }
                return half4(col, 1);
            }
            ENDCG
        }
    }
}
