# blender -b --python ouvrir.py -- entree.glb sortie.glb planche.png : decompresse un GLB de Tripo et montre ses quatre cotes
import bpy, sys, math, mathutils
e, s, p = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=e)
O = [o for o in bpy.data.objects if o.type == 'MESH']
C = [o.matrix_world @ mathutils.Vector(c) for o in O for c in o.bound_box]
a = [min(c[i] for c in C) for i in range(3)]; b = [max(c[i] for c in C) for i in range(3)]
print('BOITE', [round(x, 3) for x in a], [round(x, 3) for x in b], 'faces', sum(len(o.data.polygons) for o in O))
bpy.ops.export_scene.gltf(filepath=s, export_format='GLB')
S = bpy.context.scene; S.render.engine = 'BLENDER_WORKBENCH'; S.display.shading.light = 'STUDIO'; S.display.shading.color_type = 'TEXTURE'
S.render.resolution_x = S.render.resolution_y = 620
k = bpy.data.cameras.new('c'); k.type = 'ORTHO'; k.ortho_scale = 1.35; ca = bpy.data.objects.new('c', k); S.collection.objects.link(ca); S.camera = ca
m = mathutils.Vector([(x + y) / 2 for x, y in zip(a, b)])
for i in range(4):
    d = mathutils.Vector((math.cos(i * math.pi / 2), math.sin(i * math.pi / 2), 0.25)); ca.location = m + d * 4; ca.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    S.render.filepath = p.replace('.png', '%d.png' % i); bpy.ops.render.render(write_still=True)
