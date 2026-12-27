// LR / Istanbul Sokak Yarislari - KOLEKSIYON, ENVANTER, MOD SECIMI, BOLGE SECIMI, KARIYER (etkinlikler).
// Kartlar koyu cam (UIX.GlassPanel); mod kartlari Modes/mod_*.png, kariyer satirlari Rivals/rakip_XX.png kullanir (yoksa eski gorunum).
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
                if (i > 0) { var t = UI.Label(b.transform, "Label", Anc.C, 0, 0, 120, 50, UI.FBlack, 28, Color.white, TextAnchor.MiddleCenter); t.text = f[i]; UIX.ClassOnButton(b, f[i], 44); }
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
                var card = UIX.GlassPanel(_grid, "C_" + c.Id, Anc.TL, col * 462, row * 400, 446, 384, true);
                if (own != null) UIX.Highlight(card, 2f, Pal.Green);
                UI.Box(card.transform, "Stripe", Anc.TC, 0, 8, 330, 4, Pal.ClassColor(c.Class), 3f);
                UI.Img(card.transform, "Img", Anc.TC, 0, 16, 356, 200, UI.CarSprite(c.Id));   // kart duzeni: resim 16..216, ad 222..258, PR/fiyat 262..290, dugmeler 312..364
                var nm = UI.Label(card.transform, "N", Anc.TL, 22, 222, 330, 36, UI.FBlack, 26, UIX.Snow); nm.text = c.Name;
                UIX.ClassBadge(card.transform, Anc.TR, 22, 222, 36, c.Class);
                var pr = UI.Label(card.transform, "PR", Anc.TL, 22, 262, 196, 28, UI.FBold, 18, Pal.Grey);
                pr.text = Loc.T("collection.pr_range", c.StockPR, c.MaxPR);
                if (own != null)
                {
                    var t = UI.L(card.transform, "garage.owned", Anc.BL, 24, 20, 196, 48, UI.FXB, 22, Pal.Green, TextAnchor.MiddleLeft, true);
                    string id0 = c.Id;
                    UI.Button(card.transform, "garage.view", Anc.BR, 24, 20, 196, 52, UI.Btn.Dark, () => UIRoot.I.Go("garage", id0), 20, 12f);
                }
                else
                {
                    // fiyat PR satirinin sag tarafinda: ad/PR satirlariyla ust uste binmez
                    var price = UI.Label(card.transform, "Price", Anc.TR, 22, 262, 200, 28, UI.FBlack, 22, UIX.Gold, TextAnchor.MiddleRight); price.text = ScreenGarage.PriceText(c);
                    var cc = c;
                    UI.Button(card.transform, "collection.test", Anc.BL, 24, 20, 196, 52, UI.Btn.Dark, () =>
                    {
                        var req = new MapRequest(RaceMode.Test) { TestCarId = cc.Id };
                        UIRoot.I.Go("map", req);
                    }, 20, 12f);
                    UI.Button(card.transform, cc.PriceCurrency == Currency.Event ? "garage.event_car" : "garage.buy", Anc.BR, 24, 20, 196, 52,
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
            var pn = UIX.GlassPanel(Root, "Body", Anc.TL, 40, 176, 1840, 860);
            _body = UI.Stretch(UI.Rect(pn.transform, "Content"));   // temizlenen icerik kabi (cerceve korunur)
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
                var c = UIX.GlassRow(_body, "Pc" + i, Anc.TL, 30 + (i % 4) * 450, 76 + (i / 4) * 130, 430, 116, Pal.Cyan, 0.7f);
                c.Border = 1.5f; c.BorderColor = Pal.A(Pal.Cyan, 0.4f);
                UI.L(c.transform, "part." + i, Anc.TL, 20, 12, 300, 40, UI.FXB, 22, UIX.Snow, TextAnchor.MiddleLeft, true);
                var n = UI.Label(c.transform, "N", Anc.BL, 20, 10, 300, 50, UI.FBlack, 40, p.ProCards[i] > 0 ? Pal.Cyan : Pal.Grey2);
                n.text = "x" + p.ProCards[i];
                UI.Img(c.transform, "I", Anc.MR, 16, 0, 84, 84, UIX.First(UIX.PartIcon(i), "Icons/icon_disli"));
            }
            UI.L(_body, "inventory.crates", Anc.TL, 30, 352, 800, 44, UI.FXB, 26, Pal.Gold, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var c = UIX.GlassRow(_body, "Cr" + i, Anc.TL, 30 + i * 600, 408, 580, 170, UIX.Gold, 0.7f);
                c.Border = 1.5f; c.BorderColor = Pal.A(UIX.Gold, 0.4f);
                UIX.Badge(c.transform, "I", Anc.ML, 16, 0, 130, 130, UIX.CratePath(i), UIX.Icon("sandik", "Icons/icon_sandik"));
                UI.L(c.transform, "crate." + i, Anc.TL, 160, 18, 400, 44, UI.FBlack, 28, UIX.Snow, TextAnchor.MiddleLeft, true);
                var n = UI.Label(c.transform, "N", Anc.TL, 160, 62, 200, 44, UI.FBlack, 34, UIX.Gold); n.text = "x" + p.Crates[i];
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
                var card = UIX.GlassRow(strip, "C", Anc.TL, idx * 290, 0, 276, 170, Pal.ClassColor(info.Class), 0.85f);
                card.rectTransform.anchorMin = new Vector2(0, 1); card.rectTransform.anchorMax = new Vector2(0, 1);
                card.Border = oc.Id == p.SelectedCarId ? 2f : 1f; card.BorderColor = oc.Id == p.SelectedCarId ? Pal.Green : new Color(1, 1, 1, 0.12f);
                UI.Img(card.transform, "I", Anc.TC, 0, 6, 266, 120, UI.CarSprite(oc.Id));
                var nm = UI.Label(card.transform, "N", Anc.BL, 10, 6, 200, 36, UI.FXB, 18, Color.white); nm.text = info.Name;
                var pr = UI.Label(card.transform, "PR", Anc.BR, 10, 6, 80, 36, UI.FBlack, 20, UIX.Gold, TextAnchor.MiddleRight); pr.text = Ledger.CarPR(p, oc.Id).ToString();
                UIX.ClassBadge(card.transform, Anc.TR, 8, 8, 30, info.Class);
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
            _cards = UI.Rect(Root, "Cards");
            UI.Place(_cards, Anc.TL, 40, 186, 1840, 860);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            UI.Clear(_cards);
            var p = SaveSystem.P;
            var car = VehicleCatalog.Get(p.SelectedCarId);
            // ruhsat ayri mod degil: bahsin son basamagi (bkz. ScreenBet). 5 kart: ustte 3, altta 2 ortali
            string[] keys = { "mode.career", "mode.bet", "mode.fourp", "mode.quick", "mode.daily" };
            string[] icons =
            {
                UIX.Icon("kariyer", "Icons/icon_kupa"), UIX.Icon("bahis", "Icons/icon_nakit_deste"), UIX.Icon("yaris", "Icons/icon_altin_kulce"),
                UIX.Icon("kronometre", "Icons/icon_nitro_tupu"), UIX.Icon("gunluk_odul", "Icons/icon_takvim")
            };
            // kart arka plan gorselleri (istege bagli): Resources/UI/Modes/mod_*.png
            string[] arts = { "Modes/mod_kariyer", "Modes/mod_bahis", "Modes/mod_4oyuncu", "Modes/mod_hizli", "Modes/mod_gunluk" };
            for (int i = 0; i < keys.Length; i++)
            {
                int k = i;
                int col = i < 3 ? i : i - 3, row = i < 3 ? 0 : 1;
                var c = UIX.GlassPanel(_cards, "M" + i, Anc.TL, col * 620 + (row == 1 ? 310 : 0), row * 420, 600, 400, true);
                var art = UIX.CoverArt(c.transform, arts[i], 600, 400, 6f);
                // alt ucte bir koyu: yazilar gorselin ustunde okunur kalsin (gorsel varsa maskeli kabin icinde)
                if (art != null)
                {
                    var holder = art.transform.parent;
                    UIX.Shade(holder, 280f, 0.97f);
                    UIX.Shade(holder, 130f, 0.6f, true);
                    UIX.FrameOverlay(c.transform, 5f);
                }
                else UIX.Shade(c.transform, 200f, 0.55f, false, 8f, 22f);
                if (i == 0) UIX.Highlight(c, 2.5f, UIX.Gold, true);
                UI.Img(c.transform, "I", Anc.TL, 26, 24, 88, 88, icons[i]);
                UI.L(c.transform, keys[i], Anc.BL, 34, 166, 540, 58, UI.FBlack, 38, UIX.Snow, TextAnchor.MiddleLeft, true);
                UI.Box(c.transform, "Accent", Anc.BL, 36, 160, 90, 4, i == 0 ? UIX.Gold : UIX.Crimson, 3f);
                UI.L(c.transform, keys[i] + ".desc", Anc.BL, 34, 104, 540, 48, UI.FXB, 24, Pal.Hex("E4E7EC"), TextAnchor.MiddleLeft);
                var info = UI.Label(c.transform, "Info", Anc.BL, 34, 34, 290, 50, UI.FXB, 20, UIX.Gold);
                switch (i)
                {
                    case 0: info.text = Loc.T("mode.career.progress", Mathf.Min(p.CareerIndex + 1, Career.Count), Career.Count); break;
                    case 1: info.text = Loc.T("mode.bet.limit", Loc.Money(GameFlow.BetLimit(car.Class))); break;
                    case 2: info.text = Loc.T("mode.fourp.fee", Loc.Money(GameFlow.FourPFee(car.Class))); break;
                    case 3: info.text = Loc.T("mode.quick.info"); break;
                    default: info.text = Loc.T(p.DailyTrialDay == SaveSystem.Today ? "mode.daily.done" : "mode.daily.car", VehicleCatalog.Get(GameFlow.DailyTrialCar()).Name); break;
                }
                UI.Button(c.transform, "common.select", Anc.BR, 26, 26, 236, 64, i == 0 ? UI.Btn.Gold : UI.Btn.Red, () => Pick(k), 24);
                UI.Hit(c.rectTransform, () => Pick(k));
            }
        }

        void Pick(int i)
        {
            var p = SaveSystem.P;
            switch (i)
            {
                case 0: UIRoot.I.Go("career"); break;
                case 1: if (p.Cash < Rewards.MinBet) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; } UIRoot.I.Go("map", new MapRequest(RaceMode.Bet)); break;
                case 2:
                    {
                        long fee = GameFlow.FourPFee(VehicleCatalog.Get(p.SelectedCarId).Class);
                        if (p.Cash < fee) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
                        UIRoot.I.Go("map", new MapRequest(RaceMode.FourP));
                        break;
                    }
                case 3: UIRoot.I.Go("map", new MapRequest(RaceMode.Quick)); break;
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
        readonly List<Text> _grips = new List<Text>();
        readonly List<Button> _distBtns = new List<Button>();
        Text _weather, _modeT, _carT;
        // kariyerden gelindiyse kariyere, koleksiyondaki test surusunden gelindiyse koleksiyona doner
        public override string BackTo
        {
            get
            {
                if (_req != null && _req.Mode == RaceMode.Career) return "career";
                if (_req != null && _req.Mode == RaceMode.Test) return "collection";
                return "modes";
            }
        }

        protected override void Build()
        {
            UI.L(Root, "map.title", Anc.TL, 40, 104, 900, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            _modeT = UI.Label(Root, "Mode", Anc.TR, 40, 112, 900, 50, UI.FXB, 24, Pal.Gold2, TextAnchor.MiddleRight);
            for (int i = 0; i < Tracks.All.Length; i++)
            {
                int k = i;
                var t = Tracks.All[i];
                var c = UIX.GlassPanel(Root, "T" + i, Anc.TL, 40 + i * 465, 186, 450, 560, true);
                var art = UIX.CoverArt(c.transform, t.CardSprite, 450, 560, 6f);
                if (art != null)
                {
                    UIX.Shade(art.transform.parent, 240f, 0.95f);
                    UIX.FrameOverlay(c.transform, 5f);
                }
                else UIX.Shade(c.transform, 200f, 0.6f, false, 8f, 22f);
                UI.Box(c.transform, "Accent", Anc.BL, 24, 132, 80, 4, UIX.Crimson, 3f);
                UI.L(c.transform, t.NameKey, Anc.BL, 22, 74, 400, 56, UI.FBlack, 30, UIX.Snow, TextAnchor.MiddleLeft, true);
                _grips.Add(UI.Label(c.transform, "Grip", Anc.BL, 22, 26, 400, 44, UI.FXB, 22, Pal.Green));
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
            _weather = UI.Label(Root, "Weather", Anc.BL, 600, 130, 740, 70, UI.FXB, 24, Pal.Grey);   // BASLA butonuyla (sag alt) cakismaz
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
            for (int i = 0; i < _cards.Count; i++) UIX.Highlight(_cards[i], i == _track ? 4f : 0f, UIX.Gold, true);
            for (int i = 0; i < 2; i++) UI.SetStyle(_distBtns[i], i == _dist ? UI.Btn.TabOn : UI.Btn.Tab);
            for (int i = 0; i < _grips.Count; i++)
            {
                var kind = Weather.For(_req.Mode, Tracks.All[i]);
                float grip = Weather.Grip(Tracks.All[i], kind);
                _grips[i].color = grip >= 0.95f ? Pal.Green : (grip >= 0.8f ? Pal.Gold2 : Pal.Orange);
                _grips[i].text = Loc.T("map.grip", Mathf.RoundToInt(grip * 100f)) + " · " + Loc.T(Weather.Key(kind));
            }
            var t = Tracks.All[_track];
            _weather.text = Loc.T("map.weather_line", Loc.T(t.NameKey), Mathf.RoundToInt(Weather.Grip(t, Weather.For(_req.Mode, t)) * 100f));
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
                var row = UIX.GlassRow(_list, "R" + i, Anc.TL, 0, i * 112, 1820, 100, done ? Pal.Green : (current ? UIX.Gold : Pal.Grey2), 0.82f);
                if (current) { row.SetGradient(Pal.A(UIX.Gold, 0.16f), Pal.A(UIX.Carbon, 0.85f)); row.Border = 2f; row.BorderColor = UIX.Gold; }
                else if (!locked) row.BorderColor = Pal.A(UIX.Crimson, 0.35f);
                var num = UI.Label(row.transform, "N", Anc.ML, 18, 0, 70, 80, UI.FBlack, 40, done ? Pal.Green : UIX.Snow, TextAnchor.MiddleCenter); num.text = (i + 1).ToString();
                // rakip portresi (Rivals/rakip_XX), yoksa kask
                Shape avBox;
                var face = UIX.Avatar(row.transform, "Av", Anc.ML, 96, 0, 84, UIX.RivalPortrait(i), Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), true, out avBox);
                if (current) avBox.BorderColor = UIX.Gold;
                if (face != null && locked) face.color = new Color(0.45f, 0.45f, 0.5f, 1f);
                var nm = UI.Label(row.transform, "Name", Anc.TL, 196, 10, 444, 44, UI.FBlack, 28, locked ? Pal.Grey2 : UIX.Snow); nm.text = r.Name;
                var ds = UI.Label(row.transform, "Dist", Anc.BL, 196, 10, 444, 36, UI.FBold, 20, Pal.Grey); ds.text = r.District + " · " + VehicleCatalog.Get(r.CarId).Name;
                UI.Img(row.transform, "Car", Anc.ML, 650, 0, 160, 90, UI.CarSprite(r.CarId));
                var pr = UI.Label(row.transform, "PR", Anc.ML, 830, 0, 160, 80, UI.FBlack, 26, UIX.Gold); pr.text = Loc.T("pr.value", Career.RivalPR(r));
                var rcls = VehicleCatalog.Get(r.CarId).Class;
                UIX.ClassBadge(row.transform, Anc.ML, 992, 0, 40, rcls);
                UI.Img(row.transform, "CashIco", Anc.ML, 1050, 0, 40, 40, UIX.Icon("nakit"));
                var rw = UI.Label(row.transform, "Rw", Anc.ML, 1098, 0, 380, 80, UI.FXB, 22, Pal.Green);
                if (locked && UIX.Has("Icons/set/kilit")) UI.Img(row.transform, "Lock", Anc.MR, 230, 0, 48, 48, "Icons/set/kilit");
                rw.text = Loc.Money(r.CashReward) + (r.GoldReward > 0 ? " · " + Loc.T("cur.gold.n", r.GoldReward) : "") + (r.ProCardReward >= 0 ? " · " + Loc.T("procard.short") : "");
                if (done) UI.L(row.transform, "career.beaten", Anc.MR, 30, 0, 300, 70, UI.FXB, 24, Pal.Green, TextAnchor.MiddleRight, true);
                else if (current)
                {
                    int idx = i;
                    UI.Button(row.transform, "career.challenge", Anc.MR, 20, 0, 300, 70, UI.Btn.Gold, () => UIRoot.I.Go("map", new MapRequest(RaceMode.Career) { CareerIndex = idx }), 26);
                }
                else UI.L(row.transform, "career.locked", Anc.MR, 30, 0, 300, 70, UI.FXB, 22, Pal.Grey2, TextAnchor.MiddleRight, true);
            }
            var fin = UIX.GlassRow(_list, "Final", Anc.TL, 0, Career.Count * 112 + 10, 1820, 120, UIX.Crimson, 0.85f);
            fin.SetGradient(Pal.A(UIX.Crimson, 0.18f), Pal.A(UIX.Carbon, 0.88f));
            fin.Border = 2f; fin.BorderColor = UIX.Crimson;
            UI.Img(fin.transform, "Cup", Anc.MR, 24, 0, 84, 84, UIX.Icon("kupa", "Icons/icon_kupa"));
            UI.Img(fin.transform, "Car", Anc.ML, 20, 0, 190, 110, UI.CarSprite(Career.EventCarId));
            UI.L(fin.transform, p.EventCarUnlocked ? "career.final_done" : "career.final", Anc.ML, 230, 0, 1460, 100, UI.FBlack, 28, p.EventCarUnlocked ? Pal.Green : Color.white, TextAnchor.MiddleLeft);
            _list.sizeDelta = new Vector2(0, Career.Count * 112 + 150);
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }
    }
}
