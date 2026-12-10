// LR / Istanbul Sokak Yarislari - Asama 2
// 15 aracin kanonik verisi (Master Prompt v2.2, bolum 5). Unity'den bagimsiz; sunucu da ayni tabloyu kullanir.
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
            new CarInfo("alaz_x1",     "LR ALAZ X1",     CarClass.S, "Şeker kırmızısı geniş gövde performans coupe", 860, 995, 10.14f,8.87f, Currency.Event, 2400000),
            new CarInfo("kuzgun_s9",   "LR KUZGUN S9",   CarClass.S, "Metalik gümüş çift şeritli süper coupe",       875,1015, 9.96f,8.78f, Currency.Cash, 2850000),
            new CarInfo("poyraz_zr",   "LR POYRAZ ZR",   CarClass.S, "Safir mavi aerodinamik GT süperkar",           900,1050, 9.78f,8.60f, Currency.Gold, 3200),
            new CarInfo("safak_v10",   "LR ŞAFAK V10",   CarClass.A, "Güneş sarısı ortadan motorlu süperkar",        785, 915, 10.86f,9.69f, Currency.Gold, 1400),
            new CarInfo("tufan_k8",    "LR TUFAN K8",    CarClass.A, "Mat antrasit geniş gövde muscle coupe",        725, 860, 11.32f,10.23f, Currency.Cash, 950000),
            new CarInfo("pars_400",    "LR PARS 400",    CarClass.A, "Obsidyen siyah 4 kapılı spor sedan",           745, 880, 11.14f,9.96f, Currency.Cash, 1150000),
            new CarInfo("ayaz_gt",     "LR AYAZ GT",     CarClass.A, "İnci beyazı spor liftback coupe",              760, 895, 11.05f,10.27f, Currency.Cash, 1350000),
            new CarInfo("kivilcim_88", "LR KIVILCIM 88", CarClass.B, "Yakut kırmızısı açılır farlı turbo coupe",     460, 615,13.40f,11.86f, Currency.Cash, 85000, true),
            new CarInfo("yildirim_hb", "LR YILDIRIM HB", CarClass.B, "Kobalt mavi geniş gövde hot hatch",            520, 675,12.86f,12.17f, Currency.Cash, 240000),
            new CarInfo("doruk_20t",   "LR DORUK 2.0T",  CarClass.B, "Titanyum gri kompakt spor sedan",              555, 710,12.58f,12.25f, Currency.Cash, 340000),
            new CarInfo("zumrut_r",    "LR ZÜMRÜT R",    CarClass.B, "Zeytin yeşili performans sportback",           585, 735,12.40f,10.95f, Currency.Cash, 450000),
            new CarInfo("koray_v8",    "LR KORAY V8",    CarClass.A, "Bakır-turuncu çift şeritli muscle coupe",      710, 845,11.50f,10.33f, Currency.Cash, 820000),
            new CarInfo("yanki_q",     "LR YANKI Q",     CarClass.B, "Buz beyazı kompakt performans sedan",         605, 755,12.22f,10.77f, Currency.Cash, 540000),
            new CarInfo("ruzgar_s",    "LR RÜZGAR S",    CarClass.A, "Ametist moru üstü açık roadster",              770, 905, 10.95f,10.23f, Currency.Cash, 1480000),
            new CarInfo("bozkurt_x",   "LR BOZKURT X",   CarClass.B, "Parlak siyah geniş gövde sokak SUV",           625, 775,12.04f,10.59f, Currency.Cash, 620000),
        };

        public static CarInfo Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }
    }
}
