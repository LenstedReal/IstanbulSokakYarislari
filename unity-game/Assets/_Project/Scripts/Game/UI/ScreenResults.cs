// LR / Istanbul Sokak Yarislari - YARIS SONUCLARI: sonuc seridi (kazaninca turuncu), oyuncu/rakip tablosu,
// sirayla gelen ve sayilan oduller, jeton akisi, ruhsat kaybinda araci geri alma, GARAJ / ROVANS / DEVAM.
using LR.Economy;
using LR.SharedPhysics;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class ScreenResults : UIScreen
    {
        public override bool ShowTopBar { get { return false; } }
        public override bool ShowBack { get { return true; } }
        RaceResult _r;
        Text _title, _big;
        Shape _band;
        RectTransform _table, _rewards, _tableBox, _rewardBox, _lost;
        Button _rematch, _garage, _cont;

        public override float FadeTime { get { return 0.5f; } }      // yaris goruntusunun ustune yumusak gelir

        protected override void Build()
        {
            UI.FullDim(Root, 0.68f).raycastTarget = false;
            _title = UI.L(Root, "res.title", Anc.TC, 0, 30, 900, 44, UI.FBlack, 28, UIX.Dim, TextAnchor.MiddleCenter, true);
            // sonuc seridi: kazaninca turuncu, kaybedince sade koyu
            _band = UI.Box(Root, "Band", Anc.TC, 0, 84, 1240, 118, UIX.Neon, 44f);
            _big = UI.Label(_band.transform, "Big", Anc.C, 0, 0, 1140, 112, UI.FBlack, 84, UIX.Coal, TextAnchor.MiddleCenter);
            var t = UIX.GlassPanel(Root, "Table", Anc.C, -360, -24, 920, 560);
            MenuFx.Back(t, 0.6f);
            _tableBox = t.rectTransform;
            _table = UI.Stretch(UI.Rect(t.transform, "Content"));   // temizlenen icerik kabi (cerceve korunur)
            var r = UIX.GlassPanel(Root, "Rewards", Anc.C, 470, -24, 700, 560);
            MenuFx.Back(r, 0.6f);
            _rewardBox = r.rectTransform;
            _rewards = UI.Stretch(UI.Rect(r.transform, "Content"));
            // kaybedilen arac seridi (yalniz ruhsat kaybinda): solda arac, sagda geri alma dugmesi
            _lost = UI.Rect(Root, "Lost"); UI.Place(_lost, Anc.C, 0, 318, 1640, 96);
            _lost.gameObject.SetActive(false);
            _garage = UI.Button(Root, "res.garage", Anc.BC, -390, 56, 300, 84, UI.Btn.Dark, Garage, 30);
            _rematch = UI.Button(Root, "res.rematch", Anc.BC, -60, 56, 300, 84, UI.Btn.Dark, Rematch, 30);
            _cont = UI.Button(Root, "res.continue", Anc.BC, 330, 56, 420, 84, UI.Btn.Gold, Continue, 38);
        }

        public override void OnShow(object arg)
        {
            _r = arg as RaceResult;
            _leaving = false;
            if (_r == null) return;
            var s = _r.Session;
            if (s.Mode == RaceMode.Series) UI.SetKey(_title, "mode.series");
            else if (s.Mode == RaceMode.Cup) UI.SetKey(_title, "mode.cup");
            else UI.SetKey(_title, "res.title");
            UI.SetKey(_big, _r.FalseStart ? "res.false_start" : (_r.Won ? "res.won" : "res.lost"));
            if (_r.Won) { _band.Border = 0f; _band.SetGradient(Pal.Hex("FF8A3A"), Pal.Hex("F05A0C")); _big.color = UIX.Coal; }
            else
            {
                _band.Border = 2f; _band.BorderColor = _r.FalseStart ? Pal.Red2 : new Color(1f, 1f, 1f, 0.22f);
                _band.SetGradient(Pal.Hex("1D2029", 0.92f), Pal.A(UIX.Coal, 0.92f));
                _big.color = _r.FalseStart ? Pal.Red2 : UIX.Snow;
            }
            BuildTable(s);
            BuildRewards(s);
            BuildLost();
            SlideIn.Play(_band.rectTransform, _r.Won ? -900f : 0f, _r.Won ? 0f : 40f, 0f, 0.42f);
            SlideIn.Play(_tableBox, -260f, 0f, 0.12f);
            SlideIn.Play(_rewardBox, 260f, 0f, 0.20f);
            UI.SetLabel(_rematch, s.Mode == RaceMode.Bet ? "res.new_bet" : (s.Mode != RaceMode.Career ? "res.again" : (_r.CareerAdvanced ? "res.next_rival" : "res.rematch")));
            _rematch.gameObject.SetActive(!(s.Mode == RaceMode.Career && SaveSystem.P.CareerIndex >= Career.Count) && (s.Mode == RaceMode.Quick || s.Mode == RaceMode.Career || s.Mode == RaceMode.Test || s.Mode == RaceMode.Bet || s.Mode == RaceMode.Series || s.Mode == RaceMode.Cup));
            // orta dugme yoksa kalan ikisi ortalanir
            bool mid = _rematch.gameObject.activeSelf;
            ((RectTransform)_garage.transform).anchoredPosition = new Vector2(mid ? -390f : -225f, 56f);
            ((RectTransform)_cont.transform).anchoredPosition = new Vector2(mid ? 330f : 165f, 56f);
            if (_r.WonCarId != null)
                UIRoot.I.Info("res.car_won_title", Loc.T("res.car_won", VehicleCatalog.Get(_r.WonCarId).Name));
            else if (_r.CareerComplete)
                UIRoot.I.Info("career.complete_title", Loc.T("career.complete"));
        }

        /// <summary>Ruhsat kaybi: aracin adi ve (haftalik hak aciksa) yari fiyatina geri alma dugmesi.</summary>
        void BuildLost()
        {
            UI.Clear(_lost);
            _lost.gameObject.SetActive(_r.LostCarId != null);
            if (_r.LostCarId == null) return;
            var car = VehicleCatalog.Get(_r.LostCarId);
            var row = UIX.GlassRow(_lost, "Row", Anc.C, 0, 0, 1640, 96, Pal.Red2, 0.94f);
            UI.Img(row.transform, "Car", Anc.ML, 22, 0, 150, 84, UI.CarSprite(_r.LostCarId));
            UI.L(row.transform, "res.car_lost_title", Anc.TL, 192, 10, 700, 40, UI.FBlack, 28, Pal.Red2, TextAnchor.MiddleLeft, true);
            UI.Label(row.transform, "B", Anc.TL, 192, 50, 760, 36, UI.FBold, 20, UIX.Dim).text = Loc.T("res.car_lost", car.Name);
            var p = SaveSystem.P;
            var lost = Ledger.LostCar(p);
            if (lost != null && lost.Id == _r.LostCarId && Ledger.BuyBackWait(p, SaveSystem.Today) == 0)
            {
                var b = UI.Button(row.transform, "", Anc.MR, 24, 0, 600, 72, UI.Btn.Gold, BuyBack, 0);
                UIX.PriceLabel(b, "Icons/set/nakit", Loc.T("buyback.button", Loc.Money(Ledger.BuyBackPrice(p))), 24);
            }
            SlideIn.Play(row.rectTransform, 0f, -60f, 0.35f);
        }

        void BuyBack()
        {
            var p = SaveSystem.P;
            var res = Ledger.BuyBack(p, SaveSystem.Today);
            if (res != TxResult.Ok) { UIRoot.I.TxError(res); return; }
            string name = VehicleCatalog.Get(_r.LostCarId).Name;
            _r.LostCarId = null;                 // arac geri geldi: serit kapanir
            AudioSynth.I.Play(Sfx.Cash);
            Prog.Notify();
            SaveSystem.SaveNow();
            BuildLost();
            UIRoot.I.ToastAchievement(Loc.T("res.car_won", name));
        }

        void BuildTable(RaceSession s)
        {
            UI.Clear(_table);
            var me = s.PlayerEntry; var rv = s.MainRival;
            // basliklar kendi sutunlarinin ustunde: solda yaris bilgisi, sonra oyuncu ve rakip
            UI.Label(_table, "Trk", Anc.TL, 32, 22, 256, 34, UI.FBlack, 24, UIX.Snow).text = Loc.Upper(Loc.T(Tracks.Get(s.TrackId).NameKey));
            UI.Label(_table, "Dst", Anc.TL, 32, 54, 256, 26, UI.FBold, 17, UIX.Dim).text = Mathf.RoundToInt(s.Distance) + " m · " + Loc.T(Weather.Key(s.Weather, s.Part));
            var tab1 = UI.Box(_table, "Tab1", Anc.TL, 306, 22, 300, 58, UIX.Neon, 14f);
            var t1 = UI.Label(tab1.transform, "T", Anc.C, 0, 0, 264, 52, UI.FBlack, 24, UIX.Coal, TextAnchor.MiddleCenter);
            t1.text = me.Name;
            var tab2 = UI.Box(_table, "Tab2", Anc.TL, 622, 22, 266, 58, new Color(1, 1, 1, 0.08f), 14f);
            var t2 = UI.Label(tab2.transform, "T", Anc.C, 0, 0, 232, 52, UI.FXB, 21, UIX.Dim, TextAnchor.MiddleCenter);
            t2.text = rv != null ? rv.Name : "";
            string[] keys = { "res.row_place", "res.row_time", "res.row_reaction", "res.row_shifts", "res.row_launch", "res.row_top" };
            string[] a = new string[6], b = new string[6];
            a[0] = me.Place + "."; b[0] = rv != null ? rv.Place + "." : "-";
            a[1] = _r.Fled ? "-" : (_r.Time >= 900f ? Loc.T("res.dnf") : Loc.Sec(_r.Time, 3) + " " + Loc.T("unit.sec"));
            b[1] = _r.Fled ? Loc.T("res.fled") : (_r.RivalTime >= 900f ? Loc.T("res.dnf") : Loc.Sec(_r.RivalTime, 3) + " " + Loc.T("unit.sec"));
            a[2] = me.Sim != null ? Loc.Sec(me.Sim.ReactionSec, 3) + " " + Loc.T("unit.sec") : "-";
            b[2] = rv != null && rv.Sim != null ? Loc.Sec(rv.Sim.ReactionSec, 3) + " " + Loc.T("unit.sec") : "-";
            a[3] = me.Sim != null ? me.Sim.PerfectShiftCount + " / " + me.Sim.ShiftCount : "-";
            b[3] = rv != null && rv.Sim != null ? rv.Sim.PerfectShiftCount + " / " + rv.Sim.ShiftCount : "-";
            a[4] = me.Sim != null ? Loc.T("launch." + me.Sim.LaunchResult.ToString().ToLowerInvariant()) : "-";
            b[4] = rv != null && rv.Sim != null ? Loc.T("launch." + rv.Sim.LaunchResult.ToString().ToLowerInvariant()) : "-";
            a[5] = me.Sim != null ? Mathf.RoundToInt(GameSettings.SpeedValue(me.Sim.TopSpeedKmh)) + " " + Loc.T(GameSettings.SpeedUnitKey) : "-";
            b[5] = rv != null && rv.Sim != null ? Mathf.RoundToInt(GameSettings.SpeedValue(rv.Sim.TopSpeedKmh)) + " " + Loc.T(GameSettings.SpeedUnitKey) : "-";
            for (int i = 0; i < 6; i++)
            {
                var row = UIX.GlassRow(_table, "R" + i, Anc.TL, 24, 96 + i * 72, 872, 66, Pal.A(UIX.Neon, i < 2 ? 1f : 0.45f), i % 2 == 0 ? 0.6f : 0.35f);
                bool ic = UIX.Has("Icons/set/" + RowIcons[i]);
                if (ic) UI.Img(row.transform, "Ico", Anc.ML, 18, 0, 40, 40, "Icons/set/" + RowIcons[i]);
                UI.L(row.transform, keys[i], Anc.ML, ic ? 70 : 24, 0, ic ? 206 : 252, 62, UI.FXB, 18, UIX.Dim, TextAnchor.MiddleLeft, true);
                var va = UI.Label(row.transform, "A", Anc.ML, 284, 0, 296, 62, UI.FBlack, i < 2 ? 32 : 24, UIX.Snow, TextAnchor.MiddleCenter);
                va.text = a[i];
                var vb = UI.Label(row.transform, "B", Anc.ML, 600, 0, 262, 62, UI.FBold, 21, UIX.Dim, TextAnchor.MiddleCenter);
                vb.text = b[i];
            }
            if (s.Entries.Count > 2)
            {
                // 4 oyunculu: sira listesi
                var list = UI.Label(_table, "All", Anc.BL, 30, 6, 860, 28, UI.FBold, 17, UIX.Dim);
                var sb = new System.Text.StringBuilder();
                foreach (var e in s.Entries) sb.Append(e.Place).Append(". ").Append(e.Name).Append("   ");
                list.text = sb.ToString();
            }
        }

        static readonly string[] RowIcons = { "kupa", "kronometre", "ates", "sanziman", "bayrak", "hiz" };

        /// <summary>Odul satiri: solda ikon (yeni ikon seti), anahtar ve deger.</summary>
        static Text RewardRow(RectTransform parent, string name, float y, float h, string icon, string label, out Text value)
        {
            var row = UIX.GlassRow(parent, name, Anc.TL, 24, y, 652, h, Pal.A(UIX.Neon, 0.45f), 0.6f).rectTransform;
            bool ic = !string.IsNullOrEmpty(icon) && UIX.Has(icon);
            float isz = Mathf.Min(44f, h - 8f);
            if (ic) UI.Img(row, "I", Anc.ML, 18, 0, isz, isz, icon);
            var k = UI.Label(row, "K", Anc.ML, ic ? 74 : 24, 0, ic ? 340 : 390, h - 2f, UI.FXB, 20, UIX.Dim);
            k.text = label;
            value = UI.Label(row, "V", Anc.MR, 20, 0, 206, h - 2f, UI.FBlack, 26, UIX.Snow, TextAnchor.MiddleRight);
            return k;
        }

        // odul paneli 560 yuksekliginde; alttaki TOPLAM satiri (22 + 90) ile cakismamak icin satirlar 76..444 arasina sigdirilir
        const float RowsTop = 76f, RowsBottom = 444f;

        void BuildRewards(RaceSession s)
        {
            UI.Clear(_rewards);
            var h = UI.Label(_rewards, "H", Anc.TL, 30, 22, 640, 40, UI.FBlack, 26, UIX.Neon);
            h.text = Loc.T("res.rewards_for", Mathf.RoundToInt(s.Distance));
            float y = RowsTop;
            int n = 0;                            // satirlar sirayla gelir
            if (s.Rewardless)
            {
                UI.L(_rewards, s.Tutorial ? "tut.done" : "res.test_no_reward", Anc.TL, 26, y, 650, 80, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
                return;
            }
            int rows = _r.Lines.Count + (_r.Gold > 0 ? 1 : 0) + 1;
            float step = Mathf.Min(72f, (RowsBottom - RowsTop) / Mathf.Max(1, rows));   // tablo satirlariyla ayni aralik
            float rh = Mathf.Min(66f, step - 4f);
            foreach (var l in _r.Lines)
            {
                string key = l.Key; string extra = null;
                int bar = key.IndexOf('|');
                if (bar > 0) { extra = key.Substring(bar + 1); key = key.Substring(0, bar); }
                bool crate = key == "res.crate_silver";
                string icon = crate ? UIX.First(UIX.CratePath(1), "Icons/set/sandik") : "Icons/set/nakit";
                Text v;
                var row = RewardRow(_rewards, "L", y, rh, icon, Loc.Upper(extra != null ? Loc.T(key, extra) : Loc.T(key)), out v);
                v.text = crate ? "+1" : "";
                float d0 = 0.45f + 0.12f * n++;
                SlideIn.Play((RectTransform)row.transform.parent, 80f, 0f, d0, 0.3f);
                if (l.Value > 0) CountUp.Play(v, l.Value, d0 + 0.05f, 0.5f, "+");
                y += step;
            }
            if (_r.Gold > 0)
            {
                Text gv;
                var grow = RewardRow(_rewards, "G", y, rh, "Icons/set/altin", Loc.Upper(Loc.T("cur.gold")), out gv);
                gv.color = UIX.Gold; gv.text = "+" + _r.Gold;
                SlideIn.Play((RectTransform)grow.transform.parent, 80f, 0f, 0.45f + 0.12f * n++, 0.3f);
                y += step;
            }
            if (rows == 1)
            {
                // yalniz tecrube varsa: panel ortasinda buyuk gosterim, bos alan kalmaz
                var hero = UI.Rect(_rewards, "Hero"); UI.Place(hero, Anc.TC, 0, RowsTop + 20f, 652, 320);
                UI.Img(hero, "I", Anc.TC, 0, 12, 128, 128, "Icons/set/xp");
                UI.Label(hero, "V", Anc.TC, 0, 156, 620, 84, UI.FBlack, 64, UIX.Snow, TextAnchor.MiddleCenter).text = "+" + _r.Xp + " XP";
                UI.Box(hero, "Line", Anc.TC, 0, 246, 120, 4, UIX.Neon, 3f);
                UI.Label(hero, "K", Anc.TC, 0, 260, 620, 40, UI.FXB, 24, UIX.Dim, TextAnchor.MiddleCenter).text = Loc.Upper(Loc.T("res.xp"));
                SlideIn.Play(hero, 0f, -50f, 0.45f, 0.3f);
            }
            else
            {
                Text xv;
                var xrow = RewardRow(_rewards, "X", y, rh, "Icons/set/xp", Loc.Upper(Loc.T("res.xp")), out xv);
                xv.text = "+" + _r.Xp + " XP";
                SlideIn.Play((RectTransform)xrow.transform.parent, 80f, 0f, 0.45f + 0.12f * n, 0.3f);
            }
            var tot = UI.Box(_rewards, "Total", Anc.BL, 34, 24, 632, 86, Color.white, 16f);
            tot.SetGradient(Pal.A(UIX.Neon, 0.30f), Pal.A(UIX.Neon, 0.12f));
            UI.Box(tot.transform, "Line", Anc.BC, -8f, 0, 632, 4, UIX.Neon);
            UI.Img(tot.transform, "I", Anc.ML, 24, 0, 56, 56, "Icons/set/nakit");
            UI.L(tot.transform, "res.total", Anc.ML, 94, 0, 230, 78, UI.FBlack, 26, UIX.Snow, TextAnchor.MiddleLeft, true);
            var tv = UI.Label(tot.transform, "V", Anc.MR, 26, 0, 290, 78, UI.FBlack, 44, UIX.Snow, TextAnchor.MiddleRight);
            long total = System.Math.Max(0, _r.TotalCash);
            if (total == 0) tv.color = UIX.Dim;
            float dt = 0.45f + 0.12f * n + 0.25f;
            CountUp.Play(tv, total, dt, 0.8f);
            if (_r.Won && total > 0) CoinStream.Play(_rewards, new Vector2(600f, 120f), new Vector2(64f, 465f), 9, dt - 0.3f);
        }

        bool _leaving;   // GARAJ/ROVANS/DEVAM ya da geri tusu iki kez tetiklenmesin

        void Rematch()
        {
            if (_r == null || _leaving) return;
            var s = _r.Session;
            if (s.Mode == RaceMode.Career || s.Mode == RaceMode.Series || s.Mode == RaceMode.Cup)
            {
                // siradaki yaris (rakip, pist, mesafe) GameFlow'un isi
                if (s.Mode == RaceMode.Career && SaveSystem.P.CareerIndex >= Career.Count) { GameFlow.ReturnToGarage("career"); return; }
                _leaving = true;
                RaceController.I.Cleanup();
                if (s.Mode == RaceMode.Career && !_r.CareerAdvanced) GameFlow.LaunchCareer(s.CareerIndex, s.CareerStep);   // tekrar kosulan eski yaris da ayni rakiple yinelenir
                else if (s.Mode == RaceMode.Career) GameFlow.LaunchCareer();
                else if (s.Mode == RaceMode.Series) GameFlow.LaunchSeries();
                else GameFlow.LaunchCup();
                return;
            }
            if (s.Mode == RaceMode.Daily && SaveSystem.P.DailyTrialDay == SaveSystem.Today) { GameFlow.ReturnToGarage("modes"); return; }   // odul alindi: kilitli
            var req = new MapRequest(s.Mode) { Tutorial = s.Tutorial, Tyre = s.Tyre, TestCarId = s.Mode == RaceMode.Test || s.Mode == RaceMode.Daily ? s.PlayerEntry.CarId : null };
            if (s.Mode == RaceMode.Bet && SaveSystem.P.Cash < Rewards.MinBet) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
            if (s.Mode == RaceMode.Test) { req.WeatherPick = (int)s.Weather; req.PartPick = (int)s.Part; }   // oyuncunun sectigi hava ve saat korunur
            _leaving = true;
            RaceController.I.Cleanup();
            GameFlow.Launch(req, s.TrackId, s.Distance);
        }

        void Continue()
        {
            if (_leaving) return;
            _leaving = true;
            var s = _r != null ? _r.Session : null;
            if (s != null && s.Mode == RaceMode.Career) GameFlow.ReturnToGarage("career");
            else GameFlow.ReturnToGarage("garage");
        }

        void Garage()
        {
            if (_leaving) return;
            _leaving = true;
            GameFlow.ReturnToGarage();
        }

        public override void OnBack() { Continue(); }
    }
}
