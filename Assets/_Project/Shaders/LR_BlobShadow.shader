// LR / Istanbul Sokak Yarislari - Arac altindaki temas golgesi (araci yola "yapistirir").
Shader "LR/BlobShadow"
{
    Properties
    {
        _MainTex ("Golge", 2D) = "white" {}
        _Strength ("Koyuluk", Range(0,1)) = 0.85
    }
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Offset -2, -2
        Blend DstColor Zero
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Strength;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * _Strength;
                return fixed4(1 - a, 1 - a, 1 - a, 1);
            }
            ENDCG
        }
    }
}
