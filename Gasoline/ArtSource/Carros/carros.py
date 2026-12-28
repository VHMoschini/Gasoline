# Os carros. Medidas lidas das pranchas do Ian; frente, lanternas, janelas e pintura redesenhadas
# para nao lembrar modelo nem marca real. Nomes sao so do jogo.
from pecas import *

def grille(C,q,n=4,vert=False,col='black:.13',bar='black:.5',rim='black:.2'):
    B=C.body;B.stamp(C.shellF,'+f',[(p[0]*1.03,p[1]+(.012 if p[1]>q[0][1]+.01 else -.012)) for p in q],.008,rim,thr=.05);B.stamp(C.shellF,'+f',q,.012,col,thr=.05)
    x0=min(p[0] for p in q);x1=max(p[0] for p in q);z0=min(p[1] for p in q);z1=max(p[1] for p in q)
    for i in range(n):
        t=(i+.5)/n
        if vert: x=lerp(x0,x1,t);P=[(x,z0+.008),(x,z1-.008)]
        else: z=lerp(z0,z1,t);P=[(x0+.02,z),(x1-.02,z)]
        B.line(C.shellF,'+f',P,.012,bar,.02,thr=.05)
def sq(x0,x1,z0,z1,sl=0): return [(x0,z0),(x1,z0+sl),(x1,z1),(x0,z1)]
def hoodline(C,pts,w=.011): C.body.line(C.shellF,'+z',pts,w,mirror=True,thr=.3)
def side(C,f0,f1,z0,z1,col,out=.02,seg=True):
    C.body.stamp(C.shellF,'+x',[(f1,z0),(f0,z0),(f0,z1),(f1,z1)],out,col,True)
def stockbump(C,col='black:.3',cols=None,d=.06,lip=None,rear=True):
    P=Part('Bumper_Serie');z=C.bz;h=C.bh/2
    pr=[(-.03,z+h),(d*.8,z+h*.95),(d,z+h*.6),(d,z-h*.55),(d*.55,z-h),(-.03,z-h)]
    F=shellpart(P,C,True,pr,col,z-h*.6,z+h*.6,cols=cols);G=shellpart(P,C,False,pr,col,z-h*.6,z+h*.6,cols=cols)
    if lip:
        b=C.sill-.03;q=[(-.03,z-h+.02),(d*.35,z-h),(d*.45,b+.07),(d*1.25,b+.015),(d*1.2,b),(-.05,b)]
        shellpart(P,C,True,q,lip,b+.04,z-h);shellpart(P,C,False,[(-.03,z-h+.02),(d*.3,z-h),(d*.3,b+.06),(-.02,b+.02),(-.06,b+.02)],lip,b+.04,z-h)
    return P,F,G

def tijolo():
    C=Car(name='Tijolo',W=.88,wb=2.42,nose=1.98,tail=-1.86,R=.325,belt=[(-1.90,.90),(-1.2,.965),(.85,.955),(1.3,.925),(1.98,.83)],
        ghspan=(.88,-1.80),roof=(.27,-1.16),rz=1.44,gw0=(.755,.72,.795),gw1=(.575,.555,.60),crown=.035,rake=[(.25,.05),(.55,0),(.85,.05)],rakeT=[(.3,.03),(.6,0),(.95,.07)],
        bz=.475,bh=.17,sp=(-1.62,.66,.50),rack=(.12,-1.02),hood=(1.28,.24,.50),lc=('black:.35','amber:.8','red:.75'),paint='Cars_White')
    B=C.body
    C.windows([[(.66,.975),(-.40,.975),(-.40,1.345),(.215,1.345)],[(-.49,.975),(-1.06,.985),(-1.22,1.09),(-1.03,1.345),(-.49,1.345)]])
    C.wipers();C.door(.72,-.45);C.mirror(.60,.96)
    # frente: quatro projetores quadrados e grade em colmeia vertical, faixa clara no centro
    grille(C,sq(-.74,.74,.625,.785),0);C.body.stamp(C.shellF,'+f',sq(-.30,.30,.64,.77),.016,'black:.22',thr=.05)
    for i in range(9): x=-.27+i*.0675;B.line(C.shellF,'+f',[(x,.65),(x,.76)],.018,'black:.45',.024,thr=.05)
    C.lamp(sq(.555,.715,.645,.768),'lamp',out=.03);C.lamp(sq(.355,.505,.645,.768),'lamp',out=.03)
    hoodline(C,[(.50,1.90),(.56,.98)]);hoodline(C,[(.0,.985),(.62,.955)])
    for i in range(6): B.line(C.shellF,'+z',[(.13+i*.055,1.03),(.13+i*.055,1.13)],.018,'black:.15',.004,mirror=True)
    # traseira: lanternas em L deitado
    C.lamp(sq(.42,.735,.64,.70),'tail',True,rim=None);C.lamp(sq(.60,.735,.705,.80),'blink',True,rim=None);C.lamp(sq(.42,.59,.705,.75),'white:.95',True,rim=None)
    B.stamp(C.shellF,'-f',sq(-.40,.40,.635,.76),.008,'black:.2',thr=.05);C.plate(.70,True,.30,.095)
    side(C,1.94,-1.80,.50,.545,'black:.3',.016);side(C,1.80,1.66,.70,.745,'blink',.012)
    side(C,C.ax[0]-.40,C.ax[1]+.40,.235,.29,'black:.25',.018)
    P,F,G=stockbump(C,lip='black:.24');P.stamp(F,'+f',sq(.47,.65,.455,.505),.012,'blink',True);C.plate(.47,False,part=P,y=on(F,.1,.47,True))
    P.stamp(P.F[:],'+f',sq(.44,.60,.29,.36),.016,'lamp',True,thr=.3)
    pipe(P,.42,C.tail+.02,.255,.036)
    s=spoiler(C,'Arco');s.name='Spoiler_Serie'
    return C,P,s,'Serie'


def popup(C,x,f,w=.27,l=.30,h=.13,sl=.03):
    """farol escamoteavel aberto."""
    B=C.body;z0=C.up(x,f+l*.4)-.02;z1=C.up(x,f-l*.5);a=f+l*.5
    p=f-l*.5;T=[(-w/2,a,z0+h+.02),(w/2,a,z0+h+.02),(w/2,p,z1+.015),(-w/2,p,z1+.015)];D=[(-w/2,a-sl,z0-.03),(w/2,a-sl,z0-.03),(w/2,p,z1-.03),(-w/2,p,z1-.03)]
    T=[V((x+q[0],q[1],q[2])) for q in T];D=[V((x+q[0],q[1],q[2])) for q in D];B.face(T[::-1],'paint',True);B.grid([T,D],'black:.22',True,loop=True)
    B.box((x,a-.004,z0+h*.52+.005),(w*.80,.03,h*.72),'lamp',.012,mirror=True)
def serie(P,kind): P.name=kind+'_Serie';return P

def trovao():
    C=Car(name='Trovao',W=.94,wb=2.52,nose=2.04,tail=-2.26,R=.335,belt=[(-2.26,.86),(-1.65,.97),(-1.0,.955),(-.3,.92),(.65,.925),(1.4,.885),(2.04,.80)],
        ghspan=(.66,-1.78),roof=(.10,-.92),rz=1.35,gw0=(.785,.70,.83),gw1=(.60,.57,.625),crown=.035,bulge=.03,rake=[(.25,.08),(.5,.0),(.82,-.03)],rakeT=[(.3,.12),(.6,0),(.88,.05)],bow=(.10,.08),taper=(.93,.93),flare=.022,
        bz=.46,bh=.16,sp=(-1.97,.74,.55),rack=(.0,-.85),hood=(1.25,.25,.56),lc=('black:.28','black:.28','amber:.8'),paint='Cars_Yellow')
    B=C.body
    C.windows([[(.47,.945),(-.50,.945),(-.50,1.255),(.11,1.255)],[(-.57,.955),(-1.10,.99),(-1.17,1.03),(-.94,1.25),(-.57,1.255)]],ws=(.12,.92,.08),rg=(.20,.90,.09))
    C.wipers();C.door(.50,-.68,hc='steel:.8');C.mirror(.42,.93,'steel:.8',(.14,.08,.10))
    grille(C,sq(-.80,.80,.60,.765),0)
    for x,r in((.665,.072),(.475,.062)): C.round_lamp(x,.682,r,ring='steel:.7',out=.045)
    for i in range(3): B.line(C.shellF,'+f',[(-.37,.635+i*.047),(.37,.635+i*.047)],.013,'steel:.75',.03,thr=.05)
    hoodline(C,[(.66,1.95),(.70,.72)]);hoodline(C,[(0,.735),(.74,.705)]);B.box((.26,1.22,C.up(.26,1.22)+.012),(.11,.34,.035),'black:.2',.01,mirror=True,topf=.8)
    for i in range(3): x=.44+i*.125;C.lamp(sq(x,x+.085,.60,.755),'tail',True,rim='steel:.7',rimw=.012)
    C.plate(.68,True,.30,.10);side(C,1.88,1.76,.62,.70,'blink',.014);side(C,C.ax[0]-.42,C.ax[1]+.42,.235,.275,'steel:.75',.016)
    P=bumper(C,'Cromado');C.plate(.44,False,part=P,y=2.13);return C,serie(P,'Bumper'),serie(spoiler(C,'Rabeta'),'Spoiler'),'Estrela',None,serie(livery(C,'Faixas'),'Livery')

def serra():
    C=Car(name='Serra',W=.87,wb=2.38,nose=2.0,tail=-2.0,R=.325,belt=[(-2.0,.82),(-1.6,.875),(.76,.865),(1.3,.80),(2.0,.645)],
        ghspan=(.78,-1.86),roof=(.13,-.98),rz=1.30,gw0=(.745,.70,.785),gw1=(.565,.545,.59),crown=.03,rake=[(.25,.05),(.5,0),(.65,.03)],rakeT=[(.3,.05),(.6,0),(.85,.07)],flcol='black:.28',flare=.026,
        bz=.46,bh=.17,sp=(-1.76,.68,.5),rack=(.0,-.85),hood=(1.15,.23,.46),lc=('black:.32','white:.95','red:.75'),paint='Cars_Turquoise')
    B=C.body
    C.windows([[(.54,.885),(-.44,.885),(-.47,1.215),(.08,1.215)],[(-.53,.885),(-1.22,.91),(-1.36,.97),(-.98,1.20),(-.56,1.215)]],rg=(.10,.90,.08))
    C.wipers();C.door(.62,-.50);C.mirror(.50,.875)
    popup(C,.56,1.72);grille(C,sq(-.50,.50,.575,.625),2);C.lamp(sq(.60,.76,.565,.615),'blink',rim=None)
    hoodline(C,[(.36,1.86),(.44,.84)]);hoodline(C,[(0,.86),(.60,.83)])
    B.stamp(C.shellF,'-f',sq(-.76,.76,.60,.765),.008,'black:.18',thr=.05)
    C.lamp(sq(.33,.73,.625,.67),'tail',True,rim=None);C.lamp(sq(.33,.60,.69,.735),'tail',True,rim=None);C.lamp(sq(.62,.73,.69,.735),'blink',True,rim=None);C.plate(.68,True,.28,.095)
    side(C,1.9,-1.9,.545,.60,'black:.28',.014);side(C,C.ax[0]-.40,C.ax[1]+.40,.235,.33,'black:.26',.014);side(C,1.86,1.72,.64,.68,'blink',.014) if 0 else None
    P,F,G=stockbump(C,lip='black:.24');P.stamp(F,'+f',sq(-.30,.30,.42,.50),.008,'black:.12');C.plate(.36,False,part=P,w=.30,y=on(F,.1,.46,True)-.03)
    P.stamp(F,'+f',sq(.46,.68,.455,.505),.012,'blink',True)
    pipe(P,.45,C.tail+.03,.26,.042);return C,P,serie(spoiler(C,'Rabeta'),'Spoiler'),'Copo'

def brutal():
    C=Car(name='Brutal',W=.90,wb=2.28,nose=2.06,tail=-1.94,R=.35,sill=.25,belt=[(-1.94,.95),(-1.5,.985),(.74,.975),(1.35,.94),(2.06,.85)],
        ghspan=(.77,-1.70),roof=(.16,-1.02),rz=1.43,gw0=(.77,.72,.81),gw1=(.60,.57,.625),crown=.035,rake=[(.25,.05),(.55,0),(.87,.05)],rakeT=[(.3,.04),(.6,0),(1,.07)],flare=.085,flw=.10,ww=.29,
        bz=.47,bh=.18,sp=(-1.72,.70,.52),rack=(.05,-.9),hood=(1.22,.26,.50),lc=('blue:.62','orange:.85','black:.3'),paint='Cars_White')
    B=C.body
    C.windows([[(.55,.995),(-.50,.995),(-.50,1.335),(.13,1.335)],[(-.58,.995),(-.98,1.005),(-1.22,1.10),(-1.05,1.33),(-.58,1.335)]])
    C.wipers();C.door(.60,-.56);C.mirror(.50,.985)
    grille(C,sq(-.76,.76,.635,.80),0);C.lamp(sq(.47,.72,.655,.78),'lamp',out=.03,rim='black:.3')
    for i in range(4): B.line(C.shellF,'+f',[(-.40,.66+i*.038),(.40,.66+i*.038)],.012,'black:.45',.02,thr=.05)
    hoodline(C,[(.60,1.96),(.66,.86)]);hoodline(C,[(0,.88),(.68,.84)])
    for i in range(3): B.stamp(C.shellF,'+z',[(.16,1.62-i*.12),(.44,1.58-i*.12),(.44,1.53-i*.12),(.16,1.57-i*.12)],.004,'black:.14',True)
    C.lamp(sq(.44,.76,.66,.735),'tail',True,rimw=.014);C.lamp(sq(.44,.60,.755,.815),'white:.95',True,rim=None);C.lamp(sq(.60,.76,.755,.815),'blink',True,rim=None);B.stamp(C.shellF,'-f',sq(-.34,.34,.655,.80),.01,'black:.18');C.plate(.725,True,.28,.095)
    # tomada de ar atras da porta e para-lamas alargados
    x=C.side(-.68,.62);B.box((x+.03,-.70,.62),(.09,.13,.36),'black:.22',.02,mirror=True,top=.9)
    side(C,.62,-.62,.25,.36,'black:.28',.05)
    P,F,G=stockbump(C,'paint:.6',lip='black:.26',d=.07);y=on(F,.3,.47,True)
    P.stamp(F,'+f',sq(-.5,.5,.41,.52),.008,'black:.14');P.stamp(F,'+f',sq(.62,.76,.44,.50),.012,'blink',True)
    for x in(.18,.42): lampod(P,x,y+.05,.565,.085)
    for x in(-.05,.07): P.cyl((-.45+x,C.tail-.0,.285),.038,.2,'steel:.45',10,'f',caps='black:.08')
    for f in C.ax: P.box((C.W-.03,f-C.R-.11,.21),(.24,.014,.20),'orange:.7',.004,mirror=True)
    return C,P,serie(spoiler(C,'Dupla'),'Spoiler'),'Trilha',None,serie(livery(C,'Raio'),'Livery')

def cacamba():
    C=Car(name='Cacamba',W=.89,wb=2.56,nose=2.02,tail=-2.24,R=.34,belt=[(-2.24,.96),(-.62,.965),(.82,.955),(1.4,.915),(2.02,.82)],bed=(-2.13,-.66),bedz=.755,
        ghspan=(.84,-.60),roof=(.29,-.50),rz=1.45,gw0=(.765,.775,.80),gw1=(.585,.60,.61),rgbow=.02,crown=.035,rake=[(.25,.05),(.55,0),(.84,.05)],rakeT=[(.3,.02),(1,.0)],bow=(.14,.04),taper=(.91,.97),flare=.035,
        bz=.475,bh=.17,sp=(-2.02,.80,.70),rack=(.18,-.40),hood=(1.25,.24,.50),lc=('red:.8','black:.3','amber:.8'),paint='Cars_Red')
    B=C.body
    C.windows([[(.62,.975),(-.42,.975),(-.42,1.345),(.215,1.345)]],rg=(.14,.90,.08))
    C.wipers();C.door(.68,-.44);C.mirror(.56,.965)
    grille(C,sq(-.75,.75,.61,.775),0);C.lamp([(.47,.63),(.70,.63),(.70,.758),(.53,.758)],'lamp',out=.028);B.line(C.shellF,'+f',[(-.42,.692),(.42,.692)],.035,'paint:.8',.022,thr=.05)
    for z in(.645,.735): B.line(C.shellF,'+f',[(-.42,z),(.42,z)],.014,'black:.45',.02,thr=.05)
    hoodline(C,[(.52,1.94),(.60,.94)]);hoodline(C,[(0,.95),(.64,.92)])
    C.lamp(sq(.70,.82,.62,.74),'tail',True,rimw=.012);C.lamp(sq(.70,.82,.75,.80),'white:.95',True,rim=None);C.lamp(sq(.70,.82,.81,.87),'blink',True,rim=None)
    B.stamp(C.shellF,'-f',sq(-.60,.60,.64,.87),.012,'paint:.55');B.stamp(C.shellF,'-f',sq(-.16,.16,.80,.835),.022,'black:.2');C.plate(.70,True,.30,.095)
    for i in range(5): B.stamp(C.shellF,'+z',[(.06+i*.125,-2.05),(.11+i*.125,-2.05),(.11+i*.125,-.75),(.06+i*.125,-.75)],.018,'black:.42',True)
    side(C,1.9,-2.12,.50,.55,'black:.3',.016);side(C,C.ax[0]-.42,C.ax[1]+.42,.235,.29,'black:.25',.018)
    P,F,G=stockbump(C,lip='paint:.45');P.stamp(F,'+f',sq(.47,.66,.455,.505),.012,'blink',True);C.plate(.47,False,part=P,y=on(F,.1,.47,True));pipe(P,-.45,C.tail+.02,.26,.036)
    E=Part('Extra_Serie');z=1.50;f=-.74;X=.70   # santantonio com farois e estepe
    E.tube([(-X,f,.93),(-X*.86,f,z-.10),(-X*.74,f,z),(X*.74,f,z),(X*.86,f,z-.10),(X,f,.93)],.030,'steel:.42',7);E.tube([(X*.80,f-.02,z-.06),(X*.98,f-.75,.93)],.026,'steel:.42',6,mirror=True)
    for x in(.24,.50): lampod(E,x,f+.04,z+.09,.068)
    E.cyl((0,-1.15,.98),.32,.20,'black:.28',16,'z',bev=.05,rot=(-32,0,0),caps='black:.2');E.cyl((0,-1.143,.99),.19,.20,'steel:.55',12,'z',bev=.03,rot=(-32,0,0),caps='steel:.4')
    return C,P,None,'Raiada',E

def fumaca():
    C=Car(name='Fumaca',W=.895,wb=2.46,nose=2.12,tail=-2.12,R=.335,sill=.215,low=.38,belt=[(-2.12,.86),(-1.5,.905),(-.6,.88),(.8,.87),(1.4,.80),(2.12,.665)],
        ghspan=(.82,-1.55),roof=(.12,-.98),rz=1.29,gw0=(.755,.70,.80),gw1=(.575,.55,.60),crown=.035,rake=[(.2,.06),(.5,0),(.69,.05)],rakeT=[(.25,.05),(.6,0),(.9,.05)],bow=(.20,.13),taper=(.90,.90),flare=.07,flw=.075,ww=.27,wsbow=.14,
        bz=.45,bh=.18,sp=(-1.88,.70,.52),rack=(.0,-.88),hood=(1.30,.25,.50),lc=('white:.95','pink:.7','blue:.6'),paint='Cars_Violet')
    B=C.body
    C.windows([[(.58,.895),(-.52,.905),(-.55,1.215),(.07,1.215)],[(-.61,.91),(-1.10,.925),(-1.16,.975),(-.97,1.20),(-.63,1.215)]],rg=(.12,.90,.08))
    C.wipers();C.door(.64,-.58);C.mirror(.55,.885,'paint',(.16,.10,.10))
    C.lamp([(.34,.585),(.70,.60),(.70,.655),(.40,.635)],'lamp',out=.022);C.lamp([(.715,.60),(.79,.605),(.79,.66),(.715,.657)],'blink',rim=None)
    B.stamp(C.shellF,'+f',sq(-.29,.29,.585,.625),.008,'black:.13',thr=.05)
    hoodline(C,[(.58,2.0),(.66,.90)]);hoodline(C,[(0,.92),(.68,.88)]);B.stamp(C.shellF,'+z',[(.20,1.42),(.42,1.48),(.42,1.38),(.20,1.32)],.004,'black:.14',True);B.stamp(C.shellF,'+z',[(.20,1.28),(.42,1.34),(.42,1.24),(.20,1.18)],.004,'black:.14',True)
    C.lamp([(.30,.655),(.76,.655),(.76,.76),(.36,.76)],'tail',True,rimw=.014);C.lamp(sq(.44,.60,.685,.73),'white:.95',True,out=.024,rim=None);C.lamp(sq(.63,.74,.685,.73),'blink',True,out=.024,rim=None)
    for i in range(3): z=.50+i*.045;B.stamp(C.shellF,'+x',[(C.ax[0]-.62,z),(C.ax[0]-.49,z),(C.ax[0]-.49,z+.022),(C.ax[0]-.58,z+.022)],.006,'black:.15',True)
    side(C,C.ax[0]-.46,C.ax[1]+.46,.20,.30,'paint:.45',.045)
    P,F,G=stockbump(C,'paint',lip='paint:.5',d=.07);P.stamp(F,'+f',sq(.44,.60,.46,.50),.012,'blink',True)
    L=P.F[:];P.stamp(L,'+f',sq(-.40,.40,.265,.385),.012,'black:.13',thr=.3);P.stamp(L,'+f',sq(-.32,.32,.285,.365),.022,'steel:.45',thr=.3);P.stamp(L,'+f',[(.50,.28),(.74,.30),(.70,.385),(.48,.385)],.012,'black:.13',True,thr=.3)
    C.plate(.50,True,part=P,y=on(G,.1,.47,False));P.cyl((-.48,C.tail-.0,.27),.062,.24,'steel:.55',12,'f',caps='black:.08')
    return C,P,serie(spoiler(C,'AsaGT'),'Spoiler'),'Raiada'

def marmita():
    C=Car(name='Marmita',W=.88,wb=2.24,nose=2.02,tail=-1.92,R=.325,sill=.25,mid=.66,belt=[(-1.92,1.04),(1.55,1.04),(1.80,1.0),(2.02,.84)],
        ghspan=(1.78,-1.86),roof=(1.34,-1.66),rz=1.66,gw0=(.80,.78,.835),gw1=(.68,.67,.70),crown=.03,rake=[(.25,.05),(.55,0),(.86,.03)],rakeT=[(.3,.03),(.6,0),(1.1,.03)],bow=(.16,.10),taper=(.92,.94),wsbow=.13,rgbow=.09,topcol='white:.9',roofin=.09,roofcrown=.045,flare=.02,
        bz=.455,bh=.17,sp=(-1.42,.62,.46),rack=(.95,-.95),hood=(1.02,.24,.44),lc=('white:.92','black:.3','red:.75'),paint='Cars_Orange')
    B=C.body;t,b=1.50,1.115
    C.windows([[(1.42,b),(.62,b),(.62,t),(1.22,t)],[(.50,b),(-.42,b),(-.42,t),(.50,t)],[(-.54,b),(-1.42,b),(-1.42,t-.10),(-1.32,t),(-.54,t)]],ws=(.12,.86,.09),rg=(.14,.86,.10))
    C.wipers();C.door(1.50,.56,z0=.36,hc='steel:.8');C.mirror(1.42,1.09,'steel:.75',(.12,.08,.17))
    B.line(C.shellF,'+x',[(-.48,1.03),(-.48,.36),(.50,.36)],.012,mirror=True);B.line(C.shellF,'+x',[(-1.55,.80),(.50,.80)],.022,'black:.2',mirror=True)
    # frente: grade baixa com barras, farois quadrados altos: nada de emblema redondo nem V
    grille(C,sq(-.42,.42,.62,.74),3);C.lamp(sq(.53,.735,.62,.745),'lamp',out=.03,rim='steel:.7');C.lamp(sq(.53,.735,.765,.80),'blink',rim=None)
    B.stamp(C.shellF,'+f',sq(-.74,.74,.565,.595),.012,'white:.92')
    B.stamp(C.shellF,'+x',[(-1.95,.87),(1.86,.87),(1.86,.905),(-1.95,.905)],.006,'white:.92',True)
    C.lamp(sq(.62,.76,.60,.68),'tail',True,rimw=.012);C.lamp(sq(.62,.76,.69,.75),'blink',True,rim=None);C.lamp(sq(.62,.76,.76,.80),'white:.95',True,rim=None)
    B.line(C.shellF,'-f',[(-.54,.98),(-.54,.56),(.54,.56),(.54,.98)],.012);B.box((0,C.rear(0,.86)-.012,.86),(.16,.03,.03),'steel:.8',.006);C.plate(.68,True)
    for i in range(4): B.line(C.shellF,'+x',[(-1.72,.70+i*.04),(-1.48,.70+i*.04)],.014,'black:.15',.004,mirror=True) if 0 else None
    P,F,G=stockbump(C,'white:.8',cols=['white:.95','white:.9','white:.75','white:.45','white:.3']);C.plate(.45,False,part=P,y=on(F,.1,.455,True));pipe(P,-.5,C.tail+.0,.27,.034)
    return C,P,None,'Calota',serie(extra(C,'Bagageiro'),'Extra')

def cunha():
    C=Car(name='Cunha',W=.92,wb=2.44,nose=2.10,tail=-2.06,R=.34,sill=.22,low=.38,mid=.58,belt=[(-2.06,.86),(-1.65,.885),(.62,.875),(1.2,.815),(1.65,.725),(2.10,.60)],
        ghspan=(.68,-1.76),roof=(-.06,-.90),rz=1.24,gw0=(.785,.70,.81),gw1=(.575,.55,.60),crown=.03,rake=[(.2,.10),(.44,0),(.61,.07)],rakeT=[(.25,.06),(.6,0),(.9,.04)],bow=(.18,.11),taper=(.90,.92),flare=.055,flw=.07,ww=.27,wsbow=.12,
        bz=.42,bh=.17,sp=(-1.82,.72,.54),rack=(-.16,-.84),hood=(1.10,.24,.46),lc=('black:.3','amber:.85','white:.95'),paint='Cars_Pink')
    B=C.body
    C.windows([[(.36,.895),(-.60,.895),(-.60,1.165),(-.14,1.165)],[(-.72,.90),(-1.12,.915),(-.93,1.12),(-.72,1.16)]],rg=(.08,.92,.075))
    C.wipers();C.door(.46,-.66);C.mirror(.36,.885,'paint',(.16,.10,.10))
    # farois finos fixos ligados por uma faixa, no lugar dos escamoteaveis
    B.stamp(C.shellF,'+f',sq(-.80,.80,.515,.575),.008,'black:.14',thr=.05);C.lamp([(.34,.53),(.76,.53),(.76,.562),(.38,.562)],'lamp',out=.024,rim=None)
    hoodline(C,[(.42,1.98),(.55,.78)]);hoodline(C,[(0,.80),(.66,.76)])
    for i in range(3): B.stamp(C.shellF,'+z',[(.12,1.36-i*.10),(.36,1.42-i*.10),(.36,1.37-i*.10),(.12,1.31-i*.10)],.004,'black:.14',True)
    B.stamp(C.shellF,'-f',sq(-.80,.80,.62,.77),.008,'black:.16',thr=.05)
    for i in range(4): C.lamp(sq(.32+i*.115,.41+i*.115,.645,.745),'tail' if i<3 else 'blink',True,rim=None)
    for i in range(4): B.line(C.shellF,'-f',[(-.27,.645+i*.033),(.27,.645+i*.033)],.012,'black:.42',.02)
    side(C,1.95,-1.95,.47,.51,'black:.28',.014);side(C,C.ax[0]-.46,C.ax[1]+.46,.205,.29,'paint:.45',.04)
    x=C.side(-.70,.68);B.stamp(C.shellF,'+x',[(-.62,.62),(-.74,.62),(-.80,.80),(-.70,.80)],.006,'black:.13',True)
    P,F,G=stockbump(C,'paint',lip='paint:.55',d=.06);P.stamp(F,'+f',sq(.52,.74,.40,.44),.012,'blink',True);L=P.F[:]
    P.stamp(L,'+f',sq(-.42,.42,.27,.345),.012,'black:.13',thr=.3);C.plate(.44,True,part=P,y=on(G,.1,.42,False))
    for x in(.44,.54): P.cyl((x,C.tail-.0,.265),.036,.2,'steel:.5',10,'f',caps='black:.08',mirror=True)
    return C,P,serie(spoiler(C,'Arco'),'Spoiler'),'Estrela'

def turbina():
    C=Car(name='Turbina',W=.91,wb=2.52,nose=2.10,tail=-2.12,R=.345,sill=.22,low=.40,mid=.66,belt=[(-2.12,.97),(-1.6,1.0),(-.4,.97),(.3,.945),(.92,.915),(1.5,.85),(2.10,.73)],
        ghspan=(.96,-1.62),roof=(.26,-1.06),rz=1.385,gw0=(.775,.72,.82),gw1=(.60,.575,.625),crown=.045,bulge=.012,rake=[(.2,.04),(.45,0),(.75,.10)],rakeT=[(.25,.07),(.6,0),(1.0,.05)],bow=(.24,.14),taper=(.88,.90),flare=.035,flw=.06,ww=.25,wsbow=.15,
        bz=.46,bh=.20,sp=(-1.88,.70,.52),rack=(.12,-.96),hood=(1.32,.25,.50),lc=('red:.8','white:.95','black:.3'),paint='Cars_Blue')
    B=C.body
    C.windows([[(.72,.965),(-.25,.99),(-.27,1.305),(.16,1.30)],[(-.33,.995),(-1.18,1.02),(-1.22,1.06),(-1.04,1.27),(-.35,1.305)]],rg=(.12,.90,.08))
    C.wipers();C.door(.80,-.28,rear=(-.28,-1.02));C.mirror(.68,.945,'paint',(.16,.10,.11))
    # frente: grade hexagonal larga e farois em bumerangue; sem boca trapezoidal unica
    C.lamp([(.42,.60),(.74,.635),(.76,.705),(.50,.655)],'lamp',out=.022);C.lamp([(.745,.62),(.81,.63),(.81,.70),(.765,.70)],'blink',rim=None)
    for q in([(-.32,.61),(-.26,.575),(.26,.575),(.32,.61),(.27,.66),(-.27,.66)],): B.stamp(C.shellF,'+f',q,.012,'black:.13',thr=.05)
    for i in range(7): x=-.21+i*.07;B.line(C.shellF,'+f',[(x-.012,.59),(x+.012,.645)],.013,'black:.5',.02,thr=.05)
    hoodline(C,[(.56,1.96),(.68,1.04)]);hoodline(C,[(0,1.06),(.70,1.02)])
    B.stamp(C.shellF,'+z',[(.22,1.60),(.34,1.62),(.46,1.36),(.34,1.34)],.004,'black:.14',True)
    C.lamp([(.42,.76),(.74,.72),(.74,.80),(.46,.83)],'tail',True,rimw=.013);C.lamp([(.60,.835),(.74,.82),(.74,.86),(.60,.87)],'blink',True,rim=None);B.stamp(C.shellF,'-f',sq(-.38,.38,.775,.80),.014,'tail');C.plate(.68,True)
    side(C,C.ax[0]-.44,C.ax[1]+.44,.205,.30,'paint:.45',.04);B.stamp(C.shellF,'+x',[(C.ax[0]-.50,.60),(C.ax[0]-.60,.60),(C.ax[0]-.68,.78),(C.ax[0]-.60,.78)],.006,'black:.13',True)
    P,F,G=stockbump(C,'paint',lip='paint:.55',d=.065);L=P.F[:]
    P.stamp(L,'+f',[(-.46,.27),(.46,.27),(.40,.42),(-.40,.42)],.012,'black:.13',thr=.25)
    for z in(.31,.36): P.line(L,'+f',[(-.40,z),(.40,z)],.012,'black:.45',.02,thr=.25)
    P.stamp(L,'+f',[(.54,.29),(.75,.32),(.72,.43),(.56,.40)],.012,'black:.13',True,thr=.25);P.cyl((.645,on(L,.645,.36,True)+.0,.36),.04,.04,'lamp',10,'f',mirror=True,bev=.006)
    P.stamp(L,'-f',sq(-.55,.55,.22,.33),.012,'black:.16',thr=.2)
    for x in(.42,): P.cyl((x,C.tail-.01,.275),.052,.22,'steel:.55',12,'f',caps='black:.08',mirror=True)
    return C,P,serie(spoiler(C,'Dupla'),'Spoiler'),'Leque'

class Antigo(Car):
    """o hatch que ja estava no jogo: malha importada, so para gerar as pecas novas em cima dela."""
    def __init__(s):
        import json,os
        for a,b in dict(name='Classico',W=.98,wb=2.20,nose=1.86,tail=-1.86,R=.355,gap=.07,sill=.24,low=.42,mid=.62,shk=.95,bev=.055,crown=.03,flare=.0,bow=(.06,.04),
            belt=[(-1.9,1.03),(-1.62,1.12),(-1.2,1.30),(.62,1.06),(1.0,.99),(1.88,.88)],ghspan=(.80,-1.72),roof=(.22,-1.0),rz=1.85,gw0=(.80,.80,.84),gw1=(.77,.77,.77),bed=None,
            bz=.47,bh=.19,sp=(-1.12,.74,.52),rack=(.10,-.95),hood=(1.28,.24,.50),lc=('black:.3','amber:.8','white:.95'),paint='Cars_Red',ww=.27,track=.885,tailz=.72).items(): setattr(s,a,b)
        s.ax=(1.10,-1.10);d=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'hatch_malha.json')))
        vs=[V(p) for p in d['v']];T=[d['t'][i:i+3][::-1] for i in range(0,len(d['t']),3)]
        # ilhas (retrovisor, limpador, macaneta) nao contam como superficie
        k=lambda p:(round(p.x,3),round(p.y,3),round(p.z,3));par={}
        def fd(a):
            while par.setdefault(a,a)!=a: a=par[a]
            return a
        for t in T:
            a=fd(k(vs[t[0]]))
            for i in t[1:]: par[fd(k(vs[i]))]=a;a=fd(a)
        bb={}
        for t in T:
            for i in t: q=bb.setdefault(fd(k(vs[i])),[]);q.append(vs[i])
        big={a for a,q in bb.items() if max(max(p[i] for p in q)-min(p[i] for p in q) for i in range(3))>1.0}
        A=[];S=[];s.body=Part('Corpo')
        for t in T:
            p=[vs[i] for i in t];c=[d['uv'][i] for i in t];u=sum(q[0] for q in c)/3;w=sum(q[1] for q in c)/3
            s.body.F.append((p,(u,w)))
            if fd(k(p[0])) not in big: continue
            A.append((p,None))
            if u>.5 and w>.5: S.append((p,None))
        s.bvh=s._bvh(A);s.src=S;s.shellF=[q for q in S if sum(p.z for p in q[0])/3<1.12];s.ghF=[]
        s.wsq=s.rgq=[]
def antigo(): return Antigo(),Part('Bumper_Serie'),None,'Serie'

ALL=dict(tijolo=tijolo,trovao=trovao,serra=serra,brutal=brutal,cacamba=cacamba,fumaca=fumaca,marmita=marmita,cunha=cunha,turbina=turbina,antigo=antigo)
