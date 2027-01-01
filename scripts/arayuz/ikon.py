"""3.0 simge seti: 47+1 simge, tek cizgi dili. a=turuncu b=beyaz k=koyu oyuk. python3 ikon.py"""
import math,os,subprocess,json
def cok(n,r,cx=50,cy=50,a0=-90,r2=None):
    q=[];m=n*(2 if r2 else 1)
    for i in range(m):
        a=math.radians(a0+i*360/m);z=r2 if(r2 and i%2) else r;q.append(f'{cx+z*math.cos(a):.2f},{cy+z*math.sin(a):.2f}')
    return ' '.join(q)
def disli(n,r,rk,cx=50,cy=50,w=.5):
    q=[]
    for i in range(n):
        for d,z in((-w*.62,r),(-w*.42,rk),(w*.42,rk),(w*.62,r)):
            a=2*math.pi*(i+d)/n-math.pi/2;q.append(f'{cx+z*math.cos(a):.2f},{cy+z*math.sin(a):.2f}')
    return f'<polygon points="{" ".join(q)}"/>'
def cizgi(d,c='b',w=8,ek=''):return f'<path d="{d}" fill="none" stroke="url(#{c})" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round" {ek}/>'
def dol(s,c='b'):return f'<g fill="url(#{c})">{s}</g>'
def oyuk(s):return f'<g fill="#101218">{s}</g>'
def oc(d,w=5):return f'<path d="{d}" fill="none" stroke="#101218" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"/>'
R=lambda x,y,w,h,r=3,e='':f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" {e}/>'
O=lambda x,y,r:f'<circle cx="{x}" cy="{y}" r="{r}"/>'
G=lambda p:f'<polygon points="{p}"/>'
Y=lambda d:f'<path d="{d}"/>'
def dama(x,y,s,nx,ny):return ''.join(R(x+i*s,y+j*s,s,s,0) for i in range(nx) for j in range(ny) if(i+j)%2==0)
araba='M12 62 L17 48 Q19 44 24 43 L32 30 Q34 27 39 27 L61 27 Q66 27 68 30 L76 43 Q81 44 83 48 L88 62 L88 78 Q88 81 85 81 L78 81 Q75 81 75 78 L75 74 L25 74 L25 78 Q25 81 22 81 L15 81 Q12 81 12 78 Z'
camI='M31 43 L38 33 L62 33 L69 43 Z'
far=G('19,54 33,57 31,62 18,61')+G('81,54 67,57 69,62 82,61')
def jeton(cx,cy,r,on=1):   # LR yaris jetonu: tirtikli celik kenar, turuncu yuz, beyaz elmas
    q=r*.99;k=''.join(f'{"M" if i==0 else "L"}{cx+(r if i%2 else r*.95)*math.cos(math.pi*i/30):.2f} {cy+(r if i%2 else r*.95)*math.sin(math.pi*i/30):.2f} ' for i in range(60))+'Z'
    return dol(f'<path d="{k}"/>','b' if on else 'k3')+oyuk(O(cx,cy,r*.80))+dol(O(cx,cy,r*.74),'a' if on else 'k2')+(f'<g fill="#101218" stroke="#fff" stroke-width="{r*.07}" stroke-linejoin="round">{G(f"{cx},{cy-r*.44} {cx+r*.58},{cy} {cx},{cy+r*.44} {cx-r*.58},{cy}")}</g>'+f'<text x="{cx-r*.02}" y="{cy+r*.17}" font-family="Montserrat" font-weight="900" font-style="italic" font-size="{r*.44}" text-anchor="middle" fill="#fff">LR</text>' if on else '')
def kucuk(sc,x,y):return f'<g transform="translate({x} {y}) scale({sc})">'+dol(Y(araba),'a')+oyuk(Y(camI)+far)+'</g>'
kasa=lambda c:dol(G('14,42 24,28 76,28 86,42 86,78 80,84 20,84 14,78'),c)
I=dict(
agirlik=dol(Y('M24 40 L76 40 L88 86 L12 86 Z'))+cizgi('M38 38 A14 14 0 1 1 62 38','a',8)+oyuk(f'<text x="50" y="74" font-family="Montserrat" font-weight="900" font-style="italic" font-size="26" text-anchor="middle">KG</text>'),
altin=dol(G('50,14 98,50 50,86 2,50'),'s')+oyuk(G('50,23 86,50 50,77 14,50'))+dol(G('50,28 79.5,50 50,72 20.5,50'),'s')+'<g fill="#fff" opacity=".45">'+G('50,14 98,50 86,50 50,23')+G('50,28 50,50 20.5,50')+'</g><text x="49.4" y="57.4" font-family="Montserrat" font-weight="900" font-style="italic" font-size="21" text-anchor="middle" fill="#3A2400">LR</text>',
anahtar=dol(Y('M70 10 L58 22 L62 38 L78 42 L90 30 Q94 48 80 55 Q72 59 63 56 L32 87 Q24 94 16 86 Q8 78 15 70 L46 39 Q42 28 48 19 Q56 8 70 10 Z'))+dol(O(23,79,5),'k')+dol(G('10,22 20,12 34,26 34,34 26,34'),'a')+dol(G('60,68 68,60 88,80 80,88'),'a'),
arti=dol(G('42,14 62,14 58,42 86,42 83,60 55,60 51,86 31,86 35,60 14,60 17,42 38,42'),'a'),
ates=dol(Y('M54 6 Q60 26 74 38 Q88 52 84 68 Q78 92 50 94 Q22 92 16 68 Q14 50 28 36 Q30 48 38 50 Q34 26 54 6 Z'),'a')+dol(Y('M52 44 Q54 56 62 62 Q70 70 66 80 Q62 90 50 90 Q38 90 35 79 Q33 68 42 60 Q44 66 48 66 Q46 54 52 44 Z')),
ayarlar=dol(disli(8,30,42))+dol(O(50,50,15),'k')+dol(O(50,50,8),'a'),
bahis=dol('<ellipse cx="38" cy="78" rx="30" ry="12"/>'+R(8,34,60,44,0)+'<ellipse cx="38" cy="34" rx="30" ry="12"/>')+oc('M8 48 Q12 60 38 60 Q64 60 68 48 M8 62 Q12 74 38 74 Q64 74 68 62',4)+oyuk('<ellipse cx="38" cy="34" rx="22" ry="8"/>')+dol('<ellipse cx="38" cy="34" rx="19.5" ry="6.4"/>','a')+oyuk(O(70,66,29))+jeton(70,66,26),
bayrak=cizgi('M22 10 L22 92','a',8)+dol(Y('M26 14 Q44 4 60 14 Q76 24 92 14 L92 60 Q76 70 60 60 Q44 50 26 60 Z'))+'<clipPath id="cb"><path d="M26 14 Q44 4 60 14 Q76 24 92 14 L92 60 Q76 70 60 60 Q44 50 26 60 Z"/></clipPath><g clip-path="url(#cb)">'+oyuk(dama(26,4,13.2,5,5))+'</g>',
boya=dol(Y('M86 8 Q94 14 88 22 L58 60 L44 48 L78 10 Q82 5 86 8 Z'))+dol(Y('M40 52 L54 64 Q56 84 36 90 Q20 94 8 86 Q20 82 22 70 Q24 54 40 52 Z'),'a'),
ecu=dol(R(24,24,52,52,6))+cizgi('M36 22 V10 M50 22 V10 M64 22 V10 M36 90 V78 M50 90 V78 M64 90 V78 M22 36 H10 M22 50 H10 M22 64 H10 M90 36 H78 M90 50 H78 M90 64 H78','a',6)+oyuk(R(35,35,30,30,3))+dol(G('53,37 41,52 49,52 46,63 59,47 51,47'),'a'),
egzoz=cizgi('M4 30 H20 L34 44','b',10)+dol(Y('M34 28 H74 Q82 28 82 36 V68 Q82 76 74 76 H34 Q26 76 26 68 V36 Q26 28 34 28 Z'))+dol(R(34,28,7,48,0)+R(67,28,7,48,0),'k3')+oyuk(f'<text x="54" y="59" font-family="Montserrat" font-weight="900" font-style="italic" font-size="17" text-anchor="middle">LR</text>')+dol(R(80,36,16,13,3)+R(80,55,16,13,3),'a')+oyuk('<ellipse cx="95" cy="42.5" rx="3" ry="5"/><ellipse cx="95" cy="61.5" rx="3" ry="5"/>'),
eksi=dol(G('17,41 86,41 83,59 14,59'),'a'),
envanter=dol(R(10,40,80,46,5))+dol(G('18,18 82,18 92,36 8,36'),'a')+oyuk(R(36,50,28,12,4)),
etkinlik=dol(R(12,20,76,68,7))+dol(Y('M12 38 L12 27 Q12 20 19 20 L81 20 Q88 20 88 27 L88 38 Z'),'a')+cizgi('M32 10 V28 M68 10 V28','b',8)+oyuk(G(cok(5,19,50,64,-90,8))),
garaj=dol(G('50,8 94,34 94,90 82,90 82,42 18,42 18,90 6,90 6,34'))+cizgi('M26 50 H74','a',5)+kucuk(.56,22,45),
gunluk_odul=dol(R(12,20,76,68,7))+dol(Y('M12 38 L12 27 Q12 20 19 20 L81 20 Q88 20 88 27 L88 38 Z'),'a')+cizgi('M32 10 V28 M68 10 V28','b',8)+oc('M33 64 L46 76 L69 50',9),
hediye=dol(R(14,48,72,42,4))+dol(R(8,32,84,18,4),'a')+dol(R(43,32,14,58,0),'a')+cizgi('M50 30 Q24 30 27 17 Q32 6 50 30 Q68 6 73 17 Q76 30 50 30','b',7),
hiz=cizgi('M18 78 A40 40 0 1 1 82 78','b',9)+cizgi('M71 25 A40 40 0 0 1 82 78','a',9)+dol(G('46,58 72,30 56,64'),'a')+dol(O(50,60,8))+dol(R(34,80,32,9,3)),
jant=cizgi('M50 10 A40 40 0 1 1 49.9 10','b',9)+''.join(f'<g transform="rotate({i*72} 50 50)">{dol(G("44,46 47,16 40,14 60,14 53,16 56,46"))}</g>' for i in range(5))+dol(O(50,50,12),'a')+oyuk(O(50,50,5)),
kapat=dol(G('24,14 50,38 76,14 88,26 63,50 88,74 76,86 50,62 24,86 12,74 37,50 12,26'),'a'),
kariyer=cizgi('M16 88 Q52 84 44 64 Q36 46 62 40','b',11)+oc('M20 87 Q50 83 44 65 Q38 50 58 42',2.5)+dol(Y('M72 6 Q92 8 92 28 Q92 42 72 62 Q52 42 52 28 Q52 8 72 6 Z'),'a')+oyuk(O(72,28,9)),
kilit=cizgi('M32 46 V32 Q32 13 50 13 Q68 13 68 32 V46','b',10)+dol(R(18,44,64,46,8),'a')+oyuk(O(50,62,7)+R(46.5,62,7,16,2)),
koleksiyon=dol(R(26,12,66,48,6),'k2')+dol(R(17,22,66,50,6),'k3')+dol(R(8,34,70,54,6))+f'<g transform="translate(14 33) scale(.58)"><g fill="#101218">{Y(araba)}</g><g fill="url(#a)">{Y(camI)+far}</g></g>',
kronometre=cizgi('M50 24 A33 33 0 1 1 49.9 24','b',9)+dol(R(40,4,20,9,2)+R(46,10,8,12,0))+cizgi('M76 22 L84 30','b',8)+cizgi('M50 57 L64 41','a',8)+dol(O(50,57,7),'a'),
kupa=dol(Y('M26 10 H74 V34 Q74 58 54 62 V74 H68 V88 H32 V74 H46 V62 Q26 58 26 34 Z'),'a')+cizgi('M24 18 H10 Q8 44 30 46 M76 18 H90 Q92 44 70 46','b',7)+f'<g fill="#fff" opacity=".85">{G(cok(5,12,50,32,-90,5))}</g>',
lastik=dol(O(50,50,46))+''.join(f'<g transform="rotate({i*15} 50 50)">{oc("M47 3 L50 9 L47 15",2.6)}</g>' for i in range(24))+oyuk(O(50,50,31))+cizgi('M50 23 A27 27 0 1 1 49.9 23','a',4)+''.join(f'<g transform="rotate({i*72} 50 50)">{dol(G("46,46 47,26 53,26 54,46"))}</g>' for i in range(5))+dol(O(50,50,7),'a'),
lig=''.join(f'<g transform="{t}">'+cizgi('M44 90 Q12 78 14 36','b',5)+dol(''.join(f'<ellipse cx="{x}" cy="{y}" rx="5" ry="10" transform="rotate({r} {x} {y})"/>' for x,y,r in((12,34,-8),(9,50,-40),(23,46,35),(13,66,-55),(27,62,25),(23,80,-70),(37,76,15))))+'</g>' for t in('','matrix(-1 0 0 1 100 0)'))+dol(G(cok(5,22,50,42,-90,9)),'a'),
magaza=cizgi('M8 16 H22 L32 62 H78','b',9)+dol(G('26,26 92,26 82,54 32,54'),'a')+dol(O(38,80,9)+O(72,80,9)),
motor=dol(R(28,34,44,42,5))+dol(R(34,16,32,10,3)+R(45,24,10,12,0),'a')+dol(R(14,42,10,30,2)+R(22,50,8,14,0)+G('72,40 88,40 94,50 94,68 88,76 72,76'))+oyuk(G('54,42 40,58 49,58 45,70 61,53 52,53')),
muzik=dol(Y('M38 20 L84 10 L84 68 L74 68 L74 28 L48 34 L48 78 L38 78 Z'))+dol('<ellipse cx="34" cy="78" rx="15" ry="11" transform="rotate(-15 34 78)"/><ellipse cx="70" cy="68" rx="15" ry="11" transform="rotate(-15 70 68)"/>','a'),
nakit=jeton(66,34,30,0)+oyuk(O(41,58,42))+jeton(41,58,38),
nitro=f'<g transform="rotate(20 50 50)">'+dol(Y('M32 38 Q32 26 50 26 Q68 26 68 38 V86 Q68 94 60 94 H40 Q32 94 32 86 Z'),'a')+dol(R(43,12,14,14,2)+R(32,6,36,8,3))+oyuk(R(32,48,36,26,0))+f'<text x="50" y="67" font-family="Montserrat" font-weight="900" font-style="italic" font-size="17" text-anchor="middle" fill="#fff">N2O</text></g>',
onay=dol(G('12,52 24,40 42,58 76,18 90,28 44,84'),'a'),
paylas=cizgi('M28 50 L72 24 M28 50 L72 76','b',8)+dol(O(26,50,14))+dol(O(74,22,14)+O(74,78,14),'a'),
posta=dol(R(8,22,84,58,6))+oc('M12 28 L50 58 L88 28',7)+dol(G('8,22 92,22 50,54'),'a')+oc('M10 24 L50 55 L90 24',3),
profil=dol(Y('M50 10 Q72 10 74 34 L74 46 Q72 62 50 62 Q28 62 26 46 L26 34 Q28 10 50 10 Z'))+dol(Y('M32 34 H70 Q72 34 72 37 L70 46 Q69 49 66 49 H40 Q34 48 32 42 Z'),'k')+dol(G('40,37 62,37 56,41 38,41'),'k3')+dol(Y('M12 92 Q14 68 36 66 L50 76 L64 66 Q86 68 88 92 Z'),'a'),
ruhsat=dol(Y('M18 8 H66 L84 26 V92 H18 Z'))+dol(G('66,8 84,26 66,26'),'a')+oc('M28 74 H60 M28 83 H50',5)+f'<g transform="translate(26 20) scale(.5)"><g fill="#101218">{Y(araba)}</g><g fill="url(#b)">{Y(camI)+far}</g></g>'+dol(O(74,80,13),'a')+oc('M68 80 L73 85 L81 75',4),
sandik=kasa('b')+dol(R(8,46,84,10,0),'a')+cizgi('M36 26 V16 H64 V26','b',7)+dol(G('50,40 64,58 50,76 36,58'),'a')+oyuk(f'<text x="49" y="64" font-family="Montserrat" font-weight="900" font-style="italic" font-size="15" text-anchor="middle">LR</text>'),
sanziman=cizgi('M24 28 V72 M50 28 V72 M76 28 V50 H24','b',8)+dol(O(24,22,9)+O(50,22,9)+O(76,22,9)+O(24,78,9)+O(50,78,9))+dol(O(76,22,12),'a'),
ses=dol(G('10,36 28,36 54,14 54,86 28,64 10,64'))+cizgi('M66 34 Q76 50 66 66 M78 22 Q96 50 78 78','a',8),
sezon_bileti=f'<g transform="rotate(-14 50 50)">'+dol(Y('M6 26 H94 V41 Q84 42 84 50 Q84 58 94 59 V74 H6 V59 Q16 58 16 50 Q16 42 6 41 Z'),'a')+'<path d="M70 30 V70" stroke="#101218" stroke-width="4" stroke-dasharray="6 5"/>'+oyuk(G('26,40 35,48 44,34 53,48 62,40 58,62 30,62'))+'</g>',
suspansiyon=f'<g transform="rotate(35 50 50)">'+dol(R(45,4,10,92,4))+dol(R(34,82,32,10,3)+R(34,10,32,8,3))+cizgi('M34 24 L66 32 M34 36 L66 44 M34 48 L66 56 M34 60 L66 68 M34 72 L66 78','a',8)+'</g>',
titresim=dol(R(32,10,36,80,6))+oyuk(R(37,20,26,56,2))+cizgi('M20 32 Q14 50 20 68 M80 32 Q86 50 80 68','a',7)+cizgi('M8 24 Q0 50 8 76 M92 24 Q100 50 92 76','a',5),
turbo=dol(Y('M50 14 H92 V38 H78 Q86 48 84 60 Q78 90 46 90 Q12 88 10 54 Q12 18 50 14 Z'))+oyuk(O(47,53,25))+''.join(f'<g transform="rotate({i*45} 47 53)">{dol(Y("M47 48 Q56 38 47 31 Q42 40 45 48 Z"),"a")}</g>' for i in range(8))+dol(O(47,53,6)),
uyari=dol(Y('M50 8 Q54 8 56 12 L94 80 Q96 88 88 88 H12 Q4 88 6 80 L44 12 Q46 8 50 8 Z'),'a')+oyuk(G('45,32 57,32 54,62 46,62')+O(50,73,5.5)),
xp=dol(G(cok(5,46,50,52,-90,19)),'a')+f'<g fill="#fff" opacity=".35">{G("50,6 50,52 38.8,36.6")}{G("93.7,37.8 50,52 61.2,36.6")}{G("77,89.2 50,52 68,57.9")}{G("23,89.2 50,52 50,71")}{G("6.3,37.8 50,52 32,57.9")}</g>',
yaris='<g transform="translate(9 9) scale(.82)">'+f'<g transform="rotate(-24 50 60)">'+cizgi('M50 92 V14','b',6)+dol(R(6,12,42,32,2))+oyuk(dama(6,12,10.5,4,3))+'</g><g transform="rotate(24 50 60)">'+cizgi('M50 92 V14','b',6)+dol(R(52,12,42,32,2),'a')+oyuk(dama(52,12,10.5,4,3))+'</g>'+'</g>',
bulut_kayit=dol(Y('M28 80 Q8 80 8 61 Q8 45 24 42 Q28 18 51 18 Q72 18 77 38 Q94 41 94 60 Q94 80 74 80 Z'))+cizgi('M50 88 V48 M36 60 L50 46 L64 60','k',13)+cizgi('M50 88 V50 M38 61 L50 48 L62 61','a',7),
)
DEF='<defs><linearGradient id="a" x1="0" y1="0" x2="0" y2="1" gradientUnits="objectBoundingBox"><stop offset="0" stop-color="#FF9A3D"/><stop offset=".5" stop-color="#FF6A1A"/><stop offset="1" stop-color="#E2470A"/></linearGradient><linearGradient id="b" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset="1" stop-color="#C6CBD6"/></linearGradient><linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFE27A"/><stop offset=".5" stop-color="#FFC21F"/><stop offset="1" stop-color="#E08C00"/></linearGradient><linearGradient id="k"><stop stop-color="#101218"/></linearGradient><linearGradient id="k2"><stop stop-color="#8A90A0"/></linearGradient><linearGradient id="k3"><stop stop-color="#B4BAC7"/></linearGradient></defs>'
def duz(s):   # dikey/yatay cizgilerde bbox gradyani cizilmez: cizgiler duz renk
    import re
    return re.sub(r'stroke="url\(#(\w+)\)"',lambda m:'stroke="%s"'%dict(a='#FF6A1A',b='#EEF0F5',k='#101218')[m[1]],s)
def svg(n,px=512):return f'<svg xmlns="http://www.w3.org/2000/svg" width="{px}" height="{px}" viewBox="-4 -4 108 108">{DEF}{duz(I[n])}</svg>'
if __name__=='__main__':os.makedirs('ikon',exist_ok=True)
if __name__=='__main__':
    json.dump({n:duz(v) for n,v in I.items()},open('ikon/ikon.json','w'))
    for n in I:
        open(f'ikon/{n}.svg','w').write(svg(n));subprocess.run(['rsvg-convert','-w','512','-h','512',f'ikon/{n}.svg','-o',f'ikon/{n}.png'],check=True)
    from PIL import Image,ImageDraw,ImageFont
    N=list(I);S=Image.new('RGB',(1440,8*200),(16,18,24));d=ImageDraw.Draw(S);f=ImageFont.truetype('/root/.fonts/Montserrat-Bold.ttf',17)
    for k,n in enumerate(N):
        q=Image.open(f'ikon/{n}.png').resize((140,140),Image.LANCZOS);x,y=k%6*240,k//6*200;S.paste(q,(x+50,y+14),q);d.text((x+120,y+174),n,font=f,fill=(150,156,170),anchor='mm')
    S.save('/tmp/ik.jpg',quality=92);print(len(N))
