import math
P=[];S=[]
x,z,h=-60.0,0.0,0.0
def st(L,tag):
    global x,z
    n=max(1,round(L/18));
    for i in range(n):
        x+=L/n*math.cos(h);z+=L/n*math.sin(h);P.append([x,z,L/n,tag])
def arc(R,deg,tag):
    global x,z,h
    n=max(2,round(abs(math.radians(deg))*R/16));d=math.radians(deg)/n
    for i in range(n):
        c=2*R*math.sin(abs(d)/2)
        x+=c*math.cos(h+d/2);z+=c*math.sin(h+d/2);h+=d;P.append([x,z,R*abs(d),tag])
P.append([x,z,0,'start'])
st(260,'avenida');arc(45,90,'cruzamento');st(105,'reta garagem');arc(32,450,'helice')
arc(110,-35,'expressa');arc(110,35,'expressa');st(60,'expressa')
arc(120,25,'expressa');arc(120,-25,'expressa')
arc(30,180,'touge1');st(50,'touge');
arc(28,-180,'touge2')
zrow=z;Rf=zrow/2
xf=-110;st(x-xf,'touge');arc(Rf,180,'touge3');st(-60-x,'chegada')
print('end',x,z,h/math.pi*180,'Rf',Rf)
P.pop()
s=0;
for p in P: s+=p[2];p.append(s)
tot=s+18
h0=[p for p in P if p[3]=='helice'];a,b=h0[0][4]-h0[0][2],h0[-1][4]
t0=[p for p in P if p[3].startswith('touge')];c,d=t0[0][4]-t0[0][2],t0[-1][4]-20
def ramp(u,e=.12):
    # slope trapezoidal
    if u<=0:return 0
    if u>=1:return 1
    k=1/(1-e)
    if u<e:return k*u*u/(2*e)
    if u>1-e:return 1-k*(1-u)**2/(2*e)
    return k*(u-e/2)
def Y(s): return 14*ramp((s-a)/(b-a)) - 14*ramp((s-c)/(d-c),.2)
last=None
for p in P:
    if p[3]!=last: print('                //',p[3]);last=p[3]
    print('                new Vector3(%7.1ff,%6.2ff,%7.1ff),'%(p[0],Y(p[4]),p[1]))
print('total',tot,'pts',len(P),a,b,c,d)
