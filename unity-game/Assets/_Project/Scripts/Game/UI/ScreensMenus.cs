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
            UI.FullDim(Root, 0.42f);
            UIX.Title(Root, "collection.title", 40, 104, 700);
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
                    var price = UI.Label(card.transform, "Price", Anc.TR, 22, 262, 200, 28, UI.FBlack, 22, UIX.Snow, TextAnchor.MiddleRight); price.text = ScreenGarage.PriceText(c);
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
            UI.FullDim(Root, 0.42f);
            UIX.Title(Root, "inventory.title", 40, 104, 700);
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
            UI.L(_body, "inventory.procards", Anc.TL, 30, 20, 800, 44, UI.FXB, 26, UIX.Neon, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 8; i++)
            {
                var c = UIX.GlassRow(_body, "Pc" + i, Anc.TL, 30 + (i % 4) * 450, 76 + (i / 4) * 130, 430, 116, UIX.Neon, 0.7f);
                c.Border = 1.5f; c.BorderColor = new Color(1f, 1f, 1f, 0.12f);
                UI.L(c.transform, "part." + i, Anc.TL, 20, 12, 300, 40, UI.FXB, 22, UIX.Snow, TextAnchor.MiddleLeft, true);
                var n = UI.Label(c.transform, "N", Anc.BL, 20, 10, 300, 50, UI.FBlack, 40, p.ProCards[i] > 0 ? UIX.Snow : Pal.Grey2);
                n.text = "x" + p.ProCards[i];
                UI.Img(c.transform, "I", Anc.MR, 16, 0, 84, 84, UIX.First(UIX.PartIcon(i), "Icons/icon_disli"));
            }
            UI.L(_body, "inventory.crates", Anc.TL, 30, 352, 800, 44, UI.FXB, 26, UIX.Neon, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var c = UIX.GlassRow(_body, "Cr" + i, Anc.TL, 30 + i * 600, 408, 580, 170, UIX.Neon, 0.7f);
                c.Border = 1.5f; c.BorderColor = new Color(1f, 1f, 1f, 0.12f);
                UIX.Badge(c.transform, "I", Anc.ML, 16, 0, 130, 130, UIX.CratePath(i), UIX.Icon("sandik", "Icons/icon_sandik"));
                UI.L(c.transform, "crate." + i, Anc.TL, 160, 18, 400, 44, UI.FBlack, 28, UIX.Snow, TextAnchor.MiddleLeft, true);
                var n = UI.Label(c.transform, "N", Anc.TL, 160, 62, 200, 44, UI.FBlack, 34, UIX.Gold); n.text = "x" + p.Crates[i];
                var b = UI.Button(c.transform, "crate.open", Anc.BR, 18, 18, 230, 60, UI.Btn.Gold, () => Popups.OpenCrate(k, Refresh), 22, 12f);
                b.interactable = p.Crates[i] > 0;
            }
            UI.L(_body, "inventory.cars", Anc.TL, 30, 610, 800, 44, UI.FXB, 26, UIX.Neon, TextAnchor.MiddleLeft, true);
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
                UI.Hit(card.rectTransform, () => { p.Select(id); Prog.Notify(); UIRoot.I.Go("garage", id); });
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
            UI.FullDim(Root, 0.42f);
            UIX.Title(Root, "modes.title", 40, 104, 900);
            _cards = UI.Rect(Root, "Cards");
            UI.Place(_cards, Anc.TL, 40, 186, 1840, 850);
        }

        static readonly string[] Keys = { "mode.career", "mode.bet", "mode.fourp", "mode.quick", "mode.series", "mode.cup", "mode.daily" };
        static readonly string[] Icons = { "kariyer", "bahis", "yaris", "kronometre", "anahtar", "kupa", "gunluk_odul" };
        static readonly string[] Arts = { "Modes/mod_kariyer", "Modes/mod_bahis", "Modes/mod_4oyuncu", "Modes/mod_hizli", "Modes/mod_seri", "Modes/mod_turnuva", "Modes/mod_gunluk" };

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            GameFlow.RollSeries();
            GameFlow.RollCup();
            Refresh();
        }

        void Refresh()
        {
            UI.Clear(_cards);
            var p = SaveSystem.P;
            // solda buyuk kariyer karti, sagda 3 x 2 kucuk kart
            for (int i = 0; i < Keys.Length; i++)
            {
                int k = i;
                bool big = i == 0;
                float w = big ? 580f : 406f, h = big ? 850f : 415f;
                float x = big ? 0f : 600f + ((i - 1) % 3) * 417f, y = big ? 0f : ((i - 1) / 3) * 435f;
                var c = UIX.GlassPanel(_cards, "M" + i, Anc.TL, x, y, w, h, true);
                var art = UIX.CoverArt(c.transform, Arts[i], w, h, 6f);
                if (art != null)
                {
                    UIX.Shade(art.transform.parent, big ? 420f : 270f, 0.97f);
                    UIX.Shade(art.transform.parent, 120f, 0.55f, true);
                    UIX.FrameOverlay(c.transform, 5f);
                }
                else UIX.Shade(c.transform, 220f, 0.6f, false, 8f, 22f);
                if (big) UIX.Highlight(c, 2.5f, UIX.Neon, true);
                UI.Img(c.transform, "I", Anc.TL, 24, 22, big ? 92 : 66, big ? 92 : 66, UIX.Icon(Icons[i])).raycastTarget = false;
                UI.L(c.transform, Keys[i], Anc.BL, 28, big ? 232 : 124, w - 50f, big ? 70 : 50, UI.FBlack, big ? 56 : 32, UIX.Snow, TextAnchor.MiddleLeft, true);
                UI.Box(c.transform, "Accent", Anc.BL, 30, big ? 222 : 118, big ? 120 : 70, 4, UIX.Neon, 3f);
                var ds = UI.L(c.transform, Keys[i] + ".desc", Anc.BL, 28, big ? 166 : 74, w - 50f, 44, UI.FBold, big ? 24 : 18, UIX.Dim, TextAnchor.MiddleLeft);
                ds.horizontalOverflow = HorizontalWrapMode.Wrap;
                var info = UI.Label(c.transform, "Info", Anc.BL, 28, big ? 122 : 24, w - (big ? 50f : 60f), 44, UI.FXB, big ? 24 : 19, UIX.Neon);
                info.text = Info(i, p);
                if (big)
                {
                    float full = w - 60f, done = p.CareerIndex >= Career.Count ? 1f : (p.CareerIndex * Career.Steps + p.CareerStep) / (float)Career.TotalRaces;
                    UI.Box(c.transform, "Rail", Anc.BL, 30, 106, full, 8, new Color(1f, 1f, 1f, 0.14f), 3f);
                    UI.Box(c.transform, "Fill", Anc.BL, 30, 106, Mathf.Max(6f, full * done), 8, UIX.Neon, 3f);
                    UI.Button(c.transform, "garage.race", Anc.BL, 28, 24, full, 68, UI.Btn.Red, () => Pick(0), 32);
                }
                if (i == 6 && p.DailyTrialDay == SaveSystem.Today)
                {
                    var lk = UI.Box(c.transform, "Lock", Anc.C, 0, 0, w, h, new Color(0f, 0f, 0f, 0.55f), 0f, 18f); lk.raycastTarget = false;
                }
                UI.Hit(c.rectTransform, () => Pick(k));
            }
            // bahiste kaybedilen arac: haftada bir, yari fiyatina geri alinabilir
            var lost = Ledger.LostCar(p);
            if (lost != null)
            {
                var row = UIX.GlassRow(_cards, "Lost", Anc.TR, 0, -84, 860, 74, UIX.Neon, 0.92f);
                UI.Img(row.transform, "Car", Anc.ML, 16, 0, 110, 64, UI.CarSprite(lost.Id));
                UI.Label(row.transform, "N", Anc.TL, 138, 8, 330, 32, UI.FBlack, 22, UIX.Snow).text = VehicleCatalog.Get(lost.Id).Name;
                UI.Label(row.transform, "L", Anc.BL, 138, 8, 330, 26, UI.FBold, 17, UIX.Dim).text = BackNote(p);
                var b = UI.Button(row.transform, "", Anc.MR, 12, 0, 370, 54, UI.Btn.Red, () =>
                {
                    var r = Ledger.BuyBack(p, SaveSystem.Today);
                    if (r != TxResult.Ok) { UIRoot.I.TxError(r); return; }
                    AudioSynth.I.Play(Sfx.Cash);
                    Prog.Notify();
                    Refresh();
                }, 19);
                var lb = b.transform.Find("Label");
                var t = lb != null ? lb.GetComponent<Text>() : UI.Label(b.transform, "Label", Anc.C, 0, 0, 356, 50, UI.FBlack, 19, Color.white, TextAnchor.MiddleCenter);
                UI.SetKey(t, "buyback.button", Loc.Money(Ledger.BuyBackPrice(p)));
            }
        }

        static string BackNote(PlayerProfile p)
        {
            int wait = Ledger.BuyBackWait(p, SaveSystem.Today);
            return wait > 0 ? Loc.T("buyback.wait", wait) : Loc.T("buyback.left");
        }

        static string Info(int i, PlayerProfile p)
        {
            var car = VehicleCatalog.Get(p.SelectedCarId);
            switch (i)
            {
                case 0: return Loc.T("mode.career.progress", Mathf.Min(p.CareerIndex * Career.Steps + p.CareerStep + 1, Career.TotalRaces), Career.TotalRaces);
                case 1: return Loc.T("mode.bet.limit", Loc.Money(GameFlow.BetLimit(car.Class)));
                case 2: return Loc.T("mode.fourp.fee", Loc.Money(GameFlow.FourPFee(car.Class)));
                case 3: return Loc.T("mode.quick.info");
                case 4: return p.SeriesStep >= Career.SeriesRaces ? Loc.T("mode.series.done") : VehicleCatalog.Get(GameFlow.SeriesCar()).Name + "  " + p.SeriesStep + "/" + Career.SeriesRaces;
                case 5: return Loc.T(RuleKey(Career.CupRule(SaveSystem.Today))) + "  ·  " + p.CupWins + "/" + Career.CupGoals[Mathf.Min(p.CupClaimed, Career.CupGoals.Length - 1)];
                default: return Loc.T(p.DailyTrialDay == SaveSystem.Today ? "mode.daily.done" : "mode.daily.car", VehicleCatalog.Get(GameFlow.DailyTrialCar()).Name);
            }
        }

        public static string RuleKey(RaceRule r)
        {
            switch (r)
            {
                case RaceRule.NoNitro: return "rule.nonitro";
                case RaceRule.Rain: return "rule.rain";
                case RaceRule.Snow: return "rule.snow";
                case RaceRule.Long: return "rule.long";
                default: return "rule.none";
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
                case 4: if (p.SeriesStep >= Career.SeriesRaces) { UIRoot.I.Toast("mode.series.done"); return; } GameFlow.LaunchSeries(); break;
                case 5: GameFlow.LaunchCup(); break;
                default:
                    if (p.DailyTrialDay == SaveSystem.Today) { UIRoot.I.Toast("mode.daily.locked"); return; }      // odul alindi: yarin yeniden acilir
                    UIRoot.I.Go("map", new MapRequest(RaceMode.Daily) { TestCarId = GameFlow.DailyTrialCar() }); break;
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
        readonly List<Button> _tyreBtns = new List<Button>();
        Button _airBtn;
        int _tyre, _air, _hour;
        Button _hourBtn;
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
            UI.FullDim(Root, 0.42f);
            UIX.Title(Root, "map.title", 40, 104, 900);
            _modeT = UI.Label(Root, "Mode", Anc.TR, 40, 112, 900, 50, UI.FXB, 24, UIX.Neon, TextAnchor.MiddleRight);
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
                var b = UI.Button(Root, i == 0 ? "map.d400" : "map.d800", Anc.BL, 40 + i * 260, 130, 240, 70, UI.Btn.Tab, () => { _dist = k; Refresh(); }, 21);
                _distBtns.Add(b);
            }
            UI.L(Root, "map.tyre", Anc.BL, 600, 210, 300, 50, UI.FXB, 24, Pal.Grey, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _tyreBtns.Add(UI.Button(Root, "tyre." + i, Anc.BL, 600 + i * 240, 130, 226, 70, UI.Btn.Tab, () => { _tyre = k; Refresh(); }, 22));
            }
            _weather = UI.Label(Root, "Weather", Anc.BL, 600, 46, 700, 60, UI.FXB, 22, Pal.Grey);   // BASLA butonuyla (sag alt) cakismaz
            _airBtn = UI.Button(Root, "", Anc.BR, 40, 150, 254, 64, UI.Btn.Dark, () => { _air = (_air + 1) % Weather.Kinds; Refresh(); }, 20);
            _hourBtn = UI.Button(Root, "", Anc.BR, 306, 150, 254, 64, UI.Btn.Dark, () => { _hour = (_hour + 1) % 4; Refresh(); }, 20);
            if (_airBtn.transform.Find("Label") == null) UI.Label(_airBtn.transform, "Label", Anc.C, 0, 0, 500, 60, UI.FXB, 22, Color.white, TextAnchor.MiddleCenter);
            _carT = UI.Label(Root, "Car", Anc.BL, 40, 46, 540, 60, UI.FXB, 24, Color.white);
            UI.Button(Root, "map.start", Anc.BR, 40, 36, 520, 100, UI.Btn.Red, Go, 46);
        }

        public override void OnShow(object arg)
        {
            _req = arg as MapRequest ?? _req ?? new MapRequest(RaceMode.Quick);
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            _tyre = 0;
            _airBtn.gameObject.SetActive(_req.Mode == RaceMode.Test);
            _hourBtn.gameObject.SetActive(_req.Mode == RaceMode.Test);
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _cards.Count; i++) UIX.Highlight(_cards[i], i == _track ? 4f : 0f, UIX.Neon, true);
            for (int i = 0; i < 2; i++) UI.SetStyle(_distBtns[i], i == _dist ? UI.Btn.TabOn : UI.Btn.Tab);
            for (int i = 0; i < _grips.Count; i++)
            {
                var kind = Kind(Tracks.All[i]);
                float grip = Weather.Grip(Tracks.All[i], kind, (Tyre)_tyre);
                _grips[i].color = grip >= 0.95f ? Pal.Green : (grip >= 0.8f ? Pal.Gold2 : Pal.Orange);
                _grips[i].text = Loc.T(Weather.PartKey(Hour(Tracks.All[i]))) + " · " + Loc.T(Weather.Key(kind, Hour(Tracks.All[i])));
            }
            var t = Tracks.All[_track];
            _weather.text = Loc.T("map.weather_line", Loc.T(t.NameKey), Loc.T(Weather.PartKey(Hour(t))), Loc.T(Weather.GripKey(Weather.Grip(t, Kind(t), (Tyre)_tyre))));
            for (int i = 0; i < 3; i++) UI.SetStyle(_tyreBtns[i], i == _tyre ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.SetLabel(_airBtn, "map.air", Loc.T(Weather.Key((WeatherKind)_air, (DayPart)_hour)));
            UI.SetLabel(_hourBtn, "map.hour", Loc.T(Weather.PartKey((DayPart)_hour)));
            _modeT.text = Loc.Upper(Loc.T("mode." + ModeKey(_req.Mode)));
            var p = SaveSystem.P;
            string carId = string.IsNullOrEmpty(_req.TestCarId) ? p.SelectedCarId : _req.TestCarId;
            var c = VehicleCatalog.Get(carId);
            _carT.text = Loc.T("map.car", c.Name, string.IsNullOrEmpty(_req.TestCarId) ? Ledger.CarPR(p, carId) : c.StockPR);
        }

        DayPart Hour(TrackInfo t) { return _req.Mode == RaceMode.Test ? (DayPart)_hour : Weather.PartFor(_req.Mode, t, _req.CareerIndex, _req.CareerStep); }

        /// <summary>Gecerli hava: test surusunde oyuncu secer, digerlerinde bolgenin havasi.</summary>
        WeatherKind Kind(TrackInfo t) { return _req.Mode == RaceMode.Test ? (WeatherKind)_air : Weather.For(_req.Mode, t); }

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
                case RaceMode.Series: return "series";
                case RaceMode.Cup: return "cup";
                default: return "quick";
            }
        }

        void Go()
        {
            var t = Tracks.All[_track];
            _req.Tyre = (Tyre)_tyre;
            if (_req.Mode == RaceMode.Test) { _req.WeatherPick = _air; _req.PartPick = _hour; }
            GameFlow.Launch(_req, t.Id, _dist == 0 ? 400f : 800f);
        }
    }

    /// <summary>Kariyer: ustte 15 bolum seridi, altta secili bolumun patronu ve dort yarisi.</summary>
    public sealed class ScreenCareer : UIScreen
    {
        RectTransform _strip, _detail;
        int _sel;
        public override string BackTo { get { return "modes"; } }

        protected override void Build()
        {
            UI.FullDim(Root, 0.42f);
            UIX.Title(Root, "career.title", 40, 104, 1000);
            UI.L(Root, "career.sub", Anc.TR, 40, 116, 820, 40, UI.FBold, 20, UIX.Dim, TextAnchor.MiddleRight);
            ScrollRect sr;
            _strip = UI.HScroll(Root, "Strip", Anc.TL, 40, 178, 1840, 244, out sr);
            _detail = UI.Rect(Root, "Detail");
            UI.Place(_detail, Anc.TL, 40, 440, 1840, 610);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            _sel = Mathf.Clamp(SaveSystem.P.CareerIndex, 0, Career.Count - 1);
            Refresh();
            float w = Career.Count * 196f;
            _strip.anchoredPosition = new Vector2(-Mathf.Clamp(_sel * 196f - 820f, 0f, Mathf.Max(0f, w - 1840f)), _strip.anchoredPosition.y);   // siradaki bolum ortada
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            var p = SaveSystem.P;
            UI.Clear(_strip);
            for (int i = 0; i < Career.Count; i++)
            {
                int k = i;
                var r = Career.Rivals[i];
                bool done = i < p.CareerIndex, locked = i > p.CareerIndex, sel = i == _sel;
                var c = UI.Box(_strip, "B" + i, Anc.TL, i * 196, 6, 184, 230, Color.white, 0f, 18f);
                c.SetGradient(Pal.Hex(sel ? "33200F" : "1B1E27", 0.96f), Pal.A(UIX.Coal, 0.96f));
                c.Border = sel ? 4f : 2f;
                c.BorderColor = sel ? UIX.Neon : (done ? Pal.A(Pal.Green, 0.55f) : new Color(1f, 1f, 1f, 0.12f));
                Shape box;
                var face = UIX.Avatar(c.transform, "Av", Anc.TC, 0, 14, 134, UIX.RivalPortrait(i), Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), true, out box);
                if (face != null && locked) face.color = new Color(0.34f, 0.34f, 0.38f, 1f);
                UI.Label(c.transform, "No", Anc.TL, 10, 8, 50, 34, UI.FBlack, 26, sel ? UIX.Neon : UIX.Snow).text = (i + 1).ToString();
                var nm = UI.Label(c.transform, "N", Anc.BC, 0, 30, 172, 44, UI.FBlack, 17, locked ? Pal.Grey2 : UIX.Snow, TextAnchor.MiddleCenter);
                nm.horizontalOverflow = HorizontalWrapMode.Wrap;
                nm.text = r.Name;
                // dort yarisin ilerlemesi
                int won = done ? Career.Steps : (locked ? 0 : p.CareerStep);
                for (int st = 0; st < Career.Steps; st++)
                    UI.Box(c.transform, "P" + st, Anc.BL, 28 + st * 33, 14, 28, 7, st < won ? (done ? Pal.Green : UIX.Neon) : new Color(1f, 1f, 1f, 0.16f), 3f);
                UI.Hit(c.rectTransform, () => { if (_sel == k) return; _sel = k; Refresh(); });
            }
            _strip.sizeDelta = new Vector2(Career.Count * 196f, 0f);
            Detail(p);
        }

        void Detail(PlayerProfile p)
        {
            UI.Clear(_detail);
            var b = Career.Rivals[_sel];
            bool chapterDone = _sel < p.CareerIndex, chapterLocked = _sel > p.CareerIndex;
            // sol: patron
            var left = UIX.GlassPanel(_detail, "Boss", Anc.TL, 0, 0, 470, 610, false);
            Shape box;
            UIX.Avatar(left.transform, "Av", Anc.TC, 0, 26, 300, UIX.RivalPortrait(_sel), Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), true, out box);
            box.BorderColor = UIX.Neon;
            UI.Label(left.transform, "Ch", Anc.TC, 0, 338, 420, 30, UI.FBold, 19, UIX.Neon, TextAnchor.MiddleCenter).text = Loc.T("career.chapter", _sel + 1, Loc.Upper(b.District));
            UI.Label(left.transform, "Nm", Anc.TC, 0, 368, 440, 52, UI.FBlack, 34, UIX.Snow, TextAnchor.MiddleCenter).text = b.Name;
            UI.Img(left.transform, "Car", Anc.BL, 24, 26, 220, 130, UI.CarSprite(b.CarId));
            UI.Label(left.transform, "Cn", Anc.BR, 24, 112, 200, 34, UI.FXB, 20, UIX.Snow, TextAnchor.MiddleRight).text = VehicleCatalog.Get(b.CarId).Name.Replace("LR ", "");
            UI.Label(left.transform, "Pr", Anc.BR, 24, 78, 200, 34, UI.FBlack, 24, UIX.Neon, TextAnchor.MiddleRight).text = Loc.T("pr.value", Career.RivalPR(b));
            if (b.GoldReward > 0) UI.Label(left.transform, "Gd", Anc.BR, 24, 40, 200, 34, UI.FXB, 20, UIX.Gold, TextAnchor.MiddleRight).text = "+" + Loc.T("cur.gold.n", b.GoldReward);

            // sag: dort yaris, aralarinda yol cizgisi
            const float CW = 326f, Gap = 16f, X0 = 490f;
            UI.Box(_detail, "Road", Anc.TL, X0 + 20, 296, 1310, 6, new Color(1f, 1f, 1f, 0.10f));
            for (int st = 0; st < Career.Steps; st++)
            {
                int step = st;
                var r = Career.Race(_sel, st);
                bool done = chapterDone || (!chapterLocked && st < p.CareerStep), now = !chapterDone && !chapterLocked && st == p.CareerStep;
                var c = UIX.GlassPanel(_detail, "S" + st, Anc.TL, X0 + st * (CW + Gap), 0, CW, 610, now);
                if (now) UIX.Highlight(c, 3f, UIX.Neon, true);
                UI.Label(c.transform, "T", Anc.TL, 22, 20, 280, 34, UI.FBlack, 24, r.Boss ? UIX.Neon : (now ? UIX.Snow : UIX.Dim)).text = r.Boss ? Loc.Upper(Loc.T("career.boss")) : Loc.Upper(Loc.T("career.race", st + 1));
                var car = UI.Img(c.transform, "Car", Anc.TC, 0, 62, 286, 168, UI.CarSprite(r.CarId));
                if (chapterLocked) car.color = new Color(0.4f, 0.4f, 0.45f, 1f);
                UI.Label(c.transform, "N", Anc.TL, 22, 244, 286, 36, UI.FBlack, 24, UIX.Snow).text = r.Name;
                UI.Label(c.transform, "C", Anc.TL, 22, 280, 286, 30, UI.FBold, 18, UIX.Dim).text = VehicleCatalog.Get(r.CarId).Name.Replace("LR ", "") + "  ·  " + Loc.T("pr.value", r.PR);
                Line(c.transform, 324, "bayrak", Loc.T(Tracks.Get(GameFlow.CareerTrack(_sel, st)).NameKey));
                Line(c.transform, 368, r.Rule == RaceRule.NoNitro ? "nitro" : (r.Rule == RaceRule.Long ? "yaris" : (r.Rule == RaceRule.None ? "kronometre" : "uyari")), Loc.T(ScreenModes.RuleKey(r.Rule)));
                Line(c.transform, 412, "nakit", Loc.T("cur.cash.n", Loc.Money(done ? r.Cash / 5 : r.Cash)));
                if (now) UI.Button(c.transform, r.Boss ? "career.challenge" : "garage.race", Anc.BC, 0, 26, CW - 44, 78, UI.Btn.Red, () => GameFlow.LaunchCareer(), 30);
                else if (done) UI.Button(c.transform, "career.again", Anc.BC, 0, 26, CW - 44, 64, UI.Btn.Dark, () => GameFlow.LaunchCareer(_sel, step), 22);
                else
                {
                    UI.Img(c.transform, "Lock", Anc.BC, 0, 40, 54, 54, UIX.Icon("kilit"));
                }
                if (done) UI.Img(c.transform, "Ok", Anc.TR, 18, 18, 38, 38, UIX.Icon("onay"));
            }
            if (_sel == Career.Count - 1)
                UI.L(_detail, p.EventCarUnlocked ? "career.final_done" : "career.final", Anc.TR, 0, -40, 900, 36, UI.FBlack, 22, UIX.Gold, TextAnchor.MiddleRight);
        }

        static void Line(Transform p, float y, string icon, string text)
        {
            UI.Img(p, "Li" + y, Anc.TL, 22, y, 32, 32, UIX.Icon(icon)).raycastTarget = false;
            UI.Label(p, "Lt" + y, Anc.TL, 64, y - 2, 250, 36, UI.FXB, 19, UIX.Snow).text = text;
        }
    }
}
