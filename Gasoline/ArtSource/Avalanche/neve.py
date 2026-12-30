# Segundo kit da Avalanche: snowboarders (com poses em shape keys), torcida, valas, gelo e a bola de neve.
# Uso: blender --background --python neve.py -- <saida.fbx> <saida.blend> <pasta das previas ou ->
# Aqui uv.x = brilho (material Gasoline/ToyFine), diferente do kit.py, em que uv.x = vento.
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
from kitlib import *
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
SNOW,SNOWB,ICE,ICED,WOOD,WOODD,TRUNK,PINE,PINEL,ROCK,ROCKD,INK,RED,YEL,CREAM,STEEL=map(H,'fbfdff b9d5f3 8fd8f7 3d9bd6 a8693c 62391f 5a3a2c 1f5a52 34806c 7b86a0 4d5670 1c1a26 e8432f ffc62e fff2da c3ccda'.split())
SKIN=[H('f2bd94'),H('8d5a3c'),H('d99a6c'),H('ffd3b0')]
R=random.Random(11)
V=Vector
def P(n,ao=.45,ground=False):return K('SN_'+n,ground,ao)
LOW=0        # 1 = torcida: menos lados
def curve(ps,m=None):
    m=m or (1 if LOW else 3)
    ps=[V(p) for p in ps];o=[]
    for i in range(len(ps)-1):
        a,b,c,d=ps[max(i-1,0)],ps[i],ps[i+1],ps[min(i+2,len(ps)-1)]
        for j in range(m):
            t=j/m;o.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-3*c+d-a)*t**3))
    return o+[ps[-1]]
def limb(k,ps,rs,col,n=9,ref=(1,0,.15),puff=0,sway=0,flat=1):
    """Tubo macio com quadro fixo: a mesma peca em outra pose tem os mesmos vertices, na mesma ordem."""
    if LOW:n=max(5,int(n*.55))
    c=curve(ps);m=len(c);vs=[];fs=[];ref=V(ref)
    for i,p in enumerate(c):
        t=(c[min(i+1,m-1)]-c[max(i-1,0)]).normalized();a=t.cross(ref).normalized();b=t.cross(a)
        q=i/(m-1)*(len(rs)-1);j=min(int(q),len(rs)-2);r=rs[j]+(rs[j+1]-rs[j])*(q-j);r*=1+puff*(1 if i%2 else -1)*(0 if i in(0,m-1) else 1)
        for h in range(n):w=2*math.pi*h/n;vs.append(p+a*math.cos(w)*r+b*math.sin(w)*r*flat)
    for i in range(m-1):
        for h in range(n):fs.append((i*n+h,i*n+(h+1)%n,(i+1)*n+(h+1)%n,(i+1)*n+h))
    e=len(vs);vs+=[c[0]-(c[1]-c[0]).normalized()*rs[0]*.45,c[-1]+(c[-1]-c[-2]).normalized()*rs[-1]*.45]
    for h in range(n):fs+=[(e,(h+1)%n,h),(e+1,(m-1)*n+h,(m-1)*n+(h+1)%n)]
    k.add(vs,fs,col,sway=sway)
def frame(at,fwd,up=(0,0,1)):
    f=V(fwd).normalized();r=f.cross(V(up)).normalized();u=r.cross(f);return Matrix.Translation(at)@Matrix((r,-f,u)).transposed().to_4x4()
# ---------- gente ----------
# junta: quadril, peito, cabeca, joelhos, pes, cotovelos, maos ([frente, tras]); a prancha aponta para -Y e a pessoa olha para +X
RIDE=dict(hip=(-.30,.05,1.55),chest=(.12,-.05,2.55),head=(.28,-.18,3.38),look=(.45,-1,-.05),knee=[(.42,-.72,1.02),(.42,.66,1.0)],foot=[(0,-.72,.22),(0,.72,.22)],elbow=[(.25,-1.05,2.35),(.05,1.0,2.3)],hand=[(.55,-1.75,2.35),(.45,1.65,2.0)],lean=0)
GRAB=dict(hip=(-.42,.12,1.22),chest=(.18,.22,2.02),head=(.42,-.05,2.80),look=(.6,-1,-.25),knee=[(.55,-.85,1.18),(.50,.86,1.2)],foot=[(0,-.72,.22),(0,.72,.22)],elbow=[(-.25,-.75,2.75),(.72,.62,1.35)],hand=[(-.75,-1.35,3.35),(.48,.22,.28)],lean=0)
FLY=dict(hip=(.25,.0,1.62),chest=(.02,-.02,2.66),head=(-.02,-.12,3.52),look=(.3,-1,.15),knee=[(.38,-.62,.98),(.38,.62,.98)],foot=[(-.05,-.72,.22),(-.05,.72,.22)],elbow=[(-.2,-1.12,3.05),(-.2,1.12,3.05)],hand=[(-.15,-1.85,3.75),(-.15,1.85,3.7)],lean=0)
def person(k,p,jk,pt,skin,hat,board=None,seed=0,gog=H('ffb03a')):
    sb=1 if LOW else 2;j2=mul(jk,.62);hip,ch=V(p['hip']),V(p['chest']);ax=(ch-hip).normalized();look=V(p['look']);n=10
    if board:
        c1,c2=board;pr=[(-2.35,.62,.02),(-2.15,.40,.34),(-1.75,.14,.50),(-1.1,.05,.47),(0,.04,.42),(1.1,.05,.47),(1.75,.14,.50),(2.15,.40,.34),(2.35,.62,.02)];vs=[];fs=[]
        for y,z,w in pr:vs+=[(-w,y,z+.03),(-w*.6,y,z+.10),(w*.6,y,z+.10),(w,y,z+.03),(w*.9,y,z-.05),(-w*.9,y,z-.05)]
        for i in range(len(pr)-1):
            for h in range(6):fs.append((i*6+h,i*6+(h+1)%6,i*6+6+(h+1)%6,i*6+6+h))
        k.add(vs,fs,lambda v,t:c1 if abs(v.y)<.95 else c2 if abs(v.y)<1.55 else c1,sway=.9)
        for y in(-1.25,1.25):k.rbox((0,y,.16),(.62,.16,.05),CREAM,0,sway=.6)
        for f in p['foot']:k.rbox((f[0],f[1],.22),(.92,.52,.10),INK,.04)
    for i in(0,1):
        f=V(p['foot'][i]);kn=V(p['knee'][i]);h0=hip+V((.02,-.26 if i==0 else .26,.02))
        limb(k,[h0,h0.lerp(kn,.5)+V((.05,0,.04)),kn,kn.lerp(f,.55)+V((-.06,0,0)),f+V((-.04,0,.34))],[.37,.36,.31,.27,.29],lambda v,t:mix(mul(pt,.72),pt,t),n,puff=.035,sway=.08)
        k.blob(f+V((.12,0,.20)),(.44,.24,.24),INK,sb,0,sway=.35);k.rbox(f+V((-.06,0,.36)),(.40,.44,.34),INK,.12,sway=.3);k.rbox(f+V((.16,0,.40)),(.16,.48,.10),YEL if board else mul(INK,1.6),.03)
    # jaqueta: barra larga, gomos, gola
    limb(k,[hip-ax*.22,hip+ax*.25,hip.lerp(ch,.62),ch+ax*.12,ch+ax*.42],[.50,.53,.52,.55,.30],lambda v,t:mix(j2,jk,t*1.5),14,ref=(0,1,.1),puff=.045,sway=.14)
    limb(k,[hip-ax*.30,hip-ax*.13],[.52,.52],mul(pt,.6),14,ref=(0,1,.1));limb(k,[ch+ax*.36,ch+ax*.56],[.30,.27],j2,10,ref=(0,1,.1))
    F=frame(hip.lerp(ch,.5),(1,-.12,0),ax);k.rbox((0,-.52,.02),(.07,.06,.95),CREAM,.02,M=F)          # ziper
    for s in(-1,1):k.rbox((s*.28,-.50,-.28),(.26,.07,.05),j2,.01,M=F)
    k.rbox((0,.62,.12),(.72,.36,.95),mix(pt,INK,.25),.16,M=F,sway=.1);k.rbox((0,.82,-.02),(.5,.10,.42),jk,.05,M=F)  # mochila
    for i in(0,1):
        s=-1 if i==0 else 1;a=ch+V((0,s*.44,.10));e=V(p['elbow'][i]);h=V(p['hand'][i])
        limb(k,[a-V((0,s*.12,0)),a+V((0,s*.12,0)),a.lerp(e,.6),e,e.lerp(h,.55),e.lerp(h,.92)],[.27,.30,.27,.25,.23,.20],lambda v,t,c=jk,d=j2:c,n,puff=.05,sway=.14)
        d=(h-e).normalized();limb(k,[e.lerp(h,.84),e.lerp(h,1.0)],[.20,.22],INK,8);k.blob(h+d*.10,(.21,.21,.23),INK,sb,0,sway=.2);k.blob(h+d*.05+V((.12,0,.12)),(.09,.09,.13),INK,1,0)
    # cabeca: capacete ou gorro, oculos espelhado, cachecol
    M=frame(V(p['head']),look,(ax*.4+V((0,0,1))));k.blob((0,-.03,-.03),(.40,.42,.46),SKIN[skin],sb,0,M=M);k.blob((0,-.45,-.12),(.08,.09,.08),mul(SKIN[skin],.93),1,0,M=M)
    k.rbox((0,-.33,.06),(.76,.30,.32),INK,.12,M=M);k.rbox((0,-.42,.06),(.64,.22,.24),lambda v,t:mix(gog,mix(gog,(1,1,1),.55),t),.10,M=M,sway=1.6);k.lathe([(.445,-.04),(.45,.12)],INK,8 if LOW else 16,M=M)
    if hat[0]=='cap':
        k.lathe([(.44,-.30),(.475,-.05),(.48,.12),(.44,.32),(.30,.47),(.12,.535),(0,.54)],lambda v,t:hat[1],16,M=M@Matrix.Rotation(-.10,4,'X')@Matrix.Translation((0,.07,.02)),a0=0,a1=2*math.pi,sway=.85) if 0 else None
        vs=[];fs=[];m=10 if LOW else 16;H0=3 if LOW else 6
        for i in range(H0+1):
            q=i/H0*math.pi/2
            for h in range(m):w=2*math.pi*h/m;fr=max(0,-math.sin(w));z=(.10+.0*fr if fr>.35 else -.26+.36*min(1,fr/.35));z=z*(1-math.sin(q))+.0;vs.append((.475*math.cos(q)*math.cos(w),.49*math.cos(q)*math.sin(w)+.04,z+.52*math.sin(q)))
        for i in range(H0):
            for h in range(m):fs.append((i*m+h,i*m+(h+1)%m,(i+1)*m+(h+1)%m,(i+1)*m+h))
        k.add(vs,fs,lambda v,t:hat[1],M,sway=.9)
        for x in(-.17,.17):k.rbox((x,.06,.47),(.07,.62,.07),hat[2],.03,M=M)
    else:
        k.lathe([(.44,.10),(.47,.14),(.47,.27),(.43,.30),(.40,.44),(.27,.60),(.10,.68),(0,.69)],lambda v,t:hat[2] if t<.33 else hat[1],8 if LOW else 16,M=M);k.blob((0,0,.78),.17,hat[2],sb,.12,2,M=M)
    limb(k,[V(p['head'])+V((-.02,0,-.50)),V(p['head'])+V((0,0,-.34))],[.40,.36],hat[2],12,ref=(0,1,.1))
    b=V(p['head'])+V((-.36,.18,-.42));limb(k,[b,b+V((-.22,.42,-.02)),b+V((-.28,.95,.10+.10*math.sin(seed)))],[.13,.15,.12],hat[2],6,flat=.4)
def rider(n,**kw):
    k=P(n,.40);person(k,RIDE,**kw);o=k.done(50);o.shape_key_add(name='Basis',from_mix=False)
    for nm,ps in(('Grab',GRAB),('Fly',FLY)):
        q=K('x',False,0);person(q,ps,**kw);assert len(q.v)==len(o.data.vertices),(len(q.v),len(o.data.vertices))
        s=o.shape_key_add(name=nm,from_mix=False);s.value=0
        for i,v in enumerate(q.v):s.data[i].co=v
    return o
rider('Rider_A',jk=H('ff5a2e'),pt=H('27436e'),skin=0,hat=('cap',H('ffd23a'),INK),board=(H('ffd23a'),H('e8432f')),seed=1)
rider('Rider_B',jk=H('18b5a4'),pt=H('3a2d55'),skin=1,hat=('beanie',H('ff4f8b'),CREAM),board=(H('ff4f8b'),H('2b2350')),seed=2,gog=H('55d6ff'))
rider('Rider_C',jk=H('ffc22b'),pt=H('30303c'),skin=2,hat=('cap',H('f4f6fb'),RED),board=(H('2f7de0'),H('ffffff')),seed=3,gog=H('ff5fd0'))
rider('Rider_D',jk=H('7a4fe0'),pt=H('d8dce8'),skin=3,hat=('beanie',H('8be04a'),INK),board=(H('8be04a'),H('1c1a26')),seed=4,gog=H('ffd23a'))
LOW=1
# torcida de casaco: de pe, pulando no lugar
def fan(n,arms,**kw):
    p=dict(hip=(0,0,1.55),chest=(.03,0,2.5),head=(.06,0,3.34),look=(1,0,-.05),knee=[(.06,-.27,.9),(.06,.27,.9)],foot=[(0,-.30,.06),(0,.30,.06)],elbow=arms[0],hand=arms[1],lean=0)
    k=P(n,.45,True);k.seg=1;rb=k.rbox;k.rbox=lambda c,s,col,bev=0,*a,**q:rb(c,s,col,0,*a,**q);person(k,p,**kw);k.rbox=rb;k.v=[V((v.y,-v.x,v.z)) for v in k.v];return k      # vira para -Y
UP=([(.1,-.85,3.05),(.1,.85,3.05)],[(.15,-.95,3.95),(.15,.95,3.95)]);ONE=([(.1,-.85,3.0),(.2,.72,1.95)],[(.2,-.7,3.9),(.62,.45,1.9)]);CLAP=([(.35,-.68,2.2),(.35,.68,2.2)],[(.85,-.16,2.6),(.85,.16,2.6)])
fan('Fan_A',UP,jk=H('e8432f'),pt=H('2b3a5e'),skin=0,hat=('beanie',CREAM,H('e8432f'))).done(50)
fan('Fan_B',CLAP,jk=H('2f7de0'),pt=H('4a3428'),skin=1,hat=('beanie',YEL,H('2f7de0')),gog=H('55d6ff')).done(50)
k=fan('Fan_C',ONE,jk=H('ff9f1a'),pt=H('2d4a3c'),skin=2,hat=('beanie',H('18b5a4'),CREAM));k.tube([(.7,-.2,3.7),(.7,-.2,6.6)],.05,WOODD,6);vs=[]
for i in range(6):vs+=[(.72+i*.42,-.2+.14*math.sin(i*1.5),6.5),(.72+i*.42,-.2+.14*math.sin(i*1.5+.4),5.3)]
k.add(vs,[(i*2,i*2+1,i*2+3,i*2+2) for i in range(5)],lambda v,t:YEL if v.x<2 else RED);k.done(50)
fan('Fan_D',UP,jk=H('c83f8f'),pt=H('26263a'),skin=3,hat=('beanie',H('7a4fe0'),YEL),gog=H('8be04a')).done(50)
# sentado, para a cadeirinha do teleferico (assento em z=0)
p=dict(hip=(0,0,.35),chest=(.02,0,1.3),head=(.08,0,2.14),look=(1,-.2,-.1),knee=[(.95,-.28,.32),(.95,.28,.32)],foot=[(1.0,-.30,-.75),(1.0,.30,-.75)],elbow=[(.1,-.8,1.0),(.1,.8,1.0)],hand=[(.72,-.45,.75),(.72,.45,.75)],lean=0)
k=P('Sit',.4);person(k,p,jk=H('18b5a4'),pt=H('3a2d55'),skin=0,hat=('beanie',RED,CREAM));k.v=[V((v.y,-v.x,v.z)) for v in k.v];k.done(50)
LOW=0
# ---------- valas ----------
for n,c in(('Gate_R',RED),('Gate_B',H('2f7de0'))):
    k=P(n,.3,True)
    for s in(-1,1):k.tube([(s*1.0,0,-.8),(s*1.0,0,3.6)],.09,c,8,sway=.5);k.blob((s*1.0,0,3.65),.13,c,2,0,sway=.5)
    vs=[];m=6
    for i in range(m+1):x=-1+2*i/m;y=.13*math.sin(i*1.4);vs+=[(x,y,3.3),(x,y,1.9)]
    k.add(vs,[(i*2,i*2+1,i*2+3,i*2+2) for i in range(m)],c);k.add([(v[0]*.98,v[1]-.02,2.75 if i%2==0 else 2.45) for i,v in enumerate(vs)],[(i*2,i*2+1,i*2+3,i*2+2) for i in range(m)],CREAM);k.done()
k=P('Flag',.3,True);k.tube([(0,0,-1),(0,0,6.2)],[.10,.07],STEEL,8,sway=.7);vs=[]
for i in range(9):z=1.6+i*.55;w=1.25*math.sin(min(1,(i+1)/5)*math.pi/2)*(1 if i<7 else .75-.3*(i-7));vs+=[(0,0,z),(w*.5,.10*math.sin(i*.8),z),(w,.16*math.sin(i*.8+.6),z)]
k.add(vs,sum([[(i*3,i*3+1,i*3+4,i*3+3),(i*3+1,i*3+2,i*3+5,i*3+4)] for i in range(8)],[]),lambda v,t:mix(RED,H('ff9f1a'),t));k.done()
k=P('Boards',.45,True)          # pranchas fincadas na neve
for i,(c,d) in enumerate(((H('2f7de0'),CREAM),(YEL,RED),(H('ff4f8b'),INK))):
    M=Matrix.Translation(((i-1)*1.5,.2*i,1.6))@Matrix.Rotation((i-1)*.16,4,'Y')@Matrix.Rotation(-.12,4,'X');pr=[(-2.2,.1),(-1.9,.42),(-1.2,.5),(0,.44),(1.2,.5),(1.9,.42),(2.2,.1)];vs=[]
    for z,w in pr:vs+=[(-w,-.06,z),(w,-.06,z),(w,.06,z),(-w,.06,z)]
    k.add(vs,sum([[(a*4+h,a*4+(h+1)%4,a*4+4+(h+1)%4,a*4+4+h) for h in range(4)] for a in range(6)],[])+[(0,1,2,3),(24,25,26,27)],lambda v,t,c=c,d=d:c if t<.45 or t>.72 else d,M,sway=.8)
k.blob((0,.2,-.2),(2.6,1.2,.75),SNOW,3,.08);k.done(35)
# monte de neve de beira, macio; e blocos de neve cortada
for n,s,q in(('Drift_A',(4.2,2.4,1.5),1),('Drift_B',(2.6,1.8,1.2),2)):
    k=P(n,.4,True);b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=3,radius=1)
    for v in b.verts:v.co=V((v.co.x*s[0],v.co.y*s[1],max(-.3,v.co.z)*s[2]))*(1+noise.noise(v.co*1.3+V((q*7,0,0)))*.35)
    k.bm(b,lambda v,t:mix(SNOWB,SNOW,.35+t));k.done(60)
# ---------- gelo ----------
def shard(k,c,h,r,tilt,a):
    M=Matrix.Translation(c)@Matrix.Rotation(a,4,'Z')@Matrix.Rotation(tilt,4,'X');n=6;vs=[]
    for z,q in((-.6,1),(h*.30,.92),(h*.72,.62)):
        for i in range(n):w=2*math.pi*i/n+.3*math.sin(i*2.1+h);vs.append((r*q*math.cos(w)*(1+.18*math.sin(i*3+h)),r*q*math.sin(w),z+(.0 if z<0 else .22*h*.3*math.sin(i*2+h))))
    vs.append((r*.12,0,h));fs=[(j*n+i,j*n+(i+1)%n,j*n+n+(i+1)%n,j*n+n+i) for j in(0,1) for i in range(n)]+[(2*n+i,2*n+(i+1)%n,3*n) for i in range(n)]
    k.add(vs,fs,lambda v,t:mix(mix(ICED,ICE,.45),(1,1,1),t**.8*.7),M,sway=1.3,emit=.32)
for n,L in(('Ice_A',((0,0,5.2,1.0,.10,0),(1.3,.4,3.4,.75,.35,-1.2),(-1.2,.2,3.9,.8,.30,1.3),(.4,-1.0,2.2,.6,.45,0),(-.7,1.1,2.5,.6,.4,2.6))),('Ice_B',((0,0,3.0,.8,.15,.4),(1.0,.3,2.0,.55,.4,-1.3),(-.9,-.2,2.3,.6,.35,1.2)))):
    k=P(n,.35,True)
    for x,y,h,r,t,a in L:shard(k,(x,y,0),h,r,t,a)
    k.blob((0,0,-.15),(2.3 if n[-1]=='A' else 1.6,1.6,.5),SNOW,2,.1);k.done(20)
k=P('Icicles',.3)
for i in range(9):x=-4+i;h=1.0+1.4*abs(math.sin(i*2.3));k.lathe([(.24,.1),(.17,-h*.4),(.09,-h*.75),(.01,-h)],lambda v,t:mix(mix(ICE,(1,1,1),.6),ICE,1-t),7,c=(x+.2*math.sin(i*5),0,0),sway=1.6)
k.done()
# ---------- bola de neve: raio 5, neve compactada em placas, fendas azuis e o que ela ja engoliu ----------
k=P('Ball',.55)
def fbm(p,o=4):
    s=0;a=1
    for i in range(o):s+=noise.noise(p)*a;p=p*2.05+V((3.1,1.7,5.3));a*=.5
    return s
b=bmesh.new();bmesh.ops.create_icosphere(b,subdivisions=5,radius=1);cr={}
for v in b.verts:
    d=v.co.normalized();w=d+noise.noise_vector(d*2.2)*.22;ds=noise.voronoi(w*2.6)[0];edge=min(1,(ds[1]-ds[0])*3.4)          # placas
    plate=noise.noise(w*3.1+V((9,2,4)));h=1+.055*edge**.6-.05+plate*.035+fbm(d*5.5)*.022+fbm(d*1.6,2)*.05
    v.co=d*5*h;cr[tuple(round(x,4) for x in v.co)]=(edge,plate,fbm(d*8,3))
def ballc(v,t):
    e,pl,f=cr[tuple(round(x,4) for x in v)];c=mix(H('5fa6e6'),SNOW,min(1,e*1.5+.10));c=mix(c,H('d3e4f8'),max(0,-pl)*.9);return mix(c,H('c9b8a6'),max(0,f-.28)*1.1)
k.bm(b,ballc)
def at(d,out=0):d=V(d).normalized();return Matrix.Translation(d*(5+out))@d.to_track_quat('Z','Y').to_matrix().to_4x4()
for i in range(26):                       # torroes grudados
    d=V((R.gauss(0,1),R.gauss(0,1),R.gauss(0,1)));s=R.uniform(.25,.75);k.blob((i*.01,0,-.05),(s,s*R.uniform(.7,1),s*.6),lambda v,t:mix(SNOWB,SNOW,.3+t),2,.2,1.4,M=at(d))
def tree(d,h,q):
    M=at(d,-.7)@Matrix.Rotation(q,4,'X');k.tube([(0,0,0),(0,0,h*.4)],.17,TRUNK,7,M=M)
    for i in range(3):
        z=h*(.22+.22*i);r=h*(.30-.075*i);n=16;vs=[];fs=[]
        for j in range(n):w=2*math.pi*j/n;o=r*(1 if j%2 else .72);vs.append((o*math.cos(w),o*math.sin(w),z-(.0 if j%2 else -.12*h*.3)))
        for j in range(n):w=2*math.pi*j/n;vs.append((r*.45*math.cos(w),r*.45*math.sin(w),z+h*.17))
        vs.append((0,0,z+h*.36));fs=[(j,(j+1)%n,n+(j+1)%n,n+j) for j in range(n)]+[(n+j,n+(j+1)%n,2*n) for j in range(n)]
        k.add(vs,fs,lambda v,t:mix(mul(PINE,.8),mix(PINEL,SNOW,.35),t),M)
for d,h,q in(((1,.35,.8),3.4,.25),((-1,.6,.1),2.8,-.3),((.15,1,-.7),3.6,.2),((-.5,-.6,.9),2.6,.35),((.8,-.8,-.5),3.0,-.2),((-.7,-.2,-1),3.3,.15)):tree(d,h,q)
for i in range(9):                        # galhos
    d=V((R.gauss(0,1),R.gauss(0,1),R.gauss(0,1)));M=at(d,-.3)@Matrix.Rotation(R.uniform(-.7,.7),4,'X');L=R.uniform(1.0,2.0);k.tube([(0,0,0),(.12,.1,L*.5),(-.05,.2,L)],[.13,.10,.04],TRUNK,6,M=M);k.tube([(.12,.1,L*.5),(.5,.1,L*.85)],[.07,.03],TRUNK,5,M=M)
for i in range(8):                        # pedras
    d=V((R.gauss(0,1),R.gauss(0,1),R.gauss(0,1)));s=R.uniform(.35,.8);k.blob((i,0,0),(s,s*.8,s*.7),lambda v,t:mix(ROCKD,ROCK,t),2,.3,.9,M=at(d)@Matrix.Translation((-i,0,0)))
M=at((-.3,1,.45),-.5)@Matrix.Rotation(.35,4,'Y');vs=[];pr=[(0,.42),(1.2,.42),(2.2,.5),(2.7,.42),(3.0,.12)]      # prancha
for z,w in pr:vs+=[(-w,-.06,z),(w,-.06,z),(w,.06,z),(-w,.06,z)]
k.add(vs,sum([[(a*4+h,a*4+(h+1)%4,a*4+4+(h+1)%4,a*4+4+h) for h in range(4)] for a in range(4)],[]),lambda v,t:YEL if t<.6 else RED,M,sway=.8)
M=at((-.9,-.5,-.35),-.4)@Matrix.Rotation(-.2,4,'Y');k.tube([(0,.12,-.3),(0,.12,1.6)],.13,WOODD,7,M=M);k.rbox((0,0,1.5),(3.0,.22,1.5),H('ff8a26'),.10,M=M);text(k,'PARE',1.0,(0,-.16,1.5),INK,.10,M=M,width=2.4)
M=at((.9,.2,-.55),-.35)@Matrix.Rotation(.3,4,'X');[k.tube([(s*.8,0,0),(s*.8,0,1.9)],.13,WOOD,7,M=M) for s in(-1,1)];[k.rbox((0,0,z),(2.2,.12,.3),WOOD,.05,M=M) for z in(.7,1.4)]
k.done(40)
# onda de neve que ela empurra: meia-lua de 1 de raio no chao, aberta para tras (+Y)
k=P('Wake',.35)
vs=[];cs=[];n=40;pr=[(1.18,-.02),(1.05,.10),(.96,.26),(.90,.40),(.82,.46),(.74,.36),(.66,.10)]
for i in range(n+1):
    a=math.pi*(1.0+i/n)*1.0;f=math.sin(math.pi*i/n)**.6
    for r,z in pr:
        q=1+fbm(V((math.cos(a)*2.5,math.sin(a)*2.5,z*4)))*.16;x=math.cos(a)*r*q;y=math.sin(a)*r*q;vs.append((x*1.05,y-.05*0,z*(.35+.75*f)*q*.8))
m=len(pr);k.add(vs,[(i*m+j,i*m+j+1,(i+1)*m+j+1,(i+1)*m+j) for i in range(n) for j in range(m-1)],lambda v,t:mix(SNOWB,SNOW,.35+t))
for i in range(22):a=math.pi*(1.03+.94*R.random());r=R.uniform(1.0,1.32);s=R.uniform(.03,.085);k.blob((math.cos(a)*r,math.sin(a)*r,s*.5),(s,s,s*.8),SNOW,1,.2)
k.done(60)
finish('SN_',OUT,BL,PREV if PREV!='-' else '',[['Rider_A','Rider_B','Rider_C','Rider_D','Fan_A','Fan_B','Fan_C','Fan_D'],['Ball','Wake','Boards','Flag','Gate_R','Ice_A','Ice_B','Icicles']],'Snowboard, torcida, gelo e bola de neve (Gasoline), gerado por ArtSource/Avalanche/neve.py')
