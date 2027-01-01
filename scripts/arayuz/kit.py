"""panel, dugme, cubuk, hap, kapat, LR logosu, yazi logosu. Olculer eski gorsellerle ayni (9 dilim sinirlari kodda sabit)."""
import subprocess,os
os.makedirs('kit',exist_ok=True)
T,K,B='#FF6A1A','#0C0D11','#F5F6F8'
def yaz(ad,w,h,s):subprocess.run(['rsvg-convert','-o',f'kit/{ad}.png'],input=f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}"><defs><linearGradient id="t" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FF8431"/><stop offset="1" stop-color="#F0550C"/></linearGradient><linearGradient id="k" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1B1D25"/><stop offset="1" stop-color="#0D0E13"/></linearGradient><linearGradient id="f" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#F0550C"/><stop offset=".7" stop-color="#FF7A24"/><stop offset="1" stop-color="#FFB066"/></linearGradient></defs>{s}</svg>'.encode(),check=True)
def pol(p,e):return '<polygon points="%s" %s/>'%(' '.join(f'{x},{y}' for x,y in p),e)
F="font-family='Montserrat' font-weight='900' font-style='italic'"
# panel 973x460, kenar payi 12, sinir 120/110: butun susler kose dilimlerinde
w,h=973,460;a,b,c,d,k=12,12,w-12,h-12,34;P=[(a+k,b),(c,b),(c,d-k),(c-k,d),(a,d),(a,b+k)]
cer=pol(P,'fill="none" stroke="#3A3E4B" stroke-width="2.5" stroke-linejoin="round"')
kose=f'<path d="M{a} {b+k+44} V{b+k} L{a+k} {b} H{a+k+58}" fill="none" stroke="{T}" stroke-width="6" stroke-linejoin="round"/><path d="M{c} {d-k-44} V{d-k} L{c-k} {d} H{c-k-58}" fill="none" stroke="{T}" stroke-width="6" stroke-linejoin="round"/>'
yaz('panel',w,h,pol(P,'fill="url(#k)" fill-opacity=".97"')+cer+kose);yaz('panel_edge',w,h,pol(P,f'fill="none" stroke="{T}" stroke-width="5" stroke-linejoin="round"')+kose)
def egik(w,h,p,s):return [(p+s,p),(w-p,p),(w-p-s,h-p),(p,h-p)]
for ad,w,h,dolgu,ken,kw in(('btn_red',553,154,'url(#t)','#FFB27A',2.5),('btn_dark',559,155,'url(#k)','#4A4F5E',3)):
    s=pol(egik(w,h,10,38),f'fill="{dolgu}" stroke="{ken}" stroke-width="{kw}" stroke-linejoin="round"')
    if ad=='btn_dark':s+=f'<path d="M{10+3} {h-13} L{10+38-2} 14" stroke="{T}" stroke-width="7" stroke-linecap="round" fill="none"/>'
    yaz(ad,w,h,s)
w,h=169,116;yaz('close',w,h,pol(egik(w,h,8,28),f'fill="url(#k)" stroke="{T}" stroke-width="4" stroke-linejoin="round"')+f'<path d="M66 38 L104 78 M104 38 L66 78" stroke="{B}" stroke-width="12" stroke-linecap="round"/>')
w,h=418,111;yaz('pill',w,h,pol(egik(w,h,8,26),'fill="url(#k)" stroke="#4A4F5E" stroke-width="2.5" stroke-linejoin="round"')+f'<polygon points="66,24 98,55.5 66,87 34,55.5" fill="{T}"/><path d="M12 101 H376" stroke="{T}" stroke-width="4"/>')
w,h=587,75;yaz('bar',w,h,pol(egik(w,h,8,18),'fill="#0C0D11" stroke="#4A4F5E" stroke-width="2.5" stroke-linejoin="round"')+pol([(36,17),(372,17),(354,58),(20,58)],'fill="url(#f)"'))
w,h=1600,100;yaz('bar_frame',w,h,pol(egik(w,h,6,26),'fill="#0A0B0F" fill-opacity=".88" stroke="#5A6072" stroke-width="3" stroke-linejoin="round"')+''.join(f'<path d="M{x+13} 14 L{x-12} 86" stroke="#262935" stroke-width="3"/>' for x in range(100,1560,60)))
def cub():
    g='';n=0;x=24
    while x+52<1590:g+=pol([(x+20,20),(x+72,20),(x+52,80),(x,80)],f'fill="{"#FF3A22" if x>1330 else "url(#t)"}"');x+=60
    return g
yaz('bar_fill',w,h,cub())
# LR elmasi
w=1254;c=w/2;el=lambda a,b:[(c-a,c),(c,c-b),(c+a,c),(c,c+b)]
yaz('lr_logo',w,w,pol(el(612,434),f'fill="{T}" stroke="{T}" stroke-width="18" stroke-linejoin="round"')+pol(el(556,394),f'fill="{K}" stroke="{K}" stroke-width="8" stroke-linejoin="round"')+pol(el(520,369),f'fill="none" stroke="{B}" stroke-width="7" stroke-linejoin="round"')+f'<text x="{c-14}" y="{c+118}" {F} font-size="332" text-anchor="middle" letter-spacing="-10" fill="{B}">LR</text>')
for ad,t2 in(('game_logo','SOKAK YARIŞLARI'),('game_logo_en','STREET RACING')):
    yaz(ad,1040,520,f'<rect width="1040" height="520" rx="28" fill="#12141C"/><rect x="0" y="0" width="1040" height="520" rx="28" fill="none" stroke="#2A2D39" stroke-width="4"/><g transform="translate(-12 72) scale(.53)"><polygon points="316,4 374,54 296,104 238,54" fill="{T}"/><text x="1000" y="352" {F} font-size="300" text-anchor="middle" letter-spacing="-6" fill="{B}">ISTANBUL</text><polygon points="222,398 1826,398 1786,566 182,566" fill="{T}"/><text x="1003" y="527" {F} font-size="126" text-anchor="middle" letter-spacing="7" fill="{K}">{t2}</text></g><path d="M330 448 H710" stroke="{T}" stroke-width="4"/>')
