"""Uygulama simgesi: kopru3b sahnesinden kare, katmanli ve magaza hali"""
from kopru3b import *
from PIL import Image,ImageDraw,ImageFilter,ImageFont
KOK=__import__('os').path.abspath(__file__).split('scripts')[0] if '/scripts/' in __import__('os').path.abspath(__file__) else '/home/claude/work/v2/'
N=1296;V=864;o=(N-V)//2;SP=int(sys.argv[1]) if len(sys.argv)>1 else 18
E_,H_,FG=(0,.78,6.5),(0,.94,0),35.6
FV=math.degrees(2*math.atan(1.5*math.tan(math.radians(FG/2))));dx=.45
for i in range(3):
    im,c,idm,nA=cek(E_,H_,FG,400,400,2,aci=19.,dx=dx);ys,xs=np.nonzero(c);m=(xs.min()+xs.max())/800-.5;dx-=m*4.6
print('dx',dx)
def renk(a,c):
    q=(a/255).clip(0,1);g=q.mean(2,keepdims=True);r=((q[...,0]-np.maximum(q[...,1],q[...,2]))*3).clip(0,1)[...,None]*c[...,None]
    q=g+(q-g)*(1.16+.16*r);q=q.clip(0,1)**.94;q=q+(q-.5)*.10*(1-c[...,None]);z=np.clip((q.min(2)-.86)/.12,0,1)[...,None]*c[...,None]*np.array([.88,.93,1.])
    for sg,k in((6,.8),(24,.7),(60,.5)):q=1-(1-q.clip(0,1))*(1-(cv2.GaussianBlur(z.astype('f4'),(0,0),sg)*k).clip(0,1))
    return q.clip(0,1)*255
def yap(ar):
    im,c,idm,nA=cek(E_,H_,FV,N,N,SP,aci=19.,dx=dx,arabali=ar)
    y=cv2.GaussianBlur((idm==nA+1).astype('f4'),(0,0),1.5)[...,None];w=cv2.GaussianBlur((idm==nA+1).astype('f4'),(0,0),sigmaX=3,sigmaY=7)[...,None];b=cv2.GaussianBlur(im*(idm==nA+1)[...,None],(0,0),sigmaX=3,sigmaY=7)/(w+1e-3)
    im=im*(1-y)+(b*.8+im*.2)*y*.80;return im,c
im,c=yap(True);cz=np.zeros_like(c);bg,_=yap(False);a=cv2.GaussianBlur(c.astype('f4'),(0,0),.9)
t=renk(im,a);b=renk(bg,a*0);m=cv2.dilate(c.astype('u1'),np.ones((5,5),'u1'))>0;k=t.copy();gy=np.mgrid[0:N,0:N][0];k[m]=(b*np.where(gy>o+V*.66,.35,1)[...,None])[m]
ys,xs=np.nonzero(c);r=np.hypot(xs-N/2,ys-N/2).max();print('en uzak',r.round(),'daire',V//2);assert r<V/2
R=lambda i,n:i.resize((n,n),Image.LANCZOS);I=lambda a:Image.fromarray(a.clip(0,255).astype('u1'))
fg=np.dstack([t,a*255]);fg[a<.004]=0
R(I(k),1024).save('/tmp/app_icon_bg.png',optimize=True);R(I(fg),1024).save('/tmp/app_icon_fg.png',optimize=True)
q=I(t).crop((o,o,o+V,o+V));R(q,1024).save('/tmp/app_icon.png',optimize=True);R(q,512).filter(ImageFilter.UnsharpMask(.7,45,1)).save('/tmp/play_icon_512.png',optimize=True)
def mas(im,n,r):
    M=Image.new('L',(n*4,n*4));ImageDraw.Draw(M).rounded_rectangle((0,0,n*4-1,n*4-1),int(r*n*4),fill=255);return R(im,n),M.resize((n,n),3)
ad=Image.open('/tmp/app_icon_bg.png').convert('RGBA');ad.alpha_composite(Image.open('/tmp/app_icon_fg.png'));ad=R(ad.convert('RGB').crop((171,171,853,853)),V)
e=Image.open('/tmp/eski_bg.png').convert('RGBA');e.alpha_composite(Image.open('/tmp/eski_fg.png'));e=e.convert('RGB').crop((171,171,853,853))
S=Image.new('RGB',(1200,1010),(236,238,242));d=ImageDraw.Draw(S);f=ImageFont.truetype(KOK+'unity-game/Assets/_Project/Resources/Fonts/Montserrat-Bold.ttf',30)
for x,n,r in((20,560,.5),(620,560,.23)):b,M=mas(ad,n,r);S.paste(b,(x,20),M)
d.text((40,610),'ESKİ',font=f,fill=(40,44,56));d.text((40,810),'YENİ',font=f,fill=(40,44,56))
for im,y in((e,610),(ad,810)):
    for x,n,r in((180,180,.5),(400,180,.23),(620,130,.5),(790,96,.5),(930,64,.5),(1040,48,.5)):b,M=mas(im,n,r);S.paste(b,(x,y+(180-n)//2),M)
S.save('/tmp/LR_simge.jpg',quality=94)
