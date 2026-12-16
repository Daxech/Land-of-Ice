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
 bpy.ops.export_scene.fbx(filepath=str(root/'Assets'/'Frost'/'Resources'/'Gather'/(name+'.fbx')),use_selection=True,bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL')
 ob.location=(x,y,0)
begin()
rod((-.65,-.13,.09),(.03,.02,.08),.096,.076,'Bark','Straw')
rod((-.01,.01,.08),(.59,-.085,.09),.08,.054,'Wood','Straw')
rod((-.23,-.03,.095),(.21,.32,.115),.065,.044,'Wood','Straw')
rod((.14,.26,.115),(.4,.26,.135),.043,.028,'Bark','Straw')
rod((.28,-.04,.09),(.43,-.26,.08),.051,.026,'Bark','Straw')
save('Twig',0,0)
begin()
for x,y,w in [(-.08,.05,.33),(.25,-.11,.185),(-.28,-.18,.13)]:
 loft([(x,y,-.035,w*.85,w*.72,0),(x,y,.31*w,w,w*.87,.012),(x+.035,y,.75*w,w*.63,w*.55,.018)],['Slate','Granite'],7,.14,.12,r(0,6))
save('Pebble',1.7,0)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Gather.blend'))
