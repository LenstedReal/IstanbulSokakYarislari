// LR / Istanbul Sokak Yarislari - Kucuk JSON okuyucu (GLB ve isik dosyalari icin).
// Dict<string,object> / List<object> / double / string / bool / null dondurur.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LR.Game
{
    public static class MiniJson
    {
        public static object Parse(string s)
        {
            int i = 0;
            object v = Value(s, ref i);
            return v;
        }

        static void Ws(string s, ref int i)
        {
            while (i < s.Length)
            {
                char c = s[i];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r') i++;
                else break;
            }
        }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Str(s, ref i);
            if (c == 't') { i += 4; return true; }
            if (c == 'f') { i += 5; return false; }
            if (c == 'n') { i += 4; return null; }
            return Num(s, ref i);
        }

        static Dictionary<string, object> Obj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; // {
            while (true)
            {
                Ws(s, ref i);
                if (i >= s.Length) break;
                if (s[i] == '}') { i++; break; }
                if (s[i] == ',') { i++; continue; }
                string k = Str(s, ref i);
                Ws(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                d[k] = Value(s, ref i);
            }
            return d;
        }

        static List<object> Arr(string s, ref int i)
        {
            var l = new List<object>();
            i++; // [
            while (true)
            {
                Ws(s, ref i);
                if (i >= s.Length) break;
                if (s[i] == ']') { i++; break; }
                if (s[i] == ',') { i++; continue; }
                l.Add(Value(s, ref i));
            }
            return l;
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // "
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\' && i < s.Length)
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': sb.Append('\r'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'u':
                            if (i + 4 <= s.Length)
                            {
                                sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                                i += 4;
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        static double Num(string s, ref int i)
        {
            int st = i;
            while (i < s.Length)
            {
                char c = s[i];
                if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E') i++;
                else break;
            }
            double d;
            double.TryParse(s.Substring(st, i - st), NumberStyles.Float, CultureInfo.InvariantCulture, out d);
            return d;
        }

        // ---- yardimcilar ----
        public static Dictionary<string, object> D(object o) { return o as Dictionary<string, object>; }
        public static List<object> L(object o) { return o as List<object>; }

        public static List<object> L(Dictionary<string, object> d, string k)
        {
            object o; return d != null && d.TryGetValue(k, out o) ? o as List<object> : null;
        }
        public static Dictionary<string, object> D(Dictionary<string, object> d, string k)
        {
            object o; return d != null && d.TryGetValue(k, out o) ? o as Dictionary<string, object> : null;
        }
        public static string S(Dictionary<string, object> d, string k, string def = "")
        {
            object o; return d != null && d.TryGetValue(k, out o) && o is string ? (string)o : def;
        }
        public static double N(Dictionary<string, object> d, string k, double def = 0)
        {
            object o; return d != null && d.TryGetValue(k, out o) && o is double ? (double)o : def;
        }
        public static int I(Dictionary<string, object> d, string k, int def = -1)
        {
            object o; return d != null && d.TryGetValue(k, out o) && o is double ? (int)(double)o : def;
        }
        public static bool Has(Dictionary<string, object> d, string k) { return d != null && d.ContainsKey(k); }
        public static float F(List<object> l, int i, float def = 0f)
        {
            return l != null && i < l.Count && l[i] is double ? (float)(double)l[i] : def;
        }
    }
}
