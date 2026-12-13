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
                        if (tx != null && seen.Add(tx)) UnityEngine.Object.Destroy(tx);
                        var ex = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
                        if (ex != null && seen.Add(ex)) UnityEngine.Object.Destroy(ex);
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

        Transform _pivot, _head;
        readonly Transform[] _wheels = new Transform[4];   // FL FR RL RR
        readonly Quaternion[] _wheelBase = new Quaternion[4];
        readonly float[] _wheelAng = new float[4];
        readonly List<Transform> _tips = new List<Transform>();
        Quaternion _headBase;
        float _pitch, _pitchVel, _roll, _headT, _flameT, _nitroLerp;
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

        void OnDestroy() { CarLibrary.Release(CarId, Lod); }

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

            _head = WorldManager.FindDeep(t, "Driver_Head");
            if (_head != null) _headBase = _head.localRotation;
            FindTips(t);

            // temas golgesi
            var sh = new GameObject("ContactShadow");
            sh.transform.SetParent(t, false);
            sh.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sh.transform.localScale = new Vector3(2.35f, 5.3f, 1f);
            sh.AddComponent<MeshFilter>().sharedMesh = WorldManager.SharedQuad;
            var smr = sh.AddComponent<MeshRenderer>();
            var sm = new Material(LRMaterials.ShadowS);
            sm.SetTexture("_MainTex", LRMaterials.Soft);
            sm.SetFloat("_Strength", 0.82f);
            smr.sharedMaterial = sm;
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.receiveShadows = false;

            CarBranding.Apply(t, _pivot, CarId);
            BuildFlames();
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
                if (r.gameObject != sh) r.shadowCastingMode = Lod ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        void FindTips(Transform t)
        {
            if (t.name == "FX_ExhaustTip") _tips.Add(t);
            for (int i = 0; i < t.childCount; i++) FindTips(t.GetChild(i));
        }

        static Mesh _flameMesh;
        static Material _flameMat, _nitroMat;

        /// <summary>Capraz iki duzlemden olusan alev konisi (arkaya dogru, -Z).</summary>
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
                _flameMat = LRMaterials.Additive(FlameTex(), new Color(1f, 0.55f, 0.18f, 1.6f));
                _nitroMat = LRMaterials.Additive(FlameTex(), new Color(0.35f, 0.65f, 1f, 2.2f));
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
                main.startColor = new Color(0.75f, 0.76f, 0.8f, 0.22f);
                var sz = _smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 2.4f));
                var col = _smoke.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.0f, 0), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var sh = _smoke.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.8f, 0.1f, 0.4f);
                var em = _smoke.emission; em.rateOverTime = 0f;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.material = LRMaterials.Additive(LRMaterials.Radial, new Color(0.5f, 0.5f, 0.55f, 0.35f));
                r.shadowCastingMode = ShadowCastingMode.Off;
                _smoke.Play();
            }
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

        // ---------- gorunum
        public void ApplyLook(OwnedCar look)
        {
            if (look == null) return;
            SetMatColor("paint", look.PaintHex);
            SetMatColor("rim", look.RimHex);
            SetMatColor("caliper", look.CaliperHex);
            SetMatColor("carbon", look.AeroHex);
            SetRideHeight(look.RideLevel);
            SetSticker(look.Sticker);
        }

        public const int RideLevels = 4, StickerCount = 5;

        /// <summary>Surus yuksekligi: govde tekerleklere gore 1,5 cm adimlarla alcalir (tekerlek yerinde kalir).</summary>
        public void SetRideHeight(int level)
        {
            if (_pivot == null) return;
            level = Mathf.Clamp(level, 0, RideLevels - 1);
            _pivot.localPosition = new Vector3(0f, 0.36f - level * 0.015f, 0f);
        }

        /// <summary>Yan cikartma: govdenin iki yanina (kapi hizasi) LR cikartma dokusu. 0 = yok.</summary>
        public void SetSticker(int id)
        {
            foreach (var old in GetComponentsInChildren<Transform>(true))
                if (old != null && old.name.StartsWith("Sticker_")) Destroy(old.gameObject);
            if (id <= 0 || id > StickerCount || _pivot == null) return;
            // govde boyasi olan meshlerin arac koku uzayindaki sinirlari
            var inv = transform.worldToLocalMatrix;
            bool any = false; Bounds b = new Bounds();
            foreach (var r in _pivot.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool paint = false;
                foreach (var m in r.sharedMaterials) if (m != null && m.name == "paint") paint = true;
                if (!paint) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds; var mtx = inv * r.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    var w = mtx.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
            }
            if (!any) return;
            var mat = CarBranding.StickerMat(id);
            if (mat == null) return;
            float len = b.size.z, hgt = b.size.y;
            float w2 = len * 0.52f, h2 = w2 * 0.25f;   // doku 4:1
            float y = b.min.y + hgt * 0.40f;
            // cikartmanin kaplayacagi kapi bolgesindeki gercek yan yuzey (camur lugu siskinligi degil): bant icindeki en dis noktalar
            float zc = b.center.z - len * 0.02f;
            float sideR = float.MinValue, sideL = float.MaxValue;
            foreach (var r in _pivot.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool paint = false;
                foreach (var m in r.sharedMaterials) if (m != null && m.name == "paint") paint = true;
                if (!paint) continue;
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                var mtx = inv * r.transform.localToWorldMatrix;
                var vs = mf.sharedMesh.vertices;
                for (int k = 0; k < vs.Length; k++)
                {
                    var q = mtx.MultiplyPoint3x4(vs[k]);
                    if (Mathf.Abs(q.y - y) > h2 * 0.5f || Mathf.Abs(q.z - zc) > w2 * 0.5f) continue;
                    if (q.x > sideR) sideR = q.x;
                    if (q.x < sideL) sideL = q.x;
                }
            }
            if (sideR == float.MinValue) { sideR = b.max.x; sideL = b.min.x; }
            for (int s = -1; s <= 1; s += 2)
            {
                var go = new GameObject(s < 0 ? "Sticker_L" : "Sticker_R");
                go.transform.SetParent(transform, false);
                // kapi yuzeyinin 4 mm disinda: govdeye gomulmez, havada da durmaz
                go.transform.localPosition = new Vector3(s > 0 ? sideR + 0.004f : sideL - 0.004f, y, zc);
                go.transform.localRotation = Quaternion.Euler(0f, s > 0 ? -90f : 90f, 0f);
                go.transform.localScale = new Vector3(w2, h2, 1f);
                go.transform.SetParent(_pivot, true);
                go.AddComponent<MeshFilter>().sharedMesh = CarBranding.SharedQuad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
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
                    r.GetPropertyBlock(_mpb, i);
                    _mpb.SetColor("_Color", c);
                    // acik renkler (beyaz, gumus, sari) yuksek metaliklikte kirli griye doner: metaliklik renge gore
                    if (matName == "paint")
                    {
                        float lum = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                        _mpb.SetFloat("_Metallic", lum > 0.55f ? 0.15f : (lum > 0.3f ? 0.35f : 0.5f));
                    }
                    r.SetPropertyBlock(_mpb, i);
                }
            }
        }

        // ---------- canli guncelleme
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float speed = 0f, accel = 0f, omFree, omDrive;
            bool shifting = false, nitro = false;
            float spin = 0f, rpmN = 0f;
            if (Sim != null)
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
                omFree = IdleWheelSpin; omDrive = IdleWheelSpin;
            }

            // tekerler: on/arka cekis tipine gore
            bool frontDriven = Drive == DriveType.FWD || Drive == DriveType.AWD;
            bool rearDriven = Drive == DriveType.RWD || Drive == DriveType.AWD;
            for (int i = 0; i < 4; i++)
            {
                if (_wheels[i] == null) continue;
                bool front = i < 2;
                float w = (front ? frontDriven : rearDriven) ? omDrive : omFree;
                _wheelAng[i] = Mathf.Repeat(_wheelAng[i] + w * dt * Mathf.Rad2Deg, 360f);
                _wheels[i].localRotation = _wheelBase[i] * Quaternion.Euler(_wheelAng[i], 0f, 0f);
            }

            // govde: ivmeyle arka cokme / burun kalkmasi (yay-amortisor)
            float targetPitch = -Mathf.Clamp(accel, -12f, 14f) * 0.22f;   // derece
            if (shifting) targetPitch *= 0.3f;
            float k = 70f, c = 11f;
            _pitchVel += (k * (targetPitch - _pitch) - c * _pitchVel) * dt;
            _pitch += _pitchVel * dt;
            float vib = Sim != null && Sim.Phase != RacePhase.Finished ? (0.04f + 0.08f * rpmN) : 0.02f;
            _roll = Mathf.Sin(Time.time * 37f) * vib * 0.5f + Mathf.Sin(Time.time * 23f) * vib * 0.3f;
            if (_pivot != null) _pivot.localRotation = Quaternion.Euler(_pitch, 0f, _roll);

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
            bool showFlame = _flameT > 0f;
            float flick = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 30f, 0.3f);
            for (int i = 0; i < _flames.Count; i++)
            {
                _flames[i].enabled = showFlame;
                if (showFlame) _flames[i].transform.localScale = new Vector3(0.12f * flick, 0.12f * flick, 0.45f * flick * (0.6f + _flameT * 2.5f));
            }
            _nitroLerp = Mathf.MoveTowards(_nitroLerp, nitro ? 1f : 0f, dt * 6f);
            for (int i = 0; i < _nitroFlames.Count; i++)
            {
                bool on = _nitroLerp > 0.02f;
                _nitroFlames[i].enabled = on;
                if (on)
                {
                    float f2 = 0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 25f, i);
                    _nitroFlames[i].transform.localScale = new Vector3(0.16f * f2, 0.16f * f2, 1.4f * _nitroLerp * f2);
                }
            }

            // lastik dumani: patinaj
            if (_smoke != null)
            {
                var em = _smoke.emission;
                float rate = spin > 0.12f && speed < 35f ? 90f * spin : 0f;
                em.rateOverTime = rate;
            }
            // lastik cigligi: patinaj miktari ses katmanina (kayit varsa)
            if (_voice != null) _voice.TireSlip = spin > 0.12f && speed < 35f ? Mathf.Clamp01(spin) : 0f;
        }
    }
}
