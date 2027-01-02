# blender -b --python alleger.py -- entree.glb sortie.npz triangles : maillage allege, points, normales, image
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0])
o = [x for x in bpy.data.objects if x.type == 'MESH']; bpy.context.view_layer.objects.active = o[0]; [x.select_set(True) for x in o]
if len(o) > 1: bpy.ops.object.join()
o = bpy.context.view_layer.objects.active; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.object.mode_set(mode='OBJECT')
n = sum(len(p.vertices) - 2 for p in o.data.polygons); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1.0, int(a[2]) / n); bpy.ops.object.modifier_apply(modifier='d')
d = o.data; d.calc_loop_triangles(); uv = d.uv_layers.active.data; V = {}; P = []; N = []; U = []; I = []
for t in d.loop_triangles:
    for l in t.loops:
        v = d.loops[l].vertex_index; u = tuple(round(x, 5) for x in uv[l].uv); k = (v, u)
        if k not in V: V[k] = len(P); P.append(d.vertices[v].co[:]); N.append(d.vertices[v].normal[:]); U.append((u[0], 1 - u[1]))
        I.append(V[k])
P = np.array(P); N = np.array(N); np.savez(a[1], P=P[:, [0, 2, 1]] * [1, 1, -1], N=N[:, [0, 2, 1]] * [1, 1, -1], U=np.array(U), I=np.array(I, 'u4')); print('ALLEGE', len(P), len(I) // 3)
