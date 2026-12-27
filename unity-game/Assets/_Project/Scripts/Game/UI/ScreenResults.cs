// LR / Istanbul Sokak Yarislari - YARIS SONUCLARI (video duzeni): baslik, KAZANDIN/KAYBETTIN, SIRA 1/2 sekmeli
// karsilastirma tablosu, "400 METRELIK YARIS ICIN ODULLER" paneli (koyu cam, ikonlu satirlar), GARAJ / ROVANS / DEVAM.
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
        RectTransform _table, _rewards;
        Button _rematch;

        protected override void Build()
        {
            UI.FullDim(Root, 0.55f).raycastTarget = false;
            _title = UI.L(Root, "res.title", Anc.TC, 0, 40, 900, 56, UI.FBlack, 44, Color.white, TextAnchor.MiddleCenter, true);
            _big = UI.Label(Root, "Big", Anc.TC, 0, 96, 1200, 120, UI.FBlack, 92, Pal.Gold, TextAnchor.MiddleCenter);
            UI.Shadow(_big, 4f, 0.8f);
            UI.Box(Root, "TitleLine", Anc.TC, 0, 216, 360, 4, UIX.Crimson, 3f);
            var t = UIX.GlassPanel(Root, "Table", Anc.TL, 100, 250, 920, 560);
            _table = UI.Stretch(UI.Rect(t.transform, "Content"));   // temizlenen icerik kabi (cerceve korunur)
            var r = UIX.GlassPanel(Root, "Rewards", Anc.TR, 100, 250, 700, 560);
            UIX.Highlight(r, 1.5f, Pal.A(UIX.Gold, 0.7f));
            _rewards = UI.Stretch(UI.Rect(r.transform, "Content"));
            UI.Button(Root, "res.garage", Anc.BC, -480, 56, 300, 84, UI.Btn.Dark, Garage, 30);
            _rematch = UI.Button(Root, "res.rematch", Anc.BC, -160, 56, 300, 84, UI.Btn.Red, Rematch, 30);
            UI.Button(Root, "res.continue", Anc.BC, 230, 56, 420, 84, UI.Btn.Gold, Continue, 38);
        }

        public override void OnShow(object arg)
        {
            _r = arg as RaceResult;
            _leaving = false;
            if (_r == null) return;
            var s = _r.Session;
            UI.SetKey(_big, _r.FalseStart ? "res.false_start" : (_r.Won ? "res.won" : "res.lost"));
            _big.color = _r.Won ? Pal.Gold : Pal.Red2;
            BuildTable(s);
            BuildRewards(s);
            UI.SetLabel(_rematch, s.Mode == RaceMode.Bet ? "res.new_bet" : (s.Mode != RaceMode.Career ? "res.again" : (_r.CareerAdvanced ? "res.next_rival" : "res.rematch")));
            _rematch.gameObject.SetActive(!(s.Mode == RaceMode.Career && SaveSystem.P.CareerIndex >= Career.Count) && (s.Mode == RaceMode.Quick || s.Mode == RaceMode.Career || s.Mode == RaceMode.Test || s.Mode == RaceMode.Bet));
            if (_r.WonCarId != null)
                UIRoot.I.Info("res.car_won_title", Loc.T("res.car_won", VehicleCatalog.Get(_r.WonCarId).Name));
            else if (_r.LostCarId != null)
                UIRoot.I.Info("res.car_lost_title", Loc.T("res.car_lost", VehicleCatalog.Get(_r.LostCarId).Name));
            else if (_r.CareerComplete)
                UIRoot.I.Info("career.complete_title", Loc.T("career.complete"));
        }

        void BuildTable(RaceSession s)
        {
            UI.Clear(_table);
            var me = s.PlayerEntry; var rv = s.MainRival;
            var tab1 = UI.Box(_table, "Tab1", Anc.TL, 26, 20, 430, 62, Color.white, 12f);
            tab1.SetGradient(UIX.Crimson, Pal.Hex("8A0010"));
            tab1.Border = 1.5f; tab1.BorderColor = Pal.A(UIX.Gold, 0.8f);
            var t1 = UI.Label(tab1.transform, "T", Anc.C, 0, 0, 400, 58, UI.FXB, 22, UIX.Snow, TextAnchor.MiddleCenter);
            t1.text = Loc.T("res.place_n", me.Place) + " · " + me.Name;
            var tab2 = UI.Box(_table, "Tab2", Anc.TR, 26, 20, 430, 62, new Color(1, 1, 1, 0.05f), 12f);
            tab2.Border = 1f; tab2.BorderColor = Pal.A(UIX.Crimson, 0.45f);
            var t2 = UI.Label(tab2.transform, "T", Anc.C, 0, 0, 400, 58, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleCenter);
            t2.text = rv != null ? Loc.T("res.place_n", rv.Place) + " · " + rv.Name : "";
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
                var row = UIX.GlassRow(_table, "R" + i, Anc.TL, 24, 96 + i * 72, 872, 66, Pal.A(UIX.Crimson, i % 2 == 0 ? 0.9f : 0.5f), i % 2 == 0 ? 0.55f : 0.35f);
                bool ic = UIX.Has("Icons/set/" + RowIcons[i]);
                if (ic) UI.Img(row.transform, "Ico", Anc.ML, 14, 0, 44, 44, "Icons/set/" + RowIcons[i]);
                UI.L(row.transform, keys[i], Anc.ML, ic ? 66 : 24, 0, ic ? 230 : 272, 62, UI.FXB, 19, Pal.Grey, TextAnchor.MiddleLeft, true);
                var va = UI.Label(row.transform, "A", Anc.ML, 306, 0, 320, 62, UI.FBlack, i == 1 ? 30 : 22, i == 3 ? Pal.Green : UIX.Snow);
                va.text = a[i];
                var vb = UI.Label(row.transform, "B", Anc.ML, 636, 0, 226, 62, UI.FBold, 20, Pal.Grey);
                vb.text = b[i];
            }
            if (s.Entries.Count > 2)
            {
                // 4 oyunculu: sira listesi
                var list = UI.Label(_table, "All", Anc.BL, 30, 8, 860, 28, UI.FBold, 17, Pal.Grey);
                var sb = new System.Text.StringBuilder();
                foreach (var e in s.Entries) sb.Append(e.Place).Append(". ").Append(e.Name).Append("   ");
                list.text = sb.ToString();
            }
        }

        static readonly string[] RowIcons = { "kupa", "kronometre", "ates", "sanziman", "bayrak", "hiz" };

        /// <summary>Odul satiri: solda ikon (yeni ikon seti), anahtar ve deger.</summary>
        static Text RewardRow(RectTransform parent, string name, float y, float h, string icon, string label, out Text value)
        {
            var row = UI.Rect(parent, name); UI.Place(row, Anc.TL, 30, y, 640, h);
            bool ic = !string.IsNullOrEmpty(icon) && UIX.Has(icon);
            float isz = Mathf.Min(44f, h - 4f);
            if (ic) UI.Img(row, "I", Anc.ML, 0, 0, isz, isz, icon);
            var k = UI.Label(row, "K", Anc.ML, ic ? 54 : 0, 0, ic ? 370 : 424, h - 2f, UI.FXB, 20, UIX.Snow);
            k.text = label;
            value = UI.Label(row, "V", Anc.MR, 0, 0, 210, h - 2f, UI.FBlack, 22, Pal.Green, TextAnchor.MiddleRight);
            return k;
        }

        // odul paneli 560 yuksekliginde; alttaki TOPLAM satiri (22 + 90) ile cakismamak icin satirlar 76..444 arasina sigdirilir
        const float RowsTop = 76f, RowsBottom = 444f;

        void BuildRewards(RaceSession s)
        {
            UI.Clear(_rewards);
            var h = UI.Label(_rewards, "H", Anc.TL, 30, 22, 640, 40, UI.FXB, 22, UIX.Gold);
            h.text = Loc.T("res.rewards_for", Mathf.RoundToInt(s.Distance));
            float y = RowsTop;
            if (s.Rewardless)
            {
                UI.L(_rewards, s.Tutorial ? "tut.done" : "res.test_no_reward", Anc.TL, 26, y, 650, 80, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
                return;
            }
            int rows = _r.Lines.Count + (_r.Gold > 0 ? 1 : 0) + 1;
            float step = Mathf.Min(54f, (RowsBottom - RowsTop) / Mathf.Max(1, rows));
            float rh = Mathf.Min(52f, step - 2f);
            foreach (var l in _r.Lines)
            {
                string key = l.Key; string extra = null;
                int bar = key.IndexOf('|');
                if (bar > 0) { extra = key.Substring(bar + 1); key = key.Substring(0, bar); }
                bool crate = key == "res.crate_silver";
                string icon = crate ? UIX.First(UIX.CratePath(1), "Icons/set/sandik") : "Icons/set/nakit";
                Text v;
                RewardRow(_rewards, "L", y, rh, icon, Loc.Upper(extra != null ? Loc.T(key, extra) : Loc.T(key)), out v);
                v.text = l.Value > 0 ? "+" + Loc.Money(l.Value) : (key == "res.crate_silver" ? "+1" : "");
                y += step;
            }
            if (_r.Gold > 0)
            {
                Text gv;
                RewardRow(_rewards, "G", y, rh, "Icons/set/altin", Loc.Upper(Loc.T("cur.gold")), out gv);
                gv.color = Pal.Gold2; gv.text = "+" + _r.Gold;
                y += step;
            }
            Text xv;
            RewardRow(_rewards, "X", y, rh, "Icons/set/xp", Loc.Upper(Loc.T("res.xp")), out xv);
            xv.color = Pal.Cyan; xv.text = "+" + _r.Xp + " XP";
            var tot = UIX.GlassRow(_rewards, "Total", Anc.BL, 26, 22, 648, 90, UIX.Gold, 0.8f);
            tot.Border = 2f; tot.BorderColor = UIX.Gold;
            tot.SetGradient(Pal.A(UIX.Gold, 0.16f), Pal.A(UIX.Carbon, 0.85f));
            bool tic = UIX.Has("Icons/set/nakit");
            if (tic) UI.Img(tot.transform, "I", Anc.ML, 16, 0, 58, 58, "Icons/set/nakit");
            UI.L(tot.transform, "res.total", Anc.ML, tic ? 84 : 20, 0, tic ? 270 : 330, 80, UI.FBlack, 26, UIX.Snow, TextAnchor.MiddleLeft, true);
            UI.Label(tot.transform, "V", Anc.MR, 20, 0, 290, 80, UI.FBlack, 36, UIX.Gold, TextAnchor.MiddleRight).text = Loc.Money(System.Math.Max(0, _r.TotalCash));
        }

        bool _leaving;   // GARAJ/ROVANS/DEVAM ya da geri tusu iki kez tetiklenmesin

        void Rematch()
        {
            if (_r == null || _leaving) return;
            var s = _r.Session;
            var req = new MapRequest(s.Mode) { Tutorial = s.Tutorial, CareerIndex = s.CareerIndex, TestCarId = s.Mode == RaceMode.Test || s.Mode == RaceMode.Daily ? s.PlayerEntry.CarId : null };
            string track = s.TrackId;
            float dist = s.Distance;
            if (s.Mode == RaceMode.Career && SaveSystem.P.CareerIndex >= Career.Count) { GameFlow.ReturnToGarage("career"); return; }
            if (s.Mode == RaceMode.Career && _r.CareerAdvanced)
            {
                // siradaki rakip: pist ve mesafe harita ekranindaki kariyer kuraliyla ayni
                req.CareerIndex = SaveSystem.P.CareerIndex;
                track = Tracks.All[Mathf.Abs(req.CareerIndex) % Tracks.All.Length].Id;
                dist = req.CareerIndex >= 10 ? 800f : 400f;
            }
            if (s.Mode == RaceMode.Bet && SaveSystem.P.Cash < Rewards.MinBet) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
            _leaving = true;
            RaceController.I.Cleanup();
            GameFlow.Launch(req, track, dist);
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
