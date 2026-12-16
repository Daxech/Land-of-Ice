import bpy, pathlib, math
from mathutils import Vector
from math import sin,cos,pi
root=pathlib.Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
mats={}
for item in 'Tunic:16556a Cloak:ad2524 Fold:761d26 Brass:ffc35a Leather:713c2d Boot:262139 Wool:283751 Fur:967157 Cream:e2be86 Skin:e59965 Iron:69798b Steel:a8bdc6 Beard:ad431a Braid:e37b2a'.split():
    name,h=item.split(':')
    m=bpy.data.materials.new(name)
    m.diffuse_color=[(int(h[i:i+2],16)/255)**2.2 for i in (0,2,4)]+[1]
    mats[name]=m
def ring(mat,x,y,z,w,d,h,rt=.85,rb=.85,n=10):
    pts=[]; faces=[]
    for dz,k in [(-1,rb),(-.58,1),(.52,1),(1,rt)]:
        for i in range(n):
            t=2*pi*(i+.5)/n
            pts.append((x+w*k*cos(t),y+d*k*sin(t),z+dz*h))
    faces.append(tuple(reversed(range(n))))
    for j in range(3):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(range(n*3,n*4)))
    mesh=bpy.data.meshes.new(mat); mesh.from_pydata(pts,[],faces);mesh.materials.append(mats[mat]);mesh.update()
    obj=bpy.data.objects.new(mat,mesh);bpy.context.collection.objects.link(obj)
    obj.select_set(True);bpy.context.view_layer.objects.active=obj
def finish(name,pivot):
    bpy.ops.object.join()
    obj=bpy.context.object;obj.name=name;obj.data.name=name
    bpy.context.scene.cursor.location=pivot
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    obj.select_set(False)
def gem(mat,x,y,z,w,d,h):
    ring(mat,x,y,z,w,d,h,.29,.29,8)
import random
random.seed(81)
for i in range(16):
    x=random.uniform(-.45,.45);y=random.uniform(-.35,.35); z=random.uniform(.17,.43)
    ring('Tunic',x,y,z/2-.05,.024,.021,z/2+.05,.21,1,5)
    if i%3: continue
    for j in range(5):
        a=j*2*pi/5
        gem('Cream',x+cos(a)*.053,y+sin(a)*.053,z,.045,.045,.026)
    gem('Brass',x,y,z+.012,.044,.044,.043)
finish('Yarrow',(0,0,0))
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Frost/Models/Yarrow.fbx'),use_selection=True,bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL')
