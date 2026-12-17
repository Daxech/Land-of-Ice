import pathlib
# Reuse the same mesh and export helpers as the loose supplies.
exec(pathlib.Path(__file__).with_name('gather.py').read_text(encoding='utf-8-sig').split('\nbegin()')[0])
begin()
for i in range(6):
 a=i*2*pi/5
 x,y,z=(.41*cos(a),.41*sin(a),r(.39,.55)) if i<5 else (0,0,.72)
 rod((0,0,-.045),(x,y,z),.052,.025,'Bark')
 loft([(x,y,z-.28,.16,.15,.02),(x,y,z,.39,.35,.04),(x,y,z+.21,.25,.23,.035),(x,y,z+.28,.08,.08,.02)],['Pine',('Spruce','Needle'),'Needle'],8,.14,.08,a)
 for j in range(3):
  b=a+j*2*pi/3
  u=x+.10*cos(b)+.12*cos(a)
  w=y+.10*sin(b)+.12*sin(a)
  h=z+.27+(j==1)*.07
  loft([(u,w,h-.09,.04,.04,0),(u,w,h,.106,.106,0),(u,w,h+.085,.061,.061,0)],['Canvas','Sun'],6,.04)
# Split the model without changing the seeded positions of the fruit.
for name,fruit in [('Foliage',False),('Berries',True)]:
 mesh=bpy.data.meshes.new(name)
 faces=[(face,key) for face,key in zip(f,c) if (key in ('Canvas','Sun'))==fruit]
 indices=sorted({i for face,key in faces for i in face})
 remap={old:new for new,old in enumerate(indices)}
 mesh.from_pydata([v[i] for i in indices],[],[[remap[i] for i in face] for face,key in faces])
 keys=list(dict.fromkeys(key for face,key in faces))
 for key in keys: mesh.materials.append(mats[key])
 for poly,(_,key) in zip(mesh.polygons,faces): poly.material_index=keys.index(key)
 mesh.update()
 ob=bpy.data.objects.new(name,mesh)
 bpy.context.collection.objects.link(ob)
 ob.select_set(True)
 bpy.context.view_layer.objects.active=ob
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Frost/Resources/Gather/BerryBush.fbx'),use_selection=True,bake_anim=False,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/BerryBush.blend'))
