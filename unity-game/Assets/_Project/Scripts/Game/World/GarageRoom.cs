// LR / Istanbul Sokak Yarislari - Ana menu garaji: tugla han, doner tabla, LR neon tabelasi, makas lift.
// Isik onceden pisirildi (Resources/Garage/isik_genel + isik_lr); tabela yanip sonunce ikinci katman da onunla degisir.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LR.Game
{
    public sealed class GarageRoom : MonoBehaviour
    {
        public static GarageRoom I { get; private set; }
        static bool _visible, _loading;

        public static bool Visible { get { return _visible && I != null; } }

        static readonly Vector3 LiftPos = new Vector3(-2.12f, 0f, -4.45f);
        const float LiftYaw = -43f;
        // makas liftin olculeri (modelle ayni): platform ustu, alt mil, kol yarisi, on uc
        const float LiftTop = 0.92f, LiftLow = 0.30f, ArmY = 0.13f, PlatePad = 0.17f, ArmZ = 0.01f, ArmHalfZ = 1.4328f, ArmHalfY = 0.31f;
        const float PlateEnd = 2.0f, RampLen = 1.2f, AxleRear = -1.36f, AxleFront = 1.42f, Droop = 0.045f;
        const float LowerTime = 1.15f, DriveAt = 1.6f, DriveAcc = 3.0f, DriveDist = 6.9f, RaiseTime = 2.4f;
        const float BackAt = 0.5f, BackTime = 2.145f;       // geri geri yanasma: 6.9 m = DriveAcc * BackTime^2 / 2
        const float WheelR = 0.355f;
        const float RingSpeed = 0.4f;    // isik halkasinin tur hizi

        /// <summary>LR neonunun anlik parlakligi (0..1).</summary>
        public float Neon { get; private set; }

        Transform _table;
        Material _sign, _ring;
        Light _neonLight;
        bool _neonOn = true;

        // lift
        enum LiftState { Empty, Arriving, Raising, Parked, Leaving, Out }
        LiftState _state = LiftState.Empty;
        Transform _lift, _plate, _flap, _chockF, _chockR, _ramp, _armA, _armB, _cylA, _cylB;
        CarRig _liftCar;
        LR.Economy.OwnedCar _liftLook;
        float _liftT, _carF = AxleFront, _carR = AxleRear;
        bool _liftBusy, _liftUsed;

        /// <summary>Liftteki arac (cikis yolundaysa da o); yoksa null.</summary>
        public string LiftCarId { get { return _liftCar != null ? _liftCar.CarId : null; } }
        public bool LiftParked { get { return _state == LiftState.Parked && _liftCar != null; } }
        public bool LiftLeaving { get { return _state == LiftState.Leaving; } }
        /// <summary>Etiketin asildigi nokta: arac tavaninin ustu.</summary>
        public Vector3 LiftTagPoint { get { return _lift != null ? _lift.TransformPoint(new Vector3(0f, LiftTop + 1.42f, 0f)) : transform.position; } }
        public Vector3 LiftCarPoint { get { return _lift != null ? _lift.TransformPoint(new Vector3(0f, LiftTop + 0.62f, 0f)) : transform.position; } }
        readonly List<Object> _owned = new List<Object>();

        /// <summary>Garaj modelini bir kez yukler.</summary>
        public static IEnumerator Ensure()
        {
            while (_loading) yield return null;
            if (I != null) yield break;
            _loading = true;
            var data = Resources.Load<TextAsset>("Garage/Garaj");
            GameObject model = null;
            if (data != null)
            {
                yield return GlbLoader.Load(data.bytes, new GlbOptions { World = true, ChunkSize = 40f }, g => model = g, null);
                Resources.UnloadAsset(data);
            }
            if (model == null) { Debug.LogError("[Garaj] model yuklenemedi"); _loading = false; yield break; }
            var go = new GameObject("GarageRoom");
            go.transform.SetParent(Stage.I.transform, false);
            go.transform.position = Stage.GaragePos;
            model.transform.SetParent(go.transform, false);
            var room = go.AddComponent<GarageRoom>();
            room.Setup(model.transform);
            I = room;
            go.SetActive(_visible);
            _loading = false;
        }

        public static void Show(bool on)
        {
            _visible = on;
            if (I != null) I.gameObject.SetActive(on);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            foreach (var o in _owned) if (o != null) Destroy(o);
            _owned.Clear();
        }

        // ---------- kurulum
        static Texture2D Tex(string name) { return Resources.Load<Texture2D>("Garage/" + name); }

        Material Baked(Shader sh, Texture2D a, Texture2D b, float kind, Texture2D tex, float tile, Color c)
        {
            var m = new Material(sh);
            m.SetTexture("_LightA", a);
            m.SetTexture("_LightB", b);
            if (tex != null) m.SetTexture("_MainTex", tex);
            m.SetFloat("_Kind", kind);
            m.SetFloat("_Tile", tile);
            m.SetColor("_Color", c.gamma);   // degerler dogrusal
            _owned.Add(m);
            return m;
        }

        Material Glow(Texture2D tex, Color c)
        {
            var m = new Material(LRMaterials.UnlitS);
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", c);
            _owned.Add(m);
            return m;
        }

        void Setup(Transform model)
        {
            Shader.SetGlobalVector("_LRGarajKok", transform.position);
            Shader.SetGlobalFloat("_LRGaraj", 1f);
            var sh = LRMaterials.Find("LR/Garage");
            Texture2D a = Tex("isik_genel"), b = Tex("isik_lr");
            var mats = new Dictionary<string, Material>();
            mats["oda_parca"] = Baked(sh, a, b, 0f, null, 0f, Color.white);
            mats["oda_duvar"] = Baked(sh, a, b, 1f, Tex("tugla"), 1f / 3f, Color.white);
            mats["oda_tavan"] = Baked(sh, a, b, 1f, null, 0f, new Color(0.035f, 0.036f, 0.040f));
            mats["oda_zemin"] = Baked(sh, a, b, 2f, Tex("beton"), 0.25f, Color.white);
            mats["oda_tabla"] = Baked(sh, a, b, 3f, null, 0f, new Color(0.030f, 0.031f, 0.035f));
            mats["manzara"] = Glow(Tex("manzara"), new Color(0.80f, 0.80f, 0.86f));
            mats["ekran"] = Glow(Tex("ekran"), new Color(2.2f, 2.2f, 2.2f));
            _sign = Glow(Tex("tabela"), new Color(2.2f, 2.2f, 2.2f));   // neon tup dokusu dogrusal deger / 2.2 tasir; fazlasi turuncuyu sariya kaydirir
            mats["tabela"] = _sign;
            _ring = Glow(RingTexture(), new Color(2.6f, 2.6f, 2.6f));
            mats["halka"] = _ring;

            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var sm = r.sharedMaterials;
                for (int i = 0; i < sm.Length; i++)
                {
                    Material m;
                    if (sm[i] != null && mats.TryGetValue(sm[i].name, out m)) sm[i] = m;
                }
                r.sharedMaterials = sm;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            _table = WorldManager.FindDeep(model, "Doner");

            _lift = new GameObject("Lift").transform;
            _lift.SetParent(transform, false);
            _lift.localPosition = LiftPos;
            _lift.localRotation = Quaternion.Euler(0f, LiftYaw, 0f);
            LiftPart(model, "LiftAlt");
            _plate = LiftPart(model, "LiftUst"); _flap = LiftPart(model, "LiftKapak"); _ramp = LiftPart(model, "LiftRampa");
            _chockF = LiftPart(model, "LiftTakozOn"); _chockR = LiftPart(model, "LiftTakozArka");
            _armA = LiftPart(model, "LiftKolA"); _armB = LiftPart(model, "LiftKolB");
            _cylA = LiftPart(model, "LiftSilA"); _cylB = LiftPart(model, "LiftSilB");
            PoseLift(LiftLow, 0f);

            // arabalarin aldigi gercek isiklar (oda pismis dokudan aydinlanir, bunlari gormez)
            _neonLight = AddLight("NeonLR", new Vector3(6.5f, 2.45f, -1f), new Color(1f, 0.42f, 0.12f), 2.4f, 10f, true);
            AddLight("Tavan", new Vector3(0f, 3.2f, 0f), new Color(0.90f, 0.95f, 1f), 1.5f, 8f, true);
            AddLight("On", new Vector3(-4.6f, 2.9f, 4.6f), new Color(0.94f, 0.96f, 1f), 1.5f, 9f, false);
            AddLight("Aplik", new Vector3(3.05f, 2.6f, -6.1f), new Color(1f, 0.55f, 0.24f), 1.4f, 7f, false);
        }

        Light AddLight(string n, Vector3 p, Color c, float power, float range, bool pixel)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c; l.intensity = power; l.range = range;
            l.shadows = LightShadows.None;
            l.renderMode = pixel ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            return l;
        }

        /// <summary>Zemin halkasinin akan isigi: turuncu taban, beyaz bas, sonen kuyruk.</summary>
        Texture2D RingTexture()
        {
            const int W = 128;
            var t = new Texture2D(W, 1, TextureFormat.RGBA32, false, true);
            for (int i = 0; i < W; i++)
            {
                float d = (i + 0.5f) / W;
                float tail = (1f - d) / 0.20f, head = d / 0.03f;
                float w = Mathf.Exp(-tail * tail) + Mathf.Exp(-head * head);
                float k = 1f - Mathf.Min(w, 1f);
                t.SetPixel(i, 0, new Color((0.62f * k + 2.6f * w) / 2.6f, (0.17f * k + 2.5f * w) / 2.6f, (0.02f * k + 2.4f * w) / 2.6f, 1f));
            }
            t.wrapMode = TextureWrapMode.Repeat;
            t.Apply(false, true);
            _owned.Add(t);
            return t;
        }

        // ---------- makas lift ve uzerindeki ikinci araba
        Transform LiftPart(Transform model, string n)
        {
            var t = WorldManager.FindDeep(model, n);
            if (t != null) { t.SetParent(_lift, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; }
            return t;
        }

        static void Put(Transform t, float y, float z, float pitch)
        {
            if (t == null) return;
            t.localPosition = new Vector3(0f, y, z);
            t.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * u * (u * (6f * u - 15f) + 10f); }

        /// <summary>Lifti verilen platform yuksekligine getirir. Kol boyu sabittir: acilari yukseklikten cikar.
        /// open 0..1: takozlar iner, on kapak yatar, rampa uzanir.</summary>
        void PoseLift(float top, float open)
        {
            float half = (top - PlatePad - ArmY) * 0.5f, mid = ArmY + half;
            float arm = Mathf.Sqrt(ArmHalfZ * ArmHalfZ + ArmHalfY * ArmHalfY);
            float turn = Mathf.Asin(ArmHalfY / arm) - Mathf.Asin(Mathf.Clamp(half / arm, 0f, 1f));   // inince pozitif
            float deg = turn * Mathf.Rad2Deg;
            Put(_plate, top, 0f, 0f);
            Put(_armA, mid, ArmZ, deg);
            Put(_armB, mid, ArmZ, -deg);

            // hidrolik: govde sasiye, mil A koluna bagli; ikisi de ayni dogrultuda durur
            const float py = 0.15f, pz = -1.0646f, ry = 0.16f, rz = 0.42984f;
            float c = Mathf.Cos(turn), sn = Mathf.Sin(turn);
            float hy = mid + ry * c - rz * sn, hz = ArmZ + ry * sn + rz * c;
            float rest = Mathf.Atan2(0.45f, 1.50444f), now = Mathf.Atan2(hy - py, hz - pz);
            Put(_cylA, py, pz, (rest - now) * Mathf.Rad2Deg);
            Put(_cylB, hy, hz, (rest - now) * Mathf.Rad2Deg);

            float drop = Ease(open / 0.45f);
            Put(_chockF, top - 0.14f * drop, _carF, 0f);
            Put(_chockR, top - 0.14f * drop, _carR, 0f);
            Put(_flap, top, PlateEnd - 0.055f, 90f * drop);
            float slide = Ease(open / 0.65f), tilt = Ease((open - 0.6f) / 0.4f);
            Put(_ramp, top - 0.085f + 0.07f * tilt, PlateEnd - 1.22f * (1f - slide), tilt * Mathf.Asin((LiftLow - 0.033f) / RampLen) * Mathf.Rad2Deg);
            if (_ramp != null) _ramp.gameObject.SetActive(open > 0.001f);
        }

        /// <summary>Lifte konacak arac: oyuncunun secili olmayan son araci, yoksa satin alinabilecek en ucuz arac. Hicbiri yoksa null.</summary>
        public static string PickLiftCar(LR.Economy.PlayerProfile p, string viewed)
        {
            if (p == null) return null;
            if (LiftOk(p, p.LastCarId, viewed)) return p.LastCarId;
            if (p.History != null)                            // eski kayit: gecmisteki en yeni yaris
                foreach (var h in p.History) if (h != null && LiftOk(p, h.CarId, viewed)) return h.CarId;
            for (int i = p.Cars.Count - 1; i >= 0; i--) if (LiftOk(p, p.Cars[i].Id, viewed)) return p.Cars[i].Id;
            LR.Economy.CarInfo best = null;
            foreach (var c in LR.Economy.VehicleCatalog.All)
            {
                if (c.PriceCurrency == LR.Economy.Currency.Event || c.Id == viewed || p.Find(c.Id) != null) continue;
                if (best == null || Cost(c) < Cost(best)) best = c;
            }
            return best != null ? best.Id : null;
        }

        static bool LiftOk(LR.Economy.PlayerProfile p, string id, string viewed)
        {
            return !string.IsNullOrEmpty(id) && id != p.SelectedCarId && id != viewed && p.Find(id) != null;
        }

        // altinla satilan araclar yalniz jetonla satilan kalmayinca hedef olur
        static long Cost(LR.Economy.CarInfo c) { return c.PriceCurrency == LR.Economy.Currency.Gold ? 1000000000L + c.Price : c.Price; }

        /// <summary>Garaj ekranina her giriste cagrilir: lift dogru aracla doldurulur.</summary>
        public void RefreshLift()
        {
            if (_liftBusy) return;
            _liftBusy = true;
            Stage.I.StartCoroutine(LiftCo());
        }

        IEnumerator LiftCo()
        {
            // once vitrindeki arac yerlessin: ayni arac iki yerde gorunmesin
            yield return null;
            while (Stage.I.GarageBusy || _state == LiftState.Leaving) yield return null;
            string id = PickLiftCar(SaveSystem.P, Stage.I.GarageWantId);
            if (id != null && LiftCarId == id && _state != LiftState.Out)
            {
                _liftLook = SaveSystem.P.Find(id);
                if (_liftLook != null) { _liftCar.ApplyLook(_liftLook); Dress(_state == LiftState.Arriving); }   // ApplyLook neonu yeniden yakar
                _liftBusy = false;
                yield break;
            }
            if (_liftCar != null) { Destroy(_liftCar.gameObject); _liftCar = null; _state = LiftState.Empty; }
            if (id == null) { PoseLift(LiftLow, 0f); _liftBusy = false; yield break; }
            var look = SaveSystem.P.Find(id);
            CarRig rig = null;
            yield return CarRig.Spawn(id, look, GameSettings.QualityLevel < 2, r => rig = r);
            if (this == null) { if (rig != null) Destroy(rig.gameObject); yield break; }
            _liftBusy = false;
            if (rig == null) yield break;
            // yuklenirken vitrine ayni arac istendiyse lifte konmaz
            if (id == Stage.I.GarageWantId || id == Stage.I.GarageCarId || id == SaveSystem.P.SelectedCarId) { Destroy(rig.gameObject); yield break; }
            _liftCar = rig; _liftLook = look;
            rig.transform.SetParent(_lift, false);
            Transform wf = WorldManager.FindDeep(rig.transform, "Wheel_FL"), wr = WorldManager.FindDeep(rig.transform, "Wheel_RL");
            _carF = wf != null ? rig.transform.InverseTransformPoint(wf.position).z : AxleFront;
            _carR = wr != null ? rig.transform.InverseTransformPoint(wr.position).z : AxleRear;
            Dress(false);
            // ilk giriste zaten yukarida; sonrakilerde kadraj disindan geri geri gelip lifte cikar
            _state = _liftUsed ? LiftState.Arriving : LiftState.Raising;
            _liftT = _liftUsed ? 0f : RaiseTime;
            if (_liftUsed) Dress(true);
            _liftUsed = true;
            UpdateLift(0f);
            if (WorldManager.I != null) WorldManager.I.GarageProbe();
        }

        /// <summary>Liftteyken surucu yok, isiklar ve yer golgesi kapali; yola cikarken hepsi geri gelir.</summary>
        void Dress(bool road)
        {
            foreach (var t in _liftCar.GetComponentsInChildren<Transform>(true))
                if (t.name == "ContactShadow" || t.name == "StreetDriver" || t.name == "Driver_Head" || t.name == "Neon")
                    t.gameObject.SetActive(road && (t.name != "Neon" || (_liftLook != null && !string.IsNullOrEmpty(_liftLook.NeonHex))));
            _liftCar.SetLamps(road, _liftLook);
            if (road) return;
            _liftCar.IdleWheelSpin = 0f; _liftCar.IdleAccel = 0f; _liftCar.IdleSteer = 0f;
        }

        /// <summary>Vitrine liftteki arac istendi: lift iner, arac burnu onde kadrajdan cikar.</summary>
        public void StartLeave()
        {
            if (_liftCar == null || _state == LiftState.Leaving || _state == LiftState.Out) return;
            float top = LiftTop, start = 0f;
            if (_state == LiftState.Raising) top = Mathf.Lerp(LiftLow, LiftTop, Ease(_liftT / RaiseTime));
            else if (_state == LiftState.Arriving)
            {
                top = LiftLow;                                  // henuz yolda: oldugu yerden geri doner
                start = DriveAt + Mathf.Max(0f, BackTime - Mathf.Max(0f, _liftT - BackAt));
            }
            _leaveTop = top;
            _state = LiftState.Leaving; _liftT = start;
            Dress(true);
            if (_liftCar.Lod) Stage.I.StartCoroutine(CarLibrary.Ensure(_liftCar.CarId, false));   // vitrin modeli bu sirada hazirlanir
        }
        float _leaveTop = LiftTop;

        /// <summary>Kadrajdan cikan araci vitrine verir. Dusuk ayrintili kopya verilmez, silinir (null doner).</summary>
        public CarRig TakeLiftCar()
        {
            var rig = _liftCar;
            _liftCar = null; _state = LiftState.Empty;
            PoseLift(LiftLow, 0f);
            if (rig == null) return null;
            if (rig.Lod) { Destroy(rig.gameObject); return null; }
            Dressed(rig);
            return rig;
        }

        void Dressed(CarRig rig)
        {
            _liftCar = rig; Dress(true); _liftCar = null;
            rig.IdleDroop = 0f; rig.IdleWheelSpin = 0f; rig.IdleAccel = 0f; rig.IdleSteer = 0f;
        }

        void OnDisable()
        {
            if (_state == LiftState.Leaving) EndLeave();      // ekran degisti: yarim kalan cikis tamamlanmis sayilir
        }

        void EndLeave()
        {
            _state = LiftState.Out; _liftT = 0f;
            if (_liftCar != null) _liftCar.gameObject.SetActive(false);
        }

        // yolun yuksekligi: platform, rampa, zemin
        static float Road(float z) { return LiftLow * (1f - Mathf.Clamp01((z - PlateEnd) / 1.17f)); }

        // arac platform, rampa ve zemin boyunca: x platformdaki yerinden one dogru mesafe
        void OnRoad(float x, float top)
        {
            float yf = Road(x + _carF), yr = Road(x + _carR);
            float slope = (yf - yr) / Mathf.Max(1f, _carF - _carR);
            _liftCar.transform.localPosition = new Vector3(0f, yr - _carR * slope + (top - LiftLow), x);
            _liftCar.transform.localRotation = Quaternion.Euler(-Mathf.Atan(slope) * Mathf.Rad2Deg, 0f, 0f);
        }

        void UpdateLift(float dt)
        {
            _liftT += dt;
            switch (_state)
            {
                case LiftState.Raising:
                case LiftState.Parked:
                {
                    float u = _state == LiftState.Parked ? 1f : _liftT / RaiseTime;
                    if (u >= 1f && _state == LiftState.Parked && dt > 0f) return;   // duruyor: is yok
                    float top = Mathf.Lerp(LiftLow, LiftTop, Ease(u));
                    PoseLift(top, 0f);
                    _liftCar.transform.localPosition = new Vector3(0f, top, 0f);
                    _liftCar.transform.localRotation = Quaternion.identity;
                    _liftCar.IdleDroop = Droop * Ease(u * 2f);
                    if (u >= 1f) _state = LiftState.Parked;
                    break;
                }
                case LiftState.Arriving:
                {
                    // cikisin tersi: rampa uzanir, arac geri geri yanasip platformda durur, rampa toplanir
                    float d = Mathf.Max(0f, BackTime - Mathf.Max(0f, _liftT - BackAt));
                    float stop = BackAt + BackTime;
                    PoseLift(LiftLow, _liftT < stop ? Mathf.Clamp01(_liftT / 0.6f) : 1f - Mathf.Clamp01((_liftT - stop - 0.2f) / 0.6f));
                    _liftCar.IdleDroop = 0f;
                    OnRoad(0.5f * DriveAcc * d * d, LiftLow);
                    bool roll = _liftT >= BackAt && d > 0f;
                    _liftCar.IdleWheelSpin = roll ? -DriveAcc * d / WheelR : 0f;
                    _liftCar.IdleAccel = roll ? DriveAcc : 0f;
                    if (_liftT >= stop + 0.8f) { Dress(false); _state = LiftState.Raising; _liftT = 0f; }
                    break;
                }
                case LiftState.Leaving:
                {
                    float top = Mathf.Lerp(_leaveTop, LiftLow, Ease(_liftT / LowerTime));
                    PoseLift(top, Mathf.Clamp01((_liftT - LowerTime + 0.1f) / 0.6f));
                    _liftCar.IdleDroop = Droop * (1f - Ease((_liftT - 1f) / 0.6f));
                    float d = Mathf.Max(0f, _liftT - DriveAt);
                    float x = 0.5f * DriveAcc * d * d;
                    OnRoad(x, top);
                    _liftCar.IdleWheelSpin = DriveAcc * d / WheelR;
                    _liftCar.IdleAccel = d > 0f ? DriveAcc : 0f;
                    if (x >= DriveDist) EndLeave();
                    break;
                }
                case LiftState.Out:
                    PoseLift(LiftLow, 1f - Mathf.Clamp01(_liftT / 0.8f));   // rampa geri toplanir
                    break;
            }
        }

        // ---------- canli
        /// <summary>Doner tablanin acisi (Unity y donusu, derece).</summary>
        public void SetTable(float yaw)
        {
            if (_table != null) _table.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // baslangic, bitis (s), parlaklik: menudeki neon titreme ve sonme deseni
        static readonly float[] Pattern =
        {
            1.90f, 1.96f, 0.15f,  1.96f, 2.04f, 0.90f,  2.04f, 2.12f, 0.25f,  2.12f, 2.22f, 1.00f,  2.22f, 2.75f, 0.00f,
            2.75f, 2.80f, 0.70f,  2.80f, 2.90f, 0.05f,  2.90f, 2.96f, 0.85f,  2.96f, 3.02f, 0.30f
        };

        public static float NeonAt(float t)
        {
            float u = Mathf.Repeat(t, 4.6f);
            for (int i = 0; i + 2 < Pattern.Length; i += 3)
                if (u >= Pattern[i] && u < Pattern[i + 1]) return Pattern[i + 2];
            return 0.94f + 0.04f * Mathf.Sin(t * 9f) + 0.02f * Mathf.Sin(t * 23f);
        }

        void Update()
        {
            UpdateLift(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            float t = Time.unscaledTime;
            Neon = NeonAt(t);
            Shader.SetGlobalFloat("_LRGaraj", Neon);
            float e = 2.2f * Neon + 0.01f;
            _sign.SetColor("_EmissionColor", new Color(e, e, e));
            _neonLight.intensity = 2.4f * Neon;
            _ring.SetTextureOffset("_EmissionMap", new Vector2(-Mathf.Repeat(t * RingSpeed, 1f), 0f));
            // govdedeki yansima: neon uzun sondugunde ve geri yandiginda prob yenilenir
            float u = Mathf.Repeat(t, 4.6f);
            bool on = u < 2.22f || u >= 3.02f;
            if (on != _neonOn)
            {
                _neonOn = on;
                if (GameSettings.QualityLevel >= 2 && WorldManager.I != null) WorldManager.I.GarageProbe();
            }
        }
    }
}
