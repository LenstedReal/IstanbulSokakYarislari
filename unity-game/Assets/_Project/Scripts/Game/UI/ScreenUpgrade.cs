// LR / Istanbul Sokak Yarislari - YUKSELT: 8 parca (Lv 1-10) + PRO AYAR A/B/C; PERFORMANS / DETAYLAR sekmeleri,
// yesil artis degerleri, parca ikonlari (Icons/set). KISISELLESTIR: BOYA, JANT, KALIPER, SPOILER/AERO, PLAKA.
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
        Image _partIcon, _costIco;
        // parca sirasi: Motor, Aktarma, Turbo, Nitro, Lastik, Suspansiyon, Fren, Aerodinamik
        static readonly string[] PartIcons = UIX.PartIcons;
        static readonly Color RowTop = Pal.Hex("1A1A21", 0.7f), RowBot = Pal.A(UIX.Carbon, 0.7f);
        RectTransform _detail;
        Button _upBtn, _proBtn, _tabPerf, _tabDet;

        protected override void Build()
        {
            _carName = UI.Label(Root, "Car", Anc.TL, 40, 104, 900, 56, UI.FBlack, 40, UIX.Snow);
            UI.L(Root, "upgrade.title", Anc.TL, 40, 164, 600, 34, UI.FXB, 22, UIX.Crimson, TextAnchor.MiddleLeft, true);
            bool icons = UIX.Has("Icons/set/" + PartIcons[0]);
            var list = UIX.GlassPanel(Root, "Parts", Anc.TL, 30, 200, 820, 720);
            for (int i = 0; i < 8; i++)
            {
                int k = i;
                var row = UIX.GlassRow(list.transform, "Row" + i, Anc.TL, 18, 16 + i * 87, 784, 80, UIX.Crimson);
                if (icons) UI.Img(row.transform, "Ico", Anc.ML, 16, 0, 58, 58, "Icons/set/" + PartIcons[i]);
                UI.L(row.transform, "part." + i, Anc.ML, icons ? 82 : 22, 0, icons ? 172 : 230, 70, UI.FXB, 22, UIX.Snow, TextAnchor.MiddleLeft, true);
                var lv = UI.Label(row.transform, "Lv", Anc.ML, 258, 0, 84, 70, UI.FBlack, 24, UIX.Gold);
                var pips = new Shape[10];
                for (int p = 0; p < 10; p++) pips[p] = UI.Box(row.transform, "P" + p, Anc.ML, 346 + p * 26, 0, 20, 30, new Color(1, 1, 1, 0.12f), 5f);
                var pros = new Text[3];
                for (int p = 0; p < 3; p++)
                {
                    var pb = UI.Box(row.transform, "Pro" + p, Anc.MR, 20 + (2 - p) * 54, 0, 46, 40, new Color(1, 1, 1, 0.06f), 0f, 8f);
                    pb.Border = 1.5f; pb.BorderColor = Pal.A(UIX.Crimson, 0.45f);
                    pros[p] = UI.Label(pb.transform, "T", Anc.C, 0, 0, 46, 40, UI.FBlack, 20, Pal.Grey, TextAnchor.MiddleCenter);
                    pros[p].text = ((char)('A' + p)).ToString();
                }
                UI.Hit(row.rectTransform, () => Select(k));
                _rows.Add(row); _rowLv.Add(lv); _pips.Add(pips); _proTags.Add(pros);
            }

            var det = UIX.GlassPanel(Root, "Detail", Anc.TR, 30, 120, 1000, 800);
            _tabPerf = UI.Button(det.transform, "upgrade.tab_perf", Anc.TL, 28, 22, 260, 58, UI.Btn.TabOn, () => SetTab(0), 20, 12f);
            _tabDet = UI.Button(det.transform, "upgrade.tab_details", Anc.TL, 298, 22, 260, 58, UI.Btn.Tab, () => SetTab(1), 20, 12f);
            _cards = UI.Label(det.transform, "Cards", Anc.TR, 28, 26, 400, 50, UI.FXB, 20, Pal.Cyan, TextAnchor.MiddleRight);
            var pi = UI.Place(UI.Rect(det.transform, "PartIco"), Anc.TL, 32, 96, 64, 64);
            _partIcon = pi.gameObject.AddComponent<Image>();
            _partIcon.preserveAspect = true; _partIcon.raycastTarget = false; _partIcon.color = new Color(1, 1, 1, 0);
            _partName = UI.Label(det.transform, "Part", Anc.TL, icons ? 110 : 32, 100, icons ? 820 : 900, 56, UI.FBlack, 38, UIX.Snow);
            _partDesc = UI.Label(det.transform, "Desc", Anc.TL, 32, 154, 930, 64, UI.FBold, 21, Pal.Grey, TextAnchor.UpperLeft);
            _detail = UI.Rect(det.transform, "Rows");
            UI.Place(_detail, Anc.TL, 32, 226, 936, 360);
            var prBox = UIX.GlassRow(det.transform, "PR", Anc.BL, 32, 130, 470, 90, UIX.Gold, 0.6f);
            UI.L(prBox.transform, "upgrade.pr", Anc.TL, 18, 8, 200, 30, UI.FBold, 18, Pal.Grey, TextAnchor.MiddleLeft, true);
            _prNow = UI.Label(prBox.transform, "Now", Anc.BL, 18, 6, 180, 50, UI.FBlack, 40, Color.white);
            _prNext = UI.Label(prBox.transform, "Next", Anc.BL, 190, 6, 260, 50, UI.FBlack, 40, Pal.Green);
            _cost = UI.Label(det.transform, "Cost", Anc.BR, 32, 150, 376, 50, UI.FBlack, 34, UIX.Gold, UIX.Has("Icons/set/nakit") ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            _costIco = UI.Img(det.transform, "CostIco", Anc.BR, 414, 152, 46, 46, UIX.Icon("nakit"));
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
                _rows[i].Border = i == _sel ? 2f : 1f;
                _rows[i].BorderColor = i == _sel ? UIX.Gold : new Color(1f, 1f, 1f, 0.07f);
                _rows[i].StripeColor = i == _sel ? UIX.Gold : UIX.Crimson;
                if (i == _sel) _rows[i].SetGradient(Pal.A(UIX.Gold, 0.16f), Pal.A(UIX.Carbon, 0.75f));
                else _rows[i].SetGradient(RowTop, RowBot);
            }
            UI.SetStyle(_tabPerf, _tab == 0 ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.SetStyle(_tabDet, _tab == 1 ? UI.Btn.TabOn : UI.Btn.Tab);
            int sel = _sel;
            UI.SetKey(_partName, "part." + sel);
            UI.SetKey(_partDesc, "partdesc." + sel);
            var psp = UI.Sprite("Icons/set/" + PartIcons[Mathf.Clamp(sel, 0, PartIcons.Length - 1)]);
            _partIcon.sprite = psp;
            _partIcon.color = psp != null ? Color.white : new Color(1, 1, 1, 0);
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
                Row(0, "stat.t400", Loc.Sec(a.T400) + " " + Loc.T("unit.sec"), Delta(a.T400 - b.T400, true), "bayrak");
                Row(1, "stat.z100", Loc.Sec(a.Z100) + " " + Loc.T("unit.sec"), Delta(a.Z100 - b.Z100, true), "kronometre");
                Row(2, "stat.top", Mathf.RoundToInt(GameSettings.SpeedValue(a.Top)) + " " + Loc.T(GameSettings.SpeedUnitKey), DeltaI(GameSettings.SpeedValue(b.Top) - GameSettings.SpeedValue(a.Top)), "hiz");
                Row(3, "stat.hp", Mathf.RoundToInt(a.Hp) + " " + Loc.T("unit.hp"), DeltaI(b.Hp - a.Hp), "motor");
            }
            else
            {
                var prof = CarTuning.Profile(own.Id);
                var spec = CarTuning.Build(own.Id, own.Levels, own.Pro);
                Row(0, "detail.engine", Loc.Engine(prof.EngineLabel), "", "ecu");
                Row(1, "detail.drive", Loc.T("drive." + prof.Drive.ToString().ToLowerInvariant()), "", "jant");
                Row(2, "detail.gears", spec.GearRatios.Length.ToString(), "", "sanziman");
                Row(3, "detail.mass", Loc.Money((long)spec.MassKg) + " kg", "", "agirlik");
                Row(4, "detail.grip", spec.TireFriction.ToString("0.00", Loc.Culture), "", "lastik");
            }

            if (!maxed)
            {
                long cost = UpgradeMath.LevelCost(car.Class, lvNow);
                _cost.text = Loc.Money(cost);
                _upBtn.interactable = true;
                UI.SetLabel(_upBtn, "upgrade.do");
            }
            else
            {
                _cost.text = "";
                _upBtn.interactable = false;
                UI.SetLabel(_upBtn, "upgrade.maxed");
            }
            _costIco.gameObject.SetActive(!maxed);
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

        void Row(int i, string key, string val, string delta, string icon)
        {
            var r = UIX.GlassRow(_detail, "R" + i, Anc.TL, 0, i * 70, 936, 62, Pal.A(UIX.Crimson, i % 2 == 0 ? 0.9f : 0.55f), i % 2 == 0 ? 0.6f : 0.45f);
            bool ic = UIX.Has("Icons/set/" + icon);
            if (ic) UI.Img(r.transform, "Ico", Anc.ML, 16, 0, 46, 46, "Icons/set/" + icon);
            UI.L(r.transform, key, Anc.ML, ic ? 72 : 18, 0, ic ? 320 : 380, 56, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleLeft, true);
            var v = UI.Label(r.transform, "V", Anc.ML, 400, 0, 330, 56, UI.FBlack, 28, UIX.Snow);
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
            UIRoot.I.Confirm("upgrade.pro_title", Loc.T("upgrade.pro_body", Loc.T("part." + _sel), Loc.Money(cost)), "upgrade.pro_confirm", () =>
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
        Button _buy;
        string _pend;   // onizlenen, henuz alinmamis secim
        static readonly string[] Paints = { "", "#C4121F", "#7A0A12", "#E8E9EC", "#1B1E24", "#0F3D91", "#1E88E5", "#00B8D4", "#2C5E3A", "#7CB342", "#C8A13A", "#FF8A1F", "#FFD600", "#4A2B6B", "#9E9E9E", "#5D4037" };
        static readonly string[] Rims = { "", "#C9CDD3", "#16181D", "#B8892E", "#C4121F", "#E8E9EC", "#1E88E5", "#3A3D44" };
        static readonly string[] Calipers = { "", "#E6192E", "#FFD600", "#1E88E5", "#22E56A", "#FF8A1F", "#E8E9EC", "#16181D" };
        static readonly string[] Aeros = { "", "#16181D", "#C4121F", "#E8E9EC", "#B8892E", "#1E88E5" };
        public const long PaintCost = 15000, RimCost = 8000, CaliperCost = 5000, AeroCost = 10000, RideCost = 6000, StickerCost = 7000, TintCost = 5000, SeatCost = 6000, NeonCost = 12000, LightCost = 7000, FinishCost = 9000;
        static readonly string[] FinishKeys = { "custom.gloss", "custom.metallic", "custom.matte", "custom.pearl" };
        static readonly string[] Seats = { "", "#16181D", "#8B2A1E", "#C4121F", "#D8C7A8", "#E8E9EC", "#0F3D91", "#5D4037" };
        static readonly string[] Neons = { "", "#FF1744", "#FF8A1F", "#FFD600", "#22E56A", "#00E5FF", "#2979FF", "#B040FF", "#FF4FC3", "#FFFFFF" };
        static readonly string[] Lights = { "", "#FFD600", "#FF8A1F", "#FF4FC3", "#B040FF", "#2979FF", "#00E5FF", "#22E56A" };

        protected override void Build()
        {
            // plaka sekmesi yok (plaka sabit: LENSTEDREAL); yerine surus yuksekligi ve cikartma
            string[] t = { "custom.paint", "custom.rims", "custom.calipers", "custom.aero", "custom.ride", "custom.sticker", "custom.tint", "custom.seat", "custom.neon", "custom.light", "custom.finish" };
            for (int i = 0; i < t.Length; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(Root, t[i], Anc.BL, 30 + i * 170, 200, 164, 66, UI.Btn.Tab, () => { CancelPreview(); _tab = k; Refresh(); }, 15));
                if (i < 2) UIX.ButtonIcon(_tabs[i], i == 0 ? "boya" : "jant");   // sekme ikonu: yazinin solunda
            }
            var pn = UIX.GlassPanel(Root, "Swatches", Anc.BL, 30, 20, 1860, 170);
            _grid = UI.Rect(pn.transform, "Grid");
            UI.Place(_grid, Anc.TL, 24, 20, 1810, 130);
            _hint = UI.Label(Root, "Hint", Anc.BR, 40, 280, 640, 50, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleRight);
            _buy = UI.Button(Root, "custom.apply", Anc.BR, 30, 276, 440, 66, UI.Btn.Gold, Buy, 24);
        }

        public override void OnShow(object arg)
        {
            _pend = null;
            Stage.I.EnterGarage();
            Stage.I.GarageScreenShift = 0f;
            var p = SaveSystem.P;
            StartCoroutine(Stage.I.ShowGarageCar(p.SelectedCarId, p.Find(p.SelectedCarId)));
            Refresh();
        }

        public override void OnHide() { CancelPreview(); Stage.I.GarageScreenShift = -0.9f; }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_grid);
            var p = SaveSystem.P;
            var own = p.Find(p.SelectedCarId);
            if (own == null) return;
            _buy.gameObject.SetActive(_pend != null);
            _hint.gameObject.SetActive(_pend == null);
            if (_pend != null)
            {
                if (Owns(own, _tab, _pend)) UI.SetLabel(_buy, "custom.apply_free");
                else UI.SetLabel(_buy, "custom.apply", Loc.Money(CostOf(_tab)));
            }
            if ((_tab >= 4 && _tab <= 6) || _tab == 10)
            {
                bool tint = _tab == 6, fin = _tab == 10, ride = _tab == 4 || tint || fin;   // ikisi de kademe kutusu
                int cnt = fin ? CarRig.FinishCount : tint ? CarRig.TintLevels : (ride ? CarRig.RideLevels : CarRig.StickerCount + 1);
                long c2 = CostOf(_tab);
                UI.SetKey(_hint, "custom.cost", Loc.T("cur.cash.n", Loc.Money(c2)));
                for (int i = 0; i < cnt; i++)
                {
                    int v = i;
                    float w = ride ? 220f : (i == 0 ? 120f : 260f);
                    float x = ride ? i * 232f : (i == 0 ? 0f : 132f + (i - 1) * 272f);
                    var sw = UI.Box(_grid, "V" + i, Anc.ML, x, 0, w, 100, Pal.Hex("2A2F3A"), 0f, 12f);
                    Frame(sw, own, v.ToString());
                    if (ride)
                    {
                        var lt = UI.Label(sw.transform, "T", Anc.C, 0, 0, w - 16, 90, UI.FXB, 24, Color.white, TextAnchor.MiddleCenter);
                        lt.text = fin ? Loc.T(FinishKeys[i]) : i == 0 ? Loc.T("custom.factory") : tint ? Loc.T("fmt.pct", i == 1 ? 35 : i == 2 ? 60 : 85) : "-" + (i * 1.5f).ToString("0.#", Loc.Culture) + " cm";
                    }
                    else if (i == 0) UI.L(sw.transform, "custom.none", Anc.C, 0, 0, w - 12, 90, UI.FXB, 20, Color.white, TextAnchor.MiddleCenter, true);
                    else UI.Img(sw.transform, "I", Anc.C, 0, 0, w - 16, (w - 16) / 4f, "Brand/cikartma_" + i);
                    UI.Hit(sw.rectTransform, () => Preview(v.ToString()));
                }
                return;
            }
            string[] set = _tab == 0 ? Paints : (_tab == 1 ? Rims : (_tab == 2 ? Calipers : (_tab == 3 ? Aeros : (_tab == 7 ? Seats : (_tab == 8 ? Neons : Lights)))));
            long cost = CostOf(_tab);
            UI.SetKey(_hint, "custom.cost", Loc.T("cur.cash.n", Loc.Money(cost)));
            for (int i = 0; i < set.Length; i++)
            {
                string hex = set[i];
                var sw = UI.Box(_grid, "S" + i, Anc.ML, i * 112, 0, 100, 100, hex == "" ? Pal.Hex("2A2F3A") : Pal.Hex(hex), 0f, 12f);
                Frame(sw, own, hex);
                if (hex == "")
                {
                    var t = UI.L(sw.transform, "custom.factory", Anc.C, 0, 0, 96, 96, UI.FXB, 16, Color.white, TextAnchor.MiddleCenter, true);
                }
                UI.Hit(sw.rectTransform, () => Preview(hex));
            }
        }

        // ---------- once onizleme, sonra UYGULA ile satin alma
        static bool Free(string v) { return v == "" || v == "0"; }

        static string Get(OwnedCar o, int tab)
        {
            switch (tab)
            {
                case 0: return o.PaintHex;
                case 1: return o.RimHex;
                case 2: return o.CaliperHex;
                case 3: return o.AeroHex;
                case 4: return o.RideLevel.ToString();
                case 6: return o.Tint.ToString();
                case 7: return o.SeatHex;
                case 8: return o.NeonHex;
                case 9: return o.LightHex;
                case 10: return o.Finish.ToString();
                default: return o.Sticker.ToString();
            }
        }

        static void Set(OwnedCar o, int tab, string v)
        {
            switch (tab)
            {
                case 0: o.PaintHex = v; break;
                case 1: o.RimHex = v; break;
                case 2: o.CaliperHex = v; break;
                case 3: o.AeroHex = v; break;
                case 4: o.RideLevel = int.Parse(v); break;
                case 6: o.Tint = int.Parse(v); break;
                case 7: o.SeatHex = v; break;
                case 8: o.NeonHex = v; break;
                case 9: o.LightHex = v; break;
                case 10: o.Finish = int.Parse(v); break;
                default: o.Sticker = int.Parse(v); break;
            }
        }

        static long CostOf(int tab)
        {
            switch (tab)
            {
                case 0: return PaintCost;
                case 1: return RimCost;
                case 2: return CaliperCost;
                case 3: return AeroCost;
                case 4: return RideCost;
                case 6: return TintCost;
                case 7: return SeatCost;
                case 8: return NeonCost;
                case 9: return LightCost;
                case 10: return FinishCost;
                default: return StickerCost;
            }
        }

        static bool Owns(OwnedCar o, int tab, string v) { return Free(v) || Get(o, tab) == v || o.Unlocked.Contains(tab + ":" + v); }

        OwnedCar Own { get { var p = SaveSystem.P; return p.Find(p.SelectedCarId); } }

        static void Show(OwnedCar look) { if (Stage.I.GarageCar != null) Stage.I.GarageCar.ApplyLook(look); }

        void Preview(string v)
        {
            var own = Own;
            if (own == null) return;
            _pend = Get(own, _tab) == v ? null : v;
            var look = new OwnedCar { Id = own.Id, PaintHex = own.PaintHex, RimHex = own.RimHex, CaliperHex = own.CaliperHex, AeroHex = own.AeroHex, RideLevel = own.RideLevel, Sticker = own.Sticker, Tint = own.Tint, SeatHex = own.SeatHex, NeonHex = own.NeonHex, LightHex = own.LightHex, Finish = own.Finish };
            if (_pend != null) Set(look, _tab, _pend);
            Show(look);
            Refresh();
        }

        /// <summary>Alinmamis onizlemeyi birakir, araci gercek gorunumune dondurur.</summary>
        void CancelPreview()
        {
            if (_pend == null) return;
            _pend = null;
            if (Own != null) Show(Own);
        }

        void Buy()
        {
            var p = SaveSystem.P;
            var own = Own;
            if (own == null || _pend == null) return;
            long price = Owns(own, _tab, _pend) ? 0 : CostOf(_tab);
            if (p.Cash < price) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
            p.Cash -= price;
            // eskisi de elde kalir: geri donmek ucretsiz
            string old = Get(own, _tab);
            if (!Free(old) && !own.Unlocked.Contains(_tab + ":" + old)) own.Unlocked.Add(_tab + ":" + old);
            if (!Free(_pend) && !own.Unlocked.Contains(_tab + ":" + _pend)) own.Unlocked.Add(_tab + ":" + _pend);
            Set(own, _tab, _pend);
            _pend = null;
            Show(own);
            if (price > 0) AudioSynth.I.Play(Sfx.Cash);
            Prog.Notify();
            Refresh();
        }

        /// <summary>Kutucuk cercevesi: takili = altin, onizlenen = camgobegi, sahip olunan = yesil.</summary>
        void Frame(Shape sw, OwnedCar own, string v)
        {
            bool cur = Get(own, _tab) == v, pend = _pend == v;
            sw.Border = cur || pend ? 4f : (!Free(v) && Owns(own, _tab, v) ? 2.5f : 1.5f);
            sw.BorderColor = pend ? Pal.Cyan : (cur ? Pal.Gold : (!Free(v) && Owns(own, _tab, v) ? Pal.Green : new Color(1, 1, 1, 0.25f)));
        }
    }
}
