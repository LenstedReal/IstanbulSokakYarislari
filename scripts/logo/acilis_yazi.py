#!/usr/bin/env python3
"""Acilis filminin ustune oyunun cizdigi baslik parcalari (golgeli, saydam, 2048 px).
Cikti: Resources/UI/Brand/title_ust.png, title_bant_{tr,en}.png"""
import os,sys
H0=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,H0)
from logo import svg
from PIL import Image,ImageFilter
B=H0+'/../../unity-game/Assets/_Project/Resources/UI/Brand/';TU,KR='#FF6412','#FBF4E6';F="font-family='Montserrat' font-weight='900' font-style='italic'"
K=1650/760
def golge(q,r,g,p):
    o=Image.new('RGBA',(q.width+2*p,q.height+2*p),(4,6,18,255));m=Image.new('L',o.size);m.paste(q.getchannel('A'),(p,round(p*1.175)));o.putalpha(m.filter(ImageFilter.GaussianBlur(r)).point(lambda v:int(v*g)));o.alpha_composite(q,(p,p));return o
def yaz(q,ad):
    q=golge(q,10*K,.8,round(40*K));q=q.resize((2048,round(q.height*2048/q.width)),Image.LANCZOS);q.save(B+ad,optimize=True);print(ad,q.size)
yaz(svg(f"<polygon points='316,2 384,60 292,118 224,60' fill='{TU}'/><text x='1000' y='364' {F} font-size='300' text-anchor='middle' letter-spacing='-6' fill='{KR}'>ISTANBUL</text>",2000,420),'title_ust.png')
for d,t,sz in(('en','STREET RACING',138),('tr','SOKAK YARIŞLARI',126)):
    yaz(svg(f"<polygon points='222,4 1826,4 1786,184 182,184' fill='{TU}'/><text x='1003' y='{94+sz*.36:.0f}' {F} font-size='{sz}' text-anchor='middle' letter-spacing='6' fill='#12141C'>{t}</text>",2000,190),f'title_bant_{d}.png')
