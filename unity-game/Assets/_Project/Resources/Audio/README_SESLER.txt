İSTANBUL SOKAK YARIŞLARI - KAYITLI SES DOSYALARI REHBERİ
=========================================================

Oyun önce bu klasördeki gerçek ses kayıtlarını arar. Bir dosya yoksa o ses için
eski prosedürel (sentez) ses otomatik olarak kullanılır. Yani dosyaları tek tek,
istediğiniz sırayla ekleyebilirsiniz; hiçbiri zorunlu değildir.

Kod tarafı:
  Scripts/Game/Audio/SampleLib.cs         (Resources yükleyici)
  Scripts/Game/Audio/EngineSampleBank.cs  (motor tipi eşlemesi + motor döngüleri)
  Scripts/Game/Core/AudioSynth.cs         (AudioSynth efektleri + EngineVoice motor sesi)

Tüm dosya adları KÜÇÜK HARF, uzantı .wav (Unity .ogg/.mp3 de kabul eder; adın
uzantısız kısmı aynı olmalı). Yollar Assets/_Project/Resources/ köküne göredir.


1) MOTOR SESLERİ
----------------
Klasör: Audio/Engine/<tip>/

Motor tipleri ve araçlar:
  i4_turbo : kivilcim_88, yildirim_hb, doruk_20t, zumrut_r, yanki_q   (B sınıfı 4 silindir turbo)
  v6_turbo : bozkurt_x, ayaz_gt, kordon_6
  v8       : koray_v8, tufan_k8, alaz_x1, pars_400, ruzgar_s, poyraz_zr, volkan_8, yakamoz_gt
  v10      : safak_v10, kuzgun_s9, simsek_r
  (Listede olmayan yeni bir araç silindir sayısına göre otomatik eşlenir:
   ≤4 i4_turbo, ≤6 v6_turbo, ≤8 v8, üstü v10.)

Her tip klasöründe beklenen döngüler (her biri isteğe bağlı):

  Dosya               Kayıt devri (RPM)   Açıklama
  ------------------  ------------------  -------------------------------------------
  idle.wav            900                 Rölanti, gaz kapalı
  onload_<bant>.wav   tabloya bakın       Gaz AÇIK (yük altında)
  offload_<bant>.wav  tabloya bakın       Gaz KAPALI (motor freni/yavaşlama)
      bantlar: vlow 1575, low 2500, lowmid 3500, mid 4500, midhigh 5600, high 7000, top 8820 RPM
      (top yalnızca v8 ve v10'da var; diğer motorlar bu devre çıkmaz)
  limiter.wav         7000                Devir kesiciye vurma (rev limiter) döngüsü

  Tipe özel ek dosyalar (yoksa Audio/Sfx/ içindeki ortak dosya kullanılır):
  turbo_spool.wav     Turbo ıslığı döngüsü (sabit perde; oyun boost'a göre pitch ayarlar)
  blowoff.wav         Blow-off (vites değişiminde) - blowoff_2.wav, blowoff_3.wav varyant olabilir
  backfire_1.wav      Egzoz patlaması - backfire_2.wav, backfire_3.wav ... varyantlar

Nasıl çalışır:
  - Her bant, kaydedildiği devre göre pitch kaydırılır: pitch = anlık devir / kayıt devri
    (örn. 3000 RPM'de onload_low 1.20x, onload_lowmid 0.86x çalar).
  - Komşu bantlar arasında eşit güçlü (cos/sin) çapraz geçiş yapılır.
  - Gaz açık/kapalı setleri gaz pedalına göre eşit güçlü karıştırılır.
  - Devir sınırının ~%96.5'inden itibaren limiter.wav devreye girer (yoksa ses
    ~14 Hz ateşleme kesme titreşimiyle taklit edilir).
  - Bir tipte HİÇ motor döngüsü yoksa o tip için eski sentez motoru çalışır.
  - Eksik bantlar sorun değildir: örneğin yalnızca onload_mid.wav varsa tüm devir
    aralığı bu tek döngünün pitch kaydırmasıyla çalınır (kalite düşer ama çalışır).
    En az önerilen set: idle + onload_low/mid/high + offload_mid.

Motor döngüsü kayıt formatı:
  - WAV, 44.1 kHz veya 48 kHz, 16-bit, MONO
  - Sabit devirde (dinamometre/rampa üstünde ya da sabit gazda) kaydedilmiş, devir
    kaymayan 2-6 saniyelik parça
  - KESİNTİSİZ (seamless) döngü: başlangıç ve bitiş sıfır geçişinde kesilmiş, perde ve
    ses seviyesi baştan sona sabit; ayrı fade-in/fade-out OLMAMALI
  - Egzoz tarafından (arkadan) kayıt tercih edilir; rüzgar, lastik, konuşma sesi olmamalı
  - Tüm bantlar benzer algılanan yükseklikte normalize edilmeli (tepe ~ -3 dBFS)
  - Kayıt devri tabloda yazanla mümkün olduğunca aynı olmalı (±%5). Farklı devirde
    kaydettiyseniz parçayı ses editöründe (Audacity: Efekt > Perdeyi Değiştir) hedef
    devre göre yeniden perdeleyin.


2) EFEKTLER (Sfx)
-----------------
Klasör: Audio/Sfx/
Her efekt için <isim>.wav; isteğe bağlı varyantlar <isim>_2.wav, <isim>_3.wav ...
(en fazla 8, numaralar ardışık olmalı). Varyantlar rastgele çalınır, aynısı üst üste
tekrarlanmaz. Kısa efektler mono veya stereo olabilir, 44.1/48 kHz 16-bit.

  click.wav          Arayüz düğme tıklaması
  back.wav           Geri düğmesi
  confirm.wav        Onay / satın alma onayı
  cash.wav           Para kazanma / harcama (kasa sesi)
  error.wav          Hata / yetersiz bakiye
  beep.wav           Geri sayım bip (3-2-1)
  go.wav             Start (YEŞİL) sinyali
  shift.wav          Vites değişimi mekanik "klak"
  shiftperfect.wav   Kusursuz vites / kusursuz kalkış ödül sesi
  nitro.wav          Nitro püskürtme
  screech.wav        Kalkışta patinaj (tek seferlik lastik bağırması)
  win.wav            Yarış kazanıldı jingle
  lose.wav           Yarış kaybedildi jingle
  crate.wav          Sandık açma
  upgrade.wav        Parça yükseltme
  whoosh.wav         Geçiş / hız "vuuş" sesi
  coin.wav           Jeton / bahis sesi

Ortak araç sesleri (motor tipi klasöründe yoksa buradan alınır):
  turbo_spool.wav    Turbo ıslığı DÖNGÜSÜ (seamless loop)
  blowoff.wav        Blow-off (+ blowoff_2.wav ...)
  backfire_1.wav     Egzoz patlaması (backfire_2.wav, backfire_3.wav ...)
  tire_screech.wav   Lastik çığlığı DÖNGÜSÜ (çok kayma; perdesi kaymayla yükselir)
  tire_scrub.wav     Lastik sürtünmesi DÖNGÜSÜ (az kayma)
  tire_wet.wav       Islak zeminde kayma DÖNGÜSÜ
  nitro_loop.wav     Nitro sürerken gürleme DÖNGÜSÜ;  nitro_end.wav  nitro bitişi
  ruzgar.wav         Hızla açılan rüzgar DÖNGÜSÜ (yalnız oyuncu)
  tezahurat.wav      Bitişte seyirci coşması (+ tezahurat_2.wav)

Ambiyans döngüleri (isteğe bağlı; AudioSynth.I.Ambience(...) / AmbienceCity() /
AmbienceRain() / AmbienceCrowd() ile çalınır, şu an hiçbir ekran çağırmıyor):
  ambiyans_sehir.wav      Gece şehir uğultusu (stereo olabilir, seamless loop)
  ambiyans_yagmur.wav     Yağmur
  ambiyans_kalabalik.wav  Yarış başı seyirci kalabalığı

Menü müziği (isteğe bağlı):
  Audio/Muzik/menu_muzik.wav  (veya .ogg) - varsa sentez müzik yerine çalar.


3) UNITY İÇE AKTARMA AYARLARI (önerilen)
----------------------------------------
  Motor döngüleri, turbo, lastik:  Force To Mono AÇIK, Load Type "Decompress On Load",
                                   Compression "Vorbis" kalite ~70 (veya ADPCM),
                                   Load In Background KAPALI.
  Kısa efektler:                   Decompress On Load, ADPCM.
  Müzik / ambiyans:                Load Type "Streaming", Vorbis.
  Döngü dosyalarında WAV içi "loop point" gerekmez; oyun AudioSource.loop kullanır,
  bu yüzden dosyanın kendisi baştan sona kesintisiz dönmelidir.


4) YASAL / ÜCRETSİZ KAYNAK ÖNERİLERİ
------------------------------------
UYARI: Başka oyunlardan (Need for Speed, Forza, CSR, Assetto Corsa modları vb.) sökülmüş
sesler telif hakkı ihlalidir; KULLANMAYIN. Her dosyanın lisansını tek tek kontrol edin ve
lisans/atıf bilgisini bir CREDITS dosyasında saklayın.

  - Kendi kaydınız (en iyi sonuç): Bir araca rampa/dinamometrede ya da sabit gazda,
    egzoz yanına ve motor bölmesine yerleştirilmiş taşınabilir kaydedici (Zoom H1n/H4n
    vb.) ile her banttaki devirde 10-20 sn kayıt alın, en temiz 2-6 sn'yi döngü yapın.
  - Freesound.org: "engine loop", "engine idle", "rev limiter", "turbo blow off",
    "backfire" aramaları. Lisans filtresinden CC0 (atıfsız) veya CC BY (atıflı) seçin.
    CC BY-NC (ticari olmayan) lisanslıları ticari oyunda KULLANMAYIN.
  - Sonniss "GDC Game Audio Bundle" (her yıl ücretsiz yayımlanır): telifsiz, ticari
    projelerde kullanılabilir; içinde araç/motor kayıt paketleri bulunur.
  - Pixabay Sound Effects: Pixabay İçerik Lisansı ile ticari kullanım serbest (atıf
    gerekmez); araç ve arayüz sesleri için uygundur.
  - Kenney.nl ses paketleri (Interface Sounds, UI Audio, Impact Sounds): CC0, arayüz
    efektleri (click, back, confirm, error, coin) için idealdir.
  - Zapsplat.com: ücretsiz hesapla atıf vererek ticari kullanım (lisans koşullarını okuyun).
  - Ücretli ama profesyonel: motor döngü paketleri sunan ses kütüphaneleri (BOOM Library,
    Pro Sound Effects, Soundsnap vb.) ve Unity Asset Store'daki "car engine sound" paketleri
    (Asset Store EULA ile oyunlarda kullanılabilir). Satın almadan önce lisansta oyun
    içinde kullanımın açıkça izinli olduğunu doğrulayın.
  - BBC Sound Effects arşivi yalnızca ticari olmayan kullanım içindir; bu oyunda KULLANMAYIN.
