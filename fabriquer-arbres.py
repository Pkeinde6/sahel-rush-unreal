# Refait le feuillage des arbres : chaque grande touffe plate devient trois rameaux plus petits, courbes et tournes autrement. Le bois ne change pas.
# usage : python fabriquer-arbres.py dossier_source dossier_sortie
import sys, json, struct, random, math, glob, os
import numpy as np
COLS, LIGS = 4, 5
def lire(f):
    b = open(f, 'rb').read(); k = struct.unpack('<I', b[12:16])[0]; return json.loads(b[20:20 + k]), b[28 + k:]
T = {5120: np.int8, 5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}; W = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
def acc(j, b, i):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = np.dtype(T[a['componentType']]); w = W[a['type']]; st = v.get('byteStride', t.itemsize * w); o = v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.stack([np.frombuffer(b, t, w, o + n * st) for n in range(a['count'])])
def unit(v): return v / max(1e-9, float(np.linalg.norm(v)))
def feuillage(P, N, U, V, I, R, nb, ech, pend):
    # touffes : sommets relies entre eux
    p = list(range(len(P)))
    def q(x):
        while p[x] != x: p[x] = p[p[x]]; x = p[x]
        return x
    for a, b, c in I: p[q(a)] = q(b); p[q(b)] = q(c)
    G = {}
    for x in range(len(P)): G.setdefault(q(x), []).append(x)
    centre = P.mean(0); oP, oN, oU, oV, oI = [], [], [], [], []
    for g in G.values():
        A, C = P[g], U[g]; m = A.mean(0); n = unit(N[g].mean(0)) if np.linalg.norm(N[g].mean(0)) > 1e-3 else unit(m - centre)
        e = np.linalg.svd(A - m)[2]; t = float(np.linalg.norm(A - m, axis=1).max()) * math.sqrt(2) # cote du carre
        cu, cv = math.floor(float(C[:, 0].mean()) * COLS), math.floor(float(C[:, 1].mean()) * LIGS)
        for k in range(nb):
            s = t * ech * R.uniform(0.85, 1.15); d = np.array([R.gauss(0, 1) for _ in range(3)]); c = m + unit(d) * t * 0.27 * R.random() ** 0.5 * (0 if nb == 1 else 1)
            f = unit(e[2] * (1 if np.dot(e[2], n) > 0 else -1) + 0.75 * np.array([R.gauss(0, 1) for _ in range(3)])) # orientation propre a chaque rameau
            x = unit(np.cross(f, [0, 1, 0]) if abs(f[1]) < 0.95 else np.array([1.0, 0, 0])); y = np.cross(f, x); a = R.uniform(0, 6.283); x, y = x * math.cos(a) + y * math.sin(a), y * math.cos(a) - x * math.sin(a)
            r, mi = R.randrange(4), R.random() < 0.5; b0 = len(oP); creux = R.uniform(0.10, 0.22) * s
            for iy in range(3):
                for ix in range(3):
                    u, v = ix / 2 - 0.5, iy / 2 - 0.5; z = 4 * (u * u + v * v)
                    w = c + x * u * s + y * v * s - f * creux * z / 2 - np.array([0, 1, 0]) * pend * s * z / 2 # bombe, et le bout retombe
                    for _ in range(r): u, v = -v, u
                    if mi: u = -u
                    oP.append(w); oN.append(unit(n * 0.72 + unit(w - centre) * 0.35 + f * 0.25 * np.sign(np.dot(f, n) or 1) + np.array([0, 0.1, 0]))); oU.append(((cu + 0.5 + u * 0.97) / COLS, (cv + 0.5 + v * 0.97) / LIGS)); oV.append(np.clip(V[g].mean(0) * np.array([1, 1, R.uniform(0.86, 1.1), 1][:V.shape[1]]), 0, 1))
            for iy in range(2):
                for ix in range(2): q0 = b0 + iy * 3 + ix; oI += [(q0, q0 + 1, q0 + 4), (q0, q0 + 4, q0 + 3)]
    return np.array(oP, np.float32), np.array(oN, np.float32), np.array(oU, np.float32), np.array(oV, np.float32), np.array(oI, np.uint32), len(G)
def faire(src, dst, leger=False): # leger : l arbre vu de loin garde ses grandes touffes
    nom = os.path.basename(src)[:-4]; j, b = lire(src); R = random.Random(nom); petit = nom in ('bougain', 'bougain2', 'laurier', 'haie', 'massif')
    nb, ech, pend = (3, 0.66, 0.02) if petit else (3, 0.64, {'neem': 0.16, 'neem2': 0.16, 'flamboyant': 0.10, 'manguier': 0.12, 'nebeday': 0.10}.get(nom, 0.06))
    if nom in ('manguier', 'ficus'): nb, ech = 2, 0.76 # houppiers deja tres fournis
    bin_, vues, accs = b'', [], []
    def mettre(a, typ, cible, norm=False):
        nonlocal bin_; a = np.ascontiguousarray(a); d = {np.dtype(np.float32): 5126, np.dtype(np.uint32): 5125, np.dtype(np.uint16): 5123, np.dtype(np.uint8): 5121}[a.dtype]
        bin_ += b'\0' * (-len(bin_) % 4); vues.append({'buffer': 0, 'byteOffset': len(bin_), 'byteLength': a.nbytes, 'target': cible}); q = {'bufferView': len(vues) - 1, 'componentType': d, 'count': a.size // W[typ], 'type': typ}
        if norm: q['normalized'] = True
        if typ == 'VEC3': q['min'], q['max'] = [float(x) for x in a.min(0)], [float(x) for x in a.max(0)]
        bin_ += a.tobytes(); accs.append(q); return len(accs) - 1
    for p in j['meshes'][0]['primitives']:
        A = {k: acc(j, b, i) for k, i in p['attributes'].items()}; no = {k: j['accessors'][i].get('normalized', False) for k, i in p['attributes'].items()}; I = acc(j, b, p['indices']).reshape(-1, 3)
        if j['materials'][p['material']]['name'] == 'feuille' and not leger:
            c = A['COLOR_0'].astype(np.float32) / {np.dtype(np.uint8): 255, np.dtype(np.uint16): 65535}.get(A['COLOR_0'].dtype, 1); av = len(I)
            P, N, U, V, I, n = feuillage(A['POSITION'].astype(np.float64), A['NORMAL'].astype(np.float64), A['TEXCOORD_0'].astype(np.float64), c, I.astype(int), R, nb, ech, pend)
            A = {'POSITION': P, 'NORMAL': N, 'TEXCOORD_0': U, 'COLOR_0': V.astype(np.float32)}; no = {}; print(nom, n, 'touffes,', av, '->', len(I), 'triangles')
        p['attributes'] = {k: mettre(v, 'VEC%d' % v.shape[1], 34962, no.get(k, False)) for k, v in A.items()}; p['indices'] = mettre(I.reshape(-1).astype(np.uint32), 'SCALAR', 34963)
    if nom in ('neem', 'neem2', 'ficus', 'cailcedrat'):
        e = next(p for p in j['meshes'][0]['primitives'] if j['materials'][p['material']]['name'] == 'ecorce'); W0 = acc(*lire(src), lire(src)[0]['meshes'][0]['primitives'][[q['material'] for q in j['meshes'][0]['primitives']].index(e['material'])]['attributes']['POSITION']).astype(float)
        ys = np.unique(W0[W0[:, 1] < 2.4][:, 1].round(1)); axe = [(float(y), W0[abs(W0[:, 1] - y) < 0.12]) for y in ys]; axe = [(y, (q[:, 0].min() + q[:, 0].max()) / 2, (q[:, 2].min() + q[:, 2].max()) / 2, (np.ptp(q[:, 0]) + np.ptp(q[:, 2])) / 4) for y, q in axe if len(q) > 5]
        f = lambda y, k: float(np.interp(y, [a[0] for a in axe], [a[k] for a in axe])); P, N, V, I = [], [], [], []
        for y0, y1, c in ((0.0, 0.75, (.62, .60, .55)), (0.75, 1.05, (.42, .05, .04)), (1.05, 1.35, (.62, .60, .55))):
            n0 = len(P); m = 20
            for y in (y0, (y0 + y1) / 2, y1):
                for k in range(m + 1): a = k / m * 2 * math.pi; r = f(y, 3) * 1.12 + 0.015; P.append((f(y, 1) + math.cos(a) * r, y, f(y, 2) + math.sin(a) * r)); N.append((math.cos(a), 0, math.sin(a))); s_ = R.uniform(.72, 1); V.append((c[0] * s_, c[1] * s_, c[2] * s_, 0))
            for l in range(2):
                for k in range(m): q = n0 + l * (m + 1) + k; I += [q, q + m + 1, q + 1, q + 1, q + m + 1, q + m + 2]
        j['materials'].append({'name': 'objet', 'doubleSided': True}); F = lambda a: np.array(a, np.float32)
        j['meshes'][0]['primitives'].append({'attributes': {'POSITION': mettre(F(P), 'VEC3', 34962), 'NORMAL': mettre(F(N), 'VEC3', 34962), 'TEXCOORD_0': mettre(F([(0, 0)] * len(P)), 'VEC2', 34962), 'COLOR_0': mettre(F(V), 'VEC4', 34962)}, 'indices': mettre(np.array(I, np.uint32), 'SCALAR', 34963), 'material': len(j['materials']) - 1})
    bin_ += b'\0' * (-len(bin_) % 4); j['accessors'], j['bufferViews'], j['buffers'] = accs, vues, [{'byteLength': len(bin_)}]
    t = json.dumps(j, separators=(',', ':')).encode(); t += b' ' * (-len(t) % 4)
    open(dst, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(bin_)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(bin_), b'BIN\0') + bin_)
for f in sorted(glob.glob(sys.argv[1] + '/*.glb')):
    faire(f, sys.argv[2] + '/' + os.path.basename(f)); faire(f, sys.argv[2] + '/loin_' + os.path.basename(f), True)
