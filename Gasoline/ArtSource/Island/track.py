# Tracado da Ilha do Vulcao: resolve a reta do pier para fechar a volta em z=0 e desenha a previa (PNG sem dependencias).
import math,sys,zlib,struct
SEG=[('st',130,'largada'),('arc',50,95,'concha'),('arc',62,-65,'selva'),('arc',55,95,'selva'),('arc',62,-60,'selva'),('st',24,'subida'),
  ('arc',88,165,'vulcao'),('st',165,'salto'),
  ('arc',36,-150,'grampo1'),('st',40,'ligacao'),('arc',34,165,'grampo2'),
  ('st','b','praia2'),('arc',75,42,'pier'),('arc',75,-42,'pier'),('st',30,'pier'),('arc',48,None,'final')]
def build(b,SEG=SEG):
    P=[];x,z,h=0.,0.,0.;s=0.
    for q in SEG:
        if q[0]=='st':
            L=b if q[1]=='b' else q[1];n=max(1,round(L/6))
            for i in range(n): x+=L/n*math.cos(h);z+=L/n*math.sin(h);s+=L/n;P.append((x,z,s,q[2]))
        else:
            d=q[2] if q[2] is not None else 360-math.degrees(h)
            R=q[1];n=max(2,round(abs(math.radians(d))*R/6));e=math.radians(d)/n
            for i in range(n):
                c=2*R*math.sin(abs(e)/2);x+=c*math.cos(h+e/2);z+=c*math.sin(h+e/2);h+=e;s+=R*abs(e);P.append((x,z,s,q[3]))
    return P
def solve(SEG=SEG):
    f=lambda b:build(b,SEG)[-1][1]
    z0=f(60);z1=f(120);return 60+(0-z0)*60/(z1-z0)
def png(fn,P,W=900,r=13.5):
    x0=min(p[0] for p in P)-50;x1=max(p[0] for p in P)+50;y0=min(p[1] for p in P)-50;y1=max(p[1] for p in P)+50
    k=W/max(x1-x0,y1-y0);w=int((x1-x0)*k);h=int((y1-y0)*k);b=bytearray(b'\xff'*(w*h*3));T=[]
    pal=[(230,80,60),(60,140,230),(60,180,90),(240,170,40),(160,80,220),(30,190,190),(240,110,180),(120,120,60),(90,90,90),(200,140,90),(100,60,160),(20,110,90)]
    for X in range(int(x0//50)*50,int(x1),50):
        i=int((X-x0)*k)
        if 0<=i<w:
            for j in range(h):b[(j*w+i)*3:(j*w+i)*3+3]=bytes((120,120,120) if X==0 else (215,215,215))
    for Y in range(int(y0//50)*50,int(y1),50):
        j=h-1-int((Y-y0)*k)
        if 0<=j<h:
            for i in range(w):b[(j*w+i)*3:(j*w+i)*3+3]=bytes((120,120,120) if Y==0 else (215,215,215))
    for p in P:
        if p[3] not in T:T.append(p[3])
        c=pal[T.index(p[3])%12];cx=(p[0]-x0)*k;cy=h-1-(p[1]-y0)*k;q=int(r*k)
        for dy in range(-q,q+1):
            for dx in range(-q,q+1):
                if dx*dx+dy*dy<=q*q:
                    i=int(cx+dx);j=int(cy+dy)
                    if 0<=i<w and 0<=j<h:b[(j*w+i)*3:(j*w+i)*3+3]=bytes(c)
    raw=b''.join(b'\0'+bytes(b[j*w*3:(j+1)*w*3]) for j in range(h))
    ch=lambda t,d:struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(fn,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+ch(b'IDAT',zlib.compress(raw))+ch(b'IEND',b''))
def near(P):
    m=(9e9,)
    for i in range(len(P)):
        for j in range(i+1,len(P)):
            d=min(P[j][2]-P[i][2],P[-1][2]-P[j][2]+P[i][2])
            if d>75:
                e=math.dist(P[i][:2],P[j][:2])
                if e<m[0]:m=(e,P[i][3],P[j][3],P[i][:2],P[j][:2])
    return m
def smooth(u):
    u=max(0,min(1,u));return u*u*(3-2*u)
def lerp(a,b,u):return a+(b-a)*u
def heights(P,mark):
    """Altura por distancia percorrida: sobe em volta do vulcao, rampa curta (sem fundo fatal) e desce nos grampos."""
    v0=mark['subida'];j=mark['salto'];lip=j+54
    out=[]
    for x,z,s,t in P:
        if s<v0:y=2.2*math.sin(math.pi*max(0,min(1,(s-mark['selva'])/(v0-mark['selva']))))**2
        elif s<j:y=13*smooth((s-v0)/(j-v0))
        elif s<=lip:
            u=max(0,(s-(lip-28))/28);y=13+4.6*u*u          # lancamento: ~18 graus na ponta
        else:
            d=s-lip;y=17.6-7.2*smooth(d/26)-7.4*smooth((d-34)/(mark['pier']-lip-34))
            y=max(y,1.2 if s<mark['final'] else 0)
        if s>=mark['pier']:y=3-1.0*smooth((s-mark['pier'])/60)
        if s>=mark['final']:y=2*(1-smooth((s-mark['final'])/70))
        out.append(y)
    return out,lip
if __name__=='__main__':
    b=solve();P=build(b)
    x=P[-1][0];n=max(1,round(-x/6));s0=P[-1][2]
    P+=[(x*(1-i/n),0,s0-x*i/n,'chegada') for i in range(1,n+1)]
    mark={}
    for p in P:mark.setdefault(p[3],p[2]-6)
    Y,lip=heights(P,mark)
    print('reta',b,'total',P[-1][2],'perto',near(P))
    for k,v in mark.items():print(k,round(v,1))
    for a,c in zip(range(len(P)),P):
        if a and abs(Y[a]-Y[a-1])>1.2:print('  inclinacao',round(c[2]),c[3],round(Y[a],2),round(Y[a]-Y[a-1],2))
    png(sys.argv[1],P)
    pts=[(0,0,0,'largada')]+[(p[0],y,p[1],p[3]) for p,y in zip(P,Y)][:-1]
    with open(sys.argv[2],'w',encoding='utf-8',newline='\n') as f:
        f.write('using UnityEngine;\n\nnamespace Gasoline.EditorTools\n{\n    /// <summary>Traçado da Ilha do Vulcão. Gerado por ArtSource/Island/track.py: ajuste lá e gere de novo.</summary>\n    public static class IslandTrackData\n    {\n')
        f.write('        /// <summary>Metros da largada até o começo de cada trecho.</summary>\n')
        for k,v in mark.items():f.write('        public const float S_%s = %.1ff;\n'%(k,max(0,v)))
        f.write('        public const float S_labio = %.1ff;\n        public const float Total = %.1ff;\n\n        public static readonly Vector3[] Points =\n        {\n'%(lip,P[-1][2]))
        last=None
        for x,y,z,t in pts:
            if t!=last:f.write('            // %s\n'%t);last=t
            f.write('            new Vector3(%.2ff, %.2ff, %.2ff),\n'%(x,y,z))
        f.write('        };\n    }\n}\n')
