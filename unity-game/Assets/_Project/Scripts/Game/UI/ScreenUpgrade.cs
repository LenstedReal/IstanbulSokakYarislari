// LR / Istanbul Sokak Yarislari - YUKSELT: 8 parca (Lv 1-10) + PRO AYAR A/B/C; PERFORMANS / DETAYLAR sekmeleri,
// yesil artis degerleri, parca ikonlari (Icons/set). KISISELLESTIR: boya, serit, cikartma, plaka, jant, kaliper, neon, duman...
using System.Collections.Generic;
using LR.Economy;
using LR.SharedPhysics;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class ScreenUpgrade : UIScreen
    {
        int _sel;
        int _tab, _sub;      // _sub: secili alt parca (0..2)
        readonly List<Shape> _rows = new List<Shape>();
        readonly List<Text> _rowLv = new List<Text>();
        readonly List<Shape[]> _pips = new List<Shape[]>();
        readonly List<Text[]> _proTags = new List<Text[]>();
        Text _partName, _partDesc, _cost, _prNow, _prNext, _cards, _carName;
        Image _partIcon, _costIco;
        // parca sirasi: Motor, Aktarma, Turbo, Nitro, Lastik, Suspansiyon, Fren, Aerodinamik
        static readonly string[] PartIcons = UIX.PartIcons;
        static readonly Color RowTop = Pal.Hex("1A1A21", 0.7f), RowBot = Pal.A(UIX.Carbon, 0.7f);
        RectTransform _detail, _listBox, _detBox;
        Button _upBtn, _proBtn, _tabPerf, _tabDet;

        protected override void Build()
        {
            UI.FullDim(Root, 0.5f).raycastTarget = false;
            var col = MetaLay.Mid(Root, 1860);
            UI.Box(col, "Mark", Anc.TL, 16, 114, 12, 60, UIX.Neon, 18f);
            UI.L(col, "upgrade.title", Anc.TL, 50, 104, 760, 50, UI.FBlack, 42, UIX.Snow, TextAnchor.MiddleLeft, true);
            _carName = UI.Label(col, "Car", Anc.TL, 50, 154, 600, 32, UI.FXB, 22, UIX.Neon);
            Swipe.On(Root, d => Select((_sel + d + 8) % 8));
            bool icons = UIX.Has("Icons/set/" + PartIcons[0]);
            var list = UIX.GlassPanel(col, "Parts", Anc.TL, 0, 200, 820, 840);
            _listBox = list.rectTransform;
            for (int i = 0; i < 8; i++)
            {
                int k = i;
                var row = UIX.GlassRow(list.transform, "Row" + i, Anc.TL, 18, 18 + i * 102, 784, 92, UIX.Crimson);
                if (icons) UI.Img(row.transform, "Ico", Anc.ML, 16, 0, 58, 58, "Icons/set/" + PartIcons[i]);
                UI.L(row.transform, "part." + i, Anc.ML, icons ? 82 : 22, 0, icons ? 166 : 230, 70, UI.FXB, 20, UIX.Snow, TextAnchor.MiddleLeft, true);
                var lv = UI.Label(row.transform, "Lv", Anc.ML, 258, 0, 84, 70, UI.FBlack, 24, UIX.Snow);
                var pips = new Shape[9];         // 3 alt parca x 3 asama
                for (int p = 0; p < 9; p++) pips[p] = UI.Box(row.transform, "P" + p, Anc.ML, 346 + p * 25 + (p - p % 3) / 3 * 10, 0, 20, 30, new Color(1, 1, 1, 0.12f), 5f);
                var pros = new Text[3];
                for (int p = 0; p < 3; p++)
                {
                    var pb = UI.Box(row.transform, "Pro" + p, Anc.MR, 20 + (2 - p) * 54, 0, 46, 40, new Color(1, 1, 1, 0.06f), 0f, 8f);
                    pb.Border = 1.5f; pb.BorderColor = new Color(1f, 1f, 1f, 0.16f);
                    pros[p] = UI.Label(pb.transform, "T", Anc.C, 0, 0, 46, 40, UI.FBlack, 20, Pal.Grey, TextAnchor.MiddleCenter);
                    pros[p].text = ((char)('A' + p)).ToString();
                }
                UI.Hit(row.rectTransform, () => Select(k));
                _rows.Add(row); _rowLv.Add(lv); _pips.Add(pips); _proTags.Add(pros);
            }

            var det = UIX.GlassPanel(col, "Detail", Anc.TR, 0, 120, 1010, 920);
            _detBox = det.rectTransform;
            _tabPerf = UI.Button(det.transform, "upgrade.tab_perf", Anc.TL, 28, 22, 260, 58, UI.Btn.TabOn, () => SetTab(0), 20, 12f);
            _tabDet = UI.Button(det.transform, "upgrade.tab_details", Anc.TL, 298, 22, 260, 58, UI.Btn.Tab, () => SetTab(1), 20, 12f);
            _cards = UI.Label(det.transform, "Cards", Anc.TR, 28, 26, 400, 50, UI.FXB, 20, UIX.Gold, TextAnchor.MiddleRight);
            var pi = UI.Place(UI.Rect(det.transform, "PartIco"), Anc.TL, 32, 96, 64, 64);
            _partIcon = pi.gameObject.AddComponent<Image>();
            _partIcon.preserveAspect = true; _partIcon.raycastTarget = false; _partIcon.color = new Color(1, 1, 1, 0);
            _partName = UI.Label(det.transform, "Part", Anc.TL, icons ? 110 : 32, 100, icons ? 820 : 900, 56, UI.FBlack, 38, UIX.Snow);
            _partDesc = UI.Label(det.transform, "Desc", Anc.TL, 32, 154, 930, 64, UI.FBold, 21, Pal.Grey, TextAnchor.UpperLeft);
            _detail = UI.Rect(det.transform, "Rows");
            UI.Place(_detail, Anc.TL, 32, 222, 936, 456);
            var prBox = UIX.GlassRow(det.transform, "PR", Anc.BL, 32, 130, 440, 90, UIX.Neon, 0.6f);
            UI.L(prBox.transform, "upgrade.pr", Anc.TL, 18, 8, 200, 30, UI.FBold, 18, Pal.Grey, TextAnchor.MiddleLeft, true);
            _prNow = UI.Label(prBox.transform, "Now", Anc.BL, 18, 6, 150, 50, UI.FBlack, 40, Color.white);
            _prNext = UI.Label(prBox.transform, "Next", Anc.BL, 170, 6, 256, 50, UI.FBlack, 38, UIX.Neon);
            _cost = UI.Label(det.transform, "Cost", Anc.BR, 32, 150, 376, 50, UI.FBlack, 38, UIX.Snow, UIX.Has("Icons/set/nakit") ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            _costIco = UI.Img(det.transform, "CostIco", Anc.BR, 414, 152, 46, 46, UIX.Icon("nakit"));
            _upBtn = UI.Button(det.transform, "upgrade.do", Anc.BR, 32, 34, 430, 90, UI.Btn.Gold, DoUpgrade, 34);
            _proBtn = UI.Button(det.transform, "upgrade.pro", Anc.BL, 32, 34, 440, 90, UI.Btn.Dark, DoPro, 26);
            Prog.Changed += () => { if (isActiveAndEnabled && Root.gameObject.activeInHierarchy) Refresh(); };
        }

        public override void OnShow(object arg)
        {
            Stage.I.EnterGarage();
            Stage.I.HideGarageCar(true);
            Select(_sel);
            SlideIn.Play(_listBox, -240f, 0f, 0f);
            SlideIn.Play(_detBox, 240f, 0f, 0.06f);
        }

        public override void OnHide() { Stage.I.HideGarageCar(false); }

        void Select(int i)
        {
            _sel = i;
            var o = Own;
            _sub = o == null ? 0 : Mathf.Max(0, UpgradeMath.LowestSub(o.Subs, i));   // en geride kalan alt parca secili gelir
            Refresh();
        }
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
                for (int k = 0; k < 9; k++) _pips[i][k].SetFill(k % 3 < own.Subs[i * 3 + (k - k % 3) / 3] ? (lv >= 10 ? UIX.Gold : UIX.Neon) : new Color(1, 1, 1, 0.12f));
                // takili ayar turuncu, acik olan beyaz, kilitli soluk
                for (int k = 0; k < 3; k++) _proTags[i][k].color = own.ProSel[i] == k + 1 ? UIX.Neon : (Ledger.HasPro(own, i, k + 1) ? UIX.Snow : new Color(1, 1, 1, 0.25f));
                _rows[i].Border = i == _sel ? 2f : 1f;
                _rows[i].BorderColor = i == _sel ? UIX.Neon : new Color(1f, 1f, 1f, 0.07f);
                _rows[i].StripeColor = i == _sel ? UIX.Neon : new Color(1f, 1f, 1f, 0.18f);
                if (i == _sel) _rows[i].SetGradient(Pal.A(UIX.Neon, 0.26f), Pal.A(UIX.Coal, 0.80f));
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

            bool part = _tab == 0;   // DETAYLAR sekmesi parcayi degil araci anlatir: parca basligi yerine satirlar yukaridan baslar
            _partIcon.gameObject.SetActive(part); _partName.gameObject.SetActive(part); _partDesc.gameObject.SetActive(part);
            UI.Place(_detail, Anc.TL, 32, part ? 222 : 98, 936, part ? 456 : 590);   // iki satirlik aciklama kartlara binmez
            UI.Clear(_detail);
            var a = CarStats.For(own.Id, own.Levels, own.Pro, own.ProSel);
            var b = CarStats.For(own.Id, next, nextPro, own.ProSel);
            if (_tab == 0)
            {
                for (int k = 0; k < UpgradeMath.SubCount; k++) SubCard(k, own.Subs[sel * 3 + k]);
                Cell(0, "stat.t400", Loc.Sec(a.T400) + " " + Loc.T("unit.sec"), Delta(a.T400 - b.T400, true));
                Cell(1, "stat.z100", Loc.Sec(a.Z100) + " " + Loc.T("unit.sec"), Delta(a.Z100 - b.Z100, true));
                Cell(2, "stat.top", Mathf.RoundToInt(GameSettings.SpeedValue(a.Top)) + " " + Loc.T(GameSettings.SpeedUnitKey), DeltaI(GameSettings.SpeedValue(b.Top) - GameSettings.SpeedValue(a.Top)));
                Cell(3, "stat.hp", Mathf.RoundToInt(a.Hp) + " " + Loc.T("unit.hp"), DeltaI(b.Hp - a.Hp));
                UI.L(_detail, maxed ? "pro.head" : "pro.locked", Anc.TL, 4, 274, 920, 30, UI.FXB, 18, maxed ? UIX.Neon : UIX.Dim, TextAnchor.MiddleLeft);
                for (int k = 1; k <= 3; k++) ProCard(k, Ledger.HasPro(own, sel, k), own.ProSel[sel], maxed);
            }
            else
            {
                // teknik deger + oyuncuya ne anlattigi (tek satir)
                var prof = CarTuning.Profile(own.Id);
                var spec = CarTuning.Build(own.Id, own.Levels, own.Pro, own.ProSel);
                float hp, nm, hpRpm, nmRpm;
                CarTuning.Peak(spec, out hp, out nm, out hpRpm, out nmRpm);
                string drv = prof.Drive.ToString().ToLowerInvariant();
                spec.TrackLengthM = 800f;
                float t800 = ReferenceDriver.PerfectRunTime(spec, 1f);
                Info(0, "detail.engine", Loc.Engine(prof.EngineLabel), Loc.T("detail.engine.tip", spec.GearRatios.Length, Loc.Sec(spec.ShiftTimeSec)), "ecu");
                Info(1, "stat.hp", Mathf.RoundToInt(hp) + " " + Loc.T("unit.hp") + " · " + Rpm(hpRpm), Loc.T("detail.hp.tip"), "motor");
                Info(2, "bet.torque", Mathf.RoundToInt(nm) + " Nm · " + Rpm(nmRpm), Loc.T("detail.torque.tip"), "turbo");
                Info(3, "detail.mass", Loc.Money((long)spec.MassKg) + " kg · " + Loc.T("detail.mass.per", (spec.MassKg / Mathf.Max(1f, hp)).ToString("0.0", Loc.Culture)), Loc.T("detail.mass.tip"), "agirlik");
                Info(4, "detail.drive", Loc.T("drive." + drv), Loc.T("detail.drive." + drv), "jant");
                Info(5, "detail.grip", Loc.T("detail.grip.v", spec.TireFriction.ToString("0.00", Loc.Culture)), Loc.T("detail.grip.tip"), "lastik");
                Info(6, "detail.race", "400 m " + Loc.Sec(a.T400) + " · 800 m " + Loc.Sec(t800) + " " + Loc.T("unit.sec"), Loc.T("detail.race.tip"), "bayrak");
            }

            if (!maxed)
            {
                long cost = UpgradeMath.LevelCost(car.Class, lvNow);
                _cost.text = Loc.Money(cost);
                _cost.color = p.Cash < cost ? Pal.Red2 : UIX.Snow;   // jeton yetmiyorsa kirmizi
                _upBtn.interactable = own.Subs[sel * 3 + _sub] < UpgradeMath.SubStages;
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
            int nextV = 1; while (nextV < UpgradeMath.ProTiers && Ledger.HasPro(own, sel, nextV)) nextV++;
            UI.SetLabel(_proBtn, own.Pro[sel] >= UpgradeMath.ProTiers ? "upgrade.pro_done" : "upgrade.pro", ((char)('A' + nextV - 1)).ToString());
        }

        string Delta(float improve, bool lowerBetter)
        {
            if (Mathf.Abs(improve) < 0.0005f) return "";
            return (improve > 0 ? "−" : "+") + Mathf.Abs(improve).ToString("0.000", Loc.Culture);
        }
        string DeltaI(float d) { int v = Mathf.RoundToInt(d); return v == 0 ? "" : (v > 0 ? "+" + v : v.ToString()); }

        static string Rpm(float v) { return Loc.T("detail.rpm", Loc.Money(Mathf.RoundToInt(v / 50f) * 50)); }

        /// <summary>Arac bilgisi satiri: ad, teknik deger, sagda oyuncunun anlayacagi aciklama.</summary>
        void Info(int i, string key, string val, string tip, string icon)
        {
            var r = UIX.GlassRow(_detail, "I" + i, Anc.TL, 0, i * 84, 936, 76, Pal.A(UIX.Neon, i % 2 == 0 ? 0.9f : 0.45f), i % 2 == 0 ? 0.6f : 0.45f);
            bool ic = UIX.Has("Icons/set/" + icon);
            if (ic) UI.Img(r.transform, "Ico", Anc.ML, 14, 0, 40, 40, "Icons/set/" + icon);
            UI.L(r.transform, key, Anc.TL, 66, 9, 470, 24, UI.FXB, 17, UIX.Dim, TextAnchor.MiddleLeft, true);
            var v = UI.Label(r.transform, "V", Anc.TL, 66, 34, 470, 34, UI.FBlack, 24, UIX.Snow, TextAnchor.MiddleLeft);
            v.text = val;
            var d = UI.Label(r.transform, "Tip", Anc.MR, 16, 0, 380, 66, UI.FBold, 18, Pal.Grey, TextAnchor.MiddleLeft);
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            d.text = tip;
        }

        /// <summary>Alt parca karti: ad ve asama halkalari S-1-2-3. Dokununca secilir, YUKSELT onu bir asama ilerletir.</summary>
        void SubCard(int k, int stage)
        {
            bool on = k == _sub, full = stage >= UpgradeMath.SubStages;
            var c = UIX.GlassRow(_detail, "Sub" + k, Anc.TL, k * 316, 0, 304, 108, on ? UIX.Neon : new Color(1f, 1f, 1f, 0.18f), on ? 0.9f : 0.5f);
            c.Border = on ? 2f : 1f; c.BorderColor = on ? UIX.Neon : new Color(1f, 1f, 1f, 0.10f);
            UI.L(c.transform, "sub." + (_sel * 3 + k), Anc.TL, 20, 8, 270, 32, UI.FXB, 20, UIX.Snow, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < 4; i++)
            {
                bool got = i <= stage, nxt = i == stage + 1;
                if (i > 0) UI.Box(c.transform, "Ln" + i, Anc.TL, 20 + i * 66 - 26, 66, 26, 4, got ? (full ? UIX.Gold : UIX.Neon) : new Color(1f, 1f, 1f, 0.14f));
                var d = UI.Box(c.transform, "D" + i, Anc.TL, 20 + i * 66, 48, 40, 40, got ? (full ? UIX.Gold : UIX.Neon) : new Color(1f, 1f, 1f, 0.06f), 0f, 10f);
                if (nxt && on) { d.Border = 2f; d.BorderColor = UIX.Snow; }
                UI.Label(d.transform, "T", Anc.C, 0, 0, 40, 40, UI.FBlack, 20, got ? UIX.Coal : UIX.Dim, TextAnchor.MiddleCenter).text = i == 0 ? "S" : i.ToString();
            }
            UI.Hit(c.rectTransform, () => { _sub = k; Refresh(); });
        }

        /// <summary>Kisa olcum kutusu (2 x 2): ad, deger, yukseltince degisim.</summary>
        void Cell(int i, string key, string val, string delta)
        {
            var r = UIX.GlassRow(_detail, "C" + i, Anc.TL, i % 2 * 474, 122 + (i >> 1) * 74, 462, 66, Pal.A(UIX.Neon, 0.6f), 0.5f);
            UI.L(r.transform, key, Anc.ML, 18, 0, 170, 50, UI.FXB, 17, UIX.Dim, TextAnchor.MiddleLeft, true);
            UI.Label(r.transform, "V", Anc.ML, 188, 0, 170, 50, UI.FBlack, 24, UIX.Snow, TextAnchor.MiddleLeft).text = val;
            UI.Label(r.transform, "D", Anc.MR, 14, 0, 100, 50, UI.FBlack, 20, UIX.Neon, TextAnchor.MiddleRight).text = delta;
        }

        /// <summary>Pro ayar karti: A kalkis, B denge, C son hiz. Ucu ust uste binmez, biri takilir.</summary>
        void ProCard(int v, bool has, int worn, bool ready)
        {
            bool on = worn == v, next = ready && !has;      // acilacak ayari oyuncu secer; ayni anda yalniz biri takilidir
            var c = UIX.GlassRow(_detail, "Pro" + v, Anc.TL, (v - 1) * 316, 314, 304, 138, on ? UIX.Neon : new Color(1f, 1f, 1f, has ? 0.35f : 0.14f), on ? 0.95f : 0.5f);
            c.Border = on ? 2f : 1f; c.BorderColor = on ? UIX.Neon : new Color(1f, 1f, 1f, 0.10f);
            float al = has || next ? 1f : 0.45f;
            var lt = UI.Box(c.transform, "Lt", Anc.TL, 16, 14, 44, 44, on ? UIX.Neon : new Color(1f, 1f, 1f, 0.08f), 0f, 10f);
            UI.Label(lt.transform, "T", Anc.C, 0, 0, 44, 44, UI.FBlack, 26, on ? UIX.Coal : Pal.A(UIX.Snow, al), TextAnchor.MiddleCenter).text = ((char)('A' + v - 1)).ToString();
            UI.L(c.transform, "pro.name." + v, Anc.TL, 72, 10, 226, 28, UI.FBlack, 21, Pal.A(UIX.Snow, al), TextAnchor.MiddleLeft, true);
            UI.L(c.transform, on ? "pro.on" : (has ? "pro.wear" : (next ? "pro.open" : "pro.lock")), Anc.TL, 72, 36, 226, 22, UI.FXB, 15, on || next ? UIX.Neon : UIX.Dim, TextAnchor.MiddleLeft, true);
            var t = UI.L(c.transform, "pro.tip." + v, Anc.TL, 16, 66, 274, 64, UI.FBold, 17, Pal.A(Pal.Grey, al), TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (has) UI.Hit(c.rectTransform, () => Wear(on ? 0 : v));
            else if (next) UI.Hit(c.rectTransform, () => OpenPro(v));
        }

        void Wear(int v)
        {
            if (Ledger.SelectPro(SaveSystem.P, Own.Id, (Part)_sel, v) != TxResult.Ok) return;
            AudioSynth.I.Play(Sfx.Confirm);
            Prog.Notify();
            SaveSystem.SaveNow();
        }

        void DoUpgrade()
        {
            var own = Own;
            var r = Ledger.UpgradeSub(SaveSystem.P, own.Id, (Part)_sel, _sub);
            if (r == TxResult.Ok)
            {
                AudioSynth.I.Play(Sfx.Upgrade);
                Prog.Report(Stat.Upgrade);
                if (own.Subs[_sel * 3 + _sub] >= UpgradeMath.SubStages) _sub = Mathf.Max(0, UpgradeMath.LowestSub(own.Subs, _sel));
                Prog.Notify();
                SaveSystem.SaveNow();
            }
            else UIRoot.I.TxError(r);
        }

        void DoPro()
        {
            for (int v = 1; v <= UpgradeMath.ProTiers; v++) if (!Ledger.HasPro(Own, _sel, v)) { OpenPro(v); return; }
        }

        void OpenPro(int v)
        {
            var own = Own;
            var car = VehicleCatalog.Get(own.Id);
            long cost = (long)(UpgradeMath.LevelCost(car.Class, UpgradeMath.MaxLevel - 1) * 1.5);
            UIRoot.I.Confirm("upgrade.pro_title", Loc.T("upgrade.pro_body", Loc.T("part." + _sel) + " \u00B7 " + Loc.T("pro.name." + v), Loc.Money(cost)), "upgrade.pro_confirm", () =>
            {
                var r = Ledger.UpgradePro(SaveSystem.P, own.Id, (Part)_sel, v);
                if (r == TxResult.Ok) { AudioSynth.I.Play(Sfx.Upgrade); Prog.Notify(); SaveSystem.SaveNow(); }
                else UIRoot.I.TxError(r);
            }, UI.Btn.Gold);
        }
    }

    public sealed class ScreenCustomize : UIScreen
    {
        int _tab;
        RectTransform _grid, _strip;
        readonly List<Button> _tabs = new List<Button>();
        Text _hint;
        GameObject _hintBox;
        Button _buy;
        Text _carName;
        RectTransform _tabStrip, _row;
        const float TabStep = 212f;
        float _scrollX;            // genis renk seridinin yeri yenilemede korunur
        string _plateTry;          // arac ustunde denenen plaka yazisi
        string _pend;   // onizlenen, henuz alinmamis secim
        static readonly string[] Paints = { "", "#C4121F", "#7A0A12", "#E8E9EC", "#1B1E24", "#0F3D91", "#1E88E5", "#00B8D4", "#2C5E3A", "#7CB342", "#C8A13A", "#FF8A1F", "#FFD600", "#4A2B6B", "#9E9E9E", "#5D4037",
            "#FF3D00", "#FF6A1A", "#F8BBD0", "#EC407A", "#00695C", "#26C6DA", "#AEEA00", "#263238", "#8D1B3D", "#3F51B5" };
        static readonly string[] Rims = { "", "#C9CDD3", "#16181D", "#B8892E", "#C4121F", "#E8E9EC", "#1E88E5", "#3A3D44", "#FF6A1A", "#22E56A", "#B040FF", "#FFD600", "#00E5FF" };
        static readonly string[] Calipers = { "", "#E6192E", "#FFD600", "#1E88E5", "#22E56A", "#FF8A1F", "#E8E9EC", "#16181D", "#FF4FC3", "#B040FF", "#00E5FF", "#C8A13A" };
        static readonly string[] Aeros = { "", "#16181D", "#C4121F", "#E8E9EC", "#B8892E", "#1E88E5", "#FF6A1A", "#FFD600", "#22E56A", "#4A2B6B", "#5D4037" };
        public const long PaintCost = 15000, RimCost = 8000, CaliperCost = 5000, AeroCost = 10000, RideCost = 6000, StickerCost = 7000, TintCost = 5000, SeatCost = 6000, NeonCost = 12000, LightCost = 7000, FinishCost = 9000, StripeCost = 9000, SmokeCost = 6000;
        static readonly string[] FinishKeys = { "custom.gloss", "custom.metallic", "custom.matte", "custom.pearl" };
        static readonly string[] Seats = { "", "#16181D", "#8B2A1E", "#C4121F", "#D8C7A8", "#E8E9EC", "#0F3D91", "#5D4037" };
        static readonly string[] Neons = { "", "#FF1744", "#FF8A1F", "#FFD600", "#22E56A", "#00E5FF", "#2979FF", "#B040FF", "#FF4FC3", "#FFFFFF", "#AEEA00", "#00FFC8", "#FF3D00" };
        static readonly string[] Stripes = { "", "#F4F5F8", "#16181D", "#FF6A1A", "#C4121F", "#FFD600", "#1E88E5", "#22E56A", "#B8892E", "#9E9E9E", "#B040FF", "#FF4FC3" };
        static readonly string[] Smokes = { "", "#FFFFFF", "#FF6A1A", "#FF1744", "#FFD600", "#22E56A", "#00E5FF", "#2979FF", "#B040FF", "#FF4FC3", "#30343C" };
        // sekmelerin ekrandaki sirasi (numaralar kayitta kullanilir, degismez)
        static readonly int[] Order = { 0, 10, 12, 5, 11, 1, 2, 3, 4, 6, 7, 8, 9, 13 };
        const int PlateTab = 11;
        static readonly string[] Lights = { "", "#FFD600", "#FF8A1F", "#FF4FC3", "#B040FF", "#2979FF", "#00E5FF", "#22E56A" };

        protected override void Build()
        {
            string[] t = { "custom.paint", "custom.rims", "custom.calipers", "custom.aero", "custom.ride", "custom.sticker", "custom.tint", "custom.seat", "custom.neon", "custom.light", "custom.finish", "custom.plate", "custom.stripe", "custom.smoke" };
            ScrollRect sr;
            _tabStrip = UI.HScroll(Root, "Tabs", Anc.BC, 0, 198, 1860, 68, out sr);
            _tabStrip.sizeDelta = new Vector2(t.Length * TabStep - 8f, 0f);
            for (int i = 0; i < t.Length; i++) _tabs.Add(null);
            for (int i = 0; i < Order.Length; i++)
            {
                int k = Order[i];
                _tabs[k] = UI.Button(_tabStrip, t[k], Anc.ML, i * TabStep, 0, TabStep - 8f, 62, UI.Btn.Tab, () => Tab(System.Array.IndexOf(Order, k)), 20);
            }
            // baslik: hangi ekran, hangi arac
            var top = UIX.Center(Root);
            var hd = UI.Box(top, "Head", Anc.TL, 40, 98, 620, 108, Color.white, 0f, 14f);
            hd.SetGradient(Pal.A(UIX.Coal, 0.86f), Pal.A(UIX.Coal, 0.72f));
            UIX.Title(top, "custom.title", 40, 104, 760);
            _carName = UI.Label(top, "Car", Anc.TL, 76, 162, 700, 34, UI.FXB, 22, UIX.Neon);
            UI.Shadow(_carName);
            Flick.On(Root, d => Tab((System.Array.IndexOf(Order, _tab) + d + Order.Length) % Order.Length));
            var pn = UIX.GlassPanel(Root, "Swatches", Anc.BC, 0, 20, 1860, 170);
            _strip = pn.rectTransform;
            _grid = UI.Rect(pn.transform, "Grid");
            UI.Place(_grid, Anc.TL, 24, 20, 1810, 130);
            // fiyat ve UYGULA renk panelinin sag kenarina hizali (genis ekranda koseye kacmaz)
            var mid = UIX.Center(Root, 1860);
            var hb = UIX.NeonBox(mid, "HintBox", Anc.BR, 10, 280, 640, 56);
            hb.raycastTarget = false;
            _hintBox = hb.gameObject;
            _hint = UI.Label(hb.transform, "Hint", Anc.C, 0, 0, 590, 48, UI.FBlack, 22, UIX.Snow, TextAnchor.MiddleCenter);
            _buy = UI.Button(mid, "custom.apply", Anc.BR, 10, 276, 500, 72, UI.Btn.Gold, Buy, 24);
        }

        public override void OnShow(object arg)
        {
            _pend = null; _plateTry = null; _scrollX = 0f;
            Stage.I.EnterGarage();
            Stage.I.GarageScreenShift = 0f; Stage.I.GarageLookY = 0.45f;   // alttaki renk paneli arabayi kapatmasin
            var p = SaveSystem.P;
            StartCoroutine(Stage.I.ShowGarageCar(p.SelectedCarId, p.Find(p.SelectedCarId)));
            Refresh();
            SlideIn.Play(_strip, 0f, -190f, 0.05f);
        }

        public override void OnHide() { CancelPreview(); Stage.I.GarageScreenShift = 0f; Stage.I.GarageLookY = Stage.MenuLookY; }

        void Refresh()
        {
            for (int i = 0; i < _tabs.Count; i++) UI.SetStyle(_tabs[i], i == _tab ? UI.Btn.TabOn : UI.Btn.Tab);
            if (_row != null && _row != _grid) _scrollX = _row.anchoredPosition.x;
            _row = null;
            UI.Clear(_grid);
            var p = SaveSystem.P;
            var own = p.Find(p.SelectedCarId);
            if (own == null) return;
            _carName.text = VehicleCatalog.Get(own.Id).Name;
            _buy.gameObject.SetActive(_pend != null);
            _hintBox.SetActive(_pend == null);
            if (_pend != null)
            {
                if (Owns(own, _tab, _pend)) UI.SetLabel(_buy, "custom.apply_free");
                else UI.SetLabel(_buy, "custom.apply", Loc.Money(CostOf(_tab)));
            }
            if (_tab == PlateTab) { PlateEditor(own); return; }
            if ((_tab >= 4 && _tab <= 6) || _tab == 10)
            {
                bool tint = _tab == 6, fin = _tab == 10, ride = _tab == 4 || tint || fin;   // ikisi de kademe kutusu
                int cnt = fin ? CarRig.FinishCount : tint ? CarRig.TintLevels : (ride ? CarRig.RideLevels : CarRig.StickerCount + 1);
                long c2 = CostOf(_tab);
                UI.SetKey(_hint, "custom.cost", Loc.T("cur.cash.n", Loc.Money(c2)));
                float ox;
                var row = Row(ride ? cnt * 232f - 12f : 132f + (cnt - 1) * 312f - 12f, out ox);
                for (int i = 0; i < cnt; i++)
                {
                    int v = i;
                    float w = ride ? 220f : (i == 0 ? 120f : 300f);
                    float x = ox + (ride ? i * 232f : (i == 0 ? 0f : 132f + (i - 1) * 312f));
                    var sw = UI.Box(row, "V" + i, Anc.ML, x, 0, w, 100, Pal.Hex("1D2029"), 0f, 12f);
                    Frame(sw, own, v.ToString());
                    if (ride)
                    {
                        var lt = UI.Label(sw.transform, "T", Anc.C, 0, 0, w - 16, 90, UI.FXB, 24, Color.white, TextAnchor.MiddleCenter);
                        lt.text = fin ? Loc.T(FinishKeys[i]) : i == 0 ? Loc.T("custom.factory") : tint ? Loc.T("custom.tint." + i) : "-" + (i * 1.5f).ToString("0.#", Loc.Culture) + " cm";
                    }
                    else if (i == 0) UI.L(sw.transform, "custom.none", Anc.C, 0, 0, w - 12, 90, UI.FXB, 20, Color.white, TextAnchor.MiddleCenter, true);
                    else UI.Img(sw.transform, "I", Anc.C, 0, 0, w - 16, (w - 16) / 4f, "Brand/cikartma_" + i);
                    UI.Hit(sw.rectTransform, () => Preview(v.ToString()));
                }
                return;
            }
            string[] set = _tab == 12 ? Stripes : _tab == 13 ? Smokes : _tab == 0 ? Paints : (_tab == 1 ? Rims : (_tab == 2 ? Calipers : (_tab == 3 ? Aeros : (_tab == 7 ? Seats : (_tab == 8 ? Neons : Lights)))));
            long cost = CostOf(_tab);
            UI.SetKey(_hint, "custom.cost", Loc.T("cur.cash.n", Loc.Money(cost)));
            float sx;
            var line = Row(set.Length * 112f - 12f, out sx);
            for (int i = 0; i < set.Length; i++)
            {
                string hex = set[i];
                var sw = UI.Box(line, "S" + i, Anc.ML, sx + i * 112, 0, 100, 100, hex == "" ? Pal.Hex("1D2029") : Pal.Hex(hex), 0f, 12f);
                Frame(sw, own, hex);
                if (hex == "")
                {
                    var t = UI.L(sw.transform, _tab == 12 ? "custom.none" : "custom.factory", Anc.C, 0, 0, 94, 96, UI.FXB, 17, Color.white, TextAnchor.MiddleCenter, true);
                }
                UI.Hit(sw.rectTransform, () => Preview(hex));
            }
        }

        /// <summary>Bolume gecer ve sekmesini gorunur yere kaydirir.</summary>
        void Tab(int place)
        {
            CancelPreview();
            _tab = Order[place]; _row = null; _scrollX = 0f;
            float view = 1860f, min = Mathf.Min(0f, view - _tabStrip.sizeDelta.x);
            _tabStrip.anchoredPosition = new Vector2(Mathf.Clamp(view * 0.5f - (place + 0.5f) * TabStep, min, 0f), 0f);
            Refresh();
        }

        /// <summary>Kutu sirasi: panele sigiyorsa ortali, sigmiyorsa yatay kayar.</summary>
        RectTransform Row(float width, out float x0)
        {
            if (width <= 1810f) { x0 = (1810f - width) * 0.5f; _row = _grid; return _grid; }
            ScrollRect sr;
            var c = UI.HScroll(_grid, "Row", Anc.TL, 0, 0, 1810, 130, out sr);
            c.sizeDelta = new Vector2(width + 8f, 0f);
            c.anchoredPosition = new Vector2(Mathf.Clamp(_scrollX, 1810f - width - 8f, 0f), 0f);
            x0 = 4f; _row = c;
            return c;
        }

        // ---------- plaka: oyuncu yazar, aracta gorur; satin alma magazadan (Store)
        void PlateEditor(OwnedCar own)
        {
            _buy.gameObject.SetActive(false);
            _hintBox.SetActive(true);
            _hint.text = Loc.T("plate.hint", PlateRules.Max);
            string now = _plateTry ?? own.PlateText;
            var box = UI.Box(_grid, "Plate", Anc.ML, 0, 0, 620, 126, Pal.Hex("111317"), 0f, 0f);
            box.Border = 5f; box.BorderColor = Pal.Hex("E8ECF0"); box.raycastTarget = true;
            var t = UI.Label(box.transform, "T", Anc.C, 0, 0, 580, 100, UI.FBlack, 62, Pal.Hex("E8ECF0"), TextAnchor.MiddleCenter);
            t.supportRichText = false; t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ph = UI.L(box.transform, "plate.write", Anc.C, 0, 0, 580, 100, UI.FBlack, 34, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter);
            var f = box.gameObject.AddComponent<InputField>();
            f.targetGraphic = box; f.textComponent = t; f.placeholder = ph;
            f.characterLimit = PlateRules.Max;
            f.text = now;
            UI.Button(_grid, "plate.try", Anc.ML, 640, 0, 380, 100, UI.Btn.Dark, () => TryPlate(f.text), 24);
            var b = UI.Button(_grid, "", Anc.ML, 1040, 0, 450, 100, UI.Btn.Gold, () => BuyPlate(f.text), 0);
            UI.L(b.transform, "plate.buy", Anc.TC, 0, 12, 410, 42, UI.FBlack, 27, UIX.Coal, TextAnchor.MiddleCenter, true).raycastTarget = false;
            UI.Label(b.transform, "P", Anc.BC, 0, 10, 410, 32, UI.FXB, 22, UIX.Coal, TextAnchor.MiddleCenter).text = Store.Price(Store.Plate);
            var back = UI.Button(_grid, "plate.reset", Anc.ML, 1510, 0, 300, 100, UI.Btn.Dark, () =>
            {
                _plateTry = null;
                if (own.PlateText != "") { own.PlateText = ""; Prog.Notify(); }
                Show(own); Refresh();
            }, 20);
            back.interactable = now != "";
        }

        string TryPlate(string raw)
        {
            string s = PlateRules.Clean(raw, Loc.Lang == "tr");
            if (s == null) { UIRoot.I.Toast("plate.bad"); return null; }
            _plateTry = s;
            var own = Own;
            if (own != null) { var look = Copy(own); look.PlateText = s; Show(look); }
            Refresh();
            return s;
        }

        void BuyPlate(string raw)
        {
            string s = TryPlate(raw);
            if (s == null) return;
            Store.Buy(Store.Plate, "Icons/set/boya", s, () =>
            {
                var own = Own;
                if (own == null) return;
                own.PlateText = s; _plateTry = null;
                Show(own); Prog.Notify(); Refresh();
            });
        }

        static OwnedCar Copy(OwnedCar own)
        {
            return new OwnedCar { Id = own.Id, PaintHex = own.PaintHex, RimHex = own.RimHex, CaliperHex = own.CaliperHex, AeroHex = own.AeroHex, RideLevel = own.RideLevel, Sticker = own.Sticker, Tint = own.Tint, SeatHex = own.SeatHex, NeonHex = own.NeonHex, LightHex = own.LightHex, Finish = own.Finish, PlateText = own.PlateText, StripeHex = own.StripeHex, SmokeHex = own.SmokeHex };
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
                case 12: return o.StripeHex;
                case 13: return o.SmokeHex;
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
                case 12: o.StripeHex = v; break;
                case 13: o.SmokeHex = v; break;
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
                case 12: return StripeCost;
                case 13: return SmokeCost;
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
            var look = Copy(own);
            if (_pend != null) Set(look, _tab, _pend);
            Show(look);
            Refresh();
        }

        /// <summary>Alinmamis onizlemeyi birakir, araci gercek gorunumune dondurur.</summary>
        void CancelPreview()
        {
            if (_pend == null && _plateTry == null) return;
            _pend = null; _plateTry = null;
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

        /// <summary>Kutucuk cercevesi: takili = beyaz, onizlenen = turuncu, sahip olunan = altin.</summary>
        void Frame(Shape sw, OwnedCar own, string v)
        {
            bool cur = Get(own, _tab) == v, pend = _pend == v;
            sw.Border = cur || pend ? 4f : (!Free(v) && Owns(own, _tab, v) ? 2.5f : 1.5f);
            sw.BorderColor = pend ? UIX.Neon : (cur ? UIX.Snow : (!Free(v) && Owns(own, _tab, v) ? UIX.Gold : new Color(1, 1, 1, 0.25f)));
            if (!cur) return;
            // takili olan acik renkte de belli olsun: koyu zeminli onay isareti
            var ok = UI.Box(sw.transform, "Ok", Anc.TR, 6, 6, 30, 30, Pal.A(UIX.Coal, 0.9f), 0f, 7f);
            UI.Img(ok.transform, "I", Anc.C, 0, 0, 22, 22, "Icons/set/onay");
        }
    }
}
