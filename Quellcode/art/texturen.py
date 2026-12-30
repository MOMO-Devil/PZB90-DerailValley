# Texturen und Toene. Masse in mm, Ursprung in Geraetemitte, im Bild y nach unten.
import cairocffi as cairo, cv2, math, struct, numpy as np
W,H=188.0,119.0; OX=-19.0; OUT='/home/claude/pzb/daten/'
F='Liberation Sans Narrow'
LAMPEN=[('55',),('70',),('85',),('Befehl','40'),('500','Hz'),('1000','Hz')]
FARBE=[(.16,.42,1)]*3+[(1,1,.95),(1,.10,.06),(1,.72,.02)]
LX=[OX-44,OX,OX+44]; LY=[31,9.5]; LW,LH=39,17.5
TX=LX; TY=-23.5
KX=71.0; KY=-24.0; GX,GY,GR=KX,30.5,12.5; UY=6.5       # Zugartknopf, Lautsprecher, Umschalter
SX,SY=W/2-6.5,H/2-6.5                                     # Schrauben
rng=np.random.default_rng(90)
def rr(c,x,y,w,h,r):
    c.new_sub_path(); c.arc(x+w-r,y+r,r,-math.pi/2,0); c.arc(x+w-r,y+h-r,r,0,math.pi/2); c.arc(x+r,y+h-r,r,math.pi/2,math.pi); c.arc(x+r,y+r,r,math.pi,1.5*math.pi); c.close_path()
def text(c,s,x,y,gr,col,bold=True):
    c.select_font_face(F,cairo.FONT_SLANT_NORMAL,cairo.FONT_WEIGHT_BOLD if bold else cairo.FONT_WEIGHT_NORMAL); c.set_font_size(gr)
    e=c.text_extents(s); c.move_to(x-e[2]/2-e[0],y); c.set_source_rgb(*col); c.show_text(s)
class Lage:
    """Zeichenflaeche in mm, liefert ein Feld 0..1 (BGR)."""
    def __init__(s,px,w,h,grund=(0,0,0)):
        s.px=(int(px),int(round(px*h/w))); s.s=cairo.ImageSurface(cairo.FORMAT_ARGB32,*s.px); s.c=cairo.Context(s.s); s.c.scale(s.px[0]/w,s.px[1]/h); s.c.translate(w/2,h/2); s.c.set_source_rgb(*grund); s.c.paint()
    def bild(s): return np.frombuffer(s.s.get_data(),np.uint8).reshape(s.px[1],s.s.get_stride()//4,4)[:,:s.px[0],:3].astype(np.float32)/255
def rauschen(h,w,g):   # weiches, kachelbares Rauschen mit Koernung g in Bildpunkten
    return norm1(cv2.GaussianBlur(np.tile(rng.normal(0,1,(h,w)).astype(np.float32),(3,3)),(0,0),g)[h:2*h,w:2*w])
def norm1(a): return (a-a.mean())/(a.std()+1e-9)
def relief(hoehe,pxmm,name):   # hoehe in mm -> Normalenkarte (y nach oben)
    dx=cv2.Sobel(hoehe,cv2.CV_32F,1,0,ksize=3,borderType=cv2.BORDER_WRAP if False else cv2.BORDER_REPLICATE)/8*pxmm; dy=cv2.Sobel(hoehe,cv2.CV_32F,0,1,ksize=3)/8*pxmm
    n=np.dstack([-dx,dy,np.ones_like(dx)]); n/=np.linalg.norm(n,axis=2,keepdims=True); speichern(name,(n*.5+.5)[...,::-1])
def speichern(name,bgr,alpha=None):
    b=np.clip(bgr*255+.5,0,255).astype(np.uint8)
    if alpha is not None: b=np.dstack([b,np.clip(alpha*255+.5,0,255).astype(np.uint8)])
    cv2.imwrite(OUT+name,b,[cv2.IMWRITE_PNG_COMPRESSION,9])
LACK=np.array([.232,.222,.212],np.float32)   # dunkelgrau, BGR
def lochraster(f):
    a=2.35
    for i in range(-8,9):
        for j in range(-8,9):
            x=(i+(j%2)*.5)*a; y=j*a*.866
            if x*x+y*y<(GR-1.3)**2: f(GX+x,-GY+y)
def front():
    PX=1536; z=PX/W; L=lambda g=(0,0,0): Lage(PX,W,H,g)
    # Farbe
    f=L(tuple(LACK[::-1])); c=f.c
    rr(c,OX-68,-44.5,136,46.5,3); c.set_source_rgb(.045,.047,.050); c.fill()
    for x,y in((x,y) for x in LX for y in LY):
        rr(c,x-LW/2-.9,-y-LH/2-.9,LW+1.8,LH+1.8,2.6); c.set_source_rgb(.018,.018,.02); c.fill()
    def schild(x,y,w,h,t,gr): rr(c,x-w/2,y-h/2,w,h,1.1); c.set_source_rgb(.03,.031,.034); c.fill(); rr(c,x-w/2+.55,y-h/2+.55,w-1.1,h-1.1,.7); c.set_source_rgb(.62,.63,.62); c.set_line_width(.22); c.stroke(); text(c,t,x,y+gr*.345,gr,(.90,.90,.86))
    SCH=[(OX,-52.6,36,8.6,'PZB 90',6.4)]+[(x,49.2,31,9.4,n,6.6) for x,n in zip(TX,('Befehl','Frei','Wachsam'))]+[(KX,49.2,25,9.4,'Zugart',6.6)]
    for s in SCH: schild(*s)
    text(c,'TON',KX-9.3,4.6,4.2,(.86,.87,.85)); text(c,'STIMME',KX+7.6,4.6,4.2,(.86,.87,.85))
    # Skala des Zugartschalters
    for w,t in zip((-60,-20,20,60),('A','O','M','U')):
        a=math.radians(w); s,k=math.sin(a),-math.cos(a); text(c,t,KX+16.2*s,-KY+16.2*k+1.9,5.6,(.90,.90,.86))
        c.move_to(KX+12.1*s,-KY+12.1*k); c.line_to(KX+13.4*s,-KY+13.4*k); c.set_line_width(.55); c.stroke()
    lochraster(lambda x,y:(c.new_path(),c.arc(x,y,.78,0,7),c.set_source_rgb(.008,.008,.009),c.fill()))
    farbe=f.bild().copy()
    # Hoehe in mm: Vertiefung der Leuchtmelder, erhabene Schilder, Gravur, Loecher
    h=L((.5,.5,.5)); c=h.c; g=lambda v:c.set_source_rgb(v,v,v)
    rr(c,OX-69.2,-45.7,138.4,48.9,4); g(.8); c.fill(); rr(c,OX-68,-44.5,136,46.5,3); g(.25); c.fill()
    for x,y,w,hh,t,gr in SCH: rr(c,x-w/2,y-hh/2,w,hh,1.1); g(.78); c.fill(); text(c,t,x,y+gr*.345,gr,(.62,)*3)
    lochraster(lambda x,y:(c.new_path(),c.arc(x,y,.85,0,7),g(0),c.fill()))
    rr(c,50.6,-43.5,.8,88,.4); g(.15); c.fill()
    c.new_path(); c.arc(GX,-GY,GR+.6,0,7); g(.72); c.set_line_width(1.1); c.stroke()
    hoehe=cv2.GaussianBlur(h.bild()[...,0],(0,0),.9)*1.1
    n1,n2=rauschen(f.px[1],f.px[0],1.5),rauschen(f.px[1],f.px[0],4)
    matt=(farbe.max(2)>.15)&(farbe.max(2)<.3); korn=np.where(matt,1,.25).astype(np.float32)
    # Kratzer
    k=L(); c=k.c
    for _ in range(95):
        x,y=rng.uniform(-W/2,W/2),rng.uniform(-H/2,H/2); a=rng.normal(.2,.9); l=rng.exponential(5)+1.5; v=rng.uniform(.25,1)
        c.new_path(); c.move_to(x,y); c.curve_to(x+l*.3*math.cos(a),y+l*.3*math.sin(a)+rng.normal(0,.4),x+l*.7*math.cos(a),y+l*.7*math.sin(a),x+l*math.cos(a),y+l*math.sin(a)); c.set_line_width(rng.uniform(.06,.17)); c.set_source_rgb(v,v,v); c.stroke()
    kratz=k.bild()[...,0]
    # Abgegriffen rund um die Bedienteile, Farbe an den Schrauben abgeplatzt
    b=L(); c=b.c
    for x,y,r in [(x,-TY,17) for x in TX]+[(KX,-KY,15),(KX,-UY,8)]: c.new_path(); c.arc(x,y,r,0,7); c.set_source_rgb(1,1,1); c.fill()
    griff=cv2.GaussianBlur(b.bild()[...,0],(0,0),3.2*z)
    s=L(); c=s.c
    for x in(-SX,SX):
        for y in(-SY,SY): c.new_path(); c.arc(x,y,3.6,0,7); c.set_source_rgb(1,1,1); c.fill()
    platz=((cv2.GaussianBlur(s.bild()[...,0],(0,0),.7*z)+.16*n2)>.62).astype(np.float32); platz=cv2.GaussianBlur(platz,(0,0),.8)
    # Schmutz in den Ecken: weiche Schatten
    a=L(); c=a.c
    rr(c,OX-69.5,-46,139,49.5,4); c.set_source_rgb(1,1,1); c.fill()
    for x in TX: rr(c,x-13.4,-TY-18.9,26.8,37.8,4); c.fill()
    c.new_path(); c.arc(KX,-KY,12,0,7); c.fill(); c.new_path(); c.arc(KX,-UY,6.4,0,7); c.fill()
    for x in(-SX,SX):
        for y in(-SY,SY): c.new_path(); c.arc(x,y,3.4,0,7); c.fill()
    for x,y,w,hh,t,gr in SCH: rr(c,x-w/2-.4,y-hh/2-.4,w+.8,hh+.8,1.4); c.fill()
    schatten=cv2.GaussianBlur(a.bild()[...,0],(0,0),1.5*z); rand=np.zeros(farbe.shape[:2],np.float32); cv2.rectangle(rand,(0,0),(rand.shape[1]-1,rand.shape[0]-1),1,int(1.6*z)); schatten=np.maximum(schatten,.8*cv2.GaussianBlur(rand,(0,0),1.6*z))
    out=farbe*(1+.035*korn*n1+.045*korn*n2)[...,None]*(1-.42*schatten*np.where(matt,1,0))[...,None]
    out+=(kratz*.17*korn)[...,None]+(griff*.018*korn)[...,None]
    out=out*(1-platz[...,None])+np.array([.47,.46,.45],np.float32)*platz[...,None]
    speichern('front.png',out)
    relief(hoehe+.010*korn*n1+.012*korn*n2-.03*kratz-.10*platz,z,'front_relief.png')
    glanz=np.where(matt,.40,.55)+.035*korn*n2+.13*griff*korn-.12*schatten*korn+.10*kratz
    loch=cv2.GaussianBlur((farbe.max(2)<.012).astype(np.float32),(0,0),.8); glanz=glanz*(1-loch)+.05*loch
    metall=np.clip(.85*platz+.25*kratz*korn,0,1); speichern('front_glanz.png',np.dstack([np.zeros_like(metall)]*2+[metall]),glanz*(1-.1*platz))
def lack():
    n=512; a,b=rauschen(n,n,1.6),rauschen(n,n,14); speichern('lack.png',LACK*(1+.03*a+.035*b)[...,None])
    h=.011*a+.02*rauschen(n,n,5); d=lambda ax:(np.roll(h,-1,ax)-np.roll(h,1,ax))/2*(n/40)
    m=np.dstack([-d(1),d(0),np.ones_like(h)]); m/=np.linalg.norm(m,axis=2,keepdims=True); speichern('lack_relief.png',(m*.5+.5)[...,::-1])
def kante():   # Fase: an der Kante ist der Lack stellenweise durchgescheuert
    w,h=1024,32; y=np.linspace(0,1,h,dtype=np.float32)[:,None]; r=.55*rauschen(h,w,9)+.35*rauschen(h,w,3); m=np.exp(-((y-.45)/.3)**2)*1.05+.5*r; m=np.clip((m-1.18)*4,0,1)*.8
    fb=LACK*(1.18+.05*rauschen(h,w,2))[...,None]; speichern('kante.png',fb*(1-m[...,None])+np.array([.56,.55,.54],np.float32)*m[...,None]); speichern('kante_glanz.png',np.dstack([np.zeros_like(m)]*2+[m*.85]),.42+.2*m)
def schild():   # links: Schild am Ausschaltknopf, rechts: Typenschild
    s=cairo.ImageSurface(cairo.FORMAT_ARGB32,1024,512); c=cairo.Context(s)
    c.save(); c.scale(512/20,512/20); c.translate(10,10); c.set_source_rgb(.60,.03,.025); c.paint(); rr(c,-9.3,-9.3,18.6,18.6,1); c.set_source_rgb(.95,.94,.92); c.set_line_width(.4); c.stroke()
    text(c,'PZB',0,-2.0,7.2,(.96,.95,.93)); text(c,'EIN / AUS',0,5.2,4.9,(.96,.95,.93)); c.restore()
    c.save(); c.translate(512,0); c.scale(512/20,512/20); c.translate(10,10); c.rectangle(-10,-10,20,20); c.clip(); c.set_source_rgb(.62,.62,.61); c.paint(); rr(c,-9.3,-9.3,18.6,18.6,1); c.set_source_rgb(.1,.1,.1); c.set_line_width(.25); c.stroke()
    text(c,'PZB 90',0,-4.4,4.6,(.08,.08,.08))
    for i,t in enumerate(('Bedienteil','Zugart O  M  U','24 V =    0,4 A','Nr. 0090')): text(c,t,0,-.6+i*2.9,2.5,(.1,.1,.1),i==0)
    c.restore(); a=np.frombuffer(s.get_data(),np.uint8).reshape(512,1024,4)[...,:3].astype(np.float32)/255; speichern('schild.png',a*(1+.03*rauschen(512,1024,2)+.03*rauschen(512,1024,20))[...,None])
def atlas(an):
    AW,AH=1536,768; s=cairo.ImageSurface(cairo.FORMAT_ARGB32,AW,AH); c=cairo.Context(s); c.set_source_rgb(0,0,0); c.paint()
    cw,ch=AW/3,AH/2
    for i,z in enumerate(LAMPEN):
        x0,y0=(i%3)*cw,(i//3)*ch; r,g,b=FARBE[i]
        c.save(); c.rectangle(x0,y0,cw,ch); c.clip(); c.translate(x0+cw/2,y0+ch/2); c.scale(cw/LW,ch/LH)
        if an:
            # zwei Gluehlampen hinter der Streuscheibe
            c.set_source_rgb(r*.50,g*.50,b*.50); c.paint()
            for x in(-9,9):
                p=cairo.RadialGradient(x,0,1,x,0,15); w=.10 if i!=3 else 0
                p.add_color_stop_rgba(0,min(1,r+w),min(1,g+w),min(1,b+w),.95); p.add_color_stop_rgba(.5,r*.86,g*.86,b*.86,.6); p.add_color_stop_rgba(1,r*.6,g*.6,b*.6,0); c.set_source(p); c.paint()
            t=(0,0,0)
        else:
            m=.12; gr=.045; p=cairo.LinearGradient(0,-LH/2,0,LH/2)
            for o,k in((0,1.35),(.5,1),(1,.75)): p.add_color_stop_rgb(o,(gr+m*r)*k,(gr+m*g)*k,(gr+m*b)*k)
            c.set_source(p); c.paint(); t=(.30,.31,.32)
        if len(z)==1: text(c,z[0],0,4.3,12.6,t)
        else: text(c,z[0],0,-.6,7.6,t); text(c,z[1],0,6.6,7.6,t)
        c.restore()
    a=np.frombuffer(s.get_data(),np.uint8).reshape(AH,AW,4)[...,:3].astype(np.float32)/255
    # feine Riffelung der Streuscheibe und dunkler Rand
    x=np.arange(AW,dtype=np.float32); y=np.arange(AH,dtype=np.float32)[:,None]; rif=1+.05*np.sin(2*np.pi*x/(cw/LW*.9)); dx=np.minimum(x%cw,cw-x%cw)/(cw/LW); dy=np.minimum(y%ch,ch-y%ch)/(ch/LH)
    speichern('lampen_an.png' if an else 'lampen_aus.png',a*rif[None,:,None]*np.clip(.45+np.minimum(dx,dy)/2.2,0,1)[...,None])
def wav(n,x,rate=44100):
    d=(np.clip(x,-1,1)*32000).astype('<i2').tobytes()
    open(OUT+n,'wb').write(b'RIFF'+struct.pack('<I',36+len(d))+b'WAVEfmt '+struct.pack('<IHHIIHH',16,1,1,rate,rate*2,2,16)+b'data'+struct.pack('<I',len(d))+d)
def toene():
    R=44100; t=np.arange(R)/R   # ganzzahlige Frequenzen: Schleife ohne Knacken
    h=sum(a*np.sin(2*np.pi*440*k*t+k) for k,a in((1,1),(2,.55),(3,.42),(4,.2),(5,.14)))
    wav('hupe.wav',.5*h/np.abs(h).max())
    n=int(.16*R); t=np.arange(n)/R; e=np.minimum(1,t/.004)*np.minimum(1,(t[-1]-t)/.03)
    n2=int(.05*R); k=np.arange(n2)/R; g=np.random.default_rng(3); wav('klick.wav',.45*(g.normal(0,.5,n2)*np.exp(-k*260)+np.sin(2*np.pi*1900*k)*np.exp(-k*170)+.7*np.sin(2*np.pi*620*k)*np.exp(-k*90)))
    wav('piep.wav',.5*np.sin(2*np.pi*1000*t)*e)
if __name__=='__main__': front(); lack(); kante(); schild(); atlas(0); atlas(1); toene()
