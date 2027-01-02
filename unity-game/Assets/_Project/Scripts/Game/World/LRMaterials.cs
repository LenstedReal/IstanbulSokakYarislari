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
            float sm = Mathf.Clamp01(smooth);
            // isme gore gercekci malzeme degerleri (boya, lastik, cam, krom, plastik...)
            bool tuned = kind != MatKind.Road && kind != MatKind.Unlit && Tune(name, ref baseCol, ref metal, ref sm, ref clearcoat);
            if (!tuned && clearcoat > 0f) sm = Mathf.Lerp(sm, 0.96f, 0.6f * clearcoat);
            // glTF renkleri dogrusal; proje Linear renk uzayinda, Unity Color ozellikleri gama girdisi bekler
            m.SetColor("_Color", baseCol.gamma);
            if (baseTex != null) m.SetTexture("_MainTex", baseTex);
            m.SetFloat("_Metallic", Mathf.Clamp01(metal));
            m.SetFloat("_Glossiness", Mathf.Clamp01(sm));
            m.SetFloat("_Clearcoat", Mathf.Clamp01(clearcoat));
            if (emisTex != null)
            {
                m.SetTexture("_EmissionMap", emisTex);
                m.SetColor("_EmissionColor", emis.maxColorComponent > 0f ? emis : Color.white);
            }
            else m.SetColor("_EmissionColor", emis * 2.2f);   // far/stop/fener: bloom icin HDR
            if (kind == MatKind.Fade) m.renderQueue = 3000;
            return m;
        }

        static bool Has(string n, string a) { return n.IndexOf(a, System.StringComparison.Ordinal) >= 0; }

        /// <summary>Malzeme adina gore deger duzeltmesi. Taninan bir sinifsa true doner.</summary>
        static bool Tune(string name, ref Color col, ref float metal, ref float sm, ref float cc)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            // surucu kaski: koyu antrasit + ince parlaklik (sari kask cam arkasindan cizgi film figuru gibi gorunuyordu)
            // agac yapraklari: mat koyu yesil (lamba altinda zeytin rengi parlak top gibi gorunmesin)
            if (Has(n, "yaprak")) { col = new Color(0.050f, 0.095f, 0.035f, 1f); metal = 0f; sm = 0.04f; cc = 0f; return true; }
            if (n == "helmet") { col = new Color(0.07f, 0.07f, 0.08f, 1f); metal = 0.35f; sm = 0.8f; cc = 0.6f; return true; }
            // govde boyasi: tam vernik, parlak; metaliklik glTF'den (pul miktari buna bagli)
            if (Has(n, "paint") || Has(n, "body") || Has(n, "boya") || Has(n, "govde"))
            {
                cc = 0.91f;
                metal = Mathf.Clamp(metal, 0f, 0.75f);
                sm = 0.755f;
                return true;
            }
            // lastik: koyu, puruzlu, parlamaz
            if (Has(n, "tire") || Has(n, "tyre") || Has(n, "lastik") || Has(n, "rubber"))
            {
                float a = col.a;
                col = Color.Lerp(col, new Color(0.028f, 0.028f, 0.03f), 0.55f);
                col.a = a;
                metal = 0f; sm = 0.16f; cc = 0f;
                return true;
            }
            // cam: cok puruzsuz dielektrik
            if (Has(n, "glass") || n == "cam" || n.EndsWith("_cam") || Has(n, "window") || Has(n, "visor"))
            {
                metal = n == "visor" ? Mathf.Min(metal, 0.6f) : 0f;
                sm = 0.97f; cc = 0f;
                return true;
            }
            // krom / parlak metal susler
            if (n == "metal" || Has(n, "chrome") || Has(n, "krom") || n == "lens" || n == "hl_house")
            {
                metal = 1f; sm = n == "hl_house" ? 0.9f : 0.95f; cc = 0f;
                return true;
            }
            // plastik / kaucuk susler, izgara, bosluklar (kirpilmis siyah plastik)
            if (Has(n, "trim") || Has(n, "plastic") || Has(n, "plastik") || Has(n, "liner") || n == "gap" || Has(n, "grille"))
            {
                metal = 0f;
                sm = n == "gap" ? 0.1f : Has(n, "liner") ? 0.18f : Has(n, "grille") ? 0.38f : 0.42f;
                cc = 0f;
                return true;
            }
            // jant: islenmis/boyali metal
            if (n == "rim" || Has(n, "wheel") || Has(n, "jant"))
            {
                metal = Mathf.Max(metal, 0.85f); sm = 0.74f; cc = 0f;
                return true;
            }
            // karbon: vernikli dokuma
            if (Has(n, "carbon") || Has(n, "karbon"))
            {
                metal = Mathf.Min(metal, 0.2f); sm = 0.86f; cc = 0.8f;
                return true;
            }
            // fren diski ve kaliper
            if (n == "rotor") { metal = 0.95f; sm = 0.55f; cc = 0f; return true; }
            if (n == "caliper") { metal = 0.1f; sm = 0.82f; cc = 0.6f; return true; }
            // ic mekan / kumas
            if (n == "interior" || n == "seat" || n == "suit")
            {
                metal = 0f; sm = Mathf.Min(sm, 0.3f); cc = 0f;
                return true;
            }
            return false;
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
                // 2 x 2 kare, kare basina 32 piksel ve mip: hizla gecerken titremez, uzakta griye donmez
                _checker = new Texture2D(64, 64, TextureFormat.RGBA32, true);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                        _checker.SetPixel(x, y, ((x / 32 + y / 32) & 1) == 0 ? new Color(0.86f, 0.86f, 0.86f) : new Color(0.04f, 0.04f, 0.045f));
                _checker.filterMode = FilterMode.Trilinear;
                _checker.anisoLevel = 8;
                _checker.wrapMode = TextureWrapMode.Repeat;
                _checker.Apply(true, true);
                return _checker;
            }
        }
    }
}
