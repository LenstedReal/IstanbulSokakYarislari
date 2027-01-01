"""Surucu gostergesi (Dash) dokusu: oyunun turuncu dili; 42 arac dosyasina yazilir."""
import math,subprocess,struct,json,glob,sys
import os;C=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','unity-game','Assets','_Project','Resources','Cars','')
def yay(cx,n,dolu,kir):
    o=''
    for i in range(n):
        a=math.radians(130+280*i/(n-1));r1,r2=62,80;c='#FF6A1A' if i<dolu else ('#5A1A12' if i>=kir else '#2A3040')
        o+=f'<line x1="{cx+r1*math.cos(a):.1f}" y1="{93+r1*math.sin(a):.1f}" x2="{cx+r2*math.cos(a):.1f}" y2="{93+r2*math.sin(a):.1f}" stroke="{c}" stroke-width="7" stroke-linecap="round"/>'
    return o
Y=lambda x,y,t,s,f,w='900',i='italic':f'<text x="{x}" y="{y}" font-family="Montserrat" font-weight="{w}" font-style="{i}" font-size="{s}" fill="{f}" text-anchor="middle">{t}</text>'
svg=f'''<svg xmlns="http://www.w3.org/2000/svg" width="768" height="186"><rect width="768" height="186" fill="#0A0C11"/><rect x="236" y="164" width="296" height="3" fill="#2A3040"/><rect x="236" y="164" width="96" height="3" fill="#FF6A1A"/>{yay(117,23,5,18)}{yay(651,23,11,19)}{Y(117,113,'N',58,'#fff')}{Y(651,104,'88°',36,'#fff')}{Y(384,112,'000',104,'#fff')}{Y(384,148,'KM/H',24,'#FF6A1A','800')}</svg>'''
png=subprocess.run(['rsvg-convert'],input=svg.encode(),capture_output=True,check=True).stdout;open('/tmp/dash.png','wb').write(png)
def degis(f):
    b=open(f,'rb').read();m,v,L=struct.unpack('<4sII',b[:12]);assert m==b'glTF'
    jl=struct.unpack('<I',b[12:16])[0];J=json.loads(b[20:20+jl]);bi=20+jl;bl=struct.unpack('<I',b[bi:bi+4])[0];B=b[bi+8:bi+8+bl]
    im=[i for i in J['images'] if i.get('name')=='Dash'];assert len(im)==1,f;hv=im[0]['bufferView'];o=bytearray()
    for i,w in enumerate(J['bufferViews']):
        d=png if i==hv else B[w.get('byteOffset',0):w.get('byteOffset',0)+w['byteLength']]
        while len(o)%4:o+=b'\0'
        w['byteOffset']=len(o);w['byteLength']=len(d);o+=d
    while len(o)%4:o+=b'\0'
    J['buffers'][0]['byteLength']=len(o);j=json.dumps(J,separators=(',',':'),ensure_ascii=False).encode()
    while len(j)%4:j+=b' '
    open(f,'wb').write(struct.pack('<4sII',b'glTF',2,28+len(j)+len(o))+struct.pack('<I4s',len(j),b'JSON')+j+struct.pack('<I4s',len(o),b'BIN\0')+bytes(o))
if 'yaz' in sys.argv:
    F=sorted(glob.glob(C+'*.bytes'))
    for f in F:degis(f)
    print(len(F),'dosya')
