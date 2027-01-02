// LR / Istanbul Sokak Yarislari - Arayuz kiti ekleri: koyu cam panel (Kit/panel 9 dilim, kizil kenar, altin kose),
// secim cercevesi, kart arka plan gorseli, sinif/lig/VIP/basarim/sandik/gunluk rozetleri ve rakip portreleri.
// Tum gorseller istege bagli: dosya yoksa UI.Sprite null doner ve eski prosedurel gorunum kullanilir.
using LR.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public static class UIX
    {
        // marka paleti
        public static readonly Color Carbon = Pal.Hex("0B0B0F");
        public static readonly Color Crimson = Pal.Hex("FF6A1A");
        public static readonly Color Gold = Pal.Hex("F2B33D");
        public static readonly Color Snow = Pal.Hex("F5F5F7");
        public static readonly Color Neon = Pal.Hex("FF6A1A");       // 3.0 arayuzunun turuncu neonu
        public static readonly Color Coal = Pal.Hex("0C0D11");
        public static readonly Color Dim = Pal.Hex("ACB2BE");

        /// <summary>3.0 kutusu: egik koyu cam, altta ince turuncu cizgi.</summary>
        public static Shape NeonBox(Transform p, string name, Anc a, float x, float y, float w, float h, float alpha = 0.82f)
        {
            var s = UI.Box(p, name, a, x, y, w, h, Pal.A(Coal, alpha), h * 0.22f);
            s.raycastTarget = true;
            // egik kutunun alt kenari sola kayiktir: cizgi de onunla kayar
            UI.Box(s.transform, "Line", Anc.BC, -h * 0.11f, 0, w, 3f, Neon);
            return s;
        }

        /// <summary>Ekran basligi: egik turuncu isaret + kalin italik yazi.</summary>
        public static Text Title(Transform p, string key, float x, float y, float w)
        {
            UI.Box(p, "Mark", Anc.TL, x + 6f, y + 8f, 12, 46, Neon, 14f);
            return UI.L(p, key, Anc.TL, x + 36f, y, w - 36f, 60, UI.FBlack, 46, Snow, TextAnchor.MiddleLeft, true);
        }

        /// <summary>Ortalanmis icerik sutunu: genis ekranda ekranin ortasinda, 16:9 ve 4:3'te kenardan kenara ayni yerde kalir.</summary>
        /// <summary>Genis ekranda ortalanan, boyu ekrani dolduran 1920'lik calisma alani: icerik sola yapisik kalmaz.</summary>
        public static RectTransform Center(Transform root, float w = 1920f)
        {
            var rt = UI.Rect(root, "Center");
            rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, 0f); rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        public static RectTransform Column(Transform root, float w)
        {
            return UI.Place(UI.Rect(root, "Col"), Anc.TC, 0, 0, w, 1080);
        }

        /// <summary>Simge + tutar, dugmenin ortasinda (fiyat dugmeleri).</summary>
        public static Text PriceLabel(Button b, string icon, string text, int size)
        {
            var rt = (RectTransform)b.transform;
            float w = rt.sizeDelta.x, h = rt.sizeDelta.y, isz = h * 0.58f;
            UI.Img(b.transform, "PIco", Anc.ML, h * 0.42f, 0, isz, isz, icon);
            var t = UI.Label(b.transform, "Label", Anc.ML, h * 0.42f + isz + 8f, 0, w - h * 0.84f - isz - 8f, h - 10f, UI.FBlack, size, Snow, TextAnchor.MiddleCenter);
            t.text = text;
            return t;
        }

        /// <summary>Odulun en degerli parcasinin simgesi: kutu, Pro Kart, altin, jeton.</summary>
        public static string RewardIcon(int crate, int proCard, int gold)
        {
            if (crate >= 0) return First(CratePath(crate), "Icons/set/sandik");
            if (proCard >= 0) return PartIcon(proCard);
            return gold > 0 ? "Icons/set/altin" : "Icons/set/nakit";
        }

        public static readonly Vector4 PanelBorder = new Vector4(120, 110, 120, 110);
        const float PanelPad = 12f;        // Kit/panel kaynak gorselindeki saydam kenar payi (px)

        public static Sprite PanelSprite { get { return UI.Sliced("Kit/panel", PanelBorder); } }

        public static bool Has(string sprite) { return !string.IsNullOrEmpty(sprite) && UI.Sprite(sprite) != null; }

        /// <summary>Ilk bulunan gorselin yolu; hicbiri yoksa son yol (UI.Img onu saydam yapar).</summary>
        public static string First(params string[] paths)
        {
            for (int i = 0; i < paths.Length; i++) if (Has(paths[i])) return paths[i];
            return paths.Length > 0 ? paths[paths.Length - 1] : "";
        }

        /// <summary>Yeni ikon seti (Icons/set/ad), yoksa eski ikon.</summary>
        public static string Icon(string setName, string oldPath = null)
        {
            string p = "Icons/set/" + setName;
            if (Has(p) || string.IsNullOrEmpty(oldPath)) return p;
            return oldPath;
        }

        // ---------- koyu cam panel

        /// <summary>Koyu cam panel: Kit/panel 9 dilimli cerceve; gorsel yoksa koyu degrade + ince kizil kenar.
        /// Donen Shape saydamdir (dokunma alani), cerceve "Frame" adli ilk cocuktur.</summary>
        public static Shape GlassPanel(Transform p, string name, Anc a, float x, float y, float w, float h, bool raycast = true, float alpha = 0.96f)
        {
            var s = UI.Box(p, name, a, x, y, w, h, Color.white, 0f, Mathf.Min(18f, h * 0.2f));
            s.raycastTarget = raycast;   // arkadaki dokunmalari engelle
            var sp = PanelSprite;
            if (sp != null)
            {
                s.SetFill(new Color(0, 0, 0, 0));
                var fr = UI.Rect(s.transform, "Frame");
                fr.SetAsFirstSibling();
                var im = fr.gameObject.AddComponent<Image>();
                im.sprite = sp; im.type = Image.Type.Sliced; im.fillCenter = true; im.raycastTarget = false;
                im.color = new Color(1, 1, 1, alpha);
                float m = FrameMul(w, h);
                FitFrame(fr, m);
                im.pixelsPerUnitMultiplier = m;
            }
            else
            {
                s.SetGradient(Pal.Hex("17171E", 0.92f * alpha), Pal.A(Carbon, 0.94f * alpha));
                s.Border = 1.5f; s.BorderColor = Pal.A(Crimson, 0.75f);
            }
            return s;
        }

        /// <summary>Cam panel, sol kenarinda renkli serit ile (liste satirlari icin hafif surum).</summary>
        public static Shape GlassRow(Transform p, string name, Anc a, float x, float y, float w, float h, Color stripe, float fillAlpha = 0.72f)
        {
            var s = UI.Box(p, name, a, x, y, w, h, Color.white, 0f, Mathf.Min(14f, h * 0.2f));
            s.SetGradient(Pal.Hex("1D2029", fillAlpha), Pal.A(Coal, fillAlpha));
            s.Border = 1f; s.BorderColor = new Color(1f, 1f, 1f, 0.07f);
            s.LeftStripe = true; s.StripeColor = stripe; s.StripeWidth = 5f;
            return s;
        }

        // kucuk kartlarda kose ve kenar kalinligini orantili tutar (buyuk panelde acilir pencere ile ayni)
        static float FrameMul(float w, float h) { return Mathf.Max(1.8f, 330f / Mathf.Max(40f, Mathf.Min(w, h))); }

        static void FitFrame(RectTransform fr, float m)
        {
            float pad = PanelPad / m;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.pivot = new Vector2(0.5f, 0.5f);
            fr.offsetMin = new Vector2(-pad, -pad); fr.offsetMax = new Vector2(pad, pad);
        }

        /// <summary>Kartin ustune yalnizca kenarlari ciz (ortasi bos): kart gorseli varken cerceve gorunur kalsin.</summary>
        public static void FrameOverlay(Transform card, float mult = 6f)
        {
            var sp = PanelSprite;
            if (sp == null) return;
            var fr = UI.Rect(card, "FrameTop");
            var im = fr.gameObject.AddComponent<Image>();
            im.sprite = sp; im.type = Image.Type.Sliced; im.fillCenter = false; im.raycastTarget = false;
            im.pixelsPerUnitMultiplier = mult;
            FitFrame(fr, mult);
        }

        /// <summary>Secim vurgusu: cerceve ustunde, iceriklerin altinda ince renkli kenar. width 0 = kapali.
        /// top: kart gorseli tum alani kapliyorsa vurgu en uste cizilir.</summary>
        public static void Highlight(Shape s, float width, Color c, bool top = false)
        {
            if (s == null) return;
            var tr = s.transform.Find("Edge");
            Shape e;
            if (tr == null)
            {
                var rt = UI.Stretch(UI.Rect(s.transform, "Edge"));
                if (top) rt.SetAsLastSibling();
                else rt.SetSiblingIndex(s.transform.Find("Frame") != null ? 1 : 0);
                e = rt.gameObject.AddComponent<Shape>();
                e.SetFill(new Color(0, 0, 0, 0));
                e.raycastTarget = false;
                Vector2 sz = s.rectTransform.sizeDelta;
                e.ChamferAll = true;
                e.Chamfer = 34f / FrameMul(sz.x, sz.y);
            }
            else e = tr.GetComponent<Shape>();
            e.Border = width; e.BorderColor = c;
            e.gameObject.SetActive(width > 0f);
            e.SetVerticesDirty();
        }

        /// <summary>Kenardan iceri koyulasan degrade (kart gorseli uzerinde yazi okunurlugu icin).
        /// fromTop: ustten asagi; inset/chamfer: cam cercevenin pahli koselerinden tasmasin.</summary>
        public static Shape Shade(Transform p, float h, float edgeAlpha, bool fromTop = false, float inset = 0f, float chamfer = 0f)
        {
            var s = UI.Box(p, fromTop ? "ShadeTop" : "Shade", fromTop ? Anc.TC : Anc.BC, 0, 0, 10, h, Color.white);
            var rt = s.rectTransform;
            rt.anchorMin = new Vector2(0, fromTop ? 1 : 0); rt.anchorMax = new Vector2(1, fromTop ? 1 : 0);
            rt.pivot = new Vector2(0.5f, fromTop ? 1 : 0);
            rt.sizeDelta = new Vector2(-inset * 2f, h);
            rt.anchoredPosition = new Vector2(0, fromTop ? -inset : inset);
            var dark = new Color(0.03f, 0.03f, 0.045f, edgeAlpha);
            var clear = new Color(0.03f, 0.03f, 0.045f, 0f);
            if (fromTop) s.SetGradient(dark, clear); else s.SetGradient(clear, dark);
            if (chamfer > 0f) { s.Chamfer = chamfer; s.ChamferAll = true; }
            return s;
        }

        /// <summary>Kart arka plan gorseli: alani kirparak doldurur (envelope), cam cercevenin pahli bicimiyle maskelenir.
        /// Gorsel yoksa hicbir sey eklenmez, null doner. Golgeler icin kap: donen Image'in parent'i.</summary>
        public static Image CoverArt(Transform card, string sprite, float w, float h, float inset)
        {
            var sp = UI.Sprite(sprite);
            if (sp == null) return null;
            RectTransform clip;
            var frame = PanelSprite;
            if (frame != null)
            {
                // maske: cerceveyle ayni dilimli gorsel (saydam koseler disarida kalir)
                float m = FrameMul(w, h);
                clip = UI.Rect(card, "Art");
                FitFrame(clip, m);
                var mi = clip.gameObject.AddComponent<Image>();
                mi.sprite = frame; mi.type = Image.Type.Sliced; mi.fillCenter = true; mi.raycastTarget = false;
                mi.pixelsPerUnitMultiplier = m;
                var mask = clip.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = false;
            }
            else
            {
                clip = UI.Stretch(UI.Rect(card, "Art"), inset, inset, inset, inset);
                clip.gameObject.AddComponent<RectMask2D>();
            }
            float cw = Mathf.Max(1f, w - inset * 2f), ch = Mathf.Max(1f, h - inset * 2f);
            float ar = sp.rect.width / Mathf.Max(1f, sp.rect.height);
            float iw = cw, ih = cw / ar;
            if (ih < ch) { ih = ch; iw = ch * ar; }
            var rt = UI.Place(UI.Rect(clip, "I"), Anc.C, 0, 0, iw, ih);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp; img.preserveAspect = false; img.raycastTarget = false;
            // cerceve kenari resmin USTUNDE: kizil kenar ve altin koseler gorunur kalir (orta seffaf)
            if (frame != null)
            {
                var edgeSp = UI.Sliced("Kit/panel_edge", PanelBorder);
                if (edgeSp != null)
                {
                    float m2 = FrameMul(w, h);
                    var er = UI.Rect(card, "ArtEdge");
                    FitFrame(er, m2);
                    var ei = er.gameObject.AddComponent<Image>();
                    ei.sprite = edgeSp; ei.type = Image.Type.Sliced; ei.fillCenter = true; ei.raycastTarget = false;
                    ei.pixelsPerUnitMultiplier = m2;
                }
            }
            return img;
        }

        /// <summary>Butona sol ikon (Icons/set/ad); yazi saga kayar. Ikon yoksa buton degismez.</summary>
        public static void ButtonIcon(Button b, string setName)
        {
            if (b == null) return;
            string path = "Icons/set/" + setName;
            if (!Has(path)) return;
            var rt = (RectTransform)b.transform;
            float h = rt.sizeDelta.y;
            float sz = Mathf.Max(24f, h - 26f);
            UI.Img(b.transform, "Ico", Anc.ML, h * 0.3f, 0, sz, sz, path);
            var lt = b.transform.Find("Label") as RectTransform;
            if (lt != null)
            {
                float shift = sz * 0.5f + 4f;
                lt.anchoredPosition = new Vector2(lt.anchoredPosition.x + shift, lt.anchoredPosition.y);
                lt.sizeDelta = new Vector2(Mathf.Max(40f, lt.sizeDelta.x - shift * 2f + 8f), lt.sizeDelta.y);
            }
        }

        // ---------- rozetler

        public static string ClassPath(CarClass c) { return "Badges/sinif_" + c.ToString(); }
        public static string ClassPath(string letter) { return "Badges/sinif_" + letter; }

        /// <summary>UI.ClassBadge + rozet gorseli (Badges/sinif_X); gorsel yoksa harfli kutu kalir.</summary>
        public static Shape ClassBadge(Transform p, Anc a, float x, float y, float size, CarClass cls)
        {
            var s = UI.ClassBadge(p, a, x, y, size, cls);
            var lt = s.transform.Find("C");
            SetClassBadge(s, lt != null ? lt.GetComponent<Text>() : null, cls);
            return s;
        }

        /// <summary>Sinif rozetini gunceller: gorsel varsa kutu ve harf gizlenir, yoksa sinif rengi + harf.</summary>
        public static void SetClassBadge(Shape s, Text letter, CarClass cls)
        {
            if (s == null) return;
            var sp = UI.Sprite(ClassPath(cls));
            var tr = s.transform.Find("BadgeImg");
            Image im = tr != null ? tr.GetComponent<Image>() : null;
            if (sp != null)
            {
                if (im == null)
                {
                    var rt = UI.Stretch(UI.Rect(s.transform, "BadgeImg"), -4, -4, -4, -4);
                    im = rt.gameObject.AddComponent<Image>();
                    im.preserveAspect = true; im.raycastTarget = false;
                }
                im.sprite = sp; im.color = Color.white;
                im.gameObject.SetActive(true);
                s.SetFill(new Color(0, 0, 0, 0)); s.Border = 0f;
                if (letter != null) { letter.text = cls.ToString(); letter.gameObject.SetActive(false); }
            }
            else
            {
                if (im != null) im.gameObject.SetActive(false);
                s.SetFill(Pal.ClassColor(cls)); s.Border = 2f;
                if (letter != null)
                {
                    letter.gameObject.SetActive(true);
                    letter.text = cls.ToString();
                    letter.color = cls == CarClass.A ? Pal.Ink : Color.white;
                }
            }
            s.SetVerticesDirty();
        }

        /// <summary>Yalniz harf olarak yazilan sinifin yanina/yerine rozet: gorsel varsa harf gizlenir.</summary>
        public static Image ClassMark(Transform p, Anc a, float x, float y, float size, string letter, Text fallback)
        {
            string path = ClassPath(letter);
            if (!Has(path)) return null;
            var im = UI.Img(p, "ClsImg", a, x, y, size, size, path);
            if (fallback != null) fallback.gameObject.SetActive(false);
            return im;
        }

        /// <summary>Harfli filtre butonuna rozet (B / A / S).</summary>
        public static void ClassOnButton(Button b, string letter, float size)
        {
            if (b == null) return;
            var lt = b.transform.Find("Label");
            ClassMark(b.transform, Anc.C, 0, 0, size, letter, lt != null ? lt.GetComponent<Text>() : null);
        }

        /// <summary>Rozet gorseli, yoksa yedek ikon.</summary>
        public static Image Badge(Transform p, string name, Anc a, float x, float y, float w, float h, string sprite, string fallback)
        {
            return UI.Img(p, name, a, x, y, w, h, string.IsNullOrEmpty(fallback) ? sprite : First(sprite, fallback));
        }

        // lig: 0 BRONZ 1 GUMUS 2 ALTIN 3 PLATIN 4 ELMAS 5 EFSANE
        public static string LeaguePath(int league)
        {
            if (league == 3) return First("Badges/lig_platin", "Badges/lig_4");
            return "Badges/lig_" + (league >= 4 ? league : Mathf.Clamp(league + 1, 1, 3));
        }

        // USTA 1..10 -> vip_1..vip_10 (Romen rakami, iki seviyede bir renk); 0 = rozet yok
        public static string VipPath(int vip)
        {
            if (vip <= 0) return null;
            return "Badges/vip_" + Mathf.Clamp(vip, 1, 10);
        }

        public static string AchievementPath(int index) { return "Badges/basarim_" + (index + 1).ToString("00"); }

        static readonly string[] CrateNames = { "sandik_bronz", "sandik_gumus", "sandik_altin" };
        public static string CratePath(int type) { return "Badges/" + CrateNames[Mathf.Clamp(type, 0, 2)]; }

        public static string DailyPath(int day) { return "Badges/gunluk_" + Mathf.Clamp(day, 1, 7); }

        // ---------- rakip portreleri (Career.Rivals sirasinda rakip_01..rakip_15)

        public static string RivalPortrait(int index) { return "Rivals/rakip_" + (Mathf.Clamp(index, 0, 98) + 1).ToString("00"); }

        /// <summary>Kariyer adiyla eslesirse o rakip; degilse ada gore sabit bir portre.</summary>
        public static int RivalIndex(string name)
        {
            if (Career.Count <= 0) return 0;
            if (string.IsNullOrEmpty(name)) return 0;
            for (int i = 0; i < Career.Count; i++) if (Career.Rivals[i].Name == name) return i;
            int h = 0;
            for (int i = 0; i < name.Length; i++) h = (h * 31 + name[i]) & 0x7FFFFFFF;
            return h % Career.Count;
        }

        /// <summary>Portre gorseli varsa kutuya ekler ve Image doner; yoksa hicbir sey eklemez, null doner.</summary>
        public static Image Portrait(Transform box, string sprite, float inset)
        {
            var sp = UI.Sprite(sprite);
            if (sp == null) return null;
            var rt = UI.Stretch(UI.Rect(box, "Portrait"), inset, inset, inset, inset);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp; img.preserveAspect = true; img.raycastTarget = false;
            return img;
        }

        /// <summary>Kask avatari (portre yoksa yedek): degradeli daire + vizor.</summary>
        public static void Helmet(Transform box, float size, Color a, Color b, bool flip)
        {
            var helm = UI.Box(box, "H", Anc.C, 0, size * 0.04f, size * 0.72f, size * 0.68f, a);
            helm.Circle = true; helm.SetGradient(a, b);
            var vis = UI.Box(box, "V", Anc.C, (flip ? -1f : 1f) * size * 0.08f, size * 0.06f, size * 0.52f, size * 0.2f, Pal.Ink, size * 0.06f);
            vis.SetGradient(Pal.Hex("2C3442"), Pal.Ink);
        }

        /// <summary>Avatar kutusu: portre (Rivals/rakip_XX) varsa o, yoksa kask. Donen Image portredir (yoksa null).</summary>
        public static Image Avatar(Transform p, string name, Anc anc, float x, float y, float size, string portrait, Color a, Color b, bool flip, out Shape box)
        {
            box = UI.Box(p, name, anc, x, y, size, size, Pal.Hex("15151B", 0.95f), 0f, size * 0.12f);
            box.Border = 2f; box.BorderColor = Pal.A(Crimson, 0.85f);
            var img = string.IsNullOrEmpty(portrait) ? null : Portrait(box.transform, portrait, 2f);
            if (img == null)
            {
                if (Has("Icons/set/profil")) UI.Img(box.transform, "Pr", Anc.C, 0, 0, size * 0.74f, size * 0.74f, "Icons/set/profil");
                else Helmet(box.transform, size, a, b, flip);
            }
            return img;
        }

        // yukseltme parcalari: Motor, Aktarma, Turbo, Nitro, Lastik, Suspansiyon, Fren, Aerodinamik
        public static readonly string[] PartIcons = { "motor", "sanziman", "turbo", "nitro", "lastik", "suspansiyon", "jant", "hiz" };
        public static string PartIcon(int part) { return "Icons/set/" + PartIcons[Mathf.Clamp(part, 0, PartIcons.Length - 1)]; }
    }

    /// <summary>Giris hareketi: oge kendi yerine kayarak ve belirerek gelir. Ekran kapanirsa oldugu gibi yerine oturur.</summary>
    public sealed class SlideIn : MonoBehaviour
    {
        RectTransform _rt;
        CanvasGroup _cg;
        Vector2 _home, _off;
        float _t, _dur;

        public static void Play(RectTransform rt, float dx, float dy, float delay, float dur = 0.38f)
        {
            if (rt == null) return;
            var s = rt.GetComponent<SlideIn>();
            if (s == null)
            {
                s = rt.gameObject.AddComponent<SlideIn>();
                s._rt = rt;
                s._home = rt.anchoredPosition;
                s._cg = rt.GetComponent<CanvasGroup>();
                if (s._cg == null) s._cg = rt.gameObject.AddComponent<CanvasGroup>();
            }
            s._off = new Vector2(dx, dy);
            s._t = -delay;
            s._dur = Mathf.Max(0.05f, dur);
            s.enabled = true;
            s.Step(0f);
        }

        void Update() { Step(Time.unscaledDeltaTime); }

        void Step(float dt)
        {
            if (_rt == null) return;
            _t += dt;
            float q = Mathf.Clamp01(_t / _dur) - 1f;
            bool far = Mathf.Abs(_off.x) + Mathf.Abs(_off.y) > 300f;  // tam en seritler tasmaz: kenari acilmasin
            float k = far ? 1f - q * q * q * q : 1f + 2.1f * q * q * q + 1.1f * q * q;   // hizli gelir, az fazla gider, yerine doner
            _rt.anchoredPosition = _home + _off * (1f - k);
            _cg.alpha = Mathf.Clamp01(k * 1.6f);
            if (_t >= _dur) enabled = false;
        }

        void OnDisable()
        {
            if (_rt == null) return;
            _rt.anchoredPosition = _home;
            _cg.alpha = 1f;
        }
    }

    /// <summary>Sayiyi 0'dan hedefe sayar (odul, toplam, istatistik).</summary>
    public sealed class CountUp : MonoBehaviour
    {
        Text _x;
        string _pre, _post;
        long _to, _cur;
        float _t, _dur;

        public static void Play(Text x, long to, float delay, float dur = 0.6f, string pre = "", string post = "")
        {
            if (x == null) return;
            var c = x.GetComponent<CountUp>();
            if (c == null) c = x.gameObject.AddComponent<CountUp>();
            c._x = x; c._to = to; c._pre = pre; c._post = post;
            c._t = -delay; c._dur = Mathf.Max(0.05f, dur); c._cur = 0;
            x.text = pre + Loc.Money(0) + post;
            c.enabled = true;
        }

        void Update()
        {
            if (_x == null) return;
            _t += Time.unscaledDeltaTime;
            double k = Mathf.Clamp01(_t / _dur);
            k = 1.0 - (1.0 - k) * (1.0 - k) * (1.0 - k);
            long v = _t >= _dur ? _to : (long)(_to * k);
            if (v != _cur) { _cur = v; _x.text = _pre + Loc.Money(v) + _post; }
            if (_t >= _dur) enabled = false;
        }

        void OnDisable() { if (_x != null) _x.text = _pre + Loc.Money(_to) + _post; }
    }

    /// <summary>Kazanc akisi: birkac jeton bir noktadan toplam kutusuna ucar (host'un sol ustune gore konumlar).</summary>
    public sealed class CoinStream : MonoBehaviour
    {
        const float Fly = 0.55f, Gap = 0.07f;
        RectTransform[] _coins;
        Vector2 _from, _to;
        float _t;
        int _landed;

        public static void Play(RectTransform host, Vector2 from, Vector2 to, int n, float delay)
        {
            if (host == null || !UIX.Has("Icons/set/nakit")) return;
            var s = host.gameObject.AddComponent<CoinStream>();
            s._from = from; s._to = to; s._t = -delay;
            s._coins = new RectTransform[n];
            for (int i = 0; i < n; i++)
            {
                var im = UI.Img(host, "Coin", Anc.TL, from.x, from.y, 44, 44, "Icons/set/nakit");
                im.gameObject.SetActive(false);
                s._coins[i] = im.rectTransform;
            }
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            for (int i = _landed; i < _coins.Length; i++)
            {
                float k = (_t - i * Gap) / Fly;
                var c = _coins[i];
                if (c == null || k < 0f) continue;
                if (k >= 1f)
                {
                    Destroy(c.gameObject);
                    _landed = i + 1;
                    if (i % 3 == 0 && AudioSynth.I != null) AudioSynth.I.Play(Sfx.Coin, 0.45f);
                    continue;
                }
                if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);
                float e = k * k * (3f - 2f * k);
                float x = Mathf.Lerp(_from.x, _to.x, e) + Mathf.Sin(k * Mathf.PI) * (i % 2 == 0 ? 70f : -40f);
                float y = Mathf.Lerp(_from.y, _to.y, e);
                c.anchoredPosition = new Vector2(x, -y);
            }
            if (_landed >= _coins.Length) Destroy(this);
        }
    }
}
