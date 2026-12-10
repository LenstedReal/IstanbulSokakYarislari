// LR / Istanbul Sokak Yarislari - Toplamali parcacik/alev (egzoz alevi, nitro, yagmur, far huzmesi).
Shader "LR/Additive"
{
    Properties
    {
        _MainTex ("Doku", 2D) = "white" {}
        [HDR] _TintColor ("Renk", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _TintColor;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color; return o; }
            half4 frag (v2f i) : SV_Target
            {
                half4 t = tex2D(_MainTex, i.uv);
                half a = t.a * i.color.a;
                return half4(t.rgb * i.color.rgb * _TintColor.rgb * a * _TintColor.a, 0);
            }
            ENDCG
        }
    }
}
