// LR / Istanbul Sokak Yarislari - Rakip seridi: bahis baslamadan once alt kenarda 5 rakip karti.
// Kimi hazir, kimi mesgul / yarista / bahiste; durumlar birkac saniyede bir degisir. Hazir karta dokununca rakip degisir.
using System;
using System.Collections.Generic;
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class RivalStrip : MonoBehaviour
    {
        enum Status { Free, Busy, Racing, Betting }

        sealed class Card
        {
            public RaceEntry Entry;
            public Status St;
            public float Timer;
            public RectTransform Rt;
            public Shape Box;
            public Text Label;
            public Image Car;
        }

        const int Count = 5;
        const float CardW = 340f, CardH = 142f, Gap = 14f, Lift = 14f;

        readonly List<Card> _cards = new List<Card>();
        RaceEntry _selected;
        Action<RaceEntry> _pick;
        /// <summary>Yeni arac yuklenirken dokunma kapali.</summary>
        public bool Locked;

        public static RivalStrip Create(Transform root, Action<RaceEntry> pick)
        {
            var rt = UI.Place(UI.Rect(root, "RivalStrip"), Anc.BC, 0, 18, Count * CardW + (Count - 1) * Gap, CardH + Lift);
            var s = rt.gameObject.AddComponent<RivalStrip>();
            s._pick = pick;
            rt.gameObject.SetActive(false);
            return s;
        }

        /// <summary>Ilk kart oturumun rakibi, digerleri ayni eslestiriciden: ayni sinif, yakin PR.</summary>
        static List<RaceEntry> Rivals(RaceSession s)
        {
            var list = new List<RaceEntry>();
            var me = s.PlayerEntry;
            list.Add(s.MainRival);
            var cls = VehicleCatalog.Get(me.CarId).Class;
            int seed = (int)(SaveSystem.Now % 100000) + 5003;
            for (int tryN = 0; tryN < 160 && list.Count < Count; tryN++)
            {
                var e = RaceController.MatchRival(me.PR, cls, seed + tryN * 977, 0.55f);
                bool clash = false;
                foreach (var o in list)
                {
                    // ayni isim, ayni portre ya da ayni arac + renk iki kez cikmasin
                    if (o.Name == e.Name || UIX.RivalIndex(o.Name) == UIX.RivalIndex(e.Name)) clash = true;
                    else if (o.CarId == e.CarId && o.Look != null && o.Look.PaintHex == e.Look.PaintHex) clash = true;
                }
                if (!clash) list.Add(e);
            }
            return list;
        }

        public void Show(RaceSession s)
        {
            Locked = false;
            _cards.Clear();
            UI.Clear(transform);
            gameObject.SetActive(true);
            var list = Rivals(s);
            _selected = s.MainRival;
            Status[] first = { Status.Betting, Status.Free, Status.Busy, Status.Free };
            int off = UnityEngine.Random.Range(0, first.Length);
            float x0 = -(list.Count - 1) * (CardW + Gap) * 0.5f;
            for (int i = 0; i < list.Count; i++)
            {
                var c = new Card { Entry = list[i], St = i == 0 ? Status.Free : first[(i + off) % first.Length], Timer = UnityEngine.Random.Range(3f, 7f) };
                BuildCard(c, x0 + i * (CardW + Gap));
                _cards.Add(c);
                Paint(c);
            }
            SlideIn.Play((RectTransform)transform, 0f, -200f, 0.3f);
        }

        public void Hide() { gameObject.SetActive(false); }

        public void Select(RaceEntry e)
        {
            foreach (var c in _cards)
            {
                // birakilan rakip bir sure hazir kalir
                if (c.Entry == _selected || c.Entry == e) { c.St = Status.Free; c.Timer = UnityEngine.Random.Range(4f, 8f); }
            }
            _selected = e;
            foreach (var c in _cards) Paint(c);
        }

        void BuildCard(Card c, float x)
        {
            var e = c.Entry;
            c.Box = UIX.GlassRow(transform, "Card", Anc.BC, x, 0, CardW, CardH, UIX.Neon, 0.94f);
            c.Rt = c.Box.rectTransform;
            c.Car = UI.Img(c.Rt, "Car", Anc.TR, 10, 32, 224, 74, UI.CarSprite(e.CarId));
            Shape av;
            UIX.Avatar(c.Rt, "Av", Anc.TL, 14, 10, 84, UIX.RivalPortrait(UIX.RivalIndex(e.Name)), Pal.Hex("D8DDE6"), Pal.Hex("5B6270"), false, out av);
            c.Label = UI.Label(c.Rt, "St", Anc.TR, 14, 6, 210, 26, UI.FXB, 17, UIX.Dim, TextAnchor.MiddleRight);
            var nm = UI.Label(c.Rt, "N", Anc.BL, 16, 6, 212, 32, UI.FXB, 21, UIX.Snow, TextAnchor.MiddleLeft);
            nm.text = e.Name;
            var pr = UI.Label(c.Rt, "PR", Anc.BR, 14, 6, 92, 32, UI.FBlack, 21, UIX.Neon, TextAnchor.MiddleRight);
            pr.text = "PR " + e.PR;
            UI.Hit(c.Rt, () => Tap(c));
        }

        void Paint(Card c)
        {
            bool sel = c.Entry == _selected;
            string key = c.St == Status.Free ? "bet.st_free" : (c.St == Status.Busy ? "bet.st_busy" : (c.St == Status.Racing ? "bet.st_racing" : "bet.st_betting"));
            Color tone = c.St == Status.Free ? Pal.Green : (c.St == Status.Busy ? Pal.Red2 : Pal.Gold);
            UI.SetKey(c.Label, key);
            c.Label.color = tone;
            c.Box.StripeColor = tone;
            if (c.Car.sprite != null) c.Car.color = c.St == Status.Free ? Color.white : new Color(0.5f, 0.5f, 0.55f, 1f);   // mesgul rakip soluk
            c.Box.Border = sel ? 4f : 1f;
            c.Box.BorderColor = sel ? UIX.Neon : new Color(1f, 1f, 1f, 0.12f);
            c.Box.SetVerticesDirty();
            c.Rt.anchoredPosition = new Vector2(c.Rt.anchoredPosition.x, sel ? Lift : 0f);
        }

        void Tap(Card c)
        {
            if (Locked || c.Entry == _selected) return;
            if (c.St != Status.Free) { UIRoot.I.Toast("bet.rival_busy"); return; }
            if (_pick != null) _pick(c.Entry);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var c in _cards)
            {
                if (c.Entry == _selected) continue;   // karsimizdaki rakip hep hazir
                c.Timer -= dt;
                if (c.Timer > 0f) continue;
                c.Timer = UnityEngine.Random.Range(3f, 7f);
                bool otherFree = false;
                foreach (var o in _cards) if (o != c && o.Entry != _selected && o.St == Status.Free) otherFree = true;
                // secili disinda en az bir rakip her zaman hazir kalir
                if (!otherFree || UnityEngine.Random.value < 0.4f) c.St = Status.Free;
                else c.St = (Status)UnityEngine.Random.Range(1, 4);
                Paint(c);
            }
        }
    }
}
