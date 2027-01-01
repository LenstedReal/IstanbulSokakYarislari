# Istanbul Street Racing 3.0: baştan yazma planı (28 Aralık 2026)

> Geçerli tek plan budur. `ANA_SARTNAME`, `DEVIR`, `DEVIR_2`, `DEVIR_3`, `ARAC_PLANI` arşivdir.

**Hedef:** Asphalt Street Storm kalitesinde, kendi kimliği olan gece drag yarışı. Yama yok: menü, mekân, model, görsel ve yarış sunumu sıfırdan. Arabalar aynen kalır.
**Durum:** 2.0.0 Unity'de derlendi, telefonda açıldı. Başlık kartının yan boşluğu kodda düzeltildi, telefonda görülmedi.

## Değişmeyecek kurallar
- 21 araç, siyah LENSTEDREAL plaka, turuncu elmas LR ve ALAZ X1 gövdesi aynı kalır. Eski kayıtlar (para, araç, yükseltme) korunur.
- Gerçek araç markası ve para birimi yok. Para "Jeton", premium "Altın". Ruhsat yalnız 1'e 1 bahsin son adımı.
- Başka oyunun görseli, modeli, arayüzü kopyalanmaz.
- Yarışta durdurma yok; basılı kilit yeşilde tam kalkar. Hareket bulanıklığı düşük. Her ekran oranı ve çentik kenardan kenara dolar.
- Çizim, oyun ekranı diye sunulmaz. Denenmeyen şeye "çalışıyor" denmez. Tek dal `main`, kayıtlar yalnız LenstedReal. Anahtar ve şifre depoya girmez.

## Ne kalır, ne gider
| Kalır | Atılır, sıfırdan yapılır |
|---|---|
| 21 araç modeli, sürücü | Dört pistin bütün sokak modelleri (`beyoglu`, `taksim`, `kadikoy`, `bogaz`, `Pera34*`, `Taksim34*`, `Moda34`, `Bosphorus34`, `Kiyi34`, `Quay*`, `Seyirci34`) |
| 15 rakip portresi | Düz fotoğraf cepheler (`cephe_*`, `f_*`, `dukkan_*`) ve perde dokusu |
| İstanbul siluetleri (`arka_plan_82b5`, `arka_plan_9145`): uzak fon | Sokak fotoğrafı fonlar (`arka_plan_423e`, `arka_plan_df8d`) |
| Asfalt, kaldırım, parke dokuları: kabartma ve pürüz eklenerek | 59 ikonun tamamı (kenardan kesik altın kutucuklar): sade tek renk çizgi set |
| Fizik, ekonomi, kayıt, dört dil altyapısı | Arayüz kiti, paneller, düğmeler, bütün ekran düzenleri |
| Motor sesleri, menü müziği | Mod kartları (içindeki arabalar bizim değil), harita kartları, yükleme resmi, altıgen `lr_logo` |
| Lig rozetleri, LR sandıkları | Başarım, günlük ve sınıf rozetleri |
| Yeni başlık kartı, LR açılış filmi | Araç küçük resimleri: yeni garajda yeniden çekilir |

Eski dosya, yenisi oyuna girip çalışmadan silinmez.

## Görüntü yöntemi (asıl fark)
1. **İşlenmiş ışık:** Sokak ve garajın ışığı, gölgesi ve renk yansıması ışın izlemeyle hesaplanıp ışık haritasına yazılır. Telefonda hesap yükü getirmez; eskisi yalnız basit nokta ışıktı.
2. **Gerçek malzeme:** tuğla, taş, sıva, ahşap, metal, cam için renk + kabartma + pürüz.
3. **Yansıma:** ıslak yol, cam ve boya bölgenin kendi ortamını yansıtır.
4. **Detay katmanı:** kamera önünde gerçek geometri, arkada sadeleşen model, en uzakta fon.
5. **Bütçe (hedef):** orta telefonda 60 kare/sn. Bölge başına ekranda en çok 250 bin üçgen, 150 çizim, 60 MB doku. Tutmazsa detay azalır, kare hızı azalmaz.

## Aşamalar
Her aşama: önce görsel → onay → oyuna ekleme → GitHub testi → Cloud Build → telefon kaydı.

### 1. Garaj ve ana menü
- Tuğla han garajı: neon LR, elmas tavan ışığı, takım tezgâhı, yerde park etmiş ikinci araç, pencerede Galata.
- Araç ortada ve serbest. Altta Araçlar, Yükselt, Görünüm, Dükkân, Sezon. Sağda sıradaki rakip ve büyük YARIŞ düğmesi.
- Parmakla döndürme, sekmeye göre kamera geçişi (yükseltmede motor, görünümde jant ve boya).
- **Bitti sayılması:** 21 araç garajda doğru oturuyor, havada ya da kesik nesne yok, 20:9 / 16:9 / 4:3 dolu, menü 60 kare/sn.

### 2. Yeni arayüz dili ve bütün ekranlar
Siyah, beyaz, LR turuncusu; büyük italik başlık, az kutu, araç hep görünür. Eski kırmızı-altın çerçeve hiçbir ekranda kalmaz.
- Yarış seçimi: yana kayan büyük kartlar, görselleri kendi arabalarımız ve bölgelerimizden.
- Araçlar, Yükselt, Görünüm (11 bölüm altta), Dükkân, Sezon, Profil, Ligler, Ayarlar, Posta, Bahis, Sonuç, bütün pencereler, yükleme.
- **Bitti sayılması:** dört dilde taşma yok, eski görsel yok, her düğme doğru yere gidiyor.

### 3. Bölgeler (her biri ayrı teslim)
1. **Beyoğlu:** taş cepheler, cumba, balkon, vitrin, nostaljik tramvay, Galata Kulesi.
2. **Boğaz:** rıhtım, yalılar, köprü ayağı, hareketli ışıklı köprü, vapur, karşı kıyı.
3. **Kadıköy:** sahil yolu, çay bahçesi, iskele, martı, Haydarpaşa yönü.
4. **Taksim:** meydan, geniş cadde, modern cepheler, ekranlar.
- 800 metre boyunca aynı bina yan yana tekrar etmez. Dört araçlı yarışta şerit boş. Seyirci gerçek 3B gövde ve hareketli.

### 4. Yarış sunumu
- Kalkış öncesi yeni açılar, yarışta araca kilitli alçak yan kamera, nitroda yaklaşma, bitişte ağır çekim. Sarsıntı ve bulanıklık düşük.
- Yeni gösterge: büyük devir kadranı, yeşil bölge, vites, nitro, rakip farkı; araçları kapatmaz.
- Lastik dumanı, egzoz alevi, nitro, su sıçraması, yağmur, kar, sis yeniden.

### 5. Kariyer
- Dört bölge, her bölgede kendi rakipleri, ara hedefler ve patron yarışı. 15 portreli rakip korunur, araya isimli kısa yarışlar eklenir.
- Son ödül ALAZ X1. Mevcut kariyer ilerlemesi yeni haritaya taşınır.

### 6. Ses ve his
- Eksik ortam sesleri, vites ve nitro katmanları, menü geçişleri, titreşim ayarı.

### 7. Son kontrol ve yayın hazırlığı
- Baştan sona tur, ısınma, kare hızı, bellek, uygulama boyutu, eski kayıtla açılış.
- Eski dosyaların silinmesi, oyunun kendi e-postası, mağaza görselleri gerçek oyun ekranından.
- Çevrimiçi yarış, VIP, reklam ve Play Store kullanıcı isteyince.

## Kontrol listesi (her görselde, göndermeden önce)
Havada nesne, iç içe geçme, kesik kenar, tekrar eden bina, okunmayan ya da çakışan yazı, kumlanma, yanlış LR, yabancı araç, boş kenar.

## Yapılan
- Başlık kartı 21:9 tek parça, her oranda dolu.
- Garaj modeli ve ana menü tasarımı çizildi (`scripts/garaj/garaj.py`); oyunda değil.

## 31 Aralık durumu ve kalan sıra

Kararlar: para adı Jeton; LR logosu, araç değişim animasyonu ve LR filmi kalır; "Studio" adı mobil oyunda geçmez; araç modellerine dokunulmaz.

1. Dört yeni sokağı oyuna bağla, eski sokak dosyalarını yenisi çalışınca kaldır.
2. Açılış: LR filmi, ilk açılışta dil seçimi, başlık filmi, devir çubuklu yükleme.
3. Liftteki araba mantığı: son kullanılan araç ya da sıradaki hedef.
4. Resimler: jeton, başlık kartları, çıkartmalar, bayraklar, araç içi ekranlar, 15 rakip.
5. Tüm menüler ve yarış göstergesi aynı turuncu-siyah-beyaz stile.
6. Denge (ölçüldü): 1. viteste yeşil bölge 0,05-0,18 sn, çok kısa; 5. rakipten sonra eşit araçla orta oyuncu neredeyse hiç kazanamıyor; kariyer 15 yarışla kısa; yarışta müzik yok.
7. Yeni içerik: kaybedilen aracı geri alma, ödünç araçlı seri, kurallı turnuva, hava ve lastik seçimi.
8. Test dalı, Actions yeşil, telefonda deneme, sonra main.
