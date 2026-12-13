// LR / Istanbul Sokak Yarislari - Acilis sirasi: LR filmi -> "Made with Unity" (siyah zeminde tek basina) -> Istanbul Sokak Yarislari baslik karti
// ve yukleme ekrani (kirmizi bar gercek yuzdeye gore dolar).
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace LR.Game
{
    public sealed class ScreenSplash : UIScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return false; } }
        Image _logo, _card, _cardBg, _mwu;
        Shape _bg;

        protected override void Build()
        {
            _bg = UI.Box(Root, "Bg", Anc.C, 0, 0, 4000, 4000, Color.black);
            _bg.raycastTarget = true;
            _logo = UI.Img(Root, "LR", Anc.C, 0, 0, 520, 520, "Brand/lr_logo");
            // baslik karti iki katman: zemin ekrani her oranda tamamen doldurur (kirpilabilir, yalnizca karbon doku),
            // on katman (LR rozeti + baslik yazilari) asla kirpilmaz, ekranin yuksekligini ya da genisligini tam doldurur
            var cardHost = Bleed.On(UI.Stretch(UI.Rect(Root, "CardBgHost")));   // zemin centik seridini de kaplar
            _cardBg = UI.Img(cardHost, "CardBg", Anc.C, 0, 0, 1920, 1080, "Brand/title_card_bg", false);
            UI.Stretch(_cardBg.rectTransform);
            var fitBg = _cardBg.gameObject.AddComponent<AspectRatioFitter>();
            fitBg.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitBg.aspectRatio = 16f / 9f;
            _card = UI.Img(Root, "Card", Anc.C, 0, 0, 1920, 1080, "Brand/title_card", false);
            UI.Stretch(_card.rectTransform);
            _card.preserveAspect = false;
            var fit = _card.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            // "Made with Unity": LR filminden sonra siyah zeminde tek basina
            _mwu = UI.Img(Root, "MadeWithUnity", Anc.C, 0, 0, 820, 140, "Brand/made_with_unity");
            UI.Hit(_bg.rectTransform, () => _skip = true, Sfx.Click).GetComponent<PressFx>().Silent = true;
        }

        bool _skip;

        IEnumerator PlayIntro(System.Action<bool> done)
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "lr_intro.mp4");
            var go = new GameObject("IntroVideo");
            var vp = go.AddComponent<VideoPlayer>();
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam == null) { Destroy(go); done(false); yield break; }
            vp.playOnAwake = false;
            vp.source = VideoSource.Url;
            vp.url = path;
            vp.renderMode = VideoRenderMode.CameraNearPlane;   // 3B sahnenin onunde, arayuzun arkasinda
            vp.targetCamera = cam;
            vp.aspectRatio = VideoAspectRatio.FitOutside;      // tam ekran, kenar bosluksuz
            vp.isLooping = false;
            vp.skipOnDrop = true;
            vp.audioOutputMode = VideoAudioOutputMode.Direct;
            bool failed = false;
            vp.errorReceived += (v, msg) => { failed = true; Debug.LogWarning("[Intro] " + msg); };
            vp.Prepare();
            float wait = 0f;
            while (!vp.isPrepared && !failed && wait < 3f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (failed || !vp.isPrepared) { Destroy(go); done(false); yield break; }
            // Direct ses cikisi AudioListener'i atlar: ana ses ve muzik ayari burada elle uygulanir
            float vol = Mathf.Clamp01(GameSettings.Master) * Mathf.Clamp01(GameSettings.Music);
            for (ushort tr = 0; tr < vp.audioTrackCount; tr++) vp.SetDirectAudioVolume(tr, vol);
            _bg.color = new Color(0, 0, 0, 0f);      // film kameranin arkasinda; siyah perde kalksin
            vp.Play();
            float len = (float)vp.length;
            float t = 0f;
            while (!_skip && !failed && (vp.isPlaying || t < 0.5f) && t < len + 1f) { t += Time.unscaledDeltaTime; yield return null; }
            vp.Stop();
            Destroy(go);
            _bg.color = Color.black;
            done(true);
        }

        public override void OnShow(object arg)
        {
            _logo.canvasRenderer.SetAlpha(0f);
            _card.canvasRenderer.SetAlpha(0f);
            _cardBg.canvasRenderer.SetAlpha(0f);
            _mwu.canvasRenderer.SetAlpha(0f);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return null;
            // 1) LR acilis filmi (StreamingAssets/lr_intro.mp4, 1080p, sesli). Yoksa/acilmazsa eski logo animasyonu.
            bool played = false;
            yield return PlayIntro(ok => played = ok);
            float t = 0f;
            if (!played)
            {
                while (t < 2.0f && !_skip)
                {
                    t += Time.unscaledDeltaTime;
                    float a = t < 0.6f ? t / 0.6f : (t > 1.6f ? 1f - (t - 1.6f) / 0.4f : 1f);
                    _logo.canvasRenderer.SetAlpha(Mathf.Clamp01(a));
                    _logo.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.03f, Mathf.Clamp01(t / 2f));
                    yield return null;
                }
                _logo.canvasRenderer.SetAlpha(0f);
                if (t < 0.4f) AudioSynth.I.Play(Sfx.Whoosh, 0.5f);
            }
            // 2) Made with Unity (her zaman gorunur, en az 1,2 sn)
            _skip = false;
            t = 0f;
            while (t < 2.4f && !(_skip && t > 1.2f))
            {
                t += Time.unscaledDeltaTime;
                float a = t < 0.5f ? t / 0.5f : (t > 1.9f ? 1f - (t - 1.9f) / 0.5f : 1f);
                _mwu.canvasRenderer.SetAlpha(Mathf.Clamp01(a));
                yield return null;
            }
            _mwu.canvasRenderer.SetAlpha(0f);
            // 3) baslik karti
            t = 0f;
            _skip = false;
            // baslik karti film atlansa bile her zaman en az 1,6 sn gorunur
            while (t < 2.8f && !(_skip && t > 1.6f))
            {
                t += Time.unscaledDeltaTime;
                float a = t < 0.5f ? t / 0.5f : (t > 2.4f ? 1f - (t - 2.4f) / 0.4f : 1f);
                _card.canvasRenderer.SetAlpha(Mathf.Clamp01(a)); _cardBg.canvasRenderer.SetAlpha(Mathf.Clamp01(a));
                yield return null;
            }
            _card.canvasRenderer.SetAlpha(0f); _cardBg.canvasRenderer.SetAlpha(0f);
            GameFlow.ReturnToGarage("garage", "first");
        }
    }

    public sealed class ScreenLoading : UIScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return false; } }
        Image _fill;
        Text _pct, _status, _tip;
        float _shown, _target;
        float _tipT;
        int _tipI;
        int _lastPct = -1;
        static readonly string[] Tips = { "tip.1", "tip.2", "tip.3", "tip.4", "tip.5", "tip.6", "tip.7", "tip.8" };

        protected override void Build()
        {
            var bgHost = Bleed.On(UI.Stretch(UI.Rect(Root, "BgHost")));   // yukleme gorseli tam ekran (centik dahil)
            var bg = UI.Img(bgHost, "Bg", Anc.C, 0, 0, 1920, 1080, "Brand/loading_bg", false);
            UI.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;   // yeni anahtar gorsel 2560x1440
            var shade = UI.Box(Root, "Shade", Anc.C, 0, 0, 10, 10, Color.white);
            UI.Stretch(shade.rectTransform);
            Bleed.On(shade.rectTransform);
            shade.SetGradient(new Color(0, 0, 0, 0.15f), new Color(0, 0, 0, 0.85f));
            UI.Img(Root, "Logo", Anc.TC, 0, 70, 820, 410, "Brand/game_logo");
            UI.Img(Root, "BarFrame", Anc.BC, 0, 120, 1400, 88, "Brand/bar_frame", false);
            _fill = UI.Img(Root, "BarFill", Anc.BC, 0, 120, 1400, 88, "Brand/bar_fill", false);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.fillOrigin = 0;
            _pct = UI.Label(Root, "Pct", Anc.BC, 560, 212, 200, 50, UI.FBlack, 36, Color.white, TextAnchor.MiddleRight);
            // durum yazisi cubugun sol kenarina hizali (cubuk ortada; genis ekranda sola kaymaz)
            _status = UI.Label(Root, "Status", Anc.BC, -250, 212, 900, 50, UI.FXB, 28, Pal.Grey);
            _tip = UI.Label(Root, "Tip", Anc.BC, 0, 40, 1500, 60, UI.FBold, 24, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);
        }

        public override void OnShow(object arg)
        {
            _shown = 0f; _target = 0f; _lastPct = -1;
            UI.SetKey(_status, arg as string ?? "load.generic");
            _tipI = Random.Range(0, Tips.Length);
            UI.SetKey(_tip, Tips[_tipI]);
            _tipT = 0f;
            Apply();
        }

        public void SetProgress(float p) { _target = Mathf.Max(_target, Mathf.Clamp01(p)); }

        void Update()
        {
            if (!Visible) return;
            _shown = Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime * 1.6f);
            Apply();
            _tipT += Time.unscaledDeltaTime;
            if (_tipT > 4f) { _tipT = 0f; _tipI = (_tipI + 1) % Tips.Length; UI.SetKey(_tip, Tips[_tipI]); }
        }

        void Apply()
        {
            if (_fill == null) return;
            // dolgu gorselinin dolu kismi 28..1573 px (1600 genislikte)
            _fill.fillAmount = (28f + _shown * 1545f) / 1600f;
            int pct = Mathf.RoundToInt(_shown * 100f);
            if (pct != _lastPct) { _lastPct = pct; _pct.text = Loc.T("fmt.pct", pct); }   // her karede yeni dize olusmasin
        }
    }
}
