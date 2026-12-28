# Carroceria: grade de estacoes (f) x linhas (perfil), com caixas de roda na propria malha.
from carlib import *

class Car:
    def __init__(s,**k):
        # valores comuns; cada carro troca o que precisa
        d=dict(R=.335,gap=.055,sill=.24,low=.42,mid=.62,midk=1.0,lowk=.985,sillk=.95,shk=.955,bev=.055,crown=.05,bulge=0,
            bow=(.16,.10),taper=(.90,.93),rake=[(0,0)],rakeT=[(0,0)],bed=None,flare=.03,flw=.055,flcol='paint',
            ghf=.05,ghr=.05,tumble=.0,roofcrown=.03,wsbow=.10,rgbow=.05,topcol='paint',taperlen=(.55,.5),roofin=.07)
        d.update(k)
        for a,b in d.items(): setattr(s,a,b)
        s.ax=(s.wb/2,-s.wb/2);s.shell();s.green()
        s.src=s.shellF+s.ghF
        s.bvh=s._bvh(s.src);s.body=Part('Corpo');s.body.F+=[(p,c) for p,c in s.src]
        s.arches()
    def _bvh(s,F):
        vs=[];fs=[]
        for p,_ in F: fs.append(list(range(len(vs),len(vs)+len(p))));vs+=p
        return BVHTree.FromPolygons(vs,fs)
    # --- medidas
    def plan(s,f):
        a,b=s.nose,s.tail;t=1
        k=(f-(a-s.taperlen[0]))/s.taperlen[0]
        if k>0: t=1-(1-s.taper[0])*k*k
        k=((b+s.taperlen[1])-f)/s.taperlen[1]
        if k>0: t=1-(1-s.taper[1])*k*k
        return t
    def bend(s,x,f,z):
        """curva da frente e da traseira vistas de cima + inclinacao da fachada."""
        L=.5
        k=max(0,(f-(s.nose-L))/L);
        if k>0: f=f-k*(s.bow[0]*(x/s.W)**2+pl(s.rake,z))
        k=max(0,((s.tail+L)-f)/L)
        if k>0: f=f+k*(s.bow[1]*(x/s.W)**2+pl(s.rakeT,z))
        return V((x,f,z))
    def arc(s,f):
        z=s.sill;Ra=s.R+s.gap
        for c in s.ax:
            d=abs(f-c)
            if d<Ra: z=max(z,s.R+math.sqrt(Ra*Ra-d*d))
        return z
    def top(s,x,f):
        """altura do capo/tampa em x."""
        zs=pl(s.belt,f);k=1-min(1,abs(x)/(s.W*s.shk-s.bev));return zs+s.crown*(1-(1-k)**2)
    def rows(s,f,bed=False):
        t=s.plan(f);W=s.W*t;zb=s.arc(f);zs=pl(s.belt,f);r=[]
        z1=max(s.low,zb+.02);z2=max(s.mid,z1+.05);z3=max(zs-s.bev*.8,z2+.03);z4=max(zs,z3+.02)
        r=[(W*s.sillk if zb<=s.sill+1e-6 else W*s.lowk,zb),(W*s.lowk,z1),(W*s.midk,z2),(W*s.shk,z3),(W*s.shk-s.bev,z4)]
        e=W*s.shk-s.bev
        if bed: r+=[(e-.05,z4),(e-.055,s.bedz),(0,s.bedz)]
        else: r+=[(e*.62,z4+s.crown*.62+s.bulge*.0),(e*.56,z4+s.crown*.72+s.bulge),(0,z4+s.crown+s.bulge)]
        return [V((x,f,z)) for x,z in r]
    def shell(s):
        Ra=s.R+s.gap;st={round(s.nose,4),round(s.tail,4),round(s.nose-.10,4),round(s.tail+.10,4),round(s.nose-.30,4),round(s.tail+.28,4)}
        for c in s.ax:
            q=Ra
            st|={round(c+q,4),round(c-q,4),round(c+q+.002,4),round(c-q-.002,4)}
            for a in range(20,180,20): st.add(round(c+Ra*math.cos(math.radians(a)),4))
        for f,_ in s.belt:
            if s.tail<f<s.nose and all(abs(f-o)>.03 for o in st): st.add(round(f,4))
        beds=[]
        if s.bed:
            for b,sg in((s.bed[0],1),(s.bed[1],-1)):
                st={x for x in st if abs(x-b)>.03};st|={b,b+.004*sg}
        S=[];prev=None
        for f in sorted(st):
            S.append(f)
        G=[]
        for f in S:
            bed=bool(s.bed) and s.bed[0]+.002<f<s.bed[1]-.002
            G.append([s.bend(*p) for p in s.rows(f,bed)])
        s.S=S;P=Part('casco')
        incab=lambda a,b:(s.ghspan[0]-.02>a and a>s.ghspan[1]+.12 and b<s.ghspan[0]-.12)
        for i in range(len(S)-1):
            bed=bool(s.bed) and S[i]>=s.bed[0]-.001 and S[i+1]<=s.bed[1]+.001
            for j in range(7):
                if j>=5 and incab(S[i],S[i+1]) and not bed: continue
                q=[G[i][j],G[i][j+1],G[i+1][j+1],G[i+1][j]]
                u=[]
                for p in q:
                    if all((p-o).length>1e-5 for o in u): u.append(p)
                if len(u)>2: P.face(u[::-1],('black:.30' if j>=5 else 'paint') if bed else 'paint',True)
        # tampas da frente e da traseira
        for g,fr in((G[-1],1),(G[0],-1)):
            f=S[-1] if fr>0 else S[0];xm=.55*s.W*s.plan(f)
            R=[]
            for r in range(5): 
                z=g[r].z;R.append([s.bend(0,f,z) if r<4 else g[7],s.bend(xm,f,z) if r<4 else g[6],g[r]])
            for r in range(4):
                for c in range(2):
                    q=[R[r][c],R[r][c+1],R[r+1][c+1],R[r+1][c]]
                    if r==3 and c==1: q=[R[r][c],R[r][c+1],g[4],g[5],g[6]]
                    P.face(q[::-1] if fr>0 else q,'paint',True)
        # fundo e tunel das rodas
        for i in range(len(S)-1):
            a,b=G[i][0],G[i+1][0];P.face([V((-a.x,a.y,a.z)),a,b,V((-b.x,b.y,b.z))][::-1],'black:.25')
        s.shellF=P.F
    def green(s):
        """cabine: aneis do cinto ao teto."""
        fA,fD=s.ghspan;fB,fC=s.roof;R=[]
        zA=s.top(0,fA);zD=s.top(0,fD) if not s.bed else pl(s.belt,fD)
        def ring(t,w,zt=None,ins=0,crown=0):
            u=max(t,0);fa=lerp(fA,fB,u)-ins-(.04 if t<0 else 0);fd=lerp(fD,fC,u)+ins+(.05 if t<0 else 0);za=lerp(zA,s.rz,t) if zt is None else zt;zd=lerp(zD,s.rz,t) if zt is None else zt
            m=(fa+fd)/2;ba=s.wsbow*lerp(1,.75,t);bd=s.rgbow
            pts=[(0,fd,zd),(.55*w[1],fd+bd*.25,zd),(w[1],fd+bd,zd),(w[2],lerp(fd,fa,.45),(za+zd)/2),(w[0],fa-ba,za),(.55*w[0],fa-ba*.28,za),(0,fa,za)]
            return [V((x,f,z+crown*(1-(x/max(w))**2))) for x,f,z in pts]
        b0,b1=s.gw0,s.gw1   # (frente,tras,meio) no cinto e no teto
        T=(-.22,.0,.5,.90) if not s.bed else (-.22,0,.5,.9)
        for t in T: R.append(ring(t,[lerp(a,b,max(t,0))-(.02 if t<0 else 0) for a,b in zip(b0,b1)]))
        R.append(ring(.985,[a-.018 for a in b1]))
        c=s.roofcrown
        R.append(ring(1,[a-s.roofin for a in b1],s.rz,.05,c*.4));
        w=[a*.5 for a in b1];q=ring(1,w,s.rz,.12,0)
        q=[V((p.x,p.y,s.rz+c)) for p in q];R.append(q)
        P=Part('cabine')
        P.grid(R,lambda i,j:s.topcol,True)
        for a,b in zip(q,q[1:]):
            P.face([a,b,V((-b.x,b.y,b.z)),V((-a.x,a.y,a.z))],s.topcol)
        s.ghF=[(p,c) for p,c in P.F if len({(round(v.x,5),round(v.y,5),round(v.z,5)) for v in p})>2]
    def arches(s):
        Ra=s.R+s.gap
        for c in s.ax:
            # forro escuro da caixa de roda: sem ele da para ver atraves do carro por cima do pneu
            r=Ra-.016;xi=.42;pt=[(c+r*math.cos(math.radians(a)),max(.16,s.R+r*math.sin(math.radians(a)))) for a in range(-20,201,20)]
            s.body.face([V((xi,f,z)) for f,z in pt],'black:.10',True)
            for a,b in zip(pt,pt[1:]):
                xo=s.side(c,min(s.R+Ra+s.flw,pl(s.belt,c)-.05))-.05
                s.body.face([V((xo,*a)),V((xo,*b)),V((xi,*b)),V((xi,*a))],'black:.10',True)
            if s.flare<=0: continue
            q=math.degrees(math.asin(min(1,(s.sill-s.R)/(Ra+s.flw*.5))));rows=[]
            n=12
            for i in range(n+1):
                a=math.radians(lerp(q,180-q,i/n));ca,sa=math.cos(a),math.sin(a)
                def at(r): return c+r*ca,s.R+r*sa
                fo,zo=at(Ra+s.flw);zo=min(zo,pl(s.belt,fo)-.03);xs=s.side(fo,max(zo,s.sill+.005))
                fm,zm=at(Ra+s.flw*.55);zm=min(zm,pl(s.belt,fm)-.045);fi,zi=at(Ra-.012)
                xt=s.side(c,min(s.R+Ra+s.flw,pl(s.belt,c)-.05))
                xm=max(xs,xt-.01)+s.flare
                rows.append([V((xs-.004,fo,zo)),V((xm-.012,fm,zm)),V((xm,*at(Ra+.012))),V((xm-.006,fi,zi)),V((xs-.13,fi,zi))])
            s.body.grid(rows,s.flcol,True,flip=True)
            for r,fl in((rows[0],0),(rows[-1],1)):
                s.body.face(r[::-1] if fl else r,s.flcol,True)
    # --- medir a superficie
    def ray(s,o,d):
        h=s.bvh.ray_cast(V(o),V(d));return h[0]
    def side(s,f,z,dv=None):
        h=s.ray((3,f,z),(-1,0,0));return h.x if h else (dv if dv is not None else s.W*s.plan(f)*.97)
    def front(s,x,z): h=s.ray((x,6,z),(0,-1,0));return h.y if h else s.nose-.2
    def rear(s,x,z): h=s.ray((x,-6,z),(0,1,0));return h.y if h else s.tail+.2
    def up(s,x,f): h=s.ray((x,f,5),(0,0,-1));return h.z if h else 1
    def deck(s,x,f):
        return max(s.up(x,f),pl(s.belt,f)) if s.bed and s.bed[0]<=f<=s.bed[1] else s.up(x,f)
    # --- detalhes comuns
    def windows(s,sides,frame=.028,ws=(.10,.93,.085),rg=(.13,.90,.09),glass='glass:.20',fr='black:.16'):
        B=s.body;fA,fD=s.ghspan;fB,fC=s.roof;gh=s.ghF
        def ins(poly,d):
            c=(sum(p[0] for p in poly)/len(poly),sum(p[1] for p in poly)/len(poly));n=len(poly);out=[]
            area=sum(poly[i][0]*poly[(i+1)%n][1]-poly[(i+1)%n][0]*poly[i][1] for i in range(n));P=poly if area>0 else poly[::-1]
            for i in range(n):
                a,b,e=V((*P[i-1],0)),V((*P[i],0)),V((*P[(i+1)%n],0));u=(b-a).normalized();v=(e-b).normalized()
                nu=V((-u.y,u.x,0));nv=V((-v.y,v.x,0));m=(nu+nv);m=m/max(.35,m.dot(nu));out.append((b.x+m.x*d,b.y+m.y*d))
            return out
        def pane(axis,poly,mirror,hl):
            B.stamp(gh,axis,poly,.006,fr,mirror);g=ins(poly,frame);B.stamp(gh,axis,g,.011,glass,mirror)
            xs=[p[0] for p in g];zs=[p[1] for p in g];x0,x1,z0,z1=min(xs),max(xs),min(zs),max(zs);w=x1-x0;h=z1-z0
            for a,b in hl:   # reflexo desenhado, recortado pelo proprio vidro
                q=[(x0+w*a-h*.0,z0),(x0+w*b,z0),(x0+w*b+h*.55,z1),(x0+w*a+h*.55,z1)]
                t=clip([V((p[0],p[1],0)) for p in q],g,(0,1))
                if t: B.stamp(gh,axis,[(p.x,p.y) for p in t],.0135,'glass:.34',mirror)
        for w in sides: pane('+x',w,True,[(.30,.42)])
        def trap(t0,t1,m,i,zb):
            q=[]
            for t,sg in((t0,-1),(t0,1),(t1,1),(t1,-1)): q.append((sg*(lerp(s.gw0[i],s.gw1[i],t)-m),lerp(zb,s.rz,t)))
            return q
        s.wsq=trap(ws[0],ws[1],ws[2],0,s.top(0,fA));s.rgq=trap(rg[0],rg[1],rg[2],1,s.top(0,fD) if not s.bed else pl(s.belt,fD))
        pane('+f',s.wsq,False,[(.24,.36),(.40,.44)]);pane('-f',s.rgq,False,[(.55,.67)])
    def wipers(s,col='black:.2'):
        fA=s.ghspan[0]
        for x0,x1 in((-.52,-.08),(.02,.46)):
            q=[]
            for x,dz in((x0,.055),(x1,.075)):
                z=s.wsq[0][1]+dz;q.append(V((x,s.front(x,z)+.02,z)))
            s.body.tube(q,.008,col,4);z=s.wsq[0][1]-.0
            m=q[0].lerp(q[1],.45);s.body.tube([V((x1-.02,s.front(x1-.02,z)+.012,z)),m+V((0,.008,0))],.007,col,4)
    def door(s,f0,f1,z0=None,handle=.80,hc='black:.2',rear=None,top=None):
        """vincos das portas (f0 frente, f1 tras) e macaneta."""
        z0=z0 or s.sill+.07;Fs=[(f0,f1)]+([rear] if rear else [])
        for a,b in Fs:
            zt=min(pl(s.belt,a),pl(s.belt,b))-.005
            za,zb=pl(s.belt,a)-.004,pl(s.belt,b)-.004
            cut=.06
            s.body.line(s.shellF,'+x',[(a,za),(a+.0,z0+cut),(a-cut,z0),(b+cut,z0),(b,z0+cut),(b,zb)],.012,mirror=True)
            h=lerp(z0,zb,handle);x=s.side(b+.14,h);s.body.box((x+.012,b+.14,h),(.03,.16,.036),hc,.008,mirror=True)
    def mirror(s,f,z,col='black:.3',sz=(.17,.09,.11)):
        x=s.side(f,z);c=(x+.10+sz[0]/2,f+.03,z+.05);s.body.box(c,sz,col,.02,rot=(0,0,8),mirror=True,top=.92)
        s.body.tube([(x-.02,f,z),(x+.09,f+.01,z+.02)],.018,col,5,mirror=True)
        s.body.box((c[0]-sz[1]*.07,c[1]-sz[1]*.5,c[2]),(sz[0]*.74,.012,sz[2]*.72),'steel:.55',.004,rot=(0,0,8),mirror=True)
    def plate(s,z,back,w=.34,h=.10,part=None,y=None):
        p=part or s.body
        if back: f=(y if y is not None else s.rear(.1,z))-.012;p.box((0,f,z),(w,.024,h),'cream:.92',.006)
        else: f=(y if y is not None else s.front(.1,z))+.012;p.box((0,f,z),(w,.024,h),'cream:.92',.006)
    def round_lamp(s,x,z,r,col='lamp',ring='steel:.5',back=False,out=.02,mirror=True,part=None,n=12):
        p=part or s.body;sg=-1 if back else 1;f=(s.rear(x,z) if back else s.front(x,z));
        p.cyl((x,f+sg*(out/2-.03),z),r,out+.06,ring,n,'f',mirror=mirror,bev=.006)
        p.cyl((x,f+sg*(out/2-.026),z),r*.80,out+.062,col,n,'f',mirror=mirror,bev=.008)
    def lamp(s,quad,col,back=False,out=.018,rim='black:.16',rimw=.018,mirror=True,part=None):
        """farol/lanterna poligonal moldado na fachada: moldura + lente."""
        p=part or s.body;ax='-f' if back else '+f';c=(sum(q[0] for q in quad)/len(quad),sum(q[1] for q in quad)/len(quad))
        if rim: 
            g=[(q[0]+math.copysign(rimw,q[0]-c[0]),q[1]+math.copysign(rimw,q[1]-c[1])) for q in quad];p.stamp(s.shellF,ax,g,out*.6,rim,mirror,thr=.05)
        p.stamp(s.shellF,ax,quad,out,col,mirror,thr=.05)
    # --- contorno em planta para para-choques
    def hull(s,front,z0,z1,n=5):
        """pontos (x,f,normal) da caixa de roda ate o centro, na faixa z0..z1."""
        Ra=s.R+s.gap;Z=[lerp(z0,z1,i/(n-1)) for i in range(n)];sg=1 if front else -1
        fe=s.ax[0]+Ra+.035 if front else s.ax[1]-Ra-.035;end=s.nose if front else s.tail
        P=[]
        for t in(0,.5,.85):
            f=lerp(fe,end-sg*(s.bow[0 if front else 1]+.05),t);P.append((max(s.side(f,z,0) for z in Z),f))
        W=P[-1][0]
        for k in(.93,.80,.5,0):
            x=W*k;P.append((x,(max if front else min)((s.front(x,z) if front else s.rear(x,z)) for z in Z)))
        N=[]
        for i in range(len(P)):
            a=P[max(0,i-1)];b=P[min(len(P)-1,i+1)];d=V((b[0]-a[0],b[1]-a[1],0)).normalized();m=V((-d.y,d.x,0))
            if i==len(P)-1: m=V((0,sg,0))
            if i<2: m=V((1,0,0)) if i==0 else V((1,.0,0))
            if m.y*sg<-1e-6 or (abs(m.y)<1e-6 and m.x<0): m=-m
            N.append(m)
        return [(V((x,f,0)),m) for (x,f),m in zip(P,N)]
