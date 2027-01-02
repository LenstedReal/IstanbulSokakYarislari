// LR / Istanbul Sokak Yarislari - Bahis ekranindaki kucuk sohbet: hazir cumleler, konusma balonlari.
// Serbest yazi yoktur; rakip yapay zekadir ve huyuna (0 temkinli, 1 blofcu, 2 sert) gore cevap verir.
// Zamanlama Update ile yurur (coroutine yok): ekran kapaninca yarim is kalmaz, bahis suresine dokunmaz.
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public sealed class BetChat : MonoBehaviour
    {
        const int Lines = 8;
        const float Cooldown = 2.5f, Hold = 3f, Fade = 0.35f;
        const float TextMax = 452f;              // balon icinde bir satirin en genis hali

        /// <summary>Konusma balonu: koyu dolu zemin, kucuk kuyruk, kendi kendine soner.</summary>
        sealed class Bubble
        {
            public RectTransform Rt;
            public CanvasGroup Group;
            public Text Label;
            public float Age;
            public bool On;

            public void Show(string text)
            {
                Rt.gameObject.SetActive(true);
                Label.text = text;
                float w = Label.preferredWidth;
                bool two = w > TextMax;
                Rt.sizeDelta = new Vector2(two ? TextMax + 48f : Mathf.Max(120f, w + 52f), two ? 96f : 64f);
                Age = 0f; On = true;
                Tick(0f);
            }

            public void Hide() { On = false; Rt.gameObject.SetActive(false); }

            public void Tick(float dt)
            {
                if (!On) return;
                Age += dt;
                if (Age >= Hold + Fade) { Hide(); return; }
                float k = Mathf.Clamp01(Age / 0.16f);
                float s = Mathf.Lerp(0.7f, 1f, 1f - (1f - k) * (1f - k));
                Rt.localScale = new Vector3(s, s, 1f);
                Group.alpha = Age > Hold ? 1f - (Age - Hold) / Fade : k;
            }
        }

        Bubble _mine, _his;
        GameObject _catcher, _panel;
        CanvasGroup _btn;
        int _temper;
        float _cool;
        string _next, _last;      // rakibin siradaki ve son cumlesi (anahtar)
        float _nextIn;
        bool _gone;               // rakip kacti: artik cevap gelmez

        public bool IsOpen { get { return _panel.activeSelf; } }

        public static BetChat Create(Transform root)
        {
            var rt = UI.Stretch(UI.Rect(root, "Chat"));   // zemini yok: dokunmalari engellemez
            var c = rt.gameObject.AddComponent<BetChat>();
            c.Make(rt);
            rt.gameObject.SetActive(false);
            return c;
        }

        void Make(RectTransform rt)
        {
            _mine = MakeBubble(rt, false);
            _his = MakeBubble(rt, true);

            // sohbet dugmesi: oyuncu kartinin hemen altinda
            var b = UI.Box(rt, "Open", Anc.TL, 28, 264, 84, 72, UIX.Coal, 0f, 12f);
            b.Border = 2f; b.BorderColor = UIX.Neon;
            _btn = b.gameObject.AddComponent<CanvasGroup>();
            Pivot(UI.Box(b.transform, "Tail", Anc.C, 0, 0, 14, 14, UIX.Snow), new Vector2(-10f, -12f));
            UI.Box(b.transform, "Ico", Anc.C, 0, -4, 46, 32, UIX.Snow, 0f, 7f).ChamferAll = true;
            for (int i = 0; i < 3; i++) UI.Box(b.transform, "Dot" + i, Anc.C, (i - 1) * 12f, -4, 7, 7, UIX.Coal).Circle = true;
            UI.Hit(b.rectTransform, Open);

            // disari dokununca kapanir; yalniz panel acikken vardir
            var cr = UI.Stretch(UI.Rect(rt, "Catcher"));
            UI.Hit(cr, Close);
            var fx = cr.GetComponent<PressFx>(); fx.Silent = true; fx.Scale = 1f;
            _catcher = cr.gameObject;
            _catcher.SetActive(false);

            // hazir cumleler: 2 sutun, 4 satir
            var p = UI.Box(rt, "Panel", Anc.TL, 28, 348, 696, 358, UIX.Coal, 0f, 18f);
            p.Border = 2f; p.BorderColor = Pal.A(UIX.Neon, 0.8f);
            p.raycastTarget = true;
            for (int i = 0; i < Lines; i++)
            {
                int n = i;
                var cell = UI.Box(p.transform, "Line" + i, Anc.TL, 18f + (i % 2) * 336f, 18f + (i / 2) * 83f, 324, 73, Pal.Hex("1D2029"), 0f, 10f);
                cell.Border = 1.5f; cell.BorderColor = new Color(1f, 1f, 1f, 0.16f);
                var t = UI.L(cell.transform, "chat.p." + i, Anc.C, 0, 0, 296, 68, UI.FBold, 23, UIX.Snow, TextAnchor.MiddleCenter);
                t.resizeTextMinSize = 20;
                UI.Hit(cell.rectTransform, () => Say(n));
            }
            _panel = p.gameObject;
            _panel.SetActive(false);
        }

        static Bubble MakeBubble(Transform root, bool right)
        {
            var b = new Bubble();
            Anc a = right ? Anc.TR : Anc.TL;
            var s = UI.Box(root, right ? "BubbleR" : "BubbleL", a, right ? 28 : 128, 264, 300, 64, UIX.Coal, 0f, 12f);
            s.Border = 2f; s.BorderColor = right ? UIX.Dim : UIX.Neon;
            Pivot(UI.Box(s.transform, "Tail", a, 0, 0, 18, 18, UIX.Coal), new Vector2(right ? -44f : 34f, -2f));
            b.Rt = s.rectTransform;
            b.Group = s.gameObject.AddComponent<CanvasGroup>();
            b.Group.blocksRaycasts = false;
            var t = UI.Label(s.transform, "T", Anc.C, 0, 0, 10, 10, UI.FBold, 24, UIX.Snow, TextAnchor.MiddleCenter);
            UI.Stretch(t.rectTransform, 20, 4, 20, 4);
            t.resizeTextForBestFit = false;      // genislik olcumu sabit puntoyla yapilir
            t.verticalOverflow = VerticalWrapMode.Overflow;
            b.Label = t;
            s.gameObject.SetActive(false);
            return b;
        }

        /// <summary>Kuyruk: 45 derece donuk kucuk kare, merkezinden yerlesir.</summary>
        static void Pivot(Shape s, Vector2 pos)
        {
            s.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            s.rectTransform.anchoredPosition = pos;
            s.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        // ---------- ekranin kullandiklari

        public void Begin(int temper)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _cool = 0f; _btn.alpha = 1f;
            _mine.Hide();
            Close();
            SetRival(temper);
        }

        /// <summary>Karsidaki rakip degisti: eskisinin balonu ve bekleyen cevabi silinir.</summary>
        public void SetRival(int temper)
        {
            _temper = Mathf.Clamp(temper, 0, 2);
            _gone = false; _next = null; _last = null;
            _his.Hide();
        }

        public void End()
        {
            _next = null;
            _mine.Hide(); _his.Hide();
            Close();
            gameObject.SetActive(false);
        }

        /// <summary>Rakip kendiliginden konusur (durum: arrive, raise, answer, flee, pink). Bekleyen cevabin yerine gecer.</summary>
        public void Rival(string group, float chance, float delay)
        {
            if (_gone || !gameObject.activeInHierarchy || Random.value > chance) return;
            Queue("chat.r." + group + "." + _temper, delay);
        }

        /// <summary>Rakip son sozunu soyler ve gider.</summary>
        public void RivalLeaves()
        {
            Rival("flee", 1f, 0f);
            _gone = true;
        }

        public void Close()
        {
            _panel.SetActive(false);
            _catcher.SetActive(false);
        }

        // ---------- ic isler

        void Open()
        {
            if (IsOpen) { Close(); return; }
            if (_cool > 0f) return;              // art arda yazma siniri
            _catcher.SetActive(true);
            _panel.SetActive(true);
        }

        void Say(int i)
        {
            Close();
            if (_cool > 0f) return;
            _cool = Cooldown;
            _btn.alpha = 0.45f;
            _mine.Show(Loc.T("chat.p." + i));
            if (_gone) return;
            string key = "chat.a." + i + "." + _temper;
            if (key == _last) key = "chat.r.any." + _temper;   // ayni cevap ust uste gelmesin
            Queue(key, Random.Range(0.8f, 1.8f));
        }

        void Queue(string key, float delay)
        {
            _next = key;
            _nextIn = delay;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _mine.Tick(dt);
            _his.Tick(dt);
            if (_cool > 0f)
            {
                _cool -= dt;
                if (_cool <= 0f) _btn.alpha = 1f;
            }
            if (_next == null) return;
            _nextIn -= dt;
            if (_nextIn > 0f) return;
            _last = _next;
            _next = null;
            _his.Show(Loc.T(_last));
        }
    }
}
