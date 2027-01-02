// LR / Istanbul Sokak Yarislari - Tuval, guvenli alan, ekran yonlendirici (ScreenRouter), ust bar, bildirim ve acilir pencereler.
using System;
using System.Collections;
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LR.Game
{
    public abstract class UIScreen : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        public virtual bool ShowTopBar { get { return true; } }
        public virtual bool ShowBack { get { return true; } }
        public virtual string BackTo { get { return "garage"; } }
        public bool Built { get; private set; }
        protected bool Visible { get { return Root != null && Root.gameObject.activeInHierarchy; } }

        public void EnsureBuilt(RectTransform root)
        {
            if (Built) return;
            Root = root;
            Build();
            Built = true;
        }
        protected abstract void Build();
        public virtual float FadeTime { get { return 0.18f; } }
        public virtual void OnShow(object arg) { }
        public virtual void OnHide() { }
        public virtual void OnBack() { UIRoot.I.Go(BackTo); }
    }

    public sealed class UIRoot : MonoBehaviour
    {
        public static UIRoot I { get; private set; }
        public Canvas Canvas { get; private set; }
        public RectTransform Safe, ScreensLayer, TopLayer, PopupLayer, ToastLayer, FadeLayer;
        public TopBar Top { get; private set; }
        public string CurrentId { get; private set; }
        public UIScreen Current { get; private set; }

        readonly Dictionary<string, UIScreen> _screens = new Dictionary<string, UIScreen>();
        readonly Dictionary<string, RectTransform> _roots = new Dictionary<string, RectTransform>();
        readonly Stack<string> _history = new Stack<string>();
        Shape _fade;
        CanvasScaler _scaler;
        readonly List<GameObject> _popups = new List<GameObject>();

        public void Init()
        {
            I = this;
            UI.Init();
            var cgo = new GameObject("Canvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            cgo.layer = 5;
            Canvas = cgo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            Canvas.pixelPerfect = false;
            _scaler = cgo.AddComponent<CanvasScaler>();
            // olcek guvenli alana gore elle hesaplanir (UpdateScale): guvenli alan her oranda (20:9, 4:3, centik)
            // en az 1920x1080 referans birimi olur, boylece kenara/ortaya yaslanan ogeler ust uste binmez ve tasmaz
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.referenceResolution = new Vector2(1920, 1080);
            _scaler.scaleFactor = 1f;
            cgo.AddComponent<GraphicRaycaster>();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            Safe = UI.Stretch(UI.Rect(cgo.transform, "SafeArea"));
            Safe.gameObject.AddComponent<SafeArea>();
            ScreensLayer = UI.Stretch(UI.Rect(Safe, "Screens"));
            TopLayer = UI.Stretch(UI.Rect(Safe, "TopBar"));
            PopupLayer = UI.Stretch(UI.Rect(Safe, "Popups"));
            ToastLayer = UI.Stretch(UI.Rect(Safe, "Toasts"));
            FadeLayer = UI.Stretch(UI.Rect(cgo.transform, "Fade"));
            _fade = FadeLayer.gameObject.AddComponent<Shape>();
            _fade.SetFill(Color.black);
            _fade.raycastTarget = false;
            _fade.canvasRenderer.SetAlpha(0f);

            Top = TopLayer.gameObject.AddComponent<TopBar>();
            Top.Build(TopLayer);
            TopLayer.gameObject.SetActive(false);
            GameSettings.Changed += ApplyScale;
            ApplyScale();
        }

        void OnDestroy() { GameSettings.Changed -= ApplyScale; }

        void ApplyScale()
        {
            if (_scaler == null) return;
            // arayuz olcek ayari kaldirildi: tek, test edilmis yerlesim (1920x1080 referans)
            _lastScreen = new Vector2(-1f, -1f);
            UpdateScale();
        }

        Vector2 _lastScreen = new Vector2(-1f, -1f);
        Rect _lastSafe;

        /// <summary>Guvenli alanin 1920x1080 referansa sigmasi icin olcek (genis ekranda yukseklik, 4:3'te genislik belirler).</summary>
        void UpdateScale()
        {
            if (_scaler == null) return;
            var scr = new Vector2(Screen.width, Screen.height);
            var sa = Screen.safeArea;
            if (scr == _lastScreen && sa == _lastSafe) return;
            _lastScreen = scr; _lastSafe = sa;
            float w = sa.width >= 1f ? sa.width : scr.x;
            float h = sa.height >= 1f ? sa.height : scr.y;
            if (w <= 0f || h <= 0f) return;
            float k = Mathf.Min(w / 1920f, h / 1080f);
            if (k > 0.01f) _scaler.scaleFactor = k;
        }

        public void Register(string id, UIScreen s)
        {
            _screens[id] = s;
            var rt = UI.Stretch(UI.Rect(ScreensLayer, "Screen_" + id));
            rt.gameObject.SetActive(false);
            _roots[id] = rt;
        }

        public T Get<T>(string id) where T : UIScreen
        {
            UIScreen s;
            return _screens.TryGetValue(id, out s) ? s as T : null;
        }

        public void Go(string id, object arg = null, bool pushHistory = true)
        {
            UIScreen next;
            if (!_screens.TryGetValue(id, out next)) { Debug.LogError("[UI] ekran yok: " + id); return; }
            CloseAllPopups();
            if (Current != null)
            {
                Current.OnHide();
                _roots[CurrentId].gameObject.SetActive(false);
                if (pushHistory && CurrentId != id) _history.Push(CurrentId);
            }
            var root = _roots[id];
            next.EnsureBuilt(root);
            root.gameObject.SetActive(true);
            CurrentId = id; Current = next;
            _openedAt = Time.unscaledTime;
            TopLayer.gameObject.SetActive(next.ShowTopBar);
            if (next.ShowTopBar) Top.Refresh(next.ShowBack);
            next.OnShow(arg);
            StartCoroutine(FadeIn(root, next.FadeTime));
        }

        IEnumerator FadeIn(RectTransform root, float dur)
        {
            var cg = root.GetComponent<CanvasGroup>();
            if (cg == null) cg = root.gameObject.AddComponent<CanvasGroup>();
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float q = Mathf.Clamp01(t / dur);
                cg.alpha = q * q * (3f - 2f * q);
                float z = 1f + 0.018f * (1f - q) * (1f - q);      // yeni ekran cok hafif one gelerek oturur
                root.localScale = new Vector3(z, z, 1f);
                yield return null;
            }
            cg.alpha = 1f;
            root.localScale = Vector3.one;
        }

        public void Back()
        {
            // ekran gecisi (karartma) sirasinda geri tusu yok sayilir: cift gecis / cift coroutine olmasin
            if (_shutter || (_fade != null && _fade.raycastTarget)) return;
            _popups.RemoveAll(p => p == null);
            if (_popups.Count > 0) { ClosePopup(_popups[_popups.Count - 1]); return; }
            if (Current != null && Current.ShowBack) { if (AudioSynth.I != null) AudioSynth.I.Play(Sfx.Back); Current.OnBack(); }
            else if (CurrentId == "garage") Confirm("quit.title", Loc.T("quit.body"), "quit.yes", () => { SaveSystem.SaveNow(); GameSettings.Save(); Application.Quit(); }, UI.Btn.Red);
        }

        // ---------- dokunma kapisi: gecis, film ya da yukleme surerken hicbir dugme calismaz
        float _openedAt = -1f;
        bool _shutter;
        int _wipeRun;
        static int _tapFrame = -1;

        /// <summary>Dokunma su an gecerli mi? Ekran gecisinde, panjurda ve ekran yeni acilirken hayir; ayni karede iki dugme calismaz.</summary>
        public static bool TapOk()
        {
            var r = I;
            if (r == null) return true;
            if (r._shutter || (r._fade != null && r._fade.raycastTarget)) return false;
            if (Time.unscaledTime - r._openedAt < 0.20f) return false;      // onceki ekrana yapilan dokunus yeni ekrandaki dugmeye gecmez
            if (_tapFrame == Time.frameCount) return false;
            _tapFrame = Time.frameCount;
            return true;
        }

        void Update()
        {
            UpdateScale();
            if (_wipeGuard >= 0f) { _wipeGuard -= Mathf.Min(Time.unscaledDeltaTime, 0.1f); if (_wipeGuard < 0f) { _wipeGuard = 0f; WipeOpen(); } }
            if (Input.GetKeyDown(KeyCode.Escape)) Back();   // Android geri tusu
        }

        // ---------- karartma gecisi
        // ---------- egik panjur gecisi
        const int Slats = 7;
        RectTransform[] _slat;

        /// <summary>close: egik seritler ekrani tamamen kapatir; sonra close = false ile ayni yonde akip acilir.</summary>
        public IEnumerator Shutter(bool close)
        {
            float w = Mathf.Max(1920f, FadeLayer.rect.width), h = Mathf.Max(1080f, FadeLayer.rect.height) + 8f;
            const float skew = 260f;
            float step = (w + skew) / Slats;
            if (_slat == null)
            {
                _slat = new RectTransform[Slats];
                for (int i = 0; i < Slats; i++)
                {
                    var s = UI.Box(FadeLayer.parent, "Slat" + i, Anc.C, 0, 0, 10, 10, i % 3 == 1 ? UIX.Neon : UIX.Coal, skew);
                    s.raycastTarget = false;
                    _slat[i] = s.rectTransform;
                    _slat[i].SetAsLastSibling();
                }
            }
            for (int i = 0; i < Slats; i++)
            {
                _slat[i].gameObject.SetActive(true);
                _slat[i].sizeDelta = new Vector2(step + 3f, h);
            }
            _shutter = true;
            int run = ++_wipeRun;      // yeni panjur eskisini gecersiz kilar
            if (close) AudioSynth.I.Play(Sfx.Whoosh, 0.6f);
            const float dur = 0.24f, lag = 0.022f;
            float t = 0f, end = dur + lag * Slats;
            while (true)
            {
                for (int i = 0; i < Slats; i++)
                {
                    float q = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - i * lag) / dur));
                    float dir = (i & 1) == 0 ? 1f : -1f;
                    float y = close ? dir * h * (1f - q) : -dir * h * q;
                    _slat[i].anchoredPosition = new Vector2((i + 0.5f) * step - (w + skew) * 0.5f, y);
                }
                if (t >= end) break;
                t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // agir karede ziplamaz
                yield return null;
                if (run != _wipeRun) yield break;
            }
            if (!close) { for (int i = 0; i < Slats; i++) _slat[i].gameObject.SetActive(false); _shutter = false; }
        }

        // kapat / ac ayri ayri: aradaki is (sahne kurma, arac dizme) panjur arkasinda olur.
        // Arayuz nesnesinde yurur: cagiran durdurulsa da yarida kalmaz; acan olmazsa 12 sn sonra kendiliginden acilir.
        float _wipeGuard = -1f;

        public Coroutine WipeClose()
        {
            _wipeGuard = 12f;
            return StartCoroutine(Shutter(true));
        }

        public void WipeOpen()
        {
            if (_wipeGuard < 0f) return;
            _wipeGuard = -1f;
            StartCoroutine(Shutter(false));
        }

        public IEnumerator FadeTo(float a, float dur)
        {
            _fade.raycastTarget = a > 0.01f;
            float start = _fade.canvasRenderer.GetAlpha();
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                _fade.canvasRenderer.SetAlpha(Mathf.Lerp(start, a, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur))));
                yield return null;
            }
            _fade.canvasRenderer.SetAlpha(a);
        }

        // ---------- bildirim
        public void Toast(string key, params object[] args)
        {
            StartCoroutine(ToastCo(Loc.T(key, args), false));
        }
        public void ToastAchievement(string text) { StartCoroutine(ToastCo(text, true)); }

        readonly List<bool> _toastSlots = new List<bool>();
        readonly HashSet<string> _toastActive = new HashSet<string>();

        IEnumerator ToastCo(string text, bool achievement)
        {
            // ayni yazi zaten ekrandaysa tekrar gosterilmez (art arda dokunusta yigilmasin); en fazla 4 satir
            if (string.IsNullOrEmpty(text) || _toastActive.Contains(text)) yield break;
            if (_toastActive.Count >= 4) yield break;
            _toastActive.Add(text);
            // ayni anda birden cok bildirim ust uste binmesin: bos ilk siraya yerlesir
            int slot = _toastSlots.IndexOf(false);
            if (slot < 0) { slot = _toastSlots.Count; _toastSlots.Add(true); } else _toastSlots[slot] = true;
            var bg = UI.Box(ToastLayer, "Toast", Anc.TC, 0, -90, 760, 78, achievement ? new Color(0.96f, 0.96f, 0.97f) : Pal.A(Pal.Ink, 0.94f), 0f, 14f);
            bg.Border = 2f; bg.BorderColor = achievement ? Pal.Gold : UIX.Neon;
            if (achievement) UI.Img(bg.transform, "I", Anc.ML, 18, 0, 52, 52, "Icons/icon_kupa");
            var t = UI.Label(bg.transform, "T", Anc.ML, achievement ? 84 : 24, 0, achievement ? 650 : 712, 66, UI.FXB, 26, achievement ? Pal.Ink : Color.white, TextAnchor.MiddleLeft);
            t.text = text;
            var rt = bg.rectTransform;
            float y0 = -90f, y1 = 110f + slot * 88f, tt = 0f;   // ust bandin (96) altinda: para/ikonlarin ustune binmez
            if (AudioSynth.I != null) AudioSynth.I.Play(achievement ? Sfx.ShiftPerfect : Sfx.Coin);
            while (tt < 0.25f) { tt += Time.unscaledDeltaTime; rt.anchoredPosition = new Vector2(0, -Mathf.Lerp(y0, y1, Ease(tt / 0.25f))); yield return null; }
            yield return new WaitForSecondsRealtime(2.2f);
            tt = 0f;
            while (tt < 0.25f) { tt += Time.unscaledDeltaTime; rt.anchoredPosition = new Vector2(0, -Mathf.Lerp(y1, y0, tt / 0.25f)); yield return null; }
            Destroy(bg.gameObject);
            if (slot < _toastSlots.Count) _toastSlots[slot] = false;
            _toastActive.Remove(text);
        }

        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        // ---------- acilir pencere
        public RectTransform Popup(float w, float h, string titleKey, out GameObject handle, bool closeButton = true)
        {
            var go = new GameObject("Popup", typeof(RectTransform));
            go.layer = 5;
            var rt = UI.Stretch((RectTransform)go.transform);
            rt.SetParent(PopupLayer, false);
            UI.Stretch(rt);
            var dim = UI.FullDim(rt, 0.74f);
            var panel = UI.Panel(rt, "Panel", Anc.C, 0, 0, w, h);
            panel.Top = Pal.Hex("161B26", 0.97f); panel.Bottom = Pal.Hex("0C0F15", 0.98f);
            // arayuz kiti cercevesi: koyu cam, kizil kenar, altin kose vurgulari (yoksa eski ust cizgi)
            var frame = UI.Sliced("Kit/panel", new Vector4(120, 110, 120, 110));
            if (frame != null)
            {
                panel.Top = new Color(0, 0, 0, 0); panel.Bottom = new Color(0, 0, 0, 0); panel.Border = 0f;
                var fr = UI.Rect(panel.transform, "Frame");
                fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
                fr.offsetMin = new Vector2(-14, -14); fr.offsetMax = new Vector2(14, 14);
                fr.SetAsFirstSibling();
                var fi = fr.gameObject.AddComponent<Image>();
                fi.sprite = frame; fi.type = Image.Type.Sliced; fi.raycastTarget = true;
                fi.pixelsPerUnitMultiplier = 1.15f;
            }
            else UI.Box(panel.transform, "TopLine", Anc.TL, 0, 0, w, 4, UIX.Neon);
            if (!string.IsNullOrEmpty(titleKey))
            {
                UI.Box(panel.transform, "Mark", Anc.TL, 42, 28, 11, 40, UIX.Neon, 12f);
                UI.L(panel.transform, titleKey, Anc.TL, 70, 18, w - 180, 60, UI.FBlack, 38, UIX.Snow, TextAnchor.MiddleLeft, true);
            }
            GameObject self = go;
            if (closeButton)
            {
                var x = UI.Button(panel.transform, "", Anc.TR, 18, 18, 60, 60, UI.Btn.Dark, () => ClosePopup(self), 0, 0f);
                var xt = UI.Label(x.transform, "X", Anc.C, 0, 0, 60, 60, UI.FBlack, 30, Color.white, TextAnchor.MiddleCenter);
                xt.text = "X";
                UI.Hit(dim.rectTransform, () => ClosePopup(self), Sfx.Back);
            }
            handle = go;
            _popups.Add(go);
            StartCoroutine(PopIn(panel.rectTransform));
            return panel.rectTransform;
        }

        IEnumerator PopIn(RectTransform rt)
        {
            float t = 0f;
            while (t < 0.26f && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float q = Mathf.Clamp01(t / 0.26f) - 1f;
                float k = 1f + 2.6f * q * q * q + 1.6f * q * q;   // acilir, hafif fazla buyur, oturur
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.84f, 1f, k);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        public void ClosePopup(GameObject go)
        {
            if (go == null) return;
            if (!_popups.Remove(go)) return;      // zaten kapaniyor
            StartCoroutine(PopOut(go));
        }

        IEnumerator PopOut(GameObject go)
        {
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false; cg.interactable = false;
            var panel = go.transform.Find("Panel") as RectTransform;
            for (float t = 0f; t < 0.14f && go != null; t += Time.unscaledDeltaTime)
            {
                float q = t / 0.14f;
                cg.alpha = 1f - q * q;
                if (panel != null) panel.localScale = Vector3.one * (1f - 0.07f * q);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        public void CloseAllPopups()
        {
            foreach (var p in _popups) if (p != null) Destroy(p);
            _popups.Clear();
        }

        public bool PopupOpen { get { return _popups.Count > 0; } }

        /// <summary>Evet/Hayir onayi.</summary>
        public void Confirm(string titleKey, string bodyText, string yesKey, Action yes, UI.Btn yesStyle = UI.Btn.Gold)
        {
            GameObject h;
            var p = Popup(900, 470, titleKey, out h);
            var body = UI.Label(p, "Body", Anc.TL, 40, 100, 820, 200, UI.FBold, 28, Pal.Grey, TextAnchor.UpperLeft);
            body.text = bodyText;
            UI.Button(p, "common.cancel", Anc.BL, 40, 36, 330, 84, UI.Btn.Dark, () => ClosePopup(h));
            UI.Button(p, yesKey, Anc.BR, 40, 36, 400, 84, yesStyle, () => { ClosePopup(h); if (yes != null) yes(); });
        }

        public void Info(string titleKey, string bodyText)
        {
            GameObject h;
            var p = Popup(900, 470, titleKey, out h);
            var body = UI.Label(p, "Body", Anc.TL, 40, 100, 820, 220, UI.FBold, 28, Pal.Grey, TextAnchor.UpperLeft);
            body.text = bodyText;
            UI.Button(p, "common.ok", Anc.BC, 0, 36, 360, 84, UI.Btn.Gold, () => ClosePopup(h));
        }

        public void TxError(TxResult r)
        {
            if (AudioSynth.I != null) AudioSynth.I.Play(Sfx.Error);
            switch (r)
            {
                case TxResult.NotEnoughCash: Toast("err.cash"); break;
                case TxResult.NotEnoughGold: Toast("err.gold"); break;
                case TxResult.MaxLevel: Toast("err.max"); break;
                case TxResult.NeedProCard: Toast("err.procard"); break;
                case TxResult.LastCar: Toast("err.lastcar"); break;
                case TxResult.Wait: Toast("buyback.wait", Ledger.BuyBackWait(SaveSystem.P, SaveSystem.Today)); break;
                case TxResult.AlreadyOwned: Toast("err.owned"); break;
                default: Toast("err.generic"); break;
            }
        }
    }

    /// <summary>Centik/kamera deligi icin guvenli alan.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        public static Vector2 Min = Vector2.zero, Max = Vector2.one;
        public static int Version;
        Rect _last;
        RectTransform _rt;
        void Awake() { _rt = (RectTransform)transform; Apply(); }
        void Update() { if (Screen.safeArea != _last) Apply(); }
        void Apply()
        {
            var r = Screen.safeArea;
            _last = r;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Vector2 mn = r.position, mx = r.position + r.size;
            mn.x /= Screen.width; mn.y /= Screen.height; mx.x /= Screen.width; mx.y /= Screen.height;
            Min = mn; Max = mx; Version++;
            _rt.anchorMin = mn; _rt.anchorMax = mx;
            _rt.offsetMin = Vector2.zero; _rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Guvenli alanin icindeki bir ogeyi ekranin tamamina tasirir (centik seridi dahil): arka plan, karartma, ust bant.</summary>
    public sealed class Bleed : MonoBehaviour
    {
        public bool Horizontal = true, Vertical = true;
        RectTransform _rt;
        int _ver = -1;
        void Awake() { _rt = (RectTransform)transform; }
        void LateUpdate()
        {
            if (_ver == SafeArea.Version || _rt == null) return;
            _ver = SafeArea.Version;
            Vector2 mn = SafeArea.Min, mx = SafeArea.Max;
            float w = Mathf.Max(0.01f, mx.x - mn.x), h = Mathf.Max(0.01f, mx.y - mn.y);
            var a0 = _rt.anchorMin; var a1 = _rt.anchorMax;
            if (Horizontal) { a0.x = -mn.x / w; a1.x = (1f - mn.x) / w; }
            if (Vertical) { a0.y = -mn.y / h; a1.y = (1f - mn.y) / h; }
            _rt.anchorMin = a0; _rt.anchorMax = a1;
            if (Horizontal) { var o = _rt.offsetMin; o.x = 0; _rt.offsetMin = o; o = _rt.offsetMax; o.x = 0; _rt.offsetMax = o; }
            if (Vertical) { var o = _rt.offsetMin; o.y = 0; _rt.offsetMin = o; o = _rt.offsetMax; o.y = 0; _rt.offsetMax = o; }
        }
        public static T On<T>(T c, bool horizontal = true, bool vertical = true) where T : Component
        {
            var b = c.gameObject.AddComponent<Bleed>(); b.Horizontal = horizontal; b.Vertical = vertical;
            return c;
        }
    }
}
