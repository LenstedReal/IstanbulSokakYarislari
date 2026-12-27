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

    public static class Career
    {
        // Denge: rakip PR'i 460 -> 960 duzgun artar, beceri 0.25 -> 0.85 (kilitle kalkan oyuncuya gore, scripts/sim)
        public static readonly Rival[] Rivals =
        {
            new Rival("Çırak Emre",        "Kadıköy",    "kivilcim_88", 0.00f, 0.25f,  20000,  0, -1),
            new Rival("Simitçi Kaan",      "Moda",       "yildirim_hb", 0.05f, 0.31f,  30000,  5, -1),
            new Rival("Marco Rossi",  "Bostancı",   "doruk_20t", 0.10f, 0.37f,  42000,  5, -1),
            new Rival("Viktor Hayalet",    "Caddebostan","zumrut_r", 0.20f, 0.43f,  55000, 10, -1),
            new Rival("Üsküdar Gölgesi",   "Üsküdar",    "yanki_q", 0.35f, 0.49f,  70000, 15,  4),
            new Rival("Beykoz Kurdu",      "Beykoz",     "bozkurt_x", 0.45f, 0.55f,  90000, 15, -1),
            new Rival("Demir Murat",         "Kartal",     "koray_v8", 0.20f, 0.58f, 120000, 20, -1),
            new Rival("Tufan Selim",       "Bakırköy",   "tufan_k8", 0.35f, 0.62f, 150000, 20, -1),
            new Rival("Luca Moretti",   "Ortaköy",    "ayaz_gt", 0.40f, 0.67f, 180000, 25, -1),
            new Rival("Julian Ashford",      "Bebek",      "pars_400", 0.60f, 0.70f, 220000, 30,  0),
            new Rival("Carla Reyes",      "Kuruçeşme",  "ruzgar_s", 0.60f, 0.73f, 260000, 30, -1),
            new Rival("Galata Efsanesi",   "Karaköy",    "safak_v10", 0.75f, 0.76f, 320000, 40, -1),
            new Rival("Konstantin Volkov",    "Levent",     "simsek_r", 0.21f, 0.79f, 400000, 50,  2),
            new Rival("Kaptan Nikos",   "Sarıyer",    "kuzgun_s9", 0.55f, 0.82f, 500000, 60, -1),
            new Rival("Boğaz Hükümdarı",   "Beşiktaş",   "poyraz_zr", 0.40f, 0.85f, 750000,100,  1),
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

        public static long DailyReward(int streakDay)
        {
            int d = streakDay < 1 ? 1 : (streakDay > 7 ? 7 : streakDay);
            return 5000L * d + (d == 7 ? 25000L : 0L);
        }
        public static int DailyGold(int streakDay) { return streakDay >= 7 ? 10 : (streakDay % 3 == 0 ? 3 : 0); }
    }
}
