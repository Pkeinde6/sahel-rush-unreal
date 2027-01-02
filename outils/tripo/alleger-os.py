# blender -b --python alleger-os.py -- entree_avec_os.glb sortie.npz triangles : personnage de Tripo allege, avec ses poids et ses os. repere du jeu : x gauche, y haut, z avant
import bpy, sys, numpy as np
a = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=a[0])
ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); o = next(x for x in bpy.data.objects if x.type == 'MESH' and x.parent == ar); bpy.context.view_layer.objects.active = o
for m in list(o.modifiers): o.modifiers.remove(m)
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.object.mode_set(mode='OBJECT')
H = max((o.matrix_world @ v.co).z for v in o.data.vertices); g = o.vertex_groups.new(name='garde') # le visage et les mains gardent plus de triangles
for v in o.data.vertices:
    p = o.matrix_world @ v.co; g.add([v.index], 1.0 if p.z > .86 * H or abs(p.y) > .285 * H else .25, 'REPLACE')
n = sum(len(p.vertices) - 2 for p in o.data.polygons); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1.0, int(a[2]) / n); 
if int(a[2]) >= 4000: m.vertex_group = 'garde'; m.invert_vertex_group = True; m.vertex_group_factor = 1.0 # de loin : tout le corps pareil
bpy.ops.object.modifier_apply(modifier='d')
d = o.data; d.calc_loop_triangles(); uv = d.uv_layers.active.data; OS = [b.name for b in ar.data.bones]; M = o.matrix_world; R = M.to_3x3().normalized(); V = {}; P, N, U, W, I = [], [], [], [], []
J = lambda p: (p[1], p[2], p[0])
for t in d.loop_triangles:
    for l in t.loops:
        v = d.loops[l].vertex_index; u = tuple(round(x, 5) for x in uv[l].uv); k = (v, u)
        if k not in V:
            V[k] = len(P); P.append(J(M @ d.vertices[v].co)); N.append(J(R @ d.vertices[v].normal)); U.append((u[0], 1 - u[1])); w = np.zeros(len(OS))
            for e in d.vertices[v].groups:
                nom = o.vertex_groups[e.group].name
                if nom in OS: w[OS.index(nom)] = e.weight
            W.append(w / max(w.sum(), 1e-9))
        I.append(V[k])
np.savez(a[1], P=np.array(P), N=np.array(N), U=np.array(U), W=np.array(W), I=np.array(I, 'u4'), os=np.array([x.split(':')[-1] for x in OS]), par=np.array([OS.index(b.parent.name) if b.parent else -1 for b in ar.data.bones]), tete=np.array([J(ar.matrix_world @ b.head_local) for b in ar.data.bones])); print('ALLEGE', len(P), len(I) // 3, n)
