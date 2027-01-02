import sys,numpy as np,cv2
sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from logo import svg
from PIL import Image,ImageDraw,ImageFilter
F="font-family='Montserrat' font-weight='900' font-style='italic'"
TU,KR,MUR='#FF6412','#FBF4E6','#12141C'
def car():
    q=np.asarray(Image.open('/tmp/araba_b.png')).astype('f4');a=q[...,3:]/255;c=(q[...,:3]/255).clip(0,1)**.80;g=c.mean(2,keepdims=True)
    red=((c[...,0]-np.maximum(c[...,1],c[...,2]))*3).clip(0,1)[...,None];c=g+(c-g)*(1+.28*red);c=c*(1+.10*red)
    im=Image.fromarray((np.dstack([c.clip(0,1),a])*255).astype('u1'));return im.crop(im.getbbox())
def kopru(cx,ust,yol,o):      # o: olcek; eski logodaki kopru, iki ayak iki kusak, renkli halat
    s='';a,b=150*o,204*o;q=(262*o,(yol-ust)*.60);u=(470*o,(yol-ust)-4)
    P=lambda t:((1-t)**2*a+2*t*(1-t)*q[0]+t*t*u[0],ust+(1-t)**2*18*o+2*t*(1-t)*q[1]+t*t*u[1])
    for k in(-1,1):
        for t in(.28,.42,.56,.70,.83):x,y=P(t);s+=f'<rect x="{cx+k*x-3.5*o}" y="{y}" width="{7*o}" height="{yol-y}" fill="#9DB4E6"/>'
        d=' '.join(f'{cx+k*P(t)[0]:.1f},{P(t)[1]:.1f}' for t in np.linspace(0,1,40))
        s+=f'<polyline points="{d}" fill="none" stroke="{TU}" stroke-width="{19*o}" stroke-linecap="round"/><polygon points="{cx+k*(a-28*o)},{ust} {cx+k*(a+28*o)},{ust} {cx+k*(b+38*o)},{yol} {cx+k*(b-38*o)},{yol}" fill="{KR}"/>'
        s+=f'<polygon points="{cx+k*(a+28*o)},{ust} {cx+k*(b+38*o)},{yol} {cx+k*(b+24*o)},{yol} {cx+k*(a+16*o)},{ust}" fill="#D9CDB8"/>'
    h=yol-ust
    for y,hh,w in((ust+.085*h,42*o,a),(ust+.40*h,38*o,a+20*o)):s+=f'<rect x="{cx-w}" y="{y}" width="{2*w}" height="{hh}" fill="{KR}"/><rect x="{cx-w}" y="{y+hh-9*o}" width="{2*w}" height="{9*o}" fill="#D9CDB8"/>'
    return s
def zemin(W,H,yol,cx,isx):
    return f'''<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="{yol}" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#14245C"/><stop offset=".55" stop-color="#2A52B8"/><stop offset="1" stop-color="#4C7FE0"/></linearGradient>
<radialGradient id="i" gradientUnits="userSpaceOnUse" cx="{cx}" cy="{yol}" r="{isx}"><stop offset="0" stop-color="#FFB24A" stop-opacity="1"/><stop offset=".40" stop-color="#FF7A2A" stop-opacity=".52"/><stop offset="1" stop-color="#FF7A2A" stop-opacity="0"/></radialGradient>
<linearGradient id="y" x1="0" y1="{yol}" x2="0" y2="{H}" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#343A4C"/><stop offset="1" stop-color="#171A24"/></linearGradient></defs>
<rect width="{W}" height="{H}" fill="url(#g)"/><rect width="{W}" height="{yol}" fill="url(#i)"/>'''
def yol_(W,H,yol,cx,g):
    s=f'<rect y="{yol}" width="{W}" height="{H-yol}" fill="url(#y)"/><rect y="{yol}" width="{W}" height="{max(4,H*.006)}" fill="{KR}" opacity=".85"/>'
    for k in(-1,1):s+=f'<polygon points="{cx+k*g*.30},{yol} {cx+k*g*.325},{yol} {cx+k*g*1.52},{H} {cx+k*g*1.36},{H}" fill="{KR}"/>'
    return s
def koy(im,q,w,cx,alt):
    q=q.resize((w,round(q.height*w/q.width)),Image.LANCZOS);x,y=round(cx-w/2),round(alt-q.height);W,H=im.size;s=w/1000
    # islak yolda yansima
    r=Image.new('RGBA',im.size);r.paste(q.transpose(1),(x,round(alt-34*s)));r=r.filter(ImageFilter.GaussianBlur(7*s));A=np.asarray(r).copy();yy=np.arange(H)[:,None];A[...,3]=(A[...,3]*np.clip(1-(yy-alt)/(230*s),0,1)*.40*(yy>alt-60*s)).astype('u1');im.alpha_composite(Image.fromarray(A))
    m=Image.new('L',im.size);d=ImageDraw.Draw(m);d.polygon([(x+10*s,alt-50*s),(x+600*s,alt-16*s),(x+660*s,alt-8*s),(x+985*s,alt-150*s),(x+800*s,alt-230*s),(x+100*s,alt-150*s)],fill=255);m=m.filter(ImageFilter.GaussianBlur(15*s)).point(lambda v:int(v*.92));k=Image.new('RGBA',im.size,(6,7,12,0));k.putalpha(m);im.alpha_composite(k)
    im.alpha_composite(q,(x,y))
    a=np.asarray(im.convert('RGB')).astype('f4');z=np.zeros(a.shape,'f4');c=np.asarray(q).astype('f4');p=np.clip((c[...,:3].min(2)-215)/40,0,1)*(c[...,3]/255);p[:int(.42*len(p))]=0;n=int(.62*len(p)) 
    p[:, :][np.s_[int(.66*len(p)):,int(.10*w):int(.42*w)]]=0   # plaka parlamaz
    z[y:y+q.height,x:x+w]=(p[...,None]*np.array([225,235,255]))[:H-y]
    for sg,kk in((5*s,.9),(20*s,.9),(60*s,.8)):a=255-(255-a)*(1-np.clip(cv2.GaussianBlur(z,(0,0),sg)*kk,0,255)/255)
    return Image.fromarray(a.clip(0,255).astype('u1')).convert('RGBA')
def baslik(t2,tr):
    e=f"<polygon points='316,-10 384,48 292,106 224,48' fill='{TU}'/>" if tr else ''
    sz=126 if tr else 138
    return svg(f"<g transform='translate(0 30)'>{e}<text x='1000' y='352' {F} font-size='300' text-anchor='middle' letter-spacing='-6' fill='{KR}'>ISTANBUL</text><polygon points='222,392 1826,392 1786,572 182,572' fill='{TU}'/><text x='1003' y='{482+sz*.36:.0f}' {F} font-size='{sz}' text-anchor='middle' letter-spacing='6' fill='{MUR}'>{t2}</text></g>",2000,640)
if __name__=='__main__':
    C=car();W,H=2048,1000;o=[]
    for d,t in(('tr','SOKAK YARIŞLARI'),('en','STREET RACING')):
        yol=600;cx=1480;im=svg(zemin(W,H,yol,cx,820)+kopru(cx,46,yol,1.02)+yol_(W,H,yol,cx,620),W,H)
        im=koy(im,C,1090,1478,938)
        b=baslik(t,d=='tr');b=b.crop(b.getbbox());w=925;b=b.resize((w,round(b.height*w/b.width)),Image.LANCZOS);y=420-b.height//2-(20 if d=='tr' else 0)
        g=Image.new('RGBA',im.size);g.paste((5,8,22,255),(52,y+10),b.getchannel('A'));g.putalpha(g.getchannel('A').filter(ImageFilter.GaussianBlur(9)).point(lambda v:int(v*.75)));im.alpha_composite(g);im.alpha_composite(b,(52,y))
        r=im.convert('RGB').resize((1024,500),Image.LANCZOS).filter(ImageFilter.UnsharpMask(.7,45,1));r.save(f'/tmp/feature_graphic_1024x500_{d}.png',optimize=True);o.append(r)
    S=Image.new('RGB',(1024,1010));S.paste(o[0],(0,0));S.paste(o[1],(0,510));S.save('/tmp/o.png')
