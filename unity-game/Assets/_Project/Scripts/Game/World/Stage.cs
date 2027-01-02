// LR / Istanbul Sokak Yarislari - 3D sahne ve kamera: garaj (sabit kamera, doner tabla), bahis (baslangic cizgisi,
// arabalar kameraya bakar), sinematik planlar, 2.5D yan yaris kamerasi, bitis agir cekim.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LR.Game
{
    public enum CamMode { None, Garage, Bet, Cinematic, RaceSide, Finish }

    public sealed class Stage : MonoBehaviour
    {
        public static Stage I { get; private set; }
        public Camera Cam { get; private set; }
        public PostFX Post { get; private set; }
        public PlanarReflection Refl { get; private set; }
        public CamMode Mode { get; private set; }

        public CarRig GarageCar { get; private set; }
        public string GarageCarId { get { return GarageCar != null ? GarageCar.CarId : null; } }
        public static readonly Vector3 GaragePos = new Vector3(0f, 0f, -36f);   // pist garajdayken kapali: ayni yerde durur

        // garaj: sabit menu kamerasi, araba doner tablada (surukleyince tabla doner)
        const float RestYaw = -26f;             // menudeki 3/4 on durus: on cam diregi surucunun yuzunu kapatmaz
        static float Rest(CarRig c) { return c != null && c.CarId == "simsek_r" ? -33f : RestYaw; }   // diregi en yatik arac
        float _tableYaw = RestYaw, _tableVel, _idleT, _camLift, _shift, _lookY = MenuLookY;
        Vector2 _lastPointer;
        bool _dragging;
        public const float MenuLookY = 1.18f;
        public float GarageLookY = MenuLookY;     // alt paneli buyuk ekranlar kadraji asagi indirir (araba yukselir)
        public float GarageScreenShift = 0f;      // eksi deger araci ekranda sola alir

        // yaris
        Transform _follow, _rival;
        float _trauma, _followX, _spdLast, _acc, _kick;
        Vector3 _cinFrom, _cinTo, _cinLookFrom, _cinLookTo;
        float _cinT, _cinDur, _cinFovA, _cinFovB;
        Transform _cinTarget;
        bool _loadingGarage;

        // garajda arac degisimi: tabla doner, eski arac sagdan cikar, yenisi sagdan yavasca girer, direksiyon kirip
        // tablanin ortasinda frenle durur, tabla onu vitrine cevirir. Olculer model uzayinda, x aynalanir.
        const float SwapOutTime = 1.75f, SwapOverlap = 0.35f, SwapInTime = 3f, SwapSettle = 0.25f, SwapTurnTime = 1.9f, SwapInDist = 9.4f, SwapAcc = 7.2f;
        const float WheelR = 0.355f;
        string _wantId;
        LR.Economy.OwnedCar _wantLook;
        bool _garageHidden;
        CarRig _leaving;
        float _swapT = -1f;            // < 0: gecis yok
        float _swapYaw0, _swapTurn0;   // tablanin baslangic acisi, ilk donusun suresi

        void Awake()
        {
            I = this;
            var go = new GameObject("MainCamera");
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            Cam = go.AddComponent<Camera>();
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 2200f;
            Cam.fieldOfView = 46f;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.02f, 0.025f, 0.04f);
            Cam.allowHDR = true;
            Cam.renderingPath = RenderingPath.Forward;
            go.AddComponent<AudioListener>();
            Refl = go.AddComponent<PlanarReflection>();
            Post = go.AddComponent<PostFX>();
            go.AddComponent<FrameGuard>();
            GameSettings.Changed += ApplySettings;
            ApplySettings();
        }

        void OnDestroy() { GameSettings.Changed -= ApplySettings; }

        public void ApplySettings()
        {
            if (Cam == null) return;
            Cam.allowMSAA = GameSettings.QualityLevel >= 1;
            Refl.enabled = GameSettings.Reflections && GameSettings.QualityLevel >= 1;
            Post.enabled = true;       // ton esleme her kademede acik: lamba ve far beyaza patlamaz
            Post.Intensity = GameSettings.Bloom ? 0.14f * GameSettings.FxAmount : 0f;
            Post.Threshold = 1.15f;
            Post.Vignette = 0.14f;
            Shader.SetGlobalFloat("_LRReflK", 0.75f * GameSettings.FxAmount);      // islak yol yansimasinin gucu
            ApplyTrim();
            if (WorldManager.I != null && WorldManager.I.Current != null)
                Shader.SetGlobalFloat("_LRWet", Weather.Wet(WorldManager.I.Current, Weather.Now));
        }

        /// <summary>Takilma bekcisinin kademesi: yansima, parlama ve piksel isiklari sirayla hafifler.</summary>
        public void ApplyTrim()
        {
            int lv = FrameGuard.Level, q = GameSettings.QualityLevel;
            Refl.ResolutionScale = (q >= 3 ? 0.5f : 0.36f) * (lv >= 1 ? 0.75f : 1f);
            Refl.HalfRate = false;      // iki karede bir cizilen yansima 120 FPS'te titrer
            Post.Iterations = Mathf.Max(3, (q >= 2 ? 5 : 4) - (lv >= 3 ? 2 : lv >= 1 ? 1 : 0));
            int lights = q <= 1 ? 2 : (q == 2 ? 3 : 5);
            QualitySettings.pixelLightCount = lv >= 2 ? Mathf.Max(1, lights - 2) : lights;
            if (q > 0) QualitySettings.shadowDistance = lv >= 2 ? 16f : (q == 1 ? 18f : (q == 2 ? 28f : 42f));
        }

        // ---------- garaj
        public IEnumerator ShowGarageCar(string id, LR.Economy.OwnedCar look)
        {
            // Kartlar arasinda hizli gecilirse yalnizca en son secilen arac yuklenir (aradakiler sirada beklemez).
            // Yukleme Stage uzerinde yurur: cagiran ekran kapansa da yarim kalmaz.
            _wantId = id; _wantLook = look;
            if (!_loadingGarage) { _loadingGarage = true; StartCoroutine(LoadGarageCar()); }
            while (_loadingGarage) yield return null;
        }

        public string GarageWantId { get { return _wantId; } }
        /// <summary>Vitrine arac yukleniyor ya da degisim suruyor.</summary>
        public bool GarageBusy { get { return _loadingGarage || _swapT >= 0f; } }

        IEnumerator LoadGarageCar()
        {
            yield return GarageRoom.Ensure();
            while (true)
            {
                string id = _wantId;
                if (GarageCar != null && GarageCar.CarId == id) { GarageCar.ApplyLook(_wantLook); break; }
                CarRig rig = null;
                var room = GarageRoom.I;
                if (room != null && room.LiftCarId == id)     // istenen arac liftte: once iner ve kadrajdan cikar
                {
                    if (Mode == CamMode.Garage && !_garageHidden && GarageRoom.Visible) room.StartLeave();   // oda kapaliyken lift islemez: beklemeden alinir
                    while (room.LiftLeaving && _wantId == id && Mode == CamMode.Garage && !_garageHidden && GarageRoom.Visible) yield return null;
                    if (_wantId != id) continue;              // bu arada baska kart secildi
                    rig = room.TakeLiftCar();
                }
                if (rig == null) yield return CarRig.Spawn(id, _wantLook, false, r => rig = r);
                if (_wantId != id) { if (rig != null) Destroy(rig.gameObject); continue; }
                if (rig == null) break;                      // model yuklenemedi: eldeki arac yerinde kalir
                rig.ApplyLook(_wantLook);
                PlaceGarageCar(rig);
                CarLibrary.Trim(4);
                break;
            }
            _loadingGarage = false;
        }

        void PlaceGarageCar(CarRig rig)
        {
            rig.transform.SetParent(transform, false);
            rig.EnableHeadlights(true);
            // yeni arac daha gorunmeden baska kart secildi: cikan arac yoluna devam eder, yalniz giren degisir
            if (_swapT >= 0f && _leaving != null && _swapT < SwapInStart)
            {
                if (GarageCar != null) Destroy(GarageCar.gameObject);
                GarageCar = rig;
                rig.gameObject.SetActive(false);
                return;
            }
            EndSwap();                                       // onceki gecis surerken yeni secim geldiyse onu bitir
            var old = GarageCar;
            GarageCar = rig;
            SeatOnTable();
            rig.gameObject.SetActive(!_garageHidden);
            if (old == null) return;
            if (Mode != CamMode.Garage || _garageHidden) { Destroy(old.gameObject); return; }
            _leaving = old;
            _swapT = 0f; _tableVel = 0f; _dragging = false;
            _swapYaw0 = _tableYaw;
            _swapTurn0 = Mathf.Clamp(Mathf.Abs(Mathf.DeltaAngle(_tableYaw, -90f)) / 74f * 1.15f, 0.5f, 2f);
            rig.gameObject.SetActive(false);                 // sirasi gelince girer
        }

        float SwapInStart { get { return _swapTurn0 + SwapOutTime - SwapOverlap; } }

        /// <summary>Araci tablanin ortasina, tablanin acisiyla oturtur.</summary>
        void SeatOnTable()
        {
            if (GarageRoom.I != null) GarageRoom.I.SetTable(_tableYaw);
            var c = _leaving != null ? _leaving : GarageCar;
            if (c == null) return;
            c.transform.position = GaragePos;
            c.transform.rotation = Quaternion.Euler(0f, _tableYaw, 0f);
        }

        static void Still(CarRig c) { c.IdleWheelSpin = 0f; c.IdleAccel = 0f; c.IdleSteer = 0f; }

        /// <summary>Gecisi hemen bitirir: cikan arac silinir, yeni arac tablanin ortasinda durur.</summary>
        void EndSwap()
        {
            if (_leaving != null) { Destroy(_leaving.gameObject); _leaving = null; }
            if (_swapT < 0f) return;
            _swapT = -1f;
            _tableYaw = Rest(GarageCar);
            _idleT = 0f;
            if (GarageCar == null) return;
            Still(GarageCar);
            GarageCar.gameObject.SetActive(!_garageHidden);
            SeatOnTable();
        }

        static float Smoother(float u) { u = Mathf.Clamp01(u); return u * u * u * (u * (6f * u - 15f) + 10f); }
        static float OutPath(float x) { return 1.4f * Smoother((x - 1.2f) / 7f); }
        static float InPath(float x) { return 1.55f * Smoother((x - 1.1f) / 6.2f); }

        void UpdateSwap(float dt)
        {
            if (_swapT < 0f) return;
            float before = _swapT;
            _swapT += dt;
            float t1 = _swapTurn0, t2 = t1 + SwapOutTime, t3 = SwapInStart, t4 = t3 + SwapInTime, t5 = t4 + SwapSettle, t6 = t5 + SwapTurnTime;

            // 1) tabla eski araci cikisa cevirir, arac sagdan cikar
            if (_leaving != null)
            {
                if (_swapT < t1)
                {
                    _tableYaw = _swapYaw0 + Mathf.DeltaAngle(_swapYaw0, -90f) * Smoother(_swapT / t1);
                    SeatOnTable();
                }
                else
                {
                    if (before < t1 && AudioSynth.I != null) AudioSynth.I.Play(Sfx.Whoosh, 0.45f);
                    _tableYaw = -90f;
                    float d = Mathf.Max(0f, _swapT - t1 - 0.12f);
                    float x = 0.5f * SwapAcc * d * d, v = SwapAcc * d;
                    float slope = (OutPath(x + 0.02f) - OutPath(x)) / 0.02f;
                    _leaving.transform.position = GaragePos + new Vector3(-x, 0f, OutPath(x));
                    _leaving.transform.rotation = Quaternion.Euler(0f, -90f + Mathf.Atan(slope) * Mathf.Rad2Deg, 0f);
                    _leaving.IdleWheelSpin = v / WheelR;
                    _leaving.IdleSteer = 0.6f * slope * Mathf.Rad2Deg;
                    _leaving.IdleAccel = SwapAcc;
                    if (_swapT >= t2) { Destroy(_leaving.gameObject); _leaving = null; }
                }
            }
            if (GarageCar == null) { if (_leaving == null) _swapT = -1f; return; }

            // 2) yenisi yavaslayarak girer, direksiyonu toplar, ortada durur
            if (_swapT >= t3 && _swapT < t5)
            {
                if (!GarageCar.gameObject.activeSelf) GarageCar.gameObject.SetActive(!_garageHidden);
                float u = Mathf.Clamp01((_swapT - t3) / SwapInTime), rest = 1f - u;
                float x = SwapInDist * Mathf.Pow(rest, 1.75f), v = SwapInDist * 1.75f / SwapInTime * Mathf.Pow(rest, 0.75f);
                const float h = 0.05f;
                float z = InPath(x), za = InPath(x + h), zb = InPath(x - h);
                float slope = (za - zb) / (2f * h), bend = (za - 2f * z + zb) / (h * h);
                GarageCar.transform.position = GaragePos + new Vector3(-x, 0f, z);
                GarageCar.transform.rotation = Quaternion.Euler(0f, 90f + Mathf.Atan(slope) * Mathf.Rad2Deg, 0f);
                GarageCar.IdleWheelSpin = v / WheelR;        // konumun turevi: teker kaymaz
                GarageCar.IdleSteer = -Mathf.Clamp(2.7f * bend * 3f, -0.5f, 0.5f) * Mathf.Rad2Deg;
                GarageCar.IdleAccel = u < 1f ? -5f * (0.35f + 0.65f * u) : 0f;   // frende burun dalar, durunca geri yaylanir
            }
            // 3) tabla araci vitrine cevirir
            if (_swapT >= t5)
            {
                if (!GarageCar.gameObject.activeSelf) GarageCar.gameObject.SetActive(!_garageHidden);
                Still(GarageCar);
                _tableYaw = Mathf.Lerp(90f, Rest(GarageCar), Smoother((_swapT - t5) / SwapTurnTime));
                SeatOnTable();
                if (_swapT >= t6) EndSwap();
            }
        }

        public void HideGarageCar(bool hide)
        {
            _garageHidden = hide;
            if (hide) EndSwap();
            if (GarageCar != null) GarageCar.gameObject.SetActive(!hide);
        }

        public void EnterGarage()
        {
            Mode = CamMode.Garage;
            Time.timeScale = 1f;
            if (Post != null) Post.SpeedBlur = 0f;
            if (WorldManager.I != null) { WorldManager.I.Follow = Cam.transform; WorldManager.I.CameraSideClear(false); WorldManager.I.GarageClear(true); }
            HideGarageCar(false);
        }

        // ---------- bahis: iki arac uzaktan yan yana gelir, iceri kirip kameraya donuk durur
        const float BetTime = 2.6f, BetDist = 17f, BetArc = 4.5f, BetYaw = 24f, BetLag = 0.28f, BetX = 2.15f, BetZ = -2.4f;
        CarRig _betL, _betR;
        float _betT, _betBack = -1f, _betBackA = 4.2f, _betRAt = BetLag;   // _betRAt: rakibin yola ciktigi an
        /// <summary>Iki arac da yerine oturdu mu? (bahis dugmeleri o zaman acilir)</summary>
        public bool BetReady { get { return Mode != CamMode.Bet || _betT >= BetTime + _betRAt; } }

        public void EnterBet(Transform left, Transform right)
        {
            Mode = CamMode.Bet;
            if (WorldManager.I != null) WorldManager.I.GarageClear(false);
            _betL = left != null ? left.GetComponent<CarRig>() : null;
            _betR = right != null ? right.GetComponent<CarRig>() : null;
            if (_betL != null) _betL.Shown = true;
            if (_betR != null) _betR.Shown = true;
            _betT = 0f; _betBack = -1f; _betBackA = 4.2f; _betRAt = BetLag;
            UpdateBet(0f);
        }

        /// <summary>Bahis koyan / yukselten taraf yerinde gaz verir.</summary>
        public void BetRev(bool player) { var c = player ? _betL : _betR; if (c != null) c.Rev(); }
        /// <summary>Rakip kacti: direksiyonu disari kirip burnu onde, kameranin yanindan cikip gider.</summary>
        public void BetRivalLeaves() { if (_betBack < 0f) _betBack = 0f; }

        /// <summary>Rakip secimi: karsidaki arac burnu onde hizla cikip gider.</summary>
        public void BetSwapOut() { if (_betBack < 0f) { _betBackA = 6.5f; _betBack = 0f; } }
        /// <summary>Uzaklasan arac gozden cikti mi?</summary>
        public bool BetSwapGone { get { return Mode != CamMode.Bet || _betR == null || _betBack > 1.9f; } }
        /// <summary>Yeni rakip uzaktan gelip oyuncunun yanina yanasir; oyuncu ve kamera yerinde kalir.</summary>
        public void BetSwapIn(Transform right)
        {
            _betR = right != null ? right.GetComponent<CarRig>() : null;
            if (_betR != null) _betR.Shown = true;
            _betBack = -1f; _betBackA = 4.2f; _betRAt = _betT;
            BetPose(_betR, 1f, 0f, -1f);
        }

        public void EndBet()
        {
            foreach (var c in new[] { _betL, _betR })
                if (c != null) { c.Shown = false; c.IdleWheelSpin = 0f; c.IdleSteer = 0f; c.IdleAccel = 0f; }
            _betL = null; _betR = null;
        }

        void UpdateBet(float dt)
        {
            _betT += Mathf.Min(dt, 0.05f);
            if (_betBack >= 0f) _betBack += Mathf.Min(dt, 0.05f);
            BetPose(_betL, -1f, _betT, -1f);
            BetPose(_betR, 1f, _betT - _betRAt, _betBack);
            // kamera: gelisi genisten karsilar, araclar dururken yaklasip yerine oturur
            float k = Mathf.SmoothStep(0f, 1f, _betT / (BetTime + BetLag + 0.3f));
            float breath = Mathf.Sin(_betT * 0.55f) * 0.05f * k;
            Cam.transform.position = new Vector3(breath, Mathf.Lerp(0.62f, 1.0f, k), Mathf.Lerp(-10.6f, -9.1f, k));
            Cam.transform.LookAt(new Vector3(0f, Mathf.Lerp(0.70f, 0.42f, k), -2.0f));      // araclar kumandalarin ustunde, onleri acik
            Cam.fieldOfView = Fov(Mathf.Lerp(38f, 44f, k));
        }

        // duran arac ileri dogru kalkar, disari doner ve kadrajdan cikar (geri geri gitme yok)
        void BetLeave(CarRig c, float side, float t)
        {
            const float Turn = 12f, Out = -30f;                      // derece/m, son yon (disari)
            float s = 0.5f * _betBackA * t * t, x = 0f, z = 0f, dev = BetYaw;
            const float Step = 0.1f;
            for (float d = 0f; d < s; d += Step)
            {
                float h = Mathf.Min(Step, s - d);
                dev = Mathf.Max(Out, BetYaw - Turn * (d + h * 0.5f));
                x -= Mathf.Sin(dev * Mathf.Deg2Rad) * h; z -= Mathf.Cos(dev * Mathf.Deg2Rad) * h;
            }
            dev = Mathf.Max(Out, BetYaw - Turn * s);
            c.transform.position = new Vector3(side * (BetX + x), 0f, BetZ + z);
            c.transform.rotation = Quaternion.Euler(0f, 180f + side * dev, 0f);
            c.IdleWheelSpin = _betBackA * t / WheelR;
            c.IdleAccel = _betBackA;
            c.IdleSteer = dev > Out + 0.5f ? -side * 18f : 0f;
        }

        // side: -1 oyuncu (sol), +1 rakip (sag). s = durus noktasina kalan yol; son BetArc metrede direksiyon iceri kirilir.
        void BetPose(CarRig c, float side, float t, float back)
        {
            if (c == null) return;
            float acc = 2f * BetDist / (BetTime * BetTime), u = Mathf.Clamp(t, 0f, BetTime), left = BetTime - u;
            float s = 0.5f * acc * left * left, v = acc * left, a = left > 0f && t > 0f ? -acc : 0f;
            if (back >= 0f) { BetLeave(c, side, back); return; }
            float yaw0 = BetYaw * Mathf.Deg2Rad, k = yaw0 / BetArc, arc = Mathf.Min(s, BetArc), dev = yaw0 - k * arc;
            float dx = (Mathf.Cos(dev) - Mathf.Cos(yaw0)) / k, dz = (Mathf.Sin(yaw0) - Mathf.Sin(dev)) / k + (s - arc);
            c.transform.position = new Vector3(side * (BetX + dx), 0f, BetZ + dz);
            c.transform.rotation = Quaternion.Euler(0f, 180f + side * dev * Mathf.Rad2Deg, 0f);
            c.IdleWheelSpin = v / WheelR;
            c.IdleAccel = a;
            c.IdleSteer = Mathf.Abs(v) > 0.05f && s < BetArc ? side * 11f : 0f;
        }

        // ---------- kadraj gecisi: yeni kadraja sicramadan, hizlanip yavaslayarak gecilir
        float _mixT = 1f, _mixDur = 0.5f, _mixFov;
        Vector3 _mixPos;
        Quaternion _mixRot = Quaternion.identity;

        void StartMix(float dur)
        {
            if (dur <= 0f) { _mixT = 1f; return; }
            _mixPos = Cam.transform.position; _mixRot = Cam.transform.rotation; _mixFov = Cam.fieldOfView;
            _mixT = 0f; _mixDur = dur;
        }

        void ApplyMix(float dt)
        {
            if (_mixT >= 1f) return;
            _mixT = Mathf.Min(1f, _mixT + Mathf.Min(dt, 0.05f) / _mixDur);
            float k = _mixT * _mixT * _mixT * (_mixT * (_mixT * 6f - 15f) + 10f);
            var tr = Cam.transform;
            tr.position = Vector3.Lerp(_mixPos, tr.position, k);
            tr.rotation = Quaternion.Slerp(_mixRot, tr.rotation, k);
            Cam.fieldOfView = Mathf.Lerp(_mixFov, Cam.fieldOfView, k);
        }

        // ---------- yaris
        public void BeginRace(Transform player, Transform rival, float blend = 0f)
        {
            StartMix(blend);
            _follow = player; _rival = rival;
            _followX = 0f; _frameOff = 0f; _gapZoom = 0f;
            _trauma = 0f; _kick = 0f; _acc = 0f; _spdLast = 0f;
            Mode = CamMode.RaceSide;
            if (WorldManager.I != null) { WorldManager.I.Follow = Cam.transform; WorldManager.I.GarageClear(false); WorldManager.I.CameraSideClear(true); }
        }

        public void Cinematic(Transform target, Vector3 fromOff, Vector3 toOff, Vector3 lookFrom, Vector3 lookTo, float dur, float fovA, float fovB, float blend = 0f)
        {
            StartMix(blend);
            Mode = CamMode.Cinematic;
            _cinTarget = target; _cinFrom = fromOff; _cinTo = toOff; _cinLookFrom = lookFrom; _cinLookTo = lookTo;
            _cinT = 0f; _cinDur = Mathf.Max(0.1f, dur); _cinFovA = fovA; _cinFovB = fovB;
        }

        public void FinishShot(Transform target)
        {
            Mode = CamMode.Finish;
            _mixT = 1f;
            _follow = target;
            _finFov = Cam.fieldOfView; _finAge = 0f;
            // gecis o anki kadrajdan baslar: sicrama olmaz
            _finT = 0f;
            _finOff = Cam.transform.position - target.position;
            Vector3 f = Cam.transform.forward;
            float d = Mathf.Abs(f.x) > 0.05f ? (target.position.x - Cam.transform.position.x) / f.x : 8f;
            _finLook = _finOff + f * Mathf.Clamp(d, 3f, 30f);
        }

        /// <summary>Darbe sayaci (0..1): darbe artirir, zaman azaltir. Sarsinti sayacin karesidir: sert baslar, cabuk diner.</summary>
        public void Shake(float amount) { _trauma = Mathf.Min(1f, _trauma + amount); }

        /// <summary>Mukemmel vites ve nitroda kadrajin kisa itilmesi (derece).</summary>
        public void Kick(float degrees) { if (GameSettings.CameraShake > 0) _kick = Mathf.Max(_kick, degrees); }

        static float Noise(float speed, float row) { return Mathf.PerlinNoise(Time.unscaledTime * speed, row) * 2f - 1f; }

        /// <summary>Perlin gurultusu: akici titresim, ayni salinim tekrarlanmaz.</summary>
        void ApplyShake(float dt, float rumble)
        {
            float k = GameSettings.CameraShake == 0 ? 0f : (GameSettings.CameraShake == 1 ? 0.5f : 1f);
            float s = (_trauma * _trauma + rumble) * k;
            _trauma = Mathf.MoveTowards(_trauma, 0f, dt * 1.6f);
            if (s < 0.0005f) return;
            var tr = Cam.transform;
            tr.position += tr.up * (Noise(19f, 0.3f) * 0.065f * s) + tr.right * (Noise(17f, 5.1f) * 0.075f * s);
            tr.rotation = tr.rotation * Quaternion.Euler(0f, 0f, Noise(13f, 9.7f) * 0.55f * s);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            Cam.farClipPlane = GarageRoom.Visible ? 60f : 2200f;
            switch (Mode)
            {
                case CamMode.Garage: UpdateGarage(dt); break;
                case CamMode.Bet: UpdateBet(dt); break;
                case CamMode.Cinematic: UpdateCinematic(Time.deltaTime); ApplyMix(dt); break;
                case CamMode.RaceSide: UpdateRace(dt); ApplyMix(dt); break;
                case CamMode.Finish: UpdateFinish(dt); break;
            }
        }

        void UpdateGarage(float dt)
        {
            bool overUi = EventSystem.current != null && (EventSystem.current.IsPointerOverGameObject() ||
                          (Input.touchCount > 0 && EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)));
            bool down = Input.GetMouseButton(0) || Input.touchCount > 0;
            Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            UpdateSwap(dt);
            if (_swapT >= 0f) _dragging = false;
            else
            {
                if (down && !UIRoot.I.PopupOpen)
                {
                    if (!_dragging && !overUi) { _dragging = true; _lastPointer = pos; }
                    else if (_dragging)
                    {
                        Vector2 d = pos - _lastPointer; _lastPointer = pos;
                        float k = 220f / Mathf.Max(1f, Screen.width);
                        _tableVel = -d.x * k / Mathf.Max(0.001f, dt) * 0.5f;
                        _tableYaw -= d.x * k;
                        _camLift = Mathf.Clamp(_camLift - d.y * k * 0.02f, -0.35f, 1.4f);
                        _idleT = 0f;
                    }
                }
                else
                {
                    _dragging = false;
                    _tableYaw += _tableVel * dt;
                    _tableVel = Mathf.Lerp(_tableVel, 0f, Mathf.Clamp01(dt * 3f));
                    _idleT += dt;
                    if (_idleT > 6f) _tableYaw -= dt * 6f;   // bekleyince tabla yavasca doner
                }
                _tableYaw = Mathf.Repeat(_tableYaw + 180f, 360f) - 180f;
                SeatOnTable();
            }
            float s = 1f - Mathf.Exp(-dt * 6f);
            _shift = Mathf.Lerp(_shift, GarageScreenShift, s);
            _lookY = Mathf.Lerp(_lookY, GarageLookY, s);
            var tr = Cam.transform;
            tr.position = GaragePos + new Vector3(-4.15f, 0.86f + _camLift, 6.05f);
            tr.LookAt(GaragePos + new Vector3(0.30f, _lookY - 0.25f * _camLift, -0.35f));
            tr.position += tr.right * -_shift;   // aracin ekranda sola kaymasi
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Fov(38f, 2.1f), Mathf.Clamp01(dt * 4f));
        }

        void UpdateCinematic(float dt)
        {
            if (_cinTarget == null) return;
            _cinT += dt;
            float k = Mathf.Clamp01(_cinT / _cinDur);
            float e = k * k * (3f - 2f * k);
            Vector3 basePos = _cinTarget.position;
            Cam.transform.position = basePos + Vector3.Lerp(_cinFrom, _cinTo, e);
            Cam.transform.LookAt(basePos + Vector3.Lerp(_cinLookFrom, _cinLookTo, e));
            Cam.fieldOfView = Fov(Mathf.Lerp(_cinFovA, _cinFovB, e));
        }

        /// <summary>16:9 icin verilen dikey goruş acisini dar ekranlarda (4:3, 3:2) yatay kadraj ayni kalacak sekilde buyutur.</summary>
        float Fov(float v16, float wide = 16f / 9f)
        {
            float a = Cam != null ? Cam.aspect : 16f / 9f;
            if (a >= wide - 0.01f) return v16;
            float t = Mathf.Tan(v16 * 0.5f * Mathf.Deg2Rad) * wide / Mathf.Max(0.5f, a);
            return Mathf.Min(80f, 2f * Mathf.Atan(t) * Mathf.Rad2Deg);
        }

        public bool CinematicDone { get { return Mode != CamMode.Cinematic || _cinT >= _cinDur; } }

        float _frameOff, _gapZoom;

        void UpdateRace(float dt)
        {
            if (_follow == null) return;
            // 2.5D yan kamera: +X tarafinda, soldan saga akis (+Z ekranin sagi)
            float speed = 0f;
            var rig = _follow.GetComponent<CarRig>();
            if (rig != null && rig.Sim != null) speed = rig.Sim.SpeedMs;
            // kamera araca kilitli: aracin konumu dogrudan izlenir (gecikme yok), yalnizca kadraj kaymasi yumusatilir
            float lead = Mathf.Clamp(speed * 0.06f, 0f, 3.2f);
            // kadraj acilmasi yalnizca CIK isaretinden sonra ve sahneleme farki dusulerek (geri sayimda kamera oynamaz)
            float gap = 0f;
            if (_rival != null && rig != null && rig.Sim != null && rig.Sim.GoSignaled)
            {
                var rr = _rival.GetComponent<CarRig>();
                if (rr != null && rr.Sim != null)
                    gap = (rr.Sim.DistanceM - rr.Sim.Spec.StageGapM) - (rig.Sim.DistanceM - rig.Sim.Spec.StageGapM);
                else gap = _rival.position.z - _follow.position.z;
            }
            float frame = Mathf.Clamp(gap * 0.5f, -7f, 7f);
            // kalkista ve nitroda kamera bir an geride kalir: arac kadrajda one atilir
            float a = Time.deltaTime > 0.0001f ? Mathf.Clamp((speed - _spdLast) / Time.deltaTime, -5f, 25f) : 0f;
            _spdLast = speed;
            _acc = Mathf.Lerp(_acc, a, 1f - Mathf.Exp(-dt * 6f));
            lead -= Mathf.Clamp(_acc * 0.10f, 0f, 1.3f);
            _frameOff = Mathf.Lerp(_frameOff, lead + frame, 1f - Mathf.Exp(-dt * 4f));
            _gapZoom = Mathf.Lerp(_gapZoom, Mathf.Clamp(Mathf.Abs(gap) * 0.55f, 0f, 16f), 1f - Mathf.Exp(-dt * 3f));
            _followX = _follow.position.z + _frameOff + 1.2f;   // arac kadrajin biraz solunda: onundeki yol ve serit gorunur
            // kamera kaldirimin icinde (yakin bina cephesi x = 9.2): arac yolda, sehir arkada
            // hizlandikca kamera yere yaklasir ve gorus acisi genisler: zemin daha hizli akar
            float fast = Mathf.Clamp01(speed / 75f); fast = fast * fast * (3f - 2f * fast);
            float camY = Mathf.Lerp(2.15f, 1.80f, fast);   // aracin ustunden karsi kaldirimdaki LED serit ve seyirci de gorunur
            Vector3 pos = new Vector3(8.4f, camY, _followX - 0.8f);
            // bakis yuksekligi, arac hizasinda (x = -1.75) hep 0.95 m kalacak sekilde: arac devir saatinin ustunde durur
            Vector3 look = new Vector3(-3.0f, camY + (0.95f - camY) / 0.89f, _followX);
            Cam.transform.position = pos;
            Cam.transform.LookAt(look);
            ApplyShake(dt, 0.02f * Mathf.Clamp01((speed - 45f) / 45f));      // surekli titresim goz yormasin
            float fovTarget = 39f + 7f * fast + _gapZoom;   // rakip uzaklasinca ikisini de kadraja al
            if (rig != null && rig.Sim != null && rig.Sim.NitroActive) fovTarget += 3.5f;
            _kick = Mathf.Lerp(_kick, 0f, 1f - Mathf.Exp(-dt * 7f));
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Fov(Mathf.Min(fovTarget, 64f) + _kick), 1f - Mathf.Exp(-dt * (_kick > 0.3f ? 12f : 4f)));
            if (Post != null) Post.SpeedBlur = GameSettings.MotionBlur ? Mathf.Clamp01((speed - 30f) / 70f) * 0.15f : 0f;   // eskisinin ~%20'si: goz yormaz
        }

        float _finT, _finFov, _finAge;
        Vector3 _finOff, _finLook;

        void UpdateFinish(float dt)
        {
            if (_follow == null) return;
            // yan takipten onden uc ceyrek aciya yumusak gecis: arac kadrajda kalir, duruncaya kadar birlikte gidilir
            Vector3 p = _follow.position;
            dt = Mathf.Min(dt, 0.05f);
            _finT = Mathf.Clamp01(_finT + dt / 1.9f);
            _finAge += dt;
            float k = _finT * _finT * _finT * (_finT * (_finT * 6f - 15f) + 10f);
            float drift = Mathf.Max(0f, _finAge - 1.4f);      // yerine oturunca kamera donmaz, cok yavas dolanir
            Vector3 off = Vector3.Lerp(_finOff, new Vector3(Mathf.Min(5.0f, 8.2f - p.x), 0.80f, 6.4f), k);
            off = Quaternion.Euler(0f, -Mathf.Min(drift, 12f) * 1.6f, 0f) * off;
            Vector3 look = Vector3.Lerp(_finLook, new Vector3(0f, 0.72f, 0.5f), k);
            Cam.transform.position = p + off;
            Cam.transform.LookAt(p + look);
            ApplyShake(dt, 0f);
            Cam.fieldOfView = Mathf.Lerp(_finFov, Fov(37f), k);
            if (Post != null) Post.SpeedBlur = Mathf.MoveTowards(Post.SpeedBlur, GameSettings.MotionBlur ? 0.04f : 0f, dt);
        }
    }
}
