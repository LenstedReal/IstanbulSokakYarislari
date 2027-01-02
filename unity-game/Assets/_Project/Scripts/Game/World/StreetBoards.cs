// LR / Istanbul Sokak Yarislari - Yol kenari LED seridi: futbol sahasindaki gibi yaris boyunca kesintisiz, seyircinin onunde.
// Uc gorsel sirayla dizilir ve birkac saniyede bir hep birlikte kayarak degisir. Butun serit dort mesh: kasa ve uc ekran.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class StreetBoards : MonoBehaviour
    {
        const float X = -5.45f, High = 0.95f, Len = High * 6.4f, Bottom = 0.20f, Gap = 0.06f;   // m; gorsel 1024x160
        const float Hold = 4.5f, Slide = 0.45f;                                                  // sn
        const float Glow = 1.05f;

        readonly Material[] _mats = new Material[3];
        readonly Texture2D[] _tex = new Texture2D[3];
        int _turn;
        float _t;

        public static void Build(Transform parent, float distance)
        {
            var go = new GameObject("StreetBoards");
            go.transform.SetParent(parent, false);
            go.AddComponent<StreetBoards>().Make(distance);
        }

        void Make(float distance)
        {
            string[] names = { "World/led_runner", Loc.Lang == "tr" ? "World/led_oyun_tr" : "World/led_oyun_en", "World/led_lr" };
            var box = new MeshData();
            var face = new[] { new MeshData(), new MeshData(), new MeshData() };
            float y0 = Bottom, y1 = Bottom + High, from = -3f * (Len + Gap), to = distance + 16f;
            int i = 0;
            for (float z = from; z < to; z += Len + Gap, i++)     // ekran yola (+x) bakar; +z kadrajin sagi: yazi soldan saga okunur
                face[i % 3].Quad(new Vector3(X, y0, z), new Vector3(X, y0, z + Len), new Vector3(X, y1, z + Len), new Vector3(X, y1, z), Vector3.right);
            box.Box(new Vector3(X - 0.16f, 0.10f, from), new Vector3(X - 0.01f, y1 + 0.05f, from + i * (Len + Gap)));
            var dark = new Material(LRMaterials.Lit);
            dark.SetColor("_Color", new Color(0.05f, 0.05f, 0.055f)); dark.SetFloat("_Metallic", 0.4f); dark.SetFloat("_Glossiness", 0.5f); dark.SetColor("_EmissionColor", Color.black);
            box.Spawn(transform, "Kasa", dark);
            for (int k = 0; k < 3; k++)
            {
                _tex[k] = Resources.Load<Texture2D>(names[k]);
                var m = new Material(LRMaterials.Lit);
                m.SetColor("_Color", Color.black); m.SetFloat("_Metallic", 0f); m.SetFloat("_Glossiness", 0.35f);
                m.SetColor("_EmissionColor", new Color(Glow, Glow, Glow));
                _mats[k] = m;
                face[k].Spawn(transform, "Ekran" + k, m);
            }
            Show();
        }

        void Show()
        {
            for (int k = 0; k < 3; k++) if (_mats[k] != null && _tex[(k + _turn) % 3] != null) _mats[k].SetTexture("_EmissionMap", _tex[(k + _turn) % 3]);
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_t < Hold) return;
            // kapanip acilan gecis: yarisinda gorsel degisir
            float p = (_t - Hold) / Slide;
            if (p >= 0.5f && p - Time.deltaTime / Slide < 0.5f) { _turn = (_turn + 1) % 3; Show(); }
            float e = Glow * (p >= 1f ? 1f : Mathf.Abs(p - 0.5f) * 2f);
            for (int k = 0; k < 3; k++) if (_mats[k] != null) _mats[k].SetColor("_EmissionColor", new Color(e, e, e));
            if (p >= 1f) _t = 0f;
        }

        void OnDestroy()
        {
            foreach (var m in _mats) if (m != null) Destroy(m);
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
                // on yuz n yonunden gorunsun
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
