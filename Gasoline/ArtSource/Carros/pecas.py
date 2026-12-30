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
    elif style=='Sorriso':  # boca de tubarao: os farois do carro viram os olhos
        pr=[(-.03,zb+h*.62),(.05,zb+h*.5),(.075,zb),(.075,b+.05),(.05,lo+.02),(.03,lo),(-.05,lo)]
        F=shellpart(P,C,True,pr,'paint',lo+.05,zb+h*.5);x=W*.74;n=10
        up=lambda u:zb+h*.10+.055*u*u;dn=lambda u:b+.005+(zb-b+.05)*.75*u*u
        X=[lerp(-1,1,i/n) for i in range(n+1)]
        for u,v in zip(X,X[1:]):
            P.stamp(F,'+f',[(u*x*1.05,dn(u)-.016),(v*x*1.05,dn(v)-.016),(v*x*1.05,up(v)+.016),(u*x*1.05,up(u)+.016)],.005,'black:.10')
            P.stamp(F,'+f',[(u*x,dn(u)),(v*x,dn(v)),(v*x,up(v)),(u*x,up(u))],.0065,'red:.42')
            m=(u+v)/2;g=up(m)-dn(m)
            P.stamp(F,'+f',[(u*x,up(u)),(m*x,up(m)-g*.56),(v*x,up(v))],.018,'white:.97')
        for u,v in zip(X,X[1:]):
            if abs(u)>.75 or abs(v)>.75: continue
            m=v;w=1/n;g=up(m)-dn(m)
            if abs(m)<.7: P.stamp(F,'+f',[((m-w)*x,dn(m-w)),((m+w)*x,dn(m+w)),(m*x,dn(m)+g*.42)],.013,'white:.90')
        F=shellpart(P,C,False,[(-.03,zb+h*.62),(.045,zb+h*.5),(.06,zb),(.05,b+.05),(.02,lo),(-.06,lo)],'paint',lo+.05,zb+h*.5)
        P.stamp(F,'-f',[(-W*.5,lo),(W*.5,lo),(W*.42,b+.11),(-W*.42,b+.11)],.01,'black:.16')
        f=on(F,W*.3,b+.05,False) or C.tail;pipe(P,W*.26,f+.02,b+.045,.05,True)
    elif style=='Trem':     # limpa-trilhos de locomotiva
        zt=zb+h*.42;F=shellpart(P,C,True,[(-.03,zt+.02),(.05,zt),(.06,zb-h*.4),(-.05,zb-h*.5)],'black:.3',zb-h*.3,zb+h*.3)
        f=on(F,0,zb,True) or C.nose+.06;ww=W*.80;z0=max(.10,lo-.04)
        yt=lambda x:(on(F,x,zb,True) or f-.1)+.035;yb=lambda x:f+.27-.30*(abs(x)/ww)**1.15
        n=11;X=[lerp(-ww,ww,i/(n-1)) for i in range(n)]
        P.tube([(x,yt(x),zt-.02) for x in X],.028,'red:.72',7);P.tube([(x,yb(x),z0+.02) for x in X],.026,'red:.72',7)
        for x in X: P.tube([(x,yt(x)-.005,zt-.02),(x,lerp(yt(x),yb(x),.42),lerp(zt,z0,.62)),(x,yb(x),z0+.02)],.019,'steel:.62',6)
        F=shellpart(P,C,False,[(-.03,zb+h*.5),(.05,zb+h*.42),(.06,zb-h*.35),(.02,zb-h*.5),(-.05,zb-h*.5)],'black:.28',zb-h*.3,zb+h*.3)
        for i in range(-4,5): P.stamp(F,'-f',[(i*.17-.075,zb-h*.30),(i*.17+.01,zb-h*.30),(i*.17+.075,zb+h*.34),(i*.17-.01,zb+h*.34)],.007,'amber:.85')
        g=on(F,W*.5,zb,False) or C.tail;pipe(P,W*.5,g+.06,b+.03,.045,True)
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
    elif style=='Peixe':    # barbatanas duplas de banheira dos anos 50
        x=min(X,C.W*C.shk-C.bev-.05)*.96;f0=f+.42;bz=lambda ff:z(x,ff)
        o=[(f0,bz(f0)-.015),(f+.16,bz(f+.16)+.075),(f-.12,zt+.21),(f-.30,zt+.335),(f-.235,zt+.13),(f-.20,zt+.03),(f-.06,min(bz(f-.02),bz(f-.06))-.03)]
        ins=[.012,.022,.018,.008,.03,.034,.034];n0=len(P.F)
        lean=lambda c:max(0,c-zt)*.22
        A=[V((x-w+lean(c),q,c)) for (q,c),w in zip(o,ins)];B=[V((x+w+lean(c),q,c)) for (q,c),w in zip(o,ins)]
        P.grid([A,B],'paint',True,loop=True)
        for i,j in((5,6),(6,0),(0,1),(1,2),(2,3)): P.face([A[4],A[j],A[i]],'paint',True);P.face([B[4],B[i],B[j]],'paint',True)
        P.closed(n0)
        P.cyl((x+lean(zt+.13),f-.222,zt+.115),.036,.09,'steel:.8',10,'f',mirror=True,bev=.008);P.cyl((x+lean(zt+.13),f-.262,zt+.115),.027,.07,'tail',10,'f',mirror=True,bev=.012)
        for dz in(.0,.035): P.tube([(x+.034+lean(zt+.05+dz),f+.02,zt+.05+dz),(x+.036+lean(zt+.09+dz),f-.17,zt+.09+dz)],.007,'steel:.85',5,mirror=True)
        r=[]
        for q in(0,x*.5,x*.97): e=max(z(q,f-.02),z(q,f-.10));r.append([V((q,f+.06,z(q,f+.06)-.012)),V((q,f-.10,e+.045)),V((q,f-.13,e+.035)),V((q,f-.06,e-.02))])
        P.grid(r,'paint:.85',True)
    elif style=='Tabua':    # tabua de passar roupa, com o ferro esquecido em cima
        h=max(.29,min(.34,zr+.03-zt));zz=zt+h;L=max(X,C.W*.88);c=f-.09
        o=[(-L,-.13),(-L+.03,-.16),(L*.35,-.16),(L*.72,-.125),(L*.93,-.06),(L,0),(L*.93,.06),(L*.72,.125),(L*.35,.16),(-L+.03,.16),(-L,.13)]
        R=[[V((x*k,c+y*k2,zz+d)) for x,y in o] for d,k,k2 in((-.022,.975,.90),(-.010,1,1),(.012,1,1),(.024,.985,.94))]
        P.grid(R,lambda i,j:'steel:.55' if i==0 else 'cream:.95',loop=True);P.face(R[0][::-1],'steel:.45');P.face(R[-1],'cream:.95')
        T=[(R[-1],None)]
        for i in range(9): x=lerp(-L*.92,L*.86,i/8);P.stamp(T,'+z',[(x-.022,c-.3),(x+.022,c-.3),(x+.022,c+.3),(x-.022,c+.3)],.003,'blue:.72')
        for y in(-.075,.075): P.stamp(T,'+z',[(-L,c+y-.012),(L,c+y-.012),(L,c+y+.012),(-L,c+y+.012)],.0045,'red:.75')
        for sg,y in((1,.035),(-1,-.035)):   # pernas em X
            q=sx*.95;P.tube([(-sg*q,f+y,z(q)-.01),(sg*q*.80,c+y,zz-.02)],.015,'steel:.7',6);P.box((-sg*q,f+y,z(q)+.008),(.09,.10,.022),'black:.25',.005)
        x=-L*.42;S=[(-.115,-.07),(.02,-.075),(.10,-.035),(.135,0),(.10,.035),(.02,.075),(-.115,.07)]   # ferro
        I=[[V((x+a*k,c+e*k,zz+d)) for a,e in S] for d,k in((.024,1),(.038,1),(.040,.93),(.085,.72),(.095,.60))]
        P.grid(I,lambda i,j:'steel:.85' if i<2 else 'red:.78',loop=True);P.face(I[-1],'red:.78')
        P.tube([(x-.06,c,zz+.085),(x-.055,c,zz+.145),(x+.035,c,zz+.145),(x+.05,c,zz+.085)],.014,'black:.28',6)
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
    elif style=='Prancha':  # prancha de surfe de barriga para cima, com as quilhas a mostra
        L=max(1.45,min(1.95,(a-b)+.75));z=max(up(0,m),up(0,a-.1),up(0,b+.1))+.085;w0=min(.27,X*.5)
        for f in(m+min(L*.24,(a-b)*.42),m-min(L*.24,(a-b)*.42)):
            P.tube([(-X,f,up(X,f)-.01),(-X*.95,f,z-.035),(X*.95,f,z-.035),(X,f,up(X,f)-.01)],.016,'black:.35',6);P.box((0,f,z+.002),(w0*2.12,.05,.085),'black:.25',.012)
        pf=[(0,.10),(.03,.34),(.10,.62),(.22,.86),(.38,.99),(.52,1),(.68,.93),(.82,.74),(.92,.48),(.98,.20),(1,.03)];R=[]
        def sec(t,k,dz,o=0): 
            rk=.13*max(0,(t-.62)/.38)**2+.03*max(0,(.15-t)/.15)**2;y=m-L/2+L*t;w=w0*k
            return [V((x*w,y,z+rk+q)) for x,q in((0,.034),(.55,.030),(.88,.014),(1,-.004),(.85,-.022),(0,-.028))]
        n1=len(P.F);rs=[sec(t,k,0) for t,k in pf];P.grid(rs,'cream:.97',True)
        for q,fl in((rs[0],1),(rs[-1],0)): c=q+[V((-p.x,p.y,p.z)) for p in q[-2:0:-1]];P.face(c[::-1] if fl else c,'cream:.97')
        T=[q for q in P.F[n1:] if nrm(q[0]).z>.3]
        P.stamp(T,'+z',[(-.022,-9),(.022,-9),(.022,9),(-.022,9)],.003,'red:.75')
        for d,c,e in((.17,'orange:.85',.10),(.05,'amber:.85',.08),(-.05,'blue:.65',.08)): y=m+L*.14+d;P.stamp(T,'+z',[(-1,y),(1,y),(1,y+e),(-1,y+e)],.004,c)
        for x,y,k in((0,.07,1),(w0*.52,.17,.8)):
            f=m-L/2+L*y;q=[(f+.10*k,z+.02),(f-.035*k,z+.02),(f-.075*k,z+.17*k),(f-.03*k,z+.165*k)];n0=len(P.F)
            A=[V((x-.008,g,c)) for g,c in q];B=[V((x+.008,g,c)) for g,c in q];mi=x>0;P.grid([A,B],'black:.3',mi,loop=True);P.face(A[::-1],'black:.3',mi);P.face(B,'black:.3',mi);P.closed(n0)
    elif style=='Pato':     # pato de borracha gigante amarrado no teto
        z=max(up(0,m),up(.15,m),up(0,m-.2),up(0,m+.2));k=min(1,X/.50);Y='amber:.88'
        def ball(c,r,col,n=14,mm=8,fn=None,mirror=False):
            R=[]
            for i in range(mm+1):
                t=math.pi*i/mm;zz=-math.cos(t);q=max(.02,math.sin(t));ring=[]
                for j in range(n):
                    g=2*math.pi*j/n;p=V((q*math.cos(g),q*math.sin(g),zz))
                    if fn: p=fn(p)
                    ring.append(V((c[0]+p.x*r[0]*k,c[1]+p.y*r[1]*k,c[2]+p.z*r[2]*k)))
                R.append(ring)
            P.grid(R,col,mirror,loop=True);P.face(R[0][::-1],col,mirror);P.face(R[-1],col,mirror)
        def corpo(p):   # rabo empinado e barriga chata
            q=V(p)
            if q.y<-.25: d=(-.25-q.y)/.75;q.z+=d*d*.95;q.x*=1-.55*d
            q.z=max(q.z,-.72);return q
        bz=z+.17*k;ball((0,m-.04*k,bz),(.25,.37,.235),Y,18,10,corpo)
        hz=bz+.31*k;hf=m+.17*k;ball((0,hf,hz),(.185,.185,.18),Y,16,9)
        def asa(p): q=V(p);d=max(0,-q.y);q.z+=d*d*.5;q.z*=1-.35*d;return q
        ball((.235*k,m-.08*k,bz+.045*k),(.05,.19,.10),'amber:.72',12,7,asa,True)
        def bico(p): q=V(p);q.z=q.z*(1-.25*max(0,q.y))+.22*max(0,q.y)**2;return q
        ball((0,hf+.19*k,hz-.035*k),(.10,.115,.035),'orange:.82',14,6,bico);ball((0,hf+.17*k,hz-.075*k),(.075,.085,.024),'orange:.62',12,6)
        ball((.088*k,hf+.135*k,hz+.055*k),(.042,.034,.052),'white:.97',10,6,None,True);ball((.095*k,hf+.162*k,hz+.058*k),(.023,.017,.031),'black:.10',10,6,None,True)
        for y in(.09,-.17):   # cintas
            f=m+y*k;w=.262*k*math.sqrt(max(.05,1-((y+.04)/.37)**2));t=bz+.245*k*math.sqrt(max(.05,1-((y+.04)/.37)**2))
            if y>0: t=bz+.12*k;P.tube([(X*.96,f,up(X*.96,f)-.005),(w*1.0,f-.02,t)],.012,'red:.7',5,mirror=True);continue
            P.tube([(-X*.96,f,up(X*.96,f)-.005),(-w*1.0,f,bz+.09*k),(-w*.62,f,t-.03*k),(0,f,t+.012*k),(w*.62,f,t-.03*k),(w*1.0,f,bz+.09*k),(X*.96,f,up(X*.96,f)-.005)],.014,'red:.7',6)
    return P

def livery(C,style):
    """adesivos: faixas recortadas da propria lataria."""
    P=Part('Livery_'+style);S=C.src;W=C.W;o=.0035;a,b=C.nose,C.tail
    lo=C.bedz+.10 if C.bed and style in('Xadrez','Joaninha') else None
    def topband(x0,x1,col,f0=9,f1=-9): P.stamp(S,'+z',[(x0,f1),(x1,f1),(x1,f0),(x0,f0)],o,col,True,thr=.30,min_=lo)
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
    elif style=='Chamas':   # fogo saindo das rodas da frente e do capo
        def tongue(ax,to,p,l,w,amp,col,oo,mir):
            """lingua de fogo: comeca larga em p e afina curvando."""
            n=5;Q=[]
            for i in range(n+1): t=i/n;c=p[1]+amp*math.sin(t*math.pi*1.15);r=w*(1-t)**.8;g=p[0]-l*t;Q.append(((g,c-r),(g,c+r)))
            for A,B in zip(Q,Q[1:]):
                q=[A[0],A[1],B[1],B[0]];q=[to(*v) for v in q]
                if (V((*q[2],0))-V((*q[3],0))).length<1e-4: q=q[:3]
                P.stamp(C.shellF,ax,q,oo,col,mir,thr=.10 if ax=='+x' else .35)
        zl=C.sill+.10;zh=pl(C.belt,C.ax[0]-.4)-.10;s0=C.ax[0]-.05;H=zh-zl
        side_=lambda g,c:(g,c);top_=lambda g,c:(c,g)
        for oo,col,k in((o,'red:.80',1),(o*1.7,'orange:.88',.70),(o*2.4,'amber:.92',.40)):
            for i,(u,l,amp) in enumerate(((.05,.95,.03),(.30,1.45,.06),(.55,1.10,.05),(.80,1.75,.05),(1.02,1.20,.03))):
                tongue('+x',side_,(s0+.02,zl+H*u),l*(.45+.55*k),H*.17*k+.012,amp,col,oo,True)
            for q in([(s0-.02,zl-.03),(a+.6,zl-.03),(a+.6,zh+.06),(s0-.02,zh+.06)],):
                if k==1: P.stamp(C.shellF,'+x',q,oo,col,True)
                elif k>.5: P.stamp(C.shellF,'+x',[(s0+.18,zl),(a+.6,zl),(a+.6,zh),(s0+.18,zh)],oo,col,True)
            hf=C.ghspan[0];l0=max(.12,min(.78,a-hf-.20));q=a-l0*.42
            for x,l,amp in((.10,.80,.02),(.30,1.0,.03),(.50,.72,.03),(.68,.95,.02)): tongue('+z',top_,(q+.01,x*W/.9),l0*l*.62*(.5+.5*k),.095*k+.008,amp,col,oo,True)
            if k==1: P.stamp(C.shellF,'+z',[(0,q),(W,q),(W,a+.3),(0,a+.3)],oo,col,True,thr=.35)
            elif k>.5: P.stamp(C.shellF,'+z',[(0,q+.09),(W,q+.09),(W,a+.3),(0,a+.3)],oo,col,True,thr=.35)
            if k>.5 and k<1: P.stamp(C.shellF,'+f',[(-W,C.bz+C.bh*.3),(W,C.bz+C.bh*.3),(W,pl(C.belt,a)+.2),(-W,pl(C.belt,a)+.2)],oo,col,thr=.3)
    elif style=='Xadrez':   # faixa quadriculada de taxi
        e=.078;z=C.mid+.005;q=b+.11+e*int((a-C.bow[0]-.20-b-.11)/e);P.stamp(C.shellF,'+x',[(b+.10,z-e-.014),(q+.012,z-e-.014),(q+.012,z+e+.014),(b+.10,z+e+.014)],o*.8,'black:.22',True)
        P.stamp(C.shellF,'+x',[(b+.11,z-e),(q,z-e),(q,z+e),(b+.11,z+e)],o*1.4,'white:.96',True);n=round((q-b-.11)/e)
        for i in range(n): f=b+.11+i*e;r=i%2;P.stamp(C.shellF,'+x',[(f,z-e*r),(f+e,z-e*r),(f+e,z-e*r+e),(f,z-e*r+e)],o*2,'black:.22',True)
        g=.115;topband(0,g*2+.016,'black:.22');P.stamp(S,'+z',[(0,-9),(g*2,-9),(g*2,9),(0,9)],o*1.4,'white:.96',True,thr=.30,min_=lo)
        n=int((a-b)/g)+1
        for i in range(n):
            f=b+i*g;r=i%2;P.stamp(S,'+z',[(g*r,f),(g*r+g,f),(g*r+g,f+g),(g*r,f+g)],o*2,'black:.22',False,thr=.30,min_=lo)
            P.stamp(S,'+z',[(-g*(2-r),f),(-g*(1-r),f),(-g*(1-r),f+g),(-g*(2-r),f+g)],o*2,'black:.22',False,thr=.30,min_=lo)
    elif style=='Joaninha': # bolinhas grandes e risco no meio
        def dot(ax,c,r,src): P.stamp(src,ax,[(c[0]+r*math.cos(2*math.pi*i/14),c[1]+r*math.sin(2*math.pi*i/14)) for i in range(14)],o,'black:.24',True,thr=.35 if ax=='+z' else .2)
        z0,z1=C.sill+.18,pl(C.belt,0)-.13;L=C.ax[0]-C.ax[1];g=C.ax[1]
        for u,v,r in((.27,.18,.115),(.50,.86,.125),(.73,.22,.12),(-.17,1.0,.10),(1.18,.92,.095)): dot('+x',(g+L*u,lerp(z0,z1,v)),r,C.shellF)
        l0=a-C.ghspan[0]
        if l0>.6: dot('+z',(W*.36,a-l0*.32),.105,C.shellF);dot('+z',(W*.58,a-l0*.70),.11,C.shellF)
        m=(C.roof[0]+C.roof[1])/2;h=C.roof[0]-C.roof[1]
        dot('+z',(C.gw1[2]*.55,m+h*.24),.115,S);dot('+z',(C.gw1[2]*.42,m-h*.26),.105,S);topband(0,.018,'black:.24')
        rt=C.ghspan[1]-C.tail
        if rt>.28 and not C.bed: dot('+z',(W*.45,C.tail+rt*.5),min(.10,rt*.3),C.shellF)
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
BUMPERS=['Rua','Drift','Rali','Cromado','Sorriso','Trem'];SPOILERS=['Rabeta','AsaGT','Dupla','Arco','Peixe','Tabua'];EXTRAS=['BarraLuz','Bagageiro','Mala','Scoop','Snorkel','Prancha','Pato'];LIVERIES=['Faixas','Lateral','Raio','Bicolor','Chamas','Xadrez','Joaninha']
WHEELS=['Serie','Raiada','Copo','Estrela','Calota','Trilha','Leque']
