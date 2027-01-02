// LR / Istanbul Sokak Yarislari - Built-in RP ekran efekti: bloom, ACES ton esleme, renk, vinyet, hiz bulanikligi.
using UnityEngine;

namespace LR.Game
{
    [RequireComponent(typeof(Camera))]
    public sealed class PostFX : MonoBehaviour
    {
        public float Threshold = 1.30f;
        public float Intensity = 0.20f;
        public float Saturation = 1.04f;  // hafif; sodyum isiklarini turuncuya itmesin
        public float Contrast = 1.06f;    // orta tona gore us egrisi (siyah sabit)
        public float Exposure = 1f;       // gunduz kisilir: asfalt ve panolar beyaza kacmaz
        public float Vignette = 0.14f;    // ince kenar kararmasi
        public float SpeedBlur;          // RaceCamera ayarlar (0..1)
        public Color Tint = new Color(0.99f, 1f, 1.015f);   // notr, cok hafif serin; turuncu kayma yok
        public float BloomSaturation = 0.7f;  // parlama rengi kismen notrlenir (turuncu hale olmaz)
        public int Iterations = 5;

        Material _mat;
        readonly RenderTexture[] _chain = new RenderTexture[8];

        void OnEnable()
        {
            var sh = Shader.Find("Hidden/LR/PostFX");
            if (sh == null)
            {
                var refm = Resources.Load<Material>("ShaderRefs/LR_PostFX");
                if (refm != null) sh = refm.shader;
            }
            if (sh == null || !sh.isSupported) { enabled = false; return; }
            _mat = new Material(sh);
            _mat.hideFlags = HideFlags.HideAndDontSave;
        }

        void OnDisable()
        {
            if (_mat != null) Destroy(_mat);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (_mat == null) { Graphics.Blit(src, dst); return; }
            _mat.SetFloat("_Threshold", Threshold);
            _mat.SetFloat("_Intensity", Intensity);
            _mat.SetFloat("_Saturation", Saturation);
            _mat.SetFloat("_Contrast", Contrast);
            _mat.SetFloat("_Vignette", Vignette);
            _mat.SetFloat("_Blur", SpeedBlur);
            _mat.SetFloat("_Exposure", Exposure);
            _mat.SetColor("_Tint", Tint);
            _mat.SetFloat("_BloomSat", BloomSaturation);

            if (Intensity <= 0.001f || Iterations <= 0)
            {
                // parlama kapali: yalnizca ton esleme ve renk (beyazlar patlamasin)
                _mat.SetTexture("_BloomTex", Texture2D.blackTexture);
                Graphics.Blit(src, dst, _mat, 3);
                return;
            }
            int w = src.width / 2, h = src.height / 2;
            var fmt = src.format;
            int n = Mathf.Clamp(Iterations, 1, _chain.Length);
            RenderTexture cur = RenderTexture.GetTemporary(w, h, 0, fmt);
            Graphics.Blit(src, cur, _mat, 0);
            _chain[0] = cur;
            int made = 1;
            for (int i = 1; i < n; i++)
            {
                w /= 2; h /= 2;
                if (w < 4 || h < 4) break;
                var next = RenderTexture.GetTemporary(w, h, 0, fmt);
                Graphics.Blit(cur, next, _mat, 1);
                _chain[i] = next; cur = next; made++;
            }
            for (int i = made - 2; i >= 0; i--)
            {
                Graphics.Blit(cur, _chain[i], _mat, 2);
                cur = _chain[i];
            }
            _mat.SetTexture("_BloomTex", cur);
            Graphics.Blit(src, dst, _mat, 3);
            for (int i = 0; i < made; i++) { RenderTexture.ReleaseTemporary(_chain[i]); _chain[i] = null; }
        }
    }
}
