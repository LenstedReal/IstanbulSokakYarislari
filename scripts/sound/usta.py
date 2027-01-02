# NOT: eski ses setinin duzenleyicisi. Yeni set build_all.py ile uretilir; bunu calistirmak yeni sesleri ezer.
#!/usr/bin/env python3
"""Motor / turbo / nitro / alev ses ustalastirmasi. Donguler dairesel islenir: ek yeri duyulmaz.
Kullanim: usta.py  (kaynak: git'teki ilk surum; her calistirmada ayni sonuc)"""
import glob,io,os,subprocess,sys,wave,numpy as np
H=os.path.dirname(os.path.abspath(__file__));KOK=os.path.abspath(H+'/../..');A='unity-game/Assets/_Project/Resources/Audio/';TABAN='cc00117'
def oku(p):
    w=wave.open(io.BytesIO(subprocess.run(['git','-C',KOK,'show',f'{TABAN}:{p}'],capture_output=True,check=True).stdout));return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,w.getnchannels())[:,0]/32768.,w.getframerate()
def yaz(p,x,r):
    d=np.random.default_rng(1).random(len(x))-np.random.default_rng(2).random(len(x));w=wave.open(KOK+'/'+p,'wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(r);w.writeframes(np.clip(np.round(x*32767+d),-32768,32767).astype('<i2').tobytes());w.close()
def eq(x,r,nok):           # nok: (Hz, dB) egrisi; faz kaymaz
    f=np.fft.rfftfreq(len(x),1/r);g=np.interp(np.log2(np.maximum(f,10)),[np.log2(a) for a,_ in nok],[b for _,b in nok]);return np.fft.irfft(np.fft.rfft(x)*10**(g/20),len(x))
def oda(n,r,sure,tok,seed): # kisa sokak / egzoz govdesi yankisi
    g=np.random.default_rng(seed);t=np.arange(min(n,int(sure*r)))/r;h=g.standard_normal(len(t))*np.exp(-t/(sure/5));f=np.fft.rfftfreq(len(t),1/r);h=np.fft.irfft(np.fft.rfft(h)/(1+(f/tok)**2),len(t));h[:int(.004*r)]=0
    for d,k in((.0071,.9),(.0123,-.6),(.0191,.45),(.0307,.3)):
        i=int(d*r)
        if i<len(h):h[i]+=k*abs(h).max()*3
    o=np.zeros(n);o[:len(h)]=h/np.sqrt((h**2).sum());return o
kon=lambda x,h:np.fft.irfft(np.fft.rfft(x)*np.fft.rfft(h),len(x))
def doy(x,k):return np.tanh(k*x)/np.tanh(k)
rms=lambda x:np.sqrt((x**2).mean())
def dongu(x,r,nok,isl,sur,seed):
    y=eq(x,r,nok);y=y/abs(y).max();y=doy(y,sur);y=y+kon(y,oda(len(y),r,.22,2600,seed))*isl
    t=np.arange(len(y))/len(y);g=np.random.default_rng(seed);m=sum(a*np.sin(2*np.pi*(k*t+g.random())) for k,a in((2,.018),(3,.014),(7,.012),(11,.010)));y=y*(1+m)     # kucuk canlilik: makine gibi duz durmaz
    y=eq(y,r,((10,-30),(28,-3),(45,0),(20000,0)));y*=rms(x)/rms(y);p=abs(y).max();return y*min(1,.80/p)
def tek(x,r,nok,isl,sur,seed,uz=.25,tep=None):
    tep=tep or abs(x).max();n=len(x)+int(uz*r);z=np.zeros(n);z[:len(x)]=x;y=eq(z,r,nok);y/=abs(y).max()+1e-9;y=doy(y,sur);y=y+kon(y,oda(n,r,.30,3200,seed))*isl;s=int(.06*r);y[-s:]*=np.linspace(1,0,s)**2;y[:int(.0015*r)]*=np.linspace(0,1,int(.0015*r));return y/abs(y).max()*tep
GOV=((20,-12),(45,1),(90,3.5),(180,2),(450,0),(1200,-1),(3000,-2),(5500,-4.5),(9000,-9),(16000,-18))
YUK=((20,-14),(60,1),(140,2.5),(400,1),(1400,0),(3200,.5),(6500,-3),(10000,-8),(16000,-16))
TUR=((20,-40),(250,-14),(900,-2),(2500,1.5),(5500,1),(9000,-3),(16000,-10))
ALV=((20,-8),(50,4),(110,5),(260,2),(900,0),(2600,1),(6000,-2),(12000,-8))
NIT=((20,-10),(45,4),(95,4),(300,0),(1400,1),(4200,1.5),(8500,-1),(16000,-8))
def main():
    n=0
    for i,p in enumerate(sorted(glob.glob(KOK+'/'+A+'Engine/*/*.wav')+glob.glob(KOK+'/'+A+'Sfx/*.wav'))):
        q=os.path.relpath(p,KOK);b=os.path.basename(p)[:-4];x=None
        if '/Engine/' in p and b.startswith(('idle','onload','offload','limiter')):
            x,r=oku(q);y=dongu(x,r,GOV if b in('idle','onload_low','offload_low') else YUK,.16 if 'offload' not in b else .22,1.5 if 'onload' in b else 1.15,i)
            ek=abs(y[0]-y[-1]);ic=np.percentile(abs(np.diff(y)),99.5);assert ek<=max(ic*1.6,.02),(q,ek,ic)
        elif b=='turbo_spool':x,r=oku(q);y=dongu(x,r,TUR,.12,1.2,i)
        elif b.startswith('backfire'):x,r=oku(q);y=tek(x,r,ALV,.30,2.4,i,.30)
        elif b.startswith('blowoff'):x,r=oku(q);y=tek(x,r,TUR,.20,1.4,i,.18)
        elif b.startswith('nitro'):x,r=oku(q);y=tek(x,r,NIT,.24,2.0,i,.35)
        elif b.startswith(('shift','screech','tire_screech')) and not b.startswith('shiftperfect'):x,r=oku(q);y=tek(x,r,((20,-10),(60,2),(160,2),(600,0),(2500,0),(6000,-2),(12000,-8)),.16,1.3,i,.12)
        if x is None:continue
        assert np.isfinite(y).all() and abs(y).max()<.99;yaz(q,y,r);n+=1
    print(n,'ses yenilendi')
main()
