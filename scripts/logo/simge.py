from grafik import *
K=__import__('os').path.abspath(__file__).split('scripts')[0];C=car();N=1296;V=864;o=(N-V)//2   # 108 dp tuval, 72 dp gorunen
yol=o+round(V*.585);cx=N//2;CW=756;ALT=o+round(V*.742)
arka=svg(zemin(N,N,yol,cx,470)+kopru(cx,o+52,yol,.92)+yol_(N,N,yol,cx,450),N,N)
tam=koy(arka.copy(),C,CW,cx,ALT)
q=C.resize((CW,round(C.height*CW/C.width)),Image.LANCZOS);fg=Image.new('RGBA',(N,N));fg.alpha_composite(q,(cx-CW//2,ALT-q.height))
A=np.asarray(fg)[...,3]>20;Y,X=np.mgrid[0:N,0:N];print('en uzak nokta',np.hypot(X-N/2,Y-N/2)[A].max().round(),'daire',V//2)
# on katman: farlarin isigi dahil renkleri tam goruntuden al; arka katman: golge+yansima
t=np.asarray(tam).copy();al=np.asarray(fg)[...,3];F_=np.dstack([t[...,:3],al]);F_[al==0]=0;fgi=Image.fromarray(F_)
s=Image.new('RGBA',(N,N));bosq=Image.new('RGBA',C.size);tmp=arka.copy()
import types;src=C.copy()
# golge/yansima: arabayi ekle, sonra araba alanini zeminle degistir
bg=np.asarray(tam).copy();m=cv2.dilate((al>0).astype('u1'),np.ones((3,3),'u1'))>0;gl=np.asarray(arka)[...,:3].astype('f4');bg[...,:3][m]=gl[m]*np.where(Y[m]>yol+40,.25,1)[:,None]
bgi=Image.fromarray(bg)
R=lambda im,n:im.resize((n,n),Image.LANCZOS)
R(bgi.convert('RGB'),1024).save('/tmp/app_icon_bg.png',optimize=True);R(fgi,1024).save('/tmp/app_icon_fg.png',optimize=True)
k=tam.convert('RGB').crop((o,o,o+V,o+V));R(k,1024).save('/tmp/app_icon.png',optimize=True);R(k,512).filter(ImageFilter.UnsharpMask(.7,45,1)).save('/tmp/play_icon_512.png',optimize=True)
def mas(im,n,r):
    M=Image.new('L',(n*4,n*4));ImageDraw.Draw(M).rounded_rectangle((0,0,n*4-1,n*4-1),int(r*n*4),fill=255);return R(im,n),M.resize((n,n),3)
ad=R(Image.open('/tmp/app_icon_bg.png').convert('RGBA'),N);ad.alpha_composite(R(Image.open('/tmp/app_icon_fg.png'),N));ad=ad.convert('RGB').crop((o,o,o+V,o+V))   # telefonda gorunen
I=K+'unity-game/Assets/_Project/Art/Icon/';e=Image.open(I+'app_icon_bg.png').convert('RGBA');e.alpha_composite(Image.open(I+'app_icon_fg.png'));e=e.convert('RGB').crop((171,171,853,853))
S=Image.new('RGB',(1200,1010),(236,238,242));d=ImageDraw.Draw(S);f=__import__('PIL.ImageFont',fromlist=['x']).truetype(K+'unity-game/Assets/_Project/Resources/Fonts/Montserrat-Bold.ttf',30)
for x,n,r in((20,560,.5),(620,560,.23)):b,M=mas(ad,n,r);S.paste(b,(x,20),M)
d.text((40,610),'ESKİ',font=f,fill=(40,44,56));d.text((40,810),'YENİ',font=f,fill=(40,44,56))
for im,y in((e,610),(ad,810)):
    for x,n,r in((180,180,.5),(400,180,.23),(620,130,.5),(790,96,.5),(930,64,.5),(1040,48,.5)):b,M=mas(im,n,r);S.paste(b,(x,y+(180-n)//2),M)
S.save('/tmp/LR_simge.jpg',quality=94)
