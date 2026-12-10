// LR / Istanbul Sokak Yarislari - YUKSELT: 8 parca (Lv 1-10) + PRO AYAR A/B/C; PERFORMANS / DETAYLAR sekmeleri,
// yesil artis degerleri. KISISELLESTIR: BOYA, JANT, KALIPER, SPOILER/AERO, PLAKA.
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class ScreenUpgrade : UIScreen
    {
        int _sel;
        int _tab;
        readonly List<Shape> _rows = new List<Shape>();
        readonly List<Text> _rowLv = new List<Text>();
        readonly List<Shape[]> _pips = new List<Shape[]>();
        readonly List<Text[]> _proTags = new List<Text[]>();
        Text _partName, _partDesc, _cost, _prNow, _prNext, _cards, _carName;
        RectTransform _detail;
        Button _upBtn, _proBtn, _tabPerf, _tabDet;

        protected override void Build()
        {
            _carName = UI.Label(Root, "Car", Anc.TL, 40, 104, 900, 56, UI.FBlack, 40, Color.white);
            UI.L(Root, "upgrade.title", Anc.TL, 40, 156, 600, 34, UI.FXB, 22, Pal.Red2, TextAnchor.MiddleLeft, true);
            var list = UI.Panel(Root, "Parts", Anc.TL, 30, 200, 820, 720);
            for (int i = 0; i < 8; i++)
            {
                int k = i;
                var row = UI.Box(list.transform, "Row" + i, Anc.TL, 14, 14 + i * 87, 792, 80, new Color(1, 1, 1, 0.04f), 0f, 10f);
                row.LeftStripe = true; row.StripeColor = Pal.Red2; row.StripeWidth = 5f;
                UI.L(row.transform, "part." + i, Anc.ML, 22, 0, 230, 70, UI.FXB, 22, Color.white, TextAnchor.MiddleLeft, true);
                var lv = UI.Label(row.transform, "Lv", Anc.ML, 250, 0, 90, 70, UI.FBlack, 24, Pal.Gold2);
                var pips = new Shape[10];
                for (int p = 0; p < 10; p++) pips[p] = UI.Box(row.transform, "P" + p, Anc.ML, 340 + p * 26, 0, 20, 30, new Color(1, 1, 1, 0.12f), 5f);
                var pros = new Text[3];
                for (int p = 0; p < 3; p++)
                {
                    var pb = UI.Box(row.transform, "Pro" + p, Anc.MR, 20 + (2 - p) * 54, 0, 46, 40, new Color(1, 1, 1, 0.06f), 0f, 8f);
                    pb.Border = 1.5f; pb.BorderColor = new Color(1, 1, 1, 0.2f);
                    pros[p] = UI.Label(pb.transform, "T", Anc.C, 0, 0, 46, 40, UI.FBlack, 20, Pal.Grey, TextAnchor.MiddleCenter);
                    pros[p].text = ((char)('A' + p)).ToString();
                }
                UI.Hit(row.rectTransform, () => Select(k));
                _rows.Add(row); _rowLv.Add(lv); _pips.Add(pips); _proTags.Add(pros);
            }

            var det = UI.Panel(Root, "Detail", Anc.TR, 30, 120, 1000, 800, true);
            _tabPerf = UI.Button(det.transform, "upgrade.tab_perf", Anc.TL, 28, 22, 260, 58, UI.Btn.TabOn, () => SetTab(0), 20, 12f);
            _tabDet = UI.Button(det.transform, "upgrade.tab_details", Anc.TL, 298, 22, 260, 58, UI.Btn.Tab, () => SetTab(1), 20, 12f);
            _cards = UI.Label(det.transform, "Cards", Anc.TR, 28, 26, 400, 50, UI.FXB, 20, Pal.Cyan, TextAnchor.MiddleRight);
            _partName = UI.Label(det.transform, "Part", Anc.TL, 32, 100, 900, 56, UI.FBlack, 38, Color.white);
            _partDesc = UI.Label(det.transform, "Desc", Anc.TL, 32, 154, 930, 64, UI.FBold, 21, Pal.Grey, TextAnchor.UpperLeft);
            _detail = UI.Rect(det.transform, "Rows");
            UI.Place(_detail, Anc.TL, 32, 226, 936, 360);
            var prBox = UI.Box(det.transform, "PR", Anc.BL, 32, 130, 470, 90, new Color(1, 1, 1, 0.05f), 0f, 12f);
            UI.L(prBox.transform, "upgrade.pr", Anc.TL, 18, 8, 200, 30, UI.FBold, 18, Pal.Grey, TextAnchor.MiddleLeft, true);
            _prNow = UI.Label(prBox.transform, "Now", Anc.BL, 18, 6, 180, 50, UI.FBlack, 40, Color.white);
            _prNext = UI.Label(prBox.transform, "Next", Anc.BL, 190, 6, 260, 50, UI.FBlack, 40, Pal.Green);
            _cost = UI.Label(det.transform, "Cost", Anc.BR, 32, 150, 420, 50, UI.FBlack, 34, Pal.Gold2, TextAnchor.MiddleRight);
            _upBtn = UI.Button(det.transform, "upgrade.do", Anc.BR, 32, 34, 430, 90, UI.Btn.Gold, DoUpgrade, 34);
            _proBtn = UI.Button(det.transform, "upgrade.pro", Anc.BL, 32, 34, 430, 90, UI.Btn.Cyan, DoPro, 26);
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            Refresh();
        }

        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Select(int i) { _sel = i; Refresh(); }
        void SetTab(int t) { _tab = t; Refresh(); }

        OwnedCar Own { get { var p = SaveSystem.P; return p.Find(p.SelectedCarId); } }

        void Refresh()
        {
            var p = SaveSystem.P;
            var own = Own;
            if (own == null) return;
            var car = VehicleCatalog.Get(own.Id);
            _carName.text = car.Name;
            for (int i = 0; i < 8; i++)
            {
                int lv = own.Levels[i];
                _rowLv[i].text = Loc.T("lv.short", lv);
                for (int k = 0; k < 10; k++) _pips[i][k].SetFill(k < lv ? (lv >= 10 ? Pal.Green : Pal.Gold) : new Color(1, 1, 1, 0.12f));
                for (int k = 0; k < 3; k++) _proTags[i][k].color = own.Pro[i] > k ? Pal.Cyan : new Color(1, 1, 1, 0.3f);
                _rows[i].Border = i == _sel ? 2f : 0f;
                _rows[i].BorderColor = Pal.Gold;
                _rows[i].SetFill(i == _sel ? new Color(1f, 0.72f, 0f, 0.10f) : new Color(1, 1, 1, 0.04f));
            }
            UI.SetStyle(_tabPerf, _tab == 0 ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.SetStyle(_tabDet, _tab == 1 ? UI.Btn.TabOn : UI.Btn.Tab);
            int sel = _sel;
            UI.SetKey(_partName, "part." + sel);
            UI.SetKey(_partDesc, "partdesc." + sel);
            _cards.text = Loc.T("upgrade.cards", p.ProCards[sel]);

            int lvNow = own.Levels[sel];
            int prNow = UpgradeMath.PR(car, own.Levels, own.Pro);
            var next = (int[])own.Levels.Clone();
            var nextPro = (int[])own.Pro.Clone();
            bool maxed = lvNow >= UpgradeMath.MaxLevel;
            if (!maxed) next[sel]++;
            else if (nextPro[sel] < UpgradeMath.ProTiers) nextPro[sel]++;
            int prNext = UpgradeMath.PR(car, next, nextPro);
            _prNow.text = prNow.ToString();
            _prNext.text = prNext > prNow ? "→ " + prNext + "  (+" + (prNext - prNow) + ")" : "";

            UI.Clear(_detail);
            var a = CarStats.For(own.Id, own.Levels, own.Pro);
            var b = CarStats.For(own.Id, next, nextPro);
            if (_tab == 0)
            {
                Row(0, "stat.t400", Loc.Sec(a.T400) + " " + Loc.T("unit.sec"), Delta(a.T400 - b.T400, true));
                Row(1, "stat.z100", Loc.Sec(a.Z100) + " " + Loc.T("unit.sec"), Delta(a.Z100 - b.Z100, true));
                Row(2, "stat.top", Mathf.RoundToInt(GameSettings.SpeedValue(a.Top)) + " " + Loc.T(GameSettings.SpeedUnitKey), DeltaI(GameSettings.SpeedValue(b.Top) - GameSettings.SpeedValue(a.Top)));
                Row(3, "stat.hp", Mathf.RoundToInt(a.Hp) + " " + Loc.T("unit.hp"), DeltaI(b.Hp - a.Hp));
            }
            else
            {
                var prof = CarTuning.Profile(own.Id);
                var spec = CarTuning.Build(own.Id, own.Levels, own.Pro);
                Row(0, "detail.engine", prof.EngineLabel, "");
                Row(1, "detail.drive", Loc.T("drive." + prof.Drive.ToString().ToLowerInvariant()), "");
                Row(2, "detail.gears", spec.GearRatios.Length.ToString(), "");
                Row(3, "detail.mass", Loc.Money((long)spec.MassKg) + " kg", "");
                Row(4, "detail.grip", spec.TireFriction.ToString("0.00", Loc.Culture), "");
            }

            if (!maxed)
            {
                long cost = UpgradeMath.LevelCost(car.Class, lvNow);
                _cost.text = "₺ " + Loc.Money(cost);
                _upBtn.interactable = true;
                UI.SetLabel(_upBtn, "upgrade.do");
            }
            else
            {
                _cost.text = "";
                _upBtn.interactable = false;
                UI.SetLabel(_upBtn, "upgrade.maxed");
            }
            bool proOk = maxed && own.Pro[sel] < UpgradeMath.ProTiers;
            _proBtn.interactable = proOk;
            UI.SetLabel(_proBtn, own.Pro[sel] >= UpgradeMath.ProTiers ? "upgrade.pro_done" : "upgrade.pro", ((char)('A' + Mathf.Min(own.Pro[sel], 2))).ToString());
        }

        string Delta(float improve, bool lowerBetter)
        {
            if (Mathf.Abs(improve) < 0.0005f) return "";
            return (improve > 0 ? "−" : "+") + Mathf.Abs(improve).ToString("0.000", Loc.Culture);
        }
        string DeltaI(float d) { int v = Mathf.RoundToInt(d); return v == 0 ? "" : (v > 0 ? "+" + v : v.ToString()); }

        void Row(int i, string key, string val, string delta)
        {
            var r = UI.Box(_detail, "R" + i, Anc.TL, 0, i * 70, 936, 62, new Color(1, 1, 1, i % 2 == 0 ? 0.04f : 0.02f));
            UI.L(r.transform, key, Anc.ML, 18, 0, 380, 56, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleLeft, true);
            var v = UI.Label(r.transform, "V", Anc.ML, 400, 0, 330, 56, UI.FBlack, 28, Color.white);
            v.text = val;
            var d = UI.Label(r.transform, "D", Anc.MR, 18, 0, 180, 56, UI.FBlack, 26, Pal.Green, TextAnchor.MiddleRight);
            d.text = delta;
        }

        void DoUpgrade()
        {
            var own = Own;
            var r = Ledger.UpgradePart(SaveSystem.P, own.Id, (Part)_sel);
            if (r == TxResult.Ok)
            {
                AudioSynth.I.Play(Sfx.Upgrade);
                Prog.Report(Stat.Upgrade);
                Prog.Notify();
                SaveSystem.SaveNow();
            }
            else UIRoot.I.TxError(r);
        }

        void DoPro()
        {
            var own = Own;
            var car = VehicleCatalog.Get(own.Id);
            long cost = (long)(UpgradeMath.LevelCost(car.Class, UpgradeMath.MaxLevel - 1) * 1.5);
            UIRoot.I.Confirm("upgrade.pro_title", Loc.T("upgrade.pro_body", Loc.T("part." + _sel), "₺ " + Loc.Money(cost)), "upgrade.pro_confirm", () =>
            {
                var r = Ledger.UpgradePro(SaveSystem.P, own.Id, (Part)_sel);
                if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Upgrade); Prog.Notify(); SaveSystem.SaveNow(); }
                else UIRoot.I.TxError(r);
            }, UI.Btn.Cyan);
        }
    }

    public sealed class ScreenCustomize : UIScreen
    {
        int _tab;
        RectTransform _grid;
        readonly List<Button> _tabs = new List<Button>();
        Text _hint;
        static readonly string[] Paints = { "", "#C4121F", "#7A0A12", "#E8E9EC", "#1B1E24", "#0F3D91", "#1E88E5", "#00B8D4", "#2C5E3A", "#7CB342", "#C8A13A", "#FF8A1F", "#FFD600", "#4A2B6B", "#9E9E9E", "#5D4037" };
        static readonly string[] Rims = { "", "#C9CDD3", "#16181D", "#B8892E", "#C4121F", "#E8E9EC", "#1E88E5", "#3A3D44" };
        static readonly string[] Calipers = { "", "#E6192E", "#FFD600", "#1E88E5", "#22E56A", "#FF8A1F", "#E8E9EC", "#16181D" };
        static readonly string[] Aeros = { "", "#16181D", "#C4121F", "#E8E9EC", "#B8892E", "#1E88E5" };
        public const long PaintCost = 15000, RimCost = 8000, CaliperCost = 5000, AeroCost = 10000;

        protected override void Build()
        {
            string[] t = { "custom.paint", "custom.rims", "custom.calipers", "custom.aero", "custom.plate" };
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(Root, t[i], Anc.BL, 30 + i * 250, 200, 240, 66, UI.Btn.Tab, () => { _tab = k; Refresh(); }, 20));
            }
            var pn = UI.Panel(Root, "Swatches", Anc.BL, 30, 20, 1860, 170);
            _grid = UI.Rect(pn.transform, "Grid");
            UI.Place(_grid, Anc.TL, 24, 20, 1810, 130);
            _hint = UI.Label(Root, "Hint", Anc.BR, 40, 210, 600, 50, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleRight);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.GarageScreenShift = 0f;
            var p = SaveSystem.P;
            StartCoroutine(Stage.I.ShowGarageCar(p.SelectedCarId, p.Find(p.SelectedCarId)));
            Refresh();
        }

        public override void OnHide() { Stage.I.GarageScreenShift = -0.9f; }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_grid);
            var p = SaveSystem.P;
            var own = p.Find(p.SelectedCarId);
            if (own == null) return;
            if (_tab == 4)
            {
                var plate = UI.Box(_grid, "Plate", Anc.ML, 0, 0, 420, 100, Pal.Ink, 0f, 6f);
                plate.Border = 5f; plate.BorderColor = Pal.Red2;
                var pt = UI.Label(plate.transform, "T", Anc.C, 0, 0, 400, 90, UI.FBlack, 44, Color.white, TextAnchor.MiddleCenter);
                pt.text = "LENSTEDREAL";
                var info = UI.L(_grid, "custom.plate_info", Anc.ML, 460, 0, 1300, 110, UI.FBold, 24, Pal.Grey, TextAnchor.MiddleLeft);
                UI.SetKey(_hint, "custom.plate_fixed");
                return;
            }
            string[] set = _tab == 0 ? Paints : (_tab == 1 ? Rims : (_tab == 2 ? Calipers : Aeros));
            string cur = _tab == 0 ? own.PaintHex : (_tab == 1 ? own.RimHex : (_tab == 2 ? own.CaliperHex : own.AeroHex));
            long cost = _tab == 0 ? PaintCost : (_tab == 1 ? RimCost : (_tab == 2 ? CaliperCost : AeroCost));
            UI.SetKey(_hint, "custom.cost", "₺ " + Loc.Money(cost));
            for (int i = 0; i < set.Length; i++)
            {
                string hex = set[i];
                var sw = UI.Box(_grid, "S" + i, Anc.ML, i * 112, 0, 100, 100, hex == "" ? Pal.Hex("2A2F3A") : Pal.Hex(hex), 0f, 12f);
                sw.Border = hex == cur ? 4f : 1.5f;
                sw.BorderColor = hex == cur ? Pal.Gold : new Color(1, 1, 1, 0.25f);
                if (hex == "")
                {
                    var t = UI.L(sw.transform, "custom.factory", Anc.C, 0, 0, 96, 96, UI.FXB, 16, Color.white, TextAnchor.MiddleCenter, true);
                }
                int tab = _tab;
                UI.Hit(sw.rectTransform, () => Apply(tab, hex, cost));
            }
        }

        void Apply(int tab, string hex, long cost)
        {
            var p = SaveSystem.P;
            var own = p.Find(p.SelectedCarId);
            if (own == null) return;
            string cur = tab == 0 ? own.PaintHex : (tab == 1 ? own.RimHex : (tab == 2 ? own.CaliperHex : own.AeroHex));
            if (cur == hex) return;
            long price = hex == "" ? 0 : cost;
            if (p.Cash < price) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
            p.Cash -= price;
            if (tab == 0) own.PaintHex = hex; else if (tab == 1) own.RimHex = hex; else if (tab == 2) own.CaliperHex = hex; else own.AeroHex = hex;
            if (Stage.I.GarageCar != null) Stage.I.GarageCar.ApplyLook(own);
            AudioSynth.I.Play(price > 0 ? Sfx.Cash : Sfx.Click);
            Prog.Notify();
            Refresh();
        }
    }
}
