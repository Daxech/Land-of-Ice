import bpy, pathlib, math
from mathutils import Vector
from math import sin,cos,pi
root=pathlib.Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
mats={}
for item in 'Parka:e13627 Hem:8b2031 Trim:ffe4b2 Scarf:ffae24 Leather:713c2d Boot:262139 Wool:283751 Glass:22bbd2 Skin:e59965 Pack:147577'.split():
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
for s,label in [(-1,'L'),(1,'R')]:
    x=.15*s
    ring('Wool',x,0,.49,.147,.147,.31)
    ring('Leather',x,-.01,.225,.153,.17,.145)
    ring('Trim',x,0,.35,.155,.16,.045)
    ring('Boot',x,-.065,.105,.157,.234,.105)
    finish('Leg'+label,(x,0,.69))
    x=.395*s
    ring('Parka',x,0,1.065,.151,.16,.257,.6,.87)
    ring('Hem',x,0,.86,.143,.15,.058)
    ring('Trim',x,-.026,.815,.139,.149,.046)
    ring('Boot',x,-.062,.71,.123,.14,.12,.9,.61)
    ring('Leather',x*.81,-.14,.736,.06,.076,.065)
    finish('Arm'+label,(x,0,1.215))
ring('Parka',0,0,.977,.355,.265,.36,.78,.96)
ring('Hem',0,0,.683,.361,.274,.061)
ring('Leather',0,0,.864,.36,.275,.055)
ring('Scarf',0,-.27,.863,.076,.023,.052,n=6)
ring('Boot',0,-.265,1.089,.018,.018,.168)
for s in [-1,1]:
    ring('Leather',s*.218,-.185,1.12,.05,.058,.195)
    ring('Scarf',s*.218,-.24,1.065,.036,.014,.032)
ring('Pack',0,.283,1,.325,.167,.33,n=8)
ring('Leather',0,.425,.941,.21,.068,.15,n=8)
ring('Scarf',0,.303,1.287,.367,.15,.097)
for s in [-1,1]:ring('Leather',s*.172,.307,1.283,.048,.161,.112)
ring('Scarf',0,-.05,1.332,.351,.32,.115)
ring('Parka',0,.028,1.607,.382,.37,.352,.49,.66,12)
ring('Skin',0,-.249,1.572,.272,.124,.23)
ring('Wool',0,-.314,1.487,.245,.097,.122)
ring('Boot',0,-.344,1.651,.293,.101,.1)
for s in [-1,1]:
    ring('Glass',s*.126,-.421,1.657,.108,.042,.062)
    ring('Trim',s*.151,-.461,1.68,.041,.009,.009)
for i in range(16):
    t=2*pi*i/16
    ring('Trim',.317*cos(t),-.26+.088*sin(t),1.606+.288*sin(t),.086,.092,.084,.53,.49,7)
finish('Torso',(0,0,.9))
bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Frost/Models/Explorer.fbx'),use_selection=True,bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Explorer.blend'))
