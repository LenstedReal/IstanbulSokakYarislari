// LR / Istanbul Sokak Yarislari - Asama 2
// Sureler tek PR->sure egrisinden: t = 17.106 - 0.0080525*PR (denge calismasi, scripts/sim).
    // 21 aracin kanonik verisi (Master Prompt v2.2, bolum 5). Unity'den bagimsiz; sunucu da ayni tabloyu kullanir.
namespace LR.Economy
{
    public enum CarClass : byte { B = 0, A = 1, S = 2 }
    public enum Currency : byte { Cash = 0, Gold = 1, Event = 2 }

    public sealed class CarInfo
    {
        public readonly string Id, Name, Body;
        public readonly CarClass Class;
        public readonly int StockPR, MaxPR;
        public readonly float StockSec, MaxSec;
        public readonly Currency PriceCurrency;
        public readonly long Price;
        public readonly bool Starter;

        public CarInfo(string id, string name, CarClass c, string body, int stockPr, int maxPr,
                       float stockSec, float maxSec, Currency cur, long price, bool starter = false)
        {
            Id = id; Name = name; Class = c; Body = body; StockPR = stockPr; MaxPR = maxPr;
            StockSec = stockSec; MaxSec = maxSec; PriceCurrency = cur; Price = price; Starter = starter;
        }
    }

    public static class VehicleCatalog
    {
        public static readonly CarInfo[] All =
        {
            new CarInfo("alaz_x1",     "LR ALAZ X1",     CarClass.S, "Şeker kırmızısı geniş gövde performans coupe", 860, 995, 10.18f, 9.09f, Currency.Event, 2400000),
            new CarInfo("kuzgun_s9",   "LR KUZGUN S9",   CarClass.S, "Metalik gümüş çift şeritli süper coupe",       875, 1015, 10.06f, 8.93f, Currency.Cash, 2850000),
            new CarInfo("poyraz_zr",   "LR POYRAZ ZR",   CarClass.S, "Safir mavi aerodinamik GT süperkar",           900, 1050, 9.86f, 8.65f, Currency.Gold, 3200),
            new CarInfo("safak_v10",   "LR ŞAFAK V10",   CarClass.A, "Güneş sarısı ortadan motorlu süperkar",        785, 915, 10.78f, 9.74f, Currency.Gold, 1400),
            new CarInfo("tufan_k8",    "LR TUFAN K8",    CarClass.A, "Mat antrasit geniş gövde V8 coupe",        725, 860, 11.27f, 10.18f, Currency.Cash, 950000),
            new CarInfo("pars_400",    "LR KARAKURT 400",CarClass.A, "Obsidyen siyah 4 kapılı spor sedan",           745, 880, 11.11f, 10.02f, Currency.Cash, 1150000),
            new CarInfo("ayaz_gt",     "LR AYAZ GT",     CarClass.A, "İnci beyazı spor liftback coupe",              760, 895, 10.99f, 9.90f, Currency.Cash, 1350000),
            new CarInfo("kivilcim_88", "LR KIVILCIM 88", CarClass.B, "Yakut kırmızısı ışık şeritli turbo coupe",     460, 615, 13.40f, 12.15f, Currency.Cash, 85000, true),
            new CarInfo("yildirim_hb", "LR YILDIRIM HB", CarClass.B, "Kobalt mavi geniş gövde hot hatch",            520, 675, 12.92f, 11.67f, Currency.Cash, 240000),
            new CarInfo("doruk_20t",   "LR SERAP T",     CarClass.B, "Titanyum gri kompakt spor sedan",              555, 710, 12.64f, 11.39f, Currency.Cash, 340000),
            new CarInfo("zumrut_r",    "LR ZÜMRÜT R",    CarClass.B, "Zeytin yeşili performans sportback",           585, 735, 12.40f, 11.19f, Currency.Cash, 450000),
            new CarInfo("koray_v8",    "LR KORAY V8",    CarClass.A, "Bakır-turuncu çift şeritli GT coupe",      710, 845, 11.39f, 10.30f, Currency.Cash, 820000),
            new CarInfo("yanki_q",     "LR KARAYEL Q",   CarClass.B, "Buz beyazı kompakt performans sedan",         605, 755, 12.23f, 11.03f, Currency.Cash, 540000),
            new CarInfo("ruzgar_s",    "LR LODOS R",     CarClass.A, "Ametist moru üstü açık roadster",              770, 905, 10.91f, 9.82f, Currency.Cash, 1480000),
            new CarInfo("bozkurt_x",   "LR BOZKURT X",   CarClass.B, "Parlak siyah geniş gövde sokak SUV",           625, 775, 12.07f, 10.87f, Currency.Cash, 620000),
            new CarInfo("ada_rs", "LR ADA RS", CarClass.B, "Kısa tavanlı ralli hatchback", 545, 695, 12.72f, 11.51f, Currency.Cash, 305000),
            new CarInfo("sarnic_16", "LR SARNIÇ 16", CarClass.B, "Köşeli klasik iki kapılı sedan", 490, 645, 13.16f, 11.91f, Currency.Cash, 154000),
            new CarInfo("kordon_6", "LR KORDON 6", CarClass.A, "Uzun tavanlı beş kapılı spor wagon", 725, 865, 11.27f, 10.14f, Currency.Cash, 955000),
            new CarInfo("volkan_8", "LR VOLKAN 8", CarClass.A, "Uzun kaputlu iki kişilik GT", 798, 928, 10.68f, 9.63f, Currency.Cash, 1660000),
            new CarInfo("simsek_r", "LR ŞİMŞEK R", CarClass.S, "Alçak burunlu pist prototipi", 890, 1020, 9.94f, 8.89f, Currency.Cash, 3110000),
            new CarInfo("yakamoz_gt", "LR YAKAMOZ GT", CarClass.S, "Panoramik camlı spor fastback", 845, 980, 10.3f, 9.21f, Currency.Cash, 2230000),
        };

        public static CarInfo Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
