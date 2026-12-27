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
        public int Finish;      // boya yuzeyi: 0 parlak, 1 metalik, 2 mat, 3 inci
        public int RideLevel;   // 0 fabrika .. 3 en alcak (govde 1,5 cm adimla iner)
        public int Sticker;     // 0 yok, 1..5 yan cikartma
        public int Tint;        // cam filmi: 0 fabrika .. 3 en koyu
        public string SeatHex = "";    // koltuk
        public string NeonHex = "";    // arac alti neon
        public string LightHex = "";   // gunduz fari rengi
        public List<string> Unlocked = new List<string>();   // satin alinan gorunumler ("sekme:deger"): yeniden secmek ucretsiz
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
        public string PlayerName = DefaultName;
        public const string DefaultName = "Pilot";
        public bool NameSet;                 // oyuncu adini kendisi secti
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
        public bool TutorialDone;
        // Kutular, gorevler, basarilar, gecmis
        public int[] Crates = new int[3];            // bronz, gumus, altin
        public long DailyTaskDay = -1;
        public int[] DailyProgress = new int[5];
        public bool[] DailyClaimed = new bool[5];
        public List<string> AchClaimed = new List<string>();
        public List<RaceRecord> History = new List<RaceRecord>();
        public int PassClaimed;                      // alinan son kademe
        public int SeasonNo;                         // 0: henuz baslamadi
        public long SeasonStartDay;                  // Unix gun numarasi
        public long SeasonXpBase;                    // sezon basindaki toplam XP
        public long BonusLastUnixMs;                 // 4 saatlik bonus
        public List<string> InboxRead = new List<string>();
        public long TotalEarned;
        public int BetWins, PinkWins, Crates_Opened;
        public float BestTime800;
        public float[] Best400 = new float[4];       // pist basina en iyi 400 m (Tracks.All sirasi)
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

    /// <summary>Oyuncu adi kurallari: 3-16 karakter, harf/rakam/bosluk/_-. ve kaba soz yok.</summary>
    public static class NameRules
    {
        public const int Min = 3, Max = 16;
        static readonly string[] Bad = { "orospu", "siktir", "yarrak", "yarak", "amcik", "pezevenk", "gavat", "fuck", "nigger", "nigga", "hitler", "whore", "hurensohn", "puta" };

        /// <summary>Temizlenmis ad; uygun degilse null.</summary>
        public static string Clean(string raw)
        {
            if (raw == null) return null;
            var sb = new System.Text.StringBuilder();
            var flat = new System.Text.StringBuilder();
            foreach (char ch in raw.Trim())
            {
                bool letter = char.IsLetter(ch) && ch < 0x250;   // yazi tipinde olan Latin harfleri
                bool digit = ch >= '0' && ch <= '9';
                if (!letter && !digit && ch != ' ' && ch != '_' && ch != '-' && ch != '.') continue;
                if (ch == ' ' && sb.Length > 0 && sb[sb.Length - 1] == ' ') continue;
                sb.Append(ch);
                if (letter) flat.Append(Fold(ch));
            }
            string name = sb.ToString().Trim();
            if (name.Length < Min || name.Length > Max || flat.Length == 0) return null;
            string f = flat.ToString();
            foreach (var b in Bad) if (f.IndexOf(b, StringComparison.Ordinal) >= 0) return null;
            return name;
        }

        static char Fold(char c)
        {
            switch (c)
            {
                case 'ı': case 'İ': case 'I': return 'i';
                case 'ç': case 'Ç': return 'c';
                case 'ş': case 'Ş': return 's';
                case 'ğ': case 'Ğ': return 'g';
                case 'ö': case 'Ö': return 'o';
                case 'ü': case 'Ü': return 'u';
                default: return char.ToLowerInvariant(c);
            }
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
