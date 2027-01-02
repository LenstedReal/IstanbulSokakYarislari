// LR / Istanbul Sokak Yarislari - Ana menu (3.0): garajda doner tablada 3B arac; solda sinif + PR + isim + 4 deger,
// altta kaydirilabilir arac seridi (TUMU/B/A/S) ve sekmeler, sagda siradaki rakip + YARIS (kilitli aracta fiyat + SATIN AL).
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

        public static CarStats For(string id, int[] levels, int[] pro, int[] sel = null)
        {
            string key = id + ":" + string.Join(",", System.Array.ConvertAll(levels, x => x.ToString())) + ":" + string.Join(",", System.Array.ConvertAll(pro, x => x.ToString())) + ":" + (sel == null ? "" : string.Join(",", System.Array.ConvertAll(sel, x => x.ToString())));
            CarStats s;
            if (_cache.TryGetValue(key, out s)) return s;
            var spec = CarTuning.Build(id, levels, pro, sel);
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

        const float M = 44f;                       // kenar payi
        const float RaceW = 600f;                  // sag alt blok
        const float CardW = 218f, CardH = 122f, CardGap = 14f;
        const float StripLeft = M + 66f, StripRight = M + RaceW + 30f + 48f;   // oklar seridin iki ucunda
        const float BarW = 180f;
        const float CareBarW = 230f;
        const float Cut = 12f;                     // tum kutularda ayni kose

        string _viewId;
        int _filter;                               // 0 tumu, 1 B, 2 A, 3 S
        RectTransform _strip;
        ScrollRect _scroll;
        readonly List<string> _order = new List<string>();   // seritteki kart sirasi
        readonly Dictionary<string, Shape> _edges = new Dictionary<string, Shape>();
        float _scrollTo;
        bool _scrolling;
        readonly List<Text> _filterT = new List<Text>();
        readonly List<Shape> _filterLine = new List<Shape>();

        // sol kimlik
        RectTransform _id;
        CanvasGroup _idGroup;
        Shape _clsBox;
        Image _clsImg;
        Text _cls, _pr, _name, _desc, _engine;
        readonly Text[] _val = new Text[4];
        readonly Shape[] _bar = new Shape[4];
        readonly float[] _from = new float[4], _now = new float[4], _to = new float[4];     // degerler aractan araca akarak degisir
        readonly float[] _fromB = new float[4], _nowB = new float[4], _toB = new float[4];
        float _statT = 1f, _slideT = 1f;

        // sag alt
        GameObject _rivalCard, _priceCard;
        Shape _rivalBox;
        Image _rivalFace, _priceIcon;
        Text _rivalName, _rivalInfo, _rivalNo, _priceT, _priceSub;
        Text _raceT;
        RectTransform _sweep;
        Shape _sweepS;
        float _pulse;

        // liftteki ikinci arac
        RectTransform _liftHit;
        Shape _liftBox;
        Text _liftHead, _liftName, _liftLeft;
        string _liftTagId;
        bool _liftAsk;                             // ekrana giriste lift bir kez tazelenir

        Shape _dotDaily, _dotBonus;
        GameObject _loadingSpin;

        protected override void Build()
        {
            // okunurluk golgeleri: altta bant, solda yana sonen koyuluk
            var low = UI.Box(Root, "ShadeLow", Anc.BL, 0, 0, 1920, 380, Color.white);
            low.rectTransform.anchorMax = new Vector2(1, 0);
            low.rectTransform.sizeDelta = new Vector2(0, 380);
            low.SetGradient(new Color(0.03f, 0.035f, 0.05f, 0f), new Color(0.03f, 0.035f, 0.05f, 0.94f));
            Bleed.On(low.rectTransform, true, false);
            var side = UI.Box(Root, "ShadeSide", Anc.BL, 0, 0, 3000, 700, Color.white);   // 90 derece doner: ust kenar sola bakar, boyu ekrani asar
            side.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            side.rectTransform.anchoredPosition = new Vector2(150f, 700f);
            side.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            side.SetGradient(new Color(0.03f, 0.035f, 0.05f, 0.80f), new Color(0.03f, 0.035f, 0.05f, 0f));

            BuildIdentity();
            BuildLiftTag();                        // once: liftin dokunma alani onarim kutusunun altinda kalir
            BuildCare();
            BuildShortcuts();
            BuildStripArea();
            BuildTabs();
            BuildRace();

            _loadingSpin = UI.Label(Root, "Loading", Anc.TC, 0, 130, 400, 50, UI.FXB, 24, UIX.Dim, TextAnchor.MiddleCenter).gameObject;
            UI.SetKey(_loadingSpin.GetComponent<Text>(), "common.loading");
            _loadingSpin.SetActive(false);

            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) RefreshAll(); };
            Loc.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) { RefreshAll(); UpdateInfo(); } };
        }

        /// <summary>Menudeki tum kutularin ortak gorunumu: ayni kose, ayni dolgu, ince kenar.</summary>
        Shape Plate(string name, Anc a, float x, float y, float w, float h)
        {
            var s = UI.Box(Root, name, a, x, y, w, h, Pal.A(UIX.Coal, 0.82f), 0f, Cut);
            s.Border = 1.5f; s.BorderColor = new Color(1f, 1f, 1f, 0.16f);
            return s;
        }

        // ---------- sol: sinif + PR + isim + 4 deger
        void BuildIdentity()
        {
            _id = UI.Place(UI.Rect(Root, "Identity"), Anc.BL, M, 236, 620, 430);
            _idGroup = _id.gameObject.AddComponent<CanvasGroup>();
            _idGroup.blocksRaycasts = false;       // araci surukleyerek cevirme bu yazilarin ustunden de calisir
            _clsBox = UI.Box(_id, "Cls", Anc.TL, 6, 0, 78, 56, UIX.Neon, 12f);
            _cls = UI.Label(_clsBox.transform, "T", Anc.C, 0, 0, 74, 54, UI.FBlack, 40, UIX.Coal, TextAnchor.MiddleCenter);
            _clsImg = UI.Img(_id, "ClsBadge", Anc.TL, 0, -14, 88, 88, UIX.ClassPath(CarClass.S));      // metal sinif rozeti
            _pr = UI.Label(_id, "PR", Anc.TL, 106, 0, 300, 56, UI.FBlack, 34, UIX.Neon);
            _name = UI.Label(_id, "Name", Anc.TL, -2, 56, 600, 96, UI.FBlack, 80, UIX.Snow);
            UI.Shadow(_name, 3f, 0.55f);
            var pale = Pal.Hex("D9DDE4");           // tugla ve dolaplarin ustunde okunur gri
            _desc = UI.Label(_id, "Desc", Anc.TL, 0, 154, 560, 28, UI.FBold, 19, pale);
            UI.Shadow(_desc);
            _engine = UI.Label(_id, "Eng", Anc.TL, 0, 182, 680, 28, UI.FBold, 19, pale);
            UI.Shadow(_engine);
            string[] key = { "stat.t400", "stat.z100", "stat.top", "stat.hp" };
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2) * 210f, y = 228f + (i / 2) * 96f;
                UI.Shadow(UI.L(_id, key[i], Anc.TL, x, y, 196, 26, UI.FBold, 18, pale, TextAnchor.MiddleLeft, true));
                _val[i] = UI.Label(_id, "V" + i, Anc.TL, x, y + 24, 196, 40, UI.FBlack, 29, UIX.Snow);
                var bg = UI.Box(_id, "BarBg" + i, Anc.TL, x, y + 68, BarW, 5, new Color(1, 1, 1, 0.19f));
                _bar[i] = UI.Box(bg.transform, "Fill", Anc.ML, 0, 0, 0, 5, UIX.Neon);
            }
        }

        // ---------- bakim: yipranan arac tam gucunu veremez, jetonla onarilir
        Shape _careBox, _careBar;
        Text _careT, _careP;

        const float CareW = 500f;

        void BuildCare()
        {
            _careBox = Plate("Care", Anc.BL, M, 682, CareW, 72);
            UI.Img(_careBox.transform, "I", Anc.ML, 14, 0, 44, 44, UIX.Icon("anahtar"));
            _careT = UI.Label(_careBox.transform, "T", Anc.TL, 72, 10, CareBarW, 30, UI.FBlack, 20, UIX.Snow);
            var bg = UI.Box(_careBox.transform, "Bg", Anc.BL, 72, 16, CareBarW, 7, new Color(1f, 1f, 1f, 0.18f));
            _careBar = UI.Box(bg.transform, "Fill", Anc.ML, 0, 0, CareBarW, 7, UIX.Neon);
            var b = UI.Box(_careBox.transform, "Go", Anc.MR, 10, 0, 176, 52, UIX.Neon, 0f, Cut);
            _careP = UI.Label(b.transform, "P", Anc.C, 0, 0, 166, 50, UI.FBlack, 19, UIX.Coal, TextAnchor.MiddleCenter);
            UI.Hit(_careBox.rectTransform, OnRepair);
            _careBox.gameObject.SetActive(false);
        }

        void UpdateCare(OwnedCar own)
        {
            bool on = own != null && own.Wear >= 12;
            _careBox.gameObject.SetActive(on);
            if (!on) return;
            bool weak = own.Wear > Ledger.WearFree;
            _careT.text = Loc.T(weak ? (own.Wear > 70 ? "care.bad" : "care.worn") : "care.ok");
            _careT.color = weak ? UIX.Neon : UIX.Snow;
            _careBar.rectTransform.sizeDelta = new Vector2(Mathf.Max(6f, CareBarW * (100 - own.Wear) / 100f), 7f);
            _careBar.SetFill(own.Wear > 70 ? Pal.Red2 : (weak ? UIX.Neon : Pal.Green));
            _careP.text = Loc.T("care.fix", Loc.Money(Ledger.RepairCost(own)));
        }

        void OnRepair()
        {
            var p = SaveSystem.P;
            var own = p.Find(_viewId);
            if (own == null) return;
            var r = Ledger.Repair(p, own.Id);
            if (r != TxResult.Ok) { UIRoot.I.TxError(r); return; }
            AudioSynth.I.Play(Sfx.Upgrade);
            Prog.Notify();
            SaveSystem.SaveNow();
            UpdateInfo();
            UIRoot.I.Toast("care.done");
        }

        // ---------- liftteki ikinci arac: etiket + dokunma alani
        void BuildLiftTag()
        {
            var hit = UI.Place(UI.Rect(Root, "LiftHit"), Anc.C, 0, 0, 430, 220);
            UI.Hit(hit, OnLift);
            _liftHit = hit;
            _liftBox = Plate("LiftTag", Anc.C, 0, 0, 340, 100);
            _liftBox.rectTransform.pivot = new Vector2(0.5f, 0f);
            var t = _liftBox.transform;
            _liftHead = UI.Label(t, "H", Anc.TL, 16, 7, 308, 22, UI.FBold, 15, UIX.Neon);
            _liftName = UI.Label(t, "N", Anc.TL, 16, 28, 308, 32, UI.FBlack, 24, UIX.Snow);
            _liftLeft = UI.Label(t, "L", Anc.TL, 16, 63, 308, 28, UI.FBold, 18, UIX.Snow);
            UI.Hit(_liftBox.rectTransform, OnLift);
            _liftHit.gameObject.SetActive(false);
            _liftBox.gameObject.SetActive(false);
        }

        void OnLift()
        {
            var room = GarageRoom.I;
            if (room == null || !room.LiftParked) return;
            var p = SaveSystem.P;
            var lost = Ledger.LostCar(p);
            if (lost == null || lost.Id != room.LiftCarId) return;
            int wait = Ledger.BuyBackWait(p, SaveSystem.Today);
            if (wait > 0) { UIRoot.I.Toast("buyback.wait", wait); return; }
            string id = lost.Id, name = VehicleCatalog.Get(id).Name;
            UIRoot.I.Confirm("buyback.title", Loc.T("buyback.body", name, Loc.Money(Ledger.BuyBackPrice(p))), "buyback.yes", () =>
            {
                var r = Ledger.BuyBack(p, SaveSystem.Today);
                if (r != TxResult.Ok) { UIRoot.I.TxError(r); return; }
                AudioSynth.I.Play(Sfx.Cash);
                Prog.Notify();
                SaveSystem.SaveNow();
                _filter = 0; RefreshAll();
                View(id);                       // arac liftten iner, tablaya cikar
                UIRoot.I.ToastAchievement(Loc.T("buyback.done", name));
            });
        }

        void LateUpdate()
        {
            if (!Built || !Visible) return;
            var room = GarageRoom.I;
            bool on = room != null && room.LiftParked && GarageRoom.Visible;
            if (_liftBox.gameObject.activeSelf != on)
            {
                _liftBox.gameObject.SetActive(on);
                _liftHit.gameObject.SetActive(on);
                if (on) UpdateLiftTag(room.LiftCarId);
            }
            if (!on) return;
            if (_liftTagId != room.LiftCarId) UpdateLiftTag(room.LiftCarId);
            Vector2 a, b;
            if (!ToScreen(room.LiftTagPoint, out a) || !ToScreen(room.LiftCarPoint, out b)) return;
            _liftHit.anchoredPosition = b;
            float hw = Root.rect.width * 0.5f - M - 170f, top = Root.rect.height * 0.5f - 194f - _liftBox.rectTransform.sizeDelta.y;
            float x = Mathf.Clamp(a.x, -hw, hw), y = a.y;
            // solda onarim kutusunun ya da kimlik yazilarinin ustune binmez
            if (x - 170f < -Root.rect.width * 0.5f + M + CareW + 12f)
                y = Mathf.Max(y, -Root.rect.height * 0.5f + (_careBox.gameObject.activeSelf ? 766f : 678f));
            _liftBox.rectTransform.anchoredPosition = new Vector2(x, Mathf.Min(y, top));
        }

        bool ToScreen(Vector3 world, out Vector2 local)
        {
            Vector3 s = Stage.I.Cam.WorldToScreenPoint(world);
            local = Vector2.zero;
            return s.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, new Vector2(s.x, s.y), null, out local);
        }

        void UpdateLiftTag(string id)
        {
            _liftTagId = id;
            var c = VehicleCatalog.Get(id);
            if (c == null) return;
            var p = SaveSystem.P;
            int wait = Ledger.BuyBackWait(p, SaveSystem.Today);
            _liftHead.text = Loc.T("lift.lost");
            _liftName.text = ShortName(c);
            _liftLeft.text = wait > 0 ? Loc.T("lift.wait", wait) : Loc.T("lift.back", Loc.Money(Ledger.BuyBackPrice(p)));
            _liftLeft.color = wait > 0 ? UIX.Dim : UIX.Snow;
        }

        // ---------- sag ust: kisayollar
        void BuildShortcuts()
        {
            string[] key = { "quick.daily", "quick.bonus", "nav.gift", "nav.inventory", "nav.collection" };
            string[] ico =
            {
                UIX.Icon("gunluk_odul", "Icons/icon_takvim_yildiz"), UIX.Icon("hediye", "Icons/icon_hediye_kutusu"),
                UIX.Icon("sandik", "Icons/icon_sandik"), UIX.Icon("envanter"), UIX.Icon("koleksiyon")
            };
            System.Action[] act =
            {
                () => Popups.Daily(), () => Popups.Bonus(), () => UIRoot.I.Go("shop", 0), () => UIRoot.I.Go("inventory"), () => UIRoot.I.Go("collection")
            };
            for (int i = 0; i < 5; i++)
            {
                var b = Plate("Q" + i, Anc.TR, M + (4 - i) * 124f, 98, 116, 86);   // yatay sira: liftteki arabayi kapatmaz
                UI.Img(b.transform, "I", Anc.TC, 0, 6, 46, 46, ico[i]);
                UI.L(b.transform, key[i], Anc.BC, 0, 5, 108, 24, UI.FBold, 15, UIX.Snow, TextAnchor.MiddleCenter, true);
                UI.Hit(b.rectTransform, act[i]);
                if (i > 1) continue;
                var dot = UI.Box(b.transform, "Dot", Anc.TR, 8, 8, 18, 18, Pal.Hex("FF3E28"));
                dot.Circle = true;
                dot.gameObject.SetActive(false);
                if (i == 0) _dotDaily = dot; else _dotBonus = dot;
            }
        }

        // ---------- arac seridi
        void BuildStripArea()
        {
            _strip = UI.HScroll(Root, "Strip", Anc.BL, StripLeft, 84, 1100, CardH + 12f, out _scroll);
            var vp = _scroll.viewport;             // iki yana esner: 16:9'dan 21:9'a kadar bos yer kalmaz
            vp.anchorMin = new Vector2(0, 0); vp.anchorMax = new Vector2(1, 0);
            vp.offsetMin = new Vector2(StripLeft, 84); vp.offsetMax = new Vector2(-StripRight, 84 + CardH + 12f);
            Flick.On(Root, Step);      // sahnede hizli cekme: sonraki / onceki arac
            Arrow(Anc.BL, M, "\u2039", -1);
            Arrow(Anc.BR, StripRight - 66f, "\u203A", 1);

            string[] f = { null, "B", "A", "S" };
            float[] w = { 170f, 64f, 64f, 64f };
            float x = StripRight;
            for (int i = 3; i >= 0; i--)
            {
                int k = i;
                var b = Plate("F" + i, Anc.BR, x, 230, w[i], 62);
                var t = UI.Label(b.transform, "T", Anc.C, 0, 0, w[i] - 16f, 42, UI.FBlack, i == 0 ? 20 : 24, UIX.Snow, TextAnchor.MiddleCenter);
                if (i > 0) t.text = f[i];
                var ln = UI.Box(b.transform, "Line", Anc.BC, 0, 0, w[i] - Cut * 2f, 4, UIX.Neon);
                UI.Hit(b.rectTransform, () => SetFilter(k));
                _filterT.Insert(0, t); _filterLine.Insert(0, ln);
                x += w[i] + 10f;
            }
        }

        void Arrow(Anc a, float x, string sign, int step)
        {
            var b = Plate("Arrow", a, x, 90, 56, CardH);
            var t = UI.Label(b.transform, "T", Anc.C, 0, -6, 52, 100, UI.FBlack, 56, UIX.Snow, TextAnchor.MiddleCenter);
            t.text = sign;
            UI.Hit(b.rectTransform, () => Step(step));
        }

        // ---------- sekmeler
        void BuildTabs()
        {
            string[] key = { "tab.cars", "nav.upgrade", "tab.look", "nav.shop", "tab.season" };
            string[] ico = { "garaj", "motor", "boya", "magaza", "sezon_bileti" };
            System.Action[] act =
            {
                () => { SetFilter(0); CenterCard(); }, () => UIRoot.I.Go("upgrade"), () => UIRoot.I.Go("customize"),
                () => UIRoot.I.Go("shop", 2), () => UIRoot.I.Go("pass")
            };
            for (int i = 0; i < 5; i++)
            {
                var b = Plate("Tab" + i, Anc.BL, M + i * 232f, 12, 222, 62);
                UI.Img(b.transform, "I", Anc.ML, 14, 0, 38, 38, UIX.Icon(ico[i]));
                UI.L(b.transform, key[i], Anc.ML, 62, 0, 150, 44, UI.FBlack, 23, i == 0 ? UIX.Neon : UIX.Snow, TextAnchor.MiddleLeft, true);
                if (i == 0) UI.Box(b.transform, "Line", Anc.BC, 0, 0, 222f - Cut * 2f, 4, UIX.Neon);
                UI.Hit(b.rectTransform, act[i]);
            }
        }

        // ---------- sag alt: siradaki rakip + YARIS (kilitli aracta fiyat + SATIN AL)
        void BuildRace()
        {
            _rivalBox = Plate("Rival", Anc.BR, M, 178, RaceW, 96);
            _rivalCard = _rivalBox.gameObject;
            var fb = UI.Rect(_rivalBox.transform, "Face");
            UI.Place(fb, Anc.ML, 14, 0, 88, 88);
            _rivalFace = fb.gameObject.AddComponent<Image>();
            _rivalFace.preserveAspect = true; _rivalFace.raycastTarget = false;
            _rivalName = UI.Label(_rivalBox.transform, "N", Anc.TL, 120, 12, 366, 40, UI.FBlack, 28, UIX.Snow);
            _rivalInfo = UI.Label(_rivalBox.transform, "D", Anc.TL, 120, 52, 366, 32, UI.FMed, 20, UIX.Dim);
            _rivalNo = UI.Label(_rivalBox.transform, "No", Anc.MR, 24, 0, 90, 60, UI.FBlack, 31, UIX.Neon, TextAnchor.MiddleRight);
            UI.Hit(_rivalBox.rectTransform, () => UIRoot.I.Go("career"));

            var pb = Plate("Price", Anc.BR, M, 178, RaceW, 96);
            _priceCard = pb.gameObject;
            pb.raycastTarget = true;
            _priceIcon = UI.Img(pb.transform, "I", Anc.ML, 26, 0, 60, 60, UIX.Icon("nakit"));
            _priceT = UI.Label(pb.transform, "P", Anc.TL, 120, 10, 450, 46, UI.FBlack, 34, UIX.Snow);
            _priceSub = UI.Label(pb.transform, "S", Anc.TL, 120, 54, 450, 30, UI.FMed, 19, UIX.Dim);
            _priceCard.SetActive(false);

            var r = UI.Box(Root, "Race", Anc.BR, M, 12, RaceW, 154, Color.white, 0f, Cut);
            r.Border = 2f; r.BorderColor = new Color(1f, 1f, 1f, 0.35f);
            r.SetGradient(Pal.Hex("FF8431"), Pal.Hex("F5560A"));
            _sweepS = UI.Box(r.transform, "Sweep", Anc.ML, 0, 0, 90, 150, new Color(1f, 1f, 1f, 0.28f), 23f);
            _sweep = _sweepS.rectTransform;
            _raceT = UI.L(r.transform, "garage.race", Anc.C, 0, 0, RaceW - 90f, 124, UI.FBlack, 84, UIX.Coal, TextAnchor.MiddleCenter, true);
            UI.Hit(r.rectTransform, OnAction, Sfx.Confirm);
        }

        // ---------- serit davranisi
        float StripW { get { float w = _scroll.viewport.rect.width; return w > 10f ? w : 1100f; } }

        /// <summary>Seritte bir onceki / sonraki karta gecer; uclarda basa doner.</summary>
        void Step(int d)
        {
            if (_order.Count == 0) return;
            int i = _order.IndexOf(_viewId);
            i = i < 0 ? 0 : (i + d + _order.Count) % _order.Count;
            View(_order[i]);
        }

        /// <summary>Secili karti seridin ortasina kaydirir.</summary>
        void CenterCard()
        {
            int i = _order.IndexOf(_viewId);
            if (i < 0) return;
            float min = Mathf.Min(0f, StripW - _strip.sizeDelta.x);
            _scrollTo = Mathf.Clamp(StripW * 0.5f - (i * (CardW + CardGap) + CardW * 0.5f), min, 0f);
            _scrolling = true;
            _scroll.StopMovement();
        }

        void Update()
        {
            if (!Visible) return;
            float dt = Time.unscaledDeltaTime;
            Animate(dt);
            if (!_scrolling) return;
            if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)) { _scrolling = false; return; }
            var p = _strip.anchoredPosition;
            p.x = Mathf.Lerp(p.x, _scrollTo, 1f - Mathf.Exp(-dt * 12f));
            if (Mathf.Abs(p.x - _scrollTo) < 0.5f) { p.x = _scrollTo; _scrolling = false; }
            _strip.anchoredPosition = p;
        }

        static float Out(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t * t; }

        void Animate(float dt)
        {
            if (_slideT < 1f)
            {
                _slideT = Mathf.Min(1f, _slideT + dt / 0.45f);
                float e = Out(_slideT);
                _id.anchoredPosition = new Vector2(M - 150f * (1f - e), 236f);
                _idGroup.alpha = e;
            }
            if (_statT < 1f)
            {
                _statT = Mathf.Min(1f, _statT + dt / 0.9f);
                float e = Out(_statT);
                for (int i = 0; i < 4; i++) { _now[i] = Mathf.Lerp(_from[i], _to[i], e); _nowB[i] = Mathf.Lerp(_fromB[i], _toB[i], e); }
                ShowStats();
            }
            // YARIS uzerinden 3 saniyede bir gecen isik
            _pulse = Mathf.Repeat(_pulse + dt, 3f);
            float u = _pulse / 0.8f;
            _sweepS.canvasRenderer.SetAlpha(u < 1f ? Mathf.Sin(u * Mathf.PI) : 0f);
            _sweep.anchoredPosition = new Vector2((RaceW - 90f) * Mathf.Clamp01(u), 0f);
        }

        void ShowStats()
        {
            _val[0].text = Loc.Sec(_now[0]) + " " + Loc.T("unit.sec");
            _val[1].text = Loc.Sec(_now[1]) + " " + Loc.T("unit.sec");
            _val[2].text = Mathf.RoundToInt(GameSettings.SpeedValue(_now[2])) + " " + Loc.T(GameSettings.SpeedUnitKey);
            _val[3].text = Mathf.RoundToInt(_now[3]) + " " + Loc.T("unit.hp");
            for (int i = 0; i < 4; i++) _bar[i].rectTransform.sizeDelta = new Vector2(BarW * _nowB[i], 5f);
        }

        // ---------- ekran
        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            AudioSynth.I.Music(true);
            if (string.IsNullOrEmpty(_viewId) || arg as string == "first") _viewId = SaveSystem.P.SelectedCarId;
            if (arg is string && VehicleCatalog.Get((string)arg) != null) _viewId = (string)arg;
            if (_filter != 0 && !Pass(VehicleCatalog.Get(_viewId))) _filter = 0;
            RefreshAll();
            _slideT = 0f;
            _liftAsk = true;
            _liftTagId = null;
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
            _liftTagId = null;                     // para ya da dil degisti: etiket yeniden yazilir
            _dotDaily.gameObject.SetActive(Prog.DailyAvailable());
            _dotBonus.gameObject.SetActive(Prog.BonusRemainingMs() <= 0);
            _filterT[0].text = Loc.Upper(Loc.T("filter.all")) + " " + SaveSystem.P.Cars.Count + "/" + VehicleCatalog.All.Length;
            for (int i = 0; i < 4; i++)
            {
                _filterT[i].color = i == _filter ? UIX.Neon : UIX.Snow;
                _filterLine[i].gameObject.SetActive(i == _filter);
            }
        }

        void SetFilter(int f) { _filter = f; RefreshAll(); CenterCard(); }

        bool Pass(CarInfo c)
        {
            if (c == null || _filter == 0) return true;
            if (_filter == 1) return c.Class == CarClass.B;
            if (_filter == 2) return c.Class == CarClass.A;
            return c.Class == CarClass.S;
        }

        void BuildStrip()
        {
            UI.Clear(_strip);
            _edges.Clear();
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
            _order.Clear();
            foreach (var c in list) _order.Add(c.Id);
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                bool owned = p.Find(c.Id) != null;
                var rt = UI.Place(UI.Rect(_strip, "Car_" + c.Id), Anc.TL, i * (CardW + CardGap), 6, CardW, CardH);
                var im = UI.Img(rt, "Img", Anc.C, 0, 0, CardW, CardH, UI.CarSprite(c.Id), false);
                if (!owned) im.color = new Color(0.5f, 0.5f, 0.55f, 1f);
                UI.Box(rt, "Shade", Anc.BL, 0, 0, CardW, 64, Color.white).SetGradient(Pal.A(UIX.Coal, 0f), Pal.A(UIX.Coal, 0.97f));
                var nm = UI.Label(rt, "N", Anc.BL, 13, 6, CardW - 60f, 28, UI.FBlack, 19, owned ? UIX.Snow : UIX.Dim);
                nm.text = ShortName(c);
                var cl = UI.Label(rt, "C", Anc.BR, 13, 6, 34, 28, UI.FBlack, 21, c.Class == CarClass.S ? UIX.Neon : UIX.Snow, TextAnchor.MiddleRight);
                cl.text = c.Class.ToString();
                if (!owned) UI.Img(rt, "Lock", Anc.TR, 8, 8, 34, 34, UIX.Icon("kilit", "Icons/icon_ruhsat"));
                var ed = UI.Box(rt, "Edge", Anc.C, 0, 0, CardW, CardH, new Color(0, 0, 0, 0));
                _edges[c.Id] = ed;
                string id = c.Id;
                UI.Hit(rt, () => View(id));
            }
            _strip.sizeDelta = new Vector2(Mathf.Max(StripW, list.Count * (CardW + CardGap) - CardGap), 0);
            Mark();
        }

        /// <summary>Gorunen kart turuncu, kullanimdaki arac beyaz cerceveli.</summary>
        void Mark()
        {
            string used = SaveSystem.P.SelectedCarId;
            foreach (var kv in _edges)
            {
                bool on = kv.Key == _viewId;
                kv.Value.Border = on ? 5f : (kv.Key == used ? 3f : 1.5f);
                kv.Value.BorderColor = on ? UIX.Neon : (kv.Key == used ? Pal.A(UIX.Snow, 0.8f) : new Color(1f, 1f, 1f, 0.16f));
                kv.Value.SetVerticesDirty();
            }
        }

        static string ShortName(CarInfo c) { return c.Name.Replace("LR ", ""); }

        void View(string id)
        {
            bool changed = _viewId != id;
            _viewId = id;
            var p = SaveSystem.P;
            // sahip olunan araca gecince o arac kullanima girer: YARIS, YUKSELT ve GORUNUM ekrandaki aracla calisir
            if (p.Find(id) != null && p.SelectedCarId != id)
            {
                p.Select(id);
                Prog.Notify();
            }
            if (changed) _slideT = 0f;
            StartCoroutine(ShowCar(id, p.Find(id)));
            Mark();
            CenterCard();
            UpdateInfo();
        }

        IEnumerator ShowCar(string id, OwnedCar look)
        {
            var room = GarageRoom.I;
            _loadingSpin.SetActive(Stage.I.GarageCarId != id && (room == null || room.LiftCarId != id));   // liftten gelen arac zaten gorunuyor
            yield return Stage.I.ShowGarageCar(id, look);
            if (_liftAsk && GarageRoom.I != null) { _liftAsk = false; GarageRoom.I.RefreshLift(); }
            if (_viewId == id) _loadingSpin.SetActive(false);   // arada baska karta gecildiyse yazi onun yuklemesini bekler
        }

        void UpdateInfo()
        {
            var p = SaveSystem.P;
            var c = VehicleCatalog.Get(_viewId) ?? VehicleCatalog.Get(p.SelectedCarId);
            var own = p.Find(c.Id);
            var prof = CarTuning.Profile(c.Id);
            _name.text = ShortName(c);
            _cls.text = c.Class.ToString();
            _clsBox.SetFill(c.Class == CarClass.S ? UIX.Neon : UIX.Snow);
            _clsImg.sprite = UI.Sprite(UIX.ClassPath(c.Class));
            bool badge = _clsImg.sprite != null;
            _clsImg.color = badge ? Color.white : new Color(1f, 1f, 1f, 0f);
            _clsBox.gameObject.SetActive(!badge);
            _pr.text = Loc.T("pr.value", own != null ? UpgradeMath.PR(c, own.Levels, own.Pro) : c.StockPR);
            _desc.text = Loc.T("car.desc." + c.Id);
            _engine.text = Loc.Engine(prof.EngineLabel) + " \u00B7 " + Loc.T("drive." + prof.Drive.ToString().ToLowerInvariant()) + " \u00B7 " + Loc.Money((long)prof.MassKg) + " kg";
            // tork: guc kutusuyla ayni ayardan (yukseltmeler ve turbo dahil)
            float hpNow, nmNow;
            CarTuning.Peak(own != null ? CarTuning.Build(c.Id, own.Levels, own.Pro, own.ProSel) : CarTuning.Build(c.Id, new[] { 1, 1, 1, 1, 1, 1, 1, 1 }, new int[8]), out hpNow, out nmNow);
            _engine.text += " \u00B7 " + Mathf.RoundToInt(nmNow) + " Nm " + Loc.T("garage.torque");
            var st = own != null ? CarStats.For(c.Id, own.Levels, own.Pro, own.ProSel) : CarStats.Stock(c.Id);
            float[] v = { st.T400, st.Z100, st.Top, st.Hp };
            float[] b = { st.Accel01, Mathf.Clamp01((8f - st.Z100) / 5.9f), st.Speed01, Mathf.Clamp01(st.Hp / 1100f) };
            bool first = _to[0] <= 0f;
            for (int i = 0; i < 4; i++)
            {
                if (first) _now[i] = v[i];
                _from[i] = _now[i]; _fromB[i] = _nowB[i];
                _to[i] = v[i]; _toB[i] = Mathf.Max(0.04f, b[i]);
            }
            _statT = 0f;
            UpdateCare(own);
            UpdateRace(p, c, own);
        }

        void UpdateRace(PlayerProfile p, CarInfo c, OwnedCar own)
        {
            _rivalCard.SetActive(own != null);
            _priceCard.SetActive(own == null);
            if (own == null)
            {
                bool ev = c.PriceCurrency == Currency.Event;
                _priceT.text = PriceText(c);
                _priceSub.text = Loc.T(ev ? "career.title" : "car.locked");
                _priceIcon.sprite = UI.Sprite(ev ? UIX.Icon("kupa", "Icons/icon_kupa")
                    : (c.PriceCurrency == Currency.Gold ? UIX.Icon("altin", "Icons/icon_altin_kulce") : UIX.Icon("nakit", "Icons/icon_nakit_deste")));
                UI.SetKey(_raceT, ev ? "garage.event_car" : "garage.buy");
                return;
            }
            UI.SetKey(_raceT, "garage.race");
            int i = Mathf.Clamp(p.CareerIndex, 0, Career.Count - 1);
            bool done = p.CareerIndex >= Career.Count;
            int st = Mathf.Clamp(p.CareerStep, 0, Career.Steps - 1);
            var r = Career.Race(i, st);
            _rivalFace.sprite = UI.Sprite(UIX.RivalPortrait(i));
            _rivalFace.color = _rivalFace.sprite != null ? Color.white : new Color(1, 1, 1, 0);
            _rivalName.text = done ? Loc.T("career.complete_title") : Loc.Upper(r.Name);
            _rivalInfo.text = done ? Loc.T("career.title") : r.District + " \u00B7 " + ShortName(VehicleCatalog.Get(r.CarId)) + " \u00B7 " + Loc.T("pr.value", r.PR);
            _rivalNo.text = (done ? Career.TotalRaces : i * Career.Steps + st + 1) + "/" + Career.TotalRaces;
        }

        public static string PriceText(CarInfo c)
        {
            if (c.PriceCurrency == Currency.Cash) return Loc.T("cur.cash.n", Loc.Money(c.Price));
            if (c.PriceCurrency == Currency.Gold) return Loc.T("cur.gold.n", Loc.Money(c.Price));
            return Loc.T("garage.event_price");
        }

        void OnAction()
        {
            var c = VehicleCatalog.Get(_viewId);
            if (c == null) return;
            if (SaveSystem.P.Find(c.Id) != null) { UIRoot.I.Go("modes"); return; }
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
                    SaveSystem.P.Select(c.Id);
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
