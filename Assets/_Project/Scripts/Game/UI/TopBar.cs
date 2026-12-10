// LR / Istanbul Sokak Yarislari - Kalici ust bar: geri, kask avatar, LR rozeti, isim, seviye/XP, VIP,
// posta/takvim/kupa/bulut ikonlari, nakit ve altin kapsulleri, ayarlar.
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

        public void Build(RectTransform root)
        {
            var bg = UI.Box(root, "Bg", Anc.TL, 0, 0, 1920, 96, Color.white);
            bg.rectTransform.anchorMax = new Vector2(1, 1);
            bg.rectTransform.sizeDelta = new Vector2(0, 96);
            bg.SetGradient(new Color(0.02f, 0.02f, 0.04f, 0.88f), new Color(0.02f, 0.02f, 0.04f, 0f));

            var back = UI.Button(root, "", Anc.TL, 20, 14, 86, 66, UI.Btn.Dark, () => UIRoot.I.Back(), 0, 14f);
            var arrow = UI.Label(back.transform, "A", Anc.C, 0, -2, 80, 60, UI.FBlack, 40, Color.white, TextAnchor.MiddleCenter);
            arrow.text = "‹";
            back.GetComponent<PressFx>().Sound = Sfx.Back;
            _back = back.gameObject;

            // avatar (kask) + LR rozeti
            var av = UI.Box(root, "Avatar", Anc.TL, 122, 10, 76, 76, Pal.Hex("1A1F2B"), 0f, 12f);
            av.Border = 2f; av.BorderColor = Pal.Red2;
            var helm = UI.Box(av.transform, "Helmet", Anc.C, 0, 2, 54, 50, Pal.Red2);
            helm.Circle = true; helm.SetGradient(Pal.Hex("FF4F60"), Pal.RedDark);
            var visor = UI.Box(av.transform, "Visor", Anc.C, 6, 4, 38, 15, Pal.Ink, 4f);
            visor.SetGradient(Pal.Hex("2C3442"), Pal.Ink);
            UI.Hit(av.rectTransform, () => UIRoot.I.Go("profile"));
            var lr = UI.Box(root, "LR", Anc.TL, 186, 60, 34, 24, Pal.Red2, 6f);
            var lrt = UI.Label(lr.transform, "T", Anc.C, 0, 0, 34, 24, UI.FBlack, 15, Color.white, TextAnchor.MiddleCenter);
            lrt.text = "LR";

            _name = UI.Label(root, "Name", Anc.TL, 232, 12, 300, 36, UI.FXB, 26, Color.white);
            var lvBox = UI.Box(root, "Lv", Anc.TL, 232, 52, 64, 30, Pal.Gold, 6f);
            _level = UI.Label(lvBox.transform, "T", Anc.C, 0, 0, 64, 30, UI.FBlack, 18, Pal.Ink, TextAnchor.MiddleCenter);
            var xpBg = UI.Box(root, "XpBg", Anc.TL, 306, 60, 200, 12, new Color(1, 1, 1, 0.14f));
            _xpFill = UI.Box(xpBg.transform, "Fill", Anc.ML, 0, 0, 0, 12, Pal.Gold);
            _xpFill.SetGradient(Pal.Gold2, Pal.Gold);
            _xp = UI.Label(root, "XpT", Anc.TL, 512, 52, 150, 28, UI.FBold, 15, Pal.Grey);

            var vip = UI.Box(root, "VIP", Anc.TL, 610, 22, 104, 50, Pal.Hex("2A1E05"), 10f);
            vip.Border = 2f; vip.BorderColor = Pal.Gold;
            _vip = UI.Label(vip.transform, "T", Anc.C, 0, 0, 100, 46, UI.FBlack, 22, Pal.Gold2, TextAnchor.MiddleCenter);
            UI.Hit(vip.rectTransform, () => UIRoot.I.Go("pass"));

            // ikonlar
            float ix = 740;
            _mailDot = Icon(root, ix, "Icons/icon_zarf", () => Popups.Inbox()); ix += 78;
            _calDot = Icon(root, ix, "Icons/icon_takvim_yildiz", () => Popups.Daily()); ix += 78;
            Icon(root, ix, "Icons/icon_kupa", () => UIRoot.I.Go("leagues")); ix += 78;
            Icon(root, ix, "Icons/icon_bulut_kayit", () => UIRoot.I.Go("settings", 3));

            // para kapsulleri (sagdan)
            _gold = Capsule(root, 118, "Icons/icon_altin_kulce", Pal.Gold2, () => UIRoot.I.Go("shop", 1));
            _cash = Capsule(root, 118 + 330, "Icons/icon_nakit_deste", Pal.Green, () => UIRoot.I.Go("shop", 1));
            var gear = UI.Button(root, "", Anc.TR, 20, 14, 76, 66, UI.Btn.Dark, () => UIRoot.I.Go("settings", 0), 0, 12f);
            UI.Img(gear.transform, "G", Anc.C, 0, 0, 46, 46, "Icons/icon_disli");

            Prog.Changed += () => { if (isActiveAndEnabled) Refresh(_back.activeSelf); };
            Loc.Changed += () => { if (isActiveAndEnabled) Refresh(_back.activeSelf); };
        }

        Shape Icon(RectTransform root, float x, string sprite, System.Action click)
        {
            var b = UI.Box(root, "Ic", Anc.TL, x, 14, 66, 66, new Color(1, 1, 1, 0.06f), 0f, 10f);
            b.Border = 1.5f; b.BorderColor = new Color(1, 1, 1, 0.18f);
            UI.Img(b.transform, "I", Anc.C, 0, 0, 46, 46, sprite);
            UI.Hit(b.rectTransform, click);
            var dot = UI.Box(b.transform, "Dot", Anc.TR, -6, -6, 20, 20, Pal.Red2);
            dot.Circle = true; dot.Border = 2f; dot.BorderColor = Color.white;
            dot.gameObject.SetActive(false);
            return dot;
        }

        Text Capsule(RectTransform root, float right, string icon, Color c, System.Action plus)
        {
            var cap = UI.Box(root, "Cap", Anc.TR, right, 18, 310, 58, Pal.A(Pal.Ink, 0.85f), 12f);
            cap.Border = 1.5f; cap.BorderColor = Pal.A(c, 0.6f);
            UI.Img(cap.transform, "I", Anc.ML, 8, 0, 54, 46, icon);
            var t = UI.Label(cap.transform, "V", Anc.ML, 66, 0, 180, 50, UI.FXB, 26, Color.white, TextAnchor.MiddleRight);
            var p = UI.Button(cap.transform, "", Anc.MR, 6, 0, 48, 46, UI.Btn.Green, plus, 0, 8f);
            var pt = UI.Label(p.transform, "P", Anc.C, 0, -1, 48, 46, UI.FBlack, 32, Color.white, TextAnchor.MiddleCenter);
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
            _vip.text = "VIP " + Prog.VipLevel(p);
            _cash.text = "₺ " + Loc.Money(p.Cash);
            _gold.text = Loc.Money(p.Gold);
            _calDot.gameObject.SetActive(Prog.DailyAvailable());
            _mailDot.gameObject.SetActive(Prog.UnreadInbox() > 0);
        }
    }
}
