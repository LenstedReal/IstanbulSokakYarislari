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
    public sealed class ScreenShop : UIScreen
    {
        int _tab;
        readonly List<Button> _tabs = new List<Button>();
        RectTransform _body;

        protected override void Build()
        {
            UI.L(Root, "shop.title", Anc.TL, 40, 104, 700, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            string[] t = { "shop.crates", "shop.offers", "shop.cars" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(Root, t[i], Anc.TL, 40 + i * 300, 174, 290, 62, UI.Btn.Tab, () => { _tab = k; Refresh(); }, 22));
                UIX.ButtonIcon(_tabs[i], i == 0 ? "sandik" : (i == 1 ? "nakit" : "garaj"));
            }
            _body = UI.Rect(Root, "Body"); UI.Place(_body, Anc.TL, 40, 256, 1840, 790);
        }

        public override void OnShow(object arg)
        {
            if (arg is int) _tab = Mathf.Clamp((int)arg, 0, 2);
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            var p = SaveSystem.P;
            if (_tab == 0)
            {
                Color[] glow = { Pal.Hex("C8834A"), Pal.Hex("C9D0DA"), Pal.Gold };
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    var c = UIX.GlassPanel(_body, "C" + i, Anc.TL, i * 620, 0, 600, 760);
                    var tint = UI.Box(c.transform, "Glow", Anc.TC, 0, 14, 540, 420, Color.white, 0f, 20f);
                    tint.SetGradient(Pal.A(glow[i], 0.22f), Pal.A(glow[i], 0f));
                    UIX.Highlight(c, 2f, Pal.A(glow[i], 0.85f));
                    UI.L(c.transform, "crate." + i, Anc.TC, 0, 30, 540, 60, UI.FBlack, 40, glow[i], TextAnchor.MiddleCenter, true);
                    UIX.Badge(c.transform, "I", Anc.TC, 0, 100, 300, 300, UIX.CratePath(i), UIX.Icon("sandik", "Icons/icon_sandik"));
                    UI.L(c.transform, "crate.contents." + i, Anc.TC, 0, 420, 520, 150, UI.FBold, 22, Pal.Grey, TextAnchor.UpperCenter);
                    var own = UI.Label(c.transform, "Own", Anc.BC, 0, 130, 520, 40, UI.FXB, 22, Color.white, TextAnchor.MiddleCenter);
                    own.text = Loc.T("crate.owned", p.Crates[i]);
                    string price = Prog.CrateCash[i] > 0 ? Loc.T("cur.cash.n", Loc.Money(Prog.CrateCash[i])) : Loc.T("cur.gold.n", Prog.CrateGold[i]);
                    var buy = UI.Button(c.transform, "", Anc.BL, 26, 30, 260, 80, UI.Btn.Gold, () =>
                    {
                        var r = Prog.BuyCrate(k);
                        if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Cash); Refresh(); } else UIRoot.I.TxError(r);
                    }, 0);
                    var bl = UI.Label(buy.transform, "Label", Anc.C, 0, 0, 230, 70, UI.FBlack, 26, Color.white, TextAnchor.MiddleCenter);
                    bl.text = price;
                    var open = UI.Button(c.transform, "crate.open", Anc.BR, 26, 30, 260, 80, UI.Btn.Red, () => Popups.OpenCrate(k, Refresh), 26);
                    open.interactable = p.Crates[i] > 0;
                }
            }
            else if (_tab == 1)
            {
                for (int i = 0; i < Prog.OfferGold.Length; i++)
                {
                    int k = i;
                    var c = UIX.GlassPanel(_body, "O" + i, Anc.TL, i * 620, 0, 600, 520);
                    UIX.Highlight(c, 2f, Pal.A(Pal.Green, 0.6f));
                    UI.Img(c.transform, "I", Anc.TC, 0, 40, 220, 200, UIX.Icon("nakit", "Icons/icon_nakit_deste"));
                    UI.Label(c.transform, "Cash", Anc.TC, 0, 260, 560, 80, UI.FBlack, 56, Pal.Green, TextAnchor.MiddleCenter).text = Loc.Money(Prog.OfferCash[i]);
                    UI.L(c.transform, "offer.tag." + i, Anc.TC, 0, 344, 560, 40, UI.FXB, 22, Pal.Gold2, TextAnchor.MiddleCenter, true);
                    var b = UI.Button(c.transform, "", Anc.BC, 0, 30, 360, 84, UI.Btn.Gold, () =>
                    {
                        var r = Prog.BuyOffer(k);
                        if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Cash); UIRoot.I.Toast("offer.done"); } else UIRoot.I.TxError(r);
                    }, 0);
                    UI.Label(b.transform, "Label", Anc.C, 0, 0, 330, 76, UI.FBlack, 30, Color.white, TextAnchor.MiddleCenter).text = Loc.T("cur.gold.n", Prog.OfferGold[i]);
                }
                var note = UI.L(_body, "offer.note", Anc.TL, 0, 560, 1840, 120, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
            }
            else
            {
                UI.L(_body, "shop.cars_hint", Anc.TL, 0, 0, 1200, 50, UI.FXB, 24, Pal.Grey, TextAnchor.MiddleLeft);
                int n = 0;
                ScrollRect sr;
                var list = UI.VScroll(_body, "Cars", Anc.TL, 0, 60, 1840, 730, out sr);   // 21 arac: sigmayanlar kaydirilir
                foreach (var c in VehicleCatalog.All)
                {
                    if (p.Find(c.Id) != null) continue;
                    var cc = c;
                    var card = UIX.GlassPanel(list, "C", Anc.TL, (n % 5) * 366, 10 + (n / 5) * 290, 352, 274);
                    UIX.Highlight(card, 1.5f, Pal.A(Pal.ClassColor(c.Class), 0.6f));
                    UI.Img(card.transform, "I", Anc.TC, 0, 14, 320, 164, UI.CarSprite(c.Id));
                    UI.Label(card.transform, "N", Anc.TL, 20, 182, 264, 36, UI.FXB, 20, UIX.Snow).text = c.Name;
                    UIX.ClassBadge(card.transform, Anc.TR, 20, 182, 34, c.Class);
                    UI.Label(card.transform, "P", Anc.BL, 20, 16, 176, 36, UI.FBlack, 22, UIX.Gold).text = ScreenGarage.PriceText(c);
                    UI.Button(card.transform, "garage.view", Anc.BR, 20, 18, 130, 48, UI.Btn.Dark, () => UIRoot.I.Go("garage", cc.Id), 18, 10f);
                    n++;
                }
                list.sizeDelta = new Vector2(0, ((n + 4) / 5) * 290 + 20);
                if (n == 0) UI.L(_body, "shop.all_owned", Anc.TL, 0, 80, 1200, 60, UI.FBlack, 30, Pal.Green, TextAnchor.MiddleLeft);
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
            UI.L(Root, "league.title", Anc.TL, 40, 104, 900, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < Tracks.All.Length; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(Root, Tracks.All[i].NameKey, Anc.TR, 40 + (3 - i) * 300, 174, 290, 56, UI.Btn.Tab, () => { _track = k; Refresh(); }, 18));
            }
            _body = UI.Rect(Root, "Body"); UI.Place(_body, Anc.TL, 40, 250, 1840, 800);
        }

        public override void OnShow(object arg) { Stage.I.EnterGarage(); Stage.I.HideGarageCar(true); Refresh(); }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        static readonly string[] LNames = { "league.0", "league.1", "league.2", "league.3", "league.4", "league.5" };
        static readonly Color[] LCol = { Pal.Hex("C8834A"), Pal.Hex("C9D0DA"), Pal.Gold, Pal.Hex("7FE0FF"), Pal.Hex("B08CFF"), Pal.Red2 };

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _track ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            var p = SaveSystem.P;
            int lg = Prog.League(p);
            var left = UIX.GlassPanel(_body, "Lg", Anc.TL, 0, 0, 560, 780);
            for (int i = 0; i < 6; i++)
            {
                var r = UIX.GlassRow(left.transform, "L" + i, Anc.TL, 24, 24 + (5 - i) * 120, 512, 108, LCol[i], i == lg ? 0.85f : 0.55f);
                if (i == lg) r.SetGradient(Pal.A(LCol[i], 0.2f), Pal.A(UIX.Carbon, 0.85f));
                r.Border = i == lg ? 2f : 1f; r.BorderColor = i == lg ? LCol[i] : new Color(1, 1, 1, 0.08f);
                // lig rozeti (Badges/lig_N), yoksa yalniz yazi
                string lb = UIX.LeaguePath(i);
                bool hasBadge = UIX.Has(lb);
                if (hasBadge) UI.Img(r.transform, "Badge", Anc.ML, 16, 0, 88, 88, lb);
                UI.L(r.transform, LNames[i], Anc.ML, hasBadge ? 116 : 24, 0, hasBadge ? 200 : 300, 90, UI.FBlack, 30, LCol[i], TextAnchor.MiddleLeft, true);
                UI.Label(r.transform, "W", Anc.MR, 24, 0, 220, 90, UI.FXB, 20, Pal.Grey, TextAnchor.MiddleRight).text = Loc.T("league.wins", Prog.LeagueWins[i]);
            }
            var right = UIX.GlassPanel(_body, "Board", Anc.TR, 0, 0, 1260, 780);
            UI.L(right.transform, "league.board", Anc.TL, 30, 20, 800, 44, UI.FXB, 24, UIX.Gold, TextAnchor.MiddleLeft, true);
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
                var r = UIX.GlassRow(right.transform, "R" + n, Anc.TL, 24, 76 + n * 68, 1212, 62, me ? UIX.Crimson : (i < 3 ? UIX.Gold : Pal.A(UIX.Crimson, 0.4f)), n % 2 == 0 ? 0.6f : 0.4f);
                if (me) r.SetGradient(Pal.A(UIX.Crimson, 0.24f), Pal.A(UIX.Carbon, 0.8f));
                UI.Label(r.transform, "N", Anc.ML, 20, 0, 70, 60, UI.FBlack, 26, i < 3 ? UIX.Gold : UIX.Snow).text = (i + 1) + ".";
                UI.Label(r.transform, "Nm", Anc.ML, 100, 0, 700, 60, UI.FXB, 24, me ? Pal.Red2 : Color.white).text = me ? rows[i].Value.Substring(1) : rows[i].Value;
                UI.Label(r.transform, "T", Anc.MR, 24, 0, 300, 60, UI.FBlack, 26, Pal.Gold2, TextAnchor.MiddleRight).text = Loc.Sec(rows[i].Key, 3) + " " + Loc.T("unit.sec");
            }
        }
    }

    public sealed class ScreenSettings : UIScreen
    {
        int _tab;
        readonly List<Button> _tabs = new List<Button>();
        RectTransform _body;
        protected override void Build()
        {
            var pn = UIX.GlassPanel(Root, "Panel", Anc.TL, 120, 120, 1680, 920);
            UI.L(pn.transform, "settings.title", Anc.TL, 30, 24, 600, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            string[] t = { "settings.game", "settings.sound", "settings.controls", "settings.account", "settings.about" };
            for (int i = 0; i < t.Length; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(pn.transform, t[i], Anc.TL, 30, 110 + i * 76, 330, 64, UI.Btn.Tab, () => { _tab = k; Refresh(); }, 20, 10f));
                UIX.ButtonIcon(_tabs[i], SetIcons[i]);
            }
            UI.Box(pn.transform, "Sep", Anc.TL, 382, 110, 2, 700, Pal.A(UIX.Crimson, 0.4f));
            UI.Label(pn.transform, "Ver", Anc.BL, 30, 26, 360, 36, UI.FMed, 16, Pal.Hex("8F98A8")).text = Loc.T("settings.version", Application.version) + " · by Lenstedreal";
            _body = UI.Rect(pn.transform, "Body"); UI.Place(_body, Anc.TL, 400, 104, 1250, 790);
        }

        public override void OnShow(object arg)
        {
            if (arg is int) _tab = Mathf.Clamp((int)arg, 0, 4);
            Stage.I.EnterGarage();
            Refresh();
        }

        public override void OnHide() { GameSettings.Save(); }

        float _y;
        static readonly string[] SetIcons = { "ayarlar", "ses", "bayrak", "profil", "uyari" };

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            _y = 0;
            switch (_tab)
            {
                case 0:
                    Options("set.language", "set.language.sub", new[] { "TR", "EN", "DE", "ES" }, System.Array.IndexOf(Loc.Languages, GameSettings.Language), i => { GameSettings.Language = Loc.Languages[i]; Loc.SetLanguage(GameSettings.Language); }, true,
                        new[] { "Flags/tr", "Flags/en", "Flags/de", "Flags/es" });
                    Options("set.quality", "set.quality.sub", new[] { "set.q0", "set.q1", "set.q2", "set.q3" }, GameSettings.QualityLevel, i => GameSettings.QualityLevel = i);
                    Options("set.fps", "set.fps.sub", new[] { "30", "60", "120" }, GameSettings.Fps == 30 ? 0 : (GameSettings.Fps == 120 ? 2 : 1), i => GameSettings.Fps = i == 0 ? 30 : (i == 2 ? 120 : 60), true);
                    Options("set.units", "set.units.sub", new[] { "unit.kmh", "unit.mph" }, GameSettings.Mph ? 1 : 0, i => GameSettings.Mph = i == 1);
                    Toggle("set.reflections", "set.reflections.sub", GameSettings.Reflections, v => GameSettings.Reflections = v);
                    Toggle("set.blur", "set.blur.sub", GameSettings.MotionBlur, v => GameSettings.MotionBlur = v);
                    Toggle("set.bloom", "set.bloom.sub", GameSettings.Bloom, v => GameSettings.Bloom = v);
                    Toggle("set.battery", "set.battery.sub", GameSettings.BatterySaver, v => { GameSettings.BatterySaver = v; if (v) GameSettings.Fps = 30; });
                    Options("set.shake", "set.shake.sub", new[] { "set.off", "set.low", "set.normal" }, GameSettings.CameraShake, i => GameSettings.CameraShake = i);
                    break;
                case 1:
                    Slider("set.vol.master", GameSettings.Master, v => GameSettings.Master = v);
                    Slider("set.vol.music", GameSettings.Music, v => GameSettings.Music = v);
                    Slider("set.vol.sfx", GameSettings.Sfx, v => GameSettings.Sfx = v);
                    Slider("set.vol.engine", GameSettings.Engine, v => GameSettings.Engine = v);
                    Slider("set.vol.ui", GameSettings.UiVol, v => GameSettings.UiVol = v);
                    Toggle("set.vibrate", "set.vibrate.sub", GameSettings.Vibrate, v => GameSettings.Vibrate = v);
                    Toggle("set.mutebg", "set.mutebg.sub", GameSettings.MuteInBackground, v => GameSettings.MuteInBackground = v);
                    break;
                case 2:
                    Info("set.ctrl.left", "set.ctrl.left.body");
                    Info("set.ctrl.right", "set.ctrl.right.body");
                    Info("set.ctrl.launch", "set.ctrl.launch.body");
                    Info("set.ctrl.shift", "set.ctrl.shift.body");
                    UI.Button(_body, "set.howto", Anc.TL, 0, _y + 10, 420, 70, UI.Btn.Gold, () => Popups.HowTo(), 24);
                    break;
                case 3:
                    {
                        var p = SaveSystem.P;
                        Info("set.acc.mode", "set.acc.mode.body");
                        var nm = UI.Label(_body, "Name", Anc.TL, 0, _y, 700, 50, UI.FBlack, 30, Color.white);
                        nm.text = Loc.T("set.acc.name", p.PlayerName);
                        UI.Button(_body, "set.acc.rename", Anc.TL, 720, _y - 4, 260, 56, UI.Btn.Dark, () => Popups.AskName(false, Refresh), 20);
                        _y += 66;
                        UI.Button(_body, "set.acc.export", Anc.TL, 0, _y, 420, 70, UI.Btn.Cyan, () =>
                        {
                            GUIUtility.systemCopyBuffer = SaveSystem.ExportCode();
                            UIRoot.I.Toast("set.acc.copied");
                        }, 22);
                        UI.Button(_body, "set.acc.import", Anc.TL, 440, _y, 420, 70, UI.Btn.Dark, () =>
                        {
                            UIRoot.I.Confirm("set.acc.import", Loc.T("set.acc.import_body"), "set.acc.import", () =>
                            {
                                bool ok = SaveSystem.ImportCode(GUIUtility.systemCopyBuffer);
                                UIRoot.I.Toast(ok ? "set.acc.imported" : "set.acc.import_fail");
                                Prog.Notify();
                                // yeni profildeki secili araci garaja yukle (eski profilin araci sahnede kalmasin)
                                if (ok) GameFlow.ReturnToGarage("settings", 3);
                            });
                        }, 22);
                        _y += 90;
                        UI.Button(_body, "set.acc.reset", Anc.TL, 0, _y, 420, 70, UI.Btn.Red, () =>
                        {
                            UIRoot.I.Confirm("set.acc.reset", Loc.T("set.acc.reset_body"), "set.acc.reset", () =>
                            {
                                SaveSystem.ResetProgress();
                                Prog.Notify();
                                GameFlow.ReturnToGarage("garage", "first");
                            }, UI.Btn.Red);
                        }, 22);
                        if (SaveSystem.CanUndoImport)
                            UI.Button(_body, "set.acc.undo", Anc.TL, 440, _y, 420, 70, UI.Btn.Dark, () =>
                            {
                                UIRoot.I.Confirm("set.acc.undo", Loc.T("set.acc.undo_body"), "set.acc.undo", () =>
                                {
                                    bool ok = SaveSystem.UndoImport();
                                    UIRoot.I.Toast(ok ? "set.acc.imported" : "err.generic");
                                    Prog.Notify();
                                    if (ok) GameFlow.ReturnToGarage("settings", 3);
                                });
                            }, 22);
                        break;
                    }
                default:
                    UI.Img(_body, "Logo", Anc.TL, 0, 0, 520, 260, Loc.Lang == "tr" ? "Brand/game_logo" : "Brand/game_logo_en");
                    UI.Label(_body, "By", Anc.TL, 560, 60, 650, 50, UI.FBlack, 36, Color.white).text = "by Lenstedreal";
                    UI.Label(_body, "V", Anc.TL, 560, 120, 650, 40, UI.FBold, 22, Pal.Grey).text = Loc.T("settings.version", Application.version);
                    UI.L(_body, "about.body", Anc.TL, 0, 280, 1220, 140, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
                    {
                        // yasal sayfalar: uc koyu kit dugmesi (tam ekran kaydirmali metin) + web adresi
                        string[] docs = { "privacy", "terms", "licenses" };
                        for (int i = 0; i < docs.Length; i++)
                        {
                            string d = docs[i];
                            UI.Button(_body, Legal.TitleKey(d), Anc.TL, i * 416, 440, 400, 72, UI.Btn.Dark, () => LegalPage.Show(d), 20, 10f);
                        }
                        var web = UI.Label(_body, "Web", Anc.TL, 0, 526, 760, 36, UI.FMed, 18, UIX.Gold);
                        web.text = "Web: lenstedreal.github.io/istanbulsokakyarislari";
                        UI.Hit(web.rectTransform, () => Legal.Open(Legal.IndexUrl));
                    }
                    UI.Label(_body, "U", Anc.TL, 0, 590, 1220, 40, UI.FBold, 20, Pal.Hex("8F98A8")).text = "Made with Unity®";
                    UI.L(_body, "about.fonts", Anc.TL, 0, 632, 1220, 60, UI.FMed, 17, Pal.Hex("8F98A8"), TextAnchor.UpperLeft);
                    break;
            }
        }

        void Row(string key, string sub, float h = 76f)
        {
            UI.L(_body, key, Anc.TL, 0, _y + 4, 520, 36, UI.FXB, 22, Color.white, TextAnchor.MiddleLeft, true);
            if (sub != null) UI.L(_body, sub, Anc.TL, 0, _y + 38, 560, 28, UI.FMed, 15, Pal.Hex("8F98A8"), TextAnchor.MiddleLeft);
            UI.Box(_body, "Line", Anc.TL, 0, _y + h - 2, 1240, 1, new Color(1, 1, 1, 0.08f));
        }

        void Options(string key, string sub, string[] labels, int sel, System.Action<int> set, bool literal = false, string[] icons = null)
        {
            Row(key, sub);
            float w = Mathf.Min(150f, 640f / labels.Length);
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                bool lit = literal || !Loc.Has(labels[i]);
                var b = UI.Button(_body, lit ? "" : labels[i], Anc.TR, (labels.Length - 1 - i) * (w + 8), _y + 12, w, 50, i == sel ? UI.Btn.TabOn : UI.Btn.Tab, () => { set(k); GameSettings.Apply(); GameSettings.Save(); Refresh(); }, 17, 8f);
                bool ic = icons != null && i < icons.Length && UI.Sprite(icons[i]) != null;
                if (ic) UI.Img(b.transform, "Flag", Anc.ML, 10, 0, 51, 34, icons[i], false);   // bayrak
                if (lit) UI.Label(b.transform, "Label", ic ? Anc.MR : Anc.C, ic ? 8 : 0, 0, ic ? w - 70 : w - 10, 46, UI.FXB, 18, Color.white, TextAnchor.MiddleCenter).text = labels[i];
            }
            _y += 76f;
        }

        void Toggle(string key, string sub, bool on, System.Action<bool> set)
        {
            Row(key, sub);
            var sw = UI.Box(_body, "Sw", Anc.TR, 0, _y + 18, 90, 42, on ? Pal.Green : new Color(1, 1, 1, 0.15f));
            sw.Circle = false; sw.Chamfer = 0f; sw.ChamferAll = false;
            var knob = UI.Box(sw.transform, "K", on ? Anc.MR : Anc.ML, 4, 0, 34, 34, on ? Color.white : Pal.Grey);
            knob.Circle = true;
            bool cur = on;
            UI.Hit(sw.rectTransform, () => { set(!cur); GameSettings.Apply(); GameSettings.Save(); Refresh(); });
            _y += 76f;
        }

        void Slider(string key, float v, System.Action<float> set)
        {
            Row(key, null, 90f);
            var rt = UI.Place(UI.Rect(_body, "Slider"), Anc.TR, 90, _y + 30, 620, 34);
            var s = rt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var bg = UI.Box(rt, "Bg", Anc.ML, 0, 0, 620, 10, new Color(1, 1, 1, 0.14f));
            bg.raycastTarget = true;   // cubuga dokununca da deger degissin (yalniz tutamac degil)
            bg.rectTransform.anchorMin = new Vector2(0, 0.5f); bg.rectTransform.anchorMax = new Vector2(1, 0.5f); bg.rectTransform.sizeDelta = new Vector2(0, 10);
            var fillArea = UI.Rect(rt, "FillArea"); UI.Stretch(fillArea, 0, 12, 0, 12);
            var fill = UI.Box(fillArea, "Fill", Anc.ML, 0, 0, 10, 10, Pal.Red2);
            fill.SetGradient(Pal.Gold, Pal.Red2);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = UI.Rect(rt, "HandleArea"); UI.Stretch(handleArea, 14, 0, 14, 0);
            var handle = UI.Box(handleArea, "Handle", Anc.C, 0, 0, 32, 32, Color.white);
            handle.Circle = true; handle.raycastTarget = true;
            handle.rectTransform.anchorMin = new Vector2(0, 0.5f); handle.rectTransform.anchorMax = new Vector2(0, 0.5f);
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0f; s.maxValue = 1f;
            s.value = v;
            var val = UI.Label(_body, "V", Anc.TR, 0, _y + 22, 70, 50, UI.FBlack, 24, Color.white, TextAnchor.MiddleRight);
            val.text = Mathf.RoundToInt(v * 100f).ToString();
            // surukleme sirasinda yalniz ses uygulanir (kalite ayarlari her karede yeniden kurulmaz); kayit OnHide'da
            s.onValueChanged.AddListener(x => { set(x); val.text = Mathf.RoundToInt(x * 100f).ToString(); GameSettings.ApplyAudio(); });
            _y += 90f;
        }

        void Info(string key, string body)
        {
            UI.L(_body, key, Anc.TL, 0, _y, 1240, 36, UI.FXB, 22, Pal.Gold2, TextAnchor.MiddleLeft, true);
            UI.L(_body, body, Anc.TL, 0, _y + 38, 1240, 92, UI.FBold, 20, Pal.Grey, TextAnchor.UpperLeft);
            _y += 140f;
        }
    }

    public sealed class ScreenProfile : UIScreen
    {
        int _tab;
        readonly List<Button> _tabs = new List<Button>();
        RectTransform _body;
        protected override void Build()
        {
            string[] t = { "profile.tab0", "profile.tab1", "profile.tab2", "profile.tab3", "profile.tab4", "profile.tab5" };
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(Root, t[i], Anc.TL, 60 + i * 302, 112, 294, 62, UI.Btn.Tab, () => { _tab = k; Refresh(); }, 19));
                UIX.ButtonIcon(_tabs[i], ProfIcons[i]);
            }
            var pn = UIX.GlassPanel(Root, "Body", Anc.TL, 60, 192, 1800, 860);
            _body = UI.Stretch(UI.Rect(pn.transform, "Content"));   // temizlenen icerik kabi (cerceve korunur)
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }

        static readonly string[] ProfIcons = { "profil", "gunluk_odul", "kupa", "onay", "paylas", "kronometre" };

        public override void OnShow(object arg)
        {
            if (arg is int) _tab = Mathf.Clamp((int)arg, 0, 5);
            Stage.I.EnterGarage(); Stage.I.HideGarageCar(true);
            Refresh();
        }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            var p = SaveSystem.P;
            switch (_tab)
            {
                case 0:
                    {
                        UI.Label(_body, "N", Anc.TL, 34, 26, 900, 60, UI.FBlack, 44, UIX.Snow).text = p.PlayerName;
                        // lig ve VIP rozetleri (Badges/lig_N, Badges/vip_N) varsa sagda
                        float bx = 40;
                        string lgb = UIX.LeaguePath(Prog.League(p));
                        if (UIX.Has(lgb)) { UI.Img(_body, "LgBadge", Anc.TR, bx, 22, 110, 110, lgb); bx += 124; }
                        string vpb = UIX.VipPath(Prog.VipLevel(p));
                        if (vpb != null && UIX.Has(vpb)) UI.Img(_body, "VipBadge", Anc.TR, bx, 22, 110, 110, vpb);
                        UI.Label(_body, "L", Anc.TL, 34, 86, 900, 40, UI.FXB, 24, Pal.Gold2).text = Loc.T("profile.level", p.Level) + " · " + Loc.T("rank.short", Prog.VipLevel(p)) + " · " + Loc.T("league." + Prog.League(p));
                        string[] k = { "profile.races", "profile.wins", "profile.winrate", "profile.perfect_launch", "profile.perfect_shift", "profile.best400", "profile.best800", "profile.cars", "profile.earned" };
                        string[] v =
                        {
                            p.Races.ToString(), p.Wins.ToString(), p.Races > 0 ? Loc.T("fmt.pct", Mathf.RoundToInt(p.Wins * 100f / p.Races)) : "-",
                            p.PerfectLaunches.ToString(), p.PerfectShifts.ToString(),
                            p.BestTimeSec > 0f ? Loc.Sec(p.BestTimeSec, 3) + " " + Loc.T("unit.sec") : "-",
                            p.BestTime800 > 0f ? Loc.Sec(p.BestTime800, 3) + " " + Loc.T("unit.sec") : "-",
                            p.Cars.Count + " / " + VehicleCatalog.All.Length, Loc.Money(p.TotalEarned)
                        };
                        for (int i = 0; i < k.Length; i++)
                        {
                            var c = UIX.GlassRow(_body, "S" + i, Anc.TL, 34 + (i % 3) * 580, 160 + (i / 3) * 150, 560, 130, Pal.A(UIX.Crimson, 0.85f), 0.55f);
                            UI.L(c.transform, k[i], Anc.TL, 22, 14, 520, 34, UI.FBold, 19, Pal.Grey, TextAnchor.MiddleLeft, true);
                            UI.Label(c.transform, "V", Anc.BL, 22, 14, 520, 60, UI.FBlack, 40, Color.white).text = v[i];
                        }
                        break;
                    }
                case 1:
                    {
                        UI.L(_body, "profile.rewards_hint", Anc.TL, 34, 26, 1700, 40, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleLeft);
                        for (int d = 1; d <= 7; d++)
                        {
                            var r = Prog.DailyRewardFor(d);
                            bool got = p.DailyStreak >= d && p.LastDailyDay >= SaveSystem.Today - 1;
                            var c = UI.Box(_body, "D" + d, Anc.TL, 34 + (d - 1) * 250, 90, 236, 300, got ? Pal.A(Pal.Green, 0.12f) : new Color(1, 1, 1, 0.04f), 0f, 14f);
                            c.Border = d == 7 ? 2f : 1f; c.BorderColor = d == 7 ? Pal.Gold : new Color(1, 1, 1, 0.12f);
                            UI.Label(c.transform, "Day", Anc.TC, 0, 14, 220, 40, UI.FBlack, 24, Color.white, TextAnchor.MiddleCenter).text = Loc.T("daily.day", d);
                            UIX.Badge(c.transform, "I", Anc.TC, 0, 64, 120, 110, UIX.DailyPath(d), d == 7 ? UIX.Icon("sandik", "Icons/icon_sandik") : UIX.Icon("nakit", "Icons/icon_nakit_deste"));
                            UI.Label(c.transform, "R", Anc.BC, 0, 20, 220, 90, UI.FXB, 18, got ? Pal.Green : Pal.Gold2, TextAnchor.MiddleCenter).text = r.Describe();
                        }
                        UI.L(_body, "profile.crates_won", Anc.TL, 34, 420, 1700, 40, UI.FXB, 22, Pal.Grey, TextAnchor.MiddleLeft);
                        UI.Label(_body, "C", Anc.TL, 34, 466, 1700, 60, UI.FBlack, 30, Color.white).text = Loc.T("profile.crates_line", p.Crates[0], p.Crates[1], p.Crates[2], p.Crates_Opened);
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
                            var r = UIX.GlassRow(list, "A" + i, Anc.TL, 0, i * 104, 1740, 94, claimed ? Pal.Green : (val >= a.Target ? UIX.Gold : Pal.Grey2), 0.6f);
                            // basarim rozeti (Badges/basarim_XX), yoksa kupa ikonu
                            var ab = UIX.Badge(r.transform, "Badge", Anc.ML, 18, 0, 76, 76, UIX.AchievementPath(i), UIX.Icon("kupa", "Icons/icon_kupa"));
                            if (!claimed && val < a.Target) ab.color = new Color(ab.color.r * 0.55f, ab.color.g * 0.55f, ab.color.b * 0.6f, ab.color.a);
                            UI.L(r.transform, a.Key, Anc.TL, 110, 10, 820, 40, UI.FXB, 24, UIX.Snow, TextAnchor.MiddleLeft);
                            var bg = UI.Box(r.transform, "Bg", Anc.BL, 110, 16, 560, 12, new Color(1, 1, 1, 0.12f));
                            UI.Box(bg.transform, "F", Anc.ML, 0, 0, 560f * val / Mathf.Max(1, a.Target), 12, val >= a.Target ? Pal.Green : UIX.Gold);
                            UI.Label(r.transform, "N", Anc.BL, 686, 8, 200, 30, UI.FXB, 18, Pal.Grey).text = val + " / " + a.Target;
                            UI.Label(r.transform, "Rw", Anc.MR, 290, 0, 400, 80, UI.FXB, 20, Pal.Green, TextAnchor.MiddleRight).text = new Reward { Cash = a.Cash, Gold = a.Gold }.Describe();
                            var aa = a;
                            if (claimed) UI.L(r.transform, "common.claimed", Anc.MR, 30, 0, 230, 70, UI.FXB, 22, Pal.Green, TextAnchor.MiddleRight, true);
                            else
                            {
                                var b = UI.Button(r.transform, "common.claim", Anc.MR, 24, 0, 230, 66, UI.Btn.Gold, () => { if (Prog.ClaimAch(aa)) AudioSynth.I.Play(Sfx.Cash); }, 24);
                                b.interactable = val >= a.Target;
                            }
                        }
                        list.sizeDelta = new Vector2(0, Prog.Achievements.Length * 104 + 20);
                        break;
                    }
                case 3:
                    {
                        var tasks = Prog.TodayTasks();
                        UI.L(_body, "tasks.title", Anc.TL, 34, 22, 900, 56, UI.FBlack, 36, Color.white, TextAnchor.MiddleLeft, true);
                        var reset = UI.Label(_body, "Reset", Anc.TR, 34, 30, 600, 40, UI.FXB, 20, Pal.Grey, TextAnchor.MiddleRight);
                        var now = System.DateTime.Now;
                        var left = now.Date.AddDays(1) - now;
                        reset.text = Loc.T("tasks.reset", string.Format("{0:00}:{1:00}:{2:00}", (int)left.TotalHours, left.Minutes, left.Seconds));
                        for (int i = 0; i < 5; i++)
                        {
                            var t = tasks[i];
                            int prog = p.DailyProgress[i];
                            bool done = prog >= t.Target, claimed = p.DailyClaimed[i];
                            var r = UIX.GlassRow(_body, "T" + i, Anc.TL, 34, 96 + i * 146, 1730, 130, UIX.Gold, 0.6f);
                            r.LeftStripe = true; r.StripeColor = done ? Pal.Green : Pal.Gold; r.StripeWidth = 6f;
                            UI.L(r.transform, t.Key, Anc.TL, 30, 18, 860, 44, UI.FXB, 26, Color.white, TextAnchor.MiddleLeft);
                            var bg = UI.Box(r.transform, "Bg", Anc.BL, 30, 30, 700, 12, new Color(1, 1, 1, 0.12f));
                            UI.Box(bg.transform, "F", Anc.ML, 0, 0, 700f * Mathf.Min(prog, t.Target) / t.Target, 12, done ? Pal.Green : Pal.Gold);
                            UI.Label(r.transform, "N", Anc.BL, 750, 20, 200, 34, UI.FXB, 20, Color.white).text = Mathf.Min(prog, t.Target) + " / " + t.Target;
                            var rw = new Reward { Cash = t.Cash, Gold = t.Gold, Crate = t.Crate };
                            UI.Label(r.transform, "Rw", Anc.MR, 300, 0, 500, 100, UI.FXB, 22, Pal.Gold2, TextAnchor.MiddleRight).text = rw.Describe();
                            int k = i;
                            if (claimed) UI.L(r.transform, "common.claimed", Anc.MR, 30, 0, 240, 80, UI.FXB, 24, Pal.Green, TextAnchor.MiddleRight, true);
                            else
                            {
                                var b = UI.Button(r.transform, "common.claim", Anc.MR, 24, 0, 240, 70, UI.Btn.Gold, () => { if (Prog.ClaimTask(k)) AudioSynth.I.Play(Sfx.Cash); }, 26);
                                b.interactable = done;
                            }
                        }
                        break;
                    }
                case 4:
                    UI.L(_body, "social.title", Anc.TL, 34, 26, 1600, 56, UI.FBlack, 36, Color.white, TextAnchor.MiddleLeft, true);
                    UI.L(_body, "social.body", Anc.TL, 34, 100, 1600, 200, UI.FBold, 24, Pal.Grey, TextAnchor.UpperLeft);
                    UI.Button(_body, "social.share", Anc.TL, 34, 320, 460, 80, UI.Btn.Cyan, () =>
                    {
                        GUIUtility.systemCopyBuffer = Loc.T("social.share_text", p.PlayerName, p.Wins, p.BestTimeSec > 0 ? Loc.Sec(p.BestTimeSec, 3) : "-");
                        UIRoot.I.Toast("set.acc.copied");
                    }, 24);
                    break;
                default:
                    {
                        if (p.History.Count == 0) { UI.L(_body, "history.empty", Anc.TL, 34, 30, 1600, 60, UI.FXB, 26, Pal.Grey, TextAnchor.MiddleLeft); break; }
                        ScrollRect sr;
                        var list = UI.VScroll(_body, "H", Anc.TL, 20, 20, 1760, 820, out sr);
                        for (int i = 0; i < p.History.Count; i++)
                        {
                            var h = p.History[i];
                            var r = UIX.GlassRow(list, "H" + i, Anc.TL, 0, i * 84, 1740, 76, Pal.Grey2, i % 2 == 0 ? 0.6f : 0.4f);
                            r.LeftStripe = true; r.StripeColor = h.Won ? Pal.Green : Pal.Red2;
                            UI.Label(r.transform, "R", Anc.ML, 24, 0, 220, 70, UI.FBlack, 24, h.Won ? Pal.Green : Pal.Red2).text = Loc.T(h.Won ? "res.won" : "res.lost");
                            var htr = Tracks.Get(h.Track);
                            UI.Label(r.transform, "T", Anc.ML, 250, 0, 380, 70, UI.FXB, 20, Color.white).text = htr != null ? Loc.T(htr.NameKey) : "-";
                            var car = VehicleCatalog.Get(h.CarId);
                            UI.Label(r.transform, "C", Anc.ML, 640, 0, 400, 70, UI.FBold, 20, Pal.Grey).text = (car != null ? car.Name : "") + " vs " + h.Rival;
                            UI.Label(r.transform, "S", Anc.ML, 1060, 0, 300, 70, UI.FBlack, 22, Color.white).text = h.Time > 0 && h.Time < 900 ? Loc.Sec(h.Time, 3) + " " + Loc.T("unit.sec") : "-";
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
        protected override void Build()
        {
            UI.L(Root, "pass.title", Anc.TL, 40, 104, 900, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            _head = UI.Label(Root, "Head", Anc.TR, 40, 112, 1200, 50, UI.FXB, 22, Pal.Gold2, TextAnchor.MiddleRight);
            UI.L(Root, "pass.sub", Anc.TL, 40, 166, 1600, 40, UI.FBold, 20, Pal.Grey, TextAnchor.MiddleLeft);
            ScrollRect sr;
            _strip = UI.HScroll(Root, "Strip", Anc.TL, 40, 230, 1840, 640, out sr);
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }
        public override void OnShow(object arg) { Stage.I.EnterGarage(); Stage.I.HideGarageCar(true); Prog.RollSeason(); Refresh(); }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            UI.Clear(_strip);
            var p = SaveSystem.P;
            int reached = Prog.PassTierReached();
            long xp = Prog.SeasonXp();
            _head.text = Loc.T("pass.season", p.SeasonNo, Prog.SeasonDaysLeft()) + "   " + Loc.T("pass.head", reached, Prog.PassTiers, Loc.Money(xp % Prog.PassXpPerTier), Loc.Money(Prog.PassXpPerTier));
            for (int i = 1; i <= Prog.PassTiers; i++)
            {
                int tier = i;
                var r = Prog.PassReward(i);
                bool claimed = i <= p.PassClaimed, can = i == p.PassClaimed + 1 && i <= reached;
                var c = UIX.GlassPanel(_strip, "P" + i, Anc.TL, (i - 1) * 236, 0, 222, 620, true, i <= reached ? 0.98f : 0.75f);
                c.rectTransform.anchorMin = new Vector2(0, 1); c.rectTransform.anchorMax = new Vector2(0, 1);
                if (can) UIX.Highlight(c, 3f, UIX.Gold);
                else if (claimed) UIX.Highlight(c, 1.5f, Pal.Green);
                UI.Label(c.transform, "N", Anc.TC, 0, 20, 180, 60, UI.FBlack, 44, i <= reached ? UIX.Gold : Pal.Grey2, TextAnchor.MiddleCenter).text = i.ToString();
                string icon = r.Crate >= 0 ? UIX.First(UIX.CratePath(r.Crate), UIX.Icon("sandik", "Icons/icon_sandik"))
                    : (r.ProCard >= 0 ? UIX.First(UIX.PartIcon(r.ProCard), "Icons/icon_disli")
                    : (r.Gold > 0 ? UIX.Icon("altin", "Icons/icon_altin_kulce") : UIX.Icon("nakit", "Icons/icon_nakit_deste")));
                UI.Img(c.transform, "I", Anc.TC, 0, 110, 150, 150, icon);
                UI.Label(c.transform, "R", Anc.TC, 0, 290, 180, 160, UI.FXB, 19, UIX.Snow, TextAnchor.UpperCenter).text = r.Describe();
                if (claimed) UI.L(c.transform, "common.claimed", Anc.BC, 0, 34, 180, 60, UI.FXB, 22, Pal.Green, TextAnchor.MiddleCenter, true);
                else
                {
                    var b = UI.Button(c.transform, "common.claim", Anc.BC, 0, 30, 170, 62, can ? UI.Btn.Gold : UI.Btn.Dark, () => { if (Prog.ClaimPass(tier)) AudioSynth.I.Play(Sfx.Cash); }, 22);
                    b.interactable = can;
                }
            }
            _strip.sizeDelta = new Vector2(Prog.PassTiers * 236f, 0);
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
                var c = UI.Box(p, "D" + d, Anc.TL, 34 + (d - 1) * 206, 110, 194, 330, today ? Pal.A(Pal.Gold, 0.15f) : (got ? Pal.A(Pal.Green, 0.1f) : new Color(1, 1, 1, 0.04f)), 0f, 14f);
                c.Border = today ? 3f : 1f; c.BorderColor = today ? UIX.Gold : Pal.A(UIX.Crimson, 0.35f);
                UI.Label(c.transform, "D", Anc.TC, 0, 12, 180, 40, UI.FBlack, 24, Color.white, TextAnchor.MiddleCenter).text = Loc.T("daily.day", d);
                UIX.Badge(c.transform, "I", Anc.TC, 0, 60, 120, 120, UIX.DailyPath(d), d == 7 ? UIX.Icon("sandik", "Icons/icon_sandik") : UIX.Icon("nakit", "Icons/icon_nakit_deste"));
                UI.Label(c.transform, "R", Anc.BC, 0, 20, 180, 120, UI.FXB, 17, got ? Pal.Green : Pal.Gold2, TextAnchor.MiddleCenter).text = r.Describe();
            }
            var b = UI.Button(p, avail ? "daily.claim" : "daily.come_back", Anc.BC, 0, 40, 460, 90, avail ? UI.Btn.Gold : UI.Btn.Dark, () =>
            {
                var r = Prog.ClaimDaily();
                UIRoot.I.ClosePopup(h);
                if (r != null) { AudioSynth.I.Play(Sfx.Cash); UIRoot.I.ToastAchievement(Loc.T("daily.claimed") + "  " + r.Describe()); }
            }, 32);
        }

        public static void Bonus()
        {
            GameObject h;
            var p = UIRoot.I.Popup(900, 500, "bonus.title", out h);
            long rem = Prog.BonusRemainingMs();
            UI.Img(p, "I", Anc.TC, 0, 100, 160, 140, UIX.Icon("hediye", "Icons/icon_hediye_kutusu"));
            UI.Label(p, "A", Anc.TC, 0, 250, 800, 60, UI.FBlack, 44, Pal.Green, TextAnchor.MiddleCenter).text = "+" + Loc.T("cur.cash.n", Loc.Money(Prog.BonusAmount()));
            UI.L(p, "bonus.body", Anc.TC, 0, 310, 800, 50, UI.FBold, 20, Pal.Grey, TextAnchor.MiddleCenter);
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
                var r = UI.Box(p, "M" + i, Anc.TL, 34, 100 + i * 190, 1232, 172, new Color(1, 1, 1, read ? 0.02f : 0.05f), 0f, 12f);
                r.LeftStripe = true; r.StripeColor = read ? Pal.Grey2 : Pal.Red2;
                UI.Img(r.transform, "I", Anc.ML, 20, 0, 90, 90, UIX.Icon("posta", "Icons/icon_zarf"));
                UI.L(r.transform, Prog.Inbox[i] + ".title", Anc.TL, 130, 14, 760, 44, UI.FBlack, 26, Color.white, TextAnchor.MiddleLeft);
                UI.L(r.transform, Prog.Inbox[i] + ".body", Anc.TL, 130, 60, 800, 100, UI.FBold, 18, Pal.Grey, TextAnchor.UpperLeft);
                UI.Label(r.transform, "Rw", Anc.TR, 24, 18, 300, 40, UI.FXB, 18, Pal.Gold2, TextAnchor.MiddleRight).text = Prog.InboxReward(i).Describe();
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
            UI.Label(p, "R", Anc.TC, 0, 380, 820, 90, UI.FBlack, 30, Pal.Gold2, TextAnchor.MiddleCenter).text = r.Describe();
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
                var c = UI.Box(p, "S" + i, Anc.TL, 34 + i * 360, 110, 344, 480, new Color(1, 1, 1, 0.04f), 0f, 14f);
                c.Border = 1f; c.BorderColor = new Color(1, 1, 1, 0.12f);
                var n = UI.Box(c.transform, "N", Anc.TL, 18, 18, 56, 56, i < 2 ? Pal.Red2 : Pal.Gold);
                n.Circle = true;
                UI.Label(n.transform, "T", Anc.C, 0, 0, 56, 56, UI.FBlack, 28, i < 2 ? Color.white : Pal.Ink, TextAnchor.MiddleCenter).text = (i + 1).ToString();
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
            box.Border = 2f; box.BorderColor = UIX.Gold;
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
                        Para(content, b.Text, UI.FBlack, 28, UIX.Gold);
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
