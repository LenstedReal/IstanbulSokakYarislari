// LR / Istanbul Sokak Yarislari - Gunduz gok kubbesi: bulutlu, kamerayla gelen ust yarim kure. Gece kapali.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class SkyDome : MonoBehaviour
    {
        const float Radius = 1900f;
        static SkyDome _i;
        MeshRenderer _mr;
        Material _mat;
        string _name;

        /// <summary>part: "sabah", "ogle", "aksam" ya da null (gece).</summary>
        public static void Apply(Transform parent, string part, Color haze, float grey)
        {
            if (part == null) { if (_i != null) _i.gameObject.SetActive(false); return; }
            if (_i == null)
            {
                var go = new GameObject("SkyDome");
                go.transform.SetParent(parent, false);
                _i = go.AddComponent<SkyDome>();
                _i.Make();
            }
            if (_i._name != part)
            {
                var tex = Resources.Load<Texture2D>("World/ufuk_gok_" + part);
                if (tex == null) { _i.gameObject.SetActive(false); return; }
                _i._mat.SetTexture("_EmissionMap", tex);
                _i._name = part;
            }
            _i._mat.SetColor("_HazeColor", new Color(haze.r, haze.g, haze.b, grey * 0.92f));
            _i.gameObject.SetActive(true);
        }

        void Make()
        {
            const int Seg = 32, Ring = 10;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int r = 0; r <= Ring; r++)
            {
                float q = r / (float)Ring, e = q * q * Mathf.PI * 0.5f;      // ufka yakin halkalar sik
                for (int s = 0; s <= Seg; s++)
                {
                    float a = s / (float)Seg * Mathf.PI * 2f;
                    v.Add(new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e) - 0.02f, Mathf.Cos(e) * Mathf.Sin(a)) * Radius);
                    uv.Add(new Vector2(s / (float)Seg, e / (Mathf.PI * 0.5f)));
                }
            }
            for (int r = 0; r < Ring; r++)
                for (int s = 0; s < Seg; s++)
                {
                    int b = r * (Seg + 1) + s;
                    t.Add(b); t.Add(b + 1); t.Add(b + Seg + 1);
                    t.Add(b + 1); t.Add(b + Seg + 2); t.Add(b + Seg + 1);
                }
            var mesh = new Mesh { name = "SkyDome" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            _mat = new Material(LRMaterials.UnlitS) { name = "Gok" };
            _mat.SetColor("_EmissionColor", Color.white);
            _mr = gameObject.AddComponent<MeshRenderer>();
            _mr.sharedMaterial = _mat;
            _mr.shadowCastingMode = ShadowCastingMode.Off;
            _mr.receiveShadows = false;
        }

        void LateUpdate()
        {
            if (Stage.I == null || Stage.I.Cam == null) return;
            bool on = !GarageRoom.Visible;
            if (_mr.enabled != on) _mr.enabled = on;
            Vector3 c = Stage.I.Cam.transform.position;
            transform.position = new Vector3(c.x, 0f, c.z);
        }
    }
}
