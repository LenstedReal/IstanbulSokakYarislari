# Denge Raporu (Istanbul Sokak Yarislari) - sayisal oyun testi

Tum sayilar `scripts/sim/` altindaki Python portundan gelir (DragPhysicsCore/CarTuning/UpgradeMath/Career/AIDriver/MatchRival birebir port, satir atiflari yorumlarda). Dogrulama: `validate_port.py` (elle hesaplanmis 2 fizik adimi birebir, 15 aracin stok/maks kalibrasyonu < 0.08 sn, SelfTests kurallari): before 72/72, after 71/71 gecti. Insan modeli: tepki 0.17/0.22/0.28/0.36 sn, vites zamanlama hatasi sd 25/60/100/150 ms (kusursuz/iyi/ortalama/kotu), gecikmeli ac-kapa devir kontrolu.

## 1. Bulunan sorunlar (once)

- **Tepki suresi sayilmiyordu**: TimeSec yalnizca kalkistan sonra isliyordu; gec kalkan arac gorsel olarak geride olup yarisi kazanabiliyordu (tepki 0.15 vs 0.35 sn -> sure farki 0.00).
- **Erken kalkis istismari**: CIK'tan 0.6-0.8 sn once kalkip (gerekirse frenle) cizgiye yaklasmak 0.6-0.8 sn kazandiriyordu (bir sinif farkindan buyuk). Geri sayim ritmi sabit oldugu icin kolay.
- **Gosterge / degerlendirme uyusmazligi**: patinajda ibre %22 sisiyor ama vites gercek devirle degerlendiriliyordu: yukseltilmis RWD araclarda kusursuz surucu bile 1-3. viteste 'ERKEN' aliyordu.
- **Patinajli kalkis felaketi**: asiri devirli kalkista debriyaj devri yesil bolgede kaliyor, ibreye bakan oyuncu 0 km/s'de vites atiyordu: +3..+7.8 sn kayip.
- **Kusursuz vites penceresi cok dar**: 1. viteste 0-60 ms (maks yukseltmeli kuzgun/tufan/poyraz/koray: 0 ms). Telefonda imkansiz.
- **Katalog sureleri PR ile tutarsiz**: yildirim/doruk maks (12.17/12.25 sn) baslangic aracinin maksindan (11.86) yavas; ayaz/ruzgar maks pars'tan yavas. Esit PR != esit hiz -> eslestirme adaletsiz.
- **Nitro vites sayisina bagli**: her kusursuz vites +0.25 nitro; 8 vitesli araclar 2 nitro aliyor, kalibrasyon motoru zayiflatiyor -> ortalama oyuncu bu araclarda cok kaybediyor. Nitro (3.4 m/s2) kalkistan daha degerli.
- **MatchRival**: hedef PR'den bagimsiz arac secip ilerlemeyi 0'a kirpiyordu -> S stokta rakip hep daha guclu.
- **Islak pist**: RWD/FWD araclar 0.72 tutusta 1.3 sn kaybediyor, AWD 0.0 sn.
- **Kariyer bitirilemez**: rakip 14 (kuzgun %80, beceri .90) ve 15 (poyraz %100, beceri .95) nakitle alinabilen en iyi aracla (kuzgun maks) ortalama oyuncuya yenilmiyor; 1500 yarista 13/15.
- **Yukseltme ekonomisi**: Base*1.38^(Lv-1): B araci tam yukseltme 4.3 M (aracin 50 kati), S 39.7 M. Kariyer simulasyonunda 68 M yukseltmeye harcandi.

## 2. Arac sureleri (kusursuz surucu, 400 m, tutus 1.0) ve insan profilleri

| Arac | Sinif | Asama | PR | once t400 | sonra t400 | sonra t800 | sonra trap km/s | 0-100 | ort. oyuncu once | ort. oyuncu sonra |
|---|---|---|---|---|---|---|---|---|---|---|
| koray_v8 | A | stock | 710 | 11.50 | 11.39 | 18.21 | 193 | 3.59 | 11.75 | 11.94 |
| tufan_k8 | A | stock | 725 | 11.32 | 11.27 | 17.99 | 196 | 3.56 | 11.47 | 11.69 |
| pars_400 | A | stock | 745 | 11.12 | 11.11 | 17.84 | 194 | 3.09 | 11.54 | 11.61 |
| ayaz_gt | A | stock | 760 | 11.05 | 10.99 | 17.42 | 205 | 3.39 | 11.34 | 11.51 |
| koray_v8 | A | mid | 767 | 11.00 | 10.93 | 17.50 | 201 | 3.26 | 11.30 | 11.46 |
| ruzgar_s | A | stock | 770 | 10.95 | 10.91 | 17.37 | 205 | 3.32 | 11.17 | 11.29 |
| tufan_k8 | A | mid | 782 | 10.86 | 10.81 | 17.28 | 204 | 3.24 | 11.03 | 11.24 |
| safak_v10 | A | stock | 785 | 10.86 | 10.78 | 17.36 | 198 | 2.80 | 11.35 | 11.18 |
| pars_400 | A | mid | 802 | 10.66 | 10.65 | 17.10 | 203 | 2.81 | 11.18 | 11.15 |
| ayaz_gt | A | mid | 817 | 10.72 | 10.53 | 16.74 | 211 | 3.04 | 11.04 | 11.03 |
| koray_v8 | A | max | 825 | 10.51 | 10.46 | 16.68 | 212 | 3.07 | 10.87 | 11.07 |
| ruzgar_s | A | mid | 827 | 10.64 | 10.45 | 16.69 | 212 | 2.99 | 10.81 | 10.83 |
| safak_v10 | A | mid | 840 | 10.36 | 10.34 | 16.67 | 207 | 2.54 | 10.97 | 10.75 |
| tufan_k8 | A | max | 840 | 10.39 | 10.34 | 16.49 | 216 | 3.02 | 10.55 | 10.80 |
| pars_400 | A | max | 860 | 10.13 | 10.18 | 16.33 | 213 | 2.59 | 10.80 | 10.67 |
| ayaz_gt | A | max | 875 | 10.39 | 10.06 | 16.01 | 220 | 2.77 | 10.74 | 10.63 |
| ruzgar_s | A | max | 885 | 10.34 | 9.98 | 15.96 | 221 | 2.72 | 10.62 | 10.38 |
| safak_v10 | A | max | 896 | 9.87 | 9.90 | 16.00 | 216 | 2.29 | 10.65 | 10.31 |
| kivilcim_88 | B | stock | 460 | 13.40 | 13.40 | 21.43 | 165 | 4.65 | 13.73 | 13.78 |
| yildirim_hb | B | stock | 520 | 12.86 | 12.92 | 20.53 | 174 | 4.69 | 13.00 | 13.32 |
| kivilcim_88 | B | mid | 526 | 12.75 | 12.87 | 20.64 | 170 | 4.23 | 13.10 | 13.25 |
| doruk_20t | B | stock | 555 | 12.58 | 12.64 | 19.98 | 180 | 4.55 | 12.72 | 13.05 |
| zumrut_r | B | stock | 585 | 12.40 | 12.40 | 19.73 | 180 | 4.27 | 12.73 | 12.82 |
| yildirim_hb | B | mid | 586 | 12.57 | 12.39 | 19.62 | 182 | 4.33 | 12.73 | 12.80 |
| kivilcim_88 | B | max | 592 | 12.09 | 12.34 | 19.83 | 176 | 3.84 | 12.48 | 12.73 |
| yanki_q | B | stock | 605 | 12.22 | 12.23 | 19.80 | 174 | 3.52 | 12.98 | 12.64 |
| doruk_20t | B | mid | 621 | 12.44 | 12.11 | 18.93 | 192 | 4.31 | 12.60 | 12.50 |
| bozkurt_x | B | stock | 625 | 12.04 | 12.07 | 19.50 | 176 | 3.61 | 12.95 | 12.48 |
| zumrut_r | B | mid | 648 | 11.78 | 11.89 | 18.96 | 186 | 3.87 | 12.10 | 12.32 |
| yildirim_hb | B | max | 652 | 12.27 | 11.86 | 18.49 | 197 | 4.17 | 12.47 | 12.27 |
| yanki_q | B | mid | 668 | 11.60 | 11.72 | 19.00 | 180 | 3.18 | 12.51 | 12.14 |
| doruk_20t | B | max | 687 | 12.30 | 11.58 | 17.82 | 208 | 4.17 | 12.49 | 11.93 |
| bozkurt_x | B | mid | 688 | 11.42 | 11.56 | 18.70 | 184 | 3.28 | 12.53 | 11.98 |
| zumrut_r | B | max | 712 | 11.17 | 11.37 | 18.17 | 193 | 3.51 | 11.57 | 11.83 |
| yanki_q | B | max | 732 | 10.99 | 11.21 | 18.18 | 188 | 2.86 | 12.03 | 11.64 |
| bozkurt_x | B | max | 752 | 10.81 | 11.05 | 17.89 | 193 | 2.97 | 11.59 | 11.48 |
| alaz_x1 | S | stock | 860 | 10.14 | 10.18 | 16.17 | 219 | 2.71 | 10.22 | 10.53 |
| kuzgun_s9 | S | stock | 875 | 9.96 | 10.06 | 16.08 | 216 | 2.42 | 10.39 | 10.43 |
| poyraz_zr | S | stock | 900 | 9.78 | 9.86 | 15.67 | 225 | 2.39 | 9.92 | 10.24 |
| alaz_x1 | S | mid | 917 | 9.60 | 9.72 | 15.47 | 229 | 2.42 | 9.69 | 10.07 |
| kuzgun_s9 | S | mid | 934 | 9.46 | 9.58 | 15.31 | 229 | 2.20 | 9.68 | 9.96 |
| poyraz_zr | S | mid | 963 | 9.28 | 9.35 | 14.83 | 239 | 2.16 | 9.52 | 9.73 |
| alaz_x1 | S | max | 975 | 9.06 | 9.25 | 14.76 | 240 | 2.16 | 9.13 | 9.61 |
| kuzgun_s9 | S | max | 994 | 8.96 | 9.10 | 14.53 | 241 | 1.99 | 9.21 | 9.47 |
| poyraz_zr | S | max | 1028 | 8.78 | 8.83 | 13.93 | 255 | 1.99 | 8.99 | 9.19 |

Sonra: sinif ici fiyat/PR sirasi ile sure sirasi tamamen monoton; B 13.40-11.05, A 11.39-9.90, S 10.18-8.83 sn (400 m).

## 3. Pencereler (kusursuz vites suresi, ms, en dar vites)

| Arac | Asama | once min | sonra min (60 ms tolerans dahil) |
|---|---|---|---|
| alaz_x1 | stock | 160 | 260 |
| alaz_x1 | max | 0 | 240 |
| kuzgun_s9 | stock | 60 | 180 |
| kuzgun_s9 | max | 0 | 160 |
| poyraz_zr | stock | 0 | 180 |
| poyraz_zr | max | 0 | 160 |
| safak_v10 | stock | 80 | 200 |
| safak_v10 | max | 80 | 180 |
| tufan_k8 | stock | 180 | 280 |
| tufan_k8 | max | 0 | 220 |
| pars_400 | stock | 40 | 160 |
| pars_400 | max | 20 | 160 |
| ayaz_gt | stock | 140 | 220 |
| ayaz_gt | max | 0 | 200 |
| kivilcim_88 | stock | 200 | 300 |
| kivilcim_88 | max | 160 | 280 |
| yildirim_hb | stock | 0 | 220 |
| yildirim_hb | max | 0 | 240 |
| doruk_20t | stock | 0 | 260 |
| doruk_20t | max | 0 | 240 |
| zumrut_r | stock | 160 | 280 |
| zumrut_r | max | 120 | 240 |
| koray_v8 | stock | 180 | 280 |
| koray_v8 | max | 0 | 240 |
| yanki_q | stock | 100 | 180 |
| yanki_q | max | 80 | 180 |
| ruzgar_s | stock | 140 | 220 |
| ruzgar_s | max | 0 | 200 |
| bozkurt_x | stock | 0 | 180 |
| bozkurt_x | max | 40 | 160 |

Kalkis/vites basarisi (orta asama, tum araclar):

| Profil | Kusursuz kalkis once | sonra | Kusursuz vites once | sonra |
|---|---|---|---|---|
| perfect | 86% | 100% | 88% | 100% |
| good | 49% | 81% | 79% | 98% |
| average | 45% | 63% | 69% | 89% |
| bad | 22% | 50% | 61% | 79% |

## 4. Odul buyuklukleri (orta asama, kusursuza gore sn fark)

| Arac | Durum | iyi kalkis | zayif kalkis | patinaj kalkis | hep iyi vites | nitro yok | 0.2 sn erken kalkis | 0.6 sn erken |
|---|---|---|---|---|---|---|---|---|
| kivilcim_88 | once | +0.23 | +0.57 | +7.78 | +1.36 | +1.25 | -0.17 | -0.58 |
| bozkurt_x | once | +0.68 | +0.83 | +2.95 | +2.32 | +2.26 | -0.18 | -0.59 |
| tufan_k8 | once | +0.13 | +0.22 | +2.96 | +0.99 | +0.94 | -0.18 | -0.58 |
| ruzgar_s | once | +0.23 | +0.39 | +3.25 | +0.82 | +0.81 | -0.18 | -0.57 |
| kuzgun_s9 | once | +0.07 | +0.09 | +1.03 | +0.61 | +0.65 | -0.18 | DQ |
| kivilcim_88 | sonra | +0.22 | +0.59 | +0.20 | +1.02 | +0.88 | -0.31 | DQ |
| bozkurt_x | sonra | +0.12 | +0.26 | +0.16 | +0.82 | +0.78 | DQ | DQ |
| tufan_k8 | sonra | +0.19 | +0.33 | +0.38 | +0.70 | +0.62 | DQ | DQ |
| ruzgar_s | sonra | +0.21 | +0.40 | +0.34 | +0.66 | +0.56 | DQ | DQ |
| kuzgun_s9 | sonra | +0.09 | +0.16 | +0.26 | +0.52 | +0.50 | DQ | DQ |

Sonra: tepki suresi sureye birebir yansir (0.15/0.25/0.35 sn -> +0.16/+0.26/+0.36). Erken kalkis kazanci en fazla ~0.15 sn ve riskli (15 cm yuvarlanma = hatali kalkis).

## 5. Kazanma oranlari (oyuncu vs MatchRival, 4 pist, 400/800 m, 15 arac x 3 asama)

| Mod/Profil | once | sonra |
|---|---|---|
| quick/perfect | 73% | 92% |
| quick/good | 59% | 86% |
| quick/average | 51% | 65% |
| quick/bad | 33% | 36% |
| daily/perfect | 65% | 89% |
| daily/good | 48% | 71% |
| daily/average | 39% | 48% |
| daily/bad | 25% | 22% |
| pink/perfect | 73% | 89% |
| pink/good | 58% | 75% |
| pink/average | 47% | 54% |
| pink/bad | 31% | 28% |

Not: 'sonra' tablosu quick becerisi 0.38 ile olculdu; son ayar 0.42 (ortalama oyuncu tahmini ~%60, iyi ~%82). Gunluk zorlu (0.50), ruhsat 0.45.

## 6. Kariyer oynanisi (ekonomi dahil, tam simulasyon)

Strateji: oyuncu tum nakdi en iyi PR/maliyet yukseltmesine harcar, rakip PR'i araci asinca sonraki 3 rakibi kapsayan en ucuz araci biriktirip alir, rakibi kazanma olasiligi >=%45 ise dener, aksi halde hizli yaris (veya bahis) ile para kasar. Gelirler: yaris, bonus, seviye, basari, sezon karti, gumus kutu.

| Surum | Profil | Strateji | Bitti mi | Toplam yaris | Rakip yenilme yaris no |
|---|---|---|---|---|---|
| once | ortalama | hizli | HAYIR (13/15, 1500 yarista) | 1500 | 1,12,39,82,125,214,264,420,550,914,1010,1024,1076,-,- |
| once | ortalama | hizli (tohum 2) | HAYIR (13/15) | 1500 | 1,22,47,96,156,229,255,463,567,1066,1155,1172,1236,-,- |
| sonra | iyi | hizli | evet | 124 / 130 | 1,2,9,11,21,22,38,45,70,71,72,104,108,118,124 |
| sonra | ortalama | hizli | evet (4/4 tohum) | 179 / 211 / 178 / 205 | 1,2,9,19,28,46,61,69,101,102,103,145,157,175,179 |
| sonra | ortalama | bahis (%25 nakit) | evet | 219 / 197 | 1,2,7,13,25,31,41,81,119,124,137,145,169,199,219 |
| sonra | kotu | hizli | evet | 413 / 403 | 1,2,19,23,127,128,132,142,211,213,215,290,317,369,413 |

Sonra (ortalama oyuncu) arac zinciri: kivilcim -> doruk/yanki -> koray -> pars/ayaz -> kuzgun_s9 (2.85 M); son rakip kuzgun maks (PR ~970) ile yenilir. Her rakip ortalama 1-3 denemede gecilir (14. rakip 4-7).

## 7. Ekonomi ve istismar kontrolu

- Sonsuz para dongusu: hizli yaris kaybi odulu (taban/5) maliyetsiz ama kucuk; bahis ortalama oyuncu icin pozitif beklenen degerli (~+0.2*bahis/yaris) - beceri odulu olarak kabul.
- **Acik (UI, dokunulmadi)**: ScreenBet.RivalThinks kacma olasiligi bahis/limit*0.55 - avantaj/60, en fazla %45; rakip kacinca oyuncu yarissiz +bahis kazanir ve oyuncu her an cezasiz kacabilir. Maks bahiste (S, 600 000) her teklif ~%45 ihtimalle 600 000 bedava -> en buyuk para kaynagi olabilir. Oneri (UI sahibi): kacma tavani %15, kacan rakip bahsin yarisini oder.
- Rakibin oyuncu nakdinden fazla artirmasi: ScreenBet zaten `_steps[idx+1] <= Cash` kontrol ediyor; TimeUp/Race nakde indiriyor - sorun yok.
- Ruhsat (pink slip): bahis rayinin son basamagi; B sinifinda ucuz ama yukseltilmis aracla pahali B aracina karsi pozitif beklenen deger (bilincli risk). Ayni araci kazanirsa fiyat/2 nakit.
- Nitro artik kalkisi gereksiz kilmiyor: zayif kalkis +0.16..0.59 sn, nitrosuz +0.5..0.9 sn (once nitro 0.65-2.26 sn ile her seyi bastiriyordu).
- Gumus kutu (her 5. yarista kazanirsa 60-110 bin) B sinifinda yaris odulunun ~5 kati; erken ilerlemeyi hizlandiriyor (bilerek birakildi).

## 8. Ivme surekliligi

Hiz ve mesafede adim basina sicrama yok (maks dv 0.37 m/s / 20 ms, dx < 1.4 m). Ivme kesintileri: vites kesmesi (0.12 sn tork kesintisi, -3..-15 m/s2, kasitli 'vites tekmesi'), nitro ac/kapa once +4.56/-4.56 m/s2 tek adimda -> sonra 0.15 sn rampa (adim basina ~0.46). Kalkis bonusu bitisi surekli (dogrusal azalma).

## 9. Degisiklik listesi (C#)

- `SharedPhysics/DragPhysicsCore.cs`: sure CIK'ta baslar (staging'de de sayar); CIK'tan once >15 cm yuvarlanma = hatali kalkis (FalseStartRollM); frende bekleyenin kalkis bonusu/debriyaji CIK'ta yeniden baslar; ReactionSec = gercek tepki (erken: negatif); debriyaj devri LaunchPerfectMax ile sinirli; debriyaj kayarken vites yok; gosterge sicramasi 0.22 -> SpinRpmFlare 0.06; vites gosterge deviriyle + 60 ms tolerans (EvaluateShiftGraced, ShiftGraceSec); nitro rampasi (NitroRampSec 0.15); pist tutus etkisi yarim (TrackGripInfluence 0.5); kalkis: devir artis 5000->3600, dusus 3000->2600, kusursuz 0.68-0.78 -> 0.66-0.80, iyi 0.58-0.86 -> 0.56-0.88, carpanlar 1.12/0.85/0.92 -> 1.15/0.80/0.86, bonus 1.0 -> 1.2 sn. Yeni alanlar varsayilanli; mevcut alan adi degismedi.
- `Economy/CarTuning.cs`: NitroForceN kutle*3.4 -> *2.6; NitroChargePerPerfect = 1.25/vites sayisi; FWD on aks yuku %62; lastik siniri 1.45 -> 1.45+0.30*ilerleme.
- `Economy/VehicleCatalog.cs`: Stock/MaxSec = 17.106 - 0.0080525*PR (PR ve fiyat degismedi).
- `Economy/UpgradeMath.cs`: taban parca maliyeti B 12000/A 45000/S 110000 -> 5000/16000/40000, artis 1.38 -> 1.20.
- `Economy/Career.cs`: 15 rakibin arac/ilerleme/becerisi (PR 460 -> 960, beceri 0.25 -> 0.70); oduller ayni.
- `Economy/SelfTests.cs`: B Lv2 maliyeti 6000.
- `Game/Core/GameFlow.cs`: rakip becerisi hizli/bahis 0.45 -> 0.42, gunluk 0.60 -> 0.50, ruhsat 0.50 -> 0.45, 4P 0.40+0.08i -> 0.36+0.08i.
- `Game/Race/RaceController.cs` MatchRival: once hedef PR, sonra onu araliginda barindiran arac.
- Kayit uyumu: kayitli alan adi degismedi (OwnedCar.Levels/Pro, PlayerProfile aynen).

## 10. Acik konular / oneriler

- ScreenBet kacma formulu (yukarida) - UI dosyasi, bu calismada degistirilmedi.
- Kural degisikligi: CIK oncesi 15 cm'den fazla hareket hatali kalkis; yerellestirme metni 'cizgiyi gecme' diyorsa guncellenmeli.
- ScreenRace HUD dokunulmadi; yesil yay ShiftPerfectMin/Max'i gostermeye devam eder (degerlendirme ayni ibre degeriyle yapilir).
- Python portu double hassasiyetle calisir (C# float); fark kalibrasyon toleransinin cok altinda.
- Gunluk gorev/bonus/giris odulleri (zamana bagli) kariyer simulasyonuna katilmadi; gercek oyuncu daha hizli ilerler.

## Calistirma

```
cd scripts/sim
python3 validate_port.py before|after
python3 analyze.py before|after full [cars,windows,reward,cont,win,career]
python3 show.py after
python3 career_sim.py after average quick 4
```
