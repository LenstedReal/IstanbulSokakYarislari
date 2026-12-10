# İstanbul Sokak Yarışları — Unity Projesi

by Lenstedreal · Unity **6000.3.28f1** (6.3 LTS) · Built-in Render Pipeline · Android (AAB + APK)

Bu paketin içinde oyunun tamamı var:
- Kod (C#) ve shader'lar
- 15 aracın 3D modeli (LOD0 + LOD1)
- 4 pistin 3D sokakları (Boğaz, Taksim, Beyoğlu, Kadıköy)
- Arayüz ve 4 dil (TR/EN/DE/ES)
- Prosedürel ses
- Uygulama ikonu
- `build.yml`

Sunucu, reklam ve ödeme sistemi **yoktur**. Bütün modlar çevrimdışı oynanır ve rakiplerin hepsi yapay zekadır.

---

## 1) Termux'tan GitHub'a gönderme

```bash
pkg update -y && pkg install -y git gh unzip
termux-setup-storage                       # depolama izni ver
cd ~ && unzip -o ~/storage/downloads/IstanbulSokakYarislari_Unity.zip
cd ~/IstanbulSokakYarislari

git config --global user.name  "lenstedreal"
git config --global user.email "SENIN_EPOSTAN"
git config --global http.postBuffer 524288000   # büyük dosyalar (~190 MB) için

gh auth login                                   # GitHub.com > HTTPS > tarayıcı ile giriş
git init -b main
git add .
git commit -m "İstanbul Sokak Yarışları v1.0.0"
gh repo create IstanbulSokakYarislari --private --source=. --push
```

## 2) Release anahtarı (keystore) ve Unity lisansı — GitHub Secrets

Keystore dosyan telefonda `Download` klasöründeyse (adı farklıysa komutu düzelt):

```bash
cd ~/IstanbulSokakYarislari
base64 -w0 ~/storage/downloads/lenstedreal.keystore > /tmp/ks.b64
gh secret set ANDROID_KEYSTORE_BASE64 < /tmp/ks.b64 && rm /tmp/ks.b64
gh secret set ANDROID_KEYSTORE_PASS  -b "KEYSTORE_SIFREN"
gh secret set ANDROID_KEYALIAS_NAME  -b "ALIAS_ADIN"
gh secret set ANDROID_KEYALIAS_PASS  -b "ALIAS_SIFREN"

# Unity hesabı (Personal lisansta üçü de gerekir)
gh secret set UNITY_EMAIL    -b "unity_hesap_epostan"
gh secret set UNITY_PASSWORD -b "unity_hesap_sifren"
gh secret set UNITY_LICENSE  < ~/storage/downloads/Unity_lic.ulf
```

> `Unity_lic.ulf` dosyası, Unity Hub ile giriş yapılmış bir bilgisayarda bulunur.
> - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
> - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
>
> Pro ya da Plus lisansın varsa `UNITY_LICENSE` yerine `UNITY_SERIAL` gir.

Keystore dosyası **depoya eklenmez**: `.gitignore` bütün `*.keystore` ve `*.jks` dosyalarını dışarıda tutar. game-ci, build sırasında dosyayı Secret'tan geçici olarak oluşturur.

## 3) Build

```bash
gh workflow run build.yml      # ya da main'e her push'ta kendiliğinden başlar
gh run watch
gh run download -n IstanbulSokakYarislari-APK   # cihazda test için
gh run download -n IstanbulSokakYarislari-AAB   # Play Console için
```

Build iki dosya üretir; ikisi de release anahtarıyla imzalıdır:
- **AAB**: Play Store'a yüklenir.
- **APK**: telefona doğrudan kurulup test edilir.

Sürüm numarası git etiketinden gelir. Örneğin `git tag v1.0.0 && git push --tags` sürümü 1.0.0 yapar; `versionCode` kendiliğinden artar.

### Unity Build Automation (Cloud Build) ile
1. Repoyu bağla.
2. Hedef **Android**, sürüm **6000.3.28f1** olsun.
3. *Pre-Export Method* alanına `LR.EditorTools.ProjectSetup.RunCloud` yaz.
4. *Signing credentials* bölümüne keystore'u yükle.

Sahne (`Assets/_Project/Scenes/Main.unity`) depoda hazır olarak duruyor.

## 4) Proje yapısı

| Klasör | İçerik |
|---|---|
| `Scripts/SharedPhysics` | Drag fizik çekirdeği (Unity'den bağımsız): tork eğrisi, vites, ağırlık aktarımı, RWD/FWD/AWD tutuş, patinaj, turbo, devir kesici, nitro, kalkış/vites kalitesi, hatalı kalkış |
| `Scripts/Economy` | 15 araç kataloğu, kalibrasyon (400 m süreleri), yükseltme/PR, ödüller, kariyer (15 rakip), profil, öz testler |
| `Scripts/Game/Core` | Giriş, kayıt, yerelleştirme, ayarlar, prosedürel ses (motor sentezi), ilerleme (görev, başarı, kutu, sezon kartı) |
| `Scripts/Game/World` | GLB yükleyici, piştler, düzlemsel ıslak yol yansıması, bloom/ton eşleme, araç görseli (teker dönüşü fizikten, gövde yunuslaması, kask sallantısı, egzoz/nitro alevi), kamera |
| `Scripts/Game/Race` | Yarış akışı, yapay zeka sürücü |
| `Scripts/Game/UI` | Bütün ekranlar (uGUI, 1920×1080, Match 0.5, SafeArea) |
| `Resources/Cars` | 15 araç (`.bytes` = GLB), LOD1 |
| `Resources/World` | 4 pist + ışık konumları |
| `Resources/Localization` | `tr/en/de/es.json` (456 anahtar) |
| `Editor` | `ProjectSetup` (sahne, oyuncu ayarları, ikonlar, shader'lar), `BuildScript` (game-ci) |

Editör menüsü:
- `LR > Projeyi Kur`
- `LR > Öz Testleri Çalıştır`
- `LR > Build > Android AAB / APK`

## 5) Kontroller

| Buton | Geri sayımda | Yarışta |
|---|---|---|
| Sol | **FREN / KALKIŞ KİLİDİ**: devir yeşildeyken bas ve tut, ışık yeşile dönünce bırak | **NİTRO** (halka dolunca) |
| Sağ | **GAZ** (devir) | **VİTES YÜKSELT** (yeşil bölge %86–92) |

Yazı tipi: Montserrat (SIL OFL 1.1). Gerçek araç markası, Gameloft varlığı ya da kodu içermez.
