// LR / Istanbul Sokak Yarislari - Yasal metinler: Gizlilik Politikasi (KVKK aydinlatma metni dahil), Kullanim Kosullari ve
// Lisanslar, Turkce ve Ingilizce. Metinler TEK yerde, bu dosyada durur: oyun onlari Ayarlar > Hakkinda sekmesindeki kaydirmali
// sayfada gosterir; scripts/sitepages_isy.py ayni metinleri bu dosyadan okuyup web sayfalarini
// (lenstedreal.github.io/istanbulsokakyarislari) ve StoreListing/PRIVACY_POLICY.md dosyasini uretir. Metni burada degistir,
// sonra betigi calistir.
// Isaretleme: ilk "## " satirindan onceki metin giris; "## " numarali bolum, "### " alt baslik, "- " madde; bos satir paragrafi
// bitirir; "@license OFL" Montserrat'in lisans metnini (Resources/Fonts/OFL.txt) tam olarak ekler. {VERSION} (Application.version)
// ve {DATE} burada doldurulur. Metinlerde cift tirnak kullanma (betik C# @"..." dizelerini okur).
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace LR.Game
{
    public static class Legal
    {
        public const string BaseUrl = "https://lenstedreal.github.io/istanbulsokakyarislari";
        public const string IndexUrl = BaseUrl + "/";
        public const string PrivacyUrl = BaseUrl + "/privacy-policy.html";
        public const string TermsUrl = BaseUrl + "/terms.html";
        public const string LicensesUrl = BaseUrl + "/licenses.html";
        public const string Contact = "contact.derbyarena@proton.me";
        public const string Developer = "Lenstedreal";
        public const string Updated = "2026-12-31";

        public enum Kind { Paragraph, Heading, SubHeading, Bullet, LicenceText }

        /// <summary>Yasal belgenin tek parcasi: paragraf, numarali baslik, alt baslik, madde ya da lisans metni.</summary>
        public struct Block
        {
            public Kind Kind;
            public string Text;
            public Block(Kind kind, string text) { Kind = kind; Text = text; }
        }

        public static void Open(string url)
        {
            try { Application.OpenURL(url); }
            catch (System.Exception ex) { Debug.LogWarning("[Legal] acilamadi " + url + ": " + ex.Message); }
        }

        /// <summary>Belgenin web adresi ("privacy", "terms" ya da "licenses").</summary>
        public static string UrlOf(string doc)
        {
            return doc == "terms" ? TermsUrl : doc == "licenses" ? LicensesUrl : PrivacyUrl;
        }

        /// <summary>Belgenin baslik anahtari (Localization).</summary>
        public static string TitleKey(string doc)
        {
            return doc == "terms" ? "legal.terms" : doc == "licenses" ? "legal.licenses" : "legal.privacy";
        }

        /// <summary>Metinler Turkce ve Ingilizce; Almanca ve Ispanyolca oyuncu Ingilizce metni gorur.</summary>
        public static bool Turkish { get { return Loc.Lang == "tr"; } }

        /// <summary>Belgenin tamami (gecerli dilde), kaydirmali sayfa icin bloklar halinde. Bolumler 1., 2., ... diye numaralanir.</summary>
        public static List<Block> Document(string doc)
        {
            var list = new List<Block>();
            bool tr = Turkish;
            string src;
            if (doc == "terms") src = tr ? TermsTr : TermsEn;
            else if (doc == "licenses") src = tr ? LicensesTr : LicensesEn;
            else src = tr ? PrivacyTr : PrivacyEn;
            string ver = string.IsNullOrEmpty(Application.version) ? "1.0.0" : Application.version;
            src = src.Replace("{VERSION}", ver).Replace("{DATE}", LongDate(Updated, tr));
            Parse(src, list);
            return list;
        }

        static void Parse(string src, List<Block> list)
        {
            var para = new StringBuilder();
            int section = 0;
            string[] lines = src.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) { Flush(para, list, Kind.Paragraph); continue; }
                if (line.StartsWith("## "))
                {
                    Flush(para, list, Kind.Paragraph);
                    section++;
                    list.Add(new Block(Kind.Heading, section + ". " + line.Substring(3).Trim()));
                    continue;
                }
                if (line.StartsWith("### ")) { Flush(para, list, Kind.Paragraph); list.Add(new Block(Kind.SubHeading, line.Substring(4).Trim())); continue; }
                if (line.StartsWith("- ")) { Flush(para, list, Kind.Paragraph); list.Add(new Block(Kind.Bullet, "•  " + line.Substring(2).Trim())); continue; }
                if (line.StartsWith("@license ")) { Flush(para, list, Kind.Paragraph); AddLicence(list); continue; }
                if (para.Length > 0) para.Append(' ');
                para.Append(line);
            }
            Flush(para, list, Kind.Paragraph);
        }

        /// <summary>Montserrat'in OFL dosyasi, paragraf paragraf (dosya ~80 sutunda kirilmis; sayfa kendi genisliginde kirar).</summary>
        static void AddLicence(List<Block> list)
        {
            string text = null;
            try
            {
                var asset = Resources.Load<TextAsset>("Fonts/OFL");
                if (asset != null) text = asset.text;
            }
            catch (System.Exception ex) { Debug.LogWarning("[Legal] OFL okunamadi: " + ex.Message); }
            if (string.IsNullOrEmpty(text))
            {
                list.Add(new Block(Kind.Paragraph, "SIL Open Font License 1.1: https://openfontlicense.org"));
                return;
            }
            var para = new StringBuilder();
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) { Flush(para, list, Kind.LicenceText); continue; }
                if (IsRule(line)) continue;                 // OFL dosyasindaki "-----" ayirici satirlari
                if (para.Length > 0) para.Append(' ');
                para.Append(line);
            }
            Flush(para, list, Kind.LicenceText);
        }

        static bool IsRule(string line)
        {
            if (line.Length < 5) return false;
            for (int i = 0; i < line.Length; i++) if (line[i] != '-' && line[i] != '=') return false;
            return true;
        }

        static void Flush(StringBuilder sb, List<Block> list, Kind kind)
        {
            if (sb.Length == 0) return;
            list.Add(new Block(kind, sb.ToString()));
            sb.Length = 0;
        }

        /// <summary>"2026-12-12" -> "12 Aralik 2026" / "12 December 2026" (ay adlari elle: bazi Android'lerde Turkce kultur verisi yok).</summary>
        public static string LongDate(string iso, bool tr)
        {
            string[] trM = { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
            string[] enM = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
            int y, m, d;
            if (string.IsNullOrEmpty(iso) || iso.Length != 10 || iso[4] != '-' || iso[7] != '-'
                || !int.TryParse(iso.Substring(0, 4), out y) || !int.TryParse(iso.Substring(5, 2), out m) || !int.TryParse(iso.Substring(8, 2), out d)
                || m < 1 || m > 12) return iso;
            return d + " " + (tr ? trM[m - 1] : enM[m - 1]) + " " + y;
        }

        // =====================================================================================================================
        // METINLER (scripts/sitepages_isy.py bu dizeleri okur; adlarini degistirme)
        // =====================================================================================================================

        const string PrivacyTr = @"Bu metin, Istanbul Street Racing oyununun (Android paket adı com.lenstedreal.istanbulstreetracing, sürüm {VERSION}) hangi verileri, ne için ve ne kadar süre işlediğini anlatır. 6698 sayılı Kişisel Verilerin Korunması Kanunu (KVKK) kapsamındaki aydınlatma metni de budur. Son güncelleme: {DATE}.

Kısaca: Oyun tamamen çevrimdışıdır. Hesap, sunucu, reklam, uygulama içi ödeme, analiz ya da çökme raporu aracı yoktur. Oyun internete bağlanmaz ve hiçbir veri göndermez. İlerlemen ve ayarların yalnızca telefonunda kalır; biz onları göremeyiz.

## Veri sorumlusu ve iletişim

Veri sorumlusu, oyunun geliştiricisi Lenstedreal'dir. Gizlilikle ilgili soruların ve KVKK başvuruların için: contact.derbyarena@proton.me

## Telefonunda saklananlar

Kaldığın yerden devam edebilmen için oyun şunları telefonunda, bu uygulamaya ayrılmış alanda saklar:

- Profil kaydı (profil.json ve yedeği profil.bak.json): oyuncu adı, jeton ve altın, seviye ve XP, sahip olduğun araçlar ile yükseltmeleri ve renkleri, ruhsatla kaybettiğin araçlar, kariyer ilerlemesi, günlük görevler ve günlük ödül serisi, başarımlar, kutular, sezon kartı, istatistikler (yarış, galibiyet, en iyi süreler) ve son yarışlarının listesi.
- Ayarlar (Android uygulama tercihleri): dil, grafik kalitesi, kare hızı, hız birimi, görüntü efektleri, ses düzeyleri, titreşim, ilk açılış işareti ve yarım kalan ruhsat yarışının işareti.
- Hata günlüğü (hata.log): oyunda bir hata olursa hata mesajı, cihaz modeli, Android sürümü ve grafik yongasının adı bu dosyaya yazılır. Dosya 256 KB'yi geçince silinip yeniden başlar. Telefonda kalır; oyun onu hiçbir yere göndermez.

Bu bilgilerin hiçbiri bize ya da başkasına gönderilmez. Telefonunda Android yedeklemesi açıksa Android, uygulama verilerini kendi yedeğine (ör. Google hesabındaki cihaz yedeği) alabilir; bu yedeği Android ve yedekleme hizmeti yönetir, biz göremeyiz.

## Yedek kodu ve pano

Ayarlar › Hesap & Kayıt › Yedek Kodunu Kopyala, profil kaydının tamamını bir metin koduna çevirip telefonunun panosuna kopyalar. Kod yalnızca sen dokununca oluşur ve onu nereye yapıştıracağına sen karar verirsin; kodu verdiğin kişi ilerlemeni görebilir ve yükleyebilir. Panodan Yükle düğmesi panodaki metni yalnızca sen dokununca okur. Sosyal sekmesindeki Skorumu Kopyala da yalnızca dokununca kısa bir metni (oyuncu adı, galibiyet sayısı, en iyi süre) panoya kopyalar.

## Telefondan okunanlar

- Grafik ayarını ve açılış filmini cihaza göre seçmek için bellek miktarı, ekran kartı seviyesi ve ekran boyutu telefonda okunur; hiçbir yere gönderilmez.
- Uygun grafik kalitesini önermek için telefonun bellek miktarı okunur. Bu bilgi saklanmaz ve gönderilmez; yalnızca seçilen kalite kalır.
- Titreşim yalnızca yarış sırasındaki kısa geri bildirimler içindir. Ayarlar › Ses › Titreşim'den kapatabilirsin.

## İzinler

Oyun konum, kamera, mikrofon, rehber, telefon, SMS, dosya veya bildirim izni istemez. Yalnızca titreşim için Android'in onay ekranı gerektirmeyen titreşim izni kullanılır.

## Verilerin işlenme amaçları ve hukuki sebepleri

- Oyunu sunmak, ilerlemeni ve ayarlarını telefonunda tutmak: sözleşmenin kurulması ve ifası (KVKK m.5/2-c, GDPR m.6/1-b).
- Bize yazdığın e-postaları yanıtlamak: meşru menfaat (KVKK m.5/2-f, GDPR m.6/1-f).

## Verilerin aktarıldığı yerler

Oyunun kendisi veri aktarmaz. Bize yazdığın e-postalar Proton AG'nin (İsviçre) e-posta hizmetinde tutulur. Politika sayfaları GitHub'da yayımlanır. Bu hizmetler Türkiye dışında olabilir. Verilerin satılmaz ve başka kimseyle paylaşılmaz; yasal zorunluluk hâlleri saklıdır.

## Saklama ve silme

- Kayıt, oyunu kaldırana ya da uygulamanın depolamasını temizleyene kadar telefonda kalır. Ayarlar › Hesap & Kayıt › İlerlemeyi Sıfırla ilerlemeni baştan başlatır. Silinen kayıt geri getirilemez; bizde kopyası yoktur.
- E-postalar, talebin çözülmesinden sonra en fazla 2 yıl saklanır.

## Hakların

KVKK m.11 uyarınca verilerinin işlenip işlenmediğini öğrenme, bilgi isteme, düzeltilmesini ya da silinmesini isteme, aktarıldığı üçüncü kişileri bilme, itiraz etme ve zararın giderilmesini isteme hakların vardır. Başvurunu yukarıdaki e-posta adresine gönderebilirsin; en geç 30 gün içinde ücretsiz yanıtlanır. Kişisel Verileri Koruma Kurulu'na şikâyette bulunma hakkın saklıdır.

Avrupa Ekonomik Alanı'nda ya da Birleşik Krallık'ta yaşıyorsan GDPR kapsamındaki erişim, düzeltme, silme, kısıtlama, taşınabilirlik ve itiraz hakların ile veri koruma makamına şikâyet hakkın da vardır. Oyun verin yalnızca senin telefonunda bulunduğu için bu hakların çoğunu doğrudan telefonundan kullanabilirsin.

## Çocuklar

Oyun 13 yaşından küçük çocuklara yönelik değildir. Oyunda yalnızca oyun içi jetonla oynanan kurgusal bahis ve ruhsat yarışları vardır; ayrıntılar Kullanım Koşulları'ndadır. Oyun bize kişisel veri göndermez; reklam, sohbet ve satın alma içermez. Ebeveyn ya da veli olarak bir sorun görürsen bize yazabilirsin.

## Oyun motoru

Oyun Unity ile geliştirildi. Oyun internet bağlantısı kullanmadığı için Unity'ye de veri göndermez.

## Değişiklikler

Bu metin değişirse güncel hâli oyunda (Ayarlar › Hakkında › Gizlilik Politikası) ve web sayfasında yayımlanır: https://lenstedreal.github.io/istanbulsokakyarislari/privacy-policy.html";

        const string PrivacyEn = @"This policy explains which data the game Istanbul Street Racing (Android package com.lenstedreal.istanbulstreetracing, version {VERSION}) processes, what for and for how long. It also serves as the information notice under Turkish Law No. 6698 on the Protection of Personal Data (KVKK). Last updated: {DATE}.

In short: The game is fully offline. There is no account, no server, no ads, no in-app payment and no analytics or crash-reporting tool. The game never connects to the internet and sends no data. Your progress and settings stay on your phone; we cannot see them.

## Controller and contact

The controller is the game's developer, Lenstedreal. For privacy questions and data-protection requests: contact.derbyarena@proton.me

## What stays on your phone

So that you can carry on where you left off, the game keeps the following on your phone, in the storage set aside for this app:

- The profile save (profil.json and its backup profil.bak.json): player name, tokens and gold, level and XP, the cars you own with their upgrades and colours, the cars you lost in pink-slip races, career progress, daily tasks and the daily reward streak, achievements, crates, the season pass, statistics (races, wins, best times) and the list of your recent races.
- Settings (Android app preferences): language, graphics quality, frame rate, speed unit, screen effects, volume levels, vibration, a first-launch flag and a marker for an unfinished pink-slip race.
- Error log (hata.log): if an error happens in the game, the error message, the device model, the Android version and the graphics chip name are written to this file. The file is cleared once it passes 256 KB. It stays on the phone; the game never sends it anywhere.

None of this is sent to us or anyone else. If Android backup is turned on for your phone, Android may include the app data in its own backup (for example the device backup in your Google account); that backup is run by Android and the backup service, and we cannot see it.

## Backup code and clipboard

Settings › Account & Save › Copy Backup Code turns your whole profile save into a text code and copies it to your phone's clipboard. The code is created only when you tap the button, and you decide where to paste it; anyone you give the code to can see and load your progress. The Load From Clipboard button reads the clipboard only when you tap it. Copy My Score on the Social tab likewise copies a short text (player name, number of wins, best time) to the clipboard only when you tap it.

## What the game reads on your phone

- Memory size, graphics level and screen size are read on the phone to pick graphics settings and the opening film; they are not sent anywhere.
- The phone's memory size is read to suggest a suitable graphics quality. It is not stored or sent; only the chosen quality is kept.
- Vibration is used only for short feedback during races. You can turn it off in Settings › Sound › Vibration.

## Permissions

The game does not ask for location, camera, microphone, contacts, phone, SMS, files or notifications. It only uses Android's vibration permission, which shows no permission prompt.

## Purposes and legal bases

- Providing the game and keeping your progress and settings on your phone: entering into and performing a contract (KVKK art. 5/2-c, GDPR art. 6(1)(b)).
- Answering e-mails you send us: legitimate interest (KVKK art. 5/2-f, GDPR art. 6(1)(f)).

## Recipients and transfers

The game itself transfers no data. E-mails you send us are kept in the e-mail service of Proton AG (Switzerland). The policy pages are published on GitHub. These services may be located outside Türkiye. Your data is not sold and not shared with anyone else, except where the law requires it.

## Retention and deletion

- The save stays on your phone until you uninstall the game or clear the app's storage. Settings › Account & Save › Reset Progress starts your progress over. A deleted save cannot be restored; we do not keep a copy.
- E-mails are kept for at most 2 years after the request is resolved.

## Your rights

Under KVKK art. 11 you have the right to learn whether your data is processed, to request information, correction or deletion, to know the third parties it was transferred to, to object and to claim compensation. Send your request to the e-mail address above; it is answered free of charge within 30 days. You may also complain to the Turkish Personal Data Protection Board.

If you live in the European Economic Area or the UK, you also have the GDPR rights of access, rectification, erasure, restriction, portability and objection, and the right to complain to a data protection authority. As your game data exists only on your phone, you can exercise most of these rights directly on your phone.

## Children

The game is not directed at children under 13. It contains fictional bets and pink-slip races played only with in-game tokens; see the Terms of Use for details. It sends us no personal data and contains no ads, chat or purchases. If you are a parent or guardian and something concerns you, write to us.

## Game engine

The game is made with Unity. As the game does not use an internet connection, it sends no data to Unity either.

## Changes

If this policy changes, the current version is published in the game (Settings › About › Privacy Policy) and on the website: https://lenstedreal.github.io/istanbulsokakyarislari/privacy-policy.html";

        const string TermsTr = @"Istanbul Street Racing'i (Android paket adı com.lenstedreal.istanbulstreetracing) indirerek veya oynayarak bu koşulları kabul etmiş olursun. Bu koşullar aynı zamanda oyunun son kullanıcı lisans sözleşmesidir. Son güncelleme: {DATE}.

## Oyunu kullanma

Oyunu kişisel ve ticari olmayan amaçla oynayabilirsin. Oyun ücretsizdir; reklam, uygulama içi satın alma veya abonelik yoktur. Oyun tek oyunculudur ve tamamen çevrimdışıdır: bütün rakipler yapay zekâdır; hesap, sohbet ve çevrim içi mod yoktur.

Oyun 13 yaşından küçük çocuklara yönelik değildir. 18 yaşından küçüksen oyunu ebeveyninin ya da velinin izniyle oynamalısın.

## Yapılmaması gerekenler

- Oyunun kodunu, modellerini, görsellerini, seslerini veya metinlerini kopyalamak, değiştirmek, ayıklamak ya da dağıtmak.
- Oyunu tersine mühendislikle incelemek (yasanın açıkça izin verdiği durumlar hariç).
- Değiştirilmiş uygulama veya hile aracı kullanıp bunu paylaşmak.

## Jeton, altın ve oyun içi değerler

Jeton, altın, XP, araçlar, ruhsatlar, yükseltmeler, kutular ve sezon kartı ödülleri yalnızca oyunda kazanılır ve yalnızca oyunda kullanılır.

- Bu sürümde hiçbiri gerçek parayla satın alınamaz.
- Parasal değerleri yoktur; paraya, kripto varlığa, hediye kartına ya da gerçek bir ödüle çevrilemez.
- Oyuncular arasında satılamaz ve devredilemez. Oyun dışında satmaya ya da takas etmeye çalışmak bu koşullara aykırıdır.
- Altın, dükkânda oyun içi jetona çevrilebilir; jeton doğrudan altına çevrilemez.

## Bahis yarışı

1v1 bahis, yapay zekâ rakibe karşı oyun içi jetonla oynanan kurgusal bir yarış modudur. Gerçek para, gerçek ödül ya da kumar hizmeti içermez.

- En düşük bahis 5.000 jetondur. Üst sınır B sınıfında 150.000, A sınıfında 350.000, S sınıfında 600.000 jetondur. Elindeki jetondan fazlasını koyamazsın.
- Yarış başlamadan çekilirsen ya da süren dolarsa bahis iptal olur, jetonun eksilmez.
- Bahis, geri sayım bitip yarış başlarken jetonundan ayrılır. Kazanırsan bahsin iki katını alırsın; kaybedersen koyduğun jeton gider.
- Rakip çekilirse yarış yapılmaz; bahsin yarısı kadar jeton kazanırsın ve kendi jetonun sende kalır.
- Rakibin bahsi görmesi, artırması ya da çekilmesi oyunun yapay zekâsıyla belirlenir ve rastlantı payı içerir. Yarışın sonucunu ise kalkışın, vites zamanlaman, nitro kullanımın, aracın, rakibin sürüşü ve zemin belirler.
- Yarış başladıktan sonra oyundan çıkarsan koyduğun jeton geri verilmez.

4 oyunculu yarışta giriş jetonu ödenir ve ödül bitiriş sırasına göre dağıtılır. Bu moddaki rakipler de yapay zekâdır.

## Ruhsatına yarış

Ruhsatına yarış, bahsin en yüksek basamağından sonra gelen son seçenektir. Ruhsat, oyundaki sanal aracı temsil eder; gerçek bir araçla ya da belgeyle ilgisi yoktur.

- Yarıştan önce hangi aracı kaybedebileceğin gösterilir ve ayrıca onayın istenir. Onaylamazsan araç ortaya konmaz.
- Yalnızca aynı sınıftaki ve gücü yakın araçlar arasında yapılır. Garajındaki son aracı ortaya koyamazsın.
- Kazanırsan rakibin aracı senin olur; o araç sende zaten varsa karşılığında jeton alırsın.
- Kaybedersen aracın garajından çıkar. Onu garajdaki liftten, fiyatının yarısı kadar oyun içi jetonla geri alabilirsin; bu hak haftada bir kez kullanılır. Birden çok araç kaybettiysen sıra en son kaybettiğinden başlar.
- Yarış başladıktan sonra oyunu kapatırsan yarış kaybedilmiş sayılır.

## Kutular ve olasılıklar

Kutular oyunda kazanılır ya da oyunda kazanılan jeton ve altınla açılır; bu sürümde gerçek parayla satılmaz. İçerikleri şöyledir:

- Bronz: 10.000–20.000 jeton ve %25 olasılıkla Pro Kart, %75 olasılıkla 1–3 altın.
- Gümüş: 35.000–65.000 jeton ve %60 olasılıkla Pro Kart, %40 olasılıkla 5 altın.
- Altın: 60.000–100.000 jeton, 5–10 altın ve kesin olarak 1 Pro Kart.
- Alınabilecek Pro Kart kalmadıysa kart yerine ek jeton verilir.

## Dengeli oyun

Oyundaki bahis eğlence içindir. Burada kazanmak gerçek bahiste ya da kumarda kazanacağın anlamına gelmez. Bahis modunu oynamak zorunda değilsin; kariyer, hızlı yarış ve diğer modlardan da jeton kazanabilirsin. Oyun seni rahatsız ediyorsa ara ver; ebeveynler çocuklarının oyun süresini ve hangi oyunları oynadığını takip etmelidir.

## Kayıt ve denge

İlerlemen telefonunda saklanır; oyunu kaldırır ya da uygulamanın depolamasını temizlersen kaybolur ve geri getirilemez. Yedek kodunu saklamak senin sorumluluğundadır. Oyun dengesi için değerlerin miktarları ve kazanılma koşulları güncellemelerle değişebilir.

## Gerçek trafikte yarış yapma

Oyundaki sokak yarışları kurgudur. Gerçek yollarda yarış yapmak yasa dışıdır ve senin ve başkalarının hayatını tehlikeye atar. Trafik kurallarına uy.

## Kurgusal içerik ve yerler

Araçların adları ve tasarımları oyuna aittir; hiçbir gerçek otomobil markası, üreticisi veya modeliyle bağlantısı yoktur. Rakipler ve karakterler kurgusaldır; gerçek kişilerle benzerlik tesadüftür. Boğaz, Taksim, Beyoğlu ve Kadıköy gibi yerler serbestçe yorumlanmış oyun pistleridir ve gerçek sokakların birebir kopyası değildir.

## Ekran görüntüsü, video ve yayın

Oyunun ekran görüntülerini, oynanış videolarını ve canlı yayınlarını izin almadan ve ücret ödemeden, gelir getiren kanallarda bile paylaşabilirsin. Yalnızca oyunun dosyalarını (model, ses, görsel) ayrıca dağıtma ve bizim desteğimiz varmış gibi gösterme.

## Sağlık uyarısı

Oyunda hızlı görüntüler, parlak ışıklar ve titreşim vardır. Yanıp sönen ışıklar bazı kişilerde epilepsi nöbetine yol açabilir; sende veya ailende epilepsi öyküsü varsa oynamadan önce doktoruna danış, baş dönmesi veya rahatsızlık hissedersen oyunu hemen bırak. Yürürken, araç kullanırken veya çevrene dikkat etmen gereken bir yerde oynama. Görüntü efektlerini ve titreşimi Ayarlar'dan kapatabilirsin.

## Güncellemeler

Oyunun özellikleri ve içeriği güncellemelerle değişebilir. Oyun internet bağlantısı gerektirmez.

## Fikri mülkiyet

Oyunun özgün içeriği Lenstedreal'e aittir. Yazı tipi ve oyun motoruyla ilgili bildirimler Lisanslar sayfasındadır.

## Sorumluluk

Oyun “olduğu gibi” sunulur. Yürürlükteki tüketici hakların saklı kalmak kaydıyla, oyunun kullanımından doğan dolaylı zararlardan sorumluluk kabul edilmez.

## Uygulanacak hukuk ve iletişim

Bu koşullara Türkiye Cumhuriyeti hukuku uygulanır; tüketici olarak yerleşim yerindeki tüketici hakem heyetine ve mahkemelere başvurma hakkın saklıdır. Koşullar değişirse güncel hâli oyunda (Ayarlar › Hakkında › Kullanım Koşulları) ve https://lenstedreal.github.io/istanbulsokakyarislari/terms.html adresinde yayımlanır. İletişim: contact.derbyarena@proton.me";

        const string TermsEn = @"By downloading or playing Istanbul Street Racing (Android package com.lenstedreal.istanbulstreetracing) you accept these terms. These terms are also the game's end user licence agreement. Last updated: {DATE}.

## Using the game

You may play the game for personal, non-commercial purposes. The game is free; there are no ads, in-app purchases or subscriptions. It is a single-player game and fully offline: every rival is AI-driven; there are no accounts, chat or online modes.

The game is not directed at children under 13. If you are under 18, you should play with the permission of a parent or guardian.

## What you may not do

- Copy, modify, extract or distribute the game's code, models, images, sounds or texts.
- Reverse-engineer the game (except where the law expressly allows it).
- Use or share modified versions of the app or cheat tools.

## Tokens, gold and in-game values

Tokens, gold, XP, cars, pink slips, upgrades, crates and season pass rewards are earned only in the game and used only in the game.

- In this version none of them can be bought with real money.
- They have no monetary value and cannot be exchanged for money, crypto assets, gift cards or any real prize.
- They cannot be sold or transferred between players. Trying to sell or trade them outside the game breaches these terms.
- Gold can be exchanged for in-game tokens in the shop; tokens cannot be exchanged directly for gold.

## Bet races

The 1v1 bet is a fictional race mode played with in-game tokens against an AI rival. It involves no real money, no real prizes and no gambling service.

- The lowest bet is 5,000 tokens. The upper limit is 150,000 in class B, 350,000 in class A and 600,000 in class S. You cannot stake more tokens than you have.
- If you back out before the race starts, or your time runs out, the bet is cancelled and you lose no tokens.
- The stake is taken from your tokens when the countdown ends and the race starts. If you win you receive twice the stake; if you lose, the tokens you staked are gone.
- If the rival backs out there is no race; you earn tokens equal to half the stake and keep your own.
- Whether the rival calls, raises or backs out is decided by the game's AI and includes an element of chance. The race itself is decided by your launch, your shift timing, your use of nitro, your car, the rival's driving and the road surface.
- If you leave the game after the race has started, the tokens you staked are not returned.

In 4-player races you pay an entry fee in tokens and the prize depends on the finishing order. The rivals in this mode are AI too.

## Pink-slip races

The pink-slip race is the last option, after the highest step of the bet. A pink slip stands for a virtual car in the game; it has nothing to do with a real vehicle or document.

- Before the race you are shown which car you could lose and asked for a separate confirmation. Without it, no car is staked.
- It is only possible between cars of the same class and similar performance. You cannot stake the last car in your garage.
- If you win, the rival's car is yours; if you already own that car you receive tokens instead.
- If you lose, the car leaves your garage. You can buy it back from the lift in your garage for half its price in in-game tokens, once a week. If you have lost several cars, they come back starting with the most recent.
- If you close the game after the race has started, the race counts as lost.

## Crates and odds

Crates are earned in the game or opened with tokens and gold earned in the game; in this version they are not sold for real money. They contain:

- Bronze: 10,000–20,000 tokens, plus a 25% chance of a Pro Card or a 75% chance of 1–3 gold.
- Silver: 35,000–65,000 tokens, plus a 60% chance of a Pro Card or a 40% chance of 5 gold.
- Gold: 60,000–100,000 tokens, 5–10 gold and one guaranteed Pro Card.
- If there is no Pro Card left for you to receive, extra tokens are given instead.

## Balanced play

Betting in this game is for entertainment. Winning here does not mean you would win at real betting or gambling. You never have to play the bet mode; career, quick race and the other modes also earn tokens. Take a break if the game upsets you; parents should keep an eye on how long their children play and which games they play.

## Progress and balance

Your progress is stored on your phone; if you uninstall the game or clear the app's storage it is lost and cannot be restored. Keeping your backup code safe is up to you. Amounts and earning conditions may change in updates for game balance.

## Do not race in real traffic

The street races in the game are fiction. Racing on real roads is illegal and puts your life and the lives of others at risk. Follow the traffic rules.

## Fictional content and places

The names and designs of the cars belong to the game; they have no connection to any real car brand, manufacturer or model. Rivals and characters are fictional; any resemblance to real people is coincidental. Places such as the Bosphorus, Taksim, Beyoğlu and Kadıköy are freely interpreted race tracks, not exact copies of the real streets.

## Screenshots, videos and streaming

You may share screenshots, gameplay videos and live streams of the game without asking and without paying, even on monetised channels. Just do not distribute the game's files (models, sounds, images) separately and do not present your content as endorsed by us.

## Health warning

The game has fast visuals, bright lights and vibration. Flashing lights can trigger epileptic seizures in some people; if you or your family have a history of epilepsy, ask a doctor before playing, and stop at once if you feel dizzy or unwell. Do not play while walking, driving or anywhere you need to pay attention to your surroundings. You can turn off screen effects and vibration in Settings.

## Updates

The game's features and content may change with updates. The game does not need an internet connection.

## Intellectual property

The game's original content belongs to Lenstedreal. Notices for the typeface and the game engine are on the Licenses page.

## Liability

The game is provided “as is”. Without prejudice to your statutory consumer rights, no liability is accepted for indirect damage arising from the use of the game.

## Governing law and contact

These terms are governed by the laws of the Republic of Türkiye; as a consumer you keep the right to apply to the consumer arbitration committee and courts where you live. If the terms change, the current version is published in the game (Settings › About › Terms of Use) and at https://lenstedreal.github.io/istanbulsokakyarislari/terms.html. Contact: contact.derbyarena@proton.me";

        const string LicensesTr = @"Bu sayfa, Istanbul Street Racing'in {VERSION} sürümüyle ilgili lisansları, üçüncü taraf bildirimlerini ve katkıları listeler. Tarih: {DATE}.

## Oyunun özgün içeriği

Aşağıdakiler Lenstedreal'e aittir (© Lenstedreal) ve üçüncü taraf lisansına bağlı değildir:

- 21 aracın 3D modelleri, adları ve tasarımları;
- Boğaz, Taksim, Beyoğlu ve Kadıköy pistleri, dokular ve ışıklandırma;
- arayüz, simgeler, rozetler, logo, uygulama simgesi ve açılış görselleri;
- bütün sesler: motor, vites, turbo, nitro, lastik ve arayüz sesleri ile müzik, projenin kendi betikleriyle sentezlenir (bir kısmı oyun çalışırken üretilir); hazır ses kaydı kullanılmaz;
- oyunun kaynak kodu, fizik modeli ve metinleri.

Bu içeriğin hakları 5846 sayılı Fikir ve Sanat Eserleri Kanunu ve ilgili mevzuat uyarınca geliştiriciye aittir. Oyunu kullanma hakkı Kullanım Koşulları'yla belirlenir.

## Yazı tipi

Oyunun arayüzünde Montserrat yazı tipinin Medium, Bold, ExtraBold Italic ve Black Italic ağırlıkları kullanılır.

- Eser: Montserrat. Hak sahibi: Copyright 2024 The Montserrat.Git Project Authors. Kaynak: https://github.com/JulietaUla/Montserrat. Lisans: SIL Open Font License 1.1, https://openfontlicense.org. Lisans metni oyunla birlikte OFL.txt dosyası olarak dağıtılır ve bu sayfanın sonunda tam olarak yer alır.

## Oyun motoru

Made with Unity. Oyun Unity ile geliştirildi ve Unity çalışma zamanı bileşenleri Unity Technologies'in koşullarıyla dağıtılır (https://unity.com/legal). Unity, Unity Technologies'in veya bağlı şirketlerinin ABD'de ve başka ülkelerde tescilli ticari markasıdır.

## Markalar

Oyunda gerçek otomobil markası, logosu veya modeli yoktur. Araç adlarının başındaki LR, Lenstedreal'in kısaltmasıdır. Diğer adlar ve markalar sahiplerine aittir.

## İletişim

Lisanslarla ilgili soruların için: contact.derbyarena@proton.me

## Ek A: SIL Open Font License 1.1 (Montserrat)

@license OFL";

        const string LicensesEn = @"This page lists the licences, third-party notices and credits for version {VERSION} of Istanbul Street Racing. Date: {DATE}.

## Original content of the game

The following belongs to Lenstedreal (© Lenstedreal) and is not subject to a third-party licence:

- the 3D models, names and designs of the 21 cars;
- the Bosphorus, Taksim, Beyoğlu and Kadıköy tracks, the textures and the lighting;
- the interface, icons, badges, logo, app icon and title pictures;
- every sound: engine, gear, turbo, nitro, tyre and interface sounds and the music are synthesised by the project's own scripts (some of them while the game is running); no prerecorded sound is used;
- the game's source code, physics model and texts.

The rights in this content belong to the developer under Turkish Law No. 5846 on Intellectual and Artistic Works and related legislation. The right to use the game is governed by the Terms of Use.

## Typeface

The game's interface uses the Medium, Bold, ExtraBold Italic and Black Italic weights of the Montserrat typeface.

- Work: Montserrat. Rights holder: Copyright 2024 The Montserrat.Git Project Authors. Source: https://github.com/JulietaUla/Montserrat. Licence: SIL Open Font License 1.1, https://openfontlicense.org. The licence text is distributed with the game as the file OFL.txt and is reproduced in full at the end of this page.

## Game engine

Made with Unity. The game is built with Unity, and the Unity runtime components are distributed under Unity Technologies' terms (https://unity.com/legal). Unity is a trademark or registered trademark of Unity Technologies or its affiliates in the U.S. and elsewhere.

## Trademarks

The game contains no real car brands, logos or models. The LR in front of the car names stands for Lenstedreal. Other names and marks belong to their owners.

## Contact

For questions about licences: contact.derbyarena@proton.me

## Appendix A: SIL Open Font License 1.1 (Montserrat)

@license OFL";
    }
}
