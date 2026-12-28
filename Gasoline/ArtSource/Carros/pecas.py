# Pecas trocaveis. Cada uma e gerada a partir da superficie do proprio carro, por isso encaixa em todos.
from corpo import *

def shellpart(P,C,front,prof,col,z0,z1,cols=None,keep=1.0,trim=None):
    """extruda um perfil [(afastamento,z)] pelo contorno do carro. Devolve as faces para receber detalhes."""
    H=C.hull(front,z0,z1);R=[]
    for d,z in prof: R.append([p+n*d+V((0,0,z)) for p,n in H])
    n0=len(P.F);P.grid(R,(lambda i,j:cols[i]) if cols else col,True,flip=front)
    P.face([r[0] for r in R][::-1] if front else [r[0] for r in R],cols[0] if cols else col,True)
    return P.F[n0:]
def nose(F,x=.02):
    return max(abs(p.y) for q,_ in F for p in q)
def on(F,x,z,front):
    """posicao f da peca em (x,z)."""
    vs=[];fs=[]
    for p,_ in F: fs.append(list(range(len(vs),len(vs)+len(p))));vs+=p
    b=BVHTree.FromPolygons(vs,fs);h=b.ray_cast(V((x,6 if front else -6,z)),V((0,-1 if front else 1,0)))
    return h[0].y if h[0] else None
def lampod(P,x,f,z,r,back=False,cage=False):
    P.cyl((x,f,z),r*.55,.09,'black:.25',10,'f',r2=r,mirror=True)
    P.cyl((x,f+.055,z),r,.03,'steel:.6',12,'f',mirror=True,bev=.006);P.cyl((x,f+.062,z),r*.82,.03,'lamp',12,'f',mirror=True,bev=.008)
def pipe(P,x,f,z,r=.04,mirror=False,col='steel:.45'):
    P.cyl((x,f,z),r,.20,col,10,'f',mirror=mirror,caps='black:.1');P.cyl((x,f-.095,z),r*1.12,.03,col,10,'f',mirror=mirror,caps='black:.08')

def bumper(C,style):
    P=Part('Bumper_'+style);b=C.sill;zb=C.bz;h=C.bh;W=C.W   # bz: centro do para-choque, bh: altura
    lo=b-.045
    if style=='Rua':        # saia inteira com boca larga
        pr=[(-.03,zb+h*.62),(.045,zb+h*.5),(.06,zb),(.045,b+.06),(.085,lo+.02),(.085,lo),(-.05,lo)]
        F=shellpart(P,C,True,pr,'paint',lo+.05,zb+h*.5);x=W*.52;m=(zb+b)/2-.02
        P.stamp(F,'+f',[(-x,b+.055),(x,b+.055),(x*.86,zb+h*.22),(-x*.86,zb+h*.22)],.008,'black:.14')
        for i in range(3): z=b+.075+i*.045;P.line(F,'+f',[(-x*.93,z),(x*.93,z)],.012,'black:.5',.014)
        P.stamp(F,'+f',[(x+.06,b+.07),(W*.86,b+.09),(W*.86,zb+h*.05),(x+.03,zb+h*.05)],.008,'black:.14',True)
        for s in(1,): 
            f=on(F,W*.71,(b+zb)/2+.02,True)
            if f: P.cyl((W*.71,f-.01,(b+zb)/2+.03),.045,.05,'lamp',10,'f',mirror=True,bev=.008)
        P.line(F,'+f',[(-W*.93,lo+.022),(W*.93,lo+.022)],.02,'black:.2',.006)
        F=shellpart(P,C,False,[(-.03,zb+h*.62),(.045,zb+h*.5),(.055,zb),(.04,b+.05),(.02,lo),(-.06,lo)],'paint',lo+.05,zb+h*.5)
        P.stamp(F,'-f',[(-W*.6,lo),(W*.6,lo),(W*.5,b+.12),(-W*.5,b+.12)],.01,'black:.16')
        f=on(F,W*.42,b+.04,False) or C.tail
        for x in(.0,.16,.32): P.box((x*W/.9,f-.02,b+.02),(.016,.12,.13),'black:.35',.004,mirror=x>0)
        pipe(P,W*.52,f+.0,b+.035,.045,True)
    elif style=='Drift':    # intercooler a mostra, aletas e labio fundo
        pr=[(-.03,zb+h*.6),(.05,zb+h*.45),(.055,zb-.02),(.075,b+.05),(.14,lo+.015),(.15,lo-.012),(-.05,lo-.012)]
        F=shellpart(P,C,True,pr,'paint',lo+.05,zb+h*.45,cols=['paint','paint','paint','paint','black:.3','black:.2']);x=W*.42
        P.stamp(F,'+f',[(-x-.03,b+.045),(x+.03,b+.045),(x+.03,zb+h*.16),(-x-.03,zb+h*.16)],.006,'black:.12')
        P.stamp(F,'+f',[(-x,b+.07),(x,b+.07),(x,zb+h*.05),(-x,zb+h*.05)],.016,'steel:.42')
        n=5
        for i in range(n): z=lerp(b+.085,zb+h*.05-.015,i/(n-1));P.line(F,'+f',[(-x+.02,z),(x-.02,z)],.008,'steel:.85',.021)
        P.stamp(F,'+f',[(x+.08,b+.07),(W*.88,b+.10),(W*.84,zb+h*.02),(x+.12,zb-.02)],.007,'black:.14',True)
        for i,z in enumerate((b+.10,b+.19)):   # aletas laterais
            fe=C.ax[0]+C.R+C.gap+.05;f1=C.nose-C.bow[0]-.10;xs=C.side(fe,z)+.04
            P.face([(xs,fe,z+.03),(xs+.10,fe+.01,z+.045),(xs+.03,f1,z-.01),(xs-.03,f1,z-.015)],'black:.35',True)
            P.face([(xs,fe,z+.022),(xs+.10,fe+.01,z+.037),(xs+.03,f1,z-.018),(xs-.03,f1,z-.023)][::-1],'black:.15',True)
        F=shellpart(P,C,False,[(-.03,zb+h*.6),(.05,zb+h*.45),(.05,zb),(.07,b+.06),(.11,lo+.02),(.10,lo),(-.06,lo)],'paint',lo+.05,zb+h*.45)
        P.stamp(F,'-f',[(-W*.46,lo),(W*.46,lo),(W*.38,b+.13),(-W*.38,b+.13)],.01,'black:.16')
        f=on(F,W*.3,b+.05,False) or C.tail
        P.cyl((W*.62,f-.03,b+.05),.075,.22,'steel:.5',12,'f',caps='black:.08',rot=(-6,0,0))
        P.box((0,f-.015,b+.035),(.018,.13,.14),'black:.35',.004)
        for x in(.18,.34): P.box((x*W/.9,f-.015,b+.035),(.016,.12,.13),'black:.35',.004,mirror=True)
    elif style=='Rali':     # chapa de protecao, quebra-mato e farois redondos
        F=shellpart(P,C,True,[(-.03,zb+h*.5),(.05,zb+h*.42),(.06,zb-h*.3),(.03,zb-h*.45),(-.05,zb-h*.45)],'black:.3',zb-h*.3,zb+h*.3)
        f=on(F,0,zb,True) or C.nose+.06
        P.grid([[V((-W*.62,f+.01,zb-h*.35)),V((W*.62,f+.01,zb-h*.35))],[V((-W*.5,f-.16,b-.05)),V((W*.5,f-.16,b-.05))]],'steel:.55')
        P.face([V((-W*.62,f+.0,zb-h*.35)),V((-W*.5,f-.17,b-.05)),V((W*.5,f-.17,b-.05)),V((W*.62,f+.0,zb-h*.35))],'black:.2')
        for x in(-.3,0,.3): P.box((x*W/.9,f-.075,(zb-h*.35+b-.05)/2+.006),(.03,.19,.02),'steel:.3',.004,rot=(35,0,0))
        t=zb+h*.5+.15;y=f+.07
        P.tube([(-W*.66,f-.03,zb),(-W*.62,y,zb+.05),(-W*.58,y,t),(W*.58,y,t),(W*.62,y,zb+.05),(W*.66,f-.03,zb)],.024,'steel:.35',6)
        for x in(.17,): P.tube([(x,y,zb-.02),(x,y,t)],.018,'steel:.35',6,mirror=True)
        for x in(W*.20,W*.46): lampod(P,x,y+.05,zb+h*.5+.05,.078)
        F=shellpart(P,C,False,[(-.03,zb+h*.5),(.05,zb+h*.42),(.06,zb-h*.35),(.02,zb-h*.5),(-.05,zb-h*.5)],'black:.3',zb-h*.3,zb+h*.3)
        g=on(F,.1,zb,False) or C.tail-.06
        for x in(W*.7,): P.box((x,C.ax[1]-C.R-.10,b-.045),(.24,.014,.20),'red:.75',.004,mirror=True)
        P.box((0,g-.03,zb-.02),(.10,.08,.06),'steel:.4',.01);P.cyl((0,g-.08,zb-.02),.035,.02,'red:.7',10,'f',bev=.004)
        pipe(P,W*.5,g+.06,b+.03,.042)
    elif style=='Cromado':  # lamina cromada com garras
        k=zb+.0
        pr=[(-.03,k+.075),(.06,k+.07),(.095,k+.035),(.095,k-.03),(.06,k-.065),(-.03,k-.07)]
        F=shellpart(P,C,True,pr,'steel:.72',k-.05,k+.05,cols=['steel:.95','steel:.9','steel:.62','steel:.4','steel:.25']);f=on(F,W*.3,k,True) or C.nose
        for x in(W*.33,): P.box((x,f+.02,k+.005),(.06,.09,.22),'steel:.85',.018,mirror=True)
        P.box((W*.78,(on(F,W*.74,k,True) or f)+.01,k),(.14,.03,.045),'blink',.008,mirror=True)
        F=shellpart(P,C,False,pr,'steel:.72',k-.05,k+.05,cols=['steel:.95','steel:.9','steel:.62','steel:.4','steel:.25']);f=on(F,W*.3,k,False) or C.tail
        for x in(W*.33,): P.box((x,f-.02,k+.005),(.06,.09,.22),'steel:.85',.018,mirror=True)
        pipe(P,W*.55,f+.08,b+.02,.036,True,'steel:.8')
    return P

def foil(P,x0,x1,f,z,ch,th,col,ang=8,mirror=False,dih=0):
    """perfil de asa entre x0 e x1."""
    a=math.radians(ang);pr=[(-ch*.5,0),(-ch*.2,th*.35),(ch*.25,th*.55),(ch*.5,th*.1),(ch*.3,-th*.4),(-ch*.25,-th*.25)]
    R=[]
    for x in(x0,x1):
        R.append([V((x,f+u*math.cos(a)+w*math.sin(a),z-u*math.sin(a)+w*math.cos(a)+(dih if x==x1 else 0))) for u,w in pr])
    n0=len(P.F);P.grid(R,col,mirror,loop=True,flip=True);P.face(R[0],col,mirror);P.face(R[-1][::-1],col,mirror);P.closed(n0)

def spoiler(C,style):
    P=Part('Spoiler_'+style);f=C.sp[0];X=C.sp[1];sx=C.sp[2]   # f do apoio, meia largura, x dos suportes
    z=lambda x,ff=None:C.deck(min(x,C.W*C.shk-C.bev-.04),ff if ff is not None else f)
    zt=max(z(sx),z(sx,f+.05)) ;zr=C.rz
    if style=='Rabeta':
        rows=[]
        for x in(0,X*.5,X*.92,X):
            k=1 if x<X*.95 else .35;b=z(x,f+.10);e=z(x,f-.06)
            rows.append([V((x,f+.13,b-.012)),V((x,f-.0,b+.03*k)),V((x,f-.13,max(b,e)+.095*k)),V((x,f-.15,max(b,e)+.085*k)),V((x,f-.07,e-.012))])
        P.grid(rows,'paint',True);P.face(rows[-1],'paint',True)
    elif style=='AsaGT':
        h=max(.30,min(.36,zr+.02-zt));zz=zt+h;Xw=max(X,C.W*.92)
        foil(P,0,Xw,f-.09,zz,.29,.045,'black:.42',9,True)
        for x in(sx*.62,): 
            b=z(x,f-.0);P.grid([[V((x-.012,f+.07,b-.02)),V((x+.012,f+.07,b-.02)),V((x+.012,f-.07,b-.02)),V((x-.012,f-.07,b-.02))],[V((x-.012,f+.02,zz)),V((x+.012,f+.02,zz)),V((x+.012,f-.14,zz)),V((x-.012,f-.14,zz))]],'steel:.45',True,loop=True,flip=True)
            P.box((x,f,b+.004),(.08,.20,.018),'black:.3',.004,mirror=True)
        P.box((Xw+.006,f-.10,zz-.01),(.014,.36,.17),'paint:.75',.005,mirror=True)
    elif style=='Dupla':
        h=max(.26,min(.32,zr+.0-zt));zz=zt+h
        foil(P,0,X*.95,f-.10,zz,.26,.05,'paint:.92',10,True);foil(P,0,X*.95,f-.03,zz-.125,.17,.035,'paint:.80',10,True)
        b=min(z(X*.9),z(X*.9,f+.1));x=X*.95
        o=[(f+.17,b-.02),(f-.10,b-.02),(f-.25,zz+.02),(f-.25,zz+.085),(f+.03,zz+.045)]
        A=[V((x-.012,a,c)) for a,c in o];B=[V((x+.012,a,c)) for a,c in o];n0=len(P.F);P.grid([A,B],'paint:.85',True,loop=True);P.face(A[::-1],'paint:.85',True);P.face(B,'paint:.85',True);P.closed(n0)
    elif style=='Arco':     # asa baixa que nasce na lateral
        h=.13;pts=[(0,zt+h),(X*.72,zt+h),(X*.93,zt+h*.75),(X,z(X*.96)-.01)]
        rows=[]
        for x,zz in pts: rows.append([V((x,f+.05,zz-.012)),V((x,f+.0,zz+.012)),V((x,f-.15,zz+.045)),V((x,f-.17,zz+.032)),V((x,f-.05,zz-.02))])
        P.grid(rows,'paint',True,loop=True);P.face(rows[-1],'paint',True)
        x=sx*.55;P.box((x,f-.05,(z(x)+zt+h)/2),(.05,.09,h+.03),'black:.3',.008,mirror=True)
    return P

def extra(C,style):
    P=Part('Extra_'+style);a,b=C.rack;m=(a+b)/2;X=C.gw1[2]*.86   # teto: f da frente e de tras
    up=lambda x,f:C.up(x,f)
    if style=='BarraLuz':
        f=a-.10;z=up(.2,f)+.115;P.tube([(-X,f,up(X,f)-.02),(-X*.94,f,z-.02),(X*.94,f,z-.02),(X,f,up(X,f)-.02)],.016,'black:.35',6)
        P.box((0,f+.01,z+.02),(X*1.72,.09,.10),'black:.28',.014)
        n=5
        for i in range(n):
            x=lerp(-X*.70,X*.70,i/(n-1));P.box((x,f+.058,z+.02),(X*1.5/n-.02,.02,.072),'lamp',.008)
    elif style=='Bagageiro':
        z=max(up(0,m),up(0,a),up(0,b))+.07;L=a-b
        for s in(z,z+.085): P.tube([(X,a,s),(X,b,s)],.013,'steel:.4',5,mirror=True);P.tube([(-X,a,s),(X,a,s)],.013,'steel:.4',5);P.tube([(-X,b,s),(X,b,s)],.013,'steel:.4',5)
        for i in range(4): f=lerp(a,b,(i+.5)/4);P.tube([(-X,f,z),(X,f,z)],.010,'steel:.35',5)
        for f in(a-.02,m,b+.02): P.tube([(X*1.02,f,up(X,f)-.03),(X,f,z),(X,f,z+.085)],.014,'steel:.4',5,mirror=True)
        r=min(.25,L*.27,X*.52)
        for x,f,dz,t in((-X*.42,m+L*.16,0,0),(X*.42,m-L*.14,.0,7)):
            P.cyl((x,f,z+.09+dz),r,.15,'black:.3',14,'z',bev=.035,rot=(t,0,0),caps='black:.2');P.cyl((x,f,z+.10+dz),r*.55,.15,'steel:.5',12,'z',bev=.02,rot=(t,0,0),caps='steel:.35')
    elif style=='Mala':
        z=max(up(0,m),up(0,a-.1),up(0,b+.1));L=min(1.15,a-b)
        for f in(m+L*.28,m-L*.28): P.tube([(-X,f,up(X,f)-.01),(-X*.95,f,z+.05),(X*.95,f,z+.05),(X,f,up(X,f)-.01)],.014,'black:.35',5)
        P.box((0,m,z+.105),(X*1.35,L,.11),'black:.32',.03);P.box((0,m-.02,z+.20),(X*1.33,L*.97,.12),'paint:.85',.045,top=.9,topf=.86)
        P.box((X*.68,m,z+.16),(.02,.10,.05),'steel:.6',.006,mirror=True)
    elif style=='Scoop':    # tomada de ar no capo ou no teto
        f,x0,l=C.hood
        zb=lambda x,ff:up(x,ff)
        w=x0;A=[];hh=.115
        for x in(0,w*.8,w): 
            k=1 if x<w else 0
            A.append([V((x,f+l*.5,zb(x,f+l*.5)+(hh*.95*k))),V((x,f+l*.15,zb(x,f+l*.15)+hh*k)),V((x,f-l*.5,zb(x,f-l*.5)-.01))])
        P.grid(A,'paint:.9',True)
        q=f+l*.5;P.face([(-w,q,zb(w,q)-.02),(w,q,zb(w,q)-.02),(w*.8,q,zb(.0,q)+hh*.95),(-w*.8,q,zb(0,q)+hh*.95)][::-1],'paint:.6')
        P.face([(-w*.80,q+.004,zb(w,q)+.022),(w*.80,q+.004,zb(w,q)+.022),(w*.68,q+.004,zb(.0,q)+hh*.78),(-w*.68,q+.004,zb(0,q)+hh*.78)][::-1],'black:.08')
        P.box((0,q+.006,zb(0,q)+hh*.42),(.02,.012,hh*.7),'paint:.7',.003)
    elif style=='Snorkel':  # respiro alto e galao: visual de trilha
        fA=C.ghspan[0];x=C.gw0[0]*.99;zb=C.side
        fo=C.ax[0]-C.R*.2;zz=pl(C.belt,fo)-.02;xs=C.W*C.shk+.015;xr=C.gw1[0]+.045
        P.box((xs-.02,fo,zz-.03),(.06,.20,.10),'black:.3',.012)
        P.tube([(xs-.01,fo-.05,zz),(xs+.01,fA-.02,zz+.05),(xr+.02,C.roof[0]-.02,C.rz-.02),(xr+.01,C.roof[0]-.06,C.rz+.14)],.034,'black:.33',7)
        P.box((xr+.01,C.roof[0]-.03,C.rz+.17),(.085,.13,.10),'black:.28',.02)
        f=C.ax[1]-.05;P.tube([(-X*.96,b+.10,up(X*.9,b+.1)-.01),(-X*.9,b+.10,C.rz+.09),(X*.9,b+.10,C.rz+.09),(X*.96,b+.10,up(X*.9,b+.1)-.01)],.018,'steel:.35',6)
        for x in(X*.28,X*.68): lampod(P,x,b+.14,C.rz+.15,.066)
    return P

def livery(C,style):
    """adesivos: faixas recortadas da propria lataria."""
    P=Part('Livery_'+style);S=C.src;W=C.W;o=.0035;a,b=C.nose,C.tail
    def topband(x0,x1,col,f0=9,f1=-9):
        P.stamp(S,'+z',[(x0,f1),(x1,f1),(x1,f0),(x0,f0)],o,col,True,thr=.30)
    if style=='Faixas':
        gl=C.wsq+C.rgq
        topband(.09,.27,C.lc[0])
    elif style=='Lateral':
        z=C.mid+.02;q=C.tail+.12;n=C.nose-.12
        for d,h,c in((0,.075,C.lc[0]),(.10,.028,C.lc[1])):
            P.stamp(C.shellF,'+x',[(q,z+d-h/2),(n,z+d-h/2),(n,z+d+h/2),(q,z+d+h/2)],o,c,True)
        P.stamp(C.shellF,'+x',[(C.ax[1]+.62,C.sill-.1),(C.ax[1]+.86,C.sill-.1),(C.ax[1]+1.16,z-.03),(C.ax[1]+.92,z-.03)],o,C.lc[0],True)
    elif style=='Raio':     # formas geometricas em diagonal
        m=C.wb/2;zt=1.2
        for f0,w,c in((.42,.34,C.lc[0]),(.02,.16,C.lc[1]),(-.20,.07,C.lc[2])):
            P.stamp(C.shellF,'+x',[(f0,C.sill-.05),(f0+w,C.sill-.05),(f0+w-.62,zt),(f0-.62,zt)],o,c,True)
        P.stamp(C.shellF,'+z',[(-.02,a-.95),(-.02,a+.2),(-W,a+.2),(-W,a-.42)],o,C.lc[0],False,thr=.35)
        P.stamp(C.shellF,'+z',[(.04,a-.90),(.04,a-.74),(-W,a-.21),(-W,a-.37)],o*1.6,C.lc[1],False,thr=.35)
    elif style=='Bicolor':
        z=C.mid-.01;P.stamp(C.shellF,'+x',[(b-1,0),(a+1,0),(a+1,z),(b-1,z)],o,C.lc[0],True,thr=.05)
        P.stamp(C.shellF,'+x',[(b-1,z+.02),(a+1,z+.02),(a+1,z+.045),(b-1,z+.045)],o,C.lc[1],True,thr=.05)
        for ax in('+f','-f'): P.stamp(C.shellF,ax,[(-2,0),(2,0),(2,z),(-2,z)],o,C.lc[0],thr=.6)
    return P

# ---------- rodas: raio .5, largura .4 (a Unity escala pelo carro). +x e o lado de fora
def wheel(style):
    P=Part('Wheel_'+style);n=20;r=.5;w=.20
    def ring(R,x,k=n): return [V((x,R*math.cos(2*math.pi*i/k),R*math.sin(2*math.pi*i/k))) for i in range(k)]
    ri={'Raiada':.36,'Copo':.375,'Estrela':.35,'Calota':.32,'Trilha':.29,'Leque':.36,'Serie':.33}[style]
    knob=style=='Trilha'
    prof=[(ri,-w),(r-.035,-w),(r,-w+.045),(r,w-.045),(r-.035,w),(ri+.02,w),(ri,w-.02)]
    P.grid([ring(R,x) for R,x in prof],lambda i,j:'black:%.2f'%(.24 if i!=2 else .15),loop=True)
    if knob:
        for i in range(n):
            a=2*math.pi*(i+.5)/n;m=1 if i%2 else -1;c=(m*w*.45,(r+.004)*math.cos(a),(r+.004)*math.sin(a));P.box(c,(w*1.0,.085,.045),'black:.32',.01,rot=(math.degrees(a)-90,0,0))
    rim={'Raiada':'steel:.75','Copo':'gold:.62','Estrela':'white:.93','Calota':'steel:.95','Trilha':'white:.88','Leque':'steel:.30','Serie':'steel:.6'}[style]
    dk='black:.10'
    P.grid([ring(ri,w-.02),ring(ri-.022,w-.012),ring(ri-.035,w-.045),ring(ri-.05,-w*.2)],lambda i,j:rim if i<2 else rim.split(':')[0]+':.3',loop=True)
    P.face(ring(ri-.05,-w*.2),dk)
    P.face(ring(ri,-w)[::-1],dk)
    def spoke(a,r0,r1,w0,w1,x0,x1,th,col):
        d=V((0,math.cos(a),math.sin(a)));t=V((0,-d.z,d.y));e=V((1,0,0));A=[]
        for R,ww,x in((r0,w0,x0),(r1,w1,x1)): A.append([d*R-t*ww+e*(x-th),d*R-t*ww+e*x,d*R-t*ww*.35+e*(x+.014),d*R+t*ww*.35+e*(x+.014),d*R+t*ww+e*x,d*R+t*ww+e*(x-th)])
        P.grid(A,col,flip=True)
    ro=ri-.03
    if style in('Raiada','Copo','Estrela','Leque','Trilha','Serie'):
        k,w0,w1,xh,xr={'Raiada':(10,.018,.016,.10,.165),'Copo':(8,.028,.020,.02,.15),'Estrela':(5,.062,.040,.10,.15),'Leque':(7,.030,.052,.08,.16),'Trilha':(6,.045,.05,.08,.13),'Serie':(8,.034,.030,.10,.14)}[style]
        for i in range(k): spoke(2*math.pi*i/k+math.pi/2,.07,ro,w0,w1,xh,xr,.06,rim)
        P.cyl((xh-.02,0,0),.095,.09,rim,12,'x',bev=.012);P.cyl((xh+.03,0,0),.045,.03,'black:.3' if style!='Trilha' else 'red:.7',10,'x',bev=.006)
        for i in range(5): a=2*math.pi*(i+.5)/5;P.cyl((xh+.022,.07*math.cos(a),.07*math.sin(a)),.011,.02,'steel:.9' if rim!='steel:.95' else 'black:.3',5,'x')
    else:
        R=[ring(ro,.15),ring(ro*.8,.185),ring(ro*.62,.165),ring(ro*.45,.19),ring(ro*.2,.215)];P.grid(R,lambda i,j:rim if i!=1 else 'steel:.5',loop=True);P.face(R[-1],rim)
        for i in range(8): a=2*math.pi*i/8;P.box((.172,ro*.71*math.cos(a),ro*.71*math.sin(a)),(.02,.05,.022),dk,.004,rot=(math.degrees(a)-90,0,0))
    return P
BUMPERS=['Rua','Drift','Rali','Cromado'];SPOILERS=['Rabeta','AsaGT','Dupla','Arco'];EXTRAS=['BarraLuz','Bagageiro','Mala','Scoop','Snorkel'];LIVERIES=['Faixas','Lateral','Raio','Bicolor']
WHEELS=['Serie','Raiada','Copo','Estrela','Calota','Trilha','Leque']
