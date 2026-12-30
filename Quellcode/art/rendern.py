import bpy,struct,sys,math
from mathutils import Vector
D='/home/claude/pzb/daten/'; arg=sys.argv[sys.argv.index('--')+1:]; ziel,an,modus=arg[0],set(arg[1]),arg[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
f=open(D+'pzb.mesh','rb').read(); p=0
def rd(fmt):
    global p; r=struct.unpack_from('<'+fmt,f,p); p+=struct.calcsize('<'+fmt); return r
def st():
    global p; n=f[p]; p+=1; s=f[p:p+n].decode(); p+=n; return s
rd('I'); rd('9f'); ruhe,=rd('f'); n,=rd('I')
# weitere Angaben: zieh=<Hebel> zugart=<0..3> stimme=<0|1> aus=<0|1>
opt=dict(a.split('=') for a in arg[3:]); zieh=opt.get('zieh',''); zw=(-60,-20,20,60)[int(opt.get('zugart',1))]
F=dict(gehaeuse=(1,1,1,0,.62),kante=(1,1,1,0,.5),gummi=(.035,.035,.037,0,.85),rot=(.62,.035,.03,0,.4),schild=(1,1,1,0,.55),metall=(.55,.56,.58,.8,.4),gelb=(.90,.62,.05,0,.45),schwarz=(.05,.05,.055,0,.45),weiss=(.82,.82,.80,0,.45),front=(1,1,1,0,.7),lampe=(1,1,1,0,.3))
def lin(c): return c/12.92 if c<.04045 else ((c+.055)/1.055)**2.4
def mat(s,lit):
    m=bpy.data.materials.new(s); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; v=F[s]
    b.inputs['Base Color'].default_value=(*map(lin,v[:3]),1); b.inputs['Metallic'].default_value=v[3]; b.inputs['Roughness'].default_value=v[4]
    N,K=m.node_tree.nodes,m.node_tree.links.new
    def tex(n,roh=False,aus='Color'):
        t=N.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(D+n); t.image.colorspace_settings.name='Non-Color' if roh else 'sRGB'
        if roh: t.image.alpha_mode='CHANNEL_PACKED'
        return t.outputs[aus]
    if s in('front','kante','gehaeuse','schild'): K(tex(dict(gehaeuse='lack').get(s,s)+'.png'),b.inputs['Base Color'])
    if s in('front','gehaeuse'): q=N.new('ShaderNodeNormalMap'); K(tex(dict(gehaeuse='lack').get(s,s)+'_relief.png',True),q.inputs['Color']); K(q.outputs[0],b.inputs['Normal'])
    if s in('front','kante'):
        r=N.new('ShaderNodeSeparateColor'); K(tex(s+'_glanz.png',True),r.inputs[0]); K(r.outputs[0],b.inputs['Metallic'])
        i=N.new('ShaderNodeMath'); i.operation='SUBTRACT'; i.inputs[0].default_value=1; K(tex(s+'_glanz.png',True,'Alpha'),i.inputs[1]); K(i.outputs[0],b.inputs['Roughness'])
    if s=='lampe':
        m.node_tree.links.new(tex('lampen_aus.png'),b.inputs['Base Color'])
        if lit: m.node_tree.links.new(tex('lampen_an.png'),b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=1.6
    return m
for _ in range(n):
    name,s=st(),st(); o=rd('3f'); k,=rd('I'); V=[rd('8f') for _ in range(k)]; m,=rd('I'); T=rd('%dH'%m)
    w=math.radians(0 if not name.startswith('Hebel') else -ruhe if zieh and zieh in name else ruhe); cw,sw=math.cos(w),math.sin(w)
    dr=lambda q:(q[0],q[1]*cw-q[2]*sw,q[1]*sw+q[2]*cw)
    if name.startswith('Zugart'): a=math.radians(-zw); dr=lambda q,a=a:(q[0]*math.cos(a)-q[1]*math.sin(a),q[0]*math.sin(a)+q[1]*math.cos(a),q[2])
    if name.startswith('Umschalter'): a=math.radians(-24 if opt.get('stimme','1')=='1' else 24); dr=lambda q,a=a:(q[0]*math.cos(a)+q[2]*math.sin(a),q[1],-q[0]*math.sin(a)+q[2]*math.cos(a))
    if name.startswith('Schalter') and opt.get('aus')=='1': o=(o[0]+.0035,o[1],o[2])
    c=lambda q:(lambda d:((d[0]+o[0])*10,(d[2]+o[2])*10,(d[1]+o[1])*10))(dr(q))      # Unity (x,y,z) -> Blender (x,z,y)
    me=bpy.data.meshes.new(name); me.from_pydata([c(v) for v in V],[],[T[i:i+3][::-1] for i in range(0,m,3)])
    u=me.uv_layers.new(); 
    for l in me.loops: u.data[l.index].uv=V[l.vertex_index][6:8]
    for q in me.polygons: q.use_smooth=True
    me.use_auto_smooth=True; me.auto_smooth_angle=math.pi
    me.normals_split_custom_set_from_vertices([(lambda d:(d[0],d[2],d[1]))(dr(v[3:6])) for v in V])
    ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob)
    me.materials.append(mat(s,name.startswith('Lampe') and name[-1] in an))
sc=bpy.context.scene; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam
if modus=='seite': cam.location=(2.5,-2.2,.75); cam.data.lens=58
elif modus=='nah': cam.location=(1.0,-1.35,.35); cam.data.lens=70
elif modus=='symbol': cam.location=(1.45,-3.1,1.0); cam.data.lens=58
else: cam.location=(.75,-3.3,.65); cam.data.lens=60
cam.rotation_euler=(Vector((.55 if modus=='nah' else 0,0,-.03))-cam.location).to_track_quat('-Z','Y').to_euler()
for loc,e,sz in(((-2.5,-3,3),110,2),((3,-2,1),35,2),((0,2,3),60,2)):
    l=bpy.data.lights.new('l','AREA'); l.energy=e; l.size=sz; o=bpy.data.objects.new('l',l); o.location=loc; o.rotation_euler=(-Vector(loc)).to_track_quat('-Z','Y').to_euler(); sc.collection.objects.link(o)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.38,.42,1); w.node_tree.nodes['Background'].inputs[1].default_value=.5
sc.render.engine='CYCLES'; sc.cycles.samples=48; sc.cycles.use_denoising=False; sc.view_settings.view_transform='Standard'
sc.render.film_transparent=modus=='symbol'; sc.render.resolution_x,sc.render.resolution_y=(512,512) if modus=='symbol' else (1100,900)
sc.render.filepath=ziel; bpy.ops.render.render(write_still=True)
