// LR / Istanbul Sokak Yarislari - Maskeli seyirci kalabaligi. Butun grup tek cizimdir; ziplama, alkis,
// yumruk, bayrak sallama ve arabaya bakma hareketi kosede (vertex) hesaplanir. Agi Crowd.cs kurar.
//   vertex   : kisi ekseninde nokta (ayak y=0, on +z)      color : renk (gama), a = isima
//   texcoord : x parca (0 govde 1 bacak 2 ust kol 3 on kol 4 kafa 5 sabit)  y yan (-1/+1)  z faz  w stil
//   texcoord1: x,z kisinin yeri   z yon (rad)   w boy
Shader "LR/Crowd"
{
    Properties
    {
        _Cheer ("Cosku", Range(0,1)) = 0.2
        _Pass ("Araba gecerken ek cosku", Range(0,1)) = 1
        _Glow ("Led isimasi", Float) = 2.2
        _BaseY ("Kaldirim yuksekligi", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard vertex:vert addshadow noforwardadd nolightmap nodynlightmap nometa exclude_path:deferred exclude_path:prepass
        #pragma target 3.0

        half _Cheer, _Pass, _Glow, _BaseY;
        float4 _LRCrowdCar;      // xyz: izlenen araba, w: 1 ise var
        half4 _LRCrowdLight;     // sahne projektoru (start kulesiyle renk degistirir)

        struct Input
        {
            half4 color : COLOR;
            float3 worldNormal;
        };

        static const float TP = 6.2831853;

        float3 RX(float3 p, float3 c, float a) { float s, k; sincos(a, s, k); p -= c; return float3(p.x, p.y * k + p.z * s, p.z * k - p.y * s) + c; }
        float3 RZ(float3 p, float3 c, float a) { float s, k; sincos(a, s, k); p -= c; return float3(p.x * k - p.y * s, p.y * k + p.x * s, p.z) + c; }
        float3 RY(float3 p, float3 c, float a) { float s, k; sincos(a, s, k); p -= c; return float3(p.x * k + p.z * s, p.y, p.z * k - p.x * s) + c; }

        void vert (inout appdata_full v)
        {
            float part = v.texcoord.x, side = v.texcoord.y, ph = v.texcoord.z, st = v.texcoord.w;
            float3 p = v.vertex.xyz, n = v.normal, O = float3(0, 0, 0);
            if (part < 4.5)
            {
                float4 who = v.texcoord1;
                float3 org = float3(unity_ObjectToWorld[0].w, unity_ObjectToWorld[1].w, unity_ObjectToWorld[2].w);
                float2 d = _LRCrowdCar.xz - (org.xz + who.xy);
                float look = 0, yakin = 0;
                if (_LRCrowdCar.w > 0.5)
                {
                    look = atan2(d.x, d.y) - who.z;
                    look = clamp(look - TP * floor((look + UNITY_PI) / TP), -1.1, 1.1);
                    yakin = exp(-d.y * d.y / 90.0) * _Pass;
                }
                float c = max(saturate(_Cheer), yakin);
                float t = _Time.y;
                float f = 1.25 + 0.35 * frac(ph * 7.13);
                float u = frac(t * f + ph);
                float j = saturate((c - 0.30) / 0.45);
                float air = saturate(u / 0.60);                       // cevrimin %60'i havada, %40'i dizde yaylanma
                float hop = j * (0.15 + 0.15 * frac(ph * 3.7)) * 4.0 * air * (1.0 - air);
                float sq = j * 0.13 * sin(UNITY_PI * saturate((u - 0.60) / 0.40));
                float idle = (1.0 - j) * 0.012 * sin(TP * (t * 0.8 + ph));
                float hit = sin(TP * (t * f + ph));
                float slow = sin(TP * (t * 0.35 + ph * 1.7));

                if (part > 1.5 && part < 3.5)
                {
                    float3 sh = float3(side * 0.205, 1.385, 0), el = float3(side * 0.245, 1.115, 0);
                    float a = 0.12 + 0.05 * slow, b = 0.06, e = 0.25;
                    float k = saturate((c - 0.12) / 0.5);
                    float A = 0, B = 0, E = 0;
                    if (st < 0.5) { A = 2.75 + 0.25 * hit; B = 0.30; E = 0.35 - 0.3 * hit; }                                       // iki kol havada
                    else if (st < 1.5) { A = 2.05 + 0.10 * hit; B = -0.02 + 0.17 * abs(sin(TP * (t * 2.2 + ph))); E = 0.95; }      // alkis
                    else if (st < 2.5)                                                                                            // telefonla ceker
                    {
                        if (side > 0) { A = 1.15 + 0.03 * slow; B = -0.26; E = 1.05; k = 1; }
                        else { A = 2.7 + 0.3 * hit; B = 0.25; E = 0.3; }
                    }
                    else if (st < 3.5)                                                                                            // yumruk
                    {
                        if (side > 0) { A = 2.35 + 0.45 * hit; B = 0.12; E = 0.9 - 0.75 * hit; }
                        else { A = 0.45; B = 0.35; E = 1.5; }
                    }
                    else                                                                                                          // bayrak
                    {
                        if (side > 0) { A = 2.55; B = 0.10 + 0.42 * sin(TP * (t * 0.9 + ph)); E = 0.15; k = max(k, 0.75); }
                        else { A = 1.9 + 0.5 * hit; B = 0.3; E = 0.7; }
                    }
                    a = lerp(a, A, k); b = lerp(b, B, k) * side; e = lerp(e, E, k);
                    if (part > 2.5) { p = RX(p, el, e); n = RX(n, O, e); }
                    p = RX(RZ(p, sh, b), sh, a);
                    n = RX(RZ(n, O, b), O, a);
                }
                else if (part > 3.5)
                {
                    float nod = 0.06 * c - 0.10 * hit * j - 0.03 * slow;
                    float yw = look * 0.55 + 0.12 * slow * (1.0 - c);
                    float3 nk = float3(0, 1.5, 0);
                    p = RY(RX(p, nk, nod), nk, yw);
                    n = RY(RX(n, O, nod), O, yw);
                }

                float up = 0;
                if (part > 0.5 && part < 1.5)
                {
                    float h = saturate(p.y / 0.86);
                    p.y *= 1.0 - sq / 0.86;
                    p.z += (sq * 1.7 - hop * 0.35 * (1.0 - h)) * sin(UNITY_PI * h) - hop * 0.30 * (1.0 - h);
                    up = p.y > 0.5 ? 1.0 : 0.0;
                }
                else
                {
                    p.y -= sq;
                    p.x += saturate((p.y - 0.8) / 0.7) * (0.035 * slow + 0.03 * c * sin(TP * (t * f * 0.5 + ph)));
                    p = RY(p, O, look * 0.35);
                    n = RY(n, O, look * 0.35);
                    up = 1.0;
                }
                p.y += hop + idle * up;
                p = RY(p * who.w, O, who.z) + float3(who.x, _BaseY, who.y);
                n = RY(n, O, who.z);
            }
            v.vertex.xyz = p;
            v.normal = n;
            v.tangent = float4(1, 0, 0, 1);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half3 c = IN.color.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            half glow = IN.color.a;
            half lum = dot(c, half3(0.3, 0.6, 0.1));
            o.Albedo = c * (1.0 - glow);
            o.Metallic = 0;
            o.Smoothness = lum < 0.012 ? 0.8 : 0.35;         // vizor camlari parlak, kumas mat
            half3 n = normalize(IN.worldNormal);
            half wrap = saturate(dot(n, normalize(half3(0.75, 0.62, 0.15))) * 0.7 + 0.3);
            o.Emission = c * glow * _Glow + c * (1.0 - glow) * _LRCrowdLight.rgb * wrap;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
