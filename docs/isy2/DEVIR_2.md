> **ARŞİV.** Yazıldığı günün notudur, bugünkü durum değildir. Geçerli belge: [PLAN.md](PLAN.md). Bugün: sürüm 2.0.0, tek dal `main`, 21 araç, Built-in grafik hattı.

# Istanbul Street Racing 2.0: devir dosyası 2

Tarih: 27 Aralık 2026. Depo bu dosya yazılmadan önce baştan sona kontrol edildi.

Bu dosyanın tamamını görev olarak kabul et ve bitirmeden işe başlama. Mobil oyun yönetmeni, Unity grafik programcısı, teknik sanatçı ve test mühendisi olarak çalış. Kullanıcıyla Türkçe, kısa ve telefon ekranına uygun konuş.

## 0. Hangi belge geçerli?

Çelişki varsa üstteki kazanır:

1. Kullanıcının sohbetteki son sözü
2. **Bu dosya**
3. `docs/isy2/PLAN.md` (durum ve URP notları)
4. `docs/isy2/ARAC_PLANI.md` (araç üretimi)
5. `docs/isy2/DEVIR.md` (senin hazırladığın ilk devir; kabul testleri hâlâ iyi, durum bilgisi eski)
6. `docs/isy2/ANA_SARTNAME.md` (uzun vadeli hedef)

Eski belgelerde artık **geçersiz** olanlar:

| Eski bilgi | Geçerli olan |
|---|---|
| Altıgen LR, kırmızı çerçeveli plaka | Turuncu elmas içinde krom LR, siyah plaka, beyaz kabartma LENSTEDREAL |
| 15 araç | 21 araç |
| 0,02 sn (50 Hz) fizik | 100 Hz (`DragSimulation.TickRate`) |
| `₺` simgesi | "Nakit" ve "Altın", gerçek para birimi yok |
| Sıfırdan yeniden yazma | Çalışan oyunu koruyarak geliştirme |
| "Araçlar birbirine benziyor" işi | Bitti: 20 gövde yeniden üretildi, kullanıcı beğendi |

## 1. Depo

- Depo: `https://github.com/LenstedReal/IstanbulSokakYarislari`
- Çalışma dalı: **`istanbulstreet-racing`**. İncelenen commit: `2b9c3d00ddcbbad4fdcfbf31842672d486fc9862`
- `main`: `18511949ff66bc6785af980d6d5e2186d28c28f2` (kararlı 1.3.1). Dokunma.
- Unity projesi: `unity-game`. Unity **6000.3.28f1**, Built-in Render Pipeline.
- Uygulama: Istanbul Street Racing, `com.lenstedreal.istanbulstreetracing`, sürüm 1.3.1, kod 131.
- 546 dosya, yaklaşık 12.500 satır C#. `.keystore`, `.env` gibi gizli dosya bulunmadı.

Çalışma biçimi:

- Depoya yazabiliyorsan yalnız bu dala, normal commit ile yaz.
- Yazamıyorsan kullanıcıya **tek zip ve tek Termux komutu** ver. Betik `~/IstanbulSokakYarislari` klasörünü bulsun, kaydedilmemiş değişiklik varsa dursun, uzak dalı çeksin, yalnız ileri sarma veya birleştirme yapsın, yalnız bu dala göndersin. Kullanıcı bilgisayar değil Android telefon kullanıyor.
- Başlamadan `git fetch` yap. Dal yukarıdaki commit'ten ilerlemişse yeni halini oku.

## 2. Kullanıcının kesin kuralları

- `main` birleştirmesi ve yayın yalnız açık onayla. Force push ve geçmiş yazma yok.
- Silinmemesi gereken hiçbir şeyi silme. Eskiden iyi çalışan özelliği bozma.
- Gerçek araç markası, gerçek model adı, gerçek para birimi ve başka oyunun dosyası yok.
- Her araçta önde ve arkada siyah LENSTEDREAL plaka ve turuncu LR. LR **süs gibi durmaz, havada kalmaz**; ızgaraya veya gövdeye fiziksel olarak oturur.
- ALAZ X1 tasarım referansıdır, gövdesi değişmez.
- Açılış sırası: LR filmi, Made with Unity, başlık kartı, yükleme.
- Bütün ekran oranlarına ve çentiğe sığar. Yazılar çakışmaz.
- Yarışta duraklatma yok. Basılı tutulan kalkış kilidi YEŞİL anında tam kalkar.
- Hareket bulanıklığı düşük kalır.
- Ruhsat bahsi yalnız 1'e 1 bahsin son adımıdır.
- Mod kartlarında insan yok. Rakip adları karışık (yerli ve yabancı).
- Metinler doğal Türkçe olur, yapay zekâ ağzı olmaz. Dört dil birlikte güncellenir: tr, en, de, es.
- Büyük görsel değişimde önce görseli göster, onay al, sonra uygula.
- Stüdyo çizimini oyun ekranı diye sunma. Denenmeyene "çalışıyor" deme. Kalan işi açık yaz.
- Şifre, anahtar ve keystore sohbete veya depoya girmez.

Hedef his ve kalite: **Asphalt Street Storm**. Yandan takip, start gerilimi, vites ritmi, güçlü araç sunumu.

### 2.1 Bu sohbetten çıkan dersler

**Kullanıcıyla çalışma**
- Kısa yazar, hızlı sonuç ister ama hata istemez. Uzun açıklama yerine sonuç, görsel veya çalışan paket ver.
- "Devam" derse plandaki sıradaki işi yap, aynı soruyu tekrar sorma.
- "Paketi ve kodu ver" derse: tek zip, tek Termux komutu, birkaç satır özet.
- Her pakete açık ve sabit ad ver. Telefonda aynı adlı eski dosya varsa yenisi `(1).zip` olarak iner ve komut eskisini kurar; bunu hatırlat.
- Yarım kalan işi `PLAN.md` içine yaz ve açıkça söyle.

**Görselde reddedilenler**
- Kalın, havada duran, kolye gibi LR. Izgara çubuğunun üstünden geçtiği LR. Farın veya kaput çizgisinin üstüne binen LR.
- Balina burun, çamurluktan taşan teker, havada duran far, sarkan spoyler, dalgalı kaput, buğulu veya bembeyaz cam.
- Abartılı turuncu parlama, güçlü bulanıklık, üst üste binen yazılar.

**Beğenilenler**
- Siyah plaka ve turuncu elmas LR, yeni 20 gövde, ALAZ X1. Bunları onaysız değiştirme.

**Teknik tuzaklar**
- Yakın ve uzak modelde teker merkezleri aynı olmalı. `alaz_test.py` bunu yakalar.
- Marka parçaları araç modelinin içinde. `CarBranding` ile ikinci plaka katmanı ekleme.
- Kayıt alanı eklersen `PlayerProfile`, `SaveSystem` sınır kontrolü, önizleme kopyası (`ScreenUpgrade`) ve dört dil dosyası birlikte değişmeli.
- `ShaderRefs` malzemeleri shader GUID'ine bağlı. Shader `.meta` dosyalarını silme veya yeniden üretme.
- Yeni Unity API kullanırsan `ci/UnityStubs` içine ekle, yoksa GitHub kontrolü kırılır.
- Araçları tek tek önden, arkadan, yandan ve LR yakın çekiminden bak. Toplu görselde küçük hatalar kaçıyor.

## 3. Şu an ne var?

**Yarış**
- 100 Hz, Unity'den bağımsız fizik: `Scripts/SharedPhysics/DragPhysicsCore.cs`. Tork eğrisi, 6 vites, ağırlık aktarımı, patinaj, turbo, nitro.
- Kusursuz vites: devrin %86–92'si. Kusursuz kalkış: %66–80.
- Sol düğme sırayla kalkış, fren ve nitro. Sağ düğme gaz ve vites. YEŞİL'den önce çizgiyi geçmek hatalı kalkıştır.
- Modlar: kariyer (15 rakip), 1'e 1 bahis, 4 oyuncu, ruhsat, hızlı, günlük. 400 m ve 800 m.
- Bahis 5.000–600.000 Nakit. Ruhsat için aynı sınıf, en çok 25 PR fark ve en az iki araç gerekir.

**Araçlar**
- 21 araç: S 5, A 8, B 8. Tek kaynak `Scripts/Economy/VehicleCatalog.cs`.
- Yakın model 112–131 bin, uzak model 33–38 bin üçgen (`docs/isy2/stats.csv`, güncel).
- Dosya kimliği ile oyundaki ad farklı olanlar: `pars_400` = KARAKURT 400, `doruk_20t` = SERAP T, `yanki_q` = KARAYEL Q, `ruzgar_s` = LODOS R. **Kimlikleri değiştirme, kayıtlar bozulur.**
- Görseller: `LR-21-v3.jpg` (ön), `LR-21-v3-arka.jpg` (arka). Stüdyo çizimidir.

**Özelleştirme, 10 sekme:** boya, jant, kaliper, aero, süspansiyon, çıkartma ve yeni eklenen cam filmi, koltuk, neon, far rengi.

**Diğer:** 8 parça × 10 seviye + Pro A/B/C, kutular, 30 kademe sezon kartı, lig, günlük ödül, görev, başarım, imzalı yedek kodu, oyuncu adı, titreşim. Tamamen çevrimdışı.

**Dünya:** Boğaz, Taksim, Beyoğlu, Kadıköy. Hepsi 230–280 m'lik tekrar eden parça.

## 4. Depo kontrolünün sonucu

**Geçen kontroller**
- `validate_isy.py`: 215 kontrol, 211 geçti, 0 hata, 4 uyarı.
- `scripts/alaz_test.py`: 21 aracın iki modeli de geçti.
- `scripts/sim/validate_port.py after`: 95 geçti, 0 hata. (`before` eski denge verisidir, orada 2 hata beklenir.)
- 21 kimliğin modeli, uzak modeli ve garaj kartı var. Fazla veya eksik araç dosyası yok.
- Dört dilde 497 metin var, eksik ve boş anahtar yok.

**Bulunan sorunlar ve açıklar**

| Öncelik | Bulgu | Ne yapılmalı |
|---|---|---|
| 1 | Yeni C# kodunun GitHub sonucu bilinmiyor; Unity ve telefonda denenmedi | Önce Actions "Static check" sonucuna bak |
| 1 | `Resources` ve açılış filmi gzip ile yaklaşık 234 MB. Google Play temel modül sınırı 200 MB (sıkıştırılmış indirme) | Çözüm bölüm 4.1'de. En büyük pay dünya: 112 MB |
| 2 | `build.yml` hedefi API 35. Google Play 31 Ağustos 2026'dan beri yeni uygulama ve güncellemede API 36 istiyor | `AndroidApiLevel36` yap ve derlemeyle doğrula |
| 2 | `build.yml` yalnız `main` push'unda, sürüm etiketinde veya elle çalışır | Bu dalı denemek için Cloud Build'de dalı seç ya da Actions'tan elle başlat |
| 2 | `ci/DragChecks`, `ci/FrameChecks` ve `alaz_test.py` otomatik kontrolde çalışmıyor | `check.yml` içine ekle |
| 3 | 44 C# dosyasının `.meta` dosyası yok, `ProjectSettings.asset` yok | İlk Unity açılışında üretilenleri kontrol edip depoya al |
| 3 | Politikalarda adres `contact.derbyarena@proton.me` | Kullanıcıdan bu oyunun e-postasını iste, `Legal.cs` içinde değiştir, `python3 scripts/sitepages_isy.py` çalıştır |
| 3 | Sezon kartı sıfırlanmıyor, etkileşimli eğitim yarışı yok | Oynanış aşamasında yap |
| 3 | EFSANE ligi için `lig_6` rozeti yok, `lig_5` kullanılıyor | Rozet üret |
| 3 | `RaceController.cs` içinde "50 Hz fizik" yazan yorum eski | Yorumu düzelt |

### 4.1 Büyük dosyalar: akıllı davran

Ölçülen durum:

| Bölüm | gzip ile |
|---|---|
| Dünya | 112 MB |
| Araçlar | 54 MB |
| Arayüz görselleri | 47 MB |
| Ses | 17 MB |

**Asıl sebep bulundu:** Dört harita dosyasının içindeki PNG dokuların çoğu birebir aynı. Aynı doku her haritaya ayrı gömülmüş; tekrar eden kısım yaklaşık **71 MB**. Kalite düşürmeden çözüm sırası:

1. Ortak dokuları haritalardan çıkar, tek kopya olarak `Resources/World/Ortak` gibi bir klasöre koy. `GlbLoader` dokuyu adla veya özetle oradan yüklesin. Üreteç (`scripts/worldforge`) de aynı düzende yazsın. Beklenen toplam yaklaşık 163 MB; bu bir hesaptır, AAB üzerinde ölç.
2. Fotoğraf türü, saydam olmayan dokularda PNG yerine yüksek kaliteli JPG dene. `LoadImage` ikisini de okur. Önce ve sonra karesini karşılaştır.
3. Arayüzde 2–4 MB'lık arka planlar var (`loading_bg`, `title_card`, `game_logo`, mod kartları). Unity sıkıştırma ayarını kontrol et.
4. Hâlâ sınıra yakınsa haritaları Play Asset Delivery paketine al. Oyun çevrimdışı çalışmalı; paket kurulumla birlikte gelmeli (install-time).
5. İstanbul yeniden üretilirken **önce bütçe koy**: ortak doku seti en çok 25 MB, harita başına en çok 12 MB, bütün temel modül en çok 180 MB. Aşarsan işi bitirmeden kullanıcıya söyle.

Depo ve gönderme kuralları:

- Depo geçmişi şimdiden yaklaşık 200 MB. GitHub 100 MB üstündeki tek dosyayı reddeder; en büyük dosyamız 35 MB. 50 MB'ı geçirme.
- Her büyük dosya değişikliği geçmişe kalıcı eklenir. Deneme modellerini ve dokuları commit etme; geçici klasörde üret, onaydan sonra **bir kez** commit et.
- Geçmişi küçültmek için force push, filter-repo veya LFS dönüşümü yapma.
- Kullanıcı telefondan yaklaşık 0,9 MB/sn hızla gönderiyor; 100 MB iki dakika sürdü. Değişmeyen dosyayı pakete koyma, `git bundle` ile yalnız yeni commit'leri ver.
- Paketin temel aldığı commit'i `git bundle verify` ile kontrol et. Paketi depo kopyasında dene: ilk kurulum, ikinci çalıştırma, `main` değişmedi, dosya ağacı aynı.
- Sohbete büyük dosya gönderemiyorsan parçalayıp eksik verme. Bunu söyle ve işi küçük commit paketlerine böl.
- 230 MB'lık projeyi baştan zip yapıp verme. Yalnız değişenleri ver.

Eski üretim betikleri (`carforge_isy.py`, `scripts/designs`, `series.py`, `fleet.py`) yeni modelleri ezebilir. **Çalıştırma.**

## 5. Sıradaki işler

### Aşama 1: Derleme temeli
1. Actions sonucunu öğren, kırmızıysa düzelt.
2. Ortak harita dokularını tekilleştir (bölüm 4.1, madde 1) ve hedefi API 36 yap.
3. Bu daldan Android derlemesi al. AAB boyutunu yaz.
4. Telefonda bir tur: açılış, garaj, 10 özelleştirme sekmesi, 400 m yarış, sonuç, kapat-aç. Kullanıcı ekran videosu gönderebilir.

Kabul: Derleme hatasız, kayıt korunuyor, yeni dört özelleştirme telefonda görünüyor, haritaların görünümü aynı, temel modül 200 MB altında.

### Aşama 2: URP
Kullanıcı ayrı deneme sahnesi istemedi: **bütün oyun birlikte geçecek**. Henüz URP kodu yazılmadı. Tek ve geri alınabilir commit dizisi yap.

Unity'nin açık kaynak URP deposundan okunan bilgiler (`Unity-Technologies/Graphics`, `6000.3/staging`, URP 17.3.0):

- `OnRenderImage` ve `OnPreCull` URP'de çalışmaz.
- Eski geçiş yolu `URP_COMPATIBILITY_MODE` tanımına bağlı. `ScriptableRenderPass.RecordRenderGraph` kullan.
- Geçiş `ScriptableRenderer.EnqueuePass` ile eklenir. Kamera rengini okuyan geçişte `requiresIntermediateTexture = true` olmalı.
- `RenderSingleCamera` eski sayılıyor.
- `_WorldSpaceCameraPos`, `camera.transform.position` değerinden gelir. Ayna kameranın konumu da aynalanmalı.
- Işık şiddeti doğrusal okunur (`lightsUseLinearIntensity`). Mesafe azalması `1/d²` ve menzil yumuşatmasıdır, mevcut görünümden farklıdır.
- Nesne başına en çok 8 ek ışık. Yol ve bina parçaları büyük olduğu için lamba kaybı olur; mesh böl veya Forward+ dene ve ölç.
- URP varlık sürümü 13. Editörde `UniversalRenderPipelineAsset.Create(rendererData)` ile üretilebilir.

Yapılacaklar:

1. `Packages/manifest.json` içine `com.unity.render-pipelines.universal` 17.3.0. Asmdef başvuruları: `Unity.RenderPipelines.Universal.Runtime`, `Unity.RenderPipelines.Core.Runtime`.
2. URP varlığı, renderer varlığı ve `ProjectSettings/GraphicsSettings.asset` depoya girsin. Sis kodla açıldığından Exp2 sis varyantı ayıklanmasın.
3. 8 shader'ı HLSL'e çevir: Lit, LitFade, WetRoad, Badge, Unlit, Additive, BlobShadow, PostFX. Özellik adlarını koru (`_Color`, `_MainTex`, `_Metallic`, `_Glossiness`, `_EmissionColor`, `_Clearcoat`, `_TintColor`); C# bu adlara yazıyor.
4. `PostFX.cs`, `PlanarReflection.cs`, `Stage.cs`, `GameSettings.cs` ve `WorldManager.cs` ışıklarını uyarla.
5. Açılış filmi kameranın yakın düzlemine çiziliyor (`ScreensBoot.cs`). Güvenli yol RenderTexture ve RawImage.
6. `validate_isy.py` içindeki "URP yok" kontrolünü çevir. `ci/UnityStubs` içine kullanılan URP türlerini ekle.

Kabul: Aynı garaj ve yarış karesinin önceki ve yeni hali yan yana. Pembe veya siyah malzeme yok. Boya, cam, LR, ıslak yol ve yağmur doğru. Kare hızı düşmüyor.

### Aşama 3: İstanbul
Bugünkü eksikler: Beyoğlu cepheleri düz fotoğraf dokusu, ağaçlar küre gibi, Boğaz'ın karşı kıyısı siyah, uzak nesneler siste kayboluyor.

1. **Beyoğlu:** gerçek 3B cepheler. Girintili pencere, balkon, cumba, içi görünen dükkân, tente, LR tabelaları.
2. **Boğaz:** tepeler, ışıklı evler, köprü, vapur, iskele, su.
3. **Taksim ve Kadıköy.**
4. **Dokular:** asfalt, yama, rögar, yol çizgisi, parke, sıva, taş, kiremit. Tekrar belli olmamalı.
5. Hiçbir bina, ağaç veya seyirci kamerayla araç arasına girmemeli. Yarış kamerası yaklaşık x = 8,4 m, y = 1,45 m konumundan −x yönüne bakar.

Üreteçler `scripts/worldforge` içinde. `GlbLoader` normal haritalarını okumuyor; gerekiyorsa önce onu ekle. Boyut sınırını unutma, dünya dosyaları zaten en büyük pay.

Kabul: Önce Beyoğlu'ndan tek görsel, kullanıcı onayı, sonra diğerleri.

### Aşama 4: Oynanış ve arayüz
Kamera, vites ve nitro hissi, etkileşimli eğitim yarışı, sezon sıfırlama, daha fazla özelleştirme (öneri: jant modeli, plaka stili, egzoz alevi rengi). Eski plaka ve LR denemeleri `docs/isy2/eski-plaka-lr` içinde seçenek olarak duruyor.

### Aşama 5: Test
Düşük, orta ve üst telefonda kare hızı, ısınma, bellek. 16:9, 19.5:9, 20:9 ve tablet. Ayrıntılı kabul testleri `DEVIR.md` bölüm C–F içinde.

### Aşama 6: Sunucu ve yayın (şimdi değil)
Render + MongoDB, Play Games, VIP, reklam, Play Store. Önceki aşamalar bitmeden ve kullanıcı istemeden başlama. Tanıtım videosu kullanıcının göndereceği örneği bekliyor.

## 6. Kod haritası

| Konu | Yer (`unity-game/Assets/_Project/` altında) |
|---|---|
| Açılış ve akış | `Scripts/Game/Core/GameBoot.cs`, `GameFlow.cs` |
| Yarış | `Scripts/Game/Race/RaceController.cs`, `RaceTypes.cs` |
| Fizik ve denge | `Scripts/SharedPhysics/DragPhysicsCore.cs`, `Scripts/Economy/CarTuning.cs` |
| Kamera, dünya, ışık | `Scripts/Game/World/Stage.cs`, `WorldManager.cs` |
| Araç ve malzeme | `CarRig.cs`, `GlbLoader.cs`, `LRMaterials.cs`, `CarBranding.cs` |
| Kayıt | `Scripts/Game/Core/SaveSystem.cs`, `Scripts/Economy/PlayerProfile.cs` |
| Özelleştirme | `Scripts/Game/UI/ScreenUpgrade.cs` (`ScreenCustomize`) |
| Derleme ayarları | `Editor/ProjectSetup.cs`, `BuildScript.cs` |

Araç üretimi: `scripts/govde.py` (gövde), `tasarim21.py` (tasarım tablosu), `kimlik.py` (plaka ve LR), `kart21.py` (garaj kartı), `isin/` (önizleme). GLB düğüm ve malzeme adlarını değiştirme; `LRMaterials` ve `CarRig` ada göre çalışır.

## 7. Testler

```bash
python3 validate_isy.py
python3 scripts/alaz_test.py
python3 scripts/sim/validate_port.py after
dotnet run --project ci/DragChecks/DragChecks.csproj
dotnet run --project ci/FrameChecks/FrameChecks.csproj
for c in UNITY_ANDROID UNITY_IOS UNITY_EDITOR%3BUNITY_ANDROID UNITY_ANDROID%3BDEVELOPMENT_BUILD RELEASE_NONE
do dotnet build ci/IsyCheck.csproj -p:DefineConstants="$c" || exit 1; done
```

Python testleri bu devirde çalıştırıldı. `dotnet` komutları **çalıştırılmadı**, bu ortamda .NET yok.

## 8. İlk cevabın

1. Dalın son commit'ini ve Actions sonucunu yaz. Göremiyorsan kullanıcıdan ekran görüntüsü iste.
2. Bu dosyayla depo arasında fark varsa söyle.
3. Uzun plan yazmadan Aşama 1'e başla.

Her teslimde kısa olarak şunları ver: ne değişti, hangi test geçti, ne denenmedi, commit kimliği. `PLAN.md` dosyasını her aşama sonunda güncelle.
