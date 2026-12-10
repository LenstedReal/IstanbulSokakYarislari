// LR / Istanbul Sokak Yarislari - Malzeme fabrikasi. Sadece kendi shader'larimizi kullanir
// (Assets/_Project/Shaders). Shader'lar "Always Included Shaders" listesine ProjectSetup tarafindan eklenir;
// ayrica Resources/ShaderRefs altindaki malzemeler sayesinde build'e her zaman girer.
using UnityEngine;

namespace LR.Game
{
    public enum MatKind { Lit, Fade, Unlit, Road }

    public static class LRMaterials
    {
        static Shader _lit, _fade, _unlit, _road, _shadow, _add;
        static Material _fallback;

        public static Shader Find(string name)
        {
            var s = Shader.Find(name);
            if (s == null)
            {
                // Resources/ShaderRefs icindeki referans malzemeden al (build'de shader kesin yuklenir)
                var m = Resources.Load<Material>("ShaderRefs/" + name.Replace("LR/", "LR_"));
                if (m != null) s = m.shader;
            }
            if (s == null) s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Unlit/Color");
            return s;
        }

        public static Shader Lit { get { return _lit != null ? _lit : (_lit = Find("LR/Lit")); } }
        public static Shader FadeS { get { return _fade != null ? _fade : (_fade = Find("LR/LitFade")); } }
        public static Shader UnlitS { get { return _unlit != null ? _unlit : (_unlit = Find("LR/Unlit")); } }
        public static Shader RoadS { get { return _road != null ? _road : (_road = Find("LR/WetRoad")); } }
        public static Shader ShadowS { get { return _shadow != null ? _shadow : (_shadow = Find("LR/BlobShadow")); } }
        public static Shader AdditiveS { get { return _add != null ? _add : (_add = Find("LR/Additive")); } }

        public static Material Fallback
        {
            get
            {
                if (_fallback == null) { _fallback = new Material(Lit); _fallback.name = "fallback"; }
                return _fallback;
            }
        }

        public static Material Create(MatKind kind, string name, Color baseCol, Texture2D baseTex, float metal, float smooth,
                                      Color emis, Texture2D emisTex, float clearcoat)
        {
            Shader sh = kind == MatKind.Fade ? FadeS : kind == MatKind.Unlit ? UnlitS : kind == MatKind.Road ? RoadS : Lit;
            var m = new Material(sh);
            m.name = name;
            // glTF renkleri dogrusal; proje Linear renk uzayinda, Unity Color ozellikleri gama girdisi bekler
            m.SetColor("_Color", baseCol.gamma);
            if (baseTex != null) m.SetTexture("_MainTex", baseTex);
            m.SetFloat("_Metallic", Mathf.Clamp01(metal));
            float sm = Mathf.Clamp01(smooth);
            if (clearcoat > 0f) sm = Mathf.Lerp(sm, 0.96f, 0.6f * clearcoat);
            m.SetFloat("_Glossiness", sm);
            m.SetFloat("_Clearcoat", clearcoat);
            if (emisTex != null)
            {
                m.SetTexture("_EmissionMap", emisTex);
                m.SetColor("_EmissionColor", emis.maxColorComponent > 0f ? emis : Color.white);
            }
            else m.SetColor("_EmissionColor", emis * 2.2f);   // far/stop/fener: bloom icin HDR
            if (kind == MatKind.Fade) m.renderQueue = 3000;
            return m;
        }

        public static Material Additive(Texture tex, Color tint)
        {
            var m = new Material(AdditiveS);
            if (tex != null) m.SetTexture("_MainTex", tex);
            m.SetColor("_TintColor", tint);
            return m;
        }

        // ---- prosedurel dokular
        static Texture2D _radial, _streak, _checker, _soft;

        public static Texture2D Radial
        {
            get
            {
                if (_radial != null) return _radial;
                const int N = 128;
                _radial = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (3f - 2f * a);
                        _radial.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                _radial.wrapMode = TextureWrapMode.Clamp;
                _radial.Apply(false, true);
                return _radial;
            }
        }

        /// <summary>Arac altindaki temas golgesi: dikdortgene yakin yumusak elips.</summary>
        public static Texture2D Soft
        {
            get
            {
                if (_soft != null) return _soft;
                const int N = 128;
                _soft = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = Mathf.Abs((x + 0.5f) / N * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / N * 2f - 1f);
                        float d = Mathf.Pow(Mathf.Pow(dx, 4f) + Mathf.Pow(dy, 4f), 0.25f);
                        float a = Mathf.Clamp01((1f - d) / 0.45f);
                        _soft.SetPixel(x, y, new Color(1, 1, 1, a * a));
                    }
                _soft.wrapMode = TextureWrapMode.Clamp;
                _soft.Apply(false, true);
                return _soft;
            }
        }

        public static Texture2D Streak
        {
            get
            {
                if (_streak != null) return _streak;
                _streak = new Texture2D(8, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        float ax = 1f - Mathf.Abs((x + 0.5f) / 8f * 2f - 1f);
                        float ay = Mathf.Sin((y + 0.5f) / 64f * Mathf.PI);
                        _streak.SetPixel(x, y, new Color(1, 1, 1, ax * ay));
                    }
                _streak.wrapMode = TextureWrapMode.Clamp;
                _streak.Apply(false, true);
                return _streak;
            }
        }

        public static Texture2D Checker
        {
            get
            {
                if (_checker != null) return _checker;
                _checker = new Texture2D(16, 4, TextureFormat.RGBA32, false);
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 16; x++)
                        _checker.SetPixel(x, y, ((x + y) & 1) == 0 ? new Color(0.92f, 0.92f, 0.92f) : new Color(0.05f, 0.05f, 0.05f));
                _checker.filterMode = FilterMode.Point;
                _checker.wrapMode = TextureWrapMode.Repeat;
                _checker.Apply(false, true);
                return _checker;
            }
        }
    }
}
