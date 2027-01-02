// LR / Istanbul Sokak Yarislari - Isiksiz arka plan (silüet bandi).
Shader "LR/Unlit"
{
    Properties
    {
        _Color ("Renk", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        [HDR] _EmissionColor ("Isima", Color) = (1,1,1,1)
        _EmissionMap ("Isima Dokusu", 2D) = "white" {}
        _Metallic ("Metalik", Range(0,1)) = 0
        _Glossiness ("Puruzsuzluk", Range(0,1)) = 0
        _Clearcoat ("Vernik", Range(0,1)) = 0
        _HazeColor ("Pus (a = miktar)", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _EmissionMap;
            float4 _EmissionMap_ST;
            half4 _EmissionColor;
            half4 _HazeColor;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _EmissionMap);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                half4 c = tex2D(_EmissionMap, i.uv);
                c.rgb *= _EmissionColor.rgb;
                c.rgb = lerp(c.rgb, _HazeColor.rgb, _HazeColor.a);
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
}
