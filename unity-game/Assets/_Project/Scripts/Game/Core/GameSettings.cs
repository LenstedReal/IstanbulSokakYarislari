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
        public static bool MotionBlur;          // istege bagli: varsayilan kapali
        public static bool Bloom = true;
        public static bool BatterySaver;
        public static int CameraShake = 1;         // 0 kapali, 1 az, 2 normal
        public static float Master = 0.9f, Music = 0.6f, Sfx = 0.85f, Engine = 1f, UiVol = 0.7f;
        public static bool Vibrate = true;
        public static bool MuteInBackground = true;
        public static bool FirstRun = true;
        public static bool SwapPedals, BigPedals;      // sol elli dizilim, buyuk pedal
        public static bool AskLanguage;         // cihaz dili oyunda yok: bir kez sorulur
        public static bool LanguageChosen;      // ilk acilista dil ekrani bir kez sorulur

        public static event Action Changed;
        /// <summary>Yalniz ses duzeyleri degisti (kaydirici); grafik ayarlari yeniden kurulmaz.</summary>
        public static event Action AudioChanged;

        public static void Load()
        {
            FirstRun = PlayerPrefs.GetInt("lr.firstRun", 1) == 1;
            Language = PlayerPrefs.GetString("lr.lang", "");
            LanguageChosen = !string.IsNullOrEmpty(Language);
            if (string.IsNullOrEmpty(Language))
            {
                Language = DetectLanguage();
                var dev = Application.systemLanguage;      // oyuncu elle secmedikce oyun hep cihazin dilini izler
                AskLanguage = !(dev == SystemLanguage.Turkish || dev == SystemLanguage.English || dev == SystemLanguage.German || dev == SystemLanguage.Spanish);
            }
            QualityLevel = PlayerPrefs.GetInt("lr.quality", DefaultQuality());
            Fps = PlayerPrefs.GetInt("lr.fps", 60);
            Mph = PlayerPrefs.GetInt("lr.mph", 0) == 1;
            Reflections = PlayerPrefs.GetInt("lr.refl", 1) == 1;
            MotionBlur = PlayerPrefs.GetInt("lr.blur2", 0) == 1;
            Bloom = PlayerPrefs.GetInt("lr.bloom", 1) == 1;
            BatterySaver = PlayerPrefs.GetInt("lr.battery", 0) == 1;
            CameraShake = PlayerPrefs.GetInt("lr.shake2", 1);
            SwapPedals = PlayerPrefs.GetInt("lr.swap", 0) == 1;
            BigPedals = PlayerPrefs.GetInt("lr.bigpedal", 0) == 1;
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
            if (LanguageChosen) PlayerPrefs.SetString("lr.lang", Language);
            PlayerPrefs.SetInt("lr.quality", QualityLevel);
            PlayerPrefs.SetInt("lr.fps", Fps);
            PlayerPrefs.SetInt("lr.mph", Mph ? 1 : 0);
            PlayerPrefs.SetInt("lr.refl", Reflections ? 1 : 0);
            PlayerPrefs.SetInt("lr.blur2", MotionBlur ? 1 : 0);
            PlayerPrefs.SetInt("lr.bloom", Bloom ? 1 : 0);
            PlayerPrefs.SetInt("lr.battery", BatterySaver ? 1 : 0);
            PlayerPrefs.SetInt("lr.shake2", CameraShake);
            PlayerPrefs.SetInt("lr.swap", SwapPedals ? 1 : 0);
            PlayerPrefs.SetInt("lr.bigpedal", BigPedals ? 1 : 0);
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
            ApplyResolution();
            AudioListener.volume = Master;
            KeepAwake(_awake);
            if (Changed != null) Changed();
        }

        /// <summary>Butun ayarlar fabrika degerine doner (dil ve oyun ilerlemesi degismez).</summary>
        public static void Defaults()
        {
            QualityLevel = DefaultQuality(); Fps = 60; Mph = false; Reflections = true; MotionBlur = false; Bloom = true; BatterySaver = false; CameraShake = 1;
            SwapPedals = false; BigPedals = false;
            Master = 0.9f; Music = 0.6f; Sfx = 0.85f; Engine = 1f; UiVol = 0.7f; Vibrate = true; MuteInBackground = true;
            Apply(); ApplyAudio(); Save();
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

        /// <summary>Bellegi az ya da ekran karti cok eski cihaz: hafif acilis filmi ve dusuk varsayilan grafik.</summary>
        public static bool WeakDevice
        {
            get { return SystemInfo.systemMemorySize < 3500 || SystemInfo.graphicsShaderLevel < 35 || SystemInfo.maxTextureSize < 8192; }
        }

        static int _autoCap;   // takilma bekcisinin siniri (0 = yok)
        public static void SetAutoCap(int lines)
        {
            if (lines == _autoCap) return;
            _autoCap = lines;
            ApplyResolution();
        }

        static int _nativeW, _nativeH, _appliedH;
        /// <summary>Cizim cozunurlugu: DUSUK 720, ORTA 1080 satirla sinirlanir; YUKSEK ve ULTRA ekranin kendi cozunurlugudur.
        /// Ekran orani hic degismez, yalniz cizilen nokta sayisi azalir.</summary>
        static void ApplyResolution()
        {
            if (!Application.isMobilePlatform) return;
            if (_nativeH == 0)
            {
                if (Screen.width <= Screen.height) return;   // yatay konuma henuz gecilmedi: sonraki uygulamada olculur
                _nativeW = Screen.width; _nativeH = Screen.height;
                _appliedH = _nativeH;
            }
            int cap = QualityLevel == 0 ? 720 : (QualityLevel == 1 ? 1080 : _nativeH);
            if (_autoCap > 0) cap = Mathf.Min(cap, _autoCap);
            int h = Mathf.Min(cap, _nativeH);
            if (h == _appliedH) return;
            _appliedH = h;
            int w = Mathf.RoundToInt(_nativeW * (h / (float)_nativeH) * 0.5f) * 2;
            Screen.SetResolution(w, h, true);
        }

        static int DefaultQuality()
        {
            if (WeakDevice) return 0;
            int mem = SystemInfo.systemMemorySize;
            int gmem = SystemInfo.graphicsMemorySize;
            if (mem >= 7000 && gmem >= 2000) return 2;
            if (mem >= 4000) return 1;
            return 0;
        }

        static string DetectLanguage()
        {
            switch (Application.systemLanguage)      // cihazin dili; ayarlardan her zaman degistirilir
            {
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Spanish: return "es";
                default: return "en";
            }
        }
    }
}
