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
        GameObject _pinkInfo, _callBar;
        Text _callAmt;
        readonly List<Shape> _ticks = new List<Shape>();   // SURE seridi: 13 parca, sira ilerledikce soner
        float _shown;                                      // ekranda sayan bahis tutari
        bool _arriving;                                    // araclar henuz yanasiyor
        bool _choosing, _swapping;                         // bahisten once rakip secimi / yeni arac yukleniyor
        RivalStrip _strip;
        BetChat _chat;                                     // hazir cumleli kucuk sohbet
        Button _challenge, _leave;
        Text _totalCap, _note, _head;
        RectTransform _reel, _pot;
        readonly List<GameObject> _fill = new List<GameObject>();      // kasanin uc doluluk hali
        GameObject _divider;

        protected override void Build()
        {
            var top = UI.Box(Root, "TopShade", Anc.TC, 0, 0, 1920, 360, Color.white);
            top.rectTransform.anchorMin = new Vector2(0, 1); top.rectTransform.anchorMax = new Vector2(1, 1); top.rectTransform.sizeDelta = new Vector2(0, 360);
            top.SetGradient(new Color(0, 0, 0, 0.6f), new Color(0, 0, 0, 0f));
            var bot = UI.Box(Root, "BotShade", Anc.BC, 0, 0, 1920, 330, Color.white);
            bot.rectTransform.anchorMin = new Vector2(0, 0); bot.rectTransform.anchorMax = new Vector2(1, 0); bot.rectTransform.sizeDelta = new Vector2(0, 290);
            bot.SetGradient(new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.94f));

            _leftCard = UI.Rect(Root, "Left"); UI.Place(_leftCard, Anc.TL, 28, 26, 600, 230);
            _rightCard = UI.Rect(Root, "Right"); UI.Place(_rightCard, Anc.TR, 28, 26, 600, 230);

            // orta plaka: arkadaki tavan lambasi parlakken de yazilar okunur
            var mid = UI.Box(Root, "Mid", Anc.TC, 0, 26, 600, 190, Color.white, 20f);
            UI.Box(mid.transform, "HeadLine", Anc.BC, 0, 0, 560, 3, Pal.A(UIX.Neon, 0.7f));
            mid.SetGradient(Pal.A(UIX.Coal, 0.9f), Pal.A(UIX.Coal, 0.72f));

            _countdown = UI.Label(Root, "Count", Anc.TC, 0, 228, 620, 46,   // alt yazinin altinda: SIRA yazisiyla cakismaz
                UI.FBlack, 30, UIX.Neon, TextAnchor.MiddleCenter);
            UI.Shadow(_countdown);
            _head = UI.L(Root, "bet.title", Anc.TC, 0, 34, 560, 34, UI.FXB, 24, UIX.Snow, TextAnchor.MiddleCenter, true);
            _turn = UI.Label(Root, "Turn", Anc.TC, 0, 70, 560, 54, UI.FBlack, 40, UIX.Neon, TextAnchor.MiddleCenter);
            // ortadaki acik para kasasi: iki aracin arasinda durur, bahis buyudukce jetonla dolar
            _pot = UI.Rect(Root, "Pot"); UI.Place(_pot, Anc.C, 0, -6, 560, 440);
            for (int i = 0; i < 3; i++) _fill.Add(UI.Img(_pot, "Kasa" + i, Anc.TC, 0, 0, 380, 330, "Kit/kasa_" + (i + 1)).gameObject);
            _totalCap = UI.L(_pot, "bet.total", Anc.BC, 0, 92, 420, 32, UI.FXB, 24, UIX.Neon, TextAnchor.MiddleCenter, true);
            UI.Shadow(_totalCap);
            _total = UI.Label(_pot, "Total", Anc.BC, 0, 6, 560, 92, UI.FBlack, 78, UIX.Snow, TextAnchor.MiddleCenter);
            UI.Shadow(_total, 3f, 0.9f);
            var dv = UI.Rect(Root, "Divider"); UI.Place(dv, Anc.TC, 0, 134, 420, 6); _divider = dv.gameObject;
            for (int i = 0; i < 13; i++) _ticks.Add(UI.Box(dv, "d", Anc.ML, i * 32.5f, 0, 22, 6, UIX.Neon, 6f));
            _sub = UI.Label(Root, "Sub", Anc.TC, 0, 154, 560, 40,   // yan kartlarla (28..628) cakismaz
                UI.FBold, 22, UIX.Snow, TextAnchor.MiddleCenter);

            // bahis seridi (alt kenara bagli: 4:3 ekranda da dugmelerin hemen ustunde)
            _rail = UI.Rect(Root, "Rail"); UI.Place(_rail, Anc.BC, 0, 136, 1180, 74);
            _reel = UI.Rect(_rail, "Reel"); UI.Place(_reel, Anc.C, 0, 0, 1180, 74);
            _rail0 = RailText(-460, 0.55f, -2); _rail1 = RailText(-264, 0.9f, -1); _rail3 = RailText(264, 0.9f, 1); _rail4 = RailText(460, 0.55f, 2);
            var sel = UI.Box(_rail, "Sel", Anc.C, 0, 0, 300, 74, UIX.Coal, 18f);
            sel.Border = 4f; sel.BorderColor = UIX.Neon;
            sel.SetGradient(Pal.Hex("1D2029", 0.98f), Pal.A(UIX.Coal, 0.98f));
            _railSel = UI.Label(sel.transform, "T", Anc.C, 0, 0, 262, 66, UI.FBlack, 42, UIX.Snow, TextAnchor.MiddleCenter);
            _win = UI.Label(Root, "Win", Anc.BC, 0, 212, 1060, 36, UI.FBold, 22, UIX.Snow, TextAnchor.MiddleCenter);
            UI.Shadow(_win);
            _pinkInfo = UI.L(Root, "bet.pink_info", Anc.BC, 0, 150, 1060, 80, UI.FBlack, 30, Pal.Red2, TextAnchor.MiddleCenter, true).gameObject;
            UI.Shadow(_pinkInfo.GetComponent<Text>());

            // butonlar
            _flee = UI.Button(Root, "bet.flee", Anc.BL, 40, 44, 380, 84, UI.Btn.Dark, Flee, 30);
            _raise = UI.Button(Root, "bet.raise", Anc.BC, 0, 44, 380, 84, UI.Btn.Gold, Raise, 34);
            _race = UI.Button(Root, "bet.race", Anc.BR, 40, 44, 380, 84, UI.Btn.Gold, Race, 44);
            // rakip yukseltince: YARIS dugmesinin ustunde GOR VE YARIS + tutar
            var cb = UI.Box(Root, "Call", Anc.BR, 40, 134, 380, 44, Pal.A(UIX.Coal, 0.92f), 14f);
            UI.L(cb.transform, "bet.call", Anc.ML, 22, 0, 196, 40, UI.FXB, 20, UIX.Neon, TextAnchor.MiddleLeft, true);
            _callAmt = UI.Label(cb.transform, "A", Anc.MR, 22, 0, 160, 40, UI.FBlack, 24, UIX.Snow, TextAnchor.MiddleRight);
            _callBar = cb.gameObject;
            _note = UI.L(Root, "bet.note", Anc.BC, 0, 8, 1300, 28, UI.FBold, 17, UIX.Snow, TextAnchor.MiddleCenter);
            UI.Shadow(_note);
            // rakip secimi: orta plakada MEYDAN OKU, altta rakip seridi
            _challenge = UI.Button(Root, "bet.challenge", Anc.TC, 0, 142, 460, 96, UI.Btn.Gold, Challenge, 38);
            _leave = UI.Button(Root, "bet.leave", Anc.BL, 40, 194, 260, 64, UI.Btn.Dark, Leave, 24);
            _strip = RivalStrip.Create(Root, PickRival);
            // tutar parmakla kaydirilir: ekranin neresinden cekilirse cekilsin serit birlikte kayar
            Swipe.On(Root, d => { if (CanStep) Step(d); }, 196f, x => _reel.anchoredPosition = new Vector2(CanStep ? x : 0f, 0f));
            _chat = BetChat.Create(Root);
        }

        Text RailText(float x, float alpha, int step)
        {
            var t = UI.Label(_reel, "R", Anc.C, x, 0, 180, 70, UI.FXB, 32, new Color(1, 1, 1, alpha), TextAnchor.MiddleCenter);
            t.raycastTarget = true;
            UI.Hit(t.rectTransform, () => { if (t.text != "") Step(step); });
            return t;
        }

        void Plate(RectTransform card, RaceEntry e, bool right, Color avA, Color avB, int level, string portrait)
        {
            UI.Clear(card);
            var car = VehicleCatalog.Get(e.CarId);
            Color tone = right ? UIX.Dim : UIX.Neon;
            var ban = UI.Box(card, "Ban", Anc.TL, 0, 0, 600, 56, Pal.A(UIX.Coal, 0.92f), right ? -14f : 14f);
            UI.Box(ban.transform, "Line", Anc.BC, right ? 7f : -7f, 0, 600, 4, tone);
            var nm = UI.Label(ban.transform, "N", right ? Anc.MR : Anc.ML, 112, 0, 380, 50, UI.FBlack, 30, UIX.Snow, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            nm.text = e.Name;
            var lv = UI.Label(ban.transform, "Lv", right ? Anc.ML : Anc.MR, 24, 0, 90, 50, UI.FBold, 17, UIX.Dim, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            lv.text = Loc.T("lv.short", level);
            var inf = UI.Box(card, "Inf", Anc.TL, 0, 60, 600, 118, Color.white);
            inf.SetGradient(Pal.Hex("1D2029", 0.88f), Pal.A(UIX.Coal, 0.9f));
            UI.Box(inf.transform, "Edge", right ? Anc.TR : Anc.TL, 0, 0, 4, 118, tone);
            Anc a = right ? Anc.TR : Anc.TL;
            TextAnchor al = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            var br = UI.Label(inf.transform, "Br", a, 112, 8, 270, 28, UI.FXB, 18, UIX.Dim, al); br.text = "LENSTEDREAL";
            var md = UI.Label(inf.transform, "Md", a, 112, 34, 270, 36, UI.FXB, 26, Color.white, al); md.text = car.Name;
            var st = UI.Label(inf.transform, "St", a, 112, 76, 270, 30,   // PR kutusuyla (ic kenar 390..530) cakismaz
                UI.FBold, 17, Color.white, al);
            float bhp, bnm; CarTuning.Peak(e.Spec, out bhp, out bnm);
            st.text = "<color=#FF6A1A><b>" + Loc.T("stat.hp") + "</b></color> " + Mathf.RoundToInt(bhp) + " " + Loc.T("unit.hp") + "   <color=#FF6A1A><b>" + Loc.T("bet.torque") + "</b></color> " + Mathf.RoundToInt(bnm) + " Nm";
            var pr = UI.Label(inf.transform, "PR", right ? Anc.TL : Anc.TR, 70, 30, 140, 60, UI.FBlack, 36, Color.white, right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            pr.text = e.PR.ToString();
            UIX.ClassBadge(inf.transform, right ? Anc.TL : Anc.TR, 18, 36, 44, car.Class);
            // avatar: rakip portresi (Rivals/rakip_XX) varsa o, yoksa kask
            Shape av;
            UIX.Avatar(card, "Av", a, 0, -6, 96, portrait, avA, avB, right, out av);
            av.Border = 3f; av.BorderColor = tone;
        }

        public override void OnShow(object arg)
        {
            _s = arg as RaceSession;
            if (_s == null) return;
            var p = SaveSystem.P;
            var me = _s.PlayerEntry; var rv = _s.MainRival;
            Plate(_leftCard, me, false, Pal.Hex("FF9A52"), Pal.Hex("A63A06"), p.Level, null);
            RivalPlate(rv);
            _choosing = false; _swapping = false;
            _strip.Hide();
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
            _shown = 0f;
            Refresh();
            _chat.Begin(rv != null ? Temper(rv.Name) : 0);
            SlideIn.Play(_leftCard, -640f, 0f, 0.35f);
            SlideIn.Play(_rightCard, 640f, 0f, 0.65f);
            if (_s.Mode == RaceMode.Bet && rv != null) BeginChoosing();
            else StartCoroutine(Arrive(pink));
        }

        void RivalPlate(RaceEntry rv)
        {
            // kariyerde yalniz bolum patronu (4. yaris) kendi portresiyle gelir
            int rvIdx = _s.Mode == RaceMode.Career && _s.CareerIndex >= 0 && _s.CareerStep >= 3 ? Mathf.Clamp(_s.CareerIndex, 0, Career.Count - 1) : UIX.RivalIndex(rv.Name);
            Plate(_rightCard, rv, true, Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), Mathf.Max(1, SaveSystem.P.Level + NameHash(rv.Name) % 6 - 2), UIX.RivalPortrait(rvIdx));
        }

        // ---------- rakip secimi: sure islemez, ortada jeton yoktur
        void BeginChoosing()
        {
            _choosing = true; _swapping = false;
            _arriving = true; _busy = true;
            _strip.Show(_s);
            Refresh();
        }

        void PickRival(RaceEntry e)
        {
            if (!_choosing || _swapping || _over) return;
            var s = _s; var old = _s.MainRival;
            _swapping = true;
            _strip.Locked = true;
            _strip.Select(e);
            RivalPlate(e);
            _chat.SetRival(Temper(e.Name));
            SlideIn.Play(_rightCard, 640f, 0f, 0f);
            AudioSynth.I.Play(Sfx.Whoosh, 0.6f);
            Refresh();
            RaceController.I.SwapRival(e, ok =>
            {
                if (_s != s || !Visible || !_choosing) return;
                _swapping = false;
                _strip.Locked = false;
                if (!ok)
                {
                    _strip.Select(old);
                    RivalPlate(old);
                    _chat.SetRival(Temper(old.Name));
                    UIRoot.I.Toast("err.generic");
                }
                Refresh();
            });
        }

        void Challenge()
        {
            if (!_choosing || _swapping || _over) return;
            _choosing = false;
            _strip.Hide();
            StartCoroutine(Arrive(false));
        }

        /// <summary>Bahisten once cikis: kayip yok, onay sorulmaz.</summary>
        void Leave()
        {
            if (!_choosing || _over) return;
            _over = true;
            _strip.Locked = true;
            RaceController.I.Abort();
        }

        /// <summary>Iki arac yan yana yanasana kadar dugmeler kapali; durunca bahis seridi gelir ve sure baslar.</summary>
        IEnumerator Arrive(bool pink)
        {
            _arriving = true; _busy = true;
            Refresh();
            AudioSynth.I.Play(Sfx.Whoosh, 0.6f);
            float t = 0f;
            while (!Stage.I.BetReady && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
            _arriving = false; _busy = false;
            _turnTimer = 15f;
            Stage.I.BetRev(false);                     // rakip meydan okur
            Refresh();
            if (!pink) SlideIn.Play(_rail, 0f, -140f, 0f);
            if (pink) PinkWarning(false); else _chat.Rival("arrive", 0.75f, 0.6f);
        }

        /// <summary>Isme bagli sabit sayi: ayni rakip her seferinde ayni huyda ve seviyededir.</summary>
        static int NameHash(string s)
        {
            int h = 17;
            if (s != null) foreach (char c in s) h = unchecked(h * 31 + c);
            return h & 0x7fffffff;
        }

        /// <summary>Rakibin huyu: 0 temkinli (kolay kacar, az artirir), 1 blofcu (zayifken de artirir), 2 sert (neredeyse hic kacmaz).</summary>
        static int Temper(string name) { return NameHash(name) / 7 % 3; }

        int IndexOf(long v)
        {
            for (int i = 0; i < _steps.Length; i++) if (_steps[i] >= v) return i;
            return _steps.Length - 1;
        }

        bool CanStep { get { return !_choosing && !_arriving && _myTurn && !_busy && !_over && _s != null && _s.Mode == RaceMode.Bet; } }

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
                    _chat.Rival("pink", 1f, 0.5f);
                    Refresh();
                    StartCoroutine(StartRaceCountdown());
                }, 28);
            }
            else
            {
                UI.Button(p, "bet.flee", Anc.BL, 40, 34, 360, 76, UI.Btn.Dark, () => { UIRoot.I.ClosePopup(h); _s.PlayerFled = true; RaceController.I.Abort(); }, 28);
                UI.Button(p, "pink.warn_yes", Anc.BR, 40, 34, 440, 76, UI.Btn.Red, () => { UIRoot.I.ClosePopup(h); _chat.Rival("pink", 1f, 0.5f); }, 28);
            }
        }

        void Refresh()
        {
            bool pink = _s.Mode == RaceMode.PinkSlip;
            UI.SetKey(_turn, _choosing ? "bet.pick_rival" : _arriving ? "bet.face_off" : (_myTurn ? "bet.your_turn" : "bet.rival_turn"));
            _turn.color = _myTurn ? UIX.Neon : UIX.Dim;
            if (pink) _total.text = Loc.T("bet.pink_total");
            else _total.text = Loc.Money((long)_shown * 2);
            var p = SaveSystem.P;
            _sub.text = pink ? Loc.T("bet.pink_sub", VehicleCatalog.Get(_s.MainRival.CarId).Name) :
                Loc.T("bet.sub", Mathf.CeilToInt(Mathf.Max(0f, _turnTimer)), Loc.Money(_limit));
            if (!pink)
            {
                int last = _steps.Length - 1 + (PinkAvail ? 1 : 0);
                _railSel.text = RailLabel(_selIdx);
                _railSel.color = PinkSel ? Pal.Red2 : UIX.Snow;
                _rail0.text = _selIdx - 2 >= 0 ? RailLabel(_selIdx - 2) : "";
                _rail1.text = _selIdx - 1 >= 0 ? RailLabel(_selIdx - 1) : "";
                _rail3.text = _selIdx + 1 <= last ? RailLabel(_selIdx + 1) : "";
                _rail4.text = _selIdx + 2 <= last ? RailLabel(_selIdx + 2) : "";
                _win.text = Loc.T("bet.win_line", Loc.Money(_stake * 2), Loc.Money(p.Cash));
                var rt = _raise.GetComponentInChildren<Text>(true);
                if (rt != null) UI.SetKey(rt, PinkSel ? "bet.raise_pink" : (_opening ? "bet.place" : "bet.raise"));
                _raise.interactable = _myTurn && !_busy && (PinkSel || _opening || _steps[_selIdx] > _stake);
            }
            // bahis koymadan yarisa gecilmez: acilista once ARTIR ile bahis konur; YARIS yalnizca rakibin artirmasini gormek (ya da ruhsat) icindir
            _race.interactable = _myTurn && !_busy && !_over && (pink || !_opening);
            _flee.interactable = !_busy && !_over;
            // secim seridi yalniz sira oyuncudayken gorunur (rakip dusunurken araclar acikta kalir)
            bool turn = _myTurn && !_busy && !_over;
            _rail.gameObject.SetActive(!pink && turn);
            _win.gameObject.SetActive(!pink && !_arriving);
            _raise.gameObject.SetActive(!pink && turn);
            _callBar.SetActive(!pink && turn && !_opening);
            _callAmt.text = Loc.Money(_stake);
            // rakip secilirken bahis ogeleri gizli
            _pot.gameObject.SetActive(!_choosing);
            UI.SetKey(_head, pink ? "mode.pink" : "bet.title");
            float share = pink ? 1f : _stake / (float)System.Math.Max(1L, _steps[_steps.Length - 1]);
            int full = share >= 0.5f ? 2 : (share >= 0.16f ? 1 : 0);
            for (int i = 0; i < _fill.Count; i++) _fill[i].SetActive(i == full);
            _divider.SetActive(!_choosing);
            _sub.gameObject.SetActive(!_choosing);
            _note.gameObject.SetActive(!_choosing);
            _flee.gameObject.SetActive(!_choosing);
            _race.gameObject.SetActive(!_choosing);
            _challenge.gameObject.SetActive(_choosing);
            _leave.gameObject.SetActive(_choosing);
            _challenge.interactable = _choosing && !_swapping;
            UI.SetLabel(_challenge, _swapping ? "common.loading" : "bet.challenge");
            Ticks();
        }

        void Ticks()
        {
            int on = _arriving || !_myTurn ? 0 : Mathf.CeilToInt(Mathf.Clamp01(_turnTimer / 15f) * _ticks.Count);
            for (int i = 0; i < _ticks.Count; i++) _ticks[i].SetFill(i < on ? (_turnTimer <= 5f ? Pal.Red2 : UIX.Neon) : new Color(1f, 1f, 1f, 0.14f));
        }

        void Update()
        {
            if (!Visible || _s == null) return;
            if (_s.Mode != RaceMode.PinkSlip && _shown != _stake)
            {
                // tutar sayarak yukselir
                float to = _arriving ? 0f : _stake;
                _shown = Mathf.MoveTowards(_shown, to, Mathf.Max(20000f, Mathf.Abs(to - _shown) * 9f) * Time.unscaledDeltaTime);
                _total.text = Loc.Money((long)_shown * 2);
            }
            if (_busy || !_myTurn) return;
            float prev = _turnTimer;
            _turnTimer -= Time.unscaledDeltaTime;
            if (Mathf.CeilToInt(prev) != Mathf.CeilToInt(_turnTimer)) Refresh();
            if (_turnTimer <= 0f) TimeUp();
        }

        /// <summary>Sure doldu: oyuncu onaylamadigi bir bahisle yarisa sokulmaz. Bahis iptal olur, jeton ve arac eksilmez.</summary>
        void TimeUp()
        {
            _turnTimer = 0f;
            if (_busy || _over) return;
            _over = true;
            UIRoot.I.CloseAllPopups();
            UIRoot.I.Toast("bet.time_up");
            _s.PlayerFled = true;
            RaceController.I.Abort();
        }

        void Flee()
        {
            if (_busy || _over) return;
            UIRoot.I.Confirm("bet.flee_title", Loc.T("bet.flee_body"), "bet.flee", () =>
            {
                if (_busy || _over) return;   // onay beklerken geri sayim basladiysa kacilamaz
                _over = true;                  // cikis surerken sure dolup ikinci kez iptal etmesin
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
            Stage.I.BetRev(true);
            _chat.Rival("answer", 0.5f, 0.35f);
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
            int temper = Temper(rv.Name);
            float fleeMax = temper == 0 ? 0.15f : (temper == 1 ? 0.10f : 0.03f);
            float raiseP = temper == 0 ? (adv > 12f ? 0.35f : 0f) : (temper == 1 ? 0.40f : (adv > 0f ? 0.60f : 0.10f));
            float fleeP = Mathf.Clamp((_stake / (float)_limit) * 0.25f - adv / 60f, 0f, fleeMax);   // kacma olasiligi en cok %15 (para dongusu olmasin)
            float roll = Random.value;
            if (roll < fleeP)
            {
                // once geri geri uzaklasir, sonra kazandin penceresi gelir
                _chat.RivalLeaves();
                Stage.I.BetRivalLeaves();
                AudioSynth.I.Play(Sfx.Screech, 0.5f);
                yield return new WaitForSecondsRealtime(1.5f);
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
                Stage.I.BetRev(false);
                _chat.Rival("raise", 0.65f, 0.4f);
                _myTurn = true; _busy = false; _turnTimer = 15f;
                _selIdx = Mathf.Min(IndexOf(_stake) + 1, _steps.Length - 1);
                Refresh();
                yield break;
            }
            // esitledi: geri sayim ve yaris
            UIRoot.I.Toast("bet.rival_called");
            Stage.I.BetRev(false);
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
            UI.L(p, "res.won", Anc.TC, 0, 134, 760, 76, UI.FBlack, 64, UIX.Neon, TextAnchor.MiddleCenter, true);
            UI.L(p, "bet.rival_fled", Anc.TC, 0, 214, 760, 40, UI.FBold, 26, Color.white, TextAnchor.MiddleCenter);
            var amt = UI.Label(p, "A", Anc.TC, 0, 262, 760, 40, UI.FBlack, 30, UIX.Snow, TextAnchor.MiddleCenter);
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
            if (_chat.IsOpen) { _chat.Close(); return; }
            if (_choosing) { Leave(); return; }
            if (_over) { GameFlow.ReturnToGarage(); return; }   // rakip kacti, pencere kapatildi
            Flee();
        }

        public override void OnHide() { StopAllCoroutines(); _chat.End(); }
    }
}
