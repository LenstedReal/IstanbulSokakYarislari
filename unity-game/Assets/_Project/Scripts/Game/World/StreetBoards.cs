// LR / Istanbul Sokak Yarislari - Yol kenari LED seridi: futbol sahasindaki gibi yaris boyunca kesintisiz, seyircinin onunde.
// Gercek saha panosu gibi hic bos durmaz: reklamlar dikey doner, ardindan butun serit boydan boya akar; GO ve bitiste parlar.
// Tek doku (3 reklam yan yana, 3 satir) ve tek malzeme: hareket yalniz doku kaydirmasidir.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class StreetBoards : MonoBehaviour
    {
        const float X = -5.45f, High = 0.95f, Len = High * 6.4f, Bottom = 0.20f;   // m; bir reklam 1024x160
        const float Hold = 1.15f, Roll = 0.30f;                                    // sn: bekleme ve dikey donus
        const float Long = 6.0f, Short = 3.0f;                                     // sn: uzun akis (iki tur), ters akis (bir tur)
        const float Glow = 0.88f;                                                  // ton eslemede beyaza kacmayan en parlak duzey

        Material _mat;
        float _t;
        static float Step(float t) { int k = (int)(t / (Hold + Roll)); return k + Ease((t - k * (Hold + Roll) - Hold) / Roll); }
        /// <summary>Kisa kalkis ve durus, arada sabit hiz: yazi akarken okunur.</summary>
        static float Glide(float p)
        {
            const float A = 0.12f;
            p = Mathf.Clamp01(p);
            float v = 1f / (1f - A);
            if (p < A) return 0.5f * v * p * p / A;
            if (p > 1f - A) { float q = 1f - p; return 1f - 0.5f * v * q * q / A; }
            return v * (p - 0.5f * A);
        }
        static float Ease(float p) { p = Mathf.Clamp01(p); return p * p * (3f - 2f * p); }

        public static void Build(Transform parent, float distance)
        {
            var go = new GameObject("StreetBoards");
            go.transform.SetParent(parent, false);
            go.AddComponent<StreetBoards>().Make(distance);
        }

        void Make(float distance)
        {
            float from = -3f * Len, to = distance + 24f;
            int n = Mathf.CeilToInt((to - from) / (3f * Len));
            var box = new MeshData();
            var face = new MeshData();
            // ekran yola (+x) bakar; +z kadrajin sagi: yazi soldan saga okunur. Her parca uc reklam tasir
            for (int i = 0; i < n; i++)
            {
                float a = from + i * 3f * Len, b = a + 3f * Len;
                face.Quad(new Vector3(X, Bottom, a), new Vector3(X, Bottom, b), new Vector3(X, Bottom + High, b), new Vector3(X, Bottom + High, a), Vector3.right, 1f / 3f);
            }
            box.Box(new Vector3(X - 0.16f, 0.10f, from), new Vector3(X - 0.01f, Bottom + High + 0.05f, from + n * 3f * Len));
            var dark = new Material(LRMaterials.Lit);
            dark.SetColor("_Color", new Color(0.05f, 0.05f, 0.055f)); dark.SetFloat("_Metallic", 0.4f); dark.SetFloat("_Glossiness", 0.5f); dark.SetColor("_EmissionColor", Color.black);
            box.Spawn(transform, "Kasa", dark);
            _mat = new Material(LRMaterials.UnlitS);
            var tex = Resources.Load<Texture2D>(Loc.Lang == "tr" ? "World/led_serit_tr" : "World/led_serit_en");
            if (tex != null) _mat.SetTexture("_EmissionMap", tex);
            _mat.SetColor("_EmissionColor", new Color(Glow, Glow, Glow));
            face.Spawn(transform, "Ekran", _mat);
        }

        void Update()
        {
            if (_mat == null) return;
            _t += Time.deltaTime;
            // saha panosu gibi hic durmaz: uc hizli donus, uzun akis, uc ters donus, ters akis
            const float Turn = Hold + Roll, Rolls = 3f * Turn, Cycle = 2f * Rolls + Long + Short;
            float t = Mathf.Repeat(_t, Cycle), u = 0f, v = 0f;
            if (t < Rolls) v = Step(t) / 3f;
            else if (t < Rolls + Long) u = 2f * Glide((t - Rolls) / Long);
            else if (t < 2f * Rolls + Long) v = -Step(t - Rolls - Long) / 3f;
            else u = -Glide((t - 2f * Rolls - Long) / Short);
            _mat.SetTextureOffset("_EmissionMap", new Vector2(u, v));

            float glow = Glow;
            var rc = RaceController.I;
            if (rc != null)
            {
                float since = rc.Clock - RaceController.GoAt;
                bool go = rc.StageNow == RaceStage.Racing && since >= 0f && since < 1f;
                if (go || rc.StageNow == RaceStage.Finishing) glow = 0.94f + 0.10f * Mathf.Sin((go ? since : _t) * 14f);      // parlar ama yazi beyazlamaz
            }
            _mat.SetColor("_EmissionColor", new Color(glow, glow, glow));
        }

        void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }

        sealed class MeshData
        {
            readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<int> _t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float vTop = 1f)
            {
                int s = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
                for (int i = 0; i < 4; i++) _n.Add(n);
                _uv.Add(new Vector2(0f, 0f)); _uv.Add(new Vector2(1f, 0f)); _uv.Add(new Vector2(1f, vTop)); _uv.Add(new Vector2(0f, vTop));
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
