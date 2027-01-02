"""Yol kenari LED panolari: futbol sahasi tarzi alcak serit. Resources/World/led_{runner,lr,oyun_tr,oyun_en}.png (1024x160)"""
import os,numpy as np
from PIL import Image,ImageDraw,ImageFont
K=os.path.abspath(__file__).split('scripts')[0];A=K+'unity-game/Assets/_Project/Resources/';W,H=1024,160;S=2
F=lambda n,s:ImageFont.truetype(A+f'Fonts/Montserrat-{n}.ttf',s*S);TU=(255,100,18);KR=(251,244,230);SY=(14,16,22)
def led(im,ad):       # ince nokta izgarasi: yakindan LED, uzaktan duz okunur
    a=np.asarray(im.convert('RGB').resize((W,H),Image.LANCZOS)).astype('f4');y,x=np.mgrid[0:H,0:W];a*=(.84+.16*((x%4<3)&(y%4<3)))[...,None];a[:3]=a[-3:]=6;Image.fromarray(a.clip(0,255).astype('u1')).save(A+f'World/{ad}.png',optimize=True)
def zemin(a,b):
    t=np.linspace(0,1,W*S)[None,:,None];return Image.fromarray(np.broadcast_to(np.array(a)*(1-t)+np.array(b)*t,(H*S,W*S,3)).astype('u1').copy())
def yap():
    im=zemin((16,92,190),(30,150,230));d=ImageDraw.Draw(im);ic=Image.open(K+'scripts/logo/runner_512.png').convert('RGB').resize((132*S,)*2,Image.LANCZOS);m=Image.new('L',ic.size);ImageDraw.Draw(m).rounded_rectangle((0,0,132*S-1,132*S-1),28*S,fill=255);im.paste(ic,(36*S,14*S),m)
    d.text((196*S,62*S),'İSTANBUL STREET RUNNER',font=F('BlackItalic',56),fill=(255,255,255),anchor='lm');d.text((198*S,118*S),'LENSTEDREAL',font=F('ExtraBoldItalic',30),fill=(255,222,90),anchor='lm');led(im,'led_runner')
    im=zemin((10,10,13),(22,20,24));d=ImageDraw.Draw(im);cx,cy=150*S,80*S;d.polygon([(cx-92*S,cy),(cx,cy-62*S),(cx+92*S,cy),(cx,cy+62*S)],fill=TU);d.text((cx-2*S,cy),'LR',font=F('BlackItalic',62),fill=(255,255,255),anchor='mm');d.text((280*S,80*S),'LENSTEDREAL',font=F('BlackItalic',88),fill=KR,anchor='lm');led(im,'led_lr')
    for dil,t,sz in(('tr','SOKAK YARIŞLARI',54),('en','STREET RACING',60)):
        im=zemin(TU,TU);d=ImageDraw.Draw(im);d.polygon([(0,0),(470*S,0),(430*S,160*S),(0,160*S)],fill=SY);d.text((222*S,80*S),'İSTANBUL',font=F('BlackItalic',74),fill=KR,anchor='mm');d.text((736*S,80*S),t,font=F('BlackItalic',sz),fill=SY,anchor='mm');led(im,'led_oyun_'+dil)

def start():      # start tabelasi: elmas LR logosu ve 3-2-1-GO ekranlari (LED noktali)
    def kaydet(im,ad,w,h):
        a=np.asarray(im.resize((w,h),Image.LANCZOS)).astype('f4');y,x=np.mgrid[0:h,0:w];a*=(.72+.28*((x%8<6)&(y%8<6)))[...,None];Image.fromarray(a.clip(0,255).astype('u1')).save(A+f'World/start_{ad}.png',optimize=True)
    im=Image.new('RGB',(1280,1024),(7,7,9));d=ImageDraw.Draw(im);cx,cy=640,512;D=lambda w,h,c:d.polygon([(cx-w,cy),(cx,cy-h),(cx+w,cy),(cx,cy+h)],fill=c)
    D(610,480,(255,100,18));D(548,431,(12,12,15));D(510,401,(255,100,18));d.text((cx-10,cy),'LR',font=ImageFont.truetype(A+'Fonts/Montserrat-BlackItalic.ttf',400),fill=(255,255,255),anchor='mm');kaydet(im,'logo',640,512)
    for ad,t,zem,ren,sz in(('3','3',(10,8,6),(255,120,16),900),('2','2',(10,8,6),(255,120,16),900),('1','1',(10,8,6),(255,120,16),900),('go','GO!',(6,64,24),(130,255,140),640)):
        im=Image.new('RGB',(1792,1024),zem);ImageDraw.Draw(im).text((880,512),t,font=ImageFont.truetype(A+'Fonts/Montserrat-BlackItalic.ttf',sz),fill=ren,anchor='mm');kaydet(im,ad,896,512)
    y,x=np.mgrid[0:1024,0:1792];k=((x//128+y//128)%2)[...,None]*np.array([235,232,224])+12;kaydet(Image.fromarray(k.clip(0,255).astype('u1')),'bekle',896,512)
def serit():      # tek akan doku: 3 reklam yan yana, 3 satir; her satir bir reklam kaymis (dikey donus)
    for dil in('tr','en'):
        k=[Image.open(A+f'World/led_{n}.png') for n in('runner','oyun_'+dil,'lr')];o=Image.new('RGB',(W*3,H*3))
        for r in range(3):
            for c in range(3):o.paste(k[(c+r)%3],(c*W,(2-r)*H))      # alt satir (v=0) ilk sira
        o.save(A+f'World/led_serit_{dil}.png',optimize=True)
    for n in('runner','oyun_tr','oyun_en','lr'):os.remove(A+f'World/led_{n}.png')
if __name__=='__main__':yap();serit();start()
