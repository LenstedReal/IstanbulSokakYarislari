"""onizleme tabakasi: python3 tabaka.py cikti genislik sutun en boy dosya.."""
import sys
from PIL import Image,ImageDraw,ImageFont
import os
def tabaka(cik,F,n,w,h,G=1440,bg=(30,31,36)):
    s=G//n;k=(s-12)/w;H=int(h*k)+30;r=-(-len(F)//n);a=Image.new('RGB',(G,r*H+6),bg);d=ImageDraw.Draw(a);f=ImageFont.truetype('/root/.fonts/Montserrat-BlackItalic.ttf',12)
    for i,p in enumerate(F):
        q=Image.open(p).convert('RGBA');q.thumbnail((s-12,int(h*k)),Image.LANCZOS);x,y=i%n*s+6,i//n*H+6;a.paste(q,(x+(s-12-q.width)//2,y),q);d.text((x+s//2-6,y+H-24),os.path.basename(p)[:-4],font=f,fill=(210,210,214),anchor='ma')
    a.save(cik,quality=90)
if __name__=='__main__':tabaka(sys.argv[1],sys.argv[5:],*map(int,sys.argv[2:5]))
