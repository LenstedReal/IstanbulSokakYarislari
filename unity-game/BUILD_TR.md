# İSTANBUL SOKAK YARIŞLARI — Derleme (1.1.0)

| | |
|---|---|
| Unity | 6000.3.28f1, Built-in Render Pipeline |
| Android | ARM64, IL2CPP, min API 24, yatay ekran |

## Unity Build Automation (Cloud Build)
1. Dal `main`. **Proje yolu: `unity-game`** (1.1.0 ile proje bu klasöre taşındı; Cloud Build ayarında bir kez değiştir).
2. İmzalama: mevcut `derby-release` keystore'u (değişmedi).
3. Derleme öncesi `LRBuildGuard` ayarları uygular (yatay ekran, paket kimliği, açılış ekranı kapalı, min SDK).

## GitHub Actions
- `check.yml`: her push'ta C# kodunu Unity taklitleriyle 5 yapılandırmada derler (`ci/IsyCheck.csproj`) ve
  `validate_isy.py` çalıştırır. Kırmızıysa Cloud Build'e göndermeden önce düzelt.
- `build.yml`: kontroller geçerse game-ci ile APK/AAB (Unity lisansı ve keystore secret'ları gerekir).

## Üreteçler
- Sesler: `python3 scripts/sound/build_all.py`
- Politika sayfaları: `python3 scripts/sitepages_isy.py`
- Denge simülasyonu: `scripts/sim/` (rapor `RAPOR_DENGE_TR.md`)
