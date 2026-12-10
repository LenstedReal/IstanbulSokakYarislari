// LR / Istanbul Sokak Yarislari - KOLEKSIYON, ENVANTER, MOD SECIMI, BOLGE SECIMI, KARIYER (etkinlikler).
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class ScreenCollection : UIScreen
    {
        int _filter;
        RectTransform _grid;
        readonly List<Button> _tabs = new List<Button>();
        Text _summary;

        protected override void Build()
        {
            UI.L(Root, "collection.title", Anc.TL, 40, 104, 700, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            _summary = UI.Label(Root, "Sum", Anc.TR, 40, 112, 700, 50, UI.FXB, 24, Pal.Grey, TextAnchor.MiddleRight);
            string[] f = { "filter.all", "B", "A", "S" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var b = UI.Button(Root, i == 0 ? f[0] : "", Anc.TL, 40 + i * 140, 172, 130, 56, UI.Btn.Tab, () => { _filter = k; Refresh(); }, 20, 12f);
                if (i > 0) { var t = UI.Label(b.transform, "Label", Anc.C, 0, 0, 120, 50, UI.FBlack, 28, Color.white, TextAnchor.MiddleCenter); t.text = f[i]; }
                _tabs.Add(b);
            }
            ScrollRect sr;
            _grid = UI.VScroll(Root, "Grid", Anc.TL, 40, 244, 1840, 800, out sr);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _filter ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_grid);
            var p = SaveSystem.P;
            int n = 0;
            foreach (var c in VehicleCatalog.All)
            {
                if (_filter == 1 && c.Class != CarClass.B) continue;
                if (_filter == 2 && c.Class != CarClass.A) continue;
                if (_filter == 3 && c.Class != CarClass.S) continue;
                int col = n % 4, row = n / 4;
                n++;
                var own = p.Find(c.Id);
                var card = UI.Box(_grid, "C_" + c.Id, Anc.TL, col * 462, row * 400, 446, 384, Pal.Hex("10131B", 0.95f), 0f, 16f);
                card.Border = own != null ? 2f : 1f; card.BorderColor = own != null ? Pal.Green : new Color(1, 1, 1, 0.12f);
                UI.Box(card.transform, "Stripe", Anc.TL, 0, 0, 446, 5, Pal.ClassColor(c.Class));
                UI.Img(card.transform, "Img", Anc.TC, 0, 12, 430, 242, UI.CarSprite(c.Id));
                var nm = UI.Label(card.transform, "N", Anc.TL, 18, 256, 330, 40, UI.FBlack, 26, Color.white); nm.text = c.Name;
                UI.ClassBadge(card.transform, Anc.TR, 16, 258, 38, c.Class);
                var pr = UI.Label(card.transform, "PR", Anc.TL, 18, 294, 400, 30, UI.FBold, 18, Pal.Grey);
                pr.text = Loc.T("collection.pr_range", c.StockPR, c.MaxPR);
                if (own != null)
                {
                    var t = UI.L(card.transform, "garage.owned", Anc.BL, 18, 16, 200, 48, UI.FXB, 22, Pal.Green, TextAnchor.MiddleLeft, true);
                    string id0 = c.Id;
                    UI.Button(card.transform, "garage.view", Anc.BR, 16, 14, 200, 52, UI.Btn.Dark, () => UIRoot.I.Go("garage", id0), 20, 12f);
                }
                else
                {
                    var price = UI.Label(card.transform, "Price", Anc.BL, 18, 74, 410, 30, UI.FBlack, 22, Pal.Gold2); price.text = ScreenGarage.PriceText(c);
                    var cc = c;
                    UI.Button(card.transform, "collection.test", Anc.BL, 16, 14, 200, 52, UI.Btn.Dark, () =>
                    {
                        var req = new MapRequest(RaceMode.Test) { TestCarId = cc.Id };
                        UIRoot.I.Go("map", req);
                    }, 20, 12f);
                    UI.Button(card.transform, cc.PriceCurrency == Currency.Event ? "garage.event_car" : "garage.buy", Anc.BR, 16, 14, 210, 52,
                        cc.PriceCurrency == Currency.Event ? UI.Btn.Ghost : UI.Btn.Gold, () => ScreenGarage.BuyFlow(cc, Refresh), 20, 12f);
                }
            }
            _grid.sizeDelta = new Vector2(0, ((n + 3) / 4) * 400 + 20);
            _summary.text = Loc.T("garage.count", p.Cars.Count, VehicleCatalog.All.Length, Mathf.RoundToInt(p.Cars.Count * 100f / VehicleCatalog.All.Length));
        }
    }

    public sealed class ScreenInventory : UIScreen
    {
        RectTransform _body;
        protected override void Build()
        {
            UI.L(Root, "inventory.title", Anc.TL, 40, 104, 700, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            var pn = UI.Panel(Root, "Body", Anc.TL, 40, 176, 1840, 860);
            _body = (RectTransform)pn.transform;
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            UI.Clear(_body);
            var p = SaveSystem.P;
            UI.L(_body, "inventory.procards", Anc.TL, 30, 20, 800, 44, UI.FXB, 26, Pal.Cyan, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 8; i++)
            {
                var c = UI.Box(_body, "Pc" + i, Anc.TL, 30 + (i % 4) * 450, 76 + (i / 4) * 130, 430, 116, new Color(0f, 0.83f, 1f, 0.06f), 0f, 12f);
                c.Border = 1.5f; c.BorderColor = Pal.A(Pal.Cyan, 0.4f);
                UI.L(c.transform, "part." + i, Anc.TL, 20, 12, 300, 40, UI.FXB, 22, Color.white, TextAnchor.MiddleLeft, true);
                var n = UI.Label(c.transform, "N", Anc.BL, 20, 10, 300, 50, UI.FBlack, 40, p.ProCards[i] > 0 ? Pal.Cyan : Pal.Grey2);
                n.text = "x" + p.ProCards[i];
                UI.Img(c.transform, "I", Anc.MR, 16, 0, 80, 80, "Icons/icon_disli");
            }
            UI.L(_body, "inventory.crates", Anc.TL, 30, 352, 800, 44, UI.FXB, 26, Pal.Gold, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var c = UI.Box(_body, "Cr" + i, Anc.TL, 30 + i * 600, 408, 580, 170, new Color(1f, 0.72f, 0f, 0.05f), 0f, 14f);
                c.Border = 1.5f; c.BorderColor = Pal.A(Pal.Gold, 0.4f);
                UI.Img(c.transform, "I", Anc.ML, 16, 0, 130, 130, "Icons/icon_sandik");
                UI.L(c.transform, "crate." + i, Anc.TL, 160, 18, 400, 44, UI.FBlack, 28, Color.white, TextAnchor.MiddleLeft, true);
                var n = UI.Label(c.transform, "N", Anc.TL, 160, 62, 200, 44, UI.FBlack, 34, Pal.Gold2); n.text = "x" + p.Crates[i];
                var b = UI.Button(c.transform, "crate.open", Anc.BR, 18, 18, 230, 60, UI.Btn.Gold, () => Popups.OpenCrate(k, Refresh), 22, 12f);
                b.interactable = p.Crates[i] > 0;
            }
            UI.L(_body, "inventory.cars", Anc.TL, 30, 610, 800, 44, UI.FXB, 26, Pal.Green, TextAnchor.MiddleLeft, true);
            ScrollRect sr;
            var strip = UI.HScroll(_body, "Cars", Anc.TL, 30, 664, 1780, 170, out sr);
            int idx = 0;
            foreach (var oc in p.Cars)
            {
                var info = VehicleCatalog.Get(oc.Id);
                var card = UI.Box(strip, "C", Anc.TL, idx * 290, 0, 276, 170, Pal.Hex("10131B", 0.95f), 0f, 10f);
                card.rectTransform.anchorMin = new Vector2(0, 1); card.rectTransform.anchorMax = new Vector2(0, 1);
                card.Border = oc.Id == p.SelectedCarId ? 2f : 1f; card.BorderColor = oc.Id == p.SelectedCarId ? Pal.Green : new Color(1, 1, 1, 0.12f);
                UI.Img(card.transform, "I", Anc.TC, 0, 6, 266, 120, UI.CarSprite(oc.Id));
                var nm = UI.Label(card.transform, "N", Anc.BL, 10, 6, 200, 36, UI.FXB, 18, Color.white); nm.text = info.Name;
                var pr = UI.Label(card.transform, "PR", Anc.BR, 10, 6, 80, 36, UI.FBlack, 20, Pal.Gold2, TextAnchor.MiddleRight); pr.text = Ledger.CarPR(p, oc.Id).ToString();
                string id = oc.Id;
                UI.Hit(card.rectTransform, () => { p.SelectedCarId = id; Prog.Notify(); UIRoot.I.Go("garage", id); });
                idx++;
            }
            strip.sizeDelta = new Vector2(Mathf.Max(1780f, idx * 290f), 0);
        }
    }

    public sealed class ScreenModes : UIScreen
    {
        RectTransform _cards;
        protected override void Build()
        {
            UI.L(Root, "modes.title", Anc.TL, 40, 104, 900, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            UI.L(Root, "modes.ai_note", Anc.TR, 40, 112, 900, 50, UI.FXB, 22, Pal.Cyan, TextAnchor.MiddleRight, true);
            _cards = UI.Rect(Root, "Cards");
            UI.Place(_cards, Anc.TL, 40, 186, 1840, 860);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            UI.Clear(_cards);
            var p = SaveSystem.P;
            var car = VehicleCatalog.Get(p.SelectedCarId);
            string[] keys = { "mode.career", "mode.bet", "mode.fourp", "mode.pink", "mode.quick", "mode.daily" };
            string[] icons = { "Icons/icon_kupa", "Icons/icon_nakit_deste", "Icons/icon_altin_kulce", "Icons/icon_zarf", "Icons/icon_nitro_tupu", "Icons/icon_takvim" };
            bool[] online = { false, true, true, true, false, false };
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                int col = i % 3, row = i / 3;
                var c = UI.Box(_cards, "M" + i, Anc.TL, col * 620, row * 420, 600, 400, Color.white, 0f, 20f);
                c.SetGradient(Pal.Hex("1C2230", 0.94f), Pal.Hex("0C0F15", 0.94f));
                c.Border = 2f; c.BorderColor = i == 0 ? Pal.Gold : new Color(1, 1, 1, 0.12f);
                c.LeftStripe = true; c.StripeColor = i == 0 ? Pal.Gold : Pal.Red2; c.StripeWidth = 6f;
                UI.Img(c.transform, "I", Anc.TR, 26, 26, 120, 120, icons[i]);
                UI.L(c.transform, keys[i], Anc.TL, 34, 30, 420, 60, UI.FBlack, 38, Color.white, TextAnchor.MiddleLeft, true);
                UI.L(c.transform, keys[i] + ".desc", Anc.TL, 34, 100, 400, 140, UI.FBold, 21, Pal.Grey, TextAnchor.UpperLeft);
                var info = UI.Label(c.transform, "Info", Anc.BL, 34, 100, 540, 40, UI.FXB, 21, Pal.Gold2);
                switch (i)
                {
                    case 0: info.text = Loc.T("mode.career.progress", Mathf.Min(p.CareerIndex + 1, Career.Count), Career.Count); break;
                    case 1: info.text = Loc.T("mode.bet.limit", "₺ " + Loc.Money(GameFlow.BetLimit(car.Class))); break;
                    case 2: info.text = Loc.T("mode.fourp.fee", "₺ " + Loc.Money(GameFlow.FourPFee(car.Class))); break;
                    case 3: info.text = Loc.T(p.Cars.Count > 1 ? "mode.pink.ready" : "mode.pink.need2"); break;
                    case 4: info.text = Loc.T("mode.quick.info"); break;
                    default: info.text = Loc.T(p.DailyTrialDay == SaveSystem.Today ? "mode.daily.done" : "mode.daily.car", VehicleCatalog.Get(GameFlow.DailyTrialCar()).Name); break;
                }
                if (online[i])
                {
                    var tag = UI.Box(c.transform, "AI", Anc.BL, 30, 150, 330, 38, Pal.A(Pal.Cyan, 0.15f), 8f);
                    tag.Border = 1.5f; tag.BorderColor = Pal.Cyan;
                    UI.L(tag.transform, "mode.vs_ai", Anc.C, 0, 0, 320, 36, UI.FXB, 17, Pal.Cyan, TextAnchor.MiddleCenter, true);
                }
                var go = UI.Button(c.transform, "common.select", Anc.BR, 24, 24, 240, 66, i == 0 ? UI.Btn.Gold : UI.Btn.Red, () => Pick(k), 24);
                if (i == 3 && p.Cars.Count < 2) go.interactable = false;
                UI.Hit(c.rectTransform, () => Pick(k));
            }
        }

        void Pick(int i)
        {
            var p = SaveSystem.P;
            switch (i)
            {
                case 0: UIRoot.I.Go("career"); break;
                case 1: UIRoot.I.Go("map", new MapRequest(RaceMode.Bet)); break;
                case 2:
                    {
                        long fee = GameFlow.FourPFee(VehicleCatalog.Get(p.SelectedCarId).Class);
                        if (p.Cash < fee) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
                        UIRoot.I.Go("map", new MapRequest(RaceMode.FourP));
                        break;
                    }
                case 3:
                    if (p.Cars.Count < 2) { UIRoot.I.Toast("mode.pink.need2"); return; }
                    UIRoot.I.Go("map", new MapRequest(RaceMode.PinkSlip));
                    break;
                case 4: UIRoot.I.Go("map", new MapRequest(RaceMode.Quick)); break;
                default: UIRoot.I.Go("map", new MapRequest(RaceMode.Daily) { TestCarId = GameFlow.DailyTrialCar() }); break;
            }
        }
    }

    public sealed class ScreenMap : UIScreen
    {
        MapRequest _req;
        int _track;
        int _dist;   // 0 = 400 m, 1 = 800 m
        readonly List<Shape> _cards = new List<Shape>();
        readonly List<Button> _distBtns = new List<Button>();
        Text _weather, _modeT, _carT;
        public override string BackTo { get { return "modes"; } }

        protected override void Build()
        {
            UI.L(Root, "map.title", Anc.TL, 40, 104, 900, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            _modeT = UI.Label(Root, "Mode", Anc.TR, 40, 112, 900, 50, UI.FXB, 24, Pal.Gold2, TextAnchor.MiddleRight);
            for (int i = 0; i < Tracks.All.Length; i++)
            {
                int k = i;
                var t = Tracks.All[i];
                var c = UI.Box(Root, "T" + i, Anc.TL, 40 + i * 465, 186, 450, 560, Pal.Hex("10131B", 0.95f), 0f, 18f);
                UI.Img(c.transform, "Img", Anc.TC, 0, 6, 438, 420, t.CardSprite, false).preserveAspect = false;
                var shade = UI.Box(c.transform, "Shade", Anc.BC, 0, 0, 450, 200, Color.white);
                shade.SetGradient(new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.92f));
                UI.L(c.transform, t.NameKey, Anc.BL, 22, 74, 420, 56, UI.FBlack, 30, Color.white, TextAnchor.MiddleLeft, true);
                var g = UI.Label(c.transform, "Grip", Anc.BL, 22, 26, 420, 44, UI.FXB, 22, t.Grip >= 0.99f ? Pal.Green : (t.Grip >= 0.8f ? Pal.Gold2 : Pal.Orange));
                g.text = Loc.T("map.grip", Mathf.RoundToInt(t.Grip * 100f)) + " · " + Loc.T(t.Rain ? "weather.rain" : (t.Wet > 0.4f ? "weather.wet" : "weather.dry"));
                UI.Hit(c.rectTransform, () => { _track = k; Refresh(); });
                _cards.Add(c);
            }
            UI.L(Root, "map.distance", Anc.BL, 40, 210, 400, 50, UI.FXB, 24, Pal.Grey, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                var b = UI.Button(Root, i == 0 ? "map.d400" : "map.d800", Anc.BL, 40 + i * 260, 130, 240, 70, UI.Btn.Tab, () => { _dist = k; Refresh(); }, 26);
                _distBtns.Add(b);
            }
            _weather = UI.Label(Root, "Weather", Anc.BL, 600, 130, 800, 70, UI.FXB, 24, Pal.Grey);
            _carT = UI.Label(Root, "Car", Anc.BL, 40, 40, 1000, 60, UI.FXB, 26, Color.white);
            UI.Button(Root, "map.start", Anc.BR, 40, 36, 520, 100, UI.Btn.Gold, Go, 46);
        }

        public override void OnShow(object arg)
        {
            _req = arg as MapRequest ?? _req ?? new MapRequest(RaceMode.Quick);
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            if (_req.Mode == RaceMode.Career)
            {
                // kariyerde pist rakibin semtine gore sabit
                _track = Mathf.Abs(_req.CareerIndex) % Tracks.All.Length;
                _dist = _req.CareerIndex >= 10 ? 1 : 0;
            }
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].Border = i == _track ? 4f : 1.5f;
                _cards[i].BorderColor = i == _track ? Pal.Gold : new Color(1, 1, 1, 0.12f);
                _cards[i].SetVerticesDirty();
            }
            for (int i = 0; i < 2; i++) UI.SetStyle(_distBtns[i], i == _dist ? UI.Btn.TabOn : UI.Btn.Tab);
            var t = Tracks.All[_track];
            _weather.text = Loc.T("map.weather_line", Loc.T(t.NameKey), Mathf.RoundToInt(t.Grip * 100f));
            _modeT.text = Loc.Upper(Loc.T("mode." + ModeKey(_req.Mode)));
            var p = SaveSystem.P;
            string carId = string.IsNullOrEmpty(_req.TestCarId) ? p.SelectedCarId : _req.TestCarId;
            var c = VehicleCatalog.Get(carId);
            _carT.text = Loc.T("map.car", c.Name, string.IsNullOrEmpty(_req.TestCarId) ? Ledger.CarPR(p, carId) : c.StockPR);
        }

        public static string ModeKey(RaceMode m)
        {
            switch (m)
            {
                case RaceMode.Career: return "career";
                case RaceMode.Bet: return "bet";
                case RaceMode.FourP: return "fourp";
                case RaceMode.PinkSlip: return "pink";
                case RaceMode.Daily: return "daily";
                case RaceMode.Test: return "test";
                default: return "quick";
            }
        }

        void Go()
        {
            var t = Tracks.All[_track];
            GameFlow.Launch(_req, t.Id, _dist == 0 ? 400f : 800f);
        }
    }

    public sealed class ScreenCareer : UIScreen
    {
        RectTransform _list;
        public override string BackTo { get { return "modes"; } }
        protected override void Build()
        {
            UI.L(Root, "career.title", Anc.TL, 40, 104, 1000, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            UI.L(Root, "career.sub", Anc.TL, 40, 160, 1300, 40, UI.FBold, 22, Pal.Grey, TextAnchor.MiddleLeft);
            ScrollRect sr;
            _list = UI.VScroll(Root, "List", Anc.TL, 40, 214, 1840, 840, out sr);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            UI.Clear(_list);
            var p = SaveSystem.P;
            for (int i = 0; i < Career.Count; i++)
            {
                var r = Career.Rivals[i];
                bool done = i < p.CareerIndex, current = i == p.CareerIndex, locked = i > p.CareerIndex;
                var row = UI.Box(_list, "R" + i, Anc.TL, 0, i * 112, 1820, 100, current ? new Color(1f, 0.72f, 0f, 0.12f) : Pal.Hex("10131B", 0.9f), 0f, 12f);
                row.Border = current ? 2f : 1f; row.BorderColor = current ? Pal.Gold : new Color(1, 1, 1, 0.1f);
                row.LeftStripe = true; row.StripeColor = done ? Pal.Green : (current ? Pal.Gold : Pal.Grey2);
                var num = UI.Label(row.transform, "N", Anc.ML, 24, 0, 70, 80, UI.FBlack, 40, done ? Pal.Green : Color.white, TextAnchor.MiddleCenter); num.text = (i + 1).ToString();
                var nm = UI.Label(row.transform, "Name", Anc.TL, 110, 10, 520, 44, UI.FBlack, 28, locked ? Pal.Grey2 : Color.white); nm.text = r.Name;
                var ds = UI.Label(row.transform, "Dist", Anc.BL, 110, 10, 520, 36, UI.FBold, 20, Pal.Grey); ds.text = r.District + " · " + VehicleCatalog.Get(r.CarId).Name;
                UI.Img(row.transform, "Car", Anc.ML, 650, 0, 160, 90, UI.CarSprite(r.CarId));
                var pr = UI.Label(row.transform, "PR", Anc.ML, 830, 0, 220, 80, UI.FBlack, 26, Pal.Gold2); pr.text = Loc.T("pr.value", Career.RivalPR(r));
                var rw = UI.Label(row.transform, "Rw", Anc.ML, 1050, 0, 420, 80, UI.FXB, 22, Pal.Green);
                rw.text = "₺ " + Loc.Money(r.CashReward) + (r.GoldReward > 0 ? " · " + Loc.T("cur.gold.n", r.GoldReward) : "") + (r.ProCardReward >= 0 ? " · " + Loc.T("procard.short") : "");
                if (done) UI.L(row.transform, "career.beaten", Anc.MR, 30, 0, 300, 70, UI.FXB, 24, Pal.Green, TextAnchor.MiddleRight, true);
                else if (current)
                {
                    int idx = i;
                    UI.Button(row.transform, "career.challenge", Anc.MR, 20, 0, 300, 70, UI.Btn.Gold, () => UIRoot.I.Go("map", new MapRequest(RaceMode.Career) { CareerIndex = idx }), 26);
                }
                else UI.L(row.transform, "career.locked", Anc.MR, 30, 0, 300, 70, UI.FXB, 22, Pal.Grey2, TextAnchor.MiddleRight, true);
            }
            var fin = UI.Box(_list, "Final", Anc.TL, 0, Career.Count * 112 + 10, 1820, 120, new Color(1, 0.14f, 0.2f, 0.1f), 0f, 12f);
            fin.Border = 2f; fin.BorderColor = Pal.Red2;
            UI.Img(fin.transform, "Car", Anc.ML, 20, 0, 190, 110, UI.CarSprite(Career.EventCarId));
            UI.L(fin.transform, p.EventCarUnlocked ? "career.final_done" : "career.final", Anc.ML, 230, 0, 1500, 100, UI.FBlack, 28, p.EventCarUnlocked ? Pal.Green : Color.white, TextAnchor.MiddleLeft);
            _list.sizeDelta = new Vector2(0, Career.Count * 112 + 150);
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }
    }
}
