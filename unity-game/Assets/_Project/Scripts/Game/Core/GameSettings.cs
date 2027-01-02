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
        /// <summary>Grafik: 0 asiri puruzsuz (en yuksek akicilik), 1 dengeli, 2 HDR (her sey acik).</summary>
        public static int Preset = 1;
        /// <summary>Parlama, yansima ve hiz bulanikliginin gucu: 0 kapali, 1 az, 2 tam.</summary>
        public static int Fx = 1;
        public static float FxAmount { get { return Fx <= 0 ? 0f : (Fx == 1 ? 0.6f : 1f); } }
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
            Preset = PlayerPrefs.GetInt("lr.preset", DefaultPreset());
            Fx = PlayerPrefs.GetInt("lr.fx", 1);
            Fps = PlayerPrefs.GetInt("lr.fps2", DefaultFps());
            Mph = PlayerPrefs.GetInt("lr.mph", 0) == 1;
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
            Preset = Mathf.Clamp(Preset, 0, 2); Fx = Mathf.Clamp(Fx, 0, 2);
            if (Preset == 2 && !StrongDevice) Preset = 1;
            if (Fps != 60 && Fps != 90 && Fps != 120) Fps = 60;
            if (Fps == 120 && MaxHz < 118) Fps = MaxHz >= 88 ? 90 : 60;
            if (Fps == 90 && MaxHz < 88) Fps = 60;
            Derive();
            CameraShake = Mathf.Clamp(CameraShake, 0, 2);
            Master = Clamp01(Master); Music = Clamp01(Music); Sfx = Clamp01(Sfx); Engine = Clamp01(Engine); UiVol = Clamp01(UiVol);
        }

        static float Clamp01(float v) { return float.IsNaN(v) ? 1f : Mathf.Clamp01(v); }

        public static void Save()
        {
            PlayerPrefs.SetInt("lr.firstRun", FirstRun ? 1 : 0);
            if (LanguageChosen) PlayerPrefs.SetString("lr.lang", Language);
            PlayerPrefs.SetInt("lr.preset", Preset);
            PlayerPrefs.SetInt("lr.fx", Fx);
            PlayerPrefs.SetInt("lr.fps2", Fps);
            PlayerPrefs.SetInt("lr.mph", Mph ? 1 : 0);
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
            Derive();
            Application.targetFrameRate = Fps;
            QualitySettings.vSyncCount = 0;
            QualitySettings.pixelLightCount = QualityLevel <= 1 ? 2 : (QualityLevel == 2 ? 3 : 5);
            QualitySettings.shadows = QualityLevel == 0 ? ShadowQuality.Disable : (QualityLevel <= 2 ? ShadowQuality.HardOnly : ShadowQuality.All);
            QualitySettings.shadowDistance = QualityLevel == 0 ? 0f : (QualityLevel == 1 ? 18f : (QualityLevel == 2 ? 28f : 42f));
            QualitySettings.shadowCascades = QualityLevel >= 3 ? 2 : 1;
            QualitySettings.shadowResolution = QualityLevel >= 3 ? ShadowResolution.High : ShadowResolution.Medium;
            QualitySettings.antiAliasing = QualityLevel >= 3 ? 4 : (QualityLevel >= 1 ? 2 : 0);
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
            Preset = DefaultPreset(); Fx = 1; Fps = DefaultFps(); Mph = false; CameraShake = 1;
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
            int cap = QualityLevel == 0 ? 720 : (QualityLevel == 1 ? 900 : (QualityLevel == 2 ? 1080 : 1260));
            if (_autoCap > 0) cap = Mathf.Min(cap, _autoCap);
            int h = Mathf.Min(cap, _nativeH);
            if (h == _appliedH && Fps == _appliedFps) return;
            _appliedH = h; _appliedFps = Fps;
            int w = Mathf.RoundToInt(_nativeW * (h / (float)_nativeH) * 0.5f) * 2;
            // ekranin yenileme hizi da istenir: 90/120 Hz ekran 60'ta kalmasin
            Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow, new RefreshRate { numerator = (uint)Fps, denominator = 1u });
        }

        static int _appliedFps;

        /// <summary>Grafik secenegini alt ayarlara cevirir; oyunun geri kalani bunlari okur.</summary>
        static void Derive()
        {
            QualityLevel = Preset == 0 && WeakDevice ? 0 : Preset + 1;
            Reflections = Preset >= 1 && Fx > 0;
            Bloom = Preset >= 1 && Fx > 0;
            MotionBlur = Preset == 2 && Fx == 2;
            BatterySaver = false;
        }

        static int DefaultPreset()
        {
            return WeakDevice || SystemInfo.systemMemorySize < 5000 ? 0 : 1;
        }

        /// <summary>HDR secenegini kaldirabilecek cihaz: 6 GB ve ustu bellek, guncel ekran karti, sekiz cekirdek.</summary>
        public static bool StrongDevice
        {
            get { return !Application.isMobilePlatform || (!WeakDevice && SystemInfo.systemMemorySize >= 5500 && SystemInfo.processorCount >= 8 && SystemInfo.graphicsShaderLevel >= 45); }
        }

        static int _maxHz;
        /// <summary>Ekranin destekledigi en yuksek yenileme hizi (Hz).</summary>
        public static int MaxHz
        {
            get
            {
                if (_maxHz > 0) return _maxHz;
                _maxHz = ScreenHz;
#if UNITY_ANDROID && !UNITY_EDITOR
                try
                {
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var wm = act.Call<AndroidJavaObject>("getWindowManager"))
                    using (var disp = wm.Call<AndroidJavaObject>("getDefaultDisplay"))
                        foreach (var m in disp.Call<AndroidJavaObject[]>("getSupportedModes"))
                        {
                            _maxHz = Mathf.Max(_maxHz, Mathf.RoundToInt(m.Call<float>("getRefreshRate")));
                            m.Dispose();
                        }
                }
                catch (System.Exception e) { Debug.LogWarning("[Ayar] ekran hizi okunamadi: " + e.Message); }
#endif
                return _maxHz;
            }
        }

        /// <summary>Ekranin su anki yenileme hizi (Hz).</summary>
        public static int ScreenHz { get { return Mathf.Max(30, (int)(Screen.currentResolution.refreshRateRatio.value + 0.5)); } }

        static int DefaultFps()
        {
            return WeakDevice || MaxHz < 88 ? 60 : (MaxHz < 118 ? 90 : 120);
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
