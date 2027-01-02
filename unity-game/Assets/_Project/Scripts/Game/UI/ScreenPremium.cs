// LR / Istanbul Sokak Yarislari - Altin paketleri, Premium sezon karti ve Pit Kulubu arayuzleri.
// Yalnizca gorunum: odeme, uyelik ve odul verme YOKTUR. Butun satin alma dugmeleri Soon() penceresini acar;
// fiyat yerine "Yakinda" yazar, kayda hicbir sey yazilmaz.
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public static class PremiumUI
    {
        public static readonly int[] PackGold = { 50, 150, 400, 1000 };

        /// <summary>Premium siranin ornek odulu: yalniz ekranda gosterilir, hicbir zaman verilmez.</summary>
        public static Reward PreviewReward(int tier)
        {
            var r = new Reward();
            if (tier % 10 == 0) { r.Gold = 100; r.ProCard = tier / 10; }
            else if (tier % 5 == 0) r.Gold = 40;
            else if (tier % 3 == 0) r.ProCard = (tier + 3) % 8;
            else if (tier % 2 == 0) r.Gold = 15;
            else r.Cash = 20000L * (1 + tier / 3);
            return r;
        }

        // ---------- ortak "yakinda" penceresi

        /// <summary>Magaza henuz kapali: ne secildigini gosterir, simdi ucret alinmadigini acikca soyler.</summary>
        public static void Soon(string icon, string item, string bodyKey = "store.soon.body")
        {
            GameObject h;
            var p = UIRoot.I.Popup(1040, 600, "store.soon.title", out h);
            var box = UIX.GlassRow(p, "Item", Anc.TL, 40, 106, 960, 150, UIX.Gold, 0.9f);
            UI.Img(box.transform, "I", Anc.ML, 30, 0, 112, 112, icon);
            UI.Label(box.transform, "N", Anc.ML, 170, 0, 480, 120, UI.FBlack, 34, UIX.Snow).text = item;
            var tag = UI.Box(box.transform, "Tag", Anc.MR, 30, 0, 250, 64, Pal.A(UIX.Gold, 0.16f), 14f);
            tag.Border = 2f; tag.BorderColor = UIX.Gold;
            UI.L(tag.transform, "store.soon", Anc.C, 0, 0, 220, 56, UI.FBlack, 26, UIX.Gold, TextAnchor.MiddleCenter, true);
            UI.L(p, bodyKey, Anc.TL, 40, 280, 960, 110, UI.FBold, 26, UIX.Snow, TextAnchor.UpperLeft);
            UI.Img(p, "Ok", Anc.TL, 40, 404, 36, 36, "Icons/set/onay");
            UI.L(p, "store.soon.free", Anc.TL, 90, 392, 910, 64, UI.FBold, 22, UIX.Dim, TextAnchor.MiddleLeft);
            UI.Button(p, "common.ok", Anc.BC, 0, 36, 340, 82, UI.Btn.Gold, () => UIRoot.I.ClosePopup(h), 30);
        }

        // ---------- dukkan: ALTIN sekmesi (1840 x 850)

        public static void GoldTab(RectTransform body, bool anim)
        {
            for (int i = 0; i < PackGold.Length; i++)
            {
                int amount = PackGold[i];
                var c = UIX.GlassPanel(body, "G" + i, Anc.TL, i * 465, 0, 445, 440);
                var glow = UI.Box(c.transform, "Glow", Anc.TC, 0, 14, 400, 230, Color.white, 0f, 18f);
                glow.SetGradient(Pal.A(UIX.Gold, 0.08f + 0.05f * i), Pal.A(UIX.Gold, 0f));
                // paket buyudukce altin yigini buyur: her paket bir altin daha
                int n = i + 1;
                float sz = 150f, step = 54f;
                for (int g = 0; g < n; g++)
                {
                    float gx = (g - (n - 1) * 0.5f) * step;
                    float gy = g % 2 == 0 ? 42f : 74f;
                    UI.Img(c.transform, "I" + g, Anc.TC, gx, gy, sz, sz, "Icons/set/altin");
                }
                UI.Label(c.transform, "N", Anc.TC, 0, 232, 400, 70, UI.FBlack, 46, UIX.Gold, TextAnchor.MiddleCenter).text = Loc.T("cur.gold.n", Loc.Money(amount));
                UI.L(c.transform, "gold.pack." + i, Anc.TC, 0, 298, 400, 34, UI.FXB, 22, UIX.Dim, TextAnchor.MiddleCenter);
                string pid = Store.Gold[i];
                var bb = UI.Button(c.transform, "store.soon", Anc.BC, 0, 28, 330, 72, UI.Btn.Gold, () => Store.Buy(pid, "Icons/set/altin", Loc.T("cur.gold.n", Loc.Money(amount))), 26);
                if (Store.Ready) bb.transform.Find("Label").GetComponent<Text>().text = Store.Price(pid);
                if (anim) SlideIn.Play(c.rectTransform, 0f, -120f, 0.06f * i);
            }

            // uyelik karti
            var m = UIX.GlassPanel(body, "Club", Anc.TL, 0, 462, 1840, 300);
            UIX.Highlight(m, 3f, UIX.Gold);
            UI.Img(m.transform, "I", Anc.ML, 50, 0, 190, 190, "Icons/set/lig");
            UI.L(m.transform, "club.title", Anc.TL, 280, 34, 1060, 60, UI.FBlack, 42, UIX.Gold, TextAnchor.MiddleLeft, true);
            UI.L(m.transform, "club.sub", Anc.TL, 280, 94, 1060, 66, UI.FBold, 24, UIX.Snow, TextAnchor.UpperLeft);
            string[] ico = { "altin", "sezon_bileti", "profil" };
            string[] key = { "club.chip.0", "club.chip.1", "club.chip.2" };
            for (int i = 0; i < 3; i++)
            {
                var ch = UI.Box(m.transform, "Ch" + i, Anc.TL, 280 + i * 356, 184, 344, 76, new Color(1f, 1f, 1f, 0.07f), 0f, 12f);
                UI.Img(ch.transform, "I", Anc.ML, 14, 0, 50, 50, "Icons/set/" + ico[i]);
                UI.L(ch.transform, key[i], Anc.ML, 76, 0, 258, 70, UI.FXB, 21, UIX.Snow, TextAnchor.MiddleLeft);
            }
            UI.Button(m.transform, "club.view", Anc.MR, 50, 0, 370, 92, UI.Btn.Gold, () => Club(), 28);
            if (anim) SlideIn.Play(m.rectTransform, 0f, -120f, 0.26f);
            UI.L(body, "offer.note", Anc.TL, 0, 776, 1840, 50, UI.FBold, 22, UIX.Dim, TextAnchor.MiddleCenter);
        }

        // ---------- Pit Kulubu (uyelik)

        public static void Club()
        {
            GameObject h;
            var p = UIRoot.I.Popup(1640, 960, "club.title", out h);
            UI.L(p, "club.sub", Anc.TL, 40, 86, 1560, 44, UI.FBold, 24, UIX.Dim, TextAnchor.MiddleLeft);

            // sol: ayricaliklar
            UI.L(p, "club.benefits", Anc.TL, 40, 144, 780, 40, UI.FBlack, 26, UIX.Neon, TextAnchor.MiddleLeft, true);
            string[] ico = { "altin", "sezon_bileti", "motor", "boya", "profil" };
            string[] key = { "club.b.0", "club.b.1", "club.b.2", "club.b.3", "club.b.4" };
            for (int i = 0; i < key.Length; i++)
            {
                var r = UIX.GlassRow(p, "B" + i, Anc.TL, 40, 194 + i * 84, 780, 74, UIX.Gold, 0.85f);
                UI.Img(r.transform, "I", Anc.ML, 24, 0, 52, 52, "Icons/set/" + ico[i]);
                UI.L(r.transform, key[i], Anc.ML, 98, 0, 660, 66, UI.FXB, 24, UIX.Snow, TextAnchor.MiddleLeft);
                SlideIn.Play(r.rectTransform, -100f, 0f, 0.05f * i);
            }

            // sag: donem secimi
            UI.L(p, "club.period", Anc.TL, 850, 144, 750, 40, UI.FBlack, 26, UIX.Neon, TextAnchor.MiddleLeft, true);
            string[] per = { "club.month", "club.year" };
            string[] perSub = { "club.month.sub", "club.year.sub" };
            string[] perIco = { "gunluk_odul", "etkinlik" };
            var cards = new Shape[2];
            var marks = new Image[2];
            int sel = 0;
            System.Action paint = () =>
            {
                for (int i = 0; i < 2; i++)
                {
                    UIX.Highlight(cards[i], i == sel ? 4f : 1f, i == sel ? UIX.Gold : new Color(1f, 1f, 1f, 0.18f));
                    marks[i].gameObject.SetActive(i == sel);
                }
            };
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                var c = UIX.GlassPanel(p, "Per" + i, Anc.TL, 850 + i * 380, 194, 370, 270);
                cards[i] = c;
                UI.Img(c.transform, "I", Anc.TC, 0, 24, 84, 84, "Icons/set/" + perIco[i]);
                marks[i] = UI.Img(c.transform, "Sel", Anc.TR, 24, 24, 42, 42, "Icons/set/onay");
                UI.L(c.transform, per[i], Anc.TC, 0, 116, 330, 46, UI.FBlack, 32, UIX.Snow, TextAnchor.MiddleCenter, true);
                UI.L(c.transform, perSub[i], Anc.TC, 0, 162, 330, 34, UI.FBold, 21, UIX.Dim, TextAnchor.MiddleCenter);
                UI.L(c.transform, "store.soon", Anc.TC, 0, 204, 330, 42, UI.FBlack, 28, UIX.Gold, TextAnchor.MiddleCenter);
                UI.Hit(c.rectTransform, () => { sel = k; paint(); });
            }
            paint();
            UI.Button(p, "club.join", Anc.TL, 850, 484, 750, 84, UI.Btn.Gold, () => Store.Buy(sel == 0 ? Store.ClubMonth : Store.ClubYear, "Icons/set/lig", Loc.T("club.title") + "\n" + Loc.T(per[sel])), 30);
            UI.L(p, "club.note", Anc.TL, 850, 574, 750, 34, UI.FBold, 20, UIX.Dim, TextAnchor.MiddleCenter);

            // alt: cevrimici hesap
            var o = UIX.GlassRow(p, "Online", Anc.TL, 40, 632, 1560, 288, UIX.Neon, 0.9f);
            UI.L(o.transform, "online.title", Anc.TL, 32, 18, 1040, 44, UI.FBlack, 28, UIX.Snow, TextAnchor.MiddleLeft, true);
            UI.L(o.transform, "online.body", Anc.TL, 32, 64, 1496, 64, UI.FBold, 22, UIX.Dim, TextAnchor.UpperLeft);
            string[] oIco = { "Icons/set/yaris", "Icons/icon_bulut_kayit", "Icons/set/posta" };
            string[] oKey = { "online.f.0", "online.f.1", "online.f.2" };
            string[] oSub = { "online.f.0.s", "online.f.1.s", "online.f.2.s" };
            for (int i = 0; i < 3; i++)
            {
                var f = UI.Box(o.transform, "F" + i, Anc.TL, 32 + i * 504, 142, 488, 124, new Color(1f, 1f, 1f, 0.06f), 0f, 14f);
                UI.Img(f.transform, "I", Anc.ML, 18, 0, 76, 76, oIco[i]);
                UI.L(f.transform, oKey[i], Anc.TL, 112, 12, 364, 38, UI.FXB, 24, UIX.Snow, TextAnchor.MiddleLeft);
                UI.L(f.transform, oSub[i], Anc.TL, 112, 52, 364, 62, UI.FBold, 20, UIX.Dim, TextAnchor.UpperLeft);
            }
            UI.Button(o.transform, "online.join", Anc.TR, 24, 14, 420, 50, UI.Btn.Dark, () => Soon("Icons/set/profil", Loc.T("online.title"), "online.soon"), 20);
        }

        // ---------- Premium sezon karti

        public static void Pass()
        {
            GameObject h;
            var p = UIRoot.I.Popup(1360, 760, "premium.title", out h);
            UI.L(p, "premium.sub", Anc.TL, 40, 92, 1280, 70, UI.FBold, 24, UIX.Dim, TextAnchor.UpperLeft);

            // sezon boyunca premium sirada gorunen toplam (yalniz gosterim)
            long cash = 0; int gold = 0, cards = 0;
            for (int i = 1; i <= Prog.PassTiers; i++)
            {
                var r = PreviewReward(i);
                cash += r.Cash; gold += r.Gold; if (r.ProCard >= 0) cards++;
            }
            string[] ico = { "altin", "nakit", "motor" };
            string[] val = { Loc.Money(gold), Loc.Money(cash), cards.ToString() };
            string[] key = { "premium.t.0", "premium.t.1", "premium.t.2" };
            for (int i = 0; i < 3; i++)
            {
                var c = UIX.GlassPanel(p, "T" + i, Anc.TL, 40 + i * 432, 176, 416, 290);
                UI.Img(c.transform, "I", Anc.TC, 0, 26, 120, 120, "Icons/set/" + ico[i]);
                UI.Label(c.transform, "V", Anc.TC, 0, 154, 376, 64, UI.FBlack, 46, UIX.Gold, TextAnchor.MiddleCenter).text = val[i];
                UI.L(c.transform, key[i], Anc.TC, 0, 220, 376, 40, UI.FXB, 24, UIX.Snow, TextAnchor.MiddleCenter);
                SlideIn.Play(c.rectTransform, 0f, -70f, 0.06f * i);
            }
            UI.Img(p, "Ok", Anc.TL, 44, 500, 40, 40, "Icons/set/onay");
            UI.L(p, "premium.free", Anc.TL, 100, 484, 1220, 72, UI.FBold, 23, UIX.Snow, TextAnchor.MiddleLeft);
            UI.L(p, "premium.note", Anc.TL, 40, 562, 1280, 40, UI.FBold, 21, UIX.Dim, TextAnchor.MiddleLeft);
            UI.Button(p, "premium.club", Anc.BL, 40, 40, 620, 88, UI.Btn.Dark, () => { UIRoot.I.ClosePopup(h); Club(); }, 25);
            UI.Button(p, "premium.get", Anc.BR, 40, 40, 620, 88, UI.Btn.Gold, () => Store.Buy(Store.Pass, "Icons/set/sezon_bileti", Loc.T("premium.title")), 28);
        }
    }
}
