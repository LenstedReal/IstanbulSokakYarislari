// LR / Istanbul Sokak Yarislari - Yan cikartma malzemesi ve ortak dortgen.
// Plaka ve LR amblemi arac modellerinin icindedir (scripts/kimlik.py); burada ikinci bir kopya cizilmez.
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
            m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Brand/" + tex + "_n"));
            m.SetTexture("_MaskTex", Resources.Load<Texture2D>("Brand/" + tex + "_m"));
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_EnvBoost", env);
            m.SetFloat("_Cutoff", 0.5f);
            return m;
        }
    }
}
