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
if __name__=='__main__':yap()
