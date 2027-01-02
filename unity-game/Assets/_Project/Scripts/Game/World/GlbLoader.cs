// LR / Istanbul Sokak Yarislari - Calisma zamani GLB (glTF 2.0 ikili) yukleyici.
// Kendi modellerimiz icin yazildi: POSITION/NORMAL/TEXCOORD_0, uint16/uint32 indeks, gomulu PNG/JPG,
// pbrMetallicRoughness + emissive + KHR_materials_clearcoat, alphaMode BLEND, dugum hiyerarsisi.
// glTF (sag el) -> Unity (sol el): X eksi, ucgen sarimi ters, v = 1 - v.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class GlbOptions
    {
        public bool World;              // buyuk statik meshleri Z boyunca parcalara bol
        public float ChunkSize = 24f;
        public bool DropStartLine;       // 'serit' malzemesinin z~0 baslangic cizgisini at (kendi cizgimizi koyuyoruz)
        public bool LowTextures;         // dusuk kalite: dokulari yarim boyuta indir
    }

    public static class GlbLoader
    {
        static readonly HashSet<string> RoadMats = new HashSet<string> { "asfalt", "kaldirim", "kaldirim2", "parke", "serit", "su", "bordur" };

        // Imported assets are shared between tracks and must outlive the GLB.
        static readonly HashSet<Texture2D> sharedRoad = new HashSet<Texture2D>();
        public static bool IsSharedRoad(Texture2D tex) => sharedRoad.Contains(tex);

        // Calisirken GLB'den uretilen dokular. Sokak bosaltilirken YALNIZ bunlar silinir: pano, tabela, ufuk gibi
        // proje dokulari silinirse bir daha yuklenmez ve sonraki yarista duz beyaz kalir.
        static readonly HashSet<Texture2D> made = new HashSet<Texture2D>();
        public static void Free(Texture2D tex) { if (tex != null && made.Remove(tex)) UnityEngine.Object.Destroy(tex); }

        public static IEnumerator Load(byte[] data, GlbOptions opt, Action<GameObject> done, Action<float> progress)
        {
            if (opt == null) opt = new GlbOptions();
            if (data == null || data.Length < 20 || BitConverter.ToUInt32(data, 0) != 0x46546C67u)
            {
                Debug.LogError("[GLB] gecersiz dosya");
                done(null); yield break;
            }
            int jsonLen = (int)BitConverter.ToUInt32(data, 12);
            string jsonText = Encoding.UTF8.GetString(data, 20, jsonLen);
            int binStart = 20 + jsonLen + 8;
            var J = MiniJson.D(MiniJson.Parse(jsonText));
            if (J == null) { done(null); yield break; }

            var bufferViews = MiniJson.L(J, "bufferViews") ?? new List<object>();
            var accessors = MiniJson.L(J, "accessors") ?? new List<object>();
            var images = MiniJson.L(J, "images") ?? new List<object>();
            var textures = MiniJson.L(J, "textures") ?? new List<object>();
            var materials = MiniJson.L(J, "materials") ?? new List<object>();
            var meshes = MiniJson.L(J, "meshes") ?? new List<object>();
            var nodes = MiniJson.L(J, "nodes") ?? new List<object>();

            int totalSteps = images.Count + materials.Count + meshes.Count + 1;
            int step = 0;
            Action tick = () => { step++; if (progress != null) progress(Mathf.Clamp01(step / (float)totalSteps)); };

            // ---- gorseller
            var texs = new Texture2D[images.Count];
            for (int i = 0; i < images.Count; i++)
            {
                var im = MiniJson.D(images[i]);
                byte[] bytes = ImageBytes(data, binStart, bufferViews, im);
                if (bytes == null) { tick(); continue; }
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                t.name = MiniJson.S(im, "name", "tex" + i);
                t.LoadImage(bytes, false);
                t.wrapMode = TextureWrapMode.Repeat;
                t.filterMode = FilterMode.Trilinear;
                if (opt.LowTextures && t.width > 512)
                {
                    var small = Downscale(t, t.width / 2, t.height / 2);
                    UnityEngine.Object.Destroy(t);
                    t = small;
                }
                t.anisoLevel = GameSettings.QualityLevel >= 2 ? 8 : 4;      // kucultulen kopya da alir; yol ve cephe egik aciyla gorunur
                // mip zinciri -> calisma zamaninda GPU sikistirmasi (bellek 4-8 kat azalir) -> GPU'ya gonder
                t.Apply(true, false);
                if (GameSettings.QualityLevel < 3 && t.width >= 256 && t.height >= 256 && (t.width % 4) == 0 && (t.height % 4) == 0)
                    t.Compress(GameSettings.QualityLevel >= 2);
                t.Apply(false, true);
                texs[i] = t;
                made.Add(t);
                tick();
                yield return null;
            }

            Func<Dictionary<string, object>, Texture2D> texOf = info =>
            {
                if (info == null) return null;
                int ti = MiniJson.I(info, "index");
                if (ti < 0 || ti >= textures.Count) return null;
                int src = MiniJson.I(MiniJson.D(textures[ti]), "source");
                return src >= 0 && src < texs.Length ? texs[src] : null;
            };

            // ---- malzemeler
            var usedImages = new HashSet<Texture2D>();
            var mats = new Material[materials.Count];
            var matNames = new string[materials.Count];
            for (int i = 0; i < materials.Count; i++)
            {
                var m = MiniJson.D(materials[i]);
                string name = MiniJson.S(m, "name", "mat" + i);
                matNames[i] = name;
                var pbr = MiniJson.D(m, "pbrMetallicRoughness");
                var bc = MiniJson.L(pbr, "baseColorFactor");
                Color baseCol = bc != null ? new Color(MiniJson.F(bc, 0, 1), MiniJson.F(bc, 1, 1), MiniJson.F(bc, 2, 1), MiniJson.F(bc, 3, 1)) : Color.white;
                float metal = (float)MiniJson.N(pbr, "metallicFactor", 1.0);
                float rough = (float)MiniJson.N(pbr, "roughnessFactor", 1.0);
                Texture2D baseTex = texOf(MiniJson.D(pbr, "baseColorTexture"));
                var ef = MiniJson.L(m, "emissiveFactor");
                Color emis = ef != null ? new Color(MiniJson.F(ef, 0), MiniJson.F(ef, 1), MiniJson.F(ef, 2)) : Color.black;
                Texture2D emisTex = texOf(MiniJson.D(m, "emissiveTexture"));
                bool blend = MiniJson.S(m, "alphaMode") == "BLEND";
                float clear = 0f;
                var ext = MiniJson.D(m, "extensions");
                var cc = MiniJson.D(ext, "KHR_materials_clearcoat");
                if (cc != null) clear = (float)MiniJson.N(cc, "clearcoatFactor", 0);

                MatKind kind = MatKind.Lit;
                if (blend) kind = MatKind.Fade;
                else if (name == "arka") kind = MatKind.Unlit;
                else if (opt.World && RoadMats.Contains(name)) kind = MatKind.Road;
                if (kind == MatKind.Road && (name == "asfalt" || name == "kaldirim" || name == "kaldirim2" || name == "parke" || name == "serit"))
                {
                    var surface = Resources.Load<Texture2D>("World/LR34_" + (name == "kaldirim2" ? "kaldirim" : name));
                    if (surface != null)
                    {
                        sharedRoad.Add(surface);
                        if (GameSettings.QualityLevel >= 2 && surface.anisoLevel < 8) surface.anisoLevel = 8;
                        baseTex = surface;
                    }
                }
                if (baseTex != null) usedImages.Add(baseTex);
                if (emisTex != null) usedImages.Add(emisTex);
                var mat = LRMaterials.Create(kind, name, baseCol, baseTex, metal, 1f - rough, emis, emisTex, clear);
                if (name == "su") mat.SetFloat("_WetBoost", 1.6f);
                if (opt.World) mat.SetFloat("_DayOff", 1f);      // gunduz isimasi soner
                mats[i] = mat;
                tick();
            }
            yield return null;

            if (opt.World)
                foreach (var image in texs)
                    if (image != null && !usedImages.Contains(image)) Free(image);

            // ---- meshler (her primitive ayri alt-mesh)
            var meshPrims = new List<PrimData>[meshes.Count];
            for (int i = 0; i < meshes.Count; i++)
            {
                var me = MiniJson.D(meshes[i]);
                var prims = MiniJson.L(me, "primitives");
                var list = new List<PrimData>();
                if (prims != null)
                {
                    foreach (var po in prims)
                    {
                        var p = MiniJson.D(po);
                        var at = MiniJson.D(p, "attributes");
                        var pd = new PrimData();
                        pd.Pos = ReadVec3(data, binStart, bufferViews, accessors, MiniJson.I(at, "POSITION"));
                        if (pd.Pos == null) continue;
                        pd.Nrm = ReadVec3(data, binStart, bufferViews, accessors, MiniJson.I(at, "NORMAL"));
                        pd.Uv = ReadVec2(data, binStart, bufferViews, accessors, MiniJson.I(at, "TEXCOORD_0"));
                        pd.Idx = ReadIndices(data, binStart, bufferViews, accessors, MiniJson.I(p, "indices"), pd.Pos.Length);
                        pd.Mat = MiniJson.I(p, "material", -1);
                        // glTF -> Unity donusumu
                        for (int v = 0; v < pd.Pos.Length; v++) pd.Pos[v].x = -pd.Pos[v].x;
                        if (pd.Nrm != null) for (int v = 0; v < pd.Nrm.Length; v++) pd.Nrm[v].x = -pd.Nrm[v].x;
                        if (pd.Uv != null) for (int v = 0; v < pd.Uv.Length; v++) pd.Uv[v].y = 1f - pd.Uv[v].y;
                        for (int t = 0; t + 2 < pd.Idx.Length; t += 3) { int tmp = pd.Idx[t + 1]; pd.Idx[t + 1] = pd.Idx[t + 2]; pd.Idx[t + 2] = tmp; }
                        if (opt.DropStartLine && pd.Mat >= 0 && pd.Mat < matNames.Length && matNames[pd.Mat] == "serit") pd.Idx = DropNearZ(pd.Pos, pd.Idx, 0.3f);
                        list.Add(pd);
                    }
                }
                meshPrims[i] = list;
                tick();
                if ((i & 3) == 3) yield return null;
            }

            // ---- dugumler
            var gos = new GameObject[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = MiniJson.D(nodes[i]);
                var go = new GameObject(MiniJson.S(n, "name", "node" + i));
                gos[i] = go;
                var tr = MiniJson.L(n, "translation");
                if (tr != null) go.transform.localPosition = new Vector3(-MiniJson.F(tr, 0), MiniJson.F(tr, 1), MiniJson.F(tr, 2));
                var ro = MiniJson.L(n, "rotation");
                if (ro != null) go.transform.localRotation = new Quaternion(MiniJson.F(ro, 0), -MiniJson.F(ro, 1), -MiniJson.F(ro, 2), MiniJson.F(ro, 3, 1f));
                var sc = MiniJson.L(n, "scale");
                if (sc != null) go.transform.localScale = new Vector3(MiniJson.F(sc, 0, 1), MiniJson.F(sc, 1, 1), MiniJson.F(sc, 2, 1));
                int mi = MiniJson.I(n, "mesh");
                if (mi >= 0 && mi < meshPrims.Length) BuildRenderers(go, meshPrims[mi], mats, opt);
            }
            var isChild = new bool[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                var ch = MiniJson.L(MiniJson.D(nodes[i]), "children");
                if (ch == null) continue;
                foreach (var c in ch)
                {
                    int ci = (int)(double)c;
                    if (ci < 0 || ci >= gos.Length) continue;
                    gos[ci].transform.SetParent(gos[i].transform, false);
                    isChild[ci] = true;
                }
            }
            GameObject root = null;
            var roots = new List<GameObject>();
            for (int i = 0; i < nodes.Count; i++) if (!isChild[i]) roots.Add(gos[i]);
            if (roots.Count == 1) root = roots[0];
            else
            {
                root = new GameObject("GLB_ROOT");
                foreach (var r in roots) r.transform.SetParent(root.transform, false);
            }
            tick();
            done(root);
        }

        sealed class PrimData
        {
            public Vector3[] Pos, Nrm; public Vector2[] Uv; public int[] Idx; public int Mat;
        }

        static bool _keepReadable;

        static void BuildRenderers(GameObject go, List<PrimData> prims, Material[] mats, GlbOptions opt)
        {
            // dunyada yalniz suslemeler (Extras) okunur kalir: baslangic cevresindeki agaclar yuklemede ayiklanir
            _keepReadable = !opt.World || go.name.StartsWith("Extras", System.StringComparison.Ordinal);
            if (prims.Count == 0) return;
            // Dunyada buyuk meshleri Z parcalarina bol (isik secimi ve gorunurluk ayiklamasi icin)
            bool chunk = false;
            if (opt.World)
            {
                float zmin = float.MaxValue, zmax = float.MinValue;
                foreach (var p in prims) foreach (var v in p.Pos) { if (v.z < zmin) zmin = v.z; if (v.z > zmax) zmax = v.z; }
                chunk = zmax - zmin > opt.ChunkSize * 2.5f;
            }
            if (!chunk)
            {
                AddMesh(go, go.name, prims, null, 0, mats, opt.World);
                return;
            }
            // parca anahtari: ucgen merkezinin z'si
            var bins = new SortedDictionary<int, bool>();
            foreach (var p in prims)
                for (int t = 0; t + 2 < p.Idx.Length; t += 3)
                    bins[Mathf.FloorToInt((p.Pos[p.Idx[t]].z + p.Pos[p.Idx[t + 1]].z + p.Pos[p.Idx[t + 2]].z) / 3f / opt.ChunkSize)] = true;
            foreach (var b in bins.Keys)
            {
                var child = new GameObject(go.name + "_" + b);
                child.transform.SetParent(go.transform, false);
                AddMesh(child, child.name, prims, opt, b, mats, opt.World);
            }
        }

        /// <summary>Dunyada golge dusuren parca mi? Duz zemin, ufuk ve kucuk suslemeler golge gecisine girmez.</summary>
        static bool Casts(string name, List<Material> mats)
        {
            if (name.StartsWith("Backdrop", StringComparison.Ordinal)) return false;
            // park halindeki araclar her zaman, agaclar yalniz HDR ayarinda golge dusurur
            if (name.StartsWith("Extras", StringComparison.Ordinal) && !name.StartsWith("ExtrasPark", StringComparison.Ordinal) && GameSettings.QualityLevel < 3) return false;
            foreach (var m in mats) if (m != null && !RoadMats.Contains(m.name)) return true;
            return false;
        }

        static void AddMesh(GameObject go, string name, List<PrimData> prims, GlbOptions chunkOpt, int bin, Material[] mats, bool world)
        {
            var verts = new List<Vector3>(); var nrms = new List<Vector3>(); var uvs = new List<Vector2>();
            var subs = new List<List<int>>(); var subMats = new List<Material>();
            bool anyNormals = true;
            foreach (var p in prims)
            {
                var remap = new Dictionary<int, int>();
                var tris = new List<int>();
                for (int t = 0; t + 2 < p.Idx.Length; t += 3)
                {
                    int a = p.Idx[t], b = p.Idx[t + 1], c = p.Idx[t + 2];
                    if (chunkOpt != null)
                    {
                        int k = Mathf.FloorToInt((p.Pos[a].z + p.Pos[b].z + p.Pos[c].z) / 3f / chunkOpt.ChunkSize);
                        if (k != bin) continue;
                    }
                    tris.Add(Map(remap, a, p, verts, nrms, uvs));
                    tris.Add(Map(remap, b, p, verts, nrms, uvs));
                    tris.Add(Map(remap, c, p, verts, nrms, uvs));
                }
                if (p.Nrm == null) anyNormals = false;
                if (tris.Count == 0) continue;
                subs.Add(tris);
                subMats.Add(p.Mat >= 0 && p.Mat < mats.Length ? mats[p.Mat] : LRMaterials.Fallback);
            }
            if (subs.Count == 0) return;
            var mesh = new Mesh();
            mesh.name = name;
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            if (anyNormals && nrms.Count == verts.Count) mesh.SetNormals(nrms);
            if (uvs.Count == verts.Count) mesh.SetUVs(0, uvs);
            mesh.subMeshCount = subs.Count;
            for (int s = 0; s < subs.Count; s++) mesh.SetTriangles(subs[s], s, false);
            mesh.RecalculateBounds();
            if (!(anyNormals && nrms.Count == verts.Count)) mesh.RecalculateNormals();
            // arac meshleri okunabilir kalir: marka parcalari (amblem/plaka) govde yuzeyine olculerek oturtulur
            mesh.UploadMeshData(!_keepReadable);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = subMats.ToArray();
            mr.shadowCastingMode = world && !Casts(name, subMats) ? ShadowCastingMode.Off : ShadowCastingMode.On;
            mr.receiveShadows = true;
            mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        }

        static int Map(Dictionary<int, int> remap, int i, PrimData p, List<Vector3> v, List<Vector3> n, List<Vector2> uv)
        {
            int r;
            if (remap.TryGetValue(i, out r)) return r;
            r = v.Count;
            v.Add(p.Pos[i]);
            if (p.Nrm != null) n.Add(p.Nrm[i]);
            uv.Add(p.Uv != null ? p.Uv[i] : Vector2.zero);
            remap[i] = r;
            return r;
        }

        static int[] DropNearZ(Vector3[] pos, int[] idx, float lim)
        {
            var o = new List<int>(idx.Length);
            for (int t = 0; t + 2 < idx.Length; t += 3)
            {
                bool near = Mathf.Abs(pos[idx[t]].z) <= lim && Mathf.Abs(pos[idx[t + 1]].z) <= lim && Mathf.Abs(pos[idx[t + 2]].z) <= lim;
                if (near) continue;
                o.Add(idx[t]); o.Add(idx[t + 1]); o.Add(idx[t + 2]);
            }
            return o.ToArray();
        }

        // ---- ikili okuma
        /// <summary>Gomulu gorsel ya da haritalarin ortak dokusu (uri = Resources yolu, scripts/worldforge/ortak.py).</summary>
        static byte[] ImageBytes(byte[] data, int binStart, List<object> views, Dictionary<string, object> im)
        {
            string uri = MiniJson.S(im, "uri", "");
            if (string.IsNullOrEmpty(uri)) return Slice(data, binStart, MiniJson.D(views[MiniJson.I(im, "bufferView")]));
            var shared = Resources.Load<TextAsset>(uri);
            if (shared == null) { Debug.LogError("[GLB] ortak doku yok: " + uri); return null; }
            byte[] b = shared.bytes;
            Resources.UnloadAsset(shared);
            return b;
        }

        static byte[] Slice(byte[] data, int binStart, Dictionary<string, object> bv)
        {
            int off = binStart + MiniJson.I(bv, "byteOffset", 0);
            int len = MiniJson.I(bv, "byteLength", 0);
            var b = new byte[len];
            Buffer.BlockCopy(data, off, b, 0, len);
            return b;
        }

        static bool Acc(byte[] data, int binStart, List<object> bvs, List<object> accs, int ai, out int off, out int count, out int stride, out int ctype)
        {
            off = 0; count = 0; stride = 0; ctype = 0;
            if (ai < 0 || ai >= accs.Count) return false;
            var a = MiniJson.D(accs[ai]);
            int bvI = MiniJson.I(a, "bufferView");
            if (bvI < 0 || bvI >= bvs.Count) return false;
            var bv = MiniJson.D(bvs[bvI]);
            off = binStart + MiniJson.I(bv, "byteOffset", 0) + MiniJson.I(a, "byteOffset", 0);
            count = MiniJson.I(a, "count", 0);
            stride = MiniJson.I(bv, "byteStride", 0);
            ctype = MiniJson.I(a, "componentType", 5126);
            return true;
        }

        static Vector3[] ReadVec3(byte[] d, int bs, List<object> bvs, List<object> accs, int ai)
        {
            int off, n, st, ct;
            if (!Acc(d, bs, bvs, accs, ai, out off, out n, out st, out ct)) return null;
            if (st == 0) st = 12;
            var r = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                int o = off + i * st;
                r[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8));
            }
            return r;
        }

        static Vector2[] ReadVec2(byte[] d, int bs, List<object> bvs, List<object> accs, int ai)
        {
            int off, n, st, ct;
            if (!Acc(d, bs, bvs, accs, ai, out off, out n, out st, out ct)) return null;
            if (st == 0) st = 8;
            var r = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                int o = off + i * st;
                r[i] = new Vector2(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4));
            }
            return r;
        }

        static int[] ReadIndices(byte[] d, int bs, List<object> bvs, List<object> accs, int ai, int vertCount)
        {
            int off, n, st, ct;
            if (!Acc(d, bs, bvs, accs, ai, out off, out n, out st, out ct))
            {
                var seq = new int[vertCount];
                for (int i = 0; i < vertCount; i++) seq[i] = i;
                return seq;
            }
            var r = new int[n];
            if (ct == 5125) for (int i = 0; i < n; i++) r[i] = (int)BitConverter.ToUInt32(d, off + i * 4);
            else if (ct == 5123) for (int i = 0; i < n; i++) r[i] = BitConverter.ToUInt16(d, off + i * 2);
            else for (int i = 0; i < n; i++) r[i] = d[off + i];
            return r;
        }

        static Texture2D Downscale(Texture2D src, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            t.name = src.name;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            return t;
        }
    }
}
