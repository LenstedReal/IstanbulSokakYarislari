// LR / Istanbul Sokak Yarislari - Arayuz yapi taslari (uGUI, 1920x1080 referans).
// Shape: egik/pahli panel ve buton (degrade + kenarlik), Arc: halka ve gosterge yaylari.
// Tum metinler LocalizedText ile anahtardan gelir; sabit metin yazilmaz.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LR.Game
{
    public enum Anc { TL, TC, TR, ML, C, MR, BL, BC, BR }

    public static class Pal
    {
        public static readonly Color Panel = Hex("0E1117", 0.9f);
        public static readonly Color Panel2 = Hex("141821", 0.88f);
        public static readonly Color Red = Hex("E6192E");
        public static readonly Color Red2 = Hex("FF2438");
        public static readonly Color RedDark = Hex("8A0010");
        public static readonly Color Gold = Hex("FFB800");
        public static readonly Color Gold2 = Hex("FFD84D");
        public static readonly Color Cyan = Hex("00D4FF");
        public static readonly Color Green = Hex("22E56A");
        public static readonly Color Grey = Hex("AEB6C4");
        public static readonly Color Grey2 = Hex("6A707C");
        public static readonly Color White = Color.white;
        public static readonly Color Ink = Hex("0B0D12");
        public static readonly Color Orange = Hex("FF8A1F");
        public static readonly Color Navy = Hex("0A0E1E", 0.92f);

        public static Color Hex(string h, float a = 1f)
        {
            Color c;
            if (!h.StartsWith("#")) h = "#" + h;
            if (!ColorUtility.TryParseHtmlString(h, out c)) c = Color.magenta;
            c.a = a;
            return c;
        }
        public static Color A(Color c, float a) { c.a = a; return c; }
        public static Color ClassColor(LR.Economy.CarClass c)
        {
            switch (c) { case LR.Economy.CarClass.S: return UIX.Neon; case LR.Economy.CarClass.A: return Gold; default: return Cyan; }
        }
    }

    /// <summary>Egik (skew), pahli (chamfer), degradeli, kenarlikli dortgen ya da daire.</summary>
    public sealed class Shape : MaskableGraphic
    {
        public float Skew;                 // ust kenarin alta gore yatay kaymasi (px)
        public float Chamfer;              // sag-ust ve sol-alt kose pahi (px)
        public bool ChamferAll;
        public Color Top = Color.white, Bottom = Color.white;
        public bool Gradient;
        public float Border;
        public Color BorderColor = Color.white;
        public bool Circle;
        public bool LeftStripe;            // sol kenarda renkli serit (panel vurgusu)
        public Color StripeColor = Color.red;
        public float StripeWidth = 6f;

        public void SetFill(Color c) { Top = c; Bottom = c; Gradient = false; SetVerticesDirty(); }
        public void SetGradient(Color top, Color bottom) { Top = top; Bottom = bottom; Gradient = true; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            var outer = Poly(r, 0f);
            if (Border > 0f)
            {
                var inner = Poly(r, Border);
                Ring(vh, outer, inner, BorderColor * color);
                Fill(vh, inner, r);
            }
            else Fill(vh, outer, r);
            if (LeftStripe && !Circle)
            {
                var s = new Rect(r.xMin, r.yMin, StripeWidth, r.height);
                Fill(vh, Poly(s, 0f, true), s, StripeColor * color);
            }
        }

        List<Vector2> Poly(Rect r, float inset, bool plain = false)
        {
            var p = new List<Vector2>();
            float x0 = r.xMin + inset, x1 = r.xMax - inset, y0 = r.yMin + inset, y1 = r.yMax - inset;
            if (x1 < x0) x1 = x0;
            if (y1 < y0) y1 = y0;
            if (Circle && !plain)
            {
                Vector2 c = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
                float rx = (x1 - x0) * 0.5f, ry = (y1 - y0) * 0.5f;
                int seg = 48;
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    p.Add(new Vector2(c.x + Mathf.Cos(a) * rx, c.y + Mathf.Sin(a) * ry));
                }
                return p;
            }
            float sk = plain ? 0f : Skew * 0.5f;
            float ch = plain ? 0f : Mathf.Max(0f, Chamfer - inset * 0.4f);
            ch = Mathf.Min(ch, (y1 - y0) * 0.5f);
            // saat yonu tersine: sol-alt, sag-alt, sag-ust, sol-ust (egim: ust saga kayar)
            Vector2 bl = new Vector2(x0 - sk, y0), br = new Vector2(x1 - sk, y0), tr = new Vector2(x1 + sk, y1), tl = new Vector2(x0 + sk, y1);
            if (ch > 0f)
            {
                p.Add(bl + new Vector2(ch, 0)); p.Add(br);
                if (ChamferAll) { p[p.Count - 1] = br - new Vector2(ch, 0); p.Add(br + new Vector2(0, ch)); }
                p.Add(tr - new Vector2(0, ch)); p.Add(tr - new Vector2(ch, 0));
                p.Add(tl);
                if (ChamferAll) { p[p.Count - 1] = tl + new Vector2(ch, 0); p.Add(tl - new Vector2(0, ch)); }
                p.Add(bl + new Vector2(0, ch));
            }
            else { p.Add(bl); p.Add(br); p.Add(tr); p.Add(tl); }
            return p;
        }

        void Fill(VertexHelper vh, List<Vector2> pts, Rect r, Color? solid = null)
        {
            int start = vh.currentVertCount;
            Vector2 c = Vector2.zero;
            foreach (var q in pts) c += q;
            c /= pts.Count;
            vh.AddVert(c, Col(c, r, solid), Vector2.zero);
            foreach (var q in pts) vh.AddVert(q, Col(q, r, solid), Vector2.zero);
            for (int i = 0; i < pts.Count; i++)
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % pts.Count);
        }

        void Ring(VertexHelper vh, List<Vector2> o, List<Vector2> inn, Color c)
        {
            if (o.Count != inn.Count) return;
            int start = vh.currentVertCount;
            for (int i = 0; i < o.Count; i++) { vh.AddVert(o[i], c, Vector2.zero); vh.AddVert(inn[i], c, Vector2.zero); }
            for (int i = 0; i < o.Count; i++)
            {
                int a = start + i * 2, b = start + ((i + 1) % o.Count) * 2;
                vh.AddTriangle(a, b, a + 1);
                vh.AddTriangle(b, b + 1, a + 1);
            }
        }

        Color32 Col(Vector2 q, Rect r, Color? solid)
        {
            if (solid.HasValue) return solid.Value;
            Color c = Gradient ? Color.Lerp(Bottom, Top, Mathf.InverseLerp(r.yMin, r.yMax, q.y)) : Top;
            return c * color;
        }
    }

    /// <summary>Halka yayi: aci derece, 0 = sag, saat yonu tersine pozitif. Fill 0..1 baslangictan itibaren.</summary>
    public sealed class Arc : MaskableGraphic
    {
        public float From = 0f, To = 360f, Thickness = 10f, Fill = 1f;
        public int Segments = 64;
        public Color ColorA = Color.white, ColorB = Color.white;

        public void SetFill(float f) { if (Mathf.Abs(f - Fill) > 0.0005f) { Fill = f; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Vector2 c = r.center;
            float ro = Mathf.Min(r.width, r.height) * 0.5f, ri = Mathf.Max(0f, ro - Thickness);
            float end = Mathf.Lerp(From, To, Mathf.Clamp01(Fill));
            int seg = Mathf.Max(2, Mathf.CeilToInt(Segments * Mathf.Abs(end - From) / 360f));
            if (Mathf.Abs(end - From) < 0.01f) return;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg;
                float a = Mathf.Lerp(From, end, t) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Color col = Color.Lerp(ColorA, ColorB, t) * color;
                vh.AddVert(c + d * ro, col, Vector2.zero);
                vh.AddVert(c + d * ri, col, Vector2.zero);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2;
                vh.AddTriangle(a, a + 2, a + 1);
                vh.AddTriangle(a + 2, a + 3, a + 1);
            }
        }
    }

    /// <summary>Basinca hafif kuculme + tiklama sesi.</summary>
    public sealed class PressFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float Scale = 0.95f;
        public Sfx Sound = Sfx.Click;
        public bool Silent;
        Vector3 _base = Vector3.one;
        bool _down;
        void Awake() { _base = transform.localScale; }
        public void OnPointerDown(PointerEventData e)
        {
            var b = GetComponent<Selectable>();
            if (b != null && !b.interactable) return;
            _down = true; _t = -1f; transform.localScale = _base * Scale;
            if (!Silent && AudioSynth.I != null) AudioSynth.I.Play(Sound);
        }
        public void OnPointerUp(PointerEventData e) { if (_down) { _down = false; _t = 0f; } }
        public void OnPointerExit(PointerEventData e) { if (_down) { _down = false; _t = 0f; } }

        float _t = -1f;   // birakinca: hizla acilir, biraz fazla gider, yerine oturur
        void Update()
        {
            if (_t < 0f) return;
            _t += Time.unscaledDeltaTime / 0.24f;
            if (_t >= 1f) { _t = -1f; transform.localScale = _base; return; }
            float k = 1f - Mathf.Cos(_t * Mathf.PI * 2.2f) * Mathf.Exp(-_t * 4.5f);
            transform.localScale = _base * Mathf.LerpUnclamped(Scale, 1f, k);
        }
        void OnDisable() { if (_down || _t >= 0f) { _down = false; _t = -1f; transform.localScale = _base; } }
    }

    /// <summary>Basili tutma butonu (yaris kontrolleri). Coklu dokunma destekli.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Held { get; private set; }
        public int PressCount;   // her basista artar (kenar algilama icin)
        public Action Down, Up;
        public float BaseScale = 1f;   // ayarlardaki pedal boyu
        int _pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (Held) return;
            _pointer = e.pointerId; Held = true; PressCount++;
            transform.localScale = Vector3.one * (0.94f * BaseScale);
            if (Down != null) Down();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (!Held || e.pointerId != _pointer) return;
            Held = false; _pointer = int.MinValue;
            transform.localScale = Vector3.one * BaseScale;
            if (Up != null) Up();
        }
        void OnDisable() { Clear(); }
        // uygulama odagi kaybederse (bildirim, arama) parmak kalkma olayi gelmeyebilir: basili takili kalmasin
        void OnApplicationFocus(bool focus) { if (!focus) Clear(); }
        void OnApplicationPause(bool paused) { if (paused) Clear(); }
        void Clear() { Held = false; _pointer = int.MinValue; transform.localScale = Vector3.one * BaseScale; }
    }

    public static class UI
    {
        public static Font FBlack, FXB, FBold, FMed;
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        public static void Init()
        {
            FBlack = Resources.Load<Font>("Fonts/Montserrat-BlackItalic");
            FXB = Resources.Load<Font>("Fonts/Montserrat-ExtraBoldItalic");
            FBold = Resources.Load<Font>("Fonts/Montserrat-Bold");
            FMed = Resources.Load<Font>("Fonts/Montserrat-Medium");
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (FBlack == null) FBlack = fallback;
            if (FXB == null) FXB = FBlack;
            if (FBold == null) FBold = fallback;
            if (FMed == null) FMed = FBold;
        }

        public static Sprite Sprite(string path)
        {
            Sprite s;
            if (_sprites.TryGetValue(path, out s)) return s;
            var t = Resources.Load<Texture2D>("UI/" + path);
            if (t == null) t = Resources.Load<Texture2D>(path);   // UI disindaki dokular (ör. Brand/cikartma_N onizlemesi)
            if (t == null) { _sprites[path] = null; return null; }
            t.wrapMode = TextureWrapMode.Clamp;
            s = UnityEngine.Sprite.Create(t, new UnityEngine.Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            s.name = path;
            _sprites[path] = s;
            return s;
        }

        static readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();

        /// <summary>9 dilimli (kenarlari korunarak uzayan) arayuz kiti gorseli.</summary>
        public static Sprite Sliced(string path, Vector4 border)
        {
            Sprite s;
            if (_sliced.TryGetValue(path, out s)) return s;
            var t = Resources.Load<Texture2D>("UI/" + path);
            if (t == null) { _sliced[path] = null; return null; }
            t.wrapMode = TextureWrapMode.Clamp;
            s = UnityEngine.Sprite.Create(t, new UnityEngine.Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.name = path;
            _sliced[path] = s;
            return s;
        }

        // arayuz kiti kaplamalari: sprite, dilim kenarlari (sol, alt, sag, ust), gorsel cekirdek yuksekligi (parlama payi haric)
        struct SkinDef { public string Path; public Vector4 Border; public float SrcH, CoreH; }
        static readonly SkinDef SkinRed = new SkinDef { Path = "Kit/btn_red", Border = new Vector4(96, 46, 96, 46), SrcH = 154, CoreH = 134 };
        static readonly SkinDef SkinDark = new SkinDef { Path = "Kit/btn_dark", Border = new Vector4(96, 46, 96, 46), SrcH = 155, CoreH = 135 };

        static bool SkinFor(Btn style, out SkinDef d)
        {
            switch (style)
            {
                case Btn.Gold: case Btn.Red: case Btn.TabOn: d = SkinRed; return true;
                case Btn.Dark: case Btn.Tab: d = SkinDark; return true;
                default: d = default(SkinDef); return false;
            }
        }

        /// <summary>Butonun prosedurel kutusunu gizleyip yerine kiti (koyu cam, kizil cerceve, egik koseler) giydirir.</summary>
        static Image ApplySkin(Shape s, Btn style)
        {
            var tr = s.transform.Find("Skin") as RectTransform;
            SkinDef d;
            if (!SkinFor(style, out d) || Sliced(d.Path, d.Border) == null)
            {
                if (tr != null) tr.gameObject.SetActive(false);
                return null;
            }
            Image im;
            if (tr == null)
            {
                tr = Rect(s.transform, "Skin");
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.pivot = new Vector2(0.5f, 0.5f);
                tr.SetAsFirstSibling();
                im = tr.gameObject.AddComponent<Image>();
                im.raycastTarget = false;
                im.type = Image.Type.Sliced;
                im.fillCenter = true;
            }
            else im = tr.GetComponent<Image>();
            tr.gameObject.SetActive(true);
            im.sprite = Sliced(d.Path, d.Border);
            float h = s.rectTransform.rect.height;
            if (h <= 1f) h = s.rectTransform.sizeDelta.y;
            h = Mathf.Max(24f, h);
            float k = h / d.CoreH;                       // kaynak px -> arayuz birimi
            float pad = (d.SrcH - d.CoreH) * 0.5f * k;    // parlama payi buton disina tasar
            tr.offsetMin = new Vector2(-pad, -pad); tr.offsetMax = new Vector2(pad, pad);
            im.pixelsPerUnitMultiplier = 1f / k;
            im.color = style == Btn.Ghost ? new Color(1, 1, 1, 0.75f) : Color.white;
            s.SetFill(new Color(1, 1, 1, 0f)); s.Border = 0f;   // dokunma alani kalir, gorunmez
            return im;
        }

        // ---------- yerlesim
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>CSS mantigi: x,y secilen kenar/ortadan iceri mesafe; w,h boyut.</summary>
        public static RectTransform Place(RectTransform rt, Anc a, float x, float y, float w, float h)
        {
            Vector2 an;
            switch (a)
            {
                case Anc.TL: an = new Vector2(0, 1); break;
                case Anc.TC: an = new Vector2(0.5f, 1); break;
                case Anc.TR: an = new Vector2(1, 1); break;
                case Anc.ML: an = new Vector2(0, 0.5f); break;
                case Anc.C: an = new Vector2(0.5f, 0.5f); break;
                case Anc.MR: an = new Vector2(1, 0.5f); break;
                case Anc.BL: an = new Vector2(0, 0); break;
                case Anc.BC: an = new Vector2(0.5f, 0); break;
                default: an = new Vector2(1, 0); break;
            }
            rt.anchorMin = an; rt.anchorMax = an; rt.pivot = an;
            float sx = an.x == 1 ? -1 : 1, sy = an.y == 1 ? -1 : 1;
            rt.anchoredPosition = new Vector2(an.x == 0.5f ? x : x * sx, an.y == 0.5f ? -y : y * sy);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        // ---------- grafikler
        public static Shape Box(Transform p, string name, Anc a, float x, float y, float w, float h, Color c, float skew = 0f, float chamfer = 0f)
        {
            var rt = Place(Rect(p, name), a, x, y, w, h);
            var s = rt.gameObject.AddComponent<Shape>();
            s.SetFill(c); s.Skew = skew; s.Chamfer = chamfer;
            s.raycastTarget = false;
            return s;
        }

        public static Shape Panel(Transform p, string name, Anc a, float x, float y, float w, float h, bool redStripe = false)
        {
            var s = Box(p, name, a, x, y, w, h, Color.white, 0f, 18f);
            s.SetGradient(Pal.Panel2, Pal.Panel);
            s.Border = 1.5f; s.BorderColor = new Color(1, 1, 1, 0.09f);
            if (redStripe) { s.LeftStripe = true; s.StripeColor = UIX.Neon; s.StripeWidth = 5f; }
            s.raycastTarget = true;   // arkadaki dokunmalari engelle
            return s;
        }

        public static Shape FullDim(Transform p, float alpha)
        {
            var rt = Stretch(Rect(p, "Dim"));
            rt.gameObject.AddComponent<Bleed>();   // centik seridi de kararsin
            var s = rt.gameObject.AddComponent<Shape>();
            s.SetFill(new Color(0.012f, 0.016f, 0.03f, alpha));
            s.raycastTarget = true;
            return s;
        }

        public static Image Img(Transform p, string name, Anc a, float x, float y, float w, float h, string sprite, bool preserve = true)
        {
            var rt = Place(Rect(p, name), a, x, y, w, h);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = Sprite(sprite);
            im.preserveAspect = preserve;
            im.raycastTarget = false;
            if (im.sprite == null) im.color = new Color(1, 1, 1, 0);
            return im;
        }

        public static Arc Ring(Transform p, string name, Anc a, float x, float y, float size, float thick, Color c, float from = 90f, float to = -270f)
        {
            var rt = Place(Rect(p, name), a, x, y, size, size);
            var r = rt.gameObject.AddComponent<Arc>();
            r.From = from; r.To = to; r.Thickness = thick; r.ColorA = c; r.ColorB = c;
            r.raycastTarget = false;
            return r;
        }

        // ---------- metin
        public static Text Label(Transform p, string name, Anc a, float x, float y, float w, float h, Font f, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Place(Rect(p, name), a, x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = f; t.fontSize = size; t.color = c; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(8, (int)(size * 0.55f));
            t.resizeTextMaxSize = size;
            t.supportRichText = true;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Anahtarli (yerellestirilmis) metin.</summary>
        public static Text L(Transform p, string key, Anc a, float x, float y, float w, float h, Font f, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft, bool upper = false)
        {
            var t = Label(p, "T_" + key, a, x, y, w, h, f, size, c, align);
            var lt = t.gameObject.AddComponent<LocalizedText>();
            lt.Upper = upper;
            lt.Set(key);
            return t;
        }

        public static void Shadow(Graphic g, float d = 2f, float a = 0.7f)
        {
            var s = g.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            s.effectColor = new Color(0, 0, 0, a);
            s.effectDistance = new Vector2(d, -d);
        }

        public static void SetKey(Text t, string key, params object[] args)
        {
            var lt = t.GetComponent<LocalizedText>();
            if (lt == null) lt = t.gameObject.AddComponent<LocalizedText>();
            lt.Set(key, args);
        }

        // ---------- butonlar
        public enum Btn { Gold, Dark, Red, Cyan, Tab, TabOn, Ghost, Green }

        public static Button Button(Transform p, string key, Anc a, float x, float y, float w, float h, Btn style, Action onClick, int fontSize = 0, float skew = -1f)
        {
            var rt = Place(Rect(p, "B_" + key), a, x, y, w, h);
            var s = rt.gameObject.AddComponent<Shape>();
            s.Skew = skew < 0f ? h * 0.25f : skew;
            s.raycastTarget = true;
            StyleShape(s, style);
            var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            var skin = s.transform.Find("Skin");
            b.targetGraphic = skin != null && skin.gameObject.activeSelf ? (Graphic)skin.GetComponent<Image>() : s;
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f); cb.fadeDuration = 0.06f;
            b.colors = cb;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            if (onClick != null) b.onClick.AddListener(() => { if (UIRoot.TapOk()) onClick(); });
            var fx = rt.gameObject.AddComponent<PressFx>();
            if (style == Btn.Gold || style == Btn.Green) fx.Sound = Sfx.Confirm;
            if (!string.IsNullOrEmpty(key))
            {
                int fs = fontSize > 0 ? fontSize : Mathf.RoundToInt(h * 0.4f);
                SkinDef sd;
                Color tc = (style == Btn.Gold && !SkinFor(style, out sd)) ? Pal.Hex("140D00") : Color.white;
                var t = L(rt, key, Anc.C, 0, 0, w - h * 0.5f - 12f, h - 8f, style == Btn.Gold ? FBlack : FXB, fs, tc, TextAnchor.MiddleCenter, true);
                t.name = "Label";
            }
            return b;
        }

        public static void StyleShape(Shape s, Btn style)
        {
            s.Border = 0f; s.Gradient = false;
            switch (style)
            {
                case Btn.Gold: s.SetGradient(Pal.Gold2, Pal.Gold); s.Border = 2f; s.BorderColor = Pal.Hex("FFF1B8"); break;
                case Btn.Red: s.SetGradient(Pal.Hex("FF8A3A"), Pal.Hex("D94E08")); s.Border = 2f; s.BorderColor = Pal.Hex("FFB88A"); break;
                case Btn.Cyan: s.SetGradient(Pal.Hex("38D8FF"), Pal.Hex("0A6FB0")); s.Border = 2f; s.BorderColor = Pal.Hex("9EEAFF"); break;
                case Btn.Green: s.SetGradient(Pal.Hex("3DF27F"), Pal.Hex("12A04A")); s.Border = 2f; s.BorderColor = Pal.Hex("B6FFD0"); break;
                case Btn.Tab: s.SetGradient(Pal.Hex("1A1F2B", 0.92f), Pal.Hex("10131B", 0.92f)); s.Border = 1.5f; s.BorderColor = new Color(1, 1, 1, 0.12f); break;
                case Btn.TabOn: s.SetGradient(Pal.Hex("FF8A3A"), Pal.Hex("D94E08")); s.Border = 2f; s.BorderColor = Pal.Hex("FFB88A"); break;
                case Btn.Ghost: s.SetFill(new Color(1, 1, 1, 0.06f)); s.Border = 1.5f; s.BorderColor = new Color(1, 1, 1, 0.35f); break;
                default: s.SetFill(Pal.Navy); s.Border = 2f; s.BorderColor = new Color(1, 1, 1, 0.35f); break;
            }
            ApplySkin(s, style);
            s.SetVerticesDirty();
        }

        public static void SetStyle(UnityEngine.UI.Button b, Btn style)
        {
            var s = b.GetComponent<Shape>();
            if (s != null) StyleShape(s, style);
            var t = b.transform.Find("Label");
            if (t != null) { var tx = t.GetComponent<Text>(); if (tx != null) tx.color = Color.white; }   // kit kaplamasinda tum yazilar beyaz
            var ic = b.transform.Find("Ico");
            if (ic != null) { var im = ic.GetComponent<Image>(); if (im != null) im.color = style == Btn.TabOn ? new Color(0.13f, 0.11f, 0.11f) : Color.white; }   // turuncu zeminde koyu siluet
            var sk = b.transform.Find("Skin");
            if (sk != null && sk.gameObject.activeSelf) b.targetGraphic = sk.GetComponent<Image>(); else if (s != null) b.targetGraphic = s;
        }

        public static void SetLabel(UnityEngine.UI.Button b, string key, params object[] args)
        {
            var t = b.transform.Find("Label");
            if (t != null) SetKey(t.GetComponent<Text>(), key, args);
        }

        /// <summary>Gorunmez dokunma alani (kart, ikon vb. icin).</summary>
        public static UnityEngine.UI.Button Hit(RectTransform rt, Action onClick, Sfx sound = Sfx.Click)
        {
            var g = rt.GetComponent<Graphic>();
            if (g == null)
            {
                var s = rt.gameObject.AddComponent<Shape>();
                s.SetFill(new Color(0, 0, 0, 0));
                g = s;
            }
            g.raycastTarget = true;
            var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            b.transition = Selectable.Transition.None;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            if (onClick != null) b.onClick.AddListener(() => { if (UIRoot.TapOk()) onClick(); });
            var fx = rt.gameObject.AddComponent<PressFx>(); fx.Sound = sound; fx.Scale = 0.97f;
            return b;
        }

        public static Shape ClassBadge(Transform p, Anc a, float x, float y, float size, LR.Economy.CarClass cls)
        {
            var s = Box(p, "Class", a, x, y, size, size, Pal.ClassColor(cls), size * 0.2f);
            s.Border = 2f; s.BorderColor = new Color(1, 1, 1, 0.8f);
            var t = Label(s.transform, "C", Anc.C, 0, 0, size, size, FBlack, Mathf.RoundToInt(size * 0.62f), cls == LR.Economy.CarClass.A ? Pal.Ink : Color.white, TextAnchor.MiddleCenter);
            t.text = cls.ToString();
            return s;
        }

        /// <summary>Yatay kaydirma alani (arac seridi). Icerik genisligi otomatik.</summary>
        public static RectTransform HScroll(Transform p, string name, Anc a, float x, float y, float w, float h, out ScrollRect sr)
        {
            var rt = Place(Rect(p, name), a, x, y, w, h);
            var bg = rt.gameObject.AddComponent<Shape>(); bg.SetFill(new Color(0, 0, 0, 0.001f)); bg.raycastTarget = true;
            rt.gameObject.AddComponent<RectMask2D>();
            sr = rt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = true; sr.vertical = false; sr.movementType = ScrollRect.MovementType.Elastic;
            sr.inertia = true; sr.decelerationRate = 0.12f; sr.scrollSensitivity = 30f;
            var content = Rect(rt, "Content");
            content.anchorMin = new Vector2(0, 0); content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 0.5f);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(w, 0);
            sr.content = content;
            sr.viewport = rt;
            return content;
        }

        public static RectTransform VScroll(Transform p, string name, Anc a, float x, float y, float w, float h, out ScrollRect sr)
        {
            var rt = Place(Rect(p, name), a, x, y, w, h);
            var bg = rt.gameObject.AddComponent<Shape>(); bg.SetFill(new Color(0, 0, 0, 0.001f)); bg.raycastTarget = true;
            rt.gameObject.AddComponent<RectMask2D>();
            sr = rt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic;
            sr.inertia = true; sr.decelerationRate = 0.12f; sr.scrollSensitivity = 30f;
            var content = Rect(rt, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0, h);
            sr.content = content;
            sr.viewport = rt;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static string CarSprite(string id) { return "Cars/k_" + id; }
    }
}
