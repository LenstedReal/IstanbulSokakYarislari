# İSTANBUL SOKAK YARIŞLARI

Unity 6 (6000.3.28f1, Built-in RP) gece drag yarışı · by Lenstedreal · sürüm 1.1.2 · tamamen çevrimdışı, rakipler yapay zekâ

| Klasör | İçerik |
|---|---|
| `unity-game/` | Unity projesi (Cloud Build / Build Automation **proje yolu: `unity-game`**). Belgeler: `BUILD_TR.md`, `CHANGES_TR.md` (sürüm notları), `KNOWN_ISSUES_TR.md` (bilinen sınırlar), `YAPILACAKLAR_TR.md` (cihaz testi listesi), `LICENSES_AUDIO.md`; mağaza metinleri `StoreListing/` |
| `scripts/` | Üreteçler (Python): `sound/` (motor, efekt, ortam sesleri), `carforge_isy.py` (araçlar), `worldforge/` (pistler), `sim/` (yarış fiziği simülasyonu ve denge raporu), `sitepages_isy.py` (politika sayfaları) |
| `site/istanbulsokakyarislari/` | Gizlilik, koşullar, lisanslar: `lenstedreal.github.io/istanbulsokakyarislari/` adresinde yayımlanır. Metni `unity-game/Assets/_Project/Scripts/Game/Core/Legal.cs` içinde değiştir, sonra `python3 scripts/sitepages_isy.py` |
| `ci/` | Unity taklitleri + `IsyCheck.csproj`: C# kodu Unity olmadan 5 yapılandırmada derlenir |
| `validate_isy.py` | Unity gerektirmeyen statik doğrulama (`python3 validate_isy.py`) |
| `.github/workflows/` | `check.yml`: her push'ta derleme + doğrulama; `build.yml`: kontroller geçerse Unity derlemesi |

Tek dal: `main`. Gizli anahtarlar (keystore, şifreler) depoya girmez; `.gitignore` dışlar.
