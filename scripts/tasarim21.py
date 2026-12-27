"""21 aracin tasarim tablosu. Her satir ayri bir govde: olculer metre, z ileri.

wR tekerlek yaricapi · ax arka/on dingil · z kuyruk/burun · W yari genislik · deck kaput-bagaj hatti (z,y)
roof arka cam dibi, arka cam ustu, tavan, on cam ustu, on cam dibi · box 0 yuvarlak .. 1 koseli kesit
ALAZ X1 tasarim referansi: alaz_gt.py ile uretilir ve degismez.
"""
D=dict
CARS={
# 02 · bes kapili sicak hatchback: yuksek, kisa cikintili, dik kuyruk
'yildirim_hb':D(color='1656c7',wR=.335,ax=(-1.30,1.30),z=(-1.90,2.02),W=.90,sill=.17,box=.45,waist=.03,nosew=.88,tailw=.94,drop=.02,flare=.02,
  deck=[(-1.90,.99),(-1.3,.98),(0,.95),(.75,.96),(1.3,.90),(1.8,.82),(2.02,.76)],roof=[(-1.90,),(-1.62,1.38),(-.55,1.475),(.12,1.43),(1.06,)],rw=.60,crown=.04,sweepF=.30,sweepR=.14,quarter=(.16,.92),
  doors=(-.98,-.10,.78),pillars=(-.06,-.98),nose=(.10,.02),tail=(.04,.03),front='hatch',rear='claw',rim=('twin',5),rimcol='858b93',extras=[('roofspoiler',.24,.03),('splitter',)],dy=.13,exh=4,style=1,plate=(.26,.50),eq=(.70,.80),char=.03),
# 03 · klasik kas: uzun yatay kaput, dik burun, kisa bagaj
'koray_v8':D(color='da5414',wR=.355,ax=(-1.36,1.42),z=(-2.32,2.34),W=.965,sill=.16,box=.80,waist=.045,nosew=.95,tailw=.95,drop=.015,flare=.015,
  deck=[(-2.32,.93),(-1.5,.97),(-.9,.95),(0,.90),(.7,.93),(1.5,.92),(2.1,.90),(2.34,.87)],roof=[(-1.62,),(-.86,1.29),(-.42,1.325),(-.02,1.29),(.66,)],rw=.60,crown=.03,sweepF=.22,sweepR=.18,quarter=(.36,.93),
  doors=(-.62,.62),pillars=(-.60,),nose=(.03,-.10),tail=(.02,-.06),front='muscle',rear='tribar',rim=('solid',5),rimcol='3a3f46',dish=.03,extras=[('stripes',((.05,.23),)),('duck',.05),('scoop',.95,.55,.24,.055)],stripe='trim',dy=.02,exh=2,style=2,plate=(.20,.36),eq=(.66,.70),char=.05),
# 04 · koseli arazi SUV: dik cam, yedek lastik, tavan lambalari
'bozkurt_x':D(color='222837',wR=.415,ax=(-1.42,1.42),z=(-2.10,2.12),W=1.0,sill=.36,box=1.0,waist=.0,nosew=.97,tailw=.985,drop=.012,flare=.0,flat=.022,
  deck=[(-2.10,1.20),(-1.4,1.20),(0,1.18),(.80,1.17),(1.4,1.15),(2.12,1.10)],roof=[(-2.09,),(-1.98,1.80),(-.6,1.87),(.50,1.84),(.98,)],rw=.76,crown=.015,sweepF=.10,sweepR=.03,quarter=(.10,.95),
  doors=(-1.02,-.12,.80),pillars=(-.08,-1.02),nose=(.01,.0),tail=(.01,.0),front='block',rear='vert',rim=('steel',8),rimcol='2b2f35',extras=[('spare',),('lightbar',),('rails',),('overfender',.075)],dy=.40,exh=2,style=4,plate=(.12,.18),eq=(.62,.30),mirror=(.15,.22,.10),railmat='trim',beltmat='trim'),
# 05 · iki kisilik roadster: kisa, yuvarlak, koltuk arkasi cift hoergec
'ruzgar_s':D(color='772fb1',wR=.335,ax=(-1.18,1.20),z=(-1.93,2.00),W=.90,sill=.14,box=.0,waist=.05,nosew=.74,tailw=.78,drop=.0,flare=.02,fend=.035,
  deck=[(-1.93,.78),(-1.3,.86),(-.7,.85),(0,.80),(.6,.80),(1.2,.74),(1.7,.64),(2.0,.55)],roof=[(-1.0,),(-.7,1.12),(-.3,1.17),(.16,1.13),(.80,)],rw=.55,crown=.04,sweepF=.32,sweepR=.2,open=True,
  doors=(-.52,.62),nose=(.16,.0),tail=(.14,-.02),front='oval',rear='ring',rim=('blade',9),rimcol='c9ccd2',extras=[('humps',),('chromeline',.12)],dy=-.06,exh=2,style=2,seat='d8c7a8',plate=(.18,.30),eq=(.62,.72)),
# 06 · uzun makam sedani: uc hacim, dev dikey izgara
'pars_400':D(color='171923',wR=.37,ax=(-1.55,1.58),z=(-2.58,2.44),W=.97,sill=.17,box=.55,waist=.02,nosew=.93,tailw=.93,drop=.02,flare=.0,
  deck=[(-2.58,1.02),(-1.9,1.08),(-1.2,1.05),(0,1.00),(.9,1.03),(1.6,.99),(2.2,.93),(2.44,.89)],roof=[(-1.92,),(-1.10,1.43),(-.35,1.50),(.36,1.45),(1.24,)],rw=.60,crown=.045,sweepF=.32,sweepR=.30,quarter=(.17,.94),
  doors=(-1.18,-.12,.94),pillars=(-.08,-1.05),nose=(.06,-.02),tail=(.05,.0),front='grandgrille',rear='bar',rim=('twin',10),rimcol='b9bec6',extras=[('chromeline',.08)],dy=.17,exh=4,style=1,seat='6b3b22',plate=(.10,.34),eq=(.95,.62),railmat='metal',beltmat='metal'),
# 07 · kompakt sedan: dik kabin, kisa bagaj
'yanki_q':D(color='e8ecf2',wR=.345,ax=(-1.32,1.36),z=(-2.14,2.12),W=.91,sill=.16,box=.35,waist=.03,nosew=.86,tailw=.92,drop=.02,flare=.02,
  deck=[(-2.14,1.03),(-1.6,1.06),(-.9,1.01),(0,.95),(.8,.96),(1.36,.90),(1.85,.80),(2.12,.70)],roof=[(-1.66,),(-.92,1.39),(-.30,1.45),(.22,1.40),(1.10,)],rw=.57,crown=.045,sweepF=.34,sweepR=.26,quarter=(.20,.93),
  doors=(-.98,-.12,.82),pillars=(-.08,-.92),nose=(.13,.03),tail=(.05,.02),front='ygrille',rear='boom',rim=('star',5),rimcol='30343b',extras=[('duck',.045),('splitter',)],roofmat='carbon',dy=.11,exh=4,style=2,plate=(.20,.36),eq=(.74,.72),char=.03),
# 08 · kanopisi onde hiper otomobil: cok alcak, dev kanat
'poyraz_zr':D(color='084796',wR=.365,ax=(-1.38,1.36),z=(-2.32,2.38),W=1.02,sill=.115,box=.10,waist=.12,nosew=.80,tailw=.90,drop=.0,flare=.03,fend=.05,
  deck=[(-2.32,.86),(-1.7,.90),(-1.0,.88),(-.2,.76),(.7,.72),(1.36,.62),(1.9,.50),(2.38,.36)],roof=[(-1.75,),(-.55,1.08),(.02,1.135),(.50,1.08),(1.52,)],rw=.46,crown=.06,sweepF=.52,sweepR=.30,quarter=(.34,.92),
  doors=(-.30,.95),nose=(.20,.10),tail=(.05,-.14),front='claw',rear='slit',rim=('mesh',12),rimcol='937958',extras=[('wing',.30,-2.20,.98),('sideintake',-.80,.55,.34,.36),('splitter',),('canards',)],roofmat='carbon',rearmat='carbon',dy=-.10,dz=.12,exh=2,style=3,plate=(.52,.22),eq=(.86,.62)),
# 09 · seksenler kamasi: duz yuzeyler, ince burun, panjurlu arka cam
'kivilcim_88':D(color='8f0b36',wR=.315,ax=(-1.16,1.26),z=(-1.98,2.20),W=.85,sill=.16,box=1.0,waist=.0,nosew=.93,tailw=.96,drop=.006,flare=.0,
  deck=[(-1.98,.90),(-1.3,.90),(0,.84),(.6,.82),(1.26,.755),(1.8,.67),(2.20,.58)],roof=[(-1.72,),(-.62,1.205),(-.30,1.225),(.02,1.20),(.80,)],rw=.55,crown=.012,sweepF=.12,sweepR=.10,quarter=(.40,.95),
  doors=(-.62,.62),pillars=(-.58,),nose=(.02,.05),tail=(.01,.05),front='wedge80',rear='rect',rim=('disc',5),rimcol='c3c7ce',extras=[('rearlouvers',7),('duck',.05),('stripes',((.0,.0),))][:2],dy=-.02,dz=-.36,exh=2,style=4,seat='4a4f5a',plate=(.24,.34),eq=(.90,.80),railmat='trim',flat=.012),
# 10 · bes kapili sportback: tavan tek yayla kuyruga iner
'zumrut_r':D(color='417748',wR=.355,ax=(-1.40,1.46),z=(-2.24,2.24),W=.945,sill=.155,box=.15,waist=.05,nosew=.84,tailw=.88,drop=.02,flare=.03,
  deck=[(-2.24,.97),(-1.7,1.00),(-1.0,.96),(0,.91),(.8,.91),(1.46,.84),(1.95,.74),(2.24,.64)],roof=[(-2.18,),(-1.02,1.22),(-.38,1.315),(.22,1.27),(1.16,)],rw=.56,crown=.05,sweepF=.40,sweepR=.22,quarter=(.22,.93),
  doors=(-1.08,-.12,.90),pillars=(-.08,),nose=(.13,.04),tail=(.06,-.03),front='slim',rear='bar',rim=('split',7),rimcol='937958',extras=[('duck',.06),('hoodvents',1.25,4,.18)],dy=-.02,exh=4,style=3,plate=(.20,.34),eq=(.84,.62)),
# 11 · SERAP T: burundan kuyruga tek yay, izgarasiz elektrik gorunumlu sedan
'doruk_20t':D(color='939ba6',wR=.35,ax=(-1.44,1.46),z=(-2.18,2.10),W=.93,sill=.17,box=.05,waist=.02,nosew=.76,tailw=.80,drop=.03,flare=.0,
  deck=[(-2.18,.98),(-1.6,1.00),(-.8,.96),(.2,.95),(1.0,.96),(1.5,.87),(1.9,.73),(2.10,.62)],roof=[(-1.98,),(-1.10,1.33),(-.20,1.455),(.52,1.38),(1.62,)],rw=.56,crown=.06,sweepF=.46,sweepR=.34,quarter=(.12,.94),
  doors=(-1.02,-.02,1.02),pillars=(.02,),nose=(.20,.03),tail=(.14,.02),front='barlight',rear='bar',rim=('disc',7),rimcol='585964',extras=[('chromeline',.06)],roofmat='glass',dy=.10,dz=.12,exh=0,style=0,seat='d9dce0',plate=(.34,.42),eq=(.62,.62)),
# 12 · genis govde: percinli camurluk, dik burun, yuksek kanat
'tufan_k8':D(color='454651',wR=.37,ax=(-1.40,1.44),z=(-2.24,2.28),W=.97,sill=.12,box=.65,waist=.04,nosew=.93,tailw=.93,drop=.01,flare=.0,
  deck=[(-2.24,.93),(-1.5,.98),(-.8,.93),(0,.88),(.7,.92),(1.44,.90),(2.0,.84),(2.28,.78)],roof=[(-2.08,),(-.78,1.25),(-.30,1.29),(.10,1.255),(.86,)],rw=.55,crown=.03,sweepF=.24,sweepR=.20,quarter=(.46,.94),
  doors=(-.58,.70),pillars=(-.56,),nose=(.05,-.05),tail=(.02,-.05),front='muscle',rear='rounds',rim=('mesh',10),rimcol='2a2d33',dish=.045,extras=[('overfender',.085),('wing',.26,-2.16,.88),('splitter',),('canards',),('scoop',.98,.60,.30,.07)],dy=-.01,exh=4,style=1,plate=(.20,.34),eq=(.66,.70)),
# 13 · dort kapili buyuk coupe: uzun, akici, one egik omuz
'ayaz_gt':D(color='f4ebe0',wR=.375,ax=(-1.50,1.58),z=(-2.46,2.40),W=.965,sill=.15,box=.0,waist=.06,nosew=.80,tailw=.82,drop=.01,flare=.03,fend=.025,
  deck=[(-2.46,.86),(-1.8,.96),(-1.1,.94),(0,.87),(.8,.87),(1.58,.80),(2.1,.69),(2.40,.58)],roof=[(-2.02,),(-1.02,1.245),(-.32,1.335),(.24,1.29),(1.18,)],rw=.54,crown=.055,sweepF=.40,sweepR=.42,quarter=(.24,.93),
  doors=(-1.10,-.18,.84),pillars=(-.14,),nose=(.18,.05),tail=(.13,-.05),front='diamond',rear='slit',rim=('split',5),rimcol='454d5a',extras=[('chromeline',.10)],dy=.0,exh=2,style=0,seat='7a2a1e',plate=(.16,.30),eq=(.74,.44)),
# 14 · ortadan motorlu kama: keskin, alcak, dev yan girisler
'safak_v10':D(color='ffbd0a',wR=.36,ax=(-1.30,1.34),z=(-2.10,2.26),W=1.0,sill=.115,box=.75,waist=.10,nosew=.84,tailw=.95,drop=.0,flare=.02,
  deck=[(-2.10,.92),(-1.5,.95),(-.9,.92),(-.1,.80),(.7,.76),(1.34,.66),(1.8,.55),(2.26,.40)],roof=[(-1.90,),(-.62,1.13),(-.16,1.165),(.24,1.125),(1.28,)],rw=.50,crown=.02,sweepF=.40,sweepR=.12,quarter=(.46,.94),
  doors=(-.46,.80),nose=(.12,.06),tail=(.03,-.12),front='claw',rear='claw',rim=('blade',7),rimcol='22262c',extras=[('rearlouvers',6),('sideintake',-.86,.62,.30,.44),('splitter',),('duck',.03)],dy=-.08,dz=-.06,exh=2,style=1,seat='22252b',plate=(.52,.24),eq=(.88,.62),rearmat='trim'),
# 15 · uzun kaputlu GT: kabin geride, orde kuyrugu
'kuzgun_s9':D(color='acb5c2',wR=.375,ax=(-1.36,1.50),z=(-2.10,2.44),W=.965,sill=.14,box=.0,waist=.08,nosew=.82,tailw=.86,drop=.0,flare=.045,fend=.04,
  deck=[(-2.10,.92),(-1.5,.94),(-.9,.88),(-.2,.83),(.5,.86),(1.5,.78),(2.0,.67),(2.44,.52)],roof=[(-1.86,),(-.98,1.20),(-.58,1.26),(-.18,1.21),(.62,)],rw=.52,crown=.055,sweepF=.36,sweepR=.34,quarter=(.36,.93),
  doors=(-.78,.42),nose=(.20,.06),tail=(.08,-.06),front='slim',rear='boom',rim=('split',6),rimcol='937958',extras=[('duck',.075),('hoodvents',.98,5,.22)],dy=-.05,exh=4,style=3,plate=(.20,.30),eq=(.84,.54)),
# 16 · uc kapili ralli hatchback: minik, percinli, tavan hava girisi
'ada_rs':D(color='058898',wR=.325,ax=(-1.10,1.12),z=(-1.60,1.80),W=.86,sill=.20,box=.90,waist=.0,nosew=.95,tailw=.97,drop=.01,flare=.0,flat=.014,
  deck=[(-1.60,.95),(-1.1,.95),(0,.92),(.6,.93),(1.12,.90),(1.55,.85),(1.80,.80)],roof=[(-1.60,),(-1.36,1.36),(-.5,1.415),(.04,1.385),(.74,)],rw=.61,crown=.02,sweepF=.16,sweepR=.06,quarter=(.18,.94),
  doors=(-.42,.62),pillars=(-.38,),nose=(.03,.0),tail=(.01,.02),front='rally',rear='rect',rim=('solid',6),rimcol='e8eaee',extras=[('overfender',.09),('roofspoiler',.30,.05),('roofscoop',),('splitter',),('stripes',((.30,.38),))],stripe='caliper',dy=.09,dz=-.36,exh=2,style=4,seat='22252b',plate=(.20,.36),eq=(.92,.90),roofmat='paint'),
# 17 · yetmisler iki kapili sedani: kutu, yuvarlak far, krom tampon
'sarnic_16':D(color='c8a36c',wR=.315,ax=(-1.24,1.28),z=(-2.10,2.02),W=.82,sill=.20,box=1.0,waist=.0,nosew=.98,tailw=.98,drop=.004,flare=.0,
  deck=[(-2.10,.93),(-1.4,.95),(0,.93),(.7,.94),(1.4,.93),(2.02,.90)],roof=[(-1.36,),(-.98,1.38),(-.45,1.405),(.12,1.38),(.62,)],rw=.60,crown=.018,sweepF=.08,sweepR=.05,quarter=(.12,.95),
  doors=(-.52,.56),pillars=(-.48,),nose=(.0,-.05),tail=(.0,-.03),front='classic4',rear='rect',rim=('steel',10),rimcol='b8bcc2',extras=[('chromeline',.30)],dy=.09,dz=-.36,exh=2,style=1,seat='5a2f1c',plate=(.13,.15),eq=(.63,.72),railmat='metal',beltmat='metal',mirror=(.12,.09,.05)),
# 18 · uzun tavanli spor wagon
'kordon_6':D(color='14335b',wR=.365,ax=(-1.48,1.52),z=(-2.42,2.30),W=.945,sill=.15,box=.40,waist=.03,nosew=.87,tailw=.94,drop=.02,flare=.03,
  deck=[(-2.42,1.02),(-1.6,1.03),(0,.95),(.9,.97),(1.5,.91),(2.0,.81),(2.30,.71)],roof=[(-2.42,),(-2.02,1.37),(-.7,1.475),(.24,1.42),(1.22,)],rw=.60,crown=.035,sweepF=.34,sweepR=.12,quarter=(.12,.93),
  doors=(-1.14,-.14,.88),pillars=(-.10,-1.12),nose=(.11,.02),tail=(.03,.02),front='hatch',rear='bar',rim=('twin',7),rimcol='585964',extras=[('rails',),('roofspoiler',.20,.0),('splitter',)],dy=.12,exh=4,style=1,plate=(.24,.40),eq=(.70,.62),char=.03),
# 19 · altmislar GT: kabarik camurluklar, minik kabin, yan egzoz
'volkan_8':D(color='e85509',wR=.365,ax=(-1.22,1.36),z=(-1.94,2.20),W=.945,sill=.16,box=.0,waist=.13,nosew=.66,tailw=.72,drop=.0,flare=.06,fend=.075,
  deck=[(-1.94,.82),(-1.4,.92),(-.8,.88),(-.2,.82),(.5,.86),(1.3,.82),(1.8,.72),(2.20,.58)],roof=[(-1.62,),(-.96,1.15),(-.62,1.21),(-.28,1.17),(.36,)],rw=.48,crown=.06,sweepF=.24,sweepR=.32,quarter=(.38,.93),
  doors=(-.80,.24),nose=(.22,-.03),tail=(.16,-.04),front='sixties',rear='rounds',rim=('star',6),rimcol='d2d6dc',dish=.05,extras=[('sidepipes',),('scoop',.62,.70,.26,.07),('stripes',((.07,.25),))],stripe='maskAlloy',dy=-.07,dz=-.60,exh=0,style=2,plate=(.36,.34),eq=(.72,.62)),
# 20 · kapali pist prototipi: ayri camurluklar, kabarcik kanopi, yuzgec
'simsek_r':D(color='aeca21',wR=.36,ax=(-1.42,1.48),z=(-2.34,2.30),W=1.02,sill=.085,box=.20,waist=.22,nosew=.90,tailw=.94,drop=-.02,flare=.05,fend=.10,
  deck=[(-2.34,.70),(-1.7,.74),(-1.0,.74),(-.2,.66),(.6,.60),(1.3,.50),(1.9,.36),(2.30,.26)],roof=[(-1.30,),(-.42,1.02),(.05,1.09),(.48,1.02),(1.22,)],rw=.36,crown=.08,sweepF=.40,sweepR=.40,quarter=(.30,.95),
  doors=(-.30,.66),nose=(.06,.14),tail=(.02,-.10),front='proto',rear='vert',rim=('disc',10),rimcol='1c2026',extras=[('wing',.42,-2.30,1.0),('fin',.17),('splitter',),('canards',)],roofmat='glass',dy=-.15,dz=-.02,exh=2,style=2,seat='22252b',plate=(.62,.30),eq=(.94,.66)),
# 21 · cam tavanli fastback: sivri kuyruk, ince burun
'yakamoz_gt':D(color='813688',wR=.37,ax=(-1.44,1.48),z=(-2.44,2.36),W=.955,sill=.14,box=.0,waist=.07,nosew=.74,tailw=.66,drop=.01,flare=.035,fend=.02,
  deck=[(-2.44,.76),(-1.8,.88),(-1.0,.88),(0,.82),(.7,.82),(1.48,.74),(2.0,.61),(2.36,.47)],roof=[(-2.36,),(-1.06,1.16),(-.34,1.275),(.16,1.23),(1.16,)],rw=.52,crown=.065,sweepF=.44,sweepR=.30,quarter=(.36,.93),
  doors=(-.66,.78),nose=(.24,.05),tail=(.18,-.04),front='barlight',rear='slit',rim=('blade',11),rimcol='c9ccd2',extras=[('chromeline',.07)],roofmat='glass',dy=-.03,exh=2,style=0,seat='e2d8c8',plate=(.36,.24),eq=(.66,.52)),
}

# v5 duzeltmeleri: keskin burun, dolu camurluk, daha basik kabin
def _kald(d,h): z1=d[-1][0];z0=z1-1.1;return [(z,round(y+h*max(0,min(1,(z-z0)/(z1-z0))),3)) for z,y in d]
K=lambda b=1.9,o=1.2,**q:dict(burun_kirim=b,omuz=o,kose_on=.30,kose_arka=.20,**q)
YENI={
'yildirim_hb':D(box=.50,h=.03,nose=(.04,.0),kafes=K(),roof=[(-1.90,),(-1.60,1.33),(-.55,1.415),(.12,1.375),(1.10,)],dy=.09),
'doruk_20t':D(box=.35,h=.08,W=.95,nosew=.92,tailw=.90,nose=(.05,.0),tail=(.05,.0),kafes=K(1.7,1.0),roof=[(-1.98,),(-1.10,1.28),(-.20,1.40),(.52,1.33),(1.52,)],dy=.06),
'zumrut_r':D(box=.40,h=.09,nosew=.90,nose=(.05,.0),kafes=K()),
'yanki_q':D(box=.50,h=.08,nosew=.92,nose=(.04,.0),kafes=K(2.0,1.3),roof=[(-1.66,),(-.92,1.34),(-.30,1.40),(.22,1.35),(1.10,)],dy=.07),
'ayaz_gt':D(box=.32,h=.10,nosew=.90,tailw=.88,nose=(.06,.0),kafes=K(1.8,1.1)),
'kuzgun_s9':D(box=.30,h=.10,nosew=.90,nose=(.07,.0),kafes=K(1.8,1.1)),
'yakamoz_gt':D(box=.25,h=.10,nosew=.88,tailw=.84,nose=(.08,.0),tail=(.08,.0),kafes=K(1.6,1.0)),
'kordon_6':D(box=.50,h=.07,nosew=.92,nose=(.04,.0),kafes=K()),
'ruzgar_s':D(box=.20,h=.07,nosew=.86,tailw=.86,nose=(.08,.0),kafes=K(1.4,.9)),
'volkan_8':D(box=.10,h=.07,nosew=.84,tailw=.84,nose=(.10,.0),waist=.08,kafes=K(1.1,.7)),
'simsek_r':D(W=1.0,wR=.335,waist=.12,nosew=.96,h=.10,fend=.0,drop=.0,kafes=K(1.3,.9,camurluk=.17),eserbest=.16),
'poyraz_zr':D(h=.05,kafes=K(1.4,.9,camurluk=.12)),
'safak_v10':D(h=.06),
}
# LR tek yuzeye oturur: isik seridine, izgara kenarina, kaput cizgisine binmez
for c,p_,e_ in (('doruk_20t',.15,.47),('yakamoz_gt',.15,.47),('simsek_r',.30,.74),('kivilcim_88',.24,.65),('ada_rs',.20,.69)): CARS[c]['plate']=(p_,CARS[c]['plate'][1]);CARS[c]['eq']=(e_,CARS[c]['eq'][1])
YENI['simsek_r']['eserbest']=.05
for c,q in YENI.items():
    h=q.pop('h',0);CARS[c].update(q);CARS[c]['deck']=_kald(CARS[c]['deck'],h)
