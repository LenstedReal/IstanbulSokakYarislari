// LR / Istanbul Sokak Yarislari - Cevrimdisi kariyer: "Istanbul Sokak Ligi", 15 rakip.
using System;

namespace LR.Economy
{
    public sealed class Rival
    {
        public readonly string Name, District, CarId;
        public readonly float Progress;   // rakip aracin yukseltme ilerlemesi (0..1)
        public readonly float Skill;      // 0..1 surus becerisi
        public readonly long CashReward;
        public readonly int GoldReward;
        public readonly int ProCardReward; // -1 yok, 0..7 parca
        public Rival(string name, string district, string car, float prog, float skill, long cash, int gold, int pro)
        { Name = name; District = district; CarId = car; Progress = prog; Skill = skill; CashReward = cash; GoldReward = gold; ProCardReward = pro; }
    }

    /// <summary>Yarisa ozel kural: iki arac icin de gecerli.</summary>
    public enum RaceRule : byte { None, NoNitro, Rain, Snow, Long }

    /// <summary>Tek kariyer yarisi: bolumun ilk uc yarisi semt ekibiyle, dorduncusu patronla.</summary>
    public struct CareerRace
    {
        public string Name, District, CarId;
        public float Progress, Skill;
        public long Cash;
        public int PR;
        public RaceRule Rule;
        public bool Boss;
    }

    public static class Career
    {
        public const int Steps = 4;            // bolum basina yaris: 3 ekip + 1 patron
        public static int TotalRaces { get { return Count * Steps; } }

        static readonly string[] Crew =
        {
            "Kara Şimşek", "Sofia Marin", "Gece Kartalı", "Diego Santos", "Fener Dumanı", "Elena Petrova", "Balat Hayaleti", "Alex Novak",
            "Ataşehir Kurdu", "Kenji Arata", "Etiler Gölgesi", "Nina Kowalski", "Pendik Kaplanı", "Jake Miller", "Moda Kuzgunu", "Leila Haddad"
        };

        static bool Fits(CarInfo c, CarClass cls, int pr, string not)
        {
            return c.Class == cls && c.PriceCurrency != Currency.Event && c.Id != not && c.StockPR <= pr && pr <= c.MaxPR;
        }

        /// <summary>Bolum (0..14) ve adim (0..3) icin yaris. Hep ayni sonucu verir: tekrar denenen rakip degismez.</summary>
        public static CareerRace Race(int boss, int step)
        {
            if (boss < 0) boss = 0; if (boss >= Count) boss = Count - 1;
            var b = Rivals[boss];
            int bpr = RivalPR(b);
            if (step >= Steps - 1)
                return new CareerRace { Name = b.Name, District = b.District, CarId = b.CarId, Progress = b.Progress, Skill = b.Skill, Cash = b.CashReward, PR = bpr, Boss = true, Rule = boss >= 10 ? RaceRule.Long : RaceRule.None };
            if (step < 0) step = 0;
            int left = Steps - 1 - step;                       // patrona kalan yaris
            var cls = VehicleCatalog.Get(b.CarId).Class;
            int target = bpr - left * 9;
            // hedef PR'i kendi araliginda barindiran araclar; ayni bolumde sirayla degisir. Yoksa patronun aracinin zayifi.
            int fit = 0;
            foreach (var c in VehicleCatalog.All) if (Fits(c, cls, target, b.CarId)) fit++;
            CarInfo pick = VehicleCatalog.Get(b.CarId);
            if (fit > 0)
            {
                int want = (boss * 2 + step) % fit;
                foreach (var c in VehicleCatalog.All)
                {
                    if (!Fits(c, cls, target, b.CarId)) continue;
                    if (want == 0) { pick = c; break; }
                    want--;
                }
            }
            float prog = (target - pick.StockPR) / (float)Math.Max(1, pick.MaxPR - pick.StockPR);
            prog = prog < 0f ? 0f : (prog > 1f ? 1f : prog);
            RaceRule rule = RaceRule.None;
            if (boss > 0 && step == 1) rule = (boss & 1) == 0 ? RaceRule.NoNitro : RaceRule.Long;
            if (boss > 1 && step == 2) rule = boss % 3 == 0 ? RaceRule.Snow : (boss % 3 == 1 ? RaceRule.Rain : RaceRule.NoNitro);
            float sk = b.Skill - 0.04f * left;
            return new CareerRace
            {
                Name = Crew[(boss * 3 + step) % Crew.Length], District = b.District, CarId = pick.Id, Progress = prog, Skill = sk < 0.15f ? 0.15f : sk,
                Cash = (long)Math.Round(b.CashReward * (0.18 + 0.06 * step) / 500.0) * 500, PR = (int)Math.Round(pick.StockPR + (pick.MaxPR - pick.StockPR) * prog), Rule = rule
            };
        }

        // Denge: rakip PR'i 460 -> 960 duzgun artar, beceri 0.25 -> 0.54 (kilitle kalkan oyuncuya gore, scripts/sim)
        public static readonly Rival[] Rivals =
        {
            new Rival("Çırak Emre",        "Kadıköy",    "kivilcim_88", 0.00f, 0.25f,  20000,  0, -1),
            new Rival("Simitçi Kaan",      "Moda",       "yildirim_hb", 0.05f, 0.29f,  30000,  5, -1),
            new Rival("Marco Rossi",  "Bostancı",   "doruk_20t", 0.10f, 0.32f,  42000,  5, -1),
            new Rival("Viktor Hayalet",    "Caddebostan","zumrut_r", 0.20f, 0.35f,  55000, 10, -1),
            new Rival("Üsküdar Gölgesi",   "Üsküdar",    "yanki_q", 0.35f, 0.37f,  70000, 15,  4),
            new Rival("Beykoz Kurdu",      "Beykoz",     "bozkurt_x", 0.45f, 0.39f,  90000, 15, -1),
            new Rival("Demir Murat",         "Kartal",     "koray_v8", 0.20f, 0.41f, 120000, 20, -1),
            new Rival("Tufan Selim",       "Bakırköy",   "tufan_k8", 0.35f, 0.43f, 150000, 20, -1),
            new Rival("Luca Moretti",   "Ortaköy",    "ayaz_gt", 0.40f, 0.45f, 180000, 25, -1),
            new Rival("Julian Ashford",      "Bebek",      "pars_400", 0.60f, 0.46f, 220000, 30,  0),
            new Rival("Carla Reyes",      "Kuruçeşme",  "ruzgar_s", 0.60f, 0.44f, 260000, 30, -1),
            new Rival("Galata Efsanesi",   "Karaköy",    "safak_v10", 0.75f, 0.42f, 320000, 40, -1),
            new Rival("Konstantin Volkov",    "Levent",     "simsek_r", 0.21f, 0.45f, 400000, 50,  2),
            new Rival("Kaptan Nikos",   "Sarıyer",    "kuzgun_s9", 0.55f, 0.48f, 500000, 60, -1),
            new Rival("Boğaz Hükümdarı",   "Beşiktaş",   "poyraz_zr", 0.40f, 0.54f, 750000,100,  1),
        };

        public static int Count { get { return Rivals.Length; } }

        /// <summary>Rakibin PR'i (kendi yukseltme ilerlemesiyle).</summary>
        public static int RivalPR(Rival r)
        {
            var c = VehicleCatalog.Get(r.CarId);
            return (int)Math.Round(c.StockPR + (c.MaxPR - c.StockPR) * r.Progress);
        }

        /// <summary>Kariyer tamamlaninca etkinlik araci (Alaz X1) acilir.</summary>
        public const string EventCarId = "alaz_x1";

        // ---- odunc arac serisi: haftada bir arac, 12 yaris
        public const int SeriesRaces = 12;
        public static string SeriesCar(long week)
        {
            var l = new System.Collections.Generic.List<CarInfo>();
            foreach (var c in VehicleCatalog.All) if (c.PriceCurrency != Currency.Event && c.Class != CarClass.B) l.Add(c);
            return l[(int)(((week * 7) % l.Count + l.Count) % l.Count)].Id;
        }
        public static long SeriesReward(int step) { return 9000L + 2500L * step; }

        // ---- turnuva: uc gun surer, her gun baska kural; 3/6/9 galibiyette odul
        public const int CupDays = 3;
        public static readonly int[] CupGoals = { 3, 6, 9 };
        public static readonly long[] CupCash = { 40000, 90000, 180000 };
        public static readonly int[] CupGold = { 5, 10, 25 };
        static readonly RaceRule[] CupRules = { RaceRule.NoNitro, RaceRule.Rain, RaceRule.Long, RaceRule.Snow };
        public static long CupId(long day) { return day / CupDays; }
        public static RaceRule CupRule(long day) { return CupRules[(int)(((day / CupDays) * 3 + day % CupDays) % CupRules.Length)]; }

        public static long DailyReward(int streakDay)
        {
            int d = streakDay < 1 ? 1 : (streakDay > 7 ? 7 : streakDay);
            return 5000L * d + (d == 7 ? 25000L : 0L);
        }
        public static int DailyGold(int streakDay) { return streakDay >= 7 ? 10 : (streakDay % 3 == 0 ? 3 : 0); }
    }
}
