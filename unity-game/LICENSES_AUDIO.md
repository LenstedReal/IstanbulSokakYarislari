# ISTANBUL STREET RACING — Ses kaynakları ve lisanslar

Menü müziği **"Yol Tutuş"** (`Assets/_Project/Resources/Audio/Muzik/menu_muzik.ogg`) geliştirici **Lenstedreal**
tarafından sağlanmıştır. Bunun dışındaki **tüm sesler bu proje için sayısal olarak üretilmiştir**: hiçbir üçüncü taraf
kaydı, örnek kütüphanesi, ses paketi ya da başka bir oyundan alınmış ses kullanılmamıştır. Sesler projenin kendi
betikleriyle (`scripts/sound/`: `build_all.py`, `dsp.py`, `engines.py`, `sfx.py`, `ambience.py`, `soundcheck.py`;
yalnızca numpy + scipy, deterministik) fiziksel tabanlı sentezle üretilir. © Lenstedreal.

Yaklaşım ve DSP kodunun bir kısmı, aynı geliştiricinin Derby Arena projesindeki ses araçlarından uyarlanmıştır
(`derbyarena/scripts/soundlib.py`, `soundengines.py`, `soundfx.py`, `soundforge.py`, `soundcheck.py`: ateşleme darbesi
motor modeli, egzoz borusu tarağı, susturucu rezonansları, döngü filtre zincirleri, modal metal/cam, sentetik oda yanıtı).
Bu uyarlama da yalnızca sentez kodudur, kayıt içermez.

| Oyundaki dosya (Resources/Audio/…) | Durum | Kaynak | Lisans |
|---|---|---|---|
| `Engine/<tip>/idle, onload_* ve offload_* (vlow, low, lowmid, mid, midhigh, high, top), limiter` (i4_turbo, v6_turbo, v8, v10) | yalnızca sentez | `engines.py` (ateşleme darbesi → manifold/bank tarağı → susturucu → doyma → ışınım) | © Lenstedreal |
| `Engine/i4_turbo, v6_turbo/turbo_spool, blowoff(_2,_3)` | yalnızca sentez | `engines.py` (`turbo_spool`, `blowoff`) | © Lenstedreal |
| `Engine/<tip>/backfire_1..5` | yalnızca sentez | `engines.py` (`pop_shot`) | © Lenstedreal |
| `Sfx/click, back, confirm, cash, error, beep, go, shift, shiftperfect, nitro, screech, win, lose, crate, upgrade, whoosh, coin` (+ `_2`, `_3` varyantları) | yalnızca sentez | `sfx.py` | © Lenstedreal |
| `Sfx/turbo_spool, blowoff(_2,_3), backfire_1..3, tire_screech, tire_scrub, tire_wet, nitro_loop, nitro_end, ruzgar, tezahurat` (ortak araç ve sokak sesleri) | yalnızca sentez | `engines.py` | © Lenstedreal |
| `Sfx/ambiyans_sehir, ambiyans_yagmur, ambiyans_kalabalik` | yalnızca sentez | `ambience.py` | © Lenstedreal |
| `Muzik/yaris_muzik` | yalnızca sentez | `yaris_muzik.py` | © Lenstedreal |
| `Muzik/yaris_muzik_2` ("Köprü Altı"), `Muzik/yaris_muzik_3` ("Son Vites") | yalnızca sentez | `yaris_muzik_2.py` (davul, bas, saz, darbuka ve yaylılar koddan üretilir) | © Lenstedreal |
| `Muzik/menu_muzik` ("Yol Tutuş") | geliştiricinin kendi parçası | Lenstedreal | © Lenstedreal |

Yeniden üretmek için: `python3 scripts/sound/build_all.py` (Audio/Engine ve Audio/Sfx yeniden yazılır, `Audio/Muzik/`
klasörüne dokunulmaz). Seviye, döngü birleşimi ve devir kontrolleri `scripts/sound/soundcheck_report.txt` dosyasına yazılır.

Atıf gerektiren (CC-BY vb.) bir ses bulunmadığından oyun içi lisans sayfasında ses için ayrıca atıf metni gerekmez.

Bir sesi değiştirmek için aynı adla yeni bir `.wav` / `.ogg` koymak yeterli; çeşitleme için `ad_2`, `ad_3` … eklenir
(en fazla 8). Dosya silinirse oyun o sesi eski prosedürel sentez sesiyle çalar. Dışarıdan ses eklenirse lisansı bu
tabloya işlenmelidir (README_SESLER.txt, bölüm 4).
