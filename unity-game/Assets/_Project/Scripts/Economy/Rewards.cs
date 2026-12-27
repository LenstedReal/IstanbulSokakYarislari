using System;

namespace LR.Economy
{
    public enum BetMode : byte { None, OneVsOne, FourWinnerShare }

    public static class Rewards
    {
        public const long MinBet = 5000, MaxBet = 600000;

        /// <summary>Kariyer/hizli yaris taban odulu (sinif araligi ortasi, rakip PR farkiyla olceklenir).</summary>
        public static long BaseReward(CarClass c, int playerPr, int opponentPr)
        {
            long lo, hi;
            switch (c) { case CarClass.S: lo = 60000; hi = 120000; break; case CarClass.A: lo = 25000; hi = 55000; break; default: lo = 8000; hi = 22000; break; }
            double t = 0.5 + Math.Max(-0.5, Math.Min(0.5, (opponentPr - playerPr) / 80.0));
            return (long)Math.Round((lo + (hi - lo) * t) / 1000.0) * 1000;
        }

        public static long PerfectLaunchBonus(long baseReward) { return (long)Math.Round(baseReward * 0.10); }
        public static long PerfectShiftBonus(long baseReward, int perfectShifts) { return (long)Math.Round(baseReward * 0.05 * perfectShifts); }

        /// <summary>Bahis kazanci (stake geri donusu dahil): 1v1 kazanan potu (2x) alir.</summary>
        public static long BetPayout(BetMode mode, long stake, int finishPosition)
        {
            switch (mode)
            {
                case BetMode.OneVsOne: return finishPosition == 1 ? stake * 2 : 0;
                case BetMode.FourWinnerShare:
                    if (finishPosition == 1) return (long)Math.Round(stake * 4 * 0.75);
                    if (finishPosition == 2) return (long)Math.Round(stake * 4 * 0.25);
                    return 0;
                default: return 0;
            }
        }

        /// <summary>Ruhsatla kazanilan arac oyuncuda zaten varsa verilen nakit (yaklasik yari deger).</summary>
        public static long PinkDuplicateCash(CarInfo c)
        {
            if (c.PriceCurrency == Currency.Cash) return c.Price / 2;
            return c.Class == CarClass.S ? 1600000 : 700000;   // Altinla satilan araclarin nakit karsiligi
        }

        /// <summary>Ruhsatina yaris uygunlugu: ayni sinif, ±25 PR, son arac bahse konamaz.</summary>
        public static bool PinkSlipAllowed(CarInfo a, int prA, CarInfo b, int prB, int ownedCountA, int ownedCountB)
        {
            return a.Class == b.Class && Math.Abs(prA - prB) <= 25 && ownedCountA > 1 && ownedCountB > 1;
        }
    }
}
