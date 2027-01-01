# Fabrique la petite carte d un secteur : carte_<s>.bytes (2 cases par metre) et noms_<s>.json (vraies rues, vrais lieux).
# Sources : files, relief et toits du jeu, noms OpenStreetMap (ODbL). python -I -X utf8 outils/carte.py <dossier osm> [image d essai]
import json, struct, sys
import numpy as np
from PIL import Image, ImageDraw
osm, K = sys.argv[1], 2
v = json.load(open('export/vie_1_-1.json')); x0, z0 = v['coin']; n = (v['nx'] - 1) * v['pas'] * K
def px(p): return ((p[0] - x0) * K, (p[1] - z0) * K)
r = np.array(v['relief'], float).reshape(v['nx'], v['nx'])
h = np.array(Image.fromarray(r.astype('f4')).resize((n, n), Image.BILINEAR))
im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im)
# batiments : les toits du quartier, faces tournees vers le ciel a plus de 2,2 m du sol
b = open('export/s_1_-1.glb', 'rb').read(); l = struct.unpack('<I', b[12:16])[0]; J = json.loads(b[20:20 + l]); B = b[28 + l:]
def lire(i):
    a = J['accessors'][i]; w = J['bufferViews'][a['bufferView']]; t = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]
    return np.frombuffer(B, t, a['count'] * {'SCALAR': 1, 'VEC3': 3}[a['type']], w.get('byteOffset', 0) + a.get('byteOffset', 0))
nb = 0
for m in J['meshes']:
    for q in m['primitives']:
        P = lire(q['attributes']['POSITION']).reshape(-1, 3).astype(float); T = P[lire(q['indices']).reshape(-1, 3)]
        N = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); A = np.linalg.norm(N, axis=1) + 1e-9; C = T.mean(1)
        u = np.clip(((C[:, [0, 2]] - [x0, z0]) * K).astype(int), 0, n - 1)
        for t in T[(abs(N[:, 1]) / A > .9) & (C[:, 1] - h[u[:, 1], u[:, 0]] > 2.2)]: d.polygon([px((e[0], e[2])) for e in t], fill=1, outline=1); nb += 1
F = v['files']; F = F if isinstance(F[0], list) else [F[i:i + 2] for i in range(0, len(F), 2)]
k = 0
for f, (i, j) in zip(v['fins_files'], v['bouts'] if isinstance(v['bouts'][0], list) else zip(v['bouts'][::2], v['bouts'][1::2])):
    L = [px(p) for p in [v['noeuds'][i]] + F[k:f] + [v['noeuds'][j]]]; k = f
    d.line(L, fill=2, width=12, joint='curve')
    for a, b in L: d.ellipse((a - 6, b - 6, a + 6, b + 6), fill=2)
c = np.array(im); c[(h < -0.2) & (c == 0)] = 3
c.tofile('export/carte_1_-1.bytes')
def dedans(p): return -30 < p[0] - x0 < n / K + 30 and -30 < p[1] - z0 < n / K + 30
rues = [dict(nom=q['nom'][0].upper() + q['nom'][1:], pts=[round(a, 1) for p in q['pts'] for a in p]) for q in json.load(open(osm + '/rues_plateau.json', encoding='utf-8')) if any(map(dedans, q['pts']))]
genres = {}
for q in json.load(open('styles/boutiques.json', encoding='utf-8'))['lieux']:
    if dedans(q): genres.setdefault(q[2], []).append([round(q[0], 1), round(q[1], 1)])
json.dump(dict(taille=n, cases=K, coin=[x0, z0], rues=rues, lieux=[dict(genre=g, pts=[a for p in L for a in p]) for g, L in sorted(genres.items())]), open('export/noms_1_-1.json', 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
print(n, nb, 'morceaux de toit', len(rues), 'rues', {g: len(L) for g, L in genres.items()}, np.bincount(c.ravel()))
if len(sys.argv) > 2: Image.fromarray(np.array([[214, 196, 164], [178, 160, 134], [250, 250, 246], [70, 160, 190]], 'u1')[c]).resize((900, 900), Image.LANCZOS).save(sys.argv[2])
