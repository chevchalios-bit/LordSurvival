# Jungfichten + Setzlinge aus dem Fab-Paket „Fir trees pack“ (christmass_trees_pack.blend, Fab Standard License, nur privat)
# als glb (Rinde = Fläche 0, Laub = Fläche 1, Farbe.a = Abstand von der Achse für den Wind). Läuft mit dem pip-Paket bpy:
#   python -I jungfichten_export_blender.py -- <blend> <ausgabe>
# Danach tools/baeume/jungfichten_umwandeln.py für die Texturen.
import bpy, sys, math, mathutils, os
args=sys.argv[sys.argv.index('--')+1:]
src, aus = args[0], args[1]
bpy.ops.wm.open_mainfile(filepath=src)
os.makedirs(aus, exist_ok=True)
# Texturen auspacken
for i in bpy.data.images:
    if i.packed_file:
        p=os.path.join(aus,'tex',os.path.basename(i.filepath)); os.makedirs(os.path.dirname(p),exist_ok=True)
        open(p,'wb').write(i.packed_file.data)
wahl={'jungfichte_01':'Christmas tree_4_LOD1','jungfichte_02':'Christmas tree_5_LOD1','jungfichte_03':'Christmas tree_6_LOD1',
      'jungfichte_04':'Christmas tree_3_LOD1','jungfichte_s1':'Christmas tree_7_LOD0','jungfichte_s2':'Christmas tree_8_LOD0','jungfichte_s3':'Christmas tree_9_LOD0'}
for name,on in wahl.items():
    o=bpy.data.objects[on]
    o.parent=None; o.matrix_world=mathutils.Matrix.Rotation(math.radians(-90),4,'X')
    bpy.context.view_layer.update()
    ws=[o.matrix_world@mathutils.Vector(c) for c in o.bound_box]
    zmin=min(v.z for v in ws); cx=(min(v.x for v in ws)+max(v.x for v in ws))/2; cy=(min(v.y for v in ws)+max(v.y for v in ws))/2
    me=o.data.copy(); me.transform(o.matrix_world); me.transform(mathutils.Matrix.Translation((-cx,-cy,-zmin)))
    # Farbe rgb 1, a = Abstand von der Achse (Wind wie eigene Fichten)
    r=max(1e-3,max(math.hypot(v.co.x,v.co.y) for v in me.vertices))
    ca=me.color_attributes.new('Col','FLOAT_COLOR','POINT')
    for v in me.vertices: ca.data[v.index].color=(1,1,1,min(1,math.hypot(v.co.x,v.co.y)/r))
    neu=bpy.data.objects.new(name,me)
    sc=bpy.data.scenes.new(name); sc.collection.objects.link(neu)
    bpy.context.window.scene=sc
    for ob in bpy.context.view_layer.objects: ob.select_set(ob==neu)
    bpy.ops.export_scene.gltf(filepath=os.path.join(aus,name+'.glb'),use_selection=True,export_format='GLB',export_materials='PLACEHOLDER',export_vertex_color='ACTIVE',export_all_vertex_colors=False,export_yup=True)
    tri=sum(len(p.vertices)-2 for p in me.polygons)
    print('EXPORT',name,on,tri,'Höhe',round(max(v.co.z for v in me.vertices),2),'mats',[m.name for m in me.materials])
