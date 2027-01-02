// LR filmi -> ortak oyun ve Unity kartı -> yükleme
// ve yukleme ekrani (devir cubugu gercek yuzdeye gore dolar).
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace LR.Game
{
    public sealed class ScreenSplash : UIScreen
    {
        static bool TitleTr { get { return Loc.Lang == "tr"; } }

        /// <summary>Ekrana ve cihaza gore baslik filmi: genis telefon 2400x1080, tablet / katlanir 1440x1080, zayif cihaz 1600x720.
        /// Secilen dosya o cihazda acilmazsa hafif olani denenir.</summary>
        static string[] TitleFilms()
        {
            string n = TitleTr ? "title_tr" : "title_en";
            float w = Mathf.Max(Screen.width, Screen.height), h = Mathf.Max(1, Mathf.Min(Screen.width, Screen.height));
            if (w / h < 1.6f) return new[] { n + "_kare.mp4", n + "_hafif.mp4" };
            if (GameSettings.WeakDevice || h <= 760f) return new[] { n + "_hafif.mp4" };
            return new[] { n + ".mp4", n + "_hafif.mp4" };
        }
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return false; } }
        Image _logo, _card, _unity;
        RectTransform _unityHost;
        Shape _bg;

        protected override void Build()
        {
            _bg = UI.Box(Root, "Bg", Anc.C, 0, 0, 4000, 4000, Color.black);
            _bg.raycastTarget = true;
            _logo = UI.Img(Root, "LR", Anc.C, 0, 0, 520, 520, "Brand/lr_logo");
            // baslik karti tek parca 21:9 gorsel: ekrani her oranda kenardan kenara doldurur (centik seridi dahil).
            // Yazilar ortadaki guvenli bolgede kalir; 16:9 ve 4:3'te yalniz yan cizgiler kirpilir.
            var cardHost = Bleed.On(UI.Stretch(UI.Rect(Root, "CardHost")));
            _card = UI.Img(cardHost, "Card", Anc.C, 0, 0, 2520, 1080, TitleTr ? "Brand/title_card" : "Brand/title_card_en", false);
            UI.Stretch(_card.rectTransform);
            var fit = _card.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2520f / 1080f;
            // Unity logosu filme gomulu degil: ekranin kendi cozunurlugunde cizilir, video sikistirmasi ince ® isaretini ezmez
            _unityHost = Bleed.On(UI.Stretch(UI.Rect(Root, "UnityHost")));   // centik seridi dahil ekranin tam ortasi
            _unity = UI.Img(_unityHost, "MadeWithUnity", Anc.C, 0, 0, 514, 120, "Brand/unity_made");
            _unity.raycastTarget = false;
            UI.Hit(_bg.rectTransform, () => _skip = true, Sfx.Click).GetComponent<PressFx>().Silent = true;
        }

        bool _skip;

        const float UnityIn = 4.20f, UnityOut = 5.50f;   // baslik filminde logonun girdigi ve filmin karardigi an (sn)

        /// <summary>Film 1600x720 tuvalinde tasarlandi ve ekrani tasarak doldurur; logo ayni olcekle damali seridin altina oturur.</summary>
        void PlaceUnity()
        {
            var r = _unityHost.rect;
            float k = Mathf.Max(r.height / 720f, r.width / 1600f);
            bool square = r.height > 0f && r.width / r.height < 1.6f;
            if (square) k = Mathf.Max(r.height / 720f, r.width / 960f);   // 1440x1080 film
            UI.Place(_unity.rectTransform, Anc.C, 0, (square ? 232f : 246f) * k, 343f * k, 80f * k);
        }

        IEnumerator PlayIntro(string file, float volume, System.Action<bool> done, bool title = false)
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, file);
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
            float vol = Mathf.Clamp01(GameSettings.Master) * Mathf.Clamp01(volume);
            for (ushort tr = 0; tr < vp.audioTrackCount; tr++) vp.SetDirectAudioVolume(tr, vol);
            _bg.color = new Color(0, 0, 0, 0f);      // film kameranin arkasinda; siyah perde kalksin
            vp.Play();
            float len = (float)vp.length;
            float t = 0f;
            while (!_skip && !failed && (vp.isPlaying || t < 0.5f) && t < len + 1f)
            {
                t += Time.unscaledDeltaTime;
                if (title)
                {
                    float at = (float)vp.time;
                    PlaceUnity();
                    _unity.canvasRenderer.SetAlpha(Mathf.Clamp01((at - UnityIn) / 0.10f) * (1f - Mathf.Clamp01((at - UnityOut) / 0.25f)));
                }
                yield return null;
            }
            _unity.canvasRenderer.SetAlpha(0f);
            vp.Stop();
            Destroy(go);
            _bg.color = Color.black;
            done(!failed || t > 0.5f);   // cozucu daha basta hata verdiyse siradaki dosya denenir
        }

        public override void OnShow(object arg)
        {
            _logo.canvasRenderer.SetAlpha(0f);
            _card.canvasRenderer.SetAlpha(0f);
            _unity.canvasRenderer.SetAlpha(0f);
            _skip = false;
            StartCoroutine(Run());
        }

        static readonly string[] LangNames = { "TÜRKÇE", "ENGLISH", "DEUTSCH", "ESPAÑOL" };   // Loc.Languages sirasi

        /// <summary>Ilk acilis: dort dil karti. Turkce onceden isaretli gelir; dokununca oyun o dilde surer.</summary>
        IEnumerator PickLanguage()
        {
            var host = UI.Stretch(UI.Rect(Root, "Lang"));
            var group = host.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var mark = UI.Img(host, "Mark", Anc.TC, 0, 90, 150, 150, "Brand/lr_logo");
            mark.raycastTarget = false;
            UI.Label(host, "T1", Anc.TC, 0, 262, 1400, 70, UI.FBlack, 50, UIX.Snow, TextAnchor.MiddleCenter).text = "DİL SEÇ";
            UI.Label(host, "T2", Anc.TC, 0, 326, 1400, 40, UI.FBold, 24, UIX.Dim, TextAnchor.MiddleCenter).text = "Choose language  ·  Sprache wählen  ·  Elige idioma";
            int picked = -1;
            int n = Loc.Languages.Length;
            const float cw = 370f, gap = 36f;
            var cards = new RectTransform[n];
            var tones = new Shape[n];
            for (int i = 0; i < n; i++)
            {
                int k = i;
                bool on = Loc.Languages[i] == Loc.Lang;
                float x = (i - (n - 1) * 0.5f) * (cw + gap);
                var c = UI.Box(host, "Card" + i, Anc.C, x, 90, cw, 400, Color.white, 0f, 30f);
                c.SetGradient(Pal.Hex("1B1E27", 0.96f), Pal.A(UIX.Coal, 0.96f));
                c.Border = on ? 4f : 2f;
                c.BorderColor = on ? UIX.Neon : new Color(1f, 1f, 1f, 0.16f);
                UI.Img(c.transform, "Flag", Anc.TC, 0, 56, 230, 172, "Flags/" + Loc.Languages[i]).raycastTarget = false;
                UI.Label(c.transform, "Name", Anc.BC, 0, 62, cw - 20f, 60, UI.FBlack, 36, UIX.Snow, TextAnchor.MiddleCenter).text = LangNames[i];
                UI.Box(c.transform, "Line", Anc.BC, 0, 40, 150, 5, on ? UIX.Neon : new Color(1f, 1f, 1f, 0.22f), 6f);
                UI.Hit(c.rectTransform, () => { if (picked < 0) picked = k; }, Sfx.Confirm);
                cards[i] = c.rectTransform; tones[i] = c;
            }
            float t = 0f;
            while (picked < 0)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / 0.3f);
                for (int i = 0; i < n; i++)      // kartlar sirayla asagidan yukselir
                {
                    float p = 1f - Mathf.Pow(1f - Mathf.Clamp01((t - 0.08f * i) / 0.45f), 4f);
                    cards[i].anchoredPosition = new Vector2(cards[i].anchoredPosition.x, -90f - 160f * (1f - p));
                }
                yield return null;
            }
            for (int i = 0; i < n; i++)
            {
                tones[i].Border = i == picked ? 5f : 2f;
                tones[i].BorderColor = i == picked ? UIX.Neon : new Color(1f, 1f, 1f, 0.10f);
                tones[i].SetVerticesDirty();
            }
            GameSettings.Language = Loc.Languages[picked];
            GameSettings.LanguageChosen = true;
            Loc.SetLanguage(GameSettings.Language);
            GameSettings.Save();
            for (t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                float p = Mathf.Clamp01(t / 0.45f);
                cards[picked].localScale = Vector3.one * (1f + 0.10f * Mathf.Sin(p * Mathf.PI * 0.5f));
                group.alpha = 1f - Mathf.Clamp01((p - 0.4f) / 0.6f);
                yield return null;
            }
            Destroy(host.gameObject);
        }

        IEnumerator Run()
        {
            yield return null;
            // 1) LR acilis filmi (StreamingAssets/lr_intro.mp4, 1080p, sesli). Yoksa/acilmazsa eski logo animasyonu.
            bool played = false;
            yield return PlayIntro("lr_intro.mp4", GameSettings.Music, ok => played = ok);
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
            if (!GameSettings.LanguageChosen) yield return PickLanguage();
            // 2) Baslik filmi: farlar yanar, arac firlar, oyunun adi carpar (Unity imzasi icinde). Acilmazsa baslik karti.
            _skip = false;
            played = false;
            foreach (var film in TitleFilms())
            {
                yield return PlayIntro(film, GameSettings.Sfx, ok => played = ok, true);
                if (played || _skip) break;
            }
            if (!played)
            {
                _card.sprite = UI.Sprite(TitleTr ? "Brand/title_card" : "Brand/title_card_en");
                _skip = false;
                t = 0f;
                while (t < 3f && !(_skip && t > 1.4f))
                {
                    t += Time.unscaledDeltaTime;
                    float alpha = Mathf.Clamp01(Mathf.Min(t / 0.35f, (3f - t) / 0.35f));
                    _card.canvasRenderer.SetAlpha(alpha);
                    PlaceUnity();
                    _unity.canvasRenderer.SetAlpha(alpha);
                    yield return null;
                }
                _card.canvasRenderer.SetAlpha(0f);
                _unity.canvasRenderer.SetAlpha(0f);
            }
            GameFlow.ReturnToGarage("garage", "first");
        }
    }

    public sealed class ScreenLoading : UIScreen   // devir saati gibi dolan cubuk
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return false; } }
        const int Seg = 56;
        const float BarW = 1680f;
        static readonly Color Off = new Color(1f, 1f, 1f, 0.10f);
        readonly Shape[] _seg = new Shape[Seg];
        readonly Color[] _on = new Color[Seg];
        int _lit;
        Text _pct, _status, _tip;
        float _shown, _target;
        float _tipT;
        int _tipI;
        int _lastPct = -1;
        int _step = -1, _gearN = -1;
        RaceSession _race;
        GameObject _track, _dark;
        Image _lamps;
        RectTransform _where;
        Text _place, _detail, _gear;
        LoadingFx _fx;
        /// <summary>Cubuk doldu ve far patlamasi bitti.</summary>
        public bool Done { get { return _shown >= 1f && (_race != null || _fx.FlashDone); } }
        static readonly string[] GarageSteps = { "load.garage.0", "load.garage.1", "load.garage.2", "load.ready" };
        static readonly string[] TrackSteps = { "load.track.0", "load.track.1", "load.track.2", "load.ready" };
        static readonly string[] Tips = { "tip.1", "tip.2", "tip.3", "tip.4", "tip.5", "tip.6", "tip.7", "tip.8" };

        protected override void Build()
        {
            var bgHost = Bleed.On(UI.Stretch(UI.Rect(Root, "BgHost")));   // yukleme gorseli tam ekran (centik dahil)
            var bg = UI.Img(bgHost, "Bg", Anc.C, 0, 0, 1920, 1080, "Brand/loading_bg", false);
            UI.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;   // yeni anahtar gorsel 1920x1080
            _track = bg.gameObject;
            // oyun acilirken: karanlikta bekleyen arac, yukleme ilerledikce farlari yanar
            _dark = UI.Stretch(UI.Rect(bgHost, "Dark")).gameObject;
            Photo("Brand/loading_bg_off");
            _lamps = Photo("Brand/loading_bg_on");
            var shade = UI.Box(Root, "Shade", Anc.C, 0, 0, 10, 10, Color.white);
            UI.Stretch(shade.rectTransform);
            Bleed.On(shade.rectTransform);
            shade.SetGradient(new Color(0, 0, 0, 0.03f), new Color(0, 0, 0, 0.85f));
            var topShade = UI.Box(Root, "TopShade", Anc.TC, 0, 0, 1920, 430, Color.white);   // sag ustteki yazi parlak gorselde de okunur
            topShade.rectTransform.anchorMin = new Vector2(0, 1); topShade.rectTransform.anchorMax = new Vector2(1, 1); topShade.rectTransform.sizeDelta = new Vector2(0, 430);
            Bleed.On(topShade.rectTransform);
            topShade.raycastTarget = false;
            topShade.SetGradient(new Color(0, 0, 0, 0.82f), new Color(0, 0, 0, 0f));
            // sag ust: nereye gidiyoruz (garaj ya da yaris yeri)
            _where = UI.Rect(Root, "Where"); UI.Place(_where, Anc.TR, 120, 96, 900, 260);
            UI.L(_where, "load.where", Anc.TR, 0, 0, 900, 34, UI.FBold, 22, UIX.Dim, TextAnchor.MiddleRight, true);
            _place = UI.Label(_where, "Place", Anc.TR, 0, 32, 1400, 120, UI.FBlack, 80, UIX.Snow, TextAnchor.MiddleRight);
            _detail = UI.Label(_where, "Detail", Anc.TR, 0, 154, 900, 36, UI.FBold, 24, UIX.Neon, TextAnchor.MiddleRight);
            UI.Box(_where, "Line", Anc.TR, 0, 202, 330, 4, UIX.Neon).raycastTarget = false;
            // devir saati gibi yukselen dilimler: beyaz, turuncu, kirmizi bolge
            var bar = UI.Rect(Root, "Bar");
            UI.Place(bar, Anc.BC, 0, 118, BarW, 80);
            for (int i = 0; i < Seg; i++)
            {
                float q = i / (float)(Seg - 1), h = 18f + 50f * Mathf.Pow(q, 1.9f), step = BarW / Seg;
                _on[i] = q > 0.86f ? Pal.Hex("FF2E1F") : (q > 0.55f ? UIX.Neon : UIX.Snow);
                _seg[i] = UI.Box(bar, "S" + i, Anc.BL, i * step, 0, step - 7f, h, Off, h * 0.26f);
                _seg[i].raycastTarget = false;
            }
            UI.Box(bar, "Rail", Anc.BL, 0, -10, BarW, 2, new Color(1f, 1f, 1f, 0.25f)).raycastTarget = false;
            _pct = UI.Label(Root, "Pct", Anc.BC, BarW * 0.5f - 130f, 206, 260, 80, UI.FBlack, 62, Color.white, TextAnchor.MiddleRight);
            // durum yazisi cubugun sol kenarina hizali (cubuk ortada; genis ekranda sola kaymaz)
            _status = UI.Label(Root, "Status", Anc.BC, 534f - BarW * 0.5f, 198, 900, 50, UI.FXB, 30, UIX.Snow);
            // vites elmasi: yukleme ilerledikce 1'den 6'ya cikar
            var dia = UI.Box(Root, "Gear", Anc.BC, 34f - BarW * 0.5f, 199, 48, 48, UIX.Coal);
            dia.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dia.rectTransform.anchoredPosition = new Vector2(34f - BarW * 0.5f, 223f);
            dia.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            dia.Border = 4f; dia.BorderColor = UIX.Neon;
            dia.raycastTarget = false;
            _gear = UI.Label(Root, "GearT", Anc.BC, 34f - BarW * 0.5f, 198, 60, 50, UI.FBlack, 32, UIX.Snow, TextAnchor.MiddleCenter);
            // devir sayilari
            for (int i = 0; i <= 8; i++)
            {
                var n = UI.Label(Root, "Rpm" + i, Anc.BC, BarW * (i / 8f - 0.5f), 76, 60, 26, UI.FBlack, 18, i >= 7 ? Pal.Hex("FF2E1F") : UIX.Dim, TextAnchor.MiddleCenter);
                n.text = i.ToString();
            }
            _fx = new LoadingFx(shade.rectTransform, bar, _dark.GetComponent<RectTransform>());
            _tip = UI.Label(Root, "Tip", Anc.BC, 0, 14, 1500, 60, UI.FBold, 24, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter);
        }

        Image Photo(string sprite)
        {
            var im = UI.Img(_dark.transform, "P", Anc.C, 0, 0, 1600, 720, sprite, false);
            UI.Stretch(im.rectTransform);
            im.raycastTarget = true;
            var f = im.gameObject.AddComponent<AspectRatioFitter>();
            f.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            f.aspectRatio = 1600f / 720f;
            return im;
        }

        public override void OnShow(object arg)
        {
            _shown = 0f; _target = 0f; _lastPct = -1; _step = -1;
            _race = (arg as string) == "load.track" && RaceController.I != null ? RaceController.I.S : null;
            _track.SetActive(_race != null);
            _dark.SetActive(_race == null);
            if (_race != null)
            {
                _place.text = Loc.Upper(Loc.T(Tracks.Get(_race.TrackId).NameKey));
                _detail.text = Mathf.RoundToInt(_race.Distance) + " M \u00B7 " + Loc.Upper(Loc.T(Weather.PartKey(_race.Part)) + " \u00B7 " + Loc.T(Weather.Key(_race.Weather, _race.Part)));
            }
            else { _place.text = Loc.T("load.place.garage"); _detail.text = Loc.T("load.place.sub"); }
            _tipI = Random.Range(0, Tips.Length);
            UI.SetKey(_tip, Tips[_tipI]);
            _tipT = 0f;
            _fx.Begin(_race != null && _race.Weather == WeatherKind.Rain);   // yagmur yalnizca yagmurlu yarisa giderken
            Apply();
        }

        public void SetProgress(float p) { _target = Mathf.Max(_target, Mathf.Clamp01(p)); }

        void Update()
        {
            if (!Visible) return;
            _shown = Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime * 1.6f);
            Apply();
            float tipQ = Mathf.Clamp01(_shown);
            _fx.Tick(Time.unscaledDeltaTime, BarW * tipQ, 18f + 50f * Mathf.Pow(tipQ, 1.9f), _shown < _target);
            if (_shown >= 1f && _race == null) _fx.Flash();
            _tipT += Time.unscaledDeltaTime;
            if (_tipT > 4f) { _tipT = 0f; _tipI = (_tipI + 1) % Tips.Length; UI.SetKey(_tip, Tips[_tipI]); }
        }

        void Apply()
        {
            if (_pct == null) return;
            // durum yazisi gercek ilerlemeyi izler: garaja giderken garaj, yarisa giderken yaris adimlari
            int step = _shown >= 1f ? 3 : Mathf.Clamp(Mathf.FloorToInt(_shown * 3f), 0, 2);
            int gear = Mathf.Min(6, 1 + Mathf.FloorToInt(_shown * 6f));
            if (gear != _gearN) { _gearN = gear; _gear.text = gear.ToString(); }
            if (step != _step) { _step = step; UI.SetKey(_status, (_race != null ? TrackSteps : GarageSteps)[step]); }
            if (_race == null) _lamps.color = new Color(1f, 1f, 1f, Mathf.Clamp01((_shown - 0.30f) / 0.12f));
            int lit = Mathf.Clamp(Mathf.CeilToInt(_shown * Seg - 0.001f), 0, Seg);
            while (_lit < lit) { _seg[_lit].SetFill(_on[_lit]); _lit++; }        // yalniz degisen dilim yenilenir
            while (_lit > lit) { _lit--; _seg[_lit].SetFill(Off); }
            int pct = _shown >= 1f ? 100 : Mathf.Min(99, Mathf.FloorToInt(_shown * 100f));
            if (pct != _lastPct) { _lastPct = pct; _pct.text = Loc.T("fmt.pct", pct); }   // her karede yeni dize olusmasin
        }
    }
}
