// LR / Istanbul Sokak Yarislari - YARIS SONUCLARI (video duzeni): baslik, KAZANDIN/KAYBETTIN, SIRA 1/2 sekmeli
// karsilastirma tablosu, "400 METRELIK YARIS ICIN ODULLER" paneli, GARAJ / ROVANS / DEVAM.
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
            var t = UI.Panel(Root, "Table", Anc.TL, 100, 250, 920, 560, true);
            _table = (RectTransform)t.transform;
            var r = UI.Panel(Root, "Rewards", Anc.TR, 100, 250, 700, 560);
            _rewards = (RectTransform)r.transform;
            UI.Button(Root, "res.garage", Anc.BC, -480, 56, 300, 84, UI.Btn.Dark, () => GameFlow.ReturnToGarage(), 30);
            _rematch = UI.Button(Root, "res.rematch", Anc.BC, -160, 56, 300, 84, UI.Btn.Red, Rematch, 30);
            UI.Button(Root, "res.continue", Anc.BC, 230, 56, 420, 84, UI.Btn.Gold, Continue, 38);
        }

        public override void OnShow(object arg)
        {
            _r = arg as RaceResult;
            if (_r == null) return;
            var s = _r.Session;
            UI.SetKey(_big, _r.FalseStart ? "res.false_start" : (_r.Won ? "res.won" : "res.lost"));
            _big.color = _r.Won ? Pal.Gold : Pal.Red2;
            BuildTable(s);
            BuildRewards(s);
            _rematch.gameObject.SetActive(s.Mode == RaceMode.Quick || s.Mode == RaceMode.Career || s.Mode == RaceMode.Test || s.Mode == RaceMode.Bet);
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
            var tab1 = UI.Box(_table, "Tab1", Anc.TL, 0, 0, 460, 64, Color.white);
            tab1.SetGradient(Pal.Red2, Pal.Hex("B0101F"));
            var t1 = UI.Label(tab1.transform, "T", Anc.C, 0, 0, 440, 60, UI.FXB, 22, Color.white, TextAnchor.MiddleCenter);
            t1.text = Loc.T("res.place_n", me.Place) + " · " + me.Name;
            var tab2 = UI.Box(_table, "Tab2", Anc.TR, 0, 0, 460, 64, new Color(1, 1, 1, 0.04f));
            var t2 = UI.Label(tab2.transform, "T", Anc.C, 0, 0, 440, 60, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleCenter);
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
                var row = UI.Box(_table, "R" + i, Anc.TL, 0, 76 + i * 78, 920, 72, new Color(1, 1, 1, i % 2 == 0 ? 0.04f : 0.015f));
                UI.L(row.transform, keys[i], Anc.ML, 24, 0, 280, 66, UI.FXB, 19, Pal.Grey, TextAnchor.MiddleLeft, true);
                var va = UI.Label(row.transform, "A", Anc.ML, 310, 0, 320, 66, UI.FBlack, i == 1 ? 30 : 22, i == 3 ? Pal.Green : Color.white);
                va.text = a[i];
                var vb = UI.Label(row.transform, "B", Anc.ML, 640, 0, 270, 66, UI.FBold, 20, Pal.Grey);
                vb.text = b[i];
            }
            if (s.Entries.Count > 2)
            {
                // 4 oyunculu: sira listesi
                var list = UI.Label(_table, "All", Anc.BL, 24, 8, 880, 30, UI.FBold, 17, Pal.Grey);
                var sb = new System.Text.StringBuilder();
                foreach (var e in s.Entries) sb.Append(e.Place).Append(". ").Append(e.Name).Append("   ");
                list.text = sb.ToString();
            }
        }

        void BuildRewards(RaceSession s)
        {
            UI.Clear(_rewards);
            var h = UI.Label(_rewards, "H", Anc.TL, 26, 20, 650, 40, UI.FXB, 22, Pal.Gold);
            h.text = Loc.T("res.rewards_for", Mathf.RoundToInt(s.Distance));
            float y = 76;
            if (s.Rewardless)
            {
                UI.L(_rewards, "res.test_no_reward", Anc.TL, 26, y, 650, 80, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
                return;
            }
            foreach (var l in _r.Lines)
            {
                string key = l.Key; string extra = null;
                int bar = key.IndexOf('|');
                if (bar > 0) { extra = key.Substring(bar + 1); key = key.Substring(0, bar); }
                var row = UI.Rect(_rewards, "L"); UI.Place(row, Anc.TL, 26, y, 650, 52);
                var k = UI.Label(row, "K", Anc.ML, 0, 0, 430, 50, UI.FXB, 20, Color.white);
                k.text = Loc.Upper(extra != null ? Loc.T(key, extra) : Loc.T(key));
                var v = UI.Label(row, "V", Anc.MR, 0, 0, 220, 50, UI.FBlack, 22, Pal.Green, TextAnchor.MiddleRight);
                v.text = l.Value > 0 ? "₺ " + Loc.Money(l.Value) : (key == "res.crate_silver" ? "+1" : "");
                y += 54;
                if (y > 380) break;
            }
            if (_r.Gold > 0)
            {
                var row = UI.Rect(_rewards, "G"); UI.Place(row, Anc.TL, 26, y, 650, 52);
                UI.Label(row, "K", Anc.ML, 0, 0, 430, 50, UI.FXB, 20, Color.white).text = Loc.Upper(Loc.T("cur.gold"));
                UI.Label(row, "V", Anc.MR, 0, 0, 220, 50, UI.FBlack, 22, Pal.Gold2, TextAnchor.MiddleRight).text = "+" + _r.Gold;
                y += 54;
            }
            var xp = UI.Rect(_rewards, "X"); UI.Place(xp, Anc.TL, 26, y, 650, 52);
            UI.Label(xp, "K", Anc.ML, 0, 0, 430, 50, UI.FXB, 20, Color.white).text = Loc.Upper(Loc.T("res.xp"));
            UI.Label(xp, "V", Anc.MR, 0, 0, 220, 50, UI.FBlack, 22, Pal.Cyan, TextAnchor.MiddleRight).text = "+" + _r.Xp + " XP";
            var tot = UI.Box(_rewards, "Total", Anc.BL, 16, 16, 668, 90, new Color(1f, 0.72f, 0f, 0.08f), 0f, 12f);
            tot.Border = 2f; tot.BorderColor = Pal.Gold;
            UI.L(tot.transform, "res.total", Anc.ML, 20, 0, 330, 80, UI.FBlack, 26, Color.white, TextAnchor.MiddleLeft, true);
            UI.Label(tot.transform, "V", Anc.MR, 20, 0, 300, 80, UI.FBlack, 36, Pal.Gold, TextAnchor.MiddleRight).text = "₺ " + Loc.Money(System.Math.Max(0, _r.TotalCash));
        }

        void Rematch()
        {
            var s = _r.Session;
            var req = new MapRequest(s.Mode) { CareerIndex = s.CareerIndex, TestCarId = s.Mode == RaceMode.Test || s.Mode == RaceMode.Daily ? s.PlayerEntry.CarId : null };
            if (s.Mode == RaceMode.Career && _r.CareerAdvanced) req.CareerIndex = SaveSystem.P.CareerIndex;
            if (s.Mode == RaceMode.Career && SaveSystem.P.CareerIndex >= Career.Count) { GameFlow.ReturnToGarage("career"); return; }
            RaceController.I.Cleanup();
            GameFlow.Launch(req, s.TrackId, s.Distance);
        }

        void Continue()
        {
            var s = _r.Session;
            if (s.Mode == RaceMode.Career) GameFlow.ReturnToGarage("career");
            else GameFlow.ReturnToGarage("garage");
        }

        public override void OnBack() { Continue(); }
    }
}
