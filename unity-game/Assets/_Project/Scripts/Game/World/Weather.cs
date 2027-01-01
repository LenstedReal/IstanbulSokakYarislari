// LR / Istanbul Sokak Yarislari - Hava durumu: acik, islak, yagmur, kar, sis. Tutus ve goruntu buradan gelir.
using LR.Economy;
using UnityEngine;

namespace LR.Game
{
    public enum WeatherKind : byte { Clear = 0, Wet = 1, Rain = 2, Snow = 3, Fog = 4 }

    public static class Weather
    {
        /// <summary>Sahnede gecerli hava (WorldManager buna gore kurar).</summary>
        public static WeatherKind Now = WeatherKind.Rain;

        const long SlotMs = 3L * 3600L * 1000L;   // sokaklarin havasi uc saatte bir degisir

        public static WeatherKind Default(TrackInfo t)
        {
            return t.Rain ? WeatherKind.Rain : (t.Wet > 0.4f ? WeatherKind.Wet : WeatherKind.Clear);
        }

        /// <summary>Bu gece bolgenin havasi. Yeni oyuncu ilk yarislarinda bolgenin kendi havasini gorur.</summary>
        public static WeatherKind Tonight(TrackInfo t)
        {
            var p = SaveSystem.P;
            if (p == null || p.Races < 3) return Default(t);
            int slot = (int)(SaveSystem.Now / SlotMs % 1000000L);
            double x = new System.Random(slot * 7 + Tracks.IndexOf(t.Id) * 131 + 17).NextDouble();
            if (x < 0.50) return Default(t);
            if (x < 0.65) return WeatherKind.Clear;
            if (x < 0.80) return WeatherKind.Rain;
            if (x < 0.92) return WeatherKind.Snow;
            return WeatherKind.Fog;
        }

        /// <summary>Kariyerde rakip dengesi icin bolgenin kendi havasi, diger modlarda bu gecenin havasi.</summary>
        public static WeatherKind For(RaceMode mode, TrackInfo t)
        {
            return mode == RaceMode.Career ? Default(t) : Tonight(t);
        }

        public static float Grip(TrackInfo t, WeatherKind k)
        {
            if (k == Default(t)) return t.Grip;
            switch (k)
            {
                case WeatherKind.Rain: return 0.84f;
                case WeatherKind.Snow: return 0.72f;
                case WeatherKind.Fog: return 0.95f;
                default: return 1f;
            }
        }

        /// <summary>Lastige gore tutus. Sokak lastigi degismez; ozel lastik yanlis havada biraz kaybettirir.</summary>
        public static float Grip(TrackInfo t, WeatherKind k, Tyre tyre)
        {
            float g = Grip(t, k);
            if (tyre == Tyre.Street) return g;
            bool wet = k == WeatherKind.Rain || k == WeatherKind.Wet || (k != WeatherKind.Snow && g < 0.9f);
            if (tyre == Tyre.Rain) return wet ? g + (1f - g) * 0.55f : (k == WeatherKind.Snow ? g + (1f - g) * 0.15f : g * 0.97f);
            return k == WeatherKind.Snow ? g + (1f - g) * 0.60f : (wet ? g + (1f - g) * 0.20f : g * 0.94f);
        }

        /// <summary>Bu hava icin en iyi lastik.</summary>
        public static Tyre Best(TrackInfo t, WeatherKind k)
        {
            if (k == WeatherKind.Snow) return Tyre.Winter;
            return Grip(t, k, Tyre.Rain) > Grip(t, k) ? Tyre.Rain : Tyre.Street;
        }

        public static WeatherKind ForRule(RaceRule rule, WeatherKind normal)
        {
            return rule == RaceRule.Rain ? WeatherKind.Rain : (rule == RaceRule.Snow ? WeatherKind.Snow : normal);
        }

        public static float Wet(TrackInfo t, WeatherKind k)
        {
            if (k == Default(t)) return t.Wet;
            switch (k)
            {
                case WeatherKind.Clear: return 0.12f;
                case WeatherKind.Rain: return 0.60f;
                case WeatherKind.Snow: return 0.35f;
                default: return 0.45f;
            }
        }

        public static float FogDensity(TrackInfo t, WeatherKind k)
        {
            return k == WeatherKind.Fog ? 0.012f : (k == WeatherKind.Snow ? 0.0065f : t.FogDensity);
        }

        public static Color FogColor(TrackInfo t, WeatherKind k)
        {
            if (k == WeatherKind.Fog) return new Color(0.100f, 0.115f, 0.150f);
            return k == WeatherKind.Snow ? new Color(0.085f, 0.095f, 0.130f) : t.Fog;
        }

        public static string Key(WeatherKind k)
        {
            switch (k)
            {
                case WeatherKind.Rain: return "weather.rain";
                case WeatherKind.Wet: return "weather.wet";
                case WeatherKind.Snow: return "weather.snow";
                case WeatherKind.Fog: return "weather.fog";
                default: return "weather.dry";
            }
        }
    }
}
