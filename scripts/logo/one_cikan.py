"""Play one cikan grafik: 1024x500, 24 bit, saydamsiz. TR + EN"""
import logo_son as L
from logo import svg
from PIL import Image,ImageDraw,ImageFilter
F="font-family='Montserrat' font-weight='900' font-style='italic'"
def yap(t1,t2,ad,nokta,sz2):
    W,H=2048,1000;OX,OY,k=1010,8,.97;yol=OY+L.YOL*k+20
    im=svg(f'<rect width="{W}" height="{H}" fill="{L.LC}"/><rect y="{yol}" width="{W}" height="{H}" fill="{L.YL}"/><g transform="translate({OX} {OY+20}) scale({k})">{L.kopru()}</g>',W,H)
    q=Image.open('logo/araba_kirmizi.png');q=q.crop(q.getbbox());w=850;q=q.resize((w,int(q.height*w/q.width)),Image.LANCZOS);x=int(OX+512*k-w/2);y=910-q.height
    m=Image.new('L',(W,H));ImageDraw.Draw(m).ellipse((x-10,835,x+w+20,950),fill=220);m=m.filter(ImageFilter.GaussianBlur(18));s=Image.new('RGBA',(W,H));s.putalpha(m);im.alpha_composite(s)
    a=Image.new('L',(W,H));a.paste(q.getchannel('A').crop((0,q.height-110,w,q.height)),(x,910-110+13));s=Image.new('RGBA',(W,H));s.putalpha(a.filter(ImageFilter.GaussianBlur(8)));im.alpha_composite(s);im.alpha_composite(q,(x,y))
    e="<polygon points='316,4 374,54 296,104 238,54' fill='#F2590D'/>" if nokta else ''
    t=svg(f"{e}<text x='1000' y='352' {F} font-size='300' text-anchor='middle' letter-spacing='-6' fill='#F5F1EA'>{t1}</text><polygon points='222,398 1826,398 1786,566 182,566' fill='#F2590D'/><text x='1003' y='527' {F} font-size='{sz2}' text-anchor='middle' letter-spacing='7' fill='#14151B'>{t2}</text>",2000,600).crop((170,0,1840,600)).resize((900,323),Image.LANCZOS)
    im.alpha_composite(t,(96,300));o=im.convert('RGB').resize((1024,500),Image.LANCZOS);o.save(ad);return o
O='/mnt/user-data/outputs/'
a=yap('ISTANBUL','SOKAK YARIŞLARI',O+'LR_play_one_cikan_1024x500.png',1,126);b=yap('ISTANBUL','STREET RACING',O+'LR_play_one_cikan_EN_1024x500.png',1,126)
S=Image.new('RGB',(1024,1010));S.paste(a,(0,0));S.paste(b,(0,510));S.save('/tmp/o.png')
