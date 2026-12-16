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
for s,label in [(-1,'L'),(1,'R')]:
    x=.15*s
    ring('Wool',x,0,.49,.147,.147,.31)
    ring('Leather',x,-.01,.225,.153,.17,.145)
    for i in range(3): ring('Fur',x,-.01,.19+i*.069,.159,.178,.018)
    ring('Boot',x,-.065,.105,.157,.234,.105)
    finish('Leg'+label,(x,0,.69))
    x=.399*s
    ring('Tunic',x,0,1.065,.151,.16,.257,.6,.87)
    ring('Leather',x,-.02,.909,.144,.158,.13)
    for z in [.81,.994]:ring('Brass',x,-.02,z,.149,.163,.018)
    gem('Skin',x,-.06,.711,.123,.14,.12)
    gem('Skin',x*.81,-.14,.736,.06,.076,.065)
    finish('Arm'+label,(x,0,1.215))
ring('Tunic',0,0,.934,.36,.28,.37,.85,.98)
ring('Brass',0,0,.615,.364,.286,.024)
ring('Leather',0,0,.84,.368,.289,.066)
ring('Brass',0,-.288,.84,.086,.029,.056,n=6)
ring('Boot',0,-.315,.84,.048,.009,.029,n=6)
ring('Cloak',0,.23,.965,.437,.141,.46,.74,1)
for i in range(-2,3):
    ring('Fold' if i%2 else 'Cloak',i*.142,.337-.014*abs(i),.94,.104,.062,.44-.025*abs(i),.51,.94,6)
ring('Cloak',0,.015,1.265,.547,.345,.148)
for i in range(18):
    a=2*pi*i/18
    gem('Fur' if i%3 else 'Cream',.45*cos(a),.289*sin(a),1.35+.046*sin(a),.15,.122,.128)
for s in [-1,1]:
    gem('Brass',s*.294,-.296,1.29,.082,.051,.081)
    gem('Cloak',s*.294,-.339,1.29,.038,.016,.038)
ring('Beard',0,.057,1.589,.332,.307,.26)
ring('Skin',0,-.108,1.565,.292,.239,.21)
ring('Beard',0,-.265,1.361,.267,.154,.211,.93,.36)
for s in [-1,1]:
    gem('Boot',s*.119,-.332,1.608,.034,.022,.045)
    gem('Beard',s*.122,-.331,1.669,.082,.026,.021)
    gem('Braid',s*.089,-.409,1.459,.114,.05,.055)
    for j in range(4):
        gem('Braid' if j%2 else 'Beard',s*(.184-j*.017),-.383,1.411-j*.068,.055,.048,.063)
    ring('Brass',s*.133,-.387,1.193,.054,.054,.023)
gem('Skin',0,-.352,1.532,.053,.077,.068)
ring('Iron',0,0,1.817,.359,.364,.147,.58,.98,12)
ring('Steel',0,0,1.954,.257,.258,.079,.26,1,12)
ring('Brass',0,0,1.727,.373,.378,.043,1,1,12)
ring('Brass',0,-.363,1.666,.039,.025,.113,1,.74,6)
for i in range(12):
    a=i*pi/6
    gem('Boot',.361*sin(a),-.366*cos(a),1.725,.019,.019,.018)
for i in range(4):
    a=i*pi/2
    for j in range(11):
        t=j*pi/22
        gem('Brass',.351*sin(a)*cos(t),-.357*cos(a)*cos(t),1.758+.282*sin(t),.042,.042,.041)
gem('Brass',0,0,2.035,.069,.069,.046)
finish('Torso',(0,0,.9))
bpy.context.scene.cursor.location=(0,0,0)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Frost/Models/Viking.fbx'),use_selection=True,bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Viking.blend'))
