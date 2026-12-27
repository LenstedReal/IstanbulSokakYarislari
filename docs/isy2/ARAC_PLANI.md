> **ARŞİV.** Yazıldığı günün notudur, bugünkü durum değildir. Geçerli belge: [PLAN.md](PLAN.md). Bugün: sürüm 2.0.0, tek dal `main`, 21 araç, Built-in grafik hattı.

# Araç yeniden üretim planı

Amaç: Asphalt Street Storm kalitesine yaklaşan, birbirinden ayrı 21 araç. ALAZ X1 tasarım referansıdır.

1. **Gövde** `scripts/kabuk.py`: yedi ana hattan kurulan kafes, Catmull-Clark bölme yüzeyi. Burun, yan ve kuyruk tek parça. Üretim: `scripts/govde.py çıktı.bytes --id araç [--low]`.
2. **Oran**: çamurluk tepesi tekerin hemen üstünde, omuz çizgisi kesintisiz, yan yüzey teker arasında içeri girer.
2b. **Oyma** `scripts/oyma.py`: far, ızgara, cam, teker ağzı ve kabin yüzeyden tam sınırla kesilir, yapıştırma parça yoktur. Önizleme: `scripts/isin` (yalnız stüdyo çizimi).
3. **LR ve plaka** `scripts/kimlik.py`: gövdede yüzeyin kavisini alır, ızgarada siyah yuvaya oturur. Far, ışık şeridi veya kaput kenarının üstüne binmez. Havada duran parça kabul edilmez.
4. **Ekler**: dudak, kanat ve spoyler gövde kavisini izler, gövdeden taşmaz.
5. **Kontrol**: her araç ön, yan, arka ve LR yakın çekimiyle tek tek incelenir. Sonra 21'lik tek görsel, `alaz_test.py`, `validate_isy.py`.
6. **Sıra**: iki pilot (Poyraz ZR, Koray V8) → kullanıcı onayı (alındı) → kalan 18 araç (bitti) → URP. Genel plan: PLAN.md.
