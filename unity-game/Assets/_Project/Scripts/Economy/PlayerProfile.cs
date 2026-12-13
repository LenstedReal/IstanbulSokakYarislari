using System;
using System.Collections.Generic;

namespace LR.Economy
{
    [Serializable]
    public sealed class OwnedCar
    {
        public string Id;
        public int[] Levels = { 1, 1, 1, 1, 1, 1, 1, 1 };
        public int[] Pro = new int[8];
        public string PaintHex = "";
        public string RimHex = "";
        public string CaliperHex = "";
        public string AeroHex = "";
        public int RideLevel;   // 0 fabrika .. 3 en alcak (govde 1,5 cm adimla iner)
        public int Sticker;     // 0 yok, 1..5 yan cikartma
    }

    [Serializable]
    public sealed class RaceRecord
    {
        public string Track;
        public string Mode;
        public string CarId;
        public string Rival;
        public float Time;
        public float RivalTime;
        public bool Won;
        public long Earned;
        public long UnixMs;
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public int SchemaVersion = 1;
        public string PlayerName = "lenstedreal";
        public long Cash = 150000;
        public long Gold = 50;
        public int Level = 1;
        public long Xp;
        public string SelectedCarId = "kivilcim_88";
        public List<OwnedCar> Cars = new List<OwnedCar>();
        public int[] ProCards = new int[8];
        public long UpdatedUnixMs;
        // Kariyer ve istatistik (cevrimdisi)
        public int CareerIndex;              // siradaki rakip (0..Career.Count)
        public bool EventCarUnlocked;
        public long LastDailyDay = -1;       // Unix gun numarasi
        public int DailyStreak;
        public int Races, Wins, PerfectLaunches, PerfectShifts;
        public float BestTimeSec;
        // Ayarlar
        public bool SoundOn = true;
        public float SfxVolume = 1f;
        public bool Vibrate = true;
        public int Quality = 1;              // 0 dusuk, 1 orta, 2 yuksek
        public bool TutorialDone;
        // Kutular, gorevler, basarilar, gecmis
        public int[] Crates = new int[3];            // bronz, gumus, altin
        public long DailyTaskDay = -1;
        public int[] DailyProgress = new int[5];
        public bool[] DailyClaimed = new bool[5];
        public List<string> AchClaimed = new List<string>();
        public List<RaceRecord> History = new List<RaceRecord>();
        public int PassClaimed;                      // alinan son kademe
        public long BonusLastUnixMs;                 // 4 saatlik bonus
        public List<string> InboxRead = new List<string>();
        public long TotalEarned;
        public int BetWins, PinkWins, Crates_Opened;
        public float BestTime800;
        public long DailyTrialDay = -1;

        public static PlayerProfile NewPlayer()
        {
            var p = new PlayerProfile();
            p.Cars.Add(new OwnedCar { Id = "kivilcim_88" });
            return p;
        }

        public OwnedCar Find(string id)
        {
            for (int i = 0; i < Cars.Count; i++) if (Cars[i].Id == id) return Cars[i];
            return null;
        }
    }

    public enum TxResult { Ok, NotEnoughCash, NotEnoughGold, MaxLevel, NotOwned, AlreadyOwned, NeedProCard, UnknownCar, NotForSale, LastCar }

    /// <summary>Profil uzerinde tum para islemleri. Saf C#; istemci ve sunucu ayni kurallari uygular.</summary>
    public static class Ledger
    {
        public static TxResult BuyCar(PlayerProfile p, string id)
        {
            var c = VehicleCatalog.Get(id);
            if (c == null) return TxResult.UnknownCar;
            if (p.Find(id) != null) return TxResult.AlreadyOwned;
            if (c.PriceCurrency == Currency.Event) return TxResult.NotForSale;
            if (c.PriceCurrency == Currency.Cash) { if (p.Cash < c.Price) return TxResult.NotEnoughCash; p.Cash -= c.Price; }
            else { if (p.Gold < c.Price) return TxResult.NotEnoughGold; p.Gold -= c.Price; }
            p.Cars.Add(new OwnedCar { Id = id });
            return TxResult.Ok;
        }

        public static TxResult UpgradePart(PlayerProfile p, string carId, Part part)
        {
            var o = p.Find(carId); if (o == null) return TxResult.NotOwned;
            var c = VehicleCatalog.Get(carId);
            int lv = o.Levels[(int)part];
            if (lv >= UpgradeMath.MaxLevel) return TxResult.MaxLevel;
            long cost = UpgradeMath.LevelCost(c.Class, lv);
            if (p.Cash < cost) return TxResult.NotEnoughCash;
            p.Cash -= cost; o.Levels[(int)part] = lv + 1;
            return TxResult.Ok;
        }

        /// <summary>Pro ayar: parca Lv.10 olmali; nakit (son seviye maliyetinin 1,5 kati) + 1 Pro Kart.</summary>
        public static TxResult UpgradePro(PlayerProfile p, string carId, Part part)
        {
            var o = p.Find(carId); if (o == null) return TxResult.NotOwned;
            var c = VehicleCatalog.Get(carId);
            int i = (int)part;
            if (o.Levels[i] < UpgradeMath.MaxLevel || o.Pro[i] >= UpgradeMath.ProTiers) return TxResult.MaxLevel;
            if (p.ProCards[i] < 1) return TxResult.NeedProCard;
            long cost = (long)(UpgradeMath.LevelCost(c.Class, UpgradeMath.MaxLevel - 1) * 1.5);
            if (p.Cash < cost) return TxResult.NotEnoughCash;
            p.Cash -= cost; p.ProCards[i]--; o.Pro[i]++;
            return TxResult.Ok;
        }

        /// <summary>Etkinlik araci (Alaz X1) kariyer sonunda verilir.</summary>
        public static TxResult GrantCar(PlayerProfile p, string id, int[] levels = null)
        {
            if (VehicleCatalog.Get(id) == null) return TxResult.UnknownCar;
            if (p.Find(id) != null) return TxResult.AlreadyOwned;
            var o = new OwnedCar { Id = id };
            if (levels != null) for (int i = 0; i < o.Levels.Length && i < levels.Length; i++) o.Levels[i] = levels[i];
            p.Cars.Add(o);
            return TxResult.Ok;
        }

        /// <summary>Ruhsatina yarista kaybedilen araci profilden siler (son arac silinemez).</summary>
        public static TxResult LoseCar(PlayerProfile p, string id)
        {
            var o = p.Find(id); if (o == null) return TxResult.NotOwned;
            if (p.Cars.Count <= 1) return TxResult.LastCar;
            p.Cars.Remove(o);
            if (p.SelectedCarId == id) p.SelectedCarId = p.Cars[0].Id;
            return TxResult.Ok;
        }

        public static int CarPR(PlayerProfile p, string carId)
        {
            var o = p.Find(carId); var c = VehicleCatalog.Get(carId);
            return o == null || c == null ? 0 : UpgradeMath.PR(c, o.Levels, o.Pro);
        }
    }
}
