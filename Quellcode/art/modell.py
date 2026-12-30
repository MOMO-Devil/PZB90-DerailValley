# Erzeugt pzb.mesh. Unity-Koordinaten in Metern: x rechts, y oben, Front zeigt nach -z. Ursprung = Mitte.
import math, struct, sys
sys.path.insert(0,'.')
from texturen import W,H,LX,LY,LW,LH,TX,TY,KX,KY,UY,SX,SY
Z0,Z1=-30.0,30.0             # ganze Tiefe 60 mm inkl. Hebel
FRONT=4.0                    # Ebene der Frontplatte
RUHE=26.0                    # Hebelwinkel in Ruhe: Spitze nach oben
parts=[]
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def norm(a): l=math.sqrt(sum(x*x for x in a)) or 1; return tuple(x/l for x in a)
class Teil:
    def __init__(s,name,stoff,ort=(0,0,0)): s.name,s.stoff,s.ort=name,stoff,ort; s.v=[];s.t=[]; parts.append(s)
    def tri(s,p,n,uv=((0,0),)*3):
        g=cross(sub(p[1],p[0]),sub(p[2],p[0])); d=sum(a*b for a,b in zip(g,tuple(sum(q[i] for q in n) for i in range(3))))
        if sum(x*x for x in g)<1e-12: return
        o=(0,1,2) if d>0 else (0,2,1); b=len(s.v)
        for k in o: s.v.append((p[k],norm(n[k]),uv[k])); 
        s.t+=[b,b+1,b+2]
def rrect(w,h,r,seg=6):
    pts=[]
    for cx,cy,a0 in((w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)):
        for i in range(seg+1):
            a=math.radians(a0+90*i/seg); pts.append((cx+r*math.cos(a),cy+r*math.sin(a),math.cos(a),math.sin(a)))
    return pts
def kreis(r,seg=40): return [(r*math.cos(2*math.pi*i/seg),r*math.sin(2*math.pi*i/seg),math.cos(2*math.pi*i/seg),math.sin(2*math.pi*i/seg)) for i in range(seg)]
def mantel(t,ringe):
    # ringe: [(punkte, z, (radial, axial))] mit geglaetteten Normalen; doppelte Ringe erzeugen harte Kanten
    for (a,za,na),(b,zb,nb) in zip(ringe,ringe[1:]):
        n=len(a)
        for i in range(n):
            j=(i+1)%n
            P=[(a[i][0],a[i][1],za),(a[j][0],a[j][1],za),(b[i][0],b[i][1],zb),(b[j][0],b[j][1],zb)]
            N=[(q[2]*m[0],q[3]*m[0],m[1]) for q,m in((a[i],na),(a[j],na),(b[i],nb),(b[j],nb))]
            t.tri([P[0],P[1],P[2]],[N[0],N[1],N[2]]); t.tri([P[1],P[3],P[2]],[N[1],N[3],N[2]])
def deckel(t,p,z,n,uv=None,wolb=0):
    m=(0,0,z-wolb); nm=(0,0,n)
    f=uv or (lambda x,y:(0,0))
    for i in range(len(p)):
        a,b=p[i],p[(i+1)%len(p)]
        k=.35 if wolb else 0
        t.tri([m,(a[0],a[1],z),(b[0],b[1],z)],[nm,(a[2]*k,a[3]*k,n),(b[2]*k,b[3]*k,n)],[f(0,0),f(a[0],a[1]),f(b[0],b[1])])
# Gehaeuse mit Fase
g=Teil('Gehaeuse','gehaeuse'); r=7; f=2.0
aus=rrect(W,H,r); inn=rrect(W-2*f,H-2*f,r-f)
ka=Teil('Kante','kante'); mantel(ka,[(inn,FRONT,(.4,-1)),(aus,FRONT+f,(1,-.4))]); ka.v=[(q,n,((q[0]+q[1])/60,(q[2]-FRONT)/f)) for q,n,_ in ka.v]
D0,D1=23.0,24.6; ein=rrect(W-1.6,H-1.6,r-.8)      # Trennfuge mit Gummidichtung
mantel(g,[(aus,FRONT+f,(1,0)),(aus,D0,(1,0))]); mantel(g,[(aus,D0,(0,1)),(ein,D0,(0,1))]); mantel(g,[(ein,D1,(0,-1)),(aus,D1,(0,-1))])
gu=Teil('Dichtung','gummi'); mantel(gu,[(ein,D0,(1,0)),(ein,D1,(1,0))])
mantel(g,[(aus,D1,(1,0)),(aus,Z1-1,(1,0))]); mantel(g,[(aus,Z1-1,(1,.4)),(rrect(W-2,H-2,r-1),Z1,(.4,1))]); deckel(g,rrect(W-2,H-2,r-1),Z1,1)
def kasten(q,n):   # Lackmuster ohne Verzerrung: von der Seite projiziert, 40 mm je Kachel
    a=[abs(x) for x in n]; k=a.index(max(a)); u,v=((q[2],q[1]),(q[0],q[2]),(q[0],q[1]))[k]; return (u/40,v/40)
g.v=[(q,n,kasten(q,n)) for q,n,_ in g.v]
p=Teil('Front','front'); deckel(p,inn,FRONT,-1,lambda x,y:((x+W/2)/W,(y+H/2)/H))
# Leuchtmelder
for i in range(6):
    l=Teil('Lampe%d'%i,'lampe',(LX[i%3],LY[i//3],FRONT))
    c0,r0=i%3,i//3; uv=lambda x,y,c0=c0,r0=r0:((c0+.5+x/LW)/3,1-(r0+.5-y/LH)/2)
    a=rrect(LW,LH,2.2,5); b=rrect(LW-2.4,LH-2.4,1.4,5)
    mantel(l,[(a,0,(1,0)),(a,-1.2,(1,0))]); 
    # Fase mit Texturfarbe vom Rand
    n=len(a)
    for k in range(n):
        j=(k+1)%n; P=[(a[k][0],a[k][1],-1.2),(a[j][0],a[j][1],-1.2),(b[k][0],b[k][1],-2.2),(b[j][0],b[j][1],-2.2)]
        N=[(q[2]*.7,q[3]*.7,-.7) for q in(a[k],a[j],b[k],b[j])]; U=[uv(q[0]*.97,q[1]*.94) for q in P]
        l.tri([P[0],P[1],P[2]],[N[0],N[1],N[2]],[U[0],U[1],U[2]]); l.tri([P[1],P[3],P[2]],[N[1],N[3],N[2]],[U[1],U[3],U[2]])
    deckel(l,b,-2.2,-1,uv)
    # Mantel braucht ebenfalls gueltige UV: dunkler Rand der eigenen Zelle
    l.v=[(q,nn,uv(LW/2*.98,LH/2*.95) if u==(0,0) else u) for q,nn,u in l.v]
G=1.65   # Hebelgroesse
# Federhebel: Schlitzblech, Stiel und Griff. Stiel und Griff haengen am Drehpunkt "Hebel<Name>".
def kegel(t,r0,z0,r1,z1,n=20): mantel(t,[(kreis(r0,n),z0,(1,0)),(kreis(r1,n),z1,(1,0))])
for x,name,stoff in zip(TX,('Befehl','Frei','Wachsam'),('weiss','schwarz','gelb')):
    k=Teil('Blech'+name,'metall',(x,TY,FRONT)); a,b,c=rrect(26,37,3.6),rrect(24.4,35.4,2.8),rrect(10.5,29,5.1)
    mantel(k,[(a,0,(1,0)),(a,-.8,(1,0))]); mantel(k,[(a,-.8,(1,-.6)),(b,-1.6,(.4,-1))]); mantel(k,[(b,-1.6,(0,-1)),(c,-1.6,(0,-1))]); mantel(k,[(c,-1.6,(-1,0)),(c,-.1,(-1,0))])
    d=Teil('Schlitz'+name,'schwarz',(x,TY,FRONT)); deckel(d,c,-.1,-1)
    st=Teil('Hebel'+name+'/Stiel','metall',(x,TY,FRONT)); kegel(st,3.6,1.6,3.0,-18)
    h=Teil('Hebel'+name+'/Griff',stoff,(x,TY,FRONT))
    profil=[(G*u,G*v) for u,v in((1.85,-7.6),(2.9,-8.2),(3.4,-10),(4.1,-15.0),(4.3,-17.3),(3.9,-18.9),(2.6,-19.9),(1.2,-20.2))]
    for q,(p0,p1) in enumerate(zip(profil,profil[1:])):
        def na(i):
            u,v=profil[max(0,i-1)],profil[min(len(profil)-1,i+1)]; dr,dz=v[0]-u[0],v[1]-u[1]; l=math.hypot(dr,dz); return (-dz/l,dr/l)
        mantel(h,[(kreis(p0[0],24),p0[1],na(q)),(kreis(p1[0],24),p1[1],na(q+1))])
    deckel(h,kreis(G*1.2,24),-20.2*G,-1)
# Schrauben, Zugartschalter, Umschalter Stimme/Ton
def quad(t,x0,y0,x1,y1,z,w=0,uv=((0,0),(1,0),(1,1),(0,1))):
    c,k=math.cos(w),math.sin(w); P=[(x*c-y*k,x*k+y*c,z) for x,y in((x0,y0),(x1,y0),(x1,y1),(x0,y1))]; n=(0,0,-1)
    t.tri([P[0],P[1],P[2]],[n]*3,[uv[0],uv[1],uv[2]]); t.tri([P[0],P[2],P[3]],[n]*3,[uv[0],uv[2],uv[3]])
def schraube(name,x,y,z,r,w,h=1.0):
    t=Teil('Schraube'+name,'metall',(x,y,z)); mantel(t,[(kreis(r,20),0,(1,0)),(kreis(r,20),-h*.45,(1,0))]); mantel(t,[(kreis(r,20),-h*.45,(1,-.3)),(kreis(r*.72,20),-h,(.35,-1))]); deckel(t,kreis(r*.72,20),-h,-1)
    q=Teil('Schlitz'+name,'schwarz',(x,y,z)); quad(q,-r*.8,-r*.13,r*.8,r*.13,-h-.03,w)
for i,(x,y) in enumerate(((-SX,SY),(SX,SY),(-SX,-SY),(SX,-SY))): schraube('Ecke%d'%i,x,y,FRONT,3.1,(.5,-.35,1.2,.1)[i],1.5)
for i,x in enumerate(TX):
    for j,y in enumerate((16.5,-16.5)): schraube('Blech%d%d'%(i,j),x,TY+y,FRONT-1.6,1.25,.7*i+1.9*j,.6)
def rund(t,profil,n=32):   # Drehkoerper aus (Radius, z) mit weichen Normalen, nach vorn = -z
    for q in range(len(profil)-1):
        def na(i):
            u,v=profil[max(0,i-1)],profil[min(len(profil)-1,i+1)]; dr,dz=v[0]-u[0],v[1]-u[1]; l=math.hypot(dr,dz) or 1; return (-dz/l,dr/l)
        mantel(t,[(kreis(profil[q][0],n),profil[q][1],na(q)),(kreis(profil[q+1][0],n),profil[q+1][1],na(q+1))])
    deckel(t,kreis(profil[-1][0],n),profil[-1][1],-1)
k=Teil('Zugart/Teller','schwarz',(KX,KY,FRONT)); rund(k,[(11.4,-.3),(11.4,-2.6),(11.0,-3.2),(10.0,-3.4)])
k=Teil('Zugart/Griff','schwarz',(KX,KY,FRONT)); a,b=rrect(7.0,16.4,3.2),rrect(5.4,14.8,2.5); mantel(k,[(a,-3.3,(1,0)),(a,-10.6,(1,0))]); mantel(k,[(a,-10.6,(1,-.4)),(b,-11.6,(.4,-1))]); deckel(k,b,-11.6,-1)
k=Teil('Zugart/Strich','weiss',(KX,KY,FRONT)); quad(k,-.6,1.0,.6,7.0,-11.65); quad(k,-.6,8.5,.6,10.9,-3.43)
m=Teil('Mutter','metall',(KX,UY,FRONT)); s6=[(5.6*math.cos(math.pi/3*i+.3),5.6*math.sin(math.pi/3*i+.3)) for i in range(6)]
for i in range(6):
    (x0,y0),(x1,y1)=s6[i],s6[(i+1)%6]; n=((x0+x1)/2,(y0+y1)/2,0); m.tri([(x0,y0,0),(x1,y1,0),(x0,y0,-2)],[n]*3); m.tri([(x1,y1,0),(x1,y1,-2),(x0,y0,-2)],[n]*3); m.tri([(0,0,-2),(x0,y0,-2),(x1,y1,-2)],[(0,0,-1)]*3)
rund(m,[(3.6,-2),(3.6,-4.4),(3.0,-4.9)],24)
u=Teil('Umschalter/Griff','metall',(KX,UY,FRONT)); rund(u,[(1.5,-3),(1.7,-8),(2.4,-14),(2.5,-15.6),(2.0,-16.7),(1.0,-17.2)],20)
# Seitlich angebaut: vor der eigenen Front (-z) gezeichnet, dann nach rechts oder links gedreht
def seite(t,rechts):
    d=(lambda q:(-q[2],q[1],q[0])) if rechts else (lambda q:(q[2],q[1],-q[0])); t.v=[(d(q),d(n),u) for q,n,u in t.v]
ZS=14.4; BY=-20.0
for t in(k:=Teil('Kragen','metall',(W/2,BY,ZS)),): mantel(t,[(kreis(8.2,36),0,(1,0)),(kreis(8.2,36),-2.0,(1,0))]); mantel(t,[(kreis(8.2,36),-2.0,(.8,-.6)),(kreis(7.4,36),-2.8,(.3,-1))]); mantel(t,[(kreis(7.4,36),-2.8,(0,-1)),(kreis(6.6,36),-2.8,(0,-1))]); mantel(t,[(kreis(6.6,36),-2.8,(-1,0)),(kreis(6.6,36),-.05,(-1,0))]); seite(t,True)
t=Teil('Kragenboden','schwarz',(W/2,BY,ZS)); deckel(t,kreis(6.6,36),-.05,-1); seite(t,True)
t=Teil('Schalter/Kappe','rot',(W/2,BY,ZS)); rund(t,[(6.2,-.02),(6.2,-3.4),(5.9,-4.2),(5.0,-4.7),(3.0,-5.0),(1.0,-5.1)],36); seite(t,True)
def plakette(name,y,w,h,u0,rechts):
    t=Teil(name,'schild',((W/2 if rechts else -W/2),y,ZS)); a=rrect(w,h,1.0,4); uv=lambda x,yy:(u0+.5*(x/w+.5),yy/h+.5); mantel(t,[(a,0,(1,0)),(a,-.5,(1,0))]); t.v=[(q,n,uv(q[0]*.97,q[1]*.97)) for q,n,_ in t.v]; deckel(t,a,-.5,-1,uv); seite(t,rechts)
plakette('SchildEinAus',0.5,16,16,0,True); plakette('Typenschild',10,16,16,.5,False)
def gedreht(q,name):
    if name.startswith('Zugart'):   # Ruhelage Automatik
        a=math.radians(60); return (q[0]*math.cos(a)-q[1]*math.sin(a),q[0]*math.sin(a)+q[1]*math.cos(a),q[2])
    if not name.startswith('Hebel'): return q
    a=math.radians(RUHE); return (q[0],q[1]*math.cos(a)-q[2]*math.sin(a),q[1]*math.sin(a)+q[2]*math.cos(a))
S=.001
def schreiben(pfad):
    with open(pfad,'wb') as o:
        o.write(struct.pack('<I',0x31425A50)); o.write(struct.pack('<3f',W*S,H*S,(Z1-Z0)*S))
        z0=FRONT; o.write(struct.pack('<3f',0,0,(z0+Z1)/2*S)); o.write(struct.pack('<3f',W*S,H*S,(Z1-z0)*S)); o.write(struct.pack('<f',RUHE)); o.write(struct.pack('<I',len(parts)))
        for t in parts:
            for s in(t.name,t.stoff): b=s.encode(); o.write(bytes([len(b)])+b)
            o.write(struct.pack('<3f',*(c*S for c in t.ort))); o.write(struct.pack('<I',len(t.v)))
            for q,n,u in t.v: o.write(struct.pack('<8f',*(c*S for c in q),*n,*u))
            o.write(struct.pack('<I',len(t.t))); o.write(struct.pack('<%dH'%len(t.t),*t.t))
if __name__=='__main__':
    schreiben('/home/claude/pzb/daten/pzb.mesh'); print(sum(len(t.t)//3 for t in parts),'Dreiecke', max(len(t.v) for t in parts))
    lo=[min(gedreht(q,t.name)[i]+t.ort[i] for t in parts for q,_,_ in t.v) for i in range(3)]; hi=[max(gedreht(q,t.name)[i]+t.ort[i] for t in parts for q,_,_ in t.v) for i in range(3)]; print(lo,hi)
