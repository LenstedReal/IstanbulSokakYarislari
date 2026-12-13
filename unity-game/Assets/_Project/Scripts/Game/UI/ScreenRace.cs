// LR / Istanbul Sokak Yarislari - Yaris HUD (videodaki sade beyaz stil): sol ust duraklat + pist adi,
// ust ilerleme cubugu, sag ust iki kronometre (virgullu), ust orta geri bildirim, 0-8 devir saati,
// sol alt FREN/KALKIS KILIDI -> NITRO, sag alt GAZ -> VITES. Geri sayim 3-2-1 + "IBREYI YESIL ALANDA TUT".
using LR.Economy;
using LR.SharedPhysics;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class ScreenRace : UIScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return true; } }

        RaceController _rc;
        Text _gapLbl;
        Text _city, _sub, _t1, _t2, _fb, _fb2, _count, _gear, _speed, _unit, _leftLbl, _leftSub, _rightLbl, _skip, _rpmLbl;
        Shape _progFill, _pMark, _rMark, _needle;
        RectTransform _banner, _countRing, _needlePivot;
        Arc _ring, _greenArc, _redArc, _nitroRing, _rpmArc;
        Shape _leftBg;
        HoldButton _left, _right;
        Image _nitroIcon;
        Shape[] _chev = new Shape[2];
        float _fbT, _fb2T;
        const float TachFrom = 215f, TachTo = -35f;   // derece (0 = sag)
        GameObject _pausePanel;

        // HUD onbellegi: deger degismedikce dize/mesh yeniden uretilmez (karede bellek ayirma yok)
        static readonly string[] IntStr = BuildIntStr(1000);
        static string[] BuildIntStr(int n) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(); return a; }
        static string Int(int v) { return v >= 0 && v < IntStr.Length ? IntStr[v] : v.ToString(); }
        int _cT1 = -1, _cT2 = -1, _cSpd = -1, _cGear = -99, _cCount = -99, _cGap = int.MinValue, _cNitroPct = -1, _cLeftState = -1, _cRightState = -1;
        int _cArc = -1, _cLimiter = -1;
        string _cLang, _cLeftLbl, _cLeftSub;
        bool _cMph;
        string[] _secCache = new string[10000];

        /// <summary>Kronometre metni (yuzde bir saniye) onbellekten; dil degisince sifirlanir.</summary>
        string SecText(float t)
        {
            int cs = Mathf.RoundToInt(Mathf.Max(0f, t) * 100f);
            if (cs >= _secCache.Length) return Loc.Sec(t);
            var v = _secCache[cs];
            if (v == null) { v = (cs / 100f).ToString("0.00", Loc.Culture); _secCache[cs] = v; }
            return v;
        }

        void ResetHudCache()
        {
            _cT1 = _cT2 = _cSpd = _cNitroPct = _cLeftState = _cRightState = _cArc = _cLimiter = -1;
            _cGear = _cCount = -99; _cGap = int.MinValue;
            _cLeftLbl = null; _cLeftSub = null;
            if (_cLang != Loc.Lang) { _cLang = Loc.Lang; _secCache = new string[10000]; }
            _cMph = GameSettings.Mph;
        }

        protected override void Build()
        {
            // ust: duraklat + pist
            var pause = UI.Box(Root, "Pause", Anc.TL, 22, 20, 60, 60, new Color(0, 0, 0, 0.45f));
            pause.Circle = true; pause.Border = 3f; pause.BorderColor = new Color(1, 1, 1, 0.85f);
            UI.Box(pause.transform, "B1", Anc.C, -8, 0, 8, 22, Color.white);
            UI.Box(pause.transform, "B2", Anc.C, 8, 0, 8, 22, Color.white);
            UI.Hit(pause.rectTransform, Pause);
            _city = UI.Label(Root, "City", Anc.TL, 98, 16, 540, 44, UI.FBlack, 34, Color.white);
            UI.Shadow(_city);
            _sub = UI.Label(Root, "Sub", Anc.TL, 100, 58, 550, 28, UI.FBold, 17, Pal.Hex("DFE4EC"));   // ilerleme cubugu/fark yazisi (x 660) ile cakismaz
            UI.Shadow(_sub);
            // ilerleme
            var bar = UI.Box(Root, "Prog", Anc.TL, 660, 24, 700, 10, Pal.Hex("0B0B0F", 0.72f));
            bar.Border = 1.5f; bar.BorderColor = Pal.Hex("E3263A", 0.85f);
            _progFill = UI.Box(bar.transform, "Fill", Anc.ML, 0, 0, 0, 10, Pal.Gold);
            _progFill.SetGradient(Pal.Hex("F2B33D"), Pal.Hex("E3263A"));
            _rMark = UI.Box(bar.transform, "R", Anc.ML, 0, 12, 14, 16, Pal.Grey, 8f);
            _pMark = UI.Box(bar.transform, "P", Anc.ML, 0, -2, 18, 26, Pal.Red2, 10f);
            _pMark.Border = 2f; _pMark.BorderColor = Color.white;
            var dist = UI.Label(bar.transform, "D", Anc.TR, 0, 14, 120, 24, UI.FBold, 15, Pal.Hex("DFE4EC"), TextAnchor.MiddleRight);
            dist.name = "Dist";
            _gapLbl = UI.Label(Root, "Gap", Anc.TL, 660, 42, 520, 32, UI.FBlack, 22, Color.white, TextAnchor.MiddleLeft);   // ilerleme cubugunun alti, mesafe etiketiyle cakismaz
            UI.Shadow(_gapLbl);
            // kronometreler
            _t1 = Stopwatch(20, Pal.Red2, 34);
            _t2 = Stopwatch(66, Pal.Grey, 28);
            // geri bildirim
            _fb = UI.Label(Root, "Fb", Anc.TC, 0, 214, 1000, 64,   // kalkis afisinin (96..206) altinda: ust uste binmez
                UI.FBlack, 46, Color.white, TextAnchor.MiddleCenter);
            UI.Shadow(_fb, 3f, 0.9f);
            _fb2 = UI.Label(Root, "Fb2", Anc.TC, 0, 280, 900, 44, UI.FBlack, 30, Pal.Cyan, TextAnchor.MiddleCenter);
            UI.Shadow(_fb2, 2f, 0.9f);
            // kalkis afisi + geri sayim halkasi
            _banner = UI.Rect(Root, "Banner"); UI.Place(_banner, Anc.TC, 0, 96, 900, 110);
            var bb = UI.Box(_banner, "Bg", Anc.TC, 0, 0, 640, 58, new Color(0, 0, 0, 0.62f));
            bb.Border = 2f; bb.BorderColor = Pal.Gold;
            UI.L(bb.transform, "race.keep_green", Anc.C, 0, 0, 620, 54, UI.FBlack, 28, Pal.Gold, TextAnchor.MiddleCenter, true);
            UI.L(_banner, "race.release_hint", Anc.TC, 0, 66, 900, 36, UI.FBold, 19, Color.white, TextAnchor.MiddleCenter);
            _countRing = UI.Rect(Root, "CountRing"); UI.Place(_countRing, Anc.C, 0, -90, 230, 230);
            var cbg = UI.Box(_countRing, "Bg", Anc.C, 0, 0, 200, 200, new Color(0, 0, 0, 0.45f)); cbg.Circle = true;
            _ring = UI.Ring(_countRing, "Ring", Anc.C, 0, 0, 228, 12, Pal.Red2);
            _count = UI.Label(_countRing, "N", Anc.C, 0, 0, 230, 200, UI.FBlack, 120, Color.white, TextAnchor.MiddleCenter);
            UI.Shadow(_count, 3f, 0.9f);
            _skip = UI.L(Root, "race.tap_skip", Anc.BC, 0, 424, 700, 40, UI.FXB, 22, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, true);

            // devir saati
            var tach = UI.Rect(Root, "Tach"); UI.Place(tach, Anc.BC, 0, 10, 400, 400);
            var glow = UI.Ring(tach, "Glow", Anc.C, 0, 0, 392, 14, Pal.Hex("E3263A", 0.22f));
            var tbg = UI.Box(tach, "Bg", Anc.C, 0, 0, 372, 372, Color.white); tbg.Circle = true;
            tbg.SetGradient(Pal.Hex("1A1C22", 0.86f), Pal.Hex("07080B", 0.92f));
            var rim = UI.Ring(tach, "Rim", Anc.C, 0, 0, 380, 5, Pal.Hex("E3263A"));
            var inner = UI.Ring(tach, "Inner", Anc.C, 0, 0, 200, 2, Pal.Hex("E3263A", 0.55f));
            var outer = UI.Ring(tach, "Outer", Anc.C, 0, 0, 362, 2, new Color(1, 1, 1, 0.35f), TachFrom, TachTo);
            var track = UI.Ring(tach, "Track", Anc.C, 0, 0, 350, 10, new Color(1, 1, 1, 0.08f), TachFrom, TachTo);
            _rpmArc = UI.Ring(tach, "Rpm", Anc.C, 0, 0, 350, 10, new Color(1, 1, 1, 0.9f), TachFrom, TachTo);
            _rpmArc.ColorA = new Color(1, 1, 1, 0.55f); _rpmArc.ColorB = Pal.Hex("FF4F60");
            _greenArc = UI.Ring(tach, "Green", Anc.C, 0, 0, 350, 14, Pal.Green, TachFrom, TachTo);
            _redArc = UI.Ring(tach, "Red", Anc.C, 0, 0, 350, 14, Pal.Red2, Lerp(0.94f), TachTo);
            for (int i = 0; i <= 8; i++)
            {
                float a = Lerp(i / 8f) * Mathf.Deg2Rad;
                var tk = UI.Box(tach, "Tick" + i, Anc.C, Mathf.Cos(a) * 158f, -Mathf.Sin(a) * 158f, 4, 18, Color.white);
                tk.rectTransform.localRotation = Quaternion.Euler(0, 0, Lerp(i / 8f) - 90f);
                var n = UI.Label(tach, "Num" + i, Anc.C, Mathf.Cos(a) * 126f, -Mathf.Sin(a) * 126f, 44, 36, UI.FBlack, 26, i >= 8 ? Pal.Red2 : Color.white, TextAnchor.MiddleCenter);
                n.text = i.ToString();
                for (int h = 1; h < 4 && i < 8; h++)
                {
                    float ah = Lerp((i + h / 4f) / 8f) * Mathf.Deg2Rad;
                    var sm = UI.Box(tach, "t", Anc.C, Mathf.Cos(ah) * 162f, -Mathf.Sin(ah) * 162f, 2, 9, new Color(1, 1, 1, 0.7f));
                    sm.rectTransform.localRotation = Quaternion.Euler(0, 0, Lerp((i + h / 4f) / 8f) - 90f);
                }
            }
            _rpmLbl = UI.Label(tach, "x1000", Anc.C, 0, -64, 120, 24, UI.FBold, 14, Pal.Grey, TextAnchor.MiddleCenter);
            _rpmLbl.text = "x1000 rpm";
            _needlePivot = UI.Rect(tach, "Needle"); UI.Place(_needlePivot, Anc.C, 0, 0, 10, 10);
            _needle = UI.Box(_needlePivot, "N", Anc.C, 0, 0, 160, 6, Color.white);
            _needle.rectTransform.pivot = new Vector2(0.06f, 0.5f);
            _needle.rectTransform.anchoredPosition = Vector2.zero;
            _needle.SetGradient(Pal.Hex("FF4F60"), Pal.Hex("E3263A"));
            var hub = UI.Box(tach, "Hub", Anc.C, 0, 0, 34, 34, Pal.Hex("15161B")); hub.Circle = true;
            hub.Border = 3f; hub.BorderColor = Pal.Hex("E3263A");
            _speed = UI.Label(tach, "Spd", Anc.C, -48, 70, 170, 70, UI.FBlack, 54, Color.white, TextAnchor.MiddleRight);
            _unit = UI.Label(tach, "Unit", Anc.C, -48, 120, 170, 28, UI.FBold, 18, Pal.Grey, TextAnchor.MiddleRight);
            _gear = UI.Label(tach, "Gear", Anc.C, 94, 68, 76, 80, UI.FBlack, 62, Pal.Gold2, TextAnchor.MiddleCenter);   // hiz ile cakismaz (hiz: -133..37, vites: 56..132)
            var gwin = UI.Box(tach, "GearWin", Anc.C, 94, 70, 80, 84, Pal.Hex("0B0B0F", 0.8f), 0f, 12f);
            gwin.Border = 2.5f; gwin.BorderColor = Pal.Hex("F2B33D"); gwin.raycastTarget = false;
            gwin.transform.SetSiblingIndex(_gear.transform.GetSiblingIndex());

            // sol buton: FREN/KALKIS KILIDI -> NITRO
            var lrt = UI.Place(UI.Rect(Root, "Left"), Anc.BL, 50, 50, 230, 230);
            _leftBg = lrt.gameObject.AddComponent<Shape>();
            _leftBg.Circle = true; _leftBg.Border = 4f; _leftBg.BorderColor = Pal.Hex("E3263A");
            _leftBg.raycastTarget = true;
            _left = lrt.gameObject.AddComponent<HoldButton>();
            _nitroRing = UI.Ring(lrt, "NRing", Anc.C, 0, 0, 226, 10, Pal.Gold);
            _nitroIcon = UI.Img(lrt, "NIcon", Anc.C, 0, -30, 74, 74, "Icons/icon_nitro_tupu");
            _leftLbl = UI.Label(lrt, "L", Anc.C, 0, 18, 200, 70, UI.FBlack, 26, Color.white, TextAnchor.MiddleCenter);
            _leftSub = UI.Label(lrt, "S", Anc.C, 0, 70, 200, 30, UI.FBold, 15, Color.white, TextAnchor.MiddleCenter);

            // sag buton: GAZ -> VITES (beyaz oklar)
            var rrt = UI.Place(UI.Rect(Root, "Right"), Anc.BR, 50, 50, 240, 240);
            var rbg = rrt.gameObject.AddComponent<Shape>();
            rbg.Circle = true; rbg.SetGradient(Pal.Hex("1A1C22", 0.78f), Pal.Hex("07080B", 0.86f)); rbg.Border = 4f; rbg.BorderColor = Pal.Hex("E3263A");
            UI.Ring(rrt, "Glow", Anc.C, 0, 0, 262, 10, Pal.Hex("E3263A", 0.25f));
            rbg.raycastTarget = true;
            _right = rrt.gameObject.AddComponent<HoldButton>();
            for (int i = 0; i < 2; i++)
            {
                _chev[i] = UI.Box(rrt, "Chev" + i, Anc.C, 0, -40 + i * 38, 100, 18, Color.white, 0f);
                _chev[i].rectTransform.localRotation = Quaternion.identity;
                // V seklinde iki kol
                var a = UI.Box(_chev[i].transform, "A", Anc.C, -24, 8, 62, 15, Color.white);
                a.rectTransform.localRotation = Quaternion.Euler(0, 0, 35f);
                var b2 = UI.Box(_chev[i].transform, "B", Anc.C, 24, 8, 62, 15, Color.white);
                b2.rectTransform.localRotation = Quaternion.Euler(0, 0, -35f);
                _chev[i].SetFill(new Color(1, 1, 1, 0f));
            }
            _rightLbl = UI.Label(rrt, "R", Anc.C, 0, 56, 220, 44, UI.FBlack, 26, Color.white, TextAnchor.MiddleCenter);

            // sinematik atlama: tum ekrana dokunma
            var skipHit = UI.Stretch(UI.Rect(Root, "SkipHit"));
            skipHit.SetAsFirstSibling();
            UI.Hit(skipHit, () => { if (_rc != null && _rc.StageNow == RaceStage.Intro) _rc.IntroSkip = true; }).GetComponent<PressFx>().Silent = true;
        }

        static float Lerp(float t) { return Mathf.Lerp(TachFrom, TachTo, Mathf.Clamp01(t)); }

        Text Stopwatch(float y, Color dot, int size)
        {
            var row = UI.Rect(Root, "SW"); UI.Place(row, Anc.TR, 26, y, 260, 44);
            var plate = UI.Box(row, "Plate", Anc.C, -6, 0, 290, 50, Pal.Hex("0B0B0F", 0.72f), 12f);
            plate.Border = 2f; plate.BorderColor = Pal.Hex("E3263A", 0.9f); plate.raycastTarget = false;
            plate.transform.SetAsFirstSibling();
            var d = UI.Box(row, "Dot", Anc.ML, 0, 0, 14, 14, dot); d.Circle = true;
            var ring = UI.Ring(row, "Clock", Anc.ML, 24, 0, 30, 3, Color.white);
            var t = UI.Label(row, "T", Anc.MR, 0, 0, 190, 44, UI.FBlack, size, Color.white, TextAnchor.MiddleRight);
            UI.Shadow(t);
            return t;
        }

        public override void OnShow(object arg)
        {
            _rc = arg as RaceController ?? RaceController.I;
            _rc.LeftBtn = _left;
            _rc.RightBtn = _right;
            _rc.Feedback -= OnFeedback; _rc.Feedback += OnFeedback;
            var s = _rc.S;
            var t = Tracks.Get(s.TrackId);
            UI.SetKey(_city, t.NameKey);
            _sub.text = Loc.T("race.sub", Mathf.RoundToInt(s.Distance), Loc.T(t.Rain ? "weather.rain" : (t.Wet > 0.4f ? "weather.wet" : "weather.dry")), Mathf.RoundToInt(t.Grip * 100f));
            var dist = Root.Find("Prog/Dist");
            if (dist != null) dist.GetComponent<Text>().text = Mathf.RoundToInt(s.Distance) + " m";
            _fb.text = ""; _fb2.text = "";
            if (_pausePanel != null) Destroy(_pausePanel);
            _paused = false;
            ResetHudCache();
            _unit.text = Loc.T(GameSettings.SpeedUnitKey);
        }

        public override void OnHide()
        {
            if (_rc != null) _rc.Feedback -= OnFeedback;
            Time.timeScale = 1f;
            AudioListener.pause = false;   // duraklatilmis yaristan cikista ses kilitli kalmasin
            _paused = false;
        }

        // uygulama arka plana gecince yaris duraklar (geri donuste oyuncu devam'a basar)
        void OnApplicationPause(bool paused)
        {
            if (!paused || _paused || !Visible || _rc == null) return;
            var st = _rc.StageNow;
            if (st == RaceStage.Countdown || st == RaceStage.Racing) Pause();
        }

        void OnFeedback(string key, Color c)
        {
            _fb.text = Loc.T(key);
            _fb.color = c;
            _fbT = 1.3f;
            _fb.rectTransform.localScale = Vector3.one * 1.25f;
        }

        bool _paused;

        void Update()
        {
            if (_paused && _pausePanel == null) { _paused = false; Time.timeScale = 1f; AudioListener.pause = false; }
            if (!Visible || _rc == null || _rc.S == null) return;
            var me = _rc.S.PlayerEntry;
            if (me == null || me.Sim == null) return;
            var sim = me.Sim;
            var st = _rc.StageNow;
            bool intro = st == RaceStage.Intro;
            _skip.gameObject.SetActive(intro);
            bool pre = st == RaceStage.Countdown;
            _banner.gameObject.SetActive(pre && sim.Phase == RacePhase.Staging);
            _countRing.gameObject.SetActive(pre || (st == RaceStage.Racing && _rc.Clock < RaceController.GoAt + 0.6f));
            _left.gameObject.SetActive(!intro);
            _right.gameObject.SetActive(!intro);

            // geri sayim
            int n = _rc.CountNumber;
            bool countChanged = n != _cCount;
            _cCount = n;
            if (n >= 4)
            {
                if (countChanged) { _count.text = Loc.T("race.ready"); _count.fontSize = 46; _ring.ColorA = _ring.ColorB = Pal.Grey; _ring.SetFill(1f); _ring.SetVerticesDirty(); }
            }
            else if (n > 0)
            {
                if (countChanged) { _count.text = Int(n); _count.fontSize = 120; _ring.ColorA = _ring.ColorB = Pal.Red2; _ring.SetVerticesDirty(); }
                float frac = 1f - (_rc.Clock - (RaceController.GoAt - n)) % 1f;
                _ring.SetFill(Mathf.Clamp01(frac));
            }
            else if (countChanged) { _count.text = Loc.T("race.go"); _count.fontSize = 84; _count.color = Pal.Green; _ring.ColorA = _ring.ColorB = Pal.Green; _ring.SetFill(1f); _ring.SetVerticesDirty(); }
            if (n > 0) _count.color = Color.white;

            // ilerleme ve sureler
            var rv = _rc.S.MainRival;
            if (rv != null && rv.Sim == null) rv = null;
            float pp = sim.Progress01, rp = rv != null ? rv.Sim.Progress01 : 0f;
            _progFill.rectTransform.sizeDelta = new Vector2(700f * pp, 10f);
            _pMark.rectTransform.anchoredPosition = new Vector2(700f * pp - 9f, 0f);
            _rMark.rectTransform.anchoredPosition = new Vector2(700f * rp - 7f, -12f);
            float tMe = sim.Phase == RacePhase.Finished ? sim.FinishTimeSec : (sim.GoSignaled ? sim.TimeSec : 0f);
            float tRv = rv == null ? 0f : (rv.Sim.Phase == RacePhase.Finished ? rv.Sim.FinishTimeSec : (rv.Sim.GoSignaled ? rv.Sim.TimeSec : 0f));
            int c1 = Mathf.RoundToInt(Mathf.Max(0f, tMe) * 100f);
            if (c1 != _cT1) { _cT1 = c1; _t1.text = SecText(tMe); }
            // rakip nerede: her an gorunur (onde/geride kac metre); yalnizca 0,1 m degisince yeniden yazilir
            if (rv != null && sim.GoSignaled)
            {
                float gapM = (sim.DistanceM - sim.Spec.StageGapM) - (rv.Sim.DistanceM - rv.Sim.Spec.StageGapM);
                int key = Mathf.Abs(gapM) < 0.5f ? 0 : (gapM > 0f ? 1 : -1) * Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(gapM) * 10f));
                if (key != _cGap)
                {
                    _cGap = key;
                    if (key == 0) { _gapLbl.text = Loc.T("hud.gap_even"); _gapLbl.color = Pal.Gold2; }
                    else if (key > 0) { _gapLbl.text = Loc.T("hud.gap_ahead", gapM.ToString("0.0", Loc.Culture)); _gapLbl.color = Pal.Green; }
                    else { _gapLbl.text = Loc.T("hud.gap_behind", (-gapM).ToString("0.0", Loc.Culture)); _gapLbl.color = Pal.Red2; }
                }
            }
            else if (_cGap != int.MinValue + 1) { _cGap = int.MinValue + 1; _gapLbl.text = ""; }
            int c2 = Mathf.RoundToInt(Mathf.Max(0f, tRv) * 100f);
            if (c2 != _cT2) { _cT2 = c2; _t2.text = SecText(tRv); }

            // devir saati
            float rn = Mathf.Clamp01(sim.RpmNormalized);
            float shown = rn * 8f / 8f;
            _needlePivot.localRotation = Quaternion.Euler(0, 0, Lerp(shown));
            _rpmArc.SetFill(shown);
            var spec = sim.Spec;
            int arcState = sim.Phase == RacePhase.Staging ? 0 : 1;
            if (arcState != _cArc)
            {
                _cArc = arcState;
                if (arcState == 0) SetArc(_greenArc, spec.LaunchPerfectMin, spec.LaunchPerfectMax);
                else SetArc(_greenArc, spec.ShiftPerfectMin, spec.ShiftPerfectMax);
            }
            int spd = Mathf.RoundToInt(GameSettings.SpeedValue(sim.SpeedKmh));
            if (spd != _cSpd) { _cSpd = spd; _speed.text = Int(spd); }
            if (_cMph != GameSettings.Mph) { _cMph = GameSettings.Mph; _unit.text = Loc.T(GameSettings.SpeedUnitKey); }
            int gear = sim.Phase == RacePhase.Staging ? -1 : sim.Gear;
            if (gear != _cGear) { _cGear = gear; _gear.text = gear < 0 ? "N" : Int(gear); }
            int lim = sim.OnLimiter ? 1 : 0;
            if (lim != _cLimiter)
            {
                _cLimiter = lim;
                if (lim == 1) _needle.SetFill(Color.white); else _needle.SetGradient(NeedleA, NeedleB);
            }

            // butonlar
            var mode = sim.LeftMode;
            if (mode == LeftButtonMode.Nitro)
            {
                bool ready = sim.NitroCharge >= 1f && !sim.NitroActive;
                int state = ready || sim.NitroActive ? 1 : 2;
                if (state != _cLeftState)
                {
                    _cLeftState = state;
                    _leftBg.BorderColor = state == 1 ? NitroBorder : RedBorder;
                    if (state == 1) _leftBg.SetGradient(NitroOnA, NitroOnB); else _leftBg.SetGradient(DarkA, DarkB);
                    _nitroRing.gameObject.SetActive(true);
                    _nitroIcon.gameObject.SetActive(true);
                }
                float f = sim.NitroActive ? sim.NitroRemainingSec / Mathf.Max(0.01f, spec.NitroDurationSec) : sim.NitroCharge;
                var rc = sim.NitroActive ? Pal.Cyan : Pal.Gold;
                if (_nitroRing.ColorA != rc) { _nitroRing.ColorA = _nitroRing.ColorB = rc; _nitroRing.SetVerticesDirty(); }
                _nitroRing.SetFill(Mathf.Clamp01(f));
                SetLeftLbl("race.nitro");
                if (sim.NitroActive) SetLeftSub("race.nitro_active");
                else if (ready) SetLeftSub("race.nitro_ready");
                else
                {
                    int pct = Mathf.RoundToInt(sim.NitroCharge * 100f);
                    if (pct != _cNitroPct || _cLeftSub != null) { _cNitroPct = pct; _cLeftSub = null; _leftSub.text = Loc.T("fmt.pct", pct); }
                }
                if (sim.NitroActive && _fb2T <= 0f) { _fb2.text = Loc.T("race.nitro_active"); _fb2T = 0.3f; }
            }
            else
            {
                if (_cLeftState != 0)
                {
                    _cLeftState = 0;
                    _leftBg.SetGradient(LaunchA, LaunchB);
                    _leftBg.BorderColor = GoldBorder;
                    _nitroRing.gameObject.SetActive(false);
                    _nitroIcon.gameObject.SetActive(false);
                }
                bool armed = sim.Armed;
                SetLeftLbl(mode == LeftButtonMode.Launch ? (armed ? "race.locked" : "race.launch_lock") : "race.brake");
                SetLeftSub(mode == LeftButtonMode.Launch && !armed ? "race.hold" : "race.release_go");
            }
            int rightState = sim.Phase == RacePhase.Staging ? 0 : 1;
            if (rightState != _cRightState)
            {
                _cRightState = rightState;
                UI.SetKey(_rightLbl, rightState == 0 ? "race.gas" : "race.shift");
                _chev[1].gameObject.SetActive(rightState == 1);
            }

            // geri bildirim animasyonu
            if (_fbT > 0f)
            {
                _fbT -= Time.unscaledDeltaTime;
                _fb.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.25f, Mathf.Clamp01((_fbT - 1.1f) / 0.2f));
                if (_fbT <= 0f) _fb.text = "";
            }
            if (_fb2T > 0f) { _fb2T -= Time.unscaledDeltaTime; }
            else if (!sim.NitroActive) _fb2.text = "";

            // titresim efekti limiter'da
            if (sim.OnLimiter) _needlePivot.localRotation *= Quaternion.Euler(0, 0, Random.Range(-2f, 2f));
        }

        static readonly Color NeedleA = Pal.Hex("FF4F60"), NeedleB = Pal.Hex("E3263A");
        static readonly Color NitroOnA = new Color(0.22f, 0.85f, 1f, 0.55f), NitroOnB = new Color(0.04f, 0.31f, 0.54f, 0.6f);
        static readonly Color DarkA = Pal.Hex("1A1C22", 0.78f), DarkB = Pal.Hex("07080B", 0.86f);
        static readonly Color LaunchA = Pal.Hex("FF4A5A", 0.95f), LaunchB = Pal.Hex("8A0010", 0.95f);
        static readonly Color NitroBorder = Pal.Hex("9EEAFF"), RedBorder = Pal.Hex("E3263A"), GoldBorder = Pal.Hex("F2B33D");

        void SetLeftLbl(string key)
        {
            if (key == _cLeftLbl) return;
            _cLeftLbl = key;
            UI.SetKey(_leftLbl, key);
        }

        void SetLeftSub(string key)
        {
            if (key == _cLeftSub) return;
            _cLeftSub = key;
            _leftSub.text = Loc.T(key);
        }

        void SetArc(Arc a, float lo, float hi)
        {
            a.From = Lerp(lo); a.To = Lerp(hi); a.Fill = 1f; a.SetVerticesDirty();
        }

        void Pause()
        {
            if (_rc == null || _rc.StageNow == RaceStage.Done) return;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            _paused = true;
            GameObject h;
            var p = UIRoot.I.Popup(760, 470, "race.paused", out h, false);
            _pausePanel = h;
            UI.Button(p, "race.resume", Anc.TC, 0, 120, 520, 84, UI.Btn.Gold, () => { UIRoot.I.ClosePopup(h); Time.timeScale = 1f; AudioListener.pause = false; }, 32);
            UI.Button(p, "race.restart", Anc.TC, 0, 220, 520, 76, UI.Btn.Dark, () =>
            {
                var s = _rc.S;
                // bahisli modlarda yeniden baslatma yok: menu acik ve yaris duraklatilmis kalir
                if (s.Mode == RaceMode.PinkSlip || s.Mode == RaceMode.Bet || s.Mode == RaceMode.FourP) { UIRoot.I.Toast("race.no_restart"); return; }
                UIRoot.I.ClosePopup(h); _pausePanel = null; Time.timeScale = 1f; AudioListener.pause = false; _paused = false;
                _rc.Restart();
            }, 28);
            UI.Button(p, "race.quit", Anc.TC, 0, 312, 520, 76, UI.Btn.Red, () =>
            {
                // onay acikken yaris duraklatilmis kalir; vazgecilirse duraklatma menusune donulur
                var s = _rc.S;
                if (s != null && s.Mode == RaceMode.PinkSlip)
                {
                    // ruhsat yarisindan kacis yok: cikmak araci kaybettirir
                    string carName = VehicleCatalog.Get(s.PlayerEntry.CarId).Name;
                    UIRoot.I.Confirm("race.quit", Loc.T("race.quit_pink_body", carName), "race.quit", () => { UIRoot.I.ClosePopup(h); Time.timeScale = 1f; AudioListener.pause = false; _paused = false; _rc.Forfeit(); }, UI.Btn.Red);
                }
                else UIRoot.I.Confirm("race.quit", Loc.T("race.quit_body"), "race.quit", () => { UIRoot.I.ClosePopup(h); Time.timeScale = 1f; AudioListener.pause = false; _paused = false; _rc.Abort(); }, UI.Btn.Red);
            }, 28);
        }

        public override void OnBack() { Pause(); }
    }
}
