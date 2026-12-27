// LR / Istanbul Sokak Yarislari - Ana garaj: 3D arac (yorunge kamera), sol hizli erisim, sag bilgi paneli,
// 21 araclik kaydirilabilir serit (TUMU/B/A/S), alt menu + YARIS. Paneller koyu cam (UIX.GlassPanel).
using System.Collections;
using System.Collections.Generic;
using LR.Economy;
using LR.SharedPhysics;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class CarStats
    {
        public float T400, Z100, Top, Hp;
        public float Speed01, Accel01, Grip01, Nitro01;
        static readonly Dictionary<string, CarStats> _cache = new Dictionary<string, CarStats>();

        public static CarStats For(string id, int[] levels, int[] pro)
        {
            string key = id + ":" + string.Join(",", System.Array.ConvertAll(levels, x => x.ToString())) + ":" + string.Join(",", System.Array.ConvertAll(pro, x => x.ToString()));
            CarStats s;
            if (_cache.TryGetValue(key, out s)) return s;
            var spec = CarTuning.Build(id, levels, pro);
            s = new CarStats();
            CarTuning.Stats(spec, out s.T400, out s.Z100, out s.Top, out s.Hp);
            float tq, grip, nitro, drag;
            UpgradeMath.PhysicsMultipliers(levels, pro, out tq, out grip, out nitro, out drag);
            s.Speed01 = Mathf.Clamp01((s.Top - 200f) / 170f);
            s.Accel01 = Mathf.Clamp01((15f - s.T400) / 7f);
            s.Grip01 = Mathf.Clamp01(spec.TireFriction / 1.45f * 0.75f + (grip - 1f) * 1.2f);
            s.Nitro01 = Mathf.Clamp01(0.35f + (nitro - 1f) * 1.6f);
            _cache[key] = s;
            return s;
        }

        public static CarStats Stock(string id) { return For(id, new[] { 1, 1, 1, 1, 1, 1, 1, 1 }, new int[8]); }
    }

    public sealed class ScreenGarage : UIScreen
    {
        public override bool ShowBack { get { return false; } }
        string _viewId;
        int _filter;            // 0 tumu, 1 B, 2 A, 3 S
        RectTransform _strip;
        ScrollRect _scroll;
        Shape _scrollThumb;
        Text _count;
        readonly List<Button> _filterBtns = new List<Button>();
        // bilgi paneli
        Text _name, _desc, _engine, _pr, _t400, _z100, _top, _hp, _priceT;
        Shape _classBadge;
        Text _classText;
        Shape[] _bars = new Shape[4];
        Button _actionBtn;
        Text _ownedTag;
        Shape _quickDot0, _quickDot1;
        GameObject _loadingSpin;

        protected override void Build()
        {
            // sol hizli erisim
            string[] qk = { "quick.daily", "quick.events", "quick.pass", "quick.offers", "quick.bonus" };
            string[] qi =
            {
                UIX.Icon("gunluk_odul", "Icons/icon_takvim_yildiz"), UIX.Icon("etkinlik", "Icons/icon_kupa"), UIX.Icon("sezon_bileti", "Icons/icon_sandik"),
                UIX.Icon("altin", "Icons/icon_altin_kulce"), UIX.Icon("hediye", "Icons/icon_hediye_kutusu")
            };
            System.Action[] qa =
            {
                () => Popups.Daily(), () => UIRoot.I.Go("career"), () => UIRoot.I.Go("pass"), () => UIRoot.I.Go("shop", 1), () => Popups.Bonus()
            };
            for (int i = 0; i < 5; i++)
            {
                var b = UIX.GlassPanel(Root, "Q" + i, Anc.TL, 24, 124 + i * 98, 300, 86);
                if (i == 0) UIX.Highlight(b, 1.5f, Pal.A(UIX.Gold, 0.9f));
                UI.Img(b.transform, "I", Anc.ML, 14, 0, 64, 64, qi[i]);
                UI.L(b.transform, qk[i], Anc.ML, 88, 0, 196, 76, UI.FXB, 21, UIX.Snow, TextAnchor.MiddleLeft, true);
                int k = i;
                UI.Hit(b.rectTransform, qa[k]);
                var dot = UI.Box(b.transform, "Dot", Anc.TR, -8, -8, 22, 22, UIX.Crimson);
                dot.Circle = true; dot.Border = 2f; dot.BorderColor = Color.white;
                dot.gameObject.SetActive(false);
                if (i == 0) _quickDot0 = dot;
                if (i == 4) _quickDot1 = dot;
            }

            // sag bilgi paneli
            var pn = UIX.GlassPanel(Root, "Info", Anc.TR, 24, 120, 590, 592);   // alt satir (KULLANIMDA/fiyat + dugme) ikinci stat satirinin altinda kalir
            UI.Box(pn.transform, "Accent", Anc.TL, 30, 12, 120, 4, UIX.Crimson, 3f);
            _name = UI.Label(pn.transform, "Name", Anc.TL, 28, 18, 310, 56,   // PR (346..496) ve sinif rozetiyle cakismaz
                UI.FBlack, 40, UIX.Snow);
            _classBadge = UI.Box(pn.transform, "Cls", Anc.TR, 26, 22, 58, 50, Pal.Red2, 12f);
            _classBadge.Border = 2f; _classBadge.BorderColor = Color.white;
            _classText = UI.Label(_classBadge.transform, "C", Anc.C, 0, 0, 58, 50, UI.FBlack, 30, Color.white, TextAnchor.MiddleCenter);
            _pr = UI.Label(pn.transform, "PR", Anc.TR, 94, 22, 150, 50, UI.FBlack, 34, UIX.Gold, TextAnchor.MiddleRight);
            _desc = UI.Label(pn.transform, "Desc", Anc.TL, 28, 74, 540, 32, UI.FBold, 20, Pal.Grey);
            _engine = UI.Label(pn.transform, "Eng", Anc.TL, 28, 104, 540, 30, UI.FBold, 19, Pal.Hex("8F98A8"));
            string[] sk = { "stat.speed", "stat.accel", "stat.grip", "stat.nitro" };
            for (int i = 0; i < 4; i++)
            {
                UI.L(pn.transform, sk[i], Anc.TL, 28, 146 + i * 46, 166, 34, UI.FXB, 20, UIX.Snow, TextAnchor.MiddleLeft, true);
                UI.Img(pn.transform, "SI" + i, Anc.TL, 196, 148 + i * 46, 30, 30, UIX.Icon(StatIcons[i]));
                var bg = UI.Box(pn.transform, "BarBg" + i, Anc.TL, 236, 158 + i * 46, 324, 12, new Color(1, 1, 1, 0.08f), 4f);
                bg.Border = 1f; bg.BorderColor = Pal.A(UIX.Crimson, 0.35f);
                _bars[i] = UI.Box(bg.transform, "Fill", Anc.ML, 0, 0, 0, 12, UIX.Crimson, 4f);
                _bars[i].SetGradient(Pal.Gold2, i == 3 ? Pal.Cyan : UIX.Crimson);
            }
            float y = 340;
            _t400 = StatCell(pn.transform, 28, y, "stat.t400");
            _z100 = StatCell(pn.transform, 300, y, "stat.z100");
            _top = StatCell(pn.transform, 28, y + 76, "stat.top");
            _hp = StatCell(pn.transform, 300, y + 76, "stat.hp");
            _ownedTag = UI.Label(pn.transform, "Owned", Anc.BL, 28, 26, 250, 60, UI.FXB, 22, Pal.Green);
            _priceT = UI.Label(pn.transform, "Price", Anc.BL, 28, 26, 250, 60, UI.FBlack, 28, UIX.Gold);
            _actionBtn = UI.Button(pn.transform, "garage.select", Anc.BR, 24, 22, 270, 70, UI.Btn.Gold, OnAction, 26);

            // filtre + sayac
            string[] fk = { "filter.all", "B", "A", "S" };
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var b = UI.Button(Root, i == 0 ? fk[0] : "", Anc.BL, 24 + i * 112, 246, 104, 50, UI.Btn.Tab, () => SetFilter(k), 20, 10f);
                if (i > 0)
                {
                    var t = UI.Label(b.transform, "Label", Anc.C, 0, 0, 100, 46, UI.FBlack, 26, Color.white, TextAnchor.MiddleCenter);
                    t.text = fk[i];
                    UIX.ClassOnButton(b, fk[i], 40);
                }
                _filterBtns.Add(b);
            }
            _count = UI.Label(Root, "Count", Anc.BR, 24, 248, 700, 46, UI.FXB, 20, Pal.Grey, TextAnchor.MiddleRight);

            _strip = UI.HScroll(Root, "Strip", Anc.BL, 24, 122, 1872, 116, out _scroll);
            _scroll.onValueChanged.AddListener(v => UpdateThumb());
            var track = UI.Box(Root, "ScrollTrack", Anc.BL, 24, 112, 1872, 5, new Color(1, 1, 1, 0.1f));
            _scrollThumb = UI.Box(track.transform, "Thumb", Anc.ML, 0, 0, 300, 5, UIX.Gold);

            // alt menu
            string[] nav = { "nav.shop", "nav.gift", "nav.inventory", "nav.collection", "nav.upgrade", "nav.customize" };
            System.Action[] na =
            {
                () => UIRoot.I.Go("shop", 2), () => UIRoot.I.Go("shop", 0), () => UIRoot.I.Go("inventory"),
                () => UIRoot.I.Go("collection"), () => UIRoot.I.Go("upgrade"), () => UIRoot.I.Go("customize")
            };
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                var b = UI.Button(Root, nav[i], Anc.BL, 24 + i * 226, 16, 214, 80, i == 0 ? UI.Btn.Cyan : UI.Btn.Tab, () => na[k](), 20);
                NavIcon(b, NavIcons[i]);
            }
            var race = UI.Button(Root, "nav.race", Anc.BR, 24, 12, 430, 88, UI.Btn.Gold, () => UIRoot.I.Go("modes"), 46);
            NavIcon(race, "yaris");

            _loadingSpin = UI.Label(Root, "Loading", Anc.C, -150, 60, 400, 60, UI.FXB, 26, Pal.Grey, TextAnchor.MiddleCenter).gameObject;
            UI.SetKey(_loadingSpin.GetComponent<Text>(), "common.loading");
            _loadingSpin.SetActive(false);

            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) RefreshAll(); };
        }

        static readonly string[] StatIcons = { "hiz", "kronometre", "lastik", "nitro" };
        static readonly string[] NavIcons = { "magaza", "hediye", "envanter", "koleksiyon", "motor", "boya" };

        /// <summary>Alt menu butonuna sol ikon (yeni ikon seti varsa); yazi saga kayar.</summary>
        static void NavIcon(Button b, string setName) { UIX.ButtonIcon(b, setName); }

        Text StatCell(Transform p, float x, float y, string key)
        {
            var c = UIX.GlassRow(p, "Cell", Anc.TL, x, y, 262, 66, Pal.A(UIX.Crimson, 0.85f), 0.6f);
            UI.L(c.transform, key, Anc.TL, 16, 4, 238, 24, UI.FBold, 16, Pal.Hex("8F98A8"), TextAnchor.MiddleLeft, true);
            return UI.Label(c.transform, "V", Anc.BL, 16, 4, 238, 38, UI.FBlack, 28, UIX.Snow);
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            AudioSynth.I.Music(true);
            if (string.IsNullOrEmpty(_viewId) || arg as string == "first") _viewId = SaveSystem.P.SelectedCarId;
            if (arg is string && VehicleCatalog.Get((string)arg) != null) _viewId = (string)arg;
            RefreshAll();
            View(_viewId);
            if (arg as string == "first")
            {
                if (!SaveSystem.P.TutorialDone) Popups.HowTo();
                else if (!SaveSystem.P.NameSet) Popups.AskName(true);
                else if (Prog.DailyAvailable()) Popups.Daily();
            }
        }

        void RefreshAll()
        {
            BuildStrip();
            UpdateInfo();
            var p = SaveSystem.P;
            _quickDot0.gameObject.SetActive(Prog.DailyAvailable());
            _quickDot1.gameObject.SetActive(Prog.BonusRemainingMs() <= 0);
            int owned = p.Cars.Count;
            _count.text = Loc.T("garage.count", owned, VehicleCatalog.All.Length, Mathf.RoundToInt(owned * 100f / VehicleCatalog.All.Length));
            for (int i = 0; i < _filterBtns.Count; i++) UI.SetStyle(_filterBtns[i], i == _filter ? UI.Btn.TabOn : UI.Btn.Tab);
        }

        void SetFilter(int f) { _filter = f; RefreshAll(); }

        bool Pass(CarInfo c)
        {
            if (_filter == 0) return true;
            if (_filter == 1) return c.Class == CarClass.B;
            if (_filter == 2) return c.Class == CarClass.A;
            return c.Class == CarClass.S;
        }

        void BuildStrip()
        {
            UI.Clear(_strip);
            var p = SaveSystem.P;
            // sahip olunanlar once, sonra sinif ve PR sirasi
            var list = new List<CarInfo>();
            foreach (var c in VehicleCatalog.All) if (Pass(c)) list.Add(c);
            list.Sort((a, b) =>
            {
                bool oa = p.Find(a.Id) != null, ob = p.Find(b.Id) != null;
                if (oa != ob) return oa ? -1 : 1;
                return a.StockPR.CompareTo(b.StockPR);
            });
            float w = 172f, gap = 10f;
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                bool owned = p.Find(c.Id) != null;
                var card = UIX.GlassPanel(_strip, "Car_" + c.Id, Anc.TL, i * (w + gap), 0, w, 116, true);
                card.rectTransform.anchorMin = new Vector2(0, 1); card.rectTransform.anchorMax = new Vector2(0, 1);
                if (c.Id == _viewId) UIX.Highlight(card, 3f, UIX.Gold);
                else if (c.Id == p.SelectedCarId) UIX.Highlight(card, 2f, Pal.Green);
                var im = UI.Img(card.transform, "Img", Anc.TC, 0, 4, w - 8, 82, UI.CarSprite(c.Id), true);
                if (!owned) im.color = new Color(0.55f, 0.55f, 0.6f, 1f);
                UI.Box(card.transform, "Stripe", Anc.TC, 0, 6, w - 60, 3, Pal.ClassColor(c.Class));
                var nm = UI.Label(card.transform, "N", Anc.BL, 8, 4, w - 46, 26, UI.FXB, 15, Color.white);
                nm.text = c.Name.Replace("LR ", "");
                var cl = UI.Label(card.transform, "C", Anc.BR, 8, 4, 34, 26, UI.FBlack, 18, Pal.ClassColor(c.Class), TextAnchor.MiddleRight);
                cl.text = c.Class.ToString();
                UIX.ClassMark(card.transform, Anc.BR, 8, 4, 28, c.Class.ToString(), cl);
                if (!owned)
                {
                    if (UIX.Has("Icons/set/kilit")) UI.Img(card.transform, "Lock", Anc.TR, 8, 8, 34, 34, "Icons/set/kilit");
                    else
                    {
                        var lk = UI.Box(card.transform, "Lock", Anc.TR, 8, 8, 30, 30, Pal.A(Pal.Ink, 0.8f), 0f, 6f);
                        lk.Border = 1.5f; lk.BorderColor = Pal.Grey;
                        var lt = UI.Label(lk.transform, "L", Anc.C, 0, 0, 30, 30, UI.FBlack, 16, Pal.Grey, TextAnchor.MiddleCenter);
                        lt.text = "?";
                        UI.Shadow(lt);
                    }
                }
                string id = c.Id;
                UI.Hit(card.rectTransform, () => View(id));
            }
            _strip.sizeDelta = new Vector2(Mathf.Max(1872f, list.Count * (w + gap) - gap), 0);
            UpdateThumb();
        }

        void UpdateThumb()
        {
            float content = _strip.sizeDelta.x, view = 1872f;
            float frac = Mathf.Clamp01(view / Mathf.Max(1f, content));
            float tw = 1872f * frac;
            float pos = content > view ? _scroll.horizontalNormalizedPosition : 0f;
            _scrollThumb.rectTransform.sizeDelta = new Vector2(tw, 5f);
            _scrollThumb.rectTransform.anchoredPosition = new Vector2((1872f - tw) * Mathf.Clamp01(pos), 0f);
            _scrollThumb.gameObject.SetActive(frac < 0.999f);
        }

        void View(string id)
        {
            _viewId = id;
            var p = SaveSystem.P;
            StartCoroutine(ShowCar(id, p.Find(id)));
            BuildStrip();
            UpdateInfo();
        }

        IEnumerator ShowCar(string id, OwnedCar look)
        {
            _loadingSpin.SetActive(Stage.I.GarageCarId != id);
            yield return Stage.I.ShowGarageCar(id, look);
            _loadingSpin.SetActive(false);
        }

        void UpdateInfo()
        {
            var p = SaveSystem.P;
            var c = VehicleCatalog.Get(_viewId) ?? VehicleCatalog.Get(p.SelectedCarId);
            var own = p.Find(c.Id);
            var prof = CarTuning.Profile(c.Id);
            _name.text = c.Name;
            UIX.SetClassBadge(_classBadge, _classText, c.Class);
            int pr = own != null ? UpgradeMath.PR(c, own.Levels, own.Pro) : c.StockPR;
            _pr.text = Loc.T("pr.value", pr);
            _desc.text = Loc.T("car.desc." + c.Id);
            _engine.text = Loc.Engine(prof.EngineLabel) + " · " + Loc.T("drive." + prof.Drive.ToString().ToLowerInvariant()) + " · " + Loc.Money((long)prof.MassKg) + " kg";
            var st = own != null ? CarStats.For(c.Id, own.Levels, own.Pro) : CarStats.Stock(c.Id);
            float[] v = { st.Speed01, st.Accel01, st.Grip01, st.Nitro01 };
            for (int i = 0; i < 4; i++) _bars[i].rectTransform.sizeDelta = new Vector2(324f * Mathf.Max(0.04f, v[i]), 12f);
            _t400.text = Loc.Sec(st.T400) + " " + Loc.T("unit.sec");
            _z100.text = Loc.Sec(st.Z100) + " " + Loc.T("unit.sec");
            _top.text = Mathf.RoundToInt(GameSettings.SpeedValue(st.Top)) + " " + Loc.T(GameSettings.SpeedUnitKey);
            _hp.text = Mathf.RoundToInt(st.Hp) + " " + Loc.T("unit.hp");
            bool selected = p.SelectedCarId == c.Id;
            _ownedTag.gameObject.SetActive(own != null);
            _priceT.gameObject.SetActive(own == null);
            if (own != null)
            {
                UI.SetKey(_ownedTag, selected ? "garage.in_use" : "garage.owned");
                UI.SetLabel(_actionBtn, selected ? "garage.upgrade" : "garage.select");
                UI.SetStyle(_actionBtn, selected ? UI.Btn.Red : UI.Btn.Gold);
            }
            else
            {
                _priceT.text = PriceText(c);
                UI.SetLabel(_actionBtn, c.PriceCurrency == Currency.Event ? "garage.event_car" : "garage.buy");
                UI.SetStyle(_actionBtn, c.PriceCurrency == Currency.Event ? UI.Btn.Dark : UI.Btn.Gold);
            }
        }

        public static string PriceText(CarInfo c)
        {
            if (c.PriceCurrency == Currency.Cash) return Loc.T("cur.cash.n", Loc.Money(c.Price));
            if (c.PriceCurrency == Currency.Gold) return Loc.T("cur.gold.n", Loc.Money(c.Price));
            return Loc.T("garage.event_price");
        }

        void OnAction()
        {
            var p = SaveSystem.P;
            var c = VehicleCatalog.Get(_viewId);
            if (c == null) return;
            var own = p.Find(c.Id);
            if (own != null)
            {
                if (p.SelectedCarId == c.Id) { UIRoot.I.Go("upgrade"); return; }
                p.SelectedCarId = c.Id;
                Prog.Notify();
                AudioSynth.I.Play(Sfx.Confirm);
                RefreshAll();
                return;
            }
            BuyFlow(c, () => { View(c.Id); });
        }

        public static void BuyFlow(CarInfo c, System.Action after)
        {
            if (c.PriceCurrency == Currency.Event)
            {
                UIRoot.I.Info("garage.event_car", Loc.T("garage.event_info"));
                return;
            }
            UIRoot.I.Confirm("buy.title", Loc.T("buy.body", c.Name, PriceText(c)), "garage.buy", () =>
            {
                var r = Ledger.BuyCar(SaveSystem.P, c.Id);
                if (r == TxResult.Ok)
                {
                    SaveSystem.P.SelectedCarId = c.Id;
                    AudioSynth.I.Play(Sfx.Cash);
                    UIRoot.I.ToastAchievement(Loc.T("buy.done", c.Name));
                    Prog.Notify();
                    SaveSystem.SaveNow();
                    Prog.AnnounceAchievements();
                    if (after != null) after();
                }
                else UIRoot.I.TxError(r);
            });
        }
    }
}
