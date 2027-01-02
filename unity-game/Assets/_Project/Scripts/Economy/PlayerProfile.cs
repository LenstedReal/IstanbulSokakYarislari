using System;
using System.Collections.Generic;

namespace LR.Economy
{
    [Serializable]
    public sealed class OwnedCar
    {
        public string Id;
        public int[] Levels = { 1, 1, 1, 1, 1, 1, 1, 1 };
        public int[] Pro = new int[8];        // acilan Pro ayar sayisi: 1 = A, 2 = A+B, 3 = A+B+C
        public int[] ProOpen = new int[8];    // hangi ayarlar acik: bit 0 = A, 1 = B, 2 = C (oyuncu istedigi siradan acar)
        public int Wear;                      // yipranma 0..100: her yarista artar, garajda onarilir
        public int[] ProSel = new int[8];     // takili ayar: 0 yok, 1 A kalkis, 2 B denge, 3 C son hiz
        public int[] Subs = new int[24];      // her parcanin 3 alt parcasi: 0 standart .. 3 asama; Levels = 1 + toplam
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
        public string PlateText = "";  // oyuncunun yazdirdigi plaka; bos = LENSTEDREAL
        public string StripeHex = "";  // kaput-tavan seridi
        public string SmokeHex = "";   // lastik dumani rengi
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
        public string LastCarId = "";        // bir onceki secili arac (garajda liftte durur); eski kayitlarda bos
        public List<OwnedCar> Cars = new List<OwnedCar>();
        public int[] ProCards = new int[8];
        public long UpdatedUnixMs;
        // Kariyer ve istatistik (cevrimdisi)
        public int CareerIndex;              // siradaki rakip (0..Career.Count)
        public int CareerStep;               // bolum icindeki yaris (0..3, 3 = patron)
        public bool EventCarUnlocked;
        public long SeriesWeek = -1;         // odunc arac serisi
        public int SeriesStep;
        public long CupNo = -1;              // turnuva
        public int CupWins, CupClaimed;
        public List<OwnedCar> LostCars = new List<OwnedCar>();   // ruhsatla kaybedilen araclar, en yenisi basta (garajda liftte bekler)
        public long BuyBackDay = -1;         // son geri alma gunu; haftada bir hak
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

        /// <summary>Araci kullanima alir; onceki arac "son arac" olarak hatirlanir.</summary>
        public void Select(string id)
        {
            if (string.IsNullOrEmpty(id) || id == SelectedCarId) return;
            LastCarId = SelectedCarId;
            SelectedCarId = id;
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

        /// <summary>Yazi uygunsuz bir soz iceriyor mu?</summary>
        public static bool Dirty(string s)
        {
            var flat = new System.Text.StringBuilder();
            foreach (char ch in s) if (char.IsLetter(ch)) flat.Append(Fold(ch));
            string f = flat.ToString();
            foreach (var b in Bad) if (f.IndexOf(b, StringComparison.Ordinal) >= 0) return true;
            return false;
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

    /// <summary>Oyuncunun kendi yazdigi plaka: buyuk harf, rakam, bosluk, tire ve nokta.</summary>
    public static class PlateRules
    {
        public const int Min = 2, Max = 11;
        /// <summary>Brand/plaka_harf goruntusundeki harfler, ayni sirayla.</summary>
        public const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789\u00C7\u011E\u0130\u00D6\u015E\u00DC\u00C4\u00D1-.";

        /// <summary>Plakaya basilacak yazi; uygun degilse null.</summary>
        public static string Clean(string raw, bool turkish)
        {
            if (raw == null) return null;
            var sb = new System.Text.StringBuilder();
            foreach (char ch in raw)
            {
                char c = ch == 'i' ? (turkish ? '\u0130' : 'I') : (ch == '\u0131' ? 'I' : char.ToUpperInvariant(ch));
                if (c == ' ') { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(c); }
                else if (Glyphs.IndexOf(c) >= 0) sb.Append(c);
            }
            string s = sb.ToString().Trim();
            if (s.Length > Max) s = s.Substring(0, Max).Trim();
            return s.Length < Min || NameRules.Dirty(s) ? null : s;
        }
    }

    public enum TxResult { Ok, NotEnoughCash, NotEnoughGold, MaxLevel, NotOwned, AlreadyOwned, NeedProCard, UnknownCar, NotForSale, LastCar, Wait }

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
            int low = UpgradeMath.LowestSub(o.Subs, (int)part);
            if (low >= 0) o.Subs[(int)part * UpgradeMath.SubCount + low]++;
            return TxResult.Ok;
        }

        /// <summary>Secilen alt parcayi bir asama yukseltir (piston, enjeksiyon ...). Parcanin seviyesi de 1 artar.</summary>
        public static TxResult UpgradeSub(PlayerProfile p, string carId, Part part, int sub)
        {
            var o = p.Find(carId); if (o == null) return TxResult.NotOwned;
            int k = (int)part * UpgradeMath.SubCount + sub;
            if (sub < 0 || sub >= UpgradeMath.SubCount || o.Subs[k] >= UpgradeMath.SubStages) return TxResult.MaxLevel;
            int lv = o.Levels[(int)part];
            if (lv >= UpgradeMath.MaxLevel) return TxResult.MaxLevel;
            long cost = UpgradeMath.LevelCost(VehicleCatalog.Get(carId).Class, lv);
            if (p.Cash < cost) return TxResult.NotEnoughCash;
            p.Cash -= cost; o.Levels[(int)part] = lv + 1; o.Subs[k]++;
            return TxResult.Ok;
        }

        public static bool HasPro(OwnedCar o, int part, int variant) { FitPro(o, part); return (o.ProOpen[part] & (1 << (variant - 1))) != 0; }

        /// <summary>Eski kayitta yalniz sayi vardi (sirayla acilirdi): acik ayarlar sayidan kurulur.</summary>
        static void FitPro(OwnedCar o, int part)
        {
            if (o.ProOpen == null || o.ProOpen.Length != 8) o.ProOpen = new int[8];
            int n = 0, m = o.ProOpen[part] & 7;
            for (int v = 0; v < UpgradeMath.ProTiers; v++) if ((m & (1 << v)) != 0) n++;
            if (n != o.Pro[part]) m = (1 << o.Pro[part]) - 1;
            o.ProOpen[part] = m;
        }

        // ---------- bakim
        public const int WearPerRace = 4, WearFree = 30;      // ilk bolumde guc kaybi yok

        /// <summary>Yipranmanin guce etkisi: 1 saglam, en kotu 0,94.</summary>
        public static float WearPower(OwnedCar o)
        {
            if (o == null || o.Wear <= WearFree) return 1f;
            return 1f - 0.06f * (Math.Min(100, o.Wear) - WearFree) / (100f - WearFree);
        }

        public static void AddWear(OwnedCar o, int v) { if (o != null) o.Wear = Math.Max(0, Math.Min(100, o.Wear + v)); }

        public static long RepairCost(OwnedCar o)
        {
            var c = o != null ? VehicleCatalog.Get(o.Id) : null;
            if (c == null) return 0;
            return o.Wear * (c.Class == CarClass.S ? 420L : (c.Class == CarClass.A ? 190L : 70L));
        }

        public static TxResult Repair(PlayerProfile p, string carId)
        {
            var o = p.Find(carId); if (o == null) return TxResult.NotOwned;
            if (o.Wear <= 0) return TxResult.MaxLevel;
            long cost = RepairCost(o);
            if (p.Cash < cost) return TxResult.NotEnoughCash;
            p.Cash -= cost; o.Wear = 0;
            return TxResult.Ok;
        }

        /// <summary>Acik Pro ayarlardan birini takar (ucretsiz, istenildigi kadar degisir).</summary>
        public static TxResult SelectPro(PlayerProfile p, string carId, Part part, int variant)
        {
            var o = p.Find(carId); if (o == null) return TxResult.NotOwned;
            if (variant < 0 || (variant > 0 && !HasPro(o, (int)part, variant))) return TxResult.MaxLevel;
            o.ProSel[(int)part] = variant;
            return TxResult.Ok;
        }

        /// <summary>Pro ayar: parca Lv.10 olmali; nakit (son seviye maliyetinin 1,5 kati) + 1 Pro Kart.</summary>
        public static TxResult UpgradePro(PlayerProfile p, string carId, Part part, int variant = 0)
        {
            var o = p.Find(carId); if (o == null) return TxResult.NotOwned;
            var c = VehicleCatalog.Get(carId);
            int i = (int)part;
            if (o.Levels[i] < UpgradeMath.MaxLevel || o.Pro[i] >= UpgradeMath.ProTiers) return TxResult.MaxLevel;
            FitPro(o, i);
            if (variant <= 0) { variant = 1; while (variant < UpgradeMath.ProTiers && HasPro(o, i, variant)) variant++; }
            if (variant > UpgradeMath.ProTiers || HasPro(o, i, variant)) return TxResult.MaxLevel;
            if (p.ProCards[i] < 1) return TxResult.NeedProCard;
            long cost = (long)(UpgradeMath.LevelCost(c.Class, UpgradeMath.MaxLevel - 1) * 1.5);
            if (p.Cash < cost) return TxResult.NotEnoughCash;
            p.Cash -= cost; p.ProCards[i]--; o.Pro[i]++;
            o.ProOpen[i] |= 1 << (variant - 1);
            o.ProSel[i] = variant;           // ayni anda tek ayar takilir: yeni acilan ayar hemen takilir
            return TxResult.Ok;
        }

        /// <summary>Etkinlik araci (Alaz X1) kariyer sonunda verilir.</summary>
        public static TxResult GrantCar(PlayerProfile p, string id, int[] levels = null)
        {
            if (VehicleCatalog.Get(id) == null) return TxResult.UnknownCar;
            if (p.Find(id) != null) return TxResult.AlreadyOwned;
            var o = new OwnedCar { Id = id };
            if (levels != null) for (int i = 0; i < o.Levels.Length && i < levels.Length; i++) o.Levels[i] = levels[i];
            UpgradeMath.FitSubs(o.Levels, o.Subs);
            p.Cars.Add(o);
            return TxResult.Ok;
        }

        /// <summary>Ruhsatina yarista kaybedilen araci profilden siler (son arac silinemez).</summary>
        public static TxResult LoseCar(PlayerProfile p, string id)
        {
            var o = p.Find(id); if (o == null) return TxResult.NotOwned;
            if (p.Cars.Count <= 1) return TxResult.LastCar;
            p.Cars.Remove(o);
            // en son kaybedilen basta durur; ayni aracin eski kaydi silinir
            for (int i = p.LostCars.Count - 1; i >= 0; i--) if (p.LostCars[i] == null || p.LostCars[i].Id == id) p.LostCars.RemoveAt(i);
            p.LostCars.Insert(0, o);
            if (p.SelectedCarId == id) p.SelectedCarId = p.Cars[0].Id;
            if (p.LastCarId == id || p.LastCarId == p.SelectedCarId) p.LastCarId = "";
            return TxResult.Ok;
        }

        /// <summary>Geri alinabilecek arac: bahiste en son kaybedilen ve su an garajda olmayan. Yoksa null.</summary>
        public static OwnedCar LostCar(PlayerProfile p)
        {
            if (p.LostCars == null) return null;
            for (int i = 0; i < p.LostCars.Count; i++)
            {
                var o = p.LostCars[i];
                if (o != null && VehicleCatalog.Get(o.Id) != null && p.Find(o.Id) == null) return o;
            }
            return null;
        }

        public const int BuyBackEvery = 7;   // gun

        /// <summary>Yeni geri alma hakkina kalan gun; 0 ise hak acik.</summary>
        public static int BuyBackWait(PlayerProfile p, long today)
        {
            if (p.BuyBackDay < 0) return 0;
            long left = p.BuyBackDay + BuyBackEvery - today;
            return left <= 0 ? 0 : (int)Math.Min(left, BuyBackEvery);
        }

        /// <summary>Geri alma bedeli: arac fiyatinin yarisi. Yukseltmeler aracla birlikte geri gelir.</summary>
        public static long BuyBackPrice(PlayerProfile p)
        {
            var o = LostCar(p);
            if (o == null) return 0;
            return Rewards.PinkDuplicateCash(VehicleCatalog.Get(o.Id));
        }

        public static TxResult BuyBack(PlayerProfile p, long today)
        {
            var o = LostCar(p);
            if (o == null) return TxResult.NotForSale;
            if (BuyBackWait(p, today) > 0) return TxResult.Wait;
            long price = BuyBackPrice(p);
            if (p.Cash < price) return TxResult.NotEnoughCash;
            p.Cash -= price;
            p.Cars.Add(o);
            p.LostCars.Remove(o);
            p.BuyBackDay = today;
            return TxResult.Ok;
        }

        public static int CarPR(PlayerProfile p, string carId)
        {
            var o = p.Find(carId); var c = VehicleCatalog.Get(carId);
            return o == null || c == null ? 0 : UpgradeMath.PR(c, o.Levels, o.Pro);
        }
    }
}
