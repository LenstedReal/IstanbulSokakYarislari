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
            _sub = UI.Label(Root, "Sub", Anc.TL, 100, 58, 600, 28, UI.FBold, 17, Pal.Hex("DFE4EC"));
            UI.Shadow(_sub);
            // ilerleme
            var bar = UI.Box(Root, "Prog", Anc.TL, 660, 24, 700, 10, new Color(0, 0, 0, 0.5f));
            bar.Border = 1f; bar.BorderColor = new Color(1, 1, 1, 0.55f);
            _progFill = UI.Box(bar.transform, "Fill", Anc.ML, 0, 0, 0, 10, Pal.Gold);
            _rMark = UI.Box(bar.transform, "R", Anc.ML, 0, 12, 14, 16, Pal.Grey, 8f);
            _pMark = UI.Box(bar.transform, "P", Anc.ML, 0, -2, 18, 26, Pal.Red2, 10f);
            _pMark.Border = 2f; _pMark.BorderColor = Color.white;
            var dist = UI.Label(bar.transform, "D", Anc.TR, 0, 14, 120, 24, UI.FBold, 15, Pal.Hex("DFE4EC"), TextAnchor.MiddleRight);
            dist.name = "Dist";
            // kronometreler
            _t1 = Stopwatch(20, Pal.Red2, 34);
            _t2 = Stopwatch(66, Pal.Grey, 28);
            // geri bildirim
            _fb = UI.Label(Root, "Fb", Anc.TC, 0, 92, 1000, 64, UI.FBlack, 46, Color.white, TextAnchor.MiddleCenter);
            UI.Shadow(_fb, 3f, 0.9f);
            _fb2 = UI.Label(Root, "Fb2", Anc.TC, 0, 160, 900, 44, UI.FBlack, 30, Pal.Cyan, TextAnchor.MiddleCenter);
            UI.Shadow(_fb2, 2f, 0.9f);
            // kalkis afisi + geri sayim halkasi
            _banner = UI.Rect(Root, "Banner"); UI.Place(_banner, Anc.TC, 0, 96, 900, 110);
            var bb = UI.Box(_banner, "Bg", Anc.TC, 0, 0, 640, 58, new Color(0, 0, 0, 0.62f));
            bb.Border = 2f; bb.BorderColor = Pal.Gold;
            UI.L(bb.transform, "race.keep_green", Anc.C, 0, 0, 620, 54, UI.FBlack, 28, Pal.Gold, TextAnchor.MiddleCenter, true);
            UI.L(_banner, "race.release_hint", Anc.TC, 0, 66, 900, 36, UI.FBold, 19, Color.white, TextAnchor.MiddleCenter);
            _countRing = UI.Rect(Root, "CountRing"); UI.Place(_countRing, Anc.C, 0, -90, 230, 230);
            var cbg = UI.Box(_countRing, "Bg", Anc.C, 0, 0, 200, 200, new Color(0, 0, 0, 0.45f)); cbg.Circle = true;
            _ring = UI.Ring(_countRing, "Ring", Anc.C, 0, 0, 228, 12, Pal.Orange);
            _count = UI.Label(_countRing, "N", Anc.C, 0, 0, 230, 200, UI.FBlack, 120, Color.white, TextAnchor.MiddleCenter);
            UI.Shadow(_count, 3f, 0.9f);
            _skip = UI.L(Root, "race.tap_skip", Anc.BC, 0, 40, 700, 40, UI.FXB, 22, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, true);

            // devir saati
            var tach = UI.Rect(Root, "Tach"); UI.Place(tach, Anc.BC, 0, 10, 400, 400);
            var tbg = UI.Box(tach, "Bg", Anc.C, 0, 0, 360, 360, new Color(0, 0, 0, 0.42f)); tbg.Circle = true;
            var outer = UI.Ring(tach, "Outer", Anc.C, 0, 0, 372, 3, new Color(1, 1, 1, 0.7f), TachFrom, TachTo);
            _rpmArc = UI.Ring(tach, "Rpm", Anc.C, 0, 0, 350, 10, new Color(1, 1, 1, 0.25f), TachFrom, TachTo);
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
            var hub = UI.Box(tach, "Hub", Anc.C, 0, 0, 26, 26, Pal.Red2); hub.Circle = true;
            _speed = UI.Label(tach, "Spd", Anc.C, -30, 70, 200, 70, UI.FBlack, 60, Color.white, TextAnchor.MiddleRight);
            _unit = UI.Label(tach, "Unit", Anc.C, -60, 112, 140, 28, UI.FBold, 18, Pal.Grey, TextAnchor.MiddleRight);
            _gear = UI.Label(tach, "Gear", Anc.C, 74, 68, 110, 80, UI.FBlack, 70, Pal.Gold2, TextAnchor.MiddleCenter);

            // sol buton: FREN/KALKIS KILIDI -> NITRO
            var lrt = UI.Place(UI.Rect(Root, "Left"), Anc.BL, 50, 50, 230, 230);
            _leftBg = lrt.gameObject.AddComponent<Shape>();
            _leftBg.Circle = true; _leftBg.Border = 4f; _leftBg.BorderColor = Color.white;
            _leftBg.raycastTarget = true;
            _left = lrt.gameObject.AddComponent<HoldButton>();
            _nitroRing = UI.Ring(lrt, "NRing", Anc.C, 0, 0, 226, 10, Pal.Gold);
            _nitroIcon = UI.Img(lrt, "NIcon", Anc.C, 0, -30, 74, 74, "Icons/icon_nitro_tupu");
            _leftLbl = UI.Label(lrt, "L", Anc.C, 0, 18, 200, 70, UI.FBlack, 26, Color.white, TextAnchor.MiddleCenter);
            _leftSub = UI.Label(lrt, "S", Anc.C, 0, 64, 200, 30, UI.FBold, 15, Color.white, TextAnchor.MiddleCenter);

            // sag buton: GAZ -> VITES (beyaz oklar)
            var rrt = UI.Place(UI.Rect(Root, "Right"), Anc.BR, 50, 50, 240, 240);
            var rbg = rrt.gameObject.AddComponent<Shape>();
            rbg.Circle = true; rbg.SetFill(new Color(1, 1, 1, 0.10f)); rbg.Border = 4f; rbg.BorderColor = new Color(1, 1, 1, 0.85f);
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
        }

        public override void OnHide()
        {
            if (_rc != null) _rc.Feedback -= OnFeedback;
            Time.timeScale = 1f;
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
            if (n >= 4) { _count.text = Loc.T("race.ready"); _count.fontSize = 46; _ring.SetFill(1f); _ring.ColorA = _ring.ColorB = Pal.Grey; }
            else if (n > 0)
            {
                _count.text = n.ToString(); _count.fontSize = 120;
                float frac = 1f - (_rc.Clock - (RaceController.GoAt - n)) % 1f;
                _ring.SetFill(Mathf.Clamp01(frac)); _ring.ColorA = _ring.ColorB = Pal.Orange; _ring.SetVerticesDirty();
            }
            else { _count.text = Loc.T("race.go"); _count.fontSize = 84; _count.color = Pal.Green; _ring.SetFill(1f); _ring.ColorA = _ring.ColorB = Pal.Green; _ring.SetVerticesDirty(); }
            if (n > 0) _count.color = Color.white;

            // ilerleme ve sureler
            var rv = _rc.S.MainRival;
            float pp = sim.Progress01, rp = rv != null ? rv.Sim.Progress01 : 0f;
            _progFill.rectTransform.sizeDelta = new Vector2(700f * pp, 10f);
            _pMark.rectTransform.anchoredPosition = new Vector2(700f * pp - 9f, 0f);
            _rMark.rectTransform.anchoredPosition = new Vector2(700f * rp - 7f, -12f);
            float tMe = sim.Phase == RacePhase.Finished ? sim.FinishTimeSec : (sim.GoSignaled ? sim.TimeSec : 0f);
            float tRv = rv == null ? 0f : (rv.Sim.Phase == RacePhase.Finished ? rv.Sim.FinishTimeSec : (rv.Sim.GoSignaled ? rv.Sim.TimeSec : 0f));
            _t1.text = Loc.Sec(Mathf.Max(0f, tMe));
            _t2.text = Loc.Sec(Mathf.Max(0f, tRv));

            // devir saati
            float rn = Mathf.Clamp01(sim.RpmNormalized);
            float shown = rn * 8f / 8f;
            _needlePivot.localRotation = Quaternion.Euler(0, 0, Lerp(shown));
            _rpmArc.SetFill(shown);
            var spec = sim.Spec;
            if (sim.Phase == RacePhase.Staging)
            {
                SetArc(_greenArc, spec.LaunchPerfectMin, spec.LaunchPerfectMax);
            }
            else SetArc(_greenArc, spec.ShiftPerfectMin, spec.ShiftPerfectMax);
            _speed.text = Mathf.RoundToInt(GameSettings.SpeedValue(sim.SpeedKmh)).ToString();
            _unit.text = Loc.T(GameSettings.SpeedUnitKey);
            _gear.text = sim.Phase == RacePhase.Staging ? "N" : sim.Gear.ToString();
            _needle.SetFill(sim.OnLimiter ? Pal.Red2 : Color.white);

            // butonlar
            var mode = sim.LeftMode;
            if (mode == LeftButtonMode.Nitro)
            {
                bool ready = sim.NitroCharge >= 1f && !sim.NitroActive;
                _leftBg.SetGradient(ready || sim.NitroActive ? new Color(0.22f, 0.85f, 1f, 0.55f) : new Color(1, 1, 1, 0.1f), ready || sim.NitroActive ? new Color(0.04f, 0.31f, 0.54f, 0.6f) : new Color(1, 1, 1, 0.1f));
                _leftBg.BorderColor = ready || sim.NitroActive ? Pal.Hex("9EEAFF") : new Color(1, 1, 1, 0.85f);
                _nitroRing.gameObject.SetActive(true);
                _nitroIcon.gameObject.SetActive(true);
                float f = sim.NitroActive ? sim.NitroRemainingSec / Mathf.Max(0.01f, spec.NitroDurationSec) : sim.NitroCharge;
                _nitroRing.SetFill(Mathf.Clamp01(f));
                _nitroRing.ColorA = _nitroRing.ColorB = sim.NitroActive ? Pal.Cyan : Pal.Gold;
                _nitroRing.SetVerticesDirty();
                UI.SetKey(_leftLbl, "race.nitro");
                _leftSub.text = sim.NitroActive ? Loc.T("race.nitro_active") : (ready ? Loc.T("race.nitro_ready") : Loc.T("fmt.pct", Mathf.RoundToInt(sim.NitroCharge * 100f)));
                if (sim.NitroActive && _fb2T <= 0f) { _fb2.text = Loc.T("race.nitro_active"); _fb2T = 0.3f; }
            }
            else
            {
                _leftBg.SetGradient(Pal.Hex("FF4A5A", 0.95f), Pal.Hex("8A0010", 0.95f));
                _leftBg.BorderColor = Color.white;
                _nitroRing.gameObject.SetActive(false);
                _nitroIcon.gameObject.SetActive(false);
                UI.SetKey(_leftLbl, mode == LeftButtonMode.Launch ? "race.launch_lock" : "race.brake");
                _leftSub.text = Loc.T(mode == LeftButtonMode.Launch ? "race.hold" : "race.release_go");
            }
            UI.SetKey(_rightLbl, sim.Phase == RacePhase.Staging ? "race.gas" : "race.shift");
            _chev[1].gameObject.SetActive(sim.Phase != RacePhase.Staging);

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
                UIRoot.I.ClosePopup(h); Time.timeScale = 1f; AudioListener.pause = false;
                var s = _rc.S;
                if (s.Mode == RaceMode.PinkSlip || s.Mode == RaceMode.Bet || s.Mode == RaceMode.FourP) { UIRoot.I.Toast("race.no_restart"); Time.timeScale = 0f; AudioListener.pause = true; Pause(); return; }
                foreach (var e in s.Entries) { e.Sim.Reset(e.Spec, Tracks.Get(s.TrackId).Grip); }
                _rc.StartRace();
            }, 28);
            UI.Button(p, "race.quit", Anc.TC, 0, 312, 520, 76, UI.Btn.Red, () =>
            {
                UIRoot.I.ClosePopup(h); Time.timeScale = 1f; AudioListener.pause = false;
                UIRoot.I.Confirm("race.quit", Loc.T("race.quit_body"), "race.quit", () => _rc.Abort(), UI.Btn.Red);
            }, 28);
        }

        public override void OnBack() { Pause(); }
    }
}
