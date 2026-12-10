// LR / Istanbul Sokak Yarislari
// Unity'den bagimsiz, deterministik, tek eksenli drag fizik cekirdegi (UnityEngine referansi YOK).
//
// Modellenenler:
//  - Tork egrisi, vites oranlari, son oran, aktarma verimi, tekerlek yaricapi
//  - Agirlik transferi (CG yuksekligi / dingil mesafesi) ve cekis tipi (RWD / FWD / AWD)
//  - Lastik tutus limiti, patinaj durumu (slip) ve patinajda devir sicramasi
//  - Hava direnci (CdA), yere basma kuvveti (ClA), yuvarlanma direnci
//  - Turbo dolum gecikmesi, vites degisiminde tork kesintisi, devir kesici (limiter)
//  - Nitro, kalkis ve vites kalitesi, hatali kalkis, fren (kalkis ile CIK arasi)
//  - Gorsel/ses efektleri icin olay sayaclari (vites patlamasi, geri tepme, blow-off)
//
// Kalkis kurali (sol buton uc gorevli):
//   1) Geri sayimda sag buton basili = devir yukselir. Sol buton KALKIS: dokununca arac yola cikar.
//   2) Kalkistan sonra CIK'a kadar sol buton FREN.  3) CIK'tan sonra sol buton NITRO.
//   Arac cizginin StageGapM metre gerisinden baslar. Cizgi CIK'tan once gecilirse HATALI KALKIS.
using System;

namespace LR.SharedPhysics
{
    public enum ShiftQuality : byte { None = 0, Early = 1, Good = 2, Perfect = 3, Late = 4 }
    public enum LaunchQuality : byte { None = 0, Bog = 1, Good = 2, Perfect = 3, WheelSpin = 4 }
    public enum RacePhase : byte { Staging = 0, Racing = 1, Finished = 2 }
    public enum DriveType : byte { RWD = 0, FWD = 1, AWD = 2 }
    public enum LeftButtonMode : byte { Launch = 0, Brake = 1, Nitro = 2 }

    /// <summary>Tek sabit adimlik girdi. "Pressed" alanlari yalnizca basildigi adimda true olur.</summary>
    public struct DragInput
    {
        public bool Throttle;       // Sag buton basili: kalkis oncesi devir yukseltir
        public bool LeftPressed;    // Sol buton yeni basildi: KALKIS (staging) ya da NITRO (CIK sonrasi)
        public bool LeftHeld;       // Sol buton basili: kalkis ile CIK arasinda FREN
        public bool ShiftPressed;   // Sag buton yeni basildi: vites yukselt
    }

    [Serializable]
    public sealed class DragCarSpec
    {
        // Govde, lastik, aerodinamik
        public float MassKg = 1450f;
        public float WheelRadiusM = 0.355f;
        public float DrivetrainEfficiency = 0.90f;
        public float CdA = 0.62f;
        public float ClA = 0.25f;
        public float RollingResistance = 0.015f;
        public float TireFriction = 1.95f;
        public float TireKineticRatio = 0.86f;   // patinajdayken tutus orani
        public DriveType Drive = DriveType.RWD;
        public float RearWeightShare = 0.55f;
        public float CgHeightM = 0.48f;
        public float WheelbaseM = 2.70f;

        // Motor ve sanziman
        public float IdleRpm = 1000f;
        public float RedlineRpm = 8200f;
        public float[] RpmPoints = { 1000f, 2500f, 4000f, 5500f, 6500f, 7500f, 8200f };
        public float[] TorqueNm = { 760f, 1140f, 1650f, 1730f, 1670f, 1440f, 760f };
        public float[] GearRatios = { 3.15f, 2.20f, 1.62f, 1.25f, 1.00f, 0.82f };
        public float FinalDrive = 3.55f;
        public float TorqueScale = 1f;
        public float TurboBoostMax = 0f;          // 0 = atmosferik; 0.25 = %25 ek tork
        public float TurboSpoolSec = 0.55f;
        public float TurboOnsetRpm = 2600f;
        public float LimiterCutSec = 0.07f;
        public int Cylinders = 8;

        // Vites penceresi (redline'a oran)
        public float ShiftPerfectMin = 0.86f;
        public float ShiftPerfectMax = 0.92f;
        public float ShiftGoodMin = 0.78f;
        public float ShiftGoodMax = 0.97f;
        public float ShiftTimeSec = 0.12f;
        public float PerfectShiftMult = 1.10f;
        public float BadShiftMult = 0.80f;
        public float ShiftBonusSec = 1.0f;

        // Kalkis
        public float StageMaxFraction = 0.95f;
        public float StageRpmRisePerSec = 5000f;
        public float StageRpmFallPerSec = 3000f;
        public float LaunchPerfectMin = 0.68f;
        public float LaunchPerfectMax = 0.78f;
        public float LaunchGoodMin = 0.58f;
        public float LaunchGoodMax = 0.86f;
        public float LaunchPerfectMult = 1.12f;
        public float LaunchWheelSpinMult = 0.85f;
        public float LaunchBogMult = 0.92f;
        public float LaunchBonusSec = 1.0f;
        public float ClutchSlipSpeedMs = 2.5f;
        public float StageGapM = 2.5f;
        public float AutoLaunchAfterGoSec = 0.5f;
        public float BrakeDecelMs2 = 7.5f;

        // Nitro
        public float NitroForceN = 5200f;
        public float NitroDurationSec = 2.6f;
        public float NitroStartCharge = 0.5f;
        public float NitroChargePerPerfect = 0.25f;

        // Pist
        public float TrackLengthM = 400f;

        public DragCarSpec Clone()
        {
            var c = (DragCarSpec)MemberwiseClone();
            c.RpmPoints = (float[])RpmPoints.Clone();
            c.TorqueNm = (float[])TorqueNm.Clone();
            c.GearRatios = (float[])GearRatios.Clone();
            return c;
        }
    }

    public sealed class DragSimulation
    {
        public const float FixedDt = 0.02f;
        const float AirDensity = 1.2f;
        const float Gravity = 9.81f;
        const float TwoPi = 6.2831855f;

        DragCarSpec _s;
        float _grip = 1f;
        bool _go;
        float _goClock;
        bool _crossed;
        float _crossClock;
        float _stageRpm;
        float _slipRpm;
        float _shiftLock;
        float _shiftMult = 1f;
        float _shiftTimer;
        float _launchMult = 1f;
        float _launchTimer;
        float _nitroCharge;
        float _nitroLeft;
        float _limiterLock;
        float _prevAccel;
        float _spin;          // 0..1 patinaj durumu
        float _boost;         // turbo dolumu (TorqueScale carpanina eklenir)
        float _sinceLaunch;

        public RacePhase Phase { get; private set; }
        public float TimeSec { get; private set; }
        public float DistanceM { get; private set; }
        public float SpeedMs { get; private set; }
        public float SpeedKmh { get { return SpeedMs * 3.6f; } }
        public float AccelMs2 { get; private set; }
        public float Rpm { get; private set; }
        public float RpmNormalized { get { return _s == null ? 0f : Rpm / _s.RedlineRpm; } }
        public int Gear { get; private set; }
        public int GearCount { get { return _s == null ? 0 : _s.GearRatios.Length; } }
        public bool Slipping { get; private set; }
        public float Spin01 { get { return _spin; } }
        /// <summary>Cekissiz tekerlerin acisal hizi (rad/s) = v / r. Kaymasiz yuvarlanma.</summary>
        public float WheelOmegaFree { get { return _s == null ? 0f : SpeedMs / _s.WheelRadiusM; } }
        /// <summary>Cekis tekerlerinin acisal hizi (rad/s). Patinajda motor devrinden gelir: w = rpm*2pi/60 / (vites*son oran).</summary>
        public float WheelOmegaDrive
        {
            get
            {
                if (_s == null) return 0f;
                float free = SpeedMs / _s.WheelRadiusM;
                if (Phase != RacePhase.Racing || _shiftLock > 0f) return free;
                float fromEngine = Rpm * TwoPi / 60f / (_s.GearRatios[Gear - 1] * _s.FinalDrive);
                // Debriyaj kaymasi tekeri dondurmez; yalnizca lastik patinaji (spin) motor devrini tekere tasir
                return fromEngine > free ? free + (fromEngine - free) * _spin : free;
            }
        }
        /// <summary>Kayma orani (0 = tam tutus).</summary>
        public float SlipRatio { get { float f = WheelOmegaFree; return f > 0.5f ? (WheelOmegaDrive - f) / f : (_spin > 0f ? 1f : 0f); } }
        public float Boost01 { get { return _s == null || _s.TurboBoostMax <= 0f ? 0f : _boost / _s.TurboBoostMax; } }
        public bool NitroActive { get { return _nitroLeft > 0f; } }
        public float NitroCharge { get { return _nitroCharge; } }
        public float NitroRemainingSec { get { return _nitroLeft; } }
        public bool GoSignaled { get { return _go; } }
        public bool Braking { get; private set; }
        public bool OnLimiter { get { return _limiterLock > 0f; } }
        public bool Shifting { get { return _shiftLock > 0f; } }
        public LeftButtonMode LeftMode
        {
            get { return Phase == RacePhase.Staging ? LeftButtonMode.Launch : (_go ? LeftButtonMode.Nitro : LeftButtonMode.Brake); }
        }
        public bool CrossedLine { get { return _crossed; } }
        public bool FalseStart { get; private set; }
        public float ReactionSec { get; private set; }
        public LaunchQuality LaunchResult { get; private set; }
        public ShiftQuality LastShift { get; private set; }
        public int ShiftCount { get; private set; }
        public int PerfectShiftCount { get; private set; }
        public float FinishTimeSec { get; private set; }
        public float TrapSpeedKmh { get; private set; }
        public float ZeroTo100Sec { get; private set; }
        public float TopSpeedKmh { get; private set; }
        // Efekt olay sayaclari (her olayda artar; gorsel katman farki izler)
        public int ShiftEvents { get; private set; }
        public int BackfireEvents { get; private set; }
        public int BlowOffEvents { get; private set; }

        public float Progress01
        {
            get
            {
                if (_s == null) return 0f;
                float p = (DistanceM - _s.StageGapM) / _s.TrackLengthM;
                return p < 0f ? 0f : (p > 1f ? 1f : p);
            }
        }
        public DragCarSpec Spec { get { return _s; } }

        public void Reset(DragCarSpec spec, float gripMultiplier)
        {
            _s = spec;
            _grip = gripMultiplier;
            Phase = RacePhase.Staging;
            _go = false; _goClock = 0f; Braking = false;
            _crossed = false; _crossClock = 0f;
            _stageRpm = spec.IdleRpm; _slipRpm = 0f;
            _shiftLock = 0f; _shiftMult = 1f; _shiftTimer = 0f;
            _launchMult = 1f; _launchTimer = 0f;
            _nitroCharge = spec.NitroStartCharge; _nitroLeft = 0f;
            _limiterLock = 0f; _prevAccel = 0f; _spin = 0f; _boost = 0f; _sinceLaunch = 0f;
            TimeSec = 0f; DistanceM = 0f; SpeedMs = 0f; AccelMs2 = 0f; Rpm = spec.IdleRpm; Gear = 1;
            Slipping = false; FalseStart = false; ReactionSec = 0f;
            LaunchResult = LaunchQuality.None; LastShift = ShiftQuality.None;
            ShiftCount = 0; PerfectShiftCount = 0; FinishTimeSec = 0f; TrapSpeedKmh = 0f;
            ZeroTo100Sec = 0f; TopSpeedKmh = 0f;
            ShiftEvents = 0; BackfireEvents = 0; BlowOffEvents = 0;
        }

        /// <summary>Geri sayimin "CIK" aninda bir kez cagrilir.</summary>
        public void SignalGo()
        {
            if (_go) return;
            _go = true;
            _goClock = 0f;
            if (_crossed) ReactionSec = -_crossClock;
        }

        public void Step(DragInput input)
        {
            if (_s == null || Phase == RacePhase.Finished) return;
            if (_go) _goClock += FixedDt;
            if (Phase == RacePhase.Staging) StepStaging(input);
            else StepRacing(input);
        }

        void StepStaging(DragInput input)
        {
            float target = input.Throttle ? _s.RedlineRpm * _s.StageMaxFraction : _s.IdleRpm;
            float rate = input.Throttle ? _s.StageRpmRisePerSec : _s.StageRpmFallPerSec;
            _stageRpm = MoveToward(_stageRpm, target, rate * FixedDt);
            Rpm = _stageRpm;
            // Turbo kalkis oncesi dolmaya baslar (anti-lag hissi)
            float bt = input.Throttle ? BoostTarget(_stageRpm) * 0.6f : 0f;
            _boost = MoveToward(_boost, bt, (_s.TurboBoostMax / Math.Max(0.05f, _s.TurboSpoolSec)) * FixedDt);

            if (input.LeftPressed) { BeginLaunch(false); return; }
            if (_go && _goClock >= _s.AutoLaunchAfterGoSec) BeginLaunch(true);
        }

        void BeginLaunch(bool forced)
        {
            float n = _stageRpm / _s.RedlineRpm;
            if (forced) { LaunchResult = LaunchQuality.Bog; _launchMult = _s.LaunchBogMult; }
            else if (n > _s.LaunchGoodMax) { LaunchResult = LaunchQuality.WheelSpin; _launchMult = _s.LaunchWheelSpinMult; _spin = 1f; }
            else if (n >= _s.LaunchPerfectMin && n <= _s.LaunchPerfectMax)
            {
                LaunchResult = LaunchQuality.Perfect;
                _launchMult = _s.LaunchPerfectMult;
                AddNitro(_s.NitroChargePerPerfect);
            }
            else if (n >= _s.LaunchGoodMin && n <= _s.LaunchGoodMax) { LaunchResult = LaunchQuality.Good; _launchMult = 1f; }
            else { LaunchResult = LaunchQuality.Bog; _launchMult = _s.LaunchBogMult; }
            _launchTimer = _s.LaunchBonusSec;
            _slipRpm = _stageRpm;
            _sinceLaunch = 0f;
            Phase = RacePhase.Racing;
        }

        float BoostTarget(float rpm)
        {
            if (_s.TurboBoostMax <= 0f) return 0f;
            float k = (rpm - _s.TurboOnsetRpm) / 2200f;
            k = k < 0f ? 0f : (k > 1f ? 1f : k);
            return _s.TurboBoostMax * k;
        }

        void StepRacing(DragInput input)
        {
            float dt = FixedDt;
            float ratio = _s.GearRatios[Gear - 1] * _s.FinalDrive;
            float wheelRpm = SpeedMs / _s.WheelRadiusM * 60f / TwoPi;
            float rpm = wheelRpm * ratio;
            // Kademeli debriyaj: kalkis devri 1.2 sn icinde tekerlek devrine birakilir
            _sinceLaunch += dt;
            float hold = _slipRpm * Math.Max(0f, 1f - _sinceLaunch / 1.2f);
            if (rpm < hold) rpm = hold;
            if (rpm < _s.IdleRpm) rpm = _s.IdleRpm;
            if (rpm > _s.RedlineRpm) rpm = _s.RedlineRpm;
            float shown = rpm * (1f + 0.22f * _spin);   // patinajda gorunen devir sicrar
            Rpm = shown > _s.RedlineRpm ? _s.RedlineRpm : shown;

            // Vites yukseltme
            if (input.ShiftPressed && Gear < _s.GearRatios.Length && _shiftLock <= 0f)
            {
                float nrm = rpm / _s.RedlineRpm;
                ShiftQuality q = EvaluateShift(nrm);
                LastShift = q;
                ShiftCount++;
                ShiftEvents++;
                if (nrm > 0.80f) BackfireEvents++;
                if (_boost > _s.TurboBoostMax * 0.35f && _s.TurboBoostMax > 0f) BlowOffEvents++;
                Gear++;
                _shiftLock = _s.ShiftTimeSec;
                _shiftTimer = _s.ShiftBonusSec;
                _boost *= 0.80f;
                _limiterLock = 0f;
                if (q == ShiftQuality.Perfect)
                {
                    _shiftMult = _s.PerfectShiftMult;
                    PerfectShiftCount++;
                    AddNitro(_s.NitroChargePerPerfect);
                }
                else if (q == ShiftQuality.Good) _shiftMult = 1f;
                else _shiftMult = _s.BadShiftMult;
                ratio = _s.GearRatios[Gear - 1] * _s.FinalDrive;
            }

            // Nitro (CIK sonrasi, tam doluysa)
            if (_go && input.LeftPressed && _nitroCharge >= 1f && _nitroLeft <= 0f)
            {
                _nitroLeft = _s.NitroDurationSec;
                _nitroCharge = 0f;
            }

            // Turbo dolumu
            float bTarget = _shiftLock > 0f ? 0f : BoostTarget(rpm);
            float spoolRate = _s.TurboBoostMax / Math.Max(0.05f, _s.TurboSpoolSec);
            _boost = MoveToward(_boost, bTarget, (bTarget > _boost ? spoolRate : spoolRate * 2.5f) * dt);

            // Devir kesici
            if (_limiterLock <= 0f && rpm >= _s.RedlineRpm - 1f && _shiftLock <= 0f && Gear < _s.GearRatios.Length + 1)
            {
                _limiterLock = _s.LimiterCutSec;
                BackfireEvents++;
            }

            // Cekis kuvveti
            float drive = 0f;
            bool spinning = false;
            if (_shiftLock > 0f)
            {
                _shiftLock -= dt;
                _spin = Math.Max(0f, _spin - dt * 2.2f);
            }
            else if (_limiterLock > 0f)
            {
                _limiterLock -= dt;
                _spin = Math.Max(0f, _spin - dt * 2.2f);
            }
            else
            {
                drive = Torque(rpm) * _s.TorqueScale * (1f + _boost) * ratio * _s.DrivetrainEfficiency / _s.WheelRadiusM;
                if (_shiftTimer > 0f) drive *= 1f + (_shiftMult - 1f) * Math.Min(1f, _shiftTimer / _s.ShiftBonusSec);
                float launchF = 1f;
                if (_launchTimer > 0f) launchF = 1f + (_launchMult - 1f) * Math.Min(1f, _launchTimer / _s.LaunchBonusSec);
                drive *= launchF;

                // Tutus limiti: statik yuk + agirlik transferi + yere basma
                float m = _s.MassKg;
                float down = 0.5f * AirDensity * _s.ClA * SpeedMs * SpeedMs;
                float transfer = m * _prevAccel * _s.CgHeightM / _s.WheelbaseM;
                float load;
                switch (_s.Drive)
                {
                    case DriveType.FWD: load = m * Gravity * (1f - _s.RearWeightShare) - transfer + down * 0.45f; break;
                    case DriveType.AWD: load = m * Gravity + down; break;
                    default: load = m * Gravity * _s.RearWeightShare + transfer + down * 0.55f; break;
                }
                if (load < m * Gravity * 0.2f) load = m * Gravity * 0.2f;
                float traction = _s.TireFriction * _grip * load * launchF;
                float kinetic = traction * (_s.TireKineticRatio + (1f - _s.TireKineticRatio) * (1f - _spin));
                if (drive > traction)
                {
                    spinning = true;
                    _spin = Math.Min(1f, _spin + dt * 3.5f * (drive / traction - 1f + 0.2f));
                    drive = kinetic;
                }
                else
                {
                    _spin = Math.Max(0f, _spin - dt * 2.2f);
                    if (drive > kinetic && _spin > 0f) drive = kinetic;
                }
            }
            Slipping = spinning || _spin > 0.25f;
            if (_shiftTimer > 0f) _shiftTimer -= dt;
            if (_launchTimer > 0f) _launchTimer -= dt;
            if (_nitroLeft > 0f)
            {
                drive += _s.NitroForceN;
                _nitroLeft -= dt;
                if (_nitroLeft < 0f) _nitroLeft = 0f;
            }

            // Fren (yalnizca kalkis ile CIK arasi)
            Braking = !_go && input.LeftHeld;
            if (Braking) drive = -_s.BrakeDecelMs2 * _s.MassKg;

            float resist = 0.5f * AirDensity * _s.CdA * SpeedMs * SpeedMs + _s.RollingResistance * _s.MassKg * Gravity;
            if (SpeedMs <= 0f && drive < resist) resist = Math.Max(0f, drive);
            float accel = (drive - resist) / _s.MassKg;
            float newSpeed = SpeedMs + accel * dt;
            if (newSpeed < 0f) { newSpeed = 0f; accel = -SpeedMs / dt; }
            AccelMs2 = accel;
            _prevAccel = accel > 0f ? accel : 0f;
            float prevKmh = SpeedMs * 3.6f;
            SpeedMs = newSpeed;
            float step = SpeedMs * dt;
            DistanceM += step;
            if (SpeedKmh > TopSpeedKmh) TopSpeedKmh = SpeedKmh;

            // Cizgi gecisi ve hatali kalkis
            if (!_crossed && DistanceM >= _s.StageGapM)
            {
                _crossed = true;
                if (_go) ReactionSec = _goClock;
                else FalseStart = true;
            }
            if (_crossed && !_go) _crossClock += dt;
            if (_go || _crossed) TimeSec += dt;
            if (ZeroTo100Sec <= 0f && prevKmh < 100f && SpeedKmh >= 100f && TimeSec > 0f)
            {
                float f = (100f - prevKmh) / Math.Max(1e-4f, SpeedKmh - prevKmh);
                ZeroTo100Sec = TimeSec - dt + f * dt;
            }

            // Bitis
            float finishAt = _s.StageGapM + _s.TrackLengthM;
            if (DistanceM >= finishAt)
            {
                float frac = step > 1e-6f ? (DistanceM - finishAt) / step : 0f;
                FinishTimeSec = TimeSec - frac * dt;
                TrapSpeedKmh = SpeedMs * 3.6f;
                Phase = RacePhase.Finished;
            }
        }

        public ShiftQuality EvaluateShift(float rpmNorm)
        {
            if (rpmNorm >= _s.ShiftPerfectMin && rpmNorm <= _s.ShiftPerfectMax) return ShiftQuality.Perfect;
            if (rpmNorm >= _s.ShiftGoodMin && rpmNorm <= _s.ShiftGoodMax) return ShiftQuality.Good;
            return rpmNorm < _s.ShiftGoodMin ? ShiftQuality.Early : ShiftQuality.Late;
        }

        public float Torque(float rpm)
        {
            float[] p = _s.RpmPoints;
            float[] t = _s.TorqueNm;
            int n = p.Length;
            if (rpm <= p[0]) return t[0];
            if (rpm >= p[n - 1]) return t[n - 1];
            for (int i = 1; i < n; i++)
            {
                if (rpm <= p[i])
                {
                    float k = (rpm - p[i - 1]) / (p[i] - p[i - 1]);
                    return t[i - 1] + (t[i] - t[i - 1]) * k;
                }
            }
            return t[n - 1];
        }

        void AddNitro(float amount) { _nitroCharge = Math.Min(1f, _nitroCharge + amount); }

        static float MoveToward(float cur, float target, float maxDelta)
        {
            if (Math.Abs(target - cur) <= maxDelta) return target;
            return cur + Math.Sign(target - cur) * maxDelta;
        }
    }

    /// <summary>Kusursuz surucu: hem kalibrasyon hem yapay zeka bu mantigi kullanir.</summary>
    public static class ReferenceDriver
    {
        /// <summary>CIK aninda mukemmel devirle kalkar, %89'da vites atar, nitro dolunca basar.</summary>
        public static float PerfectRunTime(DragCarSpec spec, float grip, float maxSec = 40f)
        {
            var sim = new DragSimulation();
            sim.Reset(spec, grip);
            float launchN = (spec.LaunchPerfectMin + spec.LaunchPerfectMax) * 0.5f;
            float shiftN = (spec.ShiftPerfectMin + spec.ShiftPerfectMax) * 0.5f;
            // Geri sayim: 3 sn devir hazirligi
            float t = 0f;
            bool launched = false;
            int guard = (int)(maxSec / DragSimulation.FixedDt) + 400;
            for (int i = 0; i < guard && sim.Phase != RacePhase.Finished; i++)
            {
                var inp = new DragInput();
                if (sim.Phase == RacePhase.Staging)
                {
                    inp.Throttle = sim.RpmNormalized < launchN;
                    if (t >= 3f && !sim.GoSignaled) sim.SignalGo();
                    if (sim.GoSignaled && !launched && sim.RpmNormalized >= spec.LaunchPerfectMin && sim.RpmNormalized <= spec.LaunchPerfectMax)
                    { inp.LeftPressed = true; launched = true; }
                }
                else
                {
                    inp.Throttle = true;
                    if (!sim.Shifting && sim.RpmNormalized >= shiftN && sim.Gear < sim.GearCount) inp.ShiftPressed = true;
                    if (sim.NitroCharge >= 1f && !sim.NitroActive) inp.LeftPressed = true;
                }
                sim.Step(inp);
                t += DragSimulation.FixedDt;
            }
            return sim.Phase == RacePhase.Finished ? sim.FinishTimeSec : 999f;
        }
    }
}
