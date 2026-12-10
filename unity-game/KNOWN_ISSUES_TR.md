# İSTANBUL SOKAK YARIŞLARI 1.1.0 — Bilinen sınırlar

1. **Unity'de oynatılmadı, cihazda denenmedi.** Bu ortamda Unity ve C# derleyicisi yok. İlk gerçek derleme GitHub'daki
   `check.yml` (Unity taklitleriyle 5 yapılandırma) ve ardından Cloud Build'dir. Taklit dosyaları da ilk kez orada
   derlenir: hata çıkarsa önce `ci/UnityStubs` kontrol edilir.
2. **Shader'lar derlenmedi:** `LR_Lit` (vernik, pırıltı, kutu yansıma), `LR_WetRoad`, `LR_PostFX`, `LR_Badge`. Eski ya da zayıf
   telefonlarda yüksek kaliteli ışıklandırma kare hızını düşürebilir; Ayarlar › Grafik kalitesi ile düşürülür.
3. **Sesleri kimse dinlemedi.** Seviyeler ve döngü dikişleri ölçüldü; kulakla kontrol cihazda.
4. **İletişim adresi** politikalarda şimdilik `contact.derbyarena@proton.me`; ayrı adres açılırsa `Legal.cs` içindeki
   `Contact` değişir ve `python3 scripts/sitepages_isy.py` çalıştırılır.
