// LR / Istanbul Sokak Yarislari - DUKKAN (kutular/teklifler/araclar), LIGLER, AYARLAR (5 sekme),
// PROFIL (6 sekme), SEZON KARTI ve acilir pencereler (gunluk odul, gelen kutusu, bonus, kutu acma, nasil oynanir).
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
                    var c = UI.Box(_body, "C" + i, Anc.TL, i * 620, 0, 600, 760, Color.white, 0f, 22f);
                    c.SetGradient(Pal.A(glow[i] * 0.35f, 0.95f), Pal.Hex("0C0F15", 0.95f));
                    c.Border = 2f; c.BorderColor = Pal.A(glow[i], 0.8f);
                    UI.L(c.transform, "crate." + i, Anc.TC, 0, 30, 560, 60, UI.FBlack, 40, glow[i], TextAnchor.MiddleCenter, true);
                    UI.Img(c.transform, "I", Anc.TC, 0, 100, 300, 300, "Icons/icon_sandik");
                    UI.L(c.transform, "crate.contents." + i, Anc.TC, 0, 420, 520, 150, UI.FBold, 22, Pal.Grey, TextAnchor.UpperCenter);
                    var own = UI.Label(c.transform, "Own", Anc.BC, 0, 130, 520, 40, UI.FXB, 22, Color.white, TextAnchor.MiddleCenter);
                    own.text = Loc.T("crate.owned", p.Crates[i]);
                    string price = Prog.CrateCash[i] > 0 ? "₺ " + Loc.Money(Prog.CrateCash[i]) : Loc.T("cur.gold.n", Prog.CrateGold[i]);
                    var buy = UI.Button(c.transform, "", Anc.BL, 26, 30, 260, 80, UI.Btn.Gold, () =>
                    {
                        var r = Prog.BuyCrate(k);
                        if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Cash); Refresh(); } else UIRoot.I.TxError(r);
                    }, 0);
                    var bl = UI.Label(buy.transform, "Label", Anc.C, 0, 0, 230, 70, UI.FBlack, 26, Pal.Hex("140D00"), TextAnchor.MiddleCenter);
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
                    var c = UI.Box(_body, "O" + i, Anc.TL, i * 620, 0, 600, 520, Color.white, 0f, 22f);
                    c.SetGradient(Pal.Hex("16301F", 0.95f), Pal.Hex("0C0F15", 0.95f));
                    c.Border = 2f; c.BorderColor = Pal.A(Pal.Green, 0.6f);
                    UI.Img(c.transform, "I", Anc.TC, 0, 40, 240, 200, "Icons/icon_nakit_deste");
                    UI.Label(c.transform, "Cash", Anc.TC, 0, 260, 560, 80, UI.FBlack, 56, Pal.Green, TextAnchor.MiddleCenter).text = "₺ " + Loc.Money(Prog.OfferCash[i]);
                    UI.L(c.transform, "offer.tag." + i, Anc.TC, 0, 344, 560, 40, UI.FXB, 22, Pal.Gold2, TextAnchor.MiddleCenter, true);
                    var b = UI.Button(c.transform, "", Anc.BC, 0, 30, 360, 84, UI.Btn.Gold, () =>
                    {
                        var r = Prog.BuyOffer(k);
                        if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Cash); UIRoot.I.Toast("offer.done"); } else UIRoot.I.TxError(r);
                    }, 0);
                    UI.Label(b.transform, "Label", Anc.C, 0, 0, 330, 76, UI.FBlack, 30, Pal.Hex("140D00"), TextAnchor.MiddleCenter).text = Loc.T("cur.gold.n", Prog.OfferGold[i]);
                }
                var note = UI.L(_body, "offer.note", Anc.TL, 0, 560, 1840, 120, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
            }
            else
            {
                UI.L(_body, "shop.cars_hint", Anc.TL, 0, 0, 1200, 50, UI.FXB, 24, Pal.Grey, TextAnchor.MiddleLeft);
                int n = 0;
                foreach (var c in VehicleCatalog.All)
                {
                    if (p.Find(c.Id) != null) continue;
                    var cc = c;
                    var card = UI.Box(_body, "C", Anc.TL, (n % 5) * 368, 70 + (n / 5) * 290, 352, 274, Pal.Hex("10131B", 0.95f), 0f, 14f);
                    card.Border = 1.5f; card.BorderColor = Pal.A(Pal.ClassColor(c.Class), 0.6f);
                    UI.Img(card.transform, "I", Anc.TC, 0, 8, 340, 170, UI.CarSprite(c.Id));
                    UI.Label(card.transform, "N", Anc.TL, 14, 182, 270, 36, UI.FXB, 20, Color.white).text = c.Name;
                    UI.ClassBadge(card.transform, Anc.TR, 12, 182, 34, c.Class);
                    UI.Label(card.transform, "P", Anc.BL, 14, 18, 200, 40, UI.FBlack, 22, Pal.Gold2).text = ScreenGarage.PriceText(c);
                    UI.Button(card.transform, "garage.view", Anc.BR, 12, 14, 130, 48, UI.Btn.Dark, () => UIRoot.I.Go("garage", cc.Id), 18, 10f);
                    n++;
                    if (n >= 10) break;
                }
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
            UI.L(Root, "league.offline", Anc.TR, 40, 112, 900, 50, UI.FXB, 20, Pal.Cyan, TextAnchor.MiddleRight, true);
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
            var left = UI.Panel(_body, "Lg", Anc.TL, 0, 0, 560, 780, true);
            for (int i = 0; i < 6; i++)
            {
                var r = UI.Box(left.transform, "L" + i, Anc.TL, 20, 20 + (5 - i) * 120, 520, 108, i == lg ? Pal.A(LCol[i], 0.18f) : new Color(1, 1, 1, 0.03f), 0f, 12f);
                r.Border = i == lg ? 2f : 1f; r.BorderColor = i == lg ? LCol[i] : new Color(1, 1, 1, 0.1f);
                UI.L(r.transform, LNames[i], Anc.ML, 24, 0, 300, 90, UI.FBlack, 30, LCol[i], TextAnchor.MiddleLeft, true);
                UI.Label(r.transform, "W", Anc.MR, 24, 0, 220, 90, UI.FXB, 20, Pal.Grey, TextAnchor.MiddleRight).text = Loc.T("league.wins", Prog.LeagueWins[i]);
            }
            var right = UI.Panel(_body, "Board", Anc.TR, 0, 0, 1260, 780);
            UI.L(right.transform, "league.board", Anc.TL, 26, 18, 800, 44, UI.FXB, 24, Pal.Gold, TextAnchor.MiddleLeft, true);
            // cevrimdisi siralama: sabit tohumlu yapay zeka sureleri + oyuncunun en iyisi
            var t = Tracks.All[_track];
            var rng = new System.Random(_track * 977 + 13);
            var rows = new List<KeyValuePair<float, string>>();
            string[] names = { "Boğaz Hükümdarı", "Levent Patronu", "Galata Efsanesi", "Sarıyer Kaptanı", "Rüzgar Deniz", "Bebek Prensi", "Ortaköy Tilkisi", "Tufan Selim", "Kas Murat", "Beykoz Kurdu", "Üsküdar Gölgesi", "Sahil Hayaleti" };
            for (int i = 0; i < names.Length; i++) rows.Add(new KeyValuePair<float, string>(8.6f + i * 0.34f + (float)rng.NextDouble() * 0.3f + (1f - t.Grip) * 1.2f, names[i]));
            if (p.BestTimeSec > 0f) rows.Add(new KeyValuePair<float, string>(p.BestTimeSec, "\u0001" + p.PlayerName));
            rows.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < Mathf.Min(10, rows.Count); i++)
            {
                bool me = rows[i].Value.StartsWith("\u0001");
                var r = UI.Box(right.transform, "R" + i, Anc.TL, 20, 76 + i * 68, 1220, 62, me ? new Color(1f, 0.14f, 0.22f, 0.18f) : new Color(1, 1, 1, i % 2 == 0 ? 0.04f : 0.015f));
                UI.Label(r.transform, "N", Anc.ML, 20, 0, 70, 60, UI.FBlack, 26, i < 3 ? Pal.Gold : Color.white).text = (i + 1) + ".";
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
            var pn = UI.Panel(Root, "Panel", Anc.TL, 120, 120, 1680, 920, true);
            UI.L(pn.transform, "settings.title", Anc.TL, 30, 24, 600, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleLeft, true);
            string[] t = { "settings.game", "settings.sound", "settings.controls", "settings.account", "settings.about" };
            for (int i = 0; i < t.Length; i++)
            {
                int k = i;
                _tabs.Add(UI.Button(pn.transform, t[i], Anc.TL, 30, 110 + i * 76, 330, 64, UI.Btn.Tab, () => { _tab = k; Refresh(); }, 20, 10f));
            }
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

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            UI.Clear(_body);
            _y = 0;
            switch (_tab)
            {
                case 0:
                    Options("set.language", "set.language.sub", new[] { "TR", "EN", "DE", "ES" }, System.Array.IndexOf(Loc.Languages, GameSettings.Language), i => { GameSettings.Language = Loc.Languages[i]; Loc.SetLanguage(GameSettings.Language); }, true);
                    Options("set.quality", "set.quality.sub", new[] { "set.q0", "set.q1", "set.q2", "set.q3" }, GameSettings.QualityLevel, i => GameSettings.QualityLevel = i);
                    Options("set.fps", "set.fps.sub", new[] { "30", "60", "120" }, GameSettings.Fps == 30 ? 0 : (GameSettings.Fps == 120 ? 2 : 1), i => GameSettings.Fps = i == 0 ? 30 : (i == 2 ? 120 : 60), true);
                    Options("set.units", "set.units.sub", new[] { "unit.kmh", "unit.mph" }, GameSettings.Mph ? 1 : 0, i => GameSettings.Mph = i == 1);
                    Toggle("set.reflections", "set.reflections.sub", GameSettings.Reflections, v => GameSettings.Reflections = v);
                    Toggle("set.blur", "set.blur.sub", GameSettings.MotionBlur, v => GameSettings.MotionBlur = v);
                    Toggle("set.bloom", "set.bloom.sub", GameSettings.Bloom, v => GameSettings.Bloom = v);
                    Toggle("set.battery", "set.battery.sub", GameSettings.BatterySaver, v => { GameSettings.BatterySaver = v; if (v) GameSettings.Fps = 30; });
                    Options("set.uiscale", "set.uiscale.sub", new[] { "%90", "%100", "%110" }, GameSettings.UiScale, i => GameSettings.UiScale = i, true);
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
                        _y += 60;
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
                        break;
                    }
                default:
                    UI.Img(_body, "Logo", Anc.TL, 0, 0, 520, 260, "Brand/game_logo");
                    UI.Label(_body, "By", Anc.TL, 560, 60, 650, 50, UI.FBlack, 36, Color.white).text = "by Lenstedreal";
                    UI.Label(_body, "V", Anc.TL, 560, 120, 650, 40, UI.FBold, 22, Pal.Grey).text = Loc.T("settings.version", Application.version);
                    UI.L(_body, "about.body", Anc.TL, 0, 290, 1220, 300, UI.FBold, 22, Pal.Grey, TextAnchor.UpperLeft);
                    UI.Label(_body, "U", Anc.TL, 0, 610, 1220, 40, UI.FBold, 20, Pal.Hex("8F98A8")).text = "Made with Unity®";
                    UI.L(_body, "about.fonts", Anc.TL, 0, 650, 1220, 60, UI.FMed, 17, Pal.Hex("8F98A8"), TextAnchor.UpperLeft);
                    break;
            }
        }

        void Row(string key, string sub, float h = 76f)
        {
            UI.L(_body, key, Anc.TL, 0, _y + 4, 520, 36, UI.FXB, 22, Color.white, TextAnchor.MiddleLeft, true);
            if (sub != null) UI.L(_body, sub, Anc.TL, 0, _y + 38, 560, 28, UI.FMed, 15, Pal.Hex("8F98A8"), TextAnchor.MiddleLeft);
            UI.Box(_body, "Line", Anc.TL, 0, _y + h - 2, 1240, 1, new Color(1, 1, 1, 0.08f));
        }

        void Options(string key, string sub, string[] labels, int sel, System.Action<int> set, bool literal = false)
        {
            Row(key, sub);
            float w = Mathf.Min(150f, 640f / labels.Length);
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                bool lit = literal || !Loc.Has(labels[i]);
                var b = UI.Button(_body, lit ? "" : labels[i], Anc.TR, (labels.Length - 1 - i) * (w + 8), _y + 12, w, 50, i == sel ? UI.Btn.TabOn : UI.Btn.Tab, () => { set(k); GameSettings.Apply(); GameSettings.Save(); Refresh(); }, 17, 8f);
                if (lit) UI.Label(b.transform, "Label", Anc.C, 0, 0, w - 10, 46, UI.FXB, 18, Color.white, TextAnchor.MiddleCenter).text = labels[i];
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
            s.onValueChanged.AddListener(x => { set(x); val.text = Mathf.RoundToInt(x * 100f).ToString(); GameSettings.Apply(); });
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
            }
            var pn = UI.Panel(Root, "Body", Anc.TL, 60, 192, 1800, 860);
            _body = (RectTransform)pn.transform;
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }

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
                        UI.Label(_body, "N", Anc.TL, 34, 26, 900, 60, UI.FBlack, 44, Color.white).text = p.PlayerName;
                        UI.Label(_body, "L", Anc.TL, 34, 86, 900, 40, UI.FXB, 24, Pal.Gold2).text = Loc.T("profile.level", p.Level) + " · VIP " + Prog.VipLevel(p) + " · " + Loc.T("league." + Prog.League(p));
                        string[] k = { "profile.races", "profile.wins", "profile.winrate", "profile.perfect_launch", "profile.perfect_shift", "profile.best400", "profile.best800", "profile.cars", "profile.earned" };
                        string[] v =
                        {
                            p.Races.ToString(), p.Wins.ToString(), p.Races > 0 ? Loc.T("fmt.pct", Mathf.RoundToInt(p.Wins * 100f / p.Races)) : "-",
                            p.PerfectLaunches.ToString(), p.PerfectShifts.ToString(),
                            p.BestTimeSec > 0f ? Loc.Sec(p.BestTimeSec, 3) + " " + Loc.T("unit.sec") : "-",
                            p.BestTime800 > 0f ? Loc.Sec(p.BestTime800, 3) + " " + Loc.T("unit.sec") : "-",
                            p.Cars.Count + " / " + VehicleCatalog.All.Length, "₺ " + Loc.Money(p.TotalEarned)
                        };
                        for (int i = 0; i < k.Length; i++)
                        {
                            var c = UI.Box(_body, "S" + i, Anc.TL, 34 + (i % 3) * 580, 160 + (i / 3) * 150, 560, 130, new Color(1, 1, 1, 0.04f), 0f, 12f);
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
                            UI.Img(c.transform, "I", Anc.TC, 0, 64, 120, 110, d == 7 ? "Icons/icon_sandik" : "Icons/icon_nakit_deste");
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
                            var r = UI.Box(list, "A" + i, Anc.TL, 0, i * 104, 1740, 94, new Color(1, 1, 1, 0.04f), 0f, 10f);
                            r.LeftStripe = true; r.StripeColor = claimed ? Pal.Green : (val >= a.Target ? Pal.Gold : Pal.Grey2);
                            UI.L(r.transform, a.Key, Anc.TL, 26, 10, 900, 40, UI.FXB, 24, Color.white, TextAnchor.MiddleLeft);
                            var bg = UI.Box(r.transform, "Bg", Anc.BL, 26, 16, 600, 12, new Color(1, 1, 1, 0.12f));
                            UI.Box(bg.transform, "F", Anc.ML, 0, 0, 600f * val / Mathf.Max(1, a.Target), 12, val >= a.Target ? Pal.Green : Pal.Gold);
                            UI.Label(r.transform, "N", Anc.BL, 640, 8, 200, 30, UI.FXB, 18, Pal.Grey).text = val + " / " + a.Target;
                            UI.Label(r.transform, "Rw", Anc.MR, 290, 0, 400, 80, UI.FXB, 20, Pal.Green, TextAnchor.MiddleRight).text = "₺ " + Loc.Money(a.Cash) + " · " + Loc.T("cur.gold.n", a.Gold);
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
                            var r = UI.Box(_body, "T" + i, Anc.TL, 34, 96 + i * 146, 1730, 130, new Color(1, 1, 1, 0.04f), 0f, 12f);
                            r.LeftStripe = true; r.StripeColor = done ? Pal.Green : Pal.Gold; r.StripeWidth = 6f;
                            UI.L(r.transform, t.Key, Anc.TL, 30, 18, 1000, 44, UI.FXB, 26, Color.white, TextAnchor.MiddleLeft);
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
                            var r = UI.Box(list, "H" + i, Anc.TL, 0, i * 84, 1740, 76, new Color(1, 1, 1, i % 2 == 0 ? 0.04f : 0.015f));
                            r.LeftStripe = true; r.StripeColor = h.Won ? Pal.Green : Pal.Red2;
                            UI.Label(r.transform, "R", Anc.ML, 24, 0, 220, 70, UI.FBlack, 24, h.Won ? Pal.Green : Pal.Red2).text = Loc.T(h.Won ? "res.won" : "res.lost");
                            UI.Label(r.transform, "T", Anc.ML, 250, 0, 380, 70, UI.FXB, 20, Color.white).text = Loc.T(Tracks.Get(h.Track).NameKey);
                            var car = VehicleCatalog.Get(h.CarId);
                            UI.Label(r.transform, "C", Anc.ML, 640, 0, 400, 70, UI.FBold, 20, Pal.Grey).text = (car != null ? car.Name : "") + " vs " + h.Rival;
                            UI.Label(r.transform, "S", Anc.ML, 1060, 0, 300, 70, UI.FBlack, 22, Color.white).text = h.Time > 0 && h.Time < 900 ? Loc.Sec(h.Time, 3) + " " + Loc.T("unit.sec") : "-";
                            UI.Label(r.transform, "E", Anc.MR, 24, 0, 300, 70, UI.FXB, 22, h.Earned >= 0 ? Pal.Green : Pal.Red2, TextAnchor.MiddleRight).text = "₺ " + Loc.Money(h.Earned);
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
            _head = UI.Label(Root, "Head", Anc.TR, 40, 112, 1000, 50, UI.FXB, 22, Pal.Gold2, TextAnchor.MiddleRight);
            UI.L(Root, "pass.sub", Anc.TL, 40, 166, 1600, 40, UI.FBold, 20, Pal.Grey, TextAnchor.MiddleLeft);
            ScrollRect sr;
            _strip = UI.HScroll(Root, "Strip", Anc.TL, 40, 230, 1840, 640, out sr);
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }
        public override void OnShow(object arg) { Stage.I.EnterGarage(); Stage.I.HideGarageCar(true); Refresh(); }
        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Refresh()
        {
            UI.Clear(_strip);
            var p = SaveSystem.P;
            int reached = Prog.PassTierReached();
            long xp = Prog.TotalXp(p);
            _head.text = Loc.T("pass.head", reached, Prog.PassTiers, Loc.Money(xp % Prog.PassXpPerTier), Loc.Money(Prog.PassXpPerTier));
            for (int i = 1; i <= Prog.PassTiers; i++)
            {
                int tier = i;
                var r = Prog.PassReward(i);
                bool claimed = i <= p.PassClaimed, can = i == p.PassClaimed + 1 && i <= reached;
                var c = UI.Box(_strip, "P" + i, Anc.TL, (i - 1) * 236, 0, 222, 620, i <= reached ? Pal.Hex("1C2230", 0.95f) : Pal.Hex("0C0F15", 0.9f), 0f, 14f);
                c.rectTransform.anchorMin = new Vector2(0, 1); c.rectTransform.anchorMax = new Vector2(0, 1);
                c.Border = can ? 3f : 1f; c.BorderColor = can ? Pal.Gold : (claimed ? Pal.Green : new Color(1, 1, 1, 0.1f));
                UI.Label(c.transform, "N", Anc.TC, 0, 16, 200, 60, UI.FBlack, 44, i <= reached ? Pal.Gold : Pal.Grey2, TextAnchor.MiddleCenter).text = i.ToString();
                string icon = r.Crate >= 0 ? "Icons/icon_sandik" : (r.ProCard >= 0 ? "Icons/icon_disli" : (r.Gold > 0 ? "Icons/icon_altin_kulce" : "Icons/icon_nakit_deste"));
                UI.Img(c.transform, "I", Anc.TC, 0, 110, 150, 150, icon);
                UI.Label(c.transform, "R", Anc.TC, 0, 290, 200, 160, UI.FXB, 19, Color.white, TextAnchor.UpperCenter).text = r.Describe();
                if (claimed) UI.L(c.transform, "common.claimed", Anc.BC, 0, 30, 200, 60, UI.FXB, 22, Pal.Green, TextAnchor.MiddleCenter, true);
                else
                {
                    var b = UI.Button(c.transform, "common.claim", Anc.BC, 0, 26, 190, 66, can ? UI.Btn.Gold : UI.Btn.Dark, () => { if (Prog.ClaimPass(tier)) AudioSynth.I.Play(Sfx.Cash); }, 22);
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
                c.Border = today ? 3f : 1f; c.BorderColor = today ? Pal.Gold : new Color(1, 1, 1, 0.12f);
                UI.Label(c.transform, "D", Anc.TC, 0, 12, 180, 40, UI.FBlack, 24, Color.white, TextAnchor.MiddleCenter).text = Loc.T("daily.day", d);
                UI.Img(c.transform, "I", Anc.TC, 0, 60, 120, 120, d == 7 ? "Icons/icon_sandik" : "Icons/icon_nakit_deste");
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
            UI.Img(p, "I", Anc.TC, 0, 100, 160, 140, "Icons/icon_hediye_kutusu");
            UI.Label(p, "A", Anc.TC, 0, 250, 800, 60, UI.FBlack, 44, Pal.Green, TextAnchor.MiddleCenter).text = "₺ " + Loc.Money(Prog.BonusAmount());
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
                UI.Img(r.transform, "I", Anc.ML, 20, 0, 90, 90, "Icons/icon_zarf");
                UI.L(r.transform, Prog.Inbox[i] + ".title", Anc.TL, 130, 14, 800, 44, UI.FBlack, 26, Color.white, TextAnchor.MiddleLeft);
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
            GameObject h;
            var p = UIRoot.I.Popup(900, 600, "crate." + type, out h);
            var icon = UI.Img(p, "I", Anc.TC, 0, 100, 220, 220, "Icons/icon_sandik");
            UIRoot.I.StartCoroutine(Bounce(icon.rectTransform));
            UI.L(p, "crate.you_got", Anc.TC, 0, 330, 800, 44, UI.FXB, 24, Pal.Grey, TextAnchor.MiddleCenter, true);
            UI.Label(p, "R", Anc.TC, 0, 380, 820, 90, UI.FBlack, 30, Pal.Gold2, TextAnchor.MiddleCenter).text = r.Describe();
            UI.Button(p, "common.ok", Anc.BC, 0, 30, 320, 80, UI.Btn.Gold, () => { UIRoot.I.ClosePopup(h); if (after != null) after(); }, 30);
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
            UI.Button(p, "howto.ok", Anc.BC, 0, 34, 460, 90, UI.Btn.Gold, () =>
            {
                SaveSystem.P.TutorialDone = true;
                SaveSystem.MarkDirty();
                UIRoot.I.ClosePopup(h);
                if (Prog.DailyAvailable()) Daily();
            }, 32);
        }
    }
}
