# blender -b --factory-startup -P shot.py -- out.png cols az el name...   (fast look at many models at once, EEVEE)
import bpy,sys,os,math,re
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bsm import read
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; out=a[0]; cols=int(a[1]); az=float(a[2]); el=float(a[3]); names=a[4:]
R='$HOME/Sites/down-by-friday/models/out/'
LAY=dict(brick_red=(0x9A4A38,.88,0),timber_raw=(0xB08A5C,.78,0),timber_varnish=(0x7A4A26,.35,0),concrete=(0xA9A69E,.9,0),steel_rust=(0x8A4A26,.9,.15),steel_bare=(0xB8B9BB,.34,1),iron_cast=(0x55524F,.6,.6),brass=(0xC99A4A,.3,1),slate=(0x59616B,.6,0),tile_clay=(0xB0603C,.75,0),stone=(0xC2B69C,.85,0),marble=(0xE8E4DC,.18,0),earth=(0x6E5238,.95,0),foliage=(0x6B8A3C,.7,0),enamel=(0xFFFFFF,.16,0),glass=(0xFFFFFF,.08,0),steel_paint=(0xFFFFFF,.42,0),leather=(0xFFFFFF,.5,0))
lin=lambda c:tuple(((x/255)/12.92 if x/255<.04045 else ((x/255+.055)/1.055)**2.4) for x in ((c>>16)&255,(c>>8)&255,c&255))
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
for e in ('BLENDER_EEVEE_NEXT','BLENDER_EEVEE'):
    try: sc.render.engine=e; break
    except Exception: pass
mats={}
def mat(name):
    if name in mats: return mats[name]
    l,_,r=name.partition('#'); tint=int(r[:6] or 'FFFFFF',16); glow=float(r[7:]) if '+' in r else 0
    base,rough,metal=LAY.get(l,(0xFFFFFF,.8,0)); b=lin(base); t=lin(tint); col=[b[i]*t[i] for i in range(3)]
    m=bpy.data.materials.new(name); m.use_nodes=True; n=m.node_tree.nodes; L=m.node_tree.links; p=n['Principled BSDF']; p.inputs['Roughness'].default_value=rough; p.inputs['Metallic'].default_value=metal
    at=n.new('ShaderNodeVertexColor'); at.layer_name='dye'; mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.inputs[6].default_value=(*col,1); L.new(at.outputs['Alpha'],mx.inputs[0]); L.new(at.outputs['Color'],mx.inputs[7]); L.new(mx.outputs[2],p.inputs['Base Color'])
    m.use_backface_culling=True
    if glow: L.new(mx.outputs[2],p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value=min(glow,3)*0.6
    mats[name]=m; return m
W=2.6; H=2.4; rows=(len(names)+cols-1)//cols
for i,n in enumerate(names):
    if not os.path.exists(R+n+'.bsm'): continue
    ps=read(R+n+'.bsm'); P=[v for q in ps for v in q[2]]; lo=[min(v[k] for v in P) for k in range(3)]; hi=[max(v[k] for v in P) for k in range(3)]; s=min(2.1/(hi[0]-lo[0]+.35*(hi[2]-lo[2])),1.9/(hi[1]-lo[1]+.2*(hi[2]-lo[2]))); cx,cy,cz=[(lo[k]+hi[k])/2 for k in range(3)]
    e=bpy.data.objects.new(n,None); sc.collection.objects.link(e); c=i%cols; r=i//cols; e.location=(c*W,0,-r*H); e.rotation_euler=(math.radians(el),0,math.radians(-az)); e.rotation_mode='ZXY'; e.scale=(s,)*3
    for (node,mt,vs,ix) in ps:
        me=bpy.data.meshes.new(n); me.from_pydata([(v[0]-cx,-(v[2]-cz),v[1]-cy) for v in vs],[],[ix[k:k+3] for k in range(0,len(ix),3)]); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.normals_split_custom_set_from_vertices([(v[3],-v[5],v[4]) for v in vs])
        d=me.color_attributes.new('dye','FLOAT_COLOR','POINT'); d.data.foreach_set('color',[x for v in vs for x in (*lin(v[6]&0xFFFFFF),(v[6]>>24)/255)]); me.materials.append(mat(mt)); o=bpy.data.objects.new(n,me); o.parent=e; sc.collection.objects.link(o)
    tx=bpy.data.curves.new(n,'FONT'); tx.body=n+'  %d'%sum(len(q[3])//3 for q in ps); tx.size=.14; tx.align_x='CENTER'; to=bpy.data.objects.new('t',tx); to.location=(c*W,-1.2,-r*H-1.1); to.rotation_euler=(math.pi/2,0,0); sc.collection.objects.link(to)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.32,.36,.42,1); w.node_tree.nodes['Background'].inputs[1].default_value=.8
def sun(rx,rz,en,col):
    l=bpy.data.lights.new('s','SUN'); l.energy=en; l.color=col; l.angle=.1; o=bpy.data.objects.new('s',l); o.rotation_euler=(math.radians(rx),0,math.radians(rz)); sc.collection.objects.link(o)
sun(50,-35,3.6,(1,.86,.68)); sun(60,130,1.4,(.6,.75,1))
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co; co.location=((cols-1)*W/2,-20,-(rows-1)*H/2); co.rotation_euler=(math.pi/2,0,0); cam.ortho_scale=max(cols*W,rows*H); cam.clip_end=100
px=int(os.environ.get('PX','440')); sc.render.resolution_x=cols*px; sc.render.resolution_y=int(rows*px*H/W); sc.render.filepath=out; sc.view_settings.view_transform='AgX'; sc.render.image_settings.file_format='PNG'
try: sc.eevee.taa_render_samples=16
except Exception: pass
bpy.ops.render.render(write_still=True)
