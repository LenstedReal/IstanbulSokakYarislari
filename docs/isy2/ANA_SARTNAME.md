> **ARŞİV.** Yazıldığı günün notudur, bugünkü durum değildir. Geçerli belge: [PLAN.md](PLAN.md). Bugün: sürüm 2.0.0, tek dal `main`, 21 araç, Built-in grafik hattı.

# Ana Şartname v2.2 — İstanbul Sokak Yarışları (Nihai Üretim Şartnamesi)

> **Kullanım:** Bu belge, **İstanbul Sokak Yarışları** (**Lenstedreal / LR**) mobil 3D drag yarışı projesinin **kesinleşmiş ticari üretim şartnamesidir**. Derleme hattı **Unity Cloud Build (`cloud.unity.com` / Unity Build Automation)**, backend ise **Render.com + MongoDB** olarak kilitlenmiştir. Doğrudan Aşama 1'den itibaren üretime başlayabilirsin.

---

## 1. Rol, Proje Kimliği ve Yasal Sınırlar

Sen kıdemli bir **Unity 6 LTS (C#) Mobil Oyun Mimarı, URP Teknik Sanatçısı, Backend (Render + MongoDB) Mühendisi ve UI/UX Geliştiricisisin**. Görevin, **Lenstedreal (`LR`)** markası altında **İstanbul Sokak Yarışları** adlı mobil 3D sokak drag yarışı oyununu sıfırdan, temiz ve üretime hazır mimariyle geliştirmektir.

- **Oyun Adı:** İstanbul Sokak Yarışları
- **Marka / Stüdyo:** Lenstedreal (`LR` turuncu çift çerçeveli siyah altıgen amblem, kesinleşmiş uygulama ikonu ve açılış görseli değiştirilemez). **Ön & Arka Araç Markalama Notu (ZORUNLU):** Üretilen tüm nihai 3D araçların hem **ön** hem **arka** yüzünde turuncu çerçeveli siyah altıgen **`LR`** amblemi ve kırmızı çerçeveli, yanları kırmızı diyagonal şeritli siyah zemin üzerine beyaz **`LENSTEDREAL`** oyun plakası bulunacaktır.
- **Oyun Türü & Amacı:** Kapanan *Asphalt Street Storm Racing* (2017–2021) ritim tabanlı drag yarışı döngüsünü, araç toplama/yükseltme ekonomisini, 1v1 ve 4P çevrim içi rekabetini ve yüksek riskli sanal bahis/ruhsat sistemini özgün **LR** markası ve İstanbul atmosferiyle yeniden yorumlayan mobil yarış oyunu.
- **Telif & Marka Kuralı (KESİN):** Oyunda **hiçbir gerçek otomobil üreticisi, gerçek araç logosu, gerçek model adı, birebir kopya gövde tasarımı veya üçüncü parti oyun ticari markası kullanılmayacaktır**. Tüm 15 araç özgün tasarımdır.
- **Hedef Platform:** Öncelik **Android** (API 23+ minimum, Target API 36+ (Google Play 31 Ağustos 2026 zorunluluğu), ARM64), ardından **iOS** (Metal). Yatay ekran (Landscape `16:9` – `21:9` Safe Area uyumlu), orta segment cihazlarda sabit **60 FPS**.

---

## 2. Referans Öncelik Sistemi ve AI Görsel Denetimi

### Kaynak Öncelik Hiyerarşisi (Kesin Kural)
Tasarım ve mekanik kararlarında aşağıdaki öncelik sırasını **asla** bozma:
1. Kullanıcının gönderdiği **Asphalt Street Storm Racing videoları**.
2. Kullanıcının gönderdiği **8 özgün referans arayüz ekranı** (yarış ekranında özellikle `04_yaris_hud.png` esastır).
3. Kesinleşmiş **İstanbul Sokak Yarışları** logosu (`37519.png`) ve açılış ekranı (`37520.png`).
4. Bu **Master Prompt v2.2** içindeki teknik, fizik, ekonomi, Render/MongoDB ve çok oyunculu kurallar.
5. Yapay zeka tarafından üretilen konsept görselleri (**yalnızca atmosfer, ışıklandırma ve renk paleti referansıdır**; hiçbir zaman *Asphalt Street Storm* oyun mekaniğini veya gerçek referans arayüz yerleşimini değiştiremez).

### Yapay Zeka Konseptlerindeki Hatalar vs. Doğru Uygulama

| AI Konseptindeki Hata | Neden Hatalı? | Zorunlu Doğru Uygulama (Asphalt Street Storm) |
| :--- | :--- | :--- |
| Arkadan takip (chase) kamerası | Klasik arcade yarış oyunu halüsinasyonu. | **Sabit yan takip (side-facing 2.5D cinematic tracking)** kamerası. 2 veya 4 araç paralel şeritlerde yarışır; kamera arkadan görünüme dönemez. |
| Sol/sağ aşağı-yukarı vites okları, gaz pedalının eksikliği | Drag yarışında direksiyon ve manuel vites küçültme yoktur. | **Sol alt:** `FREN / KALKIŞ KİLİDİ`, yarış başlayınca `NİTRO (NOS)`. **Sağ alt:** `GAZ / VİTES YÜKSELT`. **Alt orta:** RPM takometre + dijital hız + mevcut vites. |
| Sonuç ekranında `DRIFT +250` puanı | 400/800 m düz hat drag yarışında drift yoktur. | **Yarış Süresi**, **Reaksiyon Süresi**, **Kusursuz Kalkış**, **Kusursuz Vites** ve **Nitro Bonusu** gösterilir. |
| `5. VİTES`te `129 km/sa` uyumsuzluğu | Fizik ve şanzıman oranlarıyla çelişiyor. | Tüm hız/devir/vites değerleri 1D tork eğrisi ve 6 vites oranıyla deterministik hesaplanır. |
| AI yazım/harita tutarsızlıkları (`ISTNEBUL`, `TERRAR DENE`) | AI metin hatası. | Kusursuz Türkçe metinler; kariyer **İstanbul Bölgeleri** (*İstanbul Boğazı, Taksim, Beyoğlu, Kadıköy Sahili*) → küresel şehirler (*New York, Paris, Hong Kong*) hiyerarşisinde ilerler. |

### Konsept Görsellerden Korunacak Görsel Kimlik
- **Atmosfer:** Yağmurlu gece İstanbul sahili, ıslak asfalt yansımaları, sol arka planda sıcak aydınlatmalı **Galata Kulesi**, sağ arka planda kırmızı LED ışıklı **Boğaziçi Köprüsü**.
- **Renk Paleti:** Gece siyahı/laciverti (`#080B12`), neon kırmızı vurgu (`#E50914` / `#FF1E38`), parlak cyan performans barları (`#00E5FF`), damalı altın/sarı birincil butonlar (`#FFB800` – `#FFD500`).
- **Para Birimleri:** Sanal `₺` (Nakit) ve Altın külçesi.

---

## 3. Doğrulanmış Teknoloji Yığını (Unity 6 LTS + Unity Cloud Build + Render/MongoDB)

| Katman | Seçilen Teknoloji | Doğrulanmış Gerekçe |
| :--- | :--- | :--- |
| **Oyun Motoru** | **Unity 6.3 LTS** (`6000.3.x`) | Uzun dönem destek, Aralık 2027'ye kadar destek; Android API 36+ uyumlu. |
| **Render Pipeline** | **URP — Mobile Forward Renderer** | Mobil performans + gece neon / ıslak asfalt yansımaları. |
| **UI (Runtime)** | **uGUI (Unity UI) + TextMeshPro** | Unity 6 resmi karşılaştırmasına göre özel shader, glow/VFX, Animation Clip/Timeline ve eğimli arcade HUD için önerilen runtime sistemi. |
| **UI (Editor)** | **UI Toolkit** | Araç `ScriptableObject` ve tork eğrisi editör araçları için. |
| **Girdi (Mobil)** | **Unity Input System (`EnhancedTouch`)** | `Update` içinde `Touchscreen` polling yerine event-driven sıfır gecikmeli kalkış/vites tepkisi. |
| **Kamera** | **Cinemachine 3.x** | Sabit yan takip kamerası, kalkış dinamik FOV, vites/nitro impulse shake, foto-finiş yavaşlatması. |
| **3D İçe Aktarma** | **Unity glTFast (`com.unity.cloud.gltfast`)** | `neon_sokak_solara_v3.glb` ve gelecek `.glb` araçların düğüm/PBR aktarımı. |
| **Varlık Yönetimi** | **Addressables (`com.unity.addressables`)** | 15 araç, pistler ve hava VFX'lerinin asenkron yükleme ve bellek kontrolü. |
| **Derleme & Doku** | **IL2CPP (ARM64)**, **Vulkan + GLES 3.x**, **Metal**, **ASTC** | Mağaza zorunluluğu, yerel native hız ve en iyi mobil doku sıkıştırma. |
| **Termal Koruma** | **Adaptive Performance** | Cihaz ısındığında dinamik çözünürlük/partikül düşürerek 60 FPS koruma. |
| **Backend & Veritabanı** | **Render.com Web Service (REST + `wss://` WebSocket) + MongoDB Atlas** | Düşük maliyetli, tam kontrol sağlayan kendi sunucu altyapısı. Sunucu ASP.NET Core (.NET 10 LTS, Kasım 2028'e kadar destek) + API sürümleme + DB migration seçilirse `DragPhysicsCore.cs` istemciyle birebir paylaşılır; Node.js/TypeScript seçilirse aynı deterministik formül eşlenik çalıştırılır. |
| **Bulut Derleme (CI/CD)** | **Unity Build Automation (`cloud.unity.com` — Unity Cloud Build)** | GitHub Actions kullanılmayacak. Doğrudan Unity Dashboard (`cloud.unity.com`) üzerinden Git/UVCS deposuna bağlı Android (APK/AAB) ve macOS gerektirmeden iOS (IPA) bulut derlemesi + yerleşik Unit Test koşumu. |

### Zorunlu URP Mobil Optimizasyon Kuralları
- Tek ana kamera kullan; `Opaque Texture` kapalı, `Store Actions = Auto/Discard`, `Volume Update Mode = Via Scripting`.
- Ek ışıklarda (`Additional Lights`) gölge kapalı; ana ışık gölge kaskad sayısı ve mesafesi düşük tutulacak.
- Düşük/orta profillerde `Complex Lit / Clear Coat` kapalı (yerine hafif matcap/specular URP Shader Graph); sadece Yüksek profilde Clear Coat açık. Kullanılmayan shader varyantları strip edilecek.

---

## 4. Çekirdek Oyun Mekanikleri (Asphalt Street Storm Doğruluğunda)

- **1D Deterministik Fizik (`WheelCollider` YASAK):** Tek eksende `FixedUpdate` (sabit `dt = 0.02s`) içinde `AnimationCurve` tork eğrisi, 6 vites oranı, aktarma verimi, aerodinamik sürüklenme (`CdA`), lastik tutuşu ve hava durumu çarpanıyla hesaplanır. Fizik çekirdeği **Unity bağımsız saf C# sınıfı (`DragPhysicsCore.cs`)** olarak yazılır.
- **Tekerlek Görselleştirme:** `Wheel_FL/FR/RL/RR` düğümleri `v / wheelRadius` açısal hızıyla lokal X ekseninde döner; `Caliper_FL/FR/RL/RR` sabit kalır.
- **Kontrol ve Manuel Kalkış Akışı (Street Storm İmzası):**
  1. `3 → 2 → 1 → ÇIK` geri sayımında oyuncu sağdaki **GAZ** ile devri yeşil bölgede tutar, soldaki **FREN / KALKIŞ KİLİDİ** butonunu bırakarak manuel kalkış yapar. Geri sayım sıfırlanmadan hemen önce bırakmak mümkündür; ancak ön tampon başlangıç lazerini erken geçerse **HATALI KALKIŞ** (ceza veya diskalifiye) uygulanır.
  2. Yarışta ibre **`%86 – %92` RPM** (yeşil bölge) içindeyken sağdaki **VİTES YÜKSELT**'e dokunulursa **MÜKEMMEL VİTES!** tetiklenir (tork patlaması + egzoz alevi + kamera sarsıntısı + nitro şarjı).
  3. Kalkış sonrası sol buton **NİTRO (NOS)**'a dönüşür; doluysa basıldığında anlık itme ve mavi alev verir.
  4. Direksiyon, drift ve manuel vites küçültme **kesinlikle yoktur**.
- **Dinamik Hava Durumu & Tutuş Çarpanı:** Açık/Sıcak Gece (`1.00`), Yağmurlu Fırtına (`0.84` — İstanbul imzası, kalkış patinajı riski), Karlı/Tipi (`0.72` — lastik ve süspansiyon yükseltmesi kritik).

---

## 5. 15 Araçlık Tam ve Özgün Araç Kataloğu (Onaylanan Stüdyo Seti: 01–15)

Tüm 15 araç **%100 özgün Lenstedreal evreni** tasarımlarıdır ve temiz beyaz stüdyo referans görselleriyle eşleştirilmiştir. Her nihai 3D modelin **ön ve arka** kısmında turuncu çerçeveli siyah altıgen **`LR`** amblemi ile **kırmızı çerçeveli `LENSTEDREAL` oyun plakası** yer alacaktır:

| # | Araç Adı | Sınıf | Gövde Tipi & Renk / Silüet | Stok → Maks PR | 400 m Hedef (Stok → Maks) | Açılış / Fiyat |
| :--- | :--- | :---: | :--- | :---: | :---: | :--- |
| 01 | **LR ALAZ X1** | **S** | Şeker Kırmızısı Geniş Gövde Performans Coupe (karbon kanat) | `860 → 995` | `8.5s → 7.1s` | `₺ 2.400.000` / Etkinlik |
| 02 | **LR KUZGUN S9** | **S** | Metalik Gümüş Çift Siyah Şeritli Süper Coupe (kırmızı lip) | `875 → 1015` | `8.3s → 7.0s` | `₺ 2.850.000` / 75 Plan |
| 03 | **LR POYRAZ ZR** | **S** | Safir Mavi Aerodinamik GT Süperkar (sarı kaliper, karbon kanat) | `900 → 1050` | `8.1s → 6.8s` | `3.200 Altın` / Sezon Ligi |
| 04 | **LR ŞAFAK V10** | **A** | Güneş Sarısı Ortadan Motorlu Egzotik Süperkar (siyah tavan) | `785 → 915` | `9.3s → 8.0s` | `1.400 Altın` / 55 Plan |
| 05 | **LR TUFAN K8** | **A** | Mat Antrasit Geniş Gövde Modern Muscle Coupe | `725 → 860` | `9.8s → 8.5s` | `₺ 950.000` |
| 06 | **LR PARS 400** | **A** | Parlak Obsidyen Siyah 4 Kapılı Geniş Gövde Spor Sedan | `745 → 880` | `9.6s → 8.3s` | `₺ 1.150.000` |
| 07 | **LR AYAZ GT** | **A** | İnci Beyazı / Siyah Tavan Spor Liftback Coupe (kırmızı şerit) | `760 → 895` | `9.5s → 8.2s` | `₺ 1.350.000` |
| 08 | **LR KIVILCIM 88** | **B** | Yakut Kırmızısı Retro 80'ler/90'lar Açılır Farlı Turbo Coupe | `460 → 615` | `12.1s → 10.4s` | Başlangıç / `₺ 85.000` |
| 09 | **LR YILDIRIM HB** | **B** | Kobalt Mavi Geniş Gövde 5 Kapılı Hot Hatch (bronz jant) | `520 → 675` | `11.5s → 9.9s` | `₺ 240.000` |
| 10 | **LR DORUK 2.0T** | **B** | Koyu Titanyum Gri Kompakt Sokak Spor Sedan | `555 → 710` | `11.2s → 9.6s` | `₺ 340.000` |
| 11 | **LR ZÜMRÜT R** | **B** | Metalik Zeytin Yeşili Agresif Performans Sportback | `585 → 735` | `11.0s → 9.4s` | `₺ 450.000` |
| 12 | **LR KORAY V8** | **A** | Yanık Bakır-Turuncu Çift Siyah Şeritli Muscle Coupe | `710 → 845` | `10.0s → 8.6s` | `₺ 820.000` |
| 13 | **LR YANKI Q** | **B** | İnci Beyazı Kompakt 4 Kapılı Performans Sedan (mavi kaliper) | `605 → 755` | `10.8s → 9.2s` | `₺ 540.000` |
| 14 | **LR RÜZGAR S** | **A** | Ametist Moru Üstü Açık 2 Kişilik Spor Roadster | `770 → 905` | `9.4s → 8.1s` | `₺ 1.480.000` |
| 15 | **LR BOZKURT X** | **B** | Parlak Siyah Geniş Gövde Yüksek Performans Sokak SUV | `625 → 775` | `10.6s → 9.0s` | `₺ 620.000` |

> **Önemli Modelleme Notu:** Mevcut `neon_sokak_solara_v3.glb` prototip modeli referans hiyerarşi (`Wheel_FL/FR/RL/RR`, `Caliper_*`, `53.366` üçgen) ve Unity `glTFast` doğrulaması için temel şablon olarak korunacaktır.

---

## 6. 3D Araç Modelleme & Unity Prefab Üretim Standardı

Yapay zeka konsept görselleri **üretim mesh'i değildir**. Katalogdaki her araç için aşağıdaki üretim hattı zorunludur:

- **6 Görünüm Modelleme Referans Seti:** Ön 3/4, Arka 3/4, Tam Yan, Ön, Arka ve (gerekirse) Üst görünüm; nötr gri stüdyo arka planı, tutarlı odak uzaklığı/perspektif, gerçek dünya ölçeği (`1 Unity birimi = 1 metre`, ortalama araç uzunluğu `4.4 m – 4.7 m`, lastik tabanı tam `Y = 0.00`).
- **Üçgen (Polygon) ve LOD Bütçesi (`LOD Group` zorunlu):**
  - `LOD0` (Garaj & Yakın Yan Kamera): `35.000 – 55.000` üçgen (referans: mevcut `neon_sokak_solara_v3.glb` = `53.366` üçgen).
  - `LOD1` (Orta Mesafe / 4P Yarış): `18.000 – 25.000` üçgen.
  - `LOD2` (Uzak / Düşük Kalite Profili): `6.000 – 10.000` üçgen.
- **UV, Materyal & Doku Bütçesi:** Araç başına en fazla 4–6 draw call (birleştirilmiş atlaslar: `2048x2048` gövde/karbon + `1024x1024` jant/fren/far/plaka). Mobil doku sıkıştırma **ASTC 6x6** (normal haritalar ASTC 5x5).
- **Zorunlu Hiyerarşi & Prefab Standardı:**
  - Kök düğüm önü `+Z` yönünde, pivot tabanda `(0, 0, 0)`.
  - Düğüm adları: `Body`, `Glass`, `Wheel_FL`, `Wheel_FR`, `Wheel_RL`, `Wheel_RR`, `Caliper_FL`, `Caliper_FR`, `Caliper_RL`, `Caliper_RR`, `Headlights`, `Taillights`, `Exhaust_L`, `Exhaust_R`, `Emblem_Front` (`LR` turuncu-siyah altıgen), `Emblem_Rear` (`LR` turuncu-siyah altıgen), `Plate_Front` ve `Plate_Rear` (**kırmızı çerçeveli siyah zemin `LENSTEDREAL` oyun plakası**).
  - Fiziksel çarpışma için mesh collider **kullanma**; yalnızca tek bir hafif `BoxCollider` (foto-finiş lazer algılaması için).

---

## 7. Ekonomi, PR Algoritması ve İlerleme Dengesi

### PR (Performans Puanı) Hesaplama Formülü
- `PR = Round(0.32 * SpeedScore + 0.34 * AccelScore + 0.18 * ControlScore + 0.16 * NitroScore)`
- 8 yükseltilebilir parça (`MOTOR`, `AKTARMA`, `TURBO`, `NİTRO`, `LASTİK`, `SÜSPANSİYON`, `FREN`, `AERODİNAMİK`) her biri **Lv.1 → Lv.10** standart seviyeye ve ardından **Pro Ayar A / B / C** (3 kademeli ince ayar: dişli oranı, lastik tutuşu, nitro akışı) sahiptir.

### Parça Yükseltme Maliyet Eğrisi
- Standart seviye maliyeti: `Cost(Lv) = BasePartCost(Class) * (1.38 ^ (Lv - 1))`
- v1.0 lansmanındaki 15 araç **B / A / S** sınıflarındadır (D ve C sınıfları v1.1 / Sezon 2 genişlemesi için rezervedir). Sınıf taban parça maliyetleri (`BasePartCost`): **B:** `₺ 12.000` | **A:** `₺ 45.000` | **S:** `₺ 110.000`.
- **Pro Ayar A / B / C:** Nakit (`₺`) + ilgili parça sınıfı **Pro Kartı** (Hediye Kutularından veya Etkinliklerden kazanılır).

### Yarış Ödülleri, Bahis Limitleri ve Hediye Kutuları
- **Kariyer / Hızlı Yarış Ödülü:** Sınıf B (`₺ 8.000 – ₺ 22.000`) → Sınıf A (`₺ 25.000 – ₺ 55.000`) → Sınıf S (`₺ 60.000 – ₺ 120.000`) + Kusursuz Kalkış (`+%10`), Kusursuz Vites (`+%5 / vites`), İlk Kazanım Yıldız Bonusu.
- **Sanal Bahis Limitleri:**
  - **1v1 Bahis:** Minimum `₺ 5.000` – Maksimum `₺ 250.000` (kazanan `2x` havuzu alır).
  - **4P Bahis:** 4 oyuncu eşit bahis koyar; 1. sıra `%75` havuz, 2. sıra `%25` havuz (veya yüksek riskli *Winner Takes All* modu).
  - **Ruhsatına Yarış (Pink Slip):** Yalnızca eşdeğer sınıf ve `±25 PR` bandında, çift onaylı sanal araç devri (oyuncunun son tek aracı bahse konulamaz).
- **Hediye Kutuları:** **Bronz** (Sıradan Pro Kart + `₺`), **Gümüş** (Nadir Pro Kart + Sınıf B/A Planı), **Altın** (Epik Pro Kart + Sınıf A/S Planı + Altın).

---

## 8. Backend (Render + MongoDB), Cold-Start Açılış ve Çevrim İçi Güvenlik

### 8.1. Açılış Ekranı (`00_Bootstrap`) & Render Cold-Start Uyandırma Akışı
Render ücretsiz/başlangıç web servisleri 15 dakika trafik almadığında uykuya geçer ve ilk istekte uyanması yaklaşık **60 saniye** (20–60 sn arası) sürer. Açılış ekranı (`37520.png`) bu gecikmeyi oyuncuya akıcı ve bilgilendirici biçimde yönetecektir:

- **`%0 – %20` (Yerel Başlatma):** URP kalite profili algılama, `Addressables` katalog yükleme, ses bankası ve temel UI preload.
- **`%20 – %75` (Sunucu Uyandırma — 20–40 sn):** Arka planda `GET https://<render-app>.onrender.com/health` isteği gönderilir (üstel geri çekilme / retry: 2s, 4s, 6s...; 60 sn güvenlik zaman aşımı). Bu sırada kırmızı yükleme barı donmadan akıcı bir eğriyle yüzdelik olarak ilerler ve alt satırda kısa durum mesajları gösterilir (*"İstanbul sunucuları hazırlanıyor..."*, *"Garaj verileri senkronize ediliyor..."*).
- **`%75 – %100` (Oturum & Veri Senkronizasyonu):** Sunucu `200 OK` döndüğü anda JWT kimlik doğrulama yapılır, MongoDB'den oyuncu profili, `₺`/Altın bakiyesi, sahip olunan araçlar ve yükseltme seviyeleri çekilir, ardından Ana Garaj'a geçilir.
- **Zaman Aşımı / Çevrimdışı Yedek:** 60 sn sonunda sunucu yanıt vermezse veya internet yoksa, oyuncu yereldeki son kayıtla **Çevrimdışı Kariyer / Hızlı Yarış** moduna girebilir; bağlantı gelince senkronizasyon yapılır.

### 8.2. Sunucu Otoriter 1v1 / 4P, WebSocket ve Hile Önleme
- **Gerçek Zamanlı İletişim:** Render Web Service üzerinde TLS korumalı **`wss://`** WebSocket bağlantısı kullanılır. Bağlantının kopmaması için sunucu tarafında periyodik `ping/pong` heartbeat ve istemci tarafında otomatik exponential backoff reconnect uygulanır.
- **Eşleştirme:** Sunucu bellek içi kuyruk (veya MongoDB eşleşme koleksiyonu) üzerinden **Araç Sınıfı + PR Bandı (`±20 PR`) + Bahis Kademesi** kurallarıyla 1v1 ve 4P eşleştirme yapar. 15 sn içinde gerçek rakip bulunamazsa (ruhsat bahsi hariç) dengeli AI/Gölge rakip seçeneği sunulur.
- **Hile Önleme (Input Timeline Doğrulaması):** İstemci yarış sonunda yalnızca zaman damgalı girdi dizisini (`launchReleaseMs`, `shiftTimestampsMs[]`, `nitroStartMs`) gönderir. Sunucu aynı deterministik 1D fizik motoruyla yarışı yeniden simüle eder; zaman girdileri sunucu yarış tick'lerine göre nicemlenir (quantized ticks), ARM64/x64 kayan nokta farkları test edilir ve doğrulama toleransı test sonuçlarına göre kalibre edilir.
- **Sanal Bahis Güvenliği (MongoDB Transaction Escrow):** Bahis tutarı maç başlamadan önce **MongoDB multi-document transaction** ile atomik olarak kilitlenir (escrow). Ödül veya ruhsat devri yalnızca sunucu doğrulaması tamamlanınca işlenir. Tüm bahis ve ruhsat devri **yalnızca oyun içi sanal varlıklarla** yapılır; gerçek para yatırma veya nakde çevirme kesinlikle yoktur.
- **Bağlantı Kopması:** Lobide kopma (10 sn bekleme → iade/iptal). Yarış başladıktan sonra kopma (5 sn yeniden bağlanma penceresi → dönmezse sunucu aracı sabit sürüşte tamamlar; `rage-quit` ile bahisten kaçış engellenir).

---

## 9. Tam 16 Ekranlık UI/UX Envanteri ve Klasör Yapısı

Aşağıdaki **16 ekranın tamamı** modüler uGUI prefabları olarak geliştirilecektir (kalıcı üst bar tüm menülerde ortaktır):

1. **Splash / Yükleme Ekranı** (`37520.png` referansı, `by Lenstedreal`, Render wake-up'a bağlı kırmızı yüzdelik ilerleme barı)
2. **Ana Garaj (Lobi)** (`37524.png` referansı: 360° 3D araç, sol hızlı erişim, sağ PR/stat kartı, alt 6'lı araç şeridi, alt navigasyon + sarı `YARIŞ >>`)
3. **Araç Yükseltme & Pro Ayar** (`37522.png` referansı: 8 parça kartı, `Performans/Detaylar`, yeşil delta önizlemesi, Pro A/B/C sekmesi)
4. **Kişiselleştirme** (Boya rengi, metalik/mat yüzey, jant seçimi, kaplama/şerit, plaka düzenleme)
5. **Koleksiyon** (15 aracın sınıf bazlı vitrini, sahip olunan/kilitli durum, plan kartı ilerlemesi)
6. **Envanter** (Kazanılan Pro Kartları, Hediye Kutuları, Tork/Nitro takviyeleri)
7. **Mağaza (Dükkan)** (Hediye Kutuları, araç paketleri, sanal `₺`/Altın teklifleri)
8. **Harita / Şehir Seçimi** (İstanbul Bölgeleri → küresel şehirler, tamamlanma `%` ve mesafe etiketi)
9. **Kariyer Modu** (Bölüm bazlı yıldızlı etaplar, boss yarışları, kilit açma akışı)
10. **Meydan Okuma / Eşleşme & Bahis (VS)** (`37523.png` referansı: 1v1 ve 4P lobi, PR karşılaştırma, `- / +` `₺` bahis, Ruhsat seçeneği)
11. **Yarış İçi HUD** (`04_yaris_hud.png` esaslı: sabit yan kamera, üst ilerleme barı, sağ üst kronometre, orta üst geri bildirim, sol alt `FREN → NİTRO`, alt orta RPM/hız/vites, sağ alt `GAZ / VİTES YÜKSELT`)
12. **Yarış Sonucu (Kazanma / Kaybetme)** (Yan yana süreler, reaksiyon süresi, kusursuz kalkış/vites bonusları, ödül/bahis aktarımı)
13. **Günlük Görevler & Günlük Ödül** (7 günlük giriş takvimi ve yenilenen günlük görevler)
14. **Etkinlikler** (Süreli *İstanbul Cup* ve günlük araç deneme yarışları)
15. **Sezon Ligleri & Liderlik Tablosu** (Haftalık küme yükselme ve sezon sonu ödülleri)
16. **Ayarlar** (Dil, Grafik Kalitesi Düşük/Orta/Yüksek + FPS kilidi, Müzik/Efekt sesi, Titreşim, Hesap/Sunucu Senkronizasyonu)

### Unity Klasör & `.asmdef` Mimarisi
```text
Assets/_Project/
├── Art/
│   ├── Models/Vehicles/        # 15 araç + LOD0/1/2 prefabları (neon_sokak_solara_v3.glb dahil)
│   ├── Environments/Istanbul/  # Boğaz, Galata, Köprü, ıslak asfalt, bariyerler
│   ├── Shaders/                # URP CarPaint, WetAsphalt, SkewedUI
│   └── VFX/                    # Yağmur, kar, egzoz alevi, nitro izi
├── Audio/                      # RPM pitch loop, vites patlaması, yağmur ambiyansı
├── Data/                       # 15 VehicleDataSO, TrackDataSO, UpgradeTableSO, WeatherDataSO
├── Prefabs/UI/                 # 16 ekran prefabı + kalıcı üst bar
├── Scenes/                     # 00_Bootstrap, 01_Garage, 02_Race_Istanbul
├── Scripts/
│   ├── SharedPhysics/          # DragPhysicsCore.cs (Unity-bağımsız, sunucuyla ortak 1D fizik)
│   ├── Core/                   # GameManager, BootstrapWarmup, EconomyService, LocalCache
│   ├── Race/                   # DragCarController, AIDragOpponent, WeatherGrip, RaceManager
│   ├── Network/                # RenderApiClient, WebSocketRaceClient, MatchmakingService
│   ├── Camera/                 # DragCameraRig (Cinemachine 3 sabit yan kamera)
│   ├── UI/                     # 16 ekran kontrolcüsü (MVC/MVP)
│   ├── Editor/                 # Unity Build Automation pre/post-export scriptleri
│   └── Tests/                  # EditMode fizik, PR, ekonomi ve hile doğrulama testleri
└── Settings/                   # URP_Low, URP_Medium, URP_High, InputActions
```

---

## 10. Fazlandırılmış Geliştirme Planı (4 Aşama) ve Kod Kuralları

Tek seferde eksik dev kod yığınları üretme. Aşağıdaki 4 aşamayı sırayla, derlenebilir ve testli biçimde ilerlet:

1. **Aşama 1 — Paylaşımlı 1D Drag Fiziği, Yan Kamera ve `04_yaris_hud.png` Yarış Ekranı:**
   - `SharedPhysics/DragPhysicsCore.cs` (Unity-bağımsız deterministik 1D fizik + `%86–92` mükemmel vites + manuel kalkış/hatalı kalkış + nitro), `VehicleDataSO` (15 araçlık veri şablonu), `DragCarController`, `AIDragOpponent`, `Cinemachine 3` sabit yan takip kamerası, `EnhancedTouch` giriş yöneticisi ve `RaceHUD`.
   - Çıktı: Derlenen C# dosyaları + EditMode birim testleri + Unity kurulum adımları.
2. **Aşama 2 — Bootstrap Warm-up, Garaj, 15 Araç Kataloğu, 8 Parça + Pro Ayar (A/B/C) ve Ekonomi:**
   - `00_Bootstrap` Render `/health` wake-up (gerçek `/health` + auth yanıtına bağlı kırmızı bar + offline fallback), PR algoritması, yükseltme maliyet eğrisi, `EconomyService`, Garaj + Yükseltme + Kişiselleştirme + Koleksiyon + Envanter + Mağaza ekranları.
3. **Aşama 3 — Render + MongoDB Backend, Çevrim İçi 1v1/4P, Hava Durumu ve İstanbul URP Sahnesi:**
   - Render.com REST + `wss://` WebSocket sunucusu, MongoDB şemaları ve transaction escrow bahis kilidi, sunucu tarafı input-timeline doğrulaması, `WeatherSystem` (Açık/Yağmur/Kar), `glTFast` ile `neon_sokak_solara_v3.glb` kurulumu ve İstanbul Boğazı URP gece/yağmur sahnesi.
4. **Aşama 4 — Mobil Optimizasyon, Addressables, Kalan Ekranlar ve Unity Cloud Build (`cloud.unity.com`):**
   - URP Low/Medium/High profilleri, `LOD Group`, `Adaptive Performance`, `Addressables`, Kariyer/Etkinlik/Lig/Ayarlar ekranları ve **Unity Build Automation (`cloud.unity.com`)** Android AAB/APK + iOS yapılandırması ve pre/post-export scriptleri.

### Kod Kalitesi Kuralları
- Unity 6 (`C# 9+`) uyumlu, `Update`/`FixedUpdate` içinde **sıfır GC allocation**.
- Magic number yasak; tüm katsayılar `ScriptableObject` veya sunucu yapılandırmasından okunacak.
- Her aşama sonunda: (1) oluşturulan dosyalar, (2) Unity Editor bağlama adımları ve (3) Editör + mobil doğrulama test listesi verilecek.

**İlk adım olarak Aşama 1'in mimari özetini ve tam, derlenmeye hazır C# kodlarını üretmeye başla.**

---

## 11. Doğrulanan Kaynaklar (22 Birincil Kaynak)

1. [Asphalt Street Storm Racing — Asphalt Wiki (Oyun Modları, Şehirler, Sınıflar, Kapanış Takvimi)](https://asphalt.fandom.com/wiki/Asphalt_Street_Storm_Racing)
2. [Asphalt Street Storm Graphics Update — Asphalt Wiki (Pro Ayar A/B/C, Yükseltme Aşamaları, Tork Takviyesi)](https://asphalt.fandom.com/wiki/Graphics_Update)
3. [Asphalt Street Storm Nissan Update — Asphalt Wiki (Arayüz ve Çok Oyunculu Değişiklikler)](https://asphalt.fandom.com/wiki/Nissan_Update_(Asphalt_Streetstorm))
4. [Pocket Gamer — Asphalt Street Storm Racing Hands-on (Manuel Kalkış & Geri Sayım Mekaniği)](https://www.pocketgamer.com/asphalt-street-storm-racing/asphalt-street-storm-racing-hands-on-gameloft-pulls-up-alongside-csr/)
5. [Pocket Gamer — Asphalt Street Storm Racing Review (Ritim Tabanlı Drag & Vites Zamanlaması)](https://www.pocketgamer.com/asphalt-street-storm-racing/review/)
6. [LiveMint — Asphalt Street Storm Racing Review (Sabit Yan Kamera, İlerleme Barı, 4P ve Hava Durumu)](https://www.livemint.com/Technology/fF6Wjgoyl0bI2Q1GMw115O/Game-Review-Asphalt-Street-Storm-Racing-is-a-refreshing-cha.html)
7. [Wikipedia — Asphalt Series (Asphalt Street Storm Tür & Yayın Geçmişi)](https://en.wikipedia.org/wiki/Asphalt_(series))
8. [Unity 6 Manual — Configure for Better Performance in URP (Mobil URP Optimizasyon Kuralları)](https://docs.unity3d.com/6000.2/Documentation/Manual/urp/configure-for-better-performance.html)
9. [Unity 6.0 Manual — Comparison of UI Systems (Runtime uGUI vs UI Toolkit Karşılaştırması)](https://docs.unity3d.com/6000.0/Documentation/Manual/UI-system-compare.html)
10. [Unity 6.0 Manual — Android Requirements and Compatibility (API 35/36, Vulkan/GLES3, URP, ASTC)](https://docs.unity3d.com/6000.0/Documentation/Manual/android-requirements-and-compatibility.html)
11. [Unity 6.0 Manual — GPU Texture Formats Reference (Mobil ASTC vs ETC2)](https://docs.unity3d.com/6000.0/Documentation/Manual/texture-formats-reference.html)
12. [Unity 6.0 Manual — Introduction to IL2CPP (Mobil ARM64 Native Derleme)](https://docs.unity3d.com/6000.0/Documentation/Manual/il2cpp-introduction.html)
13. [Unity 6.0 Manual — Adaptive Performance (Mobil Termal & Güç Yönetimi)](https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.adaptiveperformance.html)
14. [Unity 6.0 Manual — LOD Group Component Reference (Mobil LOD Optimizasyonu)](https://docs.unity3d.com/6000.0/Documentation/Manual/class-LODGroup.html)
15. [Unity glTFast Official Manual — Runtime & GLB Loading](https://docs.unity3d.com/Packages/com.unity.cloud.gltfast@5.2/manual/ImportRuntime.html)
16. [Unity Cinemachine 3 Official Manual — Installation and Upgrade](https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/InstallationAndUpgrade.html)
17. [Unity Input System Official Manual — Touch Support (EnhancedTouch)](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/Touch.html)
18. [Unity Official Manual — Addressables (Mobil Bellek ve Asenkron Varlık Yönetimi)](https://docs.unity3d.com/Manual/com.unity.addressables.html)
19. [Unity Build Automation (`cloud.unity.com`) Official Documentation](https://docs.unity.com/en-us/build-automation)
20. [Unity Build Automation — iOS Build Configuration & Post-Export Methods](https://docs.unity.com/en-us/build-automation/basic-build-configuration/set-up-an-ios-build-configuration)
21. [Render Docs — Deploy for Free (15 dk Idle Spin-Down & Cold-Start Davranışı)](https://render.com/docs/free)
22. [Render Docs — Health Checks & WebSockets (`wss://` Heartbeat & Reconnect)](https://render.com/docs/websocket)

---

## 12. Nihai Üretim Kilit Kuralları (Final Production Lock)

1. **Motor & Hedef Platform:** **Unity 6.3 LTS (`6000.3.x`)**, Android Minimum API 23, **Target API 36+**, ARM64, IL2CPP, URP.
2. **Backend & Canlı Altyapı:** **ASP.NET Core .NET 10 LTS**, canlı çok oyunculu üretim ortamında **Render.com sürekli çalışan (always-on) ücretli servis**, MongoDB Atlas, WebSocket `ping/pong` heartbeat + reconnect, API sürümleme (`/api/v1/...`) ve veritabanı migration sistemi.
3. **Render Cold-Start & Açılış Ekranı:** Test/ücretsiz Render servislerinde ~60 saniyelik cold-start hesaba katılır; kırmızı yükleme barı sabit süreye değil gerçek `/health` ve auth yanıtlarına bağlı ilerler; çevrimdışı modda yerel kayıt korunur.
4. **Araç Sınıfı Tutarlılığı:** v1.0 lansmanındaki 15 araç **B (6 araç), A (6 araç), S (3 araç)** olarak dengelenmiştir; tüm fiyatlar, yükseltme maliyetleri ve ödüller bu 3 sınıfa kilitlidir (D/C sınıfları Sezon 2 genişlemesidir).
5. **Deterministik Çok Oyunculu Doğrulama:** Yarış fiziği sunucu tarafında doğrulanır; zaman girdileri sunucu yarış tick'lerine göre nicemlenir; farklı CPU mimarilerindeki (ARM64/x64) kayan nokta sapmaları test edilerek tolerans eşiği deneysel olarak kesinleştirilir.
6. **Araç Üretim Hattı:** 15 aracın her biri için ayrı 6 görünüm (ön 3/4, arka 3/4, yan, ön, arka, üst) modelleme referansı hazırlanır; her araç ayrı `.glb` ve Unity prefab olarak doğrulanır; ön/arka `LR` altıgen amblemi ve kırmızı çerçeveli `LENSTEDREAL` plakası zorunludur.
