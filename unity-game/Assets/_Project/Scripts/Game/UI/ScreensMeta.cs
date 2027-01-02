// LR / Istanbul Sokak Yarislari - DUKKAN (kutular/teklifler/araclar), LIGLER, AYARLAR (5 sekme),
// PROFIL (6 sekme), SEZON KARTI ve acilir pencereler (gunluk odul, gelen kutusu, bonus, kutu acma, nasil oynanir).
// Paneller koyu cam (UIX.GlassPanel); lig/VIP/basarim/sandik/gunluk rozetleri Badges/ altindan (yoksa eski ikonlar).
using System.Collections;
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    /// <summary>1080'lik sutun, 4:3'te dikeyde de ortalanir (16:9 ve genis ekranda yeri degismez).</summary>
    static class MetaLay
    {
        public static RectTransform Mid(Transform root, float w)
        {
            var rt = UIX.Column(root, w);
            var m = new Vector2(0.5f, 0.6f);
            rt.anchorMin = m; rt.anchorMax = m; rt.pivot = m;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }
    }

    public sealed class ScreenShop : UIScreen
    {
        int _tab;
        readonly List<Button> _tabs = new List<Button>();
        RectTransform _body;

        protected override void Build()
        {
            UI.FullDim(Root, 0.5f).raycastTarget = false;   // parlak garaj yazilari bogmasin
            var col = MetaLay.Mid(Root, 1840);
            UIX.Title(col, "shop.title", 0, 104, 380);
            Swipe.On(Root, d => { _tab = (_tab + d + _tabs.Count) % _tabs.Count; _anim = true; AudioSynth.I.Play(Sfx.Click, 0.5f); Refresh(); });
            string[] t = { "shop.crates", "shop.offers", "shop.cars", "shop.gold" };   // sira sabit: Go("shop", n) cagrilari 0..2 kullanir
            string[] ic = { "sandik", "nakit", "garaj", "altin" };
            for (int i = 0; i < t.Length; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(col, t[i], Anc.TL, 400 + i * 363, 108, 351, 62, UI.Btn.Tab, () => { _tab = k; _anim = true; Refresh(); }, 21));
                UIX.ButtonIcon(_tabs[i], ic[i]);
            }
            _body = UI.Rect(col, "Body"); UI.Place(_body, Anc.TL, 0, 200, 1840, 850);
        }

        bool _anim;   // giris hareketi yalniz ekran/sekme acilirken (satin alinca kartlar yeniden kaymaz)

        public override void OnShow(object arg)
        {
            if (arg is int) _tab = Mathf.Clamp((int)arg, 0, 3);
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            _anim = true;
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            var p = SaveSystem.P;
            bool anim = _anim; _anim = false;
            if (_tab == 0)
            {
                Color[] glow = { Pal.Hex("C8834A"), Pal.Hex("C9D0DA"), Pal.Gold };
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    var c = UIX.GlassPanel(_body, "C" + i, Anc.TL, i * 620, 0, 600, 800);
                    var tint = UI.Box(c.transform, "Glow", Anc.TC, 0, 14, 540, 420, Color.white, 0f, 20f);
                    tint.SetGradient(Pal.A(glow[i], 0.20f), Pal.A(glow[i], 0f));
                    UI.L(c.transform, "crate." + i, Anc.TC, 0, 32, 540, 60, UI.FBlack, 40, glow[i], TextAnchor.MiddleCenter, true);
                    UIX.Badge(c.transform, "I", Anc.TC, 0, 108, 320, 320, UIX.CratePath(i), UIX.Icon("sandik", "Icons/icon_sandik"));
                    UI.Box(c.transform, "Sep", Anc.TC, 0, 442, 220, 4, glow[i], 5f);
                    UI.L(c.transform, "crate.contents." + i, Anc.TC, 0, 464, 520, 150, UI.FBold, 24, UIX.Dim, TextAnchor.UpperCenter);
                    bool have = p.Crates[i] > 0;
                    var own = UI.Label(c.transform, "Own", Anc.BC, 0, 128, 520, 40, UI.FBlack, 24, have ? UIX.Neon : UIX.Dim, TextAnchor.MiddleCenter);
                    own.text = Loc.T("crate.owned", p.Crates[i]);
                    bool byGold = Prog.CrateCash[i] <= 0;
                    // eldeki kutu varsa ana dugme AC, yoksa satin alma
                    var buy = UI.Button(c.transform, "", Anc.BL, 34, 34, 256, 80, have ? UI.Btn.Dark : UI.Btn.Gold, () =>
                    {
                        var r = Prog.BuyCrate(k);
                        if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Cash); Refresh(); } else UIRoot.I.TxError(r);
                    }, 0);
                    UIX.PriceLabel(buy, byGold ? "Icons/set/altin" : "Icons/set/nakit", byGold ? Loc.Money(Prog.CrateGold[i]) : Loc.Money(Prog.CrateCash[i]), 30);
                    var open = UI.Button(c.transform, "crate.open", Anc.BR, 34, 34, 256, 80, have ? UI.Btn.Gold : UI.Btn.Dark, () => Popups.OpenCrate(k, Refresh), 30);
                    open.interactable = have;
                    if (anim) SlideIn.Play(c.rectTransform, 0f, -120f, 0.07f * i);
                }
            }
            else if (_tab == 1)
            {
                for (int i = 0; i < Prog.OfferGold.Length; i++)
                {
                    int k = i;
                    var c = UIX.GlassPanel(_body, "O" + i, Anc.TL, i * 620, 40, 600, 600);
                    float isz = 150f + i * 35f;     // buyuk paket buyuk simge
                    UI.Img(c.transform, "I", Anc.TC, 0, 175f - isz * 0.5f, isz, isz, "Icons/set/nakit");
                    UI.Label(c.transform, "Cash", Anc.TC, 0, 316, 560, 80, UI.FBlack, 58, UIX.Snow, TextAnchor.MiddleCenter).text = Loc.Money(Prog.OfferCash[i]);
                    UI.L(c.transform, "offer.tag." + i, Anc.TC, 0, 404, 560, 40, UI.FXB, 22, UIX.Neon, TextAnchor.MiddleCenter, true);
                    var b = UI.Button(c.transform, "", Anc.BC, 0, 40, 400, 88, UI.Btn.Gold, () =>
                    {
                        var r = Prog.BuyOffer(k);
                        if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Cash); UIRoot.I.Toast("offer.done"); } else UIRoot.I.TxError(r);
                    }, 0);
                    UIX.PriceLabel(b, "Icons/set/altin", Loc.T("cur.gold.n", Prog.OfferGold[i]), 30);
                    if (anim) SlideIn.Play(c.rectTransform, 0f, -120f, 0.07f * i);
                }
                UI.L(_body, "offer.note", Anc.TL, 0, 672, 1840, 80, UI.FBold, 22, UIX.Dim, TextAnchor.UpperCenter);
            }
            else if (_tab == 3) PremiumUI.GoldTab(_body, anim);
            else
            {
                if (p.Cars.Count < VehicleCatalog.All.Length) UI.L(_body, "shop.cars_hint", Anc.TL, 0, 0, 1200, 50, UI.FXB, 24, UIX.Dim, TextAnchor.MiddleLeft);
                int n = 0;
                ScrollRect sr;
                var list = UI.VScroll(_body, "Cars", Anc.TL, 0, 56, 1840, 794, out sr);   // 21 arac: sigmayanlar kaydirilir
                foreach (var c in VehicleCatalog.All)
                {
                    if (p.Find(c.Id) != null) continue;
                    var cc = c;
                    var card = UIX.GlassPanel(list, "C", Anc.TL, (n % 5) * 372, 10 + (n / 5) * 290, 352, 274);
                    UI.Img(card.transform, "I", Anc.TC, 0, 14, 320, 164, UI.CarSprite(c.Id));
                    UI.Label(card.transform, "N", Anc.TL, 20, 182, 264, 36, UI.FXB, 20, UIX.Snow).text = c.Name;
                    UIX.ClassBadge(card.transform, Anc.TR, 20, 182, 34, c.Class);
                    UI.Label(card.transform, "P", Anc.BL, 20, 22, 176, 36, UI.FBlack, 21, UIX.Snow).text = ScreenGarage.PriceText(c);
                    UI.Button(card.transform, "garage.view", Anc.BR, 24, 20, 126, 44, UI.Btn.Dark, () => UIRoot.I.Go("garage", cc.Id), 17, 10f);
                    if (anim && n < 15) SlideIn.Play(card.rectTransform, 0f, -70f, 0.03f * n, 0.3f);
                    n++;
                }
                list.sizeDelta = new Vector2(0, ((n + 4) / 5) * 290 + 20);
                if (n == 0) UI.L(_body, "shop.all_owned", Anc.TC, 0, 300, 1400, 60, UI.FBlack, 34, UIX.Neon, TextAnchor.MiddleCenter);
            }
        }
    }

    public sealed class ScreenLeagues : UIScreen
    {
        RectTransform _body;
        int _track;
        readonly List<Button> _tabs = new List<Button>();
        protected override void Build()
        {
            UI.FullDim(Root, 0.5f).raycastTarget = false;   // parlak garaj yazilari bogmasin
            var col = MetaLay.Mid(Root, 1840);
            UIX.Title(col, "league.title", 0, 104, 560);
            Swipe.On(Root, d => { _track = (_track + d + _tabs.Count) % _tabs.Count; AudioSynth.I.Play(Sfx.Click, 0.5f); Refresh(); });
            for (int i = 0; i < Tracks.All.Length; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(col, Tracks.All[i].NameKey, Anc.TL, 580 + i * 318, 176, 306, 60, UI.Btn.Tab, () => { _track = k; Refresh(); }, 20));
            }
            _body = UI.Rect(col, "Body"); UI.Place(_body, Anc.TL, 0, 250, 1840, 800);
        }

        bool _anim;
        public override void OnShow(object arg) { Stage.I.EnterGarage(); Stage.I.HideGarageCar(true); _anim = true; Refresh(); }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        static readonly string[] LNames = { "league.0", "league.1", "league.2", "league.3", "league.4", "league.5" };
        static readonly Color[] LCol = { Pal.Hex("C8834A"), Pal.Hex("C9D0DA"), Pal.Gold, Pal.Hex("7FE0FF"), Pal.Hex("B08CFF"), UIX.Neon };

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _track ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            var p = SaveSystem.P;
            int lg = Prog.League(p);
            bool anim = _anim; _anim = false;
            var left = UIX.GlassPanel(_body, "Lg", Anc.TL, 0, 0, 560, 780);
            for (int i = 0; i < 6; i++)
            {
                var r = UIX.GlassRow(left.transform, "L" + i, Anc.TL, 24, 22 + (5 - i) * 125, 512, 112, LCol[i], i == lg ? 0.85f : 0.55f);
                if (i == lg) r.SetGradient(Pal.A(LCol[i], 0.2f), Pal.A(UIX.Carbon, 0.85f));
                r.Border = i == lg ? 2f : 1f; r.BorderColor = i == lg ? LCol[i] : new Color(1, 1, 1, 0.08f);
                // lig rozeti (Badges/lig_N), yoksa yalniz yazi
                string lb = UIX.LeaguePath(i);
                bool hasBadge = UIX.Has(lb);
                if (hasBadge) UI.Img(r.transform, "Badge", Anc.ML, 16, 0, 88, 88, lb);
                UI.L(r.transform, LNames[i], Anc.ML, hasBadge ? 116 : 24, 0, hasBadge ? 190 : 290, 90, UI.FBlack, 30, LCol[i], TextAnchor.MiddleLeft, true);
                UI.Label(r.transform, "W", Anc.MR, 24, 0, 174, 90, UI.FXB, 20, i == lg ? UIX.Snow : UIX.Dim, TextAnchor.MiddleRight).text = Loc.T("league.wins", Prog.LeagueWins[i]);
                if (anim) SlideIn.Play(r.rectTransform, -160f, 0f, 0.05f * (5 - i));
            }
            var right = UIX.GlassPanel(_body, "Board", Anc.TR, 0, 0, 1260, 780);
            UI.L(right.transform, "league.board", Anc.TL, 30, 20, 800, 44, UI.FBlack, 26, UIX.Neon, TextAnchor.MiddleLeft, true);
            // cevrimdisi siralama: sabit tohumlu yapay zeka sureleri + oyuncunun en iyisi
            var t = Tracks.All[_track];
            var rng = new System.Random(_track * 977 + 13);
            var rows = new List<KeyValuePair<float, string>>();
            string[] names = { "Boğaz Hükümdarı", "Konstantin Volkov", "Galata Efsanesi", "Kaptan Nikos", "Carla Reyes", "Julian Ashford", "Luca Moretti", "Tufan Selim", "Demir Murat", "Beykoz Kurdu", "Üsküdar Gölgesi", "Viktor Hayalet" };
            for (int i = 0; i < names.Length; i++) rows.Add(new KeyValuePair<float, string>(8.95f + i * 0.42f + (float)rng.NextDouble() * 0.25f + (1f - t.Grip) * 1.2f, names[i]));
            float mine = p.Best400[_track];   // yalnizca bu pistte yapilan derece
            if (mine > 0f) rows.Add(new KeyValuePair<float, string>(mine, "\u0001" + p.PlayerName));
            rows.Sort((a, b) => a.Key.CompareTo(b.Key));
            int myRow = rows.FindIndex(x => x.Value.StartsWith("\u0001", System.StringComparison.Ordinal));
            for (int n = 0; n < Mathf.Min(10, rows.Count); n++)
            {
                int i = n == 9 && myRow > 9 ? myRow : n;   // ilk 10 disindaysa oyuncu son satirda kendi sirasiyla gorunur
                bool me = rows[i].Value.StartsWith("\u0001", System.StringComparison.Ordinal);
                var r = UIX.GlassRow(right.transform, "R" + n, Anc.TL, 24, 76 + n * 68, 1212, 62, me ? UIX.Neon : (i < 3 ? UIX.Gold : new Color(1f, 1f, 1f, 0.16f)), n % 2 == 0 ? 0.6f : 0.4f);
                if (me) r.SetGradient(Pal.A(UIX.Crimson, 0.24f), Pal.A(UIX.Carbon, 0.8f));
                UI.Label(r.transform, "N", Anc.ML, 20, 0, 70, 60, UI.FBlack, 26, i < 3 ? UIX.Gold : UIX.Snow).text = (i + 1) + ".";
                UI.Label(r.transform, "Nm", Anc.ML, 100, 0, 700, 60, UI.FXB, 24, me ? UIX.Neon : Color.white).text = me ? rows[i].Value.Substring(1) : rows[i].Value;
                UI.Label(r.transform, "T", Anc.MR, 24, 0, 300, 60, UI.FBlack, 26, me ? UIX.Neon : UIX.Snow, TextAnchor.MiddleRight).text = Loc.Sec(rows[i].Key, 3) + " " + Loc.T("unit.sec");
                if (anim) SlideIn.Play(r.rectTransform, 160f, 0f, 0.04f * n);
            }
        }
    }

    public sealed class ScreenSettings : UIScreen
    {
        const float CW = 863f, CH = 200f, Gap = 14f;      // iki sutunlu kartlar
        const float FW = CW * 2f + Gap, FH = 172f;        // goruntu sekmesi: tam en satirlar
        int _tab;
        readonly List<Button> _tabs = new List<Button>();
        RectTransform _body, _panel;

        protected override void Build()
        {
            UI.FullDim(Root, 0.55f).raycastTarget = false;
            var pn = UIX.GlassPanel(MetaLay.Mid(Root, 1840), "Panel", Anc.TC, 0, 108, 1840, 950);
            _panel = pn.rectTransform;
            UIX.Title(pn.transform, "settings.title", 50, 26, 520);
            Swipe.On(Root, d => { _tab = (_tab + d + _tabs.Count) % _tabs.Count; AudioSynth.I.Play(Sfx.Click, 0.5f); Refresh(); SlideIn.Play(_body, 90f * d, 0f, 0f, 0.28f); });
            UI.Label(pn.transform, "Ver", Anc.TR, 52, 34, 600, 36, UI.FBold, 18, UIX.Dim, TextAnchor.MiddleRight).text = Loc.T("settings.version", Application.version) + " \u00B7 by Lenstedreal";
            string[] t = { "settings.general", "settings.display", "settings.controls", "settings.sound", "settings.account", "settings.about" };
            for (int i = 0; i < t.Length; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(pn.transform, t[i], Anc.TL, 50 + i * 292, 96, 280, 64, UI.Btn.Tab, () => { if (_tab == k) return; _tab = k; Refresh(); SlideIn.Play(_body, 90f, 0f, 0f, 0.28f); }, 19, 10f));
                UIX.ButtonIcon(_tabs[i], SetIcons[i]);
            }
            UI.Box(pn.transform, "Line", Anc.TL, 50, 172, 1740, 2, Pal.A(UIX.Neon, 0.55f)).raycastTarget = false;
            _body = UI.Rect(pn.transform, "Body"); UI.Place(_body, Anc.TL, 50, 192, 1740, 740);
        }

        public override void OnShow(object arg)
        {
            if (arg is int) _tab = Mathf.Clamp((int)arg, 0, 5);
            Stage.I.EnterGarage();
            Refresh();
            SlideIn.Play(_panel, 0f, -90f, 0f);
        }

        public override void OnHide() { GameSettings.Save(); }

        float _y;
        int _card;
        static readonly string[] SetIcons = { "ayarlar", "hiz", "yaris", "ses", "profil", "uyari" };

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            _y = 0; _card = 0;
            switch (_tab)
            {
                case 0:
                    Options("set.language", "set.language.sub", new[] { "TR", "EN", "DE", "ES" }, System.Array.IndexOf(Loc.Languages, GameSettings.Language), i => { GameSettings.Language = Loc.Languages[i]; GameSettings.LanguageChosen = true; Loc.SetLanguage(GameSettings.Language); }, true,
                        new[] { "Flags/tr", "Flags/en", "Flags/de", "Flags/es" });
                    Options("set.units", "set.units.sub", new[] { "unit.kmh", "unit.mph" }, GameSettings.Mph ? 1 : 0, i => GameSettings.Mph = i == 1);
                    Toggle("set.vibrate", "set.vibrate.sub", GameSettings.Vibrate, v => { GameSettings.Vibrate = v; if (v) Haptics.Pulse(30); });
                    Toggle("set.mutebg", "set.mutebg.sub", GameSettings.MuteInBackground, v => GameSettings.MuteInBackground = v);
                    Wide("set.howto", UI.Btn.Gold, () => Popups.HowTo());
                    Wide("set.defaults", UI.Btn.Dark, () => UIRoot.I.Confirm("set.defaults", Loc.T("set.defaults_body"), "set.defaults_yes", () => { GameSettings.Defaults(); Refresh(); UIRoot.I.Toast("set.defaults_done"); }));
                    break;
                case 1:
                    Options("set.gfx", GameSettings.StrongDevice ? "set.gfx.sub" : "set.gfx.nohdr", new[] { "set.gfx.0", "set.gfx.1", "set.gfx.2" }, GameSettings.Preset, i => GameSettings.Preset = i, false, null, false, GameSettings.StrongDevice ? 2 : 1);
                    Options("set.fps", GameSettings.MaxHz >= 118 ? "set.fps.sub" : (GameSettings.MaxHz >= 88 ? "set.fps.90" : "set.fps.60"), new[] { "60", "90", "120" }, GameSettings.Fps == 120 ? 2 : (GameSettings.Fps == 90 ? 1 : 0), i => GameSettings.Fps = i == 2 ? 120 : (i == 1 ? 90 : 60), true, null, false, GameSettings.MaxHz >= 118 ? 2 : (GameSettings.MaxHz >= 88 ? 1 : 0));
                    Options("set.fx", GameSettings.Preset == 0 ? "set.fx.smooth" : "set.fx.sub", new[] { "set.off", "set.low", "set.normal" }, GameSettings.Preset == 0 ? -1 : GameSettings.Fx, i => GameSettings.Fx = i, false, null, GameSettings.Preset == 0);
                    Options("set.shake", "set.shake.sub", new[] { "set.off", "set.low", "set.normal" }, GameSettings.CameraShake, i => GameSettings.CameraShake = i);
                    break;
                case 2:
                    Options("set.swap", "set.swap.sub", new[] { "set.swap.right", "set.swap.left" }, GameSettings.SwapPedals ? 1 : 0, i => GameSettings.SwapPedals = i == 1);
                    Options("set.pedal", "set.pedal.sub", new[] { "set.normal", "set.big" }, GameSettings.BigPedals ? 1 : 0, i => GameSettings.BigPedals = i == 1);
                    Info("set.ctrl.left", "set.ctrl.left.body");
                    Info("set.ctrl.right", "set.ctrl.right.body");
                    Info("set.ctrl.launch", "set.ctrl.launch.body");
                    Info("set.ctrl.shift", "set.ctrl.shift.body");
                    break;
                case 3:
                    Slider("set.vol.master", GameSettings.Master, v => GameSettings.Master = v);
                    Slider("set.vol.music", GameSettings.Music, v => GameSettings.Music = v);
                    Slider("set.vol.engine", GameSettings.Engine, v => GameSettings.Engine = v);
                    Slider("set.vol.sfx", GameSettings.Sfx, v => GameSettings.Sfx = v);
                    Slider("set.vol.ui", GameSettings.UiVol, v => GameSettings.UiVol = v);
                    break;
                case 4:
                    {
                        var p = SaveSystem.P;
                        Info("set.acc.mode", "set.acc.mode.body");
                        // ad satiri tam en; altinda iki esit sutun dugme
                        _y = 204f;
                        var nr = UIX.GlassRow(_body, "NameRow", Anc.TL, 0, _y, FW, 104, UIX.Neon, 0.88f);
                        var nm = UI.Label(nr.transform, "Name", Anc.ML, 28, 0, 1200, 60, UI.FBlack, 30, UIX.Snow);
                        nm.text = Loc.T("set.acc.name", p.PlayerName);
                        UI.Button(nr.transform, "set.acc.rename", Anc.MR, 24, 0, 340, 68, UI.Btn.Dark, () => Popups.AskName(false, Refresh), 20);
                        _y += 104f + Gap + 10f;
                        UI.Button(_body, "set.acc.export", Anc.TL, 0, _y, CW, 88, UI.Btn.Gold, () =>
                        {
                            GUIUtility.systemCopyBuffer = SaveSystem.ExportCode();
                            UIRoot.I.Toast("set.acc.copied");
                        }, 26);
                        UI.Button(_body, "set.acc.import", Anc.TL, CW + Gap, _y, CW, 88, UI.Btn.Dark, () =>
                        {
                            UIRoot.I.Confirm("set.acc.import", Loc.T("set.acc.import_body"), "set.acc.import", () =>
                            {
                                bool ok = SaveSystem.ImportCode(GUIUtility.systemCopyBuffer);
                                UIRoot.I.Toast(ok ? "set.acc.imported" : "set.acc.import_fail");
                                Prog.Notify();
                                // yeni profildeki secili araci garaja yukle (eski profilin araci sahnede kalmasin)
                                if (ok) GameFlow.ReturnToGarage("settings", 4);
                            });
                        }, 26);
                        _y += 88f + Gap;
                        var rst = UI.Button(_body, "set.acc.reset", Anc.TL, 0, _y, CW, 88, UI.Btn.Dark, () =>
                        {
                            UIRoot.I.Confirm("set.acc.reset", Loc.T("set.acc.reset_body"), "set.acc.reset", () =>
                            {
                                SaveSystem.ResetProgress();
                                Prog.Notify();
                                GameFlow.ReturnToGarage("garage", "first");
                            }, UI.Btn.Red);
                        }, 26);
                        var rl = rst.transform.Find("Label");
                        if (rl != null) rl.GetComponent<Text>().color = Pal.Red2;   // geri donusu olmayan islem
                        if (SaveSystem.CanUndoImport)
                            UI.Button(_body, "set.acc.undo", Anc.TL, CW + Gap, _y, CW, 88, UI.Btn.Dark, () =>
                            {
                                UIRoot.I.Confirm("set.acc.undo", Loc.T("set.acc.undo_body"), "set.acc.undo", () =>
                                {
                                    bool ok = SaveSystem.UndoImport();
                                    UIRoot.I.Toast(ok ? "set.acc.imported" : "err.generic");
                                    Prog.Notify();
                                    if (ok) GameFlow.ReturnToGarage("settings", 4);
                                });
                            }, 22);
                        break;
                    }
                default:
                    UI.Img(_body, "Logo", Anc.TL, 0, 0, 520, 260, Loc.Lang == "tr" ? "Brand/game_logo" : "Brand/game_logo_en");
                    UI.Label(_body, "By", Anc.TL, 560, 60, 650, 50, UI.FBlack, 36, Color.white).text = "by Lenstedreal";
                    UI.Label(_body, "V", Anc.TL, 560, 120, 650, 40, UI.FBold, 22, Pal.Grey).text = Loc.T("settings.version", Application.version);
                    UI.L(_body, "about.body", Anc.TL, 0, 284, FW, 130, UI.FBold, 24, Pal.Grey, TextAnchor.UpperLeft);
                    {
                        // yasal sayfalar: uc koyu kit dugmesi (tam ekran kaydirmali metin) + web adresi
                        string[] docs = { "privacy", "terms", "licenses" };
                        for (int i = 0; i < docs.Length; i++)
                        {
                            string d = docs[i];
                            UI.Button(_body, Legal.TitleKey(d), Anc.TL, i * 585, 436, 570, 84, UI.Btn.Dark, () => LegalPage.Show(d), 24, 10f);
                        }
                        var web = UI.Label(_body, "Web", Anc.TL, 0, 544, 900, 44, UI.FMed, 20, UIX.Gold);
                        web.text = "Web: lenstedreal.github.io/istanbulsokakyarislari";
                        UI.Hit(web.rectTransform, () => Legal.Open(Legal.IndexUrl));
                    }
                    UI.Img(_body, "MadeWithUnity", Anc.TR, 0, 548, 249, 58, "Brand/unity_made");
                    UI.L(_body, "about.fonts", Anc.TL, 0, 630, FW, 60, UI.FMed, 17, Pal.Hex("8F98A8"), TextAnchor.UpperLeft);
                    break;
            }
        }

        // ---------- kart: solda ad ve aciklama, sagda ya da altta denetim
        Transform Card(string key, string sub, float h = CH)
        {
            if (_tab == 1)
            {
                // goruntu: solda ad + aciklama, sagda uc genis dugme (uzun etiketler sigar)
                var f = UIX.GlassRow(_body, "Card" + _card, Anc.TL, 0, _card * (FH + Gap), FW, FH, UIX.Neon, 0.88f);
                _card++;
                UI.L(f.transform, key, Anc.ML, 36, -24, 610, 46, UI.FBlack, 30, UIX.Snow, TextAnchor.MiddleLeft, true);
                if (sub != null) UI.L(f.transform, sub, Anc.ML, 36, 24, 610, 40, UI.FBold, 20, UIX.Dim, TextAnchor.MiddleLeft);
                return f.transform;
            }
            int col = _card % 2, row = _card / 2;
            _card++;
            var c = UIX.GlassRow(_body, "Card" + _card, Anc.TL, col * (CW + Gap), row * (h + Gap), CW, h, UIX.Neon, 0.88f);
            UI.L(c.transform, key, Anc.TL, 28, 22, 410, 42, UI.FBlack, 26, UIX.Snow, TextAnchor.MiddleLeft, true);
            if (sub != null) UI.L(c.transform, sub, Anc.TR, 28, 24, 384, 38, UI.FBold, 18, UIX.Dim, TextAnchor.MiddleRight);
            return c.transform;
        }

        void Options(string key, string sub, string[] labels, int sel, System.Action<int> set, bool literal = false, string[] icons = null, bool off = false, int max = 99)
        {
            var c = Card(key, sub);
            bool full = _tab == 1;
            float X = 28f, W = full ? 1036f : CW - 56f;
            float w = (W - 8f * (labels.Length - 1)) / labels.Length;
            if (off) { var cs = c.GetComponent<Shape>(); cs.StripeColor = Pal.Grey2; cs.SetVerticesDirty(); }
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                bool lit = literal || !Loc.Has(labels[i]);
                var b = UI.Button(c, lit ? "" : labels[i], full ? Anc.MR : Anc.BL, full ? X + (labels.Length - 1 - i) * (w + 8f) : X + i * (w + 8f), full ? 0f : 26f, w, full ? 88f : 78f, i == sel ? UI.Btn.TabOn : UI.Btn.Tab, () => { set(k); GameSettings.Apply(); GameSettings.Save(); Refresh(); }, full ? 24 : 22, 8f);
                if (!lit)
                {
                    // uzun etiket (ULTRAFLUESSIG vb.) dugmenin tum enini kullanir
                    var lb = b.transform.Find("Label") as RectTransform;
                    if (lb != null)
                    {
                        lb.sizeDelta = new Vector2(w - 30f, 40f);
                        if (off || i > max) lb.GetComponent<Text>().color = Pal.A(UIX.Dim, 0.4f);
                    }
                }
                b.interactable = !off && i <= max;
                bool ic = icons != null && i < icons.Length && UI.Sprite(icons[i]) != null;
                if (ic) UI.Img(b.transform, "Flag", Anc.ML, 22, 0, 54, 36, icons[i], false);   // bayrak
                if (lit) UI.Label(b.transform, "Label", ic ? Anc.MR : Anc.C, ic ? 18 : 0, 0, ic ? w - 96 : w - 10, 50, UI.FBlack, 24, Color.white, TextAnchor.MiddleCenter).text = labels[i];
            }
        }

        void Toggle(string key, string sub, bool on, System.Action<bool> set)
        {
            var c = Card(key, sub);
            // egik salter: acikken turuncu. Kartin tamami dokunma alanidir.
            var sw = UI.Box(c, "Sw", Anc.BL, 28, 36, 124, 54, on ? UIX.Neon : new Color(1f, 1f, 1f, 0.12f), 13f);
            sw.raycastTarget = false;
            UI.Box(sw.transform, "K", on ? Anc.MR : Anc.ML, 6, 0, 52, 42, on ? UIX.Coal : UIX.Dim, 10f).raycastTarget = false;
            UI.L(c, on ? "set.on" : "set.off", Anc.BL, 172, 38, 300, 50, UI.FBlack, 24, on ? UIX.Neon : UIX.Dim, TextAnchor.MiddleLeft, true);
            bool cur = on;
            UI.Hit((RectTransform)c, () => { set(!cur); GameSettings.Apply(); GameSettings.Save(); Refresh(); });
        }

        void Wide(string key, UI.Btn style, System.Action click)
        {
            int col = _card % 2, row = _card / 2;
            _card++;
            UI.Button(_body, key, Anc.TL, col * (CW + Gap), row * (CH + Gap) + 20, CW, 96, style, click, 28);
        }

        void Slider(string key, float v, System.Action<float> set)
        {
            var c = Card(key, null);
            const float W = CW - 56f;
            var rt = UI.Place(UI.Rect(c, "Slider"), Anc.BL, 28, 36, W, 60);
            var s = rt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var bg = UI.Box(rt, "Bg", Anc.ML, 0, 0, W, 14, new Color(1, 1, 1, 0.14f));
            bg.raycastTarget = true;   // cubuga dokununca da deger degissin (yalniz tutamac degil)
            bg.rectTransform.anchorMin = new Vector2(0, 0.5f); bg.rectTransform.anchorMax = new Vector2(1, 0.5f); bg.rectTransform.sizeDelta = new Vector2(0, 14);
            var fillArea = UI.Rect(rt, "FillArea"); UI.Stretch(fillArea, 0, 23, 0, 23);
            var fill = UI.Box(fillArea, "Fill", Anc.ML, 0, 0, 10, 10, UIX.Neon);
            fill.SetFill(UIX.Neon);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = UI.Rect(rt, "HandleArea"); UI.Stretch(handleArea, 20, 0, 20, 0);
            var handle = UI.Box(handleArea, "Handle", Anc.C, 0, 0, 42, 42, Color.white);
            handle.Circle = true; handle.raycastTarget = true;
            handle.rectTransform.anchorMin = new Vector2(0, 0.5f); handle.rectTransform.anchorMax = new Vector2(0, 0.5f);
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0f; s.maxValue = 1f;
            s.value = v;
            var val = UI.Label(c, "V", Anc.TR, 28, 20, 120, 46, UI.FBlack, 30, UIX.Neon, TextAnchor.MiddleRight);
            val.text = Mathf.RoundToInt(v * 100f).ToString();
            // surukleme sirasinda yalniz ses uygulanir (kalite ayarlari her karede yeniden kurulmaz); kayit OnHide'da
            s.onValueChanged.AddListener(x => { set(x); val.text = Mathf.RoundToInt(x * 100f).ToString(); GameSettings.ApplyAudio(); });
        }

        void Info(string key, string body)
        {
            bool wide = _tab == 4;
            int col = _card % 2, row = (_card - 2) / 2;
            _card++;
            var c = UIX.GlassRow(_body, "Info" + _card, Anc.TL, wide ? 0f : col * (CW + Gap), wide ? 0f : CH + Gap + row * (236f + Gap), wide ? CW * 2f + Gap : CW, wide ? 190f : 236f, UIX.Snow, 0.72f);
            UI.L(c.transform, key, Anc.TL, 28, 16, 780, 38, UI.FBlack, 24, UIX.Neon, TextAnchor.MiddleLeft, true);
            UI.L(c.transform, body, Anc.TL, 28, 60, (wide ? CW * 2f + Gap : CW) - 56f, wide ? 116 : 160, UI.FBold, wide ? 22 : 20, UIX.Dim, TextAnchor.UpperLeft);
        }
    }

    public sealed class ScreenProfile : UIScreen
    {
        int _tab;
        readonly List<Button> _tabs = new List<Button>();
        RectTransform _body;
        protected override void Build()
        {
            UI.FullDim(Root, 0.5f).raycastTarget = false;
            var col = MetaLay.Mid(Root, 1800);
            string[] t = { "profile.tab0", "profile.tab1", "profile.tab2", "profile.tab3", "profile.tab4", "profile.tab5" };
            Swipe.On(Root, d => { _tab = (_tab + d + _tabs.Count) % _tabs.Count; _anim = true; AudioSynth.I.Play(Sfx.Click, 0.5f); Refresh(); });
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(col, t[i], Anc.TL, i * 302, 114, 290, 60, UI.Btn.Tab, () => { _tab = k; _anim = true; Refresh(); }, 19));
                UIX.ButtonIcon(_tabs[i], ProfIcons[i]);
            }
            var pn = UIX.GlassPanel(col, "Body", Anc.TL, 0, 192, 1800, 860);
            _body = UI.Stretch(UI.Rect(pn.transform, "Content"));   // temizlenen icerik kabi (cerceve korunur)
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }

        bool _anim;
        static readonly string[] StatIcons = { "yaris", "kupa", "eksi", "ates", "sanziman", "kronometre", "bayrak", "garaj", "nakit" };
        static readonly string[] ProfIcons = { "profil", "gunluk_odul", "kupa", "onay", "paylas", "kronometre" };

        public override void OnShow(object arg)
        {
            if (arg is int) _tab = Mathf.Clamp((int)arg, 0, 5);
            Stage.I.EnterGarage(); Stage.I.HideGarageCar(true);
            _anim = true;
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            var p = SaveSystem.P;
            bool anim = _anim; _anim = false;
            switch (_tab)
            {
                case 0:
                    {
                        UI.Box(_body, "Mark", Anc.TL, 40, 34, 12, 46, UIX.Neon, 14f);
                        UI.Label(_body, "N", Anc.TL, 72, 26, 860, 60, UI.FBlack, 46, UIX.Snow).text = p.PlayerName;
                        // lig ve VIP rozetleri (Badges/lig_N, Badges/vip_N) varsa sagda
                        float bx = 40;
                        string lgb = UIX.LeaguePath(Prog.League(p));
                        if (UIX.Has(lgb)) { UI.Img(_body, "LgBadge", Anc.TR, bx, 22, 110, 110, lgb); bx += 124; }
                        string vpb = UIX.VipPath(Prog.VipLevel(p));
                        if (vpb != null && UIX.Has(vpb)) UI.Img(_body, "VipBadge", Anc.TR, bx, 22, 110, 110, vpb);
                        UI.Label(_body, "L", Anc.TL, 72, 88, 900, 40, UI.FXB, 24, UIX.Neon).text = Loc.T("profile.level", p.Level) + " · " + Loc.T("rank.short", Prog.VipLevel(p)) + " · " + Loc.T("league." + Prog.League(p));
                        string[] k = { "profile.races", "profile.wins", "profile.losses", "profile.perfect_launch", "profile.perfect_shift", "profile.best400", "profile.best800", "profile.cars", "profile.earned" };
                        string[] v =
                        {
                            p.Races.ToString(), p.Wins.ToString(), Mathf.Max(0, p.Races - p.Wins).ToString(),
                            p.PerfectLaunches.ToString(), p.PerfectShifts.ToString(),
                            p.BestTimeSec > 0f ? Loc.Sec(p.BestTimeSec, 3) + " " + Loc.T("unit.sec") : "-",
                            p.BestTime800 > 0f ? Loc.Sec(p.BestTime800, 3) + " " + Loc.T("unit.sec") : "-",
                            p.Cars.Count + " / " + VehicleCatalog.All.Length, Loc.Money(p.TotalEarned)
                        };
                        for (int i = 0; i < k.Length; i++)
                        {
                            var c = UIX.GlassRow(_body, "S" + i, Anc.TL, 34 + (i % 3) * 586, 168 + (i / 3) * 222, 560, 206, UIX.Neon, 0.55f);
                            UI.Img(c.transform, "Ico", Anc.MR, 30, 0, 92, 92, "Icons/set/" + StatIcons[i]);
                            UI.L(c.transform, k[i], Anc.TL, 28, 28, 400, 36, UI.FBold, 21, UIX.Dim, TextAnchor.MiddleLeft, true);
                            UI.Label(c.transform, "V", Anc.BL, 28, 28, 400, 74, UI.FBlack, 52, UIX.Snow).text = v[i];
                            if (anim) SlideIn.Play(c.rectTransform, 0f, -80f, 0.04f * i);
                        }
                        break;
                    }
                case 1:
                    {
                        UI.L(_body, "profile.rewards_hint", Anc.TL, 34, 26, 1700, 40, UI.FXB, 22, UIX.Dim, TextAnchor.MiddleLeft);
                        for (int d = 1; d <= 7; d++)
                        {
                            var r = Prog.DailyRewardFor(d);
                            bool got = p.DailyStreak >= d && p.LastDailyDay >= SaveSystem.Today - 1;
                            var c = Popups.DayCard(_body, d, 34 + (d - 1) * 249.6f, 90, 234.4f, 320, false, got, r);
                            if (anim) SlideIn.Play(c.rectTransform, 0f, -80f, 0.05f * d);
                        }
                        UI.L(_body, "profile.crates_won", Anc.TL, 34, 436, 1700, 40, UI.FBlack, 26, UIX.Neon, TextAnchor.MiddleLeft);
                        for (int i = 0; i < 3; i++)
                        {
                            var cr = UIX.GlassRow(_body, "Cr" + i, Anc.TL, 34 + i * 583, 492, 566, 180, UIX.Neon, 0.55f);
                            UIX.Badge(cr.transform, "I", Anc.ML, 20, 0, 140, 140, UIX.CratePath(i), "Icons/set/sandik");
                            UI.L(cr.transform, "crate." + i, Anc.TL, 176, 30, 370, 44, UI.FXB, 22, UIX.Dim, TextAnchor.MiddleLeft, true);
                            UI.Label(cr.transform, "N", Anc.TL, 176, 76, 370, 70, UI.FBlack, 50, UIX.Snow).text = p.Crates[i].ToString();
                        }
                        UI.Label(_body, "C", Anc.TL, 34, 690, 1700, 44, UI.FBold, 22, UIX.Dim).text = Loc.T("profile.crates_line", p.Crates[0], p.Crates[1], p.Crates[2], p.Crates_Opened);
                        break;
                    }
                case 2:
                    {
                        ScrollRect sr;
                        var list = UI.VScroll(_body, "Ach", Anc.TL, 20, 20, 1760, 820, out sr);
                        for (int i = 0; i < Prog.Achievements.Length; i++)
                        {
                            var a = Prog.Achievements[i];
                            int val = Mathf.Min(a.Value(p), a.Target);
                            bool claimed = p.AchClaimed.Contains(a.Id);
                            var r = UIX.GlassRow(list, "A" + i, Anc.TL, 0, i * 104, 1740, 94, claimed ? Pal.Green : (val >= a.Target ? UIX.Neon : Pal.Grey2), 0.6f);
                            if (anim && i < 8) SlideIn.Play(r.rectTransform, 160f, 0f, 0.04f * i);
                            // basarim rozeti (Badges/basarim_XX), yoksa kupa ikonu
                            var ab = UIX.Badge(r.transform, "Badge", Anc.ML, 18, 0, 76, 76, UIX.AchievementPath(i), UIX.Icon("kupa", "Icons/icon_kupa"));
                            if (!claimed && val < a.Target) ab.color = new Color(ab.color.r * 0.55f, ab.color.g * 0.55f, ab.color.b * 0.6f, ab.color.a);
                            UI.L(r.transform, a.Key, Anc.TL, 110, 10, 820, 40, UI.FXB, 24, UIX.Snow, TextAnchor.MiddleLeft);
                            var bg = UI.Box(r.transform, "Bg", Anc.BL, 110, 16, 560, 12, new Color(1, 1, 1, 0.12f));
                            UI.Box(bg.transform, "F", Anc.ML, 0, 0, 560f * val / Mathf.Max(1, a.Target), 12, claimed ? Pal.Green : UIX.Neon);
                            UI.Label(r.transform, "N", Anc.BL, 686, 8, 200, 30, UI.FXB, 18, Pal.Grey).text = val + " / " + a.Target;
                            UI.Label(r.transform, "Rw", Anc.MR, 290, 0, 400, 80, UI.FXB, 20, UIX.Snow, TextAnchor.MiddleRight).text = new Reward { Cash = a.Cash, Gold = a.Gold }.Describe();
                            var aa = a;
                            if (claimed) UI.L(r.transform, "common.claimed", Anc.MR, 30, 0, 230, 70, UI.FXB, 22, Pal.Green, TextAnchor.MiddleRight, true);
                            else
                            {
                                var b = UI.Button(r.transform, "common.claim", Anc.MR, 24, 0, 230, 66, val >= a.Target ? UI.Btn.Gold : UI.Btn.Dark, () => { if (Prog.ClaimAch(aa)) AudioSynth.I.Play(Sfx.Cash); }, 24);
                                b.interactable = val >= a.Target;
                            }
                        }
                        list.sizeDelta = new Vector2(0, Prog.Achievements.Length * 104 + 20);
                        break;
                    }
                case 3:
                    {
                        var tasks = Prog.TodayTasks();
                        UIX.Title(_body, "tasks.title", 34, 22, 900);
                        var reset = UI.Label(_body, "Reset", Anc.TR, 34, 30, 600, 40, UI.FXB, 20, Pal.Grey, TextAnchor.MiddleRight);
                        var now = System.DateTime.Now;
                        var left = now.Date.AddDays(1) - now;
                        reset.text = Loc.T("tasks.reset", string.Format("{0:00}:{1:00}:{2:00}", (int)left.TotalHours, left.Minutes, left.Seconds));
                        for (int i = 0; i < 5; i++)
                        {
                            var t = tasks[i];
                            int prog = p.DailyProgress[i];
                            bool done = prog >= t.Target, claimed = p.DailyClaimed[i];
                            var r = UIX.GlassRow(_body, "T" + i, Anc.TL, 34, 96 + i * 146, 1730, 130, done ? Pal.Green : UIX.Neon, 0.6f);
                            r.StripeWidth = 6f;
                            if (anim) SlideIn.Play(r.rectTransform, 160f, 0f, 0.05f * i);
                            UI.L(r.transform, t.Key, Anc.TL, 30, 18, 860, 44, UI.FXB, 26, Color.white, TextAnchor.MiddleLeft);
                            var bg = UI.Box(r.transform, "Bg", Anc.BL, 30, 30, 700, 12, new Color(1, 1, 1, 0.12f));
                            UI.Box(bg.transform, "F", Anc.ML, 0, 0, 700f * Mathf.Min(prog, t.Target) / t.Target, 12, done ? Pal.Green : UIX.Neon);
                            UI.Label(r.transform, "N", Anc.BL, 750, 20, 200, 34, UI.FXB, 20, Color.white).text = Mathf.Min(prog, t.Target) + " / " + t.Target;
                            var rw = new Reward { Cash = t.Cash, Gold = t.Gold, Crate = t.Crate };
                            UI.Label(r.transform, "Rw", Anc.MR, 300, 0, 500, 100, UI.FXB, 22, UIX.Snow, TextAnchor.MiddleRight).text = rw.Describe();
                            int k = i;
                            if (claimed) UI.L(r.transform, "common.claimed", Anc.MR, 30, 0, 240, 80, UI.FXB, 24, Pal.Green, TextAnchor.MiddleRight, true);
                            else
                            {
                                var b = UI.Button(r.transform, "common.claim", Anc.MR, 24, 0, 240, 70, done ? UI.Btn.Gold : UI.Btn.Dark, () => { if (Prog.ClaimTask(k)) AudioSynth.I.Play(Sfx.Cash); }, 26);
                                b.interactable = done;
                            }
                        }
                        break;
                    }
                case 4:
                    {
                        UIX.Title(_body, "social.title", 34, 26, 1600);
                        UI.L(_body, "social.body", Anc.TL, 34, 96, 1700, 40, UI.FBold, 24, Pal.Grey, TextAnchor.MiddleLeft);
                        // skor karti: ekran goruntusu almaya uygun tek kart
                        var card = UIX.GlassPanel(_body, "Card", Anc.TL, 34, 160, 1140, 600);
                        UIX.CoverArt(UIX.GlassPanel(card.transform, "Art", Anc.TL, 24, 24, 640, 360).transform, UI.CarSprite(p.SelectedCarId), 640, 360, 6f);
                        UI.Label(card.transform, "Car", Anc.BL, 34, 118, 640, 60, UI.FBlack, 44, UIX.Snow, TextAnchor.MiddleLeft).text = VehicleCatalog.Get(p.SelectedCarId).Name;
                        UI.Label(card.transform, "Pr", Anc.BL, 34, 72, 640, 40, UI.FXB, 26, UIX.Neon, TextAnchor.MiddleLeft).text = Loc.T("pr.value", Ledger.CarPR(p, p.SelectedCarId));
                        UI.Label(card.transform, "By", Anc.BL, 34, 26, 640, 34, UI.FBold, 20, UIX.Dim, TextAnchor.MiddleLeft).text = "by Lenstedreal";
                        UI.Label(card.transform, "Pn", Anc.TL, 700, 34, 410, 56, UI.FBlack, 40, UIX.Snow, TextAnchor.MiddleLeft).text = p.PlayerName;
                        UI.Label(card.transform, "Lg", Anc.TL, 700, 88, 410, 36, UI.FXB, 22, UIX.Neon, TextAnchor.MiddleLeft).text = Loc.T("profile.level", p.Level) + " · " + Loc.T("league." + Prog.League(p));
                        string[] sk = { "profile.wins", "profile.best400", "profile.best800", "profile.cars" };
                        string[] sv =
                        {
                            p.Wins.ToString(),
                            p.BestTimeSec > 0f ? Loc.Sec(p.BestTimeSec, 3) + " " + Loc.T("unit.sec") : "-",
                            p.BestTime800 > 0f ? Loc.Sec(p.BestTime800, 3) + " " + Loc.T("unit.sec") : "-",
                            p.Cars.Count + " / " + VehicleCatalog.All.Length
                        };
                        for (int i = 0; i < 4; i++)
                        {
                            var sr = UIX.GlassRow(card.transform, "S" + i, Anc.TL, 700, 146 + i * 108, 410, 96, UIX.Neon, 0.6f);
                            UI.L(sr.transform, sk[i], Anc.TL, 26, 10, 370, 30, UI.FXB, 19, UIX.Dim, TextAnchor.MiddleLeft, true);
                            UI.Label(sr.transform, "V", Anc.TL, 26, 40, 370, 48, UI.FBlack, 34, UIX.Snow, TextAnchor.MiddleLeft).text = sv[i];
                        }
                        UIX.Badge(_body, "LgB", Anc.TL, 1300, 220, 340, 340, UIX.LeaguePath(Prog.League(p)), "Icons/icon_kupa");
                        UI.Button(_body, "social.share", Anc.TL, 1210, 660, 520, 100, UI.Btn.Gold, () =>
                        {
                            GUIUtility.systemCopyBuffer = Loc.T("social.share_text", p.PlayerName, p.Wins, p.BestTimeSec > 0 ? Loc.Sec(p.BestTimeSec, 3) : "-");
                            UIRoot.I.Toast("set.acc.copied");
                        }, 26);
                    }
                    break;
                default:
                    {
                        if (p.History.Count == 0) { UI.Img(_body, "HIco", Anc.C, 0, -70, 120, 120, "Icons/set/kronometre"); UI.L(_body, "history.empty", Anc.C, 0, 40, 1600, 60, UI.FXB, 28, UIX.Dim, TextAnchor.MiddleCenter); break; }
                        ScrollRect sr;
                        var list = UI.VScroll(_body, "H", Anc.TL, 20, 20, 1760, 820, out sr);
                        for (int i = 0; i < p.History.Count; i++)
                        {
                            var h = p.History[i];
                            var r = UIX.GlassRow(list, "H" + i, Anc.TL, 0, i * 84, 1740, 76, Pal.Grey2, i % 2 == 0 ? 0.6f : 0.4f);
                            r.LeftStripe = true; r.StripeColor = h.Won ? Pal.Green : Pal.Red2;
                            if (anim && i < 10) SlideIn.Play(r.rectTransform, 160f, 0f, 0.03f * i);
                            UI.Label(r.transform, "R", Anc.ML, 24, 0, 220, 70, UI.FBlack, 24, h.Won ? Pal.Green : Pal.Red2).text = Loc.T(h.Won ? "res.won" : "res.lost");
                            var htr = Tracks.Get(h.Track);
                            UI.Label(r.transform, "T", Anc.ML, 250, 0, 380, 70, UI.FXB, 20, Color.white).text = htr != null ? Loc.T(htr.NameKey) : "-";
                            var car = VehicleCatalog.Get(h.CarId);
                            UI.Label(r.transform, "C", Anc.ML, 640, 0, 460, 70, UI.FBold, 20, Pal.Grey).text = (car != null ? car.Name : "") + " vs " + h.Rival;
                            UI.Label(r.transform, "S", Anc.MR, 360, 0, 260, 70, UI.FBlack, 22, Color.white, TextAnchor.MiddleRight).text = h.Time > 0 && h.Time < 900 ? Loc.Sec(h.Time, 3) + " " + Loc.T("unit.sec") : "-";
                            UI.Label(r.transform, "E", Anc.MR, 24, 0, 300, 70, UI.FXB, 22, h.Earned >= 0 ? Pal.Green : Pal.Red2, TextAnchor.MiddleRight).text = (h.Earned > 0 ? "+" : "") + Loc.Money(h.Earned);
                        }
                        list.sizeDelta = new Vector2(0, p.History.Count * 84 + 20);
                        break;
                    }
            }
        }
    }

    public sealed class ScreenPass : UIScreen
    {
        RectTransform _strip;
        Text _head;
        Shape _bar;
        bool _anim;
        protected override void Build()
        {
            UI.FullDim(Root, 0.5f).raycastTarget = false;   // parlak garaj yazilari bogmasin
            var col = MetaLay.Mid(Root, 1840);
            UIX.Title(col, "pass.title", 0, 104, 640);
            _head = UI.Label(col, "Head", Anc.TR, 0, 102, 1160, 40, UI.FXB, 22, UIX.Snow, TextAnchor.MiddleRight);
            UI.L(col, "pass.sub", Anc.TL, 36, 164, 1240, 34, UI.FBold, 20, UIX.Dim, TextAnchor.MiddleLeft);
            var prem = UI.Button(col, "premium.view", Anc.TR, 8, 146, 520, 56, UI.Btn.Gold, () => PremiumUI.Pass(), 23);
            UIX.ButtonIcon(prem, "sezon_bileti");
            // sezon ilerlemesi: butun kademeler tek cizgide
            var bar = UI.Box(col, "Bar", Anc.TL, 0, 212, 1840, 8, new Color(1f, 1f, 1f, 0.12f));
            _bar = UI.Box(bar.transform, "F", Anc.ML, 0, 0, 0, 8, UIX.Neon);
            ScrollRect sr;
            // sol sutun: sira adlari (kaymaz); ustte bedava, altta premium (yalniz onizleme)
            Lane(col, "pass.lane.free", "hediye", 302, 414, UIX.Neon);
            Lane(col, "pass.lane.premium", "sezon_bileti", 728, 300, UIX.Gold);
            _strip = UI.HScroll(col, "Strip", Anc.TL, LaneW + 12f, 236, StripW, 800, out sr);
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }

        const float LaneW = 190f, StripW = 1840f - LaneW - 12f;

        static void Lane(Transform col, string key, string icon, float y, float h, Color c)
        {
            var s = UIX.GlassRow(col, "Lane", Anc.TL, 0, y, LaneW, h, c, 0.85f);
            UI.Img(s.transform, "I", Anc.C, 0, -44, 92, 92, "Icons/set/" + icon);
            UI.L(s.transform, key, Anc.C, 4, 40, LaneW - 20f, 50, UI.FBlack, 24, c, TextAnchor.MiddleCenter, true);
        }

        public override void OnShow(object arg) { Stage.I.EnterGarage(); Stage.I.HideGarageCar(true); Prog.RollSeason(); _anim = true; Refresh(); }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            UI.Clear(_strip);
            var p = SaveSystem.P;
            int reached = Prog.PassTierReached();
            long xp = Prog.SeasonXp();
            _head.text = Loc.T("pass.season", p.SeasonNo, Prog.SeasonDaysLeft()) + "   " + Loc.T("pass.head", reached, Prog.PassTiers, Loc.Money(xp % Prog.PassXpPerTier), Loc.Money(Prog.PassXpPerTier));
            bool anim = _anim; _anim = false;
            float part = reached >= Prog.PassTiers ? 0f : (xp % Prog.PassXpPerTier) / (float)Prog.PassXpPerTier;
            _bar.rectTransform.sizeDelta = new Vector2(1840f * Mathf.Clamp01((reached + part) / Prog.PassTiers), 8f);
            for (int i = 1; i <= Prog.PassTiers; i++)
            {
                int tier = i;
                var r = Prog.PassReward(i);
                bool claimed = i <= p.PassClaimed, can = i == p.PassClaimed + 1 && i <= reached;
                float x = (i - 1) * 236f;
                // kademe numarasi iki siranin ortak basligi
                UI.Label(_strip, "N" + i, Anc.TL, x, 4, 222, 48, UI.FBlack, 38, i <= reached ? UIX.Neon : Pal.Grey, TextAnchor.MiddleCenter).text = i.ToString();
                UI.Box(_strip, "Sep" + i, Anc.TL, x + 76f, 52, 70, 4, i <= reached ? UIX.Neon : new Color(1f, 1f, 1f, 0.18f), 5f);
                // bedava sira
                var c = UIX.GlassPanel(_strip, "P" + i, Anc.TL, x, 66, 222, 414, true, i <= reached ? 0.98f : 0.75f);
                if (can) UIX.Highlight(c, 4f, UIX.Neon);
                if (anim && i <= 8) SlideIn.Play(c.rectTransform, 0f, -110f, 0.05f * i);
                var ico = UI.Img(c.transform, "I", Anc.TC, 0, 24, 136, 136, UIX.RewardIcon(r.Crate, r.ProCard, r.Gold));
                // alinan soluk + onay, ulasilmayan koyu + kilit
                if (ico.sprite != null && (claimed || i > reached)) ico.color = claimed ? new Color(1f, 1f, 1f, 0.35f) : new Color(0.5f, 0.5f, 0.55f, 0.8f);
                if (claimed) UI.Img(c.transform, "Ok", Anc.TC, 0, 54, 76, 76, "Icons/set/onay");
                else if (i > reached) UI.Img(c.transform, "Lock", Anc.TR, 18, 18, 30, 30, "Icons/set/kilit");
                UI.Label(c.transform, "R", Anc.TC, 0, 172, 190, 132, UI.FXB, 22, i <= reached && !claimed ? UIX.Snow : UIX.Dim, TextAnchor.MiddleCenter).text = r.Describe();
                if (claimed) UI.L(c.transform, "common.claimed", Anc.BC, 0, 28, 180, 60, UI.FXB, 22, Pal.Green, TextAnchor.MiddleCenter, true);
                else
                {
                    var b = UI.Button(c.transform, "common.claim", Anc.BC, 0, 28, 176, 66, can ? UI.Btn.Gold : UI.Btn.Dark, () => { if (Prog.ClaimPass(tier)) AudioSynth.I.Play(Sfx.Cash); }, 22);
                    b.interactable = can;
                }
                // premium sira: kilitli onizleme, hicbir odul verilmez; dokununca tanitim acilir
                var pr = PremiumUI.PreviewReward(i);
                var v = UIX.GlassPanel(_strip, "V" + i, Anc.TL, x, 492, 222, 300);
                UIX.Highlight(v, 2f, Pal.A(UIX.Gold, 0.7f));
                if (anim && i <= 8) SlideIn.Play(v.rectTransform, 0f, -110f, 0.05f * i + 0.08f);
                UI.Img(v.transform, "I", Anc.TC, 0, 26, 120, 120, UIX.RewardIcon(pr.Crate, pr.ProCard, pr.Gold)).color = new Color(0.82f, 0.82f, 0.85f, 1f);
                UI.Img(v.transform, "Lock", Anc.TR, 18, 18, 34, 34, "Icons/set/kilit");
                UI.Label(v.transform, "R", Anc.TC, 0, 156, 190, 122, UI.FXB, 22, UIX.Gold, TextAnchor.MiddleCenter).text = pr.Describe();
                UI.Hit(v.rectTransform, () => PremiumUI.Pass());
            }
            float total = Prog.PassTiers * 236f - 14f;
            _strip.sizeDelta = new Vector2(total, 0);
            // ekran acilinca siradaki kademe gorunur
            if (anim) _strip.anchoredPosition = new Vector2(-Mathf.Clamp(p.PassClaimed * 236f - 472f, 0f, total - StripW), 0f);
        }
    }

    public static class Popups
    {
        public static void Daily()
        {
            GameObject h;
            var p = UIRoot.I.Popup(1500, 640, "daily.title", out h);
            var pr = SaveSystem.P;
            bool avail = Prog.DailyAvailable();
            int next = Prog.NextStreakDay();
            for (int d = 1; d <= 7; d++)
            {
                var r = Prog.DailyRewardFor(d);
                bool got = avail ? d < next : d <= pr.DailyStreak;
                bool today = avail && d == next;
                var c = DayCard(p, d, 34 + (d - 1) * 206, 110, 194, 340, today, got, r);
                SlideIn.Play(c.rectTransform, 0f, -70f, 0.05f * d);
            }
            var b = UI.Button(p, avail ? "daily.claim" : "daily.come_back", Anc.BC, 0, 40, 460, 90, avail ? UI.Btn.Gold : UI.Btn.Dark, () =>
            {
                var r = Prog.ClaimDaily();
                UIRoot.I.ClosePopup(h);
                if (r != null) { AudioSynth.I.Play(Sfx.Cash); UIRoot.I.ToastAchievement(Loc.T("daily.claimed") + "  " + r.Describe()); }
            }, 32);
        }

        /// <summary>Gunluk odul karti: gun, plaka, odul. Bugun = turuncu, alinan = onay isareti ve soluk.</summary>
        public static Shape DayCard(Transform p, int d, float x, float y, float w, float h, bool today, bool got, Reward r)
        {
            var c = UI.Box(p, "D" + d, Anc.TL, x, y, w, h, Color.white, 0f, 18f);
            if (today) c.SetGradient(Pal.A(UIX.Neon, 0.34f), Pal.A(UIX.Neon, 0.08f));
            else c.SetGradient(Pal.Hex("1D2029", 0.9f), Pal.A(UIX.Coal, 0.9f));
            c.Border = today ? 4f : 1f; c.BorderColor = today ? UIX.Neon : new Color(1f, 1f, 1f, 0.10f);
            UI.Label(c.transform, "Day", Anc.TC, 0, 14, w - 16f, 40, UI.FBlack, 24, today ? UIX.Snow : UIX.Dim, TextAnchor.MiddleCenter).text = Loc.T("daily.day", d);
            var im = UIX.Badge(c.transform, "I", Anc.TC, 0, 62, 150, 150, UIX.DailyPath(d), d == 7 ? "Icons/set/sandik" : "Icons/set/nakit");
            if (got) im.color = new Color(1f, 1f, 1f, 0.35f);
            UI.Label(c.transform, "R", Anc.BC, 0, 14, w - 22f, h - 226f, UI.FXB, 18, got ? UIX.Dim : UIX.Snow, TextAnchor.MiddleCenter).text = r.Describe();
            if (got) UI.Img(c.transform, "Ok", Anc.TC, 0, 98, 78, 78, "Icons/set/onay");
            return c;
        }

        public static void Bonus()
        {
            GameObject h;
            var p = UIRoot.I.Popup(900, 500, "bonus.title", out h);
            long rem = Prog.BonusRemainingMs();
            UI.Img(p, "I", Anc.TC, 0, 100, 160, 140, UIX.Icon("hediye", "Icons/icon_hediye_kutusu"));
            UI.Label(p, "A", Anc.TC, 0, 246, 800, 64, UI.FBlack, 50, UIX.Snow, TextAnchor.MiddleCenter).text = "+" + Loc.T("cur.cash.n", Loc.Money(Prog.BonusAmount()));
            UI.L(p, "bonus.body", Anc.TC, 0, 312, 800, 44, UI.FBold, 20, UIX.Dim, TextAnchor.MiddleCenter);
            if (rem > 0)
            {
                var ts = System.TimeSpan.FromMilliseconds(rem);
                UI.Button(p, "", Anc.BC, 0, 34, 460, 84, UI.Btn.Dark, null, 0).interactable = false;
                UI.Label(p, "W", Anc.BC, 0, 34, 460, 84, UI.FBlack, 26, Color.white, TextAnchor.MiddleCenter).text = Loc.T("bonus.wait", string.Format("{0:00}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds));
            }
            else UI.Button(p, "common.claim", Anc.BC, 0, 34, 460, 84, UI.Btn.Gold, () => { if (Prog.ClaimBonus()) AudioSynth.I.Play(Sfx.Cash); UIRoot.I.ClosePopup(h); }, 32);
        }

        public static void Inbox()
        {
            GameObject h;
            var p = UIRoot.I.Popup(1300, 720, "inbox.title", out h);
            var pr = SaveSystem.P;
            for (int i = 0; i < Prog.Inbox.Length; i++)
            {
                int k = i;
                bool read = pr.InboxRead.Contains(Prog.Inbox[i]);
                var r = UIX.GlassRow(p, "M" + i, Anc.TL, 34, 100 + i * 190, 1232, 172, read ? Pal.Grey2 : UIX.Neon, read ? 0.5f : 0.9f);
                SlideIn.Play(r.rectTransform, 120f, 0f, 0.06f * i);
                UI.Img(r.transform, "I", Anc.ML, 20, 0, 90, 90, UIX.Icon("posta", "Icons/icon_zarf"));
                UI.L(r.transform, Prog.Inbox[i] + ".title", Anc.TL, 130, 14, 760, 44, UI.FBlack, 26, Color.white, TextAnchor.MiddleLeft);
                UI.L(r.transform, Prog.Inbox[i] + ".body", Anc.TL, 130, 60, 800, 100, UI.FBold, 18, Pal.Grey, TextAnchor.UpperLeft);
                UI.Label(r.transform, "Rw", Anc.TR, 24, 18, 300, 40, UI.FXB, 18, UIX.Snow, TextAnchor.MiddleRight).text = Prog.InboxReward(i).Describe();
                if (read) UI.L(r.transform, "common.claimed", Anc.BR, 24, 18, 240, 56, UI.FXB, 22, Pal.Green, TextAnchor.MiddleRight, true);
                else UI.Button(r.transform, "common.claim", Anc.BR, 24, 18, 240, 60, UI.Btn.Gold, () => { Prog.ClaimInbox(k); AudioSynth.I.Play(Sfx.Cash); UIRoot.I.ClosePopup(h); Inbox(); }, 24);
            }
        }

        public static void OpenCrate(int type, System.Action after)
        {
            var r = Prog.OpenCrate(type);
            if (r == null) { UIRoot.I.TxError(TxResult.NotOwned); return; }
            AudioSynth.I.Play(Sfx.Crate);
            if (after != null) after();   // alttaki ekran hemen guncellenir: pencere X/geri ile kapansa da sayac eski kalmaz
            GameObject h;
            var p = UIRoot.I.Popup(900, 600, "crate." + type, out h);
            var icon = UIX.Badge(p, "I", Anc.TC, 0, 100, 220, 220, UIX.CratePath(type), UIX.Icon("sandik", "Icons/icon_sandik"));
            UIRoot.I.StartCoroutine(Bounce(icon.rectTransform));
            UI.L(p, "crate.you_got", Anc.TC, 0, 330, 800, 44, UI.FXB, 24, Pal.Grey, TextAnchor.MiddleCenter, true);
            var got = UI.Label(p, "R", Anc.TC, 0, 380, 820, 90, UI.FBlack, 32, UIX.Snow, TextAnchor.MiddleCenter);
            got.text = r.Describe();
            SlideIn.Play(got.rectTransform, 0f, -40f, 0.55f);
            UI.Button(p, "common.ok", Anc.BC, 0, 30, 320, 80, UI.Btn.Gold, () => UIRoot.I.ClosePopup(h), 30);
        }

        static IEnumerator Bounce(RectTransform rt)
        {
            float t = 0f;
            while (t < 0.7f && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Sin(t / 0.7f * Mathf.PI * 3f) * (1f - t / 0.7f);
                rt.localScale = Vector3.one * (1f + 0.18f * k);
                rt.localRotation = Quaternion.Euler(0, 0, 8f * k);
                yield return null;
            }
            if (rt != null) { rt.localScale = Vector3.one; rt.localRotation = Quaternion.identity; }
        }

        public static void HowTo()
        {
            GameObject h;
            var p = UIRoot.I.Popup(1500, 760, "howto.title", out h);
            for (int i = 0; i < 4; i++)
            {
                var c = UI.Box(p, "S" + i, Anc.TL, 34 + i * 360, 110, 344, 480, Color.white, 0f, 18f);
                c.SetGradient(Pal.Hex("1D2029", 0.9f), Pal.A(UIX.Coal, 0.9f));
                c.Border = 1f; c.BorderColor = new Color(1, 1, 1, 0.10f);
                SlideIn.Play(c.rectTransform, 0f, -70f, 0.06f * i);
                var n = UI.Box(c.transform, "N", Anc.TL, 24, 20, 58, 54, UIX.Neon, 12f);
                UI.Label(n.transform, "T", Anc.C, 0, 0, 56, 56, UI.FBlack, 30, UIX.Coal, TextAnchor.MiddleCenter).text = (i + 1).ToString();
                UI.L(c.transform, "howto." + i + ".t", Anc.TL, 18, 90, 310, 70, UI.FBlack, 24, Color.white, TextAnchor.UpperLeft, true);
                UI.L(c.transform, "howto." + i + ".b", Anc.TL, 18, 170, 310, 290, UI.FBold, 19, Pal.Grey, TextAnchor.UpperLeft);
            }
            UI.Button(p, "tut.start", Anc.BC, 250, 34, 460, 90, UI.Btn.Gold, () =>
            {
                SaveSystem.P.TutorialDone = true;
                SaveSystem.MarkDirty();
                UIRoot.I.ClosePopup(h);
                if (!SaveSystem.P.NameSet) AskName(false, GameFlow.LaunchTutorial);
                else GameFlow.LaunchTutorial();
            }, 30);
            UI.Button(p, "howto.ok", Anc.BC, -250, 34, 460, 90, UI.Btn.Dark, () =>
            {
                SaveSystem.P.TutorialDone = true;
                SaveSystem.MarkDirty();
                UIRoot.I.ClosePopup(h);
                if (!SaveSystem.P.NameSet) AskName(true);
                else if (Prog.DailyAvailable()) Daily();
            }, 32);
        }

        /// <summary>Oyuncu adi: ilk acilista (dailyAfter) ve ayarlardan degistirirken.</summary>
        public static void AskName(bool dailyAfter, System.Action after = null)
        {
            GameObject h;
            var p = UIRoot.I.Popup(900, 470, "name.title", out h);
            UI.L(p, "name.body", Anc.TL, 40, 96, 820, 70, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
            var box = UI.Box(p, "Field", Anc.TC, 0, 180, 820, 90, new Color(1, 1, 1, 0.08f), 0f, 12f);
            box.Border = 2f; box.BorderColor = UIX.Neon;
            box.raycastTarget = true;
            var t = UI.Label(box.transform, "T", Anc.C, 0, 0, 770, 70, UI.FBlack, 36, Color.white, TextAnchor.MiddleCenter);
            t.resizeTextForBestFit = false; t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var f = box.gameObject.AddComponent<InputField>();
            f.targetGraphic = box;
            f.textComponent = t;
            f.characterLimit = NameRules.Max;
            f.text = SaveSystem.P.NameSet ? SaveSystem.P.PlayerName : "";
            UI.Button(p, "name.ok", Anc.BC, 0, 36, 460, 84, UI.Btn.Gold, () =>
            {
                string name = NameRules.Clean(f.text);
                if (name == null) { UIRoot.I.Toast("name.bad"); return; }
                SaveSystem.P.PlayerName = name;
                SaveSystem.P.NameSet = true;
                Prog.Notify();
                SaveSystem.SaveNow();
                UIRoot.I.ClosePopup(h);
                if (after != null) after();
                if (dailyAfter && Prog.DailyAvailable()) Daily();
            }, 32);
        }
    }

    /// <summary>
    /// Yasal metin sayfasi (Gizlilik Politikasi, Kullanim Kosullari, Lisanslar): tam ekran acilir pencere, ustte web adresi,
    /// ortada kaydirmali metin, altta KAPAT. Metin satir satir kirilir ve kaydirilir; hicbir zaman kesilmez
    /// (en iyi sigdirma kapali, her paragraf kendi yuksekligini VerticalLayoutGroup + ContentSizeFitter ile alir).
    /// Metinler Core/Legal.cs'den gelir (TR; diger dillerde EN).
    /// </summary>
    public static class LegalPage
    {
        const float W = 1700f, H = 960f;
        const float Top = 134f, Bottom = 130f;

        public static void Show(string doc)
        {
            GameObject h;
            var p = UIRoot.I.Popup(W, H, Legal.TitleKey(doc), out h);
            string url = Legal.UrlOf(doc);

            var link = UI.Label(p, "Web", Anc.TL, 36, 80, 800, 34, UI.FMed, 18, UIX.Gold);
            link.text = url;
            UI.Hit(link.rectTransform, () => Legal.Open(url));
            if (Loc.Lang != "tr" && Loc.Lang != "en")
                UI.L(p, "legal.lang_note", Anc.TR, 36, 80, 760, 34, UI.FMed, 16, Pal.Grey, TextAnchor.MiddleRight);
            UI.Box(p, "Line", Anc.TL, 36, Top - 10f, W - 72f, 1, Pal.A(UIX.Crimson, 0.45f));

            ScrollRect sr;
            float viewH = H - Top - Bottom;
            var content = UI.VScroll(p, "Doc", Anc.TL, 36, Top, W - 72f, viewH, out sr);
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(6, 30, 6, 28);
            vl.spacing = 12f;
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var blocks = Legal.Document(doc);
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                switch (b.Kind)
                {
                    case Legal.Kind.Heading:
                        Spacer(content, 10f);
                        Para(content, b.Text, UI.FBlack, 28, UIX.Neon);
                        break;
                    case Legal.Kind.SubHeading:
                        Para(content, b.Text, UI.FXB, 23, UIX.Snow);
                        break;
                    case Legal.Kind.LicenceText:
                        Para(content, b.Text, UI.FMed, 18, Pal.Grey);
                        break;
                    default:
                        Para(content, b.Text, UI.FMed, 22, Pal.Hex("D7DBE3"));
                        break;
                }
            }

            // ince kaydirma cubugu (metnin uzunlugunu gosterir; surukleme de calisir)
            var barRt = UI.Place(UI.Rect(p, "Bar"), Anc.TR, 18, Top, 10, viewH);
            var track = barRt.gameObject.AddComponent<Shape>();
            track.SetFill(new Color(1, 1, 1, 0.08f));
            track.raycastTarget = true;
            var area = UI.Stretch(UI.Rect(barRt, "Area"));
            var handle = UI.Box(area, "Handle", Anc.TL, 0, 0, 10, 10, UIX.Crimson);
            UI.Stretch(handle.rectTransform);
            handle.raycastTarget = true;
            var bar = barRt.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            var nav = bar.navigation; nav.mode = Navigation.Mode.None; bar.navigation = nav;
            sr.verticalScrollbar = bar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            sr.verticalNormalizedPosition = 1f;

            UI.Button(p, "legal.close", Anc.BC, 0, 30, 380, 80, UI.Btn.Gold, () => UIRoot.I.ClosePopup(h), 28);
        }

        static Text Para(RectTransform content, string text, Font f, int size, Color c)
        {
            var t = UI.Label(content, "P", Anc.TL, 0, 0, 100, 10, f, size, c, TextAnchor.UpperLeft);
            t.resizeTextForBestFit = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.lineSpacing = 1.12f;
            t.text = text;
            return t;
        }

        static void Spacer(RectTransform content, float h)
        {
            var rt = UI.Rect(content, "Gap");
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = h;
            le.preferredHeight = h;
        }
    }
}
