# Gestes de chute et de lutte : Universal Animation Library de Quaternius (CC0), adaptes au squelette Rocketbox.
import json, struct
import numpy as np
from scipy.spatial.transform import Rotation as Rt, Slerp
def noms(v2):
    a = dict(Pelvis='pelvis', Spine='spine_01', Spine1='spine_02', Spine2='spine_03', Neck='neck_01', Head='Head') if v2 else dict(Pelvis='DEF-hips', Spine='DEF-spine.001', Spine1='DEF-spine.002', Spine2='DEF-spine.003', Neck='DEF-neck', Head='DEF-head')
    for c in 'LR':
        b = c.lower()
        for o, x, y in (('Clavicle', 'clavicle', 'shoulder'), ('UpperArm', 'upperarm', 'upper_arm'), ('Forearm', 'lowerarm', 'forearm'), ('Hand', 'hand', 'hand'), ('Thigh', 'thigh', 'thigh'), ('Calf', 'calf', 'shin'), ('Foot', 'foot', 'foot'), ('Toe0', 'ball', 'toe')): a[f'{c} {o}'] = f'{x}_{b}' if v2 else f'DEF-{y}.{c}'
    return a
SUITE = dict(Spine='Spine1', Spine1='Spine2', Spine2='Neck', Neck='Head', UpperArm='Forearm', Forearm='Hand', Thigh='Calf', Calf='Foot', Foot='Toe0', Clavicle='UpperArm')
class Glb:
    def __init__(s, f):
        d = open(f, 'rb').read(); n = struct.unpack('<I', d[12:16])[0]; s.j = json.loads(d[20:20 + n]); s.b = d[28 + n:]; s.N = s.j['nodes']; s.par = {c: i for i, q in enumerate(s.N) for c in q.get('children', [])}; s.id = {q.get('name'): i for i, q in enumerate(s.N)}
    def acc(s, i):
        a = s.j['accessors'][i]; v = s.j['bufferViews'][a['bufferView']]; k = dict(SCALAR=1, VEC3=3, VEC4=4)[a['type']]; assert a['componentType'] == 5126
        return np.frombuffer(s.b, '<f4', a['count'] * k, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, k)
    def globales(s, clip, fps):
        A = next(a for a in s.j['animations'] if a['name'] == clip); S = [(c['target']['node'], c['target']['path'], s.acc(A['samplers'][c['sampler']]['input'])[:, 0], s.acc(A['samplers'][c['sampler']]['output'])) for c in A['channels']]
        T = max(x[2][-1] for x in S); t = np.arange(int(round(T * fps)) + 1) / fps; n = len(t); L = {}
        for i, q in enumerate(s.N): L[i] = [np.tile(q.get('rotation', [0, 0, 0, 1]), (n, 1)).astype(float), np.tile(q.get('translation', [0, 0, 0]), (n, 1)).astype(float)]
        for i, p, x, y in S:
            u = np.clip(t, x[0], x[-1])
            if p == 'rotation': L[i][0] = Slerp(x, Rt.from_quat(y))(u).as_quat() if len(x) > 1 else np.tile(y[0], (n, 1)).astype(float)
            elif p == 'translation': L[i][1] = np.stack([np.interp(u, x, y[:, k]) for k in range(3)], 1)
        G = {}
        def g(i):
            if i not in G:
                r, p = Rt.from_quat(L[i][0]).as_matrix(), L[i][1]
                if i in s.par: a, b = g(s.par[i]); r, p = a @ r, b + (a @ p[..., None])[..., 0]
                G[i] = (r, p)
            return G[i]
        return {k: g(i) for k, i in s.id.items()}, T
def geste(glb, clip, fps, NOMS, PARENT, B, jambe, quat, boucle=False, debut=0, fin=None):
    v2 = 'pelvis' in glb.id; M = noms(v2); rep, _ = glb.globales('A_TPose', 30); G, T = glb.globales(clip, fps); a, b = int(debut * fps), int(round((fin or T) * fps)) + 1; n = b - a; R = np.zeros((n, len(NOMS), 3, 3))
    for i, o in enumerate(NOMS):
        if o not in M: R[:, i] = R[:, PARENT[i]] @ (B[PARENT[i]][:3, :3].T @ B[i][:3, :3]); continue # doigts : comme au repos
        r0 = rep[M[o]][0][0]; D = G[M[o]][0][a:b] @ r0.T; c = o[:2] if o[1:2] == ' ' else ''; s = SUITE.get(o[len(c):]); A = np.eye(3)
        if s: # le meme os ne pointe pas pareil au repos dans les deux squelettes
            x = B[NOMS.index(c + s)][:3, 3] - B[i][:3, 3]; y = rep[M[c + s]][1][0] - rep[M[o]][1][0]; x /= np.linalg.norm(x); y /= np.linalg.norm(y); k = np.cross(x, y); l = np.linalg.norm(k)
            if l > 1e-6: A = Rt.from_rotvec(k / l * np.arctan2(l, x @ y)).as_matrix()
        R[:, i] = D @ A @ B[i][:3, :3]
    ju = jambe({o: rep[M[o]][1][0] for o in M}); p = G[M['Pelvis']][1][a:b] / ju; p = p - p[0] * [1, 0, 1]
    Lo = np.stack([R[:, i] if q < 0 else np.swapaxes(R[:, q], 1, 2) @ R[:, i] for i, q in enumerate(PARENT)], 1); Q = quat(Lo)
    for k in range(1, n): Q[k] *= np.where((Q[k] * Q[k - 1]).sum(-1, keepdims=True) < 0, -1, 1)
    if boucle: Q, p = Q[:-1], p[:-1]
    return dict(n=len(Q), fps=fps, boucle=boucle, pas=0, duree=round(len(Q) / fps, 3)), Q, p
