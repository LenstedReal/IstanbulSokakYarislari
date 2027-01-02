// LR / Istanbul Sokak Yarislari - Yol kenari LED panolari: futbol sahasindaki gibi alcak serit, yaris kadrajinin icinde.
// Kameranin karsi kaldiriminda durur (x = -6.2). Butun panolar dort mesh: kasa ve uc ekran.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public static class StreetBoards
    {
        const float X = -6.2f, Len = 6.4f, High = 1.0f, Bottom = 0.55f, Step = 13f;   // m; gorsel 1024x160 = 6.4 : 1
        const float First = 26f, FinishGap = 20f;                                      // start kulesi ve bitis seyircisi acik kalir

        public static void Build(Transform parent, float distance)
        {
            var root = new GameObject("StreetBoards").transform;
            root.SetParent(parent, false);
            string game = Loc.Lang == "tr" ? "World/led_oyun_tr" : "World/led_oyun_en";
            string[] tex = { "World/led_runner", game, "World/led_lr" };
            var box = new MeshData();
            var face = new[] { new MeshData(), new MeshData(), new MeshData() };
            int i = 0;
            for (float z = First; z + Len < distance - FinishGap; z += Step, i++)
            {
                float y0 = Bottom, y1 = Bottom + High, a = z, b = z + Len;
                box.Box(new Vector3(X - 0.16f, y0 - 0.05f, a - 0.05f), new Vector3(X - 0.01f, y1 + 0.05f, b + 0.05f));
                box.Box(new Vector3(X - 0.14f, 0f, a + 0.9f), new Vector3(X - 0.04f, y0, a + 1.0f));
                box.Box(new Vector3(X - 0.14f, 0f, b - 1.0f), new Vector3(X - 0.04f, y0, b - 0.9f));
                // ekran yola (+x) bakar; +z kadrajin sagi oldugu icin yazi soldan saga okunur
                face[i % face.Length].Quad(new Vector3(X, y0, a), new Vector3(X, y0, b), new Vector3(X, y1, b), new Vector3(X, y1, a), Vector3.right);
            }
            if (i == 0) return;
            var dark = new Material(LRMaterials.Lit);
            dark.SetColor("_Color", new Color(0.05f, 0.05f, 0.055f)); dark.SetFloat("_Metallic", 0.4f); dark.SetFloat("_Glossiness", 0.5f); dark.SetColor("_EmissionColor", Color.black);
            box.Spawn(root, "Kasa", dark);
            for (int k = 0; k < face.Length; k++)
            {
                var t = Resources.Load<Texture2D>(tex[k]);
                if (t == null) continue;
                var m = new Material(LRMaterials.Lit);
                m.SetColor("_Color", Color.black); m.SetFloat("_Metallic", 0f); m.SetFloat("_Glossiness", 0.35f);
                m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", new Color(0.95f, 0.95f, 0.95f));   // parlama esiginin altinda: yazi dagilmaz
                face[k].Spawn(root, "Ekran" + k, m);
            }
        }

        sealed class MeshData
        {
            readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
            {
                int s = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
                for (int i = 0; i < 4; i++) _n.Add(n);
                _uv.Add(new Vector2(0f, 0f)); _uv.Add(new Vector2(1f, 0f)); _uv.Add(new Vector2(1f, 1f)); _uv.Add(new Vector2(0f, 1f));
                // on yuz n yonunden gorunsun: Unity'de saat yonu
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f) { _t.Add(s); _t.Add(s + 1); _t.Add(s + 2); _t.Add(s); _t.Add(s + 2); _t.Add(s + 3); }
                else { _t.Add(s); _t.Add(s + 2); _t.Add(s + 1); _t.Add(s); _t.Add(s + 3); _t.Add(s + 2); }
            }

            public void Box(Vector3 p, Vector3 q)
            {
                Quad(new Vector3(q.x, p.y, p.z), new Vector3(q.x, p.y, q.z), new Vector3(q.x, q.y, q.z), new Vector3(q.x, q.y, p.z), Vector3.right);
                Quad(new Vector3(p.x, q.y, p.z), new Vector3(q.x, q.y, p.z), new Vector3(q.x, q.y, q.z), new Vector3(p.x, q.y, q.z), Vector3.up);
                Quad(new Vector3(p.x, p.y, p.z), new Vector3(q.x, p.y, p.z), new Vector3(q.x, q.y, p.z), new Vector3(p.x, q.y, p.z), Vector3.back);
                Quad(new Vector3(p.x, p.y, q.z), new Vector3(q.x, p.y, q.z), new Vector3(q.x, q.y, q.z), new Vector3(p.x, q.y, q.z), Vector3.forward);
            }

            public void Spawn(Transform parent, string name, Material m)
            {
                if (_v.Count == 0) return;
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _uv); mesh.SetTriangles(_t, 0);
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
