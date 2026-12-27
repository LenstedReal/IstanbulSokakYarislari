// LR / Istanbul Sokak Yarislari - Kalici ust bar: geri, kask avatar, LR rozeti, isim, seviye/XP, VIP (rozetli),
// posta/takvim/lig/bulut ikonlari (yeni ikon seti), nakit ve altin kapsulleri (koyu cam, prosedurel), ayarlar.
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class TopBar : MonoBehaviour
    {
        Text _name, _level, _xp, _cash, _gold, _vip;
        Shape _xpFill;
        GameObject _back;
        Shape _mailDot, _calDot;
        Image _vipBadge;

        public void Build(RectTransform root)
        {
            var bg = UI.Box(root, "Bg", Anc.TL, 0, 0, 1920, 96, Color.white);
            bg.rectTransform.anchorMax = new Vector2(1, 1);
            bg.rectTransform.sizeDelta = new Vector2(0, 96);
            bg.SetGradient(Pal.A(UIX.Carbon, 0.92f), Pal.A(UIX.Carbon, 0f));
            Bleed.On(bg.rectTransform, true, false);   // ust bant centik tarafina kadar uzar

            var back = UI.Button(root, "", Anc.TL, 20, 14, 86, 66, UI.Btn.Dark, () => UIRoot.I.Back(), 0, 14f);
            var arrow = UI.Label(back.transform, "A", Anc.C, 0, -2, 80, 60, UI.FBlack, 40, Color.white, TextAnchor.MiddleCenter);
            arrow.text = "‹";
            back.GetComponent<PressFx>().Sound = Sfx.Back;
            _back = back.gameObject;

            // avatar (kask, koyu cam cerceve) + LR rozeti
            var av = UIX.GlassPanel(root, "Avatar", Anc.TL, 122, 10, 76, 76, true);
            var helm = UI.Box(av.transform, "Helmet", Anc.C, 0, 2, 50, 46, Pal.Red2);
            helm.Circle = true; helm.SetGradient(Pal.Hex("FF4F60"), Pal.RedDark);
            var visor = UI.Box(av.transform, "Visor", Anc.C, 6, 4, 36, 14, Pal.Ink, 4f);
            visor.SetGradient(Pal.Hex("2C3442"), Pal.Ink);
            UI.Hit(av.rectTransform, () => UIRoot.I.Go("profile"));
            var lr = UI.Box(root, "LR", Anc.TL, 186, 60, 34, 24, UIX.Crimson, 6f);
            var lrt = UI.Label(lr.transform, "T", Anc.C, 0, 0, 34, 24, UI.FBlack, 15, Color.white, TextAnchor.MiddleCenter);
            lrt.text = "LR";

            _name = UI.Label(root, "Name", Anc.TL, 232, 12, 300, 36, UI.FXB, 26, UIX.Snow);
            var lvBox = UI.Box(root, "Lv", Anc.TL, 232, 52, 64, 30, UIX.Gold, 6f);
            lvBox.SetGradient(Pal.Gold2, UIX.Gold);
            _level = UI.Label(lvBox.transform, "T", Anc.C, 0, 0, 64, 30, UI.FBlack, 18, UIX.Carbon, TextAnchor.MiddleCenter);
            var xpBg = UI.Box(root, "XpBg", Anc.TL, 306, 60, 200, 12, new Color(1, 1, 1, 0.12f), 4f);
            xpBg.Border = 1f; xpBg.BorderColor = Pal.A(UIX.Crimson, 0.5f);
            _xpFill = UI.Box(xpBg.transform, "Fill", Anc.ML, 0, 0, 0, 12, UIX.Gold, 4f);
            _xpFill.SetGradient(Pal.Gold2, UIX.Gold);
            _xp = UI.Label(root, "XpT", Anc.TL, 512, 52, 120, 28, UI.FBold, 15, Pal.Grey);

            // VIP: rozet gorseli (Badges/vip_N) varsa solda, yoksa yalniz yazi
            var vip = UIX.GlassPanel(root, "VIP", Anc.TL, 640, 16, 128, 64, true);
            UIX.Highlight(vip, 1.5f, Pal.A(UIX.Gold, 0.85f));
            var vb = UI.Place(UI.Rect(vip.transform, "Badge"), Anc.ML, 8, 0, 46, 46);
            _vipBadge = vb.gameObject.AddComponent<Image>();
            _vipBadge.preserveAspect = true; _vipBadge.raycastTarget = false;
            _vipBadge.color = new Color(1, 1, 1, 0);
            _vip = UI.Label(vip.transform, "T", Anc.C, 0, 0, 120, 50, UI.FBlack, 22, Pal.Gold2, TextAnchor.MiddleCenter);
            UI.Hit(vip.rectTransform, () => UIRoot.I.Go("pass"));

            // ikonlar (yeni ikon seti; yoksa eski ikonlar)
            float ix = 792;
            _mailDot = Icon(root, ix, "posta", "Icons/icon_zarf", () => Popups.Inbox()); ix += 76;
            _calDot = Icon(root, ix, "gunluk_odul", "Icons/icon_takvim_yildiz", () => Popups.Daily()); ix += 76;
            Icon(root, ix, "lig", "Icons/icon_kupa", () => UIRoot.I.Go("leagues")); ix += 76;
            Icon(root, ix, "", "Icons/icon_bulut_kayit", () => UIRoot.I.Go("settings", 3));

            // para kapsulleri (sagdan)
            _gold = Capsule(root, 118, UIX.Icon("altin", "Icons/icon_altin_kulce"), Pal.Gold2, () => UIRoot.I.Go("shop", 1));
            _cash = Capsule(root, 118 + 330, UIX.Icon("nakit", "Icons/icon_nakit_deste"), Pal.Green, () => UIRoot.I.Go("shop", 1));
            var gear = UI.Button(root, "", Anc.TR, 20, 14, 76, 66, UI.Btn.Dark, () => UIRoot.I.Go("settings", 0), 0, 12f);
            UI.Img(gear.transform, "G", Anc.C, 0, 0, 50, 50, UIX.Icon("ayarlar", "Icons/icon_disli"));

            Prog.Changed += () => { if (isActiveAndEnabled) Refresh(_back.activeSelf); };
            Loc.Changed += () => { if (isActiveAndEnabled) Refresh(_back.activeSelf); };
        }

        Shape Icon(RectTransform root, float x, string setName, string oldSprite, System.Action click)
        {
            bool kit = !string.IsNullOrEmpty(setName) && UIX.Has("Icons/set/" + setName);
            var b = UI.Box(root, "Ic", Anc.TL, x, 14, 66, 66, kit ? new Color(0, 0, 0, 0) : new Color(1, 1, 1, 0.06f), 0f, 10f);
            if (!kit) { b.Border = 1.5f; b.BorderColor = Pal.A(UIX.Crimson, 0.45f); }
            // yeni ikonlar kendi cam karosuyla gelir: kutuyu doldurur
            UI.Img(b.transform, "I", Anc.C, 0, 0, kit ? 66 : 46, kit ? 66 : 46, kit ? "Icons/set/" + setName : oldSprite);
            UI.Hit(b.rectTransform, click);
            var dot = UI.Box(b.transform, "Dot", Anc.TR, -6, -6, 20, 20, UIX.Crimson);
            dot.Circle = true; dot.Border = 2f; dot.BorderColor = Color.white;
            dot.gameObject.SetActive(false);
            return dot;
        }

        /// <summary>Para kapsulu: koyu cam, egik, kizil kenarli prosedurel kutu + solda ikon, sagda deger, en sagda "+".
        /// Kit/pill gorseli kullanilmaz (kendi icinde madalyon ciziyor, ikonla ust uste biniyordu).</summary>
        Text Capsule(RectTransform root, float right, string icon, Color c, System.Action plus)
        {
            const float W = 310f, H = 58f;
            var cap = UI.Box(root, "Cap", Anc.TR, right, 18, W, H, Color.white, 14f, 0f);
            cap.SetGradient(Pal.Hex("1C1C24", 0.94f), Pal.A(UIX.Carbon, 0.96f));
            cap.Border = 1.5f; cap.BorderColor = Pal.A(UIX.Crimson, 0.85f);
            cap.raycastTarget = true;
            // ince renk vurgusu (nakit yesil, altin sari): alt kenarda, ikonun altinda kalmaz
            var acc = UI.Box(cap.transform, "Accent", Anc.BC, 0, 4, W - 90f, 2, Pal.A(c, 0.55f));
            acc.raycastTarget = false;
            UI.Img(cap.transform, "I", Anc.ML, 12, 0, 46, 46, icon);
            var t = UI.Label(cap.transform, "V", Anc.ML, 66, 0, W - 66f - 62f, 50, UI.FXB, 26, UIX.Snow, TextAnchor.MiddleRight);
            var p = UI.Button(cap.transform, "", Anc.MR, 8, 0, 44, 42, UI.Btn.Green, plus, 0, 8f);
            var pt = UI.Label(p.transform, "P", Anc.C, 0, -1, 44, 42, UI.FBlack, 30, Color.white, TextAnchor.MiddleCenter);
            pt.text = "+";
            return t;
        }

        public void Refresh(bool showBack)
        {
            var p = SaveSystem.P;
            if (p == null) return;
            _back.SetActive(showBack);
            _name.text = p.PlayerName;
            _level.text = p.Level.ToString();
            long need = Prog.XpForLevel(p.Level);
            float k = need > 0 ? Mathf.Clamp01(p.Xp / (float)need) : 0f;
            _xpFill.rectTransform.sizeDelta = new Vector2(200f * k, 12f);
            _xp.text = Loc.Money(p.Xp) + " / " + Loc.Money(need);
            int vl = Prog.VipLevel(p);
            _vip.text = Loc.T("rank.short", vl);
            string vpath = UIX.VipPath(vl);
            var vsp = vpath != null ? UI.Sprite(vpath) : null;
            _vipBadge.sprite = vsp;
            _vipBadge.color = vsp != null ? Color.white : new Color(1, 1, 1, 0);
            _vip.rectTransform.anchoredPosition = new Vector2(vsp != null ? 24f : 0f, 0f);
            _vip.rectTransform.sizeDelta = new Vector2(vsp != null ? 72f : 120f, 50f);
            _cash.text = Loc.Money(p.Cash);
            _gold.text = Loc.Money(p.Gold);
            _calDot.gameObject.SetActive(Prog.DailyAvailable());
            _mailDot.gameObject.SetActive(Prog.UnreadInbox() > 0);
        }
    }
}
