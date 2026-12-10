// LR / Istanbul Sokak Yarislari - Pist yukleme ve ortam: 3D sokak (GLB), kopyalanan bolumler,
// sokak lambalari (nokta isiklar + mesafe ayiklama), baslangic/bitis cizgisi, yagmur, sis, yansima probu.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class TrackInfo
    {
        public string Id, NameKey, File;
        public float TileLength;    // GLB'nin Z uzunlugu (kopyalama icin)
        public float Wet;           // 0..1 yol islakligi
        public bool Rain;
        public float Grip;          // fizik tutus carpani
        public string CardSprite;   // UI harita karti
        public Color Ambient, Fog;
        public float FogDensity;
        public TrackInfo(string id, string nameKey, string file, float tile, float wet, bool rain, float grip, string card, Color amb, Color fog, float fogD)
        { Id = id; NameKey = nameKey; File = file; TileLength = tile; Wet = wet; Rain = rain; Grip = grip; CardSprite = card; Ambient = amb; Fog = fog; FogDensity = fogD; }
    }

    public static class Tracks
    {
        public static readonly TrackInfo[] All =
        {
            new TrackInfo("bogaz",   "map.bogaz",   "World/bogaz",   280f, 0.62f, true,  0.84f, "Maps/m_bogaz",   new Color(0.16f,0.17f,0.22f), new Color(0.05f,0.06f,0.09f), 0.0035f),
            new TrackInfo("taksim",  "map.taksim",  "World/taksim",  280f, 0.45f, false, 1.00f, "Maps/m_taksim",  new Color(0.20f,0.17f,0.14f), new Color(0.07f,0.06f,0.06f), 0.0030f),
            new TrackInfo("beyoglu", "map.beyoglu", "World/beyoglu", 230f, 0.55f, true,  0.72f, "Maps/m_beyoglu", new Color(0.19f,0.15f,0.12f), new Color(0.06f,0.05f,0.05f), 0.0045f),
            new TrackInfo("kadikoy", "map.kadikoy", "World/kadikoy", 280f, 0.30f, false, 1.00f, "Maps/m_kadikoy", new Color(0.15f,0.16f,0.21f), new Color(0.05f,0.06f,0.08f), 0.0030f),
        };
        public static TrackInfo Get(string id)
        {
            foreach (var t in All) if (t.Id == id) return t;
            return All[0];
        }
    }

    public sealed class WorldManager : MonoBehaviour
    {
        public static WorldManager I { get; private set; }

        public TrackInfo Current { get; private set; }
        public bool Ready { get; private set; }

        GameObject _root;          // aktif pistin koku
        GameObject _baseTile;      // GLB'den yuklenen ilk bolum
        readonly List<Light> _lights = new List<Light>();
        readonly List<Vector3> _lightPos = new List<Vector3>();
        Transform _backdrop;
        ParticleSystem _rain;
        ReflectionProbe _probe;
        Light _moon;
        GameObject _finish;
        float _cullTimer, _probeTimer;
        int _tiles;

        public Transform Follow;   // isik ayiklama ve arka plan paralaksi icin (genelde kamera)

        void Awake()
        {
            I = this;
        }

        public static IEnumerator LoadTrack(string id, float raceLengthM, Action<float> progress)
        {
            var w = I;
            var t = Tracks.Get(id);
            if (w.Current == t && w._root != null)
            {
                w.EnsureTiles(raceLengthM);
                w.PlaceFinish(raceLengthM);
                if (progress != null) progress(1f);
                yield break;
            }
            w.Unload();
            w.Ready = false;
            w.Current = t;

            var ta = Resources.Load<TextAsset>(t.File);
            if (ta == null) { Debug.LogError("[World] pist bulunamadi: " + t.File); yield break; }
            byte[] bytes = ta.bytes;
            GameObject tile = null;
            var opt = new GlbOptions { World = true, DropStartLine = true, LowTextures = GameSettings.QualityLevel == 0 };
            yield return GlbLoader.Load(bytes, opt, g => tile = g, p => { if (progress != null) progress(p * 0.92f); });
            Resources.UnloadAsset(ta);
            if (tile == null) yield break;

            w._root = new GameObject("TRACK_" + t.Id);
            w._root.transform.SetParent(w.transform, false);
            tile.transform.SetParent(w._root.transform, false);
            w._baseTile = tile;
            w._tiles = 1;
            w._backdrop = FindDeep(tile.transform, "Backdrop");

            // isiklar
            var lj = Resources.Load<TextAsset>(t.File + "_lights");
            w._lightData = new List<float[]>();
            if (lj != null)
            {
                var arr = MiniJson.L(MiniJson.Parse(lj.text));
                if (arr != null)
                    foreach (var o in arr)
                    {
                        var a = MiniJson.L(o);
                        if (a == null || a.Count < 7) continue;
                        w._lightData.Add(new[] { -MiniJson.F(a, 0), MiniJson.F(a, 1), MiniJson.F(a, 2), MiniJson.F(a, 3), MiniJson.F(a, 4), MiniJson.F(a, 5), MiniJson.F(a, 6) });
                    }
            }
            w.AddLights(0f);
            w.EnsureTiles(raceLengthM);
            w.SetupEnvironment(t);
            w.BuildStartLine();
            w.PlaceFinish(raceLengthM);
            if (progress != null) progress(0.97f);
            yield return null;
            w.RenderProbeNow();
            w.Ready = true;
            if (progress != null) progress(1f);
        }

        List<float[]> _lightData = new List<float[]>();

        void AddLights(float zOff)
        {
            var parent = new GameObject("Lights_" + Mathf.RoundToInt(zOff)).transform;
            parent.SetParent(_root.transform, false);
            foreach (var a in _lightData)
            {
                var go = new GameObject("L");
                go.transform.SetParent(parent, false);
                var p = new Vector3(a[0], a[1], a[2] + zOff);
                go.transform.position = p;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(a[3], a[4], a[5]);
                l.intensity = Mathf.Clamp(a[6] * 0.42f, 0.6f, 5f);
                l.range = Mathf.Clamp(Mathf.Sqrt(a[6]) * 5.2f, 6f, 22f);
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.Auto;
                l.enabled = false;
                _lights.Add(l);
                _lightPos.Add(p);
            }
        }

        void EnsureTiles(float raceLengthM)
        {
            if (_baseTile == null) return;
            float need = raceLengthM + 160f;
            float L = Current.TileLength;
            while (_tiles * L - 120f < need)
            {
                var c = Instantiate(_baseTile, _root.transform);
                c.name = "Tile_" + _tiles;
                c.transform.position = _baseTile.transform.position + new Vector3(0, 0, L * _tiles);
                var bd = FindDeep(c.transform, "Backdrop");
                if (bd != null) bd.gameObject.SetActive(false);
                AddLights(L * _tiles);
                _tiles++;
            }
            // kamera arkasina da bir bolum (sinematik acilar icin)
            if (_root.transform.Find("Tile_-1") == null)
            {
                var b = Instantiate(_baseTile, _root.transform);
                b.name = "Tile_-1";
                b.transform.position = _baseTile.transform.position - new Vector3(0, 0, L);
                var bd = FindDeep(b.transform, "Backdrop");
                if (bd != null) bd.gameObject.SetActive(false);
                AddLights(-L);
            }
        }

        void SetupEnvironment(TrackInfo t)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = t.Ambient * 1.25f;
            RenderSettings.ambientEquatorColor = t.Ambient;
            RenderSettings.ambientGroundColor = t.Ambient * 0.45f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = t.Fog;
            RenderSettings.fogDensity = t.FogDensity;
            RenderSettings.reflectionIntensity = 1f;
            Shader.SetGlobalFloat("_LRWet", GameSettings.Reflections ? t.Wet : t.Wet * 0.6f);

            if (_moon == null)
            {
                var mg = new GameObject("MoonLight");
                mg.transform.SetParent(transform, false);
                _moon = mg.AddComponent<Light>();
                _moon.type = LightType.Directional;
            }
            _moon.color = new Color(0.62f, 0.70f, 0.95f);
            _moon.intensity = 0.32f;
            _moon.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            _moon.shadows = GameSettings.QualityLevel >= 2 ? LightShadows.Soft : (GameSettings.QualityLevel == 1 ? LightShadows.Hard : LightShadows.None);
            _moon.shadowStrength = 0.75f;

            if (_probe == null)
            {
                var pg = new GameObject("ReflectionProbe");
                pg.transform.SetParent(transform, false);
                _probe = pg.AddComponent<ReflectionProbe>();
                _probe.mode = ReflectionProbeMode.Realtime;
                _probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                _probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                _probe.size = new Vector3(2000f, 400f, 4000f);
                _probe.resolution = GameSettings.QualityLevel >= 2 ? 256 : 128;
                _probe.hdr = true;
                _probe.boxProjection = false;
                _probe.nearClipPlane = 0.3f;
                _probe.farClipPlane = 800f;
                _probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
                _probe.backgroundColor = t.Fog;
            }
            _probe.backgroundColor = t.Fog;
            _probe.transform.position = new Vector3(0f, 1.2f, 0f);

            if (_rain == null) _rain = CreateRain();
            var em = _rain.emission;
            em.enabled = t.Rain;
            if (t.Rain) _rain.Play(); else _rain.Stop();
        }

        ParticleSystem CreateRain()
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = 0.012f;
            main.startSizeY = 0.55f;
            main.startSizeZ = 1f;
            main.maxParticles = GameSettings.QualityLevel == 0 ? 600 : 1600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.75f, 0.82f, 1f, 0.35f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-16f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            var em = ps.emission;
            em.rateOverTime = GameSettings.QualityLevel == 0 ? 500 : 1400;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(28f, 1f, 40f);
            sh.position = new Vector3(0f, 9f, 0f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.View;
            r.material = LRMaterials.Additive(LRMaterials.Streak, new Color(0.6f, 0.65f, 0.8f, 0.55f));
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        void BuildStartLine()
        {
            var g = Quad("StartLine", new Vector3(0f, 0.012f, 0f), new Vector2(10.5f, 0.7f), LRMaterials.Checker, new Vector2(30f, 2f));
            g.transform.SetParent(_root.transform, true);
            // kalkis bolgesinde lastik izleri (koyu seritler)
            for (int i = -1; i <= 1; i += 2)
                for (int k = -1; k <= 1; k += 2)
                {
                    var s = new GameObject("Burnout");
                    s.transform.SetParent(_root.transform, false);
                    s.transform.position = new Vector3(i * 1.75f + k * 0.78f, 0.009f, 12f);
                    s.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    s.transform.localScale = new Vector3(0.28f, 26f, 1f);
                    var mf = s.AddComponent<MeshFilter>(); mf.sharedMesh = UnitQuad;
                    var mr = s.AddComponent<MeshRenderer>();
                    var m = new Material(LRMaterials.ShadowS); m.SetTexture("_MainTex", LRMaterials.Soft); m.SetFloat("_Strength", 0.45f);
                    mr.sharedMaterial = m; mr.shadowCastingMode = ShadowCastingMode.Off;
                }
        }

        void PlaceFinish(float distance)
        {
            if (_finish != null) Destroy(_finish);
            _finish = new GameObject("Finish");
            _finish.transform.SetParent(_root.transform, false);
            var line = Quad("FinishLine", new Vector3(0f, 0.012f, distance), new Vector2(10.5f, 1.2f), LRMaterials.Checker, new Vector2(30f, 4f));
            line.transform.SetParent(_finish.transform, true);
            var pole = new Material(LRMaterials.Lit); pole.SetColor("_Color", new Color(0.08f, 0.08f, 0.09f)); pole.SetFloat("_Metallic", 0.8f); pole.SetFloat("_Glossiness", 0.6f);
            var red = new Material(LRMaterials.Lit); red.SetColor("_Color", new Color(0.6f, 0.02f, 0.04f)); red.SetColor("_EmissionColor", new Color(2.6f, 0.08f, 0.12f));
            var white = new Material(LRMaterials.Lit); white.SetColor("_Color", Color.white); white.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f));
            for (int s = -1; s <= 1; s += 2)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(_finish.transform, false);
                p.transform.position = new Vector3(s * 5.9f, 3.1f, distance);
                p.transform.localScale = new Vector3(0.3f, 6.2f, 0.3f);
                p.GetComponent<MeshRenderer>().sharedMaterial = pole;
            }
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(_finish.transform, false);
            bar.transform.position = new Vector3(0f, 6.0f, distance);
            bar.transform.localScale = new Vector3(12.1f, 0.9f, 0.25f);
            bar.GetComponent<MeshRenderer>().sharedMaterial = red;
            for (int i = 0; i < 12; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(_finish.transform, false);
                c.transform.position = new Vector3(-5.5f + i, 6.0f + ((i & 1) == 0 ? 0.22f : -0.22f), distance - 0.14f);
                c.transform.localScale = new Vector3(0.5f, 0.42f, 0.02f);
                c.GetComponent<MeshRenderer>().sharedMaterial = white;
            }
            var fl = new GameObject("FinishLight").AddComponent<Light>();
            fl.transform.SetParent(_finish.transform, false);
            fl.transform.position = new Vector3(0f, 5.2f, distance - 1f);
            fl.color = new Color(1f, 0.25f, 0.25f); fl.intensity = 2.2f; fl.range = 16f;
        }

        static Mesh _quad;
        static Mesh UnitQuad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh();
                _quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
                _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                _quad.RecalculateNormals();
                _quad.RecalculateBounds();
                return _quad;
            }
        }
        public static Mesh SharedQuad { get { return UnitQuad; } }

        GameObject Quad(string name, Vector3 pos, Vector2 size, Texture tex, Vector2 tiling)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = UnitQuad;
            var mr = go.AddComponent<MeshRenderer>();
            var m = new Material(LRMaterials.RoadS);
            m.SetTexture("_MainTex", tex);
            m.SetTextureScale("_MainTex", tiling);
            m.SetColor("_Color", new Color(0.9f, 0.9f, 0.9f));
            m.SetFloat("_Glossiness", 0.45f);
            m.renderQueue = 1990;
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public void RenderProbeNow()
        {
            if (_probe == null) return;
            if (Follow != null) _probe.transform.position = new Vector3(0f, 1.2f, Follow.position.z + 10f);
            _probe.RenderProbe();
        }

        void Update()
        {
            if (_root == null) return;
            Vector3 f = Follow != null ? Follow.position : Vector3.zero;
            // arka plan paralaksi: uzak siluet kamerayla yavasca kayar
            if (_backdrop != null) _backdrop.position = new Vector3(_backdrop.position.x, _backdrop.position.y, f.z * 0.88f);
            if (_rain != null) _rain.transform.position = new Vector3(f.x * 0.5f, 0f, f.z + 6f);

            _cullTimer -= Time.unscaledDeltaTime;
            if (_cullTimer <= 0f)
            {
                _cullTimer = 0.15f;
                int maxOn = GameSettings.QualityLevel == 0 ? 10 : (GameSettings.QualityLevel == 1 ? 18 : 28);
                float radius = 70f;
                // en yakin isiklari ac
                _tmp.Clear();
                for (int i = 0; i < _lights.Count; i++)
                {
                    float d = Mathf.Abs(_lightPos[i].z - (f.z + 12f)) + Mathf.Abs(_lightPos[i].x - f.x) * 0.25f;
                    if (d < radius) _tmp.Add(new KeyValuePair<float, int>(d, i));
                    else if (_lights[i].enabled) _lights[i].enabled = false;
                }
                _tmp.Sort((a, b) => a.Key.CompareTo(b.Key));
                for (int k = 0; k < _tmp.Count; k++) _lights[_tmp[k].Value].enabled = k < maxOn;
            }
            if (GameSettings.QualityLevel >= 2)
            {
                _probeTimer -= Time.unscaledDeltaTime;
                if (_probeTimer <= 0f) { _probeTimer = 1.2f; RenderProbeNow(); }
            }
        }
        readonly List<KeyValuePair<float, int>> _tmp = new List<KeyValuePair<float, int>>();

        public void Unload()
        {
            _lights.Clear(); _lightPos.Clear();
            if (_root != null)
            {
                // meshleri ve dokulari bosalt
                var mfs = _root.GetComponentsInChildren<MeshFilter>(true);
                var seen = new HashSet<UnityEngine.Object>();
                foreach (var mf in mfs) if (mf.sharedMesh != null && mf.sharedMesh != UnitQuad && seen.Add(mf.sharedMesh)) Destroy(mf.sharedMesh);
                var mrs = _root.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var mr in mrs)
                    foreach (var m in mr.sharedMaterials)
                    {
                        if (m == null || !seen.Add(m)) continue;
                        foreach (var p in new[] { "_MainTex", "_EmissionMap" })
                        {
                            var tx = m.HasProperty(p) ? m.GetTexture(p) : null;
                            if (tx != null && tx is Texture2D && tx != LRMaterials.Checker && tx != LRMaterials.Soft && seen.Add(tx)) Destroy(tx);
                        }
                        Destroy(m);
                    }
                Destroy(_root);
            }
            _root = null; _baseTile = null; _backdrop = null; _finish = null; Current = null; _tiles = 0;
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
