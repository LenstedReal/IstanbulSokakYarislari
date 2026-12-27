# Istanbul Street Racing 2.0: durum ve plan (27 Aralık 2026)

Hedef: Asphalt Street Storm hissine yaklaşan, çevrimdışı, yapay zekâya karşı mobil gece drag yarışı. Unity 6000.3.28f1.

> Geçerli tek durum belgesi budur. `ANA_SARTNAME`, `DEVIR`, `DEVIR_2`, `DEVIR_3` ve `ARAC_PLANI` arşivdir.

## Kurallar
- Tek dal `main`. Birleştirme ve yayın yalnız kullanıcı onayıyla. Force push ve geçmiş yazma yok (tek istisna: 27 Aralık 2026 ad temizliği, kullanıcı isteğiyle).
- Gerçek araç markası ve gerçek para birimi yok. Para "Nakit", premium "Altın". Ruhsat yalnız 1'e 1 bahsin son adımı.
- Her araçta siyah LENSTEDREAL plaka ve turuncu LR. LR havada durmaz, yüzeye oturur. ALAZ X1 gövdesi değişmez.
- Stüdyo çizimi oyun ekranı diye sunulmaz. Doğrulanmayan şeye "çalışıyor" denmez. Kalan iş açıkça yazılır.
- Yarışta durdurma yok. Basılı kalkış yeşilde tam başlar. Çentikli ekranlara sığar. Eski iyi özellikler bozulmaz.
- Anahtar, parola ve keystore depoya girmez.

## Ana şartname ile fark
`ANA_SARTNAME.md` altıgen LR ve kırmızı çerçeveli plaka ister. Kullanıcı 26 Aralık 2026'da görsel üzerinden **siyah plaka ve turuncu elmas LR**'yi seçti; geçerli olan budur. Şartnamedeki 15 araç artık 21'dir. Grafik hattı Built-in kalır (kullanıcı onayı, 27 Aralık 2026).

## Biten
- 20 araç gövdesi yeniden (kabuk, oyma, kimlik), 21 araçta yeni plaka ve LR, garaj kartları.
- Kalkış ve tepki, rakip dengesi, parça etkileri, kutu ekonomisi, imzalı yedek kodu, oyuncu adı, önizlemeli özelleştirme.
- Özelleştirme 11 sekme: boya, jant, kaliper, aero, süspansiyon, çıkartma, cam filmi, koltuk, neon, far rengi, boya yüzeyi.

## Sıradaki
1. **Test**: GitHub Actions yeşil, Cloud Build, telefonda tam tur, ışık, ses, ısınma ve kare hızı.
2. **E-posta**: bu oyunun kendi iletişim adresi (kullanıcı sonra verecek).
3. **Sunucu ve yayın** (kullanıcı isteyince): çevrimiçi yarış, VIP, reklam, Play Store.

## Doğrulanmadı
C# derlemesi yalnız GitHub Actions ve Cloud Build'de görülür. Unity Editor ve telefonda henüz denenmedi. Oyun için iletişim e-postası kullanıcıdan bekleniyor. Yenilenen site sayfaları `github.io` deposuna ayrıca kopyalanmalı.

## Durum: 27 Aralık 2026 gece
`backup/istanbul-built-in-handoff` dalı (44c0c6f) birleştirildi. **URP iptal: son tercih Built-in çizim hattı** (`DEVIR_3.md`). URP notları `DEVIR_2.md` arşivindedir.

Bu turda yapılanlar:
- Harita dokuları tek kopya (`scripts/worldforge/ortak.py`). `Resources/World` 122 MB'tan 46 MB'a indi.
- Pera34 ve Taksim34 sokağı bütün parkura dizildi (`WorldManager.LoadRow`), ikinci blok çeşitleri `Pera34B`, `Taksim34B`.
- Boğaz ve Kadıköy'ün karşı yakası: tepeler, ışıklı evler, iki cami, kuleler (`Kiyi34`).
- Düz fotoğraf cepheler 3B kabartma oldu; ağaç, palmiye ve park araçları yenilendi (`scripts/worldforge/kabartma.py`).
- Sokak lambaları galerideki sakin mavi geceye göre ayarlandı.
- GitHub derleme hedefi API 36; DragChecks ve FrameChecks `check.yml` içinde.

Harita üretim sırası: `full_patch` > `ortak.py` > `kabartma.py` > `city.py` > `ortak.py`. `surfaces34.py` zemini ayrı üretir.

İkinci tur (27 Aralık gece):
- Hava sistemi `Weather.cs`: açık, ıslak, yağmur, kar, sis. Üç saatte bir değişir, tutuşu ve görüntüyü etkiler; kariyerde bölgenin kendi havası.
- Seyirciler `Seyirci34` ve telefon flaşları `CrowdFlash.cs`, start ve bitişte.
- Boya yüzeyi: parlak, metalik, mat, inci (11. özelleştirme sekmesi).
- Eğitim yarışı (Nasıl Oynanır penceresinden), 30 günlük sezon döngüsü.
- Yağmur ve kalabalık sesleri bağlandı; dosyaları vardı, çalınmıyordu.
- Dört araçlı yarışta sol şeridi kapatan park araçları gizleniyor.
- Platin lig rozeti; Elmas ve Efsane doğru rozeti kullanıyor. Koleksiyon başarımı 21 araca çıktı.
- Metinler: Türkçede "kalkış" ve "mükemmel" tek terim; dört dil 508 anahtar. Türkçe dışı dillerde İngilizce başlık kartı.

Son kontrol (27 Aralık gece): C# ve shader dosyaları gözden geçirildi. Fizik ve ekonomi testleri JavaScript çevirisiyle koşuldu: 173 öz test, 126 pist senaryosu, 378 yarış grubu, 0 hata. Sürüm 2.0.0 / kod 200.

Denenmedi: Unity derlemesi, shader derlemesi, telefon, kare hızı. Önizlemeler çevrimdışı çizimdir.

Kalan: telefonda ışık, ses ve performans ayarı; bu oyuna ait iletişim e-postası (`Legal.cs`); sunucu, çevrimiçi yarış, VIP, reklam ve Play Store (kullanıcı isteyince).
