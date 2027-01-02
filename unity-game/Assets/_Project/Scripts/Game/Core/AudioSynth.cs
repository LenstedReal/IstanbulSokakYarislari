// LR / Istanbul Sokak Yarislari - Ses sistemi: once kayitli ornekler (Resources/Audio/...), yoksa prosedurel sentez.
// Motor: Resources/Audio/Engine/<tip>/ dongulerinden devir bandi gecisli ornek motor sesi; dongu yoksa
// silindir atesleme frekansli sentez motoru (eski davranis). Efektler: Resources/Audio/Sfx/<isim>.wav
// (+ <isim>_2.wav ... varyantlari), yoksa sentez. Dosya listesi: Resources/Audio/README_SESLER.txt
using System;
using System.Collections.Generic;
using LR.SharedPhysics;
using UnityEngine;

namespace LR.Game
{
    public enum Sfx { Click, Back, Confirm, Cash, Error, Beep, Go, Shift, ShiftPerfect, Nitro, Screech, Win, Lose, Crate, Upgrade, Whoosh, Coin }

    public sealed class AudioSynth : MonoBehaviour
    {
        public static AudioSynth I { get; private set; }
        public const int SR = 44100;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        // kayitli ornekler (varsa sentezin yerine gecer)
        readonly Dictionary<Sfx, AudioClip[]> _samples = new Dictionary<Sfx, AudioClip[]>();
        readonly Dictionary<Sfx, int> _lastVar = new Dictionary<Sfx, int>();
        readonly Dictionary<string, int> _lastNamed = new Dictionary<string, int>();
        AudioSource _music, _amb;
        // Her calan ses kendi kaynaginda: perde degisimi o anda calan baska bir sesi bukmez (eskiden vites sesi nitronun perdesini kaydiriyordu)
        readonly AudioSource[] _ui = new AudioSource[3], _sfx = new AudioSource[10];
        int _uiNext, _sfxNext;
        float _engDuck = 1f, _engHold;
        /// <summary>Geri sayim, GO ve sonuc melodisi calarken motor sesi bu carpanla geri cekilir (1 = tam).</summary>
        public static float EngineDuck { get { return I != null ? I._engDuck : 1f; } }
        float _ambCur, _ambTarget, _ambFade = 1f;
        AudioClip _menuClip, _raceClip;
        static readonly string[] RaceTracks = { "yaris_muzik", "yaris_muzik_2", "yaris_muzik_3" };
        int _raceIdx = -1;
        float _duck = 1f;   // sonuc ve kutu melodisi calarken muzik kisa sure geri cekilir
        float _musGain = 0.55f, _musCur = 1f, _musTarget = 1f, _musFade = 1f;   // yarista muzik motorun altinda kalir
        System.Random _rng = new System.Random(7);

        void Awake()
        {
            I = this;
            for (int i = 0; i < _ui.Length; i++)
            {
                _ui[i] = gameObject.AddComponent<AudioSource>(); _ui[i].playOnAwake = false;
                _ui[i].ignoreListenerPause = true;   // yaris duraklatildiginda (AudioListener.pause) menu tiklamalari duyulsun
                _ui[i].priority = 20;
            }
            for (int i = 0; i < _sfx.Length; i++) { _sfx[i] = gameObject.AddComponent<AudioSource>(); _sfx[i].playOnAwake = false; _sfx[i].priority = 24; }
            _music = gameObject.AddComponent<AudioSource>(); _music.playOnAwake = false; _music.loop = true;
            _amb = gameObject.AddComponent<AudioSource>(); _amb.playOnAwake = false; _amb.loop = true; _amb.volume = 0f;
            Build();
            GameSettings.Changed += ApplyVolumes;
            GameSettings.AudioChanged += ApplyVolumes;
            ApplyVolumes();
        }

        void OnDestroy() { GameSettings.Changed -= ApplyVolumes; GameSettings.AudioChanged -= ApplyVolumes; }

        void ApplyVolumes()
        {
            for (int i = 0; i < _ui.Length; i++) _ui[i].volume = GameSettings.UiVol;
            for (int i = 0; i < _sfx.Length; i++) _sfx[i].volume = GameSettings.Sfx;
            _music.volume = GameSettings.Music * _musGain * _musCur * _duck;
            _amb.volume = _ambCur * GameSettings.Sfx;
            AudioListener.volume = GameSettings.Master;
        }

        /// <summary>Bos kaynagi bulur (hepsi doluysa siradakini kullanir) ve sesi kendi perdesiyle calar.</summary>
        static void Shot(AudioSource[] pool, ref int next, AudioClip c, float vol, float pitch)
        {
            int k = next;
            for (int i = 0; i < pool.Length; i++)
            {
                int j = (next + i) % pool.Length;
                if (!pool[j].isPlaying) { k = j; break; }
            }
            next = (k + 1) % pool.Length;
            pool[k].pitch = pitch;
            pool[k].PlayOneShot(c, vol);
        }

        void DuckEngine(float to, float hold)
        {
            _engDuck = Mathf.Min(_engDuck, to);
            _engHold = Mathf.Max(_engHold, hold);
        }

        void Update()
        {
            if (_engHold > 0f) _engHold -= Time.unscaledDeltaTime;
            else if (_engDuck < 1f) _engDuck = Mathf.MoveTowards(_engDuck, 1f, Time.unscaledDeltaTime * 1.6f);
            if (_duck < 1f)
            {
                _duck = Mathf.MoveTowards(_duck, 1f, Time.unscaledDeltaTime * 0.45f);
                _music.volume = GameSettings.Music * _musGain * _musCur * _duck;
            }
            if (_musCur != _musTarget)
            {
                _musCur = Mathf.MoveTowards(_musCur, _musTarget, Time.unscaledDeltaTime / _musFade);
                _music.volume = GameSettings.Music * _musGain * _musCur * _duck;
                if (_musCur <= 0f) _music.Stop();
            }
            // ambiyans dongusu yumusak giris/cikis
            if (!_amb.isPlaying) return;
            _ambCur = Mathf.MoveTowards(_ambCur, _ambTarget, Time.unscaledDeltaTime / _ambFade);
            _amb.volume = _ambCur * GameSettings.Sfx;
            if (_ambCur <= 0f && _ambTarget <= 0f) { _amb.Stop(); _amb.clip = null; }
        }

        public void Play(Sfx s, float vol = 1f, float pitch = 1f)
        {
            if (s == Sfx.Win || s == Sfx.Lose || s == Sfx.Crate) _duck = 0.35f;
            if (s == Sfx.Beep) DuckEngine(0.62f, 0.16f);
            else if (s == Sfx.Go) DuckEngine(0.55f, 0.22f);
            else if (s == Sfx.Win || s == Sfx.Lose)
            {
                DuckEngine(0.4f, 1.6f);
                PlayNamed("tezahurat", s == Sfx.Win ? 0.8f : 0.35f, UnityEngine.Random.Range(0.97f, 1.03f));
            }
            if (s == Sfx.Screech && EngineVoice.WetRoad) vol *= 0.35f;      // islakta ciglik olmaz; su sesi motor katmanindan gelir
            AudioClip c = null;
            AudioClip[] arr;
            if (_samples.TryGetValue(s, out arr) && arr.Length > 0)
            {
                int last;
                if (!_lastVar.TryGetValue(s, out last)) last = -1;
                c = SampleLib.Pick(arr, ref last);
                _lastVar[s] = last;
            }
            if (c == null && !_clips.TryGetValue(s, out c)) return;
            if (c == null) return;
            // ayni kayit art arda ayni tinlamaz: perde ve duzey azicik oynar (melodili sesler haric)
            if (s == Sfx.Shift || s == Sfx.Screech || s == Sfx.Nitro || s == Sfx.Whoosh)
            {
                pitch *= UnityEngine.Random.Range(0.95f, 1.05f);
                vol *= UnityEngine.Random.Range(0.86f, 1f);
            }
            else if (s == Sfx.Click || s == Sfx.Back || s == Sfx.Coin || s == Sfx.Cash) pitch *= UnityEngine.Random.Range(0.97f, 1.03f);
            if (s == Sfx.Click || s == Sfx.Back || s == Sfx.Confirm || s == Sfx.Error) Shot(_ui, ref _uiNext, c, vol, pitch);
            else Shot(_sfx, ref _sfxNext, c, vol, pitch);
        }

        /// <summary>Bu efekt icin kayitli ornek dosyasi var mi?</summary>
        public bool HasSample(Sfx s)
        {
            AudioClip[] arr;
            return _samples.TryGetValue(s, out arr) && arr.Length > 0;
        }

        /// <summary>Resources/Audio/Sfx/&lt;isim&gt;.wav (ve varyantlari) varsa calar. Yoksa false (sessiz).</summary>
        public bool PlayNamed(string name, float vol = 1f, float pitch = 1f)
        {
            if (string.IsNullOrEmpty(name)) return false;
            var arr = SampleLib.Variants(SampleLib.SfxDir + name);
            if (arr.Length == 0) return false;
            int last;
            if (!_lastNamed.TryGetValue(name, out last)) last = -1;
            var c = SampleLib.Pick(arr, ref last);
            _lastNamed[name] = last;
            if (c == null) return false;
            Shot(_sfx, ref _sfxNext, c, vol, pitch);
            return true;
        }

        // ---------- ambiyans (istege bagli; dosya yoksa sessiz kalir)
        /// <summary>Resources/Audio/Sfx/&lt;isim&gt;.wav dongusunu ambiyans olarak calar. Dosya yoksa false.</summary>
        public bool Ambience(string name, float vol = 0.5f, float fade = 1f)
        {
            if (string.IsNullOrEmpty(name)) { StopAmbience(fade); return false; }
            var c = SampleLib.Load(SampleLib.SfxDir + name);
            if (c == null) { StopAmbience(fade); return false; }
            if (_amb.clip != c)
            {
                _amb.Stop();
                _amb.clip = c;
                _ambCur = 0f;
                _amb.volume = 0f;
                _amb.Play();
            }
            else if (!_amb.isPlaying) _amb.Play();
            _ambTarget = Mathf.Clamp01(vol);
            _ambFade = Mathf.Max(0.01f, fade);
            return true;
        }

        public bool AmbienceCity(float vol = 0.5f) { return Ambience("ambiyans_sehir", vol); }
        public bool AmbienceRain(float vol = 0.5f) { return Ambience("ambiyans_yagmur", vol); }
        public bool AmbienceCrowd(float vol = 0.5f) { return Ambience("ambiyans_kalabalik", vol); }

        public void StopAmbience(float fade = 1f)
        {
            _ambTarget = 0f;
            _ambFade = Mathf.Max(0.01f, fade);
        }

        public void Music(bool on)
        {
            if (!on) { if (_music.isPlaying) _music.Stop(); return; }
            StartMusic(_menuClip, 0.55f, 0f);
        }

        /// <summary>Yaris muzigi: gosterim sahnesinde yumusak girer, bitiste sonerek kapanir. Dosya yoksa sessiz kalir.</summary>
        public void RaceMusic(bool on)
        {
            if (on)
            {
                NextRaceTrack();
                if (_raceClip != null) StartMusic(_raceClip, 0.33f, 1.2f);
                return;
            }
            if (_music.clip != _raceClip || !_music.isPlaying) return;
            _musTarget = 0f; _musFade = 0.9f;
        }

        /// <summary>Her yarista siradaki parca. Dosyasi yoksa eldeki parca calar.</summary>
        void NextRaceTrack()
        {
            if (_raceIdx < 0) _raceIdx = UnityEngine.Random.Range(0, RaceTracks.Length);
            else _raceIdx = (_raceIdx + 1) % RaceTracks.Length;
            var next = SampleLib.Load(SampleLib.Root + "Muzik/" + RaceTracks[_raceIdx]);
            if (next == null) return;
            _raceClip = next;
        }

        void StartMusic(AudioClip clip, float gain, float fadeIn)
        {
            if (_music.clip != clip) { _music.Stop(); _music.clip = clip; }
            _musGain = gain;
            _musTarget = 1f;
            _musFade = Mathf.Max(0.05f, fadeIn);
            if (!_music.isPlaying) { _musCur = fadeIn > 0f ? 0f : 1f; _music.Play(); }
            _music.volume = GameSettings.Music * _musGain * _musCur * _duck;
        }

        void OnApplicationPause(bool paused)
        {
            // donuste yaris duraklatilmissa (timeScale 0) ses kapali kalir; devam'a basinca acilir
            if (GameSettings.MuteInBackground) AudioListener.pause = paused || Time.timeScale == 0f;
        }

        // ---------- uretim
        void Build()
        {
            _clips[Sfx.Click] = Make("click", 0.06f, (t, i) => Mathf.Sin(2 * Mathf.PI * 1800 * t) * Env(t, 0.002f, 0.05f) * 0.5f);
            _clips[Sfx.Back] = Make("back", 0.08f, (t, i) => Mathf.Sin(2 * Mathf.PI * (1400 - 6000 * t) * t) * Env(t, 0.002f, 0.07f) * 0.45f);
            _clips[Sfx.Confirm] = Make("confirm", 0.22f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 880 * t) * Env(t, 0.003f, 0.1f) + Mathf.Sin(2 * Mathf.PI * 1320 * (t - 0.07f)) * Env(t - 0.07f, 0.003f, 0.14f)) * 0.4f);
            _clips[Sfx.Error] = Make("error", 0.25f, (t, i) => Sq(2 * Mathf.PI * 180 * t) * Env(t, 0.003f, 0.22f) * 0.25f);
            _clips[Sfx.Beep] = Make("beep", 0.28f, (t, i) => Mathf.Sin(2 * Mathf.PI * 880 * t) * Env(t, 0.004f, 0.26f) * 0.6f);
            _clips[Sfx.Go] = Make("go", 0.6f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 1320 * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 2640 * t)) * Env(t, 0.004f, 0.58f) * 0.5f);
            _clips[Sfx.Shift] = Make("shift", 0.18f, (t, i) => (Noise() * 0.6f + Mathf.Sin(2 * Mathf.PI * 90 * t)) * Env(t, 0.001f, 0.16f) * 0.5f);
            _clips[Sfx.ShiftPerfect] = Make("shiftp", 0.35f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 1568 * t) * Env(t, 0.003f, 0.15f) + Mathf.Sin(2 * Mathf.PI * 2093 * (t - 0.08f)) * Env(t - 0.08f, 0.003f, 0.25f)) * 0.35f);
            float lp = 0f;
            _clips[Sfx.Nitro] = Make("nitro", 1.4f, (t, i) => { lp += (Noise() - lp) * (0.08f + 0.5f * t); return lp * Env(t, 0.05f, 1.35f) * 1.6f; });
            float hp = 0f, prev = 0f;
            _clips[Sfx.Screech] = Make("screech", 0.9f, (t, i) =>
            {
                float n = Noise(); hp = 0.9f * (hp + n - prev); prev = n;
                return (hp * 0.3f + Mathf.Sin(2 * Mathf.PI * (2300 + 300 * Mathf.Sin(t * 40)) * t) * 0.25f) * Env(t, 0.03f, 0.85f);
            });
            _clips[Sfx.Win] = Make("win", 1.6f, (t, i) =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                float s = 0f;
                for (int k = 0; k < 4; k++) { float tt = t - k * 0.13f; if (tt > 0) s += (Mathf.Sin(2 * Mathf.PI * notes[k] * tt) + 0.3f * Sq(2 * Mathf.PI * notes[k] * tt)) * Env(tt, 0.005f, k == 3 ? 1.2f : 0.3f); }
                return s * 0.22f;
            });
            _clips[Sfx.Lose] = Make("lose", 1.1f, (t, i) =>
            {
                float[] notes = { 392f, 349.2f, 311.1f };
                float s = 0f;
                for (int k = 0; k < 3; k++) { float tt = t - k * 0.22f; if (tt > 0) s += Mathf.Sin(2 * Mathf.PI * notes[k] * tt) * Env(tt, 0.01f, k == 2 ? 0.8f : 0.3f); }
                return s * 0.3f;
            });
            _clips[Sfx.Crate] = Make("crate", 1.0f, (t, i) => (Noise() * Env(t, 0.001f, 0.12f) * 0.7f + Mathf.Sin(2 * Mathf.PI * (600 + 900 * t) * t) * Env(t - 0.1f, 0.01f, 0.8f) * 0.35f));
            _clips[Sfx.Upgrade] = Make("upgrade", 0.5f, (t, i) => (Sq(2 * Mathf.PI * (300 + 800 * t) * t) * 0.15f + Mathf.Sin(2 * Mathf.PI * 1200 * (t - 0.25f)) * Env(t - 0.25f, 0.003f, 0.22f) * 0.4f) * Env(t, 0.005f, 0.48f));
            float lp2 = 0f;
            _clips[Sfx.Whoosh] = Make("whoosh", 0.7f, (t, i) => { lp2 += (Noise() - lp2) * (0.02f + 0.25f * Mathf.Sin(Mathf.PI * t / 0.7f)); return lp2 * Mathf.Sin(Mathf.PI * t / 0.7f) * 1.4f; });
            _clips[Sfx.Cash] = Make("cash", 0.45f, (t, i) => (Mathf.Sin(2 * Mathf.PI * 2637 * t) * Env(t, 0.002f, 0.12f) + Mathf.Sin(2 * Mathf.PI * 3520 * (t - 0.09f)) * Env(t - 0.09f, 0.002f, 0.3f)) * 0.3f);
            _clips[Sfx.Coin] = Make("coin", 0.25f, (t, i) => Mathf.Sin(2 * Mathf.PI * (t < 0.06f ? 1975 : 2637) * t) * Env(t, 0.002f, 0.23f) * 0.35f);
            LoadSamples();
            // menu muzigi: kayitli dosya varsa onu kullan, yoksa sentez dongusu
            var mus = SampleLib.Load(SampleLib.Root + "Muzik/menu_muzik");
            _menuClip = mus != null ? mus : BuildMusic();
            _raceClip = SampleLib.Load(SampleLib.Root + "Muzik/" + RaceTracks[0]);
            _music.clip = _menuClip;
        }

        /// <summary>Her Sfx icin Resources/Audio/Sfx/&lt;kucuk harf isim&gt;.wav (+ _2, _3 ... varyantlari).</summary>
        void LoadSamples()
        {
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
            {
                var arr = SampleLib.Variants(SampleLib.SfxDir + s.ToString().ToLowerInvariant());
                if (arr.Length > 0) _samples[s] = arr;
            }
        }

        static float Env(float t, float a, float len)
        {
            if (t < 0f || t > len) return 0f;
            float att = a > 0f ? Mathf.Clamp01(t / a) : 1f;
            float dec = 1f - t / len;
            return att * dec * dec;
        }
        static float Sq(float ph) { return Mathf.Sin(ph) >= 0 ? 1f : -1f; }
        float Noise() { return (float)(_rng.NextDouble() * 2.0 - 1.0); }

        AudioClip Make(string name, float sec, Func<float, int, float> f)
        {
            int n = Mathf.Max(1, (int)(sec * SR));
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR, i), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>Gece sokak temali sentez dongusu: 4 akor x 2 olcu, 100 BPM, bas + ped + hi-hat.</summary>
        AudioClip BuildMusic()
        {
            const int sr = 22050;
            float bpm = 100f, beat = 60f / bpm;
            int bars = 8;
            float len = bars * 4 * beat;
            int n = (int)(len * sr);
            var d = new float[n * 2];
            float[][] chords =
            {
                new[] { 110f, 220f, 261.63f, 329.63f },   // Am
                new[] { 87.31f, 174.61f, 261.63f, 349.23f }, // F
                new[] { 130.81f, 261.63f, 329.63f, 392f },  // C
                new[] { 98f, 196f, 246.94f, 392f },        // G
            };
            float lpL = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                int bar = (int)(t / (4 * beat));
                var ch = chords[(bar / 2) % 4];
                float bt = t % beat;
                float eighth = t % (beat * 0.5f);
                // bas: sekizlik nabiz
                float bass = Sq(2 * Mathf.PI * ch[0] * t) * 0.18f * Mathf.Exp(-eighth * 7f);
                // ped: yavas tremolo
                float pad = 0f;
                for (int k = 1; k < 4; k++) pad += Mathf.Sin(2 * Mathf.PI * ch[k] * t + Mathf.Sin(t * 0.7f + k)) * 0.06f;
                pad *= 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * t / (beat * 2));
                // hi-hat ve kick
                float hat = Noise() * 0.05f * Mathf.Exp(-((t + beat * 0.5f) % (beat * 0.5f)) * 60f);
                float kick = Mathf.Sin(2 * Mathf.PI * (50 + 90 * Mathf.Exp(-bt * 30f)) * bt) * 0.35f * Mathf.Exp(-bt * 9f);
                float s = bass + pad + hat + kick;
                lpL += (s - lpL) * 0.35f;
                // dongu sinirlarinda tik olmamasi icin yumusak gecis
                float edge = Mathf.Clamp01(Mathf.Min(t, len - t) / 0.02f);
                float v = Mathf.Clamp(lpL * edge, -1f, 1f);
                d[i * 2] = v;
                d[i * 2 + 1] = Mathf.Clamp((lpL + pad * 0.3f) * edge, -1f, 1f);
            }
            var c = AudioClip.Create("lr_music", n, 2, sr, false);
            c.SetData(d, 0);
            return c;
        }
    }

    /// <summary>
    /// Gercek zamanli motor sesi. Ana is parcacigi Rpm/Load/Boost ayarlar.
    /// Motor tipi icin kayitli donguler varsa (Resources/Audio/Engine/&lt;tip&gt;/) devir bandlari arasinda esit guclu
    /// gecisle, gaz acik/kapali karisimiyla ve devir kesici katmaniyla calar; yoksa ses is parcacigi eskisi gibi sentezler.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class EngineVoice : MonoBehaviour
    {
        public volatile float Rpm = 900f;
        public volatile float Load = 0f;       // 0..1 gaz
        public volatile float Boost = 0f;      // 0..1 turbo
        public volatile float Volume = 1f;
        public int Cylinders = 8;
        public float RedlineRpm = 7500f;
        /// <summary>Start'tan once atanirsa arac eslemesi yerine bu motor tipi kullanilir (i4_turbo, v6_turbo, v8, v10).</summary>
        public string EngineType;
        /// <summary>0..1 lastik kaymasi. Audio/Sfx/tire_screech.wav varsa dongu sesini surer (istege bagli).</summary>
        public float TireSlip;
        /// <summary>Kayitli motor donguleri kullaniliyor mu?</summary>
        public bool UsingSamples { get { return _loops; } }

        const float SampleGain = 0.85f;

        volatile int _pops, _blowoff;
        volatile bool _ready;
        volatile bool _synthEngine = true, _synthTurbo = true, _synthPops = true, _synthBlow = true;
        double _ph, _ph2, _phT;
        float _lp, _lp2, _popEnv, _blowEnv, _noiseLp;
        uint _seed = 22222;
        int _sr;
        static float[] _sin;

        // ---------- ornek (kayitli ses) modu
        enum Bus { Engine, Effect }      // Engine: motor ses ayari, Effect: efekt ses ayari (lastik, nitro, ruzgar)
        sealed class Layer
        {
            public Bus Out;
            public AudioSource Src;
            public float Ref;       // kaydin devri (pitch = rpm / Ref)
            public float Target;    // bu karedeki hedef guc (kazanc^2)
            public float Cur;       // yumusatilmis kazanc
            public bool Engine;     // motor dongusu mu (devir kesici zayiflatmasi uygulanir)
        }

        EngineSampleBank _bank;
        bool _loops;
        GameObject _layerGo;
        AudioSource _shot, _shot2, _valve;   // patlamalar sirayla iki kaynaktan, blow-off kendi kaynagindan: perdeleri karismaz
        readonly List<Layer> _onSet = new List<Layer>();
        readonly List<Layer> _offSet = new List<Layer>();
        readonly List<Layer> _all = new List<Layer>();
        Layer _idle, _limiter, _spool, _screech, _scrub, _wet, _nitro, _wind;
        CarRig _rig;
        float _nitroS, _windS, _prevLoad, _popGain = 1f;
        bool _nitroOn;
        AudioClip _nitroEnd;
        bool _hasOnBands, _hasOffBands;
        float _rpmS, _loadS, _boostS, _slipS, _bounceT, _duck = 1f;
        int _pendingPops;
        float _popTimer;
        int _lastPopIdx = -1, _lastBlowIdx = -1;

        public void Backfire(int count)
        {
            if (count <= 0) return;
            if (!_synthPops) { _pendingPops = Mathf.Min(_pendingPops + count, 6); _popGain = 1f; }
            else _pops += count;
        }

        public void BlowOff()
        {
            if (!_synthBlow && _bank != null && _valve != null)
            {
                var c = SampleLib.Pick(_bank.BlowOff, ref _lastBlowIdx);
                if (c != null)
                {
                    _valve.pitch = UnityEngine.Random.Range(0.93f, 1.07f);
                    _valve.PlayOneShot(c, MasterGain() * UnityEngine.Random.Range(0.7f, 0.9f));
                }
                return;
            }
            _blowoff++;
        }

        void Awake()
        {
            _sr = AudioSettings.outputSampleRate;
            if (_sin == null)
            {
                _sin = new float[4096];
                for (int i = 0; i < 4096; i++) _sin[i] = Mathf.Sin(i / 4096f * Mathf.PI * 2f);
            }
            var src = GetComponent<AudioSource>();
            var clip = AudioClip.Create("engine_carrier", 1024, 1, _sr, false);
            var ones = new float[1024];
            for (int i = 0; i < ones.Length; i++) ones[i] = 1f;
            clip.SetData(ones, 0);
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.Play();
        }

        void Start()
        {
            // Cylinders/RedlineRpm/Volume AddComponent'ten hemen sonra atanir; tip secimi bu yuzden Start'ta.
            _rig = GetComponentInParent<CarRig>();
            string type = EngineType;
            if (string.IsNullOrEmpty(type))
            {
                type = EngineTypes.ForCar(_rig != null ? _rig.CarId : null, Cylinders);
            }
            EngineType = type;
            var bank = EngineSampleBank.Get(type);
            if (bank != null) Setup(bank);
            _ready = true;
        }

        void Setup(EngineSampleBank b)
        {
            _bank = b;
            _loops = b.HasLoops;
            if (_loops)
            {
                // band listeleri kayit devrine gore artan sirada: idle 900, sonra BandRpm
                _idle = AddLayer(b.Idle, EngineSampleBank.RefIdle, true);
                if (_idle != null) { _onSet.Add(_idle); _offSet.Add(_idle); }
                for (int i = 0; i < EngineSampleBank.BandRpm.Length; i++)
                {
                    var on = AddLayer(b.On[i], EngineSampleBank.BandRpm[i], true);
                    if (on != null) _onSet.Add(on);
                    var off = AddLayer(b.Off[i], EngineSampleBank.BandRpm[i], true);
                    if (off != null) _offSet.Add(off);
                }
                _hasOnBands = b.HasOn;
                _hasOffBands = b.HasOff;
                _limiter = AddLayer(b.Limiter, EngineSampleBank.RefLimiter, false);
                _synthEngine = false;
            }
            _spool = AddLayer(b.TurboSpool, 0f, false);
            if (_spool != null) _synthTurbo = false;
            _screech = AddLayer(SampleLib.Load(SampleLib.SfxDir + "tire_screech"), 0f, false, Bus.Effect);
            _scrub = AddLayer(SampleLib.Load(SampleLib.SfxDir + "tire_scrub"), 0f, false, Bus.Effect);
            _wet = AddLayer(SampleLib.Load(SampleLib.SfxDir + "tire_wet"), 0f, false, Bus.Effect);
            _nitro = AddLayer(SampleLib.Load(SampleLib.SfxDir + "nitro_loop"), 0f, false, Bus.Effect);
            _nitroEnd = SampleLib.Load(SampleLib.SfxDir + "nitro_end");
            if (Volume >= 0.9f) _wind = AddLayer(SampleLib.Load(SampleLib.SfxDir + "ruzgar"), 0f, false, Bus.Effect);

            bool pops = b.Backfire != null && b.Backfire.Length > 0;
            bool blow = b.BlowOff != null && b.BlowOff.Length > 0;
            if (pops || blow)
            {
                _shot = AddShot();
                _shot2 = AddShot();
                _valve = AddShot();
                if (pops) _synthPops = false;
                if (blow) _synthBlow = false;
            }

            // hicbir sentez bileseni gerekmiyorsa tasiyici kaynagi durdur (CPU tasarrufu)
            if (!_synthEngine && !_synthTurbo && !_synthPops && !_synthBlow)
            {
                var src = GetComponent<AudioSource>();
                if (src != null) src.Stop();
            }
        }

        AudioSource AddShot()
        {
            EnsureLayerGo();
            var a = _layerGo.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.loop = false;
            a.spatialBlend = 0f;
            a.dopplerLevel = 0f;
            a.volume = 1f;
            a.priority = Volume >= 0.9f ? 40 : 170;
            return a;
        }

        void EnsureLayerGo()
        {
            if (_layerGo != null) return;
            // ayri nesne: EngineVoice'un OnAudioFilterRead'i bu kaynaklari etkilemez
            _layerGo = new GameObject("EngineLayers");
            _layerGo.transform.SetParent(transform, false);
        }

        Layer AddLayer(AudioClip clip, float refRpm, bool engine, Bus bus = Bus.Engine)
        {
            if (clip == null) return null;
            EnsureLayerGo();
            var src = _layerGo.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            src.volume = 0f;
            src.priority = Volume >= 0.9f ? 32 : 160;
            src.Play();
            // ayni klibi kullanan araclar faz cakismasi yapmasin
            if (clip.samples > 1) src.timeSamples = UnityEngine.Random.Range(0, clip.samples - 1);
            var l = new Layer { Src = src, Ref = refRpm, Engine = engine, Out = bus };
            _all.Add(l);
            return l;
        }

        float EffectGain() { return Mathf.Max(0f, Volume) * GameSettings.Sfx * SampleGain * _near; }
        float MasterGain() { return Mathf.Max(0f, Volume) * GameSettings.Engine * SampleGain * _near * AudioSynth.EngineDuck; }

        /// <summary>Yol islak mi? (lastik cigligi yerine su sesi)</summary>
        public static bool WetRoad { get { return Weather.Now == WeatherKind.Rain || Weather.Now == WeatherKind.Wet || Weather.Now == WeatherKind.Snow; } }

        AudioSource _own;
        float _pan, _panSet, _near = 1f, _dull;
        /// <summary>Rakibin sesi yerinden gelir: one gecince sag, geride kalinca sol kulak; uzaklastikca kisik ve bogulur.
        /// Oyuncunun motoru hep ortadadir.</summary>
        void Place(float dt)
        {
            var st = Stage.I;
            bool race = st != null && st.Cam != null && (st.Mode == CamMode.RaceSide || st.Mode == CamMode.Finish);
            float pan = 0f, near = 1f, dull = 0f;
            if (race && Volume < 0.9f)
            {
                var cam = st.Cam.transform;
                Vector3 d = transform.position - cam.position;
                float dist = d.magnitude;
                pan = Mathf.Clamp(Vector3.Dot(d, cam.right) / (dist + 3f), -1f, 1f) * 0.8f;
                float far = Mathf.Clamp01((dist - 11f) / 55f);
                near = Mathf.Lerp(1f, 0.22f, far);
                dull = far;
            }
            float k = 1f - Mathf.Exp(-dt * 8f);
            _pan = Mathf.Lerp(_pan, pan, k); _near = Mathf.Lerp(_near, near, k); _dull = Mathf.Lerp(_dull, dull, k);
            if (Mathf.Abs(_pan - _panSet) < 0.002f) return;      // oyuncunun sesi ortada: her karede yazilmaz
            _panSet = _pan;
            for (int i = 0; i < _all.Count; i++) _all[i].Src.panStereo = _pan;
            if (_shot != null) { _shot.panStereo = _pan; _shot2.panStereo = _pan; _valve.panStereo = _pan; }
            if (_own == null) _own = GetComponent<AudioSource>();
            if (_own != null) _own.panStereo = _pan;
        }

        static float Sstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(1e-3f, b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Sirali band listesinde esit guclu (cos/sin) gecis; sonuc katmanlara guc olarak eklenir.</summary>
        static void Crossfade(List<Layer> set, float rpm, float scale)
        {
            int n = set.Count;
            if (n == 0 || scale <= 0f) return;
            if (rpm <= set[0].Ref) { set[0].Target += scale * scale; return; }
            if (rpm >= set[n - 1].Ref) { set[n - 1].Target += scale * scale; return; }
            for (int i = 0; i < n - 1; i++)
            {
                var a = set[i]; var b = set[i + 1];
                if (rpm < a.Ref || rpm > b.Ref) continue;
                float t = (rpm - a.Ref) / Mathf.Max(1f, b.Ref - a.Ref);
                float ga = Mathf.Cos(t * Mathf.PI * 0.5f) * scale;
                float gb = Mathf.Sin(t * Mathf.PI * 0.5f) * scale;
                a.Target += ga * ga;
                b.Target += gb * gb;
                return;
            }
        }

        void Update()
        {
            if (!_ready || _bank == null) return;
            if (_all.Count == 0 && _shot == null) return;
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            float rpm = Mathf.Max(500f, Rpm);
            _rpmS = _rpmS <= 0f ? rpm : Mathf.Lerp(_rpmS, rpm, 1f - Mathf.Exp(-dt * 30f));
            _loadS = Mathf.Lerp(_loadS, Mathf.Clamp01(Load), 1f - Mathf.Exp(-dt * 14f));
            Place(dt);
            float master = MasterGain();

            for (int i = 0; i < _all.Count; i++) _all[i].Target = 0f;
            _duck = 1f;
            if (_loops) MixEngine(dt);

            if (_spool != null)
            {
                _boostS = Mathf.Lerp(_boostS, Mathf.Clamp01(Boost), 1f - Mathf.Exp(-dt * 8f));
                float g = _boostS * (0.3f + 0.7f * _loadS) * 0.8f;
                _spool.Target = g * g;
                _spool.Src.pitch = 0.55f + 0.85f * _boostS;
            }
            // lastik: az kaymada surtunme, cok kaymada ciglik; perde kaymayla yukselir. Islakta su hisirtisi.
            _slipS = Mathf.Lerp(_slipS, Mathf.Clamp01(TireSlip), 1f - Mathf.Exp(-dt * 10f));
            if (_slipS > 0.002f)
            {
                bool wet = WetRoad;
                float sq = wet ? 0f : Sstep(0.22f, 0.75f, _slipS) * 0.75f;
                float sc = wet ? Sstep(0.02f, 0.4f, _slipS) * 0.3f : Sstep(0.02f, 0.3f, _slipS) * 0.6f * (1f - 0.5f * sq);
                float wt = wet ? Sstep(0.02f, 0.5f, _slipS) * 0.85f : 0f;
                if (_screech != null) { _screech.Target = sq * sq; _screech.Src.pitch = 0.80f + 0.36f * _slipS; }
                if (_scrub != null) { _scrub.Target = sc * sc; _scrub.Src.pitch = 0.75f + 0.5f * _slipS; }
                if (_wet != null) { _wet.Target = wt * wt; _wet.Src.pitch = 0.85f + 0.3f * _slipS; }
            }
            // nitro: tutusma sesi AudioSynth'ten; surdukce bu dongu gurler, bitince vana kapanir. Ruzgar hizla acilir.
            var sim = _rig != null && !_rig.Shown ? _rig.Sim : null;
            bool live = sim != null && sim.Phase != RacePhase.Finished;
            bool nit = live && sim.NitroActive;
            _nitroS = Mathf.MoveTowards(_nitroS, nit ? 1f : 0f, dt / (nit ? 0.3f : 0.09f));
            if (_nitro != null) { float g = _nitroS * 0.8f; _nitro.Target = g * g; _nitro.Src.pitch = 0.9f + 0.15f * _nitroS; }
            if (_nitroOn && !nit && _valve != null && _nitroEnd != null)
            {
                _valve.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                _valve.PlayOneShot(_nitroEnd, EffectGain() * 0.9f);
            }
            _nitroOn = nit;
            if (_wind != null)
            {
                float v = live ? Mathf.Clamp01((sim.SpeedMs - 10f) / 75f) : 0f;
                _windS = Mathf.Lerp(_windS, v, 1f - Mathf.Exp(-dt * (v > _windS ? 5f : 1.6f)));
                float g = Mathf.Pow(_windS, 1.3f) * 0.8f;
                _wind.Target = g * g;
                _wind.Src.pitch = 0.75f + 0.55f * _windS;
            }
            // gaz aniden kesilince (vites) yuksek devirde egzozdan kucuk citirtilar; her viteste farkli sayida
            if (_prevLoad > 0.7f && Load < 0.3f && rpm > RedlineRpm * 0.6f && _pendingPops == 0 && !_synthPops)
            {
                _pendingPops = UnityEngine.Random.Range(0, 4);
                _popGain = 0.45f;
                _popTimer = UnityEngine.Random.Range(0.02f, 0.07f);
            }
            _prevLoad = Load;
            float effect = EffectGain();

            // kazanclari uygula (kisa yumusatma: tik/zipper olmasin)
            float k = 1f - Mathf.Exp(-dt * 35f);
            for (int i = 0; i < _all.Count; i++)
            {
                var l = _all[i];
                float g = Mathf.Sqrt(Mathf.Max(0f, l.Target));
                if (l.Engine) g *= _duck;
                if (l.Ref >= 4000f || l.Out == Bus.Effect) g *= 1f - 0.45f * _dull;      // uzaktan tiz bantlar duyulmaz
                l.Cur = Mathf.Lerp(l.Cur, g, k);
                if (g <= 0f && l.Cur < 0.0015f) l.Cur = 0f;
                l.Src.volume = Mathf.Clamp01(l.Cur * (l.Out == Bus.Effect ? effect : master));
            }

            // kayitli egzoz patlamalari: arka arkaya, rastgele araliklarla
            if (_pendingPops > 0 && _shot != null)
            {
                _popTimer -= dt;
                if (_popTimer <= 0f)
                {
                    var c = SampleLib.Pick(_bank.Backfire, ref _lastPopIdx);
                    if (c != null)
                    {
                        var sh = _shot; _shot = _shot2; _shot2 = sh;
                        sh.pitch = UnityEngine.Random.Range(0.88f, 1.14f);
                        sh.PlayOneShot(c, master * _popGain * UnityEngine.Random.Range(0.5f, 1f));
                    }
                    _pendingPops--;
                    _popTimer = UnityEngine.Random.Range(0.04f, 0.12f);
                }
            }
            else if (_pendingPops == 0) _popTimer = 0f;
        }

        void MixEngine(float dt)
        {
            float rpm = _rpmS, load = _loadS;
            // gaz acik / kapali esit guclu karisim
            float onW = Mathf.Sin(load * Mathf.PI * 0.5f);
            float offW = Mathf.Cos(load * Mathf.PI * 0.5f);
            if (_hasOnBands && _hasOffBands)
            {
                Crossfade(_onSet, rpm, onW);
                Crossfade(_offSet, rpm, offW);
            }
            else if (_hasOnBands) Crossfade(_onSet, rpm, 0.55f + 0.45f * load);
            else if (_hasOffBands) Crossfade(_offSet, rpm, 0.75f + 0.25f * load);
            else if (_idle != null) _idle.Target += 1f;

            // her band kendi kayit devri etrafinda pitch kaydirilir
            for (int i = 0; i < _all.Count; i++)
            {
                var l = _all[i];
                if (!l.Engine || l.Ref <= 0f) continue;
                l.Src.pitch = Mathf.Clamp(rpm / l.Ref, 0.3f, 2.8f);
            }

            // devir kesici (redline yakininda)
            float red = Mathf.Max(1500f, RedlineRpm);
            float lim = Sstep(red * 0.965f, red * 0.995f, rpm) * load;
            if (_limiter != null)
            {
                _limiter.Target = lim * lim;
                _limiter.Src.pitch = Mathf.Clamp(rpm / _limiter.Ref, 0.7f, 1.4f);      // eskiden kayit devri yok sayiliyordu: kesiciye girince perde zipliyordu
                _duck = 1f - 0.85f * lim;
            }
            else if (lim > 0.01f)
            {
                // kayit yoksa: ~14 Hz atesleme kesme titresimi
                _bounceT += dt * 14f;
                float ph = _bounceT - Mathf.Floor(_bounceT);
                _duck = ph < 0.4f ? 1f - 0.45f * lim : 1f;
            }
            else _bounceT = 0f;
        }

        float Rnd()
        {
            _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
            return (_seed & 0xFFFF) / 32768f - 1f;
        }

        static float S(double ph)
        {
            int i = (int)((ph - Math.Floor(ph)) * 4096.0) & 4095;
            return _sin[i];
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (_sin == null || _sr <= 0) return;
            // tip secimi (Start) bitene kadar sessiz
            if (!_ready) { Array.Clear(data, 0, data.Length); return; }
            bool eng = _synthEngine, tur = _synthTurbo;
            float rpm = Mathf.Max(600f, Rpm);
            float fire = rpm / 60f * Cylinders * 0.5f;          // atesleme frekansi (Hz)
            float crank = rpm / 60f;
            float load = Mathf.Clamp01(Load);
            float vol = Volume * GameSettings.Engine * 0.32f;
            float rn = Mathf.Clamp01(rpm / Mathf.Max(1000f, RedlineRpm));
            double dF = fire / _sr, dC = crank / _sr, dT = (fire * 9.5f) / _sr;
            float cutoff = 0.08f + 0.35f * rn + 0.2f * load;
            int pops = _pops; _pops = 0;
            if (pops > 0) _popEnv = Mathf.Min(1.5f, _popEnv + 0.9f * pops);
            int bo = _blowoff; _blowoff = 0;
            if (bo > 0) _blowEnv = 1f;
            for (int i = 0; i < data.Length; i += channels)
            {
                _ph += dF; _ph2 += dC; _phT += dT;
                float n = Rnd();
                _noiseLp += (n - _noiseLp) * 0.25f;
                float s = 0f;
                if (eng)
                {
                    // atesleme darbesi + harmonikler + krank dengesizligi (V8 "gurultusu")
                    float pulse = S(_ph) * 0.55f + S(_ph * 2.0) * 0.28f * (0.5f + load) + S(_ph * 3.0) * 0.14f * load + S(_ph * 0.5) * 0.22f + S(_ph2) * 0.12f;
                    float exhaust = pulse * (0.65f + 0.35f * load) + _noiseLp * (0.08f + 0.22f * load) * (0.5f + 0.5f * S(_ph));
                    _lp += (exhaust - _lp) * cutoff;
                    _lp2 += (_lp - _lp2) * Mathf.Min(0.9f, cutoff * 1.8f);
                    s = _lp2 * vol * (0.55f + 0.45f * load);
                }
                // turbo islik (kayitli turbo_spool yoksa)
                if (tur && Boost > 0.02f) s += S(_phT) * 0.035f * Boost * vol;
                // egzoz patlamasi (backfire/crackle)
                if (_popEnv > 0.001f)
                {
                    float crack = (Rnd() > 0.93f ? Rnd() * 1.6f : 0f) + Rnd() * 0.25f;
                    s += crack * _popEnv * vol * 1.3f;
                    _popEnv *= 0.99955f;
                }
                // blow-off: filtrelenmis tislama
                if (_blowEnv > 0.001f)
                {
                    s += _noiseLp * _blowEnv * vol * 1.1f;
                    _blowEnv *= 0.99985f;
                }
                s = s / (1f + Mathf.Abs(s));   // yumusak kirpma
                for (int c = 0; c < channels; c++) data[i + c] = s * data[i + c];
            }
            if (_ph > 1e6) _ph -= Math.Floor(_ph);
            if (_ph2 > 1e6) _ph2 -= Math.Floor(_ph2);
            if (_phT > 1e6) _phT -= Math.Floor(_phT);
        }
    }
}
