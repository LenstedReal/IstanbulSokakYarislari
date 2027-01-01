"""B logosu, daireye tam sigan surum. Tek yerlesim: kare ikon, yuvarlak kirpma ve Android katmanlari ayni gorunur."""
import numpy as np,sys
from PIL import Image,ImageDraw,ImageFilter
from logo import svg
KR,AS,LC,YL='#E9E4DA','#8D93A3','#182036','#0D1018'
YOL=640;CW=770;ALT=806;UST=78
def kopru():
    s='';cx=512;a,b=150,196;q=(262,UST+330);u=(436,YOL-4)
    for k in(-1,1):
        P=lambda t:((1-t)**2*a+2*t*(1-t)*q[0]+t*t*u[0],(1-t)**2*(UST+18)+2*t*(1-t)*q[1]+t*t*u[1])
        for t in(.40,.66):x,y=P(t);s+=f'<rect x="{cx+k*x-5}" y="{y}" width="10" height="{YOL-y}" fill="{AS}"/>'
        s+=f'<path d="M{cx+k*a} {UST+18} Q{cx+k*q[0]} {q[1]} {cx+k*u[0]} {u[1]}" fill="none" stroke="{KR}" stroke-width="20" stroke-linecap="round"/><polygon points="{cx+k*(a-26)},{UST} {cx+k*(a+26)},{UST} {cx+k*(b+36)},{YOL} {cx+k*(b-36)},{YOL}" fill="{KR}"/>'
    return s+f'<rect x="{cx-a}" y="{UST+44}" width="{2*a}" height="40" fill="{KR}"/><rect x="{cx-a-18}" y="{UST+222}" width="{2*a+36}" height="35" fill="{KR}"/>'
q=Image.open('logo/araba_kirmizi.png');q=q.crop(q.getbbox());q=q.resize((CW,int(q.height*CW/q.width)),Image.LANCZOS)
on=Image.new('RGBA',(1024,1024));on.alpha_composite(q,((1024-CW)//2,ALT-q.height))
def arka(k=1.):   # k: katman olcegi (kadraj disina tasan zemin dolu kalir)
    o=512*(1-k);im=svg(f'<rect width="1024" height="1024" fill="{LC}"/><rect y="{o+YOL*k}" width="1024" height="1024" fill="{YL}"/><g transform="translate({o} {o}) scale({k})">{kopru()}</g>')
    m=Image.new('L',(1024,1024));ImageDraw.Draw(m).ellipse((118,ALT-78,906,ALT+34),fill=215);m=m.filter(ImageFilter.GaussianBlur(17));t=Image.new('L',(1024,1024));t.paste(on.getchannel('A').crop((0,ALT-110,1024,1024)),(0,ALT-98));t=t.filter(ImageFilter.GaussianBlur(7))
    for z in(m,t):
        n=int(1024*k);g=Image.new('L',(1024,1024));g.paste(z.resize((n,n)),((1024-n)//2,)*2);s=Image.new('RGBA',(1024,1024));s.putalpha(g);im.alpha_composite(s)
    return im
kare=arka();kare.alpha_composite(on);kare.convert('RGB').save('logo/ikon_son.png')
K=72/108;n=int(1024*K);kon=Image.new('RGBA',(1024,1024));kon.paste(on.resize((n,n),Image.LANCZOS),((1024-n)//2,)*2);kon.save('logo/katman_on.png');arka(K).convert('RGB').save('logo/katman_arka.png')
# olcum: daire disinda kalan piksel
Y,X=np.mgrid[0:1024,0:1024];r=np.hypot(X-511.5,Y-511.5);kp=np.asarray(svg(kopru()))[...,3]>20;ar=np.asarray(on)[...,3]>20
print('araba en uzak',r[ar].max().round(),'kopru en uzak',r[kp].max().round(),'daire 512')
assert max(r[ar].max(),r[kp].max())<500
a=arka(K);a.alpha_composite(kon);v=a.crop((171,171,853,853)).resize((480,480),3);S=Image.new('RGB',(1500,620),(232,234,238))
for i,(im,rad) in enumerate(((v,240),(kare.resize((480,480),3),106),(v,170))):m=Image.new('L',(480,480));ImageDraw.Draw(m).rounded_rectangle((0,0,479,479),rad,fill=255);S.paste(im.convert('RGB'),(15+i*495,15),m)
for i,s in enumerate((96,72,48)):m=Image.new('L',(s*4,s*4));ImageDraw.Draw(m).ellipse((0,0,s*4-1,s*4-1),fill=255);S.paste(v.resize((s,s),3).convert('RGB'),(20+i*120,508),m.resize((s,s),3))
S.save('/tmp/l.jpg',quality=94)
