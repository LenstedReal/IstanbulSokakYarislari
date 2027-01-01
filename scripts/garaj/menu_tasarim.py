from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np,cv2
R=__import__('os').path.abspath(__file__).rsplit('/scripts/',1)[0]+'/unity-game/Assets/_Project/Resources/';fn=lambda n,s:ImageFont.truetype(R+'Fonts/Montserrat-'+n+'.ttf',s)
bg=cv2.fastNlMeansDenoisingColored(cv2.imread('/tmp/g.png'),None,4,4,5,15);im=Image.fromarray(bg[...,::-1]).convert('RGBA');W,H=im.size
yy,xx=np.mgrid[0:H,0:W].astype('f4');a=np.clip((yy-760)/320,0,1)**1.2*.86;a=np.maximum(a,np.clip((130-yy)/130,0,1)*.62);a=np.maximum(a,.90*np.clip((1080-xx)/420,0,1)*np.clip((yy-640)/190,0,1));sh=np.zeros((H,W,4),'u1');sh[...,:3]=(7,7,10);sh[...,3]=a*255;im.alpha_composite(Image.fromarray(sh))
L=Image.new('RGBA',(W,H));d=ImageDraw.Draw(L);TUR=(255,106,26);BEY=(245,246,248);GRI=(172,178,190);KOY=(12,13,17)
def egik(x,y,w,h,c,k=.22,o=None,g=0):
    s=h*k;P=[(x+s,y),(x+w,y),(x+w-s,y+h),(x,y+h)];
    if g:
        q=Image.new('RGBA',(W,H));ImageDraw.Draw(q).polygon(P,fill=c[:3]+(g,));L.alpha_composite(q.filter(ImageFilter.GaussianBlur(26)))
    ImageDraw.Draw(L).polygon(P,fill=c)
    if o:ImageDraw.Draw(L).line(P+[P[0]],fill=o,width=3)
def yaz(x,y,t,f,c=BEY,an='lm',sp=0):
    d=ImageDraw.Draw(L)
    if sp:
        for ch in t:d.text((x,y),ch,font=f,fill=c,anchor=an);x+=d.textlength(ch,font=f)+sp
    else:d.text((x,y),t,font=f,fill=c,anchor=an)
def ikon(n,x,y,s):
    try:q=Image.open(R+'UI/Icons/set/'+n+'.png').convert('RGBA');q=q.crop(q.getbbox());q.thumbnail((s,s),Image.LANCZOS);x+=(s-q.width)/2;y+=(s-q.height)/2;L.alpha_composite(q,(int(x),int(y)))
    except Exception as e:print(n,e)
M=84
# ust: oyuncu
d.polygon([(M+44,26),(M+88,70),(M+44,114),(M,70)],fill=KOY+(235,),outline=TUR+(255,),width=5);yaz(M+44,70,'12',fn('BlackItalic',38),BEY,'mm')
yaz(M+112,52,'LENSTED',fn('BlackItalic',34));d.rectangle((M+114,84,M+374,92),fill=(255,255,255,50));d.rectangle((M+114,84,M+288,92),fill=TUR+(255,));yaz(M+388,88,'GÜMÜŞ LİG',fn('Bold',20),GRI)
# ust: para
def para(x,w,n,t,c):egik(x,34,w,72,KOY+(205,));ikon(n,x+26,42,56);yaz(x+w-34,70,t,fn('BlackItalic',33),c,'rm')
para(1510,300,'nakit','1.250.000',BEY);para(1826,204,'altin','340',(255,200,84))
for i,n in enumerate(('posta','ayarlar')):egik(2050+i*124,34,112,72,KOY+(205,));ikon(n,2050+i*124+29,42,56)
# sol alt: arac kimligi
egik(M,676,92,66,TUR+(255,));yaz(M+46,709,'S',fn('BlackItalic',46),KOY,'mm');yaz(M+112,709,'PR 860',fn('BlackItalic',36),TUR)
yaz(M-4,796,'ALAZ X1',fn('BlackItalic',104))
for i,(k,v,p) in enumerate((('400 M','10,18 sn',.86),('0-100','2,7 sn',.90),('SON HIZ','345 km/sa',.93),('GÜÇ','1.040 bg',.95))):
    x=M+i*196;yaz(x,872,k,fn('Bold',20),GRI);yaz(x,906,v,fn('BlackItalic',30));d.rectangle((x,930,x+160,935),fill=(255,255,255,48));d.rectangle((x,930,x+160*p,935),fill=TUR+(255,))
# alt: sekmeler
for i,(n,t,s) in enumerate((('garaj','ARAÇLAR',1),('motor','YÜKSELT',0),('boya','GÖRÜNÜM',0),('magaza','DÜKKÂN',0),('sezon_bileti','SEZON',0))):
    x=M+i*196;yaz(x+0,1010,t,fn('BlackItalic',28),TUR if s else BEY)
    if s:d.rectangle((x,1034,x+128,1039),fill=TUR+(255,))
    if n=='sezon_bileti':d.ellipse((x+108,984,x+124,1000),fill=(255,62,40,255))
# sag: siradaki yaris + buyuk dugme
x=1640;egik(x,690,676,150,KOY+(222,),.16);q=Image.open(R+'UI/Rivals/rakip_05.png').convert('RGB').resize((150,150));m=Image.new('L',(150,150));ImageDraw.Draw(m).polygon([(24,0),(150,0),(126,150),(0,150)],fill=255);L.paste(q,(x,690),m)
yaz(x+180,722,'KARİYER 5 / 15',fn('Bold',21),TUR);yaz(x+178,762,'ÜSKÜDAR GÖLGESİ',fn('BlackItalic',35));yaz(x+180,808,'Boğaz · 400 m · yağmur',fn('Medium',23),GRI)
egik(x-24,862,676,170,TUR+(255,),.16,None,120);yaz(x+314,944,'YARIŞ',fn('BlackItalic',104),KOY,'mm')
im.alpha_composite(L);im.convert('RGB').save('/tmp/LR_yeni_ana_menu.jpg',quality=94)
Image.open('/tmp/title_card_genis.png').crop((60,0,2460,1080)).save('/tmp/LR_baslik_tam_ekran.jpg',quality=94)
