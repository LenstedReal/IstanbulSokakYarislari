// LR / Istanbul Sokak Yarislari - KOLEKSIYON, ENVANTER, MOD SECIMI, BOLGE SECIMI, KARIYER (etkinlikler).
// Kartlar koyu cam (UIX.GlassPanel); mod kartlari Modes/mod_*.png, kariyer satirlari Rivals/rakip_XX.png kullanir (yoksa eski gorunum).
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    /// <summary>Menu ekranlarinin ortak yerlesim ve zemin parcalari.</summary>
    static class MenuFx
    {
        public static readonly Color Soft = Pal.Hex("D5D9E1");     // gorsel ustundeki aciklama yazisi
        public static readonly Color Off = Pal.Hex("8E95A3");      // kilitli oge yazisi

        /// <summary>1080 boyunda icerik alani: 4:3 ekranda altta buyuk bosluk kalmaz, 16:9 ve geniste yer degismez.</summary>
        public static RectTransform Block(RectTransform col)
        {
            var rt = UI.Rect(col, "Block");
            var a = new Vector2(0.5f, 0.7f);
            rt.anchorMin = a; rt.anchorMax = a; rt.pivot = a;
            rt.sizeDelta = new Vector2(1920f, 1080f); rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        /// <summary>Cam panelin arkasina koyu zemin: arkadaki sahne yaziya karismaz.</summary>
        public static void Back(Shape panel, float alpha)
        {
            Vector2 sz = panel.rectTransform.sizeDelta;
            var b = UI.Box(panel.transform, "Back", Anc.C, 0, 0, sz.x - 8f, sz.y - 8f, Pal.A(UIX.Coal, alpha), 0f, 18f);
            b.ChamferAll = true;
            b.transform.SetAsFirstSibling();
        }

        /// <summary>Kart gorselinin altinda yazi zemini: altta duz koyu alan, ustunde yumusak gecis.</summary>
        public static void TextShade(Transform p, float solid, float fade, float alpha)
        {
            var b = UIX.Shade(p, solid, alpha);
            b.SetFill(new Color(0.03f, 0.03f, 0.045f, alpha));
            var g = UIX.Shade(p, fade, alpha);
            g.rectTransform.anchoredPosition = new Vector2(0f, solid);
        }

        /// <summary>Koyu kutu icinde simge: parlak gorselin ustunde de okunur.</summary>
        public static void Chip(Transform p, Anc a, float x, float y, float size, string icon)
        {
            var b = UI.Box(p, "Chip", a, x, y, size, size, Pal.A(UIX.Coal, 0.78f), 0f, size * 0.18f);
            b.Border = 1.5f; b.BorderColor = new Color(1f, 1f, 1f, 0.16f);
            UI.Img(b.transform, "I", Anc.C, 0, 0, size * 0.70f, size * 0.70f, icon);
        }
    }

    public sealed class ScreenCollection : UIScreen
    {
        int _filter;
        RectTransform _grid;
        readonly List<Button> _tabs = new List<Button>();
        Text _summary;
        Shape _sumFill;

        protected override void Build()
        {
            UI.FullDim(Root, 0.58f);
            var col = UIX.Center(Root);
            UIX.Title(col, "collection.title", 40, 104, 700);
            var sumBg = UI.Box(col, "SumBg", Anc.TR, 40, 172, 440, 10, new Color(1f, 1f, 1f, 0.16f), 4f);
            _sumFill = UI.Box(sumBg.transform, "Fill", Anc.ML, 0, 0, 0, 10, UIX.Neon, 4f);
            _summary = UI.Label(col, "Sum", Anc.TR, 40, 116, 700, 50, UI.FXB, 24, UIX.Snow, TextAnchor.MiddleRight);
            string[] f = { "filter.all", "B", "A", "S" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var b = UI.Button(col, i == 0 ? f[0] : "", Anc.TL, 40 + i * 140, 172, 130, 56, UI.Btn.Tab, () => { _filter = k; _grid.anchoredPosition = Vector2.zero; Refresh(); }, 20, 12f);
                if (i > 0) { var t = UI.Label(b.transform, "Label", Anc.C, 0, 0, 120, 50, UI.FBlack, 28, Color.white, TextAnchor.MiddleCenter); t.text = f[i]; UIX.ClassOnButton(b, f[i], 44); }
                _tabs.Add(b);
            }
            ScrollRect sr;
            _grid = UI.VScroll(col, "Grid", Anc.TL, 40, 244, 1840, 800, out sr);
            UI.Stretch((RectTransform)sr.transform, 40, 244, 40, 0);   // liste ekranin altina kadar uzar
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
                var card = UIX.GlassPanel(_grid, "C_" + c.Id, Anc.TL, col * 464, row * 400, 448, 384, true);
                if (own != null) UIX.Highlight(card, 2f, Pal.Green);
                MenuFx.Back(card, 0.55f);   // vurgudan sonra: cocuk sirasi bozulmasin
                UI.Box(card.transform, "Stripe", Anc.TC, 0, 8, 330, 4, Pal.ClassColor(c.Class), 3f);
                UI.Img(card.transform, "Img", Anc.TC, 0, 16, 356, 200, UI.CarSprite(c.Id));   // kart duzeni: resim 16..216, ad 222..258, PR/fiyat 262..290, dugmeler 312..364
                var nm = UI.Label(card.transform, "N", Anc.TL, 22, 222, 330, 36, UI.FBlack, 26, UIX.Snow); nm.text = c.Name;
                UIX.ClassBadge(card.transform, Anc.TR, 22, 222, 36, c.Class);
                var pr = UI.Label(card.transform, "PR", Anc.TL, 22, 262, 196, 28, UI.FBold, 18, Pal.Grey);
                pr.text = Loc.T("collection.pr_range", c.StockPR, c.MaxPR);
                if (own != null)
                {
                    var t = UI.L(card.transform, "garage.owned", Anc.BL, 64, 22, 156, 48, UI.FXB, 22, Pal.Green, TextAnchor.MiddleLeft, true);
                    UI.Img(card.transform, "Ok", Anc.BL, 24, 30, 32, 32, UIX.Icon("onay"));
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
            _grid.sizeDelta = new Vector2(0, ((n + 3) / 4) * 400 + 24);
            _sumFill.rectTransform.sizeDelta = new Vector2(440f * p.Cars.Count / Mathf.Max(1, VehicleCatalog.All.Length), 10f);
            _summary.text = Loc.T("garage.count", p.Cars.Count, VehicleCatalog.All.Length, Mathf.RoundToInt(p.Cars.Count * 100f / VehicleCatalog.All.Length));
        }
    }

    public sealed class ScreenInventory : UIScreen
    {
        RectTransform _body;
        protected override void Build()
        {
            UI.FullDim(Root, 0.58f);
            var col = UIX.Center(Root);
            UIX.Title(col, "inventory.title", 40, 104, 700);
            var pn = UIX.GlassPanel(MenuFx.Block(col), "Body", Anc.TL, 40, 176, 1840, 860);
            MenuFx.Back(pn, 0.6f);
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
                var n = UI.Label(c.transform, "N", Anc.BL, 20, 10, 300, 50, UI.FBlack, 40, p.ProCards[i] > 0 ? UIX.Snow : MenuFx.Off);
                n.text = "x" + p.ProCards[i];
                var pi = UI.Img(c.transform, "I", Anc.MR, 20, 0, 76, 76, UIX.First(UIX.PartIcon(i), "Icons/icon_disli"));
                if (p.ProCards[i] <= 0 && pi.sprite != null) pi.color = new Color(1f, 1f, 1f, 0.35f);
            }
            UI.L(_body, "inventory.crates", Anc.TL, 30, 352, 800, 44, UI.FXB, 26, UIX.Neon, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var c = UIX.GlassRow(_body, "Cr" + i, Anc.TL, 30 + i * 600, 408, 580, 170, UIX.Neon, 0.7f);
                c.Border = 1.5f; c.BorderColor = new Color(1f, 1f, 1f, 0.12f);
                var ci = UIX.Badge(c.transform, "I", Anc.ML, 16, 0, 130, 130, UIX.CratePath(i), UIX.Icon("sandik", "Icons/icon_sandik"));
                if (p.Crates[i] <= 0 && ci.sprite != null) ci.color = new Color(1f, 1f, 1f, 0.45f);
                UI.L(c.transform, "crate." + i, Anc.TL, 160, 18, 400, 44, UI.FBlack, 28, UIX.Snow, TextAnchor.MiddleLeft, true);
                var n = UI.Label(c.transform, "N", Anc.TL, 160, 62, 200, 44, UI.FBlack, 34, p.Crates[i] > 0 ? UIX.Gold : MenuFx.Off); n.text = "x" + p.Crates[i];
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
                var nm = UI.Label(card.transform, "N", Anc.BL, 14, 6, 172, 36, UI.FXB, 18, Color.white); nm.text = info.Name;
                var pr = UI.Label(card.transform, "PR", Anc.BR, 12, 6, 72, 36, UI.FBlack, 20, UIX.Gold, TextAnchor.MiddleRight); pr.text = Ledger.CarPR(p, oc.Id).ToString();
                UIX.ClassBadge(card.transform, Anc.TR, 8, 8, 30, info.Class);
                string id = oc.Id;
                UI.Hit(card.rectTransform, () => { p.Select(id); Prog.Notify(); UIRoot.I.Go("garage", id); });
                idx++;
            }
            strip.sizeDelta = new Vector2(Mathf.Max(1780f, idx * 290f - 14f), 0);
        }
    }

    public sealed class ScreenModes : UIScreen
    {
        RectTransform _cards;
        protected override void Build()
        {
            UI.FullDim(Root, 0.58f);
            var col = UIX.Center(Root);
            UIX.Title(col, "modes.title", 40, 104, 900);
            _cards = UI.Rect(MenuFx.Block(col), "Cards");
            UI.Place(_cards, Anc.TL, 40, 186, 1840, 850);
        }

        static readonly string[] Keys = { "mode.career", "mode.bet", "mode.fourp", "mode.quick", "mode.series", "mode.cup", "mode.daily" };
        static readonly int[] Shown = { 0, 1, 2, 6, 5 };      // hizli yaris ve arac serisi menuden kaldirildi (kodu duruyor)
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
            // solda buyuk kariyer karti, sagda 2 x 2: 1v1 bahis, 4'lu yaris, gunluk, turnuva
            for (int n = 0; n < Shown.Length; n++)
            {
                int i = Shown[n], k = i;
                bool big = i == 0;
                const float gap = 16f;
                float w = big ? 580f : 614f, h = big ? 850f : 417f;
                float x = big ? 0f : 580f + gap + (n - 1) % 2 * (614f + gap), y = big || n < 3 ? 0f : 417f + gap;
                bool closed = i == 5 || (i == 6 && p.DailyTrialDay == SaveSystem.Today);      // turnuva sunucuyla acilir; gunluk, odulu alininca yarina kadar kilitli
                var c = UIX.GlassPanel(_cards, "M" + i, Anc.TL, x, y, w, h, true);
                var art = UIX.CoverArt(c.transform, Arts[i], w, h, 6f);
                if (art != null)
                {
                    MenuFx.TextShade(art.transform.parent, big ? 300f : 166f, big ? 190f : 120f, 0.90f);
                    UIX.Shade(art.transform.parent, 120f, 0.55f, true);
                    UIX.FrameOverlay(c.transform, 5f);
                }
                else UIX.Shade(c.transform, 220f, 0.6f, false, 8f, 22f);
                // kapali gunluk yaris: gorsel kararir, yazilar okunur kalir
                if (closed) UI.Box(art != null ? art.transform.parent : c.transform, "Lock", Anc.C, 0, 0, w, h, new Color(0f, 0f, 0f, 0.55f), 0f, 18f);
                if (big) UIX.Highlight(c, 2.5f, UIX.Neon, true);
                MenuFx.Chip(c.transform, Anc.TL, 24, 24, big ? 92f : 66f, UIX.Icon(Icons[i]));
                if (closed) MenuFx.Chip(c.transform, Anc.TR, 24, 24, 66f, UIX.Icon("kilit"));
                UI.L(c.transform, Keys[i], Anc.BL, 28, big ? 232 : 124, w - 50f, big ? 70 : 50, UI.FBlack, big ? 56 : 38, closed ? MenuFx.Soft : UIX.Snow, TextAnchor.MiddleLeft, true);
                UI.Box(c.transform, "Accent", Anc.BL, 30, big ? 222 : 118, big ? 120 : 70, 4, UIX.Neon, 3f);
                var ds = UI.L(c.transform, Keys[i] + ".desc", Anc.BL, 28, big ? 166 : 74, w - 56f, 44, UI.FBold, big ? 24 : 22, MenuFx.Soft, TextAnchor.MiddleLeft);
                ds.horizontalOverflow = HorizontalWrapMode.Wrap;
                var info = UI.Label(c.transform, "Info", Anc.BL, 28, big ? 122 : 24, w - 56f, 44, UI.FXB, big ? 24 : 23, closed ? MenuFx.Off : UIX.Neon);
                info.text = Info(i, p);
                if (big)
                {
                    float full = w - 60f, done = p.CareerIndex >= Career.Count ? 1f : (p.CareerIndex * Career.Steps + p.CareerStep) / (float)Career.TotalRaces;
                    UI.Box(c.transform, "Rail", Anc.BL, 30, 106, full, 8, new Color(1f, 1f, 1f, 0.14f), 3f);
                    UI.Box(c.transform, "Fill", Anc.BL, 30, 106, Mathf.Max(6f, full * done), 8, UIX.Neon, 3f);
                    UI.Button(c.transform, "garage.race", Anc.BC, 0, 24, full, 68, UI.Btn.Red, () => Pick(0), 32);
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
                case 5: return Loc.T("mode.cup.wait");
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

        /// <summary>Dort kisilik yaris: uc masadan biri secilir; giris ve odeme yarisa girmeden gorunur.</summary>
        static readonly string[] Tables = { "fourp.table0", "fourp.table1", "fourp.table2" };

        void PickTable()
        {
            var p = SaveSystem.P;
            var cls = VehicleCatalog.Get(p.SelectedCarId).Class;
            GameObject h;
            var box = UIRoot.I.Popup(1320, 640, "fourp.title", out h);
            for (int i = 0; i < 3; i++)
            {
                int t = i;
                long fee = GameFlow.FourPFee(cls, t);
                bool can = p.Cash >= fee;
                var c = UIX.GlassRow(box, "T" + i, Anc.TL, 44 + i * 416, 112, 400, 424, i == 2 ? UIX.Gold : UIX.Neon, 0.9f);
                UI.L(c.transform, Tables[i], Anc.TC, 0, 24, 360, 44, UI.FBlack, 30, i == 2 ? UIX.Gold : UIX.Snow, TextAnchor.MiddleCenter, true);
                Row(c.transform, 96, "fourp.fee", fee, UIX.Snow);
                Row(c.transform, 158, "fourp.first", Rewards.BetPayout(BetMode.FourWinnerShare, fee, 1), UIX.Gold);
                Row(c.transform, 220, "fourp.second", Rewards.BetPayout(BetMode.FourWinnerShare, fee, 2), UIX.Dim);
                UI.Button(c.transform, can ? "fourp.join" : "fourp.short", Anc.BC, 0, 28, 344, 84, can ? UI.Btn.Gold : UI.Btn.Dark, () =>
                {
                    if (SaveSystem.P.Cash < fee) { UIRoot.I.TxError(TxResult.NotEnoughCash); return; }
                    UIRoot.I.ClosePopup(h);
                    UIRoot.I.Go("map", new MapRequest(RaceMode.FourP) { Table = t });
                }, 28);
            }
            UI.L(box, "bet.note", Anc.BC, 0, 34, 1200, 36, UI.FBold, 18, UIX.Dim, TextAnchor.MiddleCenter);
        }

        static void Row(Transform t, float y, string key, long v, Color c)
        {
            UI.L(t, key, Anc.TL, 28, y, 170, 40, UI.FBold, 20, UIX.Dim);
            UI.Label(t, "V" + y, Anc.TR, 24, y, 210, 40, UI.FBlack, 24, c, TextAnchor.MiddleRight).text = Loc.Money(v);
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
                        PickTable();
                        break;
                    }
                case 3: UIRoot.I.Go("map", new MapRequest(RaceMode.Quick)); break;
                case 4: if (p.SeriesStep >= Career.SeriesRaces) { UIRoot.I.Toast("mode.series.done"); return; } GameFlow.LaunchSeries(); break;
                case 5: UIRoot.I.Toast("mode.cup.soon"); break;      // sunucu baglaninca: GameFlow.LaunchCup()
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
        Button _hourBtn, _start;
        readonly List<GameObject> _ticks = new List<GameObject>();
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
            UI.FullDim(Root, 0.58f);
            var col = UIX.Center(Root);
            UIX.Title(col, "map.title", 40, 104, 900);
            Swipe.On(Root, d => { _track = (_track + d + Tracks.All.Length) % Tracks.All.Length; AudioSynth.I.Play(Sfx.Click, 0.5f); Refresh(); });
            _modeT = UI.Label(col, "Mode", Anc.TR, 40, 112, 900, 50, UI.FXB, 24, UIX.Neon, TextAnchor.MiddleRight);
            var blk = MenuFx.Block(col);
            for (int i = 0; i < Tracks.All.Length; i++)
            {
                int k = i;
                var t = Tracks.All[i];
                var c = UIX.GlassPanel(blk, "T" + i, Anc.TL, 40 + i * 464, 186, 448, 560, true);
                var art = UIX.CoverArt(c.transform, t.CardSprite, 448, 560, 6f);
                if (art != null)
                {
                    MenuFx.TextShade(art.transform.parent, 142f, 130f, 0.88f);
                    UIX.FrameOverlay(c.transform, 5f);
                }
                else UIX.Shade(c.transform, 200f, 0.6f, false, 8f, 22f);
                UI.Box(c.transform, "Accent", Anc.BL, 24, 132, 80, 4, UIX.Crimson, 3f);
                UI.L(c.transform, t.NameKey, Anc.BL, 22, 74, 400, 56, UI.FBlack, 30, UIX.Snow, TextAnchor.MiddleLeft, true);
                _grips.Add(UI.Label(c.transform, "Grip", Anc.BL, 22, 26, 400, 44, UI.FXB, 22, Pal.Green));
                UI.Hit(c.rectTransform, () => { _track = k; Refresh(); });
                _cards.Add(c);
                // secili pist: sag ustte onay kutusu
                var tk = UI.Rect(c.transform, "Tick"); UI.Place(tk, Anc.TR, 22, 22, 60, 60);
                MenuFx.Chip(tk, Anc.C, 0, 0, 60f, UIX.Icon("onay"));
                _ticks.Add(tk.gameObject);
            }
            // secimler ve BASLA tek koyu panelde
            MenuFx.Back(UIX.GlassPanel(blk, "Controls", Anc.BL, 40, 20, 1840, 298), 0.6f);
            UI.Box(blk, "Div1", Anc.BL, 563, 52, 2, 234, new Color(1f, 1f, 1f, 0.12f));
            UI.Box(blk, "Div2", Anc.BL, 1327, 52, 2, 234, new Color(1f, 1f, 1f, 0.12f));
            UI.L(blk, "map.distance", Anc.BL, 70, 236, 400, 50, UI.FXB, 24, UIX.Dim, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                var b = UI.Button(blk, i == 0 ? "map.d400" : "map.d800", Anc.BL, 72 + i * 238, 152, 222, 70, UI.Btn.Tab, () => { _dist = k; Refresh(); }, 21);
                _distBtns.Add(b);
            }
            UI.L(blk, "map.tyre", Anc.BL, 592, 236, 300, 50, UI.FXB, 24, UIX.Dim, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _tyreBtns.Add(UI.Button(blk, "tyre." + i, Anc.BL, 594 + i * 238, 152, 222, 70, UI.Btn.Tab, () => { _tyre = k; Refresh(); }, 22));
            }
            _weather = UI.Label(blk, "Weather", Anc.BL, 592, 58, 710, 60, UI.FXB, 22, MenuFx.Soft);   // BASLA butonuyla (sag alt) cakismaz
            _airBtn = UI.Button(blk, "", Anc.BR, 72, 194, 240, 64, UI.Btn.Dark, () => { _air = (_air + 1) % Weather.Kinds; Refresh(); }, 20);
            _hourBtn = UI.Button(blk, "", Anc.BR, 328, 194, 240, 64, UI.Btn.Dark, () => { _hour = (_hour + 1) % 4; Refresh(); }, 20);
            if (_airBtn.transform.Find("Label") == null) UI.Label(_airBtn.transform, "Label", Anc.C, 0, 0, 200, 56, UI.FXB, 20, Color.white, TextAnchor.MiddleCenter);
            if (_hourBtn.transform.Find("Label") == null) UI.Label(_hourBtn.transform, "Label", Anc.C, 0, 0, 200, 56, UI.FXB, 20, Color.white, TextAnchor.MiddleCenter);
            _carT = UI.Label(blk, "Car", Anc.BL, 70, 58, 470, 60, UI.FXB, 24, UIX.Snow);
            _start = UI.Button(blk, "map.start", Anc.BR, 72, 66, 496, 100, UI.Btn.Red, Go, 46);
        }

        public override void OnShow(object arg)
        {
            _req = arg as MapRequest ?? _req ?? new MapRequest(RaceMode.Quick);
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            _tyre = 0;
            _airBtn.gameObject.SetActive(_req.Mode == RaceMode.Test);
            _hourBtn.gameObject.SetActive(_req.Mode == RaceMode.Test);
            ((RectTransform)_start.transform).anchoredPosition = new Vector2(-72f, _req.Mode == RaceMode.Test ? 66f : 119f);   // hava/saat yoksa ortada
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _cards.Count; i++) { UIX.Highlight(_cards[i], i == _track ? 4f : 0f, UIX.Neon, true); _ticks[i].SetActive(i == _track); }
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
    /// <summary>Cevrimdisi kariyer: ustte semt semt yol haritasi, altta secili bolumun patronu ve dort yarisi.</summary>
    public sealed class ScreenCareer : UIScreen
    {
        const float Node = 227f;      // seritte tam 8 bolum gorunur: kenarda yarim bolum kalmaz
        const int Seen = 8;
        RectTransform _strip, _detail;
        Text _total;
        Shape _totalFill;
        int _sel;
        public override string BackTo { get { return "modes"; } }

        protected override void Build()
        {
            UI.FullDim(Root, 0.58f);
            var col = UIX.Center(Root);
            UIX.Title(col, "career.title", 40, 104, 900);
            UI.L(col, "career.sub", Anc.TL, 70, 156, 900, 34, UI.FBold, 19, UIX.Dim);
            _total = UI.Label(col, "Total", Anc.TR, 40, 108, 700, 40, UI.FBlack, 26, UIX.Snow, TextAnchor.MiddleRight);
            UI.Box(col, "TotalBg", Anc.TR, 40, 156, 640, 12, new Color(1f, 1f, 1f, 0.14f), 4f).raycastTarget = false;
            _totalFill = UI.Box(col, "TotalFill", Anc.TR, 40, 156, 640, 12, UIX.Neon, 4f);
            _totalFill.raycastTarget = false;
            ScrollRect sr;
            var blk = MenuFx.Block(col);
            // duvar yazisi bolumlerin arkasindan gorunmesin
            var sb = UI.Box(blk, "StripBg", Anc.TL, 40, 192, 1840, 244, Pal.A(UIX.Coal, 0.90f), 0f, 19f);
            sb.ChamferAll = true; sb.Border = 1.5f; sb.BorderColor = new Color(1f, 1f, 1f, 0.14f);
            _strip = UI.HScroll(blk, "Strip", Anc.TL, 52, 196, Seen * Node, 236, out sr);
            _detail = UI.Rect(blk, "Detail");
            UI.Place(_detail, Anc.TL, 40, 446, 1840, 604);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            _sel = Mathf.Clamp(SaveSystem.P.CareerIndex, 0, Career.Count - 1);
            Refresh(true);
            _strip.anchoredPosition = new Vector2(-Mathf.Clamp(_sel - 3, 0, Mathf.Max(0, Career.Count - Seen)) * Node, _strip.anchoredPosition.y);   // siradaki bolum ortada
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh(bool anim = false)
        {
            var p = SaveSystem.P;
            int won = Mathf.Min(Career.TotalRaces, p.CareerIndex * Career.Steps + (p.CareerIndex < Career.Count ? p.CareerStep : 0));
            _total.text = Loc.T("career.total", won, Career.TotalRaces);
            float q = won / (float)Career.TotalRaces;
            _totalFill.gameObject.SetActive(won > 0);
            _totalFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(12f, 640f * q), 12f);
            _totalFill.rectTransform.anchoredPosition = new Vector2(-40f - 640f + Mathf.Max(12f, 640f * q), -156f);
            UI.Clear(_strip);
            // yol: gecilen kisim turuncu, kalan kisim soluk
            UI.Box(_strip, "Road", Anc.TL, Node * 0.5f, 92, (Career.Count - 1) * Node, 10, new Color(1f, 1f, 1f, 0.13f)).raycastTarget = false;
            float gone = Mathf.Min(Career.Count - 1, p.CareerIndex + p.CareerStep / (float)Career.Steps) * Node;
            if (gone > 1f) UI.Box(_strip, "Gone", Anc.TL, Node * 0.5f, 92, gone, 10, UIX.Neon).raycastTarget = false;
            for (int i = 0; i < Career.Count; i++)
            {
                int k = i;
                var r = Career.Rivals[i];
                bool done = i < p.CareerIndex, locked = i > p.CareerIndex, sel = i == _sel;
                var c = UI.Box(_strip, "B" + i, Anc.TL, i * Node + 6f, 2, Node - 12f, 232, sel ? new Color(1f, 0.416f, 0.102f, 0.13f) : new Color(0f, 0f, 0f, 0f), 0f, 18f);
                if (sel) { c.ChamferAll = true; c.Border = 3f; c.BorderColor = UIX.Neon; }
                float size = sel ? 138f : 116f;
                Shape box;
                var face = UIX.Avatar(c.transform, "Av", Anc.TC, 0, 97f - size * 0.5f, size, UIX.RivalPortrait(i), Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), true, out box);
                box.Border = 4f; box.BorderColor = done ? Pal.Green : (locked ? new Color(0.35f, 0.36f, 0.40f, 1f) : UIX.Neon);
                if (face != null && locked) face.color = new Color(0.40f, 0.40f, 0.45f, 1f);
                if (done) UI.Img(c.transform, "Ok", Anc.TC, 52, 20, 36, 36, UIX.Icon("onay")).raycastTarget = false;
                else if (locked) UI.Img(c.transform, "Lock", Anc.TC, 52, 20, 32, 32, UIX.Icon("kilit")).raycastTarget = false;
                UI.Label(c.transform, "D", Anc.BC, 0, 34, Node - 20f, 28, UI.FBlack, 18, sel ? UIX.Neon : (locked ? MenuFx.Off : UIX.Snow), TextAnchor.MiddleCenter).text = (i + 1) + " \u00B7 " + Loc.Upper(r.District);
                int wonHere = done ? Career.Steps : (locked ? 0 : p.CareerStep);
                for (int st = 0; st < Career.Steps; st++)
                    UI.Box(c.transform, "P" + st, Anc.BC, (st - 1.5f) * 34f, 16, 28, 7, st < wonHere ? (done ? Pal.Green : UIX.Neon) : new Color(1f, 1f, 1f, 0.16f), 3f).raycastTarget = false;
                UI.Hit(c.rectTransform, () => { if (_sel == k) return; _sel = k; Refresh(true); });
            }
            _strip.sizeDelta = new Vector2(Career.Count * Node, 0f);
            Detail(p, anim);
        }

        void Detail(PlayerProfile p, bool anim)
        {
            UI.Clear(_detail);
            var b = Career.Rivals[_sel];
            bool chapterDone = _sel < p.CareerIndex, chapterLocked = _sel > p.CareerIndex;
            // uc ekip yarisi solda, patron sagda buyuk kartta
            const float CW = 322f, Gap = 14f, BossX = 3f * (CW + Gap), BossW = 1840f - BossX;
            for (int st = 0; st < Career.Steps - 1; st++)
            {
                int step = st;
                var r = Career.Race(_sel, st);
                bool done = chapterDone || (!chapterLocked && st < p.CareerStep), now = !chapterDone && !chapterLocked && st == p.CareerStep;
                var c = UIX.GlassPanel(_detail, "S" + st, Anc.TL, st * (CW + Gap), 0, CW, 604, now);
                MenuFx.Back(c, 0.55f);
                if (now) UIX.Highlight(c, 3f, UIX.Neon, true);
                UI.Label(c.transform, "T", Anc.TL, 22, 20, 240, 34, UI.FBlack, 24, now ? UIX.Neon : UIX.Dim).text = Loc.Upper(Loc.T("career.race", st + 1));
                var car = UI.Img(c.transform, "Car", Anc.TC, 0, 62, 284, 166, UI.CarSprite(r.CarId));
                if (chapterLocked) car.color = new Color(0.4f, 0.4f, 0.45f, 1f);
                UI.Label(c.transform, "N", Anc.TL, 22, 240, 284, 36, UI.FBlack, 24, UIX.Snow).text = r.Name;
                UI.Label(c.transform, "C", Anc.TL, 22, 276, 284, 30, UI.FBold, 18, UIX.Dim).text = VehicleCatalog.Get(r.CarId).Name.Replace("LR ", "") + "  \u00B7  " + Loc.T("pr.value", r.PR);
                UI.Box(c.transform, "Div", Anc.TL, 22, 314, CW - 44f, 2, new Color(1f, 1f, 1f, 0.12f));
                Facts(c.transform, 22, 332, r, _sel, st, done);
                if (now) UI.Button(c.transform, "garage.race", Anc.BC, 0, 26, CW - 60, 72, UI.Btn.Red, () => GameFlow.LaunchCareer(), 30);
                else if (done) UI.Button(c.transform, "career.again", Anc.BC, 0, 26, CW - 60, 72, UI.Btn.Dark, () => GameFlow.LaunchCareer(_sel, step), 22);
                else UI.Img(c.transform, "Lock", Anc.BC, 0, 38, 54, 54, UIX.Icon("kilit"));
                if (done) UI.Img(c.transform, "Ok", Anc.TR, 18, 18, 38, 38, UIX.Icon("onay"));
                if (anim) SlideIn.Play(c.rectTransform, 0f, -70f, 0.05f * st, 0.30f);
            }
            {
                int step = Career.Steps - 1;
                var r = Career.Race(_sel, step);
                bool now = !chapterDone && !chapterLocked && p.CareerStep == step;
                var c = UI.Box(_detail, "Boss", Anc.TL, BossX, 0, BossW, 604, Color.white, 0f, 19f);
                c.ChamferAll = true;
                c.raycastTarget = true;
                c.SetGradient(Pal.Hex(chapterLocked ? "1B1E27" : "5A2410", 0.97f), Pal.A(UIX.Coal, 0.97f));
                c.Border = now ? 4f : 2f; c.BorderColor = chapterDone ? Pal.Green : (chapterLocked ? new Color(1f, 1f, 1f, 0.16f) : UIX.Neon);
                var tag = UI.Box(c.transform, "Tag", Anc.TL, 34, 28, 250, 48, UIX.Neon, 12f);
                UI.Label(tag.transform, "T", Anc.C, 0, 0, 240, 46, UI.FBlack, 26, UIX.Coal, TextAnchor.MiddleCenter).text = Loc.Upper(Loc.T("career.boss"));
                UI.Label(c.transform, "Ch", Anc.TL, 300, 30, BossW - 340f, 44, UI.FBold, 20, UIX.Neon, TextAnchor.MiddleLeft).text = Loc.T("career.chapter", _sel + 1, Loc.Upper(b.District));
                Shape box;
                var face = UIX.Avatar(c.transform, "Av", Anc.TL, 34, 96, 250, UIX.RivalPortrait(_sel), Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), true, out box);
                box.Border = 4f; box.BorderColor = UIX.Neon;
                if (face != null && chapterLocked) face.color = new Color(0.45f, 0.45f, 0.5f, 1f);
                UI.Label(c.transform, "Nm", Anc.TL, 312, 92, BossW - 340f, 56, UI.FBlack, 38, UIX.Snow).text = b.Name;
                UI.Label(c.transform, "Cn", Anc.TL, 312, 146, BossW - 340f, 32, UI.FXB, 20, UIX.Dim).text = VehicleCatalog.Get(b.CarId).Name.Replace("LR ", "") + "  \u00B7  " + Loc.T("pr.value", Career.RivalPR(b));
                var car = UI.Img(c.transform, "Car", Anc.TR, 30, 176, 450, 262, UI.CarSprite(b.CarId));
                if (chapterLocked) car.color = new Color(0.45f, 0.45f, 0.5f, 1f);
                Facts(c.transform, 34, 360, r, _sel, step, chapterDone);
                if (b.GoldReward > 0) UI.Label(c.transform, "Gd", Anc.BR, 34, 122, 360, 36, UI.FBlack, 24, UIX.Gold, TextAnchor.MiddleRight).text = "+" + Loc.T("cur.gold.n", b.GoldReward);
                if (now) UI.Button(c.transform, "career.challenge", Anc.BC, 0, 26, BossW - 84, 80, UI.Btn.Red, () => GameFlow.LaunchCareer(), 36);
                else if (chapterDone) UI.Button(c.transform, "career.again", Anc.BC, 0, 26, BossW - 84, 80, UI.Btn.Dark, () => GameFlow.LaunchCareer(_sel, step), 24);
                else
                {
                    UI.Img(c.transform, "Lock", Anc.BL, 34, 38, 54, 54, UIX.Icon("kilit"));
                    UI.L(c.transform, chapterLocked ? "career.lock_chapter" : "career.lock_boss", Anc.BL, 104, 42, BossW - 150f, 46, UI.FXB, 21, UIX.Dim);
                }
                if (_sel == Career.Count - 1)
                {
                    // son bolum notu: arac resminin alt kenarinda koyu serit
                    var fb = UI.Box(c.transform, "Final", Anc.TR, 30, 400, 450, 38, Pal.A(UIX.Coal, 0.88f));
                    UI.L(fb.transform, p.EventCarUnlocked ? "career.final_done" : "career.final", Anc.C, 0, 0, 426, 36, UI.FBlack, 20, UIX.Gold, TextAnchor.MiddleRight);
                }
                if (anim) SlideIn.Play(c.rectTransform, 120f, 0f, 0.10f, 0.34f);
            }
        }

        static void Facts(Transform t, float x, float y, CareerRace r, int boss, int step, bool done)
        {
            Line(t, x, y, "bayrak", Loc.T(Tracks.Get(GameFlow.CareerTrack(boss, step)).NameKey));
            Line(t, x, y + 44f, r.Rule == RaceRule.NoNitro ? "nitro" : (r.Rule == RaceRule.Long ? "yaris" : (r.Rule == RaceRule.None ? "kronometre" : "uyari")), Loc.T(ScreenModes.RuleKey(r.Rule)));
            Line(t, x, y + 88f, "nakit", Loc.T("cur.cash.n", Loc.Money(done ? r.Cash / 5 : r.Cash)));
        }

        static void Line(Transform p, float x, float y, string icon, string text)
        {
            UI.Img(p, "Li" + y, Anc.TL, x, y, 32, 32, UIX.Icon(icon)).raycastTarget = false;
            UI.Label(p, "Lt" + y, Anc.TL, x + 42f, y - 2, 250, 36, UI.FXB, 19, UIX.Snow).text = text;
        }
    }
}
