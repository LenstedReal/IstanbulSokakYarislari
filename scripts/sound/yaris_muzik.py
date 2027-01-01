"""Yaris muzigi: 142 BPM, 24 olcu, dikissiz dongu. Tumu sentez (numpy + scipy). python3 yaris_muzik.py cikis.wav"""
import sys,wave,numpy as np
from scipy import signal
R=48000;BPM=142.;b=60/BPM;S16=b/4;BAR=24;N=int(round(BAR*4*b*R));g=np.random.default_rng(34)
L=np.zeros((N,2));kuru=np.zeros((N,2))
def koy(h,a,t,k=1.,p=0.):
    i=int(t*R)%N;a=np.asarray(a);idx=(i+np.arange(len(a)))%N;np.add.at(h[:,0],idx,a*k*np.sqrt(.5*(1-p))*1.414);np.add.at(h[:,1],idx,a*k*np.sqrt(.5*(1+p))*1.414)
T=lambda s:np.arange(int(s*R))/R
f=lambda m:440*2**((m-69)/12)
def lp(x,c,q=.9,o=2):b_,a_=signal.butter(o,min(c,R*.45)/(R/2));return signal.lfilter(b_,a_,x)
def hp(x,c,o=2):b_,a_=signal.butter(o,c/(R/2),'high');return signal.lfilter(b_,a_,x)
def saw(fr,t,ph=0):   # bant sinirli
    k=np.arange(1,min(60,int(16000/fr))+1);y=np.zeros_like(t)
    for n in k:y+=np.sin(2*np.pi*fr*n*t+ph*n)/n
    return y*.6
def kick():t=T(.32);return np.tanh((np.sin(2*np.pi*(46*t+ (150/38)*(1-np.exp(-t*38))))*np.exp(-t*8.5)+hp(g.normal(0,1,len(t)),3000)*np.exp(-t*260)*.25)*1.9)
def clap():
    t=T(.26);x=np.zeros(len(t))
    for d in(0,.011,.021):i=int(d*R);x[i:]+=g.normal(0,1,len(t)-i)*np.exp(-t[:len(t)-i]*(95 if d<.02 else 17))
    sos=signal.butter(2,[900/(R/2),6500/(R/2)],'band',output='sos');return signal.sosfilt(sos,x)*.55
def hat(d):t=T(d*3);return hp(g.normal(0,1,len(t)),8000,4)*np.exp(-t/d*2.2)*.3
def tom(m):t=T(.3);return np.sin(2*np.pi*(f(m)*t+3*(1-np.exp(-t*22))))*np.exp(-t*9)*.7
KI=[kick() for _ in range(2)];CL=[clap() for _ in range(3)];H=[hat(.03) for _ in range(6)];OH=[hat(.12) for _ in range(3)]
kok=[38,38,34,36, 38,38,41,37]      # D D Bb C / D D F C#(hicaz gerilim)
bnot=[0,0,12,0, 0,10,0,12, 0,0,12,0, 7,0,10,12]
arp=[0,7,12,15, 7,12,19,15, 12,7,15,12, 19,15,12,7]
bas=np.zeros((N,2));ped=np.zeros((N,2));ez=np.zeros((N,2));gate=np.ones(N)
for bar in range(BAR):
    bol=bar//8;r=kok[bar%8];t0=bar*4*b
    if not(bar%8==7 and False):
        for q in range(4):
            if bol==1 and bar%8<2 and q%2:continue
            koy(kuru,KI[q%2],t0+q*b,.95)
            i=int((t0+q*b)*R);n=int(b*.92*R);e=1-.78*np.exp(-np.arange(n)/R*11);ix=(i+np.arange(n))%N;gate[ix]=np.minimum(gate[ix],e)
    for q in(1,3):koy(kuru,CL[(bar+q)%3],t0+q*b,.62)
    if bar%4==3:koy(kuru,CL[0],t0+3.75*b,.4)
    for s in range(16):
        if s%4==2:koy(kuru,OH[(bar+s)%3],t0+s*S16,.42,.25)
        elif bol!=1 or s%2==0:koy(kuru,H[(s*5+bar)%6],t0+s*S16+(.006 if s%2 else 0),.30+.12*(s%4==0),-.3 if s%2 else .15)
    for s in range(16):
        n=r+bnot[s]-(0 if r>36 else 0);t=T(S16*.92);cut=380+1500*(.5-.5*np.cos(2*np.pi*(bar+s/16)/8))+500*bol
        x=saw(f(n),t)+.6*saw(f(n)*1.006,t,1)+.9*np.sin(2*np.pi*f(n-12)*t);x=lp(x,cut)*np.minimum(1,t/.003)*np.exp(-t*7)*np.minimum(1,(t[-1]-t)/.006);koy(bas,np.tanh(x*1.5)*.5,t0+s*S16,.62)
    if bol!=1 or bar%8>=4:
        for s in range(16):
            n=r+36+arp[(s+bar*3)%16];n+= -1 if (r==37 and (n-r)%12==3 and 0) else 0;t=T(.22);x=lp(saw(f(n),t)*.5+np.sign(np.sin(2*np.pi*f(n)*t))*.2,2600+1200*np.sin(bar*.8+s*.3))*np.exp(-t*15)*np.minimum(1,t/.002)
            koy(ez,x,t0+s*S16,.20 if s%3 else .30,.55*np.sin(s*1.9))
    t=T(4*b+.35);mj={34:(0,7,12,16),36:(0,7,12,16),41:(0,7,12,16),37:(0,4,7,10)}.get(r,(0,7,12,15))
    for j,a in enumerate(mj):
        for d in(-.07,.07):koy(ped,lp(saw(f(r+24+a+d),t,j),900+700*bol)*np.minimum(1,t/.25)*np.minimum(1,(t[-1]-t)/.35),t0,.052,d*9)
# ana ezgi (3. bolum): hicaz renkli kisa motif
mel=[(0,74,3),(3,75,1),(4,74,2),(6,72,2),(8,74,4),(12,69,4),(16,70,3),(19,72,1),(20,74,2),(22,70,2),(24,72,4),(28,69,4),(32,74,3),(35,75,1),(36,78,2),(38,75,2),(40,74,4),(44,72,4),(48,77,3),(51,75,1),(52,74,4),(56,73,4),(60,76,2),(62,73,2)]
for tk in(16,):
    for of in(0,64):
        for s,m,l in mel:
            t=T(l*S16+.10);v=1+.004*np.sin(2*np.pi*5.5*t)*np.minimum(1,t/.25);ph=np.cumsum(f(m)*v)/R;x=sum(np.sin(2*np.pi*n*ph)/n for n in range(1,18))*.5;x=lp(x,3400)*np.minimum(1,t/.008)*np.minimum(1,(t[-1]-t)/.09)*(.65+.35*np.exp(-t*4));koy(ez,x,(tk*16+s+of)*S16,.26,.12)
# gecis dolgulari ve yukselis
for bar in(7,15,23):
    for k,(s,m) in enumerate([(8,50),(9,50),(10,47),(12,45),(13,45),(14,43),(15,41)]):koy(kuru,tom(m),(bar*16+s)*S16,.55,.5-k*.16)
for e in(8,16,24):
    n=int(2*4*b*R);u=np.arange(n)/n;x=hp(g.normal(0,1,n),900)*u**2.6*.20;koy(kuru,x*np.minimum(1,(1-u)*60),(e-2)*4*b,1)
    t=T(2.2);koy(kuru,hp(g.normal(0,1,len(t)),3500)*np.exp(-t*2.2)*.22,(e%24)*4*b,1)
def eko(h,sn,k,n):
    o=h.copy()
    for i in range(1,n+1):y=np.roll(h,int(i*sn*R),0)*k**i;o+=y[:,::-1] if i%2 else y
    return o
def oda(h):
    n=int(1.3*R);ir=g.normal(0,1,(n,2))*np.exp(-np.arange(n)/R*5.2)[:,None];ir=np.stack([hp(lp(ir[:,c],5200),260) for c in(0,1)],1);ir/=np.sqrt((ir**2).sum(0))
    F=np.fft;return np.stack([F.irfft(F.rfft(h[:,c])*F.rfft(ir[:,c],N),N) for c in(0,1)],1)
ez=eko(ez,3*S16,.38,3);G=gate[:,None];mus=bas*G+ped*G+ez*(.45+.55*G);m=kuru+mus+oda(ez*.35+ped*.3+kuru*.05)*.5*G
m=np.stack([hp(np.r_[m[-R:,c],m[:,c]],32)[R:] for c in(0,1)],1)
m/=np.sqrt((m**2).mean())/.2;m=np.tanh(m*1.15);m*=.84/abs(m).max()
w=wave.open(sys.argv[1],'wb');w.setnchannels(2);w.setsampwidth(2);w.setframerate(R);w.writeframes((m*32767).astype('<i2').tobytes());w.close()
print(round(N/R,2),'sn; rms',round(float(20*np.log10(np.sqrt((m**2).mean()))),1),'dB; dongu eki',abs(m[0]-m[-1]).max().round(3))
