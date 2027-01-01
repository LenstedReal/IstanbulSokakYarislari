"""uygulama ikonu + yazi logosu: sade, parlama yok. python3 logo.py"""
import subprocess,io,sys
from PIL import Image,ImageDraw,ImageFilter
MUR='#14151B'
def svg(s,w=1024,h=1024):return Image.open(io.BytesIO(subprocess.run(['rsvg-convert'],input=f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{s}</svg>'.encode(),capture_output=True,check=True).stdout)).convert('RGBA')
def kopru(c,ince,cx=512,ust=70,yol=690,inis=0,uzat=0):
    """yoldan bakista Bogaz koprusu: iki ayak, iki kusak, kadraj kosesine inen ana halat, kalin ve az sayida aski"""
    s='';a,b=178,238;(q1,q2),(u1,u2)=((330,ust+360),(500,yol)) if inis else ((350,ust+235),(560,ust+345))
    for k in(-1,1):
        s+=f'<polygon points="{cx+k*(a-30)},{ust} {cx+k*(a+30)},{ust} {cx+k*(b+42)},{yol} {cx+k*(b-42)},{yol}" fill="{c}"/>'
        P=lambda t:((1-t)**2*a+2*t*(1-t)*q1+t*t*u1,(1-t)**2*(ust+16)+2*t*(1-t)*q2+t*t*u2)
        s+=f'<path d="M{cx+k*a} {ust+16} Q{cx+k*q1} {q2} {cx+k*u1} {u2}" fill="none" stroke="{c}" stroke-width="22"/>'
        if uzat:s+=f'<path d="M{cx+k*560} {ust+345} L{cx+k*900} {ust+500}" fill="none" stroke="{c}" stroke-width="22" stroke-linecap="round"/>'
        for t in(.42,.72):
            x,y=P(t);s+=f'<rect x="{cx+k*x-5}" y="{y}" width="10" height="{yol-y}" fill="{ince}"/>'
    return s+f'<rect x="{cx-a}" y="{ust+46}" width="{2*a}" height="46" fill="{c}"/><rect x="{cx-a-24}" y="{ust+250}" width="{2*a+48}" height="40" fill="{c}"/>'
def araba(ad,w,x,y):
    q=Image.open(f'logo/araba_{ad}.png');q=q.crop(q.getbbox());q=q.resize((w,int(q.height*w/q.width)),Image.LANCZOS);g=Image.new('RGBA',(1024,1024));g.alpha_composite(q,(max(0,x),y),(max(0,-x),0));return g
def ikon(zem,kc,ki,yol,car,cizgi,G=952):
    im=svg(f'<rect width="1024" height="1024" fill="{zem}"/>{kopru(kc,ki)}<rect y="690" width="1024" height="334" fill="{yol}"/>')
    c=araba(car,G,(1024-G)//2,0);b=c.getbbox();y=952-b[3];c=araba(car,G,(1024-G)//2,y);A=c.getchannel('A')
    # temas golgesi: arabanin kendi alt siluetinden
    g=Image.new('RGBA',im.size);d=ImageDraw.Draw(g);d.ellipse((30,870,994,1000),fill=(0,0,0,190));im.alpha_composite(g.filter(ImageFilter.GaussianBlur(20)))
    g=Image.new('RGBA',im.size);g.paste((0,0,0,255),(0,16),A.crop((0,700,1024,1024)).resize((1024,324)) if 0 else Image.new('L',(1,1)));k=Image.new('L',im.size);k.paste(A.crop((0,820,1024,1024)),(0,832));g=Image.new('RGBA',im.size,(0,0,0,0));g.putalpha(k.filter(ImageFilter.GaussianBlur(8)));im.alpha_composite(g);im.alpha_composite(c);return im
def yazi(t1,t2,c1='#F5F1EA',c2='#F2590D'):
    f="font-family='Montserrat' font-weight='900' font-style='italic'";tr=t1[0]=='İ';t1=t1.replace('İ','I')
    e='<polygon points="316,4 374,54 296,104 238,54" fill="%s"/>'%c2 if tr else ''
    return svg(f'{e}<text x="1000" y="352" {f} font-size="300" text-anchor="middle" letter-spacing="-6" fill="{c1}">{t1}</text><polygon points="222,398 1826,398 1786,566 182,566" fill="{c2}"/><text x="1003" y="527" {f} font-size="126" text-anchor="middle" letter-spacing="7" fill="{MUR}">{t2}</text>',2000,600)
if __name__=='__main__':
    A=ikon('#F2590D',MUR,MUR,'#26272E','siyah','#F5F1EA');B=ikon('#182036','#E9E4DA','#8D93A3','#0D1018','kirmizi','#F2590D');C=ikon('#F3EDE2',MUR,'#8C8A86','#24252C','kirmizi','#F2590D')
    for n,i in zip('ABC',(A,B,C)):i.convert('RGB').save(f'logo/ikon_{n}.png')
    yazi('İSTANBUL','SOKAK YARIŞLARI').save('logo/yazi_tr.png');yazi('ISTANBUL','STREET RACING').save('logo/yazi_en.png')
    # Play one cikan gorsel 1024x500 (saydamsiz)
    f=Image.new('RGBA',(2048,1000),'#182036');a=svg(kopru('#E9E4DA','#8D93A3',cx=512,ust=70,yol=690,inis=1)+f'<rect y="690" width="1024" height="334" fill="#0D1018"/>').resize((1100,1100),Image.LANCZOS)
    d=ImageDraw.Draw(f);d.rectangle((0,741,2048,1000),fill='#0D1018');f.alpha_composite(a,(948,0));f=f.crop((0,0,2048,1000))
    full=Image.open('logo/araba_kirmizi.png');full=full.crop(full.getbbox());w=1010;full=full.resize((w,int(full.height*w/full.width)),Image.LANCZOS);y=960-full.height
    g=Image.new('RGBA',f.size);ImageDraw.Draw(g).ellipse((960,890,2030,990),fill=(0,0,0,200));f.alpha_composite(g.filter(ImageFilter.GaussianBlur(22)));f.alpha_composite(full,(993,y))
    ya=yazi('İSTANBUL','SOKAK YARIŞLARI','#F5F1EA',MUR).copy();q=svg("",1,1)
    t=svg("<text x='1000' y='352' font-family='Montserrat' font-weight='900' font-style='italic' font-size='300' text-anchor='middle' letter-spacing='-6' fill='#F5F1EA'>ISTANBUL</text><polygon points='316,4 374,54 296,104 238,54' fill='#F2590D'/><polygon points='222,398 1826,398 1786,566 182,566' fill='#F2590D'/><text x='1003' y='527' font-family='Montserrat' font-weight='900' font-style='italic' font-size='126' text-anchor='middle' letter-spacing='7' fill='#14151B'>SOKAK YARIŞLARI</text>",2000,600).crop((170,0,1840,600));t=t.resize((880,316),Image.LANCZOS);f.alpha_composite(t,(76,236));f.convert('RGB').resize((1024,500),Image.LANCZOS).save('logo/one_cikan.png')
    # Android katmanli ikon: on katman guvenli alanda (orta %66), arka katman tam dolu
    k=1024;s=.575
    on=Image.new('RGBA',(k,k));c=araba('kirmizi',int(952*s),(k-int(952*s))//2,0);b=c.getbbox();on=araba("kirmizi",int(952*s),(k-int(952*s))//2,752-b[3]);on.save('logo/katman_on.png')
    ar=svg(f'<rect width="1024" height="1024" fill="#182036"/><g transform="translate(217.6 190) scale({s})">{kopru("#E9E4DA","#8D93A3",uzat=1)}</g><rect y="587" width="1024" height="437" fill="#0D1018"/>')
    g=Image.new('RGBA',(k,k));ImageDraw.Draw(g).ellipse((235,705,790,782),fill=(0,0,0,220));ar.alpha_composite(g.filter(ImageFilter.GaussianBlur(16)));ar.convert('RGB').save('logo/katman_arka.png')
