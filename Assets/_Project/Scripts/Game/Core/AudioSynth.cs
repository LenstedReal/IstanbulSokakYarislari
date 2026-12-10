// LR / Istanbul Sokak Yarislari - Tamamen prosedurel ses: motor sentezi (silindir atesleme frekansi),
// turbo islik, blow-off, egzoz patlamasi, nitro, arayuz ve yaris efektleri, menu muzigi.
// Hicbir hazir ses dosyasi kullanilmaz.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LR.Game
{
    public enum Sfx { Click, Back, Confirm, Cash, Error, Beep, Go, Shift, ShiftPerfect, Nitro, Screech, Win, Lose, Crate, Upgrade, Whoosh, Coin }

    public sealed class AudioSynth : MonoBehaviour
    {
        public static AudioSynth I { get; private set; }
        public const int SR = 44100;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        AudioSource _ui, _sfx, _music;
        System.Random _rng = new System.Random(7);

        void Awake()
        {
            I = this;
            _ui = gameObject.AddComponent<AudioSource>(); _ui.playOnAwake = false;
            _sfx = gameObject.AddComponent<AudioSource>(); _sfx.playOnAwake = false;
            _music = gameObject.AddComponent<AudioSource>(); _music.playOnAwake = false; _music.loop = true;
            Build();
            GameSettings.Changed += ApplyVolumes;
            ApplyVolumes();
        }

        void OnDestroy() { GameSettings.Changed -= ApplyVolumes; }

        void ApplyVolumes()
        {
            _ui.volume = GameSettings.UiVol;
            _sfx.volume = GameSettings.Sfx;
            _music.volume = GameSettings.Music * 0.55f;
            AudioListener.volume = GameSettings.Master;
        }

        public void Play(Sfx s, float vol = 1f, float pitch = 1f)
        {
            AudioClip c;
            if (!_clips.TryGetValue(s, out c)) return;
            var src = (s == Sfx.Click || s == Sfx.Back || s == Sfx.Confirm || s == Sfx.Error) ? _ui : _sfx;
            src.pitch = pitch;
            src.PlayOneShot(c, vol);
        }

        public void Music(bool on)
        {
            if (on && !_music.isPlaying) _music.Play();
            if (!on && _music.isPlaying) _music.Stop();
        }

        void OnApplicationPause(bool paused)
        {
            if (GameSettings.MuteInBackground) AudioListener.pause = paused;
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
            _music.clip = BuildMusic();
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

    /// <summary>Gercek zamanli motor sesi. Ana is parcacigi Rpm/Load ayarlar; ses is parcacigi sentezler.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class EngineVoice : MonoBehaviour
    {
        public volatile float Rpm = 900f;
        public volatile float Load = 0f;       // 0..1 gaz
        public volatile float Boost = 0f;      // 0..1 turbo
        public volatile float Volume = 1f;
        public int Cylinders = 8;
        public float RedlineRpm = 7500f;

        volatile int _pops, _blowoff;
        double _ph, _ph2, _phT;
        float _lp, _lp2, _popEnv, _blowEnv, _noiseLp;
        uint _seed = 22222;
        int _sr;
        static float[] _sin;

        public void Backfire(int count) { _pops += count; }
        public void BlowOff() { _blowoff++; }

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
                // atesleme darbesi + harmonikler + krank dengesizligi (V8 "gurultusu")
                float pulse = S(_ph) * 0.55f + S(_ph * 2.0) * 0.28f * (0.5f + load) + S(_ph * 3.0) * 0.14f * load + S(_ph * 0.5) * 0.22f + S(_ph2) * 0.12f;
                float n = Rnd();
                _noiseLp += (n - _noiseLp) * 0.25f;
                float exhaust = pulse * (0.65f + 0.35f * load) + _noiseLp * (0.08f + 0.22f * load) * (0.5f + 0.5f * S(_ph));
                _lp += (exhaust - _lp) * cutoff;
                _lp2 += (_lp - _lp2) * Mathf.Min(0.9f, cutoff * 1.8f);
                float s = _lp2 * vol * (0.55f + 0.45f * load);
                // turbo islik
                if (Boost > 0.02f) s += S(_phT) * 0.035f * Boost * vol;
                // egzoz patlamasi (backfire/crackle)
                if (_popEnv > 0.001f)
                {
                    float crack = (Rnd() > 0.93f ? Rnd() * 1.6f : 0f) + Rnd() * 0.25f;
                    s += crack * _popEnv * vol * 1.3f;
                    _popEnv *= 0.99955f;
                }
                // blow-off: filtrelenmis tıslama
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
