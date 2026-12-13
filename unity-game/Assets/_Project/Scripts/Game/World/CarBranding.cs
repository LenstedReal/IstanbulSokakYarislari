// LR / Istanbul Sokak Yarislari - Her araca marka kimligi: on izgarada krom LR amblemi,
// onde ve arkada LENSTEDREAL plakasi. Govde yuzeyi model kose noktalarindan olculur
// (her arac modeli icin bir kez, onbellekte), parcalar yuzeye oturtulup egimine gore dondurulur.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public static class CarBranding
    {
        struct Fit { public bool Ok; public Vector3 Pos; public float Tilt; }
        struct Layout { public Fit Emblem, RearEmblem, FrontPlate, RearPlate; public float EmblemW; }

        static readonly Dictionary<string, Layout> _cache = new Dictionary<string, Layout>();
        static Material _emblemMat, _plateMat;
        static Mesh _quad;
        static readonly string[] BakedNames = { "Plate_Front", "Plate_Rear", "Emblem_Front", "Emblem_Rear" };

        const float PlateW = 0.60f, PlateH = 0.127f;     // plaka (doku 2048x432 orani); oyunda okunur buyuklukte
        const float EmblemAspect = 2048f / 1040f;

        public static Mesh SharedQuad { get { return Quad; } }
        static readonly Material[] _stickers = new Material[6];
        /// <summary>Yan cikartma malzemesi (Brand/cikartma_N), paylasilir.</summary>
        public static Material StickerMat(int id)
        {
            if (id < 1 || id > 5) return null;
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

        public static void Apply(Transform car, Transform body, string carId)
        {
            if (car == null) return;
            Layout L;
            if (!_cache.TryGetValue(carId, out L)) { L = Measure(car); _cache[carId] = L; }
            if (_emblemMat == null) _emblemMat = Mat("amblem_lr", 1f, 0.97f, 1.6f);
            if (_plateMat == null) _plateMat = Mat("plaka", 1f, 0.85f, 1.2f);
            var parent = body != null ? body : car;
            foreach (var n in BakedNames) { var bt = FindDeep(car, n); if (bt != null) foreach (var r in bt.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false; }   // eski kopyalar yerine LR dokulu olanlar
            if (L.FrontPlate.Ok) Place(car, parent, "Brand_PlateFront", L.FrontPlate, PlateW, PlateH, false, _plateMat);
            if (L.RearPlate.Ok) Place(car, parent, "Brand_PlateRear", L.RearPlate, PlateW, PlateH, true, _plateMat);
            if (L.Emblem.Ok) Place(car, parent, "Brand_Emblem", L.Emblem, L.EmblemW, L.EmblemW / EmblemAspect, false, _emblemMat);
            if (L.RearEmblem.Ok) Place(car, parent, "Brand_EmblemRear", L.RearEmblem, L.EmblemW * 0.9f, L.EmblemW * 0.9f / EmblemAspect, true, _emblemMat);
        }

        static void Place(Transform car, Transform parent, string name, Fit f, float w, float h, bool rear, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(car, false);
            // quad normali -Z: onde ileri bakmasi icin 180 derece cevir; arkada oldugu gibi (-Z yonune bakar)
            go.transform.localPosition = f.Pos;
            go.transform.localRotation = Quaternion.Euler(-f.Tilt, rear ? 0f : 180f, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);
            go.transform.SetParent(parent, true);
            go.AddComponent<MeshFilter>().sharedMesh = Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
        }

        // ---- olcum: arac kok uzayinda govde kose noktalari (teker, kaliper, cam, surucu, efektler haric)
        static Layout Measure(Transform car)
        {
            var pts = new List<Vector3>(40000);
            var inv = car.worldToLocalMatrix;
            foreach (var mf in car.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                string n = mf.name.ToLowerInvariant();
                if (Skip(mf.transform)) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null && mr.sharedMaterial.renderQueue >= 3000) continue;   // cam
                var mtx = inv * mf.transform.localToWorldMatrix;
                var v = mf.sharedMesh.vertices;
                int step = Mathf.Max(1, v.Length / 30000);
                for (int i = 0; i < v.Length; i += step) pts.Add(mtx.MultiplyPoint3x4(v[i]));
            }
            var L = new Layout();
            if (pts.Count < 50) return L;
            float minY = float.MaxValue, maxY = float.MinValue, minX = float.MaxValue, maxX = float.MinValue;
            foreach (var p in pts) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); }
            float hgt = maxY - minY, width = maxX - minX;
            float ground = minY;
            // on plaka ~0.40 m, amblem ~0.62 m (izgara), arka plaka ~0.62 m (bagaj alti)
            L.FrontPlate = Surface(pts, ground + Mathf.Clamp(hgt * 0.30f, 0.30f, 0.48f), true, PlateW * 0.5f);
            L.Emblem = Surface(pts, ground + Mathf.Clamp(hgt * 0.50f, 0.52f, 0.78f), true, 0.10f);
            L.RearPlate = Surface(pts, ground + Mathf.Clamp(hgt * 0.46f, 0.48f, 0.72f), false, PlateW * 0.5f);
            L.EmblemW = Mathf.Clamp(width * 0.14f, 0.22f, 0.30f);   // LR amblemi uzaktan da secilir
            // arka LR: bagaj kapaginda, arka plakanin ustunde
            if (L.RearPlate.Ok) L.RearEmblem = Surface(pts, L.RearPlate.Pos.y + 0.19f, false, 0.10f);
            // amblem plakayla cakismasin
            if (L.Emblem.Ok && L.FrontPlate.Ok && L.Emblem.Pos.y - L.FrontPlate.Pos.y < 0.17f)
                L.Emblem.Pos.y = L.FrontPlate.Pos.y + 0.17f;
            // modelde hazir plaka/amblem dugumleri varsa konum onlardan alinir (olcum hatasini onler), eski kopyalar gizlenir
            Baked(car, "Plate_Front", true, ref L.FrontPlate);
            Baked(car, "Plate_Rear", false, ref L.RearPlate);
            Baked(car, "Emblem_Front", true, ref L.Emblem);
            Baked(car, "Emblem_Rear", false, ref L.RearEmblem);
            // buyutulmus plaka ile amblem cakismasin (merkezler arasi en az yarim yukseklikler toplami + 2 cm)
            float eh = L.EmblemW / EmblemAspect;
            float need = (PlateH + eh) * 0.5f + 0.02f;
            if (L.Emblem.Ok && L.FrontPlate.Ok && L.Emblem.Pos.y - L.FrontPlate.Pos.y < need) ShiftUp(ref L.Emblem, need - (L.Emblem.Pos.y - L.FrontPlate.Pos.y), true);
            float needR = (PlateH + eh * 0.9f) * 0.5f + 0.02f;
            if (L.RearEmblem.Ok && L.RearPlate.Ok && L.RearEmblem.Pos.y - L.RearPlate.Pos.y < needR) ShiftUp(ref L.RearEmblem, needR - (L.RearEmblem.Pos.y - L.RearPlate.Pos.y), false);
            return L;
        }

        static void Baked(Transform car, string node, bool front, ref Fit f)
        {
            Transform t = FindDeep(car, node);
            if (t == null) return;
            var inv = car.worldToLocalMatrix;
            bool any = false; Bounds b = new Bounds();
            Vector3 nsum = Vector3.zero;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var mb = mesh.bounds;
                var mtx = inv * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = mtx.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
                if (mesh.isReadable)
                {
                    var ns = mesh.normals;
                    for (int i = 0; i < ns.Length; i++) nsum += mtx.MultiplyVector(ns[i]);
                }
            }
            if (!any) return;
            // yuzey normali: hazir parcanin kendi egimi (olculen egim baska yukseklikten gelebilir)
            Vector3 n = nsum.sqrMagnitude > 1e-6f ? nsum.normalized : new Vector3(0f, 0f, front ? 1f : -1f);
            if (front ? n.z < 0.2f : n.z > -0.2f) n = new Vector3(0f, 0f, front ? 1f : -1f);
            f.Tilt = Mathf.Clamp(-Mathf.Atan2(n.y, front ? n.z : -n.z) * Mathf.Rad2Deg, -40f, 40f);
            f.Pos = b.center + n * 0.003f;   // parcanin ortasi, yuzeyden 3 mm disarida
            f.Ok = true;
        }

        /// <summary>Eğimli yuzeyde dikey kaydirma: z de yuzeyi izler.</summary>
        static void ShiftUp(ref Fit f, float dy, bool front)
        {
            float k = Mathf.Tan(f.Tilt * Mathf.Deg2Rad);
            f.Pos.y += dy;
            f.Pos.z += dy * (front ? k : -k);
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { var r = FindDeep(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        static bool Skip(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
            {
                string n = p.name;
                if (n.StartsWith("Wheel_") || n.StartsWith("Caliper_") || n.StartsWith("Driver") || n.StartsWith("FX_") || n == "ContactShadow" || n.StartsWith("Brand_")) return true;
                string l = n.ToLowerInvariant();
                if (l.Contains("glass") || l.Contains("window") || l.Contains("cam_") || l.Contains("light") || l.Contains("lamp") || l.Contains("tire") || l.Contains("wheel")) return true;
            }
            return false;
        }

        /// <summary>Verilen yukseklikte, merkez hattinda (x ~ 0) govdenin en on / en arka yuzeyi ve dikey egimi.</summary>
        static Fit Surface(List<Vector3> pts, float y, bool front, float halfW)
        {
            float zc = Extreme(pts, 0f, y, 0.06f, 0.04f, front);
            if (float.IsNaN(zc)) return new Fit();
            // plaka kenarlarinda da yuzey olmali (cok kavisli burunda biraz iceri al)
            float zl = Extreme(pts, -halfW, y, 0.05f, 0.04f, front), zr = Extreme(pts, halfW, y, 0.05f, 0.04f, front);
            float z = zc;
            if (!float.IsNaN(zl) && !float.IsNaN(zr)) z = front ? Mathf.Max(zc, Mathf.Max(zl, zr) ) : Mathf.Min(zc, Mathf.Min(zl, zr));
            float zu = Extreme(pts, 0f, y + 0.06f, 0.06f, 0.03f, front), zd = Extreme(pts, 0f, y - 0.06f, 0.06f, 0.03f, front);
            float tilt = 0f;
            if (!float.IsNaN(zu) && !float.IsNaN(zd))
            {
                float dz = (zu - zd) * (front ? 1f : -1f);
                tilt = Mathf.Clamp(Mathf.Atan2(dz, 0.12f) * Mathf.Rad2Deg, -35f, 35f);
            }
            var f = new Fit { Ok = true, Tilt = tilt };
            f.Pos = new Vector3(0f, y, z + (front ? 0.006f : -0.006f));
            return f;
        }

        static float Extreme(List<Vector3> pts, float x, float y, float rx, float ry, bool front)
        {
            float best = float.NaN;
            foreach (var p in pts)
            {
                if (Mathf.Abs(p.x - x) > rx || Mathf.Abs(p.y - y) > ry) continue;
                if (float.IsNaN(best) || (front ? p.z > best : p.z < best)) best = p.z;
            }
            return best;
        }
    }
}
