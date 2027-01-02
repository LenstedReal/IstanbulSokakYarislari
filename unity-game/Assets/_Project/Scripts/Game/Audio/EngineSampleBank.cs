// LR / Istanbul Sokak Yarislari - Kayitli motor sesi bankasi + arac -> motor tipi eslemesi.
// Klasor: Resources/Audio/Engine/<tip>/  (tip: i4_turbo, v6_turbo, v8, v10)
// Dongu dosyalari: onload_/offload_ + vlow, low, lowmid, mid, midhigh, high, top; idle, limiter (her biri istege bagli).
// Ayrintilar: Resources/Audio/README_SESLER.txt
using System.Collections.Generic;
using UnityEngine;

namespace LR.Game
{
    public static class EngineTypes
    {
        public const string I4Turbo = "i4_turbo";
        public const string V6Turbo = "v6_turbo";
        public const string V8 = "v8";
        public const string V10 = "v10";

        // arac kimligi -> motor sesi tipi
        static readonly Dictionary<string, string> _byCar = new Dictionary<string, string>
        {
            { "ada_rs", I4Turbo },
            { "sarnic_16", I4Turbo },
            { "kordon_6", V6Turbo },
            { "volkan_8", V8 },
            { "simsek_r", V10 },
            { "yakamoz_gt", V8 },
            // B sinifi: 4 silindir turbo (bozkurt_x haric)
            { "kivilcim_88", I4Turbo },
            { "yildirim_hb", I4Turbo },
            { "doruk_20t", I4Turbo },
            { "zumrut_r", I4Turbo },
            { "yanki_q", I4Turbo },
            { "bozkurt_x", V6Turbo },
            // A sinifi
            { "koray_v8", V8 },
            { "tufan_k8", V8 },
            { "safak_v10", V10 },
            { "pars_400", V8 },      // CarTuning: 4.4 V8 (6 silindir sesi caliyordu)
            { "ayaz_gt", V6Turbo },
            { "ruzgar_s", V8 },      // CarTuning: 5.0 V8 atmosferik
            // S sinifi
            { "alaz_x1", V8 },
            { "kuzgun_s9", V10 },
            { "poyraz_zr", V8 },   // CarTuning: hibrit turbo V8
        };

        /// <summary>Arac icin motor tipi. Tabloda yoksa silindir sayisina gore tahmin edilir.</summary>
        public static string ForCar(string carId, int cylinders)
        {
            string t;
            if (!string.IsNullOrEmpty(carId) && _byCar.TryGetValue(carId, out t)) return t;
            if (cylinders <= 4) return I4Turbo;
            if (cylinders <= 6) return V6Turbo;
            if (cylinders <= 8) return V8;
            return V10;
        }

        public static bool IsTurbo(string type) { return type == I4Turbo || type == V6Turbo; }
    }

    /// <summary>Bir motor tipinin kayitli dongu klipleri. Klipler tum araclar arasinda paylasilir.</summary>
    public sealed class EngineSampleBank
    {
        // her bandin kaydedildigi sabit devir (pitch bu degere gore olceklenir)
        // bantlar sik tutulur: komsu kayitlar arasi en cok 1.6 kat, yani hicbir kayit kendi devrinden fazla uzaga cekilmez
        public const float RefIdle = 900f, RefLimiter = 7000f;
        public static readonly float[] BandRpm = { 1575f, 2500f, 3500f, 4500f, 5600f, 7000f, 8820f };
        public static readonly string[] BandName = { "vlow", "low", "lowmid", "mid", "midhigh", "high", "top" };

        public readonly string Type;
        public readonly AudioClip[] On = new AudioClip[BandRpm.Length];    // gaz acik
        public readonly AudioClip[] Off = new AudioClip[BandRpm.Length];   // gaz kapali
        public AudioClip Idle, Limiter;
        // tipe ozel (yoksa Sfx klasorundeki ortak dosya kullanilir)
        public AudioClip TurboSpool;
        public AudioClip[] BlowOff, Backfire;

        static readonly Dictionary<string, EngineSampleBank> _cache = new Dictionary<string, EngineSampleBank>();

        EngineSampleBank(string type) { Type = type; }

        public bool HasOn { get { return Any(On); } }
        public bool HasOff { get { return Any(Off); } }
        static bool Any(AudioClip[] a) { for (int i = 0; i < a.Length; i++) if (a[i] != null) return true; return false; }
        /// <summary>En az bir motor dongusu varsa kayitli motor sesi kullanilir.</summary>
        public bool HasLoops { get { return HasOn || HasOff || Idle != null; } }

        public static EngineSampleBank Get(string type)
        {
            if (string.IsNullOrEmpty(type)) return null;
            EngineSampleBank b;
            if (_cache.TryGetValue(type, out b)) return b;
            b = new EngineSampleBank(type);
            string dir = SampleLib.EngineDir + type + "/";
            for (int i = 0; i < BandRpm.Length; i++)
            {
                b.On[i] = SampleLib.Load(dir + "onload_" + BandName[i]);
                b.Off[i] = SampleLib.Load(dir + "offload_" + BandName[i]);
            }
            b.Idle = SampleLib.Load(dir + "idle");
            b.Limiter = SampleLib.Load(dir + "limiter");
            b.TurboSpool = SampleLib.Load(dir + "turbo_spool");
            if (b.TurboSpool == null) b.TurboSpool = SampleLib.Load(SampleLib.SfxDir + "turbo_spool");
            b.BlowOff = SampleLib.Variants(dir + "blowoff");
            if (b.BlowOff.Length == 0) b.BlowOff = SampleLib.Variants(SampleLib.SfxDir + "blowoff");
            b.Backfire = SampleLib.Numbered(dir + "backfire_");
            if (b.Backfire.Length == 0) b.Backfire = SampleLib.Numbered(SampleLib.SfxDir + "backfire_");
            _cache[type] = b;
            return b;
        }
    }
}
