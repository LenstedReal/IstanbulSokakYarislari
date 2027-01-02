// LR / Istanbul Sokak Yarislari - Bloom + renk derecelendirme + vinyet + hiz bulanikligi (PostFX.cs).
Shader "Hidden/LR/PostFX"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold;
    float _Intensity;
    float _Saturation;
    float _Contrast;
    float _Vignette;
    float _Exposure;
    float _Blur;        // 0..1 kenar hareket bulanikligi (yatay)
    float4 _Tint;
    float _BloomSat;    // parlama doygunlugu (1 = oldugu gibi)
    half3 Pre(half3 c)
    {
        half br = max(c.r, max(c.g, c.b));
        half soft = clamp(br - _Threshold + 0.5, 0, 1);
        soft = soft * soft * 0.5;
        half contrib = max(soft, br - _Threshold) / max(br, 0.0001);
        return c * contrib;
    }
    half3 Box(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float2(-d, d).xxyy;
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass // 0 prefilter + ilk kucultme
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            half4 f (v2f_img i) : SV_Target { return half4(Pre(Box(i.uv, 1)), 1); }
            ENDCG
        }
        Pass // 1 kucultme
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            half4 f (v2f_img i) : SV_Target { return half4(Box(i.uv, 1), 1); }
            ENDCG
        }
        Pass // 2 buyutme (toplamali)
        {
            Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            half4 f (v2f_img i) : SV_Target { return half4(Box(i.uv, 0.5), 1); }
            ENDCG
        }
        Pass // 3 birlestirme
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment f
            half4 f (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                half3 c = tex2D(_MainTex, uv).rgb;
                if (_Blur > 0.001)
                {
                    float k = _Blur * saturate(abs(uv.y - 0.55) * 2.2 + abs(uv.x - 0.5) * 0.6) * 0.012;
                    half3 acc = c;
                    acc += tex2D(_MainTex, uv + float2(k, 0)).rgb;
                    acc += tex2D(_MainTex, uv - float2(k, 0)).rgb;
                    acc += tex2D(_MainTex, uv + float2(k * 2, 0)).rgb;
                    acc += tex2D(_MainTex, uv - float2(k * 2, 0)).rgb;
                    c = acc / 5;
                }
                half3 b = tex2D(_BloomTex, uv).rgb;
                half bl = dot(b, half3(0.2126, 0.7152, 0.0722));
                c += lerp(bl.xxx, b, _BloomSat) * _Intensity;
                c *= _Exposure;
                // ton esleme (ACES yaklasimi)
                c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
                half l = dot(c, half3(0.2126, 0.7152, 0.0722));
                c = lerp(l.xxx, c, _Saturation);
                // kontrast: orta ton (0.42) sabit us egrisi; siyah siyah kalir, golgeler ezilmez
                c = pow(max(c, 0.0) * (1.0 / 0.42), _Contrast) * 0.42;
                c = saturate(c * _Tint.rgb);
                float2 d = uv - 0.5;
                c *= 1 - _Vignette * smoothstep(0.08, 0.6, dot(d, d) * 1.6);
                // titrestirme: koyu gece gradyanlarinda bantlanmayi onler
                float2 px = uv * _ScreenParams.xy;
                float ign = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
                c += (ign - 0.5) / 255.0;
                return half4(c, 1);
            }
            ENDCG
        }
    }
}
