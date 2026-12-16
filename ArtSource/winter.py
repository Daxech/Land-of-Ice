import bpy, math, random, pathlib
from math import sin,cos,pi
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(123)
r=random.uniform
colors=dict(Bark='553939',Wood='ac7047',Pine='164348',Spruce='24615d',Needle='30756b',Snow='eefaff',Ice='b6d6ef',Slate='45506a',Stone='636e83',Granite='8592a3',Gold='de9b49',Straw='ffd380',Canvas='cf4928',Sun='ff8437',Door='421f29',Coal='322937',Flame='ffce47')
mats={}
for k,h in colors.items():
 m=bpy.data.materials.new(k)
 m.diffuse_color=[(int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
 mats[k]=m
def begin():
 global v,f,c
 v,f,c=[],[],[]
def face(ids,col):
 f.append(ids); c.append(col if isinstance(col,str) else col[0])
def loft(rows,palette,n=9,rough=.1,tilt=0,phase=0):
 shape=[r(1-rough,1+rough) for i in range(n)]
 for j,(x,y,z,rx,ry,wave) in enumerate(rows):
  a=len(v)
  for i,s in enumerate(shape):
   t=2*pi*i/n+phase
   dx=rx*cos(t)*s
   v.append((x+dx,y+ry*sin(t)*s,z+dx*tilt+wave*((i%2)*1.5-.75+r(-.32,.32))))
  if not j: face(list(reversed(range(a,a+n))),palette[0])
  else:
   for i in range(n):
    b=a+i; d=a+(i+1)%n
    col=palette[j-1]
    if type(col)==tuple: col=random.choice(col)
    face([b-n,d-n,d],col); face([b-n,d,b],col)
 face(list(range(a,a+n)),palette[-1] if isinstance(palette[-1],str) else palette[-1][0])
def rod(p,q,rad,end,col,cap=None):
 p,q=Vector(p),Vector(q)
 rot=(q-p).to_track_quat('Z','Y')
 a=len(v)
 loft([(0,0,0,rad,rad,0),(0,0,(q-p).length,end,end,0)],[col],7,0)
 if cap: c[-1]=c[-16]=cap
 for i in range(a,len(v)): v[i]=tuple(p+rot@Vector(v[i]))
def save(name,x,y):
 mesh=bpy.data.meshes.new(name); mesh.from_pydata(v,[],f); mesh.update()
 keys=list(dict.fromkeys(c))
 for k in keys: mesh.materials.append(mats[k])
 for poly,k in zip(mesh.polygons,c): poly.material_index=keys.index(k)
 ob=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(ob)
 bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active=ob
 bpy.ops.export_scene.fbx(filepath=str(root/'Assets'/'Frost'/'Models'/(name+'.fbx')),use_selection=True,bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL')
 ob.location=(x,y,0)
for k,name in enumerate(['Fir','Spire','Sapling']):
 begin()
 count=[4,5,3][k]; rad=[1.54,1.18,.88][k]; step=[.94,1.03,.68][k]
 rod((0,0,-.35),(0,0,count*step),rad*.143,.065,'Bark')
 for j in range(count):
  h=.55+step*j; w=rad*(1-.56*j/(count-1)); top=h+step*(2.08 if j<count-1 else 1.77)
  x,y=r(-.08,.08),r(-.08,.08)
  rows=[(0,0,h+.25,w*.35,w*.35,0),(0,0,h,w,w,.21),(x,y,h+.46*step,w*.76,w*.76,.12),(x,y,h+.27*step,w*.96,w*.96,.17),(x,y,h+.46*step,w*.9,w*.9,.14),(x,y,top,.035,.035,0)]
  loft(rows,['Pine',('Pine','Spruce','Needle'),'Ice','Snow','Snow'],14,.165,0,r(0,6))
 save(name,k*4,0)
for k,name in enumerate(['Crag','Boulder','Peak']):
 begin()
 H=[2.6,1.18,4.4][k]; w=[1.8,1.36,1.7][k]
 rows=[(0,0,-.52,1,.85,0),(0,0,.26,1,.84,.13),(.09,0,.77,.84,.74,.08),(.17,.05,.91,.69,.58,.04),(.17,.05,.92,.72,.61,.04),(.19,.05,1,.59,.51,.02)]
 loft([(x,y,z*H,a*w,b*w,d*H) for x,y,z,a,b,d in rows],[('Slate','Stone'),'Stone',('Granite','Stone'),'Ice','Snow'],[8,7,6][k],.23,.19,k)
 save(name,k*4,5)
begin()
for i in range(19):
 x,y=r(-.24,.24),r(-.21,.21); h=r(.21,.62)
 rod((x,y,-.09),(x*1.6+.1,y*1.5,h),.024,.005,random.choice(['Gold','Straw']))
save('Sedge',0,9)
begin()
for s in [-1,1]:
 a=len(v)
 v.extend([(0,-1.7,1.85),(1.6*s,-1.7,0),(1.6*s,1.6,0),(0,1.6,1.85),(.36*s,-1.72,1.43),(1.03*s,-1.72,0)])
 face([a,a+1,a+2,a+3][::s],'Canvas')
 face([a,a+4,a+5,a+1][::s],'Sun')
 face([a+3,a+2,a+1,a][::s],'Canvas')
 for t in [-1,1]:
  rod((1.63*s,t*1.69,-.1),(-.18*s,t*1.69,2.1),.061,.042,'Bark')
  rod((1.34*s,t*1.33,.32),(2.09*s,t*1.78,0),.018,.018,'Wood')
face([0,5,a+5],'Door'); face([3,a+2,2],'Canvas')
rod((0,-1.9,1.86),(0,1.9,1.86),.072,.072,'Wood')
save('Tent',5,10)
begin()
for i in range(10):
 t=i*pi/5; x,y=.79*cos(t),.79*sin(t)
 loft([(x,y,-.08,.28,.24,0),(x,y,.17,.27,.21,.03),(x,y,.28,.16,.13,.02)],['Slate','Stone'],6,.21)
 if i%2: rod((x*.8,y*.8,.08),(-x*.19,-y*.19,.42),.11,.1,'Coal','Wood')
 loft([(x*.31,y*.31,.18,.21,.21,0),(x*.31,y*.31,.47,.16,.16,0),(x*.23+.11,y*.26,r(.64,1.15),.012,.012,0)],['Sun','Flame'],5)
save('Hearth',10,10)
begin()
rod((0,0,-1.27),(0,0,1.27),.22,.21,'Bark','Wood')
save('Log',13,10)
bpy.ops.object.select_all(action='SELECT')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource'/'Winter.blend'))



