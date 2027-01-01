# Le Plateau refait entre dans la version Godot : angles uses, vraies devantures, kiosques, racines, station, abri du terminus, mecanicien.
# usage : python -X utf8 outils/vers-godot.py <s_avant.json> <s_avant.glb>   (l etat d avant, pour ne donner que ce qui change)
import json, math, struct, sys, os, numpy as np
E = 'export/'; G = 'C:/dev/SahelRush-Windows/SahelRush/'
T = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}; N = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
def glb(f):
    b = open(f, 'rb').read(); l = struct.unpack('<I', b[12:16])[0]; J = json.loads(b[20:20 + l]); D = b[28 + l:]; R = {}
    def acc(a):
        x = J['accessors'][a]; v = J['bufferViews'][x['bufferView']]; n = N[x['type']]
        return np.frombuffer(D, T[x['componentType']], x['count'] * n, v.get('byteOffset', 0) + x.get('byteOffset', 0)).reshape(-1, n)
    for n in J['nodes']:
        if 'mesh' in n: R[n['name']] = [{**{k: acc(a) for k, a in p['attributes'].items()}, 'I': acc(p['indices'])} for p in J['meshes'][n['mesh']]['primitives']]
    return R
def ecrire(f, P):
    V = [np.concatenate([p[k].astype('<f4') if k in p else np.tile(np.array(d, '<f4'), (len(p['POSITION']), 1)) for p in P]) for k, d in (('POSITION', 0), ('NORMAL', 0), ('TEXCOORD_0', (0, 0)), ('COLOR_0', (1, 1, 1, 1)))]
    if V[3].shape[1] == 3: V[3] = np.hstack([V[3], np.ones((len(V[3]), 1), '<f4')])
    o, I = 0, []
    for p in P: I.append(p['I'].ravel().astype('<u4') + o); o += len(p['POSITION'])
    I = np.concatenate(I)
    open(f, 'wb').write(struct.pack('<II', len(V[0]), len(I)) + b''.join(v.astype('<f4').tobytes() for v in V) + I.tobytes()); print(f.split('/')[-1], len(V[0]), 'points')
A = json.load(open(sys.argv[1], encoding='utf-8')); B = json.load(open(E + 's_1_-1.json', encoding='utf-8')); K = glb(E + 'kit.glb')
for k in range(3): ecrire(G + f'modeles/kit/angle{k}.bin', K[f'angle{k}'])
for n in ('kiosque', 'station', 'abri_terminus', 'garage', 'racines0', 'racines1', 'racines2'): ecrire(G + f'modeles/ville/{n}.bin', [p for q in glb(E + f'objets/{n}.glb').values() for p in q])
X, Y = glb(sys.argv[2]), glb(E + 's_1_-1.glb'); uv = []
for k in range(sum(n.startswith('boutiques_') for n in Y)): uv.append([round(float(v), 4) for v in (Y[f'boutiques_{k}'][0]['TEXCOORD_0'] - X[f'boutiques_{k}'][0]['TEXCOORD_0']).ravel()])
ote = {} # objets du jeu a retirer : places du terminus, de la station, rue des Messageries
V = json.load(open(E + 'vie_1_-1.json')); Z = json.load(open(os.path.dirname(sys.argv[1]) + '/vie_avant.json'))
for n, L in V['oter'].items():
    for i in set(map(int, L)) - set(map(int, Z['oter'].get(n, []))): ote.setdefault(n, []).append([B['objets'][n][i][0], B['objets'][n][i][2]])
ab, st = B['objets']['abri_terminus'][0], B['objets']['station'][0]; toit = next(s['toit'] for s in json.load(open('styles/stations.json', encoding='utf-8'))['lieux'] if abs(s['x'] - 928) < 3)
src = open('fabriquer-zone.py', encoding='utf-8').read(); ter = eval(src.split('TERMINUS = ')[1].split('\n')[0].split(' #')[0])
R = dict(source='fabriquer-zone.py, styles/*.json, vraies photos Panoramax et OpenStreetMap', vides=[[ter[1], ter[2], ter[3], *ter[4]], [st[0], st[2], st[3], toit[0] / 2 + .6, toit[1] / 2 + .6]], oter=ote, objets={n: B['objets'][n] for n in ('kiosque', 'station', 'abri_terminus', 'racines0', 'racines1', 'racines2')}, angles=[B['facades'][f'angle{k}'] for k in range(3)], devantures=uv, toit_station=toit)
json.dump(R, open(G + 'donnees_dakar/plateau.json', 'w', encoding='utf-8'), separators=(',', ':'), ensure_ascii=False)
print('angles', [len(a) for a in R['angles']], 'vides', R['vides'], 'otes', {k: len(v) for k, v in ote.items()}, 'devantures', sum(any(u[i:i + 8]) for u in uv for i in range(0, len(u), 8)), 'exemple', R['angles'][0][0])
