# ISTANBUL STREET RACING

## Sürüm 2.0

**[Güncel durum ve plan](docs/isy2/PLAN.md)** · [21 araç](docs/isy2/LR-21-v3.jpg) · [Model istatistikleri](docs/isy2/stats.csv) · Arşiv: [şartname](docs/isy2/ANA_SARTNAME.md), [devir 1](docs/isy2/DEVIR.md), [devir 2](docs/isy2/DEVIR_2.md), [devir 3](docs/isy2/DEVIR_3.md)

21 araç, 100 Hz yarış fiziği, 3B cepheli dört bölge, hava, seyirciler, eğitim yarışı ve sezonlar mevcut. Grafik hattı Built-in. Unity ve Android cihaz testi açık.

![LR araç kataloğu](docs/isy2/LR-21-v3.jpg)

## Temel proje

Unity 6 (6000.3.28f1, Built-in RP) gece drag yarışı · by Lenstedreal · sürüm 3.0.0 · tamamen çevrimdışı, rakipler yapay zekâ

| Klasör | İçerik |
|---|---|
| `unity-game/` | Unity projesi (Cloud Build / Build Automation **proje yolu: `unity-game`**). Belgeler: `BUILD_TR.md`, `CHANGES_TR.md` (sürüm notları), `KNOWN_ISSUES_TR.md` (bilinen sınırlar), `YAPILACAKLAR_TR.md` (cihaz testi listesi), `LICENSES_AUDIO.md`; mağaza metinleri `StoreListing/` |
| `scripts/` | Üreteçler (Python): `sound/` (motor, efekt, ortam sesleri), `carforge_isy.py` (araçlar), `worldforge/` (pistler), `sim/` (yarış fiziği simülasyonu ve denge raporu), `sitepages_isy.py` (politika sayfaları) |
| `site/istanbulsokakyarislari/` | Gizlilik, koşullar, lisanslar: `lenstedreal.github.io/istanbulsokakyarislari/` adresinde yayımlanır. Metni `unity-game/Assets/_Project/Scripts/Game/Core/Legal.cs` içinde değiştir, sonra `python3 scripts/sitepages_isy.py` |
| `ci/` | Unity taklitleri + `IsyCheck.csproj`: C# kodu Unity olmadan 5 yapılandırmada derlenir |
| `validate_isy.py` | Unity gerektirmeyen statik doğrulama (`python3 validate_isy.py`) |
| `.github/workflows/` | `check.yml`: her push'ta derleme + doğrulama; `build.yml`: kontroller geçerse Unity derlemesi |

Tek dal `main`. Gizli anahtarlar (keystore, şifreler) depoya girmez; `.gitignore` dışlar.
