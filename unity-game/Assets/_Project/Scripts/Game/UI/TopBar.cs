// LR / Istanbul Sokak Yarislari - Kalici ust bar (3.0): geri, seviye elmasi, isim + XP cizgisi, lig ve usta rutbesi;
// sagda nakit, altin, posta, ayarlar (egik koyu cam, turuncu alt cizgi).
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class TopBar : MonoBehaviour
    {
        const float M = 44f;               // kenar payi
        const float XpW = 250f;
        Text _name, _level, _xp, _cash, _gold, _league, _vip;
        Shape _xpFill, _mailDot;
        GameObject _back;
        RectTransform _left;

        public void Build(RectTransform root)
        {
            var bg = UI.Box(root, "Bg", Anc.TL, 0, 0, 1920, 110, Color.white);
            bg.rectTransform.anchorMax = new Vector2(1, 1);
            bg.rectTransform.sizeDelta = new Vector2(0, 110);
            bg.SetGradient(new Color(0.03f, 0.035f, 0.05f, 0.92f), new Color(0.03f, 0.035f, 0.05f, 0f));
            Bleed.On(bg.rectTransform, true, false);   // ust bant centik tarafina kadar uzar

            var back = UIX.NeonBox(root, "Back", Anc.TL, 26, 18, 84, 62);
            var arrow = UI.Label(back.transform, "A", Anc.C, 0, -4, 80, 60, UI.FBlack, 44, Color.white, TextAnchor.MiddleCenter);
            arrow.text = "\u2039";
            UI.Hit(back.rectTransform, () => UIRoot.I.Back(), Sfx.Back);
            _back = back.gameObject;

            // sol blok: geri dugmesi varken saga kayar
            _left = UI.Place(UI.Rect(root, "Left"), Anc.TL, M, 0, 700, 100);

            var dia = UI.Box(_left, "Level", Anc.TL, 13, 21, 58, 58, UIX.Coal);
            dia.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dia.rectTransform.anchoredPosition = new Vector2(42f, -50f);
            dia.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            dia.Border = 4f; dia.BorderColor = UIX.Neon;
            _level = UI.Label(_left, "LevelT", Anc.TL, 12, 28, 60, 44, UI.FBlack, 32, UIX.Snow, TextAnchor.MiddleCenter);

            _name = UI.Label(_left, "Name", Anc.TL, 102, 12, 250, 38, UI.FBlack, 30, UIX.Snow);
            _xp = UI.Label(_left, "XpT", Anc.TL, 372, 17, 190, 28, UI.FBold, 18, UIX.Dim, TextAnchor.MiddleLeft);
            var xpBg = UI.Box(_left, "XpBg", Anc.TL, 104, 62, XpW, 7, new Color(1, 1, 1, 0.2f));
            _xpFill = UI.Box(xpBg.transform, "Fill", Anc.ML, 0, 0, 0, 7, UIX.Neon);
            // profil: elmas + isim alani
            UI.Hit(UI.Place(UI.Rect(_left, "ProfileHit"), Anc.TL, 0, 4, 352, 92), () => UIRoot.I.Go("profile"));

            _league = UI.Label(_left, "League", Anc.TL, 372, 48, 170, 34, UI.FBold, 19, UIX.Dim);
            _league.raycastTarget = true;
            UI.Hit(_league.rectTransform, () => UIRoot.I.Go("leagues"));
            _vip = UI.Label(_left, "Rank", Anc.TL, 554, 48, 130, 34, UI.FBold, 19, UIX.Gold);
            _vip.raycastTarget = true;
            UI.Hit(_vip.rectTransform, () => UIRoot.I.Go("pass"));

            // sag blok (sagdan sola): ayarlar, posta, altin, nakit
            IconBox(root, M, UIX.Icon("ayarlar", "Icons/icon_disli"), () => UIRoot.I.Go("settings", 0));
            var mail = IconBox(root, M + 104f, UIX.Icon("posta", "Icons/icon_zarf"), () => Popups.Inbox());
            _mailDot = UI.Box(mail.transform, "Dot", Anc.TR, 12, 6, 18, 18, Pal.Hex("FF3E28"));
            _mailDot.Circle = true;
            _mailDot.gameObject.SetActive(false);
            _gold = Capsule(root, M + 208f, 200f, UIX.Icon("altin", "Icons/icon_altin_kulce"), Pal.Hex("FFC854"));
            _cash = Capsule(root, M + 420f, 284f, UIX.Icon("nakit", "Icons/icon_nakit_deste"), UIX.Snow);

            Prog.Changed += () => { if (isActiveAndEnabled) Refresh(_back.activeSelf); };
            Loc.Changed += () => { if (isActiveAndEnabled) Refresh(_back.activeSelf); };
        }

        static Shape IconBox(RectTransform root, float right, string icon, System.Action click)
        {
            var b = UIX.NeonBox(root, "Ic", Anc.TR, right, 18, 92, 62);
            UI.Img(b.transform, "I", Anc.C, 0, 0, 46, 46, icon);
            UI.Hit(b.rectTransform, click);
            return b;
        }

        /// <summary>Para kutusu: dokununca Nakit/Altin sayfasi acilir.</summary>
        static Text Capsule(RectTransform root, float right, float w, string icon, Color c)
        {
            var b = UIX.NeonBox(root, "Cap", Anc.TR, right, 18, w, 62);
            UI.Img(b.transform, "I", Anc.ML, 16, 0, 48, 48, icon);
            UI.Hit(b.rectTransform, () => UIRoot.I.Go("shop", 1));
            return UI.Label(b.transform, "V", Anc.MR, 24, 0, w - 24f - 72f, 50, UI.FBlack, 29, c, TextAnchor.MiddleRight);
        }

        public void Refresh(bool showBack)
        {
            var p = SaveSystem.P;
            if (p == null) return;
            _back.SetActive(showBack);
            _left.anchoredPosition = new Vector2(showBack ? 128f : M, 0f);
            _name.text = p.PlayerName;
            _level.text = p.Level.ToString();
            long need = Prog.XpForLevel(p.Level);
            float k = need > 0 ? Mathf.Clamp01(p.Xp / (float)need) : 0f;
            _xpFill.rectTransform.sizeDelta = new Vector2(XpW * k, 7f);
            _xp.text = Loc.Money(p.Xp) + " / " + Loc.Money(need);
            _league.text = Loc.T("top.league", Loc.T("league." + Prog.League(p)));
            _vip.text = Loc.T("rank.short", Prog.VipLevel(p));
            _cash.text = Loc.Money(p.Cash);
            _gold.text = Loc.Money(p.Gold);
            _mailDot.gameObject.SetActive(Prog.UnreadInbox() > 0);
        }
    }
}
