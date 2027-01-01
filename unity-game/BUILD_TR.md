# ISTANBUL STREET RACING — Derleme (2.0.0)

| | |
|---|---|
| Unity | 6000.3.28f1, Built-in Render Pipeline |
| Android | ARM64, IL2CPP, min API 24, yatay ekran |

## Unity Build Automation (Cloud Build)
1. Oyun `cloud.unity.com` panelinden elle derlenir. Önce dal `test3` ile dene, yeşilse kod `main`'e ileri sarılır ve dal yine `main` olur. **Proje yolu: `unity-game`**.
2. İmzalama: mevcut `derby-release` keystore'u (değişmedi).
3. Derleme öncesi `LRBuildGuard` ayarları uygular (yatay ekran, paket kimliği, açılış ekranı kapalı, min SDK).

## GitHub Actions
- `check.yml`: her push'ta C# kodunu Unity taklitleriyle 5 yapılandırmada derler (`ci/IsyCheck.csproj`) ve
  `validate_isy.py` çalıştırır. Kırmızıysa Cloud Build'e göndermeden önce düzelt.
- `build.yml`: kendiliğinden çalışmaz; istenirse Actions'tan elle başlatılan yedek derlemedir (Unity lisansı ve keystore secret'ları gerekir).

## Üreteçler
- Sesler: `python3 scripts/sound/build_all.py`
- Politika sayfaları: `python3 scripts/sitepages_isy.py`
- Denge simülasyonu: `scripts/sim/` (rapor `RAPOR_DENGE_TR.md`)
