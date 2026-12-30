# Kit do Pinball Gigante, todo procedural. Uso: blender --background --python pinball.py -- <saida.fbx> <saida.blend> <previas ou ->
# Frente = -Y, pe no chao. uv.x = brilho, uv.y = luz propria + 2 x material.
import sys,os
sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Comum'))
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from novolib import *
abertas()
OUT,BL,PREV=[os.path.abspath(a) if a!='-' else a for a in sys.argv[-3:]]
CREAM,RED,ORG,YEL,TEAL,CYAN,PINK,NAVY,WHITE,STEEL,DARK,GREEN=map(H,'fff0cf e8313a ff7a1f ffc928 12a59a 3fe0ff ff3d8b 231a5c ffffff c3c9da 332c52 58e07a'.split())
def P(n,ao=.5,g=True):
    k=K('PB_'+n,g,ao,0);k.seg=1;k.livre=True;return k
def setor(cols,n,emit=None):   # cor por fatia, para tampas pintadas
    def f(v,t):return cols[int((math.atan2(v.y,v.x)/(2*math.pi)+1)*n+.5)%len(cols)]
    return f
def fatias(k,prof,cols,n,**kw):   # torno com fatias de cor solida (sem degrade entre elas)
    for j in range(n):k.lathe(prof,cols[j%len(cols)],1,a0=2*math.pi*j/n,a1=2*math.pi*(j+1)/n,**kw)
def estrela(k,r0,r1,z,col,n=5,M=None,h=.12,**kw):
    vs=[];m=n*2
    for zz in(z,z+h):
        for j in range(m):a=math.pi*j/n+math.pi/2;r=r0 if j%2==0 else r1;vs.append((math.cos(a)*r,math.sin(a)*r,zz))
    vs.append((0,0,z+h*1.6));k.add(vs,[(j,(j+1)%m,m+(j+1)%m,m+j) for j in range(m)]+[(m+j,m+(j+1)%m,2*m) for j in range(m)],col,M,**kw)
# rebatedor: saia branca, aro cromado e tampa pintada em fatias acesas, com estrela em cima
def rebate(n,c0,c1,c2):
    k=P(n,.4);k.lathe([(2.55,-.6),(2.55,.15),(2.2,.3)],c2,24,sway=.6);k.lathe([(2.6,.0),(2.75,.12),(2.6,.24)],CYAN,24,emit=1)
    k.lathe([(1.75,.3),(1.75,1.9)],CREAM,20,sway=.4)
    for i in range(8):a=i*math.pi/4;k.rbox((math.cos(a)*1.78,math.sin(a)*1.78,1.1),(.14,.42,1.25),c0,.03,rot=(0,0,a),emit=.35)
    k.lathe([(2.1,1.75),(2.9,1.95),(3.0,2.15),(2.9,2.35),(2.2,2.4)],STEEL,24,sway=2)
    fatias(k,[(2.75,2.38),(2.6,2.85),(1.9,3.2),(1.15,3.36)],[c0,c1],12,emit=.62)
    k.lathe([(1.18,3.34),(1.1,3.5),(0,3.56)],WHITE,18,emit=.45);estrela(k,.98,.42,3.52,c0,emit=.7);k.done()
rebate('Rebate_A',RED,YEL,NAVY);rebate('Rebate_B',TEAL,CREAM,RED);rebate('Rebate_C',PINK,ORG,NAVY)
# palheta: corpo branco, elastico vermelho, pino com estrela. Eixo na origem, ponta em +X
k=P('Palheta',.4,False);L=14
def cont(r0,r1,z0,z1,col,**kw):
    vs=[];n=10
    for z in(z0,z1):
        for j in range(n+1):a=math.pi/2+math.pi*j/n;vs.append((math.cos(a)*r0,math.sin(a)*r0,z))
        for j in range(n+1):a=-math.pi/2+math.pi*j/n;vs.append((L+math.cos(a)*r1,math.sin(a)*r1,z))
    m=2*n+2;k.add(vs,[(j,(j+1)%m,m+(j+1)%m,m+j) for j in range(m)]+[tuple(range(m))[::-1],tuple(range(m,2*m))],col,**kw)
cont(1.55,.8,0,2.3,WHITE,sway=.7);cont(1.8,1.05,.55,1.7,RED,sway=.3);cont(1.05,.42,2.3,2.42,YEL,emit=.55);k.lathe([(1.1,2.3),(1.1,2.8),(.8,3),(0,3.05)],STEEL,16,sway=2);estrela(k,.75,.32,3.02,RED,emit=.6);k.done()
# placa giratoria: 5.6 x 4.4, eixo horizontal (X) no meio. Alvo com estrela de um lado, faixas em leque do outro
k=P('Placa',.2,False);W,Hh=5.6,4.4
k.rbox((0,0,0),(W,.22,Hh),STEEL,.1,sway=1.6)
for s,cols in((-1,(NAVY,RED,CREAM,RED)),(1,(TEAL,ORG,CREAM,TEAL))):
    M=Matrix.Translation((0,s*.115,0))@Matrix.Rotation(math.pi/2 if s<0 else -math.pi/2,4,'X')
    k.rbox((0,0,0),(W-.3,Hh-.3,.04),cols[0],0,M=M,emit=.45)
    for i in range(0,20,2):
        a,b=2*math.pi*i/20,2*math.pi*(i+1)/20;q=[]
        for t in(a,b):
            m=min((W/2-.2)/max(1e-3,abs(math.cos(t))),(Hh/2-.2)/max(1e-3,abs(math.sin(t))));q.append((math.cos(t)*m,math.sin(t)*m,.03))
        k.add([(0,0,.03),q[0],q[1]],[(0,1,2)],YEL if s<0 else ORG,M=M,emit=.55)
    k.lathe([(1.6,.04),(0,.05)],WHITE,24,M=M,emit=.6);estrela(k,1.45,.6,.05,cols[1],M=M,h=.03,emit=.7)
k.tube([(-W/2-.2,0,0),(W/2+.2,0,0)],.13,STEEL,8,sway=2);k.done()
k=P('Haste',.5)   # poste do portal das placas
k.lathe([(1.0,-1.5),(1.0,.3),(.62,.5)],NAVY,14);k.lathe([(.48,.4),(.48,8.2)],STEEL,14,sway=2)
for z,c in((1.6,RED),(2.6,YEL),(3.6,RED),(4.6,YEL)):k.lathe([(.5,z-.32),(.72,z-.2),(.72,z+.2),(.5,z+.32)],c,14,emit=.45)
k.lathe([(.55,8.1),(1.0,8.4),(1.15,9.1),(.8,9.9),(0,10.2)],YEL,14,emit=.9);k.done()
# alvos de derrubar: banco de tres
k=P('Alvos',.5);k.rbox((0,.5,.3),(9.6,1.6,1.2),NAVY,.15,sway=.5)
for x,c in((-3,RED),(0,YEL),(3,TEAL)):
    k.rbox((x,-.2,3.0),(2.6,.5,5.2),c,.18,emit=.3);k.lathe([(.95,0),(0,.05)],WHITE,18,M=Matrix.Translation((x,-.46,3.6))@Matrix.Rotation(math.pi/2,4,'X'),emit=.6);k.lathe([(.55,.05),(0,.08)],c,16,M=Matrix.Translation((x,-.46,3.6))@Matrix.Rotation(math.pi/2,4,'X'),emit=.7)
k.done()
def pino(n,c):
    k=P(n,.45);k.lathe([(1.1,-.5),(1.1,.3),(.62,.5)],CREAM,14,sway=.5);k.lathe([(.5,.4),(.5,4.6)],STEEL,12,sway=2)
    k.lathe([(.55,1.7),(1.0,1.9),(1.0,2.7),(.55,2.9)],c,14,sway=.4);k.lathe([(.5,4.4),(1.25,4.8),(1.45,5.6),(1.1,6.4),(0,6.8)],c,14,emit=.85);k.done()
pino('Pino_A',RED);pino('Pino_B',YEL);pino('Pino_C',GREEN)
# triangulo de elastico (slingshot): tampa de plastico pintada sobre tres pinos
k=P('Estilingue',.45);T=[(-7,-5),(7,-5),(-7,8)]
def tri(z0,z1,q,col,**kw):
    cx,cy=-2.3,-.7;t=[(cx+(x-cx)*q,cy+(y-cy)*q) for x,y in T];k.add([(x,y,z) for z in(z0,z1) for x,y in t],[(0,2,1),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],col,**kw)
for x,y in T:k.lathe([(.9,-.5),(.7,4.2)],STEEL,12,c=(x*.86,y*.86,0),sway=2)
for z in(1.4,2.3):
    q=[(x,y,z) for x,y in T];k.tube(q+[q[0]],.34,RED,7,cap=False,sway=.3)
tri(4.2,4.6,1.12,CREAM,sway=.8);tri(4.6,4.72,.98,RED,emit=.5);tri(4.72,4.84,.76,YEL,emit=.6);tri(4.84,4.96,.52,TEAL,emit=.6);estrela(k,1.6,.7,4.96,WHITE,M=Matrix.Translation((-2.6,-.9,0)),emit=.85);k.done()
# cogumelo e disco que gira
k=P('Cogumelo',.45);k.lathe([(1.4,-.5),(1.1,.5),(.9,3)],CREAM,14,sway=.5);k.lathe([(.9,2.9),(2.9,3.0),(3.1,3.5),(2.5,4.4),(1.3,5.0),(0,5.2)],RED,20,emit=.5)
for i in range(6):a=i*math.pi/3;k.blob((math.cos(a)*2.0,math.sin(a)*2.0,4.45),(.5,.5,.22),WHITE,1,0,emit=.8)
k.done()
k=P('Disco',.2);k.lathe([(13,-.5),(13,.3),(12.4,.5)],STEEL,40,sway=2)
for j in range(16):
    a0,a1=j*math.pi/8,(j+1)*math.pi/8;V=[(0,0,.52)]+[(math.cos(a0+(a1-a0)*i/4+r*.05)*r,math.sin(a0+(a1-a0)*i/4+r*.05)*r,.52) for r in(12.4,) for i in range(5)];k.add(V,[(0,i,i+1) for i in range(1,5)],(RED,CREAM,TEAL,YEL)[j%4],emit=.4)
k.lathe([(3.6,.5),(3.4,1.1),(0,1.3)],NAVY,24,sway=1);estrela(k,2.9,1.2,1.25,YEL,emit=.8);k.done()
# letreiro em estrela com lampadas (as lampadas de verdade sao do Marquee)
k=P('Estrelao',.4);M=Matrix.Rotation(math.pi/2,4,'X')
estrela(k,10,4.6,-.8,NAVY,M=M,h=1.1,sway=.6);estrela(k,9.1,4.0,.3,RED,M=M,h=.3,emit=.5);estrela(k,6.2,2.7,.75,YEL,M=M,h=.3,emit=.7)
k.done()
k=P('Lancador',.5)   # mola do lancador, deitada em Y
k.tube([(0,-9,2.2),(0,10,2.2)],.7,STEEL,12,sway=2);n=11
k.tube([(math.cos(i*math.pi/4)*1.7,-6+i*(12/(n*8)),2.2+math.sin(i*math.pi/4)*1.7) for i in range(n*8+1)],.24,STEEL,5,sway=2)
k.lathe([(2.2,0),(2.4,.5),(2.4,1.6),(1.4,2.2)],RED,18,M=Matrix.Translation((0,6.6,2.2))@Matrix.Rotation(-math.pi/2,4,'X'),sway=.8);k.lathe([(1.2,0),(1.9,.8),(2.0,2.4),(1.2,3.3),(0,3.5)],DARK,18,M=Matrix.Translation((0,-9,2.2))@Matrix.Rotation(math.pi/2,4,'X'),sway=1);k.done()
finish('PB_',OUT,BL,PREV,[['Rebate_A','Rebate_B','Rebate_C','Palheta','Placa','Haste','Alvos','Pino_A'],['Estilingue','Cogumelo','Disco','Estrelao','Lancador','Pino_B']],'Kit do Pinball Gigante')
