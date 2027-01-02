// LR / Istanbul Sokak Yarislari - Gercek parayla satilan urunlerin TEK baglanti noktasi.
// Su an yalniz gorunum: Pay bos oldugu surece hicbir odeme baslamaz, butun dugmeler "Yakinda" penceresini acar.
// Magaza hesabi acilinca (RevenueCat + Google Play) yalnizca Pay ve PriceOf doldurulur; ekranlar degismez.
using System;

namespace LR.Game
{
    public static class Store
    {
        // magaza panelinde acilacak urun kimlikleri
        public const string Plate = "plate_custom", Pass = "pass_premium", ClubMonth = "club_month", ClubYear = "club_year";
        public static readonly string[] Gold = { "gold_50", "gold_150", "gold_400", "gold_1000" };

        /// <summary>Odeme: (urun, sonuc). Satin alma onaylaninca true doner.</summary>
        public static Action<string, Action<bool>> Pay;
        /// <summary>Magazadaki yerel fiyat yazisi.</summary>
        public static Func<string, string> PriceOf;

        public static bool Ready { get { return Pay != null; } }

        /// <summary>Dugmedeki fiyat; magaza bagli degilse "Yakinda".</summary>
        public static string Price(string id)
        {
            string s = Ready && PriceOf != null ? PriceOf(id) : null;
            return string.IsNullOrEmpty(s) ? Loc.T("store.soon") : s;
        }

        public static void Buy(string id, string icon, string item, Action owned = null, string soonKey = "store.soon.body")
        {
            if (!Ready) { PremiumUI.Soon(icon, item, soonKey); return; }
            Pay(id, ok => { if (ok && owned != null) owned(); });
        }
    }
}
