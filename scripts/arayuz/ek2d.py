"""cikartmalar, bayraklar, arac ici ekranlar, baslik kartlari. python3 ek2d.py [cikartma|bayrak|ekran|baslik]"""
import sys,os,io,math,subprocess,re
import numpy as np,cv2
from PIL import Image,ImageFilter
K=os.path.dirname(os.path.abspath(__file__));T,S,B='#FF6A1A','#0C0D11','#F5F6F8'
FN='font-family="Montserrat" font-weight="900" font-style="italic"'
def ciz(ic,w,h,k=1,ek=''):
    s=f'<svg xmlns="http://www.w3.org/2000/svg" width="{w*k}" height="{h*k}" viewBox="0 0 {w} {h}">{ek}{ic}</svg>';return Image.open(io.BytesIO(subprocess.run(['rsvg-convert'],input=s.encode(),capture_output=True,check=True).stdout)).convert('RGBA')
P=lambda p,f,e='':'<polygon points="%s" fill="%s" %s/>'%(' '.join(f'{x:.1f},{y:.1f}' for x,y in p),f,e)
def eg(x,y,w,h,f,e='',s=.45):return P([(x+h*s,y),(x+w+h*s,y),(x+w,y+h),(x,y+h)],f,e)
def lr(cx,cy,r,ic=T,yz=B,ke=B):
    q=lambda k,f:P([(cx,cy-r*k),(cx+r*1.38*k,cy),(cx,cy+r*k),(cx-r*1.38*k,cy)],f);return q(1.16,S)+q(1.06,ke)+q(.94,ic)+f'<text x="{cx-r*.03}" y="{cy+r*.27}" {FN} font-size="{r*.76}" text-anchor="middle" fill="{yz}">LR</text>'
def C1():   # geometrik yaris cizgisi: ortadan iki uca incelen bloklar
    g='';x0=512
    for s in(-1,1):
        x=70
        for w,h in((150,120),(74,104),(50,86),(34,68),(22,52),(14,38)):
            X=x0+(x if s>0 else -x-w);g+=eg(X-h*.225,128-h/2,w,h,T,f'stroke="{S}" stroke-width="7" paint-order="stroke"');x+=w+15
    g=g+eg(30,190,940,8,B,f'stroke="{S}" stroke-width="5" paint-order="stroke"')+eg(56,58,940,8,B,f'stroke="{S}" stroke-width="5" paint-order="stroke"');return g+lr(512,128,78,S,B,T)
def C2():   # hiz kesikleri
    r=np.random.default_rng(12);g=''
    for i,(y,h,a,b,f) in enumerate(((34,14,250,900,B),(58,24,90,760,T),(92,10,30,560,B),(92,10,600,930,T),(112,34,150,985,B),(156,10,40,420,T),(156,10,460,880,B),(176,22,230,970,T),(208,12,120,700,B))):g+=eg(a,y,b-a,h,f,f'stroke="{S}" stroke-width="6" paint-order="stroke"',.9)
    for x in(330,356,382):g+=eg(x,112,12,34,S,'',.9)
    return g
def C3():   # LR elmasli serit
    k=f'stroke="{S}" stroke-width="6" paint-order="stroke"';g=eg(24,96,950,64,B,k)+eg(20,78,950,8,T,k)+eg(28,170,950,8,T,k)
    for s in(-1,1):
        for i in range(4):x=512+s*(150+i*34);g+=eg(x-12,96,16,64,T if i<2 else S)
    return g+lr(512,128,104)
def C4():   # Istanbul silueti
    k=f'stroke="{S}" stroke-width="7" stroke-linejoin="round" paint-order="stroke"';y=168
    def cami(x,s):
        g=f'M{x-60*s} {y} V{y-26*s} H{x-40*s} A{40*s} {38*s} 0 0 1 {x+40*s} {y-26*s} H{x+60*s} V{y} Z M{x-16*s} {y-60*s} A{16*s} {17*s} 0 0 1 {x+16*s} {y-60*s} Z M{x-2} {y-74*s} h4 v-14 h-4 Z'
        for q in(-74,-60,60,74):h=(104 if abs(q)==60 else 88)*s;g+=f'M{x+q*s-3.5} {y} V{y-h} L{x+q*s} {y-h-22*s} L{x+q*s+3.5} {y-h} V{y} Z M{x+q*s-6} {y-h*.72} h12 v5 h-12 Z'
        return g
    d=cami(190,1.)+cami(330,.72);x=470;d+=f'M{x-20} {y} V{y-74} H{x-25} V{y-82} H{x+25} V{y-74} H{x+20} V{y} Z M{x-19} {y-84} V{y-98} H{x+19} V{y-84} Z M{x-23} {y-99} L{x} {y-142} L{x+23} {y-99} Z'   # kule
    for a,w,h in((540,34,34),(576,26,48),(604,40,28),(34,40,26),(76,30,40),(392,30,30),(424,18,44)):d+=f'M{a} {y} V{y-h} H{a+w} V{y} Z'
    k2=f'stroke="{S}" stroke-width="17"';kop=f'M650 {y-22} Q700 {y-40} 716 {y-122} Q820 {y+30} 924 {y-122} Q936 {y-40} 992 {y-22}';as_=''.join(f'M{x} {y-22} V{y-122+ (1-((x-820)/104)**2)*76+ 4:.0f} ' for x in range(740,905,16))
    ku=lambda x:f'M{x-9} {y} L{x-6} {y-128} H{x+6} L{x+9} {y} Z'
    return f'<path d="{d}{ku(716)}{ku(924)}M640 {y-26} H1000 V{y-16} H640 Z" fill="{B}" {k}/><path d="{kop}" fill="none" stroke="{S}" stroke-width="13"/><path d="{kop}" fill="none" stroke="{B}" stroke-width="6"/><path d="{as_}" stroke="{B}" stroke-width="4"/><path d="{ku(716)}{ku(924)}" fill="{B}"/>'+eg(20,176,968,18,T,k)+eg(12,204,968,6,B,k)
def C5():   # damali gecis: ortada dolu, uclara dogru kuculen kareler
    g='';n=26
    g+=eg(20,36,960,8,T,f'stroke="{S}" stroke-width="5" paint-order="stroke"')+eg(10,212,960,8,T,f'stroke="{S}" stroke-width="5" paint-order="stroke"')
    for j in range(5):
        for i in range(-16,17):
            u=abs(i)/16.;k=1 if u<.42 else max(0,1-(u-.42)/.60)**.8
            if k<.12:continue
            x=512+i*n-(j-2)*n*.45;y=128+(j-2)*n;q=n*k/2+(.4 if k==1 else 0);f=B if (i+j)%2 else S
            if (i+j)%2==0 and k<1:continue
            g+=P([(x-q+q*.45,y-q),(x+q+q*.45,y-q),(x+q-q*.45,y+q),(x-q-q*.45,y+q)],f)
    return g
def cikartma():
    os.makedirs('cikartma',exist_ok=True)
    for i,f in enumerate((C1,C2,C3,C4,C5),1):
        q=ciz(f(),1024,256,3).resize((1024,256),Image.LANCZOS);a=np.asarray(q).copy();m=a[...,3]>8   # saydam piksellere komsu renk tasir (kenar sacagi olmasin)
        from scipy import ndimage as nd
        ix=nd.distance_transform_edt(~(a[...,3]>200),return_distances=False,return_indices=True);a[...,:3]=np.where((a[...,3]>200)[...,None],a[...,:3],a[ix[0],ix[1],:3]);Image.fromarray(a).save(f'cikartma/cikartma_{i}.png')
def bayrak():
    os.makedirs('bayrak',exist_ok=True);w,h=1620,1080;R=lambda x,y,a,b,f:f'<rect x="{x}" y="{y}" width="{a}" height="{b}" fill="{f}"/>'
    def yil(cx,cy,r,a0):return ' '.join(f'{cx+(r if k%2==0 else r*.381966)*math.cos(a0+k*math.pi/5):.2f},{cy+(r if k%2==0 else r*.381966)*math.sin(a0+k*math.pi/5):.2f}' for k in range(10))
    G=h;t=12*w/60/2.0 # olcu birimi
    F=dict(de=R(0,0,w,h/3,'#111')+R(0,h/3,w,h/3,'#DD0000')+R(0,2*h/3,w,h/3+1,'#FFCE00'),es=R(0,0,w,h,'#AA151B')+R(0,h/4,w,h/2,'#F1BF00'),
      tr=R(0,0,w,h,'#E30A17')+f'<circle cx="{.5*G}" cy="{h/2}" r="{.25*G}" fill="#fff"/><circle cx="{.5625*G}" cy="{h/2}" r="{.2*G}" fill="#E30A17"/><polygon points="{yil((.3625+1/3+.125)*G,h/2,.125*G,math.pi)}" fill="#fff"/>')
    # Birlik Bayragi: 60x30 cizimi, 3:2 kirpma yerine ayni serit kalinliklariyla 45x30 cizilir
    u=h/30;W,H=45,30;dg=math.atan2(H,W)
    F['en']=f'<g transform="scale({u})"><clipPath id="c"><rect width="{W}" height="{H}"/></clipPath><clipPath id="t"><path d="M{W/2} {H/2} H{W} V{H} Z M{W/2} {H/2} V{H} H0 Z M{W/2} {H/2} H0 V0 Z M{W/2} {H/2} V0 H{W} Z"/></clipPath><g clip-path="url(#c)"><rect width="{W}" height="{H}" fill="#012169"/><path d="M0 0 L{W} {H} M{W} 0 L0 {H}" stroke="#fff" stroke-width="6"/><path d="M0 0 L{W} {H} M{W} 0 L0 {H}" clip-path="url(#t)" stroke="#C8102E" stroke-width="4"/><path d="M{W/2} 0 V{H} M0 {H/2} H{W}" stroke="#fff" stroke-width="10"/><path d="M{W/2} 0 V{H} M0 {H/2} H{W}" stroke="#C8102E" stroke-width="6"/></g></g>'
    for ad,s in F.items():
        a=np.asarray(ciz(s,w,h).convert('RGB')).astype('f4')/255;x=np.linspace(0,1,w)[None,:];y=np.linspace(0,1,h)[:,None]
        f=2*math.pi*(1.55*x+.18*y)+.5;a=a*(1+.13*np.sin(f)+.05*np.sin(2.3*f+1))[...,None]+.05*np.clip(np.sin(f),0,1)[...,None]**3;a=np.clip(a,0,1)   # hafif kumas dalgasi
        kr,sx=70,170;m=Image.new('L',(w,h),0)
        from PIL import ImageDraw
        ImageDraw.Draw(m).rounded_rectangle((0,0,w-1,h-1),kr,fill=255);q=np.dstack([a*255,np.asarray(m)]).astype('u1');M=np.float32([[1,-sx/h,sx],[0,1,0]]);q[np.asarray(m)==0,:3]=q[h//2,3,:3]
        z=cv2.warpAffine(q,M,(w+sx,h),flags=cv2.INTER_AREA,borderMode=cv2.BORDER_CONSTANT);q=Image.fromarray(z);k=178/q.width;q=q.resize((178,round(q.height*k)),Image.LANCZOS);c=Image.new('RGBA',(180,120));c.paste(q,(1,(120-q.height)//2));c.save(f'bayrak/{ad}.png')
ARAC=dict(alaz_x1='ALAZ X1',kuzgun_s9='KUZGUN S9',poyraz_zr='POYRAZ ZR',safak_v10='ŞAFAK V10',tufan_k8='TUFAN K8',pars_400='KARAKURT 400',ayaz_gt='AYAZ GT',kivilcim_88='KIVILCIM 88',yildirim_hb='YILDIRIM HB',doruk_20t='SERAP T',zumrut_r='ZÜMRÜT R',koray_v8='KORAY V8',yanki_q='KARAYEL Q',ruzgar_s='LODOS R',bozkurt_x='BOZKURT X',ada_rs='ADA RS',sarnic_16='SARNIÇ 16',kordon_6='KORDON 6',volkan_8='VOLKAN 8',simsek_r='ŞİMŞEK R',yakamoz_gt='YAKAMOZ GT')
def ekran():
    """768x435: yazilar kenardan en az 36 px iceride"""
    os.makedirs('ekran',exist_ok=True)
    for i,(c,ad) in enumerate(ARAC.items()):
        r=np.random.default_rng(i+3);g=f'<rect width="768" height="435" fill="#0A0C12"/><rect x="384" y="104" width="348" height="260" rx="16" fill="#10141D"/>'
        g+=f'<clipPath id="m"><rect x="384" y="104" width="348" height="260" rx="16"/></clipPath><g clip-path="url(#m)" fill="none" stroke-linecap="round" stroke-linejoin="round"><path d="M560 90 Q{600+r.integers(-20,20)} 180 {640+r.integers(-20,20)} 230 T760 330 V90 Z" fill="#122338"/>'
        for k in range(7):y=90+k*46+r.integers(-8,8);x=380+k*58;g+=f'<path d="M370 {y} L750 {y+r.integers(20,60)} M{x} 90 L{x-r.integers(20,70)} 380" stroke="#252C3A" stroke-width="{[5,3][k%2]}"/>'
        p=[(420+r.integers(0,30),340)];xs=np.linspace(470,690,5);ys=[300,250,210,170,140]
        for x,y in zip(xs,ys):p.append((x+r.integers(-14,14),y+r.integers(-20,20)))
        d=f'M{p[0][0]} {p[0][1]} '+' '.join(f'L{x:.0f} {y:.0f}' for x,y in p[1:]);k=p[2];e=p[-1]
        g+=f'<path d="{d}" stroke="#5A2408" stroke-width="15"/><path d="{d}" stroke="{T}" stroke-width="8"/><circle cx="{e[0]:.0f}" cy="{e[1]:.0f}" r="10" fill="{B}" stroke="{T}" stroke-width="5"/></g><g transform="translate({k[0]:.0f} {k[1]:.0f}) rotate(48)"><path d="M0 -19 L14 14 L0 6 L-14 14 Z" fill="{B}" stroke="{S}" stroke-width="3"/></g>'
        cx,cy,R=196,240,118;n=30;v=.30+.05*(i%5)
        for k in range(n):
            a=math.radians(-225+270*k/(n-1));u=k/(n-1);f=(T if u<v else ('#5B1A12' if u>.82 else '#2B3242'));g+=f'<path d="M{cx+R*math.cos(a):.1f} {cy+R*math.sin(a):.1f} L{cx+(R-22)*math.cos(a):.1f} {cy+(R-22)*math.sin(a):.1f}" stroke="{f}" stroke-width="8" stroke-linecap="round"/>'
        g+=lr(cx,cy-6,44)+f'<text x="{cx}" y="{cy+78}" font-family="Montserrat" font-weight="700" font-size="21" text-anchor="middle" fill="#AEB6C4">x1000 rpm</text>'
        g+=f'<text x="40" y="70" {FN} font-size="42" fill="{B}">{ad}</text><text x="728" y="68" font-family="Montserrat" font-weight="700" font-size="32" text-anchor="end" fill="#AEB6C4">23:34</text><path d="M40 88 H728" stroke="#2B3242" stroke-width="3"/><path d="M40 88 H150" stroke="{T}" stroke-width="5"/><text x="384" y="405" font-family="Montserrat" font-weight="700" font-size="22" fill="#AEB6C4">İSTANBUL</text><text x="728" y="405" {FN} font-size="22" text-anchor="end" fill="{T}">SPOR</text>'
        ciz(g,768,435,2).resize((768,435),Image.LANCZOS).convert('RGB').save(f'ekran/{c}.png')
def kabart(m,renk,b=9,k0=.60,k1=.33):
    import rozet as RZ
    h,w=m.shape;d=cv2.distanceTransform((m>.5).astype('u1'),cv2.DIST_L2,5);z=cv2.GaussianBlur((np.where(d<b,np.sqrt(np.clip(1-(1-np.clip(d/b,0,1))**2,0,1))*b,b)).astype('f4'),(0,0),1.8);gx=cv2.Sobel(z,cv2.CV_32F,1,0,ksize=3)/8;gy=cv2.Sobel(z,cv2.CV_32F,0,1,ksize=3)/8
    n=np.dstack([-gx,gy,np.ones_like(gx)]);n/=np.linalg.norm(n,axis=2,keepdims=True);r=np.dstack([2*n[...,2]*n[...,0],2*n[...,2]*n[...,1],2*n[...,2]**2-1])
    ys=np.where(m.max(1)>.5)[0];Y=(np.mgrid[0:h,0:w][0]-ys[0])/(ys[-1]-ys[0]);r[...,1]+=(.5-Y)*.9;v=np.clip(RZ.ort(r),0,2.2)[...,None];return np.clip((k0+k1*v)*np.array(renk),0,1.15)
def baslik():
    os.makedirs('baslik',exist_ok=True);z=Image.open('ham/baslik.png').convert('RGB');W,H=z.size;a=np.asarray(z).astype('f4')/255
    Y,X=np.mgrid[0:H,0:W].astype('f4');k=np.exp(-((X-W/2)/1050)**4)*np.clip(1-(Y-470)/160,0,1);a*=(1-.50*k)[...,None];a*=(1-.55*np.clip((Y-930)/110,0,1)*np.exp(-((X-W/2)/420)**4))[...,None]
    e=np.asarray(Image.open(os.path.join(K,'unity_isareti.png')).convert('RGBA')).astype('f4')/255
    for ad,t2 in(('title_card','SOKAK YARIŞLARI'),('title_card_en','STREET RACING')):
        c=a.copy();ox,oy,s=W/2-1004*.65,96,.65;gr=lambda q:f'<g transform="translate({ox} {oy}) scale({s})">{q}</g>';M=lambda q:np.asarray(ciz(gr(q),W,H))[...,3].astype('f4')/255
        m1=M(f'<text x="1000" y="352" {FN} font-size="300" text-anchor="middle" letter-spacing="-6" fill="#fff">ISTANBUL</text>');mn=M(P([(316,4),(374,54),(296,104),(238,54)],'#fff'));mb=M(P([(222,398),(1826,398),(1786,566),(182,566)],'#fff'));m2=M(f'<text x="1003" y="527" {FN} font-size="126" text-anchor="middle" letter-spacing="7" fill="#fff">{t2}</text>')
        tum=np.maximum.reduce([m1,mn,mb]);g=cv2.GaussianBlur(np.roll(tum,(9,4),(0,1)),(0,0),12);c*=(1-.75*g)[...,None]
        for m,r,b,k0,k1 in((m1,(.95,.97,1.),9,.60,.33),(mn,(1.,.42,.10),6,.88,.13),(mb,(1.,.42,.10),6,.88,.13)):c=c*(1-m[...,None])+kabart(m,r,b,k0,k1)*m[...,None]
        c=c*(1-m2[...,None])+np.array([.045,.048,.062])*m2[...,None]
        l=np.asarray(ciz(lr(W/2,78,50,S,B,T),W,H)).astype('f4')/255;c=c*(1-l[...,3:])+l[...,:3]*l[...,3:]
        h,w=e.shape[:2];x,y=(W-w)//2,H-h-26;q=c[y:y+h,x:x+w];c[y:y+h,x:x+w]=q*(1-e[...,3:])+e[...,:3]*e[...,3:]
        Image.fromarray((np.clip(c,0,1)*255+.5).astype('u1')).save(f'baslik/{ad}.png')
if __name__=='__main__':
    for a in sys.argv[1:] or ['cikartma','bayrak','ekran','baslik']:globals()[a]()
