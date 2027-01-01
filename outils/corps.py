# Corps avec squelette (.corps) et gestes communs (gestes.bytes), depuis Rocketbox (MIT).
# Chutes et lutte : Quaternius (CC0), voir ual.py.
# usage : python outils/corps.py DOSSIER_CORPS_FBX DOSSIER_GESTES_FBX export/gens [DOSSIER_UAL]
# repere : x gauche, y haut, z avant, en metres (celui du jeu).
from PIL import Image
from tissu import coudre
import json, os, struct, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import fbx, ual, glob
OS = [('Pelvis', None), ('Spine', 'Pelvis'), ('Spine1', 'Spine'), ('Spine2', 'Spine1'), ('Neck', 'Spine2'), ('Head', 'Neck')]
for c in 'LR':
    OS += [(c + ' Clavicle', 'Neck'), (c + ' UpperArm', c + ' Clavicle'), (c + ' Forearm', c + ' UpperArm'), (c + ' Hand', c + ' Forearm')]
    for d in range(5): OS += [(f'{c} Finger{d}', c + ' Hand'), (f'{c} Finger{d}1', f'{c} Finger{d}')]
    OS += [(c + ' Thigh', 'Pelvis'), (c + ' Calf', c + ' Thigh'), (c + ' Foot', c + ' Calf'), (c + ' Toe0', c + ' Foot')]
NOMS = [o for o, _ in OS]; PARENT = [NOMS.index(p) if p else -1 for _, p in OS]
def rot(d): # degres xyz -> matrices, ordre XYZ du FBX
    a = np.radians(np.asarray(d, float)); s, c = np.sin(a), np.cos(a); sx, sy, sz = s[..., 0], s[..., 1], s[..., 2]; cx, cy, cz = c[..., 0], c[..., 1], c[..., 2]
    return np.stack([np.stack([cy * cz, sx * sy * cz - cx * sz, cx * sy * cz + sx * sz], -1), np.stack([cy * sz, sx * sy * sz + cx * cz, cx * sy * sz - sx * cz], -1), np.stack([-sy, sx * cy, cx * cy], -1)], -2)
def quat(M): # matrices -> quaternions xyzw, sans saut de signe le long du temps
    from scipy.spatial.transform import Rotation as R
    return R.from_matrix(M.reshape(-1, 3, 3)).as_quat().reshape(M.shape[:-2] + (4,))
class Scene:
    def __init__(s, f):
        s.R = fbx.lire(f); O = s.R['Objects']; s.M = {n.p[0]: n for n in O.tous('Model')}; s.nom = {i: n.p[1].split('\0')[0] for i, n in s.M.items()}; s.par = {}; s.fils = {}
        for c in s.R['Connections'].e:
            s.fils.setdefault(c.p[2], []).append((c.p[1], c.p[3] if len(c.p) > 3 else None))
            if c.p[1] in s.M and c.p[2] in s.M: s.par[c.p[1]] = c.p[2]
        s.px = next(n[:-7] for n in s.nom.values() if n.endswith(' Pelvis')); s.id = {n: i for i, n in s.nom.items()}; s.objets = {n.p[0]: n for n in O.e if n.p}
    def globales(s, t): # instants en secondes -> {os: (rotations, positions)}
        G = {}; K = {}
        for i, n in s.M.items():
            P = fbx.props(n); loc = {k: np.tile(np.array(P.get('Lcl ' + k, d), float), (len(t), 1)) for k, d in (('Translation', [0, 0, 0]), ('Rotation', [0, 0, 0]))}
            for cn, prop in s.fils.get(i, []):
                if prop not in ('Lcl Translation', 'Lcl Rotation') or s.objets[cn].nom != 'AnimationCurveNode': continue
                for cv, axe in s.fils.get(cn, []):
                    q = s.objets[cv]; loc[prop[4:]][:, 'XYZ'.index(axe[2])] = np.interp(t, q['KeyTime'].p[0] / 46186158000., q['KeyValueFloat'].p[0])
            K[i] = (rot(P.get('PreRotation', [0, 0, 0])) @ rot(loc['Rotation']), loc['Translation'])
        def g(i):
            if i not in G:
                r, p = K[i]
                if i in s.par: a, b = g(s.par[i]); G[i] = (a @ r, b + (a @ p[..., None])[..., 0])
                else: G[i] = (r, p)
            return G[i]
        return {n: g(s.id[s.px + ' ' + n]) for n in NOMS}
    def duree(s): return max(n['KeyTime'].p[0][-1] for n in s.objets.values() if n.nom == 'AnimationCurve') / 46186158000.
def jambe(p): return sum(np.linalg.norm(p[a] - p[b]) for a, b in (('L Thigh', 'L Calf'), ('L Calf', 'L Foot')))
def corps(f):
    s = Scene(f); g = next(n for n in s.objets.values() if n.nom == 'Geometry'); V = g['Vertices'].p[0].reshape(-1, 3); PI = g['PolygonVertexIndex'].p[0]; W = np.zeros((len(V), len(NOMS))); L = {}
    for n in s.objets.values(): # poids : ce qui bouge un petit os va a son parent garde
        if n.nom != 'Deformer' or n.p[2] != 'Cluster': continue
        o = next(i for i, _ in s.fils[n.p[0]] if i in s.M); b = o
        while b in s.par and s.nom[b][len(s.px) + 1:] not in NOMS: b = s.par[b]
        k = s.nom[b][len(s.px) + 1:]; M = n['TransformLink'].p[0].reshape(4, 4).T
        if s.nom[o][len(s.px) + 1:] in NOMS: L[s.nom[o][len(s.px) + 1:]] = M; TR = n['Transform'].p[0].reshape(4, 4).T; maille = M @ TR
        if n.a('Indexes'): W[n['Indexes'].p[0], NOMS.index(k) if k in NOMS else 0] += n['Weights'].p[0]
    V = V @ maille[:3, :3].T + maille[:3, 3]; N3 = np.linalg.inv(maille[:3, :3]).T
    def couche(nom, val, idx, k):
        e = g[nom]; x = e[val].p[0].reshape(-1, k); return x[e[idx].p[0]] if e.a(idx) else x, e['MappingInformationType'].p[0]
    no, mn = couche('LayerElementNormal', 'Normals', 'NormalsIndex', 3); uv, _ = couche('LayerElementUV', 'UV', 'UVIndex', 2); mt = g['LayerElementMaterial']; mats = mt['Materials'].p[0]; tout = mt['MappingInformationType'].p[0] == 'AllSame'
    cle, I, src, U, N, mi_, deb, pol = {}, [], [], [], [], [], 0, 0
    for i in np.flatnonzero(PI < 0):
        co = []
        for l in range(deb, i + 1):
            v = PI[l] if l < i else ~PI[l]; m = min(int(mats[0 if tout else pol]), 3); n = no[l if mn == 'ByPolygonVertex' else v]; u = uv[l]; k = (v, m, round(u[0], 4), round(u[1], 4), *np.round(n, 1))
            if k not in cle: cle[k] = len(src); src.append(v); a, c = min(max(u[0], .004), .996), min(max(1 - u[1], .004), .996); U.append(((m % 2 + a) / 2, (m // 2 + c) / 2)); N.append(n)
            co.append(cle[k])
        for q in range(1, len(co) - 1): I += [co[0], co[q], co[q + 1]]
        deb = i + 1; pol += 1
    N = np.array(N) @ N3.T; N /= np.linalg.norm(N, axis=1, keepdims=True); W = W[src]; o = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, o, 1); w /= w.sum(1, keepdims=True)
    B = np.array([L.get(n, None) if n in L else np.full((4, 4), np.nan) for n in NOMS]); R0 = s.globales(np.zeros(1))
    for i, n in enumerate(NOMS): # os sans poids : place de la scene
        if np.isnan(B[i, 0, 0]): B[i] = np.eye(4); B[i, :3, :3] = R0[n][0][0]; B[i, :3, 3] = R0[n][1][0]
    B[:, :3, 3] /= 100; B[:, :3, :3] /= np.linalg.norm(B[:, :3, :3], axis=1, keepdims=True)
    return dict(V=V[src] / 100, N=N, U=np.array(U), I=np.array(I, np.uint32), o=o, w=w, B=B, jambe=jambe({n: B[i, :3, 3] for i, n in enumerate(NOMS)}))
def geste(f, fps, mode, sec=0):
    s = Scene(f); T = s.duree(); n = int(round(T * 30)); t = np.arange(n + 1) / 30; G = s.globales(t); pas = 0
    R = np.stack([G[x][0] for x in NOMS], 1); p = G['Pelvis'][1] / 100; j = jambe({x: G[x][1][0] / 100 for x in NOMS})
    if mode == 'marche': # sur place, talon gauche devant au depart
        d = p[-1] - p[0]; pas = float(np.hypot(d[0], d[2])); av = d / pas; pied = ((G['L Foot'][1] / 100 - p) @ av)[:-1]; k = int(pied.argmax()); p = p - np.outer(t / t[-1], d) * [1, 0, 1]; a, b = np.roll(R[:-1], -k, 0), np.roll(p[:-1], -k, 0)
        p = b - np.array([p[:, 0].mean(), 0, p[:, 2].mean()]); R = a; c = np.arange(0, n, 30 / fps); i0 = c.astype(int)
    else:
        p = p - np.array([p[0, 0], 0, p[0, 2]]); i0 = np.arange(0, n + 1, int(30 / fps))
        if sec and T > sec: # boucle : le passage dont la fin ressemble le plus au debut
            l = int(sec * 30); e = [(float(np.abs(R[q] - R[q + l]).sum() + 9 * np.abs(p[q] - p[q + l]).sum()), q) for q in range(0, n - l, 3)]; d = min(e)[1]; i0 = np.arange(d, d + l, int(30 / fps))
    R, p = R[i0], p[i0] / j; Lo = np.stack([R[:, i] if q < 0 else np.swapaxes(R[:, q], 1, 2) @ R[:, i] for i, q in enumerate(PARENT)], 1); Q = quat(Lo)
    for k in range(1, len(Q)): Q[k] *= np.where((Q[k] * Q[k - 1]).sum(-1, keepdims=True) < 0, -1, 1)
    return dict(n=len(Q), fps=fps, boucle=mode != 'fois', pas=round(pas / j, 4), duree=round(len(Q) / fps, 3)), Q, p
def poser(C, Q, p): # ecorche un corps avec une pose ; sert aux essais
    from scipy.spatial.transform import Rotation as Rt
    M = np.zeros((len(NOMS), 4, 4)); M[:, 3, 3] = 1; r = Rt.from_quat(Q).as_matrix()
    for i, q in enumerate(PARENT):
        if q < 0: M[i, :3, :3] = r[i]; M[i, :3, 3] = p * C['jambe']
        else: lo = np.linalg.inv(C['B'][q]) @ C['B'][i]; lo[:3, :3] = r[i]; M[i] = M[q] @ lo
    K = M @ np.linalg.inv(C['B']); h = np.c_[C['V'], np.ones(len(C['V']))]; S = K[C['o']]; return (C['w'][..., None] * np.einsum('vkij,vj->vki', S, h)[..., :3]).sum(1), (C['w'][..., None] * np.einsum('vkij,vj->vki', S[..., :3, :3], C['N'])).sum(1)
CORPS = dict(male_adult_12='Male_Adult_12', male_adult_18='Male_Adult_18', male_adult_15='Male_Adult_15', male_adult_17='Male_Adult_17', female_adult_06='Female_Adult_06', female_party_02='Female_Party_02', business_female_01='Business_Female_01', wood_male_01='Wood_Male_01')
GESTES = [(g + '_' + n, f'{g}_{f}', *r) for g in 'mf' for n, f, *r in (('debout', 'idle_neutral_01', 15, 'sur place', 6), ('marche', 'walk_neutral_01', 30, 'marche'), ('lent', 'walk_slow_01', 30, 'marche'), ('vite', 'walk_fast_01', 30, 'marche'), ('course', 'run_neutral_01', 30, 'marche'), ('sprint', 'run_fast_01', 30, 'marche'), ('parle', 'gestic_talk_neutral_01', 15, 'sur place', 8), ('discute', 'gestic_talk_relaxed_01', 15, 'sur place', 8), ('telephone', 'cell_phone_textmessage', 15, 'sur place', 8), ('assis', 'sit_chair_idle_neutral_01', 15, 'sur place', 6), ('porte', 'try_door_outwards', 30, 'fois'))]
if __name__ == '__main__':
    A, B, X = sys.argv[1:4]; fi = []; don = b''
    for n, f, *r in GESTES:
        f = f'{B}/{f}.fbx'
        if not os.path.exists(f): continue
        try: e, Q, p = geste(f, *r)
        except Exception as x: print('ILLISIBLE', f, repr(x)[:90]); continue
        e['nom'] = n; e['debut'] = len(don); fi.append(e); don += np.round(Q * 32767).astype('<i2').tobytes() + p.astype('<f4').tobytes(); print(e)
    def volant(): # un seul instant, calcule depuis la pose assise
        from scipy.spatial.transform import Rotation as Rt
        e, Q, p = geste(f'{B}/m_sit_chair_idle_neutral_01.fbx', 15, 'sur place', 6); r = Rt.from_quat(Q[0]).as_matrix(); G = []
        for i, q in enumerate(PARENT): G.append(r[i] if q < 0 else G[q] @ r[i])
        G = np.array(G); sous = lambda o: [i for i in range(len(NOMS)) if o in chaine(i)]
        def chaine(i):
            L = []
            while i >= 0: L.append(NOMS[i]); i = PARENT[i]
            return L
        def tourne(o, M):
            for i in sous(o): G[i] = M @ G[i]
        def vise(o, v): # les os Rocketbox s allongent selon leur axe x
            d = G[NOMS.index(o)][:, 0]; v = np.array(v, float) / np.linalg.norm(v); c = np.cross(d, v); k = np.linalg.norm(c); tourne(o, Rt.from_rotvec(c / max(k, 1e-9) * np.arctan2(k, d @ v)).as_matrix())
        X1 = lambda a: Rt.from_euler('x', a, degrees=True).as_matrix()
        tourne('Spine', X1(-20)); tourne('Neck', X1(11)); tourne('Head', X1(7))
        for c, s_ in (('L', 1), ('R', -1)): vise(c + ' Thigh', (s_ * .13, .26, 1)); vise(c + ' Calf', (s_ * .03, -.55, .84)); vise(c + ' Foot', (s_ * .08, -.75, .6))
        Lo = np.stack([G[i] if q < 0 else G[q].T @ G[i] for i, q in enumerate(PARENT)]); return quat(Lo)[None], p[:1]
    Q, p = volant(); fi.append(dict(nom='m_volant', n=1, fps=1, boucle=False, pas=0, duree=1, debut=len(don))); don += np.round(Q * 32767).astype('<i2').tobytes() + p.astype('<f4').tobytes()
    if len(sys.argv) > 4: # chute, lutte, relevee
        H = corps(f'{A}/Male_Adult_12.fbx'); Z = [ual.Glb(glob.glob(sys.argv[4] + '/z1/*/Godot/*.glb')[0]), ual.Glb(glob.glob(sys.argv[4] + '/z2/*/Unreal-Godot/*.glb')[0])]
        for n, z, c, b in (('roule', 0, 'Roll', 0), ('recul', 1, 'Hit_Knockback', 0), ('leve', 1, 'LayToIdle', 0), ('pousse', 0, 'Push_Loop', 1), ('coup', 0, 'Punch_Jab', 0), ('direct', 0, 'Punch_Cross', 0), ('crochet', 1, 'Melee_Hook', 0), ('touche', 0, 'Hit_Chest', 0), ('courseb', 0, 'Jog_Fwd_Loop', 1), ('sprintb', 0, 'Sprint_Loop', 1), ('marcheb', 0, 'Walk_Loop', 1)):
            e, Q, p = ual.geste(Z[z], c, 30, NOMS, PARENT, H['B'], jambe, quat, bool(b))
            for i in range(len(Q)): p[i, 1] -= min(0, poser(H, Q[i], p[i])[0][:, 1].min()) / H['jambe'] # jamais sous le sol
            e['nom'] = 'm_' + n; e['debut'] = len(don); fi.append(e); don += np.round(Q * 32767).astype('<i2').tobytes() + p.astype('<f4').tobytes(); print(e)
    def ecrire(f, j, d): t = json.dumps(j).encode(); t += b' ' * (-len(t) % 4); open(f, 'wb').write(struct.pack('<I', len(t)) + t + d)
    ecrire(X + '/gestes.bytes', dict(os=NOMS, parent=PARENT, gestes=fi), don); print('gestes', round(len(don) / 1e6, 2), 'Mo')
    for q, f in CORPS.items():
        C = corps(f'{A}/{f}.fbx'); print(q, coudre(C, NOMS, Image.open(f'{X}/{q}.png'))); nv = len(C['V']); ecrire(f'{X}/{q}.corps', dict(nv=nv, ni=len(C['I']), jambe=round(float(C['jambe']), 4), haut=round(float(C['V'][:, 1].max()), 3), homme=not 'female' in q),
            b''.join(x.astype(k).tobytes() for x, k in ((C['V'], '<f4'), (C['N'], '<f4'), (C['U'], '<f4'), (C['w'], '<f4'), (C['o'], '<u4'), (C['B'], '<f4'), (C['I'], '<u4')))); print(q, nv, len(C['I']) // 3, 'bas', C['V'][:, 1].min().round(3), 'haut', C['V'][:, 1].max().round(3), 'x', C['V'][:, 0].min().round(2), C['V'][:, 0].max().round(2))
