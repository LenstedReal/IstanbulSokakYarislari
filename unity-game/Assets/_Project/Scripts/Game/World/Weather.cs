// LR / Istanbul Sokak Yarislari - Hava (gunesli, islak, yagmur, kar, sis, bulutlu, ruzgarli) ve gunun dort dilimi. Tutus, kayma ve goruntu buradan gelir.
using LR.Economy;
using UnityEngine;

namespace LR.Game
{
    public enum WeatherKind : byte { Clear = 0, Wet = 1, Rain = 2, Snow = 3, Fog = 4, Cloudy = 5, Wind = 6 }

    /// <summary>Gunun dort dilimi.</summary>
    public enum DayPart : byte { Night = 0, Morning = 1, Noon = 2, Evening = 3 }

    public static class Weather
    {
        /// <summary>Sahnede gecerli hava (WorldManager buna gore kurar).</summary>
        public static WeatherKind Now = WeatherKind.Rain;

        /// <summary>Sahnede gecerli saat dilimi. Garaj her zaman gecedir.</summary>
        public static DayPart Part = DayPart.Night;
        public const int Kinds = 7;

        /// <summary>Gunduz dilimi mi (gunes var, sokak lambalari sonuk)?</summary>
        public static bool Daylight { get { return Part == DayPart.Morning || Part == DayPart.Noon; } }

        /// <summary>Yarisin saati: kariyerde basamaga gore sirayla, digerlerinde bolgeye gore uc saatte bir doner. Ilk yaris gecedir.</summary>
        public static DayPart PartFor(RaceMode mode, TrackInfo t, int careerIndex, int careerStep)
        {
            if (mode == RaceMode.Career) return (DayPart)(Mathf.Max(0, careerIndex * 4 + careerStep) % 4);
            var p = SaveSystem.P;
            if (p == null || p.Races < 3) return DayPart.Night;
            return (DayPart)((SaveSystem.Now / SlotMs + Tracks.IndexOf(t.Id)) % 4L);
        }

        public static string PartKey(DayPart d)
        {
            switch (d)
            {
                case DayPart.Morning: return "time.morning";
                case DayPart.Noon: return "time.noon";
                case DayPart.Evening: return "time.evening";
                default: return "time.night";
            }
        }

        /// <summary>Yolun tutusunu sozle anlatir (yuzde gosterilmez).</summary>
        public static string GripKey(float g)
        {
            return g >= 0.97f ? "road.firm" : (g >= 0.88f ? "road.light" : (g >= 0.78f ? "road.slick" : "road.ice"));
        }

        /// <summary>Havanin kendi kayma karakteri: x = arkanin savrulma acisi (derece), y = salinim hizi, z = ruzgar itmesi (derece).</summary>
        public static Vector3 Slide(WeatherKind k)
        {
            switch (k)
            {
                case WeatherKind.Snow: return new Vector3(2.0f, 1.0f, 0f);      // agir, uzun savrulma
                case WeatherKind.Rain: return new Vector3(1.2f, 1.6f, 0f);      // kaygan, orta
                case WeatherKind.Wet: return new Vector3(0.7f, 2.0f, 0f);
                case WeatherKind.Fog: return new Vector3(0.6f, 1.9f, 0f);       // nemli asfalt
                case WeatherKind.Wind: return new Vector3(0.35f, 2.2f, 0.40f);   // hizlaninca yandan ruzgar iter
                case WeatherKind.Cloudy: return new Vector3(0.3f, 2.3f, 0f);
                default: return new Vector3(0.2f, 2.4f, 0f);                    // sicak kuru asfalt: kisa titreme
            }
        }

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
            if (x < 0.28) return Default(t);
            if (x < 0.46) return WeatherKind.Clear;
            if (x < 0.60) return WeatherKind.Cloudy;
            if (x < 0.72) return WeatherKind.Wind;
            if (x < 0.84) return WeatherKind.Rain;
            if (x < 0.93) return WeatherKind.Snow;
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
                case WeatherKind.Wet: return 0.90f;
                case WeatherKind.Fog: return 0.94f;
                case WeatherKind.Wind: return 0.96f;
                case WeatherKind.Cloudy: return 0.98f;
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
                case WeatherKind.Wind: return 0.10f;
                case WeatherKind.Cloudy: return 0.18f;
                case WeatherKind.Rain: return 0.60f;
                case WeatherKind.Snow: return 0.35f;
                default: return 0.45f;
            }
        }

        public static float FogDensity(TrackInfo t, WeatherKind k)
        {
            return k == WeatherKind.Fog ? (Part == DayPart.Night ? 0.011f : 0.008f) : (k == WeatherKind.Snow ? 0.0055f : t.FogDensity);
        }

        public static Color FogColor(TrackInfo t, WeatherKind k)
        {
            if (Part != DayPart.Night)
            {
                Color c = Part == DayPart.Morning ? new Color(0.72f, 0.66f, 0.61f) : (Part == DayPart.Noon ? new Color(0.60f, 0.70f, 0.79f) : new Color(0.50f, 0.34f, 0.31f));
                float grey = Overcast(k);
                return Color.Lerp(c, Part == DayPart.Evening ? new Color(0.29f, 0.28f, 0.34f) : new Color(0.52f, 0.56f, 0.61f), grey);
            }
            if (k == WeatherKind.Fog) return new Color(0.100f, 0.115f, 0.150f);
            return k == WeatherKind.Snow ? new Color(0.085f, 0.095f, 0.130f) : t.Fog;
        }

        /// <summary>Gokyuzunun kapaliligi: 0 acik .. 1 tam gri.</summary>
        public static float Overcast(WeatherKind k)
        {
            switch (k)
            {
                case WeatherKind.Fog: return 0.92f;
                case WeatherKind.Snow: return 0.80f;
                case WeatherKind.Rain: return 0.72f;
                case WeatherKind.Cloudy: return 0.58f;
                case WeatherKind.Wet: return 0.30f;
                case WeatherKind.Wind: return 0.12f;
                default: return 0f;
            }
        }

        public static string Key(WeatherKind k, DayPart d)
        {
            return k == WeatherKind.Clear && d != DayPart.Night ? "weather.sunny" : Key(k);
        }

        public static string Key(WeatherKind k)
        {
            switch (k)
            {
                case WeatherKind.Rain: return "weather.rain";
                case WeatherKind.Wet: return "weather.wet";
                case WeatherKind.Snow: return "weather.snow";
                case WeatherKind.Fog: return "weather.fog";
                case WeatherKind.Cloudy: return "weather.cloudy";
                case WeatherKind.Wind: return "weather.wind";
                default: return "weather.dry";
            }
        }
    }
}
