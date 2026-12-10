// LR / Istanbul Sokak Yarislari - Saydam PBR (arac camlari, durak camlari).
Shader "LR/LitFade"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,0.7)
        _MainTex ("Albedo", 2D) = "white" {}
        _Metallic ("Metalik", Range(0,1)) = 0
        _Glossiness ("Puruzsuzluk", Range(0,1)) = 0.95
        [HDR] _EmissionColor ("Isima", Color) = (0,0,0,1)
        _EmissionMap ("Isima Dokusu", 2D) = "white" {}
        _Clearcoat ("Vernik", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        LOD 300
        Cull Off
        ZWrite Off
        CGPROGRAM
        #pragma surface surf Standard alpha:premul
        #pragma target 3.0
        sampler2D _MainTex;
        sampler2D _EmissionMap;
        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _EmissionColor;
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
            float3 v = normalize(_WorldSpaceCameraPos - IN.worldPos);
            float nv = abs(dot(normalize(IN.worldNormal), v));
            // camlar kenarda daha opak gorunur (fresnel)
            o.Alpha = saturate(c.a + (1.0 - c.a) * pow(1.0 - nv, 4.0) * 0.8);
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
        }
        ENDCG
    }
    FallBack "Transparent/Diffuse"
}
