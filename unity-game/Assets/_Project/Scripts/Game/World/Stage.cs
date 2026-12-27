// LR / Istanbul Sokak Yarislari - 3D sahne ve kamera: garaj (yorunge kamera), bahis (baslangic cizgisi,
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
        public static readonly Vector3 GaragePos = new Vector3(1.75f, 0f, -36f);

        // garaj yorunge
        float _yaw = 215f, _pitch = 7f, _dist = 6.4f, _yawVel, _idleT;
        Vector2 _lastPointer;
        bool _dragging;
        public Vector3 GarageLookOffset = new Vector3(0f, 0.65f, 0f);
        public float GarageScreenShift = -0.9f;   // arac ekranda biraz sola (sag panel icin)

        // yaris
        Transform _follow, _rival;
        float _shake, _followX;
        Vector3 _cinFrom, _cinTo, _cinLookFrom, _cinLookTo;
        float _cinT, _cinDur, _cinFovA, _cinFovB;
        Transform _cinTarget;
        bool _loadingGarage;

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
            GameSettings.Changed += ApplySettings;
            ApplySettings();
        }

        void OnDestroy() { GameSettings.Changed -= ApplySettings; }

        public void ApplySettings()
        {
            if (Cam == null) return;
            Cam.allowMSAA = GameSettings.QualityLevel >= 1;
            Refl.enabled = GameSettings.Reflections && GameSettings.QualityLevel >= 1;
            Refl.ResolutionScale = GameSettings.QualityLevel >= 3 ? 0.75f : 0.5f;
            Post.enabled = (GameSettings.Bloom || GameSettings.MotionBlur) && GameSettings.QualityLevel >= 1;
            Post.Intensity = GameSettings.Bloom ? 0.32f : 0f;   // abartili turuncu parlama kaldirildi
            Post.Threshold = 1.15f;
            Post.Iterations = GameSettings.QualityLevel >= 2 ? 5 : 4;
            if (WorldManager.I != null && WorldManager.I.Current != null)
                Shader.SetGlobalFloat("_LRWet", Weather.Wet(WorldManager.I.Current, Weather.Now));
        }

        // ---------- garaj
        public IEnumerator ShowGarageCar(string id, LR.Economy.OwnedCar look)
        {
            while (_loadingGarage) yield return null;
            if (GarageCar != null && GarageCar.CarId == id) { GarageCar.ApplyLook(look); yield break; }
            _loadingGarage = true;
            CarRig rig = null;
            yield return CarRig.Spawn(id, look, false, r => rig = r);
            if (GarageCar != null) Destroy(GarageCar.gameObject);
            GarageCar = rig;
            if (rig != null)
            {
                rig.transform.SetParent(transform, false);
                rig.transform.position = GaragePos;
                rig.transform.rotation = Quaternion.identity;
                rig.EnableHeadlights(true);
            }
            CarLibrary.Trim(4);
            _loadingGarage = false;
            if (WorldManager.I != null) WorldManager.I.RenderProbeNow();
        }

        public void HideGarageCar(bool hide)
        {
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

        // ---------- bahis: iki arac cizgide, kameraya donuk ve iceri acili
        public void EnterBet(Transform left, Transform right)
        {
            Mode = CamMode.Bet;
            if (WorldManager.I != null) WorldManager.I.GarageClear(false);
            if (left != null) { left.position = new Vector3(-2.15f, 0f, -2.4f); left.rotation = Quaternion.Euler(0f, 156f, 0f); }
            if (right != null) { right.position = new Vector3(2.15f, 0f, -2.4f); right.rotation = Quaternion.Euler(0f, 204f, 0f); }
            Cam.transform.position = new Vector3(0f, 1.0f, -8.4f);
            Cam.transform.LookAt(new Vector3(0f, 0.85f, -2.0f));
            Cam.fieldOfView = Fov(44f);
        }

        // ---------- yaris
        public void BeginRace(Transform player, Transform rival)
        {
            _follow = player; _rival = rival;
            _followX = 0f; _frameOff = 0f; _gapZoom = 0f;
            Mode = CamMode.RaceSide;
            if (WorldManager.I != null) { WorldManager.I.Follow = Cam.transform; WorldManager.I.GarageClear(false); WorldManager.I.CameraSideClear(true); }
        }

        public void Cinematic(Transform target, Vector3 fromOff, Vector3 toOff, Vector3 lookFrom, Vector3 lookTo, float dur, float fovA, float fovB)
        {
            Mode = CamMode.Cinematic;
            _cinTarget = target; _cinFrom = fromOff; _cinTo = toOff; _cinLookFrom = lookFrom; _cinLookTo = lookTo;
            _cinT = 0f; _cinDur = Mathf.Max(0.1f, dur); _cinFovA = fovA; _cinFovB = fovB;
        }

        public void FinishShot(Transform target)
        {
            Mode = CamMode.Finish;
            _follow = target;
        }

        public void Shake(float amount)
        {
            float k = GameSettings.CameraShake == 0 ? 0f : (GameSettings.CameraShake == 1 ? 0.5f : 1f);
            _shake = Mathf.Max(_shake, amount * k);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            switch (Mode)
            {
                case CamMode.Garage: UpdateGarage(dt); break;
                case CamMode.Cinematic: UpdateCinematic(Time.deltaTime); break;
                case CamMode.RaceSide: UpdateRace(dt); break;
                case CamMode.Finish: UpdateFinish(dt); break;
            }
        }

        void UpdateGarage(float dt)
        {
            bool overUi = EventSystem.current != null && (EventSystem.current.IsPointerOverGameObject() ||
                          (Input.touchCount > 0 && EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)));
            bool down = Input.GetMouseButton(0) || Input.touchCount > 0;
            Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (down && !UIRoot.I.PopupOpen)
            {
                if (!_dragging && !overUi) { _dragging = true; _lastPointer = pos; }
                else if (_dragging)
                {
                    Vector2 d = pos - _lastPointer; _lastPointer = pos;
                    float k = 180f / Mathf.Max(1f, Screen.width);
                    _yawVel = d.x * k / Mathf.Max(0.001f, dt) * 0.5f;
                    _yaw += d.x * k;
                    _pitch = Mathf.Clamp(_pitch - d.y * k * 0.4f, 2f, 24f);
                    _idleT = 0f;
                }
            }
            else
            {
                _dragging = false;
                _yaw += _yawVel * dt;
                _yawVel = Mathf.Lerp(_yawVel, 0f, dt * 3f);
                _idleT += dt;
                if (_idleT > 4f) _yaw += dt * 6f;   // bekleyince yavas tur
            }
            Vector3 c = GaragePos + GarageLookOffset;
            Quaternion q = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 p = c + q * new Vector3(0f, 0f, -_dist);
            if (p.y < 0.25f) p.y = 0.25f;
            Cam.transform.position = p;
            Cam.transform.LookAt(c);
            // aracin ekranda sola kaymasi
            Cam.transform.position += Cam.transform.right * -GarageScreenShift;
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Fov(40f), dt * 4f);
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
        float Fov(float v16)
        {
            float a = Cam != null ? Cam.aspect : 16f / 9f;
            if (a >= 16f / 9f - 0.01f) return v16;
            float t = Mathf.Tan(v16 * 0.5f * Mathf.Deg2Rad) * (16f / 9f) / Mathf.Max(0.5f, a);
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
            _frameOff = Mathf.Lerp(_frameOff, lead + frame, 1f - Mathf.Exp(-dt * 4f));
            _gapZoom = Mathf.Lerp(_gapZoom, Mathf.Clamp(Mathf.Abs(gap) * 0.55f, 0f, 16f), 1f - Mathf.Exp(-dt * 3f));
            _followX = _follow.position.z + _frameOff;
            // kamera kaldirimin icinde (yakin bina cephesi x = 9.2): arac yolda, sehir arkada
            Vector3 pos = new Vector3(8.4f, 1.55f, _followX - 0.8f);
            Vector3 look = new Vector3(-3.0f, 1.55f, _followX);   // arac ekranin dikey ortasinda: devir saatinin ustunde kalir
            if (_shake > 0.001f)
            {
                pos += new Vector3(0f, Mathf.Sin(Time.time * 61f) * _shake * 0.04f, Mathf.Sin(Time.time * 47f) * _shake * 0.05f);
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.5f);
            }
            Cam.transform.position = pos;
            Cam.transform.LookAt(look);
            float fovTarget = 54f + Mathf.Clamp(speed * 0.06f, 0f, 6f) + _gapZoom;   // rakip uzaklasinca ikisini de kadraja al
            if (rig != null && rig.Sim != null && rig.Sim.NitroActive) fovTarget += 4f;
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Fov(fovTarget), 1f - Mathf.Exp(-dt * 4f));
            if (Post != null) Post.SpeedBlur = GameSettings.MotionBlur ? Mathf.Clamp01((speed - 30f) / 70f) * 0.22f : 0f;   // eskisinin ~%20'si: goz yormaz
        }

        void UpdateFinish(float dt)
        {
            if (_follow == null) return;
            Vector3 p = _follow.position;
            Vector3 target = new Vector3(Mathf.Min(p.x + 5.2f, 8.2f), 0.75f, p.z + 4.5f);
            Cam.transform.position = Vector3.Lerp(Cam.transform.position, target, 1f - Mathf.Exp(-dt * 5f));
            Cam.transform.LookAt(new Vector3(p.x, 0.8f, p.z + 0.6f));
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, Fov(38f), dt * 3f);
            if (Post != null) Post.SpeedBlur = Mathf.MoveTowards(Post.SpeedBlur, GameSettings.MotionBlur ? 0.06f : 0f, dt);
        }
    }
}
