// LR / Istanbul Sokak Yarislari - PBR (Built-in RP surface shader). Arac boyasi, bina, objeler.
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
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        sampler2D _EmissionMap;
        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _EmissionColor;
        half _Clearcoat;
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
        };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            half3 e = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
            // Vernik: kenarlarda ek ortam yansimasi (fresnel)
            if (_Clearcoat > 0.001)
            {
                float3 v = normalize(_WorldSpaceCameraPos - IN.worldPos);
                float3 n = normalize(IN.worldNormal);
                float nv = abs(dot(n, v));
                float f = 0.04 + 0.96 * pow(1.0 - nv, 5.0);
                float3 r = reflect(-v, n * sign(dot(n, v) + 1e-4));
                half3 env = DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, r, 0), unity_SpecCube0_HDR);
                e += env * f * _Clearcoat * 0.55;
            }
            o.Emission = e;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
