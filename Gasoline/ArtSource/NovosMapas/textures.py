# Texturas dos cinco mapas novos. Uso: blender --background --python textures.py -- <pasta de saida>
# <mapa>_Road (repete em V a cada 12 m; alfa 0 = aceso): 0-.5 pista, .5-.75 mureta (pe de dentro > topo > pe de fora), .75-.875 zebra, .875-1 lateral. NV_Bubble: bolha de sabao.
import sys,os,numpy as np
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
import raster as Q
from raster import hx,over,ss
out=os.path.abspath(sys.argv[-1]);rng=np.random.default_rng(5);N=1024;W=512
def fbm(*a):return Q.fbm(rng,*a)
X,Y=np.meshgrid((np.arange(W)+.5)/W*20-10,(np.arange(N)+.5)/N*12)
def rubber(r,c,k=.34):
    n=fbm(N,W,8,6,4)
    for x in(-3.6,3.6):r=over(r,hx(c),ss(1.0,.3,np.abs(np.abs(X-x)-1.0)*2)*k*(.5+.5*n))
    return r
def asphalt(c,crack=.4):
    n=.5+(fbm(N,W,5,5,6)-.5)*.35;g=fbm(N,W,64,40,2);r=hx(c)*(.86+.24*n[...,None])*(.92+.16*g[...,None]);v=np.abs(fbm(N,W,4,3,5)-.5)
    return r*(1-crack*(ss(.012,.002,v)*ss(.45,.65,fbm(N,W,3,3,3)))[...,None])
rw=np.random.default_rng(11);S,T=np.meshgrid((np.arange(256)+.5)/256,(np.arange(N)+.5)/N*12);wf=lambda *a:Q.fbm(rw,N,256,*a)
def wall(k):
    """Mureta: devolve cor e brilho. S 0..1 atravessa o perfil: face de dentro ate .42, topo ate .58, face de fora."""
    g=wf(24,10,4);d=wf(6,4,4);lit=np.zeros((N,256));I=np.minimum(S,1-S);dirt=ss(.16,.0,I)*(.35+.5*d)
    j=lambda p,w:ss(w,w*.4,np.abs((T+p/2)%p-p/2))
    if k=='SP':
        r=hx('c9c4b8')*(.86+.22*g[...,None]);b=ss(.20,.21,I)*ss(.37,.36,I);r=over(r,np.where((((T+S*2.2)%3)<1.5)[...,None],hx('f2b826'),hx('34323a')),b*ss(.15,.3,d));r=over(r,hx('6f6a62'),j(6,.07)*.8);r=over(r,hx('7a7166'),dirt)
    elif k=='RV':
        row=np.floor(I/.14);x=(T+(row%2)*.6)%1.2;h=np.sin(np.floor((T+(row%2)*.6)/1.2)%10*12.9+row*7.7)*9311.;h=h-np.floor(h);m=np.maximum(ss(.05,.02,np.minimum(x,1.2-x)),ss(.012,.004,np.abs(I/.14-np.round(I/.14))*.14))
        r=hx('dcc9a2')*(.84+.2*h[...,None])*(.92+.14*g[...,None]);r=over(r,hx('a08a66'),m*.7*(I<.38));cap=ss(.375,.385,I);r=over(r,hx('f6efdd')*(.93+.1*g[...,None]),cap);r=over(r,hx('b9a88a'),cap*j(2.4,.05));r=over(r,hx('8f8560'),dirt*.8)
    elif k=='AT':
        r=hx('d9cfa8')*(.84+.22*g[...,None]);b=ss(.17,.18,I)*ss(.36,.35,I);r=over(r,hx('1f8f8a'),b);w=np.abs((I-.265)/.06-np.sin(T*np.pi/1.5));r=over(r,hx('ffe08a'),b*ss(.42,.3,w));lit=b*ss(.42,.3,w)*.75
        r=over(r,hx('e3b54c'),ss(.385,.395,I));r=over(r,hx('8f8a63'),j(3,.06)*(I<.38)*.8);r=over(r,hx('5f8f6a'),dirt)
    elif k=='LU':
        r=hx('e9ecf4')*(.88+.14*g[...,None]);s2=((T+S*3)%1)<.5;b=((T%6)<1.8)*(I>.06)*(I<.38);r=over(r,np.where(s2[...,None],hx('ff7a2f'),hx('f6f7fb')),b*1.);r=over(r,hx('6d7488'),j(2,.05)*.8);l=ss(.02,.012,np.abs(I-.45))*((T%2)>.35);r=over(r,hx('6fe3ff'),l);lit=l;r=over(r,hx('8d92a2'),dirt)
    else:
        c=np.where(((T%6)<3)[...,None],hx('ff3d8b'),hx('35e0ff'));r=c*(.45+.1*g[...,None]);tube=ss(.33,.40,I);r=over(r,c,tube);r=over(r,hx('fff2ff'),ss(.46,.5,I)*.75);r=over(r,hx('2b2370'),ss(.12,.10,I)*1.);l=ss(.014,.007,np.abs(I-.22));r=over(r,hx('ffd23f'),l);lit=np.clip(tube*.9+l*.9+.35*(I>.12),0,.95)
    return r,lit
def sheet(name,road,z1,z2,side):
    img=np.zeros((N,N,3));A=np.ones((N,N));img[:,:W]=road;img[:,512:768],l=wall(name);A[:,512:768]=1-l;k=((np.arange(N)//(N//6))%2)[:,None,None];a=np.where(k==0,hx(z1),hx(z2))*np.ones((N,128,3));s=fbm(N,128,9,2,4)
    a=a*(.88+.2*fbm(N,128,30,4,2)[...,None]);img[:,768:896]=over(a,hx(side)*.8,ss(.62,.8,s)*.6);img[:,896:]=hx(side)*(.84+.3*fbm(N,128,10,2,4)[...,None]);A[:,768:896]=.55 if name=='PB' else 1.;Q.save(os.path.join(out,name+'_Road.png'),np.concatenate([np.clip(img,0,1),A[...,None]],2))
n=fbm(N,W,9,5,4);line=lambda x,w:ss(w,w*.7,np.abs(x))
# Sao Paulo: asfalto com faixas, remendo e bueiro
r=rubber(asphalt('4c4a52',.10),'29272f',.2)
for x0,y0,x1,y1 in((-7.6,1.2,-4.2,3.2),(2.4,6.2,4.6,9.4)):d=np.minimum(np.minimum(X-x0,x1-X),np.minimum(Y-y0,y1-Y))+(n-.5)*.4;r=over(r,hx('3f3d45'),ss(0,.12,d)*.35)
for s in(-.28,.28):r=over(r,hx('f4bd34'),line(X-s,.13)*ss(.22,.4,n))
for s in(-4.9,4.9):r=over(r,hx('efece2'),line(X-s,.13)*ss(1.5,1.42,np.abs((Y%6)-3))*ss(.25,.42,n))
for s in(-9.3,9.3):r=over(r,hx('efece2'),line(X-s,.15)*ss(.25,.42,n))
q=np.hypot(X-6.6,Y-2.2);r=over(r,hx('2a2930'),ss(.62,.55,q));r=over(r,hx('6b6a72'),ss(.52,.48,q)*(((X*7).astype(int)+(Y*7).astype(int))%2==0)*.8);sheet('SP',r,'f1ede2','e0a526','a39d92')
# Riviera: asfalto claro de orla com paralelepipedo nas bordas
r=rubber(asphalt('6b6870',.08),'44414a',.2);ix=np.floor(X/.5);iy=np.floor((Y+(ix%2)*.375)/.75);h=np.sin(ix*12.9898+iy%16*78.233)*43758.5;h=h-np.floor(h);fx=np.abs(X/.5-ix-.5);fy=np.abs((Y+(ix%2)*.375)/.75-iy-.5)
c=hx('b7a78c')*(.78+.34*h[...,None])*(1-.45*ss(.40,.49,np.maximum(fx,fy))[...,None]);r=over(r,c,ss(7.4,7.5,np.abs(X)));r=over(r,hx('f6f2e6'),line(np.abs(X)-7.2,.13)*ss(.2,.36,n));r=over(r,hx('f6f2e6'),line(X,.14)*ss(1.6,1.5,np.abs((Y%6)-3))*ss(.2,.4,n));sheet('RV',r,'d9402f','f8f4ea','d8c7a2')
# Atlantida: lajes de pedra com areia e filete de bronze
bx=np.floor(X/2.5);by=np.floor((Y+(bx%2)*1.5)/3);h=np.sin(bx*7.31+(by%4)*41.7)*9973.1;h=h-np.floor(h);fx=np.abs(X/2.5-bx-.5)*2.5;fy=np.abs((Y+(bx%2)*1.5)/3-by-.5)*3
r=hx('6d8b9c')*(.80+.26*h[...,None])*(.86+.26*fbm(N,W,8,8,5)[...,None]);r=r*(1-.45*np.maximum(ss(1.14,1.24,fx),ss(1.39,1.49,fy))[...,None]);r=over(r,hx('d8c48c'),ss(.52,.74,fbm(N,W,3,4,5)+.25*ss(6,10,np.abs(X)))*.18);r=over(r,hx('e2b44a'),line(np.abs(X)-8.6,.2));r=over(r,hx('4fd8cc'),line(np.abs(X)-8.6,.07));r=rubber(r,'41566a',.25);sheet('AT',r,'f0e4bd','2fb6aa','c9b887')
# Lua: chapas de metal com poeira
bx=np.floor((X+10)/5);by=np.floor(Y/4);h=np.sin(bx*3.7+by*17.3)*991.7;h=h-np.floor(h);fx=np.abs((X+10)/5-bx-.5)*5;fy=np.abs(Y/4-by-.5)*4
r=hx('666c80')*(.86+.16*h[...,None])*(.92+.14*fbm(N,W,30,20,3)[...,None]);r=r*(1-.5*np.maximum(ss(2.40,2.48,fx),ss(1.90,1.98,fy))[...,None])
for a in(-2.1,2.1):
    for b in(-1.6,1.6):r=over(r,hx('9aa1b8'),ss(.12,.07,np.hypot((X+10)-(bx+.5)*5-a,Y-(by+.5)*4-b)))
r=over(r,hx('a9adba'),ss(.48,.72,fbm(N,W,3,3,5)+.3*ss(5,10,np.abs(X)))*.15);r=rubber(r,'3f4354',.3);r=over(r,hx('ff8b3a'),line(np.abs(X)-8.9,.22)*(((Y+X)%1.5)<.8));sheet('LU',r,'f2f4fa','ff7a2f','9ea3b0')
# Pinball: laminado com desenho impresso
r=hx('2f2b66')*(.94+.1*fbm(N,W,6,4,4)[...,None]);t=(np.abs(X)*.55+Y)%6;r=over(r,hx('4338a0'),ss(3,2.95,t)*ss(9.2,9.1,np.abs(X)));r=over(r,hx('5c4fd0'),line(t-3,.12)*ss(9.2,9.1,np.abs(X)))
for i in range(6):
    for s in(-1,1):q=np.hypot(X-s*6.6,((Y-i*2+6)%12)-6);r=over(r,hx(['ffd23f','35e0ff','ff3d8b'][i%3]),ss(.42,.36,q));r=over(r,hx('fff6ff'),ss(.2,.12,q)*.8)
r=over(r,hx('ff3d8b'),line(np.abs(X)-9.1,.16));r=over(r,hx('35e0ff'),line(np.abs(X)-8.6,.1));r=rubber(r,'1c1a44',.25);sheet('PB',r,'ff3d8b','35e0ff','3b2f8f')
# bolha
M=256;U,V=np.meshgrid((np.arange(M)+.5)/M*2-1,(np.arange(M)+.5)/M*2-1);d=np.hypot(U,V);a=ss(.98,.94,d)*(.10+.75*ss(.62,.95,d)**1.6);c=np.ones((M,M,3))*hx('c9f7ff');c=over(c,hx('8fe6ff'),ss(-.4,-.9,V)*.8);c=over(c,hx('ffd9f6'),ss(.5,.9,U*.7+V*.4)*.35)
g=ss(.30,.06,np.hypot((U+.42)*1.0,(V-.46)*1.5));g2=ss(.10,.03,np.hypot(U-.45,V+.5));a=np.clip(a+g*.95+g2*.7,0,1);c=over(c,np.ones(3),np.clip(g+g2,0,1));Q.save(os.path.join(out,'NV_Bubble.png'),np.concatenate([c,a[...,None]],2))
