// LR / Istanbul Sokak Yarislari
// Her aracin fiziksel karakteri + katalog surelerine birebir kalibrasyon.
// Kalibrasyon: "kusursuz surucu" ile 400 m suresi, aracin yukseltme ilerlemesine gore
// StockSec..MaxSec arasindaki hedefe esitlenir (ikili arama, deterministik).
using System;
using System.Collections.Generic;
using LR.SharedPhysics;

namespace LR.Economy
{
    public sealed class CarPhysicsProfile
    {
        public string Id;
        public float MassKg, PeakTorqueNm, RedlineRpm, TopSpeedKmh, Friction, CdA, ClA, RearShare, TurboBoost;
        public DriveType Drive;
        public int Gears, Cylinders;
        public int CurveShape;   // 0 atmosferik yuksek devir, 1 turbo duz tork, 2 V8 kas (alt devir)
        public string EngineLabel;
    }

    public static class CarTuning
    {
        static readonly Dictionary<string, CarPhysicsProfile> Profiles = new Dictionary<string, CarPhysicsProfile>();
        static readonly Dictionary<string, DragCarSpec> Cache = new Dictionary<string, DragCarSpec>();

        static void P(string id, float mass, float tq, float red, float vmax, DriveType d, int gears, int cyl, int shape, float turbo, float mu, float cda, float cla, float rear, string label)
        {
            Profiles[id] = new CarPhysicsProfile
            {
                Id = id, MassKg = mass, PeakTorqueNm = tq, RedlineRpm = red, TopSpeedKmh = vmax, Drive = d, Gears = gears, Cylinders = cyl,
                CurveShape = shape, TurboBoost = turbo, Friction = mu, CdA = cda, ClA = cla, RearShare = rear, EngineLabel = label
            };
        }

        static CarTuning()
        {
            //  id            kutle  tork  devir  vmax  cekis           vites sil sekil turbo  mu    CdA   ClA   arka  motor
            P("ada_rs", 1180, 350, 7450, 252, DriveType.FWD, 6, 4, 1, 0.17f, 1.71f, 0.65f, 0.16f, 0.41f, "1.6 I4 Turbo");
            P("sarnic_16", 1120, 295, 7600, 248, DriveType.RWD, 5, 4, 1, 0.19f, 1.63f, 0.69f, 0.1f, 0.49f, "1.8 I4 Turbo");
            P("kordon_6", 1690, 670, 7280, 293, DriveType.AWD, 7, 6, 1, 0.23f, 1.78f, 0.71f, 0.22f, 0.53f, "3.0 V6 Turbo");
            P("volkan_8", 1560, 785, 6950, 320, DriveType.RWD, 6, 8, 2, 0.0f, 1.86f, 0.65f, 0.33f, 0.55f, "5.7 V8");
            P("simsek_r", 1390, 782, 9100, 358, DriveType.AWD, 7, 10, 0, 0.0f, 1.94f, 0.6f, 0.66f, 0.59f, "5.0 V10");
            P("yakamoz_gt", 1520, 810, 8050, 340, DriveType.AWD, 8, 8, 1, 0.19f, 1.89f, 0.61f, 0.42f, 0.54f, "4.0 V8 Turbo");
            P("alaz_x1",     1520, 820, 8200, 345, DriveType.AWD, 6, 8, 2, 0.20f, 1.95f, 0.66f, 0.55f, 0.58f, "4.0 V8 Çift Turbo");
            P("kuzgun_s9",   1480, 760, 8900, 350, DriveType.AWD, 7, 10, 0, 0.00f, 1.90f, 0.62f, 0.45f, 0.57f, "5.2 V10 Atmosferik");
            P("poyraz_zr",   1450, 800, 8500, 355, DriveType.AWD, 7, 8, 1, 0.25f, 1.95f, 0.58f, 0.70f, 0.58f, "4.0 V8 Hibrit Turbo");
            P("safak_v10",   1500, 600, 8700, 325, DriveType.AWD, 7, 10, 0, 0.00f, 1.85f, 0.64f, 0.50f, 0.58f, "5.2 V10 Atmosferik");
            P("tufan_k8",    1680, 830, 6800, 310, DriveType.RWD, 6, 8, 2, 0.00f, 1.75f, 0.72f, 0.20f, 0.53f, "6.2 V8 Kompresör");
            P("pars_400",    1850, 850, 6900, 305, DriveType.AWD, 8, 8, 1, 0.22f, 1.80f, 0.68f, 0.15f, 0.52f, "4.4 V8 Çift Turbo");
            P("ayaz_gt",     1550, 620, 7200, 300, DriveType.RWD, 6, 6, 1, 0.25f, 1.80f, 0.64f, 0.25f, 0.54f, "3.0 Sıralı 6 Turbo");
            P("kivilcim_88", 1250, 380, 7200, 250, DriveType.RWD, 5, 4, 1, 0.30f, 1.60f, 0.66f, 0.05f, 0.52f, "2.0 Sıralı 4 Turbo");
            P("yildirim_hb", 1320, 420, 6800, 255, DriveType.FWD, 6, 4, 1, 0.30f, 1.65f, 0.68f, 0.10f, 0.40f, "2.0 Sıralı 4 Turbo");
            P("doruk_20t",   1380, 440, 6800, 260, DriveType.FWD, 6, 4, 1, 0.28f, 1.65f, 0.64f, 0.10f, 0.41f, "2.0 Sıralı 4 Turbo");
            P("zumrut_r",    1500, 480, 7000, 265, DriveType.AWD, 6, 5, 1, 0.28f, 1.70f, 0.66f, 0.15f, 0.48f, "2.5 Sıralı 5 Turbo");
            P("koray_v8",    1720, 760, 7200, 300, DriveType.RWD, 6, 8, 2, 0.00f, 1.75f, 0.74f, 0.15f, 0.52f, "6.4 V8 Atmosferik");
            P("yanki_q",     1450, 470, 6900, 260, DriveType.AWD, 7, 4, 1, 0.28f, 1.70f, 0.64f, 0.10f, 0.47f, "2.0 Sıralı 4 Turbo");
            P("ruzgar_s",    1350, 600, 7600, 305, DriveType.RWD, 6, 8, 0, 0.00f, 1.80f, 0.70f, 0.20f, 0.55f, "5.0 V8 Atmosferik");
            P("bozkurt_x",   2050, 780, 6600, 280, DriveType.AWD, 8, 6, 1, 0.25f, 1.80f, 0.85f, 0.05f, 0.50f, "3.0 V6 Çift Turbo");
        }

        public static CarPhysicsProfile Profile(string id)
        {
            CarPhysicsProfile p;
            return Profiles.TryGetValue(id, out p) ? p : Profiles["kivilcim_88"];
        }

        static readonly float[] ShapeNA = { 0.55f, 0.70f, 0.82f, 0.93f, 1.00f, 0.97f, 0.82f };
        static readonly float[] ShapeTurbo = { 0.45f, 0.80f, 1.00f, 1.00f, 0.97f, 0.88f, 0.72f };
        static readonly float[] ShapeMuscle = { 0.70f, 0.90f, 1.00f, 0.98f, 0.92f, 0.83f, 0.70f };

        static DragCarSpec BaseSpec(CarPhysicsProfile p)
        {
            var s = new DragCarSpec();
            s.MassKg = p.MassKg;
            s.RedlineRpm = p.RedlineRpm;
            s.Drive = p.Drive;
            s.RearWeightShare = p.RearShare;
            s.CdA = p.CdA; s.ClA = p.ClA;
            s.TireFriction = p.Friction;
            s.TurboBoostMax = p.TurboBoost;
            s.Cylinders = p.Cylinders;
            s.IdleRpm = 950f;
            float[] shape = p.CurveShape == 0 ? ShapeNA : (p.CurveShape == 1 ? ShapeTurbo : ShapeMuscle);
            s.RpmPoints = new float[7];
            s.TorqueNm = new float[7];
            for (int i = 0; i < 7; i++)
            {
                s.RpmPoints[i] = 1000f + (p.RedlineRpm - 1000f) * i / 6f;
                s.TorqueNm[i] = p.PeakTorqueNm * shape[i];
            }
            // Geometrik vites dizisi
            int n = p.Gears;
            float g1 = n >= 8 ? 4.70f : (n == 7 ? 3.90f : (n == 6 ? 3.30f : 3.10f));
            float gn = n >= 7 ? 0.66f : 0.82f;
            s.GearRatios = new float[n];
            for (int i = 0; i < n; i++)
            {
                float k = n == 1 ? 0f : i / (float)(n - 1);
                s.GearRatios[i] = (float)(g1 * Math.Pow(gn / g1, Math.Pow(k, 0.88)));
            }
            float wOmega = p.RedlineRpm * 6.2831855f / 60f;
            s.FinalDrive = wOmega * s.WheelRadiusM / (p.TopSpeedKmh / 3.6f * s.GearRatios[n - 1]);
            s.NitroForceN = p.MassKg * 2.6f;                 // denge: 3.4 -> 2.6 (nitro kalkis/vitesi gereksiz kilmasin)
            s.NitroChargePerPerfect = 1.25f / n;            // vites sayisindan bagimsiz nitro dolumu
            if (p.Drive == DriveType.FWD) s.RearWeightShare = 0.38f;   // onden cekis: on aks yuku %62
            return s;
        }

        /// <summary>Katalog suresi hedefi: ilerleme 0 = StockSec, 1 = MaxSec.</summary>
        public static float TargetTime(CarInfo car, float progress01)
        {
            progress01 = progress01 < 0f ? 0f : (progress01 > 1f ? 1f : progress01);
            return car.StockSec + (car.MaxSec - car.StockSec) * progress01;
        }

        /// <summary>Kalibre edilmis spec. Ayni arac + ilerleme icin onbellekten doner (klon).</summary>
        public static DragCarSpec Build(string carId, int[] levels, int[] pro)
        {
            var car = VehicleCatalog.Get(carId) ?? VehicleCatalog.Get("kivilcim_88");
            float prog = UpgradeMath.Progress(levels, pro);
            float tq, grip, nitro, drag;
            UpgradeMath.PhysicsMultipliers(levels, pro, out tq, out grip, out nitro, out drag);
            var s = BuildForProgress(car, prog, nitro, drag).Clone();
            PartEffects(s, levels, pro);
            return s;
        }

        /// <summary>Takili Pro ayarlarla (0 yok, 1 A kalkis, 2 B denge, 3 C son hiz) birlikte arac ayari.</summary>
        public static DragCarSpec Build(string carId, int[] levels, int[] pro, int[] sel)
        {
            var s = Build(carId, levels, pro);
            if (sel != null) ProEffects(s, sel);
            return s;
        }

        /// <summary>
        /// Pro ayar gucu artirmaz, karakteri degistirir: A kalkisi ve kisa mesafeyi, C son hizi ve uzun mesafeyi one alir;
        /// B sayilari degistirmez, yesil vites alanini genisletir. PR ucunde de aynidir.
        /// </summary>
        static void ProEffects(DragCarSpec s, int[] sel)
        {
            for (int p = 0; p < UpgradeMath.PartCount && p < sel.Length; p++)
            {
                int v = sel[p];
                if (v == 2) { s.ShiftWindowSec += 0.006f; continue; }
                if (v != 1 && v != 3) continue;
                float d = v == 1 ? 1f : -1f;                 // +1 kalkis, -1 son hiz
                switch ((Part)p)
                {
                    case Part.Motor:                         // tork egrisi alta ya da uste yatar; denge noktasi yarisin gectigi devir
                    {
                        float lo = s.RpmPoints[0], hi = s.RpmPoints[s.RpmPoints.Length - 1];
                        for (int i = 0; i < s.TorqueNm.Length; i++)
                            s.TorqueNm[i] *= 1f + d * 0.10f * (0.81f - (s.RpmPoints[i] - lo) / Math.Max(1f, hi - lo));
                        break;
                    }
                    case Part.Aktarma: s.FinalDrive *= 1f + d * 0.012f; break;
                    case Part.Turbo: s.TurboSpoolSec *= 1f - d * 0.40f; s.TurboBoostMax *= 1f - d * 0.03f; break;
                    case Part.Nitro: s.NitroForceN *= 1f + d * 0.20f; s.NitroDurationSec *= 1f / (1f + d * 0.20f); break;
                    case Part.Lastik: s.TireFriction *= 1f + d * 0.02f; s.RollingResistance *= 1f + d * 0.30f; break;
                    case Part.Suspansiyon: s.LaunchPerfectMult += d * 0.035f; s.CdA *= 1f + d * 0.02f; break;
                    case Part.Fren: s.LaunchBonusSec *= 1f + d * 0.10f; s.MassKg *= 1f + d * 0.002f; break;
                    case Part.Aerodinamik: s.ClA *= 1f + d * 0.40f; s.CdA *= 1f + d * 0.075f; break;
                }
            }
        }

        /// <summary>
        /// Lastik, suspansiyon ve frenin kendine ozgu etkisi. Kuru pistte kusursuz surusun suresini degistirmez
        /// (katalog kalibrasyonu korunur): lastik islak pist kaybini, suspansiyon kalkis penceresini, fren hatali devirle
        /// kalkisin cezasini ve cizgi oncesi durma mesafesini iyilestirir.
        /// </summary>
        static void PartEffects(DragCarSpec s, int[] levels, int[] pro)
        {
            float tire = UpgradeMath.PartLevel01(levels, pro, Part.Lastik);
            float susp = UpgradeMath.PartLevel01(levels, pro, Part.Suspansiyon);
            float brake = UpgradeMath.PartLevel01(levels, pro, Part.Fren);
            s.TrackGripInfluence *= 1f - 0.35f * tire;
            float w = 0.03f * susp;
            s.LaunchPerfectMin -= w; s.LaunchPerfectMax += w;
            s.LaunchGoodMin -= w; s.LaunchGoodMax += w;
            s.LaunchWheelSpinMult += 0.10f * brake;
            s.LaunchBogMult += 0.07f * brake;
            s.BrakeDecelMs2 += 4f * brake;          // yesilden once cizgiye yuruyen arac daha cabuk durur
        }

        public static DragCarSpec BuildForProgress(CarInfo car, float prog, float nitroMult = 1f, float dragMult = 1f)
        {
            int bucket = (int)Math.Round(prog * 200f);
            string key = car.Id + ":" + bucket + ":" + Math.Round(nitroMult, 2) + ":" + Math.Round(dragMult, 2);
            DragCarSpec cached;
            if (Cache.TryGetValue(key, out cached)) return cached;

            var p = Profile(car.Id);
            var s = BaseSpec(p);
            s.NitroForceN *= nitroMult;
            s.CdA *= dragMult;
            float baseMu = s.TireFriction;
            float muCap = 1.45f + 0.30f * (bucket / 200f);   // lastik siniri yukseltmeyle 1.45 -> 1.75
            float target = TargetTime(car, bucket / 200f);
            float lo = 0.15f, hi = 2.4f;
            for (int it = 0; it < 36; it++)
            {
                float mid = (lo + hi) * 0.5f;
                Apply(s, mid, baseMu, muCap);
                float t = ReferenceDriver.PerfectRunTime(s, 1f);
                if (t > target) lo = mid; else hi = mid;
            }
            // Vites sayisi gibi kesikli etkiler yuzunden ince tarama: hedefe en yakin deger
            float best = hi, bestErr = float.MaxValue;
            for (int k = 0; k <= 40; k++)
            {
                float x = hi * (0.85f + 0.30f * k / 40f);
                Apply(s, x, baseMu, muCap);
                float err = Math.Abs(ReferenceDriver.PerfectRunTime(s, 1f) - target);
                if (err < bestErr) { bestErr = err; best = x; }
            }
            Apply(s, best, baseMu, muCap);
            Cache[key] = s;
            return s;
        }

        static void Apply(DragCarSpec s, float power, float baseMu, float muCap)
        {
            s.TorqueScale = power;
            // Lastik yukseltmesi tutusu artirir ama fiziksel sinir: sokak/yari slick lastik mu <= 1.45
            float mu = baseMu * (0.82f + 0.12f * Math.Min(power, 1.5f));
            s.TireFriction = mu > muCap ? muCap : mu;
        }

        /// <summary>Gorunur istatistikler (garaj paneli). Kusursuz surus simulasyonundan.</summary>
        public static void Stats(DragCarSpec s, out float t400, out float zeroTo100, out float topKmh, out float hp)
        {
            var sim = new DragSimulation();
            sim.Reset(s, 1f);
            t400 = ReferenceDriver.PerfectRunTime(s, 1f);
            // 0-100 ve son hiz icin ayni kusursuz surus tekrar
            float launchN = (s.LaunchPerfectMin + s.LaunchPerfectMax) * 0.5f, shiftN = (s.ShiftPerfectMin + s.ShiftPerfectMax) * 0.5f;
            float t = 0f; bool launched = false;
            for (int i = 0; i < 4000 && sim.Phase != RacePhase.Finished; i++)
            {
                var inp = new DragInput();
                if (sim.Phase == RacePhase.Staging)
                {
                    inp.Throttle = sim.RpmNormalized < launchN;
                    if (t >= 3f && !sim.GoSignaled) sim.SignalGo();
                    if (sim.GoSignaled && !launched && sim.RpmNormalized >= s.LaunchPerfectMin) { inp.LeftPressed = true; launched = true; }
                }
                else
                {
                    inp.Throttle = true;
                    if (!sim.Shifting && sim.RpmNormalized >= shiftN && sim.Gear < sim.GearCount) inp.ShiftPressed = true;
                }
                sim.Step(inp); t += DragSimulation.FixedDt;
            }
            zeroTo100 = sim.ZeroTo100Sec;
            float omega = s.RedlineRpm * 6.2831855f / 60f;
            topKmh = omega * s.WheelRadiusM / (s.GearRatios[s.GearRatios.Length - 1] * s.FinalDrive) * 3.6f;
            float nm;
            Peak(s, out hp, out nm);
        }

        /// <summary>Tepe guc (beygir) ve tork (Nm): turbo dahil. Garaj, yukseltme ve bahis ekrani ayni degeri gosterir.</summary>
        public static void Peak(DragCarSpec s, out float hp, out float nm)
        {
            float r1, r2;
            Peak(s, out hp, out nm, out r1, out r2);
        }

        /// <summary>Tepe guc ve tork, olustuklari devirle birlikte (dev/dk).</summary>
        public static void Peak(DragCarSpec s, out float hp, out float nm, out float hpRpm, out float nmRpm)
        {
            float kw = 0f; nm = 0f; hpRpm = 0f; nmRpm = 0f;
            for (int i = 0; i < s.TorqueNm.Length; i++)
            {
                float t = s.TorqueNm[i] * s.TorqueScale * (1f + s.TurboBoostMax);
                if (t > nm) { nm = t; nmRpm = s.RpmPoints[i]; }
                float k = t * s.RpmPoints[i] / 9549f;
                if (k > kw) { kw = k; hpRpm = s.RpmPoints[i]; }
            }
            hp = kw * 1.341f;
        }
    }
}
