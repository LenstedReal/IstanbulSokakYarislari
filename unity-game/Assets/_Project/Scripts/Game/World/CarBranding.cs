// LR / Istanbul Sokak Yarislari - Yan cikartma malzemesi ve ortak dortgen.
// Plaka ve LR amblemi arac modellerinin icindedir (scripts/kimlik.py); burada ikinci bir kopya cizilmez.
using LR.Economy;
using UnityEngine;

namespace LR.Game
{
    public static class CarBranding
    {
        static Mesh _quad;

        public static Mesh SharedQuad { get { return Quad; } }
        static readonly Material[] _stickers = new Material[CarRig.StickerCount + 1];
        /// <summary>Yan cikartma malzemesi (Brand/cikartma_N), paylasilir.</summary>
        public static Material StickerMat(int id)
        {
            if (id < 1 || id > CarRig.StickerCount) return null;
            if (_stickers[id] == null) _stickers[id] = Mat("cikartma_" + id, 0f, 0.82f, 1.1f);
            return _stickers[id];
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> _stripes = new System.Collections.Generic.Dictionary<string, Material>();
        /// <summary>Duz renkli serit malzemesi, renk basina bir tane.</summary>
        public static Material StripeMat(string hex)
        {
            Material m;
            if (_stripes.TryGetValue(hex, out m) && m != null) return m;
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c)) return null;
            m = Flat("serit", Texture2D.whiteTexture, 0.82f);
            m.SetColor("_Color", c);
            _stripes[hex] = m;
            return m;
        }

        static Material Flat(string name, Texture2D tex, float gloss)
        {
            var sh = LRMaterials.Find("LR/Badge");
            var m = new Material(sh != null ? sh : LRMaterials.FadeS) { name = "LR_" + name };
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Glossiness", gloss); m.SetFloat("_EnvBoost", 1f); m.SetFloat("_Cutoff", 0.5f);
            return m;
        }

        // ---------- oyuncunun plakasi: siyah zemin, beyaz harf (Brand/plaka_harf: tek satir, 256 yuksek, harfler 160)
        static readonly System.Collections.Generic.Dictionary<string, Material> _plates = new System.Collections.Generic.Dictionary<string, Material>();
        static readonly int[] GlyphW = { 142, 134, 137, 136, 118, 115, 142, 148, 64, 118, 134, 115, 182, 147, 145, 136, 145, 134, 130, 130, 138, 138, 181, 134, 130, 128, 121, 121, 121, 121, 121, 121, 121, 121, 121, 121, 137, 142, 64, 145, 130, 138, 142, 147, 86, 67 };
        static byte[] _glyph;
        static int _glyphStride;

        public static Material PlateMat(string text)
        {
            Material m;
            if (_plates.TryGetValue(text, out m) && m != null) return m;
            var tex = PlateTex(text);
            if (tex == null) return null;
            m = Flat("plaka", tex, 0.62f);
            _plates[text] = m;
            return m;
        }

        static bool LoadGlyphs()
        {
            if (_glyph != null) return true;
            var ta = Resources.Load<TextAsset>("Brand/plaka_harf");
            if (ta == null) { Debug.LogError("[Plaka] harf dosyasi yok"); return false; }
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            bool ok = t.LoadImage(ta.bytes, false);
            if (ok)
            {
                var px = t.GetPixels32();
                _glyphStride = t.width;
                _glyph = new byte[px.Length];
                for (int i = 0; i < px.Length; i++) _glyph[i] = px[i].r;
            }
            Object.Destroy(t);
            return ok;
        }

        static Texture2D PlateTex(string text)
        {
            if (!LoadGlyphs()) return null;
            const int W = 1024, H = 220, Cell = 256, Gap = 14;
            float total = 0f;
            bool accent = false;
            foreach (char ch in text)
            {
                int g = PlateRules.Glyphs.IndexOf(ch);
                total += g < 0 ? 60f : GlyphW[g] + Gap;
                if (g >= 36 && g < 44) accent = true;
            }
            total = Mathf.Max(1f, total - Gap);
            float sy = accent ? 0.72f : 0.86f;                              // noktali/cengelli harfler cerceveye degmez
            float sx = Mathf.Min(sy, W * 0.86f / total);
            var px = new Color32[W * H];
            var bg = new Color32(17, 19, 23, 255);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            // ince beyaz cerceve, yuvarlak kose
            const float In = 13f, Rad = 19f, Th = 2.4f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - W * 0.5f) - (W * 0.5f - In - Rad), qy = Mathf.Abs(y + 0.5f - H * 0.5f) - (H * 0.5f - In - Rad);
                    if (qx < -24f && qy < -24f) continue;
                    float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - Rad;
                    Mix(px, y * W + x, Mathf.Clamp01(Th + 0.5f - Mathf.Abs(d)));
                }
            // harfler: taban cizgisi 126 (ustten 50 + 160/2 = 130 -> orta)
            float x0 = (W - total * sx) * 0.5f;
            foreach (char ch in text)
            {
                int g = PlateRules.Glyphs.IndexOf(ch);
                if (g < 0) { x0 += 60f * sx; continue; }
                int ox = 0;
                for (int i = 0; i < g; i++) ox += GlyphW[i] + 2;
                int w = GlyphW[g];
                int a = Mathf.Max(0, Mathf.FloorToInt(x0)), b = Mathf.Min(W - 1, Mathf.CeilToInt(x0 + w * sx));
                for (int y = 0; y < H; y++)
                {
                    float v = (y + 0.5f - H * 0.5f) / sy + (Cell - 130f) - 0.5f;      // doku alttan yukari: harf ortasi 256-130
                    if (v < 0f || v > Cell - 2f) continue;
                    for (int x = a; x <= b; x++)
                    {
                        float u = (x + 0.5f - x0) / sx - 0.5f;
                        if (u < 0f || u > w - 2f) continue;
                        int ui = (int)u, vi = (int)v;
                        float fu = u - ui, fv = v - vi;
                        int k = vi * _glyphStride + ox + ui;
                        float s = Mathf.Lerp(Mathf.Lerp(_glyph[k], _glyph[k + 1], fu), Mathf.Lerp(_glyph[k + _glyphStride], _glyph[k + _glyphStride + 1], fu), fv);
                        if (s > 2f) Mix(px, y * W + x, s / 255f);
                    }
                }
                x0 += (w + Gap) * sx;
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "plaka_" + text };
            tex.SetPixels32(px);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 8;
            tex.Apply(true, true);
            return tex;
        }

        static void Mix(Color32[] px, int i, float a)
        {
            if (a <= 0f) return;
            var c = px[i];
            c.r = (byte)Mathf.Lerp(c.r, 232f, a); c.g = (byte)Mathf.Lerp(c.g, 236f, a); c.b = (byte)Mathf.Lerp(c.b, 240f, a);
            px[i] = c;
        }

        static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh { name = "BrandQuad" };
                _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0) };
                _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                _quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                _quad.tangents = new[] { new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1) };
                _quad.RecalculateBounds();
                return _quad;
            }
        }

        static Material Mat(string tex, float metal, float gloss, float env)
        {
            var sh = LRMaterials.Find("LR/Badge");
            var m = new Material(sh != null ? sh : LRMaterials.FadeS) { name = "LR_" + tex };
            m.SetTexture("_MainTex", Resources.Load<Texture2D>("Brand/" + tex));
            m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Brand/cikartma_1_n"));
            m.SetTexture("_MaskTex", Resources.Load<Texture2D>("Brand/cikartma_1_m"));
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_EnvBoost", env);
            m.SetFloat("_Cutoff", 0.5f);
            return m;
        }
    }
}
