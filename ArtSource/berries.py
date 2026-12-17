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
save('BerryBush',0,0)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/BerryBush.blend'))
