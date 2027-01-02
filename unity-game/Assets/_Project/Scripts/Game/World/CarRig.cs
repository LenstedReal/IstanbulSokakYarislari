// LR / Istanbul Sokak Yarislari - Arac gorseli: GLB'den yukleme ve onbellek, boya/jant/kaliper,
// fizige bagli teker donusu (cekis tekerleri patinajda motor devrinden), govde yunuslamasi,
// pilot kafa salinimi, egzoz alevi (vites/geri tepme), nitro alevi, lastik dumani, temas golgesi.
using System;
using System.Collections;
using System.Collections.Generic;
using LR.Economy;
using LR.SharedPhysics;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public static class CarLibrary
    {
        static readonly Dictionary<string, GameObject> _tpl = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, int> _refs = new Dictionary<string, int>();
        static readonly HashSet<string> _loading = new HashSet<string>();
        static Transform _hold;

        static Transform Hold
        {
            get
            {
                if (_hold == null)
                {
                    var go = new GameObject("CarTemplates");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    go.SetActive(false);
                    _hold = go.transform;
                }
                return _hold;
            }
        }

        static readonly HashSet<string> _noLod = new HashSet<string>();   // LOD1 dosyasi olmayan araclar ana modeli paylasir (sablon ikiye yazilmaz)
        static string Key(string id, bool lod) { return lod && !_noLod.Contains(id) ? id + "_lod1" : id; }

        public static IEnumerator Ensure(string id, bool lod, Action<float> progress = null)
        {
            string k = Key(id, lod);
            while (_loading.Contains(k)) yield return null;
            if (_tpl.ContainsKey(k)) { if (progress != null) progress(1f); yield break; }
            _loading.Add(k);
            var ta = Resources.Load<TextAsset>("Cars/" + k);
            if (ta == null && lod) { _loading.Remove(k); _noLod.Add(id); yield return Ensure(id, false, progress); yield break; }
            if (ta == null) { Debug.LogError("[Car] model yok: " + k); _loading.Remove(k); yield break; }
            GameObject go = null;
            yield return GlbLoader.Load(ta.bytes, new GlbOptions { World = false, LowTextures = GameSettings.QualityLevel == 0 }, g => go = g, progress);
            Resources.UnloadAsset(ta);
            if (go != null)
            {
                go.name = "TPL_" + k;
                go.transform.SetParent(Hold, false);
                _tpl[k] = go;
            }
            _loading.Remove(k);
        }

        public static GameObject Instantiate(string id, bool lod)
        {
            string k = Key(id, lod);
            GameObject t;
            if (!_tpl.TryGetValue(k, out t) || t == null) return null;
            var g = UnityEngine.Object.Instantiate(t);
            g.name = id;
            int n; _refs.TryGetValue(k, out n); _refs[k] = n + 1;
            return g;
        }

        public static void Release(string id, bool lod)
        {
            string k = Key(id, lod);
            int n; if (_refs.TryGetValue(k, out n)) _refs[k] = Math.Max(0, n - 1);
        }

        /// <summary>Kullanilmayan sablonlari bellekten atar (sahne disi araclar).</summary>
        public static void Trim(int keep)
        {
            if (_tpl.Count <= keep) return;
            var drop = new List<string>();
            foreach (var kv in _tpl)
            {
                int n; _refs.TryGetValue(kv.Key, out n);
                if (n == 0) drop.Add(kv.Key);
            }
            int excess = _tpl.Count - keep;
            for (int i = 0; i < drop.Count && excess > 0; i++, excess--)
            {
                var t = _tpl[drop[i]];
                _tpl.Remove(drop[i]);
                if (t == null) continue;
                var seen = new HashSet<UnityEngine.Object>();
                foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && seen.Add(mf.sharedMesh)) UnityEngine.Object.Destroy(mf.sharedMesh);
                foreach (var mr in t.GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in mr.sharedMaterials)
                    {
                        if (m == null || !seen.Add(m)) continue;
                        var tx = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                        if (tx is Texture2D && seen.Add(tx)) GlbLoader.Free((Texture2D)tx);
                        var ex = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
                        if (ex is Texture2D && seen.Add(ex)) GlbLoader.Free((Texture2D)ex);
                        UnityEngine.Object.Destroy(m);
                    }
                UnityEngine.Object.Destroy(t);
            }
        }
    }

    public sealed class CarRig : MonoBehaviour
    {
        public string CarId { get; private set; }
        public bool Lod { get; private set; }
        public DragSimulation Sim;
        public DriveType Drive = DriveType.RWD;
        public bool IsPlayer;
        public float IdleWheelSpin;      // garaj/sinematik icin sabit teker donusu (rad/s)
        public float IdleSteer;          // garaj gecisi: on tekerlerin direksiyon acisi (derece)
        public float IdleAccel;          // garaj gecisi: govdenin gazda cokmesi, frende dalmasi (m/s2)

        public bool Shown;               // bahis sahnesi: fizik durur, arac Idle* degerleriyle oynatilir
        float _revT = 9f;
        /// <summary>Yerinde gaz verir: devir firlar, govde yana burulur (bahis koyunca / rakip yukseltince).</summary>
        public void Rev() { _revT = 0f; }
        public float IdleDroop;          // lift: suspansiyon bosta, govde tekerlere gore yukarida (m)

        Transform _pivot, _head;
        readonly Transform[] _wheels = new Transform[4];   // FL FR RL RR
        readonly Quaternion[] _wheelBase = new Quaternion[4];
        readonly float[] _wheelAng = new float[4];
        readonly MeshRenderer[] _rimBlur = new MeshRenderer[4];
        readonly float[] _rimFade = new float[4];
        static MaterialPropertyBlock _rimPb;
        static Material _rimMat;

        /// <summary>Hizli donen jantin bulanik hali: tekerin dis yuzunde, donmeyen yari saydam disk.</summary>
        void BuildRimBlur()
        {
            if (Lod || GameSettings.QualityLevel == 0) return;
            if (_rimMat == null)
            {
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "JantBulanik", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                        float ring = 0.5f + 0.5f * Mathf.Sin(r * 46f);
                        float edge = Mathf.Clamp01((1f - r) / 0.05f) * Mathf.Clamp01((r - 0.16f) / 0.06f);      // gobek kapagi acik kalir
                        byte v = (byte)(34f + 26f * ring + 50f * Mathf.Clamp01((r - 0.90f) / 0.06f));
                        px[y * n + x] = new Color32(v, v, (byte)Mathf.Min(255, v + 4), (byte)(255f * edge));
                    }
                tex.SetPixels32(px);
                tex.Apply(true, true);
                _rimMat = new Material(LRMaterials.FadeS) { name = "JantBulanik" };
                _rimMat.SetTexture("_MainTex", tex);
                _rimMat.SetFloat("_Metallic", 0.5f); _rimMat.SetFloat("_Glossiness", 0.45f);
            }
            for (int i = 0; i < 4; i++)
            {
                if (_wheels[i] == null) continue;
                Bounds b = new Bounds(); bool any = false;
                foreach (var r in _wheels[i].GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (!any) continue;
                Vector3 c = transform.InverseTransformPoint(b.center), e = b.extents;
                float rad = Mathf.Min(e.y, Mathf.Max(e.x, e.z)) * 0.70f, half = Mathf.Min(e.x, e.z), side = c.x < 0f ? -1f : 1f;
                var q = new GameObject("RimBlur");
                q.transform.SetParent(_wheels[i].parent, false);
                q.transform.position = transform.TransformPoint(c + new Vector3(side * (half * 0.86f), 0f, 0f));
                q.transform.rotation = transform.rotation * Quaternion.Euler(0f, side > 0f ? -90f : 90f, 0f);
                q.transform.localScale = new Vector3(rad * 2f, rad * 2f, 1f);
                q.AddComponent<MeshFilter>().sharedMesh = WorldManager.SharedQuad;
                _rimBlur[i] = q.AddComponent<MeshRenderer>();
                _rimBlur[i].sharedMaterial = _rimMat;
                _rimBlur[i].shadowCastingMode = ShadowCastingMode.Off;
                _rimBlur[i].enabled = false;
            }
        }

        float _slideA, _slideV, _slideT, _slideSeed = -1f;

        public float SlideYaw { get { return _slideA; } }

        /// <summary>Havaya ozel kayma: kalkista ve patinajda arka savrulur, ruzgarda hizla hafif itilir. Yalniz gorsel; sureyi degistirmez.</summary>
        void Slide(float spin, float speed, float dt)
        {
            if (Sim == null || Shown) return;
            if (_slideSeed < 0f) _slideSeed = Mathf.Repeat(Mathf.Abs(transform.position.x) * 1.7f, 6f);
            var k = Weather.Slide(Weather.Now);
            _slideT += dt;
            float want = 0f;
            if (Sim.Phase == RacePhase.Racing)
            {
                float push = Mathf.Clamp01(spin * 1.3f) * Mathf.Clamp01(speed / 4f) * (1f - Mathf.Clamp01((speed - 24f) / 22f));
                want = k.x * push * Mathf.Sin(_slideT * k.y * 2f * Mathf.PI * 0.5f + _slideSeed);
                want += k.z * Mathf.Clamp01((speed - 18f) / 30f) * (Mathf.PerlinNoise(Time.time * 0.9f, _slideSeed) - 0.35f) * 2f;
            }
            float left = Mathf.Min(dt, 0.05f);
            while (left > 0f)
            {
                float h = Mathf.Min(left, 0.0084f); left -= h;
                _slideV += (70f * (want - _slideA) - 11f * _slideV) * h; _slideA += _slideV * h;
            }
            _slideA = Mathf.Clamp(_slideA, -4f, 4f);
            transform.rotation = Quaternion.Euler(0f, _slideA, 0f);
        }

        float _spinK = 1f;               // fizik tekeri (0,355 m) / modeldeki teker capi: donus yolla uyumlu kalir
        /// <summary>Burnun arac merkezine uzakligi (m): start ve bitis cizgisi burna gore hizalanir.</summary>
        public float NoseZ { get; private set; } = 2.35f;
        readonly List<Transform> _tips = new List<Transform>();
        Quaternion _headBase;
        float _pitch, _pitchVel, _roll, _headT, _flameT, _nitroLerp;
        float _bodyMin = 0.36f, _bodyEnd = 1.5f, _rideY = 0.36f, _heave, _heaveVel, _twist, _twistVel, _lastRpmN, _smokeAcc;   // suspansiyon ve motor sarsintisi
        int _smokeSide;
        int _lastShift, _lastBackfire, _lastBlow;
        readonly List<Renderer> _flames = new List<Renderer>();
        readonly List<Renderer> _nitroFlames = new List<Renderer>();
        ParticleSystem _smoke;
        Light _headlight;
        EngineVoice _voice;
        MaterialPropertyBlock _mpb;

        public EngineVoice Voice { get { return _voice; } }

        public static IEnumerator Spawn(string id, OwnedCar look, bool lod, Action<CarRig> done)
        {
            yield return CarLibrary.Ensure(id, lod);
            var go = CarLibrary.Instantiate(id, lod);
            if (go == null) { done(null); yield break; }
            var rig = go.AddComponent<CarRig>();
            rig.CarId = id; rig.Lod = lod;
            rig.Setup();
            rig.ApplyLook(look);
            done(rig);
        }

        void OnDestroy() { if (_patch != null) Destroy(_patch); if (_neonMat != null) Destroy(_neonMat); CarLibrary.Release(CarId, Lod); }

        void Setup()
        {
            _mpb = new MaterialPropertyBlock();
            var t = transform;
            string[] wn = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
            for (int i = 0; i < 4; i++)
            {
                _wheels[i] = WorldManager.FindDeep(t, wn[i]);
                if (_wheels[i] != null) _wheelBase[i] = _wheels[i].localRotation;
            }
            // govde pivotu: teker/kaliper disindaki her sey (yunuslama ve yalpa icin)
            _pivot = new GameObject("BodyPivot").transform;
            _pivot.SetParent(t, false);
            _pivot.localPosition = new Vector3(0f, 0.36f, 0f);
            var move = new List<Transform>();
            for (int i = 0; i < t.childCount; i++)
            {
                var c = t.GetChild(i);
                if (c == _pivot || c.name.StartsWith("Wheel_") || c.name.StartsWith("Caliper_")) continue;
                move.Add(c);
            }
            // tek kok (VEHICLE_ROOT) durumunda icine in
            if (move.Count == 1 && move[0].childCount > 0 && move[0].GetComponent<MeshRenderer>() == null)
            {
                var root = move[0];
                for (int i = 0; i < 4; i++) if (_wheels[i] != null && _wheels[i].parent == root) _wheels[i].SetParent(t, true);
                var cal = new List<Transform>();
                for (int i = 0; i < root.childCount; i++) if (root.GetChild(i).name.StartsWith("Caliper_")) cal.Add(root.GetChild(i));
                foreach (var c in cal) c.SetParent(t, true);
            }
            foreach (var c in move) c.SetParent(_pivot, true);
            // govde altinin yerden yuksekligi ve uc uzakligi: yunuslarken tampon asfalta girmesin
            foreach (var mf in _pivot.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                for (int q = 0; q < 8; q++)
                {
                    Vector3 cp = t.InverseTransformPoint(mf.transform.TransformPoint(mb.center + Vector3.Scale(mb.extents, new Vector3((q & 1) == 0 ? -1f : 1f, (q & 2) == 0 ? -1f : 1f, (q & 4) == 0 ? -1f : 1f))));
                    _bodyMin = Mathf.Min(_bodyMin, cp.y);
                    _bodyEnd = Mathf.Max(_bodyEnd, Mathf.Abs(cp.z));
                }
            }
            _bodyMin = Mathf.Max(_bodyMin, 0.02f);
            float hub = _wheels[0] != null ? t.InverseTransformPoint(_wheels[0].position).y : 0f;
            if (hub > 0.2f && hub < 0.6f) _spinK = 0.355f / hub;
            BuildRimBlur();
            Vector3 size = MeasureBody(t);

            _head = WorldManager.FindDeep(t, "Driver_Head");
            if (_head != null) _headBase = _head.localRotation;
            FindTips(t);

            // temas golgesi
            var sh = new GameObject("ContactShadow");
            sh.transform.SetParent(t, false);
            sh.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sh.transform.localScale = new Vector3(size.x * 1.18f, size.z * 1.12f, 1f);   // kisa ve uzun araclarda golge govdeye uyar
            sh.transform.localPosition = new Vector3(0f, 0.015f, NoseZ - size.z * 0.5f);
            sh.AddComponent<MeshFilter>().sharedMesh = WorldManager.SharedQuad;
            var smr = sh.AddComponent<MeshRenderer>();
            if (_shadowMat == null)
            {
                _shadowMat = new Material(LRMaterials.ShadowS);
                _shadowMat.SetTexture("_MainTex", LRMaterials.Soft);
                _shadowMat.SetFloat("_Strength", 0.82f);
            }
            smr.sharedMaterial = _shadowMat;
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.receiveShadows = false;

            BuildTirePatches(t, size);
            BuildFlames();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                if (r.gameObject != sh) r.shadowCastingMode = Lod ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        /// <summary>Boyali govdenin arac uzayindaki boyutu; burun mesafesini de yazar.</summary>
        Vector3 MeasureBody(Transform t)
        {
            var inv = t.worldToLocalMatrix;
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            foreach (var r in _pivot.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool paint = false;
                foreach (var m in r.sharedMaterials) if (m != null && m.name == "paint") paint = true;
                var mf = r.GetComponent<MeshFilter>();
                if (!paint || mf == null || mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds; var mtx = inv * r.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var p = mtx.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            if (hi.z - lo.z < 2f || hi.z - lo.z > 8f) return new Vector3(2f, 1.3f, 4.7f);
            NoseZ = Mathf.Clamp(hi.z, 1.4f, 2.8f);
            return hi - lo;
        }

        void FindTips(Transform t)
        {
            if (t.name == "FX_ExhaustTip") _tips.Add(t);
            for (int i = 0; i < t.childCount; i++) FindTips(t.GetChild(i));
        }

        static Mesh _flameMesh;
        static Material _flameMat, _nitroMat, _shadowMat, _smokeMat;   // tum araclar paylasir (her yarista yeni malzeme birikmez)

        /// <summary>Capraz iki duzlemden olusan alev konisi (arkaya dogru, -Z).</summary>
        Mesh _patch;

        /// <summary>Lastiklerin yola degdigi yerde dar ve koyu golge: arac havada durmaz. Dort leke tek cizimde.</summary>
        void BuildTirePatches(Transform t, Vector3 size)
        {
            var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                if (_wheels[i] == null) continue;
                Vector3 c = t.InverseTransformPoint(_wheels[i].position);
                float side = Mathf.Sign(c.x);
                float x = Mathf.Min(Mathf.Abs(c.x), size.x * 0.5f - 0.11f) * side;
                int b = vs.Count;
                const float hx = 0.24f, hz = 0.38f;
                vs.Add(new Vector3(x - hx, 0f, c.z - hz)); vs.Add(new Vector3(x - hx, 0f, c.z + hz));
                vs.Add(new Vector3(x + hx, 0f, c.z + hz)); vs.Add(new Vector3(x + hx, 0f, c.z - hz));
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                ix.Add(b); ix.Add(b + 1); ix.Add(b + 2); ix.Add(b); ix.Add(b + 2); ix.Add(b + 3);
            }
            if (vs.Count == 0) return;
            _patch = new Mesh { name = "TirePatches" };
            _patch.SetVertices(vs); _patch.SetUVs(0, uv); _patch.SetTriangles(ix, 0);
            _patch.RecalculateNormals(); _patch.RecalculateBounds();
            var go = new GameObject("ContactShadow");          // liftte ve gizlemede govde golgesiyle ayni ad
            go.transform.SetParent(t, false);
            go.transform.localPosition = new Vector3(0f, 0.018f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = _patch;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _shadowMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        static Mesh FlameMesh()
        {
            if (_flameMesh != null) return _flameMesh;
            var m = new Mesh();
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int p = 0; p < 2; p++)
            {
                Vector3 side = p == 0 ? Vector3.right : Vector3.up;
                int b = v.Count;
                v.Add(-side * 0.5f); v.Add(side * 0.5f); v.Add(side * 0.5f + Vector3.back); v.Add(-side * 0.5f + Vector3.back);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                tr.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0);
            m.RecalculateBounds();
            m.bounds = new Bounds(new Vector3(0, 0, -0.5f), new Vector3(1.2f, 1.2f, 1.2f));
            _flameMesh = m;
            return m;
        }

        static Texture2D _flameTex;
        static Texture2D FlameTex()
        {
            if (_flameTex != null) return _flameTex;
            const int W = 32, H = 64;
            _flameTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H;
                    float width = Mathf.Lerp(0.9f, 0.05f, v);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(u) / Mathf.Max(0.05f, width));
                    a *= Mathf.Clamp01(1f - v) * Mathf.Clamp01(v * 8f);
                    float core = Mathf.Clamp01(1f - Mathf.Abs(u) / Mathf.Max(0.02f, width * 0.4f)) * (1f - v);
                    _flameTex.SetPixel(x, y, new Color(1f, 0.85f + 0.15f * core, 0.6f + 0.4f * core, a * a));
                }
            _flameTex.wrapMode = TextureWrapMode.Clamp;
            _flameTex.Apply(false, true);
            return _flameTex;
        }

        void BuildFlames()
        {
            if (_flameMat == null)
            {
                _flameMat = LRMaterials.Additive(FlameTex(), new Color(1f, 0.55f, 0.18f, 1.2f));
                _nitroMat = LRMaterials.Additive(FlameTex(), new Color(0.35f, 0.62f, 1f, 1.5f));
            }
            foreach (var tip in _tips)
            {
                _flames.Add(MakeFlame(tip, _flameMat, 0.13f, 0.5f));
                _nitroFlames.Add(MakeFlame(tip, _nitroMat, 0.16f, 1.3f));
            }
            if (!Lod)
            {
                // lastik dumani (arka tekerlerde)
                var go = new GameObject("TireSmoke");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0.25f, -1.4f);
                _smoke = go.AddComponent<ParticleSystem>();
                _smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _smoke.main;
                main.startLifetime = 1.6f; main.startSpeed = 1.2f; main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
                main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = new Color(0.62f, 0.63f, 0.66f, 0.30f);
                var sz = _smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.4f));
                var col = _smoke.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.0f, 0), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var sh = _smoke.shape; sh.enabled = false;       // parcaciklar tek tek, kayan tekerin dibinden atilir (LateUpdate)
                var em = _smoke.emission; em.rateOverTime = 0f;
                var r = go.GetComponent<ParticleSystemRenderer>();
                if (_smokeMat == null)
                {
                    _smokeMat = new Material(LRMaterials.Find("LR/Smoke")) { name = "LastikDumani" };   // isimaz: gri, yari saydam
                    _smokeMat.SetTexture("_MainTex", LRMaterials.Radial);
                }
                r.sharedMaterial = _smokeMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                _smoke.Play();
                BuildSparks();
            }
        }

        ParticleSystem _sparks;
        static Material _sparkMat;

        /// <summary>Egzoz patlamasi: alevin ardindan dusen kivilcimlar ve kucuk gri duman.</summary>
        void Burst()
        {
            if (_tips.Count == 0) return;
            float fwd = Sim != null ? Sim.SpeedMs : 0f;
            foreach (var tip in _tips)
            {
                if (_sparks != null)
                    for (int i = 0; i < 2; i++)
                    {
                        var ep = new ParticleSystem.EmitParams();
                        ep.position = tip.position;
                        ep.velocity = transform.forward * (fwd * 0.75f - UnityEngine.Random.Range(2f, 6f)) + transform.right * UnityEngine.Random.Range(-1.2f, 1.2f) + Vector3.up * UnityEngine.Random.Range(0.3f, 2f);
                        ep.startSize = UnityEngine.Random.Range(0.02f, 0.045f);
                        ep.startLifetime = UnityEngine.Random.Range(0.18f, 0.5f);
                        _sparks.Emit(ep, 1);
                    }
                if (_smoke != null)
                {
                    var sp = new ParticleSystem.EmitParams();
                    sp.position = tip.position - transform.forward * 0.15f;
                    sp.velocity = transform.forward * (fwd * 0.6f - 1f) + Vector3.up * 0.4f;
                    sp.startSize = 0.35f; sp.startLifetime = 0.7f;
                    sp.startColor = new Color(0.45f, 0.45f, 0.48f, 0.16f);
                    _smoke.Emit(sp, 1);
                }
            }
        }

        void BuildSparks()
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(transform, false);
            _sparks = go.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparks.main;
            main.startLifetime = 0.4f; main.startSpeed = 0f; main.startSize = 0.03f;
            main.maxParticles = 64; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.9f;
            main.startColor = new Color(1f, 0.72f, 0.35f, 1f);
            var sh = _sparks.shape; sh.enabled = false;
            var em = _sparks.emission; em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (_sparkMat == null) _sparkMat = LRMaterials.Additive(LRMaterials.Radial, new Color(1f, 0.62f, 0.25f, 3f));
            r.sharedMaterial = _sparkMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            _sparks.Play();
        }

        Renderer MakeFlame(Transform tip, Material m, float width, float len)
        {
            var go = new GameObject("Flame");
            go.transform.SetParent(tip, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(width, width, len);
            go.AddComponent<MeshFilter>().sharedMesh = FlameMesh();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return r;
        }

        public void EnableHeadlights(bool on)
        {
            if (on && _headlight == null && GameSettings.QualityLevel >= 1)
            {
                var go = new GameObject("Headlight");
                go.transform.SetParent(_pivot != null ? _pivot : transform, false);
                go.transform.localPosition = new Vector3(0f, 0.35f, 2.3f);
                go.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                _headlight = go.AddComponent<Light>();
                _headlight.type = LightType.Spot;
                _headlight.spotAngle = 70f; _headlight.range = 32f; _headlight.intensity = 2.6f;
                _headlight.color = new Color(1f, 0.96f, 0.88f);
                _headlight.shadows = LightShadows.None;
                _headlight.renderMode = LightRenderMode.ForcePixel;
            }
            if (_headlight != null) _headlight.enabled = on;
        }

        public void AttachVoice(float volume)
        {
            if (_voice != null) return;
            var go = new GameObject("EngineVoice");
            go.transform.SetParent(transform, false);
            go.AddComponent<AudioSource>();
            _voice = go.AddComponent<EngineVoice>();
            var prof = CarTuning.Profile(CarId);
            _voice.Cylinders = prof.Cylinders;
            _voice.RedlineRpm = prof.RedlineRpm;
            _voice.Volume = volume;
        }

        int _warm, _sprayWheel;
        float _sprayAcc;
        /// <summary>Efekt malzemelerini gorunmeyecek boyda birkac kare cizer: ilk kullanimda ekran karti derleme takilmasi olmaz.</summary>
        public void Prewarm() { _warm = 4; }

        // ---------- gorunum
        public void ApplyLook(OwnedCar look)
        {
            if (look == null) return;
            SetMatColor("paint", look.PaintHex);
            SetFinish(look.Finish);
            SetMatColor("rim", look.RimHex);
            SetMatColor("caliper", look.CaliperHex);
            SetMatColor("carbon", look.AeroHex);
            SetRideHeight(look.RideLevel);
            SetSticker(look.Sticker);
            SetMatColor("seat", look.SeatHex);
            SetMatColor("drl", look.LightHex);
            SetTint(look.Tint);
            SetNeon(look.NeonHex);
            SetStripe(look.StripeHex);
            SetPlate(look.PlateText);
            SetSmoke(look.SmokeHex);
        }

        public const int FinishCount = 4;
        // metalik, puruzsuzluk, vernik
        static readonly Vector3[] Finishes = { Vector3.zero, new Vector3(0.75f, 0.80f, 0.91f), new Vector3(0.10f, 0.34f, 0f), new Vector3(0.40f, 0.84f, 1f) };

        /// <summary>Boya yuzeyi: 0 fabrika parlakligi, 1 metalik, 2 mat, 3 inci. SetMatColor("paint") ardindan cagrilir.</summary>
        public void SetFinish(int kind)
        {
            kind = Mathf.Clamp(kind, 0, FinishCount - 1);
            if (kind == 0) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name != "paint") continue;
                    r.GetPropertyBlock(_mpb, i);
                    _mpb.SetFloat("_Metallic", Finishes[kind].x);
                    _mpb.SetFloat("_Glossiness", Finishes[kind].y);
                    _mpb.SetFloat("_Clearcoat", Finishes[kind].z);
                    r.SetPropertyBlock(_mpb, i);
                }
            }
        }

        public const int RideLevels = 4, StickerCount = 12, TintLevels = 4;
        static readonly float[] TintAlpha = { 0f, 0.18f, 0.32f, 0.48f };   // en koyuda bile surucu secilir

        /// <summary>On ve yan cam filmi. 0 = fabrika.</summary>
        public void SetTint(int level)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            level = Mathf.Clamp(level, 0, TintLevels - 1);
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name != "glass") continue;
                    _mpb.Clear();
                    if (level > 0) _mpb.SetColor("_Color", new Color(0.03f, 0.035f, 0.04f, TintAlpha[level]));
                    r.SetPropertyBlock(_mpb, i);
                }
            }
        }

        GameObject _neon;
        Material _neonMat;

        /// <summary>Neonun yerdeki izi aracin kendi olcusunde: kenar boyunca parlak, altta kisik, disari dogru soner.</summary>
        Mesh NeonMesh()
        {
            float zf = _wheels[0] != null ? transform.InverseTransformPoint(_wheels[0].position).z : 1.3f;
            float zr = _wheels[2] != null ? transform.InverseTransformPoint(_wheels[2].position).z : -1.3f;
            float hw = _wheels[0] != null ? Mathf.Abs(transform.InverseTransformPoint(_wheels[0].position).x) + 0.02f : 0.85f;
            float zc = (zf + zr) * 0.5f, hl = (zf - zr) * 0.5f + 0.45f;
            // halkalar: {kenardan uzaklik, parlaklik}
            float[,] ring = { { -0.55f, 0.10f }, { -0.12f, 0.62f }, { 0f, 1f }, { 0.14f, 0.60f }, { 0.34f, 0.26f }, { 0.62f, 0.07f }, { 0.95f, 0f } };
            const int N = 48;
            int R = ring.GetLength(0);
            var v = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < R; k++)
                for (int i = 0; i < N; i++)
                {
                    float a = i * Mathf.PI * 2f / N, cx = Mathf.Cos(a), sz = Mathf.Sin(a);
                    float d = ring[k, 0], rad = Mathf.Max(0.05f, 0.30f + d);           // koseleri yuvarlak dikdortgen
                    float ix = Mathf.Max(0f, hw - 0.30f), iz = Mathf.Max(0f, hl - 0.30f);
                    if (0.30f + d < 0.05f) { ix = Mathf.Max(0f, hw + d); iz = Mathf.Max(0f, hl + d); }
                    v.Add(new Vector3(Mathf.Sign(cx) * ix * (Mathf.Abs(cx) < 0.001f ? 0f : 1f) + cx * rad, 0f, zc + Mathf.Sign(sz) * iz * (Mathf.Abs(sz) < 0.001f ? 0f : 1f) + sz * rad));
                    col.Add(new Color(1f, 1f, 1f, ring[k, 1])); uv.Add(new Vector2(0.5f, 0.5f));
                }
            for (int k = 0; k + 1 < R; k++)
                for (int i = 0; i < N; i++)
                {
                    int a = k * N + i, b = k * N + (i + 1) % N, c = a + N, d = b + N;
                    t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c);
                }
            var m = new Mesh { name = "Neon" };
            m.SetVertices(v); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            _neon.AddComponent<OwnMesh>().Mesh = m;
            return m;
        }

        /// <summary>Arac alti neon: yere vuran renkli isik. Bos = yok.</summary>
        public void SetNeon(string hex)
        {
            Color c = Color.black;
            bool on = !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c);
            if (!on) { if (_neon != null) _neon.SetActive(false); return; }
            if (_neon == null)
            {
                _neon = new GameObject("Neon");
                _neon.transform.SetParent(transform, false);
                _neon.transform.localPosition = new Vector3(0f, 0.022f, 0f);
                _neon.AddComponent<MeshFilter>().sharedMesh = NeonMesh();
                _neonMat = LRMaterials.Additive(null, c);
                var mr = _neon.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _neonMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            c *= 1.6f; c.a = 1f;
            _neonMat.SetColor("_TintColor", c);
            _neon.SetActive(true);
        }

        /// <summary>Surus yuksekligi: govde tekerleklere gore 1,5 cm adimlarla alcalir (tekerlek yerinde kalir).</summary>
        public void SetRideHeight(int level)
        {
            if (_pivot == null) return;
            level = Mathf.Clamp(level, 0, RideLevels - 1);
            _rideY = 0.36f - level * 0.015f;
            _pivot.localPosition = new Vector3(0f, _rideY, 0f);
        }

        /// <summary>Kapidaki kesintisiz boya alani (olculmus): z ortasi, yerden yukseklik, en. Kapi kolu, cam ve hava girisi disarida kalir.</summary>
        static readonly Dictionary<string, Vector3> StickerSpot = new Dictionary<string, Vector3>
        {
            { "ada_rs", new Vector3(0.013f, 0.568f, 1.36f) },
            { "alaz_x1", new Vector3(0.113f, 0.532f, 1.44f) },
            { "ayaz_gt", new Vector3(0.04f, 0.555f, 2f) },
            { "bozkurt_x", new Vector3(0.003f, 0.787f, 1.8f) },
            { "doruk_20t", new Vector3(0.01f, 0.61f, 2.12f) },
            { "kivilcim_88", new Vector3(0.052f, 0.557f, 1.64f) },
            { "koray_v8", new Vector3(0.03f, 0.6f, 2f) },
            { "kordon_6", new Vector3(0.022f, 0.527f, 1.8f) },
            { "kuzgun_s9", new Vector3(0.253f, 0.588f, 1.64f) },
            { "pars_400", new Vector3(0.015f, 0.55f, 2f) },
            { "poyraz_zr", new Vector3(0.403f, 0.432f, 1.08f) },
            { "ruzgar_s", new Vector3(0.013f, 0.552f, 1.6f) },
            { "safak_v10", new Vector3(0.352f, 0.508f, 1.2f) },
            { "sarnic_16", new Vector3(0.292f, 0.652f, 1.16f) },
            { "simsek_r", new Vector3(0.033f, 0.448f, 1.2f) },
            { "tufan_k8", new Vector3(0.022f, 0.508f, 1.64f) },
            { "volkan_8", new Vector3(0.072f, 0.568f, 1.76f) },
            { "yakamoz_gt", new Vector3(0.02f, 0.53f, 1.84f) },
            { "yanki_q", new Vector3(0.02f, 0.585f, 1.92f) },
            { "yildirim_hb", new Vector3(0.003f, 0.527f, 1.8f) },
            { "zumrut_r", new Vector3(0.033f, 0.508f, 1.6f) },
        };

        /// <summary>Boyali govde ucgenleri, govde (pivot) uzayinda.</summary>
        bool PaintMesh(List<Vector3> pos, List<Vector3> nor, List<int> tri)
        {
            var inv = _pivot.worldToLocalMatrix;
            foreach (var r in _pivot.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var mats = r.sharedMaterials;
                Vector3[] vs = null, ns = null;
                for (int sm = 0; sm < mats.Length && sm < mf.sharedMesh.subMeshCount; sm++)
                {
                    if (mats[sm] == null || mats[sm].name != "paint") continue;
                    if (vs == null)
                    {
                        vs = mf.sharedMesh.vertices; ns = mf.sharedMesh.normals;
                        if (ns == null || ns.Length != vs.Length) break;
                    }
                    var mtx = inv * r.transform.localToWorldMatrix;
                    int b0 = pos.Count;
                    for (int k = 0; k < vs.Length; k++) { pos.Add(mtx.MultiplyPoint3x4(vs[k])); nor.Add(mtx.MultiplyVector(ns[k]).normalized); }
                    foreach (int t in mf.sharedMesh.GetTriangles(sm)) tri.Add(b0 + t);
                }
            }
            return tri.Count > 0;
        }

        /// <summary>Yan cikartma: govdenin iki yanina (kapi hizasi) LR cikartma dokusu. 0 = yok.</summary>
        public void SetSticker(int id)
        {
            foreach (var old in GetComponentsInChildren<Transform>(true))
                if (old != null && old.name.StartsWith("Sticker_")) Destroy(old.gameObject);
            if (id <= 0 || id > StickerCount || _pivot == null) return;
            var mat = CarBranding.StickerMat(id);
            if (mat == null) return;
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var tri = new List<int>();
            var inv = _pivot.worldToLocalMatrix;
            if (!PaintMesh(pos, nor, tri) || _wheels[0] == null || _wheels[2] == null) return;
            // alan: olculmus yer; yoksa iki camurluk arasi, camin alti (doku 4:1)
            float zf = inv.MultiplyPoint3x4(_wheels[0].position).z, zr = inv.MultiplyPoint3x4(_wheels[2].position).z;
            const float Arch = 0.40f;
            float z0 = zr + Arch, z1 = zf - Arch, zc = (z0 + z1) * 0.5f, w = Mathf.Min(z1 - z0, 2.30f);
            Vector3 spot;
            bool known = StickerSpot.TryGetValue(CarId ?? "", out spot);
            if (known) { zc = spot.x; w = spot.z; }
            float h = w * 0.25f;
            if (w < 0.6f) return;
            z0 = zc - w * 0.5f; z1 = zc + w * 0.5f;
            float yLo = float.MaxValue, yHi = float.MinValue;
            for (int k = 0; k < pos.Count; k++)
                if (pos[k].z > z0 && pos[k].z < z1) { yLo = Mathf.Min(yLo, pos[k].y); yHi = Mathf.Max(yHi, pos[k].y); }
            float yc = known ? spot.y - 0.36f : yLo + (yHi - yLo) * 0.41f, y0 = yc - h * 0.5f, y1 = yc + h * 0.5f;
            var poly = new List<Vector3>(12); var pn = new List<Vector3>(12);
            var poly2 = new List<Vector3>(12); var pn2 = new List<Vector3>(12);
            for (int s = -1; s <= 1; s += 2)
            {
                // bu yana bakan ve alana giren ucgenler; en disa yakin olanlar (ic yuzeyler degil)
                float outer = 0f;
                for (int pass = 0; pass < 2; pass++)
                {
                    List<Vector3> ov = null, on = null; List<Vector2> ou = null; List<int> ot = null;
                    if (pass == 1) { ov = new List<Vector3>(); on = new List<Vector3>(); ou = new List<Vector2>(); ot = new List<int>(); }
                    for (int k = 0; k + 2 < tri.Count; k += 3)
                    {
                        Vector3 a = pos[tri[k]], b = pos[tri[k + 1]], c = pos[tri[k + 2]];
                        if (a.z < z0 && b.z < z0 && c.z < z0 || a.z > z1 && b.z > z1 && c.z > z1) continue;
                        if (a.y < y0 && b.y < y0 && c.y < y0 || a.y > y1 && b.y > y1 && c.y > y1) continue;
                        Vector3 na = nor[tri[k]], nb = nor[tri[k + 1]], nc = nor[tri[k + 2]];
                        if ((na.x + nb.x + nc.x) * s < 0.9f) continue;
                        float xm = Mathf.Max(a.x * s, Mathf.Max(b.x * s, c.x * s));
                        if (pass == 0) { outer = Mathf.Max(outer, xm); continue; }
                        if (xm < outer * 0.72f) continue;
                        poly.Clear(); pn.Clear();
                        poly.Add(a); poly.Add(b); poly.Add(c); pn.Add(na); pn.Add(nb); pn.Add(nc);
                        ClipPoly(poly, pn, poly2, pn2, 2, z0, 1f); ClipPoly(poly2, pn2, poly, pn, 2, z1, -1f);
                        ClipPoly(poly, pn, poly2, pn2, 1, y0, 1f); ClipPoly(poly2, pn2, poly, pn, 1, y1, -1f);
                        if (poly.Count < 3) continue;
                        int o = ov.Count;
                        for (int q = 0; q < poly.Count; q++)
                        {
                            var n = pn[q].normalized;
                            ov.Add(poly[q] + n * 0.003f);          // boyanin 3 mm ustu
                            on.Add(n);
                            ou.Add(new Vector2(0.5f + s * (poly[q].z - zc) / w, (poly[q].y - y0) / h));
                        }
                        for (int q = 1; q + 1 < poly.Count; q++) { ot.Add(o); ot.Add(o + q); ot.Add(o + q + 1); }
                    }
                    if (pass == 0 || ot.Count == 0) continue;
                    var mesh = new Mesh { name = "Sticker" };
                    if (ov.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                    mesh.SetVertices(ov); mesh.SetNormals(on); mesh.SetUVs(0, ou); mesh.SetTriangles(ot, 0);
                    mesh.RecalculateTangents(); mesh.RecalculateBounds();
                    var go = new GameObject(s < 0 ? "Sticker_L" : "Sticker_R");
                    go.transform.SetParent(_pivot, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<OwnMesh>().Mesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        /// <summary>Kaput, tavan ve bagajdan gecen cift yaris seridi. Bos = yok.</summary>
        public void SetStripe(string hex)
        {
            foreach (var old in GetComponentsInChildren<Transform>(true))
                if (old != null && old.name == "Stripe") Destroy(old.gameObject);
            if (string.IsNullOrEmpty(hex) || _pivot == null) return;
            var mat = CarBranding.StripeMat(hex);
            if (mat == null) return;
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var tri = new List<int>();
            if (!PaintMesh(pos, nor, tri)) return;
            var ov = new List<Vector3>(); var on = new List<Vector3>(); var ou = new List<Vector2>(); var ot = new List<int>();
            var poly = new List<Vector3>(12); var pn = new List<Vector3>(12);
            var poly2 = new List<Vector3>(12); var pn2 = new List<Vector3>(12);
            for (int s = -1; s <= 1; s += 2)
            {
                float x0 = s < 0 ? -0.27f : 0.07f, x1 = s < 0 ? -0.07f : 0.27f;
                for (int k = 0; k + 2 < tri.Count; k += 3)
                {
                    Vector3 a = pos[tri[k]], b = pos[tri[k + 1]], c = pos[tri[k + 2]];
                    if (a.x < x0 && b.x < x0 && c.x < x0 || a.x > x1 && b.x > x1 && c.x > x1) continue;
                    if (a.y < 0.12f || b.y < 0.12f || c.y < 0.12f) continue;              // alt kisimlar degil
                    Vector3 na = nor[tri[k]], nb = nor[tri[k + 1]], nc = nor[tri[k + 2]];
                    if (na.y + nb.y + nc.y < 1.05f) continue;                              // yukari bakan yuzler
                    poly.Clear(); pn.Clear();
                    poly.Add(a); poly.Add(b); poly.Add(c); pn.Add(na); pn.Add(nb); pn.Add(nc);
                    ClipPoly(poly, pn, poly2, pn2, 0, x0, 1f); ClipPoly(poly2, pn2, poly, pn, 0, x1, -1f);
                    if (poly.Count < 3) continue;
                    int o = ov.Count;
                    for (int q = 0; q < poly.Count; q++)
                    {
                        var n = pn[q].normalized;
                        ov.Add(poly[q] + n * 0.0025f); on.Add(n); ou.Add(new Vector2(poly[q].x, poly[q].z));
                    }
                    for (int q = 1; q + 1 < poly.Count; q++) { ot.Add(o); ot.Add(o + q); ot.Add(o + q + 1); }
                }
            }
            if (ot.Count == 0) return;
            Attach("Stripe", ov, on, ou, ot, mat);
        }

        void Attach(string name, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Material mat)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(_pivot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<OwnMesh>().Mesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        string _plateNow = "";

        /// <summary>Oyuncunun yazdirdigi plaka: on ve arka plakanin kavisine oturan yeni yuz. Bos = LENSTEDREAL.</summary>
        public void SetPlate(string text)
        {
            if (text == null) text = "";
            if (_pivot == null || text == _plateNow) return;
            _plateNow = text;
            foreach (var old in GetComponentsInChildren<Transform>(true))
                if (old != null && old.name == "PlateFace") Destroy(old.gameObject);
            var mat = text == "" ? null : CarBranding.PlateMat(text);
            var inv = _pivot.worldToLocalMatrix;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name != "Plate_Front" && r.name != "Plate_Rear") continue;
                r.enabled = mat == null;
                var mf = r.GetComponent<MeshFilter>();
                if (mat == null || mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) { r.enabled = true; continue; }
                var mtx = inv * r.transform.localToWorldMatrix;
                var vs = mf.sharedMesh.vertices;
                Vector3 lo = Vector3.one * 999f, hi = Vector3.one * -999f;
                for (int i = 0; i < vs.Length; i++) { vs[i] = mtx.MultiplyPoint3x4(vs[i]); lo = Vector3.Min(lo, vs[i]); hi = Vector3.Max(hi, vs[i]); }
                float side = lo.z + hi.z > 0f ? 1f : -1f, xc = (lo.x + hi.x) * 0.5f, yc = (lo.y + hi.y) * 0.5f;
                // yuzey: z = a + b x^2 + c y (en kucuk kareler), sonra en cikintili noktanin ustune alinir
                double n0 = vs.Length, sp = 0, sq = 0, spp = 0, sqq = 0, spq = 0, sz = 0, spz = 0, sqz = 0;
                foreach (var v in vs)
                {
                    double p = (v.x - xc) * (v.x - xc), q = v.y - yc, z = v.z;
                    sp += p; sq += q; spp += p * p; sqq += q * q; spq += p * q; sz += z; spz += p * z; sqz += q * z;
                }
                double det = n0 * (spp * sqq - spq * spq) - sp * (sp * sqq - spq * sq) + sq * (sp * spq - spp * sq);
                if (System.Math.Abs(det) < 1e-12) { r.enabled = true; continue; }
                float fa = (float)((sz * (spp * sqq - spq * spq) - sp * (spz * sqq - spq * sqz) + sq * (spz * spq - spp * sqz)) / det);
                float fb = (float)((n0 * (spz * sqq - spq * sqz) - sz * (sp * sqq - spq * sq) + sq * (sp * sqz - spz * sq)) / det);
                float fc = (float)((n0 * (spp * sqz - spz * spq) - sp * (sp * sqz - spz * sq) + sz * (sp * spq - spp * sq)) / det);
                float lift = 0f;
                foreach (var v in vs) lift = Mathf.Max(lift, side * (v.z - (fa + fb * (v.x - xc) * (v.x - xc) + fc * (v.y - yc))));
                const int N = 24;
                float hw = (hi.x - lo.x) * 0.5f, hh = (hi.y - lo.y) * 0.5f;
                var ov = new List<Vector3>(); var on = new List<Vector3>(); var ou = new List<Vector2>(); var ot = new List<int>();
                for (int i = 0; i <= N; i++)
                    for (int j = 0; j < 2; j++)
                    {
                        float u = i / (float)N, x = -side * (u * 2f - 1f) * hw, y = (j * 2f - 1f) * hh;      // u, plakaya bakana gore soldan saga
                        ov.Add(new Vector3(xc + x, yc + y, fa + fb * x * x + fc * y + side * lift));
                        on.Add(new Vector3(-2f * fb * x * side, -fc * side, side).normalized);
                        ou.Add(new Vector2(u, j));
                    }
                for (int i = 0; i < N; i++) { int a = i * 2; ot.Add(a); ot.Add(a + 1); ot.Add(a + 2); ot.Add(a + 1); ot.Add(a + 3); ot.Add(a + 2); }
                Attach("PlateFace", ov, on, ou, ot, mat);
            }
        }

        /// <summary>Lastik dumani rengi. Bos = gri.</summary>
        public void SetSmoke(string hex)
        {
            if (_smoke == null) return;
            Color c = Color.white;
            bool on = !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c);
            if (!on) c = new Color(0.62f, 0.63f, 0.66f);
            c.a = on ? 0.42f : 0.30f;
            var main = _smoke.main;
            main.startColor = c;
        }

        /// <summary>Cokgeni bir eksen sinirinda keser (dir 1: buyuk taraf kalir, -1: kucuk taraf).</summary>
        static void ClipPoly(List<Vector3> p, List<Vector3> n, List<Vector3> op, List<Vector3> on, int axis, float lim, float dir)
        {
            op.Clear(); on.Clear();
            for (int i = 0; i < p.Count; i++)
            {
                int j = (i + 1) % p.Count;
                float da = (p[i][axis] - lim) * dir, db = (p[j][axis] - lim) * dir;
                if (da >= 0f) { op.Add(p[i]); on.Add(n[i]); }
                if ((da >= 0f) != (db >= 0f)) { float t = da / (da - db); op.Add(Vector3.Lerp(p[i], p[j], t)); on.Add(Vector3.Lerp(n[i], n[j], t)); }
            }
        }

        /// <summary>Nesneyle birlikte silinen mesh (cikartma degistikce bellekte birikmez).</summary>
        sealed class OwnMesh : MonoBehaviour
        {
            public Mesh Mesh;
            void OnDestroy() { if (Mesh != null) Destroy(Mesh); }
        }

        public void SetMatColor(string matName, string hex)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Color c = Color.white;
            bool reset = string.IsNullOrEmpty(hex) || !ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c);
            if (reset) c = Color.white;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || mats[i].name != matName) continue;
                    if (reset) { _mpb.Clear(); r.SetPropertyBlock(_mpb, i); continue; }
                    if (matName == "paint") _mpb.Clear(); else r.GetPropertyBlock(_mpb, i);   // onceki boya yuzeyi kalmasin
                    _mpb.SetColor("_Color", c);
                    // acik renkler (beyaz, gumus, sari) yuksek metaliklikte kirli griye doner: metaliklik renge gore
                    if (matName == "paint")
                    {
                        float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                        _mpb.SetFloat("_Metallic", lum > 0.55f ? 0.15f : (lum > 0.3f ? 0.35f : 0.5f));
                    }
                    else if (matName == "drl") _mpb.SetColor("_EmissionColor", c * 2f);
                    r.SetPropertyBlock(_mpb, i);
                }
            }
        }

        /// <summary>Garajdaki lift: far ve stop isigini kapatir / geri acar.</summary>
        public void SetLamps(bool on, OwnedCar look)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || (mats[i].name != "drl" && mats[i].name != "tl")) continue;
                    _mpb.Clear();
                    if (!on) { _mpb.SetColor("_EmissionColor", Color.black); _mpb.SetColor("_Color", new Color(0.30f, 0.31f, 0.33f)); }   // sonuk cam
                    r.SetPropertyBlock(_mpb, i);
                }
            }
            if (on && look != null) SetMatColor("drl", look.LightHex);
        }

        // ---------- bitisten sonra serbest akis ve fren
        bool _coast;
        float _coastV, _coastA, _coastV0, _coastOm;

        public void BeginCoast(float speed)
        {
            _coast = true; _coastV = _coastV0 = speed; _coastA = 0f;
            _coastOm = Sim != null && Sim.SpeedMs > 1f ? Sim.WheelOmegaFree / Sim.SpeedMs : 3f;
        }

        public void EndCoast() { _coast = false; }

        public void Coast(float speed, float accel) { _coastV = speed; _coastA = accel; }

        // ---------- canli guncelleme
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float speed = 0f, accel = 0f, omFree, omDrive;
            bool shifting = false, nitro = false;
            float spin = 0f, rpmN = 0f;
            if (_coast && !Shown)
            {
                speed = _coastV; accel = _coastA;
                omFree = omDrive = _coastV * _coastOm;
                rpmN = 0.12f + 0.45f * Mathf.Clamp01(_coastV / Mathf.Max(10f, _coastV0));
                if (_voice != null) { _voice.Rpm = Mathf.Lerp(700f, 7200f, rpmN); _voice.Load = 0.08f; _voice.Boost = 0f; }
            }
            else if (Sim != null && !Shown)
            {
                speed = Sim.SpeedMs; accel = Sim.AccelMs2;
                omFree = Sim.WheelOmegaFree; omDrive = Sim.WheelOmegaDrive;
                shifting = Sim.Shifting; nitro = Sim.NitroActive; spin = Sim.Spin01; rpmN = Sim.RpmNormalized;
                if (Sim.ShiftEvents != _lastShift) { _lastShift = Sim.ShiftEvents; _flameT = 0.16f; }
                if (Sim.BackfireEvents != _lastBackfire)
                {
                    int d = Sim.BackfireEvents - _lastBackfire; _lastBackfire = Sim.BackfireEvents;
                    _flameT = Mathf.Max(_flameT, 0.22f);
                    if (_voice != null) _voice.Backfire(d);
                    Burst();
                }
                if (Sim.BlowOffEvents != _lastBlow) { _lastBlow = Sim.BlowOffEvents; if (_voice != null) _voice.BlowOff(); }
                if (_voice != null)
                {
                    _voice.Rpm = Sim.Rpm;
                    _voice.Load = Sim.Phase == RacePhase.Finished ? 0.15f : (shifting ? 0.1f : 1f);
                    _voice.Boost = Sim.Boost01;
                }
            }
            else
            {
                omFree = IdleWheelSpin; omDrive = IdleWheelSpin; accel = IdleAccel;
                if (Shown)
                {
                    _revT += dt;
                    float two = Mathf.Clamp01(1f - Mathf.Abs(_revT - 0.16f) / 0.16f) + 0.8f * Mathf.Clamp01(1f - Mathf.Abs(_revT - 0.52f) / 0.20f);   // iki kisa gaz
                    rpmN = 0.13f + 0.55f * two + Mathf.Clamp01(Mathf.Abs(IdleWheelSpin) / 60f) * 0.25f;
                    if (_voice != null) { _voice.Rpm = Mathf.Lerp(700f, 7200f, rpmN); _voice.Load = two > 0.05f ? 1f : 0.2f; _voice.Boost = 0f; }
                }
            }

            // tekerler: on/arka cekis tipine gore
            bool frontDriven = Drive == DriveType.FWD || Drive == DriveType.AWD;
            bool rearDriven = Drive == DriveType.RWD || Drive == DriveType.AWD;
            for (int i = 0; i < 4; i++)
            {
                if (_wheels[i] == null) continue;
                bool front = i < 2;
                float w = (front ? frontDriven : rearDriven) ? omDrive : omFree;
                // donus yolla birebir. Cok hizlida kare basina adim sinirlanir: jant geri donuyor gibi gorunmez, yerini bulaniklik alir
                float stepDeg = w * _spinK * dt * Mathf.Rad2Deg;
                _wheelAng[i] = Mathf.Repeat(_wheelAng[i] + Mathf.Clamp(stepDeg, -24f, 24f), 360f);
                if (_rimBlur[i] != null)
                {
                    float fade = Mathf.Clamp01((Mathf.Abs(w) - 18f) / 30f);
                    bool show = fade > 0.01f;
                    if (_rimBlur[i].enabled != show) _rimBlur[i].enabled = show;
                    if (show && Mathf.Abs(fade - _rimFade[i]) > 0.01f)
                    {
                        _rimFade[i] = fade;
                        if (_rimPb == null) _rimPb = new MaterialPropertyBlock();
                        _rimPb.SetColor("_Color", new Color(1f, 1f, 1f, 0.90f * fade));
                        _rimBlur[i].SetPropertyBlock(_rimPb);
                    }
                }
                var turn = _wheelBase[i] * Quaternion.Euler(_wheelAng[i], 0f, 0f);
                _wheels[i].localRotation = front && (Sim == null || Shown) && IdleSteer != 0f ? Quaternion.Euler(0f, IdleSteer, 0f) * turn : turn;
            }

            // govde: ivmeyle arka cokme / burun kalkmasi (yay-amortisor)
            // Yumusak yay + az sonum: kalkista arka coker, viteste govde one salinir, durunca bir kez geri yaylanir.
            float targetPitch = accel > 0f ? -Mathf.Min(accel, 13f) * 0.19f : Mathf.Min(-accel, 12f) * 0.14f;   // derece
            if (shifting) targetPitch *= 0.25f;
            float rpmRate = Mathf.Clamp((rpmN - _lastRpmN) / dt, -6f, 6f);
            _lastRpmN = rpmN;
            bool staging = Shown || (Sim != null && Sim.Phase == RacePhase.Staging);
            float twistTo = Mathf.Clamp(rpmRate * (staging ? 0.34f : 0.10f), -1.2f, 1.2f);          // gaza basinca motor torku govdeyi yana burar
            float heaveTo = -Mathf.Min(0.022f, Mathf.Abs(accel) * 0.0018f);
            float bump = Mathf.Clamp01(speed / 55f) * 0.007f * (Mathf.PerlinNoise(Time.time * 9f, 0.7f) - 0.5f) * 2f;   // yol dalgasi
            float left = Mathf.Min(dt, 0.05f);
            while (left > 0f)                                    // kucuk adim: dusuk FPS'te yay patlamaz
            {
                float h = Mathf.Min(left, 0.0084f); left -= h;
                _pitchVel += (46f * (targetPitch - _pitch) - 6.4f * _pitchVel) * h; _pitch += _pitchVel * h;
                _heaveVel += (95f * (heaveTo - _heave) - 9f * _heaveVel) * h; _heave += _heaveVel * h;
                _twistVel += (120f * (twistTo - _twist) - 10f * _twistVel) * h; _twist += _twistVel * h;
            }
            _pitch = Mathf.Clamp(_pitch, -2.9f, 1.9f);
            float vib = Sim != null && Sim.Phase != RacePhase.Finished ? (0.04f + 0.08f * rpmN) : 0.02f;
            _roll = Mathf.Sin(Time.time * 37f) * vib * 0.5f + Mathf.Sin(Time.time * 23f) * vib * 0.3f + _twist;
            if (_pivot != null)
            {
                _pivot.localRotation = Quaternion.Euler(_pitch, 0f, _roll);
                float tilt = Mathf.Abs(Mathf.Sin(_pitch * Mathf.Deg2Rad));
                float y = _rideY + Mathf.Clamp(_heave + bump, -0.03f, 0.02f) + 0.95f * tilt;   // donme merkezi: yuk binen dingil
                float low = _bodyMin + (y - 0.36f) - _bodyEnd * tilt;
                if (low < 0.012f) y += 0.012f - low;
                _pivot.localPosition = new Vector3(0f, y + IdleDroop, 0f);
            }

            // pilot kafasi: ivme gecikmesi, titresim ve hizla artan ruzgar salinimi
            if (_head != null)
            {
                _headT += dt;
                float wind = Mathf.Clamp01(speed / 60f);
                float nod = Mathf.Clamp(-_pitchVel * 0.9f + accel * 0.35f, -9f, 9f);
                float sway = Mathf.Sin(_headT * 5.3f) * (0.6f + 2.2f * wind) + Mathf.Sin(_headT * 13.1f) * 0.8f * wind;
                float buzz = Mathf.Sin(_headT * 41f) * vib * 6f;
                _head.localRotation = _headBase * Quaternion.Euler(nod + buzz * 0.4f, sway * 0.6f, sway);
            }

            // egzoz alevi (kisa, turuncu) ve nitro (uzun, mavi)
            _flameT -= dt;
            bool warm = _warm > 0;
            if (warm) _warm--;
            bool showFlame = _flameT > 0f || warm;
            float burst = 1f + 0.9f * Mathf.Clamp01((_flameT - 0.13f) / 0.09f);   // ilk karelerde parlar, hizla kuculur
            float flick = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 30f, 0.3f);
            for (int i = 0; i < _flames.Count; i++)
            {
                _flames[i].enabled = showFlame;
                if (_flameT > 0f) _flames[i].transform.localScale = new Vector3(0.12f * flick * burst, 0.12f * flick * burst, 0.45f * flick * (0.6f + _flameT * 2.5f));
                else if (warm) _flames[i].transform.localScale = Vector3.one * 0.002f;
            }
            _nitroLerp = Mathf.MoveTowards(_nitroLerp, nitro ? 1f : 0f, dt * 6f);
            for (int i = 0; i < _nitroFlames.Count; i++)
            {
                bool on = _nitroLerp > 0.02f;
                _nitroFlames[i].enabled = on || warm;
                if (!on && warm) _nitroFlames[i].transform.localScale = Vector3.one * 0.002f;
                if (on)
                {
                    float f2 = 0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 25f, i);
                    _nitroFlames[i].transform.localScale = new Vector3(0.12f * f2, 0.12f * f2, 0.85f * _nitroLerp * f2);
                }
            }

            if (warm && _smoke != null)
            {
                var wp0 = new ParticleSystem.EmitParams();
                wp0.position = transform.position + Vector3.up * 0.3f; wp0.startSize = 0.002f; wp0.startLifetime = 0.05f;
                _smoke.Emit(wp0, 1);
                if (_sparks != null) _sparks.Emit(wp0, 1);
            }

            // guclu kalkista ilk metrelerde lastik kavrarken kisa duman ve ciglik (yalniz gorsel; sureyi degistirmez)
            if (Sim != null && Sim.Phase == RacePhase.Racing && speed > 0.2f && speed < 11f && !Sim.Braking)
                spin = Mathf.Max(spin, 0.6f * Mathf.Clamp01((accel - 5f) / 7f) * (1f - speed / 11f));
            Slide(spin, speed, dt);
            // lastik dumani: patinaj
            if (_smoke != null)
            {
                float rate = spin > 0.12f && speed < 35f ? 70f * spin : 0f;
                _smokeAcc = rate > 0f ? Mathf.Min(_smokeAcc + rate * dt, 6f) : 0f;
                while (_smokeAcc >= 1f)                          // duman kayan tekerin dibinden cikar, geriye ve yana acilir
                {
                    _smokeAcc -= 1f;
                    _smokeSide ^= 1;
                    int wi = (Drive == DriveType.FWD ? 0 : 2) + _smokeSide;
                    if (_wheels[wi] == null) break;
                    Vector3 wp = _wheels[wi].position; wp.y = transform.position.y + 0.12f;
                    float sx = _smokeSide == 0 ? -1f : 1f;
                    var ep = new ParticleSystem.EmitParams();
                    ep.position = wp - transform.forward * 0.28f;
                    ep.velocity = transform.forward * (speed * 0.35f - UnityEngine.Random.Range(1.2f, 3f)) + transform.right * sx * UnityEngine.Random.Range(-0.2f, 0.9f) + Vector3.up * UnityEngine.Random.Range(0.25f, 0.9f);
                    _smoke.Emit(ep, 1);
                }
            }
            // islak yolda arka tekerler su kaldirir: hizla artan, geride asili kalan ince serpinti
            if (_smoke != null && Sim != null && !Shown && WorldManager.I != null && WorldManager.I.Current != null)
            {
                float wet = Weather.Wet(WorldManager.I.Current, Weather.Now);
                float amount = Mathf.Clamp01((wet - 0.35f) / 0.4f) * Mathf.Clamp01((speed - 9f) / 30f) * (FrameGuard.Level >= 2 ? 0.5f : 1f);
                _sprayAcc = amount > 0.01f ? Mathf.Min(_sprayAcc + 46f * amount * dt, 4f) : 0f;
                while (_sprayAcc >= 1f)
                {
                    _sprayAcc -= 1f;
                    _sprayWheel ^= 1;
                    var wt = _wheels[2 + _sprayWheel];
                    if (wt == null) break;
                    Vector3 wp = wt.position; wp.y = transform.position.y + 0.10f;
                    float side = _sprayWheel == 0 ? -1f : 1f;
                    var ep = new ParticleSystem.EmitParams();
                    ep.position = wp - transform.forward * 0.34f;
                    ep.velocity = transform.forward * (speed * UnityEngine.Random.Range(0.35f, 0.6f)) + transform.right * side * UnityEngine.Random.Range(0.1f, 1.1f) + Vector3.up * UnityEngine.Random.Range(0.7f, 2.1f);
                    ep.startSize = UnityEngine.Random.Range(0.25f, 0.6f);
                    ep.startLifetime = UnityEngine.Random.Range(0.28f, 0.6f);
                    ep.startColor = new Color(0.72f, 0.78f, 0.88f, 0.17f * amount);
                    _smoke.Emit(ep, 1);
                }
            }
            // lastik cigligi: patinaj miktari ses katmanina (kayit varsa)
            if (_voice != null) _voice.TireSlip = spin > 0.12f && speed < 35f ? Mathf.Clamp01(spin) : 0f;
        }
    }
}
