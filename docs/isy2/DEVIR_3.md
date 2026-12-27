> **ARŞİV.** Yazıldığı günün notudur, bugünkü durum değildir. Geçerli belge: [PLAN.md](PLAN.md). Bugün: sürüm 2.0.0, tek dal `main`, 21 araç, Built-in grafik hattı.

# İstanbul Sokak Yarışları | Uygulama ve kabul planı

Yalnız LenstedReal/IstanbulSokakYarislari üzerinde çalış. Başlangıç dalı `istanbulstreet-racing`, temel commit `c643d3a2f96a41467c1d115e761e760dbff2e88c`. Unity Cloud proje yolu `unity-game`. Önce git durumunu, dalı, tabanla farkı ve mevcut testleri incele. Bu dosya önceki URP planını geçersiz kılar. Son tercih Derby Arena örneğindeki Built-in çizim hattı. Sürümü ProjectVersion.txt üzerinden doğrula. Kullanıcı ayrı yedek dalına izin verene kadar yerel çalış. Main'e gönderim, force, geçmişi değiştirme ve başka depolara yazma yok.

## Tasarım niyeti

İstanbul'da gece geçen, yatay ekranlı, çevrimdışı mobil drag yarışı. Oyuncunun becerisi çizgiyi ne zaman geçtiğine, vites ritmine ve nitroyu ne zaman kullandığına bağlı. Hedef ilk saniyelerde okunabilen hız, fiziksel ağırlık hissi, ıslak yolda hareket eden yansımalar ve canlı bir şehir. Street Storm'un yarış ritmini incele. Kendi araçlarını, arayüzünü, seslerini ve şehir kimliğini koru. Yalnız yapay zekâ rakipleri. Sunucu, gerçek para, VIP, reklam, kutu ve sezon bileti kapsam dışında.

## Bu farkta gerçekten ne var

- Tabanın 21 özgün aracına ait 42 GLB/bytes dosyası işlendi. Bunlar iki detay seviyesi. Yeni 21 karoser üretildiği anlamına gelmiyor. `scripts/rig_driver.py` maskeli sürücünün başını ayrı Driver_Head düğümüne ayırıyor. 436 dejenere üçgen temizlendi. Betiği ham temel dosyalara uygula. Düğümü zaten taşıyan araçları atlar.
- `scripts/worldforge/city.py` dört ek dekor üretiyor. WorldManager kendi bölgesine uygun dosyayı yüklüyor. Pera34 tarihî cepheler, Moda34 iskele, Bosphorus34 köprü, Taksim34 modern yüzeyler. Bunlar başlangıç bölgesi ekleri. 800 metrenin tamamına yayılmadı.
- `scripts/worldforge/race_art.py` aynı 3B dosyalardan önizleme alıyor. Örnek komut `python3 scripts/worldforge/race_art.py beyoglu /tmp/pera.jpg hero`. Diğer anahtarlar bogaz, kadikoy, taksim. Son argümanı kaldırınca yanal kadraj çıkar. Bu kamera, cam ve ışık ayarlarını Unity içi sonuç sanma.
- ScreensBoot ilk LR filmini koruyor. Ardından tek 16:9 kart içinde LR, stüdyo sunumu, oyun adı ve Made with Unity yer alıyor. Tekrar eden bağımsız Unity ekranı kaldırıldı. Yüklemede yeni Beyoğlu görseli ve gerçek tamamlanmayı bekleyen yüzde var. Menü müziği Gece Vardiyası OGG olarak aynı kaynak yoluna yerleşti. Dışa aktarmadan önce ses döngüsünü ve Unity marka kullanım koşullarını kontrol et.

## Uygulama sırası

1. Temel doğrulama. Geçerli Unity Editor ile temiz içe aktarma yap. Kaynak yolları, GUID, eksik shader, Android grafik API'leri, IL2CPP ARM64, yatay yön, güvenli alanlar ve başlangıç sahnesini doğrula. Önce APK'da ilk açılış, daha sonra AAB dene. Mevcut kayıt anahtarlarını değiştirme. Sürüm ve versionCode değerlerini yayın geçmişinden kontrol et.
2. Görüntü karşılaştırması. Aynı araç ve aynı ilerleme noktasında cihazdan ön, yan ve arka görüntüler al. Gece farı, fren, nitro ve yağmurda ayrı değerlendir. Ana gövde, boya, pürüzlülük, metal ve normal harita kanallarını Built-in shader ile doğrula. Cam üzerinden maskeli kapüşonlu robotik sürücü seçilsin. Gerçek insan yüzü kullanma. Boyun ve kapüşon hareketinde yırtılma, camdan taşma ve LOD sıçramasını kontrol et. Sürücüyü kaldırma.
3. Filo. Tüm araçların profilini aynı ölçekte karşılaştır. Birbirine yaklaşan gövdelere özgün aks aralığı, tavan, tampon ve far imzası tasarla. Krom LR elması ve TR şeritsiz LENSTEDREAL oyun plakasını ön ve arkada kontrol et. Teker merkezi, kaliper sabitliği, karoser açıklığı, kapı çizgisi ve gölgelendirmeyi incele. Boya, jant, kaliper ve kaplama seçeneklerini araç bazında kaydet. Satın almadan önce önizleme ve iptal çalışsın. Yüksek ve düşük detay arasında kilometre ve görünüm tutarlı kalsın.
4. Dünya. Her pistin 0, 50, 200, 400, 600 ve 800 metre noktalarında tekrar, boşluk, üst üste yüzey ve okunmayan Türkçe yazı ara. Başlangıç eklerini tüm pist boyunca kopyalama. Bitişe özgü zaman tabelası ve seyirci cepleri oluştur. Boğaz'da paralaks, su ve köprü ışığı, Kadıköy'de vapur, Taksim'de meydan trafiği, Beyoğlu'nda farklı kat yükseklikleri ve balkonlar kullan. Hava durumunu hem tutuşa hem görüntüye bağla. Cihazda gölge, yansıma çözünürlüğü ve yükleme maliyetini ayrı ölç.
5. Yarış. Stage ve RaceController üzerinden alçak üç çeyrek giriş, yanal takip ve foto-finiş kur. Kokpit kamerası yok. İki ve dört araçta en yakın araç ve bitiş çizgisi kadrajda kalsın. Kamera geçişleri girdiyi kilitlemesin. Sabit adımı ve giriş zaman damgalarını incele. 100 Hz hedefini 30/60/90/120 FPS tekrarlarıyla ölç. Erken çizgi geçişi, düşük devir, patinaj, ideal kalkış, kesici, turbo, vites kaybı, farklı çekişler, nitro tüketimi, beraberlik ve diskalifiye testleri yap. Sonucu kamera belirlemesin.
6. Kariyer ve kayıt. Hızlı yarış, 400/800 m, dört rakipli düzen yerine toplam dört araç, oyun içi bahis, ruhsat ve bölüm sonu yarışlarını menüden sonuca kadar dene. Yeniden başlatma, askıya alma, yarış ortasında çıkış ve ikinci kez sonuç ekranına girme ödülü çoğaltmasın. Eski kayıt göçü, bozuk ana kayıt, yedek kurtarma, son aracı kaybetmeme ve çevrimdışı soğuk açılış için otomatik test ekle.
7. Arayüz ve ses. 16:9, 20:9, çentikli ekran ve tablette ilk LR filmi, ortak kart ve yüklemeyi sırayla kaydet. Atla, sessiz mod, video hatası ve arka plandan dönüşü dene. Devir hedefi, vites ve nitro aynı anda okunabilsin. Araç başına motor yükü, egzoz, turbo, lastik ve rüzgâr seslerini ayır. Menüden yarışa geçişte iki müzik üst üste çalmasın.
8. Teslim. Her modülü küçük farklarla değiştir. Cihaz profili, gerçek FPS ve en kötü kare süreleri, ısınma, bellek zirvesi, yükleme süreleri ve kırmızı konsol hatalarını raporla. Önizlemeleri kullanıcıya göster. Her raporda tamamlanan, yalnız model renderında görülen, cihazda doğrulanan ve açık kalan işleri ayrı tut. Üçüncü taraf lisanslarını koru. Özel anahtarları, geçici derlemeleri, Library ve kullanıcı ayarlarını ekleme.

## Tekrarlanacak kontroller

`python3 validate_isy.py`, `python3 scripts/alaz_test.py`, `dotnet build ci/IsyCheck.csproj`, `dotnet run --project ci/DragChecks`, `dotnet run --project ci/FrameChecks` ve `git diff --check`. C# kontrolleri Unity taklit sınıflarını kullanır. Gerçek Editor, Android cihaz ve Unity Cloud derlemesi ayrıca gerekli. İsteğe bağlı VIP görselleri için iki uyarı, 44 betiğin meta dosyaları ve ProjectSettings.asset üretimi için birer uyarı mevcut. Eksik referansları Editor'da denetlemeden toplu GUID üretme.

## Yedek dal ve ölçüm kaydı

Çalışma dalı `backup/istanbul-built-in-handoff`. Devralırken bu dalı aç ve taban commit ile farkı karşılaştır. Bu yedek yalnızca teslim içindir. Ana dala birleştirme yetkisi verilmedi. İlk görev gerçek Unity içe aktarımı ve cihazda karşılaştırmalı sürüş kaydıdır. Eski planlardaki URP talimatlarını uygulama.

Depo kökünde `bash docs/isy2/check-handoff.sh` çalıştır. Yerel ölçümde beş C# yapılandırması derlendi. 215 statik kontrolde 211 başarı, 4 uyarı ve 0 hata vardı. 173 öz denetim ve 168 standart veya yükseltilmiş araç senaryosu geçti. 378 grupta 1.512 yarış tamamlandı ve 378 erken kalkış sınandı. 61 dosya aynı tabandan yeniden oluşturulan kopyayla eşleşti. Bu karşılaştırma, bu ek notlar ile önizlemelerin eklenmesinden önce yapıldı.

### Model önizlemeleri

Bunlar çevrimdışı model renderlarıdır. Oyunda aynı kadrajı yakalayarak farkları raporla.

[Beyoğlu](preview34/ISY-current-beyoglu.jpg) · [Boğaz](preview34/ISY-current-bogaz.jpg) · [Kadıköy](preview34/ISY-current-kadikoy.jpg) · [Taksim](preview34/ISY-current-taksim.jpg)

## Ek teslim · LR34 yüzeyleri ve gece ışığı

Önceki galerinin dört tekil doku kaynağı kurtarılamadı. Bu sürümde [referans paftaya](preview34/reference/ISY-yuzeyler.jpg) bakılarak yeni, tekrarlanabilir yüzeyler üretildi. [Yeni pafta](preview34/ground34.jpg) sırasıyla asfalt, kaldırım, parke ve şerit boyasını gösterir. Eski galeri, araç kontrol CSV’si ve menü müziği kaynak WAV dosyası preview34/reference altında saklanır. Eski galeri önceki çalışmayı belgeler.

- Python 3.12, NumPy 2.3.5, SciPy 1.17.0 ve Pillow 13 ile depo kökünde `python3 scripts/worldforge/surfaces34.py` çalıştır. Dört 1024×1024 albedo ve eksikse Unity metadata dosyalarını üretir. Sabit tohum 34017.
- GlbLoader yalnız dünya yol malzemelerinde Resources/World/LR34_* kullanır. kaldirim2 aynı kaldırım dokusunu kullanır. Kaynak bulunamazsa GLB malzemesi korunur. Parke yalnız ilgili yüzeyi taşıyan pistlerde kullanılır. WorldManager ortak dokuları pist kapanırken silmez.
- WorldManager içinde Trilight gökyüzü ve ufuk renkleri çevrimdışı önizlemeden aktarıldı. Ay rengi ve şiddeti Built-in için yaklaşık ayarlandı. Farklı ışık hesapları nedeniyle Unity ekranı ile birebir eşleşme henüz doğrulanmadı. Aynı yüzeyler ayrıca yapıldıysa iki yükleyiciyi birden çalıştırma. Cihazda karşılaştır ve tek uygulama tut.
- `python3 scripts/worldforge/race_art.py beyoglu /tmp/beyoglu.jpg` yeni yüzeyleri kullanan çevrimdışı önizleme üretir. Unity cihaz kontrolünde her pistten diğerine geçip geri dön. Düşük ve yüksek kalite, kuru ve ıslak zemin, şerit kontrastı, ölçek, tekrar izleri ve bellek kullanımını denetle. Önceki URP denemesi bu dalda yoktur.
