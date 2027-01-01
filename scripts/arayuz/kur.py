"""bitmis resimleri oyuna kopyalar (ad ayni, olcu ayni ya da buyuk). python3 kur.py KAYNAK ; KAYNAK: ikon rozet ham kart kit klasorleri"""
# sira: ikon.py, rozet.py, kit.py, kartlar.py, golge.py kart kart_g, sahneler.py, ek2d.py, sonra kur.py . (hepsi ayni klasorden)
import sys,os
from PIL import Image
A=sys.argv[1];K=os.path.dirname(os.path.abspath(__file__))
UI=os.environ.get('UI') or os.path.join(K,'../../unity-game/Assets/_Project/Resources/UI')
SIM=dict(altin_kulce='altin',bulut_kayit='bulut_kayit',disli='ayarlar',hediye_kutusu='hediye',kupa='kupa',nakit_deste='nakit',nitro_tupu='nitro',ruhsat='ruhsat',sandik='sandik',takvim='gunluk_odul',takvim_yildiz='etkinlik',zarf='posta')
def koy(k,h,boy=None,kip=None):
    k,h=os.path.join(A,k),os.path.join(UI,h)
    if not os.path.exists(k):print('EKSIK',k);return
    e=Image.open(h);q=Image.open(k).convert(kip or e.mode);b=boy or e.size
    if q.size!=b:q=q.resize(b,Image.LANCZOS)
    assert q.size[0]>=e.size[0] and q.size[1]>=e.size[1],(h,q.size,e.size);q.save(h,optimize=True);print(h[len(UI)+1:],q.size)
for f in sorted(os.listdir(UI+'/Icons/set')):
    if f.endswith('.png'):koy('ikon/'+f,'Icons/set/'+f)
for a,b in SIM.items():koy(f'ikon/{b}.png',f'Icons/icon_{a}.png')
B=384,384
for i in range(1,15):koy(f'rozet/basarim_{i:02d}.png',f'Badges/basarim_{i:02d}.png',B)
for i in range(1,8):koy(f'rozet/gunluk_{i}.png',f'Badges/gunluk_{i}.png',B)
for a,b in (('1',0),('2',1),('3',2),('platin',3),('4',4),('5',5)):koy(f'rozet/lig{b}.png',f'Badges/lig_{a}.png',B)
for a in('sinif_A','sinif_B','sinif_S','sandik_altin','sandik_gumus','sandik_bronz'):koy(f'rozet/{a}.png',f'Badges/{a}.png',B)
for a in('bar','btn_dark','btn_red','close','panel','panel_edge','pill'):koy(f'kit/{a}.png',f'Kit/{a}.png')
for a in('bar_fill','bar_frame','game_logo','game_logo_en'):koy(f'kit/{a}.png',f'Brand/{a}.png')
for f in sorted(os.listdir(A+'/kart_g')):koy('kart_g/'+f,'Cars/'+f)
for a in('kariyer','bahis','4oyuncu','hizli','gunluk'):koy(f'ham/{a}.png',f'Modes/mod_{a}.png')
for a in('bogaz','taksim','beyoglu','kadikoy'):koy(f'ham/m_{a}.png',f'Maps/m_{a}.png',(900,864))
koy('ham/yukleme.png','Brand/loading_bg.png')
for a in('de','en','es','tr'):koy(f'bayrak/{a}.png',f'Flags/{a}.png')
for i in range(1,6):koy(f'cikartma/cikartma_{i}.png',f'../Brand/cikartma_{i}.png')   # _m ve _n duz doku: degismez
for a in('title_card','title_card_en'):koy(f'baslik/{a}.png',f'Brand/{a}.png')
