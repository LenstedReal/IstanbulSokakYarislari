> **ARŞİV.** Yazıldığı günün notudur, bugünkü durum değildir. Geçerli belge: [PLAN.md](PLAN.md). Bugün: sürüm 2.0.0, tek dal `main`, 21 araç, Built-in grafik hattı.

# İstanbul Sokak Yarışları 2.0 — Uygulama ve devir promptu

Bu dosyanın tamamını görevin olarak kabul et. Mobil oyun yönetmeni, Unity grafik programcısı, teknik sanatçı ve test mühendisi olarak çalış. Türkçe iletişim kur. Sadece **LenstedReal/IstanbulSokakYarislari** deposunda, `istanbulstreet-racing` dalındaki çalışmayı temel al. Proje kökü `unity-game`. Başlamadan bu belgenin sonuna kadar oku. Aşağıdaki uygulama ve test planı da görevin parçası.

## Oyuncu nasıl bir oyun hissetmeli?

Gece Boğaz kıyısında iki otomobil. Öndeki turuncu LR elmasına sokak lambası vuruyor. Kamera ön tekerden start çizgisine akıyor. Oyuncu devri kulaktan ayarlıyor, frende tutuyor. Yeşilden önce çizgiyi geçerse kaybediyor. Hızlanırken rakibin ön tekeri önce kapı hizasına geliyor, doğru vitesle geriye düşüyor. Son 30 metrede aradaki fark bir kaput boyu. Çizgi geçildiğinde kamera sonucu bir an tutuyor ve zaman farkı görünüyor. Tek dokunuşla aynı rakiple yeniden yarışılabiliyor.

Kalite referansı Asphalt Street Storm Racing'in yanal drag yarışı, start gerilimi, vites ritmi, kısa akışı ve güçlü otomobil sunumu. Bugünün Android cihazlarında daha temiz yüzeyler, akıcı kamera ve okunaklı kontrol hedefle. Özgün İstanbul dünyası, görsel kimlik, müzik, ses, araçlar ve arayüz üret. Referans oyundan dosya, birebir ekran, marka, araç veya ses alma. Oyunun mükemmel olduğunu ilan etme. Aynı sahnenin önceki ve yeni kareleri, cihaz ölçümleri ve tekrar üretilebilir testlerle göster.

## Elindeki çalışma ve sınırlar

- Temel commit `18511949ff66bc6785af980d6d5e2186d28c28f2`. Bu bir geliştirme dalıdır. Yayına hazır 2.0 olarak etiketleme. URP geçişi, yeni pistlerin tamamı, dört LOD, sürücü animasyonu ve gerçek cihaz doğrulaması halen açık. Eski bir çalışma kopyasındaki kaynak eksiklerini tam depoya mal etme.
- Araçların onay incelemesindeki sürümü [21 araç galerisi](LR-21.jpg). [Ön](LR-badge.jpg) ve [arka](LR-rearbadge.jpg) amblem detaylarını, [üçgen sayıları](stats.csv) dosyasını kontrol et. Bunlar stüdyo renderlarıdır. Oyundan çekilmiş ekran görüntüsü olarak sunma.
- `scripts/series.py` tasarım tablosu ve `scripts/alaz_gt.py` güncel gövde üreticisi. `alaz_primitives.py` geometri yardımcıları, `isy_glb.py` veri formatı, `alaz_studio.py` Blender kamerası. `fleet.py` ayrı dizine inceleme arşivi üretir. Eski carforge ve designs betikleri önceki üretim deneyleridir. Bunların v2 çıktılarıyla aktif LR21 modellerini yanlışlıkla değiştirme.
- Her kimlik için Resources/Cars içinde .bytes ve _lod1.bytes dosyaları bulunur. İçerik GLB 2.0, metre, +Y yukarı ve +Z ileri. GlbLoader koordinat dönüşümü uygular. İkinci kez aynalama yapma. Araç kartı Resources/UI/Cars/k_<id>.png, 640×360. Menüde, kayıt dosyasında ve fizik tablosunda eşleşmeyi ID ile kur. Galerideki bazı etiketler proje kod adıdır. Örneğin pars_400 kullanıcıya KARAKURT 400 olarak çıkabilir. Eski kayıt anahtarlarını değiştirme.
- Tekerlekler Wheel_FL, Wheel_FR, Wheel_RL, Wheel_RR. Dönen jant, kaliper ve gövde farklı merkezlerde yönetilmeli. PlateMountFront ve PlateMountRear mevcutsa ikinci bir marka katmanı eklenmemeli. Malzeme adlarını değiştirmeden önce CarRig, LRMaterials, CarBranding ve GlbLoader bağlarını listele. StreetDriver tek statik düğümdür. Baş, eller ve gövde henüz ayrı hareket etmez. CarRig'in Driver_Head beklentisini hesaba kat.
- Gerçek insan yüzü, açık ten ve F1 kaskı istenmiyor. Kapüşon ve açılı metal maskeyle robotik sokak yarışçısı, iki el direksiyonda. Camın mevcut alfa değeri 0,064. Bunu URP içinde aynı görünürlük için başlangıç değeri olarak al. Buğu izlenimi, parlayan yapay beyaz cam, zıplayan şeffaflık veya tamamen yok olmuş cam kabul edilmez. Turuncu elmas içinde kabartma krom LR, iki uçta yalnızca LENSTEDREAL yazan oyun plakası. Mavi ülke şeridi kullanma.
- 21 araç için ortak temel var. En son kullanıcı geribildirimi bazı araçların hâlâ benzemesi. Bu turdaki arşiv 21 sürümün görsel inceleme temelidir. Son çeşitlendirme talebi açık. Renkleri geçici olarak aynı griye getir, aynı odak ve dingil ölçeğinde yan profilleri karşılaştır. 02 Yıldırım HB ile 16 Ada RS, 06 Pars 400 / 07 Yankı Q / 11 Doruk 20T / 17 Sarnıç 16, 03 Koray V8 / 12 Tufan K8 / 19 Volkan 8, 08 Poyraz ZR / 20 Şimşek R ve 10 Zümrüt R / 13 Ayaz GT / 18 Kordon 6 / 21 Yakamoz GT gruplarından başla. Bu liste görsel inceleme önceliğidir.
- ALAZ X1'i tasarım referansı olarak sakla. Örnek ayrışma yönleri: Ada RS kısa çıkıntılı üç kapılı ralli hatchback, Kordon 6 uzun tavanlı spor wagon, Sarnıç 16 iki kapılı belirgin bagajlı kompakt, Şimşek R dar kanopili prototip, Volkan 8 uzun motor kaputlu kaslı GT. Kapı sayısı, A/B/C sütunu, çamurluk yayı, burun, tavan, arka çıkıntı, stop imzası ve jantın gerçekten farklı olması gerekir. Üretim öncesi katalog tarifini kontrol et. Kaputu sonradan esneterek dalga oluşturma. Teker açıklığı ve cam birleşim yerlerini sabit referanslardan üret. Değişmeyen aracı tekrar üretme.
- Araçların son kontrolünde aynı açıdan 3×7 numaralı tek kare ve değişen modeller için eski/yeni çiftleri sun. Telefon ekranında büyütülebilsin. Araçları topluca değiştirmeden önce görsel onay al. Sonraki büyük öncelik İstanbul arazi, çevre ve doku üretimidir.

## İlk teslim aşamasını nasıl uygularsın?

1. Git durumunu, aktif dalı ve tam kopyadaki büyük dosyaları denetle. Kaynakları kaybetmeden başlangıç testlerini tekrarla. Projenin açılış akışını GameBoot → GameFlow → arayüz → RaceController → Stage/WorldManager → sonuç → SaveSystem üzerinden izle. Her geçişin hangi nesneyi yarattığını, hangi kaynağı serbest bıraktığını not et.
2. Bir test sahnesinde 100 metrelik kıyı modülü üret. Boya aşınması, çizgi, yama, mazgal, rögar, bordür, yağmur kanalı, su birikintisi, teker izi, bariyer, ıslak taş, sokak lambası, vapur, köprü ışıkları ve uzak mahalleler ayrı katmanlar olsun. QuayPit ve QuayTiming ekleri yalnızca başlangıç parçaları. Dört haritanın tamamlandığını varsayma. Kıyı geçişlerini hem ileri hem geriye hareket eden kamera ile kontrol et.
3. Önce kuru ve ıslak iki karşılaştırma karesi, sonra maksimum hızda kesintisiz geçiş videosu al. UV tekrarının, çizgi ölçeğinin, asfalt parlamasının ve LOD değişimlerinin hızda etkisini değerlendir. Bu örneği 400 m yarışa genişlet. Onaylanan standardı 800 m ve diğer bölgelere uygula. Sis, bina ya da seyirci hiçbir zaman aracın önünü kapatmasın.
4. Görsel ilerlemeyi birbirinden bağımsız kontrol et. Boş pist, iki araçlı start, yüksek hız, yakın fark, gece yağmuru, bitiş ve garaj için sabit kameralar kaydet. Üretim renderını, Editör Game View görüntüsünü ve Android ekran kaydını kaynak etiketiyle ayrı sun. Görsel olmayan teknik işte test çıktısını ver. Çalışmayan aracı, eksik lisansı ve doğrulanamayan aşamayı açıkla.
5. Tüm sistemleri modül modül yeniden üret. Bir modülün davranışını testle sabitledikten sonra eskisini çıkar. Çalışan 100 Hz fizik, kayıt kurtarma, ekonomi kimlikleri ve sahne bağlantılarını yeni karşılığı doğrulanana kadar koru. Yeni dış bağımlılıkların sürümünü sabitle, kaynağını ve lisansını belgele. Gereksiz paket ekleme. Oyuncuya görünen metinlere geliştirme asistanı atıfları koyma. Zorunlu lisansları koru.
6. Kaynak değiştirmeden önce yol ve kimlik doğrula. Kullanıcının izni ile ayrı dalda, normal ileri sarma ve kendi yetkili Git kimliğiyle çalış. Force push, geçmişi yeniden yazma, workflow sırlarını taşıma veya başka depoya gönderme yok. Onay olmadan main birleştirmesi veya sürüm yayımlama yok. Kullanıcı indirilebilir pakete güvenemiyor. Belgeler, kod, modeller ve önizlemeleri doğrudan hedef depoda erişilebilir tut.

## Bu dalın kontrol kaydı

- 1.3.1 temelinden 50 Hz → 100 Hz adımı, sayaçla senkron kalkış, erken bırakmada hareket ve erken çizgi geçişi kuralı. 15 → 21 araç, altı yeni kimliğin ayarları ve motor ses seçimi. Dört dilde ilgili değişiklikler. Garaj ve Boğaz için iki çevre eki. 21 kart ve 42 GLB yükü. Bu kayıt oyunun tamamının yeniden yazıldığı anlamına gelmez.
- Tam kopya testleri aşağıda. Python 3.12, NumPy 2.3.5, SciPy 1.17.0 ve Pillow 13.0.0 ile çalışıldı. Blender 4.3.2 ve DejaVu Sans Bold kullanıldı. Betikleri depo kökünden çalıştır. Modellerin üretimini geçici dizinde dene. `scripts/fleet.py` Unity projesini otomatik güncellemez.
- İlk örnek elle test sırası: temiz kurulum → dil ve ses → başlangıç arabası → kalkış dersi → erken çizgiden diskalifiye → tekrar → 400 m galibiyeti → parça satın alma → kapat/aç → 800 m → kariyer → dört araç → sonuç ve bakiye → ikinci açılış. Her adımın önceki ve sonraki para ve araç değerlerini karşılaştır.
- Çalışma sonunda dosya listesi, çözülen sorunlar, açıklar, tekrarlanabilir testler, tam commit ve doğrudan GitHub bağlantılarını Türkçe ilet. İlk prototipi tamamlanmış mağaza sürümü olarak sunma.

---

# İstanbul Sokak Yarışları 2.0
## Yeniden yapım ve kabul testleri

**İlk oynanabilir hedef** — Boğaz'da yağmurlu gece, ALAZ X1 ile bir rakibe karşı 400 m. Açılıştan garaja, garajdan starta, bitişten ödüle ve kayıtlı oyuna dönüşe kadar telefonda tamamlanabilen tek bir yarış. Kamera, sürüş hissi ve kayıt bu hatta doğrulandıktan sonra dört bölge ve bütün yarış modlarına yayılacak.

**Tasarım ilkesi** — Oyuncu önce rakibin tamponuna, sonra ideal vites aralığına, son olarak çizgiye bakabilmeli. Dışarıdan yanal takip, rakiple mesafeye tepki veren kadraj, kontrollü çizgi yaklaşımı ve erken kalkış riski temel alınacak. İstanbul'a özgü özgün araçlar, pistler, sesler ve arayüz kullanılacak. Kokpit kamerası planlanmıyor. İlk sürüm çevrimdışı ve yapay zekâya karşı. Sunucu, gerçek para, reklam, VIP, kutu satışı ve sezon bileti sonraya bırakılacak.

## 1 · Bugün doğrulananlar

- Yerel kısmi proje kopyasında Unity 6000.3.28f1 ve Built-in render hattı görülüyor. Cloud proje yolu unity-game. URP geçişi henüz yapılmadı.
- Stage.cs içinde yanal takip, giriş ve bitiş kamerası mevcut. DragPhysicsCore.cs zaten 100 Hz. Yeni sistemleri ölçmek için mevcut davranış referans olarak tutulacak. SaveSystem.cs ana profil, geçici dosya ve yedek okuyabiliyor.
- Unity API taslaklarıyla C# denetiminde Android, iOS, Editor + Android, Android Development ve sembolsüz yapılandırmalar geçti. İlk Editor denemesinde eksik PlayerSettings.fullScreenMode tanımı iki hata verdi. Yalnızca yerel CI taslağına özellik eklendi ve ilgili yapılandırma yeniden geçti.
- Mevcut DragChecks ile 126 iç kontrol ve 168 stok/tam yükseltilmiş karşılaştırma geçti. Listedeki iki tutuş değeri aynı olduğundan bu sayı 168 ayrı pist anlamına gelmez.
- Ek FrameChecks ile 21 araç × 3 tutuş × 2 mesafe × 3 yükseltme düzeyi = 378 grup çalıştı. Her grupta sabit simülasyon adımlarını 30, 60, 90 ve 120 Hz sunum dilimlerine dağıtan aynı girdiler kullanıldı. 1.512 koşuda grupların finiş süresi, fizik adımı ve bitiş hızı eşleşti. 378 erken kalkış da yakalandı. Bu test telefonun kare hızını veya gerçek dokunmatik gecikmesini ölçmez.
- Tam teslim dalında 215 statik kontrolde 211 geçiş, 0 başarısızlık ve 4 uyarı. İkisi isteğe bağlı VIP rozetleri, biri 44 betiğin meta dosyaları ve biri ProjectSettings.asset eksikliği. Temiz Unity içe aktarımında GUID ve Android ayarlarını doğrula. Önceki kısmi kopyadaki 22 hata bu tam kopyada tekrarlanmadı.
- Araç stüdyo görüntüleri Blender Cycles çıktısı. Unity Editor, Android IL2CPP, gerçek telefon, kayıt göçü ve görsel performans onayı bekliyor.

## 2 · Uygulama sırası

### A. Sağlam başlangıç ve veri
1. Doğru depoyu ve main kimliğini doğrula. Tam kopyada LFS nesneleri, .meta GUID'leri, Resources yolları, açılış videosu ve CI testlerini kontrol et. Kısmi kopyadaki eksikleri üretim dalının hatası sayma.
2. Çalışmayı bağımsız bir dalda yap. Sürüm 1.3.1'in kayıtları, araç kimlikleri, açılış zamanı ve örnek yarış sonuçları için karşılaştırma verisi hazırla. Unity 6.3 LTS, Android ARM64, IL2CPP, yatay ekran ve unity-game yolunu koru.
3. Araç, pist, kariyer ve ekonomi tanımlarını ScriptableObject olarak düzenle. Simülasyonun Unity bağımsız girişlerini bu tanımlardan üret. Bir kimlik bir kez tanımlanmalı. Görsel dosya, fizik ve kayıt aynı ID'yi kullanmalı.

**Kabul** — Temiz kopyadan açılış, geçerli GUID'ler, 21 benzersiz kimlik, eksik kaynak hatası sıfır. Eski envanter yeni kimliklere kayıpsız taşınmalı.

### B. Araçlar, cam ve malzemeler
1. 21 modelin onaylanan gövdelerini Unity yükleyicisine bağla. Araç başına tekerlek merkezi, aks aralığı, plaka yuvası, egzoz çıkışı ve temas noktalarını sakla. Gömülü plakalı araçlarda ikinci logo katmanını kapat.
2. Turuncu elmas ve kabartmalı krom LR, önde ve arkada ülke şeritsiz LENSTEDREAL. Maskeli, kapüşonlu sürücü ayrı düğüm. Omuz, dirsek ve bilekleri direksiyona bağla. Baş hareketi, kalkışta geriye yüklenme ve vites tepkisini sınırla.
3. Ayrı URP deneme sahnesinde vernikli boya, cam, metal, kauçuk, far, stop ve ıslak asfaltı karşılaştır. Şeffaf camda metalik etkiyi düşük tut. Yüzeye dik bakışta kabin açık, yatay açıda Fresnel yansıması belirgin olmalı. Gece far parlaması ve yağmur iç mekânı kapatmamalı. Şeffaf parçaların çizim sırasını hareketli kamerada test et.
4. Kaynak dokuların albedo, normal, metaliklik, pürüzlülük ve AO kanallarını üret. URP smoothness dönüşümünü doğrula. 4K kaynaklardan mobil atlaslar ve mipmap üret. ASTC ve ETC2 varyantlarını cihazda karşılaştır.
5. İki mevcut model seviyesinden garaj, yakın, orta ve uzak için dört seviyeye geç. İlk bütçeler 120–220 bin, 60–100 bin, 25–45 bin, 5–15 bin üçgen. Yüzey bozulması veya performans kaybı varsa değerleri ölçüme göre değiştir. Geçişlerde tekerlek, boya ve plaka zıplamamalı.

**Kabul** — Her aracı ön, arka, iki yan ve iki çapraz açıdan gündüz, gece ve yağmurda kaydet. Dört lastiğin yol teması, çamurluk açıklığı, kaput simetrisi ve cam arkasında maske görünürlüğü incelenecek. Garaj ve yarış görüntüsünü yan yana sun.

### C. Yarışın hissi ve kamera
1. Start öncesi iki kısa plan kullan. Önce rakipler çizgiye girsin, sonra alçak tekerlek çekimi yanal kadraja bağlansın. Atla komutu aynı fizik başlangıcına ulaşmalı.
2. Devir ayarı, kontrollü kalkış ve gerekirse frenle bekleme. Diskalifiye kararını düğmeye dokunma anı yerine ön referans noktasının çizgiyi geçtiği fizik adımı belirlesin. Yeşil ışığın bir adım öncesi, aynı adım ve bir adım sonrası için test yaz.
3. Yarışta soldan sağa akan, hafif çapraz yanal takip. İlk denemede 12–20 derece çapraz açı ve 1,0–1,4 m kamera yüksekliği ölçülecek. Yakın rakip tamponları ve pistin ilerisi görünmeli. Fark büyürse oyuncuyu ekranda küçük bırakmadan rakip mesafe göstergesine geç. Dört araçta oyuncu şeridi kaybolmamalı.
4. Vites anında kısa güç kesintisi, süspansiyon tepkisi ve ayırt edilen ses. Nitroda kontrollü görüş açısı değişimi. Kritik vites penceresinde kamera kesmesi yok. Bitiş zamanı simülasyondan alınır, ağır çekim ve foto-finiş yalnızca sonucu gösterir.
5. Motor tork eğrisi, şanzıman, diferansiyel, çekiş düzeni, turbo, patinaj, ağırlık transferi, hava direnci ve nitroyu araç başına ayarla. Rakipler de aynı fizik çekirdeğini kullanmalı. Zorluk tepki süresi, karar isabeti ve risk tercihiyle değişmeli.

**Kabul** — 16:9, 19.5:9 ve 20:9 ekranlarda HUD ön tekerleği, oyuncuyu ya da çizgiyi kapatmamalı. Aynı zaman damgalı girişler 30–120 Hz aralığında aynı kazananı vermeli. Kamera duvar, seyirci veya bariyer içinden geçmemeli. Titreme ve hız bulanıklığı kapatılabilmeli.

### D. İstanbul, hava ve ses

| Bölge | Ayırt edici sahne | Özel kontrol |
|---|---|---|
| Boğaz | Köprü ışıkları, su, uzakta gemiler, kıyı yağmuru | Yol ve deniz yansımaları birleşmemeli |
| Taksim | Işıklı cepheler, özgün Türkçe tabelalar, kontrollü seyirci alanı | Neonlar vites ve start ışıklarını bastırmamalı |
| Beyoğlu | Tarihî cephe, balkon, dükkân ve yoğun yağmur | Dar sokakta kamera duvara girmemeli |
| Kadıköy | İskele, vapur, kıyı silueti ve şehir ışıkları | İskele, seyirci ve vapurlar aniden belirmemeli |

- Her bölgede 800 m kesintisiz parkur, 400 m ara bitişi, başlangıç bekleme alanı ve frenleme payı hazırla. Çizgiler gerçek simülasyon mesafesinde olmalı. Viraj hissini arka plan ve paralaksla ver. Şerit uzunlukları eşit kalsın.
- Yakın zeminde asfalt, rögar, onarım izi, yol boyası, kauçuk izi ve su birikintisi. Geride katmanlı şehir, özgün LR tabelaları, fotoğraf çeken seyirciler ve görevliler. Tekrarlanan nesnelerde GPU instancing, mesafeye göre ayrıntı ve görünürlük tamponu kullan.
- Kuru, yağmurlu, karlı ve sisli koşullar için görüş ve zemin durumunu ayrı tut. Sis tek başına buz etkisi yaratmamalı. Lastik dumanı, su spreyi ve kar tekerlek temasından çıkmalı.
- Motoru rölanti, yük, gaz kesme ve devir katmanlarına ayır. Turbo tahliye, vites, lastik, ıslak yüzey, seyirci ve şehir seslerini ayrı miks gruplarına bağla. Sol ve sağ şeritlerde rakip sesi mesafeyi yansıtsın. Telefon hoparlöründe vites ipucu duyulmalı.
- Tüm harici materyaller için kaynak, sürüm, lisans, yeniden dağıtım ve gerekli atıfları dosya bazında kaydet. Gerçek marka logoları veya üçüncü taraf oyunun görselleri kullanılmayacak.

**Kabul** — Her pist ve hava birleşiminde iki mesafeyi hem iki hem dört araçla oynat. Toplam 64 temel sahne. Başlangıç, 100 m, 400 m, 800 m ve frenlemede yol boşluğu, doku dikişi, gölge sıçraması ve görünür nesne kaybı aranacak. Sonucu yarış videosu ve kare süresi grafiğiyle karşılaştır.

### E. Oyuncu akışı ve ekonomi
- İlk açılışta kısa, atlanabilir stüdyo kartı, dil ve ses ayarı, ilk aracın seçimi, etkileşimli kalkış ve vites eğitimi. İkinci açılış doğrudan kayıtlı garaja döner.
- Garajda döndürme, boya, jant ve teknik karşılaştırma. Her yükseltme öncesinde ve sonrasında beklenen 400 m süresini aynı test sürücüsüyle hesapla. Parça etkisini sadece puan olarak gösterme.
- Hızlı yarış, 400/800 m, yapay zekâya karşı oyun içi para bahsi, dört araçlı etkinlik, ruhsat sınavı, kariyer ve bölüm sonu rakipleri. Kaybeden oyuncu her zaman ücretsiz yarışla geri dönebilmeli.
- Sonuç ekranında reaksiyon, 60 ayak, vites isabeti, bitiş hızı, fark ve net ödül. Tekrar yarış, garaj ve sıradaki etkinlik tek dokunuşla erişilebilir olsun.
- İnternet olmadan çalış. İlk sürümde ödeme, reklam veya sunucu giriş ekranı gösterme. Gerçek para ve çevrimiçi yarış için daha sonra ayrı ürün ve güvenlik değerlendirmesi yapılacak.

**Kabul** — Sıfır bakiyeyle ilerleme, yetersiz para, eşit bitiş, diskalifiye, yarıda çıkma, arka plana alma ve aynı ödüle iki kez dokunma senaryolarını doğrula. Bakiyeler negatif olmamalı, ödül ve bahis tek kez işlenmeli.

### F. Kayıt, performans ve teslim
1. Eski profil örneği üzerinde sürüm göçü yap. Ana kayıt, geçici kayıt, yedek, bilinmeyen araç kimliği ve bozuk JSON ile açılış testleri çalıştır. Yazma sırasında kapanma durumunda sağlam kayda dön. İşlem kimliğiyle satın alma ve ödülü tekrar işlemeyi engelle.
2. Android düşük, orta ve üst cihazda düşük/orta/ultra ayarları ölç. Başlangıç hedefi düşükte kararlı 30 FPS, orta ve üstte 60 FPS. 60 FPS için kare bütçesi 16,7 ms, 30 FPS için 33,3 ms. Ortalamayla birlikte yüzde 95 ve yüzde 99 kare sürelerini, bellek tepesini ve ısınmayı raporla.
3. Yirmi dakikalık yağmurlu dört araç testi ve 30 art arda garaj–yarış–sonuç döngüsü yap. Arka plana alma, ses kesintisi, bildirim, uçak modu ve düşük depolama durumlarını dene. Çökme, kalıcı siyah ekran veya her yarışta artan bellek varsa sürümü durdur.
4. CI sırası model doğrulaması, içerik taraması, beş C# yapılandırması, fizik testleri, Unity EditMode/PlayMode, temiz Android IL2CPP ve telefonda kurulum. AAB ile test APK'sının imzası ve sürüm kodu ayrı doğrulanmalı. Gizli anahtarlar repoya eklenmemeli.
5. Her düzeltme için tekrar üretme adımları, önce/sonra görüntüsü, cihaz ve sonuç kaydedilecek. Araç görselleri, ilk oynanabilir yarış ve yayın adayı ayrı inceleme noktalarıdır. Onaydan sonra güncel main üzerine geçmişi değiştirmeden aktar.

## 3 · Testleri tekrarlama

Aşağıdaki komutlar tam kaynak kopyasının kökünde çalıştırılır. CI testleri ci klasöründedir.

```bash
python3 scripts/alaz_test.py
python3 validate_isy.py
dotnet run --project ci/DragChecks/DragChecks.csproj
dotnet run --project ci/FrameChecks/FrameChecks.csproj
for config in UNITY_ANDROID UNITY_IOS UNITY_EDITOR%3BUNITY_ANDROID UNITY_ANDROID%3BDEVELOPMENT_BUILD RELEASE_NONE
do
  dotnet build ci/IsyCheck.csproj -p:DefineConstants="$config" || exit 1
done
```

Model kontrolü varsayılan olarak Unity Resources/Cars dizinini tarar. Ayrı bir GLB dizini de parametre olarak verilebilir.

---

## Ek · 26.12.2026 araç çeşitlendirme (v3)

- Üretici `scripts/govde.py`, tasarım tablosu `scripts/tasarim21.py`, kart renderı `scripts/kart21.py`. ALAZ X1 değişmedi (`alaz_gt.py`).
- Her araç kendi dingil, uzunluk, genişlik, kaput hattı, tavan profili, tekerlek çapı, jant, burun ve stop tanımından üretilir. Görsel: [LR-21-v3](LR-21-v3.jpg), [eski/yeni yan profil](profil-eski-yeni.png).
- Yan profil örtüşmesi %90 üstünde olan çift sayısı 210 çiftte 31'den 0'a indi. Görseller üretim renderıdır, oyun ekranı değildir.
- `CarRig` burun mesafesini, temas gölgesini ve teker dönüşünü modelden ölçer.
- Unity Editor ve telefonda henüz denenmedi. Sıradaki aşama: ayrı URP deneme sahnesi (Boğaz, iki araç).

## Ek: kabartma plaka ve LR amblemi

- `scripts/kimlik.py` plakayı ve LR elmasını gerçek kabartma geometri olarak üretir, aracın burun ve kuyruk yüzeyini ölçüp oturtur. `govde.py` ve `alaz_gt.py` üretim sonunda bunu çağırır. Tek başına: `python3 scripts/kimlik.py dosya.bytes`.
- Kullanıcının seçimi: siyah plaka, beyaz kabartma LENSTEDREAL, turuncu elmas içinde krom LR. ALAZ X1'de yalnızca bu parçalar değişti.
- Kural: LR süs gibi havada durmaz, ızgaraya veya gövdeye monte edilmiş görünür.
- Oyundaki ikinci plaka katmanı (`CarBranding.Apply`) kaldırıldı.
