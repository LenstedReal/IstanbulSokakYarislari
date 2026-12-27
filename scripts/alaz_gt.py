"""LR Alaz X1, bespoke longitudinal loft. Local Y up, Z forward, metres."""
import numpy as np
from numpy import pi,sin,cos
from scipy.interpolate import PchipInterpolator as spline
from pathlib import Path
from alaz_primitives import Store,rbox,cyl,grid_faces,orient_out
from isy_glb import GlbOut
import sys
out=Path(sys.argv[1])
low='--low' in sys.argv
from series import series,sculpt
cid=sys.argv[sys.argv.index('--id')+1] if '--id' in sys.argv else 'alaz_x1'
color,kind,track,baseScale,lift,shift,style,spokes,aero=series[cid]
tall=kind in ('hatch','suv')
four=tall or kind in ('sedan','fast')

st=Store()
node='Body'
def add(m,vf,mirror=False,smooth=44):
    st.add(node,m,*vf,mirror=mirror,smooth=smooth)
def box(m,c,size,b=.008,R=None):
    add(m,rbox(c,size,b,0 if low or not b else 1,R))
def rod(m,c,d,r,n=12):
    c,d=np.array(c),np.array(d)
    up=[1,0,0] if abs((c-d)[1])>.85*np.linalg.norm(c-d) else [0,1,0]
    add(m,cyl(c,d,r,seg=max(6,n//2) if low else n,up=up))
def patch(m,P,normal,mirror=False):
    P=np.array(P);v=P.reshape(-1,3)
    f=np.vstack(grid_faces(*P.shape[:2]))
    add(m,(v,orient_out(v,f,np.array(normal))),mirror,78)
def path(m,pts,r,n=8):
    P=np.array(pts)
    t=np.gradient(P,axis=0);t/=np.linalg.norm(t,axis=1)[:,None]
    ref=np.eye(3)[np.argmin(np.max(abs(t),axis=0))]
    u=np.cross(t,ref);u/=np.linalg.norm(u,axis=1)[:,None]
    v=np.cross(t,u)
    a=np.linspace(0,2*pi,n+1)[None,:,None]
    grid=P[:,None,:]+r*(u[:,None,:]*cos(a)+v[:,None,:]*sin(a))
    add(m,(grid.reshape(-1,3),np.vstack(grid_faces(*grid.shape[:2]))[:,::-1]),smooth=80)
def shape(m,pts,z,depth=.01):
    # raised closed fascia with gently swept edges
    pts=np.array(pts);mid=pts.mean(0);k=len(pts)
    face=np.array([[x,y,z(x,y)] for x,y in pts])
    v=np.vstack([face,face-[0,0,depth]])
    f=[[0,i,i+1] for i in range(1,k-1)]
    for i in range(k):
        j=(i+1)%k;f.extend([[i,j,i+k],[j,j+k,i+k]])
    add(m,(v,orient_out(v,np.array(f),v[np.array(f)].mean(1)-v.mean(0))))
# wheel arches and fenders
axles=[-1.39,1.36]
zkey=[-2.29,-2.12,-1.72,-1.39,-.86,-.25,.52,1,1.36,1.84,2.13,2.36]
width=spline(zkey,[.85,.954,1.015,1.022,.969,.923,.931,.967,.994,.966,.897,.789])
deck=spline(zkey,[.846,.888,.9,.893,.857,.816,.8,.747,.694,.632,.595,.553])
shoulder=spline(zkey,[.79,.869,.91,.92,.834,.78,.746,.816,.849,.783,.678,.565])
# Lay out the beltline from fixed stations. Keep front cap and wheel openings independent.
rise={'hatch':.174,'suv':.244,'sedan':.135,'fast':.071,'gt':.053,'open':.018,'mid':0}[kind]
if four:
    delta={'hatch':.082,'suv':.158,'fast':.004,'sedan':.049}[kind]
    deck=spline(zkey,[.846,.888+.42*delta,.91+delta,.904+delta,.869+delta,.836+delta,.828+delta,.819+delta,.802+delta,.754+delta,.66+.48*delta,.553])
    shoulder=spline(zkey,[.79,.87+.51*delta,.932+delta,.925+delta,.866+delta,.826+delta,.824+delta,.841+delta,.86+delta,.786+delta,.68+.54*delta,.565])
def bottom(z):
    d=min(abs(z-a) for a in axles)
    return .135 if d>.398 else .36+np.sqrt(max(0,.398**2-d*d))
def section(z):
    w,h,y=width(z),deck(z),shoulder(z)
    b=bottom(z)
    dip=np.exp(-((z-.03)/.81)**4)
    return np.array([[0,h],[.26*w,h-.008],[.47*w,h-.021],[.57*w,h-.017],[.68*w,h*.58+y*.42-.014],[.78*w,h*.21+y*.79],[.874*w,y+.012],[.939*w,y],[.978*w,y-.027],[w,y-.056],[w-.007,y-.072],[w-.018-.046*dip,.75*(y-.073)+.25*b],[w-.032-.087*dip,.33*(y-.073)+.67*b],[w-.009-.035*dip,b+.026],[w-.006,b],[w-.085,b-.011],[.709,b-.003]])
zz=sorted(set(np.linspace(-2.29,2.36,47 if low else 107).tolist()+[a+.398*cos(t) for a in axles for t in np.linspace(0,pi,17 if low else 43)]+[a+sg*.400 for a in axles for sg in [-1,1]]))
rows=[]
for z in zz:
    p=section(z)
    u=np.arange(len(p))
    xy=spline(u,p)(np.linspace(0,16,17 if low else 49))
    # Deck returns down to the cabin sill under the bonded glass.
    x=xy[:,0]
    arch=np.clip(1-((z-1.36)/.52)**2,0,1)
    xy[:,1]+= (.011 if four else .067 if kind in ("mid","open") else .032)*arch*np.exp(-((x-.689)/.105)**2)*(np.arange(len(x))<.52*len(x))
    rows.append(np.column_stack([xy,np.full(len(xy),z)]))
P=np.array(rows)
F=np.vstack(grid_faces(*P.shape[:2]))
v=P.reshape(-1,3)
xc,yc,zc=v[F].mean(1).T
cut=(zc> -1.21)&(zc<.877)&(xc<.701)&(yc>.55)
st.add(node,'paint',v,F[~cut],mirror=True,sym=True,smooth=58)

for sg in [-1,1]:
    box('interior',(sg*.679,.504,-.17),(.073,.595,1.92),.033)
    box('seat',(sg*.634,.559,-.104),(.078,.102,.99),.036)
    box('metal',(sg*.627,.676,.037),(.017,.022,.181))
box('interior',(0,.518,-1.023),(1.41,.68,.51),.05)
box('interior',(0,.468,.788),(1.377,.56,.21),.039)
box('liner',(0,.244,-.081),(1.382,.078,1.836))

for side in [-1,1]:
    for a in axles:
        arc=np.linspace(0,pi,25 if low else 59)
        path('paint',[(side*(width(z)-.009),.36+.399*sin(t),z) for t in arc for z in [a+.399*cos(t)]],.009)
        patch('liner',[[(side*x,.36+.397*sin(t),a+.397*cos(t)) for x in [.709,width(a+.397*cos(t))-.012]] for t in arc],(0,-1,0))
    box('carbon',(side*.855,.128,-.012),(.204,.065,1.966),.019)
    path('metal',[(side*.957,.147,z) for z in [-.968,-.82,.57,.935]],.004)
    # deep body side duct
    for m,sx,shrink in ([('paint',.003,1),('grille',.009,.9)] if kind=='mid' else []):
        points=[(-.942,.651),(-.842,.605),(-.488,.304),(-.575,.256),(-.916,.197)]
        a=np.array([[side*(width(z)+sx-.016),y,z] for z,y in points])
        a=(a-a.mean(0))*shrink+a.mean(0)
        add(m,(a,orient_out(a,np.array([[0,1,2],[0,2,3],[0,3,4]]),np.array([side,0,0]))))
    for i in range(3 if kind=='mid' else 0):
        z=-.857+i*.076
        path('carbon',[(side*(width(z)+.014),.252+i*.008,z),(side*(width(z)+.014),.573-i*.066,z-.025)],.011)
    path('trim',[(side*(width(z)-.01),shoulder(z)-.06,z) for z in np.linspace(-.62,.86,29)],.0034)
    box('metal',(side*(width(-.415)-.01),shoulder(-.415)-.072,-.415),(.016,.021,.158))
    if four:
        box('metal',(side*(width(.07)-.01),shoulder(.07)-.072,.07),(.016,.021,.158))
    for z in ([-.88,-.05,.865] if four else [-.607,.865]):
        p=section(z)
        path('trim',[(side*(x+.003),y,z) for x,y in p[7:15]],.003)
    for x in [.436]:
        path('trim',[(side*x*width(z),deck(z)-.016,z) for z in np.linspace(1.16,2.19,23)],.003)
box('liner',(0,.144,0),(1.37,.056,4.28))
if tall:
    for side in (-1,1):
        box('carbon',(side*.933,.192,0),(.108,.12,1.92),.026)
        for axle in axles:
            path('carbon',[(side*width(z),.36+.409*sin(a),z) for a in np.linspace(0,pi,42) for z in [axle+.41*cos(a)]],.023)
# Continuous glasshouse. The windshield and roof meet on the same curved cross section.
curve118=spline([0,.31,.54,.69,1],[-1.88,-.71,-.106,.275,1.31])
curve120=spline([0,.21,.31,.45,.57,.69,.89,1],[.851,1.118,1.202,1.26,1.247,1.187,.898,.694])
curve123=spline([0,.21,.31,.54,.69,1],[.89,1.246,1.27,1.263,1.212,.694])
longroof=spline([0,.21,.31,.54,.69,1],[-2.19,-1.56,-1.13,-.164,.414,1.31])
def canopy(t,u):
    # horizontal position u, longitudinal t
    v=abs(u)
    z=curve118(t)
    z+=v**3*(.45*(1-t)-.37*t)
    height=curve120(t)
    if tall:
        z=longroof(t)+v**3*(.26*(1-t)-.37*t)
        height=curve123(t)
    if kind=='sedan':
        z+=.356*max(0,1-t/.34)**2
    if kind=='gt':
        z-=.108*sin(pi*t)
    if kind=='fast':
        z-=.162*(1-t)**2
    z+=shift*sin(pi*t)
    height+=lift*sin(pi*t)**.63
    if four:
        height+=(.802+delta-.694)*t**3 + (.062+delta)*(1-t)**4
    if tall:height-=.024*sin(pi*t)
    base=deck(z)*.5+shoulder(z)*.5-.043
    x=u*(.838-.07*np.sin(pi*t))
    return np.array([x,height*(1-v**9)+base*v**9-.064*v*v*(1-v**9),z])
def glassgrid(t0,t1,a,b,m,n,k):
    p=[[canopy(t,u) for u in np.linspace(a,b,k)] for t in np.linspace(t0,t1,n)]
    add(m,(np.array(p).reshape(-1,3),np.vstack(grid_faces(n,k))),smooth=86)
n=8 if low else 19
for a,b,m in [(0,.21 if tall else .32,'glass'),(.21 if tall else .32,.645,'carbon'),(.645,1,'glass')]:
    if kind=='open' and a<.645:continue
    glassgrid(a,b,-.814,.814,m,n,n*2-1)
for side in [-1,1]:
    for a,b,m in ([(0,.178,'paint'),(.178,.207,'trim'),(.207,.85,'glass'),(.85,1,'paint')] if four else [(0,.235,'paint'),(.235,.282,'trim'),(.282,.304,'glass'),(.304,.33,'trim'),(.33,.843,'glass'),(.843,1,'paint')]):
        if kind=='open' and a<.843:continue
        glassgrid(a,b,*sorted([side*.814,side]),m,n,5 if low else 11)
    for u,m,r in [(.814,'paint',.024),(.844,'trim',.009),(.994,'trim',.014)]:
        path(m,[canopy(t,side*u) for t in np.linspace(.645 if kind=="open" else 0,1,42)],r)
    mir=delta if four else 0
    rod('carbon',canopy(.722,.985*side),[side*1.035,.89+mir,.632],.016)
    box('carbon',(side*1.056,.903+mir,.624),(.177,.074,.117),.035)
    box('paint',(side*1.056,.924+mir,.633),(.181,.046,.123),.021)
    box('metal',(side*1.056,.901+mir,.563),(.148,.042,.006))
    if four:path('trim',[canopy(.541 if tall else .556,side*u) for u in np.linspace(.814,1,20)],.029)
for t in ([.645] if kind=='open' else [.32,.645]):
    path('trim',[canopy(t,u) for u in np.linspace(-.814,.814,43)],.011)
# Bumper skins close onto the last body ring.
for end,sign in [(P[-1],1),(P[0],-1)]:
    z0=end[0,2]
    def nose(x,y):
        return z0+sign*(.035+.066*(1-(x/end[:,0].max())**2))
    half=end[:int(.56*(len(end)-1))+1]
    band=[]
    for x,y,z in half:
        band.append([[x,h,nose(x,h) if u<1 else z] for u in (0,.78,.955,1) for h in [.137+(y-.137)*u]])
    patch('paint',band,(0,0,sign),True)
    patch('paint',[[[x,y,z],[x,y,nose(x,y)],[x,.136,nose(x,y)]] for x,y,z in end[len(half)-1:]],(1,0,sign),True)
    box('carbon',(0,.122,z0+sign*.018),(1.71,.042,.27),.019)
    for side in [1,-1]:
        def fascia(poly,m,d):
            shape(m,[(side*x,y) for x,y in poly],lambda x,y:nose(x,y)+sign*d,.022*sign)
        if sign>0:
            path('carbon',[(side*x,.132+.028*x*x,nose(x,.13)+.026) for x in np.linspace(0,.782,19)],.018)
            fascia([(0,.15),(.362-.025*style,.15),(.501-.022*style,.392),(0,.367)],'grille',.01)
            fascia([(.415-.023*style,.16),(.765,.163),(.776,.417),(.548-.02*style,.381)],'grille',.015)
            for i in range(4):
                h=.20+i*.044
                path('carbon',[(side*x,h,nose(x,h)+.022) for x in np.linspace(.5+i*.02-style*.021,.754,6)],.009)
            for i in range(11):
                x=.035+i*.031
                rod('trim',(side*x,.158,nose(x,.16)+.015),(side*(x+.054),.361,nose(x+.054,.361)+.016),.005,6)
            fascia([(.235,.489),(.43,.419),(.776,.454),(.761,.54),(.508,.514)],'hl_house',.017)
            for i in range(3):
                x=.531+.078*i
                y=.471+.008*i
                rod('metal',(side*x,y,nose(x,y)+.013),(side*x,y,nose(x,y)+.027),.028,22)
                rod('lens',(side*x,y,nose(x,y)+.027),(side*x,y,nose(x,y)+.03),.021,20)
            path('drl',[(side*x,y,nose(x,y)+.034) for x,y in [[(.175,.49),(.444,.494),(.673,.517),(.762,.524),(.78,.484)],[(.34,.465),(.465,.439),(.748,.459),(.77,.523)],[(.245,.49),(.462,.507),(.766,.531),(.737,.455),(.614,.45)],[(.37,.497),(.761,.53),(.772,.469),(.694,.451)],[(.266,.483),(.456,.437),(.759,.463),(.774,.533),(.47,.507)]][style]],.007)
            path('drl',[(side*x,y,nose(x,y)+.029) for x,y in [(.749,.425),(.744,.365),(.717-.024*style,.274+.022*style)]],.006)
            if kind!='mid':
                if kind in ('hatch','suv'):
                    fascia([(.122,.397),(.42,.405),(.461,.492),(.13,.492)],'grille',.02)
                    for h in [.424,.459]:
                        path('metal',[(side*x,h,nose(x,h)+.027) for x in np.linspace(.138,.412,10)],.005)
                    for x in np.linspace(.55,.709,3+style):
                        path('drl',[(side*x,h,nose(x,h)+.034) for h in [.204,.307]],.005)
                elif kind=='gt':
                    fascia([(.127,.401),(.342,.4),(.497,.502),(.103,.518)],'trim',.022)
                    for h in np.linspace(.418,.478,3):
                        path('carbon',[(side*x,h,nose(x,h)+.032) for x in np.linspace(.139,.36,8)],.008)
                    path('drl',[(side*x,.515,nose(x,.515)+.038) for x in np.linspace(0,.524,14)],.005)
                elif kind=='sedan':
                    path('metal',[(side*x,y,nose(x,y)+.028) for x,y in [(0,.15),(.362-.025*style,.15),(.501-.022*style,.392),(.113,.377)]],.011)
                    for h in np.linspace(.18,.35,4+style):
                        path('metal',[(side*x,h,nose(x,h)+.022) for x in np.linspace(.009,.314,8)],.004)
                elif kind=='fast':
                    path('drl',[(side*x,.517,nose(x,.517)+.027) for x in np.linspace(0,.438,14)],.006)
                    fascia([(.451,.149),(.78,.15),(.774,.256),(.51,.212)],'carbon',.03)
                else:
                    for x in [.607,.683]:
                        rod('lens',(side*x,.265,nose(x,.265)+.023),(side*x,.265,nose(x,.265)+.039),.033,20)
            for u in ([.58,.624] if kind=="mid" else []):
                path('drl',[(side*(width(z)*.947),shoulder(z)-.015-(u-.58),z) for z in np.linspace(1.96,2.35,16)],.006)
        else:
            for m,upper,lower,depth in [('trim',lambda t:.758+.004*t,lambda t:.678-.063*t,.012),('grille',lambda t:.29+.037*t,lambda t:.136+.004*t,.01)]:
                patch(m,[[[side*x,h,nose(x,h)-depth] for h in [lower(t),upper(t)]] for t in np.linspace(0,1,26) for x in [(.791 if m=='trim' else .724)*t]],(0,0,-1))
            path('tl',[(side*x,y,nose(x,y)-.024) for x,y in [(0 if style%2==0 else .286,.714),(.37,.717),(.787,.728),(.678-.072*style,.657)]],.008)

            fascia([(.397,.311),(.754,.339),(.793,.453),(.486,.404)],'carbon',.012)
            path('tl',[(side*x,.371+.061*(x-.55),nose(x,.37)-.022) for x in [.536,.727]],.006)
            for x in [.125,.257,.37]:
                box('carbon',(side*x,.19,-2.376),(.014,.15,.24))
            for x in ([.52,.642] if kind in ('mid','gt') else [.58]):
                rod('metal',(side*x,.231,-2.266),(side*x,.231,-2.415),.057,26)
                rod('liner',(side*x,.231,-2.41),(side*x,.231,-2.418),.048,26)
    if sign<0:
        path('carbon',[(x,.857-.027*x*x,-2.286) for x in np.linspace(-.81,.81,23)],.019)
# Individual exterior packages. Use the shoulder curve as the mounting surface.
node='Coachwork'
for side in [-1,1]:
    if cid in ('tufan_k8','volkan_8','yildirim_hb','simsek_r','ada_rs'):
        accent={'tufan_k8':'caliper','volkan_8':'trim','yildirim_hb':'drl','simsek_r':'paint','ada_rs':'metal'}[cid]
        path(accent,[(side*.957,.153,-.963),(side*.959,.153,.883),(side*.958,.176,.942)],.008)
    if cid in ('koray_v8','kuzgun_s9','tufan_k8','kivilcim_88','volkan_8'):
        count={'koray_v8':3,'kuzgun_s9':1,'tufan_k8':5,'kivilcim_88':2,'volkan_8':4}[cid]
        for i in range(count):
            z=.792-i*.053
            path('trim',[(side*(width(u)-.014),h,u) for h,u in [(.702,z),(.617,z-.037),(.568,z-.048)]],.014)
    if cid in ('yanki_q','kordon_6','ayaz_gt','sarnic_16'):
        path('metal',[(side*(width(z)-.009),shoulder(z)-.061,z) for z in np.linspace(-.905,.873,34)],.008)
        path('metal',[canopy(t,side*.817) for t in np.linspace(.24,.73,28)],.008)
    if cid in ('yildirim_hb','poyraz_zr','zumrut_r','tufan_k8'):
        for axle in axles:
            for a in np.linspace(.23,pi-.23,9):
                z=axle+.412*cos(a)
                x=side*width(z)
                h=.36+.412*sin(a)
                rod('metal',(x-side*.024,h,z),(x+side*.018,h,z),.008,8)
    if cid in ('safak_v10','simsek_r','poyraz_zr'):
        for i in range({'poyraz_zr':3,'safak_v10':6,'simsek_r':4}[cid]):
            z=1.31+i*.052
            path('carbon',[(side*x,shoulder(z)+.017,z+.016*(x-.84)) for x in [.838,.919]],.009)
    if cid in ('volkan_8','safak_v10','tufan_k8','simsek_r'):
        box('carbon',(side*.912,.157,-.851),(.048,.116,.194),.018)
        path('carbon',[(side*.966,.164,-.948),(side*.973,.228,-.823),(side*.955,.168,-.502)],.018)
if cid in ('safak_v10','poyraz_zr','yakamoz_gt','kivilcim_88'):
    for t in np.linspace(.039,.238,{'poyraz_zr':5,'safak_v10':8,'yakamoz_gt':3,'kivilcim_88':6}[cid]):
        patch('carbon',[[canopy(a,u)+[0,.019,0] for u in np.linspace(-.806,.806,23)] for a in (t,t+.012)],(0,1,0))
if cid in ('yanki_q','zumrut_r','kivilcim_88','kuzgun_s9'):
    box('carbon',(0,.87,-2.217),(1.624,.05,.13),.024)
if cid in ('kordon_6','tufan_k8','volkan_8'):
    patch('carbon',[[[x,deck(z)+.009+.049*u*(1-(x/.36)**2),z] for x in np.linspace(-.34,.34,27)] for u,z in [(0,1.322),(1,1.747),(1,1.78),(0,1.79)]],(0,1,0))

# Roof and track equipment
node='Aero'
if aero=='wing':
    for side in (-1,1):
        rod('carbon',(side*.528,.84,-2.09),(side*.528,1.065,-2.213),.027)
        box('carbon',(side*.903,1.06,-2.214),(.019,.138,.305))
    box('carbon',(0,1.075,-2.214),(1.815,.041,.267),.019)
if aero=='roof':
    box('carbon',tuple(canopy(.21,0)+[0,.008,-.06]), (1.353,.055,.253),.024)
    for side in (-1,1):
        path('carbon',[canopy(t,side*.64)+[0,.012,0] for t in np.linspace(.23,.64,24)],.023)
if aero in ('vent','stripe'):
    for side in (-1,1):
        if aero=='stripe':
            patch('carbon',[[[side*w*width(z),deck(z)+.002-.031*w,z] for w in [.043,.203]] for z in np.linspace(1.315,2.356,24)],(0,1,0))
        else:
            for z in np.linspace(1.51,1.838,6):
                path('carbon',[(side*w*width(z),deck(z)-.026*w,z) for w in [.186,.427]],.012)

node='Cockpit'
box('trim',(.364,.741,.465),(.394,.114,.147),.04)

for side in [-1,1]:
    for i in range(4):
        box('liner',(side*.565,.681+.011*i,.385),(.115,.005,.012))

for side in [-1,1]:
    x=.37*side
    box('seat',(x,.385,-.19),(.485,.116,.48),.052)
    a=.21
    R=np.array([[1,0,0],[0,cos(a),-sin(a)],[0,sin(a),cos(a)]])
    box('seat',(x,.712,-.399),(.459,.659,.122),.059,R)
    box('trim',(x,.99,-.477),(.267,.221,.125),.06,R)
    for sg in [-1,1]:
        box('trim',(x+sg*.199,.67,-.311),(.086,.515,.153),.041,R)
        path('stitch',[(x+sg*.152,y,-.285-.219*(y-.48)) for y in [.49,.75,.91]],.004)
box('trim',(0,.681,.631),(1.52,.15,.483),.059)
box('metal',(0,.657,.386),(1.384,.015,.021))
box('interior',(0,.422,.004),(.237,.227,.884),.058)
box('trim',(0,.692,.371),(.304,.187,.033),.016)


path('interior',[(.366+.162*cos(t),.667+.147*sin(t),.185-.032*sin(t)) for t in np.linspace(0,2*pi,51)],.019)
rod('trim',(.366,.667,.142),(.366,.657,.434),.061,24)
for t in (0,pi,1.5*pi):
    rod('metal',(.366,.667,.186),(.366+.153*cos(t),.667+.146*sin(t),.185-.032*sin(t)),.018)
# Driver silhouette for exterior cameras. Wheel centre at X=.366.
node='StreetDriver'
def oval(mat,c,r):
    A=np.linspace(0,pi,8 if low else 15)
    B=np.linspace(0,2*pi,11 if low else 23)
    grid=np.array([[c+np.array(r)*[sin(a)*cos(b),cos(a),sin(a)*sin(b)] for b in B] for a in A])
    verts=grid.reshape(-1,3)
    faces=np.vstack(grid_faces(len(A),len(B)))
    add(mat,(verts,orient_out(verts,faces,verts[faces].mean(1)-c)),smooth=85)
x=.366
oval('jacket',[x,.666,-.196],[.193,.268,.126])
oval('trim',[x,.831,-.22],[.163,.063,.12])
rod('silhouette',(x,.818,-.186),(x,.951,-.166),.062)
# Cloth hood over a separate angular synthetic face. No human skin or eyes.
oval('jacket',[x,1.008,-.192],[.118,.145,.131])
oval('jacket',[x,.876,-.238],[.149,.071,.117])
for side in (-1,1):
    path('jacket',[(x+side*dx,h,z) for dx,h,z in [(0,1.127,-.083),(.058,1.113,-.076),(.096,1.066,-.089),(.101,.993,-.096),(.088,.918,-.096),(.061,.872,-.131)]],.019)
    path('trim',[(x+side*.066,.87,-.124),(x+side*.059,.79,-.091),(x+side*.079,.741,-.074)],.004)
    def panel(mat,pts):
        v=np.array([(x+side*a,b,c) for a,b,c in pts])
        f=np.array([[0,i,i+1] for i in range(1,len(v)-1)])
        add(mat,(v,orient_out(v,f,np.array([side*.5,0,1]))))
    panel('maskAlloy',[(0,1.103,-.048),(.053,1.093,-.051),(.094,1.056,-.084),(.09,.982,-.083),(0,.996,-.022)])
    panel('hl_house',[(0,1.066,-.024),(.097,1.057,-.077),(.093,.984,-.074),(0,.979,-.019)])
    panel('maskAlloy',[(0,.994,-.019),(.089,1.003,-.068),(.073,.938,-.071),(.025,.899,-.056),(0,.902,-.047)])
    path('drl',[(x,1.014,-.017),(x+side*.052,1.022,-.042),(x+side*.091,1.034,-.068)],.004)
    for h in [.932,.946,.96]:
        path('liner',[(x+side*.011,h,-.021-(.966-h)*.39),(x+side*.052,h+.017,-.049)],.003)
    shoulderPt=(x+side*.174,.787,-.182)
    elbow=(x+side*.224,.617,-.032)
    wrist=(x+side*.165,.708,.135)
    oval('jacket',shoulderPt,[.07,.077,.076])
    rod('jacket',shoulderPt,elbow,.062)
    oval('jacket',elbow,[.061,.063,.06])
    rod('jacket',elbow,wrist,.047)
    oval('silhouette',[x+side*.159,.722,.172],[.039,.051,.041])
    oval('silhouette',[x+side*.132,.735,.157],[.017,.031,.021])
path('liner',[(.52,.846,-.172),(.444,.772,-.093),(.333,.66,-.063),(.212,.525,-.118)],.021)

# Radial tyres, offset alloy split spokes and brake hardware
offset={}
for side,label in [(1,'L'),(-1,'R')]:
    for z,ax in zip(axles,'RF'):
        node='Wheel_'+ax+label
        offset[node]=(side*.855,.364,z)
        N=28 if low else 80
        def lathe(profile,m):
            A=np.linspace(0,2*pi,N+1)
            p=np.array([np.stack([np.full_like(A,x*side),r*cos(A),r*sin(A)],1) for x,r in profile])
            f=np.vstack(grid_faces(*p.shape[:2]))
            add(m,(p.reshape(-1,3),f if side==1 else f[:,::-1]),smooth=55)
        profile=[(.115,.269),(.136,.281),(.143,.304),(.141,.331),(.131,.351),(.111,.362),(.09,.364),(.075,.359),(.068,.364),(.03,.364),(.023,.359),(.016,.364)]
        lathe(profile+[(-x,r) for x,r in profile[::-1]],'tire')
        lathe([(.137,.264),(.138,.274),(.127,.28),(-.114,.277),(-.114,.259),(.106,.256),(.137,.264)],'rim')
        rod('rotor',(-side*.006,0,0),(side*.027,0,0),.222,N)
        rod('rim',(0,0,0),(side*.11,0,0),.078,28)
        rod('metal',(side*.108,0,0),(side*.117,0,0),.032,22)
        for a in np.arange(spokes)*2*pi/spokes:
            def p(x,r,t):return [side*x,r*cos(t),r*sin(t)]
            rod('metal',p(.108,.052,a),p(.121,.052,a),.009,6)
            for sg in [-1,1]:
                angle=a+sg*(.98/spokes)+.033*style
                v=np.array([p(.102,.051,a-.25),p(.102,.051,a+.25),p(.134,.27,angle+.047),p(.134,.27,angle-.047)])
                v=np.vstack([v,v-[.026*side,0,0]])
                f=[[0,1,2],[0,2,3],[4,6,5],[4,7,6]]
                for k in range(4):
                    j=(k+1)%4;f.extend([[k,j,k+4],[j,j+4,k+4]])
                f=np.array(f);add('rim',(v,orient_out(v,f,v[f].mean(1)-v.mean(0))))
                if not low:path('metal',[p(.105,.074,a),p(.137,.267,angle)],.0034)
        if not low:
            for t in np.arange(32)*pi/16:
                rod('liner',p(.026,.193,t),p(.029,.193,t),.004,6)
        node='Caliper_'+ax+label
        offset[node]=(side*.855,.364,z)
        box('caliper',(side*.034,0,-.186),(.054,.18,.077),.023)
node='Underbody'
for z in axles:
    rod('liner',(-.84,.364,z),(.84,.364,z),.048)
    for side in [-1,1]:
        for s in [-1,1]:
            rod('metal',(side*.41,.196,z+s*.26),(side*.735,.24,z),.022)
        rod('trim',(side*.68,.217,z),(side*.603,.64,z),.042)
for side in [-1,1]:
    rod('metal',(side*.31,.153,.71),(side*.31,.153,-1.97),.033)
    box('rotor',(side*.484,.191,-2.046),(.283,.124,.37),.04)
    box('carbon',(side*.745,.153,0),(.198,.078,1.94))
# Gloss, metal response, and low-reflection glazing. Texture coordinates follow glTF top-left.
g=GlbOut('LenstedReal / '+cid)
for name,col,metal,rough in [
 ('LR_Silver','f6f8ff',.72,.21),('silhouette','151a21',.01,.56),('maskAlloy','dadfe4',.46,.28),('jacket','636c77',0,.63),
 ('paint',color,.66,.24),('trim','141921',.25,.34),('liner','090d11',0,.72),('grille','080b0e',.17,.48),
 ('rim',['454d5a','858b93','333741','937958','585964'][style],.88,.245),('metal','c0c7cd',.94,.235),('carbon','1a2028',.42,.31),
 ('tl','fa0811',.1,.26),('drl','edfaff',.09,.22),('hl_house','08111c',.42,.21),('lens','84abc9',.57,.095),
 ('glass','819aa7',.01,.026),('seat','ad6646',.02,.48),('stitch','d38e4d',0,.51),
 ('interior','282128',.03,.53),('screen','174461',.12,.16),('rotor','797e84',.78,.4),
 ('tire','212328',0,.78),('caliper','fd871c',.45,.28),('plate','ffffff',.08,.39),('logo','ffffff',.14,.32)]:
    rgb=[(x/255)**2.2 for x in bytes.fromhex(col)]
    pbr=dict(baseColorFactor=rgb+[.064 if name=='glass' else 1],metallicFactor=metal,roughnessFactor=rough)
    m=dict(name=name,pbrMetallicRoughness=pbr,doubleSided=True)
    if name=='LR_Silver':m['emissiveFactor']=[.26,.27,.29]
    if name=='paint':m['extensions']={'KHR_materials_clearcoat':dict(clearcoatFactor=.91,clearcoatRoughnessFactor=.1)}
    if name in ('maskAlloy','seat','jacket'):m['emissiveFactor']=[v*.105 for v in rgb]
    if name=='glass':m['alphaMode']='BLEND'
    if name in ('drl','tl','screen'):m['emissiveFactor']=rgb
    if name in ('plate','logo'):
        from PIL import Image,ImageFont,ImageDraw
        import io
        if name=='logo':
            im=Image.new('RGB',(768,512),'#ff7811')
            d=ImageDraw.Draw(im)
            for w,h,c in [(351,234,'#ffb042'),(335,223,'#211914'),(317,211,'#101219')]:
                d.polygon([(384,256-h),(384+w,256),(384,256+h),(384-w,256)],fill=c)
        else:
            im=Image.new('RGB',(1578,336),'#f1f3ee')
            d=ImageDraw.Draw(im)
            d.rounded_rectangle((7,7,1570,328),radius=26,outline='#141820',width=12)
            letters=Image.new('L',(1850,300))
            pen=ImageDraw.Draw(letters)
            pen.text((0,0),'LENSTEDREAL',font=ImageFont.truetype('DejaVuSans-Bold.ttf',213),fill=255,anchor='lt')
            letters=letters.crop(letters.getbbox()).resize((1283,209),Image.Resampling.LANCZOS)
            im.paste('#a5a9ab',(150,68,1433,277),letters)
            im.paste('#10141b',(147,63,1430,272),letters)
        buf=io.BytesIO();im.save(buf,format='PNG');data=buf.getvalue()
        pbr['baseColorTexture']=dict(index=g.image(name,data))
        m['alphaMode']='OPAQUE'
    g.material(m)
kids=[]
oldmesh=g.mesh
def mesh(key,prims):
    transformed=[]
    for m,v,n,uv,f in prims:
        v=v.copy()
        wheel=key.startswith(('Wheel_','Caliper_'))
        if not wheel:
            if not key.startswith(('Plate','Emblem')):
                v[:,0]*=track
                n=n.astype(float)
                n[:,0]/=track
                n/=np.maximum(np.linalg.norm(n,axis=1)[:,None],1e-9)
            z=v[:,2]
            v[:,2]+=np.clip(z,-.87,.87)*(baseScale-1)*1.38/.87
            local=z-(baseScale-1)*1.38*np.sign(z)
            if tall:v[:,2]-=np.clip((local-1.85)/.42,0,1)*.133
            if rise:
                t=np.clip((local-1.79)/.49,0,1)
                y=v[:,1]
                if four:
                    # Bring the upper edge smoothly to the nose over the final 52 cm.
                    t=np.clip((local-1.84)/.52,0,1)
                    if tall and key in ('Cockpit','StreetDriver','Dash','Center'):y+=delta*.77
                if key.startswith(('Plate','Emblem')):
                    y+=rise*t*(.54 if key.startswith('Plate') else 1)
                else:
                    y+=rise*t*np.clip((y-.14)/.215,0,1)
            if cid in sculpt:
                tail,snout,span,crown,rake=sculpt[cid]
                ft=np.clip((local-1.79)/.49,0,1)
                rt=np.clip((-local-1.82)/.44,0,1)
                v[:,2]+=snout*ft-tail*rt
                if not key.startswith(('Plate','Emblem')):
                    v[:,0]*=1+span*ft*np.clip((np.abs(v[:,0])-.3)/.39,0,1)
                v[:,1]+=rake*(.25 if four else 1)*np.clip((-local-.54)/1.36,0,1)*np.clip((v[:,1]-.77)/.07,0,1)
                v[:,1]+=crown*(.17 if four else 1)*np.exp(-((local-1.34)/.44)**4)*np.clip((v[:,1]-.768)/.09,0,1)
        transformed.append((m,v,n,uv,f))
    return oldmesh(key,transformed)
g.mesh=mesh
for key,(x,y,z) in offset.items():offset[key]=(x*track,y,z+np.sign(z)*(baseScale-1)*1.38)

for node,prims in st.merged().items():
    kids.append(g.node(node,g.mesh(node,[(m,v,n,None,f) for m,v,n,f in prims]),offset.get(node)))
from PIL import Image,ImageDraw,ImageFont
import io
for x,y,z,w,h,label in [(0,.692,.351,.286,.162,'Center'),(.364,.738,.387,.355,.086,'Dash')]:
    W=768; H=int(W*h/w)
    dimg=Image.new('RGB',(W,H),'#081322')
    d=ImageDraw.Draw(dimg)
    def text(pos,txt,size,color):
        d.text(pos,txt,fill=color,font=ImageFont.truetype('DejaVuSans-Bold.ttf',size),anchor='mm')
    if label=='Dash':
        text((380,79),'000',91,'white');text((380,150),'KM/H',24,'#8ee6ff')
        for c in [117,651]:
            for a in range(130,411,11):
                d.arc((c-78,14,c+78,170),a,a+8,fill='#80d1ef' if a<355 else '#ff6822',width=11)
        text((117,93),'P',58,'white');text((651,92),'88°C',34,'white')
    else:
        text((172,54),'LR  /  '+cid.upper().replace('_',' '),34,'#eaeef4')
        text((652,54),'22:46',32,'#f89f55')
        for i in range(25):
            xx=70+26*i
            d.rounded_rectangle((xx,266-95*(.5+.4*sin(i*.74)+.2*cos(i*.5)),xx+17,277),4,fill='#61b7de')
        text((374,336),'S P O R T    /    B O Ğ A Z',31,'white')
    buff=io.BytesIO();dimg.save(buff,format='PNG')
    tex=g.image(label,buff.getvalue())
    g.material(dict(name=label,pbrMetallicRoughness=dict(baseColorTexture=dict(index=tex),metallicFactor=0,roughnessFactor=.37),emissiveTexture=dict(index=tex),emissiveFactor=[.7,.7,.7]))
    v=np.array([[x-w*a,y+h*b,z] for a,b in [(-.5,.5),(.5,.5),(.5,-.5),(-.5,-.5)]])
    kids.append(g.node(label,g.mesh(label,[(label,v,np.tile([0,0,-1],(4,1)),np.array([[0,0],[1,0],[1,1],[0,1]]),np.array([[0,2,1],[0,3,2]]))])))
for side,tag,z in [(1,'Front',2.461),(-1,'Rear',-2.391)]:
    for nm,mat,w,h,y in [('Plate','plate',.526,.112,.282 if side>0 else .466),('Emblem','logo',.177,.104,.428 if side>0 else .605)]:
        name=nm+'_'+tag
        depth=z+side*(.039 if side>0 and mat=='plate' else .006)
        node=nm+'Mount'+tag
        if mat=='plate':
            box('trim',(0,y,depth-side*.011),(.551,.135,.043),.011)
            box('metal',(0,y,depth+side*.01),(.536,.122,.006),.002)
            for sx in [-1,1]:
                rod('metal',(sx*.245,y,depth+side*.013),(sx*.245,y,depth+side*.017),.004,12)
            corners=[(-.5,.5),(.5,.5),(.5,-.5),(-.5,-.5)]
        else:
            # Raised brushed silver inlay traced from the studio LR mark.
            art=Image.open(Path(__file__).parent/'amblem_lr.png').convert('RGBA').getchannel('A')
            rows=32 if low else 72
            mask=np.asarray(art.resize((256,rows)))>128
            for j,row in enumerate(mask):
                edges=np.flatnonzero(np.diff(np.r_[False,row,False]))
                for left,right in edges.reshape(-1,2):
                    x0=(left/256-.5)*.084
                    x1=(right/256-.5)*.084
                    top=y+(.5-j/rows)*.038
                    bot=top-.038/rows
                    shape('LR_Silver',[(side*u,v) for u,v in [(x0,top),(x1,top),(x1,bot),(x0,bot)]],lambda x,y:depth+side*.017,.0031*side)
            corners=[(0,.5),(.5,0),(0,-.5),(-.5,0)]
            for scale,m,d in [(1.13,'metal',.006),(1.06,'trim',.011)]:
                shape(m,[(a*w*scale,y+b*h*scale) for a,b in corners],lambda x,y:depth+side*d,.019*side)
        v=np.array([[side*w*a,y+h*b,depth+.014*side] for a,b in corners])
        uv=np.array([[a+.5,.5-b] for a,b in corners])
        kids.append(g.node(name,g.mesh(name,[(mat,v,np.tile([0,0,side],(4,1)),uv,np.array([[0,2,1],[0,3,2]]))])))
        kids.append(g.node(node,g.mesh(node,[(m,V,N,None,F) for m,V,N,F in st.merged()[node]])))
for x in [-.58,.58]: kids.append(g.node('FX_ExhaustTip',None,(x*track,.231,-2.417-(baseScale-1)*1.38-sculpt.get(cid,[0])[0])))
print(g.write(str(out),g.node('VEHICLE_ROOT',children=kids)))
import kimlik; kimlik.uygula(out,low)   # kabartma plaka ve LR amblemi
