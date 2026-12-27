// LR / Istanbul Sokak Yarislari - Cihaz ayarlari (PlayerPrefs). Profil verisinden ayridir.
using System;
using UnityEngine;

namespace LR.Game
{
    public static class GameSettings
    {
        public static string Language = "tr";
        public static int QualityLevel = 2;        // 0 DUSUK, 1 ORTA, 2 YUKSEK, 3 ULTRA
        public static int Fps = 60;                // 30 / 60 / 120
        public static bool Mph;
        public static bool Reflections = true;
        public static bool MotionBlur = true;
        public static bool Bloom = true;
        public static bool BatterySaver;
        public static int CameraShake = 2;         // 0 kapali, 1 az, 2 normal
        public static float Master = 0.9f, Music = 0.6f, Sfx = 0.85f, Engine = 1f, UiVol = 0.7f;
        public static bool Vibrate = true;
        public static bool MuteInBackground = true;
        public static bool FirstRun = true;

        public static event Action Changed;
        /// <summary>Yalniz ses duzeyleri degisti (kaydirici); grafik ayarlari yeniden kurulmaz.</summary>
        public static event Action AudioChanged;

        public static void Load()
        {
            FirstRun = PlayerPrefs.GetInt("lr.firstRun", 1) == 1;
            Language = PlayerPrefs.GetString("lr.lang", "");
            if (string.IsNullOrEmpty(Language)) Language = DetectLanguage();
            QualityLevel = PlayerPrefs.GetInt("lr.quality", DefaultQuality());
            Fps = PlayerPrefs.GetInt("lr.fps", 60);
            Mph = PlayerPrefs.GetInt("lr.mph", 0) == 1;
            Reflections = PlayerPrefs.GetInt("lr.refl", 1) == 1;
            MotionBlur = PlayerPrefs.GetInt("lr.blur", 1) == 1;
            Bloom = PlayerPrefs.GetInt("lr.bloom", 1) == 1;
            BatterySaver = PlayerPrefs.GetInt("lr.battery", 0) == 1;
            CameraShake = PlayerPrefs.GetInt("lr.shake", 2);
            Master = PlayerPrefs.GetFloat("lr.vol.master", 0.9f);
            Music = PlayerPrefs.GetFloat("lr.vol.music", 0.6f);
            Sfx = PlayerPrefs.GetFloat("lr.vol.sfx", 0.85f);
            Engine = PlayerPrefs.GetFloat("lr.vol.engine", 1f);
            UiVol = PlayerPrefs.GetFloat("lr.vol.ui", 0.7f);
            Vibrate = PlayerPrefs.GetInt("lr.vibrate", 1) == 1;
            MuteInBackground = PlayerPrefs.GetInt("lr.mutebg", 1) == 1;
            // bozuk/eski kayit degerleri gecerli araliga
            if (Array.IndexOf(Loc.Languages, Language) < 0) Language = DetectLanguage();
            QualityLevel = Mathf.Clamp(QualityLevel, 0, 3);
            if (Fps != 30 && Fps != 60 && Fps != 120) Fps = 60;
            CameraShake = Mathf.Clamp(CameraShake, 0, 2);
            Master = Clamp01(Master); Music = Clamp01(Music); Sfx = Clamp01(Sfx); Engine = Clamp01(Engine); UiVol = Clamp01(UiVol);
        }

        static float Clamp01(float v) { return float.IsNaN(v) ? 1f : Mathf.Clamp01(v); }

        public static void Save()
        {
            PlayerPrefs.SetInt("lr.firstRun", FirstRun ? 1 : 0);
            PlayerPrefs.SetString("lr.lang", Language);
            PlayerPrefs.SetInt("lr.quality", QualityLevel);
            PlayerPrefs.SetInt("lr.fps", Fps);
            PlayerPrefs.SetInt("lr.mph", Mph ? 1 : 0);
            PlayerPrefs.SetInt("lr.refl", Reflections ? 1 : 0);
            PlayerPrefs.SetInt("lr.blur", MotionBlur ? 1 : 0);
            PlayerPrefs.SetInt("lr.bloom", Bloom ? 1 : 0);
            PlayerPrefs.SetInt("lr.battery", BatterySaver ? 1 : 0);
            PlayerPrefs.SetInt("lr.shake", CameraShake);
            PlayerPrefs.SetFloat("lr.vol.master", Master);
            PlayerPrefs.SetFloat("lr.vol.music", Music);
            PlayerPrefs.SetFloat("lr.vol.sfx", Sfx);
            PlayerPrefs.SetFloat("lr.vol.engine", Engine);
            PlayerPrefs.SetFloat("lr.vol.ui", UiVol);
            PlayerPrefs.SetInt("lr.vibrate", Vibrate ? 1 : 0);
            PlayerPrefs.SetInt("lr.mutebg", MuteInBackground ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            QualityLevel = Mathf.Clamp(QualityLevel, 0, 3);
            int fps = Fps;
            if (fps != 30 && fps != 60 && fps != 120) fps = 60;
            Application.targetFrameRate = fps;
            QualitySettings.vSyncCount = 0;
            QualitySettings.pixelLightCount = QualityLevel == 0 ? 2 : (QualityLevel == 1 ? 4 : (QualityLevel == 2 ? 6 : 8));
            QualitySettings.shadows = QualityLevel == 0 ? ShadowQuality.Disable : (QualityLevel == 1 ? ShadowQuality.HardOnly : ShadowQuality.All);
            QualitySettings.shadowDistance = QualityLevel == 0 ? 0f : (QualityLevel == 1 ? 25f : 45f);
            QualitySettings.shadowCascades = QualityLevel >= 3 ? 2 : 1;
            QualitySettings.shadowResolution = QualityLevel >= 3 ? ShadowResolution.High : ShadowResolution.Medium;
            QualitySettings.antiAliasing = QualityLevel >= 2 ? 4 : (QualityLevel == 1 ? 2 : 0);
            QualitySettings.anisotropicFiltering = QualityLevel >= 2 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            QualitySettings.globalTextureMipmapLimit = QualityLevel == 0 ? 1 : 0;
            QualitySettings.lodBias = QualityLevel == 0 ? 0.7f : (QualityLevel == 1 ? 1f : 1.5f);
            QualitySettings.realtimeReflectionProbes = QualityLevel >= 1;
            QualitySettings.softParticles = false;
            AudioListener.volume = Master;
            KeepAwake(_awake);
            if (Changed != null) Changed();
        }

        static bool _awake;
        /// <summary>Ekran yalnizca yaris akisinda hep acik kalir; menulerde telefonun kendi kapanma suresi gecerlidir.</summary>
        public static void KeepAwake(bool on)
        {
            _awake = on;
            Screen.sleepTimeout = on ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        /// <summary>Ses duzeylerini uygular (ana ses + dinleyiciler: muzik, efekt, arayuz, motor katmanlari).</summary>
        public static void ApplyAudio()
        {
            AudioListener.volume = Clamp01(Master);
            if (AudioChanged != null) AudioChanged();
        }

        public static float SpeedValue(float kmh) { return Mph ? kmh * 0.621371f : kmh; }
        public static string SpeedUnitKey { get { return Mph ? "unit.mph" : "unit.kmh"; } }

        static int DefaultQuality()
        {
            int mem = SystemInfo.systemMemorySize;
            int gmem = SystemInfo.graphicsMemorySize;
            if (mem >= 7000 && gmem >= 2000) return 2;
            if (mem >= 4000) return 1;
            return 0;
        }

        static string DetectLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Spanish: return "es";
                default: return "en";   // desteklenmeyen dillerde Ingilizce
            }
        }
    }
}
