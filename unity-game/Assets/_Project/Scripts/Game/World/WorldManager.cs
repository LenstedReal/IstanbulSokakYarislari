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
            // ortam/sis: notr gece (lacivert golgeler), turuncu pus yok; sicaklik sokak lambalarindan gelir
            new TrackInfo("bogaz",   "map.bogaz",   "World/bogaz",   280f, 0.62f, true,  0.84f, "Maps/m_bogaz",   new Color(0.140f,0.155f,0.210f), new Color(0.040f,0.050f,0.080f), 0.0035f),
            new TrackInfo("taksim",  "map.taksim",  "World/taksim",  280f, 0.45f, false, 1.00f, "Maps/m_taksim",  new Color(0.165f,0.165f,0.185f), new Color(0.048f,0.052f,0.068f), 0.0030f),
            new TrackInfo("beyoglu", "map.beyoglu", "World/beyoglu", 230f, 0.55f, true,  0.72f, "Maps/m_beyoglu", new Color(0.160f,0.155f,0.170f), new Color(0.050f,0.050f,0.064f), 0.0045f),
            new TrackInfo("kadikoy", "map.kadikoy", "World/kadikoy", 280f, 0.30f, false, 1.00f, "Maps/m_kadikoy", new Color(0.140f,0.150f,0.200f), new Color(0.042f,0.050f,0.075f), 0.0030f),
        };
        public static TrackInfo Get(string id)
        {
            foreach (var t in All) if (t.Id == id) return t;
            return All[0];
        }
        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
            return 0;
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
        ParticleSystem _rain, _snow;
        ReflectionProbe _probe;
        Light _moon;
        GameObject _finish;
        float _cullTimer, _probeTimer;
        int _tiles;

        public Transform Follow;   // isik ayiklama ve arka plan paralaksi icin (genelde kamera)

        void Awake()
        {
            I = this;
            GameSettings.Changed += OnSettingsChanged;
        }

        void OnDestroy()
        {
            GameSettings.Changed -= OnSettingsChanged;
        }

        public static IEnumerator LoadTrack(string id, float raceLengthM, Action<float> progress)
        {
            var w = I;
            var t = Tracks.Get(id);
            w.GarageClear(false);   // garaj kapanir, pist gorunur
            if (w.Current == t && w._root != null)
            {
                w.CameraSideClear(false);   // gizlenen nesneler kopyalara gizli gecmesin
                w.EnsureTiles(raceLengthM);
                w.ExtendRow(raceLengthM);
                w.SetupEnvironment(t);   // ayni bolge, farkli hava
                w.PlaceFinish(raceLengthM);
                w.RenderProbeNow();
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
            TagLayers(tile.transform, w._backdrop);      // kopyalardan once: katman kopyalara gecer
            TrimTreesNearStart(tile.transform, t.TileLength);   // bahis/kalkis kamerasinin onunde agac kalmasin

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
            Crowd.Build(w._root.transform, "ExtrasSeyirci", 0f, -14f, 15f, 0.2f, 4.6f, 34, false);
            yield return null;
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

        GameObject _rowA, _rowB;
        float _rowStep;
        int _rowEnd;

        /// <summary>Iki yapi blogunu butun parkur boyunca donusumlu dizer (mesh ve malzeme paylasilir).</summary>
        IEnumerator LoadRow(string a, string b, float step, float raceLengthM)
        {
            _rowA = null; _rowB = null; _rowStep = step; _rowEnd = 1;
            yield return LoadDetail(a, o => _rowA = o);
            yield return LoadDetail(b, o => _rowB = o);
            if (_rowA == null || _rowB == null) yield break;
            _rowB.transform.localPosition = new Vector3(0f, 0f, step);
            for (int k = -2; k < 0; k++) CloneRow(k);
            ExtendRow(raceLengthM);
        }

        void CloneRow(int k)
        {
            var c = Instantiate((k & 1) == 0 ? _rowA : _rowB, _root.transform);
            c.name = "Row_" + k;
            c.transform.localPosition = new Vector3(0f, 0f, _rowStep * k);
        }

        void ExtendRow(float raceLengthM)
        {
            if (_rowA == null || _rowB == null) return;
            while ((_rowEnd + 0.5f) * _rowStep < raceLengthM + 230f) CloneRow(++_rowEnd);
        }

        IEnumerator LoadDetail(string name, System.Action<GameObject> loaded = null)
        {
            var data = Resources.Load<TextAsset>("World/" + name);
            if (data == null) { Debug.LogError("Missing track detail: " + name); yield break; }
            GameObject detail = null;
            yield return GlbLoader.Load(data.bytes, new GlbOptions { World = true }, obj => detail = obj, null);
            Resources.UnloadAsset(data);
            if (detail == null) yield break;
            detail.transform.SetParent(_root.transform, false);
            if (loaded != null) loaded(detail);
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
                // sodyum turuncusunu sicak beyaza yaklastir: sicak ama turuncu pus degil
                l.color = Color.Lerp(new Color(a[3], a[4], a[5]), new Color(1f, 0.90f, 0.78f), 0.7f);
                l.intensity = Mathf.Clamp(a[6] * 0.42f, 0.6f, 5f) * 0.72f;   // galerideki sakin mavi gece
                l.range = Mathf.Clamp(Mathf.Sqrt(a[6]) * 5.2f, 6f, 22f);
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.Auto;
                l.enabled = false;
                _lights.Add(l);
                _lightPos.Add(p);
            }
            BuildLightPools(parent, zOff);
        }

        // lamba altlarinda isik havuzu: toplamali yumusak radyal dortgenler, bolum basina tek mesh (tek cizim)
        Material _poolMat;

        void BuildLightPools(Transform parent, float zOff)
        {
            if (_lightData.Count == 0) return;
            if (_poolMat == null) _poolMat = LRMaterials.Additive(LRMaterials.Radial, new Color(1f, 0.74f, 0.48f, 0.16f));
            var pv = new List<Vector3>(); var puv = new List<Vector2>(); var pt = new List<int>();
            foreach (var a in _lightData)
            {
                float r = Mathf.Clamp(Mathf.Sqrt(a[6]) * 2.4f, 3f, 6.5f);
                float y = Mathf.Abs(a[0]) > 5.3f ? 0.165f : 0.012f;
                if (a[1] < 1.5f) continue;   // yerdeki kucuk isiklar icin havuz yok
                float x = a[0], z = a[2] + zOff;
                int b = pv.Count;
                pv.Add(new Vector3(x - r, y, z - r)); pv.Add(new Vector3(x + r, y, z - r));
                pv.Add(new Vector3(x + r, y, z + r)); pv.Add(new Vector3(x - r, y, z + r));
                puv.Add(new Vector2(0f, 0f)); puv.Add(new Vector2(1f, 0f)); puv.Add(new Vector2(1f, 1f)); puv.Add(new Vector2(0f, 1f));
                pt.Add(b); pt.Add(b + 2); pt.Add(b + 1); pt.Add(b); pt.Add(b + 3); pt.Add(b + 2);
            }
            if (pv.Count == 0) return;
            var mesh = new Mesh();
            mesh.name = "LightPools";
            mesh.SetVertices(pv);
            mesh.SetUVs(0, puv);
            mesh.SetTriangles(pt, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("LightPools");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _poolMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // uzaklik ayiklama katmanlari: kamera bunlari motor icinde eler (nesne acip kapatma takilmasi yok)
        const int LayerTile = 8, LayerDetail = 9;

        static void TagLayers(Transform tile, Transform backdrop)
        {
            foreach (var r in tile.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (backdrop != null && r.transform.IsChildOf(backdrop)) continue;
                if (r.bounds.size.z > 60f) continue;      // deniz ve ufuk gibi dev yuzeyler her zaman cizilir
                bool small = r.name.StartsWith("Extras", StringComparison.Ordinal) || r.name.StartsWith("Props", StringComparison.Ordinal);
                r.gameObject.layer = small ? LayerDetail : LayerTile;
            }
        }

        /// <summary>Sisin tamamen yuttugu uzaklik (gecirgenlik binde 1) otesindeki bolumler cizilmez; en az 260 m.</summary>
        static void ApplyCullDistance(float fogDensity)
        {
            if (Stage.I == null || Stage.I.Cam == null) return;
            float far = Mathf.Max(260f, 2.7f / Mathf.Max(0.0005f, fogDensity));
            var dist = new float[32];      // 0: kameranin kendi uzak duzlemi
            dist[LayerTile] = far; dist[LayerDetail] = far;
            Stage.I.Cam.layerCullDistances = dist;
        }

        void EnsureTiles(float raceLengthM)
        {
            if (_baseTile == null) return;
            float need = raceLengthM + 240f;      // bitisten sonra fren mesafesi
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
            // notr gece: gok lacivert, ufuk pist rengi, zemin koyu ve notr (turuncu sekme yok)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var part = Weather.Part;
            bool night = part == DayPart.Night;
            float grey = Weather.Overcast(Weather.Now);
            if (night)
            {
                RenderSettings.ambientSkyColor = new Color(0.34f, 0.40f, 0.56f);
                RenderSettings.ambientEquatorColor = new Color(0.22f, 0.25f, 0.34f);
                RenderSettings.ambientGroundColor = t.Ambient * 0.38f;
            }
            else if (part == DayPart.Evening)
            {
                RenderSettings.ambientSkyColor = new Color(0.44f, 0.42f, 0.56f);
                RenderSettings.ambientEquatorColor = new Color(0.46f, 0.34f, 0.32f);
                RenderSettings.ambientGroundColor = new Color(0.16f, 0.13f, 0.14f);
            }
            else
            {
                float m = part == DayPart.Noon ? 1f : 0.88f;
                RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.50f, 0.60f, 0.74f), new Color(0.55f, 0.57f, 0.61f), grey) * m;
                RenderSettings.ambientEquatorColor = new Color(0.42f, 0.44f, 0.46f) * m;
                RenderSettings.ambientGroundColor = new Color(0.20f, 0.19f, 0.18f) * m;
            }
            // gunduz: pencere ve tabela isimalari soner (yalniz dunya malzemeleri)
            _lampsOn = night || part == DayPart.Evening;
            Shader.SetGlobalFloat("_LRDay", night ? 0f : (part == DayPart.Evening ? 0.45f : 1f));
            if (_poolMat != null) _poolMat.SetColor("_TintColor", new Color(1f, 0.74f, 0.48f, 0.16f) * (night ? 1f : (part == DayPart.Evening ? 0.55f : 0f)));
            ApplySky(t, grey);
            if (Stage.I != null && Stage.I.Post != null) Stage.I.Post.Exposure = night ? 1f : (part == DayPart.Evening ? 0.96f : 0.90f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Weather.FogColor(t, Weather.Now);
            RenderSettings.fogDensity = Weather.FogDensity(t, Weather.Now);
            ApplyCullDistance(RenderSettings.fogDensity);
            RenderSettings.reflectionIntensity = 1f;
            float wet = Weather.Wet(t, Weather.Now);
            Shader.SetGlobalFloat("_LRWet", GameSettings.Reflections ? wet : wet * 0.6f);
            Shader.SetGlobalFloat("_LRSnow", Weather.Now == WeatherKind.Snow ? 1f : 0f);

            if (_moon == null)
            {
                var mg = new GameObject("MoonLight");
                mg.transform.SetParent(transform, false);
                _moon = mg.AddComponent<Light>();
                _moon.type = LightType.Directional;
            }
            // gece: govde hatlarini belirginlestiren serin ay. Gunduz: kameranin arkasindan gelen gunes; kapali havada yumusar.
            float sun = 1f - 0.72f * grey;
            _moon.color = night ? new Color(0.76f, 0.86f, 1f) : (part == DayPart.Morning ? new Color(1f, 0.87f, 0.70f) : (part == DayPart.Noon ? new Color(1f, 0.97f, 0.91f) : new Color(1f, 0.62f, 0.40f)));
            _moon.intensity = night ? 0.72f : (part == DayPart.Noon ? 0.95f : (part == DayPart.Morning ? 0.88f : 0.75f)) * sun;
            _moon.transform.rotation = night ? Quaternion.Euler(48f, -35f, 0f) : (part == DayPart.Morning ? Quaternion.Euler(34f, -118f, 0f) : (part == DayPart.Noon ? Quaternion.Euler(54f, -125f, 0f) : Quaternion.Euler(24f, -138f, 0f)))      /* araclarin onu ve kameraya bakan yani aydinlik */;
            _moon.shadows = GameSettings.QualityLevel >= 3 ? LightShadows.Soft : (GameSettings.QualityLevel >= 1 ? LightShadows.Hard : LightShadows.None);
            _moon.shadowStrength = night ? 0.75f : 0.82f * (1f - 0.65f * grey);

            if (_probe == null)
            {
                var pg = new GameObject("ReflectionProbe");
                pg.transform.SetParent(transform, false);
                _probe = pg.AddComponent<ReflectionProbe>();
                _probe.mode = ReflectionProbeMode.Realtime;
                _probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                _probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                // etki alani genis kalir (tum pist probu kullansin); kutu projeksiyonu LR/Lit icinde
                // sokak olcusundeki kutuyla yapilir (_LRBoxMin/_LRBoxMax), bkz. PushProbeBox
                _probe.size = new Vector3(2000f, 400f, 4000f);
                _probe.boxProjection = false;
                _probe.nearClipPlane = 0.3f;
                _probe.farClipPlane = 600f;
                _probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
                _probe.cullingMask = ~(1 << 5);   // UI katmani haric
                _probe.importance = 1;
                _probe.intensity = 1f;
            }
            ApplyProbeQuality();
            _probe.backgroundColor = night ? Weather.FogColor(t, Weather.Now) : _skyTop;
            _probe.transform.position = new Vector3(0f, 1.2f, 0f);
            PushProbeBox();

            if (_rain == null) _rain = CreateRain();
            var em = _rain.emission;
            bool raining = Weather.Now == WeatherKind.Rain, snowing = Weather.Now == WeatherKind.Snow;
            em.enabled = raining;
            if (raining) _rain.Play(); else _rain.Stop();
            bool windy = Weather.Now == WeatherKind.Wind;
            if (windy && _wind == null) _wind = CreateWind();
            if (_wind != null)
            {
                var we = _wind.emission;
                we.enabled = windy;
                if (windy) _wind.Play(); else _wind.Stop();
            }
            if (snowing && _snow == null) _snow = CreateSnow();
            if (_snow != null)
            {
                var se = _snow.emission;
                se.enabled = snowing;
                if (snowing) _snow.Play(); else _snow.Stop();
            }
        }

        // ---------- gokyuzu: ayni sehrin sabah / ogle / aksam ufku. Gece bolgenin kendi fotografi kalir.
        bool _lampsOn = true;
        Color _skyTop = new Color(0.02f, 0.025f, 0.04f);
        MeshRenderer _skyR;
        Material _skyNight, _skyDay;
        string _skyName;

        void ApplySky(TrackInfo t, float grey)
        {
            var part = Weather.Part;
            bool night = part == DayPart.Night;
            _skyTop = night ? new Color(0.02f, 0.025f, 0.04f) : (part == DayPart.Morning ? new Color(0.525f, 0.663f, 0.800f) : (part == DayPart.Noon ? new Color(0.361f, 0.608f, 0.839f) : new Color(0.255f, 0.298f, 0.494f)));
            Color haze = Weather.FogColor(t, Weather.Now);
            if (!night) _skyTop = Color.Lerp(_skyTop, haze, grey);
            if (Stage.I != null && Stage.I.Cam != null) Stage.I.Cam.backgroundColor = _skyTop;
            SkyDome.Apply(transform, night ? null : (part == DayPart.Morning ? "sabah" : (part == DayPart.Noon ? "ogle" : "aksam")), haze, grey);
            if (_skyR == null && _backdrop != null)
            {
                float best = 0f;
                foreach (var r in _backdrop.GetComponentsInChildren<MeshRenderer>(true))      // en genis duzlem ufuktur
                    if (r.bounds.size.z > best) { best = r.bounds.size.z; _skyR = r; }
                _skyNight = _skyR != null ? _skyR.sharedMaterial : null;
            }
            if (_skyR == null || _skyNight == null) return;
            if (night) { _skyR.sharedMaterial = _skyNight; return; }
            string name = "World/ufuk_" + (t.Id == "bogaz" || t.Id == "beyoglu" ? "bogaz" : "kadikoy") + (part == DayPart.Morning ? "_sabah" : (part == DayPart.Noon ? "_ogle" : "_aksam"));
            if (_skyDay == null) { _skyDay = new Material(_skyNight) { name = "ufuk" }; _skyName = null; }      // sokak bosalinca malzeme de silinir: doku yeniden takilir
            if (_skyName != name)
            {
                var tex = Resources.Load<Texture2D>(name);
                if (tex == null) { Debug.LogError("[World] ufuk yok: " + name); _skyR.sharedMaterial = _skyNight; return; }
                _skyDay.SetTexture("_EmissionMap", tex);
                _skyDay.SetColor("_EmissionColor", Color.white);
                _skyName = name;
            }
            _skyDay.SetColor("_HazeColor", new Color(haze.r, haze.g, haze.b, grey));
            _skyR.sharedMaterial = _skyDay;
        }

        ParticleSystem _wind;
        static Material _windMat;

        /// <summary>Ruzgar: yol boyunca savrulan kuru yapraklar.</summary>
        ParticleSystem CreateWind()
        {
            var go = new GameObject("Wind");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.maxParticles = GameSettings.QualityLevel == 0 ? 90 : 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-3.4f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.5f);
            vel.z = new ParticleSystem.MinMaxCurve(-5.2f);
            var em = ps.emission;
            em.rateOverTime = GameSettings.QualityLevel == 0 ? 30 : 80;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(26f, 3.2f, 90f);
            sh.position = new Vector3(4f, 2.3f, 24f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.View;
            if (_windMat == null)
            {
                _windMat = new Material(LRMaterials.FadeS) { name = "Yaprak" };
                _windMat.SetTexture("_MainTex", LRMaterials.Radial);
                _windMat.SetColor("_Color", new Color(0.46f, 0.28f, 0.10f, 1f));
                _windMat.SetFloat("_Glossiness", 0.1f); _windMat.SetFloat("_Metallic", 0f);
            }
            r.sharedMaterial = _windMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        /// <summary>Kar: yavas inen yumusak taneler; yol boyunca uzun kutu (arac hizlaninca kar bitmesin).</summary>
        ParticleSystem CreateSnow()
        {
            var go = new GameObject("Snow");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.2f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.075f);
            main.maxParticles = GameSettings.QualityLevel == 0 ? 700 : 1800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.86f, 0.90f, 1f, 0.75f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.9f);
            vel.y = new ParticleSystem.MinMaxCurve(-3.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.4f);
            var em = ps.emission;
            em.rateOverTime = GameSettings.QualityLevel == 0 ? 300 : 800;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(28f, 5f, 90f);
            sh.position = new Vector3(0f, 5.5f, 24f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.alignment = ParticleSystemRenderSpace.View;
            if (_snowMat == null) _snowMat = LRMaterials.Additive(LRMaterials.Radial, new Color(0.85f, 0.9f, 1f, 0.8f));
            r.sharedMaterial = _snowMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static Material _snowMat;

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
            if (_rainMat == null) _rainMat = LRMaterials.Additive(LRMaterials.Streak, new Color(0.6f, 0.65f, 0.8f, 0.55f));
            r.sharedMaterial = _rainMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static Material _rainMat;   // her pist yuklemesinde yeniden uretilmez

        void BuildStartLine()
        {
            var g = Quad("StartLine", new Vector3(0f, 0.012f, 0f), new Vector2(10.5f, 0.7f), LRMaterials.Checker, new Vector2(15f, 1f));      // 35 cm kareler, iki sira
            g.transform.SetParent(_root.transform, true);
            // sahneleme kutulari: her serit icin beyaz cerceve (cizginin hemen gerisi)
            for (int i = -1; i <= 1; i += 2)
            {
                float lx = i * 1.75f;
                foreach (var q in new[] {
                    Quad("Stage", new Vector3(lx - 1.3f, 0.011f, -2.9f), new Vector2(0.1f, 5.0f), Texture2D.whiteTexture, Vector2.one),
                    Quad("Stage", new Vector3(lx + 1.3f, 0.011f, -2.9f), new Vector2(0.1f, 5.0f), Texture2D.whiteTexture, Vector2.one),
                    Quad("Stage", new Vector3(lx, 0.011f, -5.4f), new Vector2(2.7f, 0.1f), Texture2D.whiteTexture, Vector2.one),
                    Quad("Stage", new Vector3(lx, 0.011f, -0.75f), new Vector2(2.7f, 0.08f), Texture2D.whiteTexture, Vector2.one) })
                    q.transform.SetParent(_root.transform, true);
            }
            StartTower.Build(_root.transform, new Vector3(-6.75f, 0f, 2.8f));   // kameranin karsi tarafi: araclari kapatmaz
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

        static Mesh _cubeMesh;   // Unity'nin hazir kup meshi: paylasilir, bosaltmada silinmez

        internal static void Box(Transform parent, Vector3 localPos, Vector3 size, Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(c.GetComponent<Collider>());
            if (_cubeMesh == null) _cubeMesh = c.GetComponent<MeshFilter>().sharedMesh;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = localPos;
            c.transform.localScale = size;
            var r = c.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void PlaceFinish(float distance)
        {
            if (_finish != null) Destroy(_finish);
            _finish = new GameObject("Finish");
            _finish.transform.SetParent(_root.transform, false);
            StreetBoards.Build(_finish.transform, distance);
            Confetti.Build(_finish.transform, distance);
            Crowd.BuildLine(_finish.transform, "ExtrasYolSeyirci", 15.5f, distance - 14.5f, 77);
            Crowd.Build(_finish.transform, "ExtrasBitisSeyirci", distance, -14f, 14f, -0.8f, 0.8f, 61, true);   // bitiste ikinci grup
            var line = Quad("FinishLine", new Vector3(0f, 0.012f, distance), new Vector2(10.5f, 1.4f), LRMaterials.Checker, new Vector2(15f, 2f));      // 35 cm kareler, dort sira
            line.transform.SetParent(_finish.transform, true);
            // mesafe isaretleri: her 100 m'de serit kenarlarinda boyali enine cizgiler (cizgi sayisi = yuz metre)
            for (float d = 100f; d < distance - 1f; d += 100f)
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(d / 100f), 1, 8);
                for (int k = 0; k < n; k++)
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        var m = Quad("Mark", new Vector3(sd * 4.35f, 0.011f, d + k * 0.55f), new Vector2(1.1f, 0.22f), Texture2D.whiteTexture, Vector2.one);
                        m.transform.SetParent(_finish.transform, true);
                    }
            }
            var pole = new Material(LRMaterials.Lit); pole.SetColor("_Color", new Color(0.08f, 0.08f, 0.09f)); pole.SetFloat("_Metallic", 0.8f); pole.SetFloat("_Glossiness", 0.6f);
            var red = new Material(LRMaterials.Lit); red.SetColor("_Color", new Color(0.6f, 0.02f, 0.04f)); red.SetColor("_EmissionColor", new Color(1.1f, 0.05f, 0.08f));
            var white = new Material(LRMaterials.Lit); white.SetColor("_Color", Color.white); white.SetColor("_EmissionColor", new Color(0.85f, 0.85f, 0.85f));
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

        /// <summary>Probu hemen (tek karede, dilimsiz) yeniden ceker. Pist yukleme ve garaj icin.</summary>
        public void RenderProbeNow()
        {
            RefreshProbe(false);
        }

        int _probeId = -1;

        // sliced: yuzleri karelere yayarak ceker (yaris sirasinda takilma olmasin)
        void RefreshProbe(bool sliced)
        {
            if (_probe == null) return;
            if (sliced && _probeId >= 0 && !_probe.IsFinishedRendering(_probeId)) return;   // onceki cekim surmekte
            if (_inGarage) _probe.transform.position = Stage.GaragePos + new Vector3(-1.9f, 1.3f, 2.6f);   // arabanin yaninda, icinde degil
            else if (Follow != null) _probe.transform.position = new Vector3(0f, 1.2f, Follow.position.z + 10f);
            _probe.timeSlicingMode = sliced ? ReflectionProbeTimeSlicingMode.IndividualFaces : ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            _probeId = _probe.RenderProbe();
            PushProbeBox();
        }

        // kalite: cozunurluk 128/256, HDR, golgesiz cekim (mobil maliyet)
        void ApplyProbeQuality()
        {
            if (_probe == null) return;
            int res = GameSettings.QualityLevel >= 2 ? 256 : 128;
            if (_probe.resolution != res) _probe.resolution = res;
            _probe.hdr = true;
            // dengeli ve altinda kucuk suslemeler proba cizilmez (yansimada secilmez, cekim hafifler)
            _probe.cullingMask = GameSettings.QualityLevel >= 3 ? ~(1 << 5) : ~((1 << 5) | (1 << LayerDetail));
            _probe.shadowDistance = GameSettings.QualityLevel >= 3 ? 30f : 0f;
        }

        void OnSettingsChanged()
        {
            ApplyProbeQuality();
            if (_root != null) RefreshProbe(false);
        }

        // LR/Lit kutu projeksiyonu: sokak genisligi (~cephe hatti), zemin y=0, prob etrafinda +-80 m
        void PushProbeBox()
        {
            if (_probe == null) return;
            Vector3 c = _probe.transform.position;
            Shader.SetGlobalVector("_LRProbeCenter", new Vector4(c.x, c.y, c.z, 1f));
            if (_inGarage)
            {
                Vector3 g = Stage.GaragePos;
                Shader.SetGlobalVector("_LRBoxMin", new Vector4(g.x - 7.6f, -0.02f, g.z - 6.9f, 1f));
                Shader.SetGlobalVector("_LRBoxMax", new Vector4(g.x + 7.6f, 4.7f, g.z + 10f, 1f));
                return;
            }
            Shader.SetGlobalVector("_LRBoxMin", new Vector4(-10f, -0.02f, c.z - 80f, 1f));
            Shader.SetGlobalVector("_LRBoxMax", new Vector4(10f, 18f, c.z + 80f, 1f));
        }

        void Update()
        {
            if (_root == null || _inGarage) return;   // garajda pist kapali
            Vector3 f = Follow != null ? Follow.position : Vector3.zero;
            // arka plan paralaksi: uzak siluet kamerayla yavasca kayar
            if (_backdrop != null) _backdrop.position = new Vector3(_backdrop.position.x, _backdrop.position.y, f.z * 0.88f);
            if (_rain != null) _rain.transform.position = new Vector3(f.x * 0.5f, 0f, f.z + 6f);
            if (_snow != null) _snow.transform.position = new Vector3(f.x * 0.5f, 0f, f.z);
            if (_wind != null) _wind.transform.position = new Vector3(f.x * 0.5f, 0f, f.z);

            _cullTimer -= Time.unscaledDeltaTime;
            if (_cullTimer <= 0f)
            {
                _cullTimer = 0.15f;
                int maxOn = !_lampsOn ? 0 : GameSettings.QualityLevel <= 1 ? 10 : (GameSettings.QualityLevel == 2 ? 15 : 22);
                float radius = 70f;
                // en yakin isiklari ac
                _tmp.Clear();
                for (int i = 0; i < _lights.Count; i++)
                {
                    float d = Mathf.Abs(_lightPos[i].z - (f.z + 12f)) + Mathf.Abs(_lightPos[i].x - f.x) * 0.25f;
                    bool on = _lights[i].enabled;
                    if (on) d -= 4f;      // yanan isik oncelikli: sinirda yanip sonme olmaz
                    if (d >= radius || maxOn == 0) { if (on) _lights[i].enabled = false; continue; }
                    // sirali araya ekleme: yalniz en yakin maxOn isik tutulur (bellek ayirmaz)
                    int at = _tmp.Count;
                    while (at > 0 && _tmp[at - 1].Key > d) at--;
                    if (at >= maxOn) { if (on) _lights[i].enabled = false; continue; }
                    if (_tmp.Count >= maxOn)
                    {
                        var drop = _lights[_tmp[_tmp.Count - 1].Value];
                        if (drop.enabled) drop.enabled = false;
                        _tmp.RemoveAt(_tmp.Count - 1);
                    }
                    _tmp.Insert(at, new KeyValuePair<float, int>(d, i));
                }
                for (int k = 0; k < _tmp.Count; k++)
                {
                    var l = _lights[_tmp[k].Value];
                    if (!l.enabled) l.enabled = true;
                }
            }
            // dilimli periyodik prob yenileme (ULTRA sik, YUKSEK orta, ORTA seyrek; DUSUK'te gercek zamanli prob kapali)
            if (GameSettings.QualityLevel >= 2)
            {
                _probeTimer -= Time.unscaledDeltaTime;
                if (_probeTimer <= 0f)
                {
                    _probeTimer = GameSettings.QualityLevel >= 3 ? 1.1f : 2.4f;
                    RefreshProbe(true);
                }
            }
        }
        readonly List<KeyValuePair<float, int>> _tmp = new List<KeyValuePair<float, int>>(32);

        public void Unload()
        {
            _lights.Clear(); _lightPos.Clear();
            _rowA = null; _rowB = null;
            if (_skyNight != null && (_skyR == null || _skyR.sharedMaterial != _skyNight))      // gunduz yarisindan sonra gece ufku da bosalir
            {
                if (_skyNight.HasProperty("_EmissionMap")) GlbLoader.Free(_skyNight.GetTexture("_EmissionMap") as Texture2D);
                Destroy(_skyNight);
            }
            if (_root != null)
            {
                // meshleri ve dokulari bosalt
                var mfs = _root.GetComponentsInChildren<MeshFilter>(true);
                var seen = new HashSet<UnityEngine.Object>();
                foreach (var mf in mfs) if (mf.sharedMesh != null && mf.sharedMesh != UnitQuad && mf.sharedMesh != _cubeMesh && seen.Add(mf.sharedMesh)) Destroy(mf.sharedMesh);
                var mrs = _root.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var mr in mrs)
                    foreach (var m in mr.sharedMaterials)
                    {
                        if (m == null || !seen.Add(m)) continue;
                        foreach (var p in new[] { "_MainTex", "_EmissionMap" })
                        {
                            var tx = m.HasProperty(p) ? m.GetTexture(p) : null;
                            if (tx is Texture2D && seen.Add(tx)) GlbLoader.Free((Texture2D)tx);
                        }
                        Destroy(m);
                    }
                Destroy(_root);
            }
            // gunduz ufku eski bolgenin malzemesinden kopyadir: silinmis dokuyu sonraki bolgeye tasimasin
            if (_skyDay != null) Destroy(_skyDay);
            _skyDay = null; _skyName = null;
            _root = null; _baseTile = null; _backdrop = null; _skyR = null; _skyNight = null; _finish = null; Current = null; _tiles = 0; _poolMat = null;
        }

        /// <summary>Baslangic cizgisinin -18..+4 m cevresindeki agaclari (yaprak/govde ucgenleri) suslemeler meshinden cikarir.
        /// Bahis kamerasi (z -8,4) ve kalkis cekimleri bu bolgeye bakar; agac tepesi kadrajin ortasinda yuzuyordu.
        /// Kopyalar ayni meshi paylastigi icin bir kez yapilir; -L kopyasi icin ayni bant L kadar ileride de temizlenir.</summary>
        static void TrimTreesNearStart(Transform tile, float L)
        {
            foreach (var mf in tile.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.name.StartsWith("Extras", System.StringComparison.Ordinal)) continue;
                var mesh = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mesh == null || !mesh.isReadable || mr == null) continue;
                var mats = mr.sharedMaterials;
                var verts = mesh.vertices;
                var m2w = mf.transform.localToWorldMatrix;
                Mesh copy = null;
                for (int sm = 0; sm < mesh.subMeshCount && sm < mats.Length; sm++)
                {
                    string mn = mats[sm] != null ? mats[sm].name : "";
                    if (mn.IndexOf("agac", System.StringComparison.Ordinal) < 0 && mn.IndexOf("palmiye", System.StringComparison.Ordinal) < 0) continue;
                    var tri = mesh.GetTriangles(sm);
                    var keep = new List<int>(tri.Length);
                    for (int i = 0; i + 2 < tri.Length; i += 3)
                    {
                        float z = m2w.MultiplyPoint3x4((verts[tri[i]] + verts[tri[i + 1]] + verts[tri[i + 2]]) / 3f).z;
                        bool near = (z > -18f && z < 4f) || (z > L - 18f && z < L + 4f);
                        if (near) continue;
                        keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]);
                    }
                    if (keep.Count == tri.Length) continue;
                    if (copy == null) { copy = UnityEngine.Object.Instantiate(mesh); copy.name = mesh.name; }
                    copy.SetTriangles(keep, sm);
                }
                if (copy != null) { mf.sharedMesh = copy; UnityEngine.Object.Destroy(mesh); }   // eski mesh bellekte kalmasin
            }
        }

        /// <summary>Dort aracli yarista en sol serit kaldirim kenarindan gecer: park halindeki araclar kalkar.</summary>
        public void ParkedCars(bool on)
        {
            if (_root == null) return;
            foreach (var r in _root.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("ExtrasPark", System.StringComparison.Ordinal)) r.gameObject.SetActive(on);
        }

        bool _inGarage;

        /// <summary>Garaj acikken pist butunuyle kapanir (cizim ve isik harcamaz); yarista geri gelir.</summary>
        public void GarageClear(bool on)
        {
            if (on)
            {
                bool first = !_inGarage;
                _inGarage = true;
                if (_root != null) _root.SetActive(false);
                if (_rain != null) _rain.gameObject.SetActive(false);
                if (_snow != null) _snow.gameObject.SetActive(false);
                if (_wind != null) _wind.gameObject.SetActive(false);
                GarageRoom.Show(true);
                GarageEnvironment();
                if (first) RefreshProbe(false);
                return;
            }
            if (!_inGarage) return;
            _inGarage = false;
            GarageRoom.Show(false);
            if (_rain != null) _rain.gameObject.SetActive(true);
            if (_snow != null) _snow.gameObject.SetActive(true);
            if (_wind != null) _wind.gameObject.SetActive(true);
            if (_root != null)
            {
                _root.SetActive(true);
                if (Current != null) SetupEnvironment(Current);
            }
            _probeTimer = 0f;
        }

        /// <summary>Garajin ortam isigi: arabalar icin yumusak tavan isigi, sis ve yagmur yok.</summary>
        void GarageEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.27f, 0.23f, 0.21f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.09f, 0.10f);
            RenderSettings.fog = false;
            if (Stage.I != null && Stage.I.Post != null) Stage.I.Post.Exposure = 1f;      // garaj gunduz ayarini tasimaz
            Shader.SetGlobalFloat("_LRDay", 0f);
            RenderSettings.reflectionIntensity = 1f;
            if (_moon == null) return;
            _moon.color = new Color(1f, 0.98f, 0.95f);
            _moon.intensity = 0.80f;
            _moon.transform.rotation = Quaternion.Euler(55f, 156f, 0f);   // tavandan, kamera tarafindan
        }

        /// <summary>LR neonu sonunce/yaninca govdedeki yansimayi yeniler (yalniz garajda, karelere yayarak).</summary>
        public void GarageProbe()
        {
            if (_inGarage) RefreshProbe(true);
        }

        readonly List<Renderer> _sideHidden = new List<Renderer>();

        /// <summary>Yaris kamerasi +X kaldiriminda: kamera ile seritler arasindaki kucuk nesneler (semsiye, sandalye, direk, kiosk) kadraji kapatmasin.</summary>
        public void CameraSideClear(bool on)
        {
            if (_root == null) return;
            if (on)
            {
                foreach (var r in _root.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!r.enabled) continue;
                    var b = r.bounds;
                    if (b.size.magnitude > 24f || b.min.x < 3.9f || b.max.y < 0.25f) continue;   // yol/cephe/zemin boyalari kalir
                    r.enabled = false;
                    _sideHidden.Add(r);
                }
            }
            else
            {
                foreach (var r in _sideHidden) if (r != null) r.enabled = true;
                _sideHidden.Clear();
            }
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
