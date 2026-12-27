// LR / Istanbul Sokak Yarislari - Bahis ekrani (videodaki duzen): araclar baslangic cizgisinde kameraya donuk,
// sol ust / sag ust isim plakalari, ortada SIRA SENDE / SIRA RAKIBINDE + TOPLAM BAHIS, yatay bahis seridi,
// KORKUP KAC / BAHSI ARTIR / GOZ AT ve YARIS. Rakip (yapay zeka) esitler, artirir ya da korkup kacar.
using System.Collections;
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class ScreenBet : UIScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return true; } }

        RaceSession _s;
        long _stake, _limit;
        long[] _steps;
        int _selIdx;
        bool _myTurn, _busy, _opening;   // _opening: henuz kimse artirmadi, oyuncu acilis bahsini serbestce secer (azaltabilir)
        bool _over;                      // rakip kacti: oturum bitti, yalnizca garaja donulur
        float _turnTimer;
        Text _turn, _total, _sub, _countdown, _rail0, _rail1, _railSel, _rail3, _rail4, _win;
        RectTransform _rail, _leftCard, _rightCard;
        Button _flee, _raise, _race;
        GameObject _pinkInfo;

        protected override void Build()
        {
            var top = UI.Box(Root, "TopShade", Anc.TC, 0, 0, 1920, 360, Color.white);
            top.rectTransform.anchorMin = new Vector2(0, 1); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 360);
            top.SetGradient(new Color(0, 0, 0, 0.6f), new Color(0, 0, 0, 0f));
            var bot = UI.Box(Root, "BotShade", Anc.BC, 0, 0, 1920, 330, Color.white);
            bot.rectTransform.anchorMin = new Vector2(0, 0); bot.rectTransform.anchorMax = new Vector2(1, 0); bot.rectTransform.sizeDelta = new Vector2(0, 330);
            bot.SetGradient(new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.78f));

            _leftCard = UI.Rect(Root, "Left"); UI.Place(_leftCard, Anc.TL, 28, 26, 600, 230);
            _rightCard = UI.Rect(Root, "Right"); UI.Place(_rightCard, Anc.TR, 28, 26, 600, 230);

            _countdown = UI.Label(Root, "Count", Anc.TC, 0, 264, 620, 46,   // alt yazinin altinda: SIRA yazisiyla cakismaz
                UI.FBlack, 30, Pal.Orange, TextAnchor.MiddleCenter);
            _turn = UI.Label(Root, "Turn", Anc.TC, 0, 58, 640, 50, UI.FBlack, 36, Pal.Gold, TextAnchor.MiddleCenter);
            UI.L(Root, "bet.total", Anc.TC, 0, 108, 500, 30, UI.FBold, 19, Pal.Hex("E8EBF0"), TextAnchor.MiddleCenter, true);
            _total = UI.Label(Root, "Total", Anc.TC, 0, 136, 640, 76, UI.FBlack, 64, Pal.Gold, TextAnchor.MiddleCenter);
            var dv = UI.Rect(Root, "Divider"); UI.Place(dv, Anc.TC, 0, 214, 420, 5);
            for (int i = 0; i < 13; i++) UI.Box(dv, "d", Anc.ML, i * 32.5f, 0, 26, 5, Pal.Gold);
            _sub = UI.Label(Root, "Sub", Anc.TC, 0, 226, 620, 34,   // yan kartlarla (28..628) cakismaz
                UI.FBold, 18, Pal.Grey, TextAnchor.MiddleCenter);

            // bahis seridi
            _rail = UI.Rect(Root, "Rail"); UI.Place(_rail, Anc.TC, 0, 770, 1500, 86);
            var rb = UI.Box(_rail, "Bg", Anc.C, 0, 0, 1500, 86, Color.white);
            rb.SetGradient(new Color(0, 0, 0, 0.55f), new Color(0, 0, 0, 0.55f));
            _rail0 = RailText(-520, 0.45f); _rail1 = RailText(-300, 0.75f); _rail3 = RailText(300, 0.75f); _rail4 = RailText(520, 0.45f);
            var sel = UI.Box(_rail, "Sel", Anc.C, 0, 0, 360, 80, new Color(0, 0, 0, 0.55f));
            sel.Border = 3f; sel.BorderColor = UIX.Gold;
            sel.SetGradient(Pal.A(UIX.Carbon, 0.7f), Pal.A(UIX.Carbon, 0.85f));
            _railSel = UI.Label(sel.transform, "T", Anc.C, 0, 0, 232, 76, UI.FBlack, 42, Pal.Gold, TextAnchor.MiddleCenter);
            var l = UI.Button(sel.transform, "", Anc.ML, 4, 0, 56, 76, UI.Btn.Ghost, () => Step(-1), 0, 0f);
            var lt = UI.Label(l.transform, "A", Anc.C, 0, -2, 56, 76, UI.FBlack, 48, Pal.Gold, TextAnchor.MiddleCenter); lt.text = "‹";
            var r = UI.Button(sel.transform, "", Anc.MR, 4, 0, 56, 76, UI.Btn.Ghost, () => Step(1), 0, 0f);
            var rt = UI.Label(r.transform, "A", Anc.C, 0, -2, 56, 76, UI.FBlack, 48, Pal.Gold, TextAnchor.MiddleCenter); rt.text = "›";
            _win = UI.Label(Root, "Win", Anc.TC, 0, 862, 1000, 34, UI.FBold, 19, Pal.Hex("DFE4EC"), TextAnchor.MiddleCenter);
            _pinkInfo = UI.L(Root, "bet.pink_info", Anc.TC, 0, 780, 1300, 80, UI.FBlack, 30, Pal.Red2, TextAnchor.MiddleCenter, true).gameObject;

            // butonlar
            _flee = UI.Button(Root, "bet.flee", Anc.BL, 40, 44, 330, 84, UI.Btn.Dark, Flee, 30);
            _raise = UI.Button(Root, "bet.raise", Anc.BC, 0, 44, 380, 84, UI.Btn.Gold, Raise, 34);
            _race = UI.Button(Root, "bet.race", Anc.BR, 40, 44, 420, 84, UI.Btn.Gold, Race, 44);
        }

        Text RailText(float x, float alpha)
        {
            var t = UI.Label(_rail, "R", Anc.C, x, 0, 200, 80, UI.FXB, 30, new Color(1, 1, 1, alpha), TextAnchor.MiddleCenter);
            return t;
        }

        void Plate(RectTransform card, RaceEntry e, bool right, Color avA, Color avB, int level, string portrait)
        {
            UI.Clear(card);
            var car = VehicleCatalog.Get(e.CarId);
            var ban = UI.Box(card, "Ban", Anc.TL, 0, 0, 600, 56, Pal.Hex("F4F5F7"), right ? -14f : 14f);
            var nm = UI.Label(ban.transform, "N", right ? Anc.MR : Anc.ML, 112, 0, 380, 50, UI.FBlack, 28, Pal.Ink, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            nm.text = e.Name;
            var lv = UI.Label(ban.transform, "Lv", right ? Anc.ML : Anc.MR, 24, 0, 90, 50, UI.FBold, 17, Pal.Grey2, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            lv.text = Loc.T("lv.short", level);
            var inf = UI.Box(card, "Inf", Anc.TL, 0, 58, 600, 120, Color.white);
            inf.SetGradient(Pal.A(Pal.Hex("17171E"), 0.88f), Pal.A(UIX.Carbon, 0.9f));
            inf.Border = 1f; inf.BorderColor = Pal.A(right ? Pal.Grey : UIX.Crimson, 0.35f);
            UI.Box(inf.transform, "Edge", right ? Anc.TR : Anc.TL, 0, 0, 3, 120, right ? Pal.Grey : UIX.Crimson);
            Anc a = right ? Anc.TR : Anc.TL;
            TextAnchor al = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            var br = UI.Label(inf.transform, "Br", a, 112, 8, 270, 28, UI.FXB, 20, UIX.Gold, al); br.text = "LENSTEDREAL";
            var md = UI.Label(inf.transform, "Md", a, 112, 34, 270, 36, UI.FXB, 26, Color.white, al); md.text = car.Name;
            var st = UI.Label(inf.transform, "St", a, 112, 76, 270, 30,   // PR kutusuyla (ic kenar 390..530) cakismaz
                UI.FBold, 17, Color.white, al);
            st.text = "<color=#FFB800><b>" + Loc.T("bet.weight") + "</b></color> " + Loc.Money((long)e.Spec.MassKg) + " kg   <color=#FFB800><b>" + Loc.T("bet.torque") + "</b></color> " + Mathf.RoundToInt(CarTuning.Profile(e.CarId).PeakTorqueNm * e.Spec.TorqueScale) + " Nm";
            var pr = UI.Label(inf.transform, "PR", right ? Anc.TL : Anc.TR, 70, 30, 140, 60, UI.FBlack, 36, Color.white, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            pr.text = e.PR.ToString();
            UIX.ClassBadge(inf.transform, right ? Anc.TL : Anc.TR, 18, 36, 44, car.Class);
            // avatar: rakip portresi (Rivals/rakip_XX) varsa o, yoksa kask
            Shape av;
            UIX.Avatar(card, "Av", a, 0, -6, 96, portrait, avA, avB, right, out av);
            av.Border = 3f; av.BorderColor = right ? Pal.Hex("E9EBEF") : UIX.Crimson;
        }

        public override void OnShow(object arg)
        {
            _s = arg as RaceSession;
            if (_s == null) return;
            var p = SaveSystem.P;
            var me = _s.PlayerEntry; var rv = _s.MainRival;
            Plate(_leftCard, me, false, Pal.Hex("FF4F60"), Pal.RedDark, p.Level, null);
            int rvIdx = _s.Mode == RaceMode.Career && _s.CareerIndex >= 0 ? Mathf.Clamp(_s.CareerIndex, 0, Career.Count - 1) : UIX.RivalIndex(rv.Name);
            Plate(_rightCard, rv, true, Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), Mathf.Max(1, p.Level + NameHash(rv.Name) % 6 - 2), UIX.RivalPortrait(rvIdx));
            var cls = VehicleCatalog.Get(me.CarId).Class;
            _limit = GameFlow.BetLimit(cls);
            var list = new List<long>();
            long[] baseSteps = { 5000, 10000, 15000, 25000, 40000, 50000, 60000, 80000, 100000, 125000, 150000, 200000, 250000, 300000, 400000, 500000, 600000 };
            // yalnizca cuzdanin karsilayabildigi tutarlar (limit ve nakit): oyuncu parasinin ustune bahis secemez
            long wallet = p.Cash;
            foreach (var v in baseSteps) if (v <= _limit && v <= wallet) list.Add(v);
            if (list.Count == 0 && _s.Mode == RaceMode.Bet)
            {
                _over = true;
                UIRoot.I.TxError(TxResult.NotEnoughCash);
                GameFlow.ReturnToGarage();
                return;
            }
            if (list.Count == 0) list.Add(baseSteps[0]);
            _steps = list.ToArray();
            _stake = _steps[Mathf.Min(1, _steps.Length - 1)];
            _selIdx = IndexOf(_stake);
            _opening = true;
            _myTurn = true; _busy = false; _over = false; _turnTimer = 15f;
            _countdown.text = "";
            bool pink = _s.Mode == RaceMode.PinkSlip;
            _rail.gameObject.SetActive(!pink);
            _win.gameObject.SetActive(!pink);
            _pinkInfo.SetActive(pink);
            _raise.gameObject.SetActive(!pink);
            if (pink) _stake = 0;
            Refresh();
            if (pink) PinkWarning(false);
        }

        /// <summary>Isme bagli sabit sayi: ayni rakip her seferinde ayni huyda ve seviyededir.</summary>
        static int NameHash(string s)
        {
            int h = 17;
            if (s != null) foreach (char c in s) h = unchecked(h * 31 + c);
            return h & 0x7fffffff;
        }

        int IndexOf(long v)
        {
            for (int i = 0; i < _steps.Length; i++) if (_steps[i] >= v) return i;
            return _steps.Length - 1;
        }

        void Step(int d)
        {
            if (_opening)
            {
                // acilista bahis hem artirilir hem azaltilir
                _selIdx = Mathf.Clamp(_selIdx + d, 0, _steps.Length - 1 + (PinkAvail ? 1 : 0));
                if (!PinkSel) _stake = _steps[_selIdx];
                AudioSynth.I.Play(Sfx.Click, 0.5f);
                Refresh();
                return;
            }
            int min = Mathf.Min(IndexOf(_stake) + 1, _steps.Length - 1);
            _selIdx = Mathf.Clamp(_selIdx + d, min, _steps.Length - 1 + (PinkAvail ? 1 : 0));
            Refresh();
        }

        /// <summary>Bahsin son basamagi en yuksek tutara ulastiysa bir sonraki artirma ruhsattir.</summary>
        bool PinkAvail
        {
            get
            {
                if (_s == null || _s.Mode != RaceMode.Bet) return false;
                var me = _s.PlayerEntry; var rv = _s.MainRival;
                return Rewards.PinkSlipAllowed(VehicleCatalog.Get(me.CarId), me.PR, VehicleCatalog.Get(rv.CarId), rv.PR, SaveSystem.P.Cars.Count, 2);
            }
        }
        bool PinkSel { get { return _selIdx >= _steps.Length; } }   // ray uzerinde en yuksek tutarin bir sonrasi: RUHSAT
        string RailLabel(int i) { return i >= _steps.Length ? Loc.T("bet.pink_short") : Loc.Money(_steps[i]); }

        void PinkWarning(bool escalate)
        {
            GameObject h;
            var p = UIRoot.I.Popup(960, 560, null, out h, false);
            UI.Img(p, "Doc", Anc.TC, 0, 26, 110, 110, UIX.Icon("ruhsat", "Icons/icon_ruhsat"));
            UI.L(p, "pink.warn_title", Anc.TC, 0, 146, 900, 60, UI.FBlack, 42, Pal.Red2, TextAnchor.MiddleCenter, true);
            var body = UI.Label(p, "B", Anc.TC, 0, 214, 860, 150, UI.FBold, 26, Color.white, TextAnchor.UpperCenter);
            body.text = Loc.T("pink.warn_body", VehicleCatalog.Get(_s.PlayerEntry.CarId).Name, VehicleCatalog.Get(_s.MainRival.CarId).Name);
            if (escalate)
            {
                // bahis -> ruhsat: vazgecersen para bahsi aynen devam eder
                UI.Button(p, "pink.warn_no", Anc.BL, 40, 34, 360, 76, UI.Btn.Dark, () => UIRoot.I.ClosePopup(h), 28);
                UI.Button(p, "pink.warn_yes", Anc.BR, 40, 34, 440, 76, UI.Btn.Red, () =>
                {
                    UIRoot.I.ClosePopup(h);
                    _s.Mode = RaceMode.PinkSlip;
                    _stake = 0;
                    _rail.gameObject.SetActive(false);
                    _win.gameObject.SetActive(false);
                    _pinkInfo.SetActive(true);
                    _raise.gameObject.SetActive(false);
                    AudioSynth.I.Play(Sfx.Confirm);
                    Refresh();
                    StartCoroutine(StartRaceCountdown());
                }, 28);
            }
            else
            {
                UI.Button(p, "bet.flee", Anc.BL, 40, 34, 360, 76, UI.Btn.Dark, () => { UIRoot.I.ClosePopup(h); _s.PlayerFled = true; RaceController.I.Abort(); }, 28);
                UI.Button(p, "pink.warn_yes", Anc.BR, 40, 34, 440, 76, UI.Btn.Red, () => UIRoot.I.ClosePopup(h), 28);
            }
        }

        void Refresh()
        {
            bool pink = _s.Mode == RaceMode.PinkSlip;
            UI.SetKey(_turn, _myTurn ? "bet.your_turn" : "bet.rival_turn");
            _turn.color = _myTurn ? Pal.Gold : Pal.Hex("E8EBF0");
            if (pink) _total.text = Loc.T("bet.pink_total");
            else _total.text = Loc.Money(_stake);
            var p = SaveSystem.P;
            _sub.text = pink ? Loc.T("bet.pink_sub", VehicleCatalog.Get(_s.MainRival.CarId).Name) :
                Loc.T("bet.sub", Mathf.CeilToInt(Mathf.Max(0f, _turnTimer)), Loc.Money(_limit));
            if (!pink)
            {
                int last = _steps.Length - 1 + (PinkAvail ? 1 : 0);
                _railSel.text = RailLabel(_selIdx);
                _railSel.color = PinkSel ? Pal.Red2 : Pal.Gold;
                _rail0.text = _selIdx - 2 >= 0 ? RailLabel(_selIdx - 2) : "";
                _rail1.text = _selIdx - 1 >= 0 ? RailLabel(_selIdx - 1) : "";
                _rail3.text = _selIdx + 1 <= last ? RailLabel(_selIdx + 1) : "";
                _rail4.text = _selIdx + 2 <= last ? RailLabel(_selIdx + 2) : "";
                _win.text = Loc.T("bet.win_line", Loc.Money(_stake * 2), Loc.Money(p.Cash));
                var rt = _raise.GetComponentInChildren<Text>();
                if (rt != null) UI.SetKey(rt, PinkSel ? "bet.raise_pink" : (_opening ? "bet.place" : "bet.raise"));
                _raise.interactable = _myTurn && !_busy && (PinkSel || _opening || _steps[_selIdx] > _stake);
            }
            // bahis koymadan yarisa gecilmez: acilista once ARTIR ile bahis konur; YARIS yalnizca rakibin artirmasini gormek (ya da ruhsat) icindir
            _race.interactable = _myTurn && !_busy && !_over && (pink || !_opening);
            _flee.interactable = !_busy && !_over;
        }

        void Update()
        {
            if (!Visible || _s == null || _busy || !_myTurn) return;
            float prev = _turnTimer;
            _turnTimer -= Time.unscaledDeltaTime;
            if (Mathf.CeilToInt(prev) != Mathf.CeilToInt(_turnTimer)) Refresh();
            if (_turnTimer <= 0f) TimeUp();
        }

        /// <summary>Sure doldu: secili bahisle yarisa gidilir (nakit yetmezse bahis nakde indirilir). Her karede tekrar calismaz.</summary>
        void TimeUp()
        {
            _turnTimer = 0f;
            if (_busy || _over) return;
            UIRoot.I.CloseAllPopups();
            if (_s.Mode == RaceMode.Bet && SaveSystem.P.Cash < _stake)
            {
                long best = 0;
                for (int i = 0; i < _steps.Length; i++) if (_steps[i] <= SaveSystem.P.Cash) best = _steps[i];
                _stake = best;
                if (best <= 0)
                {   // en dusuk basamaga bile nakit yok: 0 bahisle yarisilmaz, garaja donulur
                    _over = true;
                    UIRoot.I.TxError(TxResult.NotEnoughCash);
                    GameFlow.ReturnToGarage();
                    return;
                }
            }
            if (_s.Mode == RaceMode.Bet && _opening)
            {
                // sure doldu ve henuz bahis konmadi: secili tutar bahis olarak konur, rakip cevap verir
                _opening = false;
                if (PinkSel) _selIdx = _steps.Length - 1;
                _stake = _steps[Mathf.Clamp(_selIdx, 0, _steps.Length - 1)];
                _myTurn = false;
                AudioSynth.I.Play(Sfx.Coin);
                Refresh();
                StartCoroutine(RivalThinks());
                return;
            }
            StartCoroutine(StartRaceCountdown());
        }

        void Flee()
        {
            if (_busy || _over) return;
            UIRoot.I.Confirm("bet.flee_title", Loc.T("bet.flee_body"), "bet.flee", () =>
            {
                if (_busy || _over) return;   // onay beklerken geri sayim basladiysa kacilamaz
                _s.PlayerFled = true;
                RaceController.I.Abort();
            }, UI.Btn.Red);
        }

        void Raise()
        {
            // en yuksek bahisten sonraki son secenek: ruhsatina yaris
            if (PinkSel)
            {
                if (!PinkAvail) { UIRoot.I.Toast("mode.pink.need2"); return; }
                PinkWarning(true);
                return;
            }
            long v = _steps[_selIdx];
            if (v < _stake || (!_opening && v == _stake)) return;
            if (SaveSystem.P.Cash < v) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
            _opening = false;
            _stake = v;
            _myTurn = false;
            AudioSynth.I.Play(Sfx.Coin);
            Refresh();
            StartCoroutine(RivalThinks());
        }

        IEnumerator RivalThinks()
        {
            _busy = true;
            Refresh();
            yield return new WaitForSecondsRealtime(1.4f);
            var me = _s.PlayerEntry; var rv = _s.MainRival;
            float adv = rv.PR - me.PR + rv.Skill * 20f - 10f;
            // rakibin huyu: 0 temkinli (kolay kacar, az artirir), 1 blofcu (zayifken de artirir), 2 sert (neredeyse hic kacmaz)
            int temper = NameHash(rv.Name) / 7 % 3;
            float fleeMax = temper == 0 ? 0.15f : (temper == 1 ? 0.10f : 0.03f);
            float raiseP = temper == 0 ? (adv > 12f ? 0.35f : 0f) : (temper == 1 ? 0.40f : (adv > 0f ? 0.60f : 0.10f));
            float fleeP = Mathf.Clamp((_stake / (float)_limit) * 0.25f - adv / 60f, 0f, fleeMax);   // kacma olasiligi en cok %15 (para dongusu olmasin)
            float roll = Random.value;
            if (roll < fleeP)
            {
                _busy = false;
                RivalFled();
                yield break;
            }
            int idx = IndexOf(_stake);
            // rakip yalnizca oyuncunun karsilayabilecegi bir tutara artirir
            if (idx + 1 < _steps.Length && _steps[idx + 1] <= SaveSystem.P.Cash && Random.value < raiseP)
            {
                _stake = _steps[idx + 1];
                _opening = false;
                AudioSynth.I.Play(Sfx.Coin);
                UIRoot.I.Toast("bet.rival_raised", Loc.Money(_stake));
                _myTurn = true; _busy = false; _turnTimer = 15f;
                _selIdx = Mathf.Min(IndexOf(_stake) + 1, _steps.Length - 1);
                Refresh();
                yield break;
            }
            // esitledi: geri sayim ve yaris
            UIRoot.I.Toast("bet.rival_called");
            yield return StartRaceCountdown();
        }

        void RivalFled()
        {
            _over = true; _busy = true; _myTurn = false;
            Refresh();
            long half = (_stake / 2000L) * 1000L;          // kacan rakip bahsin yarisini oder (bin'e yuvarli)
            _s.Bet = half;
            RaceController.I.RivalFled();
            GameObject h;
            var p = UIRoot.I.Popup(800, 470, null, out h, false);
            UI.Img(p, "Cup", Anc.TC, 0, 30, 100, 100, UIX.Icon("kupa", "Icons/icon_kupa"));
            UI.L(p, "res.won", Anc.TC, 0, 134, 760, 76, UI.FBlack, 64, Pal.Gold, TextAnchor.MiddleCenter, true);
            UI.L(p, "bet.rival_fled", Anc.TC, 0, 214, 760, 40, UI.FBold, 26, Color.white, TextAnchor.MiddleCenter);
            var amt = UI.Label(p, "A", Anc.TC, 0, 262, 760, 40, UI.FXB, 26, Pal.Green, TextAnchor.MiddleCenter);
            amt.text = "+" + Loc.T("cur.cash.n", Loc.Money(half));
            UI.Button(p, "common.ok", Anc.BC, 0, 30, 240, 66, UI.Btn.Gold, () => { UIRoot.I.ClosePopup(h); GameFlow.ReturnToGarage(); }, 30);
        }

        void Race()
        {
            if (_busy || _over) return;
            if (_s.Mode == RaceMode.PinkSlip)
            {
                UIRoot.I.Confirm("bet.pink_confirm_title", Loc.T("bet.pink_confirm", VehicleCatalog.Get(_s.PlayerEntry.CarId).Name), "bet.race", () => { if (_busy || _over) return; StartCoroutine(StartRaceCountdown()); }, UI.Btn.Red);
                return;
            }
            if (_opening) return;   // once bahis konmali
            if (SaveSystem.P.Cash < _stake) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
            StartCoroutine(StartRaceCountdown());
        }

        IEnumerator StartRaceCountdown()
        {
            _busy = true;
            _myTurn = false;
            Refresh();
            for (int i = 3; i >= 1; i--)
            {
                _countdown.text = Loc.T("bet.starts_in", i);
                AudioSynth.I.Play(Sfx.Beep, 0.6f);
                yield return new WaitForSecondsRealtime(1f);
            }
            if (_s.Mode == RaceMode.Bet)
            {
                var p = SaveSystem.P;
                long stake = System.Math.Min(_stake, p.Cash);
                p.Cash -= stake;
                _s.Bet = stake;
                Prog.Notify();
            }
            _busy = false;
            RaceController.I.StartRace();
        }

        public override void OnBack()
        {
            if (_over) { GameFlow.ReturnToGarage(); return; }   // rakip kacti, pencere kapatildi
            Flee();
        }

        public override void OnHide() { StopAllCoroutines(); }
    }
}
