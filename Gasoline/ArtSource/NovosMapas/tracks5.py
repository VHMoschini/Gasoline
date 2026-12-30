# Traçados dos 5 mapas novos (São Paulo, Riviera, Atlântida, Base na Lua, Pinball Gigante).
# python3 tracks5.py <pasta de saída>: confere raio, folga e tempo, desenha a planta e escreve os dados em C#. Usa as ferramentas de tracks.py.
import math,sys,os
from tracks import *
def start_at(P,x,z):
    k=min(range(len(P)),key=lambda i:math.hypot(P[i][0]-x,P[i][1]-z));return P[k:]+P[:k]
def loop(V,start,K):
    P=start_at(poly(V),*start);s,t=dist(P,True);return P,knots(P,s,t,K,True)
def saopaulo():
    """Paulista (alto) > desce a Consolação > Centro > avenida baixa ao lado do Minhocão > Ponte Estaiada > Marginal > volta pela ponte > sobe a Rebouças."""
    V=[(-20,-158,130),(90,-142,130),(180,-157,110),(255,-150,46),(255,55,46),(130,55,40),(130,165,42),(-20,165,120),(-90,200,120),(-235,206,150),(-330,222,150),(-420,200,62),(-420,20,62),(-318,0,150),(-215,20,40),(-215,-70,37),(-95,-70,38),(-95,-150,38)]
    return loop(V,(-30,-150),[(190,-150,28),(255,0,12),(170,55,9),(130,110,9),(60,165,8.5),(-20,175,1.5),(-170,200,1.5),(-300,200,12),(-420,150,3),(-420,70,3),(-310,20,12),(-222,8,10),(-155,-70,20),(-60,-150,28)])
def riviera():
    """Calçadão > porto > vila em zigue-zague > estrada do penhasco > túnel no cabo > farol > ponte da enseada > praia."""
    V=[(-45,0,34),(-45,88,36),(75,88,36),(75,0,34),(255,0,44),(255,82,37),(150,82,37),(150,160,38),(275,160,37),(275,240,40),(90,240,110),(20,205,110),(-110,215,120),(-345,215,62),(-345,-160,58),(-215,-160,50),(-215,0,50)]
    return loop(V,(-135,0),[(210,0,3),(255,40,5),(200,82,9),(150,120,13),(210,160,18),(275,200,26),(180,240,33),(20,210,36),(-240,215,36),(-345,120,30),(-345,-60,18),(-280,-160,15),(-215,-100,11),(-190,-3,3)])
def atlantida():
    P=[];
    def R(a): return 178+20*math.sin(math.radians(a)*5)
    A0,A1=-35,215;n=140
    for i in range(n+1):
        a=A0+(A1-A0)*i/n;w=min(1,min(i,n-i)/22);r=178+17*math.sin(math.radians(a-A0)*5.04)*smooth(w);P.append((r*math.cos(math.radians(a)),r*math.sin(math.radians(a))))
    # retornos em meia-lua ligando o anel de fora ao de dentro
    ri=92
    def cap(a,sg):
        c=(178+ri)/2;q=(178-ri)/2;t=math.radians(a);ux,uz=math.cos(t),math.sin(t);vx,vz=-uz*sg,ux*sg
        return [(ux*(c+q*math.cos(b))+vx*q*math.sin(b),uz*(c+q*math.cos(b))+vz*q*math.sin(b)) for b in [math.pi*k/22 for k in range(1,22)]]
    P+=cap(A1,1)
    for i in range(81): a=A1+(A0-A1)*i/80;P.append((ri*math.cos(math.radians(a)),ri*math.sin(math.radians(a))))
    P+=list(reversed(cap(A0,-1)))
    P=start_at(P,178*math.cos(math.radians(2)),178*math.sin(math.radians(2)))
    at=lambda r,a:(r*math.cos(math.radians(a)),r*math.sin(math.radians(a)))
    s,t=dist(P,True)
    return P,knots(P,s,t,[(*at(178,20),0),(*at(178,85),15),(*at(178,125),15),(*at(178,185),2),(*at(92,150),0),(*at(92,95),7),(*at(92,40),0),(*at(150,-45),0)],True)
def lua():
    """Quatro retas compridas. Cada lombada fica no começo de uma reta: sobra pista reta para pousar e frear antes da curva."""
    V=[(235,-150,60),(235,215,58),(-25,215,50),(-25,105,46),(-240,105,50),(-240,-150,60)]
    P=start_at(poly(V),-95,-150);s,t=dist(P,True)
    Y=knots(P,s,t,[(60,-150,0),(235,-30,6),(235,120,12),(100,215,12),(-25,150,8),(-150,105,2),(-240,-60,0)],True)
    for at,h,w in CRESTS:
        k=min(range(len(P)),key=lambda i:math.hypot(P[i][0]-at[0],P[i][1]-at[1]))
        for i in range(len(P)):
            d=min(abs(s[i]-s[k]),t-abs(s[i]-s[k]))
            if d<w: Y[i]+=h*.5*(1+math.cos(math.pi*d/w))
    return P,Y
CRESTS=[((-10,-150),4,26),((235,-45),4.5,26),((150,215),2.6,26),((-240,25),3.6,26)]
def pinball():
    V=[(135,-190,30),(135,200,62),(0,200,62),(0,95,34),(-70,95,0),(-135,95,40),(-135,-40,40),(-20,-40,36),(-20,20,0),(60,20,36),(60,-190,38)]
    V=[(140,-195,38),(140,200,62),(-140,200,62),(-140,60,42),(-10,60,40),(-10,-55,40),(-140,-55,42),(-140,-195,42)]
    P=start_at(poly(V),140,-60);Y=[(z+195)*.075 for x,z in P];return P,Y
if __name__=='__main__':
    out=sys.argv[1];os.makedirs(out,exist_ok=True);M={}
    for n,f,w in [('São Paulo',saopaulo,20),('Riviera',riviera,18),('Atlântida',atlantida,20),('Base na Lua',lua,22),('Pinball',pinball,20)]:
        P,Y=f();s,t,l=check(n,P,Y,True,w);M[n]=(P,Y,t,l,w)
    print('altura da avenida em',[(x,round(min((abs(q[0]-x),y) for q,y in zip(*M['São Paulo'][:2]) if q[1]>150)[1],1)) for x in (92,70,48,20,-190,-208,-230,-255)])
    galeria=branch('galeria',[(205,55,0),(172,72,0),(158,108,20),(130,135,0)],*M['São Paulo'][:2],K=[(205,55,9.6),(130,135,9)])
    minhocao=branch('minhocao',[(92,165,0),(72,150,0),(42,134,60),(-30,139,140),(-95,172,140),(-200,172,60),(-255,200,0)],*M['São Paulo'][:2],K=[(92,165,8.6),(48,145,7.9),(-22,141,13),(-110,172,12.5),(-208,174,3.9),(-255,200,9.0)])
    tunel=branch('tunel',[(-215,-15,0),(-215,-120,80),(-120,-155,70),(-36,-155.5,0)],*M['São Paulo'][:2],K=[(-215,-15,9.6),(-215,-70,12.6),(-205,-100,14.6),(-194,-118,14.4),(-108,-155,26.9),(-36,-155.5,28)])
    cratera=branch('cratera',[(-25,150,0),(-28,110,40),(-75,45,60),(-180,-25,60),(-236,-75,0)],*M['Base na Lua'][:2],K=[(-25,150,8),(-40,85,3),(-112,20,-7),(-165,-12,-1),(-236,-75,0)])
    X=lambda e:e
    # onde o desvio ainda divide o chao com a pista, os dois tem a mesma altura: sem degrau na boca
    def cola(br,main):
        near=[]
        for x,y,z in br:
            j=min(range(len(main)),key=lambda j:(main[j][0]-x)**2+(main[j][2]-z)**2);best=None
            for a,b in((main[j-1],main[j]),(main[j],main[(j+1)%len(main)])):
                dx,dz=b[0]-a[0],b[2]-a[2];t=max(0,min(1,((x-a[0])*dx+(z-a[2])*dz)/(dx*dx+dz*dz+1e-9)));d=math.hypot(x-a[0]-dx*t,z-a[2]-dz*t);h=a[1]+(b[1]-a[1])*t
                if best is None or d<best[0]:best=(d,h)
            near.append(best)
        s=[0]
        for p,q in zip(br,br[1:]):s.append(s[-1]+math.hypot(q[0]-p[0],q[2]-p[2]))
        i=next(k for k in range(len(br)) if near[k][0]>=22.5);j=next(k for k in reversed(range(len(br))) if near[k][0]>=22.5);u=lambda t:(lambda t:t*t*(3-2*t))(max(0,min(1,t)));o=[]
        for k,(x,y,z) in enumerate(br):w=min(u((s[k]-s[i])/60),u((s[j]-s[k])/60));o.append((x,near[k][1]*(1-w)+y*w,z))
        g=[(o[k+1][1]-o[k][1])/max(.01,s[k+1]-s[k]) for k in range(len(o)-1)];print('   cola: rampa %.0f%%..%.0f%%, solta em %.0f m e %.0f m'%(min(g)*100,max(g)*100,s[i],s[-1]-s[j]))
        return o
    xyz=lambda n:[(p[0],y,p[1]) for p,y in zip(*M[n][:2])]
    minhocao=cola(minhocao,xyz('São Paulo'));galeria=cola(galeria,xyz('São Paulo'));tunel=cola(tunel,xyz('São Paulo'));cratera=cola(cratera,xyz('Base na Lua'))
    ex={'São Paulo':[('path',galeria,'#2a9fc9',11),('path',minhocao,'#d68a2a',13),('path',tunel,'#7a4ab8',12),('txt',-250,-150,'túnel'),('txt',90,-175,'Paulista / MASP'),('txt',300,-40,'Consolação'),('txt',205,110,'Copan'),('txt',-80,235,'avenida que alaga'),('txt',-60,120,'Minhocão'),('txt',-420,230,'Ponte Estaiada'),('txt',-480,100,'Marginal'),('txt',-160,-100,'Rebouças')],
        'Riviera':[('path',[(-82,0,3),(45,0,12)],'#d63b3b',12),('path',[(98,0,3),(150,0,3)],'#d63b3b',12),('txt',15,40,'porto'),('txt',210,120,'vila'),('txt',-50,255,'penhasco'),('txt',-290,245,'túnel'),('txt',-300,-190,'farol'),('txt',-180,-80,'enseada')],
        'Atlântida':[('dot',0,0,40,'#a04cc9'),('txt',0,0,'polvo'),('txt',0,215,'túnel de vidro')],
        'Base na Lua':[('path',cratera,'#d63b3b',14),('txt',-120,-40,'cratera')],
        'Pinball':[('dot',-60,130,14,'#d63b3b'),('dot',40,130,14,'#d63b3b'),('dot',60,-60,14,'#d63b3b')]}
    svg(out+'/planta.svg','',[(n,f'volta de {t:.0f} m, ~{l:.0f} s',P,Y,True,w,ex[n]) for n,(P,Y,t,l,w) in M.items()])
    xyz=lambda n:[(p[0],y,p[1]) for p,y in zip(*M[n][:2])]
    cs(out+'/NovosTrackData.cs',[('SaoPaulo',xyz('São Paulo')),('SaoPauloGaleria',galeria[1:-1]),('SaoPauloMinhocao',minhocao[1:-1]),('SaoPauloTunel',tunel[1:-1]),('Riviera',xyz('Riviera')),('Atlantida',xyz('Atlântida')),('Lua',xyz('Base na Lua')),('LuaCratera',cratera[1:-1]),('Pinball',xyz('Pinball'))])
    f=out+'/NovosTrackData.cs';c=open(f,encoding='utf-8').read().replace('ProposalTrackData','NovosTrackData').replace('mapas de proposta','cinco mapas novos').replace('tracks.py','tracks5.py');open(f,'w',encoding='utf-8').write(c)
