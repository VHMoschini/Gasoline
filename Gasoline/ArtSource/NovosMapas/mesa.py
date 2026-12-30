# Pintura da mesa e do painel do Pinball. Uso: python3 mesa.py <NovosTrackData.cs> <pasta de saida>
# PB_Mesa.png: rgb = pintura, alfa = lampada embutida (o shader Gasoline/Playfield faz piscar). PB_Painel.png: o mesmo, para o vidro do fundo.
import sys,re,math,random
from PIL import Image,ImageDraw,ImageFilter
S=4096;OUT=sys.argv[2];C=lambda h:tuple(int(h[i:i+2],16) for i in(0,2,4))
NAVY,PUR,CREAM,RED,ORG,YEL,TEAL,CYAN,PINK,GREEN,INK=map(C,'241a63 4a2b9a fff0cf e8313a ff7a1f ffc928 12a59a 3fe0ff ff3d8b 58e07a 140e33'.split())
src=open(sys.argv[1]).read();m=re.search(r' Pinball\s*=\s*\n?\s*\{(.*?)\};',src,re.S);P=[(float(a),float(b)) for a,b in re.findall(r'new Vector3\((-?[\d.]+)f, -?[\d.]+f, (-?[\d.]+)f\)',m[1])]
X0,X1,Z0,Z1=-180,180,-240,262;ax=S/(X1-X0);az=S/(Z1-Z0)
def q(x,z):return((x-X0)*ax,S-(z-Z0)*az)
im=Image.new('RGB',(S,S),NAVY);d=ImageDraw.Draw(im);al=Image.new('L',(S,S),0);da=ImageDraw.Draw(al)
def poly(pts,c,dr=None):(dr or d).polygon([q(*p) for p in pts],fill=c)
def disc(x,z,r,c,dr=None):a=q(x-r,z+r);b=q(x+r,z-r);(dr or d).ellipse([*a,*b],fill=c)
def star(x,z,r0,r1,c,n=5,rot=0,dr=None):poly([(x+math.sin(math.pi*i/n+rot)*(r0 if i%2==0 else r1),z+math.cos(math.pi*i/n+rot)*(r0 if i%2==0 else r1)) for i in range(2*n)],c,dr)
def lamp(f,*a):   # desenha na pintura e marca como lampada
    f(*a);f(*a[:-1],255,dr=da)
def ldisc(x,z,r,c):disc(x,z,r+.7,INK);disc(x,z,r,c);disc(x,z,r*.92,255,da);disc(x,z,r*.45,tuple(min(255,v+70) for v in c))
def rays(x,z,R,n,cols,r0=0,twist=0):
    for i in range(n):
        a,b=2*math.pi*i/n,2*math.pi*(i+1)/n;pts=[]
        for t in range(9):r=r0+(R-r0)*t/8;pts.append((x+math.sin(a+twist*r)*r,z+math.cos(a+twist*r)*r))
        for t in range(8,-1,-1):r=r0+(R-r0)*t/8;pts.append((x+math.sin(b+twist*r)*r,z+math.cos(b+twist*r)*r))
        poly(pts,cols[i%len(cols)])
def band(w,c,rad=0):
    pts=[q(*p) for p in P+P[:2]];
    # elipse por causa da escala diferente em x e z: desenha discos e quadrilateros
    for i in range(len(P)):
        (x0,z0),(x1,z1)=P[i],P[(i+1)%len(P)];L=math.hypot(x1-x0,z1-z0) or 1;nx,nz=(z1-z0)/L*w,-(x1-x0)/L*w;poly([(x0-nx,z0-nz),(x0+nx,z0+nz),(x1+nx,z1+nz),(x1-nx,z1-nz)],c);disc(x0,z0,w,c)
R=random.Random(1978)
# fundo: noite com espiral roxa e estrelinhas
rays(10,20,420,28,[NAVY,C('2c1f78')],0,.0022)
for i in range(520):x,z=R.uniform(X0,X1),R.uniform(Z0,Z1);star(x,z,R.uniform(.6,1.9),.4,R.choice([CREAM,CYAN,PINK,YEL]),4)
# sol nascente em cima, com raios grandes
rays(0,118,96,24,[ORG,YEL,RED,CREAM]);disc(0,118,44,INK);disc(0,118,42.5,CREAM);disc(0,118,38,RED);disc(0,118,30,ORG);disc(0,118,22,YEL);star(0,118,19,8,CREAM);star(0,118,14,6,RED)
# planeta de aneis no meio e cometa de listras
def anel(x,z,rx,rz,w,c,t):
    N=60;o=[];i_=[]
    for k in range(N+1):
        a=2*math.pi*k/N
        for L,e in((o,0),(i_,w)):u,v=math.cos(a)*(rx-e),math.sin(a)*(rz-e*.5);L.append((x+u*math.cos(t)-v*math.sin(t),z+u*math.sin(t)+v*math.cos(t)))
    poly(o+i_[::-1],c)
# faixas anos 70 varrendo a parte de baixo
for i,c in enumerate((INK,RED,ORG,YEL,CREAM,TEAL,INK)):
    r=116-i*8.5
    if i==6:r=68
    pts=[(62+math.cos(a)*r,-118+math.sin(a)*r) for a in[math.pi*(k/40)*2 for k in range(41)]];poly(pts,c)
rays(62,-118,64,20,[PINK,C('ffb3cf')]);disc(62,-118,45,INK);disc(62,-118,43.5,TEAL);disc(62,-118,36,CREAM)
for i in range(12):a=i*math.pi/6;ldisc(62+math.cos(a)*54,-118+math.sin(a)*54,3.4,[YEL,CYAN][i%2])
star(62,-118,32,13,INK);star(62,-118,29.5,12,RED);star(62,-118,19,8,YEL)
# xadrez de largada no canto esquerdo de baixo, planeta e raios
for i in range(18):
    for j in range(8):
        x,z=-122+i*7,-28+j*7-88;
        if(i+j)%2==0:poly([(x,z),(x+7,z),(x+7,z+7),(x,z+7)],CREAM)
        else:poly([(x,z),(x+7,z),(x+7,z+7),(x,z+7)],INK)
disc(-66,-92,37,INK);disc(-66,-92,35.5,ORG)
for i in range(7):
    z=-92-24+i*8;h=math.sqrt(max(0,35.5**2-(z+92)**2));h2=math.sqrt(max(0,35.5**2-(z+4+92)**2));poly([(-66-h,z),(-66+h,z),(-66+h2,z+4),(-66-h2,z+4)],[RED,YEL][i%2])
anel(-66,-92,58,17,9,CREAM,.35);anel(-66,-92,53,14.5,3,PINK,.35);poly([(-66+36*math.cos(a),-92+36*math.sin(a)) for a in[.35+math.pi*k/20 for k in range(21)]],ORG)
rays(-62,14,40,16,[TEAL,CYAN]);disc(-62,14,24,INK);disc(-62,14,22.5,PINK);star(-62,14,20,8.5,YEL,5)
rays(74,20,46,16,[PINK,PUR]);disc(74,20,27,INK);disc(74,20,25.5,TEAL);star(74,20,22,9,CREAM,5)
# faixas de corrida acompanhando a pista inteira, como nas mesas antigas
for w,c in((31,INK),(29.5,RED),(26,ORG),(22.5,YEL),(19,CREAM),(16,TEAL),(13.5,INK)):band(w,c)
# lampadas seguindo as faixas: bolas e setas alternadas dos dois lados
s=0;last=None
for i in range(0,len(P),3):
    (x0,z0),(x1,z1)=P[i],P[(i+1)%len(P)];L=math.hypot(x1-x0,z1-z0) or 1;fx,fz=(x1-x0)/L,(z1-z0)/L;nx,nz=fz,-fx
    for sd in(-1,1):
        x,z=x0+nx*sd*36,z0+nz*sd*36
        if min(math.hypot(x-a,z-b) for a,b in P)<34 or not(X0+4<x<X1-4 and Z0+4<z<Z1-4):continue
        c=[RED,YEL,CYAN,GREEN][i//3%4]
        if i//3%4<3:ldisc(x,z,2.6,c)
        else:
            t=[(x+fx*5,z+fz*5),(x-fx*3+nx*4,z-fz*3+nz*4),(x-fx*3-nx*4,z-fz*3-nz*4)];poly([(a+(a-x)*.3,b+(b-z)*.3) for a,b in t],INK);poly(t,c);poly(t,255,da)
for i in range(16):a=i*math.pi/8;ldisc(math.cos(a)*51,118+math.sin(a)*51,3.2,[RED,CYAN][i%2])
im=im.resize((2048,2048),Image.LANCZOS);al=al.resize((2048,2048),Image.LANCZOS)
im.putalpha(al);im.save(OUT+'/PB_Mesa.png')
# ---------- painel do fundo: por do sol, estrada, carro antigo com chamas. Sem letra e sem numero ----------
W,Hh=4096,1536;im=Image.new('RGB',(W,Hh),INK);d=ImageDraw.Draw(im);al=Image.new('L',(W,Hh),0);da=ImageDraw.Draw(al)
q=lambda x,z:(x,Hh-z)
hor=560;cx=W/2
for i in range(40):t=i/40;c=[int(a+(b-a)*t) for a,b in zip(C('ff7a1f'),C('4a1a8a'))];d.rectangle([0,Hh-(hor+(i+1)*(Hh-hor)/40),W,Hh-(hor+i*(Hh-hor)/40)],fill=tuple(c))
rays(cx,hor,2600,44,[C('ff9a3a'),C('d8346e')]);
for i,(r,c) in enumerate(((640,INK),(622,CREAM),(585,YEL),(520,ORG),(450,RED))):disc(cx,hor+60,r,c)
for i in range(7):d.rectangle([cx-700,Hh-(hor+60+i*58+14+i),cx+700,Hh-(hor+60+i*58)],fill=C('ffd76a') if i%2 else ORG)
d.rectangle([0,Hh-hor,W,Hh],fill=C('2a125c'))
for i in range(-16,17):poly([(cx+i*46-3,hor),(cx+i*46+3,hor),(cx+i*330+16,0),(cx+i*330-16,0)],PINK)
for i in range(9):z=hor*(1-(i/9)**.55*1.0);d.rectangle([0,Hh-z-3-i,W,Hh-z+3+i],fill=PINK)
def morro(x,w,h,c):poly([(x-w,hor),(x-w*.4,hor+h*.7),(x-w*.15,hor+h*.55),(x+w*.1,hor+h),(x+w*.45,hor+h*.45),(x+w,hor)],c)
for x,w,h,c in((420,620,330,C('5b1f86')),(1000,420,210,C('3d1770')),(3650,640,360,C('5b1f86')),(3080,430,220,C('3d1770'))):morro(x,w,h,c)
def palma(x,h,s):
    for i in range(12):t=i/12;d.ellipse([x+s*60*t*t-16,Hh-(hor-60+h*t)-26,x+s*60*t*t+16,Hh-(hor-60+h*t)+26],fill=INK)
    tx,tz=x+s*60,hor-60+h
    for a in(-.5,.1,.6,1.2,1.9,2.5,3.1,3.6):
        p=[];r=240
        for t in range(9):u=t/8;p.append((tx+math.cos(a)*r*u,tz+math.sin(a)*r*u-190*u*u))
        for t in range(8,-1,-1):u=t/8;p.append((tx+math.cos(a)*r*u,tz+math.sin(a)*r*u-190*u*u-46*math.sin(u*3.1)))
        poly(p,INK)
for x,h,s in((250,560,1),(610,430,-1),(3480,440,1),(3850,590,-1)):palma(x,h,s)
# carro de frente-lado (perfil) com chamas
B=[(-820,70),(-840,190),(-790,250),(-560,285),(-420,430),(-60,455),(170,300),(640,270),(800,220),(835,130),(820,70)];T=[(-540,290),(-400,405),(-160,418),(-160,292)];T2=[(-120,418),(-60,418),(105,300),(-120,294)]
o=lambda L,k=0:[(cx+x,150+z+k) for x,z in L]
d.ellipse([cx-900,Hh-250,cx+900,Hh-150],fill=INK)
for g in range(22,-1,-22):poly([(cx+x+(g if x>0 else -g),150+z+(g if z>100 else -g)) for x,z in B],INK if g else RED)
poly(o([(835,130),(800,215),(560,225),(700,190),(420,215),(560,165),(200,200),(380,140),(30,165),(300,100),(820,80)]),YEL);poly(o([(825,120),(700,165),(520,165),(610,140),(330,150),(500,110),(820,90)]),ORG)
poly(o(T),CYAN);poly(o(T2),CYAN);poly(o([(-480,300),(-380,395),(-330,395),(-420,300)]),CREAM);d.rectangle([cx-800,Hh-242,cx+800,Hh-228],fill=CREAM)
for x in(-520,500):
    for r,c in((150,INK),(92,CREAM),(78,C('c3c9da')),(30,INK)):d.ellipse([cx+x-r,Hh-(225+r),cx+x+r,Hh-(225-r)],fill=c)
    for k in range(5):a=k*2*math.pi/5;poly([(cx+x+math.cos(a-.2)*28,225+math.sin(a-.2)*28),(cx+x+math.cos(a-.12)*76,225+math.sin(a-.12)*76),(cx+x+math.cos(a+.12)*76,225+math.sin(a+.12)*76),(cx+x+math.cos(a+.2)*28,225+math.sin(a+.2)*28)],INK)
disc(cx+795,335,30,YEL);disc(cx+795,335,30,255,da);poly(o([(-845,170),(-815,215),(-790,215),(-800,170)]),PINK)
for i in range(3):poly([(cx-860,250+i*50),(cx-860,276+i*50),(cx-1300-i*90,263+i*50)],[YEL,ORG,CREAM][i])
R=random.Random(5)
for i in range(46):
    x,z=R.uniform(60,W-60),R.uniform(hor+470,Hh-110)
    if abs(x-cx)<760 and z<hor+760:continue
    r=R.uniform(18,46);c=R.choice([CREAM,YEL,CYAN,PINK]);star(x,z,r*1.25,r*.5,INK);star(x,z,r,r*.4,c);star(x,z,r,r*.4,255,dr=da)
im=im.resize((2048,768),Image.LANCZOS);al=al.resize((2048,768),Image.LANCZOS);im.putalpha(al);im.save(OUT+'/PB_Painel.png')
# ---------- Terra vista da Lua (projecao plana 2:1): rgb = dia, alfa = nuvem ----------
TW,TH=1024,512
def lat(seed):
    r=random.Random(seed);g={}
    def v(i,j,k):
        key=(i,j,k)
        if key not in g:g[key]=r.random()
        return g[key]
    return v
def nz3(v,x,y,z):
    i,j,k=math.floor(x),math.floor(y),math.floor(z);u,w,t=x-i,y-j,z-k;u,w,t=[a*a*(3-2*a) for a in(u,w,t)];l=lambda a,b,s:a+(b-a)*s
    return l(l(l(v(i,j,k),v(i+1,j,k),u),l(v(i,j+1,k),v(i+1,j+1,k),u),w),l(l(v(i,j,k+1),v(i+1,j,k+1),u),l(v(i,j+1,k+1),v(i+1,j+1,k+1),u),w),t)
def f5(v,x,y,z,o):
    s=0;a=.5;n=0
    for _ in range(o):s+=a*nz3(v,x,y,z);n+=a;x*=2.03;y*=2.03;z*=2.03;a*=.5
    return s/n
va,vb=lat(41),lat(8);tw,th=512,256;px=Image.new('RGBA',(tw,th))
mx=lambda a,b,t:tuple(int(a[i]+(b[i]-a[i])*max(0,min(1,t))) for i in range(3))
for y in range(th):
    la=math.pi*(.5-(y+.5)/th);cy,sy=math.cos(la),math.sin(la)
    for x in range(tw):
        lo=2*math.pi*x/tw;a,b,c=math.cos(lo)*cy,sy,math.sin(lo)*cy
        h=f5(va,a*1.7+9,b*1.7+9,c*1.7+9,6);dry=f5(vb,a*3+5,b*3+5,c*3+5,3)
        col=mx(C('0b3f8f'),C('2f9fd8'),(h-.36)/.15) if h<.52 else mx(mx(C('3f9a48'),C('c9a45c'),(dry-.42)*5),C('8a6f4a'),(h-.60)*7)
        col=mx(col,(245,250,255),(abs(la)-1.12+.35*(dry-.5))*9)
        wa=f5(vb,a*2.2+20,b*4.2+20,c*2.2+20,2)*1.8;cl=f5(va,a*2.6+wa+30,b*5+30,c*2.6+30,5);px.putpixel((x,y),(*col,int(255*max(0,min(1,(cl-.50)*5.5)))))
cor,nuv=px.convert('RGB'),px.getchannel('A');cor=Image.merge('RGB',px.split()[:3]).resize((TW,TH),Image.BICUBIC);cor.putalpha(nuv.resize((TW,TH),Image.BICUBIC));cor.save(OUT+'/LU_Terra.png')
