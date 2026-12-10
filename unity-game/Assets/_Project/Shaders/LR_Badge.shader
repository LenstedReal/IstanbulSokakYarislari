// LR / Istanbul Sokak Yarislari - Arac amblemi ve plakasi: keskin kenarli (alpha-test) PBR,
// normal haritasi (pah/kabartma), maske dokusu (R metalik, G puruzsuzluk). Gercek krom yansima icin
// ortam kup haritasini (yansima probu) kullanir.
Shader "LR/Badge"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Albedo (A = kesim)", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Gucu", Float) = 1
        _MaskTex ("Maske (R metal, G puruzsuzluk)", 2D) = "white" {}
        _Metallic ("Metalik", Range(0,1)) = 1
        _Glossiness ("Puruzsuzluk", Range(0,1)) = 1
        _Cutoff ("Kesim", Range(0,1)) = 0.5
        _EnvBoost ("Yansima Takviyesi", Range(0,3)) = 1.4
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 300
        Offset -1, -1
        CGPROGRAM
        #pragma surface surf Standard addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _MaskTex;
        fixed4 _Color;
        half _Metallic, _Glossiness, _Cutoff, _BumpScale, _EnvBoost;
        struct Input { float2 uv_MainTex; float3 worldRefl; INTERNAL_DATA };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            clip(c.a - _Cutoff);
            fixed4 m = tex2D(_MaskTex, IN.uv_MainTex);
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            o.Metallic = _Metallic * m.r;
            o.Smoothness = _Glossiness * m.g;
            o.Albedo = c.rgb;
            // gece sahnesinde kromun olu gorunmemesi icin ortam yansimasini hafif yukselt
            float3 r = WorldReflectionVector(IN, o.Normal);
            half3 env = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, (1 - o.Smoothness) * 6), unity_SpecCube0_HDR);
            o.Emission = env * c.rgb * o.Metallic * (_EnvBoost - 1) * 0.5;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}
