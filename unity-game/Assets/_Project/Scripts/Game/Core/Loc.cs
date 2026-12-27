// LR / Istanbul Sokak Yarislari - Yerellestirme (TR / EN / DE / ES). Metinler Resources/Localization/*.json.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LR.Game
{
    public static class Loc
    {
        public static readonly string[] Languages = { "tr", "en", "de", "es" };
        static Dictionary<string, string> _cur = new Dictionary<string, string>();
        static Dictionary<string, string> _tr = new Dictionary<string, string>();
        public static string Lang { get; private set; }
        public static event Action Changed;

        public static void Init(string lang)
        {
            _tr = LoadFile("tr");
            SetLanguage(lang);
        }

        static Dictionary<string, string> LoadFile(string lang)
        {
            var d = new Dictionary<string, string>();
            var ta = Resources.Load<TextAsset>("Localization/" + lang);
            if (ta == null) return d;
            var o = MiniJson.D(MiniJson.Parse(ta.text));
            if (o != null) foreach (var kv in o) if (kv.Value is string) d[kv.Key] = (string)kv.Value;
            return d;
        }

        public static void SetLanguage(string lang)
        {
            if (Array.IndexOf(Languages, lang) < 0) lang = "tr";
            Lang = lang;
            _cur = lang == "tr" ? _tr : LoadFile(lang);
            if (Changed != null) Changed();
        }

        /// <summary>Anahtarin metni; yoksa Turkce, o da yoksa anahtarin kendisi.</summary>
        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string v;
            if (_cur.TryGetValue(key, out v)) return v;
            if (_tr.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string T(string key, params object[] args)
        {
            string f = T(key);
            try { return string.Format(f, args); }
            catch (FormatException) { return f; }
        }

        public static bool Has(string key) { return _tr.ContainsKey(key); }

        // ---- sayi bicimleri (TR: 1.250.000 ve 8,46)
        public static string Money(long v)
        {
            var ci = Culture;
            return v.ToString("#,0", ci);
        }
        public static string Sec(float s, int dec = 2)
        {
            return s.ToString(dec == 3 ? "0.000" : (dec == 1 ? "0.0" : "0.00"), Culture);
        }
        public static System.Globalization.CultureInfo Culture
        {
            get
            {
                switch (Lang)
                {
                    case "en": return System.Globalization.CultureInfo.InvariantCulture;
                    case "de": return Cached("de-DE");
                    case "es": return Cached("es-ES");
                    default: return Cached("tr-TR");
                }
            }
        }
        static readonly Dictionary<string, System.Globalization.CultureInfo> _ci = new Dictionary<string, System.Globalization.CultureInfo>();
        static System.Globalization.CultureInfo Cached(string n)
        {
            System.Globalization.CultureInfo c;
            if (_ci.TryGetValue(n, out c)) return c;
            try { c = System.Globalization.CultureInfo.GetCultureInfo(n); }
            catch { c = System.Globalization.CultureInfo.InvariantCulture; }
            _ci[n] = c;
            return c;
        }
        /// <summary>Motor tanimi ("3.0 Sıralı 6 Turbo"): teknik kelimeler secili dile cevrilir.</summary>
        public static string Engine(string label)
        {
            if (Lang == "tr" || string.IsNullOrEmpty(label)) return label;
            return label.Replace("Sıralı", T("eng.inline")).Replace("Çift Turbo", T("eng.twin")).Replace("Atmosferik", T("eng.na"))
                .Replace("Kompresör", T("eng.super")).Replace("Hibrit", T("eng.hybrid"));
        }
        public static string Upper(string s) { return s == null ? "" : s.ToUpper(Culture); }
    }

    /// <summary>Text bilesenini anahtara baglar; dil degisince otomatik yenilenir.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        public string Key;
        public bool Upper;
        public object[] Args;
        Text _t;

        void Awake() { _t = GetComponent<Text>(); }
        void OnEnable() { Loc.Changed += Refresh; Refresh(); }
        void OnDisable() { Loc.Changed -= Refresh; }

        public void Set(string key, params object[] args)
        {
            Key = key; Args = args != null && args.Length > 0 ? args : null;
            Refresh();
        }

        public void Refresh()
        {
            if (_t == null) _t = GetComponent<Text>();
            if (_t == null || string.IsNullOrEmpty(Key)) return;
            string s = Args != null ? Loc.T(Key, Args) : Loc.T(Key);
            _t.text = Upper ? Loc.Upper(s) : s;
        }
    }
}
